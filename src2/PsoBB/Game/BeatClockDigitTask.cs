using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the beat clock digit task (vtable <c>0x00B347C8</c>); it also builds the glow object, so it includes that host.</summary>
public interface IBeatClockDigitTaskHost : IBeatClockGlowHost
{
	/// <summary>0x007C1100 (thiscall, one argument, ret 4): whether the pad's word at +0x48 holds the mask.</summary>
	/// <param name="pad">The pad record address.</param>
	/// <param name="mask">The mask.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint PadWordHolds(uint pad, uint mask);

	/// <summary>0x007C1160 (thiscall, one argument, ret 4): whether a button of the mask is pressed on a controller record.</summary>
	/// <param name="pad">The pad record address.</param>
	/// <param name="mask">The mask.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint PadButtonPressed(uint pad, uint mask);

	/// <summary>0x0077BAB4 (cdecl): the current Swatch beat, 0 to 999.</summary>
	/// <returns>The beat.</returns>
	int GetSwatchBeat();

	/// <summary>0x0082E900 (cdecl, one argument, ret 4): the absolute value of a float passed as a raw dword, returned in <c>st0</c>.</summary>
	/// <param name="value">The float's bits.</param>
	/// <returns>The value the original leaves in <c>st0</c>.</returns>
	double GetAbsoluteValue(uint value);

	/// <summary>0x006671CC (thiscall, four arguments, ret 0x10): constructs a beat marker with one flag from a three-float record.</summary>
	/// <param name="instance">The new object's address.</param>
	/// <param name="record">The address of the record (three floats are read).</param>
	/// <param name="flag">The flag.</param>
	/// <param name="size">The sign-extended size word.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructBeatMarker(uint instance, uint record, uint flag, uint size, uint taskList);

	/// <summary>0x00667178 (thiscall, five arguments, ret 0x14): constructs a beat marker with two flags from a three-float record.</summary>
	/// <param name="instance">The new object's address.</param>
	/// <param name="record">The address of the record (three floats are read).</param>
	/// <param name="firstFlag">The first flag.</param>
	/// <param name="secondFlag">The second flag.</param>
	/// <param name="size">The sign-extended size word.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructBeatMarkerWithFlags(uint instance, uint record, uint firstFlag, uint secondFlag, uint size, uint taskList);
}

/// <summary>
/// The beat clock digit task (vtable <see cref="Vtable"/>): when the Swatch beat changes by one or wraps, it selects the digit row of the beat's last digit, copies
/// it into the glow settings and creates the glow object and four markers.
/// </summary>
public static class BeatClockDigitTask
{
	/// <summary>The vtable of the task (its update is slot 1).</summary>
	public const uint Vtable = 0x00B347C8;

	/// <summary>The pad record the two key tests read.</summary>
	public const uint PadRecord = 0x00AAE75C;

	/// <summary>The mask the first key test uses.</summary>
	public const uint FirstMaskGlobal = 0x00A0F688;

	/// <summary>The mask the second key test uses.</summary>
	public const uint SecondMaskGlobal = 0x00A0F67C;

	/// <summary>The first counter, a dword whose low word is tested.</summary>
	public const uint FirstCounterGlobal = 0x00A8FC44;

	/// <summary>The second counter, a dword whose low word is tested.</summary>
	public const uint SecondCounterGlobal = 0x00A8FC48;

	/// <summary>The task list for the glow object.</summary>
	public const uint GlowTaskListGlobal = 0x00ACA374;

	/// <summary>The task list for the markers.</summary>
	public const uint MarkerTaskListGlobal = 0x00ACA360;

	/// <summary>The size word of the markers.</summary>
	public const uint MarkerSizeGlobal = 0x00A8FBB4;

	/// <summary>The table of ten digit rows of <see cref="RowSize"/> bytes.</summary>
	public const uint DigitTable = 0x009C9000;

	/// <summary>The size of one digit row and of the setting table it replaces.</summary>
	public const int RowSize = 0x54;

	/// <summary>The offset of the last beat the task saw.</summary>
	public const uint LastBeatOffset = 0x1C;

	/// <summary>
	/// The <c>0x00666608</c> update: clears the counters when both key tests pass, wraps counter words that reached 999, reads the beat and, when it differs from the one
	/// at +0x1C by one or by 999, copies the digit row of its last digit over the glow settings and creates the glow object and the four markers; then stores the beat.
	/// </summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00666608)]
	public static void Update(uint instance, INativeMemory memory, IBeatClockDigitTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint counter;
		if (host.PadWordHolds(PadRecord, memory.ReadUInt32(FirstMaskGlobal)) == 0)
			counter = memory.ReadUInt32(SecondCounterGlobal);
		else if (host.PadButtonPressed(PadRecord, memory.ReadUInt32(SecondMaskGlobal)) == 0)
			counter = memory.ReadUInt32(SecondCounterGlobal);
		else
		{
			counter = 0;
			memory.WriteUInt32(FirstCounterGlobal, 0);
			memory.WriteUInt32(SecondCounterGlobal, 0);
		}
		if ((short)counter >= 0x3E7)
			memory.WriteUInt32(SecondCounterGlobal, 0);
		else if ((short)memory.ReadUInt16(FirstCounterGlobal) >= 0x3E7)
			memory.WriteUInt32(FirstCounterGlobal, 0);
		int beat = host.GetSwatchBeat();
		int elapsed = unchecked(beat - (int)memory.ReadUInt32(instance + LastBeatOffset));
		int change = FloatingPointMath.TruncateToInt32(host.GetAbsoluteValue(BitConverter.SingleToUInt32Bits((float)elapsed)));
		if (change == 1 || change == 0x3E7)
		{
			memory.WriteUInt16(0x00A8FC12, 1);
			int digit = beat - beat / 10 * 10;
			digit = digit >= 10 ? 9 : digit < 0 ? 0 : digit;
			uint row = DigitTable + (uint)(digit * RowSize);
			for (uint offset = 0; offset < RowSize; offset += 4)
				memory.WriteUInt32(BeatClockGlowObject.SettingsGlobal + offset, memory.ReadUInt32(row + offset));
			uint glow = host.Allocate(0x3AC);
			if (glow != 0)
				BeatClockGlowObject.Construct(glow, memory.ReadUInt32(GlowTaskListGlobal), memory, host);
			uint marker = host.Allocate(0x44);
			if (marker != 0)
				host.ConstructBeatMarker(marker, 0x00A8FBD8, 1, Size(memory), memory.ReadUInt32(MarkerTaskListGlobal));
			marker = host.Allocate(0x44);
			if (marker != 0)
				host.ConstructBeatMarker(marker, 0x00A8FBCC, 0, Size(memory), memory.ReadUInt32(MarkerTaskListGlobal));
			marker = host.Allocate(0x44);
			if (marker != 0)
				host.ConstructBeatMarkerWithFlags(marker, 0x009C937C, 1, 1, Size(memory), memory.ReadUInt32(MarkerTaskListGlobal));
			marker = host.Allocate(0x44);
			if (marker != 0)
				host.ConstructBeatMarkerWithFlags(marker, 0x009C9370, 0, 1, Size(memory), memory.ReadUInt32(MarkerTaskListGlobal));
		}
		memory.WriteUInt32(instance + LastBeatOffset, unchecked((uint)beat));
	}

	private static uint Size(INativeMemory memory) => unchecked((uint)(int)(short)memory.ReadUInt16(MarkerSizeGlobal));
}
