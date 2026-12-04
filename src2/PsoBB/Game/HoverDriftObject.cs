using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the hover drift object's update (<see cref="HoverDriftObject"/>).</summary>
public interface IHoverDriftHost
{
	/// <summary>0x006703C4: the shared step the update runs first (thiscall on the object).</summary>
	void RunBaseUpdate(uint instance);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st0 (angle in <c>ecx</c>).</summary>
	float Sine(uint angle);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0082D990: makes the matrix in <c>ecx</c> the head of the matrix stack.</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms a vector the caller holds in its own frame by a matrix (matrix in <c>ecx</c>, source in <c>edx</c>, destination on the stack, ret 4).</summary>
	void TransformVector(uint matrix, ReadOnlySpan<float> source, Span<float> destination);

	/// <summary>0x0082EB80: pops <paramref name="count"/> entries off the matrix stack (count in <c>ecx</c>).</summary>
	void PopMatrices(uint count);

	/// <summary>0x0077FFFC: the first hit record of the segment from the point at <paramref name="from"/> to a point the caller holds in its own frame, or zero (cdecl, two point addresses and flags).</summary>
	uint TraceSegment(uint from, ReadOnlySpan<uint> to, uint flags);
}

/// <summary>
/// The drifting hover object with vtable <c>0x00B35BB0</c>: its update (slot 1) bobs a target height on a sine, flaps toward it, steers its
/// horizontal speed in three modes (+0xC0), moves by the speed with a segment trace per axis, keeps its height within the target band and
/// runs a countdown (+0xBC) that picks the next mode.
/// </summary>
public static class HoverDriftObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35BB0;

	/// <summary>The matrix the random pushes are turned with.</summary>
	public const uint PushMatrix = 0x00A21740;

	private const uint Position = 0x38;
	private const uint Yaw = 0x60;
	private const uint HeightOffset = 0x9C;
	private const uint SpeedX = 0xA4;
	private const uint FlapPhase = 0xA8;
	private const uint SpeedZ = 0xAC;
	private const uint FlapRate = 0xB0;
	private const uint FlapStrength = 0xB4;
	private const uint FlapLift = 0xB8;
	private const uint Countdown = 0xBC;
	private const uint BobAngle = 0xBE;
	private const uint Mode = 0xC0;
	private const uint Flapping = 0xC1;
	private const uint TurnLeft = 0xC2;

	private static double F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static readonly double SineScale = F(0x404CCCCD);
	private static readonly double Two = F(0x40000000);
	private static readonly double Four = F(0x40800000);
	private static readonly double MinusFour = F(0xC0800000);
	private static readonly double Five = F(0x40A00000);
	private static readonly double MinusSeven = F(0xC0E00000);
	private static readonly double Tenth = F(0x3DCCCCCD);
	private static readonly double StrengthScale = F(0x3C23D70A);
	private static readonly double StrengthBase = F(0x3E99999A);
	private static readonly double PhaseScale = F(0x3CDD2F1B);
	private static readonly double PhaseOffset = F(0xBCDD2F1B);
	private static readonly double MinusHalf = F(0xBF000000);
	private static readonly double LiftStrengthBase = F(0x3EA3D70A);
	private static readonly double HeightRise = F(0x41200000);
	private static readonly double HeightDrop = F(0xC1200000);
	private static readonly double BandBottom = F(0xC0C00000);
	private static readonly double BandTop = F(0x41400000);
	private static readonly double RestDamp = F(0x3F4CCCCD);
	private static readonly double FlyDamp = F(0x3F59999A);
	private static readonly double TurnDamp = F(0x3F400000);
	private static readonly double WanderScaleFirst = F(0x3F3851EC);
	private static readonly double KickFirst = F(0x3AC49BA6);
	private static readonly double KickSecond = F(0x3CCCCCCD);
	private static readonly double Forward = F(0x3D4CCCCD);
	private static readonly double MinusOne = F(0xBF800000);
	private static readonly double TurnRight = F(0x43480000);
	private static readonly double TurnBack = F(0xC3480000);
	private static readonly double RandomRange = F(0x47000000);
	private static readonly double RestTimerBase = F(0x41A00000);
	private static readonly double Half = F(0x3F000000);
	private static readonly double HoldTimerBase = F(0x42480000);
	private static readonly double FlyTimerBase = F(0x41F00000);
	private static readonly double StopChance = F(0x3ECCCCCD);
	private static readonly double BobTimerScale = F(0x42200000);
	private static readonly double BobTimerBase = F(0x43200000);

	/// <summary>
	/// The 0x0066FB34 update (thiscall): runs the shared step, bobs the target height on the sine of the angle at +0xBE and steers the flap
	/// state with one of two variants by the byte at +0xC1, then damps or randomly kicks the horizontal speed by mode, moves the position
	/// with a segment trace per axis, keeps the height within the target band and advances the countdown (choosing the next mode at zero)
	/// and the bob angle.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066FB34)]
	public static void Update(uint instance, INativeMemory memory, IHoverDriftHost host)
	{
		host.RunBaseUpdate(instance);
		float sine = host.Sine(unchecked((uint)(int)(short)memory.ReadUInt16(instance + BobAngle)));
		float target = (float)((double)sine * SineScale + Single(memory, instance + HeightOffset));
		bool lifted = memory.ReadByte(instance + Flapping) != 0;
		double phase = lifted ? Lifted(instance, memory, target, ref lifted) : Steady(instance, memory, target);

		switch (memory.ReadByte(instance + Mode))
		{
			case 0:
				Damp(instance, memory, RestDamp);
				break;
			case 1:
				if (lifted)
					Damp(instance, memory, FlyDamp);
				else
					phase = Wander(instance, memory, host, KickFirst, WanderScaleFirst);
				break;
			case 2:
				Turn(instance, memory, host);
				if (memory.ReadByte(instance + Flapping) != 0)
				{
					Damp(instance, memory, TurnDamp);
					phase = Single(memory, instance + FlapPhase);
				}
				else
					phase = Wander(instance, memory, host, KickSecond, FlyDamp);
				break;
		}

		float height = (float)(phase + Single(memory, instance + Position + 4));
		Span<uint> to = [memory.ReadUInt32(instance + Position), BitConverter.SingleToUInt32Bits(height), memory.ReadUInt32(instance + Position + 8)];
		double current = Move(instance, memory, host, to) ? BitConverter.UInt32BitsToSingle(to[1]) : Single(memory, instance + Position + 4);
		KeepWithinBand(instance, memory, target, current);

		short remaining = unchecked((short)memory.ReadUInt16(instance + Countdown));
		if (remaining != 0)
			memory.WriteUInt16(instance + Countdown, unchecked((ushort)(remaining - 1)));
		else
			ChooseMode(instance, memory, host);

		int roll = host.Rand();
		long step = FloatingPointMath.TruncateToInt64((double)roll / RandomRange * BobTimerScale + BobTimerBase);
		memory.WriteUInt16(instance + BobAngle, unchecked((ushort)(memory.ReadUInt16(instance + BobAngle) + (ushort)step)));
	}

	/// <summary>The variant for a clear flag at +0xC1: the lift follows five times the gap to the target within -4 and 4, and the flap rate accumulates the strength until it passes 5 (then it is zeroed); returns the new phase.</summary>
	private static double Steady(uint instance, INativeMemory memory, float target)
	{
		double scaled = ((double)target - Single(memory, instance + Position + 4)) * Five;
		double lift;
		if (scaled >= MinusFour)
		{
			lift = Four > scaled ? scaled : Four;
			StoreSingle(memory, instance + FlapLift, (float)lift);
		}
		else
		{
			lift = MinusFour;
			memory.WriteUInt32(instance + FlapLift, 0xC0800000);
		}

		double strength = StrengthScale * lift * Two + StrengthBase;
		double phase = lift * PhaseScale * Tenth + Single(memory, instance + FlapPhase);
		StoreSingle(memory, instance + FlapStrength, (float)strength);
		StoreSingle(memory, instance + FlapPhase, (float)phase);
		double rate = Single(memory, instance + FlapRate) + strength;
		if (Five >= rate)
			StoreSingle(memory, instance + FlapRate, (float)rate);
		else
			memory.WriteUInt32(instance + FlapRate, 0);
		return phase;
	}

	/// <summary>The variant for a set flag at +0xC1: the lift follows minus seven times the gap within 0.1 and 4, and the flap rate accumulates the strength; when it passes 5 the rate and the flag are cleared. Returns the new phase.</summary>
	private static double Lifted(uint instance, INativeMemory memory, float target, ref bool lifted)
	{
		double scaled = ((double)target - Single(memory, instance + Position + 4)) * MinusSeven;
		double lift;
		if (scaled >= Tenth)
		{
			lift = Four > scaled ? scaled : Four;
			StoreSingle(memory, instance + FlapLift, (float)lift);
		}
		else
		{
			lift = Tenth;
			memory.WriteUInt32(instance + FlapLift, 0x3DCCCCCD);
		}

		double strength = Tenth * lift * Two + LiftStrengthBase;
		double phase = lift * PhaseScale * MinusHalf + Single(memory, instance + FlapPhase) + PhaseOffset;
		StoreSingle(memory, instance + FlapStrength, (float)strength);
		StoreSingle(memory, instance + FlapPhase, (float)phase);
		double rate = Single(memory, instance + FlapRate) + strength;
		if (rate > Five)
		{
			memory.WriteUInt32(instance + FlapRate, 0);
			memory.WriteByte(instance + Flapping, 0);
			lifted = false;
		}
		else
			StoreSingle(memory, instance + FlapRate, (float)rate);
		return phase;
	}

	/// <summary>Scales the horizontal speed (+0xA4 and +0xAC) by <paramref name="factor"/>.</summary>
	private static void Damp(uint instance, INativeMemory memory, double factor)
	{
		StoreSingle(memory, instance + SpeedX, (float)(Single(memory, instance + SpeedX) * factor));
		StoreSingle(memory, instance + SpeedZ, (float)(Single(memory, instance + SpeedZ) * factor));
	}

	/// <summary>Turns the yaw at +0x60 by a random amount of up to 200 (down to -200 when the flag at +0xC2 is set).</summary>
	private static void Turn(uint instance, INativeMemory memory, IHoverDriftHost host)
	{
		int roll = host.Rand();
		double range = memory.ReadByte(instance + TurnLeft) == 0 ? TurnRight : TurnBack;
		double yaw = (double)unchecked((int)memory.ReadUInt32(instance + Yaw)) + (range + (double)roll / RandomRange * range);
		memory.WriteUInt32(instance + Yaw, unchecked((uint)FloatingPointMath.TruncateToInt32(yaw)));
	}

	/// <summary>Adds a random push turned by the yaw to the horizontal speed and scales the result; returns the phase at +0xA8 the caller then adds to the height.</summary>
	private static double Wander(uint instance, INativeMemory memory, IHoverDriftHost host, double kick, double scale)
	{
		int first = host.Rand();
		float x = (float)(Two * (((double)first / RandomRange * Two + MinusOne) * kick));
		int second = host.Rand();
		float z = (float)((double)second / RandomRange * kick * Two + Forward);
		Span<float> push = [x, 0.0f, z];
		Span<float> turned = stackalloc float[3];
		host.LoadMatrix(PushMatrix);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + Yaw));
		host.TransformVector(0, push, turned);
		host.PopMatrices(1);
		double newX = ((double)turned[0] + Single(memory, instance + SpeedX)) * scale;
		double newZ = ((double)turned[2] + Single(memory, instance + SpeedZ)) * scale;
		StoreSingle(memory, instance + SpeedX, (float)newX);
		StoreSingle(memory, instance + SpeedZ, (float)newZ);
		return Single(memory, instance + FlapPhase);
	}

	/// <summary>
	/// Traces the move from the position to <paramref name="to"/>, then with the x speed added, then with the z speed added: a clear first
	/// or second trace stores the whole point, a clear third trace stores x and z only, and a hit on the first trace sets the height offset
	/// at +0x9C from the sign of the phase. Returns true when the third trace was clear: the code then jumps past the reload of the height and
	/// the band check works on the traced height (not stored in +0x3C by that path).
	/// </summary>
	private static bool Move(uint instance, INativeMemory memory, IHoverDriftHost host, Span<uint> to)
	{
		uint from = instance + Position;
		if (host.TraceSegment(from, to, 0xFFFFFFFF) == 0)
			StorePoint(instance, memory, to);
		else
		{
			double offset = Single(memory, instance + FlapPhase) >= 0.0f ? HeightDrop : HeightRise;
			StoreSingle(memory, instance + HeightOffset, (float)(Single(memory, instance + Position + 4) + offset));
		}

		to[0] = BitConverter.SingleToUInt32Bits((float)((double)BitConverter.UInt32BitsToSingle(to[0]) + Single(memory, instance + SpeedX)));
		if (host.TraceSegment(from, to, 0xFFFFFFFF) == 0)
			StorePoint(instance, memory, to);

		to[2] = BitConverter.SingleToUInt32Bits((float)((double)BitConverter.UInt32BitsToSingle(to[2]) + Single(memory, instance + SpeedZ)));
		if (host.TraceSegment(from, to, 0xFFFFFFFF) != 0)
			return false;
		memory.WriteUInt32(instance + Position, to[0]);
		memory.WriteUInt32(instance + Position + 8, to[2]);
		return true;
	}

	private static void StorePoint(uint instance, INativeMemory memory, ReadOnlySpan<uint> point)
	{
		memory.WriteUInt32(instance + Position, point[0]);
		memory.WriteUInt32(instance + Position + 4, point[1]);
		memory.WriteUInt32(instance + Position + 8, point[2]);
	}

	/// <summary>Stores <paramref name="height"/> at +0x3C kept between the target minus 6 and the target plus 12 (a height above the range, or a NaN limit, becomes the top; one below it, the bottom).</summary>
	private static void KeepWithinBand(uint instance, INativeMemory memory, float target, double height)
	{
		double top = BandTop + target;
		if (!(top >= height))
		{
			StoreSingle(memory, instance + Position + 4, (float)top);
			return;
		}

		double bottom = (double)target + BandBottom;
		StoreSingle(memory, instance + Position + 4, (float)(bottom > height ? bottom : height));
	}

	/// <summary>Picks the next mode when the countdown has run out: mode 0 goes to 1; modes 1 and 2 go to the turn mode 2, or to 0 (from 1) or 1 (from 2), each with a fresh countdown from random rolls.</summary>
	private static void ChooseMode(uint instance, INativeMemory memory, IHoverDriftHost host)
	{
		switch (memory.ReadByte(instance + Mode))
		{
			case 0:
				memory.WriteByte(instance + Mode, 1);
				StoreCountdown(instance, memory, RestTimerBase + (double)host.Rand() / RandomRange * RestTimerBase * Two);
				break;
			case 1:
				if ((double)host.Rand() / RandomRange >= Half)
				{
					memory.WriteByte(instance + Mode, 0);
					StoreCountdown(instance, memory, FlyTimerBase + (double)host.Rand() / RandomRange * FlyTimerBase);
				}
				else
					EnterTurn(instance, memory, host);
				break;
			case 2:
				if ((double)host.Rand() / RandomRange >= StopChance)
				{
					memory.WriteByte(instance + Mode, 1);
					StoreCountdown(instance, memory, FlyTimerBase + (double)host.Rand() / RandomRange * FlyTimerBase * Two);
				}
				else
					EnterTurn(instance, memory, host);
				break;
		}
	}

	/// <summary>Sets mode 2 with a countdown of 50 plus up to 50 and picks the turn direction from a coin flip.</summary>
	private static void EnterTurn(uint instance, INativeMemory memory, IHoverDriftHost host)
	{
		memory.WriteByte(instance + Mode, 2);
		StoreCountdown(instance, memory, HoldTimerBase + (double)host.Rand() / RandomRange * HoldTimerBase);
		memory.WriteByte(instance + TurnLeft, (double)host.Rand() / RandomRange >= Half ? (byte)1 : (byte)0);
	}

	private static void StoreCountdown(uint instance, INativeMemory memory, double value) =>
		memory.WriteUInt16(instance + Countdown, unchecked((ushort)FloatingPointMath.TruncateToInt32(value)));

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void StoreSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
