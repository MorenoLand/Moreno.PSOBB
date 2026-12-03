using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the jungle rock field objects (<c>bm_o_rock_jungle.bml</c>): the two fading rock models, the
/// obstacle that pushes characters out of its collider and the proximity object, plus the archive loader they share.
/// </summary>
public interface IJungleRockHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from a vtable) with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x006347A4: the base constructor of the first fading rock model (thiscall).</summary>
	void ConstructFirstRockBase(uint instance);

	/// <summary>0x006338E8: the base constructor of the second fading rock model (thiscall).</summary>
	void ConstructSecondRockBase(uint instance);

	/// <summary>0x00633734: the per-frame base update of the first fading rock model (thiscall).</summary>
	void UpdateFirstRockBase(uint instance);

	/// <summary>0x0057713C: constructs the fade controller embedded in a rock model (thiscall).</summary>
	void ConstructFade(uint fade);

	/// <summary>0x0057739C: marks the fade as increasing and calls its vtable slot 2 (thiscall).</summary>
	void StartFade(uint fade);

	/// <summary>0x005771A4: steps the fade value by its step in the direction of its flag, clamped (thiscall).</summary>
	void StepFade(uint fade);

	/// <summary>0x00577234: sets the fade direction flag at +0x18 to 0 (thiscall).</summary>
	void SetFadeDecreasing(uint fade);

	/// <summary>0x0057723C: sets the fade direction flag at +0x18 to 1 (thiscall).</summary>
	void SetFadeIncreasing(uint fade);

	/// <summary>0x00577244: returns 1 when the fade value is below its threshold, otherwise 0 (thiscall).</summary>
	uint IsFadeBelowThreshold(uint fade);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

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

	/// <summary>0x0065F960: creates a spawn handle from a 0x3C byte record (cdecl, one argument); returns the handle.</summary>
	uint CreateSpawnHandle(ReadOnlySpan<uint> record);

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments); returns <c>eax</c>.</summary>
	uint PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x00830AA0: transforms the point at <paramref name="point"/> (<c>edx</c>) by a matrix (<c>ecx</c>, null for the current one) into <paramref name="destination"/> (stack, ret 4).</summary>
	void ProjectPoint(uint matrix, uint point, Span<float> destination);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	int GetBuildMode();

	/// <summary>0x0082D990: makes the matrix in <c>ecx</c> the head of the matrix stack.</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms a vector (three raw dwords) by a matrix (<c>ecx</c>, source in <c>edx</c>, destination on the stack, ret 4).</summary>
	void TransformVector(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to the vector at <paramref name="vector"/> (<c>ecx</c>), in place.</summary>
	void AddVector(Span<uint> vector, ReadOnlySpan<uint> addend);

	/// <summary>0x006441F4: constructs the effect object at <paramref name="instance"/> from a parent and a 0x4C byte record (thiscall, two arguments, ret 8).</summary>
	void ConstructEffect(uint instance, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x00857E98: frees a block (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetCurrentArea();

	/// <summary>0x008009DC: loads the texture archive named at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x006086E8: inserts a chunk model entry in the motion test table (cdecl, five arguments).</summary>
	void AddModelEntry(uint id, uint model, uint textures, uint recordValue, uint height);

	/// <summary>0x00770748: the obstacle's base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructObstacleBase(uint instance, uint parent);

	/// <summary>0x00770660: the obstacle's base destructor (thiscall).</summary>
	void DestroyObstacleBase(uint instance);

	/// <summary>0x0077A1F4: finishes the obstacle's base setup once its position is stored (thiscall).</summary>
	void FinishObstacleBase(uint instance);

	/// <summary>0x007B97D0: builds the 0x60 byte bounds of an object from its position, angle and collider (cdecl, six arguments).</summary>
	void BuildOrientedBounds(uint x, uint y, uint z, uint angle, uint collider, Span<uint> destination);

	/// <summary>0x007B97A0: builds the 0x10 byte sphere bounds of an object from its position and collider (cdecl, five arguments).</summary>
	void BuildSphereBounds(uint x, uint y, uint z, uint collider, Span<uint> destination);

	/// <summary>0x0083D2FC: whether the oriented bounds overlap the sphere bounds (cdecl, two arguments).</summary>
	int OrientedBoundsOverlapSphere(ReadOnlySpan<uint> bounds, ReadOnlySpan<uint> sphere);

	/// <summary>0x0083DBD4: whether two sphere bounds overlap (cdecl, two arguments).</summary>
	int SpheresOverlap(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second);

	/// <summary>0x0068C414: whether the object in <c>ecx</c> can be pushed (thiscall).</summary>
	uint CanBePushed(uint instance);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st0 (angle in <c>ecx</c>).</summary>
	float Sine(uint angle);

	/// <summary>0x0082DDD8: the cosine of a fixed-point angle, returned in st0 (angle in <c>ecx</c>).</summary>
	float Cosine(uint angle);

	/// <summary>0x0077A0F8: pushes the object in <c>ecx</c> by two floats given as raw dwords (thiscall, two arguments, ret 8).</summary>
	void PushObject(uint instance, float first, float second);

	/// <summary>0x006296C8: the field object base destructor (thiscall).</summary>
	void DestroyFieldBase(uint instance);

	/// <summary>0x0062998C: the field object base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>0x0068D5A8: the player object with the given id, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint id);

	/// <summary>0x0071891C: the id of the local player (cdecl); the low word is used.</summary>
	uint GetLocalPlayerId();

	/// <summary>0x007A9180: the squared horizontal distance between two positions, returned in st0 (cdecl, two arguments).</summary>
	float HorizontalDistanceSquared(uint first, uint second);
}

/// <summary>Reads and writes the floats and records the jungle rock objects share.</summary>
internal static class JungleRockMemory
{
	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F0B0;

	/// <summary>The global holding the texture list.</summary>
	public const uint TexturesGlobal = 0x00A8F0AC;

	/// <summary>The global the effect and obstacle constructors read their parent from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The three globals the constructors copy into the spawn record at +0x24.</summary>
	public const uint SpawnVectorGlobal = 0x009C6458;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Copies the 0x3C byte spawn record into a local record and replaces the three dwords at +0x24 with the spawn vector globals.</summary>
	public static void CopySpawnRecord(INativeMemory memory, uint spawn, Span<uint> record)
	{
		for (uint index = 0; index < 15; index++)
			record[(int)index] = memory.ReadUInt32(spawn + index * 4);
		record[9] = memory.ReadUInt32(SpawnVectorGlobal);
		record[10] = memory.ReadUInt32(SpawnVectorGlobal + 4);
		record[11] = memory.ReadUInt32(SpawnVectorGlobal + 8);
	}

	/// <summary>
	/// The shared fade update of slot 12: projects the object's position, sets the fade direction from its depth against
	/// <paramref name="depthLimit"/>, and, unless the build mode is 1, stores whether the fade is below its threshold at
	/// <paramref name="flagOffset"/> and runs vtable slot 6 of the fade when it is.
	/// </summary>
	public static void UpdateFadeState(uint instance, uint fadeOffset, uint flagOffset, float depthLimit, INativeMemory memory, IJungleRockHost host)
	{
		Span<float> projected = stackalloc float[3];
		host.ProjectPoint(0, instance + 0x38, projected);
		uint fade = instance + fadeOffset;
		if (projected[2] > depthLimit)
			host.SetFadeDecreasing(fade);
		else
			host.SetFadeIncreasing(fade);
		uint below;
		if (host.GetBuildMode() == 1)
		{
			memory.WriteUInt32(instance + flagOffset, 0);
			below = 0;
		}
		else
		{
			below = host.IsFadeBelowThreshold(fade);
			memory.WriteUInt32(instance + flagOffset, below);
		}
		if (below != 0)
			host.CallVirtual(fade, memory.ReadUInt32(memory.ReadUInt32(fade) + 0x18), []);
	}

	/// <summary>The shared fade run of slot 13: when the flag at <paramref name="flagOffset"/> is set, runs vtable slot 7 of the fade.</summary>
	public static void RunFade(uint instance, uint fadeOffset, uint flagOffset, INativeMemory memory, IJungleRockHost host)
	{
		if (memory.ReadUInt32(instance + flagOffset) == 0)
			return;
		uint fade = instance + fadeOffset;
		host.CallVirtual(fade, memory.ReadUInt32(memory.ReadUInt32(fade) + 0x1C), []);
	}
}

/// <summary>
/// The first fading jungle rock model (vtable <c>0x00B2C300</c>): archive model 2 with an embedded fade controller at +0xBC
/// that follows the depth of the object's position.
/// </summary>
public static class JungleRockModel2Object
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2C300;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6450;

	/// <summary>The collider template table (one entry).</summary>
	public const uint ColliderTable = 0x009C63CC;

	/// <summary>The offset of the embedded fade controller.</summary>
	public const uint FadeOffset = 0xBC;

	/// <summary>The offset of the flag that the fade is below its threshold.</summary>
	public const uint FadeFlagOffset = 0xD8;

	/// <summary>The offset of the spawn handle.</summary>
	public const uint HandleOffset = 0xDC;

	/// <summary>The offset of the spawn parameter that the bounded parameter copies.</summary>
	public const uint ParameterOffset = 0x84;

	/// <summary>The offset of the bounded spawn parameter (-1 outside 0 to 255).</summary>
	public const uint BoundedParameterOffset = 0xB8;

	/// <summary>The offset of the float draw height.</summary>
	public const uint HeightOffset = 0xB0;

	/// <summary>The template of the debris effect record (0x4C bytes).</summary>
	public const uint EffectTemplate = 0x00933500;

	/// <summary>The matrix the debris effect starts from.</summary>
	public const uint EffectMatrix = 0x00A21740;

	/// <summary>The sound the object plays.</summary>
	public const int SoundId = 0x4D5;

	private static readonly float DepthLimit = BitConverter.UInt32BitsToSingle(0xC2180000);
	private static readonly float HeightBase = BitConverter.UInt32BitsToSingle(0x42480000);

	/// <summary>
	/// The 0x00635484 constructor (thiscall, one argument, ret 4): runs the base constructor, stores the vtable and type name, calls
	/// vtable slot 5 with the spawn record, takes archive model 2 and the textures, sets the draw height 50 above the model's
	/// first node height, registers the colliders, bounds the spawn parameter at +0x84 and creates the spawn handle from a copy of
	/// the record. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00635484)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFirstRockBase(instance);
		memory.WriteUInt32(instance, Vtable);
		host.ConstructFade(instance + FadeOffset);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x14), [spawn]);
		uint archive = memory.ReadUInt32(JungleRockMemory.ArchiveGlobal);
		uint model = archive != 0 ? host.GetArchiveModel(archive, 2) : 0;
		memory.WriteUInt32(instance + 0x34, model);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(JungleRockMemory.TexturesGlobal));
		float nodeHeight = JungleRockMemory.ReadSingle(memory, memory.ReadUInt32(model + 4) + 0x14);
		JungleRockMemory.WriteSingle(memory, instance + HeightOffset, (float)((double)HeightBase + nodeHeight));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		int parameter = unchecked((int)memory.ReadUInt32(instance + ParameterOffset));
		memory.WriteUInt32(instance + BoundedParameterOffset, parameter >= 0 && parameter < 0x100 ? (uint)parameter : 0xFFFFFFFF);
		Span<uint> record = stackalloc uint[15];
		JungleRockMemory.CopySpawnRecord(memory, spawn, record);
		memory.WriteUInt32(instance + HandleOffset, host.CreateSpawnHandle(record));
		host.StartFade(instance + FadeOffset);
		return instance;
	}

	/// <summary>The 0x0063564C update (vtable slot 1): steps the fade controller, then runs the base update (0x00633734).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063564C)]
	public static void Update(uint instance, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.StepFade(instance + FadeOffset);
		host.UpdateFirstRockBase(instance);
	}

	/// <summary>
	/// The 0x00635664 debris spawn (vtable slot 14): builds a 0x4C byte effect record from the template at 0x00933500, places it
	/// at the object's position plus a zero vector turned by the object's angle, adds archive model 3 and the textures and
	/// constructs an effect object (0x234 bytes) from it under the parent global; nothing happens when the allocation fails.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635664)]
	public static void SpawnDebris(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<uint> record = stackalloc uint[19];
		for (uint index = 0; index < 19; index++)
			record[(int)index] = memory.ReadUInt32(EffectTemplate + index * 4);
		Span<uint> offset = [0, 0, 0];
		record[3] = memory.ReadUInt32(instance + 0x38);
		record[4] = memory.ReadUInt32(instance + 0x3C);
		record[5] = memory.ReadUInt32(instance + 0x40);
		record[14] = record[4];
		host.LoadMatrix(EffectMatrix);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.TransformVector(0, offset, offset);
		host.PopMatrix();
		record[3] = memory.ReadUInt32(instance + 0x38);
		record[4] = memory.ReadUInt32(instance + 0x3C);
		record[5] = memory.ReadUInt32(instance + 0x40);
		host.AddVector(record.Slice(3, 3), offset);
		uint archive = memory.ReadUInt32(JungleRockMemory.ArchiveGlobal);
		record[16] = archive != 0 ? host.GetArchiveModel(archive, 3) : 0;
		record[17] = memory.ReadUInt32(JungleRockMemory.TexturesGlobal);
		uint effect = host.Allocate(0x234);
		if (effect == 0)
			return;
		host.ConstructEffect(effect, memory.ReadUInt32(JungleRockMemory.ParentGlobal), record);
	}

	/// <summary>The 0x00635810 sound (vtable slot 16): plays <see cref="SoundId"/> at the object's position; returns the callee's <c>eax</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The value the sound call returned.</returns>
	[Original(0x00635810)]
	public static uint PlaySound(uint instance, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.PlaySound(SoundId, instance + 0x38, 0, 0);
	}

	/// <summary>
	/// The 0x00635828 fade update (vtable slot 12): sets the fade direction from the depth of the object's position (decreasing above
	/// -38), then, unless the build mode is 1, stores whether the fade is below its threshold at +0xD8 and runs fade slot 6 when it is.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635828)]
	public static void UpdateFadeState(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		JungleRockMemory.UpdateFadeState(instance, FadeOffset, FadeFlagOffset, DepthLimit, memory, host);
	}

	/// <summary>The 0x0063589C fade run (vtable slot 13): when the flag at +0xD8 is set, runs fade slot 7.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063589C)]
	public static void RunFade(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		JungleRockMemory.RunFade(instance, FadeOffset, FadeFlagOffset, memory, host);
	}
}

/// <summary>
/// The second fading jungle rock model (vtable <c>0x00B2C360</c>): archive model 4 with an embedded fade controller at +0xB4.
/// </summary>
public static class JungleRockModel4Object
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2C360;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6454;

	/// <summary>The collider template table (one entry).</summary>
	public const uint ColliderTable = 0x009C63F8;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xD8;

	/// <summary>The offset of the embedded fade controller.</summary>
	public const uint FadeOffset = 0xB4;

	/// <summary>The offset of the flag that the fade is below its threshold.</summary>
	public const uint FadeFlagOffset = 0xD0;

	/// <summary>The offset of the spawn handle.</summary>
	public const uint HandleOffset = 0xD4;

	/// <summary>The offset of the float draw height.</summary>
	public const uint HeightOffset = 0xB0;

	private static readonly float DepthLimit = BitConverter.UInt32BitsToSingle(0xC2180000);
	private static readonly float HeightBase = BitConverter.UInt32BitsToSingle(0x42480000);

	/// <summary>The 0x006358B8 factory (cdecl, one argument): allocates the object, constructs it and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x006358B8)]
	public static uint Create(uint spawn, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00635930 constructor (thiscall, one argument, ret 4): the same shape as <see cref="JungleRockModel2Object.Construct"/> with
	/// archive model 4, the fade controller at +0xB4 and the spawn handle at +0xD4; it has no bounded parameter. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00635930)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructSecondRockBase(instance);
		memory.WriteUInt32(instance, Vtable);
		host.ConstructFade(instance + FadeOffset);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x14), [spawn]);
		uint archive = memory.ReadUInt32(JungleRockMemory.ArchiveGlobal);
		uint model = archive != 0 ? host.GetArchiveModel(archive, 4) : 0;
		memory.WriteUInt32(instance + 0x34, model);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(JungleRockMemory.TexturesGlobal));
		float nodeHeight = JungleRockMemory.ReadSingle(memory, memory.ReadUInt32(model + 4) + 0x14);
		JungleRockMemory.WriteSingle(memory, instance + HeightOffset, (float)((double)HeightBase + nodeHeight));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		Span<uint> record = stackalloc uint[15];
		JungleRockMemory.CopySpawnRecord(memory, spawn, record);
		memory.WriteUInt32(instance + HandleOffset, host.CreateSpawnHandle(record));
		host.StartFade(instance + FadeOffset);
		return instance;
	}

	/// <summary>The 0x00635AD0 update (vtable slot 1): steps the fade controller.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635AD0)]
	public static void Update(uint instance, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.StepFade(instance + FadeOffset);
	}

	/// <summary>The 0x00635ADC fade update (vtable slot 12): as <see cref="JungleRockModel2Object.UpdateFadeState"/> with the fade at +0xB4 and its flag at +0xD0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635ADC)]
	public static void UpdateFadeState(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		JungleRockMemory.UpdateFadeState(instance, FadeOffset, FadeFlagOffset, DepthLimit, memory, host);
	}

	/// <summary>The 0x00635B50 fade run (vtable slot 13): when the flag at +0xD0 is set, runs fade slot 7.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635B50)]
	public static void RunFade(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		JungleRockMemory.RunFade(instance, FadeOffset, FadeFlagOffset, memory, host);
	}
}

/// <summary>The jungle rock archive (<c>bm_o_rock_jungle.bml</c>) loader and the constants the rocks share.</summary>
public static class JungleRockArchive
{
	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C643C;

	/// <summary>The texture archive name used in area 0x1B.</summary>
	public const uint TexturesArea1B = 0x00933604;

	/// <summary>The texture archive name used in area 0x1A.</summary>
	public const uint TexturesArea1A = 0x0093361C;

	/// <summary>The texture archive name used in every other area.</summary>
	public const uint TexturesDefault = 0x00933634;

	/// <summary>The first constant global.</summary>
	public const uint FirstConstantGlobal = 0x00A8F0C4;

	/// <summary>The second constant global.</summary>
	public const uint SecondConstantGlobal = 0x00A8F0C8;

	/// <summary>The third constant global.</summary>
	public const uint ThirdConstantGlobal = 0x00A8F0CC;

	/// <summary>
	/// The 0x00635B6C loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/>, stores it in the archive
	/// global (zero when the allocation failed), loads the texture archive named for the area (0x1B, 0x1A or any other) into the texture
	/// global and registers model entry 0x3E from archive model 0 and the textures.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635B6C)]
	public static void Load(INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(JungleRockMemory.ArchiveGlobal, archive);
		int area = host.GetCurrentArea();
		uint name = area == 0x1B ? TexturesArea1B : area == 0x1A ? TexturesArea1A : TexturesDefault;
		memory.WriteUInt32(JungleRockMemory.TexturesGlobal, host.LoadTextureArchive(name));
		archive = memory.ReadUInt32(JungleRockMemory.ArchiveGlobal);
		uint model = archive != 0 ? host.GetArchiveModel(archive, 0) : 0;
		host.AddModelEntry(0x3E, model, memory.ReadUInt32(JungleRockMemory.TexturesGlobal), 0x40A00000, 0);
	}

	/// <summary>The 0x006360B4 constant setup: stores 1.0, 8.0 and 1.5 in the three constant globals.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006360B4)]
	public static void InitializeConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(FirstConstantGlobal, 0x3F800000);
		memory.WriteUInt32(SecondConstantGlobal, 0x41000000);
		memory.WriteUInt32(ThirdConstantGlobal, 0x3FC00000);
	}
}

/// <summary>
/// The jungle rock obstacle (vtable <c>0x00B2C420</c>): a field object with one collider block (+0x33C) that pushes every
/// other object overlapping the collider away along its angle.
/// </summary>
public static class JungleRockObstacleObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2C420;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6480;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x344;

	/// <summary>The size of the collider block.</summary>
	public const int ColliderBlockSize = 0x2C;

	/// <summary>The offset of the collider block pointer.</summary>
	public const uint ColliderOffset = 0x33C;

	/// <summary>The offset of the float push scale.</summary>
	public const uint PushScaleOffset = 0x340;

	/// <summary>The offset of the shape selector (0: oriented bounds, otherwise spheres).</summary>
	public const uint ShapeOffset = 0x8C;

	/// <summary>The table of all objects.</summary>
	public const uint ObjectTable = 0x00AAD720;

	/// <summary>The first of the two globals whose sum is the number of table entries.</summary>
	public const uint FirstCountGlobal = 0x00AAE164;

	/// <summary>The second of the two globals whose sum is the number of table entries.</summary>
	public const uint SecondCountGlobal = 0x00AAE168;

	/// <summary>The global holding the area stamp an object must carry (+0x3F0) to be considered.</summary>
	public const uint StampGlobal = 0x00AAFCA0;

	private static readonly float Hundred = BitConverter.UInt32BitsToSingle(0x42C80000);

	/// <summary>The 0x00635C80 deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635C80)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>
	/// The 0x00635CA4 destructor: stores the vtable, removes the object from the entity table, releases its colliders, frees the
	/// collider block and runs the base destructor (0x00770660).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635CA4)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.FreeMemory(memory.ReadUInt32(instance + ColliderOffset));
		host.DestroyObstacleBase(instance);
	}

	/// <summary>The 0x00635D1C factory (cdecl, one argument): allocates the object, constructs it under the parent global and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x00635D1C)]
	public static uint Create(uint spawn, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(JungleRockMemory.ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00635D98 constructor (thiscall, two arguments, ret 8): runs the base constructor with the parent, stores the vtable and
	/// type name, calls vtable slot 5 with the spawn record, copies the position to +0x44, +0x298 and +0x2A4, allocates the collider
	/// block (0x2C bytes, not checked), registers it and the object, clears the first three block dwords and +0x5C/+0x64 and
	/// sets the collider from the object's parameters (<see cref="InitializeUniformCollider"/> when +0x8C is nonzero, otherwise
	/// <see cref="InitializeScaledCollider"/>). Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00635D98)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructObstacleBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [spawn]);
		for (uint axis = 0; axis < 3; axis++)
		{
			uint coordinate = memory.ReadUInt32(instance + 0x38 + axis * 4);
			memory.WriteUInt32(instance + 0x2A4 + axis * 4, coordinate);
			memory.WriteUInt32(instance + 0x298 + axis * 4, coordinate);
			memory.WriteUInt32(instance + 0x44 + axis * 4, coordinate);
		}
		host.FinishObstacleBase(instance);
		uint block = host.New(ColliderBlockSize);
		memory.WriteUInt32(instance + ColliderOffset, block);
		host.InitializeColliders(instance, block, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(block, 0);
		memory.WriteUInt32(block + 4, 0);
		memory.WriteUInt32(block + 8, 0);
		if (memory.ReadUInt32(instance + ShapeOffset) == 0)
			InitializeScaledCollider(instance, memory);
		else
			InitializeUniformCollider(instance, memory);
		return instance;
	}

	/// <summary>
	/// The 0x00635EF4 update (vtable slot 1): for every object in the table other than this one, with bit 0x800 of its flags clear, an id
	/// word below 0x1000 and not 0xFFFF and the area stamp of <see cref="StampGlobal"/>, builds the bounds of both (oriented bounds
	/// against a sphere when +0x8C is zero, two spheres otherwise) and, when they overlap, pushes the other object
	/// (<see cref="PushObject"/>). The table count is read again after every push.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635EF4)]
	public static void PushOverlappingObjects(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = unchecked((int)(memory.ReadUInt32(SecondCountGlobal) + memory.ReadUInt32(FirstCountGlobal)));
		Span<uint> bounds = stackalloc uint[24];
		Span<uint> first = stackalloc uint[4];
		Span<uint> second = stackalloc uint[4];
		for (int index = 0; index < count; index++)
		{
			uint other = memory.ReadUInt32(ObjectTable + (uint)index * 4);
			if (other == 0 || other == instance)
				continue;
			if ((memory.ReadUInt32(other + 0x30) & 0x800) != 0)
				continue;
			ushort id = memory.ReadUInt16(other + 0x1C);
			if (id == 0xFFFF || id >= 0x1000)
				continue;
			if (memory.ReadUInt32(other + 0x3F0) != memory.ReadUInt32(StampGlobal))
				continue;
			uint collider = memory.ReadUInt32(instance + ColliderOffset);
			bool overlap;
			if (memory.ReadUInt32(instance + ShapeOffset) == 0)
			{
				host.BuildOrientedBounds(memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40), memory.ReadUInt32(instance + 0x60), collider, bounds);
				host.BuildSphereBounds(memory.ReadUInt32(other + 0x38), memory.ReadUInt32(other + 0x3C), memory.ReadUInt32(other + 0x40), other + 0x758, first);
				overlap = host.OrientedBoundsOverlapSphere(bounds, first) != 0;
			}
			else
			{
				host.BuildSphereBounds(memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40), collider, first);
				host.BuildSphereBounds(memory.ReadUInt32(other + 0x38), memory.ReadUInt32(other + 0x3C), memory.ReadUInt32(other + 0x40), other + 0x758, second);
				overlap = host.SpheresOverlap(first, second) != 0;
			}
			if (!overlap)
			{
				count = unchecked((int)(memory.ReadUInt32(SecondCountGlobal) + memory.ReadUInt32(FirstCountGlobal)));
				continue;
			}
			PushObject(instance, other, memory, host);
			count = unchecked((int)(memory.ReadUInt32(SecondCountGlobal) + memory.ReadUInt32(FirstCountGlobal)));
		}
	}

	/// <summary>
	/// The 0x00636068 push (thiscall, one argument, ret 4): when the other object can be pushed (0x0068C414), pushes it by the push
	/// scale (+0x340) times the sine and cosine of the object's angle (+0x60).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="other">The object to push.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636068)]
	public static void PushObject(uint instance, uint other, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CanBePushed(other) == 0)
			return;
		float sine = host.Sine(memory.ReadUInt32(instance + 0x60));
		float cosine = host.Cosine(memory.ReadUInt32(instance + 0x60));
		double scale = JungleRockMemory.ReadSingle(memory, instance + PushScaleOffset);
		double cosineScaled = (double)cosine * scale;
		host.PushObject(other, (float)((double)sine * scale), (float)cosineScaled);
	}

	/// <summary>
	/// The 0x006360D4 collider setup (when +0x8C is nonzero): clears +0x5C and +0x64, copies the position to block +0x1C, sets block +0x10
	/// and +0x0C to the dword at +0x6C, block +0x14 to 1 and +0x18 to 0x18002, and the push scale to the integer at +0x84 divided by 100.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006360D4)]
	public static void InitializeUniformCollider(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		InitializeCollider(instance, memory, 0x6C, 0x6C);
	}

	/// <summary>
	/// The 0x0063613C collider setup (when +0x8C is zero): as <see cref="InitializeUniformCollider"/> with block +0x10 taken from +0x68
	/// and block +0x0C from +0x70.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0063613C)]
	public static void InitializeScaledCollider(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		InitializeCollider(instance, memory, 0x68, 0x70);
	}

	private static void InitializeCollider(uint instance, INativeMemory memory, uint sizeOffset, uint widthOffset)
	{
		uint block = memory.ReadUInt32(instance + ColliderOffset);
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(block + 0x1C, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(block + 0x20, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(block + 0x24, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(block + 0x10, memory.ReadUInt32(instance + sizeOffset));
		memory.WriteUInt32(block + 0x0C, memory.ReadUInt32(instance + widthOffset));
		memory.WriteUInt32(block + 0x14, 1);
		memory.WriteUInt32(block + 0x18, 0x18002);
		int parameter = unchecked((int)memory.ReadUInt32(instance + 0x84));
		JungleRockMemory.WriteSingle(memory, instance + PushScaleOffset, (float)((double)parameter / Hundred));
	}
}

/// <summary>
/// The jungle rock proximity object (vtable <c>0x00B2C5C0</c>): a field object that latches a flag at +0xD4 once the player it
/// watches comes within the radius at +0xCC.
/// </summary>
public static class JungleRockRangeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2C5C0;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6484;

	/// <summary>The global holding the id of the player the object watches.</summary>
	public const uint WatchedPlayerGlobal = 0x00A9C4F4;

	/// <summary>The offset of the watch mode (1: the watched player when flagged, 2: the local player).</summary>
	public const uint ModeOffset = 0xD0;

	/// <summary>The offset of the float radius.</summary>
	public const uint RadiusOffset = 0xCC;

	/// <summary>The offset of the latched flag.</summary>
	public const uint LatchOffset = 0xD4;

	/// <summary>The player flag bit mode 1 requires.</summary>
	public const uint PlayerFlagMask = 0x400000;

	/// <summary>The 0x006361A4 deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006361A4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>The 0x006361C8 destructor: stores the vtable and runs the field object base destructor (0x006296C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006361C8)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>
	/// The 0x00636218 range check (vtable slot 13): returns 1 once latched; otherwise looks up the watched player and, in mode 1 (player
	/// flagged with 0x400000) or mode 2 (the local player is the watched one), latches the flag when the squared horizontal distance to
	/// the player is below the squared radius. Returns the latch.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The latch at +0xD4.</returns>
	[Original(0x00636218)]
	public static uint CheckInRange(uint instance, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + LatchOffset) == 1)
			return 1;
		uint player = host.GetPlayer(memory.ReadUInt32(WatchedPlayerGlobal));
		uint mode = memory.ReadUInt32(instance + ModeOffset);
		if (mode == 1)
		{
			if (player == 0 || (memory.ReadUInt32(player + 0x30) & PlayerFlagMask) == 0)
				return memory.ReadUInt32(instance + LatchOffset);
		}
		else if (mode == 2)
		{
			if ((host.GetLocalPlayerId() & 0xFFFF) != memory.ReadUInt32(WatchedPlayerGlobal) || player == 0)
				return memory.ReadUInt32(instance + LatchOffset);
		}
		else
		{
			return memory.ReadUInt32(instance + LatchOffset);
		}
		float distance = host.HorizontalDistanceSquared(player + 0x38, instance + 0x38);
		double radius = JungleRockMemory.ReadSingle(memory, instance + RadiusOffset);
		if (radius * radius > distance)
		{
			memory.WriteUInt32(instance + LatchOffset, 1);
			return 1;
		}
		return memory.ReadUInt32(instance + LatchOffset);
	}

	/// <summary>
	/// The 0x00636310 constructor (thiscall, one argument, ret 4): runs the field object base constructor with the parent, stores the
	/// vtable, copies the position to +0x50 and stores the type name. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00636310)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IJungleRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0x50, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x54, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x58, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		return instance;
	}
}
