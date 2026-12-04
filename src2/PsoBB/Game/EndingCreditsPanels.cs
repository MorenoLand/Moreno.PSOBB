using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The ending credits panel group (vtable <c>0x00B38080</c>) with its four panels (vtable <c>0x00B38090</c>, 0xA0 bytes each, a 32-point outline in words from +0x1C),
/// and the scroll value stepping the group's update runs. The scroll values are four-entry tables of current (0x00A90050), rate (0x00A90060) and target (0x00A90070) values:
/// floats at indices 0, 1 and 3 and a 16-bit angle at index 2.
/// </summary>
public static class EndingCreditsPanels
{
	/// <summary>The panel group's vtable.</summary>
	public const uint GroupVtable = 0x00B38080;

	/// <summary>The panel's vtable.</summary>
	public const uint PanelVtable = 0x00B38090;

	/// <summary>The word the group stores at +4.</summary>
	public const uint GroupWordGlobal = 0x009CA5C8;

	/// <summary>The word each panel stores at +4.</summary>
	public const uint PanelWordGlobal = 0x009CA5CC;

	/// <summary>The table of outline point pairs (two signed words per panel).</summary>
	public const uint OutlineTable = 0x009CA5D0;

	/// <summary>The four initial rate dwords copied into the rate values.</summary>
	public const uint InitialRates = 0x00A90020;

	/// <summary>The four per-input step values.</summary>
	public const uint InputSteps = 0x00A90030;

	/// <summary>The current scroll values.</summary>
	public const uint CurrentValues = 0x00A90050;

	/// <summary>The scroll rates.</summary>
	public const uint RateValues = 0x00A90060;

	/// <summary>The scroll targets.</summary>
	public const uint TargetValues = 0x00A90070;

	/// <summary>The pad object.</summary>
	public const uint Pad = 0x00AAE75C;

	/// <summary>The first button mask global.</summary>
	public const uint MaskGlobalA = 0x00A0F688;

	/// <summary>The second button mask global.</summary>
	public const uint MaskGlobalB = 0x00A0F684;

	/// <summary>The local player slot global.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The clamp floats: a lower and an upper limit for each of the indices 0, 1 and 3 at 0x0093BB50, 0x0093BB58 and 0x0093BB60.</summary>
	public const uint ClampLimits = 0x0093BB50;

	/// <summary>The zero constant the stepping compares the rates with.</summary>
	public const uint ZeroConstant = 0x0093BB4C;

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint FloatBits(float value) => BitConverter.SingleToUInt32Bits(value);

	/// <summary>
	/// The <c>0x0067B544</c> factory (cdecl, one argument): allocates the 0x20-byte group (<c>0x005CABA4</c>), constructs it under <paramref name="parent"/>, stores
	/// <see cref="GroupVtable"/>, and then creates four 0xA0-byte panels under the group, each with <see cref="PanelVtable"/>, an outline of 32 copies of one point pair read from
	/// <see cref="OutlineTable"/> (the first word moved by one when the remainder test matches) and 1.0f at +0x9C. It stores 0x1E at the group's +0x1C and copies the four
	/// initial rates into the rate values. Returns zero when the group allocation fails; a failed panel allocation skips that panel.
	/// </summary>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The group, or zero.</returns>
	[Original(0x0067B544)]
	public static uint CreatePanelGroup(uint parent, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint group = host.Allocate(0x20);
		if (group == 0)
		{
			return 0;
		}

		host.ConstructBase(group, parent);
		memory.WriteUInt32(group, GroupVtable);
		memory.WriteUInt32(unchecked(group + 4), memory.ReadUInt32(GroupWordGlobal));
		for (uint index = 0; index < 4; index++)
		{
			uint panel = host.Allocate(0xA0);
			if (panel == 0)
			{
				continue;
			}

			host.ConstructBase(panel, group);
			memory.WriteUInt32(panel, PanelVtable);
			memory.WriteUInt32(unchecked(panel + 4), memory.ReadUInt32(PanelWordGlobal));
			int first = unchecked((short)memory.ReadUInt16(unchecked(OutlineTable + index * 4)));
			int second = unchecked((short)memory.ReadUInt16(unchecked(OutlineTable + index * 4 + 2)));
			int remainder = first % 3;
			if ((second & 1) != 0 ? remainder == 2 : remainder == 1)
			{
				first = first + 1 < 0x16 ? first + 1 : first - 1;
			}

			memory.WriteUInt32(unchecked(panel + 0x9C), 0x3F800000);
			for (uint offset = 0x1C; offset < 0x9C; offset += 4)
			{
				memory.WriteUInt16(unchecked(panel + offset), (ushort)first);
				memory.WriteUInt16(unchecked(panel + offset + 2), (ushort)second);
			}
		}

		uint rate0 = memory.ReadUInt32(InitialRates);
		uint rate1 = memory.ReadUInt32(InitialRates + 4);
		uint rate2 = memory.ReadUInt32(InitialRates + 8);
		uint rate3 = memory.ReadUInt32(InitialRates + 12);
		memory.WriteUInt32(unchecked(group + 0x1C), 0x1E);
		memory.WriteUInt32(RateValues, rate0);
		memory.WriteUInt32(RateValues + 4, rate1);
		memory.WriteUInt32(RateValues + 8, rate2);
		memory.WriteUInt32(RateValues + 12, rate3);
		return group;
	}

	/// <summary>The <c>0x0067B068</c> deleting destructor of the group (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The group's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067B068)]
	public static void DeletingDestroyGroup(uint instance, uint flags, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyGroup(value, memory, host), host);
	}

	/// <summary>The <c>0x0067B08C</c> destructor of the group: stores <see cref="GroupVtable"/> and runs the base destructor.</summary>
	/// <param name="instance">The group's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067B08C)]
	public static void DestroyGroup(uint instance, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Destroy(instance, GroupVtable, memory, host);
	}

	/// <summary>The <c>0x0067B0DC</c> deleting destructor of a panel (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The panel's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067B0DC)]
	public static void DeletingDestroyPanel(uint instance, uint flags, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyPanel(value, memory, host), host);
	}

	/// <summary>The <c>0x0067B100</c> destructor of a panel: stores <see cref="PanelVtable"/> and runs the base destructor.</summary>
	/// <param name="instance">The panel's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067B100)]
	public static void DestroyPanel(uint instance, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Destroy(instance, PanelVtable, memory, host);
	}

	/// <summary>
	/// The <c>0x0067B150</c> group update (thiscall): counts the timer at +0x1C down (a negative result becomes zero); when it reaches zero and the pad holds either button mask
	/// it sends the 12-byte record <c>92 03</c>, the local slot reduced to its sign and low two bits, and a float chosen by that value (index 2: the angle value moved by the
	/// input step; otherwise the current value moved by its step and limited), then re-arms the timer with 0x1E. It always steps the scroll values. The record's bytes 2-3 and, for a
	/// negative index, its float are never written by the original (uninitialized stack); the port sends zero.
	/// </summary>
	/// <param name="instance">The group's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067B150)]
	public static void Update(uint instance, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int timer = unchecked((int)memory.ReadUInt32(unchecked(instance + 0x1C)) - 1);
		if (timer < 0)
		{
			timer = 0;
		}

		memory.WriteUInt32(unchecked(instance + 0x1C), (uint)timer);
		if (timer == 0 && host.IsPadButtonPressed(Pad, memory.ReadUInt32(MaskGlobalA) | memory.ReadUInt32(MaskGlobalB)) != 0)
		{
			int slot = unchecked((int)memory.ReadUInt32(LocalSlotGlobal));
			int sign = slot >> 31;
			int index = unchecked((((slot ^ sign) - sign) & 3) ^ sign) - sign;
			Span<byte> record = stackalloc byte[12];
			record.Clear();
			record[0] = 0x92;
			record[1] = 3;
			BinaryPrimitives.WriteInt32LittleEndian(record[4..], index);
			if (index >= 0)
			{
				BinaryPrimitives.WriteUInt32LittleEndian(record[8..], SelectRecordValue(index, memory, host));
			}

			host.SendMessage(record);
			memory.WriteUInt32(unchecked(instance + 0x1C), 0x1E);
		}

		StepScrollValues(memory, host);
	}

	private static uint SelectRecordValue(int index, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		if (index == 2)
		{
			uint angle = memory.ReadUInt32(CurrentValues + 8);
			uint step = memory.ReadUInt32(InputSteps);
			bool pressed = host.IsPadButtonPressed(Pad, memory.ReadUInt32(MaskGlobalA)) != 0;
			ushort moved = unchecked((ushort)(pressed ? angle + step : angle - step));
			return FloatBits(moved);
		}

		(uint current, uint stepAddress, uint limits) = index switch
		{
			0 => (CurrentValues, InputSteps + 12, ClampLimits),
			1 => (CurrentValues + 4, InputSteps + 8, ClampLimits + 8),
			_ => (CurrentValues + 12, InputSteps + 4, ClampLimits + 16),
		};
		float currentValue = ReadFloat(memory, current);
		float stepValue = ReadFloat(memory, stepAddress);
		float high = ReadFloat(memory, limits + 4);
		float low = ReadFloat(memory, limits);
		float value;
		if (host.IsPadButtonPressed(Pad, memory.ReadUInt32(MaskGlobalA)) != 0)
		{
			double sum = (double)stepValue + currentValue;
			value = sum > high ? high : (float)sum;
		}
		else
		{
			double difference = (double)currentValue - stepValue;
			value = difference >= low ? (float)difference : low;
		}

		return FloatBits(value);
	}

	/// <summary>
	/// The <c>0x0067B340</c> scroll value stepping: moves each current value by its rate while the rate is non-zero and points toward the target. A float value that would pass
	/// its target (the absolute distance below the absolute rate, <c>0x0082E900</c>) lands on the target and loses its rate; a rate pointing away is cleared. The angle
	/// at index 2 compares 16-bit angle distances (<c>0x007A9018</c>) and adds the integer rate.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067B340)]
	public static void StepScrollValues(INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		StepFloatValue(0, memory, host);
		StepFloatValue(1, memory, host);
		int angleRate = unchecked((int)memory.ReadUInt32(RateValues + 8));
		if (angleRate != 0)
		{
			int distance = host.GetAngleDistance(memory.ReadUInt32(CurrentValues + 8), memory.ReadUInt32(TargetValues + 8));
			int step = host.GetAngleDistance(0, memory.ReadUInt32(RateValues + 8));
			if (distance < step)
			{
				memory.WriteUInt32(CurrentValues + 8, memory.ReadUInt32(TargetValues + 8));
				memory.WriteUInt32(RateValues + 8, 0);
			}
			else
			{
				memory.WriteUInt32(CurrentValues + 8, unchecked(memory.ReadUInt32(CurrentValues + 8) + (uint)angleRate));
			}
		}

		StepFloatValue(3, memory, host);
	}

	private static void StepFloatValue(uint index, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		uint rateAddress = RateValues + index * 4;
		uint currentAddress = CurrentValues + index * 4;
		uint targetAddress = TargetValues + index * 4;
		float rate = ReadFloat(memory, rateAddress);
		float zero = ReadFloat(memory, ZeroConstant);
		if (rate == zero || float.IsNaN(rate) || float.IsNaN(zero))
		{
			return;
		}

		double distance = (double)ReadFloat(memory, targetAddress) - ReadFloat(memory, currentAddress);
		double product = rate * distance;
		if (!(product >= zero))
		{
			memory.WriteUInt32(rateAddress, FloatBits(zero));
			return;
		}

		float absoluteDistance = host.GetAbsoluteValue(FloatBits((float)distance));
		float absoluteRate = host.GetAbsoluteValue(memory.ReadUInt32(rateAddress));
		if (absoluteDistance >= absoluteRate)
		{
			memory.WriteUInt32(currentAddress, FloatBits((float)((double)ReadFloat(memory, currentAddress) + ReadFloat(memory, rateAddress))));
		}
		else
		{
			memory.WriteUInt32(rateAddress, FloatBits(zero));
			memory.WriteUInt32(currentAddress, memory.ReadUInt32(targetAddress));
		}
	}
}
