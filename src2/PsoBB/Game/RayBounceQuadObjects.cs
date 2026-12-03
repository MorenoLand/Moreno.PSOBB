using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the textured quad object (<see cref="TexturedQuadFieldObject"/>), its texture archive (<see cref="QuadTextureArchive"/>), the ray bounce object (<see cref="RayBounceFieldObject"/>) and the cleanup task object (<see cref="CleanupTaskFieldObject"/>) at <c>0x00664E20..0x00665CAB</c>.</summary>
public interface IRayBounceQuadHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity destructor (thiscall).</summary>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007BA278: the light entity base constructor (thiscall, parent, ret 4).</summary>
	void ConstructLightEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in parameter order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void RemoveFromEntityTable(uint instance);

	/// <summary>0x007B9DE0: releases the colliders of the object (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x00770660: the field entity base destructor (thiscall).</summary>
	void DestroyFieldEntityBase(uint instance);

	/// <summary>0x00717E04: the cleanup the task object runs before its base destructor (thiscall).</summary>
	void ReleaseTaskResources(uint instance);

	/// <summary>0x007A9044: sets render states 0 to 8 and 1 to 6.</summary>
	void ApplyModelRenderStates();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void SelectTextureList(uint list);

	/// <summary>0x00829D68: selects a texture stage (stage in <c>ecx</c>).</summary>
	void SelectTextureStage(uint stage);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState1C();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void EnableRenderState1C();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00830B74: translates a matrix by three float words (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082FA0C: scales a matrix by three float words (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082E9E4: rotates a matrix around the horizontal axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the depth axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x0082B2F0: draws vertices of six dwords each with the current texture (cdecl, vertices, count and mode).</summary>
	void DrawVertices(ReadOnlySpan<uint> vertices, uint count, uint mode);

	/// <summary>0x00807E10: whether the table entry of the area id in 0x00AAFC9C is 13 (cdecl).</summary>
	uint IsAreaKindThirteen();

	/// <summary>0x008288E0: finds the save handle of a file name: -2 when it must be retried after a frame step, -1 when there is none (cdecl).</summary>
	int FindSaveHandle(uint name);

	/// <summary>0x0082C2D8: queries a save file's information into <paramref name="info"/> (cdecl, handle, name and info); -1 asks for a retry. The caller's stack frame supplies the 0x74 bytes behind it.</summary>
	int QueryFile(uint handle, uint name, Span<uint> info);

	/// <summary>0x005B9204: runs one frame step (cdecl).</summary>
	void RunFrameStep();

	/// <summary>0x006DC358: the build mode query (cdecl). The call sites push more words than the callee uses; only the first is passed.</summary>
	uint QueryBuildMode(uint handle);

	/// <summary>0x0082E940: allocates a buffer (cdecl).</summary>
	uint AllocateBuffer(uint size);

	/// <summary>0x0082E960: frees a buffer (cdecl).</summary>
	void FreeBuffer(uint buffer);

	/// <summary>0x0086B688: fills <paramref name="size"/> bytes at <paramref name="destination"/> with <paramref name="value"/> (cdecl).</summary>
	void FillBytes(uint destination, uint value, uint size);

	/// <summary>0x0086B6B8: copies <paramref name="size"/> bytes (cdecl).</summary>
	void CopyBytes(uint destination, uint source, uint size);

	/// <summary>0x0082C21C: clears the shared save status and returns zero (cdecl, buffer and destination; both ignored).</summary>
	uint ClearFileStatus(ReadOnlySpan<uint> buffer, uint destination);

	/// <summary>0x0082A9DC: initializes a texture data record (record in <c>ecx</c>, data in <c>edx</c>, three stack arguments, ret 12).</summary>
	void InitTextureData(uint record, uint data, uint first, uint second, uint third);

	/// <summary>0x0082AA0C: initializes a texture entry (entry in <c>ecx</c>, data record in <c>edx</c>, two stack arguments, ret 8).</summary>
	void InitTextureEntry(uint entry, uint record, uint first, uint flags);

	/// <summary>0x0081A7A8: registers a texture list (cdecl).</summary>
	void RegisterTextureList(uint list);

	/// <summary>0x00829DE0: releases the contents of a texture list (thiscall).</summary>
	void ReleaseTextureList(uint list);

	/// <summary>0x0077B950: the current beat clock in 30Hz ticks (cdecl).</summary>
	int GetBeatTicks();

	/// <summary>0x0050B7A4: plays sound <paramref name="sound"/> at the position vector (cdecl, three arguments).</summary>
	void PlaySoundAt(ReadOnlySpan<uint> position, uint sound, uint flags);

	/// <summary>0x007184F8: shows a text bubble for a speaker (cdecl, three arguments).</summary>
	void ShowBubbleText(uint speaker, uint text, uint flags);

	/// <summary>0x00665CAC: copies the shared recorded point into the object when it is newer (thiscall).</summary>
	void ApplySharedRecordedPoint(uint instance);

	/// <summary>0x0077FFFC: the first hit record of the segment between two points, or zero (cdecl, two point addresses and flags).</summary>
	uint TraceSegment(ReadOnlySpan<uint> from, ReadOnlySpan<uint> to, uint flags);

	/// <summary>0x0083173C: the length of the vector in <c>ecx</c>, returned in st0.</summary>
	double VectorLength(uint vector);

	/// <summary>0x0083173C: the length of a vector the caller holds in its own frame, returned in st0.</summary>
	double LocalVectorLength(ReadOnlySpan<uint> vector);

	/// <summary>0x0082DF08: normalizes a vector the caller holds in its own frame in place; the length it leaves in st0 is discarded.</summary>
	void NormalizeLocalVector(Span<uint> vector);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> to the three floats at <paramref name="target"/> (thiscall, <c>edx</c> = addend).</summary>
	void AddVectorInPlace(uint target, uint addend);

	/// <summary>0x0082F9E0: the dot product of a vector the caller holds in its own frame and the vector at <paramref name="other"/> (<c>edx</c>), returned in st0.</summary>
	double DotProduct(ReadOnlySpan<uint> vector, uint other);

	/// <summary>0x00836208: the distance of two positions (cdecl, two addresses), returned in st0.</summary>
	double Distance(uint first, uint second);

	/// <summary>0x0068D5A8: the player character of a slot, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00694C6C: the controller index of the local player (cdecl).</summary>
	uint GetControllerIndex();

	/// <summary>0x007C1100: whether the pad's word at +0x48 holds the mask (thiscall, mask, ret 4).</summary>
	uint PadHasMask(uint pad, uint mask);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero here).</summary>
	void PlaySoundAtRecord(uint sound, uint position, uint first, uint second);

	/// <summary>0x008003E0: sends a message record the caller built in its own frame (thiscall, record in <c>ecx</c>).</summary>
	void SendMessageRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0069BB6C: offsets the player's position along its heading, writing the two results through the pointers in the arguments (player in <c>ecx</c>, angle, two result pointers, ret 12).</summary>
	void ProjectPlayerOffset(uint player, uint angle, out uint first, out uint second);
}

/// <summary>Helpers shared by the ray bounce quad objects.</summary>
internal static class RayBounceQuadMath
{
	/// <summary>A single-precision float from its bits.</summary>
	internal static float Single(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>The bits of a single-precision float.</summary>
	internal static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

	/// <summary>The single-precision float stored at <paramref name="address"/>.</summary>
	internal static float ReadSingle(INativeMemory memory, uint address) => Single(memory.ReadUInt32(address));

	/// <summary>Stores a double rounded to single precision (<c>fstp dword</c>).</summary>
	internal static void WriteSingle(INativeMemory memory, uint address, double value) => memory.WriteUInt32(address, Bits((float)value));

	/// <summary>The double stored at <paramref name="address"/>.</summary>
	internal static double ReadDouble(INativeMemory memory, uint address) =>
		BitConverter.Int64BitsToDouble((long)(((ulong)memory.ReadUInt32(address + 4) << 32) | memory.ReadUInt32(address)));

	/// <summary>Whether a compare of <paramref name="value"/> with <paramref name="zero"/> sets the zero flag (equal or unordered).</summary>
	internal static bool IsEqualOrUnordered(double value, double zero) => !(value < zero || value > zero);

	/// <summary>Sets bits in the word at <paramref name="address"/>.</summary>
	internal static void OrWord(INativeMemory memory, uint address, uint bits) => memory.WriteUInt16(address, (ushort)(memory.ReadUInt16(address) | bits));
}

/// <summary>
/// The textured quad object (vtable <c>0x00B345D8</c>, 0x90 bytes): a field entity that draws one texture quad from the archive in <see cref="QuadTextureArchive"/> at its
/// position, rotation and scale.
/// </summary>
public static class TexturedQuadFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B345D8;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint SpawnRecordSlotAddress = 0x00B345EC;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C8FE0;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global that turns the draw off when it holds 1.</summary>
	public const uint DrawDisabledGlobal = 0x00A16380;

	/// <summary>The vertex template the draw copies from; only its dwords +8, +0x14, +0x20 and +0x2C survive in the vertices.</summary>
	public const uint VertexTemplate = 0x009395C4;

	/// <summary>The 0x00664E20 deleting destructor (stdcall, flags, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664E20)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IRayBounceQuadHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00664E44 destructor: stores the vtable and runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664E44)]
	public static void Destroy(uint instance, INativeMemory memory, IRayBounceQuadHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>The 0x006650C8 factory (cdecl, one argument): allocates 0x90 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x006650C8)]
	public static uint Create(uint spawn, INativeMemory memory, IRayBounceQuadHost host)
	{
		uint block = host.Allocate(0x90);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>The 0x00665144 constructor (thiscall, parent and spawn record, ret 8): runs the light entity base constructor, stores the vtable and type name and applies the spawn record through the vtable. Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00665144)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IRayBounceQuadHost host)
	{
		host.ConstructLightEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		return instance;
	}

	/// <summary>
	/// The 0x00664E94 draw (vtable slot 2): unless drawing is disabled or no archive is loaded, it draws a quad of 20 by 20 units with the archive's texture list under the
	/// object's translation (+0x38), rotations (+0x64, +0x5C, +0x60), scale (+0x68) and a final quarter turn about the depth axis. The quad's third, sixth, ninth and twelfth
	/// vertex words come from the template.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664E94)]
	public static void Draw(uint instance, INativeMemory memory, IRayBounceQuadHost host)
	{
		if (memory.ReadUInt32(DrawDisabledGlobal) == 1 || memory.ReadUInt32(QuadTextureArchive.ArchiveGlobal) == 0)
			return;

		uint corner0 = memory.ReadUInt32(VertexTemplate + 8);
		uint corner1 = memory.ReadUInt32(VertexTemplate + 0x14);
		uint corner2 = memory.ReadUInt32(VertexTemplate + 0x20);
		uint corner3 = memory.ReadUInt32(VertexTemplate + 0x2C);
		const uint Low = 0xC1200000, High = 0x41200000, One = 0x3F800000, Missing = 0xFFFFFFFF;
		ReadOnlySpan<uint> vertices =
		[
			Low, High, corner0, 0, 0, Missing,
			Low, Low, corner1, 0, One, Missing,
			High, High, corner2, One, 0, Missing,
			High, Low, corner3, One, One, Missing,
		];

		host.ApplyModelRenderStates();
		host.SelectTextureList(QuadTextureArchive.TextureListHead);
		host.SelectTextureStage(0);
		host.DisableRenderState1C();
		host.PushMatrix();
		host.TranslateMatrix(0, memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40));
		host.RotateMatrixZ(0, memory.ReadUInt32(instance + 0x64));
		host.RotateMatrixX(0, memory.ReadUInt32(instance + 0x5C));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.ScaleMatrix(0, memory.ReadUInt32(instance + 0x68), memory.ReadUInt32(instance + 0x6C), memory.ReadUInt32(instance + 0x70));
		host.RotateMatrixZ(0, 0x4000);
		host.DrawVertices(vertices, 4, 0);
		host.PopMatrix();
		host.EnableRenderState1C();
	}
}

/// <summary>
/// The texture archive of the textured quad object: a buffer read from a save file and registered as the texture list at <see cref="TextureListHead"/>, held in the
/// globals at <c>0x00A8FB3C</c>..<c>0x00A8FB74</c>.
/// </summary>
public static class QuadTextureArchive
{
	/// <summary>The global holding the archive buffer, or zero when none is loaded.</summary>
	public const uint ArchiveGlobal = 0x00A8FB3C;

	/// <summary>The texture data record the archive buffer is wrapped in.</summary>
	public const uint TextureData = 0x00A8FB40;

	/// <summary>The head of the registered texture list (a pointer to <see cref="TextureEntry"/> and a count word behind it).</summary>
	public const uint TextureListHead = 0x00A8FB6C;

	/// <summary>The texture entry the head points at.</summary>
	public const uint TextureEntry = 0x00A8FB74;

	/// <summary>The global holding the logical file name.</summary>
	public const uint NameGlobal = 0x009C8FE4;

	/// <summary>
	/// The 0x006651B4 loader: for the area kind 13 and no archive loaded yet, it finds the save handle of the file name (stepping frames while it is busy), queries the file, reads
	/// it into a fresh buffer sized from the page count (0x4000 bytes per page), waits for the build mode and then stores the archive. The buffer it reads into is freed again.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006651B4)]
	public static void LoadFromSave(INativeMemory memory, IRayBounceQuadHost host)
	{
		if (host.IsAreaKindThirteen() == 0)
			return;
		if (memory.ReadUInt32(ArchiveGlobal) != 0)
			return;

		Span<uint> frame = stackalloc uint[0x1F];
		uint handle;
		while (true)
		{
			int found = host.FindSaveHandle(memory.ReadUInt32(NameGlobal));
			if (found == -2)
			{
				host.RunFrameStep();
				continue;
			}

			if (found == -1)
				return;
			handle = unchecked((uint)found);
			break;
		}

		int status;
		do
		{
			status = host.QueryFile(handle, memory.ReadUInt32(NameGlobal), frame[2..]);
		}
		while (status == -1);
		if (status != 0)
			return;

		uint size = (frame[3] & 0xFFFF) << 14;
		uint buffer = host.AllocateBuffer(size);
		if (buffer == 0)
			return;

		host.FillBytes(buffer, 0, (frame[3] & 0xFFFF) << 14);
		host.QueryBuildMode(handle);
		uint mode = host.QueryBuildMode(handle);
		while (mode != 0)
		{
			host.RunFrameStep();
			mode = host.QueryBuildMode(handle);
		}

		if (host.ClearFileStatus(frame[7..], buffer) == 0)
			Store(frame[0x1D], frame[0x1E], memory, host);
		host.FreeBuffer(buffer);
	}

	/// <summary>The 0x006652A8 entry (cdecl, source and size): runs <see cref="Store"/> with the two arguments in <c>eax</c> and <c>edx</c>.</summary>
	/// <param name="source">The archive bytes.</param>
	/// <param name="size">Their length.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006652A8)]
	public static void StoreFromArguments(uint source, uint size, INativeMemory memory, IRayBounceQuadHost host) => Store(source, size, memory, host);

	/// <summary>
	/// The 0x006652B0 store (source in <c>eax</c>, size in <c>edx</c>): allocates a buffer, keeps it in <see cref="ArchiveGlobal"/>, copies the source into it and, when the
	/// allocation worked, wraps it in the texture data and entry and registers the list.
	/// </summary>
	/// <param name="source">The archive bytes.</param>
	/// <param name="size">Their length.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006652B0)]
	public static void Store(uint source, uint size, INativeMemory memory, IRayBounceQuadHost host)
	{
		uint buffer = host.AllocateBuffer(size);
		memory.WriteUInt32(ArchiveGlobal, buffer);
		if (buffer == 0)
			return;

		host.CopyBytes(buffer, source, size);
		memory.WriteUInt32(TextureListHead, TextureEntry);
		memory.WriteUInt32(TextureListHead + 4, 1);
		host.InitTextureData(TextureData, memory.ReadUInt32(ArchiveGlobal), 0, 0, 0);
		host.InitTextureEntry(TextureEntry, TextureData, 0, 0x40000000);
		host.RegisterTextureList(TextureListHead);
	}

	/// <summary>The 0x00665320 release: frees the archive buffer, clears <see cref="ArchiveGlobal"/> and releases the texture list when its entry has a content pointer at +8.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665320)]
	public static void Release(INativeMemory memory, IRayBounceQuadHost host)
	{
		uint buffer = memory.ReadUInt32(ArchiveGlobal);
		if (buffer == 0)
			return;

		host.FreeBuffer(buffer);
		uint contents = memory.ReadUInt32(memory.ReadUInt32(TextureListHead) + 8);
		memory.WriteUInt32(ArchiveGlobal, 0);
		if (contents != 0)
			host.ReleaseTextureList(TextureListHead);
	}

	/// <summary>The 0x00665354 forget: clears <see cref="ArchiveGlobal"/> without freeing the buffer.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00665354)]
	public static void Forget(INativeMemory memory) => memory.WriteUInt32(ArchiveGlobal, 0);
}

/// <summary>
/// The ray bounce object (vtable <c>0x00B347E0</c>): a field entity that flies along the velocity at +0x34C, bounces off up to three hit surfaces per update
/// (reflecting the velocity about the surface normal and damping it by +0x348) and reports when a player stands near its path.
/// </summary>
public static class RayBounceFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B347E0;

	/// <summary>The limit the beat phase is compared with (a signed word).</summary>
	public const uint PhaseLimitGlobal = 0x00A8FBB4;

	/// <summary>The float added to the height of the sound position, and the distance beyond which the player no longer counts as near.</summary>
	public const uint HeightOffsetGlobal = 0x00A8FBBC, NearDistanceGlobal = 0x00A8FBE4;

	/// <summary>The four position records the player proximity checks measure from.</summary>
	public const uint ProximityPointA = 0x00A8FBCC, ProximityPointB = 0x00A8FBD8, ProximityPointC = 0x009C937C, ProximityPointD = 0x009C9370;

	/// <summary>The shared status word of the proximity checks (bits 1, 2, 0x10 and 0x20 mark the point that reported) and the two counters behind it.</summary>
	public const uint StatusGlobal = 0x00A8FC10, CounterAGlobal = 0x00A8FC44, CounterBGlobal = 0x00A8FC48;

	/// <summary>The global holding the slot of the player the update tracks.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The float constants of the update: zero for the velocity check, the fall limit, the ray factor, the unit, the lift scale and the zero for the player check.</summary>
	public const uint VelocityZeroConstant = 0x009396E4, FallLimitConstant = 0x009396E8, RayFactorConstant = 0x009396E0, UnitConstant = 0x009396DC,
		LiftScaleConstant = 0x009396D8, PlayerZeroConstant = 0x009396D4;

	/// <summary>The double constants of the heading conversion: the divisor (an approximation of a full turn) and the units per turn.</summary>
	public const uint TurnDivisorConstant = 0x00939638, TurnScaleConstant = 0x00939640;

	/// <summary>The texts shown: the fall text and the two proximity texts.</summary>
	public const uint FallText = 0x00939780, NearText = 0x00939794, StillText = 0x009397A4;

	/// <summary>The position of the message records' pad table, 80 bytes per controller.</summary>
	public const uint PadTable = 0x00AAE75C;

	/// <summary>The global holding the pad mask the hit message tests.</summary>
	public const uint PadMaskGlobal = 0x00A0F674;

	/// <summary>The 0x00665360 deleting destructor (stdcall, flags, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665360)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IRayBounceQuadHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00665384 destructor: stores the vtable, removes the object from the entity table, releases its colliders and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665384)]
	public static void Destroy(uint instance, INativeMemory memory, IRayBounceQuadHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.RemoveFromEntityTable(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldEntityBase(instance);
	}

	/// <summary>
	/// The 0x0066546C update (vtable slot 1): takes the beat clock modulo 2592 into +0x358. At or beyond the phase limit it plays two sounds at the position lifted by the height
	/// offset, shows the fall text and marks the object for release. Otherwise it runs <see cref="UpdatePlayerProximity"/> and the shared recorded point, marks the object for
	/// release below the fall limit, applies gravity (+0x344) to +0x350, advances the position by the velocity and then bounces up to three times: each time it traces a segment
	/// from three velocities behind to one ahead and, on a hit, reflects the velocity about the surface normal, damps it by +0x348 (and +0x39C) and zeroes it when its length
	/// falls below one minus the damping.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066546C)]
	public static void Update(uint instance, INativeMemory memory, IRayBounceQuadHost host)
	{
		int beat = host.GetBeatTicks();
		int high = (int)(((long)beat * 0x1948B0FD) >> 32);
		int quotient = (high >> 8) - (beat >> 31);
		int phase = unchecked(beat - quotient * 2592);
		memory.WriteUInt32(instance + 0x358, unchecked((uint)phase));
		int limit = (short)memory.ReadUInt16(PhaseLimitGlobal);
		if (phase >= limit)
		{
			Span<uint> sound =
			[
				memory.ReadUInt32(instance + 0x38),
				RayBounceQuadMath.Bits((float)((double)RayBounceQuadMath.ReadSingle(memory, instance + 0x3C) + RayBounceQuadMath.ReadSingle(memory, HeightOffsetGlobal))),
				memory.ReadUInt32(instance + 0x40),
			];
			host.PlaySoundAt(sound, 0x45, 0x40);
			host.PlaySoundAt(sound, 0x46, 0x40);
			host.ShowBubbleText(memory.ReadUInt16(instance + 0x1C), FallText, 0x1B);
			RayBounceQuadMath.OrWord(memory, instance + 8, 1);
			return;
		}

		UpdatePlayerProximity(instance, memory.ReadUInt16(PlayerSlotGlobal), memory, host);
		host.ApplySharedRecordedPoint(instance);
		float height = RayBounceQuadMath.ReadSingle(memory, instance + 0x3C);
		if (!((double)height > RayBounceQuadMath.ReadSingle(memory, FallLimitConstant)))
			RayBounceQuadMath.OrWord(memory, instance + 8, 1);

		float x = RayBounceQuadMath.ReadSingle(memory, instance + 0x38);
		float z = RayBounceQuadMath.ReadSingle(memory, instance + 0x40);
		RayBounceQuadMath.WriteSingle(memory, instance + 0x350, (double)RayBounceQuadMath.ReadSingle(memory, instance + 0x350) + RayBounceQuadMath.ReadSingle(memory, instance + 0x344));
		float y = height;
		host.AddVectorInPlace(instance + 0x38, instance + 0x34C);
		for (int step = 0; step < 3; step++)
		{
			float targetX = (float)((double)x + RayBounceQuadMath.ReadSingle(memory, instance + 0x34C));
			float targetY = (float)((double)y + RayBounceQuadMath.ReadSingle(memory, instance + 0x350));
			float targetZ = (float)((double)z + RayBounceQuadMath.ReadSingle(memory, instance + 0x354));
			Span<uint> velocity = [memory.ReadUInt32(instance + 0x34C), memory.ReadUInt32(instance + 0x350), memory.ReadUInt32(instance + 0x354)];
			float length = (float)host.LocalVectorLength(velocity);
			if (RayBounceQuadMath.IsEqualOrUnordered(length, RayBounceQuadMath.ReadSingle(memory, VelocityZeroConstant)))
				return;

			host.NormalizeLocalVector(velocity);
			double factor = RayBounceQuadMath.ReadSingle(memory, RayFactorConstant);
			Span<uint> behind =
			[
				RayBounceQuadMath.Bits((float)((double)RayBounceQuadMath.Single(velocity[0]) * length * factor + x)),
				RayBounceQuadMath.Bits((float)((double)RayBounceQuadMath.Single(velocity[1]) * length * factor + y)),
				RayBounceQuadMath.Bits((float)((double)RayBounceQuadMath.Single(velocity[2]) * length * factor + z)),
			];
			Span<uint> ahead = [RayBounceQuadMath.Bits(targetX), RayBounceQuadMath.Bits(targetY), RayBounceQuadMath.Bits(targetZ)];
			uint hit = host.TraceSegment(behind, ahead, 0x17EF);
			if (hit == 0)
				return;

			uint surface = memory.ReadUInt32(hit + 4);
			float hitX = RayBounceQuadMath.ReadSingle(memory, surface);
			float hitY = RayBounceQuadMath.ReadSingle(memory, surface + 4);
			float hitZ = RayBounceQuadMath.ReadSingle(memory, surface + 8);
			float normalX = RayBounceQuadMath.ReadSingle(memory, surface + 0xC);
			float normalY = RayBounceQuadMath.ReadSingle(memory, surface + 0x10);
			float normalZ = RayBounceQuadMath.ReadSingle(memory, surface + 0x14);
			Span<uint> incoming = [memory.ReadUInt32(instance + 0x34C), memory.ReadUInt32(instance + 0x350), memory.ReadUInt32(instance + 0x354)];
			double dot = host.DotProduct(incoming, surface + 0xC);
			float towardX = (float)((double)hitX - x);
			float towardZ = (float)((double)hitZ - z);
			double twice = dot + dot;
			incoming[0] = RayBounceQuadMath.Bits((float)(-(double)normalX * twice + RayBounceQuadMath.Single(incoming[0])));
			incoming[1] = RayBounceQuadMath.Bits((float)(-(double)normalY * twice + RayBounceQuadMath.Single(incoming[1])));
			incoming[2] = RayBounceQuadMath.Bits((float)(-(double)normalZ * twice + RayBounceQuadMath.Single(incoming[2])));
			host.LocalVectorLength([RayBounceQuadMath.Bits(towardX), 0, RayBounceQuadMath.Bits(towardZ)]);

			double damping = RayBounceQuadMath.ReadSingle(memory, instance + 0x348);
			RayBounceQuadMath.WriteSingle(memory, instance + 0x34C, RayBounceQuadMath.Single(incoming[0]) * damping);
			RayBounceQuadMath.WriteSingle(memory, instance + 0x354, RayBounceQuadMath.Single(incoming[2]) * damping);
			host.NormalizeLocalVector(incoming);
			double bounceY = RayBounceQuadMath.Single(incoming[1]);
			double dampedSpin = RayBounceQuadMath.ReadSingle(memory, instance + 0x39C) * damping;
			RayBounceQuadMath.WriteSingle(memory, instance + 0x39C, dampedSpin);
			RayBounceQuadMath.WriteSingle(memory, instance + 0x350, bounceY * dampedSpin);
			double remaining = host.LocalVectorLength([memory.ReadUInt32(instance + 0x34C), memory.ReadUInt32(instance + 0x39C), memory.ReadUInt32(instance + 0x354)]);
			double slowLimit = RayBounceQuadMath.ReadSingle(memory, UnitConstant) - damping;
			double carryX, carryZ;
			if (slowLimit > remaining)
			{
				carryX = carryZ = RayBounceQuadMath.ReadSingle(memory, VelocityZeroConstant);
				memory.WriteUInt32(instance + 0x34C, 0);
				memory.WriteUInt32(instance + 0x350, 0);
				memory.WriteUInt32(instance + 0x354, 0);
			}
			else
			{
				carryX = RayBounceQuadMath.ReadSingle(memory, instance + 0x34C);
				carryZ = RayBounceQuadMath.ReadSingle(memory, instance + 0x354);
			}

			float newX = (float)(carryX + x);
			float newZ = (float)(carryZ + z);
			float newY = (float)(bounceY * RayBounceQuadMath.ReadSingle(memory, LiftScaleConstant) + hitY);
			x = newX;
			y = newY;
			z = newZ;

			RayBounceQuadMath.WriteSingle(memory, instance + 0x38, x);
			x = (float)((double)x + RayBounceQuadMath.ReadSingle(memory, instance + 0x34C));
			RayBounceQuadMath.WriteSingle(memory, instance + 0x3C, y);
			y = (float)((double)y + RayBounceQuadMath.ReadSingle(memory, instance + 0x350));
			RayBounceQuadMath.WriteSingle(memory, instance + 0x40, z);
			z = (float)((double)z + RayBounceQuadMath.ReadSingle(memory, instance + 0x354));
		}
	}

	/// <summary>
	/// The 0x00665864 proximity update (thiscall, player slot word, ret 4): for the player of the slot, checks the four proximity points in turn; each one within the near
	/// distance of the object while it stands still sets its bit in the shared status word and, once per object, bumps a counter. Then it shows the near text when the status
	/// asks for it, tracks standing still in +0x360/+0x364 (showing the still text on the first frame) and, when the object stands still within the near distance of the
	/// player, sends the hit message once with the heading to the player.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The player slot word.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665864)]
	public static void UpdatePlayerProximity(uint instance, uint slot, INativeMemory memory, IRayBounceQuadHost host)
	{
		uint player = host.GetPlayer(slot & 0xFFFF);
		if (player == 0)
			return;

		uint position = instance + 0x38;
		uint velocity = instance + 0x34C;
		MarkProximity(instance, ProximityPointA, 2, CounterBGlobal, 1, memory, host);
		MarkProximity(instance, ProximityPointB, 1, CounterAGlobal, 1, memory, host);
		MarkProximity(instance, ProximityPointC, 0x10, CounterAGlobal, 3, memory, host);
		MarkProximity(instance, ProximityPointD, 0x20, CounterBGlobal, 3, memory, host);

		int status = (short)memory.ReadUInt16(StatusGlobal);
		int masked = status & 0x33;
		if (masked != 0 && (status & 8) == 0 && (status & 4) == 0)
		{
			host.ShowBubbleText(memory.ReadUInt16(instance + 0x1C), NearText, 0x1B);
			masked = memory.ReadUInt16(StatusGlobal) & 0x33;
		}

		if (masked == 0 && memory.ReadUInt32(instance + 0x368) != 0)
			memory.WriteUInt32(instance + 0x368, 0);

		float speed = (float)host.VectorLength(velocity);
		bool still = RayBounceQuadMath.IsEqualOrUnordered(speed, RayBounceQuadMath.ReadSingle(memory, PlayerZeroConstant));
		if (still)
		{
			if (memory.ReadUInt32(instance + 0x360) == 0)
			{
				memory.WriteUInt32(instance + 0x364, memory.ReadUInt32(instance + 0x364) + 1);
				host.ShowBubbleText(memory.ReadUInt16(instance + 0x1C), StillText, 0x1B);
			}

			memory.WriteUInt32(instance + 0x360, 1);
		}
		else
			memory.WriteUInt32(instance + 0x360, 0);

		double distance = host.Distance(position, player + 0x38);
		if (distance > RayBounceQuadMath.ReadSingle(memory, HeightOffsetGlobal))
		{
			memory.WriteUInt32(instance + 0x30, 0);
			return;
		}

		if (memory.ReadUInt32(instance + 0x30) == 1)
			return;

		double x = RayBounceQuadMath.ReadSingle(memory, instance + 0x38);
		double z = RayBounceQuadMath.ReadSingle(memory, instance + 0x40);
		memory.WriteUInt32(instance + 0x30, 1);
		double heading = Math.Atan2(x - RayBounceQuadMath.ReadSingle(memory, player + 0x38), z - RayBounceQuadMath.ReadSingle(memory, player + 0x40));
		heading = heading * RayBounceQuadMath.ReadDouble(memory, TurnScaleConstant) / RayBounceQuadMath.ReadDouble(memory, TurnDivisorConstant);
		int angle = FloatingPointMath.TruncateToInt32(heading);
		if (still)
		{
			SendHitMessage(position, memory.ReadUInt32(instance + 0x358), unchecked((uint)angle), memory, host);
			SendPlayerReleaseMessage(instance, memory, host);
		}
	}

	/// <summary>
	/// One proximity check of <see cref="UpdatePlayerProximity"/>: when the object is within the near distance of the point (or the distance is not a number) and its velocity
	/// has zero length, it sets <paramref name="bit"/> in the status word and, if the object has not reported yet, adds <paramref name="increment"/> to the counter and marks it
	/// as reported in +0x368.
	/// </summary>
	private static void MarkProximity(uint instance, uint point, uint bit, uint counter, uint increment, INativeMemory memory, IRayBounceQuadHost host)
	{
		double distance = host.Distance(point, instance + 0x38);
		if (distance > RayBounceQuadMath.ReadSingle(memory, NearDistanceGlobal))
			return;
		if (!RayBounceQuadMath.IsEqualOrUnordered(host.VectorLength(instance + 0x34C), RayBounceQuadMath.ReadSingle(memory, PlayerZeroConstant)))
			return;

		RayBounceQuadMath.OrWord(memory, StatusGlobal, bit);
		if (memory.ReadUInt32(instance + 0x368) != 0)
			return;

		memory.WriteUInt32(instance + 0x368, 1);
		memory.WriteUInt32(counter, memory.ReadUInt32(counter) + increment);
	}

	/// <summary>The 0x00665BA4 entry (cdecl, position, third and second words): runs <see cref="SendHitMessage"/> with the arguments in <c>eax</c>, <c>edx</c> and <c>ecx</c>.</summary>
	/// <param name="position">The position record.</param>
	/// <param name="secondWord">The word stored at +8 of the message record.</param>
	/// <param name="firstWord">The word stored at +4 of the message record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665BA4)]
	public static void SendHitMessageFromArguments(uint position, uint secondWord, uint firstWord, INativeMemory memory, IRayBounceQuadHost host) =>
		SendHitMessage(position, firstWord, secondWord, memory, host);

	/// <summary>
	/// The 0x00665BB0 hit message (position in <c>eax</c>, first word in <c>ecx</c>, second word in <c>edx</c>): sends the record 0x79, 6, the two words and the position's
	/// x and z, and plays sound 0x34 at the position when the local pad holds the mask (0x87 otherwise). The record's bytes 2, 3 and the bytes behind +0x14 are never written;
	/// they are zero here.
	/// </summary>
	/// <param name="position">The position record.</param>
	/// <param name="firstWord">The word stored at +4.</param>
	/// <param name="secondWord">The word stored at +8.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665BB0)]
	public static void SendHitMessage(uint position, uint firstWord, uint secondWord, INativeMemory memory, IRayBounceQuadHost host)
	{
		Span<uint> words = stackalloc uint[6];
		words[1] = firstWord;
		words[2] = secondWord;
		words[3] = memory.ReadUInt32(position);
		words[4] = memory.ReadUInt32(position + 8);
		Span<byte> record = System.Runtime.InteropServices.MemoryMarshal.AsBytes(words);
		record[0] = 0x79;
		record[1] = 6;
		uint pad = PadTable + host.GetControllerIndex() * 80;
		if (host.PadHasMask(pad, memory.ReadUInt32(PadMaskGlobal)) != 0)
		{
			host.PlaySoundAtRecord(0x34, position, 0, 0);
			record[0x14] = 1;
		}
		else
		{
			host.PlaySoundAtRecord(0x87, position, 0, 0);
			record[0x14] = 0;
		}

		host.SendMessageRecord(record[..0x15]);
	}

	/// <summary>
	/// The 0x00665C34 release message (thiscall, the object is not used): for the player of the slot in 0x00A9C4F4 it sends the record 0x40, 4, the slot word and the point the
	/// player's heading projects (the two results also stay in the frame words +0x10 and +0x14 the message call passes on).
	/// </summary>
	/// <param name="instance">The object (unused).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665C34)]
	public static void SendPlayerReleaseMessage(uint instance, INativeMemory memory, IRayBounceQuadHost host)
	{
		_ = instance;
		uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
		if (player == 0)
			return;

		host.ProjectPlayerOffset(player, memory.ReadUInt32(player + 0x60), out uint first, out uint second);
		Span<uint> words = stackalloc uint[6];
		Span<byte> record = System.Runtime.InteropServices.MemoryMarshal.AsBytes(words);
		words[5] = first;
		words[4] = second;
		record[0] = 0x40;
		record[1] = 4;
		record[2] = (byte)memory.ReadUInt16(PlayerSlotGlobal);
		record[3] = (byte)(memory.ReadUInt16(PlayerSlotGlobal) >> 8);
		words[1] = first;
		words[2] = second;
		words[3] = 0;
		host.SendMessageRecord(record[..0x15]);
	}
}

/// <summary>The cleanup task object (vtable <c>0x00B347C8</c>): a task object whose destructor runs a cleanup before the shared task base destructor.</summary>
public static class CleanupTaskFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B347C8;

	/// <summary>The 0x006653EC deleting destructor (stdcall, flags, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006653EC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IRayBounceQuadHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00665410 destructor: stores the vtable, runs the task cleanup and the shared task base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665410)]
	public static void Destroy(uint instance, INativeMemory memory, IRayBounceQuadHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.ReleaseTaskResources(instance);
		host.DestroyBase(instance);
	}
}
