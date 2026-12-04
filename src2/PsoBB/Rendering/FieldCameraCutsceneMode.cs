using PsoBB.Audio;
using PsoBB.Mathematics;

namespace PsoBB.Rendering;

/// <summary>
/// Keyframed Ninja cutscene camera mode (mode five) with optional up-vector roll support.
/// </summary>
public sealed class FieldCameraCutsceneMode : FieldCameraMode
{
	/// <summary>Gets the per-operation-mode metadata table base pointers at <c>0x009ACC20</c>.</summary>
	[OriginalGlobal(0x009ACC20)]
	public static object?[] CutsceneMetadataBanks { get; } = new object?[8];

	/// <summary>Gets the per-bank cutscene motion data tables at <c>0x00A48AE0</c>.</summary>
	[OriginalGlobal(0x00A48AE0)]
	public static object?[]?[] CutsceneMotionBanks { get; } = new object?[4][];

	/// <summary>
	/// Initializes cutscene camera mode five and zeroes its origin, roll, and playback frame state.
	/// </summary>
	[Original(0x004D66D0)]
	public FieldCameraCutsceneMode()
	{
		Flags = 0;
		FieldCameraController.CutsceneOverrideFieldOfView = 0;
		FieldCameraController.StoredMode5FieldOfView = 0;
		IsPlaybackActive = false;
		IsRollEnabled = false;
		ClipBankIndex = 0;
		ClipIndex = 0;
		CutsceneMetadata = null;
		CameraMotionData = null;
		CutsceneFlags = 0;
		CurrentFrame = 0.0f;
		FrameStep = 0.0f;
		CameraOrigin = default;
		MotionOrigin = default;
		MotionYawAngle = 0;
		RollAngle = 0;
	}

	/// <summary>Gets or sets the active cutscene motion pointer (<c>+0x94</c>).</summary>
	public object? CameraMotionData { get; set; }

	/// <summary>Gets or sets the resolved cutscene metadata entry (<c>+0x98</c>).</summary>
	public object? CutsceneMetadata { get; set; }

	/// <summary>Gets or sets the active clip bank selector byte (<c>+0x9C</c>).</summary>
	public byte ClipBankIndex { get; set; }

	/// <summary>Gets or sets the active clip index byte (<c>+0x9D</c>).</summary>
	public byte ClipIndex { get; set; }

	/// <summary>Gets or sets the base origin offset added when transforming world-relative cutscene motion.</summary>
	public Vector3 CameraOrigin { get; set; }

	/// <summary>Gets or sets an auxiliary float paired with the camera origin.</summary>
	public float OriginScale { get; set; }

	/// <summary>Gets or sets the secondary motion origin vector.</summary>
	public Vector3 MotionOrigin { get; set; }

	/// <summary>Gets or sets an auxiliary float paired with the secondary motion origin.</summary>
	public float MotionScale { get; set; }

	/// <summary>Gets or sets the world-space yaw rotation applied to non-object-relative cutscene camera paths.</summary>
	public int MotionYawAngle { get; set; }

	/// <summary>Gets or sets the keyframed camera roll angle around the view axis in 16-bit turn units.</summary>
	public int RollAngle { get; set; }

	/// <summary>Gets or sets the active cutscene frame number.</summary>
	public float CurrentFrame { get; set; }

	/// <summary>Gets or sets the frame advance increment per update.</summary>
	public float FrameStep { get; set; }

	/// <summary>Gets or sets whether keyframed cutscene playback is active.</summary>
	public bool IsPlaybackActive { get; set; }

	/// <summary>Gets or sets whether roll output is enabled.</summary>
	public bool IsRollEnabled { get; set; }

	/// <summary>Gets or sets cutscene completion flags (bit 0 indicates end of non-looping clip).</summary>
	public ushort CutsceneFlags { get; set; }

	/// <summary>
	/// Advances the keyframed cutscene camera using an explicit sampled keyframe callback or default pose.
	/// </summary>
	[Original(0x004D68A0)]
	public override void OnUpdate() =>
		UpdateFromSample(Eye, Vector3.Subtract(Target, Eye), RollAngle, FieldOfView, clipFlags: 0, frameCount: 1);

	/// <summary>
	/// Evaluates a sampled keyframe pose <paramref name="position"/> and <paramref name="direction"/>, updating eye, target, roll, and playback clock.
	/// </summary>
	/// <param name="position">Sampled keyframe eye position or offset.</param>
	/// <param name="direction">Sampled keyframe forward or relative direction vector.</param>
	/// <param name="roll">Sampled keyframe roll angle in 16-bit turn units.</param>
	/// <param name="fieldOfView">Sampled field-of-view angle in 16-bit turn units.</param>
	/// <param name="clipFlags">Motion header flag bits (bit 2 normalized world target vs rotated origin, bit 5 loop, bit 7 point-at mode).</param>
	/// <param name="frameCount">Total keyframe count in the active clip.</param>
	public void UpdateFromSample(
		Vector3 position,
		Vector3 direction,
		int roll,
		int fieldOfView,
		uint clipFlags,
		int frameCount)
	{
		FieldOfView = FieldCameraController.CutsceneOverrideFieldOfView == -1
			? fieldOfView
			: FieldCameraController.CutsceneOverrideFieldOfView;
		RollAngle = roll;
		if ((clipFlags & 4u) != 0)
		{
			if ((clipFlags & 0x80u) != 0)
			{
				FieldOfView = 14017;
				Vector3 flat = new(direction.X, 0.0f, direction.Z);
				if (flat.LengthSquared() != 0.0f)
					Vector3.Normalize(ref flat);
				Eye = new Vector3(
					(float)((double)position.X - flat.X * 40.0),
					position.Y,
					(float)((double)position.Z - flat.Z * 40.0));
				Target = new Vector3(
					(float)((double)direction.X + position.X),
					(float)((double)direction.Y + position.Y),
					(float)((double)position.Z + direction.Z));
			}
			else
			{
				Target = new Vector3(
					(float)((double)direction.X + position.X),
					(float)((double)direction.Y + position.Y),
					(float)((double)direction.Z + position.Z));
				Eye = position;
			}
		}
		else
		{
			Vector3 pos = position;
			Vector3 dir = direction;
			if (dir.LengthSquared() != 0.0f)
				Vector3.Normalize(ref dir);
			Matrix4x4 rotation = Matrix4x4.Identity.RotateY(MotionYawAngle);
			Vector3 posRot = rotation.TransformDirection(pos);
			Vector3 dirRot = rotation.TransformDirection(dir);
			Vector3 eye = new(
				(float)((double)posRot.X + CameraOrigin.X),
				(float)((double)posRot.Y + CameraOrigin.Y),
				(float)((double)posRot.Z + CameraOrigin.Z));
			Eye = eye;
			Target = new Vector3(
				(float)((double)dirRot.X + eye.X),
				(float)((double)eye.Y + dirRot.Y),
				(float)((double)dirRot.Z + eye.Z));
		}

		float nextFrame = (float)((double)CurrentFrame + FrameStep);
		CurrentFrame = nextFrame;
		double endFrame = frameCount - 1;
		if (endFrame < nextFrame || nextFrame >= 5000.0f)
		{
			if ((clipFlags & 0x20u) != 0)
				CurrentFrame = 0.0f;
			else
			{
				CurrentFrame = (float)endFrame;
				CutsceneFlags |= 1;
			}
		}
	}

	/// <summary>
	/// Updates controller angles from mode eye/target, rotates the camera up axis by <see cref="RollAngle"/> when nonzero, and applies the view transform.
	/// </summary>
	[Original(0x004D6BC0)]
	public override void OnPostUpdate()
	{
		if (FieldCameraController.Current is not FieldCameraController controller)
			return;
		Vector3 direction = new(
			(float)((double)Target.X - Eye.X),
			(float)((double)Target.Y - Eye.Y),
			(float)((double)Target.Z - Eye.Z));
		Vector3 up = new(0.0f, 1.0f, 0.0f);
		FieldCameraController.ComputeAnglesFromDirection(direction, out int pitch, out int yaw);
		controller.PitchAngle = pitch;
		controller.YawAngle = yaw;
		if (RollAngle != 0)
		{
			float horizontalSq = (float)((double)direction.X * direction.X + (double)direction.Z * direction.Z);
			_ = FloatingPointMath.SquareRoot(horizontalSq);
			const double TwoPi = 6.283184051513672;
			int rollYaw = FloatingPointMath.TruncateToInt32(Math.Atan2((double)direction.X, (double)direction.Z) * 65536.0 / TwoPi);
			up = Matrix4x4.Identity.RotateY(rollYaw).RotateZ(RollAngle).TransformDirection(up);
		}
		CameraView.ApplyLookAt(controller.Eye, controller.Target, up);
		FieldCameraController.GlobalEye = controller.Eye;
	}

	/// <summary>
	/// Assigns the world-relative camera origin, motion origin, and motion yaw angle on mode five when initialized.
	/// </summary>
	/// <param name="cameraOrigin">The base world origin offset added to sampled camera eye positions.</param>
	/// <param name="motionOrigin">The secondary motion origin vector.</param>
	/// <param name="motionYawAngle">The world yaw angle in 16-bit turn units applied to relative camera paths.</param>
	[Original(0x004D681C)]
	public static void ApplyAnchor(Vector3 cameraOrigin, Vector3 motionOrigin, int motionYawAngle)
	{
		if (FieldCameraController.Modes[5] is not FieldCameraCutsceneMode cutscene)
			return;
		cutscene.CameraOrigin = cameraOrigin;
		cutscene.MotionOrigin = motionOrigin;
		cutscene.MotionYawAngle = motionYawAngle;
	}

	/// <summary>
	/// Loads cutscene metadata and camera motion clip references onto camera mode five.
	/// </summary>
	/// <param name="clipBankIndex">The bank selector byte (<c>+0x9C</c>).</param>
	/// <param name="clipIndex">The clip index byte (<c>+0x9D</c>).</param>
	/// <param name="cutsceneFlags">Initial cutscene completion flags (<c>+0x9E</c>).</param>
	/// <param name="startFrame">Initial playback frame (<c>+0xA0</c>).</param>
	/// <param name="frameStep">Frame increment per update (<c>+0xA4</c>).</param>
	/// <returns>The active mode five instance, or <see langword="null"/> when mode five is not installed.</returns>
	[Original(0x004D67A0)]
	public static FieldCameraCutsceneMode? LoadCutsceneClip(
		byte clipBankIndex,
		byte clipIndex,
		ushort cutsceneFlags = 0,
		float startFrame = 0.0f,
		float frameStep = 1.0f)
	{
		if (FieldCameraController.Modes[5] is not FieldCameraCutsceneMode cutscene)
			return null;

		cutscene.ClipIndex = clipIndex;
		cutscene.ClipBankIndex = clipBankIndex;
		cutscene.CutsceneFlags = cutsceneFlags;
		cutscene.CurrentFrame = startFrame;
		cutscene.FrameStep = frameStep;

		int mode = SoundSelection.CurrentMode();
		if ((uint)mode < (uint)CutsceneMetadataBanks.Length)
		{
			if (CutsceneMetadataBanks[mode] is object?[] modeEntries && (uint)cutscene.ClipBankIndex < (uint)modeEntries.Length)
				cutscene.CutsceneMetadata = modeEntries[cutscene.ClipBankIndex];
			else
				cutscene.CutsceneMetadata = CutsceneMetadataBanks[mode];
		}

		object?[]? bank = (uint)clipBankIndex < (uint)CutsceneMotionBanks.Length ? CutsceneMotionBanks[clipBankIndex] : null;
		cutscene.CameraMotionData = bank is not null && (uint)cutscene.ClipIndex < (uint)bank.Length ? bank[cutscene.ClipIndex] : null;
		return cutscene;
	}

	/// <summary>
	/// Captures the current camera field of view into <see cref="FieldCameraController.StoredMode5FieldOfView"/>,
	/// sets <see cref="FieldCameraController.CutsceneOverrideFieldOfView"/>, and loads the requested cutscene clip.
	/// </summary>
	/// <param name="clipBankIndex">The bank selector byte.</param>
	/// <param name="clipIndex">The clip index byte.</param>
	/// <param name="cutsceneFlags">Initial cutscene flags.</param>
	/// <param name="startFrame">Initial playback frame.</param>
	/// <param name="frameStep">Frame increment per update.</param>
	/// <param name="overrideFieldOfView">Override field-of-view value applied during cutscene playback.</param>
	/// <returns>The updated mode five instance, or <see langword="null"/> when mode five is not installed.</returns>
	[Original(0x004D6770)]
	public static FieldCameraCutsceneMode? PrepareCutsceneClip(
		byte clipBankIndex,
		byte clipIndex,
		ushort cutsceneFlags = 0,
		float startFrame = 0.0f,
		float frameStep = 1.0f,
		int overrideFieldOfView = 0)
	{
		if (FieldCameraController.Current is FieldCameraController controller)
		{
			FieldCameraController.StoredMode5FieldOfView = controller.FieldOfView;
			FieldCameraController.CutsceneOverrideFieldOfView = overrideFieldOfView;
		}
		return LoadCutsceneClip(clipBankIndex, clipIndex, cutsceneFlags, startFrame, frameStep);
	}

	/// <summary>
	/// Marks cutscene playback as finished when the controller has switched away from mode five and returns the cutscene mode.
	/// </summary>
	/// <returns>The active cutscene mode five instance, or <see langword="null"/> when none is installed.</returns>
	[Original(0x004D6864)]
	public static FieldCameraCutsceneMode? SyncPlaybackStatus()
	{
		if (FieldCameraController.Modes[5] is not FieldCameraCutsceneMode cutscene)
			return null;
		if (FieldCameraController.GetCurrentModeIndex() != 5)
			cutscene.CutsceneFlags |= 1;
		return cutscene;
	}
}
