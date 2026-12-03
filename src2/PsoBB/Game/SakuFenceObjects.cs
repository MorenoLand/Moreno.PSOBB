using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the sliding saku fence objects (<c>fd_obj_n_saku_4x2</c>, <c>6x2</c>, <c>4x4</c> and <c>6x4</c>); the
/// object, model and scene helpers they share with the field doors come on top of <see cref="IFieldDoorHost"/>.
/// </summary>
public interface ISakuFenceHost : IFieldDoorHost
{
	/// <summary>0x00625600: the saku fence base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyFenceBase(uint instance);

	/// <summary>0x00625658: the saku fence base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument passed on to the animated map object constructor.</param>
	void ConstructFenceBase(uint instance, uint argument);

	/// <summary>0x008144B0: plays <paramref name="sound"/> for the object at a position record (cdecl, five arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="instance">The object.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="offset">The fourth argument.</param>
	/// <param name="flags">The fifth argument.</param>
	void PlayObjectSound(int sound, uint instance, uint position, uint offset, uint flags);

	/// <summary>0x00830C04: rotates a matrix around the Z axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, zero for the matrix stack head.</param>
	/// <param name="angle">The 16-bit turn angle.</param>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the X axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, zero for the matrix stack head.</param>
	/// <param name="angle">The 16-bit turn angle.</param>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x00831290: scales the matrix stack head by the three floats at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The scale vector.</param>
	void ScaleMatrix(uint vector);

	/// <summary>
	/// 0x00805804: queues a debug marker (cdecl, a six dword record on the stack: the position pointer, the color, the angle word,
	/// the float value, then two words; the upper halves of the word slots are not initialized by the caller).
	/// </summary>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="color">The color.</param>
	/// <param name="angle">The angle word.</param>
	/// <param name="value">The float value.</param>
	/// <param name="first">The first trailing word.</param>
	/// <param name="second">The second trailing word.</param>
	void DrawDebugMarker(uint position, uint color, ushort angle, float value, ushort first, ushort second);
}

/// <summary>
/// The code the saku fences share: the object layout, the state step (vtable slot 1), the renderer (slot 2), the open and close checks
/// and the model data of each variant.
/// </summary>
public static class SakuFence
{
	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the yaw angle.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the spawn word that picks the open condition.</summary>
	public const uint SpawnSwitchOffset = 0x84;

	/// <summary>The offset of the spawn word that picks the texture variant.</summary>
	public const uint SpawnVariantOffset = 0x88;

	/// <summary>The offset of the texture list the object draws with.</summary>
	public const uint TexturesOffset = 0x24;

	/// <summary>The offset of the root model node.</summary>
	public const uint ModelRootOffset = 0x34;

	/// <summary>The offset of the open state (0 closed, 1 open).</summary>
	public const uint StateOffset = 0xAC;

	/// <summary>The offset of the float motion frame.</summary>
	public const uint FrameOffset = 0xB0;

	/// <summary>The offset of the float frame limit (the motion frame count minus one).</summary>
	public const uint FrameLimitOffset = 0xB4;

	/// <summary>The offset of the motion.</summary>
	public const uint MotionOffset = 0xBC;

	/// <summary>The offset of the float draw range passed to the draw check slot.</summary>
	public const uint DrawRangeOffset = 0xC0;

	/// <summary>The offset of the float draw height passed to the draw check slot.</summary>
	public const uint DrawHeightOffset = 0xC4;

	/// <summary>The offset of the open condition (0 none, 1 player distance, 2 switch flag).</summary>
	public const uint ModeOffset = 0xC8;

	/// <summary>The offset of the switch flag word.</summary>
	public const uint SwitchOffset = 0xCC;

	/// <summary>The offset of the flag that draws the model node by node instead of posed.</summary>
	public const uint OpenFlagOffset = 0xD0;

	/// <summary>The offset of the texture variant (0 to 3).</summary>
	public const uint VariantOffset = 0xD4;

	/// <summary>The global that is 2 while the debug markers are shown.</summary>
	public const uint DebugModeGlobal = 0x00AAFDB8;

	/// <summary>The vtable slot that applies the spawn record.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The vtable slot that checks the draw range.</summary>
	public const uint RangeSlot = 0x24;

	/// <summary>The vtable slot that opens the fence.</summary>
	public const uint OpenSlot = 0x30;

	/// <summary>The vtable slot that closes the fence.</summary>
	public const uint CloseSlot = 0x34;

	/// <summary>The vtable slot that returns the float the debug marker shows.</summary>
	public const uint DebugValueSlot = 0x38;

	/// <summary>The vtable slot of the empty debug function run while paused.</summary>
	public const uint PausedSlot = 0x3C;

	/// <summary>The sound the closed fence plays.</summary>
	public const int ClosedSound = 0x480;

	/// <summary>The squared distance the closed fence opens within (70 squared).</summary>
	public const float OpenRangeSquared = 4900.0f;

	/// <summary>The squared distance the open fence closes beyond (100 squared).</summary>
	public const float CloseRangeSquared = 10000.0f;

	/// <summary>The model archive size.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The size of the texture list holder.</summary>
	public const int HolderSize = 0x10;

	/// <summary>The texture archive of the second texture variant.</summary>
	public const uint BlueTextures = 0x00931B74;

	/// <summary>The texture archive of the third texture variant.</summary>
	public const uint GreenTextures = 0x00931B8C;

	/// <summary>The texture archive of the fourth texture variant.</summary>
	public const uint PurpleTextures = 0x00931BA4;

	/// <summary>The draw range the constructors store (400).</summary>
	public const uint DrawRange = 0x43C80000;

	/// <summary>The draw height the constructors of the first three variants store (40).</summary>
	public const uint DrawHeight = 0x42200000;

	/// <summary>The draw height the constructor of the 6x4 fence stores (50).</summary>
	public const uint DrawHeightLarge = 0x42480000;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static void CallSlot(uint instance, uint slot, INativeMemory memory, ISakuFenceHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + slot), []);

	/// <summary>
	/// The 0x00625698 renderer (vtable slot 2): when the draw range slot (+0x24) passes, draws the fence at its position and angle with
	/// its texture list; the open flag draws the root node with its own rotations and scale, otherwise the posed model at the frame.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625698)]
	public static void Render(uint instance, INativeMemory memory, ISakuFenceHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + RangeSlot), [range, height]) == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		if (memory.ReadUInt32(instance + OpenFlagOffset) == 0)
		{
			host.DrawPosedModel(memory.ReadUInt32(instance + ModelRootOffset), memory.ReadUInt32(instance + MotionOffset),
				memory.ReadUInt32(instance + FrameOffset));
		}
		else
		{
			uint node = memory.ReadUInt32(instance + ModelRootOffset);
			host.PushMatrix();
			host.TranslateMatrix(node + 8);
			host.RotateMatrixZ(0, memory.ReadUInt32(node + 0x1C));
			host.RotateMatrixX(0, memory.ReadUInt32(node + 0x14));
			host.RotateMatrixY(0, memory.ReadUInt32(node + 0x18));
			host.ScaleMatrix(node + 0x20);
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PopMatrix();
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00625740 state step (vtable slot 1): runs the pause slot when paused; otherwise checks the closed or open state, advances the
	/// float frame by one, wraps it down by the frame limit when it passes it and, in debug mode 2, queues a debug marker when the
	/// debug value slot is not negative.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625740)]
	public static void Update(uint instance, INativeMemory memory, ISakuFenceHost host)
	{
		if (host.IsPaused() == 1)
		{
			CallSlot(instance, PausedSlot, memory, host);
			return;
		}
		uint state = memory.ReadUInt32(instance + StateOffset);
		if (state == 0)
			CheckOpen(instance, memory, host);
		else if (state == 1)
			CheckClose(instance, memory, host);
		double sum = 1.0f + (double)ReadSingle(memory, instance + FrameOffset);
		float limit = ReadSingle(memory, instance + FrameLimitOffset);
		WriteSingle(memory, instance + FrameOffset, limit >= sum ? (float)sum : (float)(sum - limit));
		if (memory.ReadUInt32(DebugModeGlobal) != 2)
			return;
		float value = BitConverter.UInt32BitsToSingle(
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DebugValueSlot), []));
		if (!(value >= 0.0f))
			return;
		uint color = memory.ReadUInt32(instance + StateOffset) == 0 ? 0xFFFF0000u : 0xFF00FF00u;
		host.DrawDebugMarker(instance + PositionOffset, color,
			unchecked((ushort)(memory.ReadUInt32(instance + AngleOffset) + 0x4000)), value, 3, 0);
	}

	/// <summary>
	/// The 0x0062581C check of an open fence: close slot (+0x34) unless the player is within the close range (mode 1) or the switch flag
	/// is set (mode 2).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062581C)]
	public static void CheckClose(uint instance, INativeMemory memory, ISakuFenceHost host)
	{
		uint mode = memory.ReadUInt32(instance + ModeOffset);
		if (mode == 1)
		{
			if (host.IsPlayerNear(instance, CloseRangeSquared) != 1)
				CallSlot(instance, CloseSlot, memory, host);
		}
		else if (mode == 2)
		{
			uint flag = host.GetSwitchFlag(memory.ReadUInt16(instance + SwitchOffset));
			if ((byte)flag != 1)
				CallSlot(instance, CloseSlot, memory, host);
		}
	}

	/// <summary>
	/// The 0x00625868 check of a closed fence: open slot (+0x30) when the player is within the open range (mode 1) or the switch flag is
	/// set (mode 2); it then plays the closed sound (0x008144B0) in every case.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625868)]
	public static void CheckOpen(uint instance, INativeMemory memory, ISakuFenceHost host)
	{
		uint mode = memory.ReadUInt32(instance + ModeOffset);
		if (mode == 1)
		{
			if (host.IsPlayerNear(instance, OpenRangeSquared) == 1)
				CallSlot(instance, OpenSlot, memory, host);
		}
		else if (mode == 2)
		{
			uint flag = host.GetSwitchFlag(memory.ReadUInt16(instance + SwitchOffset));
			if ((byte)flag == 1)
				CallSlot(instance, OpenSlot, memory, host);
		}
		host.PlayObjectSound(ClosedSound, instance, instance + PositionOffset, 0, 0);
	}

	/// <summary>The 0x00625964 style open: marks the object open and sets the display bit (8) in the flags of its first <paramref name="colliders"/> colliders.</summary>
	internal static void Open(uint instance, uint colliders, INativeMemory memory, ISakuFenceHost host)
	{
		memory.WriteUInt32(instance + StateOffset, 1);
		memory.WriteUInt32(instance + OpenFlagOffset, 1);
		for (uint collider = 0; collider < colliders; collider++)
			host.SetColliderFlags(instance, collider, 8);
	}

	/// <summary>The 0x00625D50 style close: marks the object closed and clears the display bit (8) in the flags of its first <paramref name="colliders"/> colliders.</summary>
	internal static void Close(uint instance, uint colliders, INativeMemory memory, ISakuFenceHost host)
	{
		memory.WriteUInt32(instance + StateOffset, 0);
		memory.WriteUInt32(instance + OpenFlagOffset, 0);
		for (uint collider = 0; collider < colliders; collider++)
			host.ClearColliderFlags(instance, collider, 8);
	}

	/// <summary>The 0x00625A68 style constructor shared by the four variants.</summary>
	internal static uint Construct(in SakuFenceModel model, uint instance, uint argument, uint record, INativeMemory memory, ISakuFenceHost host)
	{
		host.ConstructFenceBase(instance, argument);
		memory.WriteUInt32(instance, model.Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(model.TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(model.Vtable + SpawnSlot), [record]);
		uint archive = memory.ReadUInt32(model.ModelGlobal);
		memory.WriteUInt32(instance + ModelRootOffset, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		int variant = unchecked((int)memory.ReadUInt32(instance + SpawnVariantOffset));
		uint index;
		if (variant < 0)
			index = 0;
		else if (variant >= 4)
			index = 3;
		else
			index = (uint)variant;
		memory.WriteUInt32(instance + VariantOffset, index);
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(memory.ReadUInt32(model.TexturesGlobal) + index * 4));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count);
		frames += (count >> 31) != 0 ? 4294967296.0f : 0.0f;
		frames += -1.0f;
		WriteSingle(memory, instance + FrameLimitOffset, (float)frames);
		host.InitializeColliders(instance, model.ColliderTable, model.ColliderCount);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		int spawn = unchecked((int)memory.ReadUInt32(instance + SpawnSwitchOffset));
		memory.WriteUInt32(instance + SwitchOffset, unchecked((uint)spawn));
		if (spawn > 0x100)
			memory.WriteUInt32(instance + ModeOffset, 0);
		else if (spawn < 0)
			memory.WriteUInt32(instance + ModeOffset, 1);
		else
			memory.WriteUInt32(instance + ModeOffset, 2);
		memory.WriteUInt32(instance + DrawRangeOffset, DrawRange);
		memory.WriteUInt32(instance + DrawHeightOffset, model.DrawHeight);
		return instance;
	}
}

/// <summary>The per-variant data of a saku fence: its vtable, globals, collider template and the record its loader reads.</summary>
internal readonly record struct SakuFenceModel(uint Vtable, uint TypeNameGlobal, uint TexturesGlobal, uint ModelGlobal, uint ColliderTable,
	uint ColliderCount, uint BmlRecord, uint DrawHeight)
{
	public void Destroy(uint instance, INativeMemory memory, ISakuFenceHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFenceBase(instance);
	}

	public void Release(INativeMemory memory, ISakuFenceHost host)
	{
		if (memory.ReadUInt32(TexturesGlobal) != 0)
		{
			for (uint index = 1; index < 4; index++)
				host.FreeTextureList(memory.ReadUInt32(memory.ReadUInt32(TexturesGlobal) + index * 4));
			uint holder = memory.ReadUInt32(TexturesGlobal);
			if (holder != 0)
			{
				host.FreeMemory(holder);
				memory.WriteUInt32(TexturesGlobal, 0);
			}
		}
		uint archive = memory.ReadUInt32(ModelGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ModelGlobal, 0);
		}
	}

	public void Load(INativeMemory memory, ISakuFenceHost host)
	{
		uint archive = host.New(SakuFence.ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, BmlRecord);
		memory.WriteUInt32(ModelGlobal, archive);
		uint holder = host.New(SakuFence.HolderSize);
		uint first = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(ModelGlobal) + 0x42C) + 0xC);
		memory.WriteUInt32(TexturesGlobal, holder);
		memory.WriteUInt32(holder, first);
		uint list = host.LoadTextureArchive(SakuFence.BlueTextures);
		memory.WriteUInt32(memory.ReadUInt32(TexturesGlobal) + 4, list);
		list = host.LoadTextureArchive(SakuFence.GreenTextures);
		memory.WriteUInt32(memory.ReadUInt32(TexturesGlobal) + 8, list);
		list = host.LoadTextureArchive(SakuFence.PurpleTextures);
		memory.WriteUInt32(memory.ReadUInt32(TexturesGlobal) + 0xC, list);
	}
}

/// <summary>The 4x2 saku fence (vtable <c>0x00B28820</c>, model <c>fd_obj_n_saku_4x2</c>).</summary>
public static class SakuFence4x2Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B28820;

	/// <summary>The global holding the texture list holder.</summary>
	public const uint TexturesGlobal = 0x00A8ED24;

	/// <summary>The global holding the model archive.</summary>
	public const uint ModelGlobal = 0x00A8ED28;

	private static readonly SakuFenceModel Model = new(Vtable, 0x009C5784, TexturesGlobal, ModelGlobal, 0x009C56E0, 3, 0x009C5774, SakuFence.DrawHeight);

	/// <summary>The 0x006258D0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006258D0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISakuFenceHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006258F4 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the fence base destructor (0x00625600).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006258F4)]
	public static void Destroy(uint instance, INativeMemory memory, ISakuFenceHost host) => Model.Destroy(instance, memory, host);

	/// <summary>The 0x0062595C debug value slot: the float 0.</summary>
	/// <returns>The value.</returns>
	[Original(0x0062595C)]
	public static float DebugValue() => 0.0f;

	/// <summary>The 0x00625964 open slot: marks the fence open and sets bit 8 in the flags of collider 0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625964)]
	public static void Open(uint instance, INativeMemory memory, ISakuFenceHost host) => SakuFence.Open(instance, 1, memory, host);

	/// <summary>The 0x00625980 release: frees the three variant texture lists and their holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625980)]
	public static void Release(INativeMemory memory, ISakuFenceHost host) => Model.Release(memory, host);

	/// <summary>
	/// The 0x00625A68 constructor (thiscall, two arguments): runs the fence base constructor, stores <see cref="Vtable"/> and the type word,
	/// applies the spawn record through vtable slot 5, takes the model root, the texture variant, the motion and the frame limit from
	/// the loaded archive, sets up and registers three colliders and derives the open condition from the spawn word.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00625A68)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, ISakuFenceHost host) =>
		SakuFence.Construct(Model, instance, argument, record, memory, host);

	/// <summary>The 0x00625BD0 loader: builds the model archive from its file record, then the texture holder (the archive texture list and the three variant archives).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625BD0)]
	public static void Load(INativeMemory memory, ISakuFenceHost host) => Model.Load(memory, host);
}

/// <summary>The 6x2 saku fence (vtable <c>0x00B28900</c>, model <c>fd_obj_n_saku_6x2</c>).</summary>
public static class SakuFence6x2Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B28900;

	/// <summary>The global holding the texture list holder.</summary>
	public const uint TexturesGlobal = 0x00A8ED30;

	/// <summary>The global holding the model archive.</summary>
	public const uint ModelGlobal = 0x00A8ED34;

	private static readonly SakuFenceModel Model = new(Vtable, 0x009C5844, TexturesGlobal, ModelGlobal, 0x009C57A0, 3, 0x009C5834, SakuFence.DrawHeight);

	/// <summary>The 0x00625CBC deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625CBC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISakuFenceHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00625CE0 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the fence base destructor (0x00625600).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625CE0)]
	public static void Destroy(uint instance, INativeMemory memory, ISakuFenceHost host) => Model.Destroy(instance, memory, host);

	/// <summary>The 0x00625D48 debug value slot: the float 1.</summary>
	/// <returns>The value.</returns>
	[Original(0x00625D48)]
	public static float DebugValue() => 1.0f;

	/// <summary>The 0x00625D50 close slot: marks the fence closed and clears bit 8 in the flags of collider 0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625D50)]
	public static void Close(uint instance, INativeMemory memory, ISakuFenceHost host) => SakuFence.Close(instance, 1, memory, host);

	/// <summary>The 0x00625D68 release: frees the three variant texture lists and their holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625D68)]
	public static void Release(INativeMemory memory, ISakuFenceHost host) => Model.Release(memory, host);

	/// <summary>The 0x00625E50 constructor (thiscall, two arguments); see <see cref="SakuFence4x2Object.Construct"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00625E50)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, ISakuFenceHost host) =>
		SakuFence.Construct(Model, instance, argument, record, memory, host);

	/// <summary>The 0x00625FB8 loader; see <see cref="SakuFence4x2Object.Load"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625FB8)]
	public static void Load(INativeMemory memory, ISakuFenceHost host) => Model.Load(memory, host);
}

/// <summary>The 4x4 saku fence (vtable <c>0x00B289E0</c>, model <c>fd_obj_n_saku_4x4</c>); it opens and closes all four colliders.</summary>
public static class SakuFence4x4Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B289E0;

	/// <summary>The global holding the texture list holder.</summary>
	public const uint TexturesGlobal = 0x00A8ED3C;

	/// <summary>The global holding the model archive.</summary>
	public const uint ModelGlobal = 0x00A8ED40;

	/// <summary>The number of colliders the open and close slots of the two large fences walk.</summary>
	public const uint ColliderCount = 4;

	private static readonly SakuFenceModel Model = new(Vtable, 0x009C59E0, TexturesGlobal, ModelGlobal, 0x009C5860, 8, 0x009C59D0, SakuFence.DrawHeight);

	/// <summary>The 0x006260A4 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006260A4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISakuFenceHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006260C8 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the fence base destructor (0x00625600).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006260C8)]
	public static void Destroy(uint instance, INativeMemory memory, ISakuFenceHost host) => Model.Destroy(instance, memory, host);

	/// <summary>The 0x00626130 open slot of both large fences: marks the fence open and sets bit 8 in the flags of colliders 0 to 3.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626130)]
	public static void Open(uint instance, INativeMemory memory, ISakuFenceHost host) => SakuFence.Open(instance, ColliderCount, memory, host);

	/// <summary>The 0x00626160 release: frees the three variant texture lists and their holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626160)]
	public static void Release(INativeMemory memory, ISakuFenceHost host) => Model.Release(memory, host);

	/// <summary>The 0x00626248 constructor (thiscall, two arguments); see <see cref="SakuFence4x2Object.Construct"/>; it sets up eight colliders.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00626248)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, ISakuFenceHost host) =>
		SakuFence.Construct(Model, instance, argument, record, memory, host);

	/// <summary>The 0x006263B0 loader; see <see cref="SakuFence4x2Object.Load"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006263B0)]
	public static void Load(INativeMemory memory, ISakuFenceHost host) => Model.Load(memory, host);
}

/// <summary>The 6x4 saku fence (vtable <c>0x00B28AC0</c>, model <c>fd_obj_n_saku_6x4</c>).</summary>
public static class SakuFence6x4Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B28AC0;

	/// <summary>The global holding the texture list holder.</summary>
	public const uint TexturesGlobal = 0x00A8ED48;

	/// <summary>The global holding the model archive.</summary>
	public const uint ModelGlobal = 0x00A8ED4C;

	private static readonly SakuFenceModel Model = new(Vtable, 0x009C5B80, TexturesGlobal, ModelGlobal, 0x009C5A00, 8, 0x009C5B70, SakuFence.DrawHeightLarge);

	/// <summary>The 0x0062649C deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062649C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISakuFenceHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006264C0 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the fence base destructor (0x00625600).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006264C0)]
	public static void Destroy(uint instance, INativeMemory memory, ISakuFenceHost host) => Model.Destroy(instance, memory, host);

	/// <summary>The 0x00626528 close slot of both large fences: marks the fence closed and clears bit 8 in the flags of colliders 0 to 3.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626528)]
	public static void Close(uint instance, INativeMemory memory, ISakuFenceHost host) =>
		SakuFence.Close(instance, SakuFence4x4Object.ColliderCount, memory, host);

	/// <summary>The 0x00626554 release: frees the three variant texture lists and their holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626554)]
	public static void Release(INativeMemory memory, ISakuFenceHost host) => Model.Release(memory, host);

	/// <summary>The 0x00626638 constructor (thiscall, two arguments); see <see cref="SakuFence4x2Object.Construct"/>; it sets up eight colliders and a draw height of 50.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00626638)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, ISakuFenceHost host) =>
		SakuFence.Construct(Model, instance, argument, record, memory, host);

	/// <summary>The 0x006267A0 loader; see <see cref="SakuFence4x2Object.Load"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006267A0)]
	public static void Load(INativeMemory memory, ISakuFenceHost host) => Model.Load(memory, host);
}
