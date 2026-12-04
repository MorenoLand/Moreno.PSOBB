using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The callees of the attendant objects (vtables <c>0x00B2A440</c>, <c>0x00B2A5C0</c>) and their link objects (vtables
/// <c>0x00B2A740</c>, <c>0x00B2A76C</c>): the vtable slots the original calls, the entity services and the draw state.
/// </summary>
public interface IAttendantHost : INativeObjectHost
{
	/// <summary>Vtable slot 0x24 (thiscall, two arguments, ret 8): the in-view check; the arguments are the float bits of the range and the height.</summary>
	int IsInView(uint instance, uint rangeBits, uint heightBits);

	/// <summary>Vtable slot 0x38 of a player (thiscall): a count of the player that scales the attendant's reach.</summary>
	int GetPlayerCount(uint player);

	/// <summary>Vtable slot 0x58 of a target (thiscall, one argument, ret 4): asks the target whether it accepts the attendant's owner.</summary>
	int OfferToTarget(uint target, uint owner);

	/// <summary>Vtable slot 0x5C (thiscall, two arguments, ret 8): applies a strength to the target, returning a float in <c>st(0)</c>.</summary>
	float ApplyStrength(uint target, uint argument, float strength);

	/// <summary>Vtable slot 0x60 (thiscall, six arguments, ret 0x18): applies an action to the target, returning a float in <c>st(0)</c>.</summary>
	float ApplyAction(uint target, uint source, uint action, uint parameter, int third, int fourth, int fifth);

	/// <summary>Vtable slot 0x68 (thiscall, two arguments, ret 8): applies the scaled result of slot 0x60 to the target.</summary>
	void ApplyScaledResult(uint target, uint source, float scaled);

	/// <summary>Vtable slot 0xC8 (thiscall, one argument, ret 4).</summary>
	void TargetSlotC8(uint target, int argument);

	/// <summary>Vtable slot 0x130 (thiscall, one argument, ret 4).</summary>
	void TargetSlot130(uint target, int argument);

	/// <summary>Vtable slot 0x144 (thiscall; the empty function 0x0061CDB0 in both attendant vtables).</summary>
	void UpdateHook(uint instance);

	/// <summary>Vtable slot 0x148 (thiscall).</summary>
	void Slot148(uint instance);

	/// <summary>Vtable slot 0x14C (thiscall): plays the attendant's sound.</summary>
	void PlaySound(uint instance);

	/// <summary>Vtable slot 0x150 (thiscall): spawns the attendant's effect.</summary>
	void SpawnEffectSlot(uint instance);

	/// <summary>Vtable slot 0x154 (thiscall): creates the attendant's link object.</summary>
	void CreateLink(uint instance);

	/// <summary>Vtable slot 0x160 (thiscall): sends the attendant into its idle state.</summary>
	void EnterIdle(uint instance);

	/// <summary>0x00807E78 (cdecl): the sound table index.</summary>
	int GetSoundIndex();

	/// <summary>0x00814298 (cdecl, four arguments): plays a positioned sound.</summary>
	void PlayPositionedSound(uint sound, uint position, int first, int second);

	/// <summary>0x0050B510 (cdecl, two arguments): spawns the effect <paramref name="kind"/> at a position, returning its record or 0.</summary>
	uint SpawnEffect(uint position, int kind);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082D838 (thiscall, vector in <c>ecx</c>): translates by the vector.</summary>
	void Translate(uint vector);

	/// <summary>0x0082D8BC (matrix in <c>ecx</c>, angle in <c>edx</c>): rotates about Y.</summary>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082DBAC: disables fog.</summary>
	void DisableFog();

	/// <summary>0x0082DAB0: restores fog.</summary>
	void RestoreFog();

	/// <summary>0x0082D710 (cdecl, one argument): applies the render parameter block at an address.</summary>
	void ApplyRenderBlock(uint block);

	/// <summary>0x00829CC8 (texture list in <c>ecx</c>): makes a texture list current.</summary>
	void BindTextures(uint list);

	/// <summary>0x00831758 (model in <c>ecx</c>): draws a model.</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DCBC (angle in <c>ecx</c>): the sine of the angle, returned in <c>st(0)</c>.</summary>
	float Sine(int angle);

	/// <summary>0x004F7C84 (cdecl): the pause state.</summary>
	int GetPauseState();

	/// <summary>0x004D30CC (cdecl, one argument): the display slot of a player.</summary>
	uint GetDisplaySlot(int slot);

	/// <summary>0x007B5038 (thiscall, one argument, ret 4): reports a state record (two words) for the entity.</summary>
	void ReportStateRecord(uint instance, ushort state, ushort value);

	/// <summary>0x007B52C4 (thiscall, two arguments, ret 8): sets bits in the flags of a collider.</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC (thiscall, two arguments, ret 8): clears bits in the flags of a collider.</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B999C (cdecl): transforms the colliders into world space.</summary>
	void TransformColliders(uint instance);

	/// <summary>0x007B9C8C (thiscall): releases the colliders.</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88 (thiscall, two arguments, ret 8): initializes the colliders from a template table.</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4E84 (cdecl): unregisters the field entity.</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B4F54 (thiscall): registers the field entity.</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x0077A1F4 (thiscall): updates the body center from the position.</summary>
	void UpdateBodyCenter(uint instance);

	/// <summary>0x007B7E9C (thiscall): resolves the push-out of the colliders.</summary>
	void ResolvePushOut(uint instance);

	/// <summary>0x007B51C4 (cdecl): clears the transient hit buffer.</summary>
	void ClearHitBuffer();

	/// <summary>0x007B6894 (thiscall): collects the entities the colliders hit.</summary>
	void CollectHits(uint instance);

	/// <summary>0x007B798C (thiscall): applies the collected hits.</summary>
	void ApplyHits(uint instance);

	/// <summary>0x006EA71C (cdecl, one argument): whether the entity is live.</summary>
	uint IsEntityLive(uint entity);

	/// <summary>0x0068D5A8 (cdecl, one argument): the player of a slot (0 when none).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x006946A8 (cdecl, two arguments): offers the entity to the target probes.</summary>
	void BroadcastTargetProbe(uint instance, int argument);

	/// <summary>0x006945FC (cdecl, two arguments): places the link of an entity for a slot.</summary>
	void PlaceLink(uint owner, uint slot);

	/// <summary>0x007A9180 (cdecl, two arguments): the squared planar distance between two points, returned in <c>st(0)</c>.</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x007BA980 (thiscall): the team of the entity.</summary>
	int GetEntityTeam(uint entity);

	/// <summary>0x00687C48 (cdecl): a mode check of the local session.</summary>
	int GetTeamMode();

	/// <summary>0x00770738 (thiscall): the attendant's current target entity (0 when none).</summary>
	uint GetTarget(uint instance);

	/// <summary>0x007706B0 (thiscall, one argument, ret 4): stores the target entity.</summary>
	void SetTarget(uint instance, uint target);

	/// <summary>0x007714CC (thiscall, two arguments, ret 8): finds a target within a range, returning its id.</summary>
	uint FindTargetId(uint instance, uint rangeBits, uint second);

	/// <summary>0x0077327C (thiscall, one argument, ret 4): marks the target with an owner id.</summary>
	void MarkTarget(uint target, uint ownerId);

	/// <summary>0x00770748 (thiscall, one argument, ret 4): the attendant base constructor.</summary>
	void ConstructAttendantBase(uint instance, uint argument);

	/// <summary>0x00770660 (thiscall): the attendant base destructor.</summary>
	void DestroyAttendantBase(uint instance);

	/// <summary>0x007BA278 (thiscall, one argument, ret 4): the link base constructor.</summary>
	void ConstructLinkBase(uint instance, uint parent);

	/// <summary>0x007BA1F0 (thiscall): the link base destructor.</summary>
	void DestroyLinkBase(uint instance);

	/// <summary>0x007BA33C (thiscall, one argument, ret 4): applies the spawn data to the entity.</summary>
	void ApplySetData(uint instance, uint argument);

	/// <summary>0x00792FE8 (cdecl, two arguments): the unitxt string of a group and index.</summary>
	uint GetUnitxtString(int group, int index);

	/// <summary>0x008113BC (cdecl, one argument): frees the entity's resources.</summary>
	void ReleaseEntityResources(uint instance);

	/// <summary>0x008172AC (thiscall): the task finishing step the attendant runs when it takes the hit state.</summary>
	void FinishTask(uint instance);

	/// <summary>0x006A8EB0 (thiscall): reads the byte flag at an address, 0 when it is 2 or more.</summary>
	int ReadModeFlag(uint address);

	/// <summary>0x00807AC0 (cdecl): the current area id.</summary>
	int GetAreaId();

	/// <summary>0x00807D60 (cdecl): an operation mode check (1 when the attendant may exist).</summary>
	int GetOperationModeCheck();

	/// <summary>0x00807DB8 (cdecl): an operation mode check (nonzero blocks the attendant).</summary>
	int GetOperationModeBlock();

	/// <summary>0x005B8610 (thiscall, one argument, ret 4): the model of an archive entry.</summary>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624 (thiscall, one argument, ret 4): the texture list of an archive entry.</summary>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x008581C5 (cdecl, one argument): allocates with operator new.</summary>
	uint New(int size);

	/// <summary>0x005B7A84 (thiscall, five arguments): constructs a model archive.</summary>
	void ConstructArchive(uint archive, int kind, uint descriptor, int first, int second, int third);

	/// <summary>0x004066A8 (thiscall, one argument, ret 4): deleting destructor of an archive.</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008003E0 (thiscall, record in <c>ecx</c>): dispatches the eight byte subcommand record.</summary>
	void DispatchSubcommand(byte[] record);

	/// <summary>0x006936B4 (thiscall): the display name of a player (a pointer).</summary>
	uint GetPlayerName(uint player);

	/// <summary>0x00816D30 (cdecl): starts a chat message build.</summary>
	void BeginMessage();

	/// <summary>0x00816CB8 (cdecl, one argument): appends the string at the address to the message.</summary>
	void AppendMessageString(uint text);

	/// <summary>0x00718300 (cdecl, two arguments): shows the built message in a buffer of the given size.</summary>
	void ShowMessage(uint buffer, int size);

	/// <summary>0x0082DEF4 (thiscall, vector in <c>ecx</c>): the squared length of a vector, returned in <c>st(0)</c>.</summary>
	float LengthSquared(float[] vector);

	/// <summary>0x0082DF08 (thiscall, vector in <c>ecx</c>): normalizes the vector in place.</summary>
	void Normalize(float[] vector);

	/// <summary>0x0082F9C4 (thiscall, vectors in <c>ecx</c> and <c>edx</c>): subtracts the second vector from the first in place.</summary>
	void SubtractVector(float[] destination, uint source);

	/// <summary>0x0082EBAC (thiscall, vectors in <c>ecx</c> and <c>edx</c>): adds the second vector to the first.</summary>
	void AddVector(uint destination, float[] source);
}
