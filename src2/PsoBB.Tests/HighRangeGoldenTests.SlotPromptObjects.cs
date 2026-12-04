using System;
using System.Linq;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SlotPromptTestHost : RecordingObjectHost, ISlotPromptHost
	{
		private readonly ReplayedValues _values;
		private int _transforms;

		public SlotPromptTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		private uint[] NextTransform()
		{
			uint[] words = Machine.Vector.GetProperty("xform")[_transforms++].EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			return words;
		}

		public void DestroySlotPromptObject(uint instance) => Machine.Call(0x00668560).Ecx(instance).Add();
		public void ReleaseResource(uint resource) => Machine.Call(0x00829DE0).Ecx(resource).Add();
		public void FreeBlock(uint block) => Machine.Call(0x0082E960).Arg(block).Add();
		public void DeleteResource(uint resource, uint flags) => Machine.Call(0x004066A8).Ecx(resource).Arg(flags).Add();

		public uint GetControllerIndex()
		{
			Machine.Call(0x00694C6C).Add();
			return Return(0x00694C6C);
		}

		public uint IsButtonPressed(uint controller, uint mask)
		{
			Machine.Call(0x007C1160).Ecx(controller).Arg(mask).Add();
			return Return(0x007C1160);
		}

		public uint GetKeyboardProfile()
		{
			Machine.Call(0x00791B48).Add();
			return Return(0x00791B48);
		}

		public uint IsKeyboardActionPressed(uint profile, uint action)
		{
			Machine.Call(0x0078FD68).Ecx(profile).Arg(action).Add();
			return Return(0x0078FD68);
		}

		public void ConstructFieldEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void ConstructTaskBase(uint instance, uint parent, uint spawn) => Machine.Call(0x0066982C).Ecx(instance).Arg(parent).Arg(spawn).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x00668A44: return SlotPromptGlobals.IsConfirmPressed(Machine, this);
				case 0x00668A8C: return SlotPromptGlobals.IsConfirmPressedFor(arguments[0], Machine, this);
				case 0x00668C58: SlotPromptObject.Draw(instance, Machine, this); return 0;
				case 0x00668D9C: SlotPromptObject.ReleaseAllSlots(instance, Machine, this); return 0;
				case 0x00668DB8: SlotPromptObject.ReleaseSlot(instance, arguments[0], Machine, this); return 0;
				case 0x00668E20: SlotPromptObject.CreateSlot(instance, arguments[0], Machine, this); return 0;
				case 0x00669410: SlotPromptTaskObject.CreateWindow(instance, arguments[0], Machine, this); return 0;
				case 0x00669508: return SlotPromptTaskObject.IsPromptAvailable(instance, Machine, this);
				case 0x00669550: return SlotPromptBaseObject.IsPromptAvailable(instance, Machine, this);
				case 0x00669644: return SlotPromptTaskObject.ForwardShowEvent(instance, arguments[0], Machine, this);
				default:
					LowRangeCall call = Machine.Call(function).Ecx(instance);
					foreach (uint argument in arguments)
						call.Arg(argument);
					call.Add();
					return Return(function);
			}
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void ConstructCursor(uint cursor, uint position, uint owner, uint flag) => Machine.Call(0x006E83B0).Ecx(cursor).Arg(position).Arg(owner).Arg(flag).Add();

		public uint GetTableEntry(uint table, uint index)
		{
			Machine.Call(0x005B8610).Ecx(table).Arg(index).Add();
			return Return(0x005B8610);
		}

		public uint GetTableMotion(uint table, uint index)
		{
			Machine.Call(0x005B8638).Ecx(table).Arg(index).Add();
			return Return(0x005B8638);
		}

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Return(0x006DC358);
		}

		public uint FindPlayerInRange(uint instance, uint radiusBits, uint slot)
		{
			Machine.Call(0x00669A58).Ecx(instance).Arg(radiusBits).Arg(slot).Add();
			return Return(0x00669A58);
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Machine.Vector.GetProperty("ret0068D5A8")[(int)(slot & 0xF)].GetUInt32();
		}

		public uint IsPlayerExcluded(uint player)
		{
			Machine.Call(0x00689410).Ecx(player).Add();
			return Return(0x00689410);
		}

		public uint IsPlayerBlocked(uint player)
		{
			Machine.Call(0x00689428).Ecx(player).Add();
			return Return(0x00689428);
		}

		public uint IsPlayerActive(uint player)
		{
			Machine.Call(0x0068C0B4).Ecx(player).Add();
			return Return(0x0068C0B4);
		}

		public uint GetPlayerController(uint player)
		{
			Machine.Call(0x00694780).Ecx(player).Add();
			return Return(0x00694780);
		}

		public void ApplyPlayerChoice(uint playerId, uint destination, uint value) => Machine.Call(0x0069B184).Arg(playerId).Arg(destination).Arg(value).Add();

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Return(0x0078EA50));
		}

		public void ReleaseWindow(uint window) => Machine.Call(0x007127B0).Ecx(window).Add();

		public uint TestSlot(uint slot)
		{
			Machine.Call(0x00716BA0).Arg(slot).Add();
			return Return(0x00716BA0);
		}

		public void FlushInterface(uint value) => Machine.Call(0x00791748).Arg(value).Add();

		public uint GetWindowRecord(uint id)
		{
			Machine.Call(0x0073EC50).Arg(id).Add();
			return Return(0x0073EC50);
		}

		public uint CreateWindow(uint record, uint count, uint value)
		{
			Machine.Call(0x007354FC).Arg(record).Arg(count).Arg(value).Add();
			return Return(0x007354FC);
		}

		public uint GetText(uint group, uint index)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(index).Add();
			return Return(0x00792FE8);
		}

		public void SetWindowText(uint window, uint text, uint first, uint second, uint third) =>
			Machine.Call(0x00735DB8).Ecx(window).Arg(text).Arg(first).Arg(second).Arg(third).Add();

		public void ShowWindow(uint window) => Machine.Call(0x0073608C).Ecx(window).Add();
		public void LayoutWindow(uint window) => Machine.Call(0x00736458).Ecx(window).Add();

		public uint GetClientMode()
		{
			Machine.Call(0x0078B1C4).Add();
			return Return(0x0078B1C4);
		}

		public uint GetEventGroup(uint value)
		{
			Machine.Call(0x0080C2DC).Arg(value).Add();
			return Return(0x0080C2DC);
		}

		public uint GetGroupText(uint group)
		{
			Machine.Call(0x0079313C).Arg(group).Add();
			return Return(0x0079313C);
		}

		public uint GetEventRecord(uint id)
		{
			Machine.Call(0x0080C2A4).Arg(id).Add();
			return Return(0x0080C2A4);
		}

		public void StoreEventRecord(uint table, uint id, uint record) => Machine.Call(0x00815590).Ecx(table).Arg(id).Arg(record).Add();
		public void RequestSceneRefresh() => Machine.Call(0x007A6114).Add();
		public void NotifySlot(uint slot) => Machine.Call(0x00717F08).Arg(slot).Add();
		public void NotifyEvent(uint id) => Machine.Call(0x007B41F4).Arg(id).Add();
		public void SendPlayerEvent(uint player, uint id) => Machine.Call(0x00692398).Ecx(player).Arg(id).Add();

		public uint PlaySound(uint kind, uint first, uint second, uint third)
		{
			Machine.Call(0x00814298).Arg(kind).Arg(first).Arg(second).Arg(third).Add();
			return Return(0x00814298);
		}

		public void ConstructWindowCursor(uint cursor, uint position, uint sizeBits) => Machine.Call(0x00640FB4).Ecx(cursor).Arg(position).Arg(sizeBits).Add();
		public void Trace(uint first, uint second) => Machine.Call(0x0061CDB0).Arg(first).Arg(second).Add();

		public void TraceSegment(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second) =>
			Machine.Call(0x0061CDB0).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(0xFFFF0000u).Arg(0xFFFF0000u).Data(first).Data(second).Add();

		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformPoint(uint point, uint destination)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(destination).Data(point, 12).Add();
			uint[] result = NextTransform();
			for (uint k = 0; k < 3; k++)
				Machine.WriteUInt32(destination + 4 * k, result[k]);
		}

		public void TransformLocalPoint(Span<uint> point)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(LowRangeCall.Stack).Data((ReadOnlySpan<uint>)point).Add();
			uint[] result = NextTransform();
			for (int k = 0; k < 3; k++)
				point[k] = result[k];
		}

		public void SelectModel(uint model) => Machine.Call(0x00829CC8).Ecx(model).Add();
		public void BeginNodeDraw() => Machine.Call(0x00835068).Add();
		public void DrawNode(uint node) => Machine.Call(0x00835090).Ecx(node).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void DrawMotionFrame(uint model, uint motion, uint frameBits) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frameBits).Add();
		public void EnableRenderState() => Machine.Call(0x0082DAB0).Add();
		public void EndNodeDraw() => Machine.Call(0x00835078).Add();
	}

	[Fact]
	public void SlotPromptDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00668918_slot_prompt_destructors.json", 16, m =>
		{
			var host = new SlotPromptTestHost(m);
			switch (m.Entry)
			{
				case 0x00668918: SlotPromptDestructors.DeleteFirst(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066893C: SlotPromptDestructors.DestroyFirst(m.Ecx, m, host); break;
				case 0x0066898C: SlotPromptDestructors.DeleteSecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x006689B0: SlotPromptDestructors.DestroySecond(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SlotPromptInput_MatchUnicornGolden() =>
		LowRangeVector.Replay("00668A00_slot_prompt_input.json", 29, m =>
		{
			var host = new SlotPromptTestHost(m);
			switch (m.Entry)
			{
				case 0x00668A00: SlotPromptGlobals.Release(m, host); break;
				case 0x00668A44: Assert.Equal(m.Eax, SlotPromptGlobals.IsConfirmPressed(m, host)); break;
				case 0x00668A8C: Assert.Equal(m.Eax, SlotPromptGlobals.IsConfirmPressedFor(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SlotPromptObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00668AD8_slot_prompt_object.json", 47, m =>
		{
			var host = new SlotPromptTestHost(m);
			switch (m.Entry)
			{
				case 0x00668B74: Assert.Equal(m.Eax, SlotPromptBaseObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00668AD8: Assert.Equal(m.Eax, SlotPromptObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00668C58: SlotPromptObject.Draw(m.Ecx, m, host); break;
				case 0x00668D9C: SlotPromptObject.ReleaseAllSlots(m.Ecx, m, host); break;
				case 0x00668DB8: SlotPromptObject.ReleaseSlot(m.Ecx, m.Arg(0), m, host); break;
				case 0x00668E20: SlotPromptObject.CreateSlot(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SlotPromptTimedObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00668EC8_slot_prompt_timed.json", 27, m =>
		{
			var host = new SlotPromptTestHost(m);
			switch (m.Entry)
			{
				case 0x00668EC8: Assert.Equal(m.Eax, SlotPromptTimedObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00668FFC: SlotPromptTimedObject.Update(m.Ecx, m, host); break;
				case 0x00669394: SlotPromptTimedObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Theory]
	[InlineData("00669048_slot_prompt_selection_single.json", 30)]
	[InlineData("00669048_slot_prompt_selection_each.json", 14)]
	[InlineData("00669048_slot_prompt_selection_radius.json", 17)]
	public void SlotPromptSelection_MatchUnicornGolden(string fixture, int count) =>
		LowRangeVector.Replay(fixture, count, m =>
		{
			var host = new SlotPromptTestHost(m);
			switch (m.Entry)
			{
				case 0x00669048: SlotPromptTimedObject.UpdateSelection(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SlotPromptTaskObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00669410_slot_prompt_task.json", 70, m =>
		{
			var host = new SlotPromptTestHost(m);
			switch (m.Entry)
			{
				case 0x00669410: SlotPromptTaskObject.CreateWindow(m.Ecx, m.Arg(0), m, host); break;
				case 0x00669508: Assert.Equal(m.Eax, SlotPromptTaskObject.IsPromptAvailable(m.Ecx, m, host)); break;
				case 0x00669550: Assert.Equal(m.Eax, SlotPromptBaseObject.IsPromptAvailable(m.Ecx, m, host)); break;
				case 0x006695DC: SlotPromptTaskObject.HandleEvent(m.Arg(0), m, host); break;
				case 0x00669644: Assert.Equal(m.Eax, SlotPromptTaskObject.ForwardShowEvent(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00669650: Assert.Equal(m.Eax, SlotPromptTaskObject.ShowEvent(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006696A4: Assert.Equal(m.Eax, SlotPromptTaskObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
