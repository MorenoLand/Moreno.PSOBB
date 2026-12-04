using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class OVs2Host(LowRangeVector machine) : RecordingObjectHost(machine), INativeObjectHost, IOVs2ObjectsHost
	{
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("alloc");
		}

		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void ApplySetData(uint instance, uint record) => Machine.Call(0x007BA33C).Ecx(instance).Arg(record).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CreateAttachedObject(uint argument)
		{
			Machine.Call(0x0065F960).Arg(argument).Add();
			return _values.Next("attached");
		}

		public uint GetLoaderModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("model");
		}

		public uint GetLoaderTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public uint GetLoaderMotion(uint archive, int index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("motion");
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("new");
		}

		public void ConstructArchive(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void ReleaseTextures(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();

		public void RegisterModel(uint kind, uint model, uint textures, uint scale, uint flags) =>
			Machine.Call(0x006086E8).Arg(kind).Arg(model).Arg(textures).Arg(scale).Arg(flags).Add();

		public void ConstructControlBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void InitializeControlBase(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void ConstructControlPart(uint part) => Machine.Call(0x0057713C).Ecx(part).Add();
		public void ArmControlPart(uint part) => Machine.Call(0x0057739C).Ecx(part).Add();
		public void UpdateControlPart(uint part) => Machine.Call(0x005771A4).Ecx(part).Add();

		public uint CheckControlPart(uint part, uint position)
		{
			Machine.Call(0x0057725C).Ecx(part).Arg(position).Add();
			return _values.Next("ready");
		}

		public void SetEntityMask(uint instance, uint first, uint second) => Machine.Call(0x007B52C4).Ecx(instance).Arg(first).Arg(second).Add();
		public void SetEntityState(uint instance, uint first, uint second) => Machine.Call(0x007B52EC).Ecx(instance).Arg(first).Arg(second).Add();

		public uint GetSessionMode()
		{
			Machine.Call(0x006DC358).Add();
			return _values.Next("mode");
		}

		public uint IsFrameSuspended()
		{
			Machine.Call(0x004F7C84).Add();
			return _values.Next("frozen");
		}

		public void MarkLinkedObject(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();
		public void BroadcastTargetProbe(uint instance, int mode) => Machine.Call(0x006946A8).Arg(instance).Arg(mode).Add();

		public uint FindEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("found");
		}

		public void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();

		public void PlaySound(int sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00570100:
				case 0x00570200:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void CallSetData(uint instance, uint function, ushort mode, uint flag)
		{
			Assert.Equal(0x006401FCu, function);
			OVs2ControlObject.SetDataMode(instance, mode, flag, Machine, this);
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public void DestroyGateBase(uint instance) => Machine.Call(0x00668560).Ecx(instance).Add();
		public void ConstructGateBase(uint instance, uint first, uint second) => Machine.Call(0x00668AD8).Ecx(instance).Arg(first).Arg(second).Add();
		public void UpdateGateBase(uint instance) => Machine.Call(0x00669048).Ecx(instance).Add();
		public void RefreshGateBase(uint instance) => Machine.Call(0x00668C58).Ecx(instance).Add();
		public void DestroyStartGoalBase(uint instance) => Machine.Call(0x0066873C).Ecx(instance).Add();
		public void ConstructStartGoalBase(uint instance, uint first, uint second) => Machine.Call(0x0066982C).Ecx(instance).Arg(first).Arg(second).Add();
		public void UpdateStartGoalBase(uint instance) => Machine.Call(0x006698E0).Ecx(instance).Add();
		public void RefreshStartGoalBase(uint instance) => Machine.Call(0x00669BD8).Ecx(instance).Add();
		public void ShowDebugText(uint id, uint text) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Add();

		public uint GetSessionKind()
		{
			Machine.Call(0x0078B1C4).Add();
			return _values.Next("kind");
		}
	}

	[Fact]
	public void OVs2Control_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063FCBC_vs2_control.json", 65, m =>
		{
			var host = new OVs2Host(m);
			switch (m.Entry)
			{
				case 0x0063FCBC: Assert.Equal(m.Eax, OVs2NodeObjects.ConstructFourth(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063FDA0: Assert.Equal(m.Eax, OVs2NodeObjects.CreateFifth(m.Arg(0), m, host)); break;
				case 0x0063FE18: Assert.Equal(m.Eax, OVs2NodeObjects.ConstructFifth(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063FEFC: Assert.Equal(m.Eax, OVs2ControlObject.Create(m.Arg(0), m, host)); break;
				case 0x0063FF74: Assert.Equal(m.Eax, OVs2ControlObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006400B0: OVs2ControlObject.Draw(m.Ecx, m, host); break;
				case 0x0064019C: OVs2ControlObject.Update(m.Ecx, m, host); break;
				case 0x006401D4: OVs2ControlObject.MarkBroken(m.Ecx, m, host); break;
				case 0x006401F0: OVs2ControlObject.ProbeTargets(m.Ecx, host); break;
				case 0x006401FC: OVs2ControlObject.SetData(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void OVs2Receive_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006403F0_vs2_receive.json", 64, m => OVs2ControlObject.ReceiveRecord(m.Arg(0), m, new OVs2Host(m)));

	[Fact]
	public void OVs2Gates_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006406E4_vs2_gates.json", 192, m =>
		{
			var host = new OVs2Host(m);
			switch (m.Entry)
			{
				case 0x006406E4: OVs2Archive.ResetTuning(m); break;
				case 0x00640704: OVs2Archive.Load(m, host); break;
				case 0x006408A4: OVs2Archive.Release(m, host); break;
				case 0x006407BC: OVs2GateObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006407E0: OVs2GateObject.Destroy(m.Ecx, m, host); break;
				case 0x006408D8: OVs2GateObject.Update(m.Ecx, m, host); break;
				case 0x00640930: OVs2GateObject.Draw(m.Ecx, m, host); break;
				case 0x006409CC: OVs2GateObject.ShowDirection(m.Ecx, m, host); break;
				case 0x00640A04: Assert.Equal(m.Eax, OVs2GateObject.Create(m.Arg(0), m, host)); break;
				case 0x00640A80: Assert.Equal(m.Eax, OVs2GateObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00640830: OVs2StartGoalObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00640854: OVs2StartGoalObject.Destroy(m.Ecx, m, host); break;
				case 0x00640B84: OVs2StartGoalObject.Update(m.Ecx, m, host); break;
				case 0x00640C10: OVs2StartGoalObject.Draw(m.Ecx, m, host); break;
				case 0x00640CAC: OVs2StartGoalObject.ShowDirection(m.Ecx, m, host); break;
				case 0x00640D08: Assert.Equal(m.Eax, OVs2StartGoalObject.Create(m.Arg(0), m, host)); break;
				case 0x00640D84: Assert.Equal(m.Eax, OVs2StartGoalObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
