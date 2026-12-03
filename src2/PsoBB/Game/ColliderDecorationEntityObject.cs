using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the collider decoration entity (vtable <c>0x00B34A00</c>).</summary>
public interface IColliderDecorationEntityHost : INativeObjectHost
{
	/// <summary>0x007B4B48: the field entity base constructor, given the task list (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructEntityBase(uint instance, uint taskList);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The collider count.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The native function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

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
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00831758: draws a whole model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawWholeModel(uint model);

	/// <summary>0x00829DE0: releases a texture list's textures (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void ReleaseTextures(uint textures);

	/// <summary>0x0082E960: frees a texture list (cdecl, one argument).</summary>
	/// <param name="textures">The texture list.</param>
	void FreeTextureList(uint textures);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);
}

/// <summary>
/// The collider decoration entity (vtable <see cref="Vtable"/>, 0xAC bytes): a field entity that registers one collider and draws the model at <see cref="ArchiveGlobal"/>
/// at its position, turned by the heading at +0x60, whenever its in-view test (vtable slot 9) accepts it.
/// </summary>
public static class ColliderDecorationEntityObject
{
	/// <summary>The vtable the constructor and destructor store.</summary>
	public const uint Vtable = 0x00B34A00;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0xAC;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The dword stored at +4 of the object.</summary>
	public const uint ClassTagGlobal = 0x009C93C4;

	/// <summary>The collider template table the constructor passes.</summary>
	public const uint ColliderTable = 0x009C93C8;

	/// <summary>The texture list the draw binds.</summary>
	public const uint TexturesGlobal = 0x00A8FC70;

	/// <summary>The model archive the draw takes model 0 from.</summary>
	public const uint ArchiveGlobal = 0x00A8FC74;

	/// <summary>The first tuning global the initializer at 0x00667714 sets.</summary>
	public const uint TuningGlobal = 0x00A8FC60;

	/// <summary>The vtable slot 9 offset (the in-view test, two float arguments).</summary>
	public const uint InViewSlotOffset = 0x24;

	/// <summary>The offset of the position record the draw translates to.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the heading.</summary>
	public const uint HeadingOffset = 0x60;

	/// <summary>The offset of the flag word the constructor sets bit 30 of.</summary>
	public const uint FlagWordOffset = 0x30;

	/// <summary>The <c>0x00667714</c> tuning initializer: stores 1.0, 8.0 and 1.5 (floats) at <see cref="TuningGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00667714)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>The <c>0x00667734</c> deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667734)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IColliderDecorationEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>The <c>0x00667758</c> destructor: stores <see cref="Vtable"/>, removes the object from the entity registry, releases its colliders and runs the field entity base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667758)]
	public static void Destroy(uint instance, INativeMemory memory, IColliderDecorationEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The <c>0x006677C0</c> draw (vtable slot 2): when the in-view test (vtable slot 9, called with 400.0 and 20.0) accepts the object and the texture list exists, binds the textures,
	/// translates to the position, turns by the heading and draws model 0 of the archive.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006677C0)]
	public static void Draw(uint instance, INativeMemory memory, IColliderDecorationEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + InViewSlotOffset);
		if (host.CallVirtual(instance, function, [0x43C80000, 0x41A00000]) == 0)
			return;
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures == 0)
			return;
		host.BindTextures(textures);
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + HeadingOffset));
		host.DrawWholeModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0066781C</c> resource release: frees the texture list at <see cref="TexturesGlobal"/> and clears the global when it is set, then deletes the archive at
	/// <see cref="ArchiveGlobal"/> (<c>0x004066A8</c> with 1) and clears the global when it is set.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066781C)]
	public static void ReleaseResources(INativeMemory memory, IColliderDecorationEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextures(textures);
			host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The <c>0x00667860</c> factory (cdecl, one argument; not listed in the function table): allocates <see cref="ObjectSize"/> bytes and, when that succeeds, runs
	/// <see cref="Construct"/> under the task list at <see cref="TaskListGlobal"/>.
	/// </summary>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00667860)]
	public static uint Create(uint setData, INativeMemory memory, IColliderDecorationEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(TaskListGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x006678DC</c> constructor (ret 8): runs the field entity base constructor, stores the vtable and class tag, copies the position, heading and the other set data fields,
	/// initializes one collider, sets bit 30 of the flag word and registers the entity.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006678DC)]
	public static uint Construct(uint instance, uint taskList, uint setData, INativeMemory memory, IColliderDecorationEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, taskList);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassTagGlobal));
		memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(setData + 0x0C));
		memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(setData + 0x10));
		memory.WriteUInt32(instance + 0x40, memory.ReadUInt32(setData + 0x14));
		memory.WriteUInt32(instance + 0x5C, memory.ReadUInt32(setData + 0x18));
		memory.WriteUInt32(instance + 0x60, memory.ReadUInt32(setData + 0x1C));
		memory.WriteUInt32(instance + 0x64, memory.ReadUInt32(setData + 0x20));
		memory.WriteUInt32(instance + 0x68, memory.ReadUInt32(setData + 0x24));
		memory.WriteUInt32(instance + 0x6C, memory.ReadUInt32(setData + 0x28));
		memory.WriteUInt32(instance + 0x70, memory.ReadUInt32(setData + 0x2C));
		host.InitializeColliders(instance, ColliderTable, 1);
		memory.WriteUInt32(instance + FlagWordOffset, memory.ReadUInt32(instance + FlagWordOffset) | 0x40000000);
		host.RegisterEntity(instance);
		return instance;
	}
}
