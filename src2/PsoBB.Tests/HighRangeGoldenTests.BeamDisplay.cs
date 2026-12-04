using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class BeamDisplayTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IBeamDisplayHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void ConstructPanelBase(uint instance, uint first, uint second) => Machine.Call(0x0066982C).Ecx(instance).Arg(first).Arg(second).Add();

		public void UpdatePanelBase(uint instance) => Machine.Call(0x006698E0).Ecx(instance).Add();

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Next(0x006DC358);
		}

		public uint GetSessionKind()
		{
			Machine.Call(0x0078B1C4).Add();
			return Next(0x0078B1C4);
		}

		public double GetAbsoluteValue(uint value)
		{
			Machine.Call(0x0082E900).Arg(value).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082E900));
		}

		public uint AllocateModelMemory(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructPartyWarpRegion(uint instance, uint position, uint radius) =>
			Machine.Call(0x00640FB4).Ecx(instance).Arg(position).Arg(radius).Data(position, 12).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public void EnterBeamDrawState() => Machine.Call(0x00835F78).Ecx(0u).Add();

		public void LeaveBeamDrawState() => Machine.Call(0x0083603C).Add();

		public void BeginBeamPass() => Machine.Call(0x00835068).Add();

		public void EndBeamPass() => Machine.Call(0x00835078).Add();

		public void DrawBeamModel(uint model) => Machine.Call(0x00835090).Ecx(model).Add();

		public void DrawPosedBeamModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();

		public void SetModelPartFrame(uint part, uint frame) => Machine.Call(0x0081A588).Arg(part).Arg(frame).Add();

		public void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument3).Arg(argument4).Arg(argument5).Add();

		public void PrepareArchive(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, int index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next(0x005B8638);
		}

		public uint FindTextureIndex(uint textures, uint name)
		{
			Machine.Call(0x0081A630).Arg(textures).Arg(name).Add();
			return Next(0x0081A630);
		}

		public uint CreateBeamAnimator(uint mode, uint model, uint count)
		{
			Machine.Call(0x0066F3D4).Arg(mode).Arg(model).Arg(count).Add();
			return Next(0x0066F3D4);
		}
	}

	private sealed class BeamSelectorPanelTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IBeamSelectorPanelHost
	{
		private static readonly uint[] FormattedWords = [0x00410041, 0x002D0042, 0x00310030, 0x00000032, 0, 0, 0, 0];

		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void ConstructPanelBase(uint instance, uint first, uint second) => Machine.Call(0x0066982C).Ecx(instance).Arg(first).Arg(second).Add();

		public void DestroyPanelBase(uint instance) => Machine.Call(0x0066873C).Ecx(instance).Add();

		public uint CheckPanelCondition(uint instance, uint first, uint second)
		{
			Machine.Call(0x00669A58).Ecx(instance).Arg(first).Arg(second).Add();
			return Next(0x00669A58);
		}

		public void RefreshPanelBase(uint instance) => Machine.Call(0x00669BD8).Ecx(instance).Add();

		public void ReleaseHeldWindow(uint instance) => Machine.Call(0x00668638).Ecx(instance).Add();

		public void ClearActiveCursorFlag() => Machine.Call(0x00717D48).Add();

		public void RaiseActiveCursorFlag() => Machine.Call(0x00717D68).Add();

		public uint GetCursorSlot(uint window)
		{
			Machine.Call(0x007365F4).Ecx(window).Add();
			return Next(0x007365F4);
		}

		public uint GetActiveWindow()
		{
			Machine.Call(0x00791B48).Add();
			return Next(0x00791B48);
		}

		public uint CheckWindowCategory(uint window, uint category)
		{
			Machine.Call(0x0078FD68).Ecx(window).Arg(category).Add();
			return Next(0x0078FD68);
		}

		public void ReportClosedSlot(uint slot) => Machine.Call(0x0079F500).Arg(slot).Add();

		public void SelectInterfaceLayer(uint layer) => Machine.Call(0x00791748).Arg(layer).Add();

		public uint GetWindowTemplate(uint kind)
		{
			Machine.Call(0x0073EC50).Arg(kind).Add();
			return Next(0x0073EC50);
		}

		public uint CreateTextWindow(uint template, uint kind, uint argument)
		{
			Machine.Call(0x007354FC).Arg(template).Arg(kind).Arg(argument).Add();
			return Next(0x007354FC);
		}

		public uint GetUnitxtString(uint group, uint index)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(index).Add();
			return Next(0x00792FE8);
		}

		public void AddWindowItem(uint window, uint text, uint style, uint index) => Machine.Call(0x00735C90).Ecx(window).Arg(text).Arg(style).Arg(index).Add();

		public void AddWindowItemFromRecord(uint window, ReadOnlySpan<byte> text, uint style, uint index) =>
			Machine.Call(0x00735C90).Ecx(window).Arg(LowRangeCall.Stack).Arg(style).Arg(index).Data(text).Add();

		public void LayoutWindowText(uint window) => Machine.Call(0x0073608C).Ecx(window).Add();

		public void FitWindow(uint window) => Machine.Call(0x00736458).Ecx(window).Add();

		public uint CreateTextControl(ReadOnlySpan<uint> extent, uint rows)
		{
			Machine.Call(0x00735708).Arg(LowRangeCall.Stack).Arg(rows).Data(extent).Add();
			return Next(0x00735708);
		}

		public uint GetFormatText(uint size)
		{
			Machine.Call(0x00793168).Arg(size).Add();
			return Next(0x00793168);
		}

		public void FormatWideText(Span<byte> buffer, uint format, uint text, uint number)
		{
			Machine.Call(0x00857E29).Arg(LowRangeCall.Stack).Arg(format).Arg(text).Arg(number).Add();
			for (int index = 0; index < FormattedWords.Length; index++)
				BitConverter.TryWriteBytes(buffer.Slice(index * 4, 4), FormattedWords[index]);
		}

		public void ShowDebugText(uint id, uint text) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint AllocateModelMemory(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument3).Arg(argument4).Arg(argument5).Add();
	}

	private sealed class FieldEntityBaseObjectTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IFieldEntityBaseHost
	{
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();

		public void ReleaseWindow(uint window) => Machine.Call(0x007127B0).Ecx(window).Add();

		public void DestroyHeldEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
	}

	[Fact]
	public void BeamDisplayGlobals_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066D458_beam_display_globals.json", 29, m =>
		{
			var host = new BeamDisplayTestHost(m);
			switch (m.Entry)
			{
				case 0x0066D458: Assert.Equal(m.Eax, BeamDisplayObjects.PollSerialChange(m, host)); break;
				case 0x0066D490: BeamDisplayObjects.ForwardTextureToAnimator(m, host); break;
				case 0x0066D4A8: BeamDisplayObjects.BindBeamTextures(m, host); break;
				case 0x0066D4B4: BeamDisplayObjects.FinishAnimator(m, host); break;
				case 0x0066D6B4: BeamDisplayObjects.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BeamDisplayConstructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066D4C4_beam_display_constructors.json", 78, m =>
		{
			var host = new BeamDisplayTestHost(m);
			switch (m.Entry)
			{
				case 0x0066D4C4: Assert.Equal(m.Eax, BeamDisplayObjects.Create(m.Arg(0), m, host)); break;
				case 0x0066D540: Assert.Equal(m.Eax, BeamDisplayObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066D840: Assert.Equal(m.Eax, BeamDisplayObjects.CreateVariant(m.Arg(0), m, host)); break;
				case 0x0066D8BC: Assert.Equal(m.Eax, BeamDisplayObjects.ConstructVariant(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BeamDisplayDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066D700_beam_display_draw.json", 18, m =>
		{
			var host = new BeamDisplayTestHost(m);
			switch (m.Entry)
			{
				case 0x0066D700: BeamDisplayObjects.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BeamDisplayResources_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066DB88_beam_resources.json", 6, m =>
		{
			var host = new BeamDisplayTestHost(m);
			switch (m.Entry)
			{
				case 0x0066DB88: Assert.Equal(m.Eax, BeamDisplayObjects.LoadResources(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BeamSelectorChoice_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066DA28_beam_selector_choice.json", 18, m =>
		{
			var host = new BeamSelectorPanelTestHost(m);
			switch (m.Entry)
			{
				case 0x0066DA28: Assert.Equal(m.Eax, BeamSelectorPanelObject.ReadChoice(m.Ecx, m, host)); break;
				case 0x0066DAB4: BeamSelectorPanelObject.CreateWindow(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066DB7C: BeamSelectorPanelObject.ReleaseWindow(m.Ecx, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BeamSelectorLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066DD28_beam_selector_lifecycle.json", 34, m =>
		{
			var host = new BeamSelectorPanelTestHost(m);
			switch (m.Entry)
			{
				case 0x0066DD28: BeamSelectorPanelObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066DD4C: BeamSelectorPanelObject.Destroy(m.Ecx, m, host); break;
				case 0x0066DD9C: Assert.Equal(m.Eax, BeamSelectorPanelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066E158: BeamSelectorPanelObject.Refresh(m.Ecx, m, host); break;
				case 0x0066E1C4: BeamSelectorPanelObject.ReleaseArchive(m, host); break;
				case 0x0066E1E0: BeamSelectorPanelObject.LoadArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BeamSelectorUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066DE54_beam_selector_update.json", 35, m =>
		{
			var host = new BeamSelectorPanelTestHost(m);
			switch (m.Entry)
			{
				case 0x0066DE54: BeamSelectorPanelObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void BeamSelectorDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066E0DC_beam_selector_draw.json", 5, m =>
		{
			var host = new BeamSelectorPanelTestHost(m);
			switch (m.Entry)
			{
				case 0x0066E0DC: BeamSelectorPanelObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void FieldEntityBaseObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066E274_field_entity_base.json", 26, m =>
		{
			var host = new FieldEntityBaseObjectTestHost(m);
			switch (m.Entry)
			{
				case 0x0066E274: FieldEntityBaseObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066E298: FieldEntityBaseObject.Destroy(m.Ecx, m, host); break;
				case 0x0066E2E8: Assert.Equal(m.Eax, FieldEntityBaseObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0066E318: WindowHoldingEntityObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
