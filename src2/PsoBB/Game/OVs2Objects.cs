using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the bm_o_vs2.bml field objects (<see cref="OVs2Archive"/>, <see cref="OVs2NodeObjects"/>, <see cref="OVs2ControlObject"/>, <see cref="OVs2GateObject"/> and <see cref="OVs2StartGoalObject"/>).</summary>
public interface IOVs2ObjectsHost : INativeObjectHost
{
	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument, ret 4).</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>0x007BA33C: copies the spawn record into the object (thiscall, one argument, ret 4); the vtable entry at +0x14.</summary>
	void ApplySetData(uint instance, uint record);

	/// <summary>0x007B9A88: initializes the object's colliders from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x0065F960: allocates and constructs a 0x254-byte attached object from the spawn argument (cdecl, one argument); zero on failure.</summary>
	uint CreateAttachedObject(uint argument);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetLoaderModel(uint archive, int index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetLoaderTextures(uint archive, int index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetLoaderMotion(uint archive, int index);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x00800B5C: releases a loaded texture list (cdecl, one argument).</summary>
	void ReleaseTextures(uint textures);

	/// <summary>0x006086E8: registers a model under a kind with a scale and flags (cdecl, five arguments).</summary>
	void RegisterModel(uint kind, uint model, uint textures, uint scale, uint flags);

	/// <summary>0x00770748: the control object's field entity base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructControlBase(uint instance, uint parent);

	/// <summary>0x0077A1F4: finishes the control object's base setup (thiscall).</summary>
	void InitializeControlBase(uint instance);

	/// <summary>0x0057713C: constructs the control object's part at +0x348 (thiscall).</summary>
	void ConstructControlPart(uint part);

	/// <summary>0x0057739C: arms the control object's part after its limits are set (thiscall).</summary>
	void ArmControlPart(uint part);

	/// <summary>0x005771A4: advances the control object's part (thiscall).</summary>
	void UpdateControlPart(uint part);

	/// <summary>0x0057725C: tests the control object's part against a position vector (thiscall, one argument, ret 4); non-zero when it triggers.</summary>
	uint CheckControlPart(uint part, uint position);

	/// <summary>0x007B52C4: sets the entity's masks (thiscall, two arguments, ret 8).</summary>
	void SetEntityMask(uint instance, uint first, uint second);

	/// <summary>0x007B52EC: sets the entity's state (thiscall, two arguments, ret 8).</summary>
	void SetEntityState(uint instance, uint first, uint second);

	/// <summary>0x006DC358: the session check of the control object's draw (cdecl); 1 skips the trigger test.</summary>
	uint GetSessionMode();

	/// <summary>0x004F7C84: whether the frame is suspended (cdecl); 1 skips the control object's update.</summary>
	uint IsFrameSuspended();

	/// <summary>0x008113BC: raises the update flag on the object's entity record (cdecl, one argument).</summary>
	void MarkLinkedObject(uint instance);

	/// <summary>0x006946A8: evaluates the object against the player target cones (cdecl, two arguments).</summary>
	void BroadcastTargetProbe(uint instance, int mode);

	/// <summary>0x007B4D18: the object registered under an entity id, or zero (cdecl, one argument).</summary>
	uint FindEntity(uint id);

	/// <summary>0x006441F4: constructs a fragment object from a 0x4C-byte record under a parent task (thiscall, two arguments, ret 8).</summary>
	void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x0050B510: spawns the effect <paramref name="kind"/> at a position (cdecl, two arguments).</summary>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	void PlaySound(int sound, uint position, uint first, uint second);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>
	/// Calls the set-data virtual (vtable +0x10, thiscall, two arguments, ret 8) with a record whose first word is <paramref name="mode"/>.
	/// </summary>
	void CallSetData(uint instance, uint function, ushort mode, uint flag);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x00668560: the gate object's base destructor (thiscall).</summary>
	void DestroyGateBase(uint instance);

	/// <summary>0x00668AD8: the gate object's base constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructGateBase(uint instance, uint first, uint second);

	/// <summary>0x00669048: the gate object's base update (thiscall).</summary>
	void UpdateGateBase(uint instance);

	/// <summary>0x00668C58: the gate object's base refresh (thiscall).</summary>
	void RefreshGateBase(uint instance);

	/// <summary>0x0066873C: the start/goal object's base destructor (thiscall).</summary>
	void DestroyStartGoalBase(uint instance);

	/// <summary>0x0066982C: the start/goal object's base constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructStartGoalBase(uint instance, uint first, uint second);

	/// <summary>0x006698E0: the start/goal object's base update (thiscall).</summary>
	void UpdateStartGoalBase(uint instance);

	/// <summary>0x00669BD8: the start/goal object's base refresh (thiscall).</summary>
	void RefreshStartGoalBase(uint instance);

	/// <summary>0x0061CDB0: a one-byte nullsub that shows a debug text (cdecl, two arguments).</summary>
	void ShowDebugText(uint id, uint text);

	/// <summary>0x0078B1C4: the multiplayer session kind (cdecl); 1 is a local session.</summary>
	uint GetSessionKind();
}

/// <summary>Shared constants and helpers of the bm_o_vs2.bml objects.</summary>
internal static class OVs2Common
{
	public const uint ParentGlobal = 0x00ACA350;
	public const uint ArchiveGlobal = 0x00A8F268;
	public const uint SecondArchiveGlobal = 0x00A8F2B8;
	public const uint SecondTexturesGlobal = 0x00A8F2B4;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>
	/// The x87 counter step the update functions share: adds <paramref name="step"/> to the float at <paramref name="counter"/>
	/// (stored as a single), and resets it to zero when the double sum exceeds the motion's last frame
	/// (<paramref name="motion"/>'s count at +4, minus one, as an unsigned value) or is unordered.
	/// </summary>
	public static void StepCounter(INativeMemory memory, uint counter, float step, uint motion)
	{
		double sum = (double)step + ReadSingle(memory, counter);
		WriteSingle(memory, counter, (float)sum);
		double limit = unchecked((uint)(memory.ReadUInt32(unchecked(motion + 4)) - 1));
		if (!(limit >= sum))
			memory.WriteUInt32(counter, 0);
	}
}

/// <summary>
/// The shared bm_o_vs2.bml model archive (<c>0x00A8F268</c>): its loader, the tuning globals and the registration of its model.
/// </summary>
public static class OVs2Archive
{
	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C6CD4;

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The tuning global set to 1.0.</summary>
	public const uint TuningFirstGlobal = 0x00A8F25C;

	/// <summary>The tuning global set to 8.0.</summary>
	public const uint TuningSecondGlobal = 0x00A8F260;

	/// <summary>The tuning global set to 1.5.</summary>
	public const uint TuningThirdGlobal = 0x00A8F264;

	/// <summary>The 0x006406E4 tuning reset: stores 1.0, 8.0 and 1.5 in the three tuning globals.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006406E4)]
	public static void ResetTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00640704 loader: allocates the archive (constructed from <see cref="LoaderRecord"/> unless the allocation fails) into
	/// the archive global, then registers the model of entry 5 under kind 0x3A with scale 10.0.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00640704)]
	public static void Load(INativeMemory memory, IOVs2ObjectsHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(OVs2Common.ArchiveGlobal, archive);
		uint model = host.GetLoaderModel(archive, 5);
		uint textures = host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.ArchiveGlobal), 5);
		host.RegisterModel(0x3A, model, textures, 0x41200000, 0);
	}

	/// <summary>
	/// The 0x006408A4 release: releases the texture list global and clears it, then deletes the second archive (flags 1) and
	/// clears its global when there is one.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006408A4)]
	public static void Release(INativeMemory memory, IOVs2ObjectsHost host)
	{
		host.ReleaseTextures(memory.ReadUInt32(OVs2Common.SecondTexturesGlobal));
		memory.WriteUInt32(OVs2Common.SecondTexturesGlobal, 0);
		uint archive = memory.ReadUInt32(OVs2Common.SecondArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(OVs2Common.SecondArchiveGlobal, 0);
		}
	}
}

/// <summary>The two animated map objects built from entries 4 and 5 of the bm_o_vs2.bml archive (vtables <c>0x00B2E750</c> and <c>0x00B2E780</c>).</summary>
public static class OVs2NodeObjects
{
	/// <summary>The base vtable the constructors store before the object's own.</summary>
	public const uint BaseVtable = 0x00B2E660;

	/// <summary>The vtable of the entry 4 object.</summary>
	public const uint FourthVtable = 0x00B2E750;

	/// <summary>The vtable of the entry 5 object.</summary>
	public const uint FifthVtable = 0x00B2E780;

	/// <summary>The global holding the type the base constructor stores at +4.</summary>
	public const uint BaseTypeGlobal = 0x009C6CE4;

	/// <summary>The global holding the type of the entry 4 object.</summary>
	public const uint FourthTypeGlobal = 0x009C6CF8;

	/// <summary>The global holding the type of the entry 5 object.</summary>
	public const uint FifthTypeGlobal = 0x009C6CFC;

	/// <summary>The collider template of the entry 4 object.</summary>
	public const uint FourthColliders = 0x009C6C50;

	/// <summary>The collider template of the entry 5 object.</summary>
	public const uint FifthColliders = 0x009C6C7C;

	/// <summary>The size of the entry 5 object.</summary>
	public const int FifthSize = 0xD0;

	private const float HeightOffset = 50.0f;

	/// <summary>
	/// The 0x0063FCBC constructor (ret 4): runs the animated map object constructor, stores the base vtable and type, applies the
	/// set data, takes the model and textures of archive entry 4 (the height at +0xC4 is 50.0 plus the model's float at +0x14),
	/// initializes and registers the colliders, creates the attached object (+0xC8), sets +0xCC to 1 and stores the object's vtable
	/// and type.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0063FCBC)]
	public static uint ConstructFourth(uint instance, uint parent, INativeMemory memory, IOVs2ObjectsHost host) =>
		Construct(instance, parent, 4, FourthColliders, FourthVtable, FourthTypeGlobal, memory, host);

	/// <summary>The 0x0063FDA0 factory: allocates <see cref="FifthSize"/> bytes and constructs the entry 5 object in them; zero on failure.</summary>
	/// <param name="parent">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address, or zero.</returns>
	[Original(0x0063FDA0)]
	public static uint CreateFifth(uint parent, INativeMemory memory, IOVs2ObjectsHost host)
	{
		uint instance = host.Allocate(FifthSize);
		if (instance == 0)
			return 0;
		ConstructFifth(instance, parent, memory, host);
		return instance;
	}

	/// <summary>The 0x0063FE18 constructor (ret 4): the same as <see cref="ConstructFourth"/> with archive entry 5, its colliders, vtable and type.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0063FE18)]
	public static uint ConstructFifth(uint instance, uint parent, INativeMemory memory, IOVs2ObjectsHost host) =>
		Construct(instance, parent, 5, FifthColliders, FifthVtable, FifthTypeGlobal, memory, host);

	private static uint Construct(uint instance, uint parent, int entry, uint colliders, uint vtable, uint typeGlobal, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMapObject(instance, memory.ReadUInt32(OVs2Common.ParentGlobal));
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(BaseTypeGlobal));
		host.ApplySetData(instance, parent);
		uint model = host.GetLoaderModel(memory.ReadUInt32(OVs2Common.ArchiveGlobal), entry);
		memory.WriteUInt32(unchecked(instance + 0x34), model);
		float height = (float)((double)HeightOffset + OVs2Common.ReadSingle(memory, unchecked(memory.ReadUInt32(unchecked(model + 4)) + 0x14)));
		OVs2Common.WriteSingle(memory, unchecked(instance + 0xC4), height);
		memory.WriteUInt32(unchecked(instance + 0x24), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.ArchiveGlobal), entry));
		host.InitializeColliders(instance, colliders, 1);
		host.RegisterEntity(instance);
		memory.WriteUInt32(unchecked(instance + 0xC8), host.CreateAttachedObject(parent));
		memory.WriteUInt32(unchecked(instance + 0xCC), 1);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(typeGlobal));
		return instance;
	}
}

/// <summary>
/// The breakable control object (vtable <c>0x00B2E500</c>, 0x368 bytes): a model with a part at +0x348 that breaks into nine
/// fragments, and the receiver of its network records.
/// </summary>
public static class OVs2ControlObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2E500;

	/// <summary>The global holding the type the constructor stores at +4 and the record receiver checks.</summary>
	public const uint TypeGlobal = 0x009C6D00;

	/// <summary>The collider template.</summary>
	public const uint ColliderTemplate = 0x009C6CA8;

	/// <summary>The fragment record template of the set-data break.</summary>
	public const uint SetDataTemplate = 0x009346C0;

	/// <summary>The fragment record template of the record receiver's break.</summary>
	public const uint ReceiveTemplate = 0x00934720;

	/// <summary>The global holding the pointer to the per-entity state table of the record receiver (word pairs).</summary>
	public const uint EntityStateTableGlobal = 0x00AB02BC;

	/// <summary>The largest index of the state table.</summary>
	public const int EntityStateLimit = 0xB9F;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0x368;

	/// <summary>The offset of the signed state word (1 once broken).</summary>
	public const uint StateOffset = 0x32E;

	/// <summary>The offset of the part.</summary>
	public const uint PartOffset = 0x348;

	/// <summary>The offset of the draw check result.</summary>
	public const uint VisibleOffset = 0x364;

	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The vtable slot of the draw check.</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The globals the draw saves and restores around the part's trigger: the saved cells.</summary>
	private const uint SavedFirst = 0x00AAB518;
	private const uint SavedSecond = 0x00AAB504;
	private const uint SavedThird = 0x00AAB500;

	/// <summary>The globals the part's trigger changes.</summary>
	private const uint LiveFirst = 0x00AF034C;
	private const uint LiveSecond = 0x00AF0360;
	private const uint LiveThird = 0x00AF0364;

	private const int FragmentWords = 19;
	private const int FragmentSize = 0x234;
	private const uint ArchiveGlobal = OVs2Common.ArchiveGlobal;

	/// <summary>The 0x0063FEFC factory: allocates <see cref="ObjectSize"/> bytes and constructs the object in them; zero on failure.</summary>
	/// <param name="parent">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address, or zero.</returns>
	[Original(0x0063FEFC)]
	public static uint Create(uint parent, INativeMemory memory, IOVs2ObjectsHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, parent, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0063FF74 constructor (ret 4): runs the base constructors, stores the vtable and type, applies the set data through the
	/// vtable, takes archive entry 6, sets the collision mask and the draw range (800.0, the model's float at +0x14 plus 50.0 and
	/// the object's +0x84 plus 0x100) and arms the part.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0063FF74)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint part = unchecked(instance + PartOffset);
		host.ConstructControlBase(instance, memory.ReadUInt32(OVs2Common.ParentGlobal));
		memory.WriteUInt32(instance, Vtable);
		host.ConstructControlPart(part);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + 0x14)), [parent]);
		host.InitializeControlBase(instance);
		memory.WriteUInt32(unchecked(instance + 0x30), memory.ReadUInt32(unchecked(instance + 0x30)) | 0x60000000);
		memory.WriteUInt32(unchecked(instance + 0x34), host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 6));
		memory.WriteUInt32(unchecked(instance + 0x24), host.GetLoaderTextures(memory.ReadUInt32(ArchiveGlobal), 6));
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.SetEntityMask(instance, 0, 0x08000000);
		host.RegisterEntity(instance);
		uint model = memory.ReadUInt32(unchecked(instance + 0x34));
		uint link = memory.ReadUInt32(unchecked(instance + 0x84));
		memory.WriteUInt16(unchecked(instance + StateOffset), 0);
		memory.WriteUInt32(unchecked(instance + 0x33C), 0x44480000);
		memory.WriteUInt32(unchecked(instance + 0x344), unchecked(link + 0x100));
		OVs2Common.WriteSingle(memory, unchecked(instance + 0x340),
			(float)(OVs2Common.ReadSingle(memory, unchecked(memory.ReadUInt32(unchecked(model + 4)) + 0x14)) + 50.0));
		host.ArmControlPart(part);
		memory.WriteUInt32(unchecked(instance + VisibleOffset), 1);
		return instance;
	}

	/// <summary>
	/// The 0x006400B0 draw (vtable slot 2): advances the part, runs the draw check (slot 9, with +0x33C and +0x340) into +0x364 and,
	/// when it is 1, draws the model at the position turned by the angle; outside a local session it also tests the part and, when it
	/// triggers, runs the part's virtual +0x18 around the draw with three of the part's globals copied across and its virtual +0x1C
	/// afterwards, restoring the globals.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006400B0)]
	public static void Draw(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint part = unchecked(instance + PartOffset);
		host.UpdateControlPart(part);
		uint first = memory.ReadUInt32(unchecked(instance + 0x33C));
		uint second = memory.ReadUInt32(unchecked(instance + 0x340));
		uint visible = host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + DrawCheckSlot)), [first, second]);
		memory.WriteUInt32(unchecked(instance + VisibleOffset), visible);
		if (visible != 1)
			return;
		uint position = unchecked(instance + PositionOffset);
		bool triggered = false;
		if (host.GetSessionMode() != 1)
		{
			triggered = host.CheckControlPart(part, position) != 0;
			if (triggered)
			{
				memory.WriteUInt32(SavedFirst, memory.ReadUInt32(LiveFirst));
				memory.WriteUInt32(SavedSecond, memory.ReadUInt32(LiveSecond));
				memory.WriteUInt32(SavedThird, memory.ReadUInt32(LiveThird));
				host.CallVirtual(part, memory.ReadUInt32(unchecked(memory.ReadUInt32(part) + 0x18)), []);
			}
		}
		host.PushMatrix();
		host.TranslateByVector(position);
		host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
		host.BindTextures(memory.ReadUInt32(unchecked(instance + 0x24)));
		host.DrawModel(memory.ReadUInt32(unchecked(instance + 0x34)));
		host.PopMatrix();
		if (!triggered)
			return;
		host.CallVirtual(part, memory.ReadUInt32(unchecked(memory.ReadUInt32(part) + 0x1C)), []);
		memory.WriteUInt32(LiveSecond, memory.ReadUInt32(SavedSecond));
		memory.WriteUInt32(LiveThird, memory.ReadUInt32(SavedThird));
		memory.WriteUInt32(LiveFirst, memory.ReadUInt32(SavedFirst));
	}

	/// <summary>
	/// The 0x0064019C update (vtable slot 1): unless the frame is suspended, an unbroken object (state word 0) is probed against the
	/// target cones, a broken one (state 1) is marked broken, and any other state is reset to 0 and probed.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064019C)]
	public static void Update(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsFrameSuspended() == 1)
			return;
		int state = (short)memory.ReadUInt16(unchecked(instance + StateOffset));
		if (state == 1)
		{
			MarkBroken(instance, memory, host);
			return;
		}
		if (state != 0)
			memory.WriteUInt16(unchecked(instance + StateOffset), 0);
		ProbeTargets(instance, host);
	}

	/// <summary>The 0x006401D4 mark: marks the linked object (0x008113BC) and sets bit 0 of the flags word at +8.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006401D4)]
	public static void MarkBroken(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.MarkLinkedObject(instance);
		memory.WriteUInt16(unchecked(instance + 8), (ushort)(memory.ReadUInt16(unchecked(instance + 8)) | 1));
	}

	/// <summary>The 0x006401F0 probe: evaluates the object against the player target cones (0x006946A8 with mode -1).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006401F0)]
	public static void ProbeTargets(uint instance, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.BroadcastTargetProbe(instance, -1);
	}

	/// <summary>
	/// The 0x006401FC set-data (vtable slot 4, ret 8): with a record, stores its first word (signed) as the state word, otherwise
	/// takes the stored state; state 0 does nothing, any state but 1 resets the word to 0, and state 1 clears +0x344 and, for a
	/// non-zero <paramref name="flag"/>, runs the break.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The record, or zero.</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006401FC)]
	public static void SetData(uint instance, uint record, uint flag, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short mode;
		if (record != 0)
		{
			mode = (short)memory.ReadUInt16(record);
			memory.WriteUInt16(unchecked(instance + StateOffset), unchecked((ushort)mode));
		}
		else
		{
			mode = (short)memory.ReadUInt16(unchecked(instance + StateOffset));
		}
		ApplyMode(instance, mode, flag, memory, host);
	}

	/// <summary>The 0x006401FC set-data for a record that holds only <paramref name="mode"/> (the record the receiver builds).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="mode">The record's first word.</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	public static void SetDataMode(uint instance, ushort mode, uint flag, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt16(unchecked(instance + StateOffset), mode);
		ApplyMode(instance, (short)mode, flag, memory, host);
	}

	private static void ApplyMode(uint instance, short mode, uint flag, INativeMemory memory, IOVs2ObjectsHost host)
	{
		if (mode == 0)
			return;
		if (mode != 1)
		{
			memory.WriteUInt16(unchecked(instance + StateOffset), 0);
			return;
		}
		memory.WriteUInt32(unchecked(instance + 0x344), 0);
		if (flag == 0)
			return;
		host.SetEntityState(instance, 0, 1);
		Shatter(instance, SetDataTemplate, memory, host);
	}

	/// <summary>
	/// The 0x006403F0 record receiver (cdecl, one argument): finds the object a network record names (entity id at +2, at least
	/// 0x4000) and, for one of this type, applies the record's mode word (+0xC): mode 0 lowers +0x344 to the record's word at +0xE
	/// unless the state is 1, mode 1 breaks the object, and the state is then mirrored into the entity state table and set again
	/// through the set-data virtual. With no such object the record only updates the state table entry it names.
	/// </summary>
	/// <param name="record">The record, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006403F0)]
	public static void ReceiveRecord(uint record, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (record == 0)
			return;
		uint id = memory.ReadUInt16(unchecked(record + 2));
		if (id == 0xFFFF || id < 0x4000)
			return;
		uint instance = host.FindEntity(id);
		if (instance == 0)
		{
			MirrorRecord(record, memory);
			return;
		}
		if (memory.ReadUInt32(unchecked(instance + 4)) != memory.ReadUInt32(TypeGlobal))
			return;
		ushort mode = memory.ReadUInt16(unchecked(record + 0xC));
		if (mode == 0)
		{
			int state = (short)memory.ReadUInt16(unchecked(instance + StateOffset));
			if (state != 1)
			{
				if (state != 0)
					memory.WriteUInt16(unchecked(instance + StateOffset), 0);
				int value = memory.ReadUInt16(unchecked(record + 0xE));
				if (value < unchecked((int)memory.ReadUInt32(unchecked(instance + 0x344))))
					memory.WriteUInt32(unchecked(instance + 0x344), (uint)value);
			}
		}
		else if (mode == 1)
		{
			memory.WriteUInt16(unchecked(instance + StateOffset), 1);
			host.SetEntityState(instance, 0, 1);
			Shatter(instance, ReceiveTemplate, memory, host);
		}
		MirrorState(instance, memory, host);
	}

	private static void MirrorState(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ushort state = memory.ReadUInt16(unchecked(instance + StateOffset));
		uint link = memory.ReadUInt32(unchecked(instance + 0x80));
		ushort second = 0;
		if (link != 0)
		{
			int index = (short)memory.ReadUInt16(unchecked(link + 4));
			if (index >= 0 && index <= EntityStateLimit)
				second = memory.ReadUInt16(unchecked(memory.ReadUInt32(EntityStateTableGlobal) + (uint)index * 4 + 2));
		}
		if (link != 0)
		{
			int index = (short)memory.ReadUInt16(unchecked(link + 4));
			if (index >= 0 && index <= EntityStateLimit)
			{
				uint entry = unchecked(memory.ReadUInt32(EntityStateTableGlobal) + (uint)index * 4);
				memory.WriteUInt16(entry, state);
				memory.WriteUInt16(unchecked(entry + 2), second);
			}
		}
		host.CallSetData(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + 0x10)), state, 0);
	}

	private static void MirrorRecord(uint record, INativeMemory memory)
	{
		uint table = memory.ReadUInt32(EntityStateTableGlobal);
		uint index = memory.ReadUInt32(unchecked(record + 8));
		uint entry = unchecked(table + index * 4);
		short first = (short)memory.ReadUInt16(entry);
		ushort second = memory.ReadUInt16(unchecked(entry + 2));
		if (first == 1)
			return;
		ushort value = memory.ReadUInt16(unchecked(record + 4));
		int slot = (short)index;
		if (slot > EntityStateLimit)
			return;
		uint target = unchecked(table + (uint)slot * 4);
		memory.WriteUInt16(target, value);
		memory.WriteUInt16(unchecked(target + 2), second);
	}

	/// <summary>
	/// Breaks the object: spawns a fragment object for each of archive entries 7 to 15 from the 19-word template at
	/// <paramref name="template"/> (words 3 to 5 from +0x300, word 14 from +0x3C, words 16 and 17 the entry's model and textures),
	/// then spawns effects 0x45 and 0x46 at the position and plays sound 0x552.
	/// </summary>
	private static void Shatter(uint instance, uint template, INativeMemory memory, IOVs2ObjectsHost host)
	{
		Span<uint> record = stackalloc uint[FragmentWords];
		for (int entry = 7; entry <= 15; entry++)
		{
			for (int word = 0; word < FragmentWords; word++)
				record[word] = memory.ReadUInt32(unchecked(template + 4u * (uint)word));
			record[3] = memory.ReadUInt32(unchecked(instance + 0x300));
			record[4] = memory.ReadUInt32(unchecked(instance + 0x304));
			record[5] = memory.ReadUInt32(unchecked(instance + 0x308));
			record[14] = memory.ReadUInt32(unchecked(instance + 0x3C));
			record[16] = host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), entry);
			record[17] = host.GetLoaderTextures(memory.ReadUInt32(ArchiveGlobal), entry);
			uint fragment = host.Allocate(FragmentSize);
			if (fragment != 0)
				host.ConstructFragment(fragment, memory.ReadUInt32(OVs2Common.ParentGlobal), record);
		}
		uint position = unchecked(instance + PositionOffset);
		host.SpawnEffect(position, 0x45);
		host.SpawnEffect(position, 0x46);
		host.PlaySound(0x552, position, 0, 0);
	}
}

/// <summary>The one-way gate object built on the second bm_o_vs2 archive (vtable <c>0x00B2E8E0</c>).</summary>
public static class OVs2GateObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2E8E0;

	/// <summary>The global holding the type the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C6D98;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0x120;

	/// <summary>The debug text shown for a non-negative direction.</summary>
	public const uint NormalText = 0x00934B0C;

	/// <summary>The debug text shown for a negative direction.</summary>
	public const uint OneWayText = 0x00934AEC;

	/// <summary>The debug text id.</summary>
	public const uint TextId = 0x00130021;

	/// <summary>The 0x006407BC deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006407BC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IOVs2ObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006407E0 destructor: stores <see cref="Vtable"/> and runs the gate base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006407E0)]
	public static void Destroy(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyGateBase(instance);
	}

	/// <summary>
	/// The 0x006408D8 update (vtable slot 1): for a non-negative direction (+0x88) advances the frame at +0x100 by 4.0, wrapping to
	/// zero past the motion's last frame (+0x11C), then runs the base update.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006408D8)]
	public static void Update(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (unchecked((int)memory.ReadUInt32(unchecked(instance + 0x88))) < 0)
			return;
		OVs2Common.StepCounter(memory, unchecked(instance + 0x100), 4.0f, memory.ReadUInt32(unchecked(instance + 0x11C)));
		host.UpdateGateBase(instance);
	}

	/// <summary>
	/// The 0x00640930 draw (vtable slot 2): when the draw check (slot 9, with 400.0 and 20.0) passes, draws the posed gate model for a
	/// non-negative direction and the two static parts, with the render state off.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00640930)]
	public static void Draw(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + 0x24)), [0x43C80000, 0x41A00000]) == 0)
			return;
		host.PushMatrix();
		host.TranslateByVector(unchecked(instance + 0x38));
		host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
		host.DisableRenderState();
		if (unchecked((int)memory.ReadUInt32(unchecked(instance + 0x88))) >= 0)
		{
			host.BindTextures(memory.ReadUInt32(unchecked(instance + 0x110)));
			host.DrawPosedModel(memory.ReadUInt32(unchecked(instance + 0x104)), memory.ReadUInt32(unchecked(instance + 0x11C)), memory.ReadUInt32(unchecked(instance + 0x100)));
		}
		host.BindTextures(memory.ReadUInt32(unchecked(instance + 0x114)));
		host.DrawModel(memory.ReadUInt32(unchecked(instance + 0x108)));
		host.RestoreRenderState();
		host.BindTextures(memory.ReadUInt32(unchecked(instance + 0x118)));
		host.DrawModel(memory.ReadUInt32(unchecked(instance + 0x10C)));
		host.PopMatrix();
	}

	/// <summary>The 0x006409CC refresh (vtable slot 18): shows the debug text for the direction (+0x88), running the base refresh first for a non-negative one.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006409CC)]
	public static void ShowDirection(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (unchecked((int)memory.ReadUInt32(unchecked(instance + 0x88))) >= 0)
		{
			host.RefreshGateBase(instance);
			host.ShowDebugText(TextId, NormalText);
		}
		else
		{
			host.ShowDebugText(TextId, OneWayText);
		}
	}

	/// <summary>The 0x00640A04 factory (cdecl, one argument): allocates <see cref="ObjectSize"/> bytes and constructs the object with the task list and the argument; zero on failure.</summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address, or zero.</returns>
	[Original(0x00640A04)]
	public static uint Create(uint argument, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(OVs2Common.ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00640A80 constructor (ret 8): runs the gate base constructor with its two arguments, stores the vtable and type, clears
	/// the frame (+0x100) and takes the models of second-archive entries 2, 0 and 4, their texture lists and the motion of entry 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00640A80)]
	public static uint Construct(uint instance, uint first, uint second, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructGateBase(instance, first, second);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 0x100), 0);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		memory.WriteUInt32(unchecked(instance + 0x104), host.GetLoaderModel(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 2));
		memory.WriteUInt32(unchecked(instance + 0x108), host.GetLoaderModel(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 0));
		memory.WriteUInt32(unchecked(instance + 0x10C), host.GetLoaderModel(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 4));
		memory.WriteUInt32(unchecked(instance + 0x110), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 2));
		memory.WriteUInt32(unchecked(instance + 0x114), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 0));
		memory.WriteUInt32(unchecked(instance + 0x118), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 4));
		memory.WriteUInt32(unchecked(instance + 0x11C), host.GetLoaderMotion(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 1));
		return instance;
	}
}

/// <summary>The start/goal object built on the second bm_o_vs2 archive (vtable <c>0x00B2E940</c>).</summary>
public static class OVs2StartGoalObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2E940;

	/// <summary>The global holding the type the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C6D9C;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0xF0;

	/// <summary>The debug text shown for a non-negative direction.</summary>
	public const uint StartText = 0x00934B48;

	/// <summary>The debug text shown for a negative direction.</summary>
	public const uint GoalText = 0x00934B2C;

	/// <summary>The debug text id.</summary>
	public const uint TextId = 0x00130022;

	/// <summary>The 0x00640830 deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00640830)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IOVs2ObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00640854 destructor: stores <see cref="Vtable"/> and runs the start/goal base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00640854)]
	public static void Destroy(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyStartGoalBase(instance);
	}

	/// <summary>
	/// The 0x00640B84 update (vtable slot 1): advances the frames at +0xC8 (by 4.0) and +0xCC (by 0.25), each wrapping to zero past
	/// its motion's last frame (+0xE8 and +0xEC), then runs the base update.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00640B84)]
	public static void Update(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		OVs2Common.StepCounter(memory, unchecked(instance + 0xC8), 4.0f, memory.ReadUInt32(unchecked(instance + 0xE8)));
		OVs2Common.StepCounter(memory, unchecked(instance + 0xCC), 0.25f, memory.ReadUInt32(unchecked(instance + 0xEC)));
		host.UpdateStartGoalBase(instance);
	}

	/// <summary>
	/// The 0x00640C10 draw (vtable slot 2): when the draw check (slot 9, with 400.0 and 20.0) passes, draws the two posed models at their
	/// frames and the static part, with the render state off.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00640C10)]
	public static void Draw(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + 0x24)), [0x43C80000, 0x41A00000]) == 0)
			return;
		host.PushMatrix();
		host.TranslateByVector(unchecked(instance + 0x38));
		host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(unchecked(instance + 0xDC)));
		host.DrawPosedModel(memory.ReadUInt32(unchecked(instance + 0xD0)), memory.ReadUInt32(unchecked(instance + 0xE8)), memory.ReadUInt32(unchecked(instance + 0xC8)));
		host.BindTextures(memory.ReadUInt32(unchecked(instance + 0xE4)));
		host.DrawPosedModel(memory.ReadUInt32(unchecked(instance + 0xD8)), memory.ReadUInt32(unchecked(instance + 0xEC)), memory.ReadUInt32(unchecked(instance + 0xCC)));
		host.RestoreRenderState();
		host.BindTextures(memory.ReadUInt32(unchecked(instance + 0xE0)));
		host.DrawModel(memory.ReadUInt32(unchecked(instance + 0xD4)));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00640CAC refresh (vtable slot 18): runs the base refresh, then for a non-negative direction (+0x8C) takes the texture
	/// list of second-archive entry 1 into +0xDC and shows the start text, otherwise takes the texture list global and shows the goal text.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00640CAC)]
	public static void ShowDirection(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.RefreshStartGoalBase(instance);
		if (unchecked((int)memory.ReadUInt32(unchecked(instance + 0x8C))) >= 0)
		{
			memory.WriteUInt32(unchecked(instance + 0xDC), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 1));
			host.ShowDebugText(TextId, StartText);
		}
		else
		{
			memory.WriteUInt32(unchecked(instance + 0xDC), memory.ReadUInt32(OVs2Common.SecondTexturesGlobal));
			host.ShowDebugText(TextId, GoalText);
		}
	}

	/// <summary>The 0x00640D08 factory (cdecl, one argument): allocates <see cref="ObjectSize"/> bytes and constructs the object with the task list and the argument; zero on failure.</summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address, or zero.</returns>
	[Original(0x00640D08)]
	public static uint Create(uint argument, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(OVs2Common.ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00640D84 constructor (ret 8): runs the start/goal base constructor, stores the vtable and type, clears the frames, takes
	/// the models of second-archive entries 1, 3 and 5, the texture lists (+0xDC from the texture list global for a negative direction),
	/// and the motions of entries 0 and 2; in a local session a non-negative object is flagged (bit 0 of +8). It finally clears +0xC4.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00640D84)]
	public static uint Construct(uint instance, uint first, uint second, INativeMemory memory, IOVs2ObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructStartGoalBase(instance, first, second);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 0xCC), 0);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		memory.WriteUInt32(unchecked(instance + 0xC8), 0);
		memory.WriteUInt32(unchecked(instance + 0xD0), host.GetLoaderModel(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 1));
		memory.WriteUInt32(unchecked(instance + 0xD4), host.GetLoaderModel(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 3));
		memory.WriteUInt32(unchecked(instance + 0xD8), host.GetLoaderModel(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 5));
		if (unchecked((int)memory.ReadUInt32(unchecked(instance + 0x8C))) < 0)
			memory.WriteUInt32(unchecked(instance + 0xDC), memory.ReadUInt32(OVs2Common.SecondTexturesGlobal));
		else
			memory.WriteUInt32(unchecked(instance + 0xDC), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 1));
		memory.WriteUInt32(unchecked(instance + 0xE0), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 3));
		memory.WriteUInt32(unchecked(instance + 0xE4), host.GetLoaderTextures(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 5));
		memory.WriteUInt32(unchecked(instance + 0xE8), host.GetLoaderMotion(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 0));
		memory.WriteUInt32(unchecked(instance + 0xEC), host.GetLoaderMotion(memory.ReadUInt32(OVs2Common.SecondArchiveGlobal), 2));
		if (host.GetSessionKind() == 1 && unchecked((int)memory.ReadUInt32(unchecked(instance + 0x8C))) >= 0)
			memory.WriteUInt16(unchecked(instance + 8), (ushort)(memory.ReadUInt16(unchecked(instance + 8)) | 1));
		memory.WriteUInt32(unchecked(instance + 0xC4), 0);
		return instance;
	}
}
