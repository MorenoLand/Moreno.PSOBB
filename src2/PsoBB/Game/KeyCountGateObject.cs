using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the ancient key count gate (<see cref="KeyCountGateObject"/>).</summary>
public interface IKeyCountGateHost : INativeObjectHost
{
	/// <summary>0x006296C8: the ancient key base destructor (thiscall).</summary>
	void DestroyKeyBase(uint instance);

	/// <summary>0x0062998C: the ancient key base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructKeyBase(uint instance, uint parent);

	/// <summary>0x0062974C: derives the key id and state from the raw id at +0x84 (thiscall).</summary>
	void ReadKeyId(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005C5598: the number of entries in the entity list (cdecl).</summary>
	uint GetEntityCount();

	/// <summary>0x005C55A0: the entity at <paramref name="index"/> of the entity list (cdecl).</summary>
	uint GetEntityAt(uint index);

	/// <summary>0x005C4F78: the count the entity contributes to a gate in mode 7 (thiscall).</summary>
	uint CountContribution(uint entity);

	/// <summary>0x007A9180: the squared distance between the position vectors at <paramref name="first"/> and <paramref name="second"/>, returned in st0 (cdecl).</summary>
	float Distance(uint first, uint second);

	/// <summary>0x008003E0: sends a 12-byte message record (thiscall, record in <c>ecx</c>).</summary>
	void SendMessage(ReadOnlySpan<byte> record);

	/// <summary>0x004F7C84: 1 when the debug overlays are enabled (cdecl).</summary>
	int IsDebugOverlayEnabled();

	/// <summary>0x0061CDB0: a one-byte no-op that takes the position, the radius and the color record (cdecl, three arguments).</summary>
	void DrawDebugRange(uint position, float radius, ReadOnlySpan<float> color);
}

/// <summary>
/// The ancient key count gate, vtable <c>0x00B2CF40</c> (object size <c>0xF8</c>): an ancient key object that counts the nearby entities whose
/// state matches its mode and, once the count reaches the threshold, raises its active flag and announces it.
/// </summary>
public static class KeyCountGateObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2CF40;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xF8;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6768;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the current area, sent in the announcement.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The vtable slot of the base update the gate runs first.</summary>
	public const uint BaseUpdateSlot = 0x58;

	/// <summary>The vtable slot of the announcement (<see cref="SendState"/>).</summary>
	public const uint AnnounceSlot = 0x4C;

	/// <summary>The vtable slot of an entity's own count in mode 6.</summary>
	public const uint EntityCountSlot = 0x88;

	private const uint RangeSquaredOffset = 0xE8;
	private const uint ActiveOffset = 0xEC;
	private const uint ModeOffset = 0xF0;
	private const uint ThresholdOffset = 0xF4;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The 0x00638EF8 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638EF8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IKeyCountGateHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00638F1C destructor: stores <see cref="Vtable"/> and runs the ancient key base destructor (0x006296C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638F1C)]
	public static void Destroy(uint instance, INativeMemory memory, IKeyCountGateHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyKeyBase(instance);
	}

	/// <summary>
	/// The 0x00638F6C announcement (vtable slot 19): sends the 12-byte record (5, 3, the switch id at +0x1C, 0, 0, the word at +0xC8, the area
	/// and whether the gate is active).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638F6C)]
	public static void SendState(uint instance, INativeMemory memory, IKeyCountGateHost host)
	{
		byte[] record = new byte[12];
		record[0] = 5;
		record[1] = 3;
		BitConverter.TryWriteBytes(record.AsSpan(2), memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(record.AsSpan(8), (ushort)memory.ReadUInt32(instance + 0xC8));
		record[10] = (byte)memory.ReadUInt32(AreaGlobal);
		record[11] = memory.ReadUInt32(instance + ActiveOffset) != 0 ? (byte)1 : (byte)0;
		host.SendMessage(record);
	}

	/// <summary>The 0x00638FC4 factory (cdecl, one argument): allocates the object, constructs it under the parent global and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x00638FC4)]
	public static uint Create(uint spawn, INativeMemory memory, IKeyCountGateHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00639040 constructor (thiscall, two arguments, ret 8): runs the ancient key base constructor, stores the vtable and type name,
	/// applies the spawn record through vtable slot 5, runs <see cref="Initialize"/> and clears the active flag.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00639040)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IKeyCountGateHost host)
	{
		host.ConstructKeyBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		Initialize(instance, memory, host);
		memory.WriteUInt32(instance + ActiveOffset, 0);
		return instance;
	}

	/// <summary>
	/// The 0x006390C0 spawn-parameter setup: reads the key id (0x0062974C), squares the range at +0x68 into +0xE8, takes the mode from +0x88
	/// (0 when it is 8 or more) and the threshold from +0x8C plus one.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006390C0)]
	public static void Initialize(uint instance, INativeMemory memory, IKeyCountGateHost host)
	{
		host.ReadKeyId(instance);
		double range = ReadSingle(memory, instance + 0x68);
		memory.WriteUInt32(instance + RangeSquaredOffset, BitConverter.SingleToUInt32Bits((float)(range * range)));
		int mode = unchecked((int)memory.ReadUInt32(instance + 0x88));
		memory.WriteUInt32(instance + ModeOffset, mode >= 8 ? 0 : unchecked((uint)mode));
		memory.WriteUInt32(instance + ThresholdOffset, unchecked(memory.ReadUInt32(instance + 0x8C) + 1));
	}

	/// <summary>
	/// The 0x00639104 update (vtable slot 1): runs the base update (slot 22), counts the listed entities in range whose state bytes (+0xF2, +0xF3)
	/// match the mode, then raises the active flag and announces it (slot 19) when the count reaches the threshold, or drops it and announces
	/// again when the count falls below it.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639104)]
	public static void Update(uint instance, INativeMemory memory, IKeyCountGateHost host)
	{
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + BaseUpdateSlot), []);
		int count = 0;
		uint total = host.GetEntityCount();
		for (uint index = 0; index != total; index++)
		{
			uint entity = host.GetEntityAt(index);
			if ((sbyte)memory.ReadByte(entity + 0xF1) != 0)
				continue;
			if (host.Distance(entity + 0x38, instance + 0x38) >= ReadSingle(memory, instance + RangeSquaredOffset))
				continue;
			uint mode = memory.ReadUInt32(instance + ModeOffset);
			if (mode > 7)
				continue;
			byte first = memory.ReadByte(entity + 0xF2);
			switch (mode)
			{
				case 0:
					count++;
					break;
				case 1:
					if (first == 0)
						count++;
					break;
				case 2:
					if (first == 1 && memory.ReadByte(entity + 0xF3) == 2)
						count++;
					break;
				case 3:
					if (first == 1 && memory.ReadByte(entity + 0xF3) == 1)
						count++;
					break;
				case 4:
					if (first == 1 && memory.ReadByte(entity + 0xF3) == 3)
						count++;
					break;
				case 5:
					if (first == 2)
						count++;
					break;
				case 6:
					if (first == 3)
						count = unchecked(count + (int)host.CallVirtual(entity, memory.ReadUInt32(memory.ReadUInt32(entity) + EntityCountSlot), []));
					break;
				default:
					if (first == 4)
						count = unchecked(count + (int)host.CountContribution(entity));
					break;
			}
		}
		if (count >= unchecked((int)memory.ReadUInt32(instance + ThresholdOffset)))
		{
			if (memory.ReadUInt32(instance + ActiveOffset) == 0)
			{
				uint announce = memory.ReadUInt32(memory.ReadUInt32(instance) + AnnounceSlot);
				memory.WriteUInt32(instance + ActiveOffset, 1);
				host.CallVirtual(instance, announce, []);
			}
		}
		else if (memory.ReadUInt32(instance + ActiveOffset) != 0)
		{
			uint announce = memory.ReadUInt32(memory.ReadUInt32(instance) + AnnounceSlot);
			memory.WriteUInt32(instance + ActiveOffset, 0);
			host.CallVirtual(instance, announce, []);
		}
	}

	/// <summary>The 0x006392C8 debug draw (vtable slot 2): with the debug overlays on, draws the gate's range around its position in gray.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006392C8)]
	public static void DrawDebugRange(uint instance, INativeMemory memory, IKeyCountGateHost host)
	{
		if (host.IsDebugOverlayEnabled() != 1)
			return;
		float radius = FloatingPointMath.SquareRoot(ReadSingle(memory, instance + RangeSquaredOffset));
		float gray = BitConverter.UInt32BitsToSingle(0x3E99999A);
		host.DrawDebugRange(instance + 0x38, radius, [gray, gray, gray, 0.0f]);
	}
}
