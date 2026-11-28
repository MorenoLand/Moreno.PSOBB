using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scenes;

namespace PsoBB.Game;

/// <summary>One armor equipment entry read at <c>+0x1BC</c>/<c>+0x1BE</c> by the blast power formulas.</summary>
public sealed class PhotonBlastArmor
{
	/// <summary>Gets or sets the word at <c>+0x1BC</c>.</summary>
	public short Word444 { get; set; }

	/// <summary>Gets or sets the word at <c>+0x1BE</c>.</summary>
	public short Word446 { get; set; }
}

/// <summary>
/// The stats surface the blast walkers read off the resolved player entity stored at controller
/// <c>+0x38</c>: the 13-slot equipment table at <c>+0xDF8</c> consumed by <c>0x0069792C</c> and the
/// words at <c>+0x2CC</c>/<c>+0x2D0</c>/<c>+0x2D4</c>/<c>+0x31C</c>.
/// </summary>
public interface IPhotonBlastStats
{
	/// <summary>Gets the 13-slot equipment table at <c>+0xDF8</c> searched by <c>0x0069792C</c>.</summary>
	IReadOnlyList<PhotonBlastArmor?> Equipment { get; }

	/// <summary>Gets the word at <c>+0x2CC</c>.</summary>
	short Word716 { get; }

	/// <summary>Gets the word at <c>+0x2D0</c>.</summary>
	short Word720 { get; }

	/// <summary>Gets the word at <c>+0x2D4</c>.</summary>
	short Word724 { get; }

	/// <summary>Gets the word read through the pointer at <c>+0x31C</c>.</summary>
	short Pointer796Target { get; }
}

/// <summary>
/// The blast trigger controller object shared by <see cref="PhotonBlastProcessor.UpdateTrigger"/> and
/// the two trigger walkers.
/// </summary>
public sealed class PhotonBlastController
{
	/// <summary>Gets or sets the status word at <c>+0x08</c> updated by <see cref="PhotonBlastProcessor.UpdateTrigger"/>.</summary>
	public ushort FlagsWord { get; set; }

	/// <summary>Gets or sets the player slot id word at <c>+0x3C</c> resolved into <see cref="PlayerEntity"/>.</summary>
	public ushort PlayerSlotId { get; set; }

	/// <summary>Gets or sets the resolved player entity at <c>+0x38</c> (the blast stats surface).</summary>
	public object? PlayerEntity { get; set; }

	/// <summary>Gets or sets the trigger counter at <c>+0x44</c>.</summary>
	public int TriggerCounter { get; set; }

	/// <summary>Gets or sets the trigger counter limit at <c>+0x48</c>.</summary>
	public int TriggerLimit { get; set; }

	/// <summary>Gets or sets the gate at <c>+0x4C</c> that routes <see cref="PhotonBlastProcessor.UpdateTrigger"/> to the alternate path.</summary>
	public int AlternateGate { get; set; }

	/// <summary>Gets the three blast type slots at <c>+0x50</c>.</summary>
	public int[] BlastTypes { get; } = new int[3];

	/// <summary>Gets the four party slot ids at <c>+0x60</c> used for marker registration.</summary>
	public int[] MarkerPartySlots { get; } = new int[4];

	/// <summary>Gets or sets the first blast scale at <c>+0x28</c>.</summary>
	public int ScaleA { get; set; }

	/// <summary>Gets or sets the second blast scale at <c>+0x40</c>. The auto sequencer reads the same dword as its step limit.</summary>
	public int ScaleB { get; set; }

	/// <summary>Gets or sets the active auto-blast task at <c>+0x1C</c> created by the sequencer.</summary>
	public GameTask? BlastObject { get; set; }

	/// <summary>Gets or sets the auto-blast step counter at <c>+0x20</c>.</summary>
	public int StepCounter { get; set; }

	/// <summary>Gets or sets the auto-blast state at <c>+0x24</c> (0 idle, 1 active, 2 finish).</summary>
	public int BlastState { get; set; }

	/// <summary>Gets or sets the blast spawn position triple at <c>+0x2C</c>.</summary>
	public Vector3 SpawnPosition { get; set; }

	/// <summary>Gets the four per-step blast scales at <c>+0x70</c> passed to the initializers.</summary>
	public int[] StepScales { get; } = new int[4];

	/// <summary>Gets the four party slot ids at <c>+0x80</c> consumed by the trigger walkers.</summary>
	public int[] PartySlotIds { get; } = new int[4];
}

/// <summary>
/// The entity view the trigger walkers consume where the original reads raw fields at <c>+0x1C</c>,
/// <c>+0x30</c>, <c>+0x38</c> and <c>+0x300</c>.
/// </summary>
public readonly record struct PhotonBlastTargetData(
	ushort EntityId,
	bool SpeedFlag,
	uint[] Vector56,
	uint[] Vector768);

/// <summary>
/// Dispatch seams replacing the entity virtual calls, sound calls and effect spawns of the trigger walkers.
/// </summary>
public sealed class PhotonBlastTriggerHooks
{
	/// <summary>Invoked where the original dispatches the entity vtable slot <c>+0x60</c> with (stats, kind, power, 0, -1, -1).</summary>
	public Action<PhotonBlastTargetData, int, float>? AttackTriggered { get; init; }

	/// <summary>Resolves the blast entity view where the original reads the raw entity fields; null when the entity is absent.</summary>
	public Func<object?, PhotonBlastTargetData?>? ReadTarget { get; init; }

	/// <summary>Invoked where the original calls <c>0x00814298</c> with (soundId, 0, 0, 0).</summary>
	public Action<int>? SoundPlayed { get; init; }

	/// <summary>Invoked where the original calls <c>0x00814298</c> with (soundId, position, 0, 0).</summary>
	public Action<int, float[]>? SoundPlayedPositional { get; init; }

	/// <summary>
	/// Invoked where the original allocates the blast task and calls its per-type initializer
	/// (<c>0x006802C0</c>, <c>0x00680BA0</c>, <c>0x006814DC</c>, <c>0x00682594</c>, <c>0x00683858</c>,
	/// <c>0x0068416C</c>); returns the new task or <see langword="null"/> when allocation fails.
	/// </summary>
	public Func<PhotonBlastSpawnRequest, GameTask?>? BlastSpawned { get; init; }

	/// <summary>Invoked where the original calls <c>0x0050B7A4</c> with (entity vector, effect id, 16).</summary>
	public Func<uint[], int, short, EffectSpawnRecord?>? SpawnEffect { get; init; }

	/// <summary>Invoked where the original calls <c>0x0050AC1C</c> with (entity vector, effect id, 0, 15, 16).</summary>
	public Func<uint[], int, int, int, short, EffectSpawnRecord?>? SpawnViewportEffect { get; init; }
}

/// <summary>
/// The arguments the auto sequencer passes to the per-type blast initializer.
/// </summary>
public readonly record struct PhotonBlastSpawnRequest(
	int BlastType,
	int AllocationSize,
	Vector3 Position,
	bool IsFirstStep,
	bool HasMoreSteps,
	float StepScale);

/// <summary>
/// Fires the target-marker trigger walkers (<c>0x0067EF10</c>, <c>0x0067FA2C</c>) and the blast
/// trigger update (<c>0x0067EE70</c>).
/// </summary>
public static class PhotonBlastProcessor
{
	private const short SpawnFlags = 16;
	private const int TriggerEffectId = 504;
	private const int BurstEffectIdA = 364;
	private const int BurstEffectIdB = 365;
	private const int BurstEffectIdViewport = 366;
	private const int BurstEffectIdC = 367;
	private const int HitSoundId = 149;
	private const int ChargeSoundIdA = 151;
	private const int ChargeSoundIdB = 155;
	private const int ChargeSoundIdC = 157;

	/// <summary>Gets the four trigger scratch globals cleared by both walkers (<c>0x00A904A0</c>).</summary>
	[OriginalGlobal(0x00A904A0)]
	public static int[] TriggerScratch { get; } = new int[4];

	// Primary walker constants: 0x0093BD18 base, 0x0093BD00/0x0093BCFC type 1, 0x0093BD08/0x0093BD04
	// types 2-3, 0x0093BD0C type 4, 0x0093BD14/0x0093BD10 type 5, 0x0093BCF8/0x0093BCF4 type 0,
	// 0x0093BC90 scale.
	private static readonly BlastConstants PrimaryConstants = new(0.0f, 2.5f, 0.025f, 15.0f, 0.15f, 7.5f, 0.075f, 0.5f, 0.1f, 20.0f, 0.01);

	// Secondary walker constants: 0x0093BCF0 base, 0x0093BCD8/0x0093BCD4 type 1, 0x0093BCE0/0x0093BCDC
	// types 2-3, 0x0093BCE4 type 4, 0x0093BCEC/0x0093BCE8 type 5, 0x0093BCD0/0x0093BCCC type 0,
	// 0x0093BC88 scale.
	private static readonly BlastConstants SecondaryConstants = new(0.0f, 2.5f, 0.025f, 15.0f, 0.15f, 7.5f, 0.075f, 0.5f, 0.1f, 20.0f, 0.01);

	/// <summary>
	/// Fires the primary target markers and clears the trigger scratch globals (<c>0x0067EF10</c>).
	/// </summary>
	[Original(0x0067EF10)]
	public static void ProcessPrimaryTriggers(PhotonBlastController controller, PhotonBlastTriggerHooks hooks)
		=> ProcessTriggers(TargetMarkerRegistry.PrimaryMarkers, TargetMarkerRegistry.PrimaryCount, PrimaryConstants, controller, hooks);

	/// <summary>
	/// Fires the secondary target markers and clears the trigger scratch globals (<c>0x0067FA2C</c>).
	/// </summary>
	[Original(0x0067FA2C)]
	public static void ProcessSecondaryTriggers(PhotonBlastController controller, PhotonBlastTriggerHooks hooks)
		=> ProcessTriggers(TargetMarkerRegistry.SecondaryMarkers, TargetMarkerRegistry.SecondaryCount, SecondaryConstants, controller, hooks);

	/// <summary>
	/// Advances the blast trigger counter, registers party markers for blast types four and five and
	/// fires the primary walker (<c>0x0067EE70</c>). The gate path at <c>+0x4C</c> runs
	/// <see cref="UpdateAutoBlast"/> and returns 0; the original returns the auto-blast task pointer
	/// in eax, which its callers ignore.
	/// </summary>
	[Original(0x0067EE70)]
	public static int UpdateTrigger(PhotonBlastController controller, PhotonBlastTriggerHooks hooks)
	{
		controller.PlayerEntity = PlayerCharacter.GetSlot(controller.PlayerSlotId);
		if (controller.AlternateGate != 0)
		{
			UpdateAutoBlast(controller, hooks, hooks.BlastSpawned);
			return 0;
		}
		int counter = controller.TriggerCounter + 1;
		controller.TriggerCounter = counter;
		if (counter <= controller.TriggerLimit)
			return counter;
		for (int typeIndex = 0; typeIndex < controller.BlastTypes.Length; typeIndex++)
		{
			int blastType = controller.BlastTypes[typeIndex];
			if (blastType is 4 or 5)
			{
				for (int i = 0; i < controller.MarkerPartySlots.Length; i++)
				{
					uint slot = (uint)controller.MarkerPartySlots[i];
					if (slot < 4)
						TargetMarkerRegistry.AddPrimaryMarker(slot, blastType, allowDuplicate: true);
				}
			}
		}
		ProcessPrimaryTriggers(controller, hooks);
		controller.FlagsWord |= 1;
		return (int)(0xFFFF0001u | controller.FlagsWord);
	}

	/// <summary>
	/// Advances the auto photon-blast state machine (<c>0x0067F5B4</c>): state one clears the active
	/// task's suspend and render-skip bits, state two plays sound 174 at the spawn position, fires the
	/// secondary walker and flags the controller, and the idle state spawns the next per-type blast
	/// task through <paramref name="blastSpawned"/> until the step counter reaches the step limit.
	/// </summary>
	[Original(0x0067F5B4)]
	public static void UpdateAutoBlast(PhotonBlastController controller, PhotonBlastTriggerHooks hooks, Func<PhotonBlastSpawnRequest, GameTask?>? blastSpawned)
	{
		int step = controller.StepCounter;
		if (controller.BlastState == 1)
		{
			if (controller.BlastObject is not null)
			{
				controller.BlastObject.Flags &= ~GameTaskFlags.SuspendUpdate;
				controller.BlastObject.Flags &= ~GameTaskFlags.DisallowRender;
			}
			controller.BlastState = 0;
			return;
		}
		if (controller.BlastState == 2)
		{
			hooks.SoundPlayedPositional?.Invoke(174, [controller.SpawnPosition.X, controller.SpawnPosition.Y, controller.SpawnPosition.Z]);
			ProcessSecondaryTriggers(controller, hooks);
			controller.FlagsWord |= 1;
			return;
		}
		if (step != 0 && (controller.BlastObject?.AllParentsUnqueuedForDestruction() ?? true))
			return;
		int limit = controller.ScaleA;
		if (step == limit)
		{
			controller.BlastState = 2;
			return;
		}
		int blastType = controller.BlastTypes[step];
		if (step != 0 && blastType is 2 or 3)
		{
			PhotonBlastTargetData? resolved = hooks.ReadTarget?.Invoke(FieldEntityRegistry.FindById((ushort)TargetMarkerRegistry.LastSecondaryEntityId));
			if (resolved is not null)
			{
				uint[] position = resolved.Value.Vector56;
				controller.SpawnPosition = new Vector3(
					BitConverter.Int32BitsToSingle(unchecked((int)position[0])),
					BitConverter.Int32BitsToSingle(unchecked((int)position[1])),
					BitConverter.Int32BitsToSingle(unchecked((int)position[2])));
			}
		}
		int allocationSize = blastType switch
		{
			1 => 420,
			2 => 460,
			3 => 428,
			4 => 432,
			_ => 424,
		};
		if (blastType is >= 0 and <= 5)
		{
			GameTask? spawned = blastSpawned?.Invoke(new PhotonBlastSpawnRequest(
				blastType,
				allocationSize,
				controller.SpawnPosition,
				step == 0,
				step != limit - 1,
				controller.StepScales[step]));
			controller.BlastObject = spawned;
			if (spawned is not null)
			{
				spawned.Flags |= GameTaskFlags.SuspendUpdate;
				spawned.Flags |= GameTaskFlags.DisallowRender;
			}
			if (blastType is 4 or 5)
			{
				for (int i = 0; i < controller.MarkerPartySlots.Length; i++)
				{
					uint slot = (uint)controller.MarkerPartySlots[i];
					if (slot < 4)
						TargetMarkerRegistry.AddSecondaryMarker(slot, blastType, allowDuplicate: true);
				}
			}
		}
		else if (controller.BlastObject is not null)
		{
			controller.BlastObject.Flags |= GameTaskFlags.SuspendUpdate;
			controller.BlastObject.Flags |= GameTaskFlags.DisallowRender;
		}
		controller.StepCounter++;
		controller.BlastState = 1;
	}

	private readonly record struct BlastConstants(
		float Base,
		float Type0Attack,
		float Type0PerArmor,
		float Type1Attack,
		float Type1PerArmor,
		float Type23Attack,
		float Type23PerArmor,
		float Type4Attack,
		float Type5Attack,
		float Type5Cap,
		double Scale);

	private static void ProcessTriggers(TargetMarkerSlot[] slots, int count, BlastConstants constants, PhotonBlastController controller, PhotonBlastTriggerHooks hooks)
	{
		for (int i = 0; i < count; i++)
		{
			TargetMarkerSlot slot = slots[i];
			PhotonBlastTargetData? target = hooks.ReadTarget?.Invoke(FieldEntityRegistry.FindById((ushort)slot.EntityId));
			if (target is null)
				continue;
			int targetType = slot.TargetType;
			float power = ComputePower(constants, targetType, slot.Range, controller);
			float scaled = (float)(power * ((double)(controller.ScaleA * controller.ScaleB) * constants.Scale));
			if (targetType == 4)
			{
				for (int p = 0; p < controller.PartySlotIds.Length; p++)
				{
					PhotonBlastTargetData? member = hooks.ReadTarget?.Invoke(PlayerCharacter.GetSlot(controller.PartySlotIds[p]));
					if (member is null)
						continue;
					hooks.AttackTriggered?.Invoke(member.Value, 6, scaled);
					SpawnAndTag(hooks, member.Value.Vector768, TriggerEffectId, member.Value.EntityId);
				}
				if (target.Value.EntityId == Scene2TransitionOverlay.DisplayId)
					hooks.SoundPlayed?.Invoke(HitSoundId);
				hooks.AttackTriggered?.Invoke(target.Value, 6, scaled);
				SpawnAndTag(hooks, target.Value.Vector768, TriggerEffectId, target.Value.EntityId);
				EffectSpawnRecord? burstA = hooks.SpawnEffect?.Invoke(target.Value.Vector56, BurstEffectIdA, SpawnFlags);
				if (burstA is not null)
					EffectSpawn.SetEntityTag(burstA, (short)target.Value.EntityId);
				EffectSpawnRecord? burstB = hooks.SpawnEffect?.Invoke(target.Value.Vector56, BurstEffectIdB, SpawnFlags);
				if (burstB is null)
					continue;
				EffectSpawn.SetEntityTag(burstB, (short)target.Value.EntityId);
			}
			else if (targetType == 5)
			{
				for (int p = 0; p < controller.PartySlotIds.Length; p++)
				{
					PhotonBlastTargetData? member = hooks.ReadTarget?.Invoke(PlayerCharacter.GetSlot(controller.PartySlotIds[p]));
					if (member is null)
						continue;
					hooks.AttackTriggered?.Invoke(member.Value, member.Value.SpeedFlag ? 8 : 7, scaled);
					SpawnAndTag(hooks, member.Value.Vector768, TriggerEffectId, member.Value.EntityId);
				}
				hooks.AttackTriggered?.Invoke(target.Value, target.Value.SpeedFlag ? 8 : 7, scaled);
				SpawnAndTag(hooks, target.Value.Vector768, TriggerEffectId, target.Value.EntityId);
				for (int p = 0; p < controller.PartySlotIds.Length; p++)
				{
					PhotonBlastTargetData? member = hooks.ReadTarget?.Invoke(PlayerCharacter.GetSlot(controller.PartySlotIds[p]));
					if (member is not null)
						hooks.AttackTriggered?.Invoke(member.Value, 10, scaled);
				}
				hooks.AttackTriggered?.Invoke(target.Value, 10, scaled);
				for (int p = 0; p < controller.PartySlotIds.Length; p++)
				{
					PhotonBlastTargetData? member = hooks.ReadTarget?.Invoke(PlayerCharacter.GetSlot(controller.PartySlotIds[p]));
					if (member is not null)
						hooks.AttackTriggered?.Invoke(member.Value, 9, scaled);
				}
				hooks.AttackTriggered?.Invoke(target.Value, 9, scaled);
				if (target.Value.EntityId == Scene2TransitionOverlay.DisplayId)
				{
					hooks.SoundPlayed?.Invoke(ChargeSoundIdA);
					hooks.SoundPlayed?.Invoke(ChargeSoundIdB);
					hooks.SoundPlayed?.Invoke(ChargeSoundIdC);
				}
				EffectSpawnRecord? burstViewport = hooks.SpawnViewportEffect?.Invoke(target.Value.Vector56, BurstEffectIdViewport, 0, 15, SpawnFlags);
				if (burstViewport is not null)
					EffectSpawn.SetEntityTag(burstViewport, (short)target.Value.EntityId);
				EffectSpawnRecord? burstC = hooks.SpawnEffect?.Invoke(target.Value.Vector56, BurstEffectIdC, SpawnFlags);
				if (burstC is null)
					continue;
				EffectSpawn.SetEntityTag(burstC, (short)target.Value.EntityId);
			}
			else
			{
				hooks.AttackTriggered?.Invoke(target.Value, 4, scaled);
			}
		}
		for (int i = 0; i < TriggerScratch.Length; i++)
			TriggerScratch[i] = 0;
	}

	private static void SpawnAndTag(PhotonBlastTriggerHooks hooks, uint[] vector, int effectId, ushort entityId)
	{
		EffectSpawnRecord? spawn = hooks.SpawnEffect?.Invoke(vector, effectId, SpawnFlags);
		if (spawn is not null)
			EffectSpawn.SetEntityTag(spawn, (short)entityId);
	}

	private static float ComputePower(BlastConstants constants, int targetType, float range, PhotonBlastController controller)
	{
		float power = constants.Base;
		if (controller.PlayerEntity is IPhotonBlastStats stats)
		{
			PhotonBlastArmor? armor = PlayerStatusController.GetEquipmentSlot(stats.Equipment, 1u);
			if (armor is not null)
			{
				double attackWord = armor.Word444;
				double armorWord = armor.Word446;
				switch (targetType)
				{
					case 1:
						power = (float)(range + attackWord * constants.Type1Attack + armorWord * stats.Word720 * constants.Type1PerArmor);
						break;
					case 2:
						power = (float)(range + attackWord * constants.Type23Attack + (stats.Pointer796Target + stats.Word716) * armorWord * constants.Type23PerArmor);
						break;
					case 3:
						power = (float)(range + attackWord * constants.Type23Attack + armorWord * stats.Word724 * constants.Type23PerArmor);
						break;
					case 4:
						power = (float)(attackWord * constants.Type4Attack + range);
						break;
					case 5:
						double capped = attackWord * constants.Type5Attack;
						power = capped >= constants.Type5Cap ? constants.Type5Cap : (float)capped;
						break;
					case 0:
						power = (float)(range + attackWord * constants.Type0Attack + (stats.Pointer796Target + stats.Word716) * armorWord * constants.Type0PerArmor);
						break;
				}
			}
		}
		return power;
	}
}
