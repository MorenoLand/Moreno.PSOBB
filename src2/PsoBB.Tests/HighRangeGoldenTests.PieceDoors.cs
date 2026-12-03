using System;
using System.Collections.Generic;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PieceDoorHost : IPieceDoorHost
	{
		private readonly LowRangeVector _machine;
		private readonly Dictionary<uint, uint[]> _returns = [];
		private readonly Dictionary<uint, int> _used = [];
		private readonly Queue<uint> _fillers = new();

		public PieceDoorHost(LowRangeVector machine)
		{
			_machine = machine;
			if (machine.Vector.TryGetProperty("returns", out JsonElement returns))
				foreach (JsonProperty property in returns.EnumerateObject())
				{
					var values = new List<uint>();
					foreach (JsonElement value in property.Value.EnumerateArray())
						values.Add(value.GetUInt32());
					_returns[Convert.ToUInt32(property.Name, 16)] = [.. values];
				}
			if (machine.Vector.TryGetProperty("fillers", out JsonElement fillers))
				foreach (JsonElement value in fillers.EnumerateArray())
					_fillers.Enqueue(value.GetUInt32());
		}

		// The value the generator's stub for ident returns on this call (the last one repeats).
		private uint Next(uint ident)
		{
			uint[] values = _returns[ident];
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = _machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _returns.ContainsKey(function) ? Next(function) : 0;
		}

		public uint GetSwitchFlag(uint flag) { _machine.Call(0x00816EEC).Arg(flag).Add(); return Next(0x00816EEC); }
		public void SetSwitchFlag(uint flag) => _machine.Call(0x00816DD8).Arg(flag).Add();
		public void PlayUnlatchedSound(uint instance) => _machine.Call(0x00619C10).Ecx(instance).Add();

		public void SendEntryEvent(uint instance, uint record) =>
			_machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(BitConverter.GetBytes(record)).Add();

		public void PushMatrix() => _machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => _machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => _machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => _machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => _machine.Call(0x00829CC8).Ecx(textures).Add();
		public void BeginModelDraw() => _machine.Call(0x00835068).Add();
		public void EndModelDraw() => _machine.Call(0x00835078).Add();
		public void DrawModel(uint model) => _machine.Call(0x00835090).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => _machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => _machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => _machine.Call(0x0082DAB0).Add();
		public void ApplyNodeRotation(uint rotation, uint flag) => _machine.Call(0x00830DF8).Ecx(rotation).Edx(flag).Add();
		public void ApplyNodeScale(uint scale) => _machine.Call(0x00831290).Ecx(scale).Add();
		public void DrawNodeModel(uint model) => _machine.Call(0x00835120).Ecx(model).Add();

		public void ShowEditorValue(uint id, uint text, uint value) => _machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(value).Add();

		// The original's label calls pass two words; the logged third word is the previous call group's id left on the stack.
		public void ShowEditorLabel(uint id, uint text) => _machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(_fillers.Dequeue()).Add();

		public void ConstructBase(uint instance, uint argument) => _machine.Call(0x00619DF0).Ecx(instance).Arg(argument).Add();
		public void FinishConstruction(uint instance) => _machine.Call(0x0061C84C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => _machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => _machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => _machine.Call(0x007B4F54).Ecx(instance).Add();
		public uint GetModel(uint archive, uint index) { _machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next(0x005B8610); }
		public uint GetMotion(uint archive, uint index) { _machine.Call(0x005B8638).Ecx(archive).Arg(index).Add(); return Next(0x005B8638); }
		public uint FindNode(uint model, uint id) { _machine.Call(0x0078E9B0).Arg(model).Arg(id).Add(); return Next(0x0078E9B0); }
		public void ReleaseTextures(uint textures) => _machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextures(uint textures) => _machine.Call(0x0082E960).Arg(textures).Add();
		public void DeleteArchive(uint archive, uint flags) => _machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public int GetAreaId() { _machine.Call(0x00807AC0).Add(); return unchecked((int)Next(0x00807AC0)); }
		public uint New(int size) { _machine.Call(0x008581C5).Arg(size).Add(); return Next(0x008581C5); }

		public void LoadBml(uint archive, uint mode, uint record) =>
			_machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name) { _machine.Call(0x008009DC).Arg(name).Add(); return Next(0x008009DC); }
		public void RegisterArchiveTextures(uint archive) => _machine.Call(0x005B90D0).Ecx(archive).Add();
	}

	private static void ReplayPieceDoor(string fixture, int count, Action<LowRangeVector, PieceDoorHost> replay) =>
		LowRangeVector.Replay(fixture, count, m => replay(m, new PieceDoorHost(m)));

	[Fact]
	public void PieceDoor_MatchUnicornGolden() =>
		ReplayPieceDoor("006208A0_piece_door.json", 122, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x006208A0: PieceDoor.Render(m.Ecx, m, host); break;
				case 0x00620C44: PieceDoor.RenderNode(m.Ecx, m.Arg(0), m, host); break;
				case 0x00620D04: PieceDoor.ShowEditorFields(m.Ecx, m, host); break;
				case 0x00620D70: PieceDoor.ClampPieceCount(m.Ecx, m); break;
				case 0x00620D98: PieceDoor.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void DoorX4Atui_MatchUnicornGolden() =>
		ReplayPieceDoor("00620F90_door_x4_atui.json", 37, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x00620F90: Assert.Equal(m.Eax, DoorX4AtuiObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00621140: DoorX4AtuiObject.Release(m, host); break;
				case 0x006211A8: Assert.Equal(m.Eax, DoorX4AtuiObject.GetPlainTextures(m)); break;
				case 0x006211B0: Assert.Equal(m.Eax, DoorX4AtuiObject.GetLitTextures(m)); break;
				case 0x006220FC: DoorX4AtuiObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void DoorX4U_MatchUnicornGolden() =>
		ReplayPieceDoor("006211B8_door_x4_u.json", 37, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x006211B8: Assert.Equal(m.Eax, DoorX4UObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00621368: DoorX4UObject.Release(m, host); break;
				case 0x006213D0: Assert.Equal(m.Eax, DoorX4UObject.GetPlainTextures(m)); break;
				case 0x006213D8: Assert.Equal(m.Eax, DoorX4UObject.GetLitTextures(m)); break;
				case 0x00621F2C: DoorX4UObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LaboDoorLarge_MatchUnicornGolden() =>
		ReplayPieceDoor("006213E0_labo_door_large.json", 123, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x006213E0: LaboDoorLargeObject.Release(m, host); break;
				case 0x00621448: LaboDoorLargeObject.ShowEditorFields(m.Ecx, m, host); break;
				case 0x006214AC: LaboDoorLargeObject.SelectModel(m.Ecx, m, host); break;
				case 0x006214FC: Assert.Equal(m.Eax, LaboDoorLargeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006216A0: Assert.Equal(m.Eax, LaboDoorLargeObject.GetPlainTextures(m)); break;
				case 0x006216A8: Assert.Equal(m.Eax, LaboDoorLargeObject.GetLitTextures(m)); break;
				case 0x006216B0: LaboDoorLargeObject.Update(m.Ecx, m, host); break;
				case 0x00621E70: LaboDoorLargeObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LaboDoorNormal_MatchUnicornGolden() =>
		ReplayPieceDoor("00621ADC_labo_door_normal.json", 36, (m, host) =>
		{
			switch (m.Entry)
			{
				case 0x00621ADC: LaboDoorNormalObject.Release(m, host); break;
				case 0x00621B44: LaboDoorNormalObject.ShowEditorFields(m.Ecx, m, host); break;
				case 0x00621B9C: LaboDoorNormalObject.SelectModel(m.Ecx, m, host); break;
				case 0x00621BB4: Assert.Equal(m.Eax, LaboDoorNormalObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00621DA4: Assert.Equal(m.Eax, LaboDoorNormalObject.GetPlainTextures(m)); break;
				case 0x00621DAC: Assert.Equal(m.Eax, LaboDoorNormalObject.GetLitTextures(m)); break;
				case 0x00621DB4: LaboDoorNormalObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
