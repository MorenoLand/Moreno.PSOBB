using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SeabedTuriganeHost : RecordingObjectHost, ISeabedTuriganeHost
	{
		private readonly ReplayedValues _values;

		public SeabedTuriganeHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("r007BA468");
				case 0x0063E594:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x004067DC:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void RemoveFromEntityTable(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyParent(uint instance) => Machine.Call(0x0063A148).Ecx(instance).Add();
		public void ConstructParent(uint instance, uint parent) => Machine.Call(0x0063A198).Ecx(instance).Arg(parent).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("r005B8610");
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("r005B8638");
		}

		public void ApplySpawnParameters(uint instance) => Machine.Call(0x0063EA98).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void StopSound(int handle) => Machine.Call(0x008148D4).Arg(handle).Add();
		public void ReleaseSwitchLink(uint instance) => Machine.Call(0x0063E3B0).Ecx(instance).Add();
		public void FinishObject(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public float SetLinkedTarget(uint instance, uint first, uint second)
		{
			Machine.Call(0x00639E90).Ecx(instance).Arg(first).Arg(second).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("r00639E90"));
		}

		public uint IsTrapActive()
		{
			Machine.Call(0x00482A10).Add();
			return _values.Next("r00482A10");
		}

		public uint IsTrapTarget(uint instance)
		{
			Machine.Call(0x00506798).Arg(instance).Add();
			return _values.Next("r00506798");
		}

		public void StepIdle(uint instance) => Machine.Call(0x0063EA2C).Ecx(instance).Add();
		public void StepActive(uint instance) => Machine.Call(0x0063E834).Ecx(instance).Add();

		public uint NewMemory(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("r008581C5");
		}

		public void ConstructArchive(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return _values.Next("r008009DC");
		}

		public uint BuildAnimatedModel(uint model, uint frames)
		{
			Machine.Call(0x0078E9B0).Arg(model).Arg(frames).Add();
			return _values.Next("r0078E9B0");
		}

		public uint CreateModelInstance(uint count, uint animatedModel, uint textureFlag)
		{
			Machine.Call(0x0066F3D4).Arg(count).Arg(animatedModel).Arg(textureFlag).Add();
			return _values.Next("r0066F3D4");
		}

		public void DetachTextureList(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextureList(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
	}

	[Fact]
	public void SeabedTurigane_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063EBBC_seabed_turigane.json", 143, m =>
		{
			var host = new SeabedTuriganeHost(m);
			switch (m.Entry)
			{
				case 0x0063EFF8: SeabedTuriganeObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063EBBC: SeabedTuriganeObject.Destroy(m.Ecx, m, host); break;
				case 0x0063EC24: Assert.Equal(m.Eax, SeabedTuriganeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0063ED14: SeabedTuriganeObject.HandleMessage(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0063ED78:
					Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(),
						BitConverter.SingleToUInt32Bits(SeabedTuriganeObject.SetLinkedTarget(m.Ecx, m.Arg(0), m.Arg(1), host)));
					break;
				case 0x0063ED98: SeabedTuriganeObject.Update(m.Ecx, m, host); break;
				case 0x0063EE8C: SeabedTuriganeObject.Release(m, host); break;
				case 0x0063EEEC: SeabedTuriganeObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
