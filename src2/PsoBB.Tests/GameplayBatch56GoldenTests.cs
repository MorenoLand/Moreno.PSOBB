using System.Text.Json;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 56 actor kinematics (<c>0x00772358..0x00782868</c>) and HUD queue (<c>0x0077A6EC..0x0077A9C4</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch56GoldenTests : IDisposable
{
	public GameplayBatch56GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		CombatActorLocomotion.ResetHooks();
		CombatHudQueue.ResetGlobals();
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

	[Fact]
	public void Batch56_LocomotionAndHudQueue_MatchesUnicornGolden()
	{
		foreach (JsonElement dc in GoldenVectors.Load("0077776C.json"))
		{
			ResetAll();
			string kind = dc.GetProperty("kind").GetString()!;
			string label = dc.GetProperty("label").GetString()!;

			switch (kind)
			{
				case "turn":
				{
					JsonElement p = dc.GetProperty("pos");
					JsonElement d = dc.GetProperty("dst");
					CombatDamageActor actor = new()
					{
						Position = new(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle()),
						TargetPosition = new(d[0].GetSingle(), d[1].GetSingle(), d[2].GetSingle()),
						Yaw = dc.GetProperty("yawStart").GetInt32(),
					};
					int res = CombatActorLocomotion.TurnTowardDestination(actor, dc.GetProperty("step").GetInt32());
					Assert.True(res == dc.GetProperty("result").GetInt32(), $"{label}: diff actual={res}, expected={dc.GetProperty("result").GetInt32()}");
					Assert.True(actor.Yaw == dc.GetProperty("yawEnd").GetInt32(), $"{label}: yaw actual={actor.Yaw}, expected={dc.GetProperty("yawEnd").GetInt32()}");
					break;
				}
				case "gravity":
				{
					int hasFloor = dc.GetProperty("hasFloor").GetInt32();
					CombatActorLocomotion.FloorProbeHandler = (ref Vector3 probe, uint _) =>
					{
						if (hasFloor == 0) return false;
						probe = new Vector3(probe.X, 2.0f, probe.Z);
						return true;
					};
					JsonElement p = dc.GetProperty("pos");
					CombatDamageActor actor = new()
					{
						StateFlags = hasFloor == 0 ? 0x800000u : 0u,
						Position = new(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle()),
						Velocity = new(0.0f, dc.GetProperty("vyStart").GetSingle(), 0.0f),
					};
					uint res = CombatActorLocomotion.UpdateGravityAndGroundClamp(actor, dc.GetProperty("hover").GetSingle(), out _);
					Assert.True(res == dc.GetProperty("result").GetUInt32(), $"{label}: res actual=0x{res:X}, expected=0x{dc.GetProperty("result").GetUInt32():X}");
					Assert.True(Math.Abs(actor.Position.Y - dc.GetProperty("yEnd").GetSingle()) < 1e-4f, $"{label}: y actual={actor.Position.Y}, expected={dc.GetProperty("yEnd").GetSingle()}");
					Assert.True(Math.Abs(actor.Velocity.Y - dc.GetProperty("vyEnd").GetSingle()) < 1e-4f, $"{label}: vy actual={actor.Velocity.Y}, expected={dc.GetProperty("vyEnd").GetSingle()}");
					break;
				}
				case "knockback":
				{
					JsonElement tp = dc.GetProperty("tPos");
					JsonElement ap = dc.GetProperty("aPos");
					CombatDamageActor target = new()
					{
						Position = new(tp[0].GetSingle(), tp[1].GetSingle(), tp[2].GetSingle()),
						KnockbackResist = dc.GetProperty("kRes").GetSingle(),
					};
					CombatDamageActor attacker = new()
					{
						Position = new(ap[0].GetSingle(), ap[1].GetSingle(), ap[2].GetSingle()),
					};
					CombatActorLocomotion.ApplyKnockbackImpulse(target, attacker);
					Assert.True(Math.Abs(target.Velocity.X - dc.GetProperty("vx").GetSingle()) < 1e-4f, $"{label}: vx actual={target.Velocity.X}, expected={dc.GetProperty("vx").GetSingle()}");
					Assert.True(Math.Abs(target.Velocity.Z - dc.GetProperty("vz").GetSingle()) < 1e-4f, $"{label}: vz actual={target.Velocity.Z}, expected={dc.GetProperty("vz").GetSingle()}");
					break;
				}
				case "weighted":
				{
					int[] weights = [.. dc.GetProperty("weights").EnumerateArray().Select(e => e.GetInt32())];
					CombatDamageActor actor = new() { CombatPrng = CreateConstantPrng(dc.GetProperty("randW").GetUInt32()) };
					int res = CombatActorLocomotion.SelectWeightedRandomIndex(actor, weights);
					Assert.True(res == dc.GetProperty("result").GetInt32(), $"{label}: pick actual={res}, expected={dc.GetProperty("result").GetInt32()}");
					break;
				}
				case "hud":
				{
					CombatHudQueue.QueuedPopupCount = dc.GetProperty("slot").GetInt32();
					uint fn = dc.GetProperty("fn").GetUInt32();
					bool ok = fn == 0x0077A70Cu
						? CombatHudQueue.EnqueueCompactPopup(new CompactHudPopupRecord(10, 20, 30, 40, 50, 60, 70, 80, 0x11223344u, 0x55667788u, 0x99AABBCCu, 0xDDEEFF00u, 0u))
						: CombatHudQueue.EnqueueExtendedPopup(new ExtendedHudPopupRecord(10, 20, 30, 40, 0x11223344u, 0x55667788u, 0x99AABBCCu, 0, 0, 0, 0, 0xDDEEFF00u, 0, 0, 0, 0));
					Assert.True((ok ? 1 : 0) == dc.GetProperty("result").GetInt32(), $"{label}: ok mismatch");
					Assert.True(CombatHudQueue.HasPendingPopups == dc.GetProperty("pendingFlag").GetInt32(), $"{label}: pending mismatch");
					break;
				}
			}
		}
	}

	[Fact]
	public void Batch56_VelocityAndMasterAndTpClampingHelpers_BehaveExactly()
	{
		ResetAll();
		CombatDamageActor source = new() { OwnerMasterEntityId = 0x0042 };
		CombatDamageActor target = new()
		{
			CurrentTp = 450,
			MaxTp = 300,
			Position = new(10.0f, 20.0f, 30.0f),
			Velocity = new(1.5f, -2.0f, 0.25f),
		};

		Assert.Equal(0x0042, CombatActorLocomotion.InheritMissingMasterId(target, source));
		Assert.Equal(300, CombatActorLocomotion.ClampCurrentTp(target));
		target.CurrentTp = -10;
		Assert.Equal(0, CombatActorLocomotion.ClampCurrentTp(target));

		CombatActorLocomotion.ApplyPendingVelocity(target);
		Assert.Equal(new Vector3(11.5f, 18.0f, 30.25f), target.Position);

		CombatActorLocomotion.ClearPendingVelocity(target);
		Assert.Equal(default, target.Velocity);
	}
}
