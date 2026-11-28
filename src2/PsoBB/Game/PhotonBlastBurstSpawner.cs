using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// One 28-byte photon-blast burst particle preset entry from the static table at <c>0x009CB3E8</c>.
/// </summary>
public readonly record struct BlastBurstPreset(int SpriteId, int Param38, int Param3C, Vector3 Offset);

/// <summary>
/// Spawns rotated photon-blast burst particles around an entity's world position and heading (<c>0x0067CD64</c>).
/// </summary>
public static class PhotonBlastBurstSpawner
{
	private const float VerticalBaseOffset = 30.0f;

	private static readonly BlastBurstPreset[] StandardPresets =
	[
		new(318, 0, 1, new Vector3(0.0f, 40.0f, 0.0f)),
		new(319, 0, 30, new Vector3(0.0f, 0.0f, 0.0f)),
		new(322, 10, 20, new Vector3(0.0f, 40.0f, 0.0f)),
		new(323, 20, 10, new Vector3(0.0f, 40.0f, 0.0f)),
	];

	private static readonly BlastBurstPreset[] OffsetPresets =
	[
		new(318, 0, 1, new Vector3(0.0f, 20.0f, 50.0f)),
		new(319, 0, 30, new Vector3(0.0f, 0.0f, 50.0f)),
		new(322, 10, 20, new Vector3(0.0f, 20.0f, 50.0f)),
		new(323, 20, 10, new Vector3(0.0f, 20.0f, 50.0f)),
	];

	/// <summary>
	/// Preset burst lists indexed by blast type <c>0..6</c> (<c>0x009CB3E8</c> / <c>0x009CB3EC</c>).
	/// </summary>
	[OriginalGlobal(0x009CB3E8)]
	public static IReadOnlyList<IReadOnlyList<BlastBurstPreset>> PresetsByType { get; } =
	[
		StandardPresets,
		StandardPresets,
		OffsetPresets,
		StandardPresets,
		StandardPresets,
		StandardPresets,
		StandardPresets,
	];

	/// <summary>
	/// Rotates each burst preset for <paramref name="blastType"/> by <paramref name="entityHeading"/>, translates
	/// relative to <paramref name="entityPosition"/> (+<c>30.0</c> Y), and spawns each particle via
	/// <see cref="EffectSpawn.CreateDefault"/> (<c>0x0067CD64</c>).
	/// </summary>
	/// <param name="blastType">Blast preset index (<c>0..6</c>).</param>
	/// <param name="entityPosition">Resolved entity world position (<c>+0x38..+0x40</c>).</param>
	/// <param name="entityHeading">Resolved entity Y rotation in 16-bit turn units (<c>+0x60</c>).</param>
	/// <param name="spawn">Optional spawn sink; defaults to <see cref="EffectSpawn.CreateDefault"/>.</param>
	/// <returns>The list of spawned effect records.</returns>
	[Original(0x0067CD64)]
	public static List<EffectSpawnRecord?> SpawnForEntity(
		int blastType,
		Vector3 entityPosition,
		int entityHeading,
		Func<uint[], int, int, int, EffectSpawnRecord?>? spawn = null)
	{
		List<EffectSpawnRecord?> spawned = [];
		if ((uint)blastType >= PresetsByType.Count)
			return spawned;

		Func<uint[], int, int, int, EffectSpawnRecord?> emit = spawn ?? (static (vec, id, p38, p3C) => EffectSpawn.CreateDefault(vec, id, p38, p3C));
		IReadOnlyList<BlastBurstPreset> presets = PresetsByType[blastType];
		uint[] vecBits = new uint[3];

		for (int i = 0; i < presets.Count; i++)
		{
			BlastBurstPreset preset = presets[i];
			Matrix4x4 basis = Matrix4x4.Identity.RotateY(entityHeading);
			Vector3 rotated = basis.TransformPosition(preset.Offset);
			Vector3 worldPos = new(
				(float)((double)rotated.X + entityPosition.X),
				(float)((double)VerticalBaseOffset + rotated.Y + entityPosition.Y),
				(float)((double)rotated.Z + entityPosition.Z));

			vecBits[0] = BitConverter.SingleToUInt32Bits(worldPos.X);
			vecBits[1] = BitConverter.SingleToUInt32Bits(worldPos.Y);
			vecBits[2] = BitConverter.SingleToUInt32Bits(worldPos.Z);
			spawned.Add(emit(vecBits, preset.SpriteId, preset.Param38, preset.Param3C));
		}

		return spawned;
	}
}
