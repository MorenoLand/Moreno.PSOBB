using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class EndingCreditsSceneTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IEndingCreditsSceneHost, INativeObjectHost
	{
		private readonly Dictionary<uint, int> _used = [];

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Ret(0x005CABA4);
		}

		public uint AllocateRaw(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Ret(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint kind, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void ConstructFieldEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Ret(0x00807AC0);
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8610);
		}

		public uint GetArchiveTextureList(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8638);
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Ret(0x0068D5A8);
		}

		public void CopyWideString(uint destination, uint source, uint count) =>
			Machine.Call(0x00857DEC).Arg(destination).Arg(source).Arg(count).Data(source, 0x20).Add();

		public void LeaveMode() => Machine.Call(0x004D3250).Add();
		public void StartBackgroundMusic(uint name) => Machine.Call(0x00814AFC).Arg(name).Add();
		public void ResetScrollToStart() => Machine.Call(0x0067C5B0).Add();

		public int GetActiveChallengeStage()
		{
			Machine.Call(0x004DA1AC).Add();
			return unchecked((int)Ret(0x004DA1AC));
		}

		public int GetChallengeStageCount(int episode)
		{
			Machine.Call(0x004DA158).Arg(episode).Add();
			return unchecked((int)Ret(0x004DA158));
		}

		public int GetChallengeEstimatedSeconds()
		{
			Machine.Call(0x004DA4E8).Add();
			return unchecked((int)Ret(0x004DA4E8));
		}

		public int GetChallengeRankPoints()
		{
			Machine.Call(0x004DA6A0).Add();
			return unchecked((int)Ret(0x004DA6A0));
		}

		public void ConstructChallengeResult(uint instance, uint name, int seconds, int rankPoints) =>
			Machine.Call(0x00713220).Ecx(instance).Arg(name).Arg(seconds).Arg(rankPoints).Add();

		public uint IsPadButtonPressed(uint pad, uint mask)
		{
			Machine.Call(0x007C1100).Ecx(pad).Arg(mask).Add();
			return Ret(0x007C1100);
		}

		public void SendMessage(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();

		public float GetAbsoluteValue(uint value)
		{
			Machine.Call(0x0082E900).Arg(value).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x0082E900));
		}

		public int GetAngleDistance(uint from, uint to)
		{
			Machine.Call(0x007A9018).Arg(from).Arg(to).Add();
			return unchecked((int)Ret(0x007A9018));
		}
	}

	[Fact]
	public void EndingCreditsScene_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067ABF8_ending_credits_scene.json", 75, m =>
		{
			var host = new EndingCreditsSceneTestHost(m);
			switch (m.Entry)
			{
				case 0x0067ABF8: Assert.Equal(m.Eax, EndingCreditsScene.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0067AEB8: EndingCreditsScene.LoadChallengeResult(m.Ecx, m, host); break;
				case 0x0067AF8C: EndingCreditsScene.InitializeScrollTuning(m); break;
				case 0x0067AFCC: EndingCreditsScene.CreateArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void EndingCreditsPanels_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067B068_ending_credits_panels.json", 284, m =>
		{
			var host = new EndingCreditsSceneTestHost(m);
			switch (m.Entry)
			{
				case 0x0067B068: EndingCreditsPanels.DeletingDestroyGroup(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067B08C: EndingCreditsPanels.DestroyGroup(m.Ecx, m, host); break;
				case 0x0067B0DC: EndingCreditsPanels.DeletingDestroyPanel(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067B100: EndingCreditsPanels.DestroyPanel(m.Ecx, m, host); break;
				case 0x0067B150: EndingCreditsPanels.Update(m.Ecx, m, host); break;
				case 0x0067B340: EndingCreditsPanels.StepScrollValues(m, host); break;
				case 0x0067B544: Assert.Equal(m.Eax, EndingCreditsPanels.CreatePanelGroup(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
