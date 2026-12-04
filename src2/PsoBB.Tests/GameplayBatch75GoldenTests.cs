using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using PsoBB.Quests;
using PsoBB.Save;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for the slot-request builders
/// (<see cref="SlotRequests"/>, Batch 75).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch75GoldenTests
{
	[Fact]
	public void SubmitSlotRequest_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007B3714.json");
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			ushort param = (ushort)vector.GetProperty("param").GetUInt16();
			int busy = vector.GetProperty("busy").GetInt32();
			int freeMask = vector.GetProperty("freeMask").GetInt32();
			int expectedEax = vector.GetProperty("eax").GetInt32();
			byte[]? submitted = null;
			int result = SlotRequests.SubmitSlotRequest(
				id,
				param,
				busy,
				slot => ((freeMask >> slot) & 1) != 0 ? 0 : 1,
				record => { submitted = record; return expectedEax; });

			Assert.Equal(expectedEax, result);
			Assert.NotNull(submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
		}
	}

	[Fact]
	public void SubmitSlotUseRequest_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007B37F0.json");
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			ushort param = (ushort)vector.GetProperty("param").GetUInt16();
			int arg = vector.GetProperty("arg").GetInt32();
			int busy = vector.GetProperty("busy").GetInt32();
			int freeMask = vector.GetProperty("freeMask").GetInt32();
			int expectedEax = vector.GetProperty("eax").GetInt32();
			byte[] freeSlotState = new byte[0];
			byte[]? submitted = null;
			(int slot, int argSeen, int[] blockSeen)? prepared = null;
			(int slot, int[] blockSeen, int argSeen)? notified = null;
			int[] extra = [0x111, 0x222, 0x333];
			int result = SlotRequests.SubmitSlotUseRequest(
				id,
				param,
				extra,
				arg,
				busy,
				slot => ((freeMask >> slot) & 1) != 0 ? null : freeSlotState,
				(slot, argSeen, blockSeen) => prepared = (slot, argSeen, blockSeen),
				record => { submitted = record; return 0; },
				(slot, blockSeen, argSeen) => { notified = (slot, blockSeen, argSeen); return expectedEax; });

			Assert.Equal(expectedEax, result);
			Assert.NotNull(submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
			Assert.NotNull(prepared);
			Assert.NotNull(notified);
			byte[] prep = Convert.FromHexString(vector.GetProperty("prepHex").GetString()!);
			Assert.Equal(prepared.Value.slot, BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(0)));
			Assert.Equal(prepared.Value.argSeen, BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(4)));
			Assert.Equal(0x111, BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(8)));
			Assert.Equal(0x222, BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(12)));
			Assert.Equal(0x333, BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(16)));
			byte[] notify = Convert.FromHexString(vector.GetProperty("notifyHex").GetString()!);
			Assert.Equal(notified.Value.slot, BinaryPrimitives.ReadInt32LittleEndian(notify.AsSpan(0)));
			Assert.Equal(notified.Value.argSeen, BinaryPrimitives.ReadInt32LittleEndian(notify.AsSpan(8)));
		}
	}

	[Fact]
	public void SubmitPreparedSlotRequest_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007B38FC.json");
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			ushort param = (ushort)vector.GetProperty("param").GetUInt16();
			ushort arg = (ushort)vector.GetProperty("arg").GetUInt16();
			int busyMask = vector.GetProperty("busyMask").GetInt32();
			int expectedEax = vector.GetProperty("eax").GetInt32();
			int[] extra = [0x111, 0x222, 0x333];
			byte[] slotState = new byte[0x800];
			byte[]? released = null;
			byte[]? submitted = null;
			(int paramSeen, int notifyArgSeen, int[] blockSeen)? prepared = null;
			int result = SlotRequests.SubmitPreparedSlotRequest(
				id,
				param,
				arg,
				extra,
				0x0F99,
				slot => ((busyMask >> slot) & 1) != 0 ? slotState : null,
				state => released = state,
				(paramSeen, notifyArgSeen, blockSeen) => prepared = (paramSeen, notifyArgSeen, blockSeen),
				record => { submitted = record; return expectedEax; });

			Assert.Equal(expectedEax, result);
			Assert.NotNull(submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
			Assert.NotNull(prepared);
			Assert.Equal(param, prepared.Value.paramSeen);
			Assert.Equal(0x0F99, prepared.Value.notifyArgSeen);
			Assert.Same(extra, prepared.Value.blockSeen);
			byte[] expectedRelease = Convert.FromHexString(vector.GetProperty("releaseHex").GetString()!);
			if (expectedRelease.Any(b => b != 0))
			{
				Assert.Same(slotState, released);
			}
			else
			{
				Assert.Null(released);
			}
		}
	}

	[Fact]
	public void SubmitSlotReleaseFromGlobals_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2768.json");
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			ushort arg = (ushort)vector.GetProperty("arg").GetUInt16();
			bool ctxPresent = vector.GetProperty("ctxPresent").GetBoolean();
			ushort initWord = (ushort)vector.GetProperty("initWord").GetUInt16();
			int expectedEax = vector.GetProperty("eax").GetInt32();
			byte[] context = new byte[0x100];
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), initWord);
			byte[]? submitted = null;
			SlotRequests.SubmitSlotReleaseFromGlobals(
				id,
				arg,
				ctxPresent ? context : null,
				findSlot => null,
				state => { },
				record => { submitted = record; return expectedEax; });

			Assert.Equal(expectedEax, vector.GetProperty("eax").GetInt32());
			Assert.NotNull(submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("finalWordHex").GetString()!), context.AsSpan(8, 2).ToArray());
		}
	}

	[Fact]
	public void CloseSlotSelection_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007B3984.json");
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			bool slotAbsent = vector.GetProperty("slotAbsent").GetBoolean();
			byte[] slotState = new byte[0x800];
			byte[] window = new byte[8];
			byte[] flag = new byte[2];
			byte[]? resetSeen = null;
			byte[]? closedSeen = null;
			SlotRequests.CloseSlotSelection(
				id,
				window,
				flag,
				findSlot => slotAbsent ? null : slotState,
				state => resetSeen = state,
				state => closedSeen = state);

			Assert.Equal(Convert.FromHexString(vector.GetProperty("windowHex").GetString()!), window);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("flagHex").GetString()!), flag);
			byte[] expectedReset = Convert.FromHexString(vector.GetProperty("resetHex").GetString()!);
			if (expectedReset.Any(b => b != 0))
			{
				Assert.Same(slotState, resetSeen);
				Assert.Same(slotState, closedSeen);
			}
			else
			{
				Assert.Null(resetSeen);
				Assert.Null(closedSeen);
			}
		}
	}

	[Fact]
	public void CloseModeSlots_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007B39C8.json");
		foreach (JsonElement vector in vectors)
		{
			int freeMask = vector.GetProperty("freeMask").GetInt32();
			byte[] window = new byte[8];
			byte[] flag = new byte[2];
			byte[] modeSlot = new byte[0x800];
			BinaryPrimitives.WriteInt16LittleEndian(modeSlot.AsSpan(0x32C), 3);
			byte[] idleSlot = new byte[0x800];
			List<byte[]> closed = [];
			SlotRequests.CloseModeSlots(
				window,
				flag,
				findSlot => ((freeMask >> findSlot) & 1) != 0 ? null : findSlot == 1 ? idleSlot : modeSlot,
				state => closed.Add(state));

			Assert.Equal(Convert.FromHexString(vector.GetProperty("windowHex").GetString()!), window);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("flagHex").GetString()!), flag);
			byte[] expectedClose = Convert.FromHexString(vector.GetProperty("closeSlotHex").GetString()!);
			if (expectedClose.Any(b => b != 0))
			{
				Assert.Single(closed);
				Assert.Same(modeSlot, closed[0]);
			}
			else
			{
				Assert.Empty(closed);
			}
		}
	}

	[Fact]
	public void SubmitSlotUseFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2B90.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 40, 50, 60, 45];
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			int busy = vector.GetProperty("busy").GetInt32();
			bool ctxPresent = vector.GetProperty("ctxPresent").GetBoolean();
			ushort initWord = (ushort)vector.GetProperty("initWord").GetUInt16();
			int expectedEax = vector.GetProperty("eax").GetInt32();
			byte[] context = new byte[0x100];
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), initWord);
			byte[]? submitted = null;
			(int slot, int argSeen, int[] blockSeen)? prepared = null;
			(int slot, int[] blockSeen, int argSeen)? notified = null;
			int result = SlotRequests.SubmitSlotUseFromTable(
				index,
				table,
				ctxPresent ? context : null,
				busy,
				findSlot => null,
				(slot, argSeen, blockSeen) => prepared = (slot, argSeen, blockSeen),
				record => { submitted = record; return expectedEax; },
				(slot, blockSeen, argSeen) => { notified = (slot, blockSeen, argSeen); return expectedEax; });

			int expectedResult = ctxPresent
				? BinaryPrimitives.ReadUInt16LittleEndian(Convert.FromHexString(vector.GetProperty("finalWordHex").GetString()!).AsSpan(0))
				: expectedEax;
			Assert.Equal(expectedResult, result);
			Assert.NotNull(prepared);
			Assert.NotNull(notified);
			byte[] prep = Convert.FromHexString(vector.GetProperty("prepHex").GetString()!);
			Assert.Equal(prepared.Value.slot, BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(0)));
			Assert.Equal(prepared.Value.argSeen, BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(4)));
			Assert.Collection(
				prepared.Value.blockSeen,
				b => Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(8)), b),
				b => Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(12)), b),
				b => Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(16)), b));
			byte[] notify = Convert.FromHexString(vector.GetProperty("notifyHex").GetString()!);
			Assert.Equal(notified.Value.slot, BinaryPrimitives.ReadInt32LittleEndian(notify.AsSpan(0)));
			Assert.Equal(notified.Value.argSeen, BinaryPrimitives.ReadInt32LittleEndian(notify.AsSpan(8)));
			Assert.Equal(Convert.FromHexString(vector.GetProperty("finalWordHex").GetString()!), context.AsSpan(8, 2).ToArray());
			byte[] expectedRecord = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			ushort expectedId = BinaryPrimitives.ReadUInt16LittleEndian(expectedRecord.AsSpan(4));
			ushort expectedSlot = BinaryPrimitives.ReadUInt16LittleEndian(expectedRecord.AsSpan(6));
			ushort expectedParam = BinaryPrimitives.ReadUInt16LittleEndian(expectedRecord.AsSpan(10));
			Assert.Equal(expectedId, (ushort)(table[index + 4] & 0xFFFF));
			Assert.Equal(expectedSlot, (ushort)prepared.Value.slot);
			Assert.Equal(expectedParam, (ushort)(table[index + 5] & 0xFFFF));
			Assert.Equal(prepared.Value.argSeen, notified.Value.argSeen);
			int[] expectedBlock =
			[
				BitConverter.SingleToInt32Bits((float)table[index]),
				BitConverter.SingleToInt32Bits((float)table[index + 1]),
				BitConverter.SingleToInt32Bits((float)table[index + 2]),
			];
			Assert.Equal(expectedBlock, prepared.Value.blockSeen);
			Assert.Equal(expectedBlock, notified.Value.blockSeen);
		}
	}

	[Fact]
	public void SubmitPreparedSlotRequestFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B27B4_006B2C38.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B27B4)
				continue;
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			bool ctxPresent = vector.GetProperty("ctxPresent").GetBoolean();
			int expectedEax = vector.GetProperty("eaxCell").GetInt32();
			byte[] context = new byte[0x100];
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)vector.GetProperty("initWord").GetUInt16());
			byte[]? released = null;
			byte[]? submitted = null;
			(int paramSeen, int notifyArgSeen, int[] blockSeen)? prepared = null;
			int result = SlotRequests.SubmitPreparedSlotRequestFromTable(
				index,
				table,
				ctxPresent ? context : null,
				findSlot => null,
				state => released = state,
				(paramSeen, notifyArgSeen, blockSeen) => prepared = (paramSeen, notifyArgSeen, blockSeen),
				record => { submitted = record; return 90; });

			Assert.Equal(expectedEax, vector.GetProperty("eaxCell").GetInt32());
			Assert.NotNull(prepared);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prepBytes(vector).AsSpan(0)), prepared.Value.paramSeen);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prepBytes(vector).AsSpan(4)), prepared.Value.notifyArgSeen);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prepBytes(vector).AsSpan(8)), prepared.Value.blockSeen[0]);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prepBytes(vector).AsSpan(12)), prepared.Value.blockSeen[1]);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prepBytes(vector).AsSpan(16)), prepared.Value.blockSeen[2]);
			Assert.Equal(expectedBlock(table, index), prepared.Value.blockSeen);
			int expectedResult = ctxPresent
				? BinaryPrimitives.ReadUInt16LittleEndian(Convert.FromHexString(vector.GetProperty("finalWordHex").GetString()!).AsSpan(0))
				: 90;
			Assert.Equal(expectedResult, result);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("finalWordHex").GetString()!), context.AsSpan(8, 2).ToArray());
		}
	}

	[Fact]
	public void SubmitDirectSlotRequestFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B27B4_006B2C38.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B2C38)
				continue;
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			bool ctxPresent = vector.GetProperty("ctxPresent").GetBoolean();
			int expectedEax = vector.GetProperty("eaxCell").GetInt32();
			byte[] context = new byte[0x100];
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)vector.GetProperty("initWord").GetUInt16());
			(int paramSeen, int argSeen, int[] blockSeen)? prepared = null;
			(int paramSeen, int[] blockSeen, int argSeen)? notified = null;
			byte[]? submitted = null;
			int result = SlotRequests.SubmitDirectSlotRequestFromTable(
				index,
				table,
				ctxPresent ? context : null,
				findSlot => null,
				(paramSeen, argSeen, blockSeen) => prepared = (paramSeen, argSeen, blockSeen),
				record => { submitted = record; return 90; },
				(paramSeen, blockSeen, argSeen) => { notified = (paramSeen, blockSeen, argSeen); return expectedEax; });

			Assert.Equal(expectedEax, vector.GetProperty("eaxCell").GetInt32());
			Assert.NotNull(submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
			Assert.NotNull(prepared);
			Assert.NotNull(notified);
			byte[] prep = prepBytes(vector);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(0)), prepared.Value.paramSeen);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(prep.AsSpan(4)), prepared.Value.argSeen);
			Assert.Equal(expectedBlock(table, index), prepared.Value.blockSeen);
			Assert.Equal(prepared.Value.paramSeen, notified.Value.paramSeen);
			Assert.Equal(prepared.Value.argSeen, notified.Value.argSeen);
			Assert.Equal(expectedBlock(table, index), notified.Value.blockSeen);
			int expectedResult = ctxPresent
				? BinaryPrimitives.ReadUInt16LittleEndian(Convert.FromHexString(vector.GetProperty("finalWordHex").GetString()!).AsSpan(0))
				: expectedEax;
			Assert.Equal(expectedResult, result);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("finalWordHex").GetString()!), context.AsSpan(8, 2).ToArray());
		}
	}

	private static byte[] prepBytes(JsonElement vector)
	{
		return Convert.FromHexString(vector.GetProperty("prepHex").GetString()!);
	}

	private static int[] expectedBlock(int[] table, int index)
	{
		return
		[
			BitConverter.SingleToInt32Bits((float)table[index]),
			BitConverter.SingleToInt32Bits((float)table[index + 1]),
			BitConverter.SingleToInt32Bits((float)table[index + 2]),
		];
	}

	[Fact]
	public void CreateSlotObjectFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2EA8_006B2EE8.json");
		int[] table = [7, 8, 9, 0x8000, 0x1234, 5, 0x8001, 0x4321];
		int[] expectedBlock =
		[
			BitConverter.SingleToInt32Bits((float)table[3]),
			BitConverter.SingleToInt32Bits((float)table[4]),
			BitConverter.SingleToInt32Bits((float)table[5]),
		];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B2EA8)
				continue;
			bool created = vector.GetProperty("created").GetBoolean();
			int[]? blockSeen = null;
			int movsxSeen = 0;
			int zeroSeen = 0;
			int arg4Seen = 0;
			SlotRequests.CreateSlotObjectFromTable(
				3,
				table,
				(blockSeenSeen, movsxSeenSeen, zeroSeenSeen, arg4SeenSeen) => { blockSeen = blockSeenSeen; movsxSeen = movsxSeenSeen; zeroSeen = zeroSeenSeen; arg4Seen = arg4SeenSeen; return table; });

			Assert.Equal(expectedBlock, blockSeen);
			Assert.Equal((short)table[6], (short)movsxSeen);
			Assert.Equal(0, zeroSeen);
			Assert.Equal(table[7], arg4Seen);
			Assert.Equal(created, vector.GetProperty("created").GetBoolean());
		}
	}

	[Fact]
	public void CreateAndDestroySlotObjectFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2EA8_006B2EE8.json");
		int[] table = [7, 8, 9, 0x8000, 0x1234, 5, 0x8001, 0x4321];
		int[] expectedBlock =
		[
			BitConverter.SingleToInt32Bits((float)table[3]),
			BitConverter.SingleToInt32Bits((float)table[4]),
			BitConverter.SingleToInt32Bits((float)table[5]),
		];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B2EE8)
				continue;
			bool created = vector.GetProperty("created").GetBoolean();
			byte[] context = new byte[4];
			object? destroyedObject = null;
			int destroyedSize = 0;
			SlotRequests.CreateAndDestroySlotObjectFromTable(
				3,
				table,
				(blockSeen, movsxSeen, zeroSeen, arg4Seen) =>
				{
					Assert.Equal(expectedBlock, blockSeen);
					Assert.Equal((short)table[6], (short)movsxSeen);
					Assert.Equal(0, zeroSeen);
					Assert.Equal(table[7], arg4Seen);
					return created ? context : null;
				},
				(destroyedObjectSeen, destroyedSizeSeen) => { destroyedObject = destroyedObjectSeen; destroyedSize = destroyedSizeSeen; });

			byte[] expectedDestroy = Convert.FromHexString(vector.GetProperty("destroyHex").GetString()!);
			if (expectedDestroy.Any(b => b != 0))
			{
				Assert.Same(context, destroyedObject);
				Assert.Equal(0x40, destroyedSize);
			}
			else
			{
				Assert.Null(destroyedObject);
				Assert.Equal(0, destroyedSize);
			}
		}
	}

	[Fact]
	public void CreateSlotObjectFromEntityTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2F38.json");
		int[] table = [0x0005, 0x1234, 0x0007, 100];
		byte[] entity = new byte[0x800];
		BinaryPrimitives.WriteInt32LittleEndian(entity.AsSpan(0x38), 1000);
		BinaryPrimitives.WriteInt32LittleEndian(entity.AsSpan(0x3C), 2000);
		BinaryPrimitives.WriteInt32LittleEndian(entity.AsSpan(0x40), 3000);
		foreach (JsonElement vector in vectors)
		{
			bool entityFound = vector.GetProperty("entityFound").GetBoolean();
			int[]? created = null;
			short movsxSeen = 0;
			int arg4Seen = 0;
			SlotRequests.CreateSlotObjectFromEntityTable(
				0,
				table,
				findEntity => entityFound ? entity : null,
				(blockSeen, movsxSeenSeen, zeroSeenSeen, arg4SeenSeen) =>
				{
					created = blockSeen;
					movsxSeen = (short)movsxSeenSeen;
					arg4Seen = arg4SeenSeen;
					Assert.Equal(0, zeroSeenSeen);
					return entityFound ? entity : null;
				});

			byte[] create = Convert.FromHexString(vector.GetProperty("createHex").GetString()!);
			if (entityFound)
			{
				Assert.NotEqual(0, BinaryPrimitives.ReadInt32LittleEndian(create.AsSpan(0)));
				Assert.Equal((short)table[0], movsxSeen);
				Assert.Equal(table[1], arg4Seen);
				Assert.NotNull(created);
				byte[] expectedBlock = Convert.FromHexString(vector.GetProperty("createHex").GetString()!).AsSpan(16, 12).ToArray();
				Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expectedBlock.AsSpan(0)), created[0]);
				Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expectedBlock.AsSpan(4)), created[1]);
				Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expectedBlock.AsSpan(8)), created[2]);
			}
			else
			{
				Assert.Null(created);
			}
		}
	}

	[Fact]
	public void CreateDestroySlotObjectFromEntityTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2FA0.json");
		int[] table = [0x0005, 0x1234, 0x0007, 100];
		byte[] entity = new byte[0x800];
		BinaryPrimitives.WriteInt32LittleEndian(entity.AsSpan(0x38), 1000);
		BinaryPrimitives.WriteInt32LittleEndian(entity.AsSpan(0x3C), 2000);
		BinaryPrimitives.WriteInt32LittleEndian(entity.AsSpan(0x40), 3000);
		foreach (JsonElement vector in vectors)
		{
			bool entityFound = vector.GetProperty("entityFound").GetBoolean();
			bool created = vector.GetProperty("created").GetBoolean();
			byte[] context = new byte[4];
			object? destroyedObject = null;
			int destroyedSize = 0;
			SlotRequests.CreateDestroySlotObjectFromEntityTable(
				0,
				table,
				findEntity => entityFound ? entity : null,
				(blockSeen, idSeen, zeroSeen, arg4Seen) =>
				{
					Assert.Equal((short)table[0], (short)idSeen);
					Assert.Equal(0, zeroSeen);
					Assert.Equal(table[1], arg4Seen);
					return created ? context : null;
				},
				(destroyedObjectSeen, destroyedSizeSeen) => { destroyedObject = destroyedObjectSeen; destroyedSize = destroyedSizeSeen; });

			byte[] expectedDestroy = Convert.FromHexString(vector.GetProperty("destroyHex").GetString()!);
			if (created)
			{
				Assert.True(entityFound);
				Assert.Same(context, destroyedObject);
				Assert.Equal(0x40, destroyedSize);
			}
			else
			{
				Assert.Null(destroyedObject);
				Assert.Equal(0, destroyedSize);
			}
			Assert.Equal(expectedDestroy.Any(b => b != 0), created);
		}
	}

	[Fact]
	public void ComputeSlotRatioFlag_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B309C.json");
		foreach (JsonElement vector in vectors)
		{
			int initValue = vector.GetProperty("initValue").GetInt32();
			ushort arg = (ushort)vector.GetProperty("arg").GetUInt16();
			bool slotFound = vector.GetProperty("slotFound").GetBoolean();
			ushort word334 = (ushort)vector.GetProperty("word334").GetUInt16();
			ushort word2bc = (ushort)vector.GetProperty("word2bc").GetUInt16();
			int expectedResult = vector.GetProperty("result").GetInt32();
			byte[] slot = new byte[0x800];
			BinaryPrimitives.WriteInt16LittleEndian(slot.AsSpan(0x334), (short)word334);
			BinaryPrimitives.WriteInt16LittleEndian(slot.AsSpan(0x2BC), (short)word2bc);
			int[] table = [initValue, 0, 0, 0];
			SlotRequests.ComputeSlotRatioFlag(0, table, arg, findSlot => slotFound ? slot : null);
			Assert.Equal(expectedResult, table[0]);
		}
	}

	[Fact]
	public void NotifyAndMaybeCloseSlot_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B31BC.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			ushort globalId = (ushort)vector.GetProperty("globalId").GetUInt16();
			bool slotFound = vector.GetProperty("slotFound").GetBoolean();
			byte[] slot = new byte[0x800];
			int[]? blockSeen = null;
			int idSeen = 0;
			int angleSeen = 0;
			byte[]? closedSlot = null;
			int closedArg = 0;
			SlotRequests.NotifyAndMaybeCloseSlot(
				(byte)id,
				(byte)vector.GetProperty("index").GetUInt32(),
				table,
				globalId,
				findSlot => slotFound ? slot : null,
				(idSeenSeen, blockSeenSeen, angleSeenSeen) => { idSeen = idSeenSeen; blockSeen = blockSeenSeen; angleSeen = angleSeenSeen; },
				(closedSlotSeen, closedArgSeen) => { closedSlot = closedSlotSeen; closedArg = closedArgSeen; });

			byte[] create = Convert.FromHexString(vector.GetProperty("createHex").GetString()!);
			Assert.Equal(id, BinaryPrimitives.ReadInt32LittleEndian(create.AsSpan(16)));
			Assert.Equal(id, idSeen);
			Assert.Equal(16384, angleSeen);
			if (slotFound && id == globalId)
			{
				Assert.Same(slot, closedSlot);
				Assert.Equal(0, closedArg);
			}
			else
			{
				Assert.Null(closedSlot);
				Assert.Equal(0, closedArg);
			}
			_ = blockSeen;
		}
	}

	[Fact]
	public void DispatchSlotBlockFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B326C.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			ushort wordSeen = 0;
			int[]? blockSeen = null;
			SlotRequests.DispatchSlotBlockFromTable(index, table, (wordSeenSeen, blockSeenSeen) => { wordSeen = wordSeenSeen; blockSeen = blockSeenSeen; });

			byte[] word = Convert.FromHexString(vector.GetProperty("wordHex").GetString()!);
			Assert.Equal((ushort)table[index + 3], (ushort)BinaryPrimitives.ReadUInt16LittleEndian(word.AsSpan(0)));
			Assert.Equal((ushort)BinaryPrimitives.ReadUInt16LittleEndian(word.AsSpan(0)), wordSeen);
			Assert.NotNull(blockSeen);
			Assert.Equal(table[index], blockSeen[0]);
			Assert.Equal(table[index + 1], blockSeen[1]);
			Assert.Equal(table[index + 2], blockSeen[2]);
		}
	}

	[Fact]
	public void ResetGlobalSlotState_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B32A4.json");
		foreach (JsonElement vector in vectors)
		{
			bool globalPresent = vector.GetProperty("globalPresent").GetBoolean();
			int linkedPtr = vector.GetProperty("linkedPtr").GetInt32();
			byte[] slot = new byte[0x800];
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x33C), 0x400);
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x350), 0x1234);
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x45C), linkedPtr);
			byte[]? dispatchSeen = null;
			byte[]? linkedSeen = null;
			bool linkedInvoked = false;
			SlotRequests.ResetGlobalSlotState(
				globalPresent ? slot : null,
				state => dispatchSeen = state,
				state => { linkedSeen = state; linkedInvoked = true; });

			Assert.Equal(globalPresent, dispatchSeen is not null);
			Assert.Equal(globalPresent && linkedPtr != 0, linkedInvoked);
			if (globalPresent)
			{
				Assert.Same(slot, dispatchSeen);
				if (linkedPtr != 0)
				{
					Assert.Same(slot, linkedSeen);
				}
				else
				{
					Assert.Null(linkedSeen);
				}
			}
			else
			{
				Assert.Null(dispatchSeen);
				Assert.Null(linkedSeen);
			}
		}
	}

	[Fact]
	public void ClearSlotDispatchFlags_ClearsBits()
	{
		byte[] slot = new byte[0x800];
		BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x33C), 0x12300400);
		BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x350), 0x1234);
		SlotRequests.ClearSlotDispatchFlags(slot);
		Assert.Equal(0x12300000, BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x33C)));
		Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x350)));
	}

	[Fact]
	public void ClearLinkedFlag_ClearsBit()
	{
		byte[] linked = new byte[0x800];
		BinaryPrimitives.WriteInt32LittleEndian(linked.AsSpan(0x1C), 0x1234);
		SlotRequests.ClearLinkedFlag(linked);
		Assert.Equal(0x1234 & ~1, BinaryPrimitives.ReadInt32LittleEndian(linked.AsSpan(0x1C)));
	}

	[Fact]
	public void SubmitSlotFloatTripleFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2D18.json");
		int[] table = [100, 200, 300, 5, 0x1234, 42, 43, 44];
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			int[]? floatsSeen = null;
			int argSeen = 0;
			int arg2Seen = 0;
			SlotRequests.SubmitSlotFloatTripleFromTable(
				index,
				table,
				(floatsSeenSeen, argSeenSeen, arg2SeenSeen) =>
				{
					floatsSeen = floatsSeenSeen;
					argSeen = argSeenSeen;
					arg2Seen = arg2SeenSeen;
					return new byte[4];
				});

			Assert.NotNull(floatsSeen);
			Assert.Equal(BitConverter.SingleToInt32Bits((float)table[index]), floatsSeen[0]);
			Assert.Equal(BitConverter.SingleToInt32Bits((float)table[index + 1]), floatsSeen[1]);
			Assert.Equal(BitConverter.SingleToInt32Bits((float)table[index + 2]), floatsSeen[2]);
			Assert.Equal(table[index + 3], argSeen);
			Assert.Equal(table[index + 4], arg2Seen);
		}
	}

	[Fact]
	public void SubmitTableRecordA_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3450_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B3450)
				continue;
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[]? tailSeen = null;
			byte[]? blockSeen = null;
			SlotRequests.SubmitTableRecordA(index, table, initRecord => { }, (tailSeenSeen, blockSeenSeen) => { tailSeen = tailSeenSeen; blockSeen = blockSeenSeen; });

			Assert.NotNull(tailSeen);
			Assert.NotNull(blockSeen);
			byte[] expectedRecord = new byte[0x38];
			Convert.FromHexString(vector.GetProperty("tailHex").GetString()!).CopyTo(expectedRecord.AsSpan(0));
			Convert.FromHexString(vector.GetProperty("floatHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x0C));
			Convert.FromHexString(vector.GetProperty("float4Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x24));
			Convert.FromHexString(vector.GetProperty("float5Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x28));
			Convert.FromHexString(vector.GetProperty("dwordHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x30));
			Assert.Equal(expectedRecord, tailSeen);
			byte[] derefBytes = Convert.FromHexString(vector.GetProperty("innerDerefHex").GetString()!);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(0)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(4)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(4)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(8)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(8)));
		}
	}

	[Fact]
	public void SubmitTableRecordB_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3450_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B34BC)
				continue;
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[]? tailSeen = null;
			byte[]? blockSeen = null;
			SlotRequests.SubmitTableRecordB(index, table, initRecord => { }, (tailSeenSeen, blockSeenSeen) => { tailSeen = tailSeenSeen; blockSeen = blockSeenSeen; });

			Assert.NotNull(tailSeen);
			Assert.NotNull(blockSeen);
			byte[] expectedRecord = new byte[0x38];
			Convert.FromHexString(vector.GetProperty("tailHex").GetString()!).CopyTo(expectedRecord.AsSpan(0));
			Convert.FromHexString(vector.GetProperty("floatHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x0C));
			Convert.FromHexString(vector.GetProperty("float4Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x24));
			Convert.FromHexString(vector.GetProperty("float5Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x28));
			Convert.FromHexString(vector.GetProperty("dwordHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x30));
			Assert.Equal(expectedRecord, tailSeen);
			byte[] derefBytes = Convert.FromHexString(vector.GetProperty("innerDerefHex").GetString()!);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(0)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(4)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(4)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(8)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(8)));
		}
	}

	[Fact]
	public void SubmitTableRecordC_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3450_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B3528)
				continue;
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[]? tailSeen = null;
			byte[]? blockSeen = null;
			SlotRequests.SubmitTableRecordC(index, table, initRecord => { }, (tailSeenSeen, blockSeenSeen) => { tailSeen = tailSeenSeen; blockSeen = blockSeenSeen; });

			Assert.NotNull(tailSeen);
			Assert.NotNull(blockSeen);
			byte[] expectedRecord = new byte[0x38];
			Convert.FromHexString(vector.GetProperty("tailHex").GetString()!).CopyTo(expectedRecord.AsSpan(0));
			Convert.FromHexString(vector.GetProperty("floatHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x0C));
			Convert.FromHexString(vector.GetProperty("float4Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x24));
			Convert.FromHexString(vector.GetProperty("float5Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x28));
			Convert.FromHexString(vector.GetProperty("dwordHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x30));
			Assert.Equal(expectedRecord, tailSeen);
			byte[] derefBytes = Convert.FromHexString(vector.GetProperty("innerDerefHex").GetString()!);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(0)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(4)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(4)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(8)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(8)));
		}
	}

	[Fact]
	public void SubmitTableRecordD_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3450_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B3594)
				continue;
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[]? tailSeen = null;
			byte[]? blockSeen = null;
			SlotRequests.SubmitTableRecordD(index, table, initRecord => { }, (tailSeenSeen, blockSeenSeen) => { tailSeen = tailSeenSeen; blockSeen = blockSeenSeen; });

			Assert.NotNull(tailSeen);
			Assert.NotNull(blockSeen);
			byte[] expectedRecord = new byte[0x38];
			Convert.FromHexString(vector.GetProperty("tailHex").GetString()!).CopyTo(expectedRecord.AsSpan(0));
			Convert.FromHexString(vector.GetProperty("floatHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x0C));
			Convert.FromHexString(vector.GetProperty("float4Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x24));
			Convert.FromHexString(vector.GetProperty("float5Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x28));
			Convert.FromHexString(vector.GetProperty("dwordHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x30));
			Assert.Equal(expectedRecord, tailSeen);
			byte[] derefBytes = Convert.FromHexString(vector.GetProperty("innerDerefHex").GetString()!);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(0)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(4)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(4)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(8)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(8)));
		}
	}

	[Fact]
	public void SubmitTableRecordE_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B360C.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte blockIndex = (byte)vector.GetProperty("blockIndex").GetUInt32();
			byte[]? recordSeen = null;
			byte[]? blockSeen = null;
			SlotRequests.SubmitTableRecordE(index, blockIndex, table, initRecord => { }, (recordSeenSeen, blockSeenSeen) => { recordSeen = recordSeenSeen; blockSeen = blockSeenSeen; });

			Assert.NotNull(recordSeen);
			Assert.NotNull(blockSeen);
			byte[] expectedRecord = new byte[0x38];
			Convert.FromHexString(vector.GetProperty("tailHex").GetString()!).CopyTo(expectedRecord.AsSpan(0));
			Convert.FromHexString(vector.GetProperty("floatHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x0C));
			Convert.FromHexString(vector.GetProperty("float4Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x24));
			Convert.FromHexString(vector.GetProperty("float5Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x28));
			Convert.FromHexString(vector.GetProperty("dwordHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x30));
			Assert.Equal(expectedRecord, recordSeen);
			byte[] derefBytes = Convert.FromHexString(vector.GetProperty("innerDerefHex").GetString()!);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(0)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(4)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(4)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(8)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(8)));
		}
	}

	[Fact]
	public void SubmitTableRecordF_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B368C.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			bool returnsNull = vector.GetProperty("returnsNull").GetBoolean();
			byte[]? recordSeen = null;
			byte[]? blockSeen = null;
			byte[] target = new byte[0xCC];
			SlotRequests.SubmitTableRecordF(index, table, (recordSeenSeen, blockSeenSeen) => { recordSeen = recordSeenSeen; blockSeen = blockSeenSeen; return returnsNull ? (byte[])null! : target; }, initRecord => { });

			Assert.NotNull(recordSeen);
			Assert.NotNull(blockSeen);
			byte[] expectedRecord = new byte[0x38];
			Convert.FromHexString(vector.GetProperty("tailHex").GetString()!).CopyTo(expectedRecord.AsSpan(0));
			Convert.FromHexString(vector.GetProperty("floatHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x0C));
			Convert.FromHexString(vector.GetProperty("float4Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x24));
			Convert.FromHexString(vector.GetProperty("float5Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x28));
			Convert.FromHexString(vector.GetProperty("dwordHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x30));
			Assert.Equal(expectedRecord, recordSeen);
			byte[] expectedObj = Convert.FromHexString(vector.GetProperty("objFloatsHex").GetString()!);
			Assert.Equal(expectedObj, target.AsSpan(0xC0, 12).ToArray());
			byte[] derefBytes = Convert.FromHexString(vector.GetProperty("innerDerefHex").GetString()!);
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(0)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(4)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(4)));
			Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(derefBytes.AsSpan(8)), BinaryPrimitives.ReadInt32LittleEndian(blockSeen.AsSpan(8)));
		}
	}

	[Fact]
	public void SubmitTableRecordG_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3954.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[]? recordSeen = null;
			SlotRequests.SubmitTableRecordG(index, table, initRecord => { }, recordSeenSeen => recordSeen = recordSeenSeen);

			Assert.NotNull(recordSeen);
			byte[] expectedRecord = new byte[0x48];
			Convert.FromHexString(vector.GetProperty("tailHex").GetString()!).CopyTo(expectedRecord.AsSpan(0));
			Convert.FromHexString(vector.GetProperty("floatHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x0C));
			Convert.FromHexString(vector.GetProperty("fixedHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x1C));
			Convert.FromHexString(vector.GetProperty("float4Hex").GetString()!).CopyTo(expectedRecord.AsSpan(0x24));
			Convert.FromHexString(vector.GetProperty("dwordHex").GetString()!).CopyTo(expectedRecord.AsSpan(0x30));
			Assert.Equal(expectedRecord, recordSeen);
		}
	}

	[Fact]
	public void SubmitViewFloatsFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3A60.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			System.Numerics.Vector3? eyeSeen = null;
			System.Numerics.Vector3? targetSeen = null;
			SlotRequests.SubmitViewFloatsFromTable(index, table, (eyeSeenSeen, targetSeenSeen) => { eyeSeen = eyeSeenSeen; targetSeen = targetSeenSeen; });

			Assert.NotNull(eyeSeen);
			Assert.NotNull(targetSeen);
			byte[] expected = Convert.FromHexString(vector.GetProperty("eyeTargetHex").GetString()!);
			byte[] seen = new byte[24];
			BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(0), eyeSeen.Value.X);
			BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(4), eyeSeen.Value.Y);
			BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(8), eyeSeen.Value.Z);
			BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(12), targetSeen.Value.X);
			BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(16), targetSeen.Value.Y);
			BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(20), targetSeen.Value.Z);
			Assert.Equal(expected, seen);
		}
	}

	[Fact]
	public void ResetSelection_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3AF4_family.json");
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] cell = [0x34, 0x12, 0x00, 0x00];
			if (entry == 0x006B3AF4)
			{
				SlotRequests.ResetSelectionId(cell);
			}
			else
			{
				SlotRequests.ResetSelectionAuxId(cell);
			}
			Assert.Equal([0xFF, 0xFF, 0xFF, 0xFF], cell);
		}
	}

	[Fact]
	public void SubmitSlotTeardown_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3B0C_family.json");
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B3B0C)
				continue;
			bool found = vector.GetProperty("found").GetBoolean();
			byte[] idCell = Convert.FromHexString(vector.GetProperty("idHex").GetString()!);
			byte[] valueCell = [0x5A, 0x5A, 0x5A, 0x5A];
			byte[] targetCell = Convert.FromHexString(vector.GetProperty("targetHex").GetString()!);
			byte[]? recordSeen = null;
			byte[]? slotSeen = null;
			int? releaseArgSeen = null;
			SlotRequests.SubmitSlotTeardown(idCell, valueCell, targetCell, _ => found ? new byte[8] : null, (slotSeenSeen, releaseArgSeenSeen) => { slotSeen = slotSeenSeen; releaseArgSeen = releaseArgSeenSeen; }, recordSeenSeen => recordSeen = recordSeenSeen);

			byte[] expectedRecord = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			int expectedReleaseArg = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("releaseArgHex").GetString()!).AsSpan(0));
			Assert.Equal(expectedRecord.Length > 0, recordSeen is not null);
			if (recordSeen is not null)
				Assert.Equal(expectedRecord, recordSeen);
			Assert.Equal(expectedReleaseArg != 0, slotSeen is not null);
			Assert.Equal(expectedReleaseArg != 0, releaseArgSeen is not null);
			if (releaseArgSeen is not null)
				Assert.Equal(expectedReleaseArg, releaseArgSeen.Value);
		}
	}

	[Fact]
	public void SubmitSlotTeardownTarget_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3B0C_family.json");
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != 0x006B3B64)
				continue;
			bool found = vector.GetProperty("found").GetBoolean();
			byte[] idCell = Convert.FromHexString(vector.GetProperty("idHex").GetString()!);
			byte[] targetCell = Convert.FromHexString(vector.GetProperty("targetHex").GetString()!);
			byte[]? recordSeen = null;
			SlotRequests.SubmitSlotTeardownTarget(idCell, targetCell, _ => found ? new byte[8] : null, recordSeenSeen => recordSeen = recordSeenSeen);

			byte[] expectedRecord = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			Assert.Equal(expectedRecord.Length > 0, recordSeen is not null);
			if (recordSeen is not null)
				Assert.Equal(expectedRecord, recordSeen);
		}
	}

	[Fact]
	public void SubmitSelectionChange_MatchesUnicornGolden()
	{
		foreach (JsonElement vector in RunSelectionChangeVectors(0x006B3BB8, SlotRequests.SubmitSelectionChange))
		{
		}
	}

	[Fact]
	public void SubmitSelectionChangeWide_MatchesUnicornGolden()
	{
		foreach (JsonElement vector in RunSelectionChangeVectors(0x006B3CB4, SlotRequests.SubmitSelectionChangeWide))
		{
		}
	}

	private static IEnumerable<JsonElement> RunSelectionChangeVectors(int entry, Action<byte, byte, int[], byte[], Func<ushort, byte[]?>, Action<byte[]>, Func<byte[], byte[], int>, Func<ushort, int>, Action<byte[]>> run)
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3BB8_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != entry)
				continue;
			byte srcIndex = (byte)vector.GetProperty("srcIndex").GetUInt32();
			byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
			bool found = vector.GetProperty("found").GetBoolean();
			int[] tableCopy = (int[])table.Clone();
			byte[] targetIdCell = [0x22, 0x22, 0x00, 0x00];
			byte[]? recordSeen = null;
			run(srcIndex, targetIndex, tableCopy, targetIdCell, _ => found ? new byte[8] : null, _ => { }, (slotSeenSeen, frameSeen) => { BinaryPrimitives.WriteUInt32LittleEndian(frameSeen.AsSpan(0x10), 0x12345678); return 3; }, _ => 0x1234, recordSeenSeen => recordSeen = recordSeenSeen);

			byte[] expectedRecord = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			Assert.Equal(expectedRecord.Length > 0, recordSeen is not null);
			if (recordSeen is not null)
				Assert.Equal(expectedRecord, recordSeen);
			int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
			Assert.Equal(expectedSlot, tableCopy[targetIndex]);
			yield return vector;
		}
	}

	[Fact]
	public void SubmitQueryBytes_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3E30.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			string mode = vector.GetProperty("mode").GetString()!;
			byte value = (byte)vector.GetProperty("value").GetUInt32();
			byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			byte[] targetIdCell = [0x22, 0x22, 0x00, 0x00];
			byte[] slot = new byte[0xDF8];
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0xDF4), 0x5A5A5A5A);
			byte[]? notifySlot = null;
			int? notifyArg2 = null;
			SlotRequests.SubmitQueryBytes(value, targetIndex, tableCopy, targetIdCell,
				_ => mode == "slotNull" ? null : slot,
				(slotSeen, arg) => { Assert.Equal(0x5A5A5A5A, BinaryPrimitives.ReadInt32LittleEndian(slotSeen.AsSpan(0xDF4))); Assert.Equal(table[value], arg); return mode == "entryNull" ? null : new byte[8]; },
				_ => mode == "resolveNull" ? null : new byte[8],
				frame =>
				{
					byte[] marker = Convert.FromHexString("7F808182838485868788898A");
					marker.CopyTo(frame.AsSpan(0));
				},
				(slotSeen, flag, arg2) => { notifySlot = slotSeen; Assert.Equal(1, flag); notifyArg2 = arg2; });

			int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
			Assert.Equal(expectedSlot, tableCopy[targetIndex]);
			string spread = vector.GetProperty("spreadHex").GetString()!;
			if (spread.Length > 0)
			{
				byte[] expectedSpread = Convert.FromHexString(spread);
				for (int i = 0; i < 12; i++)
					Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expectedSpread.AsSpan(i * 4)), tableCopy[(byte)(targetIndex + i)]);
			}
			byte[] expectedNotify = Convert.FromHexString(vector.GetProperty("notifyHex").GetString()!);
			bool notified = BinaryPrimitives.ReadUInt32LittleEndian(expectedNotify.AsSpan(0)) != 0;
			Assert.Equal(notified, notifySlot is not null);
			if (notified)
				Assert.Equal(table[value], notifyArg2);
		}
	}

	[Fact]
	public void SubmitQueryBytesFromFrame_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B3F94.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			string mode = vector.GetProperty("mode").GetString()!;
			byte value = (byte)vector.GetProperty("value").GetUInt32();
			byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			byte[] targetIdCell = [0x22, 0x22, 0x00, 0x00];
			byte[] slot = new byte[0xDF8];
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0xDF4), 0x5A5A5A5A);
			byte[]? notifySlot = null;
			int? notifyArg2 = null;
			byte[]? queryFrameSeen = null;
			SlotRequests.SubmitQueryBytesFromFrame(value, targetIndex, tableCopy, targetIdCell,
				_ => mode == "slotNull" ? null : slot,
				_ => { },
				(slotSeen, frameSeen) =>
				{
					Assert.Equal(0x5A5A5A5A, BinaryPrimitives.ReadInt32LittleEndian(slotSeen.AsSpan(0xDF4)));
					queryFrameSeen = frameSeen.AsSpan(0, 12).ToArray();
					return mode == "entryNull" ? null : new byte[8];
				},
				_ => mode == "resolveNull" ? null : new byte[8],
				frame => Convert.FromHexString("7F808182838485868788898A").CopyTo(frame.AsSpan(0)),
				(slotSeen, flag, arg2) => { notifySlot = slotSeen; Assert.Equal(1, flag); notifyArg2 = arg2; });

			byte[] expectedQueryFrame = Convert.FromHexString(vector.GetProperty("queryFrameHex").GetString()!);
			bool queryCaptured = expectedQueryFrame[0] != 0 || expectedQueryFrame[1] != 0 || expectedQueryFrame[2] != 0;
			Assert.Equal(queryCaptured, queryFrameSeen is not null);
			if (queryCaptured)
				Assert.Equal(expectedQueryFrame, queryFrameSeen);
			int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
			Assert.Equal(expectedSlot, tableCopy[targetIndex]);
			string spread = vector.GetProperty("spreadHex").GetString()!;
			if (spread.Length > 0)
			{
				byte[] expectedSpread = Convert.FromHexString(spread);
				for (int i = 0; i < 12; i++)
					Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expectedSpread.AsSpan(i * 4)), tableCopy[(byte)(targetIndex + i)]);
			}
			byte[] expectedNotify = Convert.FromHexString(vector.GetProperty("notifyHex").GetString()!);
			bool notified = BinaryPrimitives.ReadUInt32LittleEndian(expectedNotify.AsSpan(0)) != 0;
			Assert.Equal(notified, notifySlot is not null);
			if (notified)
				Assert.Equal(0, notifyArg2);
		}
	}

	[Fact]
	public void SubmitTableIdFromEntry_MatchesUnicornGolden()
	{
		foreach (JsonElement vector in RunResolveEntryVectors(0x006B4120, SlotRequests.SubmitTableIdFromEntry))
		{
		}
	}	[Fact]
	public void SubmitTableIdFromEntryWide_MatchesUnicornGolden()
	{
		foreach (JsonElement vector in RunResolveEntryVectors(0x006B41EC, SlotRequests.SubmitTableIdFromEntryWide))
		{
		}
	}

	private static IEnumerable<JsonElement> RunResolveEntryVectors(int entry, Action<byte, byte, int[], byte[], Func<ushort, byte[]?>, Action<byte[]>, Func<byte[], byte[], byte[]?>, Func<byte[], byte[]?>> run)
	{
		JsonElement[] vectors = GoldenVectors.Load("006B4120_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			if (vector.GetProperty("entry").GetInt32() != entry)
				continue;
			string mode = vector.GetProperty("mode").GetString()!;
			byte srcIndex = (byte)vector.GetProperty("srcIndex").GetUInt32();
			byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			byte[] targetIdCell = [0x22, 0x22, 0x00, 0x00];
			byte[] slot = new byte[0xDF8];
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0xDF4), 0x5A5A5A5A);
			byte[] subject = new byte[0xDC];
			BinaryPrimitives.WriteInt32LittleEndian(subject.AsSpan(0xD8), unchecked((int)0xABCD1234));
			byte[]? queryFrameSeen = null;
			run(srcIndex, targetIndex, tableCopy, targetIdCell,
				_ => mode == "slotNull" ? null : slot,
				_ => { },
				(slotSeen, frameSeen) => { Assert.Equal(0x5A5A5A5A, BinaryPrimitives.ReadInt32LittleEndian(slotSeen.AsSpan(0xDF4))); if (mode == "entryNull") { return null; } queryFrameSeen = frameSeen.AsSpan(0, 4).ToArray(); return new byte[8]; },
				_ => mode == "resolveNull" ? null : subject);
			int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
			Assert.Equal(expectedSlot, tableCopy[targetIndex]);
			byte[] expectedFrame = Convert.FromHexString(vector.GetProperty("queryFrameHex").GetString()!);
			bool captured = expectedFrame[0] != 0 || expectedFrame[1] != 0 || expectedFrame[2] != 0 || expectedFrame[3] != 0;
			Assert.Equal(captured, queryFrameSeen is not null);
			if (queryFrameSeen is not null)
				Assert.Equal(expectedFrame, queryFrameSeen);
			yield return vector;
		}
	}

	[Fact]
	public void SubmitSmallActions_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B42FC_family.json");
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			bool found = vector.GetProperty("found").GetBoolean();
			byte[] firstCell = [0x07, 0x00, 0x00, 0x00];
			byte[] secondCell = [0x07, 0x00, 0x00, 0x00];
			byte[] selectionCell = [0x33, 0x33, 0x00, 0x00];
			byte[] valueCell = [0x5A, 0x5A, 0x5A, 0x5A];
			byte[] counterCell = [0x77, 0x07, 0x00, 0x00];
			byte[]? recordSeen = null;
			bool firstFired = false;
			bool secondFired = false;
			switch (entry)
			{
				case 0x006B42FC:
					SlotRequests.SetDuplicateGuard(firstCell, secondCell);
					break;
				case 0x006B430C:
					SlotRequests.ClearDuplicateGuard(firstCell, secondCell);
					break;
				case 0x006B43E8:
					SlotRequests.SubmitInventoryCounter(selectionCell, counterCell, recordSeenSeen => recordSeen = recordSeenSeen);
					break;
				case 0x006B44E0:
					SlotRequests.SubmitSelectionValue(selectionCell, valueCell, recordSeenSeen => recordSeen = recordSeenSeen);
					break;
				case 0x006B4468:
					SlotRequests.RunSlotExitActions(targetIdCell(), _ => found ? new byte[8] : null, _ => firstFired = true, _ => secondFired = true);
					break;
				case 0x006B4490:
					SlotRequests.RunSlotEnterActions(targetIdCell(), _ => found ? new byte[8] : null, _ => firstFired = true, _ => secondFired = true);
					break;
			}

			byte[] targetIdCell() => [0x22, 0x22, 0x00, 0x00];
			Assert.Equal(vector.GetProperty("cellAHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(firstCell));
			Assert.Equal(vector.GetProperty("cellBHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(secondCell));
			byte[] expectedRecord = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			Assert.Equal(expectedRecord.Length > 0, recordSeen is not null);
			if (recordSeen is not null)
				Assert.Equal(expectedRecord, recordSeen);
			Assert.Equal(vector.GetProperty("firstFired").GetBoolean(), firstFired);
			Assert.Equal(vector.GetProperty("secondFired").GetBoolean(), secondFired);
		}
	}

	[Fact]
	public void SubmitSpanWrappers_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B450C_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B450C)
			{
				byte index = (byte)vector.GetProperty("index").GetUInt32();
				System.Numerics.Vector3? eyeSeen = null;
				System.Numerics.Vector3? targetSeen = null;
				SlotRequests.SubmitCutsceneFloatsFromTable(index, table, (eye, target) => { eyeSeen = eye; targetSeen = target; });
				byte[] expected = Convert.FromHexString(vector.GetProperty("eyeTargetHex").GetString()!);
				byte[] seen = new byte[24];
				BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(0), eyeSeen!.Value.X);
				BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(4), eyeSeen.Value.Y);
				BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(8), eyeSeen.Value.Z);
				BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(12), targetSeen!.Value.X);
				BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(16), targetSeen.Value.Y);
				BinaryPrimitives.WriteSingleLittleEndian(seen.AsSpan(20), targetSeen.Value.Z);
				Assert.Equal(expected, seen);
			}
			else if (entry == 0x006B45C8)
			{
				byte srcIndex = (byte)vector.GetProperty("srcIndex").GetUInt32();
				byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
				int[] tableCopy = new int[256];
				Array.Copy(table, tableCopy, table.Length);
				byte[]? frameSeen = null;
				int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
				SlotRequests.SubmitByteQueryFlag(srcIndex, targetIndex, tableCopy, _ => { }, frame => { frameSeen = (byte[])frame.Clone(); return expectedSlot == 1 ? 1 : 0; });
				Assert.Equal(expectedSlot, tableCopy[targetIndex]);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("queryFrameHex").GetString()!), frameSeen);
			}
			else if (entry == 0x006B4668)
			{
				byte[]? recordSeen = null;
				SlotRequests.SubmitSelectionCounter([0x33, 0x33, 0x00, 0x00], [0x5A, 0x5A, 0x5A, 0x5A], recordSeenSeen => recordSeen = recordSeenSeen);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), recordSeen);
			}
			else if (entry is 0x006B46A0 or 0x006B46AC)
			{
				byte[] cell = [0x07, 0x00, 0x00, 0x00];
				if (entry == 0x006B46A0)
				{
					SlotRequests.SetFollowModeFlag(cell);
				}
				else
				{
					SlotRequests.ClearFollowModeFlag(cell);
				}
				Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("flagHex").GetString()!).AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(cell.AsSpan(0)));
			}
			else if (entry == 0x006B46E0)
			{
				byte index = (byte)vector.GetProperty("index").GetUInt32();
				byte[]? recordSeen = null;
				SlotRequests.SubmitSlotStateBytes(index, table, recordSeenSeen => recordSeen = recordSeenSeen);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), recordSeen);
			}
			else if (entry == 0x006B47E8)
			{
				byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
				byte idIndex = (byte)vector.GetProperty("idIndex").GetUInt32();
				int[] tableCopy = new int[256];
				Array.Copy(table, tableCopy, table.Length);
				byte[] slot = new byte[0x48];
				BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x38), 1.5f);
				BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x3C), -2.25f);
				BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x40), 100.75f);
				SlotRequests.SubmitSlotPositionInts(targetIndex, idIndex, tableCopy, id => vector.GetProperty("found").GetBoolean() ? slot : null);
				byte[] expectedSpread = Convert.FromHexString(vector.GetProperty("intSpreadHex").GetString()!);
				for (int i = 0; i < 3; i++)
					Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expectedSpread.AsSpan(i * 4)), tableCopy[(byte)(targetIndex + i)]);
			}
			else if (entry is 0x006B48A8 or 0x006B48B4)
			{
				byte[] cell = [0x07, 0x00, 0x00, 0x00];
				if (entry == 0x006B48A8)
				{
					SlotRequests.SetDispatchFlag(cell);
				}
				else
				{
					SlotRequests.ClearDispatchFlag(cell);
				}
				Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("flagHex").GetString()!).AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(cell.AsSpan(0)));
			}
			else if (entry == 0x006B48C0)
			{
				byte index = (byte)vector.GetProperty("index").GetUInt32();
				int[] seen = new int[5];
				SlotRequests.SubmitSpanDispatch(index, table, (a, b, c, d, e) => { seen[0] = a; seen[1] = b; seen[2] = c; seen[3] = d; seen[4] = e; });
				for (int i = 0; i < 5; i++)
					Assert.Equal(vector.GetProperty("argsSeen")[i].GetInt32(), seen[i]);
			}
		}
	}

	[Fact]
	public void SelectPaletteEntry_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B4994.json");
		byte[] paletteTable = new byte[72];
		for (int i = 0; i < 18; i++)
			BinaryPrimitives.WriteUInt32LittleEndian(paletteTable.AsSpan(i * 4), (uint)((i + 1) * 0x11));
		foreach (JsonElement vector in vectors)
		{
			byte[] selectionCell = BitConverter.GetBytes(vector.GetProperty("selection").GetUInt32());
			byte[] stateBlock = new byte[0x24];
			stateBlock.AsSpan().Fill(0xAA);
			SlotRequests.SelectPaletteEntry(selectionCell, paletteTable, stateBlock);
			Assert.Equal(vector.GetProperty("stateHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(stateBlock));
		}
	}

	[Fact]
	public void SubmitStreamSpan_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B4908.json");
		foreach (JsonElement vector in vectors)
		{
			uint cursor = vector.GetProperty("cursor").GetUInt32();
			byte[] cursorCell = BitConverter.GetBytes(cursor);
			byte[] buffer = Convert.FromHexString(vector.GetProperty("bufferHex").GetString()!);
			ushort[] actionKinds = new ushort[18];
			actionKinds.AsSpan().Fill(0x1111);
			int[] submitArgs = new int[4];
			bool submitted = false;
			int result = SlotRequests.SubmitStreamSpan(cursorCell, buffer, actionKinds, (slot, action, argA, argB) => { submitted = true; submitArgs[0] = slot; submitArgs[1] = action; submitArgs[2] = argA; submitArgs[3] = argB; return 0x1234; });
			Assert.Equal(cursor + 5, BinaryPrimitives.ReadUInt32LittleEndian(cursorCell.AsSpan(0)));
			Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("resultHex").GetString()!).AsSpan(0)), result);
			Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted);
			if (submitted)
			{
				byte[] expectedSubmit = Convert.FromHexString(vector.GetProperty("submitArgHex").GetString()!);
				for (int i = 0; i < 4; i++)
					Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expectedSubmit.AsSpan(i * 4)), submitArgs[i]);
			}
			Assert.Equal(vector.GetProperty("flagsHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(MemoryMarshal.AsBytes(actionKinds.AsSpan())));
		}
	}

	[Fact]
	public void SubmitTableBytesForId_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B4BF4.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			byte[] targetIdCell = [0x22, 0x22, 0x00, 0x00];
			byte[]? frameSeen = null;
			int result = SlotRequests.SubmitTableBytesForId(targetIndex, tableCopy, targetIdCell, frame => frameSeen = frame, id => vector.GetProperty("idHex").GetString() == "34120000" ? 0x1234 : 0);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("frameHex").GetString()!), frameSeen!.AsSpan(0, 6).ToArray());
			Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("idHex").GetString()!).AsSpan(0)), result);
		}
	}

	[Fact]
	public void SubmitStateSpanAndFloatAccumulators_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B4DE4_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[] selectionCell = [0x33, 0x33, 0x00, 0x00];
			byte[] valueCell = [0x5A, 0x5A, 0x5A, 0x5A];
			if (entry is 0x006B4DE4 or 0x006B4E30)
			{
				byte[]? recordSeen = null;
				if (entry == 0x006B4DE4)
				{
					SlotRequests.SubmitStateSpanRecord(selectionCell, valueCell, recordSeenSeen => recordSeen = recordSeenSeen);
				}
				else
				{
					SlotRequests.SubmitStateSpanRecordClear(selectionCell, valueCell, recordSeenSeen => recordSeen = recordSeenSeen);
				}
				Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), recordSeen);
				continue;
			}
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			byte[] slot = new byte[0x6BC];
			int baseOffset = entry == 0x006B4F34 ? 0x6A0 : 0x6AC;
			BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(baseOffset), 10f);
			BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(baseOffset + 4), 20f);
			BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(baseOffset + 8), 30f);
			bool found = vector.GetProperty("found").GetBoolean();
			if (entry == 0x006B4F34)
			{
				SlotRequests.AddTableFloatsToSlotA(index, tableCopy, _ => found ? slot : null);
			}
			else
			{
				SlotRequests.AddTableFloatsToSlotB(index, tableCopy, _ => found ? slot : null);
			}
			float[] expectedFloats = vector.GetProperty("floatsSeen").EnumerateArray().Select(value => value.GetSingle()).ToArray();
			for (int i = 0; i < 3; i++)
				Assert.Equal(expectedFloats[i], BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(baseOffset + i * 4)));
		}
	}

	[Fact]
	public void SubmitSelectionCopiesAndWordFrameQuery_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B52EC_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] selectionCell = [0x33, 0x33, 0x00, 0x00];
			byte[] destinationCell = [0x07, 0x00, 0x00, 0x00];
			if (entry == 0x006B52EC)
			{
				SlotRequests.CopySelectionIdByte(selectionCell, destinationCell);
				Assert.Equal(vector.GetProperty("valueHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(destinationCell.AsSpan(0, 1).ToArray()));
				continue;
			}
			if (entry is 0x006B5314 or 0x006B5320)
			{
				if (entry == 0x006B5314)
				{
					SlotRequests.CopySelectionId(selectionCell, destinationCell);
				}
				else
				{
					SlotRequests.CopySelectionIdAlt(selectionCell, destinationCell);
				}
				Assert.Equal(vector.GetProperty("valueHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(destinationCell));
				continue;
			}
			if (entry is 0x006B532C or 0x006B5338 or 0x006B5344 or 0x006B5350)
			{
				if (entry == 0x006B532C)
				{
					SlotRequests.SetSlotGateFlag(destinationCell);
				}
				else if (entry == 0x006B5338)
				{
					SlotRequests.ClearSlotGateFlag(destinationCell);
				}
				else if (entry == 0x006B5344)
				{
					SlotRequests.SetSlotLockFlag(destinationCell);
				}
				else
				{
					SlotRequests.ClearSlotLockFlag(destinationCell);
				}
				Assert.Equal(vector.GetProperty("valueHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(destinationCell));
				continue;
			}
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[]? frameSeen = null;
			ushort? wordSeen = null;
			SlotRequests.SubmitWordFrameQuery(index, table, _ => { }, (wordSeenSeen, frameSeenSeen) => { wordSeen = wordSeenSeen; frameSeen = frameSeenSeen; });
			Assert.Equal((ushort)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("wordHex").GetString()!).AsSpan(0)), wordSeen);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("frameHex").GetString()!), frameSeen!.AsSpan(0, 4).ToArray());
		}
	}

	[Fact]
	public void SubmitCompoundQueryChains_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B5424_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
			byte[] selectionCell = [0x22, 0x22, 0x00, 0x00];
			byte[] byteCell = [0x01, 0x00, 0x00, 0x00];
			byte[] pointerCell = [0x77, 0x77, 0x00, 0x00];
			byte[] targetIdCell = [0x22, 0x22, 0x00, 0x00];
			byte[] slot = new byte[0x700];
			byte[]? frameSeen = null;
			int[] ctorArgs = new int[2];
			int? querySlotMark = null;
			int? commitSlotMark = null;
			if (entry == 0x006B5424)
			{
				byte[] byteDestination = new byte[1];
				SlotRequests.CopySelectionIdByteAlt(selectionCell, byteDestination);
				Assert.Equal(vector.GetProperty("byteCellHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(byteDestination));
				continue;
			}
			if (entry == 0x006B5430)
			{
				byte[] wordSpan = new byte[16];
				wordSpan.AsSpan().Fill(0x5A);
				SlotRequests.ClearWordSpan(wordSpan);
				Assert.Equal(vector.GetProperty("wordSpanHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(wordSpan));
				continue;
			}
			if (entry == 0x006B54F4)
			{
				bool found = vector.GetProperty("found").GetBoolean();
				bool zeroEvaluate = vector.GetProperty("evaluateFrameHex").GetString() == "00000000";
				SlotRequests.SubmitCompoundSlotQuery(selectionCell, byteCell, pointerCell, targetIdCell, table, _ => found ? slot : null, (frame, argA, argB) => { ctorArgs[0] = argA; ctorArgs[1] = argB; frameSeen = frame; }, frame => zeroEvaluate ? 0 : 1, (slotSeen, frameSeenSeen) => { querySlotMark = 1; return 3; }, (slotSeen, frameSeenSeen) => { commitSlotMark = 1; });
				byte[] expectedFrame = Convert.FromHexString(vector.GetProperty("frameHex").GetString()!);
				Assert.Equal(expectedFrame.Length > 0, frameSeen is not null);
				if (frameSeen is not null)
				{
					Assert.Equal(expectedFrame, frameSeen.AsSpan(0, 8).ToArray());
					Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(Convert.FromHexString(vector.GetProperty("ctorArgEbpHex").GetString()!).AsSpan(0)), ctorArgs[0]);
					Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(Convert.FromHexString(vector.GetProperty("ctorArgEdiHex").GetString()!).AsSpan(0)), ctorArgs[1]);
				}
				Assert.Equal(vector.GetProperty("querySlotHex").GetString() != "00000000", querySlotMark is not null);
				Assert.Equal(vector.GetProperty("commitSlotHex").GetString() != "00000000", commitSlotMark is not null);
				continue;
			}
			bool queryFound = vector.GetProperty("queryFound").GetBoolean();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			SlotRequests.SubmitByteQueryWriteback(targetIndex, tableCopy, () => 0x5A, (_, _) => { }, frame => queryFound ? slot : null);
			int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
			Assert.Equal(expectedSlot, tableCopy[targetIndex]);
		}
	}

	[Fact]
	public void SubmitGroupCounterAndFlagPair_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B572C_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte srcIndex = (byte)vector.GetProperty("srcIndex").GetUInt32();
			byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			byte[] slot = new byte[0x420];
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x3F0), 0xABCD);
			if (entry == 0x006B572C)
			{
				bool found = vector.GetProperty("found").GetBoolean();
				SlotRequests.CountGroupSlots(srcIndex, targetIndex, tableCopy, id => found ? slot : null);
				int expectedCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("countHex").GetString()!).AsSpan(0));
				Assert.Equal(expectedCount, tableCopy[targetIndex]);
				continue;
			}
			if (entry == 0x006B5894)
			{
				byte[] targetIdCell = [0x22, 0x22, 0x00, 0x00];
				byte[]? frameSeen = null;
				object? queryResult = null;
				bool queryFound = vector.GetProperty("tableSlotHex").GetString() != "00000000";
				bool slotWritten = vector.GetProperty("tableSlotHex").GetString() != "00000000";
				int result = SlotRequests.SubmitByteFrameResolve(srcIndex, targetIndex, tableCopy, targetIdCell, _ => { }, _ => 0x1234, frame => { frameSeen = (byte[])frame.Clone(); queryResult = new object(); return slotWritten ? queryResult : null; });
				int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
				Assert.Equal(expectedSlot, tableCopy[targetIndex]);
				if (vector.GetProperty("queryFrameHex").GetString()!.Length > 0)
				{
					Assert.Equal(vector.GetProperty("queryFrameHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(frameSeen!));
				}
				continue;
			}
			byte[] cell = [0x07, 0x00, 0x00, 0x00];
			if (entry == 0x006B5988)
			{
				SlotRequests.SetTrackedFlag(cell);
			}
			else
			{
				SlotRequests.ClearTrackedFlag(cell);
			}
			Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("flagHex").GetString()!).AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(cell.AsSpan(0)));
		}
	}

	[Fact]
	public void SubmitNegatedStateSpan_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B5CB8.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			byte indexA = (byte)vector.GetProperty("indexA").GetUInt32();
			byte indexB = (byte)vector.GetProperty("indexB").GetUInt32();
			bool found = vector.GetProperty("found").GetBoolean();
			bool release = vector.GetProperty("recordHex").GetString()!.Length > 0;
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			byte[] slotMarker = new byte[8];
			byte[]? recordSeen = null;
			bool releaseCalled = false;
			int releaseValue = 0;
			SlotRequests.SubmitNegatedStateSpan(indexA, indexB, tableCopy, _ => found ? slotMarker : null, (slotSeen, value) => { releaseCalled = true; releaseValue = value; return release ? 1 : 0; }, recordSeenSeen => recordSeen = recordSeenSeen);
			Assert.Equal(found, releaseCalled);
			if (release)
			{
				Assert.Equal(table[(byte)(indexA + 1)], releaseValue);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), recordSeen);
			}
			Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotBHex").GetString()!).AsSpan(0)), tableCopy[indexB]);
			Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotBPlusOneHex").GetString()!).AsSpan(0)), tableCopy[(byte)(indexB + 1)]);
		}
	}

	[Fact]
	public void SetWordListFlag_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B5FFC.json");
		byte[] cell = [0x07, 0x00, 0x00, 0x00];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B5FFC)
			{
				SlotRequests.SetWordListFlag(cell);
			}
			else
			{
				SlotRequests.ClearWordListFlag(cell);
			}
			Assert.Equal((int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("flagHex").GetString()!).AsSpan(0)), BinaryPrimitives.ReadInt32LittleEndian(cell.AsSpan(0)));
		}
	}

	[Fact]
	public void SubmitRatioBlock_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B63A4.json");
		int[] table = new int[32];
		int[] seeded = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		Array.Copy(seeded, table, seeded.Length);
		foreach (JsonElement vector in vectors)
		{
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			byte[]? blockSeen = null;
			SlotRequests.SubmitRatioBlock(index, table, blockSeenSeen => blockSeen = blockSeenSeen);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("blockHex").GetString()!), blockSeen);
		}
	}

	[Fact]
	public void SubmitSelectionGroupAndSpanRecord_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B6448_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		byte[] source = new byte[0x48];
		for (int i = 0; i < 0x40; i++)
			source[i] = (byte)i;
		byte[] pointerTable = new byte[12];
		BinaryPrimitives.WriteUInt32LittleEndian(pointerTable.AsSpan(0), 0x10);
		BinaryPrimitives.WriteUInt32LittleEndian(pointerTable.AsSpan(4), 0x20);
		BinaryPrimitives.WriteUInt32LittleEndian(pointerTable.AsSpan(8), 0x30);
		byte[] slotMarker = new byte[8];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B6448)
			{
				byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
				bool found = vector.GetProperty("found").GetBoolean();
				byte[] selectionCell = [0x06, 0x00, 0x00, 0x00];
				byte[] valueCell = [0x5A, 0x5A, 0x5A, 0x5A];
				byte[] frame = new byte[0x38];
				byte[]? applyResult = null;
				int applyValue = 0;
				SlotRequests.SubmitSelectionGroup(selectionCell, valueCell, table, f => Array.Copy(f, frame, f.Length), tail => found ? slotMarker : null, (result, value) => { applyResult = result; applyValue = value; });
				Assert.Equal(found, applyResult is not null);
				Assert.Equal(vector.GetProperty("applyValueHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(BitConverter.GetBytes(applyValue)));
				continue;
			}
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			int offset = vector.GetProperty("offset").GetInt32();
			byte[]? recordSeen = null;
			SlotRequests.SubmitSpanRecordFromTable(index, pointerTable, source, BitConverter.GetBytes(offset), recordSeenSeen => recordSeen = recordSeenSeen);
			byte[] expectedRecord = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			Assert.Equal(expectedRecord.Length > 0, recordSeen is not null);
			if (recordSeen is not null)
				Assert.Equal(expectedRecord, recordSeen);
		}
	}

	[Fact]
	public void SubmitSpanVariantsAndRandomClamp_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B657C_family.json");
		byte[] source = new byte[0x40];
		for (int i = 0; i < 0x40; i++)
			source[i] = (byte)i;
		byte[] pointerTable =
		[
			.. BitConverter.GetBytes((uint)0),
			.. BitConverter.GetBytes((uint)0x10),
			.. BitConverter.GetBytes((uint)0x20),
		];
		byte[] offsetCell = BitConverter.GetBytes((uint)0x10);
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		int spanIndex = 0;
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B6824)
			{
				byte indexA = (byte)vector.GetProperty("indexA").GetUInt32();
				byte targetIndex = (byte)vector.GetProperty("targetIndex").GetUInt32();
				int randomValue = (int)vector.GetProperty("randomValue").GetInt32();
				int[] tableCopy = new int[256];
				Array.Copy(table, tableCopy, table.Length);
				SlotRequests.SubmitRandomClamp(indexA, targetIndex, tableCopy, () => randomValue);
				int expectedSlot = (int)BinaryPrimitives.ReadUInt32LittleEndian(Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!).AsSpan(0));
				Assert.Equal(expectedSlot, tableCopy[targetIndex]);
				continue;
			}
			byte[]? recordSeen = null;
			int length = entry == 0x006B6638 ? 0x20 : 0x30;
			if (entry == 0x006B657C)
			{
				SlotRequests.SubmitSpanRecordWide(0, pointerTable, source, offsetCell, recordSeenSeen => recordSeen = recordSeenSeen);
			}
			else if (entry == 0x006B6638)
			{
				SlotRequests.SubmitSpanRecordNarrow(0, pointerTable, source, offsetCell, recordSeenSeen => recordSeen = recordSeenSeen);
			}
			else
			{
				SlotRequests.SubmitSpanRecordDword(0, pointerTable, source, offsetCell, recordSeenSeen => recordSeen = recordSeenSeen);
			}
			string expected = vector.GetProperty("recordHex").GetString()!.ToUpperInvariant();
			Assert.Equal(expected.Length / 2, length);
			Assert.Equal(expected, Convert.ToHexString(recordSeen!));
			spanIndex++;
		}
	}

	[Fact]
	public void SubmitPointerWritesAndSlotStateEntry_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B6DEC_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] pointerCell = BitConverter.GetBytes((uint)0x20);
			byte[] valueCell = [0x44, 0x33, 0x22, 0x11];
			byte[] destination = new byte[0x30];
			destination.AsSpan().Fill(0x99);
			if (entry == 0x006B6DEC)
			{
				SlotRequests.WritePointerByte(pointerCell, valueCell, destination);
			}
			else if (entry == 0x006B6DFC)
			{
				SlotRequests.WritePointerWord(pointerCell, valueCell, destination);
			}
			else if (entry == 0x006B6E0C)
			{
				SlotRequests.WritePointerDword(pointerCell, valueCell, destination);
			}
			else
			{
				byte index = (byte)vector.GetProperty("index").GetUInt32();
				int basePointer = vector.GetProperty("basePointer").GetInt32();
				byte[] baseCell = BitConverter.GetBytes(basePointer);
				byte[] valueCell2 = BitConverter.GetBytes((uint)0xABCD1234);
				byte[] slotDestination = new byte[0x200];
				slotDestination.AsSpan().Fill(0x77);
				SlotRequests.WriteSlotStateEntry(index, table, baseCell, valueCell2, slotDestination);
				string written = vector.GetProperty("writtenHex").GetString()!.ToUpperInvariant();
				if (written == "77777777")
				{
					byte[] untouched = new byte[slotDestination.Length];
					untouched.AsSpan().Fill(0x77);
					Assert.Equal(untouched, slotDestination);
				}
				else if (written.Length > 0)
				{
					int slot = table[index];
					int writeOffset = basePointer + slot + 0x10;
					Assert.Equal(written, Convert.ToHexString(slotDestination.AsSpan(writeOffset, 4).ToArray()));
				}
				else
				{
					byte[] untouched = new byte[slotDestination.Length];
					untouched.AsSpan().Fill(0x77);
					Assert.Equal(untouched, slotDestination);
				}
				continue;
			}
			Assert.Equal(vector.GetProperty("destHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(destination));
		}
	}

	[Fact]
	public void SubmitSelectionFloatsAndSpanGlobals_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B69D4_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		byte[] pointerTable = new byte[0x3400 * 4];
		for (int i = 0; i < 0x3400; i++)
			BinaryPrimitives.WriteUInt32LittleEndian(pointerTable.AsSpan(i * 4), (uint)(0x40126000 + i * 0x10));
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			if (entry == 0x006B69D4)
			{
				byte[] selectionCell = BitConverter.GetBytes((uint)index);
				byte[] frame = new byte[0x38];
				SlotRequests.SubmitSelectionFloats(selectionCell, tableCopy, f => Array.Copy(f, frame, f.Length), f => { Array.Copy(f, frame, f.Length); return null; });
				Assert.Equal(Convert.FromHexString(vector.GetProperty("frameHex").GetString()!).AsSpan(4).ToArray(), frame.AsSpan(4, 0x34).ToArray());
				continue;
			}
			byte[] cursorA = new byte[4];
			byte[] cursorB = new byte[4];
			byte[] cursorC = new byte[4];
			byte[]? blockSeen = null;
			SlotRequests.SubmitSpanGlobals(index, tableCopy, pointerTable, BitConverter.GetBytes((uint)0x10), cursorA, cursorB, cursorC, blockSeenSeen => blockSeen = blockSeenSeen);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("cursorAHex").GetString()!), cursorA);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("cursorBHex").GetString()!), cursorB);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("cursorCHex").GetString()!), cursorC);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("cursorAHex").GetString()!), blockSeen!.AsSpan(0, 4).ToArray());
		}
	}

	[Fact]
	public void SubmitGroupAverageAndSpanWordRecord_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B6B30_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		byte[] slot = new byte[0x700];
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x690), 10f);
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x694), 20f);
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x698), 30f);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte index = (byte)vector.GetProperty("index").GetUInt32();
			bool found = vector.GetProperty("found").GetBoolean();
			int[] tableCopy = new int[256];
			Array.Copy(table, tableCopy, table.Length);
			if (entry == 0x006B6B30)
			{
				slot.AsSpan(0x690, 12).Fill(0);
				BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x690), 10f);
				BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x694), 20f);
				BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x698), 30f);
				SlotRequests.SubmitGroupAverage(index, index, tableCopy, _ => found ? slot : null);
				byte[] expectedTotals = Convert.FromHexString(vector.GetProperty("slotFloatsHex").GetString()!);
				Assert.Equal(expectedTotals, slot.AsSpan(0x690, 12).ToArray());
				continue;
			}
			byte[]? recordSeen = null;
			SlotRequests.SubmitSpanWordRecord(index, tableCopy, _ => found ? new byte[8] : null, recordSeenSeen => recordSeen = recordSeenSeen);
			if (vector.GetProperty("recordHex").GetString()!.Length > 0)
			{
				Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), recordSeen);
			}
			else
			{
				Assert.Null(recordSeen);
			}
		}
	}

	[Fact]
	public void SubmitCutsceneBridge_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B71A8_family.json");
		int[] table = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B71A8)
			{
				byte positionIndex = (byte)vector.GetProperty("positionIndex").GetUInt32();
				byte wordIndex = (byte)vector.GetProperty("wordIndex").GetUInt32();
				bool found = vector.GetProperty("found").GetBoolean();
				byte[] slot = new byte[0x48];
				SlotRequests.SubmitSlotCutscenePositions(positionIndex, wordIndex, table, word => found ? slot : null);				if (found)
				{
					Assert.Equal(vector.GetProperty("slotFloatsHex").GetString()!.ToUpperInvariant(), Convert.ToHexString(slot.AsSpan(0x38, 12).ToArray()));
				}
				continue;
			}
			if (entry == 0x006B7204)
			{
				int index = vector.GetProperty("index").GetInt32();
				int[] tableCopy = new int[256];
				Array.Copy(table, tableCopy, table.Length);
				SlotRequests.SubmitCutsceneFixedViewFromTable(BitConverter.GetBytes((uint)index), tableCopy);
				var cutsceneEye = PsoBB.Rendering.FieldCameraController.CutsceneEye;
				Assert.Equal(tableCopy[index], System.BitConverter.SingleToInt32Bits(cutsceneEye.X));
				Assert.Equal(tableCopy[index + 1], System.BitConverter.SingleToInt32Bits(cutsceneEye.Y));
				Assert.Equal(tableCopy[index + 2], System.BitConverter.SingleToInt32Bits(cutsceneEye.Z));
				continue;
			}
			if (entry == 0x006B7254)
			{
				int index = vector.GetProperty("index").GetInt32();
				int[] tableCopy = new int[256];
				Array.Copy(table, tableCopy, table.Length);
				SlotRequests.SubmitCutscenePlayerViewFromTable(BitConverter.GetBytes((uint)0x10), selectionCell: BitConverter.GetBytes((uint)index), table: tableCopy);
				var cutsceneEye = PsoBB.Rendering.FieldCameraController.CutsceneEye;
				Assert.Equal(tableCopy[0x10], System.BitConverter.SingleToInt32Bits(cutsceneEye.X));
				Assert.Equal(tableCopy[0x11], System.BitConverter.SingleToInt32Bits(cutsceneEye.Y));
				Assert.Equal(tableCopy[0x12], System.BitConverter.SingleToInt32Bits(cutsceneEye.Z));
				continue;
			}
			if (entry == 0x006B7290)
			{
				PsoBB.Rendering.FieldCameraController.CutsceneViewFlags = 7;
				SlotRequests.ClearSlotCutsceneView();
				Assert.Equal(0, PsoBB.Rendering.FieldCameraController.CutsceneViewFlags);
			}
		}
	}

	[Fact]
	public void SubmitSpanConfig_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B74C8_family.json");
		int[] tableSeed = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333];
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			bool zeroPath = vector.GetProperty("path").GetString() == "zero";
			int[] cells = [20, 30, 0x461C4000, 0x44, 8, 4];
			byte[] pointerTable = new byte[20];
			BinaryPrimitives.WriteUInt32LittleEndian(pointerTable.AsSpan(0x10), zeroPath ? 0xFFFFFFF0u : 0x40129000u);
			byte[] offsetCell = BitConverter.GetBytes((uint)0x10);
			int[] table = new int[64];
			Array.Copy(tableSeed, table, tableSeed.Length);
			byte[] seen = Array.Empty<byte>();
			bool called = false;
			int result;
			if (entry == 0x006B75A8)
			{
				result = SlotRequests.SubmitSpanConfigWide(cells, pointerTable, offsetCell, table, (esi, a, b, chopped, c, f, extra) =>
				{
					called = true;
					seen = f;
					Assert.Equal(0x40129010, esi);
					Assert.Equal(20, a);
					Assert.Equal(30, b);
					Assert.Equal(10000, chopped);
					Assert.Equal(0x44, c);
					Assert.Equal(100, extra);
					BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(0), 0x44444444);
					BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(4), 0x55555555);
					BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(8), 0x66666666);
					return 0x5678;
				});
			}
			else
			{
				result = SlotRequests.SubmitSpanConfig(cells, pointerTable, offsetCell, table, (esi, a, b, chopped, c, f) =>
				{
					called = true;
					seen = f;
					Assert.Equal(0x40129010, esi);
					Assert.Equal(20, a);
					Assert.Equal(30, b);
					Assert.Equal(10000, chopped);
					Assert.Equal(0x44, c);
					BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(0), 0x11111111);
					BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(4), 0x22222222);
					BinaryPrimitives.WriteInt32LittleEndian(f.AsSpan(8), 0x33333333);
					return 0x1234;
				});
			}
			Assert.Equal(!zeroPath, called);
			Assert.Equal(zeroPath ? 0 : entry == 0x006B75A8 ? 0x5678 : 0x1234, result);
			byte[] slot = Convert.FromHexString(vector.GetProperty("tableSlotHex").GetString()!);
			int[] goldenSlot = [BitConverter.ToInt32(slot, 0), BitConverter.ToInt32(slot, 4), BitConverter.ToInt32(slot, 8), BitConverter.ToInt32(slot, 12)];
			Assert.Equal(goldenSlot, table.AsSpan(8, 4).ToArray());
			if (!zeroPath)
			{
				byte[] goldenFrame = Convert.FromHexString(vector.GetProperty("frameHex").GetString()!);
				Assert.Equal(BitConverter.ToInt32(goldenFrame, 0), BitConverter.ToInt32(seen, 0));
				Assert.Equal(BitConverter.ToInt32(goldenFrame, 4), BitConverter.ToInt32(seen, 4));
				Assert.Equal(BitConverter.ToInt32(goldenFrame, 8), BitConverter.ToInt32(seen, 8));
				Assert.Equal(BitConverter.ToInt32(goldenFrame, 0x1C), BitConverter.ToInt32(seen, 0x1C));
			}
		}
	}

	[Fact]
	public void SubmitTableWordEntry_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B7688_family.json");
		foreach (JsonElement vector in vectors)
		{
			int indexA = vector.GetProperty("indexA").GetInt32();
			int indexB = vector.GetProperty("indexB").GetInt32();
			int wordIndex = vector.GetProperty("wordIndex").GetInt32();
			int tA = vector.GetProperty("tA").GetInt32();
			int tB = vector.GetProperty("tB").GetInt32();
			int sum = vector.GetProperty("sum").GetInt32();
			int[] table = new int[16];
			table[indexA] = tA;
			table[indexB] = tB;
			byte[] pointerTable = new byte[20];
			BinaryPrimitives.WriteUInt32LittleEndian(pointerTable.AsSpan(wordIndex * 4), (uint)vector.GetProperty("ptrEntry").GetInt32());
			byte[] offsetCell = BitConverter.GetBytes((uint)0x10);
			bool called = false;
			int seenS = 0;
			int seenV = 0;
			ushort seenW = 0;
			int result = SlotRequests.SubmitTableWordEntry((byte)indexA, (byte)indexB, (ushort)wordIndex, table, pointerTable, offsetCell, (s, v, w) =>
			{
				called = true;
				seenS = s;
				seenV = v;
				seenW = w;
				return 0x1234;
			});
			Assert.Equal(vector.GetProperty("path").GetString() == "ok", called);
			Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
			if (called)
			{
				Assert.Equal(sum, seenS);
				Assert.Equal(tB, seenV);
				Assert.Equal((ushort)(tA & 0xFFFF), seenW);
				byte[] built = new byte[12];
				BinaryPrimitives.WriteInt32LittleEndian(built.AsSpan(0), seenS);
				BinaryPrimitives.WriteInt32LittleEndian(built.AsSpan(4), seenV);
				BinaryPrimitives.WriteUInt32LittleEndian(built.AsSpan(8), seenW);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("scratchHex").GetString()!), built);
			}
		}
	}

	[Fact]
	public void SubmitSpanRecord_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B7714_family.json");
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			int indexA = vector.GetProperty("indexA").GetInt32();
			int indexB = vector.GetProperty("indexB").GetInt32();
			bool nullResult = vector.GetProperty("path").GetString() == "ret0";
			int[] table = new int[256];
			JsonElement seedIndexes = vector.GetProperty("seedIndexes");
			JsonElement seedValues = vector.GetProperty("seedValues");
			for (int i = 0; i < seedIndexes.GetArrayLength(); i++)
			{
				table[seedIndexes[i].GetInt32()] = seedValues[i].GetInt32();
			}
			table[indexB] = vector.GetProperty("preB").GetInt32();
			byte[]? seen = null;
			int seenIndex = -1;
			bool initCalled = false;
			byte[] pointee = Convert.FromHexString(vector.GetProperty("resultHex").GetString()!);
			int result = entry == 0x006B7798
				? SlotRequests.SubmitSpanRecordFromTableWide((byte)indexA, (byte)indexB, table, r => { initCalled = true; BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(0), 0x11111111); BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(4), 0x22222222); BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(8), 0x33333333); }, (record, index) => { seen = record; seenIndex = index; return nullResult ? null : pointee; })
				: SlotRequests.SubmitSpanRecordFromTable((byte)indexA, (byte)indexB, table, r => { initCalled = true; BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(0), 0x11111111); BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(4), 0x22222222); BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(8), 0x33333333); }, (record, index) => { seen = record; seenIndex = index; return nullResult ? null : pointee; });
			Assert.True(initCalled);
			Assert.Equal(indexA, seenIndex);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), seen);
			Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
			byte[] slot = Convert.FromHexString(vector.GetProperty("slotHex").GetString()!);
			Assert.Equal(BitConverter.ToInt32(slot, 0), table[indexB]);
			Assert.Equal(BitConverter.ToInt32(slot, 4), table[indexB + 1]);
			Assert.Equal(BitConverter.ToInt32(slot, 8), table[indexB + 2]);
			Assert.Equal(BitConverter.ToInt32(slot, 12), table[indexB + 3]);
		}
	}

	[Fact]
	public void SubmitSpanRecordExtended_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B781C_family.json");
		Assert.Equal(12, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			int indexA = vector.GetProperty("indexA").GetInt32();
			int indexB = vector.GetProperty("indexB").GetInt32();
			bool nullResult = vector.GetProperty("path").GetString() == "ret0";
			int[] table = new int[256];
			JsonElement seedIndexes = vector.GetProperty("seedIndexes");
			JsonElement seedValues = vector.GetProperty("seedValues");
			for (int i = 0; i < seedIndexes.GetArrayLength(); i++)
			{
				table[seedIndexes[i].GetInt32()] = seedValues[i].GetInt32();
			}
			table[indexB] = vector.GetProperty("preB").GetInt32();
			table[indexB + 1] = vector.GetProperty("preB1").GetInt32();
			byte[]? seen = null;
			int seenIndex = -1;
			byte[] seenArg2 = new byte[8];
			bool initCalled = false;
			byte[] pointee = Convert.FromHexString(vector.GetProperty("resultHex").GetString()!);
			Action<byte[]> init = r =>
			{
				initCalled = true;
				BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(0), 0x11111111);
				BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(4), 0x22222222);
				BinaryPrimitives.WriteInt32LittleEndian(r.AsSpan(8), 0x33333333);
			};
			Func<byte[], int, byte[]?> submit = (record, index) =>
			{
				seen = (byte[])record.Clone();
				seenIndex = index;
				BinaryPrimitives.WriteInt32LittleEndian(seenArg2.AsSpan(0), table[index]);
				BinaryPrimitives.WriteInt32LittleEndian(seenArg2.AsSpan(4), table[index + 1]);
				return nullResult ? null : pointee;
			};
			int result = entry switch
			{
				0x006B781C => SlotRequests.SubmitSpanRecordFromTableAlt((byte)indexA, (byte)indexB, table, init, submit),
				0x006B78A0 => SlotRequests.SubmitSpanRecordExtendedFromTable((byte)indexA, (byte)indexB, table, init, submit),
				0x006B7930 => SlotRequests.SubmitSpanRecordExtendedToSlot((byte)indexA, (byte)indexB, table, init, submit),
				0x006B79C4 => SlotRequests.SubmitSpanRecordExtendedWithTriple((byte)indexA, (byte)indexB, table, init, submit),
				_ => throw new InvalidOperationException($"unexpected entry {entry:X}"),
			};
			Assert.True(initCalled);
			Assert.Equal(vector.GetProperty("arg2Index").GetInt32(), seenIndex);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("arg2Hex").GetString()!), seenArg2);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), seen);
			Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("resultAfterHex").GetString()!), pointee);
			byte[] slot = Convert.FromHexString(vector.GetProperty("slotHex").GetString()!);
			Assert.Equal(BitConverter.ToInt32(slot, 0), table[indexB]);
			Assert.Equal(BitConverter.ToInt32(slot, 4), table[indexB + 1]);
		}
	}

	[Fact]
	public void TableCellMath_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B7AA8_family.json");
		Assert.Equal(32, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			int[] table = new int[256];
			switch (entry)
			{
				case 0x006B7AA8:
				{
					int dst = vector.GetProperty("dst").GetInt32();
					int src = vector.GetProperty("src").GetInt32();
					table[src] = (int)vector.GetProperty("srcBits").GetUInt32();
					if (dst != src)
						table[dst] = 0x0BADF00D;
					SlotRequests.TruncateTableFloat((byte)dst, (byte)src, table);
					byte[] expected = Convert.FromHexString(vector.GetProperty("tableHex").GetString()!);
					Assert.Equal(expected, MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
					break;
				}
				case 0x006B7C5C:
				{
					int index = vector.GetProperty("index").GetInt32();
					byte[] indexCell = BitConverter.GetBytes(unchecked((int)0xABCD0000) | index);
					byte[] angleCell = BitConverter.GetBytes(vector.GetProperty("angle").GetInt32());
					int result = SlotRequests.StoreTableTangent(indexCell, angleCell, table);
					Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
					Assert.Equal(BitConverter.ToInt32(Convert.FromHexString(vector.GetProperty("slotHex").GetString()!)), table[index]);
					break;
				}
				case 0x006B7C9C:
				{
					int index = vector.GetProperty("index").GetInt32();
					byte[] indexCell = BitConverter.GetBytes(0x12340000 | index);
					byte[] firstCell = BitConverter.GetBytes(vector.GetProperty("firstBits").GetUInt32());
					byte[] secondCell = BitConverter.GetBytes(vector.GetProperty("secondBits").GetUInt32());
					int result = SlotRequests.StoreTableBearing(indexCell, firstCell, secondCell, table);
					Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
					Assert.Equal(BitConverter.ToInt32(Convert.FromHexString(vector.GetProperty("slotHex").GetString()!)), table[index]);
					break;
				}
				case 0x006B7CEC:
				{
					int id = vector.GetProperty("id").GetInt32();
					int index = vector.GetProperty("index").GetInt32();
					table[index] = 0x0BADF00D;
					byte[] slotPage = new byte[0x10];
					int lookupArg = -1;
					bool queried = false;
					int result = SlotRequests.StoreSlotQuery(BitConverter.GetBytes(id), BitConverter.GetBytes(0x55AA0000 | index), table,
						value => { lookupArg = value; return value == 2 ? null : slotPage; },
						slot => { queried = ReferenceEquals(slot, slotPage); return unchecked((int)0x87654321); });
					Assert.Equal(vector.GetProperty("lookupArg").GetInt32(), lookupArg);
					Assert.Equal(vector.GetProperty("thisIsSlot").GetBoolean(), queried);
					Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
					Assert.Equal(BitConverter.ToInt32(Convert.FromHexString(vector.GetProperty("slotHex").GetString()!)), table[index]);
					break;
				}
				case 0x006B7D18:
				{
					int index = vector.GetProperty("index").GetInt32();
					int target = vector.GetProperty("target").GetInt32();
					JsonElement seeds = vector.GetProperty("seeds");
					for (int k = 0; k < seeds.GetArrayLength(); k++)
						table[(byte)(index + k)] = seeds[k].GetInt32();
					table[target] = 0x0BADF00D;
					byte[] slotPage = new byte[0x10];
					int lookupArg = -1;
					bool applied = false;
					int[] applyArgs = new int[4];
					int result = SlotRequests.ApplySlotBytesFromTable((byte)index, (byte)target, table,
						value => { lookupArg = value; return value == 2 ? null : slotPage; },
						(slot, a, b, c, d) => { applied = ReferenceEquals(slot, slotPage); applyArgs = [a, b, c, d]; return 0x12345678; });
					Assert.Equal(vector.GetProperty("lookupArg").GetInt32(), lookupArg);
					Assert.Equal(vector.GetProperty("thisIsSlot").GetBoolean(), applied);
					Assert.Equal(vector.GetProperty("applyArgs").EnumerateArray().Select(e => e.GetInt32()).ToArray(), applyArgs);
					Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
					Assert.Equal(BitConverter.ToInt32(Convert.FromHexString(vector.GetProperty("slotHex").GetString()!)), table[target]);
					break;
				}
				default:
					throw new InvalidOperationException($"unexpected entry {entry:X}");
			}
		}
	}

	[Fact]
	public void TableCellLookup_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B7DCC_family.json");
		Assert.Equal(7, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] idCell = BitConverter.GetBytes(vector.GetProperty("id").GetUInt32());
			int index = vector.GetProperty("index").GetInt32();
			if (entry == 0x006B7F04)
			{
				int[] table = new int[512];
				for (int k = 0; k < 13; k++)
					table[index + k] = 0x0BADF00D;
				byte[] objectPage = new byte[0x10];
				byte[] pattern = Convert.FromHexString(vector.GetProperty("patternHex").GetString()!);
				bool found = vector.GetProperty("found").GetBoolean();
				int lookupArg = -1;
				bool described = false;
				SlotRequests.UnpackDescriptorToTable(idCell, BitConverter.GetBytes(index), table,
					id => { lookupArg = id; return found ? objectPage : null; },
					(obj, buffer) => { described = ReferenceEquals(obj, objectPage); pattern.CopyTo(buffer, 0); });
				Assert.Equal(vector.GetProperty("lookupArg").GetInt32(), lookupArg);
				Assert.Equal(vector.GetProperty("thisIsObject").GetBoolean(), described);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("slotsHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan(index, 13)).ToArray());
			}
			else
			{
				int[] table = new int[256];
				byte[] indexCell = BitConverter.GetBytes((entry == 0x006B7DCC ? 0x77770000 : 0x66660000) | index);
				int callArg = -1;
				int expected = vector.GetProperty("result").GetInt32();
				Func<int, int> query = arg => { callArg = arg; return expected; };
				int result = entry == 0x006B7DCC
					? SlotRequests.StoreWordIdQueryAtFirst(idCell, indexCell, table, query)
					: SlotRequests.StoreWordIdQueryAtSecond(idCell, indexCell, table, query);
				Assert.Equal(vector.GetProperty("callArg").GetInt32(), callArg);
				Assert.Equal((int)vector.GetProperty("eax").GetUInt32(), result);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("tableHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
			}
		}
	}

	[Fact]
	public void DescriptorRecordAndCellDwords_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B801C_family.json");
		Assert.Equal(8, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B801C)
			{
				byte[] objectPage = new byte[0x10];
				byte[] pattern = Convert.FromHexString(vector.GetProperty("patternHex").GetString()!);
				bool found = vector.GetProperty("found").GetBoolean();
				int lookupArg = -1;
				byte[]? submitted = null;
				bool finalizeAtItem = false;
				SlotRequests.SubmitDescriptorRecord(BitConverter.GetBytes(vector.GetProperty("id").GetUInt32()),
					BitConverter.GetBytes(vector.GetProperty("indexValue").GetUInt32()),
					BitConverter.GetBytes(vector.GetProperty("targetId").GetUInt32()),
					id => { lookupArg = id; return found ? objectPage : null; },
					(obj, buffer) => { Assert.Same(objectPage, obj); pattern.CopyTo(buffer, 0); },
					(record, offset) => { finalizeAtItem = offset == 4; record[offset] ^= 0x5A; },
					record => submitted = record);
				Assert.Equal(vector.GetProperty("lookupArg").GetInt32(), lookupArg);
				Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted is not null);
				Assert.Equal(vector.GetProperty("finalizeAtItem").GetBoolean(), finalizeAtItem);
				if (submitted is not null)
				{
					Assert.Equal(0x1C, submitted.Length);
					Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!).AsSpan(0, 0x19).ToArray(), submitted.AsSpan(0, 0x19).ToArray());
				}
			}
			else if (entry == 0x006B80AC)
			{
				int[] table = new int[512];
				SlotRequests.StoreCellFromGlobal(BitConverter.GetBytes(vector.GetProperty("index").GetInt32()), BitConverter.GetBytes(vector.GetProperty("value").GetInt32()), table);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("tableHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
			}
			else
			{
				const uint slotAddress = 0x4012C000, subAddress = 0x4012C800, recordPage = 0x4012D000;
				int index = vector.GetProperty("index").GetInt32();
				bool slotFound = vector.GetProperty("slotFound").GetBoolean();
				uint recordPointer = vector.GetProperty("recordKind").GetString() == "page" ? recordPage : 0xFFFFFDE4;
				int[] table = new int[512];
				table[index] = table[index + 1] = 0x0BADF00D;
				int lookupArg = -1, systemArg = -1;
				SlotRequests.StoreSlotAndSystemDwords((byte)index, table, BitConverter.GetBytes(0x00030002),
					id => { lookupArg = id; return slotFound ? slotAddress : 0u; },
					arg => { systemArg = arg; return recordPointer; },
					address => address switch
					{
						slotAddress + 0x2B4 => (int)subAddress,
						subAddress + 0x20 => 0x0A0B0C0D,
						recordPage + 0x220 => -123456,
						_ => throw new InvalidOperationException($"unexpected read 0x{address:X8}"),
					});
				Assert.Equal(vector.GetProperty("lookupArg").GetInt32(), lookupArg);
				Assert.Equal(vector.GetProperty("systemArg").GetInt32(), systemArg);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("pairHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan(index, 2)).ToArray());
			}
		}
	}

	[Fact]
	public void SlotItemRecord_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B7FB4_family.json");
		Assert.Equal(13, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B7FB4)
			{
				byte[] objectPage = new byte[0x10], slot = new byte[0x10];
				byte[] pattern = Convert.FromHexString(vector.GetProperty("patternHex").GetString()!);
				bool found = vector.GetProperty("found").GetBoolean(), slotFound = vector.GetProperty("slotFound").GetBoolean();
				int acceptValue = vector.GetProperty("acceptValue").GetInt32();
				int lookupArg = 0, slotArg = 0, prepareId = 0, prepareFlag = 0;
				bool prepared = false;
				byte[] checkedItem = new byte[20], acceptedItem = new byte[20];
				SlotRequests.ApplyDescriptorToTargetSlot(BitConverter.GetBytes(0x00070011), BitConverter.GetBytes(0x00050003),
					id => { lookupArg = id; return found ? objectPage : null; },
					(obj, buffer) => { Assert.Same(objectPage, obj); pattern.CopyTo(buffer, 0); },
					id => { slotArg = id; return slotFound ? slot : null; },
					(s, id, flag) => { prepared = ReferenceEquals(s, slot); prepareId = id; prepareFlag = flag; },
					buffer => buffer[1] ^= 0x33,
					(s, buffer) => { Assert.Same(slot, s); buffer.CopyTo(checkedItem, 0); return acceptValue; },
					(s, buffer) => { Assert.Same(slot, s); buffer.CopyTo(acceptedItem, 0); });
				Assert.Equal(vector.GetProperty("lookupArg").GetInt32(), lookupArg);
				Assert.Equal(vector.GetProperty("slotArg").GetInt32(), slotArg);
				Assert.Equal(vector.GetProperty("prepared").GetBoolean(), prepared);
				Assert.Equal(vector.GetProperty("prepareId").GetInt32(), prepareId);
				Assert.Equal(vector.GetProperty("prepareFlag").GetInt32(), prepareFlag);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("checkedHex").GetString()!), checkedItem);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("acceptedHex").GetString()!), acceptedItem);
			}
			else if (entry == 0x006B8280)
			{
				int index = vector.GetProperty("index").GetInt32();
				bool slotFound = vector.GetProperty("slotFound").GetBoolean();
				byte[] slot = new byte[0x400];
				BitConverter.GetBytes(-98765).CopyTo(slot, 0x3F0);
				int[] table = new int[256];
				int slotArg = 0;
				bool queryOnSlot = false;
				int word = (int)vector.GetProperty("word").GetUInt32();
				SlotRequests.StoreSlotWordPair(BitConverter.GetBytes(0x00090004), BitConverter.GetBytes(0x12345600 | index), table,
					id => { slotArg = id; return slotFound ? slot : null; },
					s => { queryOnSlot = ReferenceEquals(s, slot); return word; });
				Assert.Equal(vector.GetProperty("slotArg").GetInt32(), slotArg);
				Assert.Equal(vector.GetProperty("queryOnSlot").GetBoolean(), queryOnSlot);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("tableHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
			}
			else if (entry == 0x006B8328)
			{
				byte[]? submitted = null;
				SlotRequests.SubmitPairRecord(BitConverter.GetBytes(vector.GetProperty("id").GetUInt32()), BitConverter.GetBytes(vector.GetProperty("indexValue").GetUInt32()), record => submitted = record);
				Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted is not null);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
			}
			else
			{
				byte[] tableIn = Convert.FromHexString(vector.GetProperty("tableInHex").GetString()!);
				int[] table = MemoryMarshal.Cast<byte, int>(tableIn).ToArray();
				uint recordPointer = vector.GetProperty("recordKind").GetString() == "page" ? 0x4012D000u : 0xFFFFFDE4u;
				int match = vector.GetProperty("match").GetInt32();
				int systemArg = 0;
				uint findThis = 0;
				byte[] item = new byte[20];
				SlotRequests.StoreSystemItemMatch((byte)vector.GetProperty("source").GetInt32(), (byte)vector.GetProperty("target").GetInt32(), table,
					arg => { systemArg = arg; return recordPointer; },
					(items, buffer) => { findThis = items; buffer.CopyTo(item, 0); return match; });
				Assert.Equal(vector.GetProperty("systemArg").GetInt32(), systemArg);
				Assert.Equal(vector.GetProperty("findThis").GetUInt32(), findThis);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("itemHex").GetString()!), item);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("tableHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
			}
		}
	}

	[Fact]
	public void AreaEffectAndHandleSelect_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B863C_family.json");
		Assert.Equal(11, vectors.Length);
		var layouts = new Dictionary<string, (int Word, int D4, int X398, int X3B4)?[]>
		{
			["mixed"] = [null, (0x10, 0, 0, 0x99), (0x20, 0, 0, 0x1234), (0x4001, 0x1234, 0, 0), (0x30, 0, 0, 0x1234)],
			["busy"] = [(0x21, 0, 0, 0x99), (0x22, 0, 5, 0x1234), (0x4002, 0x1234, 0, 0)],
			["big"] = [(0x4003, 0x98, 0, 0x1234), (0x4004, 0x1234, 0, 0)],
			["none"] = [(0x10, 0, 0, 0x99), null],
		};
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B863C)
			{
				int[] cellValues = vector.GetProperty("cells").EnumerateArray().Select(e => e.GetInt32()).ToArray();
				uint prior = vector.GetProperty("prior").GetUInt32();
				byte[]? owner = vector.GetProperty("ownerPresent").GetBoolean() ? new byte[0x20] : null;
				if (owner is not null)
					BitConverter.GetBytes((ushort)0x8001).CopyTo(owner, 0x1C);
				uint[] effectCell = [prior];
				int[] modeCell = [0x77];
				const uint effectAddress = 0x4012E000;
				uint released = 0, setAThis = 0, setBThis = 0;
				int setAArg = 0, setBArg = 0, setBFlag = 0, stepArg = 0, order = 0;
				int[] stepOrder = new int[3];
				byte[] createBytes = new byte[16];
				SlotRequests.SpawnAreaEffect(MemoryMarshal.AsBytes(cellValues.AsSpan()).ToArray(), effectCell, modeCell, BitConverter.GetBytes(0x00060005), owner,
					effect => released = effect,
					(origin, extent) =>
					{
						MemoryMarshal.AsBytes(origin.AsSpan()).CopyTo(createBytes);
						MemoryMarshal.AsBytes(extent.AsSpan()).CopyTo(createBytes.AsSpan(8));
						return effectAddress;
					},
					(effect, value) => { setAThis = effect; setAArg = value; },
					(effect, value, flag) => { setBThis = effect; setBArg = value; setBFlag = flag; },
					() => stepOrder[0] = ++order,
					id => { stepOrder[1] = ++order; stepArg = id; },
					() => stepOrder[2] = ++order);
				Assert.Equal(vector.GetProperty("released").GetBoolean(), released == prior && prior != 0);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("createHex").GetString()!), createBytes);
				Assert.Equal(vector.GetProperty("setAThis").GetBoolean(), setAThis == effectAddress);
				Assert.Equal(vector.GetProperty("setAArg").GetInt32(), setAArg);
				Assert.Equal(vector.GetProperty("setBThis").GetBoolean(), setBThis == effectAddress);
				Assert.Equal(vector.GetProperty("setBArg").GetInt32(), setBArg);
				Assert.Equal(vector.GetProperty("setBFlag").GetInt32(), setBFlag);
				Assert.Equal(vector.GetProperty("stepOrder").EnumerateArray().Select(e => e.GetInt32()).ToArray(), stepOrder);
				Assert.Equal(vector.GetProperty("stepArg").GetInt32(), stepArg);
				Assert.Equal(vector.GetProperty("effect").GetUInt32(), effectCell[0]);
				Assert.Equal(vector.GetProperty("mode").GetInt32(), modeCell[0]);
				if (owner is not null)
					Assert.Equal(vector.GetProperty("ownerFlags").GetInt32(), BitConverter.ToUInt16(owner, 0x1C));
			}
			else
			{
				var specs = layouts[vector.GetProperty("layout").GetString()!];
				int start = vector.GetProperty("start").GetInt32();
				var entities = new byte[]?[start + specs.Length];
				for (int k = 0; k < specs.Length; k++)
				{
					if (specs[k] is not { } spec)
						continue;
					byte[] entity = new byte[0x400];
					BitConverter.GetBytes((ushort)spec.Word).CopyTo(entity, 0x1C);
					BitConverter.GetBytes(spec.D4).CopyTo(entity, 0xD4);
					BitConverter.GetBytes(spec.X398).CopyTo(entity, 0x398);
					BitConverter.GetBytes(spec.X3B4).CopyTo(entity, 0x3B4);
					entities[start + k] = entity;
				}
				byte[] range = new byte[8];
				BitConverter.GetBytes(start).CopyTo(range, 0);
				BitConverter.GetBytes(specs.Length).CopyTo(range, 4);
				int selectCount = 0, notifyCount = 0, selectHandle = 0, selectArg = 0, notifyHandle = 0;
				SlotRequests.SelectHandleForId(BitConverter.GetBytes(vector.GetProperty("id").GetInt32()), BitConverter.GetBytes(vector.GetProperty("arg").GetInt32()), range, entities,
					BitConverter.GetBytes(vector.GetProperty("mode").GetInt32()),
					(handle, arg) => { selectCount++; selectHandle = handle; selectArg = arg; },
					handle => { notifyCount++; notifyHandle = handle; });
				Assert.Equal(vector.GetProperty("selectCount").GetInt32(), selectCount);
				Assert.Equal(vector.GetProperty("notifyCount").GetInt32(), notifyCount);
				Assert.Equal(vector.GetProperty("selectHandle").GetInt32(), selectHandle);
				Assert.Equal(vector.GetProperty("selectArg").GetInt32(), selectArg);
				Assert.Equal(vector.GetProperty("notifyHandle").GetInt32(), notifyHandle);
			}
		}
	}

	[Fact]
	public void TableAreaEffectAndArgumentPush_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B8834_family.json");
		Assert.Equal(9, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B8834)
			{
				int[] cellValues = vector.GetProperty("cells").EnumerateArray().Select(e => e.GetInt32()).ToArray();
				uint prior = vector.GetProperty("prior").GetUInt32();
				uint[] effectCell = [prior];
				const uint effectAddress = 0x4012E000;
				uint released = 0, effectDuringCreate = 0, setAThis = 0, setBThis = 0, setCThis = 0;
				int tableIndex = 0, setAArg = 0, setBArg = 0, setBFlag = 0, setCArg = 0;
				byte[] createBytes = new byte[16];
				SlotRequests.SpawnTableAreaEffect(MemoryMarshal.AsBytes(cellValues.AsSpan()).ToArray(), effectCell,
					effect => released = effect,
					(origin, extent, index) =>
					{
						MemoryMarshal.AsBytes(origin.AsSpan()).CopyTo(createBytes);
						MemoryMarshal.AsBytes(extent.AsSpan()).CopyTo(createBytes.AsSpan(8));
						tableIndex = index;
						effectDuringCreate = effectCell[0];
						return effectAddress;
					},
					(effect, value) => { setAThis = effect; setAArg = value; },
					(effect, value, flag) => { setBThis = effect; setBArg = value; setBFlag = flag; },
					(effect, value) => { setCThis = effect; setCArg = value; });
				Assert.Equal(vector.GetProperty("released").GetBoolean(), released == prior && prior != 0);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("createHex").GetString()!), createBytes);
				Assert.Equal(vector.GetProperty("createTableOffset").GetUInt32(), unchecked((uint)tableIndex * 4));
				Assert.Equal(vector.GetProperty("effectDuringCreate").GetUInt32(), effectDuringCreate);
				Assert.Equal(vector.GetProperty("setAThis").GetBoolean(), setAThis == effectAddress);
				Assert.Equal(vector.GetProperty("setAArg").GetInt32(), setAArg);
				Assert.Equal(vector.GetProperty("setBThis").GetBoolean(), setBThis == effectAddress);
				Assert.Equal(vector.GetProperty("setBArg").GetInt32(), setBArg);
				Assert.Equal(vector.GetProperty("setBFlag").GetInt32(), setBFlag);
				Assert.Equal(vector.GetProperty("setCThis").GetBoolean(), setCThis == effectAddress);
				Assert.Equal(vector.GetProperty("setCArg").GetInt32(), setCArg);
				Assert.Equal(vector.GetProperty("effect").GetUInt32(), effectCell[0]);
			}
			else if (entry == 0x006B8BD4)
			{
				int[] table = new int[256];
				int checkWord = 0, checkExtra = 0;
				int answer = vector.GetProperty("answer").GetInt32();
				int[] cellValues = [vector.GetProperty("index").GetInt32(), vector.GetProperty("word").GetInt32(), vector.GetProperty("extra").GetInt32()];
				SlotRequests.StoreCheckResult(MemoryMarshal.AsBytes(cellValues.AsSpan()).ToArray(), table, (word, extra) => { checkWord = word; checkExtra = extra; return answer; });
				Assert.Equal(vector.GetProperty("checkWord").GetInt32(), checkWord);
				Assert.Equal(vector.GetProperty("checkExtra").GetInt32(), checkExtra);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("tableHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
			}
			else
			{
				uint tableBase = vector.GetProperty("base").GetUInt32();
				int arg = vector.GetProperty("arg").GetInt32();
				int[] countCell = [vector.GetProperty("count").GetInt32()];
				uint[] cells = new uint[8];
				if (entry == 0x006B8B48)
					SlotRequests.PushTableCellAddress((byte)arg, tableBase, countCell, cells);
				else
					SlotRequests.PushWordTableAddress((ushort)arg, tableBase, countCell, cells);
				Assert.Equal(vector.GetProperty("countAfter").GetInt32(), countCell[0]);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("cellsHex").GetString()!), MemoryMarshal.AsBytes(cells.AsSpan()).ToArray());
			}
		}
	}

	[Fact]
	public void RecordCopyAndPreset_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B8C44_family.json");
		Assert.Equal(11, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B8C44)
			{
				int[] table = new int[320];
				int fillArg = -1;
				SlotRequests.CopyRecordToTable(BitConverter.GetBytes(vector.GetProperty("word").GetInt32()), BitConverter.GetBytes(vector.GetProperty("index").GetInt32()), table,
					(word, record) =>
					{
						fillArg = word;
						for (int k = 0; k < 15; k++)
							record[k] = (k * 0x01010101 + 0x10203) * (k % 3 == 0 ? -1 : 1);
					});
				Assert.Equal(vector.GetProperty("fillArg").GetInt32(), fillArg);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("tableHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
			}
			else if (entry == 0x006B8D48)
			{
				int[] table = new int[256];
				byte[] objectPage = new byte[0x10];
				byte[] pattern = Convert.FromHexString(vector.GetProperty("patternHex").GetString()!);
				bool found = vector.GetProperty("found").GetBoolean();
				int answer = vector.GetProperty("answer").GetInt32();
				int lookupArg = 0;
				byte[] queried = new byte[20];
				SlotRequests.StoreDescriptorState(BitConverter.GetBytes(0x00080004), BitConverter.GetBytes(vector.GetProperty("index").GetInt32()), table,
					id => { lookupArg = id; return found ? objectPage : null; },
					(obj, buffer) => { Assert.Same(objectPage, obj); pattern.CopyTo(buffer, 0); },
					buffer => { buffer.CopyTo(queried, 0); return answer; });
				Assert.Equal(vector.GetProperty("lookupArg").GetInt32(), lookupArg);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("queriedHex").GetString()!), queried);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("tableHex").GetString()!), MemoryMarshal.AsBytes(table.AsSpan()).ToArray());
			}
			else
			{
				byte[] state = Enumerable.Repeat((byte)0xEE, 0x24).ToArray();
				SlotRequests.SelectPresetEntry(BitConverter.GetBytes(vector.GetProperty("selection").GetUInt32()), state);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("stateHex").GetString()!), state);
			}
		}
	}

	[Fact]
	public void CellRecordSubmit_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B8EEC_family.json");
		Assert.Equal(6, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			uint[] cellValues = vector.GetProperty("cells").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			byte[] cells = MemoryMarshal.AsBytes(cellValues.AsSpan()).ToArray();
			byte[] targetIdCell = BitConverter.GetBytes(vector.GetProperty("target").GetUInt32());
			byte[] saved = Enumerable.Repeat((byte)0xEE, 8).ToArray();
			byte[]? submitted = null;
			Action<byte[]> submit = record => submitted = record;
			if (entry == 0x006B8EEC)
				SlotRequests.SubmitWideCellRecord(cells, targetIdCell, saved, submit);
			else if (entry == 0x006B8FA4)
				SlotRequests.SubmitShortCellRecord(cells, targetIdCell, submit);
			else
				SlotRequests.SubmitItemPairRecord(cells, targetIdCell, submit);
			Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted is not null);
			byte[] expected = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			Assert.NotNull(submitted);
			Assert.Equal(expected.Length, submitted.Length);
			if (entry == 0x006B9018)
				expected[1] = submitted[1];
			Assert.Equal(expected, submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("savedHex").GetString()!), saved);
		}
	}

	[Fact]
	public void ShortRecordAndSlotStatus_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B90B8_family.json");
		Assert.Equal(7, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] targetIdCell = BitConverter.GetBytes(vector.GetProperty("target").GetUInt32());
			byte[]? submitted = null;
			Action<byte[]> submit = record => submitted = record;
			byte[] expected = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			if (entry == 0x006B915C)
			{
				bool slotFound = vector.GetProperty("slotFound").GetBoolean();
				byte[] slot = new byte[0x50];
				BitConverter.GetBytes(-1234567).CopyTo(slot, 0x38);
				BitConverter.GetBytes(0xCAFEBABE).CopyTo(slot, 0x40);
				byte[] pending = Enumerable.Repeat((byte)0xEE, 0x18).ToArray();
				int slotArg = 0, word = (int)vector.GetProperty("word").GetUInt32();
				bool queryOnSlot = false;
				SlotRequests.SubmitSlotStatusRecord(BitConverter.GetBytes(vector.GetProperty("cell").GetInt32()), targetIdCell, BitConverter.GetBytes(vector.GetProperty("mode").GetUInt32()), pending,
					id => { slotArg = id; return slotFound ? slot : null; },
					s => { queryOnSlot = ReferenceEquals(s, slot); return word; },
					submit);
				Assert.Equal(vector.GetProperty("slotArg").GetUInt32(), unchecked((uint)slotArg));
				Assert.Equal(vector.GetProperty("queryOnSlot").GetBoolean(), queryOnSlot);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("pendingHex").GetString()!), pending);
				Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted is not null);
				if (submitted is not null)
					Assert.Equal(expected, submitted);
				continue;
			}
			uint[] cellValues = vector.GetProperty("cells").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			byte[] cells = MemoryMarshal.AsBytes(cellValues.AsSpan()).ToArray();
			if (entry == 0x006B90B8)
				SlotRequests.SubmitByteWordRecord(cells, targetIdCell, submit);
			else
				SlotRequests.SubmitTripleByteRecord(cells, targetIdCell, submit);
			Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted is not null);
			Assert.NotNull(submitted);
			Assert.Equal(12, submitted.Length);
			int compared = entry == 0x006B90B8 ? 10 : 12;
			Assert.Equal(expected.AsSpan(0, compared).ToArray(), submitted.AsSpan(0, compared).ToArray());
		}
	}

	[Fact]
	public void FlaggedRecord_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B920C_family.json");
		Assert.Equal(8, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B93C4)
			{
				int[] selection = [unchecked((int)0xEEEEEEEE)];
				SlotRequests.StoreSelectionGlobal(BitConverter.GetBytes(vector.GetProperty("value").GetInt32()), selection);
				Assert.Equal(vector.GetProperty("stored").GetInt32(), selection[0]);
				continue;
			}
			uint[] cellValues = vector.GetProperty("cells").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			byte[] cells = MemoryMarshal.AsBytes(cellValues.AsSpan()).ToArray();
			byte[] targetIdCell = BitConverter.GetBytes(vector.GetProperty("target").GetUInt32());
			byte[]? submitted = null;
			Action<byte[]> submit = record => submitted = record;
			if (entry == 0x006B920C)
				SlotRequests.SubmitCellPairRecord(cells, targetIdCell, submit);
			else if (entry == 0x006B9294)
				SlotRequests.SubmitClearedFlagRecord(cells, targetIdCell, submit);
			else
				SlotRequests.SubmitSetFlagRecord(cells, targetIdCell, submit);
			Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted is not null);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
		}
	}

	[Fact]
	public void SlotModeRecordAndTextAppend_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B941C_family.json");
		Assert.Equal(12, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B941C)
			{
				bool slotFound = vector.GetProperty("slotFound").GetBoolean();
				byte[] slot = new byte[0x10];
				int[] cellValues = vector.GetProperty("cells").EnumerateArray().Select(e => e.GetInt32()).ToArray();
				int slotArg = 0, word = (int)vector.GetProperty("word").GetUInt32();
				bool queryOnSlot = false;
				byte[]? submitted = null;
				SlotRequests.SubmitSlotModeRecord(MemoryMarshal.AsBytes(cellValues.AsSpan()).ToArray(), BitConverter.GetBytes(vector.GetProperty("target").GetUInt32()), BitConverter.GetBytes(vector.GetProperty("mode").GetUInt32()),
					id => { slotArg = id; return slotFound ? slot : null; },
					s => { queryOnSlot = ReferenceEquals(s, slot); return word; },
					record => submitted = record);
				Assert.Equal(vector.GetProperty("slotArg").GetInt32(), slotArg);
				Assert.Equal(vector.GetProperty("queryOnSlot").GetBoolean(), queryOnSlot);
				Assert.Equal(vector.GetProperty("submitted").GetBoolean(), submitted is not null);
				if (submitted is not null)
					Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
				continue;
			}
			byte[] buffer = Enumerable.Repeat((byte)0xEE, 0x100).ToArray();
			int[] cursor = [6];
			byte[] targetIdCell = BitConverter.GetBytes(0x00020001);
			byte[] expected = Convert.FromHexString(vector.GetProperty("bufferHex").GetString()!);
			switch (entry)
			{
				case 0x006B94CC:
					ScriptTextCommands.AppendText(vector.GetProperty("text").GetString()!, buffer, cursor);
					break;
				case 0x006B94A0:
				{
					bool slotFound = vector.GetProperty("slotFound").GetBoolean();
					byte[] slot = new byte[0x10];
					int slotArg = 0;
					bool nameOnSlot = false;
					string name = vector.GetProperty("name").GetString()!;
					ScriptTextCommands.AppendTargetName(targetIdCell, buffer, cursor, id => { slotArg = id; return slotFound ? slot : null; }, s => { nameOnSlot = ReferenceEquals(s, slot); return name; });
					Assert.Equal(vector.GetProperty("slotArg").GetInt32(), slotArg);
					Assert.Equal(vector.GetProperty("nameOnSlot").GetBoolean(), nameOnSlot);
					break;
				}
				case 0x006B94F4:
				{
					bool slotFound = vector.GetProperty("slotFound").GetBoolean();
					byte[] slot = new byte[0x980];
					BitConverter.GetBytes(0xA0).CopyTo(slot, 0x964);
					int slotArg = 0, jobArg = 0;
					string job = vector.GetProperty("job").GetString()!;
					ScriptTextCommands.AppendTargetJob(targetIdCell, buffer, cursor, id => { slotArg = id; return slotFound ? slot : null; }, flags => { jobArg = flags; return job; });
					Assert.Equal(vector.GetProperty("slotArg").GetInt32(), slotArg);
					Assert.Equal(vector.GetProperty("jobArg").GetInt32(), jobArg);
					break;
				}
				case 0x006B9524:
				{
					// The fixture's swprintf is a stub that records its arguments and writes five 'Z's.
					Assert.Equal(0x009699E8, vector.GetProperty("formatAddress").GetInt32());
					Assert.Equal("%02d:%02d", vector.GetProperty("formatText").GetString());
					int[] args = vector.GetProperty("formatArgs").EnumerateArray().Select(e => e.GetInt32()).ToArray();
					string formatted = $"{args[0]:D2}:{args[1]:D2}";
					Encoding.Unicode.GetBytes(formatted).CopyTo(expected, 6);
					ScriptTextCommands.AppendFixedClock(buffer, cursor);
					break;
				}
				default:
				{
					// The fixture's swprintf is a stub that writes 64 characters unterminated; the machine cuts them to 63.
					Assert.Equal(0x0092C4F8, vector.GetProperty("formatAddress").GetInt32());
					Assert.Equal("%s %s", vector.GetProperty("formatText").GetString());
					Assert.Equal([0x00A95A8C, 0], vector.GetProperty("formatArgs").EnumerateArray().Select(e => e.GetInt32()).ToArray());
					Assert.Equal(126, vector.GetProperty("cursorAdvance").GetInt32());
					string prefix = vector.GetProperty("prefix").GetString()!, suffix = vector.GetProperty("suffix").GetString()!;
					ScriptTextCommands.AppendPrefixedText(prefix, buffer, cursor, () => suffix);
					string text = prefix + " " + suffix;
					Assert.Equal(text, Encoding.Unicode.GetString(buffer, 6, cursor[0] - 6));
					byte[] longBuffer = new byte[0x100];
					int[] longCursor = [6];
					ScriptTextCommands.AppendPrefixedText(new string('Z', 32), longBuffer, longCursor, () => new string('Z', 31));
					Assert.Equal(6 + 126, longCursor[0]);
					Assert.Equal(new string('Z', 32) + " " + new string('Z', 30), Encoding.Unicode.GetString(longBuffer, 6, 126));
					continue;
				}
			}
			Assert.Equal(vector.GetProperty("cursorAdvance").GetInt32(), cursor[0] - 6);
			Assert.Equal(expected, buffer);
		}
	}

	[Fact]
	public void TextSourceCommands_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B9590_family.json");
		Assert.Equal(15, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006B96A4)
			{
				int firstArg = 0, secondTarget = 0, secondArg = 0, order = 0, firstOrder = 0, secondOrder = 0;
				SlotRequests.NotifyTargetValue(vector.GetProperty("arg").GetInt32(), BitConverter.GetBytes(vector.GetProperty("target").GetUInt32()),
					value => { firstArg = value; firstOrder = ++order; },
					(target, value) => { secondTarget = target; secondArg = value; secondOrder = ++order; });
				Assert.Equal(vector.GetProperty("firstArg").GetInt32(), firstArg);
				Assert.Equal(vector.GetProperty("secondTarget").GetInt32(), secondTarget);
				Assert.Equal(vector.GetProperty("secondArg").GetInt32(), secondArg);
				Assert.Equal(vector.GetProperty("firstBeforeSecond").GetBoolean(), firstOrder < secondOrder);
				continue;
			}
			byte[] buffer = Enumerable.Repeat((byte)0xEE, 0x100).ToArray();
			int[] cursor = [6];
			switch (entry)
			{
				case 0x006B9590:
					Assert.Equal(0x0092C4CC, vector.GetProperty("formatAddress").GetInt32());
					Assert.Equal("%s", vector.GetProperty("formatText").GetString());
					ScriptTextCommands.AppendChallengeTitle(buffer, cursor, () => vector.GetProperty("title").GetString()!);
					break;
				case 0x006B95C8:
				{
					byte[] pending = new byte[0x18];
					Assert.Equal(0x00A95598, vector.GetProperty("describeThis").GetInt32());
					ScriptTextCommands.AppendPendingItemName(pending, buffer, cursor, item => { Assert.Same(pending, item); return vector.GetProperty("name").GetString()!; });
					break;
				}
				case 0x006B95F8:
					ScriptTextCommands.AppendStoredText(vector.GetProperty("text").GetString()!, buffer, cursor);
					break;
				case 0x006B9608:
					ScriptTextCommands.AppendStoredAltText(vector.GetProperty("text").GetString()!, buffer, cursor);
					break;
				case 0x006B9618:
				{
					byte[] record = new byte[0x2900];
					Encoding.Unicode.GetBytes(vector.GetProperty("text").GetString()!).CopyTo(record, 0x2880);
					bool found = vector.GetProperty("found").GetBoolean();
					ScriptTextCommands.AppendSystemName(buffer, cursor, arg => { Assert.Equal(0xFFFF, arg); return found ? record : null; });
					break;
				}
				case 0x006B9640:
					ScriptTextCommands.AppendTextOrError(vector.GetProperty("text").GetString()!, buffer, cursor);
					break;
				default:
					ScriptTextCommands.AppendPointedTextOrError(vector.GetProperty("text").GetString()!, buffer, cursor);
					break;
			}
			Assert.Equal(vector.GetProperty("cursorAdvance").GetInt32(), cursor[0] - 6);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("bufferHex").GetString()!), buffer);
		}
	}

	[Fact]
	public void GlobalStoresAndRangeFlags_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B96C4_family.json");
		Assert.Equal(28, vectors.Length);
		static byte[] Hex(JsonElement vector, string name) => Convert.FromHexString(vector.GetProperty(name).GetString()!);
		static byte[] Bytes<T>(T[] values) where T : unmanaged => MemoryMarshal.AsBytes(values.AsSpan()).ToArray();
		foreach (JsonElement vector in vectors)
		{
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006B96C4:
				{
					float[] scales = new float[3];
					SlotRequests.StoreDefaultScales(scales);
					Assert.Equal(Hex(vector, "regionA9558C"), Bytes(scales));
					break;
				}
				case 0x006B96E4:
				{
					int[] buffer = [0], cursor = [0];
					SlotRequests.StoreTextTarget(vector.GetProperty("first").GetInt32(), vector.GetProperty("second").GetInt32(), buffer, cursor);
					Assert.Equal(Hex(vector, "regionA9550C"), Bytes([buffer[0], cursor[0]]));
					break;
				}
				case 0x006B96F8:
				{
					byte[] cells = Bytes(vector.GetProperty("cells").EnumerateArray().Select(c => c.GetUInt32()).ToArray());
					byte[] first = [0xEE, 0xEE, 0xEE, 0xEE], second = [0xEE, 0xEE, 0xEE, 0xEE], third = [0xEE, 0xEE, 0xEE, 0xEE];
					SlotRequests.StoreCellWords(cells, first, second, third);
					Assert.Equal(Hex(vector, "regionA95588"), first);
					Assert.Equal(Hex(vector, "regionA954FC"), second.Concat(third).ToArray());
					break;
				}
				case 0x006B9870:
				case 0x006B987C:
				{
					int[] flag = [unchecked((int)0xEEEEEEEE)];
					if (vector.GetProperty("entry").GetInt32() == 0x006B9870)
						SlotRequests.ClearScriptFlag(flag);
					else
						SlotRequests.SetScriptFlag(flag);
					Assert.Equal(Hex(vector, "region9C6094"), Bytes(flag));
					break;
				}
				case 0x006B98E4:
				{
					uint[] state = Enumerable.Repeat(0xEEEEEEEEu, 12).ToArray();
					SlotRequests.ClearTextState(state);
					Assert.Equal(Hex(vector, "regionA95514"), Bytes(state));
					break;
				}
				case 0x006B990C:
				{
					int[] handle = [0];
					SlotRequests.ResetPrimaryHandle(handle);
					Assert.Equal(Hex(vector, "regionA95F70"), Bytes(handle));
					break;
				}
				case 0x006B9924:
				{
					int[] handle = [0];
					SlotRequests.ResetSecondaryHandle(handle);
					Assert.Equal(Hex(vector, "regionA95F64"), Bytes(handle));
					break;
				}
				case 0x006B9BC0:
				{
					int[] dataState = [-1], binState = [-1];
					byte[] dataName = Enumerable.Repeat((byte)0xEE, 32).ToArray(), binName = Enumerable.Repeat((byte)0xEE, 32).ToArray();
					SlotRequests.ClearFileNames(binState, dataState, binName, dataName);
					Assert.Equal(Hex(vector, "regionA955E0"), Bytes(dataState).Concat(dataName).Concat(binName).Concat(Bytes(binState)).ToArray());
					break;
				}
				case 0x006B9720:
				{
					int[] table = MemoryMarshal.Cast<byte, int>(Hex(vector, "tableBeforeHex")).ToArray();
					JsonElement[] positions = vector.GetProperty("positions").EnumerateArray().ToArray();
					SlotRequests.FlagSlotsInRange((byte)vector.GetProperty("origin").GetInt32(), (byte)vector.GetProperty("firstFlag").GetInt32(), table, index =>
					{
						if (positions[index].ValueKind == JsonValueKind.Null)
						{
							return null;
						}
						byte[] slot = new byte[0x100];
						BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x38), positions[index][0].GetInt32());
						BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x3C), 777f);
						BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x40), positions[index][1].GetInt32());
						return slot;
					});
					Assert.Equal(Hex(vector, "tableHex"), Bytes(table));
					break;
				}
				case 0x006B993C:
				{
					byte[] slot = new byte[0x10];
					int slotArg = 0, order = 0, firstOrder = 0, secondOrder = 0;
					bool found = vector.GetProperty("found").GetBoolean();
					SlotRequests.RefreshTargetSlot(BitConverter.GetBytes(vector.GetProperty("target").GetUInt32()), id => { slotArg = id; return found ? slot : null; },
						s => { Assert.Same(slot, s); firstOrder = ++order; }, s => { Assert.Same(slot, s); secondOrder = ++order; });
					Assert.Equal(vector.GetProperty("slotArg").GetUInt32(), unchecked((uint)slotArg));
					Assert.Equal(vector.GetProperty("firstOrder").GetInt32(), firstOrder);
					Assert.Equal(vector.GetProperty("secondOrder").GetInt32(), secondOrder);
					break;
				}
				case 0x006B9A54:
				{
					byte[] binName = new byte[32], dataName = new byte[32];
					var calls = new List<(int Destination, string Source, string Suffix)>();
					string name = vector.GetProperty("name").GetString()!;
					SlotRequests.BuildLanguageFileNames(vector.GetProperty("language").GetInt32(), name, binName, dataName,
						(dst, src, suffix) => calls.Add((ReferenceEquals(dst, binName) ? 0x00A95604 : ReferenceEquals(dst, dataName) ? 0x00A955E4 : 0, src, suffix)));
					JsonElement[] expected = vector.GetProperty("calls").EnumerateArray().ToArray();
					Assert.Equal(expected.Length, calls.Count);
					for (int i = 0; i < expected.Length; i++)
					{
						Assert.Equal(expected[i].GetProperty("destination").GetInt32(), calls[i].Destination);
						Assert.True(expected[i].GetProperty("sourceIsName").GetBoolean());
						Assert.Same(name, calls[i].Source);
						Assert.Equal(expected[i].GetProperty("suffix").GetString(), calls[i].Suffix);
					}
					break;
				}
				default:
				{
					byte[]? record = null;
					int first = vector.GetProperty("first").GetInt32(), second = vector.GetProperty("second").GetInt32(), third = vector.GetProperty("third").GetInt32();
					if (vector.GetProperty("entry").GetInt32() == 0x006B9B44)
						SlotRequests.SubmitStoredNoticeRecord(first, second, BitConverter.GetBytes(third), r => record = r);
					else
						SlotRequests.SubmitNoticeRecord(first, second, third, r => record = r);
					Assert.Equal(vector.GetProperty("submitted").GetBoolean(), record is not null);
					byte[] expectedRecord = Hex(vector, "recordHex");
					Assert.Equal(expectedRecord[0..2], record![0..2]);
					Assert.Equal(expectedRecord[4..], record[4..]);
					break;
				}
			}
		}
	}

	[Fact]
	public void QuestFileLoad_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B9C0C_family.json");
		Assert.Equal(16, vectors.Length);
		static void SetCounters(uint[] counters, uint ident)
		{
			counters[0] = 0x00010000 + ident * 0x111;
			counters[1] = 0xFFFF8000 + ident;
			counters[2] = 0x100 * ident + 7;
			counters[3] = ident * 3 + 1;
		}
		static string Sha(byte[] data) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data)).ToLowerInvariant();
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006BA3E8)
			{
				uint[] flags = Enumerable.Repeat(0xEEEEEEEEu, 10).ToArray();
				QuestFileLoader.ClearChunkFlags(flags);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("regionA95628").GetString()!), MemoryMarshal.AsBytes(flags.AsSpan()).ToArray());
				continue;
			}
			var calls = new List<(uint Id, uint Arg)>();
			uint[][] expectedCalls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			if (entry == 0x006B9C0C)
			{
				uint[] counters = [0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE], stageCounts = [0xEEEEEEEE, 0xEEEEEEEE];
				uint prepared = vector.GetProperty("preparedBuffer").GetUInt32();
				QuestFileLoader.LoadQuestData(vector.GetProperty("mode").GetInt32(), vector.GetProperty("storedBuffer").GetUInt32(), counters, stageCounts,
					() => { calls.Add((1, 0x00A955E4)); SetCounters(counters, 1); },
					buffer => { calls.Add((2, buffer)); SetCounters(counters, 2); },
					() => { calls.Add((3, 3)); return prepared; },
					buffer => { calls.Add((4, buffer)); SetCounters(counters, 4); },
					() => { calls.Add((5, 0x00A955E4)); SetCounters(counters, 5); },
					value => calls.Add((6, (uint)value)), value => calls.Add((7, (uint)value)),
					() => calls.Add((8, 0)), () => calls.Add((9, 0)));
				Assert.Equal(vector.GetProperty("counters").EnumerateArray().Select(c => c.GetUInt32()), counters);
				Assert.Equal(vector.GetProperty("stageCounts").EnumerateArray().Select(c => c.GetUInt32()), stageCounts);
			}
			else
			{
				byte[] objectTable = Enumerable.Repeat((byte)0xEE, 0x2E90).ToArray(), enemyTable = Enumerable.Repeat((byte)0xEE, 0x87E0).ToArray();
				uint[] bufferCell = [0xEEEEEEEE];
				ushort[] readyCell = [0xEEEE];
				uint readBuffer = 0;
				if (entry == 0x006B9FC8)
				{
					QuestFileLoader.LoadBinBuffer(vector.GetProperty("buffer").GetUInt32(), bufferCell, () => calls.Add((5, bufferCell[0])), objectTable, enemyTable, readyCell);
				}
				else
				{
					string name = vector.GetProperty("name").GetString()!;
					uint nameAddress = vector.GetProperty("nameAddress").GetUInt32();
					int size = vector.GetProperty("size").GetInt32();
					uint buffer = vector.GetProperty("buffer").GetUInt32();
					Func<string, int> fileSize = n => { Assert.Same(name, n); calls.Add((1, nameAddress)); return size; };
					Func<int, uint> allocate = s => { calls.Add((2, (uint)s)); return buffer; };
					Action<string, uint> read = (n, b) => { Assert.Same(name, n); calls.Add((3, nameAddress)); readBuffer = b; };
					Action<uint> free = b => calls.Add((6, b));
					if (entry == 0x006B9CC4)
						QuestFileLoader.LoadDatFile(name, fileSize, allocate, read, b => calls.Add((4, b)), free);
					else
						QuestFileLoader.LoadBinFile(name, fileSize, allocate, read, bufferCell, () => calls.Add((5, bufferCell[0])), objectTable, enemyTable, readyCell, free);
					Assert.Equal(vector.GetProperty("readBuffer").GetUInt32(), readBuffer);
				}
				byte[] ready = [(byte)readyCell[0], (byte)(readyCell[0] >> 8), 0xEE, 0xEE];
				Assert.Equal(vector.GetProperty("bufferCell").GetString(), Convert.ToHexString(BitConverter.GetBytes(bufferCell[0])).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("readyCell").GetString(), Convert.ToHexString(ready).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("objectTableSha256").GetString(), Sha(objectTable));
				Assert.Equal(vector.GetProperty("enemyTableSha256").GetString(), Sha(enemyTable));
			}
			Assert.Equal(expectedCalls.Length, calls.Count);
			for (int i = 0; i < calls.Count; i++)
			{
				Assert.Equal(expectedCalls[i][0], calls[i].Id);
				if (calls[i].Id != 3 || entry != 0x006B9C0C)
					Assert.Equal(expectedCalls[i][1], calls[i].Arg);
			}
		}
	}

	private sealed class LoggingBinSink(int bufferAddress, Dictionary<int, (int Result, int[] Words)> archive, int contextBase) : IQuestBinSink
	{
		public List<int[]> Calls { get; } = [];

		public void Reserve(int bytes) => Calls.Add([1, bytes]);

		public int ReadArchive(int floor, int[] info)
		{
			Calls.Add([2, floor]);
			if (!archive.TryGetValue(floor, out var entry))
				return 0;
			entry.Words.CopyTo(info, 0);
			return entry.Result;
		}

		public void LoadArchiveObjects(int floor, int first, int second, int third) => Calls.Add([3, floor, first, second, third]);

		public void LoadArchiveEnemies(int floor, int first, int second, int third) => Calls.Add([4, floor, first, second, third]);

		public void LoadArchiveEvents(int floor, int first, int second, int third) => Calls.Add([5, floor, first, second, third]);

		public int FloorContext(int floor)
		{
			Calls.Add([6, floor]);
			return contextBase + floor;
		}

		public void SetObjects(int dataOffset, int count, int context) => Calls.Add([7, bufferAddress + dataOffset, count, context]);

		public void PlaceObjects(int floor, int dataOffset, int size) => Calls.Add([8, floor, bufferAddress + dataOffset, size]);

		public void SetEnemies(int dataOffset, int count, int context) => Calls.Add([9, bufferAddress + dataOffset, count, context]);

		public void PlaceEnemies(int floor, int dataOffset, int size) => Calls.Add([10, floor, bufferAddress + dataOffset, size]);

		public void LoadEvents(int floor, int dataOffset, int size) => Calls.Add([11, floor, bufferAddress + dataOffset, size]);

		public void FinishFirst() => Calls.Add([12]);

		public void FinishSecond() => Calls.Add([13]);

		public void FinishThird() => Calls.Add([14]);
	}

	[Fact]
	public void QuestBinParse_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BA080_family.json");
		Assert.Equal(3, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			var archive = vector.GetProperty("archive").EnumerateObject().ToDictionary(p => int.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture),
				p => (p.Value[0].GetInt32(), p.Value[1].EnumerateArray().Select(x => x.GetInt32()).ToArray()));
			var sink = new LoggingBinSink(vector.GetProperty("bufferAddress").GetInt32(), archive, vector.GetProperty("contextBase").GetInt32());
			byte[]? buffer = vector.GetProperty("hasBuffer").GetBoolean() ? Convert.FromHexString(vector.GetProperty("imageHex").GetString()!) : null;
			short[] flags = vector.GetProperty("flags").EnumerateArray().Select(x => (short)x.GetInt32()).ToArray();
			QuestFileLoader.ParseBin(buffer, flags, sink);
			int[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToArray();
			Assert.Equal(expected.Length, sink.Calls.Count);
			for (int i = 0; i < expected.Length; i++)
			{
				int[] actual = sink.Calls[i];
				Assert.Equal(expected[i][..actual.Length], actual);
			}
			if (buffer is not null)
				Assert.Equal(Convert.FromHexString(vector.GetProperty("bufferAfterHex").GetString()!), buffer);
		}
	}

	[Fact]
	public void ChunkFlagDestructorAndRecordFlag_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BA40C_family.json");
		Assert.Equal(17, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x006BA40C)
			{
				short[] flags = Enumerable.Repeat(unchecked((short)0xEEEE), 20).ToArray();
				var calls = new List<int[]>();
				QuestFileLoader.SetChunkFlag(vector.GetProperty("kind").GetInt32(), vector.GetProperty("floor").GetInt32(), vector.GetProperty("arg").GetInt32(), flags,
					(a, b, c, d) => calls.Add([a, b, c, d]));
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()), calls);
				Assert.Equal(Convert.FromHexString(vector.GetProperty("flagsHex").GetString()!), MemoryMarshal.AsBytes(flags.AsSpan()).ToArray());
			}
			else if (entry == 0x006BA59C)
			{
				byte[]? record = vector.GetProperty("present").GetBoolean() ? Convert.FromHexString(vector.GetProperty("recordHex").GetString()!) : null;
				SlotRequests.SetRecordUpdateFlag(record);
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Convert.ToHexString(record ?? Convert.FromHexString(vector.GetProperty("recordHex").GetString()!)).ToLowerInvariant());
			}
			else
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] children = vector.GetProperty("children").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				byte[] instance = Enumerable.Repeat((byte)0xEE, 0x50).ToArray();
				BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x44), children[0]);
				BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x48), children[1]);
				var calls = new List<uint[]>();
				Action<uint, int> destroyChild = (child, flag) => calls.Add([1, child, (uint)flag]);
				Action<byte[]> destroyBase = o => { Assert.Same(instance, o); calls.Add([2, address, 0]); };
				if (entry == 0x006BA514)
					DualChildObject.Destroy(instance, destroyChild, destroyBase);
				else
					DualChildObject.DeletingDestroy(instance, vector.GetProperty("delete").GetInt32(), destroyChild, destroyBase,
						o => { Assert.Same(instance, o); calls.Add([3, 0, address]); });
				uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
				Assert.Equal(expected.Length, calls.Count);
				for (int i = 0; i < expected.Length; i++)
				{
					Assert.Equal(expected[i][0], calls[i][0]);
					Assert.Equal(expected[i][2], calls[i][2]);
					if (calls[i][0] != 3)
						Assert.Equal(expected[i][1], calls[i][1]);
				}
				Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
	}

	[Fact]
	public void DualChildConstruct_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BA5B4_family.json");
		Assert.Equal(4, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			uint[] children = [vector.GetProperty("firstChild").GetUInt32(), vector.GetProperty("secondChild").GetUInt32()];
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x98).ToArray();
			var calls = new List<uint[]>();
			int allocations = 0;
			DualChildObject.Construct(instance, vector.GetProperty("baseArg").GetUInt32(), vector.GetProperty("defaultWord").GetUInt32(),
				(o, arg) => { Assert.Same(instance, o); calls.Add([1, address, arg, 0]); },
				size => { calls.Add([2, 0, (uint)size, 0]); return children[allocations++]; },
				child => calls.Add([3, child, 0, 0]), (offset, n) => calls.Add([4, 0, address + (uint)offset, (uint)n]),
				child => calls.Add([5, child, 0, 0]), (offset, n) => calls.Add([6, 0, address + (uint)offset, (uint)n]));
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	[Fact]
	public void QuestFlags_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BAD94_family.json");
		Assert.Equal(157, vectors.Length);
		byte[] Pattern() => Enumerable.Range(0, 0x200).Select(i => (byte)((i * 37 + 11) & 0xFF)).ToArray();
		static int[][] Changed(byte[] before, byte[] after) =>
			Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).Select(i => new[] { i, (int)after[i] }).ToArray();
		static int[][] Expected(JsonElement vector) =>
			vector.GetProperty("changed").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToArray();
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			switch (entry)
			{
				case 0x006BAD94:
				{
					float[] scales = new float[3];
					SlotRequests.StoreQuestDefaultScales(scales);
					Assert.Equal(Convert.FromHexString(vector.GetProperty("regionA95654").GetString()!), MemoryMarshal.AsBytes(scales.AsSpan()).ToArray());
					break;
				}
				case 0x006BB0AC:
					SlotRequests.TraceQuestState();
					Assert.True(vector.GetProperty("scratchUnchanged").GetBoolean());
					break;
				case 0x006BB0C0:
				{
					byte[]? record = vector.GetProperty("present").GetBoolean() ? Convert.FromHexString(vector.GetProperty("recordHex").GetString()!) : null;
					SlotRequests.ClearRecordUpdateFlag(record);
					Assert.Equal(vector.GetProperty("recordAfterHex").GetString(),
						Convert.ToHexString(record ?? Convert.FromHexString(vector.GetProperty("recordHex").GetString()!)).ToLowerInvariant());
					break;
				}
				case 0x006BB0D8:
				{
					byte[] record = Enumerable.Repeat((byte)0xEE, 0x220).ToArray();
					bool found = vector.GetProperty("found").GetBoolean();
					int systemArg = -1;
					QuestFlags.SaveToSystemRecord(vector.GetProperty("arg").GetInt32(), Pattern(), id => { systemArg = id; return found ? record : null; });
					Assert.Equal(vector.GetProperty("systemArg").GetInt32(), systemArg);
					Assert.Equal(vector.GetProperty("recordAfterSha256").GetString(),
						Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(record)).ToLowerInvariant());
					break;
				}
				case 0x006BB130:
				case 0x006BB1D8:
				{
					byte[] flags = Pattern();
					int index = vector.GetProperty("index").GetInt32(), player = vector.GetProperty("player").GetInt32();
					if (entry == 0x006BB130)
						QuestFlags.SetLocal(index, player, flags);
					else
						QuestFlags.ClearLocal(index, player, flags);
					Assert.Equal(Expected(vector), Changed(Pattern(), flags));
					Assert.True(vector.GetProperty("guardsIntact").GetBoolean());
					break;
				}
				case 0x006BB254:
					Assert.Equal(vector.GetProperty("result").GetInt32(), QuestFlags.Get(vector.GetProperty("index").GetInt32(), vector.GetProperty("player").GetInt32(), Pattern()));
					break;
				default:
				{
					byte[] flags = Pattern();
					int sent = 0, sentFirst = 0, sentSecond = 0;
					int mode = vector.GetProperty("mode").GetInt32();
					Action<int, int> send = (a, b) => { sent++; sentFirst = a; sentSecond = b; };
					if (entry == 0x006BB100)
						QuestFlags.Set(vector.GetProperty("index").GetInt32(), vector.GetProperty("player").GetInt32(), flags, () => mode, send);
					else
						QuestFlags.Clear(vector.GetProperty("index").GetInt32(), vector.GetProperty("player").GetInt32(), flags, () => mode, send);
					Assert.Equal(vector.GetProperty("sent").GetInt32(), sent);
					Assert.Equal(vector.GetProperty("sentFirst").GetInt32(), sentFirst);
					Assert.Equal(vector.GetProperty("sentSecond").GetInt32(), sentSecond);
					Assert.Equal(Expected(vector), Changed(Pattern(), flags));
					break;
				}
			}
		}
	}

	[Fact]
	public void QuestFlagsForPlayer_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BB2DC_family.json");
		Assert.Equal(192, vectors.Length);
		static byte[] Pattern() => Enumerable.Range(0, 0x200).Select(i => (byte)((i * 37 + 11) & 0xFF)).ToArray();
		static int[][] Changed(byte[] after)
		{
			byte[] before = Pattern();
			return Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).Select(i => new[] { i, (int)after[i] }).ToArray();
		}
		static int[][] Expected(JsonElement vector) =>
			vector.GetProperty("changed").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToArray();
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] flags = Pattern();
			switch (entry)
			{
				case 0x006BB320:
				case 0x006BB318:
				case 0x006BB3D8:
				case 0x006BB3D0:
				{
					int player = vector.GetProperty("player").GetInt32(), index = vector.GetProperty("index").GetInt32();
					Action<int, int, byte[]> act = entry switch
					{
						0x006BB320 => QuestFlags.SetLocalForPlayer,
						0x006BB318 => QuestFlags.SetLocalForPlayerFromStack,
						0x006BB3D8 => QuestFlags.ClearLocalForPlayer,
						_ => QuestFlags.ClearLocalForPlayerFromStack,
					};
					act(player, index, flags);
					Assert.Equal(Expected(vector), Changed(flags));
					Assert.True(vector.GetProperty("guardsIntact").GetBoolean());
					break;
				}
				case 0x006BB450:
					Assert.Equal(vector.GetProperty("result").GetInt32(), QuestFlags.GetForPlayer(vector.GetProperty("player").GetInt32(), vector.GetProperty("index").GetInt32(), flags));
					break;
				case 0x006BB2DC:
				case 0x006BB394:
				{
					int mode = vector.GetProperty("mode").GetInt32(), sent = 0;
					int[] args = [0, 0, 0];
					Action<int, int, int> send = (a, b, c) => { sent++; args = [a, b, c]; };
					if (entry == 0x006BB2DC)
						QuestFlags.SetForPlayer(vector.GetProperty("player").GetInt32(), vector.GetProperty("index").GetInt32(), flags, () => mode, send);
					else
						QuestFlags.ClearForPlayer(vector.GetProperty("player").GetInt32(), vector.GetProperty("index").GetInt32(), flags, () => mode, send);
					Assert.Equal(vector.GetProperty("sent").GetInt32(), sent);
					Assert.Equal(vector.GetProperty("sentArgs").EnumerateArray().Select(x => x.GetInt32()), args);
					Assert.Equal(Expected(vector), Changed(flags));
					break;
				}
				case 0x006BB518:
				{
					int mode = vector.GetProperty("mode").GetInt32();
					var sends = new List<int[]>();
					QuestFlags.ResetListedFlags(vector.GetProperty("player").GetInt32(), flags, () => mode, (a, b) => sends.Add([a, b]));
					Assert.Equal(vector.GetProperty("sends").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()), sends);
					Assert.Equal(Expected(vector), Changed(flags));
					break;
				}
				case 0x006BB4D8:
				{
					byte[] record = Enumerable.Repeat((byte)0xEE, 0x220).ToArray();
					bool found = vector.GetProperty("found").GetBoolean(), refreshed = false, queried = false;
					int systemArg = 0;
					QuestFlags.SaveToDefaultSystemRecord(flags, () => vector.GetProperty("online").GetInt32(), vector.GetProperty("pending").GetInt32(), () => refreshed = true,
						id => { queried = true; systemArg = id; return found ? record : null; });
					Assert.Equal(vector.GetProperty("refreshed").GetBoolean(), refreshed);
					Assert.Equal(vector.GetProperty("systemQueried").GetBoolean(), queried);
					Assert.Equal(vector.GetProperty("systemArg").GetInt32(), systemArg);
					Assert.Equal(vector.GetProperty("recordAfterSha256").GetString(), Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(record)).ToLowerInvariant());
					break;
				}
				default:
				{
					QuestFlags.ClearAll(flags);
					byte[] region = Convert.FromHexString(vector.GetProperty("regionHex").GetString()!);
					Assert.Equal(region[4..0x204], flags);
					break;
				}
			}
		}
	}

	[Fact]
	public void QuestFlagsSync_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BB55C_family.json");
		Assert.Equal(12, vectors.Length);
		static byte[] Pattern(int multiplier, int add) => Enumerable.Range(0, 0x200).Select(i => (byte)((i * multiplier + add) & 0xFF)).ToArray();
		static int[][] Changed(byte[] after)
		{
			byte[] before = Pattern(37, 11);
			return Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).Select(i => new[] { i, (int)after[i] }).ToArray();
		}
		static int[][] Pairs(JsonElement array) => array.EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()).ToArray();
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] flags = Pattern(37, 11);
			if (entry == 0)
			{
				Assert.Equal(vector.GetProperty("table").EnumerateArray().Select(x => x.GetInt32()), QuestFlags.CopyIndexes);
				continue;
			}
			if (entry == 0x006BB55C)
			{
				byte[] source = vector.GetProperty("source").GetString() switch
				{
					"other" => Pattern(53, 7),
					"ones" => Enumerable.Repeat((byte)0xFF, 0x200).ToArray(),
					_ => new byte[0x200],
				};
				QuestFlags.CopyListedFlags(source, flags);
				Assert.Equal(Pairs(vector.GetProperty("changed")), Changed(flags));
				continue;
			}
			byte[] record = [.. Enumerable.Repeat((byte)0xEE, 0x18), .. Pattern(53, 7), .. Enumerable.Repeat((byte)0xEE, 8)];
			int online = vector.GetProperty("online").GetInt32(), id = vector.GetProperty("id").GetInt32(), idArg = 0, systemArg = 0;
			bool found = vector.GetProperty("found").GetBoolean(), idQueried = false, systemQueried = false;
			var sends = new List<int[]>();
			Func<int, int> getId = a => { idQueried = true; idArg = a; return id; };
			Func<int, byte[]?> getSystem = a => { systemQueried = true; systemArg = a; return found ? record : null; };
			if (entry == 0x006BB780)
			{
				QuestFlags.LoadFromSystemRecord(flags, () => online, getId, getSystem);
			}
			else
			{
				int mode = vector.GetProperty("mode").GetInt32();
				QuestFlags.ResetListedFlagsAndLoad(vector.GetProperty("player").GetInt32(), flags, () => mode, (a, b) => sends.Add([a, b]), () => online, getId, getSystem);
			}
			Assert.Equal(vector.GetProperty("idQueried").GetBoolean(), idQueried);
			Assert.Equal(vector.GetProperty("idArg").GetInt32(), idArg);
			Assert.Equal(vector.GetProperty("systemQueried").GetBoolean(), systemQueried);
			Assert.Equal(vector.GetProperty("systemArg").GetInt32(), systemArg);
			Assert.Equal(Pairs(vector.GetProperty("sends")), sends);
			Assert.Equal(Pairs(vector.GetProperty("changed")), Changed(flags));
		}
	}

	private sealed class LoggingHolderHost(uint objectAddress, byte[] handleRecord) : IResourceHolderHost
	{
		public List<uint[]> Calls { get; } = [];
		public uint[] Globals { get; } = [0x11111111, 0x22222222, 0x33333333];
		public void ReleaseHandle(uint handle) => Calls.Add([1, handle, 0]);
		public void DestroyBase(byte[] instance) => Calls.Add([2, objectAddress, 0]);
		public void Free(byte[] instance) => Calls.Add([3, 0, objectAddress]);
		public void Flush(int value) => Calls.Add([4, 0, (uint)value]);
		public void ReleaseSharedHandles() => Calls.Add([5, 0, 0]);
		public void ResetIdleState() => Calls.Add([6, 0, 0]);
		public void FreeBuffer(uint buffer) => Calls.Add([7, 0, buffer]);
		public byte[] Resolve(uint address) => handleRecord;
		public void StoreGlobal(uint address, uint value) => Globals[(address - ResourceHolders.SharedHolderGlobal) / 4] = value;
	}

	[Fact]
	public void ResourceHolderDestructors_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BB7FC_family.json");
		Assert.Equal(21, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x1B0).ToArray();
			foreach (JsonElement field in vector.GetProperty("fields").EnumerateArray())
				BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(field[0].GetInt32()), field[1].GetUInt32());
			byte[] record = [.. Enumerable.Repeat((byte)0xEE, 8), 0x34, 0x12, .. Enumerable.Repeat((byte)0xEE, 6)];
			var host = new LoggingHolderHost(vector.GetProperty("objectAddress").GetUInt32(), record);
			int flags = vector.GetProperty("delete").ValueKind == JsonValueKind.Null ? 0 : vector.GetProperty("delete").GetInt32();
			switch (entry)
			{
				case 0x006BB820: ResourceHolders.DestroyBufferHolder(instance, host); break;
				case 0x006BB7FC: ResourceHolders.DeleteBufferHolder(instance, flags, host); break;
				case 0x006BB8D0: ResourceHolders.DestroyEmptyHolder(instance, host); break;
				case 0x006BB8AC: ResourceHolders.DeleteEmptyHolder(instance, flags, host); break;
				case 0x006BB944: ResourceHolders.DestroySharedHolder(instance, host); break;
				case 0x006BB920: ResourceHolders.DeleteSharedHolder(instance, flags, host); break;
				case 0x006BB9FC: ResourceHolders.DestroyMarkedHolder(instance, host); break;
				case 0x006BB9D8: ResourceHolders.DeleteMarkedHolder(instance, flags, host); break;
				case 0x006BBAB8: ResourceHolders.DestroyPairHolder(instance, host); break;
				case 0x006BBA94: ResourceHolders.DeletePairHolder(instance, flags, host); break;
				case 0x006BBB6C: ResourceHolders.DestroyTripleHolder(instance, host); break;
				default: ResourceHolders.DeleteTripleHolder(instance, flags, host); break;
			}
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("handleRecordHex").GetString(), Convert.ToHexString(record).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("globals").EnumerateArray().Select(x => x.GetUInt32()), host.Globals);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class LoggingScriptHolderLoader(JsonElement vector) : IQuestScriptHolderLoader
	{
		public List<uint[]> Calls { get; } = [];
		public uint[] Globals { get; } = [0x11111111, 0x22222222, 0x33333333];
		private readonly uint _address = vector.GetProperty("objectAddress").GetUInt32();
		private readonly int _size = vector.GetProperty("size").GetInt32();
		private readonly int _result = vector.GetProperty("result").GetInt32();
		public void ConstructBase(byte[] instance, uint parent) => Calls.Add([1, _address, parent, 0]);
		public void ChangeDirectory(uint text) => Calls.Add([2, 0, text, 0]);
		public int MeasureFile(uint name) { Calls.Add([3, 0, name, 0]); return _size; }
		public int ReadFile(uint name, uint buffer) { Calls.Add([4, 0, name, buffer]); return _result; }
		public int MeasureCompressedFile(uint name) { Calls.Add([5, 0, name, 0]); return _size; }
		public int ReadCompressedFile(uint name, uint buffer) { Calls.Add([6, 0, name, buffer]); return _result; }
		public uint Allocate(int size) { Calls.Add([7, 0, (uint)size, 0]); return vector.GetProperty("buffer").GetUInt32(); }
		public void ParseScript(uint buffer, uint target) => Calls.Add([8, 0, buffer, target]);
		public void ResetIdleState() => Calls.Add([9, 0, 0, 0]);
		public void StoreGlobal(uint address, uint value) => Globals[(address - ResourceHolders.SharedHolderGlobal) / 4] = value;
		public void Copy(uint destination, uint source, int count) => throw new InvalidOperationException();
	}

	[Fact]
	public void QuestScriptHolderConstruct_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BBC24_family.json");
		Assert.Equal(18, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x1B0).ToArray();
			var loader = new LoggingScriptHolderLoader(vector);
			int mode = vector.GetProperty("mode").GetInt32();
			int stale = mode == 0 ? vector.GetProperty("staleEbx").GetInt32() : vector.GetProperty("staleEcx").GetInt32();
			ResourceHolders.ConstructQuestScriptHolder(instance, vector.GetProperty("objectAddress").GetUInt32(), vector.GetProperty("parent").GetUInt32(),
				vector.GetProperty("name").GetUInt32(), mode, vector.GetProperty("kind").GetInt32(), stale, loader);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), loader.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("globals").EnumerateArray().Select(x => x.GetUInt32()), loader.Globals);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class LoggingScriptHolderFactory(JsonElement vector, byte[] instance) : IQuestScriptHolderFactory
	{
		public List<uint[]> Calls { get; } = [];
		public uint[] Globals { get; } = [0x11111111, 0x22222222, 0x33333333];
		private readonly uint _address = vector.GetProperty("objectAddress").GetUInt32();
		private readonly int _size = vector.TryGetProperty("size", out JsonElement s) && s.ValueKind == JsonValueKind.Number ? s.GetInt32() : 0;
		public void ConstructBase(byte[] target, uint parent) => Calls.Add([1, _address, parent, 0, 0]);
		public void ChangeDirectory(uint text) => Calls.Add([2, 0, text, 0, 0]);
		public int MeasureFile(uint name) { Calls.Add([3, 0, name, 0, 0]); return _size; }
		public int ReadFile(uint name, uint buffer) { Calls.Add([4, 0, name, buffer, 0]); return 0; }
		public int MeasureCompressedFile(uint name) => throw new InvalidOperationException();
		public int ReadCompressedFile(uint name, uint buffer) => throw new InvalidOperationException();
		public uint Allocate(int size) { Calls.Add([7, 0, (uint)size, 0, 0]); return vector.GetProperty("buffer").GetUInt32(); }
		public void ParseScript(uint buffer, uint target) => Calls.Add([8, 0, buffer, target, 0]);
		public void ResetIdleState() => Calls.Add([9, 0, 0, 0, 0]);
		public void StoreGlobal(uint address, uint value) => Globals[(address - ResourceHolders.SharedHolderGlobal) / 4] = value;
		public void Copy(uint destination, uint source, int count) => Calls.Add([10, 0, destination, source, (uint)count]);
		public uint AllocateObject(int size) { Calls.Add([11, 0, (uint)size, 0, 0]); return vector.GetProperty("allocated").GetBoolean() ? _address : 0; }
		public byte[] Resolve(uint address) => instance;
		public uint ReceivedBuffer() { Calls.Add([12, 0, 0, 0, 0]); return vector.GetProperty("received").GetUInt32(); }
		public int ReceivedSize() { Calls.Add([13, 0, 0, 0, 0]); return _size; }
	}

	[Fact]
	public void QuestScriptHolderFactory_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BBE4C_family.json");
		Assert.Equal(19, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x1B0).ToArray();
			var factory = new LoggingScriptHolderFactory(vector, instance);
			uint address = vector.GetProperty("objectAddress").GetUInt32(), parent = vector.GetProperty("parent").GetUInt32();
			switch (entry)
			{
				case 0x006BC08C:
					ResourceHolders.ConstructQuestScriptHolderFromMemory(instance, address, parent, vector.GetProperty("source").GetUInt32(), vector.GetProperty("size").GetInt32(), factory);
					break;
				case 0x006BC160:
					ResourceHolders.ConstructQuestScriptHolderFromFile(instance, address, parent, vector.GetProperty("name").GetUInt32(), factory);
					break;
				case 0x006BBE4C:
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), ResourceHolders.CreateQuestScriptHolder(vector.GetProperty("mode").GetInt32(), parent,
						vector.GetProperty("source").GetUInt32(), vector.GetProperty("size").GetInt32(), factory));
					break;
				default:
					uint active = vector.GetProperty("active").GetBoolean() ? address : 0;
					ResourceHolders.ReleaseActiveHolder(ref active, _ => instance);
					factory.Globals[1] = active;
					break;
			}
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), factory.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("globals").EnumerateArray().Select(x => x.GetUInt32()), factory.Globals);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class RegionMemory : INativeMemory
	{
		private readonly List<(uint Base, byte[] Bytes)> _regions = [];
		public RegionMemory Map(uint address, byte[] bytes) { _regions.Add((address, bytes)); return this; }
		private Span<byte> At(uint address, int length)
		{
			foreach ((uint start, byte[] bytes) in _regions)
				if (address >= start && address - start + (uint)length <= (uint)bytes.Length)
					return bytes.AsSpan((int)(address - start), length);
			throw new InvalidOperationException($"Unmapped 0x{address:X8}.");
		}
		public byte ReadByte(uint address) => At(address, 1)[0];
		public void WriteByte(uint address, byte value) => At(address, 1)[0] = value;
		public ushort ReadUInt16(uint address) => BinaryPrimitives.ReadUInt16LittleEndian(At(address, 2));
		public void WriteUInt16(uint address, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(At(address, 2), value);
		public uint ReadUInt32(uint address) => BinaryPrimitives.ReadUInt32LittleEndian(At(address, 4));
		public void WriteUInt32(uint address, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(At(address, 4), value);
	}

	[Fact]
	public void QuestScriptHelpers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BC260_family.json");
		Assert.Equal(49, vectors.Length);
		static byte[] Holder(params (int Offset, uint Value)[] fields)
		{
			byte[] image = Enumerable.Repeat((byte)0xEE, 0x1B0).ToArray();
			foreach ((int offset, uint value) in fields)
				BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(offset), value);
			return image;
		}
		static int[] Slots(string regionHex)
		{
			byte[] region = Convert.FromHexString(regionHex);
			return Enumerable.Range(0, 20).Select(i => BinaryPrimitives.ReadInt32LittleEndian(region.AsSpan(4 * i))).ToArray();
		}
		int[] initialSlots = Enumerable.Repeat(unchecked((int)0xEEEEEEEE), 20).ToArray();
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			uint holder = vector.TryGetProperty("holder", out JsonElement h) ? h.GetUInt32() : 0;
			uint array = vector.TryGetProperty("array", out JsonElement a) ? a.GetUInt32() : 0;
			uint child = vector.TryGetProperty("child", out JsonElement c) ? c.GetUInt32() : 0;
			bool present = vector.TryGetProperty("present", out JsonElement p) && p.GetBoolean();
			byte[] arrayBytes = Enumerable.Range(0, 0x100).SelectMany(i => BitConverter.GetBytes((uint)(0x1000 + 7 * i))).ToArray();
			switch (entry)
			{
				case 0x006BC260:
				{
					var memory = new RegionMemory().Map(holder, Holder((0x2C, array))).Map(array, arrayBytes);
					Assert.Equal(vector.GetProperty("result").GetUInt32(), QuestScriptState.GetHolderRegister(present ? holder : 0, vector.GetProperty("index").GetInt32(), memory));
					break;
				}
				case 0x006BC278:
				{
					byte[] before = (byte[])arrayBytes.Clone();
					var memory = new RegionMemory().Map(holder, Holder((0x2C, array))).Map(array, arrayBytes);
					QuestScriptState.SetHolderRegister(present ? holder : 0, vector.GetProperty("index").GetInt32(), vector.GetProperty("value").GetUInt32(), memory);
					var changed = Enumerable.Range(0, 0x100).Where(i => !arrayBytes.AsSpan(4 * i, 4).SequenceEqual(before.AsSpan(4 * i, 4)))
						.Select(i => new[] { (long)i, BinaryPrimitives.ReadUInt32LittleEndian(arrayBytes.AsSpan(4 * i)) });
					Assert.Equal(vector.GetProperty("changed").EnumerateArray().Select(x => x.EnumerateArray().Select(y => y.GetInt64()).ToArray()), changed);
					break;
				}
				case 0x006BC290:
				{
					var memory = new RegionMemory().Map(holder, Holder((0x19C, vector.GetProperty("data").GetUInt32())));
					Assert.Equal(vector.GetProperty("result").GetUInt32(), QuestScriptState.GetScriptDataAddress(present ? holder : 0, memory));
					break;
				}
				case 0x006BC2D4:
				{
					var memory = new RegionMemory().Map(holder, Holder((0x2C, present ? array : 0)));
					int cleared = 0;
					uint[] args = [0, 0, 0];
					QuestScriptState.ClearHolderRegisters(holder, memory, (d, v, n) => { cleared++; args = [d, (uint)v, (uint)n]; });
					Assert.Equal(vector.GetProperty("cleared").GetInt32(), cleared);
					Assert.Equal(vector.GetProperty("clearArgs").EnumerateArray().Select(x => x.GetUInt32()), args);
					break;
				}
				case 0x006BC630:
				case 0x006BC654:
				case 0x006BC66C:
				{
					byte[] control = Enumerable.Repeat((byte)0xEE, 0x90).ToArray();
					BinaryPrimitives.WriteUInt16LittleEndian(control.AsSpan(0x84), (ushort)vector.GetProperty("word").GetInt32());
					int offset = entry == 0x006BC66C ? 0x1C : 0xA0;
					var memory = new RegionMemory().Map(holder, Holder((offset, present ? child : 0))).Map(child, control);
					uint selectedOn = 0;
					Func<uint, int> select = s => { selectedOn = s; return 0x77; };
					int result = entry switch
					{
						0x006BC630 => ResourceHolders.IsTripleHolderControlActive(holder, memory) ? 1 : 0,
						0x006BC654 => ResourceHolders.GetTripleHolderSelection(holder, memory, select),
						_ => ResourceHolders.GetActiveControlSelection(holder, memory, select),
					};
					Assert.Equal(vector.GetProperty("result").GetInt32(), result);
					Assert.Equal(vector.GetProperty("selectedOn").GetUInt32(), selectedOn);
					break;
				}
				case 0x006BC710:
				{
					byte[] region = Convert.FromHexString(vector.GetProperty("regionHex").GetString()!);
					char[] name = Enumerable.Repeat('', 10).ToArray();
					QuestScriptState.StoreShortName((vector.GetProperty("text").GetString() + "\0").AsSpan(), name);
					Assert.Equal(MemoryMarshal.Cast<byte, char>(region.AsSpan(4, 20)).ToArray(), name);
					break;
				}
				case 0x006BD514:
				case 0x006BC72C:
				case 0x006BC734:
				case 0x006BC750:
				{
					int[] all = (int[])initialSlots.Clone();
					int[] slots = new int[QuestScriptState.FloorSlotCount];
					Array.Copy(all, 1, slots, 0, slots.Length);
					if (entry == 0x006BD514) QuestScriptState.ResetFloorSlots(slots);
					else if (entry == 0x006BC72C) QuestScriptState.ResetFloorSlotsWrapper(slots);
					else if (entry == 0x006BC734) QuestScriptState.SetFloorSlot(vector.GetProperty("floor").GetInt32(), vector.GetProperty("value").GetInt32(), slots);
					else QuestScriptState.ClearFloorSlot(vector.GetProperty("floor").GetInt32(), slots);
					Array.Copy(slots, 0, all, 1, slots.Length);
					Assert.Equal(Slots(vector.GetProperty("regionHex").GetString()!), all);
					break;
				}
				case 0x006BCA2C:
				{
					byte[] node = new byte[8];
					BinaryPrimitives.WriteInt32LittleEndian(node.AsSpan(4), vector.GetProperty("kind").GetInt32());
					Assert.Equal(vector.GetProperty("result").GetInt32() == 1, NativeObjectTree.IsKind(0x4012B000, vector.GetProperty("wanted").GetInt32(), new RegionMemory().Map(0x4012B000, node)));
					break;
				}
				default:
				{
					byte[] nodes = Convert.FromHexString(vector.GetProperty("nodesHex").GetString()!);
					uint root = vector.GetProperty("base").GetUInt32();
					var memory = new RegionMemory().Map(root, nodes);
					if (entry == 0x006BC9DC) NativeObjectTree.MarkChildrenOfKind(root, 7, memory);
					else NativeObjectTree.MarkChildrenOfKindFromStack(root, 7, memory);
					Assert.Equal(vector.GetProperty("nodesAfterHex").GetString(), Convert.ToHexString(nodes).ToLowerInvariant());
					break;
				}
			}
		}
	}

	private sealed class LoggingThreadHost(JsonElement vector, byte[] instance) : IQuestScriptThreadHost
	{
		public List<uint[]> Calls { get; } = [];
		private readonly uint _address = vector.GetProperty("objectAddress").GetUInt32();
		public void ConstructBase(byte[] target, uint parent) => Calls.Add([1, _address, parent, 0, 0]);
		public uint AllocateObject(int size) { Calls.Add([2, 0, (uint)size, 0, 0]); return vector.GetProperty("allocated").GetBoolean() ? _address : 0; }
		public byte[] Resolve(uint address) => instance;
		public void Attach(uint thread, uint parent) => Calls.Add([3, thread, parent, 0, 0]);
	}

	[Fact]
	public void QuestScriptThreads_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BC76C_family.json");
		Assert.Equal(17, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x198).ToArray();
			uint holder = vector.GetProperty("holder").GetUInt32();
			byte[] labels = vector.GetProperty("labelValues").EnumerateArray().SelectMany(x => BitConverter.GetBytes(x.GetInt32())).ToArray();
			var memory = new RegionMemory().Map(holder, Convert.FromHexString(vector.GetProperty("holderHex").GetString()!)).Map(vector.GetProperty("labels").GetUInt32(), labels);
			var host = new LoggingThreadHost(vector, instance);
			int kind = vector.GetProperty("kind").GetInt32();
			uint local = !vector.TryGetProperty("local", out JsonElement l) || l.GetBoolean() ? holder : 0;
			uint returned = entry switch
			{
				0x006BC800 => Construct(),
				0x006BC76C => QuestScriptThreads.Create(vector.GetProperty("label").GetInt32(), local, kind, memory, host),
				0x006BC86C => QuestScriptThreads.CreateAttached(vector.GetProperty("label").GetInt32(), local, vector.GetProperty("attachParent").GetUInt32(), kind, memory, host),
				_ => QuestScriptThreads.CreateForFloor(vector.GetProperty("floor").GetInt32(), vector.GetProperty("slots").EnumerateArray().Select(x => x.GetInt32()).ToArray(), local, kind, memory, host),
			};
			Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());

			uint Construct()
			{
				QuestScriptThreads.Construct(instance, holder, vector.GetProperty("label").GetInt32(), kind, memory, host);
				return vector.GetProperty("objectAddress").GetUInt32();
			}
		}
	}

	private sealed class LoggingTeardownHost(uint objectAddress) : IResourceHolderHost
	{
		public List<uint[]> Calls { get; } = [];
		public uint Global { get; private set; } = 0x44444444;
		public void ReleaseHandle(uint handle) => Calls.Add([1, handle, 0, 0, 0]);
		public void DestroyBase(byte[] instance) => Calls.Add([2, objectAddress, 0, 0, 0]);
		public void Free(byte[] instance) => Calls.Add([3, 0, objectAddress, 0, 0]);
		public void Flush(int value) => throw new InvalidOperationException();
		public void ReleaseSharedHandles() => throw new InvalidOperationException();
		public void ResetIdleState() => throw new InvalidOperationException();
		public void FreeBuffer(uint buffer) => Calls.Add([7, 0, buffer, 0, 0]);
		public byte[] Resolve(uint address) => throw new InvalidOperationException();
		public void StoreGlobal(uint address, uint value)
		{
			Assert.Equal(ResourceHolders.RenderObjectGlobal, address);
			Global = value;
		}
	}

	[Fact]
	public void QuestSharedThreadAndTeardown_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BCDEC_family.json");
		Assert.Equal(30, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			switch (entry)
			{
				case 0x006BCE9C or 0x006BCDEC: SharedThread(vector, entry); break;
				case 0x006BD288 or 0x006BD4D4: Selection(vector, entry); break;
				case 0x006BD4F4:
				{
					byte[] region = Enumerable.Repeat((byte)0xEE, 0x14).ToArray();
					QuestScriptState.ResetScriptScales(MemoryMarshal.Cast<byte, float>(region.AsSpan(4, 12)));
					Assert.Equal(vector.GetProperty("regionHex").GetString(), Convert.ToHexString(region).ToLowerInvariant());
					break;
				}
				case 0x006BD7D8:
				{
					byte[] region = Enumerable.Repeat((byte)0xEE, 0x1A0).ToArray();
					QuestScriptState.ResetIdleState(region.AsSpan(4));
					Assert.Equal(vector.GetProperty("regionHex").GetString(), Convert.ToHexString(region).ToLowerInvariant());
					break;
				}
				default: Teardown(vector, entry); break;
			}
		}

		static void SharedThread(JsonElement vector, int entry)
		{
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x198).ToArray();
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			uint holder = vector.GetProperty("holder").GetUInt32();
			byte[] labels = vector.GetProperty("labelValues").EnumerateArray().SelectMany(x => BitConverter.GetBytes(x.GetInt32())).ToArray();
			var memory = new RegionMemory().Map(holder, Convert.FromHexString(vector.GetProperty("holderHex").GetString()!)).Map(vector.GetProperty("labels").GetUInt32(), labels);
			var host = new LoggingThreadHost(vector, instance);
			int kind = vector.GetProperty("kind").GetInt32();
			int label = vector.GetProperty("label").GetInt32();
			uint shared = 0x11111111;
			uint returned = address;
			if (entry == 0x006BCE9C)
				QuestScriptThreads.ConstructShared(instance, address, holder, label, kind, memory, host, ref shared);
			else
				returned = QuestScriptThreads.CreateShared(label, vector.GetProperty("local").GetBoolean() ? holder : 0,
					vector.GetProperty("attachParent").GetUInt32(), kind, memory, host, ref shared);
			Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("sharedHolder").GetUInt32(), shared);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}

		static void Selection(JsonElement vector, int entry)
		{
			uint records = vector.GetProperty("records").GetUInt32();
			byte[] table = vector.GetProperty("recordValues").EnumerateArray()
				.SelectMany(r => BitConverter.GetBytes(r[0].GetUInt32()).Concat(BitConverter.GetBytes(r[1].GetInt32()))).ToArray();
			var memory = new RegionMemory().Map(records, table);
			int selected = vector.GetProperty("selected").GetInt32();
			if (entry == 0x006BD288)
			{
				Assert.Equal(vector.GetProperty("result").GetInt32(), QuestScriptState.GetSelectedRecordValue(selected, records, memory));
				return;
			}
			var calls = new List<uint[]>();
			uint result = QuestScriptState.GetSelectedRecordText(selected, records, memory, id => { calls.Add([4, 0, id, 0, 0]); return id + 0x10000; });
			Assert.Equal(vector.GetProperty("result").GetUInt32(), result);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
		}

		static void Teardown(JsonElement vector, int entry)
		{
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x4A0).ToArray();
			foreach (JsonElement field in vector.GetProperty("fields").EnumerateArray())
				BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(field[0].GetInt32()), field[1].GetUInt32());
			var host = new LoggingTeardownHost(vector.GetProperty("objectAddress").GetUInt32());
			int flags = vector.GetProperty("delete").ValueKind == JsonValueKind.Null ? 0 : vector.GetProperty("delete").GetInt32();
			switch (entry)
			{
				case 0x006C0084: ResourceHolders.ReleaseAttachedHandle(instance, host); break;
				case 0x006DAED4: ResourceHolders.DestroySubobject(instance, host); break;
				case 0x006DAF34: ResourceHolders.ReleaseSubobjectHandle(instance, host); break;
				case 0x006BD7F0: ResourceHolders.ReleasePendingSubobject(instance, host); break;
				case 0x006BD838: ResourceHolders.DestroyAttachedHandleObject(instance, host); break;
				case 0x006BD814: ResourceHolders.DeleteAttachedHandleObject(instance, flags, host); break;
				case 0x006BD8D0: ResourceHolders.DestroyBufferedRenderObject(instance, host); break;
				case 0x006BD8AC: ResourceHolders.DeleteBufferedRenderObject(instance, flags, host); break;
				default: ResourceHolders.DeleteBufferedRenderObjectFromSubobject(instance, flags, host); break;
			}
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("global").GetUInt32(), host.Global);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class LoggingRenderObjectHost(JsonElement vector, byte[] instance) : IRenderObjectHost
	{
		public List<uint[]> Calls { get; } = [];
		private readonly uint _address = vector.GetProperty("objectAddress").GetUInt32();
		public void ConstructBase(byte[] target, uint parent) => Calls.Add([1, _address, parent, 0, 0]);
		public uint AllocateObject(int size) { Calls.Add([2, 0, (uint)size, 0, 0]); return vector.GetProperty("allocated").GetBoolean() ? _address : 0; }
		public byte[] Resolve(uint address) => instance;
	}

	[Fact]
	public void RenderObjectConstruct_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BDFF4_family.json");
		Assert.Equal(5, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			if (entry == 0x006DAEFC)
			{
				byte[] subobject = Enumerable.Repeat((byte)0xEE, 0x420).ToArray();
				ResourceHolders.ConstructSubobject(subobject);
				Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(subobject).ToLowerInvariant());
				Assert.Equal(address, vector.GetProperty("returned").GetUInt32());
				continue;
			}
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x4A0).ToArray();
			var host = new LoggingRenderObjectHost(vector, instance);
			uint global = vector.GetProperty("existing").GetUInt32();
			uint parent = vector.GetProperty("parent").GetUInt32();
			int kind = vector.GetProperty("kind").GetInt32();
			uint returned = address;
			if (entry == 0x006BE070)
				ResourceHolders.ConstructBufferedRenderObject(instance, address, parent, kind, host, ref global);
			else
				returned = ResourceHolders.CreateBufferedRenderObject(parent, kind, host, ref global);
			Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("global").GetUInt32(), global);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class LoggingQuestWindowHost(uint objectAddress, byte[] instance, uint[] allocations, uint panel = 0, uint name = 0, uint button = 0) : IQuestWindowHost
	{
		public uint CreatePanel(uint text) { Log(16, 0, text); return panel; }
		public void SetPanelWidth(uint target, float width) => Log(17, target, BitConverter.SingleToUInt32Bits(width));
		public uint GetSelectedQuestText() { Log(18, 0); return name; }
		public void FormatText(uint destination, uint format, uint first, uint second) => Log(19, 0, destination, format, first, second);
		public uint CreateButton(uint text, float x, float y) { Log(20, 0, text, BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y)); return button; }
		public void SetButtonText(uint target, uint text, int flags) => Log(21, target, text, (uint)flags);
		public uint GetRecordName(uint id) { Log(22, 0, id); return id + 0x40000; }
		public void LayoutLabel(uint label) => Log(23, label);
		public void SetLabelLimit(uint label, float limit) => Log(24, label, BitConverter.SingleToUInt32Bits(limit));
		private int _next;
		public List<uint[]> Calls { get; } = [];
		private void Log(uint ident, uint ecx, params uint[] args) => Calls.Add([ident, ecx, .. args, .. new uint[6 - args.Length]]);
		public void ConstructBase(byte[] target, uint parent) => Log(1, objectAddress, parent);
		public uint AllocateObject(int size) { Log(2, 0, (uint)size); return allocations[_next++]; }
		public byte[] Resolve(uint address) => instance;
		public void ConstructBox(uint box, uint owner, int width, int mode, int visible, uint style) => Log(3, box, owner, (uint)width, (uint)mode, (uint)visible, style);
		public uint GetText(int id) { Log(4, 0, (uint)id); return (uint)id + 0x10000; }
		public void SetBoxTitle(uint box, uint text) => Log(5, box, text);
		public void SetBoxBody(uint box, uint text) => Log(6, box, text);
		public uint GetDefaultColor() { Log(7, 0); return 0x30000; }
		public void SetBoxColor(uint box, uint color) => Log(8, box, color);
		public void LayoutBox(uint box) => Log(9, box);
		public void Flush(int value) => Log(10, 0, (uint)value);
		public uint CreateLabel(uint text, int flags) { Log(11, 0, text, (uint)flags); return 0x4012F000; }
		public uint GetMessageText(int id) { Log(12, 0, (uint)id); return (uint)id + 0x20000; }
		public void SetLabelText(uint label, uint text, int flags, int extra) => Log(13, label, text, (uint)flags, (uint)extra);
		public void SetLabelPosition(uint label, float x, float y) => Log(14, label, BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y));
		public void RefreshLabel(uint label) => Log(15, label);
	}

	[Fact]
	public void MarkedHolderConstruct_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BCEF8_family.json");
		Assert.Equal(4, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x30).ToArray();
			byte[] control = [.. Enumerable.Repeat((byte)0xEE, 0x84), 0x34, 0x12, .. Enumerable.Repeat((byte)0xEE, 0x7A)];
			var memory = new RegionMemory().Map(vector.GetProperty("control").GetUInt32(), control);
			var host = new LoggingQuestWindowHost(address, instance, vector.GetProperty("allocations").EnumerateArray().Select(x => x.GetUInt32()).ToArray());
			uint parent = vector.GetProperty("parent").GetUInt32();
			int kind = vector.GetProperty("kind").GetInt32();
			uint style = vector.GetProperty("style").GetUInt32();
			uint returned = address;
			if (entry == 0x006BCF6C)
				QuestWindows.ConstructMarkedHolder(instance, address, parent, kind, style, host, memory);
			else
				returned = QuestWindows.CreateMarkedHolder(parent, kind, style, host, memory);
			Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("controlFlags").GetUInt16(), BinaryPrimitives.ReadUInt16LittleEndian(control.AsSpan(0x84)));
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	[Fact]
	public void TripleHolderConstruct_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BD2A4_family.json");
		Assert.Equal(5, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0xB0).ToArray();
			byte[] control = [.. Enumerable.Repeat((byte)0xEE, 0x84), 0x34, 0x12, .. Enumerable.Repeat((byte)0xEE, 0x7A)];
			var memory = new RegionMemory().Map(vector.GetProperty("control").GetUInt32(), control);
			var host = new LoggingQuestWindowHost(address, instance, vector.GetProperty("allocations").EnumerateArray().Select(x => x.GetUInt32()).ToArray(),
				vector.GetProperty("panel").GetUInt32(), vector.GetProperty("name").GetUInt32(), vector.GetProperty("button").GetUInt32());
			uint parent = vector.GetProperty("parent").GetUInt32();
			int kind = vector.GetProperty("kind").GetInt32();
			uint returned = address;
			if (entry == 0x006BD31C)
				QuestWindows.ConstructTripleHolder(instance, address, parent, kind, host, memory);
			else
				returned = QuestWindows.CreateTripleHolder(parent, kind, host, memory);
			Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("controlFlags").GetUInt16(), BinaryPrimitives.ReadUInt16LittleEndian(control.AsSpan(0x84)));
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	[Fact]
	public void PairHolderCreate_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BD0F8_family.json");
		Assert.Equal(4, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x30).ToArray();
			var memory = new RegionMemory();
			foreach (JsonElement list in vector.GetProperty("lists").EnumerateArray())
				memory.Map(list[0].GetUInt32(), list[1].EnumerateArray().SelectMany(r => BitConverter.GetBytes(r[0].GetInt32()).Concat(BitConverter.GetBytes(r[1].GetInt32()))).ToArray());
			uint[] allocations = [vector.GetProperty("allocated").GetBoolean() ? address : 0];
			var host = new LoggingQuestWindowHost(address, instance, allocations, button: vector.GetProperty("button").GetUInt32());
			uint recordList = 0x11111111;
			uint returned = QuestWindows.CreatePairHolder(vector.GetProperty("parent").GetUInt32(), vector.GetProperty("kind").GetInt32(),
				vector.GetProperty("mode").GetInt32() != 0, host, memory, ref recordList);
			Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("recordList").GetUInt32(), recordList);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class LoggingRenderStateHost : IResourceHolderHost
	{
		public List<uint[]> Calls { get; } = [];
		public void ReleaseHandle(uint handle) => Calls.Add([1, handle, 0, 0, 0, 0, 0, 0]);
		public void FreeBuffer(uint buffer) => Calls.Add([7, 0, buffer, 0, 0, 0, 0, 0]);
		public void DestroyBase(byte[] instance) => throw new InvalidOperationException();
		public void Free(byte[] instance) => throw new InvalidOperationException();
		public void Flush(int value) => throw new InvalidOperationException();
		public void ReleaseSharedHandles() => throw new InvalidOperationException();
		public void ResetIdleState() => throw new InvalidOperationException();
		public byte[] Resolve(uint address) => throw new InvalidOperationException();
		public void StoreGlobal(uint address, uint value) => throw new InvalidOperationException();
	}

	[Fact]
	public void QuestRenderState_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BE160_family.json");
		Assert.Equal(10, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			List<uint[]> calls;
			if (entry == 0x006BE2BC)
			{
				calls = [];
				uint buffer = vector.GetProperty("allocated").GetBoolean() ? vector.GetProperty("buffer").GetUInt32() : 0;
				int result = QuestRenderState.VerifyBlockChecksum(Convert.FromHexString(vector.GetProperty("dataHex").GetString()!),
					size => { calls.Add([9, 0, (uint)size, 0, 0, 0, 0, 0]); return buffer; }, b => calls.Add([7, 0, b, 0, 0, 0, 0, 0]));
				Assert.Equal(vector.GetProperty("result").GetInt32(), result);
			}
			else
			{
				byte[] state = Convert.FromHexString(vector.GetProperty("stateHex").GetString()!);
				byte[] flag = [0, 0xEE, 0xEE, 0xEE];
				byte[] instance = Enumerable.Repeat((byte)0xEE, 0x10).ToArray();
				byte[] other = Enumerable.Repeat((byte)0xFF, 0x10).ToArray();
				uint otherAddress = vector.GetProperty("other").GetUInt32();
				byte[] linked = BitConverter.GetBytes(vector.GetProperty("handles").GetBoolean() ? otherAddress : 0u);
				uint objectAddress = vector.GetProperty("objectAddress").GetUInt32();
				var memory = new RegionMemory().Map(0x00A95BC0, state).Map(QuestRenderState.FinishedFlag, flag).Map(QuestRenderState.LinkedObjectGlobal, linked)
					.Map(objectAddress, instance).Map(otherAddress, other);
				var host = new LoggingRenderStateHost();
				calls = host.Calls;
				Action<int, int> refresh = (a, b) => calls.Add([8, 0, (uint)a, (uint)b, 0, 0, 0, 0]);
				switch (entry)
				{
					case 0x006BE160: QuestRenderState.ReleaseResources(memory, host, refresh); break;
					case 0x006BE758: QuestRenderState.ResetResources(memory, host, refresh); break;
					default: QuestRenderState.Finish(objectAddress, memory, host, refresh); break;
				}
				Assert.Equal(vector.GetProperty("stateAfterHex").GetString(), Convert.ToHexString(state).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("flagByte").GetInt32(), flag[0]);
				Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("otherHex").GetString(), Convert.ToHexString(other).ToLowerInvariant());
			}
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
		}
	}

	[Fact]
	public void LanguageScriptHolder_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BD574_family.json");
		Assert.Equal(8, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Enumerable.Repeat((byte)0xEE, 0x1B0).ToArray();
			var factory = new LoggingScriptHolderFactory(vector, instance);
			var memory = new RegionMemory().Map(ResourceHolders.LanguageScriptIndexTable,
				vector.GetProperty("indexTable").EnumerateArray().SelectMany(r => BitConverter.GetBytes(r[0].GetInt32()).Concat(BitConverter.GetBytes(r[1].GetInt32()))).ToArray());
			foreach (JsonElement table in vector.GetProperty("tables").EnumerateArray())
				memory.Map(table[0].GetUInt32(), table[1].EnumerateArray().SelectMany(x => BitConverter.GetBytes(x.GetUInt32())).ToArray());
			ResourceHolders.LoadLanguageScriptHolder(vector.GetProperty("mode").GetInt32(), vector.GetProperty("index").GetInt32(),
				vector.GetProperty("sessionFlag").GetInt32(), vector.GetProperty("sessionState").GetInt32(), vector.GetProperty("language").GetInt32(),
				vector.GetProperty("parent").GetUInt32(), memory, factory);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), factory.Calls);
			Assert.Equal(vector.GetProperty("objectHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("globals").EnumerateArray().Select(x => x.GetUInt32()), factory.Globals);
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class LoggingNameEntryHost(JsonElement vector) : IQuestNameEntryHost
	{
		public List<uint[]> Calls { get; } = [];
		private void Log(uint ident, uint ecx, uint a1 = 0, uint a2 = 0) => Calls.Add([ident, ecx, a1, a2, 0, 0, 0, 0]);
		public int HasInput(uint box) { Log(1, box); return vector.GetProperty("hasInput").GetInt32(); }
		public uint TakeText(uint box) { Log(2, box); return vector.GetProperty("text").GetUInt32(); }
		public int CompareText(uint text, uint other) { Log(3, 0, text, other); return vector.GetProperty("compare").GetInt32(); }
		public void FreeText(uint text) => Log(4, 0, text);
		public void ClearInput(uint box) => Log(5, box);
		public int IsRejected(uint text) { Log(6, 0, text); return vector.GetProperty("rejected").GetInt32(); }
		public void StoreShortName(uint text) => Log(7, text);
	}

	[Fact]
	public void QuestNameEntry_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BC68C_family.json");
		Assert.Equal(5, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint holder = vector.GetProperty("holder").GetUInt32();
			byte[] image = Enumerable.Repeat((byte)0xEE, 0x40).ToArray();
			BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(0x1C), vector.GetProperty("box").GetUInt32());
			var host = new LoggingNameEntryHost(vector);
			Assert.Equal(vector.GetProperty("result").GetInt32(), QuestWindows.AcceptNameEntry(holder, new RegionMemory().Map(holder, image), host));
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
		}
	}

	private sealed class LoggingBlockCipherHost(uint seed, uint[] allocations) : IQuestBlockCipherHost
	{
		private int _next;
		public List<uint[]> Calls { get; } = [];
		public uint GenerateSeed(uint cipher) { Calls.Add([1, cipher, 0, 0, 0, 0, 0, 0]); return seed; }
		public void SetKey(uint cipher, uint key) => Calls.Add([2, cipher, key, 0, 0, 0, 0, 0]);
		public void StreamWords(uint cipher, uint address, uint length) => Calls.Add([3, cipher, address, length, 0, 0, 0, 0]);
		public void MixWords(uint cipher, uint address, uint length) => Calls.Add([4, cipher, address, length, 0, 0, 0, 0]);
		public void Reset(uint cipher) => Calls.Add([5, cipher, 0, 0, 0, 0, 0, 0]);
		public void EncryptBlock(uint cipher, uint source, uint destination, uint size) => Calls.Add([6, cipher, source, destination, size, 0, 0, 0]);
		public void DecryptBlock(uint cipher, uint source, uint destination, uint size) => Calls.Add([7, cipher, source, destination, size, 0, 0, 0]);
		public uint Allocate(uint size) { Calls.Add([8, 0, size, 0, 0, 0, 0, 0]); return allocations[_next++]; }
		public void Free(uint buffer) => Calls.Add([9, 0, buffer, 0, 0, 0, 0, 0]);
		public void Copy(uint destination, uint source, uint size) => Calls.Add([10, 0, destination, source, size, 0, 0, 0]);
	}

	[Fact]
	public void QuestBlockCipher_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BDE7C_family.json");
		Assert.Equal(6, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint data = vector.GetProperty("data").GetUInt32();
			uint size = vector.GetProperty("size").GetUInt32();
			uint[] keys = vector.GetProperty("keys").EnumerateArray().Select(k => k.GetUInt32()).ToArray();
			uint[] buffers = vector.GetProperty("buffers").EnumerateArray().Select(k => k.GetUInt32()).ToArray();
			byte[] image = Convert.FromHexString(vector.GetProperty("dataHex").GetString()!);
			byte[] globals = new byte[8];
			BinaryPrimitives.WriteUInt32LittleEndian(globals, keys[0]);
			BinaryPrimitives.WriteUInt32LittleEndian(globals.AsSpan(4), keys[1]);
			RegionMemory memory = new RegionMemory().Map(data, image).Map(QuestBlockCipher.MixKeyGlobal, globals);
			LoggingBlockCipherHost host = new(vector.GetProperty("seed").GetUInt32(), buffers);
			if (vector.GetProperty("entry").GetInt32() == 0x006BDE7C)
				QuestBlockCipher.Encode(data, image.AsSpan(0, (int)size), memory, host);
			else
				QuestBlockCipher.Decode(data, size, memory, host);
			Assert.Equal(vector.GetProperty("dataAfterHex").GetString(), Convert.ToHexString(image).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
		}
	}

	private sealed class LoggingDataReceiveHost : IQuestDataReceiveHost
	{
		public List<uint[]> Calls { get; } = [];
		public void Copy(uint destination, uint source, uint size) => Calls.Add([1, 0, destination, source, size, 0, 0, 0]);
		public void ReportProgress(uint received, uint expected) => Calls.Add([2, 0, received, expected, 0, 0, 0, 0]);
		public void ReleaseHandle(uint handle) => Calls.Add([3, handle, 0, 0, 0, 0, 0, 0]);
		public void CreateRenderObject() => Calls.Add([4, 0, 0, 0, 0, 0, 0, 0]);
	}

	[Fact]
	public void QuestDataReceive_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BDCEC_family.json");
		Assert.Equal(13, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(0x4012D000, Convert.FromHexString(vector.GetProperty("packetHex").GetString()!))
				.Map(0x00A95BC0, globals);
			LoggingDataReceiveHost host = new();
			QuestRenderState.ReceiveChunk(vector.GetProperty("packet").GetUInt32(), memory, host);
			Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(globals).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
		}
	}

	private sealed class LoggingFileHeaderHost(uint notice, uint allocation) : IQuestFileHeaderHost
	{
		public List<uint[]> Calls { get; } = [];
		public float[] Point { get; } = new float[2];
		public uint[] Event { get; } = new uint[2];
		public uint GetText(int id) { Calls.Add([1, 0, (uint)id, 0, 0, 0, 0, 0]); return (uint)id + 0x10000; }
		public uint CreateNotice(uint text, float x, float y, int flags) { Calls.Add([2, 0, text, 0, (uint)flags, 0, 0, 0]); Point[0] = x; Point[1] = y; return notice; }
		public uint GetMessageText(int id) { Calls.Add([3, 0, (uint)id, 0, 0, 0, 0, 0]); return (uint)id + 0x20000; }
		public void SetNoticeText(uint target, uint text, int flags) => Calls.Add([4, target, text, (uint)flags, 0, 0, 0, 0]);
		public void ShowNotice(uint target) => Calls.Add([5, target, 0, 0, 0, 0, 0, 0]);
		public void PostFileEvent(int target, uint value, uint code) { Calls.Add([6, 0, (uint)target, 0, 0, 0, 0, 0]); Event[0] = value; Event[1] = code; }
		public uint Allocate(uint size) { Calls.Add([7, 0, size, 0, 0, 0, 0, 0]); return allocation; }
		public void Fill(uint destination, int value, uint size) => Calls.Add([8, 0, destination, (uint)value, size, 0, 0, 0]);
		public void ReportProgress(uint received, uint expected) => Calls.Add([9, 0, received, expected, 0, 0, 0, 0]);
	}

	[Fact]
	public void QuestFileHeader_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BD9C8_family.json");
		Assert.Equal(11, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(0x4012D000, Convert.FromHexString(vector.GetProperty("headerHex").GetString()!))
				.Map(0x00A95BC0, globals);
			LoggingFileHeaderHost host = new(vector.GetProperty("noticeHandle").GetUInt32(), vector.GetProperty("allocation").GetUInt32());
			QuestRenderState.BeginFile(vector.GetProperty("header").GetUInt32(), memory, host);
			Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(globals).ToLowerInvariant());
			// The point and event payload are passed by stack pointer in the original; compare their contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] is 2 or 6))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 2))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
			if (expected.Any(r => r[0] == 6))
				Assert.Equal(vector.GetProperty("event").EnumerateArray().Select(p => p.GetUInt32()), host.Event);
		}
	}

	private sealed class LoggingBoardHost(uint objectAddress) : IResourceHolderHost, IRenderObjectHost
	{
		public List<uint[]> Calls { get; } = [];
		public uint? Global { get; private set; }
		public void ConstructBase(byte[] instance, uint parent) => Calls.Add([1, objectAddress, parent, 0, 0, 0, 0, 0]);
		public uint AllocateObject(int size) => throw new InvalidOperationException();
		public void ReleaseHandle(uint handle) => Calls.Add([2, handle, 0, 0, 0, 0, 0, 0]);
		public void FreeBuffer(uint buffer) => Calls.Add([3, 0, buffer, 0, 0, 0, 0, 0]);
		public void DestroyBase(byte[] instance) => throw new InvalidOperationException();
		public void Free(byte[] instance) => throw new InvalidOperationException();
		public void Flush(int value) => throw new InvalidOperationException();
		public void ReleaseSharedHandles() => throw new InvalidOperationException();
		public void ResetIdleState() => throw new InvalidOperationException();
		public byte[] Resolve(uint address) => throw new InvalidOperationException();
		public void StoreGlobal(uint address, uint value)
		{
			Assert.Equal(QuestBoard.ActiveBoardGlobal, address);
			Global = value;
		}
	}

	[Fact]
	public void QuestBoardState_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BFA44_family.json");
		Assert.Equal(9, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] label = Convert.FromHexString(vector.GetProperty("labelHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(vector.GetProperty("label").GetUInt32(), label);
			LoggingBoardHost host = new(vector.GetProperty("objectAddress").GetUInt32());
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006BFA44:
					ResourceHolders.ConstructAttachedHandleObject(instance, 0x00ABC999, 0x77, 0x0D, host);
					break;
				case 0x006BFDD4:
					QuestBoard.Restart(instance, host);
					break;
				case 0x006BF22C:
					QuestBoard.CloseToList(instance, host);
					break;
				default:
					QuestBoard.CloseLabel(instance, memory, host, (child, value) => host.Calls.Add([4, child, (uint)value, 0, 0, 0, 0, 0]));
					break;
			}
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("labelAfterHex").GetString(), Convert.ToHexString(label).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("global").GetUInt32(), host.Global ?? 0x5A5A5A5A);
		}
	}

	private sealed class LoggingAttachedStepHost(bool activated, bool pressed) : IAttachedHandleStepHost
	{
		public List<uint[]> Calls { get; } = [];
		public bool IsButtonActivated(uint button) { Calls.Add([1, button, 0, 0, 0, 0, 0, 0]); return activated; }
		public int ActivePad() { Calls.Add([2, 0, 0, 0, 0, 0, 0, 0]); return 1; }
		public bool IsPressed(uint pad, uint mask) { Calls.Add([3, pad, mask, 0, 0, 0, 0, 0]); return pressed; }
		public uint GetMessage(int group, int id) { Calls.Add([4, 0, (uint)group, (uint)id, 0, 0, 0, 0]); return (uint)id + 0x50000; }
		public void SetButtonText(uint button, uint text, int flags) => Calls.Add([5, button, text, (uint)flags, 0, 0, 0, 0]);
		public void ReleaseHandle(uint handle) => Calls.Add([6, handle, 0, 0, 0, 0, 0, 0]);
		public void RunStep3(uint instance) => Calls.Add([7, instance, 0, 0, 0, 0, 0, 0]);
		public void RunStep1(uint instance) => Calls.Add([8, instance, 0, 0, 0, 0, 0, 0]);
		public void RunStep0(uint instance) => Calls.Add([9, instance, 0, 0, 0, 0, 0, 0]);
		public void InvokeCallback(uint callback, uint instance) => Calls.Add([10, 0, instance, 0, 0, 0, 0, 0]);
		public uint GetText(int id) => throw new InvalidOperationException();
		public uint CreateNotice(uint text, float x, float y, int flags) => throw new InvalidOperationException();
		public uint CreatePanel(uint text) => throw new InvalidOperationException();
	}

	[Fact]
	public void AttachedHandleSteps_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BFE24_family.json");
		Assert.Equal(18, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] mask = new byte[4];
			BinaryPrimitives.WriteUInt32LittleEndian(mask, 0x100);
			RegionMemory memory = new RegionMemory().Map(address, instance).Map(AttachedHandleSteps.ConfirmMaskGlobal, mask);
			LoggingAttachedStepHost host = new(vector.GetProperty("activated").GetInt32() != 0, vector.GetProperty("pressed").GetInt32() != 0);
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006BFE60:
					AttachedHandleSteps.Confirm(address, memory, host);
					break;
				case 0x006BFEB8:
					AttachedHandleSteps.CheckSave(address, memory, host);
					break;
				case 0x006BFFC3:
					AttachedHandleSteps.ReleaseSecondHandle(address, memory, host);
					break;
				default:
					AttachedHandleSteps.Run(address, memory, host);
					break;
			}
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
		}
	}

	private sealed class LoggingOpenCancelHost(bool activated, bool pressed, uint notice) : IAttachedHandleStepHost
	{
		public List<uint[]> Calls { get; } = [];
		public float[] Point { get; } = new float[2];
		public bool IsButtonActivated(uint button) { Calls.Add([1, button, 0, 0, 0, 0, 0, 0]); return activated; }
		public int ActivePad() { Calls.Add([2, 0, 0, 0, 0, 0, 0, 0]); return 2; }
		public bool IsPressed(uint pad, uint mask) { Calls.Add([3, pad, mask, 0, 0, 0, 0, 0]); return pressed; }
		public uint GetMessage(int group, int id) { Calls.Add([4, 0, (uint)group, (uint)id, 0, 0, 0, 0]); return (uint)id + 0x50000; }
		public void SetButtonText(uint button, uint text, int flags) => Calls.Add([5, button, text, (uint)flags, 0, 0, 0, 0]);
		public uint GetText(int id) { Calls.Add([6, 0, (uint)id, 0, 0, 0, 0, 0]); return (uint)id + 0x10000; }
		public uint CreateNotice(uint text, float x, float y, int flags) { Calls.Add([7, 0, text, 0, (uint)flags, 0, 0, 0]); Point[0] = x; Point[1] = y; return notice; }
		public uint CreatePanel(uint text) { Calls.Add([8, 0, text, 0, 0, 0, 0, 0]); return 0x4015E000; }
		public void InvokeCallback(uint callback, uint instance) => Calls.Add([9, 0, instance, 0, 0, 0, 0, 0]);
		public void ReleaseHandle(uint handle) => throw new InvalidOperationException();
		public void RunStep0(uint instance) => throw new InvalidOperationException();
		public void RunStep1(uint instance) => throw new InvalidOperationException();
		public void RunStep3(uint instance) => throw new InvalidOperationException();
	}

	[Fact]
	public void AttachedHandleOpenCancel_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C0B30_family.json");
		Assert.Equal(10, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] mask = new byte[4];
			BinaryPrimitives.WriteUInt32LittleEndian(mask, 0x200);
			RegionMemory memory = new RegionMemory().Map(address, instance).Map(AttachedHandleSteps.ConfirmMaskGlobal, mask);
			LoggingOpenCancelHost host = new(vector.GetProperty("activated").GetInt32() != 0, vector.GetProperty("pressed").GetInt32() != 0,
				vector.GetProperty("notice").GetUInt32());
			if (vector.GetProperty("entry").GetInt32() == 0x006C0B30)
				AttachedHandleSteps.Cancel(address, memory, host);
			else
				AttachedHandleSteps.Open(address, memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 7))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 7))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private class LoggingBoardStepHost(int saved, uint match, uint notice, bool idle = false, int selection = 0, bool maskBits = false) : IQuestBoardStepHost
	{
		public List<uint[]> Calls { get; } = [];
		public float[] Point { get; } = new float[2];
		public uint ActiveBoard { get; private set; } = 0x77777777;
		public uint Refresh { get; private set; } = 0x66666666;
		public int WriteSave(uint handle, uint name, uint buffer, uint size) { Calls.Add([1, 0, handle, name, buffer, size, 0, 0]); return saved; }
		public uint GetMessageText(int id) { Calls.Add([2, 0, (uint)id, 0, 0, 0, 0, 0]); return (uint)id + 0x20000; }
		public void SetNoticeText(uint subobject, uint text, int flags) => Calls.Add([3, subobject, text, (uint)flags, 0, 0, 0, 0]);
		public uint GetText(int id) { Calls.Add([4, 0, (uint)id, 0, 0, 0, 0, 0]); return (uint)id + 0x10000; }
		public uint OpenNotice(uint subobject, uint text, float x, float y) { Calls.Add([5, subobject, text, 0, 0, 0, 0, 0]); Point[0] = x; Point[1] = y; return notice; }
		public int ActivePad() { Calls.Add([6, 0, 0, 0, 0, 0, 0, 0]); return 1; }
		public bool IsPressed(uint pad, uint mask) { Calls.Add([7, pad, mask, 0, 0, 0, 0, 0]); return maskBits ? (mask & match) != 0 : mask == match; }
		public void Dismiss() => Calls.Add([8, 0, 0, 0, 0, 0, 0, 0]);
		public void FreeBuffer(uint buffer) => Calls.Add([9, 0, buffer, 0, 0, 0, 0, 0]);
		public void RefreshChild(uint child, int value) => Calls.Add([10, child, (uint)value, 0, 0, 0, 0, 0]);
		public bool IsNoticeIdle(uint subobject) { Calls.Add([11, subobject, 0, 0, 0, 0, 0, 0]); return idle; }
		public uint GetMessage(int group, int id) { Calls.Add([12, 0, (uint)group, (uint)id, 0, 0, 0, 0]); return (uint)id + 0x50000; }
		public int GetSelection(uint dialog) { Calls.Add([13, dialog, 0, 0, 0, 0, 0, 0]); return selection; }
		public void ReleaseHandle(uint handle) => Calls.Add([14, handle, 0, 0, 0, 0, 0, 0]);
		public void StoreGlobal(uint address, uint value)
		{
			if (address == QuestBoard.ActiveBoardGlobal)
				ActiveBoard = value;
			else if (address == QuestBoard.RefreshGlobal)
				Refresh = value;
			else
				throw new InvalidOperationException();
		}
	}

	[Fact]
	public void QuestBoardSave_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BEC38_family.json");
		Assert.Equal(15, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] masks = new byte[8];
			BinaryPrimitives.WriteUInt32LittleEndian(masks, 0x10);
			BinaryPrimitives.WriteUInt32LittleEndian(masks.AsSpan(4), 0x20);
			RegionMemory memory = new RegionMemory().Map(AttachedHandleSteps.ConfirmMaskGlobal, masks);
			LoggingBoardStepHost host = new(vector.GetProperty("saved").GetInt32(), vector.GetProperty("match").GetUInt32(), vector.GetProperty("notice").GetUInt32());
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006BEC38:
					QuestBoard.SaveSystem(instance, address, host);
					break;
				case 0x006BEFB8:
					QuestBoard.SaveNamed(instance, address, host);
					break;
				case 0x006BF270:
					QuestBoard.SaveSlot(instance, address, host);
					break;
				default:
					QuestBoard.AwaitDismiss(instance, memory, host);
					break;
			}
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 5))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
			Assert.Equal(vector.GetProperty("activeBoard").GetUInt32(), host.ActiveBoard);
			Assert.Equal(vector.GetProperty("refresh").GetUInt32(), host.Refresh);
		}
	}

	[Fact]
	public void QuestBoardNotice_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BEB64_family.json");
		Assert.Equal(9, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] label = Convert.FromHexString(vector.GetProperty("labelHex").GetString()!);
			byte[] masks = new byte[8];
			BinaryPrimitives.WriteUInt32LittleEndian(masks, 0x10);
			BinaryPrimitives.WriteUInt32LittleEndian(masks.AsSpan(4), 0x20);
			RegionMemory memory = new RegionMemory().Map(AttachedHandleSteps.ConfirmMaskGlobal, masks).Map(vector.GetProperty("label").GetUInt32(), label);
			LoggingBoardStepHost host = new(0, vector.GetProperty("match").GetUInt32(), vector.GetProperty("notice").GetUInt32(), vector.GetProperty("idle").GetInt32() != 0);
			if (vector.GetProperty("entry").GetInt32() == 0x006BEB64)
				QuestBoard.FinishDelete(instance, address, memory, host);
			else
				QuestBoard.AcknowledgeNotice(instance, address, memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("labelAfterHex").GetString(), Convert.ToHexString(label).ToLowerInvariant());
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 5))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
			Assert.Equal(vector.GetProperty("activeBoard").GetUInt32(), host.ActiveBoard);
		}
	}

	[Fact]
	public void QuestBoardPrompt_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BE968_family.json");
		Assert.Equal(14, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] side = Convert.FromHexString(vector.GetProperty("sideHex").GetString()!);
			byte[] masks = new byte[8];
			BinaryPrimitives.WriteUInt32LittleEndian(masks, 0x10);
			BinaryPrimitives.WriteUInt32LittleEndian(masks.AsSpan(4), 0x20);
			RegionMemory memory = new RegionMemory().Map(AttachedHandleSteps.ConfirmMaskGlobal, masks).Map(vector.GetProperty("label").GetUInt32(), side);
			LoggingBoardStepHost host = new(0, vector.GetProperty("pressed").GetUInt32(), vector.GetProperty("notice").GetUInt32(), false,
				vector.GetProperty("selection").GetInt32(), true);
			if (vector.GetProperty("entry").GetInt32() == 0x006BE968)
				QuestBoard.PromptConfirmOrCancel(instance, address, memory, host);
			else
				QuestBoard.AnswerPrompt(instance, address, memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("sideAfterHex").GetString(), Convert.ToHexString(side).ToLowerInvariant());
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 5))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
			Assert.Equal(vector.GetProperty("refresh").GetUInt32(), host.Refresh);
		}
	}

	private sealed class LoggingBoardLoadHost(uint allocation, int result) : IQuestBoardLoadHost
	{
		public List<uint[]> Calls { get; } = [];
		public byte[] Record { get; private set; } = [];
		public void FreeBuffer(uint buffer) => Calls.Add([9, 0, buffer, 0, 0, 0, 0, 0]);
		public uint Allocate(uint size) { Calls.Add([15, 0, size, 0, 0, 0, 0, 0]); return allocation; }
		public int LoadSave(uint buffer, ReadOnlySpan<byte> record)
		{
			Calls.Add([16, 0, buffer, 0, 0, 0, 0, 0]);
			Record = record.ToArray();
			return result;
		}
	}

	[Fact]
	public void QuestBoardLoad_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BF068_family.json");
		Assert.Equal(16, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			RegionMemory memory = new RegionMemory()
				.Map(vector.GetProperty("recordBase").GetUInt32(), Convert.FromHexString(vector.GetProperty("blockHex").GetString()!))
				.Map(QuestBoard.LoadKeyGlobal, Convert.FromHexString(vector.GetProperty("keyHex").GetString()!))
				.Map(QuestBoard.LoadPrefixName, Convert.FromHexString(vector.GetProperty("prefixHex").GetString()!));
			LoggingBoardLoadHost host = new(vector.GetProperty("allocation").GetUInt32(), vector.GetProperty("result").GetInt32());
			if (vector.GetProperty("entry").GetInt32() == 0x006BF068)
				QuestBoard.LoadNamed(instance, memory, host);
			else
				QuestBoard.LoadSlot(instance, memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			// The record is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 16))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			Assert.Equal(vector.GetProperty("recordHex").GetString(), Convert.ToHexString(host.Record).ToLowerInvariant());
		}
	}

	[Fact]
	public void QuestBoardSystemLoad_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BECE4_family.json");
		Assert.Equal(11, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			RegionMemory memory = new RegionMemory()
				.Map(QuestBoard.SystemLoadRecord, Convert.FromHexString(vector.GetProperty("blockHex").GetString()!))
				.Map(QuestBoard.LoadKeyGlobal, Convert.FromHexString(vector.GetProperty("keyHex").GetString()!))
				.Map(QuestBoard.LoadPrefixName, Convert.FromHexString(vector.GetProperty("prefixHex").GetString()!))
				.Map(QuestRenderState.ModeGlobal, [(byte)vector.GetProperty("mode").GetInt32(), 0, 0, 0]);
			LoggingBoardStepHost notices = new(0, 0, vector.GetProperty("notice").GetUInt32());
			LoggingBoardLoadHost host = new(vector.GetProperty("allocation").GetUInt32(), vector.GetProperty("result").GetInt32());
			QuestBoard.LoadSystem(instance, vector.GetProperty("objectAddress").GetUInt32(), memory, notices, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			// The point and the record are passed by stack pointer in the original; compare their contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] is 5 or 16))
				row[3] = 0;
			Assert.Equal(expected, notices.Calls.Concat(host.Calls));
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), notices.Point);
			Assert.Equal(vector.GetProperty("recordHex").GetString(), Convert.ToHexString(host.Record).ToLowerInvariant());
		}
	}

	[Fact]
	public void QuestBoardOpeningNotice_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BFB4C_family.json");
		Assert.Equal(9, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			LoggingBoardStepHost host = new(0, 0, vector.GetProperty("notice").GetUInt32());
			QuestBoard.ShowOpeningNotice(instance, vector.GetProperty("objectAddress").GetUInt32(), host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 5))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private sealed class LoggingBoardCheckHost(uint notice, uint match, bool real, int supported, int free, int slots, uint created, byte[] target)
		: LoggingBoardStepHost(0, match, notice), IQuestBoardCheckHost
	{
		public bool IsHandleSupported(uint handle)
		{
			if (real)
				return PsoBB.Save.SaveFileCheck.IsHandleSupported(handle);
			Calls.Add([20, 0, handle, 0, 0, 0, 0, 0]);
			return supported != 0;
		}
		public int FreeBlocks(uint handle, int skip)
		{
			if (real)
				return PsoBB.Save.SaveFileCheck.FreeBlocks(handle, skip);
			Calls.Add([21, 0, handle, (uint)skip, 0, 0, 0, 0]);
			return free;
		}
		public int FreeSlots(int card)
		{
			if (real)
				return PsoBB.Save.SystemSave.FreeSlots();
			Calls.Add([22, 0, (uint)card, 0, 0, 0, 0, 0]);
			return slots;
		}
		public uint CreatePanel(uint text) { Calls.Add([23, 0, text, 0, 0, 0, 0, 0]); return text + 0x30000; }
		public void ConstructBase(byte[] instance, uint parent) => Calls.Add([1, created, parent, 0, 0, 0, 0, 0]);
		public uint AllocateObject(int size) { Calls.Add([24, 0, (uint)size, 0, 0, 0, 0, 0]); return created; }
		public byte[] Resolve(uint address) => address == created ? target : throw new InvalidOperationException();
	}

	[Fact]
	public void QuestBoardCheckSpace_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BF6B8_family.json");
		Assert.Equal(13, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] target = Convert.FromHexString(vector.GetProperty("createdHex").GetString()!);
			byte[] masks = new byte[8];
			BinaryPrimitives.WriteUInt32LittleEndian(masks, 0x10);
			BinaryPrimitives.WriteUInt32LittleEndian(masks.AsSpan(4), 0x20);
			RegionMemory memory = new RegionMemory().Map(AttachedHandleSteps.ConfirmMaskGlobal, masks).Map(QuestBoard.AttachedKindGlobal, [0x0D, 0, 0, 0]);
			LoggingBoardCheckHost host = new(vector.GetProperty("notice").GetUInt32(), vector.GetProperty("match").GetUInt32(), vector.GetProperty("real").GetBoolean(),
				vector.GetProperty("supported").GetInt32(), vector.GetProperty("free").GetInt32(), vector.GetProperty("slots").GetInt32(),
				vector.GetProperty("created").GetUInt32(), target);
			QuestBoard.CheckSpace(instance, vector.GetProperty("objectAddress").GetUInt32(), memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("createdAfterHex").GetString(), Convert.ToHexString(target).ToLowerInvariant());
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 5))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	[Fact]
	public void QuestBoardConfirmOrBack_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BFA90_family.json");
		Assert.Equal(4, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] masks = new byte[8];
			BinaryPrimitives.WriteUInt32LittleEndian(masks, 0x10);
			BinaryPrimitives.WriteUInt32LittleEndian(masks.AsSpan(4), 0x20);
			RegionMemory memory = new RegionMemory().Map(AttachedHandleSteps.ConfirmMaskGlobal, masks);
			LoggingBoardStepHost host = new(0, vector.GetProperty("match").GetUInt32(), vector.GetProperty("notice").GetUInt32());
			QuestBoard.ConfirmOrBack(instance, vector.GetProperty("objectAddress").GetUInt32(), memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 5))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	[Fact]
	public void QuestBoardFinish_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C0C08_family.json");
		Assert.Equal(14, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] label = Convert.FromHexString(vector.GetProperty("labelHex").GetString()!);
			byte[] linked = Convert.FromHexString(vector.GetProperty("linkedHex").GetString()!);
			byte[] finished = [0x5A, 0x5A, 0x5A, 0x5A];
			int[] counts = vector.GetProperty("counts").EnumerateArray().Select(c => c.GetInt32()).ToArray();
			RegionMemory memory = new RegionMemory().Map(vector.GetProperty("label").GetUInt32(), label).Map(0x4012C400, linked)
				.Map(QuestRenderState.FinishedFlag, finished).Map(QuestRenderState.LinkedObjectGlobal, BitConverter.GetBytes(vector.GetProperty("linked").GetUInt32()))
				.Map(QuestBoard.NamedLoadRecord + 0x24, BitConverter.GetBytes(counts[0]))
				.Map(QuestBoard.SlotLoadRecord + 0x24, BitConverter.GetBytes(counts[1]))
				.Map(QuestBoard.SystemLoadRecord + 0x24, BitConverter.GetBytes(counts[2]));
			LoggingBoardStepHost host = new(0, 0, vector.GetProperty("notice").GetUInt32());
			JsonElement measuredElement = vector.GetProperty("measured");
			Queue<int>? measured = measuredElement.ValueKind == JsonValueKind.Null ? null : new(measuredElement.EnumerateArray().Select(m => m.GetInt32()));
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006C0C08:
					QuestBoard.ReturnToMenu(instance, address, memory, host);
					break;
				case 0x006C0CC8:
					QuestBoard.Resume(instance, address, memory, host);
					break;
				default:
					QuestBoard.MeasureSaves(instance, memory, (card, flags, size) =>
					{
						if (measured is null)
							return PsoBB.Save.SaveFileCheck.FileBlocks(card, flags, size);
						host.Calls.Add([25, 0, (uint)card, (uint)flags, (uint)size, 0, 0, 0]);
						return measured.Dequeue();
					});
					break;
			}
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("labelAfterHex").GetString(), Convert.ToHexString(label).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("linkedAfterHex").GetString(), Convert.ToHexString(linked).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("finished").GetString(), Convert.ToHexString(finished).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("refresh").GetUInt32(), host.Refresh);
			// The point is passed by stack pointer in the original; compare its contents instead.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] == 5))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private sealed class LoggingBoardDispatchHost(uint notice, uint supported, IEnumerable<int> results) : LoggingBoardStepHost(0, 0, notice), IQuestBoardDispatchHost
	{
		// Past the listed results the original reads zeroed scratch, so a missing entry is 0.
		private readonly Queue<int> results = new(results);
		public List<string> Names { get; } = [];
		public bool IsHandleSupported(uint handle) { Calls.Add([20, 0, handle, 0, 0, 0, 0, 0]); return ((supported >> (int)handle) & 1) != 0; }
		public int CheckFile(uint handle, string name) { Calls.Add([26, 0, handle, 0, 0, 0, 0, 0]); Names.Add(name); return results.TryDequeue(out int result) ? result : 0; }
		public void RunStep(uint state) => Calls.Add([100 + state, 0, 0, 0, 0, 0, 0, 0]);
	}

	[Fact]
	public void QuestBoardUpdate_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006BE3B8_family.json");
		Assert.Equal(40, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] dialog = Convert.FromHexString(vector.GetProperty("dialogHex").GetString()!);
			byte[] refresh = BitConverter.GetBytes(vector.GetProperty("refresh").GetUInt32());
			RegionMemory memory = new RegionMemory().Map(vector.GetProperty("dialog").GetUInt32(), dialog)
				.Map(QuestBoard.HoldGlobal, BitConverter.GetBytes(vector.GetProperty("hold").GetUInt32()))
				.Map(QuestBoard.RefreshGlobal, refresh);
			LoggingBoardDispatchHost host = new(vector.GetProperty("notice").GetUInt32(), vector.GetProperty("supported").GetUInt32(),
				vector.GetProperty("results").EnumerateArray().Select(r => r.GetInt32()));
			QuestBoard.Update(instance, vector.GetProperty("objectAddress").GetUInt32(), memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("dialogAfterHex").GetString(), Convert.ToHexString(dialog).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("refreshAfter").GetUInt32(), BitConverter.ToUInt32(refresh));
			// Text and names are passed by pointer in the original; compare names separately.
			uint[][] expected = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in expected.Where(r => r[0] is 5 or 26))
				row[3] = 0;
			Assert.Equal(expected, host.Calls);
			Assert.Equal(vector.GetProperty("names").EnumerateArray().Select(n => n.GetString()!), host.Names);
			if (expected.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private sealed class LoggingBufferedSaveHost(uint notice, int[]? results) : IBufferedSaveHost
	{
		public List<uint[]> Calls { get; } = [];
		public float[] Point { get; } = new float[2];
		public int Probe(uint name) => Stubbed(30, name, 0) ?? PsoBB.Save.SaveFileCheck.Probe(name);
		public int FreeBlocks(uint handle, int skip) => Stubbed(31, handle, 1, (uint)skip) ?? PsoBB.Save.SaveFileCheck.FreeBlocks(handle, skip);
		public int BuildMode(uint handle) => Stubbed(32, handle, 2) ?? PsoBB.Save.SystemSave.BuildMode();
		public int FreeSlots(uint handle) => Stubbed(33, handle, 3) ?? PsoBB.Save.SystemSave.FreeSlots();
		public uint OpenNotice(uint subobject, uint text, float x, float y) { Calls.Add([5, subobject, text, 0, 0, 0, 0, 0]); Point[0] = x; Point[1] = y; return notice; }
		public void SetNoticeText(uint subobject, uint text, int flags) => Calls.Add([3, subobject, text, (uint)flags, 0, 0, 0, 0]);

		private int? Stubbed(uint ident, uint first, int result, uint second = 0)
		{
			if (results is null)
				return null;
			Calls.Add([ident, 0, first, second, 0, 0, 0, 0]);
			return results[result];
		}
	}

	[Fact]
	public void BufferedSave_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C0978_family.json");
		Assert.Equal(47, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] other = Convert.FromHexString(vector.GetProperty("otherHex").GetString()!);
			byte[] size = BitConverter.GetBytes(0x55555555u);
			RegionMemory memory = new RegionMemory().Map(address, instance).Map(0x4012C000, other)
				.Map(ResourceHolders.RenderObjectGlobal, BitConverter.GetBytes(vector.GetProperty("live").GetUInt32()))
				.Map(BufferedSave.SaveSizeGlobal, size);
			JsonElement resultsElement = vector.GetProperty("results");
			LoggingBufferedSaveHost host = new(vector.GetProperty("notice").GetUInt32(),
				resultsElement.ValueKind == JsonValueKind.Null ? null : resultsElement.EnumerateArray().Select(r => r.GetInt32()).ToArray());
			int[] args = vector.GetProperty("args").EnumerateArray().Select(a => a.GetInt32()).ToArray();
			PsoBB.Save.SaveFileCheck.LastStatus = 0x7B;
			int expected = vector.GetProperty("returned").GetInt32();
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006C009C:
					BufferedSave.Step(instance, state => host.Calls.Add([100 + state, address, 0, 0, 0, 0, 0, 0]));
					break;
				case 0x006C00B4:
					Assert.Equal(expected, BufferedSave.NeededBlocks(memory));
					break;
				case 0x006C00C8:
					Assert.Equal(expected, BufferedSave.NeededSlots(memory));
					break;
				case 0x006C00DC:
					Assert.Equal(expected, BufferedSave.MissingBlocks(memory, host));
					break;
				case 0x006C0114:
					Assert.Equal(expected, BufferedSave.MeasureSave(memory, args[0], args[1], args[2]));
					break;
				case 0x006C0978:
					Assert.Equal(expected, BufferedSave.CheckSpace(instance, address, memory, host));
					break;
				case 0x006C0A00:
					BufferedSave.ShowNotice(instance, address, (uint)args[0], host);
					break;
				default:
					BufferedSave.MoveToClose(instance);
					break;
			}
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("size").GetUInt32(), BitConverter.ToUInt32(size));
			Assert.Equal(vector.GetProperty("status").GetInt32(), PsoBB.Save.SaveFileCheck.LastStatus);
			// The notice's opening text and point are stack pointers in the original; compare the point's contents instead.
			uint[][] calls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in calls.Where(r => r[0] == 5))
			{
				row[2] = 0;
				row[3] = 0;
			}
			Assert.Equal(calls, host.Calls);
			if (calls.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private sealed class LoggingBufferedSaveStepHost(uint notice, int[] settings) : IBufferedSaveStepHost
	{
		public List<uint[]> Calls { get; } = [];
		public float[] Point { get; } = new float[2];
		public int Probe(uint name) => throw new InvalidOperationException();
		public int FreeBlocks(uint handle, int skip) => throw new InvalidOperationException();
		public int BuildMode(uint handle) => throw new InvalidOperationException();
		public int FreeSlots(uint handle) => throw new InvalidOperationException();
		public uint OpenNotice(uint subobject, uint text, float x, float y) { Calls.Add([5, subobject, text, 0, 0, 0, 0, 0]); Point[0] = x; Point[1] = y; return notice; }
		public void SetNoticeText(uint subobject, uint text, int flags) => Calls.Add([3, subobject, text, (uint)flags, 0, 0, 0, 0]);
		public ulong DeviceHandle(int index) { Calls.Add([40, 0, (uint)index, 0, 0, 0, 0, 0]); return 0x5566778811223344; }
		public int WriteFile(ulong device, uint record, uint name, uint buffer, uint size) { Calls.Add([41, 0, (uint)device, (uint)(device >> 32), record, name, buffer, size]); return settings[0]; }
		public uint GetMessage(int group, int id) { Calls.Add([12, 0, (uint)group, (uint)id, 0, 0, 0, 0]); return (uint)id + 0x50000; }
		public void FreeBuffer(uint buffer) => Calls.Add([9, 0, buffer, 0, 0, 0, 0, 0]);
		public void ResetResources() => Calls.Add([42, 0, 0, 0, 0, 0, 0, 0]);
		public void Dismiss() => Calls.Add([43, 0, 0, 0, 0, 0, 0, 0]);
		public bool IsNoticeIdle(uint notice) { Calls.Add([44, notice, 0, 0, 0, 0, 0, 0]); return settings[1] != 0; }
		public int ActivePad() { Calls.Add([6, 0, 0, 0, 0, 0, 0, 0]); return settings[2]; }
		public bool IsPressed(uint pad, uint mask) { Calls.Add([7, pad, mask, 0, 0, 0, 0, 0]); return mask == (uint)settings[3]; }
	}

	[Fact]
	public void BufferedSaveSteps_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C02E8_family.json");
		Assert.Equal(20, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] linked = Convert.FromHexString(vector.GetProperty("linkedHex").GetString()!);
			byte[] active = BitConverter.GetBytes(0x77777777u);
			byte[] refresh = BitConverter.GetBytes(0x66666666u);
			RegionMemory memory = new RegionMemory().Map(0x4012C400, linked)
				.Map(QuestRenderState.LinkedObjectGlobal, BitConverter.GetBytes(vector.GetProperty("linked").GetUInt32()))
				.Map(QuestBoard.ActiveBoardGlobal, active).Map(QuestBoard.RefreshGlobal, refresh)
				.Map(AttachedHandleSteps.ConfirmMaskGlobal, BitConverter.GetBytes(0x10u)).Map(BufferedSave.DismissMaskGlobal, BitConverter.GetBytes(0x20u));
			LoggingBufferedSaveStepHost host = new(vector.GetProperty("notice").GetUInt32(), vector.GetProperty("settings").EnumerateArray().Select(s => s.GetInt32()).ToArray());
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006C02E8:
					BufferedSave.WriteSlot(instance, address, memory, host);
					break;
				case 0x006C058C:
					BufferedSave.WriteSystem(instance, memory, host);
					break;
				case 0x006C0668:
					BufferedSave.Finish(instance, memory, host);
					break;
				case 0x006C06CC:
					BufferedSave.Dismiss(instance, host);
					break;
				case 0x006C06E0:
					BufferedSave.AwaitNotice(instance, memory, host);
					break;
				default:
					Assert.Equal(vector.GetProperty("returned").GetInt32() != 0, BufferedSave.IsAdvancePressed(memory, host));
					break;
			}
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("linkedAfterHex").GetString(), Convert.ToHexString(linked).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("active").GetUInt32(), BitConverter.ToUInt32(active));
			Assert.Equal(vector.GetProperty("refresh").GetUInt32(), BitConverter.ToUInt32(refresh));
			// The notice's opening text and point are stack pointers in the original; compare the point's contents instead.
			uint[][] calls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in calls.Where(r => r[0] == 5))
			{
				row[2] = 0;
				row[3] = 0;
			}
			Assert.Equal(calls, host.Calls);
			if (calls.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private sealed class LoggingBufferedSaveBuildHost(uint notice, uint buffer, int[] settings) : IBufferedSaveBuildHost
	{
		public List<uint[]> Calls { get; } = [];
		public float[] Point { get; } = new float[2];
		public uint[] Encoded { get; } = new uint[2];
		public int Probe(uint name) { Calls.Add([30, 0, name, 0, 0, 0, 0, 0]); return settings[0]; }
		public int FreeBlocks(uint handle, int skip) { Calls.Add([31, 0, handle, (uint)skip, 0, 0, 0, 0]); return settings[1]; }
		public int BuildMode(uint handle) => PsoBB.Save.SystemSave.BuildMode();
		public int FreeSlots(uint handle) { Calls.Add([33, 0, handle, 0, 0, 0, 0, 0]); return settings[3]; }
		public uint OpenNotice(uint subobject, uint text, float x, float y) { Calls.Add([5, subobject, text, 0, 0, 0, 0, 0]); Point[0] = x; Point[1] = y; return notice; }
		public void SetNoticeText(uint subobject, uint text, int flags) => Calls.Add([3, subobject, text, (uint)flags, 0, 0, 0, 0]);
		public ulong DeviceHandle(int index) { Calls.Add([40, 0, (uint)index, 0, 0, 0, 0, 0]); return 0x5566778811223344; }
		public int WriteFile(ulong device, uint record, uint name, uint buffer, uint size) => throw new InvalidOperationException();
		public uint GetMessage(int group, int id) { Calls.Add([12, 0, (uint)group, (uint)id, 0, 0, 0, 0]); return (uint)id + 0x50000; }
		public void FreeBuffer(uint buffer) => throw new InvalidOperationException();
		public void ResetResources() => throw new InvalidOperationException();
		public void Dismiss() => throw new InvalidOperationException();
		public bool IsNoticeIdle(uint notice) => throw new InvalidOperationException();
		public int ActivePad() => throw new InvalidOperationException();
		public bool IsPressed(uint pad, uint mask) => throw new InvalidOperationException();
		public uint Allocate(uint size) { Calls.Add([46, 0, size, 0, 0, 0, 0, 0]); return buffer; }
		public void Encode(uint buffer, uint size) { Calls.Add([45, 0, 0, 0, 0, 0, 0, 0]); Encoded[0] = buffer; Encoded[1] = size; }
	}

	[Fact]
	public void BufferedSaveBuild_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C0830_family.json");
		Assert.Equal(10, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			uint bufferAddress = vector.GetProperty("buffer").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] linked = Convert.FromHexString(vector.GetProperty("linkedHex").GetString()!);
			byte[] buffer = Convert.FromHexString(vector.GetProperty("bufferHex").GetString()!);
			byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(address, instance).Map(0x4012C400, linked).Map(bufferAddress, buffer)
				.Map(0x40152000, Convert.FromHexString(vector.GetProperty("part1Hex").GetString()!))
				.Map(0x40153000, Convert.FromHexString(vector.GetProperty("part2Hex").GetString()!))
				.Map(QuestBoard.SystemLoadRecord, globals)
				.Map(QuestRenderState.LinkedObjectGlobal, BitConverter.GetBytes(vector.GetProperty("linked").GetUInt32()));
			LoggingBufferedSaveBuildHost host = new(vector.GetProperty("notice").GetUInt32(), bufferAddress,
				vector.GetProperty("settings").EnumerateArray().Select(s => s.GetInt32()).ToArray());
			if (vector.GetProperty("entry").GetInt32() == 0x006C0830)
				BufferedSave.BuildBuffer(instance, memory, host);
			else
				BufferedSave.Start(instance, address, memory, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("linkedAfterHex").GetString(), Convert.ToHexString(linked).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("bufferAfterHex").GetString(), Convert.ToHexString(buffer).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(globals).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("encoded").EnumerateArray().Select(e => e.GetUInt32()), host.Encoded);
			// The notice's opening text and point are stack pointers in the original; compare the point's contents instead.
			uint[][] calls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in calls.Where(r => r[0] == 5))
			{
				row[2] = 0;
				row[3] = 0;
			}
			Assert.Equal(calls, host.Calls);
			if (calls.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private sealed class LoggingBufferedSaveSubmitHost(uint notice, int[] settings) : IBufferedSaveStepHost, IQuestBoardLoadHost
	{
		public List<uint[]> Calls { get; } = [];
		public float[] Point { get; } = new float[2];
		public byte[]? Request { get; private set; }
		public int Probe(uint name) => throw new InvalidOperationException();
		public int FreeBlocks(uint handle, int skip) => throw new InvalidOperationException();
		public int BuildMode(uint handle) => throw new InvalidOperationException();
		public int FreeSlots(uint handle) => throw new InvalidOperationException();
		public uint OpenNotice(uint subobject, uint text, float x, float y) { Calls.Add([5, subobject, text, 0, 0, 0, 0, 0]); Point[0] = x; Point[1] = y; return notice; }
		public void SetNoticeText(uint subobject, uint text, int flags) => Calls.Add([3, subobject, text, (uint)flags, 0, 0, 0, 0]);
		public ulong DeviceHandle(int index) => throw new InvalidOperationException();
		public int WriteFile(ulong device, uint record, uint name, uint buffer, uint size) => throw new InvalidOperationException();
		public uint GetMessage(int group, int id) { Calls.Add([12, 0, (uint)group, (uint)id, 0, 0, 0, 0]); return (uint)id + 0x50000; }
		public void FreeBuffer(uint buffer) => Calls.Add([9, 0, buffer, 0, 0, 0, 0, 0]);
		public void ResetResources() => throw new InvalidOperationException();
		public void Dismiss() => throw new InvalidOperationException();
		public bool IsNoticeIdle(uint notice) => throw new InvalidOperationException();
		public int ActivePad() => throw new InvalidOperationException();
		public bool IsPressed(uint pad, uint mask) => throw new InvalidOperationException();
		public uint Allocate(uint size) { Calls.Add([46, 0, size, 0, 0, 0, 0, 0]); return (uint)settings[0]; }
		public int LoadSave(uint buffer, ReadOnlySpan<byte> record) { Calls.Add([47, 0, buffer, 0, 0, 0, 0, 0]); Request = record.ToArray(); return settings[1]; }
	}

	[Fact]
	public void BufferedSaveSubmit_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C0168_family.json");
		Assert.Equal(15, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] active = BitConverter.GetBytes(0x77777777u);
			RegionMemory memory = new RegionMemory().Map(QuestBoard.SystemLoadRecord, Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!))
				.Map(QuestBoard.LoadKeyGlobal, Convert.FromHexString(vector.GetProperty("keyHex").GetString()!))
				.Map(QuestBoard.LoadPrefixName, Convert.FromHexString(vector.GetProperty("prefixHex").GetString()!))
				.Map(QuestBoard.ActiveBoardGlobal, active);
			LoggingBufferedSaveSubmitHost host = new(vector.GetProperty("notice").GetUInt32(), vector.GetProperty("settings").EnumerateArray().Select(s => s.GetInt32()).ToArray());
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006C0168:
					BufferedSave.SubmitSlot(instance, memory, host);
					break;
				case 0x006C040C:
					BufferedSave.SubmitSystem(instance, memory, host);
					break;
				case 0x006C0364:
					BufferedSave.FinishSlot(instance, address, memory, host);
					break;
				default:
					BufferedSave.FinishSystem(instance, address, memory, host);
					break;
			}
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("active").GetUInt32(), BitConverter.ToUInt32(active));
			JsonElement request = vector.GetProperty("requestHex");
			Assert.Equal(request.ValueKind == JsonValueKind.Null ? null : request.GetString(), host.Request is null ? null : Convert.ToHexString(host.Request).ToLowerInvariant());
			// The request, the notice's opening text and its point are stack pointers in the original; compare contents instead.
			uint[][] calls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
			foreach (uint[] row in calls.Where(r => r[0] is 5 or 47))
			{
				if (row[0] == 5)
					row[2] = 0;
				row[3] = 0;
			}
			Assert.Equal(calls, host.Calls);
			if (calls.Any(r => r[0] == 5))
				Assert.Equal(vector.GetProperty("point").EnumerateArray().Select(p => p.GetSingle()), host.Point);
		}
	}

	private sealed class LoggingQuestFlagEditorHost(int[] settings) : IBufferedSavePromptHost, IQuestFlagEditorHost
	{
		public List<uint[]> Calls { get; } = [];
		public uint GetText(int id) { Calls.Add([50, 0, (uint)id, 0, 0, 0, 0, 0]); return (uint)id + 0x10000; }
		public uint CreatePanel(uint text) { Calls.Add([51, 0, text, 0, 0, 0, 0, 0]); return (uint)settings[0]; }
		public int GetSelection(uint dialog) { Calls.Add([52, dialog, 0, 0, 0, 0, 0, 0]); return settings[1]; }
		public void ReleaseHandle(uint handle) => Calls.Add([53, handle, 0, 0, 0, 0, 0, 0]);
		public bool IsPressed(uint pad, uint mask) { Calls.Add([7, pad, mask, 0, 0, 0, 0, 0]); return mask == (uint)settings[3]; }
		public int GetFlag(int index) { Calls.Add([57, 0, (uint)index, 0, 0, 0, 0, 0]); return settings[2]; }
		public void SetFlag(int index) => Calls.Add([58, 0, (uint)index, 0, 0, 0, 0, 0]);
		public void ClearFlag(int index) => Calls.Add([59, 0, (uint)index, 0, 0, 0, 0, 0]);
		public bool IsHeld(uint pad, uint mask) => throw new InvalidOperationException();
		public bool IsReleased(uint pad, uint mask) => throw new InvalidOperationException();
		public void PreparePads() => throw new InvalidOperationException();
		public void PollPads() => throw new InvalidOperationException();
		public void FinishPads() => throw new InvalidOperationException();
	}

	[Fact]
	public void QuestFlagEditor_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C1004_family.json");
		Assert.Equal(21, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] panel = new byte[0x100];
			BinaryPrimitives.WriteUInt16LittleEndian(panel.AsSpan(0x84), vector.GetProperty("panelWord").GetUInt16());
			RegionMemory memory = new RegionMemory().Map(vector.GetProperty("panel").GetUInt32(), panel)
				.Map(AttachedHandleSteps.ConfirmMaskGlobal, BitConverter.GetBytes(0x10u));
			LoggingQuestFlagEditorHost host = new(vector.GetProperty("settings").EnumerateArray().Select(s => s.GetInt32()).ToArray());
			uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
			Action<byte[]> destroyBase = o => { Assert.Same(instance, o); host.Calls.Add([55, address, 0, 0, 0, 0, 0, 0]); };
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006C076C:
					BufferedSave.AwaitPrompt(instance, memory, host);
					break;
				case 0x006C1004:
					QuestFlagEditor.Construct(instance, stack[0], vector.GetProperty("defaultWord").GetUInt32(),
						(o, arg) => { Assert.Same(instance, o); host.Calls.Add([54, address, arg, 0, 0, 0, 0, 0]); });
					break;
				case 0x006C0FB4:
					QuestFlagEditor.Destroy(instance, destroyBase);
					break;
				case 0x006C0F90:
					QuestFlagEditor.DeletingDestroy(instance, unchecked((int)stack[0]), destroyBase,
						o => { Assert.Same(instance, o); host.Calls.Add([56, 0, address, 0, 0, 0, 0, 0]); });
					break;
				default:
					QuestFlagEditor.Toggle(instance, memory, host);
					break;
			}
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class LoggingQuestFlagEditorStepHost(int[] settings) : IQuestFlagEditorHost
	{
		public List<uint[]> Calls { get; } = [];
		public bool IsPressed(uint pad, uint mask) { Calls.Add([7, pad, mask, 0, 0, 0, 0, 0]); return (mask & (uint)settings[3]) != 0; }
		public bool IsHeld(uint pad, uint mask) { Calls.Add([60, pad, mask, 0, 0, 0, 0, 0]); return (mask & (uint)settings[4]) != 0; }
		public bool IsReleased(uint pad, uint mask) { Calls.Add([61, pad, mask, 0, 0, 0, 0, 0]); return (mask & (uint)settings[5]) != 0; }
		public int GetFlag(int index) { Calls.Add([57, 0, (uint)index, 0, 0, 0, 0, 0]); return settings[2]; }
		public void SetFlag(int index) => Calls.Add([58, 0, (uint)index, 0, 0, 0, 0, 0]);
		public void ClearFlag(int index) => Calls.Add([59, 0, (uint)index, 0, 0, 0, 0, 0]);
		public void PreparePads() => Calls.Add([62, 0, 0, 0, 0, 0, 0, 0]);
		public void PollPads() => Calls.Add([63, 0, 0, 0, 0, 0, 0, 0]);
		public void FinishPads() => Calls.Add([64, 0, 0, 0, 0, 0, 0, 0]);
	}

	[Fact]
	public void QuestFlagEditorSteps_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C1070_family.json");
		Assert.Equal(31, vectors.Length);
		RegionMemory memory = new();
		foreach ((uint address, uint mask) in new[] { (0x00A0F664u, 0x4u), (0x00A0F668u, 0x8u), (0x00A0F66Cu, 0x10u), (0x00A0F670u, 0x20u),
			(0x00A0F674u, 0x40u), (0x00A0F684u, 0x1u), (0x00A0F688u, 0x2u) })
			memory.Map(address, BitConverter.GetBytes(mask));
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			LoggingQuestFlagEditorStepHost host = new(vector.GetProperty("settings").EnumerateArray().Select(s => s.GetInt32()).ToArray());
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006C1070:
					QuestFlagEditor.Navigate(instance, memory, host);
					break;
				case 0x006C1304:
					QuestFlagEditor.Draw(instance, host);
					break;
				default:
					QuestFlagEditor.Update(instance, memory, host);
					break;
			}
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
		}
	}

	private sealed class LoggingLoadedFileHost(uint[] settings) : ILoadedFileHost
	{
		public List<uint[]> Calls { get; } = [];
		public uint FileSize(uint name) { Calls.Add([70, 0, name, 0, 0, 0, 0, 0]); return settings[0]; }
		public uint Allocate(uint size) { Calls.Add([71, 0, size, 0, 0, 0, 0, 0]); return settings[1]; }
		public uint LoadFile(uint name, uint buffer) { Calls.Add([72, 0, name, buffer, 0, 0, 0, 0]); return settings[2]; }
		public void Free(uint address) => Calls.Add([73, 0, address, 0, 0, 0, 0, 0]);
	}

	[Fact]
	public void LoadedFile_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C144C_family.json");
		Assert.Equal(32, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(vector.GetProperty("buffer").GetUInt32(), Convert.FromHexString(vector.GetProperty("headerHex").GetString()!))
				.Map(vector.GetProperty("name").GetUInt32(), Convert.FromHexString(vector.GetProperty("nameHex").GetString()!));
			LoggingLoadedFileHost host = new(vector.GetProperty("settings").EnumerateArray().Select(s => s.GetUInt32()).ToArray());
			uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
			uint ecx = vector.GetProperty("ecx").GetUInt32();
			uint? returned = null;
			switch (vector.GetProperty("entry").GetInt32())
			{
				case 0x006C1408:
					LoadedFile.DeletingDestroy(instance, (int)stack[0], o => { Assert.Same(instance, o); host.Calls.Add([73, 0, address, 0, 0, 0, 0, 0]); });
					break;
				case 0x006C142C:
					LoadedFile.Destroy(instance);
					break;
				case 0x006C1434:
					LoadedFile.Construct(instance);
					break;
				case 0x006C144C:
					returned = (uint)LoadedFile.Load(instance, stack[0], memory, host);
					break;
				case 0x006C14C8:
					returned = (uint)LoadedFile.Measure(instance, stack[0], host);
					break;
				case 0x006C14F4:
					returned = (uint)LoadedFile.AllocateBuffer(instance, host);
					break;
				case 0x006C151C:
					returned = (uint)LoadedFile.ReadBuffer(instance, stack[0], host);
					break;
				case 0x006C1554:
					LoadedFile.FreeBuffer(instance, host);
					break;
				case 0x006C1570:
					LoadedFile.SetHeader(instance);
					break;
				case 0x006C1578:
					LoadedFile.SetData(instance, memory);
					break;
				case 0x006C158C:
					LoadedFile.SetName(instance, stack[0], memory);
					break;
				case 0x006C15E0:
					LoadedFile.Unload(instance, host);
					break;
				case 0x006C15F4:
					returned = unchecked((uint)LoadedFile.Count(instance, memory));
					break;
				case 0x006C1610:
					LoadedFile.Clear(instance);
					break;
				case 0x006C1644:
					returned = LoadedFile.RecordCount(memory, ecx);
					break;
				case 0x006C1650:
					returned = LoadedFile.DataStart(memory, ecx);
					break;
				case 0x006C165C:
					returned = LoadedFile.Signature(memory, ecx);
					break;
				case 0x006C1698:
					returned = LoadedFile.Version(memory, ecx);
					break;
				default:
					returned = LoadedFile.ReadBigEndian(memory, stack[0]);
					break;
			}
			if (returned is uint value)
				Assert.Equal(vector.GetProperty("returned").GetUInt32(), value);
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
		}
	}

	[Fact]
	public void CharacterSlots_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C1A08_family.json");
		Assert.Equal(22, vectors.Length);
		(byte[]? load, byte[]? system, int slot, byte[]? block) = (CharacterSaveLoad.LoadBuffer, CharacterSaveLoad.SystemRecord, CharacterSaveLoad.Slot, SystemSave.SaveBlock);
		try
		{
			foreach (JsonElement vector in vectors)
			{
				byte[] record = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
				CharacterSaveLoad.Slot = vector.GetProperty("slot").GetInt32();
				CharacterSaveLoad.LoadBuffer = vector.GetProperty("attachSlots").GetBoolean() ? Convert.FromHexString(vector.GetProperty("slotsHex").GetString()!) : null;
				CharacterSaveLoad.SystemRecord = vector.GetProperty("attachSystem").GetBoolean() ? record : null;
				SystemSave.SaveBlock = Convert.FromHexString(vector.GetProperty("blockHex").GetString()!);
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint expected = vector.GetProperty("returned").GetUInt32();
				switch (vector.GetProperty("entry").GetInt32())
				{
					case 0x006C1A08:
						CharacterSlots.ClearUnitEquipFlags(record);
						break;
					case 0x006C1A5C:
						Assert.Equal(expected, CharacterSlots.SystemChunkAddress(vector.GetProperty("ecx").GetUInt32()));
						break;
					case 0x006C1A70:
						Assert.Equal(expected, (uint)CharacterSlots.SaveTime());
						break;
					case 0x006C1BA4:
						Assert.Equal(expected, CharacterSlots.IsSlotUsed((int)stack[0]) ? 1u : 0u);
						break;
					case 0x006C1EDC:
						Assert.Equal(expected, (uint)CharacterSlots.SystemWord4());
						break;
					case 0x006C1EEC:
						Assert.Equal(expected, (uint)CharacterSlots.NextSystemSerial());
						break;
					default:
						Assert.Equal(expected, SaveChecksum.Crc32(Convert.FromHexString(vector.GetProperty("dataHex").GetString()!).AsSpan(0, (int)stack[1])));
						break;
				}
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Convert.ToHexString(record).ToLowerInvariant());
			}
		}
		finally
		{
			(CharacterSaveLoad.LoadBuffer, CharacterSaveLoad.SystemRecord, CharacterSaveLoad.Slot, SystemSave.SaveBlock) = (load, system, slot, block);
		}
	}

	[Fact]
	public void CharacterSlotWrites_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C26E4_family.json");
		Assert.Equal(29, vectors.Length);
		(byte[]? load, byte[]? system, byte[]? player) = (CharacterSaveLoad.LoadBuffer, CharacterSaveLoad.SystemRecord, CharacterSaveLoad.PlayerRecord);
		static void AssertChanged(byte[] before, byte[] after, JsonElement expected)
		{
			int[][] changed = Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).Select(i => new[] { i, (int)after[i] }).ToArray();
			Assert.Equal(expected.EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()), changed);
		}
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int count = vector.GetProperty("count").GetInt32();
				byte[] image = Enumerable.Range(0, CharacterSaveLoad.SaveLength).Select(i => (byte)((i * 7 + 3) & 0xFF)).ToArray();
				BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(CharacterSlots.SaveCountOffset), count);
				byte[] record = Enumerable.Range(0, 0x2A00).Select(i => (byte)((i * 11 + 5) & 0xFF)).ToArray();
				record[0] = (byte)count;
				byte[] imageBefore = image.ToArray(), recordBefore = record.ToArray();
				byte[] item = Convert.FromHexString(vector.GetProperty("itemHex").GetString()!);
				CharacterSaveLoad.LoadBuffer = vector.GetProperty("attachLoad").GetBoolean() ? image : null;
				CharacterSaveLoad.SystemRecord = vector.GetProperty("attachSystem").GetBoolean() ? record : null;
				CharacterSaveLoad.PlayerRecord = vector.GetProperty("attachPlayer").GetBoolean() ? record : null;
				uint expected = vector.GetProperty("returned").GetUInt32();
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x006C26E4:
						CharacterSlots.IncrementSaveCount();
						break;
					case 0x006C26FC:
						CharacterSlots.Seal(image);
						Assert.Equal(expected, BinaryPrimitives.ReadUInt32LittleEndian(image));
						break;
					case 0x006C43F8:
						Assert.Equal(expected, (uint)CharacterSlots.AddItem(item));
						break;
					case 0x006C4414:
						Assert.Equal(expected, (uint)CharacterSlots.AddInventoryItem(record, item));
						break;
					default:
						Func<int> getter = entry switch
						{
							0x006C4344 => CharacterSlots.SystemHalf27C0,
							0x006C4358 => CharacterSlots.SystemHalf27C2,
							0x006C436C => CharacterSlots.SystemHalf27C4,
							0x006C4380 => CharacterSlots.SystemHalf27C6,
							0x006C4394 => CharacterSlots.SystemHalf27C8,
							0x006C43A8 => CharacterSlots.SystemHalf29AC,
							0x006C43BC => CharacterSlots.SystemHalf29AE,
							0x006C43D0 => CharacterSlots.SystemHalf29B0,
							_ => CharacterSlots.SystemHalf29B2,
						};
						Assert.Equal(expected, (uint)getter());
						break;
				}
				AssertChanged(imageBefore, image, vector.GetProperty("imageChanged"));
				AssertChanged(recordBefore, record, vector.GetProperty("recordChanged"));
			}
		}
		finally
		{
			(CharacterSaveLoad.LoadBuffer, CharacterSaveLoad.SystemRecord, CharacterSaveLoad.PlayerRecord) = (load, system, player);
		}
	}

	[Fact]
	public void CharacterSlotInfo_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C44D0_family.json");
		Assert.Equal(38, vectors.Length);
		const uint ImageAddress = 0x40150000;
		(byte[]? load, byte[]? read, byte[]? guild, byte[]? systemBuffer, byte[]? block) =
			(CharacterSaveLoad.LoadBuffer, CharacterSaveLoad.ReadBuffer, GuildSave.LoadBuffer, SystemSave.LoadBuffer, SystemSave.SaveBlock);
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = vector.GetProperty("returned").GetUInt32();
				JsonElement globals = vector.GetProperty("globals");
				uint Global(string name) => globals.GetProperty(name).GetUInt32();
				int[][] calls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => (int)x.GetUInt32()).ToArray()).ToArray();
				switch (entry)
				{
					case 0x006C2614:
					{
						bool memNull = vector.GetProperty("memNull").GetBoolean(), storedNull = vector.GetProperty("storedNull").GetBoolean();
						byte[] memory = Enumerable.Range(0, 0x20).Select(i => (byte)((i * 3 + 2) & 0xFF)).ToArray();
						byte[] stored = Enumerable.Range(0, 0x20).Select(i => (byte)((i * 9 + 4) & 0xFF)).ToArray();
						BinaryPrimitives.WriteUInt32LittleEndian(memory.AsSpan(4), vector.GetProperty("memStamp").GetUInt32());
						BinaryPrimitives.WriteUInt32LittleEndian(memory.AsSpan(8), vector.GetProperty("memSig").GetUInt32());
						BinaryPrimitives.WriteUInt32LittleEndian(memory.AsSpan(0xC), 0);
						BinaryPrimitives.WriteUInt32LittleEndian(memory.AsSpan(0x14), vector.GetProperty("memCount").GetUInt32());
						BinaryPrimitives.WriteUInt32LittleEndian(stored.AsSpan(4), vector.GetProperty("storedStamp").GetUInt32());
						BinaryPrimitives.WriteUInt32LittleEndian(stored.AsSpan(8), vector.GetProperty("storedSig").GetUInt32());
						BinaryPrimitives.WriteUInt32LittleEndian(stored.AsSpan(0xC), 0);
						BinaryPrimitives.WriteUInt32LittleEndian(stored.AsSpan(0x14), vector.GetProperty("storedCount").GetUInt32());
						byte[] candidate = new byte[0xBAA4], existing = new byte[0xBAA4];
						BinaryPrimitives.WriteUInt32LittleEndian(candidate.AsSpan(0xBA9C), vector.GetProperty("candCount").GetUInt32());
						BinaryPrimitives.WriteUInt32LittleEndian(existing.AsSpan(0xBA9C), vector.GetProperty("existCount").GetUInt32());
						Assert.Equal(returned, (uint)CharacterSaveCodec.CompareChunks(memNull ? [] : memory, storedNull ? [] : stored, candidate, existing));
						break;
					}
					case 0x006C44D0:
					{
						int slot = vector.GetProperty("slot").GetInt32();
						byte[] image = Enumerable.Range(0, 0xBAA4).Select(i => (byte)((i * 7 + 3) & 0xFF)).ToArray();
						for (int index = 0; index < 4; index++)
						{
							BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(index * CharacterSave.SlotLength + CharacterSlots.SlotUsedOffset),
								index == slot ? vector.GetProperty("used").GetUInt32() : 0);
						}
						CharacterSaveLoad.LoadBuffer = image;
						(CharacterSlots.InfoStats, CharacterSlots.InfoName, CharacterSlots.InfoLevel, CharacterSlots.InfoWord) = (-1, -1, 0xB6A99C8F, 0xEADDD0C3);
						bool loaded = CharacterSlots.LoadSlotInfo(slot);
						Assert.Equal(returned != 0, loaded);
						if (loaded)
						{
							Assert.Equal(Global("00A95E30") - ImageAddress, (uint)CharacterSlots.InfoStats);
							Assert.Equal(Global("00A95E34") - ImageAddress, (uint)CharacterSlots.InfoName);
							Assert.Equal(Global("00A95E38"), CharacterSlots.InfoLevel);
						}
						Assert.Equal(Global("00A95E3C"), CharacterSlots.InfoWord);
						break;
					}
					case 0x006C452C:
						CharacterSlots.ResetFloats();
						Assert.Equal(Global("00A95D9C"), BitConverter.SingleToUInt32Bits(CharacterSlots.FloatA95D9C));
						Assert.Equal(Global("00A95DA0"), BitConverter.SingleToUInt32Bits(CharacterSlots.FloatA95DA0));
						Assert.Equal(Global("00A95DA4"), BitConverter.SingleToUInt32Bits(CharacterSlots.FloatA95DA4));
						break;
					case 0x006C42D8 or 0x006C42FC or 0x006C4320:
					{
						bool attached = vector.GetProperty("attached").GetBoolean();
						byte[]? buffer = attached ? new byte[4] : null;
						(Func<int> release, Func<byte[]?> get, string global) = entry switch
						{
							0x006C42D8 => ((Func<int>)CharacterSlots.ReleaseReadBuffer, (Func<byte[]?>)(() => CharacterSaveLoad.ReadBuffer), "00A95E2C"),
							0x006C42FC => (CharacterSlots.ReleaseGuildBuffer, () => GuildSave.LoadBuffer, "00A95E28"),
							_ => (CharacterSlots.ReleaseSystemBuffer, () => SystemSave.LoadBuffer, "00A95E24"),
						};
						(CharacterSaveLoad.ReadBuffer, GuildSave.LoadBuffer, SystemSave.LoadBuffer) = (new byte[4], new byte[4], new byte[4]);
						if (entry == 0x006C42D8) CharacterSaveLoad.ReadBuffer = buffer;
						else if (entry == 0x006C42FC) GuildSave.LoadBuffer = buffer;
						else SystemSave.LoadBuffer = buffer;
						Assert.Equal(returned, (uint)release());
						Assert.Equal(0u, Global(global));
						Assert.Null(get());
						Assert.Equal(attached ? 1 : 0, calls.Length);
						break;
					}
					default:
					{
						int pattern = vector.TryGetProperty("pattern", out JsonElement p) ? p.GetInt32() : 0;
						bool attachBlock = !vector.TryGetProperty("block", out JsonElement b) || b.GetBoolean();
						bool attachBuffer = !vector.TryGetProperty("buffer", out JsonElement f) || f.GetBoolean();
						byte[] saveBlock = Enumerable.Range(0, SystemSave.SaveLength).Select(i => (byte)((i * (pattern * 4 + 7) + 3) & 0xFF)).ToArray();
						byte[] before = saveBlock.ToArray();
						SystemSave.SaveBlock = attachBlock ? saveBlock : null;
						SystemSave.LoadBuffer = attachBuffer ? new byte[4] : null;
						List<int> log = [];
						if (entry == 0x006C29A0)
						{
							Assert.Equal(returned, (uint)CharacterSlots.SaveSystemBlock(() => log.Add(81), () => log.Add(82)));
						}
						else
						{
							CharacterSlots.SealSystemBlock(() => log.Add(82));
						}
						Assert.Equal(calls.Select(c => c[0]), log);
						int[][] changed = Enumerable.Range(0, before.Length).Where(i => before[i] != saveBlock[i]).Select(i => new[] { i, (int)saveBlock[i] }).ToArray();
						Assert.Equal(vector.GetProperty("blockChanged").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt32()).ToArray()), changed);
						break;
					}
				}
			}
		}
		finally
		{
			(CharacterSaveLoad.LoadBuffer, CharacterSaveLoad.ReadBuffer, GuildSave.LoadBuffer, SystemSave.LoadBuffer, SystemSave.SaveBlock) =
				(load, read, guild, systemBuffer, block);
		}
	}

	[Fact]
	public void SaveBuffers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C7950_family.json");
		Assert.Equal(24, vectors.Length);
		(byte[]? read, byte[]? guild, byte[]? system, byte[]? guildBlock, byte[]? load, byte[]? player, byte[]? record) =
			(CharacterSaveLoad.ReadBuffer, GuildSave.LoadBuffer, SystemSave.LoadBuffer, GuildSave.SaveBlock, CharacterSaveLoad.LoadBuffer,
			 CharacterSaveLoad.PlayerRecord, CharacterSaveLoad.SystemRecord);
		(int readPages, int guildPages, int systemPages) = (CharacterSaveLoad.LoadPages, GuildSave.LoadPages, SystemSave.LoadPages);
		static byte[] Pattern(int length, int seed) => Enumerable.Range(0, length).Select(i => (byte)((i * seed + 1) & 0xFF)).ToArray();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = vector.GetProperty("returned").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				int[][] calls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => (int)x.GetUInt32()).ToArray()).ToArray();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				switch (entry)
				{
					case 0x006C7950 or 0x006C7988 or 0x006C79C0:
					{
						bool attached = vector.GetProperty("attached").GetBoolean();
						int pages = vector.GetProperty("pages").GetInt32();
						byte[] existing = Pattern(8, 3);
						(Func<int> allocate, Func<byte[]?> get) = entry switch
						{
							0x006C7950 => ((Func<int>)CharacterSlots.AllocateSystemBuffer, (Func<byte[]?>)(() => SystemSave.LoadBuffer)),
							0x006C7988 => (CharacterSlots.AllocateGuildBuffer, () => GuildSave.LoadBuffer),
							_ => (CharacterSlots.AllocateReadBuffer, () => CharacterSaveLoad.ReadBuffer),
						};
						(SystemSave.LoadBuffer, GuildSave.LoadBuffer, CharacterSaveLoad.ReadBuffer) = (null, null, null);
						(SystemSave.LoadPages, GuildSave.LoadPages, CharacterSaveLoad.LoadPages) = (pages, pages, pages);
						if (attached)
						{
							if (entry == 0x006C7950) SystemSave.LoadBuffer = existing;
							else if (entry == 0x006C7988) GuildSave.LoadBuffer = existing;
							else CharacterSaveLoad.ReadBuffer = existing;
						}
						Assert.Equal(returned, (uint)allocate());
						byte[] buffer = get()!;
						if (attached)
						{
							Assert.Same(existing, buffer);
							Assert.Empty(calls);
						}
						else
						{
							Assert.Equal(calls[0][2], buffer.Length);
							Assert.Equal(calls[1][4], buffer.Length);
							Assert.All(buffer, b => Assert.Equal(0, b));
						}
						break;
					}
					case 0x006C78A0:
					{
						byte[] block = Pattern(0xE000, 7);
						GuildSave.SaveBlock = block;
						CharacterSlots.ClearGuildBlock();
						int length = calls[0][4];
						Assert.All(block.Take(length), b => Assert.Equal(0, b));
						Assert.Equal(Pattern(0xE000, 7).Skip(length), block.Skip(length));
						break;
					}
					case 0x006C79F8:
					{
						byte[] image = Pattern(0xC000, 7), playerRecord = Pattern(0x600, 9), systemRecord = Pattern(0x2A00, 11);
						(CharacterSaveLoad.LoadBuffer, CharacterSaveLoad.PlayerRecord, CharacterSaveLoad.SystemRecord) =
							(vector.GetProperty("attached").GetBoolean() ? image : null, playerRecord, systemRecord);
						CharacterSlots.ClearCharacterBuffers();
						int[] lengths = calls.Length == 0 ? [0, 0, 0] : calls.Select(c => c[4]).ToArray();
						foreach ((byte[] buffer, int seed, int length) in new[] { (image, 7, lengths[0]), (playerRecord, 9, lengths[1]), (systemRecord, 11, lengths[2]) })
						{
							Assert.All(buffer.Take(length), b => Assert.Equal(0, b));
							Assert.Equal(Pattern(buffer.Length, seed).Skip(length), buffer.Skip(length));
						}
						break;
					}
					case 0x006C7A38:
						CharacterSlots.ResetIndexTable(instance);
						break;
					default:
					{
						List<int[]> log = [];
						Action<byte[]> destroyBase = o => { Assert.Same(instance, o); log.Add([86, (int)address, 0, 0, 0, 0, 0, 0]); };
						if (entry == 0x006C7ADC)
							SaveBufferObject.ReleaseBuffer(instance);
						else if (entry == 0x006C7A80)
							SaveBufferObject.Destroy(instance, destroyBase);
						else
							SaveBufferObject.DeletingDestroy(instance, vector.GetProperty("flags").GetInt32(), destroyBase,
								o => { Assert.Same(instance, o); log.Add([87, 0, (int)address, 0, 0, 0, 0, 0]); });
						Assert.Equal(calls.Where(c => c[0] != 80), log);
						break;
					}
				}
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			}
		}
		finally
		{
			(CharacterSaveLoad.ReadBuffer, GuildSave.LoadBuffer, SystemSave.LoadBuffer, GuildSave.SaveBlock, CharacterSaveLoad.LoadBuffer,
			 CharacterSaveLoad.PlayerRecord, CharacterSaveLoad.SystemRecord) = (read, guild, system, guildBlock, load, player, record);
			(CharacterSaveLoad.LoadPages, GuildSave.LoadPages, SystemSave.LoadPages) = (readPages, guildPages, systemPages);
		}
	}

	private sealed class LoggingSaveTaskHost(uint[] settings, IReadOnlyDictionary<string, uint> names) : ISaveTaskHost
	{
		public List<int[]> Calls { get; } = [];
		private void Log(params uint[] row) => Calls.Add(row.Concat(Enumerable.Repeat(0u, 8 - row.Length)).Select(x => (int)x).ToArray());
		public bool IsAlive(uint handle) { Log(90, handle); return settings[0] != 0; }
		public void Release(uint handle) => Log(91, handle);
		public uint CreatePanel(uint layout, int rows) { Log(92, 0, layout, (uint)rows); return settings[1]; }
		public uint GetText(int id) { Log(93, 0, (uint)id); return unchecked((uint)id + 0x10000); }
		public void SetPanelText(uint panel, uint text, int column, int row) => Log(94, panel, text, (uint)column, (uint)row);
		public void SetPanelX(uint panel, float x) => Log(95, panel, BitConverter.SingleToUInt32Bits(x));
		public void ShowMessage(uint box, uint text, int mode) => Log(96, box, text, (uint)mode);
		public int PollWatched(uint watched) { Log(97, watched); return (int)settings[2]; }
		public uint CreateMessageBox(uint position, uint size) { Log(98, 0, position, size); return settings[3]; }
		public int QueryFile(int handle, string name, uint info) { Log(99, 0, (uint)handle, names[name], info); return (int)settings[4]; }
		public int WriteFile(int handle, string name, uint buffer, int pages) { Log(100, 0, (uint)handle, names[name], buffer, (uint)pages); return (int)settings[5]; }
		public int LoadGuild(int handle) { Log(101, 0, (uint)handle); return (int)settings[6]; }
		public int LoadSystem() { Log(102); return (int)settings[6]; }
		public int LoadCharacter() { Log(103); return (int)settings[6]; }
		public byte[]? Task { get; init; }
		public uint TaskAddress { get; init; }
		public int SelectedValue(uint panel) { Log(104, panel); return (int)settings[7]; }
		public uint CreateWatched(byte[] task, int first, int second)
		{
			Assert.Same(Task, task);
			Log(105, 0, TaskAddress, (uint)first, (uint)second);
			return settings[8];
		}
	}

	[Fact]
	public void SaveTaskHandlers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C7AF8_family.json");
		Assert.Equal(38, vectors.Length);
		(uint flags, int pending) = (SaveTask.Flags, SystemSave.Pending);
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				var names = new Dictionary<string, uint>
				{
					[vector.GetProperty("characterName").GetString()!] = 0x009CEAC8,
					[vector.GetProperty("systemName").GetString()!] = 0x009CEB0C,
				};
				Assert.Equal(SaveFileCheck.CharacterName, vector.GetProperty("characterName").GetString());
				Assert.Equal(SaveFileCheck.SystemName, vector.GetProperty("systemName").GetString());
				var host = new LoggingSaveTaskHost(settings, names);
				byte[] task = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] watched = Convert.FromHexString(vector.GetProperty("watchedHex").GetString()!);
				var memory = new RegionMemory().Map(0x4012C000, watched);
				SaveTask.Flags = vector.GetProperty("flags").GetUInt32();
				SystemSave.Pending = vector.GetProperty("pending").GetInt32();
				Action<byte[], ISaveTaskHost> handler = entry switch
				{
					0x006C7C88 => SaveTask.ReleasePanel,
					0x006C7CAC => SaveTask.ReleaseMessageBox,
					0x006C7C34 => SaveTask.ShowChoices,
					0x006C7E58 => SaveTask.ShowSecondChoice,
					0x006C7BE0 => SaveTask.ReportFailure,
					0x006C7AF8 => (t, h) => SaveTask.WaitWatched(t, h, memory),
					0x006C7B5C => SaveTask.WriteCharacter,
					0x006C7E98 => SaveTask.LoadCharacter,
					0x006C7FF0 => SaveTask.LoadGuild,
					0x006C80A0 => SaveTask.QuerySystem,
					_ => SaveTask.LoadSystem,
				};
				handler(task, host);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => (int)x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(task).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("watchedAfterHex").GetString(), Convert.ToHexString(watched).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("flagsAfter").GetUInt32(), SaveTask.Flags);
				Assert.Equal(vector.GetProperty("pendingAfter").GetInt32(), SystemSave.Pending);
			}
		}
		finally
		{
			(SaveTask.Flags, SystemSave.Pending) = (flags, pending);
		}
	}

	[Fact]
	public void SaveTaskWaits_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C8614_family.json");
		Assert.Equal(31, vectors.Length);
		(uint flags, int pending, int status, byte language, int guildPages) =
			(SaveTask.Flags, SystemSave.Pending, SaveFileCheck.LastStatus, SystemSave.UserLanguage, GuildSave.LoadPages);
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				Assert.Equal(SaveFileCheck.CharacterName, vector.GetProperty("characterName").GetString());
				Assert.Equal(SaveFileCheck.GuildCardName, vector.GetProperty("guildCardName").GetString());
				var names = new Dictionary<string, uint> { [SaveFileCheck.CharacterName] = 0x009CEAC8, [SaveFileCheck.GuildCardName] = 0x009CEB64 };
				byte[] task = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				var host = new LoggingSaveTaskHost(settings, names) { Task = task, TaskAddress = vector.GetProperty("objectAddress").GetUInt32() };
				byte[] panel = Enumerable.Range(0, 0x100).Select(i => (byte)((i * 3 + 0x10) & 0xFF)).ToArray();
				BinaryPrimitives.WriteUInt16LittleEndian(panel.AsSpan(0x84), vector.TryGetProperty("word", out JsonElement w) ? (ushort)w.GetInt32() : (ushort)0);
				var memory = new RegionMemory().Map(vector.GetProperty("panelAddress").GetUInt32(), panel);
				SaveTask.Flags = vector.GetProperty("flags").GetUInt32();
				SystemSave.Pending = vector.TryGetProperty("pending", out JsonElement p) ? p.GetInt32() : 0x1234;
				SaveFileCheck.LastStatus = vector.TryGetProperty("status", out JsonElement s) ? (int)s.GetUInt32() : 0;
				SystemSave.UserLanguage = vector.TryGetProperty("language", out JsonElement l) ? (byte)l.GetInt32() : (byte)0;
				GuildSave.LoadPages = vector.TryGetProperty("guildPages", out JsonElement g) ? g.GetInt32() : 0x55;
				Action<byte[], ISaveTaskHost> handler = entry switch
				{
					0x006C8658 => SaveTask.Start,
					0x006C7EE4 => SaveTask.WaitCharacterLoad,
					0x006C7F7C => SaveTask.CheckGuildSpace,
					0x006C8024 => SaveTask.WaitGuildLoad,
					0x006C80FC => SaveTask.WaitSystemLoad,
					_ => (t, h) => SaveTask.AwaitChoice(t, h, memory),
				};
				handler(task, host);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => (int)x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(task).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("flagsAfter").GetUInt32(), SaveTask.Flags);
				Assert.Equal(vector.GetProperty("pendingAfter").GetUInt32(), (uint)SystemSave.Pending);
				Assert.Equal(vector.GetProperty("statusAfter").GetUInt32(), (uint)SaveFileCheck.LastStatus);
			}
		}
		finally
		{
			(SaveTask.Flags, SystemSave.Pending, SaveFileCheck.LastStatus, SystemSave.UserLanguage, GuildSave.LoadPages) =
				(flags, pending, status, language, guildPages);
		}
	}

	[Fact]
	public void SaveEntryTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C87E8_family.json");
		Assert.Equal(34, vectors.Length);
		(byte[]? entries, int count, int word98, int wordA4) = (SaveEntryTable.Entries, SaveEntryTable.Count, SaveEntryTable.WordA95E98, SaveEntryTable.WordA95EA4);
		float[] floats = [CharacterSlots.FloatA95E7C, CharacterSlots.FloatA95E80, CharacterSlots.FloatA95E84, CharacterSlots.FloatA95E8C,
			CharacterSlots.FloatA95E90, CharacterSlots.FloatA95E94];
		static int Word(byte[] globals, uint address) => BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan((int)(address - 0x00A95E7C)));
		static float Float(byte[] globals, uint address) => BitConverter.Int32BitsToSingle(Word(globals, address));
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] globalsAfter = Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!);
				byte[] tableAfter = Convert.FromHexString(vector.GetProperty("tableAfterHex").GetString()!);
				int[][] calls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => (int)x.GetUInt32()).ToArray()).ToArray();
				byte[] table = Convert.FromHexString(vector.GetProperty("tableHex").GetString()!);
				SaveEntryTable.Entries = Word(globals, 0x00A95E9C) == 0 ? null : table;
				(SaveEntryTable.Count, SaveEntryTable.WordA95E98, SaveEntryTable.WordA95EA4) =
					(Word(globals, 0x00A95EA0), Word(globals, 0x00A95E98), Word(globals, 0x00A95EA4));
				switch (entry)
				{
					case 0x006C829C or 0x006C87C8:
					{
						uint first = entry == 0x006C829C ? 0x00A95E7Cu : 0x00A95E8Cu;
						if (entry == 0x006C829C)
						{
							CharacterSlots.ResetFloatsA95E7C();
							Assert.Equal(Float(globalsAfter, first), CharacterSlots.FloatA95E7C);
							Assert.Equal(Float(globalsAfter, first + 4), CharacterSlots.FloatA95E80);
							Assert.Equal(Float(globalsAfter, first + 8), CharacterSlots.FloatA95E84);
						}
						else
						{
							CharacterSlots.ResetFloatsA95E8C();
							Assert.Equal(Float(globalsAfter, first), CharacterSlots.FloatA95E8C);
							Assert.Equal(Float(globalsAfter, first + 4), CharacterSlots.FloatA95E90);
							Assert.Equal(Float(globalsAfter, first + 8), CharacterSlots.FloatA95E94);
						}
						break;
					}
					case 0x006C86EC:
						SaveEntryTable.ClearWordA95EA4();
						break;
					case 0x006C87E8:
						SaveEntryTable.Allocate();
						Assert.Equal(calls[0][2], SaveEntryTable.Entries!.Length);
						break;
					case 0x006C8674:
						SaveEntryTable.Release();
						Assert.Equal(Word(globalsAfter, 0x00A95E9C) != 0, SaveEntryTable.Entries is not null);
						Assert.Equal(Word(globals, 0x00A95E9C) != 0 ? 1 : 0, calls.Length);
						break;
					case 0x006C8690:
					{
						byte[] destination = Convert.FromHexString(vector.GetProperty("destHex").GetString()!);
						SaveEntryTable.CopyEntry(destination, vector.GetProperty("index").GetInt32());
						Assert.Equal(vector.GetProperty("destAfterHex").GetString(), Convert.ToHexString(destination).ToLowerInvariant());
						break;
					}
					case 0x006C86C4:
						SaveEntryTable.ClearEntryId(vector.GetProperty("index").GetInt32());
						break;
					case 0x006C86F8:
						SaveEntryTable.Load(Convert.FromHexString(vector.GetProperty("sourceHex").GetString()!), vector.GetProperty("count").GetInt32());
						break;
					default:
					{
						byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
						uint allocation = vector.GetProperty("allocation").GetUInt32();
						if (entry == 0x006C82BC)
						{
							SaveBufferObject.AllocateLargeBuffer(instance, length =>
							{
								Assert.Equal(calls[0][2], length);
								return allocation;
							});
						}
						else
						{
							byte[] buffer = Enumerable.Range(0, 0x4000).Select(i => (byte)(i * 9 + 2)).ToArray();
							SaveBufferObject.ClearBuffer(instance, address =>
							{
								Assert.Equal(calls[0][2], (int)address);
								return buffer;
							});
							int cleared = calls.Length == 0 ? 0 : calls[0][4];
							Assert.All(buffer.Take(cleared), b => Assert.Equal(0, b));
							Assert.NotEqual(0, buffer[cleared]);
						}
						Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
						break;
					}
				}
				Assert.Equal(Word(globalsAfter, 0x00A95E98), SaveEntryTable.WordA95E98);
				Assert.Equal(Word(globalsAfter, 0x00A95EA0), SaveEntryTable.Count);
				Assert.Equal(Word(globalsAfter, 0x00A95EA4), SaveEntryTable.WordA95EA4);
				if (entry != 0x006C87E8 && SaveEntryTable.Entries is not null)
				{
					Assert.Equal(tableAfter, SaveEntryTable.Entries);
				}
			}
		}
		finally
		{
			(SaveEntryTable.Entries, SaveEntryTable.Count, SaveEntryTable.WordA95E98, SaveEntryTable.WordA95EA4) = (entries, count, word98, wordA4);
			(CharacterSlots.FloatA95E7C, CharacterSlots.FloatA95E80, CharacterSlots.FloatA95E84, CharacterSlots.FloatA95E8C,
				CharacterSlots.FloatA95E90, CharacterSlots.FloatA95E94) = (floats[0], floats[1], floats[2], floats[3], floats[4], floats[5]);
		}
	}

	[Fact]
	public void BankContents_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C89E0_family.json");
		Assert.Equal(29, vectors.Length);
		(byte[]? contents, uint checksum, int awaiting) = (BankContents.Contents, BankContents.Checksum, BankContents.Awaiting);
		static uint Word(byte[] globals, uint address) => BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan((int)(address - 0x00A95EDC)));
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = vector.GetProperty("returned").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] globalsAfter = Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!);
				byte[] bank = Convert.FromHexString(vector.GetProperty("bankHex").GetString()!);
				string bankAfter = vector.GetProperty("bankAfterHex").GetString()!;
				BankContents.Contents = Word(globals, 0x00A95EE0) == 0 ? null : bank;
				(BankContents.Checksum, BankContents.Awaiting) = (Word(globals, 0x00A95EE4), (int)Word(globals, 0x00A95EE8));
				switch (entry)
				{
					case 0x007A61B4:
						Assert.Equal(returned, SaveChecksum.Crc32Length(bank, vector.GetProperty("length").GetInt32()));
						break;
					case 0x006C8960:
					{
						int offset = (int)(vector.GetProperty("ecx").GetUInt32() - vector.GetProperty("bankAddress").GetUInt32());
						Span<byte> initialized = BankContents.InitializeEntry(bank.AsSpan(offset, BankContents.EntrySize));
						Assert.True(initialized.Overlaps(bank.AsSpan(offset, 1)));
						break;
					}
					case 0x006C8970:
					{
						byte[] probe = new byte[20];
						Convert.FromHexString(vector.GetProperty("probe").GetString()!).CopyTo(probe, 0);
						Assert.Equal(returned != 0, BankContents.Contains(bank, probe));
						break;
					}
					case 0x006C8AB4:
						Assert.Equal(returned, BankContents.ComputeChecksum(bank));
						break;
					case 0x006C89B8:
						BankContents.Release();
						Assert.Null(BankContents.Contents);
						break;
					default:
					{
						byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
						Assert.Equal(returned, BankContents.Receive(packet));
						break;
					}
				}
				Assert.Equal(bankAfter, Convert.ToHexString(bank).ToLowerInvariant());
				Assert.Equal(Word(globalsAfter, 0x00A95EE4), BankContents.Checksum);
				Assert.Equal((int)Word(globalsAfter, 0x00A95EE8), BankContents.Awaiting);
			}
		}
		finally
		{
			(BankContents.Contents, BankContents.Checksum, BankContents.Awaiting) = (contents, checksum, awaiting);
		}
	}

	[Fact]
	public void BankEntries_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C8CA8_family.json");
		Assert.Equal(29, vectors.Length);
		(byte[]? contents, uint checksum, byte[]? system) = (BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord);
		static uint Word(byte[] globals, uint address) => BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan((int)(address - 0x00A95EDC)));
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = vector.GetProperty("returned").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] bank = Convert.FromHexString(vector.GetProperty("bankHex").GetString()!);
				byte[] record = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
				byte[] item = Convert.FromHexString(vector.GetProperty("itemHex").GetString()!);
				byte[] output = Convert.FromHexString(vector.GetProperty("outHex").GetString()!);
				BankContents.Contents = Word(globals, 0x00A95EE0) == 0 ? null : bank;
				BankContents.Checksum = Word(globals, 0x00A95EE4);
				CharacterSaveLoad.SystemRecord = record;
				int offset = vector.TryGetProperty("index", out JsonElement index) ? 8 + 0x18 * index.GetInt32() : 0;
				switch (entry)
				{
					case 0x006C8CA8:
						BankContents.StoreItem(bank.AsSpan(offset, 0x18), item);
						break;
					case 0x006C8DFC:
						BankContents.CopyItem(bank.AsSpan(offset, 0x18), output);
						break;
					case 0x006C8DB4:
						BankContents.SaveToRecord();
						break;
					case 0x006DC1E4:
						Assert.Equal(returned != 0, BankContents.CanStack(vector.GetProperty("probe").GetString() == "null" ? [] : item));
						break;
					default:
						Assert.Equal((int)returned, BankContents.StackLimit(item));
						break;
				}
				Assert.Equal(vector.GetProperty("bankAfterHex").GetString(), Convert.ToHexString(bank).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Convert.ToHexString(record).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("outAfterHex").GetString(), Convert.ToHexString(output).ToLowerInvariant());
				Assert.Equal(Word(Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!), 0x00A95EE4), BankContents.Checksum);
			}
		}
		finally
		{
			(BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord) = (contents, checksum, system);
		}
	}

	[Fact]
	public void BankDeposit_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C8ACC_family.json");
		Assert.Equal(38, vectors.Length);
		(byte[]? contents, uint checksum, byte[]? system, byte guard, byte[]? instance) =
			(BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord, ItemKindTable.Guard, ItemKindTable.Instance);
		static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = vector.GetProperty("returned").GetUInt32();
				byte[] bank = Convert.FromHexString(vector.GetProperty("bankHex").GetString()!);
				byte[] record = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
				byte[] item = Convert.FromHexString(vector.GetProperty("itemHex").GetString()!);
				byte[] output = Convert.FromHexString(vector.GetProperty("outHex").GetString()!);
				byte[] instanceBytes = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] singleton = Convert.FromHexString(vector.GetProperty("singletonHex").GetString()!);
				byte[] singletonAfter = Convert.FromHexString(vector.GetProperty("singletonAfterHex").GetString()!);
				(BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord) = (bank, vector.GetProperty("checksum").GetUInt32(), record);
				ItemKindTable.Guard = singleton[0];
				ItemKindTable.Instance = (singleton[0] & 1) != 0 ? singleton[4..0x10] : null;
				switch (entry)
				{
					case 0x0077E524:
						Assert.Same(instanceBytes, ItemKindTable.Construct(instanceBytes, vector.GetProperty("mode").GetInt32()));
						Assert.Equal(vector.GetProperty("objectAddress").GetUInt32(), returned);
						break;
					case 0x0077E4EC:
						Assert.Equal(singletonAfter[4..0x10], ItemKindTable.GetInstance());
						Assert.Equal(singletonAfter[0], ItemKindTable.Guard);
						Assert.Equal(singleton[0] == 0 ? 1 : 0, vector.GetProperty("calls").GetArrayLength());
						break;
					case 0x0077E57C:
						Assert.Equal((int)returned, ItemKindTable.Classify(instanceBytes, item));
						break;
					case 0x005C9B04:
						PsoBB.Player.InventoryLookup.BaseItem(output, item);
						Assert.Equal(vector.GetProperty("outAddress").GetUInt32(), returned);
						break;
					default:
						Assert.Equal(returned != 0, BankContents.Deposit(item, vector.GetProperty("amount").GetInt32()));
						break;
				}
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Hex(instanceBytes));
				Assert.Equal(vector.GetProperty("bankAfterHex").GetString(), Hex(bank));
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Hex(record));
				Assert.Equal(vector.GetProperty("outAfterHex").GetString(), Hex(output));
				Assert.Equal(vector.GetProperty("checksumAfter").GetUInt32(), BankContents.Checksum);
			}
		}
		finally
		{
			(BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord, ItemKindTable.Guard, ItemKindTable.Instance) =
				(contents, checksum, system, guard, instance);
		}
	}

	[Fact]
	public void BankQueries_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C9100_family.json");
		Assert.Equal(45, vectors.Length);
		(byte[]? contents, uint checksum, byte[]? system, byte guard, byte[]? instance) =
			(BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord, ItemKindTable.Guard, ItemKindTable.Instance);
		int[] words = [BankContents.WordA95ECC, BankContents.WordA95ED0, BankContents.WordA95ED4, BankContents.WordA95ED8, BankContents.WordA95EDC];
		static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
		static int Word(byte[] globals, uint address) => BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan((int)(address - 0x00A95ECC)));
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = vector.GetProperty("returned").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] globalsAfter = Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!);
				byte[] bank = Convert.FromHexString(vector.GetProperty("bankHex").GetString()!);
				byte[] record = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
				byte[] item = Convert.FromHexString(vector.GetProperty("itemHex").GetString()!);
				byte[] output = Convert.FromHexString(vector.GetProperty("outHex").GetString()!);
				byte[] amountBytes = Convert.FromHexString(vector.GetProperty("amountHex").GetString()!);
				(BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord) = (bank, (uint)Word(globals, 0x00A95EE4), record);
				(BankContents.WordA95ECC, BankContents.WordA95ED0, BankContents.WordA95ED4, BankContents.WordA95ED8, BankContents.WordA95EDC) =
					(Word(globals, 0x00A95ECC), Word(globals, 0x00A95ED0), Word(globals, 0x00A95ED4), Word(globals, 0x00A95ED8), Word(globals, 0x00A95EDC));
				(ItemKindTable.Guard, ItemKindTable.Instance) = (1, ItemKindTable.Construct(new byte[ItemKindTable.Size], 0));
				switch (entry)
				{
					case 0x006C8E50:
						Assert.Equal(returned != 0, BankContents.PeekItem(vector.GetProperty("index").GetInt32(), output));
						break;
					case 0x006C8F1C:
					{
						int amount = BinaryPrimitives.ReadInt32LittleEndian(amountBytes);
						Assert.Equal(returned != 0, BankContents.PeekItem(vector.GetProperty("index").GetInt32(), output, ref amount));
						BinaryPrimitives.WriteInt32LittleEndian(amountBytes, amount);
						break;
					}
					case 0x006C9100:
						BankContents.Compact();
						break;
					case 0x006C91A8:
						Assert.Equal((int)returned, BankContents.Room(item));
						break;
					case 0x006C927C:
						Assert.Equal(returned != 0, BankContents.HasRoom());
						break;
					case 0x006C9294:
						Assert.Equal(returned != 0, BankContents.Remove(item));
						break;
					default:
						BankContents.ResetWindowWords();
						break;
				}
				Assert.Equal(vector.GetProperty("bankAfterHex").GetString(), Hex(bank));
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Hex(record));
				Assert.Equal(vector.GetProperty("outAfterHex").GetString(), Hex(output));
				Assert.Equal(vector.GetProperty("amountAfterHex").GetString(), Hex(amountBytes));
				Assert.Equal((uint)Word(globalsAfter, 0x00A95EE4), BankContents.Checksum);
				Assert.Equal([Word(globalsAfter, 0x00A95ECC), Word(globalsAfter, 0x00A95ED0), Word(globalsAfter, 0x00A95ED4), Word(globalsAfter, 0x00A95ED8),
					Word(globalsAfter, 0x00A95EDC)], [BankContents.WordA95ECC, BankContents.WordA95ED0, BankContents.WordA95ED4, BankContents.WordA95ED8,
					BankContents.WordA95EDC]);
			}
		}
		finally
		{
			(BankContents.Contents, BankContents.Checksum, CharacterSaveLoad.SystemRecord, ItemKindTable.Guard, ItemKindTable.Instance) =
				(contents, checksum, system, guard, instance);
			(BankContents.WordA95ECC, BankContents.WordA95ED0, BankContents.WordA95ED4, BankContents.WordA95ED8, BankContents.WordA95EDC) =
				(words[0], words[1], words[2], words[3], words[4]);
		}
	}

	private sealed class LoggingBankWindowHost(int ready, int confirm) : IBankWindowHost
	{
		public List<int[]> Calls { get; } = [];

		public List<byte[]> Packets { get; } = [];

		public bool Ready(byte[] window)
		{
			Calls.Add([114]);
			return ready != 0;
		}

		public bool Confirmed(byte[] window)
		{
			Calls.Add([113]);
			return confirm != 0;
		}

		public void Apply(byte[] window, int value, int flag) => Calls.Add([115, value, flag]);

		public void Refresh(byte[] window) => Calls.Add([112]);

		public void Send(byte[] packet)
		{
			Calls.Add([111]);
			Packets.Add(packet);
		}
	}

	[Fact]
	public void BankWindow_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006CA088_family.json");
		Assert.Equal(25, vectors.Length);
		(byte[]? contents, uint checksum, int awaiting, int ecc, int ed0) =
			(BankContents.Contents, BankContents.Checksum, BankContents.Awaiting, BankContents.WordA95ECC, BankContents.WordA95ED0);
		float[] floats = [BankContents.FloatA95EC0, BankContents.FloatA95EC4, BankContents.FloatA95EC8];
		static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
		static int Word(byte[] globals, uint address) => BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan((int)(address - 0x00A95EC0)));
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = vector.GetProperty("returned").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] globalsAfter = Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!);
				byte[] bank = Convert.FromHexString(vector.GetProperty("bankHex").GetString()!);
				byte[] window = Convert.FromHexString(vector.GetProperty("windowHex").GetString()!);
				int[] calls = vector.GetProperty("calls").EnumerateArray().Select(c => (int)c[0].GetUInt32()).Where(i => i != 108 && i != 106).ToArray();
				BankContents.Contents = Word(globals, 0x00A95EE0) == 0 ? null : bank;
				(BankContents.Checksum, BankContents.Awaiting) = ((uint)Word(globals, 0x00A95EE4), Word(globals, 0x00A95EE8));
				(BankContents.WordA95ECC, BankContents.WordA95ED0) = (Word(globals, 0x00A95ECC), Word(globals, 0x00A95ED0));
				(BankContents.FloatA95EC0, BankContents.FloatA95EC4, BankContents.FloatA95EC8) =
					(BitConverter.Int32BitsToSingle(Word(globals, 0x00A95EC0)), BitConverter.Int32BitsToSingle(Word(globals, 0x00A95EC4)),
					 BitConverter.Int32BitsToSingle(Word(globals, 0x00A95EC8)));
				var host = new LoggingBankWindowHost(vector.TryGetProperty("ready", out JsonElement r) ? r.GetInt32() : 0,
					vector.TryGetProperty("confirm", out JsonElement c) ? c.GetInt32() : 0);
				switch (entry)
				{
					case 0x006CA068:
						BankContents.ResetFloats();
						break;
					case 0x006CA088:
						BankContents.RequestContents(host.Send);
						break;
					case 0x006C9C2C:
						Assert.True(BankContents.DepositMeseta(vector.GetProperty("amount").GetInt32(), host.Send));
						Assert.Equal(1u, returned);
						break;
					case 0x006C9EAC:
						Assert.Equal(returned != 0, BankContents.WithdrawMeseta(vector.GetProperty("amount").GetInt32(), host.Send));
						break;
					case 0x006CA2A0:
						BankContents.Allocate();
						if (!vector.GetProperty("attached").GetBoolean())
						{
							bank = BankContents.Contents!;
							Assert.Equal(vector.GetProperty("allocationAfterHex").GetString(), Hex(bank));
						}
						break;
					case 0x006CA22C:
						BankWindow.WaitForContents(window);
						break;
					case 0x006CA258:
						BankWindow.Open(vector.GetProperty("window").GetBoolean() ? window : null);
						break;
					case 0x006C9FB4:
						BankWindow.EnterState14(window);
						break;
					case 0x006CA240:
						BankWindow.Request(window, host);
						break;
					default:
						BankWindow.Update(window, host);
						break;
				}
				Assert.Equal(calls, host.Calls.Select(call => call[0]).ToArray());
				foreach (int[] call in host.Calls.Where(call => call[0] == 115))
				{
					int[] expected = vector.GetProperty("calls").EnumerateArray().First(x => x[0].GetUInt32() == 115).EnumerateArray().Select(x => (int)x.GetUInt32()).ToArray();
					Assert.Equal(expected[2..4], call[1..]);
				}
				if (host.Packets.Count > 0)
				{
					string packet = vector.GetProperty("packetHex").GetString()!;
					Assert.Equal(packet[..(host.Packets[0].Length * 2)], Hex(host.Packets[0]));
					Assert.Equal(host.Packets[0][1] * 4, host.Packets[0].Length);
				}
				if (!vector.TryGetProperty("attached", out JsonElement attached) || attached.GetBoolean())
				{
					Assert.Equal(vector.GetProperty("bankAfterHex").GetString(), Hex(bank));
				}
				Assert.Equal(vector.GetProperty("windowAfterHex").GetString(), Hex(window));
				Assert.Equal((uint)Word(globalsAfter, 0x00A95EE4), BankContents.Checksum);
				Assert.Equal(Word(globalsAfter, 0x00A95EE8), BankContents.Awaiting);
				Assert.Equal(Word(globalsAfter, 0x00A95ECC), BankContents.WordA95ECC);
				Assert.Equal(Word(globalsAfter, 0x00A95ED0), BankContents.WordA95ED0);
				Assert.Equal(Word(globalsAfter, 0x00A95EC0), BitConverter.SingleToInt32Bits(BankContents.FloatA95EC0));
				Assert.Equal(Word(globalsAfter, 0x00A95EC8), BitConverter.SingleToInt32Bits(BankContents.FloatA95EC8));
			}
		}
		finally
		{
			(BankContents.Contents, BankContents.Checksum, BankContents.Awaiting, BankContents.WordA95ECC, BankContents.WordA95ED0) =
				(contents, checksum, awaiting, ecc, ed0);
			(BankContents.FloatA95EC0, BankContents.FloatA95EC4, BankContents.FloatA95EC8) = (floats[0], floats[1], floats[2]);
		}
	}

	[Fact]
	public void BankSort_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006DBEDC_family.json");
		Assert.Equal(19, vectors.Length);
		byte[]? contents = BankContents.Contents;
		static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int count = vector.GetProperty("count").GetInt32();
				if (vector.GetProperty("entry").GetInt32() == 0x006DBEDC)
				{
					byte[] entries = Convert.FromHexString(vector.GetProperty("entriesHex").GetString()!);
					BankContents.SortEntries(entries, count, vector.GetProperty("mode").GetInt32());
					Assert.Equal(vector.GetProperty("entriesAfterHex").GetString(), Hex(entries));
					continue;
				}
				byte[] bank = Convert.FromHexString(vector.GetProperty("bankHex").GetString()!);
				BankContents.Contents = bank;
				List<byte[]> packets = [];
				BankContents.SortAndSend(packets.Add);
				Assert.Equal(vector.GetProperty("bankAfterHex").GetString(), Hex(bank));
				Assert.Equal(vector.GetProperty("calls").GetArrayLength(), packets.Count);
				Assert.Equal(vector.GetProperty("packetHex").GetString(), Hex(packets[0]));
			}
		}
		finally
		{
			BankContents.Contents = contents;
		}
	}

	private sealed class LoggingBankMesetaHost(bool display) : IBankMesetaHost
	{
		public List<long[]> Calls { get; } = [];

		public List<byte[]> Packets { get; } = [];

		public bool HasMesetaDisplay => display;

		public bool Ready(byte[] window) => throw new InvalidOperationException();

		public bool Confirmed(byte[] window) => throw new InvalidOperationException();

		public void Apply(byte[] window, int value, int flag) => Calls.Add([115, value, flag]);

		public void Refresh(byte[] window) => throw new InvalidOperationException();

		public void Send(byte[] packet)
		{
			Calls.Add([111]);
			Packets.Add(packet);
		}

		public void TakeFromCharacter(int amount) => Calls.Add([116, (uint)amount]);

		public void GiveToCharacter(int amount) => Calls.Add([117, (uint)amount]);

		public void ShowBankMeseta(int meseta) => Calls.Add([118, (uint)meseta]);

		public void Release(BankAmountDialog dialog) => Calls.Add([119]);
	}

	[Fact]
	public void BankMesetaDialogs_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006C9B94_family.json");
		Assert.Equal(16, vectors.Length);
		(byte[]? contents, uint checksum, byte[]? record) = (BankContents.Contents, BankContents.Checksum, PsoBB.Save.CharacterSaveLoad.SystemRecord);
		static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				byte[] bank = Convert.FromHexString(vector.GetProperty("bankHex").GetString()!);
				byte[] systemRecord = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
				byte[] window = Convert.FromHexString(vector.GetProperty("windowHex").GetString()!);
				(BankContents.Contents, BankContents.Checksum, PsoBB.Save.CharacterSaveLoad.SystemRecord) = (bank, 0x11223344, systemRecord);
				BankAmountDialog? dialog = vector.GetProperty("dialog").GetBoolean()
					? new BankAmountDialog { Flags = (ushort)vector.GetProperty("flags").GetInt32(), Amount = vector.GetProperty("amount").GetInt32() }
					: null;
				var host = new LoggingBankMesetaHost(vector.GetProperty("display").GetBoolean());
				if (vector.GetProperty("entry").GetInt32() == 0x006C9B94)
					BankWindow.ConfirmDeposit(window, ref dialog, host);
				else
					BankWindow.ConfirmWithdrawal(window, ref dialog, host);
				long[][] expected = vector.GetProperty("calls").EnumerateArray()
					.Where(call => call[0].GetUInt32() != 120)
					.Select(call => call[0].GetUInt32() switch
					{
						111 or 119 => new long[] { call[0].GetUInt32() },
						115 => [115, call[2].GetUInt32(), call[3].GetUInt32()],
						_ => [call[0].GetUInt32(), call[2].GetUInt32()],
					}).ToArray();
				Assert.Equal(expected, host.Calls.ToArray());
				if (host.Packets.Count > 0)
					Assert.Equal(vector.GetProperty("packetHex").GetString(), Hex(host.Packets[0]));
				Assert.Equal(vector.GetProperty("bankAfterHex").GetString(), Hex(bank));
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Hex(systemRecord));
				Assert.Equal(vector.GetProperty("checksumAfter").GetUInt32(), BankContents.Checksum);
				byte[] windowAfter = Convert.FromHexString(vector.GetProperty("windowAfterHex").GetString()!);
				Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(windowAfter.AsSpan(0x20)), BinaryPrimitives.ReadInt32LittleEndian(window.AsSpan(0x20)));
				Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(windowAfter.AsSpan(0x34)) == 0, dialog is null);
				windowAfter.AsSpan(0x34, 4).CopyTo(window.AsSpan(0x34));
				Assert.Equal(Hex(windowAfter), Hex(window));
			}
		}
		finally
		{
			(BankContents.Contents, BankContents.Checksum, PsoBB.Save.CharacterSaveLoad.SystemRecord) = (contents, checksum, record);
		}
	}

	[Fact]
	public void HeaderVectorDefaultsInitializers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006001B0_header_vectors.json");
		Assert.Equal(60, vectors.Length);
		Func<PsoBB.Mathematics.Vector3>[] getters = [() => HeaderVectorDefaults.Copy0, () => HeaderVectorDefaults.Copy1, () => HeaderVectorDefaults.Copy2, () => HeaderVectorDefaults.Copy3, () => HeaderVectorDefaults.Copy4, () => HeaderVectorDefaults.Copy5, () => HeaderVectorDefaults.Copy6, () => HeaderVectorDefaults.Copy7, () => HeaderVectorDefaults.Copy8, () => HeaderVectorDefaults.Copy9, () => HeaderVectorDefaults.Copy10, () => HeaderVectorDefaults.Copy11];
		PsoBB.Mathematics.Vector3[] saved = getters.Select(getter => getter()).ToArray();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				byte[] before = Convert.FromHexString(vector.GetProperty("before").GetString()!);
				for (int index = 0; index < 12; index++)
				{
					ReadOnlySpan<byte> slot = before.AsSpan(index * 12, 12);
					SetHeaderVectorCopy(index, new PsoBB.Mathematics.Vector3(
						BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(slot)),
						BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(slot[4..])),
						BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(slot[8..]))));
				}

				switch (vector.GetProperty("entry").GetUInt32())
				{
					case 0x006001B0: HeaderVectorDefaults.InitializeCopy0(); break;
					case 0x0060054C: HeaderVectorDefaults.InitializeCopy1(); break;
					case 0x00600968: HeaderVectorDefaults.InitializeCopy2(); break;
					case 0x00600B98: HeaderVectorDefaults.InitializeCopy3(); break;
					case 0x00600E84: HeaderVectorDefaults.InitializeCopy4(); break;
					case 0x00600EA4: HeaderVectorDefaults.InitializeCopy5(); break;
					case 0x0060114C: HeaderVectorDefaults.InitializeCopy6(); break;
					case 0x00601680: HeaderVectorDefaults.InitializeCopy7(); break;
					case 0x00601A98: HeaderVectorDefaults.InitializeCopy8(); break;
					case 0x00601D80: HeaderVectorDefaults.InitializeCopy9(); break;
					case 0x00602104: HeaderVectorDefaults.InitializeCopy10(); break;
					case 0x006023E0: HeaderVectorDefaults.InitializeCopy11(); break;
					default: throw new InvalidOperationException("unknown entry");
				}

				byte[] after = new byte[12 * 12];
				for (int index = 0; index < 12; index++)
				{
					PsoBB.Mathematics.Vector3 copy = getters[index]();
					BinaryPrimitives.WriteInt32LittleEndian(after.AsSpan(index * 12), BitConverter.SingleToInt32Bits(copy.X));
					BinaryPrimitives.WriteInt32LittleEndian(after.AsSpan(index * 12 + 4), BitConverter.SingleToInt32Bits(copy.Y));
					BinaryPrimitives.WriteInt32LittleEndian(after.AsSpan(index * 12 + 8), BitConverter.SingleToInt32Bits(copy.Z));
				}

				Assert.Equal(vector.GetProperty("after").GetString(), Convert.ToHexString(after).ToLowerInvariant());
			}
		}
		finally
		{
			for (int index = 0; index < 12; index++)
			{
				SetHeaderVectorCopy(index, saved[index]);
			}
		}
	}

	private static void SetHeaderVectorCopy(int index, PsoBB.Mathematics.Vector3 value)
	{
		switch (index)
		{
			case 0: HeaderVectorDefaults.Copy0 = value; break;
			case 1: HeaderVectorDefaults.Copy1 = value; break;
			case 2: HeaderVectorDefaults.Copy2 = value; break;
			case 3: HeaderVectorDefaults.Copy3 = value; break;
			case 4: HeaderVectorDefaults.Copy4 = value; break;
			case 5: HeaderVectorDefaults.Copy5 = value; break;
			case 6: HeaderVectorDefaults.Copy6 = value; break;
			case 7: HeaderVectorDefaults.Copy7 = value; break;
			case 8: HeaderVectorDefaults.Copy8 = value; break;
			case 9: HeaderVectorDefaults.Copy9 = value; break;
			case 10: HeaderVectorDefaults.Copy10 = value; break;
			case 11: HeaderVectorDefaults.Copy11 = value; break;
			default: throw new ArgumentOutOfRangeException(nameof(index));
		}
	}

	[Fact]
	public void MapObjectSwitchHandlers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00600028_switch_family.json");
		Assert.Equal(40, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = new byte[0x270];
			Convert.FromHexString(vector.GetProperty("initial").GetString()!).CopyTo(instance, 0x240);
			string entry = vector.GetProperty("entry").GetString()!;
			switch (entry)
			{
				case "00600028":
					TiltScaleSwitchObject.Activate(instance);
					break;
				case "00600054":
					TiltScaleSwitchObject.Deactivate(instance);
					break;
				case "00601F28":
					ToggleScaleObject.Activate(instance);
					break;
				case "00601F60":
					ToggleScaleObject.Deactivate(instance);
					break;
				default:
					Assert.Fail($"unexpected entry {entry}");
					break;
			}
			Assert.Equal(vector.GetProperty("after").GetString(), Convert.ToHexString(instance, 0x240, 16).ToLowerInvariant());
		}
	}

	[Fact]
	public void SpinnerObjectHandlers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00601248_spinner_family.json");
		Assert.Equal(69, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = new byte[0x270];
			Convert.FromHexString(vector.GetProperty("initial").GetString()!).CopyTo(instance, 0x240);
			string entry = vector.GetProperty("entry").GetString()!;
			switch (entry)
			{
				case "00601248":
					SpinnerObject.MarkEffectReady(vector.GetProperty("null").GetBoolean() ? null : instance);
					break;
				case "00601290":
					SpinnerObject.SpinUp(instance);
					break;
				case "006012BC":
					SpinnerObject.SpinDown(instance);
					break;
				default:
					Assert.Fail($"unexpected entry {entry}");
					break;
			}
			Assert.Equal(vector.GetProperty("after").GetString(), Convert.ToHexString(instance, 0x240, 16).ToLowerInvariant());
		}
	}

	[Fact]
	public void SpinnerPartAdvanceRoll_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00601564_roll.json");
		Assert.Equal(12, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] instance = new byte[0x6C];
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x28), vector.GetProperty("angle").GetUInt32());
			SpinnerPart.AdvanceRoll(instance);
			Assert.Equal(vector.GetProperty("result").GetUInt32(), BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(0x28)));
		}
	}

	[Fact]
	public void KindMotionSetup_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00604EF8_family.json");
		Assert.Equal(31, vectors.Length);
		const uint source = 0x40160000;
		const uint record = 0x40161000;
		foreach (JsonElement vector in vectors)
		{
			uint table = vector.GetProperty("record_table").GetUInt32();
			byte[] sourceBytes = new byte[4];
			BinaryPrimitives.WriteUInt32LittleEndian(sourceBytes, record);
			byte[] recordBytes = new byte[0x40];
			BinaryPrimitives.WriteUInt32LittleEndian(recordBytes.AsSpan(0x2C), table);
			byte[] tableBytes = new byte[0x40];
			BinaryPrimitives.WriteUInt32LittleEndian(tableBytes.AsSpan(0x30), vector.GetProperty("table_value").GetUInt32());
			RegionMemory memory = new RegionMemory().Map(source, sourceBytes).Map(record, recordBytes).Map(table, tableBytes);
			byte[] self = new byte[0x508];
			Convert.FromHexString(vector.GetProperty("before").GetString()!).CopyTo(self, 0x440);
			Assert.Equal((byte)vector.GetProperty("kind").GetInt32(), self[0x440]);
			PsoBB.Game.KindMotionSetup.Apply(self, vector.GetProperty("has_source").GetBoolean() ? source : 0u, memory);
			Assert.Equal(vector.GetProperty("after").GetString(), Convert.ToHexString(self.AsSpan(0x440)).ToLowerInvariant());
		}
	}

	[Fact]
	public void RectangleIntegerSnapshot_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00606A34_family.json");
		Assert.Equal(56, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			byte[] self = new byte[0x3B8];
			BinaryPrimitives.WriteUInt32LittleEndian(self.AsSpan(0x60), vector.GetProperty("field60").GetUInt32());
			Convert.FromHexString(vector.GetProperty("before").GetString()!).CopyTo(self, 0x360);
			PsoBB.Game.RectangleIntegerSnapshot.Update(self, vector.GetProperty("low").GetInt32(), vector.GetProperty("high").GetInt32());
			Assert.Equal(vector.GetProperty("after").GetString(), Convert.ToHexString(self.AsSpan(0x360)).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("field60").GetUInt32(), BinaryPrimitives.ReadUInt32LittleEndian(self.AsSpan(0x60)));
		}
	}

	[Fact]
	public void ObjectStateSteps_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00601BC0_family.json");
		Assert.Equal(381, vectors.Length);
		int ramp = 0, mode = 0, wave = 0, selection = 0;
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x00601BC0)
			{
				byte[] owner = new byte[0x250];
				BinaryPrimitives.WriteUInt32LittleEndian(owner.AsSpan(0x248), vector.GetProperty("level").GetUInt32());
				BinaryPrimitives.WriteInt32LittleEndian(owner.AsSpan(0x24C), vector.GetProperty("state").GetInt32());
				ObjectStateSteps.StepRamp(owner);
				Assert.Equal(vector.GetProperty("level_after").GetUInt32(), BinaryPrimitives.ReadUInt32LittleEndian(owner.AsSpan(0x248)));
				Assert.Equal(vector.GetProperty("state_after").GetInt32(), BinaryPrimitives.ReadInt32LittleEndian(owner.AsSpan(0x24C)));
				ramp++;
			}
			else if (entry == 0x00603BC8)
			{
				byte[] owner = new byte[0x40];
				owner[0x31] = (byte)vector.GetProperty("kind").GetInt32();
				BinaryPrimitives.WriteUInt32LittleEndian(owner.AsSpan(0x34), vector.GetProperty("flags").GetUInt32());
				Assert.Equal(vector.GetProperty("result").GetInt32(), ObjectStateSteps.SelectMode(owner));
				mode++;
			}
			else if (entry == 0x00603C24)
			{
				byte[] owner = new byte[0x4A0];
				BinaryPrimitives.WriteUInt32LittleEndian(owner.AsSpan(0x484), vector.GetProperty("flags").GetUInt32());
				BinaryPrimitives.WriteUInt32LittleEndian(owner.AsSpan(0x494), vector.GetProperty("value").GetUInt32());
				ObjectStateSteps.StepWave(owner);
				Assert.Equal(vector.GetProperty("flags_after").GetUInt32(), BinaryPrimitives.ReadUInt32LittleEndian(owner.AsSpan(0x484)));
				Assert.Equal(vector.GetProperty("value_after").GetUInt32(), BinaryPrimitives.ReadUInt32LittleEndian(owner.AsSpan(0x494)));
				wave++;
			}
			else
			{
				Assert.Equal(0x00605080, entry);
				byte[] owner = new byte[0x4A0];
				BinaryPrimitives.WriteUInt16LittleEndian(owner.AsSpan(0xB8), 0xA5A5);
				BinaryPrimitives.WriteUInt32LittleEndian(owner.AsSpan(0x3C4), vector.GetProperty("pointer").GetUInt32());
				owner[0x49F] = (byte)vector.GetProperty("count").GetInt32();
				ObjectStateSteps.UpdateSelectionWord(owner, unchecked((int)vector.GetProperty("argument").GetUInt32()));
				Assert.Equal(vector.GetProperty("word_after").GetInt32(), BinaryPrimitives.ReadUInt16LittleEndian(owner.AsSpan(0xB8)));
				Assert.Equal(vector.GetProperty("around_after").GetString(), Convert.ToHexString(owner, 0xB6, 6).ToLowerInvariant());
				selection++;
			}
		}

		Assert.Equal(132, ramp);
		Assert.Equal(49, mode);
		Assert.Equal(110, wave);
		Assert.Equal(90, selection);
	}

	[Fact]
	public void TriangleGridCell_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006045E8_cells.json");
		Assert.Equal(226, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			float x = BitConverter.UInt32BitsToSingle(vector.GetProperty("x").GetUInt32());
			float y = BitConverter.UInt32BitsToSingle(vector.GetProperty("y").GetUInt32());
			Assert.Equal(vector.GetProperty("result").GetInt32(), PsoBB.Mathematics.TriangleGridClassifier.Classify(x, y));
		}
	}

	[Fact]
	public void EnemyModeSlots_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060725C_family.json");
		Assert.Equal(42, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			if (entry == 0x00607788)
			{
				float value = PsoBB.Enemy.EnemyModeSlots.ZeroValue();
				Assert.Equal(vector.GetProperty("resultBits").GetUInt32(), BitConverter.SingleToUInt32Bits(value));
				Assert.Equal(vector.GetProperty("negative").GetBoolean(), float.IsNegative(value));
				continue;
			}

			byte[] enemy = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			List<int> calls = [];
			long returned = 0;
			switch (entry)
			{
				case 0x0060725C:
					PsoBB.Enemy.EnemyModeSlots.ResetMode(enemy, calls.Add);
					break;
				case 0x00607284:
					PsoBB.Enemy.EnemyModeSlots.EnsureActiveMode(enemy, calls.Add);
					break;
				case 0x006074A0:
					returned = PsoBB.Enemy.EnemyModeSlots.SelectMotionForMode(enemy);
					break;
				default:
					throw new InvalidOperationException($"unexpected entry {entry:X8}");
			}

			uint objectAddress = vector.GetProperty("objectAddress").GetUInt32();
			JsonElement[] expectedCalls = vector.GetProperty("calls").EnumerateArray().ToArray();
			Assert.Equal(expectedCalls.Length, calls.Count);
			for (int index = 0; index < calls.Count; index++)
			{
				Assert.Equal(objectAddress, expectedCalls[index][0].GetUInt32());
				Assert.Equal(expectedCalls[index][1].GetUInt32(), unchecked((uint)calls[index]));
			}

			Assert.Equal(vector.GetProperty("returned").GetInt64(), returned);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(enemy).ToLowerInvariant());
		}
	}

	[Fact]
	public void MotionTestEntries_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00607DA8_family.json");
		Assert.Equal(45, vectors.Length);
		byte[] savedEntries = PsoBB.Enemy.MotionTestEntries.Entries.ToArray();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x00607DA8:
					{
						byte[] motionTest = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
						byte[] record = Convert.FromHexString(vector.GetProperty("entryHex").GetString()!);
						int returned = PsoBB.Enemy.MotionTestEntries.SelectMotionFromEntry(motionTest, record);
						Assert.Equal(vector.GetProperty("returned").GetInt64(), returned);
						Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(motionTest).ToLowerInvariant());
						Assert.Equal(vector.GetProperty("entryAfterHex").GetString(), Convert.ToHexString(record).ToLowerInvariant());
						break;
					}
					case 0x00607FFD:
					{
						Convert.FromHexString(vector.GetProperty("tableHex").GetString()!).CopyTo(PsoBB.Enemy.MotionTestEntries.Entries, 0);
						int value = unchecked((int)vector.GetProperty("value").GetUInt32());
						int index = PsoBB.Enemy.MotionTestEntries.FindEntry(value);
						Assert.Equal(vector.GetProperty("returned").GetUInt32(), unchecked((uint)PsoBB.Enemy.MotionTestEntries.EntryAddress(index)));
						break;
					}
					case 0x0060814C:
					{
						byte[] record = Convert.FromHexString(vector.GetProperty("entryHex").GetString()!);
						Assert.Equal(vector.GetProperty("returned").GetInt64(), PsoBB.Enemy.MotionTestEntries.IsNotTerminator(record));
						break;
					}
					case 0x00608C80:
					{
						byte[] record = Convert.FromHexString(vector.GetProperty("entryHex").GetString()!);
						int returned = PsoBB.Enemy.MotionTestEntries.ResetEntry(record.AsSpan(0, PsoBB.Enemy.MotionTestEntries.EntrySize));
						Assert.Equal(vector.GetProperty("returned").GetInt64(), returned);
						Assert.Equal(vector.GetProperty("entryAfterHex").GetString(), Convert.ToHexString(record).ToLowerInvariant());
						break;
					}
					default:
						throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
			}
		}
		finally
		{
			savedEntries.CopyTo(PsoBB.Enemy.MotionTestEntries.Entries, 0);
		}
	}

	[Fact]
	public void MotionTestSharedResource_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00609090_family.json");
		Assert.Equal(11, vectors.Length);
		float savedA = PsoBB.Enemy.MotionTestEntries.TuningA;
		float savedB = PsoBB.Enemy.MotionTestEntries.TuningB;
		float savedC = PsoBB.Enemy.MotionTestEntries.TuningC;
		int savedBound = PsoBB.Enemy.MotionTestEntries.BoundSharedResource;
		int savedShared = PsoBB.Enemy.MotionTestEntries.SharedEnemyResource;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				byte[] initial = Convert.FromHexString(vector.GetProperty("initialHex").GetString()!);
				PsoBB.Enemy.MotionTestEntries.TuningA = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(initial.AsSpan(0)));
				PsoBB.Enemy.MotionTestEntries.TuningB = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(initial.AsSpan(4)));
				PsoBB.Enemy.MotionTestEntries.TuningC = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(initial.AsSpan(8)));
				PsoBB.Enemy.MotionTestEntries.BoundSharedResource = unchecked((int)vector.GetProperty("bound").GetUInt32());
				PsoBB.Enemy.MotionTestEntries.SharedEnemyResource = unchecked((int)vector.GetProperty("source").GetUInt32());

				int entry = vector.GetProperty("entry").GetInt32();
				int returned = 0;
				switch (entry)
				{
					case 0x00609090:
						returned = PsoBB.Enemy.MotionTestEntries.ReleaseSharedResource();
						break;
					case 0x006090A4:
						PsoBB.Enemy.MotionTestEntries.InitializeTuning();
						break;
					case 0x006090C4:
						returned = PsoBB.Enemy.MotionTestEntries.BindSharedResource();
						break;
					default:
						throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}

				byte[] after = new byte[16];
				BinaryPrimitives.WriteInt32LittleEndian(after.AsSpan(0), BitConverter.SingleToInt32Bits(PsoBB.Enemy.MotionTestEntries.TuningA));
				BinaryPrimitives.WriteInt32LittleEndian(after.AsSpan(4), BitConverter.SingleToInt32Bits(PsoBB.Enemy.MotionTestEntries.TuningB));
				BinaryPrimitives.WriteInt32LittleEndian(after.AsSpan(8), BitConverter.SingleToInt32Bits(PsoBB.Enemy.MotionTestEntries.TuningC));
				BinaryPrimitives.WriteInt32LittleEndian(after.AsSpan(12), PsoBB.Enemy.MotionTestEntries.BoundSharedResource);
				Assert.Equal(vector.GetProperty("afterHex").GetString(), Convert.ToHexString(after).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("returned").GetUInt32(), unchecked((uint)returned));
				Assert.Equal(vector.GetProperty("sourceAfter").GetUInt32(), unchecked((uint)PsoBB.Enemy.MotionTestEntries.SharedEnemyResource));
			}
		}
		finally
		{
			PsoBB.Enemy.MotionTestEntries.TuningA = savedA;
			PsoBB.Enemy.MotionTestEntries.TuningB = savedB;
			PsoBB.Enemy.MotionTestEntries.TuningC = savedC;
			PsoBB.Enemy.MotionTestEntries.BoundSharedResource = savedBound;
			PsoBB.Enemy.MotionTestEntries.SharedEnemyResource = savedShared;
		}
	}

	[Fact]
	public void BodyModelEnemies_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006090D0_family.json");
		Assert.Equal(43, vectors.Length);
		int savedEbw = PsoBB.Enemy.BodyModelEnemies.EbwModel;
		int savedEcw = PsoBB.Enemy.BodyModelEnemies.EcwModel;
		int savedEfsw = PsoBB.Enemy.BodyModelEnemies.EfswModel;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				string family = vector.GetProperty("family").GetString()!;
				string kind = vector.GetProperty("kind").GetString()!;
				int self = vector.GetProperty("selfAddress").GetInt32();
				int model = vector.GetProperty("modelAddress").GetInt32();
				int table = vector.GetProperty("tableAddress").GetInt32();
				int globalBefore = (int)vector.GetProperty("globalBefore").GetUInt32();
				BodyModelEnemyRecorder host = new()
				{
					FreeResult = (int)vector.GetProperty("freeResult").GetUInt32(),
					BaseResult = (int)vector.GetProperty("baseResult").GetUInt32(),
					DeleteResult = (int)vector.GetProperty("deleteResult").GetUInt32(),
					Allocated = (int)vector.GetProperty("allocated").GetUInt32(),
					ModelAddress = model,
					TableAddress = table,
					Field8 = vector.TryGetProperty("field8", out JsonElement f8) ? (int)f8.GetUInt32() : 0,
					FieldC = vector.TryGetProperty("fieldC", out JsonElement fc) ? (int)fc.GetUInt32() : 0,
				};
				PsoBB.Enemy.BodyModelEnemies.EbwModel = family == "ebw" ? globalBefore : 0x1111;
				PsoBB.Enemy.BodyModelEnemies.EcwModel = family == "ecw" ? globalBefore : 0x2222;
				PsoBB.Enemy.BodyModelEnemies.EfswModel = family == "efsw" ? globalBefore : 0x3333;
				byte[] enemy = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				long returned = vector.GetProperty("returned").GetUInt32();
				long? result = null;
				switch (entry)
				{
					case 0x006090D0: result = (uint)PsoBB.Enemy.BodyModelEnemies.DeleteEbw(enemy, self, (int)vector.GetProperty("flags").GetUInt32(), host); break;
					case 0x006093B4: result = (uint)PsoBB.Enemy.BodyModelEnemies.DeleteEcw(enemy, self, (int)vector.GetProperty("flags").GetUInt32(), host); break;
					case 0x00609698: result = (uint)PsoBB.Enemy.BodyModelEnemies.DeleteEfsw(enemy, self, (int)vector.GetProperty("flags").GetUInt32(), host); break;
					case 0x006090F4: result = (uint)PsoBB.Enemy.BodyModelEnemies.DestroyEbw(enemy, self, host); break;
					case 0x006093D8: result = (uint)PsoBB.Enemy.BodyModelEnemies.DestroyEcw(enemy, self, host); break;
					case 0x006096BC: result = (uint)PsoBB.Enemy.BodyModelEnemies.DestroyEfsw(enemy, self, host); break;
					case 0x00609144: PsoBB.Enemy.BodyModelEnemies.ReleaseEbwModel(host); break;
					case 0x00609428: PsoBB.Enemy.BodyModelEnemies.ReleaseEcwModel(host); break;
					case 0x0060970C: PsoBB.Enemy.BodyModelEnemies.ReleaseEfswModel(host); break;
					case 0x00609230:
						result = (uint)PsoBB.Enemy.BodyModelEnemies.ConstructEbw(enemy, self, (int)vector.GetProperty("baseArgument").GetUInt32(), (int)vector.GetProperty("slotArgument").GetUInt32(), host);
						break;
					case 0x00609514:
						result = (uint)PsoBB.Enemy.BodyModelEnemies.ConstructEcw(enemy, self, (int)vector.GetProperty("baseArgument").GetUInt32(), (int)vector.GetProperty("slotArgument").GetUInt32(), host);
						break;
					case 0x006097F8:
						result = (uint)PsoBB.Enemy.BodyModelEnemies.ConstructEfsw(enemy, self, (int)vector.GetProperty("baseArgument").GetUInt32(), (int)vector.GetProperty("slotArgument").GetUInt32(), host);
						break;
					case 0x00609330: result = (uint)PsoBB.Enemy.BodyModelEnemies.LoadEbwModel(host); break;
					case 0x00609614: result = (uint)PsoBB.Enemy.BodyModelEnemies.LoadEcwModel(host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8} ({kind}).");
				}
				if (result.HasValue)
					Assert.Equal(returned, result.Value);
				int globalAfter = family switch
				{
					"ebw" => PsoBB.Enemy.BodyModelEnemies.EbwModel,
					"ecw" => PsoBB.Enemy.BodyModelEnemies.EcwModel,
					_ => PsoBB.Enemy.BodyModelEnemies.EfswModel,
				};
				Assert.Equal(vector.GetProperty("globalAfter").GetUInt32(), (uint)globalAfter);
				Assert.Equal(family == "ebw" ? PsoBB.Enemy.BodyModelEnemies.EbwModel : 0x1111, PsoBB.Enemy.BodyModelEnemies.EbwModel);
				Assert.Equal(family == "ecw" ? PsoBB.Enemy.BodyModelEnemies.EcwModel : 0x2222, PsoBB.Enemy.BodyModelEnemies.EcwModel);
				Assert.Equal(family == "efsw" ? PsoBB.Enemy.BodyModelEnemies.EfswModel : 0x3333, PsoBB.Enemy.BodyModelEnemies.EfswModel);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(enemy).ToLowerInvariant());
				uint[][] expectedCalls = vector.GetProperty("calls").EnumerateArray()
					.Select(call => call.EnumerateArray().Select(item => item.GetUInt32()).ToArray()).ToArray();
				Assert.Equal(expectedCalls.Length, host.Calls.Count);
				for (int i = 0; i < expectedCalls.Length; i++)
					Assert.Equal(expectedCalls[i], host.Calls[i]);
			}
		}
		finally
		{
			PsoBB.Enemy.BodyModelEnemies.EbwModel = savedEbw;
			PsoBB.Enemy.BodyModelEnemies.EcwModel = savedEcw;
			PsoBB.Enemy.BodyModelEnemies.EfswModel = savedEfsw;
		}
	}

	private sealed class BodyModelEnemyRecorder : PsoBB.Enemy.IBodyModelEnemyHost
	{
		public List<uint[]> Calls { get; } = new();

		public int FreeResult { get; init; }

		public int BaseResult { get; init; }

		public int DeleteResult { get; init; }

		public int Allocated { get; init; }

		public int ModelAddress { get; init; }

		public int TableAddress { get; init; }

		public int Field8 { get; init; }

		public int FieldC { get; init; }

		private void Log(uint ident, int ecx, params int[] args)
		{
			uint[] call = new uint[8];
			call[0] = ident;
			call[1] = (uint)ecx;
			for (int i = 0; i < args.Length; i++)
				call[2 + i] = (uint)args[i];
			Calls.Add(call);
		}

		public int Free(int address) { Log(1, 0, address); return FreeResult; }

		public int DestroyBase(int self) { Log(2, self); return BaseResult; }

		public int DeleteModel(int model, int flags) { Log(3, model, flags); return DeleteResult; }

		public int Allocate(int size) { Log(4, 0, size); return Allocated; }

		public void ConstructModel(int model, int first, int record, int third, int fourth, int fifth) => Log(5, model, first, record, third, fourth, fifth);

		public void ConstructBase(int self, int argument) => Log(6, self, argument);

		public void InitializeSlot(int self, int argument) => Log(7, self, argument);

		public void FinishSetup(int self) => Log(8, self);

		public int ReadInt32(int address)
		{
			if (address == unchecked(ModelAddress + 0x42C))
				return TableAddress;
			if (address == unchecked(TableAddress + 8))
				return Field8;
			if (address == unchecked(TableAddress + 0xC))
				return FieldC;
			throw new InvalidOperationException($"Unexpected read at 0x{address:X8}.");
		}
	}

	private sealed class LoggingNpcBodyHost(JsonElement vector, uint objectAddress) : PsoBB.Enemy.INpcBodyHost
	{
		public List<uint[]> Calls { get; } = [];
		private void Log(uint ident, uint ecx, params uint[] args)
		{
			uint[] call = new uint[8];
			call[0] = ident;
			call[1] = ecx;
			args.CopyTo(call, 2);
			Calls.Add(call);
		}
		private uint Value(string name) => vector.TryGetProperty(name, out JsonElement value) ? value.GetUInt32() : 0;
		public void DestroySoutokuBase(byte[] instance) => Log(1, objectAddress);
		public void DestroyNpcBase(byte[] instance) => Log(2, objectAddress);
		public void Free(byte[] instance) => Log(3, 0, objectAddress);
		public void DeleteArchive(uint archive, int flags) => Log(4, archive, (uint)flags);
		public void ConstructSoutokuBase(byte[] instance, uint parent) => Log(5, objectAddress, parent);
		public void ConstructNpcBase(byte[] instance, uint parent) => Log(6, objectAddress, parent);
		public void ApplySpawn(byte[] instance, uint spawn) => Log(7, objectAddress, spawn);
		public void FinishSetup(byte[] instance) => Log(8, objectAddress);
		public uint Allocate(int size) { Log(9, 0, (uint)size); return Value("allocated"); }
		public void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4) =>
			Log(10, archive, (uint)kind, descriptor, (uint)arg2, (uint)arg3, (uint)arg4);
		public void ReleaseTexture(uint texture) => Log(11, texture);
		public void FreeBuffer(uint buffer) => Log(12, 0, buffer);
		public void FreeFile(uint file) => Log(13, 0, file);
		public uint LoadFile(uint name) { Log(14, 0, name); return Value("loadedData"); }
		public uint LoadTexture(uint name) { Log(15, 0, name); return Value("loadedTexture"); }
		public byte[] Resolve(uint address)
		{
			byte[] record = new byte[0x440];
			if (address == Value("soutokuModelBefore"))
			{
				BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x42C), Value("modelHeaderAddress"));
			}
			else if (address == Value("modelHeaderAddress"))
			{
				BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(8), Value("headerWord8"));
				BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xC), Value("headerWordC"));
			}
			else if (address == vector.GetProperty("g00Before")[1].GetUInt32())
			{
				BinaryPrimitives.WriteUInt32LittleEndian(record, Value("g00DataWord"));
			}
			else if (address == vector.GetProperty("g01Before")[1].GetUInt32())
			{
				BinaryPrimitives.WriteUInt32LittleEndian(record, Value("g01DataWord"));
			}
			else
			{
				throw new InvalidOperationException($"unexpected resolve of {address:X8}");
			}
			return record;
		}
	}

	[Fact]
	public void SoutokuAndG0xNpcs_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060A664_family.json");
		Assert.Equal(46, vectors.Length);
		uint savedModel = PsoBB.Enemy.SoutokuNpc.Model, savedSoutokuTag = PsoBB.Enemy.SoutokuNpc.TypeTag;
		uint savedTexture0 = PsoBB.Enemy.NpcG00.Texture, savedData0 = PsoBB.Enemy.NpcG00.Data, savedTag0 = PsoBB.Enemy.NpcG00.TypeTag;
		uint savedTexture1 = PsoBB.Enemy.NpcG01.Texture, savedData1 = PsoBB.Enemy.NpcG01.Data, savedTag1 = PsoBB.Enemy.NpcG01.TypeTag;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] tags = vector.GetProperty("tags").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] g00 = vector.GetProperty("g00Before").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] g01 = vector.GetProperty("g01Before").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				PsoBB.Enemy.SoutokuNpc.Model = vector.GetProperty("soutokuModelBefore").GetUInt32();
				PsoBB.Enemy.SoutokuNpc.TypeTag = tags[0];
				PsoBB.Enemy.NpcG00.TypeTag = tags[1];
				PsoBB.Enemy.NpcG01.TypeTag = tags[2];
				(PsoBB.Enemy.NpcG00.Texture, PsoBB.Enemy.NpcG00.Data) = (g00[0], g00[1]);
				(PsoBB.Enemy.NpcG01.Texture, PsoBB.Enemy.NpcG01.Data) = (g01[0], g01[1]);
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				var host = new LoggingNpcBodyHost(vector, address);
				int flags = vector.TryGetProperty("flags", out JsonElement f) ? unchecked((int)f.GetUInt32()) : 0;
				uint parent = vector.TryGetProperty("parent", out JsonElement p) ? p.GetUInt32() : 0;
				uint spawn = vector.TryGetProperty("spawn", out JsonElement s) ? s.GetUInt32() : 0;
				switch (entry)
				{
					case 0x0060A664: PsoBB.Enemy.SoutokuNpc.Destroy(instance, host); break;
					case 0x0060A6B4: PsoBB.Enemy.SoutokuNpc.UnloadModel(host); break;
					case 0x0060A7A0: PsoBB.Enemy.SoutokuNpc.Construct(instance, parent, spawn, host); break;
					case 0x0060A8A0: PsoBB.Enemy.SoutokuNpc.LoadModel(host); break;
					case 0x0060A924: PsoBB.Enemy.NpcG00.DeletingDestroy(instance, flags, host); break;
					case 0x0060A948: PsoBB.Enemy.NpcG00.Destroy(instance, host); break;
					case 0x0060A998: PsoBB.Enemy.NpcG00.Unload(host); break;
					case 0x0060AAA4: PsoBB.Enemy.NpcG00.Construct(instance, parent, spawn, host); break;
					case 0x0060AB98: PsoBB.Enemy.NpcG00.Load(host); break;
					case 0x0060ABBC: PsoBB.Enemy.NpcG01.DeletingDestroy(instance, flags, host); break;
					case 0x0060ABE0: PsoBB.Enemy.NpcG01.Destroy(instance, host); break;
					case 0x0060AC30: PsoBB.Enemy.NpcG01.Unload(host); break;
					case 0x0060AD3C: PsoBB.Enemy.NpcG01.Construct(instance, parent, spawn, host); break;
					case 0x0060AE30: PsoBB.Enemy.NpcG01.Load(host); break;
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				if (entry is 0x0060A7A0 or 0x0060AAA4 or 0x0060AD3C)
				{
					Assert.Equal(address, vector.GetProperty("returned").GetUInt32());
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("soutokuModelAfter").GetUInt32(), PsoBB.Enemy.SoutokuNpc.Model);
				Assert.Equal(vector.GetProperty("g00After").EnumerateArray().Select(x => x.GetUInt32()), new[] { PsoBB.Enemy.NpcG00.Texture, PsoBB.Enemy.NpcG00.Data });
				Assert.Equal(vector.GetProperty("g01After").EnumerateArray().Select(x => x.GetUInt32()), new[] { PsoBB.Enemy.NpcG01.Texture, PsoBB.Enemy.NpcG01.Data });
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.SoutokuNpc.Model = savedModel;
			PsoBB.Enemy.SoutokuNpc.TypeTag = savedSoutokuTag;
			(PsoBB.Enemy.NpcG00.Texture, PsoBB.Enemy.NpcG00.Data, PsoBB.Enemy.NpcG00.TypeTag) = (savedTexture0, savedData0, savedTag0);
			(PsoBB.Enemy.NpcG01.Texture, PsoBB.Enemy.NpcG01.Data, PsoBB.Enemy.NpcG01.TypeTag) = (savedTexture1, savedData1, savedTag1);
		}
	}

	[Fact]
	public void StandardNpcObjects_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060AE54_family.json");
		Assert.Equal(50, vectors.Length);
		uint savedA00Textures = PsoBB.Enemy.NpcA00.Textures, savedA00Data = PsoBB.Enemy.NpcA00.Data, savedA00Name = PsoBB.Enemy.NpcA00.TypeName;
		uint savedHosa = PsoBB.Enemy.NpcHosa.Loader, savedHosaName = PsoBB.Enemy.NpcHosa.TypeName;
		uint savedHosa2 = PsoBB.Enemy.NpcHosa2.Loader, savedHosa2Name = PsoBB.Enemy.NpcHosa2.TypeName;
		uint savedD00Textures = PsoBB.Enemy.NpcD00.Textures, savedD00Data = PsoBB.Enemy.NpcD00.Data;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				Dictionary<string, uint> globals = vector.GetProperty("globals").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetUInt32());
				uint Global(string key) => globals.TryGetValue(key, out uint found) ? found : 0;
				PsoBB.Enemy.NpcA00.Textures = Global("00A8E82C");
				PsoBB.Enemy.NpcA00.Data = Global("00A8E830");
				PsoBB.Enemy.NpcHosa.Loader = Global("00A8E838");
				PsoBB.Enemy.NpcHosa2.Loader = Global("00A8E844");
				PsoBB.Enemy.NpcD00.Textures = Global("00A8E850");
				PsoBB.Enemy.NpcD00.Data = Global("00A8E854");
				uint name = vector.GetProperty("name").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("relAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("relHex").GetString()!));
				LoggingStandardNpcHost host = new(address, instance, settings);
				uint? returned = null;
				switch (entry)
				{
					case 0x0060AFD4:
						PsoBB.Enemy.NpcA00.TypeName = name;
						PsoBB.Enemy.NpcA00.Construct(instance, stack[0], stack[1], memory, host);
						returned = address;
						break;
					case 0x0060B24C:
						PsoBB.Enemy.NpcHosa.TypeName = name;
						PsoBB.Enemy.NpcHosa.Construct(instance, stack[0], stack[1], host);
						returned = address;
						break;
					case 0x0060B534:
						PsoBB.Enemy.NpcHosa2.TypeName = name;
						PsoBB.Enemy.NpcHosa2.Construct(instance, stack[0], stack[1], host);
						returned = address;
						break;
					case 0x0060AE78: PsoBB.Enemy.NpcA00.Destroy(instance, host); break;
					case 0x0060B110: PsoBB.Enemy.NpcHosa.Destroy(instance, host); break;
					case 0x0060B3F8: PsoBB.Enemy.NpcHosa2.Destroy(instance, host); break;
					case 0x0060B6E0: PsoBB.Enemy.NpcD00.Destroy(instance, host); break;
					case 0x0060AE54: PsoBB.Enemy.NpcA00.DeletingDestroy(instance, stack[0], host); break;
					case 0x0060B0EC: PsoBB.Enemy.NpcHosa.DeletingDestroy(instance, stack[0], host); break;
					case 0x0060B3D4: PsoBB.Enemy.NpcHosa2.DeletingDestroy(instance, stack[0], host); break;
					case 0x0060B6BC: PsoBB.Enemy.NpcD00.DeletingDestroy(instance, stack[0], host); break;
					case 0x0060B0C8: returned = PsoBB.Enemy.NpcA00.Load(host); break;
					case 0x0060AEC8: PsoBB.Enemy.NpcA00.Release(host); break;
					case 0x0060B730: PsoBB.Enemy.NpcD00.Release(host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				JsonElement after = vector.GetProperty("globalsAfter");
				Assert.Equal(after.GetProperty("00A8E82C").GetUInt32(), PsoBB.Enemy.NpcA00.Textures);
				Assert.Equal(after.GetProperty("00A8E830").GetUInt32(), PsoBB.Enemy.NpcA00.Data);
				Assert.Equal(after.GetProperty("00A8E838").GetUInt32(), PsoBB.Enemy.NpcHosa.Loader);
				Assert.Equal(after.GetProperty("00A8E844").GetUInt32(), PsoBB.Enemy.NpcHosa2.Loader);
				Assert.Equal(after.GetProperty("00A8E850").GetUInt32(), PsoBB.Enemy.NpcD00.Textures);
				Assert.Equal(after.GetProperty("00A8E854").GetUInt32(), PsoBB.Enemy.NpcD00.Data);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcA00.Textures = savedA00Textures;
			PsoBB.Enemy.NpcA00.Data = savedA00Data;
			PsoBB.Enemy.NpcA00.TypeName = savedA00Name;
			PsoBB.Enemy.NpcHosa.Loader = savedHosa;
			PsoBB.Enemy.NpcHosa.TypeName = savedHosaName;
			PsoBB.Enemy.NpcHosa2.Loader = savedHosa2;
			PsoBB.Enemy.NpcHosa2.TypeName = savedHosa2Name;
			PsoBB.Enemy.NpcD00.Textures = savedD00Textures;
			PsoBB.Enemy.NpcD00.Data = savedD00Data;
		}
	}

	private sealed class LoggingStandardNpcHost(uint objectAddress, byte[] instance, uint[] settings) : PsoBB.Enemy.IStandardNpcHost
	{
		public List<uint[]> Calls { get; } = [];
		private uint Address(byte[] target) => ReferenceEquals(target, instance) ? objectAddress : throw new InvalidOperationException("Unknown object.");
		private void Log(uint ident, uint ecx, uint argument = 0) => Calls.Add([ident, ecx, argument, 0, 0, 0, 0, 0]);
		public void ConstructBase(byte[] target, uint argument) => Log(1, Address(target), argument);
		public void ApplySpawnRecord(byte[] target, uint spawnRecord) => Log(2, Address(target), spawnRecord);
		public void FinishConstruct(byte[] target) => Log(3, Address(target));
		public uint GetLoaderModel(uint loader, int index) { Log(4, loader, (uint)index); return settings[0]; }
		public uint GetLoaderTextures(uint loader, int index) { Log(5, loader, (uint)index); return settings[1]; }
		public void DestroyBase(byte[] target) => Log(6, Address(target));
		public void Free(byte[] target) => Log(7, 0, Address(target));
		public void ReleaseTextures(uint textures) => Log(8, textures);
		public void FreeTextures(uint textures) => Log(9, 0, textures);
		public void ReleaseData(uint data) => Log(10, 0, data);
		public uint LoadData(uint name) { Log(11, 0, name); return settings[2]; }
		public uint LoadTextures(uint name) { Log(12, 0, name); return settings[3]; }
	}

	[Fact]
	public void BodyModelObjects_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006098F8_family.json");
		Assert.Equal(50, vectors.Length);
		int savedEfsw = PsoBB.Enemy.EfswBodyObject.Model;
		int savedEfw = PsoBB.Enemy.EfwBodyObject.Model;
		int savedEmw = PsoBB.Enemy.EmwBodyObject.Model;
		int savedEow = PsoBB.Enemy.EowBodyObject.Model;
		int savedEfwLink = PsoBB.Enemy.EfwBodyObject.ModelSlotLink;
		int savedEmwLink = PsoBB.Enemy.EmwBodyObject.ModelSlotLink;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				int address = (int)vector.GetProperty("objectAddress").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				PsoBB.Enemy.EfswBodyObject.Model = BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan(0x18));
				PsoBB.Enemy.EfwBodyObject.Model = BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan(0x24));
				PsoBB.Enemy.EmwBodyObject.Model = BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan(0x30));
				PsoBB.Enemy.EowBodyObject.Model = BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan(0x3C));
				if (vector.TryGetProperty("slotLink", out JsonElement slotLink))
				{
					PsoBB.Enemy.EfwBodyObject.ModelSlotLink = (int)slotLink.GetUInt32();
					PsoBB.Enemy.EmwBodyObject.ModelSlotLink = (int)slotLink.GetUInt32();
				}
				BodyModelRecorder host = new(vector);
				int flags = vector.TryGetProperty("flags", out JsonElement f) ? (int)f.GetUInt32() : 0;
				int argument = vector.TryGetProperty("arg1", out JsonElement a1) ? (int)a1.GetUInt32() : 0;
				int modelArgument = vector.TryGetProperty("arg2", out JsonElement a2) ? (int)a2.GetUInt32() : 0;
				int? result = entry switch
				{
					0x006098F8 => PsoBB.Enemy.EfswBodyObject.LoadModel(host),
					0x00609BDC => PsoBB.Enemy.EfwBodyObject.LoadModel(host),
					0x00609EC0 => PsoBB.Enemy.EmwBodyObject.LoadModel(host),
					0x0060997C => PsoBB.Enemy.EfwBodyObject.ScalarDestroy(instance, address, flags, host),
					0x00609C60 => PsoBB.Enemy.EmwBodyObject.ScalarDestroy(instance, address, flags, host),
					0x00609F44 => PsoBB.Enemy.EowBodyObject.ScalarDestroy(instance, address, flags, host),
					0x006099A0 => PsoBB.Enemy.EfwBodyObject.Destroy(instance, address, host),
					0x00609C84 => PsoBB.Enemy.EmwBodyObject.Destroy(instance, address, host),
					0x00609F68 => PsoBB.Enemy.EowBodyObject.Destroy(instance, address, host),
					0x00609ADC => PsoBB.Enemy.EfwBodyObject.Construct(instance, address, argument, modelArgument, host),
					0x00609DC0 => PsoBB.Enemy.EmwBodyObject.Construct(instance, address, argument, modelArgument, host),
					_ => null,
				};
				if (result is null)
				{
					switch (entry)
					{
						case 0x006099F0: PsoBB.Enemy.EfwBodyObject.ReleaseModel(host); break;
						case 0x00609CD4: PsoBB.Enemy.EmwBodyObject.ReleaseModel(host); break;
						case 0x00609FB8: PsoBB.Enemy.EowBodyObject.ReleaseModel(host); break;
						default: throw new InvalidOperationException($"Unexpected entry {entry:X8}.");
					}
				}
				else
				{
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), unchecked((uint)result.Value));
				}

				uint[][] expectedCalls = vector.GetProperty("calls").EnumerateArray()
					.Select(call => call.EnumerateArray().Select(value => value.GetUInt32()).ToArray()).ToArray();
				Assert.Equal(expectedCalls.Length, host.Calls.Count);
				for (int i = 0; i < expectedCalls.Length; i++)
					Assert.Equal(expectedCalls[i], host.Calls[i]);
				BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x18), PsoBB.Enemy.EfswBodyObject.Model);
				BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x24), PsoBB.Enemy.EfwBodyObject.Model);
				BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x30), PsoBB.Enemy.EmwBodyObject.Model);
				BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x3C), PsoBB.Enemy.EowBodyObject.Model);
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(globals).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.EfswBodyObject.Model = savedEfsw;
			PsoBB.Enemy.EfwBodyObject.Model = savedEfw;
			PsoBB.Enemy.EmwBodyObject.Model = savedEmw;
			PsoBB.Enemy.EowBodyObject.Model = savedEow;
			PsoBB.Enemy.EfwBodyObject.ModelSlotLink = savedEfwLink;
			PsoBB.Enemy.EmwBodyObject.ModelSlotLink = savedEmwLink;
		}
	}

	private sealed class BodyModelRecorder : PsoBB.Enemy.IBodyModelObjectHost
	{
		private readonly JsonElement vector;

		public BodyModelRecorder(JsonElement vector) => this.vector = vector;

		public List<uint[]> Calls { get; } = new();

		private int Field(string name) => vector.TryGetProperty(name, out JsonElement value) ? (int)value.GetUInt32() : 0;

		private void Log(uint ident, int ecx, params int[] args)
		{
			uint[] call = new uint[8];
			call[0] = ident;
			call[1] = unchecked((uint)ecx);
			for (int i = 0; i < args.Length; i++)
				call[2 + i] = unchecked((uint)args[i]);
			Calls.Add(call);
		}

		public int Allocate(int size) { Log(1, 0, size); return Field("allocation"); }

		public void LoadArchive(int archive, int mode, int descriptor, int third, int fourth, int fifth) => Log(2, archive, mode, descriptor, third, fourth, fifth);

		public void ConstructBase(int instance, int argument) => Log(3, instance, argument);

		public void ApplyModelArgument(int instance, int argument) => Log(4, instance, argument);

		public void FinishSetup(int instance) => Log(5, instance);

		public int DestroyBase(int instance) { Log(6, instance); return Field("destroyResult"); }

		public int Free(int address) { Log(7, 0, address); return Field("freeResult"); }

		public void DeleteArchive(int archive, int flags) => Log(8, archive, flags);

		public int ReadInt32(int address)
		{
			int holder = Field("holderAddress");
			int info = Field("infoAddress");
			if (address == holder + 0x42C)
				return info;
			if (address == info + 8)
				return Field("infoA");
			if (address == info + 0xC)
				return Field("infoB");
			throw new InvalidOperationException($"Unexpected read at {address:X8}.");
		}
	}

	[Fact]
	public void NpcBodies_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060A0A4_npc_bodies.json");
		Assert.Equal(31, vectors.Length);
		uint savedEow = PsoBB.Enemy.EowNpcBody.Model;
		uint savedEtw = PsoBB.Enemy.EtwNpcBody.Model;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint model = vector.GetProperty("model").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] modelBytes = Convert.FromHexString(vector.GetProperty("modelHex").GetString()!);
				byte[] motion = Convert.FromHexString(vector.GetProperty("motionHex").GetString()!);
				uint cell = vector.GetProperty("cell").GetUInt32();
				RegionMemory memory = new RegionMemory().Map(model, modelBytes)
					.Map(vector.GetProperty("parts").GetUInt32(), Convert.FromHexString(vector.GetProperty("partsHex").GetString()!))
					.Map(vector.GetProperty("motion").GetUInt32(), motion)
					.Map(cell, BitConverter.GetBytes(vector.GetProperty("cellValue").GetUInt32()))
					.Map(PsoBB.Enemy.NpcBodyB1FC40.MotionArgumentHolderGlobal, BitConverter.GetBytes(cell))
					.Map(PsoBB.Enemy.EowNpcBody.TypeWordGlobal, BitConverter.GetBytes(vector.GetProperty("eowTypeWord").GetUInt32()))
					.Map(PsoBB.Enemy.EtwNpcBody.TypeWordGlobal, BitConverter.GetBytes(vector.GetProperty("etwTypeWord").GetUInt32()));
				PsoBB.Enemy.EowNpcBody.Model = vector.GetProperty("eowModel").GetUInt32();
				PsoBB.Enemy.EtwNpcBody.Model = vector.GetProperty("etwModel").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				List<uint[]> calls = [];
				LoggingNpcBodyModelHost host = new(vector.GetProperty("allocation").GetUInt32(), calls);
				Action<byte[], uint> constructBase = (o, arg) => { Assert.Same(instance, o); calls.Add([1, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[], uint> setup = (o, arg) => { Assert.Same(instance, o); calls.Add([2, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[]> finish = o => { Assert.Same(instance, o); calls.Add([3, address, 0, 0, 0, 0, 0, 0]); };
				Action<byte[]> free = o => { Assert.Same(instance, o); calls.Add([8, 0, address, 0, 0, 0, 0, 0]); };
				Action<byte[]> destroyEaaBase = o => { Assert.Same(instance, o); calls.Add([7, address, 0, 0, 0, 0, 0, 0]); };
				Action<byte[]> destroyMotionBase = o => { Assert.Same(instance, o); calls.Add([9, address, 0, 0, 0, 0, 0, 0]); };
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x0060A0A4:
						PsoBB.Enemy.EowNpcBody.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						break;
					case 0x0060A388:
						PsoBB.Enemy.EtwNpcBody.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						break;
					case 0x0060A1A4:
						Assert.Equal(vector.GetProperty("returned").GetUInt32(), PsoBB.Enemy.EowNpcBody.CreateModel(host));
						break;
					case 0x0060A488:
						Assert.Equal(vector.GetProperty("returned").GetUInt32(), PsoBB.Enemy.EtwNpcBody.CreateModel(host));
						break;
					case 0x0060A228:
						PsoBB.Enemy.EtwNpcBody.DeletingDestroy(instance, unchecked((int)stack[0]), destroyEaaBase, free);
						break;
					case 0x0060A24C:
						PsoBB.Enemy.EtwNpcBody.Destroy(instance, destroyEaaBase);
						break;
					case 0x0060A29C:
						PsoBB.Enemy.EtwNpcBody.ReleaseModel(host);
						break;
					case 0x0060A50C:
						PsoBB.Enemy.NpcBodyB1FC40.DeletingDestroy(instance, unchecked((int)stack[0]), destroyMotionBase, free);
						break;
					case 0x0060A530:
						PsoBB.Enemy.NpcBodyB1FC40.Destroy(instance, destroyMotionBase);
						break;
					case 0x0060A580:
						PsoBB.Enemy.NpcBodyB1FC40.Construct(instance, stack[0], memory,
							(o, arg) => { Assert.Same(instance, o); calls.Add([10, address, arg, 0, 0, 0, 0, 0]); },
							(o, table, value, flag) => { Assert.Same(instance, o); calls.Add([11, address, table, value, unchecked((uint)flag), 0, 0, 0]); });
						break;
					case 0x0060A640:
						PsoBB.Enemy.SoutokuNpcBody.DeletingDestroy(instance, unchecked((int)stack[0]),
							o => { Assert.Same(instance, o); calls.Add([12, address, 0, 0, 0, 0, 0, 0]); }, free);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("motionAfterHex").GetString(), Convert.ToHexString(motion).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("modelHex").GetString(), Convert.ToHexString(modelBytes).ToLowerInvariant());
				Assert.True(vector.GetProperty("modelUnchanged").GetBoolean());
				Assert.Equal(vector.GetProperty("eowModelAfter").GetUInt32(), PsoBB.Enemy.EowNpcBody.Model);
				Assert.Equal(vector.GetProperty("etwModelAfter").GetUInt32(), PsoBB.Enemy.EtwNpcBody.Model);
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.EowNpcBody.Model = savedEow;
			PsoBB.Enemy.EtwNpcBody.Model = savedEtw;
		}
	}

	private sealed class LoggingNpcBodyModelHost(uint allocation, List<uint[]> calls) : PsoBB.Enemy.INpcBodyModelHost
	{
		public uint Allocate(int size) { calls.Add([4, 0, unchecked((uint)size), 0, 0, 0, 0, 0]); return allocation; }
		public void LoadModel(uint model, int mode, uint descriptor, int argument3, int argument4, int argument5) =>
			calls.Add([5, model, unchecked((uint)mode), descriptor, unchecked((uint)argument3), unchecked((uint)argument4), unchecked((uint)argument5), 0]);
		public void DestroyModel(uint model, int flags) => calls.Add([6, model, unchecked((uint)flags), 0, 0, 0, 0, 0]);
	}

	[Fact]
	public void NpcBodyResourceHooks_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060A0A4_npc_resource.json");
		Assert.Equal(11, vectors.Length);
		float savedA = PsoBB.Enemy.NpcBodyB1FC40.TuningA, savedB = PsoBB.Enemy.NpcBodyB1FC40.TuningB, savedC = PsoBB.Enemy.NpcBodyB1FC40.TuningC;
		int savedBound = PsoBB.Enemy.NpcBodyB1FC40.BoundSharedResource;
		int savedSource = PsoBB.Enemy.MotionTestEntries.SharedEnemyResource;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				byte[] region = Convert.FromHexString(vector.GetProperty("initialHex").GetString()!);
				PsoBB.Enemy.NpcBodyB1FC40.TuningA = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(region.AsSpan(0x4)));
				PsoBB.Enemy.NpcBodyB1FC40.TuningB = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(region.AsSpan(0x8)));
				PsoBB.Enemy.NpcBodyB1FC40.TuningC = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(region.AsSpan(0xC)));
				PsoBB.Enemy.NpcBodyB1FC40.BoundSharedResource = unchecked((int)vector.GetProperty("bound").GetUInt32());
				PsoBB.Enemy.MotionTestEntries.SharedEnemyResource = unchecked((int)vector.GetProperty("source").GetUInt32());
				int returned = 0;
				switch (vector.GetProperty("entry").GetInt32())
				{
					case 0x0060A600:
						returned = PsoBB.Enemy.NpcBodyB1FC40.ReleaseSharedResource();
						break;
					case 0x0060A614:
						PsoBB.Enemy.NpcBodyB1FC40.InitializeTuning();
						break;
					default:
						returned = PsoBB.Enemy.NpcBodyB1FC40.BindSharedResource();
						break;
				}
				BinaryPrimitives.WriteInt32LittleEndian(region.AsSpan(0x4), BitConverter.SingleToInt32Bits(PsoBB.Enemy.NpcBodyB1FC40.TuningA));
				BinaryPrimitives.WriteInt32LittleEndian(region.AsSpan(0x8), BitConverter.SingleToInt32Bits(PsoBB.Enemy.NpcBodyB1FC40.TuningB));
				BinaryPrimitives.WriteInt32LittleEndian(region.AsSpan(0xC), BitConverter.SingleToInt32Bits(PsoBB.Enemy.NpcBodyB1FC40.TuningC));
				BinaryPrimitives.WriteInt32LittleEndian(region.AsSpan(0x10), PsoBB.Enemy.NpcBodyB1FC40.BoundSharedResource);
				Assert.Equal(vector.GetProperty("afterHex").GetString(), Convert.ToHexString(region).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("returned").GetUInt32(), unchecked((uint)returned));
				Assert.Equal(vector.GetProperty("sourceAfter").GetUInt32(), unchecked((uint)PsoBB.Enemy.MotionTestEntries.SharedEnemyResource));
				Assert.True(vector.GetProperty("outsideUnchanged").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcBodyB1FC40.TuningA = savedA;
			PsoBB.Enemy.NpcBodyB1FC40.TuningB = savedB;
			PsoBB.Enemy.NpcBodyB1FC40.TuningC = savedC;
			PsoBB.Enemy.NpcBodyB1FC40.BoundSharedResource = savedBound;
			PsoBB.Enemy.MotionTestEntries.SharedEnemyResource = savedSource;
		}
	}

	[Fact]
	public void D00D01AndKenkyuNpcs_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060B83C_family.json");
		Assert.Equal(43, vectors.Length);
		uint savedD00Textures = PsoBB.Enemy.NpcD00.Textures, savedD00Data = PsoBB.Enemy.NpcD00.Data, savedD00Name = PsoBB.Enemy.NpcD00.TypeName;
		uint savedD01Textures = PsoBB.Enemy.NpcD01.Textures, savedD01Data = PsoBB.Enemy.NpcD01.Data, savedD01Name = PsoBB.Enemy.NpcD01.TypeName;
		uint savedKenkyu = PsoBB.Enemy.NpcKenkyu.Loader, savedKenkyuName = PsoBB.Enemy.NpcKenkyu.TypeName;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint parent = vector.GetProperty("parent").GetUInt32();
				uint spawn = vector.GetProperty("spawn").GetUInt32();
				uint flags = vector.GetProperty("flags").GetUInt32();
				uint[] names = vector.GetProperty("typeRecords").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] dataWords = vector.GetProperty("dataWords").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] globals = vector.GetProperty("globals").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				(PsoBB.Enemy.NpcD00.Textures, PsoBB.Enemy.NpcD00.Data) = (globals[0], globals[1]);
				(PsoBB.Enemy.NpcD01.Textures, PsoBB.Enemy.NpcD01.Data) = (globals[3], globals[4]);
				PsoBB.Enemy.NpcKenkyu.Loader = globals[6];
				PsoBB.Enemy.NpcD00.TypeName = names[0];
				PsoBB.Enemy.NpcD01.TypeName = names[1];
				PsoBB.Enemy.NpcKenkyu.TypeName = names[2];
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] data = new byte[0x20];
				BinaryPrimitives.WriteUInt32LittleEndian(data, dataWords[0]);
				BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x10), dataWords[1]);
				var memory = new RegionMemory().Map(0x40170000, data);
				var host = new LoggingStandardNpcHost(address, instance, settings);
				var archiveHost = new LoggingNpcBodyHost(vector, address);
				uint? returned = null;
				switch (entry)
				{
					case 0x0060B83C: PsoBB.Enemy.NpcD00.Construct(instance, parent, spawn, memory, host); break;
					case 0x0060B930: returned = PsoBB.Enemy.NpcD00.Load(host); break;
					case 0x0060BAD4: PsoBB.Enemy.NpcD01.Construct(instance, parent, spawn, memory, host); break;
					case 0x0060BBC8: returned = PsoBB.Enemy.NpcD01.Load(host); break;
					case 0x0060B9C8: PsoBB.Enemy.NpcD01.Release(host); break;
					case 0x0060B978: PsoBB.Enemy.NpcD01.Destroy(instance, host); break;
					case 0x0060B954: PsoBB.Enemy.NpcD01.DeletingDestroy(instance, flags, host); break;
					case 0x0060BD4C: PsoBB.Enemy.NpcKenkyu.Construct(instance, parent, spawn, host); break;
					case 0x0060BE50: returned = PsoBB.Enemy.NpcKenkyu.Load(archiveHost); break;
					case 0x0060BC60: PsoBB.Enemy.NpcKenkyu.Release(archiveHost); break;
					case 0x0060BC10: PsoBB.Enemy.NpcKenkyu.Destroy(instance, host); break;
					case 0x0060BBEC: PsoBB.Enemy.NpcKenkyu.DeletingDestroy(instance, flags, host); break;
					case 0x0060BEF8: PsoBB.Enemy.NpcKenkyu2.Destroy(instance, host); break;
					case 0x0060BED4: PsoBB.Enemy.NpcKenkyu2.DeletingDestroy(instance, flags, host); break;
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				if (returned is uint value)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), value);
				IEnumerable<uint[]> calls = entry is 0x0060BE50 or 0x0060BC60 ? archiveHost.Calls : host.Calls;
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				uint[] after = vector.GetProperty("globalsAfter").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				Assert.Equal(new[] { after[0], after[1], after[3], after[4], after[6] },
					new[] { PsoBB.Enemy.NpcD00.Textures, PsoBB.Enemy.NpcD00.Data, PsoBB.Enemy.NpcD01.Textures, PsoBB.Enemy.NpcD01.Data, PsoBB.Enemy.NpcKenkyu.Loader });
				Assert.Equal(new[] { globals[2], globals[5], globals[7] }, new[] { after[2], after[5], after[7] });
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			(PsoBB.Enemy.NpcD00.Textures, PsoBB.Enemy.NpcD00.Data, PsoBB.Enemy.NpcD00.TypeName) = (savedD00Textures, savedD00Data, savedD00Name);
			(PsoBB.Enemy.NpcD01.Textures, PsoBB.Enemy.NpcD01.Data, PsoBB.Enemy.NpcD01.TypeName) = (savedD01Textures, savedD01Data, savedD01Name);
			(PsoBB.Enemy.NpcKenkyu.Loader, PsoBB.Enemy.NpcKenkyu.TypeName) = (savedKenkyu, savedKenkyuName);
		}
	}

	[Fact]
	public void EbmEcmEfsmArchiveNpcs_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060C918_family.json");
		Assert.Equal(54, vectors.Length);
		uint savedEbm = PsoBB.Enemy.NpcEbm.Archive, savedEbmName = PsoBB.Enemy.NpcEbm.TypeName;
		uint savedEcm = PsoBB.Enemy.NpcEcm.Archive, savedEcmName = PsoBB.Enemy.NpcEcm.TypeName;
		uint savedEfsm = PsoBB.Enemy.NpcEfsm.Archive, savedEfsmName = PsoBB.Enemy.NpcEfsm.TypeName;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint parent = vector.GetProperty("parent").GetUInt32();
				uint spawn = vector.GetProperty("spawn").GetUInt32();
				uint flags = vector.GetProperty("flags").GetUInt32();
				uint[] names = vector.GetProperty("typeRecords").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] globals = vector.GetProperty("globals").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] headerWords = vector.GetProperty("headerWords").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint loader = vector.GetProperty("loader").GetUInt32();
				uint headerAddress = vector.GetProperty("headerAddress").GetUInt32();
				(PsoBB.Enemy.NpcEbm.Archive, PsoBB.Enemy.NpcEcm.Archive, PsoBB.Enemy.NpcEfsm.Archive) = (globals[1], globals[4], globals[7]);
				(PsoBB.Enemy.NpcEbm.TypeName, PsoBB.Enemy.NpcEcm.TypeName, PsoBB.Enemy.NpcEfsm.TypeName) = (names[0], names[1], names[2]);
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] partsPointer = new byte[4];
				BinaryPrimitives.WriteUInt32LittleEndian(partsPointer, headerAddress);
				byte[] parts = new byte[8];
				BinaryPrimitives.WriteUInt32LittleEndian(parts, headerWords[0]);
				BinaryPrimitives.WriteUInt32LittleEndian(parts.AsSpan(4), headerWords[1]);
				var memory = new RegionMemory().Map(unchecked(loader + 0x42C), partsPointer).Map(unchecked(headerAddress + 8), parts);
				var host = new LoggingStandardNpcHost(address, instance, new uint[4]);
				var archiveHost = new LoggingNpcBodyHost(vector, address);
				uint? returned = null;
				switch (entry)
				{
					case 0x0060CA78: PsoBB.Enemy.NpcEbm.Construct(instance, parent, spawn, memory, host); break;
					case 0x0060C93C: PsoBB.Enemy.NpcEbm.Destroy(instance, host); break;
					case 0x0060C918: PsoBB.Enemy.NpcEbm.DeletingDestroy(instance, flags, host); break;
					case 0x0060CB78: returned = PsoBB.Enemy.NpcEbm.Load(archiveHost); break;
					case 0x0060C98C: PsoBB.Enemy.NpcEbm.Release(archiveHost); break;
					case 0x0060CD5C: PsoBB.Enemy.NpcEcm.Construct(instance, parent, spawn, memory, host); break;
					case 0x0060CC20: PsoBB.Enemy.NpcEcm.Destroy(instance, host); break;
					case 0x0060CBFC: PsoBB.Enemy.NpcEcm.DeletingDestroy(instance, flags, host); break;
					case 0x0060CE5C: returned = PsoBB.Enemy.NpcEcm.Load(archiveHost); break;
					case 0x0060CC70: PsoBB.Enemy.NpcEcm.Release(archiveHost); break;
					case 0x0060D040: PsoBB.Enemy.NpcEfsm.Construct(instance, parent, spawn, memory, host); break;
					case 0x0060CF04: PsoBB.Enemy.NpcEfsm.Destroy(instance, host); break;
					case 0x0060CEE0: PsoBB.Enemy.NpcEfsm.DeletingDestroy(instance, flags, host); break;
					case 0x0060CF54: PsoBB.Enemy.NpcEfsm.Release(archiveHost); break;
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				if (returned is uint value)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), value);
				bool usesArchive = entry is 0x0060CB78 or 0x0060C98C or 0x0060CE5C or 0x0060CC70 or 0x0060CF54;
				IEnumerable<uint[]> calls = usesArchive ? archiveHost.Calls : host.Calls;
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				uint[] after = vector.GetProperty("globalsAfter").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				Assert.Equal(new[] { after[1], after[4], after[7] },
					new[] { PsoBB.Enemy.NpcEbm.Archive, PsoBB.Enemy.NpcEcm.Archive, PsoBB.Enemy.NpcEfsm.Archive });
				Assert.Equal(globals.Where((_, i) => i is not (1 or 4 or 7)), after.Where((_, i) => i is not (1 or 4 or 7)));
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			(PsoBB.Enemy.NpcEbm.Archive, PsoBB.Enemy.NpcEbm.TypeName) = (savedEbm, savedEbmName);
			(PsoBB.Enemy.NpcEcm.Archive, PsoBB.Enemy.NpcEcm.TypeName) = (savedEcm, savedEcmName);
			(PsoBB.Enemy.NpcEfsm.Archive, PsoBB.Enemy.NpcEfsm.TypeName) = (savedEfsm, savedEfsmName);
		}
	}

	private sealed class LoggingArchiveNpcBodyHost(JsonElement vector, uint objectAddress) : PsoBB.Enemy.INpcBodyHost
	{
		public List<uint[]> Calls { get; } = [];
		private void Log(uint ident, uint ecx, params uint[] args)
		{
			uint[] call = new uint[8];
			call[0] = ident;
			call[1] = ecx;
			args.CopyTo(call, 2);
			Calls.Add(call);
		}
		private uint Value(string name) => vector.TryGetProperty(name, out JsonElement value) ? value.GetUInt32() : 0;
		public void DestroySoutokuBase(byte[] instance) => Log(1, objectAddress);
		public void DestroyNpcBase(byte[] instance) => throw new InvalidOperationException("unexpected 0x60A530");
		public void Free(byte[] instance) => Log(3, 0, objectAddress);
		public void DeleteArchive(uint archive, int flags) => Log(4, archive, (uint)flags);
		public void ConstructSoutokuBase(byte[] instance, uint parent) => Log(5, objectAddress, parent);
		public void ConstructNpcBase(byte[] instance, uint parent) => throw new InvalidOperationException("unexpected 0x60A580");
		public void ApplySpawn(byte[] instance, uint spawn) => Log(7, objectAddress, spawn);
		public void FinishSetup(byte[] instance) => Log(8, objectAddress);
		public uint Allocate(int size) { Log(9, 0, (uint)size); return Value("allocated"); }
		public void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4) =>
			Log(10, archive, (uint)kind, descriptor, (uint)arg2, (uint)arg3, (uint)arg4);
		public void ReleaseTexture(uint texture) => throw new InvalidOperationException("unexpected 0x829DE0");
		public void FreeBuffer(uint buffer) => throw new InvalidOperationException("unexpected 0x82E960");
		public void FreeFile(uint file) => throw new InvalidOperationException("unexpected 0x5B9BAC");
		public uint LoadFile(uint name) => throw new InvalidOperationException("unexpected 0x5B938C");
		public uint LoadTexture(uint name) => throw new InvalidOperationException("unexpected 0x8009DC");
		public byte[] Resolve(uint address)
		{
			byte[] record = new byte[0x440];
			if (address == Value("modelAddress"))
			{
				BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x42C), Value("modelHeaderAddress"));
			}
			else if (address == Value("modelHeaderAddress"))
			{
				BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(8), Value("headerWord8"));
				BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xC), Value("headerWordC"));
			}
			else
			{
				throw new InvalidOperationException($"unexpected resolve of {address:X8}");
			}
			return record;
		}
	}

	[Fact]
	public void EmNpcBodies_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060D140_family.json");
		Assert.Equal(47, vectors.Length);
		uint savedEfsm = PsoBB.Enemy.EfsmNpcBody.Model;
		uint savedEfm = PsoBB.Enemy.EfmNpcBody.Model, savedEfmTag = PsoBB.Enemy.EfmNpcBody.TypeTag;
		uint savedEmm = PsoBB.Enemy.EmmNpcBody.Model, savedEmmTag = PsoBB.Enemy.EmmNpcBody.TypeTag;
		uint savedEom = PsoBB.Enemy.EomNpcBody.Model;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] tags = vector.GetProperty("tags").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] before = vector.GetProperty("modelsBefore").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				PsoBB.Enemy.EfsmNpcBody.Model = before[0];
				PsoBB.Enemy.EfmNpcBody.Model = before[1];
				PsoBB.Enemy.EmmNpcBody.Model = before[2];
				PsoBB.Enemy.EomNpcBody.Model = before[3];
				PsoBB.Enemy.EfmNpcBody.TypeTag = tags[0];
				PsoBB.Enemy.EmmNpcBody.TypeTag = tags[1];
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				var host = new LoggingArchiveNpcBodyHost(vector, address);
				int flags = vector.TryGetProperty("flags", out JsonElement f) ? unchecked((int)f.GetUInt32()) : 0;
				uint parent = vector.TryGetProperty("parent", out JsonElement p) ? p.GetUInt32() : 0;
				uint spawn = vector.TryGetProperty("spawn", out JsonElement s) ? s.GetUInt32() : 0;
				uint? returned = null;
				switch (entry)
				{
					case 0x0060D140: returned = PsoBB.Enemy.EfsmNpcBody.LoadModel(host); break;
					case 0x0060D1C4: PsoBB.Enemy.EfmNpcBody.DeletingDestroy(instance, flags, host); break;
					case 0x0060D1E8: PsoBB.Enemy.EfmNpcBody.Destroy(instance, host); break;
					case 0x0060D238: PsoBB.Enemy.EfmNpcBody.UnloadModel(host); break;
					case 0x0060D324: PsoBB.Enemy.EfmNpcBody.Construct(instance, parent, spawn, host); returned = address; break;
					case 0x0060D424: returned = PsoBB.Enemy.EfmNpcBody.LoadModel(host); break;
					case 0x0060D4A8: PsoBB.Enemy.EmmNpcBody.DeletingDestroy(instance, flags, host); break;
					case 0x0060D4CC: PsoBB.Enemy.EmmNpcBody.Destroy(instance, host); break;
					case 0x0060D51C: PsoBB.Enemy.EmmNpcBody.UnloadModel(host); break;
					case 0x0060D608: PsoBB.Enemy.EmmNpcBody.Construct(instance, parent, spawn, host); returned = address; break;
					case 0x0060D708: returned = PsoBB.Enemy.EmmNpcBody.LoadModel(host); break;
					case 0x0060D78C: PsoBB.Enemy.EomNpcBody.DeletingDestroy(instance, flags, host); break;
					case 0x0060D7B0: PsoBB.Enemy.EomNpcBody.Destroy(instance, host); break;
					case 0x0060D800: PsoBB.Enemy.EomNpcBody.UnloadModel(host); break;
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				if (returned is uint result)
				{
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("modelsAfter").EnumerateArray().Select(x => x.GetUInt32()),
					new[] { PsoBB.Enemy.EfsmNpcBody.Model, PsoBB.Enemy.EfmNpcBody.Model, PsoBB.Enemy.EmmNpcBody.Model, PsoBB.Enemy.EomNpcBody.Model });
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.EfsmNpcBody.Model = savedEfsm;
			(PsoBB.Enemy.EfmNpcBody.Model, PsoBB.Enemy.EfmNpcBody.TypeTag) = (savedEfm, savedEfmTag);
			(PsoBB.Enemy.EmmNpcBody.Model, PsoBB.Enemy.EmmNpcBody.TypeTag) = (savedEmm, savedEmmTag);
			PsoBB.Enemy.EomNpcBody.Model = savedEom;
		}
	}

	[Fact]
	public void NpcB00B01NurseBodies_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060FE14_family.json");
		Assert.Equal(49, vectors.Length);
		uint savedB00Textures = PsoBB.Enemy.NpcB00.Textures, savedB00Data = PsoBB.Enemy.NpcB00.Data;
		uint savedB01Textures = PsoBB.Enemy.NpcB01.Textures, savedB01Data = PsoBB.Enemy.NpcB01.Data;
		uint savedNurse = PsoBB.Enemy.NurseNpcBody.Model;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				uint[] typeWords = vector.GetProperty("typeWords").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				byte[] modelBytes = Convert.FromHexString(vector.GetProperty("modelHex").GetString()!);
				RegionMemory memory = new RegionMemory()
					.Map(PsoBB.Enemy.NpcB00.TypeWordGlobal, BitConverter.GetBytes(typeWords[0]))
					.Map(PsoBB.Enemy.NpcB01.TypeWordGlobal, BitConverter.GetBytes(typeWords[1]))
					.Map(PsoBB.Enemy.NurseNpcBody.TypeWordGlobal, BitConverter.GetBytes(typeWords[2]))
					.Map(vector.GetProperty("dataAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("dataHex").GetString()!))
					.Map(vector.GetProperty("model").GetUInt32(), modelBytes)
					.Map(vector.GetProperty("parts").GetUInt32(), Convert.FromHexString(vector.GetProperty("partsHex").GetString()!));
				JsonElement globals = vector.GetProperty("globals");
				PsoBB.Enemy.NpcB00.Textures = globals.GetProperty("00A8E9AC").GetUInt32();
				PsoBB.Enemy.NpcB00.Data = globals.GetProperty("00A8E9B0").GetUInt32();
				PsoBB.Enemy.NpcB01.Textures = globals.GetProperty("00A8E9B8").GetUInt32();
				PsoBB.Enemy.NpcB01.Data = globals.GetProperty("00A8E9BC").GetUInt32();
				PsoBB.Enemy.NurseNpcBody.Model = globals.GetProperty("00A8E9C4").GetUInt32();
				List<uint[]> calls = [];
				LoggingNpcBodyModelHost modelHost = new(settings[2], calls);
				LoggingStandardNpcHost standardHost = new(address, instance, [0, 0, settings[0], settings[1]]);
				Action<byte[], uint> constructBase = (o, arg) => { Assert.Same(instance, o); calls.Add([1, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[], uint> setup = (o, arg) => { Assert.Same(instance, o); calls.Add([2, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[]> finish = o => { Assert.Same(instance, o); calls.Add([3, address, 0, 0, 0, 0, 0, 0]); };
				Func<byte[], uint> free = o => { Assert.Same(instance, o); calls.Add([7, 0, address, 0, 0, 0, 0, 0]); return settings[4]; };
				Func<byte[], uint> destroyBase = o => { Assert.Same(instance, o); calls.Add([13, address, 0, 0, 0, 0, 0, 0]); return settings[3]; };
				uint returned = vector.GetProperty("returned").GetUInt32();
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x0060FF70:
						PsoBB.Enemy.NpcB00.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						Assert.Equal(address, returned);
						break;
					case 0x00610208:
						PsoBB.Enemy.NpcB01.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						Assert.Equal(address, returned);
						break;
					case 0x00610480:
						PsoBB.Enemy.NurseNpcBody.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						Assert.Equal(address, returned);
						break;
					case 0x0060FE14:
						Assert.Equal(returned, PsoBB.Enemy.NpcB00.Destroy(instance, destroyBase));
						break;
					case 0x006100AC:
						Assert.Equal(returned, PsoBB.Enemy.NpcB01.Destroy(instance, destroyBase));
						break;
					case 0x00610344:
						Assert.Equal(returned, PsoBB.Enemy.NurseNpcBody.Destroy(instance, destroyBase));
						break;
					case 0x00610088:
						Assert.Equal(returned, PsoBB.Enemy.NpcB01.DeletingDestroy(instance, stack[0], destroyBase, free));
						break;
					case 0x00610320:
						Assert.Equal(returned, PsoBB.Enemy.NurseNpcBody.DeletingDestroy(instance, stack[0], destroyBase, free));
						break;
					case 0x00610064:
						Assert.Equal(returned, PsoBB.Enemy.NpcB00.Load(standardHost));
						break;
					case 0x006102FC:
						Assert.Equal(returned, PsoBB.Enemy.NpcB01.Load(standardHost));
						break;
					case 0x0060FE64:
						PsoBB.Enemy.NpcB00.Release(standardHost);
						break;
					case 0x006100FC:
						PsoBB.Enemy.NpcB01.Release(standardHost);
						break;
					case 0x00610394:
						PsoBB.Enemy.NurseNpcBody.ReleaseModel(modelHost);
						break;
					case 0x00610580:
						Assert.Equal(returned, PsoBB.Enemy.NurseNpcBody.CreateModel(modelHost));
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				calls.AddRange(standardHost.Calls);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("modelHex").GetString(), Convert.ToHexString(modelBytes).ToLowerInvariant());
				JsonElement after = vector.GetProperty("globalsAfter");
				Assert.Equal(after.GetProperty("00A8E9AC").GetUInt32(), PsoBB.Enemy.NpcB00.Textures);
				Assert.Equal(after.GetProperty("00A8E9B0").GetUInt32(), PsoBB.Enemy.NpcB00.Data);
				Assert.Equal(after.GetProperty("00A8E9B8").GetUInt32(), PsoBB.Enemy.NpcB01.Textures);
				Assert.Equal(after.GetProperty("00A8E9BC").GetUInt32(), PsoBB.Enemy.NpcB01.Data);
				Assert.Equal(after.GetProperty("00A8E9C4").GetUInt32(), PsoBB.Enemy.NurseNpcBody.Model);
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("modelUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcB00.Textures = savedB00Textures;
			PsoBB.Enemy.NpcB00.Data = savedB00Data;
			PsoBB.Enemy.NpcB01.Textures = savedB01Textures;
			PsoBB.Enemy.NpcB01.Data = savedB01Data;
			PsoBB.Enemy.NurseNpcBody.Model = savedNurse;
		}
	}

	[Fact]
	public void BodyAndStandardNpcH0x_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060E1F4_family.json");
		Assert.Equal(53, vectors.Length);
		uint savedMomoka = PsoBB.Enemy.NpcMomoka.Loader, savedMomokaName = PsoBB.Enemy.NpcMomoka.TypeName;
		uint savedH00Textures = PsoBB.Enemy.NpcH00.Textures, savedH00Data = PsoBB.Enemy.NpcH00.Data, savedH00Name = PsoBB.Enemy.NpcH00.TypeName;
		uint savedH01Textures = PsoBB.Enemy.NpcH01.Textures, savedH01Data = PsoBB.Enemy.NpcH01.Data, savedH01Name = PsoBB.Enemy.NpcH01.TypeName;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				Dictionary<string, uint> globals = vector.GetProperty("globals").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetUInt32());
				uint Global(string key) => globals.TryGetValue(key, out uint found) ? found : 0;
				PsoBB.Enemy.NpcMomoka.Loader = Global("00A8E8FC");
				PsoBB.Enemy.NpcH00.Textures = Global("00A8E908");
				PsoBB.Enemy.NpcH00.Data = Global("00A8E90C");
				PsoBB.Enemy.NpcH01.Textures = Global("00A8E914");
				PsoBB.Enemy.NpcH01.Data = Global("00A8E918");
				uint name = vector.GetProperty("name").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("relAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("relHex").GetString()!));
				LoggingStandardNpcHost host = new(address, instance, settings);
				LoggingBodyNpcHost bodyHost = new(address, instance, settings);
				uint? returned = null;
				switch (entry)
				{
					case 0x0060E1F4:
						PsoBB.Enemy.NpcMomoka.TypeName = name;
						PsoBB.Enemy.NpcMomoka.Construct(instance, stack[0], stack[1], bodyHost);
						returned = address;
						break;
					case 0x0060E2F8: returned = PsoBB.Enemy.NpcMomoka.CreateLoader(bodyHost); break;
					case 0x0060E4FC:
						PsoBB.Enemy.NpcH00.TypeName = name;
						PsoBB.Enemy.NpcH00.Construct(instance, stack[0], stack[1], memory, host);
						returned = address;
						break;
					case 0x0060E794:
						PsoBB.Enemy.NpcH01.TypeName = name;
						PsoBB.Enemy.NpcH01.Construct(instance, stack[0], stack[1], memory, host);
						returned = address;
						break;
					case 0x0060E3A0: PsoBB.Enemy.NpcH00.Destroy(instance, host); break;
					case 0x0060E638: PsoBB.Enemy.NpcH01.Destroy(instance, host); break;
					case 0x0060E8D0: PsoBB.Enemy.NpcI00.Destroy(instance, bodyHost); break;
					case 0x0060E37C: PsoBB.Enemy.NpcH00.DeletingDestroy(instance, stack[0], host); break;
					case 0x0060E614: PsoBB.Enemy.NpcH01.DeletingDestroy(instance, stack[0], host); break;
					case 0x0060E8AC: PsoBB.Enemy.NpcI00.DeletingDestroy(instance, stack[0], bodyHost); break;
					case 0x0060E5F0: returned = PsoBB.Enemy.NpcH00.Load(host); break;
					case 0x0060E888: returned = PsoBB.Enemy.NpcH01.Load(host); break;
					case 0x0060E3F0: PsoBB.Enemy.NpcH00.Release(host); break;
					case 0x0060E688: PsoBB.Enemy.NpcH01.Release(host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				List<uint[]> calls = host.Calls.Count != 0 ? host.Calls : bodyHost.Calls;
				Assert.True(host.Calls.Count == 0 || bodyHost.Calls.Count == 0);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				JsonElement after = vector.GetProperty("globalsAfter");
				Assert.Equal(after.GetProperty("00A8E8FC").GetUInt32(), PsoBB.Enemy.NpcMomoka.Loader);
				Assert.Equal(after.GetProperty("00A8E908").GetUInt32(), PsoBB.Enemy.NpcH00.Textures);
				Assert.Equal(after.GetProperty("00A8E90C").GetUInt32(), PsoBB.Enemy.NpcH00.Data);
				Assert.Equal(after.GetProperty("00A8E914").GetUInt32(), PsoBB.Enemy.NpcH01.Textures);
				Assert.Equal(after.GetProperty("00A8E918").GetUInt32(), PsoBB.Enemy.NpcH01.Data);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcMomoka.Loader = savedMomoka;
			PsoBB.Enemy.NpcMomoka.TypeName = savedMomokaName;
			PsoBB.Enemy.NpcH00.Textures = savedH00Textures;
			PsoBB.Enemy.NpcH00.Data = savedH00Data;
			PsoBB.Enemy.NpcH00.TypeName = savedH00Name;
			PsoBB.Enemy.NpcH01.Textures = savedH01Textures;
			PsoBB.Enemy.NpcH01.Data = savedH01Data;
			PsoBB.Enemy.NpcH01.TypeName = savedH01Name;
		}
	}

	private sealed class LoggingBodyNpcHost(uint objectAddress, byte[] instance, uint[] settings) : PsoBB.Enemy.IBodyNpcHost
	{
		public List<uint[]> Calls { get; } = [];
		private uint Address(byte[] target) => ReferenceEquals(target, instance) ? objectAddress : throw new InvalidOperationException("Unknown object.");
		private void Log(uint ident, uint ecx, uint a0 = 0, uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0) => Calls.Add([ident, ecx, a0, a1, a2, a3, a4, 0]);
		public void ConstructBase(byte[] target, uint argument) => Log(13, Address(target), argument);
		public void ApplySpawnRecord(byte[] target, uint spawnRecord) => Log(2, Address(target), spawnRecord);
		public void FinishConstruct(byte[] target) => Log(3, Address(target));
		public uint GetLoaderModel(uint loader, int index) { Log(4, loader, (uint)index); return settings[0]; }
		public uint GetLoaderTextures(uint loader, int index) { Log(5, loader, (uint)index); return settings[1]; }
		public void DestroyBase(byte[] target) => Log(14, Address(target));
		public void Free(byte[] target) => Log(7, 0, Address(target));
		public uint Allocate(int size) { Log(15, 0, (uint)size); return settings[4]; }
		public void LoadArchive(uint loader, int mode, uint descriptor, int argument3, int argument4, int argument5) =>
			Log(16, loader, (uint)mode, descriptor, (uint)argument3, (uint)argument4, (uint)argument5);
	}

	[Fact]
	public void TownNpcDataObjects_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060E920_family.json");
		Assert.Equal(46, vectors.Length);
		uint savedI00Textures = PsoBB.Enemy.NpcI00.Textures, savedI00Data = PsoBB.Enemy.NpcI00.Data, savedI00Name = PsoBB.Enemy.NpcI00.TypeName;
		uint savedI01Textures = PsoBB.Enemy.NpcI01.Textures, savedI01Data = PsoBB.Enemy.NpcI01.Data, savedI01Name = PsoBB.Enemy.NpcI01.TypeName;
		uint savedTownName = PsoBB.Enemy.TownNpc.TypeName;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				Dictionary<string, uint> globals = vector.GetProperty("globals").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetUInt32());
				uint Global(string key) => globals.TryGetValue(key, out uint found) ? found : 0;
				PsoBB.Enemy.NpcI00.Textures = Global("00A8E920");
				PsoBB.Enemy.NpcI00.Data = Global("00A8E924");
				PsoBB.Enemy.NpcI01.Textures = Global("00A8E92C");
				PsoBB.Enemy.NpcI01.Data = Global("00A8E930");
				uint name = vector.GetProperty("name").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("relAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("relHex").GetString()!));
				LoggingStandardNpcHost host = new(address, instance, settings);
				uint Address(byte[] target) => ReferenceEquals(target, instance) ? address : throw new InvalidOperationException("Unknown object.");
				void ConstructBodyBase(byte[] target, uint argument) => host.Calls.Add([13, Address(target), argument, 0, 0, 0, 0, 0]);
				void DestroyBodyBase(byte[] target) => host.Calls.Add([14, Address(target), 0, 0, 0, 0, 0, 0]);
				void DestroyB00(byte[] target) => host.Calls.Add([15, Address(target), 0, 0, 0, 0, 0, 0]);
				uint? returned = null;
				switch (entry)
				{
					case 0x0060EA2C:
						PsoBB.Enemy.NpcI00.TypeName = name;
						PsoBB.Enemy.NpcI00.Construct(instance, stack[0], stack[1], memory, ConstructBodyBase, host);
						returned = address;
						break;
					case 0x0060ECC4:
						PsoBB.Enemy.NpcI01.TypeName = name;
						PsoBB.Enemy.NpcI01.Construct(instance, stack[0], stack[1], memory, ConstructBodyBase, host);
						returned = address;
						break;
					case 0x0060EF70:
						PsoBB.Enemy.TownNpc.TypeName = name;
						PsoBB.Enemy.TownNpc.Construct(instance, stack[0], stack[1], stack[2], host);
						returned = address;
						break;
					case 0x0060EB68: PsoBB.Enemy.NpcI01.Destroy(instance, DestroyBodyBase); break;
					case 0x0060EE00: PsoBB.Enemy.TownNpc.Destroy(instance, host); break;
					case 0x0060EB44: PsoBB.Enemy.NpcI01.DeletingDestroy(instance, stack[0], DestroyBodyBase, host); break;
					case 0x0060EDDC: PsoBB.Enemy.TownNpc.DeletingDestroy(instance, stack[0], host); break;
					case 0x0060FDF0: PsoBB.Enemy.NpcB00.DeletingDestroy(instance, stack[0], DestroyB00, host); break;
					case 0x0060EB20: returned = PsoBB.Enemy.NpcI00.Load(host); break;
					case 0x0060EDB8: returned = PsoBB.Enemy.NpcI01.Load(host); break;
					case 0x0060E920: PsoBB.Enemy.NpcI00.Release(host); break;
					case 0x0060EBB8: PsoBB.Enemy.NpcI01.Release(host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				JsonElement after = vector.GetProperty("globalsAfter");
				Assert.Equal(after.GetProperty("00A8E920").GetUInt32(), PsoBB.Enemy.NpcI00.Textures);
				Assert.Equal(after.GetProperty("00A8E924").GetUInt32(), PsoBB.Enemy.NpcI00.Data);
				Assert.Equal(after.GetProperty("00A8E92C").GetUInt32(), PsoBB.Enemy.NpcI01.Textures);
				Assert.Equal(after.GetProperty("00A8E930").GetUInt32(), PsoBB.Enemy.NpcI01.Data);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcI00.Textures = savedI00Textures;
			PsoBB.Enemy.NpcI00.Data = savedI00Data;
			PsoBB.Enemy.NpcI00.TypeName = savedI00Name;
			PsoBB.Enemy.NpcI01.Textures = savedI01Textures;
			PsoBB.Enemy.NpcI01.Data = savedI01Data;
			PsoBB.Enemy.NpcI01.TypeName = savedI01Name;
			PsoBB.Enemy.TownNpc.TypeName = savedTownName;
		}
	}

	[Fact]
	public void TownNpcModels_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060E920_town_models.json");
		Assert.Equal(27, vectors.Length);
		uint[] saved = PsoBB.Enemy.TownNpc.Models.ToArray();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint[] slots = vector.GetProperty("slots").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				slots.CopyTo(PsoBB.Enemy.TownNpc.Models, 0);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("tablesAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("tablesHex").GetString()!));
				List<uint[]> calls = [];
				TownModelHost host = new(vector.GetProperty("allocations").EnumerateArray().Select(x => x.GetUInt32()).ToArray(), calls);
				int category = unchecked((int)vector.GetProperty("category").GetUInt32());
				switch (entry)
				{
					case 0x0060EE50:
						PsoBB.Enemy.TownNpc.ReleaseModels(host);
						break;
					case 0x0060FCA4:
						uint returned = PsoBB.Enemy.TownNpc.LoadModels(memory, () => { calls.Add([1, 0, 0, 0, 0, 0, 0, 0]); return category; }, host);
						Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
						break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("slotsAfter").EnumerateArray().Select(x => x.GetUInt32()), PsoBB.Enemy.TownNpc.Models);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			saved.CopyTo(PsoBB.Enemy.TownNpc.Models, 0);
		}
	}

	private sealed class TownModelHost(uint[] allocations, List<uint[]> calls) : PsoBB.Enemy.INpcBodyModelHost
	{
		private int _next;
		public uint Allocate(int size) { calls.Add([4, 0, unchecked((uint)size), 0, 0, 0, 0, 0]); return allocations[_next++]; }
		public void LoadModel(uint model, int mode, uint descriptor, int argument3, int argument4, int argument5) =>
			calls.Add([5, model, unchecked((uint)mode), descriptor, unchecked((uint)argument3), unchecked((uint)argument4), unchecked((uint)argument5), 0]);
		public void DestroyModel(uint model, int flags) => calls.Add([6, model, unchecked((uint)flags), 0, 0, 0, 0, 0]);
	}

	[Fact]
	public void NpcKenkyu2KenkyuWBaseFamily_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060C034_family.json");
		Assert.Equal(56, vectors.Length);
		uint savedKenkyu2Loader = PsoBB.Enemy.NpcKenkyu2.Loader, savedKenkyu2Name = PsoBB.Enemy.NpcKenkyu2.TypeName;
		uint savedKenkyuWLoader = PsoBB.Enemy.NpcKenkyuW.Loader, savedKenkyuWName = PsoBB.Enemy.NpcKenkyuW.TypeName;
		uint savedArchive = PsoBB.Enemy.NpcB215C0.CharacterArchive, savedB215C0Name = PsoBB.Enemy.NpcB215C0.TypeName;
		float savedTuningA = PsoBB.Enemy.NpcBase.TuningA, savedTuningB = PsoBB.Enemy.NpcBase.TuningB, savedTuningC = PsoBB.Enemy.NpcBase.TuningC;
		int savedBound = PsoBB.Enemy.NpcBase.BoundSharedResource, savedShared = PsoBB.Enemy.MotionTestEntries.SharedEnemyResource;
		const uint GlobalsBase = 0x00A8E860;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint name = vector.GetProperty("name").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] archive = Convert.FromHexString(vector.GetProperty("archiveHex").GetString()!);
				byte[] parts = Convert.FromHexString(vector.GetProperty("partsHex").GetString()!);
				byte[] motion = Convert.FromHexString(vector.GetProperty("motionHex").GetString()!);
				uint cell = vector.GetProperty("cell").GetUInt32();
				byte[] holder = new byte[4], cellBytes = new byte[4];
				BinaryPrimitives.WriteUInt32LittleEndian(holder, cell);
				BinaryPrimitives.WriteUInt32LittleEndian(cellBytes, vector.GetProperty("cellValue").GetUInt32());
				RegionMemory memory = new RegionMemory()
					.Map(vector.GetProperty("archive").GetUInt32(), archive)
					.Map(vector.GetProperty("parts").GetUInt32(), parts)
					.Map(vector.GetProperty("motion").GetUInt32(), motion)
					.Map(0x00A8E4C4, holder)
					.Map(cell, cellBytes);
				uint Global(uint at) => BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan((int)(at - GlobalsBase)));
				PsoBB.Enemy.NpcKenkyu2.Loader = Global(0x00A8E874);
				PsoBB.Enemy.NpcKenkyuW.Loader = Global(0x00A8E880);
				PsoBB.Enemy.NpcBase.BoundSharedResource = (int)Global(0x00A8E89C);
				PsoBB.Enemy.MotionTestEntries.SharedEnemyResource = (int)vector.GetProperty("shared").GetUInt32();
				PsoBB.Enemy.NpcB215C0.CharacterArchive = vector.GetProperty("archive").GetUInt32();
				LoggingStandardNpcHost standardHost = new(address, instance, settings);
				LoggingNpcB215C0Host b215Host = new(address, instance);
				List<uint[]> baseCalls = [];
				uint Address(byte[] target) => ReferenceEquals(target, instance) ? address : throw new InvalidOperationException("Unknown object.");
				void ConstructBase(byte[] target, uint argument) => baseCalls.Add([13, Address(target), argument, 0, 0, 0, 0, 0]);
				void SetMotion(byte[] target, uint table, uint value, int flag) => baseCalls.Add([15, Address(target), table, value, unchecked((uint)flag), 0, 0, 0]);
				void DestroyBase(byte[] target) => baseCalls.Add([14, Address(target), 0, 0, 0, 0, 0, 0]);
				void Free(byte[] target) => baseCalls.Add([7, 0, Address(target), 0, 0, 0, 0, 0]);
				uint? returned = null;
				List<uint[]> calls = standardHost.Calls;
				switch (entry)
				{
					case 0x0060C034:
						PsoBB.Enemy.NpcKenkyu2.TypeName = name;
						PsoBB.Enemy.NpcKenkyu2.Construct(instance, stack[0], stack[1], standardHost);
						returned = address;
						break;
					case 0x0060C31C:
						PsoBB.Enemy.NpcKenkyuW.TypeName = name;
						PsoBB.Enemy.NpcKenkyuW.Construct(instance, stack[0], stack[1], standardHost);
						returned = address;
						break;
					case 0x0060C1E0: PsoBB.Enemy.NpcKenkyuW.Destroy(instance, standardHost); break;
					case 0x0060C1BC: PsoBB.Enemy.NpcKenkyuW.DeletingDestroy(instance, stack[0], standardHost); break;
					case 0x0060C5E4:
						PsoBB.Enemy.NpcB215C0.TypeName = name;
						PsoBB.Enemy.NpcB215C0.Construct(instance, stack[0], stack[1], memory, b215Host);
						returned = address;
						calls = b215Host.Calls;
						break;
					case 0x0060C4C8: PsoBB.Enemy.NpcB215C0.Destroy(instance, b215Host); calls = b215Host.Calls; break;
					case 0x0060C4A4: PsoBB.Enemy.NpcB215C0.DeletingDestroy(instance, stack[0], b215Host); calls = b215Host.Calls; break;
					case 0x0060C858:
						PsoBB.Enemy.NpcBase.Construct(instance, stack[0], memory, ConstructBase, SetMotion);
						returned = address;
						calls = baseCalls;
						break;
					case 0x0060C7E4: PsoBB.Enemy.NpcBase.Destroy(instance, DestroyBase); calls = baseCalls; break;
					case 0x0060C7C0: PsoBB.Enemy.NpcBase.DeletingDestroy(instance, unchecked((int)stack[0]), DestroyBase, Free); calls = baseCalls; break;
					case 0x0060C834: returned = (uint)PsoBB.Enemy.NpcBase.SelectMotion(instance, unchecked((int)stack[0])); break;
					case 0x0060C8D8: returned = unchecked((uint)PsoBB.Enemy.NpcBase.ReleaseSharedResource()); break;
					case 0x0060C8EC:
						PsoBB.Enemy.NpcBase.InitializeTuning();
						BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x30), BitConverter.SingleToInt32Bits(PsoBB.Enemy.NpcBase.TuningA));
						BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x34), BitConverter.SingleToInt32Bits(PsoBB.Enemy.NpcBase.TuningB));
						BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x38), BitConverter.SingleToInt32Bits(PsoBB.Enemy.NpcBase.TuningC));
						break;
					case 0x0060C90C: returned = unchecked((uint)PsoBB.Enemy.NpcBase.BindSharedResource()); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				uint[][] expectedCalls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
				Assert.Equal(expectedCalls.Length, calls.Count);
				for (int i = 0; i < expectedCalls.Length; i++)
					Assert.Equal(expectedCalls[i], calls[i]);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("motionAfterHex").GetString(), Convert.ToHexString(motion).ToLowerInvariant());
				Assert.True(vector.GetProperty("archiveUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("partsUnchanged").GetBoolean());
				BinaryPrimitives.WriteUInt32LittleEndian(globals.AsSpan(0x14), PsoBB.Enemy.NpcKenkyu2.Loader);
				BinaryPrimitives.WriteUInt32LittleEndian(globals.AsSpan(0x20), PsoBB.Enemy.NpcKenkyuW.Loader);
				BinaryPrimitives.WriteInt32LittleEndian(globals.AsSpan(0x3C), PsoBB.Enemy.NpcBase.BoundSharedResource);
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(globals).ToLowerInvariant());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcKenkyu2.Loader = savedKenkyu2Loader;
			PsoBB.Enemy.NpcKenkyu2.TypeName = savedKenkyu2Name;
			PsoBB.Enemy.NpcKenkyuW.Loader = savedKenkyuWLoader;
			PsoBB.Enemy.NpcKenkyuW.TypeName = savedKenkyuWName;
			PsoBB.Enemy.NpcB215C0.CharacterArchive = savedArchive;
			PsoBB.Enemy.NpcB215C0.TypeName = savedB215C0Name;
			PsoBB.Enemy.NpcBase.TuningA = savedTuningA;
			PsoBB.Enemy.NpcBase.TuningB = savedTuningB;
			PsoBB.Enemy.NpcBase.TuningC = savedTuningC;
			PsoBB.Enemy.NpcBase.BoundSharedResource = savedBound;
			PsoBB.Enemy.MotionTestEntries.SharedEnemyResource = savedShared;
		}
	}

	private sealed class LoggingNpcB215C0Host(uint objectAddress, byte[] instance) : PsoBB.Enemy.INpcB215C0Host
	{
		public List<uint[]> Calls { get; } = [];
		private uint Address(byte[] target) => ReferenceEquals(target, instance) ? objectAddress : throw new InvalidOperationException("Unknown object.");
		private void Log(uint ident, uint ecx, uint first = 0, uint second = 0, uint third = 0) => Calls.Add([ident, ecx, first, second, third, 0, 0, 0]);
		public void ConstructBase(byte[] target, uint argument) => Log(13, Address(target), argument);
		public void ApplySpawnRecord(byte[] target, uint spawnRecord) => Log(2, Address(target), spawnRecord);
		public void UpdateLevel(byte[] target, int low, int high) => Log(16, Address(target), unchecked((uint)low), unchecked((uint)high));
		public void SetMotion(byte[] target, uint table, uint value, int flag) => Log(15, Address(target), table, value, unchecked((uint)flag));
		public void ApplyParameterRecord(byte[] target, uint record) => Log(17, Address(target), record);
		public void InitializeColliders(byte[] target, uint table, int count) => Log(18, Address(target), table, unchecked((uint)count));
		public void RegisterEntity(byte[] target) => Log(19, Address(target));
		public void StorePosition(byte[] target) => Log(20, Address(target));
		public void DestroyBase(byte[] target) => Log(14, Address(target));
		public void Free(byte[] target) => Log(7, 0, Address(target));
	}

	[Fact]
	public void EomEtmMomokaNpcBodies_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060D8EC_bodies.json");
		Assert.Equal(38, vectors.Length);
		uint savedEom = PsoBB.Enemy.EomNpcBody.Model, savedEomTag = PsoBB.Enemy.EomNpcBody.TypeTag;
		uint savedEtm = PsoBB.Enemy.EtmNpcBody.Model, savedEtmTag = PsoBB.Enemy.EtmNpcBody.TypeTag;
		uint savedMomoka = PsoBB.Enemy.NpcMomoka.Loader;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] tags = vector.GetProperty("tags").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] before = vector.GetProperty("modelsBefore").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				PsoBB.Enemy.EomNpcBody.Model = before[0];
				PsoBB.Enemy.EtmNpcBody.Model = before[1];
				PsoBB.Enemy.NpcMomoka.Loader = before[2];
				PsoBB.Enemy.EomNpcBody.TypeTag = tags[0];
				PsoBB.Enemy.EtmNpcBody.TypeTag = tags[1];
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				var host = new LoggingArchiveNpcBodyHost(vector, address);
				var bodyHost = new LoggingBodyNpcHost(address, instance, new uint[5]);
				List<uint[]> modelCalls = [];
				var modelHost = new LoggingNpcBodyModelHost(0, modelCalls);
				uint flags = vector.TryGetProperty("flags", out JsonElement f) ? f.GetUInt32() : 0;
				uint parent = vector.TryGetProperty("parent", out JsonElement p) ? p.GetUInt32() : 0;
				uint spawn = vector.TryGetProperty("spawn", out JsonElement s) ? s.GetUInt32() : 0;
				uint? returned = null;
				switch (entry)
				{
					case 0x0060D8EC: PsoBB.Enemy.EomNpcBody.Construct(instance, parent, spawn, host); returned = address; break;
					case 0x0060D9EC: returned = PsoBB.Enemy.EomNpcBody.LoadModel(host); break;
					case 0x0060DA70: PsoBB.Enemy.EtmNpcBody.DeletingDestroy(instance, unchecked((int)flags), host); break;
					case 0x0060DA94: PsoBB.Enemy.EtmNpcBody.Destroy(instance, host); break;
					case 0x0060DAE4: PsoBB.Enemy.EtmNpcBody.UnloadModel(host); break;
					case 0x0060DBD0: PsoBB.Enemy.EtmNpcBody.Construct(instance, parent, spawn, host); returned = address; break;
					case 0x0060DCD0: returned = PsoBB.Enemy.EtmNpcBody.LoadModel(host); break;
					case 0x0060E094: PsoBB.Enemy.NpcMomoka.DeletingDestroy(instance, flags, bodyHost); break;
					case 0x0060E0B8: PsoBB.Enemy.NpcMomoka.Destroy(instance, bodyHost); break;
					case 0x0060E108: PsoBB.Enemy.NpcMomoka.ReleaseLoader(modelHost); break;
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				if (returned is uint result)
				{
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				}
				List<uint[]> calls = [.. host.Calls, .. bodyHost.Calls, .. modelCalls];
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("modelsAfter").EnumerateArray().Select(x => x.GetUInt32()),
					new[] { PsoBB.Enemy.EomNpcBody.Model, PsoBB.Enemy.EtmNpcBody.Model, PsoBB.Enemy.NpcMomoka.Loader });
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			(PsoBB.Enemy.EomNpcBody.Model, PsoBB.Enemy.EomNpcBody.TypeTag) = (savedEom, savedEomTag);
			(PsoBB.Enemy.EtmNpcBody.Model, PsoBB.Enemy.EtmNpcBody.TypeTag) = (savedEtm, savedEtmTag);
			PsoBB.Enemy.NpcMomoka.Loader = savedMomoka;
		}
	}

	private sealed class LoggingNpcBodyB22960Host(byte[] instance, uint address, uint[] settings, List<uint[]> calls, List<uint> lighting)
		: PsoBB.Enemy.INpcBodyB22960Host
	{
		private void Log(uint ident, uint ecx, uint edx, uint a1 = 0, uint a2 = 0, uint a3 = 0)
		{
			calls.Add([ident, ecx, edx, a1, a2, a3, 0, 0]);
			lighting.Add(PsoBB.Rendering.NinjaMaterialState.LightingModeFlags);
		}
		private uint This(byte[] o) { Assert.Same(instance, o); return address; }
		public void ConstructBase(byte[] o, uint argument) => Log(11, This(o), 0, argument);
		public void ApplySpawn(byte[] o, uint spawn) => Log(2, This(o), 0, spawn);
		public void UpdateLevel(byte[] o, int low, int high) => Log(12, This(o), 0, unchecked((uint)low), unchecked((uint)high));
		public uint GetLoaderModel(uint loader, int index) { Log(13, loader, 0, unchecked((uint)index)); return settings[1]; }
		public uint GetLoaderTextures(uint loader, int index) { Log(14, loader, 0, unchecked((uint)index)); return settings[2]; }
		public void SetMotion(byte[] o, uint table, uint value, int flag) => Log(15, This(o), 0, table, value, unchecked((uint)flag));
		public void ApplyBodyShape(byte[] o, uint record) => Log(16, This(o), 0, record);
		public void InitializeColliders(byte[] o, uint table, uint flag) => Log(17, This(o), 0, table, flag);
		public void RegisterFieldEntity(byte[] o) => Log(18, This(o), 0);
		public void UpdateBodyCenter(byte[] o) => Log(19, This(o), 0);
		public void DestroyBase(byte[] o) => Log(10, This(o), 0);
		public void Free(byte[] o) => Log(8, 0, 0, This(o));
		public uint CheckDraw(byte[] o, uint first, uint second) { Log(20, This(o), 0, first, second); return settings[0]; }
		public void BindTextures(uint textures) => Log(21, textures, 0);
		public void PushMatrix(uint source) => Log(22, source, 0);
		public void TranslateMatrix(uint matrix, byte[] o, int vectorOffset) => Log(23, matrix, unchecked(This(o) + (uint)vectorOffset));
		public void RotateMatrixY(uint matrix, uint angle) => Log(24, matrix, angle);
		public void DrawModel(byte[] o) => Log(25, This(o), 0);
		public void PopMatrix() => Log(26, 0, 0);
		public void PostDraw(byte[] o, uint first, uint second) => Log(27, This(o), 0, first, second);
	}

	[Fact]
	public void NpcBodyB22960_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0060D8EC_b22960.json");
		Assert.Equal(20, vectors.Length);
		uint savedLighting = PsoBB.Rendering.NinjaMaterialState.LightingModeFlags;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint loader = vector.GetProperty("loader").GetUInt32();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] loaderBytes = new byte[0x440];
				BinaryPrimitives.WriteUInt32LittleEndian(loaderBytes.AsSpan(PsoBB.Enemy.NpcBodyB22960.LoaderMotionOffset),
					vector.GetProperty("loaderMotionWord").GetUInt32());
				RegionMemory memory = new RegionMemory().Map(loader, loaderBytes)
					.Map(PsoBB.Enemy.NpcBodyB22960.LoaderGlobal, BitConverter.GetBytes(loader))
					.Map(PsoBB.Enemy.NpcBodyB22960.TypeWordGlobal, BitConverter.GetBytes(vector.GetProperty("typeWord").GetUInt32()));
				PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = vector.GetProperty("lighting").GetUInt32();
				List<uint[]> calls = [];
				List<uint> lighting = [];
				LoggingNpcBodyB22960Host host = new(instance, address, settings, calls, lighting);
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x0060DD54:
						PsoBB.Enemy.NpcBodyB22960.DeletingDestroy(instance, unchecked((int)stack[0]), host);
						break;
					case 0x0060DD78:
						PsoBB.Enemy.NpcBodyB22960.Destroy(instance, host);
						break;
					case 0x0060DDC8:
						PsoBB.Enemy.NpcBodyB22960.Draw(instance, host);
						break;
					case 0x0060DF14:
						PsoBB.Enemy.NpcBodyB22960.Construct(instance, stack[0], stack[1], memory, host);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("callLighting").EnumerateArray().Select(x => x.GetUInt32()), lighting);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("lightingAfter").GetUInt32(), PsoBB.Rendering.NinjaMaterialState.LightingModeFlags);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = savedLighting;
		}
	}

	private sealed class LoggingPopUpObjectHost(uint objectAddress, byte[] instance, uint[] settings, uint positionAddress, uint directionAddress, uint rotationAddress) : PsoBB.Game.IPopUpObjectHost
	{
		public List<uint[]> Calls { get; } = [];
		public byte[]? Position { get; private set; }
		public byte[]? Direction { get; private set; }
		public byte[]? Rotation { get; private set; }
		private uint Address(byte[] target) => ReferenceEquals(target, instance) ? objectAddress : throw new InvalidOperationException("Unknown object.");
		private void Log(uint ident, uint ecx, uint a0 = 0, uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0) => Calls.Add([ident, ecx, a0, a1, a2, a3, a4, 0]);
		public void ConstructBase(byte[] target, uint manager, uint argument) => Log(1, Address(target), manager, argument);
		public void DestroyBase(byte[] target) => Log(2, Address(target));
		public void Free(byte[] target) => Log(3, 0, Address(target));
		public uint Allocate(int size) { Log(4, 0, (uint)size); return settings[0]; }
		public byte[] Resolve(uint address) => address == objectAddress ? instance : throw new InvalidOperationException("Unknown allocation.");
		public void Translate(byte[] target, int offset) => Log(5, unchecked(Address(target) + (uint)offset));
		public void Scale(byte[] target, int offset) => Log(6, unchecked(Address(target) + (uint)offset));
		public void ComputePosition(byte[] target, byte[] position) { Position = position; Log(7, Address(target), positionAddress); }
		public uint SpawnEffect(byte[] position, int kind) { Assert.Same(Position, position); Log(8, 0, positionAddress, (uint)kind); return settings[1]; }
		public void AttachEffect(uint manager, byte[] target, int kind, byte[] direction, byte[] rotation)
		{
			Direction = direction;
			Rotation = rotation;
			Log(9, 0, manager, Address(target), (uint)kind, directionAddress, rotationAddress);
		}
	}

	[Fact]
	public void PopUpMapObjects_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00601E14_popup_family.json");
		Assert.Equal(122, vectors.Length);
		uint savedManager = PsoBB.Game.MapObjectGlobals.ObjectManager;
		int savedPass = PsoBB.Game.MapObjectGlobals.RenderPass;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint Optional(string name) => vector.TryGetProperty(name, out JsonElement found) ? found.GetUInt32() : 0;
				PsoBB.Game.MapObjectGlobals.ObjectManager = vector.GetProperty("manager").GetUInt32();
				PsoBB.Game.MapObjectGlobals.RenderPass = unchecked((int)vector.GetProperty("renderPass").GetUInt32());
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("recordAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("recordHex").GetString()!));
				LoggingPopUpObjectHost host = new(address, instance, settings, Optional("positionAddress"), Optional("directionAddress"), Optional("rotationAddress"));
				uint? returned = null;
				switch (entry)
				{
					case 0x00601E14: PsoBB.Game.ToggleScaleObject.Update(instance, memory, host); break;
					case 0x00602198: PsoBB.Game.PopUpObject.Update(instance, memory, host); break;
					case 0x00601F9C: returned = PsoBB.Game.ToggleScaleObject.Trigger(instance, host); break;
					case 0x006022AC: returned = PsoBB.Game.PopUpObject.Trigger(instance, host); break;
					case 0x00601FC4: PsoBB.Game.ToggleScaleObject.Render(instance, host); break;
					case 0x006022D4: PsoBB.Game.PopUpObject.Render(instance, host); break;
					case 0x00602080:
						PsoBB.Game.ToggleScaleObject.Construct(instance, stack[0], stack[1], host);
						returned = address;
						break;
					case 0x00602380:
						PsoBB.Game.PopUpObject.Construct(instance, stack[0], stack[1], host);
						returned = address;
						break;
					case 0x00601FEC: returned = PsoBB.Game.ToggleScaleObject.Create(stack[0], host); break;
					case 0x006022EC: returned = PsoBB.Game.PopUpObject.Create(stack[0], host); break;
					case 0x00602148: PsoBB.Game.PopUpObject.Destroy(instance, host); break;
					case 0x00602124: PsoBB.Game.PopUpObject.DeletingDestroy(instance, stack[0], host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				if (vector.TryGetProperty("directionHex", out JsonElement direction))
				{
					Assert.Equal(direction.GetString(), Convert.ToHexString(host.Direction!).ToLowerInvariant());
					Assert.Equal(vector.GetProperty("rotationHex").GetString(), Convert.ToHexString(host.Rotation!).ToLowerInvariant());
				}
				else
				{
					Assert.Null(host.Direction);
				}
				Assert.True(vector.GetProperty("globalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Game.MapObjectGlobals.ObjectManager = savedManager;
			PsoBB.Game.MapObjectGlobals.RenderPass = savedPass;
		}
	}

	[Fact]
	public void StandardNpcC01_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00601E14_npc_c01_family.json");
		Assert.Equal(20, vectors.Length);
		uint savedTextures = PsoBB.Enemy.NpcC01.Textures, savedData = PsoBB.Enemy.NpcC01.Data, savedName = PsoBB.Enemy.NpcC01.TypeName;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				JsonElement globals = vector.GetProperty("globals");
				PsoBB.Enemy.NpcC01.Textures = globals.GetProperty("00A8E32C").GetUInt32();
				PsoBB.Enemy.NpcC01.Data = globals.GetProperty("00A8E330").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("relAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("relHex").GetString()!));
				LoggingStandardNpcHost host = new(address, instance, settings);
				uint? returned = null;
				switch (entry)
				{
					case 0x00602580:
						PsoBB.Enemy.NpcC01.TypeName = vector.GetProperty("name").GetUInt32();
						PsoBB.Enemy.NpcC01.Construct(instance, stack[0], stack[1], memory, host);
						returned = address;
						break;
					case 0x00602424: PsoBB.Enemy.NpcC01.Destroy(instance, host); break;
					case 0x00602400: PsoBB.Enemy.NpcC01.DeletingDestroy(instance, stack[0], host); break;
					case 0x00602674: returned = PsoBB.Enemy.NpcC01.Load(host); break;
					case 0x00602474: PsoBB.Enemy.NpcC01.Release(host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				JsonElement after = vector.GetProperty("globalsAfter");
				Assert.Equal(after.GetProperty("00A8E32C").GetUInt32(), PsoBB.Enemy.NpcC01.Textures);
				Assert.Equal(after.GetProperty("00A8E330").GetUInt32(), PsoBB.Enemy.NpcC01.Data);
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcC01.Textures = savedTextures;
			PsoBB.Enemy.NpcC01.Data = savedData;
			PsoBB.Enemy.NpcC01.TypeName = savedName;
		}
	}

	private sealed class LoggingMapObjectHost(uint allocation, int activated, int placed) : IMapObjectHost
	{
		public List<uint[]> Calls { get; } = [];
		public uint Allocate(int size) { Calls.Add([1, (uint)size]); return allocation; }
		public void Free(uint instance) => Calls.Add([2, instance]);
		public void ConstructBase(uint instance, uint parent, uint argument) => Calls.Add([3, instance, parent, argument]);
		public void DestroyBase(uint instance) => Calls.Add([4, instance]);
		public int IsActivated(uint instance) { Calls.Add([5, instance]); return activated; }
		public void IdleStep(uint instance) => Calls.Add([6, instance]);
		public void RestartTimer(uint instance) => Calls.Add([7, instance]);
		public void ReadPosition(uint instance, int index, uint destination) => Calls.Add([8, instance, (uint)index, destination]);
		public void SpawnEffect(uint source, uint position, uint countAddress, uint argument) => Calls.Add([9, source, position, countAddress, argument]);
		public void MoveToLinkedPoint(uint instance, float factor, uint vector, int flag) =>
			Calls.Add([10, instance, (uint)BitConverter.SingleToInt32Bits(factor), vector, (uint)flag]);
		public int PlaceAtLinkedPoint(uint instance, uint vector, int first, int second, int third)
		{
			Calls.Add([11, instance, vector, (uint)first, (uint)second, (uint)third]);
			return placed;
		}
		public void RotateX(int angle) => Calls.Add([12, 0, (uint)angle]);
		public void Scale(uint vector) => Calls.Add([13, vector]);
	}

	private delegate uint? MapObjectDispatch(int entry, uint instance, JsonElement vector, RegionMemory memory, LoggingMapObjectHost host);

	private static void RunMapObjectFixture(string name, int count, MapObjectDispatch dispatch)
	{
		JsonElement[] vectors = GoldenVectors.Load(name);
		Assert.Equal(count, vectors.Length);
		static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
		static uint Get(JsonElement vector, string property, uint fallback) =>
			vector.TryGetProperty(property, out JsonElement value) ? value.GetUInt32() : fallback;
		(uint taskList, int renderPass) = (MapObject.TaskList, MapObject.RenderPass);
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint instance = vector.GetProperty("objectAddress").GetUInt32();
				byte[] image = Convert.FromHexString(vector.GetProperty("instanceHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(instance, image);
				byte[]? source = null;
				if (vector.TryGetProperty("sourceHex", out JsonElement sourceHex))
				{
					source = Convert.FromHexString(sourceHex.GetString()!);
					memory.Map(vector.GetProperty("sourceBase").GetUInt32(), source);
				}
				if (vector.TryGetProperty("pageZeroHex", out JsonElement pageZero))
					memory.Map(0, Convert.FromHexString(pageZero.GetString()!));
				MapObject.TaskList = Get(vector, "taskList", 0x00ABC384);
				MapObject.RenderPass = vector.TryGetProperty("renderPass", out JsonElement pass) ? pass.GetInt32() : 0;
				var host = new LoggingMapObjectHost(Get(vector, "allocation", 0), unchecked((int)Get(vector, "activated", 0)),
					unchecked((int)Get(vector, "placed", 0)));
				uint? returned = dispatch(entry, instance, vector, memory, host);
				if (returned is uint value)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), value);
				Assert.Equal(vector.GetProperty("instanceAfterHex").GetString(), Hex(image));
				if (source is not null)
				{
					string expectedSource = vector.TryGetProperty("sourceAfterHex", out JsonElement after) ? after.GetString()! : sourceHex.GetString()!;
					Assert.Equal(expectedSource, Hex(source));
				}
				string expected = string.Join(";", vector.GetProperty("calls").EnumerateArray()
					.Select(call => string.Join(",", call.EnumerateArray().Select(item => item.GetUInt32()))));
				string actual = string.Join(";", host.Calls.Select(call => string.Join(",", call)));
				Assert.Equal(expected, actual);
			}
		}
		finally
		{
			(MapObject.TaskList, MapObject.RenderPass) = (taskList, renderPass);
		}
	}

	[Fact]
	public void TiltScaleSwitchObjectRenderFactoryConstructor_MatchUnicornGolden()
	{
		RunMapObjectFixture("00600080_tilt_scale.json", 26, (entry, instance, vector, memory, host) =>
		{
			switch (entry)
			{
				case 0x00600080:
					TiltScaleSwitchObject.Render(instance, memory, host);
					return null;
				case 0x006000C4:
					return TiltScaleSwitchObject.Create(vector.GetProperty("argument").GetUInt32(), memory, host);
				case 0x00600158:
					return TiltScaleSwitchObject.Construct(instance, vector.GetProperty("parent").GetUInt32(), vector.GetProperty("argument").GetUInt32(), memory, host);
				default:
					throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
			}
		});
	}

	[Fact]
	public void LinkedEffectObject_MatchesUnicornGolden()
	{
		RunMapObjectFixture("00600080_linked_effect.json", 31, (entry, instance, vector, memory, host) =>
		{
			switch (entry)
			{
				case 0x006001D0:
					LinkedEffectObject.DeletingDestroy(instance, vector.GetProperty("flags").GetUInt32(), memory, host);
					return null;
				case 0x006001F4:
					LinkedEffectObject.Destroy(instance, memory, host);
					return null;
				case 0x00600244:
					LinkedEffectObject.RestartTimerTwice(instance, host);
					return null;
				case 0x00600258:
					LinkedEffectObject.Update(instance, memory, host);
					return null;
				case 0x0060043C:
					return LinkedEffectObject.Create(vector.GetProperty("argument").GetUInt32(), memory, host);
				case 0x006004D0:
					return LinkedEffectObject.Construct(instance, vector.GetProperty("parent").GetUInt32(), vector.GetProperty("argument").GetUInt32(), memory, host);
				default:
					throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
			}
		});
	}

	[Fact]
	public void FoldingHingeObject_MatchesUnicornGolden()
	{
		RunMapObjectFixture("00600080_folding_hinge.json", 65, (entry, instance, vector, memory, host) =>
		{
			switch (entry)
			{
				case 0x0060056C:
					FoldingHingeObject.DeletingDestroy(instance, vector.GetProperty("flags").GetUInt32(), memory, host);
					return null;
				case 0x00600590:
					FoldingHingeObject.Destroy(instance, memory, host);
					return null;
				case 0x006005E0:
					FoldingHingeObject.StepClose(instance, memory);
					return null;
				case 0x0060061C:
					FoldingHingeObject.StepOpen(instance, memory);
					return null;
				case 0x00600664:
					FoldingHingeObject.Render(instance, memory, host);
					return null;
				case 0x00600694:
					return FoldingHingeObject.Create(vector.GetProperty("argument").GetUInt32(), memory, host);
				case 0x00600728:
					return FoldingHingeObject.Construct(instance, vector.GetProperty("parent").GetUInt32(), vector.GetProperty("argument").GetUInt32(), memory, host);
				default:
					throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
			}
		});
	}

	[Fact]
	public void PointPairObject_MatchesUnicornGolden()
	{
		RunMapObjectFixture("00600080_point_pair.json", 24, (entry, instance, vector, memory, host) =>
		{
			switch (entry)
			{
				case 0x00600768:
					PointPairObject.DeletingDestroy(instance, vector.GetProperty("flags").GetUInt32(), memory, host);
					return null;
				case 0x0060078C:
					PointPairObject.Destroy(instance, memory, host);
					return null;
				case 0x006007DC:
					PointPairObject.Update(instance, memory, host);
					return null;
				case 0x0060089C:
					return PointPairObject.Create(vector.GetProperty("argument").GetUInt32(), memory, host);
				case 0x00600930:
					return PointPairObject.Construct(instance, vector.GetProperty("parent").GetUInt32(), vector.GetProperty("argument").GetUInt32(), memory, host);
				default:
					throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
			}
		});
	}

	private sealed class LoggingScaleObjectHost : IScaleObjectHost
	{
		private readonly Dictionary<uint, byte[]> _objects = [];
		private readonly uint _allocation;
		private readonly int _interactionState;

		public LoggingScaleObjectHost(uint allocation, int interactionState)
		{
			_allocation = allocation;
			_interactionState = interactionState;
		}

		public List<uint[]> Calls { get; } = [];

		public void Map(uint address, byte[] bytes) => _objects[address] = bytes;

		private void Log(uint ident, uint ecx, params uint[] args)
		{
			uint[] entry = new uint[8];
			entry[0] = ident;
			entry[1] = ecx;
			args.CopyTo(entry, 2);
			Calls.Add(entry);
		}

		private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

		public uint Allocate(int size) { Log(3, 0, (uint)size); return _allocation; }
		public void Free(uint instance) => Log(2, 0, instance);
		public byte[] Resolve(uint address) => _objects[address];
		public void ConstructBase(uint instance, uint parent, uint argument) => Log(4, instance, parent, argument);
		public void DestroyBase(uint instance) => Log(1, instance);
		public void StepClamped(uint target, float step, float limit) => Log(5, 0, target, Bits(step), Bits(limit));
		public void PlaySound(int soundId, uint position, int offset, int flags) => Log(6, 0, (uint)soundId, position, (uint)offset, (uint)flags);
		public void ScaleCurrentMatrix(uint scale) => Log(7, scale);
		public void ScaleMatrixRows(uint matrix, float x, float y, float z) => Log(8, matrix, Bits(x), Bits(y), Bits(z));
		public void RotateMatrixX(uint matrix, int angle) => Log(9, matrix, unchecked((uint)angle));
		public int ReadInteractionState(uint instance) { Log(10, instance); return _interactionState; }
		public void SpawnLinkedTask(uint parent, uint instance, int kind, int value) => Log(11, 0, parent, instance, (uint)kind, (uint)value);
		public void ConstructAttachedTask(uint instance, uint model, ushort word, int value) => Log(12, instance, model, word, (uint)value);
		public void DestroyPartBase(uint instance) => Log(13, instance);
	}

	private static void CheckScaleObjectVectors(string name, int count)
	{
		JsonElement[] vectors = GoldenVectors.Load(name);
		Assert.Equal(count, vectors.Length);
		int savedPass = MapObjectContext.RenderPass;
		uint savedRoot = MapObjectContext.TaskRoot;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				LoggingScaleObjectHost host = new(vector.GetProperty("allocation").GetUInt32(), vector.GetProperty("check").GetInt32());
				host.Map(address, instance);
				byte[]? allocated = null, child = null;
				if (vector.TryGetProperty("allocHex", out JsonElement allocHex))
				{
					allocated = Convert.FromHexString(allocHex.GetString()!);
					host.Map(vector.GetProperty("allocationAddress").GetUInt32(), allocated);
				}
				if (vector.TryGetProperty("childHex", out JsonElement childHex))
				{
					child = Convert.FromHexString(childHex.GetString()!);
					host.Map(vector.GetProperty("childAddress").GetUInt32(), child);
				}
				MapObjectContext.RenderPass = vector.GetProperty("pass").GetInt32();
				MapObjectContext.TaskRoot = vector.GetProperty("root").GetUInt32();
				uint? returned = null;
				switch (entry)
				{
					case 0x00600988: SquashScaleObject.DeletingDestroy(instance, address, stack[0], host); break;
					case 0x006009EC: SquashScaleObject.Restore(instance, address, host); break;
					case 0x00600A8C: SquashScaleObject.Render(address, host); break;
					case 0x00600AC4: returned = SquashScaleObject.Create(stack[0], host); break;
					case 0x00600B58: returned = SquashScaleObject.Construct(instance, address, stack[0], stack[1], host); break;
					case 0x00600C2C: SquashScaleObject.Squash(address, host); break;
					case 0x00600BB8: SquashScaleEmitterObject.DeletingDestroy(instance, address, stack[0], host); break;
					case 0x00600BDC: SquashScaleEmitterObject.Destroy(instance, address, host); break;
					case 0x00600C78: SquashScaleEmitterObject.Restore(instance, address, host); break;
					case 0x00600D18: SquashScaleEmitterObject.AttachTask(instance, host); break;
					case 0x00600DB0: returned = SquashScaleEmitterObject.Create(stack[0], host); break;
					case 0x00600E44: returned = SquashScaleEmitterObject.Construct(instance, address, stack[0], stack[1], host); break;
					case 0x00600EC4: UniformScaleObject.DeletingDestroy(instance, address, stack[0], host); break;
					case 0x00600EE8: UniformScaleObject.Destroy(instance, address, host); break;
					case 0x00600F38: UniformScaleObject.Render(instance, host); break;
					case 0x00600F6C: UniformScaleObject.Activate(instance, address, host); break;
					case 0x0060103C: UniformScaleObject.Deactivate(instance, address, host); break;
					case 0x00601084: returned = UniformScaleObject.Create(stack[0], host); break;
					case 0x00601118: returned = UniformScaleObject.Construct(instance, address, stack[0], stack[1], host); break;
					case 0x0060116C: SpinnerObject.DeletingDestroy(instance, address, stack[0], host); break;
					case 0x00601190: SpinnerObject.Destroy(instance, address, host); break;
					case 0x0060125C: SpinnerObject.Render(instance, host); break;
					case 0x006011E0: SpinnerPart.DeletingDestroy(instance, address, stack[0], host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				string label = $"entry 0x{entry:X8}";
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean(), label);
				if (returned is uint value)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), value);
				uint[][] expectedCalls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();
				Assert.Equal(expectedCalls.Length, host.Calls.Count);
				for (int index = 0; index < expectedCalls.Length; index++)
					Assert.Equal(expectedCalls[index], host.Calls[index]);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				if (allocated is not null)
					Assert.Equal(vector.GetProperty("allocAfterHex").GetString(), Convert.ToHexString(allocated).ToLowerInvariant());
				if (child is not null)
					Assert.Equal(vector.GetProperty("childAfterHex").GetString(), Convert.ToHexString(child).ToLowerInvariant());
			}
		}
		finally
		{
			MapObjectContext.RenderPass = savedPass;
			MapObjectContext.TaskRoot = savedRoot;
		}
	}

	[Fact]
	public void SquashScaleObjects_MatchUnicornGolden() => CheckScaleObjectVectors("00600988_squash.json", 61);

	[Fact]
	public void UniformScaleObject_MatchesUnicornGolden() => CheckScaleObjectVectors("00600988_uniform.json", 118);

	[Fact]
	public void SpinnerTeardownAndRender_MatchUnicornGolden() => CheckScaleObjectVectors("00600988_spinner.json", 17);

	private sealed class LoggingCharacterModelHost : PsoBB.Game.ICharacterModelHost
	{
		private readonly INativeMemory _memory;
		public LoggingCharacterModelHost(INativeMemory memory) => _memory = memory;
		public List<uint[]> Calls { get; } = [];
		public int[] Indices { get; set; } = new int[3];
		public uint WordSeen { get; private set; }
		public uint SeenBurst { get; private set; }
		public uint SeenDefault { get; private set; }
		private void Log(params uint[] values)
		{
			uint[] call = new uint[8];
			values.CopyTo(call, 0);
			Calls.Add(call);
		}
		public void ConstructBase(uint self, uint argument) => Log(8, self, argument);
		public void ApplySpawnRecord(uint self, uint record)
		{
			Log(9, self, record);
			WordSeen = _memory.ReadUInt16(record + 0x3C);
		}
		public void FinishSetup(uint self) => Log(10, self);
		public void DestroyBase(uint self) => Log(11, self);
		public void FreeObject(uint self) => Log(12, 0, self);
		public void ReleaseSlot(uint slot) => Log(13, 0, slot);
		public void ReleaseMotion(uint motion) => Log(1, 0, motion);
		public void Free(uint block) => Log(2, 0, block);
		public void DestroyObject(uint instance, int flags) => Log(4, instance, unchecked((uint)flags));
		public void RefreshScene() => Log(7);
		public void RebuildLists()
		{
			Log(6);
			SeenBurst = _memory.ReadUInt32(EffectSpawn.BurstListOwner + 0x18);
			SeenDefault = _memory.ReadUInt32(EffectSpawn.DefaultListOwner + 0x18);
		}
		public int PlaySound(int soundId, uint position, int offset, int flags)
		{
			Log(3, 0, unchecked((uint)soundId), position, unchecked((uint)offset), unchecked((uint)flags));
			return 0x1234ABCD;
		}
		public void ApplyMotion(uint table, int length, int position, int mode) =>
			Log(5, 0, table, unchecked((uint)length), unchecked((uint)position), unchecked((uint)mode));
		public void ReleaseTextureSet(uint set) => Log(14, set);
		public void FlushCache() => Log(18);
		public void PrepareParts(uint first, uint second, uint third, Span<byte> record) => Log(15, 0, first, second, third, 0);
		public uint LoadParts(Span<byte> record)
		{
			Log(16, 0, 0);
			return 0x00C0FFEE;
		}
		public uint CreateTexture(uint self, uint set, uint source, uint handle)
		{
			Log(17, 0, self, set, source, handle);
			return (uint)Calls.Count + 0x1000;
		}
		public void BeginBlend(uint argument) => Log(19, 0, argument);
		public void UpdateBlend(uint self, uint argument) => Log(20, self, argument);
		public void ReadBlendIndices(uint source, Span<int> indices)
		{
			Log(21, 0, source, 0);
			Indices.CopyTo(indices);
		}
		public void ApplyNode(uint self) => Log(22, self);
	}

	private static void AssertCharacterModelCalls(JsonElement expected, List<uint[]> calls)
	{
		Assert.Equal(expected.GetArrayLength(), calls.Count);
		int index = 0;
		foreach (JsonElement call in expected.EnumerateArray())
			Assert.Equal(call.EnumerateArray().Select(value => value.GetUInt32()).ToArray(), calls[index++]);
	}

	private static byte[] CharacterModelFromSparse(int length, string sparse)
	{
		byte[] buffer = new byte[length];
		foreach (string pair in sparse.Split(' ', StringSplitOptions.RemoveEmptyEntries))
		{
			string[] parts = pair.Split(':');
			BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(Convert.ToInt32(parts[0], 16)), Convert.ToUInt32(parts[1], 16));
		}
		return buffer;
	}

	private static string CharacterModelToSparse(byte[] buffer) =>
		string.Join(' ', Enumerable.Range(0, buffer.Length / 4)
			.Select(index => (Offset: index * 4, Value: BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(index * 4))))
			.Where(pair => pair.Value != 0)
			.Select(pair => $"{pair.Offset:x}:{pair.Value:x}"));

	[Fact]
	public void CharacterModelSmallSteps_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00602698_small.json");
		Assert.Equal(22, vectors.Length);
		uint savedBuffer = CharacterModelObject.SharedBuffer;
		uint savedObject = CharacterModelObject.SharedObject;
		uint savedBurst = EffectSpawn.BurstListOwner;
		uint savedDefault = EffectSpawn.DefaultListOwner;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint self = vector.GetProperty("self").GetUInt32();
				byte[] image = Convert.FromHexString(vector.GetProperty("selfHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(self, image);
				LoggingCharacterModelHost host = new(memory);
				switch (entry)
				{
					case 0x00602950:
						CharacterModelObject.ReleaseMotion(memory, self, host);
						break;
					case 0x00602970:
						CharacterModelObject.ReleaseBuffers(memory, self, host);
						break;
					case 0x006029C8:
						Assert.Equal(vector.GetProperty("returned").GetUInt32(), unchecked((uint)CharacterModelObject.PlayCue(self, host)));
						break;
					case 0x006029DC:
						CharacterModelObject.SharedBuffer = vector.GetProperty("buffer").GetUInt32();
						CharacterModelObject.SharedObject = vector.GetProperty("object").GetUInt32();
						CharacterModelObject.ReleaseSharedResources(host);
						Assert.Equal(vector.GetProperty("bufferAfter").GetUInt32(), CharacterModelObject.SharedBuffer);
						Assert.Equal(vector.GetProperty("objectAfter").GetUInt32(), CharacterModelObject.SharedObject);
						break;
					case 0x00603BE8:
						CharacterModelObject.ApplyMotion(memory, self, host);
						break;
					default:
					{
						Assert.Equal(0x00603CA4u, entry);
						uint burst = vector.GetProperty("burst").GetUInt32();
						uint list = vector.GetProperty("default").GetUInt32();
						byte[] burstImage = Convert.FromHexString(vector.GetProperty("burstHex").GetString()!);
						byte[] listImage = Convert.FromHexString(vector.GetProperty("defaultHex").GetString()!);
						memory.Map(burst, burstImage);
						if (list != burst)
							memory.Map(list, listImage);
						EffectSpawn.BurstListOwner = burst;
						EffectSpawn.DefaultListOwner = list;
						CharacterModelObject.RefreshWithListsCleared(memory, host);
						Assert.Equal(vector.GetProperty("burstAfterHex").GetString(), Convert.ToHexString(burstImage).ToLowerInvariant());
						if (list != burst)
							Assert.Equal(vector.GetProperty("defaultAfterHex").GetString(), Convert.ToHexString(listImage).ToLowerInvariant());
						Assert.Equal(vector.GetProperty("seenBurst").GetUInt32(), host.SeenBurst);
						Assert.Equal(vector.GetProperty("seenDefault").GetUInt32(), host.SeenDefault);
						break;
					}
				}

				Assert.Equal(vector.GetProperty("selfAfterHex").GetString(), Convert.ToHexString(image).ToLowerInvariant());
				AssertCharacterModelCalls(vector.GetProperty("calls"), host.Calls);
			}
		}
		finally
		{
			CharacterModelObject.SharedBuffer = savedBuffer;
			CharacterModelObject.SharedObject = savedObject;
			EffectSpawn.BurstListOwner = savedBurst;
			EffectSpawn.DefaultListOwner = savedDefault;
		}
	}

	[Fact]
	public void CharacterModelConstruct_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00602698_construct.json");
		Assert.Equal(15, vectors.Length);
		int savedLoad = PsoBB.Save.SystemSave.LoadActive;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint self = vector.GetProperty("self").GetUInt32();
				uint record = vector.GetProperty("record").GetUInt32();
				byte[] image = Convert.FromHexString(vector.GetProperty("selfHex").GetString()!);
				byte[] recordImage = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(self, image).Map(record, recordImage);
				LoggingCharacterModelHost host = new(memory);
				PsoBB.Save.SystemSave.LoadActive = 0x5A5A5A5A;
				uint returned = CharacterModelObject.Construct(memory, self, vector.GetProperty("argument").GetUInt32(), record, host);
				Assert.Equal(vector.GetProperty("returned").GetUInt32(), returned);
				Assert.Equal(vector.GetProperty("selfAfterHex").GetString(), Convert.ToHexString(image).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Convert.ToHexString(recordImage).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("wordSeen").GetUInt32(), host.WordSeen);
				Assert.Equal(vector.GetProperty("loadActive").GetInt32(), PsoBB.Save.SystemSave.LoadActive);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
				AssertCharacterModelCalls(vector.GetProperty("calls"), host.Calls);
			}
		}
		finally
		{
			PsoBB.Save.SystemSave.LoadActive = savedLoad;
		}
	}

	[Fact]
	public void CharacterModelDestroy_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00602698_destroy.json");
		Assert.Equal(9, vectors.Length);
		int savedLoad = PsoBB.Save.SystemSave.LoadActive;
		uint[] savedTable = CharacterModelObject.OwnerTable.ToArray();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint self = vector.GetProperty("self").GetUInt32();
				uint cache = vector.GetProperty("cache").GetUInt32();
				byte[] image = Convert.FromHexString(vector.GetProperty("selfHex").GetString()!);
				byte[] cacheImage = CharacterModelFromSparse((int)CharacterModelObject.CacheSize, vector.GetProperty("cacheSparse").GetString()!);
				RegionMemory memory = new RegionMemory().Map(self, image).Map(cache, cacheImage);
				LoggingCharacterModelHost host = new(memory);
				uint[] table = vector.GetProperty("table").EnumerateArray().Select(value => value.GetUInt32()).ToArray();
				table.CopyTo(CharacterModelObject.OwnerTable, 0);
				PsoBB.Save.SystemSave.LoadActive = 0x5A5A5A5A;
				CharacterModelObject.Destroy(memory, self, vector.GetProperty("flags").GetUInt32(), host);
				Assert.Equal(vector.GetProperty("selfAfterHex").GetString(), Convert.ToHexString(image).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("cacheAfterSparse").GetString(), CharacterModelToSparse(cacheImage));
				Assert.Equal(vector.GetProperty("tableAfter").EnumerateArray().Select(value => value.GetUInt32()).ToArray(), CharacterModelObject.OwnerTable);
				Assert.Equal(vector.GetProperty("loadActive").GetInt32(), PsoBB.Save.SystemSave.LoadActive);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
				AssertCharacterModelCalls(vector.GetProperty("calls"), host.Calls);
			}
		}
		finally
		{
			PsoBB.Save.SystemSave.LoadActive = savedLoad;
			savedTable.CopyTo(CharacterModelObject.OwnerTable, 0);
		}
	}

	[Fact]
	public void CharacterModelAppearanceCache_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00602698_cache.json");
		Assert.Equal(13, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint self = vector.GetProperty("self").GetUInt32();
			uint cache = vector.GetProperty("cache").GetUInt32();
			uint record = vector.GetProperty("record").GetUInt32();
			byte[] image = Convert.FromHexString(vector.GetProperty("selfHex").GetString()!);
			byte[] recordImage = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
			byte[] cacheImage = CharacterModelFromSparse((int)CharacterModelObject.CacheSize, vector.GetProperty("cacheSparse").GetString()!);
			RegionMemory memory = new RegionMemory().Map(self, image).Map(cache, cacheImage).Map(record, recordImage);
			LoggingCharacterModelHost host = new(memory);
			CharacterModelObject.LoadAppearance(memory, self, host);
			Assert.Equal(vector.GetProperty("selfAfterHex").GetString(), Convert.ToHexString(image).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("cacheAfterSparse").GetString(), CharacterModelToSparse(cacheImage));
			AssertCharacterModelCalls(vector.GetProperty("calls"), host.Calls);
		}
	}

	[Fact]
	public void CharacterModelBlendParts_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00602698_blend.json");
		Assert.Equal(8, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint self = vector.GetProperty("self").GetUInt32();
			uint arena = vector.GetProperty("arena").GetUInt32();
			byte[] image = Convert.FromHexString(vector.GetProperty("selfHex").GetString()!);
			byte[] arenaImage = CharacterModelFromSparse(0x4000, vector.GetProperty("arenaSparse").GetString()!);
			RegionMemory memory = new RegionMemory().Map(self, image).Map(arena, arenaImage);
			LoggingCharacterModelHost host = new(memory)
			{
				Indices = vector.GetProperty("indices").EnumerateArray().Select(value => value.GetInt32()).ToArray(),
			};
			CharacterModelObject.BlendParts(memory, self, vector.GetProperty("argument").GetUInt32(), host);
			Assert.Equal(vector.GetProperty("selfAfterHex").GetString(), Convert.ToHexString(image).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("arenaAfterSparse").GetString(), CharacterModelToSparse(arenaImage));
			AssertCharacterModelCalls(vector.GetProperty("calls"), host.Calls);
		}
	}

	private sealed class UTriggeredMapObjectHost : PsoBB.Game.ITriggeredMapObjectHost
	{
		public required byte[] Instance { get; init; }
		public required uint InstanceAddress { get; init; }
		public required byte[] Allocation { get; init; }
		public required uint AllocationAddress { get; init; }
		public uint AllocateResult { get; init; }
		public bool Triggered { get; init; }
		public bool Visible { get; init; }
		public int ActionResult { get; init; }
		public List<string> Calls { get; } = [];
		public List<string> Copied { get; } = [];

		private uint Of(byte[] instance) =>
			ReferenceEquals(instance, Instance) ? InstanceAddress : ReferenceEquals(instance, Allocation) ? AllocationAddress : throw new InvalidOperationException("Unknown object.");

		private uint Where(ReadOnlySpan<byte> span)
		{
			if (((ReadOnlySpan<byte>)Instance).Overlaps(span, out int offset))
				return InstanceAddress + (uint)offset;
			if (((ReadOnlySpan<byte>)Allocation).Overlaps(span, out offset))
				return AllocationAddress + (uint)offset;
			return 0xEEEE0000;
		}

		private void Log(uint ident, uint ecx, params uint[] args)
		{
			uint[] entry = new uint[8];
			entry[0] = ident;
			entry[1] = ecx;
			args.CopyTo(entry, 2);
			Calls.Add(string.Join(",", entry));
		}

		private void Copy(ReadOnlySpan<float> offset, ReadOnlySpan<int> rotation) =>
			Copied.Add(Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes(offset)).ToLowerInvariant()
				+ Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes(rotation)).ToLowerInvariant());

		public void ConstructBase(byte[] instance, uint parent, uint spawnRecord) => Log(1, Of(instance), parent, spawnRecord);
		public void DestroyBase(byte[] instance) => Log(2, Of(instance));
		public void Free(byte[] instance) => Log(3, 0, Of(instance));
		public uint Allocate(int size) { Log(4, 0, (uint)size); return AllocateResult; }
		public byte[] Resolve(uint address) => address == AllocationAddress ? Allocation : throw new InvalidOperationException("Unknown address.");
		public void ConstructPartBase(byte[] part, uint first, uint second, uint third, uint fourth) => Log(5, Of(part), first, second, third, fourth);
		public bool IsTriggered(byte[] instance) { Log(6, Of(instance)); return Triggered; }
		public void UpdateUntriggered(byte[] instance) => Log(7, Of(instance));
		public void UpdateCollision(byte[] instance, Span<byte> area) => Log(8, Of(instance), Where(area));
		public void SendStateEvent(byte[] instance, int value) => Log(9, Of(instance), (uint)value);
		public void ConstructDelayedCall(uint timer, uint owner, uint callback, int frames) => Log(10, timer, owner, callback, (uint)frames);
		public void CheckProximity(byte[] instance, float range) => Log(11, Of(instance), BitConverter.SingleToUInt32Bits(range));
		public void UpdateModel(byte[] instance) => Log(12, Of(instance));
		public void RenderModel(byte[] instance, int mode) => Log(13, Of(instance), (uint)mode);
		public void GetPartPosition(byte[] instance, int part, Span<byte> destination) => Log(14, Of(instance), (uint)part, Where(destination));
		public void SetModelFlags(byte[] instance, int flags) => Log(15, Of(instance), (uint)flags);
		public int RunAction(byte[] instance, Span<byte> action, int second, int third, int fourth)
		{
			Log(16, Of(instance), Where(action), (uint)second, (uint)third, (uint)fourth);
			return ActionResult;
		}
		public void SpawnSprite(ReadOnlySpan<byte> position, int spriteId) => Log(17, 0, Where(position), (uint)spriteId);
		public void SpawnTimedEffect(uint root, byte[] owner, Span<byte> source, ReadOnlySpan<float> offset, ReadOnlySpan<int> rotation)
		{
			Log(18, 0, root, Of(owner), Where(source), 0xEEEE0000, 0xEEEE0000);
			Copy(offset, rotation);
		}
		public void SpawnTypedEffect(uint root, byte[] owner, int type, ReadOnlySpan<float> offset, ReadOnlySpan<int> rotation)
		{
			Log(19, 0, root, Of(owner), (uint)type, 0xEEEE0000, 0xEEEE0000);
			Copy(offset, rotation);
		}
		public uint PlaySound(int soundId, uint position, int offset, int flags) { Log(20, 0, (uint)soundId, position, (uint)offset, (uint)flags); return 0x5A5A0001; }
		public void SetSoundParameter(uint handle, int parameter, int value) => Log(21, 0, handle, (uint)parameter, (uint)value);
		public bool IsPartVisible(byte[] part) { Log(22, Of(part)); return Visible; }
		public void PushMatrix() => Log(23, 0);
		public void BindTextures(uint textures) => Log(24, 0, textures);
		public void Translate(ReadOnlySpan<byte> translation) => Log(25, Where(translation));
		public void RotateY(int angle) => Log(26, 0, (uint)angle);
		public void RotateX(int angle) => Log(27, 0, (uint)angle);
		public void DrawModel(uint model) => Log(28, model);
		public void PopMatrix() => Log(29, 0);
	}

	[Fact]
	public void TriggeredMapObjects0060127x_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00601278_family.json");
		Assert.Equal(137, vectors.Length);
		static long Opt(JsonElement vector, string name, long fallback) =>
			vector.TryGetProperty(name, out JsonElement value) ? value.GetInt64() : fallback;
		static uint Stack(JsonElement vector, int index) => (uint)vector.GetProperty("stack")[index].GetInt64();
		uint savedRoot = PsoBB.Game.TriggeredMapObjects.ObjectRoot;
		int savedPass = PsoBB.Game.TriggeredMapObjects.RenderPass;
		int savedMode = PsoBB.Audio.SoundSelection.OperationMode;
		int savedArea = PsoBB.Scene.MapEventStateRegistry.CurrentAreaId;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint ownerAddress = vector.GetProperty("ownerAddress").GetUInt32();
				uint modelAddress = vector.GetProperty("modelAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] allocation = new byte[0x300];
				for (int i = 0; i < allocation.Length; i++)
					allocation[i] = unchecked((byte)(i * 3 + 9));
				string allocationAfter = vector.GetProperty("allocationAfterHex").GetString()!;
				if (allocationAfter.Length == 0)
					allocationAfter = Convert.ToHexString(allocation).ToLowerInvariant();
				byte[] owner = new byte[0x400];
				for (int i = 0; i < owner.Length; i++)
					owner[i] = unchecked((byte)(i * 5 + 1));
				BinaryPrimitives.WriteInt32LittleEndian(owner.AsSpan(0x60), (int)Opt(vector, "ownerAngle", 0x1234));
				BinaryPrimitives.WriteInt32LittleEndian(owner.AsSpan(0x3F0), (int)Opt(vector, "ownerArea", 4));
				byte[] model = new byte[0x400];
				BinaryPrimitives.WriteUInt32LittleEndian(model.AsSpan(0x2C), modelAddress + 0x100);
				BinaryPrimitives.WriteUInt32LittleEndian(model.AsSpan(0x130), modelAddress + 0x200);
				BinaryPrimitives.WriteUInt32LittleEndian(model.AsSpan(0x230), modelAddress + 0x300);
				BinaryPrimitives.WriteUInt32LittleEndian(model.AsSpan(0x300), (uint)Opt(vector, "modelFlags", 0x12345678));
				RegionMemory memory = new RegionMemory().Map(ownerAddress, owner).Map(modelAddress, model);
				PsoBB.Game.TriggeredMapObjects.ObjectRoot = 0x00ABC123;
				PsoBB.Game.TriggeredMapObjects.RenderPass = (int)Opt(vector, "renderPass", 0);
				PsoBB.Audio.SoundSelection.OperationMode = (int)Opt(vector, "operationMode", 3);
				PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = (int)Opt(vector, "currentArea", 4);
				UTriggeredMapObjectHost host = new()
				{
					Instance = instance,
					InstanceAddress = vector.GetProperty("objectAddress").GetUInt32(),
					Allocation = allocation,
					AllocationAddress = vector.GetProperty("allocationAddress").GetUInt32(),
					AllocateResult = (uint)Opt(vector, "allocated", 0),
					Triggered = Opt(vector, "triggered", 0) != 0,
					Visible = Opt(vector, "visible", 1) != 0,
					ActionResult = (int)Opt(vector, "slotResult", 0),
				};
				uint? returned = null;
				switch (entry)
				{
					case 0x00601278: PsoBB.Game.SpinnerObject.AdvanceAngle(instance); break;
					case 0x006012D8: PsoBB.Game.SpinnerObject.Update(instance, host.InstanceAddress, host); break;
					case 0x006013B0: PsoBB.Game.SpinnerObject.Render(instance, memory, host); break;
					case 0x006013FC: PsoBB.Game.SpinnerObject.PlayTriggerSound(instance, memory, host); break;
					case 0x00601474: returned = PsoBB.Game.SpinnerObject.Create(Stack(vector, 0), host); break;
					case 0x00601508: PsoBB.Game.SpinnerObject.Construct(instance, Stack(vector, 0), Stack(vector, 1), host); break;
					case 0x00601570: returned = PsoBB.Game.SpinnerPart.Create(Stack(vector, 0), Stack(vector, 1), Stack(vector, 2), Stack(vector, 3), host); break;
					case 0x006015F8: PsoBB.Game.SpinnerPart.Construct(instance, Stack(vector, 0), Stack(vector, 1), Stack(vector, 2), Stack(vector, 3), host); break;
					case 0x00601628: PsoBB.Game.SpinnerPart.Render(instance, host); break;
					case 0x006016A0: PsoBB.Game.RiseAndFallObject.DeletingDestroy(instance, Stack(vector, 0), host); break;
					case 0x006016C4: PsoBB.Game.RiseAndFallObject.Destroy(instance, host); break;
					case 0x00601714: PsoBB.Game.RiseAndFallObject.Update(instance, memory, host); break;
					case 0x006018AC: PsoBB.Game.RiseAndFallObject.Activate(instance, host); break;
					case 0x0060191C: PsoBB.Game.RiseAndFallObject.UpdatePartPositions(instance, host); break;
					case 0x00601974: PsoBB.Game.RiseAndFallObject.ApplyTranslation(instance, host); break;
					case 0x0060198C: returned = PsoBB.Game.RiseAndFallObject.Create(Stack(vector, 0), host); break;
					case 0x00601A20: PsoBB.Game.RiseAndFallObject.Construct(instance, Stack(vector, 0), Stack(vector, 1), host); break;
					case 0x00601AB8: PsoBB.Game.EffectSwitchObject.DeletingDestroy(instance, Stack(vector, 0), host); break;
					case 0x00601ADC: PsoBB.Game.EffectSwitchObject.Destroy(instance, host); break;
					case 0x00601B2C: PsoBB.Game.EffectSwitchObject.Activate(instance, memory, host); break;
					case 0x00601C74: PsoBB.Game.EffectSwitchObject.ApplyTranslation(instance, host); break;
					case 0x00601C8C: returned = PsoBB.Game.EffectSwitchObject.Create(Stack(vector, 0), host); break;
					case 0x00601D20: PsoBB.Game.EffectSwitchObject.Construct(instance, Stack(vector, 0), Stack(vector, 1), host); break;
					case 0x00601DA0: PsoBB.Game.ToggleScaleObject.DeletingDestroy(instance, Stack(vector, 0), host); break;
					case 0x00601DC4: PsoBB.Game.ToggleScaleObject.Destroy(instance, host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				string label = $"0x{entry:X8}";
				List<string> expectedCalls = vector.GetProperty("calls").EnumerateArray()
					.Select(call => string.Join(",", call.EnumerateArray().Select(value => value.GetUInt32()))).ToList();
				Assert.True(expectedCalls.SequenceEqual(host.Calls), $"{label}: calls {string.Join(" | ", host.Calls)}");
				Assert.Equal(vector.GetProperty("copied").EnumerateArray().Select(value => value.GetString()!).ToList(), host.Copied);
				Assert.True(vector.GetProperty("objectAfterHex").GetString() == Convert.ToHexString(instance).ToLowerInvariant(), $"{label}: object");
				Assert.True(allocationAfter == Convert.ToHexString(allocation).ToLowerInvariant(), $"{label}: allocation");
				Assert.True(vector.GetProperty("modelFlagsAfter").GetUInt32() == BinaryPrimitives.ReadUInt32LittleEndian(model.AsSpan(0x300)), $"{label}: model flags");
				if (returned is uint value)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), value);
			}
		}
		finally
		{
			PsoBB.Game.TriggeredMapObjects.ObjectRoot = savedRoot;
			PsoBB.Game.TriggeredMapObjects.RenderPass = savedPass;
			PsoBB.Audio.SoundSelection.OperationMode = savedMode;
			PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = savedArea;
		}
	}

	private sealed class ZBodyModelHost(uint allocation, List<uint[]> calls) : PsoBB.Enemy.INpcBodyModelHost
	{
		public uint Allocate(int size) { calls.Add([18, 0, unchecked((uint)size), 0, 0, 0, 0, 0]); return allocation; }
		public void LoadModel(uint model, int mode, uint descriptor, int argument3, int argument4, int argument5) =>
			calls.Add([19, model, unchecked((uint)mode), descriptor, unchecked((uint)argument3), unchecked((uint)argument4), unchecked((uint)argument5), 0]);
		public void DestroyModel(uint model, int flags) => calls.Add([20, model, unchecked((uint)flags), 0, 0, 0, 0, 0]);
	}

	[Fact]
	public void ShopNpcBodies_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00607594_npc_bodies.json");
		Assert.Equal(56, vectors.Length);
		uint savedTrunk = PsoBB.Enemy.TrunkNpcBody.Model;
		uint savedKantei = PsoBB.Enemy.KanteiNpcBody.Model;
		uint savedVariant = PsoBB.Enemy.KanteiNpcBody.Variant;
		uint savedHakase = PsoBB.Enemy.HakaseNpcBody.Model;
		int savedMode = PsoBB.Audio.SoundSelection.OperationMode;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint U(string name) => vector.GetProperty(name).GetUInt32();
				byte[] Hex(string name) => Convert.FromHexString(vector.GetProperty(name).GetString()!);
				uint address = U("objectAddress");
				byte[] instance = Hex("objectHex");
				byte[] modelBytes = Hex("modelHex");
				byte[] motion = Hex("motionHex");
				RegionMemory memory = new RegionMemory().Map(U("model"), modelBytes)
					.Map(U("parts"), Hex("partsHex"))
					.Map(U("motion"), motion)
					.Map(U("cell"), BitConverter.GetBytes(U("cellValue")))
					.Map(PsoBB.Enemy.NpcBodyB1FC40.MotionArgumentHolderGlobal, BitConverter.GetBytes(U("cell")))
					.Map(PsoBB.Enemy.TrunkNpcBody.TypeWordGlobal, BitConverter.GetBytes(U("trunkTypeWord")))
					.Map(PsoBB.Enemy.KanteiNpcBody.TypeWordGlobal, BitConverter.GetBytes(U("kanteiTypeWord")))
					.Map(PsoBB.Enemy.HakaseNpcBody.TypeWordGlobal, BitConverter.GetBytes(U("hakaseTypeWord")))
					.Map(PsoBB.Enemy.KanteiNpcBody.DescriptorTable, Hex("descriptorTableHex"))
					.Map(PsoBB.Enemy.KanteiNpcBody.VariantSourceObject + PsoBB.Enemy.KanteiNpcBody.VariantSourceOffset, BitConverter.GetBytes(U("variantSource")));
				PsoBB.Enemy.TrunkNpcBody.Model = U("trunkModel");
				PsoBB.Enemy.KanteiNpcBody.Model = U("kanteiModel");
				PsoBB.Enemy.KanteiNpcBody.Variant = U("kanteiVariant");
				PsoBB.Enemy.HakaseNpcBody.Model = U("hakaseModel");
				PsoBB.Audio.SoundSelection.OperationMode = unchecked((int)U("soundMode"));
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				List<uint[]> calls = [];
				ZBodyModelHost host = new(U("allocation"), calls);
				Action<byte[], uint> Base(uint ident) => (o, arg) => { Assert.Same(instance, o); calls.Add([ident, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[]> Destroyer(uint ident) => o => { Assert.Same(instance, o); calls.Add([ident, address, 0, 0, 0, 0, 0, 0]); };
				Action<byte[], uint> setup = (o, arg) => { Assert.Same(instance, o); calls.Add([2, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[]> finish = Destroyer(17);
				Action<byte[]> free = o => { Assert.Same(instance, o); calls.Add([12, 0, address, 0, 0, 0, 0, 0]); };
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x006078B4:
						PsoBB.Enemy.TrunkNpcBody.Construct(instance, stack[0], stack[1], memory, Base(13), setup, finish);
						break;
					case 0x00607B98:
						PsoBB.Enemy.KanteiNpcBody.Construct(instance, stack[0], stack[1], memory, Base(14), setup, finish);
						break;
					case 0x00608E18:
						PsoBB.Enemy.HakaseNpcBody.Construct(instance, stack[0], stack[1], memory, Base(14), setup, finish);
						break;
					case 0x006079B4:
						Assert.Equal(U("returned"), PsoBB.Enemy.TrunkNpcBody.CreateModel(host));
						break;
					case 0x00607C98:
						Assert.Equal(U("returned"), PsoBB.Enemy.KanteiNpcBody.CreateModel(memory, host));
						break;
					case 0x00608F18:
						Assert.Equal(U("returned"), PsoBB.Enemy.HakaseNpcBody.CreateModel(host));
						break;
					case 0x006077C8:
						PsoBB.Enemy.TrunkNpcBody.ReleaseModel(host);
						break;
					case 0x00607AAC:
						PsoBB.Enemy.KanteiNpcBody.ReleaseModel(host);
						break;
					case 0x00608D2C:
						PsoBB.Enemy.HakaseNpcBody.ReleaseModel(host);
						break;
					case 0x00607738:
						PsoBB.Enemy.TrunkNpcBody.Destroy(instance, Destroyer(16));
						break;
					case 0x00607A5C:
						PsoBB.Enemy.KanteiNpcBody.Destroy(instance, Destroyer(15));
						break;
					case 0x00608CDC:
						PsoBB.Enemy.HakaseNpcBody.Destroy(instance, Destroyer(15));
						break;
					case 0x00608FC0:
						PsoBB.Enemy.NpcBodyB1EAA0.Destroy(instance, Destroyer(11));
						break;
					case 0x00607714:
						PsoBB.Enemy.TrunkNpcBody.DeletingDestroy(instance, unchecked((int)stack[0]), Destroyer(16), free);
						break;
					case 0x00607A38:
						PsoBB.Enemy.KanteiNpcBody.DeletingDestroy(instance, unchecked((int)stack[0]), Destroyer(15), free);
						break;
					case 0x00608CB8:
						PsoBB.Enemy.HakaseNpcBody.DeletingDestroy(instance, unchecked((int)stack[0]), Destroyer(15), free);
						break;
					case 0x00608F9C:
						PsoBB.Enemy.NpcBodyB1EAA0.DeletingDestroy(instance, unchecked((int)stack[0]), Destroyer(11), free);
						break;
					case 0x00609010:
						PsoBB.Enemy.NpcBodyB1EAA0.Construct(instance, stack[0], memory, Base(1),
							(o, table, value, flag) => { Assert.Same(instance, o); calls.Add([6, address, table, value, unchecked((uint)flag), 0, 0, 0]); });
						break;
					case 0x00607794:
						int played = PsoBB.Enemy.TrunkNpcBody.PlayVoice(address, (sound, position, offset, flags) =>
						{
							calls.Add([40, 0, unchecked((uint)sound), position, unchecked((uint)offset), unchecked((uint)flags), 0, 0]);
							return unchecked((int)U("soundResult"));
						});
						Assert.Equal(U("returned"), unchecked((uint)played));
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("motionAfterHex").GetString(), Convert.ToHexString(motion).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("modelHex").GetString(), Convert.ToHexString(modelBytes).ToLowerInvariant());
				Assert.True(vector.GetProperty("modelUnchanged").GetBoolean());
				Assert.Equal(U("trunkModelAfter"), PsoBB.Enemy.TrunkNpcBody.Model);
				Assert.Equal(U("kanteiModelAfter"), PsoBB.Enemy.KanteiNpcBody.Model);
				Assert.Equal(U("kanteiVariantAfter"), PsoBB.Enemy.KanteiNpcBody.Variant);
				Assert.Equal(U("hakaseModelAfter"), PsoBB.Enemy.HakaseNpcBody.Model);
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.TrunkNpcBody.Model = savedTrunk;
			PsoBB.Enemy.KanteiNpcBody.Model = savedKantei;
			PsoBB.Enemy.KanteiNpcBody.Variant = savedVariant;
			PsoBB.Enemy.HakaseNpcBody.Model = savedHakase;
			PsoBB.Audio.SoundSelection.OperationMode = savedMode;
		}
	}

	[Fact]
	public void MotionTestTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00607594_motion_table.json");
		Assert.Equal(120, vectors.Length);
		byte[] saved = PsoBB.Enemy.MotionTestEntries.Entries.ToArray();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				Convert.FromHexString(vector.GetProperty("tableHex").GetString()!).CopyTo(PsoBB.Enemy.MotionTestEntries.Entries, 0);
				uint[] s = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				byte[] record = Convert.FromHexString(vector.GetProperty("recordHex").GetString()!);
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x00608218:
						PsoBB.Enemy.MotionTestEntries.AddKind0Entry(unchecked((int)s[0]), s[1], s[2], s[3], s[4]);
						break;
					case 0x00608470:
						PsoBB.Enemy.MotionTestEntries.AddKind1Entry(unchecked((int)s[0]), s[1], s[2], s[3], s[4], record);
						break;
					case 0x006086E8:
						PsoBB.Enemy.MotionTestEntries.AddKind2Entry(unchecked((int)s[0]), s[1], s[2], s[3], s[4]);
						break;
					case 0x0060895C:
						PsoBB.Enemy.MotionTestEntries.AddKind3Entry(unchecked((int)s[0]), s[1], s[2], s[3], s[4], record);
						break;
					case 0x00608BD4:
						Assert.Equal(vector.GetProperty("returned").GetInt32(), PsoBB.Enemy.MotionTestEntries.ResetAllEntriesThunk());
						break;
					case 0x00608BDC:
						Assert.Equal(vector.GetProperty("returned").GetInt32(), PsoBB.Enemy.MotionTestEntries.ResetAllEntries());
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("tableAfterHex").GetString(), Convert.ToHexString(PsoBB.Enemy.MotionTestEntries.Entries).ToLowerInvariant());
				Assert.True(vector.GetProperty("surroundUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("recordUnchanged").GetBoolean());
			}
		}
		finally
		{
			saved.CopyTo(PsoBB.Enemy.MotionTestEntries.Entries, 0);
		}
	}

	private sealed class ZLoggingMotionTestHost(byte[] instance, uint address, uint check, uint loaderModel, uint loaderTextures, List<uint[]> calls)
		: PsoBB.Enemy.IMotionTestHost
	{
		private void Log(uint ident, uint ecx, uint a1 = 0, uint a2 = 0, uint a3 = 0) => calls.Add([ident, ecx, a1, a2, a3, 0, 0, 0]);
		private uint This(byte[] o) { Assert.Same(instance, o); return address; }
		public void ConstructBase(byte[] o, uint argument) => Log(1, This(o), argument);
		public void ApplySpawn(byte[] o, uint spawn) => Log(2, This(o), spawn);
		public void UpdateLevel(byte[] o, int low, int high) => Log(3, This(o), unchecked((uint)low), unchecked((uint)high));
		public uint GetLoaderModel(uint loader, int index) { Log(4, loader, unchecked((uint)index)); return loaderModel; }
		public uint GetLoaderTextures(uint loader, int index) { Log(5, loader, unchecked((uint)index)); return loaderTextures; }
		public void SetMotion(byte[] o, uint table, uint value, int flag) => Log(6, This(o), table, value, unchecked((uint)flag));
		public void ApplyBodyShape(byte[] o, uint record) => Log(7, This(o), record);
		public void InitializeColliders(byte[] o, uint table, uint flag) => Log(8, This(o), table, flag);
		public void RegisterFieldEntity(byte[] o) => Log(9, This(o));
		public void UpdateBodyCenter(byte[] o) => Log(10, This(o));
		public void DestroyBase(byte[] o) => Log(11, This(o));
		public void Free(byte[] o) => Log(12, 0, This(o));
		public uint CheckDraw(byte[] o, uint first, uint second) { Log(21, This(o), first, second); return check; }
		public void BeginDraw(byte[] o) => Log(22, 0, This(o));
		public void BindTextures(uint textures) => Log(23, textures);
		public void PushMatrix(uint source) => Log(24, source);
		public void TranslateMatrix(uint matrix, byte[] o, int vectorOffset) => Log(25, matrix, unchecked(This(o) + (uint)vectorOffset));
		public void TranslateMatrixComponents(uint matrix, uint x, uint y, uint z) => Log(26, matrix, x, y, z);
		public void RotateMatrixY(uint matrix, uint angle) => Log(27, matrix, angle);
		public void PopMatrix() => Log(28, 0);
		public void EndDraw() => Log(29, 0);
		public void PostDraw(byte[] o, uint first, uint second) => Log(30, This(o), first, second);
		public void SetModelDrawFlag() => Log(31, 0);
		public void DrawModelData(uint model) => Log(32, 0, model);
		public void ApplyModelRenderState() => Log(33, 0);
		public void ClearModelDrawFlag() => Log(34, 0);
		public void DrawChunkModel(uint model) => Log(35, model);
		public void DrawMotionModelVariant(byte[] o) => Log(36, This(o));
		public void DrawModel(byte[] o) => Log(37, This(o));
		public void UpdateBase(byte[] o) => Log(38, This(o));
		public void AdvanceMotion(byte[] o) => Log(39, This(o));
	}

	[Fact]
	public void MotionTestObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00607594_motion_object.json");
		Assert.Equal(54, vectors.Length);
		byte[] savedTable = PsoBB.Enemy.MotionTestEntries.Entries.ToArray();
		uint savedLighting = PsoBB.Rendering.NinjaMaterialState.LightingModeFlags;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint U(string name) => vector.GetProperty(name).GetUInt32();
				byte[] Hex(string name) => Convert.FromHexString(vector.GetProperty(name).GetString()!);
				uint address = U("objectAddress");
				byte[] instance = Hex("objectHex");
				byte[] record = Hex("recordHex");
				byte[] loader = Hex("loaderHex");
				RegionMemory memory = new RegionMemory().Map(U("record"), record)
					.Map(U("loader"), loader)
					.Map(PsoBB.Enemy.NpcBodyB1E000.LoaderGlobal, BitConverter.GetBytes(U("loader")))
					.Map(PsoBB.Enemy.NpcBodyB1E000.TypeWordGlobal, BitConverter.GetBytes(U("b1e000TypeWord")))
					.Map(PsoBB.Enemy.MotionTestObject.TypeWordGlobal, BitConverter.GetBytes(U("motionTestTypeWord")));
				byte[] table = Hex("tableHex");
				table.CopyTo(PsoBB.Enemy.MotionTestEntries.Entries, 0);
				PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = U("flags");
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				List<uint[]> calls = [];
				ZLoggingMotionTestHost host = new(instance, address, U("check"), U("loaderModel"), U("loaderTextures"), calls);
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x00607594:
						PsoBB.Enemy.NpcBodyB1E000.Construct(instance, stack[0], stack[1], memory, host);
						break;
					case 0x00607EA4:
						PsoBB.Enemy.MotionTestObject.Construct(instance, stack[0], stack[1], memory, host);
						break;
					case 0x00607D58:
						PsoBB.Enemy.MotionTestObject.Destroy(instance, host);
						break;
					case 0x00607D34:
						PsoBB.Enemy.MotionTestObject.DeletingDestroy(instance, unchecked((int)stack[0]), host);
						break;
					case 0x00608BFC:
						int index = stack[0] == 0 ? -1 : (int)((stack[0] - (uint)PsoBB.Enemy.MotionTestEntries.EntryTableAddress) / PsoBB.Enemy.MotionTestEntries.EntrySize);
						PsoBB.Enemy.MotionTestObject.SetCurrentEntry(instance, index, memory, host);
						break;
					case 0x006080E4:
						PsoBB.Enemy.MotionTestObject.DrawEntryModel(instance, host);
						break;
					case 0x00608024:
						PsoBB.Enemy.MotionTestObject.Draw(instance, host);
						break;
					case 0x00608164:
						PsoBB.Enemy.MotionTestObject.Update(instance, memory, host);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("recordAfterHex").GetString(), Convert.ToHexString(record).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("loaderHex").GetString(), Convert.ToHexString(loader).ToLowerInvariant());
				Assert.True(vector.GetProperty("loaderUnchanged").GetBoolean());
				Assert.Equal(table, PsoBB.Enemy.MotionTestEntries.Entries);
				Assert.True(vector.GetProperty("tableUnchanged").GetBoolean());
				Assert.Equal(U("flagsAfter"), PsoBB.Rendering.NinjaMaterialState.LightingModeFlags);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			savedTable.CopyTo(PsoBB.Enemy.MotionTestEntries.Entries, 0);
			PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = savedLighting;
		}
	}

	[Fact]
	public void NpcE00F00DataObjects_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00605DA8_family.json");
		Assert.Equal(33, vectors.Length);
		uint savedETextures = PsoBB.Enemy.NpcE00.Textures, savedEData = PsoBB.Enemy.NpcE00.Data, savedEName = PsoBB.Enemy.NpcE00.TypeName;
		uint savedFTextures = PsoBB.Enemy.NpcF00.Textures, savedFData = PsoBB.Enemy.NpcF00.Data, savedFName = PsoBB.Enemy.NpcF00.TypeName;
		uint savedMotion = PsoBB.Enemy.TalkNpcObject.TownMotion;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				Dictionary<string, uint> globals = vector.GetProperty("globals").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetUInt32());
				uint Global(string key) => globals.TryGetValue(key, out uint found) ? found : 0;
				PsoBB.Enemy.NpcE00.Textures = Global("00A8E4A0");
				PsoBB.Enemy.NpcE00.Data = Global("00A8E4A4");
				PsoBB.Enemy.NpcF00.Textures = Global("00A8E4AC");
				PsoBB.Enemy.NpcF00.Data = Global("00A8E4B0");
				PsoBB.Enemy.TalkNpcObject.TownMotion = Global("00A8E4C4");
				uint name = vector.GetProperty("name").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("relAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("relHex").GetString()!));
				LoggingStandardNpcHost host = new(address, instance, settings);
				uint Address(byte[] target) => ReferenceEquals(target, instance) ? address : throw new InvalidOperationException("Unknown object.");
				void ConstructBodyBase(byte[] target, uint argument) => host.Calls.Add([13, Address(target), argument, 0, 0, 0, 0, 0]);
				void DestroyBodyBase(byte[] target) => host.Calls.Add([14, Address(target), 0, 0, 0, 0, 0, 0]);
				int Play(int sound, byte[] target, int offset, int volume, int flags)
				{
					host.Calls.Add([16, 0, (uint)sound, unchecked(Address(target) + (uint)offset), (uint)volume, (uint)flags, 0, 0]);
					return unchecked((int)settings[4]);
				}
				uint? returned = null;
				switch (entry)
				{
					case 0x00605DA8:
						PsoBB.Enemy.NpcE00.TypeName = name;
						PsoBB.Enemy.NpcE00.Construct(instance, stack[0], stack[1], memory, host);
						returned = address;
						break;
					case 0x00606054:
						PsoBB.Enemy.NpcF00.TypeName = name;
						PsoBB.Enemy.NpcF00.Construct(instance, stack[0], stack[1], memory, ConstructBodyBase, host);
						returned = address;
						break;
					case 0x00605EE4: PsoBB.Enemy.NpcF00.Destroy(instance, DestroyBodyBase); break;
					case 0x00605EC0: PsoBB.Enemy.NpcF00.DeletingDestroy(instance, stack[0], DestroyBodyBase, host); break;
					case 0x00605F34: returned = unchecked((uint)PsoBB.Enemy.NpcF00.PlaySound(instance, Play)); break;
					case 0x00605E9C: returned = PsoBB.Enemy.NpcE00.Load(host); break;
					case 0x00606148: returned = PsoBB.Enemy.NpcF00.Load(host); break;
					case 0x00605F48: PsoBB.Enemy.NpcF00.Release(host); break;
					case 0x006073D0: PsoBB.Enemy.TalkNpcObject.ReleaseTownMotion(host.ReleaseData); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				JsonElement after = vector.GetProperty("globalsAfter");
				Assert.Equal(after.GetProperty("00A8E4A0").GetUInt32(), PsoBB.Enemy.NpcE00.Textures);
				Assert.Equal(after.GetProperty("00A8E4A4").GetUInt32(), PsoBB.Enemy.NpcE00.Data);
				Assert.Equal(after.GetProperty("00A8E4AC").GetUInt32(), PsoBB.Enemy.NpcF00.Textures);
				Assert.Equal(after.GetProperty("00A8E4B0").GetUInt32(), PsoBB.Enemy.NpcF00.Data);
				Assert.Equal(after.GetProperty("00A8E4C4").GetUInt32(), PsoBB.Enemy.TalkNpcObject.TownMotion);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcE00.Textures = savedETextures;
			PsoBB.Enemy.NpcE00.Data = savedEData;
			PsoBB.Enemy.NpcE00.TypeName = savedEName;
			PsoBB.Enemy.NpcF00.Textures = savedFTextures;
			PsoBB.Enemy.NpcF00.Data = savedFData;
			PsoBB.Enemy.NpcF00.TypeName = savedFName;
			PsoBB.Enemy.TalkNpcObject.TownMotion = savedMotion;
		}
	}

	[Fact]
	public void TalkNpcObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00605DA8_talk_npc.json");
		Assert.Equal(134, vectors.Length);
		uint savedName = PsoBB.Enemy.TalkNpcObject.TypeName;
		int savedEpisode = PsoBB.Game.ChallengeModeManager.EpisodeModeFlag;
		uint savedDisplay = PsoBB.Scenes.Scene2TransitionOverlay.DisplayId;
		uint savedLighting = PsoBB.Rendering.NinjaMaterialState.LightingModeFlags;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				int entry = vector.GetProperty("entry").GetInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				static byte[] Word(uint value) { byte[] bytes = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(bytes, value); return bytes; }
				RegionMemory memory = new RegionMemory()
					.Map(vector.GetProperty("recordAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("recordHex").GetString()!))
					.Map(vector.GetProperty("otherAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("otherHex").GetString()!))
					.Map(vector.GetProperty("nodesAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("nodesHex").GetString()!))
					.Map(0x00ACA358, Word(vector.GetProperty("reparentTarget").GetUInt32()))
					.Map(0x00ACA360, Word(vector.GetProperty("chainParent").GetUInt32()))
					.Map(0x00A95AA4, Word(vector.GetProperty("activeHolder").GetUInt32()))
					.Map(0x00A95AA8, Word(vector.GetProperty("idleHolder").GetUInt32()));
				PsoBB.Enemy.TalkNpcObject.TypeName = vector.GetProperty("typeWord").GetUInt32();
				PsoBB.Game.ChallengeModeManager.EpisodeModeFlag = unchecked((int)vector.GetProperty("episode").GetUInt32());
				PsoBB.Scenes.Scene2TransitionOverlay.DisplayId = vector.GetProperty("display").GetUInt32();
				PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = vector.GetProperty("lighting").GetUInt32();
				Dictionary<int, Queue<uint>> results = vector.GetProperty("results").EnumerateObject()
					.ToDictionary(p => int.Parse(p.Name, System.Globalization.CultureInfo.InvariantCulture), p => new Queue<uint>(p.Value.EnumerateArray().Select(x => x.GetUInt32())));
				LoggingTalkNpcHost host = new(address, instance, results);
				uint? returned = null;
				switch (entry)
				{
					case 0x00606190: PsoBB.Enemy.TalkNpcObject.Destroy(instance, host); break;
					case 0x0060616C: PsoBB.Enemy.TalkNpcObject.DeletingDestroy(instance, stack[0], host); break;
					case 0x00607450: PsoBB.Enemy.NpcB1E000.Destroy(instance, host); break;
					case 0x0060742C: PsoBB.Enemy.NpcB1E000.DeletingDestroy(instance, stack[0], host); break;
					case 0x006061EC: PsoBB.Enemy.TalkNpcObject.TurnStep(instance, memory, host); break;
					case 0x00606280: PsoBB.Enemy.TalkNpcObject.ApproachStep(instance, memory, host); break;
					case 0x00606B9C: PsoBB.Enemy.TalkNpcObject.TraceTalk(instance, host); break;
					case 0x00606BC8: PsoBB.Enemy.TalkNpcObject.FinishConstruct(instance, host); break;
					case 0x00606C28:
						PsoBB.Enemy.TalkNpcObject.Construct(instance, address, stack[0], memory, host);
						returned = address;
						break;
					case 0x00606E34: PsoBB.Enemy.TalkNpcObject.Update(instance, memory, host); break;
					case 0x00606F10: PsoBB.Enemy.TalkNpcObject.UpdateVisibility(instance, memory, host); break;
					case 0x00606FC8: PsoBB.Enemy.TalkNpcObject.Draw(instance, host); break;
					case 0x00607070: PsoBB.Enemy.TalkNpcObject.RefreshLabels(instance, host); break;
					case 0x00607200: PsoBB.Enemy.TalkNpcObject.LookForTarget(instance, memory, host); break;
					case 0x006072E0: PsoBB.Enemy.TalkNpcObject.StartTalk(instance, stack[0], host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("callLighting").EnumerateArray().Select(x => x.GetUInt32()), host.CallLighting);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("lightingAfter").GetUInt32(), PsoBB.Rendering.NinjaMaterialState.LightingModeFlags);
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.TalkNpcObject.TypeName = savedName;
			PsoBB.Game.ChallengeModeManager.EpisodeModeFlag = savedEpisode;
			PsoBB.Scenes.Scene2TransitionOverlay.DisplayId = savedDisplay;
			PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = savedLighting;
		}
	}

	private sealed class LoggingTalkNpcHost(uint objectAddress, byte[] instance, Dictionary<int, Queue<uint>> results) : PsoBB.Enemy.ITalkNpcObjectHost
	{
		public List<uint[]> Calls { get; } = [];
		public List<uint> CallLighting { get; } = [];
		private uint Address(byte[] target) => ReferenceEquals(target, instance) ? objectAddress : throw new InvalidOperationException("Unknown object.");
		private void Log(uint ident, uint ecx = 0, uint edx = 0, uint a1 = 0, uint a2 = 0, uint a3 = 0, uint a4 = 0, uint a5 = 0)
		{
			Calls.Add([ident, ecx, edx, a1, a2, a3, a4, a5]);
			CallLighting.Add(PsoBB.Rendering.NinjaMaterialState.LightingModeFlags);
		}
		private uint Next(int ident) => results[ident].Dequeue();
		private static uint Bits(float value) => unchecked((uint)BitConverter.SingleToInt32Bits(value));
		private static float FromBits(uint bits) => BitConverter.Int32BitsToSingle(unchecked((int)bits));
		public void ReleaseColliders(byte[] target) => Log(1, Address(target));
		public void DestroyBase(byte[] target) => Log(2, Address(target));
		public void Free(byte[] target) => Log(3, a1: Address(target));
		public void ModeChanged(byte[] target, int argument) => Log(4, Address(target), a1: unchecked((uint)argument));
		public void Locomote(byte[] target, uint argument) => Log(5, Address(target), a1: argument);
		public void Slot48(byte[] target, uint first, uint second) => Log(6, Address(target), a1: first, a2: second);
		public void Slot4C(byte[] target) => Log(7, Address(target));
		public int IsMotionFrame(byte[] target, float frame) { Log(8, Address(target), a1: Bits(frame)); return unchecked((int)Next(8)); }
		public void Slot170(byte[] target) => Log(9, Address(target));
		public float GetFacing(byte[] target) { Log(10, Address(target)); return FromBits(Next(10)); }
		public void PushMatrix(uint source) => Log(11, source);
		public void RotateMatrixY(uint matrix, uint angle) => Log(12, matrix, angle);
		public (float X, float Y, float Z) TransformVector(uint matrix, float x, float y, float z)
		{
			Log(13, matrix, a2: Bits(x), a3: Bits(y), a4: Bits(z));
			return (FromBits(Next(13)), FromBits(Next(13)), FromBits(Next(13)));
		}
		public void PopMatrix() => Log(14);
		public void WalkTo(byte[] target, float x, float y, float z, int flag) => Log(15, Address(target), a1: Bits(x), a2: Bits(y), a3: Bits(z), a4: unchecked((uint)flag));
		public void FinishStep(byte[] target) => Log(16, Address(target));
		public uint FindPlayer(uint id) { Log(17, a1: id); return Next(17); }
		public void Trace(uint line, uint format, ReadOnlySpan<uint> arguments)
		{
			uint[] extra = [0, 0, 0];
			arguments.CopyTo(extra);
			Log(18, a1: line, a2: format, a3: extra[0], a4: extra[1], a5: extra[2]);
		}
		public void ApplyBodyShape(byte[] target, uint record) => Log(19, Address(target), a1: record);
		public void InitializeColliders(byte[] target, uint table, uint count) => Log(20, Address(target), a1: table, a2: count);
		public void RegisterFieldEntity(byte[] target) => Log(21, Address(target));
		public void UpdateBodyCenter(byte[] target) => Log(22, Address(target));
		public void UpdateLevel(byte[] target, int low, int high) => Log(23, Address(target), a1: unchecked((uint)low), a2: unchecked((uint)high));
		public void ConstructBase(byte[] target, uint argument) => Log(24, Address(target), a1: argument);
		public int GetAreaId() { Log(25); return unchecked((int)Next(25)); }
		public void SetParent(uint node, uint parent) => Log(26, node, a1: parent);
		public void RunModeSlot(byte[] target, int slot) => Log((uint)(27 + (slot - 0x154) / 4), Address(target));
		public void UpdateMotion(byte[] target) => Log(31, Address(target));
		public uint IsLabelSuppressed() { Log(32); return Next(32); }
		public void ShowLabel(byte[] target, int argument) => Log(33, a1: Address(target), a2: unchecked((uint)argument));
		public uint IsSyncActive() { Log(34); return Next(34); }
		public void SendPosition(byte[] target, int positionOffset, int other, uint angle, int kind, int flags) =>
			Log(35, a1: unchecked(Address(target) + (uint)positionOffset), a2: unchecked((uint)other), a3: angle, a4: unchecked((uint)kind), a5: unchecked((uint)flags));
		public uint CheckQuestFlag(uint holder, int flag) { Log(36, a1: holder, a2: unchecked((uint)flag)); return Next(36); }
		public void Show(byte[] target, int first, int second) => Log(37, Address(target), a1: unchecked((uint)first), a2: unchecked((uint)second));
		public void Hide(byte[] target, int first, int second) => Log(38, Address(target), a1: unchecked((uint)first), a2: unchecked((uint)second));
		public uint CheckDraw(byte[] target, uint first, uint second) { Log(39, Address(target), a1: first, a2: second); return Next(39); }
		public void BeginDraw(byte[] target) => Log(40, a1: Address(target));
		public void BindTextures(uint textures) => Log(41, textures);
		public void TranslateMatrix(uint matrix, byte[] target, int vectorOffset) => Log(42, matrix, unchecked(Address(target) + (uint)vectorOffset));
		public void BeginModelDraw() => Log(43);
		public void DrawPlainModel(uint model) => Log(44, a1: model);
		public void DrawModel(byte[] target) => Log(45, Address(target));
		public void EndModelDraw() => Log(46);
		public void EndDraw() => Log(47);
		public void PostDraw(byte[] target, uint first, uint second) => Log(48, Address(target), a1: first, a2: second);
		public uint IsWithin(byte[] target, int range) { Log(49, Address(target), a1: unchecked((uint)range)); return Next(49); }
		public uint FindTalkTarget(byte[] target, uint first, uint second) { Log(50, Address(target), a1: first, a2: second); return Next(50); }
		public void SetTarget(byte[] target, uint player) => Log(51, Address(target), a1: player);
		public void FacePlayer(uint player, int argument) => Log(52, player, a1: unchecked((uint)argument));
		public void ResetPlayerSlot(uint player, int slot) => Log(53, player, a1: unchecked((uint)slot));
		public void OpenTalk() => Log(54);
		public void SetTalkPlayer(uint id) => Log(55, a1: id);
	}

	[Fact]
	public void HisyoGunSoutokufuNpcBodies_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00610604_family.json");
		Assert.Equal(68, vectors.Length);
		uint savedHisyo = PsoBB.Enemy.HisyoNpcBody.Model, savedGunb2 = PsoBB.Enemy.Gunb2NpcBody.Model;
		uint savedGunm = PsoBB.Enemy.GunmNpcBody.Model, savedSoutokufu = PsoBB.Enemy.SoutokufuNpcBody.Model;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				uint[] typeWords = vector.GetProperty("typeWords").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				byte[] modelBytes = Convert.FromHexString(vector.GetProperty("modelHex").GetString()!);
				RegionMemory memory = new RegionMemory()
					.Map(PsoBB.Enemy.HisyoNpcBody.TypeWordGlobal, BitConverter.GetBytes(typeWords[0]))
					.Map(PsoBB.Enemy.Gunb2NpcBody.TypeWordGlobal, BitConverter.GetBytes(typeWords[1]))
					.Map(PsoBB.Enemy.GunmNpcBody.TypeWordGlobal, BitConverter.GetBytes(typeWords[2]))
					.Map(PsoBB.Enemy.SoutokufuNpcBody.TypeWordGlobal, BitConverter.GetBytes(typeWords[3]))
					.Map(vector.GetProperty("model").GetUInt32(), modelBytes)
					.Map(vector.GetProperty("parts").GetUInt32(), Convert.FromHexString(vector.GetProperty("partsHex").GetString()!));
				JsonElement globals = vector.GetProperty("globals");
				PsoBB.Enemy.HisyoNpcBody.Model = globals.GetProperty("00A8E9DC").GetUInt32();
				PsoBB.Enemy.Gunb2NpcBody.Model = globals.GetProperty("00A8E9E8").GetUInt32();
				PsoBB.Enemy.GunmNpcBody.Model = globals.GetProperty("00A8E9F4").GetUInt32();
				PsoBB.Enemy.SoutokufuNpcBody.Model = globals.GetProperty("00A8EA00").GetUInt32();
				int entry = vector.GetProperty("entry").GetInt32();
				bool bodyBase = entry is 0x00610764 or 0x00610628 or 0x00610604;
				List<uint[]> calls = [];
				LoggingNpcBodyModelHost modelHost = new(settings[2], calls);
				Action<byte[], uint> constructBase = (o, arg) => { Assert.Same(instance, o); calls.Add([bodyBase ? 1u : 14u, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[], uint> setup = (o, arg) => { Assert.Same(instance, o); calls.Add([2, address, arg, 0, 0, 0, 0, 0]); };
				Action<byte[]> finish = o => { Assert.Same(instance, o); calls.Add([3, address, 0, 0, 0, 0, 0, 0]); };
				Func<byte[], uint> free = o => { Assert.Same(instance, o); calls.Add([7, 0, address, 0, 0, 0, 0, 0]); return settings[4]; };
				Func<byte[], uint> destroyBase = o => { Assert.Same(instance, o); calls.Add([bodyBase ? 13u : 15u, address, 0, 0, 0, 0, 0, 0]); return settings[3]; };
				Func<uint, int, uint> entryModel = (archive, index) => { calls.Add([16, archive, unchecked((uint)index), 0, 0, 0, 0, 0]); return settings[5]; };
				Func<uint, int, uint> entryTextures = (archive, index) => { calls.Add([17, archive, unchecked((uint)index), 0, 0, 0, 0, 0]); return settings[6]; };
				uint returned = vector.GetProperty("returned").GetUInt32();
				switch (entry)
				{
					case 0x00610764:
						PsoBB.Enemy.HisyoNpcBody.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						Assert.Equal(address, returned);
						break;
					case 0x00610A48:
						PsoBB.Enemy.Gunb2NpcBody.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						Assert.Equal(address, returned);
						break;
					case 0x00610D2C:
						PsoBB.Enemy.GunmNpcBody.Construct(instance, stack[0], stack[1], memory, constructBase, setup, finish);
						Assert.Equal(address, returned);
						break;
					case 0x00611010:
						PsoBB.Enemy.SoutokufuNpcBody.Construct(instance, stack[0], stack[1], memory, constructBase, setup, entryModel, entryTextures, finish);
						Assert.Equal(address, returned);
						break;
					case 0x00610864: Assert.Equal(returned, PsoBB.Enemy.HisyoNpcBody.CreateModel(modelHost)); break;
					case 0x00610B48: Assert.Equal(returned, PsoBB.Enemy.Gunb2NpcBody.CreateModel(modelHost)); break;
					case 0x00610E2C: Assert.Equal(returned, PsoBB.Enemy.GunmNpcBody.CreateModel(modelHost)); break;
					case 0x00611114: Assert.Equal(returned, PsoBB.Enemy.SoutokufuNpcBody.CreateModel(modelHost)); break;
					case 0x00610678: PsoBB.Enemy.HisyoNpcBody.ReleaseModel(modelHost); break;
					case 0x0061095C: PsoBB.Enemy.Gunb2NpcBody.ReleaseModel(modelHost); break;
					case 0x00610C40: PsoBB.Enemy.GunmNpcBody.ReleaseModel(modelHost); break;
					case 0x00610F24: PsoBB.Enemy.SoutokufuNpcBody.ReleaseModel(modelHost); break;
					case 0x00610628: Assert.Equal(returned, PsoBB.Enemy.HisyoNpcBody.Destroy(instance, destroyBase)); break;
					case 0x0061090C: Assert.Equal(returned, PsoBB.Enemy.Gunb2NpcBody.Destroy(instance, destroyBase)); break;
					case 0x00610BF0: Assert.Equal(returned, PsoBB.Enemy.GunmNpcBody.Destroy(instance, destroyBase)); break;
					case 0x00610ED4: Assert.Equal(returned, PsoBB.Enemy.SoutokufuNpcBody.Destroy(instance, destroyBase)); break;
					case 0x00610604: Assert.Equal(returned, PsoBB.Enemy.HisyoNpcBody.DeletingDestroy(instance, stack[0], destroyBase, free)); break;
					case 0x006108E8: Assert.Equal(returned, PsoBB.Enemy.Gunb2NpcBody.DeletingDestroy(instance, stack[0], destroyBase, free)); break;
					case 0x00610BCC: Assert.Equal(returned, PsoBB.Enemy.GunmNpcBody.DeletingDestroy(instance, stack[0], destroyBase, free)); break;
					case 0x00610EB0: Assert.Equal(returned, PsoBB.Enemy.SoutokufuNpcBody.DeletingDestroy(instance, stack[0], destroyBase, free)); break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("modelHex").GetString(), Convert.ToHexString(modelBytes).ToLowerInvariant());
				JsonElement after = vector.GetProperty("globalsAfter");
				Assert.Equal(after.GetProperty("00A8E9DC").GetUInt32(), PsoBB.Enemy.HisyoNpcBody.Model);
				Assert.Equal(after.GetProperty("00A8E9E8").GetUInt32(), PsoBB.Enemy.Gunb2NpcBody.Model);
				Assert.Equal(after.GetProperty("00A8E9F4").GetUInt32(), PsoBB.Enemy.GunmNpcBody.Model);
				Assert.Equal(after.GetProperty("00A8EA00").GetUInt32(), PsoBB.Enemy.SoutokufuNpcBody.Model);
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("modelUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Enemy.HisyoNpcBody.Model = savedHisyo;
			PsoBB.Enemy.Gunb2NpcBody.Model = savedGunb2;
			PsoBB.Enemy.GunmNpcBody.Model = savedGunm;
			PsoBB.Enemy.SoutokufuNpcBody.Model = savedSoutokufu;
		}
	}

	[Fact]
	public void AmbientFadeObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00610604_ambient_fade.json");
		Assert.Equal(15, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
			uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
			byte[] render = Convert.FromHexString(vector.GetProperty("renderHex").GetString()!);
			byte[] save = Convert.FromHexString(vector.GetProperty("saveHex").GetString()!);
			RegionMemory memory = new RegionMemory()
				.Map(vector.GetProperty("renderBase").GetUInt32(), render)
				.Map(vector.GetProperty("saveBase").GetUInt32(), save);
			List<uint[]> calls = [];
			uint renderStateEdx = 0;
			Action<byte[]> destroyBase = o => { Assert.Same(instance, o); calls.Add([1, address, 0, 0, 0, 0, 0, 0]); };
			Func<byte[], uint> free = o => { Assert.Same(instance, o); calls.Add([2, 0, address, 0, 0, 0, 0, 0]); return settings[0]; };
			Action<byte[]> constructBase = o => { Assert.Same(instance, o); calls.Add([3, address, 0, 0, 0, 0, 0, 0]); };
			Action<byte[]> reset = o => { Assert.Same(instance, o); calls.Add([4, address, 0, 0, 0, 0, 0, 0]); };
			Action<uint> setAmbient = color => calls.Add([5, 0, color, 0, 0, 0, 0, 0]);
			Func<uint, uint, uint, uint, uint> setRenderState = (ecx, edx, first, second) =>
			{
				renderStateEdx = edx;
				calls.Add([6, ecx, first, second, 0, 0, 0, 0]);
				return settings[1];
			};
			uint returned = vector.GetProperty("returned").GetUInt32();
			int entry = vector.GetProperty("entry").GetInt32();
			switch (entry)
			{
				case 0x00611198:
					Assert.Equal(returned, PsoBB.Rendering.AmbientFadeObject.DeletingDestroy(instance, stack[0], destroyBase, free));
					break;
				case 0x006111BC:
					PsoBB.Rendering.AmbientFadeObject.Destroy(instance, destroyBase);
					break;
				case 0x0061120C:
					PsoBB.Rendering.AmbientFadeObject.Construct(instance, constructBase, reset);
					Assert.Equal(address, returned);
					break;
				case 0x00611264:
					Assert.Equal(returned, PsoBB.Rendering.AmbientFadeObject.BeginDraw(address, memory, setAmbient, setRenderState));
					Assert.Equal(vector.GetProperty("renderStateEdx").GetUInt32(), renderStateEdx);
					break;
				default:
					throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
			}
			Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("renderAfterHex").GetString(), Convert.ToHexString(render).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("saveAfterHex").GetString(), Convert.ToHexString(save).ToLowerInvariant());
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	private sealed class BLoggingAirconHost(uint address, byte[] instance, uint[] settings, List<uint[]> calls) : PsoBB.Game.IAirconObjectHost
	{
		public void ConstructBase(byte[] o, uint argument) { Assert.Same(instance, o); calls.Add([1, address, argument, 0, 0, 0, 0, 0]); }
		public uint DestroyBase(byte[] o) { Assert.Same(instance, o); calls.Add([2, address, 0, 0, 0, 0, 0, 0]); return settings[3]; }
		public void ApplySpawn(byte[] o, uint record) { Assert.Same(instance, o); calls.Add([3, address, record, 0, 0, 0, 0, 0]); }
		public uint Free(byte[] o) { Assert.Same(instance, o); calls.Add([7, 0, address, 0, 0, 0, 0, 0]); return settings[1]; }
		public uint IsVisible(byte[] o, uint rangeBits, uint heightBits) { Assert.Same(instance, o); calls.Add([8, address, rangeBits, heightBits, 0, 0, 0, 0]); return settings[2]; }
		public void PushMatrix() => calls.Add([9, 0, 0, 0, 0, 0, 0, 0]);
		public void Translate(uint vector) => calls.Add([10, vector, 0, 0, 0, 0, 0, 0]);
		public void RotateY(uint matrix, uint angle) => calls.Add([11, matrix, angle, 0, 0, 0, 0, 0]);
		public void SetTextures(uint textures) => calls.Add([12, textures, 0, 0, 0, 0, 0, 0]);
		public void DrawNode(uint node) => calls.Add([13, 0, node, 0, 0, 0, 0, 0]);
		public void DrawModel(uint model) => calls.Add([14, model, 0, 0, 0, 0, 0, 0]);
		public void PopMatrix() => calls.Add([15, 0, 0, 0, 0, 0, 0, 0]);
	}

	private sealed class BLoggingFieldHoleHost(uint address, byte[] instance, uint[] settings, List<uint[]> calls) : PsoBB.Game.IFieldHoleHost
	{
		public void ConstructBase(byte[] o, uint argument) { Assert.Same(instance, o); calls.Add([1, address, argument, 0, 0, 0, 0, 0]); }
		public uint DestroyBase(byte[] o) { Assert.Same(instance, o); calls.Add([2, address, 0, 0, 0, 0, 0, 0]); return settings[0]; }
		public void ApplySpawn(byte[] o, uint record) { Assert.Same(instance, o); calls.Add([3, address, record, 0, 0, 0, 0, 0]); }
		public void Unregister(byte[] o) { Assert.Same(instance, o); calls.Add([4, 0, address, 0, 0, 0, 0, 0]); }
		public void ReleaseColliders(byte[] o) { Assert.Same(instance, o); calls.Add([5, address, 0, 0, 0, 0, 0, 0]); }
		public void UpdateBody(byte[] o) { Assert.Same(instance, o); calls.Add([6, address, 0, 0, 0, 0, 0, 0]); }
		public void InitializeColliders(byte[] o, uint table, uint count) { Assert.Same(instance, o); calls.Add([7, address, table, count, 0, 0, 0, 0]); }
		public void Register(byte[] o) { Assert.Same(instance, o); calls.Add([8, address, 0, 0, 0, 0, 0, 0]); }
		public void SetState(byte[] o, uint first, uint second) { Assert.Same(instance, o); calls.Add([9, address, first, second, 0, 0, 0, 0]); }
		public uint Free(byte[] o) { Assert.Same(instance, o); calls.Add([10, 0, address, 0, 0, 0, 0, 0]); return settings[1]; }
	}

	private static uint[][] BCalls(JsonElement vector) =>
		vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();

	[Fact]
	public void AmbientFadeObjectSteps_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006112E0_fade_steps.json");
		Assert.Equal(100, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] render = Convert.FromHexString(vector.GetProperty("renderHex").GetString()!);
			byte[] save = Convert.FromHexString(vector.GetProperty("saveHex").GetString()!);
			uint returned = vector.GetProperty("returned").GetUInt32();
			List<uint[]> calls = [];
			int entry = vector.GetProperty("entry").GetInt32();
			switch (entry)
			{
				case 0x006112E0:
					PsoBB.Rendering.AmbientFadeObject.RestoreRenderState(new RegionMemory()
						.Map(vector.GetProperty("renderBase").GetUInt32(), render)
						.Map(vector.GetProperty("saveBase").GetUInt32(), save));
					break;
				case 0x0061132C:
					PsoBB.Rendering.AmbientFadeObject.StepFade(instance);
					break;
				case 0x00611374:
					Assert.Equal(returned, PsoBB.Rendering.AmbientFadeObject.IsFading(instance));
					break;
				case 0x006113A0:
				{
					static PsoBB.Mathematics.Vector3 Point(JsonElement e)
					{
						float[] xyz = e.EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
						return new PsoBB.Mathematics.Vector3(xyz[0], xyz[1], xyz[2]);
					}
					Assert.Equal(returned, PsoBB.Rendering.AmbientFadeObject.UpdateRange(instance, Point(vector.GetProperty("camera")), Point(vector.GetProperty("point"))));
					break;
				}
				case 0x00611408:
				{
					uint slotResult = vector.GetProperty("slotResult").GetUInt32();
					Assert.Equal(returned, PsoBB.Rendering.AmbientFadeObject.ResetRange(instance, o =>
					{
						Assert.Same(instance, o);
						calls.Add([1, address, 0, 0, 0, 0, 0, 0]);
						return slotResult;
					}));
					break;
				}
				default:
					throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
			}
			Assert.Equal(BCalls(vector), calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("renderAfterHex").GetString(), Convert.ToHexString(render).ToLowerInvariant());
			Assert.True(vector.GetProperty("saveUnchanged").GetBoolean());
			Assert.Equal(vector.GetProperty("saveHex").GetString(), Convert.ToHexString(save).ToLowerInvariant());
		}
	}

	[Fact]
	public void AirconObjects_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006112E0_aircon.json");
		Assert.Equal(44, vectors.Length);
		uint saved01 = PsoBB.Game.Aircon01Object.Archive, saved02 = PsoBB.Game.Aircon02Object.Archive;
		uint savedType01 = PsoBB.Game.Aircon01Object.TypeName, savedType02 = PsoBB.Game.Aircon02Object.TypeName;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] typeWords = vector.GetProperty("typeWords").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] models = vector.GetProperty("models").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				byte[] modelBytes = Convert.FromHexString(vector.GetProperty("modelHex").GetString()!);
				RegionMemory memory = new RegionMemory()
					.Map(vector.GetProperty("model").GetUInt32(), modelBytes)
					.Map(vector.GetProperty("parts").GetUInt32(), Convert.FromHexString(vector.GetProperty("partsHex").GetString()!))
					.Map(vector.GetProperty("node").GetUInt32(), Convert.FromHexString(vector.GetProperty("nodeHex").GetString()!));
				PsoBB.Game.Aircon01Object.TypeName = typeWords[0];
				PsoBB.Game.Aircon02Object.TypeName = typeWords[1];
				PsoBB.Game.Aircon01Object.Archive = models[0];
				PsoBB.Game.Aircon02Object.Archive = models[1];
				List<uint[]> calls = [];
				BLoggingAirconHost host = new(address, instance, settings, calls);
				LoggingNpcBodyModelHost modelHost = new(settings[0], calls);
				uint returned = vector.GetProperty("returned").GetUInt32();
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x0061152C:
						PsoBB.Game.Aircon01Object.Construct(instance, stack[0], stack[1], memory, host);
						Assert.Equal(address, returned);
						break;
					case 0x006117D0:
						PsoBB.Game.Aircon02Object.Construct(instance, stack[0], stack[1], memory, host);
						Assert.Equal(address, returned);
						break;
					case 0x00611440:
						Assert.Equal(returned, PsoBB.Game.Aircon01Object.Destroy(instance, host));
						break;
					case 0x006116E4:
						Assert.Equal(returned, PsoBB.Game.Aircon02Object.Destroy(instance, host));
						break;
					case 0x0061141C:
						Assert.Equal(returned, PsoBB.Game.Aircon01Object.DeletingDestroy(instance, stack[0], host));
						break;
					case 0x006116C0:
						Assert.Equal(returned, PsoBB.Game.Aircon02Object.DeletingDestroy(instance, stack[0], host));
						break;
					case 0x006115D8:
						PsoBB.Game.Aircon01Object.Draw(instance, address, memory, host);
						break;
					case 0x0061187C:
						PsoBB.Game.Aircon02Object.Draw(instance, address, memory, host);
						break;
					case 0x0061163C:
						Assert.Equal(returned, PsoBB.Game.Aircon01Object.Load(modelHost));
						break;
					case 0x006118D4:
						Assert.Equal(returned, PsoBB.Game.Aircon02Object.Load(modelHost));
						break;
					case 0x00611490:
						PsoBB.Game.Aircon01Object.Release(modelHost);
						break;
					case 0x00611734:
						PsoBB.Game.Aircon02Object.Release(modelHost);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(BCalls(vector), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				uint[] modelsAfter = vector.GetProperty("modelsAfter").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				Assert.Equal(modelsAfter[0], PsoBB.Game.Aircon01Object.Archive);
				Assert.Equal(modelsAfter[1], PsoBB.Game.Aircon02Object.Archive);
				Assert.Equal(vector.GetProperty("modelHex").GetString(), Convert.ToHexString(modelBytes).ToLowerInvariant());
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("modelUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Game.Aircon01Object.Archive = saved01;
			PsoBB.Game.Aircon02Object.Archive = saved02;
			PsoBB.Game.Aircon01Object.TypeName = savedType01;
			PsoBB.Game.Aircon02Object.TypeName = savedType02;
		}
	}

	[Fact]
	public void SuctionHoleAndFieldObjects_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006112E0_hole_object.json");
		Assert.Equal(36, vectors.Length);
		uint savedType = PsoBB.Game.SuctionHoleObject.TypeName;
		float savedA = PsoBB.Game.FieldObjectTuning.TuningA, savedB = PsoBB.Game.FieldObjectTuning.TuningB, savedC = PsoBB.Game.FieldObjectTuning.TuningC;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				uint[] settings = vector.GetProperty("settings").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(s => s.GetUInt32()).ToArray();
				byte[] tuning = Convert.FromHexString(vector.GetProperty("tuningHex").GetString()!);
				PsoBB.Game.SuctionHoleObject.TypeName = vector.GetProperty("typeWord").GetUInt32();
				PsoBB.Game.FieldObjectTuning.TuningA = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(tuning.AsSpan(0x8)));
				PsoBB.Game.FieldObjectTuning.TuningB = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(tuning.AsSpan(0xC)));
				PsoBB.Game.FieldObjectTuning.TuningC = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(tuning.AsSpan(0x10)));
				List<uint[]> calls = [];
				BLoggingFieldHoleHost host = new(address, instance, settings, calls);
				uint returned = vector.GetProperty("returned").GetUInt32();
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x00611A60:
						PsoBB.Game.SuctionHoleObject.Construct(instance, stack[0], stack[1], host);
						Assert.Equal(address, returned);
						break;
					case 0x006121EC:
					{
						uint editTarget = vector.GetProperty("editTarget").GetUInt32();
						PsoBB.Game.SuctionHoleObject.RefreshFromEdit(instance, address, a => a == editTarget);
						break;
					}
					case 0x0061197C:
						Assert.Equal(returned, PsoBB.Game.SuctionHoleObject.Destroy(instance, host));
						break;
					case 0x00611958:
						Assert.Equal(returned, PsoBB.Game.SuctionHoleObject.DeletingDestroy(instance, stack[0], host));
						break;
					case 0x00612364:
						Assert.Equal(returned, PsoBB.Game.FieldObjectB24DC0.Destroy(instance, host));
						break;
					case 0x00612340:
						Assert.Equal(returned, PsoBB.Game.FieldObjectB24DC0.DeletingDestroy(instance, stack[0], host));
						break;
					case 0x00612320:
						PsoBB.Game.FieldObjectTuning.Initialize();
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(BCalls(vector), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				byte[] tuningAfter = Convert.FromHexString(vector.GetProperty("tuningAfterHex").GetString()!);
				Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(tuningAfter.AsSpan(0x8)), BitConverter.SingleToInt32Bits(PsoBB.Game.FieldObjectTuning.TuningA));
				Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(tuningAfter.AsSpan(0xC)), BitConverter.SingleToInt32Bits(PsoBB.Game.FieldObjectTuning.TuningB));
				Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(tuningAfter.AsSpan(0x10)), BitConverter.SingleToInt32Bits(PsoBB.Game.FieldObjectTuning.TuningC));
				Assert.Equal(Convert.ToHexString(tuning.AsSpan(0, 8)), Convert.ToHexString(tuningAfter.AsSpan(0, 8)));
				Assert.Equal(Convert.ToHexString(tuning.AsSpan(0x14)), Convert.ToHexString(tuningAfter.AsSpan(0x14)));
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			PsoBB.Game.SuctionHoleObject.TypeName = savedType;
			PsoBB.Game.FieldObjectTuning.TuningA = savedA;
			PsoBB.Game.FieldObjectTuning.TuningB = savedB;
			PsoBB.Game.FieldObjectTuning.TuningC = savedC;
		}
	}

	private sealed class LoggingNpcPlayerCharHost(Dictionary<string, uint> idents, uint objectAddress = 0, byte[]? instance = null) : PsoBB.Enemy.INpcPlayerCharHost
	{
		public List<uint[]> Calls { get; } = [];
		public List<string> Colors { get; } = [];
		public uint[] Settings { get; set; } = new uint[8];
		public Queue<uint> Allocations { get; } = new();
		public Dictionary<uint, uint> CallbackIdents { get; } = [];
		public INativeMemory? Memory { get; set; }
		private uint Address(byte[] target) => ReferenceEquals(target, instance) ? objectAddress : throw new InvalidOperationException("Unknown object.");
		private void Log(string name, uint ecx, params uint[] arguments) => LogIdent(idents[name], ecx, arguments);
		private void LogIdent(uint ident, uint ecx, params uint[] arguments)
		{
			uint[] entry = new uint[8];
			entry[0] = ident;
			entry[1] = ecx;
			arguments.CopyTo(entry, 2);
			Calls.Add(entry);
		}
		public void ConstructBase(byte[] target, uint argument) => throw new InvalidOperationException();
		public void ApplySpawnRecord(byte[] target, uint spawnRecord) => throw new InvalidOperationException();
		public void FinishConstruct(byte[] target) => throw new InvalidOperationException();
		public uint GetLoaderModel(uint loader, int index) { Log("GetLoaderModel", loader, (uint)index); return 0x7000A000u + (uint)index; }
		public uint GetLoaderTextures(uint loader, int index) => throw new InvalidOperationException();
		public void DestroyBase(byte[] target) => Log("DestroyBase", Address(target));
		public void Free(byte[] target) => Log("Free", 0, Address(target));
		public void ReleaseTextures(uint textures) => Log("ReleaseTextures", textures);
		public void FreeTextures(uint textures) => Log("FreeTextures", 0, textures);
		public void ReleaseData(uint data) => Log("ReleaseData", 0, data);
		public uint LoadData(uint name) => throw new InvalidOperationException();
		public uint LoadTextures(uint name) => throw new InvalidOperationException();
		public uint PlaySound(int soundId, uint position, uint argument2, uint argument3) { Log("PlaySound", 0, (uint)soundId, position, argument2, argument3); return Settings[0]; }
		public uint Allocate(uint size) { Log("Allocate", 0, size); return Allocations.Dequeue(); }
		public void LoadFile(uint name, uint buffer) => Log("LoadFile", 0, name, buffer);
		public void ConstructMotionLoader(uint loader, uint count, uint descriptor, uint argument3, uint argument4, uint argument5) =>
			Log("ConstructMotionLoader", loader, count, descriptor, argument3, argument4, argument5);
		public uint AllocateMotionBuffer(uint size) { Log("AllocateMotionBuffer", 0, size); return Settings[0]; }
		public int GetModelIndex(uint character) { Log("GetModelIndex", 0, character); return (int)Settings[1]; }
		public uint LoadMotionFile(uint name, uint buffer, uint output, uint flags) { Log("LoadMotionFile", 0, name, buffer, output, flags); return Settings[2]; }
		public void Translate(float x, float y, float z) =>
			Log("Translate", 0, (uint)BitConverter.SingleToInt32Bits(x), (uint)BitConverter.SingleToInt32Bits(y), (uint)BitConverter.SingleToInt32Bits(z));
		public uint GetColorAnimation(int index) { Log("GetColorAnimation", 0, (uint)index); return Settings[0]; }
		public void SetMaterialColor(ReadOnlySpan<byte> color) { Log("SetMaterialColor", 0, 0); Colors.Add(Convert.ToHexString(color).ToLowerInvariant()); }
		public void PushMatrix() => Log("PushMatrix", 0);
		public void PopMatrix() => Log("PopMatrix", 0);
		public void SaveMatrix(uint destination) => Log("SaveMatrix", destination);
		public void TranslateBy(uint vector) => Log("TranslateBy", vector);
		public void RotateBy(uint angles, uint alternateOrder) => Log("RotateBy", angles, alternateOrder);
		public void ScaleBy(uint scale) => Log("ScaleBy", scale);
		public void CallNodeCallback(uint function, uint argument) => LogIdent(CallbackIdents[function], 0, argument);
		public uint CheckVisible(uint target, uint argument0, uint argument1) { Log("CheckVisible", target, argument0, argument1); return Memory!.ReadUInt32(target + 0x10); }
		public uint GetEffectState(uint effectId) { Log("GetEffectState", 0, effectId); return (effectId >> 8) & 0xFF; }
		public uint GetEffect(uint effectId) { Log("GetEffect", 0, effectId); return effectId & 0xFF; }
		public void BeginEffectPass(int mode) => Log("BeginEffectPass", 0, (uint)mode);
		public void ApplyKindMotion(uint target, uint effect)
		{
			Log("ApplyKindMotion", target, effect);
			Memory!.WriteUInt32(0x00AF0360, 0xDEAD0001);
			Memory.WriteUInt32(0x00AF034C, 0xDEAD0002);
		}
		public void DrawLayer(uint target, uint effect, int variant, int layer)
		{
			Log("DrawLayer", target, effect, (uint)variant, (uint)layer);
			Memory!.WriteUInt32(0x00AF0374, 0xDEAD0003);
		}
		public uint GetNpcRecord(uint spawnRecord) { Log("GetNpcRecord", spawnRecord); return Settings[0]; }
		public uint GetRecordExtra(uint value) { Log("GetRecordExtra", 0, value); return Settings[1]; }
		public uint GetSpawnFlag(uint spawnRecord) { Log("GetSpawnFlag", spawnRecord); return Settings[2]; }
		public uint GetKindClass(uint kind) { Log("GetKindClass", 0, kind); return Settings[3]; }
		public void TranslateMatrix(uint matrix, uint vector) => Log("TranslateMatrix", matrix, vector);
		public void RotateMatrixY(uint matrix, uint angle) => Log("RotateMatrixY", matrix, angle);
		public void UpdateBodyModel(uint target, uint argument0, uint argument1, uint argument2) => Log("UpdateBodyModel", target, argument0, argument1, argument2);
		public void ResetRenderState() => Log("ResetRenderState", 0);
		public void SetTextureList(uint textures) => Log("SetTextureList", 0, textures);
		public void PushMatrixFrom(uint matrix) => Log("PushMatrixFrom", matrix);
		public void BeginModelDraw() => Log("BeginModelDraw", 0);
		public void SetModelAlpha(float alpha) => Log("SetModelAlpha", 0, (uint)BitConverter.SingleToInt32Bits(alpha));
		public void SetMotionBlend(uint first, uint second, int mode) => Log("SetMotionBlend", 0, first, second, (uint)mode);
		public void EndMotionBlend() => Log("EndMotionBlend", 0);
		public void FinishModelDraw() => Log("FinishModelDraw", 0);
		public void EndModelDraw() => Log("EndModelDraw", 0);
		public void FinishEffectPass() => Log("FinishEffectPass", 0);
		public void PushViewMatrix() => Log("PushViewMatrix", 0);
		public void PopViewMatrix() => Log("PopViewMatrix", 0);
		public void BeginCharacterDraw(uint target) => Log("BeginCharacterDraw", 0, target);
		public void EndCharacterDraw() => Log("EndCharacterDraw", 0);
		public void ApplyMotion(uint motion) => Log("ApplyMotion", motion);
		public void UpdateModel(uint target) => Log("UpdateModel", target);
		public void DrawObject(uint model) => Log("DrawObject", 0, model);
		public void BeginOverlay() => Log("BeginOverlay", 0);
		public void EndOverlay() => Log("EndOverlay", 0);
		public void DrawAttachment(uint model, uint character) => Log("DrawAttachment", 0, model, character);
		public void UpdateShadow(uint target, uint first, uint second) => Log("UpdateShadow", target, first, second);
	}

	private static void LoadNpcPlayerCharGlobals(byte[] globals)
	{
		uint Word(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan(offset));
		short Half(int offset) => BinaryPrimitives.ReadInt16LittleEndian(globals.AsSpan(offset));
		for (int k = 0; k < PsoBB.Enemy.NpcPlayerChar.SlotCapacity; k++)
			PsoBB.Enemy.NpcPlayerChar.Slots[k] = Word(4 * k);
		PsoBB.Enemy.NpcPlayerChar.ActiveObject = Word(0x108);
		PsoBB.Enemy.NpcPlayerChar.ColorNode = Half(0x10C);
		for (int k = 0; k < 3; k++)
			PsoBB.Enemy.NpcPlayerChar.HighlightNodes[k] = Half(0x110 + 2 * k);
		PsoBB.Enemy.NpcPlayerChar.NodeCounter = (int)Word(0x124);
		PsoBB.Enemy.NpcPlayerChar.DrawFlags = Word(0x12C);
		PsoBB.Enemy.NpcPlayerChar.SettingsBuffer = Word(0x130);
		PsoBB.Enemy.NpcPlayerChar.MotionLoader = Word(0x134);
		PsoBB.Enemy.NpcPlayerChar.SlotCount = Word(0x138);
		PsoBB.Enemy.NpcPlayerChar.Textures = Word(0x160);
		PsoBB.Enemy.NpcPlayerChar.Data = Word(0x164);
	}

	private static byte[] StoreNpcPlayerCharGlobals(byte[] template)
	{
		byte[] globals = (byte[])template.Clone();
		void Word(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(globals.AsSpan(offset), value);
		void Half(int offset, short value) => BinaryPrimitives.WriteInt16LittleEndian(globals.AsSpan(offset), value);
		for (int k = 0; k < PsoBB.Enemy.NpcPlayerChar.SlotCapacity; k++)
			Word(4 * k, PsoBB.Enemy.NpcPlayerChar.Slots[k]);
		Word(0x108, PsoBB.Enemy.NpcPlayerChar.ActiveObject);
		Half(0x10C, PsoBB.Enemy.NpcPlayerChar.ColorNode);
		for (int k = 0; k < 3; k++)
			Half(0x110 + 2 * k, PsoBB.Enemy.NpcPlayerChar.HighlightNodes[k]);
		Word(0x124, (uint)PsoBB.Enemy.NpcPlayerChar.NodeCounter);
		Word(0x12C, PsoBB.Enemy.NpcPlayerChar.DrawFlags);
		Word(0x130, PsoBB.Enemy.NpcPlayerChar.SettingsBuffer);
		Word(0x134, PsoBB.Enemy.NpcPlayerChar.MotionLoader);
		Word(0x138, PsoBB.Enemy.NpcPlayerChar.SlotCount);
		Word(0x160, PsoBB.Enemy.NpcPlayerChar.Textures);
		Word(0x164, PsoBB.Enemy.NpcPlayerChar.Data);
		return globals;
	}

	private static uint[][] NpcPlayerCharGoldenCalls(JsonElement vector) =>
		vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()).ToArray();

	private static uint[] NpcPlayerCharGoldenWords(JsonElement vector, string name) =>
		vector.GetProperty(name).EnumerateArray().Select(x => x.GetUInt32()).ToArray();

	[Fact]
	public void NpcPlayerCharObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_npc_player_char.json");
		Assert.Equal(27, vectors.Length);
		Dictionary<string, uint> idents = new()
		{
			["DestroyBase"] = 1, ["Free"] = 2, ["PlaySound"] = 3, ["ReleaseTextures"] = 4, ["FreeTextures"] = 5, ["ReleaseData"] = 6,
			["Allocate"] = 7, ["LoadFile"] = 8, ["ConstructMotionLoader"] = 9, ["AllocateMotionBuffer"] = 10, ["GetModelIndex"] = 11,
			["LoadMotionFile"] = 12,
		};
		byte[] saved = StoreNpcPlayerCharGlobals(new byte[0x170]);
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint[] stack = NpcPlayerCharGoldenWords(vector, "stack");
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				LoadNpcPlayerCharGlobals(globals);
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				LoggingNpcPlayerCharHost host = new(idents, address, instance) { Settings = NpcPlayerCharGoldenWords(vector, "settings") };
				foreach (uint allocation in NpcPlayerCharGoldenWords(vector, "allocations"))
					host.Allocations.Enqueue(allocation);
				RegionMemory memory = new RegionMemory().Map(PsoBB.Enemy.NpcPlayerChar.MotionNameTable, Convert.FromHexString(vector.GetProperty("nameTableHex").GetString()!));
				uint? returned = null;
				switch (entry)
				{
					case 0x00605C14: PsoBB.Enemy.NpcPlayerChar.DeletingDestroy(instance, stack[0], host); break;
					case 0x00605C38: PsoBB.Enemy.NpcPlayerChar.Destroy(instance, host); break;
					case 0x00605C88: returned = PsoBB.Enemy.NpcPlayerChar.PlayAmbientSound(address, host); break;
					case 0x00605C9C: PsoBB.Enemy.NpcPlayerChar.Release(host); break;
					case 0x00605B18: returned = PsoBB.Enemy.NpcPlayerChar.LoadShared(host); break;
					case 0x00605950: returned = PsoBB.Enemy.NpcPlayerChar.LoadMotion(instance, address, memory, host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (returned is uint result)
					Assert.Equal(vector.GetProperty("returned").GetUInt32(), result);
				Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
				Assert.Empty(host.Allocations);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(StoreNpcPlayerCharGlobals(globals)).ToLowerInvariant());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			LoadNpcPlayerCharGlobals(saved);
		}
	}

	[Fact]
	public void NpcPlayerCharNodeColor_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_node_color.json");
		Assert.Equal(38, vectors.Length);
		Dictionary<string, uint> idents = new() { ["Translate"] = 1, ["GetColorAnimation"] = 2, ["SetMaterialColor"] = 3 };
		byte[] saved = StoreNpcPlayerCharGlobals(new byte[0x170]);
		int savedDifficulty = PsoBB.Game.MagicDamageCalculator.DifficultyLevel;
		uint savedLighting = PsoBB.Rendering.NinjaMaterialState.LightingModeFlags;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				LoadNpcPlayerCharGlobals(globals);
				PsoBB.Game.MagicDamageCalculator.DifficultyLevel = (int)vector.GetProperty("difficulty").GetUInt32();
				PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = vector.GetProperty("lightingFlags").GetUInt32();
				byte[] table = Convert.FromHexString(vector.GetProperty("tableHex").GetString()!);
				byte[] handlers = new byte[(int)PsoBB.Enemy.NpcPlayerChar.KindCount * 4];
				foreach (JsonProperty handler in vector.GetProperty("handlers").EnumerateObject())
					BinaryPrimitives.WriteUInt32LittleEndian(handlers.AsSpan(4 * int.Parse(handler.Name)), handler.Value.GetUInt32());
				byte[] color = Convert.FromHexString(vector.GetProperty("colorHex").GetString()!);
				RegionMemory memory = new RegionMemory()
					.Map(address, Convert.FromHexString(vector.GetProperty("objectHex").GetString()!))
					.Map(PsoBB.Enemy.NpcPlayerChar.DifficultyRecordTables, table[..0x10])
					.Map(vector.GetProperty("tablesAddress").GetUInt32() + 0x40, table[0x40..])
					.Map(vector.GetProperty("recordsAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("recordHex").GetString()!))
					.Map(vector.GetProperty("animAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("animHex").GetString()!))
					.Map(PsoBB.Enemy.NpcPlayerChar.KindHandlers, handlers);
				LoggingNpcPlayerCharHost host = new(idents) { Settings = [vector.GetProperty("animAddress").GetUInt32(), 0, 0, 0, 0, 0, 0, 0] };
				switch (entry)
				{
					case 0x00605140: PsoBB.Enemy.NpcPlayerChar.ApplyNodeOffset(address, memory, host); break;
					case 0x006051B4: PsoBB.Enemy.NpcPlayerChar.ReadNodeColor(address, color.AsSpan(0, 16), memory, host); break;
					case 0x00605270:
						PsoBB.Enemy.NpcPlayerChar.ApplyNodeColor(vector.GetProperty("colorPointer").GetUInt32() == 0 ? ReadOnlySpan<byte>.Empty : color.AsSpan(0, 16), host);
						break;
					case 0x006050B8: PsoBB.Enemy.NpcPlayerChar.DrawNodeCallback(memory, host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
				Assert.Equal(vector.GetProperty("appliedColors").EnumerateArray().Select(c => c.GetString()!), host.Colors);
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(StoreNpcPlayerCharGlobals(globals)).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("lightingFlagsAfter").GetUInt32(), PsoBB.Rendering.NinjaMaterialState.LightingModeFlags);
				Assert.Equal(vector.GetProperty("colorAfterHex").GetString(), Convert.ToHexString(color).ToLowerInvariant());
				Assert.True(vector.GetProperty("objectUnchanged").GetBoolean());
			}
		}
		finally
		{
			LoadNpcPlayerCharGlobals(saved);
			PsoBB.Game.MagicDamageCalculator.DifficultyLevel = savedDifficulty;
			PsoBB.Rendering.NinjaMaterialState.LightingModeFlags = savedLighting;
		}
	}

	[Fact]
	public void NpcPlayerCharBlendWeights_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_blend_weights.json");
		Assert.Equal(31, vectors.Length);
		float[] savedCorners = (float[])PsoBB.Enemy.NpcPlayerChar.Corners.Clone();
		int[] savedCells = (int[])PsoBB.Enemy.NpcPlayerChar.CellCorners.Clone();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				byte[] corners = Convert.FromHexString(vector.GetProperty("cornersHex").GetString()!);
				for (int k = 0; k < PsoBB.Enemy.NpcPlayerChar.Corners.Length; k++)
					PsoBB.Enemy.NpcPlayerChar.Corners[k] = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(corners.AsSpan(4 * k)));
				byte[] cells = Convert.FromHexString(vector.GetProperty("cellCornersHex").GetString()!);
				for (int k = 0; k < PsoBB.Enemy.NpcPlayerChar.CellCorners.Length; k++)
					PsoBB.Enemy.NpcPlayerChar.CellCorners[k] = BinaryPrimitives.ReadInt32LittleEndian(cells.AsSpan(4 * k));
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				float x = BitConverter.Int32BitsToSingle((int)vector.GetProperty("x").GetUInt32());
				float y = BitConverter.Int32BitsToSingle((int)vector.GetProperty("y").GetUInt32());
				int cell = PsoBB.Enemy.NpcPlayerChar.ComputeBlendWeights(instance, x, y);
				Assert.Equal(vector.GetProperty("returned").GetUInt32(), (uint)cell);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			}
		}
		finally
		{
			savedCorners.CopyTo(PsoBB.Enemy.NpcPlayerChar.Corners, 0);
			savedCells.CopyTo(PsoBB.Enemy.NpcPlayerChar.CellCorners, 0);
		}
	}

	[Fact]
	public void NpcPlayerCharNodeWalk_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_node_walk.json");
		Assert.Equal(22, vectors.Length);
		Dictionary<string, uint> idents = new()
		{
			["PushMatrix"] = 1, ["PopMatrix"] = 2, ["SaveMatrix"] = 3, ["TranslateBy"] = 4, ["RotateBy"] = 5, ["ScaleBy"] = 6,
		};
		uint savedCursor = PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint nodes = vector.GetProperty("nodesAddress").GetUInt32();
				uint nodeCallback = vector.GetProperty("nodeCallback").GetUInt32();
				uint modelCallback = vector.GetProperty("modelCallback").GetUInt32();
				RegionMemory memory = new RegionMemory().Map(nodes, Convert.FromHexString(vector.GetProperty("nodesHex").GetString()!));
				LoggingNpcPlayerCharHost host = new(idents);
				host.CallbackIdents[nodeCallback] = vector.GetProperty("nodeCallbackIdent").GetUInt32();
				host.CallbackIdents[modelCallback] = vector.GetProperty("modelCallbackIdent").GetUInt32();
				PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor = vector.GetProperty("cursor").GetUInt32();
				PsoBB.Enemy.NpcPlayerChar.WalkNodes(nodes, nodeCallback, modelCallback, memory, host);
				Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
				Assert.Equal(vector.GetProperty("cursorAfter").GetUInt32(), PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor);
				Assert.Equal(vector.GetProperty("nodesHex").GetString(), vector.GetProperty("nodesAfterHex").GetString());
			}
		}
		finally
		{
			PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor = savedCursor;
		}
	}

	[Fact]
	public void NpcPlayerCharEffectLayers_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_draw_all.json");
		Assert.Equal(14, vectors.Length);
		Dictionary<string, uint> idents = new()
		{
			["CheckVisible"] = 1, ["GetEffectState"] = 2, ["GetEffect"] = 3, ["BeginEffectPass"] = 4, ["ApplyKindMotion"] = 5,
			["DrawLayer"] = 6, ["ResetRenderState"] = 7, ["FinishEffectPass"] = 8,
		};
		uint[] savedSlots = (uint[])PsoBB.Enemy.NpcPlayerChar.Slots.Clone();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint[] slots = NpcPlayerCharGoldenWords(vector, "slots");
				slots.CopyTo(PsoBB.Enemy.NpcPlayerChar.Slots, 0);
				byte[] render = Convert.FromHexString(vector.GetProperty("renderHex").GetString()!);
				byte[] savedRender = Convert.FromHexString(vector.GetProperty("savedHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(0x00AF0340, render).Map(0x00AAB500, savedRender);
				foreach (JsonProperty entry in vector.GetProperty("objects").EnumerateObject())
					memory.Map(slots[int.Parse(entry.Name)], Convert.FromHexString(entry.Value.GetString()!));
				LoggingNpcPlayerCharHost host = new(idents) { Memory = memory };
				PsoBB.Enemy.NpcPlayerChar.DrawEffectLayers(memory, host);
				Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
				Assert.Equal(vector.GetProperty("renderAfterHex").GetString(), Convert.ToHexString(render).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("savedAfterHex").GetString(), Convert.ToHexString(savedRender).ToLowerInvariant());
				Assert.True(vector.GetProperty("objectsUnchanged").GetBoolean());
			}
		}
		finally
		{
			savedSlots.CopyTo(PsoBB.Enemy.NpcPlayerChar.Slots, 0);
		}
	}

	[Fact]
	public void NpcPlayerCharSetup_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_setup.json");
		Assert.Equal(14, vectors.Length);
		Dictionary<string, uint> idents = new()
		{
			["GetNpcRecord"] = 1, ["GetRecordExtra"] = 2, ["GetSpawnFlag"] = 3, ["GetKindClass"] = 4, ["PushMatrix"] = 5,
			["TranslateMatrix"] = 6, ["RotateMatrixY"] = 7, ["UpdateBodyModel"] = 8, ["PopMatrix"] = 9,
		};
		byte[] saved = StoreNpcPlayerCharGlobals(new byte[0x170]);
		uint savedTypeName = PsoBB.Enemy.NpcPlayerChar.TypeName;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				uint spawn = vector.GetProperty("spawnAddress").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				LoadNpcPlayerCharGlobals(globals);
				PsoBB.Enemy.NpcPlayerChar.TypeName = vector.GetProperty("typeName").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory()
					.Map(spawn, Convert.FromHexString(vector.GetProperty("spawnHex").GetString()!))
					.Map(vector.GetProperty("recordAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("recordHex").GetString()!));
				LoggingNpcPlayerCharHost host = new(idents, address, instance) { Settings = [.. NpcPlayerCharGoldenWords(vector, "settings"), 0, 0, 0, 0] };
				PsoBB.Enemy.NpcPlayerChar.Setup(instance, address, spawn, memory, host);
				Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(StoreNpcPlayerCharGlobals(globals)).ToLowerInvariant());
			}
		}
		finally
		{
			LoadNpcPlayerCharGlobals(saved);
			PsoBB.Enemy.NpcPlayerChar.TypeName = savedTypeName;
		}
	}

	[Fact]
	public void NpcPlayerCharMotionSlots_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_motion_slots.json");
		Assert.Equal(9, vectors.Length);
		Dictionary<string, uint> idents = new() { ["Allocate"] = 1, ["GetModelIndex"] = 2, ["GetLoaderModel"] = 3 };
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			Assert.Equal(PsoBB.Enemy.NpcPlayerChar.EmptyEntryValue, vector.GetProperty("emptyValue").GetUInt32());
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] heap = Convert.FromHexString(vector.GetProperty("heapHex").GetString()!);
			RegionMemory memory = new RegionMemory()
				.Map(vector.GetProperty("heapAddress").GetUInt32(), heap)
				.Map(vector.GetProperty("rowsAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("rowsHex").GetString()!))
				.Map(vector.GetProperty("flagsAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("flagsHex").GetString()!))
				.Map(vector.GetProperty("characterAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("characterHex").GetString()!));
			LoggingNpcPlayerCharHost host = new(idents, address, instance) { Settings = [0, vector.GetProperty("modelIndex").GetUInt32(), 0, 0, 0, 0, 0, 0] };
			foreach (uint allocation in NpcPlayerCharGoldenWords(vector, "allocations"))
				host.Allocations.Enqueue(allocation);
			int returned = PsoBB.Enemy.NpcPlayerChar.SetupMotionSlots(instance, memory, host);
			Assert.Equal(vector.GetProperty("returned").GetUInt32(), (uint)returned);
			Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("heapAfterHex").GetString(), Convert.ToHexString(heap).ToLowerInvariant());
		}
	}

	[Fact]
	public void NpcPlayerCharDrawLayer_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_draw_layer.json");
		Assert.Equal(13, vectors.Length);
		Dictionary<string, uint> idents = new()
		{
			["PushMatrix"] = 1, ["PopMatrix"] = 2, ["SaveMatrix"] = 3, ["TranslateBy"] = 4, ["RotateBy"] = 5, ["ScaleBy"] = 6,
			["SetTextureList"] = 9, ["PushMatrixFrom"] = 10, ["BeginModelDraw"] = 11, ["SetModelAlpha"] = 12, ["SetMotionBlend"] = 13,
			["ResetRenderState"] = 14, ["EndMotionBlend"] = 15, ["FinishModelDraw"] = 16, ["EndModelDraw"] = 17,
		};
		byte[] saved = StoreNpcPlayerCharGlobals(new byte[0x170]);
		uint savedCursor = PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				LoadNpcPlayerCharGlobals(globals);
				PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor = vector.GetProperty("cursor").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				RegionMemory memory = new RegionMemory()
					.Map(address, instance)
					.Map(vector.GetProperty("motionAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("motionHex").GetString()!))
					.Map(vector.GetProperty("recordAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("recordHex").GetString()!))
					.Map(vector.GetProperty("nodesAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("nodesHex").GetString()!));
				LoggingNpcPlayerCharHost host = new(idents);
				host.CallbackIdents[PsoBB.Enemy.NpcPlayerChar.NodeCallbackFunction] = 7;
				host.CallbackIdents[PsoBB.Enemy.NpcPlayerChar.ModelDrawer] = 8;
				PsoBB.Enemy.NpcPlayerChar.DrawLayer(address, vector.GetProperty("motion").GetUInt32(), (int)vector.GetProperty("variant").GetUInt32(),
					(int)vector.GetProperty("layer").GetUInt32(), memory, host);
				Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(StoreNpcPlayerCharGlobals(globals)).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("cursorAfter").GetUInt32(), PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor);
			}
		}
		finally
		{
			LoadNpcPlayerCharGlobals(saved);
			PsoBB.Enemy.NpcPlayerChar.MatrixSaveCursor = savedCursor;
		}
	}

	[Fact]
	public void NpcPlayerCharDraw_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_draw.json");
		Assert.Equal(19, vectors.Length);
		Dictionary<string, uint> idents = new()
		{
			["CheckVisible"] = 1, ["PushViewMatrix"] = 2, ["BeginCharacterDraw"] = 3, ["PushMatrix"] = 4, ["TranslateMatrix"] = 5,
			["RotateMatrixY"] = 6, ["ApplyMotion"] = 7, ["UpdateModel"] = 8, ["PushMatrixFrom"] = 9, ["DrawObject"] = 10,
			["PopMatrix"] = 11, ["BeginOverlay"] = 12, ["EndOverlay"] = 13, ["DrawAttachment"] = 14, ["GetEffectState"] = 15,
			["GetEffect"] = 16, ["BeginEffectPass"] = 17, ["ApplyKindMotion"] = 18, ["DrawLayer"] = 19, ["ResetRenderState"] = 20,
			["FinishEffectPass"] = 21, ["EndCharacterDraw"] = 22, ["UpdateShadow"] = 23, ["PopViewMatrix"] = 24,
		};
		foreach (JsonElement vector in vectors)
		{
			Assert.True(vector.GetProperty("tableUnchanged").GetBoolean());
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] table = new byte[PsoBB.Enemy.NpcPlayerChar.MotionTableSize];
			foreach (JsonProperty entry in vector.GetProperty("entries").EnumerateObject())
				Convert.FromHexString(entry.Value.GetString()!).CopyTo(table, int.Parse(entry.Name, System.Globalization.CultureInfo.InvariantCulture) * (int)PsoBB.Enemy.NpcPlayerChar.MotionEntrySize);
			byte[] model = Convert.FromHexString(vector.GetProperty("modelHex").GetString()!);
			byte[] render = Convert.FromHexString(vector.GetProperty("renderHex").GetString()!);
			byte[] savedRender = Convert.FromHexString(vector.GetProperty("savedHex").GetString()!);
			RegionMemory memory = new RegionMemory()
				.Map(address, instance)
				.Map(vector.GetProperty("tableAddress").GetUInt32(), table)
				.Map(vector.GetProperty("characterAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("characterHex").GetString()!))
				.Map(vector.GetProperty("modelAddress").GetUInt32(), model)
				.Map(vector.GetProperty("listsAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("listsHex").GetString()!))
				.Map(0x00AF0340, render)
				.Map(0x00AAB500, savedRender);
			LoggingNpcPlayerCharHost host = new(idents) { Memory = memory };
			PsoBB.Enemy.NpcPlayerChar.Draw(address, memory, host);
			Assert.Equal(NpcPlayerCharGoldenCalls(vector), host.Calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("modelAfterHex").GetString(), Convert.ToHexString(model).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("renderAfterHex").GetString(), Convert.ToHexString(render).ToLowerInvariant());
			Assert.Equal(vector.GetProperty("savedAfterHex").GetString(), Convert.ToHexString(savedRender).ToLowerInvariant());
		}
	}

	[Fact]
	public void NpcPlayerCharBlendVertices_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006041DC_blend_vertices.json");
		Assert.Equal(16, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			Assert.True(vector.GetProperty("othersUnchanged").GetBoolean());
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			RegionMemory memory = new RegionMemory()
				.Map(address, Convert.FromHexString(vector.GetProperty("objectHex").GetString()!))
				.Map(vector.GetProperty("chainAddress").GetUInt32(), Convert.FromHexString(vector.GetProperty("chainHex").GetString()!));
			byte[]? target = null;
			foreach (JsonElement stream in vector.GetProperty("streams").EnumerateArray())
			{
				byte[] data = Convert.FromHexString(stream.GetProperty("hex").GetString()!);
				target ??= data;
				memory.Map(stream.GetProperty("address").GetUInt32(), data);
			}

			Assert.Equal((int)vector.GetProperty("returned").GetUInt32(), PsoBB.Enemy.NpcPlayerChar.BlendVertices(address, memory));
			Assert.Equal(vector.GetProperty("targetAfterHex").GetString(), Convert.ToHexString(target!).ToLowerInvariant());
		}
	}

	private sealed class FLoggingCapsuleHost(List<uint[]> calls) : ICapsuleMapObjectHost, PsoBB.Enemy.INpcBodyModelHost
	{
		public uint Allocation { get; init; }
		public int SessionKind { get; init; }
		public uint LoaderModel { get; init; }
		public uint LoaderTextures { get; init; }
		public uint FindResult { get; init; }
		public int InView { get; init; }
		public Queue<uint> RandomValues { get; init; } = new();
		private void Log(uint ident, uint ecx = 0, uint a = 0, uint b = 0, uint c = 0, uint d = 0, uint e = 0) => calls.Add([ident, ecx, a, b, c, d, e, 0]);
		public uint Allocate(int size) { Log(1, 0, unchecked((uint)size)); return Allocation; }
		public void LoadModel(uint model, int mode, uint descriptor, int argument3, int argument4, int argument5) =>
			Log(2, model, unchecked((uint)mode), descriptor, unchecked((uint)argument3), unchecked((uint)argument4), unchecked((uint)argument5));
		public void DestroyModel(uint model, int flags) => Log(3, model, unchecked((uint)flags));
		public void Free(uint instance) => Log(4, 0, instance);
		public void ReleaseColliders(uint instance) => Log(5, instance);
		public void UnregisterEntity(uint instance) => Log(6, 0, instance);
		public void DestroyObjectBase(uint instance) => Log(7, instance);
		public void DestroyCapsuleBase(uint instance) => Log(8, instance);
		public void ConstructCapsuleBase(uint instance, uint argument) => Log(9, instance, argument);
		public void ApplySetData(uint instance, uint argument) => Log(10, instance, argument);
		public void InitializeColliders(uint instance, uint table, int count) => Log(11, instance, table, unchecked((uint)count));
		public void SetDisplay(uint instance, int first, int second) => Log(12, instance, unchecked((uint)first), unchecked((uint)second));
		public void TransformColliders(uint instance) => Log(13, 0, instance);
		public void RegisterEntity(uint instance) => Log(14, instance);
		public void FinishCapsuleConstruction(uint instance) => Log(15, instance);
		public int GetMultiplayerSessionKind() { Log(16); return SessionKind; }
		public uint GetLoaderModel(uint loader, int index) { Log(17, loader, unchecked((uint)index)); return LoaderModel; }
		public uint GetLoaderTextures(uint loader, int index) { Log(18, loader, unchecked((uint)index)); return LoaderTextures; }
		public void PrepareLoader(uint loader) => Log(19, loader);
		public uint FindModelNode(uint model, int index) { Log(20, 0, model, unchecked((uint)index)); return FindResult; }
		public void PushMatrix() => Log(21);
		public void Translate(uint vector) => Log(22, vector);
		public void RotateY(uint matrix, uint angle) => Log(23, matrix, angle);
		public void BindTextures(uint list) => Log(24, list);
		public void DrawModel(uint model) => Log(25, 0, model);
		public void DisableFog() => Log(26);
		public void RestoreFog() => Log(27);
		public void PopMatrix() => Log(28);
		public void Scale(uint matrix, uint x, uint y, uint z) => Log(29, matrix, x, y, z);
		public void TranslateComponents(uint matrix, uint x, uint y, uint z) => Log(30, matrix, x, y, z);
		public void BeginMeshDraw() => Log(31);
		public void EndMeshDraw() => Log(32);
		public void DrawMesh(uint mesh) => Log(33, mesh);
		public void DrawMeshNode(uint node) => Log(34, node);
		public void DrawChunkModel(uint model) => Log(35, model);
		public void BeginMotion() => Log(36);
		public void EndMotion() => Log(37);
		public int Random() { Log(38); return unchecked((int)RandomValues.Dequeue()); }
		public int IsInView(uint instance, uint first, uint second) { Log(39, instance, first, second); return InView; }
		public void MotionSlot2(uint motion, int first, int second) => Log(40, motion, unchecked((uint)first), unchecked((uint)second));
		public void MotionSlot3(uint motion, int argument) => Log(41, motion, unchecked((uint)argument));
		public void MotionSlot4(uint motion) => Log(42, motion);
	}

	// Order of the fixtures' globalsBefore/globalsAfter: 0xA8EA78, 0xA8EA98, 0xA8EAA4, 0xA8EAB0, 0xA8EAB4, 0xA8EAC0, 0xA8EACC.
	private static uint[] FCapsuleGlobals() =>
	[
		Boss4MapObject.Model, CakeyaObject.Model, CapsuleObject.Model, InfoCapsuleObject.HiddenNodeFlags,
		InfoCapsuleObject.Loader, CapMotoObject.Motion, CapMotoObject.LastClock,
	];

	private static void FSetCapsuleGlobals(uint[] values)
	{
		Boss4MapObject.Model = values[0];
		CakeyaObject.Model = values[1];
		CapsuleObject.Model = values[2];
		InfoCapsuleObject.HiddenNodeFlags = values[3];
		InfoCapsuleObject.Loader = values[4];
		CapMotoObject.Motion = values[5];
		CapMotoObject.LastClock = values[6];
	}

	private static uint[] FUInts(JsonElement vector, string name) => vector.GetProperty(name).EnumerateArray().Select(x => x.GetUInt32()).ToArray();

	private static IEnumerable<uint[]> FCalls(JsonElement vector) =>
		vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray());

	[Fact]
	public void CapsuleModelFactories_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00614CC8_capsule_models.json");
		Assert.Equal(23, vectors.Length);
		uint[] saved = FCapsuleGlobals();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint U(string name) => vector.GetProperty(name).GetUInt32();
				FSetCapsuleGlobals(FUInts(vector, "globalsBefore"));
				List<uint[]> calls = [];
				FLoggingCapsuleHost host = new(calls) { Allocation = U("allocation"), LoaderModel = U("loaderModel"), FindResult = U("findResult") };
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x00614CC8:
						Assert.Equal(U("returned"), Boss4MapObject.CreateModel(host));
						break;
					case 0x00615148:
						Assert.Equal(U("returned"), CakeyaObject.CreateModel(host));
						break;
					case 0x006154BC:
						Assert.Equal(U("returned"), CapsuleObject.CreateModel(host));
						break;
					case 0x0061586C:
						Assert.Equal(U("returned"), InfoCapsuleObject.CreateLoader(host, host));
						break;
					case 0x00614F94:
						CakeyaObject.ReleaseModel(host);
						break;
					case 0x0061530C:
						CapsuleObject.ReleaseModel(host);
						break;
					case 0x006156C0:
						InfoCapsuleObject.ReleaseLoader(host);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(FCalls(vector), calls);
				Assert.Equal(FUInts(vector, "globalsAfter"), FCapsuleGlobals());
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			FSetCapsuleGlobals(saved);
		}
	}

	[Fact]
	public void CapsuleObjectDestructors_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00614CC8_capsule_destructors.json");
		Assert.Equal(20, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(address, instance);
			uint[] stack = FUInts(vector, "stack");
			List<uint[]> calls = [];
			FLoggingCapsuleHost host = new(calls);
			int entry = vector.GetProperty("entry").GetInt32();
			switch (entry)
			{
				case 0x00614D70: CakeyaObject.Destroy(address, memory, host); break;
				case 0x006151F0: CapsuleObject.Destroy(address, memory, host); break;
				case 0x00615564: InfoCapsuleObject.Destroy(address, memory, host); break;
				case 0x00615948: CapMotoObject.Destroy(address, memory, host); break;
				case 0x00614D4C: CakeyaObject.DeletingDestroy(address, stack[0], memory, host); break;
				case 0x006151CC: CapsuleObject.DeletingDestroy(address, stack[0], memory, host); break;
				case 0x00615540: InfoCapsuleObject.DeletingDestroy(address, stack[0], memory, host); break;
				case 0x00615924: CapMotoObject.DeletingDestroy(address, stack[0], memory, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
			}
			Assert.Equal(FCalls(vector), calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
		}
	}

	[Fact]
	public void CapsuleObjectConstructors_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00614CC8_capsule_constructors.json");
		Assert.Equal(14, vectors.Length);
		uint[] saved = FCapsuleGlobals();
		int savedLobby = PsoBB.Net.GamePacketHandlers.LobbyMenuUseDeclaredCount;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint U(string name) => vector.GetProperty(name).GetUInt32();
				byte[] Hex(string name) => Convert.FromHexString(vector.GetProperty(name).GetString()!);
				uint address = U("objectAddress");
				byte[] instance = Hex("objectHex");
				byte[] loader = Hex("loaderHex");
				byte[] parts = Hex("partsHex");
				RegionMemory memory = new RegionMemory().Map(address, instance).Map(U("loader"), loader).Map(U("parts"), parts)
					.Map(CapsuleObject.TypeWordGlobal, BitConverter.GetBytes(U("capsuleTypeWord")))
					.Map(InfoCapsuleObject.TypeWordGlobal, BitConverter.GetBytes(U("infoCapsuleTypeWord")));
				CapsuleObject.Model = U("loader");
				InfoCapsuleObject.Loader = U("loader");
				PsoBB.Net.GamePacketHandlers.LobbyMenuUseDeclaredCount = unchecked((int)U("lobbyFlag"));
				uint[] stack = FUInts(vector, "stack");
				List<uint[]> calls = [];
				FLoggingCapsuleHost host = new(calls)
				{
					SessionKind = unchecked((int)U("sessionKind")), LoaderModel = U("loaderModel"), LoaderTextures = U("loaderTextures"),
				};
				int entry = vector.GetProperty("entry").GetInt32();
				uint returned = entry switch
				{
					0x006153A8 => CapsuleObject.Construct(address, stack[0], stack[1], memory, host),
					0x0061575C => InfoCapsuleObject.Construct(address, stack[0], stack[1], memory, host),
					_ => throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}."),
				};
				Assert.Equal(U("returned"), returned);
				Assert.Equal(FCalls(vector), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("loaderHex").GetString(), Convert.ToHexString(loader).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("partsHex").GetString(), Convert.ToHexString(parts).ToLowerInvariant());
				Assert.True(vector.GetProperty("inputsUnchanged").GetBoolean());
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			}
		}
		finally
		{
			FSetCapsuleGlobals(saved);
			PsoBB.Net.GamePacketHandlers.LobbyMenuUseDeclaredCount = savedLobby;
		}
	}

	[Fact]
	public void CapsuleObjectDrawSteps_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00614CC8_capsule_renders.json");
		Assert.Equal(32, vectors.Length);
		uint[] saved = FCapsuleGlobals();
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint U(string name) => vector.GetProperty(name).GetUInt32();
				uint address = U("objectAddress");
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] nodes = Convert.FromHexString(vector.GetProperty("nodesHex").GetString()!);
				byte[] flags = BitConverter.GetBytes(U("flags"));
				RegionMemory memory = new RegionMemory().Map(address, instance).Map(U("nodes"), nodes).Map(U("flagsAddress"), flags)
					.Map(CapMotoObject.ClockAddress, BitConverter.GetBytes(U("clock")));
				FSetCapsuleGlobals(FUInts(vector, "globalsBefore"));
				List<uint[]> calls = [];
				FLoggingCapsuleHost host = new(calls) { InView = unchecked((int)U("inView")) };
				int entry = vector.GetProperty("entry").GetInt32();
				switch (entry)
				{
					case 0x00614DD8: CakeyaObject.Draw(address, memory, host); break;
					case 0x00615258: CapsuleObject.Draw(address, memory, host); break;
					case 0x006155CC: InfoCapsuleObject.Draw(address, memory, host); break;
					case 0x006159B0: CapMotoObject.Draw(address, memory, host); break;
					case 0x006156AC: InfoCapsuleObject.AdvanceAngle(address, memory); break;
					case 0x00615A2C: CapMotoObject.SyncMotion(memory, host); break;
					default: throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(FCalls(vector), calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("nodesHex").GetString(), Convert.ToHexString(nodes).ToLowerInvariant());
				Assert.True(vector.GetProperty("nodesUnchanged").GetBoolean());
				Assert.Equal(U("flagsAfter"), BitConverter.ToUInt32(flags));
				Assert.Equal(FUInts(vector, "globalsAfter"), FCapsuleGlobals());
				Assert.True(vector.GetProperty("otherGlobalsUnchanged").GetBoolean());
			}
		}
		finally
		{
			FSetCapsuleGlobals(saved);
		}
	}

	[Fact]
	public void CakeyaBlinkUpdate_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00614CC8_cakeya_update.json");
		Assert.Equal(20, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(address, instance);
			List<uint[]> calls = [];
			FLoggingCapsuleHost host = new(calls) { RandomValues = new Queue<uint>(FUInts(vector, "random")) };
			CakeyaObject.Update(address, memory, host);
			Assert.Equal(FCalls(vector), calls);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
		}
	}

	private sealed class DLoggingMotionMapObjectHost(JsonElement vector, uint objectAddress) : IMotionMapObjectHost, ITaskObjectB252E0Host
	{
		public List<uint[]> Calls { get; } = [];
		private void Log(uint ident, uint ecx, params uint[] args)
		{
			uint[] call = new uint[8];
			call[0] = ident;
			call[1] = ecx;
			args.CopyTo(call, 2);
			Calls.Add(call);
		}
		private uint Config(int index)
		{
			JsonElement config = vector.TryGetProperty("config", out JsonElement c) ? c : default;
			return config.ValueKind == JsonValueKind.Array && index < config.GetArrayLength() ? config[index].GetUInt32() : 0;
		}
		public void ConstructBase(byte[] instance, uint argument) => Log(1, objectAddress, argument);
		public void DestroyBase(byte[] instance) => Log(2, objectAddress);
		public void Free(byte[] instance) => Log(3, 0, objectAddress);
		public float GetCollisionRadius(byte[] instance, int index) { Log(4, objectAddress, (uint)index); return BitConverter.Int32BitsToSingle(unchecked((int)Config(0))); }
		public void PushMatrix() => Log(5, 0);
		public void TranslateMatrix(byte[] instance, int vectorOffset) => Log(6, objectAddress + (uint)vectorOffset);
		public void RotateMatrixY(uint matrix, uint angle) => Log(7, matrix, angle);
		public void BindTextures(uint textures) => Log(8, textures);
		public void DrawMotionModel(uint model, uint motion, uint frame) => Log(9, 0, model, motion, frame);
		public void DrawModel(uint model) => Log(10, 0, model);
		public void PopMatrix() => Log(11, 0);
		public int CheckPause() { Log(12, 0); return unchecked((int)Config(1)); }
		public void UnregisterFieldEntity(byte[] instance) => Log(13, 0, objectAddress);
		public void ReleaseColliders(byte[] instance) => Log(14, objectAddress);
		public void EndOverlay() => Log(15, 0);
		public void BeginOverlay() => Log(16, 0);
		public void DrawSkinnedModel(uint model) => Log(17, model);
		public void DrawAnimatedModel(uint model, uint motion, uint frame) => Log(18, model, motion, frame);
		public void Hide(byte[] instance, int first, int second) => Log(19, objectAddress, (uint)first, (uint)second);
		public uint GetArchiveModel(uint archive, int index) { Log(20, archive, (uint)index); return Config(2); }
		public uint GetArchiveTextures(uint archive, int index) { Log(21, archive, (uint)index); return Config(3); }
		public uint GetArchiveMotion(uint archive, int index) { Log(22, archive, (uint)index); return Config(4); }
		public void ApplySpawn(byte[] instance, uint spawn) => Log(23, objectAddress, spawn);
		public void InitializeColliders(byte[] instance, uint table, int count) => Log(24, objectAddress, table, (uint)count);
		public void UpdateColliders(byte[] instance) => Log(25, 0, objectAddress);
		public void RegisterFieldEntity(byte[] instance) => Log(26, objectAddress);
		public void DeleteArchive(uint archive, int flags) => Log(27, archive, (uint)flags);
		public uint Allocate(int size) { Log(28, 0, (uint)size); return Config(5); }
		public void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4) =>
			Log(29, archive, (uint)kind, descriptor, (uint)arg2, (uint)arg3, (uint)arg4);
		public void FreeBuffer(uint buffer) => Log(30, 0, buffer);
		public void DestroyTaskBase(byte[] instance) => Log(31, objectAddress);
		public void DestroyB25338(byte[] instance) => Log(32, objectAddress);
		public uint CheckDrawRange(byte[] instance, uint halfRange, uint range, uint height) { Log(33, objectAddress, halfRange, range, height); return Config(6); }
		public uint CheckDraw(byte[] instance, uint first, uint second) { Log(34, objectAddress, first, second); return Config(7); }
	}

	private static void DAssertCalls(JsonElement vector, DLoggingMotionMapObjectHost host) =>
		Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);

	private static float DGlobalSingle(byte[] globals, int offset) => BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(globals.AsSpan(offset)));

	private static int DSingleBits(float value) => BitConverter.SingleToInt32Bits(value);

	[Fact]
	public void MotionMapObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006131D0_motion_object.json");
		Assert.Equal(81, vectors.Length);
		float savedP1 = MotionMapObject.Parameter1, savedP2 = MotionMapObject.Parameter2, savedP3 = MotionMapObject.Parameter3;
		int savedCount = PsoBB.Player.FieldEntityRegistry.NpcCount;
		int savedArea = PsoBB.Scene.MapEventStateRegistry.CurrentAreaId;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] globalsAfter = Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!);
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				float[] m = vector.GetProperty("matrix").EnumerateArray().Select(x => BitConverter.Int32BitsToSingle(unchecked((int)x.GetUInt32()))).ToArray();
				var view = new PsoBB.Mathematics.Matrix4x4(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);
				MotionMapObject.Parameter1 = DGlobalSingle(globals, 0x08);
				MotionMapObject.Parameter2 = DGlobalSingle(globals, 0x0C);
				MotionMapObject.Parameter3 = DGlobalSingle(globals, 0x10);
				var host = new DLoggingMotionMapObjectHost(vector, address);
				uint returned = vector.GetProperty("returned").GetUInt32();
				float StackSingle(int index) => BitConverter.Int32BitsToSingle(unchecked((int)stack[index]));
				switch (entry)
				{
					case 0x006131D0: MotionMapObject.DeletingDestroy(instance, stack[0], host); break;
					case 0x006131F4: MotionMapObject.Destroy(instance, host); break;
					case 0x006132E4: MotionMapObject.Construct(instance, stack[0], host); Assert.Equal(address, returned); break;
					case 0x00613244: Assert.Equal(returned, (uint)MotionMapObject.IsInView(instance, StackSingle(0), view, host)); break;
					case 0x006132AC: Assert.Equal(returned, (uint)MotionMapObject.JustPassedFrame(instance, StackSingle(0))); break;
					case 0x0061334C: MotionMapObject.Draw(instance, view, host); break;
					case 0x0061345C: MotionMapObject.Update(instance, host); break;
					case 0x0061347C: MotionMapObject.AdvanceFrame(instance); break;
					case 0x006134A8: MotionMapObject.InitializeParameters(); break;
					case 0x006134C8:
					{
						var entities = new byte[]?[16];
						int k = 0;
						foreach (JsonElement e in vector.GetProperty("entities").EnumerateArray())
						{
							entities[k++] = e.ValueKind == JsonValueKind.Null ? null : Convert.FromHexString(e.GetString()!);
						}
						PsoBB.Player.FieldEntityRegistry.NpcCount = vector.GetProperty("npcCount").GetInt32();
						PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = vector.GetProperty("area").GetInt32();
						Assert.Equal(returned, (uint)MotionMapObject.IsPlayerNear(instance, StackSingle(0), entities));
						break;
					}
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
				DAssertCalls(vector, host);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(DSingleBits(DGlobalSingle(globalsAfter, 0x08)), DSingleBits(MotionMapObject.Parameter1));
				Assert.Equal(DSingleBits(DGlobalSingle(globalsAfter, 0x0C)), DSingleBits(MotionMapObject.Parameter2));
				Assert.Equal(DSingleBits(DGlobalSingle(globalsAfter, 0x10)), DSingleBits(MotionMapObject.Parameter3));
			}
		}
		finally
		{
			MotionMapObject.Parameter1 = savedP1;
			MotionMapObject.Parameter2 = savedP2;
			MotionMapObject.Parameter3 = savedP3;
			PsoBB.Player.FieldEntityRegistry.NpcCount = savedCount;
			PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = savedArea;
		}
	}

	[Fact]
	public void BindObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006131D0_bind_object.json");
		Assert.Equal(43, vectors.Length);
		float savedP1 = BindObject.Parameter1, savedP2 = BindObject.Parameter2, savedP3 = BindObject.Parameter3;
		uint savedArchive = BindObject.Archive, savedType = BindObject.TypeName, savedParent = MapObjectGlobals.FieldObjectParent;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint address = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				byte[] globalsAfter = Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!);
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
				BindObject.Parameter1 = DGlobalSingle(globals, 0x14);
				BindObject.Parameter2 = DGlobalSingle(globals, 0x18);
				BindObject.Parameter3 = DGlobalSingle(globals, 0x1C);
				BindObject.Archive = BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan(0x20));
				BindObject.TypeName = vector.GetProperty("typeWord").GetUInt32();
				MapObjectGlobals.FieldObjectParent = vector.GetProperty("parent").GetUInt32();
				var host = new DLoggingMotionMapObjectHost(vector, address);
				uint returned = vector.GetProperty("returned").GetUInt32();
				switch (entry)
				{
					case 0x00613538: BindObject.DeletingDestroy(instance, stack[0], host); break;
					case 0x0061355C: BindObject.Destroy(instance, host); break;
					case 0x006135C4: BindObject.Draw(instance, host); break;
					case 0x00613644:
					{
						var memory = new RegionMemory();
						uint holder = vector.GetProperty("holder").GetUInt32();
						byte[] holderBytes = Convert.FromHexString(vector.GetProperty("holderHex").GetString()!);
						byte[] holderCell = new byte[4];
						BinaryPrimitives.WriteUInt32LittleEndian(holderCell, holder);
						memory.Map(0x00A95AA8, holderCell);
						if (holder != 0)
						{
							memory.Map(holder, holderBytes);
							memory.Map(BinaryPrimitives.ReadUInt32LittleEndian(holderBytes.AsSpan(0x2C)), Convert.FromHexString(vector.GetProperty("registersHex").GetString()!));
						}
						BindObject.Update(instance, memory, host);
						break;
					}
					case 0x00613694: BindObject.AdvanceFrame(instance); break;
					case 0x006136C0: BindObject.ReleaseArchive(host); break;
					case 0x00613758:
					{
						var memory = new RegionMemory().Map(vector.GetProperty("motion").GetUInt32(), Convert.FromHexString(vector.GetProperty("motionHex").GetString()!));
						BindObject.Construct(instance, stack[0], memory, host);
						Assert.Equal(address, returned);
						break;
					}
					case 0x006138C0: BindObject.InitializeParameters(); break;
					case 0x006138E0: Assert.Equal(returned, BindObject.LoadArchive(host)); break;
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
				DAssertCalls(vector, host);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(DSingleBits(DGlobalSingle(globalsAfter, 0x14)), DSingleBits(BindObject.Parameter1));
				Assert.Equal(DSingleBits(DGlobalSingle(globalsAfter, 0x18)), DSingleBits(BindObject.Parameter2));
				Assert.Equal(DSingleBits(DGlobalSingle(globalsAfter, 0x1C)), DSingleBits(BindObject.Parameter3));
				Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(globalsAfter.AsSpan(0x20)), BindObject.Archive);
			}
		}
		finally
		{
			BindObject.Parameter1 = savedP1;
			BindObject.Parameter2 = savedP2;
			BindObject.Parameter3 = savedP3;
			BindObject.Archive = savedArchive;
			BindObject.TypeName = savedType;
			MapObjectGlobals.FieldObjectParent = savedParent;
		}
	}

	[Fact]
	public void TaskObjectB252E0Destructors_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006131D0_task_objects.json");
		Assert.Equal(17, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint entry = vector.GetProperty("entry").GetUInt32();
			uint address = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(x => x.GetUInt32()).ToArray();
			var host = new DLoggingMotionMapObjectHost(vector, address);
			switch (entry)
			{
				case 0x00613A28: TaskObjectB252E0.Destroy(instance, host); break;
				case 0x00613964: TaskObjectB252E0.DeletingDestroy(instance, stack[0], host); break;
				case 0x006139AC: TaskObjectB2530C.Destroy(instance, host); break;
				case 0x00613988: TaskObjectB2530C.DeletingDestroy(instance, stack[0], host); break;
				case 0x00613A78: TaskObjectB25338.DeletingDestroy(instance, stack[0], host.DestroyB25338, host); break;
				default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
			}
			Assert.True(vector.GetProperty("exceptionListRestored").GetBoolean());
			DAssertCalls(vector, host);
			Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
		}
	}

	private sealed class ELoggingDarkFalzHost(uint objectAddress, uint visible, uint[] output) : PsoBB.Game.IDarkFalzSceneryHost
	{
		private uint _allocation = 0x40160000;
		public List<string> Calls { get; } = [];
		private void Log(uint ident, uint ecx = 0, uint edx = 0, params uint[] args)
		{
			uint[] call = new uint[8];
			call[0] = ident;
			call[1] = ecx;
			call[2] = edx;
			args.CopyTo(call, 3);
			Calls.Add(string.Join(",", call));
		}
		private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
		public void ConstructTaskBase(byte[] instance, uint parent) => Log(1, objectAddress, 0, parent);
		public void DestroyBase(byte[] instance) => Log(2, objectAddress);
		public void Free(byte[] instance) => Log(3, 0, 0, objectAddress);
		public void FreeMemory(uint block) => Log(4, 0, 0, block);
		public void DeleteArchive(uint archive, int flags) => Log(5, archive, 0, (uint)flags);
		public void ApplySpawn(byte[] instance, uint spawn) => Log(6, objectAddress, 0, spawn);
		public uint GetLoaderModel(uint loader, int index) { Log(7, loader, 0, (uint)index); return unchecked(0x40170000u + ((uint)index << 6)); }
		public uint GetLoaderTextures(uint loader, int index) { Log(8, loader, 0, (uint)index); return unchecked(0x40172000u + ((uint)index << 4)); }
		public uint Allocate(int size) { Log(9, 0, 0, (uint)size); uint block = _allocation; _allocation += 0x100; return block; }
		public uint CheckDraw(byte[] instance, uint first, uint second) { Log(10, objectAddress, 0, first, second); return visible; }
		public void PushMatrixCopy() => Log(11);
		public void TranslateByVector(ReadOnlySpan<byte> vector) =>
			Log(12, 0, 0, BinaryPrimitives.ReadUInt32LittleEndian(vector), BinaryPrimitives.ReadUInt32LittleEndian(vector[4..]), BinaryPrimitives.ReadUInt32LittleEndian(vector[8..]));
		public void BindTextures(uint textures) => Log(13, textures);
		public void Translate(uint matrix, float x, float y, float z) => Log(14, matrix, 0, Bits(x), Bits(y), Bits(z));
		public void RotateMatrixY(uint matrix, uint angle) => Log(15, matrix, angle);
		public void DrawMotionModel(uint model, uint motion, uint frame) => Log(16, model, motion, frame);
		public void PopMatrix() => Log(17);
		public void RotateMatrixZ(uint matrix, uint angle) => Log(18, matrix, angle);
		public void RotateMatrixX(uint matrix, uint angle) => Log(19, matrix, angle);
		public void DrawModel(uint model) => Log(20, model);
		public void PushMatrix(uint source) => Log(21, source);
		public (float X, float Y, float Z) TransformVector(uint matrix, uint source, uint destination, float x, float y, float z)
		{
			Log(22, matrix, source, Bits(x), Bits(y), Bits(z), 0, destination);
			return (BitConverter.UInt32BitsToSingle(output[0]), BitConverter.UInt32BitsToSingle(output[1]), BitConverter.UInt32BitsToSingle(output[2]));
		}
		public void PopMatrices(int count) => Log(23, (uint)count);
	}

	private static List<string> EDarkFalzCalls(JsonElement vector) =>
		vector.GetProperty("calls").EnumerateArray().Select(call => string.Join(",", call.EnumerateArray().Select(value => value.GetUInt32()))).ToList();

	private static byte[] EDarkFalzModels()
	{
		byte[] image = new byte[0x2000];
		for (int index = 0; index < 8; index++)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(0x40 * index + 4), (uint)(0x40171000 + 0x40 * index));
			BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(0x1000 + 0x40 * index + 0x14), (uint)(0x3F800000 + 0x10101 * index));
		}
		return image;
	}

	private static (Func<int> Rand, Func<int> Used) EDarkFalzRandSource(JsonElement vector)
	{
		int[] values = vector.GetProperty("rands").EnumerateArray().Select(value => value.GetInt32()).ToArray();
		int next = 0;
		return (() => values[next++], () => next);
	}

	[Fact]
	public void DarkFalzSceneryLifecycle_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00613A9C_lifecycle.json");
		Assert.Equal(22, vectors.Length);
		uint savedArchive = PsoBB.Game.DarkFalzScenery.Archive;
		uint savedParent = PsoBB.Game.DarkFalzScenery.ParentRoot;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint objectAddress = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				ELoggingDarkFalzHost host = new(objectAddress, 0, [0, 0, 0]);
				PsoBB.Game.DarkFalzScenery.Archive = vector.TryGetProperty("archive", out JsonElement archive) ? archive.GetUInt32() : 0;
				PsoBB.Game.DarkFalzScenery.ParentRoot = vector.TryGetProperty("parent", out JsonElement parent) ? parent.GetUInt32() : 0;
				switch (entry)
				{
					case 0x00613A9C:
						PsoBB.Game.DarkFalzTower.Destroy(instance, host);
						break;
					case 0x00613B10:
						PsoBB.Game.DarkFalzRocks.Destroy(instance, host);
						break;
					case 0x00613AEC:
						PsoBB.Game.DarkFalzRocks.DeletingDestroy(instance, vector.GetProperty("flags").GetUInt32(), host);
						break;
					case 0x00613BDC:
						PsoBB.Game.DarkFalzScenery.ReleaseArchive(host);
						Assert.Equal(vector.GetProperty("archiveAfter").GetUInt32(), PsoBB.Game.DarkFalzScenery.Archive);
						break;
					case 0x00613BFC:
						PsoBB.Game.DarkFalzScenery.ConstructBase(instance, host);
						break;
					case 0x00614390:
						PsoBB.Game.DarkFalzTower.Construct(instance, vector.GetProperty("spawn").GetUInt32(), host);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(EDarkFalzCalls(vector), host.Calls);
			}
		}
		finally
		{
			PsoBB.Game.DarkFalzScenery.Archive = savedArchive;
			PsoBB.Game.DarkFalzScenery.ParentRoot = savedParent;
		}
	}

	[Fact]
	public void DarkFalzRocksConstruct_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00613A9C_rocks_construct.json");
		Assert.Equal(11, vectors.Length);
		uint savedArchive = PsoBB.Game.DarkFalzScenery.Archive;
		uint savedParent = PsoBB.Game.DarkFalzScenery.ParentRoot;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint objectAddress = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] allocation = Enumerable.Repeat((byte)0xCD, 0x800).ToArray();
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("allocationBase").GetUInt32(), allocation).Map(0x40170000, EDarkFalzModels());
				ELoggingDarkFalzHost host = new(objectAddress, 0, [0, 0, 0]);
				(Func<int> rand, Func<int> used) = EDarkFalzRandSource(vector);
				PsoBB.Game.DarkFalzScenery.Archive = vector.GetProperty("archive").GetUInt32();
				PsoBB.Game.DarkFalzScenery.ParentRoot = vector.GetProperty("parent").GetUInt32();
				PsoBB.Game.DarkFalzRocks.Construct(instance, vector.GetProperty("spawn").GetUInt32(), rand, memory, host);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("allocationAfterHex").GetString(), Convert.ToHexString(allocation).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("randUsed").GetInt32(), used());
				Assert.Equal(EDarkFalzCalls(vector), host.Calls);
			}
		}
		finally
		{
			PsoBB.Game.DarkFalzScenery.Archive = savedArchive;
			PsoBB.Game.DarkFalzScenery.ParentRoot = savedParent;
		}
	}

	[Fact]
	public void DarkFalzRocksUpdate_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00613A9C_rocks_update.json");
		Assert.Equal(8, vectors.Length);
		uint savedArchive = PsoBB.Game.DarkFalzScenery.Archive;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint objectAddress = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] allocation = Convert.FromHexString(vector.GetProperty("allocationHex").GetString()!);
				RegionMemory memory = new RegionMemory().Map(vector.GetProperty("allocationBase").GetUInt32(), allocation).Map(0x40170000, EDarkFalzModels());
				ELoggingDarkFalzHost host = new(objectAddress, 0, [0, 0, 0]);
				(Func<int> rand, Func<int> used) = EDarkFalzRandSource(vector);
				PsoBB.Game.DarkFalzScenery.Archive = vector.GetProperty("archive").GetUInt32();
				PsoBB.Game.DarkFalzRocks.Update(instance, rand, memory, host);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("allocationAfterHex").GetString(), Convert.ToHexString(allocation).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("randUsed").GetInt32(), used());
				Assert.Equal(EDarkFalzCalls(vector), host.Calls);
			}
		}
		finally
		{
			PsoBB.Game.DarkFalzScenery.Archive = savedArchive;
		}
	}

	[Fact]
	public void DarkFalzSceneryRender_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00613A9C_render.json");
		Assert.Equal(10, vectors.Length);
		foreach (JsonElement vector in vectors)
		{
			uint objectAddress = vector.GetProperty("objectAddress").GetUInt32();
			byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
			byte[] allocation = Convert.FromHexString(vector.GetProperty("allocationHex").GetString()!);
			RegionMemory memory = new RegionMemory().Map(vector.GetProperty("allocationBase").GetUInt32(), allocation);
			ELoggingDarkFalzHost host = new(objectAddress, vector.GetProperty("visible").GetUInt32(), [0, 0, 0]);
			if (vector.GetProperty("entry").GetUInt32() == 0x00613C34)
			{
				PsoBB.Game.DarkFalzBirds.Render(instance, memory, host);
			}
			else
			{
				PsoBB.Game.DarkFalzRocks.Render(instance, memory, host);
			}
			Assert.Equal(EDarkFalzCalls(vector), host.Calls);
		}
	}

	[Fact]
	public void DarkFalzBirdsUpdate_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00613A9C_birds_update.json");
		Assert.Equal(12, vectors.Length);
		uint[] savedStep = PsoBB.Game.DarkFalzBirds.ScratchStep;
		uint[] savedOffset = PsoBB.Game.DarkFalzBirds.ScratchOffset;
		static uint[] Words(byte[] bytes, int start) =>
			[BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(start)), BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(start + 4)), BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(start + 8))];
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint objectAddress = vector.GetProperty("objectAddress").GetUInt32();
				byte[] instance = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				PsoBB.Game.DarkFalzBirds.ScratchStep = Words(globals, 0);
				PsoBB.Game.DarkFalzBirds.ScratchOffset = Words(globals, 12);
				uint[] output = vector.GetProperty("output").EnumerateArray().Select(value => value.GetUInt32()).ToArray();
				ELoggingDarkFalzHost host = new(objectAddress, 0, output);
				(Func<int> rand, Func<int> used) = EDarkFalzRandSource(vector);
				PsoBB.Game.DarkFalzBirds.Update(instance, rand, host);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(instance).ToLowerInvariant());
				byte[] after = new byte[24];
				for (int k = 0; k < 3; k++)
				{
					BinaryPrimitives.WriteUInt32LittleEndian(after.AsSpan(4 * k), PsoBB.Game.DarkFalzBirds.ScratchStep[k]);
					BinaryPrimitives.WriteUInt32LittleEndian(after.AsSpan(12 + 4 * k), PsoBB.Game.DarkFalzBirds.ScratchOffset[k]);
				}
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(after).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("randUsed").GetInt32(), used());
				Assert.Equal(EDarkFalzCalls(vector), host.Calls);
			}
		}
		finally
		{
			PsoBB.Game.DarkFalzBirds.ScratchStep = savedStep;
			PsoBB.Game.DarkFalzBirds.ScratchOffset = savedOffset;
		}
	}

	private sealed class GLoggingChatTriggerHost(JsonElement vector) : IChatTriggerHost, ICapMotoSetupHost
	{
		private readonly Queue<uint> _allocations = new(vector.GetProperty("allocations").EnumerateArray().Select(e => e.GetUInt32()));
		private readonly Queue<int> _matches = new(vector.GetProperty("matches").EnumerateArray().Select(e => e.GetInt32()));
		private readonly uint[] _config = vector.GetProperty("config").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
		public List<uint[]> Calls { get; } = [];
		public List<string> Packets { get; } = [];
		public string ColorHex { get; private set; } = "";
		private uint Config(int index) => index < _config.Length ? _config[index] : 0;
		private void Log(uint ident, uint ecx, params uint[] args)
		{
			uint[] call = new uint[8];
			call[0] = ident;
			call[1] = ecx;
			args.CopyTo(call, 2);
			Calls.Add(call);
		}
		public void Free(uint instance) => Log(1, 0, instance);
		public uint Allocate(int size) { Log(2, 0, (uint)size); return _allocations.Dequeue(); }
		public uint New(int size) { Log(3, 0, (uint)size); return _allocations.Dequeue(); }
		public void ConstructTaskObject(uint instance, uint parent) => Log(4, instance, parent);
		public void DestroyTaskObject(uint instance) => Log(5, instance);
		public void ConstructEntity(uint instance, uint parent) => Log(6, instance, parent);
		public void DestroyEntity(uint instance) => Log(7, instance);
		public void ApplySpawn(uint instance, uint spawn) => Log(8, instance, spawn);
		public void Delete(uint block) => Log(9, 0, block);
		public void FreeFile(uint file) => Log(10, 0, file);
		public void DeleteArchive(uint archive, int flags) => Log(11, archive, (uint)flags);
		public void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4) =>
			Log(12, archive, (uint)kind, descriptor, (uint)arg2, (uint)arg3, (uint)arg4);
		public uint CreateMotion(int kind, uint node, int mode) { Log(13, 0, (uint)kind, node, (uint)mode); return Config(0); }
		public void ConstructBase(uint instance, uint parent) => Log(14, instance, parent);
		public void InitializeColliders(uint instance, uint table, int count) => Log(15, instance, table, (uint)count);
		public void PlaceColliders(uint instance) => Log(16, 0, instance);
		public void RegisterFieldEntity(uint instance) => Log(17, instance);
		public void DeleteMotion(uint motion, int flags) => Log(18, motion, (uint)flags);
		public int MatchKeyword(uint message, uint keyword, uint version) { Log(19, 0, message, keyword, version); return _matches.Dequeue(); }
		public void ConstructScriptThread(uint thread, uint holder, uint label) => Log(20, thread, holder, label);
		public void AttachTask(uint instance, uint parent) => Log(21, instance, parent);
		public void DispatchSubcommand(byte[] record) { Log(22, 0); Packets.Add(Convert.ToHexString(record).ToLowerInvariant()); }
		public byte IsLabelRunning(uint label) { Log(23, 0, label); return (byte)Config(1); }
		public int IsTaskLive(uint task) { Log(24, task); return unchecked((int)Config(2)); }
		public uint GetPlayer(uint slot) { Log(25, 0, slot); return Config(3); }
		public int IsDebugDrawEnabled() { Log(26, 0); return unchecked((int)Config(4)); }
		public void DrawRange(uint center, float radius, ReadOnlySpan<float> color)
		{
			Log(27, 0, center, unchecked((uint)BitConverter.SingleToInt32Bits(radius)));
			byte[] bytes = new byte[16];
			for (int i = 0; i < 4; i++)
				BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4 * i), BitConverter.SingleToInt32Bits(color[i]));
			ColorHex = Convert.ToHexString(bytes).ToLowerInvariant();
		}
	}

	private static readonly (int Offset, Func<uint> Get, Action<uint> Set)[] GChatTriggerGlobals =
	[
		(0x00, () => PsoBB.Game.CapMotoObject.Motion, v => PsoBB.Game.CapMotoObject.Motion = v),
		(0x04, () => PsoBB.Game.CapMotoObject.MotionSource, v => PsoBB.Game.CapMotoObject.MotionSource = v),
		(0x08, () => PsoBB.Game.CapMotoObject.MotionState, v => PsoBB.Game.CapMotoObject.MotionState = v),
		(0x0C, () => PsoBB.Game.CapMotoObject.LastClock, v => PsoBB.Game.CapMotoObject.LastClock = v),
		(0x10, () => PsoBB.Game.CapMotoObject.Archive, v => PsoBB.Game.CapMotoObject.Archive = v),
		(0x1C, () => PsoBB.Game.PlayerMessageBoard.Instance, v => PsoBB.Game.PlayerMessageBoard.Instance = v),
		(0x2C, () => PsoBB.Game.ChatTriggerObject.Manager, v => PsoBB.Game.ChatTriggerObject.Manager = v),
		(0x30, () => PsoBB.Game.ChatTriggerObject.KeywordTable, v => PsoBB.Game.ChatTriggerObject.KeywordTable = v),
	];

	private static void GRunChatTriggerFixture(string name, int count)
	{
		JsonElement[] vectors = GoldenVectors.Load(name);
		Assert.Equal(count, vectors.Length);
		uint[] savedGlobals = GChatTriggerGlobals.Select(g => g.Get()).ToArray();
		byte savedVersion = PsoBB.Save.CharacterSaveLoad.PlayerVersion;
		int savedArea = PsoBB.Scene.MapEventStateRegistry.CurrentAreaId;
		uint savedDisplay = PsoBB.Scenes.Scene2TransitionOverlay.DisplayId;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint[] stack = vector.GetProperty("stack").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
				uint ecx = vector.GetProperty("ecx").GetUInt32();
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				foreach ((int offset, _, Action<uint> set) in GChatTriggerGlobals)
					set(BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan(offset)));
				foreach (JsonElement prop in vector.GetProperty("props").EnumerateArray())
				{
					uint address = prop[0].GetUInt32();
					uint propValue = prop[1].GetUInt32();
					if (address == 0x00A9CD44)
						PsoBB.Save.CharacterSaveLoad.PlayerVersion = (byte)propValue;
					else if (address == 0x00AAFCA0)
						PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = unchecked((int)propValue);
					else if (address == 0x00A9C4F4)
						PsoBB.Scenes.Scene2TransitionOverlay.DisplayId = propValue;
				}
				RegionMemory memory = new();
				List<(uint Address, byte[] Bytes, string After)> regions = [];
				foreach (JsonElement region in vector.GetProperty("regions").EnumerateArray())
				{
					byte[] bytes = Convert.FromHexString(region[1].GetString()!);
					memory.Map(region[0].GetUInt32(), bytes);
					regions.Add((region[0].GetUInt32(), bytes, region[2].GetString()!));
				}
				GLoggingChatTriggerHost host = new(vector);
				uint? returned = null;
				switch (entry)
				{
					case 0x00615A54: PsoBB.Game.CapMotoObject.Release(host); break;
					case 0x00615B14: returned = PsoBB.Game.CapMotoObject.Construct(memory, ecx, stack[0], host); break;
					case 0x00615BEC: returned = PsoBB.Game.CapMotoObject.Load(memory, host); break;
					case 0x00615CF0: PsoBB.Game.ChatTriggerObject.Destroy(memory, ecx, host); break;
					case 0x00615CCC: PsoBB.Game.ChatTriggerObject.DeletingDestroy(memory, ecx, stack[0], host); break;
					case 0x00615D64: PsoBB.Game.ChatTriggerManager.Destroy(memory, ecx, host); break;
					case 0x00615D40: PsoBB.Game.ChatTriggerManager.DeletingDestroy(memory, ecx, stack[0], host); break;
					case 0x00615E54: PsoBB.Game.ChatTriggerObject.ReleaseKeywordTable(host); break;
					case 0x00615F58: returned = PsoBB.Game.ChatTriggerManager.Construct(memory, ecx, stack[0], host); break;
					case 0x006162F4: PsoBB.Game.ChatTriggerObject.ApplySettings(memory, ecx); break;
					case 0x00615F84: PsoBB.Game.ChatTriggerObject.Construct(memory, ecx, stack[0], stack[1], host); break;
					case 0x00615E70: returned = PsoBB.Game.ChatTriggerObject.Create(memory, stack[0], host); break;
					case 0x006163A0: PsoBB.Game.ChatTriggerObject.HandleMessage(memory, stack[0], host); break;
					case 0x006165AC: PsoBB.Game.ChatTriggerObject.CheckRange(memory, ecx, host); break;
					case 0x00616538: PsoBB.Game.ChatTriggerObject.Update(memory, ecx, host); break;
					case 0x006165F4: PsoBB.Game.ChatTriggerObject.DrawRangeMarker(memory, ecx, host); break;
					case 0x00616928: PsoBB.Game.PlayerMessageBoard.Create(memory, stack[0], host); break;
					case 0x00615DBC: PsoBB.Game.PlayerMessageBoard.DeletingDestroy(memory, ecx, stack[0], host); break;
					case 0x00616A04: PsoBB.Game.PlayerMessageBoard.Step(memory, ecx); break;
					case 0x00616A2C: PsoBB.Game.PlayerMessageBoard.Show(memory, unchecked((ushort)stack[0]), stack[1]); break;
					default: throw new InvalidOperationException($"unexpected entry {entry:X8}");
				}
				string label = $"{name} entry {entry:X8}";
				if (returned is uint value)
					Assert.True(vector.GetProperty("returned").GetUInt32() == value, label);
				uint[][] expectedCalls = vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(e => e.GetUInt32()).ToArray()).ToArray();
				Assert.Equal(expectedCalls.Length, host.Calls.Count);
				for (int i = 0; i < expectedCalls.Length; i++)
					Assert.Equal(expectedCalls[i], host.Calls[i]);
				Assert.Equal(vector.GetProperty("packets").EnumerateArray().Select(e => e.GetString()!).ToArray(), host.Packets.ToArray());
				Assert.Equal(vector.GetProperty("colorHex").GetString(), host.ColorHex);
				foreach ((uint address, byte[] bytes, string after) in regions)
					Assert.True(after == Convert.ToHexString(bytes).ToLowerInvariant(), $"{label} region {address:X8}");
				byte[] globalsAfter = Convert.FromHexString(vector.GetProperty("globalsAfterHex").GetString()!);
				foreach ((int offset, Func<uint> get, _) in GChatTriggerGlobals)
					Assert.True(BinaryPrimitives.ReadUInt32LittleEndian(globalsAfter.AsSpan(offset)) == get(), $"{label} global +{offset:X2}");
			}
		}
		finally
		{
			for (int i = 0; i < GChatTriggerGlobals.Length; i++)
				GChatTriggerGlobals[i].Set(savedGlobals[i]);
			PsoBB.Save.CharacterSaveLoad.PlayerVersion = savedVersion;
			PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = savedArea;
			PsoBB.Scenes.Scene2TransitionOverlay.DisplayId = savedDisplay;
		}
	}

	[Fact]
	public void CapMotoObjectSetup_MatchesUnicornGolden() => GRunChatTriggerFixture("00615A54_cap_moto.json", 9);

	[Fact]
	public void ChatTriggerObjectLifecycle_MatchesUnicornGolden() => GRunChatTriggerFixture("00615A54_chat_trigger.json", 41);

	[Fact]
	public void ChatTriggerObjectStep_MatchesUnicornGolden() => GRunChatTriggerFixture("00615A54_chat_trigger_step.json", 33);

	[Fact]
	public void PlayerMessageBoard_MatchesUnicornGolden() => GRunChatTriggerFixture("00615A54_message_board.json", 19);

	private sealed class CLoggingBreakableTriggerHost : IBreakableTriggerHost
	{
		public List<uint[]> Calls { get; } = [];
		public byte[]? Submitted { get; private set; }
		public Queue<uint> FlagResults { get; } = new();
		public Queue<uint> AliveResults { get; } = new();
		public uint Allocation { get; set; }
		public int Locked { get; set; }
		public uint Found { get; set; }
		private void Log(params uint[] call) => Calls.Add(call);
		public void ConstructBase(uint instance, uint parent) => Log(1, instance, parent);
		public void ApplyArgument(uint instance, uint argument) => Log(2, instance, argument);
		public void FinishBaseConstruct(uint instance) => Log(3, instance);
		public void InitializeColliders(uint instance, uint table, int count) => Log(4, instance, table, (uint)count);
		public void SetColliderFlags(uint instance, int collider, uint bits) => Log(5, instance, (uint)collider, bits);
		public void ClearColliderFlags(uint instance, int collider, uint bits) => Log(6, instance, (uint)collider, bits);
		public void RegisterFieldEntity(uint instance) => Log(7, instance);
		public void SpawnEffect(uint position, int kind) => Log(8, 0, position, (uint)kind);
		public byte IsSwitchFlagSet(int flag) { Log(9, 0, (uint)flag); return unchecked((byte)FlagResults.Dequeue()); }
		public void SetSwitchFlag(int flag, int area) => Log(10, 0, unchecked((uint)flag), unchecked((uint)area));
		public void Submit(byte[] record) { Log(11, 0); Submitted = (byte[])record.Clone(); }
		public uint IsAlive(uint task) { Log(12, task); return AliveResults.Dequeue(); }
		public uint Allocate(int size) { Log(13, 0, (uint)size); return Allocation; }
		public void ConstructScriptThread(uint thread, uint holder, int label) => Log(14, thread, holder, unchecked((uint)label));
		public void SetParent(uint task, uint parent) => Log(15, task, parent);
		public void ShowLabel(uint instance, int value) => Log(16, 0, instance, unchecked((uint)value));
		public int IsInputLocked() { Log(17, 0); return Locked; }
		public void RunBrokenStep(uint instance) => Log(18, instance);
		public uint FindEntity(int id) { Log(19, 0, (uint)id); return Found; }
		public void ApplyState(uint entity, short state, uint flag) => Log(20, entity, unchecked((uint)(int)state), flag);
	}

	[Fact]
	public void BreakableTriggerObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006123CC_breakable.json");
		Assert.Equal(100, vectors.Length);
		const uint Attacker = 0x40153000, SetRecord = 0x40152000, Message = 0x40154000, Entity = 0x40156000, Record = 0x40158000, Region = 0x401FF000;
		const int RegionLength = 0x42000;
		byte[] pristine = Enumerable.Range(0, RegionLength).Select(k => unchecked((byte)(k * 7 + 3))).ToArray();
		int savedArea = PsoBB.Scene.MapEventStateRegistry.CurrentAreaId;
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint instance = vector.GetProperty("objectAddress").GetUInt32();
				byte[] obj = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] attacker = new byte[0x330];
				JsonElement[] attackerFields = vector.GetProperty("attacker").EnumerateArray().ToArray();
				bool hasAttacker = attackerFields.Length == 2;
				if (hasAttacker)
				{
					BinaryPrimitives.WriteUInt16LittleEndian(attacker.AsSpan(0x1C), (ushort)attackerFields[0].GetInt32());
					BinaryPrimitives.WriteUInt16LittleEndian(attacker.AsSpan(0x32C), (ushort)attackerFields[1].GetInt32());
				}
				byte[] set = new byte[8];
				JsonElement setIndex = vector.GetProperty("setIndex");
				if (setIndex.ValueKind != JsonValueKind.Null)
					BinaryPrimitives.WriteInt16LittleEndian(set.AsSpan(4), unchecked((short)setIndex.GetInt32()));
				JsonElement messageElement = vector.GetProperty("message");
				bool hasMessage = messageElement.ValueKind != JsonValueKind.Null;
				byte[] message = new byte[4];
				if (hasMessage)
					BinaryPrimitives.WriteUInt16LittleEndian(message, unchecked((ushort)messageElement.GetInt32()));
				byte[] entity = Convert.FromHexString(vector.GetProperty("entityHex").GetString()!);
				string recordHex = vector.GetProperty("recordHex").GetString()!;
				byte[] record = recordHex.Length > 0 ? Convert.FromHexString(recordHex) : new byte[0x14];
				byte[] region = (byte[])pristine.Clone();
				byte[] holders = new byte[8];
				BinaryPrimitives.WriteUInt32LittleEndian(holders, vector.GetProperty("activeHolder").GetUInt32());
				BinaryPrimitives.WriteUInt32LittleEndian(holders.AsSpan(4), vector.GetProperty("idleHolder").GetUInt32());
				var memory = new RegionMemory().Map(instance, obj).Map(Attacker, attacker).Map(SetRecord, set).Map(Message, message).Map(Entity, entity)
					.Map(Record, record).Map(Region, region).Map(0x00AB02BC, BitConverter.GetBytes(0x40200000u)).Map(0x00A95AA4, holders)
					.Map(0x00ACA384, BitConverter.GetBytes(vector.GetProperty("threadParent").GetUInt32()))
					.Map(0x00ACA350, BitConverter.GetBytes(vector.GetProperty("baseParent").GetUInt32()));
				PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = vector.GetProperty("area").GetInt32();
				var host = new CLoggingBreakableTriggerHost
				{
					Allocation = vector.GetProperty("allocation").GetUInt32(),
					Locked = vector.GetProperty("locked").GetInt32(),
					Found = vector.GetProperty("found").GetUInt32(),
				};
				foreach (JsonElement value in vector.GetProperty("flagResults").EnumerateArray())
					host.FlagResults.Enqueue(value.GetUInt32());
				foreach (JsonElement value in vector.GetProperty("aliveResults").EnumerateArray())
					host.AliveResults.Enqueue(value.GetUInt32());
				uint attackerAddress = hasAttacker ? Attacker : 0;
				float? floatResult = null;
				switch (entry)
				{
					case 0x006123E0:
						floatResult = BreakableTriggerObject.TakeHit(instance, attackerAddress, memory, host);
						break;
					case 0x006123CC:
						floatResult = BreakableTriggerObject.TakeHitSlot5C(instance, attackerAddress, memory, host);
						break;
					case 0x00612760:
						floatResult = BreakableTriggerObject.TakeHitSlot60(instance, attackerAddress, memory, host);
						break;
					case 0x00612774:
						floatResult = BreakableTriggerObject.TakeHitSlot64(instance, attackerAddress, memory, host);
						break;
					case 0x00612800:
						Assert.Equal(vector.GetProperty("result").GetUInt32(), BreakableTriggerObject.Construct(instance, 0x4015A000, memory, host));
						break;
					case 0x006128D0:
						BreakableTriggerObject.Configure(instance, memory, host);
						break;
					case 0x006129F4:
						BreakableTriggerObject.Update(instance, memory, host);
						break;
					case 0x00612A2C:
						BreakableTriggerObject.CheckBreak(instance, memory, host);
						break;
					case 0x00612B6C:
						BreakableTriggerObject.SetState(instance, hasMessage ? Message : 0, vector.GetProperty("flag").GetUInt32(), memory, host);
						break;
					case 0x00612BF0:
						BreakableTriggerObject.Hide(instance, host);
						break;
					case 0x00612BFC:
						BreakableTriggerObject.HandleRecord(recordHex.Length > 0 ? Record : 0, memory, host);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				if (floatResult is float result)
					Assert.Equal(vector.GetProperty("floatResult").GetUInt32(), BitConverter.SingleToUInt32Bits(result));
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("submittedHex").GetString(), host.Submitted is null ? "" : Convert.ToHexString(host.Submitted).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(obj).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("entityAfterHex").GetString(), Convert.ToHexString(entity).ToLowerInvariant());
				var changes = Enumerable.Range(0, RegionLength / 2).Select(i => 2 * i)
					.Where(k => region[k] != pristine[k] || region[k + 1] != pristine[k + 1])
					.Select(k => new long[] { k, BinaryPrimitives.ReadUInt16LittleEndian(region.AsSpan(k)) });
				Assert.Equal(vector.GetProperty("tableChanges").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetInt64()).ToArray()), changes);
			}
		}
		finally
		{
			PsoBB.Scene.MapEventStateRegistry.CurrentAreaId = savedArea;
		}
	}

	private sealed class CLoggingLaserGuardHost : ILaserGuardHost
	{
		public List<uint[]> Calls { get; } = [];
		public int Episode { get; set; }
		public uint Check { get; set; }
		public Queue<uint> Allocations { get; } = new();
		public Queue<uint> TextureLists { get; } = new();
		public uint TextureRecord { get; set; }
		private void Log(params uint[] call) => Calls.Add(call);
		public void UnregisterFieldEntity(uint instance) => Log(1, 0, instance);
		public void ReleaseColliders(uint instance) => Log(2, instance);
		public void DestroyBase(uint instance) => Log(3, instance);
		public void Free(uint instance) => Log(4, 0, instance);
		public int GetEpisode() { Log(5, 0); return Episode; }
		public void PlaySound(uint sound, uint instance, uint position, uint third, uint fourth) => Log(6, 0, sound, instance, position, third, fourth);
		public void AdvanceFrame(uint instance) => Log(7, instance);
		public void SetColliderFlags(uint instance, int collider, uint bits) => Log(8, instance, (uint)collider, bits);
		public void ClearColliderFlags(uint instance, int collider, uint bits) => Log(9, instance, (uint)collider, bits);
		public uint CheckDraw(uint instance, uint first, uint second) { Log(10, instance, first, second); return Check; }
		public void PushMatrix() => Log(11, 0);
		public void Translate(uint position) => Log(12, position);
		public void RotateY(uint matrix, uint angle) => Log(13, matrix, angle);
		public void BindTextures(uint textures) => Log(14, textures);
		public void BeginModelDraw() => Log(15, 0);
		public void DrawAnimatedModel(uint model, uint textureRecord, uint frame) => Log(16, model, frame, textureRecord);
		public void EndModelDraw() => Log(17, 0);
		public void DrawModel(uint model) => Log(18, model);
		public void PopMatrix() => Log(19, 0);
		public void ReleaseTextures(uint textures) => Log(20, 0, textures);
		public void FreeMemory(uint block) => Log(21, 0, block);
		public void DestroyArchive(uint archive, uint flags) => Log(22, archive, flags);
		public void ConstructBase(uint instance, uint parent) => Log(23, instance, parent);
		public void ApplyArgument(uint instance, uint argument) => Log(24, instance, argument);
		public uint GetModel(uint archive, int index) { Log(25, archive, (uint)index); return 0x0ABC8880; }
		public uint GetTextureRecord(uint archive, int index) { Log(26, archive, (uint)index); return TextureRecord; }
		public void InitializeColliders(uint instance, uint table, int count) => Log(27, instance, table, (uint)count);
		public void AddToCollisionList(uint instance) => Log(28, 0, instance);
		public void RegisterFieldEntity(uint instance) => Log(29, instance);
		public void RunSlot44(uint instance) => Log(30, instance);
		public uint AllocateMemory(int size) { Log(31, 0, (uint)size); return Allocations.Dequeue(); }
		public void LoadArchive(uint archive, int mode, uint name, uint third, uint fourth, uint fifth) => Log(32, archive, (uint)mode, name, third, fourth, fifth);
		public uint LoadTextures(uint name) { Log(33, 0, name); return 0x0ABC9990; }
		public uint GetTextures(uint archive, int index) { Log(34, archive, (uint)index); return TextureLists.Dequeue(); }
	}

	[Fact]
	public void LaserGuardObject_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006123CC_laserguard.json");
		Assert.Equal(48, vectors.Length);
		(float A, float B, float C, uint Block, uint Model, uint Archive) saved = (LaserGuardObject.ParameterA, LaserGuardObject.ParameterB,
			LaserGuardObject.ParameterC, LaserGuardObject.TextureBlock, LaserGuardObject.SharedModel, LaserGuardObject.Archive);
		try
		{
			foreach (JsonElement vector in vectors)
			{
				uint entry = vector.GetProperty("entry").GetUInt32();
				uint instance = vector.GetProperty("objectAddress").GetUInt32();
				byte[] obj = Convert.FromHexString(vector.GetProperty("objectHex").GetString()!);
				byte[] block = Convert.FromHexString(vector.GetProperty("setBlockHex").GetString()!);
				byte[] textureRecord = new byte[8];
				BinaryPrimitives.WriteUInt32LittleEndian(textureRecord, 0x0ABC6660);
				BinaryPrimitives.WriteUInt32LittleEndian(textureRecord.AsSpan(4), vector.GetProperty("count").GetUInt32());
				uint textureRecordAddress = vector.GetProperty("textureRecord").GetUInt32();
				var memory = new RegionMemory().Map(instance, obj).Map(vector.GetProperty("setBlock").GetUInt32(), block).Map(textureRecordAddress, textureRecord)
					.Map(LaserGuardObject.SoundTable, Convert.FromHexString(vector.GetProperty("soundTableHex").GetString()!));
				byte[] globals = Convert.FromHexString(vector.GetProperty("globalsHex").GetString()!);
				LaserGuardObject.ParameterA = BitConverter.ToSingle(globals, 0x8);
				LaserGuardObject.ParameterB = BitConverter.ToSingle(globals, 0xC);
				LaserGuardObject.ParameterC = BitConverter.ToSingle(globals, 0x10);
				LaserGuardObject.TextureBlock = BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan(0x18));
				LaserGuardObject.SharedModel = BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan(0x1C));
				LaserGuardObject.Archive = BinaryPrimitives.ReadUInt32LittleEndian(globals.AsSpan(0x20));
				var host = new CLoggingLaserGuardHost
				{
					Episode = vector.GetProperty("episode").GetInt32(),
					Check = vector.GetProperty("check").GetUInt32(),
					TextureRecord = textureRecordAddress,
				};
				foreach (JsonElement value in vector.GetProperty("allocations").EnumerateArray())
					host.Allocations.Enqueue(value.GetUInt32());
				host.TextureLists.Enqueue(0x0ABC7770);
				host.TextureLists.Enqueue(0x0ABC7774);
				switch (entry)
				{
					case 0x00612D18:
						LaserGuardObject.InitializeParameters();
						break;
					case 0x00612D38:
						LaserGuardObject.DeletingDestroy(instance, vector.GetProperty("flags").GetUInt32(), memory, host);
						break;
					case 0x00612D5C:
						LaserGuardObject.Destroy(instance, memory, host);
						break;
					case 0x00612DC4:
						LaserGuardObject.SwitchOn(instance, memory, host);
						break;
					case 0x00612E04:
						LaserGuardObject.PlaySwitchSound(instance, memory, host);
						break;
					case 0x00612E28:
						LaserGuardObject.SwitchHold(instance, memory, host);
						break;
					case 0x00612E48:
						LaserGuardObject.SwitchOff(instance, memory, host);
						break;
					case 0x00612E84:
						LaserGuardObject.SwitchReset(instance, memory, host);
						break;
					case 0x00612EA4:
						LaserGuardObject.Draw(instance, memory, host);
						break;
					case 0x00612F1C:
						LaserGuardObject.ReleaseResources(memory, host);
						break;
					case 0x00612FE4:
						Assert.Equal(vector.GetProperty("result").GetUInt32(), LaserGuardObject.Construct(instance, 0x0ABC1111, 0x0ABC2222, memory, host));
						break;
					case 0x006130E8:
						LaserGuardObject.LoadResources(memory, host);
						break;
					default:
						throw new InvalidOperationException($"Unexpected entry 0x{entry:X8}.");
				}
				BinaryPrimitives.WriteSingleLittleEndian(globals.AsSpan(0x8), LaserGuardObject.ParameterA);
				BinaryPrimitives.WriteSingleLittleEndian(globals.AsSpan(0xC), LaserGuardObject.ParameterB);
				BinaryPrimitives.WriteSingleLittleEndian(globals.AsSpan(0x10), LaserGuardObject.ParameterC);
				BinaryPrimitives.WriteUInt32LittleEndian(globals.AsSpan(0x18), LaserGuardObject.TextureBlock);
				BinaryPrimitives.WriteUInt32LittleEndian(globals.AsSpan(0x1C), LaserGuardObject.SharedModel);
				BinaryPrimitives.WriteUInt32LittleEndian(globals.AsSpan(0x20), LaserGuardObject.Archive);
				Assert.Equal(vector.GetProperty("calls").EnumerateArray().Select(c => c.EnumerateArray().Select(x => x.GetUInt32()).ToArray()), host.Calls);
				Assert.Equal(vector.GetProperty("objectAfterHex").GetString(), Convert.ToHexString(obj).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("globalsAfterHex").GetString(), Convert.ToHexString(globals).ToLowerInvariant());
				Assert.Equal(vector.GetProperty("setBlockAfterHex").GetString(), Convert.ToHexString(block).ToLowerInvariant());
			}
		}
		finally
		{
			(LaserGuardObject.ParameterA, LaserGuardObject.ParameterB, LaserGuardObject.ParameterC, LaserGuardObject.TextureBlock,
				LaserGuardObject.SharedModel, LaserGuardObject.Archive) = saved;
		}
	}

	[Fact]
	public void SubmitSlotStateFromTable_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2DB8.json");
		int[] table = [10, -1, 20, 5];
		foreach (JsonElement vector in vectors)
		{
			bool slotFound = vector.GetProperty("slotFound").GetBoolean();
			int expectedEax = vector.GetProperty("eax").GetInt32();
			byte[] slot = new byte[0x800];
			BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x30), vector.GetProperty("slotFlags").GetInt32());
			byte[]? submitted = null;
			int result = SlotRequests.SubmitSlotStateFromTable(
				0,
				table,
				findSlot => slotFound ? slot : null,
				record => { submitted = record; return 90; });

			Assert.Equal(expectedEax, result);
			if (!slotFound)
			{
				Assert.Null(submitted);
				continue;
			}
			Assert.NotNull(submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
			ushort expectedSelector = BinaryPrimitives.ReadUInt16LittleEndian(submitted.AsSpan(2));
			Assert.Equal((ushort)table[3], expectedSelector);
			Assert.Equal((float)table[0], BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(submitted.AsSpan(4))));
			Assert.Equal((float)table[2], BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(submitted.AsSpan(8))));
			int expectedFlags = (vector.GetProperty("slotFlags").GetInt32() & 0x100000) != 0 ? 8 : 0;
			Assert.Equal(expectedFlags, BinaryPrimitives.ReadInt32LittleEndian(submitted.AsSpan(12)));
		}
	}

	[Fact]
	public void DestroySlotObjectFromGlobals_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("006B2E34.json");
		int[] table = [7, 8, 9, 0];
		foreach (JsonElement vector in vectors)
		{
			float angle = (float)vector.GetProperty("angle").GetDouble();
			int arg = vector.GetProperty("arg").GetInt32();
			bool created = vector.GetProperty("created").GetBoolean();
			byte[] context = new byte[4];
			(int[] blockSeen, int argSeen, int zeroSeen, int truncatedSeen)? createSeen = null;
			(object? objSeen, int sizeSeen)? destroySeen = null;
			SlotRequests.DestroySlotObjectFromGlobals(
				1,
				table,
				angle,
				arg,
				(blockSeen, argSeen, zeroSeen, truncatedSeen) => { createSeen = (blockSeen, argSeen, zeroSeen, truncatedSeen); return created ? context : null; },
				(objSeen, sizeSeen) => destroySeen = (objSeen, sizeSeen));

			Assert.NotNull(createSeen);
			Assert.Equal(new[] { 8, 9, 0 }, createSeen.Value.blockSeen);
			Assert.Equal(arg, createSeen.Value.argSeen);
			Assert.Equal(0, createSeen.Value.zeroSeen);
			Assert.Equal(vector.GetProperty("truncated").GetInt32(), createSeen.Value.truncatedSeen);
			if (created)
			{
				Assert.NotNull(destroySeen);
				Assert.Same(context, destroySeen.Value.objSeen);
				Assert.Equal(0x40, destroySeen.Value.sizeSeen);
			}
			else
			{
				Assert.Null(destroySeen);
			}
		}
	}

	[Fact]
	public void SubmitSlotReleaseRequest_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007B3790.json");
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			ushort param = (ushort)vector.GetProperty("param").GetUInt16();
			ushort arg = (ushort)vector.GetProperty("arg").GetUInt16();
			int busyMask = vector.GetProperty("busyMask").GetInt32();
			int expectedEax = vector.GetProperty("eax").GetInt32();
			byte[] slotState = new byte[0x800];
			byte[]? released = null;
			byte[]? submitted = null;
			int result = SlotRequests.SubmitSlotReleaseRequest(
				id,
				param,
				arg,
				slot => ((busyMask >> slot) & 1) != 0 ? slotState : null,
				state => released = state,
				record => { submitted = record; return expectedEax; });

			Assert.Equal(expectedEax, result);
			Assert.NotNull(submitted);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("recordHex").GetString()!), submitted);
			byte[] expectedRelease = Convert.FromHexString(vector.GetProperty("releaseHex").GetString()!);
			if (expectedRelease.Any(b => b != 0))
			{
				Assert.Same(slotState, released);
			}
			else
			{
				Assert.Null(released);
			}
		}
	}

	[Fact]
	public void SubmitFacingRequest_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007B3D2C.json");
		foreach (JsonElement vector in vectors)
		{
			ushort id = (ushort)vector.GetProperty("id").GetUInt16();
			ushort targetId = (ushort)vector.GetProperty("targetId").GetUInt16();
			bool sentinel = vector.GetProperty("sentinel").GetBoolean();
			byte[] slot = new byte[0x800];
			BinaryPrimitives.WriteUInt16LittleEndian(slot.AsSpan(0x750), sentinel ? (ushort)0xFFFF : (ushort)0x1234);
			BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x38), 100f);
			BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x40), 200f);
			float[] position = new float[3];
			position[0] = 112f;
			position[2] = 188f;
			(ushort facedId, float[] facedPosition, int facedAngle)? captured = null;
			SlotRequests.SubmitFacingRequest(
				id,
				position,
				0x5151,
				targetId,
				findSlot => findSlot == 0xBEEF ? null : slot,
				(facedIdSeen, facedPositionSeen, facedAngle) => captured = (facedIdSeen, facedPositionSeen, facedAngle));

			byte[] expected = Convert.FromHexString(vector.GetProperty("angleHex").GetString()!);
			if (captured is null)
			{
				Assert.Equal(new byte[12], expected);
			}
			else
			{
				Assert.NotEqual(new byte[12], expected);
				Array.Clear(expected, 4, 4);
				byte[] cell = new byte[12];
				BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), captured.Value.facedAngle);
				BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(8), captured.Value.facedId);
				Assert.Equal(expected, cell);
				Assert.Same(position, captured.Value.facedPosition);
			}
		}
	}
}
