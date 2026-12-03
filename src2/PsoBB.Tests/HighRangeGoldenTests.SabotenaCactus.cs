using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SabotenaCactusTestHost : RecordingObjectHost, ISabotenaCactusHost
	{
		private readonly ReplayedValues _values;

		public SabotenaCactusTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		uint PsoBB.Core.INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public void DeleteBank(uint bank, uint flags) => Machine.Call(0x004066A8).Ecx(bank).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void LoadArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public uint GetArchiveModel(uint archive, uint index) => Archive(0x005B8610, archive, index);
		public uint GetArchiveTextures(uint archive, uint index) => Archive(0x005B8624, archive, index);
		public uint GetArchiveMotion(uint archive, uint index) => Archive(0x005B8638, archive, index);
		public void ConstructFieldBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void ConstructModelBase(uint instance, uint parent, uint spawn) => Machine.Call(0x0064DF84).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyAmbientFade(uint fade) => Machine.Call(0x006111BC).Ecx(fade).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();
		public void ApplyColliderTemplate(uint instance, uint template, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void SetColliderFlagBits(uint instance, uint index, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(index).Arg(bits).Add();
		public void ClearColliderFlagBits(uint instance, uint index, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(index).Arg(bits).Add();
		public void SetTargetEntity(uint instance, uint entity) => Machine.Call(0x007706B0).Ecx(instance).Arg(entity).Add();

		public uint GetTargetEntity(uint instance)
		{
			Machine.Call(0x00770738).Ecx(instance).Add();
			return _values.Next("ret00770738");
		}

		public uint FindPlayerDirection(uint instance, uint rangeBits, Span<uint> direction)
		{
			Machine.Call(0x007714CC).Ecx(instance).Arg(rangeBits).Arg(LowRangeCall.Stack).Add();
			byte[] fill = Convert.FromHexString(Machine.Vector.GetProperty("fill007714CC")[0].GetString()!);
			for (int index = 0; index < direction.Length; index++)
				direction[index] = BitConverter.ToUInt32(fill, index * 4);
			return _values.Next("ret007714CC");
		}

		public uint FindEntityById(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("ret007B4D18");
		}

		public uint AngleDistance(uint first, uint second)
		{
			Machine.Call(0x007A9018).Arg(first).Arg(second).Add();
			return _values.Next("ret007A9018");
		}

		public uint IsPointReachable(uint instance, uint x, uint y, uint z, uint flag)
		{
			Machine.Call(0x00771C8C).Ecx(instance).Arg(x).Arg(y).Arg(z).Arg(flag).Add();
			return _values.Next("ret00771C8C");
		}

		public void TurnTowardsTarget(uint instance, uint maxStep) => Machine.Call(0x00772358).Ecx(instance).Arg(maxStep).Add();
		public void StepBurstSpawnState(uint instance) => Machine.Call(0x00677034).Ecx(instance).Add();
		public void CallVirtualTurn(uint function, uint instance, uint speedBits, uint yaw) => Machine.Call(function).Ecx(instance).Arg(speedBits).Arg(yaw).Add();
		public void CallVirtualChunks(uint function, uint instance) => Machine.Call(function).Ecx(instance).Add();

		public void CallVirtualPlayerEffect(uint function, uint player, uint source, uint kind, uint amountBits, uint zero, uint first, uint second) =>
			Machine.Call(function).Ecx(player).Arg(source).Arg(kind).Arg(amountBits).Arg(zero).Arg(first).Arg(second).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("ret0068D5A8");
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret0078EA50"));
		}

		public uint IsDebugDisplayEnabled()
		{
			Machine.Call(0x004F7C84).Add();
			return _values.Next("ret004F7C84");
		}

		public void StepModelBase(uint instance) => Machine.Call(0x0064D8C8).Ecx(instance).Add();

		public uint SpawnSprite(uint position, uint kind)
		{
			Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();
			return _values.Next("ret0050B510");
		}

		public void SetSpriteFlags(uint sprite, uint flags) => Machine.Call(0x00508EE4).Ecx(sprite).Arg(flags).Add();
		public void SetSpriteValue(uint sprite, uint value) => Machine.Call(0x00508DAC).Ecx(sprite).Arg(value).Add();
		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters) => Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(parameters).Add();

		public uint Random()
		{
			Machine.Call(0x008587A5).Add();
			return _values.Next("ret008587A5");
		}

		public void PlayPositionalSound(uint sound, uint owner, uint position, uint first, uint second) => Machine.Call(0x008144B0).Arg(sound).Arg(owner).Arg(position).Arg(first).Arg(second).Add();
		public void AddVector(uint target, uint addend) => Machine.Call(0x0082EBAC).Ecx(target).Edx(addend).Add();

		public uint TraceSegment(uint from, uint to, uint mask)
		{
			Machine.Call(0x0077FFFC).Arg(from).Arg(to).Arg(mask).Add();
			return _values.Next("ret0077FFFC");
		}

		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();

		public uint IsPlayerInRange(uint instance, uint player, uint rangeBits)
		{
			Machine.Call(0x007B8338).Ecx(instance).Arg(player).Arg(rangeBits).Add();
			return _values.Next("ret007B8338");
		}

		public uint RaiseObjectRecordFlag(uint instance)
		{
			Machine.Call(0x008113BC).Arg(instance).Add();
			return _values.Next("ret008113BC");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void DrawModel(uint model) => Machine.Call(0x0082E760).Arg(model).Add();
		public void DrawModelFrame(uint model, uint motion, uint frame) => Machine.Call(0x00830A28).Arg(model).Arg(motion).Arg(frame).Add();

		private uint Archive(uint address, uint archive, uint index)
		{
			Machine.Call(address).Ecx(archive).Arg(index).Add();
			return _values.Next($"ret{address:X8}");
		}
	}

	[Fact]
	public void SabotenaPlainCactus_MatchUnicornGolden() =>
		LowRangeVector.Replay("0067610C_sabotena_plain_cactus.json", 38, m =>
		{
			var host = new SabotenaCactusTestHost(m);
			switch (m.Entry)
			{
				case 0x0067610C: SabotenaPlainCactus.ReleaseResources(m, host); break;
				case 0x0067612C: Assert.Equal(m.Eax, SabotenaPlainCactus.Create(m.Arg(0), m, host)); break;
				case 0x006761A8: Assert.Equal(m.Eax, SabotenaPlainCactus.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00676268: SabotenaPlainCactus.ScaleModelBounds(m.Ecx, m); break;
				case 0x00676294: SabotenaPlainCactus.BindArchiveEntries(m.Ecx, m, host); break;
				case 0x006762C4: SabotenaCactusTuning.Initialize(m); break;
				case 0x006762E4: SabotenaPlainCactus.LoadResources(m, host); break;
				case 0x00676374: SabotenaPlainCactus.ResetLinkGlobals(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SabotenaBreakableCactus_MatchUnicornGolden() =>
		LowRangeVector.Replay("006763B4_sabotena_breakable_cactus.json", 52, m =>
		{
			var host = new SabotenaCactusTestHost(m);
			switch (m.Entry)
			{
				case 0x006763B4: SabotenaBreakableCactus.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006763D8: SabotenaBreakableCactus.Destroy(m.Ecx, m, host); break;
				case 0x006764EC: SabotenaBreakableCactus.StepPlayerProximity(m.Ecx, m, host); break;
				case 0x006767D4: SabotenaBreakableCactus.Draw(m.Ecx, m, host); break;
				case 0x00676854: SabotenaBreakableCactus.Hit(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00676ABC: SabotenaBreakableCactus.ReleaseResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SabotenaBreakableCactusSpawn_MatchUnicornGolden() =>
		LowRangeVector.Replay("006768B0_sabotena_breakable_spawn.json", 84, m =>
		{
			var host = new SabotenaCactusTestHost(m);
			switch (m.Entry)
			{
				case 0x006768B0: SabotenaBreakableCactus.SpawnChunks(m.Ecx, m, host); break;
				case 0x00676ADC: Assert.Equal(m.Eax, SabotenaBreakableCactus.Create(m.Arg(0), m, host)); break;
				case 0x00676B58: Assert.Equal(m.Eax, SabotenaBreakableCactus.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00676C58: SabotenaBreakableCactus.SelectKind(m.Ecx, m, host); break;
				case 0x00676CD4: SabotenaBreakableCactus.PlaceCenter(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SabotenaNeedleBurst_MatchUnicornGolden() =>
		LowRangeVector.Replay("00676460_sabotena_needle_burst.json", 119, m =>
		{
			var host = new SabotenaCactusTestHost(m);
			switch (m.Entry)
			{
				case 0x00676460: SabotenaNeedleBurst.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00676484: SabotenaNeedleBurst.Destroy(m.Ecx, m, host); break;
				case 0x006765C0: Assert.Equal(m.Eax, SabotenaNeedleBurst.Create(m.Arg(0), m, host)); break;
				case 0x0067663C: Assert.Equal(m.Eax, SabotenaNeedleBurst.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00676784: SabotenaNeedleBurst.BindArchiveEntries(m.Ecx, m, host); break;
				case 0x00676D00: SabotenaNeedleBurst.MarkPlayerHit(m.Ecx, m.Arg(0), m); break;
				case 0x00676D18: SabotenaNeedleBurst.Step(m.Ecx, m, host); break;
				case 0x00676EF4: SabotenaNeedleBurst.StepChasing(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
