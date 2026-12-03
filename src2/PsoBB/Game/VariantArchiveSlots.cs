using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the variant archive slots (<see cref="VariantArchiveSlots"/>).</summary>
public interface IVariantArchiveSlotsHost
{
	/// <summary>0x004066A8: runs a model archive's deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x0044BBAC: runs a model instance's deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteInstance(uint instance, uint flags);

	/// <summary>0x007A61A4: the current scene mode (cdecl).</summary>
	uint GetSceneMode();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint Allocate(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x0052D584: constructs the 0x14 byte model instance at <paramref name="instance"/> from a model and a mode (thiscall, two arguments, ret 8).</summary>
	void ConstructInstance(uint instance, uint model, uint mode);
}

/// <summary>
/// The six variant archive slots: slot <c>k</c> keeps its archive at <c>0xA8F4B4 + 4k</c> and its first model at
/// <c>0xA8F49C + 4k</c>; a shared archive, instance and models sit at <c>0xA8F484..0xA8F498</c>.
/// </summary>
public static class VariantArchiveSlots
{
	/// <summary>The shared model instance.</summary>
	public const uint SharedInstanceGlobal = 0x00A8F484;

	/// <summary>The first model of the shared archive's table.</summary>
	public const uint SharedModelGlobal = 0x00A8F488;

	/// <summary>The word at +0x18 of the shared archive's record table.</summary>
	public const uint SharedTableRecordGlobal = 0x00A8F48C;

	/// <summary>The word at +8 of the shared archive's record table.</summary>
	public const uint SharedFirstRecordGlobal = 0x00A8F490;

	/// <summary>The shared model archive.</summary>
	public const uint SharedArchiveGlobal = 0x00A8F494;

	/// <summary>The selected slot's own instance (slots 0 and 4 only).</summary>
	public const uint SlotInstanceGlobal = 0x00A8F498;

	/// <summary>The six first models, one per slot.</summary>
	public const uint SlotModels = 0x00A8F49C;

	/// <summary>The six archives, one per slot.</summary>
	public const uint SlotArchives = 0x00A8F4B4;

	/// <summary>The selected slot, or <c>-1</c>.</summary>
	public const uint CurrentSlotGlobal = 0x00A8F4CC;

	/// <summary>The six slot flags.</summary>
	public const uint SlotFlags = 0x00A8F4D0;

	/// <summary>The scene value the flags are matched against.</summary>
	public const uint SceneValueGlobal = 0x00AAB210;

	/// <summary>The six scene values, one per slot.</summary>
	public const uint SceneValueTable = 0x00935CA4;

	/// <summary>The six loader records, one per slot.</summary>
	public const uint LoaderRecordTable = 0x009C72B8;

	private const uint SceneMode = 0xB;
	private const uint DefaultRecord = 0x009C7270;
	private const uint SlotTwoRecord = 0x009C728C;
	private const uint SlotFourRecord = 0x009C72A8;

	/// <summary>
	/// 0x006493F0: deletes the shared instance, the shared archive, the slot instance and every slot archive, and clears them
	/// together with the shared model words and the slot models.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006493F0)]
	public static void Release(INativeMemory memory, IVariantArchiveSlotsHost host)
	{
		uint instance = memory.ReadUInt32(SharedInstanceGlobal);
		if (instance != 0)
			host.DeleteInstance(instance, 1);
		memory.WriteUInt32(SharedInstanceGlobal, 0);
		uint archive = memory.ReadUInt32(SharedArchiveGlobal);
		if (archive != 0)
			host.DeleteArchive(archive, 1);
		memory.WriteUInt32(SharedArchiveGlobal, 0);
		uint slotInstance = memory.ReadUInt32(SlotInstanceGlobal);
		memory.WriteUInt32(SharedModelGlobal, 0);
		memory.WriteUInt32(SharedFirstRecordGlobal, 0);
		memory.WriteUInt32(SharedTableRecordGlobal, 0);
		if (slotInstance != 0)
			host.DeleteInstance(slotInstance, 1);
		memory.WriteUInt32(SlotInstanceGlobal, 0);
		for (uint slot = 6; slot-- > 0;)
		{
			uint slotArchive = memory.ReadUInt32(SlotArchives + 4 * slot);
			if (slotArchive != 0)
				host.DeleteArchive(slotArchive, 1);
			memory.WriteUInt32(SlotArchives + 4 * slot, 0);
			memory.WriteUInt32(SlotModels + 4 * slot, 0);
		}
	}

	/// <summary>0x0064948C: <c>1</c> when a slot is selected (the current slot is not <c>-1</c>), else <c>0</c>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The selection flag.</returns>
	[Original(0x0064948C)]
	public static uint HasSelection(INativeMemory memory) => memory.ReadUInt32(CurrentSlotGlobal) != 0xFFFFFFFF ? 1u : 0u;

	/// <summary>0x006494A0 (cdecl): the archive of slot <paramref name="slot"/>; the original does not check the slot.</summary>
	/// <param name="slot">The slot index.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The archive.</returns>
	[Original(0x006494A0)]
	public static uint GetSlotArchive(uint slot, INativeMemory memory) => memory.ReadUInt32(unchecked(SlotArchives + slot * 4));

	/// <summary>0x006494AC (cdecl): the first model of slot <paramref name="slot"/>; the original does not check the slot.</summary>
	/// <param name="slot">The slot index.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The model.</returns>
	[Original(0x006494AC)]
	public static uint GetSlotModel(uint slot, INativeMemory memory) => memory.ReadUInt32(unchecked(SlotModels + slot * 4));

	/// <summary>0x006494B8: clears the six slot flags.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006494B8)]
	public static void ClearFlags(INativeMemory memory) => ClearSlotFlags(memory);

	private static void ClearSlotFlags(INativeMemory memory)
	{
		for (uint slot = 0; slot < 6; slot++)
			memory.WriteUInt32(SlotFlags + 4 * slot, 0);
	}

	/// <summary>The first nonzero word at +0xC of the 16 byte records of the archive's table, or none.</summary>
	private static uint? FirstModel(uint archive, INativeMemory memory)
	{
		int count = unchecked((int)memory.ReadUInt32(archive + 0x434));
		for (int index = 0; index < count; index++)
		{
			uint model = memory.ReadUInt32(unchecked(memory.ReadUInt32(archive + 0x42C) + (uint)index * 16 + 0xC));
			if (model != 0)
				return model;
		}
		return null;
	}

	private static void ClearModelWord(uint node, uint mask, INativeMemory memory) =>
		memory.WriteUInt16(node + 0xC, (ushort)(memory.ReadUInt16(node + 0xC) & mask));

	/// <summary>Allocates a 0x440 byte archive and loads it from the record when the allocation worked; the original goes on with the result either way.</summary>
	private static uint LoadArchive(uint record, IVariantArchiveSlotsHost host)
	{
		uint archive = host.Allocate(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, record);
		return archive;
	}

	/// <summary>Allocates a 0x14 byte instance and constructs it when the allocation worked; returns it (or zero).</summary>
	private static uint ConstructInstance(uint model, uint mode, IVariantArchiveSlotsHost host)
	{
		uint instance = host.Allocate(0x14);
		if (instance != 0)
			host.ConstructInstance(instance, model, mode);
		return instance;
	}

	/// <summary>
	/// 0x006494DC: selects the slot whose scene value matches (only in scene mode 0xB), loads its archive, builds the slot's own
	/// instance for slots 0 and 4, then loads the shared archive (its record depends on the slot) with its instance and models.
	/// The original reads through an archive pointer even when its allocation failed.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006494DC)]
	public static void Load(INativeMemory memory, IVariantArchiveSlotsHost host)
	{
		ClearSlotFlags(memory);
		if (host.GetSceneMode() == SceneMode)
		{
			ClearSlotFlags(memory);
			for (uint slot = 0; slot < 6; slot++)
			{
				if (memory.ReadUInt32(SceneValueGlobal) == memory.ReadUInt32(SceneValueTable + 4 * slot))
				{
					memory.WriteUInt32(SlotFlags + 4 * slot, 1);
					break;
				}
			}
		}
		else
			ClearFlags(memory);

		uint selected = 0xFFFFFFFF;
		for (uint slot = 0; slot < 6; slot++)
		{
			if (memory.ReadUInt32(SlotFlags + 4 * slot) != 0)
			{
				selected = slot;
				break;
			}
		}
		memory.WriteUInt32(CurrentSlotGlobal, selected);

		if (selected != 0xFFFFFFFF)
		{
			for (uint slot = 0; slot < 6; slot++)
			{
				memory.WriteUInt32(SlotArchives + 4 * slot, 0);
				memory.WriteUInt32(SlotModels + 4 * slot, 0);
			}
			uint archive = LoadArchive(memory.ReadUInt32(LoaderRecordTable + selected * 4), host);
			memory.WriteUInt32(SlotArchives + selected * 4, archive);
			if (FirstModel(archive, memory) is uint first)
				memory.WriteUInt32(SlotModels + selected * 4, first);
			if (selected == 0 || selected == 4)
			{
				uint record = memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0x18);
				uint instance = ConstructInstance(record, selected == 0 ? 3u : 0u, host);
				memory.WriteUInt32(SlotInstanceGlobal, instance);
				ClearModelWord(memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(record + 0x2C) + 4) + 4), 0xEFFF, memory);
			}
			else
				memory.WriteUInt32(SlotInstanceGlobal, 0);
		}

		uint current = memory.ReadUInt32(CurrentSlotGlobal);
		uint sharedRecord = current == 2 ? SlotTwoRecord : current == 4 ? SlotFourRecord : DefaultRecord;
		uint shared = LoadArchive(sharedRecord, host);
		uint table = memory.ReadUInt32(shared + 0x42C);
		memory.WriteUInt32(SharedFirstRecordGlobal, memory.ReadUInt32(table + 8));
		memory.WriteUInt32(SharedTableRecordGlobal, memory.ReadUInt32(table + 0x18));
		uint sharedInstance = ConstructInstance(memory.ReadUInt32(SharedFirstRecordGlobal), 2, host);
		uint node = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(SharedFirstRecordGlobal) + 4) + 4);
		memory.WriteUInt32(SharedInstanceGlobal, sharedInstance);
		ClearModelWord(node, 0xDFFF, memory);
		memory.WriteUInt32(SharedArchiveGlobal, shared);
		if (FirstModel(shared, memory) is uint sharedModel)
			memory.WriteUInt32(SharedModelGlobal, sharedModel);
	}
}
