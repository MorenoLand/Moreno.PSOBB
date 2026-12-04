using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the spark ring field object (vtable <c>0x00B2F270</c>) and of the drift object initializer at <c>0x00643720</c>.</summary>
public interface ISparkRingHost : INativeObjectHost
{
	/// <summary>0x006131F4: the motion map object base destructor (thiscall).</summary>
	void DestroyMotionBase(uint instance);

	/// <summary>0x006132E4: the motion map object base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructMotionBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns its <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x008587A5: the C runtime random number generator (cdecl, no arguments).</summary>
	int NextRandom();

	/// <summary>0x00830AA0: transforms the vector at <paramref name="source"/> by the matrix-stack head into <paramref name="destination"/> (matrix <c>ecx</c> 0, source <c>edx</c>, destination pushed).</summary>
	void TransformToLocal(uint source, Span<float> destination);

	/// <summary>0x00830AA0: transforms the vector at <paramref name="vector"/> by the matrix-stack head in place (matrix <c>ecx</c> 0, source <c>edx</c> and destination pushed).</summary>
	void TransformInPlace(uint vector);

	/// <summary>0x0082F09C: projects <paramref name="vector"/> (<c>edx</c>) to the screen into <paramref name="output"/> (pushed, ret 4, <c>ecx</c> 0).</summary>
	void ProjectToScreen(ReadOnlySpan<float> vector, Span<float> output);

	/// <summary>0x0082DEF4: the length measure of the vector in <c>ecx</c>, returned in <c>st0</c>.</summary>
	float MeasureVector(ReadOnlySpan<float> vector);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at a position (cdecl, four arguments).</summary>
	void PlaySound(uint sound, uint position, uint offset, uint flags);

	/// <summary>0x0068D5A8: the player record of a slot, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x005073A8: tells an effect child to restart (thiscall).</summary>
	void ActivateEffect(uint effect);

	/// <summary>0x005073D0: draws an effect child at a position vector (thiscall, one argument, ret 4).</summary>
	void DrawEffect(uint effect, uint position);

	/// <summary>0x00506D18: constructs an effect child at <paramref name="effect"/> (thiscall, four arguments: the position, the parameter block, a type and zero, ret 0x10).</summary>
	void ConstructEffect(uint effect, uint position, ReadOnlySpan<uint> parameters, uint type, uint flags);

	/// <summary>0x00520C5C: resolves the slot vector at <paramref name="slotVector"/> from the zero vector (cdecl, two arguments).</summary>
	void ResolveSlotPosition(ReadOnlySpan<float> zero, uint slotVector);

	/// <summary>0x005B8610: the model root <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetMotion(uint archive, uint index);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x005B90D0: registers the textures of a loaded model archive (thiscall).</summary>
	void RegisterArchiveTextures(uint archive);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082D990: pushes the matrix stack with the transformation matrix in <c>ecx</c> applied.</summary>
	void PushTransformationMatrix(uint matrix);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector in <c>ecx</c>.</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EBAC: adds the vector in <c>edx</c> to the vector in <c>ecx</c>.</summary>
	void AddVector(uint vector, uint addend);

	/// <summary>0x0083A308: sets the draw callback (cdecl, one argument).</summary>
	void SetDrawCallback(uint callback);

	/// <summary>0x00835068: begins drawing a model.</summary>
	void BeginModel();

	/// <summary>0x00835078: ends drawing a model.</summary>
	void EndModel();

	/// <summary>0x00835574: draws a model (<c>ecx</c>) posed by a motion (<c>edx</c>) at a frame (one stack argument, ret 4).</summary>
	void DrawMotionModel(uint model, uint motion, uint frame);
}

/// <summary>
/// The spark ring field object (vtable <c>0x00B2F270</c>, 0x1AC bytes, model archive <c>0x009C700C</c>): eight effect
/// children and eight sound records around a position, and the drift initializer of a sibling class.
/// </summary>
public static class SparkRingObjects
{
	/// <summary>The vtable of the spark ring.</summary>
	public const uint Vtable = 0x00B2F270;

	/// <summary>The file record of the model archive.</summary>
	public const uint ArchiveRecord = 0x009C700C;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0x1AC;

	/// <summary>The size of one effect child.</summary>
	public const int EffectSize = 0x50;

	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The global holding the type name pointer stored at +4.</summary>
	public const uint TypeGlobal = 0x009C701C;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F3D0;

	/// <summary>The global counting the frames of the draw callback.</summary>
	public const uint CallbackCounterGlobal = 0x00A8F3CC;

	/// <summary>The eight slot vectors (12 bytes each) the draw callback resolves.</summary>
	public const uint SlotVectors = 0x00A8F360;

	/// <summary>The eight frame numbers at which the callback resolves a slot.</summary>
	public const uint SlotFrames = 0x0093541C;

	/// <summary>The initial child records, 0x18 bytes each: a position, a threshold, a sound and a played flag.</summary>
	public const uint RecordTemplate = 0x00935340;

	/// <summary>The five-dword parameter block every effect child is constructed with.</summary>
	public const uint EffectParameters = 0x00935314;

	/// <summary>The unsigned correction table (0 and 2^32) for the frame count.</summary>
	public const uint UnsignedCorrection = 0x00935400;

	/// <summary>The task that parents the object.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The type the effect children are constructed with.</summary>
	public const uint EffectTypeGlobal = 0x00ACA344;

	/// <summary>The slot of the local player.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The first of the three camera vector floats the view check offsets by.</summary>
	public const uint ViewVectorGlobal = 0x00A489E8;

	/// <summary>The first of the two signed words the view check adds for its screen limit.</summary>
	public const uint ScreenLimitFirstGlobal = 0x00A48A4C;

	/// <summary>The second of the two signed words the view check adds for its screen limit.</summary>
	public const uint ScreenLimitSecondGlobal = 0x009ACB68;

	/// <summary>The first of the three float globals set by <see cref="InitializeParameters"/>.</summary>
	public const uint Parameter1 = 0x00A8F3C0;

	/// <summary>The second float global.</summary>
	public const uint Parameter2 = 0x00A8F3C4;

	/// <summary>The third float global.</summary>
	public const uint Parameter3 = 0x00A8F3C8;

	/// <summary>The matrix passed to the transformation push of the record placement.</summary>
	public const uint PlacementMatrix = 0x00A21740;

	private const uint PositionOffset = 0x38;
	private const uint AngleOffset = 0x60;
	private const uint PhaseOffset = 0xB0;
	private const uint LimitOffset = 0xB4;
	private const uint SpeedOffset = 0xB8;
	private const uint ActiveOffset = 0xC8;
	private const uint ChildrenOffset = 0xCC;
	private const uint RecordsOffset = 0xEC;
	private const uint RecordSize = 0x18;
	private const int Count = 8;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>
	/// The 0x00643720 drift initializer (thiscall of a sibling class): copies the position +0x38..+0x40 to +0x90..+0x98,
	/// clears +0x9C..+0xA4 and +0xB0, stores a random fraction of 0.5 at +0xA8 and sets the word +0xB4 to 30 with the
	/// word +0xB6 and the bytes +0xB8 and +0xB9 cleared.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00643720)]
	public static void InitializeDrift(uint instance, INativeMemory memory, ISparkRingHost host)
	{
		memory.WriteUInt32(instance + 0x9C, 0);
		memory.WriteUInt32(instance + 0x90, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x94, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0xA0, 0);
		memory.WriteUInt32(instance + 0x98, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0xA4, 0);
		int random = host.NextRandom();
		memory.WriteUInt32(instance + 0xB0, 0);
		double fraction = (double)random / ReadSingle(memory, 0x00935200);
		WriteSingle(memory, instance + 0xA8, (float)(fraction * ReadSingle(memory, 0x009351FC)));
		memory.WriteByte(instance + 0xB8, 0);
		memory.WriteByte(instance + 0xB9, 0);
		memory.WriteUInt16(instance + 0xB4, 30);
		memory.WriteUInt16(instance + 0xB6, 0);
	}

	/// <summary>The 0x006437AC deleting destructor (ret 4): releases the eight effect children, runs the motion map base destructor and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006437AC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISparkRingHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		for (int index = 0; index < Count; index++)
			NativeObjects.ReleaseChild(instance, (int)(ChildrenOffset + 4 * (uint)index), memory);
		host.DestroyMotionBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The 0x00643938 virtual (slot 9, ret 8): offsets the position by the camera vector scaled by <paramref name="spread"/>
	/// (added when the transformed x is not negative, subtracted otherwise) and projects it; <c>1</c> when the object is in view.
	/// It returns <c>0</c> at once when the transformed depth is below minus <paramref name="reach"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="reach">The depth limit.</param>
	/// <param name="spread">The scale of the camera vector.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>1</c> when in view, else <c>0</c>.</returns>
	[Original(0x00643938)]
	public static uint IsInView(uint instance, float reach, float spread, INativeMemory memory, ISparkRingHost host)
	{
		Span<float> view = stackalloc float[3];
		Span<float> projected = stackalloc float[3];
		host.TransformToLocal(instance + PositionOffset, view);
		if (-reach > view[2])
			return 0;
		float first = ReadSingle(memory, ViewVectorGlobal);
		float second = ReadSingle(memory, ViewVectorGlobal + 4);
		float third = ReadSingle(memory, ViewVectorGlobal + 8);
		float x = ReadSingle(memory, instance + PositionOffset);
		float y = ReadSingle(memory, instance + PositionOffset + 4);
		float z = ReadSingle(memory, instance + PositionOffset + 8);
		if (!(view[0] >= 0.0f))
		{
			view[1] = (float)((double)second * spread + y);
			view[2] = (float)((double)third * spread + z);
			view[0] = (float)((double)x + -(double)first * spread);
			host.ProjectToScreen(view, projected);
			return projected[0] >= 0.0f ? 1u : 0u;
		}
		view[0] = (float)((double)x + (double)first * spread);
		view[1] = (float)((double)y + -(double)second * spread);
		view[2] = (float)((double)z + -(double)third * spread);
		host.ProjectToScreen(view, projected);
		int limit = (short)memory.ReadUInt16(ScreenLimitFirstGlobal) + (short)memory.ReadUInt16(ScreenLimitSecondGlobal);
		return (double)limit >= projected[0] ? 1u : 0u;
	}

	/// <summary>
	/// The 0x00643A4C virtual (slot 1): advances the phase +0xB0 by the speed +0xB8, restarting it (and the eight played flags) when
	/// it would pass the limit +0xB4 minus one; while active it plays the sound of each unplayed record whose threshold the phase
	/// reached, then restarts or releases the effect children by the distance of the player slot (activating them when it is
	/// above 14400, stopping them otherwise).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00643A4C)]
	public static void Step(uint instance, INativeMemory memory, ISparkRingHost host)
	{
		double sum = (double)ReadSingle(memory, instance + PhaseOffset) + ReadSingle(memory, instance + SpeedOffset);
		double bound = (double)ReadSingle(memory, 0x00935454) + ReadSingle(memory, instance + LimitOffset);
		if (bound >= sum)
		{
			WriteSingle(memory, instance + PhaseOffset, (float)sum);
		}
		else
		{
			memory.WriteUInt32(instance + PhaseOffset, 0);
			for (uint index = 0; index < Count; index++)
				memory.WriteUInt32(instance + RecordsOffset + RecordSize * index + 0x14, 0);
		}
		if (memory.ReadUInt32(instance + ActiveOffset) != 0)
		{
			for (uint index = 0; index < Count; index++)
			{
				uint record = instance + RecordsOffset + RecordSize * index;
				if (memory.ReadUInt32(record + 0x14) != 0)
					continue;
				if (!(ReadSingle(memory, instance + PhaseOffset) >= ReadSingle(memory, record + 0x0C)))
					continue;
				host.PlaySound(memory.ReadUInt32(record + 0x10), record, 0, 0);
				memory.WriteUInt32(record + 0x14, 1);
			}
		}
		uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
		if (player == 0)
			return;
		Span<float> offset = stackalloc float[3];
		offset[0] = (float)((double)ReadSingle(memory, player + PositionOffset) - ReadSingle(memory, instance + PositionOffset));
		offset[1] = 0.0f;
		offset[2] = (float)((double)ReadSingle(memory, player + PositionOffset + 8) - ReadSingle(memory, instance + PositionOffset + 8));
		if (host.MeasureVector(offset) > 14400.0f)
		{
			for (uint index = 0; index < Count; index++)
			{
				uint child = memory.ReadUInt32(instance + ChildrenOffset + 4 * index);
				if (child == 0)
					continue;
				memory.WriteUInt16(child + 8, (ushort)(memory.ReadUInt16(child + 8) | 0x10));
				host.ActivateEffect(child);
			}
			memory.WriteUInt32(instance + ActiveOffset, 0);
			return;
		}
		for (uint index = 0; index < Count; index++)
		{
			uint child = memory.ReadUInt32(instance + ChildrenOffset + 4 * index);
			if (child != 0)
				memory.WriteUInt16(child + 8, (ushort)(memory.ReadUInt16(child + 8) & 0xFFEF));
		}
		memory.WriteUInt32(instance + ActiveOffset, 1);
	}

	/// <summary>
	/// The 0x00643C84 virtual (slot 2): when the view check (slot 9 with 400.0 and 20.0) passes, draws the ring model (motion 0 at the
	/// phase) at the position and angle with the frame callback <see cref="ResolveFrameSlots"/> installed, then draws the effect
	/// children at the slot vectors while the object is active.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00643C84)]
	public static void Draw(uint instance, INativeMemory memory, ISparkRingHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43C80000, 0x41A00000]) == 0)
			return;
		host.BindTextures(host.GetTextures(memory.ReadUInt32(ArchiveGlobal), 0));
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		memory.WriteUInt32(CallbackCounterGlobal, 0);
		host.SetDrawCallback(0x00643F2C);
		host.BeginModel();
		uint model = host.GetModel(memory.ReadUInt32(ArchiveGlobal), 0);
		uint motion = host.GetMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		host.DrawMotionModel(model, motion, memory.ReadUInt32(instance + PhaseOffset));
		host.EndModel();
		host.SetDrawCallback(0);
		host.PopMatrix();
		if (memory.ReadUInt32(instance + ActiveOffset) == 0)
			return;
		for (uint index = 0; index < Count; index++)
		{
			uint child = memory.ReadUInt32(instance + ChildrenOffset + 4 * index);
			if (child != 0)
				host.DrawEffect(child, SlotVectors + 0xC * index);
		}
	}

	/// <summary>
	/// The unlisted 0x00643D60 factory (cdecl, one argument): allocates the object, runs the motion map base constructor on the parent
	/// task, stores the vtable and type name, applies the spawn record through virtual slot 5, derives the frame limit from motion 0 of the
	/// archive and builds the eight effect children before placing the records. Returns zero when the object allocation fails.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00643D60)]
	public static uint Create(uint spawn, INativeMemory memory, ISparkRingHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		host.ConstructMotionBase(instance, memory.ReadUInt32(ParentTaskGlobal));
		uint[] parameters =
		[
			memory.ReadUInt32(EffectParameters), memory.ReadUInt32(EffectParameters + 4), memory.ReadUInt32(EffectParameters + 8),
			memory.ReadUInt32(EffectParameters + 12), memory.ReadUInt32(EffectParameters + 16),
		];
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x14), [spawn]);
		memory.WriteUInt32(instance + PhaseOffset, 0);
		memory.WriteUInt32(instance + SpeedOffset, 0x3F4CCCCD);
		uint motion = host.GetMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		uint frames = memory.ReadUInt32(motion + 4);
		double limit = (double)(int)frames + ReadSingle(memory, UnsignedCorrection + 4 * (frames >> 31));
		WriteSingle(memory, instance + LimitOffset, (float)limit);
		for (uint index = 0; index < Count; index++)
		{
			uint effect = host.Allocate(EffectSize);
			if (effect != 0)
				host.ConstructEffect(effect, instance + PositionOffset, parameters, memory.ReadUInt32(EffectTypeGlobal), 0);
			memory.WriteUInt32(instance + ChildrenOffset + 4 * index, effect);
		}
		memory.WriteUInt32(instance + ActiveOffset, 0);
		PlaceRecords(instance, memory, host);
		return instance;
	}

	/// <summary>The 0x00643F0C release: deletes the model archive when loaded and clears the archive global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00643F0C)]
	public static void ReleaseArchive(INativeMemory memory, ISparkRingHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
			host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00643F2C draw callback: resolves each slot vector whose frame number equals the counter at 0x00A8F3CC and then increments the counter.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00643F2C)]
	public static void ResolveFrameSlots(INativeMemory memory, ISparkRingHost host)
	{
		uint counter = memory.ReadUInt32(CallbackCounterGlobal);
		for (uint index = 0; index < Count; index++)
		{
			if (counter != memory.ReadUInt32(SlotFrames + 4 * index))
				continue;
			host.ResolveSlotPosition([0.0f, 0.0f, 0.0f], SlotVectors + 0xC * index);
			counter = memory.ReadUInt32(CallbackCounterGlobal);
		}
		memory.WriteUInt32(CallbackCounterGlobal, counter + 1);
	}

	/// <summary>The 0x00643F90 initializer: sets the three float globals at 0x00A8F3C0 to 1.0, 8.0 and 1.5.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00643F90)]
	public static void InitializeParameters(INativeMemory memory)
	{
		memory.WriteUInt32(Parameter1, 0x3F800000);
		memory.WriteUInt32(Parameter2, 0x41000000);
		memory.WriteUInt32(Parameter3, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00643FB0 record placement: for each of the eight records at +0xEC copies the template, rotates its position vector by the
	/// object angle on a pushed transformation matrix, adds the object position and clears the played flag.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00643FB0)]
	public static void PlaceRecords(uint instance, INativeMemory memory, ISparkRingHost host)
	{
		for (uint index = 0; index < Count; index++)
		{
			uint record = instance + RecordsOffset + RecordSize * index;
			for (uint word = 0; word < 6; word++)
				memory.WriteUInt32(record + 4 * word, memory.ReadUInt32(RecordTemplate + RecordSize * index + 4 * word));
			host.PushTransformationMatrix(PlacementMatrix);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
			host.TransformInPlace(record);
			host.PopMatrix();
			host.AddVector(record, instance + PositionOffset);
			memory.WriteUInt32(record + 0x14, 0);
		}
	}

	/// <summary>The 0x00644064 loader: clears the callback counter, builds the model archive from its file record and registers its textures.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00644064)]
	public static void LoadArchive(INativeMemory memory, ISparkRingHost host)
	{
		memory.WriteUInt32(CallbackCounterGlobal, 0);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, ArchiveRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
			host.RegisterArchiveTextures(archive);
	}
}
