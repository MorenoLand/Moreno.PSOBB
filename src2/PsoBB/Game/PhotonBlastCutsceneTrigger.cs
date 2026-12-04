using PsoBB.Audio;
using PsoBB.Mathematics;
using PsoBB.Rendering;

namespace PsoBB.Game;

/// <summary>
/// Configures the cutscene camera mode for an active Photon Blast sequence (<c>0x0067C75C</c>).
/// </summary>
public static class PhotonBlastCutsceneTrigger
{
	/// <summary>
	/// Selects camera mode five when active flags require it, loads cutscene clip
	/// <paramref name="clipIndex"/> with the Photon Blast field-of-view override (<c>16930</c>),
	/// anchors the cutscene camera at <paramref name="origin"/> and <paramref name="rotationY"/>,
	/// and marks <paramref name="triggered"/> as active.
	/// </summary>
	/// <param name="clipIndex">The cutscene clip index within the selected bank.</param>
	/// <param name="origin">The anchor world position (<c>+0x38</c>).</param>
	/// <param name="rotationY">The entity Y-axis orientation in 16-bit turn units (<c>+0x60</c>).</param>
	/// <param name="triggered">Receives <c>1</c> to record that cutscene activation ran (<c>+0xFC</c>).</param>
	[Original(0x0067C75C)]
	public static void Activate(byte clipIndex, Vector3 origin, int rotationY, out int triggered)
	{
		byte clipBankIndex = SoundSelection.CurrentMode() == 14 ? (byte)1 : (byte)0;
		if ((FieldCameraController.Flags & 0xCu) != 0)
			FieldCameraController.SelectCameraMode(5);

		FieldCameraCutsceneMode.PrepareCutsceneClip(
			clipBankIndex,
			clipIndex,
			cutsceneFlags: 0,
			startFrame: 0.0f,
			frameStep: 1.0f,
			overrideFieldOfView: 16930);
		FieldCameraCutsceneMode.ApplyAnchor(origin, origin, rotationY);
		triggered = 1;
	}
}
