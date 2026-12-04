using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// Represents an 8-byte technique enhancement entry attached to an equipment slot (<c>0x00A96520</c> / <c>0x00A96400</c>).
/// </summary>
/// <param name="TechniqueId">Technique index boosted by this slot (<c>-1</c> when unused).</param>
/// <param name="FlagsMask">Bitmask merged into the technique modifier mask by <c>0x006E1ED0</c>.</param>
/// <param name="PowerBoost">Additive multiplier bonus summed by <c>0x006DED21</c> and <c>0x006E1D98</c>.</param>
public readonly record struct TechniqueBoostSlot(short TechniqueId, ushort FlagsMask, float PowerBoost)
{
	/// <summary>An empty boost slot with identifier <c>-1</c>.</summary>
	public static TechniqueBoostSlot Empty => new(-1, 0, 0.0f);
}

/// <summary>
/// Active 44-byte technique stat record populated by <see cref="TechniqueStatCalculator.CalculateStats"/> at <c>0x00A96650</c>.
/// </summary>
public sealed class TechniqueStatBlock
{
	/// <summary>Gets or sets the base range / Grants base power float at <c>+0x00</c>.</summary>
	public float Range { get; set; }

	/// <summary>Gets or sets the secondary radius / spread float at <c>+0x04</c>.</summary>
	public float Radius { get; set; }

	/// <summary>Gets or sets the power / support magnitude float at <c>+0x08</c>.</summary>
	public float Power { get; set; }

	/// <summary>Gets or sets the vertical or aux parameter float at <c>+0x0C</c>.</summary>
	public float AuxParam { get; set; }

	/// <summary>Gets or sets the effective TP cost at <c>+0x10</c>.</summary>
	public short TpCost { get; set; }

	/// <summary>Gets or sets the clamped cast-frame duration at <c>+0x12</c>.</summary>
	public short CastFrames { get; set; }

	/// <summary>Gets or sets the scaled secondary parameter word at <c>+0x14</c>.</summary>
	public short SecondaryValue { get; set; }

	/// <summary>Gets or sets the technique category / element identifier at <c>+0x16</c>.</summary>
	public short ElementType { get; set; }

	/// <summary>Gets or sets the halved beam/cone angle at <c>+0x18</c>.</summary>
	public int Angle { get; set; }

	/// <summary>Gets or sets the secondary angular spread at <c>+0x1C</c>.</summary>
	public int SpreadAngle { get; set; }

	/// <summary>Gets or sets the recovery-frame duration (minimum 10) at <c>+0x20</c>.</summary>
	public short RecoveryFrames { get; set; }

	/// <summary>Gets or sets the multi-target area byte at <c>+0x22</c>.</summary>
	public byte MultiTargetFlag { get; set; }

	/// <summary>Gets or sets the per-level TP growth percentage byte at <c>+0x23</c>.</summary>
	public byte TpGrowthPercent { get; set; }

	/// <summary>Gets or sets the base per-level power delta at <c>+0x24</c>.</summary>
	public short StepPower { get; set; }

	/// <summary>Gets or sets the stepped power tier increment at <c>+0x26</c>.</summary>
	public short StepPowerPerTier { get; set; }

	/// <summary>Gets or sets the per-level secondary increment at <c>+0x28</c>.</summary>
	public short StepSecondary { get; set; }

	/// <summary>Gets or sets the angular growth in degrees per 5 levels at <c>+0x2A</c>.</summary>
	public short StepAngleDegrees { get; set; }
}

/// <summary>
/// Per-character learned technique level and class cap tables stored at <c>actor + 1120</c>.
/// </summary>
public sealed class PlayerTechniqueLevels
{
	/// <summary>Gets the 19 learned base technique level bytes (<c>+72..+90</c>; <c>0xFF</c> = unlearned).</summary>
	public byte[] LearnedLevels { get; } = CreateFilledArray(TechniqueStatCalculator.TechniqueCount, 0xFF);

	/// <summary>Gets the 19 hard character class level caps (<c>+92..+110</c>).</summary>
	public byte[] ClassMaxLevels { get; } = CreateFilledArray(TechniqueStatCalculator.TechniqueCount, 29);

	/// <summary>Gets the 19 unit/equipment boosted level caps (<c>+112..+130</c>).</summary>
	public byte[] BoostedLevels { get; } = CreateFilledArray(TechniqueStatCalculator.TechniqueCount, 29);

	private static byte[] CreateFilledArray(int count, byte fill)
	{
		byte[] arr = new byte[count];
		Array.Fill(arr, fill);
		return arr;
	}
}

/// <summary>
/// Computes scaled technique statistics, battle-mode modifiers, class boosts, and equipment bonuses (<c>0x006DED21</c> family).
/// </summary>
public static class TechniqueStatCalculator
{
	/// <summary>Number of shipped techniques supported by the stat table (<c>0..18</c>).</summary>
	public const int TechniqueCount = 19;

	/// <summary>Number of player slots in the boost matrices (<c>0..3</c>).</summary>
	public const int PlayerSlotCount = 4;

	/// <summary>Number of equipment boost entries per player (<c>0..8</c>).</summary>
	public const int BoostSlotCount = 9;

	private const int BaseRecordSize = 44;

	private static readonly byte[] BaseTableData = Convert.FromBase64String(
		"AADcQgAAQEAAAMhCAAAgQQUABQAoAAEAVRUAAHEcAAAPAAGCMgAKABQABQAAAIJDAAAAQQAASEIAAAAAFAAHAGQAAQAAAAEAAAAAABQACkYaAAUAGQAAAAAAr0MAAAAAAADIQgAAIEEeAA0AhQABAHEcAAAAAAAAGQAKGRYACgAcAAUAAABIQgAAQEAAALRCAAAgQQQABQAjAAIAjiMAAAAAAAAPAAF4MgAeABkAFAAAAGZDAAAAAAAAyEIAAAAAGQAHAGQAAgBVVQAAAAAAACgACjIYAAoAGAAeAAAAyEMAAAAAAAAgQgAAAAAjAA0AagACAAAAAQAAAAAAGQAKFBMAAgAeAAAAAACgQgAAAAAAANxCAAAAAAYABQAsAAMAAAABAABAAAAPAAFuMgAKABgAAAAAAEhDAAAAAAAAoEIAACBBGQAHAGQAAwDjOAAAAEAAABQACjwWABQAGQAAAAAA4UMAAAAAAABIQgAAAAAjAA0AhgADAAAAAQAAQAAAGQAKHhAAFAAeAAAAAICTRAAAAAAAABZDAAAAAC0ADwCgAAMAAAABAABAAAAjAAFuSwAeAB4AAAAAAAAAAAAAAAAAcEIAAAAACgAFADwACgAAAAEAAEAAAB4ACmQBABkAHAAAAAAAAAAAAAAAAABIQgAAAAAKAAUAPAALAAAAAQAAQAAADwAKMgEABAAcAAAAAAAAAAAAAAAAAEhCAAAAAAoABQA8AAwAAAABAABAAAAPAAoyAQAEABwAAAAAAAAAAAAAAAAAcEIAAAAACgAFADwACQAAAAEAAEAAAB4ACmQBABkAHAAAAAAAAAAAAAAAAAAgQQAAAAAKABQAlgAOAAAAAAAAAAAAFAAAMgAAAAAAAAAAAABIQgAAAAAAAHBCAAAAAA8ABwAyAAYAAAAAAAAAAAAUAAp4BQAZAB4AAAAAAAAAAAAAAAAAcEIAAAAACgAHAFUABwAAAAAAAAAAABQACjIAABkAGgAAAAAAAAAAAAAAAADIQgAAAAAUAAoAlgAIAAAAAAAAAAAAHgABAAAAAAAAAAAAAADYQQAAAEAAAMhCAAAgQR4ADwCgAAUAcRwAAHEcAAAjAAFpAwAUABwACgA=");

	private static readonly byte[] HighLevelPowerTableData = Convert.FromBase64String(
		"q/9BAB4AKgByARUAg/8/AAAAKADWAQ8ABQA3AOL/JgAmAgkAeAU8AAoAAQAKAAEACgABAAoAAQAAAAAA7P8KAAAAAAAAAAAAKgACAA==");

	private static readonly byte[] BattleModifierTableData = Convert.FromBase64String(
		"zcxMPwAAQEDNzEw/AAAAQJqZGT8AAABAzcxMPwAAQECamRk/AAAAQM3MzD4AAABAAAAAPwAAgEDNzMw+AAAAQM3MzD4AAABAzczMPQAAAEAAAIA/AACgQAAAgD8AAKBAAACAPwAAoEAAAIA/AACgQAAAgD8AAIA/zczMPQAAoEAAAIA/AAAgQQAAgD8AAPBBmpmZPgAAoEA=");

	// Shipped class technique boost rows at 0x009691E0..0x00969360 referenced by 0x009CC550.
	private static readonly float[] ZeroClassBoostRow = new float[TechniqueCount];

	private static readonly float[] FomarClassBoostRow =
		[0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.5f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f, 1.0f, 1.0f, 0.0f, 0.0f];

	private static readonly float[] FonewmClassBoostRow =
		[0.0f, 0.3f, 0.3f, 0.0f, 0.3f, 0.3f, 0.0f, 0.3f, 0.3f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f];

	private static readonly float[] FonewearlClassBoostRow =
		[0.3f, 0.0f, 0.0f, 0.3f, 0.0f, 0.0f, 0.3f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 1.0f, 0.0f, 1.0f];

	private static readonly float[] FomarlClassBoostRow =
		[0.0f, 0.3f, 0.0f, 0.0f, 0.3f, 0.0f, 0.0f, 0.3f, 0.0f, 0.3f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f];

	private static readonly float[][] ClassBoostTable =
	[
		ZeroClassBoostRow, ZeroClassBoostRow, ZeroClassBoostRow, ZeroClassBoostRow,
		ZeroClassBoostRow, ZeroClassBoostRow, FomarClassBoostRow, FonewmClassBoostRow,
		FonewearlClassBoostRow, ZeroClassBoostRow, FomarlClassBoostRow, ZeroClassBoostRow,
	];

	private enum PowerScalingMode
	{
		None,
		ClampMinus4TimesStep,
		LevelDiv5TimesStep,
		LevelDiv5ThenBoostPrimary,
		BoostPowerOnly,
		ClampMinus4ThenBoost,
	}

	private readonly record struct TechniqueRule(
		PowerScalingMode PowerMode,
		bool ApplyStandardAdjustments,
		bool FixedRecoveryAt40,
		int RecoveryTierDivisor,
		bool UsesAngleGrowth,
		int MinLevelForMultiTarget);

	private static readonly TechniqueRule[] Rules =
	[
		new(PowerScalingMode.ClampMinus4TimesStep, true, false, 10, true, 0),    // 0: Foie
		new(PowerScalingMode.ClampMinus4TimesStep, true, true, 0, false, 0),     // 1: Gifoie
		new(PowerScalingMode.LevelDiv5TimesStep, true, false, 5, true, 0),       // 2: Rafoie
		new(PowerScalingMode.LevelDiv5TimesStep, true, false, 10, true, 0),      // 3: Barta
		new(PowerScalingMode.LevelDiv5TimesStep, true, false, 5, true, 0),       // 4: Gibarta
		new(PowerScalingMode.ClampMinus4TimesStep, true, false, 5, false, 0),    // 5: Rabarta
		new(PowerScalingMode.ClampMinus4TimesStep, true, false, 10, false, 0),   // 6: Zonde
		new(PowerScalingMode.LevelDiv5TimesStep, true, false, 5, false, 0),      // 7: Gizonde
		new(PowerScalingMode.LevelDiv5TimesStep, true, false, 5, false, 0),      // 8: Razonde
		new(PowerScalingMode.LevelDiv5ThenBoostPrimary, true, false, 5, false, 0), // 9: Grants
		new(PowerScalingMode.BoostPowerOnly, true, false, 5, false, 2),          // 10: Shifta
		new(PowerScalingMode.ClampMinus4ThenBoost, true, false, 10, false, 0),   // 11: Resta
		new(PowerScalingMode.ClampMinus4ThenBoost, true, false, 10, false, 0),   // 12: Anti
		new(PowerScalingMode.BoostPowerOnly, true, false, 5, false, 2),          // 13: Deband
		new(PowerScalingMode.None, false, false, 0, false, 0),                   // 14: Ryuker
		new(PowerScalingMode.BoostPowerOnly, true, false, 5, false, 2),          // 15: Jellen
		new(PowerScalingMode.BoostPowerOnly, true, false, 5, false, 1),          // 16: Zalure
		new(PowerScalingMode.None, false, false, 0, false, 0),                   // 17: Reverser
		new(PowerScalingMode.LevelDiv5TimesStep, true, false, 5, true, 0),       // 18: Megid
	];

	/// <summary>Gets or sets the active battle-mode enable flag at <c>0x00A942C0</c>.</summary>
	[OriginalGlobal(0x00A942C0)]
	public static int BattleModeFlag { get; set; }

	/// <summary>Gets or sets the challenge rule flag byte at <c>0x00A94290</c>.</summary>
	[OriginalGlobal(0x00A94290)]
	public static byte ChallengeRuleStateByte { get; set; }

	/// <summary>Gets the primary 4x9 equipment technique-boost matrix at <c>0x00A96520</c>.</summary>
	[OriginalGlobal(0x00A96520)]
	public static TechniqueBoostSlot[,] EquipmentBoosts { get; } = CreateEmptyBoostMatrix();

	/// <summary>Gets the secondary 4x9 technique-boost matrix at <c>0x00A96400</c>.</summary>
	[OriginalGlobal(0x00A96400)]
	public static TechniqueBoostSlot[,] SecondaryBoosts { get; } = CreateEmptyBoostMatrix();

	/// <summary>Gets or sets the first scalar reset by <c>0x006E2174</c> at <c>0x00A96640</c>.</summary>
	[OriginalGlobal(0x00A96640)]
	public static float Scalar6640 { get; set; } = 62500.0f;

	/// <summary>Gets or sets the second scalar reset by <c>0x006E2174</c> at <c>0x00A96644</c>.</summary>
	[OriginalGlobal(0x00A96644)]
	public static float Scalar6644 { get; set; } = 1.0f;

	/// <summary>Gets or sets the third scalar reset by <c>0x006E2174</c> at <c>0x00A96648</c>.</summary>
	[OriginalGlobal(0x00A96648)]
	public static float Scalar6648 { get; set; } = 8.0f;

	/// <summary>Gets or sets the fourth scalar reset by <c>0x006E2174</c> at <c>0x00A9664C</c>.</summary>
	[OriginalGlobal(0x00A9664C)]
	public static float Scalar664C { get; set; } = 1.5f;

	/// <summary>Gets the palette cone target priority values per technique ID (<c>0x009FF674</c>).</summary>
	[OriginalGlobal(0x009FF674)]
	public static IReadOnlyList<sbyte> PaletteTechniquePriorities { get; } =
	[
		3, 8, 11, 5, 10, 13, 4, 9, 12, 7, 21, 22, 19, 20, 0, 16, 17, 14, 6,
	];

	/// <summary>Gets the active scaled technique stat block at <c>0x00A96650</c>.</summary>
	[OriginalGlobal(0x00A96650)]
	public static TechniqueStatBlock CurrentStats { get; } = new();

	/// <summary>
	/// Resets all calculator-owned globals and boost tables to startup defaults.
	/// </summary>
	public static void ResetGlobals()
	{
		BattleModeFlag = 0;
		ChallengeRuleStateByte = 0;
		ResetBoostTables();
		CopyBaseRowIntoCurrent(0);
	}

	/// <summary>
	/// Validates a binary state byte, returning <c>0</c> whenever <paramref name="value"/> is two or greater.
	/// </summary>
	/// <param name="value">The state byte to validate.</param>
	/// <returns><paramref name="value"/> when <c>&lt; 2</c>; otherwise <c>0</c>.</returns>
	[Original(0x006A8EB0)]
	public static uint ValidateBinaryFlag(byte value) => value < 2 ? value : 0u;

	/// <summary>
	/// Returns whether Battle Mode stat scaling is currently active.
	/// </summary>
	/// <returns><see langword="true"/> when <see cref="BattleModeFlag"/> and <see cref="ChallengeRuleStateByte"/> both equal <c>1</c>.</returns>
	[Original(0x00687C48)]
	public static bool IsBattleModeActive() =>
		BattleModeFlag == 1 && (sbyte)ValidateBinaryFlag(ChallengeRuleStateByte) == 1;

	/// <summary>
	/// Looks up a class's innate additive multiplier for <paramref name="techniqueId"/> from <c>0x009CC550</c>.
	/// </summary>
	/// <param name="classId">The character class identifier byte.</param>
	/// <param name="techniqueId">The technique index (<c>0..18</c>).</param>
	/// <returns>The innate boost multiplier, or <c>0.0f</c> if out of range.</returns>
	[Original(0x006AD29C)]
	public static float GetClassBaseTechniqueBoost(sbyte classId, short techniqueId)
	{
		int clampedClass = IndexValidation.ValidateSmallIndex(classId);
		return (uint)techniqueId < TechniqueCount ? ClassBoostTable[clampedClass][techniqueId] : 0.0f;
	}

	/// <summary>
	/// Resolves the innate technique multiplier for <paramref name="player"/> when <paramref name="playerSlot"/> is active.
	/// </summary>
	/// <param name="player">The player character providing <see cref="PlayerCharacter.ClassId"/>.</param>
	/// <param name="playerSlot">The player slot index verified via <see cref="PlayerCharacter.GetSlot"/>.</param>
	/// <param name="techniqueId">The technique index.</param>
	/// <returns>The class multiplier, or <c>0.0</c> when the slot is unoccupied.</returns>
	[Original(0x0068C3DC)]
	public static double GetPlayerClassTechniqueBoost(PlayerCharacter player, short playerSlot, short techniqueId)
	{
		ArgumentNullException.ThrowIfNull(player);
		if (PlayerCharacter.GetSlot(playerSlot) is null)
			return 0.0;

		return GetClassBaseTechniqueBoost(player.ClassId, techniqueId);
	}

	/// <summary>
	/// Clamps negative integers up to zero while preserving positive values.
	/// </summary>
	/// <param name="value">The signed integer value.</param>
	/// <returns><paramref name="value"/> when positive; otherwise <c>0</c>.</returns>
	[Original(0x006E06D0)]
	public static int ClampNonNegative(int value) => value <= 0 ? 0 : value;

	/// <summary>
	/// Forwards technique stat calculation for <paramref name="playerSlot"/> to <see cref="CalculateStats"/> (<c>0x006DED14</c>).
	/// </summary>
	[Original(0x006DED14)]
	public static TechniqueStatBlock CalculateStatsForEntity(int techniqueId, int level, ushort playerSlot) =>
		CalculateStats(techniqueId, level, playerSlot);

	/// <summary>
	/// Clamps <paramref name="level"/> to <paramref name="maxLevel"/> unless unlearned (<c>255</c>) (<c>0x006AD060</c>).
	/// </summary>
	[Original(0x006AD060)]
	public static int ClampTechniqueLevel(byte level, byte maxLevel) =>
		level != 255 && level > maxLevel ? maxLevel : level;

	/// <summary>
	/// Returns the capped boosted level for <paramref name="techniqueId"/> (<c>0x006ACF08</c>).
	/// </summary>
	[Original(0x006ACF08)]
	public static int GetCappedBoostedTechniqueLevel(PlayerTechniqueLevels levels, short techniqueId)
	{
		ArgumentNullException.ThrowIfNull(levels);
		return ClampTechniqueLevel(levels.BoostedLevels[techniqueId], levels.ClassMaxLevels[techniqueId]);
	}

	/// <summary>
	/// Returns whether <paramref name="level"/> is within both <see cref="PlayerTechniqueLevels.ClassMaxLevels"/>
	/// and the boosted cap (<c>0x006ACEC8</c>).
	/// </summary>
	[Original(0x006ACEC8)]
	public static bool IsTechniqueLevelWithinCap(PlayerTechniqueLevels levels, short techniqueId, byte level)
	{
		ArgumentNullException.ThrowIfNull(levels);
		if (level == 255)
			return true;
		if (level > levels.ClassMaxLevels[techniqueId])
			return false;
		return level <= (byte)GetCappedBoostedTechniqueLevel(levels, techniqueId);
	}

	/// <summary>
	/// Returns whether <paramref name="techniqueId"/> resolves to unlearned (<c>0xFF</c>) (<c>0x006AD158</c>).
	/// </summary>
	[Original(0x006AD158)]
	public static bool IsTechniqueUnlearned(PlayerTechniqueLevels levels, short techniqueId) =>
		(byte)ResolveEffectiveTechniqueLevel(levels, techniqueId) == 0xFF;

	/// <summary>
	/// Resolves the effective usable technique level for <paramref name="techniqueId"/> (<c>0x006AD17C</c>).
	/// </summary>
	[Original(0x006AD17C)]
	public static int ResolveEffectiveTechniqueLevel(PlayerTechniqueLevels levels, short techniqueId)
	{
		ArgumentNullException.ThrowIfNull(levels);
		if (!PlayerSubcommandValidator.IsValidActionSlot(techniqueId))
			return 0;

		byte learned = levels.LearnedLevels[techniqueId];
		if (!IsTechniqueLevelWithinCap(levels, techniqueId, learned))
			learned = 29;

		byte maxAllowed = (byte)GetCappedBoostedTechniqueLevel(levels, techniqueId);
		return ClampTechniqueLevel(learned, maxAllowed);
	}

	/// <summary>
	/// Populates <see cref="CurrentStats"/> with scaled stats for <paramref name="techniqueId"/> at <paramref name="level"/>.
	/// </summary>
	/// <param name="techniqueId">The technique index (<c>0..18</c>).</param>
	/// <param name="level">Zero-based technique level (<c>0..29</c>).</param>
	/// <param name="playerSlot">The player slot index (<c>0..3</c>), or <c>0xFFFF</c> to skip equipment/class boosts.</param>
	/// <returns><see cref="CurrentStats"/> populated with the computed fields.</returns>
	[Original(0x006DED21)]
	public static TechniqueStatBlock CalculateStats(int techniqueId, int level, ushort playerSlot)
	{
		int cappedForRecovery = level < 15 ? level : 15;
		int clampedLevel = Math.Clamp(level, 0, 29);

		CopyBaseRowIntoCurrent(techniqueId);
		if (techniqueId is not (14 or 17))
			CurrentStats.TpCost = (short)(int)(CurrentStats.TpCost + clampedLevel * ((double)CurrentStats.TpGrowthPercent / 100.0));

		TechniqueRule rule = Rules[techniqueId];
		double powerAccumulator = CurrentStats.Power;
		switch (rule.PowerMode)
		{
			case PowerScalingMode.ClampMinus4TimesStep:
				CurrentStats.Power = (float)(ClampNonNegative(clampedLevel - 4) * CurrentStats.StepPowerPerTier + CurrentStats.Power);
				break;
			case PowerScalingMode.LevelDiv5TimesStep:
				CurrentStats.Power = (float)(clampedLevel / 5 * CurrentStats.StepPowerPerTier + CurrentStats.Power);
				break;
			case PowerScalingMode.LevelDiv5ThenBoostPrimary:
				CurrentStats.Power = (float)(clampedLevel / 5 * CurrentStats.StepPowerPerTier + CurrentStats.Power);
				CurrentStats.Range = (float)((SumTechniqueBoost(techniqueId, playerSlot) + 1.0f) * CurrentStats.Range);
				break;
			case PowerScalingMode.BoostPowerOnly:
				CurrentStats.Power = (float)((SumTechniqueBoost(techniqueId, playerSlot) + 1.0f) * CurrentStats.Power);
				break;
			case PowerScalingMode.ClampMinus4ThenBoost:
				powerAccumulator = ClampNonNegative(clampedLevel - 4) * CurrentStats.StepPowerPerTier + CurrentStats.Power;
				double effectiveBase = playerSlot < PlayerSlotCount ? (float)powerAccumulator : powerAccumulator;
				CurrentStats.Power = (float)(effectiveBase * (SumTechniqueBoost(techniqueId, playerSlot) + 1.0f));
				break;
		}

		int castFrames;
		int angle = CurrentStats.Angle;
		int recovery;
		if (rule.ApplyStandardAdjustments)
		{
			if (IsBattleModeActive())
				CurrentStats.TpCost = (short)(int)(CurrentStats.TpCost * ReadBattleTpMult(techniqueId));

			castFrames = (short)ClampNonNegative(CurrentStats.CastFrames - ClampNonNegative(clampedLevel - 4));
			CurrentStats.SecondaryValue = (short)(CurrentStats.SecondaryValue + clampedLevel * CurrentStats.StepSecondary);
			recovery = rule.FixedRecoveryAt40
				? (short)40
				: (short)(CurrentStats.RecoveryFrames + -5 * (cappedForRecovery / rule.RecoveryTierDivisor));
			CurrentStats.RecoveryFrames = (short)recovery;

			if (rule.UsesAngleGrowth)
				angle += clampedLevel / 5 * (int)(CurrentStats.StepAngleDegrees * 65536.0f / 360.0f);

			if (rule.MinLevelForMultiTarget > 0 && clampedLevel < rule.MinLevelForMultiTarget)
				CurrentStats.MultiTargetFlag = 0;
		}
		else
		{
			castFrames = CurrentStats.CastFrames;
			recovery = CurrentStats.RecoveryFrames;
		}

		CurrentStats.Angle = angle / 2;
		if (recovery <= 0)
			CurrentStats.RecoveryFrames = 10;
		if (castFrames <= 0)
			castFrames = 0;
		CurrentStats.CastFrames = (short)castFrames;
		return CurrentStats;
	}

	/// <summary>
	/// Computes the effective display power for a technique and level, using the high-level table outside Battle Mode at level 15+.
	/// </summary>
	/// <param name="techniqueId">The technique index (<c>0..18</c>).</param>
	/// <param name="level">Zero-based technique level (<c>0..29</c>).</param>
	/// <returns>The effective technique power, or <c>0.0</c> if either index is out of range.</returns>
	[Original(0x006DEC5C)]
	public static double GetEffectivePower(uint techniqueId, int level)
	{
		if (techniqueId > 18 || (uint)level > 29)
			return 0.0;

		if (level >= 15 && !IsBattleModeActive())
		{
			int offset = (int)techniqueId * 4;
			short tableBase = BinaryPrimitives.ReadInt16LittleEndian(HighLevelPowerTableData.AsSpan(offset));
			short tableStep = BinaryPrimitives.ReadInt16LittleEndian(HighLevelPowerTableData.AsSpan(offset + 2));
			return (float)(level * tableStep + tableBase);
		}

		TechniqueStatBlock stats = CalculateStats((int)techniqueId, level, ushort.MaxValue);
		float power = (float)(level * stats.StepPower + (double)stats.Range);
		return IsBattleModeActive()
			? (float)(power * ReadBattlePowerMult((int)techniqueId))
			: power;
	}

	/// <summary>
	/// Writes an equipment technique boost entry into <see cref="EquipmentBoosts"/> for the given player and item slot.
	/// </summary>
	/// <param name="playerSlot">The player slot index (<c>0..3</c>).</param>
	/// <param name="slotIndex">The equipment boost slot index (<c>0..8</c>).</param>
	/// <param name="entry">The boost entry to store.</param>
	[Original(0x006E1D40)]
	public static void SetEquipmentBoost(ushort playerSlot, int slotIndex, in TechniqueBoostSlot entry)
	{
		if (playerSlot >= PlayerSlotCount || slotIndex >= BoostSlotCount)
			return;

		EquipmentBoosts[playerSlot, slotIndex] = entry;
	}

	/// <summary>
	/// Returns the combined equipment and class additive power multiplier for <paramref name="techniqueId"/> on <paramref name="playerSlot"/>.
	/// </summary>
	/// <param name="techniqueId">The technique index.</param>
	/// <param name="playerSlot">The player slot index.</param>
	/// <returns>The summed additive multiplier (e.g. <c>0.3</c> for +30%).</returns>
	[Original(0x006E1D98)]
	public static double GetTotalPowerBoost(int techniqueId, ushort playerSlot) =>
		SumTechniqueBoost(techniqueId, playerSlot);

	/// <summary>
	/// Computes the combined technique behavior bitmask from class bonuses and equipment slots.
	/// </summary>
	/// <param name="techniqueId">The technique index.</param>
	/// <param name="playerSlot">The player slot index.</param>
	/// <returns>The accumulated integer/bitmask flags, or <c>0</c> if <paramref name="playerSlot"/> is out of range.</returns>
	[Original(0x006E1ED0)]
	public static int GetTechniqueFlagMask(int techniqueId, ushort playerSlot)
	{
		if (playerSlot >= PlayerSlotCount)
			return 0;

		int mask = 0;
		for (int i = 0; i < BoostSlotCount; i++)
		{
			PlayerCharacter? player = PlayerCharacter.GetSlot(playerSlot);
			if (player is not null)
			{
				double classBoost = GetPlayerClassTechniqueBoost(player, (short)playerSlot, (short)techniqueId);
				mask = (int)(long)(classBoost + (uint)mask);
				if (techniqueId == 18 && classBoost == 1.0f)
					mask |= 1;
			}

			TechniqueBoostSlot slot = EquipmentBoosts[playerSlot, i];
			if (techniqueId == slot.TechniqueId)
				mask |= slot.FlagsMask;
		}

		return mask;
	}

	/// <summary>
	/// Computes the technique stats and classifies the active boost tier (<c>0..3</c>) when <paramref name="level"/> is at least <c>2</c>.
	/// </summary>
	/// <param name="techniqueId">The technique index (<c>0..18</c>).</param>
	/// <param name="level">Zero-based technique level.</param>
	/// <param name="playerSlot">The player slot index.</param>
	/// <returns><c>0</c> if <paramref name="level"/> &lt; 2; <c>1</c> if total boost &lt; 1.0; <c>2</c> if &lt; 2.0; <c>3</c> otherwise.</returns>
	[Original(0x006E1FC8)]
	public static int GetBoostTier(int techniqueId, uint level, ushort playerSlot)
	{
		CalculateStats(techniqueId, (int)level, playerSlot);
		if (level < 2)
			return 0;

		float total = SumTechniqueBoost(techniqueId, playerSlot);
		if (total < 1.0f)
			return 1;
		return total >= 2.0f ? 3 : 2;
	}

	/// <summary>
	/// Clears both equipment boost matrices and resets the four technique range/rate scalars to their defaults.
	/// </summary>
	[Original(0x006E2174)]
	public static void ResetBoostTables()
	{
		Scalar6640 = 62500.0f;
		Scalar6644 = 1.0f;
		Scalar6648 = 8.0f;
		Scalar664C = 1.5f;

		for (int p = 0; p < PlayerSlotCount; p++)
		{
			for (int s = 0; s < BoostSlotCount; s++)
			{
				EquipmentBoosts[p, s] = TechniqueBoostSlot.Empty;
				SecondaryBoosts[p, s] = TechniqueBoostSlot.Empty;
			}
		}
	}

	private static float SumTechniqueBoost(int techniqueId, ushort playerSlot)
	{
		float total = 0.0f;
		if (playerSlot >= PlayerSlotCount)
			return total;

		for (int s = 0; s < BoostSlotCount; s++)
		{
			TechniqueBoostSlot entry = EquipmentBoosts[playerSlot, s];
			if (entry.TechniqueId == techniqueId)
				total += entry.PowerBoost;
		}

		PlayerCharacter? player = PlayerCharacter.GetSlot(playerSlot);
		if (player is not null)
			total = (float)(GetPlayerClassTechniqueBoost(player, (short)playerSlot, (short)techniqueId) + total);

		return total;
	}

	private static void CopyBaseRowIntoCurrent(int techniqueId)
	{
		ReadOnlySpan<byte> row = BaseTableData.AsSpan(techniqueId * BaseRecordSize, BaseRecordSize);
		CurrentStats.Range = BinaryPrimitives.ReadSingleLittleEndian(row);
		CurrentStats.Radius = BinaryPrimitives.ReadSingleLittleEndian(row.Slice(4));
		CurrentStats.Power = BinaryPrimitives.ReadSingleLittleEndian(row.Slice(8));
		CurrentStats.AuxParam = BinaryPrimitives.ReadSingleLittleEndian(row.Slice(12));
		CurrentStats.TpCost = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(16));
		CurrentStats.CastFrames = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(18));
		CurrentStats.SecondaryValue = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(20));
		CurrentStats.ElementType = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(22));
		CurrentStats.Angle = BinaryPrimitives.ReadInt32LittleEndian(row.Slice(24));
		CurrentStats.SpreadAngle = BinaryPrimitives.ReadInt32LittleEndian(row.Slice(28));
		CurrentStats.RecoveryFrames = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(32));
		CurrentStats.MultiTargetFlag = row[34];
		CurrentStats.TpGrowthPercent = row[35];
		CurrentStats.StepPower = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(36));
		CurrentStats.StepPowerPerTier = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(38));
		CurrentStats.StepSecondary = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(40));
		CurrentStats.StepAngleDegrees = BinaryPrimitives.ReadInt16LittleEndian(row.Slice(42));
	}

	private static float ReadBattlePowerMult(int techniqueId) =>
		BinaryPrimitives.ReadSingleLittleEndian(BattleModifierTableData.AsSpan(techniqueId * 8));

	private static float ReadBattleTpMult(int techniqueId) =>
		BinaryPrimitives.ReadSingleLittleEndian(BattleModifierTableData.AsSpan(techniqueId * 8 + 4));

	private static TechniqueBoostSlot[,] CreateEmptyBoostMatrix()
	{
		TechniqueBoostSlot[,] matrix = new TechniqueBoostSlot[PlayerSlotCount, BoostSlotCount];
		for (int p = 0; p < PlayerSlotCount; p++)
			for (int s = 0; s < BoostSlotCount; s++)
				matrix[p, s] = TechniqueBoostSlot.Empty;
		return matrix;
	}
}
