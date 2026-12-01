using System.Buffers.Binary;

namespace PsoBB.Enemy;

/// <summary>
/// The callees used by the three body-model enemy classes of <see cref="BodyModelEnemies"/>. Addresses are 32-bit
/// original addresses; <c>this</c> pointers are passed first.
/// </summary>
public interface IBodyModelEnemyHost
{
	/// <summary>Frees a heap block (<c>0x005C2F74</c>, cdecl).</summary>
	/// <param name="address">The block address.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int Free(int address);

	/// <summary>Runs the shared enemy base destructor (<c>0x00608FC0</c>, thiscall).</summary>
	/// <param name="self">The enemy object address.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int DestroyBase(int self);

	/// <summary>Runs the scalar deleting destructor of a loaded model (<c>0x004066A8</c>, thiscall).</summary>
	/// <param name="model">The model object address.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int DeleteModel(int model, int flags);

	/// <summary>Allocates a heap block (<c>0x008581C5</c>, cdecl).</summary>
	/// <param name="size">The block size in bytes.</param>
	/// <returns>The block address, or <c>0</c>.</returns>
	int Allocate(int size);

	/// <summary>Constructs a BML model object (<c>0x005B7A84</c>, thiscall with five arguments).</summary>
	/// <param name="model">The model object address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="record">The model description record address.</param>
	/// <param name="third">The third argument.</param>
	/// <param name="fourth">The fourth argument.</param>
	/// <param name="fifth">The fifth argument.</param>
	void ConstructModel(int model, int first, int record, int third, int fourth, int fifth);

	/// <summary>Runs the shared enemy base constructor (<c>0x00609010</c>, thiscall).</summary>
	/// <param name="self">The enemy object address.</param>
	/// <param name="argument">The constructor's first argument.</param>
	void ConstructBase(int self, int argument);

	/// <summary>Calls the virtual at vtable byte offset <c>0x14C</c> (<c>0x00786848</c> for these classes, thiscall).</summary>
	/// <param name="self">The enemy object address.</param>
	/// <param name="argument">The constructor's second argument.</param>
	void InitializeSlot(int self, int argument);

	/// <summary>Runs the shared enemy setup tail (<c>0x00606BC8</c>, thiscall).</summary>
	/// <param name="self">The enemy object address.</param>
	void FinishSetup(int self);

	/// <summary>Reads a 32-bit value from original memory.</summary>
	/// <param name="address">The address.</param>
	/// <returns>The value.</returns>
	int ReadInt32(int address);
}

/// <summary>
/// Constructors, destructors and shared model load/release for the three enemy classes built on the
/// <c>bm_n_ebw_i_body.bml</c>, <c>bm_n_ecw_i_body.bml</c> and <c>bm_n_efsw_i_body.bml</c> models
/// (<c>0x006090D0..0x006098F4</c>). The enemy object is modelled as raw bytes plus its original address.
/// </summary>
public static class BodyModelEnemies
{
	/// <summary>Vtable address of the <c>ebw</c> class.</summary>
	public const int EbwVtable = 0x00B1ECE0;

	/// <summary>Vtable address of the <c>ecw</c> class.</summary>
	public const int EcwVtable = 0x00B1EF20;

	/// <summary>Vtable address of the <c>efsw</c> class.</summary>
	public const int EfswVtable = 0x00B1F160;

	/// <summary>Type tag stored at <c>+0x04</c> by the <c>ebw</c> constructor (the image value of <c>0x009C4120</c>).</summary>
	public const int EbwTypeTag = 0x00A8E7A4;

	/// <summary>Type tag stored at <c>+0x04</c> by the <c>ecw</c> constructor (the image value of <c>0x009C413C</c>).</summary>
	public const int EcwTypeTag = 0x00A8E7B0;

	/// <summary>Type tag stored at <c>+0x04</c> by the <c>efsw</c> constructor (the image value of <c>0x009C4158</c>).</summary>
	public const int EfswTypeTag = 0x00A8E7BC;

	/// <summary>Address of the <c>ebw</c> model description record passed to the model constructor.</summary>
	public const int EbwModelRecord = 0x009C4110;

	/// <summary>Address of the <c>ecw</c> model description record passed to the model constructor.</summary>
	public const int EcwModelRecord = 0x009C412C;

	/// <summary>Size in bytes of the model object allocated by the load functions.</summary>
	public const int ModelObjectSize = 0x440;

	/// <summary>Byte offset, in the model object, of the pointer to its motion/parameter table.</summary>
	public const int ModelTableOffset = 0x42C;

	/// <summary>Gets or sets the loaded <c>ebw</c> model object address at <c>0x00A8E7A0</c>.</summary>
	[OriginalGlobal(0x00A8E7A0)]
	public static int EbwModel { get; set; }

	/// <summary>Gets or sets the loaded <c>ecw</c> model object address at <c>0x00A8E7AC</c>.</summary>
	[OriginalGlobal(0x00A8E7AC)]
	public static int EcwModel { get; set; }

	/// <summary>Gets or sets the loaded <c>efsw</c> model object address at <c>0x00A8E7B8</c>.</summary>
	[OriginalGlobal(0x00A8E7B8)]
	public static int EfswModel { get; set; }

	/// <summary>Scalar deleting destructor of the <c>ebw</c> class (<c>0x006090D0</c>): destroys, then frees when bit 0 of the flags is set.</summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The free call's result when freeing, otherwise the flags (the original's <c>eax</c>).</returns>
	[Original(0x006090D0)]
	public static int DeleteEbw(Span<byte> enemy, int self, int flags, IBodyModelEnemyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		DestroyEbw(enemy, self, host);
		return (flags & 1) != 0 ? host.Free(self) : flags;
	}

	/// <summary>Destructor of the <c>ebw</c> class (<c>0x006090F4</c>): restores its vtable and runs the base destructor.</summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's result.</returns>
	[Original(0x006090F4)]
	public static int DestroyEbw(Span<byte> enemy, int self, IBodyModelEnemyHost host) => Destroy(enemy, self, EbwVtable, host);

	/// <summary>Releases the shared <c>ebw</c> model (<c>0x00609144</c>): deletes it (flags <c>1</c>) and clears <c>0x00A8E7A0</c> when set.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x00609144)]
	public static void ReleaseEbwModel(IBodyModelEnemyHost host) => EbwModel = Release(EbwModel, host);

	/// <summary>
	/// Constructor of the <c>ebw</c> class (<c>0x00609230</c>): runs the base constructor and slot <c>0x14C</c>, copies the
	/// position at <c>+0x38</c> into <c>+0x2A4</c>, <c>+0x298</c> and <c>+0x44</c>, copies two values of the shared model's
	/// table into <c>+0x34</c> and <c>+0x24</c>, then runs the setup tail.
	/// </summary>
	/// <param name="enemy">The enemy object bytes (at least <c>0x2B0</c>).</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="slotArgument">The second stack argument, passed to slot <c>0x14C</c>.</param>
	/// <param name="host">The callees.</param>
	/// <returns><paramref name="self"/>.</returns>
	[Original(0x00609230)]
	public static int ConstructEbw(Span<byte> enemy, int self, int baseArgument, int slotArgument, IBodyModelEnemyHost host) =>
		Construct(enemy, self, baseArgument, slotArgument, EbwVtable, EbwTypeTag, EbwModel, host);

	/// <summary>Loads the shared <c>ebw</c> model (<c>0x00609330</c>): allocates <c>0x440</c> bytes, constructs the model from record <c>0x009C4110</c> and stores it at <c>0x00A8E7A0</c>.</summary>
	/// <param name="host">The callees.</param>
	/// <returns>The stored model address (<c>0</c> when allocation failed).</returns>
	[Original(0x00609330)]
	public static int LoadEbwModel(IBodyModelEnemyHost host) => EbwModel = Load(EbwModelRecord, host);

	/// <summary>Scalar deleting destructor of the <c>ecw</c> class (<c>0x006093B4</c>): destroys, then frees when bit 0 of the flags is set.</summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The free call's result when freeing, otherwise the flags (the original's <c>eax</c>).</returns>
	[Original(0x006093B4)]
	public static int DeleteEcw(Span<byte> enemy, int self, int flags, IBodyModelEnemyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		DestroyEcw(enemy, self, host);
		return (flags & 1) != 0 ? host.Free(self) : flags;
	}

	/// <summary>Destructor of the <c>ecw</c> class (<c>0x006093D8</c>): restores its vtable and runs the base destructor.</summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's result.</returns>
	[Original(0x006093D8)]
	public static int DestroyEcw(Span<byte> enemy, int self, IBodyModelEnemyHost host) => Destroy(enemy, self, EcwVtable, host);

	/// <summary>Releases the shared <c>ecw</c> model (<c>0x00609428</c>): deletes it (flags <c>1</c>) and clears <c>0x00A8E7AC</c> when set.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x00609428)]
	public static void ReleaseEcwModel(IBodyModelEnemyHost host) => EcwModel = Release(EcwModel, host);

	/// <summary>
	/// Constructor of the <c>ecw</c> class (<c>0x00609514</c>): same steps as <see cref="ConstructEbw"/> with the <c>ecw</c>
	/// vtable, type tag and shared model.
	/// </summary>
	/// <param name="enemy">The enemy object bytes (at least <c>0x2B0</c>).</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="slotArgument">The second stack argument, passed to slot <c>0x14C</c>.</param>
	/// <param name="host">The callees.</param>
	/// <returns><paramref name="self"/>.</returns>
	[Original(0x00609514)]
	public static int ConstructEcw(Span<byte> enemy, int self, int baseArgument, int slotArgument, IBodyModelEnemyHost host) =>
		Construct(enemy, self, baseArgument, slotArgument, EcwVtable, EcwTypeTag, EcwModel, host);

	/// <summary>Loads the shared <c>ecw</c> model (<c>0x00609614</c>): allocates <c>0x440</c> bytes, constructs the model from record <c>0x009C412C</c> and stores it at <c>0x00A8E7AC</c>.</summary>
	/// <param name="host">The callees.</param>
	/// <returns>The stored model address (<c>0</c> when allocation failed).</returns>
	[Original(0x00609614)]
	public static int LoadEcwModel(IBodyModelEnemyHost host) => EcwModel = Load(EcwModelRecord, host);

	/// <summary>Scalar deleting destructor of the <c>efsw</c> class (<c>0x00609698</c>): destroys, then frees when bit 0 of the flags is set.</summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The free call's result when freeing, otherwise the flags (the original's <c>eax</c>).</returns>
	[Original(0x00609698)]
	public static int DeleteEfsw(Span<byte> enemy, int self, int flags, IBodyModelEnemyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		DestroyEfsw(enemy, self, host);
		return (flags & 1) != 0 ? host.Free(self) : flags;
	}

	/// <summary>Destructor of the <c>efsw</c> class (<c>0x006096BC</c>): restores its vtable and runs the base destructor.</summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's result.</returns>
	[Original(0x006096BC)]
	public static int DestroyEfsw(Span<byte> enemy, int self, IBodyModelEnemyHost host) => Destroy(enemy, self, EfswVtable, host);

	/// <summary>Releases the shared <c>efsw</c> model (<c>0x0060970C</c>): deletes it (flags <c>1</c>) and clears <c>0x00A8E7B8</c> when set.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060970C)]
	public static void ReleaseEfswModel(IBodyModelEnemyHost host) => EfswModel = Release(EfswModel, host);

	/// <summary>
	/// Constructor of the <c>efsw</c> class (<c>0x006097F8</c>): same steps as <see cref="ConstructEbw"/> with the <c>efsw</c>
	/// vtable, type tag and shared model.
	/// </summary>
	/// <param name="enemy">The enemy object bytes (at least <c>0x2B0</c>).</param>
	/// <param name="self">The enemy object address.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="slotArgument">The second stack argument, passed to slot <c>0x14C</c>.</param>
	/// <param name="host">The callees.</param>
	/// <returns><paramref name="self"/>.</returns>
	[Original(0x006097F8)]
	public static int ConstructEfsw(Span<byte> enemy, int self, int baseArgument, int slotArgument, IBodyModelEnemyHost host) =>
		Construct(enemy, self, baseArgument, slotArgument, EfswVtable, EfswTypeTag, EfswModel, host);

	private static int Destroy(Span<byte> enemy, int self, int vtable, IBodyModelEnemyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteInt32LittleEndian(enemy, vtable);
		return host.DestroyBase(self);
	}

	private static int Release(int model, IBodyModelEnemyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (model != 0)
			host.DeleteModel(model, 1);
		return 0;
	}

	private static int Load(int record, IBodyModelEnemyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		int model = host.Allocate(ModelObjectSize);
		if (model != 0)
			host.ConstructModel(model, 1, record, 0, 0, 0);
		return model;
	}

	private static int Construct(Span<byte> enemy, int self, int baseArgument, int slotArgument, int vtable, int typeTag, int model, IBodyModelEnemyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(self, baseArgument);
		BinaryPrimitives.WriteInt32LittleEndian(enemy, vtable);
		BinaryPrimitives.WriteInt32LittleEndian(enemy[4..], typeTag);
		host.InitializeSlot(self, slotArgument);
		enemy.Slice(0x38, 12).CopyTo(enemy[0x2A4..]);
		enemy.Slice(0x2A4, 12).CopyTo(enemy[0x298..]);
		enemy.Slice(0x298, 12).CopyTo(enemy[0x44..]);
		BinaryPrimitives.WriteInt32LittleEndian(enemy[0x34..], host.ReadInt32(unchecked(host.ReadInt32(unchecked(model + ModelTableOffset)) + 8)));
		BinaryPrimitives.WriteInt32LittleEndian(enemy[0x24..], host.ReadInt32(unchecked(host.ReadInt32(unchecked(model + ModelTableOffset)) + 0xC)));
		host.FinishSetup(self);
		return self;
	}
}
