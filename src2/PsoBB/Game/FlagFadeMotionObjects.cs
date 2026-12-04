using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the flag gated motion object (<see cref="FlagGatedMotionObjects"/>) and the fade key motion object (<see cref="FadeKeyMotionObjects"/>) at <c>0x0065E294..0x0065F16F</c>.</summary>
public interface IFlagFadeMotionHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, the parent task, ret 4).</summary>
	void ConstructFieldEntity(uint instance, uint parent);

	/// <summary>0x007B4E84: removes the object from the field entity list (cdecl, one argument).</summary>
	void Unregister(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: installs <paramref name="count"/> collider entries read from the template table (thiscall, table and count, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl, one argument).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object with the field entity list (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B52C4: sets the bits of <paramref name="bits"/> in the flags of collider <paramref name="index"/> (thiscall, index and bits, ret 8).</summary>
	void SetColliderFlags(uint instance, uint index, uint bits);

	/// <summary>0x007B52EC: clears the bits of <paramref name="bits"/> in the flags of collider <paramref name="index"/> (thiscall, index and bits, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint index, uint bits);

	/// <summary>0x00816EEC: reads the state byte of the switch with the id <paramref name="id"/> (cdecl, one argument), returned in <c>al</c>.</summary>
	byte ReadSwitchState(uint id);

	/// <summary>0x007BA468: whether the object is within draw range (thiscall, two arguments, ret 8).</summary>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x0078EA50: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in parameter order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x0081A588: sets the texture frame of the model part at <paramref name="part"/> to <paramref name="frame"/> (cdecl, two arguments).</summary>
	void SetModelFrame(uint part, uint frame);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00831758: draws the model in <c>ecx</c> (thiscall).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00835F78: resets the texture slot tables (the caller passes <c>ecx</c> = 0).</summary>
	void ResetTextureSlots();

	/// <summary>0x0083603C: releases the texture slots in use.</summary>
	void ReleaseTextureSlots();

	/// <summary>0x0061120C: the ambient fade member constructor (thiscall).</summary>
	void ConstructFade(uint fade);

	/// <summary>0x006111BC: the ambient fade member destructor (thiscall).</summary>
	void DestroyFade(uint fade);

	/// <summary>0x00611408: resets the ambient fade member's range (thiscall).</summary>
	void ResetFade(uint fade);

	/// <summary>0x0061132C: steps the ambient fade member's alpha (thiscall).</summary>
	void StepFade(uint fade);

	/// <summary>0x00611374: whether the ambient fade member is still fading (thiscall); zero or one.</summary>
	uint IsFading(uint fade);

	/// <summary>0x006113A0: updates the ambient fade member's range against a position (thiscall, the position, ret 4); returns its <c>eax</c>.</summary>
	uint UpdateFadeRange(uint fade, uint position);

	/// <summary>0x0062998C: the ancient key base constructor (thiscall, the parent task, ret 4).</summary>
	void ConstructKeyBase(uint instance, uint parent);

	/// <summary>0x00629718: applies the spawn record through the key base (thiscall, the spawn record, ret 4).</summary>
	void ApplyKeySpawnData(uint instance, uint spawn);

	/// <summary>0x006296C8: the ancient key base destructor (thiscall).</summary>
	void DestroyKeyBase(uint instance);

	/// <summary>0x00629A64: normalizes the key id of the ancient key base (thiscall).</summary>
	void NormalizeKeyId(uint instance);

	/// <summary>0x00629814: the key base function that runs the object's virtual at +0x50 (thiscall).</summary>
	void RunKeySlot20(uint instance);

	/// <summary>0x0062981C: the key base function that runs the object's virtual at +0x54 (thiscall).</summary>
	void RunKeySlot21(uint instance);

	/// <summary>0x006587B8: runs the virtual at vtable slot 0x58 of the object (thiscall).</summary>
	void RunUpdateSlot(uint instance);

	/// <summary>0x0061CDB0: the debug print, a native no-op (cdecl, flags and format).</summary>
	void PrintDebug(uint flags, uint format);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, flags 1, ret 4).</summary>
	void DeleteArchive(uint archive);

	/// <summary>0x008009DC: loads a texture archive by name (cdecl, one argument); returns its texture list.</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a loaded texture archive (cdecl, one argument).</summary>
	void ReleaseTextureArchive(uint textures);

	/// <summary>0x0078E9B0: runs the model walker on a model with a value (cdecl, two arguments); returns its result, zero for no model.</summary>
	uint WalkModel(uint model, uint value);

	/// <summary>0x0066F3D4: creates the animator (cdecl, mode, model and count); returns it.</summary>
	uint CreateAnimator(uint mode, uint model, uint count);

	/// <summary>0x00807AC0: the current operation mode (cdecl).</summary>
	uint GetOperationMode();

	/// <summary>0x00807DE4: whether the current operation mode maps to category 6 (cdecl); zero or one.</summary>
	uint IsOperationModeCategory6();
}

/// <summary>The flag gated motion object (vtable <c>0x00B332D8</c>): it plays a motion until the switch of its id (+0xBA) is set, holds still with its collider off, and plays again once the switch is released.</summary>
public static class FlagGatedMotionObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B332D8;

	/// <summary>The vtable slot the constructor calls with the spawn record.</summary>
	public const uint SpawnRecordSlotAddress = 0x00B332EC;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C8698;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The model archive and texture list globals.</summary>
	public const uint ArchiveGlobal = 0x00A8F9B8, TexturesGlobal = 0x00A8F9BC;

	/// <summary>The motion step per frame (float), the unsigned conversion table of the frame limit (two floats), the table of the four frame words and the draw-range mode word.</summary>
	public const uint FrameStepGlobal = 0x00938C8C, UnsignedFixupTable = 0x00938C70, FrameWordTable = 0x00938C7C, DrawRangeModeGlobal = 0x00A16380;

	/// <summary>The camera pointer the draw check measures from.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The collider template table of the even variant; the odd variant's is 220 bytes further.</summary>
	public const uint ColliderTable = 0x009C84E0;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>The 0x0065E294 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E294)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFlagFadeMotionHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0065E2B8 destructor: stores the vtable, unregisters the entity, releases its colliders and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E2B8)]
	public static void Destroy(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>
	/// The 0x0065E320 draw check (vtable slot 0x24, two float arguments passed through, ret 8): while the draw-range mode word is 1 it returns the signed word at +0x1E. Otherwise it stores 1 there and returns 1
	/// when the square of the second argument exceeds the planar squared distance to the camera, else it returns the draw range check of the same arguments.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (raw float bits).</param>
	/// <param name="second">The second argument (raw float bits).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The check result.</returns>
	[Original(0x0065E320)]
	public static uint CheckDrawRange(uint instance, uint first, uint second, INativeMemory memory, IFlagFadeMotionHost host)
	{
		if (memory.ReadUInt32(DrawRangeModeGlobal) == 1)
			return unchecked((uint)(int)(short)memory.ReadUInt16(instance + 0x1E));
		double distance = host.PlanarDistanceSquared(instance + 0x38, memory.ReadUInt32(CameraGlobal) + 0x178);
		double reach = F(second);
		if (reach * reach > distance)
		{
			memory.WriteUInt16(instance + 0x1E, 1);
			return 1;
		}

		return host.CheckDraw(instance, first, second);
	}

	/// <summary>The 0x0065E388 update (vtable slot 1): runs <see cref="AdvanceMotion"/> in state 0 and <see cref="WaitForSwitchRelease"/> in state 1 (+0xAC), and nothing in any other state.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E388)]
	public static void Update(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		uint state = memory.ReadUInt32(instance + 0xAC);
		if (state == 0)
			AdvanceMotion(instance, memory, host);
		else if (state == 1)
			WaitForSwitchRelease(instance, memory, host);
	}

	/// <summary>The 0x0065E3A4 hold state: once the switch of the id at +0xBA reads 0 it sets bit 0 of the flags of collider 0 and returns to state 0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E3A4)]
	public static void WaitForSwitchRelease(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		if (host.ReadSwitchState(memory.ReadUInt16(instance + 0xBA)) != 0)
			return;
		host.SetColliderFlags(instance, 0, 1);
		memory.WriteUInt32(instance + 0xAC, 0);
	}

	/// <summary>
	/// The 0x0065E3D4 play state: adds the step to the frame at +0xB0 (stored as a float) and zeroes it when the unsigned frame count of the motion at +0xC4 (word +4, minus 1) is not at or above the unrounded sum.
	/// When the switch of the id at +0xBA then reads 1 it clears bit 0 of the flags of collider 0 and enters state 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E3D4)]
	public static void AdvanceMotion(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		uint motion = memory.ReadUInt32(instance + 0xC4);
		double frame = (double)F(memory.ReadUInt32(FrameStepGlobal)) + F(memory.ReadUInt32(instance + 0xB0));
		memory.WriteUInt32(instance + 0xB0, BitConverter.SingleToUInt32Bits((float)frame));
		int last = unchecked((int)memory.ReadUInt32(motion + 4) - 1);
		double limit = (double)last + F(memory.ReadUInt32(UnsignedFixupTable + (uint)(last >>> 31) * 4));
		if (!(limit >= frame))
			memory.WriteUInt32(instance + 0xB0, 0);
		if (host.ReadSwitchState(memory.ReadUInt16(instance + 0xBA)) != 1)
			return;
		host.ClearColliderFlags(instance, 0, 1);
		memory.WriteUInt32(instance + 0xAC, 1);
	}

	/// <summary>
	/// The 0x0065E450 draw (vtable slot 2): runs the draw check (slot 0x24, 300.0 and 60.0) and, when it passes, state 0 sets the texture frame (word +0xB8) of the twelve parts at +0xC8 and draws the model at +0xC0
	/// and the model at +0xBC posed by the motion at +0xC4 at the frame +0xB0, while state 1 runs <see cref="DrawStatic"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E450)]
	public static void Draw(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		uint slot = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
		if (host.CallVirtual(instance, slot, [0x43960000, 0x42700000]) == 0)
			return;
		uint state = memory.ReadUInt32(instance + 0xAC);
		if (state == 0)
		{
			for (uint index = 0; index < 12; index++)
				host.SetModelFrame(memory.ReadUInt32(instance + 0xC8 + index * 4), memory.ReadUInt16(instance + 0xB8));
			host.BindTextures(memory.ReadUInt32(TexturesGlobal));
			host.PushMatrix();
			host.TranslateByVector(instance + 0x38);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.DrawModel(memory.ReadUInt32(instance + 0xC0));
			host.DisableRenderState();
			host.DrawPosedModel(memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xC4), memory.ReadUInt32(instance + 0xB0));
			host.RestoreRenderState();
			host.PopMatrix();
		}
		else if (state == 1)
		{
			DrawStatic(instance, memory, host);
		}
	}

	/// <summary>The 0x0065E508 hold-state draw: binds the textures and draws the model at +0xC0 at the object's position and heading (+0x60).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E508)]
	public static void DrawStatic(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(memory.ReadUInt32(instance + 0xC0));
		host.PopMatrix();
	}

	/// <summary>The 0x0065E540 factory (cdecl, one argument): allocates 0xF8 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0065E540)]
	public static uint Create(uint spawn, INativeMemory memory, IFlagFadeMotionHost host)
	{
		uint block = host.Allocate(0xF8);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x0065E5BC constructor (thiscall, parent and spawn record, ret 8): runs the field entity base constructor, stores the vtable and type name, applies the spawn record through the vtable, keeps the low word of +0x84 as the switch id (+0xBA)
	/// and the truncated float at +0x68 clamped to 0..3 as the index of the frame word (+0xB8). It takes the models and motion of the archive for the variant (+0x8C bit 0), collects the part ids of the first model into +0xC8..+0xF4,
	/// installs five colliders from the variant's table (220 bytes per signed remainder of +0x8C by 2), sets bit 30 of +0x30, registers the object and updates the collider centers; returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065E5BC)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFlagFadeMotionHost host)
	{
		host.ConstructFieldEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		uint switchId = memory.ReadUInt32(instance + 0x84);
		int index = FloatingPointMath.TruncateToInt32(F(memory.ReadUInt32(instance + 0x68)));
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt16(instance + 0xBA, unchecked((ushort)switchId));
		memory.WriteUInt32(instance + 0xB0, 0);
		if (!(index >= 0))
			index = 0;
		if (!(index <= 3))
			index = 3;
		memory.WriteUInt16(instance + 0xB8, memory.ReadUInt16(FrameWordTable + (uint)index * 2));
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if ((memory.ReadUInt32(instance + 0x8C) & 1) == 0)
		{
			memory.WriteUInt32(instance + 0xBC, host.GetArchiveModel(archive, 4));
			memory.WriteUInt32(instance + 0xC0, host.GetArchiveModel(archive, 5));
			memory.WriteUInt32(instance + 0xC4, host.GetArchiveMotion(archive, 2));
		}
		else
		{
			memory.WriteUInt32(instance + 0xBC, host.GetArchiveModel(archive, 6));
			memory.WriteUInt32(instance + 0xC0, host.GetArchiveModel(archive, 7));
			memory.WriteUInt32(instance + 0xC4, host.GetArchiveMotion(archive, 3));
		}

		for (uint offset = 0xC8; offset <= 0xF4; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
		uint part = memory.ReadUInt32(memory.ReadUInt32(instance + 0xBC) + 0x2C);
		uint count = 0;
		if (part != 0)
		{
			do
			{
				memory.WriteUInt32(instance + 0xC8 + count * 4, memory.ReadUInt32(part + 4));
				part = memory.ReadUInt32(part + 0x30);
				count++;
			}
			while (part != 0 && count < 0xC);
		}

		int remainder = unchecked((int)memory.ReadUInt32(instance + 0x8C)) % 2;
		host.InitializeColliders(instance, unchecked((uint)((int)ColliderTable + remainder * 220)), 5);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
		host.UpdateColliderCenters(instance);
		return instance;
	}
}

/// <summary>The fade key motion object (vtable <c>0x00B333E0</c>): an ancient key subclass with an ambient fade member (+0xF0) that draws two models posed by motions, with its resource loader and release, tuning initializer and frame steps.</summary>
public static class FadeKeyMotionObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B333E0;

	/// <summary>The type name global the constructor stores at +4, and the collider template it installs.</summary>
	public const uint TypeNameGlobal = 0x009C86F8, ColliderTable = 0x009C86FC;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The three tuning floats <see cref="InitializeTuning"/> stores.</summary>
	public const uint TuningFirstGlobal = 0x00A8F9CC, TuningSecondGlobal = 0x00A8F9D0, TuningThirdGlobal = 0x00A8F9D4;

	/// <summary>The animator, the word the loader clears after creating it, and the result of the model walker.</summary>
	public const uint AnimatorGlobal = 0x00A8F9DC, ClearedWordGlobal = 0x00A8F9D8, WalkedModelGlobal = 0x00A8F9EC;

	/// <summary>The three part ids read from the first model, and the texture list.</summary>
	public const uint TextureFramesGlobal = 0x00A8F9E0, TexturesGlobal = 0x00A8F9F0;

	/// <summary>The two motions, the two models and the archive.</summary>
	public const uint FirstMotionGlobal = 0x00A8F9F4, SecondMotionGlobal = 0x00A8F9F8, FirstModelGlobal = 0x00A8F9FC, SecondModelGlobal = 0x00A8FA00, ArchiveGlobal = 0x00A8FA04;

	/// <summary>The loader records of the archive for the normal and the alternate variant, and the three texture archive names (session state 3, other, alternate).</summary>
	public const uint LoaderRecord = 0x009C86BC, AlternateLoaderRecord = 0x009C86E8, TextureNameSession3 = 0x00938DB0, TextureNameDefault = 0x00938DC8, TextureNameAlternate = 0x00938D98;

	/// <summary>The session state global the loader compares with 3, and the render flags word the draw raises bit 24 of.</summary>
	public const uint SessionStateGlobal = 0x00A9CD68, RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The unsigned conversion tables of the two frame limits (two floats each), the frame word table, the depth step and the debug format.</summary>
	public const uint WrapFixupTable = 0x00938CA0, ClampFixupTable = 0x00938C98, FrameWordTable = 0x00938CCC, DepthStepGlobal = 0x00938CDC, KeyFormat = 0x00938C5C;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static uint VirtualSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>The 0x0065E7EC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E7EC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFlagFadeMotionHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0065E810 destructor: stores the vtable, unregisters the entity, releases its colliders, destroys the fade member at +0xF0 and runs the key base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E810)]
	public static void Destroy(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyFade(instance + 0xF0);
		host.DestroyKeyBase(instance);
	}

	/// <summary>The 0x0065E88C update: steps the fade member, runs the update slot and adds the depth step (0x00938CDC) to the float at +0x110.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E88C)]
	public static void Update(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		host.StepFade(instance + 0xF0);
		host.RunUpdateSlot(instance);
		float depth = (float)((double)ReadSingle(memory, DepthStepGlobal) + ReadSingle(memory, instance + 0x110));
		memory.WriteUInt32(instance + 0x110, BitConverter.SingleToUInt32Bits(depth));
	}

	/// <summary>
	/// The 0x0065E8B8 draw (vtable slot 2): runs the draw check (slot 0x24, 400.0 and 20.0) and, when it passes and the fade member's range update returns non-zero, draws the models, wrapped in the fade member's virtuals +0x18 and +0x1C while it is fading.
	/// The draw raises bit 24 of the render flags, sets the three part frames (word +0xE8), binds the textures, drives the animator through its virtuals +4 (the truncated float +0x110), +0xC and +0x10, and draws the model pair for the state at +0xD4 (0 or 1).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E8B8)]
	public static void Draw(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		if (host.CallVirtual(instance, VirtualSlot(memory, instance, 0x24), [0x43C80000, 0x41A00000]) == 0)
			return;
		uint fade = instance + 0xF0;
		if (host.UpdateFadeRange(fade, instance + 0x38) == 0)
			return;
		if (host.IsFading(fade) != 0)
		{
			host.CallVirtual(fade, VirtualSlot(memory, fade, 0x18), []);
			DrawModels(instance, memory, host);
			host.CallVirtual(fade, VirtualSlot(memory, fade, 0x1C), []);
		}
		else
		{
			DrawModels(instance, memory, host);
		}
	}

	/// <summary>The shared body of <see cref="Draw"/> between the render flag raise and clear.</summary>
	private static void DrawModels(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) | 0x1000000);
		for (uint index = 0; index < 0xC; index += 4)
			host.SetModelFrame(memory.ReadUInt32(TextureFramesGlobal + index), memory.ReadUInt16(instance + 0xE8));
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		uint animator = memory.ReadUInt32(AnimatorGlobal);
		if (animator != 0)
		{
			int frame = FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + 0x110));
			host.CallVirtual(animator, VirtualSlot(memory, animator, 4), [0, unchecked((uint)(int)(short)frame)]);
			animator = memory.ReadUInt32(AnimatorGlobal);
		}

		if (animator != 0)
		{
			host.ResetTextureSlots();
			uint held = memory.ReadUInt32(AnimatorGlobal);
			host.CallVirtual(held, VirtualSlot(memory, held, 0xC), [5]);
		}

		uint state = memory.ReadUInt32(instance + 0xD4);
		if (state == 0)
		{
			host.PushMatrix();
			host.TranslateByVector(instance + 0x38);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.DrawModel(memory.ReadUInt32(SecondModelGlobal));
			host.DisableRenderState();
			host.DrawPosedModel(memory.ReadUInt32(FirstModelGlobal), memory.ReadUInt32(FirstMotionGlobal), memory.ReadUInt32(instance + 0xB0));
			host.RestoreRenderState();
			host.PopMatrix();
		}
		else if (state == 1)
		{
			host.PushMatrix();
			host.TranslateByVector(instance + 0x38);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.DrawPosedModel(memory.ReadUInt32(SecondModelGlobal), memory.ReadUInt32(SecondMotionGlobal), memory.ReadUInt32(instance + 0xEC));
			host.DisableRenderState();
			host.DrawPosedModel(memory.ReadUInt32(FirstModelGlobal), memory.ReadUInt32(FirstMotionGlobal), memory.ReadUInt32(instance + 0xB0));
			host.RestoreRenderState();
			host.PopMatrix();
		}

		uint finished = memory.ReadUInt32(AnimatorGlobal);
		if (finished != 0)
		{
			host.CallVirtual(finished, VirtualSlot(memory, finished, 0x10), []);
			host.ReleaseTextureSlots();
		}

		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) & 0xFEFFFFFF);
	}

	/// <summary>The 0x0065EBEC slot 0x60 handler: normalizes the key id, clamps the id (+0x8C) to a positive value or zero and keeps the frame word of its low two bits at +0xE8, then prints the debug line.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065EBEC)]
	public static void RefreshFrameWord(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		host.NormalizeKeyId(instance);
		int id = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		if (!(id > 0))
			id = 0;
		memory.WriteUInt32(instance + 0x8C, unchecked((uint)id));
		memory.WriteUInt16(instance + 0xE8, memory.ReadUInt16(FrameWordTable + (uint)(id & 3) * 2));
		host.PrintDebug(0x130022, KeyFormat);
	}

	/// <summary>The 0x0065EC30 release: deletes the animator (virtual slot 0 with flags 1) and the archive when they exist, releases the texture archive (also when none is loaded) and clears the globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065EC30)]
	public static void ReleaseResources(INativeMemory memory, IFlagFadeMotionHost host)
	{
		uint animator = memory.ReadUInt32(AnimatorGlobal);
		if (animator != 0)
		{
			host.CallVirtual(animator, VirtualSlot(memory, animator, 0), [1]);
			memory.WriteUInt32(AnimatorGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}

		host.ReleaseTextureArchive(memory.ReadUInt32(TexturesGlobal));
		memory.WriteUInt32(TexturesGlobal, 0);
	}

	/// <summary>The 0x0065EC80 factory (cdecl, one argument): allocates 0x114 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0065EC80)]
	public static uint Create(uint spawn, INativeMemory memory, IFlagFadeMotionHost host)
	{
		uint block = host.Allocate(0x114);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x0065ECFC constructor (thiscall, parent and spawn record, ret 8): runs the key base constructor, stores the vtable, constructs the fade member (+0xF0), stores the type name, applies the spawn record, sets the step (+0xB8) to 2.0 and the second frame (+0xEC) to 0,
	/// clamps the id (+0x8C) to a positive value or zero and keeps its frame word at +0xE8. It installs one collider, sets bit 30 of +0x30, registers the object, resets the fade member and sets +0x10C to 290.0 and +0x110 to 0; returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065ECFC)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFlagFadeMotionHost host)
	{
		host.ConstructKeyBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		host.ConstructFade(instance + 0xF0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.ApplyKeySpawnData(instance, spawn);
		int id = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		memory.WriteUInt32(instance + 0xB8, 0x40000000);
		memory.WriteUInt32(instance + 0xEC, 0);
		if (!(id > 0))
			id = 0;
		memory.WriteUInt32(instance + 0x8C, unchecked((uint)id));
		memory.WriteUInt16(instance + 0xE8, memory.ReadUInt16(FrameWordTable + (uint)(id & 3) * 2));
		host.InitializeColliders(instance, ColliderTable, 1);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
		host.ResetFade(instance + 0xF0);
		memory.WriteUInt32(instance + 0x10C, 0x43910000);
		memory.WriteUInt32(instance + 0x110, 0);
		return instance;
	}

	/// <summary>The 0x0065EE00 step (vtable slot 0x3C): adds the step (+0xB8) to the frame (+0xB0, stored as a float) and zeroes it when the unsigned frame count of the first motion is not at or above the unrounded sum, then runs the virtual at vtable slot 0x48.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065EE00)]
	public static void StepWrapping(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		uint motion = memory.ReadUInt32(FirstMotionGlobal);
		double frame = (double)ReadSingle(memory, instance + 0xB0) + ReadSingle(memory, instance + 0xB8);
		memory.WriteUInt32(instance + 0xB0, BitConverter.SingleToUInt32Bits((float)frame));
		int last = unchecked((int)memory.ReadUInt32(motion + 4) - 1);
		double limit = (double)last + F(memory.ReadUInt32(WrapFixupTable + (uint)(last >>> 31) * 4));
		if (!(limit >= frame))
			memory.WriteUInt32(instance + 0xB0, 0);
		host.CallVirtual(instance, VirtualSlot(memory, instance, 0x48), []);
	}

	/// <summary>The 0x0065EE4C step (vtable slot 0x38): adds the step (+0xB8) to both frames (+0xB0 and +0xEC, each stored as a float) and holds each at the unsigned frame count of its motion when the unrounded sum is above it (a NaN sum is held there too).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065EE4C)]
	public static void StepClamping(uint instance, INativeMemory memory)
	{
		uint first = memory.ReadUInt32(FirstMotionGlobal);
		double step = ReadSingle(memory, instance + 0xB8);
		double firstFrame = (double)ReadSingle(memory, instance + 0xB0) + step;
		memory.WriteUInt32(instance + 0xB0, BitConverter.SingleToUInt32Bits((float)firstFrame));
		double secondFrame = (double)ReadSingle(memory, instance + 0xEC) + step;
		memory.WriteUInt32(instance + 0xEC, BitConverter.SingleToUInt32Bits((float)secondFrame));
		int firstLast = unchecked((int)memory.ReadUInt32(first + 4) - 1);
		double firstLimit = (double)firstLast + F(memory.ReadUInt32(ClampFixupTable + (uint)(firstLast >>> 31) * 4));
		double firstHeld = !(firstLimit >= firstFrame) ? firstLimit : firstFrame;
		memory.WriteUInt32(instance + 0xB0, BitConverter.SingleToUInt32Bits((float)firstHeld));
		uint second = memory.ReadUInt32(SecondMotionGlobal);
		int secondLast = unchecked((int)memory.ReadUInt32(second + 4) - 1);
		double secondLimit = (double)secondLast + F(memory.ReadUInt32(ClampFixupTable + (uint)(secondLast >>> 31) * 4));
		double secondHeld = !(secondLimit >= secondFrame) ? secondLimit : secondFrame;
		memory.WriteUInt32(instance + 0xEC, BitConverter.SingleToUInt32Bits((float)secondHeld));
	}

	/// <summary>The 0x0065EEDC function (vtable slot 0x44): runs the key base function for the virtual at +0x54, then clears the frames at +0xB0 and +0xEC.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065EEDC)]
	public static void RewindAfterSlot21(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		host.RunKeySlot21(instance);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xEC, 0);
	}

	/// <summary>The 0x0065EEFC function (vtable slot 0x40): runs the key base function for the virtual at +0x50, then clears the frames at +0xB0 and +0xEC.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065EEFC)]
	public static void RewindAfterSlot20(uint instance, INativeMemory memory, IFlagFadeMotionHost host)
	{
		host.RunKeySlot20(instance);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xEC, 0);
	}

	/// <summary>The 0x0065EF1C initializer of the three tuning floats (1.0, 8.0, 1.5 at 0x00A8F9CC, 0x00A8F9D0 and 0x00A8F9D4).</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065EF1C)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The 0x0065EF3C resource loader: constructs the archive (mode 5) from the alternate record and loads the alternate texture archive for operation mode 0x1C, 0x1D or category 6, otherwise from the normal record and the texture archive for session state 3 or not.
	/// It stores a zero archive when the allocation failed and goes on to ask it for its models and motions like the original, collects up to three part ids of the first model, runs the model walker on the second model with 3 and creates the animator (mode 1, five entries) from its result.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065EF3C)]
	public static void LoadResources(INativeMemory memory, IFlagFadeMotionHost host)
	{
		memory.WriteUInt32(ArchiveGlobal, 0);
		uint mode = host.GetOperationMode();
		bool alternate = host.IsOperationModeCategory6() == 1 || mode == 0x1C || mode == 0x1D;
		uint block = host.New(0x440);
		uint archive = 0;
		if (block != 0)
		{
			host.LoadBml(block, 5, alternate ? AlternateLoaderRecord : LoaderRecord);
			archive = block;
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		uint name = alternate ? TextureNameAlternate : memory.ReadUInt32(SessionStateGlobal) == 3 ? TextureNameSession3 : TextureNameDefault;
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(name));
		memory.WriteUInt32(FirstModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(SecondModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1));
		memory.WriteUInt32(FirstMotionGlobal, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0));
		uint secondMotion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 1);
		uint part = memory.ReadUInt32(memory.ReadUInt32(FirstModelGlobal) + 0x2C);
		memory.WriteUInt32(SecondMotionGlobal, secondMotion);
		memory.WriteUInt32(TextureFramesGlobal, 0);
		memory.WriteUInt32(TextureFramesGlobal + 4, 0);
		memory.WriteUInt32(TextureFramesGlobal + 8, 0);
		if (part != 0)
		{
			memory.WriteUInt32(TextureFramesGlobal, memory.ReadUInt32(part + 4));
			part = memory.ReadUInt32(part + 0x30);
			uint index = 1;
			while (part != 0 && index < 3)
			{
				memory.WriteUInt32(TextureFramesGlobal + index * 4, memory.ReadUInt32(part + 4));
				part = memory.ReadUInt32(part + 0x30);
				index++;
			}
		}

		uint walked = host.WalkModel(memory.ReadUInt32(SecondModelGlobal), 3);
		memory.WriteUInt32(AnimatorGlobal, 0);
		memory.WriteUInt32(WalkedModelGlobal, walked);
		memory.WriteUInt32(AnimatorGlobal, host.CreateAnimator(1, walked, 5));
		memory.WriteUInt32(ClearedWordGlobal, 0);
	}
}
