using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the weaving bolt (vtable <c>0x00B38150</c>): a projectile that steps toward a target point, bobbing sideways by a sine of its
/// remaining distance, trailed by a light effect and ended with a burst effect.
/// </summary>
public interface IWeavingBoltHost : INativeObjectHost
{
	/// <summary>0x007B4AEC (thiscall): the field entity base destructor.</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48 (thiscall, one argument, ret 4): the field entity base constructor, given the parent task.</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007B4D18 (cdecl, one argument): looks up the field entity registered under an id and returns it.</summary>
	uint FindEntity(uint id);

	/// <summary>0x00509590 (cdecl, two arguments): spawns the trail effect of kind <paramref name="kind"/> at the position record and returns it.</summary>
	uint SpawnTrailEffect(uint position, int kind);

	/// <summary>0x0050B510 (cdecl, two arguments): spawns a burst effect of kind <paramref name="kind"/> at the position record.</summary>
	void SpawnBurstEffect(uint position, int kind);

	/// <summary>0x0082F9C4 (<c>ecx</c> = <paramref name="target"/>, <c>edx</c> = <paramref name="right"/>): subtracts the three floats at <paramref name="right"/> from the local record in place.</summary>
	void SubtractVector(Span<uint> target, uint right);

	/// <summary>0x0083173C (<c>ecx</c> = vector): the length of a three-float vector, returned in st0.</summary>
	float VectorLength(ReadOnlySpan<uint> vector);

	/// <summary>0x00836208 (cdecl, two pointers): the distance between two points, returned in st0.</summary>
	float PointDistance(uint first, uint second);

	/// <summary>0x0082EBAC (<c>ecx</c> = <paramref name="target"/>, <c>edx</c> = <paramref name="addend"/>): adds the three floats at <paramref name="addend"/> to the three floats at <paramref name="target"/> in place.</summary>
	void AddVector(uint target, uint addend);

	/// <summary>0x0082EBAC (<c>ecx</c> = local record, <c>edx</c> = local addend): adds the addend to the local record in place.</summary>
	void AddVectorToRecord(Span<uint> target, ReadOnlySpan<uint> addend);

	/// <summary>0x0082DCBC (<c>ecx</c> = angle): the sine of a 16-bit-turn angle, returned in st0.</summary>
	float SineOfAngle(int angle);

	/// <summary>0x0082D990 (<c>ecx</c> = matrix): pushes a copy of the matrix onto the matrix stack.</summary>
	void PushMatrix(uint matrix);

	/// <summary>0x0082EB80 (<c>ecx</c> = count): pops matrices off the matrix stack.</summary>
	void PopMatrices(int count);

	/// <summary>0x00830C04 (<c>ecx</c> = matrix, <c>edx</c> = angle): rotates the matrix around the depth axis (zero: the stack head).</summary>
	void RotateMatrixZ(uint matrix, int angle);

	/// <summary>0x0082D8BC (<c>ecx</c> = matrix, <c>edx</c> = angle): rotates the matrix around the vertical axis (zero: the stack head).</summary>
	void RotateMatrixY(uint matrix, int angle);

	/// <summary>0x0082EAB8 (<c>ecx</c> = matrix, <c>edx</c> = point, one stack argument, ret 4): transforms the point by the matrix (zero: the stack head) into <paramref name="result"/>.</summary>
	void TransformPoint(uint matrix, ReadOnlySpan<uint> point, Span<uint> result);

	/// <summary>0x00508DB8 (thiscall, one pointer argument, ret 4): moves the effect to the position record.</summary>
	void MoveEffect(uint effect, ReadOnlySpan<uint> position);
}

/// <summary>The weaving bolt (vtable <see cref="Vtable"/>).</summary>
public static class WeavingBoltObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38150;

	/// <summary>The dword global (<c>0x009CB490</c>) whose value the constructor stores at +4.</summary>
	public const uint OwnerGlobal = 0x009CB490;

	/// <summary>The matrix (<c>0x00A21740</c>) pushed onto the matrix stack by the update.</summary>
	public const uint StepMatrix = 0x00A21740;

	/// <summary>The effect kind of the trail the constructor spawns.</summary>
	public const int TrailEffectKind = 0x135;

	/// <summary>The effect kind of the burst the update spawns when the bolt ends.</summary>
	public const int BurstEffectKind = 0xC6;

	/// <summary>The float table at 0x0093BC28 (zero, then 2^32) that turns a signed 32-bit load into an unsigned value.</summary>
	public const uint UnsignedBiasTable = 0x0093BC28;

	/// <summary>The float globals at 0x0093BC30 (4.0), 0x0093BC34 (360.0), 0x0093BC38 (65536.0), 0x0093BC3C (180.0), 0x0093BC40 (1e-5), 0x0093BC44 (zero) and 0x0093BC48 (10.0).</summary>
	public const uint QuadrupleGlobal = 0x0093BC30, TurnDegreesGlobal = 0x0093BC34, TurnUnitsGlobal = 0x0093BC38,
		HalfTurnGlobal = 0x0093BC3C, MinimumLengthGlobal = 0x0093BC40, ZeroLengthGlobal = 0x0093BC44, EndDistanceGlobal = 0x0093BC48;

	/// <summary>The <c>0x0067D87C</c> destructor: stores the vtable, releases the trail effect held at +0xF8 and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067D87C)]
	public static void Destroy(uint instance, INativeMemory memory, IWeavingBoltHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, 0xF8, memory);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The <c>0x0067D8F0</c> constructor (thiscall, three arguments, ret 12): copies the start position, target, scaled step, range and limits from the 14-dword
	/// record, looks up the owner entity under <paramref name="ownerId"/> and spawns the trail effect.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The launch record (position, target, step, step scale and limits).</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="ownerId">The owner id (only the low word is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067D8F0)]
	public static uint Construct(uint instance, uint record, uint parent, uint ownerId, INativeMemory memory, IWeavingBoltHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerGlobal));
		uint x = memory.ReadUInt32(record), y = memory.ReadUInt32(record + 4), z = memory.ReadUInt32(record + 8);
		memory.WriteUInt32(instance + 0xB8, x);
		memory.WriteUInt32(instance + 0xBC, y);
		memory.WriteUInt32(instance + 0xC0, z);
		memory.WriteUInt32(instance + 0xAC, x);
		memory.WriteUInt32(instance + 0xB0, y);
		memory.WriteUInt32(instance + 0xB4, z);
		memory.WriteUInt32(instance + 0xD0, memory.ReadUInt32(record + 0xC));
		memory.WriteUInt32(instance + 0xD4, memory.ReadUInt32(record + 0x10));
		memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(record + 0x14));
		double scale = ReadSingle(memory, record + 0x28);
		for (uint axis = 0; axis < 3; axis++)
			memory.WriteUInt32(instance + 0xC4 + 4 * axis, BitConverter.SingleToUInt32Bits((float)(ReadSingle(memory, record + 0x18 + 4 * axis) * scale)));
		memory.WriteUInt32(instance + 0xE4, memory.ReadUInt32(record + 0x24));
		memory.WriteUInt32(instance + 0xE8, memory.ReadUInt32(record + 0x2C));
		memory.WriteUInt32(instance + 0xF0, memory.ReadUInt32(record + 0x30));
		memory.WriteUInt32(instance + 0xEC, memory.ReadUInt32(record + 0x34));
		memory.WriteUInt32(instance + 0xFC, host.FindEntity(ownerId & 0xFFFF));
		memory.WriteUInt32(instance + 0xF8, host.SpawnTrailEffect(instance + 0xB8, TrailEffectKind));
		return instance;
	}

	/// <summary>
	/// The <c>0x0067DA44</c> update: ends the bolt (burst effect and release of the trail) when it is closer to the target than the end distance, ends it
	/// when the last step was longer than the limit, and otherwise steps it and moves the trail to the position offset by a sine-weighted sideways displacement.
	/// The end branch reads the trail effect at +0xF8 without a null test, as the original does.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067DA44)]
	public static void Update(uint instance, INativeMemory memory, IWeavingBoltHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<uint> toTarget = [memory.ReadUInt32(instance + 0xB8), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xC0)];
		host.SubtractVector(toTarget, instance + 0xD0);
		float remaining = host.VectorLength(toTarget);
		memory.WriteUInt32(instance + 0xDC, BitConverter.SingleToUInt32Bits(remaining));
		if (!(remaining >= ReadSingle(memory, EndDistanceGlobal)))
		{
			uint trail = memory.ReadUInt32(instance + 0xF8);
			memory.WriteUInt16(trail + 8, (ushort)(memory.ReadUInt16(trail + 8) | 1));
			memory.WriteUInt32(instance + 0xF8, 0);
			host.SpawnBurstEffect(instance + 0xB8, BurstEffectKind);
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return;
		}

		float stepped = host.PointDistance(instance + 0xAC, instance + 0xB8);
		if (stepped > ReadSingle(memory, instance + 0xE4))
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return;
		}

		host.AddVector(instance + 0xB8, instance + 0xC4);
		Span<uint> fromStart = [memory.ReadUInt32(instance + 0xD0), memory.ReadUInt32(instance + 0xD4), memory.ReadUInt32(instance + 0xD8)];
		host.SubtractVector(fromStart, instance + 0xAC);
		float length = host.VectorLength(fromStart);
		float zeroLength = ReadSingle(memory, ZeroLengthGlobal);
		double divisor;
		if (!(length < zeroLength) && !(length > zeroLength))
		{
			divisor = ReadSingle(memory, MinimumLengthGlobal);
			memory.WriteUInt32(instance + 0xE0, 0x3727C5AC);
		}
		else
		{
			divisor = length;
			memory.WriteUInt32(instance + 0xE0, BitConverter.SingleToUInt32Bits(length));
		}

		double ratio = ReadSingle(memory, instance + 0xDC) / divisor;
		double degrees = ratio * ReadSingle(memory, HalfTurnGlobal);
		int low = unchecked((int)TruncateToInt64(degrees));
		double unsignedLow = low + (double)ReadSingle(memory, UnsignedBiasTable + 4 * ((uint)low >> 31));
		int angle = TruncateToInt32(unsignedLow * ReadSingle(memory, TurnUnitsGlobal) / ReadSingle(memory, TurnDegreesGlobal));
		float sine = host.SineOfAngle(angle);
		double sway = sine * (ReadSingle(memory, instance + 0xE0) / (double)ReadSingle(memory, EndDistanceGlobal) * ReadSingle(memory, QuadrupleGlobal));
		Span<uint> offset = [BitConverter.SingleToUInt32Bits((float)sway), 0, 0];
		host.PushMatrix(StepMatrix);
		int spin = unchecked((int)memory.ReadUInt32(instance + 0xEC));
		double spinUnsigned = spin + (double)ReadSingle(memory, UnsignedBiasTable + 4 * ((uint)spin >> 31));
		host.RotateMatrixZ(0, TruncateToInt32(spinUnsigned * ReadSingle(memory, TurnUnitsGlobal) / ReadSingle(memory, TurnDegreesGlobal)));
		Span<uint> displaced = stackalloc uint[3];
		host.TransformPoint(0, offset, displaced);
		host.PopMatrices(1);
		displaced.CopyTo(offset);
		host.PushMatrix(StepMatrix);
		uint owner = memory.ReadUInt32(instance + 0xFC);
		if (owner != 0)
		{
			int heading = unchecked((int)memory.ReadUInt32(owner + 0x60) - 0x5A);
			host.RotateMatrixY(0, TruncateToInt32(heading * (double)ReadSingle(memory, TurnUnitsGlobal) / ReadSingle(memory, TurnDegreesGlobal)));
			host.TransformPoint(0, offset, displaced);
		}

		host.PopMatrices(1);
		Span<uint> destination = [memory.ReadUInt32(instance + 0xB8), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xC0)];
		host.AddVectorToRecord(destination, displaced);
		uint effect = memory.ReadUInt32(instance + 0xF8);
		if (effect != 0)
			host.MoveEffect(effect, destination);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>A truncating 64-bit store (fistp qword): values the integer cannot hold give the indefinite integer.</summary>
	private static long TruncateToInt64(double value) =>
		value >= -9223372036854775808.0 && value < 9223372036854775808.0 ? (long)value : long.MinValue;

	/// <summary>A truncating 32-bit store (fistp dword): values the integer cannot hold give the indefinite integer.</summary>
	private static int TruncateToInt32(double value) =>
		value > -2147483649.0 && value < 2147483648.0 ? (int)value : int.MinValue;
}
