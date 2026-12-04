using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the proximity motion objects (<see cref="ProximityMotionObjects"/>).</summary>
public interface IProximityMotionObjectHost
{
	/// <summary>0x006460D8: the motion object base constructor (thiscall, three stack arguments, ret 12): the parent, the spawn record and the address of the float the base keeps.</summary>
	void ConstructMotionBase(uint instance, uint parent, uint spawn, uint scale);

	/// <summary>0x00645AE8: the model at <paramref name="index"/> (cdecl).</summary>
	uint GetModel(uint index);

	/// <summary>0x00645B00: the motion record at <paramref name="index"/> (cdecl).</summary>
	uint GetMotion(uint index);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00830B74: translates a matrix by three float components (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record and returns its handle (cdecl, four arguments).</summary>
	uint PlaySound(uint sound, uint position, uint first, uint second);

	/// <summary>0x00814664: sets a parameter of a playing sound (cdecl, three arguments).</summary>
	void SetSoundParameter(uint sound, uint value, uint flag);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x0078B1C4: the multiplayer session kind (cdecl).</summary>
	uint GetSessionKind();

	/// <summary>0x0068D5A8: the player character in a slot, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00807E20: tests a player's word at +0x3EC (cdecl, one argument).</summary>
	uint TestPlayerWord(uint value);

	/// <summary>0x007A9180: the squared distance between the position vectors at <paramref name="first"/> and <paramref name="second"/>, returned in st0 (cdecl).</summary>
	float DistanceSquared(uint first, uint second);
}

/// <summary>
/// The animated field objects at vtables <c>0x00B2F760</c>, <c>0x00B2F7C0</c> and <c>0x00B2F820</c>: models that advance a motion frame
/// (+0xB4) toward an end frame (+0xB0) while a player is near.
/// </summary>
public static class ProximityMotionObjects
{
	/// <summary>The vtable of the plain variant (motion 0xC, model 0x15).</summary>
	public const uint PlainVtable = 0x00B2F760;

	/// <summary>The vtable of the sounding variant (two models, a sound at frames 24 to 25).</summary>
	public const uint SoundVtable = 0x00B2F7C0;

	/// <summary>The vtable of the lowered variant (drawn 80 units down).</summary>
	public const uint LoweredVtable = 0x00B2F820;

	/// <summary>The global holding the plain variant's type name.</summary>
	public const uint PlainTypeName = 0x009C7104;

	/// <summary>The global holding the sounding variant's type name.</summary>
	public const uint SoundTypeName = 0x009C7108;

	/// <summary>The global holding the lowered variant's type name.</summary>
	public const uint LoweredTypeName = 0x009C710C;

	/// <summary>The global holding the current texture list.</summary>
	public const uint TextureListGlobal = 0x00A8F430;

	/// <summary>The float the plain variant hands the base constructor.</summary>
	public const uint PlainScale = 0x00935A78;

	/// <summary>The float the sounding variant hands the base constructor.</summary>
	public const uint SoundScale = 0x009C7114;

	/// <summary>The float the lowered variant hands the base constructor.</summary>
	public const uint LoweredScale = 0x00935A54;

	/// <summary>The vtable slot of the player proximity test (<see cref="IsPlayerNearObject"/>).</summary>
	public const uint NearSlot = 0x30;

	/// <summary>The vtable slot of the step the stopped objects and the base run after their update.</summary>
	public const uint StepSlot = 0x4C;

	/// <summary>The vtable slot called when no player is near.</summary>
	public const uint IdleSlot = 0x44;

	/// <summary>The vtable slot of the visibility test the draw functions run first.</summary>
	public const uint VisibleSlot = 0x50;

	private const uint EndFrameOffset = 0xB0;
	private const uint FrameOffset = 0xB4;
	private const uint StateOffset = 0xAC;
	private const uint MotionOffset = 0xB8;
	private const uint LinkOffset = 0xA4;
	private const uint SoundId = 0x41B;
	private const uint StopSoundId = 0x41C;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>
	/// The 0x006470B4 static initializer (labelled as a CRT float-conversion helper in the original): stores 1.0 at 0x00A8F438, 8.0 at 0x00A8F43C,
	/// 1.5 at 0x00A8F440 and 1.0 at 0x009C7114 (<see cref="SoundScale"/>).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006470B4)]
	public static void InitializeScaleGlobals(INativeMemory memory)
	{
		memory.WriteUInt32(0x00A8F438, 0x3F800000);
		memory.WriteUInt32(0x00A8F43C, 0x41000000);
		memory.WriteUInt32(0x00A8F440, 0x3FC00000);
		memory.WriteUInt32(SoundScale, 0x3F800000);
	}

	/// <summary>The 0x006462D4 constructor of the plain variant (thiscall, parent and spawn record, ret 8): see <see cref="Construct"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006462D4)]
	public static uint ConstructPlain(uint instance, uint parent, uint spawn, INativeMemory memory, IProximityMotionObjectHost host) =>
		Construct(instance, parent, spawn, PlainScale, PlainVtable, PlainTypeName, 0xC, memory, host);

	/// <summary>The 0x0064654C constructor of the sounding variant (thiscall, parent and spawn record, ret 8): see <see cref="Construct"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0064654C)]
	public static uint ConstructSound(uint instance, uint parent, uint spawn, INativeMemory memory, IProximityMotionObjectHost host) =>
		Construct(instance, parent, spawn, SoundScale, SoundVtable, SoundTypeName, 8, memory, host);

	/// <summary>The 0x00646770 constructor of the lowered variant (thiscall, parent and spawn record, ret 8): see <see cref="Construct"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00646770)]
	public static uint ConstructLowered(uint instance, uint parent, uint spawn, INativeMemory memory, IProximityMotionObjectHost host) =>
		Construct(instance, parent, spawn, LoweredScale, LoweredVtable, LoweredTypeName, 0xB, memory, host);

	/// <summary>
	/// Runs the motion base constructor, stores the vtable and type name, and sets the end frame (+0xB0) to the frame count of the motion
	/// (the dword at +4 of its record) minus one, read as an unsigned number.
	/// </summary>
	private static uint Construct(uint instance, uint parent, uint spawn, uint scale, uint vtable, uint typeNameGlobal, uint motionIndex, INativeMemory memory, IProximityMotionObjectHost host)
	{
		host.ConstructMotionBase(instance, parent, spawn, scale);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeNameGlobal));
		uint motion = host.GetMotion(motionIndex);
		int last = unchecked((int)(memory.ReadUInt32(motion + 4) - 1));
		memory.WriteUInt32(instance + EndFrameOffset, BitConverter.SingleToUInt32Bits((float)((double)last + (last < 0 ? 4294967296.0 : 0.0))));
		return instance;
	}

	/// <summary>The 0x006467FC step (vtable slot 1 of the plain and lowered variants): runs the virtual step at slot 19.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006467FC)]
	public static void RunStep(uint instance, INativeMemory memory, IProximityMotionObjectHost host) =>
		host.CallVirtual(instance, ReadSlot(memory, instance, StepSlot), []);

	/// <summary>The 0x00646360 draw (vtable slot 2 of the plain variant): when visible, draws model 0x15 posed by motion 0xC at the current frame.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646360)]
	public static void DrawPlain(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		if (host.CallVirtual(instance, ReadSlot(memory, instance, VisibleSlot), []) == 0)
			return;
		BeginDraw(instance, memory, host);
		uint model = host.GetModel(0x15);
		uint motion = host.GetMotion(0xC);
		host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + FrameOffset));
		host.PopMatrix();
	}

	/// <summary>The 0x00646670 draw (vtable slot 2 of the sounding variant): when visible, draws model 9 with motion 8 and model 0xA with motion 9 at the current frame.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646670)]
	public static void DrawSound(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		if (host.CallVirtual(instance, ReadSlot(memory, instance, VisibleSlot), []) == 0)
			return;
		BeginDraw(instance, memory, host);
		uint model = host.GetModel(9);
		uint motion = host.GetMotion(8);
		host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + FrameOffset));
		model = host.GetModel(0xA);
		motion = host.GetMotion(9);
		host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + FrameOffset));
		host.PopMatrix();
	}

	/// <summary>The 0x00646804 draw (vtable slot 2 of the lowered variant): when visible, shifts the matrix by (0, 0, -80) and draws model 0x14 posed by motion 0xB at the current frame.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646804)]
	public static void DrawLowered(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		if (host.CallVirtual(instance, ReadSlot(memory, instance, VisibleSlot), []) == 0)
			return;
		BeginDraw(instance, memory, host);
		host.TranslateMatrix(0, 0, 0, 0xC2A00000);
		uint model = host.GetModel(0x14);
		uint motion = host.GetMotion(0xB);
		host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + FrameOffset));
		host.PopMatrix();
	}

	private static void BeginDraw(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		host.BindTextures(memory.ReadUInt32(TextureListGlobal));
		host.PushMatrix();
		host.Translate(instance + 0x38);
		host.RotateY(0, memory.ReadUInt32(instance + 0x60));
	}

	/// <summary>
	/// The 0x00646410 frame advance (vtable slot 15 of the plain and lowered variants): when a player is near (slot 12, given the radius at +8
	/// of the motion record at +0xB8) adds the record's step to the frame (+0xB4), or at the end frame (+0xB0) sets the state (+0xAC) to 2 and
	/// the frame to the end frame; with nobody near it sets the state to 3 and runs the idle step (slot 17). An unordered comparison keeps advancing.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646410)]
	public static void AdvanceFrame(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		uint record = memory.ReadUInt32(instance + MotionOffset);
		uint radius = memory.ReadUInt32(record + 8);
		if (host.CallVirtual(instance, ReadSlot(memory, instance, NearSlot), [radius]) == 0)
		{
			memory.WriteUInt32(instance + StateOffset, 3);
			host.CallVirtual(instance, ReadSlot(memory, instance, IdleSlot), []);
			return;
		}
		double sum = (double)ReadSingle(memory, instance + FrameOffset) + ReadSingle(memory, record);
		if (!(sum >= ReadSingle(memory, instance + EndFrameOffset)))
		{
			memory.WriteUInt32(instance + FrameOffset, BitConverter.SingleToUInt32Bits((float)sum));
			return;
		}
		memory.WriteUInt32(instance + StateOffset, 2);
		memory.WriteUInt32(instance + FrameOffset, memory.ReadUInt32(instance + EndFrameOffset));
	}

	/// <summary>
	/// The 0x006463C0 update (vtable slot 15 of the sounding variant): plays sound 0x41B at the position and sets its parameter to -1280 while
	/// the frame lies within 24 to 25 inclusive, then runs <see cref="AdvanceFrame"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006463C0)]
	public static void UpdateSound(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		float frame = ReadSingle(memory, instance + FrameOffset);
		if (frame >= 24.0f && !(frame > 25.0f))
		{
			uint handle = host.PlaySound(SoundId, instance + 0x38, 0, 0);
			host.SetSoundParameter(handle, 0xFFFFFB00, 0);
		}
		AdvanceFrame(instance, memory, host);
	}

	/// <summary>The 0x006464AC stop sound (vtable slot 17 of the sounding variant): plays sound 0x41C at the position and sets its parameter to -1280.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006464AC)]
	public static void PlayStopSound(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		uint handle = host.PlaySound(StopSoundId, instance + 0x38, 0, 0);
		host.SetSoundParameter(handle, 0xFFFFFB00, 0);
	}

	/// <summary>The 0x00646478 sound (vtable slot 18 of the sounding variant): when <see cref="IsAnimationEnabled"/> is nonzero, plays sound 0x41B at the position and sets its parameter to -2048.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646478)]
	public static void PlayLoopSound(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		if (IsAnimationEnabled(memory, host) == 0)
			return;
		uint handle = host.PlaySound(SoundId, instance + 0x38, 0, 0);
		host.SetSoundParameter(handle, 0xFFFFF800, 0);
	}

	/// <summary>
	/// The 0x006465D8 stopped update (vtable slot 1 of the sounding variant): clears the state (+0xAC) when <see cref="IsAnimationEnabled"/> is 0,
	/// runs the virtual step (slot 19), and when it is 0 afterwards sets bit 0 of the flag word at +0x18 of the record at +0xA4.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006465D8)]
	public static void UpdateStopped(uint instance, INativeMemory memory, IProximityMotionObjectHost host)
	{
		if (IsAnimationEnabled(memory, host) == 0)
			memory.WriteUInt32(instance + StateOffset, 0);
		host.CallVirtual(instance, ReadSlot(memory, instance, StepSlot), []);
		if (IsAnimationEnabled(memory, host) == 0)
		{
			uint link = memory.ReadUInt32(instance + LinkOffset);
			memory.WriteUInt32(link + 0x18, memory.ReadUInt32(link + 0x18) | 1);
		}
	}

	/// <summary>
	/// The 0x00646614 animation switch (cdecl): 0 when the build mode is 1 and the session kind is 1, or (otherwise) the Challenge Mode record
	/// at 0x00A49510 has 1 at +0x1C (a missing record counts as -1), or the episode word at 0x00AAFDB8 is 2 with the keep state at 0x00AAB1CC
	/// set and the word at 0x00A95624 clear; otherwise 1.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x00646614)]
	public static uint IsAnimationEnabled(INativeMemory memory, IProximityMotionObjectHost host)
	{
		bool blocked;
		if (host.GetBuildMode() == 1)
			blocked = host.GetSessionKind() == 1;
		else
		{
			uint challenge = memory.ReadUInt32(0x00A49510);
			uint state = challenge == 0 ? 0xFFFFFFFF : memory.ReadUInt32(challenge + 0x1C);
			blocked = state == 1;
		}
		if (blocked)
			return 0;
		if (memory.ReadUInt32(0x00AAFDB8) != 2)
			return 1;
		if (memory.ReadUInt32(0x00AAB1CC) == 0)
			return 1;
		return memory.ReadUInt32(0x00A95624) != 0 ? 1u : 0u;
	}

	/// <summary>The 0x006470E0 proximity test (vtable slot 12, ret 4): <see cref="IsPlayerNear"/> for the object's position (+0x38) and the squared radius argument.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="radiusSquared">The squared radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x006470E0)]
	public static uint IsPlayerNearObject(uint instance, float radiusSquared, INativeMemory memory, IProximityMotionObjectHost host) =>
		IsPlayerNear(instance + 0x38, radiusSquared, memory, host);

	/// <summary>
	/// The 0x006470F0 player proximity test (ret 8): 1 when a player in one of the four slots, whose word at +0x3EC passes
	/// <see cref="IProximityMotionObjectHost.TestPlayerWord"/>, is closer to the position than the radius (an unordered comparison counts as closer), otherwise 0.
	/// </summary>
	/// <param name="position">The position record.</param>
	/// <param name="radiusSquared">The squared radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x006470F0)]
	public static uint IsPlayerNear(uint position, float radiusSquared, INativeMemory memory, IProximityMotionObjectHost host)
	{
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0 || host.TestPlayerWord(memory.ReadUInt32(player + 0x3EC)) == 0)
				continue;
			if (!(host.DistanceSquared(position, player + 0x38) >= radiusSquared))
				return 1;
		}
		return 0;
	}
}
