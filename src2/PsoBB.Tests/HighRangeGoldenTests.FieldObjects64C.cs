using System;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FieldObjects64CHost(LowRangeVector machine) : RecordingObjectHost(machine), IFieldObjects64CHost
	{
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("allocations");
		}

		private void ApplyStores(uint ident)
		{
			if (Machine.Vector.TryGetProperty("stores", out JsonElement stores) && stores.TryGetProperty($"{ident:x8}", out JsonElement writes))
				foreach (JsonElement write in writes.EnumerateArray())
					Machine.WriteUInt32(write[0].GetUInt32(), write[1].GetUInt32());
		}

		public void TraceThree(uint channel, uint format, uint value) => Machine.Call(0x0061CDB0).Arg(channel).Arg(format).Arg(value).Add();
		public void TraceTwo(uint channel, uint format) => Machine.Call(0x0061CDB0).Arg(channel).Arg(format).Add();
		public void TraceThis(uint instance) => Machine.Call(0x0061CDB0).Ecx(instance).Add();
		public void ReleaseHeldObject1CC(uint held) => Machine.Call(0x0073D160).Ecx(held).Add();
		public void ReleaseHeldObject(uint held) => Machine.Call(0x007127B0).Ecx(held).Add();
		public void BeginPlayerScope(uint playerIndex) => Machine.Call(0x00718048).Arg(playerIndex).Add();
		public void FlushPlayerScope() => Machine.Call(0x00717D48).Add();
		public void EndPlayerScope(uint playerIndex) => Machine.Call(0x00717ED8).Arg(playerIndex).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("player");
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distance"));
		}

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distance"));
		}

		public void ApplyPlayerValue(uint player, int value) => Machine.Call(0x006854A8).Ecx(player).Arg(value).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			ApplyStores(function);
			return _values.Next($"call_{function:X8}");
		}

		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void BeginModelOverlay() => Machine.Call(0x0082DBAC).Add();
		public void EndModelOverlay() => Machine.Call(0x0082DAB0).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void ApplyModelDrawFlags(uint record, uint flags) => Machine.Call(0x00830DF8).Ecx(record).Edx(flags).Add();

		public void PrepareHeldDraw()
		{
			Machine.Call(0x00835F78).Ecx(0u).Add();
			ApplyStores(0x00835F78);
		}

		public void FinishHeldDraw() => Machine.Call(0x0083603C).Add();

		public uint GetModelSetEntry(uint set, int index)
		{
			Machine.Call(0x005B8610).Ecx(set).Arg(index).Add();
			return _values.Next("model_entry");
		}

		public void ConstructModelSet(uint set, uint count, uint source, uint first, uint second, uint third) =>
			Machine.Call(0x005B7A84).Ecx(set).Arg(count).Arg(source).Arg(first).Arg(second).Arg(third).Add();

		public uint CreateEntryPlayer(int kind, uint model, uint word)
		{
			Machine.Call(0x0066F3D4).Arg(kind).Arg(model).Arg(word).Add();
			return _values.Next("entry_player");
		}

		public uint LoadTextureList(uint record)
		{
			Machine.Call(0x008009DC).Arg(record).Add();
			return _values.Next("texture_list");
		}

		public uint AllocateWithOperatorNew(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocations");
		}

		public uint GetOperationMode()
		{
			Machine.Call(0x00807AC0).Add();
			return _values.Next("mode");
		}

		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
		public void FreeTextureList(uint list) => Machine.Call(0x0082E960).Arg(list).Add();
		public void DeleteModelSet(uint set, int flags) => Machine.Call(0x004066A8).Ecx(set).Arg(flags).Add();
		public void RefreshResourceSlot(uint slot, uint size, uint first, uint mode) => Machine.Call(0x0081A2B0).Arg(slot).Arg(size).Arg(first).Arg(mode).Add();
		public void DestroyFieldObjectBase(uint instance) => Machine.Call(0x0065FDA0).Ecx(instance).Add();
		public void StepFieldObjectBase(uint instance) => Machine.Call(0x0065FDF0).Ecx(instance).Add();
		public void ResetFieldObjectBase(uint instance) => Machine.Call(0x0065FEEC).Ecx(instance).Add();
		public void ConstructFieldObjectBase(uint instance, uint parent, uint spawn) => Machine.Call(0x0065FE18).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void InitializeColliderRecord(uint instance, uint record, int count) =>
			Machine.Call(0x007B9A88).Ecx(instance).Arg(record).Arg(count).Data(record, 0x2C).Add();

		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void ApplyEntityLock(uint instance, int value) => Machine.Call(0x006946A8).Arg(instance).Arg(value).Add();
		public void DestroyFadeMember(uint member) => Machine.Call(0x006111BC).Ecx(member).Add();
		public void StepFadeMember(uint member) => Machine.Call(0x0061132C).Ecx(member).Add();

		public uint FadeMemberContains(uint member, uint point)
		{
			Machine.Call(0x006113A0).Ecx(member).Arg(point).Add();
			return _values.Next("contains");
		}

		public uint FadeMemberVisible(uint member)
		{
			Machine.Call(0x00611374).Ecx(member).Add();
			return _values.Next("visible");
		}

		public void ProcessPositionBlock(ReadOnlySpan<uint> vector) => Machine.Call(0x0083DDC4).Arg(LowRangeCall.Stack).Data(vector).Add();
		public void DestroyFadeHolderBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
	}

	[Fact]
	public void FieldObjects64CPropActor_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064CB44_prop_actor_helpers.json", 104, m =>
		{
			var host = new FieldObjects64CHost(m);
			switch (m.Entry)
			{
				case 0x0064CB44: PropActorHelpers.ReleaseHeldObjects(m.Ecx, m, host); break;
				case 0x0064CBB4: Assert.Equal(m.Eax, PropActorHelpers.FindPlayerWithin(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host)); break;
				case 0x0064CC10: PropActorHelpers.MarkPlayer(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064CC4C: PropActorHelpers.Draw(m.Ecx, m, host); break;
				case 0x0064CD10: PropActorHelpers.SelectSlot(m.Ecx, m, host); break;
				case 0x0064CD74: PropActorHelpers.ResetTuning(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldObjects64CToggleLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064CD94_toggle_prop_lifecycle.json", 40, m =>
		{
			var host = new FieldObjects64CHost(m);
			switch (m.Entry)
			{
				case 0x0064CD94: ToggleModelProp.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064CDB8: ToggleModelProp.Destroy(m.Ecx, m, host); break;
				case 0x0064D080: Assert.Equal(m.Eax, ToggleModelProp.Create(m.Arg(0), m, host)); break;
				case 0x0064D0FC: Assert.Equal(m.Eax, ToggleModelProp.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0064D210: ToggleModelProp.ResetTuning(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldObjects64CToggleStepsDraws_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064CE20_toggle_prop_steps_draws.json", 63, m =>
		{
			var host = new FieldObjects64CHost(m);
			switch (m.Entry)
			{
				case 0x0064CE20: ToggleModelProp.StepTraced(m.Ecx, m, host); break;
				case 0x0064CE54: ToggleModelProp.StepBase(m.Ecx, m, host); break;
				case 0x0064CE74: ToggleModelProp.DrawGated(m.Ecx, m, host); break;
				case 0x0064CE98: ToggleModelProp.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldObjects64CToggleResources_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064CFC0_toggle_prop_resources.json", 45, m =>
		{
			var host = new FieldObjects64CHost(m);
			switch (m.Entry)
			{
				case 0x0064CFC0: ToggleModelProp.Reinitialize(m.Ecx, m, host); break;
				case 0x0064D010: ToggleModelProp.ReleaseSharedResources(m, host); break;
				case 0x0064D230: ToggleModelProp.LoadSharedResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldObjects64CFadeHolders_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064D3C8_ambient_fade_holders.json", 82, m =>
		{
			var host = new FieldObjects64CHost(m);
			switch (m.Entry)
			{
				case 0x0064D3C8: AmbientFadeHolder.DeletingDestroyB30A60(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064D3EC: AmbientFadeHolder.DestroyB30A60(m.Ecx, m, host); break;
				case 0x0064D474: AmbientFadeHolder.DeletingDestroyB30BC0(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064D498: AmbientFadeHolder.DestroyB30BC0(m.Ecx, m, host); break;
				case 0x0064D520: AmbientFadeHolder.DeletingDestroyB30D20(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064D544: AmbientFadeHolder.DestroyB30D20(m.Ecx, m, host); break;
				case 0x0064D5CC: AmbientFadeHolder.DeletingDestroyB30E80(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064D5F0: AmbientFadeHolder.DestroyB30E80(m.Ecx, m, host); break;
				case 0x0064D678: AmbientFadeHolder.DeletingDestroyB30900(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064D69C: AmbientFadeHolder.DestroyB30900(m.Ecx, m, host); break;
				case 0x0064D824: AmbientFadeHolder.Step(m.Ecx, m, host); break;
				case 0x0064D840: AmbientFadeHolder.Update(m.Ecx, m, host); break;
				case 0x0064D8C8: AmbientFadeHolder.RequestLock(m.Ecx, m, host); break;
				case 0x0064D8EC: AmbientFadeHolder.UpdateRangeFlag(m.Ecx, m, host); break;
				case 0x0064D978: Assert.Equal(m.Eax, AmbientFadeHolder.IsWithinRadius(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldObjects64CResourceSlots_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064D724_stage_resource_slots.json", 40, m =>
		{
			var host = new FieldObjects64CHost(m);
			switch (m.Entry)
			{
				case 0x0064D724: StageResourceSlots.ReleaseFirstPair(m, host); break;
				case 0x0064D7A4: StageResourceSlots.ReleaseSecondPair(m, host); break;
				case 0x0064D770: StageResourceSlots.RefreshFirstSlot(m.Arg(0), m.Arg(1), m, host); break;
				case 0x0064D7F0: StageResourceSlots.RefreshSecondSlot(m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
