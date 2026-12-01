using System;
using System.Collections.Generic;
using System.Text.Json;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class EndingHost(LowRangeVector machine) : RecordingObjectHost(machine), IEndingStageHost, IEndingSavePromptHost
	{
		// Each queue answers successive calls like the generator's stub return table (the last value repeats).
		public Queue<uint> Allocations { get; } = new();
		public Queue<uint> Sines { get; } = new();
		public Queue<uint> Cosines { get; } = new();
		public Queue<uint> Records { get; } = new();
		public Queue<uint> Selections { get; } = new();
		public uint Squared { get; set; }
		public uint Created { get; set; }
		public uint Text { get; set; }
		public int Cancelled { get; set; }
		public int Decided { get; set; }
		public int Selection { get; set; }
		public int Mode { get; set; }
		public int Result { get; set; }
		public int Probe { get; set; }

		private static uint Next(Queue<uint> values) => values.Count > 1 ? values.Dequeue() : values.Peek();

		public new uint Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Next(Allocations); }
		public void ResetCameraUpAxis() => Machine.Call(0x004D45C0).Add();
		public void ResetCamera() => Machine.Call(0x0081E1F4).Add();
		public void SelectCameraMode(int mode) => Machine.Call(0x004D31F4).Arg(mode).Add();
		public float Sine(int angle)
		{
			Machine.Call(0x0082DCBC).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Next(Sines));
		}
		public float Cosine(int angle)
		{
			Machine.Call(0x0082DDD8).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Next(Cosines));
		}
		public float SquaredLength(uint vector)
		{
			Machine.Call(0x0082DEF4).Ecx(vector).Add();
			return BitConverter.UInt32BitsToSingle(Squared);
		}
		public float Normalize(Span<float> vector)
		{
			Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data<float>(vector).Add();
			return 4f;
		}
		public void SetCameraUpAxis(uint vector) => Machine.Call(0x004D45A0).Arg(vector).Add();
		public void PlaceCamera(uint position, uint direction) => Machine.Call(0x004D33C0).Arg(position).Arg(direction).Add();
		public void FillMemory(uint destination, int value, int size) => Machine.Call(0x0086B688).Arg(destination).Arg(value).Arg(size).Add();
		public uint CreateEffect(uint position, uint secondary, int sprite, int selfOwned, int flags)
		{
			Machine.Call(0x0050A664).Arg(position).Arg(secondary).Arg(sprite).Arg(selfOwned).Arg(flags)
				.Data(position, 12).Data(secondary, 12).Add();
			return Next(Records);
		}

		public int MenuSelection(uint menu) { Machine.Call(0x007365F4).Ecx(menu).Add(); return unchecked((int)Next(Selections)); }
		public void SuspendMenu(uint menu) => Machine.Call(0x0073600C).Ecx(menu).Add();
		public void ResumeMenu(uint menu) => Machine.Call(0x0073605C).Ecx(menu).Add();
		public uint CreateCaption(uint owner, uint argument) { Machine.Call(0x0073CD8C).Arg(owner).Arg(argument).Add(); return Created; }
		public uint GetMessage(int group, int id) { Machine.Call(0x00792FE8).Arg(group).Arg(id).Add(); return Text; }
		public void SetCaptionText(uint caption, uint text, uint position, float width) =>
			Machine.Call(0x0073CE70).Ecx(caption).Arg(text).Arg(position).Arg(width).Add();
		public void SetCaptionMode(uint caption, int mode) => Machine.Call(0x0073D148).Ecx(caption).Arg(mode).Add();
		public int IsCaptionCancelled(uint caption) { Machine.Call(0x0073D114).Ecx(caption).Add(); return Cancelled; }
		public int IsCaptionDecided(uint caption) { Machine.Call(0x0073CE50).Ecx(caption).Add(); return Decided; }
		public int CaptionSelection(uint caption) { Machine.Call(0x0073D134).Ecx(caption).Add(); return Selection; }
		public void ReleaseCaption(uint caption) => Machine.Call(0x0073D160).Ecx(caption).Add();
		public void SetLabelFlag(uint label, int value) => Machine.Call(0x00760ACC).Ecx(label).Arg(value).Add();
		public int BuildMode() { Machine.Call(0x006DC358).Add(); return Mode; }
		public uint CreateSaveTask(uint parent, int kind, int slot)
		{
			Machine.Call(0x00407554).Arg(parent).Arg(kind).Arg(slot).Add();
			return Created;
		}
		public int TaskResult(uint task) { Machine.Call(0x004076B0).Ecx(task).Add(); return Result; }
		public void Nothing(int value) => Machine.Call(0x0061CDB0).Arg(value).Add();
		public void StartSystemLoad() => Machine.Call(0x006C2944).Add();
		public void ReleaseHandle(uint handle) => Machine.Call(0x007127B0).Ecx(handle).Add();
		public int ProbeSave(int mode) { Machine.Call(0x006C4480).Arg(mode).Add(); return Probe; }
	}

	private static void Fill(Queue<uint> queue, LowRangeVector machine, string name)
	{
		foreach (JsonElement value in machine.Vector.GetProperty(name).EnumerateArray())
			queue.Enqueue(unchecked((uint)value.GetInt64()));
	}

	private static int Extra(LowRangeVector machine, string name) => unchecked((int)machine.Vector.GetProperty(name).GetInt64());

	[Fact]
	public void EndingStage_MatchUnicornGolden()
	{
		LowRangeVector.Replay("0040A080_family.json", 81, m =>
		{
			var host = new EndingHost(m);
			switch (m.Entry)
			{
				case 0x0040A080: EndingFadeLevel.Start(m.Ecx, m.IntArg(0), m); break;
				case 0x0040A0E8: EndingCamera.Destroy(m.Ecx, m, host); break;
				case 0x0040A0C4: EndingCamera.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040A144: Assert.Equal(m.Eax, EndingCamera.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0040A1D4:
					Fill(host.Sines, m, "sines");
					Fill(host.Cosines, m, "cosines");
					host.Squared = unchecked((uint)Extra(m, "squared"));
					EndingCamera.Step(m.Ecx, m, host); break;
				case 0x0040A3E0: EndingStage.Destroy(m.Ecx, m, host); break;
				case 0x0040A3BC: EndingStage.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040AA28:
					Fill(host.Records, m, "records");
					Assert.Equal(m.Eax, EndingEffectRing.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0040A430:
					Fill(host.Allocations, m, "allocated");
					Fill(host.Records, m, "records");
					Assert.Equal(m.Eax, EndingStage.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0040A510: EndingEffectRing.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040AB5C:
					Fill(host.Selections, m, "selections");
					host.Created = unchecked((uint)Extra(m, "created"));
					host.Text = unchecked((uint)Extra(m, "text"));
					EndingSavePrompt.PollChoice(m.Ecx, m, host); break;
				case 0x0040ABF4:
					host.Cancelled = Extra(m, "cancelled");
					host.Decided = Extra(m, "decided");
					host.Selection = Extra(m, "selection");
					host.Mode = Extra(m, "mode");
					host.Created = unchecked((uint)Extra(m, "created"));
					EndingSavePrompt.PollConfirmation(m.Ecx, m, host); break;
				case 0x0040AD4C:
					host.Result = Extra(m, "result");
					host.Mode = Extra(m, "mode");
					EndingSavePrompt.WaitSaveTask(m.Ecx, m, host); break;
				case 0x0040ADA8: EndingSavePrompt.StartLoad(m.Ecx, m, host); break;
				case 0x0040ADCC: EndingSavePrompt.WaitLoad(m.Ecx, m); break;
				case 0x0040ADE0: EndingSavePrompt.Advance(m.Ecx, m); break;
				case 0x0040ADE8: EndingSavePrompt.Finish(m.Ecx, m, host); break;
				case 0x0040AE0C:
					host.Mode = Extra(m, "mode");
					host.Probe = Extra(m, "probe");
					Assert.Equal(m.Eax, EndingSavePrompt.CanSave(host) ? 1u : 0u); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
