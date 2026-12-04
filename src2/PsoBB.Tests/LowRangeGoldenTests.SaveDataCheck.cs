using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Save;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class SaveDataCheckHost(LowRangeVector machine) : RecordingObjectHost(machine), ISaveDataCheckHost, ISaveCheckPromptHost
	{
		private int _pressedIndex;

		private int Extra(string name, int fallback) =>
			Machine.Vector.TryGetProperty(name, out JsonElement value) ? unchecked((int)(uint)value.GetInt64()) : fallback;

		public void EmptyHook() => Machine.Call(0x0061CDB0).Add();
		public void RunStateHandler(uint handler, uint instance) => Machine.Call(handler).Add();
		public int BuildMode(int argument) { Machine.Call(0x006DC358).Arg(argument).Add(); return Extra("mode", 0); }
		public int IsHandleSupported(int handle) { Machine.Call(0x0082C204).Arg(handle).Add(); return Extra("supported", 1); }
		public int IsDeviceReady() { Machine.Call(0x007083D4).Add(); return Extra("ready", 1); }
		public int ValidateHandle(int handle) { Machine.Call(0x0082C1E0).Arg(handle).Add(); return Extra("validate", 0); }
		public uint CharacterFileName() { Machine.Call(0x006C44AC).Add(); return 0x009CEAC8; }
		public uint GuildCardFileName() { Machine.Call(0x006C44B4).Add(); return 0x009CEB64; }
		public uint ScreenFileName() { Machine.Call(0x00782DB4).Add(); return 0x009F9838; }
		public int CheckFileExists(int handle, uint name) { Machine.Call(0x0082C198).Arg(handle).Arg(name).Add(); return Extra("exists", 0); }
		public int ClearStatus(int handle, uint name) { Machine.Call(0x0082C21C).Arg(handle).Arg(name).Add(); return Extra("clear", 0); }
		public int Status(int handle) { Machine.Call(0x0082C3A8).Arg(handle).Add(); return Extra("status", 0); }
		public int BeginGuildTime(int language) { Machine.Call(0x006C2914).Arg(language).Add(); return Extra("guild", 0); }
		public int ApplyScreenSettings() { Machine.Call(0x00782F84).Add(); return Extra("screen", 0); }
		public void ClearGuildCardBuffer() => Machine.Call(0x006C78A0).Add();
		public int StartCharacterLoad() { Machine.Call(0x006C3E24).Add(); return Extra("start", 7); }

		public void ReleaseTexturesA3B1D4() => Machine.Call(0x00415700).Add();
		public void ReleaseTexturesA3B1CC() => Machine.Call(0x00415138).Add();
		public uint ActiveController() { Machine.Call(0x00694C6C).Add(); return (uint)Extra("controller", 1); }
		public int IsPadPressed(uint pad, uint mask)
		{
			Machine.Call(0x007C1160).Ecx(pad).Arg(mask).Add();
			uint[] pressed = Machine.Vector.TryGetProperty("pressed", out JsonElement list)
				? list.EnumerateArray().Select(p => p.GetUInt32()).ToArray()
				: [];
			uint value = pressed.Length == 0 ? 0 : pressed[Math.Min(_pressedIndex, pressed.Length - 1)];
			_pressedIndex++;
			return (int)value;
		}
		public void StoreSceneRequest(uint manager, int first, int second, int third, int fourth) =>
			Machine.Call(0x007A630C).Ecx(manager).Arg(first).Arg(second).Arg(third).Arg(fourth).Add();
		public void SetFlagA978AC() => Machine.Call(0x0070873C).Add();
	}

	[Fact]
	public void SaveDataCheck_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("004074D4_family.json", 199, m =>
		{
			var host = new SaveDataCheckHost(m);
			if (m.Vector.TryGetProperty("allocated", out JsonElement allocated))
				host.Allocated = allocated.GetUInt32();
			switch (m.Entry)
			{
				case 0x004074D4: SaveDataCheckTask.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x004074F8: SaveDataCheckTask.Destroy(m.Ecx, m, host); break;
				case 0x00407554: Assert.Equal(m.Eax, SaveDataCheckTask.Create(m.Arg(0), m.IntArg(1), m.IntArg(2), m, host)); break;
				case 0x00407620: Assert.Equal(m.Eax, SaveDataCheckTask.Construct(m.Ecx, m.Arg(0), m.IntArg(1), m.IntArg(2), m, host)); break;
				case 0x004076B0: Assert.Equal(m.Eax, SaveDataCheckTask.GetResult(m.Ecx, m)); break;
				case 0x004076B4: SaveDataCheckTask.Step(m.Ecx, m, host); break;
				case 0x004076C8: SaveDataCheckTask.CheckHandle(m.Ecx, m, host); break;
				case 0x00407734: Assert.Equal(m.Eax, (uint)SaveDataCheckTask.IsReleaseBuild(host)); break;
				case 0x00407748: SaveDataCheckTask.Fail(m.Ecx, m, host); break;
				case 0x0040776C: SaveDataCheckTask.CheckCharacterFile(m.Ecx, m, host); break;
				case 0x004077E0: SaveDataCheckTask.WaitAfterCharacterFile(m.Ecx, m, host); break;
				case 0x0040780C: SaveDataCheckTask.CheckGuildCardFile(m.Ecx, m, host); break;
				case 0x00407880: SaveDataCheckTask.WaitAfterGuildCardFile(m.Ecx, m, host); break;
				case 0x004078AC: SaveDataCheckTask.CheckScreenFile(m.Ecx, m, host); break;
				case 0x00407920: SaveDataCheckTask.WaitAfterScreenFile(m.Ecx, m, host); break;
				case 0x0040794C: SaveDataCheckTask.WaitForCharacterLoad(m.Ecx, m, host); break;
				case 0x00407994: SaveDataCheckTask.StampGuildTime(m.Ecx, m, host); break;
				case 0x004079D0: SaveDataCheckTask.WaitForGuildCardLoad(m.Ecx, m, host); break;
				case 0x00407A18: SaveDataCheckTask.ApplyScreenSettings(m.Ecx, m, host); break;
				case 0x00407A54: SaveDataCheckTask.CheckReadyForScreen(m.Ecx, m, host); break;
				case 0x00407A74: SaveDataCheckTask.StartGuildCardLoad(m.Ecx, m, host); break;
				case 0x00407AA4: SaveDataCheckTask.StartCharacterLoad(m.Ecx, m, host); break;
				case 0x00407AC4: SaveDataCheckTask.Restart(m.Ecx, m, host); break;
				case 0x00407AE0: SaveCheckPrompt.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00407B04: SaveCheckPrompt.Destroy(m.Ecx, m, host); break;
				case 0x00407B5C: SaveCheckPrompt.ReleaseTextures(m, host); break;
				case 0x00407B74: Assert.Equal(m.Eax, SaveCheckPrompt.Create(m, host)); break;
				case 0x00407BF0: Assert.Equal(m.Eax, SaveCheckPrompt.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00407C6C: SaveCheckPrompt.Step(m.Ecx, m, host); break;
				case 0x00407F08: Assert.Equal(m.Eax, (uint)SaveCheckPrompt.IsConfirmPressed(m.Ecx, m, host)); break;
				case 0x00407F3C: Assert.Equal(m.Eax, (uint)SaveCheckPrompt.IsCancelPressed(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
