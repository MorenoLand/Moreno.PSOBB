using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the <c>bm_o_door_vo_ship</c> map object (vtable <c>0x00B27FC0</c>), built on the animated map
/// object (constructor <c>0x006132E4</c>, destructor <c>0x006131F4</c>).
/// </summary>
public interface IVoShipDoorHost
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

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyMotionObject(uint instance);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor argument.</param>
	void ConstructMotionObject(uint instance, uint argument);

	/// <summary>0x007BA33C: vtable slot 5, copies the spawn record into the object (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x005B8638: the motion record of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, int index);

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

	/// <summary>0x006BB254: reads quest flag <paramref name="flag"/> (cdecl).</summary>
	/// <param name="flag">The flag number.</param>
	/// <returns>Non-zero when the flag is set.</returns>
	int GetQuestFlag(int flag);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x0061347C: the animation frame step (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void StepAnimation(uint instance);

	/// <summary>0x007BA468: vtable slot 9, whether the object may be drawn (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The dword at +0xC0.</param>
	/// <param name="second">The dword at +0xC4.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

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

	/// <summary>0x008304E0: draws a model with a motion record and a frame (cdecl, four arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="record">The second archive record.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawModelWithMotion(uint model, uint motion, uint record, uint frame);

	/// <summary>0x0082D710: makes the four-dword color record current when it is not null (cdecl).</summary>
	/// <param name="color">The color record.</param>
	void SetColorRecord(uint color);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x0082E6B0: draws a model node (cdecl).</summary>
	/// <param name="node">The node's model dword.</param>
	void DrawModelNode(uint node);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint Allocate(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);
}

/// <summary>
/// The <c>bm_o_door_vo_ship</c> map object (vtable <c>0x00B27FC0</c>, archive global <c>0x00A8ECA4</c>). Flag bits 2, 4 and 8 of
/// +0xCC select which of its three door leaves are drawn, and bit 0x10 steers the float at +0xDC between -1 and 0.
/// </summary>
public static class VoShipDoorObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B27FC0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8ECA4;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5570;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5574;

	/// <summary>The BML descriptor of the archive (<c>bm_o_door_vo_ship.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C5560;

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

	/// <summary>The offset of the float animation frame.</summary>
	public const int FrameOffset = 0xB0;

	/// <summary>The offset of the float frame count.</summary>
	public const int FrameCountOffset = 0xB4;

	/// <summary>The offset of the float frame speed.</summary>
	public const int FrameSpeedOffset = 0xB8;

	/// <summary>The offset of the motion record.</summary>
	public const int MotionOffset = 0xBC;

	/// <summary>The offset of the first draw-check dword (the second follows).</summary>
	public const int DrawCheckOffset = 0xC0;

	/// <summary>The offset of the flags (bits 2, 4 and 8 draw leaves; 0x10 selects the direction of +0xDC).</summary>
	public const int FlagsOffset = 0xCC;

	/// <summary>The offset of the second archive motion record.</summary>
	public const int LeafMotionOffset = 0xD0;

	/// <summary>The offset of the leaf model tree root.</summary>
	public const int LeafModelOffset = 0xD4;

	/// <summary>The offset of the leaf texture list.</summary>
	public const int LeafTexturesOffset = 0xD8;

	/// <summary>The offset of the color record that is made current while the leaves draw.</summary>
	public const int ColorOffset = 0xDC;

	/// <summary>The flags global that the draw ors 0x20 into and restores.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The global the draw saves the render flags in.</summary>
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The color record made current after the leaves draw.</summary>
	public const uint DefaultColorRecord = 0x009FF9B0;

	private const float FadeStep = 0.05f;

	/// <summary>The 0x006222CC deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006222CC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IVoShipDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x006222F0 destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and runs the animated map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006222F0)]
	public static void Destroy(uint instance, INativeMemory memory, IVoShipDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyMotionObject(instance);
	}

	/// <summary>
	/// The 0x00622358 draw (vtable slot 2): when the draw check passes and some of flag bits 2, 4 and 8 are set, draws the posed
	/// model and then the leaves of the second model tree whose bits are set, with the render flags' bit 0x20 raised and the
	/// color record at +0xDC current.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622358)]
	public static void Draw(uint instance, INativeMemory memory, IVoShipDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, memory.ReadUInt32(instance + DrawCheckOffset), memory.ReadUInt32(instance + DrawCheckOffset + 4)) == 0)
		{
			return;
		}
		if ((memory.ReadUInt32(instance + FlagsOffset) & 0xE) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		host.DrawModelWithMotion(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset),
			memory.ReadUInt32(instance + LeafMotionOffset), memory.ReadUInt32(instance + FrameOffset));
		host.BindTextures(memory.ReadUInt32(instance + LeafTexturesOffset));
		uint renderFlags = memory.ReadUInt32(RenderFlagsGlobal);
		memory.WriteUInt32(SavedRenderFlagsGlobal, renderFlags);
		memory.WriteUInt32(RenderFlagsGlobal, renderFlags | 0x20);
		host.SetColorRecord(instance + ColorOffset);
		host.DisableRenderState();
		uint node = memory.ReadUInt32(instance + LeafModelOffset);
		host.PushMatrix();
		host.TranslateMatrix(node + 8);
		node = memory.ReadUInt32(node + 0x2C);
		uint flags = memory.ReadUInt32(instance + FlagsOffset);
		if ((flags & 4) != 0)
		{
			DrawLeaf(node, memory, host);
			flags = memory.ReadUInt32(instance + FlagsOffset);
		}
		node = memory.ReadUInt32(node + 0x30);
		if ((flags & 2) != 0)
		{
			DrawLeaf(node, memory, host);
			flags = memory.ReadUInt32(instance + FlagsOffset);
		}
		node = memory.ReadUInt32(node + 0x30);
		if ((flags & 8) != 0)
		{
			DrawLeaf(node, memory, host);
		}
		host.PopMatrix();
		host.RestoreRenderState();
		host.SetColorRecord(DefaultColorRecord);
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x006224A4 update (vtable slot 1): when some of flag bits 2, 4 and 8 are set, steps the animation and moves the float
	/// at +0xDC by 0.05 toward 0 (bit 0x10 set) or -1 (bit clear), flipping the bit at the end; then quest flags 0x2C, 0x2D and
	/// 0x2E clear bits 2, 4 and 8, and quest flag 0x2F clears bits 2, 4 and 8 together and clears flag 1 of collider 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006224A4)]
	public static void Update(uint instance, INativeMemory memory, IVoShipDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 0xE) == 0)
		{
			return;
		}
		host.StepAnimation(instance);
		uint flags = memory.ReadUInt32(instance + FlagsOffset);
		if ((flags & 0x10) != 0)
		{
			double sum = (double)FadeStep + ReadSingle(memory, instance + ColorOffset);
			if (sum < 0.0 || double.IsNaN(sum))
			{
				WriteSingle(memory, instance + ColorOffset, (float)sum);
			}
			else
			{
				memory.WriteUInt32(instance + ColorOffset, 0);
				memory.WriteUInt32(instance + FlagsOffset, flags & 0xFFFFFFEF);
			}
		}
		else
		{
			double difference = (double)ReadSingle(memory, instance + ColorOffset) - FadeStep;
			if (difference > -1.0)
			{
				WriteSingle(memory, instance + ColorOffset, (float)difference);
			}
			else
			{
				memory.WriteUInt32(instance + ColorOffset, 0xBF800000);
				memory.WriteUInt32(instance + FlagsOffset, flags | 0x10);
			}
		}
		ApplyQuestFlags(instance, memory, host);
	}

	/// <summary>The 0x006225AC release: deletes the model archive when there is one and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006225AC)]
	public static void ReleaseArchive(INativeMemory memory, IVoShipDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x00622648 constructor (thiscall, two arguments, ret 8): stores <see cref="Vtable"/>, applies the spawn record, takes the
	/// models, textures and motions from the archive, sets up the colliders and starts with all three leaves drawn; quest flags
	/// 0x2C to 0x2F then clear leaf bits as in <see cref="Update"/>. The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument passed to the animated map object constructor.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00622648)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IVoShipDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMotionObject(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.ApplySpawn(instance, spawn);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1));
		memory.WriteUInt32(instance + TexturesOffset, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 1));
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count) + ((count >> 31) != 0 ? 4294967296.0 : 0.0) + -1.0;
		memory.WriteUInt32(instance + FrameSpeedOffset, 0x3F800000);
		WriteSingle(memory, instance + FrameCountOffset, (float)frames);
		memory.WriteUInt32(instance + LeafMotionOffset, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 1));
		memory.WriteUInt32(instance + LeafModelOffset, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(instance + LeafTexturesOffset, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + DrawCheckOffset, 0x44480000);
		memory.WriteUInt32(instance + DrawCheckOffset + 4, 0x43480000);
		memory.WriteUInt32(instance + FlagsOffset, 0xE);
		memory.WriteUInt32(instance + ColorOffset + 12, 0);
		memory.WriteUInt32(instance + ColorOffset + 8, 0);
		memory.WriteUInt32(instance + ColorOffset + 4, 0);
		memory.WriteUInt32(instance + ColorOffset, 0);
		ApplyQuestFlags(instance, memory, host);
		return instance;
	}

	/// <summary>The 0x00622844 loader: allocates and constructs the model archive and publishes it in <see cref="ArchiveGlobal"/>; returns the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or <c>0</c> when the allocation failed.</returns>
	[Original(0x00622844)]
	public static uint LoadArchive(INativeMemory memory, IVoShipDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}

	private static void DrawLeaf(uint node, INativeMemory memory, IVoShipDoorHost host)
	{
		host.PushMatrix();
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
	}

	private static void ApplyQuestFlags(uint instance, INativeMemory memory, IVoShipDoorHost host)
	{
		if (host.GetQuestFlag(0x2C) != 0)
		{
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFD);
		}
		if (host.GetQuestFlag(0x2D) != 0)
		{
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFB);
		}
		if (host.GetQuestFlag(0x2E) != 0)
		{
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFF7);
		}
		if (host.GetQuestFlag(0x2F) != 0)
		{
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFF1);
			host.ClearColliderFlags(instance, 0, 1);
		}
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
