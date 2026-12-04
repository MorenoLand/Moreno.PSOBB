using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of the box container field objects: their destructors, constructor, draw, hit and break code.</summary>
public interface IBoxContainerHost : IFadeFieldObjectHost
{
	/// <summary>0x0064DF84 (thiscall, two arguments, ret 8): the container base constructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first argument, the parent task.</param>
	/// <param name="spawn">The second argument, the spawn record.</param>
	void ConstructContainerBase(uint instance, uint parent, uint spawn);

	/// <summary>0x00652714 (thiscall, two arguments, ret 8): the constructor of the sibling box container class.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first argument, the parent task.</param>
	/// <param name="spawn">The second argument, the spawn record.</param>
	void ConstructSiblingContainer(uint instance, uint parent, uint spawn);

	/// <summary>0x007B9A88 (thiscall, two arguments, ret 8): initializes the collider set from a template table.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54 (thiscall): registers the object in the field entity table.</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x004066A8 (thiscall, one argument, ret 4): the model archive's deleting destructor.</summary>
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

	/// <summary>0x00829CC8 (thiscall): makes a texture list current.</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838 (thiscall): translates the matrix stack head by a vector.</summary>
	/// <param name="vector">The vector's address (<c>ecx</c>).</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, zero for the stack head.</param>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C (ecx 0, three stack arguments, ret 12): scales the matrix stack head by three float factors.</summary>
	/// <param name="x">The x factor's bits.</param>
	/// <param name="y">The y factor's bits.</param>
	/// <param name="z">The z factor's bits.</param>
	void ScaleMatrix(uint x, uint y, uint z);

	/// <summary>0x00831758 (thiscall): draws a model.</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void BeginOverlay();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void EndOverlay();

	/// <summary>The object's virtual at vtable +0x144 (thiscall, no arguments).</summary>
	/// <param name="instance">The object.</param>
	void CallSlot81(uint instance);

	/// <summary>0x005C9874 (cdecl, three arguments): applies a position record to the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="flag">The third argument.</param>
	void ApplyPosition(uint instance, uint position, int flag);

	/// <summary>0x007B52EC (thiscall, two arguments, ret 8): clears flag bits of a collider.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits to clear.</param>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x0064EB14 (thiscall, one argument, ret 4): starts the hit effect at the object's position (+0x38).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument.</param>
	void StartHitEffect(uint instance, uint argument);

	/// <summary>0x008113BC (cdecl, one argument): ors 8 into the word at +2 of the object linked at +0x80, when there is one.</summary>
	/// <param name="instance">The object.</param>
	void MarkLinkedObject(uint instance);

	/// <summary>0x0050B7A4 (cdecl, three arguments): starts effect <paramref name="kind"/> at the position vector at <paramref name="position"/>.</summary>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="kind">The effect kind.</param>
	/// <param name="scale">The third argument.</param>
	void SpawnEffect(uint position, int kind, int scale);

	/// <summary>0x006441F4 (thiscall, two arguments, ret 8): constructs a fragment object from a 0x4C-byte record under a parent task.</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The fragment record (19 dwords).</param>
	void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x0064DE10 (thiscall): plays the break sound of the object at its position (+0x38).</summary>
	/// <param name="instance">The object.</param>
	void PlayBreakSound(uint instance);
}

/// <summary>
/// The box container field objects (vtables <c>0x00B31700</c>, <c>0x00B31860</c> and <c>0x00B319C0</c>, 0x370 bytes, on the
/// <see cref="FadeFieldObjects"/> family): the destructors, constructor and factories, and for the two resource layouts (a
/// texture global beside the archive, or textures taken from the archive) the draw, break and release code, plus the hit
/// handlers.
/// </summary>
public static class BoxContainerObjects
{
	/// <summary>The vtable of the class the constructor <see cref="Construct"/> builds.</summary>
	public const uint FirstVtable = 0x00B31700;

	/// <summary>The vtable of the second class.</summary>
	public const uint SecondVtable = 0x00B31860;

	/// <summary>The vtable of the third class.</summary>
	public const uint ThirdVtable = 0x00B319C0;

	/// <summary>The vtable of the destructors' common base.</summary>
	public const uint BaseVtable = 0x00B25C20;

	/// <summary>The offset of the fade member.</summary>
	public const uint FadeOffset = 0x348;

	/// <summary>The size of a box container object.</summary>
	public const int Size = 0x370;

	/// <summary>The global holding the model archive of the layout with a texture global.</summary>
	public const uint ArchiveGlobal = 0x00A8F698;

	/// <summary>The global holding the texture list of the layout with a texture global.</summary>
	public const uint TexturesGlobal = 0x00A8F694;

	/// <summary>The global holding the model archive of the layout whose textures come from the archive.</summary>
	public const uint ArchiveTexturesArchiveGlobal = 0x00A8F6A0;

	/// <summary>The global holding the task list the objects and fragments are created under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The first fragment record template of the layout with a texture global.</summary>
	public const uint GlobalFirstTemplate = 0x00936E80;

	/// <summary>The second fragment record template of the layout with a texture global.</summary>
	public const uint GlobalSecondTemplate = 0x00936E20;

	/// <summary>The first fragment record template of the layout whose textures come from the archive.</summary>
	public const uint ArchiveFirstTemplate = 0x00936F40;

	/// <summary>The second fragment record template of the layout whose textures come from the archive.</summary>
	public const uint ArchiveSecondTemplate = 0x00936EE0;

	/// <summary>The size of a fragment record in dwords.</summary>
	public const int RecordWords = 19;

	/// <summary>The size of a fragment object.</summary>
	public const int FragmentSize = 0x234;

	/// <summary>The offset of the state word (1 once the container is broken).</summary>
	public const uint StateOffset = 0x32E;

	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the flags word whose bit 0 the hit sets.</summary>
	public const uint FlagsOffset = 8;

	/// <summary>The factor the draw scales the model by (the float bits of 0.85).</summary>
	public const uint DrawScaleBits = 0x3F59999A;

	/// <summary>The collider template table of the constructor.</summary>
	public const uint ColliderTable = 0x009C7938;

	/// <summary>The global stored at +4 by the constructor.</summary>
	public const uint TypeGlobal = 0x009C792C;

	/// <summary>The float added to the second position word copy by the constructor.</summary>
	public const uint LiftGlobal = 0x009C793C;

	/// <summary>
	/// The <c>0x00651B84</c> destructor of the class with <see cref="FirstVtable"/>: stores that vtable, unregisters the entity
	/// (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>), then stores <see cref="BaseVtable"/> and destroys the
	/// fade member and the field entity base.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651B84)]
	public static void DestroyFirst(uint instance, INativeMemory memory, IBoxContainerHost host) =>
		DestroyWithColliders(instance, FirstVtable, memory, host);

	/// <summary>The <c>0x00651B60</c> deleting destructor: runs <see cref="DestroyFirst"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651B60)]
	public static void DeletingDestroyFirst(uint instance, uint flags, INativeMemory memory, IBoxContainerHost host)
	{
		DestroyFirst(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>The <c>0x00651C30</c> destructor of the class with <see cref="SecondVtable"/>, shaped like <see cref="DestroyFirst"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651C30)]
	public static void DestroySecond(uint instance, INativeMemory memory, IBoxContainerHost host) =>
		DestroyWithColliders(instance, SecondVtable, memory, host);

	/// <summary>The <c>0x00651C0C</c> deleting destructor: runs <see cref="DestroySecond"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651C0C)]
	public static void DeletingDestroySecond(uint instance, uint flags, INativeMemory memory, IBoxContainerHost host)
	{
		DestroySecond(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>The <c>0x00651CDC</c> destructor of the class with <see cref="ThirdVtable"/>, shaped like <see cref="DestroyFirst"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651CDC)]
	public static void DestroyThird(uint instance, INativeMemory memory, IBoxContainerHost host) =>
		DestroyWithColliders(instance, ThirdVtable, memory, host);

	/// <summary>The <c>0x00651CB8</c> deleting destructor: runs <see cref="DestroyThird"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651CB8)]
	public static void DeletingDestroyThird(uint instance, uint flags, INativeMemory memory, IBoxContainerHost host)
	{
		DestroyThird(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>The <c>0x00651D64</c> release of the archive whose textures come from itself: runs its deleting destructor (flags 1) and clears the global; nothing happens without an archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651D64)]
	public static void ReleaseArchiveTexturesArchive(INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveTexturesArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveTexturesArchiveGlobal, 0);
		}
	}

	/// <summary>The <c>0x00652278</c> release of the archive with a texture global: runs its deleting destructor (flags 1) when there is one and clears both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00652278)]
	public static void ReleaseGlobalTexturesArchive(INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
		}
		memory.WriteUInt32(ArchiveGlobal, 0);
		memory.WriteUInt32(TexturesGlobal, 0);
	}

	/// <summary>
	/// The <c>0x00651D84</c> draw (layout with a texture global): when the archive exists and the state word (+0x32E, signed) is 0, binds the
	/// texture global and draws model 0, then, with the overlay render state off, model 3, at the position (+0x38) turned by the
	/// angle at +0x60 and scaled by 0.85.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651D84)]
	public static void DrawWithTextureGlobal(uint instance, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(ArchiveGlobal) == 0 || (short)memory.ReadUInt16(unchecked(instance + StateOffset)) != 0)
		{
			return;
		}
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + PositionOffset));
		host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
		host.ScaleMatrix(DrawScaleBits, DrawScaleBits, DrawScaleBits);
		host.DrawModel(host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 0));
		host.BeginOverlay();
		host.DrawModel(host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 3));
		host.EndOverlay();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00652298</c> draw (layout whose textures come from the archive): when the state word (+0x32E, signed) is 0, draws like
	/// <see cref="DrawWithTextureGlobal"/> with the texture list and the models of the archive, using zero for each when there is no archive.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00652298)]
	public static void DrawWithArchiveTextures(uint instance, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(unchecked(instance + StateOffset)) != 0)
		{
			return;
		}
		host.BindTextures(ArchiveTextures(memory, host, 0));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + PositionOffset));
		host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
		host.ScaleMatrix(DrawScaleBits, DrawScaleBits, DrawScaleBits);
		host.DrawModel(ArchiveModel(memory, host, 0));
		host.BeginOverlay();
		host.DrawModel(ArchiveModel(memory, host, 3));
		host.EndOverlay();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00651E0C</c> hit handler (vtable slot 4, thiscall, two arguments): when the record's first word (signed) is 1 it, for
	/// a non-zero <paramref name="flag"/>, runs the virtual at +0x144 and applies the position (<c>0x005C9874</c>); then clears bit 0 of
	/// collider 0's flags (<c>0x007B52EC</c>), marks the linked object (<c>0x008113BC</c>), sets bit 0 of the flags word (+8) and sets
	/// the state word (+0x32E) to 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The hit record's address.</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651E0C)]
	public static void HandleHitClearingCollider(uint instance, uint record, uint flag, INativeMemory memory, IBoxContainerHost host)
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
			host.ApplyPosition(instance, unchecked(instance + PositionOffset), 1);
		}
		host.ClearColliderFlags(instance, 0, 1);
		host.MarkLinkedObject(instance);
		memory.WriteUInt16(unchecked(instance + FlagsOffset), (ushort)(memory.ReadUInt16(unchecked(instance + FlagsOffset)) | 1));
		memory.WriteUInt16(unchecked(instance + StateOffset), 1);
	}

	/// <summary>
	/// The <c>0x00652344</c> hit handler (vtable slot 4, thiscall, two arguments): when the record's first word (signed) is 1 it, for a
	/// non-zero <paramref name="flag"/>, runs the virtual at +0x144 and starts the hit effect (<c>0x0064EB14</c>); then marks the linked
	/// object (<c>0x008113BC</c>), sets bit 0 of the flags word (+8) and sets the state word (+0x32E) to 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The hit record's address.</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00652344)]
	public static void HandleHitStartingEffect(uint instance, uint record, uint flag, INativeMemory memory, IBoxContainerHost host)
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
		host.MarkLinkedObject(instance);
		memory.WriteUInt16(unchecked(instance + FlagsOffset), (ushort)(memory.ReadUInt16(unchecked(instance + FlagsOffset)) | 1));
		memory.WriteUInt16(unchecked(instance + StateOffset), 1);
	}

	/// <summary>
	/// The <c>0x00651EA8</c> break (layout with a texture global): unless the state word (+0x32E, signed) is 1, builds two fragment records
	/// from the templates at <see cref="GlobalFirstTemplate"/> and <see cref="GlobalSecondTemplate"/>, gives each the object's position (the second
	/// word again at record +0x38), the model of archive entry 1 or 2 and the texture global, starts effects 0x45 and 0x46 at the
	/// position, constructs a fragment object for each record (skipped on a failed allocation) and plays the break sound.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00651EA8)]
	public static void BreakWithTextureGlobal(uint instance, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(unchecked(instance + StateOffset)) == 1)
		{
			return;
		}
		Span<uint> first = stackalloc uint[RecordWords];
		Span<uint> second = stackalloc uint[RecordWords];
		BuildRecord(instance, GlobalFirstTemplate, first, memory);
		first[16] = host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 1);
		first[17] = memory.ReadUInt32(TexturesGlobal);
		BuildRecord(instance, GlobalSecondTemplate, second, memory);
		second[16] = host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 2);
		second[17] = memory.ReadUInt32(TexturesGlobal);
		FinishBreak(instance, first, second, memory, host);
	}

	/// <summary>
	/// The <c>0x006523C4</c> break (layout whose textures come from the archive): like <see cref="BreakWithTextureGlobal"/> with the templates at
	/// <see cref="ArchiveFirstTemplate"/> and <see cref="ArchiveSecondTemplate"/> and the model and texture list of the archive (zero for each without an archive), and without the state check.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006523C4)]
	public static void BreakWithArchiveTextures(uint instance, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<uint> first = stackalloc uint[RecordWords];
		Span<uint> second = stackalloc uint[RecordWords];
		BuildRecord(instance, ArchiveFirstTemplate, first, memory);
		first[16] = ArchiveModel(memory, host, 1);
		first[17] = ArchiveTextures(memory, host, 0);
		BuildRecord(instance, ArchiveSecondTemplate, second, memory);
		second[16] = ArchiveModel(memory, host, 2);
		second[17] = ArchiveTextures(memory, host, 0);
		FinishBreak(instance, first, second, memory, host);
	}

	/// <summary>
	/// The <c>0x006521BC</c> constructor (ret 8): runs the container base constructor (<c>0x0064DF84</c>), stores
	/// <see cref="FirstVtable"/> and the type word (+4), initializes one collider, registers the entity, copies the position to +0x74 and
	/// +0x300 and adds the lift float to the copy's second word (+0x78).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument, the parent task.</param>
	/// <param name="spawn">The second argument, the spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006521BC)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructContainerBase(instance, parent, spawn);
		memory.WriteUInt32(instance, FirstVtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterEntity(instance);
		uint x = memory.ReadUInt32(unchecked(instance + 0x38));
		uint y = memory.ReadUInt32(unchecked(instance + 0x3C));
		uint z = memory.ReadUInt32(unchecked(instance + 0x40));
		memory.WriteUInt32(unchecked(instance + 0x74), x);
		memory.WriteUInt32(unchecked(instance + 0x78), y);
		memory.WriteUInt32(unchecked(instance + 0x7C), z);
		memory.WriteUInt32(unchecked(instance + 0x300), memory.ReadUInt32(unchecked(instance + 0x38)));
		memory.WriteUInt32(unchecked(instance + 0x304), memory.ReadUInt32(unchecked(instance + 0x3C)));
		memory.WriteUInt32(unchecked(instance + 0x308), memory.ReadUInt32(unchecked(instance + 0x40)));
		double lifted = (double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(unchecked(instance + 0x78)))
			+ BitConverter.UInt32BitsToSingle(memory.ReadUInt32(LiftGlobal));
		memory.WriteUInt32(unchecked(instance + 0x78), BitConverter.SingleToUInt32Bits((float)lifted));
		return instance;
	}

	/// <summary>The <c>0x00652140</c> factory (cdecl, one argument): allocates the object (0x370 bytes) and runs <see cref="Construct"/> with the parent task global and <paramref name="spawn"/>; <c>0</c> when the allocation fails.</summary>
	/// <param name="spawn">The spawn record's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or <c>0</c>.</returns>
	[Original(0x00652140)]
	public static uint Create(uint spawn, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
		{
			return 0;
		}
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>The <c>0x00652698</c> factory (cdecl, one argument) of the sibling class: allocates the object (0x370 bytes) and runs its constructor (<c>0x00652714</c>) with the parent task global and <paramref name="spawn"/>; <c>0</c> when the allocation fails.</summary>
	/// <param name="spawn">The spawn record's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or <c>0</c>.</returns>
	[Original(0x00652698)]
	public static uint CreateSibling(uint spawn, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
		{
			return 0;
		}
		host.ConstructSiblingContainer(instance, memory.ReadUInt32(ParentGlobal), spawn);
		return instance;
	}

	private static uint ArchiveModel(INativeMemory memory, IBoxContainerHost host, int index)
	{
		uint archive = memory.ReadUInt32(ArchiveTexturesArchiveGlobal);
		return archive != 0 ? host.GetLoaderModel(archive, index) : 0;
	}

	private static uint ArchiveTextures(INativeMemory memory, IBoxContainerHost host, int index)
	{
		uint archive = memory.ReadUInt32(ArchiveTexturesArchiveGlobal);
		return archive != 0 ? host.GetLoaderTextures(archive, index) : 0;
	}

	private static void BuildRecord(uint instance, uint template, Span<uint> record, INativeMemory memory)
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
	}

	private static void FinishBreak(uint instance, ReadOnlySpan<uint> first, ReadOnlySpan<uint> second, INativeMemory memory, IBoxContainerHost host)
	{
		host.SpawnEffect(unchecked(instance + PositionOffset), 0x45, 0x40);
		host.SpawnEffect(unchecked(instance + PositionOffset), 0x46, 0x40);
		SpawnFragment(first, memory, host);
		SpawnFragment(second, memory, host);
		host.PlayBreakSound(instance);
	}

	private static void SpawnFragment(ReadOnlySpan<uint> record, INativeMemory memory, IBoxContainerHost host)
	{
		uint fragment = host.Allocate(FragmentSize);
		if (fragment != 0)
		{
			host.ConstructFragment(fragment, memory.ReadUInt32(ParentGlobal), record);
		}
	}

	private static void DestroyWithColliders(uint instance, uint vtable, INativeMemory memory, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyFade(unchecked(instance + FadeOffset));
		host.DestroyFieldBase(instance);
	}

	private static void FreeIfRequested(uint instance, uint flags, IBoxContainerHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}
