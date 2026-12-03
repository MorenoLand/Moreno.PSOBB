using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the player range effect object (vtable <c>0x00B35A20</c>) at <c>0x0066EE90..0x0066F2A7</c> and its factory at <c>0x0066F2AC</c>.</summary>
public interface IPlayerRangeEffectHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntity(uint instance);

	/// <summary>0x0066F328: the constructor of the object (thiscall, parent and spawn record, ret 8).</summary>
	void ConstructEffect(uint instance, uint parent, uint spawn);

	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x007A9180: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x004F7C84: whether the debug display is on (cdecl); zero when it is off.</summary>
	uint IsDebugDisplayEnabled();

	/// <summary>0x0061CDB0: the debug draw no-op, called with the position, the radius bits, a record on the stack (first one the original builds) and 0.5f (cdecl, four arguments).</summary>
	void DrawDebugOuterMarker(uint position, uint radiusBits, ReadOnlySpan<uint> shape);

	/// <summary>0x0061CDB0: the debug draw no-op, called with the position, the radius bits, a record 0x10 bytes below the first stack record and 0.5f (cdecl, four arguments).</summary>
	void DrawDebugInnerMarker(uint position, uint radiusBits, ReadOnlySpan<uint> shape);

	/// <summary>0x0061CDB0: the debug draw no-op, called with the position, the end point record 0x10 bytes above the first stack record and the color 0xFFFF0000 twice (cdecl, four arguments).</summary>
	void DrawDebugAimLine(uint position, ReadOnlySpan<uint> end);

	/// <summary>0x0061CDB0: the debug draw no-op, called with the end point record, 2.0f, the first stack record and, as a fourth argument it does not own, the position left on the stack by the previous call (cdecl).</summary>
	void DrawDebugAimSegment(ReadOnlySpan<uint> end, ReadOnlySpan<uint> shape, uint position);

	/// <summary>0x004FBF14: draws a debug text line (cdecl, object, kind, line and text address).</summary>
	void DrawDebugText(uint instance, uint kind, uint line, uint text);

	/// <summary>0x0082D990: pushes a copy of the transformation matrix at <paramref name="matrix"/> (thiscall).</summary>
	void PushTransformation(uint matrix);

	/// <summary>0x0082D8BC: rotates the transformation about the Y axis (thiscall on <paramref name="matrix"/>, angle in edx).</summary>
	void RotateTransformationY(uint matrix, uint angle);

	/// <summary>0x00830AA0: transforms the point by the current transformation and stores the result in <paramref name="destination"/> (thiscall with ecx 0, one argument, ret 4, the point in edx).</summary>
	void TransformPoint(ReadOnlySpan<uint> point, uint destination);

	/// <summary>0x0082EB80: pops <paramref name="count"/> transformations (thiscall).</summary>
	void PopTransformations(uint count);

	/// <summary>0x0082F9E0: the dot product of the offset record on the stack and the vector at <paramref name="direction"/> (thiscall, the second vector in edx), returned in st0.</summary>
	float DotProduct(ReadOnlySpan<uint> offset, uint direction);

	/// <summary>0x007BA924: sets the player's value word from a signed word (thiscall, one argument, ret 4).</summary>
	void SetPlayerValue(uint player, uint value);
}

/// <summary>The native callees of the player range effect constructor at <c>0x0066F328</c>.</summary>
public interface IPlayerRangeEffectConstructionHost
{
	/// <summary>0x007BA278: the field entity base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructEntity(uint instance, uint parent);

	/// <summary>0x007BA33C: the spawn record loader the constructor calls through the object's vtable (slot 5, thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);
}

/// <summary>The three floats the two tuning initializers store at <c>0x00A8FD74</c> and <c>0x00A8FD84</c>.</summary>
public static class PlayerRangeEffectTuning
{
	/// <summary>The first and second set of tuning floats.</summary>
	public const uint FirstGlobal = 0x00A8FD74, SecondGlobal = 0x00A8FD84;

	/// <summary>The 0x0066ED60 initializer: stores 1.0, 8.0 and 1.5 at <see cref="FirstGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066ED60)]
	public static void InitializeFirst(INativeMemory memory) => Store(FirstGlobal, memory);

	/// <summary>The third set of tuning floats.</summary>
	public const uint ThirdGlobal = 0x00A8FD90;

	/// <summary>The 0x0066F3B4 initializer: stores 1.0, 8.0 and 1.5 at <see cref="ThirdGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066F3B4)]
	public static void InitializeThird(INativeMemory memory) => Store(ThirdGlobal, memory);

	/// <summary>The 0x0066EE70 initializer: stores 1.0, 8.0 and 1.5 at <see cref="SecondGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066EE70)]
	public static void InitializeSecond(INativeMemory memory) => Store(SecondGlobal, memory);

	private static void Store(uint address, INativeMemory memory)
	{
		memory.WriteUInt32(address, 0x3F800000);
		memory.WriteUInt32(address + 4, 0x41000000);
		memory.WriteUInt32(address + 8, 0x3FC00000);
	}
}

/// <summary>
/// The player range effect object (vtable <c>0x00B35A20</c>, 0x9C bytes): pushes the players inside its radius (+0x68 scaled by the globals at 0x00939F68) along the direction at +0x90, which it
/// derives from the rotation at +0x88.
/// </summary>
public static class PlayerRangeEffectObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35A20;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x9C;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The transformation matrix the effect pushes.</summary>
	public const uint TransformationMatrix = 0x00A21740;

	/// <summary>The dot product threshold (0.0), the range scale and the range offset.</summary>
	public const uint DotThresholdGlobal = 0x00939F64, RangeScaleGlobal = 0x00939F68, RangeOffsetGlobal = 0x00939F6C;

	/// <summary>The debug scale factors (2.0 and 10.0).</summary>
	public const uint DebugOuterScaleGlobal = 0x00939F70, DebugScaleGlobal = 0x00939F74;

	/// <summary>The kind of the four debug texts.</summary>
	public const uint DebugTextKind = 0x13;

	/// <summary>The value of +0x8C that makes the effect write the player's value word and flag directly.</summary>
	public const uint DirectMode = 0x10000;

	/// <summary>The flag set in the player's dword at +0x33C in the direct mode.</summary>
	public const uint DirectFlag = 0x02000000;

	/// <summary>The 0x0066EE90 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066EE90)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IPlayerRangeEffectHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0066EEB4 destructor: stores the vtable and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066EEB4)]
	public static void Destroy(uint instance, INativeMemory memory, IPlayerRangeEffectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntity(instance);
	}

	/// <summary>The global the constructor copies into +4.</summary>
	public const uint ConstructionGlobal = 0x009C9694;

	/// <summary>
	/// The 0x0066F328 constructor (thiscall, parent and spawn record, ret 8): runs the field entity base constructor, stores the vtable and the global at 0x009C9694 (+4), calls vtable slot 5 with the spawn
	/// record and clears the direction at +0x90.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent passed to the base constructor.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F328)]
	public static void Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPlayerRangeEffectConstructionHost host)
	{
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ConstructionGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(Vtable + 0x14), instance, spawn);
		memory.WriteUInt32(instance + 0x90, 0);
		memory.WriteUInt32(instance + 0x94, 0);
		memory.WriteUInt32(instance + 0x98, 0);
	}

	/// <summary>The 0x0066F2AC factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0066F2AC)]
	public static uint Create(uint spawn, INativeMemory memory, IPlayerRangeEffectHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		host.ConstructEffect(instance, memory.ReadUInt32(ParentGlobal), spawn);
		return instance;
	}

	/// <summary>
	/// The 0x0066EF04 function (vtable slot 2): when the debug display is on, draws the range markers at the position (+0x38) — two scaled by +0x68 and the globals at 0x00939F70 and 0x00939F74 — a line along the
	/// direction at +0x90 scaled by 0x00939F74, and four debug texts.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066EF04)]
	public static void DrawDebugMarkers(uint instance, INativeMemory memory, IPlayerRangeEffectHost host)
	{
		if (host.IsDebugDisplayEnabled() == 0)
			return;
		uint position = instance + 0x38;
		double range = ReadSingle(memory, instance + 0x68);
		float outerRadius = (float)(range * ReadSingle(memory, DebugScaleGlobal) * ReadSingle(memory, DebugOuterScaleGlobal));
		host.DrawDebugOuterMarker(position, BitConverter.SingleToUInt32Bits(outerRadius), [0x3F000000, 0, 0x3F800000]);
		float innerRadius = (float)(range * ReadSingle(memory, DebugScaleGlobal));
		host.DrawDebugInnerMarker(position, BitConverter.SingleToUInt32Bits(innerRadius), [0x3F000000, 0x3F800000, 0x3F800000]);
		float scale = ReadSingle(memory, DebugScaleGlobal);
		float x = (float)((double)ReadSingle(memory, instance + 0x90) * scale + ReadSingle(memory, instance + 0x38));
		float y = (float)((double)ReadSingle(memory, instance + 0x94) * scale + ReadSingle(memory, instance + 0x3C));
		float z = (float)((double)ReadSingle(memory, instance + 0x98) * scale + ReadSingle(memory, instance + 0x40));
		uint[] end = [BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), BitConverter.SingleToUInt32Bits(z)];
		host.DrawDebugAimLine(position, end);
		host.DrawDebugAimSegment(end, [0x3F000000, 0, 0x3F800000], position);
		host.DrawDebugText(instance, DebugTextKind, 0x1C, 0x00939F78);
		host.DrawDebugText(instance, DebugTextKind, 0x1D, 0x00939F84);
		host.DrawDebugText(instance, DebugTextKind, 0x1E, 0x00939F90);
		host.DrawDebugText(instance, DebugTextKind, 0x22, 0x00939F9C);
	}

	/// <summary>
	/// The 0x0066F044 function (vtable slot 1): returns early when the debug display is off and no player is inside the range (+0x68 scaled and offset by the globals at 0x00939F68 and 0x00939F6C, squared).
	/// Otherwise it derives the direction (+0x90) from the rotation (+0x88) and pushes each player inside the unoffset range with the value at +0x6C or +0x70 (by the dot product with the direction), into the player's word +0x28 and flag in <see cref="DirectMode"/> (+0x8C) or through its value setter.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F044)]
	public static void PushPlayersInRange(uint instance, INativeMemory memory, IPlayerRangeEffectHost host)
	{
		bool allOutside = true;
		if (host.IsDebugDisplayEnabled() == 0)
		{
			for (uint slot = 0; slot < 4; slot++)
			{
				if (host.GetPlayer(slot) == 0)
					continue;
				double reach = (double)ReadSingle(memory, instance + 0x68) * ReadSingle(memory, RangeScaleGlobal) + ReadSingle(memory, RangeOffsetGlobal);
				float limit = (float)(reach * reach);
				uint player = host.GetPlayer(slot);
				if (player == 0)
					continue;
				if (!(host.PlanarDistanceSquared(player + 0x38, instance + 0x38) >= limit))
					allOutside = false;
			}
		}
		if (host.IsDebugDisplayEnabled() == 0 && allOutside)
			return;
		host.PushTransformation(TransformationMatrix);
		host.RotateTransformationY(0, memory.ReadUInt32(instance + 0x88));
		host.TransformPoint([0, 0, 0xBF800000], instance + 0x90);
		host.PopTransformations(1);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			double span = (double)ReadSingle(memory, instance + 0x68) * ReadSingle(memory, RangeScaleGlobal);
			float limit = (float)(span * span);
			uint candidate = host.GetPlayer(slot);
			if (candidate == 0)
				continue;
			if (host.PlanarDistanceSquared(candidate + 0x38, instance + 0x38) >= limit)
				continue;
			float x = (float)((double)ReadSingle(memory, player + 0x38) - ReadSingle(memory, instance + 0x38));
			float z = (float)((double)ReadSingle(memory, player + 0x40) - ReadSingle(memory, instance + 0x40));
			uint[] offset = [BitConverter.SingleToUInt32Bits(x), 0, BitConverter.SingleToUInt32Bits(z)];
			float dot = host.DotProduct(offset, instance + 0x90);
			uint source = dot > ReadSingle(memory, DotThresholdGlobal) ? instance + 0x6C : instance + 0x70;
			int value = FloatingPointMath.TruncateToInt32(ReadSingle(memory, source));
			if (memory.ReadUInt32(instance + 0x8C) == DirectMode)
			{
				memory.WriteUInt16(player + 0x28, unchecked((ushort)value));
				memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | DirectFlag);
			}
			else
			{
				host.SetPlayerValue(player, unchecked((uint)(int)(short)value));
			}
		}
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}
