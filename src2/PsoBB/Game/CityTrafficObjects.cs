using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>A point as three raw float dwords, the shape the pose and vector callees of the city traffic read and write.</summary>
public struct CityTrafficPoint
{
	/// <summary>The raw X float.</summary>
	public uint X;

	/// <summary>The raw Y float.</summary>
	public uint Y;

	/// <summary>The raw Z float.</summary>
	public uint Z;
}

/// <summary>
/// The native callees of the city traffic (the five lanes of vehicles on vtables <c>0x00B2F3A0</c> and <c>0x00B2F3B0</c>, drawn from
/// <c>bm_obj_city_common.GVM</c>) and of the city door objects (vtables <c>0x00B2F6A0</c> to <c>0x00B2F880</c>).
/// </summary>
public interface ICityTrafficHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from a vtable) with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a descriptor (thiscall, five arguments; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint kind, uint descriptor);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008009DC: loads the texture list with the given name (cdecl, one argument).</summary>
	uint LoadTextureList(uint name);

	/// <summary>0x00829DE0: unbinds the texture list in <c>ecx</c>.</summary>
	void UnbindTextureList(uint list);

	/// <summary>0x0082E960: frees a texture list (cdecl, one argument).</summary>
	void FreeTextureList(uint list);

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008173B4: whether the task in <c>ecx</c> still has all its parents unqueued for destruction (thiscall).</summary>
	uint IsTaskLive(uint instance);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Random();

	/// <summary>0x007BA278: the constructor of the vehicle base, given the manager (thiscall, one argument, ret 4).</summary>
	void ConstructVehicleBase(uint instance, uint manager);

	/// <summary>0x00644F58: initializes the vehicle's pose from its lane and type (thiscall).</summary>
	void InitializeVehicle(uint instance);

	/// <summary>0x0044BBAC: the deleting destructor of a lane model (thiscall, one argument, ret 4).</summary>
	void DeleteLaneModel(uint instance, int flags);

	/// <summary>0x006494A0: returns the lane archive object (cdecl, one argument).</summary>
	uint GetLaneArchive(uint lanes);

	/// <summary>0x006494AC: returns the lane texture list (cdecl, one argument).</summary>
	uint GetLaneTextures(uint lanes);

	/// <summary>0x0052D584: constructs the lane model at <paramref name="instance"/> from a model (thiscall, two arguments, ret 8).</summary>
	void ConstructLaneModel(uint instance, uint model, uint flag);

	/// <summary>0x0052DDAC: shifts the texture coordinates of the model in <c>ecx</c> by two offsets (thiscall, two arguments, ret 8).</summary>
	void ShiftModelTexture(uint model, int first, int second);

	/// <summary>0x008304C8: sets the frame the motion in <c>ecx</c> is posed at (one raw float argument, ret 4).</summary>
	void SetMotionFrame(uint motion, uint frame);

	/// <summary>0x0082FACC: writes the model's pose point at <c>edx</c> and two further records through the three stack pointers (ret 0xC).</summary>
	void GetPosedPoint(uint model, out CityTrafficPoint point);

	/// <summary>0x0082F9C4: subtracts <paramref name="right"/> from the point in <c>ecx</c>, components in place (<c>edx</c> holds the right operand).</summary>
	void SubtractPoint(ref CityTrafficPoint left, in CityTrafficPoint right);

	/// <summary>0x00782868: the length of the vector, returned in <c>st(0)</c> (cdecl, one argument).</summary>
	float PointLength(in CityTrafficPoint point);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the Z axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x0082E1E8: draws a model plainly (cdecl, one argument).</summary>
	void DrawModelPlain(uint model);

	/// <summary>0x00831758: draws a chunk model (model in <c>ecx</c>).</summary>
	void DrawChunkModel(uint model);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x00814298: plays a sound at a position (cdecl, four arguments).</summary>
	void PlaySound(uint sound, uint position, uint first, uint second);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint argument);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template record of eleven dwords (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, ReadOnlySpan<uint> record, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007A7C2C: releases the handle stored at <paramref name="address"/> (stdcall, one argument).</summary>
	void ReleaseHandle(uint address);

	/// <summary>0x007BA1F0: the destructor of the base of the <c>0x00B2F880</c> object (thiscall).</summary>
	void DestroyHandleHolderBase(uint instance);

	/// <summary>0x006462D4: the constructor of the second door variant (thiscall, two arguments, ret 8).</summary>
	void ConstructSecondVariant(uint instance, uint parent, uint spawn);
}

/// <summary>Reads and writes the floats and record tables the city objects share.</summary>
internal static class CityTrafficMemory
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	public static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>The truncating <c>fistp</c> with the round-toward-zero control word: out-of-range values and NaN give the integer indefinite.</summary>
	public static int TruncateToInt(double value) =>
		double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)Math.Truncate(value);

	/// <summary>The <c>fistp</c> with the round-down control word: out-of-range values and NaN give the integer indefinite.</summary>
	public static int FloorToInt(double value) =>
		double.IsNaN(value) || value >= 2147483648.0 || value < -2147483648.0 ? int.MinValue : (int)Math.Floor(value);

	/// <summary>The <c>fild</c> of a signed count plus the unsigned-conversion table entry the compiler adds for a negative one.</summary>
	public static float CountToFloat(int count) => (float)((double)count + (count < 0 ? 4294967296.0 : 0.0));
}

/// <summary>
/// The model archive, texture list and per-lane tables the city traffic shares (<c>bm_obj_city_common.GVM</c> and its archive), held in
/// globals at <c>0x00A8F3E4..0x00A8F434</c>.
/// </summary>
public static class CityTrafficResources
{
	/// <summary>The global holding the lane archive.</summary>
	public const uint LaneArchiveGlobal = 0x00A8F3E4;

	/// <summary>The global holding the lane texture list.</summary>
	public const uint LaneTexturesGlobal = 0x00A8F3E8;

	/// <summary>The first of the five lane model globals.</summary>
	public const uint LaneModelsGlobal = 0x00A8F3EC;

	/// <summary>The first of the five per-lane frames-per-length ratios.</summary>
	public const uint LaneRatioGlobal = 0x00A8F400;

	/// <summary>The first of the five per-lane path lengths.</summary>
	public const uint LaneLengthGlobal = 0x00A8F414;

	/// <summary>The global holding the texture list.</summary>
	public const uint TexturesGlobal = 0x00A8F430;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F434;

	/// <summary>The table of the motion index of each lane.</summary>
	public const uint LaneMotionTable = 0x009355D4;

	/// <summary>The table of the model index of each vehicle type.</summary>
	public const uint ModelTable = 0x009355C0;

	/// <summary>The table of the chunk model index of each vehicle type.</summary>
	public const uint ChunkModelTable = 0x0093558C;

	/// <summary>The table of the lane archive model index of each vehicle type.</summary>
	public const uint LaneModelTable = 0x00935578;

	/// <summary>The descriptor of the archive.</summary>
	public const uint ArchiveDescriptor = 0x009C70D4;

	/// <summary>The name of the texture list.</summary>
	public const uint TextureListName = 0x00935954;

	private const int ArchiveSize = 0x440;
	private const int LaneModelSize = 0x14;
	private const double FrameStep = 0.5;

	/// <summary>The 0x00645AE8 accessor (cdecl, one argument): the model record of an archive index, <c>[[archive + 0x42C] + index * 16 + 8]</c>.</summary>
	[Original(0x00645AE8)]
	public static uint GetModel(uint index, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return memory.ReadUInt32(unchecked(memory.ReadUInt32(archive + 0x42C) + index * 16 + 8));
	}

	/// <summary>The 0x00645B00 accessor (cdecl, one argument): the motion of an archive index, <c>[[archive + 0x430] + index * 8 + 4]</c>.</summary>
	[Original(0x00645B00)]
	public static uint GetMotion(uint index, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return memory.ReadUInt32(unchecked(memory.ReadUInt32(archive + 0x430) + index * 8 + 4));
	}

	/// <summary>The 0x00645B18 loader: constructs the archive from its descriptor and loads the texture list, storing both in their globals.</summary>
	[Original(0x00645B18)]
	public static void Load(INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, ArchiveDescriptor);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureList(TextureListName));
	}

	/// <summary>The 0x00645AA4 release: unbinds and frees the texture list, then deletes the archive, clearing both globals.</summary>
	[Original(0x00645AA4)]
	public static void Release(INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.UnbindTextureList(textures);
			host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
			host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x00645884 lane setup: for each of the five lanes, poses the lane motion every half frame and sums the distance the pose point
	/// moves, storing the frames-per-length ratio and the length; then clears the lane globals and builds the lane archive, textures and
	/// the five lane models.
	/// </summary>
	[Original(0x00645884)]
	public static void Initialize(INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint lane = 0; lane < 5; lane++)
		{
			uint motion = GetMotion(memory.ReadUInt32(LaneMotionTable + lane * 4), memory);
			float length = 0.0f;
			float frames = CityTrafficMemory.CountToFloat(unchecked((int)memory.ReadUInt32(motion + 4) - 1));
			host.SetMotionFrame(motion, 0);
			host.GetPosedPoint(GetModel(memory.ReadUInt32(ModelTable + lane * 4), memory), out CityTrafficPoint previous);
			float frame = (float)FrameStep;
			// The loop runs while the next frame is below the last one; an unordered compare also runs it.
			if (!(FrameStep >= frames))
			{
				bool again;
				do
				{
					host.SetMotionFrame(motion, BitConverter.SingleToUInt32Bits(frame));
					host.GetPosedPoint(GetModel(memory.ReadUInt32(ModelTable + lane * 4), memory), out CityTrafficPoint current);
					host.SubtractPoint(ref previous, in current);
					length = (float)((double)host.PointLength(in previous) + length);
					double next = (double)frame + FrameStep;
					again = !(next >= frames);
					frame = (float)next;
					previous = current;
				}
				while (again);
			}
			CityTrafficMemory.WriteSingle(memory, LaneLengthGlobal + lane * 4, length);
			CityTrafficMemory.WriteSingle(memory, LaneRatioGlobal + lane * 4, (float)((double)frames / length));
		}
		for (uint offset = 0; offset < 7 * 4; offset += 4)
			memory.WriteUInt32(LaneArchiveGlobal + offset, 0);
		uint archive = host.GetLaneArchive(2);
		memory.WriteUInt32(LaneArchiveGlobal, archive);
		if (archive == 0)
			return;
		memory.WriteUInt32(LaneTexturesGlobal, host.GetLaneTextures(2));
		for (uint lane = 0; lane < 5; lane++)
		{
			uint model = host.New(LaneModelSize);
			if (model != 0)
			{
				uint records = memory.ReadUInt32(memory.ReadUInt32(LaneArchiveGlobal) + 0x42C);
				host.ConstructLaneModel(model, memory.ReadUInt32(unchecked(records + memory.ReadUInt32(LaneModelTable + lane * 4) * 16 + 8)), 1);
			}
			memory.WriteUInt32(LaneModelsGlobal + lane * 4, model);
		}
	}
}

/// <summary>The manager of the five vehicle lanes (vtable <c>0x00B2F3A0</c>): spawns vehicles on a random timer and prunes the dead ones.</summary>
public static class CityTrafficManager
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B2F3A0;

	/// <summary>The global holding the task list the constructor stores at +4.</summary>
	public const uint TaskListGlobal = 0x009C7024;

	/// <summary>The vtable of the vehicles the manager spawns.</summary>
	public const uint VehicleVtable = 0x00B2F3B0;

	/// <summary>The global holding the task list the spawned vehicles store at +4.</summary>
	public const uint VehicleTaskListGlobal = 0x009C7028;

	/// <summary>The size of a vehicle.</summary>
	public const int VehicleSize = 0xAC;

	private const double RandomRange = 32768.0;

	/// <summary>
	/// The 0x006454A8 constructor (thiscall, one argument, ret 4): runs the task base constructor with the parent, stores the vtable and task
	/// list, sets the spawn counter to 20 and clears the five lane records. Returns the manager.
	/// </summary>
	[Original(0x006454A8)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TaskListGlobal));
		memory.WriteUInt32(instance + 0x1C, 0);
		memory.WriteUInt32(instance + 0x20, 0);
		memory.WriteUInt32(instance + 0x24, 0x14);
		for (uint offset = 0x28; offset < 0x78; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
		return instance;
	}

	/// <summary>The 0x00645478 release: deletes the five lane models from the last to the first, clearing each global.</summary>
	[Original(0x00645478)]
	public static void DeleteLaneModels(INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (int lane = 4; lane >= 0; lane--)
		{
			uint address = CityTrafficResources.LaneModelsGlobal + (uint)(lane * 4);
			uint model = memory.ReadUInt32(address);
			if (model == 0)
				continue;
			host.DeleteLaneModel(model, 1);
			memory.WriteUInt32(address, 0);
		}
	}

	/// <summary>
	/// The 0x006454FC step: for each lane record (timer at +0x28, count at +0x2C, vehicle pointers from +0x30), drops the vehicles that are no
	/// longer live and, while the lane holds fewer than two, counts the timer down and spawns a vehicle with a random type and speed when it
	/// runs out.
	/// </summary>
	[Original(0x006454FC)]
	public static void Update(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint lane = 0; lane < 5; lane++)
		{
			uint group = instance + lane * 16;
			int timer = unchecked((int)memory.ReadUInt32(group + 0x28));
			int count = unchecked((int)memory.ReadUInt32(group + 0x2C));
			int index = 0;
			if (count > 0)
			{
				while (true)
				{
					uint vehicle = memory.ReadUInt32(group + 0x30 + (uint)index * 4);
					if (vehicle != 0 && host.IsTaskLive(vehicle) != 0)
					{
						index++;
						if (index >= count)
							break;
						continue;
					}
					count--;
					for (int shift = index; shift < count; shift++)
						memory.WriteUInt32(group + 0x30 + (uint)shift * 4, memory.ReadUInt32(group + 0x34 + (uint)shift * 4));
					memory.WriteUInt32(group + 0x30 + (uint)count * 4, 0);
					if (index >= count)
						break;
				}
			}
			bool spawn = false;
			if (count < 2)
			{
				timer--;
				spawn = timer <= 0;
			}
			if (spawn)
			{
				timer = CityTrafficMemory.TruncateToInt((double)host.Random() / RandomRange * 720.0 + 180.0);
				int type = ChooseType(instance, lane, memory, host);
				float speed = (float)(((double)host.Random() / RandomRange * 3.0 + 2.0) * CityTrafficMemory.ReadSingle(memory, CityTrafficResources.LaneRatioGlobal + lane * 4));
				if (count > 0)
				{
					uint last = memory.ReadUInt32(group + 0x2C + (uint)count * 4);
					if ((double)CityTrafficMemory.ReadSingle(memory, CityTrafficResources.LaneLengthGlobal + lane * 4) * 0.5 > CityTrafficMemory.ReadSingle(memory, last + 0x90))
						speed = CityTrafficMemory.ReadSingle(memory, last + 0x94);
				}
				uint created = host.Allocate(VehicleSize);
				if (created != 0)
				{
					host.ConstructVehicleBase(created, instance);
					memory.WriteUInt32(created, VehicleVtable);
					memory.WriteUInt32(created + 0x90, 0);
					memory.WriteUInt32(created + 4, memory.ReadUInt32(VehicleTaskListGlobal));
					memory.WriteUInt32(created + 0x98, lane);
					memory.WriteUInt32(created + 0x9C, unchecked((uint)type));
					CityTrafficMemory.WriteSingle(memory, created + 0x94, speed);
					memory.WriteUInt32(created + 0xA0, 0);
					memory.WriteUInt32(created + 0xA4, 0);
					memory.WriteUInt32(created + 0xA8, 0);
					host.InitializeVehicle(created);
					memory.WriteUInt32(created + 0x64, 0);
				}
				memory.WriteUInt32(group + 0x30 + (uint)count * 4, created);
				count++;
			}
			memory.WriteUInt32(group + 0x2C, unchecked((uint)count));
			memory.WriteUInt32(group + 0x28, unchecked((uint)timer));
		}
	}

	/// <summary>
	/// Picks the vehicle type for a spawn: lane 0 and 1 draw 0..4, the other lanes 1..4. Lanes 1 and 2 also advance the counter at +0x24,
	/// which turns a type 4 into type 2 until it passes 40 and then resets.
	/// </summary>
	private static int ChooseType(uint instance, uint lane, INativeMemory memory, ICityTrafficHost host)
	{
		int type;
		if (lane <= 1)
			type = CityTrafficMemory.FloorToInt((double)host.Random() / RandomRange * 5.0);
		else
			type = CityTrafficMemory.FloorToInt((double)host.Random() / RandomRange * 4.0) + 1;
		if (lane is 1 or 2)
		{
			int counter = unchecked((int)memory.ReadUInt32(instance + 0x24) + 1);
			if (type == 4)
			{
				if (counter >= 0x28)
				{
					memory.WriteUInt32(instance + 0x24, 0);
				}
				else
				{
					memory.WriteUInt32(instance + 0x24, unchecked((uint)counter));
					type = 2;
				}
			}
			else
			{
				memory.WriteUInt32(instance + 0x24, unchecked((uint)counter));
			}
		}
		return type;
	}
}

/// <summary>A vehicle of the city traffic (vtable <c>0x00B2F3B0</c>).</summary>
public static class CityTrafficVehicle
{
	/// <summary>
	/// The 0x00645364 draw: when vtable slot 9 says the vehicle is in view, draws the vehicle model and its chunk model at its position and
	/// angles, then the lane model with the texture offset of the vehicle (the lane texture list temporarily switched to its alternate frame
	/// once the counter at +0xA4 reaches 20).
	/// </summary>
	[Original(0x00645364)]
	public static void Draw(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, 0x24), [0x44480000, 0x42480000]) == 0)
			return;
		host.RestoreRenderState();
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		if (memory.ReadUInt32(instance + 0x9C) != 0)
			host.RotateMatrixZ(0, memory.ReadUInt32(instance + 0x64));
		host.BindTextures(memory.ReadUInt32(CityTrafficResources.TexturesGlobal));
		host.DrawModelPlain(CityTrafficResources.GetModel(memory.ReadUInt32(CityTrafficResources.ModelTable + memory.ReadUInt32(instance + 0x9C) * 4), memory));
		host.DisableRenderState();
		host.DrawChunkModel(CityTrafficResources.GetModel(memory.ReadUInt32(CityTrafficResources.ChunkModelTable + memory.ReadUInt32(instance + 0x9C) * 4), memory));
		if (memory.ReadUInt32(CityTrafficResources.LaneArchiveGlobal) != 0)
		{
			uint textures = memory.ReadUInt32(CityTrafficResources.LaneTexturesGlobal);
			uint list = memory.ReadUInt32(textures);
			uint saved = memory.ReadUInt32(list + 0x20);
			if (unchecked((int)memory.ReadUInt32(instance + 0xA4)) >= 0x14)
				memory.WriteUInt32(list + 0x20, memory.ReadUInt32(list + 8));
			host.BindTextures(textures);
			host.ShiftModelTexture(memory.ReadUInt32(CityTrafficResources.LaneModelsGlobal + memory.ReadUInt32(instance + 0x9C) * 4), (short)memory.ReadUInt16(instance + 0xA0), 0);
			uint laneRecords = memory.ReadUInt32(memory.ReadUInt32(CityTrafficResources.LaneArchiveGlobal) + 0x42C);
			uint index = memory.ReadUInt32(CityTrafficResources.LaneModelTable + memory.ReadUInt32(instance + 0x9C) * 4);
			host.DrawModelPlain(memory.ReadUInt32(unchecked(laneRecords + index * 16 + 8)));
			memory.WriteUInt32(memory.ReadUInt32(memory.ReadUInt32(CityTrafficResources.LaneTexturesGlobal)) + 0x20, saved);
		}
		host.PopMatrix();
		host.RestoreRenderState();
	}
}

/// <summary>
/// The city door objects: the base door on vtable <c>0x00B2F6A0</c> with its record at +0xB8 and state at +0xAC (0 closed, 1 opening,
/// 2 open, 3 closing), and the variants on <c>0x00B2F700</c>, <c>0x00B2F760</c>, <c>0x00B2F7C0</c>, <c>0x00B2F820</c> and <c>0x00B2F880</c>.
/// </summary>
public static class CityDoorObject
{
	/// <summary>The vtable of the base door.</summary>
	public const uint Vtable = 0x00B2F6A0;

	/// <summary>The vtable of the scaled variant the 0x0064607C constructor builds.</summary>
	public const uint ScaledVtable = 0x00B2F700;

	/// <summary>The vtable of the second variant.</summary>
	public const uint SecondVtable = 0x00B2F760;

	/// <summary>The vtable of the third variant.</summary>
	public const uint ThirdVtable = 0x00B2F7C0;

	/// <summary>The vtable of the fourth variant.</summary>
	public const uint FourthVtable = 0x00B2F820;

	/// <summary>The vtable of the handle-holding variant.</summary>
	public const uint HandleHolderVtable = 0x00B2F880;

	/// <summary>The global holding the parent task passed to the factories.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the type name the scaled constructor stores at +4.</summary>
	public const uint ScaledTypeNameGlobal = 0x009C7100;

	/// <summary>The global that is nonzero while the handle holder's handle can be released.</summary>
	public const uint HandleSystemGlobal = 0x00AAB3F0;

	/// <summary>The eleven-dword collider template the constructor copies.</summary>
	public const uint ColliderTemplate = 0x00935A94;

	/// <summary>The spawn record the scaled constructor passes to the base constructor.</summary>
	public const uint ScaledRecord = 0x00935AC4;

	/// <summary>The size of the door.</summary>
	public const int InstanceSize = 0xBC;

	private const uint OpeningSound = 0x41B;
	private const uint ClosingSound = 0x41C;

	/// <summary>
	/// The 0x006460D8 constructor (thiscall, three arguments, ret 12): runs the entity base constructor, stores the vtable, calls vtable
	/// slot 5 with the set data, clears the state and timers, keeps the record and builds the collider template from the static template with
	/// the record's +0xC and +0x10 words. Returns the object.
	/// </summary>
	[Original(0x006460D8)]
	public static uint Construct(uint instance, uint entityArgument, uint setData, uint record, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, entityArgument);
		memory.WriteUInt32(instance, Vtable);
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [setData]);
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt32(instance + 0xB8, record);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xB4, 0);
		Span<uint> template = stackalloc uint[11];
		for (uint index = 0; index < 11; index++)
			template[(int)index] = memory.ReadUInt32(ColliderTemplate + index * 4);
		template[3] = memory.ReadUInt32(record + 0xC);
		template[4] = memory.ReadUInt32(record + 0x10);
		host.InitializeColliders(instance, template, 1);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>
	/// The 0x0064607C constructor of the scaled variant (thiscall, two arguments, ret 8): runs <see cref="Construct"/> with the static spawn
	/// record, stores the variant vtable and type name and derives the float at +0xB0 from the frame count of motion 10 of the archive.
	/// Returns the object.
	/// </summary>
	[Original(0x0064607C)]
	public static uint ConstructScaled(uint instance, uint entityArgument, uint setData, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Construct(instance, entityArgument, setData, ScaledRecord, memory, host);
		memory.WriteUInt32(instance, ScaledVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ScaledTypeNameGlobal));
		uint motions = memory.ReadUInt32(memory.ReadUInt32(CityTrafficResources.ArchiveGlobal) + 0x430);
		uint frames = memory.ReadUInt32(memory.ReadUInt32(motions + 0x54) + 4);
		CityTrafficMemory.WriteSingle(memory, instance + 0xB0, CityTrafficMemory.CountToFloat(unchecked((int)frames - 1)));
		return instance;
	}

	/// <summary>The 0x00646000 factory (cdecl, one argument): allocates 0xBC bytes and, when that works, runs <see cref="ConstructScaled"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	[Original(0x00646000)]
	public static uint CreateScaled(uint spawn, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint block = host.Allocate(InstanceSize);
		if (block == 0)
			return 0;
		ConstructScaled(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>The 0x00646258 factory (cdecl, one argument): allocates 0xBC bytes and, when that works, runs the second variant's constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	[Original(0x00646258)]
	public static uint CreateSecondVariant(uint spawn, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint block = host.Allocate(InstanceSize);
		if (block == 0)
			return 0;
		host.ConstructSecondVariant(block, memory.ReadUInt32(ParentGlobal), spawn);
		return block;
	}

	/// <summary>The 0x00645C4C destructor of the base door: stores the vtable, removes the object from the entity table, releases its colliders and runs the entity base destructor.</summary>
	[Original(0x00645C4C)]
	public static void Destroy(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x00645BB4 deleting destructor of the base door (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x00645BB4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>The 0x00645BFC destructor of the <c>0x00B2F700</c> variant: stores its vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x00645BFC)]
	public static void DestroyScaled(uint instance, INativeMemory memory, ICityTrafficHost host) => DestroyVariant(instance, ScaledVtable, memory, host);

	/// <summary>The 0x00645BD8 deleting destructor of the <c>0x00B2F700</c> variant (ret 4).</summary>
	[Original(0x00645BD8)]
	public static void DeletingDestroyScaled(uint instance, uint flags, INativeMemory memory, ICityTrafficHost host)
	{
		DestroyScaled(instance, memory, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>The 0x00645CD8 destructor of the <c>0x00B2F760</c> variant: stores its vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x00645CD8)]
	public static void DestroySecond(uint instance, INativeMemory memory, ICityTrafficHost host) => DestroyVariant(instance, SecondVtable, memory, host);

	/// <summary>The 0x00645CB4 deleting destructor of the <c>0x00B2F760</c> variant (ret 4).</summary>
	[Original(0x00645CB4)]
	public static void DeletingDestroySecond(uint instance, uint flags, INativeMemory memory, ICityTrafficHost host)
	{
		DestroySecond(instance, memory, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>The 0x00645D4C destructor of the <c>0x00B2F7C0</c> variant: stores its vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x00645D4C)]
	public static void DestroyThird(uint instance, INativeMemory memory, ICityTrafficHost host) => DestroyVariant(instance, ThirdVtable, memory, host);

	/// <summary>The 0x00645D28 deleting destructor of the <c>0x00B2F7C0</c> variant (ret 4).</summary>
	[Original(0x00645D28)]
	public static void DeletingDestroyThird(uint instance, uint flags, INativeMemory memory, ICityTrafficHost host)
	{
		DestroyThird(instance, memory, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>The 0x00645DC0 destructor of the <c>0x00B2F820</c> variant: stores its vtable, then runs <see cref="Destroy"/>.</summary>
	[Original(0x00645DC0)]
	public static void DestroyFourth(uint instance, INativeMemory memory, ICityTrafficHost host) => DestroyVariant(instance, FourthVtable, memory, host);

	/// <summary>The 0x00645D9C deleting destructor of the <c>0x00B2F820</c> variant (ret 4).</summary>
	[Original(0x00645D9C)]
	public static void DeletingDestroyFourth(uint instance, uint flags, INativeMemory memory, ICityTrafficHost host)
	{
		DestroyFourth(instance, memory, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x00645E34 destructor of the <c>0x00B2F880</c> variant: stores its vtable, releases the handle at +0x90 when the pointer at +0x250
	/// and the handle system global are set, then runs the handle holder base destructor.
	/// </summary>
	[Original(0x00645E34)]
	public static void DestroyHandleHolder(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint handle = memory.ReadUInt32(instance + 0x250);
		memory.WriteUInt32(instance, HandleHolderVtable);
		if (handle != 0 && memory.ReadUInt32(HandleSystemGlobal) != 0)
			host.ReleaseHandle(instance + 0x90);
		host.DestroyHandleHolderBase(instance);
	}

	/// <summary>The 0x00645E10 deleting destructor of the <c>0x00B2F880</c> variant (ret 4).</summary>
	[Original(0x00645E10)]
	public static void DeletingDestroyHandleHolder(uint instance, uint flags, INativeMemory memory, ICityTrafficHost host)
	{
		DestroyHandleHolder(instance, memory, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x00645EB0 closed-state update (vtable slot 13): when vtable slot 12 reports the first signal of the record, enters state 1, runs
	/// slot 18 and clears bit 0 of the flags of the task at +0xA4.
	/// </summary>
	[Original(0x00645EB0)]
	public static void UpdateClosed(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Signalled(instance, 4, memory, host) == 0)
			return;
		memory.WriteUInt32(instance + 0xAC, 1);
		host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, 0x48), []);
		uint task = memory.ReadUInt32(instance + 0xA4);
		memory.WriteUInt32(task + 0x18, memory.ReadUInt32(task + 0x18) & 0xFFFFFFFE);
	}

	/// <summary>
	/// The 0x00645EEC closing-state update (vtable slot 14): while the first signal holds, goes back to state 1 and runs slot 18; otherwise
	/// counts the float at +0xB4 down by the record's first float and, once it is not above zero, returns to state 0 with the timer cleared and
	/// bit 0 of the task flags set.
	/// </summary>
	[Original(0x00645EEC)]
	public static void UpdateClosing(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Signalled(instance, 4, memory, host) != 0)
		{
			memory.WriteUInt32(instance + 0xAC, 1);
			host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, 0x48), []);
			return;
		}
		uint record = memory.ReadUInt32(instance + 0xB8);
		double remaining = (double)CityTrafficMemory.ReadSingle(memory, instance + 0xB4) - CityTrafficMemory.ReadSingle(memory, record);
		if (remaining > 0.0)
		{
			CityTrafficMemory.WriteSingle(memory, instance + 0xB4, (float)remaining);
			return;
		}
		uint task = memory.ReadUInt32(instance + 0xA4);
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(task + 0x18, memory.ReadUInt32(task + 0x18) | 1);
	}

	/// <summary>The 0x00645F5C open-state update (vtable slot 16): once vtable slot 12 no longer reports the record's second signal, enters state 3 and runs slot 17.</summary>
	[Original(0x00645F5C)]
	public static void UpdateOpen(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Signalled(instance, 8, memory, host) != 0)
			return;
		memory.WriteUInt32(instance + 0xAC, 3);
		host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, 0x44), []);
	}

	/// <summary>The 0x00645F88 closing sound (vtable slot 17): plays sound 0x41C at the position at +0x38.</summary>
	[Original(0x00645F88)]
	public static void PlayClosingSound(uint instance, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.PlaySound(ClosingSound, instance + 0x38, 0, 0);
	}

	/// <summary>The 0x00645FA0 opening sound (vtable slot 18): plays sound 0x41B at the position at +0x38.</summary>
	[Original(0x00645FA0)]
	public static void PlayOpeningSound(uint instance, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.PlaySound(OpeningSound, instance + 0x38, 0, 0);
	}

	/// <summary>
	/// The 0x00645FB8 state dispatch (vtable slot 19): runs vtable slot 13, 15, 16 or 14 for state 0, 1, 2 or 3 and returns its result;
	/// any other state returns the state.
	/// </summary>
	[Original(0x00645FB8)]
	public static uint Step(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = memory.ReadUInt32(instance + 0xAC);
		uint slot = state switch
		{
			0 => 0x34,
			1 => 0x3C,
			2 => 0x40,
			3 => 0x38,
			_ => 0,
		};
		if (slot == 0)
			return state;
		return host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, slot), []);
	}

	/// <summary>The 0x00645FEC view check (vtable slot 20): asks vtable slot 9 with the record's +0x14 and +0x18 words and returns its result.</summary>
	[Original(0x00645FEC)]
	public static uint IsInView(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint record = memory.ReadUInt32(instance + 0xB8);
		return host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, 0x24), [memory.ReadUInt32(record + 0x14), memory.ReadUInt32(record + 0x18)]);
	}

	/// <summary>
	/// The 0x006461F8 draw: when vtable slot 20 says the door is in view, binds the texture list and draws the door model of the archive,
	/// posed by its motion at the frame at +0xB4, at the door's position and angle.
	/// </summary>
	[Original(0x006461F8)]
	public static void Draw(uint instance, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, 0x50), []) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(CityTrafficResources.TexturesGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint archive = memory.ReadUInt32(CityTrafficResources.ArchiveGlobal);
		uint frame = memory.ReadUInt32(instance + 0xB4);
		uint records = memory.ReadUInt32(archive + 0x42C);
		uint motions = memory.ReadUInt32(archive + 0x430);
		host.DrawPosedModel(memory.ReadUInt32(records + 0xB8), memory.ReadUInt32(motions + 0x54), frame);
		host.PopMatrix();
	}

	private static uint Signalled(uint instance, uint offset, INativeMemory memory, ICityTrafficHost host)
	{
		uint record = memory.ReadUInt32(instance + 0xB8);
		return host.CallVirtual(instance, CityTrafficMemory.ReadSlot(memory, instance, 0x30), [memory.ReadUInt32(record + offset)]);
	}

	private static void DestroyVariant(uint instance, uint vtable, INativeMemory memory, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		Destroy(instance, memory, host);
	}

	private static void FreeIfFlagged(uint instance, uint flags, ICityTrafficHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}
