using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class DoaDoorHost(LowRangeVector machine) : RecordingObjectHost(machine), IDoaDoorHost
	{
		private readonly Dictionary<string, int> _next = [];

		private uint Next(string name)
		{
			if (!Machine.Vector.TryGetProperty(name, out JsonElement list))
				return 0;
			uint[] values = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyDoorBase(uint instance) => Machine.Call(0x00619B10).Ecx(instance).Add();
		public void ConstructDoorBase(uint instance, uint argument) => Machine.Call(0x00619DF0).Ecx(instance).Arg(argument).Add();
		public void PlayUnlatchedSound(uint instance) => Machine.Call(0x00619C10).Ecx(instance).Add();

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next("switch");
		}

		public void SendEventRecord(uint instance, uint record) =>
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(BitConverter.GetBytes(record)).Add();

		public int IsPlayerNear(uint instance, float rangeSquared)
		{
			Machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add();
			return (int)Next("near");
		}

		public int IsInView(uint instance, float margin)
		{
			Machine.Call(0x00613244).Ecx(instance).Arg(margin).Add();
			return (int)Next("view");
		}

		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void PlaySoundAt(int sound, uint instance, uint position, uint offset, uint flags) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Next("draw");
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x0061C84C:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void FinishConstruction(uint instance) => Machine.Call(0x0061C84C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next("model");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next("textures");
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next("motion");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrixBy(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void SetRenderColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("new");
		}

		public void Release(uint block) => Machine.Call(0x00857E98).Arg(block).Add();

		public void ConstructArchive(uint archive, uint kind, uint descriptor, uint argument2, uint argument3, uint argument4) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument2).Arg(argument3).Arg(argument4).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint DuplicateString(uint text)
		{
			Machine.Call(0x008009DC).Arg(text).Add();
			return Next("list");
		}

		public void FreeString(uint text)
		{
			Machine.Call(0x00800B5C).Arg(text).Add();
			if (Machine.Vector.TryGetProperty("clears", out JsonElement clears))
				foreach (JsonElement address in clears.EnumerateArray())
					Machine.WriteUInt32(address.GetUInt32(), 0);
		}

		public int UseAlternateModel()
		{
			Machine.Call(0x0078B220).Add();
			return (int)Next("alt");
		}
	}

	[Fact]
	public void Doa01DoorObject_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061D2B4_doa01.json", 339, m =>
		{
			var host = new DoaDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061D2B4: Doa01DoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061D2D8: Doa01DoorObject.Destroy(m.Ecx, m, host); break;
				case 0x0061D340: Doa01DoorObject.UpdateSwitchLights(m.Ecx, m, host); break;
				case 0x0061D5CC: Doa01DoorObject.OpenWhenPlayerNear(m.Ecx, m, host); break;
				case 0x0061D688: Doa01DoorObject.HideUnlessPlayerNear(m.Ecx, m, host); break;
				case 0x0061D6D4: Doa01DoorObject.Render(m.Ecx, m, host); break;
				case 0x0061D880: Doa01DoorObject.ReleaseResources(m, host); break;
				case 0x0061D948: Assert.Equal(m.Eax, Doa01DoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061DAA0: Doa01DoorObject.OnSwitchEvent(m.Ecx, m.Arg(0), m); break;
				case 0x0061DAC0: Doa01DoorObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void Doa02DoorObject_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061DC08_doa02.json", 139, m =>
		{
			var host = new DoaDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061DC08: Doa02DoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061DC2C: Doa02DoorObject.Destroy(m.Ecx, m, host); break;
				case 0x0061DC94: Doa02DoorObject.OpenWhenPlayerNear(m.Ecx, m, host); break;
				case 0x0061DD40: Doa02DoorObject.HideUnlessPlayerNear(m.Ecx, m, host); break;
				case 0x0061DDCC: Doa02DoorObject.Render(m.Ecx, m, host); break;
				case 0x0061DE88: Doa02DoorObject.DrawPanels(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061DF2C: Doa02DoorObject.ReleaseResources(m, host); break;
				case 0x0061DFF4: Assert.Equal(m.Eax, Doa02DoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061E110: Doa02DoorObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void Doa03DoorObject_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061E25C_doa03.json", 166, m =>
		{
			var host = new DoaDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061E25C: Doa03DoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061E280: Doa03DoorObject.Destroy(m.Ecx, m, host); break;
				case 0x0061E2E8: Doa03DoorObject.OpenWhenPlayerNear(m.Ecx, m, host); break;
				case 0x0061E37C: Doa03DoorObject.Raise(m.Ecx, m, host); break;
				case 0x0061E3D0: Doa03DoorObject.HideUnlessPlayerNear(m.Ecx, m, host); break;
				case 0x0061E41C: Doa03DoorObject.Lower(m.Ecx, m, host); break;
				case 0x0061E468: Doa03DoorObject.Render(m.Ecx, m, host); break;
				case 0x0061E554: Doa03DoorObject.ReleaseResources(m, host); break;
				case 0x0061E5F0: Assert.Equal(m.Eax, Doa03DoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061E6D0: Doa03DoorObject.ResetSlideSpeed(m); break;
				case 0x0061E6DC: Doa03DoorObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
