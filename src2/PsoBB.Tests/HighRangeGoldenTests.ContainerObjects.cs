using System;
using System.Linq;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ContainerHost(LowRangeVector machine) : RecordingObjectHost(machine), INativeObjectHost, IContainerObjectHost
	{
		private int _allocation;
		private int _model;
		private int _textures;

		public uint[] Allocations { get; init; } = [];
		public uint[] Models { get; init; } = [];
		public uint[] TextureLists { get; init; } = [];

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Allocations[_allocation++];
		}

		private uint Slot(uint instance, uint offset) => Machine.ReadUInt32(Machine.ReadUInt32(instance) + offset);

		public void ReleaseTextures(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();
		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint GetLoaderModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Models[_model++];
		}

		public uint GetLoaderTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return TextureLists[_textures++];
		}

		public void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();
		public void PlayBreakSound(uint instance) => Machine.Call(0x0064DE10).Ecx(instance).Add();

		public void CallSlot23(uint instance, int first, float second) =>
			Machine.Call(Slot(instance, 0x5C)).Ecx(instance).Arg(first).Arg(second).Add();

		public void CallSlot81(uint instance) => Machine.Call(Slot(instance, 0x144)).Ecx(instance).Add();
		public void StartHitEffect(uint instance, uint argument) => Machine.Call(0x0064EB14).Ecx(instance).Arg(argument).Add();
		public void MarkLinkedObject(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();
	}

	private const uint ContainerResult = 0x40F10000;

	[Fact]
	public void ContainerObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("0061780C_container_fragments.json", 33, m =>
		{
			static uint[] Words(LowRangeVector machine, string name) =>
				machine.Vector.TryGetProperty(name, out var value) ? value.EnumerateArray().Select(v => v.GetUInt32()).ToArray() : [];
			var host = new ContainerHost(m) { Allocations = Words(m, "alloc"), Models = Words(m, "models"), TextureLists = Words(m, "textures") };
			switch (m.Entry)
			{
				case 0x0061780C:
					m.WriteUInt32(ContainerResult, BitConverter.SingleToUInt32Bits(ContainerObjects.CallSlot23AndGetConstant(m.Ecx, m, host)));
					break;
				case 0x00617824: ContainerObjects.ReleaseResources(m, host); break;
				case 0x0061788C: ContainerObjects.Break(m.Ecx, m, host); break;
				case 0x00617B50: ContainerObjects.HandleHit(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
