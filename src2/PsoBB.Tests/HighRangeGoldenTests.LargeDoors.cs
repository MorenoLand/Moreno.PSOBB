using System;
using System.Collections.Generic;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LargeDoorHost(LowRangeVector machine) : ILargeDoorHost
	{
		public int Near { get; set; }
		public uint Area { get; set; }
		public uint DrawAllowed { get; set; }
		public int InView { get; set; }
		public Queue<uint> Flags { get; } = new();
		public Queue<uint> Allocations { get; } = new();
		public Queue<uint> Duplicates { get; } = new([0x40900000u]);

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
		public int IsPlayerNear(uint instance, float rangeSquared) { machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add(); return Near; }
		public void SetDisplay(uint instance, int first, int second) => machine.Call(0x007B52C4).Ecx(instance).Arg(first).Arg(second).Add();
		public void Hide(uint instance, int first, int second) => machine.Call(0x007B52EC).Ecx(instance).Arg(first).Arg(second).Add();
		public uint GetAreaId() { machine.Call(0x00807AC0).Add(); return Area; }
		public void PlaySound(int sound, uint position, int offset, int flags) =>
			machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Add();
		public byte IsFlagSet(ushort flag) { machine.Call(0x00816EEC).Arg((uint)flag).Add(); return unchecked((byte)Next(Flags)); }
		public void ReportSwitchRecord(uint instance, ushort first, ushort second)
		{
			machine.Call(0x007B5038).Ecx(instance).Arg("stack").Data([(byte)first, (byte)(first >> 8), (byte)second, (byte)(second >> 8)]).Add();
			Stores(0x007B5038);
		}

		public uint CheckDraw(uint instance, uint first, uint second)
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
		public void DrawMesh(uint mesh) => machine.Call(0x008321D8).Arg(mesh).Add();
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

	private static void ReplayLargeDoor(string fixture, int count, Action<LowRangeVector, LargeDoorHost> replay)
	{
		LowRangeVector.Replay(fixture, count, m =>
		{
			var host = new LargeDoorHost(m);
			if (m.Vector.TryGetProperty("near", out JsonElement near))
				host.Near = unchecked((int)near.GetUInt32());
			if (m.Vector.TryGetProperty("area", out JsonElement area))
				host.Area = area.GetUInt32();
			if (m.Vector.TryGetProperty("draw", out JsonElement draw))
				host.DrawAllowed = draw.GetUInt32();
			if (m.Vector.TryGetProperty("view", out JsonElement view))
				host.InView = unchecked((int)view.GetUInt32());
			if (m.Vector.TryGetProperty("flags", out JsonElement flags))
				foreach (JsonElement value in flags.EnumerateArray())
					host.Flags.Enqueue(value.GetUInt32());
			if (m.Vector.TryGetProperty("allocations", out JsonElement allocations))
				foreach (JsonElement value in allocations.EnumerateArray())
					host.Allocations.Enqueue(value.GetUInt32());
			replay(m, host);
		});
	}

	[Fact]
	public void LargeDoor06_MatchUnicornGolden() =>
		ReplayLargeDoor("0061BED8_large_door06.json", 483, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x0061BED8: LargeDoor06Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061BEFC: LargeDoor06Object.Destroy(m.Ecx, m, host); break;
				case 0x0061BF64: LargeDoor06Object.BeginOpening(m.Ecx, m, host); break;
				case 0x0061C008: LargeDoor06Object.BeginClosing(m.Ecx, m, host); break;
				case 0x0061C0D4: LargeDoor06Object.UpdateSwitches(m.Ecx, m, host); break;
				case 0x0061C2DC: LargeDoor06Object.PlayOpenSound(m.Ecx, m, host); break;
				case 0x0061C374: LargeDoor06Object.Draw(m.Ecx, m, host); break;
				case 0x0061C628: LargeDoor06Object.ReleaseResources(m, host); break;
				case 0x0061C6F0: Assert.Equal(m.Eax, LargeDoor06Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061C84C: LargeDoor06Object.RefreshSwitchState(m.Ecx, m); break;
				case 0x0061C8A4: LargeDoor06Object.OnSwitchRecord(m.Ecx, m.Arg(0), m); break;
				case 0x0061C8C4: LargeDoor06Object.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LargeDoor05_MatchUnicornGolden() =>
		ReplayLargeDoor("0061C984_large_door05.json", 378, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x0061C984: LargeDoor05Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061C9A8: LargeDoor05Object.Destroy(m.Ecx, m, host); break;
				case 0x0061CA10: LargeDoor05Object.BeginOpening(m.Ecx, m, host); break;
				case 0x0061CAB4: LargeDoor05Object.BeginClosing(m.Ecx, m, host); break;
				case 0x0061CB80: LargeDoor05Object.UpdateSwitches(m.Ecx, m, host); break;
				case 0x0061CD18: LargeDoor05Object.PlayOpenSound(m.Ecx, m, host); break;
				case 0x0061CDB4: LargeDoor05Object.Draw(m.Ecx, m, host); break;
				case 0x0061CFE8: LargeDoor05Object.ReleaseResources(m, host); break;
				case 0x0061D0B0: Assert.Equal(m.Eax, LargeDoor05Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061D1F4: LargeDoor05Object.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
