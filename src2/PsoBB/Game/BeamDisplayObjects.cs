using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the beam display objects (vtables <c>0x00B35740</c> and <c>0x00B356E0</c>) and of their shared beam archive globals.</summary>
public interface IBeamDisplayHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (the callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The slot's function address.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0066982C: the panel base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void ConstructPanelBase(uint instance, uint first, uint second);

	/// <summary>0x006698E0: the panel base update (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void UpdatePanelBase(uint instance);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	/// <returns>The build mode word.</returns>
	uint GetBuildMode();

	/// <summary>0x0078B1C4: the multiplayer session kind (cdecl); 1 is a local session.</summary>
	/// <returns>The session kind.</returns>
	uint GetSessionKind();

	/// <summary>0x0082E900 (cdecl, one argument, ret 4): the absolute value of a float passed as a raw dword, returned in <c>st0</c>.</summary>
	/// <param name="value">The float's bits.</param>
	/// <returns>The value the original leaves in <c>st0</c>.</returns>
	double GetAbsoluteValue(uint value);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size in bytes.</param>
	/// <returns>The allocation, or zero.</returns>
	uint AllocateModelMemory(int size);

	/// <summary>0x00640FB4 (thiscall, two arguments, ret 8): constructs the party warp region at <paramref name="instance"/> from a position vector and a radius.</summary>
	/// <param name="instance">The region allocation.</param>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="radius">The radius's float bits.</param>
	void ConstructPartyWarpRegion(uint instance, uint position, uint radius);

	/// <summary>0x00829CC8 (thiscall): makes a texture list current.</summary>
	/// <param name="textures">The texture list (<c>ecx</c>).</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838 (thiscall): translates the matrix stack head by the vector at <paramref name="vector"/>.</summary>
	/// <param name="vector">The vector's address (<c>ecx</c>).</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC (matrix in <c>ecx</c>, angle in <c>edx</c>): rotates around the vertical axis.</summary>
	/// <param name="matrix">The matrix argument (zero here).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x00835F78 (thiscall with <c>ecx</c> 0, no arguments): the first of the two draw-state calls around the beam draw (the other is 0x0083603C).</summary>
	void EnterBeamDrawState();

	/// <summary>0x0083603C: the second of the two draw-state calls around the beam draw.</summary>
	void LeaveBeamDrawState();

	/// <summary>0x00835068: opens the beam draw pass (closed by 0x00835078).</summary>
	void BeginBeamPass();

	/// <summary>0x00835078: closes the beam draw pass.</summary>
	void EndBeamPass();

	/// <summary>0x00835090 (thiscall): draws a model.</summary>
	/// <param name="model">The model (<c>ecx</c>).</param>
	void DrawBeamModel(uint model);

	/// <summary>0x00835574 (model in <c>ecx</c>, motion in <c>edx</c>, frame pushed, ret 4): draws a model posed by a motion at a frame.</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The frame's float bits.</param>
	void DrawPosedBeamModel(uint model, uint motion, uint frame);

	/// <summary>0x0081A588 (cdecl, two arguments): sets the frame of a model part.</summary>
	/// <param name="part">The part value.</param>
	/// <param name="frame">The frame, a zero-extended word.</param>
	void SetModelPartFrame(uint part, uint frame);

	/// <summary>0x005B7A84 (thiscall, five arguments, ret 0x14): constructs the model archive from a descriptor.</summary>
	/// <param name="archive">The archive allocation.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The descriptor's address.</param>
	/// <param name="argument3">The third argument.</param>
	/// <param name="argument4">The fourth argument.</param>
	/// <param name="argument5">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5);

	/// <summary>0x005B90D0 (thiscall): prepares a freshly loaded model archive.</summary>
	/// <param name="archive">The archive.</param>
	void PrepareArchive(uint archive);

	/// <summary>0x005B8610 (thiscall, one argument, ret 4): the model of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624 (thiscall, one argument, ret 4): the texture list of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x005B8638 (thiscall, one argument, ret 4): the motion record of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, int index);

	/// <summary>0x0081A630 (cdecl, two arguments): the index of the texture named by the string at <paramref name="name"/> in a texture list, or -1.</summary>
	/// <param name="textures">The texture list.</param>
	/// <param name="name">The name string's address.</param>
	/// <returns>The index.</returns>
	uint FindTextureIndex(uint textures, uint name);

	/// <summary>0x0066F3D4 (cdecl, three arguments): creates the animator object from a model.</summary>
	/// <param name="mode">The mode (1 here).</param>
	/// <param name="model">The model.</param>
	/// <param name="count">The count (a texture index here).</param>
	/// <returns>The animator.</returns>
	uint CreateBeamAnimator(uint mode, uint model, uint count);
}

/// <summary>
/// The beam display objects: two panel classes (vtables <see cref="Vtable"/> and <see cref="VariantVtable"/>, 0xCC bytes) that draw the beam model pair
/// and drive the animator held in <see cref="AnimatorGlobal"/>, with the globals the beam archive load fills.
/// </summary>
public static class BeamDisplayObjects
{
	/// <summary>The vtable of the first class.</summary>
	public const uint Vtable = 0x00B35740;

	/// <summary>The vtable of the variant class.</summary>
	public const uint VariantVtable = 0x00B356E0;

	/// <summary>The size of both objects.</summary>
	public const int Size = 0xCC;

	/// <summary>The parent task global both factories pass to the constructors.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The serial word the poll compares with the last serial.</summary>
	public const uint SerialSourceGlobal = 0x00A9C4EC;

	/// <summary>The animator object (virtual slots 8, 0xC and 0x10).</summary>
	public const uint AnimatorGlobal = 0x00A8FD24;

	/// <summary>The signed texture index the animator is created with.</summary>
	public const uint AnimatorTextureGlobal = 0x00A8FD28;

	/// <summary>The second texture index, used while the object's mode (+0x8C) is 1.</summary>
	public const uint SecondFrameGlobal = 0x00A8FD2C;

	/// <summary>The first texture index, used while the object's mode (+0x8C) is 0.</summary>
	public const uint FirstFrameGlobal = 0x00A8FD30;

	/// <summary>The last serial the poll saw.</summary>
	public const uint LastSerialGlobal = 0x00A8FD34;

	/// <summary>The six model part values at 0x00A8FD3C..0x00A8FD50.</summary>
	public const uint PartTable = 0x00A8FD3C;

	/// <summary>The seventh part value, filled by the load.</summary>
	public const uint LastPartGlobal = 0x00A8FD38;

	/// <summary>The texture list of the beam archive.</summary>
	public const uint TexturesGlobal = 0x00A8FD54;

	/// <summary>The motion record of the beam archive.</summary>
	public const uint MotionGlobal = 0x00A8FD58;

	/// <summary>The beam archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FD5C;

	/// <summary>The type word the first class stores at +4.</summary>
	public const uint TypeGlobal = 0x009C964C;

	/// <summary>The type word the variant class stores at +4.</summary>
	public const uint VariantTypeGlobal = 0x009C9650;

	/// <summary>The float step the update adds to the frame at +0xC8.</summary>
	public const uint FrameStepGlobal = 0x00939DF8;

	/// <summary>The two-entry table (0.0 and 4294967296.0) that turns a signed count into an unsigned one.</summary>
	public const uint UnsignedBiasTable = 0x00939DB8;

	/// <summary>The beam archive descriptor.</summary>
	public const uint ArchiveDescriptor = 0x009C963C;

	/// <summary>The three texture names the load looks up.</summary>
	public const uint FirstTextureName = 0x00939E68;

	/// <summary>The second texture name.</summary>
	public const uint SecondTextureName = 0x00939E78;

	/// <summary>The third texture name.</summary>
	public const uint ThirdTextureName = 0x00939E88;

	/// <summary>
	/// The <c>0x0066D458</c> poll: when the serial word differs from the last one it stores it and, when the animator texture index is not negative, runs the
	/// animator's virtual at +8 (arguments 0 and 5); returns 1 in that case and 0 otherwise.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0066D458)]
	public static uint PollSerialChange(INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint serial = memory.ReadUInt32(SerialSourceGlobal);
		if (serial == memory.ReadUInt32(LastSerialGlobal))
			return 0;
		memory.WriteUInt32(LastSerialGlobal, serial);
		if (unchecked((int)memory.ReadUInt32(AnimatorTextureGlobal)) < 0)
			return 0;
		uint animator = memory.ReadUInt32(AnimatorGlobal);
		if (animator != 0)
			host.CallVirtual(animator, ReadSlot(memory, animator, 8), [0, 5]);
		return 1;
	}

	/// <summary>The <c>0x0066D490</c> forward: runs the animator's virtual at +0xC with the animator texture index, when there is an animator.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D490)]
	public static void ForwardTextureToAnimator(INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint animator = memory.ReadUInt32(AnimatorGlobal);
		if (animator != 0)
			host.CallVirtual(animator, ReadSlot(memory, animator, 0xC), [memory.ReadUInt32(AnimatorTextureGlobal)]);
	}

	/// <summary>The <c>0x0066D4A8</c> bind: makes the beam texture list current.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D4A8)]
	public static void BindBeamTextures(INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
	}

	/// <summary>The <c>0x0066D4B4</c> forward: runs the animator's virtual at +0x10 (no arguments), when there is an animator.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D4B4)]
	public static void FinishAnimator(INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint animator = memory.ReadUInt32(AnimatorGlobal);
		if (animator != 0)
			host.CallVirtual(animator, ReadSlot(memory, animator, 0x10), []);
	}

	/// <summary>The <c>0x0066D4C4</c> factory: allocates <see cref="Size"/> bytes and constructs the first class with the parent task and <paramref name="argument"/>; zero on failure.</summary>
	/// <param name="argument">The constructor's second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x0066D4C4)]
	public static uint Create(uint argument, INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0066D540</c> constructor (thiscall, two arguments, ret 8): builds the panel base, stores the vtable and type, reduces the mode word (+0x8C) to its sign-carrying
	/// low bit and takes its absolute value through the host; a local session with mode 1 only sets bit 0 of the word at +8, otherwise it stores 15.0 at +0xAC and, in the
	/// build mode, creates the party warp region at +0xC4.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first base argument.</param>
	/// <param name="argument">The second base argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066D540)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPanelBase(instance, parent, argument);
		StoreCommon(instance, Vtable, TypeGlobal, memory, host);
		if (host.GetSessionKind() == 1 && memory.ReadUInt32(instance + 0x8C) == 1)
		{
			SetBit0(instance, memory);
			return instance;
		}
		return FinishConstruct(instance, memory, host);
	}

	/// <summary>The <c>0x0066D840</c> factory: like <see cref="Create"/> for the variant class.</summary>
	/// <param name="argument">The constructor's second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x0066D840)]
	public static uint CreateVariant(uint argument, INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		ConstructVariant(instance, memory.ReadUInt32(ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0066D8BC</c> constructor (thiscall, two arguments, ret 8): as <see cref="Construct"/> with the variant vtable and type, but the early exit needs a local
	/// session with a mode word of 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first base argument.</param>
	/// <param name="argument">The second base argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066D8BC)]
	public static uint ConstructVariant(uint instance, uint parent, uint argument, INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPanelBase(instance, parent, argument);
		StoreCommon(instance, VariantVtable, VariantTypeGlobal, memory, host);
		if (host.GetSessionKind() == 1 && memory.ReadUInt32(instance + 0x8C) == 0)
		{
			SetBit0(instance, memory);
			return instance;
		}
		return FinishConstruct(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x0066D6B4</c> update (thiscall): adds the float at <see cref="FrameStepGlobal"/> to the frame at +0xC8, clears it when it exceeds the motion's entry count
	/// minus one (taken as unsigned), then runs the panel base update.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D6B4)]
	public static void Update(uint instance, INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double frame = (double)ReadSingle(memory, FrameStepGlobal) + ReadSingle(memory, instance + 0xC8);
		uint motion = memory.ReadUInt32(MotionGlobal);
		memory.WriteUInt32(instance + 0xC8, BitConverter.SingleToUInt32Bits((float)frame));
		uint last = unchecked(memory.ReadUInt32(motion + 4) - 1);
		double limit = (double)unchecked((int)last) + ReadSingle(memory, UnsignedBiasTable + (last >> 31) * 4);
		if (!(limit >= frame))
			memory.WriteUInt32(instance + 0xC8, 0);
		host.UpdatePanelBase(instance);
	}

	/// <summary>
	/// The <c>0x0066D700</c> draw (thiscall): when the virtual at +0x24 (arguments 0x44098000 and 0x42200000) accepts, polls the serial, sets the six model part
	/// frames from the first or second texture index by the mode at +0x8C, then draws the beam model pair at the position (+0x38) turned by the angle at +0x60, bracketed
	/// by the animator calls when the poll fired.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D700)]
	public static void Draw(uint instance, INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, ReadSlot(memory, instance, 0x24), [0x44098000, 0x42200000]) == 0)
			return;
		uint polled = PollSerialChange(memory, host);
		uint mode = memory.ReadUInt32(instance + 0x8C);
		if (mode == 0)
		{
			if (unchecked((int)memory.ReadUInt32(FirstFrameGlobal)) >= 0)
				SetPartFrames(FirstFrameGlobal, memory, host);
		}
		else if (mode == 1)
		{
			if (unchecked((int)memory.ReadUInt32(SecondFrameGlobal)) >= 0)
				SetPartFrames(SecondFrameGlobal, memory, host);
		}
		if (polled != 0)
		{
			host.EnterBeamDrawState();
			ForwardTextureToAnimator(memory, host);
		}
		BindBeamTextures(memory, host);
		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + 0x38));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BeginBeamPass();
		host.DrawBeamModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		host.DisableRenderState();
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		uint frame = memory.ReadUInt32(instance + 0xC8);
		host.DrawPosedBeamModel(model, memory.ReadUInt32(MotionGlobal), frame);
		host.RestoreRenderState();
		host.EndBeamPass();
		host.PopMatrix();
		if (polled != 0)
		{
			FinishAnimator(memory, host);
			host.LeaveBeamDrawState();
		}
	}

	/// <summary>
	/// The <c>0x0066DB88</c> resource load (cdecl): constructs the beam archive (0x440 bytes) into <see cref="ArchiveGlobal"/>, reads the motion, texture list and model chain into
	/// the part globals, looks up the three texture indexes and creates the animator. When the allocation fails the archive calls run with a zero archive, as in the original.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The animator, which the original leaves in <c>eax</c>.</returns>
	[Original(0x0066DB88)]
	public static uint LoadResources(INativeMemory memory, IBeamDisplayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateModelMemory(0x440);
		if (archive != 0)
			host.ConstructArchive(archive, 5, ArchiveDescriptor, 0, 0, 0);
		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
			host.PrepareArchive(archive);
		memory.WriteUInt32(MotionGlobal, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(TexturesGlobal, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		uint root = memory.ReadUInt32(model + 0x2C);
		uint node0 = memory.ReadUInt32(root + 0x2C);
		uint node1 = memory.ReadUInt32(node0 + 0x30);
		uint node2 = memory.ReadUInt32(node1 + 0x30);
		uint node3 = memory.ReadUInt32(node2 + 0x30);
		memory.WriteUInt32(PartTable, memory.ReadUInt32(node0 + 4));
		memory.WriteUInt32(PartTable + 4, memory.ReadUInt32(node1 + 4));
		memory.WriteUInt32(LastSerialGlobal, 0);
		memory.WriteUInt32(PartTable + 8, memory.ReadUInt32(node2 + 4));
		memory.WriteUInt32(PartTable + 0xC, memory.ReadUInt32(node3 + 4));
		memory.WriteUInt32(PartTable + 0x10, memory.ReadUInt32(memory.ReadUInt32(node3 + 0x30) + 4));
		uint branch = memory.ReadUInt32(root + 0x30);
		memory.WriteUInt32(PartTable + 0x14, memory.ReadUInt32(branch + 4));
		memory.WriteUInt32(LastPartGlobal, memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(branch + 0x30) + 0x30) + 4));
		memory.WriteUInt32(FirstFrameGlobal, host.FindTextureIndex(memory.ReadUInt32(TexturesGlobal), FirstTextureName));
		memory.WriteUInt32(SecondFrameGlobal, host.FindTextureIndex(memory.ReadUInt32(TexturesGlobal), SecondTextureName));
		uint third = host.FindTextureIndex(memory.ReadUInt32(TexturesGlobal), ThirdTextureName);
		uint animatedPart = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(root + 0x30) + 0x30) + 0x30);
		memory.WriteUInt32(AnimatorTextureGlobal, third);
		memory.WriteUInt32(AnimatorGlobal, 0);
		uint animator = host.CreateBeamAnimator(1, animatedPart, third);
		memory.WriteUInt32(AnimatorGlobal, animator);
		return animator;
	}

	private static void SetPartFrames(uint source, INativeMemory memory, IBeamDisplayHost host)
	{
		for (uint offset = 0; offset < 0x18; offset += 4)
			host.SetModelPartFrame(memory.ReadUInt32(PartTable + offset), memory.ReadUInt32(source) & 0xFFFF);
	}

	private static void StoreCommon(uint instance, uint vtable, uint typeGlobal, INativeMemory memory, IBeamDisplayHost host)
	{
		int mode = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		memory.WriteUInt32(instance, vtable);
		uint type = memory.ReadUInt32(typeGlobal);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 4, type);
		int sign = mode >> 31;
		int reduced = unchecked((((mode ^ sign) - sign) & 1 ^ sign) - sign);
		double magnitude = host.GetAbsoluteValue(BitConverter.SingleToUInt32Bits((float)reduced));
		memory.WriteUInt32(instance + 0x8C, unchecked((uint)FloatingPointMath.TruncateToInt32(magnitude)));
	}

	private static void SetBit0(uint instance, INativeMemory memory) =>
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));

	private static uint FinishConstruct(uint instance, INativeMemory memory, IBeamDisplayHost host)
	{
		memory.WriteUInt32(instance + 0xAC, 0x41700000);
		if (host.GetBuildMode() != 1)
		{
			memory.WriteUInt32(instance + 0xC4, 0);
			return instance;
		}
		uint region = host.AllocateModelMemory(0xE8);
		if (region != 0)
			host.ConstructPartyWarpRegion(region, unchecked(instance + 0x38), 0x41A00000);
		memory.WriteUInt32(instance + 0xC4, region);
		return instance;
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);
}
