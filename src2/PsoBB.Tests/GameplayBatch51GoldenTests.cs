using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 51 InventoryLookup &amp; PlayerItemHotbar (<c>0x0068AADC</c> family).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch51GoldenTests : IDisposable
{
	public GameplayBatch51GoldenTests()
	{
		InventoryLookup.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
		SoundSelection.OperationMode = 0;
	}

	public void Dispose()
	{
		InventoryLookup.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
		SoundSelection.OperationMode = 0;
	}

	[Fact]
	public void Batch51_InventoryLookupAndItemHotbar_MatchUnicornGolden()
	{
		JsonElement root = GoldenVectors.Load("0068AADC.json")[0];

		byte[] actualDesc = new byte[InventoryLookup.DescriptorSize];
		InventoryItemData builtItem = new()
		{
			ItemId = 0x12345678u,
			ItemFlags = 0x500u,
			WordE8 = 0x2345,
			BonusNibble = 7,
			Category = 3,
			SubType = 0,
			SubArg = 1,
		};
		Assert.True(InventoryLookup.BuildItemDescriptor(builtItem, actualDesc));
		Assert.Equal(Convert.FromHexString(root.GetProperty("builtDescHex").GetString()!), actualDesc);

		byte[] filterOk = new byte[20];
		filterOk[0] = 3;
		filterOk[1] = 0;
		filterOk[2] = 1;
		byte[] filterMiss = [3, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
		Assert.Equal(root.GetProperty("descMatchOk").GetBoolean(), InventoryLookup.MatchItemDescriptor(actualDesc, filterOk));
		Assert.Equal(root.GetProperty("descMatchMiss").GetBoolean(), InventoryLookup.MatchItemDescriptor(actualDesc, filterMiss));

		foreach (JsonElement hc in root.GetProperty("hotbarCases").EnumerateArray())
		{
			InventoryLookup.ResetGlobals();
			PlayerItemHotbar.ResetGlobals();
			TechniqueStatCalculator.ResetGlobals();

			int lastSfx = -1;
			SoundSelection.OperationMode = hc.GetProperty("opMode").GetInt32();
			PlayerItemHotbar.SoundPlayHandler = (id, _) =>
			{
				lastSfx = id;
				return 0;
			};

			List<byte[]> sentPackets = [];
			PlayerItemHotbar.BroadcastSink = pkt => sentPackets.Add(pkt);

			PlayerCharacter player = PlayerCharacter.Create(1, default, 0, PlayerAnimationSet.Empty);
			player.CurrentHp = (short)hc.GetProperty("hp").GetInt32();
			player.MaxHp = (short)hc.GetProperty("maxHp").GetInt32();
			player.SectionId = 0x10;
			player.EquipmentSlots = new EquipmentSlotTable();
			player.ShortcutBar.HeaderWord = 99;
			player.ShortcutBar.Pairs[0] = (77, 0);
			byte trapCnt = (byte)hc.GetProperty("trapCnt").GetInt32();
			Array.Fill(player.TrapCounts, trapCnt);

			InventoryContainer inv = new();
			InventoryItemNode n0 = new() { Payload = new InventoryItemData { ItemId = 0x11001100u, Category = 3, SubType = 0, SubArg = 0 } };
			InventoryItemNode n1 = new() { Payload = new InventoryItemData { ItemId = 0x22002200u, Category = 3, SubType = 0, SubArg = 1 } };
			InventoryItemNode n2 = new() { Payload = new InventoryItemData { ItemId = 0x33003300u, Category = 3, SubType = 5, SubArg = 0 } };
			inv.TaskRoot.Add(n0);
			inv.TaskRoot.Add(n1);
			inv.TaskRoot.Add(n2);
			player.Inventory = inv;

			MapTrapRegistry reg = new();
			reg.Players[1] = new MapTrapSlotState { ActiveTrapCount = (short)hc.GetProperty("trapSlotVal").GetInt32() };
			InventoryLookup.ActiveMapTrapRegistry = reg;

			bool ok = PlayerItemHotbar.UseHotbarItem(player, hc.GetProperty("action").GetInt32());
			Assert.Equal(hc.GetProperty("ok").GetBoolean(), ok);
			Assert.Equal(hc.GetProperty("sentCount").GetInt32(), sentPackets.Count);
			if (sentPackets.Count > 0)
				Assert.Equal(Convert.FromHexString(hc.GetProperty("sentPktHex").GetString()!), sentPackets[0]);
			Assert.Equal(hc.GetProperty("lastSfx").GetInt32(), lastSfx);
			Assert.Equal((short)hc.GetProperty("clearedPair0").GetInt32(), player.ShortcutBar.Pairs[0].Primary);
		}
	}
}
