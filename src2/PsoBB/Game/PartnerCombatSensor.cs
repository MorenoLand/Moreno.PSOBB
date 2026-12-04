using System.Buffers.Binary;
using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Player;

namespace PsoBB.Game;

/// <summary>
/// Monitors NPC/partner combat readiness, HP/TP/ailment alerts, hostile collider proximity scans,
/// target tracking locks, and technique/movement subcommand dispatch (<c>0x007AF1A8..0x007B4420</c>).
/// </summary>
public static class PartnerCombatSensor
{
	private const uint EntityActiveCollisionMask = 0x20000000u;
	private const uint EntityObstacleCollisionMask = 0x40000000u;
	private const uint EntityForbiddenMask = 0x02040800u;
	private const uint ColliderHostileBit = 0x8000u;
	private const uint ColliderExcludedMask = 0x308u;
	private const double AngleTwoPi = 6.283184051513672;
	private const double AngleFullTurn = 65536.0;

	/// <summary>
	/// Returns whether <paramref name="entity"/> is active, alive, and not excluded from targetable collisions (<c>0x007B4420</c>).
	/// </summary>
	/// <param name="entity">Candidate field entity entry.</param>
	/// <returns><see langword="true"/> when targetable; otherwise <see langword="false"/>.</returns>
	[Original(0x007B4420)]
	public static bool IsTargetableEnemyCollider(FieldEntityEntry? entity)
	{
		if (entity is null || entity.Target is not GameTask task || !task.AllParentsUnqueuedForDestruction())
			return false;

		return (entity.Flags & EntityForbiddenMask) == 0;
	}

	/// <summary>
	/// Sets bit <c>0x01</c> in <see cref="PartnerFollowActor.StateFlags"/> when <see cref="FieldEntityEntry.Position"/>
	/// moved more than <c>0.4</c> units from <see cref="FieldEntityEntry.PreviousPosition"/> (<c>0x007AF628</c>).
	/// </summary>
	/// <param name="actor">Partner or followed target actor.</param>
	/// <returns><see langword="true"/> when displacement exceeded <c>0.4</c>; otherwise <see langword="false"/>.</returns>
	[Original(0x007AF628)]
	public static bool UpdateActorMovementFlag(PartnerFollowActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		FieldEntityEntry? entity = actor.Entity;
		if (entity is null)
			return false;

		Vector3 delta = Vector3.Subtract(entity.Position, entity.PreviousPosition);
		if (!(delta.Length() > 0.4f))
			return false;

		actor.StateFlags |= 0x01u;
		return true;
	}

	/// <summary>
	/// Evaluates current HP ratio, status effects, and TP ratio to update alert flags on <paramref name="actor"/> (<c>0x007AF694</c>).
	/// </summary>
	/// <param name="actor">Partner or followed target actor.</param>
	/// <returns><see langword="true"/> when any health, status, or TP alert flag was triggered; otherwise <see langword="false"/>.</returns>
	[Original(0x007AF694)]
	public static bool MonitorActorHealthAndStatus(PartnerFollowActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		PlayerCharacter? ch = actor.Character;
		short curHp = ch?.CurrentHp ?? 0;
		short maxHp = ch?.MaxHp ?? 1;
		uint effectFlags = ch?.EffectFlags ?? actor.Entity?.Flags ?? 0;
		short curTp = ch?.CurrentTp ?? 0;
		short maxTp = ch?.MaxTp ?? 1;

		bool alerted = false;
		double hpRatio = (double)curHp / maxHp;
		uint stateFlags = actor.StateFlags;
		uint auxFlags = actor.AuxiliaryFlags;

		if ((stateFlags & 0x02u) != 0)
		{
			if (!(hpRatio > 0.25f))
			{
				auxFlags |= 0x08u;
				stateFlags |= 0x04u;
				actor.StateFlags = stateFlags;
				auxFlags |= 0x1000u;
				actor.AuxiliaryFlags = auxFlags;
				alerted = CheckEmergencyHp(hpRatio, actor, ref stateFlags, ref auxFlags, ref alerted);
			}
			else if (!(hpRatio > 0.75f))
			{
				auxFlags |= 0x1000u;
				actor.AuxiliaryFlags = auxFlags;
				alerted = CheckEmergencyHp(hpRatio, actor, ref stateFlags, ref auxFlags, ref alerted);
			}
		}
		else if (!(hpRatio > 0.75f))
		{
			auxFlags |= 0x08u;
			stateFlags |= 0x04u;
			actor.StateFlags = stateFlags;
			actor.AuxiliaryFlags = auxFlags;
			alerted = CheckEmergencyHp(hpRatio, actor, ref stateFlags, ref auxFlags, ref alerted);
		}

		if ((effectFlags & 0x13u) != 0)
		{
			actor.AuxiliaryFlags |= 0x02u;
			stateFlags |= 0x04u;
			actor.StateFlags = stateFlags;
			alerted = true;
		}

		double tpRatio = (double)curTp / maxTp;
		if (maxTp != 0 && !(tpRatio > 0.2f))
		{
			actor.StateFlags = stateFlags | 0x04u;
			actor.AuxiliaryFlags |= 0x10u;
		}

		return alerted;
	}

	/// <summary>
	/// Compares current HP against <see cref="PartnerFollowActor.PreviousHp"/> to tag spike damage (<c>0x40</c>/<c>0x80</c>/<c>0x100</c>)
	/// or healing (<c>0x200</c>) bits in <see cref="PartnerFollowActor.AuxiliaryFlags"/> (<c>0x007AFFC4</c>).
	/// </summary>
	/// <param name="actor">Actor whose HP drop is measured.</param>
	/// <returns><see langword="true"/> when HP changed since <see cref="PartnerFollowActor.PreviousHp"/>; otherwise <see langword="false"/>.</returns>
	[Original(0x007AFFC4)]
	public static bool MonitorHpDamageDrop(PartnerFollowActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		PlayerCharacter? ch = actor.Character;
		short curHp = ch?.CurrentHp ?? 0;
		short maxHp = ch?.MaxHp ?? 0;
		short prevHp = actor.PreviousHp;

		if (prevHp <= 0)
		{
			actor.PreviousHp = curHp;
			return false;
		}

		short hpDrop = (short)(prevHp - curHp);
		if (prevHp < curHp - 1)
		{
			actor.AuxiliaryFlags |= 0x200u;
		}
		else
		{
			double maxHpD = maxHp;
			double dropD = hpDrop;
			if (maxHpD * 0.3f < dropD)
				actor.AuxiliaryFlags |= 0x40u;
			else if (maxHpD * 0.2f < dropD)
				actor.AuxiliaryFlags |= 0x80u;
			else if (dropD > maxHpD * 0.01f)
				actor.AuxiliaryFlags |= 0x100u;
		}

		actor.PreviousHp = curHp;
		return hpDrop != 0;
	}

	/// <summary>
	/// Sorts threat entries in place over inclusive index range [<paramref name="low"/>, <paramref name="high"/>]
	/// by ascending <see cref="PartnerThreatEntry.DistanceSquared"/> (<c>0x007ADA38</c>).
	/// </summary>
	/// <param name="entries">Threat array to partition and sort.</param>
	/// <param name="low">Inclusive start index.</param>
	/// <param name="high">Inclusive end index.</param>
	[Original(0x007ADA38)]
	public static void SortEnemyThreatEntries(PartnerThreatEntry[] entries, int low, int high)
	{
		ArgumentNullException.ThrowIfNull(entries);
		while (low < high)
		{
			float pivot = entries[high].DistanceSquared;
			int left = low - 1;
			int right = high;

			while (true)
			{
				left++;
				while (entries[left].DistanceSquared < pivot)
					left++;

				right--;
				while (left < right && entries[right].DistanceSquared > pivot)
					right--;

				if (left >= right || left >= PartnerThreatList.Capacity || right >= PartnerThreatList.Capacity)
					break;

				(entries[left], entries[right]) = (entries[right], entries[left]);
			}

			(entries[left], entries[high]) = (entries[high], entries[left]);
			SortEnemyThreatEntries(entries, low, left - 1);
			low = left + 1;
		}
	}

	/// <summary>
	/// Scans active enemy colliders within <paramref name="radius"/> of <paramref name="origin"/>, populating and sorting
	/// <see cref="PartnerFollowActor.Threats"/> (<c>0x007AF2A0</c>).
	/// </summary>
	/// <param name="actor">Scanning partner actor.</param>
	/// <param name="radius">Maximum planar detection radius.</param>
	/// <param name="origin">World-space scan origin.</param>
	/// <returns><see langword="true"/> when at least one enemy collider fell within range; otherwise <see langword="false"/>.</returns>
	[Original(0x007AF2A0)]
	public static bool ScanHostileColliders(PartnerFollowActor actor, float radius, Vector3 origin)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (actor.Entity is { } selfEntity)
			_ = FieldEntityRegistry.GetTeamAffiliation(selfEntity);

		actor.Threats.Clear();
		int start = FieldEntityRegistry.NpcCount;
		int end = start + FieldEntityRegistry.EnemyCount;
		if (start >= end)
			return false;

		bool found = false;
		float maxDistSq = radius * radius;
		for (int i = start; i < end; i++)
		{
			FieldEntityEntry? candidate = FieldEntityRegistry.Entities[i];
			if (!IsTargetableEnemyCollider(candidate) || (candidate!.Flags & EntityActiveCollisionMask) == 0)
				continue;

			EntityColliderState? colState = candidate.ColliderState;
			EntityColliderEntry[]? colEntries = colState?.Entries;
			if (colState is null || colEntries is null || colState.EntryCount <= 0)
				continue;

			for (int ci = 0; ci < colState.EntryCount; ci++)
			{
				EntityColliderEntry entry = colEntries[ci];
				if ((entry.Field18 & ColliderHostileBit) == 0)
					continue;

				double distSq = origin.PlanarDistanceSquared(entry.WorldCenter);
				if (distSq < maxDistSq)
				{
					found = true;
					if (!TryRecordThreatEntry(actor.Threats, candidate.EntityId, ci, (float)distSq))
						break;
				}
			}
		}

		SortEnemyThreatEntries(actor.Threats.Entries, 0, actor.Threats.Count - 1);
		return found;
	}

	/// <summary>
	/// Scans hostile colliders within <paramref name="radius"/> of <paramref name="actor"/>'s current entity position
	/// and sets bit <c>0x02</c> in <see cref="PartnerFollowActor.StateFlags"/> when enemies are found (<c>0x007AFC2C</c>).
	/// </summary>
	/// <param name="actor">Scanning actor.</param>
	/// <param name="radius">Maximum planar detection radius.</param>
	/// <returns><see langword="true"/> when enemies were found; otherwise <see langword="false"/>.</returns>
	[Original(0x007AFC2C)]
	public static bool DetectHostileInRange(PartnerFollowActor actor, float radius)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 origin = actor.Entity?.Position ?? default;
		if (!ScanHostileColliders(actor, radius, origin))
			return false;

		actor.StateFlags |= 0x02u;
		return true;
	}

	/// <summary>
	/// Scans all colliders attached to a specific entity identified by <paramref name="targetEntityId"/> within
	/// <paramref name="radius"/> of <paramref name="origin"/> (<c>0x007AFCA8</c>).
	/// </summary>
	/// <param name="actor">Scanning partner actor.</param>
	/// <param name="radius">Maximum planar distance threshold.</param>
	/// <param name="origin">World-space scan origin.</param>
	/// <param name="targetEntityId">16-bit target entity identifier.</param>
	/// <returns><see langword="true"/> when at least one collider fell within range; otherwise <see langword="false"/>.</returns>
	[Original(0x007AFCA8)]
	public static bool ScanHostileCollidersForTarget(
		PartnerFollowActor actor,
		float radius,
		Vector3 origin,
		ushort targetEntityId)
	{
		ArgumentNullException.ThrowIfNull(actor);
		actor.Threats.Clear();

		FieldEntityEntry? candidate = FieldEntityRegistry.FindById(targetEntityId) as FieldEntityEntry;
		if (!IsTargetableEnemyCollider(candidate))
			return false;

		EntityColliderState? colState = candidate!.ColliderState;
		EntityColliderEntry[]? colEntries = colState?.Entries;
		if (colState is null || colEntries is null || colState.EntryCount <= 0)
			return false;

		bool found = false;
		float maxDistSq = radius * radius;
		for (int ci = 0; ci < colState.EntryCount; ci++)
		{
			double distSq = origin.PlanarDistanceSquared(colEntries[ci].WorldCenter);
			if (distSq < maxDistSq)
			{
				found = true;
				if (!TryRecordThreatEntry(actor.Threats, candidate.EntityId, ci, (float)distSq))
					break;
			}
		}

		SortEnemyThreatEntries(actor.Threats.Entries, 0, actor.Threats.Count - 1);
		return found;
	}

	/// <summary>
	/// Checks whether <paramref name="targetEntityId"/> has any collider within <paramref name="radius"/> of <paramref name="actor"/>,
	/// setting bit <c>0x02</c> in <see cref="PartnerFollowActor.StateFlags"/> when matched (<c>0x007AFC68</c>).
	/// </summary>
	/// <param name="actor">Scanning actor.</param>
	/// <param name="radius">Maximum planar detection radius.</param>
	/// <param name="targetEntityId">16-bit target entity identifier.</param>
	/// <returns><see langword="true"/> when within range; otherwise <see langword="false"/>.</returns>
	[Original(0x007AFC68)]
	public static bool DetectHostileNearTarget(PartnerFollowActor actor, float radius, ushort targetEntityId)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 origin = actor.Entity?.Position ?? default;
		if (!ScanHostileCollidersForTarget(actor, radius, origin, targetEntityId))
			return false;

		actor.StateFlags |= 0x02u;
		return true;
	}

	/// <summary>
	/// Evaluates target movement, health/status, and <c>30.0</c>-unit hostile threats, switching to emergency protection
	/// actions <c>9</c> or <c>12</c> (<c>0x007AF1A8</c>).
	/// </summary>
	/// <param name="state">Partner follow/combat state.</param>
	[Original(0x007AF1A8)]
	public static void UpdateOwnerProtectionAndCombat(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor target = state.Target ?? throw new InvalidOperationException("Target actor is required.");

		UpdateActorMovementFlag(target);
		MonitorActorHealthAndStatus(target);

		if ((target.AuxiliaryFlags & 0x02u) != 0)
		{
			if (state.RecoveryTick == 0)
			{
				state.ActionTimer = 0;
				SetPartnerAction(state, 9);
			}
			state.RecoveryTick++;
		}
		else
		{
			state.RecoveryTick = 0;
		}

		Vector3 targetPos = target.Entity?.Position ?? default;
		if (!ScanHostileColliders(target, 30.0f, targetPos))
			return;

		target.StateFlags |= 0x02u;
		if ((target.AuxiliaryFlags & 0x08u) != 0)
		{
			int idleTick = state.IdleTick;
			if (idleTick == 0)
			{
				state.ActionTimer = 0;
				SetPartnerAction(state, 12);
				idleTick = state.IdleTick;
			}
			state.PriorityTick++;
			if (idleTick >= 700)
				state.IdleTick = 0;
		}
		else
		{
			state.IdleTick = 0;
		}
	}

	/// <summary>
	/// Updates distance to followed target, scans enemy/obstacle colliders around the owner probe, rotates facing angle
	/// toward <see cref="PartnerFollowState.AnchorPosition"/>, and handles damage drop action reactions (<c>0x007AF7EC</c>).
	/// </summary>
	/// <param name="state">Partner follow/combat state.</param>
	[Original(0x007AF7EC)]
	public static void UpdateTargetTrackingAndLock(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor target = state.Target ?? throw new InvalidOperationException("Target actor is required.");
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");

		Vector3 targetPos = target.Entity?.Position ?? default;
		Vector3 ownerPos = owner.Entity?.Position ?? default;
		state.PlanarDistanceSquaredToTarget = (float)targetPos.PlanarDistanceSquared(ownerPos);

		if (state.HasPriorityTarget != 0)
			DetectHostileNearTarget(owner, state.ScanRange, target.ClientIndex);
		else
			DetectHostileInRange(owner, state.ScanRange);

		MonitorActorHealthAndStatus(owner);

		double yaw = Math.Atan2(state.AnchorPosition.X - ownerPos.X, state.AnchorPosition.Z - ownerPos.Z);
		owner.HeadingY = (int)(yaw * AngleFullTurn / AngleTwoPi);

		FieldEntityEntry? probe = owner.ProbeEntity;
		if (probe is not null && owner.Entity is not null)
		{
			probe.Position = owner.Entity.Position;
			probe.RotationY = owner.HeadingY;

			int total = FieldEntityRegistry.NpcCount + FieldEntityRegistry.EnemyCount + FieldEntityRegistry.ObjectCount;
			for (int i = FieldEntityRegistry.NpcCount; i < total; i++)
			{
				FieldEntityEntry? candidate = FieldEntityRegistry.Entities[i];
				if (candidate is null || (candidate.Flags & 0x80000000u) != 0)
					continue;

				EntityColliderEntry? hit = EntityColliderSet.CheckEntityCollisionWithinDistanceSquared(probe, candidate, 10000.0f);
				if (hit is null)
					continue;

				if ((candidate.Flags & EntityObstacleCollisionMask) != 0)
				{
					if ((hit.Field18 & ColliderExcludedMask) == 0)
					{
						owner.MatchedObstacleCollider = hit.Clone();
						owner.MatchedObstacleRotationY = candidate.RotationY;
						owner.StateFlags |= 0x20u;
						break;
					}
				}
				else if ((candidate.Flags & EntityActiveCollisionMask) != 0 && (hit.Field18 & ColliderExcludedMask) == 0)
				{
					owner.StateFlags |= 0x80u;
					break;
				}
			}
		}

		if (MonitorHpDamageDrop(owner))
		{
			uint aux = owner.AuxiliaryFlags;
			if ((aux & 0x40u) != 0)
			{
				state.ActionTimer = 0;
				SetPartnerAction(state, 14);
			}
			else if ((aux & 0x80u) != 0)
			{
				state.ActionTimer = 0;
				SetPartnerAction(state, 15);
			}
			else if ((aux & 0x200u) != 0)
			{
				if (state.NavigationMode != 8)
				{
					if ((state.NavigationFlags & 0x10000u) != 0)
					{
						state.NavigationFlags &= ~0x10000u;
					}
					else if (state.HasPriorityTarget == 0)
					{
						state.ActionTimer = 0;
						SetPartnerAction(state, 17);
					}
				}
			}
			else
			{
				state.ActionTimer = 0;
				SetPartnerAction(state, 16);
			}
		}

		if (!UpdateActorMovementFlag(owner))
		{
			if (state.NavigationMode == 1)
			{
				if ((owner.StateFlags & 0x80u) != 0)
				{
					state.BlockedStreak = 0;
					state.PreviousStreak = 0;
				}
				else
				{
					state.BlockedStreak++;
					int prev = state.PreviousStreak + 1;
					state.PreviousStreak = (sbyte)(prev < 30 ? prev : 30);
				}
			}
		}
		else if (owner.Entity is { } ownerEntity)
		{
			owner.FlankReferencePoint = ownerEntity.PreviousPosition;
			state.BlockedStreak = 0;
			state.PreviousStreak = 0;
		}
	}

	/// <summary>
	/// Broadcasts a partner destination move subcommand (<c>0x40</c>, length <c>4</c>) (<c>0x007B298C</c>).
	/// </summary>
	/// <param name="state">Partner follow state whose destination is transmitted.</param>
	[Original(0x007B298C)]
	public static void DispatchFollowSubcommand(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor? owner = state.Owner;
		if (owner is null)
			return;

		byte[] record = new byte[16];
		record[0] = 0x40;
		record[1] = 4;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2, 2), owner.ClientIndex);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(4, 4), state.Destination.X);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(8, 4), state.Destination.Z);
		uint flags = ((owner.Character?.EffectFlags ?? owner.Entity?.Flags ?? 0) & 0x100000u) != 0 ? 8u : 0u;
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(12, 4), flags);
		PlayerItemHotbar.DispatchSubcommand(record);
	}

	/// <summary>
	/// Broadcasts a partner stop/arrive subcommand (<c>0x42</c>, length <c>3</c>) (<c>0x007B29F0</c>).
	/// </summary>
	/// <param name="state">Partner follow state whose destination is transmitted.</param>
	[Original(0x007B29F0)]
	public static void DispatchArriveSubcommand(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor? owner = state.Owner;
		if (owner is null)
			return;

		byte[] record = new byte[12];
		record[0] = 0x42;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2, 2), owner.ClientIndex);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(4, 4), state.Destination.X);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(8, 4), state.Destination.Z);
		PlayerItemHotbar.DispatchSubcommand(record);
	}

	/// <summary>
	/// Updates casting action state for <paramref name="techniqueId"/>, validates cast eligibility, and dispatches
	/// subcommand <c>0x47</c> (<c>0x007B2BC0</c>).
	/// </summary>
	/// <param name="state">Partner follow/combat state.</param>
	/// <param name="techniqueId">Technique identifier (<c>15</c> = Resta, <c>16</c> = Anti, attack otherwise).</param>
	[Original(0x007B2BC0)]
	public static void CastPartnerTechnique(PartnerFollowState state, int techniqueId)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");
		PlayerCharacter ch = owner.Character ?? throw new InvalidOperationException("Owner PlayerCharacter is required.");

		state.ActionTimer = 0;
		if (techniqueId is 15 or 16)
			SetPartnerAction(state, 0x16);
		else if (techniqueId is 0 or 3 or 6)
			SetPartnerAction(state, 0x17);
		else
			SetPartnerAction(state, 2);

		if (!ch.CanUsePaletteTechnique(techniqueId))
			return;

		if (techniqueId == 15)
			state.NavigationFlags |= 0x10000u;

		int effLevel = TechniqueStatCalculator.ResolveEffectiveTechniqueLevel(ch.TechniqueLevels, (short)techniqueId);
		ushort targetSlot;
		ushort targetCollider;
		if (techniqueId is 15 or 16)
		{
			targetSlot = state.Target?.ClientIndex ?? 0;
			targetCollider = 0;
		}
		else
		{
			targetSlot = (ushort)owner.TargetEntityId;
			targetCollider = (ushort)owner.TargetColliderIndex;
		}

		byte[] record = new byte[12];
		record[0] = 0x47;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2, 2), owner.ClientIndex);
		record[4] = (byte)techniqueId;
		record[6] = (byte)effLevel;
		record[7] = 1;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8, 2), targetSlot);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10, 2), targetCollider);
		PlayerItemHotbar.DispatchSubcommand(record);
	}

	private static bool CheckEmergencyHp(
		double hpRatio,
		PartnerFollowActor actor,
		ref uint stateFlags,
		ref uint auxFlags,
		ref bool alerted)
	{
		alerted = true;
		if (!(hpRatio > 0.1f))
		{
			auxFlags |= 0x800u;
			stateFlags |= 0x04u;
			actor.AuxiliaryFlags = auxFlags;
			actor.StateFlags = stateFlags;
			return true;
		}

		actor.AuxiliaryFlags = auxFlags;
		return true;
	}

	private static bool TryRecordThreatEntry(PartnerThreatList threats, ushort entityId, int colliderIdx, float distSq)
	{
		int count = threats.Count;
		threats.Entries[count] = new PartnerThreatEntry
		{
			EntityId = entityId,
			ColliderIndex = colliderIdx,
			DistanceSquared = distSq,
		};
		if (count >= 9)
			return false;

		threats.Count = count + 1;
		return true;
	}

	internal static void SetPartnerAction(PartnerFollowState state, int actionId)
	{
		if (state.ActionId != actionId)
		{
			state.ActionId = actionId;
			state.NavigationFlags |= 0x04u;
		}
	}
}
