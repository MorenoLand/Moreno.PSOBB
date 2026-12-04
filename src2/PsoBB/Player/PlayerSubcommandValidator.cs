using System.Buffers.Binary;
using PsoBB.Mathematics;
using PsoBB.Scenes;

namespace PsoBB.Player;

/// <summary>
/// Validates incoming player/enemy subcommand payloads and manages associated global limits and action scalars.
/// </summary>
public static class PlayerSubcommandValidator
{
	/// <summary>Gets or sets the active challenge/stage table selector read by <c>0x006A70EC</c>.</summary>
	[OriginalGlobal(0x00A943CC)]
	public static int ChallengeStageMode { get; set; }

	/// <summary>Gets or sets the non-zero bypass flag permitting subcommands targeting the local player display ID.</summary>
	[OriginalGlobal(0x00AAECF0)]
	public static int AllowLocalPlayerSubcommands { get; set; }

	/// <summary>Gets or sets the first action scalar reset by <c>0x006A9E84</c>.</summary>
	[OriginalGlobal(0x00A947E8)]
	public static float DefaultActionScalarA { get; set; } = 1.0f;

	/// <summary>Gets or sets the second action scalar reset by <c>0x006A9E84</c>.</summary>
	[OriginalGlobal(0x00A947EC)]
	public static float DefaultActionScalarB { get; set; } = 8.0f;

	/// <summary>Gets or sets the third action scalar reset by <c>0x006A9E84</c>.</summary>
	[OriginalGlobal(0x00A947F0)]
	public static float DefaultActionScalarC { get; set; } = 1.5f;

	/// <summary>
	/// Resets all validator-owned globals to their default values.
	/// </summary>
	public static void ResetGlobals()
	{
		ChallengeStageMode = 0;
		AllowLocalPlayerSubcommands = 0;
		ResetActionScalars();
	}

	/// <summary>
	/// Returns the technique count limit for the active challenge/stage mode.
	/// </summary>
	/// <returns><c>56</c> in mode 0, <c>72</c> in mode 1, or <c>0</c> otherwise.</returns>
	[Original(0x006A70EC)]
	public static int GetTechniqueTableLimit() => ChallengeStageMode switch
	{
		0 => 56,
		1 => 72,
		_ => 0,
	};

	/// <summary>
	/// Returns whether a signed 16-bit action slot index lies within <c>[0, 18]</c>.
	/// </summary>
	/// <param name="value">The action slot index.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006ACF4D)]
	public static bool IsValidActionSlot(short value) => IsInRange(value, 0, 18);

	/// <summary>
	/// Returns whether an unsigned 8-bit sub-slot index lies within <c>[0, 15]</c>.
	/// </summary>
	/// <param name="value">The sub-slot index.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006AD144)]
	public static bool IsValidSubSlot(byte value) => value <= 15;

	/// <summary>
	/// Validates a subcommand carrying a target entity ID and byte argument in <c>[0, 29]</c>.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A979C)]
	public static bool ValidateByteRange29(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && payload[4] <= 29;

	/// <summary>
	/// Checks that the target entity at offset 2 exists and is not blocked as the local player.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when the subcommand may apply to its target.</returns>
	[Original(0x006A97C0)]
	public static bool CanApplyToTarget(ReadOnlySpan<byte> payload)
	{
		ushort entityId = ReadUInt16(payload, 2);
		return FieldEntityRegistry.FindById(entityId) is not null && !IsBlockedLocalEntity(entityId);
	}

	/// <summary>
	/// Validates an entity lookup at offset 4 and a non-negative 16-bit integer at offset 6.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9800)]
	public static bool ValidateEntityAt4AndNonNegative6(ReadOnlySpan<byte> payload) =>
		FieldEntityRegistry.FindById(ReadUInt16(payload, 4)) is not null && ReadInt16(payload, 6) >= 0;

	/// <summary>
	/// Validates target eligibility and a signed 32-bit value at offset 4 in <c>[0, 12]</c>.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9828)]
	public static bool ValidateInt32Below13(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsInRange(ReadInt32(payload, 4), 0, 12);

	/// <summary>
	/// Validates only the local-player guard on offset 2 and a signed 32-bit value at offset 4 in <c>[0, 18]</c>.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9850)]
	public static bool ValidateLocalGuardAndInt32UpTo18(ReadOnlySpan<byte> payload) =>
		!IsBlockedLocalEntity(ReadUInt16(payload, 2)) && IsInRange(ReadInt32(payload, 4), 0, 18);

	/// <summary>
	/// Validates target eligibility, a signed 32-bit value in <c>[0, 18]</c>, and a finite 3D vector at offset 8.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9888)]
	public static bool ValidateInt32UpTo18AndVector3(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsInRange(ReadInt32(payload, 4), 0, 18) && !ReadVector3(payload, 8).HasNonFiniteComponent();

	/// <summary>
	/// Validates target eligibility and a signed 32-bit value at offset 4 in <c>[0, 18]</c>.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A98C0)]
	public static bool ValidateInt32UpTo18(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsInRange(ReadInt32(payload, 4), 0, 18);

	/// <summary>
	/// Validates an animation seek subcommand against the player slot, technique/action entry limit, and mapped motion duration.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A98E8)]
	public static bool ValidateAnimationSeek(ReadOnlySpan<byte> payload)
	{
		ushort entityId = ReadUInt16(payload, 2);
		if (PlayerCharacter.GetSlot(entityId) is not { } player || IsBlockedLocalEntity(entityId))
			return false;
		short entryIndex = ReadInt16(payload, 4);
		if (entryIndex < -1 || entryIndex >= GetTechniqueTableLimit())
			return false;
		float time = ReadSingle(payload, 12);
		return time >= 0.0f && time < player.MotionRig.GetMotionDuration(entryIndex);
	}

	/// <summary>
	/// Validates target eligibility and a signed 32-bit value at offset 8 in <c>[0, 12]</c>.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A996C)]
	public static bool ValidateInt32At8Below13(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsInRange(ReadInt32(payload, 8), 0, 12);

	/// <summary>
	/// Validates target eligibility and a signed 32-bit value at offset 4 in <c>[0, 30]</c>.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9994)]
	public static bool ValidateInt32UpTo30(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsInRange(ReadInt32(payload, 4), 0, 30);

	/// <summary>
	/// Validates target eligibility, a non-negative 16-bit field at offset 4, a valid action slot at offset 6, and a finite 3D vector at offset 12.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A99BC)]
	public static bool ValidateActionVector3(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload)
		&& ReadInt16(payload, 4) >= 0
		&& IsValidActionSlot(ReadInt16(payload, 6))
		&& !ReadVector3(payload, 12).HasNonFiniteComponent();

	/// <summary>
	/// Validates target eligibility, a finite 2D vector at offset 8, and a non-negative float at offset 16.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A99FC)]
	public static bool ValidateVector2AndNonNegativeFloat(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload)
		&& !FloatingPointMath.HasNonFiniteComponent(ReadSingle(payload, 8), ReadSingle(payload, 12))
		&& ReadSingle(payload, 16) >= 0.0f;

	/// <summary>
	/// Validates an action category in <c>[0, 2]</c>, non-negative 16-bit parameter at offset 8, and an existing zero-kind target entity at offset 10.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9A34)]
	public static bool ValidateSubTargetAction(ReadOnlySpan<byte> payload)
	{
		ushort targetId = ReadUInt16(payload, 10);
		return IsInRange(ReadInt32(payload, 4), 0, 2)
			&& ReadInt16(payload, 8) >= 0
			&& FieldEntityRegistry.FindById(targetId) is not null
			&& FieldEntityRegistry.ClassifyEntityKind(targetId) == 0;
	}

	/// <summary>
	/// Validates an entity at offset 2, seven non-negative signed 16-bit values starting at offset 4, and a boolean-like mode <c>[0, 1]</c> at offset 18.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9A78)]
	public static bool ValidateTargetAndSlotArray(ReadOnlySpan<byte> payload) =>
		FieldEntityRegistry.FindById(ReadUInt16(payload, 2)) is not null
		&& AreNonNegativeInt16s(payload, 4, 7, 2)
		&& IsInRange(ReadInt16(payload, 18), 0, 1);

	/// <summary>
	/// Validates target eligibility and ensures the secondary entity ID at offset 4 has entity kind zero.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9ADC)]
	public static bool ValidateZeroKindSecondaryEntity(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && FieldEntityRegistry.ClassifyEntityKind(ReadUInt16(payload, 4)) == 0;

	/// <summary>
	/// Validates target eligibility and a non-negative signed 16-bit value at offset 4.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9B0C)]
	public static bool ValidateNonNegativeInt16(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && ReadInt16(payload, 4) >= 0;

	/// <summary>
	/// Validates target eligibility and a scalar float at offset 4 within <c>[0.0f, 10.0f]</c>.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9B30)]
	public static bool ValidateScalar0To10(ReadOnlySpan<byte> payload)
	{
		if (!CanApplyToTarget(payload))
			return false;
		float value = ReadSingle(payload, 4);
		return value >= 0.0f && value <= 10.0f;
	}

	/// <summary>
	/// Validates target eligibility, mode <c>[0, 1]</c> at offset 4, signed 16-bit parameter <c>&lt;= 18</c> at offset 8, and a finite 3D vector at offset 12.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9B68)]
	public static bool ValidateModeAndVector3(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload)
		&& IsInRange(ReadInt16(payload, 4), 0, 1)
		&& ReadInt16(payload, 8) <= 18
		&& !ReadVector3(payload, 12).HasNonFiniteComponent();

	/// <summary>
	/// Validates target eligibility and a finite 2D vector at offset 4.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9BAC)]
	public static bool ValidateVector2(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && !FloatingPointMath.HasNonFiniteComponent(ReadSingle(payload, 4), ReadSingle(payload, 8));

	/// <summary>
	/// Validates target eligibility and a signed 16-bit mode in <c>[0, 2]</c> at offset 6.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9BD8)]
	public static bool ValidateMode3At6(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsInRange(ReadInt16(payload, 6), 0, 2);

	/// <summary>
	/// Validates target eligibility, entry count in <c>[0, 10]</c> at offset 4, and non-negative 16-bit entry fields at stride 4 starting at offset 10.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9C00)]
	public static bool ValidateInt32ListHeader(ReadOnlySpan<byte> payload)
	{
		if (!CanApplyToTarget(payload))
			return false;
		int count = ReadInt32(payload, 4);
		return IsInRange(count, 0, 10) && AreNonNegativeInt16s(payload, 10, count, 4);
	}

	/// <summary>
	/// Validates target eligibility, compact 4-byte list header at offset 4, and non-negative 16-bit entry fields at stride 4 starting at offset 10.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9C48)]
	public static bool ValidateCompactList(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload)
		&& ValidateCompactHeader(payload.Slice(4))
		&& AreNonNegativeInt16s(payload, 10, unchecked((sbyte)payload[7]), 4);

	/// <summary>
	/// Validates a 4-byte compact subcommand list header.
	/// </summary>
	/// <param name="header">The 4-byte header slice.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9C8C)]
	public static bool ValidateCompactHeader(ReadOnlySpan<byte> header) =>
		IsValidActionSlot(unchecked((sbyte)header[0]))
		&& unchecked((sbyte)header[1]) >= 0
		&& IsInRange(unchecked((sbyte)header[3]), 0, 10);

	/// <summary>
	/// Validates target eligibility and a sub-slot byte in <c>[0, 15]</c> at offset 4.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9CC0)]
	public static bool ValidateSubSlot(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsValidSubSlot(payload[4]);

	/// <summary>
	/// Validates target eligibility and an action slot word in <c>[0, 18]</c> at offset 4.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9CEC)]
	public static bool ValidateActionSlot(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsValidActionSlot(ReadInt16(payload, 4));

	/// <summary>
	/// Validates target eligibility, extended list header at offset 4, and non-negative 16-bit entry fields at stride 4 starting at offset 14.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9D18)]
	public static bool ValidateExtendedList(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload)
		&& ValidateExtendedHeader(payload.Slice(4))
		&& AreNonNegativeInt16s(payload, 14, ReadInt16(payload, 6), 4);

	/// <summary>
	/// Validates an 8-byte extended subcommand list header.
	/// </summary>
	/// <param name="header">The 8-byte header slice.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9D5C)]
	public static bool ValidateExtendedHeader(ReadOnlySpan<byte> header) =>
		IsInRange(unchecked((sbyte)header[0]), -1, 5)
		&& unchecked((sbyte)header[1]) >= 0
		&& IsInRange(ReadInt16(header, 2), 0, 10)
		&& ReadInt16(header, 4) >= 0
		&& ReadInt16(header, 6) >= 0;

	/// <summary>
	/// Validates target eligibility, a non-negative signed 16-bit field at offset 6, and a finite 2D vector at offset 8.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9D9C)]
	public static bool ValidateNonNegative6AndVector2(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload)
		&& ReadInt16(payload, 6) >= 0
		&& !FloatingPointMath.HasNonFiniteComponent(ReadSingle(payload, 8), ReadSingle(payload, 12));

	/// <summary>
	/// Validates target eligibility and a technique slot index at offset 4 against the active technique table limit.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9DCC)]
	public static bool ValidateTechniqueIndex(ReadOnlySpan<byte> payload)
	{
		if (!CanApplyToTarget(payload))
			return false;
		short index = ReadInt16(payload, 4);
		return index >= -1 && index < GetTechniqueTableLimit();
	}

	/// <summary>
	/// Validates target eligibility and two finite 3D vectors at offsets 8 and 20.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9E04)]
	public static bool ValidateTwoVector3s(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload)
		&& !ReadVector3(payload, 8).HasNonFiniteComponent()
		&& !ReadVector3(payload, 20).HasNonFiniteComponent();

	/// <summary>
	/// Validates target eligibility and a single finite 3D vector at offset 8.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9E44)]
	public static bool ValidateVector3(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && !ReadVector3(payload, 8).HasNonFiniteComponent();

	/// <summary>
	/// Validates target eligibility with no additional payload constraints.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9E70)]
	public static bool ValidateTargetOnly(ReadOnlySpan<byte> payload) => CanApplyToTarget(payload);

	/// <summary>
	/// Restores the three player action scalars to their original default constants.
	/// </summary>
	[Original(0x006A9E84)]
	public static void ResetActionScalars()
	{
		DefaultActionScalarA = 1.0f;
		DefaultActionScalarB = 8.0f;
		DefaultActionScalarC = 1.5f;
	}

	/// <summary>
	/// Validates target eligibility, mode in <c>[0, 3]</c> at offset 4, and non-negative 16-bit parameter at offset 6.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	/// <returns><see langword="true"/> when valid.</returns>
	[Original(0x006A9EA4)]
	public static bool ValidateMode4AndNonNegative6(ReadOnlySpan<byte> payload) =>
		CanApplyToTarget(payload) && IsInRange(ReadInt16(payload, 4), 0, 3) && ReadInt16(payload, 6) >= 0;

	/// <summary>
	/// Clears the eight-byte header at the start of a command record buffer.
	/// </summary>
	/// <param name="payload">The buffer to zero.</param>
	[Original(0x006A9ED4)]
	public static void ClearCommandHeader(Span<byte> payload) => payload.Slice(0, 8).Clear();

	private static bool IsBlockedLocalEntity(ushort entityId) =>
		AllowLocalPlayerSubcommands == 0 && entityId == Scene2TransitionOverlay.DisplayId;

	private static bool IsInRange(int value, int min, int max) => value >= min && value <= max;

	private static bool AreNonNegativeInt16s(ReadOnlySpan<byte> payload, int startOffset, int count, int stride)
	{
		for (int i = 0; i < count; i++)
		{
			if (ReadInt16(payload, startOffset + i * stride) < 0)
				return false;
		}
		return true;
	}

	private static ushort ReadUInt16(ReadOnlySpan<byte> payload, int offset) =>
		BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(offset));

	private static short ReadInt16(ReadOnlySpan<byte> payload, int offset) =>
		BinaryPrimitives.ReadInt16LittleEndian(payload.Slice(offset));

	private static int ReadInt32(ReadOnlySpan<byte> payload, int offset) =>
		BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(offset));

	private static float ReadSingle(ReadOnlySpan<byte> payload, int offset) =>
		BinaryPrimitives.ReadSingleLittleEndian(payload.Slice(offset));

	private static Vector3 ReadVector3(ReadOnlySpan<byte> payload, int offset) =>
		new(ReadSingle(payload, offset), ReadSingle(payload, offset + 4), ReadSingle(payload, offset + 8));
}
