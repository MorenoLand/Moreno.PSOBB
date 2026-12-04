using System;
using System.Linq;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class KenkyuComHost(LowRangeVector machine) : RecordingObjectHost(machine), ICapsuleMapObjectHost, ICapMotoSetupHost, IKenkyuComViewHost
	{
		private int _motion;

		public int View { get; init; }
		public uint Allocation { get; init; }
		public uint[] Motions { get; init; } = [];
		public uint DistanceBits { get; init; }
		public uint DefaultResult { get; init; }

		private uint Slot(uint instance, uint offset) => Machine.ReadUInt32(Machine.ReadUInt32(instance) + offset);

		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void DestroyCapsuleBase(uint instance) => Machine.Call(0x00628D94).Ecx(instance).Add();
		public void ConstructCapsuleBase(uint instance, uint argument) => Machine.Call(0x00628EF4).Ecx(instance).Arg(argument).Add();
		public void ApplySetData(uint instance, uint argument) => Machine.Call(0x007BA33C).Ecx(instance).Arg(argument).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void TransformColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void FinishCapsuleConstruction(uint instance) => Machine.Call(0x00628DE4).Ecx(instance).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableFog() => Machine.Call(0x0082DBAC).Add();
		public void RestoreFog() => Machine.Call(0x0082DAB0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void BeginMotion() => Machine.Call(0x00835F78).Add();
		public void EndMotion() => Machine.Call(0x0083603C).Add();

		public int IsInView(uint instance, uint first, uint second)
		{
			Machine.Call(Slot(instance, 0x24)).Ecx(instance).Arg(first).Arg(second).Add();
			return View;
		}

		public void MotionSlot2(uint motion, int first, int second) => Machine.Call(Slot(motion, 8)).Ecx(motion).Arg(first).Arg(second).Add();
		public void MotionSlot3(uint motion, int argument) => Machine.Call(Slot(motion, 0xC)).Ecx(motion).Arg(argument).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Allocation;
		}

		public void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(arg2).Arg(arg3).Arg(arg4).Add();

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint CreateMotion(int kind, uint node, int mode)
		{
			Machine.Call(0x0066F3D4).Arg(kind).Arg(node).Arg(mode).Add();
			return Motions[_motion++];
		}

		public void DeleteMotion(uint motion, int flags) => Machine.Call(Slot(motion, 0)).Ecx(motion).Arg(flags).Add();

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(DistanceBits);
		}

		public uint DefaultIsInView(uint instance, uint first, uint second)
		{
			Machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add();
			return DefaultResult;
		}

		void ICapMotoSetupHost.ConstructBase(uint instance, uint parent) => throw new NotSupportedException();
		void ICapMotoSetupHost.ApplySpawn(uint instance, uint spawn) => throw new NotSupportedException();
		void ICapMotoSetupHost.PlaceColliders(uint instance) => throw new NotSupportedException();
		void ICapMotoSetupHost.RegisterFieldEntity(uint instance) => throw new NotSupportedException();
		public void DestroyObjectBase(uint instance) => throw new NotSupportedException();
		public void SetDisplay(uint instance, int first, int second) => throw new NotSupportedException();
		public int GetMultiplayerSessionKind() => throw new NotSupportedException();
		public uint GetLoaderModel(uint loader, int index) => throw new NotSupportedException();
		public uint GetLoaderTextures(uint loader, int index) => throw new NotSupportedException();
		public void PrepareLoader(uint loader) => throw new NotSupportedException();
		public uint FindModelNode(uint model, int index) => throw new NotSupportedException();
		public void Scale(uint matrix, uint x, uint y, uint z) => throw new NotSupportedException();
		public void TranslateComponents(uint matrix, uint x, uint y, uint z) => throw new NotSupportedException();
		public void BeginMeshDraw() => throw new NotSupportedException();
		public void EndMeshDraw() => throw new NotSupportedException();
		public void DrawMesh(uint mesh) => throw new NotSupportedException();
		public void DrawMeshNode(uint node) => throw new NotSupportedException();
		public void DrawChunkModel(uint model) => throw new NotSupportedException();
		public int Random() => throw new NotSupportedException();
		public void MotionSlot4(uint motion) => throw new NotSupportedException();
	}

	[Fact]
	public void KenkyuComObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00616F6C_kenkyu_com.json", 66, m =>
		{
			var host = new KenkyuComHost(m)
			{
				View = m.Vector.TryGetProperty("view", out var view) ? unchecked((int)view.GetUInt32()) : 0,
				Allocation = m.Vector.TryGetProperty("allocated", out var allocated) ? allocated.GetUInt32() : 0,
				Motions = m.Vector.TryGetProperty("motions", out var motions) ? motions.EnumerateArray().Select(v => v.GetUInt32()).ToArray() : [],
				DistanceBits = m.Vector.TryGetProperty("distance", out var distance) ? distance.GetUInt32() : 0,
				DefaultResult = m.Vector.TryGetProperty("result", out var result) ? result.GetUInt32() : 0,
			};
			switch (m.Entry)
			{
				case 0x00616F6C: KenkyuComObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00616F90: KenkyuComObject.Destroy(m.Ecx, m, host); break;
				case 0x00616FF8: Assert.Equal(m.Eax, KenkyuComObject.IsInView(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00617050: KenkyuComObject.Draw(m.Ecx, m, host); break;
				case 0x006171A0: KenkyuComObject.Release(m, host); break;
				case 0x0061727C: Assert.Equal(m.Eax, KenkyuComObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0061735C: Assert.Equal(m.Eax, KenkyuComObject.Load(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
