using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the scene decoration fade objects at <c>0x006703C4..0x0067137F</c>.</summary>
public interface ISceneDecorationFadeHost : INativeObjectHost
{
	/// <summary>0x007BA278: the field entity base constructor (thiscall, parent, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x006131F4: the motion map object destructor (thiscall).</summary>
	void DestroyMotionBase(uint instance);

	/// <summary>0x006132E4: the motion map object constructor (thiscall, parent, ret 4).</summary>
	void ConstructMotionBase(uint instance, uint parent);

	/// <summary>0x007BA33C: the spawn record function read from vtable slot 5 (thiscall, spawn record, ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>0x007BA468: the view check read from vtable slot 9 (thiscall, two floats as bits, ret 8); zero when the object is out of view.</summary>
	uint CheckInView(uint function, uint instance, uint first, uint second);

	/// <summary>0x005B8610: reads the dword at +8 of entry <paramref name="index"/> of the model's entry table (thiscall on the model, ret 4).</summary>
	uint GetModelEntryFirst(uint model, uint index);

	/// <summary>0x005B8624: reads the dword at +0xC of entry <paramref name="index"/> of the model's entry table (thiscall on the model, ret 4).</summary>
	uint GetModelEntrySecond(uint model, uint index);

	/// <summary>0x005B8638: reads the dword at +4 of entry <paramref name="index"/> of the model's part table (thiscall on the model, ret 4).</summary>
	uint GetModelPart(uint model, uint index);

	/// <summary>0x008587A5: the C runtime rand (cdecl).</summary>
	int Random();

	/// <summary>0x004F7C84: reads the display flag; the caller ignores the result (cdecl).</summary>
	uint ReadDisplayFlag();

	/// <summary>0x008581C5: allocates a model object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	uint AllocateModelObject(uint size);

	/// <summary>0x005B7A84: constructs a model object from an archive name (thiscall, five arguments, ret 0x14).</summary>
	void ConstructModelObject(uint model, uint kind, uint name, uint first, uint second, uint third);

	/// <summary>0x004066A8: deletes a model object (thiscall, flags, ret 4).</summary>
	void DeleteModelObject(uint model, uint flags);

	/// <summary>0x0082D7B0: pushes a copy of the current transformation (no arguments).</summary>
	void PushTransformation();

	/// <summary>0x0082D838: translates the current transformation by the vector at <paramref name="position"/> (thiscall).</summary>
	void TranslateTransformation(uint position);

	/// <summary>0x0082D8BC: rotates the current transformation about the Y axis (ecx 0, angle in edx).</summary>
	void RotateTransformationY(uint angle);

	/// <summary>0x0082E9E4: rotates the current transformation about the X axis (ecx 0, angle in edx).</summary>
	void RotateTransformationX(uint angle);

	/// <summary>0x0082FA0C: scales the current transformation's rows by three floats given as bits (ecx 0, ret 0xC).</summary>
	void ScaleTransformation(uint first, uint second, uint third);

	/// <summary>0x0082DA80: pops the current transformation (no arguments).</summary>
	void PopTransformation();

	/// <summary>0x0082DAB0: sets render state 0x1C to 1 unless the flag at 0x00ACBF14 is set (no arguments).</summary>
	void EnableRenderState();

	/// <summary>0x0082DBAC: sets render state 0x1C to 0 (no arguments).</summary>
	void DisableRenderState();

	/// <summary>0x00829CC8: selects a texture list (thiscall on the list).</summary>
	void SelectTextureList(uint list);

	/// <summary>0x00829DE0: releases a texture list (thiscall on the list).</summary>
	void ReleaseTextureList(uint list);

	/// <summary>0x00829D68: selects texture slot <paramref name="slot"/> of the selected list (thiscall, slot in ecx).</summary>
	void SelectTextureSlot(uint slot);

	/// <summary>0x0082B2F0: draws a segment record (cdecl, record, 4, 1).</summary>
	void DrawSegmentRecord(uint record, uint first, uint second);

	/// <summary>0x00831758: draws a model node (thiscall).</summary>
	void DrawModelNode(uint node);

	/// <summary>0x0083BD00: draws a model part (thiscall on the model object, part in edx, scale on the stack, ret 4).</summary>
	void DrawModelPart(uint model, uint part, uint scale);

	/// <summary>0x007A9044: resets the view state (no arguments).</summary>
	void ResetViewState();

	/// <summary>0x0082E960: frees a buffer (cdecl).</summary>
	void FreeBuffer(uint buffer);

	/// <summary>0x00857E98: frees a block of memory (cdecl).</summary>
	void FreeBlock(uint block);

	/// <summary>0x005B9780: loads the segment table described by <paramref name="specification"/> and returns it, with its entry count in <paramref name="count"/> (cdecl, specification and count address).</summary>
	uint LoadSegmentTable(uint specification, out uint count);

	/// <summary>0x00671384: builds the segment entries of the object from a loaded table (thiscall, table and count, ret 8).</summary>
	void ApplySegmentTable(uint instance, uint table, uint count);
}

/// <summary>The shared globals and area tests of the scene decoration objects.</summary>
public static class SceneDecorationAreaState
{
	/// <summary>The global holding the current area number.</summary>
	public const uint AreaGlobal = 0x00AAB210;

	/// <summary>The global holding the first texture list the objects release.</summary>
	public const uint TextureListGlobal = 0x00A8FDE8;

	/// <summary>The global holding the second texture list the segment object draws with.</summary>
	public const uint SegmentTextureListGlobal = 0x00A8FDDC;

	/// <summary>The global holding the flag record the hover drift objects test.</summary>
	public const uint FlagRecordGlobal = 0x00A8FDE4;

	/// <summary>The 0x00670FB8 area filter: the area number for areas 1 and 3 to 5 and 7 to 13, otherwise zero.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The area number, or 0.</returns>
	[Original(0x00670FB8)]
	public static uint FilterArea(INativeMemory memory)
	{
		uint area = memory.ReadUInt32(AreaGlobal);
		if (area - 1 > 12)
			return 0;
		return area is 2 or 6 ? 0u : area;
	}

	/// <summary>The 0x00671040 test: 1 when <see cref="FilterArea"/> is not zero.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x00671040)]
	public static uint HasFilteredArea(INativeMemory memory) => FilterArea(memory) != 0 ? 1u : 0u;

	/// <summary>The 0x00671000 getter: the first texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x00671000)]
	public static uint GetTextureList(INativeMemory memory) => memory.ReadUInt32(TextureListGlobal);

	/// <summary>The 0x00671008 test: 1 when the flag record exists and its dword at +0x1C has bit 1 set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x00671008)]
	public static uint HasFlagTwo(INativeMemory memory) => TestFlag(memory, 2);

	/// <summary>The 0x00671024 test: 1 when the flag record exists and its dword at +0x1C has bit 2 set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x00671024)]
	public static uint HasFlagFour(INativeMemory memory) => TestFlag(memory, 4);

	/// <summary>The 0x00670FD8 release: when the first texture list exists, releases it, frees its buffer and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670FD8)]
	public static void ReleaseTextureList(INativeMemory memory, ISceneDecorationFadeHost host) => Release(TextureListGlobal, memory, host);

	/// <summary>The 0x00671240 release: when the second texture list exists, releases it, frees its buffer and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00671240)]
	public static void ReleaseSegmentTextureList(INativeMemory memory, ISceneDecorationFadeHost host) => Release(SegmentTextureListGlobal, memory, host);

	private static uint TestFlag(INativeMemory memory, uint mask)
	{
		uint record = memory.ReadUInt32(FlagRecordGlobal);
		if (record == 0)
			return 0;
		return (memory.ReadUInt32(record + 0x1C) & mask) != 0 ? 1u : 0u;
	}

	private static void Release(uint global, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint list = memory.ReadUInt32(global);
		if (list == 0)
			return;
		host.ReleaseTextureList(list);
		host.FreeBuffer(memory.ReadUInt32(global));
		memory.WriteUInt32(global, 0);
	}

	internal static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	internal static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>
	/// One step of the fade state machine the three fade objects share: state 2 raises the alpha by the first global until it reaches the first limit, state 1 adds the second global until it falls to the second
	/// limit, and the other states wait for <paramref name="wanted"/> to change.
	/// </summary>
	internal static void StepFade(uint instance, uint stateOffset, uint raiseStep, uint raiseLimit, uint lowerStep, uint lowerLimit, Func<bool> wanted, INativeMemory memory)
	{
		uint alphaAddress = stateOffset + 4;
		uint state = memory.ReadUInt32(instance + stateOffset);
		if (state == 0)
		{
			if (wanted())
				memory.WriteUInt32(instance + stateOffset, 2);
			return;
		}

		if (state == 2)
		{
			double sum = (double)ReadSingle(memory, raiseStep) + ReadSingle(memory, instance + alphaAddress);
			if (sum >= ReadSingle(memory, raiseLimit))
			{
				memory.WriteUInt32(instance + stateOffset, 3);
				WriteSingle(memory, instance + alphaAddress, 1.0f);
				return;
			}

			WriteSingle(memory, instance + alphaAddress, (float)sum);
			return;
		}

		if (state == 1)
		{
			double sum = (double)ReadSingle(memory, lowerStep) + ReadSingle(memory, instance + alphaAddress);
			if (sum > ReadSingle(memory, lowerLimit))
			{
				WriteSingle(memory, instance + alphaAddress, (float)sum);
				return;
			}

			memory.WriteUInt32(instance + stateOffset, 0);
			memory.WriteUInt32(instance + alphaAddress, 0);
			return;
		}

		if (!wanted())
			memory.WriteUInt32(instance + stateOffset, 1);
	}
}

/// <summary>
/// The hover drift draw object (vtable <c>0x00B35BB0</c>, 0xCC bytes): draws the shared model at the spawn position with a fade driven by the flag record, from the draw slot (vtable slot 2) and its model helper.
/// </summary>
public static class HoverDriftDrawObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35BB0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xCC;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the type name the constructor copies to +4.</summary>
	public const uint TypeNameGlobal = 0x009C96BC;

	/// <summary>The global holding the shared model object and the archive name it is built from.</summary>
	public const uint ModelGlobal = 0x00A8FDA8, ModelName = 0x009C96AC;

	/// <summary>The size of the shared model object.</summary>
	public const uint ModelSize = 0x440;

	/// <summary>The fade increments and limits (raise step, raise limit, lower step, lower limit).</summary>
	public const uint RaiseStepGlobal = 0x00939FE4, RaiseLimitGlobal = 0x00939FE0, LowerStepGlobal = 0x00939FEC, LowerLimitGlobal = 0x00939FE8;

	/// <summary>The scale and divisor globals of the random float the initializer stores at +0xB0.</summary>
	public const uint RandomScaleGlobal = 0x00939FC8, RandomDivisorGlobal = 0x00939FCC;

	/// <summary>The view check arguments the draw slot passes (400.0f and 20.0f).</summary>
	public const uint ViewRangeBits = 0x43C80000, ViewHeightBits = 0x41A00000;

	/// <summary>The offset of the fade state and alpha.</summary>
	public const uint StateOffset = 0x90;

	/// <summary>The 0x006703C4 fade step: state 0 waits for flag four (then state 2), state 2 raises the alpha (+0x94) to 1.0 and becomes 3, state 1 lowers it to 0 and becomes 0, other states wait for flag two (then state 1).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006703C4)]
	public static void StepFade(uint instance, INativeMemory memory)
	{
		uint state = memory.ReadUInt32(instance + StateOffset);
		if (state == 0)
		{
			if (SceneDecorationAreaState.HasFlagFour(memory) != 0)
				memory.WriteUInt32(instance + StateOffset, 2);
			return;
		}

		if (state == 2)
		{
			double sum = (double)SceneDecorationAreaState.ReadSingle(memory, RaiseStepGlobal) + SceneDecorationAreaState.ReadSingle(memory, instance + StateOffset + 4);
			if (sum >= SceneDecorationAreaState.ReadSingle(memory, RaiseLimitGlobal))
			{
				memory.WriteUInt32(instance + StateOffset, 3);
				SceneDecorationAreaState.WriteSingle(memory, instance + StateOffset + 4, 1.0f);
				return;
			}

			SceneDecorationAreaState.WriteSingle(memory, instance + StateOffset + 4, (float)sum);
			return;
		}

		if (state == 1)
		{
			double sum = (double)SceneDecorationAreaState.ReadSingle(memory, LowerStepGlobal) + SceneDecorationAreaState.ReadSingle(memory, instance + StateOffset + 4);
			if (sum > SceneDecorationAreaState.ReadSingle(memory, LowerLimitGlobal))
			{
				SceneDecorationAreaState.WriteSingle(memory, instance + StateOffset + 4, (float)sum);
				return;
			}

			memory.WriteUInt32(instance + StateOffset, 0);
			memory.WriteUInt32(instance + StateOffset + 4, 0);
			return;
		}

		if (SceneDecorationAreaState.HasFlagTwo(memory) != 0)
			memory.WriteUInt32(instance + StateOffset, 1);
	}

	/// <summary>The 0x00670478 draw slot: when the view check (vtable slot 9, with 400.0f and 20.0f) passes and the state is not 0, selects the texture list at +0xC8 and draws the model.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670478)]
	public static void Draw(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
		if (host.CheckInView(function, instance, ViewRangeBits, ViewHeightBits) == 0)
			return;
		if (memory.ReadUInt32(instance + StateOffset) == 0)
			return;
		host.SelectTextureList(memory.ReadUInt32(instance + 0xC8));
		DrawModel(instance, memory, host);
	}

	/// <summary>The 0x006704B0 model draw: pushes a transformation, translates to +0x38, rotates about Y by +0x60 and about X by -0x2000, scales by the alpha unless the state is 3, draws the part of the shared model and pops it.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006704B0)]
	public static void DrawModel(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		host.PushTransformation();
		host.TranslateTransformation(instance + 0x38);
		host.RotateTransformationY(memory.ReadUInt32(instance + 0x60));
		host.RotateTransformationX(0xFFFFE000);
		if (memory.ReadUInt32(instance + StateOffset) != 3)
		{
			uint alpha = memory.ReadUInt32(instance + StateOffset + 4);
			host.ScaleTransformation(alpha, alpha, alpha);
		}

		uint part = host.GetModelPart(memory.ReadUInt32(ModelGlobal), 0);
		host.DrawModelPart(memory.ReadUInt32(instance + 0xC4), part, memory.ReadUInt32(instance + 0xB0));
		host.PopTransformation();
	}

	/// <summary>The 0x00670518 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00670518)]
	public static uint Create(uint spawn, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x00670594 constructor (thiscall, parent and spawn record, ret 8): copies the position (+0x38) and the fields at +0x5C..+0x70 from the spawn record, starts in state 0 when the area filter passes and in state 3 otherwise
	/// with alpha 1.0, takes the model entries at +0xC4 and +0xC8 (entry 1 when the spawn record's +0x30 is positive, else entry 0) and runs the field initializer. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00670594)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(spawn + 0xC));
		memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(spawn + 0x10));
		memory.WriteUInt32(instance + 0x40, memory.ReadUInt32(spawn + 0x14));
		memory.WriteUInt32(instance + 0x5C, memory.ReadUInt32(spawn + 0x18));
		memory.WriteUInt32(instance + 0x60, memory.ReadUInt32(spawn + 0x1C));
		memory.WriteUInt32(instance + 0x64, memory.ReadUInt32(spawn + 0x20));
		memory.WriteUInt32(instance + 0x68, memory.ReadUInt32(spawn + 0x24));
		memory.WriteUInt32(instance + 0x6C, memory.ReadUInt32(spawn + 0x28));
		memory.WriteUInt32(instance + 0x70, memory.ReadUInt32(spawn + 0x2C));
		memory.WriteUInt32(instance + StateOffset, SceneDecorationAreaState.HasFilteredArea(memory) != 0 ? 0u : 3u);
		memory.WriteUInt32(instance + StateOffset + 4, 0x3F800000);
		uint entry = (int)memory.ReadUInt32(spawn + 0x30) > 0 ? 1u : 0u;
		memory.WriteUInt32(instance + 0xC4, host.GetModelEntryFirst(memory.ReadUInt32(ModelGlobal), entry));
		memory.WriteUInt32(instance + 0xC8, host.GetModelEntrySecond(memory.ReadUInt32(ModelGlobal), entry));
		InitializeDrift(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00670774 initializer: copies the position into +0x98..+0xA0, clears the fields at +0xA4, +0xA8, +0xAC, +0xB8, +0xC0, +0xC1 and +0xBE, sets +0xBC to 30 and stores a random float at +0xB0
	/// (rand divided by 0x00939FCC and multiplied by 0x00939FC8).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670774)]
	public static void InitializeDrift(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt32(instance + 0x98, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x9C, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0xA8, 0);
		memory.WriteUInt32(instance + 0xA0, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0xAC, 0);
		int random = host.Random();
		memory.WriteUInt32(instance + 0xB8, 0);
		double scaled = (double)random / SceneDecorationAreaState.ReadSingle(memory, RandomDivisorGlobal) * SceneDecorationAreaState.ReadSingle(memory, RandomScaleGlobal);
		SceneDecorationAreaState.WriteSingle(memory, instance + 0xB0, (float)scaled);
		memory.WriteByte(instance + 0xC0, 0);
		memory.WriteByte(instance + 0xC1, 0);
		memory.WriteUInt16(instance + 0xBC, 0x1E);
		memory.WriteUInt16(instance + 0xBE, 0);
	}

	/// <summary>The 0x006706F0 loader: allocates the shared model object (0x440 bytes), constructs it from its archive name and stores it in the global (zero when the allocation fails).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006706F0)]
	public static void CreateSharedModel(INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint model = host.AllocateModelObject(ModelSize);
		if (model != 0)
			host.ConstructModelObject(model, 1, ModelName, 0, 0, 0);
		memory.WriteUInt32(ModelGlobal, model);
	}

	/// <summary>The 0x006706D0 release: when the shared model object exists, deletes it and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006706D0)]
	public static void ReleaseSharedModel(INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint model = memory.ReadUInt32(ModelGlobal);
		if (model == 0)
			return;
		host.DeleteModelObject(model, 1);
		memory.WriteUInt32(ModelGlobal, 0);
	}
}

/// <summary>
/// The area twelve fade object (vtable <c>0x00B35C80</c>, 0xD0 bytes): a motion map object whose fade (state +0xC8, alpha +0xCC) follows whether the area filter reports area 12 (areas 12 and 13 count as 12).
/// </summary>
public static class AreaTwelveFadeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35C80;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD0;

	/// <summary>The area the object fades in for.</summary>
	public const uint WantedArea = 0xC;

	/// <summary>The global holding the type name the constructor copies to +4.</summary>
	public const uint TypeNameGlobal = 0x009C96D8;

	/// <summary>The globals holding the shared model object, its texture list and the archive name it is built from.</summary>
	public const uint ModelGlobal = 0x00A8FDC0, TextureListGlobal = 0x00A8FDBC, ModelName = 0x009C96C8;

	/// <summary>The kind the shared model object is constructed with.</summary>
	public const uint ModelKind = 5;

	/// <summary>The vtable slot 5 address the constructor reads the spawn record function from.</summary>
	public const uint SpawnFunctionSlot = 0x00B35C94;

	/// <summary>The fade increments and limits (raise step, raise limit, lower step, lower limit).</summary>
	public const uint RaiseStepGlobal = 0x0093A0E4, RaiseLimitGlobal = 0x0093A0E0, LowerStepGlobal = 0x0093A0EC, LowerLimitGlobal = 0x0093A0E8;

	/// <summary>The offset of the fade state; the alpha follows it.</summary>
	public const uint StateOffset = 0xC8;

	/// <summary>The 0x00670800 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670800)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISceneDecorationFadeHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00670824 destructor: stores the vtable and runs the motion map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670824)]
	public static void Destroy(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionBase(instance);
	}

	/// <summary>The 0x00670894 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00670894)]
	public static uint Create(uint spawn, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(HoverDriftDrawObject.ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x00670910 constructor (thiscall, parent and spawn record, ret 8): runs the motion map object constructor, stores the vtable and type name, applies the spawn record through vtable slot 5, starts in state 0 unless
	/// the area is 12 (then 3) with alpha 1.0, and takes the texture list (+0x24) and the model's entry (+0x34) from the shared globals. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00670910)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		host.ConstructMotionBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnFunctionSlot), instance, spawn);
		memory.WriteUInt32(instance + StateOffset, ClassifyArea(memory) != WantedArea ? 0u : 3u);
		uint model = memory.ReadUInt32(ModelGlobal);
		uint textureList = memory.ReadUInt32(TextureListGlobal);
		memory.WriteUInt32(instance + StateOffset + 4, 0x3F800000);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 8));
		memory.WriteUInt32(instance + 0x24, textureList);
		return instance;
	}

	/// <summary>The 0x006709D0 update slot: reads the display flag (ignored), then steps the fade towards the area 12 test.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006709D0)]
	public static void Update(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		host.ReadDisplayFlag();
		SceneDecorationAreaState.StepFade(instance, StateOffset, RaiseStepGlobal, RaiseLimitGlobal, LowerStepGlobal, LowerLimitGlobal, () => ClassifyArea(memory) == WantedArea, memory);
	}

	/// <summary>The 0x00670A90 classifier: the area filter result, with 12 and 13 both reported as 12.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The classified area.</returns>
	[Original(0x00670A90)]
	public static uint ClassifyArea(INativeMemory memory)
	{
		uint area = SceneDecorationAreaState.FilterArea(memory);
		return (int)area >= 12 && (int)area <= 13 ? 12u : area;
	}

	/// <summary>The 0x00670AA8 loader: allocates the shared model object (0x440 bytes), constructs it from its archive name, stores it in its global (zero when the allocation fails) and copies the first texture list into <see cref="TextureListGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670AA8)]
	public static void CreateSharedModel(INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint model = host.AllocateModelObject(HoverDriftDrawObject.ModelSize);
		if (model != 0)
			host.ConstructModelObject(model, ModelKind, ModelName, 0, 0, 0);
		memory.WriteUInt32(ModelGlobal, model);
		memory.WriteUInt32(TextureListGlobal, SceneDecorationAreaState.GetTextureList(memory));
	}

	/// <summary>The 0x00670874 release: when the shared model object exists, deletes it and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670874)]
	public static void ReleaseSharedModel(INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint model = memory.ReadUInt32(ModelGlobal);
		if (model == 0)
			return;
		host.DeleteModelObject(model, 1);
		memory.WriteUInt32(ModelGlobal, 0);
	}
}

/// <summary>
/// The area five fade object (vtable <c>0x00B35D50</c>, 0xD0 bytes): a motion map object that fades in when the area filter reports area 5, and draws its model with the alpha as a uniform scale.
/// </summary>
public static class AreaFiveFadeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35D50;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD0;

	/// <summary>The area the object fades in for.</summary>
	public const uint WantedArea = 5;

	/// <summary>The global holding the type name the constructor copies to +4.</summary>
	public const uint TypeNameGlobal = 0x009C96F4;

	/// <summary>The globals holding the shared model object, its texture list and the archive name it is built from.</summary>
	public const uint ModelGlobal = 0x00A8FDD0, TextureListGlobal = 0x00A8FDCC, ModelName = 0x009C96E4;

	/// <summary>The kind the shared model object is constructed with.</summary>
	public const uint ModelKind = 5;

	/// <summary>The vtable slot 5 address the constructor reads the spawn record function from.</summary>
	public const uint SpawnFunctionSlot = 0x00B35D64;

	/// <summary>The fade increments and limits (raise step, raise limit, lower step, lower limit).</summary>
	public const uint RaiseStepGlobal = 0x0093A134, RaiseLimitGlobal = 0x0093A130, LowerStepGlobal = 0x0093A13C, LowerLimitGlobal = 0x0093A138;

	/// <summary>The offset of the fade state; the alpha follows it.</summary>
	public const uint StateOffset = 0xC8;

	/// <summary>The 0x00670B3C deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670B3C)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISceneDecorationFadeHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00670B60 destructor: stores the vtable and runs the motion map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670B60)]
	public static void Destroy(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionBase(instance);
	}

	/// <summary>The 0x00670BD0 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00670BD0)]
	public static uint Create(uint spawn, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(HoverDriftDrawObject.ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x00670C4C constructor (thiscall, parent and spawn record, ret 8): runs the motion map object constructor, stores the vtable and type name, applies the spawn record through vtable slot 5, starts in state 0 unless
	/// the area filter reports 5 (then 3) with alpha 1.0, and takes the texture list (+0x24) and the model's entry (+0x34) from the shared globals. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00670C4C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		host.ConstructMotionBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnFunctionSlot), instance, spawn);
		memory.WriteUInt32(instance + StateOffset, SceneDecorationAreaState.FilterArea(memory) != WantedArea ? 0u : 3u);
		uint model = memory.ReadUInt32(ModelGlobal);
		uint textureList = memory.ReadUInt32(TextureListGlobal);
		memory.WriteUInt32(instance + StateOffset + 4, 0x3F800000);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 8));
		memory.WriteUInt32(instance + 0x24, textureList);
		return instance;
	}

	/// <summary>The 0x00670D08 update slot: steps the fade towards the area 5 test.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00670D08)]
	public static void Update(uint instance, INativeMemory memory) =>
		SceneDecorationAreaState.StepFade(instance, StateOffset, RaiseStepGlobal, RaiseLimitGlobal, LowerStepGlobal, LowerLimitGlobal, () => SceneDecorationAreaState.FilterArea(memory) == WantedArea, memory);

	/// <summary>
	/// The 0x00670DBC draw slot: does nothing while the state is 0 or the texture list is missing; otherwise, when the view check (vtable slot 9, with the dwords at +0xC0 and +0xC4) passes, draws the model node at +0x34 with the texture
	/// list at +0x24, translated to +0x38, rotated about Y by +0x60 and scaled by the alpha unless the state is 3.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670DBC)]
	public static void Draw(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		if (memory.ReadUInt32(instance + StateOffset) == 0)
			return;
		if (memory.ReadUInt32(TextureListGlobal) == 0)
			return;
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
		if (host.CheckInView(function, instance, memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)) == 0)
			return;
		host.DisableRenderState();
		host.SelectTextureList(memory.ReadUInt32(instance + 0x24));
		host.PushTransformation();
		host.TranslateTransformation(instance + 0x38);
		host.RotateTransformationY(memory.ReadUInt32(instance + 0x60));
		if (memory.ReadUInt32(instance + StateOffset) != 3)
		{
			uint alpha = memory.ReadUInt32(instance + StateOffset + 4);
			host.ScaleTransformation(alpha, 0x3F800000, alpha);
		}

		host.DrawModelNode(memory.ReadUInt32(instance + 0x34));
		host.PopTransformation();
		host.EnableRenderState();
	}

	/// <summary>The 0x00670E40 loader: allocates the shared model object (0x440 bytes), constructs it from its archive name, stores it in its global (zero when the allocation fails) and copies the first texture list into <see cref="TextureListGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670E40)]
	public static void CreateSharedModel(INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint model = host.AllocateModelObject(HoverDriftDrawObject.ModelSize);
		if (model != 0)
			host.ConstructModelObject(model, ModelKind, ModelName, 0, 0, 0);
		memory.WriteUInt32(ModelGlobal, model);
		memory.WriteUInt32(TextureListGlobal, SceneDecorationAreaState.GetTextureList(memory));
	}

	/// <summary>The 0x00670BB0 release: when the shared model object exists, deletes it and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670BB0)]
	public static void ReleaseSharedModel(INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint model = memory.ReadUInt32(ModelGlobal);
		if (model == 0)
			return;
		host.DeleteModelObject(model, 1);
		memory.WriteUInt32(ModelGlobal, 0);
	}
}

/// <summary>
/// The model segment cycle object (vtable <c>0x00B35DF8</c>, 0x24 bytes): holds an array of 0x6C byte segment entries whose frame cycles with the global timer at 0x00A9C4EC, and draws them with the segment texture list.
/// </summary>
public static class ModelSegmentCycleObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35DF8;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x24;

	/// <summary>The size of one segment entry.</summary>
	public const uint EntrySize = 0x6C;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the type name the constructor copies to +4.</summary>
	public const uint TypeNameGlobal = 0x009C96F8;

	/// <summary>The global holding the one object the factory builds.</summary>
	public const uint InstanceGlobal = 0x00A8FDE0;

	/// <summary>The global timer the frame is derived from.</summary>
	public const uint TimerGlobal = 0x00A9C4EC;

	/// <summary>The table of ten 16 byte position records the frame selects from, and the specification of the segment table.</summary>
	public const uint PositionTable = 0x0093A260, SegmentSpecification = 0x0093A408;

	/// <summary>The size of the position table in bytes.</summary>
	public const uint PositionTableSize = 0xA0;

	/// <summary>The 0x00670ED4 deleting destructor (thiscall, flags, ret 4): stores the vtable, frees the blocks at +0x68 of every entry and then the entry array, releases the singleton object, runs the base destructor and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00670ED4)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint entries = memory.ReadUInt32(instance + 0x20);
		memory.WriteUInt32(instance, Vtable);
		if (entries != 0)
		{
			int count = (int)memory.ReadUInt32(instance + 0x1C);
			uint entry = entries;
			for (int index = 0; index < count; index++)
			{
				uint block = memory.ReadUInt32(entry + 0x68);
				if (block != 0)
				{
					host.FreeBlock(block);
					memory.WriteUInt32(entry + 0x68, 0);
					count = (int)memory.ReadUInt32(instance + 0x1C);
				}

				entry += EntrySize;
			}

			host.FreeBlock(memory.ReadUInt32(instance + 0x20));
			memory.WriteUInt32(instance + 0x20, 0);
		}

		uint singleton = memory.ReadUInt32(InstanceGlobal);
		if (singleton != 0)
		{
			ushort word = memory.ReadUInt16(singleton + 8);
			memory.WriteUInt32(InstanceGlobal, 0);
			memory.WriteUInt16(singleton + 8, (ushort)(word | 1));
		}

		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The 0x00671050 update slot: for each entry with more than one frame record (the word at +0x62), takes the timer modulo the dword at +0x64 (a zero divisor faults, as in the original) and walks the records
	/// at +0x68 from the last to the first, setting the byte at +0x61 from every record whose threshold is above the remainder. When the byte changed, stores 1 at +0x60 when its tens are positive and picks the
	/// position record for its units (clamped to 0..8) into +0x0C/+0x10/+0x24/+0x28/+0x3C/+0x40/+0x54/+0x58.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00671050)]
	public static void Update(uint instance, INativeMemory memory)
	{
		uint entries = memory.ReadUInt32(instance + 0x20);
		if (entries == 0)
			return;
		int count = (int)memory.ReadUInt32(instance + 0x1C);
		if (count <= 0)
			return;
		uint entry = entries;
		for (int index = 0; index < count; index++, entry += EntrySize)
		{
			int frames = (short)memory.ReadUInt16(entry + 0x62);
			if (frames <= 1)
				continue;
			sbyte previous = (sbyte)memory.ReadByte(entry + 0x61);
			uint remainder = memory.ReadUInt32(TimerGlobal) % memory.ReadUInt32(entry + 0x64);
			uint records = memory.ReadUInt32(entry + 0x68);
			sbyte current = previous;
			for (int record = frames - 1; record >= 0; record--)
			{
				uint threshold = (uint)(int)(short)memory.ReadUInt16(records + (uint)(record * 4) + 2);
				if (remainder < threshold)
				{
					current = (sbyte)memory.ReadUInt16(records + (uint)(record * 4));
					memory.WriteByte(entry + 0x61, (byte)current);
				}
			}

			if (current == previous)
				continue;
			int value = (sbyte)memory.ReadByte(entry + 0x61);
			int tens = value / 10;
			int units = value - tens * 10;
			memory.WriteByte(entry + 0x60, (byte)((sbyte)tens > 0 ? 1 : 0));
			if (units < 0)
				units = 0;
			if (units > 8)
				units = 8;
			uint position = PositionTable + (uint)(units * 16);
			uint first = memory.ReadUInt32(position);
			uint second = memory.ReadUInt32(position + 4);
			uint third = memory.ReadUInt32(position + 8);
			uint fourth = memory.ReadUInt32(position + 12);
			memory.WriteUInt32(entry + 0x0C, first);
			memory.WriteUInt32(entry + 0x10, second);
			memory.WriteUInt32(entry + 0x24, first);
			memory.WriteUInt32(entry + 0x28, fourth);
			memory.WriteUInt32(entry + 0x3C, third);
			memory.WriteUInt32(entry + 0x40, second);
			memory.WriteUInt32(entry + 0x54, third);
			memory.WriteUInt32(entry + 0x58, fourth);
		}
	}

	/// <summary>The 0x006711B8 draw slot: when the segment texture list and the entries exist, draws every entry with the texture slot at +0x60 under a pushed transformation.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006711B8)]
	public static void Draw(uint instance, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		if (memory.ReadUInt32(SceneDecorationAreaState.SegmentTextureListGlobal) == 0)
			return;
		if (memory.ReadUInt32(instance + 0x1C) == 0)
			return;
		host.DisableRenderState();
		host.ResetViewState();
		host.PushTransformation();
		host.SelectTextureList(memory.ReadUInt32(SceneDecorationAreaState.SegmentTextureListGlobal));
		uint entry = memory.ReadUInt32(instance + 0x20);
		for (int index = 0; index < (int)memory.ReadUInt32(instance + 0x1C); index++)
		{
			host.SelectTextureSlot((uint)(sbyte)memory.ReadByte(entry + 0x60));
			host.DrawSegmentRecord(entry, 4, 1);
			entry += EntrySize;
		}

		host.PopTransformation();
		host.EnableRenderState();
	}

	/// <summary>The 0x00671268 factory (cdecl): returns the existing object, or allocates one, constructs it with the parent global and stores it in <see cref="InstanceGlobal"/> (zero when the allocation fails).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address, or 0.</returns>
	[Original(0x00671268)]
	public static uint Create(INativeMemory memory, ISceneDecorationFadeHost host)
	{
		uint existing = memory.ReadUInt32(InstanceGlobal);
		if (existing != 0)
			return existing;
		uint instance = host.Allocate(Size);
		if (instance != 0)
			Construct(instance, memory.ReadUInt32(ParentGlobal), memory, host);
		memory.WriteUInt32(InstanceGlobal, instance);
		return instance;
	}

	/// <summary>The 0x006712F0 constructor (thiscall, parent, ret 4): runs the base constructor, stores the vtable and type name, clears the entry count (+0x1C) and array (+0x20), then loads the segment table and, when it exists, builds the entries from it and frees it. Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006712F0)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, ISceneDecorationFadeHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		memory.WriteUInt32(instance + 0x20, 0);
		memory.WriteUInt32(instance + 0x1C, 0);
		uint table = host.LoadSegmentTable(SegmentSpecification, out uint count);
		if (table != 0)
		{
			host.ApplySegmentTable(instance, table, count);
			host.FreeBuffer(table);
		}

		return instance;
	}
}
