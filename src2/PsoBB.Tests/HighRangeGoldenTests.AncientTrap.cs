using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class AncientTrapHost(LowRangeVector machine) : RecordingObjectHost(machine), IAncientTrapHost
	{
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("allocation");
		}

		private float NextFloat(string name) => BitConverter.UInt32BitsToSingle(_values.Next(name));

		public void DestroyParent(uint instance) => Machine.Call(0x0063A148).Ecx(instance).Add();
		public void ConstructParent(uint instance, uint parent) => Machine.Call(0x0063A198).Ecx(instance).Arg(parent).Add();
		public void RefreshState(uint instance) => Machine.Call(0x0063B2CC).Ecx(instance).Add();

		public float SetTargetInParent(uint instance, uint first, uint second)
		{
			Machine.Call(0x00639E90).Ecx(instance).Arg(first).Arg(second).Add();
			return NextFloat("base");
		}

		public void StepBase(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void RefreshColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void SetHitSource(uint instance, int source) => Machine.Call(0x006946A8).Arg(instance).Arg(source).Add();

		public uint GetLinkedEntity(uint instance)
		{
			Machine.Call(0x00770738).Ecx(instance).Add();
			return _values.Next("linked");
		}

		public void SetLinkedEntity(uint instance, uint record) => Machine.Call(0x007706B0).Ecx(instance).Arg(record).Add();

		public ushort FindTarget(uint instance, uint radius, uint mode)
		{
			Machine.Call(0x007714CC).Ecx(instance).Arg(radius).Arg(mode).Add();
			return unchecked((ushort)_values.Next("found"));
		}

		public uint GetEntityRecord(uint id)
		{
			Machine.Call(0x0068D5A8).Arg(id).Add();
			return _values.Next("record");
		}

		public void ActivateRecord(uint record) => Machine.Call(0x00685514).Ecx(record).Add();

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return NextFloat("distance");
		}

		public void StrikeRecord(uint record, uint position, uint strength, uint source, uint flags) =>
			Machine.Call(0x006937C8).Ecx(record).Arg(position).Arg(strength).Arg(source).Arg(flags).Add();

		public void ClearPending(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				case 0x00618A44:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return 0;
				case 0x00577194:
				case 0x0057955C:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x0063A3D8:
					AncientTrapObject.UpdateTargetApproach(instance, Machine, this);
					return 0;
				case 0x0063AB4C:
					AncientTrapObject.SpawnBurstEffects(instance, Machine, this);
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x0063A4F8:
					return AncientTrapObject.SetTarget(instance, arguments[0], arguments[1], this);
				case 0x0063DA1C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return NextFloat("rate");
				case 0x00639FCC:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Arg(arguments[2]).Arg(arguments[3]).Arg(arguments[4]).Arg(arguments[5]).Add();
					return NextFloat("strike");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void ResetFlash(uint flash) => Machine.Call(0x005771A4).Ecx(flash).Add();

		public int StepFlash(uint flash, uint position)
		{
			Machine.Call(0x0057725C).Ecx(flash).Arg(position).Add();
			return (int)_values.Next("flash");
		}

		public void StartFlash(uint flash) => Machine.Call(0x0057739C).Ecx(flash).Add();

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return (int)_values.Next("rands");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateByLocalVector(ReadOnlySpan<float> vector) => Machine.Call(0x0082D838).Ecx(LowRangeCall.Stack).Data(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("news");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void RegisterModel(uint id, uint model, uint textures, uint scale, uint flags) =>
			Machine.Call(0x006086E8).Arg(id).Arg(model).Arg(textures).Arg(scale).Arg(flags).Add();

		public void ConstructVector(uint array, uint size, uint count, uint constructor, uint destructor) =>
			Machine.Call(0x00858736).Arg(array).Arg(size).Arg(count).Arg(constructor).Arg(destructor).Add();

		public void DestructVector(uint array, uint size, uint count, uint destructor) =>
			Machine.Call(0x008586D6).Arg(array).Arg(size).Arg(count).Arg(destructor).Add();

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void SetCollisionMode(uint instance, uint mode) => Machine.Call(0x007BA834).Ecx(instance).Arg(mode).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void SetColliderFlags(uint instance, int index, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(index).Arg(bits).Add();
		public void RunColliderPass() => Machine.Call(0x007B51C4).Add();
		public void MoveWithColliders(uint instance) => Machine.Call(0x007B6894).Ecx(instance).Add();

		public int GetSceneIndex()
		{
			Machine.Call(0x007A61A4).Add();
			return (int)_values.Next("scene");
		}

		public int GetAreaIndex()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)_values.Next("area");
		}

		public uint FindEntityAt(uint position, uint kind)
		{
			Machine.Call(0x0050B510).Arg(position).Arg(kind).Add();
			return _values.Next("entity");
		}

		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void SpawnSceneEffect(uint code, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(code).Arg(position).Arg(first).Arg(second).Add();

		public void SpawnEntityEffect(uint code, uint instance, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(code).Arg(instance).Arg(position).Arg(first).Arg(second).Add();
	}

	private static void ReplayAncientTrap(LowRangeVector m)
	{
		var host = new AncientTrapHost(m);
		switch (m.Entry)
		{
			case 0x0063A270: AncientTrapObject.StepAndNotifyLinked(m.Ecx, m, host); break;
			case 0x0063A2F8: AncientTrapObject.UpdateTargetStrike(m.Ecx, m, host); break;
			case 0x0063A3BC: AncientTrapObject.ResetAndApproach(m.Ecx, m, host); break;
			case 0x0063A3D8: AncientTrapObject.UpdateTargetApproach(m.Ecx, m, host); break;
			case 0x0063A46C: AncientTrapObject.DeletingDestroyParent(m.Ecx, m.Arg(0), host); break;
			case 0x0063A490: AncientTrapObject.InitializeGlobals(m); break;
			case 0x0063A4B0: AncientTrapObject.HandleEvent(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
			case 0x0063A4F8: AncientTrapObject.SetTarget(m.Ecx, m.Arg(0), m.Arg(1), host); break;
			case 0x0063A518: Assert.Equal(m.Eax, AncientTrapObject.Create(m.Arg(0), m, host)); break;
			case 0x0063A594: AncientTrapObject.ReleaseArchive(m, host); break;
			case 0x0063A5B4: AncientTrapObject.Load(m, host); break;
			case 0x0063A66C: AncientTrapObject.Draw(m.Ecx, m, host); break;
			case 0x0063A81C: AncientTrapObject.Destroy(m.Ecx, m, host); break;
			case 0x0063A8A0: Assert.Equal(m.Eax, AncientTrapObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
			case 0x0063AB4C: AncientTrapObject.SpawnBurstEffects(m.Ecx, m, host); break;
			case 0x0063AFD0: AncientTrapObject.CountDownAndDetonate(m.Ecx, m, host); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}

	[Fact]
	public void AncientTrapStep_MatchesUnicornGolden() => LowRangeVector.Replay("0063A270_ancient_trap_step.json", 40, ReplayAncientTrap);

	[Fact]
	public void AncientTrapStrike_MatchesUnicornGolden() => LowRangeVector.Replay("0063A2F8_ancient_trap_strike.json", 25, ReplayAncientTrap);

	[Fact]
	public void AncientTrapSmall_MatchesUnicornGolden() => LowRangeVector.Replay("0063A3BC_ancient_trap_small.json", 26, ReplayAncientTrap);

	[Fact]
	public void AncientTrapDraw_MatchesUnicornGolden() => LowRangeVector.Replay("0063A66C_ancient_trap_draw.json", 45, ReplayAncientTrap);

	[Fact]
	public void AncientTrapConstruct_MatchesUnicornGolden() => LowRangeVector.Replay("0063A8A0_ancient_trap_construct.json", 63, ReplayAncientTrap);

	[Fact]
	public void AncientTrapBurst_MatchesUnicornGolden() => LowRangeVector.Replay("0063AB4C_ancient_trap_burst.json", 25, ReplayAncientTrap);

	[Fact]
	public void AncientTrapCountdown_MatchesUnicornGolden() => LowRangeVector.Replay("0063AFD0_ancient_trap_countdown.json", 53, ReplayAncientTrap);
}
