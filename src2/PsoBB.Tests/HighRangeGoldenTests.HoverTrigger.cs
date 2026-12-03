using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private static uint HoverWord(LowRangeVector m, string name) => unchecked((uint)m.Vector.GetProperty(name).GetInt64());

	private static uint[] HoverWords(LowRangeVector m, string name) =>
		m.Vector.GetProperty(name).EnumerateArray().Select(e => unchecked((uint)e.GetInt64())).ToArray();

	private sealed class HoverTriggerHost(LowRangeVector machine) : IHoverTriggerObjectHost
	{
		private int _sine;

		private LowRangeVector Machine { get; } = machine;

		public void ConstructActorBase(uint instance, uint argument) => Machine.Call(0x007865E8).Ecx(instance).Arg(argument).Add();
		public void ConstructFromSpawnRecord(uint instance, uint record) => Machine.Call(0x00786848).Ecx(instance).Arg(record).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterFieldEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void SetColliderFlags(uint instance, int index, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(index).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, int index, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(index).Arg(bits).Add();

		public int ProbeVisibility(uint instance, uint center, uint radius)
		{
			Machine.Call(0x007BA468).Ecx(instance).Arg(center).Arg(radius).Add();
			return (int)HoverWord(Machine, "visible");
		}

		public int CheckPause()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)HoverWord(Machine, "pause");
		}

		public int TickStatusTimer(uint instance)
		{
			Machine.Call(0x007780A8).Ecx(instance).Add();
			return (int)HoverWord(Machine, "status");
		}

		public void BroadcastTargetProbe(uint instance, int mode) => Machine.Call(0x006946A8).Arg(instance).Arg(mode).Add();

		public float SineLookup(int angle)
		{
			Machine.Call(0x0082DCBC).Ecx((uint)angle).Add();
			uint[] values = HoverWords(Machine, "sine");
			return BitConverter.UInt32BitsToSingle(values[Math.Min(_sine++, values.Length - 1)]);
		}

		public void UpdateGravityAndGroundClamp(uint instance, float height, uint position) =>
			Machine.Call(0x00772B44).Ecx(instance).Arg(height).Arg(position).Add();

		public void MarkDestroyed(uint entity) => Machine.Call(0x00555974).Ecx(entity).Add();

		public void ApplyRecord(uint instance, Span<byte> record)
		{
			Machine.Call(0x00787710).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("applied").GetString()!).CopyTo(record);
		}

		public void PublishRecord(uint instance, ReadOnlySpan<byte> record) =>
			Machine.Call(0x007866B8).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();

		public void SpawnSimpleEffect(uint position, int sprite) =>
			Machine.Call(0x0050B510).Arg(position).Arg(sprite).Data(position, 12).Add();

		public int GetOperationMode()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)HoverWord(Machine, "mode");
		}

		public void PlaySound(int sound, uint position, int offset, int flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void ReleaseAttachedEffect(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(int angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx((uint)angle).Add();
		public void RotateX(int angle) => Machine.Call(0x0082E9E4).Ecx(0u).Edx((uint)angle).Add();
		public void RotateZ(int angle) => Machine.Call(0x00830C04).Ecx(0u).Edx((uint)angle).Add();
		public void Translate(float x, float y, float z) => Machine.Call(0x00830B74).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();

		public void ScaleByVector(float x, float y, float z) =>
			Machine.Call(0x00831290).Ecx(LowRangeCall.Stack).Data<float>([x, y, z]).Add();

		public void ScaleRows(float first, float second, float third) =>
			Machine.Call(0x0082FA0C).Ecx(0u).Arg(first).Arg(second).Arg(third).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();

		public void DirectionToAngles(uint direction, out int angleX, out int angleZ)
		{
			Machine.Call(0x007A8D98).Arg(direction).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(direction, 12).Add();
			uint[] angles = HoverWords(Machine, "angles");
			angleX = (int)angles[0];
			angleZ = (int)angles[1];
		}

		public void DisableFog() => Machine.Call(0x0082DBAC).Add();
		public void RestoreFog() => Machine.Call(0x0082DAB0).Add();
		public void DrawBlobShadow(int mode) => Machine.Call(0x0052D46C).Arg(mode).Add();

		public int TestMeleeHitbox(uint instance, uint attacker, float multiplier)
		{
			Machine.Call(0x00772E60).Ecx(instance).Arg(attacker).Arg(multiplier).Add();
			return (int)HoverWord(Machine, "hitbox");
		}

		public float ApplyAttackDamage(uint instance, uint attacker, float multiplier)
		{
			Machine.Call(0x007732B8).Ecx(instance).Arg(attacker).Arg(multiplier).Add();
			return BitConverter.UInt32BitsToSingle(HoverWord(Machine, "damage"));
		}

		public void SpawnTextPopup(ReadOnlySpan<byte> position, uint color, int size, uint text) =>
			Machine.Call(0x0078A468).Arg(LowRangeCall.Stack).Arg(color).Arg(size).Arg(text).Data(position).Add();
	}

	[Fact]
	public void HoverTriggerObject_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00618AE4_hover_trigger.json", 70, m =>
		{
			var host = new HoverTriggerHost(m);
			switch (m.Entry)
			{
				case 0x00618AE4: Assert.Equal(m.Eax, HoverTriggerObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00618C90: HoverTriggerObject.Draw(m.Ecx, m, host); break;
				case 0x00618E90: HoverTriggerObject.Step(m.Ecx, m, host); break;
				case 0x00619050: HoverTriggerObject.Collect(m.Ecx, m, host); break;
				case 0x00619198: HoverTriggerObject.StepClose(m.Ecx, m, host); break;
				case 0x006191D8: HoverTriggerObject.StepRetract(m.Ecx, m, host); break;
				case 0x00619210: HoverTriggerObject.StepSpin(m.Ecx, m, host); break;
				case 0x00619290: HoverTriggerObject.StepExtend(m.Ecx, m, host); break;
				case 0x00619350: HoverTriggerObject.StepOpen(m.Ecx, m, host); break;
				case 0x006193F8:
					float result = HoverTriggerObject.ReceiveMeleeHit(m.Ecx, m.Arg(0), m.Arg(1), m, host);
					Assert.Equal(HoverWord(m, "st0"), BitConverter.SingleToUInt32Bits(result));
					break;
				case 0x0061949C: HoverTriggerObject.InitializeTimingConstants(m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
