using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FieldEffectArchiveTestHost(LowRangeVector machine) : ResultsRecordingHost(machine), IFieldEffectArchiveHost
	{
		public uint NewMemory(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return Next(0x008581C5); }

		public void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument3).Arg(argument4).Arg(argument5).Add();

		public uint LoadTextureArchive(uint name) { Machine.Call(0x008009DC).Arg(name).Add(); return Next(0x008009DC); }

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
	}

	[Fact]
	public void FieldEffectArchiveResources_MatchUnicornGolden() =>
		LowRangeVector.Replay("006679A4_field_effect_archives.json", 13, m =>
		{
			var host = new FieldEffectArchiveTestHost(m);
			switch (m.Entry)
			{
				case 0x006679A4: FieldEffectArchiveResources.LoadPairedArchive(m, host); break;
				case 0x00667C3C: FieldEffectArchiveResources.InitializeTuning(m); break;
				case 0x0066809C: FieldEffectArchiveResources.ReleaseNarrowArchive(m, host); break;
				case 0x00668368: FieldEffectArchiveResources.ReleaseWideArchive(m, host); break;
				case 0x00668388: FieldEffectArchiveResources.LoadWideArchive(m, host); break;
				case 0x0066840C: FieldEffectArchiveResources.LoadNarrowArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
