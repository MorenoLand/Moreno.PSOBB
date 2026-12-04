using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player opacity fade record (<see cref="PlayerOpacityFadeRecord"/>).</summary>
public interface IPlayerOpacityFadeRecordHost
{
	/// <summary>0x0068D5A8: the player entity in slot <paramref name="id"/>, or zero (cdecl, one argument).</summary>
	uint GetPlayerEntity(uint id);

	/// <summary>0x00693240: refreshes the player's display state when a fade phase starts (thiscall).</summary>
	void RefreshFadeDisplayState(uint player);

	/// <summary>0x00688E9C: whether bit 0x800000 of the word at +0x33C is set (thiscall).</summary>
	bool IsStatusBit23Set(uint player);

	/// <summary>0x006928A8: the player's fade blocker value; nonzero holds the countdown (thiscall).</summary>
	uint GetFadeBlocker(uint player);

	/// <summary>0x006877B0: whether the entity's owner word equals the one at 0x00AAFCA0 (thiscall).</summary>
	bool IsOwnedByCurrentClient(uint player);

	/// <summary>0x005CBB04: announces the slot whose fade-in starts (cdecl, one argument).</summary>
	void AnnounceFadeIn(uint id);

	/// <summary>0x0069357C: starts the player's fade-in presentation (thiscall).</summary>
	void StartFadeInPresentation(uint player);

	/// <summary>0x00692804: resets the player's fade presentation (thiscall).</summary>
	void ResetFadePresentation(uint player);
}

/// <summary>
/// The opacity fade record at player +0x70C: the slot word (+0), a countdown word (+2) and a state dword (+4) that drives the
/// player's opacity float at +0x6FC through a countdown (0), a fade-in (1) and an eased approach to a target opacity (2).
/// </summary>
public static class PlayerOpacityFadeRecord
{
	/// <summary>The fade-in step per frame (<c>0x0093C9EC</c>, 0.1).</summary>
	public const uint FadeInStepConstant = 0x0093C9EC;

	/// <summary>The snap threshold of the eased approach (<c>0x0093C9F0</c>, 0.1).</summary>
	public const uint SnapThresholdConstant = 0x0093C9F0;

	/// <summary>The easing factor (<c>0x0093C9F4</c>, 0.5).</summary>
	public const uint EasingFactorConstant = 0x0093C9F4;

	/// <summary>The target opacity for players with any of the flag bits 0x1E at +0x328 (<c>0x0093C9F8</c>, 0.4).</summary>
	public const uint PartialOpacityConstant = 0x0093C9F8;

	/// <summary>The full opacity (<c>0x0093C9FC</c>, 1.0).</summary>
	public const uint FullOpacityConstant = 0x0093C9FC;

	/// <summary>The target opacity for players with flag bit 2 at +0x328 (<c>0x0093CA00</c>, 0.2).</summary>
	public const uint FaintOpacityConstant = 0x0093CA00;

	/// <summary>The fade-in ceiling (<c>0x0093CA08</c>, 1.0).</summary>
	public const uint FadeInCeilingConstant = 0x0093CA08;

	/// <summary>The global that skips the fade-in and jumps straight to full opacity when nonzero.</summary>
	public const uint SkipFadeInGlobal = 0x00A48A9C;

	private const uint OpacityField = 0x6FC;

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The 0x00698374 per-frame step of the fade record at <paramref name="instance"/>.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00698374)]
	public static void Step(uint instance, INativeMemory memory, IPlayerOpacityFadeRecordHost host)
	{
		uint player = host.GetPlayerEntity(memory.ReadUInt16(instance));
		if (player == 0)
			return;
		uint state = memory.ReadUInt32(instance + 4);
		if (state == 0)
		{
			if (memory.ReadUInt32(player + 0xDF0) != 0 || host.GetFadeBlocker(player) != 0)
				return;
			if ((memory.ReadUInt32(player + 0x33C) & 0x400000) == 0 || !host.IsOwnedByCurrentClient(player))
				return;
			short countdown = unchecked((short)(memory.ReadUInt16(instance + 2) - 1));
			memory.WriteUInt16(instance + 2, unchecked((ushort)countdown));
			if (countdown >= 0)
				return;
			if (memory.ReadUInt32(SkipFadeInGlobal) != 0)
			{
				memory.WriteUInt32(player + OpacityField, 0x3F800000);
				memory.WriteUInt32(instance + 4, 2);
				return;
			}
			memory.WriteUInt32(instance + 4, 1);
			host.RefreshFadeDisplayState(player);
			if ((memory.ReadUInt32(player + 0x30) & 0x800) == 0)
				host.AnnounceFadeIn(memory.ReadUInt16(instance));
			memory.WriteUInt32(player + OpacityField, 0);
			host.StartFadeInPresentation(player);
			return;
		}
		if (state == 1)
		{
			double opacity = (double)ReadFloat(memory, FadeInStepConstant) + ReadFloat(memory, player + OpacityField);
			float stored = (float)opacity;
			if (opacity >= ReadFloat(memory, FadeInCeilingConstant))
			{
				stored = ReadFloat(memory, FullOpacityConstant);
				memory.WriteUInt32(instance + 4, 2);
				memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | 0x200000);
				host.RefreshFadeDisplayState(player);
			}
			WriteFloat(memory, player + OpacityField, stored);
			return;
		}
		if (state != 2 || (memory.ReadUInt32(player + 0x328) & 0x300000) != 0)
			return;
		if (!host.IsStatusBit23Set(player))
		{
			memory.WriteUInt32(player + OpacityField, 0x3F800000);
			return;
		}
		uint flags = memory.ReadUInt32(player + 0x328);
		float target = ReadFloat(memory, (flags & 2) != 0 ? FaintOpacityConstant : (flags & 0x1E) != 0 ? PartialOpacityConstant : FullOpacityConstant);
		double next = ((double)ReadFloat(memory, player + OpacityField) + target) * ReadFloat(memory, EasingFactorConstant);
		if (!(Math.Abs(target - next) >= ReadFloat(memory, SnapThresholdConstant)))
			next = target;
		WriteFloat(memory, player + OpacityField, (float)next);
	}

	/// <summary>The 0x00698678 restart: unless the record is fading in, sets the state to countdown, resets the presentation and restarts the countdown at 4.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>: zero without a player, the player while fading in, otherwise 4.</returns>
	[Original(0x00698678)]
	public static uint Restart(uint instance, INativeMemory memory, IPlayerOpacityFadeRecordHost host)
	{
		uint player = host.GetPlayerEntity(memory.ReadUInt16(instance));
		if (player == 0 || memory.ReadUInt32(instance + 4) == 1)
			return player;
		memory.WriteUInt32(instance + 4, 0);
		host.ResetFadePresentation(player);
		memory.WriteUInt16(instance + 2, 4);
		return 4;
	}
}
