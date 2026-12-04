using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the effect sweep step at 0x0040D234 calls.</summary>
public interface IEffectSweepHost
{
	/// <summary>0x509580: shows an effect record by clearing bit 0 of its word +0x2C (thiscall on the record).</summary>
	void ShowEffect(uint effect);

	/// <summary>0x508F48: hides an effect record by setting bit 0 of its word +0x2C (thiscall on the record).</summary>
	void HideEffect(uint effect);

	/// <summary>0x508DB8: copies three floats into the effect record's position at +0x6C (thiscall on the record, ret 4).</summary>
	void SetEffectPosition(uint effect, uint position);
}

/// <summary>
/// The effect row object of vtable <c>0xAF2A80</c> (0x228 bytes): a kind at +0x220, a timer at +0x224, an effect count
/// at +0x1C, the effect records at +0x20 and one (x, y, z) position per record at +0xA0.
/// </summary>
public static class EffectSweep
{
	/// <summary>The kind; only kind 0 sweeps.</summary>
	public const uint Kind = 0x220;

	/// <summary>The sweep timer (0..240).</summary>
	public const uint Timer = 0x224;

	/// <summary>The number of effect records.</summary>
	public const uint Count = 0x1C;

	/// <summary>The effect record pointers.</summary>
	public const uint Effects = 0x20;

	/// <summary>The per-record positions (12 bytes each).</summary>
	public const uint Positions = 0xA0;

	/// <summary>The last timer value before it wraps to 0.</summary>
	public const int Period = 240;

	private static readonly float Advance = BitConverter.UInt32BitsToSingle(0x4179999A);

	/// <summary>
	/// The step (vtable slot 1) for kind 0: advances the timer, shows record i while the timer is inside (20i, 20i + 40)
	/// moving it 15.6 along x, and otherwise hides it at x = 0.
	/// </summary>
	[Original(0x0040D234)]
	public static void Step(uint instance, INativeMemory memory, IEffectSweepHost host)
	{
		if (memory.ReadUInt32(instance + Kind) != 0)
			return;
		int timer = (int)memory.ReadUInt32(instance + Timer) + 1;
		if (timer > Period)
			timer = 0;
		memory.WriteUInt32(instance + Timer, (uint)timer);
		int count = (int)memory.ReadUInt32(instance + Count);
		for (int index = 0; index < count; index++)
		{
			int now = (int)memory.ReadUInt32(instance + Timer);
			uint slot = instance + Effects + 4 * (uint)index;
			uint position = instance + Positions + 12 * (uint)index;
			uint effect = memory.ReadUInt32(slot);
			if (effect == 0)
				continue;
			if (now > 20 * index && now < 20 * index + 40)
			{
				host.ShowEffect(effect);
				float x = (float)((double)Advance + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(position)));
				memory.WriteUInt32(position, BitConverter.SingleToUInt32Bits(x));
			}
			else
			{
				host.HideEffect(effect);
				memory.WriteUInt32(position, 0);
			}

			host.SetEffectPosition(memory.ReadUInt32(slot), position);
			count = (int)memory.ReadUInt32(instance + Count);
		}
	}
}
