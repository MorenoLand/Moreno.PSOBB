using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the node-tree door object (vtable <c>0x00B31BC0</c>): a field door that draws a tree of model nodes from a shared archive, with
/// its entity, collider, matrix and sound services.
/// </summary>
public interface INodeTreeDoorHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x00619B10: the field door base destructor (thiscall).</summary>
	void DestroyDoorBase(uint instance);

	/// <summary>0x00619DF0: the field door base constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructDoorBase(uint instance, uint parent);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B9A88: initializes the collider set from a template table in the image (thiscall, two arguments, ret 8).</summary>
	void InitializeColliderTemplate(uint instance, uint template, int count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextureList(uint archive, uint index);

	/// <summary>0x005B8638: the motion record of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (archive in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x0061CDB0: a one-byte nullsub that shows a debug text with a value (cdecl, three arguments).</summary>
	void ShowDebugValue(uint id, uint text, uint value);

	/// <summary>0x0081A588: sets the state of an entity record (cdecl, two arguments).</summary>
	void SetNodeState(uint record, uint state);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830DF8: applies the rotation vector at <paramref name="rotation"/> (<c>ecx</c>) with the node's 0x20 flag in <c>edx</c>.</summary>
	void RotateNode(uint rotation, uint flag);

	/// <summary>0x00831290: scales the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void ScaleNode(uint vector);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModelNode(uint model);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void EnableRenderState();

	/// <summary>0x0082D710: sets the four-float render color from the record at <paramref name="color"/> (cdecl).</summary>
	void SetRenderColor(uint color);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x006134C8: whether a player or NPC is within a squared range of the object (thiscall, one float argument, ret 4).</summary>
	uint IsOccupantWithinRange(uint instance, uint range);

	/// <summary>0x007B52C4: sets <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	uint GetAreaMode();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	void PlaySound(int sound, uint position, uint first, uint second);
}

/// <summary>
/// The node-tree door object on vtable <c>0x00B31BC0</c>: the archive global holds the model archive, +0xB0 and +0xB4 bound a rise, +0xD0 holds the
/// state flags (bit 0 active, bit 0x100000 pulse phase), +0xAC the state and +0xD4 the four-float node color.
/// </summary>
public static class NodeTreeDoorObject
{
	/// <summary>The vtable stored at +0.</summary>
	public const uint Vtable = 0x00B31BC0;

	/// <summary>The vtable slot the constructor passes the spawn record to (slot 5).</summary>
	public const uint SpawnSlot = 0x00B31BD4;

	/// <summary>The global holding the word the constructor stores at +4.</summary>
	public const uint ParentGlobal = 0x009C7988;

	/// <summary>The collider template table the constructor initializes from.</summary>
	public const uint ColliderTemplate = 0x009C798C;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F704;

	/// <summary>The global holding the first highlighted node.</summary>
	public const uint FirstNodeGlobal = 0x00A8F700;

	/// <summary>The global holding the second highlighted node.</summary>
	public const uint SecondNodeGlobal = 0x00A8F6FC;

	/// <summary>The task the factory builds the object under.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The render flags word the highlighted node draw raises bit 0x10 of.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The global the render flags are saved in while a highlighted node draws.</summary>
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The color record the highlighted node draw restores.</summary>
	public const uint DefaultColor = 0x009FF9B0;

	/// <summary>The allocation size of the object the factory builds.</summary>
	public const int ObjectSize = 0xE4;

	private const uint RangeGate = 0x24;
	private const uint DebugSlot = 0x44;
	private const uint RiseThreshold = 0x009371E8;
	private const uint PulseStep = 0x009371CC;
	private const uint PulseUpper = 0x009371D4;
	private const uint PulseLower = 0x009371D8;
	private const uint RiseBase = 0x009371C8;
	private const uint UnsignedCorrection = 0x009371B8;
	private const uint GateRangeSquared = 0x43C80000;
	private const uint GateRangeNear = 0x41A00000;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The 0x00653038 deleting destructor (thiscall, one argument, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x00653038)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, INodeTreeDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0065305C destructor: stores the vtable, unregisters the entity, releases the colliders and runs the door base destructor.</summary>
	[Original(0x0065305C)]
	public static void Destroy(uint instance, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyDoorBase(instance);
	}

	/// <summary>The 0x006530C4 draw (vtable slot 2): draws the active scene when bit 0 of +0xD0 is set and the idle scene otherwise.</summary>
	[Original(0x006530C4)]
	public static void Draw(uint instance, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + 0xD0) & 1) != 0)
			DrawActive(instance, memory, host);
		else
			DrawIdle(instance, memory, host);
	}

	/// <summary>
	/// The 0x006530DC idle draw: when the range gate (vtable slot +0x24, called with 400.0 and 20.0) accepts, resets both highlighted nodes' state to 1, binds the
	/// archive textures, translates to +0x38, rotates by +0x60 and draws the node tree from the archive's model 0.
	/// </summary>
	[Original(0x006530DC)]
	public static void DrawIdle(uint instance, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0);
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeGate), [GateRangeSquared, GateRangeNear]) == 0)
			return;
		host.SetNodeState(memory.ReadUInt32(memory.ReadUInt32(FirstNodeGlobal) + 4), 1);
		host.SetNodeState(memory.ReadUInt32(memory.ReadUInt32(SecondNodeGlobal) + 4), 1);
		host.BindTextures(host.GetArchiveTextureList(memory.ReadUInt32(ArchiveGlobal), 0));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		DrawNodeTree(instance, model, memory, host);
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00653164 node tree draw (thiscall, one argument, ret 4): for each node and its siblings it pushes the matrix, applies the node's translation, rotation
	/// and scale unless its flag bits 1, 2 and 4 skip them, draws its model unless bit 8 skips it (the two highlighted nodes draw tinted), recurses into the
	/// child at +0x2C and pops the matrix.
	/// </summary>
	[Original(0x00653164)]
	public static void DrawNodeTree(uint instance, uint node, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		do
		{
			uint flags = memory.ReadUInt32(node);
			host.PushMatrix();
			if ((flags & 1) == 0)
				host.TranslateMatrix(node + 8);
			if ((flags & 2) == 0)
				host.RotateNode(node + 0x14, flags & 0x20);
			if ((flags & 4) == 0)
				host.ScaleNode(node + 0x20);
			if ((flags & 8) == 0)
			{
				uint model = memory.ReadUInt32(node + 4);
				if (model != 0)
				{
					if (node == memory.ReadUInt32(FirstNodeGlobal) || node == memory.ReadUInt32(SecondNodeGlobal))
						DrawTintedNode(instance, model, memory, host);
					else
						host.DrawModelNode(model);
				}
			}

			uint child = memory.ReadUInt32(node + 0x2C);
			if (child != 0)
				DrawNodeTree(instance, child, memory, host);
			host.PopMatrix();
			node = memory.ReadUInt32(node + 0x30);
		}
		while (node != 0);
	}

	private static void DrawTintedNode(uint instance, uint model, INativeMemory memory, INodeTreeDoorHost host)
	{
		host.DisableRenderState();
		uint flags = memory.ReadUInt32(RenderFlagsGlobal);
		memory.WriteUInt32(SavedRenderFlagsGlobal, flags);
		memory.WriteUInt32(RenderFlagsGlobal, flags | 0x10);
		host.SetRenderColor(instance + 0xD4);
		host.DrawModelNode(model);
		host.SetRenderColor(DefaultColor);
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));
		host.EnableRenderState();
	}

	/// <summary>
	/// The 0x00653240 active draw: when the range gate accepts, sets both highlighted nodes' state to 0, binds the archive textures, translates to +0x38, rotates
	/// by +0x60 and then draws the archive's motion 0 posed at the rise at +0xB0 when that exceeds the threshold, or the node tree otherwise.
	/// </summary>
	[Original(0x00653240)]
	public static void DrawActive(uint instance, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeGate), [GateRangeSquared, GateRangeNear]) == 0)
			return;
		host.SetNodeState(memory.ReadUInt32(memory.ReadUInt32(FirstNodeGlobal) + 4), 0);
		host.SetNodeState(memory.ReadUInt32(memory.ReadUInt32(SecondNodeGlobal) + 4), 0);
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0);
		host.BindTextures(host.GetArchiveTextureList(memory.ReadUInt32(ArchiveGlobal), 0));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		if (ReadSingle(memory, instance + 0xB0) > ReadSingle(memory, RiseThreshold))
		{
			model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0);
			uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
			host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + 0xB0));
		}
		else
		{
			DrawNodeTree(instance, model, memory, host);
		}

		host.PopMatrix();
	}

	/// <summary>The 0x00653308 debug readout (vtable slot +0x48): calls vtable slot +0x44, then shows the debug text for the value at +0xC8.</summary>
	[Original(0x00653308)]
	public static void ShowDebugReadout(uint instance, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DebugSlot), []);
		host.ShowDebugValue(0x00130020, 0x0093723C, memory.ReadUInt32(instance + 0xC8));
	}

	/// <summary>The 0x0065332C archive release: deletes the archive held in <see cref="ArchiveGlobal"/> (when there is one) and clears the global.</summary>
	[Original(0x0065332C)]
	public static void ReleaseArchive(INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x006533C8 constructor (thiscall, two arguments, ret 8): runs the door base constructor, stores the vtable and parent word, passes the spawn record to the
	/// vtable's slot 5, calls slot +0x44, initializes one collider, updates the collider centers and registers the entity. It then clears the rise at +0xB0, sets
	/// the rise bound at +0xB8 to 0.5, the rise base at +0xB4 to the archive's first motion value and +0xD0 to 0x100001, and the node color to white.
	/// </summary>
	[Original(0x006533C8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructDoorBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ParentGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlot), [spawn]);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DebugSlot), []);
		host.InitializeColliderTemplate(instance, ColliderTemplate, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xB8, 0x3F000000);
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		uint count = memory.ReadUInt32(motion + 4);
		memory.WriteUInt32(instance + 0xD0, 0x00100001);
		WriteSingle(memory, instance + 0xB4, (float)((double)unchecked((int)count) + ReadSingle(memory, UnsignedCorrection + (count >> 31) * 4)));
		memory.WriteUInt32(instance + 0xD4, 0x3F800000);
		memory.WriteUInt32(instance + 0xD8, 0x3F800000);
		memory.WriteUInt32(instance + 0xDC, 0x3F800000);
		memory.WriteUInt32(instance + 0xE0, 0x3F800000);
		return instance;
	}

	/// <summary>The 0x0065334C factory (cdecl, one argument): allocates 0xE4 bytes, constructs the object under <see cref="ParentTaskGlobal"/> and returns it, or zero when the allocation fails.</summary>
	[Original(0x0065334C)]
	public static uint Create(uint spawn, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006534CC step (vtable slot 13): while bit 0 of +0xD0 is clear it ramps the value at +0xD8 up or down by 0.1 and toggles bit 0x100000 at its
	/// bounds. While bit 0 is set and an occupant is within range it sets the state at +0xAC to 1, sets bit 8 of collider 0's flags and plays the area's sound at +0x38.
	/// </summary>
	[Original(0x006534CC)]
	public static void Step(uint instance, INativeMemory memory, INodeTreeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = memory.ReadUInt32(instance + 0xD0);
		if ((state & 1) == 0)
		{
			if ((state & 0x100000) != 0)
			{
				double value = (double)ReadSingle(memory, PulseStep) + ReadSingle(memory, instance + 0xD8);
				WriteSingle(memory, instance + 0xD8, (float)value);
				if (value >= ReadSingle(memory, PulseUpper))
					memory.WriteUInt32(instance + 0xD0, state & 0xFFEFFFFF);
			}
			else
			{
				double value = (double)ReadSingle(memory, instance + 0xD8) - ReadSingle(memory, PulseStep);
				WriteSingle(memory, instance + 0xD8, (float)value);
				if (!(value > ReadSingle(memory, PulseLower)))
					memory.WriteUInt32(instance + 0xD0, state | 0x100000);
			}

			return;
		}

		if (host.IsOccupantWithinRange(instance, 0x45992000) != 1)
			return;
		memory.WriteUInt32(instance + 0xAC, 1);
		host.SetColliderFlags(instance, 0, 8);
		int area = unchecked((int)host.GetAreaMode());
		int sound;
		if (area < 0x13)
			sound = 0x558;
		else if (area <= 0x14)
			sound = 0x499;
		else if (area > 0x16)
			sound = 0x558;
		else
			sound = 0x4B0;
		host.PlaySound(sound, instance + 0x38, 0, 0);
	}

	/// <summary>The 0x006535BC rise step (vtable slot 14): advances the value at +0xB0 by +0xB8, or sets it to the bound (<c>0.1</c> past +0xB4) and the state at +0xAC to 2 when it would pass it.</summary>
	[Original(0x006535BC)]
	public static void StepRise(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double bound = (double)ReadSingle(memory, RiseBase) + ReadSingle(memory, instance + 0xB4);
		double next = (double)ReadSingle(memory, instance + 0xB0) + ReadSingle(memory, instance + 0xB8);
		if (next > bound)
		{
			WriteSingle(memory, instance + 0xB0, (float)bound);
			memory.WriteUInt32(instance + 0xAC, 2);
		}
		else
		{
			WriteSingle(memory, instance + 0xB0, (float)next);
		}
	}
}
