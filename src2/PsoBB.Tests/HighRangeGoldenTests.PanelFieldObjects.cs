using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PanelObjectHost(LowRangeVector machine) : RecordingObjectHost(machine), IPanelObjectHost
	{
		private readonly Dictionary<string, int> _next = [];

		public uint Next(string name)
		{
			if (!Machine.Vector.TryGetProperty(name, out JsonElement element))
				return 0;
			uint[] values = element.ValueKind == JsonValueKind.Array ? element.EnumerateArray().Select(e => e.GetUInt32()).ToArray() : [element.GetUInt32()];
			if (values.Length == 0)
				return 0;
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public void DestroyFieldBase(uint instance) => Machine.Call(0x006296C8).Ecx(instance).Add();
		public void ConstructFieldBase(uint instance, uint parent) => Machine.Call(0x0062998C).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnFlags(uint instance) => Machine.Call(0x0062974C).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00629950:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Next("check");
				case 0x0062BB1C:
					Machine.Call(function).Ecx(instance).Add();
					return Next("trigger");
				case 0x0061CDB0:
				case 0x00629784:
				case 0x00629824:
				case 0x0062AC98:
				case 0x0062ACCC:
				case 0x0062AD68:
				case 0x0062BC38:
				case 0x0062BC04:
				case 0x0062BB60:
				case 0x0062BB7C:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void StepFrame(uint instance) => Machine.Call(0x0061347C).Ecx(instance).Add();

		public int IsLocalPlayerInRange(uint instance)
		{
			Machine.Call(0x00629CC8).Ecx(instance).Add();
			return (int)Next("answer");
		}

		public int IsAnyPlayerInRange(uint instance)
		{
			Machine.Call(0x00629C64).Ecx(instance).Add();
			return (int)Next("answer");
		}

		public int GetModeCategory()
		{
			Machine.Call(0x00807E68).Add();
			return (int)Next("category");
		}

		public int GetCurrentMode()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)Next("mode");
		}

		public int IsModeCategorySix()
		{
			Machine.Call(0x00807DE4).Add();
			return (int)Next("cat6");
		}

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void SendSwitchRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModelNode(uint node) => Machine.Call(0x008321D8).Arg(node).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void BeginOverlay() => Machine.Call(0x0082DBAC).Add();
		public void EndOverlay() => Machine.Call(0x0082DAB0).Add();
		public void SetRenderColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();

		public uint NewMemory(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("alloc");
		}

		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();

		public void ConstructArchive(uint archive, int kind, uint descriptor, int second, int third, int fourth) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(second).Arg(third).Arg(fourth).Add();

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return 0x40990000;
		}

		public void FreeTextureList(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();
	}

	private static PanelObjectHost NewPanelHost(LowRangeVector machine) => new(machine);

	private static PanelObjectHost NewPanelHostWithAllocation(LowRangeVector machine)
	{
		var host = new PanelObjectHost(machine);
		host.Allocated = host.Next("allocation");
		return host;
	}

	[Fact]
	public void DoaPanel_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062AC24_doa_panel.json", 174, m =>
		{
			PanelObjectHost host = NewPanelHostWithAllocation(m);
			switch (m.Entry)
			{
				case 0x0062AC24: DoaPanelObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062AC48: DoaPanelObject.Destroy(m.Ecx, m, host); break;
				case 0x0062AC98: DoaPanelObject.StepRaise(m.Ecx, m); break;
				case 0x0062ACCC: DoaPanelObject.StepLower(m.Ecx, m); break;
				case 0x0062AD68: DoaPanelObject.PlayStepSound(m.Ecx, m, host); break;
				case 0x0062AD9C: DoaPanelObject.Draw(m.Ecx, m, host); break;
				case 0x0062AEB8: DoaPanelObject.ReleaseResources(m, host); break;
				case 0x0062AF04: Assert.Equal(m.Eax, DoaPanelObject.Create(m.Arg(0), m, host)); break;
				case 0x0062AF80: Assert.Equal(m.Eax, DoaPanelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062B0BC: DoaPanelObject.InitializeConstants(m); break;
				case 0x0062B0C8: DoaPanelObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void DoaPanelTrigger_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062B268_doa_panel_trigger.json", 87, m =>
		{
			PanelObjectHost host = NewPanelHostWithAllocation(m);
			switch (m.Entry)
			{
				case 0x0062B268: DoaPanelTriggerObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062B28C: DoaPanelTriggerObject.Destroy(m.Ecx, m, host); break;
				case 0x0062B2DC: Assert.Equal(m.Eax, DoaPanelTriggerObject.Create(m.Arg(0), m, host)); break;
				case 0x0062B358: Assert.Equal(m.Eax, DoaPanelTriggerObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void HanyousuLight_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062B420_hanyousu_light.json", 76, m =>
		{
			PanelObjectHost host = NewPanelHostWithAllocation(m);
			switch (m.Entry)
			{
				case 0x0062B420: HanyousuLightObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062B444: HanyousuLightObject.Destroy(m.Ecx, m, host); break;
				case 0x0062B4AC: HanyousuLightObject.SwitchOn(m.Ecx, m, host); break;
				case 0x0062B4E0: HanyousuLightObject.SwitchOff(m.Ecx, m, host); break;
				case 0x0062B514: HanyousuLightObject.Draw(m.Ecx, m, host); break;
				case 0x0062B5FC: HanyousuLightObject.ReleaseResources(m, host); break;
				case 0x0062B664: Assert.Equal(m.Eax, HanyousuLightObject.Create(m.Arg(0), m, host)); break;
				case 0x0062B6E0: Assert.Equal(m.Eax, HanyousuLightObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062B840: HanyousuLightObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void KiDoaPanel_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062BAA8_ki_doa_panel.json", 135, m =>
		{
			PanelObjectHost host = NewPanelHostWithAllocation(m);
			switch (m.Entry)
			{
				case 0x0062BAA8: KiDoaPanelObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062BACC: KiDoaPanelObject.Destroy(m.Ecx, m, host); break;
				case 0x0062BB60: KiDoaPanelObject.StepRaise(m.Ecx, m); break;
				case 0x0062BB7C: KiDoaPanelObject.StepLower(m.Ecx, m); break;
				case 0x0062BC04: KiDoaPanelObject.PlayStepSound(m.Ecx, m, host); break;
				case 0x0062BD3C: KiDoaPanelObject.Draw(m.Ecx, m, host); break;
				case 0x0062BE3C: KiDoaPanelObject.ReleaseResources(m, host); break;
				case 0x0062BE90: Assert.Equal(m.Eax, KiDoaPanelObject.Create(m.Arg(0), m, host)); break;
				case 0x0062BF0C: Assert.Equal(m.Eax, KiDoaPanelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062C044: KiDoaPanelObject.InitializeConstants(m); break;
				case 0x0062C050: KiDoaPanelObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PanelObjectCommon_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062BB1C_panel_common.json", 111, m =>
		{
			PanelObjectHost host = NewPanelHost(m);
			switch (m.Entry)
			{
				case 0x0062BB1C: Assert.Equal(m.Eax, PanelObjectCommon.CheckTriggered(m.Ecx, m, host)); break;
				case 0x0062BC38: PanelObjectCommon.ForwardSound(m.Ecx, m, host); break;
				case 0x0062BC40: PanelObjectCommon.SyncToggle(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
