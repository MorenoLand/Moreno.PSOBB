using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ForestDoorHost(LowRangeVector machine) : IForestDoor07Host
	{
		public int Near { get; set; }
		public uint DrawAllowed { get; set; }
		public int InView { get; set; }
		public Queue<uint> Allocations { get; } = new();
		public Queue<uint> Duplicates { get; } = new([0x40900000u, 0x40910000u]);

		private static uint Next(Queue<uint> values) => values.Count > 1 ? values.Dequeue() : values.Peek();

		// Replays the dwords the generator's stub for ident stored before it returned (the vector's "stores").
		private void Stores(uint ident)
		{
			if (!machine.Vector.TryGetProperty("stores", out JsonElement stores))
				return;
			foreach (JsonElement store in stores.EnumerateArray())
				if (store[0].GetUInt32() == ident)
					machine.WriteUInt32(store[1].GetUInt32(), store[2].GetUInt32());
		}

		public void Free(uint instance) => machine.Call(0x005C2F74).Arg(instance).Add();
		public void UnregisterFieldEntity(uint instance) => machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyBase(uint instance) => machine.Call(0x00619B10).Ecx(instance).Add();
		public void ConstructBase(uint instance, uint argument) => machine.Call(0x00619DF0).Ecx(instance).Arg(argument).Add();
		public void ApplySpawn(uint instance, uint spawn) => machine.Call(0x007BA33C).Ecx(instance).Arg(spawn).Add();
		public void InitializeColliders(uint instance, uint table, int count) =>
			machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterFieldEntity(uint instance) => machine.Call(0x007B4F54).Ecx(instance).Add();
		public void FinishConstruction(uint instance) => machine.Call(0x0061C84C).Ecx(instance).Add();
		public int IsPlayerNear(uint instance, float rangeSquared) { machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add(); return Near; }
		public void SetDisplay(uint instance, int first, int second) => machine.Call(0x007B52C4).Ecx(instance).Arg(first).Arg(second).Add();
		public void Hide(uint instance, int first, int second) => machine.Call(0x007B52EC).Ecx(instance).Arg(first).Arg(second).Add();
		public void PlaySound(int sound, uint position, int offset, int flags) =>
			machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Add();
		public uint CheckDraw(uint instance, float first, float second)
		{
			machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add();
			return DrawAllowed;
		}

		public int IsInView(uint instance, float margin) { machine.Call(0x00613244).Ecx(instance).Arg(margin).Add(); return InView; }
		public void PushMatrix() => machine.Call(0x0082D7B0).Add();
		public void TranslateMatrix(uint vector) => machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawAnimatedModel(uint model, uint motion, uint frame) => machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DrawModel(uint model) => machine.Call(0x00831758).Ecx(model).Add();
		public void DisableFog() => machine.Call(0x0082DBAC).Add();
		public void RestoreFog() => machine.Call(0x0082DAB0).Add();
		public void PopMatrix() => machine.Call(0x0082DA80).Add();
		public uint Allocate(int size) { machine.Call(0x008581C5).Arg(size).Add(); return Next(Allocations); }
		public void Release(uint block) => machine.Call(0x00857E98).Arg(block).Add();
		public void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4) =>
			machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument2).Arg(argument3).Arg(argument4).Add();
		public void DeleteArchive(uint archive, int flags) => machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public uint DuplicateString(uint text) { machine.Call(0x008009DC).Arg(text).Add(); return Next(Duplicates); }
		public void FreeString(uint text) { machine.Call(0x00800B5C).Arg(text).Add(); Stores(0x00800B5C); }
	}

	private static void ReplayForestDoor(string fixture, int count, Action<LowRangeVector, ForestDoorHost> replay)
	{
		LowRangeVector.Replay(fixture, count, m =>
		{
			var host = new ForestDoorHost(m);
			if (m.Vector.TryGetProperty("near", out JsonElement near))
				host.Near = unchecked((int)near.GetUInt32());
			if (m.Vector.TryGetProperty("draw", out JsonElement draw))
				host.DrawAllowed = draw.GetUInt32();
			if (m.Vector.TryGetProperty("view", out JsonElement view))
				host.InView = unchecked((int)view.GetUInt32());
			if (m.Vector.TryGetProperty("allocations", out JsonElement allocations))
				foreach (JsonElement value in allocations.EnumerateArray())
					host.Allocations.Enqueue(value.GetUInt32());
			replay(m, host);
		});
	}

	[Fact]
	public void ForestDoor1_MatchUnicornGolden() =>
		ReplayForestDoor("0061ABC8_forest_door1.json", 63, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x0061ABC8: ForestDoor07Object1.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061ABEC: ForestDoor07Object1.Destroy(m.Ecx, m, host); break;
				case 0x0061AC54: ForestDoor07Object1.SelectTexturesAndShow(m.Ecx, m, host); break;
				case 0x0061ACB8: ForestDoor07Object1.SelectTexturesAndHide(m.Ecx, m, host); break;
				case 0x0061AD44: ForestDoor07Object1.Draw(m.Ecx, m, host); break;
				case 0x0061ADF0: ForestDoor07Object1.ReleaseResources(m, host); break;
				case 0x0061AED0: Assert.Equal(m.Eax, ForestDoor07Object1.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061AFC4: ForestDoor07Object1.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ForestDoor2_MatchUnicornGolden() =>
		ReplayForestDoor("0061B218_forest_door2.json", 62, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x0061B218: ForestDoor07Object2.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061B23C: ForestDoor07Object2.Destroy(m.Ecx, m, host); break;
				case 0x0061B2A4: ForestDoor07Object2.SelectTexturesAndShow(m.Ecx, m, host); break;
				case 0x0061B308: ForestDoor07Object2.SelectTexturesAndHide(m.Ecx, m, host); break;
				case 0x0061B394: ForestDoor07Object2.Draw(m.Ecx, m, host); break;
				case 0x0061B440: ForestDoor07Object2.ReleaseResources(m, host); break;
				case 0x0061B530: Assert.Equal(m.Eax, ForestDoor07Object2.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061B624: ForestDoor07Object2.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ForestDoor3_MatchUnicornGolden() =>
		ReplayForestDoor("0061B878_forest_door3.json", 62, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x0061B878: ForestDoor07Object3.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061B89C: ForestDoor07Object3.Destroy(m.Ecx, m, host); break;
				case 0x0061B904: ForestDoor07Object3.SelectTexturesAndShow(m.Ecx, m, host); break;
				case 0x0061B968: ForestDoor07Object3.SelectTexturesAndHide(m.Ecx, m, host); break;
				case 0x0061B9F4: ForestDoor07Object3.Draw(m.Ecx, m, host); break;
				case 0x0061BAA0: ForestDoor07Object3.ReleaseResources(m, host); break;
				case 0x0061BB90: Assert.Equal(m.Eax, ForestDoor07Object3.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061BC84: ForestDoor07Object3.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
