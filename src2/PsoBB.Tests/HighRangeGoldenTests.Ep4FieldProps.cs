using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the Episode 4 field props; the stub results come from the vector's "rets" and "snap".</summary>
	private sealed class Ep4FieldPropHost(LowRangeVector machine) : RecordingObjectHost(machine), IEp4FieldPropHost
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

		public void LoadAllocation() => Allocated = Ret(0x005CABA4);

		public void ConstructFieldBase(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructTaskEntity(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void DestroyTaskEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Ret(function);
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Ret(0x008581C5);
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8638);
		}

		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterFieldEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void MarkRecordChanged(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();
		public void RunStalactiteBreakEffects(uint instance) => Machine.Call(0x00679B70).Ecx(instance).Add();

		public void SnapToFloor(uint instance, Span<uint> position, uint normal)
		{
			Machine.Call(0x007B4C58).Ecx(instance).Arg(LowRangeCall.Stack).Arg(normal).Data<uint>(position).Add();
			JsonElement snap = Machine.Vector.GetProperty("snap");
			for (int index = 0; index < position.Length; index++)
				position[index] = snap[index].GetUInt32();
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void ReleaseEffectHandle(uint effect) => Machine.Call(0x007127B0).Ecx(effect).Add();

		public uint Random()
		{
			Machine.Call(0x008587A5).Add();
			return Ret(0x008587A5);
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModelWithMotion(uint model, uint motion, uint frame) => Machine.Call(0x0083046C).Arg(model).Arg(motion).Arg(frame).Add();
		public void DrawModelWithMotionMode(uint model, uint mode, uint motion, uint frame) => Machine.Call(0x008304E0).Arg(model).Arg(mode).Arg(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DrawPlayerIcon(uint slot, uint model, uint mode, uint scale) => Machine.Call(0x00451EE4).Arg(slot).Arg(model).Arg(mode).Arg(scale).Add();
		public void BeginTextDraw() => Machine.Call(0x007A93D8).Add();
		public void EndTextDraw() => Machine.Call(0x007A9318).Add();

		public uint GetTextWidth(uint text)
		{
			Machine.Call(0x007AC344).Arg(text).Add();
			return Ret(0x007AC344);
		}

		public void DrawText(uint x, uint y, uint text, uint color, uint depth) => Machine.Call(0x007AC150).Arg(x).Arg(y).Arg(text).Arg(color).Arg(depth).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Ret(0x0068D5A8);
		}

		public void SwitchCameraMode(uint mode) => Machine.Call(0x004D31F4).Arg(mode).Add();

		public void ApplyCameraOverride(ReadOnlySpan<uint> fields) =>
			Machine.Call(0x004D3374).Arg(LowRangeCall.Stack).Data<uint>(fields[..1]).Data<uint>(fields[1..]).Add();

		public void RestoreDefaultCamera() => Machine.Call(0x004D3250).Add();
		public void ConstructPlayerNameShow(uint instance, uint argument) => Machine.Call(0x0067ABF8).Ecx(instance).Arg(argument).Add();
	}

	[Fact]
	public void Ep4Stalactite_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00679ED8_ep4_stalactite.json", 94, m =>
		{
			var host = new Ep4FieldPropHost(m);
			switch (m.Entry)
			{
				case 0x00679ED8: Ep4StalactiteFieldObject.ApplyStateRecord(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00679EF4: Ep4StalactiteFieldObject.Break(m.Ecx, m.Arg(0), m, host); break;
				case 0x00679F38: Ep4StalactiteFieldObject.ReleaseArchive(m, host); break;
				case 0x00679F58:
					host.LoadAllocation();
					Assert.Equal(m.Eax, Ep4StalactiteFieldObject.Create(m.Arg(0), m, host));
					break;
				case 0x00679FD4: Assert.Equal(m.Eax, Ep4StalactiteFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0067A0B4: Ep4StalactiteFieldObject.TakeArchiveModel(m.Ecx, m, host); break;
				case 0x0067A0DC: Ep4StalactiteFieldObject.SetDefaults(m); break;
				case 0x0067A0FC: Ep4StalactiteFieldObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Ep4SeaLily_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0067A180_ep4_sea_lily.json", 45, m =>
		{
			var host = new Ep4FieldPropHost(m);
			switch (m.Entry)
			{
				case 0x0067A180: Ep4SeaLilyFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067A1A4: Ep4SeaLilyFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0067A1F4: Ep4SeaLilyFieldObject.Draw(m.Ecx, m, host); break;
				case 0x0067A244: Ep4SeaLilyFieldObject.ReleaseArchive(m, host); break;
				case 0x0067A264:
					host.LoadAllocation();
					Assert.Equal(m.Eax, Ep4SeaLilyFieldObject.Create(m.Arg(0), m, host));
					break;
				case 0x0067A2E0: Assert.Equal(m.Eax, Ep4SeaLilyFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0067A3B0: Ep4SeaLilyFieldObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Ep4Kogomi_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0067A434_ep4_kogomi.json", 60, m =>
		{
			var host = new Ep4FieldPropHost(m);
			switch (m.Entry)
			{
				case 0x0067A434: Ep4KogomiFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067A458: Ep4KogomiFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0067A4C0: Ep4KogomiFieldObject.Draw(m.Ecx, m, host); break;
				case 0x0067A528: Ep4KogomiFieldObject.ReleaseArchive(m, host); break;
				case 0x0067A548:
					host.LoadAllocation();
					Assert.Equal(m.Eax, Ep4KogomiFieldObject.Create(m.Arg(0), m, host));
					break;
				case 0x0067A5C4: Assert.Equal(m.Eax, Ep4KogomiFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0067A6D8: Ep4KogomiFieldObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Ep4PlayerNameShow_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0067A75C_ep4_player_name_show.json", 166, m =>
		{
			var host = new Ep4FieldPropHost(m);
			switch (m.Entry)
			{
				case 0x0067A75C: Ep4PlayerNameShowObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067A780: Ep4PlayerNameShowObject.Destroy(m.Ecx, m, host); break;
				case 0x0067A808: Ep4PlayerNameShowObject.ReleaseEffectHandle(m.Ecx, m, host); break;
				case 0x0067A828: Ep4PlayerNameShowObject.Update(m.Ecx, m, host); break;
				case 0x0067A970: Ep4PlayerNameShowObject.Draw(m.Ecx, m, host); break;
				case 0x0067AB60: Ep4PlayerNameShowObject.ReleaseArchive(m, host); break;
				case 0x0067AB80:
					host.LoadAllocation();
					Assert.Equal(m.Eax, Ep4PlayerNameShowObject.Create(m.Arg(0), host));
					break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
