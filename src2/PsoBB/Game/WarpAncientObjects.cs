using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the warp ancient field objects (<c>bm_o_warp_ancient.bml</c>): field entities on the base constructor
/// <c>0x007B4B48</c>, the model archive loader, and the party name list window.
/// </summary>
public interface IWarpAncientHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads the texture list named by the string at <paramref name="name"/> (cdecl).</summary>
	uint LoadTextureList(uint name);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x006420A0: the constructor of the burst object the factory at 0x00642028 builds (thiscall, one argument, ret 4).</summary>
	void ConstructBurst(uint instance, uint spawn);

	/// <summary>0x007127B0: releases a window (thiscall).</summary>
	void ReleaseWindow(uint window);

	/// <summary>0x0073EC50: looks up a text by id (cdecl).</summary>
	uint LookupText(uint id);

	/// <summary>0x00714B7C: creates a window from a text, a layout record and a value (cdecl, three arguments); zero on failure.</summary>
	uint CreateWindow(uint text, uint layout, uint value);

	/// <summary>0x0068D5A8: the player object in slot <paramref name="slot"/>, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x006936B4: the name string of a player (thiscall).</summary>
	uint GetPlayerName(uint player);

	/// <summary>0x00857DEC: copies at most <paramref name="count"/> wide characters, up to and including the terminator (cdecl, three arguments).</summary>
	void CopyWideString(uint destination, uint source, int count);

	/// <summary>0x00714D34: hands a name buffer and its slot index to a window (thiscall, two arguments, ret 8).</summary>
	void SetWindowName(uint window, uint buffer, int slot);

	/// <summary>0x0086B688: fills <paramref name="size"/> bytes at <paramref name="destination"/> with <paramref name="value"/> (cdecl, three arguments).</summary>
	void FillMemory(uint destination, int value, int size);

	/// <summary>0x00691F70: counts the occupied party slots (cdecl).</summary>
	uint CountPartySlots();

	/// <summary>0x004F7C84: the pause check (cdecl); the object does not step when it returns 1.</summary>
	int IsPaused();

	/// <summary>0x008113BC: raises the update flag on the object's entity record (cdecl).</summary>
	void FlagEntityRecord(uint instance);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x0050B510: spawns the effect <paramref name="effect"/> at a position vector (cdecl).</summary>
	void SpawnEffect(uint position, int effect);

	/// <summary>0x0082D990: makes the matrix in <c>ecx</c> the head of the matrix stack.</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms a vector by a matrix (matrix in <c>ecx</c>, source in <c>edx</c>, destination on the stack).</summary>
	void TransformVector(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082EBAC: adds the vector at <c>edx</c> to the vector at <c>ecx</c>, in place.</summary>
	void AddVector(Span<uint> vector, ReadOnlySpan<uint> other);

	/// <summary>0x006441F4: constructs an effect object with its 19 parameter dwords (thiscall, two arguments, ret 8).</summary>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters);
}

/// <summary>The warp ancient model archive and the constants the effect code shares.</summary>
public static class WarpAncientModel
{
	/// <summary>The global holding the parent task passed to the field entity constructor and the effects.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The loader record the model archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C6D84;

	/// <summary>The name of the texture list the loader reads.</summary>
	public const uint TextureListName = 0x00934AD0;

	/// <summary>The global receiving the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F2B8;

	/// <summary>The global receiving the texture list.</summary>
	public const uint TextureListGlobal = 0x00A8F2B4;

	/// <summary>The global holding the archive the part models and textures are taken from.</summary>
	public const uint PartArchiveGlobal = 0x00A8F2D8;

	/// <summary>The global holding the archive the burst effects are taken from.</summary>
	public const uint BurstArchiveGlobal = 0x00A8F2D4;

	/// <summary>The size of the model archive.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The 0x00640EF8 constant setup: stores 1.0, 8.0 and 1.5 in the three floats at 0x00A8F2A8.</summary>
	[Original(0x00640EF8)]
	public static void InitializeFirstConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A8F2A8, 0x3F800000);
		memory.WriteUInt32(0x00A8F2AC, 0x41000000);
		memory.WriteUInt32(0x00A8F2B0, 0x3FC00000);
	}

	/// <summary>The 0x00641050 constant setup: stores 1.0, 8.0 and 1.5 in the three floats at 0x00A8F2C8.</summary>
	[Original(0x00641050)]
	public static void InitializeSecondConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A8F2C8, 0x3F800000);
		memory.WriteUInt32(0x00A8F2CC, 0x41000000);
		memory.WriteUInt32(0x00A8F2D0, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00640F18 loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/> and stores it in
	/// <see cref="ArchiveGlobal"/> (zero when the allocation failed), then loads the texture list and stores it in
	/// <see cref="TextureListGlobal"/>. Returns the texture list.
	/// </summary>
	[Original(0x00640F18)]
	public static uint Load(INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint textures = host.LoadTextureList(TextureListName);
		memory.WriteUInt32(TextureListGlobal, textures);
		return textures;
	}

	/// <summary>The 0x00641538 release: deletes the part archive and the burst archive (each when set) and clears their globals.</summary>
	[Original(0x00641538)]
	public static void ReleaseArchives(INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(PartArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(PartArchiveGlobal, 0);
		}
		archive = memory.ReadUInt32(BurstArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(BurstArchiveGlobal, 0);
		}
	}
}

/// <summary>
/// The party name list window object: a record holding the squared radius, a position, the party size and four 0x30-byte name slots,
/// shown through a window whose pointer sits at +0x24.
/// </summary>
public static class WarpAncientNameList
{
	/// <summary>The layout record the window is created from.</summary>
	public const uint WindowLayout = 0x009C6DA0;

	/// <summary>The global passed to the window creation as its value.</summary>
	public const uint WindowValueGlobal = 0x00A9C4F4;

	/// <summary>The id of the text the window is created from.</summary>
	public const uint WindowTextId = 0x5D;

	/// <summary>The offset of the window pointer.</summary>
	public const uint WindowOffset = 0x24;

	/// <summary>The offset of the first name slot.</summary>
	public const uint NamesOffset = 0x28;

	/// <summary>The size of a name slot.</summary>
	public const uint NameSlotSize = 0x30;

	/// <summary>The number of characters copied into a name slot.</summary>
	public const int NameLength = 0x17;

	/// <summary>The number of name slots.</summary>
	public const int SlotCount = 4;

	/// <summary>
	/// The 0x00640FB4 constructor (thiscall, two arguments, ret 8): stores the squared radius at +0, the position vector at +8, clears the window,
	/// the name slots and the counters, stores the party size at +4 and builds the window.
	/// </summary>
	[Original(0x00640FB4)]
	public static uint Construct(uint instance, uint position, float radius, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance + 8, memory.ReadUInt32(position));
		memory.WriteUInt32(instance + 0xC, memory.ReadUInt32(position + 4));
		uint third = memory.ReadUInt32(position + 8);
		memory.WriteUInt32(instance, BitConverter.SingleToUInt32Bits((float)((double)radius * radius)));
		memory.WriteUInt32(instance + WindowOffset, 0);
		memory.WriteUInt32(instance + 0x10, third);
		host.FillMemory(instance + NamesOffset, 0, 0xC0);
		memory.WriteUInt32(instance + 4, host.CountPartySlots());
		memory.WriteUInt32(instance + 0x14, 0);
		memory.WriteUInt32(instance + 0x18, 0);
		BuildWindow(instance, memory, host);
		memory.WriteUInt32(instance + 0x1C, 0);
		return instance;
	}

	/// <summary>The 0x00641014 release: clears bits 2 and 4 of the window's flag word at +8, releases the window and clears the pointer.</summary>
	[Original(0x00641014)]
	public static void Release(uint instance, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint window = memory.ReadUInt32(instance + WindowOffset);
		if (window == 0)
			return;
		memory.WriteUInt16(window + 8, (ushort)(memory.ReadUInt16(window + 8) & 0xFFFB));
		window = memory.ReadUInt32(instance + WindowOffset);
		memory.WriteUInt16(window + 8, (ushort)(memory.ReadUInt16(window + 8) & 0xFFEF));
		host.ReleaseWindow(memory.ReadUInt32(instance + WindowOffset));
		memory.WriteUInt32(instance + WindowOffset, 0);
	}

	/// <summary>
	/// The 0x00641070 window build: releases the old window, creates a new one from text <see cref="WindowTextId"/> and, when that succeeds, sets
	/// bits 6 and 7 of its word at +0x84 and copies the name of each of the four players (an empty name for an empty slot) into its slot and
	/// hands it to the window.
	/// </summary>
	[Original(0x00641070)]
	public static void BuildWindow(uint instance, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint old = memory.ReadUInt32(instance + WindowOffset);
		if (old != 0)
		{
			host.ReleaseWindow(old);
			memory.WriteUInt32(instance + WindowOffset, 0);
		}
		uint window = host.CreateWindow(host.LookupText(WindowTextId), WindowLayout, memory.ReadUInt32(WindowValueGlobal));
		memory.WriteUInt32(instance + WindowOffset, window);
		if (window == 0)
			return;
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x40));
		window = memory.ReadUInt32(instance + WindowOffset);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x80));
		for (int slot = 0; slot < SlotCount; slot++)
		{
			uint buffer = instance + NamesOffset + NameSlotSize * (uint)slot;
			uint player = host.GetPlayer((uint)slot);
			if (player != 0)
			{
				host.CopyWideString(buffer, host.GetPlayerName(player), NameLength);
				memory.WriteUInt16(instance + 0x56 + NameSlotSize * (uint)slot, 0);
			}
			else
			{
				memory.WriteUInt16(buffer, 0);
			}
			host.SetWindowName(memory.ReadUInt32(instance + WindowOffset), buffer, slot);
		}
	}
}

/// <summary>
/// The warp ancient field objects: the base class on vtable <c>0x00B2ED68</c>, five model classes (vtables <c>0x00B2ED98</c>,
/// <c>0x00B2EDC8</c>, <c>0x00B2EDF8</c>, <c>0x00B2EE28</c> and <c>0x00B2EE58</c>) with their constructors and factories, and the burst classes
/// (<c>0x00B2EE88</c>, <c>0x00B2EEB8</c>) whose step spawns nine effects when their switch flag is set.
/// </summary>
public static class WarpAncientObject
{
	/// <summary>The vtable of the base class, which every destructor ends with.</summary>
	public const uint BaseVtable = 0x00B2ED68;

	/// <summary>The size of a model object.</summary>
	public const int InstanceSize = 0xB4;

	/// <summary>The size of the burst object the factory at 0x00642028 allocates.</summary>
	public const int BurstInstanceSize = 0xBC;

	/// <summary>The size of an effect object.</summary>
	public const int EffectSize = 0x234;

	/// <summary>The matrix the effect offsets are turned in.</summary>
	public const uint EffectMatrix = 0x00A21740;

	private const uint BaseTypeGlobal = 0x009C6F5C;
	private const uint EffectOffsets = 0x00934CC0;
	private const uint EffectTemplate = 0x00934C60;
	private const int EffectOffsetCount = 9;
	private const int EffectParameterCount = 19;

	// ------------------------------------------------------------------------------------------------ destructors

	/// <summary>The 0x00641180 deleting destructor of the base class: runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x00641180)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00641218 destructor of the base class: stores <see cref="BaseVtable"/>, unregisters the entity, releases the colliders and runs the entity base destructor.</summary>
	[Original(0x00641218)]
	public static void Destroy(uint instance, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, BaseVtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	private static void DestroyVariant(uint instance, uint vtable, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, vtable);
		Destroy(instance, memory, host);
	}

	/// <summary>The 0x006411A4 deleting destructor of the class on vtable 0x00B2ED98.</summary>
	[Original(0x006411A4)]
	public static void DeletingDestroyB2ED98(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2ED98(value, memory, host), host);

	/// <summary>The 0x006411C8 destructor of the class on vtable 0x00B2ED98: stores the vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x006411C8)]
	public static void DestroyB2ED98(uint instance, INativeMemory memory, IWarpAncientHost host) =>
		DestroyVariant(instance, 0x00B2ED98, memory, host);

	/// <summary>The 0x00641280 deleting destructor of the class on vtable 0x00B2EDC8.</summary>
	[Original(0x00641280)]
	public static void DeletingDestroyB2EDC8(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2EDC8(value, memory, host), host);

	/// <summary>The 0x006412A4 destructor of the class on vtable 0x00B2EDC8: stores the vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x006412A4)]
	public static void DestroyB2EDC8(uint instance, INativeMemory memory, IWarpAncientHost host) =>
		DestroyVariant(instance, 0x00B2EDC8, memory, host);

	/// <summary>The 0x006412F4 deleting destructor of the class on vtable 0x00B2EDF8.</summary>
	[Original(0x006412F4)]
	public static void DeletingDestroyB2EDF8(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2EDF8(value, memory, host), host);

	/// <summary>The 0x00641318 destructor of the class on vtable 0x00B2EDF8: stores the vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x00641318)]
	public static void DestroyB2EDF8(uint instance, INativeMemory memory, IWarpAncientHost host) =>
		DestroyVariant(instance, 0x00B2EDF8, memory, host);

	/// <summary>The 0x00641368 deleting destructor of the class on vtable 0x00B2EE28.</summary>
	[Original(0x00641368)]
	public static void DeletingDestroyB2EE28(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2EE28(value, memory, host), host);

	/// <summary>The 0x0064138C destructor of the class on vtable 0x00B2EE28: stores the vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x0064138C)]
	public static void DestroyB2EE28(uint instance, INativeMemory memory, IWarpAncientHost host) =>
		DestroyVariant(instance, 0x00B2EE28, memory, host);

	/// <summary>The 0x006413DC deleting destructor of the class on vtable 0x00B2EE58.</summary>
	[Original(0x006413DC)]
	public static void DeletingDestroyB2EE58(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2EE58(value, memory, host), host);

	/// <summary>The 0x00641400 destructor of the class on vtable 0x00B2EE58: stores the vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x00641400)]
	public static void DestroyB2EE58(uint instance, INativeMemory memory, IWarpAncientHost host) =>
		DestroyVariant(instance, 0x00B2EE58, memory, host);

	/// <summary>The 0x00641450 deleting destructor of the burst class on vtable 0x00B2EE88.</summary>
	[Original(0x00641450)]
	public static void DeletingDestroyB2EE88(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2EE88(value, memory, host), host);

	/// <summary>The 0x006414E8 destructor of the burst class on vtable 0x00B2EE88: stores the vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x006414E8)]
	public static void DestroyB2EE88(uint instance, INativeMemory memory, IWarpAncientHost host) =>
		DestroyVariant(instance, 0x00B2EE88, memory, host);

	/// <summary>The 0x00641474 deleting destructor of the burst class on vtable 0x00B2EEB8.</summary>
	[Original(0x00641474)]
	public static void DeletingDestroyB2EEB8(uint instance, uint flags, INativeMemory memory, IWarpAncientHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2EEB8(value, memory, host), host);

	/// <summary>The 0x00641498 destructor of the burst class on vtable 0x00B2EEB8: stores the vtable, then runs <see cref="DestroyB2EE88"/>.</summary>
	[Original(0x00641498)]
	public static void DestroyB2EEB8(uint instance, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, 0x00B2EEB8);
		DestroyB2EE88(instance, memory, host);
	}

	// ------------------------------------------------------------------------------------------------ constructors

	/// <summary>
	/// The shared start of the constructors: runs the entity base constructor under the parent task, stores <see cref="BaseVtable"/> and its type
	/// word, takes the model and textures of archive entry <paramref name="index"/> and sets +0xAC to 400.0 and +0xB0 to 40.0.
	/// </summary>
	private static void ConstructBody(uint instance, int index, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, memory.ReadUInt32(WarpAncientModel.ParentTaskGlobal));
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseTypeGlobal));
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(WarpAncientModel.PartArchiveGlobal), index));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(WarpAncientModel.PartArchiveGlobal), index));
		memory.WriteUInt32(instance + 0xAC, 0x43C80000);
		memory.WriteUInt32(instance + 0xB0, 0x42200000);
	}

	/// <summary>
	/// The 0x00641C18 base constructor (thiscall, one argument, ret 4): the shared start with archive entry <paramref name="index"/>. Returns the object.
	/// </summary>
	[Original(0x00641C18)]
	public static uint Construct(uint instance, int index, INativeMemory memory, IWarpAncientHost host)
	{
		ConstructBody(instance, index, memory, host);
		return instance;
	}

	/// <summary>
	/// The constructor of the five model classes: the shared start, then the class vtable and type word, the spawn record handed to vtable slot 5
	/// and one collider set from <paramref name="table"/>, registered in the entity table.
	/// </summary>
	private static uint ConstructModel(uint instance, uint spawn, uint vtable, uint typeGlobal, int index, uint table, INativeMemory memory, IWarpAncientHost host)
	{
		ConstructBody(instance, index, memory, host);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x14), [spawn]);
		host.InitializeColliders(instance, table, 1);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>The 0x006415EC constructor (thiscall, one argument, ret 4) of the class on vtable 0x00B2ED98: archive entry 1.</summary>
	[Original(0x006415EC)]
	public static uint ConstructB2ED98(uint instance, uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		ConstructModel(instance, spawn, 0x00B2ED98, 0x009C6F60, 1, 0x009C6DEC, memory, host);

	/// <summary>The 0x00641740 constructor (thiscall, one argument, ret 4) of the class on vtable 0x00B2EDC8: archive entry 4.</summary>
	[Original(0x00641740)]
	public static uint ConstructB2EDC8(uint instance, uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		ConstructModel(instance, spawn, 0x00B2EDC8, 0x009C6F64, 4, 0x009C6E70, memory, host);

	/// <summary>The 0x00641894 constructor (thiscall, one argument, ret 4) of the class on vtable 0x00B2EDF8: archive entry 3.</summary>
	[Original(0x00641894)]
	public static uint ConstructB2EDF8(uint instance, uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		ConstructModel(instance, spawn, 0x00B2EDF8, 0x009C6F68, 3, 0x009C6E44, memory, host);

	/// <summary>The 0x006419E8 constructor (thiscall, one argument, ret 4) of the class on vtable 0x00B2EE28: archive entry 6.</summary>
	[Original(0x006419E8)]
	public static uint ConstructB2EE28(uint instance, uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		ConstructModel(instance, spawn, 0x00B2EE28, 0x009C6F6C, 6, 0x009C6EC8, memory, host);

	/// <summary>The 0x00641B3C constructor (thiscall, one argument, ret 4) of the class on vtable 0x00B2EE58: archive entry 5.</summary>
	[Original(0x00641B3C)]
	public static uint ConstructB2EE58(uint instance, uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		ConstructModel(instance, spawn, 0x00B2EE58, 0x009C6F70, 5, 0x009C6E9C, memory, host);

	// ------------------------------------------------------------------------------------------------ factories

	private static uint CreateObject(int size, Func<uint, uint> construct, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(size);
		if (instance == 0)
			return 0;
		construct(instance);
		return instance;
	}

	/// <summary>The 0x00641574 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2ED98"/> on it and returns it, or zero.</summary>
	[Original(0x00641574)]
	public static uint CreateB2ED98(uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		CreateObject(InstanceSize, i => ConstructB2ED98(i, spawn, memory, host), host);

	/// <summary>The 0x006416C8 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2EDC8"/> on it and returns it, or zero.</summary>
	[Original(0x006416C8)]
	public static uint CreateB2EDC8(uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		CreateObject(InstanceSize, i => ConstructB2EDC8(i, spawn, memory, host), host);

	/// <summary>The 0x0064181C factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2EDF8"/> on it and returns it, or zero.</summary>
	[Original(0x0064181C)]
	public static uint CreateB2EDF8(uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		CreateObject(InstanceSize, i => ConstructB2EDF8(i, spawn, memory, host), host);

	/// <summary>The 0x00641970 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2EE28"/> on it and returns it, or zero.</summary>
	[Original(0x00641970)]
	public static uint CreateB2EE28(uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		CreateObject(InstanceSize, i => ConstructB2EE28(i, spawn, memory, host), host);

	/// <summary>The 0x00641AC4 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2EE58"/> on it and returns it, or zero.</summary>
	[Original(0x00641AC4)]
	public static uint CreateB2EE58(uint spawn, INativeMemory memory, IWarpAncientHost host) =>
		CreateObject(InstanceSize, i => ConstructB2EE58(i, spawn, memory, host), host);

	/// <summary>The 0x00642028 factory (cdecl, one argument): allocates the burst object and runs the constructor at 0x006420A0 on it, or returns zero.</summary>
	[Original(0x00642028)]
	public static uint CreateBurst(uint spawn, IWarpAncientHost host) =>
		CreateObject(BurstInstanceSize, i => { host.ConstructBurst(i, spawn); return i; }, host);

	// ------------------------------------------------------------------------------------------------ burst step

	/// <summary>
	/// The 0x00641CC0 step (vtable slot 1 of the burst classes): while the game is not paused, a burst object that went off (+0xB4 = 1) raises its
	/// entity record flag and sets bit 0 of the word at +8; one whose switch flag (+0xB8, below 0x100) is set goes off: +0xB4 becomes 1, sound
	/// 0x44C plays at its position (+0x38), effects 0x45 and 0x46 spawn there and nine effect objects are built, each at the position plus an
	/// offset of the table turned by the heading at +0x60, with the model and textures of burst archive entry 0 to 8.
	/// </summary>
	[Original(0x00641CC0)]
	public static void Step(uint instance, INativeMemory memory, IWarpAncientHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPaused() == 1)
			return;
		uint state = memory.ReadUInt32(instance + 0xB4);
		if (state != 0)
		{
			if (state == 1)
			{
				host.FlagEntityRecord(instance);
				memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
				return;
			}
			memory.WriteUInt32(instance + 0xB4, 0);
		}
		int flag = unchecked((int)memory.ReadUInt32(instance + 0xB8));
		if (flag < 0 || flag >= 0x100)
			return;
		if ((byte)host.GetSwitchFlag((ushort)flag) != 1)
			return;
		memory.WriteUInt32(instance + 0xB4, 1);
		host.PlaySound(0x44C, instance + 0x38, 0, 0);
		host.SpawnEffect(instance + 0x38, 0x45);
		host.SpawnEffect(instance + 0x38, 0x46);
		SpawnEffects(instance, memory, host);
	}

	private static void SpawnEffects(uint instance, INativeMemory memory, IWarpAncientHost host)
	{
		Span<uint> offsets = stackalloc uint[EffectOffsetCount * 3];
		for (int k = 0; k < offsets.Length; k++)
			offsets[k] = memory.ReadUInt32(EffectOffsets + (uint)(k * 4));
		Span<uint> parameters = stackalloc uint[EffectParameterCount];
		for (int k = 0; k < parameters.Length; k++)
			parameters[k] = memory.ReadUInt32(EffectTemplate + (uint)(k * 4));
		parameters[3] = memory.ReadUInt32(instance + 0x38);
		parameters[4] = memory.ReadUInt32(instance + 0x3C);
		parameters[5] = memory.ReadUInt32(instance + 0x40);
		parameters[14] = parameters[4];
		Span<uint> vector = stackalloc uint[3];
		for (int index = 0; index < EffectOffsetCount; index++)
		{
			offsets.Slice(index * 3, 3).CopyTo(vector);
			host.LoadMatrix(EffectMatrix);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.TransformVector(0, vector, vector);
			host.PopMatrix();
			parameters[3] = memory.ReadUInt32(instance + 0x38);
			parameters[4] = memory.ReadUInt32(instance + 0x3C);
			parameters[5] = memory.ReadUInt32(instance + 0x40);
			host.AddVector(parameters.Slice(3, 3), vector);
			parameters[16] = host.GetArchiveModel(memory.ReadUInt32(WarpAncientModel.BurstArchiveGlobal), index);
			parameters[17] = host.GetArchiveTextures(memory.ReadUInt32(WarpAncientModel.BurstArchiveGlobal), index);
			uint effect = host.Allocate(EffectSize);
			if (effect != 0)
				host.ConstructEffect(effect, memory.ReadUInt32(WarpAncientModel.ParentTaskGlobal), parameters);
		}
	}
}
