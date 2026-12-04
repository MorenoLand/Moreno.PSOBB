namespace PsoBB.Rendering;

using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Scenes;

/// <summary>
/// Cutscene camera preset task: a camera task whose update steps an eye and target pair toward one
/// of the fixed cutscene camera positions and publishes both to the active camera mode while the
/// cutscene camera flag stays active.
/// </summary>
public sealed class FieldCameraCutscenePreset : GameTask
{
	/// <summary>Gets the cutscene camera position presets at <c>0x00909260</c>: an eye and target pair per preset.</summary>
	[OriginalGlobal(0x00909260)]
	public static IReadOnlyList<(Vector3 Eye, Vector3 Target)> Presets { get; } =
	[
		new(new(-158.0f, 15.0f, 269.0f), new(-165.0f, 19.0f, 287.0f)),
		new(new(-206.0f, 15.0f, 262.0f), new(-210.0f, 18.0f, 290.0f)),
		new(new(-226.0f, 13.0f, 231.0f), new(-240.0f, 19.0f, 244.0f)),
		new(new(-127.0f, 12.0f, 240.0f), new(-114.0f, 24.0f, 276.0f)),
		new(new(-254.44000244140625f, 13.069999694824219f, -29.860000610351562f), new(-271.7699890136719f, 15.880000114440918f, -20.280000686645508f)),
		new(new(186.74000549316406f, 13.75f, 334.0400085449219f), new(172.58999633789062f, 13.069999694824219f, 348.1600036621094f)),
		new(new(212.08999633789062f, 17.989999771118164f, -281.32000732421875f), new(214.8300018310547f, 15.15999984741211f, -301.92999267578125f)),
		new(new(-4.800000190734863f, 11.699999809265137f, -2015.0999755859375f), new(0.4000000059604645f, 20.0f, -2032.5f)),
		new(new(12.699999809265137f, 14.5f, -1987.0f), new(30.0f, 18.799999237060547f, -1969.0f)),
		new(new(33.900001525878906f, 12.699999809265137f, -1996.5999755859375f), new(71.4000015258789f, 22.399999618530273f, -2006.5999755859375f)),
		new(new(-34.310001373291016f, 14.380000114440918f, -2001.5899658203125f), new(-53.52000045776367f, 8.899999618530273f, -2000.6099853515625f)),
		new(new(-158.8000030517578f, 13.5f, -125.4000015258789f), new(-189.3000030517578f, 19.799999237060547f, -150.5f)),
		new(new(-144.60000610351562f, 13.0f, -187.0f), new(-170.39999389648438f, 19.899999618530273f, -214.10000610351562f)),
		new(new(-93.0f, 14.600000381469727f, -197.6999969482422f), new(-99.80000305175781f, 20.0f, -236.8000030517578f)),
		new(new(-91.5f, 13.100000381469727f, -110.0f), new(-62.0f, 20.0f, -110.0f)),
		new(new(-123.6500015258789f, 12.829999923706055f, -72.18000030517578f), new(-136.0f, 14.390000343322754f, -56.529998779296875f)),
		new(new(-3.0299999713897705f, 14.229999542236328f, 206.47999572753906f), new(-22.68000030517578f, 13.850000381469727f, 210.19000244140625f)),
		new(new(1.1799999475479126f, 14.460000038146973f, -209.39999389648438f), new(-17.149999618530273f, 12.760000228881836f, -217.2100067138672f)),
		new(new(-10000.0f, 48.0f, -198.39999389648438f), new(-10000.0f, 46.5f, -236.3000030517578f)),
		new(new(-10039.400390625f, 43.29999923706055f, -176.89999389648438f), new(-10063.5f, 53.79999923706055f, -212.10000610351562f)),
		new(new(-9953.2001953125f, 42.400001525878906f, -168.10000610351562f), new(-9924.0f, 50.0f, -183.89999389648438f)),
		new(new(-10050.759765625f, 45.75f, -127.97000122070312f), new(-10070.0703125f, 41.88999938964844f, -131.4600067138672f)),
		new(new(-4019.0f, 12.369999885559082f, 0.6499999761581421f), new(-4040.06005859375f, 15.6899995803833f, -0.10999999940395355f)),
	];

	/// <summary>Gets or sets the cutscene preset task owner record at <c>0x00ACA344</c>; the creator passes it to the task base constructor.</summary>
	[OriginalGlobal(0x00ACA344)]
	public static GameTask? OwnerTask { get; set; }

	/// <summary>Gets the eye position this task publishes to the active camera mode.</summary>
	public Vector3 Eye { get; private set; }

	/// <summary>Gets the target position this task publishes to the active camera mode.</summary>
	public Vector3 Target { get; private set; }

	/// <summary>Gets the selected preset index into <see cref="Presets"/>.</summary>
	public int PresetIndex { get; }

	/// <summary>
	/// Creates the preset task under <paramref name="owner"/> when given, selects camera mode nine,
	/// seeds the eye and target from the camera controller, and publishes both to the active mode.
	/// </summary>
	/// <param name="displayId">The display identifier the creator read; the constructor reads no field from it.</param>
	/// <param name="presetIndex">The preset index into <see cref="Presets"/>.</param>
	/// <param name="owner">The task the original links this task under.</param>
	[Original(0x004D6074)]
	public FieldCameraCutscenePreset(uint displayId, int presetIndex, GameTask? owner)
	{
		_ = displayId;
		if (owner is not null)
			SetParent(owner);
		PresetIndex = presetIndex;
		FieldCameraController.SwitchCameraMode(9);
		if (FieldCameraController.Current is not FieldCameraController controller)
			return;
		Eye = controller.Eye;
		Target = controller.Target;
		FieldCameraController.SetModeScreenTransform(Eye, Target);
	}

	/// <summary>
	/// Creates the preset task for a preset index under the recorded owner task.
	/// </summary>
	/// <param name="presetIndex">The preset index into <see cref="Presets"/>.</param>
	/// <returns>The constructed task; the original's allocation-failure path cannot occur under the managed allocator.</returns>
	[Original(0x004D5FF0)]
	public static FieldCameraCutscenePreset Create(int presetIndex) =>
		new(Scene2TransitionOverlay.DisplayId, presetIndex, OwnerTask);

	/// <summary>
	/// Steps the eye and target toward the selected preset's fixed positions, marks the cutscene
	/// camera active, and publishes both positions to the active camera mode.
	/// </summary>
	[Original(0x004D5F88)]
	public override void RunTask()
	{
		(Vector3 presetEye, Vector3 presetTarget) = Presets[PresetIndex];
		Vector3 eye = Eye;
		Vector3 desiredEye = presetEye;
		FieldCameraController.StepTowards(ref eye, ref desiredEye, 0.725f);
		Eye = eye;
		Vector3 target = Target;
		Vector3 desiredTarget = presetTarget;
		FieldCameraController.StepTowards(ref target, ref desiredTarget, 0.725f);
		Target = target;
		FieldCameraController.CutsceneCameraActive = 1;
		FieldCameraController.SetModeScreenTransform(Eye, Target);
	}
}
