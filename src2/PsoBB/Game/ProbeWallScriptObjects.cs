using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the light probe (<see cref="LightProbeFieldObject"/>), the triangle wall (<see cref="TriangleWallFieldObject"/>) and the script label trigger (<see cref="ScriptLabelFieldObject"/>) at <c>0x0065F170..0x00660064</c>.</summary>
public interface IProbeWallScriptHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity destructor (thiscall).</summary>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyFieldEntityBase(uint instance);

	/// <summary>0x007BA278: the light entity base constructor (thiscall, parent, ret 4).</summary>
	void ConstructLightEntityBase(uint instance, uint parent);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, parent, ret 4).</summary>
	void ConstructFieldEntityBase(uint instance, uint parent);

	/// <summary>0x0081139C: ANDs the word +2 of the record linked at +0x80 with the low word of <paramref name="mask"/> (cdecl, entity and mask); the result is unused here.</summary>
	void ClearLinkedHitBits(uint instance, uint mask);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in parameter order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007A7B30: registers an entity with the manager in <paramref name="manager"/> (thiscall, entity, ret 4).</summary>
	void RegisterWithManager(uint manager, uint instance);

	/// <summary>0x007A7BC8: removes an entity from the manager in <paramref name="manager"/> (thiscall, entity, ret 4).</summary>
	void UnregisterFromManager(uint manager, uint instance);

	/// <summary>0x0078EA2C: the squared 3D distance between two position records, returned in st0 (cdecl, two addresses).</summary>
	double SquaredDistance(uint first, uint second);

	/// <summary>0x007A9180: the squared distance of two positions in the horizontal plane, returned in st0 (cdecl, two addresses).</summary>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0068D5A8: the player character of a slot, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00794388: appends the lighting record at +0xE4 of <paramref name="source"/> to the primary light table under an entity id (cdecl, id and source).</summary>
	void AddPrimaryLight(uint entityId, uint source);

	/// <summary>0x0082DCBC: the sine of a 16-bit fixed point angle (angle in <c>ecx</c>), returned in st0.</summary>
	double SineOfAngle(uint angle);

	/// <summary>0x0082D990: pushes a copy of a matrix on the matrix stack (source matrix in <c>ecx</c>).</summary>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082EB80: pops <paramref name="count"/> matrices off the matrix stack (count in <c>ecx</c>).</summary>
	void PopMatrices(uint count);

	/// <summary>0x008316B4: translates the matrix-stack head by the vector at <paramref name="vector"/> (<c>ecx</c> 0, vector in <c>edx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the depth axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x00830AA0: transforms the point given as three raw floats by the matrix-stack head into <paramref name="destination"/> (<c>ecx</c> 0, point in <c>edx</c>, destination pushed, ret 4).</summary>
	void TransformPoint(ReadOnlySpan<uint> point, uint destination);

	/// <summary>0x0082EAB8: transforms the direction at <paramref name="source"/> by the matrix-stack head into <paramref name="destination"/> (<c>ecx</c> 0, source in <c>edx</c>, destination pushed, ret 4).</summary>
	void TransformDirection(uint source, uint destination);

	/// <summary>0x0083173C: the length of the vector in <c>ecx</c>, returned in st0.</summary>
	double VectorLength(uint vector);

	/// <summary>0x0082DF08: normalizes the vector in <c>ecx</c> in place; the length it leaves in st0 is discarded.</summary>
	void NormalizeVector(uint vector);

	/// <summary>0x00807D60: 0 when the area id in 0x00AAFC9C is found in the table at 0x0097F1C8, otherwise 1 (cdecl).</summary>
	uint IsAreaMissingFromTable();

	/// <summary>0x0080A640: 1 when the entry of the area id in 0x00AAFC9C in the table at 0x0097F040 is 14, otherwise 0 (cdecl).</summary>
	uint IsAreaKindFourteen();

	/// <summary>0x008173B4: whether the task and its parents are not queued for destruction (thiscall).</summary>
	uint IsTaskLive(uint task);

	/// <summary>0x006BC800: constructs a quest script thread at a label of a holder (thiscall, holder and label, ret 8).</summary>
	void ConstructScriptThread(uint thread, uint holder, uint label);

	/// <summary>0x008172D4: attaches a task to a parent task (thiscall, one argument, ret 4).</summary>
	void AttachTask(uint task, uint parent);

	/// <summary>0x0061CDB0: the debug print, a native no-op (cdecl, flags, format and value).</summary>
	void PrintDebug(uint flags, uint format, uint value);
}

/// <summary>Float helpers shared by the probe, wall and script label objects.</summary>
internal static class ProbeWallMath
{
	/// <summary>A single-precision float from its bits.</summary>
	internal static float Single(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>The single-precision float stored at <paramref name="address"/>.</summary>
	internal static float ReadSingle(INativeMemory memory, uint address) => Single(memory.ReadUInt32(address));

	/// <summary>Stores a double rounded to single precision (<c>fstp dword</c>).</summary>
	internal static void WriteSingle(INativeMemory memory, uint address, double value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits((float)value));

	/// <summary>The truncating <c>fistp dword</c> (round toward zero); out of range values and NaN give the integer indefinite.</summary>
	internal static int TruncateToInt32(double value)
	{
		double truncated = Math.Truncate(value);
		return double.IsNaN(truncated) || truncated < -2147483648.0 || truncated > 2147483647.0 ? int.MinValue : (int)truncated;
	}

	/// <summary>The double stored at <paramref name="address"/>.</summary>
	internal static double ReadDouble(INativeMemory memory, uint address) =>
		BitConverter.Int64BitsToDouble((long)(((ulong)memory.ReadUInt32(address + 4) << 32) | memory.ReadUInt32(address)));

	/// <summary>The clamp the constructors apply to a signed count: 0 when it is not positive, otherwise 1.</summary>
	internal static uint ClampToFlag(uint value)
	{
		int signed = unchecked((int)value);
		if (signed <= 0)
			signed = 0;
		if (signed >= 1)
			signed = 1;
		return unchecked((uint)signed);
	}
}

/// <summary>
/// The light probe (vtable <c>0x00B334D8</c>, 0x100 bytes): while the camera is within range it turns an offset position and a radius into a blend factor from the
/// entities and players near it, and feeds the blended lighting record at +0xE4 to the primary light table.
/// </summary>
public static class LightProbeFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B334D8;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint SpawnRecordSlotAddress = 0x00B334EC;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C8728;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The camera pointer; the squared range check measures to +0x178 of it.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The three float constants the range check and the blend read: far squared range, near threshold and its bias.</summary>
	public const uint FarSquaredConstant = 0x00938E34, NearThresholdConstant = 0x00938E30, NearBiasConstant = 0x00938E2C;

	/// <summary>The float constants of the angle conversion and the blend: the height scale, the sine scale, the full turn scale and divisor, zero and one.</summary>
	public const uint HeightScaleConstant = 0x00938E28, SineScaleConstant = 0x00938E24, TurnScaleConstant = 0x00938E20, TurnDivisorConstant = 0x00938E1C,
		ZeroConstant = 0x00938E18, OneConstant = 0x00938E14;

	/// <summary>The double constants of the radius scale: its factor (0.1) and bias (1.0).</summary>
	public const uint ScaleFactorConstant = 0x00938DF0, ScaleBiasConstant = 0x00938DF8;

	/// <summary>The matrix the update pushes a copy of.</summary>
	public const uint BaseMatrix = 0x00A21740;

	/// <summary>The three tuning color floats of the constructor (+0xD8..+0xE0 and, below, +0xBC..+0xC8).</summary>
	public const uint ColorGlobal = 0x00A9D46C, BlendGlobal = 0x00A9D484;

	/// <summary>The entity table, its first index and its count.</summary>
	public const uint EntityTable = 0x00AAD720, EntityFirstGlobal = 0x00AAE168, EntityCountGlobal = 0x00AAE164;

	/// <summary>The mode global the direction flip checks.</summary>
	public const uint ModeGlobal = 0x00AAFDB8;

	/// <summary>The 0x0065F170 deleting destructor (stdcall, flags, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065F170)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IProbeWallScriptHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0065F194 destructor: stores the vtable, clears the low three bits of the linked hit record (mask -3) and runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065F194)]
	public static void Destroy(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.ClearLinkedHitBits(instance, 0xFFFFFFFD);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>The 0x0065F6FC factory (cdecl, one argument): allocates 0x100 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0065F6FC)]
	public static uint Create(uint spawn, INativeMemory memory, IProbeWallScriptHost host)
	{
		uint block = host.Allocate(0x100);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x0065F778 constructor (thiscall, parent and spawn record, ret 8): runs the light entity base constructor, stores the vtable and type name, applies the
	/// spawn record through the vtable, then takes the radius index from the signed word at spawn+8 and the tuning colors from the globals. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065F778)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IProbeWallScriptHost host)
	{
		host.ConstructLightEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		uint blend0 = memory.ReadUInt32(BlendGlobal);
		uint blend1 = memory.ReadUInt32(BlendGlobal + 4);
		uint radiusIndex = unchecked((uint)(int)(short)memory.ReadUInt16(spawn + 8));
		uint blend2 = memory.ReadUInt32(BlendGlobal + 8);
		uint blend3 = memory.ReadUInt32(BlendGlobal + 0xC);
		memory.WriteUInt32(instance + 0xE4, 0);
		memory.WriteUInt32(instance + 0x90, radiusIndex);
		memory.WriteUInt32(instance + 0xE8, 0);
		memory.WriteUInt32(instance + 0xBC, blend0);
		memory.WriteUInt32(instance + 0xEC, 0);
		memory.WriteUInt32(instance + 0xC0, blend1);
		memory.WriteUInt32(instance + 0x9C, 0);
		memory.WriteUInt32(instance + 0xC4, blend2);
		memory.WriteUInt32(instance + 0xF0, 0x3F000000);
		memory.WriteUInt32(instance + 0xC8, blend3);
		memory.WriteUInt32(instance + 0xF4, 0);
		memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(ColorGlobal));
		memory.WriteUInt32(instance + 0xF8, 0);
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(ColorGlobal + 4));
		memory.WriteUInt32(instance + 0xFC, 0);
		memory.WriteUInt32(instance + 0xE0, memory.ReadUInt32(ColorGlobal + 8));
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 0x10));
		return instance;
	}

	/// <summary>
	/// The 0x0065F1F8 update (vtable slot 1): when the squared distance to the camera exceeds the far range it sets bit 0 of the word +8 and stops. Otherwise it
	/// derives the two clamped range ends (+0xB0/+0xB4/+0xB8), the radius (+0x98) and its scale (+0xA8) from the settings words, advances the angle counters,
	/// transforms the forward vector into +0xCC and flips +0xD4 when the area asks for it; with a non-zero radius it blends the lighting record at +0xE4 and +0xF4
	/// for each entity of the same group and each player within it, registering them with the primary light table.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065F1F8)]
	public static void Update(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		uint position = instance + 0x38;
		double cameraDistance = host.SquaredDistance(position, memory.ReadUInt32(CameraGlobal) + 0x178);
		if (cameraDistance > ProbeWallMath.ReadSingle(memory, FarSquaredConstant))
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return;
		}

		uint color0 = memory.ReadUInt32(ColorGlobal);
		uint color1 = memory.ReadUInt32(ColorGlobal + 4);
		uint color2 = memory.ReadUInt32(ColorGlobal + 8);
		double threshold = ProbeWallMath.ReadSingle(memory, NearThresholdConstant);
		double bias = ProbeWallMath.ReadSingle(memory, NearBiasConstant);
		memory.WriteUInt32(instance + 0xD8, color0);
		memory.WriteUInt32(instance + 0xDC, color1);
		memory.WriteUInt32(instance + 0xE0, color2);
		uint flags = 0;
		uint rawX = memory.ReadUInt32(instance + 0x68);
		if ((double)ProbeWallMath.Single(rawX) >= threshold)
		{
			ProbeWallMath.WriteSingle(memory, instance + 0xB0, (double)ProbeWallMath.Single(rawX) + bias);
			flags = 1;
		}
		else
			memory.WriteUInt32(instance + 0xB0, rawX);

		uint rawY = memory.ReadUInt32(instance + 0x6C);
		if ((double)ProbeWallMath.Single(rawY) >= threshold)
		{
			ProbeWallMath.WriteSingle(memory, instance + 0xB4, (double)ProbeWallMath.Single(rawY) + bias);
			flags |= 2;
		}
		else
			memory.WriteUInt32(instance + 0xB4, rawY);
		memory.WriteUInt32(instance + 0xA0, flags);

		memory.WriteUInt32(instance + 0xB8, memory.ReadUInt32(instance + 0x70));
		uint setting = memory.ReadUInt32(instance + 0x84);
		int scaleWord = (short)memory.ReadUInt16(instance + 0x8A);
		int radiusWord = unchecked((int)setting) >> 16;
		double radius = radiusWord * (double)ProbeWallMath.ReadSingle(memory, HeightScaleConstant);
		double scale = scaleWord * ProbeWallMath.ReadDouble(memory, ScaleFactorConstant) + ProbeWallMath.ReadDouble(memory, ScaleBiasConstant);
		ProbeWallMath.WriteSingle(memory, instance + 0x98, radius);
		ProbeWallMath.WriteSingle(memory, instance + 0xA8, scale);
		uint step = (ushort)setting;
		memory.WriteUInt32(instance + 0xA4, step);
		if ((flags & 1) != 0)
		{
			memory.WriteUInt32(instance + 0x8C, memory.ReadUInt32(instance + 0x8C) + step);
			memory.WriteUInt32(instance + 0x94, 0);
		}
		else if ((flags & 2) != 0)
		{
			uint angle = memory.ReadUInt32(instance + 0x9C) + step;
			memory.WriteUInt32(instance + 0x9C, angle);
			double sine = host.SineOfAngle(angle);
			memory.WriteUInt32(instance + 0x94, unchecked((uint)ProbeWallMath.TruncateToInt32(sine * ProbeWallMath.ReadSingle(memory, SineScaleConstant))));
		}

		host.PushMatrixCopy(BaseMatrix);
		double turn = unchecked((int)memory.ReadUInt32(instance + 0x94)) * (double)ProbeWallMath.ReadSingle(memory, TurnScaleConstant);
		turn /= ProbeWallMath.ReadSingle(memory, TurnDivisorConstant);
		int turnAngle = ProbeWallMath.TruncateToInt32(turn);
		host.RotateMatrixZ(0, unchecked((uint)turnAngle + memory.ReadUInt32(instance + 0x8C)));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x88));
		uint direction = instance + 0xCC;
		host.TransformPoint([0, 0, 0xBF800000], direction);
		host.PopMatrices(1);
		double length = host.VectorLength(direction);
		double zero = ProbeWallMath.ReadSingle(memory, ZeroConstant);
		if (length < zero || length > zero)
		{
			host.NormalizeVector(direction);
			if (memory.ReadUInt32(ModeGlobal) == 0 || host.IsAreaMissingFromTable() == 0)
				ProbeWallMath.WriteSingle(memory, instance + 0xD4, -(double)ProbeWallMath.ReadSingle(memory, instance + 0xD4));
		}

		double radiusNow = ProbeWallMath.ReadSingle(memory, instance + 0x98);
		zero = ProbeWallMath.ReadSingle(memory, ZeroConstant);
		if (!(zero < radiusNow || zero > radiusNow))
			return;

		int index = unchecked((int)memory.ReadUInt32(EntityFirstGlobal));
		int limit = unchecked((int)memory.ReadUInt32(EntityCountGlobal) + index);
		while (index < limit)
		{
			uint entity = memory.ReadUInt32(unchecked(EntityTable + (uint)index * 4));
			if (entity != 0 && memory.ReadUInt16(instance + 0x28) == memory.ReadUInt16(entity + 0x28))
			{
				double planar = host.PlanarDistanceSquared(entity + 0x38, position);
				if (BlendLight(instance, planar, memory))
					host.AddPrimaryLight(memory.ReadUInt16(entity + 0x1C), instance);
				limit = unchecked((int)(memory.ReadUInt32(EntityFirstGlobal) + memory.ReadUInt32(EntityCountGlobal)));
			}

			index++;
		}

		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			double planar = host.PlanarDistanceSquared(player + 0x38, position);
			if (BlendLight(instance, planar, memory) && host.IsAreaKindFourteen() == 0)
				host.AddPrimaryLight(memory.ReadUInt16(player + 0x1C), instance);
		}
	}

	/// <summary>
	/// The blend both entity loops of <see cref="Update"/> run: when the squared radius reaches the planar distance (and neither is NaN) it takes one minus the
	/// distance ratio, scales it by +0xA8, clamps it to one and writes the lighting record +0xF4..+0xFC and +0xE4..+0xEC as the start values +0xC0.. plus the
	/// factor times the span to +0xB0.. and +0xCC... Returns false when the distance is out of range.
	/// </summary>
	private static bool BlendLight(uint instance, double planar, INativeMemory memory)
	{
		double radiusSquared = ProbeWallMath.ReadSingle(memory, instance + 0x98);
		radiusSquared *= radiusSquared;
		if (!(radiusSquared >= planar))
			return false;

		double one = ProbeWallMath.ReadSingle(memory, OneConstant);
		double factor = (one - planar / radiusSquared) * ProbeWallMath.ReadSingle(memory, instance + 0xA8);
		if (factor > one)
			factor = one;
		double c0 = ProbeWallMath.ReadSingle(memory, instance + 0xC0);
		double span0 = ProbeWallMath.ReadSingle(memory, instance + 0xB0) - c0;
		double c1 = ProbeWallMath.ReadSingle(memory, instance + 0xC4);
		double span1 = ProbeWallMath.ReadSingle(memory, instance + 0xB4) - c1;
		double c2 = ProbeWallMath.ReadSingle(memory, instance + 0xC8);
		double span2 = ProbeWallMath.ReadSingle(memory, instance + 0xB8) - c2;
		ProbeWallMath.WriteSingle(memory, instance + 0xF4, span0 * factor + c0);
		ProbeWallMath.WriteSingle(memory, instance + 0xF8, span1 * factor + c1);
		ProbeWallMath.WriteSingle(memory, instance + 0xFC, span2 * factor + c2);
		double d8 = ProbeWallMath.ReadSingle(memory, instance + 0xD8);
		double spanA = ProbeWallMath.ReadSingle(memory, instance + 0xCC) - d8;
		ProbeWallMath.WriteSingle(memory, instance + 0xE4, spanA * factor + d8);
		double dc = ProbeWallMath.ReadSingle(memory, instance + 0xDC);
		double spanB = ProbeWallMath.ReadSingle(memory, instance + 0xD0) - dc;
		ProbeWallMath.WriteSingle(memory, instance + 0xE8, spanB * factor + dc);
		double e0 = ProbeWallMath.ReadSingle(memory, instance + 0xE0);
		double spanC = ProbeWallMath.ReadSingle(memory, instance + 0xD4) - e0;
		ProbeWallMath.WriteSingle(memory, instance + 0xEC, spanC * factor + e0);
		return true;
	}
}

/// <summary>
/// The triangle wall (vtable <c>0x00B33580</c>, 0x254 bytes): a box of half extents given by the scale words at +0x68 and +0x70 and a height at +0x6C, built from
/// eight corner points and eight triangle records, registered with the manager in 0x00AAB3F0.
/// </summary>
public static class TriangleWallFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B33580;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint SpawnRecordSlotAddress = 0x00B33594;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009FF9A8;

	/// <summary>The manager the walls register with.</summary>
	public const uint ManagerGlobal = 0x00AAB3F0;

	/// <summary>The three tuning floats <see cref="InitializeTuning"/> stores.</summary>
	public const uint TuningFirstGlobal = 0x00A8FA0C, TuningSecondGlobal = 0x00A8FA10, TuningThirdGlobal = 0x00A8FA14;

	/// <summary>The surface flag table of <see cref="SelectSurfaceFlags"/>.</summary>
	public const uint SurfaceFlagTable = 0x009C87BC;

	/// <summary>The corner index bytes (three per triangle), the corner direction table (three floats per triangle), and the matrix the geometry pushes a copy of.</summary>
	public const uint CornerIndexTable = 0x009C87A4, DirectionTable = 0x009C8740, BaseMatrix = 0x00A21740;

	/// <summary>The float constants of the geometry: three, one half and minus one half.</summary>
	public const uint ThreeConstant = 0x00938E38, HalfConstant = 0x00938E3C, MinusHalfConstant = 0x00938E44;

	/// <summary>The half scale the constructor stores in the squared collision radius at +0xBC.</summary>
	public const uint ConstructorHalfConstant = 0x00938E48;

	/// <summary>The 0x0065F8B0 tuning initializer: stores 1.0, 8.0 and 1.5 in 0x00A8FA0C, 0x00A8FA10 and 0x00A8FA14.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065F8B0)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>The 0x0065F8D0 deleting destructor (stdcall, flags, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065F8D0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IProbeWallScriptHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0065F8F4 destructor: stores the vtable, removes the wall from the manager when there is one and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065F8F4)]
	public static void Destroy(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		uint manager = memory.ReadUInt32(ManagerGlobal);
		if (manager != 0)
			host.UnregisterFromManager(manager, instance);
		host.DestroyFieldEntityBase(instance);
	}

	/// <summary>The 0x0065F960 factory (cdecl, one argument): allocates 0x254 bytes and, when that works, runs <see cref="Construct"/> with the manager global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0065F960)]
	public static uint Create(uint spawn, INativeMemory memory, IProbeWallScriptHost host)
	{
		uint block = host.Allocate(0x254);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ManagerGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x0065F9E4 constructor (thiscall, parent and spawn record, ret 8): runs the field entity base constructor, stores the vtable and type name, applies the
	/// spawn record through the vtable, sets bit 30 of the flags at +0x30, selects the surface flags and builds the face records, then fills the collision header
	/// (+0xAC..+0xD0) from the position and registers with the manager. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065F9E4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IProbeWallScriptHost host)
	{
		host.ConstructFieldEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		SelectSurfaceFlags(instance, memory);
		BuildFaceRecords(instance, memory, host);
		double half = ProbeWallMath.ReadSingle(memory, ConstructorHalfConstant);
		double scaleY = ProbeWallMath.ReadSingle(memory, instance + 0x68);
		double scaleX = ProbeWallMath.ReadSingle(memory, instance + 0x70);
		double scaledY = scaleY * half;
		double scaledX = scaleX * half;
		ProbeWallMath.WriteSingle(memory, instance + 0xBC, scaledY * scaledY + scaledX * scaledX);
		uint manager = memory.ReadUInt32(ManagerGlobal);
		memory.WriteUInt32(instance + 0xC4, 8);
		memory.WriteUInt32(instance + 0xC8, instance + 0x1F4);
		memory.WriteUInt32(instance + 0xCC, 8);
		memory.WriteUInt32(instance + 0xD0, instance + 0xD4);
		memory.WriteUInt32(instance + 0xAC, instance + 0xC4);
		memory.WriteUInt32(instance + 0xB0, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0xB4, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0xB8, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0xC0, memory.ReadUInt32(instance + 0x88));
		if (manager != 0)
			host.RegisterWithManager(manager, instance);
		return instance;
	}

	/// <summary>
	/// The 0x0065FB08 surface flag selection: with a zero kind at +0x84 it keeps +0x88 (1 when that is zero too); with a kind above 5 it resets the kind to 1; the
	/// flags are then the table entry of the kind (when one was set) or the kept flags, with bit 30 set, stored at +0x88.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065FB08)]
	public static void SelectSurfaceFlags(uint instance, INativeMemory memory)
	{
		uint kind = memory.ReadUInt32(instance + 0x84);
		uint flags;
		if (kind == 0)
		{
			flags = memory.ReadUInt32(instance + 0x88);
			if (flags == 0)
				flags = 1;
		}
		else
		{
			if (kind > 5)
			{
				memory.WriteUInt32(instance + 0x84, 1);
				kind = 1;
			}

			flags = memory.ReadUInt32(SurfaceFlagTable + kind * 4);
		}

		memory.WriteUInt32(instance + 0x88, flags | 0x40000000);
	}

	/// <summary>
	/// The 0x0065FB4C face builder: lays out the eight corners of the box (half extents of the scale words +0x68 and +0x70, the height word +0x6C raw), pushes the
	/// transform of the position and yaw, transforms each corner into +0x1F4 and each direction of the table into the eight 0x24-byte face records at +0xD4 (corner
	/// indices, the surface flag word, the transformed direction, the centroid of the three corners and the squared half extent of the face).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065FB4C)]
	public static void BuildFaceRecords(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		double scaleY = ProbeWallMath.ReadSingle(memory, instance + 0x68);
		double scaleX = ProbeWallMath.ReadSingle(memory, instance + 0x70);
		double minusHalf = ProbeWallMath.ReadSingle(memory, MinusHalfConstant);
		double half = ProbeWallMath.ReadSingle(memory, HalfConstant);
		uint rawHeight = memory.ReadUInt32(instance + 0x6C);
		uint yHalf = BitConverter.SingleToUInt32Bits((float)(scaleY * half));
		uint yMinus = BitConverter.SingleToUInt32Bits((float)(scaleY * minusHalf));
		uint xHalf = BitConverter.SingleToUInt32Bits((float)(scaleX * half));
		uint xMinus = BitConverter.SingleToUInt32Bits((float)(scaleX * minusHalf));
		uint[] corners =
		[
			yMinus, 0, xHalf, yMinus, rawHeight, xHalf, yHalf, rawHeight, xHalf, yHalf, 0, xHalf,
			yMinus, 0, xMinus, yMinus, rawHeight, xMinus, yHalf, rawHeight, xMinus, yHalf, 0, xMinus,
		];
		host.PushMatrixCopy(BaseMatrix);
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		for (uint corner = 0; corner < 8; corner++)
			host.TransformPoint(corners.AsSpan((int)corner * 3, 3), instance + 0x1F4 + corner * 12);

		uint record = instance + 0xD4;
		uint indexCursor = CornerIndexTable;
		uint directionCursor = DirectionTable;
		for (uint face = 0; face < 8; face++)
		{
			memory.WriteUInt16(record, unchecked((ushort)(short)(sbyte)memory.ReadByte(indexCursor)));
			memory.WriteUInt16(record + 2, unchecked((ushort)(short)(sbyte)memory.ReadByte(indexCursor + 1)));
			memory.WriteUInt16(record + 4, unchecked((ushort)(short)(sbyte)memory.ReadByte(indexCursor + 2)));
			indexCursor += 3;
			host.TransformDirection(directionCursor, record + 8);
			directionCursor += 12;
			double three = ProbeWallMath.ReadSingle(memory, ThreeConstant);
			uint corner0 = instance + 0x1F4 + memory.ReadUInt16(record) * 12u;
			uint corner1 = instance + 0x1F4 + memory.ReadUInt16(record + 2) * 12u;
			uint corner2 = instance + 0x1F4 + memory.ReadUInt16(record + 4) * 12u;
			double sumX = (ProbeWallMath.ReadSingle(memory, corner2) + (double)ProbeWallMath.ReadSingle(memory, corner1)) + ProbeWallMath.ReadSingle(memory, corner0);
			double centerX = sumX / three;
			double sumY = ((double)ProbeWallMath.ReadSingle(memory, corner1 + 4) + ProbeWallMath.ReadSingle(memory, corner2 + 4)) + ProbeWallMath.ReadSingle(memory, corner0 + 4);
			double centerY = sumY / three;
			double sumZ = (ProbeWallMath.ReadSingle(memory, corner2 + 8) + (double)ProbeWallMath.ReadSingle(memory, corner1 + 8)) + ProbeWallMath.ReadSingle(memory, corner0 + 8);
			double centerZ = sumZ / three;
			ProbeWallMath.WriteSingle(memory, record + 0x14, centerX);
			ProbeWallMath.WriteSingle(memory, record + 0x18, centerY);
			double halfExtent = ProbeWallMath.ReadSingle(memory, HalfConstant);
			ProbeWallMath.WriteSingle(memory, record + 0x1C, centerZ);
			halfExtent *= ProbeWallMath.ReadSingle(memory, (face & 2) == 0 ? instance + 0x68 : instance + 0x70);
			ProbeWallMath.WriteSingle(memory, record + 0x20, halfExtent * halfExtent);
			memory.WriteUInt16(record + 6, (ushort)memory.ReadUInt32(instance + 0x88));
			record += 0x24;
		}

		host.PopMatrix();
	}
}

/// <summary>
/// The script label trigger (vtable <c>0x00B33628</c>): a field object that, while live, starts a quest script thread at the label stored at +0xB4 of the
/// script holder chosen by +0xB8, once.
/// </summary>
public static class ScriptLabelFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B33628;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint SpawnRecordSlotAddress = 0x00B3363C;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C87E0;

	/// <summary>The two quest script holder globals the thread is started in, selected by the clamped kind (0 and 1).</summary>
	public const uint FirstHolderGlobal = 0x00A95AA8, SecondHolderGlobal = 0x00A95AA4;

	/// <summary>The task the thread is attached to.</summary>
	public const uint AttachParentGlobal = 0x00ACA384;

	/// <summary>The kind names and format strings the state print passes by address.</summary>
	public const uint FirstKindName = 0x00938E4C, SecondKindName = 0x00938E54, KindFormat = 0x00938E5C, LabelFormat = 0x00938E6C;

	/// <summary>The 0x0065FD7C deleting destructor (stdcall, flags, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065FD7C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IProbeWallScriptHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0065FDA0 destructor: stores the vtable and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065FDA0)]
	public static void Destroy(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldEntityBase(instance);
	}

	/// <summary>The 0x0065FDF0 live check (vtable slot 13): when a thread is held at +0xAC and its task is no longer live, clears the thread (+0xAC) and the started flag (+0xB0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065FDF0)]
	public static void ReleaseFinishedThread(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		uint thread = memory.ReadUInt32(instance + 0xAC);
		if (thread == 0 || host.IsTaskLive(thread) != 0)
			return;
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt32(instance + 0xB0, 0);
	}

	/// <summary>
	/// The 0x0065FE18 constructor (thiscall, parent and spawn record, ret 8): runs the field entity base constructor, stores the vtable and type name, applies the
	/// spawn record through the vtable, copies the label from +0x84 to +0xB4, clears the thread and started flag and stores the kind +0x8C clamped to 0 or 1 at +0xB8.
	/// Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065FE18)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IProbeWallScriptHost host)
	{
		host.ConstructFieldEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		uint label = memory.ReadUInt32(instance + 0x84);
		uint kind = memory.ReadUInt32(instance + 0x8C);
		memory.WriteUInt32(instance + 0xB4, label);
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xB8, ProbeWallMath.ClampToFlag(kind));
		return instance;
	}

	/// <summary>The 0x0065FED0 dispatch (vtable slot 12 when it is not started, slot 13 when it is): calls the object's own vtable function at +0x30 while +0xB0 is 0 and the one at +0x34 while it is 1.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065FED0)]
	public static void Dispatch(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		uint started = memory.ReadUInt32(instance + 0xB0);
		uint vtable = memory.ReadUInt32(instance);
		if (started == 0)
			host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x30), []);
		else if (started == 1)
			host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x34), []);
	}

	/// <summary>
	/// The 0x0065FEEC state print (vtable slot 14): copies the label +0x84 to +0xB4, stores the kind +0x8C clamped to 0 or 1 at +0xB8, and prints the label and the
	/// name of the kind through the (no-op) debug print.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065FEEC)]
	public static void PrintState(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		uint label = memory.ReadUInt32(instance + 0x84);
		uint kind = ProbeWallMath.ClampToFlag(memory.ReadUInt32(instance + 0x8C));
		memory.WriteUInt32(instance + 0xB4, label);
		memory.WriteUInt32(instance + 0xB8, kind);
		host.PrintDebug(0x130020, KindFormat, label);
		host.PrintDebug(0x130022, LabelFormat, kind == 0 ? FirstKindName : SecondKindName);
	}

	/// <summary>
	/// The 0x0065FF5C update (vtable slot 11, one ignored argument, ret 4): with a label at +0xB4 and no thread started it picks the script holder of the kind
	/// (+0xB8) and, when there is one, allocates the 0x198-byte thread, constructs it at the label, stores it at +0xAC and attaches it; the started flag +0xB0 is
	/// set whenever it got that far (also when the allocation failed).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065FF5C)]
	public static void Update(uint instance, INativeMemory memory, IProbeWallScriptHost host)
	{
		uint label = memory.ReadUInt32(instance + 0xB4);
		if (label == 0)
			return;
		uint holder = 0;
		uint kind = memory.ReadUInt32(instance + 0xB8);
		if (kind == 0)
			holder = memory.ReadUInt32(FirstHolderGlobal);
		else if (kind == 1)
			holder = memory.ReadUInt32(SecondHolderGlobal);
		if (memory.ReadUInt32(instance + 0xB0) != 0 || memory.ReadUInt32(instance + 0xAC) != 0 || holder == 0)
			return;

		uint thread = host.Allocate(0x198);
		if (thread != 0)
			host.ConstructScriptThread(thread, holder, memory.ReadUInt32(instance + 0xB4));
		memory.WriteUInt32(instance + 0xAC, thread);
		if (thread != 0)
			host.AttachTask(thread, memory.ReadUInt32(AttachParentGlobal));
		memory.WriteUInt32(instance + 0xB0, 1);
	}
}
