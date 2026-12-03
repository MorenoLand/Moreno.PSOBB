using PsoBB.Enemy;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the mine, monitor, sekihi and monument field objects (<see cref="ZiraiMine7Object"/>,
/// <see cref="FsMonitorObject"/>, <see cref="FsSekihiObject"/>, <see cref="FsMonumentObject"/>) and of the area chime slots.
/// </summary>
public interface IFsFieldObjectHost : INpcBodyModelHost
{
	/// <summary>0x005C2F74: frees an object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x005CABA4: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The byte count.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateObject(int size);

	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The collider template table.</param>
	/// <param name="count">The template count.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: transforms the colliders into place (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void TransformColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity registry (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from a vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The value in <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>The object's in-view check (vtable slot 9, +0x24; thiscall, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The dword at +0xC0.</param>
	/// <param name="second">The dword at +0xC4.</param>
	/// <returns>The check's result.</returns>
	uint IsInView(uint instance, uint first, uint second);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="loader">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The model.</returns>
	uint GetLoaderModel(uint loader, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="loader">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The texture list.</returns>
	uint GetLoaderTextures(uint loader, uint index);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void Translate(uint vector);

	/// <summary>0x00830B74: translates a matrix by three float components (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	/// <param name="matrix">The matrix, zero for the stack head.</param>
	/// <param name="x">The X component's bits.</param>
	/// <param name="y">The Y component's bits.</param>
	/// <param name="z">The Z component's bits.</param>
	void TranslateComponents(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082FA0C: scales a matrix by three float factors (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	/// <param name="matrix">The matrix, zero for the stack head.</param>
	/// <param name="x">The X factor's bits.</param>
	/// <param name="y">The Y factor's bits.</param>
	/// <param name="z">The Z factor's bits.</param>
	void Scale(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="list">The texture list.</param>
	void BindTextures(uint list);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x00831758: draws a chunk model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawChunkModel(uint model);

	/// <summary>0x0082DBAC: turns the fog render state off.</summary>
	void DisableFog();

	/// <summary>0x0082DAB0: turns the fog render state back on.</summary>
	void RestoreFog();

	/// <summary>0x00835F78: starts a motion draw.</summary>
	void BeginMotion();

	/// <summary>0x0083603C: ends a motion draw.</summary>
	void EndMotion();

	/// <summary>0x0082D710: sets the diffuse color record (cdecl, one pointer to four floats).</summary>
	/// <param name="color">The color record.</param>
	void SetColor(uint color);

	/// <summary>0x008587A5: returns the next C runtime random number.</summary>
	/// <returns>The random number.</returns>
	int Random();

	/// <summary>0x00807AC0: returns the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x006DC358: returns the build mode (cdecl).</summary>
	/// <returns>The build mode.</returns>
	uint GetBuildMode();

	/// <summary>0x0078B1C4: returns the multiplayer session kind (cdecl).</summary>
	/// <returns>The session kind.</returns>
	uint GetSessionKind();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at a position (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position vector.</param>
	/// <param name="offset">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	void PlaySound(uint sound, uint position, uint offset, uint flags);

	/// <summary>0x008144B0: plays sound <paramref name="sound"/> for an owner at a position (cdecl, five arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="owner">The owning object.</param>
	/// <param name="position">The position vector.</param>
	/// <param name="first">The fourth argument.</param>
	/// <param name="second">The fifth argument.</param>
	void PlayOwnedSound(uint sound, uint owner, uint position, uint first, uint second);

	/// <summary>0x0050B510: spawns the sprite effect <paramref name="sprite"/> at a position vector (cdecl, two arguments).</summary>
	/// <param name="position">The position vector.</param>
	/// <param name="sprite">The sprite id.</param>
	void SpawnSprite(uint position, uint sprite);

	/// <summary>0x00509590: spawns a tracked effect at a position vector (cdecl, two arguments).</summary>
	/// <param name="position">The position vector.</param>
	/// <param name="effect">The effect id.</param>
	/// <returns>The effect.</returns>
	uint SpawnTrackedEffect(uint position, uint effect);

	/// <summary>0x005CDCC0: releases a tracked effect (cdecl).</summary>
	/// <param name="effect">The effect.</param>
	void ReleaseEffect(uint effect);

	/// <summary>0x00508F48: marks a tracked effect finished (effect in <c>ecx</c>).</summary>
	/// <param name="effect">The effect.</param>
	void FinishEffect(uint effect);

	/// <summary>0x006946A8: shows the object's label (cdecl, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The second argument.</param>
	void ShowLabel(uint instance, int argument);

	/// <summary>0x0068D5A8: the player record of a slot (cdecl); zero when none.</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x007A90A8: the angle between two position vectors (cdecl, two arguments).</summary>
	/// <param name="from">The first vector.</param>
	/// <param name="to">The second vector.</param>
	/// <returns>The angle.</returns>
	uint AngleBetween(uint from, uint to);

	/// <summary>0x00694430: queues a player action (thiscall on the player, two arguments, ret 8).</summary>
	/// <param name="player">The player.</param>
	/// <param name="action">The action id.</param>
	/// <param name="angle">The facing angle.</param>
	void QueuePlayerAction(uint player, uint action, uint angle);

	/// <summary>0x007B5038: sends a state record for the object (thiscall, one pointer argument to a four byte record, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The record bytes.</param>
	void SendStateRecord(uint instance, ReadOnlySpan<byte> record);

	/// <summary>0x0066F3D4: creates the motion player of a model node (cdecl, three arguments).</summary>
	/// <param name="kind">The first argument.</param>
	/// <param name="node">The model node.</param>
	/// <param name="count">The third argument.</param>
	/// <returns>The motion player.</returns>
	uint CreateMotionPlayer(uint kind, uint node, uint count);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructObjectBase(uint instance, uint taskList);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyObjectBase(uint instance);

	/// <summary>0x00628EF4: the capsule object base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	void ConstructCapsuleBase(uint instance, uint parent);

	/// <summary>0x00628D94: the capsule object base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyCapsuleBase(uint instance);

	/// <summary>0x00628DE4: decodes the capsule mode, switch flag and script selector from the set data (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void SetupCapsuleMode(uint instance);

	/// <summary>0x0062ED74: the mine base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	void ConstructMineBase(uint instance, uint parent);

	/// <summary>0x0062EE7C: the mine base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyMineBase(uint instance);

	/// <summary>0x0077A1F4: derives the light anchor at +0x300 from the position (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void InitializeMineAnchor(uint instance);

	/// <summary>0x0062DF24: derives the mine's trigger state from its parameters (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void InitializeMineState(uint instance);
}
