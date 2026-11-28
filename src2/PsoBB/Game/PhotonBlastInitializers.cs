using System.Buffers.Binary;
using PsoBB.Audio;
using PsoBB.Mathematics;
using PsoBB.Player;

namespace PsoBB.Game;

/// <summary>
/// Parameters passed when spawning a Photon Blast sequence object (<c>0x006802C0..0x00684D10</c>).
/// </summary>
/// <param name="Origin">World origin vector (<c>+0x00..+0x08</c>).</param>
/// <param name="OwnerEntityId">Invoker entity identifier (<c>+0x0C</c>).</param>
/// <param name="IsBurstMode">Non-zero for party chain-burst mode; zero for solo sequence (<c>+0x10</c>).</param>
/// <param name="SpecialFlag">When equal to <c>1</c>, sets bit <c>0</c> on entity flags (<c>+0x14</c>).</param>
/// <param name="ViewportResetFlag">Viewport reset selector byte (<c>+0x1C</c>).</param>
/// <param name="PowerLevel">Blast charge power level stored at <c>+0x150</c> (<c>+0x20</c>).</param>
public readonly record struct PhotonBlastLaunchArgs(
	Vector3 Origin,
	ushort OwnerEntityId,
	int IsBurstMode,
	int SpecialFlag,
	byte ViewportResetFlag,
	int PowerLevel);

/// <summary>
/// Managed representation of a Photon Blast sequence instance initialized by <see cref="PhotonBlastInitializers"/>.
/// </summary>
public sealed class PhotonBlastInstance
{
	/// <summary>Gets the embedded base <see cref="BlastSubObject"/> (<c>0x0067C674</c>).</summary>
	public BlastSubObject SubObject { get; } = new();

	/// <summary>Gets the collision volume state when this blast type uses hit colliders.</summary>
	public EntityColliderState ColliderState { get; } = new();

	/// <summary>Gets the entity registry entry created for collider-backed blast types.</summary>
	public FieldEntityEntry? RegistryEntry { get; internal set; }

	/// <summary>Gets the motion rig bound to this Photon Blast sequence.</summary>
	public PlayerMotionRig MotionRig { get; } = new();

	/// <summary>Gets or sets the blast primary vtable tag (<c>+0x00</c>).</summary>
	public uint PrimaryVtable { get; set; }

	/// <summary>Gets or sets the secondary behavior table tag (<c>+0x04</c>).</summary>
	public uint SecondaryVtable { get; set; }

	/// <summary>Gets or sets the texture handle read from <c>BlastAssetBundle</c> (<c>+0x24</c>).</summary>
	public uint TextureHandle { get; set; }

	/// <summary>Gets or sets the model/mesh handle read from <c>BlastAssetBundle</c> (<c>+0x34</c>).</summary>
	public uint MeshHandle { get; set; }

	/// <summary>Gets or sets the blast world position (<c>+0x38..+0x40</c>).</summary>
	public Vector3 Position { get; set; }

	/// <summary>Gets or sets the blast Y-axis orientation (<c>+0x60</c>).</summary>
	public int RotationY { get; set; }

	/// <summary>Gets or sets the sequence sub-phase index written at <c>+0x134</c>.</summary>
	public int SubState77 { get; set; }

	/// <summary>Gets or sets the blast type identifier written at <c>+0x138</c>.</summary>
	public int BlastType { get; set; }

	/// <summary>Gets or sets the power level stored at <c>+0x150</c>.</summary>
	public int PowerLevel { get; set; }

	/// <summary>Gets or sets action flags stored at <c>+0x154</c>.</summary>
	public uint ActionFlags { get; set; }

	/// <summary>Gets or sets the first Golla orbit state word (<c>+0x15C</c>).</summary>
	public int OrbitState0 { get; set; }

	/// <summary>Gets or sets the second Golla orbit state word (<c>+0x160</c>).</summary>
	public int OrbitState1 { get; set; }

	/// <summary>Gets or sets the third Golla orbit state word (<c>+0x164</c>).</summary>
	public int OrbitState2 { get; set; }

	/// <summary>Gets or sets the fourth Golla orbit state word (<c>+0x168</c>).</summary>
	public int OrbitState3 { get; set; }

	/// <summary>Gets or sets the owner entity identifier (<c>+0x17C</c> or <c>+0x158</c> for Golla).</summary>
	public ushort OwnerEntityId { get; set; }

	/// <summary>Gets or sets the resolved owner object when stored by this initializer (<c>+0x180</c>).</summary>
	public object? OwnerEntity { get; set; }

	/// <summary>Gets or sets whether a cutscene activation ran (<c>+0xFC</c>).</summary>
	public int CutsceneTriggered { get; set; }

	/// <summary>Gets or sets the blast-specific state flags word.</summary>
	public ushort SequenceFlag { get; set; }

	/// <summary>Gets or sets the chain-burst mode flag stored on launch.</summary>
	public int IsBurstMode { get; set; }

	/// <summary>Gets or sets the special flag stored on launch.</summary>
	public int SpecialFlag { get; set; }

	/// <summary>Gets or sets the solo activated flag set during solo startup.</summary>
	public int SoloActivated { get; set; }

	/// <summary>Gets or sets the trailing state dword cleared during startup.</summary>
	public int TrailingState { get; set; }

	/// <summary>Gets or sets the optional spawned ring task (<c>0x00684AB0</c>).</summary>
	public BlastTaskObject? RingTask { get; set; }

	/// <summary>Gets or sets the optional spawned aura task (<c>0x0068327C</c> or <c>0x00683398</c>).</summary>
	public BlastTaskObject? AuraTask { get; set; }

	/// <summary>Gets or sets the emitter instances created during solo startup (<c>0x0067D660</c>).</summary>
	public PhotonBlastEmitterInstance[]? Emitters { get; set; }

	/// <summary>Gets or sets the burst records spawned during chain-burst startup (<c>0x0067CD64</c>).</summary>
	public IReadOnlyList<EffectSpawnRecord?>? BurstRecords { get; set; }

	/// <summary>Gets or sets the spawned companion blast instance for Mylla &amp; Youlla (<c>0x00684D10</c>).</summary>
	public PhotonBlastInstance? Companion { get; set; }

	/// <summary>Gets or sets the locked-on enemy target captured by Golla initialization (<c>+0x19C / +0x1A8</c>).</summary>
	public FieldEntityEntry? LockedTarget { get; set; }

	/// <summary>
	/// Resets Golla's four orbit tracking state words (<c>+0x15C..+0x168</c>) to zero (<c>0x00681A9C</c>).
	/// </summary>
	/// <param name="unused">Unused legacy parameter preserved for binary parity.</param>
	[Original(0x00681A9C)]
	public void ResetGollaOrbitState(int unused = 0)
	{
		_ = unused;
		OrbitState0 = 0;
		OrbitState1 = 0;
		OrbitState2 = 0;
		OrbitState3 = 0;
	}
}

/// <summary>
/// Per-type Photon Blast sequence initializers (<c>0x00680BA0</c>, <c>0x006802C0</c>, <c>0x0068416C</c>,
/// <c>0x00682594</c>, <c>0x00683858</c>, <c>0x00684D10</c>).
/// </summary>
public static class PhotonBlastInitializers
{
	private enum ViewportClearKind
	{
		Primary,
		Secondary,
		GollaOrbit,
	}

	private sealed record BlastInitializerConfig(
		uint PrimaryVtable,
		uint SecondaryVtable,
		int FieldBlastType,
		int EmitterOrBurstType,
		int AuraBlastType,
		int CutsceneClipIndex,
		int AssetPairOffset,
		int MotionSlot0,
		int MotionSlot1,
		int SubState77,
		bool StoreOwnerEntity,
		ViewportClearKind ViewportClear,
		bool UseModeRange11To14ForRing,
		bool AuraAtSelfPosition,
		float AuraYOffset,
		int AuraDuration,
		float AuraFadeStep,
		bool SpawnRingAndAura,
		bool SpawnsCompanion,
		bool RunsGollaLockOn,
		string? BurstTrack,
		string? SoloTrack,
		EntityColliderEntry[]? ColliderTemplate);

	private static readonly EntityColliderEntry[] FarllaColliders =
	[
		new()
		{
			LocalCenter = default,
			Field0C = BitConverter.SingleToUInt32Bits(170.0f),
			Field10 = BitConverter.SingleToUInt32Bits(30.0f),
			Field18 = 8195u,
		},
	];

	private static readonly EntityColliderEntry[] GollaColliders =
	[
		new()
		{
			LocalCenter = new Vector3(0.0f, -30.0f, 0.0f),
			Field0C = BitConverter.SingleToUInt32Bits(500.0f),
			Field10 = BitConverter.SingleToUInt32Bits(500.0f),
			Field18 = 98311u,
		},
	];

	private static readonly EntityColliderEntry[] PillaColliders =
	[
		new()
		{
			LocalCenter = default,
			Field0C = BitConverter.SingleToUInt32Bits(120.0f),
			Field10 = BitConverter.SingleToUInt32Bits(30.0f),
			Field18 = 32775u,
		},
	];

	private static readonly BlastInitializerConfig FarllaConfig = new(
		PrimaryVtable: 0x00B38508u,
		SecondaryVtable: 0x00A904E4u,
		FieldBlastType: 0,
		EmitterOrBurstType: 0,
		AuraBlastType: 0,
		CutsceneClipIndex: 1,
		AssetPairOffset: 0x08,
		MotionSlot0: 0,
		MotionSlot1: 8,
		SubState77: 1,
		StoreOwnerEntity: true,
		ViewportClear: ViewportClearKind.Secondary,
		UseModeRange11To14ForRing: false,
		AuraAtSelfPosition: false,
		AuraYOffset: 30.0f,
		AuraDuration: 120,
		AuraFadeStep: 0.04f,
		SpawnRingAndAura: true,
		SpawnsCompanion: false,
		RunsGollaLockOn: false,
		BurstTrack: "farla.adx",
		SoloTrack: "farla2.adx",
		ColliderTemplate: FarllaColliders);

	private static readonly BlastInitializerConfig EstllaConfig = new(
		PrimaryVtable: 0x00B38418u,
		SecondaryVtable: 0x00A904D0u,
		FieldBlastType: 1,
		EmitterOrBurstType: 1,
		AuraBlastType: 1,
		CutsceneClipIndex: 0,
		AssetPairOffset: 0x98,
		MotionSlot0: 5,
		MotionSlot1: 12,
		SubState77: 0,
		StoreOwnerEntity: false,
		ViewportClear: ViewportClearKind.Primary,
		UseModeRange11To14ForRing: false,
		AuraAtSelfPosition: false,
		AuraYOffset: 30.0f,
		AuraDuration: 120,
		AuraFadeStep: 0.04f,
		SpawnRingAndAura: true,
		SpawnsCompanion: false,
		RunsGollaLockOn: false,
		BurstTrack: "estra.adx",
		SoloTrack: "estla2.adx",
		ColliderTemplate: null);

	private static readonly BlastInitializerConfig GollaConfig = new(
		PrimaryVtable: 0x00B38620u,
		SecondaryVtable: 0x00A904F8u,
		FieldBlastType: 2,
		EmitterOrBurstType: 2,
		AuraBlastType: 3,
		CutsceneClipIndex: 5,
		AssetPairOffset: 0x48,
		MotionSlot0: 4,
		MotionSlot1: 11,
		SubState77: 5,
		StoreOwnerEntity: true,
		ViewportClear: ViewportClearKind.GollaOrbit,
		UseModeRange11To14ForRing: false,
		AuraAtSelfPosition: false,
		AuraYOffset: 30.0f,
		AuraDuration: 150,
		AuraFadeStep: 0.5f,
		SpawnRingAndAura: true,
		SpawnsCompanion: false,
		RunsGollaLockOn: true,
		BurstTrack: "goula.adx",
		SoloTrack: "goula2.adx",
		ColliderTemplate: GollaColliders);

	private static readonly BlastInitializerConfig PillaConfig = new(
		PrimaryVtable: 0x00B38CF0u,
		SecondaryVtable: 0x00A90570u,
		FieldBlastType: 3,
		EmitterOrBurstType: 3,
		AuraBlastType: 3,
		CutsceneClipIndex: 4,
		AssetPairOffset: 0x38,
		MotionSlot0: 3,
		MotionSlot1: 10,
		SubState77: 4,
		StoreOwnerEntity: true,
		ViewportClear: ViewportClearKind.Primary,
		UseModeRange11To14ForRing: true,
		AuraAtSelfPosition: true,
		AuraYOffset: 40.0f,
		AuraDuration: 170,
		AuraFadeStep: 0.5f,
		SpawnRingAndAura: true,
		SpawnsCompanion: false,
		RunsGollaLockOn: false,
		BurstTrack: "paila.adx",
		SoloTrack: "paila2.adx",
		ColliderTemplate: PillaColliders);

	private static readonly BlastInitializerConfig TwinsConfig = new(
		PrimaryVtable: 0x00B388D8u,
		SecondaryVtable: 0x00A9051Cu,
		FieldBlastType: 4,
		EmitterOrBurstType: 4,
		AuraBlastType: 4,
		CutsceneClipIndex: 2,
		AssetPairOffset: 0x18,
		MotionSlot0: 1,
		MotionSlot1: 9,
		SubState77: 2,
		StoreOwnerEntity: false,
		ViewportClear: ViewportClearKind.Primary,
		UseModeRange11To14ForRing: true,
		AuraAtSelfPosition: false,
		AuraYOffset: 30.0f,
		AuraDuration: 120,
		AuraFadeStep: 0.04f,
		SpawnRingAndAura: true,
		SpawnsCompanion: false,
		RunsGollaLockOn: false,
		BurstTrack: "reila.adx",
		SoloTrack: "reila2.adx",
		ColliderTemplate: null);

	private static readonly BlastInitializerConfig MyllaConfig = new(
		PrimaryVtable: 0x00B38BD8u,
		SecondaryVtable: 0x00A9055Cu,
		FieldBlastType: 5,
		EmitterOrBurstType: 5,
		AuraBlastType: 5,
		CutsceneClipIndex: 3,
		AssetPairOffset: 0xA8,
		MotionSlot0: 6,
		MotionSlot1: 13,
		SubState77: 3,
		StoreOwnerEntity: true,
		ViewportClear: ViewportClearKind.Secondary,
		UseModeRange11To14ForRing: false,
		AuraAtSelfPosition: false,
		AuraYOffset: 30.0f,
		AuraDuration: 170,
		AuraFadeStep: 0.5f,
		SpawnRingAndAura: true,
		SpawnsCompanion: true,
		RunsGollaLockOn: false,
		BurstTrack: "maila.adx",
		SoloTrack: "maila2.adx",
		ColliderTemplate: null);

	private static readonly BlastInitializerConfig YoullaCompanionConfig = new(
		PrimaryVtable: 0x00B38DD0u,
		SecondaryVtable: 0x00A90588u,
		FieldBlastType: 5,
		EmitterOrBurstType: 6,
		AuraBlastType: 6,
		CutsceneClipIndex: 0,
		AssetPairOffset: 0xB8,
		MotionSlot0: 7,
		MotionSlot1: 14,
		SubState77: 0,
		StoreOwnerEntity: true,
		ViewportClear: ViewportClearKind.Secondary,
		UseModeRange11To14ForRing: false,
		AuraAtSelfPosition: false,
		AuraYOffset: 0.0f,
		AuraDuration: 0,
		AuraFadeStep: 0.0f,
		SpawnRingAndAura: false,
		SpawnsCompanion: false,
		RunsGollaLockOn: false,
		BurstTrack: null,
		SoloTrack: null,
		ColliderTemplate: null);

	/// <summary>Initializes the Farlla (type 0) Photon Blast sequence (<c>0x00680BA0</c>).</summary>
	[Original(0x00680BA0)]
	public static PhotonBlastInstance InitializeFarlla(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		Action? virtualInit = null,
		Action? linked = null) =>
		InitializeCore(instance, args, FarllaConfig, virtualInit, linked);

	/// <summary>Initializes the Estlla (type 1) Photon Blast sequence (<c>0x006802C0</c>).</summary>
	[Original(0x006802C0)]
	public static PhotonBlastInstance InitializeEstlla(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		Action? virtualInit = null,
		Action? linked = null) =>
		InitializeCore(instance, args, EstllaConfig, virtualInit, linked);

	/// <summary>Initializes the Golla (type 2) Photon Blast sequence with lock-on scan (<c>0x006814DC</c>).</summary>
	[Original(0x006814DC)]
	public static PhotonBlastInstance InitializeGolla(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		Action? virtualInit = null,
		Action? linked = null) =>
		InitializeCore(instance, args, GollaConfig, virtualInit, linked);

	/// <summary>Initializes the Pilla (type 3) Photon Blast sequence (<c>0x0068416C</c>).</summary>
	[Original(0x0068416C)]
	public static PhotonBlastInstance InitializePilla(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		Action? virtualInit = null,
		Action? linked = null) =>
		InitializeCore(instance, args, PillaConfig, virtualInit, linked);

	/// <summary>Initializes the Twins (type 4) Photon Blast sequence (<c>0x00682594</c>).</summary>
	[Original(0x00682594)]
	public static PhotonBlastInstance InitializeTwins(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		Action? virtualInit = null,
		Action? linked = null) =>
		InitializeCore(instance, args, TwinsConfig, virtualInit, linked);

	/// <summary>Initializes the Mylla &amp; Youlla (type 5) Photon Blast sequence (<c>0x00683858</c>).</summary>
	[Original(0x00683858)]
	public static PhotonBlastInstance InitializeMyllaAndYoulla(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		Action? virtualInit = null,
		Action? linked = null) =>
		InitializeCore(instance, args, MyllaConfig, virtualInit, linked);

	/// <summary>Initializes the companion Youlla sequence (<c>0x00684D10</c>).</summary>
	[Original(0x00684D10)]
	public static PhotonBlastInstance InitializeCompanion(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		Action? linked = null) =>
		InitializeCore(instance, args, YoullaCompanionConfig, null, linked);

	private static PhotonBlastInstance InitializeCore(
		PhotonBlastInstance instance,
		in PhotonBlastLaunchArgs args,
		BlastInitializerConfig cfg,
		Action? virtualInit,
		Action? linked)
	{
		ArgumentNullException.ThrowIfNull(instance);

		BlastInitialState.InitializeSubObject(instance.SubObject, linked);
		instance.PowerLevel = BinaryPrimitives.ReadInt32LittleEndian(instance.SubObject.State.AsSpan(336));
		instance.PrimaryVtable = cfg.PrimaryVtable;
		instance.SecondaryVtable = cfg.SecondaryVtable;
		instance.BlastType = cfg.FieldBlastType;
		instance.Position = args.Origin;
		instance.OwnerEntityId = args.OwnerEntityId;

		if (cfg.ColliderTemplate is not null)
		{
			instance.ColliderState.Position = args.Origin;
			EntityColliderSet.InitializeAndUpdate(instance.ColliderState, cfg.ColliderTemplate);
			EntityColliderSet.UpdateWorldCenters(instance.ColliderState);
			FieldEntityEntry entry = new(0xFFFF, instance);
			FieldEntityRegistry.RegisterWithAutoId(entry);
			instance.RegistryEntry = entry;
		}

		object? owner = FieldEntityRegistry.FindById(instance.OwnerEntityId);
		if (cfg.StoreOwnerEntity)
			instance.OwnerEntity = owner;
		if (TryGetEntityTransform(owner, out _, out int ownerRotationY))
		{
			instance.RotationY = ownerRotationY;
			if (cfg.ColliderTemplate is not null)
				instance.ColliderState.RotationY = ownerRotationY;
		}

		BlastAssetBundle? assets = BlastRenderTasks.Assets;
		if (assets is not null)
		{
			if (assets.VariantHandles.TryGetValue(cfg.AssetPairOffset, out (uint mesh, uint tex) pair))
			{
				instance.MeshHandle = pair.mesh;
				instance.TextureHandle = pair.tex;
			}
			instance.MotionRig.MotionBank = assets.MotionBank;
		}

		instance.MotionRig.Mappings =
		[
			new PlayerMotionMapping { Handle = 3, MotionSlotIndex = cfg.MotionSlot0, BlendWeightZ = 1.0f, Flags = 0u },
			new PlayerMotionMapping { Handle = 1, MotionSlotIndex = cfg.MotionSlot1, BlendWeightZ = 1.0f, Flags = 0u },
		];
		instance.MotionRig.ApplyMotionPreset(1);

		instance.SequenceFlag = 1;
		instance.IsBurstMode = args.IsBurstMode;
		instance.SpecialFlag = args.SpecialFlag;
		instance.SoloActivated = 0;
		instance.TrailingState = 0;

		if (cfg.SpawnsCompanion)
		{
			PhotonBlastLaunchArgs companionArgs = new(
				args.Origin,
				instance.OwnerEntityId,
				args.IsBurstMode,
				args.SpecialFlag,
				ViewportResetFlag: 4,
				PowerLevel: 0x3F800000);
			instance.Companion = InitializeCompanion(new PhotonBlastInstance(), companionArgs, linked);
		}

		if (cfg.SpawnRingAndAura)
		{
			instance.SubState77 = cfg.SubState77;
			virtualInit?.Invoke();

			int mode = SoundSelection.CurrentMode();
			int ringMode = cfg.UseModeRange11To14ForRing
				? (mode is >= 11 and <= 14 ? 1 : 0)
				: (mode is (<= 3 and >= 0) or (>= 19 and <= 22) ? 1 : 0);

			BlastTaskObject ringTask = new();
			BinaryPrimitives.WriteInt32LittleEndian(ringTask.State.AsSpan(0xA8), ringMode);
			BlastRenderTasks.InitializeRing(ringTask, instance.Position, linked);
			instance.RingTask = ringTask;
		}

		if (cfg.RunsGollaLockOn)
			RunGollaLockOn(instance, args.PowerLevel);

		switch (cfg.ViewportClear)
		{
			case ViewportClearKind.Secondary:
				BlastInitialState.ClearSecondaryViewportState(instance.SubObject);
				break;
			case ViewportClearKind.GollaOrbit:
				instance.ResetGollaOrbitState();
				break;
			default:
				BlastInitialState.ClearViewportState(instance.SubObject);
				break;
		}

		if (cfg.SpawnRingAndAura)
		{
			if (instance.SpecialFlag == 1)
				instance.ActionFlags |= 1u;
			instance.PowerLevel = args.PowerLevel;
		}

		if (instance.IsBurstMode != 0)
		{
			if (TryGetEntityTransform(FieldEntityRegistry.FindById(instance.OwnerEntityId), out Vector3 burstPos, out int burstHeading))
				instance.BurstRecords = PhotonBlastBurstSpawner.SpawnForEntity(cfg.EmitterOrBurstType, burstPos, burstHeading);
			if (cfg.BurstTrack is not null)
				MusicLibrary.PlayTrack(cfg.BurstTrack);
		}
		else
		{
			instance.MotionRig.PoseWordB8 = 0;
			if (cfg.SpawnRingAndAura)
			{
				PhotonBlastCutsceneTrigger.Activate(
					(byte)cfg.CutsceneClipIndex,
					instance.Position,
					instance.RotationY,
					out int triggered);
				instance.CutsceneTriggered = triggered;
			}

			instance.IsBurstMode = 1;
			instance.SequenceFlag = 0;
			instance.SoloActivated = 1;

			if (cfg.SpawnRingAndAura)
			{
				Vector3 auraPos = instance.Position;
				if (!cfg.AuraAtSelfPosition && TryGetEntityTransform(FieldEntityRegistry.FindById(instance.OwnerEntityId), out Vector3 ownerPos, out _))
					auraPos = ownerPos;
				auraPos = new Vector3(auraPos.X, auraPos.Y + cfg.AuraYOffset, auraPos.Z);

				BlastTaskObject auraTask = new();
				if (cfg.AuraFadeStep == 0.04f)
					BlastRenderTasks.InitializeAuraDefault(auraTask, cfg.AuraBlastType, auraPos, cfg.AuraDuration, linked);
				else
					BlastRenderTasks.InitializeAura(auraTask, cfg.AuraBlastType, auraPos, cfg.AuraDuration, cfg.AuraFadeStep, linked);
				instance.AuraTask = auraTask;
			}

			instance.Emitters = PhotonBlastEmitterSpawner.InitializeEmitters(
				cfg.EmitterOrBurstType,
				instance.Position,
				instance.RotationY);

			if (cfg.SoloTrack is not null)
				MusicLibrary.PlayTrack(cfg.SoloTrack);
		}

		return instance;
	}

	private static void RunGollaLockOn(PhotonBlastInstance instance, int powerLevel)
	{
		instance.LockedTarget = null;
		FieldEntityRegistry.ClearHitBuffer();
		EntityColliderSet.ScanEnemyCollisions(instance.ColliderState, 0u, instance.RegistryEntry);

		if ((instance.ColliderState.Entries is { Length: > 0 } entries && (entries[0].Field18 & 0x100000u) != 0))
		{
			FieldEntityEntry? best = null;
			for (int i = 0; i < FieldEntityRegistry.HitBufferCapacity; i++)
			{
				FieldEntityEntry? candidate = FieldEntityRegistry.HitEntities[i];
				if (candidate is null)
					continue;

				if (best is null)
				{
					best = candidate;
					continue;
				}

				Vector3 bestVec = Vector3.Subtract(GetAimPosition(best), instance.Position);
				Vector3 candVec = Vector3.Subtract(GetAimPosition(candidate), instance.Position);
				if (candVec.LengthSquared() < bestVec.LengthSquared())
					best = candidate;

				object? ownerObj = FieldEntityRegistry.FindById(instance.OwnerEntityId);
				Vector3 forward = GetAimPosition(best);
				if (TryGetEntityTransform(ownerObj, out Vector3 ownerPos, out int ownerYaw))
					forward = Vector3.Subtract(forward, ownerPos);
				else
					ownerYaw = 0;

				Vector3.TryNormalize(ref forward);
				Vector3 zUnit = new(0.0f, 0.0f, 1.0f);
				Vector3 leftCone = Matrix4x4.Identity.RotateY(ownerYaw + 5461).TransformDirectionScaled(zUnit);
				Vector3 rightCone = Matrix4x4.Identity.RotateY(ownerYaw - 5461).TransformDirectionScaled(zUnit);
				if (Vector3.Dot(forward, leftCone) <= 0.65f || Vector3.Dot(forward, rightCone) <= 0.65f)
					best = null;
			}

			instance.LockedTarget = best;
		}

		if (instance.LockedTarget is not null)
			TargetMarkerRegistry.AddSecondaryMarker(instance.LockedTarget.EntityId, 2, powerLevel, allowDuplicate: false);
	}

	private static Vector3 GetAimPosition(FieldEntityEntry entry) =>
		entry.AimPoint != default ? entry.AimPoint : entry.Position;

	private static bool TryGetEntityTransform(object? entity, out Vector3 position, out int rotationY)
	{
		switch (entity)
		{
			case FieldEntityEntry entry:
				position = entry.Position;
				rotationY = entry.RotationY;
				return true;
			case PlayerCharacter player:
				position = player.Position;
				rotationY = player.Heading;
				return true;
			default:
				position = default;
				rotationY = 0;
				return false;
		}
	}
}
