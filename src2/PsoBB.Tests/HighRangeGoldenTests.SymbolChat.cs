using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SymbolChatSwitchHost(LowRangeVector machine) : ISymbolChatSwitchHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void ConstructEntityBase(uint instance, uint parent) => machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetSwitchFlag(uint flag)
		{
			machine.Call(0x00816EEC).Arg(flag).Add();
			return _values.Next("flags");
		}

		public void SetAreaSwitchFlag(uint flag, int area) => machine.Call(0x00816DF0).Arg(flag).Arg(area).Add();
		public void ClearAreaSwitchFlag(uint flag, int area) => machine.Call(0x00816E78).Arg(flag).Arg(area).Add();

		public uint GetAreaSwitchFlag(uint flag, int area)
		{
			machine.Call(0x00816F04).Arg(flag).Arg(area).Add();
			return _values.Next("area_flags");
		}

		public void SendSubcommand(ReadOnlySpan<byte> record) =>
			machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record[..2]).Data(record[4..9]).Add();

		public void PlaySound(int sound) => machine.Call(0x00814298).Arg(sound).Arg(0u).Arg(0u).Arg(0u).Add();
		public void PlayObjectSound(int sound, uint instance) => machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(0u).Arg(0u).Arg(0u).Add();

		public int IsDebugEnabled()
		{
			machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public void ShowRange(uint position, float radius, ReadOnlySpan<float> color) =>
			machine.Call(0x0061CDB0).Arg(position).Arg(radius).Arg(LowRangeCall.Stack).Data(color).Add();
	}

	[Fact]
	public void SymbolChatSwitch_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00639440_symbol_chat_switch.json", 254, m =>
		{
			var host = new SymbolChatSwitchHost(m);
			switch (m.Entry)
			{
				case 0x00639440: Assert.Equal(m.Eax, SymbolChatSwitchObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006395E4: SymbolChatSwitchObject.ApplyFlagRecord(m.Arg(0), m, host); break;
				case 0x006396B0: SymbolChatSwitchObject.Update(m.Ecx, m, host); break;
				case 0x00639898: SymbolChatSwitchObject.DrawDebugRange(m.Ecx, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class SymbolChatCollisionHost : RecordingObjectHost, ISymbolChatCollisionHost
	{
		private readonly ReplayedValues _values;

		public SymbolChatCollisionHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("allocation");
		}

		public void ConstructFieldBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeCollisionState(uint instance, uint state) => Machine.Call(0x00771160).Ecx(instance).Arg(state).Data(state, 0x24).Add();

		public uint LookupEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("entities");
		}

		public float DistanceSquaredXZ(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return _values.Next("flags");
		}

		public void StartSymbolChat(uint entityId, uint entry, int count, uint slot) =>
			Machine.Call(0x00718554).Arg(entityId).Arg(entry).Arg(count).Arg(slot).Add();

		public float SquareRoot(float value)
		{
			Machine.Call(0x0082DC9C).Arg(value).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("roots"));
		}

		public int IsDebugEnabled()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public void ShowRange(uint position, float radius, ReadOnlySpan<float> color) =>
			Machine.Call(0x0061CDB0).Arg(position).Arg(radius).Arg(LowRangeCall.Stack).Data(color).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("news");
		}

		public uint ResolveResource(uint name)
		{
			Machine.Call(0x005B9554).Arg(name).Add();
			return _values.Next("files");
		}

		public void DecompressPrs(uint source, uint destination) => Machine.Call(0x00788154).Arg(source).Arg(destination).Add();
		public void ReleaseResource(uint data) => Machine.Call(0x0082E960).Arg(data).Add();
		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
	}

	[Fact]
	public void SymbolChatCollision_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006398E8_symbol_chat_collision.json", 131, m =>
		{
			var host = new SymbolChatCollisionHost(m);
			switch (m.Entry)
			{
				case 0x006398E8: SymbolChatCollisionObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063990C: SymbolChatCollisionObject.Destroy(m.Ecx, m, host); break;
				case 0x00639974: SymbolChatCollisionObject.ReleaseTable(m, host); break;
				case 0x00639DD4: SymbolChatCollisionObject.LoadTable(m, host); break;
				case 0x00639D78: SymbolChatCollisionObject.DrawDebugRange(m.Ecx, m, host); break;
				case 0x0063998C: Assert.Equal(m.Eax, SymbolChatCollisionObject.Create(m.Arg(0), m, host)); break;
				case 0x00639C70: SymbolChatCollisionObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class SymbolChatModelHost(LowRangeVector machine) : ISymbolChatModelHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void ConstructFieldBase(uint instance, uint parent) => machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void DestroyFieldBase(uint instance) => machine.Call(0x00770660).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA468:
					machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("checks");
				case 0x0063A3D8:
				case 0x0063A3BC:
				case 0x0063A2F8:
				case 0x0063A270:
				case 0x0061CDB0:
					machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x0063A208:
					return SymbolChatModelObject.HasFlaggedTeammate(instance, machine, this);
				case 0x0063A1E8:
					SymbolChatModelObject.SpawnEffects(instance, this);
					return 0;
				case 0x00639E90:
					SymbolChatModelObject.MarkEntityState(instance, arguments[0], machine, this);
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetMotionId(uint instance)
		{
			machine.Call(0x00770738).Ecx(instance).Add();
			return _values.Next("motions");
		}

		public int IsDebugEnabled()
		{
			machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public uint IsPartyWarping()
		{
			machine.Call(0x0067E408).Add();
			return _values.Next("warping");
		}

		public void PushMatrix() => machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model, uint first, uint second) => machine.Call(0x0083046C).Arg(model).Arg(first).Arg(second).Add();
		public void DrawStillModel(uint model) => machine.Call(0x0082E1E8).Arg(model).Add();
		public void SpawnSimpleEffect(uint position, uint sprite) => machine.Call(0x0050B510).Arg(position).Arg(sprite).Data(position, 12).Add();

		public uint LookupPlayer(uint slot)
		{
			machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("players");
		}

		public uint GetEntityTag(uint instance)
		{
			machine.Call(0x007BA980).Ecx(instance).Add();
			return _values.Next("tags");
		}

		public void CommitPlayerState(uint player) => machine.Call(0x00685514).Ecx(player).Add();
		public void SubmitEntityRecord(ReadOnlySpan<byte> record) => machine.Call(0x007B5038).Arg(LowRangeCall.Stack).Data(record).Add();
		public void NotifyObject(uint instance) => machine.Call(0x008113BC).Arg(instance).Add();
	}

	private static void ReplaySymbolChatModel(string fixture, int count) =>
		LowRangeVector.Replay(fixture, count, m =>
		{
			var host = new SymbolChatModelHost(m);
			switch (m.Entry)
			{
				case 0x00639E50: SymbolChatModelObject.HandleMessage(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00639E90: SymbolChatModelObject.MarkEntityState(m.Ecx, m.Arg(0), m, host); break;
				case 0x00639FA0: SymbolChatModelObject.RequestMotion(m.Ecx, m.Arg(0), m, host); break;
				case 0x00639FCC: SymbolChatModelObject.RequestMotionWithParameters(m.Ecx, m.Arg(0), m, host); break;
				case 0x00639FF8: Assert.Equal(m.Eax, SymbolChatModelObject.IsNotMotionWithThreeParameters(m.Ecx, m.Arg(0), host)); break;
				case 0x0063A00C: Assert.Equal(m.Eax, SymbolChatModelObject.IsNotMotionWithOneParameter(m.Ecx, m.Arg(0), host)); break;
				case 0x0063A020: Assert.Equal(m.Eax, SymbolChatModelObject.IsNotMotionWithTwoParameters(m.Ecx, m.Arg(0), host)); break;
				case 0x0063A034: SymbolChatModelObject.Update(m.Ecx, m, host); break;
				case 0x0063A0C8: SymbolChatModelObject.Draw(m.Ecx, m, host); break;
				case 0x0063A148: SymbolChatModelObject.Destroy(m.Ecx, m, host); break;
				case 0x0063A198: Assert.Equal(m.Eax, SymbolChatModelObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063A1E8: SymbolChatModelObject.SpawnEffects(m.Ecx, host); break;
				case 0x0063A208: Assert.Equal(m.Eax, SymbolChatModelObject.HasFlaggedTeammate(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SymbolChatModel_MatchesUnicornGolden() => ReplaySymbolChatModel("00639E50_symbol_chat_model.json", 106);

	[Fact]
	public void SymbolChatModelMark_MatchesUnicornGolden() => ReplaySymbolChatModel("00639E90_symbol_chat_model_mark.json", 58);

	[Fact]
	public void SymbolChatModelStep_MatchesUnicornGolden() => ReplaySymbolChatModel("0063A034_symbol_chat_model_step.json", 28);
}
