using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the jungle grass object (<c>o_grass_jungle.gvm</c>), a field entity with a single model.</summary>
public interface IJungleGrassHost : INativeObjectHost
{
	/// <summary>0x007BA278: the field entity base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructEntity(uint instance, uint parent);

	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyEntity(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The value in <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, zero for the matrix stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x00831758: draws a model at the origin (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModelAtOrigin(uint model);

	/// <summary>0x00829DE0: releases a texture list (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void ReleaseTextureList(uint textures);

	/// <summary>0x0082E960: frees the memory of a texture list (cdecl).</summary>
	/// <param name="textures">The texture list.</param>
	void FreeTextureListMemory(uint textures);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The byte count.</param>
	/// <returns>The block, or zero.</returns>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="record">The file record.</param>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The native address of the archive name.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x006086E8: inserts a chunk model entry in the motion test table (cdecl, five arguments).</summary>
	/// <param name="id">The entry identifier.</param>
	/// <param name="model">The model.</param>
	/// <param name="textures">The texture list.</param>
	/// <param name="recordValue">The raw value stored at +0x10.</param>
	/// <param name="height">The raw float stored at +0x04.</param>
	void AddChunkModelEntry(uint id, uint model, uint textures, uint recordValue, uint height);
}

/// <summary>The jungle grass object (vtable <c>0x00B28BA0</c>): draws entry <see cref="IndexOffset"/> of one shared model archive.</summary>
public static class JungleGrassObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B28BA0;

	/// <summary>The global holding the texture list.</summary>
	public const uint TexturesGlobal = 0x00A8ED54;

	/// <summary>The global holding the model archive.</summary>
	public const uint ModelGlobal = 0x00A8ED58;

	/// <summary>The type word the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C5BBC;

	/// <summary>The archive record of the loader.</summary>
	public const uint ArchiveRecord = 0x009C5BAC;

	/// <summary>The name of the texture archive the loader reads.</summary>
	public const uint TextureArchiveName = 0x00931D48;

	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the yaw angle.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the spawn word whose sign picks the model entry.</summary>
	public const uint SpawnOffset = 0x84;

	/// <summary>The offset of the model archive entry the object draws (0 or 1).</summary>
	public const uint IndexOffset = 0x90;

	/// <summary>The vtable slot that applies the spawn record.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The vtable slot that checks the draw range.</summary>
	public const uint RangeSlot = 0x24;

	/// <summary>The model archive size.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The id of the motion test entry the loader adds.</summary>
	public const uint EntryId = 0x3F;

	/// <summary>The draw range the renderer passes to the draw check slot (400).</summary>
	public const uint DrawRange = 0x43C80000;

	/// <summary>The draw height the renderer passes to the draw check slot (20).</summary>
	public const uint DrawHeight = 0x41A00000;

	/// <summary>The value the loader stores in the entry record (12).</summary>
	public const uint EntryRecordValue = 0x41400000;

	/// <summary>The height the loader stores in the entry (-10).</summary>
	public const uint EntryHeight = 0xC1200000;

	/// <summary>The 0x0062688C deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062688C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IJungleGrassHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006268B0 destructor: stores <see cref="Vtable"/>, then runs the field entity base destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006268B0)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleGrassHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntity(instance);
	}

	/// <summary>
	/// The 0x00626900 renderer (vtable slot 2): when the draw range slot (+0x24) returns 1, draws the model of entry <see cref="IndexOffset"/>
	/// at the object's position and angle with the shared texture list.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626900)]
	public static void Render(uint instance, INativeMemory memory, IJungleGrassHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeSlot), [DrawRange, DrawHeight]) != 1)
			return;
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ModelGlobal), memory.ReadUInt32(instance + IndexOffset));
		host.DrawModelAtOrigin(model);
		host.PopMatrix();
	}

	/// <summary>The 0x00626960 release: releases and frees the texture list, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626960)]
	public static void Release(INativeMemory memory, IJungleGrassHost host)
	{
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextureList(textures);
			host.FreeTextureListMemory(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}
		uint archive = memory.ReadUInt32(ModelGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ModelGlobal, 0);
		}
	}

	/// <summary>
	/// The 0x00626A20 constructor (thiscall, two arguments): runs the field entity base constructor (0x007BA278), stores <see cref="Vtable"/>
	/// and the type word, applies the spawn record through vtable slot 5 and picks model entry 1 when the spawn word is positive, else 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00626A20)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, IJungleGrassHost host)
	{
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [record]);
		int spawn = unchecked((int)memory.ReadUInt32(instance + SpawnOffset));
		memory.WriteUInt32(instance + IndexOffset, spawn > 0 ? 1u : 0u);
		return instance;
	}

	/// <summary>
	/// The 0x00626AB4 loader: builds the model archive from <see cref="ArchiveRecord"/>, loads the texture archive and adds entry
	/// <see cref="EntryId"/> with model 0 and the texture list to the motion test table.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626AB4)]
	public static void Load(INativeMemory memory, IJungleGrassHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, ArchiveRecord);
		memory.WriteUInt32(ModelGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(TextureArchiveName));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ModelGlobal), 0);
		host.AddChunkModelEntry(EntryId, model, memory.ReadUInt32(TexturesGlobal), EntryRecordValue, EntryHeight);
	}
}
