using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class JungleDoorSwitchTestHost : RecordingObjectHost, IJungleDoorSwitchHost
	{
		private readonly ReplayedValues _values;

		public JungleDoorSwitchTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Return(0x005CABA4);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		public void ReleaseTextureList(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextureList(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();
		public void DeleteArchive(uint archive) => Machine.Call(0x004066A8).Ecx(archive).Arg(1u).Add();
		public void ConstructMotionObject(uint instance, uint parent) => Machine.Call(0x00619DF0).Ecx(instance).Arg(parent).Add();
		public void ConstructKeyBase(uint instance, uint parent) => Machine.Call(0x0062998C).Ecx(instance).Arg(parent).Add();
		public void ApplyKeySpawnData(uint instance, uint spawn) => Machine.Call(0x00629718).Ecx(instance).Arg(spawn).Add();
		public void ReadKeyId(uint instance) => Machine.Call(0x0062974C).Ecx(instance).Add();
		public void DestroyKeyBase(uint instance) => Machine.Call(0x006296C8).Ecx(instance).Add();
		public void NormalizeKeyId(uint instance) => Machine.Call(0x00629A64).Ecx(instance).Add();
		public void UpdateKeyBase(uint instance) => Machine.Call(0x006299FC).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x006587C0:
					NumberedPlateSwitchObjects.UpdateKeyState(instance, this);
					return 0;
				case 0x007BA33C:
				case 0x00700050:
				case 0x00700070:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00700030:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Return(function);
				case 0x00700040:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return 0;
				case 0x006299FC:
				case 0x00700060:
				case 0x00700080:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Return(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Return(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Return(0x005B8638);
		}

		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Data(table, 44).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void Unregister(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public uint CreateDoorPose(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x0065F960).Arg(LowRangeCall.Stack).Data(record).Add();
			return Return(0x0065F960);
		}

		public int ReadPlayerFlag(uint player, uint index)
		{
			Machine.Call(0x006BB450).Arg(player).Arg(index).Add();
			return unchecked((int)Return(0x006BB450));
		}

		public void ClearPlayerFlag(uint player, uint index) => Machine.Call(0x006BB394).Arg(player).Arg(index).Add();

		public void PlaySound(uint sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public void ReportHitRecord(uint instance, uint record) =>
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(BitConverter.GetBytes(record)).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Return(0x0068D5A8);
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Return(0x0078EA50));
		}

		public uint CheckDraw(uint instance, uint first, uint second)
		{
			Machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add();
			return Return(0x007BA468);
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void PrepareArchive(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Return(0x008009DC);
		}

		public void ReleaseTextureArchive(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();

		public uint GetAreaSoundIndex()
		{
			Machine.Call(0x00807E78).Add();
			return Return(0x00807E78);
		}

		public void PrintDebug(uint flags, uint format, uint value) => Machine.Call(0x0061CDB0).Arg(flags).Arg(format).Arg(value).Add();

		public uint CreateLight(ReadOnlySpan<float> position, uint first, uint second)
		{
			Machine.Call(0x0050981C).Arg(LowRangeCall.Stack).Arg(first).Arg(second).Data(position).Add();
			return Return(0x0050981C);
		}

		public uint CreateAnimator(uint mode, uint model, uint count)
		{
			Machine.Call(0x0066F3D4).Arg(mode).Arg(model).Arg(count).Add();
			return Return(0x0066F3D4);
		}

		public void HideEffect(uint effect) => Machine.Call(0x00508F48).Ecx(effect).Add();
		public void ShowEffect(uint effect) => Machine.Call(0x00509580).Ecx(effect).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void SetRenderColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void SetModelFrame(uint part, uint frame) => Machine.Call(0x0081A588).Arg(part).Arg(frame).Add();
		public void ResetTextureSlots() => Machine.Call(0x00835F78).Ecx(0u).Add();
		public void ReleaseTextureSlots() => Machine.Call(0x0083603C).Add();
	}

	[Fact]
	public void JungleMainDoorResources_MatchUnicornGolden() =>
		LowRangeVector.Replay("006581D4_jungle_door_resources.json", 9, m =>
		{
			var host = new JungleDoorSwitchTestHost(m);
			switch (m.Entry)
			{
				case 0x006581D4: JungleMainDoorObjects.ReleaseResources(m, host); break;
				case 0x006585C4: JungleMainDoorObjects.InitializeTuning(m); break;
				case 0x0065860C: JungleMainDoorObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleMainDoorConstruct_MatchUnicornGolden() =>
		LowRangeVector.Replay("00658218_jungle_door_construct.json", 6, m =>
		{
			var host = new JungleDoorSwitchTestHost(m);
			switch (m.Entry)
			{
				case 0x00658218: Assert.Equal(m.Eax, JungleMainDoorObjects.Create(m.Arg(0), m, host)); break;
				case 0x00658294: Assert.Equal(m.Eax, JungleMainDoorObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleMainDoorGate_MatchUnicornGolden() =>
		LowRangeVector.Replay("006585E4_jungle_door_gate.json", 110, m =>
		{
			var host = new JungleDoorSwitchTestHost(m);
			switch (m.Entry)
			{
				case 0x006585E4: JungleMainDoorObjects.ClearGateFlags(m, host); break;
				case 0x00658408: JungleMainDoorObjects.ClearGateFlagsEntry(m, host); break;
				case 0x00658410: JungleMainDoorObjects.Update(m.Ecx, m, host); break;
				case 0x00658578: Assert.Equal(m.Eax, JungleMainDoorObjects.CheckDrawRange(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void NumberedPlateSwitchActions_MatchUnicornGolden() =>
		LowRangeVector.Replay("00658760_plate_switch_actions.json", 33, m =>
		{
			var host = new JungleDoorSwitchTestHost(m);
			switch (m.Entry)
			{
				case 0x00658760: NumberedPlateSwitchObjects.Advance(m.Ecx, m); break;
				case 0x00658784: NumberedPlateSwitchObjects.Press(m.Ecx, m, host); break;
				case 0x006587B8: NumberedPlateSwitchObjects.RunUpdateSlot(m.Ecx, m, host); break;
				case 0x006587C0: NumberedPlateSwitchObjects.UpdateKeyState(m.Ecx, host); break;
				case 0x006589E0: NumberedPlateSwitchObjects.RefreshPlate(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void NumberedPlateSwitchDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("006587C8_plate_switch_draw.json", 34, m =>
		{
			var host = new JungleDoorSwitchTestHost(m);
			switch (m.Entry)
			{
				case 0x006587C8: NumberedPlateSwitchObjects.Draw(m.Ecx, m, host); break;
				case 0x00658824: NumberedPlateSwitchObjects.DrawPressed(m.Ecx, m, host); break;
				case 0x0065893C: NumberedPlateSwitchObjects.DrawIdle(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void NumberedPlateSwitchLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("00658A3C_plate_switch_construct.json", 60, m =>
		{
			var host = new JungleDoorSwitchTestHost(m);
			switch (m.Entry)
			{
				case 0x00658A3C: NumberedPlateSwitchObjects.ReleaseResources(m, host); break;
				case 0x00658A90: Assert.Equal(m.Eax, NumberedPlateSwitchObjects.Create(m.Arg(0), m, host)); break;
				case 0x00658B0C: Assert.Equal(m.Eax, NumberedPlateSwitchObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00658C40: NumberedPlateSwitchObjects.ActivatePlate(m.Arg(0), m); break;
				case 0x00658CE0: NumberedPlateSwitchObjects.InitializeTuning(m); break;
				case 0x00658D00: NumberedPlateSwitchObjects.LoadResources(m, host); break;
				case 0x006586B0: NumberedPlateSwitchObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006586D4: NumberedPlateSwitchObjects.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FlagReadoutSwitch_MatchUnicornGolden() =>
		LowRangeVector.Replay("00658E00_flag_switch.json", 33, m =>
		{
			var host = new JungleDoorSwitchTestHost(m);
			switch (m.Entry)
			{
				case 0x00658E00: FlagReadoutSwitchObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00658E24: FlagReadoutSwitchObjects.Destroy(m.Ecx, m, host); break;
				case 0x00658E8C: FlagReadoutSwitchObjects.ReleaseArchive(m, host); break;
				case 0x00658EAC: Assert.Equal(m.Eax, FlagReadoutSwitchObjects.Create(m.Arg(0), m, host)); break;
				case 0x00658F28: Assert.Equal(m.Eax, FlagReadoutSwitchObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00659000: FlagReadoutSwitchObjects.Draw(m.Ecx, m, host); break;
				case 0x00659108: FlagReadoutSwitchObjects.PrintFlag(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
