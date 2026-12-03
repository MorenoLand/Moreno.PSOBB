using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the model field objects: field entities built on the base constructor <c>0x0064DF84</c> that
/// draw a model part chain and break into effects.
/// </summary>
public interface IModelFieldObjectHost : INativeObjectHost
{
	/// <summary>0x0064DF84: the field object constructor (thiscall, ret 8): parent task, then constructor argument.</summary>
	void ConstructFieldObject(uint instance, uint parent, uint argument);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterFieldEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x0078638C: the field entity base destructor (thiscall).</summary>
	void DestroyFieldBase(uint instance);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x00617784: the destructor of the parent class that the destructor on vtable 0x00B261A0 chains to (thiscall).</summary>
	void DestroyParentOfB261A0(uint instance);

	/// <summary>0x0061758C: the destructor of the parent class that the destructor on vtable 0x00B25EE0 chains to (thiscall).</summary>
	void DestroyParentOfB25EE0(uint instance);

	/// <summary>0x0050B510: spawns the effect <paramref name="effect"/> at a position vector (cdecl).</summary>
	void SpawnEffect(uint position, int effect);

	/// <summary>0x006441F4: constructs an effect object with its 19 parameter dwords (thiscall, ret 8).</summary>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters);

	/// <summary>0x0064DE10: plays the positional sound of the object (thiscall).</summary>
	void PlayObjectSound(uint instance);

	/// <summary>0x005C9874: sends the entity's effect event (cdecl): object, position vector and value.</summary>
	void SendEntityEvent(uint instance, uint position, int value);

	/// <summary>0x008113BC: raises the update flag on the object's entity record (cdecl).</summary>
	void FlagEntityRecord(uint instance);

	/// <summary>Calls the vtable slot target <paramref name="target"/> with the object in <c>ecx</c> (thiscall, no arguments).</summary>
	void CallVirtual(uint instance, uint target);

	/// <summary>0x0082D7B0: pushes a copy of the matrix stack head.</summary>
	void PushMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextureList(uint list);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModelNode(uint node);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082DBAC: the render-state call made before the overlay part is drawn.</summary>
	void BeginOverlay();

	/// <summary>0x0082DAB0: the render-state call made after the overlay part is drawn.</summary>
	void EndOverlay();

	/// <summary>0x007B5038: applies a two-word table record to the object (thiscall, ret 4).</summary>
	void ApplyTableRecord(uint instance, ReadOnlySpan<byte> record);

	/// <summary>0x008003E0: broadcasts and dispatches a subcommand record (<c>ecx</c> points at the record).</summary>
	void DispatchSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x00807AC0: the current operation mode.</summary>
	int GetCurrentMode();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x005B7A84: loads a motion archive into <paramref name="archive"/> (thiscall, ret 0x14).</summary>
	void LoadMotionArchive(uint archive, int mode, uint names, int third, int fourth, int fifth);

	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00772E60: the melee hit test (thiscall, ret 8).</summary>
	uint TestMeleeHit(uint instance, uint first, uint second);

	/// <summary>0x00773AFC: the technique damage (thiscall, ret 0x18), returned in <c>st0</c>.</summary>
	float ApplyTechniqueDamage(uint instance, uint first, uint second, uint third, uint fourth, int fifth, int sixth);

	/// <summary>0x0077758C: the hitbox evaluation (thiscall, ret 0xC).</summary>
	uint EvaluateHitbox(uint instance, uint first, uint second, uint third);

	/// <summary>0x007775EC: marks a hitbox as struck (thiscall, ret 0xC).</summary>
	uint MarkHitboxStruck(uint instance, uint first, uint second, uint third);
}

/// <summary>
/// The model field objects on the vtables <c>0x00B26300</c>, <c>0x00B26460</c>, <c>0x00B265C0</c> and <c>0x00B261A0</c>:
/// field entities that draw a three-part model chain and, once triggered, break into two effects.
/// </summary>
public static class ModelFieldObject
{
	/// <summary>The vtable of the object the constructor at <c>0x00617C98</c> builds.</summary>
	public const uint VtableB26300 = 0x00B26300;

	/// <summary>The vtable the base constructor at <c>0x00617CBC</c> leaves while it runs.</summary>
	public const uint VtableB25D80 = 0x00B25D80;

	/// <summary>The vtable of the object the constructor at <c>0x00617E1C</c> builds.</summary>
	public const uint VtableB26460 = 0x00B26460;

	/// <summary>The vtable the constructor at <c>0x00618638</c> and the destructor at <c>0x006185E8</c> store.</summary>
	public const uint VtableB25EE0 = 0x00B25EE0;

	/// <summary>The vtable of the object the constructor at <c>0x006183E4</c> builds.</summary>
	public const uint VtableB265C0 = 0x00B265C0;

	/// <summary>The vtable the base constructor at <c>0x00618408</c> leaves while it runs.</summary>
	public const uint VtableB26040 = 0x00B26040;

	/// <summary>The vtable the constructor at <c>0x00618560</c> and the destructor at <c>0x00618510</c> store.</summary>
	public const uint VtableB261A0 = 0x00B261A0;

	/// <summary>The vtable the destructor at <c>0x00618940</c> stores.</summary>
	public const uint VtableB267C0 = 0x00B267C0;

	/// <summary>The global holding the parent task passed to the field object constructor.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The global holding the model archive.</summary>
	public const uint ModelArchiveGlobal = 0x00A8EB40;

	/// <summary>The global holding the table of three loaded texture archives.</summary>
	public const uint TextureTableGlobal = 0x00A8EB3C;

	/// <summary>The collider template table passed to the collider initializer.</summary>
	public const uint ColliderTemplate = 0x009C4B58;

	/// <summary>The float added to the model height at <c>+0x78</c> by the base constructors.</summary>
	public const uint HeightOffsetGlobal = 0x009C4B5C;

	/// <summary>The class id the object with textures from the table (<c>0x00618560</c>) shares with its break check.</summary>
	public const uint BreakClassIdGlobal = 0x009C4B54;

	/// <summary>The global holding the area index that selects the archive set.</summary>
	public const uint AreaSelectGlobal = 0x009F9860;

	/// <summary>The table of the entity word pairs.</summary>
	public const uint EntityTableGlobal = 0x00AB02BC;

	/// <summary>The first break effect's parameter table.</summary>
	public const uint FirstEffectTable = 0x009304E0;

	/// <summary>The second break effect's parameter table.</summary>
	public const uint SecondEffectTable = 0x00930480;

	/// <summary>The float returned by the activation step.</summary>
	public const uint ActivationResultGlobal = 0x00930538;

	/// <summary>The float returned by the technique forwarder when the object is not ready.</summary>
	public const uint IdleTechniqueResultGlobal = 0x00930810;

	/// <summary>The offset of the word that is nonzero once the object has broken.</summary>
	public const uint StateOffset = 0x32E;

	private const uint ClassIdB25D80 = 0x009C4B3C;
	private const uint ClassIdB26300 = 0x009C4B40;
	private const uint ClassIdB25EE0 = 0x009C4B44;
	private const uint ClassIdB26460 = 0x009C4B48;
	private const uint ClassIdB26040 = 0x009C4B4C;
	private const uint ClassIdB265C0 = 0x009C4B50;
	private const uint ClassIdB261A0 = 0x009C4B54;

	/// <summary>Constructs the object on vtable 0x00B26300 on top of the base at 0x00617CBC.</summary>
	[Original(0x00617C98)]
	public static uint ConstructB26300(uint instance, uint argument, INativeMemory memory, IModelFieldObjectHost host)
	{
		ConstructBaseB25D80(instance, argument, memory, host);
		memory.WriteUInt32(instance, VtableB26300);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassIdB26300));
		return instance;
	}

	/// <summary>Constructs the object on vtable 0x00B26460 on top of the constructor at 0x00618638.</summary>
	[Original(0x00617E1C)]
	public static uint ConstructB26460(uint instance, uint argument, INativeMemory memory, IModelFieldObjectHost host)
	{
		ConstructB25EE0(instance, argument, memory, host);
		memory.WriteUInt32(instance, VtableB26460);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassIdB26460));
		return instance;
	}

	/// <summary>Constructs the object on vtable 0x00B265C0 on top of the base at 0x00618408.</summary>
	[Original(0x006183E4)]
	public static uint ConstructB265C0(uint instance, uint argument, INativeMemory memory, IModelFieldObjectHost host)
	{
		ConstructBaseB26040(instance, argument, memory, host);
		memory.WriteUInt32(instance, VtableB265C0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassIdB265C0));
		return instance;
	}

	/// <summary>Constructs the object on vtable 0x00B25EE0 on top of the base at 0x00617CBC and takes the first loaded texture archive.</summary>
	[Original(0x00618638)]
	public static uint ConstructB25EE0(uint instance, uint argument, INativeMemory memory, IModelFieldObjectHost host)
	{
		ConstructBaseB25D80(instance, argument, memory, host);
		memory.WriteUInt32(instance, VtableB25EE0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassIdB25EE0));
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(TextureTableGlobal)));
		return instance;
	}

	/// <summary>Constructs the object on vtable 0x00B261A0 on top of the base at 0x00618408 and takes the first loaded texture archive.</summary>
	[Original(0x00618560)]
	public static uint ConstructB261A0(uint instance, uint argument, INativeMemory memory, IModelFieldObjectHost host)
	{
		ConstructBaseB26040(instance, argument, memory, host);
		memory.WriteUInt32(instance, VtableB261A0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassIdB261A0));
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(TextureTableGlobal)));
		return instance;
	}

	/// <summary>The base constructor that leaves vtable 0x00B25D80: field object, colliders, registration, position copies and archive entry 0.</summary>
	[Original(0x00617CBC)]
	public static uint ConstructBaseB25D80(uint instance, uint argument, INativeMemory memory, IModelFieldObjectHost host) =>
		ConstructModelBase(instance, argument, VtableB25D80, ClassIdB25D80, memory, host);

	/// <summary>The base constructor that leaves vtable 0x00B26040: the same steps as 0x00617CBC with its own class id.</summary>
	[Original(0x00618408)]
	public static uint ConstructBaseB26040(uint instance, uint argument, INativeMemory memory, IModelFieldObjectHost host) =>
		ConstructModelBase(instance, argument, VtableB26040, ClassIdB26040, memory, host);

	private static uint ConstructModelBase(uint instance, uint argument, uint vtable, uint classIdGlobal, INativeMemory memory, IModelFieldObjectHost host)
	{
		host.ConstructFieldObject(instance, memory.ReadUInt32(ParentTaskGlobal), argument);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(classIdGlobal));
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.RegisterFieldEntity(instance);

		memory.WriteUInt32(instance + 0x74, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x78, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x7C, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0x300, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x304, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x308, memory.ReadUInt32(instance + 0x40));
		float height = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x78));
		float offset = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(HeightOffsetGlobal));
		memory.WriteUInt32(instance + 0x78, BitConverter.SingleToUInt32Bits((float)((double)height + offset)));

		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ModelArchiveGlobal), 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ModelArchiveGlobal), 0));
		return instance;
	}

	/// <summary>Draws the model, its second part and its third (overlay) part under the object's translation and yaw.</summary>
	[Original(0x00617E40)]
	public static void Draw(uint instance, INativeMemory memory, IModelFieldObjectHost host)
	{
		if (memory.ReadUInt32(ModelArchiveGlobal) == 0 || (short)memory.ReadUInt16(instance + StateOffset) != 0)
			return;

		host.PushMatrix();
		host.Translate(instance + 0x38);
		host.RotateY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextureList(memory.ReadUInt32(instance + 0x24));

		uint part = memory.ReadUInt32(instance + 0x34);
		host.PushMatrix();
		host.Translate(part + 8);
		host.DrawModelNode(memory.ReadUInt32(part + 4));

		part = memory.ReadUInt32(part + 0x2C);
		host.PushMatrix();
		host.Translate(part + 8);
		host.DrawModelNode(memory.ReadUInt32(part + 4));
		host.PopMatrix();

		part = memory.ReadUInt32(part + 0x30);
		host.PushMatrix();
		host.Translate(part + 8);
		host.BeginOverlay();
		host.DrawModelNode(memory.ReadUInt32(part + 4));
		host.EndOverlay();
		host.PopMatrix();
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// For a numbered entity (id at least 0x1000) with an entity record whose table index is valid: sets the table slot's first word
	/// to 1, applies the record and broadcasts subcommand 0x67. Returns the activation constant.
	/// </summary>
	[Original(0x00617EEC)]
	public static float BroadcastActivation(uint instance, INativeMemory memory, IModelFieldObjectHost host)
	{
		ushort id = memory.ReadUInt16(instance + 0x1C);
		uint entity = memory.ReadUInt32(instance + 0x80);
		if (id >= 0x1000 && entity != 0)
		{
			int index = (short)memory.ReadUInt16(entity + 4);
			if (index >= 0 && index <= 0xB9F)
			{
				uint slot = memory.ReadUInt32(EntityTableGlobal) + (uint)index * 4;
				ushort second = memory.ReadUInt16(slot + 2);
				memory.WriteUInt16(slot, 1);
				memory.WriteUInt16(slot + 2, second);
				host.ApplyTableRecord(instance, [1, 0, (byte)second, (byte)(second >> 8)]);

				uint position = memory.ReadUInt32(0x00AAFCA0);
				uint link = memory.ReadUInt32(instance + 0x84);
				uint owner = memory.ReadUInt32(0x00A9C4F4);
				byte[] record = new byte[16];
				record[0] = 0x67;
				record[1] = 4;
				BitConverter.TryWriteBytes(record.AsSpan(2), id);
				BitConverter.TryWriteBytes(record.AsSpan(4), position);
				BitConverter.TryWriteBytes(record.AsSpan(8), link);
				BitConverter.TryWriteBytes(record.AsSpan(12), owner);
				host.DispatchSubcommand(record);
			}
		}

		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ActivationResultGlobal));
	}

	/// <summary>When the first word of the record is 1: optionally runs the vtable slot +0x144, marks the object broken, flags its entity record and sets bit 0 of the word at +8.</summary>
	[Original(0x00617FE0)]
	public static void MarkBroken(uint instance, uint record, uint notify, INativeMemory memory, IModelFieldObjectHost host)
	{
		if ((short)memory.ReadUInt16(record) != 1)
			return;
		if (notify != 0)
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x144));
		FinishMarkBroken(instance, memory, host);
	}

	/// <summary>Like <see cref="MarkBroken"/>, but also sends the entity event with the object's position after the vtable call.</summary>
	[Original(0x00618590)]
	public static void MarkBrokenWithEvent(uint instance, uint record, uint notify, INativeMemory memory, IModelFieldObjectHost host)
	{
		if ((short)memory.ReadUInt16(record) != 1)
			return;
		if (notify != 0)
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x144));
			host.SendEntityEvent(instance, instance + 0x38, 1);
		}

		FinishMarkBroken(instance, memory, host);
	}

	private static void FinishMarkBroken(uint instance, INativeMemory memory, IModelFieldObjectHost host)
	{
		memory.WriteUInt16(instance + StateOffset, 1);
		host.FlagEntityRecord(instance);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>Spawns the two break effects (ids 0x45 and 0x46) and the two effect objects built from the parameter tables, then plays the sound; does nothing once broken.</summary>
	[Original(0x0061802C)]
	public static void SpawnBreakEffects(uint instance, INativeMemory memory, IModelFieldObjectHost host)
	{
		if ((short)memory.ReadUInt16(instance + StateOffset) == 1)
			return;

		uint[] first = ReadEffectParameters(instance, FirstEffectTable, 1, memory, host);
		uint[] second = ReadEffectParameters(instance, SecondEffectTable, 2, memory, host);
		if (memory.ReadUInt32(instance + 4) == memory.ReadUInt32(BreakClassIdGlobal))
		{
			uint table = memory.ReadUInt32(TextureTableGlobal);
			first[17] = memory.ReadUInt32(table + 4);
			second[17] = memory.ReadUInt32(table + 8);
		}

		host.SpawnEffect(instance + 0x38, 0x45);
		host.SpawnEffect(instance + 0x38, 0x46);

		uint effect = host.Allocate(0x234);
		if (effect != 0)
			host.ConstructEffect(effect, memory.ReadUInt32(ParentTaskGlobal), first);
		effect = host.Allocate(0x234);
		if (effect != 0)
			host.ConstructEffect(effect, memory.ReadUInt32(ParentTaskGlobal), second);
		host.PlayObjectSound(instance);
	}

	private static uint[] ReadEffectParameters(uint instance, uint table, int entry, INativeMemory memory, IModelFieldObjectHost host)
	{
		uint[] values = new uint[19];
		for (int i = 0; i < values.Length; i++)
			values[i] = memory.ReadUInt32(table + (uint)(4 * i));
		values[3] = memory.ReadUInt32(instance + 0x38);
		values[4] = memory.ReadUInt32(instance + 0x3C);
		values[5] = memory.ReadUInt32(instance + 0x40);
		values[14] = memory.ReadUInt32(instance + 0x3C);
		values[16] = host.GetArchiveModel(memory.ReadUInt32(ModelArchiveGlobal), entry);
		values[17] = host.GetArchiveTextures(memory.ReadUInt32(ModelArchiveGlobal), entry);
		return values;
	}

	/// <summary>Stores the three effect scale floats (1.0, 8.0, 1.5) at 0x00A8EB30.</summary>
	[Original(0x006184F0)]
	public static void SetEffectScales(INativeMemory memory)
	{
		memory.WriteUInt32(0x00A8EB30, 0x3F800000);
		memory.WriteUInt32(0x00A8EB34, 0x41000000);
		memory.WriteUInt32(0x00A8EB38, 0x3FC00000);
	}

	/// <summary>Stores vtable 0x00B261A0, then runs the parent destructor.</summary>
	[Original(0x00618510)]
	public static void DestroyB261A0(uint instance, INativeMemory memory, IModelFieldObjectHost host)
	{
		memory.WriteUInt32(instance, VtableB261A0);
		host.DestroyParentOfB261A0(instance);
	}

	/// <summary>Stores vtable 0x00B25EE0, then runs the parent destructor.</summary>
	[Original(0x006185E8)]
	public static void DestroyB25EE0(uint instance, INativeMemory memory, IModelFieldObjectHost host)
	{
		memory.WriteUInt32(instance, VtableB25EE0);
		host.DestroyParentOfB25EE0(instance);
	}

	/// <summary>Stores vtable 0x00B267C0, unregisters the field entity, releases the colliders and runs the field base destructor.</summary>
	[Original(0x00618940)]
	public static void DestroyB267C0(uint instance, INativeMemory memory, IModelFieldObjectHost host)
	{
		memory.WriteUInt32(instance, VtableB267C0);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The deleting destructor of <see cref="DestroyB261A0"/>: frees the object when bit 0 of the flags is set.</summary>
	[Original(0x006188D4)]
	public static void DeleteB261A0(uint instance, int flags, INativeMemory memory, IModelFieldObjectHost host) =>
		NativeObjects.Delete(instance, flags, self => DestroyB261A0(self, memory, host), host);

	/// <summary>The deleting destructor of <see cref="DestroyB25EE0"/>: frees the object when bit 0 of the flags is set.</summary>
	[Original(0x006188F8)]
	public static void DeleteB25EE0(uint instance, int flags, INativeMemory memory, IModelFieldObjectHost host) =>
		NativeObjects.Delete(instance, flags, self => DestroyB25EE0(self, memory, host), host);

	/// <summary>The deleting destructor of <see cref="DestroyB267C0"/>: frees the object when bit 0 of the flags is set.</summary>
	[Original(0x0061891C)]
	public static void DeleteB267C0(uint instance, int flags, INativeMemory memory, IModelFieldObjectHost host) =>
		NativeObjects.Delete(instance, flags, self => DestroyB267C0(self, memory, host), host);

	/// <summary>
	/// Loads the effect model archive (into 0x00A8EB40) and the three texture archives (into the table at 0x00A8EB3C) for the
	/// current mode; the area word at 0x009F9860 equal to 1 selects the mode specific archive sets.
	/// </summary>
	[Original(0x00618668)]
	public static void LoadEffectArchives(INativeMemory memory, IModelFieldObjectHost host)
	{
		int mode = host.GetCurrentMode();
		uint names = 0x009C4AEC;
		uint first = 0x00930754, second = 0x00930770, third = 0x00930790;
		if (memory.ReadUInt32(AreaSelectGlobal) == 1)
		{
			if (mode is 0x10 or 0x15 or 0x16 or 0x21)
			{
				names = 0x009C4B2C;
				(first, second, third) = (0x009306AC, 0x009306C0, 0x009306DC);
			}
			else if (mode is 0x11 or 0x13 or 0x14 or 0x20)
			{
				names = 0x009C4B0C;
				(first, second, third) = (0x009306F8, 0x00930714, 0x00930734);
			}
		}

		uint archive = host.NewMemory(0x440);
		if (archive != 0)
			host.LoadMotionArchive(archive, 1, names, 0, 0, 0);
		memory.WriteUInt32(ModelArchiveGlobal, archive);

		memory.WriteUInt32(TextureTableGlobal, host.NewMemory(0xC));
		uint loaded = host.LoadTextureArchive(first);
		memory.WriteUInt32(memory.ReadUInt32(TextureTableGlobal), loaded);
		loaded = host.LoadTextureArchive(second);
		memory.WriteUInt32(memory.ReadUInt32(TextureTableGlobal) + 4, loaded);
		loaded = host.LoadTextureArchive(third);
		memory.WriteUInt32(memory.ReadUInt32(TextureTableGlobal) + 8, loaded);
	}

	/// <summary>Forwards the melee hit test when the object is ready (state word nonzero); otherwise 0.</summary>
	[Original(0x006189A8)]
	public static uint ForwardMeleeHit(uint instance, uint first, uint second, INativeMemory memory, IModelFieldObjectHost host) =>
		(short)memory.ReadUInt16(instance + StateOffset) == 0 ? 0 : host.TestMeleeHit(instance, first, second);

	/// <summary>Forwards the technique damage with two trailing -1 arguments when the object is ready; otherwise returns the idle constant.</summary>
	[Original(0x006189C8)]
	public static float ForwardTechniqueDamage(uint instance, uint first, uint second, uint third, uint fourth, INativeMemory memory, IModelFieldObjectHost host) =>
		(short)memory.ReadUInt16(instance + StateOffset) == 0
			? BitConverter.UInt32BitsToSingle(memory.ReadUInt32(IdleTechniqueResultGlobal))
			: host.ApplyTechniqueDamage(instance, first, second, third, fourth, -1, -1);

	/// <summary>Forwards the hitbox evaluation when the object is ready; otherwise 0.</summary>
	[Original(0x006189FC)]
	public static uint ForwardHitboxEvaluation(uint instance, uint first, uint second, uint third, INativeMemory memory, IModelFieldObjectHost host) =>
		(short)memory.ReadUInt16(instance + StateOffset) == 0 ? 0 : host.EvaluateHitbox(instance, first, second, third);

	/// <summary>Forwards the hitbox struck marking when the object is ready; otherwise 0.</summary>
	[Original(0x00618A20)]
	public static uint ForwardHitboxStruck(uint instance, uint first, uint second, uint third, INativeMemory memory, IModelFieldObjectHost host) =>
		(short)memory.ReadUInt16(instance + StateOffset) == 0 ? 0 : host.MarkHitboxStruck(instance, first, second, third);

	/// <summary>The virtual override that ignores its two arguments and returns (ret 8).</summary>
	[Original(0x00618A44)]
	public static void IgnoreTwoArguments()
	{
	}
}
