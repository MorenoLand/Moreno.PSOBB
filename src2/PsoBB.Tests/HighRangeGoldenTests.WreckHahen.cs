using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class WreckHahenHost : RecordingObjectHost, IWreckHahenHost
	{
		private readonly ReplayedValues _values;

		public WreckHahenHost(LowRangeVector machine) : base(machine) => _values = new ReplayedValues(machine);

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("alloc");
		}

		public void ConstructDebrisBase(uint instance, uint kind) => Machine.Call(0x00641C18).Ecx(instance).Arg(kind).Add();
		public void DestroyDebrisBase(uint instance) => Machine.Call(0x00641218).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void Register(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"call_{function:X8}");
		}

		public void CallVirtualWithRecord(uint instance, uint function, ReadOnlySpan<uint> record) =>
			Machine.Call(function).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("new");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint IsPlayerWithin(uint instance, float squaredRange)
		{
			Machine.Call(0x00661E0C).Ecx(instance).Arg(squaredRange).Add();
			return _values.Next("call_00661E0C");
		}

		public int GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return unchecked((int)_values.Next("call_006DC358"));
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("call_0068D5A8");
		}

		public uint IsLobbyArea()
		{
			Machine.Call(0x0080A640).Add();
			return _values.Next("call_0080A640");
		}

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return unchecked((int)_values.Next("area"));
		}

		public void PlayMusic(uint name) => Machine.Call(0x00814AFC).Arg(name).Add();

		public void ReleaseFinishedChildren(uint container)
		{
			Machine.Call(0x00817574).Ecx(container).Add();
			if (_values.Next("children") != 0)
				Machine.WriteUInt32(WreckHahenMusicZone.HandledGlobal, 1);
		}

		public void ResetSpawnRecord(Span<uint> record)
		{
			Machine.Call(0x0080CA60).Arg(LowRangeCall.Stack).Add();
			for (int index = 0; index < record.Length; index++)
				record[index] = 0xA0000000u + (uint)index * 0x111;
		}
	}

	[Fact]
	public void WreckHahenObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("006420A0_wreck_hahen_objects.json", 63, m =>
		{
			var host = new WreckHahenHost(m);
			switch (m.Entry)
			{
				case 0x006420A0: Assert.Equal(m.Eax, WreckHahenObjects.ConstructB2EEB8(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00642338: Assert.Equal(m.Eax, WreckHahenObjects.ConstructB2EF60(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006424A8: Assert.Equal(m.Eax, WreckHahenObjects.ConstructB2F008(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006422C0: Assert.Equal(m.Eax, WreckHahenObjects.CreateB2EF60(m.Arg(0), m, host)); break;
				case 0x00642430: Assert.Equal(m.Eax, WreckHahenObjects.CreateB2F008(m.Arg(0), m, host)); break;
				case 0x0064224C: WreckHahenObjects.DeletingDestroyB2EF60(m.Ecx, m.Arg(0), m, host); break;
				case 0x00642270: WreckHahenObjects.DestroyB2EF60(m.Ecx, m, host); break;
				case 0x006423BC: WreckHahenObjects.DeletingDestroyB2F008(m.Ecx, m.Arg(0), m, host); break;
				case 0x006423E0: WreckHahenObjects.DestroyB2F008(m.Ecx, m, host); break;
				case 0x00642D3C: WreckHahenObjects.DeletingDestroyB2F1B8(m.Ecx, m.Arg(0), m, host); break;
				case 0x00642D60: WreckHahenObjects.DestroyB2F1B8(m.Ecx, m, host); break;
				case 0x0064252C: Assert.Equal(m.Eax, WreckHahenObjects.CallSlot0C(m.Ecx, m, host)); break;
				case 0x00642534: Assert.Equal(m.Eax, WreckHahenObjects.ActivateIfReady(m.Ecx, m, host)); break;
				case 0x00642170: WreckHahenObjects.LoadArchives(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WreckHahenMusicZone_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064255C_wreck_hahen_music_zone.json", 105, m =>
		{
			var host = new WreckHahenHost(m);
			switch (m.Entry)
			{
				case 0x0064255C: WreckHahenMusicZone.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00642580: WreckHahenMusicZone.Destroy(m.Ecx, m, host); break;
				case 0x0064266C: Assert.Equal(m.Eax, WreckHahenMusicZone.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0064278C: Assert.Equal(m.Eax, WreckHahenMusicZone.ClassifyProximity(m.Ecx, m, host)); break;
				case 0x00642724: WreckHahenMusicZone.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WreckHahenMusicController_MatchUnicornGolden() =>
		LowRangeVector.Replay("006425D0_wreck_hahen_music_controller.json", 88, m =>
		{
			var host = new WreckHahenHost(m);
			switch (m.Entry)
			{
				case 0x006425D0: WreckHahenMusicController.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006425F4: WreckHahenMusicController.Destroy(m.Ecx, m, host); break;
				case 0x00642BDC: Assert.Equal(m.Eax, WreckHahenMusicController.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00642824: WreckHahenMusicController.Update(m.Ecx, m, host); break;
				case 0x00642C10: WreckHahenMusic.InitializeConstants(m); break;
				case 0x00642C30: WreckHahenMusic.PlayAreaMusic(m, host); break;
				case 0x006427E8: WreckHahenMusic.SwitchTrack(m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WreckHahenMusicSetup_MatchUnicornGolden() =>
		LowRangeVector.Replay("006428BC_wreck_hahen_music_setup.json", 14, m =>
		{
			var host = new WreckHahenHost(m);
			WreckHahenMusic.Initialize(m, host);
		});
}
