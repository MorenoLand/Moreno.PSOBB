using System.Buffers.Binary;

namespace PsoBB.Enemy;

/// <summary>
/// The engine services the <c>bm_n_e*w_i_body</c> model objects (<c>0x006098F8..0x00609FB8</c>) call, plus the memory
/// reads the constructors make through the loaded model archive.
/// </summary>
public interface IBodyModelObjectHost
{
	/// <summary>Allocates memory (<c>0x008581C5</c>, cdecl) and returns its address, or <c>0</c> when none is left.</summary>
	/// <param name="size">The size in bytes.</param>
	/// <returns>The address, or <c>0</c>.</returns>
	int Allocate(int size);

	/// <summary>Constructs a model archive in place and loads it (<c>0x005B7A84</c>, thiscall with five arguments).</summary>
	/// <param name="archive">The archive's address (<c>ecx</c>).</param>
	/// <param name="mode">The first argument (always <c>1</c> here).</param>
	/// <param name="descriptor">The address of the archive descriptor (file name, model list and output slots).</param>
	/// <param name="third">The third argument (always <c>0</c> here).</param>
	/// <param name="fourth">The fourth argument (always <c>0</c> here).</param>
	/// <param name="fifth">The fifth argument (always <c>0</c> here).</param>
	void LoadArchive(int archive, int mode, int descriptor, int third, int fourth, int fifth);

	/// <summary>Runs the shared base constructor of these objects (<c>0x00609010</c>, thiscall with one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The constructor's first argument, passed through.</param>
	void ConstructBase(int instance, int argument);

	/// <summary>Runs vtable slot <c>0x14C</c> of the object (<c>0x00786848</c>, called directly, thiscall with one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The constructor's second argument, passed through.</param>
	void ApplyModelArgument(int instance, int argument);

	/// <summary>Finishes the object's setup (<c>0x00606BC8</c>, thiscall without arguments).</summary>
	/// <param name="instance">The object's address.</param>
	void FinishSetup(int instance);

	/// <summary>Runs the shared base destructor (<c>0x00608FC0</c>) and returns its <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	int DestroyBase(int instance);

	/// <summary>Frees an object's memory (<c>0x005C2F74</c>, cdecl) and returns its <c>eax</c>.</summary>
	/// <param name="address">The address to free.</param>
	/// <returns>The free routine's <c>eax</c>.</returns>
	int Free(int address);

	/// <summary>Destroys a model archive through its scalar deleting destructor (<c>0x004066A8</c>, thiscall).</summary>
	/// <param name="archive">The archive's address.</param>
	/// <param name="flags">The delete flags (always <c>1</c> here: destroy and free).</param>
	void DeleteArchive(int archive, int flags);

	/// <summary>Reads a 32-bit value from the original address space.</summary>
	/// <param name="address">The address to read.</param>
	/// <returns>The value stored there.</returns>
	int ReadInt32(int address);
}

/// <summary>
/// The routines shared by the <c>bm_n_e*w_i_body</c> model objects: each object type has a model loader, a
/// constructor, a destructor, a scalar deleting destructor and a model release that differ only in their vtable,
/// archive descriptor and global slots.
/// </summary>
public static class BodyModelObject
{
	/// <summary>Size in bytes of the model archive object allocated by the loaders.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>Byte offset, in the model archive, of the pointer to its first model record.</summary>
	public const int ArchiveRecordOffset = 0x42C;

	/// <summary>Byte offset, in a model record, of the value copied to <see cref="RecordValueAOffset"/>.</summary>
	public const int RecordFirstOffset = 0x08;

	/// <summary>Byte offset, in a model record, of the value copied to <see cref="RecordValueBOffset"/>.</summary>
	public const int RecordSecondOffset = 0x0C;

	/// <summary>Byte offset, in the object, of the model slot link stored by the constructor.</summary>
	public const int ModelSlotLinkOffset = 0x04;

	/// <summary>Byte offset, in the object, that receives the record's value at <c>+0x0C</c>.</summary>
	public const int RecordValueBOffset = 0x24;

	/// <summary>Byte offset, in the object, that receives the record's value at <c>+0x08</c>.</summary>
	public const int RecordValueAOffset = 0x34;

	/// <summary>Byte offset, in the object, of the 12-byte vector copied by the constructor.</summary>
	public const int SourceVectorOffset = 0x38;

	/// <summary>Byte offset, in the object, of the last 12-byte copy target.</summary>
	public const int CurrentVectorOffset = 0x44;

	/// <summary>Byte offset, in the object, of the second 12-byte copy.</summary>
	public const int PreviousVectorOffset = 0x298;

	/// <summary>Byte offset, in the object, of the first 12-byte copy.</summary>
	public const int InitialVectorOffset = 0x2A4;

	/// <summary>
	/// Allocates and loads a model archive (shape of <c>0x006098F8</c>): allocates <see cref="ArchiveSize"/> bytes and, when
	/// that succeeds, loads the archive described at <paramref name="descriptor"/> into it.
	/// </summary>
	/// <param name="host">The engine services.</param>
	/// <param name="descriptor">The address of the archive descriptor.</param>
	/// <returns>The archive's address, or <c>0</c> when allocation failed (the caller stores it in its model global).</returns>
	public static int LoadModel(IBodyModelObjectHost host, int descriptor)
	{
		ArgumentNullException.ThrowIfNull(host);
		int archive = host.Allocate(ArchiveSize);
		if (archive == 0)
			return 0;
		host.LoadArchive(archive, 1, descriptor, 0, 0, 0);
		return archive;
	}

	/// <summary>
	/// Constructs an object (shape of <c>0x00609ADC</c>): runs the base constructor, installs the vtable and the model slot
	/// link, runs slot <c>0x14C</c>, copies the vector at <c>+0x38</c> to <c>+0x2A4</c>, then <c>+0x298</c>, then <c>+0x44</c>,
	/// copies the model record's values at <c>+0x08</c>/<c>+0x0C</c> to <c>+0x34</c>/<c>+0x24</c> and finishes the setup.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="argument">The first argument, passed to the base constructor.</param>
	/// <param name="modelArgument">The second argument, passed to slot <c>0x14C</c>.</param>
	/// <param name="vtable">The object type's vtable address.</param>
	/// <param name="slotLink">The model slot link value read from the type's descriptor.</param>
	/// <param name="model">The type's loaded model archive address.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address (the original's <c>eax</c>).</returns>
	public static int Construct(Span<byte> instance, int address, int argument, int modelArgument, int vtable, int slotLink, int model, IBodyModelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(address, argument);
		BinaryPrimitives.WriteInt32LittleEndian(instance, vtable);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ModelSlotLinkOffset..], slotLink);
		host.ApplyModelArgument(address, modelArgument);
		instance.Slice(SourceVectorOffset, 12).CopyTo(instance[InitialVectorOffset..]);
		instance.Slice(InitialVectorOffset, 12).CopyTo(instance[PreviousVectorOffset..]);
		instance.Slice(PreviousVectorOffset, 12).CopyTo(instance[CurrentVectorOffset..]);
		int record = host.ReadInt32(unchecked(model + ArchiveRecordOffset));
		BinaryPrimitives.WriteInt32LittleEndian(instance[RecordValueAOffset..], host.ReadInt32(unchecked(record + RecordFirstOffset)));
		record = host.ReadInt32(unchecked(model + ArchiveRecordOffset));
		BinaryPrimitives.WriteInt32LittleEndian(instance[RecordValueBOffset..], host.ReadInt32(unchecked(record + RecordSecondOffset)));
		host.FinishSetup(address);
		return address;
	}

	/// <summary>Destroys an object (shape of <c>0x006099A0</c>): reinstalls the type's vtable and runs the base destructor.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="vtable">The object type's vtable address.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	public static int Destroy(Span<byte> instance, int address, int vtable, IBodyModelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteInt32LittleEndian(instance, vtable);
		return host.DestroyBase(address);
	}

	/// <summary>
	/// Scalar deleting destructor (shape of <c>0x0060997C</c>): destroys the object and frees it when bit 0 of
	/// <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="vtable">The object type's vtable address.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The free routine's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	public static int ScalarDestroy(Span<byte> instance, int address, int flags, int vtable, IBodyModelObjectHost host)
	{
		Destroy(instance, address, vtable, host);
		return (flags & 1) != 0 ? host.Free(address) : flags;
	}

	/// <summary>Releases a loaded model archive (shape of <c>0x006099F0</c>): deletes it with flags <c>1</c> when non-zero.</summary>
	/// <param name="model">The model archive address.</param>
	/// <param name="host">The engine services.</param>
	/// <returns><see langword="true"/> when an archive was deleted (the caller then clears its model global).</returns>
	public static bool ReleaseModel(int model, IBodyModelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (model == 0)
			return false;
		host.DeleteArchive(model, 1);
		return true;
	}
}

/// <summary>The object whose model archive is <c>bm_n_efsw_i_body.bml</c>; only its model loader lives here.</summary>
public static class EfswBodyObject
{
	/// <summary>Address of the archive descriptor of <c>bm_n_efsw_i_body.bml</c>.</summary>
	public const int DescriptorAddress = 0x009C4148;

	/// <summary>Gets or sets the loaded model archive address at <c>0x00A8E7B8</c> (zero when not loaded), shared with <see cref="BodyModelEnemies.EfswModel"/>.</summary>
	public static int Model { get => BodyModelEnemies.EfswModel; set => BodyModelEnemies.EfswModel = value; }

	/// <summary>Loads <c>bm_n_efsw_i_body.bml</c> into a new archive and stores it in <see cref="Model"/> (<c>0x006098F8</c>).</summary>
	/// <param name="host">The engine services.</param>
	/// <returns>The archive address, or <c>0</c> when allocation failed.</returns>
	[Original(0x006098F8)]
	public static int LoadModel(IBodyModelObjectHost host)
	{
		int archive = BodyModelObject.LoadModel(host, DescriptorAddress);
		Model = archive;
		return archive;
	}
}

/// <summary>The object (vtable <c>0x00B1F3A0</c>) whose model archive is <c>bm_n_efw_i_body.bml</c>.</summary>
public static class EfwBodyObject
{
	/// <summary>Address of the object type's vtable.</summary>
	public const int VtableAddress = 0x00B1F3A0;

	/// <summary>Address of the archive descriptor of <c>bm_n_efw_i_body.bml</c>.</summary>
	public const int DescriptorAddress = 0x009C4164;

	/// <summary>Gets or sets the loaded model archive address at <c>0x00A8E7C4</c> (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E7C4)]
	public static int Model { get; set; }

	/// <summary>Gets or sets the descriptor's model slot link at <c>0x009C4174</c> (image value <c>0x00A8E7C8</c>).</summary>
	[OriginalGlobal(0x009C4174)]
	public static int ModelSlotLink { get; set; } = 0x00A8E7C8;

	/// <summary>Scalar deleting destructor (<c>0x0060997C</c>): destroys the object and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The free routine's <c>eax</c> when freed, otherwise the flags.</returns>
	[Original(0x0060997C)]
	public static int ScalarDestroy(Span<byte> instance, int address, int flags, IBodyModelObjectHost host) =>
		BodyModelObject.ScalarDestroy(instance, address, flags, VtableAddress, host);

	/// <summary>Destructor (<c>0x006099A0</c>): reinstalls vtable <c>0x00B1F3A0</c> and runs the base destructor.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x006099A0)]
	public static int Destroy(Span<byte> instance, int address, IBodyModelObjectHost host) =>
		BodyModelObject.Destroy(instance, address, VtableAddress, host);

	/// <summary>Releases the model archive (<c>0x006099F0</c>): deletes <see cref="Model"/> when set and clears it.</summary>
	/// <param name="host">The engine services.</param>
	[Original(0x006099F0)]
	public static void ReleaseModel(IBodyModelObjectHost host)
	{
		if (BodyModelObject.ReleaseModel(Model, host))
			Model = 0;
	}

	/// <summary>Constructor (<c>0x00609ADC</c>): see <see cref="BodyModelObject.Construct"/>, using <see cref="Model"/>.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="argument">The first argument, passed to the base constructor.</param>
	/// <param name="modelArgument">The second argument, passed to slot <c>0x14C</c>.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00609ADC)]
	public static int Construct(Span<byte> instance, int address, int argument, int modelArgument, IBodyModelObjectHost host) =>
		BodyModelObject.Construct(instance, address, argument, modelArgument, VtableAddress, ModelSlotLink, Model, host);

	/// <summary>Loads <c>bm_n_efw_i_body.bml</c> into a new archive and stores it in <see cref="Model"/> (<c>0x00609BDC</c>).</summary>
	/// <param name="host">The engine services.</param>
	/// <returns>The archive address, or <c>0</c> when allocation failed.</returns>
	[Original(0x00609BDC)]
	public static int LoadModel(IBodyModelObjectHost host)
	{
		int archive = BodyModelObject.LoadModel(host, DescriptorAddress);
		Model = archive;
		return archive;
	}
}

/// <summary>The object (vtable <c>0x00B1F5E0</c>) whose model archive is <c>bm_n_emw_i_body.bml</c>.</summary>
public static class EmwBodyObject
{
	/// <summary>Address of the object type's vtable.</summary>
	public const int VtableAddress = 0x00B1F5E0;

	/// <summary>Address of the archive descriptor of <c>bm_n_emw_i_body.bml</c>.</summary>
	public const int DescriptorAddress = 0x009C4180;

	/// <summary>Gets or sets the loaded model archive address at <c>0x00A8E7D0</c> (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E7D0)]
	public static int Model { get; set; }

	/// <summary>Gets or sets the descriptor's model slot link at <c>0x009C4190</c> (image value <c>0x00A8E7D4</c>).</summary>
	[OriginalGlobal(0x009C4190)]
	public static int ModelSlotLink { get; set; } = 0x00A8E7D4;

	/// <summary>Scalar deleting destructor (<c>0x00609C60</c>): destroys the object and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The free routine's <c>eax</c> when freed, otherwise the flags.</returns>
	[Original(0x00609C60)]
	public static int ScalarDestroy(Span<byte> instance, int address, int flags, IBodyModelObjectHost host) =>
		BodyModelObject.ScalarDestroy(instance, address, flags, VtableAddress, host);

	/// <summary>Destructor (<c>0x00609C84</c>): reinstalls vtable <c>0x00B1F5E0</c> and runs the base destructor.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00609C84)]
	public static int Destroy(Span<byte> instance, int address, IBodyModelObjectHost host) =>
		BodyModelObject.Destroy(instance, address, VtableAddress, host);

	/// <summary>Releases the model archive (<c>0x00609CD4</c>): deletes <see cref="Model"/> when set and clears it.</summary>
	/// <param name="host">The engine services.</param>
	[Original(0x00609CD4)]
	public static void ReleaseModel(IBodyModelObjectHost host)
	{
		if (BodyModelObject.ReleaseModel(Model, host))
			Model = 0;
	}

	/// <summary>Constructor (<c>0x00609DC0</c>): see <see cref="BodyModelObject.Construct"/>, using <see cref="Model"/>.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="argument">The first argument, passed to the base constructor.</param>
	/// <param name="modelArgument">The second argument, passed to slot <c>0x14C</c>.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00609DC0)]
	public static int Construct(Span<byte> instance, int address, int argument, int modelArgument, IBodyModelObjectHost host) =>
		BodyModelObject.Construct(instance, address, argument, modelArgument, VtableAddress, ModelSlotLink, Model, host);

	/// <summary>Loads <c>bm_n_emw_i_body.bml</c> into a new archive and stores it in <see cref="Model"/> (<c>0x00609EC0</c>).</summary>
	/// <param name="host">The engine services.</param>
	/// <returns>The archive address, or <c>0</c> when allocation failed.</returns>
	[Original(0x00609EC0)]
	public static int LoadModel(IBodyModelObjectHost host)
	{
		int archive = BodyModelObject.LoadModel(host, DescriptorAddress);
		Model = archive;
		return archive;
	}
}

/// <summary>The object (vtable <c>0x00B1F820</c>) whose model archive is <c>bm_n_eow_i_body.bml</c>; its destructors and model release.</summary>
public static class EowBodyObject
{
	/// <summary>Address of the object type's vtable.</summary>
	public const int VtableAddress = 0x00B1F820;

	/// <summary>Gets or sets the loaded model archive address at <c>0x00A8E7DC</c> (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E7DC)]
	public static int Model { get; set; }

	/// <summary>Scalar deleting destructor (<c>0x00609F44</c>): destroys the object and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The free routine's <c>eax</c> when freed, otherwise the flags.</returns>
	[Original(0x00609F44)]
	public static int ScalarDestroy(Span<byte> instance, int address, int flags, IBodyModelObjectHost host) =>
		BodyModelObject.ScalarDestroy(instance, address, flags, VtableAddress, host);

	/// <summary>Destructor (<c>0x00609F68</c>): reinstalls vtable <c>0x00B1F820</c> and runs the base destructor.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00609F68)]
	public static int Destroy(Span<byte> instance, int address, IBodyModelObjectHost host) =>
		BodyModelObject.Destroy(instance, address, VtableAddress, host);

	/// <summary>Releases the model archive (<c>0x00609FB8</c>): deletes <see cref="Model"/> when set and clears it.</summary>
	/// <param name="host">The engine services.</param>
	[Original(0x00609FB8)]
	public static void ReleaseModel(IBodyModelObjectHost host)
	{
		if (BodyModelObject.ReleaseModel(Model, host))
			Model = 0;
	}
}
