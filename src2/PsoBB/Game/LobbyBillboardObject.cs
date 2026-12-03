using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the lobby billboard object (<see cref="LobbyBillboardObject"/>); matrix operations act on the matrix stack head.</summary>
public interface ILobbyBillboardHost : INativeObjectHost
{
	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name string's address.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyObjectBase(uint instance);

	/// <summary>0x004F7C84: the pause check (cdecl); the update ignores its result.</summary>
	/// <returns>The check result.</returns>
	int IsPaused();

	/// <summary>0x00670FB8: the lobby event number (cdecl, no arguments).</summary>
	/// <returns>The event number.</returns>
	uint GetLobbyEvent();

	/// <summary>0x00508D4C: sets the parameter of an effect record (thiscall, one argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="parameter">The parameter.</param>
	void SetEffectParameter(uint effect, uint parameter);

	/// <summary>0x00508DB8: moves an effect record to a position (thiscall, one pointer argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="position">The three raw float dwords of the position.</param>
	void MoveEffect(uint effect, ReadOnlySpan<uint> position);

	/// <summary>0x00508F48: hides an effect record by setting bit 0 of its word +0x2C (thiscall).</summary>
	/// <param name="effect">The effect record.</param>
	void HideEffect(uint effect);

	/// <summary>0x00509580: shows an effect record by clearing bit 0 of its word +0x2C (thiscall).</summary>
	/// <param name="effect">The effect record.</param>
	void ShowEffect(uint effect);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments (the callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The slot's function address.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00830CD8 (thiscall with <c>ecx</c> zero): sets the matrix stack head to identity.</summary>
	void SetStackHeadIdentity();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates the matrix stack head around the vertical axis (<c>ecx</c> zero, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint angle);

	/// <summary>0x00830AA0 (<c>ecx</c> zero, point in <c>edx</c> and pushed, ret 4): transforms a point by the matrix stack head in place.</summary>
	/// <param name="point">The three raw float dwords of the point, transformed in place.</param>
	void TransformPoint(Span<uint> point);

	/// <summary>0x0082FA0C: scales the matrix stack head by three raw float factors (<c>ecx</c> zero, three stack arguments, ret 12).</summary>
	/// <param name="x">The first factor.</param>
	/// <param name="y">The second factor.</param>
	/// <param name="z">The third factor.</param>
	void ScaleMatrix(uint x, uint y, uint z);

	/// <summary>0x00835F78 (thiscall with <c>ecx</c> zero): enters the draw state.</summary>
	void BeginDrawState();

	/// <summary>0x0083603C: leaves the draw state.</summary>
	void EndDrawState();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x005B8610 (thiscall on the archive, one argument, ret 4): the model of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638 (thiscall on the archive, one argument, ret 4): the motion record <paramref name="index"/> of the archive.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The motion index.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, one raw float argument, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The raw float frame.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);
}

/// <summary>
/// The lobby billboard object (vtable <c>0x00B35EA8</c>): a model that fades out, switches its animation to the one for the current lobby event, fades back in
/// and steps its motion frame, with two attached effect records at +0xD8 and +0xDC.
/// </summary>
public static class LobbyBillboardObject
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B35EA8;

	/// <summary>The name of the billboard texture archive.</summary>
	public const uint BillboardTextureName = 0x0093A424;

	/// <summary>The name of the main lobby texture archive.</summary>
	public const uint MainTextureName = 0x0093A3C0;

	/// <summary>The global holding the billboard texture list.</summary>
	public const uint BillboardTexturesGlobal = 0x00A8FDDC;

	/// <summary>The global holding the main lobby texture list.</summary>
	public const uint MainTexturesGlobal = 0x00A8FDE8;

	/// <summary>The global holding the first draw-state object.</summary>
	public const uint FirstStateObjectGlobal = 0x00A8FDF0;

	/// <summary>The global holding the second draw-state object.</summary>
	public const uint SecondStateObjectGlobal = 0x00A8FDF4;

	/// <summary>The global holding the area the draw-state objects were last synchronized with.</summary>
	public const uint SyncedAreaGlobal = 0x00A8FE00;

	/// <summary>The global holding the texture list the object is drawn with.</summary>
	public const uint TexturesGlobal = 0x00A8FE04;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FE08;

	/// <summary>The global holding the current area.</summary>
	public const uint AreaGlobal = 0x00A9C4EC;

	/// <summary>The table of motion numbers indexed by the animation number (5 means no motion).</summary>
	public const uint MotionTable = 0x0093A4C0;

	/// <summary>The two floats added to an unsigned-corrected frame count: 0.0 and 4294967296.0.</summary>
	public const uint UnsignedFixTable = 0x0093A508;

	/// <summary>The float 1.0 the frame advance adds.</summary>
	public const uint FrameStepGlobal = 0x0093A520;

	/// <summary>The float -1.0 added to the frame count to get the last frame.</summary>
	public const uint LastFrameOffsetGlobal = 0x0093A524;

	/// <summary>The float 0.0 the fade-out progress is compared with.</summary>
	public const uint FadeOutLimitGlobal = 0x0093A530;

	/// <summary>The float -0.1 added to the progress while fading out.</summary>
	public const uint FadeOutStepGlobal = 0x0093A534;

	/// <summary>The float 1.0 the fade-in progress is compared with.</summary>
	public const uint FadeInLimitGlobal = 0x0093A538;

	/// <summary>The float 0.1 added to the progress while fading in.</summary>
	public const uint FadeInStepGlobal = 0x0093A53C;

	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the vertical angle.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the motion frame float.</summary>
	public const uint FrameOffset = 0xB0;

	/// <summary>The offset of the two floats passed to the in-view virtual (+0x24).</summary>
	public const uint ViewArgumentsOffset = 0xC0;

	/// <summary>The offset of the fade state (0 fading out, 1 fading in, 2 steady).</summary>
	public const uint StateOffset = 0xC8;

	/// <summary>The offset of the lobby event the animation was chosen for.</summary>
	public const uint EventOffset = 0xCC;

	/// <summary>The offset of the current animation number (a word).</summary>
	public const uint AnimationOffset = 0xD0;

	/// <summary>The offset of the default animation number (a word).</summary>
	public const uint DefaultAnimationOffset = 0xD2;

	/// <summary>The offset of the fade progress float.</summary>
	public const uint ProgressOffset = 0xD4;

	/// <summary>The offset of the first attached effect record.</summary>
	public const uint FirstEffectOffset = 0xD8;

	/// <summary>The offset of the second attached effect record.</summary>
	public const uint SecondEffectOffset = 0xDC;

	/// <summary>The <c>0x00671C0C</c> initializer: loads the billboard texture archive and stores its list in <see cref="BillboardTexturesGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671C0C)]
	public static void LoadBillboardTextures(INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(BillboardTexturesGlobal, host.LoadTextureArchive(BillboardTextureName));
	}

	/// <summary>The <c>0x00671C20</c> initializer: loads the main lobby texture archive and stores its list in <see cref="MainTexturesGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671C20)]
	public static void LoadMainTextures(INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(MainTexturesGlobal, host.LoadTextureArchive(MainTextureName));
	}

	/// <summary>The <c>0x00671C34</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671C34)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x00671C58</c> destructor: stores <see cref="Vtable"/>, sets bit 0 of the word at +8 of each attached effect record and clears the pointers,
	/// unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs the animated map object destructor (<c>0x006131F4</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671C58)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		ReleaseEffectPointer(instance, FirstEffectOffset, memory);
		ReleaseEffectPointer(instance, SecondEffectOffset, memory);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyObjectBase(instance);
	}

	private static void ReleaseEffectPointer(uint instance, uint offset, INativeMemory memory)
	{
		uint effect = memory.ReadUInt32(unchecked(instance + offset));
		if (effect != 0)
		{
			memory.WriteUInt16(unchecked(effect + 8), unchecked((ushort)(memory.ReadUInt16(unchecked(effect + 8)) | 1)));
			memory.WriteUInt32(unchecked(instance + offset), 0);
		}
	}

	/// <summary>
	/// The <c>0x00671D08</c> update: runs the pause check, steps the fade by its state (0 fading out, 1 fading in, otherwise the event check), then synchronizes the
	/// draw-state objects, steps the motion frame and shows or hides the effect records.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671D08)]
	public static void Update(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.IsPaused();
		uint state = memory.ReadUInt32(unchecked(instance + StateOffset));
		if (state == 0)
		{
			StepFadeOut(instance, memory, host);
		}
		else if (state == 1)
		{
			StepFadeIn(instance, memory);
		}
		else
		{
			ResetOnEventChange(instance, memory, host);
		}
		SynchronizeDrawStates(memory, host);
		AdvanceFrame(instance, memory, host);
		UpdateEffectVisibility(instance, memory, host);
	}

	/// <summary>The <c>0x00671D50</c> event check: when the lobby event differs from the one stored at +0xCC, starts fading out (state 0, progress 1.0).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671D50)]
	public static void ResetOnEventChange(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (GetMappedLobbyEvent(host) != memory.ReadUInt32(unchecked(instance + EventOffset)))
		{
			memory.WriteUInt32(unchecked(instance + StateOffset), 0);
			memory.WriteUInt32(unchecked(instance + ProgressOffset), 0x3F800000);
		}
	}

	/// <summary>The <c>0x00671D78</c> event lookup: the lobby event (<c>0x00670FB8</c>), with 12 mapped to 0 and 13 mapped to 8.</summary>
	/// <param name="host">The callees.</param>
	/// <returns>The mapped event.</returns>
	[Original(0x00671D78)]
	public static uint GetMappedLobbyEvent(ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint lobbyEvent = host.GetLobbyEvent();
		if (lobbyEvent == 0xC)
		{
			return 0;
		}
		return lobbyEvent == 0xD ? 8u : lobbyEvent;
	}

	/// <summary>
	/// The <c>0x00671D94</c> fade-in step: adds 0.1 to the progress (+0xD4); once the sum is no longer below 1.0 (or is NaN) the state becomes 2 (+0xC8) and the
	/// progress 1.0, otherwise the sum is stored.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00671D94)]
	public static void StepFadeIn(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double sum = (double)ReadSingle(memory, FadeInStepGlobal) + ReadSingle(memory, unchecked(instance + ProgressOffset));
		if (!(sum >= ReadSingle(memory, FadeInLimitGlobal)))
		{
			WriteSingle(memory, unchecked(instance + ProgressOffset), (float)sum);
			return;
		}
		memory.WriteUInt32(unchecked(instance + StateOffset), 2);
		memory.WriteUInt32(unchecked(instance + ProgressOffset), 0x3F800000);
	}

	/// <summary>
	/// The <c>0x00671DCC</c> fade-out step: adds -0.1 to the progress (+0xD4) and stores it while it stays above 0.0; otherwise the state becomes 1, the progress 0,
	/// the animation is selected for the current event, the effect records are positioned and the frame (+0xB0) is reset to 0.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671DCC)]
	public static void StepFadeOut(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double sum = (double)ReadSingle(memory, FadeOutStepGlobal) + ReadSingle(memory, unchecked(instance + ProgressOffset));
		if (sum > ReadSingle(memory, FadeOutLimitGlobal))
		{
			WriteSingle(memory, unchecked(instance + ProgressOffset), (float)sum);
			return;
		}
		memory.WriteUInt32(unchecked(instance + StateOffset), 1);
		memory.WriteUInt32(unchecked(instance + ProgressOffset), 0);
		SelectAnimation(instance, memory, host);
		PositionEffects(instance, memory, host);
		memory.WriteUInt32(unchecked(instance + FrameOffset), 0);
	}

	/// <summary>
	/// The <c>0x00671E1C</c> animation selection: stores the mapped lobby event at +0xCC and sets the animation word (+0xD0) by it (1 to 0xC, 3 to 0x10, 4 to 0xE,
	/// 5 to 0xF, 7 to 0xA, 8 to 0xB, 9 to 0x11, 10 to 1, 11 to 0xD); any other event keeps the default animation word (+0xD2).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671E1C)]
	public static void SelectAnimation(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint lobbyEvent = GetMappedLobbyEvent(host);
		memory.WriteUInt32(unchecked(instance + EventOffset), lobbyEvent);
		ushort animation = lobbyEvent switch
		{
			1 => 0xC,
			3 => 0x10,
			4 => 0xE,
			5 => 0xF,
			7 => 0xA,
			8 => 0xB,
			9 => 0x11,
			10 => 1,
			11 => 0xD,
			_ => memory.ReadUInt16(unchecked(instance + DefaultAnimationOffset)),
		};
		memory.WriteUInt16(unchecked(instance + AnimationOffset), animation);
	}

	/// <summary>
	/// The <c>0x00671ED4</c> effect placement: when the animation is 3, resets each attached effect record to parameter 0x222 and moves it to the object's position
	/// turned by its angle, taken from (0, 0, 18.0) for the first record and (0, 0, -18.0) for the second.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671ED4)]
	public static void PositionEffects(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(unchecked(instance + AnimationOffset)) != 3)
		{
			return;
		}
		PositionEffect(instance, FirstEffectOffset, 0x41900000, memory, host);
		PositionEffect(instance, SecondEffectOffset, 0xC1900000, memory, host);
	}

	private static void PositionEffect(uint instance, uint offset, uint depth, INativeMemory memory, ILobbyBillboardHost host)
	{
		uint effect = memory.ReadUInt32(unchecked(instance + offset));
		if (effect == 0)
		{
			return;
		}
		Span<uint> point = stackalloc uint[3];
		point[0] = 0;
		point[1] = 0;
		point[2] = depth;
		host.SetEffectParameter(effect, 0x222);
		host.PushMatrix();
		host.SetStackHeadIdentity();
		host.TranslateMatrix(unchecked(instance + PositionOffset));
		host.RotateMatrixY(memory.ReadUInt32(unchecked(instance + AngleOffset)));
		host.TransformPoint(point);
		host.MoveEffect(effect, point);
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00671FCC</c> draw-state synchronization: when the current area (<see cref="AreaGlobal"/>) differs from the synchronized one, stores it and calls the
	/// virtual at +8 of the first draw-state object with (1, 1) and of the second with (0, -0x14), each when set.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671FCC)]
	public static void SynchronizeDrawStates(INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint area = memory.ReadUInt32(AreaGlobal);
		if (area == memory.ReadUInt32(SyncedAreaGlobal))
		{
			return;
		}
		uint first = memory.ReadUInt32(FirstStateObjectGlobal);
		memory.WriteUInt32(SyncedAreaGlobal, area);
		if (first != 0)
		{
			host.CallVirtual(first, ReadSlot(memory, first, 8), [1, 1]);
		}
		uint second = memory.ReadUInt32(SecondStateObjectGlobal);
		if (second != 0)
		{
			host.CallVirtual(second, ReadSlot(memory, second, 8), [0, 0xFFFFFFEC]);
		}
	}

	/// <summary>
	/// The <c>0x00672008</c> frame advance: unless the animation (word +0xD0, unsigned) has motion number 5, adds 1.0 to the frame (+0xB0) and subtracts the motion's
	/// last frame (its count at +4, taken as unsigned, minus 1.0) when that last frame is below the sum.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672008)]
	public static void AdvanceFrame(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint motionNumber = memory.ReadUInt32(unchecked(MotionTable + 4u * memory.ReadUInt16(unchecked(instance + AnimationOffset))));
		if (motionNumber == 5)
		{
			return;
		}
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), motionNumber);
		uint count = memory.ReadUInt32(unchecked(motion + 4));
		double frame = (double)ReadSingle(memory, FrameStepGlobal) + ReadSingle(memory, unchecked(instance + FrameOffset));
		double last = (double)unchecked((int)count) + ReadSingle(memory, unchecked(UnsignedFixTable + 4 * (count >> 31))) + ReadSingle(memory, LastFrameOffsetGlobal);
		WriteSingle(memory, unchecked(instance + FrameOffset), last >= frame ? (float)frame : (float)(frame - last));
	}

	/// <summary>
	/// The <c>0x0067206C</c> effect visibility: hides the attached effect records (<c>0x00508F48</c>) unless the state is 2; at state 2 shows them
	/// (<c>0x00509580</c>) when the animation word is 3, else hides them.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067206C)]
	public static void UpdateEffectVisibility(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool show = memory.ReadUInt32(unchecked(instance + StateOffset)) == 2 && (short)memory.ReadUInt16(unchecked(instance + AnimationOffset)) == 3;
		uint first = memory.ReadUInt32(unchecked(instance + FirstEffectOffset));
		if (first != 0)
		{
			if (show)
			{
				host.ShowEffect(first);
			}
			else
			{
				host.HideEffect(first);
			}
		}
		uint second = memory.ReadUInt32(unchecked(instance + SecondEffectOffset));
		if (second != 0)
		{
			if (show)
			{
				host.ShowEffect(second);
			}
			else
			{
				host.HideEffect(second);
			}
		}
	}

	/// <summary>
	/// The <c>0x006720E8</c> draw: with a texture list (<see cref="TexturesGlobal"/>) and an accepting in-view virtual (+0x24, given the two floats at +0xC0 and +0xC4), sets
	/// the draw states, draws the model of the current animation at the position turned by the angle (+0x60), scaled by the progress unless the state is 2, posed by
	/// the animation's motion at the frame (+0xB0) unless its motion number is 5, and restores the draw states.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006720E8)]
	public static void Draw(uint instance, INativeMemory memory, ILobbyBillboardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(TexturesGlobal) == 0)
		{
			return;
		}
		uint view = host.CallVirtual(instance, ReadSlot(memory, instance, 0x24), [memory.ReadUInt32(unchecked(instance + ViewArgumentsOffset)), memory.ReadUInt32(unchecked(instance + ViewArgumentsOffset + 4))]);
		if (view == 0)
		{
			return;
		}
		host.BeginDrawState();
		uint first = memory.ReadUInt32(FirstStateObjectGlobal);
		if (first != 0)
		{
			host.CallVirtual(first, ReadSlot(memory, first, 0xC), [0xA]);
		}
		uint second = memory.ReadUInt32(SecondStateObjectGlobal);
		if (second != 0)
		{
			host.CallVirtual(second, ReadSlot(memory, second, 0xC), [0x1A]);
		}
		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + PositionOffset));
		host.RotateMatrixY(memory.ReadUInt32(unchecked(instance + AngleOffset)));
		if (memory.ReadUInt32(unchecked(instance + StateOffset)) != 2)
		{
			uint progress = memory.ReadUInt32(unchecked(instance + ProgressOffset));
			host.ScaleMatrix(progress, 0x3F800000, progress);
		}
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		int animation = (short)memory.ReadUInt16(unchecked(instance + AnimationOffset));
		uint motionNumber = memory.ReadUInt32(unchecked(MotionTable + (uint)(animation * 4)));
		if (motionNumber == 5)
		{
			host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), unchecked((uint)animation)));
		}
		else
		{
			uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), unchecked((uint)animation));
			uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(unchecked(MotionTable + 4u * memory.ReadUInt16(unchecked(instance + AnimationOffset)))));
			host.DrawPosedModel(model, motion, memory.ReadUInt32(unchecked(instance + FrameOffset)));
		}
		host.PopMatrix();
		second = memory.ReadUInt32(SecondStateObjectGlobal);
		if (second != 0)
		{
			host.CallVirtual(second, ReadSlot(memory, second, 0x10), []);
		}
		first = memory.ReadUInt32(FirstStateObjectGlobal);
		if (first != 0)
		{
			host.CallVirtual(first, ReadSlot(memory, first, 0x10), []);
		}
		host.EndDrawState();
	}

	private static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + slot));

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
