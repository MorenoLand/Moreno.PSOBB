using System;
using System.Linq;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerLinkedModelEntityTestHost : RecordingObjectHost, IPlayerLinkedModelEntityHost
	{
		private readonly ReplayedValues _values;

		public PlayerLinkedModelEntityTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public uint GetPlayer(uint playerId)
		{
			Machine.Call(0x0068D5A8).Arg(playerId).Add();
			return Next(0x0068D5A8);
		}

		public void ResetSlotModel(uint slot) => Machine.Call(0x00736578).Ecx(slot).Add();

		public uint GetModelEntry(uint model)
		{
			Machine.Call(0x0080C2DC).Arg(model).Add();
			return Next(0x0080C2DC);
		}

		public uint ResolveModelEntry(uint entry)
		{
			Machine.Call(0x0079313C).Arg(entry).Add();
			return Next(0x0079313C);
		}

		public void AssignSlotModel(uint slot, uint model, uint mode, uint first, uint second) =>
			Machine.Call(0x00735DB8).Ecx(slot).Arg(model).Arg(mode).Arg(first).Arg(second).Add();

		public void RefreshSlotModelFirst(uint slot) => Machine.Call(0x0073608C).Ecx(slot).Add();

		public void RefreshSlotModelSecond(uint slot) => Machine.Call(0x00736458).Ecx(slot).Add();

		public uint GetSlotModelKind(uint kind)
		{
			Machine.Call(0x0073EC50).Arg(kind).Add();
			return Next(0x0073EC50);
		}

		public uint CreateSlotModel(uint kind, uint flag)
		{
			Machine.Call(0x00735708).Arg(kind).Arg(flag).Add();
			return Next(0x00735708);
		}

		public void SendEntityMessage(uint code, uint source, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(code).Arg(source).Arg(position).Arg(first).Arg(second).Add();

		public void ConstructLinkedEffect(uint instance, uint position, uint playerId, uint taskList) =>
			Machine.Call(0x006E915C).Ecx(instance).Arg(position).Arg(playerId).Arg(taskList).Add();

		public uint IsStateBlockActive(uint stateBlock)
		{
			Machine.Call(0x006E839C).Ecx(stateBlock).Add();
			return Next(0x006E839C);
		}

		public uint IsEntityInRange(uint instance, uint range)
		{
			Machine.Call(0x0066EAD8).Ecx(instance).Arg(range).Add();
			return Next(0x0066EAD8);
		}

		public uint IsPlayerBusy(uint player)
		{
			Machine.Call(0x00689410).Ecx(player).Add();
			return Next(0x00689410);
		}

		public uint GetPlayerControllerIndex(uint player)
		{
			Machine.Call(0x00694780).Ecx(player).Add();
			return Next(0x00694780);
		}

		public uint PadButtonPressed(uint pad, uint mask)
		{
			Machine.Call(0x007C1160).Ecx(pad).Arg(mask).Add();
			return Next(0x007C1160);
		}

		public uint GetGameMode()
		{
			Machine.Call(0x007A61A4).Add();
			return Next(0x007A61A4);
		}

		public void ComputePointFromPosition(uint position, Span<uint> result, uint scale)
		{
			Machine.Call(0x006EA73C).Arg(position).Arg(LowRangeCall.Stack).Arg(scale).Add();
			uint[] point = Machine.Vector.GetProperty("point").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			point.CopyTo(result);
		}

		public void HandlePoint(ReadOnlySpan<uint> point, uint code) => Machine.Call(0x0050B510).Arg(LowRangeCall.Stack).Arg(code).Data(point).Add();

		public void ApplyToPlayer(uint player, uint value) => Machine.Call(0x006854A8).Ecx(player).Arg(value).Add();

		public void ReportCode(uint code, uint first, uint second, uint third) => Machine.Call(0x00814298).Arg(code).Arg(first).Arg(second).Arg(third).Add();

		public void OnActivated() => Machine.Call(0x00717F74).Add();

		public void OnDeactivated() => Machine.Call(0x00717F38).Add();

		public uint GetSecondModelEntry(uint model)
		{
			Machine.Call(0x0080C2A4).Arg(model).Add();
			return Next(0x0080C2A4);
		}

		public void RegisterModelEntry(uint table, uint model, uint entry) => Machine.Call(0x00815590).Ecx(table).Arg(model).Arg(entry).Add();

		public void NotifyModelRegistered() => Machine.Call(0x007A6114).Add();

		public void SetPlayerLink(uint player, uint value) => Machine.Call(0x00692398).Ecx(player).Arg(value).Add();

		public void ApplyPlayerWord(uint player, uint value) => Machine.Call(0x007BA924).Ecx(player).Arg(value).Add();

		public void SetStateBlockOwner(uint stateBlock, uint playerId) => Machine.Call(0x006E8388).Ecx(stateBlock).Arg(playerId).Add();

		public void FinishStateBlock(uint stateBlock) => Machine.Call(0x006E90B8).Ecx(stateBlock).Add();
	}

	[Fact]
	public void PlayerLinkedModelEntitySlots_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066E3BC_player_linked_slots.json", 21, m =>
		{
			if (m.Entry != 0x0066E3BC)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			PlayerLinkedModelEntityObject.Update(m.Ecx, m, new PlayerLinkedModelEntityTestHost(m));
		});

	[Fact]
	public void PlayerLinkedModelEntityActive_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066E3BC_player_linked_active.json", 30, m =>
		{
			if (m.Entry != 0x0066E3BC)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			PlayerLinkedModelEntityObject.Update(m.Ecx, m, new PlayerLinkedModelEntityTestHost(m));
		});
}
