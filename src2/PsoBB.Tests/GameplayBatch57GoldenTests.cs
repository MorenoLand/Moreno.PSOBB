using System.Text.Json;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 57 actor navigation AI (<c>0x00771C8C..0x00772AA0</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch57GoldenTests : IDisposable
{
	public GameplayBatch57GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		CombatActorLocomotion.ResetHooks();
		GameState.CurrentScene = 0;
	}

	private static PrcCipher CreateConstantPrng(uint word)
	{
		PrcCipher prng = new();
		var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
		typeof(PrcCipher).GetField("_counter", flags)!.SetValue(prng, 1);
		uint[] values = (uint[])typeof(PrcCipher).GetField("_values", flags)!.GetValue(prng)!;
		values[2] = word;
		return prng;
	}

	private static Vector3 ReadVec3(JsonElement arr) =>
		new(arr[0].GetSingle(), arr[1].GetSingle(), arr[2].GetSingle());

	[Fact]
	public void Batch57_ActorNavigation_MatchesUnicornGolden()
	{
		foreach (JsonElement dc in GoldenVectors.Load("007726D0.json"))
		{
			ResetAll();
			string label = dc.GetProperty("label").GetString()!;
			string mode = dc.GetProperty("mode").GetString()!;

			int wallBlk = dc.GetProperty("wBlk").GetInt32();
			int segBlk = dc.GetProperty("sBlk").GetInt32();
			CombatActorLocomotion.FloorProbeHandler = (ref Vector3 probe, uint _) =>
			{
				probe = new Vector3(probe.X, 2.0f, probe.Z);
				return true;
			};
			CombatActorLocomotion.WallSegmentBlockedHandler = (_, _) => wallBlk != 0;
			CombatActorLocomotion.GeneralSegmentBlockedHandler = (_, _) => segBlk != 0;

			uint hookFlags = 0;
			float colRad = dc.GetProperty("colRad").GetSingle();
			CombatDamageActor actor = new()
			{
				Position = ReadVec3(dc.GetProperty("pos")),
				HomePosition = ReadVec3(dc.GetProperty("home")),
				StartPosition = ReadVec3(dc.GetProperty("sPos")),
				TargetPosition = ReadVec3(dc.GetProperty("tPos")),
				DefaultHitOrigin = ReadVec3(dc.GetProperty("hOrig")),
				HasNavCollider = colRad != 0.0f,
				NavColliderRadius = colRad,
				WanderTickCounter = 7,
				CombatPrng = CreateConstantPrng(0x40000000u),
				OnCheckIdleElapsed = _ => false,
				OnUpdateWalkAnimation = (_, _) => hookFlags |= 2u,
				OnStepPostUpdate = () => hookFlags |= 4u,
			};

			float spd = dc.GetProperty("spd").GetSingle();
			float rx = dc.GetProperty("rX").GetSingle();
			float rz = dc.GetProperty("rZ").GetSingle();
			int tStep = dc.GetProperty("tStep").GetInt32();

			double actualRes = mode switch
			{
				"validate" => CombatActorLocomotion.TryValidateNavigationTarget(actor, new Vector3(10.0f, 2.0f, 10.0f), 1) ? 1.0 : 0.0,
				"wallchk" => CombatActorLocomotion.CheckBlockedSegment(actor, new Vector3(400.0f, 0.0f, 400.0f)) ? 1.0 : 0.0,
				"steer" => InvokeSteer(actor, spd, new Vector3(10.0f, 0.0f, 10.0f)),
				"wander" => CombatActorLocomotion.TryWanderStep(actor, rx, rx, rz, tStep),
				"retreat" => CombatActorLocomotion.TryRetreatOrSidestep(actor, new Vector3(0.0f, 2.0f, 10.0f)) ? 1.0 : 0.0,
				"dash" => CombatActorLocomotion.TryDashTowardTarget(actor, spd, new Vector3(0.0f, 2.0f, 10.0f)),
				"pursue" => CombatActorLocomotion.TryPursueTarget(actor, spd, rx, tStep, new Vector3(20.0f, 2.0f, 20.0f)),
				"advance" => CombatActorLocomotion.AdvanceAlongStep(actor, spd, new Vector3(11.0f, 2.0f, 1.0f)),
				"snap" => CombatActorLocomotion.TryStepWithFloorSnap(actor, spd, tStep, new Vector3(10.0f, 2.0f, 10.0f), 1),
				_ => throw new InvalidOperationException(),
			};

			double expRes = dc.GetProperty("result").GetDouble();
			if (mode != "steer")
				Assert.True(Math.Abs(actualRes - expRes) < 1e-3, $"{label}: res actual={actualRes}, expected={expRes}");

			Vector3 expPos = ReadVec3(dc.GetProperty("endPos"));
			Vector3 expStart = ReadVec3(dc.GetProperty("endStartPos"));
			Vector3 expTarget = ReadVec3(dc.GetProperty("endTargetPos"));
			Vector3 expVel = ReadVec3(dc.GetProperty("endVel"));

			AssertVec3Close(label, "pos", expPos, actor.Position);
			AssertVec3Close(label, "startPos", expStart, actor.StartPosition);
			AssertVec3Close(label, "targetPos", expTarget, actor.TargetPosition);
			AssertVec3Close(label, "vel", expVel, actor.Velocity);
			Assert.True(actor.Yaw == dc.GetProperty("endYaw").GetInt32(), $"{label}: yaw actual={actor.Yaw}, expected={dc.GetProperty("endYaw").GetInt32()}");
			Assert.True(hookFlags == dc.GetProperty("hookFlags").GetUInt32(), $"{label}: hooks actual=0x{hookFlags:X}, expected=0x{dc.GetProperty("hookFlags").GetUInt32():X}");
		}
	}

	private static double InvokeSteer(CombatDamageActor actor, float speed, Vector3 dst)
	{
		CombatActorLocomotion.ComputeHorizontalSteerVelocity(actor, speed, actor.StartPosition, dst);
		return 0.0;
	}

	private static void AssertVec3Close(string label, string field, Vector3 exp, Vector3 act)
	{
		Assert.True(
			Math.Abs(exp.X - act.X) < 1e-3f && Math.Abs(exp.Y - act.Y) < 1e-3f && Math.Abs(exp.Z - act.Z) < 1e-3f,
			$"{label}.{field}: actual=({act.X},{act.Y},{act.Z}), expected=({exp.X},{exp.Y},{exp.Z})");
	}
}
