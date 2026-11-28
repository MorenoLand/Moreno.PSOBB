using PsoBB.Mathematics;

namespace PsoBB.Player;

/// <summary>
/// Represents one root-motion translation keyframe along a motion track (<c>16</c> bytes: integer frame + 3 float channels).
/// </summary>
public struct RootMotionKeyframe
{
	/// <summary>Keyframe time in frames.</summary>
	public int Frame;

	/// <summary>Keyframe displacement value at offset <c>+12</c>.</summary>
	public float Value;
}

/// <summary>
/// Maps an action-table entry index (<c>16 * entry + 4</c>) to a slot in the player's motion bank.
/// </summary>
public struct PlayerMotionMapping
{
	/// <summary>Index into <see cref="PlayerMotionRig.MotionBank"/>.</summary>
	public int MotionSlotIndex { get; set; }
}

/// <summary>
/// Represents one loaded motion entry in the player's motion bank (<c>8 * slot + 4</c>).
/// </summary>
public sealed class PlayerMotionSlot
{
	/// <summary>Gets or sets the frame count at offset <c>+0x04</c>.</summary>
	public uint FrameCount { get; set; }

	/// <summary>Gets or sets the runtime flags word at offset <c>+0x0A</c>.</summary>
	public ushort RuntimeFlags { get; set; }

	/// <summary>Gets or sets the optional root-motion track keyframes referenced at <c>+0x00</c>.</summary>
	public RootMotionKeyframe[] RootMotionTrack { get; set; } = [];
}

/// <summary>
/// Manages the player's indexed motion mapping table, runtime motion flags, and pose blend timers.
/// </summary>
public sealed class PlayerMotionRig
{
	/// <summary>Gets or sets the indexed motion mapping array (<c>+0xD8</c>).</summary>
	public PlayerMotionMapping[] Mappings { get; set; } = [];

	/// <summary>Gets or sets the loaded motion slots (<c>+0xDC</c>).</summary>
	public PlayerMotionSlot[] MotionBank { get; set; } = [];

	/// <summary>Gets or sets the currently bound motion slot (<c>+0xF8</c>).</summary>
	public PlayerMotionSlot? BoundMotion { get; set; }

	/// <summary>Gets or sets pose blend timer/frame A (<c>+0xB0</c>).</summary>
	public uint PoseTimerA { get; set; }

	/// <summary>Gets or sets pose blend timer/frame B (<c>+0xB4</c>).</summary>
	public uint PoseTimerB { get; set; }

	/// <summary>Gets or sets pose flag word A (<c>+0xB8</c>).</summary>
	public ushort PoseWordB8 { get; set; }

	/// <summary>Gets or sets pose flag word B (<c>+0xBA</c>).</summary>
	public ushort PoseWordBA { get; set; }

	/// <summary>Gets or sets pose flag word C (<c>+0xBC</c>).</summary>
	public ushort PoseWordBC { get; set; }

	/// <summary>Gets or sets blend weight X (<c>+0xC0</c>).</summary>
	public float BlendScalar0 { get; set; }

	/// <summary>Gets or sets blend weight Y (<c>+0xC4</c>).</summary>
	public float BlendScalar1 { get; set; }

	/// <summary>Gets or sets blend weight Z (<c>+0xC8</c>).</summary>
	public float BlendScalar2 { get; set; }

	/// <summary>Gets or sets blend step rate (<c>+0xCC</c>).</summary>
	public float BlendStep { get; set; } = 0.2f;

	/// <summary>Gets or sets auxiliary interpolation A (<c>+0xD0</c>).</summary>
	public float BlendAux0 { get; set; }

	/// <summary>Gets or sets auxiliary interpolation B (<c>+0xD4</c>).</summary>
	public float BlendAux1 { get; set; }

	/// <summary>Gets or sets active slot flags A (<c>+0xE4</c>).</summary>
	public uint StateWordE4 { get; set; }

	/// <summary>Gets or sets active slot flags B (<c>+0xE8</c>).</summary>
	public uint StateWordE8 { get; set; }

	/// <summary>Gets or sets active blend alpha (<c>+0xEC</c>).</summary>
	public float BlendAlpha { get; set; }

	/// <summary>Gets or sets active blend speed (<c>+0xF0</c>).</summary>
	public float BlendSpeed { get; set; }

	/// <summary>Gets or sets active motion entry handle A (<c>+0xF4</c>).</summary>
	public ushort ActiveHandleF4 { get; set; }

	/// <summary>Gets or sets active motion entry handle B (<c>+0xF6</c>).</summary>
	public ushort ActiveHandleF6 { get; set; }

	/// <summary>
	/// Resets the pose interpolation state fields (<c>+0xB0..+0xF6</c>) to their defaults.
	/// </summary>
	[Original(0x007A9FC4)]
	public void ResetPoseState()
	{
		PoseTimerA = 0;
		PoseTimerB = 0;
		PoseWordBA = 0;
		PoseWordB8 = 0;
		PoseWordBC = 0;
		BlendScalar0 = 0.0f;
		BlendScalar1 = 0.0f;
		BlendScalar2 = 0.0f;
		BlendStep = 0.2f;
		BlendAux0 = 0.0f;
		BlendAux1 = 0.0f;
		StateWordE4 = 0;
		StateWordE8 = 0;
		BlendAlpha = 0.0f;
		BlendSpeed = 0.0f;
		ActiveHandleF6 = 0;
		ActiveHandleF4 = 0;
	}

	/// <summary>
	/// Resolves and binds the motion slot corresponding to <paramref name="entryIndex"/>.
	/// </summary>
	/// <param name="entryIndex">Index into <see cref="Mappings"/>.</param>
	/// <returns>The newly bound <see cref="PlayerMotionSlot"/>.</returns>
	[Original(0x007A9E24)]
	public PlayerMotionSlot BindMotionByEntry(int entryIndex)
	{
		int motionIndex = Mappings[entryIndex].MotionSlotIndex;
		PlayerMotionSlot slot = MotionBank[motionIndex];
		BoundMotion = slot;
		return slot;
	}

	/// <summary>
	/// Sets bit <c>0x80</c> in <see cref="PlayerMotionSlot.RuntimeFlags"/> on the currently bound motion.
	/// </summary>
	/// <returns>The updated runtime flags word.</returns>
	[Original(0x007A98FC)]
	public ushort EnableBoundMotionFlag()
	{
		PlayerMotionSlot slot = BoundMotion!;
		slot.RuntimeFlags |= 0x80;
		return slot.RuntimeFlags;
	}

	/// <summary>
	/// Looks up the motion slot for <paramref name="entryIndex"/>, returning <see langword="null"/> for negative indices.
	/// </summary>
	/// <param name="entryIndex">Signed 16-bit mapping entry index.</param>
	/// <returns>The resolved <see cref="PlayerMotionSlot"/> or <see langword="null"/>.</returns>
	[Original(0x007AAB94)]
	public PlayerMotionSlot? GetMotionSlot(short entryIndex) =>
		entryIndex >= 0 ? MotionBank[Mappings[entryIndex].MotionSlotIndex] : null;

	/// <summary>
	/// Returns the unsigned frame count of the mapped motion entry converted to single precision.
	/// </summary>
	/// <param name="entryIndex">Signed 16-bit mapping entry index.</param>
	/// <returns>The motion frame count as a 32-bit float.</returns>
	[Original(0x007AAC0C)]
	public float GetMotionDuration(short entryIndex) =>
		(float)MotionBank[Mappings[entryIndex].MotionSlotIndex].FrameCount;

	/// <summary>
	/// Extracts forward root-motion displacement between <see cref="BlendScalar0"/> and <c>BlendScalar0 + BlendScalar2</c>
	/// along the track of <see cref="BoundMotion"/> and projects it onto the horizontal XZ plane using <paramref name="headingAngle"/>.
	/// </summary>
	/// <param name="headingAngle">Heading angle in 16-bit turn units (<c>+0x60</c>).</param>
	/// <param name="deltaX">Resulting world X displacement.</param>
	/// <param name="deltaZ">Resulting world Z displacement.</param>
	/// <returns>The raw scalar displacement along the heading vector, or <c>0.0f</c> after track end.</returns>
	[Original(0x007AAC60)]
	public float ExtractRootMotionDelta(int headingAngle, out float deltaX, out float deltaZ)
	{
		RootMotionKeyframe[] track = BoundMotion!.RootMotionTrack;
		int lastSegment = track.Length - 1;
		uint startSample = unchecked((uint)(int)BlendScalar0);
		int index = 0;
		for (; index < lastSegment; index++)
		{
			if (unchecked((uint)track[index + 1].Frame) > startSample)
				break;
		}
		if (index >= lastSegment)
		{
			deltaX = 0.0f;
			deltaZ = 0.0f;
			return 0.0f;
		}

		float startValue = InterpolateKeyframe(track, index, BlendScalar0);
		float endSampleTime = BlendScalar0 + BlendScalar2;
		uint endSample = unchecked((uint)(int)endSampleTime);
		do
		{
			if (unchecked((uint)track[index + 1].Frame) >= endSample)
				break;
			index++;
		}
		while (index < lastSegment);

		float endValue = index < lastSegment
			? InterpolateKeyframe(track, index, endSampleTime)
			: track[index].Value;

		float displacement = endValue - startValue;
		deltaX = displacement * (float)FixedPointTrigonometry.Sine(headingAngle);
		deltaZ = displacement * (float)FixedPointTrigonometry.Cosine(headingAngle);
		return displacement;
	}

	private static float InterpolateKeyframe(RootMotionKeyframe[] track, int index, float sampleTime)
	{
		uint frameA = unchecked((uint)track[index].Frame);
		uint frameB = unchecked((uint)track[index + 1].Frame);
		float span = unchecked(frameB - frameA);
		float dv = track[index + 1].Value - track[index].Value;
		float dt = sampleTime - frameA;
		return track[index].Value + dv * dt / span;
	}
}
