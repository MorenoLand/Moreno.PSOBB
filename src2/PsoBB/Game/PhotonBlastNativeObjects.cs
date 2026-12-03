using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the photon blast field objects at <c>0x00682D60..0x0068414B</c> (<see cref="PhotonBlastTwinsShotObject"/>, the aura task members of <see cref="BlastRenderTasks"/>,
/// <see cref="PhotonBlastMyllaObject"/> and <see cref="PhotonBlastPillaObject"/>). Matrix operations act on the matrix stack head.
/// </summary>
public interface IPhotonBlastNativeHost : INativeObjectHost
{
	/// <summary>0x00770748: the field entity base constructor (thiscall, the parent, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	void ConstructFieldEntityBase(uint instance, uint parent);

	/// <summary>0x007BA278: the blast task base constructor (thiscall, the parent, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	void ConstructBlastTaskBase(uint instance, uint parent);

	/// <summary>0x007BA1F0: the blast task base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyBlastTaskBase(uint instance);

	/// <summary>0x007B4D18: the entity with the given id, or zero (cdecl, one argument).</summary>
	/// <param name="entityId">The entity id.</param>
	/// <returns>The entity's address, or 0.</returns>
	uint FindEntity(uint entityId);

	/// <summary>0x007B9A88: installs collider entries from a template table (thiscall, table and count, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The entry count.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object as a field entity (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to the three floats of <paramref name="target"/> (<c>ecx</c>, a record on the caller's stack) in place.</summary>
	/// <param name="target">The vector that is added to in place.</param>
	/// <param name="addend">The address of the vector that is added.</param>
	void AddVector(Span<float> target, uint addend);

	/// <summary>0x00771E14: tests a movement of the object to the position record on the caller's stack (thiscall, one argument, ret 4); the object takes the caller's value 1 as a hit.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The position record.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TestMovement(uint instance, ReadOnlySpan<float> position);

	/// <summary>0x007B51C4: clears the transient entity hit buffer (cdecl).</summary>
	void ClearHitBuffer();

	/// <summary>0x007B8980: resolves the object's collisions against the entity hit buffer (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ResolveCollisions(uint instance);

	/// <summary>0x0067D488: marks a target entity (cdecl, entity id, kind, value and a zero).</summary>
	/// <param name="entityId">The entity id.</param>
	/// <param name="kind">The marker kind.</param>
	/// <param name="value">The value word.</param>
	void MarkTarget(uint entityId, uint kind, uint value);

	/// <summary>0x0050B510: spawns an effect of the given kind at the position record in memory (cdecl, the position address and the kind).</summary>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="kind">The effect kind.</param>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x0050B510: spawns an effect of the given kind at a position record the caller built on its stack (cdecl, the position address and the kind).</summary>
	/// <param name="position">The position record.</param>
	/// <param name="kind">The effect kind.</param>
	void SpawnEffectAt(ReadOnlySpan<float> position, int kind);

	/// <summary>0x00814298: plays a sound without a position (cdecl, the sound and three zero words).</summary>
	/// <param name="sound">The sound id.</param>
	void PlaySound(uint sound);

	/// <summary>0x008144B0: plays a sound for an entity (cdecl, the sound, the entity and three zero words).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="instance">The entity.</param>
	void PlayEntitySound(uint sound, uint instance);

	/// <summary>0x005C2F74-style allocation is <see cref="INativeObjectHost.Allocate"/>; this is 0x00683398: constructs an aura task in the block (thiscall, parent, kind, position address, duration and raw float fade step, ret 0x14).</summary>
	/// <param name="task">The new block.</param>
	/// <param name="parent">The parent object.</param>
	/// <param name="kind">The aura kind.</param>
	/// <param name="position">The position record on the caller's stack.</param>
	/// <param name="duration">The duration in frames.</param>
	/// <param name="fadeStep">The raw float fade step.</param>
	void ConstructAuraTask(uint task, uint parent, uint kind, ReadOnlySpan<float> position, uint duration, uint fadeStep);

	/// <summary>0x0067C75C: restarts the blast with the given phase (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="phase">The phase.</param>
	void RestartBlast(uint instance, uint phase);

	/// <summary>0x0067D660: starts the given sequence of the blast (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="sequence">The sequence.</param>
	void StartBlastSequence(uint instance, uint sequence);

	/// <summary>0x0067C7D8: the blast state step (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void StepBlastState(uint instance);

	/// <summary>0x007AA094: advances the object's animation (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void AdvanceAnimation(uint instance);

	/// <summary>0x0067CC34: the blast emitter step (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void StepBlastEmitters(uint instance);

	/// <summary>0x0067CC20: releases the blast emitters (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseBlastEmitters(uint instance);

	/// <summary>0x0067C61C: the blast sub-object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyBlastSubObject(uint instance);

	/// <summary>Calls the function a vtable slot holds with the object in <c>ecx</c> and no arguments.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The function address read from the vtable.</param>
	void CallVirtualSlot(uint instance, uint function);

	/// <summary>0x0044BBAC: runs a loaded asset object's deleting destructor (thiscall, the flags, ret 4).</summary>
	/// <param name="asset">The asset object.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteAsset(uint asset, uint flags);

	/// <summary>0x0082DBAC: disables a render state.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x00830B74: translates the matrix stack head by three raw float values (<c>ecx</c> zero, three stack arguments, ret 12).</summary>
	/// <param name="x">The first value.</param>
	/// <param name="y">The second value.</param>
	/// <param name="z">The third value.</param>
	void TranslateMatrixBy(uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates the matrix stack head around the vertical axis (<c>ecx</c> zero, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint angle);

	/// <summary>0x00831290: scales the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void ScaleMatrix(uint vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082FA9C: begins the blended draw pass.</summary>
	void BeginBlendPass();

	/// <summary>0x0082FAAC: ends the blended draw pass.</summary>
	void EndBlendPass();

	/// <summary>0x0082D710: sets the draw color from the four floats at <paramref name="color"/> (cdecl, one argument).</summary>
	/// <param name="color">The address of the four floats.</param>
	void SetColor(uint color);

	/// <summary>0x0083046C: draws a model with a texture block at a blend time (cdecl, three arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="textureBlock">The texture block.</param>
	/// <param name="time">The raw float blend time.</param>
	void DrawBlendedModel(uint model, uint textureBlock, uint time);

	/// <summary>0x00830B08: selects a render mode (cdecl, one argument).</summary>
	/// <param name="mode">The mode.</param>
	void SelectRenderMode(uint mode);

	/// <summary>0x0082D6FC: sets a render state pair (cdecl, two arguments).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void SetRenderStatePair(uint first, uint second);

	/// <summary>0x0067D5E0: draws the blast's effect layer (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DrawBlastEffects(uint instance);

	/// <summary>0x007AA668: draws the object's model (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DrawBody(uint instance);

	/// <summary>0x0067CCC8: finishes the blast draw (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void FinishBlastDraw(uint instance);
}

/// <summary>Single-precision access to native memory for the photon blast ports.</summary>
internal static class PhotonBlastNativeFloats
{
	/// <summary>Reads the float at <paramref name="address"/>.</summary>
	internal static float Read(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>Writes the float to <paramref name="address"/>.</summary>
	internal static void Write(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}

/// <summary>
/// The twins shot object (vtable <c>0x00B38960</c>): a bolt that moves by its velocity, tests the movement against the entities and marks each new entity it passes (at most nine).
/// </summary>
public static class PhotonBlastTwinsShotObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38960;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009CB7D8;

	/// <summary>The collider template of the constructor (one entry).</summary>
	public const uint ColliderTemplate = 0x009CB7DC;

	/// <summary>The float 60.0 added to the height when the movement is tested.</summary>
	public const uint HeightLiftGlobal = 0x0093C2F4;

	/// <summary>The table of sixteen entity pointers the update walks (zero ends it).</summary>
	public const uint EntityTable = 0x00AAD6E0;

	/// <summary>The offset of the table of ids of the entities already marked (words, nine fit).</summary>
	public const uint MarkedIdsOffset = 0x35C;

	/// <summary>The offset of the count of marked entities (word).</summary>
	public const uint MarkedCountOffset = 0x370;

	/// <summary>
	/// The <c>0x00682D60</c> constructor (thiscall, record, parent and a word id, ret 12): runs the field entity base constructor, stores the position (twice) and the velocity scaled by the record's factor, looks the owner up, installs one collider,
	/// registers the entity and clears the marked ids to <c>0xFFFF</c>. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The spawn record: position, velocity, a scale at +0x18 and a word at +0x1C.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="entityId">The owner's entity id (a word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00682D60)]
	public static uint Construct(uint instance, uint record, uint parent, ushort entityId, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		uint x = memory.ReadUInt32(record);
		uint y = memory.ReadUInt32(record + 4);
		uint z = memory.ReadUInt32(record + 8);
		memory.WriteUInt32(instance + 0x38, x);
		memory.WriteUInt32(instance + 0x3C, y);
		memory.WriteUInt32(instance + 0x40, z);
		memory.WriteUInt32(instance + 0x50, x);
		memory.WriteUInt32(instance + 0x54, y);
		memory.WriteUInt32(instance + 0x58, z);
		double scale = PhotonBlastNativeFloats.Read(memory, record + 0x18);
		PhotonBlastNativeFloats.Write(memory, instance + 0x33C, (float)((double)PhotonBlastNativeFloats.Read(memory, record + 0xC) * scale));
		PhotonBlastNativeFloats.Write(memory, instance + 0x340, (float)((double)PhotonBlastNativeFloats.Read(memory, record + 0x10) * scale));
		PhotonBlastNativeFloats.Write(memory, instance + 0x344, (float)((double)PhotonBlastNativeFloats.Read(memory, record + 0x14) * scale));
		memory.WriteUInt32(instance + 0x34C, memory.ReadUInt32(record + 0x1C));
		memory.WriteUInt32(instance + 0x358, host.FindEntity(entityId));
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		memory.WriteUInt16(instance + MarkedCountOffset, 0);
		for (uint offset = 0; offset < 20; offset += 2)
			memory.WriteUInt16(instance + MarkedIdsOffset + offset, 0xFFFF);
		return instance;
	}

	/// <summary>
	/// The <c>0x00682EC0</c> update (vtable slot): stores the lifted position (+0x300) and tests the movement; a hit (1) sets bit 0 of the word at +8 and ends the update. Otherwise it clears the hit buffer, resolves collisions and, when
	/// bit 0x100000 of the flags the record at +0xA4 holds is set, marks every entity of the table whose id is not yet listed (spawning two effects and listing it; the ninth id ends the walk). The velocity at +0x33C is then added to x and z.
	/// The id table is read up to the count word, which can run past the nine ids.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00682EC0)]
	public static void Update(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<uint> raw = stackalloc uint[3];
		raw[0] = memory.ReadUInt32(instance + 0x38);
		raw[1] = memory.ReadUInt32(instance + 0x3C);
		raw[2] = memory.ReadUInt32(instance + 0x40);
		Span<float> local = System.Runtime.InteropServices.MemoryMarshal.Cast<uint, float>(raw);
		host.AddVector(local, instance + 0x33C);
		double lift = PhotonBlastNativeFloats.Read(memory, HeightLiftGlobal);
		local[1] = (float)((double)local[1] + lift);
		PhotonBlastNativeFloats.Write(memory, instance + 0x304, (float)(lift + PhotonBlastNativeFloats.Read(memory, instance + 0x3C)));
		memory.WriteUInt32(instance + 0x300, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x308, memory.ReadUInt32(instance + 0x40));
		if (host.TestMovement(instance, local) == 1)
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return;
		}

		host.ClearHitBuffer();
		host.ResolveCollisions(instance);
		uint flags = memory.ReadUInt32(memory.ReadUInt32(instance + 0xA4) + 0x18);
		if ((flags & 0x100000) != 0)
			MarkEntities(instance, memory, host);

		double x = (double)PhotonBlastNativeFloats.Read(memory, instance + 0x38) + PhotonBlastNativeFloats.Read(memory, instance + 0x33C);
		double z = (double)PhotonBlastNativeFloats.Read(memory, instance + 0x40) + PhotonBlastNativeFloats.Read(memory, instance + 0x344);
		PhotonBlastNativeFloats.Write(memory, instance + 0x38, (float)x);
		PhotonBlastNativeFloats.Write(memory, instance + 0x40, (float)z);
	}

	private static void MarkEntities(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		for (uint index = 0; index < 16; index++)
		{
			uint entity = memory.ReadUInt32(EntityTable + index * 4);
			if (entity == 0)
				return;
			uint count = memory.ReadUInt16(instance + MarkedCountOffset);
			uint probe = 0;
			if (count != 0)
			{
				ushort id = memory.ReadUInt16(entity + 0x1C);
				do
				{
					if (memory.ReadUInt16(instance + MarkedIdsOffset + probe * 2) == id)
						break;
					probe++;
				}
				while (probe < count);
			}

			if (probe != count)
				continue;
			ushort entityId = memory.ReadUInt16(entity + 0x1C);
			memory.WriteUInt16(instance + MarkedCountOffset, (ushort)(count + 1));
			memory.WriteUInt16(instance + MarkedIdsOffset + count * 2, entityId);
			if (memory.ReadUInt16(instance + MarkedCountOffset) >= 9)
				return;
			host.MarkTarget(memory.ReadUInt16(entity + 0x1C), 1, memory.ReadUInt32(instance + 0x34C));
			host.SpawnEffect(entity + 0x38, 0x162);
			host.SpawnEffect(entity + 0x38, 0x163);
		}
	}
}

/// <summary>
/// The second photon blast object (vtable <c>0x00B38BD8</c>, the Mylla and Youlla blast): its destructors, the per-frame update that drives the cue frames and the draw.
/// </summary>
public static class PhotonBlastMyllaObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38BD8;

	/// <summary>The vtable slot at +0x34 the destructor calls.</summary>
	public const uint DestroySlot = 0x00B38C0C;

	/// <summary>The three float globals the draw saves and restores in place, as (original, saved) pairs.</summary>
	private static readonly (uint Original, uint Saved)[] SavedGlobals =
	[
		(0x00AF0370, 0x00AAB508), (0x00AF0374, 0x00AAB50C), (0x00AF0378, 0x00AAB510), (0x00AF037C, 0x00AAB514), (0x00AF0360, 0x00AAB504), (0x00AF0364, 0x00AAB500),
	];

	/// <summary>The render flags word the draw saves and restores.</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>Where the draw saves the render flags word.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The <c>0x006837C0</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006837C0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x006837E4</c> destructor: stores <see cref="Vtable"/>, calls the function of vtable slot +0x34, releases the blast emitters and runs the blast sub-object destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006837E4)]
	public static void Destroy(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.CallVirtualSlot(instance, memory.ReadUInt32(DestroySlot));
		host.ReleaseBlastEmitters(instance);
		host.DestroyBlastSubObject(instance);
	}

	/// <summary>
	/// The <c>0x00683BFC</c> update (vtable slot): counts frames in the dword at +0x1A4. Frame 50 starts the blast (sets +0x1A0 and spawns an aura task at the owner), frame 100 ends the cue with state 1, then the state steps run and the
	/// counter advances; frames 118, 120 and 122 spawn effects at the owner and the counter above 116 fades the float at +0x184. An owner that is not found leaves the effect positions zero, as the original's uninitialised locals read zero here.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00683BFC)]
	public static void Update(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0x1A4) == 0x32 && memory.ReadUInt32(instance + 0x1A0) == 0)
			StartBlast(instance, memory, host);

		double frame = unchecked((int)memory.ReadUInt32(instance + 0x1A4));
		if (frame == PhotonBlastNativeFloats.Read(memory, 0x0093C448) && unchecked((short)memory.ReadUInt16(instance + 0xB8)) == 1)
		{
			host.RestartBlast(instance, 3);
			memory.WriteUInt32(instance + 0x1A4, 0);
			memory.WriteUInt16(instance + 0xB8, 0);
			host.StartBlastSequence(instance, 5);
		}

		memory.WriteUInt16(instance + 0x194, memory.ReadUInt16(instance + 0xB8));
		host.StepBlastState(instance);
		host.AdvanceAnimation(instance);
		host.StepBlastEmitters(instance);
		memory.WriteUInt16(instance + 0x14C, (ushort)((memory.ReadUInt16(instance + 0x14C) + 0xF) & 0xFF));
		uint next = memory.ReadUInt32(instance + 0x1A4) + 1;
		memory.WriteUInt32(instance + 0x1A4, next);
		frame = unchecked((int)next);
		if (frame == PhotonBlastNativeFloats.Read(memory, 0x0093C430))
		{
			SpawnOwnerEffects(instance, memory, host, 0x174, 0x175);
			frame = unchecked((int)memory.ReadUInt32(instance + 0x1A4));
		}

		if (frame == PhotonBlastNativeFloats.Read(memory, 0x0093C440))
		{
			SpawnOwnerEffects(instance, memory, host, 0x169, 0);
			frame = unchecked((int)memory.ReadUInt32(instance + 0x1A4));
		}

		if (frame == PhotonBlastNativeFloats.Read(memory, 0x0093C43C))
		{
			uint owner = SpawnOwnerEffects(instance, memory, host, 0x169, 0);
			if (owner != 0)
				host.MarkTarget(memory.ReadUInt16(owner + 0x1C), 5, memory.ReadUInt32(instance + 0x150));
			frame = unchecked((int)memory.ReadUInt32(instance + 0x1A4));
		}

		if (frame > PhotonBlastNativeFloats.Read(memory, 0x0093C42C))
		{
			double fade = PhotonBlastNativeFloats.Read(memory, instance + 0x184);
			if (fade > PhotonBlastNativeFloats.Read(memory, 0x0093C438))
				PhotonBlastNativeFloats.Write(memory, instance + 0x184, (float)(fade + PhotonBlastNativeFloats.Read(memory, 0x0093C434)));
		}

		if (memory.ReadUInt32(instance + 0x1A0) != 0)
			host.PlayEntitySound(0xB6, instance);
	}

	private static void StartBlast(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		memory.WriteUInt32(instance + 0x1A0, 1);
		uint owner = host.FindEntity(memory.ReadUInt16(instance + 0x17C));
		Span<uint> raw = stackalloc uint[3];
		if (owner != 0)
			LoadPosition(owner, raw, memory);
		RaisePosition(raw, PhotonBlastNativeFloats.Read(memory, 0x0093C450));
		uint block = host.Allocate(0xD0);
		if (block != 0)
			host.ConstructAuraTask(block, instance, 5, System.Runtime.InteropServices.MemoryMarshal.Cast<uint, float>(raw), 0xAA, 0x3F000000);
	}

	private static uint SpawnOwnerEffects(uint instance, INativeMemory memory, IPhotonBlastNativeHost host, int first, int second)
	{
		uint owner = host.FindEntity(memory.ReadUInt16(instance + 0x17C));
		Span<uint> raw = stackalloc uint[3];
		if (owner != 0)
			LoadPosition(owner, raw, memory);
		RaisePosition(raw, PhotonBlastNativeFloats.Read(memory, 0x0093C444));
		Span<float> position = System.Runtime.InteropServices.MemoryMarshal.Cast<uint, float>(raw);
		host.SpawnEffectAt(position, first);
		if (second != 0)
			host.SpawnEffectAt(position, second);
		return owner;
	}

	private static void LoadPosition(uint entity, Span<uint> position, INativeMemory memory)
	{
		position[0] = memory.ReadUInt32(entity + 0x38);
		position[1] = memory.ReadUInt32(entity + 0x3C);
		position[2] = memory.ReadUInt32(entity + 0x40);
	}

	private static void RaisePosition(Span<uint> position, float lift) =>
		position[1] = BitConverter.SingleToUInt32Bits((float)((double)lift + BitConverter.UInt32BitsToSingle(position[1])));

	/// <summary>
	/// The <c>0x00683F58</c> draw (vtable slot): when the word at +0x1A0 is set, draws the blast with the render flags raised (<c>0x200820</c>) and the six lighting globals saved and restored around it.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00683F58)]
	public static void Draw(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0x1A0) == 0)
			return;
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrixBy(memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40));
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		uint flags = memory.ReadUInt32(RenderFlags);
		memory.WriteUInt32(SavedRenderFlags, flags);
		foreach ((uint original, uint saved) in SavedGlobals)
			memory.WriteUInt32(saved, memory.ReadUInt32(original));
		memory.WriteUInt32(RenderFlags, flags | 0x200820);
		host.BeginBlendPass();
		host.SelectRenderMode(0);
		host.SetRenderStatePair(0xFFFFFFFF, 0x800);
		host.SetColor(instance + 0x184);
		host.DrawBlastEffects(instance);
		host.DrawBody(instance);
		host.EndBlendPass();
		host.SelectRenderMode(0xBF);
		foreach ((uint original, uint saved) in SavedGlobals)
			memory.WriteUInt32(original, memory.ReadUInt32(saved));
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
		host.FinishBlastDraw(instance);
		host.PopMatrix();
		host.RestoreRenderState();
	}
}

/// <summary>
/// The third photon blast object (vtable <c>0x00B38CF0</c>, the Pilla blast): its destructors, the tuning globals and the release of the loaded asset at <c>0x00A9056C</c>.
/// </summary>
public static class PhotonBlastPillaObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38CF0;

	/// <summary>The vtable slot at +0x34 the destructor calls.</summary>
	public const uint DestroySlot = 0x00B38D24;

	/// <summary>The global holding the loaded asset object.</summary>
	public const uint AssetGlobal = 0x00A9056C;

	/// <summary>The tuning triplet (1.0, 8.0, 1.5) at <c>0x00A9054C</c>.</summary>
	public const uint TuningGlobal = 0x00A9054C;

	/// <summary>The <c>0x006840B0</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006840B0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The <c>0x006840D4</c> destructor: stores <see cref="Vtable"/>, calls the function of vtable slot +0x34, releases the blast emitters, unregisters the entity, releases the colliders and runs the blast sub-object destructor.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006840D4)]
	public static void Destroy(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.CallVirtualSlot(instance, memory.ReadUInt32(DestroySlot));
		host.ReleaseBlastEmitters(instance);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyBlastSubObject(instance);
	}

	/// <summary>The <c>0x00684090</c> tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="TuningGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00684090)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>The <c>0x0068414C</c> asset release: deletes the asset object with flags 1 when the global holds one, then clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068414C)]
	public static void ReleaseAsset(INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint asset = memory.ReadUInt32(AssetGlobal);
		if (asset != 0)
			host.DeleteAsset(asset, 1);
		memory.WriteUInt32(AssetGlobal, 0);
	}
}
