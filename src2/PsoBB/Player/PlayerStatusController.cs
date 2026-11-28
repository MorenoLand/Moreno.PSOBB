using System.Buffers.Binary;
using PsoBB.Mathematics;
using PsoBB.Save;

namespace PsoBB.Player;

/// <summary>
/// Holds the six 16-bit stats and 32-bit experience counter modified by <c>0x0068C5C0</c>.
/// </summary>
public sealed class PlayerStatBlock
{
	/// <summary>Gets the six 16-bit stat entries modified in order by <c>0x0068C5C0</c>.</summary>
	public short[] ShortStats { get; } = new short[6];

	/// <summary>Gets or sets the 32-bit experience value at offset <c>+0x1C</c>.</summary>
	public int Experience { get; set; }
}

/// <summary>
/// Holds one timed buff/debuff slot descriptor (<c>+0x25C..+0x288</c>).
/// </summary>
public struct PlayerBuffSlot
{
	/// <summary>Active buff or debuff effect identifier.</summary>
	public int EffectId;

	/// <summary>Scalar multiplier applied to base stats when active.</summary>
	public float Scalar;

	/// <summary>Remaining frame duration or auxiliary timer value.</summary>
	public int Timer;
}

/// <summary>
/// Holds base/effective combat stats and the four buff/debuff slots managed by <c>0x006900C0</c>.
/// </summary>
public sealed class PlayerBuffState
{
	/// <summary>Gets the four timed buff/debuff slots.</summary>
	public PlayerBuffSlot[] Slots { get; } = new PlayerBuffSlot[4];

	/// <summary>Base stat at <c>+0x2C4</c> scaled on slot 2 expiration.</summary>
	public short BaseStatC4 { get; set; }

	/// <summary>Base stat at <c>+0x2C6</c> scaled on slot 2 expiration.</summary>
	public short BaseStatC6 { get; set; }

	/// <summary>Base stat at <c>+0x2C8</c> scaled on slot 0/1 expiration.</summary>
	public short BaseStatC8 { get; set; }

	/// <summary>Base stat at <c>+0x2CA</c> scaled on slot 3 expiration.</summary>
	public short BaseStatCA { get; set; }

	/// <summary>Effective stat at <c>+0x2CC</c>.</summary>
	public short EffectiveStatCC { get; set; }

	/// <summary>Effective stat at <c>+0x2CE</c>.</summary>
	public short EffectiveStatCE { get; set; }

	/// <summary>Effective stat at <c>+0x2D0</c>.</summary>
	public short EffectiveStatD0 { get; set; }

	/// <summary>Effective stat at <c>+0x2D2</c>.</summary>
	public short EffectiveStatD2 { get; set; }
}

/// <summary>
/// Implements player stat updates, buff/debuff expiration, status flags, appearance attributes, and position trail history.
/// </summary>
public static class PlayerStatusController
{
	private const uint InactiveMapFlag = 4u;
	private const uint LockedTargetFlag = 0x200u;

	/// <summary>
	/// Returns whether the player is allowed on the current map and is not flagged inactive.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <returns><see langword="true"/> when active on <see cref="PlayerCharacter.ActiveMapId"/>.</returns>
	[Original(0x00693468)]
	public static bool IsActiveOnCurrentMap(PlayerCharacter player) =>
		(player.StatusFlags & InactiveMapFlag) == 0 && player.MapId == PlayerCharacter.ActiveMapId;

	/// <summary>
	/// Clears status flag bit 0 when the incoming subcommand targets a valid player slot.
	/// </summary>
	/// <param name="payload">The subcommand record bytes.</param>
	[Original(0x0068D830)]
	public static void HandleClearStatusBit0(ReadOnlySpan<byte> payload)
	{
		if (ResolveValidatedSlot(payload) is { } player)
			player.StatusFlags &= ~1u;
	}

	/// <summary>
	/// Applies masked and ORed updates to <see cref="PlayerCharacter.EffectFlags"/> from a validated subcommand.
	/// </summary>
	/// <param name="payload">The 12-byte subcommand record bytes.</param>
	[Original(0x0068FFBC)]
	public static void HandleUpdateEffectFlags(ReadOnlySpan<byte> payload)
	{
		if (ResolveValidatedSlot(payload) is { } player)
		{
			uint mask = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(4));
			uint bits = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(8));
			player.EffectFlags = bits | (mask & player.EffectFlags);
		}
	}

	/// <summary>
	/// Applies an external effect identifier to an active player on the current map.
	/// </summary>
	/// <param name="payload">The 8-byte subcommand record bytes.</param>
	[Original(0x0069B418)]
	public static void HandleSetExternalEffect(ReadOnlySpan<byte> payload)
	{
		if (ResolveValidatedSlot(payload) is { } player && IsActiveOnCurrentMap(player))
			player.ExternalEffectId = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(4));
	}

	/// <summary>
	/// Clears bit <c>0x200</c> in <see cref="PlayerCharacter.StatusFlags"/> for each valid slot index up to <c>0xFFFF</c> or slot <c>12</c>.
	/// </summary>
	/// <param name="slots">Sequence of 16-bit slot IDs terminated by <c>0xFFFF</c> or at most 12 elements.</param>
	[Original(0x0069B640)]
	public static void ClearLockedTargetFlags(ReadOnlySpan<ushort> slots)
	{
		for (int i = 0; i < slots.Length && i < PlayerCharacter.MaximumSlots; i++)
		{
			ushort slot = slots[i];
			if (slot == ushort.MaxValue || slot >= PlayerCharacter.MaximumSlots)
				break;
			if (PlayerCharacter.GetSlot(slot) is { } player)
				player.StatusFlags &= ~LockedTargetFlag;
		}
	}

	/// <summary>
	/// Computes the bitmask indicating whether HP, TP, or status effects require restoration.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <returns>Bit 0 for low HP, bit 1 for low TP, and bit 2 for curable status or debuffs 11/12.</returns>
	[Original(0x0068BFE0)]
	public static int GetCureNeedMask(PlayerCharacter player)
	{
		int mask = player.CurrentHp < player.MaxHp ? 1 : 0;
		if (player.CurrentTp < player.MaxTp)
			mask |= 2;
		if ((player.EffectFlags & 0x3Fu) != 0
			|| player.BuffState.Slots[2].EffectId == 11
			|| player.BuffState.Slots[3].EffectId == 12)
		{
			mask |= 4;
		}
		return mask;
	}

	/// <summary>
	/// Returns whether the player is eligible for combat support effects based on status and action flags.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <returns><see langword="true"/> when status, combat, and effect masks permit the action.</returns>
	[Original(0x0068FB00)]
	public static bool CanReceiveSupportEffect(PlayerCharacter player) =>
		(player.StatusFlags & 2u) == 0
		&& (player.CombatStateFlags & 0x43001Eu) != 0
		&& (player.EffectFlags & 0x20u) == 0
		&& (player.StatusFlags & 1u) == 0;

	/// <summary>
	/// Handles a buff/debuff expiration subcommand for a player slot.
	/// </summary>
	/// <param name="payload">The 12-byte subcommand record bytes.</param>
	[Original(0x0069006C)]
	public static void HandleExpireBuffSubcommand(ReadOnlySpan<byte> payload)
	{
		if (ResolveValidatedSlot(payload) is { } player)
		{
			int category = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(4));
			int unused = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(8));
			ExpireBuffOrDebuff(player, category, unused);
		}
	}

	/// <summary>
	/// Expires timed buff/debuff category <c>0..3</c>, removing its stat delta and clearing associated flags.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <param name="category">The buff category (<c>0..3</c>).</param>
	/// <param name="unused">Unused original argument retained for signature parity.</param>
	/// <returns><c>0</c> when a recognized category expires; otherwise <paramref name="category"/>.</returns>
	[Original(0x006900C0)]
	public static int ExpireBuffOrDebuff(PlayerCharacter player, int category, int unused = 0)
	{
		PlayerBuffState buff = player.BuffState;
		switch (category)
		{
			case 0:
			{
				float scalar = buff.Slots[0].Scalar;
				player.EffectFlags &= ~3u;
				buff.EffectiveStatD0 = AddTruncatedDelta(buff.EffectiveStatD0, buff.BaseStatC8, scalar);
				buff.Slots[0] = default;
				return 0;
			}
			case 1:
			{
				float scalar = buff.Slots[1].Scalar;
				player.EffectFlags &= ~0x3Cu;
				buff.EffectiveStatD0 = AddTruncatedDelta(buff.EffectiveStatD0, buff.BaseStatC8, scalar);
				buff.Slots[1] = default;
				return 0;
			}
			case 2:
			{
				float scalar = buff.Slots[2].Scalar;
				buff.EffectiveStatCC = AddTruncatedDelta(buff.EffectiveStatCC, buff.BaseStatC4, scalar);
				buff.EffectiveStatCE = AddTruncatedDelta(buff.EffectiveStatCE, buff.BaseStatC6, scalar);
				buff.Slots[2] = default;
				return 0;
			}
			case 3:
			{
				float scalar = buff.Slots[3].Scalar;
				buff.EffectiveStatD2 = AddTruncatedDelta(buff.EffectiveStatD2, buff.BaseStatCA, scalar);
				buff.Slots[3] = default;
				return 0;
			}
			default:
				return category;
		}
	}

	/// <summary>
	/// Adds a signed 16-bit delta to <paramref name="current"/>, clamping to <c>[0, maximum]</c> and preserving any unused overflow in <paramref name="delta"/>.
	/// </summary>
	/// <param name="current">The stat value to adjust.</param>
	/// <param name="delta">The requested delta; updated in place to the applied portion on clamp.</param>
	/// <param name="maximum">The inclusive upper bound.</param>
	[Original(0x0068C574)]
	public static void ApplyCappedStatDelta(ref short current, ref short delta, short maximum)
	{
		if (delta == 0)
			return;
		int sum = unchecked((short)((ushort)current + delta));
		if (delta > 0)
		{
			if (sum > maximum)
			{
				current = maximum;
				delta = unchecked((short)((ushort)delta - (sum - maximum)));
			}
			else
			{
				current = unchecked((short)sum);
			}
		}
		else if (sum < 0)
		{
			current = 0;
			delta = unchecked((short)((ushort)delta - sum));
		}
		else
		{
			current = unchecked((short)sum);
		}
	}

	/// <summary>
	/// Applies a block of six 16-bit stat deltas (clamped to <see cref="short.MaxValue"/>) and 32-bit experience delta.
	/// </summary>
	/// <param name="stats">The target player stat block.</param>
	/// <param name="deltas">The requested deltas; updated in place when clamped.</param>
	[Original(0x0068C5C0)]
	public static void ApplyStatDeltas(PlayerStatBlock stats, PlayerStatBlock deltas)
	{
		ApplyCappedStatDelta(ref stats.ShortStats[0], ref deltas.ShortStats[0], short.MaxValue);

		int expDelta = deltas.Experience;
		if (expDelta != 0)
		{
			int expSum = unchecked(stats.Experience + expDelta);
			if (expDelta > 0)
			{
				if (expSum > int.MaxValue)
				{
					stats.Experience = int.MaxValue;
					deltas.Experience = unchecked(deltas.Experience - expSum + int.MaxValue);
				}
				else
				{
					stats.Experience = expSum;
				}
			}
			else if (expSum < 0)
			{
				stats.Experience = 0;
				deltas.Experience = unchecked(deltas.Experience - expSum);
			}
			else
			{
				stats.Experience = expSum;
			}
		}

		for (int i = 1; i < stats.ShortStats.Length; i++)
			ApplyCappedStatDelta(ref stats.ShortStats[i], ref deltas.ShortStats[i], short.MaxValue);
	}

	/// <summary>
	/// Records the player's current X/Z coordinates in the 16-entry circular position history when X or Z has changed, and captures previous position/heading.
	/// </summary>
	/// <param name="player">The player character.</param>
	[Original(0x00689714)]
	public static void RecordPositionHistory(PlayerCharacter player)
	{
		Vector3 current = player.Position;
		Vector3 previous = player.PreviousPosition;
		if (current.X != previous.X || current.Z != previous.Z)
		{
			int nextIndex = player.PositionHistoryIndex + 1;
			if (nextIndex >= player.PositionHistory.Length)
				nextIndex = 0;
			player.PositionHistoryIndex = nextIndex;
			player.PositionHistory[nextIndex] = (current.X, current.Z);
		}
		player.CapturePreviousPosition();
		player.PreviousHeading = player.Heading;
	}

	/// <summary>
	/// Returns the player's signed class identifier.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <returns>The signed class identifier.</returns>
	[Original(0x0068C454)]
	public static int GetClassId(PlayerCharacter player) => player.ClassId;

	/// <summary>
	/// Returns the player's section identifier.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <returns>The section identifier.</returns>
	[Original(0x0068C470)]
	public static int GetSectionId(PlayerCharacter player) => player.SectionId;

	/// <summary>
	/// Copies the three body color channel bytes from a character save record into the player state.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <param name="characterRecord">The character appearance record buffer (at least <c>0x308</c> bytes).</param>
	[Original(0x00687E80)]
	public static void SetBodyColorChannels(PlayerCharacter player, ReadOnlySpan<byte> characterRecord)
	{
		player.BodyColorChannels[0] = characterRecord[0x2CF];
		player.BodyColorChannels[1] = characterRecord[0x2EB];
		player.BodyColorChannels[2] = characterRecord[0x307];
	}

	/// <summary>
	/// Packs four sparse accessory bytes from a character save record into a 32-bit bitmask.
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <param name="characterRecord">The character appearance record buffer (at least <c>0x228</c> bytes).</param>
	/// <returns>The packed 32-bit accessory flags.</returns>
	[Original(0x00687EB0)]
	public static uint PackAccessoryFlags(PlayerCharacter player, ReadOnlySpan<byte> characterRecord)
	{
		uint packed = characterRecord[0x1D3]
			| ((uint)characterRecord[0x1EF] << 8)
			| ((uint)characterRecord[0x20B] << 16)
			| ((uint)characterRecord[0x227] << 24);
		player.PackedAccessoryFlags = packed;
		return packed;
	}

	/// <summary>
	/// Clamps saved character stats, level, experience, and meseta against class caps, updating <see cref="PlayerCharacter.PackedAccessoryFlags"/> on overflow.
	/// </summary>
	/// <param name="player">The player character specifying <see cref="PlayerCharacter.ClassId"/> and receiving validation flags.</param>
	/// <param name="sourceStats">The 36-byte unvalidated source stat record.</param>
	/// <param name="validatedStats">The 36-byte validated destination record.</param>
	/// <returns>The updated <see cref="PlayerCharacter.PackedAccessoryFlags"/>.</returns>
	[Original(0x006948DC)]
	public static uint ClampAndValidateSaveStats(PlayerCharacter player, ReadOnlySpan<byte> sourceStats, Span<byte> validatedStats)
	{
		ReadOnlySpan<byte> classCaps = CharacterClassStats.GrowthRecord(player.ClassId);
		for (int i = 0; i < 7; i++)
		{
			short raw = BinaryPrimitives.ReadInt16LittleEndian(sourceStats.Slice(i * 2, 2));
			short cap = BinaryPrimitives.ReadInt16LittleEndian(classCaps.Slice(i * 2, 2));
			short clamped;
			if (raw < 0)
			{
				clamped = 1;
				player.PackedAccessoryFlags |= 8u;
			}
			else if (raw > cap)
			{
				clamped = cap;
				player.PackedAccessoryFlags |= 8u;
			}
			else
			{
				clamped = raw;
			}
			BinaryPrimitives.WriteInt16LittleEndian(validatedStats.Slice(i * 2, 2), clamped);
		}

		short stat7 = BinaryPrimitives.ReadInt16LittleEndian(sourceStats.Slice(14, 2));
		if (stat7 < 0)
		{
			stat7 = 1;
			player.PackedAccessoryFlags |= 8u;
		}
		BinaryPrimitives.WriteInt16LittleEndian(validatedStats.Slice(14, 2), stat7);

		BinaryPrimitives.WriteInt32LittleEndian(validatedStats.Slice(16, 4), BinaryPrimitives.ReadInt32LittleEndian(sourceStats.Slice(16, 4)));
		BinaryPrimitives.WriteInt32LittleEndian(validatedStats.Slice(20, 4), BinaryPrimitives.ReadInt32LittleEndian(sourceStats.Slice(20, 4)));

		int level = BinaryPrimitives.ReadInt32LittleEndian(sourceStats.Slice(24, 4));
		if ((uint)level > CharacterClassStats.MaxLevelValue)
		{
			level = level < 0 ? 0 : CharacterClassStats.MaxLevelValue;
			player.PackedAccessoryFlags |= 2u;
		}
		BinaryPrimitives.WriteInt32LittleEndian(validatedStats.Slice(24, 4), level);

		int exp = BinaryPrimitives.ReadInt32LittleEndian(sourceStats.Slice(28, 4));
		int maxExp = CharacterClassStats.LevelValue(player.ClassId, CharacterClassStats.MaxLevelValue);
		if ((uint)exp > (uint)maxExp)
		{
			exp = exp < 0 ? 0 : maxExp;
			player.PackedAccessoryFlags |= 4u;
		}
		BinaryPrimitives.WriteInt32LittleEndian(validatedStats.Slice(28, 4), exp);

		int meseta = BinaryPrimitives.ReadInt32LittleEndian(sourceStats.Slice(32, 4));
		if ((uint)meseta > 999999u)
		{
			meseta = meseta < 0 ? 0 : 999999;
			player.PackedAccessoryFlags |= 0x20u;
		}
		BinaryPrimitives.WriteInt32LittleEndian(validatedStats.Slice(32, 4), meseta);
		return player.PackedAccessoryFlags;
	}

	/// <summary>
	/// Returns element <paramref name="slotIndex"/> of the 13-slot player equipment table, or default when out of range.
	/// </summary>
	/// <typeparam name="T">The slot entry type.</typeparam>
	/// <param name="equipmentSlots">The 13-slot equipment array.</param>
	/// <param name="slotIndex">The zero-based equipment slot index (<c>0..12</c>).</param>
	/// <returns>The slot element or <see langword="default"/> when <paramref name="slotIndex"/> &gt; 12.</returns>
	[Original(0x0069792C)]
	public static T? GetEquipmentSlot<T>(IReadOnlyList<T?> equipmentSlots, uint slotIndex)
	{
		ArgumentNullException.ThrowIfNull(equipmentSlots);
		return slotIndex <= 12 && slotIndex < (uint)equipmentSlots.Count ? equipmentSlots[(int)slotIndex] : default;
	}

	/// <summary>
	/// Combines character base stats, equipped weapon stats, and unit/armor bonuses into an 11-word (22-byte) effective stat block (<c>0x0069807C</c>).
	/// </summary>
	/// <param name="outputStats">Destination 11-short (22-byte) effective stat buffer.</param>
	/// <param name="itemBonuses">Source 16-byte+ item bonus word buffer.</param>
	/// <param name="weaponStats">Source 6-byte+ weapon stat word buffer.</param>
	/// <param name="unitBonuses">Source 30-byte+ shield/armor/unit bonus word buffer.</param>
	[Original(0x0069807C)]
	public static void CombineCombatStats(
		Span<byte> outputStats,
		ReadOnlySpan<byte> itemBonuses,
		ReadOnlySpan<byte> weaponStats,
		ReadOnlySpan<byte> unitBonuses)
	{
		short atp = unchecked((short)(BinaryPrimitives.ReadInt16LittleEndian(itemBonuses.Slice(0, 2)) + BinaryPrimitives.ReadInt16LittleEndian(weaponStats.Slice(2, 2))));
		int dfpRaw = unchecked((short)(BinaryPrimitives.ReadInt16LittleEndian(unitBonuses.Slice(28, 2)) + BinaryPrimitives.ReadInt16LittleEndian(itemBonuses.Slice(8, 2))));
		short dfp = dfpRaw <= 0 ? (short)0 : unchecked((short)dfpRaw);
		short mst = BinaryPrimitives.ReadInt16LittleEndian(itemBonuses.Slice(2, 2));
		short ataSum = unchecked((short)(BinaryPrimitives.ReadInt16LittleEndian(itemBonuses.Slice(10, 2)) + BinaryPrimitives.ReadInt16LittleEndian(weaponStats.Slice(4, 2))));
		short ata = unchecked((short)FloatingPointMath.TruncateToInt32((double)ataSum * 0.1f));
		int evpRaw = unchecked((short)(BinaryPrimitives.ReadInt16LittleEndian(unitBonuses.Slice(0, 2)) + BinaryPrimitives.ReadInt16LittleEndian(itemBonuses.Slice(4, 2))));
		short evp = evpRaw <= 0 ? (short)0 : unchecked((short)evpRaw);
		short lck = BinaryPrimitives.ReadInt16LittleEndian(itemBonuses.Slice(12, 2));

		BinaryPrimitives.WriteInt16LittleEndian(outputStats.Slice(0, 2), atp);
		BinaryPrimitives.WriteInt16LittleEndian(outputStats.Slice(2, 2), dfp);
		BinaryPrimitives.WriteInt16LittleEndian(outputStats.Slice(4, 2), mst);
		BinaryPrimitives.WriteInt16LittleEndian(outputStats.Slice(6, 2), ata);
		BinaryPrimitives.WriteInt16LittleEndian(outputStats.Slice(8, 2), evp);
		BinaryPrimitives.WriteInt16LittleEndian(outputStats.Slice(10, 2), lck);

		for (int i = 0; i < 5; i++)
			BinaryPrimitives.WriteInt16LittleEndian(outputStats.Slice(12 + i * 2, 2), BinaryPrimitives.ReadInt16LittleEndian(unitBonuses.Slice(2 + i * 2, 2)));
	}

	private static PlayerCharacter? ResolveValidatedSlot(ReadOnlySpan<byte> payload) =>
		PlayerSubcommandValidator.CanApplyToTarget(payload)
			? PlayerCharacter.GetSlot(BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(2)))
			: null;

	private static short AddTruncatedDelta(short effectiveStat, short baseStat, float scalar)
	{
		int delta = FloatingPointMath.TruncateToInt32((double)baseStat * -(double)scalar);
		return unchecked((short)(effectiveStat + delta));
	}
}
