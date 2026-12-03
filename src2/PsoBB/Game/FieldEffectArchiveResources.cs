using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the field effect archive loaders and releasers at <c>0x006679A4..0x0066840C</c>.</summary>
public interface IFieldEffectArchiveHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments, ret 0x14).</summary>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5);

	/// <summary>0x008009DC: loads the texture archive named at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, int flags);
}

/// <summary>The archive globals of the fade model and player bitmask field objects (<c>0x00A8FC70..0x00A8FC94</c>) with their loaders, releasers and tuning values.</summary>
public static class FieldEffectArchiveResources
{
	/// <summary>The size of a model archive allocation.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The global holding the texture list loaded with the paired archive.</summary>
	public const uint PairedTexturesGlobal = 0x00A8FC70;

	/// <summary>The global holding the paired archive.</summary>
	public const uint PairedArchiveGlobal = 0x00A8FC74;

	/// <summary>The first tuning float (1.0).</summary>
	public const uint FirstTuningGlobal = 0x00A8FC80;

	/// <summary>The second tuning float (8.0).</summary>
	public const uint SecondTuningGlobal = 0x00A8FC84;

	/// <summary>The third tuning float (1.5).</summary>
	public const uint ThirdTuningGlobal = 0x00A8FC88;

	/// <summary>The global holding the archive of the wide fade model object.</summary>
	public const uint WideArchiveGlobal = 0x00A8FC90;

	/// <summary>The global holding the archive of the narrow fade model object.</summary>
	public const uint NarrowArchiveGlobal = 0x00A8FC94;

	private const uint PairedRecord = 0x009C93B4;
	private const uint PairedTextureName = 0x009398BC;
	private const uint WideRecord = 0x009C9418;
	private const uint NarrowRecord = 0x009C9400;

	/// <summary>The 0x006679A4 loader: allocates and constructs the paired archive (kind 5) into its global, then loads its texture archive into the texture global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006679A4)]
	public static void LoadPairedArchive(INativeMemory memory, IFieldEffectArchiveHost host)
	{
		uint archive = host.NewMemory(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, PairedRecord, 0, 0, 0);
		memory.WriteUInt32(PairedArchiveGlobal, archive);
		memory.WriteUInt32(PairedTexturesGlobal, host.LoadTextureArchive(PairedTextureName));
	}

	/// <summary>The 0x00667C3C tuning initializer: stores 1.0, 8.0 and 1.5.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00667C3C)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(FirstTuningGlobal, 0x3F800000);
		memory.WriteUInt32(SecondTuningGlobal, 0x41000000);
		memory.WriteUInt32(ThirdTuningGlobal, 0x3FC00000);
	}

	/// <summary>The 0x0066809C releaser: deletes the narrow archive (flags 1) and clears its global when it is set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066809C)]
	public static void ReleaseNarrowArchive(INativeMemory memory, IFieldEffectArchiveHost host) => Release(NarrowArchiveGlobal, memory, host);

	/// <summary>The 0x00668368 releaser: deletes the wide archive (flags 1) and clears its global when it is set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668368)]
	public static void ReleaseWideArchive(INativeMemory memory, IFieldEffectArchiveHost host) => Release(WideArchiveGlobal, memory, host);

	/// <summary>The 0x00668388 loader: allocates and constructs the wide archive (kind 1) into its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668388)]
	public static void LoadWideArchive(INativeMemory memory, IFieldEffectArchiveHost host) => Load(WideArchiveGlobal, WideRecord, memory, host);

	/// <summary>The 0x0066840C loader: allocates and constructs the narrow archive (kind 1) into its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066840C)]
	public static void LoadNarrowArchive(INativeMemory memory, IFieldEffectArchiveHost host) => Load(NarrowArchiveGlobal, NarrowRecord, memory, host);

	private static void Release(uint global, INativeMemory memory, IFieldEffectArchiveHost host)
	{
		uint archive = memory.ReadUInt32(global);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(global, 0);
	}

	private static void Load(uint global, uint record, INativeMemory memory, IFieldEffectArchiveHost host)
	{
		uint archive = host.NewMemory(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 1, record, 0, 0, 0);
		memory.WriteUInt32(global, archive);
	}
}
