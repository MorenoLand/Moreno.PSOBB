using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The player state entry functions the dispatch at <c>0x00698A08</c> jumps to through its table at <c>0x0093CA60</c> (<see cref="PlayerStateEntryDispatch"/>).</summary>
public interface IPlayerStateEntryDispatchHost
{
	/// <summary>0x006A1AC0: enters player state 1 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState01(uint player, int argument);

	/// <summary>0x0069B93C: enters player state 2 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState02(uint player, int argument);

	/// <summary>0x006A1A60: enters player state 3 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState03(uint player, int argument);

	/// <summary>0x006A139C: enters player state 4 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState04(uint player, int argument);

	/// <summary>0x006A0EB8: enters player state 5 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState05(uint player, int argument);

	/// <summary>0x006A0994: enters player state 6 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState06(uint player, int argument);

	/// <summary>0x006A0624: enters player state 7 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState07(uint player, int argument);

	/// <summary>0x0069FE2C: enters player state 8 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState08(uint player, int argument);

	/// <summary>0x0069F648: enters player state 9 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState09(uint player, int argument);

	/// <summary>0x0069F384: enters player state 10 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState10(uint player, int argument);

	/// <summary>0x0069F148: enters player state 11 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState11(uint player, int argument);

	/// <summary>0x0069EF04: enters player state 12 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState12(uint player, int argument);

	/// <summary>0x0069EBC8: enters player state 13 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState13(uint player, int argument);

	/// <summary>0x0069E718: enters player state 14 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState14(uint player, int argument);

	/// <summary>0x0069E15C: enters player state 15 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState15(uint player, int argument);

	/// <summary>0x0069DD60: enters player state 16 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState16(uint player, int argument);

	/// <summary>0x0069D8F4: enters player state 18 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState18(uint player, int argument);

	/// <summary>0x0069D43C: enters player state 19 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState19(uint player, int argument);

	/// <summary>0x0069D1E4: enters player state 20 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState20(uint player, int argument);

	/// <summary>0x0069CD20: enters player state 21 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState21(uint player, int argument);

	/// <summary>0x0069C988: enters player state 22 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState22(uint player, int argument);

	/// <summary>0x0069C6C0: enters player state 23 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState23(uint player, int argument);

	/// <summary>0x0069BDF0: enters player state 24 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterState24(uint player, int argument);
}

/// <summary>The player state entry dispatch and the flag-clear callback beside it.</summary>
public static class PlayerStateEntryDispatch
{
	/// <summary>The dispatch's own return address, which its jump table at <c>0x0093CA60</c> holds for states 0 and 17 and which stays in <c>eax</c>.</summary>
	public const uint DispatchExitAddress = 0x00698B6F;

	/// <summary>
	/// The 0x00698A08 dispatch (thiscall, ret 8): enters the state given by the signed word <paramref name="state"/>, passing the signed
	/// word <paramref name="argument"/>; states 0, 17 and those outside 0..24 do nothing.
	/// </summary>
	/// <param name="player">The player.</param>
	/// <param name="state">The state (only the low word is used).</param>
	/// <param name="argument">The argument (only the low word is used).</param>
	/// <param name="host">The state entry functions.</param>
	/// <returns>The original's <c>eax</c>: the entered state's result, the table's exit address for states 0 and 17, or the sign-extended state word outside 0..24.</returns>
	[Original(0x00698A08)]
	public static uint EnterState(uint player, uint state, uint argument, IPlayerStateEntryDispatchHost host)
	{
		int index = unchecked((short)state);
		int value = unchecked((short)argument);
		return index switch
		{
			1 => host.EnterState01(player, value),
			2 => host.EnterState02(player, value),
			3 => host.EnterState03(player, value),
			4 => host.EnterState04(player, value),
			5 => host.EnterState05(player, value),
			6 => host.EnterState06(player, value),
			7 => host.EnterState07(player, value),
			8 => host.EnterState08(player, value),
			9 => host.EnterState09(player, value),
			10 => host.EnterState10(player, value),
			11 => host.EnterState11(player, value),
			12 => host.EnterState12(player, value),
			13 => host.EnterState13(player, value),
			14 => host.EnterState14(player, value),
			15 => host.EnterState15(player, value),
			16 => host.EnterState16(player, value),
			18 => host.EnterState18(player, value),
			19 => host.EnterState19(player, value),
			20 => host.EnterState20(player, value),
			21 => host.EnterState21(player, value),
			22 => host.EnterState22(player, value),
			23 => host.EnterState23(player, value),
			24 => host.EnterState24(player, value),
			0 or 17 => DispatchExitAddress,
			_ => unchecked((uint)index),
		};
	}

	/// <summary>The 0x006989F0 callback (cdecl): clears bit 0x200 of the flag dword at +0x33C.</summary>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The new flag dword (the original's <c>eax</c>).</returns>
	[Original(0x006989F0)]
	public static uint ClearStatusFlag200(uint player, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(player + 0x33C) & 0xFFFFFDFF;
		memory.WriteUInt32(player + 0x33C, flags);
		return flags;
	}
}
