using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the track-following ex-doa door objects (the five variants with vtables <c>0x00B31FC4</c>, <c>0x00B31FF8</c>,
/// <c>0x00B3202C</c>, <c>0x00B32060</c> and <c>0x00B32094</c> on the base <c>0x00B31F90</c>) and of the switch object that shares their
/// door sounds.
/// </summary>
public interface IExDoaTrackDoorHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the destructor of the field entity the door base derives from (thiscall).</summary>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructFieldEntity(uint instance, uint parent);

	/// <summary>0x007BA33C: applies the set data record to the object; the original calls it through the vtable slot at <c>0x00B31FA4</c> (thiscall, one argument, ret 4).</summary>
	void ApplySetData(uint instance, uint setData);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	uint GetAreaId();

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments; the last two are zero); the position record is read by the callee.</summary>
	void PlaySound(uint sound, uint position, uint first, uint second);

	/// <summary>0x006134C8: whether a player is within the squared range of the object (thiscall, one float argument, ret 4).</summary>
	uint IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of a collider of the object (thiscall, two arguments, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint OperatorNew(int size);

	/// <summary>0x005B7A84: constructs a model archive from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x005B8610: the model of an archive entry (thiscall, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion of an archive entry (thiscall, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00829DE0: unbinds the texture list in <c>ecx</c> (thiscall).</summary>
	void ReleaseTextureList(uint list);

	/// <summary>0x0082E960: frees a texture list (cdecl, one argument).</summary>
	void FreeTextureList(uint list);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x00656644: poses the first variant right after construction (thiscall, no arguments).</summary>
	void PoseFirstVariant(uint instance);

	/// <summary>0x00656460: poses the second variant right after construction (thiscall, no arguments).</summary>
	void PoseSecondVariant(uint instance);

	/// <summary>A call through a vtable slot of the object (thiscall, <c>ecx</c> = the object; the callee pops its own arguments); returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x008304C8: selects the motion time for the next sample (stdcall, one float argument, ret 4).</summary>
	void SetMotionTime(float time);

	/// <summary>0x0082FACC: samples the posed model's position into <paramref name="position"/> (thiscall, <c>edx</c> = the output, three pointers to stack records, ret 12).</summary>
	void SampleModel(uint model, Span<float> position);

	/// <summary>0x0082F9C4: subtracts <paramref name="source"/> from the vector <paramref name="target"/> in place (<c>ecx</c> = target, <c>edx</c> = source).</summary>
	void SubtractVector(Span<float> target, ReadOnlySpan<float> source);

	/// <summary>0x0082EBAC: adds the vector at address <paramref name="addend"/> to <paramref name="target"/> in place (<c>ecx</c> = target, <c>edx</c> = addend).</summary>
	void AddVector(Span<float> target, uint addend);

	/// <summary>0x007A8D98: converts a direction to X and Z angles (cdecl, three arguments).</summary>
	void DirectionToAngles(ReadOnlySpan<float> direction, out int angleX, out int angleZ);

	/// <summary>0x007A8C74: turns an angle toward a target by at most a step (cdecl, three arguments); returns <c>eax</c>.</summary>
	uint TurnToward(uint current, int target, int step);

	/// <summary>0x007A900C: the signed wrapped difference of two angles (cdecl, two arguments).</summary>
	int AngleDifference(int from, int to);

	/// <summary>0x00780630: finds the collision record under a position (cdecl, two arguments); zero when there is none.</summary>
	uint FindFloorRecord(ReadOnlySpan<float> position, uint kind);

	/// <summary>0x0061CDB0: a one-byte nullsub that takes two points and two colors (cdecl, four arguments).</summary>
	void DrawDebugLine(ReadOnlySpan<float> from, ReadOnlySpan<float> to, uint color, uint secondColor);

	/// <summary>0x004F7C84: whether the frame is suspended (cdecl); 1 shows the track instead of skipping the draw.</summary>
	uint IsFrameSuspended();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void SetTextureList(uint list);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates the matrix around an axis (axis in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrix(uint axis, uint angle);

	/// <summary>0x00830C04: rotates the matrix around the depth axis (axis in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateDepthAxis(uint axis, uint angle);

	/// <summary>0x0082FA9C: opens a posed-model draw (no arguments).</summary>
	void BeginPosedDraw();

	/// <summary>0x0082FAAC: closes the posed-model draw (no arguments).</summary>
	void EndPosedDraw();

	/// <summary>0x0083046C: draws a model posed by a motion at a frame (cdecl, three arguments).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);
}

/// <summary>
/// The ex-doa track doors: task objects that play a door motion from the archive <c>fs_obj_ex_doa01.bml</c>, follow the motion's position with
/// a turn rate and a swing (time at +0xA4 and +0xA8, pose at +0xAC, yaw +0xB8, heading +0xBC, speed +0xC0, swing +0xC4, variant +0xC8), plus the
/// door switch's activation and release timer. The variants differ in the archive globals, the tuning table and the flags.
/// </summary>
public static class ExDoaTrackDoorObjects
{
	/// <summary>The vtable the base destructor stores.</summary>
	public const uint BaseVtable = 0x00B31F90;

	/// <summary>The vtable of the first variant (five tuning entries, archive <see cref="FirstArchiveGlobal"/>).</summary>
	public const uint FirstVariantVtable = 0x00B31FC4;

	/// <summary>The vtable of the second variant (three tuning entries with flags, archive <see cref="SecondArchiveGlobal"/>).</summary>
	public const uint SecondVariantVtable = 0x00B31FF8;

	/// <summary>The vtable of the third variant.</summary>
	public const uint ThirdVariantVtable = 0x00B3202C;

	/// <summary>The vtable of the fourth variant.</summary>
	public const uint FourthVariantVtable = 0x00B32060;

	/// <summary>The vtable of the fifth variant.</summary>
	public const uint FifthVariantVtable = 0x00B32094;

	/// <summary>The global holding the archive the loader (0x00653724) creates.</summary>
	public const uint LoadedArchiveGlobal = 0x00A8F704;

	/// <summary>The global the loader fills with the first node of the archive's model chain.</summary>
	public const uint ModelNodeGlobal = 0x00A8F700;

	/// <summary>The global the loader fills with the second node of the archive's model chain.</summary>
	public const uint ModelChildGlobal = 0x00A8F6FC;

	/// <summary>The texture list of the first variant.</summary>
	public const uint FirstTextureGlobal = 0x00A8F72C;

	/// <summary>The archive of the first variant.</summary>
	public const uint FirstArchiveGlobal = 0x00A8F730;

	/// <summary>The texture list of the second variant.</summary>
	public const uint SecondTextureGlobal = 0x00A8F724;

	/// <summary>The archive of the second variant.</summary>
	public const uint SecondArchiveGlobal = 0x00A8F728;

	/// <summary>The global holding the parent the factories pass to the constructors.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global the object base constructor copies to +4.</summary>
	public const uint ClassIdGlobal = 0x009C7AB0;

	/// <summary>The global that makes the second virtual do nothing when it equals 1.</summary>
	public const uint UpdateSuppressGlobal = 0x00A16380;

	/// <summary>The loader record the archive is constructed from (the first entry names <c>fs_obj_ex_doa01.bml</c>).</summary>
	public const uint ArchiveRecord = 0x009C7978;

	/// <summary>The tuning table of the first variant: five dwords per entry (motion index, time step, second time step, look-ahead, turn rate).</summary>
	public const uint FirstTuningTable = 0x009372A0;

	/// <summary>The tuning table of the second variant: six dwords per entry (the five of the first plus the flags).</summary>
	public const uint SecondTuningTable = 0x00937320;

	private const uint StateOffset = 0xAC;
	private const uint ReleaseTimerOffset = 0xB0;
	private const uint ReleaseStepOffset = 0xB8;
	private const uint FlagsOffset = 0xD0;
	private const uint PositionOffset = 0x38;
	private const uint ModelOffset = 0x98;
	private const uint ActionOffset = 0x9C;
	private const uint MotionOffset = 0xA0;
	private const uint TimeOffset = 0xA4;
	private const uint SecondTimeOffset = 0xA8;
	private const uint PoseOffset = 0xAC;
	private const uint TurnOffset = 0xB8;
	private const uint HeadingOffset = 0xBC;
	private const uint SpeedOffset = 0xC0;
	private const uint SwingOffset = 0xC4;
	private const uint VariantOffset = 0xC8;
	private const float ActivationRangeSquared = 10000.0f;
	private const float FloorProbeHeight = 10000.0f;
	private const uint FloorProbeKind = 0x16EF;
	private const uint DebugLineColor = 0xFFF0F0F0;
	private const double FullTurn = 65536.0;
	private const double UnsignedWrap = 4294967296.0;

	/// <summary>The double at 0x00937448: 2π with a truncated mantissa.</summary>
	private static readonly double Circle = BitConverter.UInt64BitsToDouble(0x401921FB00000000);

	/// <summary>
	/// The 0x006535F8 door switch activation (vtable slot 2): unless bit 0 of the flags at +0xD0 is set and a player is within 10000.0 squared units,
	/// sets the state at +0xAC to 3 and plays the door sound of the current area at the position +0x38.
	/// </summary>
	[Original(0x006535F8)]
	public static void BeginActivation(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0 && host.IsPlayerNear(instance, ActivationRangeSquared) != 0)
			return;
		memory.WriteUInt32(instance + StateOffset, 3);
		int area = unchecked((int)host.GetAreaId());
		uint sound = area < 0x13 ? 0x558u : area <= 0x14 ? 0x499u : area <= 0x16 ? 0x4B0u : 0x558u;
		host.PlaySound(sound, instance + PositionOffset, 0, 0);
	}

	/// <summary>
	/// The 0x006536E8 release timer (vtable slot 3): subtracts the step at +0xB8 from the timer at +0xB0 and stores it while it stays non-negative;
	/// otherwise clears the timer and the state at +0xAC and clears bit 3 of the first collider's flags.
	/// </summary>
	[Original(0x006536E8)]
	public static void StepReleaseTimer(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double remaining = (double)ReadFloat(memory, instance + ReleaseTimerOffset) - ReadFloat(memory, instance + ReleaseStepOffset);
		if (remaining >= 0.0)
		{
			WriteFloat(memory, instance + ReleaseTimerOffset, (float)remaining);
			return;
		}

		memory.WriteUInt32(instance + ReleaseTimerOffset, 0);
		memory.WriteUInt32(instance + StateOffset, 0);
		host.ClearColliderFlags(instance, 0, 8);
	}

	/// <summary>
	/// The 0x00653724 archive loader: allocates and constructs the archive of <see cref="ArchiveRecord"/>, stores it in <see cref="LoadedArchiveGlobal"/>
	/// and walks the first model's node chain (+0x2C, +0x30, +0x2C, +0x2C, +0x30) into <see cref="ModelNodeGlobal"/> and <see cref="ModelChildGlobal"/>.
	/// The original dereferences the archive even when the allocation failed.
	/// </summary>
	[Original(0x00653724)]
	public static void LoadArchive(INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.OperatorNew(0x440);
		if (archive != 0)
			host.ConstructArchive(archive, 1, ArchiveRecord);
		memory.WriteUInt32(LoadedArchiveGlobal, archive);
		uint model = host.GetArchiveModel(memory.ReadUInt32(LoadedArchiveGlobal), 0);
		uint first = memory.ReadUInt32(model + 0x2C);
		uint second = memory.ReadUInt32(first + 0x30);
		uint third = memory.ReadUInt32(second + 0x2C);
		uint node = memory.ReadUInt32(third + 0x2C);
		uint child = memory.ReadUInt32(node + 0x30);
		memory.WriteUInt32(ModelNodeGlobal, node);
		memory.WriteUInt32(ModelChildGlobal, child);
	}

	/// <summary>The 0x00653ACC release of the first variant's texture list and archive (the globals are cleared only when they were set).</summary>
	[Original(0x00653ACC)]
	public static void ReleaseFirstVariantResources(INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ReleaseResources(FirstTextureGlobal, FirstArchiveGlobal, memory, host);
	}

	/// <summary>The 0x006541E4 release of the second variant's texture list and archive (the globals are cleared only when they were set).</summary>
	[Original(0x006541E4)]
	public static void ReleaseSecondVariantResources(INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ReleaseResources(SecondTextureGlobal, SecondArchiveGlobal, memory, host);
	}

	private static void ReleaseResources(uint textureGlobal, uint archiveGlobal, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		uint list = memory.ReadUInt32(textureGlobal);
		if (list != 0)
		{
			host.ReleaseTextureList(list);
			host.FreeTextureList(memory.ReadUInt32(textureGlobal));
			memory.WriteUInt32(textureGlobal, 0);
		}

		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(archiveGlobal, 0);
		}
	}

	/// <summary>The 0x006537DC deleting destructor of the base (thiscall, ret 4): runs <see cref="DestroyBase"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x006537DC)]
	public static void DeletingDestroyBase(uint instance, int flags, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyBase(address, memory, host), host);
	}

	/// <summary>The 0x00653874 destructor of the base: stores the base vtable and runs the field entity destructor (0x007BA1F0).</summary>
	[Original(0x00653874)]
	public static void DestroyBase(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>The 0x00653800 deleting destructor of the first variant (thiscall, ret 4).</summary>
	[Original(0x00653800)]
	public static void DeletingDestroyFirstVariant(uint instance, int flags, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyFirstVariant(address, memory, host), host);
	}

	/// <summary>The 0x00653824 destructor of the first variant: stores its vtable, then runs <see cref="DestroyBase"/>.</summary>
	[Original(0x00653824)]
	public static void DestroyFirstVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host) =>
		DestroyVariant(instance, FirstVariantVtable, memory, host);

	/// <summary>The 0x006538C4 deleting destructor of the second variant (thiscall, ret 4).</summary>
	[Original(0x006538C4)]
	public static void DeletingDestroySecondVariant(uint instance, int flags, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroySecondVariant(address, memory, host), host);
	}

	/// <summary>The 0x006538E8 destructor of the second variant: stores its vtable, then runs <see cref="DestroyBase"/>.</summary>
	[Original(0x006538E8)]
	public static void DestroySecondVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host) =>
		DestroyVariant(instance, SecondVariantVtable, memory, host);

	/// <summary>The 0x00653938 deleting destructor of the third variant (thiscall, ret 4).</summary>
	[Original(0x00653938)]
	public static void DeletingDestroyThirdVariant(uint instance, int flags, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyThirdVariant(address, memory, host), host);
	}

	/// <summary>The 0x0065395C destructor of the third variant: stores its vtable, then runs <see cref="DestroyBase"/>.</summary>
	[Original(0x0065395C)]
	public static void DestroyThirdVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host) =>
		DestroyVariant(instance, ThirdVariantVtable, memory, host);

	/// <summary>The 0x006539AC deleting destructor of the fourth variant (thiscall, ret 4).</summary>
	[Original(0x006539AC)]
	public static void DeletingDestroyFourthVariant(uint instance, int flags, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyFourthVariant(address, memory, host), host);
	}

	/// <summary>The 0x006539D0 destructor of the fourth variant: stores its vtable, then runs <see cref="DestroyBase"/>.</summary>
	[Original(0x006539D0)]
	public static void DestroyFourthVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host) =>
		DestroyVariant(instance, FourthVariantVtable, memory, host);

	/// <summary>The 0x00653A20 deleting destructor of the fifth variant (thiscall, ret 4).</summary>
	[Original(0x00653A20)]
	public static void DeletingDestroyFifthVariant(uint instance, int flags, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyFifthVariant(address, memory, host), host);
	}

	/// <summary>The 0x00653A44 destructor of the fifth variant: stores its vtable, then runs <see cref="DestroyBase"/>.</summary>
	[Original(0x00653A44)]
	public static void DestroyFifthVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host) =>
		DestroyVariant(instance, FifthVariantVtable, memory, host);

	private static void DestroyVariant(uint instance, uint vtable, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		DestroyBase(instance, memory, host);
	}

	/// <summary>The 0x00653A94 vtable slot 1: calls the object's vtable slot at +0x2C (the step) with no arguments.</summary>
	[Original(0x00653A94)]
	public static void RunStepSlot(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x2C), []);
	}

	/// <summary>
	/// The 0x00653A9C vtable slot 2: unless <see cref="UpdateSuppressGlobal"/> equals 1, calls the vtable slot at +0x24 with the two floats at +0x90
	/// and +0x94 and, when it returns non-zero, the slot at +0x30.
	/// </summary>
	[Original(0x00653A9C)]
	public static void UpdateWhenInRange(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(UpdateSuppressGlobal) == 1)
			return;
		uint[] arguments = [memory.ReadUInt32(instance + 0x90), memory.ReadUInt32(instance + 0x94)];
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), arguments) != 0)
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x30), []);
	}

	/// <summary>The 0x00653B10 factory of the first variant (cdecl, one argument): allocates 0xCC bytes and constructs it under <see cref="ParentGlobal"/>; returns zero when the allocation failed.</summary>
	[Original(0x00653B10)]
	public static uint CreateFirstVariant(uint setData, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xCC);
		if (instance == 0)
			return 0;
		ConstructFirstVariant(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>The 0x00654228 factory of the second variant (cdecl, one argument): allocates 0xCC bytes and constructs it under <see cref="ParentGlobal"/>; returns zero when the allocation failed.</summary>
	[Original(0x00654228)]
	public static uint CreateSecondVariant(uint setData, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xCC);
		if (instance == 0)
			return 0;
		ConstructSecondVariant(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00653B8C constructor of the first variant (thiscall, ret 8): runs the base constructor, stores the vtable, takes the model and the
	/// motion 5 of <see cref="FirstArchiveGlobal"/>, clamps the variant at +0x84 into +0xC8 (0 to 4), takes that entry's motion, clears the times and poses it.
	/// </summary>
	[Original(0x00653B8C)]
	public static uint ConstructFirstVariant(uint instance, uint parent, uint setData, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ConstructBase(instance, parent, setData, memory, host);
		memory.WriteUInt32(instance, FirstVariantVtable);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(FirstArchiveGlobal), 0));
		memory.WriteUInt32(instance + ActionOffset, host.GetArchiveMotion(memory.ReadUInt32(FirstArchiveGlobal), 5));
		int variant = ClampVariant(unchecked((int)memory.ReadUInt32(instance + 0x84)), 4);
		memory.WriteUInt32(instance + VariantOffset, unchecked((uint)variant));
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(FirstArchiveGlobal), memory.ReadUInt32(FirstTuningTable + unchecked((uint)variant) * 20));
		memory.WriteUInt32(instance + TimeOffset, 0);
		memory.WriteUInt32(instance + MotionOffset, motion);
		memory.WriteUInt32(instance + SecondTimeOffset, 0);
		host.PoseFirstVariant(instance);
		return instance;
	}

	/// <summary>
	/// The 0x006542A4 constructor of the second variant (thiscall, ret 8): runs the base constructor, stores the vtable, takes the model and the
	/// motion 0 of <see cref="SecondArchiveGlobal"/>, clamps the variant at +0x84 into +0xC8 (0 to 2), takes that entry's motion, clears the times and poses it.
	/// </summary>
	[Original(0x006542A4)]
	public static uint ConstructSecondVariant(uint instance, uint parent, uint setData, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ConstructBase(instance, parent, setData, memory, host);
		memory.WriteUInt32(instance, SecondVariantVtable);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(SecondArchiveGlobal), 0));
		memory.WriteUInt32(instance + ActionOffset, host.GetArchiveMotion(memory.ReadUInt32(SecondArchiveGlobal), 0));
		int variant = ClampVariant(unchecked((int)memory.ReadUInt32(instance + 0x84)), 2);
		memory.WriteUInt32(instance + VariantOffset, unchecked((uint)variant));
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(SecondArchiveGlobal), memory.ReadUInt32(SecondTuningTable + unchecked((uint)variant) * 24));
		memory.WriteUInt32(instance + TimeOffset, 0);
		memory.WriteUInt32(instance + MotionOffset, motion);
		memory.WriteUInt32(instance + SecondTimeOffset, 0);
		host.PoseSecondVariant(instance);
		return instance;
	}

	private static int ClampVariant(int variant, int maximum)
	{
		if (variant >= maximum)
			variant = maximum;
		if (variant <= 0)
			variant = 0;
		return variant;
	}

	/// <summary>
	/// The 0x00653C74 base constructor (thiscall, ret 8): runs the field entity constructor under <paramref name="parent"/>, stores the base vtable and
	/// the class id, applies the set data through the vtable slot 5 and sets the trigger size at +0x90 (500.0) and +0x94 (150.0).
	/// </summary>
	[Original(0x00653C74)]
	public static void ConstructBase(uint instance, uint parent, uint setData, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldEntity(instance, parent);
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassIdGlobal));
		host.ApplySetData(instance, setData);
		memory.WriteUInt32(instance + 0x90, 0x43FA0000);
		memory.WriteUInt32(instance + 0x94, 0x43160000);
	}

	/// <summary>
	/// The 0x00653CF8 step of the first variant (vtable slot 11): advances the time at +0xA4 by the tuning step and follows the track, resetting
	/// the time when the track ended; advances the second time at +0xA8 and resets it when it passes the length of the motion at +0x9C.
	/// </summary>
	[Original(0x00653CF8)]
	public static void StepFirstVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint entry = FirstTuningTable + unchecked(memory.ReadUInt32(instance + VariantOffset) * 20);
		WriteFloat(memory, instance + TimeOffset, (float)((double)ReadFloat(memory, instance + TimeOffset) + ReadFloat(memory, entry + 4)));
		if (!FollowFirstVariantTrack(instance, memory, host))
			memory.WriteUInt32(instance + TimeOffset, 0);
		AdvanceSecondTime(instance, FirstTuningTable + unchecked(memory.ReadUInt32(instance + VariantOffset) * 20), memory);
	}

	/// <summary>
	/// The 0x00654390 step of the second variant (vtable slot 11): like <see cref="StepFirstVariant"/> with the six-dword tuning entries of
	/// <see cref="SecondTuningTable"/>.
	/// </summary>
	[Original(0x00654390)]
	public static void StepSecondVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint entry = SecondTuningTable + unchecked(memory.ReadUInt32(instance + VariantOffset) * 24);
		WriteFloat(memory, instance + TimeOffset, (float)((double)ReadFloat(memory, instance + TimeOffset) + ReadFloat(memory, entry + 4)));
		if (!FollowSecondVariantTrack(instance, memory, host))
			memory.WriteUInt32(instance + TimeOffset, 0);
		AdvanceSecondTime(instance, SecondTuningTable + unchecked(memory.ReadUInt32(instance + VariantOffset) * 24), memory);
	}

	private static void AdvanceSecondTime(uint instance, uint entry, INativeMemory memory)
	{
		double advanced = (double)ReadFloat(memory, instance + SecondTimeOffset) + ReadFloat(memory, entry + 8);
		WriteFloat(memory, instance + SecondTimeOffset, (float)advanced);
		int last = unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + ActionOffset) + 4) - 1);
		double limit = (double)last + (last < 0 ? (float)UnsignedWrap : 0.0f);
		if (!(limit >= advanced))
			memory.WriteUInt32(instance + SecondTimeOffset, 0);
	}

	/// <summary>
	/// The 0x00653FC4 motion sampler (thiscall, ret 0x10): clamps the time to the motion's length minus one (the unsigned count at +4), selects it,
	/// samples the posed model into <paramref name="position"/> and returns false when the time was clamped (a NaN time clamps too).
	/// </summary>
	[Original(0x00653FC4)]
	public static bool SampleMotion(uint model, uint motion, float time, Span<float> position, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int last = unchecked((int)memory.ReadUInt32(motion + 4) - 1);
		double limit = (double)last + (last < 0 ? (float)UnsignedWrap : 0.0f);
		bool inside = true;
		if (!(limit >= time))
		{
			time = (float)limit;
			inside = false;
		}

		host.SetMotionTime(time);
		host.SampleModel(model, position);
		return inside;
	}

	/// <summary>
	/// The 0x00653D80 track follower of the first variant (thiscall): samples the pose at the time (stored at +0xAC) and at the time plus the
	/// look-ahead, turns the heading (+0xBC) toward the elevation of the movement and the yaw (+0xB8) toward its direction, and steers the speed
	/// (+0xC0) and swing (+0xC4) by the yaw difference. Returns whether the look-ahead sample was inside the motion.
	/// </summary>
	[Original(0x00653D80)]
	public static bool FollowFirstVariantTrack(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint entry = FirstTuningTable + unchecked(memory.ReadUInt32(instance + VariantOffset) * 20);
		uint model = memory.ReadUInt32(instance + ModelOffset);
		uint motion = memory.ReadUInt32(instance + MotionOffset);
		float time = ReadFloat(memory, instance + TimeOffset);
		Span<float> current = stackalloc float[3];
		Span<float> later = stackalloc float[3];
		SampleMotion(model, motion, time, current, memory, host);
		StorePose(instance, current, memory);
		float lookAhead = (float)((double)time + ReadFloat(memory, entry + 0xC));
		bool inside = SampleMotion(model, motion, lookAhead, later, memory, host);
		Span<float> direction = stackalloc float[3];
		later.CopyTo(direction);
		host.SubtractVector(direction, current);
		host.DirectionToAngles(direction, out int angleX, out _);
		int rate = unchecked((int)memory.ReadUInt32(entry + 0x10));
		memory.WriteUInt32(instance + HeadingOffset, host.TurnToward(memory.ReadUInt32(instance + HeadingOffset), angleX, rate));
		uint oldTurn = memory.ReadUInt32(instance + TurnOffset);
		int yaw = FloatingPointMath.TruncateToInt32(Math.Atan2((double)later[0] - current[0], (double)later[2] - current[2]) * FullTurn / Circle);
		memory.WriteUInt32(instance + TurnOffset, host.TurnToward(oldTurn, yaw, unchecked((int)memory.ReadUInt32(entry + 0x10))));
		int difference = host.AngleDifference(unchecked((int)oldTurn), yaw);
		SteerSpeed(instance, difference, memory);
		return inside;
	}

	/// <summary>
	/// The 0x00654420 track follower of the second variant (thiscall): like <see cref="FollowFirstVariantTrack"/> with the flags of the tuning entry
	/// (bit 0 enables it, bit 1 keeps the yaw, bit 2 skips the steering) and, while the word at +0x1E is non-zero, snapping the height at +0x3C to
	/// the collision record found under the pose plus the position at +0x38. Returns true without doing anything when bit 0 is clear.
	/// </summary>
	[Original(0x00654420)]
	public static bool FollowSecondVariantTrack(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint entry = SecondTuningTable + unchecked(memory.ReadUInt32(instance + VariantOffset) * 24);
		if ((memory.ReadUInt32(entry + 0x14) & 1) == 0)
			return true;
		uint model = memory.ReadUInt32(instance + ModelOffset);
		uint motion = memory.ReadUInt32(instance + MotionOffset);
		float time = ReadFloat(memory, instance + TimeOffset);
		Span<float> current = stackalloc float[3];
		Span<float> later = stackalloc float[3];
		SampleMotion(model, motion, time, current, memory, host);
		StorePose(instance, current, memory);
		float lookAhead = (float)((double)ReadFloat(memory, entry + 0xC) + ReadFloat(memory, instance + TimeOffset));
		bool inside = SampleMotion(model, motion, lookAhead, later, memory, host);
		if (unchecked((short)memory.ReadUInt16(instance + 0x1E)) != 0)
		{
			Span<float> probe =
			[
				ReadFloat(memory, instance + PoseOffset),
				ReadFloat(memory, instance + PoseOffset + 4),
				ReadFloat(memory, instance + PoseOffset + 8),
			];
			host.AddVector(probe, instance + PositionOffset);
			probe[1] = (float)((double)FloorProbeHeight + probe[1]);
			uint floor = host.FindFloorRecord(probe, FloorProbeKind);
			if (floor != 0)
				memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(memory.ReadUInt32(floor + 4) + 4));
		}

		Span<float> direction = stackalloc float[3];
		later.CopyTo(direction);
		host.SubtractVector(direction, current);
		host.DirectionToAngles(direction, out int angleX, out _);
		int rate = unchecked((int)memory.ReadUInt32(entry + 0x10));
		memory.WriteUInt32(instance + HeadingOffset, host.TurnToward(memory.ReadUInt32(instance + HeadingOffset), angleX, rate));
		uint oldTurn = memory.ReadUInt32(instance + TurnOffset);
		int yaw = FloatingPointMath.TruncateToInt32(Math.Atan2((double)later[0] - current[0], (double)later[2] - current[2]) * FullTurn / Circle);
		if ((memory.ReadUInt32(entry + 0x14) & 2) == 0)
			memory.WriteUInt32(instance + TurnOffset, host.TurnToward(oldTurn, yaw, unchecked((int)memory.ReadUInt32(entry + 0x10))));
		if ((memory.ReadUInt32(entry + 0x14) & 4) == 0)
			SteerSpeed(instance, host.AngleDifference(unchecked((int)oldTurn), yaw), memory);
		return inside;
	}

	private static void StorePose(uint instance, ReadOnlySpan<float> pose, INativeMemory memory)
	{
		for (uint k = 0; k < 3; k++)
			WriteFloat(memory, instance + PoseOffset + 4 * k, pose[(int)k]);
	}

	private static void SteerSpeed(uint instance, int difference, INativeMemory memory)
	{
		int swing = unchecked((int)memory.ReadUInt32(instance + SwingOffset));
		int speed = unchecked((int)memory.ReadUInt32(instance + SpeedOffset));
		if (difference > 0x30)
		{
			if (swing >= 0)
				swing = 0;
			swing = unchecked(swing - 0x40);
			if (swing <= -0x200)
				swing = -0x200;
			memory.WriteUInt32(instance + SwingOffset, unchecked((uint)swing));
			speed = unchecked(speed + swing);
			memory.WriteUInt32(instance + SpeedOffset, speed < -0x2000 ? 0xFFFFE000 : unchecked((uint)speed));
		}
		else if (difference < -0x30)
		{
			if (swing <= 0)
				swing = 0;
			swing = unchecked(swing + 0x40);
			if (swing >= 0x200)
				swing = 0x200;
			memory.WriteUInt32(instance + SwingOffset, unchecked((uint)swing));
			speed = unchecked(speed + swing);
			memory.WriteUInt32(instance + SpeedOffset, speed > 0x2000 ? 0x2000u : unchecked((uint)speed));
		}
		else
		{
			memory.WriteUInt32(instance + SwingOffset, 0);
			if (speed > 0x100)
				speed = unchecked(speed - 0x100);
			else if (speed < -0x100)
				speed = unchecked(speed + 0x100);
			else
				speed = 0;
			memory.WriteUInt32(instance + SpeedOffset, unchecked((uint)speed));
		}
	}

	/// <summary>
	/// The 0x00654028 draw of the first variant (vtable slot 12): while the frame is suspended and <see cref="UpdateSuppressGlobal"/> is zero, draws
	/// the motion's path as debug lines of one-frame steps; then draws the posed model under the matrices of the position (+0x38), yaw (+0x60),
	/// pose (+0xAC), turn (+0xB8) and speed (+0xC0).
	/// </summary>
	[Original(0x00654028)]
	public static void DrawFirstVariant(uint instance, INativeMemory memory, IExDoaTrackDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsFrameSuspended() == 1 && memory.ReadUInt32(UpdateSuppressGlobal) == 0)
		{
			uint model = memory.ReadUInt32(instance + ModelOffset);
			uint motion = memory.ReadUInt32(instance + MotionOffset);
			float time = 0.0f;
			bool inside;
			Span<float> from = stackalloc float[3];
			Span<float> to = stackalloc float[3];
			do
			{
				double limit = MotionLimit(memory.ReadUInt32(motion + 4));
				host.SetMotionTime(limit >= time ? time : (float)limit);
				host.SampleModel(model, from);
				double next = (double)time + 1.0f;
				time = (float)next;
				limit = MotionLimit(memory.ReadUInt32(motion + 4));
				inside = limit >= next;
				host.SetMotionTime(inside ? (float)next : (float)limit);
				host.SampleModel(model, to);
				host.PushMatrix();
				host.Translate(instance + PositionOffset);
				host.RotateMatrix(0, memory.ReadUInt32(instance + 0x60));
				host.DrawDebugLine(from, to, DebugLineColor, DebugLineColor);
				host.PopMatrix();
			}
			while (inside);
		}

		host.SetTextureList(memory.ReadUInt32(FirstTextureGlobal));
		host.PushMatrix();
		host.Translate(instance + PositionOffset);
		host.RotateMatrix(0, memory.ReadUInt32(instance + 0x60));
		host.Translate(instance + PoseOffset);
		host.RotateMatrix(0, memory.ReadUInt32(instance + TurnOffset));
		host.RotateDepthAxis(0, memory.ReadUInt32(instance + SpeedOffset));
		host.BeginPosedDraw();
		host.DrawPosedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + ActionOffset), memory.ReadUInt32(instance + SecondTimeOffset));
		host.EndPosedDraw();
		host.PopMatrix();
	}

	private static double MotionLimit(uint count)
	{
		int last = unchecked((int)count - 1);
		return (double)last + (last < 0 ? (float)UnsignedWrap : 0.0f);
	}

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
