using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class MapObjectBatch195Host(LowRangeVector machine) : IVoShipDoorHost, IVs2Door01Host, ITomboHost
	{
		private readonly Dictionary<string, int> _next = [];

		private uint Next(string name)
		{
			if (!machine.Vector.TryGetProperty(name, out JsonElement list))
				return 0;
			uint[] values = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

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
		public void UnregisterEntity(uint instance) => machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyMotionObject(uint instance) => machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMotionObject(uint instance, uint argument) => machine.Call(0x006132E4).Ecx(instance).Arg(argument).Add();
		public void DestroyDoorBase(uint instance) => machine.Call(0x00619B10).Ecx(instance).Add();
		public void ConstructDoorBase(uint instance, uint argument) => machine.Call(0x00619DF0).Ecx(instance).Arg(argument).Add();
		public void FinishConstruction(uint instance) => machine.Call(0x0061C84C).Ecx(instance).Add();
		public void ApplySpawn(uint instance, uint spawn) => machine.Call(0x007BA33C).Ecx(instance).Arg(spawn).Add();
		public uint GetArchiveModel(uint archive, int index) { machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next("models"); }
		public uint GetArchiveTextures(uint archive, int index) { machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return Next("textures"); }
		public uint GetArchiveMotion(uint archive, int index) { machine.Call(0x005B8638).Ecx(archive).Arg(index).Add(); return Next("motions"); }
		public void InitializeColliders(uint instance, uint table, int count) => machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => machine.Call(0x007B4F54).Ecx(instance).Add();
		public int GetQuestFlag(int flag) { machine.Call(0x006BB254).Arg(flag).Add(); return (int)Next("quest"); }
		public void SetColliderFlags(uint instance, uint collider, uint bits) => machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void StepAnimation(uint instance) => machine.Call(0x0061347C).Ecx(instance).Add();
		public uint CheckDraw(uint instance, uint first, uint second) { machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add(); return Next("checkdraw"); }
		public int IsPlayerNear(uint instance, float rangeSquared) { machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add(); return (int)Next("near"); }
		public int IsInView(uint instance, float margin) { machine.Call(0x00613244).Ecx(instance).Arg(margin).Add(); return (int)Next("view"); }

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void BeginMeshDraw() => machine.Call(0x00835068).Add();
		public void EndMeshDraw() => machine.Call(0x00835078).Add();
		public void PushMatrix() => machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => machine.Call(0x00829CC8).Ecx(textures).Add();
		public void TranslateComponents(uint matrix, float x, float y, float z) => machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void DrawMesh(uint mesh) => machine.Call(0x00835120).Ecx(mesh).Add();
		public void DrawModelWithMotion(uint model, uint motion, uint record, uint frame) => machine.Call(0x008304E0).Arg(model).Arg(motion).Arg(record).Arg(frame).Add();
		public void SetColorRecord(uint color) => machine.Call(0x0082D710).Arg(color).Add();
		public void DisableRenderState() => machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => machine.Call(0x0082DAB0).Add();
		public void DrawModelNode(uint node) => machine.Call(0x0082E6B0).Arg(node).Add();
		public uint Allocate(int size) { machine.Call(0x008581C5).Arg(size).Add(); return Next("allocations"); }
		public void FreeMemory(uint block) => machine.Call(0x00857E98).Arg(block).Add();
		public void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4) =>
			machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument2).Arg(argument3).Arg(argument4).Add();
		public void PrepareArchive(uint archive) => machine.Call(0x005B90D0).Ecx(archive).Add();
		public void DeleteArchive(uint archive, int flags) => machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public uint LoadTextureArchive(uint name) { machine.Call(0x008009DC).Arg(name).Add(); return Next("texts"); }
		public void FreeTextureList(uint textures) { machine.Call(0x00800B5C).Arg(textures).Add(); Stores(0x00800B5C); }
		public int IsPaused() { machine.Call(0x004F7C84).Add(); return (int)Next("paused"); }
		public void CallEmptySlot(uint instance) => machine.Call(0x0061CDB0).Ecx(instance).Add();
		public int Random() { machine.Call(0x008587A5).Add(); return (int)Next("random"); }

		public double GetSine(uint angle)
		{
			machine.Call(0x0082DCBC).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(Next("sine"));
		}

		public double GetHorizontalDistanceSquared(uint first, uint second)
		{
			machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next("distance"));
		}

		public void AddVector(uint vector, uint addend) => machine.Call(0x0082EBAC).Ecx(vector).Edx(addend).Add();
		public void SubtractVector(uint vector, uint subtrahend) => machine.Call(0x0082F9C4).Ecx(vector).Edx(subtrahend).Add();

		public int NormalizeVector(uint vector)
		{
			machine.Call(0x007A9158).Arg(vector).Add();
			Stores(0x007A9158);
			return (int)Next("normalize");
		}

		public void PushMatrixCopy(uint source) => machine.Call(0x0082D990).Ecx(source).Add();

		public void TransformVector(uint matrix, uint source, uint destination)
		{
			machine.Call(0x0082EAB8).Ecx(matrix).Edx(source).Arg(destination).Add();
			Stores(0x0082EAB8);
		}

		public void DrawPosedModel(uint model, uint motion, uint frame) => machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public int GetAreaId() { machine.Call(0x00807AC0).Add(); return (int)Next("areas"); }
	}

	[Fact]
	public void VoShipDoor_MatchUnicornGolden() =>
		LowRangeVector.Replay("006222CC_vo_ship_door.json", 160, m =>
		{
			var host = new MapObjectBatch195Host(m);
			switch (m.Entry)
			{
				case 0x006222CC: VoShipDoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006222F0: VoShipDoorObject.Destroy(m.Ecx, m, host); break;
				case 0x00622358: VoShipDoorObject.Draw(m.Ecx, m, host); break;
				case 0x006224A4: VoShipDoorObject.Update(m.Ecx, m, host); break;
				case 0x006225AC: VoShipDoorObject.ReleaseArchive(m, host); break;
				case 0x00622648: Assert.Equal(m.Eax, VoShipDoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00622844: Assert.Equal(m.Eax, VoShipDoorObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Vs2Door01_MatchUnicornGolden() =>
		LowRangeVector.Replay("006228C8_vs2door01l.json", 80, m =>
		{
			var host = new MapObjectBatch195Host(m);
			switch (m.Entry)
			{
				case 0x006228C8: Vs2Door01Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006228EC: Vs2Door01Object.Destroy(m.Ecx, m, host); break;
				case 0x00622954: Vs2Door01Object.StepClosed(m.Ecx, m, host); break;
				case 0x006229A0: Vs2Door01Object.StepOpening(m.Ecx, m); break;
				case 0x006229D8: Vs2Door01Object.StepOpen(m.Ecx, m, host); break;
				case 0x00622A24: Vs2Door01Object.StepClosing(m.Ecx, m); break;
				case 0x00622A58: Vs2Door01Object.Draw(m.Ecx, m, host); break;
				case 0x00622C4C: Vs2Door01Object.ReleaseResources(m, host); break;
				case 0x00622D14: Assert.Equal(m.Eax, Vs2Door01Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00622DF0: Vs2Door01Object.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Tombo_MatchUnicornGolden() =>
		LowRangeVector.Replay("00622EC0_tombo.json", 131, m =>
		{
			var host = new MapObjectBatch195Host(m);
			switch (m.Entry)
			{
				case 0x00622EC0: TomboBaseObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00622EE4: TomboObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00622F08: TomboObject.Destroy(m.Ecx, m, host); break;
				case 0x00622F58: TomboBaseObject.Destroy(m.Ecx, m, host); break;
				case 0x00622FA8: TomboBaseObject.Update(m.Ecx, m, host); break;
				case 0x00623028: TomboBaseObject.StepFleeing(m.Ecx, m, host); break;
				case 0x00623070: TomboBaseObject.StepHovering(m.Ecx, m, host); break;
				case 0x00623120: Assert.Equal(m.Eax, (uint)TomboBaseObject.PickTarget(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host)); break;
				case 0x006232B0: TomboBaseObject.StepWandering(m.Ecx, m, host); break;
				case 0x0062333C: TomboBaseObject.StepResting(m.Ecx, m, host); break;
				case 0x006233E4: TomboBaseObject.Draw(m.Ecx, m, host); break;
				case 0x0062344C: TomboBaseObject.ReleaseArchive(m, host); break;
				case 0x006234E4: Assert.Equal(m.Eax, TomboObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00623690: Assert.Equal(m.Eax, TomboBaseObject.Construct(m.Ecx, m, host)); break;
				case 0x006237D4: Assert.Equal(m.Eax, TomboBaseObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
