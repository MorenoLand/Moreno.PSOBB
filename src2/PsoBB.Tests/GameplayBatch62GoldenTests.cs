using System.Text.Json;
using PsoBB.Game;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 62 target lock candidate sorting, lock commit,
/// player slot resolution, and collider handle bitmasks
/// (<c>0x0069862C</c>, <c>0x007A2290</c>, <c>0x007A2548</c>, <c>0x007A2A1C</c>, <c>0x007B9EC8</c>, <c>0x007B9F70</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch62GoldenTests : IDisposable
{
	public GameplayBatch62GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		FieldEntityRegistry.Reset();
		PlayerCharacter.ResetGlobals();
	}

	private static FieldEntityEntry MakeEntity(ushort entityId, byte subType, uint[] partFlags)
	{
		EntityColliderEntry[] entries = new EntityColliderEntry[partFlags.Length];
		for (int i = 0; i < partFlags.Length; i++)
			entries[i] = new EntityColliderEntry { Field18 = partFlags[i] };

		return new FieldEntityEntry(entityId)
		{
			TargetSubType = subType,
			ColliderState = new EntityColliderState
			{
				EntryCount = partFlags.Length,
				Entries = entries,
				RuntimeHandles = new uint[partFlags.Length],
			},
		};
	}

	private static PlayerTargetLockBank BuildBank(JsonElement vc, out FieldEntityEntry entA, out FieldEntityEntry entB)
	{
		entA = MakeEntity(0x1001, 7, [0x08000000u, 0u]);
		entB = MakeEntity(0x1002, 3, [0x08000000u]);
		FieldEntityRegistry.Register(entA);
		FieldEntityRegistry.Register(entB);

		return new PlayerTargetLockBank
		{
			PlayerSlot = 0,
			BankFlags = vc.TryGetProperty("bankFlags", out JsonElement bf) ? bf.GetUInt32() : 2u,
			PrimaryEntityId = vc.TryGetProperty("primIdIn", out JsonElement pr) ? pr.GetUInt16() : PlayerTargetLockBank.InvalidId,
			AutoLockEntityId = vc.TryGetProperty("autoId", out JsonElement al) ? al.GetUInt16() : PlayerTargetLockBank.InvalidId,
			AutoLockColliderIndex = 0,
			PreviousEntityId = vc.TryGetProperty("prevId", out JsonElement pv) ? pv.GetUInt16() : PlayerTargetLockBank.InvalidId,
			PreviousActionCategory = vc.TryGetProperty("prevCat", out JsonElement pc) ? pc.GetByte() : (byte)0,
			PreviousSubActionId = vc.TryGetProperty("prevSub", out JsonElement ps) ? ps.GetByte() : (byte)0,
			CurrentLockWord = 0x1001,
			CurrentLockDistanceSquared = 42.5f,
		};
	}

	[Fact]
	public void Batch62_TargetLockSortCommitAndBitmasks_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("007A2290.json"))
		{
			ResetAll();
			string label = vc.GetProperty("label").GetString()!;
			string mode = vc.GetProperty("mode").GetString()!;

			switch (mode)
			{
				case "runtime_bit":
				{
					int entryCount = vc.GetProperty("entryCount").GetInt32();
					int partIndex = vc.GetProperty("partIndex").GetInt32();
					ushort slot = vc.GetProperty("playerSlot").GetUInt16();
					uint initMask = vc.GetProperty("initMask").GetUInt32();
					uint[] handles = [initMask, initMask, initMask];
					EntityColliderState cs = new() { EntryCount = entryCount, RuntimeHandles = handles };

					Assert.Equal(vc.GetProperty("hasBefore").GetBoolean(), EntityColliderSet.HasRuntimeHandleMaskBit(cs, partIndex, slot));
					EntityColliderSet.SetRuntimeHandleMaskBit(cs, partIndex, slot);
					Assert.Equal(vc.GetProperty("hasAfter").GetBoolean(), EntityColliderSet.HasRuntimeHandleMaskBit(cs, partIndex, slot));
					Assert.Equal(vc.GetProperty("maskWord").GetUInt32(), handles[Math.Clamp(partIndex, 0, 2)]);
					break;
				}
				case "resolve_slot":
				{
					ushort slot = vc.GetProperty("slot").GetUInt16();
					if (vc.GetProperty("present").GetBoolean() && slot < PlayerCharacter.MaximumSlots)
						PlayerCharacter.Slots[slot] = PlayerCharacter.Create(slot, default, 0, new PlayerAnimationSet());

					PlayerSlotBinding binding = new() { PlayerSlot = slot };
					bool resolved = binding.TryResolve();
					Assert.Equal(vc.GetProperty("returned").GetBoolean(), resolved);
					Assert.Equal(vc.GetProperty("resolvedNonZero").GetBoolean(), binding.Player is not null);
					break;
				}
				case "sort_range":
				{
					JsonElement inp = vc.GetProperty("input");
					TargetLockCandidate[] arr = new TargetLockCandidate[inp.GetArrayLength()];
					for (int i = 0; i < arr.Length; i++)
					{
						arr[i] = new TargetLockCandidate
						{
							EntityId = inp[i].GetProperty("entityId").GetUInt16(),
							ColliderIndex = inp[i].GetProperty("collider").GetUInt16(),
							DistanceSquared = BitConverter.Int32BitsToSingle(inp[i].GetProperty("distSq").GetInt32()),
						};
					}

					TargetLockCone.SortCandidatesRange(arr, 0, arr.Length - 1);
					JsonElement exp = vc.GetProperty("expected");
					for (int i = 0; i < arr.Length; i++)
					{
						Assert.True(arr[i].EntityId == exp[i].GetProperty("entityId").GetUInt16(), $"{label}[{i}].EntityId");
						Assert.True(arr[i].ColliderIndex == exp[i].GetProperty("collider").GetUInt16(), $"{label}[{i}].Collider");
						Assert.Equal(exp[i].GetProperty("distSq").GetInt32(), BitConverter.SingleToInt32Bits(arr[i].DistanceSquared));
					}
					break;
				}
				case "commit_slot":
				{
					PlayerTargetLockBank bank = BuildBank(vc, out FieldEntityEntry entA, out _);
					TargetLockConeSlot s0 = bank.Slots[0];
					s0.ActionCategory = vc.GetProperty("slotCat").GetByte();
					s0.SubActionId = 2;
					s0.MaxTargets = vc.GetProperty("slotMax").GetInt32();
					JsonElement cands = vc.GetProperty("cands");
					s0.CandidateCount = cands.GetArrayLength();
					for (int i = 0; i < s0.CandidateCount; i++)
					{
						s0.Candidates[i] = new TargetLockCandidate
						{
							EntityId = cands[i][0].GetUInt16(),
							ColliderIndex = cands[i][1].GetUInt16(),
							DistanceSquared = cands[i][2].GetSingle(),
						};
					}

					TargetLockCone.CommitSlotLocks(bank, 0);
					int expectedCnt = vc.GetProperty("committedCount").GetInt32();
					Assert.Equal(expectedCnt, s0.CommittedCount);
					JsonElement expCommitted = vc.GetProperty("committed");
					for (int i = 0; i < expectedCnt; i++)
					{
						Assert.Equal(expCommitted[i].GetProperty("entityId").GetUInt16(), s0.CommittedTargets[i].EntityId);
						Assert.Equal(expCommitted[i].GetProperty("collider").GetUInt16(), s0.CommittedTargets[i].ColliderIndex);
						Assert.Equal(expCommitted[i].GetProperty("distSq").GetInt32(), BitConverter.SingleToInt32Bits(s0.CommittedTargets[i].DistanceSquared));
						Assert.Equal(expCommitted[i].GetProperty("flags").GetUInt32(), s0.CommittedTargets[i].CommitFlags);
					}

					if (vc.TryGetProperty("sentinelEntity", out JsonElement sent))
						Assert.Equal(sent.GetUInt16(), s0.CommittedTargets[expectedCnt].EntityId);
					if (vc.TryGetProperty("subActionOut", out JsonElement sa))
						Assert.Equal(sa.GetByte(), s0.SubActionId);
					if (vc.TryGetProperty("primaryId", out JsonElement pid))
						Assert.Equal(pid.GetUInt16(), bank.PrimaryEntityId);
					if (vc.TryGetProperty("primarySub", out JsonElement psub))
						Assert.Equal(psub.GetByte(), bank.PrimarySubActionId);
					if (vc.TryGetProperty("entAEntry0Flags", out JsonElement ef0))
						Assert.Equal(ef0.GetUInt32(), entA.ColliderState!.Entries![0].Field18);
					if (vc.TryGetProperty("entAMask0", out JsonElement em0))
						Assert.Equal(em0.GetUInt32(), entA.ColliderState!.RuntimeHandles![0]);
					break;
				}
				case "full_sweep":
				{
					PlayerTargetLockBank bank = BuildBank(vc, out _, out _);
					TargetLockConeSlot s0 = bank.Slots[0];
					s0.MaxTargets = 2;
					s0.CandidateCount = 2;
					s0.Candidates[0] = new TargetLockCandidate { EntityId = 0x1002, ColliderIndex = 0, DistanceSquared = 80.0f };
					s0.Candidates[1] = new TargetLockCandidate { EntityId = 0x1001, ColliderIndex = 0, DistanceSquared = 15.0f };

					TargetLockConeSlot s1 = bank.Slots[1];
					s1.SlotFlags = 1;
					s1.MaxTargets = 2;
					s1.CandidateCount = 2;
					s1.Candidates[0] = new TargetLockCandidate { EntityId = 0x1002, ColliderIndex = 0, DistanceSquared = 99.0f };
					s1.Candidates[1] = new TargetLockCandidate { EntityId = 0x1001, ColliderIndex = 1, DistanceSquared = 20.0f };

					PlayerCharacter player = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
					player.TargetLockBank = bank;
					PlayerCharacter.Slots[0] = player;

					PlayerSlotBinding binding = new() { PlayerSlot = 0 };
					TargetLockCone.SortAndCommitAllSlots(binding);

					JsonElement s0f = vc.GetProperty("slot0FirstCommitted");
					JsonElement s0s = vc.GetProperty("slot0SecondCommitted");
					JsonElement s1f = vc.GetProperty("slot1FirstCommittedUnsorted");
					Assert.Equal((s0f[0].GetUInt16(), s0f[1].GetUInt16()), (s0.CommittedTargets[0].EntityId, s0.CommittedTargets[0].ColliderIndex));
					Assert.Equal((s0s[0].GetUInt16(), s0s[1].GetUInt16()), (s0.CommittedTargets[1].EntityId, s0.CommittedTargets[1].ColliderIndex));
					Assert.Equal((s1f[0].GetUInt16(), s1f[1].GetUInt16()), (s1.CommittedTargets[0].EntityId, s1.CommittedTargets[0].ColliderIndex));
					Assert.Equal(vc.GetProperty("prevLockWord").GetUInt16(), bank.PreviousLockWord);
					Assert.Equal(vc.GetProperty("prevLockDistSq").GetInt32(), BitConverter.SingleToInt32Bits(bank.PreviousLockDistanceSquared));
					Assert.Equal(vc.GetProperty("slot0CandCountAfter").GetInt32(), s0.CandidateCount);
					Assert.Equal(vc.GetProperty("slot0CommitCountAfter").GetInt32(), s0.CommittedCount);
					Assert.Equal(0.0f, s0.MaxMatchedDistanceSquared);
					Assert.Equal(vc.GetProperty("slot0ResetEntity0").GetUInt16(), s0.Candidates[0].EntityId);
					break;
				}
			}
		}
	}

	[Fact]
	public void CommitSlotLocks_InvokesMarkerCallback_ForFreshPrimaryLockWithClearSuppressedBit()
	{
		FieldEntityEntry enemy = MakeEntity(0x1001, 5, [0u]);
		FieldEntityRegistry.Register(enemy);

		List<TargetLockMarkerRequest> spawned = [];
		PlayerTargetLockBank bank = new()
		{
			PlayerSlot = 2,
			BankFlags = 0,
			OnSpawnMarker = req => spawned.Add(req),
		};

		TargetLockConeSlot slot = bank.Slots[0];
		slot.ActionCategory = 1;
		slot.MaxTargets = 1;
		slot.CandidateCount = 1;
		slot.Candidates[0] = new TargetLockCandidate { EntityId = 0x1001, ColliderIndex = 0, DistanceSquared = 16.0f };

		TargetLockCone.CommitSlotLocks(bank, 0);

		TargetLockMarkerRequest req = Assert.Single(spawned);
		Assert.Equal(new TargetLockMarkerRequest(2, 0x1001, 0, 1, 5), req);
	}
}
