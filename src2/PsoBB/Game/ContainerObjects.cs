using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of the container map objects' state, fragment and resource code.</summary>
public interface IContainerObjectHost : INativeObjectHost
{
	/// <summary>0x00800B5C (cdecl): releases a loaded texture list.</summary>
	/// <param name="textures">The texture list.</param>
	void ReleaseTextures(uint textures);

	/// <summary>0x00857E98 (cdecl): frees a heap block.</summary>
	/// <param name="block">The block.</param>
	void FreeMemory(uint block);

	/// <summary>0x004066A8 (thiscall, one argument): the model archive's deleting destructor.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x005B8610 (thiscall on the archive, one argument): the model of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetLoaderModel(uint archive, int index);

	/// <summary>0x005B8624 (thiscall on the archive, one argument): the texture list of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetLoaderTextures(uint archive, int index);

	/// <summary>0x006441F4 (thiscall, two arguments, ret 8): constructs a fragment object from a 0x4C-byte record under a parent task.</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The fragment record (19 dwords).</param>
	void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x0050B510 (cdecl, two arguments): spawns the effect <paramref name="kind"/> at a position.</summary>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="kind">The effect kind.</param>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x0064DE10 (thiscall): plays the break sound of the object at its position (+0x38).</summary>
	/// <param name="instance">The object.</param>
	void PlayBreakSound(uint instance);

	/// <summary>The object's virtual at vtable +0x5C (thiscall, ret 8, two arguments): returns a float in <c>st(0)</c> that the caller discards.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void CallSlot23(uint instance, int first, float second);

	/// <summary>The object's virtual at vtable +0x144 (thiscall, no arguments).</summary>
	/// <param name="instance">The object.</param>
	void CallSlot81(uint instance);

	/// <summary>0x0064EB14 (thiscall, one argument, ret 4): starts the hit effect at the object's position (+0x38).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument.</param>
	void StartHitEffect(uint instance, uint argument);

	/// <summary>0x008113BC (cdecl, one argument): ors 8 into the word at +2 of the object linked at +0x80, when there is one.</summary>
	/// <param name="instance">The object.</param>
	void MarkLinkedObject(uint instance);
}

/// <summary>
/// The container map objects (field objects on the <see cref="FadeFieldObjects"/> family): their shared fragment
/// textures and model archive, the state change on a hit and the break into two fragment objects.
/// </summary>
public static class ContainerObjects
{
	/// <summary>The global holding the three fragment texture lists (a heap block of three list pointers).</summary>
	public const uint TexturesGlobal = 0x00A8EB3C;

	/// <summary>The global holding the shared model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EB40;

	/// <summary>The global holding the type word of the variant that takes its fragment textures from <see cref="TexturesGlobal"/>.</summary>
	public const uint VariantTypeGlobal = 0x009C4B44;

	/// <summary>The global holding the float <see cref="CallSlot23AndGetConstant"/> returns.</summary>
	public const uint ConstantGlobal = 0x00930540;

	/// <summary>The global holding the task list the fragments are created under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The first fragment record template.</summary>
	public const uint FirstTemplate = 0x00930420;

	/// <summary>The second fragment record template.</summary>
	public const uint SecondTemplate = 0x009303C0;

	/// <summary>The size of a fragment record in dwords.</summary>
	public const int RecordWords = 19;

	/// <summary>The size of a fragment object.</summary>
	public const int FragmentSize = 0x234;

	/// <summary>The offset of the state word (1 once the container is broken).</summary>
	public const uint StateOffset = 0x32E;

	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the type word.</summary>
	public const uint TypeOffset = 4;

	/// <summary>The offset of the flags word whose bit 0 the hit sets.</summary>
	public const uint FlagsOffset = 8;

	/// <summary>The effect kind spawned first at the break.</summary>
	public const int FirstBreakEffect = 0x45;

	/// <summary>The effect kind spawned second at the break.</summary>
	public const int SecondBreakEffect = 0x46;

	/// <summary>
	/// The <c>0x0061780C</c> virtual (vtable slot 25, thiscall, ret 8, two ignored arguments): runs the object's virtual at
	/// +0x5C with <c>(0, 1.0f)</c>, discards its result and returns the float at <see cref="ConstantGlobal"/> in <c>st(0)</c>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant.</returns>
	[Original(0x0061780C)]
	public static float CallSlot23AndGetConstant(uint instance, INativeMemory memory, IContainerObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallSlot23(instance, 0, 1.0f);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ConstantGlobal));
	}

	/// <summary>
	/// The <c>0x00617824</c> resource release: with a texture block, releases its three texture lists (<c>0x00800B5C</c>),
	/// frees the block (<c>0x00857E98</c>) and clears it; with an archive, runs its deleting destructor
	/// (<c>0x004066A8</c> with flags 1) and clears it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617824)]
	public static void ReleaseResources(INativeMemory memory, IContainerObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(TexturesGlobal) != 0)
		{
			for (uint index = 0; index < 3; index++)
			{
				host.ReleaseTextures(memory.ReadUInt32(memory.ReadUInt32(TexturesGlobal) + 4 * index));
			}
			uint block = memory.ReadUInt32(TexturesGlobal);
			if (block != 0)
			{
				host.FreeMemory(block);
				memory.WriteUInt32(TexturesGlobal, 0);
			}
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The <c>0x0061788C</c> break: unless the state word (+0x32E, signed) is 1, builds two fragment records from the
	/// templates, gives each the object's position (+0x38, +0x3C, +0x40; the second word again at record +0x38), the model
	/// and texture list of archive entries 1 and 2 and, for the variant whose type word (+4) is
	/// <see cref="VariantTypeGlobal"/>'s, the texture lists +4 and +8 of <see cref="TexturesGlobal"/>, then allocates and
	/// constructs a fragment object for each record (<c>0x006441F4</c>, skipped on a failed allocation). It finally spawns
	/// effects 0x45 and 0x46 at the position and plays the break sound.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061788C)]
	public static void Break(uint instance, INativeMemory memory, IContainerObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(unchecked(instance + StateOffset)) == 1)
		{
			return;
		}
		Span<uint> first = stackalloc uint[RecordWords];
		Span<uint> second = stackalloc uint[RecordWords];
		BuildRecord(instance, FirstTemplate, 1, first, memory, host);
		BuildRecord(instance, SecondTemplate, 2, second, memory, host);
		if (memory.ReadUInt32(unchecked(instance + TypeOffset)) == memory.ReadUInt32(VariantTypeGlobal))
		{
			uint textures = memory.ReadUInt32(TexturesGlobal);
			first[17] = memory.ReadUInt32(unchecked(textures + 4));
			second[17] = memory.ReadUInt32(unchecked(textures + 8));
		}
		SpawnFragment(first, memory, host);
		SpawnFragment(second, memory, host);
		host.SpawnEffect(unchecked(instance + PositionOffset), FirstBreakEffect);
		host.SpawnEffect(unchecked(instance + PositionOffset), SecondBreakEffect);
		host.PlayBreakSound(instance);
	}

	private static void BuildRecord(uint instance, uint template, int entry, Span<uint> record, INativeMemory memory, IContainerObjectHost host)
	{
		for (int index = 0; index < RecordWords; index++)
		{
			record[index] = memory.ReadUInt32(template + 4u * (uint)index);
		}
		uint x = memory.ReadUInt32(unchecked(instance + PositionOffset));
		uint y = memory.ReadUInt32(unchecked(instance + PositionOffset + 4));
		uint z = memory.ReadUInt32(unchecked(instance + PositionOffset + 8));
		record[3] = x;
		record[4] = y;
		record[5] = z;
		record[14] = y;
		record[16] = host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), entry);
		record[17] = host.GetLoaderTextures(memory.ReadUInt32(ArchiveGlobal), entry);
	}

	private static void SpawnFragment(ReadOnlySpan<uint> record, INativeMemory memory, IContainerObjectHost host)
	{
		uint fragment = host.Allocate(FragmentSize);
		if (fragment != 0)
		{
			host.ConstructFragment(fragment, memory.ReadUInt32(TaskListGlobal), record);
		}
	}

	/// <summary>
	/// The <c>0x00617B50</c> hit handler (vtable slot 4, thiscall, two arguments): when the record's first word (signed) is
	/// 1 it, for a non-zero <paramref name="flag"/>, runs the virtual at +0x144 and starts the hit effect
	/// (<c>0x0064EB14</c>); then sets the state word (+0x32E) to 1, marks the linked object (<c>0x008113BC</c>) and sets bit 0
	/// of the flags word (+8).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The hit record's address.</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617B50)]
	public static void HandleHit(uint instance, uint record, uint flag, INativeMemory memory, IContainerObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(record) != 1)
		{
			return;
		}
		if (flag != 0)
		{
			host.CallSlot81(instance);
			host.StartHitEffect(instance, instance);
		}
		memory.WriteUInt16(unchecked(instance + StateOffset), 1);
		host.MarkLinkedObject(instance);
		memory.WriteUInt16(unchecked(instance + FlagsOffset), (ushort)(memory.ReadUInt16(unchecked(instance + FlagsOffset)) | 1));
	}
}
