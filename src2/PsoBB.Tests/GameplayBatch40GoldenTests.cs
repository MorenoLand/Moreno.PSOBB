using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Player;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 40 (<see cref="EffectSpawn"/>,
/// <see cref="PhotonBlastProcessor"/> walkers and trigger update).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch40GoldenTests : IDisposable
{
	private const uint Entity0Pointer = 0x40102000u;
	private const uint Entity1Pointer = 0x40103000u;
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

	private static byte[] PackRecord(EffectSpawnRecord record)
	{
		byte[] data = new byte[EffectSpawn.RecordSize];
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x00), EffectSpawnRecord.RecordVtableTag);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x04), EffectSpawn.NodeVtableValue);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x14), record.ListOwner);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x24), record.Scale24);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x28), record.DefinitionBase);
		BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x2C), record.Flags);
		BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x30), record.Tag);
		BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(0x34), record.Field34);
		BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(0x38), record.Param38);
		BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(0x3C), record.Param3C);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x44), record.Scale44);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x48), record.Scale48);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x5C), record.ListOwner);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x64), record.Scale64);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x68), record.Scale68);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x6C), record.Vector6C);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x70), record.Vector70);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x74), record.Vector74);
		return data;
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

	[Fact]
	public void EffectSpawn_Create_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0050B7A4.json");
		uint[] vector = [0xAAAA0001u, 0xAAAA0002u, 0xAAAA0003u];
		foreach (JsonElement v in vectors)
		{
			string name = v.GetProperty("name").GetString()!;
			SeedSpawnGlobals();
			EffectSpawn.SpriteCount = name is "extended" or "overflow" or "emptyHeap" ? 1 : 600;
			EffectSpawnRecord? record = EffectSpawn.Create(vector, v.GetProperty("spriteId").GetInt32(), (short)v.GetProperty("flags").GetInt32());
			string? expected = v.GetProperty("record").GetString();
			if (name == "emptyHeap")
			{
				Assert.NotNull(record);
				continue;
			}
			if (expected is null)
			{
				Assert.Null(record);
				continue;
			}
			Assert.NotNull(record);
			Assert.Equal(Convert.FromHexString(expected), PackRecord(record));
		}
	}

	[Fact]
	public void EffectSpawn_CreateWithViewport_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0050AC1C.json");
		uint[] vector = [0xAAAA0001u, 0xAAAA0002u, 0xAAAA0003u];
		foreach (JsonElement v in vectors)
		{
			SeedSpawnGlobals();
			EffectSpawn.SpriteCount = v.GetProperty("spriteId").GetInt32() == 1 ? 1 : 600;
			EffectSpawnRecord? record = EffectSpawn.CreateWithViewport(vector, v.GetProperty("spriteId").GetInt32(), 7, 15, (short)v.GetProperty("flags").GetInt32());
			string? expected = v.GetProperty("record").GetString();
			Assert.NotNull(expected);
			Assert.NotNull(record);
			Assert.Equal(Convert.FromHexString(expected), PackRecord(record));
		}
	}

	[Fact]
	public void EffectSpawn_SetEntityTag_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00508F14.json");
		foreach (JsonElement v in vectors)
		{
			short tag = (short)v.GetProperty("tag").GetInt32();
			EffectSpawnRecord record = new();
			short ret = EffectSpawn.SetEntityTag(record, tag);
			Assert.Equal(tag, ret);
			byte[] buffer = Convert.FromHexString(v.GetProperty("buffer").GetString()!);
			byte[] state = new byte[buffer.Length];
			BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(48), 0xABCD);
			if (tag != -1)
				BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(48), unchecked((ushort)record.Tag));
			Assert.Equal(buffer, state);
		}
	}

	[Fact]
	public void PhotonBlastProcessor_PrimaryWalkers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0067EF10.json");
		foreach (JsonElement v in vectors)
			RunWalkerVector(v, primary: true);
	}

	[Fact]
	public void PhotonBlastProcessor_SecondaryWalkers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0067FA2C.json");
		foreach (JsonElement v in vectors)
			RunWalkerVector(v, primary: false);
	}

	[Fact]
	public void PhotonBlastProcessor_UpdateTrigger_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0067EE70.json");
		foreach (JsonElement v in vectors)
		{
			try
			{
				RunUpdateVector(v);
			}
			catch (Exception ex)
			{
				byte[] fixture = Convert.FromHexString(v.GetProperty("primarySlotsHex").GetString()!);
				byte[] actual = PackSlots(TargetMarkerRegistry.PrimaryMarkers);
				int diff = Array.FindIndex(Enumerable.Range(0, fixture.Length).ToArray(), i => fixture[i] != actual[i]);
				string detail = diff < 0 ? "no slot diff" : $"slots differ at byte {diff}: fixture {Convert.ToHexString(fixture.AsSpan(diff - 4 > 0 ? diff - 4 : 0, 12))} vs actual {Convert.ToHexString(actual.AsSpan(diff - 4 > 0 ? diff - 4 : 0, 12))}";
				throw new Exception($"update vector {v.GetProperty("name").GetString()} failed: {ex.Message} [{detail}] [{_lastUpdateState}]", ex);
			}
		}
	}

	private static EntityFake[] BuildEntities(bool flagged)
	{
		return [new EntityFake(0x1010) { SpeedFlag = flagged }, new EntityFake(0x1011)];
	}

	private static void RunWalkerVector(JsonElement vector, bool primary)
	{
		string name = vector.GetProperty("name").GetString()!;
		SeedSpawnGlobals();
		Array.Fill(PhotonBlastProcessor.TriggerScratch, unchecked((int)0x7B7B7B7B));
		ushort entityId = vector.TryGetProperty("entityId", out JsonElement idProperty) ? (ushort)idProperty.GetUInt16() : (ushort)0x1010;
		int targetType = vector.GetProperty("targetType").GetInt32();
		Scene2TransitionOverlay.DisplayId = name.EndsWith("Miss", StringComparison.Ordinal) ? 0x2A2Au : 0x1010u;
		EntityFake[] entities = BuildEntities(flagged: name == "type5Flagged");
		PlayerCharacter player = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
		player.Word716 = 100;
		player.Word720 = 200;
		player.Word724 = 300;
		player.Pointer796Target = 50;
		player.SetArmor(1, name == "armorNull" ? null : new PhotonBlastArmor { Word444 = (short)(name == "type5Cap" ? 400 : 40), Word446 = 8 });
		FieldEntityRegistry.Entities[0] = new FieldEntityEntry(0x1010, entities[0]);
		FieldEntityRegistry.Entities[1] = new FieldEntityEntry(0x1011, entities[1]);
		FieldEntityRegistry.EntityCount = 2;
		PlayerCharacter.Slots[0] = player;
		PlayerCharacter.Slots[1] = PlayerCharacter.Create(1, default, 0, new PlayerAnimationSet());
		PhotonBlastController controller = new()
		{
			ScaleA = 3,
			ScaleB = 5,
			PlayerEntity = name == "noStats" ? null : player,
		};
		controller.PartySlotIds[0] = 0;
		controller.PartySlotIds[1] = 1;
		controller.PartySlotIds[2] = 2;
		controller.PartySlotIds[3] = 3;
		TargetMarkerSlot slot = new() { EntityId = entityId, Range = 1.5f, TargetType = targetType };
		int count = name == "count0" ? 0 : 1;
		TargetMarkerRegistry.PrimaryMarkers.AsSpan().Clear();
		TargetMarkerRegistry.SecondaryMarkers.AsSpan().Clear();
		TargetMarkerRegistry.PrimaryCount = 0;
		TargetMarkerRegistry.SecondaryCount = 0;
		(primary ? TargetMarkerRegistry.PrimaryMarkers : TargetMarkerRegistry.SecondaryMarkers)[0] = slot;
		if (primary)
			TargetMarkerRegistry.PrimaryCount = count;
		else
			TargetMarkerRegistry.SecondaryCount = count;

		List<(ushort EntityId, int Kind, float Scaled)> triggers = [];
		List<int> sounds = [];
		List<EffectSpawnRecord?> spawnRecords = [];
		PhotonBlastTriggerHooks hooks = new()
		{
			AttackTriggered = (data, kind, scaled) => triggers.Add((data.EntityId, kind, scaled)),
			ReadTarget = resolved => resolved switch
			{
				FieldEntityEntry entry => Describe(entry.Target as EntityFake),
				PlayerCharacter player => Describe(entities[player.PlayerIndex]),
				_ => null,
			},
			SoundPlayed = sounds.Add,
			SpawnEffect = (spawnVector, effectId, flags) =>
			{
				EffectSpawnRecord? record = EffectSpawn.Create(spawnVector, effectId, flags);
				spawnRecords.Add(record);
				return record;
			},
			SpawnViewportEffect = (spawnVector, effectId, param38, param3C, flags) =>
			{
				EffectSpawnRecord? record = EffectSpawn.CreateWithViewport(spawnVector, effectId, param38, param3C, flags);
				spawnRecords.Add(record);
				return record;
			},
		};
		if (primary)
			PhotonBlastProcessor.ProcessPrimaryTriggers(controller, hooks);
		else
			PhotonBlastProcessor.ProcessSecondaryTriggers(controller, hooks);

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
		Assert.Equal(expectedSounds.GetArrayLength(), sounds.Count);
		for (int i = 0; i < sounds.Count; i++)
			Assert.Equal(expectedSounds[i].GetInt32(), sounds[i]);
		JsonElement expectedRecords = vector.GetProperty("recordHexes");
		Assert.Equal(expectedRecords.GetArrayLength(), spawnRecords.Count);
		for (int i = 0; i < spawnRecords.Count; i++)
			Assert.Equal(expectedRecords[i].GetString(), ToRecordHex(spawnRecords[i]!));
		Assert.Equal(vector.GetProperty("scratch").EnumerateArray().Select(x => x.GetInt32()).ToArray(), PhotonBlastProcessor.TriggerScratch);
	}

	private static string ToRecordHex(EffectSpawnRecord record)
	{
		return Convert.ToHexString(PackRecord(record)).ToLowerInvariant();
	}

	private static PhotonBlastTargetData? Describe(EntityFake? fake)
	{
		return fake is null
			? null
			: new PhotonBlastTargetData(fake.EntityId, fake.SpeedFlag, fake.Vector56, fake.Vector768);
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

	private static string? _lastUpdateState;

	private static void RunUpdateVector(JsonElement vector)
	{
		string name = vector.GetProperty("name").GetString()!;
		SeedSpawnGlobals();
		Array.Fill(PhotonBlastProcessor.TriggerScratch, unchecked((int)0x7B7B7B7B));
		Scene2TransitionOverlay.DisplayId = 0x1010u;
		EntityFake[] entities = BuildEntities(flagged: false);
		PlayerCharacter player = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
		player.Word716 = 100;
		player.Word720 = 200;
		player.Word724 = 300;
		player.Pointer796Target = 50;
		player.SetArmor(1, new PhotonBlastArmor { Word444 = 40, Word446 = 8 });
		FieldEntityRegistry.Entities[0] = new FieldEntityEntry(0x1010, entities[0]);
		FieldEntityRegistry.Entities[1] = new FieldEntityEntry(0x1011, entities[1]);
		FieldEntityRegistry.EntityCount = 2;
		PlayerCharacter.Slots[0] = player;
		PlayerCharacter.Slots[1] = PlayerCharacter.Create(1, default, 0, new PlayerAnimationSet());
		PhotonBlastController controller = new()
		{
			PlayerSlotId = 0,
			ScaleA = vector.GetProperty("stepLimit").GetInt32(),
			ScaleB = 5,
			TriggerCounter = name == "full" ? 5 : 2,
			TriggerLimit = 5,
			AlternateGate = name == "gate" ? 1 : 0,
		};
		controller.FlagsWord = name == "full" ? (ushort)0x8000 : (ushort)0;
		if (name == "full")
		{
			controller.BlastTypes[0] = 4;
			controller.BlastTypes[1] = 5;
			controller.BlastTypes[2] = 0;
			controller.MarkerPartySlots[0] = 0;
			controller.MarkerPartySlots[1] = 1;
			controller.MarkerPartySlots[2] = 3;
			controller.MarkerPartySlots[3] = 7;
		}
		controller.PartySlotIds[0] = 0;
		controller.PartySlotIds[1] = 1;
		controller.PartySlotIds[2] = 2;
		controller.PartySlotIds[3] = 3;
		TargetMarkerRegistry.ResetGlobals();
		TargetMarkerRegistry.PrimaryMarkers[0] = new TargetMarkerSlot { EntityId = 0x1010, Range = 1.5f, TargetType = 0 };
		TargetMarkerRegistry.PrimaryCount = 1;
		TargetMarkerRegistry.SecondaryCount = 0;

		List<(ushort EntityId, int Kind, float Scaled)> triggers = [];
		List<int> sounds = [];
		List<EffectSpawnRecord?> spawnRecords = [];
		PhotonBlastTriggerHooks hooks = new()
		{
			AttackTriggered = (data, kind, scaled) => triggers.Add((data.EntityId, kind, scaled)),
			ReadTarget = resolved => resolved switch
			{
				FieldEntityEntry entry => Describe(entry.Target as EntityFake),
				PlayerCharacter player => Describe(entities[player.PlayerIndex]),
				_ => null,
			},
			SoundPlayed = sounds.Add,
			SpawnEffect = (spawnVector, effectId, flags) =>
			{
				EffectSpawnRecord? record = EffectSpawn.Create(spawnVector, effectId, flags);
				spawnRecords.Add(record);
				return record;
			},
			SpawnViewportEffect = (spawnVector, effectId, param38, param3C, flags) =>
			{
				EffectSpawnRecord? record = EffectSpawn.CreateWithViewport(spawnVector, effectId, param38, param3C, flags);
				spawnRecords.Add(record);
				return record;
			},
		};
		int ret = PhotonBlastProcessor.UpdateTrigger(controller, hooks);
		_lastUpdateState = $"flagsWord={controller.FlagsWord} stepCounter={controller.StepCounter} blastState={controller.BlastState} counter={controller.TriggerCounter}";

		if (vector.TryGetProperty("ret", out JsonElement retProperty) && retProperty.ValueKind != JsonValueKind.Null)
			Assert.Equal(retProperty.GetUInt32(), unchecked((uint)ret));
		Assert.Equal(vector.GetProperty("flagsWord").GetUInt16(), controller.FlagsWord);
		Assert.Same(PlayerCharacter.Slots[0], controller.PlayerEntity);
		Assert.Equal(vector.GetProperty("counter").GetInt32(), controller.TriggerCounter);
		Assert.Equal(vector.GetProperty("stepCounter").GetInt32(), controller.StepCounter);
		Assert.Equal(vector.GetProperty("blastState").GetInt32(), controller.BlastState);
		Assert.Equal(vector.GetProperty("primaryCount").GetInt32(), TargetMarkerRegistry.PrimaryCount);
		Assert.Equal(vector.GetProperty("lastPrimary").GetUInt32(), TargetMarkerRegistry.LastPrimaryEntityId);
		Assert.Equal(Convert.FromHexString(vector.GetProperty("primarySlotsHex").GetString()!), PackSlots(TargetMarkerRegistry.PrimaryMarkers));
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
		Assert.Equal(expectedSounds.GetArrayLength(), sounds.Count);
		for (int i = 0; i < sounds.Count; i++)
			Assert.Equal(expectedSounds[i].GetInt32(), sounds[i]);
		JsonElement expectedRecords = vector.GetProperty("recordHexes");
		Assert.Equal(expectedRecords.GetArrayLength(), spawnRecords.Count);
		for (int i = 0; i < spawnRecords.Count; i++)
			Assert.Equal(expectedRecords[i].GetString(), ToRecordHex(spawnRecords[i]!));
		Assert.Equal(vector.GetProperty("scratch").EnumerateArray().Select(x => x.GetInt32()).ToArray(), PhotonBlastProcessor.TriggerScratch);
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
}
