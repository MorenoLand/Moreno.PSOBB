using PsoBB.Mathematics;

namespace PsoBB.Graphics;

/// <summary>
/// Represents one 44-byte directional/point lighting entry stored in <see cref="StageLightTable"/>.
/// </summary>
public struct StageLightEntry
{
	/// <summary>Light vector (<c>+0x00..+0x0B</c>).</summary>
	public Vector3 Direction;

	/// <summary>Primary light parameter word (<c>+0x0C</c>).</summary>
	public uint Color0;

	/// <summary>Secondary light color word (<c>+0x10</c>).</summary>
	public uint Color1;

	/// <summary>Tertiary light color word (<c>+0x14</c>).</summary>
	public uint Color2;

	/// <summary>Quaternary light color word (<c>+0x18</c>).</summary>
	public uint Color3;

	/// <summary>Light state word (<c>+0x1C</c>).</summary>
	public uint State1C;

	/// <summary>Light mask/flags word (<c>+0x20</c>).</summary>
	public uint Flags20;

	/// <summary>Reserved entry word (<c>+0x24</c>).</summary>
	public uint Reserved24;

	/// <summary>Owning entity/room ID (<c>+0x28</c>; <c>0xFFFF</c> when unbound).</summary>
	public uint EntityId;
}

/// <summary>
/// Manages stage room/entity directional lighting tables and fallback ambient/sun parameters
/// (<c>0x00794388</c>, <c>0x007947DC</c>, <c>0x00794AC8</c>, <c>0x007959C8</c>).
/// </summary>
public static class StageLightTable
{
	/// <summary>Maximum number of primary entity light entries (<c>0x00A9CEE0</c>).</summary>
	public const int PrimaryCapacity = 32;

	/// <summary>Maximum number of secondary override light entries (<c>0x00A9CD80</c>).</summary>
	public const int SecondaryCapacity = 8;

	/// <summary>Sentinel value stored in <see cref="StageLightEntry.EntityId"/> when cleared.</summary>
	public const uint UnboundEntityId = 0xFFFFu;

	/// <summary>Gets the 8 secondary stage lighting entries (<c>0x00A9CD80</c>).</summary>
	[OriginalGlobal(0x00A9CD80)]
	public static StageLightEntry[] SecondaryLights { get; } = new StageLightEntry[SecondaryCapacity];

	/// <summary>Gets the 32 primary stage lighting entries (<c>0x00A9CEE0</c>).</summary>
	[OriginalGlobal(0x00A9CEE0)]
	public static StageLightEntry[] PrimaryLights { get; } = new StageLightEntry[PrimaryCapacity];

	/// <summary>Gets or sets the fallback directional light vector (<c>0x00A9D46C</c>).</summary>
	[OriginalGlobal(0x00A9D46C)]
	public static Vector3 FallbackDirection { get; set; }

	/// <summary>Gets or sets the fallback first color word (<c>0x00A9D484</c>).</summary>
	[OriginalGlobal(0x00A9D484)]
	public static uint FallbackColor0 { get; set; }

	/// <summary>Gets the remaining three fallback color words (<c>0x00A9D488..0x00A9D490</c>).</summary>
	[OriginalGlobal(0x00A9D488)]
	public static uint[] FallbackColors { get; } = new uint[3];

	/// <summary>Gets or sets the active count in <see cref="SecondaryLights"/> (<c>0x00A9D4DC</c>).</summary>
	[OriginalGlobal(0x00A9D4DC)]
	public static int SecondaryCount { get; set; }

	/// <summary>Gets or sets the active count in <see cref="PrimaryLights"/> (<c>0x00A9D4E0</c>).</summary>
	[OriginalGlobal(0x00A9D4E0)]
	public static int PrimaryCount { get; set; }

	/// <summary>
	/// Resets all stage lighting globals to defaults.
	/// </summary>
	public static void ResetGlobals()
	{
		Array.Clear(SecondaryLights);
		Array.Clear(PrimaryLights);
		FallbackDirection = default;
		FallbackColor0 = 0;
		Array.Clear(FallbackColors);
		SecondaryCount = 0;
		PrimaryCount = 0;
	}

	/// <summary>
	/// Clears both light tables and resets both <see cref="SecondaryCount"/> and <see cref="PrimaryCount"/> to zero (<c>0x007959C8</c>).
	/// </summary>
	[Original(0x007959C8)]
	public static void ResetSecondaryAndEntries() => ResetAll();

	/// <summary>
	/// Clears both light tables and resets both <see cref="SecondaryCount"/> and <see cref="PrimaryCount"/> to zero (<c>0x00794AC8</c>).
	/// </summary>
	[Original(0x00794AC8)]
	public static void ResetAll()
	{
		PrimaryCount = 0;
		SecondaryCount = 0;
		ClearEntries();
	}

	/// <summary>
	/// Appends a primary entity lighting entry to <see cref="PrimaryLights"/> when capacity (<c>32</c>) remains (<c>0x00794388</c>).
	/// </summary>
	/// <param name="entityId">Owning entity/room identifier.</param>
	/// <param name="direction">Directional light vector (<c>+0xE4..+0xEC</c>).</param>
	/// <param name="color0">Primary color/parameter word (<c>+0xF0</c>).</param>
	/// <param name="color1">Secondary color word (<c>+0xF4</c>).</param>
	/// <param name="color2">Tertiary color word (<c>+0xF8</c>).</param>
	/// <param name="color3">Quaternary color word (<c>+0xFC</c>).</param>
	/// <returns><see langword="true"/> if appended; <see langword="false"/> when <see cref="PrimaryLights"/> is full.</returns>
	[Original(0x00794388)]
	public static bool RegisterPrimaryLight(
		int entityId,
		Vector3 direction,
		uint color0,
		uint color1,
		uint color2,
		uint color3)
	{
		int index = PrimaryCount;
		if (index >= PrimaryCapacity)
			return false;

		PrimaryCount = index + 1;
		ref StageLightEntry entry = ref PrimaryLights[index];
		entry.EntityId = unchecked((uint)entityId);
		entry.Direction = direction;
		entry.Color0 = color0;
		entry.Color1 = color1;
		entry.Color2 = color2;
		entry.Color3 = color3;
		return true;
	}

	/// <summary>
	/// Resolves the light direction and four color words for <paramref name="entityId"/> from <see cref="PrimaryLights"/>,
	/// falling back to <see cref="FallbackDirection"/> and <see cref="FallbackColor0"/>/<see cref="FallbackColors"/> (<c>0x007947DC</c>).
	/// </summary>
	/// <param name="entityId">The target entity identifier.</param>
	/// <param name="direction">Resolved light direction vector.</param>
	/// <param name="colors">Output span receiving 4 packed color/parameter words.</param>
	/// <returns>The last 32-bit word copied (<see cref="StageLightEntry.Color3"/> or <see cref="FallbackDirection"/> Z bits).</returns>
	[Original(0x007947DC)]
	public static uint ResolveLight(int entityId, out Vector3 direction, Span<uint> colors)
	{
		int count = PrimaryCount;
		for (int i = 0; i < count; i++)
		{
			ref readonly StageLightEntry entry = ref PrimaryLights[i];
			if (entry.EntityId == unchecked((uint)entityId))
			{
				direction = entry.Direction;
				colors[0] = entry.Color0;
				colors[1] = entry.Color1;
				colors[2] = entry.Color2;
				colors[3] = entry.Color3;
				return entry.Color3;
			}
		}

		colors[0] = FallbackColor0;
		colors[1] = FallbackColors[0];
		colors[2] = FallbackColors[1];
		colors[3] = FallbackColors[2];
		direction = FallbackDirection;
		return BitConverter.SingleToUInt32Bits(FallbackDirection.Z);
	}

	private static void ClearEntries()
	{
		ClearEntryArray(PrimaryLights);
		ClearEntryArray(SecondaryLights);
	}

	private static void ClearEntryArray(StageLightEntry[] entries)
	{
		for (int i = 0; i < entries.Length; i++)
		{
			entries[i] = new StageLightEntry { EntityId = UnboundEntityId };
		}
	}
}
