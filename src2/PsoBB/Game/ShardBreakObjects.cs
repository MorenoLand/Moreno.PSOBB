using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of the shard-breaking field objects (the breakable props of the 0x00B309xx..0x00B30Exx vtables) and of their resource set-up.</summary>
public interface IShardBreakObjectHost
{
	/// <summary>0x005CABA4: allocates an object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateObject(int size);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateBlock(int size);

	/// <summary>0x0064DF84: the shard object base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void ConstructShardBase(uint instance, uint first, uint second);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	/// <param name="archive">The archive, which may be zero.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	/// <param name="archive">The archive, which may be zero.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x005B7A84: loads the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive object.</param>
	/// <param name="mode">The load mode.</param>
	/// <param name="record">The file record.</param>
	void LoadArchive(uint archive, int mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name string.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	int GetAreaId();

	/// <summary>0x0078B220: whether the alternate texture variant applies (cdecl, no arguments; the result is tested against zero).</summary>
	/// <returns>The result.</returns>
	uint UsesAlternateTextures();

	/// <summary>0x0078E9B0: finds the node with number <paramref name="id"/> in a model tree (cdecl, two arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="id">The node number.</param>
	/// <returns>The node's flags word address, or zero.</returns>
	uint FindModelNode(uint model, int id);

	/// <summary>0x006086E8: inserts a chunk model entry in the motion test table (cdecl, five arguments).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="model">The model.</param>
	/// <param name="textures">The texture list.</param>
	/// <param name="scale">The float argument, as bits.</param>
	/// <param name="fifth">The fifth argument.</param>
	void InsertMotionEntry(int first, uint model, uint textures, uint scale, int fifth);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x0050B7A4: starts effect <paramref name="effect"/> at the position vector at <paramref name="position"/> (cdecl, three arguments).</summary>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="effect">The effect.</param>
	/// <param name="flags">The flags.</param>
	void StartEffect(uint position, uint effect, uint flags);

	/// <summary>0x006441F4: constructs a fragment object from a 0x4C-byte record under a parent task (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The fragment record (19 dwords).</param>
	void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x0064DE10: plays the break sound of the object at its position (+0x38) (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void PlayBreakSound(uint instance);

	/// <summary>0x005C9874: sends the entity's effect event (cdecl): object, position vector and value.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="value">The value.</param>
	void SendEffectEvent(uint instance, uint position, uint value);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="list">The texture list.</param>
	void BindTextureList(uint list);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix.</param>
	/// <param name="angle">The angle.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00805CC4: draws a model directly (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModelDirect(uint model);

	/// <summary>0x0082E8E4: swaps a draw state value (cdecl, one argument); the result is passed back to it after the draw.</summary>
	/// <param name="state">The value.</param>
	/// <returns>The result.</returns>
	uint SwapDrawState(uint state);

	/// <summary>0x0082E760: draws a model record through the second draw path (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModelSecondPath(uint model);

	/// <summary>The draw callback at <c>[0x00A8F5C0]</c> (cdecl, two arguments): called with the model and 0 before and 1 after the draw.</summary>
	/// <param name="callback">The callback address.</param>
	/// <param name="model">The model.</param>
	/// <param name="phase">The phase.</param>
	void InvokeDrawCallback(uint callback, uint model, int phase);

	/// <summary>The object's virtual at vtable +0x144 (thiscall, no arguments).</summary>
	/// <param name="instance">The object.</param>
	void CallSlot81(uint instance);

	/// <summary>0x008113BC: marks the object linked at +0x80 (cdecl, one argument).</summary>
	/// <param name="instance">The object.</param>
	void MarkLinkedObject(uint instance);

	/// <summary>0x007B5038: applies a two-word table record to the object (thiscall, one pointer argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The four byte record, as two words.</param>
	void ApplyEntryRecord(uint instance, ReadOnlySpan<byte> record);

	/// <summary>0x008003E0: broadcasts and dispatches a 16-byte subcommand record (thiscall on the record).</summary>
	/// <param name="record">The record.</param>
	void DispatchSubcommand(ReadOnlySpan<byte> record);
}

/// <summary>
/// The shard-breaking field objects: three constructors that load their model from one of two shared archives
/// (<see cref="ArchiveGlobal"/> and <see cref="SecondArchiveGlobal"/>), the draw and break code that spawns two fragment
/// objects, the entry-record sender, and the two resource set-ups that fill those globals by area.
/// </summary>
public static class ShardBreakObjects
{
	/// <summary>The first shared model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F5DC;

	/// <summary>The first set's texture list.</summary>
	public const uint TexturesGlobal = 0x00A8F5D8;

	/// <summary>The first set's flag that is 0 only once the first set-up case loaded its archive.</summary>
	public const uint DirectDrawGlobal = 0x00A8F5D4;

	/// <summary>The first set's draw callback.</summary>
	public const uint DrawCallbackGlobal = 0x00A8F5C0;

	/// <summary>The first set's draw state value passed to the draw state swap.</summary>
	public const uint DrawStateGlobal = 0x00A8F5C4;

	/// <summary>The first set's cleared word next to the draw state.</summary>
	public const uint DrawClearedGlobal = 0x00A8F5C8;

	/// <summary>The first set's value read out of the second model's node chain.</summary>
	public const uint ChainValueGlobal = 0x00A8F5CC;

	/// <summary>The first set's word that the draw clears before swapping the draw state.</summary>
	public const uint DrawFlagGlobal = 0x00A8F5D0;

	/// <summary>The first set's first fragment record template pointer.</summary>
	public const uint FirstTemplateGlobal = 0x00A8F5E4;

	/// <summary>The first set's second fragment record template pointer.</summary>
	public const uint SecondTemplateGlobal = 0x00A8F5E0;

	/// <summary>The second shared model archive.</summary>
	public const uint SecondArchiveGlobal = 0x00A8F604;

	/// <summary>The second set's texture list.</summary>
	public const uint SecondTexturesGlobal = 0x00A8F600;

	/// <summary>The second set's flag that is 0 once the first set-up case ran.</summary>
	public const uint SecondDrawFlagGlobal = 0x00A8F5FC;

	/// <summary>The second set's first fragment record template pointer.</summary>
	public const uint SecondFirstTemplateGlobal = 0x00A8F60C;

	/// <summary>The second set's second fragment record template pointer.</summary>
	public const uint SecondSecondTemplateGlobal = 0x00A8F608;

	/// <summary>The second set's draw callback.</summary>
	public const uint SecondDrawCallbackGlobal = 0x00A8F5E8;

	/// <summary>The second set's value read out of the model's node chain.</summary>
	public const uint SecondChainValueGlobal = 0x00A8F5F4;

	/// <summary>The second set's first cleared word.</summary>
	public const uint SecondDrawStateGlobal = 0x00A8F5EC;

	/// <summary>The second set's second cleared word.</summary>
	public const uint SecondDrawClearedGlobal = 0x00A8F5F0;

	/// <summary>The three floats <see cref="ResetFloats"/> stores.</summary>
	public const uint FloatsGlobal = 0x00A8F5B4;

	/// <summary>The word table whose records the entry sender rewrites.</summary>
	public const uint EntryTableGlobal = 0x00AB02BC;

	/// <summary>The largest index of <see cref="EntryTableGlobal"/>.</summary>
	public const int EntryTableLast = 0xB9F;

	/// <summary>The global the entry sender copies into its record (its third word).</summary>
	public const uint EntryRecordFirstGlobal = 0x00AAFCA0;

	/// <summary>The global the entry sender copies into its record (its last word).</summary>
	public const uint EntryRecordLastGlobal = 0x00A9C4F4;

	/// <summary>The float the entry sender returns in <c>st(0)</c>.</summary>
	public const uint EntryReturnGlobal = 0x009367D8;

	/// <summary>The float added to the object's +0x78 by the constructors.</summary>
	public const uint LiftGlobal = 0x009C77B0;

	/// <summary>The task list the fragments are created under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The collider template table the constructors pass.</summary>
	public const uint ColliderTable = 0x009C77AC;

	/// <summary>The vtable of the second-archive object.</summary>
	public const uint SecondArchiveVtable = 0x00B30D20;

	/// <summary>The vtable of the lit first-archive object.</summary>
	public const uint LitVtable = 0x00B30E80;

	/// <summary>The vtable of the plain first-archive object.</summary>
	public const uint PlainVtable = 0x00B30900;

	/// <summary>The type name global of <see cref="SecondArchiveVtable"/>.</summary>
	public const uint SecondArchiveTypeGlobal = 0x009C77A0;

	/// <summary>The type name global of <see cref="LitVtable"/>.</summary>
	public const uint LitTypeGlobal = 0x009C7794;

	/// <summary>The type name global of <see cref="PlainVtable"/>.</summary>
	public const uint PlainTypeGlobal = 0x009C77A8;

	/// <summary>The offset of the flags word the lit object marks.</summary>
	public const uint FlagsOffset = 0x30;

	/// <summary>The offset of the model.</summary>
	public const uint ModelOffset = 0x34;

	/// <summary>The offset of the position vector.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the rotation record whose second word is the draw angle.</summary>
	public const uint RotationOffset = 0x5C;

	/// <summary>The offset of the state word (1 once the object is broken or hit).</summary>
	public const uint StateOffset = 0x32E;

	/// <summary>The offset of the word the hit effect passes on.</summary>
	public const uint HitValueOffset = 0x368;

	/// <summary>The size of a fragment object.</summary>
	public const int FragmentSize = 0x234;

	/// <summary>The size of a fragment record in dwords.</summary>
	public const int RecordWords = 19;

	/// <summary>The size of a lit object.</summary>
	public const int LitObjectSize = 0x370;

	/// <summary>The size of a model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The effect kind spawned first at the break.</summary>
	public const uint FirstBreakEffect = 0x45;

	/// <summary>The effect kind spawned second at the break.</summary>
	public const uint SecondBreakEffect = 0x46;

	/// <summary>The flags the effects are spawned with.</summary>
	public const uint BreakEffectFlags = 0x40;

	/// <summary>The node flag the second set-up case sets on node 2.</summary>
	public const uint NodeFlag = 0x100000;

	/// <summary>
	/// The <c>0x0064E97C</c> constructor (ret 8): runs the base constructor with the two arguments, stores
	/// <see cref="SecondArchiveVtable"/>, takes entry 1 of the second archive as the model, initializes one collider and registers the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first constructor argument.</param>
	/// <param name="second">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064E97C)]
	public static void ConstructSecondArchive(uint instance, uint first, uint second, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructShardBase(instance, first, second);
		memory.WriteUInt32(instance, SecondArchiveVtable);
		uint type = memory.ReadUInt32(SecondArchiveTypeGlobal);
		uint archive = memory.ReadUInt32(SecondArchiveGlobal);
		memory.WriteUInt32(instance + 4, type);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(archive, 1));
		FinishConstruction(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x0064EE44</c> constructor (ret 8): like <see cref="ConstructPlain"/> with <see cref="LitVtable"/>, but it also clears the
	/// state word (+0x32E) and sets bits 29 and 30 of the flags (+0x30).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first constructor argument.</param>
	/// <param name="second">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064EE44)]
	public static void ConstructLit(uint instance, uint first, uint second, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructShardBase(instance, first, second);
		memory.WriteUInt32(instance, LitVtable);
		uint type = memory.ReadUInt32(LitTypeGlobal);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 4, type);
		memory.WriteUInt16(instance + StateOffset, 0);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(archive, 2));
		memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 0x60000000);
		FinishConstruction(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x0064EDC8</c> factory of the lit object (cdecl, one argument): allocates <see cref="LitObjectSize"/> bytes (<c>0x005CABA4</c>) and, when that succeeds,
	/// runs <see cref="ConstructLit"/> with the task list at <see cref="TaskListGlobal"/> and the argument.
	/// </summary>
	/// <param name="argument">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0064EDC8)]
	public static uint CreateLit(uint argument, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.AllocateObject(LitObjectSize);
		if (instance != 0)
		{
			ConstructLit(instance, memory.ReadUInt32(TaskListGlobal), argument, memory, host);
		}
		return instance;
	}

	/// <summary>
	/// The <c>0x0064EF28</c> constructor (ret 8): runs the base constructor with the two arguments, stores
	/// <see cref="PlainVtable"/>, takes entry 2 of the first archive as the model, initializes one collider and registers the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first constructor argument.</param>
	/// <param name="second">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064EF28)]
	public static void ConstructPlain(uint instance, uint first, uint second, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructShardBase(instance, first, second);
		memory.WriteUInt32(instance, PlainVtable);
		uint type = memory.ReadUInt32(PlainTypeGlobal);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 4, type);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(archive, 2));
		FinishConstruction(instance, memory, host);
	}

	/// <summary>The constructor tail: the colliders, the entity registration, the position copies at +0x74 and +0x300 and the lift of the height at +0x78.</summary>
	private static void FinishConstruction(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterEntity(instance);
		uint x = memory.ReadUInt32(instance + PositionOffset);
		uint y = memory.ReadUInt32(instance + PositionOffset + 4);
		uint z = memory.ReadUInt32(instance + PositionOffset + 8);
		memory.WriteUInt32(instance + 0x74, x);
		memory.WriteUInt32(instance + 0x78, y);
		memory.WriteUInt32(instance + 0x7C, z);
		memory.WriteUInt32(instance + 0x300, memory.ReadUInt32(instance + PositionOffset));
		memory.WriteUInt32(instance + 0x304, memory.ReadUInt32(instance + PositionOffset + 4));
		memory.WriteUInt32(instance + 0x308, memory.ReadUInt32(instance + PositionOffset + 8));
		double lifted = (double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x78))
			+ BitConverter.UInt32BitsToSingle(memory.ReadUInt32(LiftGlobal));
		memory.WriteUInt32(instance + 0x78, BitConverter.SingleToUInt32Bits((float)lifted));
	}

	/// <summary>
	/// The <c>0x0064EA4C</c> draw (thiscall): when the first archive is loaded and the state word (+0x32E, signed) is zero, draws the
	/// model (+0x34) at the position (+0x38) with the rotation record at +0x5C (<see cref="DrawModel"/>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064EA4C)]
	public static void DrawWhenIntact(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DrawIntact(instance, memory, host);
	}

	/// <summary>The <c>0x0064EFF8</c> draw (thiscall): the same code as <see cref="DrawWhenIntact"/>, kept as the second variant's virtual.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064EFF8)]
	public static void DrawWhenIntactTwin(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DrawIntact(instance, memory, host);
	}

	private static void DrawIntact(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		if (memory.ReadUInt32(ArchiveGlobal) == 0)
		{
			return;
		}
		if ((short)memory.ReadUInt16(instance + StateOffset) != 0)
		{
			return;
		}
		DrawModel(memory.ReadUInt32(instance + ModelOffset), instance + RotationOffset, instance + PositionOffset, memory, host);
	}

	/// <summary>
	/// The <c>0x0064EA84</c> model draw (registers: the model in <c>eax</c>, the rotation record in <c>ecx</c>, the position in <c>edx</c>): binds the
	/// texture list, pushes the matrix, translates to the position and rotates by the record's second word, then draws directly when
	/// <see cref="DirectDrawGlobal"/> is set and otherwise through the second draw path bracketed by the draw callback and the draw state swap; pops the matrix.
	/// </summary>
	/// <param name="model">The model.</param>
	/// <param name="rotation">The address of the rotation record.</param>
	/// <param name="position">The address of the position vector.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064EA84)]
	public static void DrawModel(uint model, uint rotation, uint position, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BindTextureList(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.Translate(position);
		host.RotateY(0, memory.ReadUInt32(rotation + 4));
		if (memory.ReadUInt32(DirectDrawGlobal) != 0)
		{
			host.DrawModelDirect(model);
		}
		else
		{
			uint callback = memory.ReadUInt32(DrawCallbackGlobal);
			if (callback != 0)
			{
				host.InvokeDrawCallback(callback, model, 0);
			}
			uint state = memory.ReadUInt32(DrawStateGlobal);
			memory.WriteUInt32(DrawFlagGlobal, 0);
			uint previous = host.SwapDrawState(state);
			host.DrawModelSecondPath(model);
			host.SwapDrawState(previous);
			callback = memory.ReadUInt32(DrawCallbackGlobal);
			if (callback != 0)
			{
				host.InvokeDrawCallback(callback, model, 1);
			}
		}
		host.PopMatrix();
	}

	/// <summary>The <c>0x0064EB14</c> hit effect (thiscall, ret 4): sends the entity effect event with the argument, the position (+0x38) and the word at +0x368.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064EB14)]
	public static void SendHitEffect(uint instance, uint argument, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SendEffectEvent(argument, instance + PositionOffset, memory.ReadUInt32(instance + HitValueOffset));
	}

	/// <summary>
	/// The <c>0x0064EB30</c> break (thiscall): unless the state word (+0x32E, signed) is 1, copies the two fragment records from
	/// <see cref="FirstTemplateGlobal"/> and <see cref="SecondTemplateGlobal"/>, gives each the object's position (+0x38..+0x40, the
	/// second word again at record word 14), entry 0 or 1 of the first archive as the model and <see cref="TexturesGlobal"/> as the textures, spawns effects 0x45 and 0x46
	/// at the position, constructs a fragment object for each record (skipped on a failed allocation) and plays the break sound.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064EB30)]
	public static void Break(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		BreakIntoFragments(instance, memory, host);
	}

	/// <summary>The <c>0x0064F190</c> break (thiscall): the same code as <see cref="Break"/>, kept as the second variant's virtual.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F190)]
	public static void BreakTwin(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		BreakIntoFragments(instance, memory, host);
	}

	private static void BreakIntoFragments(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		if ((short)memory.ReadUInt16(instance + StateOffset) == 1)
		{
			return;
		}
		Span<uint> first = stackalloc uint[RecordWords];
		Span<uint> second = stackalloc uint[RecordWords];
		CopyTemplate(memory.ReadUInt32(FirstTemplateGlobal), first, memory);
		CopyTemplate(memory.ReadUInt32(SecondTemplateGlobal), second, memory);
		FillRecord(instance, 0, first, memory, host);
		FillRecord(instance, 1, second, memory, host);
		uint position = instance + PositionOffset;
		host.StartEffect(position, FirstBreakEffect, BreakEffectFlags);
		host.StartEffect(position, SecondBreakEffect, BreakEffectFlags);
		SpawnFragment(first, memory, host);
		SpawnFragment(second, memory, host);
		host.PlayBreakSound(instance);
	}

	private static void CopyTemplate(uint template, Span<uint> record, INativeMemory memory)
	{
		for (int index = 0; index < RecordWords; index++)
		{
			record[index] = memory.ReadUInt32(template + 4u * (uint)index);
		}
	}

	private static void FillRecord(uint instance, int entry, Span<uint> record, INativeMemory memory, IShardBreakObjectHost host)
	{
		uint x = memory.ReadUInt32(instance + PositionOffset);
		uint y = memory.ReadUInt32(instance + PositionOffset + 4);
		uint z = memory.ReadUInt32(instance + PositionOffset + 8);
		record[3] = x;
		record[4] = y;
		record[5] = z;
		record[14] = y;
		record[16] = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entry);
		record[17] = memory.ReadUInt32(TexturesGlobal);
	}

	private static void SpawnFragment(ReadOnlySpan<uint> record, INativeMemory memory, IShardBreakObjectHost host)
	{
		uint fragment = host.AllocateObject(FragmentSize);
		if (fragment != 0)
		{
			host.ConstructFragment(fragment, memory.ReadUInt32(TaskListGlobal), record);
		}
	}

	/// <summary>
	/// The <c>0x0064F024</c> entry sender (vtable slot, thiscall, ret 8; both arguments are ignored): when the object's type word (+0x1C, as an unsigned
	/// word) is at least 0x1000 and the record linked at +0x80 indexes the table at <see cref="EntryTableGlobal"/> (index at record +4, 0 to 0xB9F),
	/// stores the first word 1 into that table entry (the second word stays), sends the record <c>{1, second word}</c>
	/// (<c>0x007B5038</c>) and then the 16-byte subcommand <c>{0x67, 4, type word, [0xAAFCA0], dword at +0x84, [0xA9C4F4]}</c>
	/// (<c>0x008003E0</c>). It returns the float at <see cref="EntryReturnGlobal"/> in <c>st(0)</c>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant.</returns>
	[Original(0x0064F024)]
	public static float SendEntry(uint instance, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float result = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(EntryReturnGlobal));
		if (memory.ReadUInt16(instance + 0x1C) < 0x1000)
		{
			return result;
		}
		uint link = memory.ReadUInt32(instance + 0x80);
		if (link == 0)
		{
			return result;
		}
		int index = (short)memory.ReadUInt16(link + 4);
		if (index < 0 || index > EntryTableLast)
		{
			return result;
		}
		uint table = memory.ReadUInt32(EntryTableGlobal);
		ushort second = memory.ReadUInt16(table + (uint)index * 4 + 2);
		table = memory.ReadUInt32(EntryTableGlobal);
		memory.WriteUInt16(table + (uint)index * 4, 1);
		memory.WriteUInt16(table + (uint)index * 4 + 2, second);
		Span<byte> entry = stackalloc byte[4];
		BitConverter.TryWriteBytes(entry, (ushort)1);
		BitConverter.TryWriteBytes(entry[2..], second);
		host.ApplyEntryRecord(instance, entry);
		Span<byte> record = stackalloc byte[0x10];
		record[0] = 0x67;
		record[1] = 4;
		BitConverter.TryWriteBytes(record[2..], memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(record[4..], memory.ReadUInt32(EntryRecordFirstGlobal));
		BitConverter.TryWriteBytes(record[8..], memory.ReadUInt32(instance + 0x84));
		BitConverter.TryWriteBytes(record[12..], memory.ReadUInt32(EntryRecordLastGlobal));
		host.DispatchSubcommand(record);
		return result;
	}

	/// <summary>
	/// The <c>0x0064F118</c> hit handler (thiscall, two arguments, ret 8): when the record's first word (signed) is 1 it, for a non-zero
	/// <paramref name="flag"/>, runs the virtual at +0x144; then marks the linked object (<c>0x008113BC</c>), sets bit 0 of the flags word (+8) and sets the
	/// state word (+0x32E) to 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The hit record's address.</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F118)]
	public static void HandleHit(uint instance, uint record, uint flag, INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(record) != 1)
		{
			return;
		}
		if (flag != 0)
		{
			host.CallSlot81(instance);
		}
		host.MarkLinkedObject(instance);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		memory.WriteUInt16(instance + StateOffset, 1);
	}

	/// <summary>The <c>0x0064F428</c> default setter: stores 1.0f, 8.0f and 1.5f at <see cref="FloatsGlobal"/>, +4 and +8.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0064F428)]
	public static void ResetFloats(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(FloatsGlobal, 0x3F800000);
		memory.WriteUInt32(FloatsGlobal + 4, 0x41000000);
		memory.WriteUInt32(FloatsGlobal + 8, 0x3FC00000);
	}

	/// <summary>The three set-up cases, chosen from the area id.</summary>
	private enum SetupCase
	{
		First,
		Second,
		Default,
	}

	/// <summary>The case the original's jump table gives for an area: ids 0x1C, 0x1D and 0x1F the second, 0x24 to 0x2C the first, everything else the default.</summary>
	private static SetupCase ChooseCase(int area)
	{
		switch (unchecked((uint)(area - 0x1C)))
		{
			case 0:
			case 1:
			case 3:
				return SetupCase.Second;
			case >= 8 and <= 16:
				return SetupCase.First;
			default:
				return SetupCase.Default;
		}
	}

	/// <summary>Allocates and loads a model archive; a failed allocation leaves the archive zero without loading.</summary>
	private static uint LoadNewArchive(int mode, uint record, IShardBreakObjectHost host)
	{
		uint archive = host.AllocateBlock(ArchiveSize);
		if (archive != 0)
		{
			host.LoadArchive(archive, mode, record);
		}
		return archive;
	}

	/// <summary>
	/// The <c>0x0064F448</c> resource set-up of the first set: clears <see cref="ArchiveGlobal"/>, sets <see cref="DirectDrawGlobal"/> and loads the archive and textures
	/// that the area selects (area 0x24 to 0x2C: archive file record 0x9C7784 with the texture list of entry 2, which also clears the direct-draw flag, and the draw
	/// callback with the value read from the second model's node chain; areas 0x1C, 0x1D and 0x1F, and every other area: archive record 0x9C7744 or 0x9C7704 with a loaded
	/// texture archive). It always stores the two fragment template pointers.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F448)]
	public static void SetUpFirstSet(INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(ArchiveGlobal, 0);
		memory.WriteUInt32(DirectDrawGlobal, 1);
		switch (ChooseCase(host.GetAreaId()))
		{
			case SetupCase.First:
				{
					uint archive = LoadNewArchive(1, 0x009C7784, host);
					memory.WriteUInt32(ArchiveGlobal, archive);
					memory.WriteUInt32(TexturesGlobal, host.GetArchiveTextures(archive, 2));
					memory.WriteUInt32(FirstTemplateGlobal, 0x009C7638);
					memory.WriteUInt32(SecondTemplateGlobal, 0x009C7684);
					memory.WriteUInt32(DirectDrawGlobal, 0);
					uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 2);
					uint value = ReadChainValue(model, memory);
					memory.WriteUInt32(ChainValueGlobal, value);
					memory.WriteUInt32(DrawCallbackGlobal, 0x0064D7F0);
					memory.WriteUInt32(DrawClearedGlobal, 0);
					memory.WriteUInt32(DrawStateGlobal, 0);
					break;
				}
			case SetupCase.Second:
				SetUpTextured(0x009C7744, 0x00936B18, memory, host);
				break;
			default:
				SetUpTextured(0x009C7704, 0x00936B30, memory, host);
				break;
		}
	}

	private static void SetUpTextured(uint record, uint name, INativeMemory memory, IShardBreakObjectHost host)
	{
		memory.WriteUInt32(ArchiveGlobal, LoadNewArchive(5, record, host));
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(name));
		memory.WriteUInt32(FirstTemplateGlobal, 0x009C75A0);
		memory.WriteUInt32(SecondTemplateGlobal, 0x009C75EC);
	}

	/// <summary>Follows the model's node chain: +0x2C, +0x30, +4 and +4.</summary>
	private static uint ReadChainValue(uint model, INativeMemory memory)
	{
		uint node = memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 0x30);
		return memory.ReadUInt32(memory.ReadUInt32(node + 4) + 4);
	}

	/// <summary>
	/// The <c>0x0064F674</c> resource set-up of the second set: clears <see cref="SecondArchiveGlobal"/> and <see cref="SecondTexturesGlobal"/> and sets
	/// <see cref="SecondDrawFlagGlobal"/>, then loads by area (0x24 to 0x2C: archive record 0x9C7764 with the texture list of entry 1, which clears the flag, and the
	/// draw callback 0x0064D770; 0x1C, 0x1D and 0x1F: record 0x9C7724, texture archive 0x936ADC and node 2's flag bit 20; others: record 0x9C76E0 and
	/// one of two texture archives chosen by <c>0x0078B220</c>). While the flag is still set it finally inserts the motion entry for model 1.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F674)]
	public static void SetUpSecondSet(INativeMemory memory, IShardBreakObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(SecondArchiveGlobal, 0);
		memory.WriteUInt32(SecondDrawFlagGlobal, 1);
		memory.WriteUInt32(SecondTexturesGlobal, 0);
		switch (ChooseCase(host.GetAreaId()))
		{
			case SetupCase.First:
				{
					uint archive = LoadNewArchive(1, 0x009C7764, host);
					memory.WriteUInt32(SecondArchiveGlobal, archive);
					memory.WriteUInt32(SecondTexturesGlobal, host.GetArchiveTextures(archive, 1));
					memory.WriteUInt32(SecondFirstTemplateGlobal, 0x009C74F0);
					memory.WriteUInt32(SecondSecondTemplateGlobal, 0x009C753C);
					memory.WriteUInt32(SecondDrawFlagGlobal, 0);
					uint model = host.GetArchiveModel(memory.ReadUInt32(SecondArchiveGlobal), 1);
					uint value = ReadChainValue(model, memory);
					memory.WriteUInt32(SecondChainValueGlobal, value);
					memory.WriteUInt32(SecondDrawCallbackGlobal, 0x0064D770);
					memory.WriteUInt32(SecondDrawClearedGlobal, 0);
					memory.WriteUInt32(SecondDrawStateGlobal, 0);
					break;
				}
			case SetupCase.Second:
				{
					memory.WriteUInt32(SecondArchiveGlobal, LoadNewArchive(5, 0x009C7724, host));
					uint textures = host.LoadTextureArchive(0x00936ADC);
					uint archive = memory.ReadUInt32(SecondArchiveGlobal);
					memory.WriteUInt32(SecondFirstTemplateGlobal, 0x009C7458);
					memory.WriteUInt32(SecondTexturesGlobal, textures);
					memory.WriteUInt32(SecondSecondTemplateGlobal, 0x009C74A4);
					uint node = host.FindModelNode(host.GetArchiveModel(archive, 1), 2);
					if (node != 0)
					{
						memory.WriteUInt32(node, memory.ReadUInt32(node) | NodeFlag);
					}
					break;
				}
			default:
				{
					memory.WriteUInt32(SecondArchiveGlobal, LoadNewArchive(5, 0x009C76E0, host));
					uint textures = host.UsesAlternateTextures() != 0 ? host.LoadTextureArchive(0x00936AF0) : host.LoadTextureArchive(0x00936B04);
					memory.WriteUInt32(SecondTexturesGlobal, textures);
					memory.WriteUInt32(SecondFirstTemplateGlobal, 0x009C73C0);
					memory.WriteUInt32(SecondSecondTemplateGlobal, 0x009C740C);
					break;
				}
		}
		if (memory.ReadUInt32(SecondDrawFlagGlobal) != 0)
		{
			uint model = host.GetArchiveModel(memory.ReadUInt32(SecondArchiveGlobal), 1);
			host.InsertMotionEntry(1, model, memory.ReadUInt32(SecondTexturesGlobal), 0x41100000, 0);
		}
	}
}
