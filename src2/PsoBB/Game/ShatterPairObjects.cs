using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the shatter-pair field objects: a base class (vtable <c>0x00B31860</c>) and a breakable class (vtable
/// <c>0x00B319C0</c>) that show two models of a shared archive, break into two fragment tasks and announce their state to the linked entity.
/// </summary>
public interface IShatterPairHost : INativeObjectHost
{
	/// <summary>0x0064DF84: the field object constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructFieldObject(uint instance, uint first, uint second);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table in the image (thiscall, two arguments, ret 8).</summary>
	void InitializeColliderTemplate(uint instance, uint template, int count);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextureList(uint archive, uint index);

	/// <summary>0x0061CDB0: a one-byte nullsub that shows a debug text (cdecl); the callee sees the previous call's id as a third word.</summary>
	void ShowDebugText(uint id, uint text);

	/// <summary>0x0061CDB0: the same nullsub called with a third argument, the value shown beside the text (cdecl, three arguments).</summary>
	void ShowDebugValue(uint id, uint text, uint value);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales a matrix by three float words (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void EnableRenderState();

	/// <summary>0x007B5038: applies a four-byte state record to the object's entity (thiscall, one pointer argument, ret 4; the callee only reads the record).</summary>
	void SendEntityRecord(uint instance, ReadOnlySpan<byte> record);

	/// <summary>0x008003E0: broadcasts a sixteen-byte record built on the stack (thiscall, record in <c>ecx</c>; the callee only reads it).</summary>
	void BroadcastRecord(ReadOnlySpan<byte> record);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x008113BC: raises the update flag on the object's entity record (cdecl).</summary>
	void MarkEntityUpdated(uint instance);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0050B7A4: starts effect <paramref name="effect"/> at the position vector at <paramref name="position"/> (cdecl, three arguments).</summary>
	void StartEffect(uint position, uint effect, uint third);

	/// <summary>0x006441F4: constructs a fragment object from a 0x4C-byte record under a parent task (thiscall, two arguments, ret 8).</summary>
	void ConstructFragment(uint fragment, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x0064DE10: plays the positional sound of the object (thiscall).</summary>
	void PlayBreakSound(uint instance);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint AllocateArchiveMemory(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint mode, uint record);
}

/// <summary>
/// The shatter-pair base object on vtable <c>0x00B31860</c>: only its constructor sits in this range.
/// </summary>
public static class ShatterPairBaseObject
{
	/// <summary>The vtable stored at +0.</summary>
	public const uint Vtable = 0x00B31860;

	/// <summary>The global holding the word the constructor stores at +4.</summary>
	public const uint ParentGlobal = 0x009C7930;

	/// <summary>The collider template table the constructor initializes from.</summary>
	public const uint ColliderTemplate = 0x009C7938;

	/// <summary>The float added to the object's height copy at +0x78.</summary>
	public const uint HeightOffsetGlobal = 0x009C793C;

	/// <summary>
	/// The 0x00652714 constructor (thiscall, two arguments, ret 8): runs the field object constructor, stores the vtable and the parent word, initializes one
	/// collider, registers the entity and copies the position at +0x38 to +0x74 and +0x300, raising +0x78 by <see cref="HeightOffsetGlobal"/>.
	/// </summary>
	[Original(0x00652714)]
	public static uint Construct(uint instance, uint first, uint second, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldObject(instance, first, second);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ParentGlobal));
		host.InitializeColliderTemplate(instance, ColliderTemplate, 1);
		host.RegisterEntity(instance);
		ShatterPairObject.CopyPosition(instance, memory);
		return instance;
	}
}

/// <summary>
/// The breakable shatter-pair object on vtable <c>0x00B319C0</c>: models 0 to 3 of the archive sit at +0x370 to +0x37C, the texture list at +0x24, the
/// break flag at +0x32E and the slot at +0x88 selects the primary or the alternate archive.
/// </summary>
public static class ShatterPairObject
{
	/// <summary>The vtable stored at +0.</summary>
	public const uint Vtable = 0x00B319C0;

	/// <summary>The global holding the word the constructor stores at +4.</summary>
	public const uint ParentGlobal = 0x009C7934;

	/// <summary>The global holding the primary model archive.</summary>
	public const uint PrimaryArchiveGlobal = 0x00A8F698;

	/// <summary>The global holding the texture list of the primary archive.</summary>
	public const uint PrimaryTexturesGlobal = 0x00A8F694;

	/// <summary>The global holding the alternate model archive.</summary>
	public const uint AlternateArchiveGlobal = 0x00A8F6A0;

	/// <summary>The first of the three tuning globals set by <see cref="InitializeTuningGlobals"/>.</summary>
	public const uint TuningGlobals = 0x00A8F688;

	/// <summary>The task the break fragments are created under.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The table of entity state words the break announcement updates (four bytes per entry).</summary>
	public const uint StateTableGlobal = 0x00AB02BC;

	/// <summary>The area word broadcast with the break announcement.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The local player word broadcast with the break announcement.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The float returned by <see cref="AnnounceLinkedState"/>.</summary>
	public const uint AnnounceResultGlobal = 0x00937058;

	/// <summary>The 0x4C-byte template of the first fragment record.</summary>
	public const uint FirstFragmentTemplate = 0x00937000;

	/// <summary>The 0x4C-byte template of the second fragment record.</summary>
	public const uint SecondFragmentTemplate = 0x00936FA0;

	/// <summary>The allocation size of the object the factory builds.</summary>
	public const int ObjectSize = 0x380;

	/// <summary>The allocation size of one fragment task.</summary>
	public const int FragmentSize = 0x234;

	/// <summary>The size of the loader-built archive.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The loader record of the primary archive.</summary>
	public const uint PrimaryLoaderRecord = 0x009C78F8;

	/// <summary>The loader record of the alternate archive.</summary>
	public const uint AlternateLoaderRecord = 0x009C791C;

	private const uint HeightOffsetGlobal = ShatterPairBaseObject.HeightOffsetGlobal;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static short ReadShort(INativeMemory memory, uint address) => unchecked((short)memory.ReadUInt16(address));

	/// <summary>Copies the position at +0x38 to +0x74 and +0x300, then raises the copy's second float at +0x78 by <see cref="HeightOffsetGlobal"/>; shared by both constructors.</summary>
	internal static void CopyPosition(uint instance, INativeMemory memory)
	{
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0x74, x);
		memory.WriteUInt32(instance + 0x78, y);
		memory.WriteUInt32(instance + 0x7C, z);
		x = memory.ReadUInt32(instance + 0x38);
		y = memory.ReadUInt32(instance + 0x3C);
		z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0x300, x);
		memory.WriteUInt32(instance + 0x304, y);
		memory.WriteUInt32(instance + 0x308, z);
		WriteSingle(memory, instance + 0x78, (float)((double)ReadSingle(memory, instance + 0x78) + ReadSingle(memory, HeightOffsetGlobal)));
	}

	/// <summary>
	/// The 0x00652E34 constructor (thiscall, two arguments, ret 8): runs the field object constructor, stores the vtable and the parent word, loads the models
	/// (<see cref="LoadModels"/>), initializes one collider, registers the entity and copies the position as the base constructor does.
	/// </summary>
	[Original(0x00652E34)]
	public static uint Construct(uint instance, uint first, uint second, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldObject(instance, first, second);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ParentGlobal));
		LoadModels(instance, memory, host);
		host.InitializeColliderTemplate(instance, ShatterPairBaseObject.ColliderTemplate, 1);
		host.RegisterEntity(instance);
		CopyPosition(instance, memory);
		return instance;
	}

	/// <summary>The 0x00652DB8 factory (cdecl, one argument): allocates 0x380 bytes, constructs the object under <see cref="ParentTaskGlobal"/> and returns it, or zero when the allocation fails.</summary>
	[Original(0x00652DB8)]
	public static uint Create(uint spawn, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00652804 model loader: with the slot at +0x88 below 1 it takes models 0 to 3 from the primary archive and the texture list from the global
	/// <see cref="PrimaryTexturesGlobal"/>; otherwise it takes all five from the alternate archive. A missing archive yields zero for each.
	/// </summary>
	[Original(0x00652804)]
	public static void LoadModels(uint instance, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool alternate = unchecked((int)memory.ReadUInt32(instance + 0x88)) >= 1;
		uint archiveGlobal = alternate ? AlternateArchiveGlobal : PrimaryArchiveGlobal;
		for (uint index = 0; index < 4; index++)
		{
			uint archive = memory.ReadUInt32(archiveGlobal);
			memory.WriteUInt32(instance + 0x370 + index * 4, archive == 0 ? 0 : host.GetArchiveModel(archive, index));
		}

		if (!alternate)
		{
			memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(PrimaryTexturesGlobal));
			return;
		}

		uint textureArchive = memory.ReadUInt32(AlternateArchiveGlobal);
		memory.WriteUInt32(instance + 0x24, textureArchive == 0 ? 0 : host.GetArchiveTextureList(textureArchive, 0));
	}

	/// <summary>The 0x006527D0 debug readout (vtable slot +0x150): reloads the models, then shows the debug texts for the slot at +0x84 and a fixed text.</summary>
	[Original(0x006527D0)]
	public static void ShowDebugReadout(uint instance, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		LoadModels(instance, memory, host);
		host.ShowDebugValue(0x00130020, 0x009307B0, memory.ReadUInt32(instance + 0x84));
		host.ShowDebugText(0x00130021, 0x00937160);
	}

	/// <summary>
	/// The 0x00652948 draw (vtable slot +0x14C): unless the break flag at +0x32E is set, binds the texture list, translates to +0x38, rotates by +0x60, scales by
	/// 0.85 on all axes, draws model 0, draws model 3 with render state 0x1C off and pops the matrix.
	/// </summary>
	[Original(0x00652948)]
	public static void Draw(uint instance, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (ReadShort(memory, instance + 0x32E) != 0)
			return;
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.ScaleMatrix(0, 0x3F59999A, 0x3F59999A, 0x3F59999A);
		host.DrawModel(memory.ReadUInt32(instance + 0x370));
		host.DisableRenderState();
		host.DrawModel(memory.ReadUInt32(instance + 0x37C));
		host.EnableRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x006529B4 state announcement (vtable slot +0x5C, two unused stack arguments, ret 8): when the word at +0x1C is at least 0x1000 and the linked
	/// object at +0x80 indexes a valid state table entry, it sets that entry's low word to 1, sends the entry record to the entity and broadcasts a sixteen-byte
	/// record. Always returns the float at <see cref="AnnounceResultGlobal"/>.
	/// </summary>
	[Original(0x006529B4)]
	public static float AnnounceLinkedState(uint instance, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float result = ReadSingle(memory, AnnounceResultGlobal);
		if (memory.ReadUInt16(instance + 0x1C) < 0x1000)
			return result;
		uint linked = memory.ReadUInt32(instance + 0x80);
		if (linked == 0)
			return result;
		int entry = ReadShort(memory, linked + 4);
		if (entry < 0 || entry > 0xB9F)
			return result;
		uint table = memory.ReadUInt32(StateTableGlobal);
		ushort high = memory.ReadUInt16(table + (uint)entry * 4 + 2);
		entry = ReadShort(memory, linked + 4);
		if (entry >= 0 && entry <= 0xB9F)
		{
			table = memory.ReadUInt32(StateTableGlobal);
			memory.WriteUInt16(table + (uint)entry * 4, 1);
			memory.WriteUInt16(table + (uint)entry * 4 + 2, high);
		}

		host.SendEntityRecord(instance, [1, 0, (byte)high, (byte)(high >> 8)]);
		byte[] record = new byte[16];
		record[0] = 0x67;
		record[1] = 4;
		BitConverter.TryWriteBytes(record.AsSpan(2), memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(record.AsSpan(4), memory.ReadUInt32(AreaGlobal));
		BitConverter.TryWriteBytes(record.AsSpan(8), memory.ReadUInt32(instance + 0x84));
		BitConverter.TryWriteBytes(record.AsSpan(12), memory.ReadUInt32(LocalPlayerGlobal));
		host.BroadcastRecord(record);
		return result;
	}

	/// <summary>
	/// The 0x00652AA8 break request (vtable slot +0x10, two stack arguments, ret 8): when the word at the record is 1 it clears bit 0 of collider 0's flags,
	/// marks the entity updated, sets bit 0 of the word at +8 and the break flag at +0x32E; a non-zero second argument first calls vtable slot +0x144.
	/// </summary>
	[Original(0x00652AA8)]
	public static void HandleBreakRequest(uint instance, uint record, uint notify, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (ReadShort(memory, record) != 1)
			return;
		if (notify != 0)
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x144), []);
		host.ClearColliderFlags(instance, 0, 1);
		host.MarkEntityUpdated(instance);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		memory.WriteUInt16(instance + 0x32E, 1);
	}

	/// <summary>
	/// The 0x00652B38 fragment spawn (vtable slot +0x144): unless the break flag is 1, starts two effects at +0x38, builds two fragment records from the
	/// templates at 0x937000 and 0x936FA0 with the position, models 1 and 2 and texture list patched in, constructs a fragment task for each and plays the break sound.
	/// </summary>
	[Original(0x00652B38)]
	public static void SpawnFragments(uint instance, INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (ReadShort(memory, instance + 0x32E) == 1)
			return;
		uint[] first = ReadTemplate(memory, FirstFragmentTemplate);
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		uint model = memory.ReadUInt32(instance + 0x374);
		uint textures = memory.ReadUInt32(instance + 0x24);
		first[3] = x;
		first[4] = y;
		first[5] = z;
		first[14] = y;
		first[16] = model;
		first[17] = textures;
		uint[] second = ReadTemplate(memory, SecondFragmentTemplate);
		x = memory.ReadUInt32(instance + 0x38);
		y = memory.ReadUInt32(instance + 0x3C);
		z = memory.ReadUInt32(instance + 0x40);
		model = memory.ReadUInt32(instance + 0x378);
		textures = memory.ReadUInt32(instance + 0x24);
		second[3] = x;
		second[4] = y;
		second[5] = z;
		second[14] = y;
		second[16] = model;
		second[17] = textures;
		host.StartEffect(instance + 0x38, 0x45, 0x40);
		host.StartEffect(instance + 0x38, 0x46, 0x40);
		uint fragment = host.Allocate(FragmentSize);
		if (fragment != 0)
			host.ConstructFragment(fragment, memory.ReadUInt32(ParentTaskGlobal), first);
		fragment = host.Allocate(FragmentSize);
		if (fragment != 0)
			host.ConstructFragment(fragment, memory.ReadUInt32(ParentTaskGlobal), second);
		host.PlayBreakSound(instance);
	}

	private static uint[] ReadTemplate(INativeMemory memory, uint address)
	{
		uint[] record = new uint[19];
		for (uint index = 0; index < record.Length; index++)
			record[index] = memory.ReadUInt32(address + index * 4);
		return record;
	}

	/// <summary>The 0x00652EF8 tuning globals initializer: stores 1.0, 8.0 and 1.5.</summary>
	[Original(0x00652EF8)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, 0x3F800000);
		memory.WriteUInt32(TuningGlobals + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobals + 8, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00652F18 primary archive creation: allocates the 0x440-byte archive, constructs it from <see cref="PrimaryLoaderRecord"/>, stores it in
	/// <see cref="PrimaryArchiveGlobal"/> (zero on failure), then stores its texture list in <see cref="PrimaryTexturesGlobal"/> and returns it.
	/// </summary>
	[Original(0x00652F18)]
	public static uint CreatePrimaryArchive(INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateArchiveMemory(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, PrimaryLoaderRecord);
		memory.WriteUInt32(PrimaryArchiveGlobal, archive);
		uint textures = host.GetArchiveTextureList(memory.ReadUInt32(PrimaryArchiveGlobal), 0);
		memory.WriteUInt32(PrimaryTexturesGlobal, textures);
		return textures;
	}

	/// <summary>The 0x00652FB4 alternate archive creation: allocates the 0x440-byte archive, constructs it from <see cref="AlternateLoaderRecord"/> and stores it (or zero) in <see cref="AlternateArchiveGlobal"/>.</summary>
	[Original(0x00652FB4)]
	public static uint CreateAlternateArchive(INativeMemory memory, IShatterPairHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateArchiveMemory(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, AlternateLoaderRecord);
		memory.WriteUInt32(AlternateArchiveGlobal, archive);
		return archive;
	}
}
