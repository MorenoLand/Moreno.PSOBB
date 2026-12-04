using System;
using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the <c>bm_obj_jungle_nokogiri</c> field objects: animated model objects on the shared animated base
/// constructor <c>0x0063DEAC</c> that sweep a cursor along a track and strike nearby players.
/// </summary>
public interface IJungleNokogiriHost : INativeObjectHost
{
	/// <summary>0x0063DEAC: the animated object base constructor (thiscall, two arguments, ret 8): the parent task and the spawn record.</summary>
	void ConstructAnimatedBase(uint instance, uint parent, uint spawn);

	/// <summary>0x0063DEAC: the same constructor with a spawn record the caller built on its own stack (thiscall, two arguments, ret 8).</summary>
	void ConstructAnimatedBase(uint instance, uint parent, ReadOnlySpan<byte> spawnRecord);

	/// <summary>0x0063DE5C: the destructor of the animated object base (thiscall).</summary>
	void DestroyAnimatedBase(uint instance);

	/// <summary>0x0063DDC0: reads the switch id, track limit, track step and direction from the spawn fields into the object (thiscall).</summary>
	void ApplySpawnSetup(uint instance);

	/// <summary>0x0063DFB4: the texture list of archive entry <paramref name="index"/> of the nokogiri archive (cdecl).</summary>
	uint GetArchiveTextures(int index);

	/// <summary>0x0063DFCC: the motion of archive entry <paramref name="index"/> of the nokogiri archive (cdecl).</summary>
	uint GetArchiveMotion(int index);

	/// <summary>0x0063DFE4: the model of archive entry <paramref name="index"/> of the nokogiri archive (cdecl).</summary>
	uint GetArchiveModel(int index);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B52C4: sets <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void SetColliderFlags(uint instance, int collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void ClearColliderFlags(uint instance, int collider, uint bits);

	/// <summary>0x007B8338: whether the object and <paramref name="other"/> are within <paramref name="distance"/> of each other (thiscall, two arguments, ret 8).</summary>
	int IsWithinRange(uint instance, uint other, float distance);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	int GetBuildMode();

	/// <summary>0x0068D5A8: the player object in a slot, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00807AC0: the current area mode (cdecl).</summary>
	int GetCurrentMode();

	/// <summary>0x008144B0: plays sound <paramref name="sound"/> for the object at a position (cdecl, five arguments).</summary>
	void PlayObjectSound(int sound, uint instance, uint position, uint first, uint second);

	/// <summary>0x008003E0: broadcasts a twelve-byte switch record (record in <c>ecx</c>).</summary>
	void SendSwitchRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0061CDB0: the stripped debug text call (cdecl, two arguments); a lone <c>ret</c> in the client.</summary>
	void DebugText(uint id, uint text);

	/// <summary>Calls the function at <paramref name="function"/> (a vtable slot or table entry) with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>Calls the function at <paramref name="function"/> as <see cref="CallVirtual"/> does; the function returns a float in <c>st(0)</c>.</summary>
	float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00835068: begins drawing a model object (cdecl).</summary>
	void BeginDraw();

	/// <summary>0x00835078: ends drawing a model object (cdecl).</summary>
	void EndDraw();

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00835574: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: starts the overlay pass.</summary>
	void BeginOverlay();

	/// <summary>0x0082DAB0: ends the overlay pass.</summary>
	void EndOverlay();
}

/// <summary>
/// The slots the nokogiri classes share (the animated base layout: switch id, track limit at +0xCC, step at +0xD0, cursor at +0xD4,
/// hit counters at +0xD8, direction flag at +0xF0, frame at +0xB4, motion at +0xBC).
/// </summary>
public static class JungleNokogiriBase
{
	/// <summary>The global holding the area difficulty index that scales the strength.</summary>
	public const uint DifficultyGlobal = 0x00A9CD68;

	/// <summary>The sound id table: three rows of three ids, picked by the current area mode.</summary>
	public const uint SoundTable = 0x00934220;

	/// <summary>The table that turns a signed frame count into an unsigned one: zero, then 2^32 as a float (a second copy sits at 0x00934250).</summary>
	public const uint UnsignedCorrection = 0x00934248;

	/// <summary>The table of the two thunks the animation step runs, by the direction word at +0xF4.</summary>
	public const uint DirectionThunks = 0x009C6880;

	private const int ModeCorrectionFirst = 0x22;
	private const int ModeCorrectionSecond = 0x23;
	private const uint FrameOffset = 0xB4;
	private const uint FrameStepOffset = 0xB8;
	private const uint MotionOffset = 0xBC;
	private const uint LimitOffset = 0xCC;
	private const uint StepOffset = 0xD0;
	private const uint CursorOffset = 0xD4;
	private const uint HitCountersOffset = 0xD8;
	private const uint DelayOffset = 0xEC;
	private const uint ReversedOffset = 0xF0;
	private const uint DirectionOffset = 0xF4;
	private const uint TexturesOffset = 0x24;
	private const uint PositionOffset = 0x38;
	private const uint AngleOffset = 0x60;
	private const uint ModelOffset = 0xC8;
	private const uint SpawnWordOffset = 0x8C;
	private const int HitCounterCount = 4;
	private const uint HitCounterStart = 0x96;

	internal static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	internal static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Clamps the truncated selector float to 0 or 1 the way the animation initializers do.</summary>
	internal static int ClampSelector(float selector)
	{
		int value = FloatingPointMath.TruncateToInt32(selector);
		if (value >= 1)
			value = 1;
		if (value <= 0)
			value = 0;
		return value;
	}

	/// <summary>The frame count of a motion record as the unsigned float the original builds from <c>count - 1</c>.</summary>
	internal static double LastFrame(uint motion, uint table, INativeMemory memory)
	{
		int last = unchecked((int)memory.ReadUInt32(motion + 4) - 1);
		return (double)last + ReadSingle(memory, table + ((uint)last >> 31) * 4);
	}

	/// <summary>
	/// The 0x0063D9A8 sound id lookup (thiscall, ret 4): entry <paramref name="index"/> of the row of <see cref="SoundTable"/> the current area mode
	/// selects (modes 0x22 and 0x23 pick the second and third row). The original reads a stack copy of the table, so an index past it reads stack garbage; callers pass 0 to 2.
	/// </summary>
	[Original(0x0063D9A8)]
	public static int GetSoundId(int index, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int mode = host.GetCurrentMode();
		int row = mode == ModeCorrectionFirst ? 3 : mode == ModeCorrectionSecond ? 6 : 0;
		return unchecked((int)memory.ReadUInt32(SoundTable + (uint)(row + index) * 4));
	}

	/// <summary>The 0x0063DA1C difficulty scale (ret 4): the argument times 1, 2, 3 or 6 by the difficulty index.</summary>
	[Original(0x0063DA1C)]
	public static float ScaleByDifficulty(float value, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		float[] factors = [1.0f, 2.0f, 3.0f, 6.0f];
		return (float)((double)value * factors[memory.ReadUInt32(DifficultyGlobal)]);
	}

	/// <summary>
	/// The 0x0063DA54 animation step (thiscall): runs the thunk the direction word selects, then advances the frame by the frame step and
	/// wraps it to zero once it passes the last frame of the motion.
	/// </summary>
	[Original(0x0063DA54)]
	public static void StepAnimation(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(instance, memory.ReadUInt32(DirectionThunks + memory.ReadUInt32(instance + DirectionOffset) * 4), []);
		uint motion = memory.ReadUInt32(instance + MotionOffset);
		if (motion == 0)
			return;
		double frame = (double)ReadSingle(memory, instance + FrameOffset) + ReadSingle(memory, instance + FrameStepOffset);
		WriteSingle(memory, instance + FrameOffset, (float)frame);
		if (!(LastFrame(motion, UnsignedCorrection, memory) >= frame))
			WriteSingle(memory, instance + FrameOffset, 0.0f);
	}

	/// <summary>
	/// The 0x0063DAB4 cursor step (thiscall): in the forward direction runs the vtable slots at +0x60 (when the cursor is zero) and +0x64,
	/// then adds the step to the cursor; in the reversed direction subtracts the step, stopping at zero.
	/// </summary>
	[Original(0x0063DAB4)]
	public static void StepCursor(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + ReversedOffset) == 0)
		{
			if (memory.ReadUInt32(instance + CursorOffset) == 0)
				CallSlot(instance, 0x60, memory, host);
			CallSlot(instance, 0x64, memory, host);
			memory.WriteUInt32(instance + CursorOffset, memory.ReadUInt32(instance + CursorOffset) + memory.ReadUInt32(instance + StepOffset));
			return;
		}
		int cursor = unchecked((int)memory.ReadUInt32(instance + CursorOffset) - (int)memory.ReadUInt32(instance + StepOffset));
		memory.WriteUInt32(instance + CursorOffset, cursor < 0 ? 0u : (uint)cursor);
	}

	/// <summary>
	/// The 0x0063DB0C bounded cursor step (thiscall): in the forward direction waits out the delay at +0xEC, runs the vtable slots at +0x60
	/// (cursor zero) and +0x64, moves the cursor by the step and bounces at both ends (slot +0x6C at the start, slot +0x68 at the limit);
	/// in the reversed direction moves the cursor back by the absolute step.
	/// </summary>
	[Original(0x0063DB0C)]
	public static void StepCursorBounded(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + ReversedOffset) != 0)
		{
			int step = FloatingPointMath.TruncateToInt32(FloatingPointMath.Absolute((float)unchecked((int)memory.ReadUInt32(instance + StepOffset))));
			uint cursor = memory.ReadUInt32(instance + CursorOffset);
			memory.WriteUInt32(instance + StepOffset, unchecked((uint)step));
			int back = unchecked((int)cursor - step);
			memory.WriteUInt32(instance + CursorOffset, back < 0 ? 0u : (uint)back);
			return;
		}
		int delay = unchecked((int)memory.ReadUInt32(instance + DelayOffset));
		if (delay > 0)
		{
			memory.WriteUInt32(instance + DelayOffset, unchecked((uint)(delay - 1)));
			return;
		}
		if (memory.ReadUInt32(instance + CursorOffset) == 0)
			CallSlot(instance, 0x60, memory, host);
		CallSlot(instance, 0x64, memory, host);
		int step2 = unchecked((int)memory.ReadUInt32(instance + StepOffset));
		int sum = unchecked((int)memory.ReadUInt32(instance + CursorOffset) + step2);
		int next = sum;
		if (sum < 0)
		{
			memory.WriteUInt32(instance + StepOffset, unchecked((uint)FloatingPointMath.TruncateToInt32(-(double)step2)));
			memory.WriteUInt32(instance + CursorOffset, 0);
			memory.WriteUInt32(instance + DelayOffset, unchecked((uint)(30 * memory.ReadUInt16(instance + SpawnWordOffset))));
			CallSlot(instance, 0x6C, memory, host);
			next = unchecked((int)memory.ReadUInt32(instance + CursorOffset));
		}
		else
		{
			memory.WriteUInt32(instance + CursorOffset, unchecked((uint)sum));
		}
		int limit = unchecked((int)memory.ReadUInt32(instance + LimitOffset));
		if (next <= limit)
			return;
		int currentStep = unchecked((int)memory.ReadUInt32(instance + StepOffset));
		memory.WriteUInt32(instance + CursorOffset, unchecked((uint)limit));
		memory.WriteUInt32(instance + StepOffset, unchecked((uint)FloatingPointMath.TruncateToInt32(-(double)currentStep)));
		CallSlot(instance, 0x68, memory, host);
	}

	/// <summary>The 0x0063DC68 slot (thiscall): clears the four hit counters at +0xD8.</summary>
	[Original(0x0063DC68)]
	public static void ClearHitCounters(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		for (uint index = 0; index < HitCounterCount; index++)
			memory.WriteUInt32(instance + HitCountersOffset + index * 4, 0);
	}

	/// <summary>The 0x0063DC7C slot (thiscall, ret 4): sets the hit counter of the player slot at +0x1C of <paramref name="player"/> to 150, when the slot is 0 to 3.</summary>
	[Original(0x0063DC7C)]
	public static void ArmHitCounter(uint instance, uint player, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint slot = memory.ReadUInt16(player + 0x1C);
		if (slot < HitCounterCount)
			memory.WriteUInt32(instance + HitCountersOffset + slot * 4, HitCounterStart);
	}

	/// <summary>The 0x0063DC9C slot (thiscall, ret 4): when the hit counter of the player's slot is above zero, decrements it and returns 1; otherwise returns 0.</summary>
	[Original(0x0063DC9C)]
	public static int TryConsumeHit(uint instance, uint player, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint slot = memory.ReadUInt16(player + 0x1C);
		if (slot >= HitCounterCount)
			return 0;
		int counter = unchecked((int)memory.ReadUInt32(instance + HitCountersOffset + slot * 4));
		if (counter <= 0)
			return 0;
		memory.WriteUInt32(instance + HitCountersOffset + slot * 4, unchecked((uint)(counter - 1)));
		return 1;
	}

	/// <summary>
	/// The 0x0063D254 draw slot shared by the pair and blade classes (thiscall): draws the model with the motion at the frame, translated to the
	/// position and turned by the angle at +0x60 and the cursor at +0xD4.
	/// </summary>
	[Original(0x0063D254)]
	public static void Draw(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BeginDraw();
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.PushMatrix();
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + CursorOffset));
		host.DrawPosedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset), memory.ReadUInt32(instance + FrameOffset));
		host.PopMatrix();
		host.PopMatrix();
		host.EndDraw();
	}

	/// <summary>Calls the vtable slot at <paramref name="slot"/> of the object (the vtable is read at call time).</summary>
	internal static uint CallSlot(uint instance, uint slot, INativeMemory memory, IJungleNokogiriHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + slot), []);

	internal static byte[] ReadRecord(INativeMemory memory, uint address)
	{
		byte[] record = new byte[0x3C];
		for (uint offset = 0; offset < 0x3C; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan((int)offset), memory.ReadUInt32(address + offset));
		return record;
	}
}

/// <summary>
/// The single nokogiri object (vtable <c>0x00B2DE20</c>, object type 0x210): one model with a second animation at +0xFC, built by the factory at
/// <c>0x0063D134</c>.
/// </summary>
public static class JungleNokogiriObject
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B2DE20;

	/// <summary>The global holding the parent task passed to the constructor.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x10C;

	/// <summary>The first list of overlay node pointers (five entries) the draw callback compares against.</summary>
	public const uint OverlayNodesFirst = 0x00A8F1FC;

	/// <summary>The second list of overlay node pointers (five entries).</summary>
	public const uint OverlayNodesSecond = 0x00A8F210;

	private const uint OwnerSlotGlobal = 0x009C6A58;
	private const uint ColliderTable = 0x009C6960;
	private const uint ColliderStride = 0x58;
	private const uint UnsignedCorrection = 0x00934250;
	private const uint SelectorOffset = 0x70;
	private const uint VariantOffset = 0xF8;
	private const uint ReversedOffset = 0xF0;
	private const uint SecondModelOffset = 0xFC;
	private const uint SecondMotionOffset = 0x100;
	private const uint SecondFrameOffset = 0x104;
	private const uint SecondFrameStepOffset = 0x108;
	private const uint PositionOffset = 0x38;
	private const uint SwitchIdOffset = 0xE8;
	private const uint LocalPlayerGlobal = 0x00AAFCA0;

	/// <summary>The 0x0063D034 constructor (thiscall, ret 8): builds the base, applies the spawn setup, loads the animations and registers two colliders from the table of the variant.</summary>
	[Original(0x0063D034)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructAnimatedBase(instance, parent, spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.ApplySpawnSetup(instance);
		InitializeAnimation(instance, memory, host);
		host.InitializeColliders(instance, unchecked(ColliderTable + memory.ReadUInt32(instance + VariantOffset) * ColliderStride), 2);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>The 0x0063D134 factory (cdecl, one argument): allocates the object, runs <see cref="Construct"/> under the global parent task and returns it, or zero.</summary>
	[Original(0x0063D134)]
	public static uint Create(uint spawn, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>The 0x0063CFCC destructor (thiscall): stores the vtable, removes the object from the entity table, releases its colliders and runs the base destructor.</summary>
	[Original(0x0063CFCC)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyAnimatedBase(instance);
	}

	/// <summary>
	/// The 0x0063CEF0 animation initializer (thiscall): picks the variant (the selector float at +0x70 truncated and clamped to 0 or 1), loads its model and
	/// motion from archive entries 3 and 4 and the textures of entry 3, then the second model and motion of entry 2.
	/// </summary>
	[Original(0x0063CEF0)]
	public static void InitializeAnimation(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int variant = JungleNokogiriBase.ClampSelector(JungleNokogiriBase.ReadSingle(memory, instance + SelectorOffset));
		memory.WriteUInt32(instance + VariantOffset, (uint)variant);
		memory.WriteUInt32(instance + 0xC8, host.GetArchiveModel(3 + variant));
		memory.WriteUInt32(instance + 0xBC, host.GetArchiveMotion(3 + (int)memory.ReadUInt32(instance + VariantOffset)));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(3));
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xB8, 0x3F800000);
		memory.WriteUInt32(instance + SecondModelOffset, host.GetArchiveModel(2));
		memory.WriteUInt32(instance + SecondMotionOffset, host.GetArchiveMotion(2));
		memory.WriteUInt32(instance + SecondFrameOffset, 0);
		memory.WriteUInt32(instance + SecondFrameStepOffset, 0x3F800000);
	}

	/// <summary>The 0x0063CFC4 slot (thiscall): runs the spawn setup.</summary>
	[Original(0x0063CFC4)]
	public static void ApplySpawnSetup(uint instance, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.ApplySpawnSetup(instance);
	}

	/// <summary>
	/// The 0x0063CE0C step slot (thiscall): runs the shared animation step, advances the second animation's frame and wraps it past its last frame,
	/// then plays the sounds for table entries 2 and, in the reversed direction, 1 at the object's position.
	/// </summary>
	[Original(0x0063CE0C)]
	public static void StepAnimations(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		JungleNokogiriBase.StepAnimation(instance, memory, host);
		double frame = (double)JungleNokogiriBase.ReadSingle(memory, instance + SecondFrameOffset) + JungleNokogiriBase.ReadSingle(memory, instance + SecondFrameStepOffset);
		JungleNokogiriBase.WriteSingle(memory, instance + SecondFrameOffset, (float)frame);
		uint motion = memory.ReadUInt32(instance + SecondMotionOffset);
		if (!(JungleNokogiriBase.LastFrame(motion, UnsignedCorrection, memory) >= frame))
			JungleNokogiriBase.WriteSingle(memory, instance + SecondFrameOffset, 0.0f);
		host.PlayObjectSound(JungleNokogiriBase.GetSoundId(2, memory, host), instance, instance + PositionOffset, 0, 0);
		if (memory.ReadUInt32(instance + ReversedOffset) == 1)
			host.PlayObjectSound(JungleNokogiriBase.GetSoundId(1, memory, host), instance, instance + PositionOffset, 0, 0);
	}

	/// <summary>The 0x0063CEA4 slot (thiscall, ret 4): broadcasts the switch record <c>05 03 FFFF 0000 0000</c>, the low word of the switch id at +0xE8, the local player byte and <c>01</c>.</summary>
	[Original(0x0063CEA4)]
	public static void SendSwitchRecord(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		byte[] record = new byte[12];
		record[0] = 5;
		record[1] = 3;
		record[2] = 0xFF;
		record[3] = 0xFF;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), (ushort)memory.ReadUInt32(instance + SwitchIdOffset));
		record[10] = (byte)memory.ReadUInt32(LocalPlayerGlobal);
		record[11] = 1;
		host.SendSwitchRecord(record);
	}

	/// <summary>The 0x0063D120 slot (cdecl): the stripped debug text call with id 0x0013001E and the "&lt;- SELECT A MODEL" label.</summary>
	[Original(0x0063D120)]
	public static void DebugText(IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DebugText(0x0013001E, 0x00932158);
	}

	/// <summary>The 0x0063D0E0 draw callback (cdecl): begins the overlay pass for a node listed in either overlay node list and ends it for any other node.</summary>
	[Original(0x0063D0E0)]
	public static void SelectOverlay(uint node, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Contains(OverlayNodesSecond, node, memory) || Contains(OverlayNodesFirst, node, memory))
			host.BeginOverlay();
		else
			host.EndOverlay();
	}

	private static bool Contains(uint list, uint node, INativeMemory memory)
	{
		for (uint offset = 0; offset < 0x14; offset += 4)
			if (memory.ReadUInt32(list + offset) == node)
				return true;
		return false;
	}
}

/// <summary>
/// The nokogiri pair object (vtable <c>0x00B2DDA0</c>, object type 0x20F): a model that raises itself and spawns two blade children at +0x104 and
/// +0x108, built by the factory at <c>0x0063D688</c>.
/// </summary>
public static class JungleNokogiriPairObject
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B2DDA0;

	/// <summary>The global holding the parent task passed to the constructor.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x10C;

	/// <summary>The size of a blade child.</summary>
	public const int ChildSize = 0x108;

	private const uint OwnerSlotGlobal = 0x009C6A54;
	private const uint ColliderTable = 0x009C68A0;
	private const uint ColliderStride = 0x58;
	private const uint FiveGlobal = 0x00934284;
	private const uint TenGlobal = 0x00934280;
	private const uint LocalPlayerGlobal = 0x00AAFCA0;
	private const uint PlayerSlotGlobal = 0x00A9C4F4;
	private const uint SelectorOffset = 0x70;
	private const uint VariantOffset = 0xF8;
	private const uint LinkedValueOffset = 0xFC;
	private const uint CounterOffset = 0x100;
	private const uint FirstChildOffset = 0x104;
	private const uint SecondChildOffset = 0x108;
	private const uint CursorOffset = 0xD4;
	private const uint PositionOffset = 0x38;
	private const float StrikeRange = 100.0f;

	/// <summary>
	/// The 0x0063D468 constructor (thiscall, ret 8): builds the base, applies the spawn setup, loads the animation and registers two colliders, raises the
	/// object by 5.0, then builds two blade children from a copy of the spawn record raised by 10.0 and a further 5.0.
	/// </summary>
	[Original(0x0063D468)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructAnimatedBase(instance, parent, spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		ApplySpawnSetup(instance, memory, host);
		InitializeAnimation(instance, memory, host);
		host.InitializeColliders(instance, unchecked(ColliderTable + memory.ReadUInt32(instance + VariantOffset) * ColliderStride), 2);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		JungleNokogiriBase.WriteSingle(memory, instance + 0x3C, (float)((double)JungleNokogiriBase.ReadSingle(memory, FiveGlobal) + JungleNokogiriBase.ReadSingle(memory, instance + 0x3C)));
		double ten = JungleNokogiriBase.ReadSingle(memory, TenGlobal);
		byte[] record = JungleNokogiriBase.ReadRecord(memory, spawn);
		SetRecordHeight(record, (float)(ten + RecordHeight(record)));
		memory.WriteUInt32(instance + FirstChildOffset, CreateChild(instance, record, memory, host));
		SetRecordHeight(record, (float)((double)JungleNokogiriBase.ReadSingle(memory, FiveGlobal) + RecordHeight(record)));
		memory.WriteUInt32(instance + SecondChildOffset, CreateChild(instance, record, memory, host));
		return instance;
	}

	/// <summary>The 0x0063D688 factory (cdecl, one argument): allocates the object, runs <see cref="Construct"/> under the global parent task and returns it, or zero.</summary>
	[Original(0x0063D688)]
	public static uint Create(uint spawn, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	private static float RecordHeight(byte[] record) => BitConverter.ToSingle(record, 0x10);

	private static void SetRecordHeight(byte[] record, float value) => BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x10), value);

	private static uint CreateChild(uint instance, byte[] record, INativeMemory memory, IJungleNokogiriHost host)
	{
		uint child = host.Allocate(ChildSize);
		if (child == 0)
			return 0;
		JungleNokogiriBladeObject.Construct(child, instance, record, memory, host);
		return child;
	}

	/// <summary>The 0x0063D400 destructor (thiscall): stores the vtable, removes the object from the entity table, releases its colliders and runs the base destructor.</summary>
	[Original(0x0063D400)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyAnimatedBase(instance);
	}

	/// <summary>The 0x0063D30C animation initializer (thiscall): picks the variant (the selector float at +0x70 truncated and clamped to 0 or 1) and loads that archive entry's model and motion and the textures of entry 0.</summary>
	[Original(0x0063D30C)]
	public static void InitializeAnimation(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int variant = JungleNokogiriBase.ClampSelector(JungleNokogiriBase.ReadSingle(memory, instance + SelectorOffset));
		memory.WriteUInt32(instance + VariantOffset, (uint)variant);
		memory.WriteUInt32(instance + 0xC8, host.GetArchiveModel(variant));
		memory.WriteUInt32(instance + 0xBC, host.GetArchiveMotion((int)memory.ReadUInt32(instance + VariantOffset)));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(0));
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xB8, 0x3F800000);
	}

	/// <summary>The 0x0063D3B0 slot (thiscall): runs the spawn setup and copies the word at +0x6C to +0xFC.</summary>
	[Original(0x0063D3B0)]
	public static void ApplySpawnSetup(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ApplySpawnSetup(instance);
		memory.WriteUInt32(instance + LinkedValueOffset, memory.ReadUInt32(instance + 0x6C));
	}

	/// <summary>The 0x0063D3C8 step slot (thiscall): runs the shared animation step, then sets bit 0x100 of collider 1's flags (clears it while the direction flag at +0xF0 is 1).</summary>
	[Original(0x0063D3C8)]
	public static void StepColliders(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		JungleNokogiriBase.StepAnimation(instance, memory, host);
		if (memory.ReadUInt32(instance + 0xF0) != 1)
			host.SetColliderFlags(instance, 1, 0x100);
		else
			host.ClearColliderFlags(instance, 1, 0x100);
	}

	/// <summary>The 0x0063D664 slot (cdecl): the stripped debug text calls for the "&lt;- DAMAGE POWER" and "&lt;- SELECT A MODEL" labels.</summary>
	[Original(0x0063D664)]
	public static void DebugText(IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DebugText(0x0013001D, 0x009343D4);
		host.DebugText(0x0013001E, 0x00932158);
	}

	/// <summary>
	/// The 0x0063D2B8 hit slot (thiscall, ret 4): asks the target's vtable slot +0x60 to apply a hit of the difficulty-scaled strength (the object's slot +0x70
	/// scales the word at +0xFC), then sets bit 0x400 in the target's flags.
	/// </summary>
	[Original(0x0063D2B8)]
	public static void ApplyHit(uint instance, uint target, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float strength = host.CallVirtualFloat(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x70), [memory.ReadUInt32(instance + LinkedValueOffset)]);
		host.CallVirtualFloat(target, memory.ReadUInt32(memory.ReadUInt32(target) + 0x60), [instance, 0, BitConverter.SingleToUInt32Bits(strength), 0, 0xFFFFFFFF, 0xFFFFFFFF]);
		memory.WriteUInt32(target + 0x30, memory.ReadUInt32(target + 0x30) | 0x400);
	}

	/// <summary>
	/// The 0x0063DCD0 player slot (thiscall): in build mode 1 checks every player slot 0 to 3, otherwise the slot in the global at 0x00A9C4F4;
	/// a player of the local id that the slot +0x44 does not exclude and that is within 100.0 (measured with the angle turned by the cursor) is hit through slots +0x40 and +0x48.
	/// </summary>
	[Original(0x0063DCD0)]
	public static void StrikePlayers(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetBuildMode() != 1)
		{
			uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
			if (player != 0)
				StrikePlayer(instance, player, memory, host);
			return;
		}
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player != 0)
				StrikePlayer(instance, player, memory, host);
		}
	}

	private static void StrikePlayer(uint instance, uint player, INativeMemory memory, IJungleNokogiriHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x44), [player]) != 0)
			return;
		if (memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(LocalPlayerGlobal))
			return;
		uint saved = memory.ReadUInt32(instance + 0x60);
		memory.WriteUInt32(instance + 0x60, unchecked(memory.ReadUInt32(instance + CursorOffset) + saved));
		if (host.IsWithinRange(instance, player, StrikeRange) != 0)
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x40), [player]);
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x48), [player]);
		}
		memory.WriteUInt32(instance + 0x60, saved);
	}

	/// <summary>The 0x0063D248 slot (thiscall): clears the counter at +0x100.</summary>
	[Original(0x0063D248)]
	public static void ResetCounter(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance + CounterOffset, 0);
	}

	/// <summary>
	/// The 0x0063D1E0 slot (thiscall): counts up the counter at +0x100, passes the count on to the first child at 5 and to the second child at 10,
	/// and plays sound table entry 0 at the object's position.
	/// </summary>
	[Original(0x0063D1E0)]
	public static void CountStep(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint count = unchecked(memory.ReadUInt32(instance + CounterOffset) + 1);
		memory.WriteUInt32(instance + CounterOffset, count);
		if (count == 5)
		{
			uint child = memory.ReadUInt32(instance + FirstChildOffset);
			if (child != 0)
			{
				memory.WriteUInt32(child + CounterOffset, unchecked(memory.ReadUInt32(child + CounterOffset) + 1));
				count = memory.ReadUInt32(instance + CounterOffset);
			}
		}
		if (count == 10)
		{
			uint child = memory.ReadUInt32(instance + SecondChildOffset);
			if (child != 0)
				memory.WriteUInt32(child + CounterOffset, unchecked(memory.ReadUInt32(child + CounterOffset) + 1));
		}
		host.PlayObjectSound(JungleNokogiriBase.GetSoundId(0, memory, host), instance, instance + PositionOffset, 0, 0);
	}

	/// <summary>The 0x0063D1B0 slot (thiscall): copies the cursor at +0xD4 to +0xF8 of both children that exist.</summary>
	[Original(0x0063D1B0)]
	public static void PropagateCursor(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint child = memory.ReadUInt32(instance + FirstChildOffset);
		if (child != 0)
			memory.WriteUInt32(child + VariantOffset, memory.ReadUInt32(instance + CursorOffset));
		child = memory.ReadUInt32(instance + SecondChildOffset);
		if (child != 0)
			memory.WriteUInt32(child + VariantOffset, memory.ReadUInt32(instance + CursorOffset));
	}
}

/// <summary>The nokogiri blade object (vtable <c>0x00B2DD20</c>): the child of the pair object that moves along the track with a counter-limited step.</summary>
public static class JungleNokogiriBladeObject
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B2DD20;

	private const uint OwnerSlotGlobal = 0x009C6A5C;
	private const uint SelectorOffset = 0x70;
	private const uint VariantOffset = 0xFC;
	private const uint LinkedValueOffset = 0xF8;
	private const uint CounterOffset = 0x100;
	private const uint StateOffset = 0x104;
	private const uint LimitOffset = 0xCC;
	private const uint StepOffset = 0xD0;
	private const uint CursorOffset = 0xD4;

	/// <summary>The 0x0063D92C constructor (thiscall, ret 8): builds the base from a spawn record, runs the spawn setup through its vtable slot, loads the animation and clears the counter and state.</summary>
	[Original(0x0063D92C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructAnimatedBase(instance, parent, spawn);
		return ConstructAfterBase(instance, memory, host);
	}

	/// <summary>The 0x0063D92C constructor for a spawn record the pair object built on its own stack.</summary>
	internal static uint Construct(uint instance, uint parent, ReadOnlySpan<byte> spawnRecord, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructAnimatedBase(instance, parent, spawnRecord);
		return ConstructAfterBase(instance, memory, host);
	}

	private static uint ConstructAfterBase(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x34), []);
		InitializeAnimation(instance, memory, host);
		memory.WriteUInt32(instance + CounterOffset, 0);
		memory.WriteUInt32(instance + StateOffset, 0);
		return instance;
	}

	/// <summary>The 0x0063D8DC destructor (thiscall): stores the vtable and runs the base destructor.</summary>
	[Original(0x0063D8DC)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyAnimatedBase(instance);
	}

	/// <summary>The 0x0063D704 animation initializer (thiscall): picks the variant (the selector float at +0x70 truncated and clamped to 0 or 1), stores it at +0xFC and loads that archive entry's model and motion and the textures of entry 0.</summary>
	[Original(0x0063D704)]
	public static void InitializeAnimation(uint instance, INativeMemory memory, IJungleNokogiriHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int variant = JungleNokogiriBase.ClampSelector(JungleNokogiriBase.ReadSingle(memory, instance + SelectorOffset));
		memory.WriteUInt32(instance + VariantOffset, (uint)variant);
		memory.WriteUInt32(instance + 0xC8, host.GetArchiveModel(variant));
		memory.WriteUInt32(instance + 0xBC, host.GetArchiveMotion((int)memory.ReadUInt32(instance + VariantOffset)));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(0));
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xB8, 0x3F800000);
	}

	/// <summary>
	/// The 0x0063D7F0 step slot (thiscall): while idle, starts a run when the counter at +0x100 is positive (state 1, counter minus one, +0xF8 set to the limit);
	/// during a run, moves the cursor by the step, bouncing the step at zero (which ends the run) and at the limit.
	/// </summary>
	[Original(0x0063D7F0)]
	public static void Step(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint state = memory.ReadUInt32(instance + StateOffset);
		if (state == 0)
		{
			StartRun(instance, memory);
			return;
		}
		if (state != 1)
			return;
		int step = unchecked((int)memory.ReadUInt32(instance + StepOffset));
		int cursor = unchecked((int)memory.ReadUInt32(instance + CursorOffset) + step);
		if (cursor < 0)
		{
			memory.WriteUInt32(instance + StateOffset, 0);
			step = FloatingPointMath.TruncateToInt32(-(double)step);
			memory.WriteUInt32(instance + StepOffset, unchecked((uint)step));
			cursor = 0;
		}
		int limit = unchecked((int)memory.ReadUInt32(instance + LimitOffset));
		if (cursor > limit)
		{
			memory.WriteUInt32(instance + CursorOffset, unchecked((uint)limit));
			memory.WriteUInt32(instance + StepOffset, unchecked((uint)FloatingPointMath.TruncateToInt32(-(double)step)));
		}
		else
		{
			memory.WriteUInt32(instance + CursorOffset, unchecked((uint)cursor));
		}
	}

	/// <summary>The 0x0063D7A8 step slot (thiscall): like <see cref="Step"/> when idle, but during a run only adds the step to the cursor.</summary>
	[Original(0x0063D7A8)]
	public static void StepUnbounded(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint state = memory.ReadUInt32(instance + StateOffset);
		if (state == 0)
			StartRun(instance, memory);
		else if (state == 1)
			memory.WriteUInt32(instance + CursorOffset, unchecked(memory.ReadUInt32(instance + CursorOffset) + memory.ReadUInt32(instance + StepOffset)));
	}

	private static void StartRun(uint instance, INativeMemory memory)
	{
		int counter = unchecked((int)memory.ReadUInt32(instance + CounterOffset));
		if (counter <= 0)
			return;
		memory.WriteUInt32(instance + StateOffset, 1);
		memory.WriteUInt32(instance + CounterOffset, unchecked((uint)(counter - 1)));
		memory.WriteUInt32(instance + LinkedValueOffset, memory.ReadUInt32(instance + LimitOffset));
	}
}
