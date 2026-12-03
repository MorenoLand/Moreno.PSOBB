using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the mine (bm_o_mine.bml) field objects.</summary>
public interface IBmMineHost : INativeObjectHost
{
	/// <summary>0x0062F050: the destructor body of the neighbouring object kind whose deleting destructor is 0x006301E8 (thiscall).</summary>
	void DestroyNeighbourA(uint instance);

	/// <summary>0x0062F950: the destructor body of the neighbouring object kind whose deleting destructor is 0x0063020C (thiscall).</summary>
	void DestroyNeighbourB(uint instance);

	/// <summary>0x0062ED74: the mine base constructor, given the parent task (thiscall, one argument, ret 4).</summary>
	void ConstructMineBase(uint instance, uint parent);

	/// <summary>0x0062EE7C: the mine base destructor (thiscall).</summary>
	void DestroyMineBase(uint instance);

	/// <summary>Calls the function stored in the vtable at <paramref name="function"/> with the object in <c>ecx</c> and one stack argument (thiscall, ret 4).</summary>
	void CallVirtual(uint instance, uint function, uint argument);

	/// <summary>0x0077A1F4: finishes the base construction (thiscall).</summary>
	void FinishBaseConstruct(uint instance);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x0062DF24: derives the mine's state words from the float at +0x70 (thiscall).</summary>
	void DeriveState(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterFieldEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x0050B510: spawns the effect <paramref name="effect"/> at a position vector (cdecl).</summary>
	void SpawnEffect(uint position, int effect);
}

/// <summary>
/// The three mine field objects (bm_o_mine.bml, vtables <c>0x00B2A820</c>, <c>0x00B2AA20</c> and <c>0x00B2AC20</c>) built on
/// the mine base class: each takes its own pair of archive entries, clamped counts at +0x84..+0x8C and a scaled value at +0x360.
/// </summary>
public static class BmMineObjects
{
	/// <summary>The vtable of the first mine.</summary>
	public const uint FirstVtable = 0x00B2A820;

	/// <summary>The vtable of the second mine.</summary>
	public const uint SecondVtable = 0x00B2AA20;

	/// <summary>The vtable of the third mine.</summary>
	public const uint ThirdVtable = 0x00B2AC20;

	/// <summary>The global holding the parent task the factories pass to the constructors.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EF98;

	/// <summary>The global holding the rank the scaled value at +0x360 depends on.</summary>
	public const uint RankGlobal = 0x00A9CD68;

	/// <summary>The collider template table of all three mines.</summary>
	public const uint ColliderTable = 0x009C6068;

	/// <summary>The size of a mine object.</summary>
	public const int ObjectSize = 0x384;

	private const uint PositionOffset = 0x38;
	private const uint ScaleOffset = 0x68;

	/// <summary>The constants that tell the three constructors apart.</summary>
	private readonly record struct Variant(
		uint Vtable, uint TypeName, uint FirstEntry, uint SecondEntry, int Cap, int Floor,
		uint Offset, uint Multiplier, uint CoordinateScale, uint XBias, uint YBias);

	private static readonly Variant First = new(FirstVtable, 0x009C6098, 4, 1, 5, 0, 0x00932D18, 0x00932D14, 0x00932D10, 0x00932D0C, 0x00932D08);
	private static readonly Variant Second = new(SecondVtable, 0x009C609C, 5, 0, 0x12, 0x0F, 0x00932D2C, 0x00932D28, 0x00932D24, 0x00932D20, 0x00932D1C);
	private static readonly Variant Third = new(ThirdVtable, 0x009C60A0, 6, 2, 8, 6, 0x00932D40, 0x00932D3C, 0x00932D38, 0x00932D34, 0x00932D30);

	/// <summary>The 0x006301E8 deleting destructor of the neighbouring object kind: runs its destructor body, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006301E8)]
	public static void DeletingDestroyNeighbourA(uint instance, uint flags, IBmMineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), host.DestroyNeighbourA, host);

	/// <summary>The 0x0063020C deleting destructor of the second neighbouring object kind: runs its destructor body, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063020C)]
	public static void DeletingDestroyNeighbourB(uint instance, uint flags, IBmMineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), host.DestroyNeighbourB, host);

	/// <summary>The 0x00630230 deleting destructor of the first mine.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630230)]
	public static void DeletingDestroyFirst(uint instance, uint flags, INativeMemory memory, IBmMineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyFirst(value, memory, host), host);

	/// <summary>The 0x00630254 destructor of the first mine: stores its vtable, leaves the field entity table, releases the colliders and runs the mine base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630254)]
	public static void DestroyFirst(uint instance, INativeMemory memory, IBmMineHost host) => Destroy(instance, FirstVtable, memory, host);

	/// <summary>The 0x006302BC factory of the first mine (cdecl): allocates the object and constructs it under the parent global; returns the object, or zero.</summary>
	/// <param name="argument">The spawn record handed to the constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x006302BC)]
	public static uint CreateFirst(uint argument, INativeMemory memory, IBmMineHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructFirst(instance, memory.ReadUInt32(ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>The 0x00630338 constructor of the first mine (thiscall, two arguments): see <see cref="Construct"/>; it takes the archive entries 4 and 1 and clamps +0x88 to 0..5.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn record handed to vtable slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00630338)]
	public static uint ConstructFirst(uint instance, uint parent, uint argument, INativeMemory memory, IBmMineHost host) =>
		Construct(instance, parent, argument, First, memory, host);

	/// <summary>The 0x00630574 deleting destructor of the second mine.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630574)]
	public static void DeletingDestroySecond(uint instance, uint flags, INativeMemory memory, IBmMineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroySecond(value, memory, host), host);

	/// <summary>The 0x00630598 destructor of the second mine: stores its vtable, leaves the field entity table, releases the colliders and runs the mine base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630598)]
	public static void DestroySecond(uint instance, INativeMemory memory, IBmMineHost host) => Destroy(instance, SecondVtable, memory, host);

	/// <summary>The 0x00630600 effect burst of the second mine: spawns effect 0x8E twice at the position at +0x300.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630600)]
	public static void SpawnEffectsSecond(uint instance, IBmMineHost host)
	{
		host.SpawnEffect(instance + 0x300, 0x8E);
		host.SpawnEffect(instance + 0x300, 0x8E);
	}

	/// <summary>The 0x00630624 factory of the second mine (cdecl): allocates the object and constructs it under the parent global; returns the object, or zero.</summary>
	/// <param name="argument">The spawn record handed to the constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00630624)]
	public static uint CreateSecond(uint argument, INativeMemory memory, IBmMineHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructSecond(instance, memory.ReadUInt32(ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>The 0x006306A0 constructor of the second mine (thiscall, two arguments): see <see cref="Construct"/>; it takes the archive entries 5 and 0 and clamps +0x88 to 15..18.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn record handed to vtable slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006306A0)]
	public static uint ConstructSecond(uint instance, uint parent, uint argument, INativeMemory memory, IBmMineHost host) =>
		Construct(instance, parent, argument, Second, memory, host);

	/// <summary>The 0x006308DC deleting destructor of the third mine.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006308DC)]
	public static void DeletingDestroyThird(uint instance, uint flags, INativeMemory memory, IBmMineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyThird(value, memory, host), host);

	/// <summary>The 0x00630900 destructor of the third mine: stores its vtable, leaves the field entity table, releases the colliders and runs the mine base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630900)]
	public static void DestroyThird(uint instance, INativeMemory memory, IBmMineHost host) => Destroy(instance, ThirdVtable, memory, host);

	/// <summary>The 0x00630968 effect burst of the third mine: spawns effect 0x8D twice at the position at +0x300.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630968)]
	public static void SpawnEffectsThird(uint instance, IBmMineHost host)
	{
		host.SpawnEffect(instance + 0x300, 0x8D);
		host.SpawnEffect(instance + 0x300, 0x8D);
	}

	/// <summary>The 0x0063098C factory of the third mine (cdecl): allocates the object and constructs it under the parent global; returns the object, or zero.</summary>
	/// <param name="argument">The spawn record handed to the constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x0063098C)]
	public static uint CreateThird(uint argument, INativeMemory memory, IBmMineHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructThird(instance, memory.ReadUInt32(ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>The 0x00630A08 constructor of the third mine (thiscall, two arguments): see <see cref="Construct"/>; it takes the archive entries 6 and 2 and clamps +0x88 to 6..8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn record handed to vtable slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00630A08)]
	public static uint ConstructThird(uint instance, uint parent, uint argument, INativeMemory memory, IBmMineHost host) =>
		Construct(instance, parent, argument, Third, memory, host);

	private static void Destroy(uint instance, uint vtable, INativeMemory memory, IBmMineHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyMineBase(instance);
	}

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteFloat(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>
	/// The shared constructor: runs the mine base constructor, stores the vtable and type name, hands the spawn record to vtable
	/// slot 5, copies the position to +0x2A4, +0x298 and +0x44, takes two archive entries, clamps the counts at +0x84, +0x88 and +0x8C,
	/// derives the scaled value at +0x360 and the coordinates at +0x354 and +0x358, then sets up the colliders and registers the object.
	/// </summary>
	private static uint Construct(uint instance, uint parent, uint argument, Variant variant, INativeMemory memory, IBmMineHost host)
	{
		host.ConstructMineBase(instance, parent);
		memory.WriteUInt32(instance, variant.Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(variant.TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(variant.Vtable + 0x14), argument);
		for (uint part = 0; part < 12; part += 4)
		{
			memory.WriteUInt32(instance + 0x2A4 + part, memory.ReadUInt32(instance + PositionOffset + part));
			memory.WriteUInt32(instance + 0x298 + part, memory.ReadUInt32(instance + 0x2A4 + part));
			memory.WriteUInt32(instance + 0x44 + part, memory.ReadUInt32(instance + 0x298 + part));
		}
		host.FinishBaseConstruct(instance);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), variant.FirstEntry));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), variant.FirstEntry));
		memory.WriteUInt32(instance + 0x37C, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), variant.SecondEntry));
		memory.WriteUInt32(instance + 0x380, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), variant.SecondEntry));
		memory.WriteUInt16(instance + 0x32E, 0);
		int first = unchecked((int)memory.ReadUInt32(instance + 0x84));
		int second = unchecked((int)memory.ReadUInt32(instance + 0x88));
		int third = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		if (!(first > 0))
			first = 0;
		memory.WriteUInt32(instance + 0x84, unchecked((uint)first));
		if (second >= variant.Cap)
			second = variant.Cap;
		if (!(second > variant.Floor))
			second = variant.Floor;
		memory.WriteUInt32(instance + 0x88, unchecked((uint)second));
		if (!(third > 0))
			third = 0;
		memory.WriteUInt32(instance + 0x8C, unchecked((uint)third));
		int rank = unchecked((int)memory.ReadUInt32(RankGlobal));
		double scaled = ((double)ReadFloat(memory, variant.Offset) + rank + rank) * first;
		if (rank == 3)
			scaled *= ReadFloat(memory, variant.Multiplier);
		WriteFloat(memory, instance + 0x360, (float)scaled);
		double x = ReadFloat(memory, instance + ScaleOffset);
		double y = ReadFloat(memory, instance + ScaleOffset + 4);
		double coordinateScale = ReadFloat(memory, variant.CoordinateScale);
		WriteFloat(memory, instance + 0x354, (float)(x * coordinateScale + ReadFloat(memory, variant.XBias)));
		WriteFloat(memory, instance + 0x358, (float)(y * coordinateScale + ReadFloat(memory, variant.YBias)));
		memory.WriteUInt32(instance + 0x35C, unchecked((uint)second));
		host.DeriveState(instance);
		memory.WriteUInt16(instance + 0x364, 0xFFFF);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x60000000);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterFieldEntity(instance);
		return instance;
	}
}
