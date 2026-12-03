using PsoBB.Core;
using PsoBB.Enemy;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the hanger moto (<c>0x00B293A0</c>), kaifuku moto (<c>0x00B29458</c>), capsule base
/// (<c>0x00B294E0</c>) and jungle tree (<c>0x00B295C0</c>) map objects. The model archive allocation, load and delete
/// (<c>0x008581C5</c>, <c>0x005B7A84</c>, <c>0x004066A8</c>) come from <see cref="INpcBodyModelHost"/>.
/// </summary>
public interface IMotoObjectHost : INpcBodyModelHost
{
	/// <summary>0x005C2F74: frees an object's memory (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void Free(uint instance);

	/// <summary>0x005CABA4: allocates an object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint AllocateObject(int size);

	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyObjectBase(uint instance);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list argument.</param>
	void ConstructObjectBase(uint instance, uint taskList);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The constructor's first argument.</param>
	void ConstructEntityBase(uint instance, uint argument);

	/// <summary>Applies the object's set data (vtable slot 5, <c>0x007BA33C</c>, thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The set data argument.</param>
	void ApplySetData(uint instance, uint argument);

	/// <summary>0x007B9A88: initializes the object's colliders from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The native address of the collider table.</param>
	/// <param name="count">The second argument (always <c>1</c> here).</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: transforms the object's colliders into world space (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void TransformColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity registry (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>The object's in-view check (vtable slot 9, <c>+0x24</c>; thiscall with two range dwords, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first range dword.</param>
	/// <param name="second">The second range dword.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsInView(uint instance, uint first, uint second);

	/// <summary>Calls the function at <paramref name="offset"/> in the object's vtable (thiscall, no arguments).</summary>
	/// <param name="instance">The object (or player) whose vtable is read.</param>
	/// <param name="offset">The vtable offset.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallSlot(uint instance, uint offset);

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not step when it returns <c>1</c>.</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsPaused();

	/// <summary>0x0082D7B0: pushes a copy of the current transformation matrix.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the current transformation matrix.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the current matrix by the vector at <paramref name="vector"/> (vector in <c>ecx</c>).</summary>
	/// <param name="vector">The native address of the vector.</param>
	void Translate(uint vector);

	/// <summary>0x00830B74: translates a matrix by three float components (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	/// <param name="matrix">The matrix (always <c>0</c> here).</param>
	/// <param name="x">The X component's bits.</param>
	/// <param name="y">The Y component's bits.</param>
	/// <param name="z">The Z component's bits.</param>
	void TranslateComponents(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082E9E4: rotates a matrix around the X axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (always <c>0</c> here).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateX(uint matrix, uint angle);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (always <c>0</c> here).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the Z axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (always <c>0</c> here).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateZ(uint matrix, uint angle);

	/// <summary>0x0083A314: rotates a matrix by three angles (matrix in <c>ecx</c>, first angle in <c>edx</c>, two stack arguments, ret 8).</summary>
	/// <param name="matrix">The matrix (always <c>0</c> here).</param>
	/// <param name="first">The angle in <c>edx</c>.</param>
	/// <param name="second">The first stack argument.</param>
	/// <param name="third">The second stack argument.</param>
	void RotateEuler(uint matrix, uint first, uint second, uint third);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="list">The texture list.</param>
	void BindTextures(uint list);

	/// <summary>0x008321D8: draws a model (cdecl).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableFog();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreFog();

	/// <summary>0x00831758: draws a chunk model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawChunkModel(uint model);

	/// <summary>0x0082E1E8: draws a model record plainly (cdecl, one argument).</summary>
	/// <param name="record">The model record.</param>
	void DrawModelPlain(uint record);

	/// <summary>0x0082E6B0: draws a model (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModelWord(uint model);

	/// <summary>0x0083046C: draws a model record posed by a motion at a frame (cdecl, three arguments).</summary>
	/// <param name="record">The model record.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame dword.</param>
	void DrawPosedModel(uint record, uint motion, uint frame);

	/// <summary>Returns the model of a loader entry (<c>0x005B8610</c>, thiscall on the loader, one argument).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetLoaderModel(uint loader, uint index);

	/// <summary>Returns the texture list of a loader entry (<c>0x005B8624</c>, thiscall on the loader, one argument).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetLoaderTextures(uint loader, uint index);

	/// <summary>0x005CDCC0: marks an effect record for release by setting bit 0 of its word at +8 (cdecl, one argument).</summary>
	/// <param name="effect">The effect record.</param>
	void ReleaseEffect(uint effect);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetBuildMode();

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x0068D5A8: the player object in a slot, or zero (cdecl).</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player, or <c>0</c>.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x007A9180: the squared planar distance between two points, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	/// <param name="first">The first point's address.</param>
	/// <param name="second">The second point's address.</param>
	/// <returns>The squared distance.</returns>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x007B5264: the radius of an object's collider, returned in <c>st(0)</c> (thiscall, one argument).</summary>
	/// <param name="instance">The object (or player).</param>
	/// <param name="index">The collider index.</param>
	/// <returns>The radius.</returns>
	float GetColliderRadius(uint instance, uint index);

	/// <summary>0x007773D4: adds HP to a player without exceeding the maximum (thiscall, one argument).</summary>
	/// <param name="player">The player.</param>
	/// <param name="amount">The amount.</param>
	void AddPlayerHp(uint player, int amount);

	/// <summary>0x00777368: adds TP to a player without exceeding the maximum (thiscall, one argument).</summary>
	/// <param name="player">The player.</param>
	/// <param name="amount">The amount.</param>
	void AddPlayerTp(uint player, int amount);

	/// <summary>0x00693348: broadcasts an HP sync for a player (cdecl, three arguments).</summary>
	/// <param name="first">The first argument (always <c>0xFFFF</c> here).</param>
	/// <param name="slot">The player slot.</param>
	/// <param name="hp">The HP.</param>
	void SyncPlayerHp(uint first, uint slot, uint hp);

	/// <summary>0x0068BFE0: a bit mask of what the player can still restore (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The mask.</returns>
	uint GetPlayerRestoreMask(uint player);

	/// <summary>0x00695388: returns 1 when the check <c>0x00687C48</c> returns 0 and bit 4 of the player's status dword (+0x964) is set, else 0 (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsPlayerStatusSet(uint player);

	/// <summary>0x006953F0: whether the player's status effect (<c>0x00698748</c>) is active (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsPlayerEffectActive(uint player);

	/// <summary>0x00695420: clears the player's status effect (<c>0x0069891C</c>, thiscall).</summary>
	/// <param name="player">The player.</param>
	void ClearPlayerEffect(uint player);

	/// <summary>0x006937C8: broadcasts an effect subcommand for a player (thiscall, four arguments, ret 16).</summary>
	/// <param name="player">The player.</param>
	/// <param name="position">The position vector's address.</param>
	/// <param name="radius">The radius float's bits.</param>
	/// <param name="duration">The duration.</param>
	/// <param name="flags">The last argument.</param>
	void BroadcastEffect(uint player, uint position, uint radius, uint duration, uint flags);

	/// <summary>0x0050B7A4: finds an effect record in a set (cdecl, three arguments).</summary>
	/// <param name="set">The set's address.</param>
	/// <param name="id">The effect id.</param>
	/// <param name="size">The third argument (always <c>0x10</c> here).</param>
	/// <returns>The record, or <c>0</c>.</returns>
	uint FindEffect(uint set, uint id, uint size);

	/// <summary>0x00508F14: writes a slot into an effect record's tag (thiscall, one argument).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="slot">The slot.</param>
	void SetEffectTag(uint effect, uint slot);

	/// <summary>0x00814298: plays a sound at a position (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position vector's address.</param>
	/// <param name="offset">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	void PlaySound(uint sound, uint position, uint offset, uint flags);

	/// <summary>0x006134C8: whether a player or NPC is within the squared range (thiscall, one float argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="rangeSquared">The squared range float's bits.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsPlayerNear(uint instance, uint rangeSquared);

	/// <summary>0x00816EEC: whether a switch flag is set (cdecl; the low byte of the result is used).</summary>
	/// <param name="flag">The switch flag.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x006854A8: runs the player's turn routine (thiscall on the player, one argument).</summary>
	/// <param name="player">The player.</param>
	/// <param name="argument">The argument (always <c>-1</c> here).</param>
	void FacePlayer(uint player, int argument);

	/// <summary>0x00685514: broadcasts subcommand 0x2D for the player's slot (thiscall on the player).</summary>
	/// <param name="player">The player.</param>
	void BroadcastPlayerSlot(uint player);

	/// <summary>0x006946A8: shows the object's label (cdecl, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The second argument (always <c>-1</c> here).</param>
	void ShowLabel(uint instance, int argument);

	/// <summary>0x004D83F4: switches the field camera to its first-person preset (cdecl, no arguments).</summary>
	void EnterFirstPerson();

	/// <summary>0x004D7E4C: clears the field camera's first-person state (cdecl, no arguments).</summary>
	void ExitFirstPerson();

	/// <summary>0x008173B4: whether the task and its parents are not queued for destruction (thiscall).</summary>
	/// <param name="task">The task.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsTaskLive(uint task);

	/// <summary>0x006BC800: constructs a quest script thread at a label of a holder (thiscall, two arguments).</summary>
	/// <param name="thread">The thread object.</param>
	/// <param name="holder">The quest script holder.</param>
	/// <param name="label">The label dword.</param>
	void ConstructScriptThread(uint thread, uint holder, uint label);

	/// <summary>0x008172D4: attaches a task to a parent task (thiscall, one argument).</summary>
	/// <param name="task">The task.</param>
	/// <param name="parent">The parent task.</param>
	void AttachTask(uint task, uint parent);
}

/// <summary>Code shared by the moto object classes in <c>0x00628088</c>..<c>0x006296A4</c>.</summary>
internal static class MotoObjectCommon
{
	internal const uint ViewResultOffset = 0xE0;

	internal static uint Read(INativeMemory memory, uint instance, uint offset) =>
		memory.ReadUInt32(unchecked(instance + offset));

	internal static void Write(INativeMemory memory, uint instance, uint offset, uint value) =>
		memory.WriteUInt32(unchecked(instance + offset), value);

	internal static void DeletingDestroy(uint instance, uint flags, Action<uint> destroy, IMotoObjectHost host)
	{
		destroy(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>Translates to a node's vector and draws its model (<c>0x0082D838</c> then <c>0x008321D8</c>).</summary>
	internal static void DrawNode(uint node, INativeMemory memory, IMotoObjectHost host)
	{
		host.Translate(unchecked(node + 8));
		host.DrawModel(memory.ReadUInt32(unchecked(node + 4)));
	}

	/// <summary>Reads the model's pointer from the archive global's parts record (+0x42C).</summary>
	internal static uint PartsRecord(uint archive, INativeMemory memory) => memory.ReadUInt32(unchecked(archive + 0x42C));
}

/// <summary>
/// The hanger moto map object (vtable <c>0x00B293A0</c>) whose unit loads <c>bm_fs_obj_hanger_moto.bml</c>
/// (descriptor <c>0x009C5C4C</c>) into <c>0x00A8ED94</c>. Its draw walks a chain of model nodes, two of them gated by
/// floats at +0x6C and +0x68 and two spun by the angle at +0xC8, which the update advances by <see cref="AngleStep"/>.
/// </summary>
public static class HangerMotoObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B293A0;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C5C5C;

	/// <summary>The collider template table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C5C60;

	/// <summary>The BML descriptor the loader constructs the archive from.</summary>
	public const uint ModelDescriptor = 0x009C5C4C;

	/// <summary>The global holding the loaded model archive (0 when not loaded).</summary>
	public const uint ArchiveGlobal = 0x00A8ED94;

	/// <summary>The global holding the task list the constructor passes to the base constructor.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The offset of the spin angle.</summary>
	public const uint AngleOffset = 0xC8;

	/// <summary>The amount the update adds to the spin angle.</summary>
	public const uint AngleStep = 0x888;

	/// <summary>The offset of the float that gates the first chain node.</summary>
	public const uint FirstGateOffset = 0x6C;

	/// <summary>The offset of the float that gates the last chain node.</summary>
	public const uint LastGateOffset = 0x68;

	/// <summary>
	/// The <c>0x00628088</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00628088)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		MotoObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);
	}

	/// <summary>
	/// The <c>0x006280AC</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases
	/// the colliders (<c>0x007B9C8C</c>) and runs the animated map object destructor (<c>0x006131F4</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006280AC)]
	public static void Destroy(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyObjectBase(instance);
	}

	/// <summary>
	/// The <c>0x00628114</c> draw step (vtable slot 2): when the in-view check (slot 9) is nonzero it pushes the matrix,
	/// translates to the position (+0x38), rotates by the yaw (+0x60), binds the textures (+0x24) and draws the record at
	/// +0x34 and then its chain (+0x2C, +0x30, +0x30), the first of those only when the float at +0x6C is above zero (or
	/// NaN). It then draws the nodes at +0x2C of the fourth and of the fifth chain record under their own matrices, spun
	/// by their angles (+0x1C around Z, +0x14 around X, +0x18 plus the angle at +0xC8 around Y) with render state 0x1C
	/// off, and the sixth chain record's +0x30 node when the float at +0x68 is above zero (or NaN).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00628114)]
	public static void Draw(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint ReadAt(uint address) => memory.ReadUInt32(address);
		if (host.IsInView(instance, MotoObjectCommon.Read(memory, instance, 0xC0), MotoObjectCommon.Read(memory, instance, 0xC4)) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.Translate(unchecked(instance + 0x38));
		host.RotateY(0, MotoObjectCommon.Read(memory, instance, 0x60));
		host.BindTextures(MotoObjectCommon.Read(memory, instance, 0x24));
		uint record = MotoObjectCommon.Read(memory, instance, 0x34);
		MotoObjectCommon.DrawNode(record, memory, host);
		uint first = ReadAt(unchecked(record + 0x2C));
		if (!(0f >= CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + FirstGateOffset))))
		{
			MotoObjectCommon.DrawNode(first, memory, host);
		}
		uint second = ReadAt(unchecked(first + 0x30));
		MotoObjectCommon.DrawNode(second, memory, host);
		uint third = ReadAt(unchecked(second + 0x30));
		MotoObjectCommon.DrawNode(third, memory, host);
		DrawSpinning(instance, ReadAt(unchecked(third + 0x2C)), memory, host);
		uint fifth = ReadAt(unchecked(third + 0x30));
		MotoObjectCommon.DrawNode(fifth, memory, host);
		DrawSpinning(instance, ReadAt(unchecked(fifth + 0x2C)), memory, host);
		uint last = ReadAt(unchecked(fifth + 0x30));
		if (!(0f >= CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + LastGateOffset))))
		{
			MotoObjectCommon.DrawNode(last, memory, host);
		}
		host.PopMatrix();
	}

	private static void DrawSpinning(uint instance, uint node, INativeMemory memory, IMotoObjectHost host)
	{
		host.PushMatrix();
		host.Translate(unchecked(node + 8));
		host.RotateZ(0, memory.ReadUInt32(unchecked(node + 0x1C)));
		host.RotateX(0, memory.ReadUInt32(unchecked(node + 0x14)));
		host.RotateY(0, unchecked(MotoObjectCommon.Read(memory, instance, AngleOffset) + memory.ReadUInt32(unchecked(node + 0x18))));
		host.DisableFog();
		host.DrawModel(memory.ReadUInt32(unchecked(node + 4)));
		host.RestoreFog();
		host.PopMatrix();
	}

	/// <summary>The <c>0x006282A4</c> update step (vtable slot 1): adds <see cref="AngleStep"/> to the spin angle at +0xC8.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006282A4)]
	public static void Update(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		MotoObjectCommon.Write(memory, instance, AngleOffset, unchecked(MotoObjectCommon.Read(memory, instance, AngleOffset) + AngleStep));
	}

	/// <summary>
	/// The <c>0x006282B8</c> archive release: when <see cref="ArchiveGlobal"/> is set, runs the archive's deleting
	/// destructor (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The archive destructor.</param>
	[Original(0x006282B8)]
	public static void ReleaseArchive(INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
		{
			return;
		}
		host.DestroyModel(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The <c>0x00628350</c> constructor (thiscall, one argument): runs the animated map object constructor
	/// (<c>0x006132E4</c>) under the task list (<c>[0x00ACA350]</c>), stores <see cref="Vtable"/> and the dword at
	/// <see cref="TypeWordGlobal"/> at +4, applies the set data (slot 5), takes +0x34 and +0x24 from words +8 and +0xC of the
	/// archive's parts record (+0x42C), sets bit 30 of the flags (+0x30), stores the view ranges 500 and 50 at +0xC0 and
	/// +0xC4, initializes the colliders (<see cref="ColliderTable"/>, 1), transforms them, registers the entity and clears
	/// the spin angle.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="setData">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address (the original's <c>eax</c>).</returns>
	[Original(0x00628350)]
	public static uint Construct(uint instance, uint setData, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructObjectBase(instance, memory.ReadUInt32(TaskListGlobal));
		memory.WriteUInt32(instance, Vtable);
		MotoObjectCommon.Write(memory, instance, 4, memory.ReadUInt32(TypeWordGlobal));
		host.ApplySetData(instance, setData);
		uint parts = MotoObjectCommon.PartsRecord(memory.ReadUInt32(ArchiveGlobal), memory);
		uint flags = MotoObjectCommon.Read(memory, instance, 0x30);
		MotoObjectCommon.Write(memory, instance, 0x34, memory.ReadUInt32(unchecked(parts + 8)));
		MotoObjectCommon.Write(memory, instance, 0x24, memory.ReadUInt32(unchecked(parts + 0xC)));
		MotoObjectCommon.Write(memory, instance, 0x30, flags | 0x40000000);
		MotoObjectCommon.Write(memory, instance, 0xC0, CapsuleMapObjectCommon.RangeA);
		MotoObjectCommon.Write(memory, instance, 0xC4, 0x42480000);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.TransformColliders(instance);
		host.RegisterEntity(instance);
		MotoObjectCommon.Write(memory, instance, AngleOffset, 0);
		return instance;
	}

	/// <summary>
	/// The <c>0x00628430</c> archive loader: allocates and loads the model archive from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored archive (the original's <c>eax</c>).</returns>
	[Original(0x00628430)]
	public static uint LoadArchive(INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}
}

/// <summary>
/// The kaifuku moto recovery machine (vtable <c>0x00B29458</c>), whose unit loads <c>bm_fe_obj_kaifuku_moto.bml</c> or
/// <c>bm_fe_obj_kaifuku_moto_2.bml</c> by area into <c>0x00A8EDB4</c>. Its update scans the players in range: state 0 picks
/// one that can use it, state 1 ramps the effect up and heals, state 2 ramps it down and syncs the player's HP.
/// </summary>
public static class KaifukuMotoObject
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B29458;

	/// <summary>The BML descriptor of the default model.</summary>
	public const uint ModelDescriptor = 0x009C5C94;

	/// <summary>The BML descriptor of the second model, used in areas 0x17..0x1D, 0x22 and 0x23.</summary>
	public const uint SecondModelDescriptor = 0x009C5CAC;

	/// <summary>The global holding the loaded model archive (0 when not loaded).</summary>
	public const uint ArchiveGlobal = 0x00A8EDB4;

	/// <summary>The global holding the local player slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The global holding the number of players in the player table.</summary>
	public const uint PlayerCountGlobal = 0x00AAE168;

	/// <summary>The player table (one pointer per entry).</summary>
	public const uint PlayerTable = 0x00AAD720;

	/// <summary>The global holding the per-frame ramp step (a float).</summary>
	public const uint RampStepGlobal = 0x00A8EDA0;

	/// <summary>The offset of the state dword (0 idle, 1 ramping up, 2 ramping down).</summary>
	public const uint StateOffset = 0xAC;

	/// <summary>The offset of the selected player slot word.</summary>
	public const uint SlotOffset = 0xF4;

	/// <summary>The offset of the ramp value float.</summary>
	public const uint RampOffset = 0xD0;

	/// <summary>The offset of the spin angle dword.</summary>
	public const uint AngleOffset = 0xCC;

	/// <summary>The offset of the raised-part height float the ramp drives.</summary>
	public const uint HeightOffset = 0xE4;

	/// <summary>The amount the spin angle advances per update.</summary>
	public const uint AngleStep = 0x147;

	/// <summary>The bits of <c>22.3f</c>, the top of the ramp.</summary>
	public const uint RampTop = 0x41B26666;

	/// <summary>The amount of HP and TP each ramp step restores.</summary>
	public const int RestoreAmount = 9;

	private const double RangeSquared = 225.0;
	private const double ReachBase = 10.0;
	private const uint PlayerBoundsLimit = 0x1000;
	private const uint LocalSlotNone = 0xFFFF;

	/// <summary>
	/// The <c>0x006284B4</c> destructor (vtable slot 0, with the destructor flags): stores <see cref="Vtable"/>, marks the
	/// two effect records at +0xEC and +0xF0 for release (<c>0x005CDCC0</c>) when set, unregisters the entity
	/// (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>), runs the animated map object destructor
	/// (<c>0x006131F4</c>) and frees the object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006284B4)]
	public static void Destroy(uint instance, uint flags, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		for (uint index = 0; index < 2; index++)
		{
			uint effect = MotoObjectCommon.Read(memory, instance, 0xEC + 4 * index);
			if (effect != 0)
			{
				host.ReleaseEffect(effect);
			}
		}
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyObjectBase(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x0062855C</c> slot 7 getter: the address of the view result dword at +0xE0.</summary>
	/// <param name="instance">The object's address.</param>
	/// <returns>The address of the dword at +0xE0.</returns>
	[Original(0x0062855C)]
	public static uint GetViewResultAddress(uint instance) => unchecked(instance + MotoObjectCommon.ViewResultOffset);

	/// <summary>
	/// The <c>0x00628568</c> slot check (ret 4): <c>1</c> when the build mode (<c>0x006DC358</c>) is 1 or the low word of
	/// <paramref name="slot"/> is the local player slot (<see cref="LocalSlotGlobal"/>), otherwise <c>0</c>.
	/// </summary>
	/// <param name="slot">The slot argument (only its low word counts).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The build mode query.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x00628568)]
	public static uint IsLocalSlot(uint slot, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.GetBuildMode() == 1 || (ushort)slot == memory.ReadUInt32(LocalSlotGlobal) ? 1u : 0u;
	}

	/// <summary>
	/// The <c>0x0062858C</c> draw step (vtable slot 2): when the in-view check (slot 9) is nonzero it pushes the matrix,
	/// translates to the position (+0x38), rotates by the yaw (+0x60), binds the textures (+0x24) and draws the record at
	/// +0x34. It then draws that record's +0x2C child under its own matrix rotated by the angle at +0xCC, and the child's
	/// +0x30 node under another matrix translated by its floats with the height lowered by the ramp value (+0xD0) and
	/// rotated by the negated angle.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x0062858C)]
	public static void Draw(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsInView(instance, MotoObjectCommon.Read(memory, instance, 0xC0), MotoObjectCommon.Read(memory, instance, 0xC4)) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.Translate(unchecked(instance + 0x38));
		host.RotateY(0, MotoObjectCommon.Read(memory, instance, 0x60));
		host.BindTextures(MotoObjectCommon.Read(memory, instance, 0x24));
		uint record = MotoObjectCommon.Read(memory, instance, 0x34);
		MotoObjectCommon.DrawNode(record, memory, host);
		host.PushMatrix();
		uint child = memory.ReadUInt32(unchecked(record + 0x2C));
		host.Translate(unchecked(child + 8));
		host.RotateY(0, MotoObjectCommon.Read(memory, instance, AngleOffset));
		host.DrawModel(memory.ReadUInt32(unchecked(child + 4)));
		host.PopMatrix();
		host.PushMatrix();
		uint node = memory.ReadUInt32(unchecked(child + 0x30));
		float height = (float)((double)CapsuleMapObjectCommon.ReadSingle(memory, unchecked(node + 0xC))
			- CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + RampOffset)));
		host.TranslateComponents(0, memory.ReadUInt32(unchecked(node + 8)), unchecked((uint)BitConverter.SingleToInt32Bits(height)),
			memory.ReadUInt32(unchecked(node + 0x10)));
		host.RotateY(0, unchecked(0u - MotoObjectCommon.Read(memory, instance, AngleOffset)));
		host.DrawModel(memory.ReadUInt32(unchecked(node + 4)));
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0062865C</c> update step (vtable slot 1): nothing while the pause check (<c>0x004F7C84</c>) returns 1.
	/// State 1 runs <see cref="StepRamp"/>, state 2 runs <see cref="StepRelease"/>. In state 0 it advances the spin angle,
	/// clears the selected slot and walks the player table for the first player whose collider reach (10 minus the radius
	/// from <c>0x007B5264</c>) squared exceeds the planar distance squared (<c>0x007A9180</c>) and who can still use the
	/// machine (HP or TP below the maximum, a restore bit from <c>0x0068BFE0</c>, or a status that <c>0x00695388</c> and
	/// <c>0x006953F0</c> allow). It then stores the slot, enters state 1, broadcasts the effect and the player's slot
	/// action when <see cref="IsLocalSlot"/> allows, clears the player's status effect, tags the two effect records
	/// 0x1F6 and 0x1F7 with the slot and plays sound 0x95.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x0062865C)]
	public static void Update(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPaused() == 1)
		{
			return;
		}
		uint state = MotoObjectCommon.Read(memory, instance, StateOffset);
		if (state == 1)
		{
			StepRamp(instance, memory, host);
			return;
		}
		if (state == 2)
		{
			StepRelease(instance, memory, host);
			return;
		}
		if (state != 0)
		{
			return;
		}
		MotoObjectCommon.Write(memory, instance, AngleOffset, unchecked(MotoObjectCommon.Read(memory, instance, AngleOffset) + AngleStep));
		memory.WriteUInt16(unchecked(instance + SlotOffset), 0xFFFF);
		for (uint index = 0; (int)memory.ReadUInt32(PlayerCountGlobal) > index; index++)
		{
			uint player = memory.ReadUInt32(unchecked(PlayerTable + 4 * index));
			if (player == 0)
			{
				continue;
			}
			uint slot = memory.ReadUInt16(unchecked(player + 0x1C));
			if (slot >= PlayerBoundsLimit)
			{
				continue;
			}
			float reach = (float)(ReachBase - host.GetColliderRadius(player, 0));
			double distance = host.PlanarDistanceSquared(unchecked(player + 0x38), unchecked(instance + 0x38));
			if (!((double)reach * reach > distance))
			{
				continue;
			}
			memory.WriteUInt16(unchecked(instance + SlotOffset), (ushort)slot);
			if (!CanUse(player, memory, host))
			{
				continue;
			}
			Engage(instance, player, slot, reach, memory, host);
			return;
		}
	}

	private static bool CanUse(uint player, INativeMemory memory, IMotoObjectHost host)
	{
		if ((short)memory.ReadUInt16(unchecked(player + 0x334)) < (short)memory.ReadUInt16(unchecked(player + 0x2BC)))
		{
			return true;
		}
		if ((short)memory.ReadUInt16(unchecked(player + 0x336)) < (short)memory.ReadUInt16(unchecked(player + 0x2BE)))
		{
			return true;
		}
		if (host.GetPlayerRestoreMask(player) != 0)
		{
			return true;
		}
		return host.IsPlayerStatusSet(player) != 0 && host.IsPlayerEffectActive(player) == 0;
	}

	private static void Engage(uint instance, uint player, uint slot, float reach, INativeMemory memory, IMotoObjectHost host)
	{
		MotoObjectCommon.Write(memory, instance, StateOffset, 1);
		if (IsLocalSlot(slot, memory, host) != 0)
		{
			host.BroadcastEffect(player, unchecked(instance + 0x38), unchecked((uint)BitConverter.SingleToInt32Bits(reach)), 0x3C, 0);
			host.CallSlot(player, 0xD0);
		}
		if (host.IsPlayerStatusSet(player) != 0)
		{
			host.ClearPlayerEffect(player);
		}
		uint effects = unchecked(player + 0x300);
		uint effect = host.FindEffect(effects, 0x1F6, 0x10);
		if (effect != 0)
		{
			host.SetEffectTag(effect, memory.ReadUInt16(unchecked(instance + SlotOffset)));
		}
		effect = host.FindEffect(effects, 0x1F7, 0x10);
		if (effect != 0)
		{
			host.SetEffectTag(effect, memory.ReadUInt16(unchecked(instance + SlotOffset)));
		}
		host.PlaySound(0x95, unchecked(instance + 0x38), 0, 0);
	}

	/// <summary>
	/// The <c>0x006288B4</c> state 2 step: restores HP and TP of the selected player (<see cref="HealSelected"/>), stores
	/// the height <c>22.3 + y - ramp</c> at +0xE4, advances the spin angle and lowers the ramp (+0xD0) by the step
	/// (<see cref="RampStepGlobal"/>) while it stays above zero. When it does not, it returns to state 0, zeroes the ramp
	/// and, when <see cref="IsLocalSlot"/> accepts the selected slot and that player has HP above zero, syncs the
	/// player's HP (<c>0x00693348</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006288B4)]
	public static void StepRelease(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		HealSelected(instance, memory, host);
		double top = (double)BitConverter.Int32BitsToSingle(unchecked((int)RampTop)) + CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + 0x3C));
		double lowered = (double)CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + RampOffset))
			- CapsuleMapObjectCommon.ReadSingle(memory, RampStepGlobal);
		CapsuleMapObjectCommon.WriteSingle(memory, unchecked(instance + HeightOffset), (float)(top - lowered));
		MotoObjectCommon.Write(memory, instance, AngleOffset, unchecked(MotoObjectCommon.Read(memory, instance, AngleOffset) + AngleStep));
		if (lowered > 0.0)
		{
			CapsuleMapObjectCommon.WriteSingle(memory, unchecked(instance + RampOffset), (float)lowered);
			return;
		}
		uint slot = memory.ReadUInt16(unchecked(instance + SlotOffset));
		MotoObjectCommon.Write(memory, instance, StateOffset, 0);
		MotoObjectCommon.Write(memory, instance, RampOffset, 0);
		if (IsLocalSlot(slot, memory, host) == 0)
		{
			return;
		}
		uint player = host.GetPlayer(memory.ReadUInt16(unchecked(instance + SlotOffset)));
		if (player == 0)
		{
			return;
		}
		int hp = (short)memory.ReadUInt16(unchecked(player + 0x334));
		if (hp <= 0)
		{
			return;
		}
		host.SyncPlayerHp(0xFFFF, memory.ReadUInt16(unchecked(instance + SlotOffset)), unchecked((uint)hp));
	}

	/// <summary>
	/// The <c>0x00628960</c> restore step: when the selected slot (+0xF4) is a valid player slot whose player's flags
	/// (+0x30) lack bit 0x800 and whose planar distance squared (<c>0x007A9180</c>) from the object is below 225 (or
	/// unordered), adds 9 HP (<c>0x007773D4</c>) and 9 TP (<c>0x00777368</c>) to that player.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00628960)]
	public static void HealSelected(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint slot = memory.ReadUInt16(unchecked(instance + SlotOffset));
		if (slot == LocalSlotNone || slot >= PlayerBoundsLimit)
		{
			return;
		}
		uint player = host.GetPlayer(slot);
		if (player == 0 || (memory.ReadUInt32(unchecked(player + 0x30)) & 0x800) != 0)
		{
			return;
		}
		if (host.PlanarDistanceSquared(unchecked(player + 0x38), unchecked(instance + 0x38)) >= RangeSquared)
		{
			return;
		}
		host.AddPlayerHp(player, RestoreAmount);
		host.AddPlayerTp(player, RestoreAmount);
	}

	/// <summary>
	/// The <c>0x006289C4</c> state 1 step: restores HP and TP of the selected player (<see cref="HealSelected"/>), stores
	/// the height <c>22.3 + y - ramp</c> at +0xE4 for the raised ramp (step plus ramp value) and advances the spin angle.
	/// While the raised ramp is below 22.3 (or unordered) it stores it at +0xD0; otherwise it enters state 2 and sets the
	/// ramp to <see cref="RampTop"/>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006289C4)]
	public static void StepRamp(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		HealSelected(instance, memory, host);
		float top = BitConverter.Int32BitsToSingle(unchecked((int)RampTop));
		double raised = (double)CapsuleMapObjectCommon.ReadSingle(memory, RampStepGlobal)
			+ CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + RampOffset));
		double height = ((double)top + CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + 0x3C))) - raised;
		CapsuleMapObjectCommon.WriteSingle(memory, unchecked(instance + HeightOffset), (float)height);
		MotoObjectCommon.Write(memory, instance, AngleOffset, unchecked(MotoObjectCommon.Read(memory, instance, AngleOffset) + AngleStep));
		if (!(raised >= top))
		{
			CapsuleMapObjectCommon.WriteSingle(memory, unchecked(instance + RampOffset), (float)raised);
			return;
		}
		MotoObjectCommon.Write(memory, instance, StateOffset, 2);
		MotoObjectCommon.Write(memory, instance, RampOffset, RampTop);
	}

	/// <summary>
	/// The <c>0x00628A2C</c> archive release: when <see cref="ArchiveGlobal"/> is set, runs the archive's deleting
	/// destructor (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The archive destructor.</param>
	[Original(0x00628A2C)]
	public static void ReleaseArchive(INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
		{
			return;
		}
		host.DestroyModel(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The <c>0x00628C4C</c> static initializer: stores the float constants <c>1.0</c>, <c>8.0</c>, <c>1.5</c> and
	/// <c>100.0</c> at <c>0x00A8EDA4</c>..<c>0x00A8EDB0</c> and <c>0.1860...</c> (<c>0x3EBE4B17</c>) at
	/// <see cref="RampStepGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00628C4C)]
	public static void InitializeConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A8EDA4, 0x3F800000);
		memory.WriteUInt32(0x00A8EDA8, 0x41000000);
		memory.WriteUInt32(0x00A8EDAC, 0x3FC00000);
		memory.WriteUInt32(0x00A8EDB0, 0x42C80000);
		memory.WriteUInt32(RampStepGlobal, 0x3EBE4B17);
	}

	/// <summary>
	/// The <c>0x00628C80</c> archive loader: loads <see cref="SecondModelDescriptor"/> when the area (<c>0x00807AC0</c>) is
	/// 0x17..0x1D, 0x22 or 0x23 and <see cref="ModelDescriptor"/> otherwise, through
	/// <see cref="NpcBodyCommon.CreateModel"/>, and stores the result, or <c>0</c>, in <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The area query, allocator and loader.</param>
	/// <returns>The stored archive (the original's <c>eax</c>).</returns>
	[Original(0x00628C80)]
	public static uint LoadArchive(INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint area = host.GetAreaId();
		uint index = unchecked(area - 0x17);
		uint descriptor = index <= 0xC && (index < 7 || index > 10) ? SecondModelDescriptor : ModelDescriptor;
		uint archive = NpcBodyCommon.CreateModel(descriptor, host);
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}
}

/// <summary>
/// The capsule object base (vtable <c>0x00B294E0</c>): a trigger object with a mode (+0xC8) chosen from the set data, a
/// state (+0xAC) and a quest script thread (+0xDC). The capsule classes of <see cref="CapsuleObject"/> and its relatives
/// run on this base.
/// </summary>
public static class CapsuleObjectBase
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B294E0;

	/// <summary>The global holding the local player slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The global holding the quest script holder used for selectors from 100 to 999.</summary>
	public const uint SelectedHolderGlobal = 0x00A95AA8;

	/// <summary>The global holding the quest script holder used otherwise.</summary>
	public const uint DefaultHolderGlobal = 0x00A95AA4;

	/// <summary>The global holding the task the script thread attaches to.</summary>
	public const uint ParentTaskGlobal = 0x00ACA384;

	/// <summary>The bits of <c>4900.0f</c>, the squared range of the player check.</summary>
	public const uint NearRangeSquared = 0x45992000;

	/// <summary>The size of the quest script thread object.</summary>
	public const int ThreadSize = 0x198;

	/// <summary>The offset of the state dword.</summary>
	public const uint StateOffset = 0xAC;

	/// <summary>The offset of the mode dword.</summary>
	public const uint ModeOffset = 0xC8;

	/// <summary>The offset of the condition result dword.</summary>
	public const uint ConditionOffset = 0xCC;

	/// <summary>The offset of the set data value that selects the mode, switch flag and script selector.</summary>
	public const uint SetValueOffset = 0x84;

	/// <summary>The offset of the switch flag (or the value the set data stores).</summary>
	public const uint FlagOffset = 0xD0;

	/// <summary>The offset of the script selector dword.</summary>
	public const uint SelectorOffset = 0xD4;

	/// <summary>The offset of the script label dword.</summary>
	public const uint LabelOffset = 0xD8;

	/// <summary>The offset of the script thread pointer.</summary>
	public const uint ThreadOffset = 0xDC;

	/// <summary>The offset of the word holding the interacting player's slot.</summary>
	public const uint PlayerSlotOffset = 0x94;

	/// <summary>
	/// The <c>0x00628D70</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00628D70)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		MotoObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);
	}

	/// <summary>The <c>0x00628D94</c> destructor: stores <see cref="Vtable"/> and runs the animated map object destructor (<c>0x006131F4</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00628D94)]
	public static void Destroy(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyObjectBase(instance);
	}

	/// <summary>
	/// The <c>0x00628DE4</c> mode setup: copies the set value at +0x84 to +0xD0, stores mode 0 at +0xC8 when it is above
	/// 0xFF, mode 1 when it is negative and mode 2 otherwise, then stores the set values at +0x88 and +0x8C through
	/// <see cref="SetSelector"/> and <see cref="SetLabel"/>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The value at +0xD0 (the original's <c>eax</c>).</returns>
	[Original(0x00628DE4)]
	public static uint SetupMode(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint value = MotoObjectCommon.Read(memory, instance, SetValueOffset);
		MotoObjectCommon.Write(memory, instance, FlagOffset, value);
		MotoObjectCommon.Write(memory, instance, ModeOffset, (int)value > 0xFF ? 0u : (int)value < 0 ? 1u : 2u);
		SetSelector(instance, MotoObjectCommon.Read(memory, instance, 0x88), memory);
		SetLabel(instance, MotoObjectCommon.Read(memory, instance, 0x8C), memory);
		return MotoObjectCommon.Read(memory, instance, FlagOffset);
	}

	/// <summary>The <c>0x00628E44</c> setter (ret 4): stores <paramref name="value"/> at +0xD4, or 0 when it is negative.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="value">The value.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00628E44)]
	public static void SetSelector(uint instance, uint value, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		MotoObjectCommon.Write(memory, instance, SelectorOffset, (int)value < 0 ? 0u : value);
	}

	/// <summary>The <c>0x00628E5C</c> setter (ret 4): stores <paramref name="value"/> at +0xD8, or 0 when it is negative.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="value">The value.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00628E5C)]
	public static void SetLabel(uint instance, uint value, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		MotoObjectCommon.Write(memory, instance, LabelOffset, (int)value < 0 ? 0u : value);
	}

	/// <summary>
	/// The <c>0x00628E74</c> condition (vtable slot 12): in mode 1 it stores and returns whether a player is within range
	/// (<c>0x006134C8</c> with <see cref="NearRangeSquared"/>); in mode 2 whether the switch flag in the low word of +0xD0
	/// (<c>0x00816EEC</c>, low byte) is 1; otherwise it returns the stored result at +0xCC.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x00628E74)]
	public static uint EvaluateCondition(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint mode = MotoObjectCommon.Read(memory, instance, ModeOffset);
		if (mode == 1)
		{
			uint near = host.IsPlayerNear(instance, NearRangeSquared) != 0 ? 1u : 0u;
			MotoObjectCommon.Write(memory, instance, ConditionOffset, near);
			return near;
		}
		if (mode != 2)
		{
			return MotoObjectCommon.Read(memory, instance, ConditionOffset);
		}
		uint set = (byte)host.GetSwitchFlag(memory.ReadUInt16(unchecked(instance + FlagOffset))) == 1 ? 1u : 0u;
		MotoObjectCommon.Write(memory, instance, ConditionOffset, set);
		return set;
	}

	/// <summary>
	/// The <c>0x00628EF4</c> constructor (thiscall, one argument): runs the animated map object constructor
	/// (<c>0x006132E4</c>) with <paramref name="taskList"/>, stores <see cref="Vtable"/> and resets the state and mode
	/// fields (+0xAC, +0xC8, +0xCC, +0xD4, +0xD8, +0xDC to 0, +0xD0 to -1, +0x98 and +0xE0 to 1).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address (the original's <c>eax</c>).</returns>
	[Original(0x00628EF4)]
	public static uint Construct(uint instance, uint taskList, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructObjectBase(instance, taskList);
		memory.WriteUInt32(instance, Vtable);
		MotoObjectCommon.Write(memory, instance, ModeOffset, 0);
		MotoObjectCommon.Write(memory, instance, StateOffset, 0);
		MotoObjectCommon.Write(memory, instance, FlagOffset, 0xFFFFFFFF);
		MotoObjectCommon.Write(memory, instance, ConditionOffset, 0);
		MotoObjectCommon.Write(memory, instance, SelectorOffset, 0);
		MotoObjectCommon.Write(memory, instance, LabelOffset, 0);
		MotoObjectCommon.Write(memory, instance, 0x98, 1);
		MotoObjectCommon.Write(memory, instance, ThreadOffset, 0);
		MotoObjectCommon.Write(memory, instance, MotoObjectCommon.ViewResultOffset, 1);
		return instance;
	}

	/// <summary>The <c>0x00628F50</c> state setter (vtable slot 4, ret 8): stores the signed word at <paramref name="record"/> as the state at +0xAC.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The address of the word.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00628F50)]
	public static void SetState(uint instance, uint record, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		MotoObjectCommon.Write(memory, instance, StateOffset, unchecked((uint)(int)(short)memory.ReadUInt16(record)));
	}

	/// <summary>
	/// The <c>0x00628F60</c> player contact (vtable slot 11, ret 4): with a positive label (+0xD8) a slot other than the
	/// local one clears the interacting slot word (+0x94); the local slot, in state 1 and with a player present
	/// (<c>0x0068D5A8</c>), enters state 2, stores the slot and runs the player's turn routine (<c>0x006854A8</c> with -1).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="slotArgument">The slot argument (only its low word counts).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00628F60)]
	public static void AcceptPlayer(uint instance, uint slotArgument, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint slot = (ushort)slotArgument;
		if ((int)MotoObjectCommon.Read(memory, instance, LabelOffset) <= 0)
		{
			return;
		}
		if (slot != memory.ReadUInt32(LocalSlotGlobal))
		{
			memory.WriteUInt16(unchecked(instance + PlayerSlotOffset), 0xFFFF);
			return;
		}
		uint player = host.GetPlayer(slot);
		if (player == 0 || MotoObjectCommon.Read(memory, instance, StateOffset) != 1)
		{
			return;
		}
		MotoObjectCommon.Write(memory, instance, StateOffset, 2);
		memory.WriteUInt16(unchecked(instance + PlayerSlotOffset), (ushort)slot);
		host.FacePlayer(player, -1);
	}

	/// <summary>
	/// The <c>0x00628FC4</c> draw step (vtable slot 2): stores the in-view result (slot 9) at +0xE0 and draws only when it
	/// is 1. It pushes the matrix, translates to the position (+0x38), rotates by the yaw (+0x60) and binds the textures
	/// (+0x24); in mode 1 (+0xCC) it draws the record at +0x34 posed by the motion at +0xBC and the frame at +0xB0, or
	/// plainly without a motion; otherwise it draws the record's model (+4). It finally pops the matrix.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00628FC4)]
	public static void Draw(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint view = host.IsInView(instance, MotoObjectCommon.Read(memory, instance, 0xC0), MotoObjectCommon.Read(memory, instance, 0xC4));
		MotoObjectCommon.Write(memory, instance, MotoObjectCommon.ViewResultOffset, view);
		if (view != 1)
		{
			return;
		}
		host.PushMatrix();
		host.Translate(unchecked(instance + 0x38));
		host.RotateY(0, MotoObjectCommon.Read(memory, instance, 0x60));
		host.BindTextures(MotoObjectCommon.Read(memory, instance, 0x24));
		uint record = MotoObjectCommon.Read(memory, instance, 0x34);
		if (MotoObjectCommon.Read(memory, instance, ConditionOffset) == 1)
		{
			uint motion = MotoObjectCommon.Read(memory, instance, 0xBC);
			if (motion != 0)
			{
				host.DrawPosedModel(record, motion, MotoObjectCommon.Read(memory, instance, 0xB0));
			}
			else
			{
				host.DrawModelPlain(record);
			}
		}
		else
		{
			host.DrawModelWord(memory.ReadUInt32(unchecked(record + 4)));
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00629050</c> update step (vtable slot 1). While paused (<c>0x004F7C84</c> returns 1) it only calls slot 14.
	/// State 0 enters state 1 when slot 12 (the condition) is nonzero, a player is within range and the label (+0xD8) is
	/// positive. State 1 shows the label (<c>0x006946A8</c> with -1). State 2 falls back to state 1 for a foreign slot;
	/// for the local one it enters state 3, switches the camera to first person (<c>0x004D83F4</c>) and, under the quest
	/// script holder chosen by the selector (+0xD4, 100..999 picks <see cref="SelectedHolderGlobal"/>) when its task is
	/// live, starts a script thread at the label and attaches it. State 3 waits for the thread to end, then returns to
	/// state 0, leaves first person (<c>0x004D7E4C</c>) and broadcasts the player's slot when its flag bit 0 (+0x33C) is
	/// set. Every non-paused path then steps the float at +0xB0 by 1 (minus the float at +0xB4 once it exceeds that) and
	/// calls slot 13.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00629050)]
	public static void Update(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPaused() == 1)
		{
			host.CallSlot(instance, 0x38);
			return;
		}
		switch (MotoObjectCommon.Read(memory, instance, StateOffset))
		{
			case 0:
				if (host.CallSlot(instance, 0x30) != 0 && host.IsPlayerNear(instance, NearRangeSquared) != 0
					&& (int)MotoObjectCommon.Read(memory, instance, LabelOffset) > 0)
				{
					MotoObjectCommon.Write(memory, instance, StateOffset, 1);
				}
				break;
			case 1:
				host.ShowLabel(instance, -1);
				break;
			case 2:
				EnterScript(instance, memory, host);
				break;
			case 3:
				FinishScript(instance, memory, host);
				break;
		}
		double sum = 1.0 + CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + 0xB0));
		float limit = CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + 0xB4));
		CapsuleMapObjectCommon.WriteSingle(memory, unchecked(instance + 0xB0), limit >= sum ? (float)sum : (float)(sum - limit));
		host.CallSlot(instance, 0x34);
	}

	private static void EnterScript(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		if (memory.ReadUInt16(unchecked(instance + PlayerSlotOffset)) != memory.ReadUInt32(LocalSlotGlobal))
		{
			MotoObjectCommon.Write(memory, instance, StateOffset, 1);
			memory.WriteUInt16(unchecked(instance + PlayerSlotOffset), 0xFFFF);
			return;
		}
		MotoObjectCommon.Write(memory, instance, StateOffset, 3);
		host.EnterFirstPerson();
		int selector = (int)MotoObjectCommon.Read(memory, instance, SelectorOffset);
		uint holder = memory.ReadUInt32(SelectedHolderGlobal);
		if (selector < 100 || selector >= 1000 || holder == 0 || host.IsTaskLive(holder) == 0)
		{
			holder = memory.ReadUInt32(DefaultHolderGlobal);
			if (holder == 0 || host.IsTaskLive(holder) == 0)
			{
				return;
			}
		}
		uint thread = host.AllocateObject(ThreadSize);
		if (thread != 0)
		{
			host.ConstructScriptThread(thread, holder, MotoObjectCommon.Read(memory, instance, LabelOffset));
		}
		MotoObjectCommon.Write(memory, instance, ThreadOffset, thread);
		if (thread != 0)
		{
			host.AttachTask(thread, memory.ReadUInt32(ParentTaskGlobal));
		}
	}

	private static void FinishScript(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		uint thread = MotoObjectCommon.Read(memory, instance, ThreadOffset);
		if (thread != 0 && host.IsTaskLive(thread) != 0)
		{
			return;
		}
		MotoObjectCommon.Write(memory, instance, StateOffset, 0);
		MotoObjectCommon.Write(memory, instance, ThreadOffset, 0);
		host.ExitFirstPerson();
		uint local = memory.ReadUInt32(LocalSlotGlobal);
		if (memory.ReadUInt16(unchecked(instance + PlayerSlotOffset)) != local)
		{
			return;
		}
		uint player = host.GetPlayer(local);
		if (player != 0 && (memory.ReadUInt32(unchecked(player + 0x33C)) & 1) != 0)
		{
			host.BroadcastPlayerSlot(player);
		}
	}
}

/// <summary>
/// The jungle tree map object (vtable <c>0x00B295C0</c>) whose unit loads <c>bm_obj_jungle_tree.bml</c> (descriptor
/// <c>0x009C5D94</c>) into <c>0x00A8EDD4</c>; the set value at +0x84 (clamped to 0..2) picks the model, its collider set
/// and its stride.
/// </summary>
public static class JungleTreeObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B295C0;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C5DA4;

	/// <summary>The first of the three collider templates (<see cref="ColliderStride"/> bytes apart).</summary>
	public const uint ColliderTables = 0x009C5D00;

	/// <summary>The size of one collider template.</summary>
	public const uint ColliderStride = 0x2C;

	/// <summary>The BML descriptor the loader constructs the archive from.</summary>
	public const uint ModelDescriptor = 0x009C5D94;

	/// <summary>The global holding the loaded model archive (0 when not loaded).</summary>
	public const uint ArchiveGlobal = 0x00A8EDD4;

	/// <summary>The table of loader entry indices by variant (three dwords).</summary>
	public const uint VariantTable = 0x009320E4;

	/// <summary>The first view range dword the draw passes to the in-view check (<c>400.0f</c>).</summary>
	public const uint ViewRangeA = 0x43C80000;

	/// <summary>The second view range dword the draw passes to the in-view check (<c>40.0f</c>).</summary>
	public const uint ViewRangeB = 0x42200000;

	/// <summary>
	/// The <c>0x00629390</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00629390)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		MotoObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);
	}

	/// <summary>
	/// The <c>0x006293B4</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases
	/// the colliders (<c>0x007B9C8C</c>) and runs the field entity base destructor (<c>0x007B4AEC</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006293B4)]
	public static void Destroy(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The <c>0x0062941C</c> archive release: when <see cref="ArchiveGlobal"/> is set, runs the archive's deleting
	/// destructor (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The archive destructor.</param>
	[Original(0x0062941C)]
	public static void ReleaseArchive(INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
		{
			return;
		}
		host.DestroyModel(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The <c>0x0062943C</c> draw step (vtable slot 2): when the in-view check (slot 9, with <see cref="ViewRangeA"/> and
	/// <see cref="ViewRangeB"/>) returns 1 it binds the textures (+0x24), pushes the matrix, translates to the position
	/// (+0x38), rotates by the three angles at +0x5C, +0x60 and +0x64, draws the chunk model at +0xAC and pops the matrix.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x0062943C)]
	public static void Draw(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsInView(instance, ViewRangeA, ViewRangeB) != 1)
		{
			return;
		}
		host.BindTextures(MotoObjectCommon.Read(memory, instance, 0x24));
		host.PushMatrix();
		host.Translate(unchecked(instance + 0x38));
		host.RotateEuler(0, MotoObjectCommon.Read(memory, instance, 0x5C), MotoObjectCommon.Read(memory, instance, 0x60),
			MotoObjectCommon.Read(memory, instance, 0x64));
		host.DrawChunkModel(MotoObjectCommon.Read(memory, instance, 0xAC));
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00629490</c> variant setup: clamps the set value at +0x84 to 0..2, stores it at +0xB0, takes the loader
	/// entry index for it from <see cref="VariantTable"/>, stores that entry's model (<see cref="GetVariantModel"/>) at
	/// +0xAC and the texture list of entry 0 (<c>0x005B8624</c>, or 0 without an archive) at +0x24.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The loader queries.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x00629490)]
	public static uint SelectVariant(uint instance, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int value = (int)MotoObjectCommon.Read(memory, instance, 0x84);
		uint variant = value > 0 ? (uint)value : 0;
		if (variant > 2)
		{
			variant = 2;
		}
		uint entry = memory.ReadUInt32(unchecked(VariantTable + 4 * variant));
		MotoObjectCommon.Write(memory, instance, 0xB0, variant);
		MotoObjectCommon.Write(memory, instance, 0xAC, GetVariantModel(entry, memory, host));
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint textures = archive != 0 ? host.GetLoaderTextures(archive, 0) : 0;
		MotoObjectCommon.Write(memory, instance, 0x24, textures);
		return textures;
	}

	/// <summary>The <c>0x006294E8</c> model lookup (index in <c>eax</c>): the model of that entry of the archive in <see cref="ArchiveGlobal"/> (<c>0x005B8610</c>), or 0 without an archive.</summary>
	/// <param name="index">The loader entry index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The loader query.</param>
	/// <returns>The model (the original's <c>eax</c>).</returns>
	[Original(0x006294E8)]
	public static uint GetVariantModel(uint index, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return archive != 0 ? host.GetLoaderModel(archive, index) : 0;
	}

	/// <summary>
	/// The <c>0x00629578</c> constructor (thiscall, two arguments, ret 8): runs the field entity base constructor
	/// (<c>0x007B4B48</c>) with <paramref name="parent"/>, stores <see cref="Vtable"/> and the dword at
	/// <see cref="TypeWordGlobal"/> at +4, applies the set data (slot 5), runs <see cref="SelectVariant"/>, initializes the
	/// colliders from the template of the variant (+0xB0, <see cref="ColliderTables"/> plus 0x2C each, count 1) and
	/// registers the entity (<c>0x007B4F54</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument (passed to the base constructor).</param>
	/// <param name="setData">The second argument (passed to the set data slot).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address (the original's <c>eax</c>).</returns>
	[Original(0x00629578)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		MotoObjectCommon.Write(memory, instance, 4, memory.ReadUInt32(TypeWordGlobal));
		host.ApplySetData(instance, setData);
		SelectVariant(instance, memory, host);
		uint variant = MotoObjectCommon.Read(memory, instance, 0xB0);
		host.InitializeColliders(instance, unchecked(ColliderTables + ColliderStride * variant), 1);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>
	/// The <c>0x00629620</c> archive loader: allocates and loads the model archive from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored archive (the original's <c>eax</c>).</returns>
	[Original(0x00629620)]
	public static uint LoadArchive(INativeMemory memory, IMotoObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}

	/// <summary>The <c>0x00629370</c> static initializer: stores the float constants <c>1.0</c>, <c>8.0</c> and <c>1.5</c> at <c>0x00A8EDC4</c>, <c>0x00A8EDC8</c> and <c>0x00A8EDCC</c>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00629370)]
	public static void InitializeConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A8EDC4, 0x3F800000);
		memory.WriteUInt32(0x00A8EDC8, 0x41000000);
		memory.WriteUInt32(0x00A8EDCC, 0x3FC00000);
	}
}
