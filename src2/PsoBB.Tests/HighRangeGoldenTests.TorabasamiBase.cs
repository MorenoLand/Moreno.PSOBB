using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class TorabasamiBaseTestHost(LowRangeVector machine) : RecordingObjectHost(machine), ITorabasamiBaseHost
	{
		private readonly Dictionary<string, int> _next = [];

		public uint Next(string name)
		{
			if (!Machine.Vector.TryGetProperty(name, out JsonElement element))
				return 0;
			uint[] values = element.ValueKind == JsonValueKind.Array ? element.EnumerateArray().Select(e => e.GetUInt32()).ToArray() : [element.GetUInt32()];
			if (values.Length == 0)
				return 0;
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return function switch
			{
				0x007BA468 => Next("visible"),
				0x0063B3B4 or 0x0063BE8C or 0x00640500 or 0x00640600 => Next("virtual"),
				_ => 0,
			};
		}

		public void ConstructObjectBase(uint instance, uint parent) => Machine.Call(0x0063A198).Ecx(instance).Arg(parent).Add();
		public void DestroyObjectBase(uint instance) => Machine.Call(0x0063A148).Ecx(instance).Add();
		public void DestroyDerivedObject(uint instance) => Machine.Call(0x0063B564).Ecx(instance).Add();
		public void UpdatePartInactive(uint instance) => Machine.Call(0x0063DCD0).Ecx(instance).Add();
		public void FinishBaseSetup(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("allocation");
		}

		public void ConstructArchive(uint archive, uint kind, uint descriptor) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(0u).Arg(0u).Arg(0u).Add();

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next("model");
		}

		public uint FindNode(uint model, uint id)
		{
			Machine.Call(0x0078E9B0).Arg(model).Arg(id).Add();
			return Next("node");
		}

		public uint CreateEffect(uint kind, uint node, uint variant)
		{
			Machine.Call(0x0066F3D4).Arg(kind).Arg(node).Arg(variant).Add();
			return Next("effect");
		}

		public int GetCurrentArea()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)Next("area");
		}

		public uint GetAttachedObject(uint instance)
		{
			Machine.Call(0x00770738).Ecx(instance).Add();
			return Next("attached");
		}

		public void SetAttachedObject(uint instance, uint target) => Machine.Call(0x007706B0).Ecx(instance).Arg(target).Add();
		public void RefreshAttachment(uint instance, int value) => Machine.Call(0x006946A8).Arg(instance).Arg(value).Add();

		public uint FindTarget(uint instance, uint value, uint flag)
		{
			Machine.Call(0x007714CC).Ecx(instance).Arg(value).Arg(flag).Add();
			return Next("target");
		}

		public uint GetPlayer(uint id)
		{
			Machine.Call(0x0068D5A8).Arg(id).Add();
			return Next("player");
		}

		public void ActivatePlayer(uint player) => Machine.Call(0x00685514).Ecx(player).Add();

		public float HorizontalDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next("distance"));
		}

		public void ApplyHit(uint target, uint position, float radius, uint delay, ushort flags) =>
			Machine.Call(0x006937C8).Ecx(target).Arg(position).Arg(radius).Arg(delay).Add();

		public void StartEvent(uint id, uint source, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(id).Arg(source).Arg(position).Arg(first).Arg(second).Add();

		public uint ReadSceneGlobal()
		{
			Machine.Call(0x00482A10).Add();
			return Next("scene");
		}

		public uint ClaimForScene(uint instance)
		{
			Machine.Call(0x00506798).Arg(instance).Add();
			return Next("claim");
		}

		public void SelectDrawPass(uint pass) => Machine.Call(0x007A94A0).Arg(pass).Add();
		public void RestoreDrawPass() => Machine.Call(0x007A94B0).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void TranslateByComponents(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void SetRenderParameters(uint first, uint second) => Machine.Call(0x0050212C).Arg(first).Arg(second).Add();
		public void PushRenderOverride(uint id) => Machine.Call(0x005022DC).Arg(id).Add();
		public void PopRenderOverride() => Machine.Call(0x005022A0).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModelNode(uint node) => Machine.Call(0x008321D8).Arg(node).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void BeginMotionDraw() => Machine.Call(0x00835F78).Add();
		public void EndMotionDraw() => Machine.Call(0x0083603C).Add();
		public void BeginModelDraw() => Machine.Call(0x00835068).Add();
		public void EndModelDraw() => Machine.Call(0x00835078).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();
		public void SetDrawCallback(uint callback) => Machine.Call(0x0083A308).Arg(callback).Add();
	}

	private static TorabasamiBaseTestHost NewTorabasamiHost(LowRangeVector machine)
	{
		var host = new TorabasamiBaseTestHost(machine);
		host.Allocated = host.Next("allocation");
		return host;
	}

	[Fact]
	public void TorabasamiDerived_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063BF48_torabasami_derived.json", 147, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			switch (m.Entry)
			{
				case 0x0063BF48: TorabasamiDerivedObject.StoreLevel(m.Ecx, m); break;
				case 0x0063CCD8: TorabasamiDerivedObject.DeletingDestroy(m.Ecx, m.Arg(0), host); break;
				case 0x0063CCAC: Assert.Equal(m.Eax, TorabasamiDerivedObject.ForwardWithUnitScale(m.Ecx, m, host)); break;
				case 0x0063CCBC: Assert.Equal(m.Eax, TorabasamiDerivedObject.ForwardWithUnitScaleIgnoringArguments(m.Ecx, m, host)); break;
				case 0x0063CCCC: Assert.Equal(m.Eax, TorabasamiDerivedObject.ForwardSlot81(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiBaseConstruct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063BFD4_torabasami_construct.json", 43, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			switch (m.Entry)
			{
				case 0x0063BFD4: Assert.Equal(m.Eax, TorabasamiBaseObject.Create(m.Arg(0), m, host)); break;
				case 0x0063C638: Assert.Equal(m.Eax, TorabasamiBaseObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0063C5D0: TorabasamiBaseObject.Destroy(m.Ecx, m, host); break;
				case 0x0063CCFC: TorabasamiBaseObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiArchive_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063C050_torabasami_archive.json", 48, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			switch (m.Entry)
			{
				case 0x0063C050: TorabasamiBaseObject.ReleaseArchive(m, host); break;
				case 0x0063C08C: TorabasamiBaseObject.LoadArchive(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063C2BC_torabasami_draw.json", 30, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			switch (m.Entry)
			{
				case 0x0063C2BC: TorabasamiBaseObject.DrawFlagged(m.Ecx, m, host); break;
				case 0x0063C43C: TorabasamiBaseObject.DrawUnflagged(m.Ecx, m, host); break;
				case 0x0063C55C: TorabasamiBaseObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiTimer_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063C7F4_torabasami_timer.json", 83, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			TorabasamiBaseObject.StepTimers(m.Ecx, m, host);
		});

	[Fact]
	public void TorabasamiTrigger_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063C990_torabasami_trigger.json", 81, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			TorabasamiBaseObject.StepTrigger(m.Ecx, m, host);
		});

	[Fact]
	public void TorabasamiEffects_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063CBE4_torabasami_effects.json", 45, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			TorabasamiBaseObject.UpdateEffects(m.Ecx, m, host);
		});

	[Fact]
	public void TorabasamiPart_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063CD20_torabasami_part.json", 15, m =>
		{
			TorabasamiBaseTestHost host = NewTorabasamiHost(m);
			switch (m.Entry)
			{
				case 0x0063CD20: Assert.Equal(m.Eax, TorabasamiPartObject.ForwardSlot20(m.Ecx, m, host)); break;
				case 0x0063CD28: Assert.Equal(m.Eax, TorabasamiPartObject.ForwardSlot21(m.Ecx, m, host)); break;
				case 0x0063CD30: TorabasamiPartObject.InitializeConstants(m); break;
				case 0x0063CD50: TorabasamiPartObject.Update(m.Ecx, m, host); break;
				case 0x0063CD64: TorabasamiPartObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
