using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 41 (<see cref="PhotonBlastProcessor.UpdateAutoBlast"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch41GoldenTests : IDisposable
{
	private const uint Entity0Pointer = 0x40102000u;
	private const uint Entity1Pointer = 0x40103000u;
	private const uint TaskPointer = 0x40113000u;
	private const uint StandardTableBase = 0x40101200u;
	private const uint ExtendedTableBase = 0x40101400u;
	private const uint DefaultListOwner = 0x40101000u;
	private const uint AlternateListOwner = 0x40101100u;
	private const uint NodeVtableValue = 0x00A72C18u;

	public void Dispose()
	{
		TargetMarkerRegistry.ResetGlobals();
		PlayerCharacter.ResetGlobals();
		FieldEntityRegistry.Reset();
		Scene2TransitionOverlay.Reset();
		Array.Clear(PhotonBlastProcessor.TriggerScratch);
		EffectSpawn.SpriteCount = 1;
		EffectSpawn.StandardTableBase = 0;
		EffectSpawn.ExtendedTableBase = 0;
		EffectSpawn.DefaultListOwner = 0;
		EffectSpawn.AlternateListOwner = 0;
		EffectSpawn.NodeVtableValue = NodeVtableValue;
	}

	private sealed class BlastStats : IPhotonBlastStats
	{
		private readonly PhotonBlastArmor?[] _equipment = new PhotonBlastArmor?[13];

		public IReadOnlyList<PhotonBlastArmor?> Equipment => _equipment;

		public void SetArmor(int index, PhotonBlastArmor? armor) => _equipment[index] = armor;

		public short Word716 => 100;

		public short Word720 => 200;

		public short Word724 => 300;

		public short Pointer796Target => 50;
	}

	private sealed class EntityFake
	{
		public EntityFake(ushort entityId)
		{
			EntityId = entityId;
		}

		public ushort EntityId { get; }

		public bool SpeedFlag { get; init; }

		public uint[] Vector56 { get; } = [0x11111111u, 0x22222222u, 0x33333333u];

		public uint[] Vector768 { get; } = [0x77777777u, 0x88888888u, 0x99999999u];
	}

	private static byte[] PackSlots(TargetMarkerSlot[] slots)
	{
		byte[] data = new byte[slots.Length * 12];
		for (int i = 0; i < slots.Length; i++)
		{
			int offset = i * 12;
			BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), slots[i].EntityId);
			BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(offset + 4), slots[i].Range);
			BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset + 8), slots[i].TargetType);
		}
		return data;
	}

	private static byte[] PackPosition(Vector3 position)
	{
		byte[] data = new byte[16];
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0), position.X);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(4), position.Y);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(8), position.Z);
		return data;
	}

	private static ushort MapPointer(uint pointer)
	{
		return pointer switch
		{
			Entity0Pointer => 0x1010,
			Entity1Pointer => 0x1011,
			_ => throw new InvalidOperationException($"Unknown entity pointer {pointer:X8}"),
		};
	}

	private static void SeedSpawnGlobals()
	{
		EffectSpawn.SpriteCount = 600;
		EffectSpawn.StandardTableBase = StandardTableBase;
		EffectSpawn.ExtendedTableBase = ExtendedTableBase;
		EffectSpawn.DefaultListOwner = DefaultListOwner;
		EffectSpawn.AlternateListOwner = AlternateListOwner;
		EffectSpawn.NodeVtableValue = NodeVtableValue;
	}

	private static Vector3 PackPositionSeed(string hex)
	{
		byte[] data = Convert.FromHexString(hex);
		return new Vector3(
			BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(0)),
			BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(4)),
			BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(8)));
	}

	private static void RunAutoVector(JsonElement vector)
	{
		string name = vector.GetProperty("name").GetString()!;
		SeedSpawnGlobals();
		Array.Fill(PhotonBlastProcessor.TriggerScratch, unchecked((int)0x7B7B7B7B));
		Scene2TransitionOverlay.DisplayId = 0x1010u;
		EntityFake entity = new(0x1010) { SpeedFlag = false };
		EntityFake secondEntity = new(0x1011);
		BlastStats stats = new();
		stats.SetArmor(1, new PhotonBlastArmor { Word444 = 40, Word446 = 8 });
		FieldEntityRegistry.Entities[0] = new FieldEntityEntry(0x1010, entity);
		FieldEntityRegistry.Entities[1] = new FieldEntityEntry(0x1011, secondEntity);
		FieldEntityRegistry.EntityCount = 2;
		PlayerCharacter player = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
		player.Word716 = 100;
		player.Word720 = 200;
		player.Word724 = 300;
		player.Pointer796Target = 50;
		player.SetArmor(1, new PhotonBlastArmor { Word444 = 40, Word446 = 8 });
		PlayerCharacter.Slots[0] = player;
		int blastType = vector.GetProperty("blastType").GetInt32();
		PhotonBlastController controller = new()
		{
			BlastState = vector.GetProperty("stateSeed").GetInt32(),
			StepCounter = vector.GetProperty("stepSeed").GetInt32(),
			ScaleA = vector.GetProperty("stepLimit").GetInt32(),
			PlayerEntity = player,
			SpawnPosition = PackPositionSeed(vector.GetProperty("positionSeedHex").GetString() ?? "00000000000000000000000000000000"),
			FlagsWord = vector.GetProperty("flagsSeed").GetUInt16(),
		};
		if (name is "state1" or "posCopy" or "gatePass" or "gateBlock" or "unknownType")
		{
			controller.BlastObject = new GameTask();
			if (name == "state1")
				controller.BlastObject.Flags = GameTaskFlags.SuspendUpdate | GameTaskFlags.DisallowRender | (GameTaskFlags)0x1;
			if (name == "posCopy")
			{
				entity.Vector56[0] = BitConverter.SingleToUInt32Bits(1.5f);
				entity.Vector56[1] = BitConverter.SingleToUInt32Bits(2.5f);
				entity.Vector56[2] = BitConverter.SingleToUInt32Bits(3.5f);
			}
			if (name == "posCopy" || name == "gatePass")
				controller.BlastObject.Flags |= GameTaskFlags.QueueDestruction;
		}
		if (blastType >= 0)
			controller.BlastTypes[vector.GetProperty("stepSeed").GetInt32()] = blastType;
		controller.MarkerPartySlots[0] = 0;
		controller.MarkerPartySlots[1] = 1;
		controller.MarkerPartySlots[2] = 3;
		controller.MarkerPartySlots[3] = 7;
		TargetMarkerRegistry.ResetGlobals();
		if (name == "state2")
		{
			TargetMarkerRegistry.SecondaryMarkers[0] = new TargetMarkerSlot { EntityId = 0x1010, Range = 1.5f, TargetType = 0 };
			TargetMarkerRegistry.SecondaryCount = 1;
		}
		TargetMarkerRegistry.LastSecondaryEntityId = vector.GetProperty("lastSecondarySeed").GetUInt32();
		List<(ushort EntityId, int Kind, float Scaled)> triggers = [];
		List<int> sounds = [];
		List<int> positionalSounds = [];
		List<PhotonBlastSpawnRequest> requests = [];
		PhotonBlastTriggerHooks hooks = new()
		{
			AttackTriggered = (data, kind, scaled) => triggers.Add((data.EntityId, kind, scaled)),
			ReadTarget = resolved => resolved switch
			{
				FieldEntityEntry entry when ReferenceEquals(entry.Target, entity) => new PhotonBlastTargetData(entity.EntityId, entity.SpeedFlag, entity.Vector56, entity.Vector768),
				FieldEntityEntry entry2 when ReferenceEquals(entry2.Target, secondEntity) => new PhotonBlastTargetData(secondEntity.EntityId, secondEntity.SpeedFlag, secondEntity.Vector56, secondEntity.Vector768),
				PlayerCharacter => new PhotonBlastTargetData(entity.EntityId, entity.SpeedFlag, entity.Vector56, entity.Vector768),
				_ => null,
			},
			SoundPlayed = sounds.Add,
			SoundPlayedPositional = (soundId, position) =>
			{
				positionalSounds.Add(soundId);
				Assert.Equal(controller.SpawnPosition.X, position[0]);
				Assert.Equal(controller.SpawnPosition.Y, position[1]);
				Assert.Equal(controller.SpawnPosition.Z, position[2]);
			},
			SpawnEffect = (spawnVector, effectId, flags) => EffectSpawn.Create(spawnVector, effectId, flags),
			SpawnViewportEffect = (spawnVector, effectId, param38, param3C, flags) => EffectSpawn.CreateWithViewport(spawnVector, effectId, param38, param3C, flags),
			BlastSpawned = request =>
			{
				requests.Add(request);
				return new GameTask();
			},
		};
		PhotonBlastProcessor.UpdateAutoBlast(controller, hooks, hooks.BlastSpawned);

		Assert.Equal(vector.GetProperty("stepCounter").GetInt32(), controller.StepCounter);
		Assert.Equal(vector.GetProperty("blastState").GetInt32(), controller.BlastState);
		Assert.Equal(vector.GetProperty("flagsWord").GetUInt16(), controller.FlagsWord);
		Assert.Equal(Convert.FromHexString(vector.GetProperty("positionHex").GetString()!), PackPosition(controller.SpawnPosition));
		Assert.Equal(vector.GetProperty("lastSecondary").GetUInt32(), TargetMarkerRegistry.LastSecondaryEntityId);
		Assert.Equal(vector.GetProperty("secondaryCount").GetInt32(), TargetMarkerRegistry.SecondaryCount);
		Assert.Equal(Convert.FromHexString(vector.GetProperty("secondarySlotsHex").GetString()!), PackSlots(TargetMarkerRegistry.SecondaryMarkers));

		JsonElement expectedTaskFlags = vector.GetProperty("taskFlags");
		bool expectsSpawn = vector.GetProperty("expectsSpawn").GetBoolean();
		Assert.Equal(expectsSpawn ? 1 : 0, requests.Count);
		if (controller.BlastObject is not null && !expectsSpawn)
			Assert.Equal(expectedTaskFlags.GetUInt16(), (ushort)controller.BlastObject.Flags);

		if (expectsSpawn)
		{
			PhotonBlastSpawnRequest request = requests[0];
			Assert.Equal(blastType, request.BlastType);
			Assert.Equal(blastType switch
			{
				1 => 420,
				2 => 460,
				3 => 428,
				4 => 432,
				_ => 424,
			}, request.AllocationSize);
			Assert.Equal(controller.SpawnPosition, request.Position);
			Assert.Equal(vector.GetProperty("requestIsFirst").GetBoolean(), request.IsFirstStep);
			Assert.Equal(vector.GetProperty("requestHasMore").GetBoolean(), request.HasMoreSteps);
			Assert.Equal((float)vector.GetProperty("requestScale").GetDouble(), request.StepScale);
			Assert.NotNull(controller.BlastObject);
			Assert.Equal(vector.GetProperty("spawnedFlags").GetUInt16(), (ushort)controller.BlastObject.Flags);
		}

		JsonElement expectedTriggers = vector.GetProperty("triggers");
		Assert.Equal(expectedTriggers.GetArrayLength(), triggers.Count);
		for (int i = 0; i < triggers.Count; i++)
		{
			JsonElement expected = expectedTriggers[i];
			Assert.Equal(MapPointer(expected.GetProperty("entityPtr").GetUInt32()), triggers[i].EntityId);
			Assert.Equal(expected.GetProperty("kind").GetInt32(), triggers[i].Kind);
			Assert.Equal(BitConverter.SingleToInt32Bits((float)expected.GetProperty("scaledBits").GetDouble()), BitConverter.SingleToInt32Bits(triggers[i].Scaled));
		}
		JsonElement expectedSounds = vector.GetProperty("sounds");
		Assert.Equal(expectedSounds.GetArrayLength(), sounds.Count + positionalSounds.Count);
		int plainIndex = 0;
		int positionalIndex = 0;
		for (int i = 0; i < expectedSounds.GetArrayLength(); i++)
		{
			int expectedId = expectedSounds[i].GetInt32();
			if (expectedId == 174)
			{
				Assert.Equal(174, positionalSounds[positionalIndex]);
				positionalIndex++;
			}
			else
			{
				Assert.Equal(expectedId, sounds[plainIndex]);
				plainIndex++;
			}
		}
		Assert.Equal(vector.GetProperty("scratch").EnumerateArray().Select(x => x.GetInt32()).ToArray(), PhotonBlastProcessor.TriggerScratch);
	}

	[Fact]
	public void PhotonBlastProcessor_AutoBlast_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0067F5B4.json");
		foreach (JsonElement vector in vectors)
		{
			try
			{
				RunAutoVector(vector);
			}
			catch (Exception ex)
			{
				throw new Exception($"vector {vector.GetProperty("name").GetString()} failed: {ex.Message}", ex);
			}
		}
	}
}
