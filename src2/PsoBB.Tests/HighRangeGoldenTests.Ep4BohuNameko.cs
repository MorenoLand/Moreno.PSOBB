using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private const uint Ep4BohuNamekoResult = 0x403B0000;

	private sealed class Ep4BohuNamekoTestHost : RecordingObjectHost, IEp4BohuNamekoHost
	{
		private readonly ReplayedValues _values;
		private readonly LowRangeVector _vector;

		public Ep4BohuNamekoTestHost(LowRangeVector machine)
			: base(machine)
		{
			_vector = machine;
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		public void DestroyMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"ret{function:X8}");
		}

		public uint GetArchiveModel(uint archive, uint index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return _values.Next("ret005B8610"); }
		public uint GetArchiveTextures(uint archive, uint index) { Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return _values.Next("ret005B8624"); }
		public uint GetArchiveMotion(uint archive, uint index) { Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add(); return _values.Next("ret005B8638"); }
		public void LoadArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public uint New(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return _values.Next("ret008581C5"); }

		public void AdvanceMotionFrame(uint instance) => Machine.Call(0x0061347C).Ecx(instance).Add();
		public uint IsFrameInWindow(uint instance, uint limitBits) { Machine.Call(0x006132AC).Ecx(instance).Arg(limitBits).Add(); return _values.Next("ret006132AC"); }
		public void ClampKind(uint instance) => Machine.Call(0x006797A0).Ecx(instance).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();

		public void TransformPointInPlace(Span<uint> point)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(LowRangeCall.Stack).Data((ReadOnlySpan<uint>)point).Add();
			Fill("xform", point);
		}

		public void DrawMotionModel(uint model, uint second, uint motion, uint frameBits) => Machine.Call(0x008304E0).Arg(model).Arg(second).Arg(motion).Arg(frameBits).Add();
		public void DrawModelAtFrame(uint model, uint motion, uint frameBits) => Machine.Call(0x00830A28).Arg(model).Arg(motion).Arg(frameBits).Add();
		public void DrawModelSecondPath(uint model) => Machine.Call(0x0082E760).Arg(model).Add();
		public void DebugPrintFloat(uint valueBits) => Machine.Call(0x0061CDB0).Arg(valueBits).Add();
		public void RunDebugHooks() => Machine.Call(0x00520E88).Add();

		public void AddToLocalVector(Span<uint> destination, uint source)
		{
			Machine.Call(0x007A8C04).Arg(LowRangeCall.Stack).Arg(source).Data((ReadOnlySpan<uint>)destination).Data(source, 12).Add();
			Fill("addfill", destination);
		}

		public uint SpawnEffect(Span<uint> position, int kind)
		{
			Machine.Call(0x0050B510).Arg(LowRangeCall.Stack).Arg(kind).Data((ReadOnlySpan<uint>)position).Add();
			return _values.Next("ret0050B510");
		}

		public void LookupEffectEntry(int kind) => Machine.Call(0x0050CD1C).Arg(kind).Add();
		public void SetEffectPriority(uint effect, uint priority) => Machine.Call(0x00508F08).Ecx(effect).Arg(priority).Add();
		public void SetEffectColor(uint effect, uint color) => Machine.Call(0x00508EE4).Ecx(effect).Arg(color).Add();
		public void SetEffectVector(uint effect, uint vector) => Machine.Call(0x00508DD0).Ecx(effect).Arg(vector).Data(vector, 12).Add();
		public void SetEffectLevel(uint effect, uint valueBits) => Machine.Call(0x00508DAC).Ecx(effect).Arg(valueBits).Add();
		public void SetEffectPosition(uint effect, uint position) => Machine.Call(0x00508DB8).Ecx(effect).Arg(position).Data(position, 12).Add();

		public uint CreateEffectTask(uint position, int first, int second)
		{
			Machine.Call(0x0050981C).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();
			return _values.Next("ret0050981C");
		}

		public void ConstructCollisionBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void DestroyCollisionBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void ConstructFieldEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void ApplyColliderTemplate(uint instance, uint template, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();

		public uint GetPlayer(uint slot) { Machine.Call(0x0068D5A8).Arg(slot).Add(); return _values.Next("ret0068D5A8"); }
		public uint ProbeEntityInRange(uint instance, uint entity, uint rangeBits) { Machine.Call(0x007B65B4).Ecx(instance).Arg(entity).Arg(rangeBits).Add(); return _values.Next("ret007B65B4"); }
		public uint HitEntityInRange(uint instance, uint entity, uint rangeBits) { Machine.Call(0x007B8338).Ecx(instance).Arg(entity).Arg(rangeBits).Add(); return _values.Next("ret007B8338"); }
		public uint IsDebugDisplayEnabled() { Machine.Call(0x004F7C84).Add(); return _values.Next("ret004F7C84"); }
		public void PlaySound(uint sound, uint position, uint third, uint fourth) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(third).Arg(fourth).Data(position, 12).Add();

		public double DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret0078EA2C"));
		}

		public double Sine(uint angle) { Machine.Call(0x0082DCBC).Ecx(angle).Add(); return BitConverter.UInt32BitsToSingle(_values.Next("ret0082DCBC")); }
		public double Cosine(uint angle) { Machine.Call(0x0082DDD8).Ecx(angle).Add(); return BitConverter.UInt32BitsToSingle(_values.Next("ret0082DDD8")); }
		public int Random() { Machine.Call(0x008587A5).Add(); return unchecked((int)_values.Next("ret008587A5")); }
		public void AddVector(uint vector, uint addend) => Machine.Call(0x0082EBAC).Ecx(vector).Edx(addend).Add();

		private void Fill(string name, Span<uint> destination)
		{
			int index = 0;
			foreach (System.Text.Json.JsonElement value in _vector.Vector.GetProperty(name).EnumerateArray())
				destination[index++] = value.GetUInt32();
		}
	}

	[Fact]
	public void Ep4BohuObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00677FBC_ep4_bohu_object.json", 122, m =>
		{
			var host = new Ep4BohuNamekoTestHost(m);
			switch (m.Entry)
			{
				case 0x00677FBC: Ep4BohuObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00677FE0: Ep4BohuObject.Destroy(m.Ecx, m, host); break;
				case 0x00678030: Ep4BohuObject.Step(m.Ecx, m, host); break;
				case 0x00678138: Ep4BohuObject.Draw(m.Ecx, m, host); break;
				case 0x006781CC: Ep4BohuObject.ReleaseResources(m, host); break;
				case 0x006781EC: Assert.Equal(m.Eax, Ep4BohuObject.Create(m.Arg(0), m, host)); break;
				case 0x00678268: Assert.Equal(m.Eax, Ep4BohuObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006782E8: Ep4BohuObject.NormalizeKind(m.Ecx, m); break;
				case 0x00678310: Ep4BohuObject.BindArchiveEntry(m.Ecx, m, host); break;
				case 0x0067836C: Ep4BohuObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Ep4NamekoObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006783F0_ep4_nameko_object.json", 87, m =>
		{
			var host = new Ep4BohuNamekoTestHost(m);
			switch (m.Entry)
			{
				case 0x006783F0: Ep4NamekoObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00678414: Ep4NamekoObject.Destroy(m.Ecx, m, host); break;
				case 0x0067847C: Ep4NamekoObject.Step(m.Ecx, m, host); break;
				case 0x006784EC: Ep4NamekoObject.AdvanceFrame(m.Ecx, m); break;
				case 0x00678524: Ep4NamekoObject.Draw(m.Ecx, m, host); break;
				case 0x006785A8: Ep4NamekoObject.ReleaseResources(m, host); break;
				case 0x006785C8: Assert.Equal(m.Eax, Ep4NamekoObject.Create(m.Arg(0), m, host)); break;
				case 0x00678644: Assert.Equal(m.Eax, Ep4NamekoObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00678724: Ep4NamekoObject.BindArchiveEntry(m.Ecx, m, host); break;
				case 0x00678764: Ep4BohuNamekoTuningGlobals.InitializeFirst(m); break;
				case 0x00678784: Ep4NamekoObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Ep4NamekoSporeEmitter_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00678808_ep4_nameko_spore_emitter.json", 117, m =>
		{
			var host = new Ep4BohuNamekoTestHost(m);
			switch (m.Entry)
			{
				case 0x00678808: Ep4NamekoSporeEmitterObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067882C: Ep4NamekoSporeEmitterObject.Destroy(m.Ecx, m, host); break;
				case 0x0067887C: Ep4NamekoSporeObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006788A0: Ep4NamekoSporeObject.Destroy(m.Ecx, m, host); break;
				case 0x0067892C: Ep4NamekoSporeEmitterObject.Step(m.Ecx, m, host); break;
				case 0x00678980: Ep4NamekoSporeEmitterObject.SpawnSpore(m.Ecx, m, host); break;
				case 0x00678A08: Assert.Equal(m.Eax, Ep4NamekoSporeObject.Create(m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x00678A8C: Assert.Equal(m.Eax, Ep4NamekoSporeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m, host)); break;
				case 0x00678C00: Assert.Equal(m.Eax, Ep4NamekoSporeEmitterObject.Create(m.Arg(0), m, host)); break;
				case 0x00678C7C: Assert.Equal(m.Eax, Ep4NamekoSporeEmitterObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Ep4NamekoSporeStep_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00678D2C_ep4_nameko_spore_step.json", 148, m =>
		{
			var host = new Ep4BohuNamekoTestHost(m);
			switch (m.Entry)
			{
				case 0x00678D2C:
					long bits = BitConverter.DoubleToInt64Bits(Ep4NamekoSporeObject.GetHitDamage(m));
					m.WriteUInt32(Ep4BohuNamekoResult, unchecked((uint)bits));
					m.WriteUInt32(Ep4BohuNamekoResult + 4, unchecked((uint)(bits >> 32)));
					break;
				case 0x00678D64: Ep4NamekoSporeObject.MarkSlotHit(m.Ecx, m.Arg(0), m); break;
				case 0x00678D7C: Ep4NamekoSporeObject.Step(m.Ecx, m, host); break;
				case 0x00678F14: Ep4BohuNamekoTuningGlobals.InitializeSecond(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
