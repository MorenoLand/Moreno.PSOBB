using System.Buffers.Binary;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// A 208-byte photon-blast render task whose fields are populated at original byte offsets by
/// <see cref="BlastRenderTasks"/>.
/// </summary>
public sealed class BlastTaskObject
{
	/// <summary>Base render-task vtable tag (<c>off_B466C8</c>).</summary>
	public const uint BaseVtable = 0x00B466C8u;

	/// <summary>Aura fade render-task vtable tag (<c>off_B38B10</c>).</summary>
	public const uint AuraVtable = 0x00B38B10u;

	/// <summary>Aura node vtable tag read from <c>0x009CB880</c> (<c>0x00A9053C</c>).</summary>
	public const uint AuraNodeVtable = 0x00A9053Cu;

	/// <summary>Ring spawn render-task vtable tag (<c>off_B38D50</c>).</summary>
	public const uint RingVtable = 0x00B38D50u;

	/// <summary>Ring node vtable tag read from <c>0x009CB980</c> (<c>0x00A90580</c>).</summary>
	public const uint RingNodeVtable = 0x00A90580u;

	/// <summary>Gets the raw 208-byte task state buffer (little-endian).</summary>
	public byte[] State { get; } = new byte[208];
}

/// <summary>
/// Asset handles and counter metadata resolved through the blast asset root (<c>0x00A9049C</c>).
/// </summary>
public sealed class BlastAssetBundle
{
	/// <summary>Gets or sets the aura mesh/model pointer at <c>[+0x42C]+0x28</c>.</summary>
	public uint AuraMeshHandle { get; set; }

	/// <summary>Gets or sets the aura texture pointer at <c>[+0x42C]+0x2C</c>.</summary>
	public uint AuraTextureHandle { get; set; }

	/// <summary>Gets or sets the primary texture/timeline table pointer at <c>[+0x430]+0x14</c>.</summary>
	public uint AuraCounterHandle { get; set; }

	/// <summary>Gets or sets the element count read from <c>AuraCounterHandle + 0x04</c>.</summary>
	public int AuraCounterLength { get; set; }

	/// <summary>Gets or sets ring handles for mode 1 (<c>+0x6C, +0x8C, +0x68, +0x88</c>).</summary>
	public uint[] RingHandlesMode1 { get; set; } = new uint[4];

	/// <summary>Gets or sets ring handles for default mode (<c>+0x5C, +0x7C, +0x58, +0x78</c>).</summary>
	public uint[] RingHandlesDefault { get; set; } = new uint[4];

	/// <summary>Gets the per-blast model/texture handle pairs keyed by <c>+0x42C</c> offset.</summary>
	public Dictionary<int, (uint MeshHandle, uint TextureHandle)> VariantHandles { get; } = [];

	/// <summary>Gets or sets the shared Photon Blast motion bank loaded from <c>+0x430</c>.</summary>
	public Player.PlayerMotionSlot[] MotionBank { get; set; } = [];
}

/// <summary>
/// Initializers for photon-blast render tasks (<c>0x007BA278</c>, <c>0x0068327C</c>, <c>0x00683398</c>, <c>0x00684AB0</c>).
/// </summary>
public static partial class BlastRenderTasks
{
	private const float DefaultAuraFadeStep = 0.04f;
	private const float InitialAuraScale = 0.1f;
	private const uint DefaultAuraTintBits = 0x00FFFFFFu;

	/// <summary>Gets or sets the active blast asset resource bundle (<c>0x00A9049C</c>).</summary>
	[OriginalGlobal(0x00A9049C)]
	public static BlastAssetBundle? Assets { get; set; }

	/// <summary>
	/// Six RGBA tint quartets indexed by blast type <c>0..5</c> (<c>0x009CB820</c>).
	/// </summary>
	[OriginalGlobal(0x009CB820)]
	public static IReadOnlyList<(uint C0, float C1, float C2, float C3)> AuraColors { get; } =
	[
		(0u, 1.0f, 0.15f, 0.5f),
		(0u, 0.0f, 0.65f, 1.0f),
		(0u, 0.85f, 0.4f, 1.0f),
		(0u, 0.85f, 0.4f, 1.0f),
		(0u, 0.0f, 1.0f, 0.4f),
		(0u, 0.0f, 1.0f, 0.75f),
	];

	/// <summary>
	/// Resets static asset bundle globals to null.
	/// </summary>
	public static void ResetGlobals() => Assets = null;

	/// <summary>
	/// Initializes the shared 132-byte base task layout (<c>0x007BA278</c>).
	/// </summary>
	/// <param name="task">Target task object.</param>
	/// <param name="linked">Optional callback representing the parent list-link constructor (<c>0x008193CC</c>).</param>
	[Original(0x007BA278)]
	public static void InitializeBase(BlastTaskObject task, Action? linked = null)
	{
		ArgumentNullException.ThrowIfNull(task);
		linked?.Invoke();
		byte[] s = task.State;
		WriteDword(s, 0x00, BlastTaskObject.BaseVtable);
		WriteInt(s, 0x20, 1);
		WriteInt(s, 0x30, 0);
		BinaryPrimitives.WriteUInt16LittleEndian(s.AsSpan(0x1C), 0xFFFF);
		WriteInt(s, 0x38, 0);
		BinaryPrimitives.WriteUInt16LittleEndian(s.AsSpan(0x28), 0xFFFF);
		BinaryPrimitives.WriteUInt16LittleEndian(s.AsSpan(0x2A), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(s.AsSpan(0x2C), 0xFFFF);
		WriteInt(s, 0x3C, 0);
		WriteInt(s, 0x24, 0);
		WriteInt(s, 0x34, 0);
		WriteInt(s, 0x80, 0);
		WriteInt(s, 0x40, 0);
		WriteInt(s, 0x5C, 0);
		WriteInt(s, 0x60, 0);
		WriteInt(s, 0x64, 0);
		WriteInt(s, 0x44, 0);
		BinaryPrimitives.WriteUInt16LittleEndian(s.AsSpan(0x1E), 0);
		WriteInt(s, 0x48, 0);
		WriteInt(s, 0x4C, 0);
		WriteInt(s, 0x50, 0);
		WriteInt(s, 0x54, 0);
		WriteInt(s, 0x58, 0);
		WriteFloat(s, 0x68, 1.0f);
		WriteFloat(s, 0x6C, 1.0f);
		WriteFloat(s, 0x70, 1.0f);
		WriteInt(s, 0x74, 0);
		WriteInt(s, 0x78, 0);
		WriteInt(s, 0x7C, 0);
	}

	/// <summary>
	/// Initializes a photon-blast aura task with default <c>0.04</c> fade step (<c>0x0068327C</c>).
	/// </summary>
	/// <param name="task">Target task object.</param>
	/// <param name="blastType">Blast type index selecting <see cref="AuraColors"/> (<c>0..5</c>).</param>
	/// <param name="position">World spawn position.</param>
	/// <param name="duration">Aura duration frames stored at <c>+0xC4</c>.</param>
	/// <param name="linked">Optional callback representing <c>0x008193CC</c>.</param>
	[Original(0x0068327C)]
	public static void InitializeAuraDefault(
		BlastTaskObject task,
		int blastType,
		Vector3 position,
		int duration,
		Action? linked = null) =>
		InitializeAuraCore(task, blastType, position, duration, DefaultAuraFadeStep, linked);

	/// <summary>
	/// Initializes a photon-blast aura task with explicit <paramref name="fadeStep"/> (<c>0x00683398</c>).
	/// </summary>
	/// <param name="task">Target task object.</param>
	/// <param name="blastType">Blast type index selecting <see cref="AuraColors"/> (<c>0..5</c>).</param>
	/// <param name="position">World spawn position.</param>
	/// <param name="duration">Aura duration frames stored at <c>+0xC4</c>.</param>
	/// <param name="fadeStep">Fade rate stored at <c>+0xC8</c>.</param>
	/// <param name="linked">Optional callback representing <c>0x008193CC</c>.</param>
	[Original(0x00683398)]
	public static void InitializeAura(
		BlastTaskObject task,
		int blastType,
		Vector3 position,
		int duration,
		float fadeStep,
		Action? linked = null) =>
		InitializeAuraCore(task, blastType, position, duration, fadeStep, linked);

	/// <summary>
	/// Initializes a photon-blast ring spawn task, choosing asset handles by <c>+0xA8</c> mode and storing
	/// <paramref name="position"/> at <c>+0x38..+0x40</c> (<c>0x00684AB0</c>).
	/// </summary>
	/// <param name="task">Target task object.</param>
	/// <param name="position">World position copied to <c>+0x38..+0x40</c>.</param>
	/// <param name="linked">Optional callback representing <c>0x008193CC</c>.</param>
	[Original(0x00684AB0)]
	public static void InitializeRing(BlastTaskObject task, Vector3 position, Action? linked = null)
	{
		ArgumentNullException.ThrowIfNull(task);
		byte[] s = task.State;
		int mode = BinaryPrimitives.ReadInt32LittleEndian(s.AsSpan(0xA8));
		InitializeBase(task, linked);
		WriteDword(s, 0x00, BlastTaskObject.RingVtable);
		WriteDword(s, 0x04, BlastTaskObject.RingNodeVtable);

		BlastAssetBundle assets = Assets!;
		uint[] handles = mode == 1 ? assets.RingHandlesMode1 : assets.RingHandlesDefault;
		for (int i = 0; i < 4; i++)
			WriteDword(s, 0x90 + i * 4, handles[i]);

		WriteVector3(s, 0x38, position);
	}

	private static void InitializeAuraCore(
		BlastTaskObject task,
		int blastType,
		Vector3 position,
		int duration,
		float fadeStep,
		Action? linked)
	{
		ArgumentNullException.ThrowIfNull(task);
		InitializeBase(task, linked);
		byte[] s = task.State;
		BlastAssetBundle assets = Assets!;
		(uint c0, float c1, float c2, float c3) = AuraColors[blastType];

		WriteDword(s, 0x00, BlastTaskObject.AuraVtable);
		WriteDword(s, 0x04, BlastTaskObject.AuraNodeVtable);
		WriteDword(s, 0x34, assets.AuraMeshHandle);
		WriteInt(s, 0x9C, 0);
		WriteDword(s, 0x90, assets.AuraCounterHandle);
		WriteFloat(s, 0x98, InitialAuraScale);
		WriteFloat(s, 0x94, (float)((double)unchecked((uint)assets.AuraCounterLength) - 1.0));
		WriteDword(s, 0x24, assets.AuraTextureHandle);
		WriteInt(s, 0x68, 0);
		WriteFloat(s, 0x6C, 1.0f);
		WriteInt(s, 0x70, 0);

		WriteDword(s, 0xA0, c0);
		WriteFloat(s, 0xA4, c1);
		WriteFloat(s, 0xA8, c2);
		WriteFloat(s, 0xAC, c3);

		WriteInt(s, 0xB0, 0);
		WriteInt(s, 0xB4, 0);
		WriteVector3(s, 0xB8, position);
		WriteInt(s, 0xC4, duration);
		WriteFloat(s, 0xC8, fadeStep);
		WriteDword(s, 0xCC, DefaultAuraTintBits);
	}

	private static void WriteDword(byte[] buf, int offset, uint value) =>
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(offset), value);

	private static void WriteInt(byte[] buf, int offset, int value) =>
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(offset), value);

	private static void WriteFloat(byte[] buf, int offset, float value) =>
		BinaryPrimitives.WriteSingleLittleEndian(buf.AsSpan(offset), value);

	private static void WriteVector3(byte[] buf, int offset, Vector3 value)
	{
		WriteFloat(buf, offset, value.X);
		WriteFloat(buf, offset + 4, value.Y);
		WriteFloat(buf, offset + 8, value.Z);
	}
}
