using System;
using System.Buffers.Binary;
using System.Linq;
using PsoBB.Core;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class StartGameHost(LowRangeVector machine)
		: RecordingObjectHost(machine), IStartGameModeHost, ICharacterSelectRowsHost, IDeletingDestructorHost
	{
		/// <summary>The text pointer the generator's 0x792FE8 stub returns.</summary>
		private const uint Text = 0x40280000;

		/// <summary>The label the generator's 0x735708 stub returns.</summary>
		private const uint Label = 0x40250000;

		private int _info;
		private int _text;

		public int Build { get; set; }
		public uint Check { get; set; }
		public int Ready { get; set; }
		public uint[] Infos { get; set; } = [];
		public uint[] Texts { get; set; } = [];

		public void RunModeEntry(uint handler, uint instance) => Machine.Call(handler).Ecx(instance).Add();
		public int BuildMode() { Machine.Call(0x006DC358).Add(); return Build; }
		public void ReleaseWindowChildren(uint instance) => Machine.Call(0x00404A34).Ecx(instance).Add();
		public uint GetText(int list, int index) { Machine.Call(0x00792FE8).Arg(list).Arg(index).Add(); return Text; }
		public void CopyWideString(uint destination, uint source) =>
			Machine.Call(0x00857FED).Arg(destination).Arg(source).Data(source, 0x20).Add();
		public void ReadSettingBytes(uint name, Span<byte> value)
		{
			Machine.Call(0x0082D3C0).Arg(name).Arg(LowRangeCall.Stack).Data(name, 16).Add();
			BinaryPrimitives.WriteUInt32LittleEndian(value, Check);
		}
		public void WriteSettingString(uint name, uint value) =>
			Machine.Call(0x0082D564).Arg(name).Arg(value).Data(name, 16).Data(value, 0x30).Add();
		public void WriteSettingBytes(uint name, ReadOnlySpan<byte> value) =>
			Machine.Call(0x0082D628).Arg(name).Arg(LowRangeCall.Stack).Arg(value.Length).Data(name, 16).Data(value).Add();
		public void InitializeCipher(Span<byte> cipher, uint key, int length) =>
			Machine.Call(0x00763FD0).Ecx(LowRangeCall.Stack).Arg(key).Arg(length).Data(key, 0x30).Add();
		public void EncryptBlocks(Span<byte> cipher, Span<byte> data) =>
			Machine.Call(0x00763D08).Ecx(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(data.Length).Data((ReadOnlySpan<byte>)data).Add();

		public void ReleaseHandle(uint handle) => Machine.Call(0x007127B0).Ecx(handle).Add();
		public void ResetMenu(uint menu) => Machine.Call(0x0040F6E8).Ecx(menu).Add();
		public void ResetRowList(uint list) => Machine.Call(0x00414B68).Ecx(list).Add();
		public int MenuProgressReached(uint menu, int index) { Machine.Call(0x0040FBFC).Ecx(menu).Arg(index).Add(); return Ready; }
		public uint GetSlotInfo(int slot) { Machine.Call(0x006C44D0).Arg(slot).Add(); return Infos[Math.Min(_info++, Infos.Length - 1)]; }
		public uint WidenText(uint text) { Machine.Call(0x007087DC).Arg(text).Add(); return Texts[Math.Min(_text++, Texts.Length - 1)]; }
		public void AddRow(uint list, uint record) => Machine.Call(0x00414A24).Ecx(list).Arg(record).Data(record, 0x14).Add();
		public uint CreateLabel(ReadOnlySpan<float> position, int lines)
		{
			Machine.Call(0x00735708).Arg(LowRangeCall.Stack).Arg(lines).Data(position).Add();
			return Label;
		}
		public void SetLabelText(uint label, uint text, int flags, int extra) =>
			Machine.Call(0x00735C90).Ecx(label).Arg(text).Arg(flags).Arg(extra).Add();
		public void SetLabelWidth(uint label, float width) => Machine.Call(0x00736390).Ecx(label).Arg(width).Add();

		public void DestroyResource(uint instance) => Machine.Call(0x005B8424).Ecx(instance).Add();
		public void DestroyWindowChild(uint instance) => Machine.Call(0x004EBBAC).Ecx(instance).Add();
		public void DestroyWindow(uint instance) => Machine.Call(0x00406714).Ecx(instance).Add();
		public void FreeHeap(uint pointer) => Machine.Call(0x00857E98).Arg(pointer).Add();
	}

	[Fact]
	public void StartGameModesAndCharacterRows_MatchUnicornGolden()
	{
		LowRangeVector.Replay("00404040_family.json", 68, m =>
		{
			var host = new StartGameHost(m);
			switch (m.Entry)
			{
				case 0x004045DC:
					host.Check = m.Vector.GetProperty("check").GetUInt32();
					host.Build = m.Vector.GetProperty("build").GetInt32();
					StartGameModeEntries.SaveAccount(m, host); break;
				case 0x00404AA8: StartGameModeEntries.StoreLayoutFloats(m); break;
				case 0x00405734: StartGameModeEntries.EnterMode5(m.Ecx, m, host); break;
				case 0x00405760: StartGameModeEntries.EnterReleaseMode(m.Ecx, host); break;
				case 0x004057F4:
					host.Build = m.Vector.GetProperty("build").GetInt32();
					StartGameModeEntries.Reset(m.Ecx, m, host); break;
				case 0x0040589C: StartGameModeEntries.ShowMessage13(m.Ecx, m, host); break;
				case 0x0040590C: StartGameModeEntries.ShowMessage12(m.Ecx, m, host); break;
				case 0x00405BD4: CharacterSelectRows.ResetRows(m.Ecx, m, host); break;
				case 0x00405F64:
					host.Ready = m.Vector.GetProperty("ready").GetInt32();
					host.Infos = m.Vector.GetProperty("infos").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
					host.Texts = m.Vector.GetProperty("texts").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
					CharacterSelectRows.FillRows(m.Ecx, m, host); break;
				case 0x004062F8:
					host.Ready = m.Vector.GetProperty("ready").GetInt32();
					Assert.Equal(m.Eax, unchecked((uint)CharacterSelectRows.IsMenuReady(m.Ecx, m.IntArg(0), m, host))); break;
				case 0x00406354: CharacterSelectRows.ResetScales(m); break;
				case 0x00406374:
					Assert.Equal(m.Eax, CharacterSelectRows.CreateCaption(m.Ecx, m.IntArg(0), m.IntArg(1), m, host)); break;
				case 0x00406624: CharacterSelectRows.AddHighlight(m.Ecx, m.Arg(0), m); break;
				case 0x00406684: CharacterSelectRows.ClearHighlights(m.Ecx, m); break;
				case 0x004066A8: DeletingDestructors.DeleteResource(m.Ecx, m.IntArg(0), host); break;
				case 0x004066CC: DeletingDestructors.DeleteWindowChild(m.Ecx, m.IntArg(0), host); break;
				case 0x004066F0: DeletingDestructors.DeleteWindow(m.Ecx, m.IntArg(0), host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void CharacterSelectCaption_RejectsAnUnsetPosition()
	{
		LowRangeVector machine = LowRangeVector.Load("00404040_family.json").First(v => v.Entry == 0x00406374);
		Assert.Throws<NotSupportedException>(() => CharacterSelectRows.CreateCaption(machine.Ecx, 1, 0, machine, new StartGameHost(machine)));
	}
}
