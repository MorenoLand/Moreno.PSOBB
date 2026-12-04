using System.Buffers.Binary;
using PsoBB.Data;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// Accumulates battle-mode damage and hit scores updated by <see cref="MagicDamageCalculator.AccumulateBattleScore"/> (<c>0x006A9078</c>).
/// </summary>
public sealed class BattleScoreTracker
{
	/// <summary>Gets or sets the weighted damage score (<c>+0x00</c>).</summary>
	public float WeightedScore { get; set; }

	/// <summary>Gets or sets the unscaled cumulative damage (<c>+0x04</c>).</summary>
	public float RawTotal { get; set; }

	/// <summary>Gets or sets the standard target multiplier (<c>+0x08</c>).</summary>
	public float NormalMultiplier { get; set; } = 1.0f;

	/// <summary>Gets or sets the flagged (<c>0x10000000</c>) target multiplier (<c>+0x0C</c>).</summary>
	public float BonusMultiplier { get; set; } = 1.0f;
}

/// <summary>
/// Optional spatial damage descriptor passed as <c>a5</c> to <see cref="MagicDamageCalculator.ApplyTechniqueDamage"/>.
/// </summary>
public sealed class CombatHitSource
{
	/// <summary>Gets or sets collision/hit flags (<c>+0x18</c>, tested against <c>0x2000080</c>).</summary>
	public uint HitFlags { get; set; }

	/// <summary>Gets or sets the world hit origin (<c>+0x1C..+0x24</c>).</summary>
	public Vector3 Origin { get; set; }
}

/// <summary>
/// One 44-byte hitbox entry attached to a target actor (<c>+0xA4</c> array, count at <c>+0xA8</c>) scanned by <c>0x007732B8</c>.
/// </summary>
public sealed class CombatHitboxEntry
{
	/// <summary>Gets or sets local offset coordinates of the hitbox sphere (<c>+0x00..+0x08</c>).</summary>
	public Vector3 LocalCenter { get; set; }

	/// <summary>Gets or sets the hitbox collision radius (<c>+0x0C</c>).</summary>
	public float Radius { get; set; }

	/// <summary>Gets or sets collision/hit flags (<c>+0x18</c>, bit <c>0x4000000</c> = struck this swing).</summary>
	public uint HitFlags { get; set; }

	/// <summary>Gets or sets the world hit origin (<c>+0x1C..+0x24</c>).</summary>
	public Vector3 Origin { get; set; }

	/// <summary>Gets or sets per-part defense mitigation offset (<c>+0x28</c>).</summary>
	public float PartDefenseOffset { get; set; }
}

/// <summary>
/// Combat actor state shared between players, NPCs, and enemies during damage calculation (<c>0x00773AFC</c>).
/// </summary>
public sealed class CombatDamageActor
{
	/// <summary>Gets or sets the 16-bit entity identifier (<c>+0x1C</c>).</summary>
	public ushort EntityId { get; set; }

	/// <summary>Gets or sets the subtype / group tag (<c>+0x28</c>) checked in Episode 2 friendly-fire guards.</summary>
	public ushort GroupId { get; set; }

	/// <summary>Gets or sets the secondary entity/team tag (<c>+0x2C</c>) forwarded in <c>0xC6</c> Master's EXP packets.</summary>
	public ushort EnemySubId { get; set; }

	/// <summary>Gets or sets combat state flags (<c>+0x30</c>).</summary>
	public uint StateFlags { get; set; }

	/// <summary>Gets or sets the actor's world position (<c>+0x38..+0x40</c>).</summary>
	public Vector3 Position { get; set; }

	/// <summary>Gets or sets the actor's vertical Y-axis orientation angle in 16-bit turns (<c>+0x60</c> = 96).</summary>
	public int Yaw { get; set; }

	/// <summary>Gets or sets active hitbox entries (<c>+0xA4 / +0xA8</c>) evaluated by <c>0x007732B8</c>.</summary>
	public List<CombatHitboxEntry> Hitboxes { get; } = [];

	/// <summary>Gets the 3 weapon attribute-percentage pairs (<c>+0x110..+0x115</c>: Native=1, A.Beast=2, Machine=3, Dark=4).</summary>
	public (byte Kind, sbyte Percent)[] WeaponAttributes { get; } = new (byte, sbyte)[3];

	/// <summary>Gets or sets the attacker MST/power bonus read from <c>[+0x2B4] + 2</c> (used when non-zero).</summary>
	public short? AttackerMstBonus { get; set; }

	/// <summary>Gets or sets the level value read from <c>[+0x2B4] + 24</c> by <c>0x0069B4F0</c>.</summary>
	public int CharacterLevel { get; set; }

	/// <summary>Gets or sets maximum HP (<c>+0x2BC</c>).</summary>
	public short MaxHp { get; set; }

	/// <summary>Gets or sets maximum TP (<c>+0x2BE</c>).</summary>
	public short MaxTp { get; set; }

	/// <summary>Gets or sets the weapon special kind id (<c>+0x116</c> = 278: <c>1..13</c>).</summary>
	public short SpecialKind { get; set; }

	/// <summary>Gets or sets the weapon special intensity / power parameter (<c>+0x118</c> = 280).</summary>
	public short SpecialPower { get; set; }

	/// <summary>Gets or sets template dark/status susceptibility (<c>[+0x2B4] + 14</c>) read by Freeze/Bind/Confusion specials.</summary>
	public short? TemplateStatusResist { get; set; }

	/// <summary>Gets or sets EXP reward granted on Master's/Lord's/King's kill/hit (<c>[+0x2B4] + 28</c>).</summary>
	public int ExpReward { get; set; }

	/// <summary>Gets or sets carried Meseta spent by Charge special (<c>[+0x2B4] + 32</c>).</summary>
	public int Meseta { get; set; }

	/// <summary>Gets or sets baseline minimum ATP (<c>+0x2C4</c> = 708).</summary>
	public short BaseAtpMin { get; set; }

	/// <summary>Gets or sets baseline ATP spread range (<c>+0x2C6</c> = 710).</summary>
	public short BaseAtpRange { get; set; }

	/// <summary>Gets or sets baseline EVP (<c>+0x2C8</c> = 712).</summary>
	public short BaseEvp { get; set; }

	/// <summary>Gets or sets baseline DFP (<c>+0x2CA</c> = 714).</summary>
	public short BaseDfp { get; set; }

	/// <summary>Gets or sets current minimum ATP (<c>+0x2CC</c> = 716).</summary>
	public short AtpMin { get; set; }

	/// <summary>Gets or sets current ATP variance range (<c>+0x2CE</c> = 718).</summary>
	public short AtpRange { get; set; }

	/// <summary>Gets or sets current EVP (<c>+0x2D0</c> = 720).</summary>
	public short Evp { get; set; }

	/// <summary>Gets or sets current DFP (<c>+0x2D2</c> = 722).</summary>
	public short Dfp { get; set; }

	/// <summary>Gets or sets current ATA (<c>+0x2D4</c> = 724) used in physical accuracy checks.</summary>
	public short Ata { get; set; }

	/// <summary>Gets or sets attacker LCK (<c>+0x2D6</c> = 726) used for critical hit chance.</summary>
	public short Luck { get; set; }

	/// <summary>Gets or sets bonus weapon Fire ATP (<c>+0x2EC</c> = 748).</summary>
	public short WeaponElementFire { get; set; }

	/// <summary>Gets or sets bonus weapon Thunder ATP (<c>+0x2EE</c> = 750).</summary>
	public short WeaponElementThunder { get; set; }

	/// <summary>Gets or sets bonus weapon Ice ATP (<c>+0x2F0</c> = 752).</summary>
	public short WeaponElementIce { get; set; }

	/// <summary>Gets or sets bonus weapon Dark ATP (<c>+0x2F2</c> = 754).</summary>
	public short WeaponElementDark { get; set; }

	/// <summary>Gets or sets bonus weapon Light ATP (<c>+0x2F4</c> = 756).</summary>
	public short WeaponElementLight { get; set; }

	/// <summary>Gets or sets equipped weapon base ATP (<c>*[+0x31C]</c>).</summary>
	public short WeaponBaseAtp { get; set; }

	/// <summary>Gets or sets equipped weapon collision reach radius (<c>[+0x31C] + 8</c>) scanned by <c>0x00772C08</c> / <c>0x00772E60</c>.</summary>
	public float WeaponHitRange { get; set; }

	/// <summary>Gets or sets equipped weapon half-cone angle in 16-bit turns (<c>[+0x31C] + 12</c>).</summary>
	public int WeaponHitConeAngle { get; set; }

	/// <summary>Gets or sets equipped shield physical dodge stat (<c>[+0x324] + 10</c>) read by <c>0x00773A44</c>.</summary>
	public short ShieldPhysicalDodgeStat { get; set; }

	/// <summary>Gets or sets non-zero shield/unit range-penalty bypass word (<c>[+0x324] + 6</c>) checked by <c>0x007730EC</c>.</summary>
	public short ShieldIgnoreRangePenalty { get; set; }

	/// <summary>Gets or sets recorded raw attacker id (<c>+0x2D8</c>).</summary>
	public ushort RecordedAttackerId { get; set; }

	/// <summary>Gets or sets recorded validated player attacker id (<c>+0x2DA</c>).</summary>
	public ushort RecordedPlayerAttackerId { get; set; }

	/// <summary>Gets or sets owner/master entity id used in Battle Mode score attribution (<c>+0x2DC</c> / <c>+0x2DC = 732</c>).</summary>
	public ushort OwnerMasterEntityId { get; set; } = ushort.MaxValue;

	/// <summary>Gets or sets whether this actor is a proxy/summon using <c>0x009C605C</c> vtable forwarding in <c>0x006917A4</c>.</summary>
	public bool IsSummonedProxy { get; set; }

	/// <summary>Gets or sets hit-reaction flags (<c>+0x2E0</c>, bit <c>4</c> marked on HP damage).</summary>
	public uint HitReactionFlags { get; set; }

	/// <summary>Gets or sets the element/hit-kind index for impact particle selection (<c>+0x2E8</c>: 1, 2, 4, or 8).</summary>
	public uint HitImpactKind { get; set; }

	/// <summary>Gets or sets fire resistance (<c>+0x2F6</c>).</summary>
	public short ResistFire { get; set; }

	/// <summary>Gets or sets thunder resistance (<c>+0x2F8</c>).</summary>
	public short ResistThunder { get; set; }

	/// <summary>Gets or sets ice resistance (<c>+0x2FA</c>).</summary>
	public short ResistIce { get; set; }

	/// <summary>Gets or sets dark resistance (<c>+0x2FC</c>).</summary>
	public short ResistDark { get; set; }

	/// <summary>Gets or sets light resistance (<c>+0x2FE</c>).</summary>
	public short ResistLight { get; set; }

	/// <summary>Gets or sets default fallback hit origin (<c>+0x300..+0x308</c>).</summary>
	public Vector3 DefaultHitOrigin { get; set; }

	/// <summary>Gets or sets equipped shield block stat (<c>[+0x324] + 8</c>).</summary>
	public short ShieldBlockStat { get; set; }

	/// <summary>Gets or sets equipped shield special-proc boost (<c>[+0x324] + 0</c>) read by <c>0x00777174</c>.</summary>
	public short ShieldSpecialBoost { get; set; }

	/// <summary>Gets or sets equipped shield dark-proc boost (<c>[+0x324] + 2</c>) read by <c>0x007770A0</c>.</summary>
	public short ShieldDarkBoost { get; set; }

	/// <summary>Gets or sets actor combat role / action state (<c>+0x32C</c>: 1=local player, 2=downed, 3=trap).</summary>
	public short ActionState { get; set; }

	/// <summary>Gets or sets current HP (<c>+0x334</c>).</summary>
	public short CurrentHp { get; set; }

	/// <summary>Gets or sets current TP (<c>+0x336</c>).</summary>
	public short CurrentTp { get; set; }

	/// <summary>Gets the 13 equipment slots stored at <c>+0xDF8</c> (<c>3576</c>) queried by <c>0x0069792C</c>.</summary>
	public InventoryItemData?[] EquippedItems { get; } = new InventoryItemData?[13];

	/// <summary>Gets or sets the non-zero bypass flag at <c>+0x8FC</c> (2300) for PvP status techniques.</summary>
	public int PvpStatusOverride { get; set; }

	/// <summary>Gets or sets the attached PRNG state (<c>+0x168</c> = <c>this + 90</c> dwords) read by <c>0x007751B0</c>.</summary>
	public PrcCipher? CombatPrng { get; set; }

	/// <summary>Gets or sets primary collider entry flags (<c>[+0xA4] + 0x18</c>) inspected by <c>0x00693844</c>.</summary>
	public uint PrimaryColliderFlags { get; set; }

	/// <summary>Gets or sets the wall-slide lookahead target vector (<c>+0x404..+0x40C</c> = <c>1028</c>).</summary>
	public Vector3 LookaheadTarget { get; set; }

	/// <summary>Gets or sets the forward movement step speed (<c>+0x6B8</c> = <c>1720</c>).</summary>
	public float ForwardStepSpeed { get; set; }

	/// <summary>Gets or sets navigation/boundary state flags (<c>+0x33C</c> = <c>828</c>).</summary>
	public uint NavigationFlags { get; set; }

	/// <summary>Gets or sets minimum squared planar distance from <see cref="BoundaryAnchor"/> (<c>+0x810</c> = <c>2064</c>).</summary>
	public float BoundaryMinDistanceSquared { get; set; }

	/// <summary>Gets or sets boundary anchor coordinates (<c>+0x814..+0x81C</c> = <c>2068..2072</c>).</summary>
	public Vector3 BoundaryAnchor { get; set; }

	/// <summary>Gets or sets optional virtual movement-position validation hook (<c>vtable + 60</c>) invoked by <c>0x00693844</c>.</summary>
	public Func<CombatDamageActor, Vector3, bool>? OnValidateMovePosition { get; set; }

	/// <summary>Gets the learned &amp; capped technique level tables (<c>+1120</c>) queried by <c>0x006AD17C</c> / <c>0x007A19C0</c>.</summary>
	public PlayerTechniqueLevels TechniqueLevels { get; } = new();

	/// <summary>Gets or sets the target-cone trap override flag word (<c>+576</c> dwords = <c>+0x900</c>) read by <c>0x00691570</c>.</summary>
	public int TargetConeOverride { get; set; }

	/// <summary>Gets or sets the optional battle-mode score tracker allocated for this actor.</summary>
	public BattleScoreTracker? BattleScore { get; set; }

	/// <summary>Callback invoked when Freeze procs (<c>vtable + 200</c>).</summary>
	public Action<CombatHitSource?>? OnApplyFreeze { get; set; }

	/// <summary>Callback invoked when Shock procs (<c>vtable + 204</c>).</summary>
	public Action? OnApplyShock { get; set; }

	/// <summary>Callback invoked for special cases <c>15..18</c> (<c>vtable + 184..196</c>).</summary>
	public Action<int>? OnSpecialEffect { get; set; }

	/// <summary>Callback invoked on Anti (mode 3 at <c>+208</c> vs general at <c>+236</c>).</summary>
	public Action<bool, int>? OnAntiCure { get; set; }

	/// <summary>Callback invoked on Ryuker/Reverser special <c>+264</c>.</summary>
	public Action? OnReviveEffect { get; set; }

	/// <summary>Callback invoked on Shifta/Deband/Jellen/Zalure (<c>vtable + 284..296</c> and <c>+212/+216</c>).</summary>
	public Action<int, float>? OnSupportTech { get; set; }

	/// <summary>Callback invoked on case 20 (<c>vtable + 232</c>).</summary>
	public Action<float>? OnSpecial20 { get; set; }

	/// <summary>Callback invoked for post-hit state updates (<c>vtable + 304</c>).</summary>
	public Action<int>? OnPostHit { get; set; }

	/// <summary>Callback invoked when local player recoil applies (<c>vtable + 308</c>).</summary>
	public Action<float>? OnPlayerRecoil { get; set; }

	/// <summary>Optional virtual level query (<c>vtable + 56</c>) used by Flame and Shock specials; defaults to <see cref="CharacterLevel"/>.</summary>
	public Func<int>? GetLevelProvider { get; set; }

	/// <summary>Callback invoked when EXP is awarded (<c>vtable + 52</c>).</summary>
	public Action<int>? OnGainExp { get; set; }

	/// <summary>Callback invoked when weapon special hit-flash executes (<c>vtable + 92</c>); returns status acceptance (&gt;= 1.0 allows Master's EXP).</summary>
	public Func<CombatDamageActor, float, double>? OnSpecialFlash { get; set; }

	/// <summary>Callback invoked when Bind/Arrest confusion procs (<c>vtable + 188</c>).</summary>
	public Action? OnApplyConfusion { get; set; }

	/// <summary>Callback invoked when Anti clears active status bit <c>0x40</c> (<c>vtable + 208</c> in <c>0x007787DC</c>).</summary>
	public Action? OnAntiCureStatus { get; set; }

	/// <summary>Callback invoked when active Shifta/Deband/Jellen/Zalure buff/debuff ticks (<c>vtable + 284..296</c>, arg 9/11/10/12).</summary>
	public Action<int>? OnBuffTickVisual { get; set; }

	/// <summary>Callback invoked on melee cone confirmation (<c>vtable + 108</c> in <c>0x00772E60</c>).</summary>
	public Func<CombatDamageActor, int, int, bool>? OnConfirmMeleeHit { get; set; }

	/// <summary>Callback invoked when <c>0x0077758C</c> delegates hitbox hit evaluation (<c>vtable + 112</c>).</summary>
	public Func<CombatDamageActor?, int, int, bool>? OnEvaluateHitbox { get; set; }

	/// <summary>Callback invoked when <c>0x007775EC</c> delegates attack accuracy validation (<c>vtable + 116</c>).</summary>
	public Func<CombatDamageActor, int, bool>? OnEvaluateAttackHit { get; set; }

	/// <summary>Gets or sets the status flag mirror updated as <c>StateFlags &amp; 0x3F</c> at <c>+0x338</c> (824).</summary>
	public uint StatusFlagsMirror { get; set; }

	/// <summary>Gets or sets secondary status slot id (<c>+0x25C</c> = 604).</summary>
	public int SecondaryStatusKind { get; set; }

	/// <summary>Gets or sets secondary status scalar (<c>+0x260</c> = 608).</summary>
	public float SecondaryStatusScalar { get; set; }

	/// <summary>Gets or sets secondary status countdown timer (<c>+0x264</c> = 612).</summary>
	public int SecondaryStatusTimer { get; set; }

	/// <summary>Gets or sets primary status slot id (<c>+0x268</c> = 616).</summary>
	public int PrimaryStatusKind { get; set; }

	/// <summary>Gets or sets primary status scalar (<c>+0x26C</c> = 620).</summary>
	public float PrimaryStatusScalar { get; set; }

	/// <summary>Gets or sets primary status countdown timer (<c>+0x270</c> = 624).</summary>
	public int PrimaryStatusTimer { get; set; }

	/// <summary>Gets or sets Shifta/Jellen ATP buff/debuff kind (<c>+0x274</c> = 628).</summary>
	public int AtpBuffKind { get; set; }

	/// <summary>Gets or sets Shifta/Jellen ATP modifier scalar (<c>+0x278</c> = 632).</summary>
	public float AtpBuffScalar { get; set; }

	/// <summary>Gets or sets Shifta/Jellen remaining frames (<c>+0x27C</c> = 636).</summary>
	public int AtpBuffTimer { get; set; }

	/// <summary>Gets or sets Deband/Zalure DFP buff/debuff kind (<c>+0x280</c> = 640).</summary>
	public int DfpBuffKind { get; set; }

	/// <summary>Gets or sets Deband/Zalure DFP modifier scalar (<c>+0x284</c> = 644).</summary>
	public float DfpBuffScalar { get; set; }

	/// <summary>Gets or sets Deband/Zalure remaining frames (<c>+0x288</c> = 648).</summary>
	public int DfpBuffTimer { get; set; }

	/// <summary>Gets or sets auxiliary status word 0 (<c>+0x28C</c> = 652).</summary>
	public int AuxStatus0 { get; set; }

	/// <summary>Gets or sets auxiliary status word 1 (<c>+0x290</c> = 656).</summary>
	public int AuxStatus1 { get; set; }

	/// <summary>Gets or sets auxiliary countdown timer cleared when bit <c>0x4000</c> expires (<c>+0x294</c> = 660).</summary>
	public int AuxStatusTimer { get; set; }

	/// <summary>Gets or sets locomotion destination target coordinates (<c>+0x2A4..+0x2AC</c> = 676..684).</summary>
	public Vector3 TargetPosition { get; set; }

	/// <summary>Gets or sets pending integration velocity vector (<c>+0x30C..+0x314</c> = 780..788).</summary>
	public Vector3 Velocity { get; set; }

	/// <summary>Gets or sets floor collision mask word (<c>+0x250</c> = 592) passed to floor probes.</summary>
	public uint FloorSearchMask { get; set; }

	/// <summary>Gets or sets template knockback resistance subtracted from <c>20.0f</c> (<c>[+0x2B4] + 20</c>).</summary>
	public float KnockbackResist { get; set; }

	/// <summary>Gets or sets whether a template block (<c>+0x2B4</c>) is attached for knockback calculation.</summary>
	public bool HasKnockbackTemplate { get; set; } = true;

	/// <summary>Gets or sets wander anchor home coordinates (<c>+0x50..+0x58</c> = 80..88).</summary>
	public Vector3 HomePosition { get; set; }

	/// <summary>Gets or sets navigation origin coordinates saved on walkable commit (<c>+0x298..+0x2A0</c> = 664..672).</summary>
	public Vector3 StartPosition { get; set; }

	/// <summary>Gets or sets wander idle frame counter (<c>+0x2B0</c> = 688).</summary>
	public int WanderTickCounter { get; set; }

	/// <summary>Gets or sets whether a navigation collider block (<c>+0xA4</c>) is attached.</summary>
	public bool HasNavCollider { get; set; }

	/// <summary>Gets or sets horizontal navigation standoff radius (<c>[+0xA4] + 12</c>) used when steering around obstacles.</summary>
	public float NavColliderRadius { get; set; }

	/// <summary>Callback checking if idle/stall frame threshold has elapsed (<c>vtable + 68</c>).</summary>
	public Func<int, bool>? OnCheckIdleElapsed { get; set; }

	/// <summary>Callback updating walk animation speed and yaw (<c>vtable + 72</c>).</summary>
	public Action<float, int>? OnUpdateWalkAnimation { get; set; }

	/// <summary>Callback invoked after locomotion step updates (<c>vtable + 76</c>).</summary>
	public Action? OnStepPostUpdate { get; set; }
}

/// <summary>
/// Implements technique and special-effect damage calculation, shield blocking, elemental status procs,
/// HP modification, knockdown checks, and battle-mode damage scoring (<c>0x00773AFC</c> family).
/// </summary>
public static class MagicDamageCalculator
{
	private readonly record struct ElementalResistedSpec(bool HasResist, int ResistSelector, bool TriggersShock, bool TriggersFreeze);

	/// <summary>Gets or sets the active difficulty index at <c>0x00A9CD68</c> (3 = Ultimate).</summary>
	[OriginalGlobal(0x00A9CD68)]
	public static int DifficultyLevel { get; set; }

	/// <summary>Gets or sets the optional C <c>rand()</c> supplier used on Scene 10 by <c>0x007751B0</c>.</summary>
	public static Func<int>? SystemRandProvider { get; set; }

	/// <summary>Gets or sets the callback invoked when floating damage/heal popups spawn (<c>0x0078A5E8</c> / <c>0x0078A944</c>).</summary>
	public static Action<Vector3, uint, int, short, bool>? DamagePopupHandler { get; set; }

	/// <summary>Gets or sets the optional actor lookup used for battle score resolution (<c>0x007B4D18</c> fallback).</summary>
	public static Func<ushort, CombatDamageActor?>? ActorLookup { get; set; }

	/// <summary>Gets or sets the callback invoked when <see cref="SendRawSubcommand"/> forwards a packet (<c>0x008004FC</c>).</summary>
	public static Action<byte[]>? RawSubcommandSink { get; set; }

	/// <summary>
	/// Resets combat globals and hooks for test isolation.
	/// </summary>
	public static void ResetGlobals()
	{
		DifficultyLevel = 0;
		SystemRandProvider = null;
		DamagePopupHandler = null;
		ActorLookup = null;
		RawSubcommandSink = null;
		EffectSpawn.CreatedHitBeams.Clear();
	}

	/// <summary>
	/// Returns the technique/magic block probability supplied by <paramref name="target"/>'s equipped shield (<c>0x00775170</c>).
	/// </summary>
	/// <param name="target">The defending actor.</param>
	/// <returns>Block chance clamped to <c>[0.0, 1.0]</c>.</returns>
	[Original(0x00775170)]
	public static double GetShieldBlockChance(CombatDamageActor target)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (target.ShieldBlockStat <= 0)
			return 0.0;

		double chance = target.ShieldBlockStat * 0.009999999776482582;
		return chance > 1.0 ? 1.0 : chance;
	}

	/// <summary>
	/// Returns a uniform combat random value in <c>[0, 1)</c> using the actor PRNG or system <c>rand()</c> on Scene 10 (<c>0x007751B0</c>).
	/// </summary>
	/// <param name="actor">The actor owning the PRNG stream.</param>
	/// <returns>Uniform random scalar in <c>[0, 1)</c>.</returns>
	[Original(0x007751B0)]
	public static double NextCombatRandomUnit(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (SceneManager.GetCurrentScene() == 10)
		{
			int r = SystemRandProvider?.Invoke() ?? Random.Shared.Next(0, 32768);
			return r / 32768.0;
		}

		uint word = actor.CombatPrng?.NextWord() ?? 0u;
		return (word >> 16) / 65536.0;
	}

	/// <summary>
	/// Returns whether <paramref name="actor"/> represents an active living player entity (<c>0x0077524C</c>).
	/// </summary>
	/// <param name="actor">The actor to inspect.</param>
	/// <returns><see langword="true"/> when <c>EntityId &lt; 0x1000</c> and <c>ActionState == 1</c>.</returns>
	[Original(0x0077524C)]
	public static bool IsLivingPlayer(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		return actor.EntityId < 0x1000 && actor.ActionState == 1;
	}

	/// <summary>
	/// Clamps <paramref name="actor"/>'s <see cref="CombatDamageActor.CurrentHp"/> into <c>[0, MaxHp]</c> (<c>0x00775270</c>).
	/// </summary>
	/// <param name="actor">The actor whose HP is normalized.</param>
	/// <returns>The clamped current HP value.</returns>
	[Original(0x00775270)]
	public static int ClampCurrentHp(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		int hp = actor.CurrentHp;
		if (hp < 0)
		{
			actor.CurrentHp = 0;
			return 0;
		}
		if (actor.MaxHp < hp)
		{
			actor.CurrentHp = actor.MaxHp;
			return actor.MaxHp;
		}
		return hp;
	}

	/// <summary>
	/// Clamps an arbitrary signed stat <paramref name="value"/> to <c>[0, target.MaxHp]</c> (<c>0x00770B74</c>).
	/// </summary>
	/// <param name="target">The actor supplying the upper bound <see cref="CombatDamageActor.MaxHp"/>.</param>
	/// <param name="value">Reference to the value to clamp.</param>
	/// <returns><see langword="true"/> if <paramref name="value"/> was already inside bounds; otherwise <see langword="false"/>.</returns>
	[Original(0x00770B74)]
	public static bool ClampStatValue(CombatDamageActor target, ref short value)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (value < 0)
		{
			value = 0;
			return false;
		}
		if (value > target.MaxHp)
		{
			value = target.MaxHp;
			return false;
		}
		return true;
	}

	/// <summary>
	/// Adds <paramref name="amount"/> to <paramref name="actor"/>'s HP without exceeding <see cref="CombatDamageActor.MaxHp"/> (<c>0x007773D4</c>).
	/// </summary>
	/// <param name="actor">The healed actor.</param>
	/// <param name="amount">Non-negative heal amount.</param>
	/// <returns><see langword="true"/> if healed without hitting the cap; otherwise <see langword="false"/>.</returns>
	[Original(0x007773D4)]
	public static bool AddCurrentHp(CombatDamageActor actor, short amount)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (amount < 0)
			return false;

		int next = unchecked((short)(actor.CurrentHp + amount));
		if (next <= actor.MaxHp)
		{
			actor.CurrentHp = (short)next;
			return true;
		}

		actor.CurrentHp = actor.MaxHp;
		return false;
	}

	/// <summary>
	/// Subtracts <paramref name="amount"/> from <paramref name="actor"/>'s HP, clamping at <c>0</c> (<c>0x00777414</c>).
	/// </summary>
	/// <param name="actor">The damaged actor.</param>
	/// <param name="amount">Non-negative damage amount.</param>
	/// <returns><see langword="true"/> if remaining HP stayed non-negative; otherwise <see langword="false"/>.</returns>
	[Original(0x00777414)]
	public static bool SubtractCurrentHp(CombatDamageActor actor, short amount)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (amount < 0)
			return false;

		short remaining = unchecked((short)(actor.CurrentHp - amount));
		if (remaining < 0)
		{
			actor.CurrentHp = 0;
			return false;
		}

		actor.CurrentHp = remaining;
		return true;
	}

	/// <summary>
	/// Sets state flag <c>0x400</c> (knockdown) when <paramref name="damage"/> exceeds 25% of <see cref="CombatDamageActor.MaxHp"/> (<c>0x0077529C</c>).
	/// </summary>
	/// <param name="actor">The hit actor.</param>
	/// <param name="damage">Scaled floating-point damage.</param>
	/// <returns><see langword="true"/> if knockdown threshold was exceeded; otherwise <see langword="false"/>.</returns>
	[Original(0x0077529C)]
	public static bool CheckKnockdownThreshold(CombatDamageActor actor, float damage)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (actor.MaxHp * 0.25 >= damage)
			return false;

		actor.StateFlags |= 0x400u;
		return true;
	}

	/// <summary>
	/// Records <paramref name="attacker"/> on <paramref name="target"/> when non-null (<c>0x00773264</c>).
	/// </summary>
	/// <param name="target">The hit target actor.</param>
	/// <param name="attacker">The attacking actor.</param>
	[Original(0x00773264)]
	public static void RecordAttackerIfPresent(CombatDamageActor target, CombatDamageActor? attacker)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attacker is not null)
			RecordAttacker(target, attacker.EntityId);
	}

	/// <summary>
	/// Updates <see cref="CombatDamageActor.RecordedAttackerId"/> and resolves <see cref="CombatDamageActor.RecordedPlayerAttackerId"/> when valid (<c>0x0077327C</c>).
	/// </summary>
	/// <param name="target">The hit target actor.</param>
	/// <param name="attackerId">The attacker's 16-bit entity id.</param>
	[Original(0x0077327C)]
	public static void RecordAttacker(CombatDamageActor target, ushort attackerId)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attackerId == ushort.MaxValue)
			return;

		target.RecordedAttackerId = attackerId;
		if (attackerId < 0x1000)
		{
			PlayerCharacter? player = PlayerCharacter.GetSlot(attackerId);
			if (player is not null && player.ActionId != 0)
				target.RecordedPlayerAttackerId = target.RecordedAttackerId;
		}
	}

	/// <summary>
	/// Emits a cyan RESIST text popup at <paramref name="position"/> unless the actor suppresses popups (<c>0x00773A84</c>).
	/// </summary>
	/// <param name="target">The resisting actor.</param>
	/// <param name="position">World popup coordinates.</param>
	[Original(0x00773A84)]
	public static void SpawnResistNumberPopup(CombatDamageActor target, in Vector3 position)
	{
		ArgumentNullException.ThrowIfNull(target);
		if ((target.StateFlags & 0x2000000u) == 0)
			DamagePopupHandler?.Invoke(position, 0xFF00FFFFu, 20, 0, true);
	}

	/// <summary>
	/// Spawns shock particles (185/186) and impact effects via <see cref="EffectSpawn.Create"/> (<c>0x00775204</c>).
	/// </summary>
	/// <param name="target">The shocked target actor.</param>
	/// <param name="position">World origin vector.</param>
	[Original(0x00775204)]
	public static void SpawnShockHitEffects(CombatDamageActor target, in Vector3 position)
	{
		ArgumentNullException.ThrowIfNull(target);
		if ((target.StateFlags & 0x2000000u) != 0)
			return;

		uint[] vec = PackVector3(position);
		EffectSpawn.Create(vec, 185, 64);
		EffectSpawn.Create(vec, 186, 64);
		SpawnHitImpactEffects(target, position);
	}

	/// <summary>
	/// Spawns elemental/weapon impact particle sprites (241/242/227/269) according to <see cref="CombatDamageActor.HitImpactKind"/> (<c>0x007752DC</c>).
	/// </summary>
	/// <param name="target">The hit target actor.</param>
	/// <param name="position">World impact vector.</param>
	[Original(0x007752DC)]
	public static void SpawnHitImpactEffects(CombatDamageActor target, in Vector3 position)
	{
		ArgumentNullException.ThrowIfNull(target);
		if ((target.StateFlags & 0x2000000u) != 0)
			return;

		int spriteId = target.HitImpactKind switch
		{
			1 => 241,
			2 => 242,
			4 => 227,
			8 => 269,
			_ => -1,
		};
		if (spriteId >= 0)
			EffectSpawn.Create(PackVector3(position), spriteId, 64);
	}

	/// <summary>
	/// Spawns a white floating damage number popup when visible under active battle-mode rules (<c>0x0077535C</c>).
	/// </summary>
	/// <param name="target">The damaged actor.</param>
	/// <param name="position">World popup origin.</param>
	/// <param name="damage">Displayed non-negative integer damage.</param>
	[Original(0x0077535C)]
	public static void SpawnDamageNumberPopup(CombatDamageActor target, in Vector3 position, short damage)
	{
		ArgumentNullException.ThrowIfNull(target);
		if ((target.StateFlags & 0x2000000u) != 0 || target.ActionState == 1 || damage < 0)
			return;

		if (TechniqueStatCalculator.BattleModeFlag == 0 || target.EntityId >= 0x1000)
			DamagePopupHandler?.Invoke(position, 0xFFFFFFFFu, 20, damage, false);
	}

	/// <summary>
	/// Computes hit-stagger / recoil duration scaled by player level (<c>0x0069B4F0</c>).
	/// </summary>
	/// <param name="target">The hit player actor.</param>
	/// <param name="scaledDamage">Pre-scaled damage integer (<c>damage * 20</c>).</param>
	/// <returns>Recoil value clamped above <c>0.0</c>.</returns>
	[Original(0x0069B4F0)]
	public static double ComputeRecoilCooldown(CombatDamageActor target, int scaledDamage)
	{
		ArgumentNullException.ThrowIfNull(target);
		int maxLvl = CharacterClassStats.MaxLevel();
		int lvl = target.CharacterLevel < 0 ? 0 : (target.CharacterLevel > maxLvl ? maxLvl : target.CharacterLevel);
		double result = scaledDamage / ((lvl + 1.0) * 15.0);
		return result < 0.0 ? 0.0 : result;
	}

	/// <summary>
	/// Scales damage points by the target's flagged/normal score multiplier (<c>0x006A90C4</c>).
	/// </summary>
	/// <param name="tracker">The score tracker.</param>
	/// <param name="target">The hit target actor.</param>
	/// <param name="damage">Raw integer damage dealt.</param>
	/// <returns>Weighted score increment.</returns>
	[Original(0x006A90C4)]
	public static double ScaleBattleDamagePoints(BattleScoreTracker tracker, CombatDamageActor target, int damage)
	{
		ArgumentNullException.ThrowIfNull(tracker);
		ArgumentNullException.ThrowIfNull(target);
		double mult = (target.StateFlags & 0x10000000u) != 0 ? tracker.BonusMultiplier : tracker.NormalMultiplier;
		return damage * mult;
	}

	/// <summary>
	/// Accumulates both raw and weighted battle damage onto <paramref name="tracker"/> (<c>0x006A9078</c>).
	/// </summary>
	/// <param name="tracker">The score tracker to update.</param>
	/// <param name="target">The hit target actor.</param>
	/// <param name="damage">Raw integer damage dealt.</param>
	/// <returns>Truncated integer score delta added to <see cref="BattleScoreTracker.WeightedScore"/>.</returns>
	[Original(0x006A9078)]
	public static int AccumulateBattleScore(BattleScoreTracker tracker, CombatDamageActor target, int damage)
	{
		ArgumentNullException.ThrowIfNull(tracker);
		ArgumentNullException.ThrowIfNull(target);
		tracker.RawTotal = (float)(damage + (double)tracker.RawTotal);
		double scaled = ScaleBattleDamagePoints(tracker, target, damage);
		tracker.WeightedScore = (float)(tracker.WeightedScore + scaled);
		return (int)scaled;
	}

	/// <summary>
	/// Sends a prebuilt subcommand record when connected (<c>0x008004FC</c>).
	/// </summary>
	/// <param name="record">The binary subcommand record.</param>
	[Original(0x008004FC)]
	public static void SendRawSubcommand(byte[] record)
	{
		ArgumentNullException.ThrowIfNull(record);
		if (PlayerItemHotbar.BroadcastSink is not null || RawSubcommandSink is not null)
		{
			byte[] payload = record.AsSpan(0, 4 * record[1]).ToArray();
			PlayerItemHotbar.BroadcastSink?.Invoke(payload);
			RawSubcommandSink?.Invoke(payload);
		}
	}

	/// <summary>
	/// Records battle-mode score attribution onto attacker/target trackers and broadcasts sync in Scene 11 (<c>0x006917A4</c>).
	/// </summary>
	/// <param name="target">The damaged actor.</param>
	/// <param name="attacker">The attacking actor.</param>
	/// <param name="damage">Positive integer damage dealt.</param>
	[Original(0x006917A4)]
	public static void RecordBattleModeDamage(CombatDamageActor target, CombatDamageActor attacker, int damage)
	{
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(attacker);
		if (!TechniqueStatCalculator.IsBattleModeActive())
			return;

		CombatDamageActor resolvedAttacker = attacker;
		if (attacker.IsSummonedProxy && attacker.OwnerMasterEntityId != ushort.MaxValue)
			resolvedAttacker = ActorLookup?.Invoke(attacker.OwnerMasterEntityId) ?? attacker;

		if (target.ActionState == 1 && resolvedAttacker.BattleScore is not null)
			AccumulateBattleScore(resolvedAttacker.BattleScore, target, damage);

		if ((resolvedAttacker.StateFlags & 0x10000000u) != 0 && target.ActionState == 1)
		{
			if (resolvedAttacker.EntityId != target.EntityId
				&& PlayerCharacter.GetSlot(resolvedAttacker.EntityId) is not null
				&& target.BattleScore is not null)
			{
				AccumulateBattleScore(target.BattleScore, target, damage);
			}

			if (SceneManager.GetCurrentScene() == 11)
				SendRawSubcommand([]);
		}
	}

	/// <summary>
	/// Forwards battle-mode damage scoring when rule state is <c>1</c>, local actor state is <c>1</c>, and <paramref name="damage"/> &gt; 0 (<c>0x00773AB0</c>).
	/// </summary>
	/// <param name="target">The hit actor.</param>
	/// <param name="attacker">The attacking actor.</param>
	/// <param name="damage">Integer damage dealt.</param>
	[Original(0x00773AB0)]
	public static void TryApplyBattleDamageScore(CombatDamageActor target, CombatDamageActor? attacker, int damage)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (TechniqueStatCalculator.ValidateBinaryFlag(TechniqueStatCalculator.ChallengeRuleStateByte) == 1
			&& target.ActionState == 1
			&& damage > 0
			&& attacker is not null)
		{
			RecordBattleModeDamage(target, attacker, damage);
		}
	}

	/// <summary>
	/// Evaluates technique, elemental, healing, and status damage against <paramref name="target"/> (<c>0x00773AFC</c>).
	/// </summary>
	/// <param name="target">The defending actor.</param>
	/// <param name="attacker">The casting actor, or <see langword="null"/> for environmental hazards.</param>
	/// <param name="kind">Effect/element kind (<c>0..21</c>).</param>
	/// <param name="rawBasePower">Raw incoming power floored at <c>0.0f</c>.</param>
	/// <param name="hitSource">Optional collision descriptor providing origin coordinates and hit flags.</param>
	/// <param name="techniqueId">Technique index (<c>0..18</c>) for boost lookup, or <c>-1</c>.</param>
	/// <param name="cureParam">Extra parameter forwarded to Anti cure hook.</param>
	/// <returns>The final scaled floating-point damage (or <c>0.0</c> for non-damaging/resisted hits).</returns>
	[Original(0x00773AFC)]
	public static double ApplyTechniqueDamage(
		CombatDamageActor target,
		CombatDamageActor? attacker,
		int kind,
		float rawBasePower,
		CombatHitSource? hitSource = null,
		int techniqueId = -1,
		int cureParam = 0)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (kind is < 6 or > 10 && ChallengeModeManager.EpisodeModeFlag == 2 && attacker is not null && target.GroupId != attacker.GroupId)
			return 0.0;

		float basePower = rawBasePower < 0.0f ? 0.0f : rawBasePower;
		Vector3 hitPos = hitSource is not null ? hitSource.Origin : target.DefaultHitOrigin;

		if (ChallengeModeManager.EpisodeModeFlag == 2)
		{
			if (attacker is null || (kind != 8 && (target.StateFlags & 0x800u) != 0))
				return 0.0;
		}
		else if (attacker is null || attacker.EntityId == ushort.MaxValue || (kind != 8 && (target.StateFlags & 0x800u) != 0))
		{
			return 0.0;
		}

		// Standard immunity/invulnerability guard (bits 0x2000080 on target or hit source) for non-bypass kinds
		if (kind is not (6 or 7 or 8 or 9 or 10 or 20))
		{
			bool immune = (target.StateFlags & 0x2000080u) != 0
				|| (hitSource is not null && (hitSource.HitFlags & 0x2000080u) != 0);
			if (immune)
			{
				if (target.ActionState is not (1 or 2)
					&& (target.StateFlags & 0x2000000u) == 0
					&& (TechniqueStatCalculator.BattleModeFlag == 0 || target.EntityId >= 0x1000))
				{
					DamagePopupHandler?.Invoke(hitPos, 0xFFFFFFFFu, 20, 0, false);
				}
				return 0.0;
			}
		}

		double roll = NextCombatRandomUnit(target);
		if (target.EntityId < 0x1000 && techniqueId != -1 && kind is (> 0 and <= 5) or (>= 11 and <= 12))
		{
			double blockChance = GetShieldBlockChance(target);
			if (blockChance > 0.0)
			{
				if (roll < blockChance)
				{
					if (target.ActionState != 2)
						SpawnResistNumberPopup(target, hitPos);
					return 0.0;
				}
				roll = NextCombatRandomUnit(target);
			}
		}

		RecordAttackerIfPresent(target, attacker);
		bool observedOnly = IsObservedOnlyHit(target, attacker, kind);

		float attackerMst = 0.0f;
		if (target.RecordedAttackerId < 0x4000 && attacker.AttackerMstBonus is { } mstBonus && mstBonus > 0)
			attackerMst = mstBonus;

		float combinedPower;
		if (attacker.EntityId >= 12)
		{
			combinedPower = attackerMst * 0.5f + basePower;
		}
		else
		{
			combinedPower = attackerMst + basePower;
			if (techniqueId != -1)
				combinedPower = (float)((TechniqueStatCalculator.GetTotalPowerBoost(techniqueId, attacker.EntityId) + 1.0f) * combinedPower);
		}

		double resultDamage = combinedPower;
		int finalIntDamage = 0;

		switch (kind)
		{
			case 0:
			case 1:
			case 2:
			case 3:
			case 4:
			case 19:
			case 21:
			{
				if ((target.StateFlags & 0x10000000u) != 0 && target.ActionState == 2)
				{
					finalIntDamage = (int)combinedPower;
					break;
				}

				float scale = kind switch
				{
					0 => 0.20000000298023224f,
					1 => (float)((100 - target.ResistFire) * 0.0020000000949949026),
					2 => (float)((100 - target.ResistIce) * 0.0020000000949949026),
					3 => (float)((100 - target.ResistThunder) * 0.0020000000949949026),
					4 => (float)((100 - target.ResistLight) * 0.0020000000949949026),
					19 => (float)((100 - target.ResistIce) * 0.0020000000949949026),
					_ => 1.0f, // 21: unresisted fixed damage
				};

				float scaledDamage = kind == 21 ? basePower : combinedPower * scale;
				resultDamage = scaledDamage;
				finalIntDamage = (int)scaledDamage;

				if (!observedOnly)
				{
					SubtractCurrentHp(target, unchecked((short)finalIntDamage));
					if (ClampCurrentHp(target) <= 0)
						target.StateFlags |= 0x800u;
				}
				target.StateFlags |= 0x200u;
				CheckKnockdownThreshold(target, scaledDamage);
				target.HitReactionFlags |= 4u;

				if (kind == 2)
				{
					TryProcFreeze(target, attacker, basePower, hitSource);
				}
				else if (kind == 3)
				{
					if (target.ActionState == 1 || IsLivingPlayer(target))
					{
						double shockChance = ComputeShockChance(target, attacker);
						if (NextCombatRandomUnit(target) < shockChance)
							target.OnApplyShock?.Invoke();
					}
					SpawnShockHitEffects(target, hitPos);
					if ((target.StateFlags & 0x2000000u) == 0)
						SpawnDamageNumberPopup(target, hitPos, unchecked((short)finalIntDamage));
					break;
				}

				if ((target.StateFlags & 0x2000000u) == 0)
				{
					EffectSpawn.CreateHitBeamRecord(hitPos);
					SpawnHitImpactEffects(target, hitPos);
					SpawnDamageNumberPopup(target, hitPos, unchecked((short)finalIntDamage));
				}
				break;
			}
			case 5: // Megid instant-kill check
			{
				if ((target.StateFlags & 0x10000000u) != 0 && target.ActionState == 2)
				{
					finalIntDamage = (int)combinedPower;
					break;
				}
				if (PlayerItemHotbar.IsCurrentOperationModeCategory11()
					&& (DifficultyLevel != 3 || target.RecordedAttackerId < 0x1000))
				{
					return 0.0;
				}
				if ((target.StateFlags & 0x2000000u) == 0)
					EffectSpawn.CreateHitBeamRecord(hitPos);
				target.HitReactionFlags |= 4u;
				double procRate = (basePower - target.ResistDark) * 0.009999999776482582;
				resultDamage = procRate;
				if (!observedOnly && roll < procRate)
				{
					short zeroHp = 0;
					target.CurrentHp = 0;
					ClampStatValue(target, ref zeroHp);
					target.CurrentHp = zeroHp;
					target.StateFlags |= 0xA00u;
				}
				finalIntDamage = (int)procRate;
				if (!observedOnly)
					target.OnPostHit?.Invoke(0);
				TryApplyBattleDamageScore(target, attacker, finalIntDamage);
				return procRate;
			}
			case 6: // Resta heal
			{
				float heal = attackerMst * 0.5f + basePower;
				int healAmount = (int)heal;
				if (!observedOnly)
				{
					AddCurrentHp(target, unchecked((short)healAmount));
					ClampCurrentHp(target);
				}
				if ((target.StateFlags & 0x2000000u) == 0 && target.ActionState != 1)
					DamagePopupHandler?.Invoke(hitPos, 0xFF00FF00u, 20, unchecked((short)healAmount), false);
				resultDamage = 0.0;
				break;
			}
			case 7: // Anti status cure
				target.OnAntiCure?.Invoke(target.ActionState == 3, cureParam);
				resultDamage = 0.0;
				break;
			case 8: // Reverser revive
				target.OnReviveEffect?.Invoke();
				resultDamage = 0.0;
				break;
			case 9:
			case 10:
			case 11:
			case 12:
				target.OnSupportTech?.Invoke(kind, basePower);
				resultDamage = 0.0;
				break;
			case 15:
			case 16:
			case 17:
			case 18:
				resultDamage = 0.0;
				if (observedOnly)
				{
					TryApplyBattleDamageScore(target, attacker, 0);
					return 0.0;
				}
				target.OnSpecialEffect?.Invoke(kind);
				break;
			case 20:
				target.OnSpecial20?.Invoke(basePower);
				resultDamage = 0.0;
				break;
			default:
				resultDamage = 0.0;
				break;
		}

		if (!observedOnly && kind is not (5 or 21) || (!observedOnly && kind == 21 && (target.StateFlags & 0x10000000u) == 0))
			target.OnPostHit?.Invoke(0);

		if (target.ActionState == 1)
		{
			double recoil = ComputeRecoilCooldown(target, (int)(resultDamage * 20.0));
			target.OnPlayerRecoil?.Invoke((float)recoil);
		}
		TryApplyBattleDamageScore(target, attacker, finalIntDamage);
		return resultDamage;
	}

	private static bool IsObservedOnlyHit(CombatDamageActor target, CombatDamageActor attacker, int kind)
	{
		if (target.ActionState == 2)
			return kind is not (>= 6 and <= 10);

		if (target.RecordedAttackerId >= 0x1000 || SceneManager.GetCurrentScene() != 11)
			return false;

		if (attacker.ActionState == 2)
			return false;

		if (target.ActionState is 1 or 3)
			return kind is not (>= 6 and <= 10) && target.PvpStatusOverride == 0;

		return true;
	}

	private static void TryProcFreeze(CombatDamageActor target, CombatDamageActor attacker, float basePower, CombatHitSource? hitSource)
	{
		double clampedBase = basePower <= 0.0 ? basePower : 0.0;
		double freezeChance = 0.02500000037252903 * (clampedBase * 0.02500000037252903 + 5.0);
		if (attacker.EntityId is >= 0x1000 and < 0x4000 && target.EntityId < 0x1000)
		{
			freezeChance = target.ResistIce / -100.0 + 0.75;
			if (freezeChance < 0.0)
				freezeChance = 0.0;
		}
		else
		{
			if (DifficultyLevel == 3 && freezeChance > 0.20000000298023224)
				freezeChance = 0.20000000298023224;
			else if (freezeChance > 0.4000000059604645)
				freezeChance = 0.4000000059604645;
		}

		if (NextCombatRandomUnit(target) < freezeChance && (target.ActionState == 1 || IsLivingPlayer(target)))
			target.OnApplyFreeze?.Invoke(hitSource);
	}

	private static double ComputeShockChance(CombatDamageActor target, CombatDamageActor attacker)
	{
		if (attacker.EntityId >= 0x1000 && target.EntityId < 0x1000)
		{
			double chance = target.ResistThunder / -100.0 + 0.75;
			return chance < 0.0 ? 0.0 : chance;
		}
		return DifficultyLevel == 3 ? 0.02500000037252903 : 0.06666667014360428;
	}

	private static uint[] PackVector3(in Vector3 value) =>
	[
		BitConverter.SingleToUInt32Bits(value.X),
		BitConverter.SingleToUInt32Bits(value.Y),
		BitConverter.SingleToUInt32Bits(value.Z),
	];
}
