using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SceneDecorationFadeTestHost : RecordingObjectHost, ISceneDecorationFadeHost
	{
		private readonly ReplayedValues _values;

		public SceneDecorationFadeTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void DestroyMotionBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMotionBase(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();

		public uint CheckInView(uint function, uint instance, uint first, uint second)
		{
			Machine.Call(function).Ecx(instance).Arg(first).Arg(second).Add();
			return _values.Next("ret007BA468");
		}

		public uint GetModelEntryFirst(uint model, uint index)
		{
			Machine.Call(0x005B8610).Ecx(model).Arg(index).Add();
			return _values.Next("ret005B8610");
		}

		public uint GetModelEntrySecond(uint model, uint index)
		{
			Machine.Call(0x005B8624).Ecx(model).Arg(index).Add();
			return _values.Next("ret005B8624");
		}

		public uint GetModelPart(uint model, uint index)
		{
			Machine.Call(0x005B8638).Ecx(model).Arg(index).Add();
			return _values.Next("ret005B8638");
		}

		public int Random()
		{
			Machine.Call(0x008587A5).Add();
			return (int)_values.Next("ret008587A5");
		}

		public uint ReadDisplayFlag()
		{
			Machine.Call(0x004F7C84).Add();
			return _values.Next("ret004F7C84");
		}

		public uint AllocateModelObject(uint size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void ConstructModelObject(uint model, uint kind, uint name, uint first, uint second, uint third) =>
			Machine.Call(0x005B7A84).Ecx(model).Arg(kind).Arg(name).Arg(first).Arg(second).Arg(third).Add();

		public void DeleteModelObject(uint model, uint flags) => Machine.Call(0x004066A8).Ecx(model).Arg(flags).Add();
		public void PushTransformation() => Machine.Call(0x0082D7B0).Add();
		public void TranslateTransformation(uint position) => Machine.Call(0x0082D838).Ecx(position).Add();
		public void RotateTransformationY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();
		public void RotateTransformationX(uint angle) => Machine.Call(0x0082E9E4).Ecx(0u).Edx(angle).Add();
		public void ScaleTransformation(uint first, uint second, uint third) => Machine.Call(0x0082FA0C).Ecx(0u).Arg(first).Arg(second).Arg(third).Add();
		public void PopTransformation() => Machine.Call(0x0082DA80).Add();
		public void EnableRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void SelectTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
		public void SelectTextureSlot(uint slot) => Machine.Call(0x00829D68).Ecx(slot).Add();
		public void DrawSegmentRecord(uint record, uint first, uint second) => Machine.Call(0x0082B2F0).Arg(record).Arg(first).Arg(second).Add();
		public void DrawModelNode(uint node) => Machine.Call(0x00831758).Ecx(node).Add();
		public void DrawModelPart(uint model, uint part, uint scale) => Machine.Call(0x0083BD00).Ecx(model).Edx(part).Arg(scale).Add();
		public void ResetViewState() => Machine.Call(0x007A9044).Add();
		public void FreeBuffer(uint buffer) => Machine.Call(0x0082E960).Arg(buffer).Add();
		public void FreeBlock(uint block) => Machine.Call(0x00857E98).Arg(block).Add();

		public uint LoadSegmentTable(uint specification, out uint count)
		{
			Machine.Call(0x005B9780).Arg(specification).Arg(LowRangeCall.Stack).Add();
			count = _values.Next("count5B9780");
			return _values.Next("ret005B9780");
		}

		public void ApplySegmentTable(uint instance, uint table, uint count) => Machine.Call(0x00671384).Ecx(instance).Arg(table).Arg(count).Add();
	}

	[Fact]
	public void HoverDriftDrawObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("006703C4_hover_drift_draw_object.json", 67, m =>
		{
			var host = new SceneDecorationFadeTestHost(m);
			switch (m.Entry)
			{
				case 0x006703C4: HoverDriftDrawObject.StepFade(m.Ecx, m); break;
				case 0x00670478: HoverDriftDrawObject.Draw(m.Ecx, m, host); break;
				case 0x006704B0: HoverDriftDrawObject.DrawModel(m.Ecx, m, host); break;
				case 0x00670518: Assert.Equal(m.Eax, HoverDriftDrawObject.Create(m.Arg(0), m, host)); break;
				case 0x00670594: Assert.Equal(m.Eax, HoverDriftDrawObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00670774: HoverDriftDrawObject.InitializeDrift(m.Ecx, m, host); break;
				case 0x006706D0: HoverDriftDrawObject.ReleaseSharedModel(m, host); break;
				case 0x006706F0: HoverDriftDrawObject.CreateSharedModel(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaTwelveFadeObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00670800_area_twelve_fade_object.json", 64, m =>
		{
			var host = new SceneDecorationFadeTestHost(m);
			switch (m.Entry)
			{
				case 0x00670800: AreaTwelveFadeObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00670824: AreaTwelveFadeObject.Destroy(m.Ecx, m, host); break;
				case 0x00670874: AreaTwelveFadeObject.ReleaseSharedModel(m, host); break;
				case 0x00670894: Assert.Equal(m.Eax, AreaTwelveFadeObject.Create(m.Arg(0), m, host)); break;
				case 0x00670910: Assert.Equal(m.Eax, AreaTwelveFadeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006709D0: AreaTwelveFadeObject.Update(m.Ecx, m, host); break;
				case 0x00670A90: Assert.Equal(m.Eax, AreaTwelveFadeObject.ClassifyArea(m)); break;
				case 0x00670AA8: AreaTwelveFadeObject.CreateSharedModel(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaFiveFadeObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00670B3C_area_five_fade_object.json", 56, m =>
		{
			var host = new SceneDecorationFadeTestHost(m);
			switch (m.Entry)
			{
				case 0x00670B3C: AreaFiveFadeObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00670B60: AreaFiveFadeObject.Destroy(m.Ecx, m, host); break;
				case 0x00670BB0: AreaFiveFadeObject.ReleaseSharedModel(m, host); break;
				case 0x00670BD0: Assert.Equal(m.Eax, AreaFiveFadeObject.Create(m.Arg(0), m, host)); break;
				case 0x00670C4C: Assert.Equal(m.Eax, AreaFiveFadeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00670D08: AreaFiveFadeObject.Update(m.Ecx, m); break;
				case 0x00670DBC: AreaFiveFadeObject.Draw(m.Ecx, m, host); break;
				case 0x00670E40: AreaFiveFadeObject.CreateSharedModel(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ModelSegmentCycleObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00670ED4_model_segment_cycle_object.json", 71, m =>
		{
			var host = new SceneDecorationFadeTestHost(m);
			switch (m.Entry)
			{
				case 0x00670ED4: ModelSegmentCycleObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00671050: ModelSegmentCycleObject.Update(m.Ecx, m); break;
				case 0x006711B8: ModelSegmentCycleObject.Draw(m.Ecx, m, host); break;
				case 0x00671268: Assert.Equal(m.Eax, ModelSegmentCycleObject.Create(m, host)); break;
				case 0x006712F0: Assert.Equal(m.Eax, ModelSegmentCycleObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SceneDecorationAreaState_MatchUnicornGolden() =>
		LowRangeVector.Replay("00670FB8_scene_area_state.json", 62, m =>
		{
			var host = new SceneDecorationFadeTestHost(m);
			switch (m.Entry)
			{
				case 0x00670FB8: Assert.Equal(m.Eax, SceneDecorationAreaState.FilterArea(m)); break;
				case 0x00670FD8: SceneDecorationAreaState.ReleaseTextureList(m, host); break;
				case 0x00671000: Assert.Equal(m.Eax, SceneDecorationAreaState.GetTextureList(m)); break;
				case 0x00671008: Assert.Equal(m.Eax, SceneDecorationAreaState.HasFlagTwo(m)); break;
				case 0x00671024: Assert.Equal(m.Eax, SceneDecorationAreaState.HasFlagFour(m)); break;
				case 0x00671040: Assert.Equal(m.Eax, SceneDecorationAreaState.HasFilteredArea(m)); break;
				case 0x00671240: SceneDecorationAreaState.ReleaseSegmentTextureList(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
