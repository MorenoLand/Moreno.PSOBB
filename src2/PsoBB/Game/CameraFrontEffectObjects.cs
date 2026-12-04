using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the camera front effect object (vtable <c>0x00B336E0</c>).</summary>
public interface ICameraFrontEffectHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the destructor of the field entity the effect object derives from (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructFieldEntity(uint instance, uint parent);

	/// <summary>0x007BA33C: the set data application the constructor reaches through the vtable's slot 5, whose target it reads from the image (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function the slot holds.</param>
	/// <param name="setData">The set data record.</param>
	void ApplySetDataThroughSlot(uint instance, uint function, uint setData);

	/// <summary>0x0050981C: creates an effect at a position from a kind and flags (cdecl, three arguments).</summary>
	/// <param name="position">The position record.</param>
	/// <param name="kind">The effect kind.</param>
	/// <param name="flags">The creation flags.</param>
	/// <returns>The effect handle.</returns>
	uint CreateEffectHandle(uint position, uint kind, uint flags);

	/// <summary>0x0082D990: pushes a copy of a matrix onto the transformation stack (matrix in <c>ecx</c>, no stack arguments).</summary>
	/// <param name="matrix">The matrix.</param>
	void PushTransformMatrix(uint matrix);

	/// <summary>0x0082DF5C: turns the head of the transformation stack by three angles (<c>ecx</c> = 0, first angle in <c>edx</c>, two stack arguments, ret 8).</summary>
	/// <param name="x">The first angle.</param>
	/// <param name="y">The second angle.</param>
	/// <param name="z">The third angle.</param>
	void RotateEuler(int x, int y, int z);

	/// <summary>0x0082EAB8: transforms a direction by the head of the transformation stack in place (<c>ecx</c> = 0, <c>edx</c> and the one stack argument both hold the vector, ret 4).</summary>
	/// <param name="direction">The three floats of the vector.</param>
	void TransformDirection(Span<float> direction);

	/// <summary>0x0082DA80: pops the transformation stack (no arguments).</summary>
	void PopTransformMatrix();

	/// <summary>0x0082DF08: normalizes the vector in <c>ecx</c> in place; the length returns in <c>st0</c>.</summary>
	/// <param name="vector">The three floats of the vector.</param>
	/// <returns>The length.</returns>
	double NormalizeVector(Span<float> vector);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to the vector in <c>ecx</c> in place.</summary>
	/// <param name="vector">The three floats of the vector.</param>
	/// <param name="addend">The address of the added vector.</param>
	void AddVector(Span<float> vector, uint addend);

	/// <summary>0x00508DB8: moves the effect to a position (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="position">The position record.</param>
	void SetEffectPosition(uint effect, uint position);
}

/// <summary>
/// The camera front effect object: an effect (+0x90) kept at the point that lies a fixed distance ahead of the camera along the camera's
/// facing, which the step recomputes from the camera angles every frame.
/// </summary>
public static class CameraFrontEffectObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B336E0;

	/// <summary>The vtable slot 5 the constructor passes the set data to.</summary>
	public const uint SetDataSlot = 0x00B336F4;

	/// <summary>The class id the constructor stores at +4.</summary>
	public const uint ClassGlobal = 0x009C87E4;

	/// <summary>The camera object (position record at +0x178, the three turn angles at +0x190).</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The matrix pushed while the facing is rotated.</summary>
	public const uint FacingMatrix = 0x00A21740;

	/// <summary>The float the facing is scaled by.</summary>
	public const uint DistanceConstant = 0x00938E80;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x94;

	/// <summary>The offset of the held effect.</summary>
	public const uint EffectOffset = 0x90;

	/// <summary>The effect kind the constructor creates.</summary>
	public const uint EffectKind = 0x200;

	/// <summary>The creation flags the constructor passes.</summary>
	public const uint EffectFlags = 0x800;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The 0x00660064 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660064)]
	public static void DeletingDestroy(uint instance, int flags, INativeMemory memory, ICameraFrontEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => Destroy(address, memory, host), host);
	}

	/// <summary>The 0x00660088 destructor: stores the vtable, releases the held effect (word +8 |= 1, field cleared) and runs the field entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660088)]
	public static void Destroy(uint instance, INativeMemory memory, ICameraFrontEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, (int)EffectOffset, memory);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>The 0x006600FC factory (cdecl, two arguments): allocates <see cref="Size"/> bytes and constructs the object; zero when the allocation failed.</summary>
	/// <param name="parent">The parent task (first argument).</param>
	/// <param name="setData">The set data record (second argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x006600FC)]
	public static uint Create(uint parent, uint setData, INativeMemory memory, ICameraFrontEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, parent, setData, memory, host);
	}

	/// <summary>
	/// The 0x00660174 constructor (ret 8): field entity base, vtable, class id, the set data through vtable slot 5 when there is one, then the
	/// effect created at +0x38 (kind 0x200, flags 0x800) and held at +0x90.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record; zero for none.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00660174)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, ICameraFrontEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassGlobal));
		if (setData != 0)
			host.ApplySetDataThroughSlot(instance, memory.ReadUInt32(SetDataSlot), setData);
		uint effect = host.CreateEffectHandle(instance + 0x38, EffectKind, EffectFlags);
		memory.WriteUInt32(instance + EffectOffset, effect);
		return instance;
	}

	/// <summary>The 0x00660208 step (vtable slot 1): runs <see cref="MoveToCameraFront"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660208)]
	public static void Step(uint instance, INativeMemory memory, ICameraFrontEffectHost host) => MoveToCameraFront(instance, memory, host);

	/// <summary>
	/// The 0x00660210 move: turns the vector (0, 0, -1) by the camera's three angles through the transformation stack, normalizes it, scales each component
	/// by the float at <see cref="DistanceConstant"/>, adds the camera position, stores the result at +0x38 and moves the held effect there.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660210)]
	public static void MoveToCameraFront(uint instance, INativeMemory memory, ICameraFrontEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<float> facing = [0.0f, 0.0f, -1.0f];
		host.PushTransformMatrix(FacingMatrix);
		uint camera = memory.ReadUInt32(CameraGlobal);
		host.RotateEuler(unchecked((int)memory.ReadUInt32(camera + 0x190)), unchecked((int)memory.ReadUInt32(camera + 0x194)),
			unchecked((int)memory.ReadUInt32(camera + 0x198)));
		host.TransformDirection(facing);
		host.PopTransformMatrix();
		host.NormalizeVector(facing);
		float distance = Single(memory, DistanceConstant);
		facing[0] = (float)((double)facing[0] * distance);
		facing[1] = (float)((double)facing[1] * distance);
		facing[2] = (float)((double)facing[2] * distance);
		host.AddVector(facing, camera + 0x178);
		memory.WriteUInt32(instance + 0x38, BitConverter.SingleToUInt32Bits(facing[0]));
		memory.WriteUInt32(instance + 0x3C, BitConverter.SingleToUInt32Bits(facing[1]));
		memory.WriteUInt32(instance + 0x40, BitConverter.SingleToUInt32Bits(facing[2]));
		uint effect = memory.ReadUInt32(instance + EffectOffset);
		if (effect != 0)
			host.SetEffectPosition(effect, instance + 0x38);
	}
}
