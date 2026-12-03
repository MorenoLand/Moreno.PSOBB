using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ExplosiveMachineHost : RecordingObjectHost, IExplosiveMachineHost
	{
		private readonly ReplayedValues _values;

		public ExplosiveMachineHost(LowRangeVector machine) : base(machine) => _values = new ReplayedValues(machine);

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("allocations");
		}

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("players");
		}

		public float GetDistance(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public void SpawnEffect(uint position, int effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12).Add();

		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters) =>
			Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(parameters).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModelTree(uint root) => Machine.Call(0x00831758).Ecx(root).Add();
		public void DestroyMotionObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMotionObject(uint instance, uint argument) => Machine.Call(0x006132E4).Ecx(instance).Arg(argument).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
	}

	private static void ReplayExplosive(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new ExplosiveMachineHost(m);
			switch (m.Entry)
			{
				case 0x006249EC: ExplosiveMachineObject.DeletingDestroyBase(m.Ecx, m.Arg(0), m, host); break;
				case 0x00624A6C: ExplosiveMachineObject.DeletingDestroyFirst(m.Ecx, m.Arg(0), m, host); break;
				case 0x00624A90: ExplosiveMachineObject.DestroyFirst(m.Ecx, m, host); break;
				case 0x00624B6C: ExplosiveMachineObject.DeletingDestroySecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x00624B90: ExplosiveMachineObject.DestroySecond(m.Ecx, m, host); break;
				case 0x00624C04: ExplosiveMachineObject.DeletingDestroyThird(m.Ecx, m.Arg(0), m, host); break;
				case 0x00624C28: ExplosiveMachineObject.DestroyThird(m.Ecx, m, host); break;
				case 0x00624C9C: ExplosiveMachineObject.Draw(m.Ecx, m, host); break;
				case 0x00624CE4: ExplosiveMachineObject.Update(m.Ecx, m, host); break;
				case 0x00624FB4: ExplosiveMachineObject.ReleaseArchive(m, host); break;
				case 0x0062504C: Assert.Equal(m.Eax, ExplosiveMachineObject.ConstructFirst(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00625218: Assert.Equal(m.Eax, ExplosiveMachineObject.ConstructSecond(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006253E4: Assert.Equal(m.Eax, ExplosiveMachineObject.ConstructThird(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00625538: ExplosiveMachineObject.InitializeConstants(m); break;
				case 0x00625558: Assert.Equal(m.Eax, ExplosiveMachineObject.Load(m, host)); break;
				case 0x006255DC: SwitchMapObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00625600: SwitchMapObject.Destroy(m.Ecx, m, host); break;
				case 0x00625650:
					Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(), BitConverter.SingleToUInt32Bits(SwitchMapObject.GetDefaultValue()));
					break;
				case 0x00625658: Assert.Equal(m.Eax, SwitchMapObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ExplosiveMachine_MatchesUnicornGolden() => ReplayExplosive("006249EC_explosive_machine.json", 66);

	[Fact]
	public void ExplosiveMachineUpdate_MatchesUnicornGolden() => ReplayExplosive("00624CE4_explosive_update.json", 48);
}
