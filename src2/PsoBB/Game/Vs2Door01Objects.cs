using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the <c>fs_obj_o_vs2door01l</c> map object (vtable <c>0x00B280A0</c>), a sliding door built on the
/// field door base (constructor <c>0x00619DF0</c>, destructor <c>0x00619B10</c>).
/// </summary>
public interface IVs2Door01Host
{
	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x00619B10: the field door base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyDoorBase(uint instance);

	/// <summary>0x00619DF0: the field door base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor argument.</param>
	void ConstructDoorBase(uint instance, uint argument);

	/// <summary>0x007BA33C: vtable slot 5, copies the spawn record into the object (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x0061C84C: vtable slot 0x44, the construction tail (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void FinishConstruction(uint instance);

	/// <summary>0x006134C8: whether a player or NPC is within a squared range of the object (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="rangeSquared">The squared range.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x007B52C4: sets <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="offset">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x007BA468: vtable slot 9, whether the object may be drawn (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The dword at +0xC0.</param>
	/// <param name="second">The dword at +0xC4.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x00613244: whether the object is in view with at least <paramref name="margin"/> radius (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="margin">The minimum radius.</param>
	/// <returns>Non-zero when the object is in view.</returns>
	int IsInView(uint instance, float margin);

	/// <summary>0x00835068: starts a map mesh draw.</summary>
	void BeginMeshDraw();

	/// <summary>0x00835078: ends a map mesh draw.</summary>
	void EndMeshDraw();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The native address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x00830B74: translates a matrix by three components (matrix in <c>ecx</c>, three stack arguments, ret 0xC).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="x">The X offset.</param>
	/// <param name="y">The Y offset.</param>
	/// <param name="z">The Z offset.</param>
	void TranslateComponents(uint matrix, float x, float y, float z);

	/// <summary>0x00835120: draws a map mesh (mesh in <c>ecx</c>).</summary>
	/// <param name="mesh">The mesh.</param>
	void DrawMesh(uint mesh);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint Allocate(int size);

	/// <summary>0x00857E98: releases an allocation made by <see cref="Allocate"/> (cdecl).</summary>
	/// <param name="block">The allocation.</param>
	void FreeMemory(uint block);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4);

	/// <summary>0x005B90D0: prepares a freshly loaded model archive (thiscall).</summary>
	/// <param name="archive">The archive.</param>
	void PrepareArchive(uint archive);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The native address of the name.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	/// <param name="textures">The texture list.</param>
	void FreeTextureList(uint textures);
}

/// <summary>
/// The <c>fs_obj_o_vs2door01l</c> map object (vtable <c>0x00B280A0</c>, archive global <c>0x00A8ECB0</c>, texture record global
/// <c>0x00A8ECAC</c>): a field door whose slide position (+0xD4) runs 0 to 19 and whose panels are drawn offset by it. It reuses the
/// field door base state at +0xAC (0 closed, 1 opening, 2 open, 3 closing) and flags at +0xD0.
/// </summary>
public static class Vs2Door01Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B280A0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8ECB0;

	/// <summary>The global holding the texture record (the texture list at +0, a file record value at +4).</summary>
	public const uint TextureRecordGlobal = 0x00A8ECAC;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C55B8;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C55BC;

	/// <summary>The BML descriptor of the archive (<c>fs_obj_o_vs2door01l.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C55A8;

	/// <summary>The address of the texture archive name (<c>fs_obj_o_vs2door01lr.gvm</c>).</summary>
	public const uint TextureArchiveName = 0x00931604;

	/// <summary>The size of the model archive.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset of the texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position record.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the angle dword.</summary>
	public const int AngleOffset = 0x60;

	/// <summary>The offset of the state.</summary>
	public const int StateOffset = 0xAC;

	/// <summary>The offset of the float slide limit.</summary>
	public const int SlideLimitOffset = 0xB4;

	/// <summary>The offset of the float slide speed.</summary>
	public const int SlideSpeedOffset = 0xB8;

	/// <summary>The offset of the first draw-check dword (the second follows).</summary>
	public const int DrawCheckOffset = 0xC0;

	/// <summary>The offset of the flags; bit 0 is the latch that selects the second texture list.</summary>
	public const int FlagsOffset = 0xD0;

	/// <summary>The offset of the float slide position.</summary>
	public const int SlideOffset = 0xD4;

	/// <summary>The sound played when the door starts to open or close.</summary>
	public const int SlideSound = 0x558;

	/// <summary>The squared range within which a player opens the door.</summary>
	public static readonly float OpenRangeSquared = BitConverter.UInt32BitsToSingle(0x45992000);

	/// <summary>The squared range within which a player holds the door open.</summary>
	public static readonly float HoldRangeSquared = BitConverter.UInt32BitsToSingle(0x461C4000);

	private static readonly float SlideEnd = BitConverter.UInt32BitsToSingle(0x41980000);

	/// <summary>The 0x006228C8 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006228C8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x006228EC destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and runs the field door base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006228EC)]
	public static void Destroy(uint instance, INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyDoorBase(instance);
	}

	/// <summary>
	/// The 0x00622954 closed state (vtable slot 13): a latched door with a player within <see cref="OpenRangeSquared"/> starts opening
	/// (state 1), sets flag 8 of collider 0 and plays <see cref="SlideSound"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622954)]
	public static void StepClosed(uint instance, INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
		{
			return;
		}
		if (host.IsPlayerNear(instance, OpenRangeSquared) == 0)
		{
			return;
		}
		memory.WriteUInt32(instance + StateOffset, 1);
		host.SetColliderFlags(instance, 0, 8);
		host.PlaySound(SlideSound, instance + PositionOffset, 0, 0);
	}

	/// <summary>
	/// The 0x006229A0 opening state (vtable slot 14): adds the speed to the slide position; at 19 or more the slide is 19 and the door
	/// is open (state 2).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006229A0)]
	public static void StepOpening(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double next = (double)ReadSingle(memory, instance + SlideOffset) + ReadSingle(memory, instance + SlideSpeedOffset);
		if (next >= SlideEnd)
		{
			memory.WriteUInt32(instance + StateOffset, 2);
			memory.WriteUInt32(instance + SlideOffset, 0x41980000);
		}
		else
		{
			WriteSingle(memory, instance + SlideOffset, (float)next);
		}
	}

	/// <summary>
	/// The 0x006229D8 open state (vtable slot 15): an unlatched door, or one with no player within <see cref="HoldRangeSquared"/>,
	/// starts closing (state 3), clears flag 8 of collider 0 and plays <see cref="SlideSound"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006229D8)]
	public static void StepOpen(uint instance, INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0 && host.IsPlayerNear(instance, HoldRangeSquared) != 0)
		{
			return;
		}
		memory.WriteUInt32(instance + StateOffset, 3);
		host.ClearColliderFlags(instance, 0, 8);
		host.PlaySound(SlideSound, instance + PositionOffset, 0, 0);
	}

	/// <summary>The 0x00622A24 closing state (vtable slot 16): subtracts the speed from the slide position; at 0 or below the slide is 0 and the door is closed (state 0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00622A24)]
	public static void StepClosing(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double next = (double)ReadSingle(memory, instance + SlideOffset) - ReadSingle(memory, instance + SlideSpeedOffset);
		if (next > 0.0)
		{
			WriteSingle(memory, instance + SlideOffset, (float)next);
		}
		else
		{
			memory.WriteUInt32(instance + StateOffset, 0);
			memory.WriteUInt32(instance + SlideOffset, 0);
		}
	}

	/// <summary>
	/// The 0x00622A58 draw (vtable slot 2): when the draw check passes and the door is in view or not closed, draws six meshes of the
	/// model tree in a map mesh draw, each translated along the first axis by the slide position (the first, fifth and sixth
	/// negated).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622A58)]
	public static void Draw(uint instance, INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, memory.ReadUInt32(instance + DrawCheckOffset), memory.ReadUInt32(instance + DrawCheckOffset + 4)) == 0)
		{
			return;
		}
		if (host.IsInView(instance, 30.0f) == 0 && memory.ReadUInt32(instance + StateOffset) == 0)
		{
			return;
		}
		host.BeginMeshDraw();
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		uint textureIndex = (memory.ReadUInt32(instance + FlagsOffset) & 1) != 0 ? 1u : 0u;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(TextureRecordGlobal) + textureIndex * 4));
		uint node = memory.ReadUInt32(instance + ModelOffset);
		host.TranslateMatrix(node + 8);
		host.PushMatrix();
		host.TranslateComponents(0, -ReadSingle(memory, instance + SlideOffset), 0.0f, 0.0f);
		host.DrawMesh(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		node = memory.ReadUInt32(node + 0x2C);
		DrawPanel(instance, node, false, memory, host);
		host.DisableRenderState();
		node = memory.ReadUInt32(node + 0x2C);
		DrawPanel(instance, node, false, memory, host);
		node = memory.ReadUInt32(node + 0x30);
		DrawPanel(instance, node, false, memory, host);
		node = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(instance + ModelOffset) + 0x2C) + 0x30);
		DrawPanel(instance, node, true, memory, host);
		node = memory.ReadUInt32(node + 0x30);
		DrawPanel(instance, node, true, memory, host);
		host.RestoreRenderState();
		host.PopMatrix();
		host.EndMeshDraw();
	}

	/// <summary>The 0x00622C4C release: frees the texture record and deletes the model archive, clearing their globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622C4C)]
	public static void ReleaseResources(INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint record = memory.ReadUInt32(TextureRecordGlobal);
		if (record != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(record));
			record = memory.ReadUInt32(TextureRecordGlobal);
			if (record != 0)
			{
				host.FreeMemory(record);
				memory.WriteUInt32(TextureRecordGlobal, 0);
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
	/// The 0x00622D14 constructor (thiscall, two arguments, ret 8): runs the field door base constructor, stores <see cref="Vtable"/>,
	/// applies the spawn record, takes the model and textures from the archive and texture record and sets slide limit 30 and speed
	/// 0x3F222222, then initializes the colliders and runs the construction tail (vtable slot 0x44). The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument passed to the field door base constructor.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00622D14)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructDoorBase(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.ApplySpawn(instance, spawn);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint textures = memory.ReadUInt32(TextureRecordGlobal);
		memory.WriteUInt32(instance + ModelOffset, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		memory.WriteUInt32(instance + SlideLimitOffset, 0x41F00000);
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(textures + 4));
		memory.WriteUInt32(instance + SlideSpeedOffset, 0x3F222222);
		memory.WriteUInt32(instance + SlideOffset, 0);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		host.FinishConstruction(instance);
		return instance;
	}

	/// <summary>
	/// The 0x00622DF0 loader: allocates and constructs the model archive, publishes it in <see cref="ArchiveGlobal"/> and prepares it
	/// when there is one, then allocates the texture record (the archive's file record value at +4, the texture list of
	/// <see cref="TextureArchiveName"/> at +0) and publishes it in <see cref="TextureRecordGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622DF0)]
	public static void LoadResources(INativeMemory memory, IVs2Door01Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
		{
			host.PrepareArchive(archive);
		}
		uint record = host.Allocate(8);
		uint value = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(ArchiveGlobal) + 0x42C) + 0xC);
		memory.WriteUInt32(TextureRecordGlobal, record);
		memory.WriteUInt32(record + 4, value);
		uint list = host.LoadTextureArchive(TextureArchiveName);
		memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal), list);
	}

	private static void DrawPanel(uint instance, uint node, bool negate, INativeMemory memory, IVs2Door01Host host)
	{
		host.PushMatrix();
		host.TranslateMatrix(node + 8);
		float slide = ReadSingle(memory, instance + SlideOffset);
		host.TranslateComponents(0, negate ? -slide : slide, 0.0f, 0.0f);
		host.DrawMesh(memory.ReadUInt32(node + 4));
		host.PopMatrix();
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
