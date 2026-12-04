using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the explosive machine objects (<see cref="ExplosiveMachineObject"/> and <see cref="SwitchMapObject"/>).</summary>
public interface IExplosiveMachineHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x0068D5A8: the player object in slot <paramref name="slot"/>, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x007A9180: the distance record between the position vectors at <paramref name="first"/> and <paramref name="second"/>, returned in st0 (cdecl).</summary>
	float GetDistance(uint first, uint second);

	/// <summary>0x0050B510: spawns the effect <paramref name="effect"/> at a position vector (cdecl).</summary>
	void SpawnEffect(uint position, int effect);

	/// <summary>0x006441F4: constructs an effect object with its 19 parameter dwords (thiscall, ret 8).</summary>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00831758: draws a model tree (root in <c>ecx</c>).</summary>
	void DrawModelTree(uint root);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	void DestroyMotionObject(uint instance);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument).</summary>
	void ConstructMotionObject(uint instance, uint argument);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);
}

/// <summary>
/// The explosive machine (bm_o_explosive_machine.bml) field objects: the base vtable <c>0x00B28668</c> and its three
/// variants <c>0x00B28694</c>, <c>0x00B286C0</c> and <c>0x00B286EC</c>, which differ in the model and texture entries they take.
/// </summary>
public static class ExplosiveMachineObject
{
	/// <summary>The vtable the destructors end with.</summary>
	public const uint BaseVtable = 0x00B28668;

	/// <summary>The vtable of the first variant.</summary>
	public const uint FirstVtable = 0x00B28694;

	/// <summary>The vtable of the second variant.</summary>
	public const uint SecondVtable = 0x00B286C0;

	/// <summary>The vtable of the third variant.</summary>
	public const uint ThirdVtable = 0x00B286EC;

	/// <summary>The global holding the type name pointer of the base vtable.</summary>
	public const uint BaseTypeName = 0x009C56C0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8ED0C;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C56B0;

	/// <summary>The global holding the parent task of the constructors and effects.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the number of player slots.</summary>
	public const uint PlayerCount = 0x00AAE168;

	/// <summary>The offset of the flags dword of a player.</summary>
	public const int PlayerFlagsOffset = 0x30;

	/// <summary>The offset of the position vector of the object and of a player.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the angle word.</summary>
	public const int AngleOffset = 0x60;

	/// <summary>The offset of the float scale the trigger radius is derived from.</summary>
	public const int ScaleOffset = 0x68;

	/// <summary>The offset of the texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the draw range.</summary>
	public const int DrawRangeOffset = 0x90;

	/// <summary>The offset of the draw height argument (the value the model's info record holds at +0x14).</summary>
	public const int DrawHeightOffset = 0x94;

	/// <summary>The offset of the float trigger radius (30.0 plus the scale).</summary>
	public const int RadiusOffset = 0x98;

	/// <summary>The offset of the second model.</summary>
	public const int SecondModelOffset = 0x9C;

	/// <summary>The offset of the third model.</summary>
	public const int ThirdModelOffset = 0xA0;

	/// <summary>The offset of the second texture list.</summary>
	public const int SecondTexturesOffset = 0xA4;

	/// <summary>The offset of the third texture list.</summary>
	public const int ThirdTexturesOffset = 0xA8;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The effect parameters both explosions start from (the original keeps the same 19 dwords at 0x009319A0 and 0x00931940).</summary>
	private static readonly uint[] EffectTemplate =
	[
		0x3F000000, 0x3CF5C28F, 0x3E4CCCCD, 0x00000000, 0x00000000, 0x00000000, 0x40400000, 0x40A00000, 0x40400000, 0x00000800,
		0x00000100, 0x00000800, 0x00000007, 0x00000032, 0xC2C80000, 0x3F800000, 0x00000000, 0x00000000, 0x00000016,
	];

	/// <summary>The 0x006249EC deleting destructor of the base vtable: restores the base vtable, clears the model slots, runs the field entity base destructor, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006249EC)]
	public static void DeletingDestroyBase(uint instance, uint flags, INativeMemory memory, IExplosiveMachineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyBody(value, memory, host), host);

	/// <summary>The 0x00624A6C deleting destructor of the first variant.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624A6C)]
	public static void DeletingDestroyFirst(uint instance, uint flags, INativeMemory memory, IExplosiveMachineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyFirst(value, memory, host), host);

	/// <summary>The 0x00624A90 destructor of the first variant: stores its vtable, then runs the base destructor body.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624A90)]
	public static void DestroyFirst(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		memory.WriteUInt32(instance, FirstVtable);
		DestroyBody(instance, memory, host);
	}

	/// <summary>The 0x00624B6C deleting destructor of the second variant.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624B6C)]
	public static void DeletingDestroySecond(uint instance, uint flags, INativeMemory memory, IExplosiveMachineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroySecond(value, memory, host), host);

	/// <summary>The 0x00624B90 destructor of the second variant: stores its vtable, then runs the base destructor body.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624B90)]
	public static void DestroySecond(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		memory.WriteUInt32(instance, SecondVtable);
		DestroyBody(instance, memory, host);
	}

	/// <summary>The 0x00624C04 deleting destructor of the third variant.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624C04)]
	public static void DeletingDestroyThird(uint instance, uint flags, INativeMemory memory, IExplosiveMachineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyThird(value, memory, host), host);

	/// <summary>The 0x00624C28 destructor of the third variant: stores its vtable, then runs the base destructor body.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624C28)]
	public static void DestroyThird(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		memory.WriteUInt32(instance, ThirdVtable);
		DestroyBody(instance, memory, host);
	}

	/// <summary>
	/// The 0x00624C9C draw (vtable slot 2): when the draw check (slot 9, range and height) passes, draws the model tree at
	/// the position, turned by the angle, with the texture list bound.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624C9C)]
	public static void Draw(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [range, height]) == 0)
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		host.DrawModelTree(memory.ReadUInt32(instance + ModelOffset));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00624CE4 update (vtable slot 1): looks for a player (slot below the player count, not flagged 0x800) within the
	/// trigger radius and, for the first one, spawns the effects 0x45 and 0x46 at the position and two explosion objects
	/// (0x234 bytes each) whose parameters carry the position and the model slots; it then releases the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624CE4)]
	public static void Update(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		int count = unchecked((int)memory.ReadUInt32(PlayerCount));
		if (count <= 0)
			return;
		for (int slot = 0; ;)
		{
			uint player = host.GetPlayer(unchecked((uint)slot));
			if (player != 0 && (memory.ReadUInt32(player + PlayerFlagsOffset) & 0x800) == 0)
			{
				float distance = host.GetDistance(player + PositionOffset, instance + PositionOffset);
				double radius = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + RadiusOffset));
				if (radius * radius >= distance)
				{
					Explode(instance, memory, host);
					return;
				}
			}
			slot++;
			if (!(slot < unchecked((int)memory.ReadUInt32(PlayerCount))))
				return;
		}
	}

	/// <summary>The 0x00624FB4 release: deletes the archive in 0x00A8ED0C (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624FB4)]
	public static void ReleaseArchive(INativeMemory memory, IExplosiveMachineHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x0062504C constructor of the first variant (thiscall, one argument): see <see cref="ConstructVariant"/>; it takes the archive entries 0 to 2.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The spawn record handed to vtable slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062504C)]
	public static uint ConstructFirst(uint instance, uint argument, INativeMemory memory, IExplosiveMachineHost host) =>
		ConstructVariant(instance, argument, FirstVtable, 0x009C56C4, 0, memory, host);

	/// <summary>The 0x00625218 constructor of the second variant (thiscall, one argument): see <see cref="ConstructVariant"/>; it takes the archive entries 3 to 5.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The spawn record handed to vtable slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00625218)]
	public static uint ConstructSecond(uint instance, uint argument, INativeMemory memory, IExplosiveMachineHost host) =>
		ConstructVariant(instance, argument, SecondVtable, 0x009C56C8, 3, memory, host);

	/// <summary>The 0x006253E4 constructor of the third variant (thiscall, one argument): see <see cref="ConstructVariant"/>; it takes the archive entries 6 to 8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The spawn record handed to vtable slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006253E4)]
	public static uint ConstructThird(uint instance, uint argument, INativeMemory memory, IExplosiveMachineHost host) =>
		ConstructVariant(instance, argument, ThirdVtable, 0x009C56CC, 6, memory, host);

	/// <summary>The 0x00625538 constant setup: stores 1.0, 8.0 and 1.5 in the three floats at 0x00A8ED00.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00625538)]
	public static void InitializeConstants(INativeMemory memory)
	{
		memory.WriteUInt32(0x00A8ED00, 0x3F800000);
		memory.WriteUInt32(0x00A8ED04, 0x41000000);
		memory.WriteUInt32(0x00A8ED08, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00625558 loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/> and stores
	/// it in <see cref="ArchiveGlobal"/>, zero when the allocation failed. Returns the archive.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or zero.</returns>
	[Original(0x00625558)]
	public static uint Load(INativeMemory memory, IExplosiveMachineHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}

	/// <summary>
	/// The constructor shared by the three variants: runs the field entity base constructor under the parent global, derives
	/// the trigger radius, stores the base and then the variant vtable and type name, calls vtable slot 5 with
	/// <paramref name="argument"/> and takes the model and texture lists of three archive entries.
	/// </summary>
	private static uint ConstructVariant(uint instance, uint argument, uint vtable, uint typeName, uint firstEntry,
		INativeMemory memory, IExplosiveMachineHost host)
	{
		host.ConstructEntityBase(instance, memory.ReadUInt32(ParentGlobal));
		float scale = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + ScaleOffset));
		memory.WriteUInt32(instance + RadiusOffset, BitConverter.SingleToUInt32Bits((float)(30.0f + (double)scale)));
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseTypeName));
		memory.WriteUInt32(instance + SecondModelOffset, 0);
		memory.WriteUInt32(instance + DrawRangeOffset, 0x43FA0000);
		memory.WriteUInt32(instance + SecondTexturesOffset, 0);
		memory.WriteUInt32(instance + ThirdModelOffset, 0);
		memory.WriteUInt32(instance + ThirdTexturesOffset, 0);
		memory.WriteUInt32(instance + DrawHeightOffset, 0);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeName));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x14), [argument]);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), firstEntry));
		memory.WriteUInt32(instance + TexturesOffset, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), firstEntry));
		uint info = memory.ReadUInt32(memory.ReadUInt32(instance + ModelOffset) + 4);
		memory.WriteUInt32(instance + DrawHeightOffset, memory.ReadUInt32(info + 0x14));
		memory.WriteUInt32(instance + SecondModelOffset, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), firstEntry + 1));
		memory.WriteUInt32(instance + SecondTexturesOffset, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), firstEntry + 1));
		memory.WriteUInt32(instance + ThirdModelOffset, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), firstEntry + 2));
		memory.WriteUInt32(instance + ThirdTexturesOffset, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), firstEntry + 2));
		return instance;
	}

	private static void DestroyBody(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + SecondModelOffset, 0);
		memory.WriteUInt32(instance + SecondTexturesOffset, 0);
		memory.WriteUInt32(instance + ThirdModelOffset, 0);
		memory.WriteUInt32(instance + ThirdTexturesOffset, 0);
		host.DestroyEntityBase(instance);
	}

	private static void Explode(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		uint[] first = (uint[])EffectTemplate.Clone();
		uint[] second = (uint[])EffectTemplate.Clone();
		first[3] = memory.ReadUInt32(instance + PositionOffset);
		first[4] = memory.ReadUInt32(instance + PositionOffset + 4);
		first[5] = memory.ReadUInt32(instance + PositionOffset + 8);
		first[16] = memory.ReadUInt32(instance + SecondModelOffset);
		first[17] = memory.ReadUInt32(instance + SecondTexturesOffset);
		second[3] = first[3];
		second[4] = first[4];
		second[5] = first[5];
		second[16] = memory.ReadUInt32(instance + ThirdModelOffset);
		second[17] = memory.ReadUInt32(instance + ThirdTexturesOffset);
		host.SpawnEffect(instance + PositionOffset, 0x45);
		host.SpawnEffect(instance + PositionOffset, 0x46);
		uint effect = host.Allocate(0x234);
		if (effect != 0)
			host.ConstructEffect(effect, memory.ReadUInt32(ParentGlobal), first);
		effect = host.Allocate(0x234);
		if (effect != 0)
			host.ConstructEffect(effect, memory.ReadUInt32(ParentGlobal), second);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}
}

/// <summary>
/// The map object of vtable <c>0x00B28740</c>, built on the animated map object: a state at +0xAC, a switch id at +0xC8
/// and a mode at +0xCC (minus one until set).
/// </summary>
public static class SwitchMapObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B28740;

	/// <summary>The 0x006255DC deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006255DC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IExplosiveMachineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00625600 destructor: stores <see cref="Vtable"/> and runs the animated map object destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00625600)]
	public static void Destroy(uint instance, INativeMemory memory, IExplosiveMachineHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionObject(instance);
	}

	/// <summary>The 0x00625650 vtable slot 14: returns the float -1.0.</summary>
	/// <returns>The float returned in st0.</returns>
	[Original(0x00625650)]
	public static float GetDefaultValue() => -1.0f;

	/// <summary>
	/// The 0x00625658 constructor (thiscall, one argument): runs the animated map object constructor (0x006132E4) with
	/// <paramref name="argument"/>, stores <see cref="Vtable"/>, clears the state, switch id and flags and sets the mode to -1.
	/// Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument passed to the animated map object constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00625658)]
	public static uint Construct(uint instance, uint argument, INativeMemory memory, IExplosiveMachineHost host)
	{
		host.ConstructMotionObject(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 0xCC, 0xFFFFFFFF);
		memory.WriteUInt32(instance + 0xD0, 0);
		memory.WriteUInt32(instance + 0xD4, 0);
		return instance;
	}
}
