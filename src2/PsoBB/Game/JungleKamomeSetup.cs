using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The resource loading and flight pose set-up of the jungle seagull (bm_obj_jungle_kamome.bml and obj_jungle_kamome.gvm).</summary>
public static class JungleKamomeSetup
{
	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F718;

	/// <summary>The global holding the texture list.</summary>
	public const uint TexturesGlobal = 0x00A8F714;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C7A70;

	/// <summary>The name of the texture archive.</summary>
	public const uint TextureName = 0x00937908;

	/// <summary>
	/// 0x006560A0: clears the four words from the heading (+0xB8), poses the path motion at frame 0 and stores the point at +0xAC.
	/// It sets the heading and the pitch (+0xBC) from the direction to the look-ahead point.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the look-ahead sample.</returns>
	[Original(0x006560A0)]
	public static uint InitializePose(uint instance, INativeMemory memory, IBirdFlightHost host) =>
		BirdPose.Initialize(instance, 0xB8, 0x00937558, 0x009373B0, 0x009374D8, 0x009373C0, 0x009373B8, memory, host);

	/// <summary>
	/// 0x006561E4: constructs the seagull model archive from its loader record (when the allocation worked), stores it (or zero) in the archive global
	/// and loads the texture archive into the texture global.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006561E4)]
	public static void LoadResources(INativeMemory memory, IBirdFlightHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(TextureName));
	}
}

/// <summary>The resource loading and flight pose set-up of the jungle bird (bm_obj_jungle_bird.bml and obj_jungle_bird.gvm).</summary>
public static class JungleBirdSetup
{
	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F720;

	/// <summary>The global holding the texture list.</summary>
	public const uint TexturesGlobal = 0x00A8F71C;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C7A44;

	/// <summary>The name of the texture archive.</summary>
	public const uint TextureName = 0x009378F4;

	/// <summary>
	/// 0x00656280: the same pose set-up as the seagull's, with the bird's own frame, fixup and angle constants.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the look-ahead sample.</returns>
	[Original(0x00656280)]
	public static uint InitializePose(uint instance, INativeMemory memory, IBirdFlightHost host) =>
		BirdPose.Initialize(instance, 0xB8, 0x00937554, 0x00937398, 0x0093749C, 0x009373A8, 0x009373A0, memory, host);

	/// <summary>
	/// 0x006563C4: constructs the bird model archive from its loader record (when the allocation worked), stores it (or zero) in the archive global
	/// and loads the texture archive into the texture global.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006563C4)]
	public static void LoadResources(INativeMemory memory, IBirdFlightHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(TextureName));
	}
}
