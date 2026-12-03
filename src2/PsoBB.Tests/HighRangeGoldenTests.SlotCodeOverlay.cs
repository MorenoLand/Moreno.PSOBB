using System;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SlotCodeOverlayTestHost(LowRangeVector machine) : RecordingObjectHost(machine), ISlotCodeOverlayHost
	{
		private readonly ReplayedValues _values = new(machine);

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public uint FindPlayer(uint index)
		{
			Machine.Call(0x0068D5A8).Arg(index).Add();
			return _values.Next("ret0068D5A8");
		}

		public int GetTeamAffiliation(uint entity)
		{
			Machine.Call(0x007BA980).Ecx(entity).Add();
			return unchecked((int)_values.Next("ret007BA980"));
		}

		// 0x006A8354 runs for real in the fixture (a leaf over one word), so it leaves no log line.
		public int ReadSlotCode(uint record) => SlotCode(Machine.ReadUInt16(record + 2));

		public int ReadSlotCode(ReadOnlySpan<byte> records, int index) => SlotCode(BinaryPrimitives.ReadUInt16LittleEndian(records[(index * SlotCodeOverlayObject.RecordSize + 2)..]));

		public void ConstructRecordArray(Span<byte> array, uint size, uint count, uint constructor, uint destructor) =>
			Machine.Call(0x00858736).Arg(LowRangeCall.Stack).Arg(size).Arg(count).Arg(constructor).Arg(destructor).Add();

		public void DestructRecordArray(Span<byte> array, uint size, uint count, uint destructor) =>
			Machine.Call(0x008586D6).Arg(LowRangeCall.Stack).Arg(size).Arg(count).Arg(destructor).Data(array[..0x60]).Add();

		public uint FindEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("ret007B4D18");
		}

		public void SendEntityNotice(uint function, uint target, uint source, int kind, float amount, int first, int second, int third) =>
			Machine.Call(function).Ecx(target).Arg(source).Arg(kind).Arg(amount).Arg(first).Arg(second).Arg(third).Add();

		public void RunEnabledSoundCommand() => Machine.Call(0x00814EE4).Add();
		public void RunHudSlotAction(uint slot) => Machine.Call(0x007181B8).Arg(slot).Add();
		public void PlaySoundAt(int soundId, uint position, int offset, int flags) =>
			Machine.Call(0x00814298).Arg(soundId).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void ResetOverlayMarkers() => Machine.Call(0x0067CE7C).Add();
		public void ResetOverlayMarkersAlternate() => Machine.Call(0x0067D134).Add();
		public void SendSlotNotice(uint slot, int code, int value) => Machine.Call(0x005BCEE4).Arg(slot).Arg(code).Arg(value).Add();

		public uint FindSlotLinks(uint id)
		{
			Machine.Call(0x0069B6C0).Arg(id).Add();
			return _values.Next("ret0069B6C0");
		}

		public void ApplyTeamAffiliation(int team, uint target) => Machine.Call(0x0069B5AC).Arg(team).Arg(target).Add();

		private static int SlotCode(ushort word)
		{
			int code = unchecked((short)word);
			return code is >= 0 and < 6 ? code : code == -1 ? -1 : 0;
		}
	}

	[Fact]
	public void SlotCodeOverlay_MatchUnicornGolden() =>
		LowRangeVector.Replay("0067E4C4_slot_code_overlay.json", 60, m =>
		{
			var host = new SlotCodeOverlayTestHost(m);
			switch (m.Entry)
			{
				case 0x0067E4C4:
					SlotCodeOverlayObject.SpawnForTeam(m.Arg(0), m.Arg(1), m, host);
					break;
				case 0x0067E97C:
					Assert.Equal(m.Eax, SlotCodeOverlayObject.IsLocalTeamPeer(m.Vector.GetProperty("eaxIn").GetUInt32(), m.Bytes(m.Edx, 0x18), m, host) ? 1u : 0u);
					break;
				case 0x0067E9E0:
					ReadOnlySpan<uint> counts = MemoryMarshal.Cast<byte, uint>(m.Bytes(m.Arg(2), 16));
					Assert.Equal(m.Eax, SlotCodeOverlayObject.Construct(m.Ecx, m.Arg(0), m.Bytes(m.Arg(1), 0x60), counts, m.Arg(3), m.Arg(4), m, host));
					break;
				default:
					throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
