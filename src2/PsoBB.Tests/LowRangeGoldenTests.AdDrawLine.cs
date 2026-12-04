using System;
using System.Collections.Generic;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Save;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class AdDrawLineHost(LowRangeVector machine)
		: RecordingObjectHost(machine), INativeObjectHost, ISaveCheckPromptMessagesHost, IAdDrawLineHost, IModelPreviewHost
	{
		public Queue<uint> Allocations { get; } = new();
		public uint Text { get; set; }
		public uint NewBlock { get; set; }
		public uint ArchiveData { get; set; }
		public int Deferred { get; set; }
		public int SceneMode { get; set; }
		public uint PlayerRecord { get; set; }
		public uint Model { get; set; }

		uint INativeObjectHost.Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Allocations.Dequeue(); }
		public uint GetMessage(int group, int id) { Machine.Call(0x00792FE8).Arg(group).Arg(id).Add(); return Text; }
		public void DrawText(float x, float y, uint text) => Machine.Call(0x007AB534).Arg(x).Arg(y).Arg(text).Add();
		public void RegisterTexturesA3B1CC() => Machine.Call(0x0041560C).Add();
		public void RegisterTexturesA3B1D4() => Machine.Call(0x00415A28).Add();
		public void AdvanceSpinner() => Machine.Call(0x007BC4E8).Add();
		public void DrawSpinner() => Machine.Call(0x007BC508).Add();
		public void DeleteVirtual(uint function, uint instance, int flags) => Machine.Call(function).Ecx(instance).Arg(flags).Add();
		public uint GetArchiveData(uint function, uint archive) { Machine.Call(function).Ecx(archive).Add(); return ArchiveData; }
		public uint NewMemory(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return NewBlock; }
		public void LoadArchive(uint archive, uint name, int size) =>
			Machine.Call(0x005D7150).Ecx(archive).Arg(name).Arg(size).Data(name, 0x14).Add();
		public void RunTasks(uint task) => Machine.Call(0x00817574).Ecx(task).Add();
		public void RenderTasks(uint task) => Machine.Call(0x00818F50).Ecx(task).Add();
		public int DeferRender(uint instance) { Machine.Call(0x008173D0).Ecx(instance).Add(); return Deferred; }
		public int GetSceneMode() { Machine.Call(0x007A61A4).Add(); return SceneMode; }
		public void UseScreenView() => Machine.Call(0x007A93D8).Add();
		public void RestoreView() => Machine.Call(0x007A9318).Add();
		public void ApplyBaseRenderStates() => Machine.Call(0x007A9044).Add();
		public void DrawStrip(uint vertices, int count, int mode) =>
			Machine.Call(0x0082B1A0).Arg(vertices).Arg(count).Arg(mode).Data(vertices, 0x40).Add();
		public uint GetPlayerRecord(int which) { Machine.Call(0x006C1BCC).Arg(which).Add(); return PlayerRecord; }
		public uint CreatePreviewModel(uint record) { Machine.Call(0x006ABEFC).Arg(record).Add(); return Model; }
		public void SetPosition(uint model, uint vector) => Machine.Call(0x006AC1A4).Ecx(model).Arg(vector).Data(vector, 12).Add();
		public void SetPosition(uint model, ReadOnlySpan<float> vector) =>
			Machine.Call(0x006AC1A4).Ecx(model).Arg(LowRangeCall.Stack).Data(vector).Add();
		public void ApplyPreviewMotion(uint model, int index) => Machine.Call(0x006AC1BC).Ecx(model).Arg(index).Add();
		public void ResetItem(Span<byte> item) => Machine.Call(0x005D6A3C).Ecx(LowRangeCall.Stack).Add();
		public void SwitchCameraMode(int index) => Machine.Call(0x004D31F4).Arg(index).Add();
		public void ApplyCameraRequest(ReadOnlySpan<uint> request) =>
			Machine.Call(0x004D3374).Arg(LowRangeCall.Stack).Data(request.Slice(5, 1)).Data(request.Slice(7, 6)).Add();
		public void SetLight(int index, uint direction, ReadOnlySpan<float> color) =>
			Machine.Call(0x00794418).Arg(index).Arg(direction).Arg(LowRangeCall.Stack).Data(direction, 12).Data(color).Add();
	}

	[Fact]
	public void AdDrawLine_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("004080AC_family.json", 130, m =>
		{
			var host = new AdDrawLineHost(m);
			uint Extra(string name) => m.Vector.GetProperty(name).GetUInt32();
			if (m.Vector.TryGetProperty("allocations", out JsonElement allocations))
				foreach (JsonElement allocation in allocations.EnumerateArray())
					host.Allocations.Enqueue(allocation.GetUInt32());
			switch (m.Entry)
			{
				case 0x004080AC:
					host.Text = Extra("text");
					SaveCheckPromptMessages.DrawMessage(m.Ecx, m, host); break;
				case 0x00408200: SaveCheckPromptMessages.Open(m.Arg(0), m); break;
				case 0x0040821C: Assert.Equal(m.Eax, SaveCheckPromptMessages.ReadChoice(m)); break;
				case 0x00408224: SaveCheckPromptMessages.ResetScales(m); break;
				case 0x00408244: SaveCheckPromptMessages.Reset(m, host); break;
				case 0x0040835C: SaveCheckPromptMessages.StepSpinner(host); break;
				case 0x00408280: AdDrawLineTask.DestroyGroup(m.Ecx, m, host); break;
				case 0x0040825C: AdDrawLineTask.DeleteGroup(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040830C: AdDrawLineTask.DestroySegment(m.Ecx, m, host); break;
				case 0x004082E8: AdDrawLineTask.DeleteSegment(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040840C:
					Assert.Equal(m.Eax, AdDrawLineTask.ConstructSegment(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x00408368: Assert.Equal(m.Eax, AdDrawLineTask.CreateSegment(m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x004086AC:
					Assert.Equal(m.Eax, AdDrawLineTask.ConstructGroup(m.Ecx, m.Arg(0), m.Arg(1), BitConverter.UInt32BitsToSingle(m.Arg(2)), m, host));
					break;
				case 0x004088B8:
					Assert.Equal(m.Eax, AdDrawLineTask.CreateGroup(m.Arg(0), m.IntArg(1), BitConverter.UInt32BitsToSingle(m.Arg(2)), m, host));
					break;
				case 0x00408960: AdDrawLineTask.ReleaseArchive(m, host); break;
				case 0x00408980: AdDrawLineTask.StepGroup(m.Ecx, m, host); break;
				case 0x004089A0:
					host.Deferred = m.Vector.GetProperty("deferred").GetInt32();
					host.SceneMode = m.Vector.GetProperty("scene").GetInt32();
					AdDrawLineTask.DrawGroup(m.Ecx, m, host); break;
				case 0x004089F8: AdDrawLineTask.StepSegment(m.Ecx, m, host); break;
				case 0x00408C04: AdDrawLineTask.DrawSegment(m.Ecx, host); break;
				case 0x00408C20:
					host.NewBlock = Extra("allocated");
					host.ArchiveData = Extra("data");
					Assert.Equal(m.Eax, AdDrawLineTask.LoadArchive(m, host)); break;
				case 0x00408CD8: ModelPreviewTask.Destroy(m.Ecx, m, host); break;
				case 0x00408CB4: ModelPreviewTask.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00408D28:
					host.PlayerRecord = Extra("player");
					host.Model = Extra("model");
					Assert.Equal(m.Eax, ModelPreviewTask.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00408DC4: ModelPreviewTask.Step(m, host); break;
				case 0x00408DD8: ModelPreviewTask.PlaceCamera(host); break;
				case 0x00408E28: ModelPreviewTask.SetSelectionLight(m, host); break;
				case 0x00408EF8: Assert.Equal(m.Eax, (uint)ModelPreviewTask.ModelVariant(Extra("model"), m)); break;
				case 0x00408F21: ModelPreviewTask.PlaceModel((int)Extra("variant"), (sbyte)m.Edx, m, host); break;
				case 0x00408EB0: ModelPreviewTask.Select((sbyte)m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
