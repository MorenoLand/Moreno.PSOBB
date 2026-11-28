using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// A static emitter entry from a Photon Blast emitter table at <c>0x009CB3E0</c>.
/// </summary>
/// <param name="SpriteId">Effect sprite definition identifier passed to <see cref="EffectSpawn.CreateOrientedWithParams"/>.</param>
/// <param name="Param38">Primary parameter stored at record offset <c>+0x38</c>.</param>
/// <param name="Param3C">Secondary parameter stored at record offset <c>+0x3C</c>.</param>
/// <param name="DelayFrames">Trigger delay or frame parameter copied to slot offset <c>+0x10</c>.</param>
/// <param name="AngleX">Local X-axis orientation angle in 16-bit turn units.</param>
/// <param name="AngleY">Local Y-axis orientation angle in 16-bit turn units.</param>
/// <param name="AngleZ">Local Z-axis orientation angle in 16-bit turn units.</param>
/// <param name="Flags">Optional packed spawn flags passed as an unsigned 16-bit value.</param>
public sealed record PhotonBlastEmitterDefinition(
	int SpriteId,
	int Param38,
	int Param3C,
	int DelayFrames,
	int AngleX,
	int AngleY,
	int AngleZ,
	int Flags);

/// <summary>
/// Per-emitter runtime slot created by <see cref="PhotonBlastEmitterSpawner.InitializeEmitters"/>.
/// </summary>
/// <param name="SpawnRecord">The spawned effect record, or <see langword="null"/> when allocation failed.</param>
/// <param name="DelayFrames">The copied delay/frame value at slot offset <c>+0x10</c>.</param>
/// <param name="AngleX">The copied X angle at slot offset <c>+0x14</c>.</param>
/// <param name="AngleY">The copied Y angle at slot offset <c>+0x18</c>.</param>
/// <param name="AngleZ">The copied Z angle at slot offset <c>+0x1C</c>.</param>
public sealed record PhotonBlastEmitterInstance(
	EffectSpawnRecord? SpawnRecord,
	int DelayFrames,
	int AngleX,
	int AngleY,
	int AngleZ);

/// <summary>
/// Initializes oriented Photon Blast sprite emitters from the per-type preset table at <c>0x009CB3E0</c> (<c>0x0067D660</c>).
/// </summary>
public static class PhotonBlastEmitterSpawner
{
	private static readonly Vector3 UpAxis = new(0.0f, 1.0f, 0.0f);

	/// <summary>
	/// Preset emitter definitions indexed by Photon Blast type (<c>0..6</c>) from <c>0x009CB3E0</c>.
	/// </summary>
	[OriginalGlobal(0x009CB3E0)]
	public static readonly IReadOnlyList<IReadOnlyList<PhotonBlastEmitterDefinition>> DefinitionsByBlastType =
	[
		[
			new(338, 109, 15, 17, 0, 0, 0, 0),
			new(338, 124, 15, 12, 0, 0, 0, 0),
			new(357, 1, 1, 49, 0, 0, 0, 0),
			new(347, 1, 1, 49, 0, 0, 0, 0),
			new(371, 66, 54, 30, 0, 0, 0, 0),
			new(371, 66, 54, 40, 0, 0, 0, 0),
		],
		[
			new(348, 1, 110, 34, 0, 0, 0, 0),
			new(348, 1, 110, 35, 0, 0, 0, 0),
			new(349, 85, 22, 12, -16384, -910, 0, 0),
			new(349, 85, 22, 17, -16384, 910, 0, 0),
			new(345, 87, 12, 7, 16384, 0, 0, 0),
			new(373, 95, 1, 7, 0, 0, 0, 0),
			new(373, 100, 1, 7, 0, 0, 0, 0),
			new(373, 110, 1, 7, 0, 0, 0, 0),
			new(355, 24, 2, 29, 0, 0, 0, 0),
			new(355, 58, 2, 7, 0, 0, 0, 0),
			new(354, 59, 2, 7, 0, 0, 0, 0),
			new(355, 85, 2, 29, 0, 0, 0, 0),
			new(346, 5, 1, 7, 0, 0, 0, 0),
			new(370, 4, 1, 7, 0, 0, 0, 0),
			new(347, 6, 1, 7, 0, 0, 0, 0),
			new(346, 65, 1, 7, 0, 0, 0, 0),
			new(370, 63, 1, 7, 0, 0, 0, 0),
			new(347, 64, 1, 7, 0, 0, 0, 0),
			new(372, 108, 1, 7, 0, 0, 0, 0),
		],
		[
			new(304, 10, 66, 33, 0, 0, 0, 0),
			new(305, 55, 15, 33, 0, 0, 0, 0),
			new(306, 55, 20, 33, 0, 0, 0, 0),
			new(306, 85, 3, 33, 16384, 0, 0, 0),
			new(307, 57, 1, 33, 0, 0, 0, 0),
			new(307, 75, 1, 33, 16384, 0, 0, 0),
			new(321, 90, 40, 4, 0, 0, 0, 0),
			new(321, 135, 5, 4, 0, 0, 0, 0),
			new(321, 145, 2, 4, 0, 0, 0, 0),
		],
		[
			new(310, 30, 20, 39, 0, 0, 0, 0),
			new(311, 20, 40, 17, 0, 0, 0, 0),
			new(311, 20, 40, 27, 0, 0, 0, 0),
			new(312, 45, 1, 39, 0, 0, 0, 0),
			new(313, 10, 50, 39, 0, 0, 0, 0),
			new(314, 52, 20, 39, 0, 0, 0, 0),
			new(315, 52, 20, 39, 0, 0, 0, 0),
			new(317, 57, 1, 39, 0, 0, 0, 0),
			new(316, 107, 1, -2, 0, 0, 0, 0),
			new(320, 107, 1, -2, 0, 0, 0, 0),
		],
		[
			new(340, 1, 115, 21, 0, 0, 0, 0),
			new(341, 2, 115, 21, 0, 0, 0, 0),
			new(340, 1, 115, 28, 0, 0, 0, 0),
			new(341, 2, 115, 28, 0, 0, 0, 0),
			new(340, 1, 110, 34, 0, 0, 0, 0),
			new(341, 2, 110, 34, 0, 0, 0, 0),
			new(340, 1, 110, 41, 0, 0, 0, 0),
			new(341, 2, 110, 41, 0, 0, 0, 0),
			new(340, 1, 110, 55, 0, 0, 0, 0),
			new(341, 2, 110, 55, 0, 0, 0, 0),
			new(340, 1, 110, 62, 0, 0, 0, 0),
			new(341, 2, 110, 62, 0, 0, 0, 0),
			new(340, 1, 110, 49, 0, 0, 0, 0),
			new(341, 2, 110, 49, 0, 0, 0, 0),
			new(340, 1, 110, 70, 0, 0, 0, 0),
			new(341, 2, 110, 70, 0, 0, 0, 0),
			new(340, 1, 115, 78, 0, 0, 0, 0),
			new(341, 2, 115, 78, 0, 0, 0, 0),
			new(344, 1, 1, 2, 0, 0, 0, 0),
			new(344, 60, 1, 2, 0, 0, 0, 0),
			new(347, 1, 1, 2, 0, 0, 0, 0),
			new(347, 60, 1, 2, 0, 0, 0, 0),
			new(350, 106, 1, 12, 0, 0, 0, 0),
			new(350, 108, 1, 12, 0, 0, 0, 0),
			new(345, 108, 7, 12, 0, 32768, 0, 0),
			new(342, 117, 1, 78, 0, 32768, 0, 0),
			new(343, 117, 1, 78, 0, 32768, 0, 0),
			new(342, 119, 1, 78, 0, 32768, 0, 0),
			new(343, 119, 1, 78, 0, 32768, 0, 0),
			new(342, 121, 1, 78, 0, 32768, 0, 0),
			new(343, 121, 1, 78, 0, 32768, 0, 0),
			new(372, 106, 1, 78, 0, 0, 0, 0),
		],
		[
			new(356, 78, 1, 33, 0, 0, 0, 0),
			new(359, 1, 110, 37, 0, 0, 0, 0),
			new(359, 1, 110, 41, 0, 0, 0, 0),
			new(360, 87, 1, 5, 0, 0, 0, 0),
			new(360, 89, 1, 5, 0, 0, 0, 0),
			new(358, 1, 1, 5, 0, 0, 0, 0),
		],
		[
			new(356, 88, 1, 33, 0, 0, 0, 0),
			new(359, 1, 110, 37, 0, 0, 0, 0),
			new(359, 1, 110, 41, 0, 0, 0, 0),
			new(360, 87, 1, 5, 0, 0, 0, 0),
			new(360, 89, 1, 5, 0, 0, 0, 0),
			new(358, 1, 1, 5, 0, 0, 0, 0),
		],
	];

	/// <summary>
	/// Allocates and populates the emitter instance array for <paramref name="blastType"/> around
	/// <paramref name="position"/> oriented by <paramref name="rotationY"/>.
	/// </summary>
	/// <param name="blastType">The Photon Blast index (<c>0..6</c>).</param>
	/// <param name="position">The entity origin vector (<c>+0x38</c>).</param>
	/// <param name="rotationY">The entity Y-axis facing angle in 16-bit turn units (<c>+0x60</c>).</param>
	/// <returns>The initialized emitter instances, or <see langword="null"/> when the table count is zero.</returns>
	[Original(0x0067D660)]
	public static PhotonBlastEmitterInstance[]? InitializeEmitters(
		int blastType,
		Vector3 position,
		int rotationY)
	{
		IReadOnlyList<PhotonBlastEmitterDefinition> definitions = DefinitionsByBlastType[blastType];
		if (definitions.Count == 0)
			return null;

		uint[] positionBits =
		[
			BitConverter.SingleToUInt32Bits(position.X),
			BitConverter.SingleToUInt32Bits(position.Y),
			BitConverter.SingleToUInt32Bits(position.Z),
		];
		uint[] secondaryAngles = new uint[3];
		PhotonBlastEmitterInstance[] instances = new PhotonBlastEmitterInstance[definitions.Count];

		for (int i = 0; i < definitions.Count; i++)
		{
			PhotonBlastEmitterDefinition definition = definitions[i];
			if (definition.AngleZ != 0 || definition.AngleX != 0 || definition.AngleY != 0)
			{
				Matrix4x4 localMatrix = Matrix4x4.Identity
					.RotateZ(definition.AngleZ)
					.RotateX(definition.AngleX)
					.RotateY(definition.AngleY);
				Vector3 direction = localMatrix.TransformPosition(UpAxis);
				Matrix4x4 worldMatrix = Matrix4x4.Identity.RotateY(rotationY);
				direction = worldMatrix.TransformPosition(direction);
				Angle.DirectionToAngles(direction, out int angleX, out int angleZ);
				secondaryAngles[0] = unchecked((uint)angleX);
				secondaryAngles[1] = 0u;
				secondaryAngles[2] = unchecked((uint)angleZ);
			}
			else
			{
				secondaryAngles[0] = 0u;
				secondaryAngles[1] = 0u;
				secondaryAngles[2] = 0u;
			}

			EffectSpawnRecord? record = EffectSpawn.CreateOrientedWithParams(
				positionBits,
				secondaryAngles,
				definition.SpriteId,
				definition.Param38,
				definition.Param3C,
				unchecked((short)(ushort)definition.Flags));

			instances[i] = new PhotonBlastEmitterInstance(
				record,
				definition.DelayFrames,
				definition.AngleX,
				definition.AngleY,
				definition.AngleZ);
		}

		return instances;
	}
}
