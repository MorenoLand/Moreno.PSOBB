using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for the partner-AI initializer
/// (<see cref="PartnerAIInitializer"/>, Batch 73 continuation).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch73GoldenTests
{
	private sealed class EntityMarker
	{
		public byte[] Context { get; } = new byte[0x600];

		public void Seed()
		{
			BinaryPrimitives.WriteInt16LittleEndian(Context.AsSpan(0x32C), 3);
			for (int i = 0; i < 20; i++)
				Context[0x4A8 + i] = 0x77;
			Context[0x4BC] = 4;
			Context[0x4BD] = 9;
			Context[0x4BE] = 0;
		}
	}

	private static byte[] Window(byte[] context, int offset, int length)
	{
		byte[] window = new byte[length];
		Array.Copy(context, offset, window, 0, length);
		return window;
	}

	[Fact]
	public void PartnerAIInitializer_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007AEA10.json");
		foreach (JsonElement vector in vectors)
		{
			ushort idA = (ushort)vector.GetProperty("idA").GetUInt16();
			ushort idB = (ushort)vector.GetProperty("idB").GetInt32();
			EntityMarker markerA = new();
			EntityMarker markerB = new();
			markerA.Seed();
			markerB.Seed();
			EntityMarker? resolvedB = null;
			Func<ushort, object?> findEntity = id =>
			{
				if (id == 0x1010)
					return markerA;
				if (id == 0x1011)
				{
					resolvedB = markerB;
					return markerB;
				}
				return null;
			};
			List<byte[]> allocations = [];
			PartnerAIController controller = PartnerAIInitializer.Initialize(
				idA,
				idB,
				null,
				markerB.Context,
				findEntity,
				size => { byte[] block = new byte[size]; allocations.Add(block); return block; });

			Assert.Equal(2, allocations.Count);
			Assert.Equal(172, allocations[0].Length);
			Assert.Equal(172, allocations[1].Length);
			if (idA == 0x1010)
			{
				Assert.Same(markerA, controller.ChildA!.Entity);
				Assert.Same(markerB, controller.ChildB!.Entity);
				Assert.Same(markerB.Context, PartnerTechniqueApplierContextOf(controller));
			}
			else
			{
				Assert.Null(controller.ChildA!.Entity);
				Assert.Null(controller.ChildB!.Entity);
			}

			byte[] expectedCtrl = Convert.FromHexString(vector.GetProperty("ctrlHex").GetString()!);
			int[] pointerOffsets = [0x04, 0x08, 0x0C, 0x10, 0x14, 0x18, 0x74, 0x78];
			foreach (int offset in pointerOffsets)
			{
				Array.Clear(expectedCtrl, offset, 4);
				Array.Clear(controller.State, offset, 4);
			}
			Assert.Equal(expectedCtrl, controller.State);

			byte[][] expectedChildren = [Convert.FromHexString(vector.GetProperty("childHex")[0].GetString()!), Convert.FromHexString(vector.GetProperty("childHex")[1].GetString()!)];
			PartnerAIChild[] children = [controller.ChildA, controller.ChildB];
			for (int i = 0; i < 2; i++)
			{
				byte[] expectedChild = expectedChildren[i];
				foreach (int offset in new[] { 0x94, 0xA8 })
				{
					Array.Clear(expectedChild, offset, 4);
					Array.Clear(children[i].State, offset, 4);
				}
				Assert.Equal(expectedChild, children[i].State);
			}

			byte[] expectedEntityA = Convert.FromHexString(vector.GetProperty("entityAStore").GetString()!);
			byte[] expectedEntityB = Convert.FromHexString(vector.GetProperty("entityBStore").GetString()!);
			Assert.Equal(expectedEntityA, Window(markerA.Context, 0x4A8, 8));
			Assert.Equal(expectedEntityB, Window(markerB.Context, 0x4A8, 8));
		}
	}

	private static byte[]? PartnerTechniqueApplierContextOf(PartnerAIController controller)
	{
		return controller.ChildB?.Entity switch
		{
			EntityMarker marker => marker.Context,
			_ => null,
		};
	}
}
