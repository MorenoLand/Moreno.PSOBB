using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Behaviour checks for the global camera mode switch, transform write, and the cutscene camera
/// preset task, against the branches described by the lift and the disassembly.
/// </summary>
[Collection("Game state")]
public sealed class FieldCameraCutscenePresetTests : IDisposable
{
	public FieldCameraCutscenePresetTests()
	{
		FieldCameraController.ResetGlobals();
		FieldCameraCutscenePreset.OwnerTask = null;
	}

	public void Dispose()
	{
		FieldCameraController.ResetGlobals();
		FieldCameraCutscenePreset.OwnerTask = null;
	}

	[Fact]
	public void SelectCameraModeActivatesTheModeAndCopiesItsEyeAndTarget()
	{
		FieldCameraController controller = new()
		{
			Eye = new(1f, 2f, 3f),
			Target = new(4f, 5f, 6f),
		};
		FieldCameraController.Current = controller;
		FieldCameraMode mode = new() { Eye = new(10f, 11f, 12f), Target = new(13f, 14f, 15f) };
		FieldCameraController.Modes[7] = mode;

		FieldCameraController.SelectCameraMode(7);

		Assert.Equal(7, FieldCameraController.ActiveModeIndex);
		Assert.Equal(new(10f, 11f, 12f), controller.DesiredEye);
		Assert.Equal(new(10f, 11f, 12f), controller.Eye);
		Assert.Equal(new(13f, 14f, 15f), controller.DesiredTarget);
		Assert.Equal(new(13f, 14f, 15f), controller.Target);
	}

	[Fact]
	public void SelectCameraModeWithoutAModeWritesNothing()
	{
		FieldCameraController controller = new() { Eye = new(1f, 2f, 3f), Target = new(4f, 5f, 6f) };
		FieldCameraController.Current = controller;
		FieldCameraController.ActiveModeIndex = 3;

		FieldCameraController.SelectCameraMode(11);

		Assert.Equal(11, FieldCameraController.ActiveModeIndex);
		Assert.Equal(new(1f, 2f, 3f), controller.Eye);
		Assert.Equal(new(4f, 5f, 6f), controller.Target);
	}

	[Fact]
	public void SwitchCameraModeSavesThePreviousModeAndNotifiesTheMode()
	{
		FieldCameraController.ActiveModeIndex = 2;
		FieldCameraMode mode = new();
		FieldCameraController.Modes[9] = mode;

		Assert.True(FieldCameraController.SwitchCameraMode(9));

		Assert.Equal(9, FieldCameraController.ActiveModeIndex);
		Assert.Equal(2, FieldCameraController.PreviousModeIndex);
		Assert.Equal(4u, FieldCameraController.Flags & 4u);
	}

	[Fact]
	public void SwitchCameraModeKeepsThePreviousIndexWhenTheCurrentModeIsCutscene()
	{
		FieldCameraController.ActiveModeIndex = 5;
		FieldCameraController.Modes[9] = new FieldCameraMode();

		FieldCameraController.SwitchCameraMode(9);

		Assert.Equal(9, FieldCameraController.ActiveModeIndex);
		Assert.Equal(0, FieldCameraController.PreviousModeIndex);
	}

	[Fact]
	public void SwitchCameraModeIsBlockedWhileTheGateBitIsSet()
	{
		FieldCameraController.Flags = 4u;
		FieldCameraController.ActiveModeIndex = 2;

		Assert.False(FieldCameraController.SwitchCameraMode(9));

		Assert.Equal(2, FieldCameraController.ActiveModeIndex);
		Assert.Equal(4u, FieldCameraController.Flags);
	}

	[Fact]
	public void SwitchCameraModeNotifiesTheSelectedMode()
	{
		NotifyingMode mode = new();
		FieldCameraController.Modes[4] = mode;

		FieldCameraController.SwitchCameraMode(4);

		Assert.Equal(1, mode.Activations);
	}

	[Fact]
	public void SetModeScreenTransformWritesOnlyWhenTheGateIsOpen()
	{
		FieldCameraMode mode = new() { Eye = new(1f, 1f, 1f), Target = new(2f, 2f, 2f) };
		FieldCameraController.ActiveModeIndex = 6;
		FieldCameraController.Modes[6] = mode;

		FieldCameraController.SetModeScreenTransform(default, new(0f, 0f, -100f));

		Assert.Equal(new(1f, 1f, 1f), mode.Eye);

		FieldCameraController.Flags = 4u;
		FieldCameraController.SetModeScreenTransform(default, new(0f, 0f, -100f));

		Assert.Equal(default, mode.Eye);
		Assert.Equal(new(0f, 0f, -100f), mode.Target);
	}

	[Fact]
	public void SetModeScreenTransformRequiresAnInstalledMode()
	{
		FieldCameraController.Flags = 0xCu;
		FieldCameraController.ActiveModeIndex = 6;

		FieldCameraController.SetModeScreenTransform(default, new(0f, 0f, -100f));

		Assert.Null(FieldCameraController.Modes[6]);
	}

	[Fact]
	public void ThePresetTableHoldsTheTwentyThreeCameraPositions()
	{
		Assert.Equal(23, FieldCameraCutscenePreset.Presets.Count);
		Assert.Equal(new(-158f, 15f, 269f), FieldCameraCutscenePreset.Presets[0].Eye);
		Assert.Equal(new(-165f, 19f, 287f), FieldCameraCutscenePreset.Presets[0].Target);
		Assert.Equal(new(-4019f, 12.37f, 0.65f), FieldCameraCutscenePreset.Presets[22].Eye);
	}

	[Fact]
	public void CreateLinksTheOwnerAndSelectsCameraModeNine()
	{
		FieldCameraController.Modes[9] = new FieldCameraMode();
		GameTask owner = new();
		FieldCameraCutscenePreset.OwnerTask = owner;

		FieldCameraCutscenePreset task = FieldCameraCutscenePreset.Create(2);

		Assert.Equal(2, task.PresetIndex);
		Assert.Same(owner, task.Parent);
		Assert.Equal(9, FieldCameraController.ActiveModeIndex);
		Assert.Equal(0, FieldCameraController.PreviousModeIndex);
		Assert.Equal(0, FieldCameraController.CutsceneCameraActive);
	}

	[Fact]
	public void CreateWithoutAnOwnerLeavesTheTaskDetached()
	{
		FieldCameraController.Modes[9] = new FieldCameraMode();

		FieldCameraCutscenePreset task = FieldCameraCutscenePreset.Create(0);

		Assert.Null(task.Parent);
		Assert.Equal(0, task.PresetIndex);
	}

	[Fact]
	public void TheConstructorSeedsTheEyeAndTargetFromTheController()
	{
		FieldCameraController.Modes[9] = new FieldCameraMode();
		FieldCameraController.Current = new FieldCameraController
		{
			Eye = new(-158f, 15f, 269f),
			Target = new(-165f, 19f, 287f),
		};

		FieldCameraCutscenePreset task = FieldCameraCutscenePreset.Create(0);

		Assert.Equal(new(-158f, 15f, 269f), task.Eye);
		Assert.Equal(new(-165f, 19f, 287f), task.Target);
		Assert.Equal(task.Eye, FieldCameraController.Modes[9]!.Eye);
		Assert.Equal(task.Target, FieldCameraController.Modes[9]!.Target);
	}

	[Fact]
	public void RunTaskStepsTowardThePresetAndPublishesBothPositions()
	{
		FieldCameraController.Modes[9] = new FieldCameraMode();
		FieldCameraController.Current = new FieldCameraController
		{
			Eye = new(-148f, 15f, 269f),
			Target = new(-165f, 19f, 287f),
		};
		FieldCameraCutscenePreset task = FieldCameraCutscenePreset.Create(0);

		task.RunTask();

		Assert.Equal(1, FieldCameraController.CutsceneCameraActive);
		Assert.Equal(task.Eye, FieldCameraController.Modes[9]!.Eye);
		Assert.Equal(task.Target, FieldCameraController.Modes[9]!.Target);
		Assert.Equal(new(-165f, 19f, 287f), task.Target);
		Assert.True(task.Eye.X < -148f);
		Assert.True(task.Eye.X > -158f);
		Assert.Equal(15f, task.Eye.Y);
		Assert.Equal(269f, task.Eye.Z);
		Assert.True(FieldCameraCutscenePreset.Presets[0].Eye.X == -158f);
	}

	[Fact]
	public void RunTaskArrivingAtThePresetKeepsTheCameraOnIt()
	{
		FieldCameraController.Modes[9] = new FieldCameraMode();
		FieldCameraController.Current = new FieldCameraController
		{
			Eye = FieldCameraCutscenePreset.Presets[0].Eye,
			Target = FieldCameraCutscenePreset.Presets[0].Target,
		};
		FieldCameraCutscenePreset task = FieldCameraCutscenePreset.Create(0);

		task.RunTask();
		task.RunTask();

		Assert.Equal(FieldCameraCutscenePreset.Presets[0].Eye, task.Eye);
		Assert.Equal(FieldCameraCutscenePreset.Presets[0].Target, task.Target);
		Assert.Equal(task.Eye, FieldCameraController.Modes[9]!.Eye);
	}

	private sealed class NotifyingMode : FieldCameraMode
	{
		public int Activations { get; private set; }

		public override void OnActivated() => Activations++;
	}
}
