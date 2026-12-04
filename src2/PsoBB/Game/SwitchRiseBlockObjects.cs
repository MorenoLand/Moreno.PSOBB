using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the switch rise block objects (vtables <c>0x00B32CD0</c>, <c>0x00B32D00</c>, <c>0x00B32D30</c> and <c>0x00B32D60</c>) and of their archive loads and draw range check.</summary>
public interface ISwitchRiseBlockHost
{
	/// <summary>0x005CABA4: allocates an object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint Allocate(int size);

	/// <summary>0x005C2F74: frees an object (cdecl).</summary>
	/// <param name="pointer">The object.</param>
	void Free(uint pointer);

	/// <summary>0x008581C5: the C++ <c>operator new</c> (cdecl).</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateArchive(int size);

	/// <summary>0x005B7A84: constructs a model archive (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive object.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="name">The second argument, the archive descriptor.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	/// <param name="third">The fifth argument.</param>
	void ConstructArchive(uint archive, uint kind, uint name, uint first, uint second, uint third);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The constructor argument.</param>
	void ConstructAnimatedObject(uint instance, uint parent);

	/// <summary>0x0065B710: the destructor of the block base (vtable <c>0x00B32CD0</c>, thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyBlockBase(uint instance);

	/// <summary>0x007BA33C: applies the set data record to the object; the original calls it through the vtable slot 5 (<c>0x00B32CE4</c>; thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The set data record.</param>
	void ApplySetData(uint instance, uint record);

	/// <summary>0x00816EEC: whether the map switch flag <paramref name="flag"/> is set (cdecl, one argument; the result is <c>al</c>).</summary>
	/// <param name="flag">The flag index.</param>
	/// <returns>The result in <c>al</c>.</returns>
	uint IsSwitchFlagSet(uint flag);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="template">The template table.</param>
	/// <param name="count">The second argument.</param>
	void InitializeColliders(uint instance, uint template, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B52C4: sets the flags of collider <paramref name="index"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="index">The collider index.</param>
	/// <param name="flags">The second argument.</param>
	void EnableCollider(uint instance, uint index, uint flags);

	/// <summary>Runs the object's virtual <paramref name="function"/> (thiscall, <paramref name="arguments"/> on the stack).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0083046C: draws a model posed by a motion at a frame (cdecl, three arguments; the frame is a float).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame (float bits).</param>
	void DrawMotionModel(uint model, uint motion, uint frame);

	/// <summary>0x0078EA50: the squared planar distance between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	float SquaredDistance(uint first, uint second);

	/// <summary>0x00830AA0: transforms the point at <paramref name="point"/> by a matrix (matrix in <c>ecx</c>, point in <c>edx</c>, output pointer on the stack, ret 4).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="point">The point record.</param>
	/// <param name="result">Receives the three transformed floats.</param>
	void TransformPoint(uint matrix, uint point, Span<uint> result);

	/// <summary>0x0082F09C: projects a view space point to the screen (zero in <c>ecx</c>, point in <c>edx</c>, output pointer on the stack, ret 4).</summary>
	/// <param name="point">The three floats of the point.</param>
	/// <param name="result">Receives the two screen floats.</param>
	void ProjectPoint(ReadOnlySpan<uint> point, Span<uint> result);
}

/// <summary>
/// The switch rise blocks: a map object with colliders that stays low until its map switch flag (+0xC8) is set and then rises (+0x3C) toward
/// its rest height (+0xCC), enabling its colliders at the top. Three variants (vtables <c>0x00B32D00</c>, <c>0x00B32D30</c> and <c>0x00B32D60</c>)
/// share the base <c>0x00B32CD0</c>, the step, the draw and the draw range check.
/// </summary>
public static class SwitchRiseBlockObjects
{
	/// <summary>The vtable of the base.</summary>
	public const uint BaseVtable = 0x00B32CD0;

	/// <summary>The vtable of the first variant.</summary>
	public const uint FirstVtable = 0x00B32D00;

	/// <summary>The vtable of the second variant.</summary>
	public const uint SecondVtable = 0x00B32D30;

	/// <summary>The vtable of the third variant.</summary>
	public const uint ThirdVtable = 0x00B32D60;

	/// <summary>The archive of the first variant.</summary>
	public const uint FirstArchiveGlobal = 0x00A8F88C;

	/// <summary>The archive of the second variant.</summary>
	public const uint SecondArchiveGlobal = 0x00A8F888;

	/// <summary>The archive of the third variant.</summary>
	public const uint ThirdArchiveGlobal = 0x00A8F884;

	/// <summary>The task list the factories construct under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The descriptor stored at +4 by the base.</summary>
	public const uint BaseDescriptorGlobal = 0x009C80C0;

	/// <summary>The descriptor stored at +4 by the first variant.</summary>
	public const uint FirstDescriptorGlobal = 0x009C80C4;

	/// <summary>The descriptor stored at +4 by the second variant.</summary>
	public const uint SecondDescriptorGlobal = 0x009C80C8;

	/// <summary>The descriptor stored at +4 by the third variant.</summary>
	public const uint ThirdDescriptorGlobal = 0x009C80CC;

	/// <summary>The float the base lowers the block by while its switch flag is clear.</summary>
	public const uint LowerDistanceGlobal = 0x00938724;

	/// <summary>The depth limit of the draw range check (a float).</summary>
	public const uint DepthLimitGlobal = 0x00938730;

	/// <summary>The suppress global of the draw range check; while it is 1 the last result stays.</summary>
	public const uint SuppressGlobal = 0x00A16380;

	/// <summary>The pointer to the camera record whose +0x178 is the viewer position.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The first component of the camera side vector.</summary>
	public const uint SideXGlobal = 0x00A489E8;

	/// <summary>The second component of the camera side vector.</summary>
	public const uint SideYGlobal = 0x00A489EC;

	/// <summary>The third component of the camera side vector.</summary>
	public const uint SideZGlobal = 0x00A489F0;

	/// <summary>The signed word of the left screen margin.</summary>
	public const uint ScreenLeftGlobal = 0x00A48A4C;

	/// <summary>The signed word of the screen width.</summary>
	public const uint ScreenWidthGlobal = 0x009ACB68;

	/// <summary>The size of the variants' objects.</summary>
	public const int ObjectSize = 0xD4;

	/// <summary>The size of an archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset of the textures.</summary>
	public const uint TexturesOffset = 0x24;

	/// <summary>The offset of the collider flags.</summary>
	public const uint FlagsOffset = 0x30;

	/// <summary>The offset of the model.</summary>
	public const uint ModelOffset = 0x34;

	/// <summary>The offset of the position record (the height is +0x3C).</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the heading word.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the height the second and third variants start below their rest.</summary>
	public const uint DropOffset = 0x68;

	/// <summary>The offset of the rise step of the second and third variants.</summary>
	public const uint StepSourceOffset = 0x6C;

	/// <summary>The offset of the raw switch flag from the spawn data.</summary>
	public const uint RawFlagOffset = 0x84;

	/// <summary>The offset of the collider count.</summary>
	public const uint ColliderCountOffset = 0xA8;

	/// <summary>The offset of the state: 0 waits for the flag, 1 rises, 2 enables the colliders, 3 is done.</summary>
	public const uint StateOffset = 0xAC;

	/// <summary>The offset of the float frame of the motion model.</summary>
	public const uint FrameOffset = 0xB0;

	/// <summary>The offset of the motion.</summary>
	public const uint MotionOffset = 0xBC;

	/// <summary>The offset of the draw distance.</summary>
	public const uint DrawDistanceOffset = 0xC0;

	/// <summary>The offset of the draw radius.</summary>
	public const uint DrawRadiusOffset = 0xC4;

	/// <summary>The offset of the switch flag word.</summary>
	public const uint SwitchFlagOffset = 0xC8;

	/// <summary>The offset of the rest height.</summary>
	public const uint RestHeightOffset = 0xCC;

	/// <summary>The offset of the rise step.</summary>
	public const uint RiseStepOffset = 0xD0;

	/// <summary>The offset of the draw range check result word.</summary>
	public const uint InRangeOffset = 0x1E;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>
	/// The <c>0x0065BCA0</c> base constructor (ret 8): runs the animated map object constructor, stores <see cref="BaseVtable"/>, the descriptor, runs the
	/// set data virtual and takes the switch flag; a block whose flag is clear is lowered by <see cref="LowerDistanceGlobal"/> and waits (state 0),
	/// one whose flag is set starts in state 2.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065BCA0)]
	public static uint ConstructBase(uint instance, uint parent, uint record, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructAnimatedObject(instance, parent);
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseDescriptorGlobal));
		host.ApplySetData(instance, record);
		uint raw = memory.ReadUInt32(instance + RawFlagOffset);
		memory.WriteUInt32(instance + DrawDistanceOffset, 0x43C80000);
		memory.WriteUInt32(instance + SwitchFlagOffset, raw);
		memory.WriteUInt32(instance + DrawRadiusOffset, 0x42200000);
		if ((host.IsSwitchFlagSet(raw & 0xFFFF) & 0xFF) != 1)
		{
			double lowered = (double)Single(memory, instance + 0x3C) - Single(memory, LowerDistanceGlobal);
			uint height = memory.ReadUInt32(instance + 0x3C);
			memory.WriteUInt32(instance + 0x3C, BitConverter.SingleToUInt32Bits((float)lowered));
			memory.WriteUInt32(instance + StateOffset, 0);
			memory.WriteUInt32(instance + RestHeightOffset, height);
		}
		else
		{
			memory.WriteUInt32(instance + StateOffset, 2);
			memory.WriteUInt32(instance + RestHeightOffset, memory.ReadUInt32(instance + 0x3C));
		}

		memory.WriteUInt32(instance + RiseStepOffset, 0x3E19999A);
		return instance;
	}

	/// <summary>Stores the archive model and textures of entry 0, registers the colliders from <paramref name="template"/> and the entity.</summary>
	private static void FinishVariant(uint instance, uint archiveGlobal, uint template, uint count, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(archiveGlobal), 0));
		memory.WriteUInt32(instance + TexturesOffset, host.GetArchiveTextures(memory.ReadUInt32(archiveGlobal), 0));
		host.InitializeColliders(instance, template, count);
		memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 0x40000000);
		host.RegisterEntity(instance);
	}

	/// <summary>
	/// The <c>0x0065BBF8</c> constructor of the first variant (ret 8): runs <see cref="ConstructBase"/>, stores <see cref="FirstVtable"/> and takes
	/// its model and textures from the first archive.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065BBF8)]
	public static uint ConstructFirst(uint instance, uint parent, uint record, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ConstructBase(instance, parent, record, memory, host);
		memory.WriteUInt32(instance, FirstVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(FirstDescriptorGlobal));
		FinishVariant(instance, FirstArchiveGlobal, 0x009C80D0, 1, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0065BE28</c> constructor of the second variant (ret 8): runs <see cref="ConstructBase"/>, stores <see cref="SecondVtable"/>, lowers a block
	/// whose switch flag is clear by its drop (+0x68) once more, takes the rise step from +0x6C and its model and textures from the second archive.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065BE28)]
	public static uint ConstructSecond(uint instance, uint parent, uint record, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ConstructBase(instance, parent, record, memory, host);
		uint flag = memory.ReadUInt16(instance + SwitchFlagOffset);
		memory.WriteUInt32(instance, SecondVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(SecondDescriptorGlobal));
		LowerWhileClear(instance, flag, memory, host);
		memory.WriteUInt32(instance + RiseStepOffset, memory.ReadUInt32(instance + StepSourceOffset));
		FinishVariant(instance, SecondArchiveGlobal, 0x009C8020, 2, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0065BF94</c> constructor of the third variant (ret 8): like <see cref="ConstructSecond"/> with <see cref="ThirdVtable"/>, the draw radius
	/// 120.0 and the third archive.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065BF94)]
	public static uint ConstructThird(uint instance, uint parent, uint record, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ConstructBase(instance, parent, record, memory, host);
		uint flag = memory.ReadUInt16(instance + SwitchFlagOffset);
		memory.WriteUInt32(instance, ThirdVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ThirdDescriptorGlobal));
		LowerWhileClear(instance, flag, memory, host);
		memory.WriteUInt32(instance + DrawRadiusOffset, 0x42F00000);
		memory.WriteUInt32(instance + RiseStepOffset, memory.ReadUInt32(instance + StepSourceOffset));
		FinishVariant(instance, ThirdArchiveGlobal, 0x009C7FC0, 2, memory, host);
		return instance;
	}

	/// <summary>Lowers the block by its drop when the switch flag <paramref name="flag"/> is clear.</summary>
	private static void LowerWhileClear(uint instance, uint flag, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		if ((host.IsSwitchFlagSet(flag) & 0xFF) != 0)
		{
			return;
		}

		double lowered = (double)Single(memory, instance + 0x3C) - Single(memory, instance + DropOffset);
		memory.WriteUInt32(instance + 0x3C, BitConverter.SingleToUInt32Bits((float)lowered));
	}

	/// <summary>
	/// The <c>0x0065BB7C</c> factory of the first variant (cdecl, one argument; not in functions.tsv): allocates <see cref="ObjectSize"/> bytes and, when
	/// that succeeds, runs <see cref="ConstructFirst"/> with the task list at <see cref="TaskListGlobal"/> and the argument.
	/// </summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065BB7C)]
	public static uint CreateFirst(uint record, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		ConstructFirst(instance, memory.ReadUInt32(TaskListGlobal), record, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0065BDAC</c> factory of the second variant (cdecl, one argument; not in functions.tsv): allocates <see cref="ObjectSize"/> bytes and, when
	/// that succeeds, runs <see cref="ConstructSecond"/> with the task list at <see cref="TaskListGlobal"/> and the argument.
	/// </summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065BDAC)]
	public static uint CreateSecond(uint record, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		ConstructSecond(instance, memory.ReadUInt32(TaskListGlobal), record, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0065BF18</c> factory of the third variant (cdecl, one argument; not in functions.tsv): allocates <see cref="ObjectSize"/> bytes and, when
	/// that succeeds, runs <see cref="ConstructThird"/> with the task list at <see cref="TaskListGlobal"/> and the argument.
	/// </summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065BF18)]
	public static uint CreateThird(uint record, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		ConstructThird(instance, memory.ReadUInt32(TaskListGlobal), record, memory, host);
		return instance;
	}

	/// <summary>Stores <paramref name="vtable"/>, unregisters the entity, releases the colliders and runs the block base destructor.</summary>
	private static void DestroyVariant(uint instance, uint vtable, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyBlockBase(instance);
	}

	/// <summary>The <c>0x0065B784</c> destructor of the second variant: stores <see cref="SecondVtable"/>, unregisters the entity, releases the colliders and runs the block base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B784)]
	public static void DestroySecond(uint instance, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DestroyVariant(instance, SecondVtable, memory, host);
	}

	/// <summary>The <c>0x0065B810</c> destructor of the third variant: stores <see cref="ThirdVtable"/>, unregisters the entity, releases the colliders and runs the block base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B810)]
	public static void DestroyThird(uint instance, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DestroyVariant(instance, ThirdVtable, memory, host);
	}

	/// <summary>The <c>0x0065B7EC</c> deleting destructor of the third variant (ret 4): runs <see cref="DestroyThird"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B7EC)]
	public static void DeleteThird(uint instance, uint flags, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DestroyThird(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x0065B878</c> step (vtable slot 1): in state 0 waits for the switch flag (state 1); in state 1 raises the height by the step until it passes the
	/// rest height, which it then takes (state 2); in state 2 enables every collider and finishes (state 3).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B878)]
	public static void Step(uint instance, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = memory.ReadUInt32(instance + StateOffset);
		if (state == 0)
		{
			if ((host.IsSwitchFlagSet(memory.ReadUInt16(instance + SwitchFlagOffset)) & 0xFF) != 0)
			{
				memory.WriteUInt32(instance + StateOffset, 1);
			}

			return;
		}

		if (state == 1)
		{
			double raised = (double)Single(memory, instance + 0x3C) + Single(memory, instance + RiseStepOffset);
			if (raised > Single(memory, instance + RestHeightOffset))
			{
				memory.WriteUInt32(instance + StateOffset, 2);
				memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(instance + RestHeightOffset));
			}
			else
			{
				memory.WriteUInt32(instance + 0x3C, BitConverter.SingleToUInt32Bits((float)raised));
			}

			return;
		}

		if (state != 2)
		{
			return;
		}

		if (unchecked((int)memory.ReadUInt32(instance + ColliderCountOffset)) > 0)
		{
			uint index = 0;
			do
			{
				host.EnableCollider(instance, index, 8);
				index++;
			}
			while (unchecked((int)index) < unchecked((int)memory.ReadUInt32(instance + ColliderCountOffset)));
		}

		memory.WriteUInt32(instance + StateOffset, 3);
	}

	/// <summary>
	/// The <c>0x0065B918</c> draw (vtable slot 2): when the object's virtual at +0x24 (the draw range check) accepts the draw distance and radius, pushes the matrix,
	/// translates to the position, turns by the heading, binds the textures and draws the model, posed by the motion at the frame when there is a motion.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B918)]
	public static void Draw(uint instance, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
		if (host.CallVirtual(instance, function, [memory.ReadUInt32(instance + DrawDistanceOffset), memory.ReadUInt32(instance + DrawRadiusOffset)]) == 0)
		{
			return;
		}

		host.PushMatrix();
		host.Translate(instance + PositionOffset);
		host.RotateY(0, memory.ReadUInt32(instance + AngleOffset));
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		uint motion = memory.ReadUInt32(instance + MotionOffset);
		if (motion == 0)
		{
			host.DrawModel(memory.ReadUInt32(instance + ModelOffset));
		}
		else
		{
			host.DrawMotionModel(memory.ReadUInt32(instance + ModelOffset), motion, memory.ReadUInt32(instance + FrameOffset));
		}

		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0065B980</c> draw range check (vtable slot 9, ret 8): unless <see cref="SuppressGlobal"/> is 1 (then the last result at +0x1E stays), the block is in range when
	/// the viewer is within the radius, or when its point is in front of the viewer, within the draw distance, and one of its side extents projects inside the screen;
	/// stores and returns the result.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="distance">The draw distance.</param>
	/// <param name="radius">The draw radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when in range, 0 when not; the sign extended last result while suppressed.</returns>
	[Original(0x0065B980)]
	public static uint CheckDrawRange(uint instance, float distance, float radius, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(SuppressGlobal) == 1)
		{
			return unchecked((uint)(int)(short)memory.ReadUInt16(instance + InRangeOffset));
		}

		float squared = host.SquaredDistance(memory.ReadUInt32(CameraGlobal) + 0x178, instance + PositionOffset);
		if ((double)radius * radius > squared)
		{
			return Result(instance, 1, memory);
		}

		Span<uint> view = stackalloc uint[3];
		host.TransformPoint(0, instance + PositionOffset, view);
		double limit = Single(memory, DepthLimitGlobal);
		double depth = BitConverter.UInt32BitsToSingle(view[2]);
		if (!(limit >= depth))
		{
			return Result(instance, 0, memory);
		}

		if (-(double)distance > depth)
		{
			return Result(instance, 0, memory);
		}

		Span<uint> edge = stackalloc uint[3];
		Span<uint> screen = stackalloc uint[2];
		if (limit > BitConverter.UInt32BitsToSingle(view[0]))
		{
			WriteEdge(instance, radius, 1, edge, memory);
			host.ProjectPoint(edge, screen);
			return Result(instance, BitConverter.UInt32BitsToSingle(screen[0]) >= limit ? 1u : 0u, memory);
		}

		WriteEdge(instance, radius, -1, edge, memory);
		host.ProjectPoint(edge, screen);
		int width = unchecked((short)memory.ReadUInt16(ScreenLeftGlobal) + (short)memory.ReadUInt16(ScreenWidthGlobal));
		return Result(instance, (double)width >= BitConverter.UInt32BitsToSingle(screen[0]) ? 1u : 0u, memory);
	}

	private static uint Result(uint instance, uint result, INativeMemory memory)
	{
		memory.WriteUInt16(instance + InRangeOffset, (ushort)result);
		return result;
	}

	/// <summary>The point <paramref name="sign"/> side vectors of length <paramref name="radius"/> from the block's position.</summary>
	private static void WriteEdge(uint instance, float radius, int sign, Span<uint> edge, INativeMemory memory)
	{
		uint[] sides = [SideXGlobal, SideYGlobal, SideZGlobal];
		for (uint axis = 0; axis < 3; axis++)
		{
			double side = Single(memory, sides[axis]);
			if (sign < 0)
			{
				side = -side;
			}

			edge[(int)axis] = BitConverter.SingleToUInt32Bits((float)(side * radius + Single(memory, instance + PositionOffset + axis * 4)));
		}
	}

	private static void Unload(uint archiveGlobal, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive == 0)
		{
			return;
		}

		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(archiveGlobal, 0);
	}

	/// <summary>The <c>0x0065BB5C</c> archive release of the first variant: deletes the archive (flags 1) and clears <see cref="FirstArchiveGlobal"/> when it is set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065BB5C)]
	public static void ReleaseFirstArchive(INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Unload(FirstArchiveGlobal, memory, host);
	}

	/// <summary>The <c>0x0065BD8C</c> archive release of the second variant: deletes the archive (flags 1) and clears <see cref="SecondArchiveGlobal"/> when it is set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065BD8C)]
	public static void ReleaseSecondArchive(INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Unload(SecondArchiveGlobal, memory, host);
	}

	/// <summary>The <c>0x0065BEF8</c> archive release of the third variant: deletes the archive (flags 1) and clears <see cref="ThirdArchiveGlobal"/> when it is set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065BEF8)]
	public static void ReleaseThirdArchive(INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Unload(ThirdArchiveGlobal, memory, host);
	}

	private static uint Load(uint archiveGlobal, uint name, INativeMemory memory, ISwitchRiseBlockHost host)
	{
		uint archive = host.AllocateArchive(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, name, 0, 0, 0);
		}

		memory.WriteUInt32(archiveGlobal, archive);
		return archive;
	}

	/// <summary>The <c>0x0065C178</c> archive load of the first variant: allocates and constructs the archive for descriptor <c>0x009C8080</c> and stores it in <see cref="FirstArchiveGlobal"/> (zero when the allocation failed).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or zero.</returns>
	[Original(0x0065C178)]
	public static uint LoadFirstArchive(INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return Load(FirstArchiveGlobal, 0x009C8080, memory, host);
	}

	/// <summary>The <c>0x0065C0F4</c> archive load of the second variant: allocates and constructs the archive for descriptor <c>0x009C8098</c> and stores it in <see cref="SecondArchiveGlobal"/> (zero when the allocation failed).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or zero.</returns>
	[Original(0x0065C0F4)]
	public static uint LoadSecondArchive(INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return Load(SecondArchiveGlobal, 0x009C8098, memory, host);
	}

	/// <summary>The <c>0x0065C070</c> archive load of the third variant: allocates and constructs the archive for descriptor <c>0x009C80B0</c> and stores it in <see cref="ThirdArchiveGlobal"/> (zero when the allocation failed).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or zero.</returns>
	[Original(0x0065C070)]
	public static uint LoadThirdArchive(INativeMemory memory, ISwitchRiseBlockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return Load(ThirdArchiveGlobal, 0x009C80B0, memory, host);
	}
}
