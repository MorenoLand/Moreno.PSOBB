namespace PsoBB.Game;

/// <summary>
/// One 208-byte effect spawn record created by <see cref="EffectSpawn.Create"/> and linked into a
/// render list by the constructor inlined from <c>0x008193CC</c>. The original intrusive ring links
/// at <c>+0x0C</c>/<c>+0x10</c> hold managed object references; the packable state is modeled below.
/// </summary>
public sealed class EffectSpawnRecord
{
	/// <summary>Record vtable tag written at <c>+0x00</c> (address of <c>off_AFF308</c>).</summary>
	public const uint RecordVtableTag = 0x00AFF308u;

	/// <summary>Gets or sets the owning render list object pointer stored at <c>+0x14</c> and <c>+0x5C</c> by the <c>0x008193CC</c> link step.</summary>
	public uint ListOwner { get; set; }

	/// <summary>Gets or sets the value at <c>+0x34</c> (<c>1</c> from <c>0x0050B7A4</c>, <c>0</c> from <c>0x0050AC1C</c>).</summary>
	public int Field34 { get; set; }

	/// <summary>Gets or sets the value at <c>+0x38</c> (<c>a3</c> of <c>0x0050AC1C</c>; zero from <c>0x0050B7A4</c>).</summary>
	public int Param38 { get; set; }

	/// <summary>Gets or sets the value at <c>+0x3C</c> (<c>a4</c> of <c>0x0050AC1C</c>; zero from <c>0x0050B7A4</c>).</summary>
	public int Param3C { get; set; }

	/// <summary>Gets or sets the scale written as <c>1.0</c> at <c>+0x24</c>.</summary>
	public float Scale24 { get; set; } = 1f;

	/// <summary>Gets or sets the sprite definition base pointer stored at <c>+0x28</c>.</summary>
	public uint DefinitionBase { get; set; }

	/// <summary>Gets or sets the caller flags stored at <c>+0x2C</c>.</summary>
	public short Flags { get; set; }

	/// <summary>Gets or sets the entity tag word at <c>+0x30</c>; starts at <c>-1</c> until <see cref="EffectSpawn.SetEntityTag"/>.</summary>
	public short Tag { get; set; } = -1;

	/// <summary>Gets or sets the scale written as <c>1.0</c> at <c>+0x44</c>.</summary>
	public float Scale44 { get; set; } = 1f;

	/// <summary>Gets or sets the scale written as <c>1.0</c> at <c>+0x48</c>.</summary>
	public float Scale48 { get; set; } = 1f;

	/// <summary>Gets or sets the scale written as <c>1.0</c> at <c>+0x64</c>.</summary>
	public float Scale64 { get; set; } = 1f;

	/// <summary>Gets or sets the scale written as <c>1.0</c> at <c>+0x68</c>.</summary>
	public float Scale68 { get; set; } = 1f;

	/// <summary>Gets or sets the copied caller vector dword at <c>+0x6C</c>.</summary>
	public uint Vector6C { get; set; }

	/// <summary>Gets or sets the copied caller vector dword at <c>+0x70</c>.</summary>
	public uint Vector70 { get; set; }

	/// <summary>Gets or sets the copied caller vector dword at <c>+0x74</c>.</summary>
	public uint Vector74 { get; set; }

	/// <summary>Gets or sets the secondary vector dword at <c>+0x78</c>.</summary>
	public uint Vector78 { get; set; }

	/// <summary>Gets or sets the secondary vector dword at <c>+0x7C</c>.</summary>
	public uint Vector7C { get; set; }

	/// <summary>Gets or sets the secondary vector dword at <c>+0x80</c>.</summary>
	public uint Vector80 { get; set; }

	/// <summary>Gets or sets whether <c>+0x5C</c> binds to the record itself instead of the render list owner.</summary>
	public bool IsSelfOwned { get; set; }
}

/// <summary>
/// 116-byte hit-beam effect record allocated by <see cref="EffectSpawn.CreateHitBeamRecord"/> (<c>0x0050325C</c>).
/// </summary>
public sealed class HitBeamRecord
{
	/// <summary>Gets or sets the primary vtable tag (<c>0x00AFE868</c> or <c>0x00AFE998</c>).</summary>
	public uint VtableTag { get; set; }

	/// <summary>Gets or sets the secondary table tag (<c>0x009B950C</c> or <c>0x009BA420</c>).</summary>
	public uint SecondaryTableTag { get; set; }

	/// <summary>Gets or sets the list owner pointer (<c>0x00ACA334</c>).</summary>
	public uint ListOwner { get; set; }

	/// <summary>Gets or sets the world hit origin (<c>+0x20..+0x28</c>).</summary>
	public Mathematics.Vector3 Position { get; set; }

	/// <summary>Gets or sets the scale vector (<c>(1, 1, 1)</c> at <c>+0x3C..+0x44</c>).</summary>
	public Mathematics.Vector3 Scale { get; set; } = new(1.0f, 1.0f, 1.0f);

	/// <summary>Gets or sets the secondary unit-scale vector written by <c>0x00501478</c> at <c>+0x30..+0x38</c>.</summary>
	public Mathematics.Vector3 SecondaryScale { get; set; }

	/// <summary>Gets or sets the active scale multiplier at <c>+0x2C</c> (<c>1.0f</c> for critical hit flashes).</summary>
	public float AlphaScale { get; set; }

	/// <summary>Gets or sets the cleared tail field at <c>+0x70</c>.</summary>
	public int TailWord { get; set; }
}

/// <summary>
/// Creates effect spawn records from the sprite definition tables and tags them with entity ids
/// (<c>0x0050A0EC</c>, <c>0x0050A3A0</c>, <c>0x0050A664</c>, <c>0x0050A984</c>, <c>0x0050AC1C</c>,
/// <c>0x0050AF30</c>, <c>0x0050B1DC</c>, <c>0x0050B510</c>, <c>0x0050B7A4</c>, <c>0x0050BAB4</c>,
/// <c>0x0050BD5C</c>, <c>0x00508F14</c>). The original heap allocator (<c>0x005CABA4</c>, <c>0x007A8A38</c>)
/// and list-link constructor (<c>0x008193CC</c>) are replaced by managed allocation.
/// </summary>
public static class EffectSpawn
{
	/// <summary>Gets or sets the sprite table entry count (<c>0x009BB1C8</c>).</summary>
	[OriginalGlobal(0x009BB1C8)]
	public static int SpriteCount { get; set; } = 1;

	/// <summary>Gets or sets the standard sprite definition table base (<c>0x00A72CD0</c>; entries are 152 bytes).</summary>
	[OriginalGlobal(0x00A72CD0)]
	public static uint StandardTableBase { get; set; }

	/// <summary>Gets or sets the extended sprite definition table base (<c>0x00A72CCC</c>).</summary>
	[OriginalGlobal(0x00A72CCC)]
	public static uint ExtendedTableBase { get; set; }

	/// <summary>Gets or sets the default render list object pointer (<c>0x00ACA344</c>).</summary>
	[OriginalGlobal(0x00ACA344)]
	public static uint DefaultListOwner { get; set; }

	/// <summary>Gets or sets the alternate render list object pointer selected by flags <c>0x800</c> and <c>0x4000</c> (<c>0x00ACA328</c>).</summary>
	[OriginalGlobal(0x00ACA328)]
	public static uint AlternateListOwner { get; set; }

	/// <summary>Gets or sets the node vtable value read from <c>0x009BA90C</c> and stored at <c>+0x04</c>.</summary>
	public static uint NodeVtableValue { get; set; } = 0x00A72C18u;

	/// <summary>Number of ids accepted beyond <see cref="SpriteCount"/> by the extended table path.</summary>
	public const int ExtendedSpan = 64;

	/// <summary>Byte size of one standard sprite table entry.</summary>
	public const int StandardEntrySize = 152;

	/// <summary>Byte size of one spawn record.</summary>
	public const int RecordSize = 208;

	/// <summary>
	/// Creates a spawn record from the standard or extended sprite table (<c>0x0050B7A4</c>).
	/// </summary>
	/// <param name="callerVector">The three-dword caller vector copied into the record.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="flags">The caller flags; bits <c>0x800</c> and <c>0x4000</c> select the render list owner.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050B7A4)]
	public static EffectSpawnRecord? Create(ReadOnlySpan<uint> callerVector, int spriteId, short flags) =>
		CreateFromTable(callerVector, default, spriteId, flags, field34: 1, param38: 0, param3C: 0, selfOwned: false);

	/// <summary>
	/// Creates a spawn record carrying two extra caller parameters (<c>0x0050AC1C</c>).
	/// </summary>
	/// <param name="callerVector">The three-dword caller vector copied into the record.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="param38">Value stored at <c>+0x38</c>.</param>
	/// <param name="param3C">Value stored at <c>+0x3C</c>.</param>
	/// <param name="flags">The caller flags; bits <c>0x800</c> and <c>0x4000</c> select the render list owner.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050AC1C)]
	public static EffectSpawnRecord? CreateWithViewport(ReadOnlySpan<uint> callerVector, int spriteId, int param38, int param3C, short flags) =>
		CreateFromTable(callerVector, default, spriteId, flags, field34: 0, param38, param3C, selfOwned: false);

	/// <summary>
	/// Creates a default-flagged spawn record (<c>flags = 0</c>, default render list owner) carrying two extra caller parameters (<c>0x0050A984</c>).
	/// </summary>
	/// <param name="callerVector">The three-dword caller vector copied into the record.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="param38">Value stored at <c>+0x38</c>.</param>
	/// <param name="param3C">Value stored at <c>+0x3C</c>.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050A984)]
	public static EffectSpawnRecord? CreateDefault(ReadOnlySpan<uint> callerVector, int spriteId, int param38, int param3C) =>
		CreateFromTable(callerVector, default, spriteId, flags: 0, field34: 0, param38, param3C, selfOwned: false);

	/// <summary>
	/// Creates a spawn record with optional self-ownership at <c>+0x5C</c> (<c>0x0050A0EC</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="selfOwned">When <see langword="true"/>, marks the record as self-owned at <c>+0x5C</c>.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050A0EC)]
	public static EffectSpawnRecord? CreateSelfOwned(ReadOnlySpan<uint> callerVector, int spriteId, bool selfOwned) =>
		CreateFromTable(callerVector, default, spriteId, flags: 0, field34: 0, param38: 0, param3C: 0, selfOwned);

	/// <summary>
	/// Creates a spawn record with primary and secondary vectors and optional self-ownership (<c>0x0050A3A0</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="secondaryVector">Secondary 3-dword vector at <c>+0x78..+0x80</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="selfOwned">When <see langword="true"/>, marks the record as self-owned at <c>+0x5C</c>.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050A3A0)]
	public static EffectSpawnRecord? CreateOrientedSelfOwned(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		int spriteId,
		bool selfOwned) =>
		CreateFromTable(callerVector, secondaryVector, spriteId, flags: 0, field34: 0, param38: 0, param3C: 0, selfOwned);

	/// <summary>
	/// Creates a flagged spawn record with primary and secondary vectors and optional self-ownership (<c>0x0050A664</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="secondaryVector">Secondary 3-dword vector at <c>+0x78..+0x80</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="selfOwned">When <see langword="true"/>, marks the record as self-owned at <c>+0x5C</c>.</param>
	/// <param name="flags">Caller flags stored at <c>+0x2C</c> and tested for alternate list owner.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050A664)]
	public static EffectSpawnRecord? CreateOrientedSelfOwned(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		int spriteId,
		bool selfOwned,
		short flags) =>
		CreateFromTable(callerVector, secondaryVector, spriteId, flags, field34: 0, param38: 0, param3C: 0, selfOwned);

	/// <summary>
	/// Creates a default-flagged spawn record with primary and secondary vectors and two extra parameters (<c>0x0050AF30</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="secondaryVector">Secondary 3-dword vector at <c>+0x78..+0x80</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="param38">Value stored at <c>+0x38</c>.</param>
	/// <param name="param3C">Value stored at <c>+0x3C</c>.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050AF30)]
	public static EffectSpawnRecord? CreateOrientedWithParams(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		int spriteId,
		int param38,
		int param3C) =>
		CreateFromTable(callerVector, secondaryVector, spriteId, flags: 0, field34: 0, param38, param3C, selfOwned: false);

	/// <summary>
	/// Creates a flagged spawn record with primary and secondary vectors and two extra parameters (<c>0x0050B1DC</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="secondaryVector">Secondary 3-dword vector at <c>+0x78..+0x80</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="param38">Value stored at <c>+0x38</c>.</param>
	/// <param name="param3C">Value stored at <c>+0x3C</c>.</param>
	/// <param name="flags">Caller flags stored at <c>+0x2C</c> and tested for alternate list owner.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050B1DC)]
	public static EffectSpawnRecord? CreateOrientedWithParams(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		int spriteId,
		int param38,
		int param3C,
		short flags) =>
		CreateFromTable(callerVector, secondaryVector, spriteId, flags, field34: 0, param38, param3C, selfOwned: false);

	/// <summary>
	/// Creates a simple active-flagged spawn record (<c>Field34 = 1</c>, <c>Flags = 0</c>) (<c>0x0050B510</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050B510)]
	public static EffectSpawnRecord? CreateSimple(ReadOnlySpan<uint> callerVector, int spriteId) =>
		CreateFromTable(callerVector, default, spriteId, flags: 0, field34: 1, param38: 0, param3C: 0, selfOwned: false);

	/// <summary>
	/// Creates an active spawn record (<c>Field34 = 1</c>) with primary and secondary vectors and zero flags (<c>0x0050BAB4</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="secondaryVector">Secondary 3-dword vector at <c>+0x78..+0x80</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050BAB4)]
	public static EffectSpawnRecord? CreateOriented(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		int spriteId) =>
		CreateFromTable(callerVector, secondaryVector, spriteId, flags: 0, field34: 1, param38: 0, param3C: 0, selfOwned: false);

	/// <summary>
	/// Creates an active spawn record (<c>Field34 = 1</c>) with primary and secondary vectors and explicit flags (<c>0x0050BD5C</c>).
	/// </summary>
	/// <param name="callerVector">Primary 3-dword vector at <c>+0x6C..+0x74</c>.</param>
	/// <param name="secondaryVector">Secondary 3-dword vector at <c>+0x78..+0x80</c>.</param>
	/// <param name="spriteId">The sprite table id.</param>
	/// <param name="flags">Caller flags stored at <c>+0x2C</c> and tested for alternate list owner.</param>
	/// <returns>The new record, or <see langword="null"/> when <paramref name="spriteId"/> is out of range.</returns>
	[Original(0x0050BD5C)]
	public static EffectSpawnRecord? CreateOriented(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		int spriteId,
		short flags) =>
		CreateFromTable(callerVector, secondaryVector, spriteId, flags, field34: 1, param38: 0, param3C: 0, selfOwned: false);

	private static EffectSpawnRecord? CreateFromTable(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		int spriteId,
		short flags,
		int field34,
		int param38,
		int param3C,
		bool selfOwned)
	{
		if (SpriteCount > spriteId)
			return Build(callerVector, secondaryVector, flags, StandardTableBase + (uint)(StandardEntrySize * spriteId), field34, param38, param3C, selfOwned);
		if (SpriteCount + ExtendedSpan <= spriteId)
			return null;
		uint extendedBase = ExtendedTableBase + (uint)(8 * (4 * (5 * spriteId - 2560) - (spriteId - 512)));
		return Build(callerVector, secondaryVector, flags, extendedBase, field34, param38, param3C, selfOwned);
	}

	/// <summary>
	/// Writes <paramref name="entityId"/> into the record tag unless it is the empty sentinel <c>0xFFFF</c> (<c>0x00508F14</c>).
	/// </summary>
	/// <param name="record">The record to tag.</param>
	/// <param name="entityId">The entity id word.</param>
	/// <returns>The <paramref name="entityId"/> passed in.</returns>
	[Original(0x00508F14)]
	public static short SetEntityTag(EffectSpawnRecord record, short entityId)
	{
		ArgumentNullException.ThrowIfNull(record);
		if (entityId != -1)
			record.Tag = entityId;
		return entityId;
	}

	/// <summary>Gets or sets the secondary burst list owner pointer (<c>0x00ACA334</c>).</summary>
	[OriginalGlobal(0x00ACA334)]
	public static uint BurstListOwner { get; set; }

	/// <summary>
	/// Initializes a default 116-byte hit-beam effect record at zero position and unit scale (<c>0x00501860</c>).
	/// </summary>
	/// <param name="record">The beam record to initialize.</param>
	[Original(0x00501860)]
	public static HitBeamRecord InitializeBurstRecord(HitBeamRecord record)
	{
		ArgumentNullException.ThrowIfNull(record);
		record.ListOwner = BurstListOwner;
		record.VtableTag = 0x00AFE868u;
		record.SecondaryTableTag = 0x009B950Cu;
		record.Position = default;
		record.Scale = new(1.0f, 1.0f, 1.0f);
		return record;
	}

	/// <summary>
	/// Initializes a hit-beam effect record positioned at <paramref name="position"/> (<c>0x005032C8</c>).
	/// </summary>
	/// <param name="record">The beam record to configure.</param>
	/// <param name="position">World hit position stored at <c>+0x20..+0x28</c>.</param>
	[Original(0x005032C8)]
	public static HitBeamRecord InitializeHitBeamRecord(HitBeamRecord record, in Mathematics.Vector3 position)
	{
		InitializeBurstRecord(record);
		record.VtableTag = 0x00AFE998u;
		record.SecondaryTableTag = 0x009BA420u;
		record.Position = position;
		record.TailWord = 0;
		return record;
	}

	/// <summary>
	/// Allocates and initializes a hit-beam effect record at <paramref name="position"/> (<c>0x0050325C</c>).
	/// </summary>
	/// <param name="position">World hit position.</param>
	/// <returns>The initialized beam record.</returns>
	[Original(0x0050325C)]
	public static HitBeamRecord CreateHitBeamRecord(in Mathematics.Vector3 position)
	{
		HitBeamRecord record = new();
		InitializeHitBeamRecord(record, position);
		CreatedHitBeams.Add(record);
		return record;
	}

	/// <summary>
	/// Initializes a critical-hit spark/flash record positioned at <paramref name="position"/> (<c>0x00501478</c>).
	/// </summary>
	/// <param name="record">The beam record to configure.</param>
	/// <param name="position">World hit position stored at <c>+0x20..+0x28</c>.</param>
	[Original(0x00501478)]
	public static HitBeamRecord InitializeCriticalHitRecord(HitBeamRecord record, in Mathematics.Vector3 position)
	{
		InitializeBurstRecord(record);
		record.VtableTag = 0x00AFE830u;
		record.SecondaryTableTag = 0x009B94F4u;
		record.Position = position;
		record.AlphaScale = 1.0f;
		record.TailWord = 0;
		record.SecondaryScale = new(1.0f, 1.0f, 1.0f);
		record.Scale = new(1.0f, 1.0f, 1.0f);
		return record;
	}

	/// <summary>
	/// Allocates and initializes a critical-hit spark/flash record at <paramref name="position"/> (<c>0x0050140C</c>).
	/// </summary>
	/// <param name="position">World hit position.</param>
	/// <returns>The initialized critical-hit record.</returns>
	[Original(0x0050140C)]
	public static HitBeamRecord CreateCriticalHitRecord(in Mathematics.Vector3 position)
	{
		HitBeamRecord record = new();
		InitializeCriticalHitRecord(record, position);
		CreatedHitBeams.Add(record);
		return record;
	}

	/// <summary>Gets the hit-beam records allocated during tests or gameplay via <see cref="CreateHitBeamRecord"/>.</summary>
	public static List<HitBeamRecord> CreatedHitBeams { get; } = [];

	private static EffectSpawnRecord Build(
		ReadOnlySpan<uint> callerVector,
		ReadOnlySpan<uint> secondaryVector,
		short flags,
		uint definitionBase,
		int field34,
		int param38,
		int param3C,
		bool selfOwned)
	{
		uint owner = selfOwned
			? DefaultListOwner
			: (flags & 0x800) != 0 && (flags & 0x4000) != 0 ? AlternateListOwner : DefaultListOwner;
		return new EffectSpawnRecord
		{
			ListOwner = owner,
			IsSelfOwned = selfOwned,
			Field34 = field34,
			Param38 = param38,
			Param3C = param3C,
			Scale24 = 1f,
			DefinitionBase = definitionBase,
			Flags = flags,
			Tag = -1,
			Scale44 = 1f,
			Scale48 = 1f,
			Scale64 = 1f,
			Scale68 = 1f,
			Vector6C = callerVector[0],
			Vector70 = callerVector[1],
			Vector74 = callerVector[2],
			Vector78 = secondaryVector.Length > 0 ? secondaryVector[0] : 0u,
			Vector7C = secondaryVector.Length > 1 ? secondaryVector[1] : 0u,
			Vector80 = secondaryVector.Length > 2 ? secondaryVector[2] : 0u,
		};
	}
}
