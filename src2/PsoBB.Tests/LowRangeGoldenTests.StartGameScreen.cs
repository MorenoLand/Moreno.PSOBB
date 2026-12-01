using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Gui;
using PsoBB.Save;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class StartGameScreenHost(LowRangeVector machine)
		: RecordingObjectHost(machine), IMessageCaptionHost, IParkedTaskHost, IStartGameScreenHost, ISystemSaveCheckHost
	{
		private int _messages;
		public uint Created { get; set; }
		public uint NextStep { get; set; }
		public Queue<int> Lengths { get; } = new();
		public int Check { get; set; }
		public int Length { get; set; }
		public int Mismatch { get; set; }

		// The generator's message stub returns 0x41500000 + 0x10 * call for successive calls.
		public uint GetMessage(int group, int id)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(id).Add();
			return 0x41500000u + 0x10u * (uint)_messages++;
		}

		public uint CreateCaption(uint owner, uint argument) { Machine.Call(0x0073CD8C).Arg(owner).Arg(argument).Add(); return Created; }
		public void SetCaptionText(uint caption, uint text, uint value, float width) =>
			Machine.Call(0x0073CE70).Ecx(caption).Arg(text).Arg(value).Arg(width).Add();
		public void SetCaptionMode(uint caption, int mode) => Machine.Call(0x0073D148).Ecx(caption).Arg(mode).Add();
		public void RefreshCaption(uint caption) => Machine.Call(0x0073D230).Ecx(caption).Add();
		public void FillMemory(uint destination, int value, int size) => Machine.Call(0x0086B688).Arg(destination).Arg(value).Arg(size).Add();
		public void FormatText(uint destination, uint format) => Machine.Call(0x00857E29).Arg(destination).Arg(format).Add();
		public void PlaySound(int soundId, uint position, int offset, int flags) =>
			Machine.Call(0x00814298).Arg(soundId).Arg(position).Arg(offset).Arg(flags).Add();

		public void RunStep(uint handler, uint instance)
		{
			Machine.Call(handler).Ecx(instance).Add();
			Machine.WriteUInt32(instance + 0x1C, NextStep);
		}

		public void DestroyNetworkObject(uint instance) => Machine.Call(0x0070C22C).Ecx(instance).Add();
		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
		public void DeleteVirtual(uint function, uint instance, int flags) => Machine.Call(function).Ecx(instance).Arg(flags).Add();
		public void ReleaseHandle(uint handle) => Machine.Call(0x007127B0).Ecx(handle).Add();
		public void LoadPatchTextures() => Machine.Call(0x0070D510).Add();
		public void ReleasePatchTextures() => Machine.Call(0x0070CC5C).Add();
		public void SelectInitialMode(uint instance) => Machine.Call(0x004057F4).Ecx(instance).Add();
		public void ConvertText(byte[] destination, uint source, int count) =>
			Machine.Call(0x00857F98).Arg(LowRangeCall.Stack).Arg(source).Arg(count).Data(source, 16).Add();
		public void SetStatusTextFromBuffer(uint widget, byte[] text) => Machine.Call(0x0070D230).Ecx(widget).Arg(LowRangeCall.Stack).Add();
		public void SetStatusText(uint widget, uint text) => Machine.Call(0x0070D230).Ecx(widget).Arg(text).Data(text, 4).Add();
		public void SetStatusField224(uint widget, uint value) => Machine.Call(0x0070D248).Ecx(widget).Arg(value).Add();
		public void SetStatusField228(uint widget, uint value) => Machine.Call(0x0070D258).Ecx(widget).Arg(value).Add();
		public void SetStatusField22C(uint widget, float value) => Machine.Call(0x0070D268).Ecx(widget).Arg(value).Add();
		public void SetStatusField230(uint widget, uint value) => Machine.Call(0x0070D278).Ecx(widget).Arg(value).Add();
		public void SetStatusField234(uint widget, uint value) => Machine.Call(0x0070D288).Ecx(widget).Arg(value).Add();
		public void SetStatusField238(uint widget, uint value) => Machine.Call(0x0070D298).Ecx(widget).Arg(value).Add();
		public void SetStatusField23C(uint widget, uint value) => Machine.Call(0x0070D2A8).Ecx(widget).Arg(value).Add();
		public void SetStatusField240(uint widget, float value) => Machine.Call(0x0070D2B8).Ecx(widget).Arg(value).Add();
		public uint CreateTextWindow(uint position, uint size)
		{
			Machine.Call(0x0073A888).Arg(position).Arg(size).Data(position, 8).Data(size, 8).Add();
			return Created;
		}
		public void CopyText(uint destination, uint source) => Machine.Call(0x00857FED).Arg(destination).Arg(source).Add();
		public void FormatText(byte[] buffer, int offset, uint format, uint argument) =>
			Machine.Call(0x00857E29).Arg(LowRangeCall.StackAt(offset)).Arg(format).Arg(argument).Add();
		public int TextLength(byte[] buffer, int offset)
		{
			Machine.Call(0x00858009).Arg(LowRangeCall.StackAt(offset)).Add();
			return Lengths.Count > 1 ? Lengths.Dequeue() : Lengths.Peek();
		}
		public void SetWindowText(uint window, byte[] text, int mode) => Machine.Call(0x0073AE38).Ecx(window).Arg(LowRangeCall.Stack).Arg(mode).Add();
		public void RefreshWindowLines(uint window) => Machine.Call(0x0073B0F0).Ecx(window).Add();
		public void ReleaseWindowChildren(uint instance) => Machine.Call(0x00404A34).Ecx(instance).Add();
		public void OpenMessageBox(uint instance, uint text, int selection, uint optionA, uint optionB) =>
			Machine.Call(0x00402F0C).Ecx(instance).Arg(text).Arg(selection).Arg(optionA).Arg(optionB).Add();
		public void UseScreenView() => Machine.Call(0x007A93D8).Add();
		public void RestoreView() => Machine.Call(0x007A9318).Add();
		public void DrawText(float x, float y, uint text, int color, float depth, int fifth, int sixth) =>
			Machine.Call(0x007AB554).Arg(x).Arg(y).Arg(text).Arg(color).Arg(depth).Arg(fifth).Arg(sixth).Add();

		public uint GetSystemSaveName() { Machine.Call(0x006C44BC).Add(); return 0x009A3000; }
		public int CheckFile(uint handle, uint name) { Machine.Call(0x0082C198).Arg(handle).Arg(name).Add(); return Check; }
		public int FileLength(uint handle, uint name) { Machine.Call(0x0082C16C).Arg(handle).Arg(name).Add(); return Length; }
		public int ChecksumDiffers() { Machine.Call(0x006C3F0C).Add(); return Mismatch; }
	}

	private static int VectorInt(LowRangeVector m, string name) => m.Vector.GetProperty(name).GetInt32();

	[Fact]
	public void StartGameScreen_MatchUnicornGolden()
	{
		LowRangeVector.Replay("0040287C_family.json", 71, m =>
		{
			var host = new StartGameScreenHost(m);
			if (m.Vector.TryGetProperty("created", out JsonElement created))
				host.Created = created.GetUInt32();
			if (m.Vector.TryGetProperty("lengths", out JsonElement lengths))
				foreach (int length in lengths.EnumerateArray().Select(l => l.GetInt32()))
					host.Lengths.Enqueue(length);
			switch (m.Entry)
			{
				case 0x0040287C: Assert.Equal(m.Eax, MessageCaptions.CreateMessage0Caption(m.Ecx, m.Arg(0), m.Arg(1), host)); break;
				case 0x004028BC: Assert.Equal(m.Eax, MessageCaptions.CreateMessage1Caption(m.Ecx, m.Arg(0), m.Arg(1), host)); break;
				case 0x00402918: Assert.Equal(m.Eax, MessageCaptions.CreateMessage2Caption(m.Ecx, m.Arg(0), m.Arg(1), host)); break;
				case 0x00402954: Assert.Equal(m.Eax, MessageCaptions.CreateMessage3Caption(m.Ecx, m.Arg(0), m.Arg(1), host)); break;
				case 0x004029A8:
					host.Allocated = m.Vector.GetProperty("allocated").GetUInt32();
					Assert.Equal(m.Eax, ParkedTask.Create(m.Arg(0), m, host)); break;
				case 0x00402A38: Assert.Equal(m.Eax, ParkedTask.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00402A6C:
					host.NextStep = m.Vector.GetProperty("nextState").GetUInt32();
					Assert.Equal(m.Eax, ParkedTask.Step(m.Ecx, m, host)); break;
				case 0x00402A98: StartGameScreenNative.DeleteNetworkObject(m.Ecx, m.IntArg(0), host); break;
				case 0x00402ABC: StartGameScreenNative.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00402AE0: StartGameScreenNative.Destroy(m.Ecx, m, host); break;
				case 0x00402BD4: StartGameScreenNative.ShowServerName(m.Ecx, m.Arg(0), m, host); break;
				case 0x00402C3C: StartGameScreenNative.ShowProgress(m.Ecx, m.Arg(0), m, host); break;
				case 0x00402CDC: StartGameScreenNative.ClearStatusText(m.Ecx, m, host); break;
				case 0x00402D04: StartGameScreenNative.ShowResultFields(m.Ecx, m.Arg(0), m, host); break;
				case 0x00402D48: StartGameScreenNative.ShowResult(m.Ecx, m.Arg(0), m, host); break;
				case 0x00402ED8: StartGameScreenNative.OpenNotice(m.Ecx, m.Arg(0), host); break;
				case 0x00403018: Assert.Equal(m.Eax, StartGameScreenNative.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x004030F0: StartGameScreenNative.Draw(m.Ecx, m, host); break;
				case 0x0040312C:
					host.Check = VectorInt(m, "check");
					host.Length = VectorInt(m, "length");
					host.Mismatch = VectorInt(m, "mismatch");
					Assert.Equal(m.Eax, (uint)SystemSaveChecks.CheckSystemSave(host)); break;
				case 0x00403178:
					host.Check = VectorInt(m, "check");
					Assert.Equal(m.Eax, (uint)SystemSaveChecks.SystemSaveExists(host)); break;
				case 0x00403194:
					StartGameScreenNative.OpenQuestion(m.Ecx, m.IntArg(0), m.IntArg(1), m.IntArg(2), m.IntArg(3), host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
