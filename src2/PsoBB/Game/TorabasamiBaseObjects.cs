using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the torabasami field objects (<c>bm_fs_obj_o_torabasami.bml</c>, <c>bm_obj_ruins_pillar.bml</c> and
/// <c>bm_obj_seabed_pillar.bml</c>): the base object on vtable <c>0x00B2D7C0</c>, the derived object on <c>0x00B2D940</c> and the
/// part object whose draw lives at <c>0x0063CD64</c>.
/// </summary>
public interface ITorabasamiBaseHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from a vtable) with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0063A198: the constructor of the object base, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructObjectBase(uint instance, uint parent);

	/// <summary>0x0063A148: the destructor of the object base (thiscall).</summary>
	void DestroyObjectBase(uint instance);

	/// <summary>0x0063B564: the destructor of the derived object (thiscall).</summary>
	void DestroyDerivedObject(uint instance);

	/// <summary>0x0063DCD0: runs the part object's inactive update (thiscall).</summary>
	void UpdatePartInactive(uint instance);

	/// <summary>0x0077A1F4: finishes the base setup once the position is stored (thiscall).</summary>
	void FinishBaseSetup(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a descriptor (thiscall, five arguments; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint kind, uint descriptor);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x0078E9B0: finds the node with number <paramref name="id"/> in a model tree (cdecl, two arguments).</summary>
	uint FindNode(uint model, uint id);

	/// <summary>0x0066F3D4: creates the attached effect object from a kind, a model node and a variant (cdecl, three arguments).</summary>
	uint CreateEffect(uint kind, uint node, uint variant);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetCurrentArea();

	/// <summary>0x00770738: the object attached to the object in <c>ecx</c>, or zero (thiscall).</summary>
	uint GetAttachedObject(uint instance);

	/// <summary>0x007706B0: attaches an object to the object in <c>ecx</c> (thiscall, one argument, ret 4).</summary>
	void SetAttachedObject(uint instance, uint target);

	/// <summary>0x006946A8: refreshes the attachment state of an object (cdecl, two arguments).</summary>
	void RefreshAttachment(uint instance, int value);

	/// <summary>0x007714CC: finds the target id for a value (object in <c>ecx</c>, two arguments, ret 8); the low word is used.</summary>
	uint FindTarget(uint instance, uint value, uint flag);

	/// <summary>0x0068D5A8: the player object with the given id, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint id);

	/// <summary>0x00685514: activates the player object in <c>ecx</c> (thiscall).</summary>
	void ActivatePlayer(uint player);

	/// <summary>0x007A9180: the squared horizontal distance between two positions, returned in st0 (cdecl, two arguments).</summary>
	float HorizontalDistanceSquared(uint first, uint second);

	/// <summary>0x006937C8: applies a hit to the object in <c>ecx</c> (thiscall, four stack words, ret 0x10; the last word is zero and not compared).</summary>
	void ApplyHit(uint target, uint position, float radius, uint delay, ushort flags);

	/// <summary>0x008144B0: starts a map event (cdecl, five arguments).</summary>
	void StartEvent(uint id, uint source, uint position, uint first, uint second);

	/// <summary>0x00482A10: reads a dword global (cdecl).</summary>
	uint ReadSceneGlobal();

	/// <summary>0x00506798: tries to claim the object for the scene (cdecl, one argument); nonzero on success.</summary>
	uint ClaimForScene(uint instance);

	/// <summary>0x007A94A0: selects the draw pass (cdecl, one argument).</summary>
	void SelectDrawPass(uint pass);

	/// <summary>0x007A94B0: restores the draw pass.</summary>
	void RestoreDrawPass();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830B74: translates the matrix in <c>ecx</c> by three floats given as raw dwords on the stack (ret 0xC).</summary>
	void TranslateByComponents(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0050212C: sets a pair of render parameters (cdecl, two arguments).</summary>
	void SetRenderParameters(uint first, uint second);

	/// <summary>0x005022DC: opens a render override (cdecl, one argument).</summary>
	void PushRenderOverride(uint id);

	/// <summary>0x005022A0: closes the render override.</summary>
	void PopRenderOverride();

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModelNode(uint node);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00835F78: starts a motion draw (no arguments; <c>ecx</c> is ignored).</summary>
	void BeginMotionDraw();

	/// <summary>0x0083603C: ends a motion draw.</summary>
	void EndMotionDraw();

	/// <summary>0x00835068: starts a model draw (no arguments).</summary>
	void BeginModelDraw();

	/// <summary>0x00835078: ends a model draw (no arguments).</summary>
	void EndModelDraw();

	/// <summary>0x00835574: draws a model node tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0083A308: stores the draw callback the posed draw runs (cdecl, one argument).</summary>
	void SetDrawCallback(uint callback);
}

/// <summary>Reads and writes the floats and records the torabasami objects share.</summary>
internal static class TorabasamiMemory
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	public static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>The state word at +0x330, sign-extended as the original reads it.</summary>
	public static int ReadState(INativeMemory memory, uint instance) => (short)memory.ReadUInt16(instance + 0x330);

	/// <summary>The truncating <c>fistp</c> with the round-toward-zero control word: out-of-range values and NaN give the integer indefinite.</summary>
	public static int TruncateToInt(double value) =>
		double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)Math.Truncate(value);
}

/// <summary>
/// The torabasami base object (vtable <c>0x00B2D7C0</c>, <c>bm_fs_obj_o_torabasami.bml</c> or one of the pillar archives): a trap
/// that waits, arms, tracks a target and attaches itself to it, drawn from a three-piece model tree.
/// </summary>
public static class TorabasamiBaseObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2D7C0;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C6844;

	/// <summary>The global holding the parent task passed to the constructor.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F1D0;

	/// <summary>The global holding the attached effect object.</summary>
	public const uint EffectGlobal = 0x00A8F1D4;

	/// <summary>The global holding the effect variant (1 or 2).</summary>
	public const uint EffectVariantGlobal = 0x00A8F1C4;

	/// <summary>The global holding the node data word of the effect node.</summary>
	public const uint EffectNodeDataGlobal = 0x00A8F1C8;

	/// <summary>The global holding the last sync value the effect was told about.</summary>
	public const uint EffectSyncedGlobal = 0x00A8F1CC;

	/// <summary>The global holding the id of the switch object the trap reports for.</summary>
	public const uint SwitchIdGlobal = 0x00A9C4F4;

	/// <summary>The global holding the sync value the effect follows.</summary>
	public const uint EffectSyncGlobal = 0x00A9C4EC;

	/// <summary>The global that is 1 while the draw is suppressed.</summary>
	public const uint DrawSuppressGlobal = 0x00A16380;

	/// <summary>The collider template table (one entry).</summary>
	public const uint ColliderTable = 0x009C684C;

	/// <summary>The descriptor of <c>bm_obj_seabed_pillar.bml</c>.</summary>
	public const uint SeabedPillarDescriptor = 0x009C6834;

	/// <summary>The descriptor of <c>bm_obj_ruins_pillar.bml</c>.</summary>
	public const uint RuinsPillarDescriptor = 0x009C681C;

	/// <summary>The descriptor of <c>bm_fs_obj_o_torabasami.bml</c>.</summary>
	public const uint TorabasamiDescriptor = 0x009C6804;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x364;

	private const int ArchiveSize = 0x440;
	private const uint PieceOverrideId = 0x38E;
	private static readonly float CountLimit = BitConverter.UInt32BitsToSingle(0x40E00000);
	private static readonly float DelayLimit = BitConverter.UInt32BitsToSingle(0x41226666);

	/// <summary>
	/// The 0x0063BFD4 factory (cdecl, one argument): allocates 0x364 bytes and, when that works, runs <see cref="Construct"/> with the
	/// parent global and the spawn record. Returns the object or zero.
	/// </summary>
	[Original(0x0063BFD4)]
	public static uint Create(uint spawn, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint block = host.Allocate(InstanceSize);
		if (block == 0)
			return 0;
		return Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x0063C638 constructor (thiscall, two arguments, ret 8): runs the base constructor with the parent, stores the vtable and type
	/// name, calls vtable slot 5 with the spawn record, mirrors the position into the saved vectors, takes the model and textures of the
	/// archive, derives the radius, the frame budget and the armed flag, and registers the collider. Returns the object.
	/// </summary>
	[Original(0x0063C638)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructObjectBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [spawn]);
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0x2A4, x);
		memory.WriteUInt32(instance + 0x2A8, y);
		memory.WriteUInt32(instance + 0x2AC, z);
		memory.WriteUInt32(instance + 0x298, x);
		memory.WriteUInt32(instance + 0x29C, y);
		memory.WriteUInt32(instance + 0x2A0, z);
		memory.WriteUInt32(instance + 0x44, x);
		memory.WriteUInt32(instance + 0x48, y);
		memory.WriteUInt32(instance + 0x4C, z);
		host.FinishBaseSetup(instance);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint record = memory.ReadUInt32(archive + 0x42C);
		uint model = memory.ReadUInt32(record + 8);
		uint textures = memory.ReadUInt32(record + 0xC);
		float radius = (float)((double)TorabasamiMemory.ReadSingle(memory, instance + 0x68) * 0.5 + 30.0);
		memory.WriteUInt32(instance + 0x34, model);
		TorabasamiMemory.WriteSingle(memory, instance + 0x33C, radius);
		TorabasamiMemory.WriteSingle(memory, instance + 0x340, radius);
		memory.WriteUInt32(instance + 0x24, textures);
		memory.WriteUInt16(instance + 0x32E, 0);
		memory.WriteUInt16(instance + 0x330, 0);
		int frames = unchecked((int)memory.ReadUInt32(instance + 0x84) + 0x1E);
		if (frames <= 0)
			frames = 0;
		memory.WriteUInt32(instance + 0x358, unchecked((uint)frames));
		memory.WriteUInt32(instance + 0x35C, unchecked((uint)frames));
		memory.WriteUInt16(instance + 0x344, 0xFFFF);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliders(instance);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x60000000);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0x350, 0);
		memory.WriteUInt32(instance + 0x34C, 0);
		memory.WriteUInt32(instance + 0x354, 0);
		memory.WriteUInt32(instance + 0x360, unchecked((int)memory.ReadUInt32(instance + 0x64)) > 0 ? 1u : 0u);
		return instance;
	}

	/// <summary>The 0x0063C5D0 destructor: stores <see cref="Vtable"/>, removes the object from the entity table, releases its colliders and runs the base destructor.</summary>
	[Original(0x0063C5D0)]
	public static void Destroy(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyObjectBase(instance);
	}

	/// <summary>The 0x0063CCFC deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0063CCFC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The 0x0063C08C archive loader: clears the effect global, picks the descriptor and effect variant by area (the seabed pillar for
	/// areas 0x17 to 0x1D, 0x22 and 0x23, the ruins pillar with variant 2 for 0x13 and 0x14, the torabasami otherwise), allocates and
	/// constructs the archive, records the effect node data and creates the effect from node 2 of model 0.
	/// </summary>
	[Original(0x0063C08C)]
	public static void LoadArchive(INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(EffectGlobal, 0);
		int area = host.GetCurrentArea();
		uint descriptor = TorabasamiDescriptor;
		uint variant = 1;
		if (unchecked((uint)area - 0x13) <= 0x10)
		{
			if (area is 0x13 or 0x14)
			{
				descriptor = RuinsPillarDescriptor;
				variant = 2;
			}
			else if (area is (>= 0x17 and <= 0x1D) or 0x22 or 0x23)
			{
				descriptor = SeabedPillarDescriptor;
			}
		}
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 1, descriptor);
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint model = host.GetArchiveModel(archive, 0);
		uint node = host.FindNode(model, 2);
		uint data = memory.ReadUInt32(node + 4);
		memory.WriteUInt32(EffectSyncedGlobal, 0);
		memory.WriteUInt32(EffectNodeDataGlobal, data);
		memory.WriteUInt32(EffectVariantGlobal, variant);
		memory.WriteUInt32(EffectGlobal, host.CreateEffect(1, node, variant));
	}

	/// <summary>The 0x0063C050 release: deletes the effect object through its vtable slot 0 and the archive through its deleting destructor, clearing both globals.</summary>
	[Original(0x0063C050)]
	public static void ReleaseArchive(INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(EffectGlobal);
		if (effect != 0)
		{
			host.CallVirtual(effect, TorabasamiMemory.ReadSlot(memory, effect, 0), [1]);
			memory.WriteUInt32(EffectGlobal, 0);
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The 0x0063C55C draw (vtable slot 2): unless the suppress global is 1, asks vtable slot 9 (400, 20) whether the object is visible
	/// and stores the answer at +0x348. A visible object whose flag at +0x360 is set skips the draw when the scene claims it; otherwise the
	/// draw pass 3 is selected and <see cref="DrawFlagged"/> or <see cref="DrawUnflagged"/> runs.
	/// </summary>
	[Original(0x0063C55C)]
	public static void Draw(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(DrawSuppressGlobal) == 1)
			return;
		uint visible = host.CallVirtual(instance, TorabasamiMemory.ReadSlot(memory, instance, 0x24), [0x43C80000, 0x41A00000]);
		memory.WriteUInt32(instance + 0x348, visible);
		if (visible != 1)
			return;
		if (memory.ReadUInt32(instance + 0x360) != 0 && host.ReadSceneGlobal() != 0 && host.ClaimForScene(instance) != 0)
			return;
		host.SelectDrawPass(3);
		if (memory.ReadUInt32(instance + 0x360) != 0)
			DrawFlagged(instance, memory, host);
		else
			DrawUnflagged(instance, memory, host);
		host.RestoreDrawPass();
	}

	/// <summary>
	/// The 0x0063C2BC draw of an object with the flag at +0x360 set: draws the three model pieces (the first two lifted by the floats at
	/// +0x34C and +0x350, the last turned by the angle at +0x354) with the textures bound, a render override and render parameters per piece.
	/// </summary>
	[Original(0x0063C2BC)]
	public static void DrawFlagged(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint node = memory.ReadUInt32(instance + 0x34);
		TranslateLifted(instance, node, 0x34C, memory, host);
		DrawPiece(instance, node, memory, host);
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x2C);
		TranslateLifted(instance, node, 0x350, memory, host);
		DrawPiece(instance, node, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x2C);
		host.TranslateMatrix(node + 8);
		DrawPiece(instance, node, memory, host);
		host.PopMatrix();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		host.TranslateMatrix(node + 8);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x354));
		DrawPiece(instance, node, memory, host);
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0063C43C draw of an object with the flag at +0x360 clear: starts a motion draw and runs the attached effect's slot 3 when the
	/// effect exists, draws the same three pieces without a per-piece override, then runs the effect's slot 4 and ends the motion draw.
	/// </summary>
	[Original(0x0063C43C)]
	public static void DrawUnflagged(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(EffectGlobal);
		if (effect != 0)
		{
			host.BeginMotionDraw();
			effect = memory.ReadUInt32(EffectGlobal);
			host.CallVirtual(effect, TorabasamiMemory.ReadSlot(memory, effect, 0xC), [memory.ReadUInt32(EffectVariantGlobal)]);
		}
		host.PushMatrix();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint node = memory.ReadUInt32(instance + 0x34);
		TranslateLifted(instance, node, 0x34C, memory, host);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x2C);
		TranslateLifted(instance, node, 0x350, memory, host);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.DisableRenderState();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x2C);
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		host.TranslateMatrix(node + 8);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x354));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();
		host.PopMatrix();
		effect = memory.ReadUInt32(EffectGlobal);
		if (effect != 0)
		{
			host.CallVirtual(effect, TorabasamiMemory.ReadSlot(memory, effect, 0x10), []);
			host.EndMotionDraw();
		}
	}

	/// <summary>Translates by the node's offset with the float at <paramref name="liftOffset"/> of the object added to its height (<c>float(a + b)</c> in double precision).</summary>
	private static void TranslateLifted(uint instance, uint node, uint liftOffset, INativeMemory memory, ITorabasamiBaseHost host)
	{
		uint x = memory.ReadUInt32(node + 8);
		float y = (float)((double)TorabasamiMemory.ReadSingle(memory, instance + liftOffset) + TorabasamiMemory.ReadSingle(memory, node + 0xC));
		uint z = memory.ReadUInt32(node + 0x10);
		host.TranslateByComponents(0, x, BitConverter.SingleToUInt32Bits(y), z);
	}

	private static void DrawPiece(uint instance, uint node, INativeMemory memory, ITorabasamiBaseHost host)
	{
		host.SetRenderParameters(1, 1);
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushRenderOverride(PieceOverrideId);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopRenderOverride();
	}

	/// <summary>
	/// The 0x0063C7F4 timer step (vtable slot 84): looks up the attached object, refreshes the attachment and runs the phase word at
	/// +0x330. Phases 0 to 2 mark the attached object and count the delay at +0x35C down (re-arming phase 3 when it runs out and
	/// activating the switch player), phase 3 counts +0x350 down into phase 4 and phase 4 counts +0x34C down before detaching the object.
	/// </summary>
	[Original(0x0063C7F4)]
	public static void StepTimers(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint attached = host.GetAttachedObject(instance);
		host.RefreshAttachment(instance, -1);
		int phase = TorabasamiMemory.ReadState(memory, instance);
		if (phase < 0)
			return;
		if (phase <= 1)
		{
			memory.WriteUInt16(instance + 0x330, 2);
		}
		else if (phase != 2)
		{
			if (phase == 3)
			{
				CountDownDelay(instance, memory);
				return;
			}
			if (phase == 4)
				CountDownPhase(instance, memory, host);
			return;
		}
		if (attached == 0)
		{
			uint frames = memory.ReadUInt32(instance + 0x358);
			memory.WriteUInt16(instance + 0x330, 3);
			memory.WriteUInt32(instance + 0x35C, frames);
			return;
		}
		memory.WriteUInt32(attached + 0xD0, 0x3F800000);
		memory.WriteUInt32(attached + 0x30, memory.ReadUInt32(attached + 0x30) | 0x200);
		memory.WriteUInt32(attached + 0xB0, (memory.ReadUInt32(attached + 0xB0) & 0xFFFFFFFE) | 0x100);
		int remaining = unchecked((int)memory.ReadUInt32(instance + 0x35C) - 1);
		if (remaining >= 0)
		{
			memory.WriteUInt32(instance + 0x35C, unchecked((uint)remaining));
			return;
		}
		memory.WriteUInt16(instance + 0x330, 3);
		memory.WriteUInt32(instance + 0x35C, memory.ReadUInt32(instance + 0x358));
		if (memory.ReadUInt16(attached + 0x1C) != memory.ReadUInt32(SwitchIdGlobal))
			return;
		uint player = host.GetPlayer(memory.ReadUInt32(SwitchIdGlobal));
		if (player == 0 || (memory.ReadUInt32(player + 0x33C) & 1) == 0)
			return;
		host.ActivatePlayer(player);
	}

	/// <summary>The phase 3 countdown: subtracts one from the float at +0x350 while it is positive, otherwise moves to phase 4 and clears it.</summary>
	private static void CountDownDelay(uint instance, INativeMemory memory)
	{
		float value = TorabasamiMemory.ReadSingle(memory, instance + 0x350);
		if (value > 0.0f)
		{
			TorabasamiMemory.WriteSingle(memory, instance + 0x350, (float)((double)value - 1.0));
			return;
		}
		memory.WriteUInt16(instance + 0x330, 4);
		memory.WriteUInt32(instance + 0x350, 0);
	}

	/// <summary>
	/// The phase 4 countdown: subtracts one from the float at +0x34C while it is positive, otherwise clears the mode word at +0x32E, the
	/// phase at +0x330 and the countdown, marks no target at +0x344 and detaches the attached object.
	/// </summary>
	private static void CountDownPhase(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		float value = TorabasamiMemory.ReadSingle(memory, instance + 0x34C);
		if (value > 0.0f)
		{
			TorabasamiMemory.WriteSingle(memory, instance + 0x34C, (float)((double)value - 1.0));
			return;
		}
		memory.WriteUInt16(instance + 0x32E, 0);
		memory.WriteUInt16(instance + 0x330, 0);
		memory.WriteUInt32(instance + 0x34C, 0);
		memory.WriteUInt16(instance + 0x344, 0xFFFF);
		host.SetAttachedObject(instance, 0);
	}

	/// <summary>
	/// The 0x0063C990 trigger step (vtable slot 83): refreshes the attachment, then runs the phase at +0x330. Phase 0 counts +0x34C up
	/// to 7 into phase 1, phase 1 counts +0x350 up to 10.15 into phase 2, phase 2 finds and attaches the target and, when it lies within the
	/// radius at +0x33C (squared distance against the squared radius minus the attached object's reach), applies a hit and sets mode 3;
	/// phases 3 and 4 count down as in <see cref="StepTimers"/>.
	/// </summary>
	[Original(0x0063C990)]
	public static void StepTrigger(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.RefreshAttachment(instance, -1);
		switch (TorabasamiMemory.ReadState(memory, instance))
		{
			case 0:
			{
				float value = TorabasamiMemory.ReadSingle(memory, instance + 0x34C);
				if (!(value >= CountLimit))
				{
					TorabasamiMemory.WriteSingle(memory, instance + 0x34C, (float)((double)value + 1.0));
					return;
				}
				memory.WriteUInt16(instance + 0x330, 1);
				memory.WriteUInt32(instance + 0x34C, 0x40E00000);
				return;
			}
			case 1:
			{
				double value = 1.0 + TorabasamiMemory.ReadSingle(memory, instance + 0x350);
				if (!(value >= DelayLimit))
				{
					TorabasamiMemory.WriteSingle(memory, instance + 0x350, (float)value);
					return;
				}
				memory.WriteUInt16(instance + 0x330, 2);
				memory.WriteUInt32(instance + 0x350, 0x41226666);
				return;
			}
			case 2:
				TrackTarget(instance, memory, host);
				return;
			case 3:
				CountDownDelay(instance, memory);
				return;
			case 4:
				CountDownPhase(instance, memory, host);
				return;
			default:
				return;
		}
	}

	private static void TrackTarget(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		uint found = host.FindTarget(instance, memory.ReadUInt32(instance + 0x33C), 0) & 0xFFFF;
		memory.WriteUInt16(instance + 0x344, (ushort)found);
		if (found == 0xFFFF)
		{
			host.SetAttachedObject(instance, 0);
		}
		else
		{
			host.SetAttachedObject(instance, host.GetPlayer(found));
			uint target = host.GetAttachedObject(instance);
			if (target != 0)
			{
				uint position = instance + 0x38;
				float distance = host.HorizontalDistanceSquared(target + 0x38, position);
				uint reach = memory.ReadUInt32(target + 0xA4);
				double radius = (double)TorabasamiMemory.ReadSingle(memory, instance + 0x33C) - TorabasamiMemory.ReadSingle(memory, reach + 0xC);
				TorabasamiMemory.WriteSingle(memory, instance + 0x340, (float)radius);
				if (radius * radius > distance)
				{
					if (memory.ReadUInt16(instance + 0x344) == memory.ReadUInt32(SwitchIdGlobal))
						host.ApplyHit(target, position, (float)radius, memory.ReadUInt32(instance + 0x35C), 0);
					memory.WriteUInt16(instance + 0x32E, 3);
					memory.WriteUInt16(instance + 0x330, 2);
				}
				else
				{
					memory.WriteUInt16(instance + 0x344, 0xFFFF);
					host.SetAttachedObject(instance, 0);
				}
			}
		}
		if (host.GetAttachedObject(instance) == 0)
			memory.WriteUInt16(instance + 0x330, 3);
	}

	/// <summary>
	/// The 0x0063CBE4 effect update (vtable slot 86): when the sync global differs from the remembered one and the effect node data is
	/// set, remembers it and runs the effect's slot 2 (0, 14). Then advances the angle at +0x354 by 0x888 and, for a mode word of 1 to 3
	/// at +0x32E, starts the map event the area selects (0x456, 0x46B, 0x489 or 0x4B5).
	/// </summary>
	[Original(0x0063CBE4)]
	public static void UpdateEffects(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint sync = memory.ReadUInt32(EffectSyncGlobal);
		if (sync != memory.ReadUInt32(EffectSyncedGlobal) && memory.ReadUInt32(EffectNodeDataGlobal) != 0)
		{
			uint effect = memory.ReadUInt32(EffectGlobal);
			memory.WriteUInt32(EffectSyncedGlobal, sync);
			if (effect != 0)
				host.CallVirtual(effect, TorabasamiMemory.ReadSlot(memory, effect, 8), [0, 0xE]);
		}
		memory.WriteUInt32(instance + 0x354, unchecked(memory.ReadUInt32(instance + 0x354) + 0x888));
		int mode = (short)memory.ReadUInt16(instance + 0x32E);
		if (mode <= 0 || mode > 3)
			return;
		uint area = unchecked((uint)host.GetCurrentArea());
		if (area > 0x16)
			return;
		uint id = area switch
		{
			>= 3 and <= 5 => 0x456,
			6 or 7 => 0x46B,
			>= 8 and <= 10 => 0x489,
			0x15 or 0x16 => 0x4B5,
			_ => 0,
		};
		if (id != 0)
			host.StartEvent(id, instance, instance + 0x38, 0, 0);
	}
}

/// <summary>
/// The torabasami derived object (vtable <c>0x00B2D940</c>, constructor <c>0x0063B5B4</c>): the functions of it that sit among the base
/// object's code.
/// </summary>
public static class TorabasamiDerivedObject
{
	/// <summary>The global holding the rank the level is scaled by.</summary>
	public const uint RankGlobal = 0x00A9CD68;

	private const uint LevelOffset = 0x368;

	/// <summary>
	/// The 0x0063BF48 level store: truncates twice the rank plus one plus the float at +0x70 to an integer and stores it at +0x368, zero
	/// when it is negative and otherwise at most 0x1D for rank 3 and 0xE for the other ranks.
	/// </summary>
	[Original(0x0063BF48)]
	public static void StoreLevel(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int rank = unchecked((int)memory.ReadUInt32(RankGlobal));
		double scaled = (double)rank + ((double)rank + 1.0);
		int level = TorabasamiMemory.TruncateToInt(scaled + TorabasamiMemory.ReadSingle(memory, instance + 0x70));
		int limit = rank == 3 ? 0x1D : 0xE;
		if (level < 0)
			level = 0;
		else if (level > limit)
			level = limit;
		memory.WriteUInt32(instance + LevelOffset, unchecked((uint)level));
	}

	/// <summary>The 0x0063CCD8 deleting destructor (ret 4): runs the destructor at 0x0063B564, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0063CCD8)]
	public static void DeletingDestroy(uint instance, uint flags, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DestroyDerivedObject(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0063CCAC forwarder (ret 8): runs vtable slot 23 with the arguments 0 and 1.0 and returns its <c>eax</c>.</summary>
	[Original(0x0063CCAC)]
	public static uint ForwardWithUnitScale(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.CallVirtual(instance, TorabasamiMemory.ReadSlot(memory, instance, 0x5C), [0, 0x3F800000]);
	}

	/// <summary>The 0x0063CCBC forwarder (ret 0x18, six ignored arguments): runs vtable slot 23 with the arguments 0 and 1.0 and returns its <c>eax</c>.</summary>
	[Original(0x0063CCBC)]
	public static uint ForwardWithUnitScaleIgnoringArguments(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.CallVirtual(instance, TorabasamiMemory.ReadSlot(memory, instance, 0x5C), [0, 0x3F800000]);
	}

	/// <summary>The 0x0063CCCC forwarder: runs vtable slot 81 with no arguments and returns its <c>eax</c>.</summary>
	[Original(0x0063CCCC)]
	public static uint ForwardSlot81(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.CallVirtual(instance, TorabasamiMemory.ReadSlot(memory, instance, 0x144), []);
	}
}

/// <summary>
/// The torabasami part object (slots at <c>0x00B2DE5C</c> and <c>0x00B2DE7C</c>): the forwarders, the constant initializer, the guarded
/// update and the posed draw that sit among the base object's code.
/// </summary>
public static class TorabasamiPartObject
{
	/// <summary>The first of the three float globals <see cref="InitializeConstants"/> sets.</summary>
	public const uint ConstantsGlobal = 0x00A8F1EC;

	/// <summary>The draw callback the posed draw runs.</summary>
	public const uint DrawCallback = 0x0063D0E0;

	/// <summary>The 0x0063CD20 forwarder: runs vtable slot 20 and returns its <c>eax</c>.</summary>
	[Original(0x0063CD20)]
	public static uint ForwardSlot20(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.CallVirtual(instance, TorabasamiMemory.ReadSlot(memory, instance, 0x50), []);
	}

	/// <summary>The 0x0063CD28 forwarder: runs vtable slot 21 and returns its <c>eax</c>.</summary>
	[Original(0x0063CD28)]
	public static uint ForwardSlot21(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.CallVirtual(instance, TorabasamiMemory.ReadSlot(memory, instance, 0x54), []);
	}

	/// <summary>The 0x0063CD30 initializer: sets the three float globals at 0x00A8F1EC to 1.0, 8.0 and 1.5.</summary>
	[Original(0x0063CD30)]
	public static void InitializeConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(ConstantsGlobal, 0x3F800000);
		memory.WriteUInt32(ConstantsGlobal + 4, 0x41000000);
		memory.WriteUInt32(ConstantsGlobal + 8, 0x3FC00000);
	}

	/// <summary>The 0x0063CD50 update: runs <c>0x0063DCD0</c> unless the dword at +0xF0 is 1.</summary>
	[Original(0x0063CD50)]
	public static void Update(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0xF0) == 1)
			return;
		host.UpdatePartInactive(instance);
	}

	/// <summary>
	/// The 0x0063CD64 draw: inside a model draw, binds the textures and draws the posed model at +0xC8 with the motion at +0xBC and the
	/// frame at +0xB4 under the draw callback, turned by the angles at +0x60 and +0xD4; with the dword at +0xF0 equal to 1 it draws a
	/// second posed model (+0xFC, +0x100, +0x104) between the render-state calls.
	/// </summary>
	[Original(0x0063CD64)]
	public static void Draw(uint instance, INativeMemory memory, ITorabasamiBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BeginModelDraw();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.PushMatrix();
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0xD4));
		host.SetDrawCallback(DrawCallback);
		host.DrawPosedModel(memory.ReadUInt32(instance + 0xC8), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB4));
		host.SetDrawCallback(0);
		if (memory.ReadUInt32(instance + 0xF0) == 1)
		{
			host.DisableRenderState();
			host.DrawPosedModel(memory.ReadUInt32(instance + 0xFC), memory.ReadUInt32(instance + 0x100), memory.ReadUInt32(instance + 0x104));
			host.RestoreRenderState();
		}
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		host.EndModelDraw();
	}
}
