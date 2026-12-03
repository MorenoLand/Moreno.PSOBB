using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the jungle shrimp and seabed dolphin objects: archive loading, the animation sampling, the model drawing services and the field entity services.</summary>
public interface IEbiDolphinSwimHost : INativeObjectHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateBlock(int size);

	/// <summary>0x005B7A84: loads the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive object.</param>
	/// <param name="mode">The load mode.</param>
	/// <param name="record">The file record.</param>
	void LoadArchive(uint archive, int mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name string.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	/// <param name="archive">The archive, which may be zero.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x00608470: inserts a chunk model entry in the motion test table (cdecl, six arguments, the last a pointer to the 14-byte record the caller built).</summary>
	/// <param name="kind">The first argument.</param>
	/// <param name="model">The model.</param>
	/// <param name="textures">The texture list.</param>
	/// <param name="width">The first float argument, as bits.</param>
	/// <param name="height">The second float argument, as bits.</param>
	/// <param name="record">The record bytes.</param>
	void InsertMotionEntry(int kind, uint model, uint textures, uint width, uint height, ReadOnlySpan<byte> record);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x008304C8: selects the sample time of a motion (thiscall on the motion, one float argument, ret 4).</summary>
	/// <param name="motion">The motion record.</param>
	/// <param name="time">The time.</param>
	void SetSampleTime(uint motion, float time);

	/// <summary>0x0082FACC: samples the animation object's position into <paramref name="position"/> (thiscall, <c>edx</c> = position, three pointers to stack records, ret 12).</summary>
	/// <param name="animation">The animation object.</param>
	/// <param name="position">The sampled position.</param>
	void SampleAnimationPosition(uint animation, Span<float> position);

	/// <summary>0x00653FC4: samples the next swim target of the animation into <paramref name="target"/> (thiscall on the object, four arguments, ret 0x10); returns the callee's <c>eax</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="animation">The animation object.</param>
	/// <param name="record">The motion record.</param>
	/// <param name="parameter">The swim table dword.</param>
	/// <param name="target">The sampled target.</param>
	/// <returns>The result.</returns>
	uint SampleSwimTarget(uint instance, uint animation, uint record, uint parameter, Span<float> target);

	/// <summary>0x0082F9C4: subtracts <paramref name="subtrahend"/> (<c>edx</c>) from <paramref name="vector"/> (<c>ecx</c>), components in place.</summary>
	/// <param name="vector">The vector.</param>
	/// <param name="subtrahend">The vector to subtract.</param>
	void SubtractVector(Span<float> vector, ReadOnlySpan<float> subtrahend);

	/// <summary>0x007A8D98: converts the direction to X and Z angles stored at <paramref name="angles"/> (cdecl, three arguments; the third is a stack scratch pointer).</summary>
	/// <param name="direction">The direction.</param>
	/// <param name="angles">The address the angles are stored at.</param>
	void DirectionToAngles(ReadOnlySpan<float> direction, uint angles);

	/// <summary>0x0082DCBC: looks up the first trigonometric value of a 16-bit angle (<c>ecx</c> = angle); returns it in st(0).</summary>
	/// <param name="angle">The angle.</param>
	/// <returns>The value.</returns>
	float Sine(uint angle);

	/// <summary>0x00835068: starts a model draw (no arguments).</summary>
	void BeginModelDraw();

	/// <summary>0x00835078: ends a model draw (no arguments).</summary>
	void EndModelDraw();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="list">The texture list.</param>
	void BindTextureList(uint list);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix.</param>
	/// <param name="angle">The angle.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00835090: draws a model node tree (root in <c>ecx</c>).</summary>
	/// <param name="root">The root.</param>
	void DrawTree(uint root);

	/// <summary>0x00835574: draws a model node tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	/// <param name="root">The root.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame, as float bits.</param>
	void DrawPosedTree(uint root, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void RenderStateOff();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RenderStateOn();

	/// <summary>0x0082D710: sets the four-float render color from the 16-byte record the caller built (cdecl, one pointer).</summary>
	/// <param name="color">The record bytes.</param>
	void SetColor(ReadOnlySpan<byte> color);

	/// <summary>0x0081A588: sets the node parameter <paramref name="value"/> of every node of kind 3 under the node table at <paramref name="table"/> (cdecl, two arguments).</summary>
	/// <param name="table">The node table address.</param>
	/// <param name="value">The 16-bit value, zero extended.</param>
	void SetNodeParameter(uint table, uint value);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x008056B0: queues a marker at a position (cdecl, five arguments; the last two are zero).</summary>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="color">The color.</param>
	/// <param name="angle">The 16-bit angle, zero extended.</param>
	void QueueMarker(uint position, uint color, uint angle);

	/// <summary>0x007B52C4: sets <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x008144B0: plays a positional sound (cdecl, five arguments: sound, source, position, two zeros).</summary>
	/// <param name="sound">The sound.</param>
	/// <param name="source">The source object.</param>
	/// <param name="position">The address of the position vector.</param>
	void PlaySound(uint sound, uint source, uint position);

	/// <summary>0x0068D5A8: the player character in slot <paramref name="slot"/> (cdecl); zero when the slot is empty.</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The player, or zero.</returns>
	uint GetPlayer(int slot);

	/// <summary>0x00836208: the distance between two position vectors, returned in st(0) (cdecl, two pointers).</summary>
	/// <param name="first">The address of the first vector.</param>
	/// <param name="second">The address of the second vector.</param>
	/// <returns>The distance.</returns>
	float Distance(uint first, uint second);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> (cdecl; the low byte of the result is used).</summary>
	/// <param name="flag">The flag.</param>
	/// <returns>The result.</returns>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x004D31F4: requests mode <paramref name="mode"/> of the global mode table (cdecl, one argument); returns zero while a request is pending.</summary>
	/// <param name="mode">The mode.</param>
	/// <returns>Nonzero when the mode was entered.</returns>
	uint RequestMode(uint mode);

	/// <summary>0x004D3250: leaves the requested mode (cdecl, no arguments).</summary>
	void LeaveRequestedMode();

	/// <summary>0x004D33C0: stores two 3-float vectors in the current mode's record (cdecl, two pointers).</summary>
	/// <param name="first">The first vector.</param>
	/// <param name="second">The second vector.</param>
	void SetModeVectors(ReadOnlySpan<float> first, ReadOnlySpan<float> second);

	/// <summary>0x0078EA2C: the squared distance between two position records, returned in st(0) (cdecl, two pointers).</summary>
	/// <param name="first">The address of the first record.</param>
	/// <param name="second">The address of the second record.</param>
	/// <returns>The squared distance.</returns>
	float DistanceSquared(uint first, uint second);

	/// <summary>0x0082F09C: projects the vector at <paramref name="position"/> (<c>edx</c>) to the screen with <c>ecx</c> 0 and returns the float it stores at its pointer argument (ret 4).</summary>
	/// <param name="position">The address of the position vector.</param>
	/// <returns>The projected value.</returns>
	float ProjectToScreen(uint position);

	/// <summary>A virtual call through the object's vtable (thiscall, two float arguments); returns <c>eax</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="function">The function address.</param>
	/// <param name="first">The first argument, as float bits.</param>
	/// <param name="second">The second argument, as float bits.</param>
	/// <returns>The result.</returns>
	uint CallVirtual(uint instance, uint function, uint first, uint second);

	/// <summary>A call of a dispatch table entry outside the ported set (thiscall, no arguments), such as the do-nothing function 0x0061CDB0.</summary>
	/// <param name="function">The function address.</param>
	/// <param name="instance">The object.</param>
	void CallSlotFunction(uint function, uint instance);
}

/// <summary>
/// The jungle shrimp and seabed dolphin objects: the archive loaders, the shrimp's swim yaw samplers (animation at +0x98, motion record at +0xA0),
/// and the dolphin (vtable <c>0x00B32168</c>, state at +0xAC) with its frame steppers, draws, state machine and update.
/// </summary>
public static class EbiDolphinSwimObjects
{
	/// <summary>The vtable of the dolphin.</summary>
	public const uint DolphinVtable = 0x00B32168;

	/// <summary>The shrimp's model archive.</summary>
	public const uint EbiArchiveGlobal = 0x00A8F728;

	/// <summary>The shrimp's texture list.</summary>
	public const uint EbiTexturesGlobal = 0x00A8F724;

	/// <summary>The dolphin's model archive.</summary>
	public const uint DolphinArchiveGlobal = 0x00A8F730;

	/// <summary>The dolphin's texture list.</summary>
	public const uint DolphinTexturesGlobal = 0x00A8F72C;

	/// <summary>The file record the shrimp archive loads from.</summary>
	public const uint EbiArchiveRecord = 0x009C7A18;

	/// <summary>The name string of the shrimp's texture archive.</summary>
	public const uint EbiTextureName = 0x009378E0;

	/// <summary>The file record the dolphin archive loads from.</summary>
	public const uint DolphinArchiveRecord = 0x009C79EC;

	/// <summary>The name string of the dolphin's texture archive.</summary>
	public const uint DolphinTextureName = 0x009378C8;

	/// <summary>The first dword of the record the dolphin loader builds.</summary>
	public const uint DolphinRecordGlobal = 0x0093727C;

	/// <summary>The three words that follow it.</summary>
	public const uint DolphinRecordWords = 0x00937280;

	/// <summary>The flag that, when non-zero, makes the dolphin update and draw as if its state were 0 and restore it afterwards.</summary>
	public const uint ForcedIdleGlobal = 0x00A8F744;

	/// <summary>The model tree the dolphin draws plain (and posed by the first motion).</summary>
	public const uint PlainTreeGlobal = 0x00A8F74C;

	/// <summary>The model tree the dolphin draws posed by the swim motion.</summary>
	public const uint SwimTreeGlobal = 0x00A8F750;

	/// <summary>The colored model whose node table (+4) takes the color index.</summary>
	public const uint ColoredModelGlobal = 0x00A8F754;

	/// <summary>The first tagged tree.</summary>
	public const uint FirstTaggedTreeGlobal = 0x00A8F758;

	/// <summary>The second tagged tree.</summary>
	public const uint SecondTaggedTreeGlobal = 0x00A8F75C;

	/// <summary>The motion stepped by the first frame at +0xB4 (its +4 holds the length).</summary>
	public const uint FirstMotionGlobal = 0x00A8F760;

	/// <summary>The swim motion stepped by the second frame at +0xB8 (its +4 holds the length).</summary>
	public const uint SwimMotionGlobal = 0x00A8F764;

	/// <summary>The dolphin's texture list.</summary>
	public const uint DolphinDrawTexturesGlobal = 0x00A8F768;

	/// <summary>The dispatch table of the frame steppers, indexed by the state at +0xAC.</summary>
	public const uint StepTable = 0x009C7AC0;

	/// <summary>The dispatch table of the draws, indexed by the state at +0xAC.</summary>
	public const uint DrawTable = 0x009C7AD8;

	/// <summary>The table of color rows (16 bytes each; the first three dwords are used).</summary>
	public const uint ColorTable = 0x009C7B04;

	/// <summary>The render flags word the draws set bit 0x10 of.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The word the draws save the render flags in.</summary>
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The local player slot's id the players are matched against.</summary>
	public const uint LocalPlayerGlobal = 0x00AAFCA0;

	/// <summary>The camera object whose +0x178 is the position the dolphin's visibility is measured from.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The signed word added to <see cref="ScreenBiasGlobal"/> for the screen test.</summary>
	public const uint ScreenWidthGlobal = 0x00A48A4C;

	/// <summary>The signed word added to <see cref="ScreenWidthGlobal"/> for the screen test.</summary>
	public const uint ScreenBiasGlobal = 0x009ACB68;

	private const uint PositionOffset = 0x38;
	private const uint AngleOffset = 0x60;
	private const uint AnimationOffset = 0x98;
	private const uint RecordOffset = 0xA0;
	private const uint StateOffset = 0xAC;
	private const uint FirstFrameOffset = 0xB4;
	private const uint SecondFrameOffset = 0xB8;
	private const uint ModeOffset = 0xBC;
	private const uint CounterOffset = 0xC0;
	private const uint AlphaOffset = 0xC4;
	private const uint PhaseOffset = 0xC8;
	private const uint ColorIndexOffset = 0xD0;
	private const uint SwitchFlagOffset = 0xCC;

	/// <summary>
	/// The <c>0x00656460</c> shrimp swim sampler (thiscall): clears +0xB8..+0xC4, clamps the sample time to the motion length, samples the animation position into +0xAC..+0xB4,
	/// samples the swim target for the table row at +0xC8 (24-byte rows at 0x0093732C), has the direction converted to angles at +0xBC and stores the truncated yaw towards the target at +0xB8. Returns the target sampler's <c>eax</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The target sampler's result.</returns>
	[Original(0x00656460)]
	public static uint SampleSwimYaw(uint instance, INativeMemory memory, IEbiDolphinSwimHost host) =>
		SampleYaw(instance, memory, host, 0x00937550, 0x00937380, 0x0093732C, 24, 0x00937390, 0x00937388);

	/// <summary>The <c>0x00656644</c> shrimp swim sampler (thiscall): the same as <see cref="SampleSwimYaw"/> with its own limit, adjustment table, 20-byte rows at 0x009372AC and scale constants.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The target sampler's result.</returns>
	[Original(0x00656644)]
	public static uint SampleSwimYawCompact(uint instance, INativeMemory memory, IEbiDolphinSwimHost host) =>
		SampleYaw(instance, memory, host, 0x0093754C, 0x00937368, 0x009372AC, 20, 0x00937378, 0x00937370);

	private static uint SampleYaw(uint instance, INativeMemory memory, IEbiDolphinSwimHost host, uint limitGlobal, uint adjustTable, uint rowTable, uint rowSize,
		uint scaleGlobal, uint divisorGlobal)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint animation = memory.ReadUInt32(instance + AnimationOffset);
		uint record = memory.ReadUInt32(instance + RecordOffset);
		memory.WriteUInt32(instance + SecondFrameOffset, 0);
		memory.WriteUInt32(instance + ModeOffset, 0);
		memory.WriteUInt32(instance + CounterOffset, 0);
		memory.WriteUInt32(instance + AlphaOffset, 0);
		double limit = ReadFloat(memory, limitGlobal);
		double bound = LastIndexValue(memory, record, adjustTable);
		double time = bound >= limit ? limit : bound;
		host.SetSampleTime(record, (float)time);
		Span<float> first = stackalloc float[3];
		host.SampleAnimationPosition(animation, first);
		WriteFloat(memory, instance + StateOffset, first[0]);
		WriteFloat(memory, instance + 0xB0, first[1]);
		WriteFloat(memory, instance + FirstFrameOffset, first[2]);
		uint row = memory.ReadUInt32(rowTable + unchecked(rowSize * memory.ReadUInt32(instance + 0xC8)));
		Span<float> target = stackalloc float[3];
		uint result = host.SampleSwimTarget(instance, memory.ReadUInt32(instance + AnimationOffset), memory.ReadUInt32(instance + RecordOffset), row, target);
		Span<float> direction = stackalloc float[3];
		target.CopyTo(direction);
		host.SubtractVector(direction, first);
		host.DirectionToAngles(direction, instance + ModeOffset);
		double deltaX = (double)target[0] - first[0];
		double deltaZ = (double)target[2] - first[2];
		double yaw = Math.Atan2(deltaX, deltaZ) * ReadDouble(memory, scaleGlobal) / ReadDouble(memory, divisorGlobal);
		memory.WriteUInt32(instance + SecondFrameOffset, unchecked((uint)Truncate(yaw)));
		return result;
	}

	/// <summary>The shrimp archive loader <c>0x006565A8</c>: allocates 0x440 bytes, loads the archive from <see cref="EbiArchiveRecord"/> (mode 5) when the allocation worked, stores it and loads the texture archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006565A8)]
	public static void LoadEbiArchive(INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateBlock(0x440);
		if (archive != 0)
		{
			host.LoadArchive(archive, 5, EbiArchiveRecord);
		}

		memory.WriteUInt32(EbiArchiveGlobal, archive);
		memory.WriteUInt32(EbiTexturesGlobal, host.LoadTextureArchive(EbiTextureName));
	}

	/// <summary>
	/// The dolphin archive loader <c>0x00656788</c>: allocates and loads the archive like <see cref="LoadEbiArchive"/>, loads the texture archive, then registers entry 0 of the archive in the motion test table with
	/// a record of the archive's word at +0x430 and the constants at 0x0093727C. It reads +0x430 of the archive even when the allocation failed (a null archive).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656788)]
	public static void LoadDolphinArchive(INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateBlock(0x440);
		if (archive != 0)
		{
			host.LoadArchive(archive, 5, DolphinArchiveRecord);
		}

		memory.WriteUInt32(DolphinArchiveGlobal, archive);
		uint textures = host.LoadTextureArchive(DolphinTextureName);
		ushort first = memory.ReadUInt16(DolphinRecordWords);
		ushort second = memory.ReadUInt16(DolphinRecordWords + 2);
		ushort third = memory.ReadUInt16(DolphinRecordWords + 4);
		uint stored = memory.ReadUInt32(memory.ReadUInt32(DolphinArchiveGlobal) + 0x430);
		memory.WriteUInt32(DolphinTexturesGlobal, textures);
		Span<byte> record = stackalloc byte[14];
		BitConverter.TryWriteBytes(record, stored);
		BitConverter.TryWriteBytes(record[4..], memory.ReadUInt32(DolphinRecordGlobal));
		BitConverter.TryWriteBytes(record[8..], first);
		BitConverter.TryWriteBytes(record[10..], second);
		BitConverter.TryWriteBytes(record[12..], third);
		uint model = host.GetArchiveModel(memory.ReadUInt32(DolphinArchiveGlobal), 0);
		host.InsertMotionEntry(0x40, model, memory.ReadUInt32(DolphinTexturesGlobal), 0x41800000, 0x41200000, record);
	}

	/// <summary>The dolphin's deleting destructor <c>0x00656890</c> (thiscall, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656890)]
	public static void DeletingDestroy(uint instance, int flags, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => Destroy(address, memory, host), host);
	}

	/// <summary>The dolphin's destructor <c>0x006568B4</c>: stores <see cref="DolphinVtable"/>, unregisters the entity, releases the colliders and runs the entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006568B4)]
	public static void Destroy(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, DolphinVtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The <c>0x0065691C</c> stepper (thiscall): advances the swim frame at +0xB8 by 2.0, resets it to 0 when it passes the swim motion's length, advances the phase at +0xC8 by 0x300
	/// and stores the alpha at +0xC4 from the sine of the phase.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065691C)]
	public static void StepSwimFrame(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double frame = (double)ReadFloat(memory, 0x00937990) + ReadFloat(memory, instance + SecondFrameOffset);
		WriteFloat(memory, instance + SecondFrameOffset, (float)frame);
		double bound = LastIndexValue(memory, memory.ReadUInt32(SwimMotionGlobal), 0x00937930);
		if (!(bound >= frame))
		{
			memory.WriteUInt32(instance + SecondFrameOffset, 0);
		}

		uint phase = unchecked(memory.ReadUInt32(instance + PhaseOffset) + 0x300);
		memory.WriteUInt32(instance + PhaseOffset, phase);
		float sine = host.Sine(phase);
		WriteFloat(memory, instance + AlphaOffset, (float)((double)sine * ReadFloat(memory, 0x00937994) + ReadFloat(memory, 0x00937998)));
	}

	/// <summary>The <c>0x00656990</c> stepper (thiscall): advances the phase at +0xC8 by 0x300 and stores the alpha at +0xC4 from the sine of the phase.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656990)]
	public static void StepPhase(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint phase = unchecked(memory.ReadUInt32(instance + PhaseOffset) + 0x300);
		memory.WriteUInt32(instance + PhaseOffset, phase);
		float sine = host.Sine(phase);
		WriteFloat(memory, instance + AlphaOffset, (float)((double)sine * ReadFloat(memory, 0x00937988) + ReadFloat(memory, 0x0093798C)));
	}

	/// <summary>
	/// The <c>0x006569C0</c> stepper (thiscall): advances the first frame at +0xB4 by 1.5, resets it to 0 when it passes the first motion's length, and raises the alpha at +0xC4 by 0.05
	/// capped at 0.5.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006569C0)]
	public static void StepFirstFrame(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double frame = (double)ReadFloat(memory, 0x00937978) + ReadFloat(memory, instance + FirstFrameOffset);
		WriteFloat(memory, instance + FirstFrameOffset, (float)frame);
		double bound = LastIndexValue(memory, memory.ReadUInt32(FirstMotionGlobal), 0x00937928);
		if (!(bound >= frame))
		{
			memory.WriteUInt32(instance + FirstFrameOffset, 0);
		}

		double alpha = (double)ReadFloat(memory, 0x00937980) + ReadFloat(memory, instance + AlphaOffset);
		double cap = ReadFloat(memory, 0x0093797C);
		WriteFloat(memory, instance + AlphaOffset, (float)(cap > alpha ? alpha : cap));
	}

	/// <summary>The <c>0x00656A2C</c> stepper (thiscall): lowers the alpha at +0xC4 by 0.05, floored at 0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00656A2C)]
	public static void FadeAlpha(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double alpha = (double)ReadFloat(memory, 0x00937974) + ReadFloat(memory, instance + AlphaOffset);
		double floor = ReadFloat(memory, 0x00937970);
		WriteFloat(memory, instance + AlphaOffset, (float)(!(floor >= alpha) ? alpha : floor));
	}

	/// <summary>The <c>0x00656A50</c> draw (thiscall): draws with <see cref="DrawSwimColored"/> when the counter at +0xC0 (signed) is at least 0x3C, otherwise with <see cref="DrawSwimColoredPlain"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656A50)]
	public static void DrawByCounter(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if ((int)memory.ReadUInt32(instance + CounterOffset) >= 0x3C)
		{
			DrawSwimColored(instance, memory, host);
		}
		else
		{
			DrawSwimColoredPlain(instance, memory, host);
		}
	}

	/// <summary>
	/// The <c>0x00656A68</c> draw (thiscall): the plain tree, the swim tree posed at the second frame, the colored model with the color row of +0xD0 and its node parameter,
	/// then the two tagged trees with parameter 0x15; the render flags are saved and restored around the colored part.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656A68)]
	public static void DrawSwimColored(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DrawSetUp(instance, memory, host);
		host.DrawTree(memory.ReadUInt32(PlainTreeGlobal));
		host.RenderStateOff();
		host.DrawPosedTree(memory.ReadUInt32(SwimTreeGlobal), memory.ReadUInt32(SwimMotionGlobal), memory.ReadUInt32(instance + SecondFrameOffset));
		DrawColoredAndTagged(instance, memory, host, 0x15);
	}

	/// <summary>The <c>0x00656B84</c> draw (thiscall): <see cref="DrawSwimColored"/> without the posed swim tree and with parameter 0x16.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656B84)]
	public static void DrawSwimColoredPlain(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DrawSetUp(instance, memory, host);
		host.DrawTree(memory.ReadUInt32(PlainTreeGlobal));
		host.RenderStateOff();
		DrawColoredAndTagged(instance, memory, host, 0x16);
	}

	/// <summary>The <c>0x00656C88</c> draw (thiscall): the plain tree posed by the first motion at the first frame, then the two tagged trees with parameter 0x16.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656C88)]
	public static void DrawFirstPosed(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DrawSetUp(instance, memory, host);
		host.DrawPosedTree(memory.ReadUInt32(PlainTreeGlobal), memory.ReadUInt32(FirstMotionGlobal), memory.ReadUInt32(instance + FirstFrameOffset));
		host.RenderStateOff();
		DrawTagged(memory, host, 0x16);
	}

	/// <summary>The <c>0x00656D18</c> draw (thiscall): the plain tree posed by the first motion at the first frame, then the colored model and the tagged trees like <see cref="DrawSwimColoredPlain"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656D18)]
	public static void DrawFirstPosedColored(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DrawSetUp(instance, memory, host);
		host.DrawPosedTree(memory.ReadUInt32(PlainTreeGlobal), memory.ReadUInt32(FirstMotionGlobal), memory.ReadUInt32(instance + FirstFrameOffset));
		host.RenderStateOff();
		DrawColoredAndTagged(instance, memory, host, 0x16);
	}

	/// <summary>The draw prologue: starts the model draw, binds the textures, pushes the matrix, translates to the position and rotates by the angle at +0x60.</summary>
	private static void DrawSetUp(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		host.BeginModelDraw();
		host.BindTextureList(memory.ReadUInt32(DolphinDrawTexturesGlobal));
		host.PushMatrix();
		host.Translate(instance + PositionOffset);
		host.RotateY(0, memory.ReadUInt32(instance + AngleOffset));
	}

	/// <summary>The draw tail: the colored model with the render flags raised, its color row and node parameter, then the tagged trees.</summary>
	private static void DrawColoredAndTagged(uint instance, INativeMemory memory, IEbiDolphinSwimHost host, uint parameter)
	{
		uint flags = memory.ReadUInt32(RenderFlagsGlobal);
		uint index = memory.ReadUInt32(instance + ColorIndexOffset);
		memory.WriteUInt32(SavedRenderFlagsGlobal, flags);
		memory.WriteUInt32(RenderFlagsGlobal, flags | 0x10);
		uint row = unchecked(ColorTable + index * 16);
		Span<byte> color = stackalloc byte[16];
		BitConverter.TryWriteBytes(color, memory.ReadUInt32(instance + AlphaOffset));
		BitConverter.TryWriteBytes(color[4..], memory.ReadUInt32(row));
		BitConverter.TryWriteBytes(color[8..], memory.ReadUInt32(row + 4));
		BitConverter.TryWriteBytes(color[12..], memory.ReadUInt32(row + 8));
		host.SetColor(color);
		uint colored = memory.ReadUInt32(ColoredModelGlobal);
		host.SetNodeParameter(memory.ReadUInt32(colored + 4), memory.ReadUInt16(instance + ColorIndexOffset));
		host.DrawModel(memory.ReadUInt32(ColoredModelGlobal));
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));
		DrawTagged(memory, host, parameter);
	}

	/// <summary>The draw tail shared by all four draws: sets the node parameter of both tagged trees, draws them, restores the render state and pops the matrix.</summary>
	private static void DrawTagged(INativeMemory memory, IEbiDolphinSwimHost host, uint parameter)
	{
		host.SetNodeParameter(memory.ReadUInt32(memory.ReadUInt32(FirstTaggedTreeGlobal) + 4), parameter);
		host.SetNodeParameter(memory.ReadUInt32(memory.ReadUInt32(SecondTaggedTreeGlobal) + 4), parameter);
		host.DrawTree(memory.ReadUInt32(FirstTaggedTreeGlobal));
		host.DrawTree(memory.ReadUInt32(SecondTaggedTreeGlobal));
		host.RenderStateOn();
		host.PopMatrix();
		host.EndModelDraw();
	}

	/// <summary>
	/// The <c>0x00656E28</c> update (vtable slot 1): with <see cref="ForcedIdleGlobal"/> set it clears the state and the collider flag bit, otherwise it runs <see cref="StepStateMachine"/>;
	/// then it calls the stepper for the state, queues a marker (red in state 0, green otherwise) and restores the state when forced idle.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656E28)]
	public static void Update(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint saved = memory.ReadUInt32(instance + StateOffset);
		if (memory.ReadUInt32(ForcedIdleGlobal) != 0)
		{
			memory.WriteUInt32(instance + StateOffset, 0);
			host.SetColliderFlags(instance, 0, 1);
		}
		else
		{
			StepStateMachine(instance, memory, host);
		}

		CallSlot(memory.ReadUInt32(unchecked(StepTable + 4 * memory.ReadUInt32(instance + StateOffset))), instance, memory, host);
		uint color = memory.ReadUInt32(instance + StateOffset) == 0 ? 0xFFFF0000 : 0xFF00FF00;
		host.QueueMarker(instance + PositionOffset, color, memory.ReadUInt16(instance + AngleOffset));
		if (memory.ReadUInt32(ForcedIdleGlobal) != 0)
		{
			memory.WriteUInt32(instance + StateOffset, saved);
		}
	}

	/// <summary>
	/// The <c>0x00656EB4</c> state machine (thiscall): state 0 waits for the switch flag, 1 counts down the mode at +0xBC, 2 and 5 watch for a local-player-matching slot within range
	/// (70 and 100), 3 and 4 play the sound while stepping the first frame; each transition sets or clears collider flag bit 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00656EB4)]
	public static void StepStateMachine(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		switch (memory.ReadUInt32(instance + StateOffset))
		{
			case 0:
				StepWaiting(instance, memory, host);
				break;
			case 1:
				StepSwimming(instance, memory, host);
				break;
			case 2:
				StepWatching(instance, memory, host);
				break;
			case 3:
				StepSettling(instance, memory, host);
				break;
			case 4:
				StepEntering(instance, memory, host);
				break;
			case 5:
				StepLeaving(instance, memory, host);
				break;
		}
	}

	private static void StepWaiting(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		if ((host.GetSwitchFlag(memory.ReadUInt16(instance + SwitchFlagOffset)) & 0xFF) == 1)
		{
			if (memory.ReadUInt32(ForcedIdleGlobal) == 0)
			{
				memory.WriteUInt32(instance + SecondFrameOffset, 0);
			}

			memory.WriteUInt32(instance + StateOffset, (sbyte)memory.ReadByte(instance + ModeOffset) == 0 ? 2u : 1u);
		}

		host.SetColliderFlags(instance, 0, 1);
	}

	private static void StepSwimming(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		int mode = (sbyte)memory.ReadByte(instance + ModeOffset);
		if (mode == 1)
		{
			if (host.RequestMode(9) == 0)
			{
				mode = (sbyte)memory.ReadByte(instance + ModeOffset);
			}
			else
			{
				Span<float> first = stackalloc float[3];
				Span<float> second = stackalloc float[3];
				for (uint k = 0; k < 3; k++)
				{
					first[(int)k] = ReadFloat(memory, instance + PositionOffset + 4 * k);
					second[(int)k] = ReadFloat(memory, instance + 0x68 + 4 * k);
				}

				host.SetModeVectors(second, first);
				memory.WriteByte(instance + ModeOffset, 2);
				mode = 2;
			}
		}

		int counter;
		if (mode == 2)
		{
			counter = unchecked((int)memory.ReadUInt32(instance + CounterOffset) - 1);
			memory.WriteUInt32(instance + CounterOffset, unchecked((uint)counter));
			if (counter == 0)
			{
				host.LeaveRequestedMode();
				memory.WriteUInt32(instance + StateOffset, 2);
				return;
			}
		}
		else
		{
			counter = unchecked((int)memory.ReadUInt32(instance + CounterOffset));
		}

		if (counter <= 0x3C)
		{
			return;
		}

		double frame = (double)ReadFloat(memory, 0x00937990) + ReadFloat(memory, instance + SecondFrameOffset);
		WriteFloat(memory, instance + SecondFrameOffset, (float)frame);
		double bound = LastIndexValue(memory, memory.ReadUInt32(SwimMotionGlobal), 0x00937920);
		if (!(bound >= frame))
		{
			memory.WriteUInt32(instance + SecondFrameOffset, 0);
		}
	}

	private static void StepWatching(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		host.SetColliderFlags(instance, 0, 1);
		double range = ReadFloat(memory, 0x00937964);
		if (FindPlayerWithin(instance, memory, host, range))
		{
			memory.WriteUInt32(instance + FirstFrameOffset, 0);
			memory.WriteUInt32(instance + StateOffset, 4);
			host.ClearColliderFlags(instance, 0, 1);
		}
	}

	private static void StepSettling(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		host.PlaySound(0x429, instance, instance + PositionOffset);
		double frame = (double)ReadFloat(memory, instance + FirstFrameOffset) - ReadFloat(memory, 0x00937960);
		if (frame >= ReadFloat(memory, 0x00937968))
		{
			WriteFloat(memory, instance + FirstFrameOffset, (float)frame);
		}
		else
		{
			memory.WriteUInt32(instance + StateOffset, 2);
			memory.WriteUInt32(instance + FirstFrameOffset, 0);
		}
	}

	private static void StepEntering(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		host.PlaySound(0x429, instance, instance + PositionOffset);
		double frame = (double)ReadFloat(memory, 0x0093795C) + ReadFloat(memory, instance + FirstFrameOffset);
		WriteFloat(memory, instance + FirstFrameOffset, (float)frame);
		double bound = LastIndexValue(memory, memory.ReadUInt32(FirstMotionGlobal), 0x00937920);
		if (frame > bound)
		{
			WriteFloat(memory, instance + FirstFrameOffset, (float)bound);
			memory.WriteUInt32(instance + StateOffset, 5);
		}
	}

	private static void StepLeaving(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		host.ClearColliderFlags(instance, 0, 1);
		double range = ReadFloat(memory, 0x0093796C);
		if (FindPlayerWithin(instance, memory, host, range))
		{
			return;
		}

		memory.WriteUInt32(instance + StateOffset, 3);
		host.SetColliderFlags(instance, 0, 1);
	}

	/// <summary>Whether a player in one of the 12 slots whose +0x3F0 equals <see cref="LocalPlayerGlobal"/> is nearer than <paramref name="range"/> (an unordered distance counts as nearer).</summary>
	private static bool FindPlayerWithin(uint instance, INativeMemory memory, IEbiDolphinSwimHost host, double range)
	{
		for (int slot = 0; slot < 12; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player != 0 && memory.ReadUInt32(player + 0x3F0) == memory.ReadUInt32(LocalPlayerGlobal))
			{
				float distance = host.Distance(instance + PositionOffset, player + PositionOffset);
				if (!(distance >= range))
				{
					return true;
				}
			}
		}

		return false;
	}

	/// <summary>
	/// The <c>0x006571F4</c> visibility draw (vtable slot 2): with <see cref="ForcedIdleGlobal"/> set the state is cleared first and restored after. In states other than 0 and 2 it asks the vtable slot at +0x24 and draws when that returns non-zero;
	/// otherwise it draws when the camera distance (squared) is under 62500, or under 490000 with a projected position inside the screen bounds.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006571F4)]
	public static void DrawWhenVisible(uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint saved = memory.ReadUInt32(instance + StateOffset);
		uint state = saved;
		if (memory.ReadUInt32(ForcedIdleGlobal) != 0)
		{
			memory.WriteUInt32(instance + StateOffset, 0);
			state = 0;
		}

		if (state != 0 && state != 2)
		{
			uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
			if (host.CallVirtual(instance, function, 0x442F0000, 0x437A0000) != 0)
			{
				CallSlot(memory.ReadUInt32(unchecked(DrawTable + 4 * memory.ReadUInt32(instance + StateOffset))), instance, memory, host);
			}
		}
		else
		{
			float squared = host.DistanceSquared(instance + PositionOffset, memory.ReadUInt32(CameraGlobal) + 0x178);
			if (!(squared > ReadFloat(memory, 0x00937950)))
			{
				bool draw;
				if (!(squared >= ReadFloat(memory, 0x0093794C)))
				{
					draw = true;
				}
				else
				{
					float projected = host.ProjectToScreen(instance + PositionOffset);
					if (projected >= ReadFloat(memory, 0x00937948))
					{
						int width = (short)memory.ReadUInt16(ScreenWidthGlobal) + (short)memory.ReadUInt16(ScreenBiasGlobal);
						draw = (double)width + ReadFloat(memory, 0x00937958) >= projected;
					}
					else
					{
						draw = false;
					}
				}

				if (draw)
				{
					CallSlot(memory.ReadUInt32(unchecked(DrawTable + 4 * memory.ReadUInt32(instance + StateOffset))), instance, memory, host);
				}
			}
		}

		if (memory.ReadUInt32(ForcedIdleGlobal) != 0)
		{
			memory.WriteUInt32(instance + StateOffset, saved);
		}
	}

	/// <summary>Calls the dispatch table entry <paramref name="function"/> on the object: the ported steppers and draws run here, any other target goes to the host.</summary>
	private static void CallSlot(uint function, uint instance, INativeMemory memory, IEbiDolphinSwimHost host)
	{
		switch (function)
		{
			case 0x0065691C: StepSwimFrame(instance, memory, host); break;
			case 0x00656990: StepPhase(instance, memory, host); break;
			case 0x006569C0: StepFirstFrame(instance, memory); break;
			case 0x00656A2C: FadeAlpha(instance, memory); break;
			case 0x00656A50: DrawByCounter(instance, memory, host); break;
			case 0x00656A68: DrawSwimColored(instance, memory, host); break;
			case 0x00656B84: DrawSwimColoredPlain(instance, memory, host); break;
			case 0x00656C88: DrawFirstPosed(instance, memory, host); break;
			case 0x00656D18: DrawFirstPosedColored(instance, memory, host); break;
			default: host.CallSlotFunction(function, instance); break;
		}
	}

	/// <summary>The value <c>(int)(length - 1) + adjust[sign]</c> the motion's last frame is bounded by: the signed length minus one plus the table float (2^32 when negative) selected by the sign bit.</summary>
	private static double LastIndexValue(INativeMemory memory, uint motion, uint adjustTable)
	{
		uint last = unchecked(memory.ReadUInt32(motion + 4) - 1);
		return (double)(int)last + ReadFloat(memory, adjustTable + 4 * (last >> 31));
	}

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static double ReadDouble(INativeMemory memory, uint address) =>
		BitConverter.UInt64BitsToDouble(memory.ReadUInt32(address) | (ulong)memory.ReadUInt32(address + 4) << 32);

	private static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The x87 truncating store: NaN and values outside the 32-bit range give the integer indefinite 0x80000000.</summary>
	private static int Truncate(double value) => double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)value;
}
