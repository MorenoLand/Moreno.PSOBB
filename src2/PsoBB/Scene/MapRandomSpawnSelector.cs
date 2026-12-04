using PsoBB.Data;

namespace PsoBB.Scene;

/// <summary>
/// 32-byte random-spawn wave preset record binary-searched by <see cref="MapRandomSpawnSelector"/> (<c>[0x00AAFEB0]</c>).
/// </summary>
public readonly record struct MapRandomWavePreset(
	uint Word0,
	uint Word4,
	uint Word8,
	uint WordC,
	uint Word10,
	ushort Word14,
	ushort Word16,
	short Key,
	short MinCount,
	short MaxCount);

/// <summary>
/// Destination wave configuration block populated by <c>0x0080E744</c>.
/// </summary>
public struct MapRandomWaveTarget
{
	/// <summary>Rolled wave count stored at <c>+0x06</c>.</summary>
	public short RolledCount { get; set; }

	/// <summary>Preset payload word <c>+0x00</c> copied to <c>+0x2C</c>.</summary>
	public uint Word2C { get; set; }

	/// <summary>Preset payload word <c>+0x04</c> copied to <c>+0x30</c>.</summary>
	public uint Word30 { get; set; }

	/// <summary>Preset payload word <c>+0x08</c> copied to <c>+0x34</c>.</summary>
	public uint Word34 { get; set; }

	/// <summary>Preset payload word <c>+0x0C</c> copied to <c>+0x38</c>.</summary>
	public uint Word38 { get; set; }

	/// <summary>Preset payload word <c>+0x10</c> copied to <c>+0x3C</c>.</summary>
	public uint Word3C { get; set; }

	/// <summary>Preset word <c>+0x16</c> copied to <c>+0x40</c>.</summary>
	public ushort Word40 { get; set; }

	/// <summary>Preset word <c>+0x14</c> copied to <c>+0x42</c>.</summary>
	public ushort Word42 { get; set; }
}

/// <summary>
/// 28-byte template record describing one randomized object/enemy placement (<c>[0x00AAFEA8]</c>).
/// </summary>
public readonly record struct MapRandomSpawnTemplate(
	uint Word0,
	uint Word4,
	uint Word8,
	uint WordC,
	uint Word10,
	uint Word14,
	ushort Word18,
	ushort Word1A);

/// <summary>
/// Destination placement header populated by <c>0x0080E884</c> at <c>+0x14..+0x28</c>.
/// </summary>
public struct MapRandomSpawnTransform
{
	/// <summary>Template word 0 (<c>+0x14</c>).</summary>
	public uint Word14 { get; set; }

	/// <summary>Template word 1 (<c>+0x18</c>).</summary>
	public uint Word18 { get; set; }

	/// <summary>Template word 2 (<c>+0x1C</c>).</summary>
	public uint Word1C { get; set; }

	/// <summary>Template word 3 (<c>+0x20</c>).</summary>
	public uint Word20 { get; set; }

	/// <summary>Template word 4 (<c>+0x24</c>).</summary>
	public uint Word24 { get; set; }

	/// <summary>Template word 5 (<c>+0x28</c>).</summary>
	public uint Word28 { get; set; }
}

/// <summary>
/// Indexed group of random spawn templates for a room section (<c>[0x00AAFEB4]</c>).
/// </summary>
/// <param name="RoomKey">Sorted lookup key matched by <c>0x0080E930</c>.</param>
/// <param name="Templates">Spawn template slice owned by this room group.</param>
public readonly record struct MapRoomSpawnGroup(short RoomKey, MapRandomSpawnTemplate[] Templates);

/// <summary>
/// Tracks shuffled spawn index permutation state (<c>[0x00AAFEBC]</c>).
/// </summary>
public sealed class MapSpawnPermutationState
{
	/// <summary>Gets or sets the PRNG instance used by the 4-pass shuffle (<c>+0x00</c>).</summary>
	public PrcCipher? Prng { get; set; }

	/// <summary>Gets or sets the shuffled index array (<c>+0x04</c>).</summary>
	public int[]? Indices { get; set; }

	/// <summary>Gets or sets the sequential read cursor (<c>+0x08</c>).</summary>
	public int ReadCursor { get; set; }

	/// <summary>Gets or sets the number of active indices in <see cref="Indices"/> (<c>+0x0C</c>).</summary>
	public int Count { get; set; }

	/// <summary>
	/// Returns the next shuffled index while <see cref="ReadCursor"/> &lt;= <see cref="Count"/> (<c>0x0080E918</c>).
	/// </summary>
	[Original(0x0080E918)]
	public int ConsumeNextIndex()
	{
		if (ReadCursor > Count || Indices is null)
			return 0;

		int idx = Indices[ReadCursor];
		ReadCursor++;
		return idx;
	}
}

/// <summary>
/// Binary-searches random map wave/spawn tables and applies 4-pass shuffled placements
/// (<c>0x0080E744..0x0080E930</c>).
/// </summary>
public static class MapRandomSpawnSelector
{
	private const double Uint32ScaleDivisor = 4294967296.0;

	/// <summary>Gets or sets the active spawn template slice for the current room (<c>0x00AAFEA8</c>).</summary>
	[OriginalGlobal(0x00AAFEA8)]
	public static MapRandomSpawnTemplate[]? ActiveRoomTemplates { get; set; }

	/// <summary>Gets or sets the sorted wave preset table (<c>0x00AAFEB0</c>).</summary>
	[OriginalGlobal(0x00AAFEB0)]
	public static MapRandomWavePreset[]? WavePresets { get; set; }

	/// <summary>Gets or sets the sorted per-room spawn group table (<c>0x00AAFEB4</c>).</summary>
	[OriginalGlobal(0x00AAFEB4)]
	public static MapRoomSpawnGroup[]? RoomSpawnGroups { get; set; }

	/// <summary>Gets or sets the shared spawn permutation shuffler (<c>0x00AAFEBC</c>).</summary>
	[OriginalGlobal(0x00AAFEBC)]
	public static MapSpawnPermutationState? PermutationState { get; set; }

	/// <summary>Gets or sets the PRNG instance used when rolling wave counts (<c>0x00AAFEC4</c>).</summary>
	[OriginalGlobal(0x00AAFEC4)]
	public static PrcCipher? SpawnPrng { get; set; }

	/// <summary>Restores static table globals to null.</summary>
	public static void ResetGlobals()
	{
		ActiveRoomTemplates = null;
		WavePresets = null;
		RoomSpawnGroups = null;
		PermutationState = null;
		SpawnPrng = null;
	}

	/// <summary>
	/// Scales a 32-bit unsigned PRNG draw into <c>[0, upperExclusive)</c> and clamps below up to
	/// <paramref name="minValue"/> (<c>0x0080E80C</c>).
	/// </summary>
	[Original(0x0080E80C)]
	public static uint RollClampedRandomCount(uint minValue, uint upperExclusive)
	{
		uint randWord = SpawnPrng?.NextWord() ?? 0u;
		uint scaled = ScaleUniformUint32(randWord, upperExclusive);
		return scaled < minValue ? minValue : scaled;
	}

	/// <summary>
	/// Binary-searches <see cref="WavePresets"/> for <paramref name="key"/> and populates
	/// <paramref name="destination"/> with the matched template and rolled wave count (<c>0x0080E744</c>).
	/// </summary>
	[Original(0x0080E744)]
	public static void ApplyRandomWavePreset(ref MapRandomWaveTarget destination, short key)
	{
		MapRandomWavePreset[]? presets = WavePresets;
		if (presets is null || presets.Length == 0)
			return;

		int index = BinarySearchByKey(presets.Length, i => presets[i].Key, key);
		if (index < 0)
			return;

		MapRandomWavePreset p = presets[index];
		destination.Word2C = p.Word0;
		destination.Word30 = p.Word4;
		destination.Word34 = p.Word8;
		destination.Word38 = p.WordC;
		destination.Word3C = p.Word10;
		destination.Word40 = p.Word16;
		destination.Word42 = p.Word14;
		uint rolled = RollClampedRandomCount(unchecked((uint)(int)p.MinCount), unchecked((uint)(p.MaxCount + 1)));
		destination.RolledCount = unchecked((short)rolled);
	}

	/// <summary>
	/// Consumes the next shuffled index from <see cref="PermutationState"/> and copies its
	/// 28-byte spawn template into <paramref name="destination"/> (<c>0x0080E884</c>).
	/// </summary>
	[Original(0x0080E884)]
	public static void ApplyNextShuffledSpawn(ref MapRandomSpawnTransform destination)
	{
		if (PermutationState is not { } state || ActiveRoomTemplates is null)
			return;

		int index = state.ConsumeNextIndex();
		MapRandomSpawnTemplate tmpl = ActiveRoomTemplates[index];
		destination.Word14 = tmpl.Word0;
		destination.Word18 = tmpl.Word4;
		destination.Word1C = tmpl.Word8;
		destination.Word20 = tmpl.WordC;
		destination.Word24 = tmpl.Word10;
		destination.Word28 = tmpl.Word14;
	}

	/// <summary>
	/// Binary-searches <see cref="RoomSpawnGroups"/> for <paramref name="roomKey"/>, sets
	/// <see cref="ActiveRoomTemplates"/>, resets <see cref="PermutationState"/>, and executes the 4-pass shuffle (<c>0x0080E930</c>).
	/// </summary>
	[Original(0x0080E930)]
	public static void PrepareShuffledRoomSpawns(short roomKey)
	{
		MapRoomSpawnGroup[]? groups = RoomSpawnGroups;
		if (groups is null || groups.Length == 0)
			return;

		int found = BinarySearchByKey(groups.Length, i => groups[i].RoomKey, roomKey);
		if (found < 0 || PermutationState is not { } state)
			return;

		MapRoomSpawnGroup group = groups[found];
		ActiveRoomTemplates = group.Templates;
		int count = group.Templates.Length;
		state.ReadCursor = 0;
		state.Count = count;

		if (state.Indices is null || count <= 0)
			return;

		for (int i = 0; i < count; i++)
			state.Indices[i] = i;

		for (int pass = 0; pass < 4; pass++)
		{
			for (int i = 0; i < count; i++)
			{
				uint randWord = state.Prng?.NextWord() ?? 0u;
				int currentCount = state.Count;
				int swapIndex = unchecked((int)ScaleUniformUint32(randWord, unchecked((uint)currentCount)));
				(state.Indices[i], state.Indices[swapIndex]) = (state.Indices[swapIndex], state.Indices[i]);
			}
		}
	}

	private static int BinarySearchByKey(int length, Func<int, short> keyAt, short targetKey)
	{
		int lo = 0;
		int hi = length - 1;
		while (lo < hi)
		{
			int mid = (lo + hi) / 2;
			if (targetKey > keyAt(mid))
				lo = mid + 1;
			else
				hi = mid;
		}
		return keyAt(lo) == targetKey ? lo : -1;
	}

	/// <summary>
	/// Scales a 32-bit uniform random draw into <c>[0, bound)</c> using the native floating-point truncation rule.
	/// </summary>
	internal static uint ScaleUniformUint32(uint randWord, uint bound)
	{
		double product = (double)randWord * (double)bound / Uint32ScaleDivisor;
		return unchecked((uint)(ulong)Math.Truncate(product));
	}
}
