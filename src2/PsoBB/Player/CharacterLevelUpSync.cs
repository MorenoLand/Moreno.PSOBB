using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the character level-up sync (<see cref="CharacterLevelUpSync"/>).</summary>
public interface ICharacterLevelUpSyncHost : INativeObjectHost
{
	/// <summary>0x006A9A78: validates the 20-byte level-up subcommand record (thiscall, <c>ecx</c> points at the record the caller copied to its stack).</summary>
	uint ValidateLevelUpRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0068D5AC: the actor registered under an id, zero for 0xFFFF or an id outside 0..11 (id in <c>eax</c>).</summary>
	uint GetActorById(uint id);

	/// <summary>0x0068A3FC: whether the actor's action mode permits palette execution (thiscall).</summary>
	uint CanRunPaletteAction(uint actor);

	/// <summary>0x006AC420: the actor's first attack scale from the table at 0x00968FC4 (cdecl, one argument, float in st0).</summary>
	float AttackScaleX(uint actor);

	/// <summary>0x006AC434: the actor's second attack scale (cdecl, one argument, float in st0).</summary>
	float AttackScaleY(uint actor);

	/// <summary>0x00770DA4: binds the template, source and target records and the two scales of the actor's combat action (thiscall, five arguments, ret 0x14).</summary>
	void BindCombatAction(uint actor, uint template, uint source, uint target, float scaleX, float scaleY);

	/// <summary>0x00695388: 1 when the player's status bit 4 (+0x964) is set and the check 0x00687C48 returns 0, else 0 (thiscall).</summary>
	uint HasClearableStatusEffect(uint actor);

	/// <summary>0x00695420: clears the player's status effect (thiscall).</summary>
	uint ClearStatusEffect(uint actor);

	/// <summary>0x00789758: constructs the level-up effect in place for an actor id (thiscall, four arguments, ret 0x10).</summary>
	void ConstructLevelUpEffect(uint block, uint actorId, uint mode, uint duration, uint descriptor);

	/// <summary>0x00697C14: queues the per-actor level-up record of an id (cdecl, one argument).</summary>
	void QueueActorLevelUpRecord(uint actorId);

	/// <summary>0x006EB52C: constructs the glow effect in place (thiscall, color record, offset record, count, raw float scale, actor and parent; ret 0x18).</summary>
	void ConstructGlowEffect(uint block, uint color, uint offset, uint count, uint scale, uint actor, uint parent);

	/// <summary>0x00794984: sets the model fade of an actor id to two raw floats (cdecl, three arguments).</summary>
	uint SetActorModelFade(uint actorId, uint first, uint second);

	/// <summary>0x00814298: plays a sound at a position record (cdecl, four arguments; the last three are zero here).</summary>
	uint PlaySound(uint sound, uint position, uint second, uint third);

	/// <summary>0x00807D60: whether the operation mode is an active gameplay mode (no arguments).</summary>
	uint IsGameplayActive();

	/// <summary>0x006AC5CC: the experience a class needs for a level (cdecl, class and level).</summary>
	uint LevelExperience(int classByte, int level);

	/// <summary>0x0069792C: the item in an equipment slot of the list, or zero (thiscall, one argument, ret 4).</summary>
	uint GetEquipSlotItem(uint list, uint slot);

	/// <summary>0x008173B4: whether the object and every parent are unqueued for destruction (thiscall).</summary>
	uint AllParentsUnqueued(uint item);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00698034: fills a 0x1C-byte stat snapshot from the actor, its stats record and the two +0x31C/+0x320 dwords (cdecl, five arguments).</summary>
	void ComputeStatSnapshot(Span<byte> snapshot, uint actor, uint stats, uint first, uint second);

	/// <summary>0x00698150: writes the difference of two stat snapshots (cdecl, three record pointers).</summary>
	void DiffStatSnapshots(ReadOnlySpan<byte> before, ReadOnlySpan<byte> after, Span<byte> difference);

	/// <summary>0x00718388: shows the level-up stat difference of an actor id (cdecl, record pointer and id).</summary>
	uint ShowLevelUpStats(ReadOnlySpan<byte> difference, uint actorId);

	/// <summary>0x006AC570: the 12-byte level record of a class and level, zero when missing (cdecl, two arguments).</summary>
	uint LevelRecord(int classByte, int level);

	/// <summary>0x006AC950: the seven base stat words of a class (cdecl, one argument).</summary>
	uint BaseStatRecord(int classByte);

	/// <summary>0x006AC470: the growth-cap record of a class (cdecl, one argument).</summary>
	uint GrowthCapRecord(int classByte);

	/// <summary>0x00688B8C: whether lobby mode runs alongside local co-op session kind 1 (no arguments).</summary>
	uint IsLobbyCoopSession();
}

/// <summary>
/// The character level-up sync at <c>0x006928E4..0x0069323F</c>: subcommand 0x30, the local level-up, the level and stat recompute and the
/// clamped stat add. The actor keeps its kind at +0x32C, its stats record at +0x2B4 (seven words, level +0x18, experience +0x1C) and its class at +0x961.
/// </summary>
public static class CharacterLevelUpSync
{
	/// <summary>The highest level the recompute reaches.</summary>
	public const int MaxLevel = 0xC7;

	/// <summary>The effect descriptor of a remote level-up whose record mode is 1.</summary>
	public const uint LevelUpDescriptorMode1 = 0x0093C800;

	/// <summary>The effect descriptor of any other remote level-up.</summary>
	public const uint LevelUpDescriptor = 0x0093C818;

	/// <summary>The glow color record global.</summary>
	public const uint GlowColorGlobal = 0x00AAB48C;

	/// <summary>The glow offset record global.</summary>
	public const uint GlowOffsetGlobal = 0x00AAB4F0;

	/// <summary>The effect parent global.</summary>
	public const uint EffectParentGlobal = 0x00ACA344;

	/// <summary>
	/// 0x006928E4: subcommand 0x30 copies the 20-byte record, validates it and finds the actor; a local actor (kind 1) runs <see cref="ApplyLocalLevelUp"/>, any other
	/// takes the six stat words and the level, then the combat action is rebound and, unless status bit 4 is set, the level-up effect spawns.
	/// </summary>
	/// <param name="packet">The received record (cdecl argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The eax the original leaves: 0 on a failed check, else the status-clear or effect-spawn result.</returns>
	[Original(0x006928E4)]
	public static uint HandleLevelUpSubcommand(uint packet, INativeMemory memory, ICharacterLevelUpSyncHost host)
	{
		byte[] record = new byte[20];
		for (int offset = 0; offset < 20; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(offset), memory.ReadUInt32(packet + (uint)offset));
		if (host.ValidateLevelUpRecord(record) == 0)
			return 0;
		uint actor = host.GetActorById(BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(2)));
		if (actor == 0)
			return 0;
		if (unchecked((short)memory.ReadUInt16(actor + 0x32C)) == 1)
		{
			ApplyLocalLevelUp(actor, memory, host);
		}
		else
		{
			for (uint index = 0; index < 6; index++)
				memory.WriteUInt16(memory.ReadUInt32(actor + 0x2B4) + 2 * index, BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(4 + 2 * (int)index)));
			memory.WriteUInt32(memory.ReadUInt32(actor + 0x2B4) + 0x18, unchecked((uint)BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x10))));
		}
		if (host.CanRunPaletteAction(actor) == 0)
			return 0;
		float scaleX = host.AttackScaleX(actor);
		float scaleY = host.AttackScaleY(actor);
		host.BindCombatAction(actor, memory.ReadUInt32(actor + 0x2B4), 0, 0, scaleX, scaleY);
		memory.WriteUInt16(actor + 0x334, memory.ReadUInt16(actor + 0x2BC));
		memory.WriteUInt16(actor + 0x336, memory.ReadUInt16(actor + 0x2BE));
		uint result = host.HasClearableStatusEffect(actor);
		if (result != 0)
			result = host.ClearStatusEffect(actor);
		if ((memory.ReadUInt32(actor + 0x33C) & 4) != 0)
			return result;
		uint descriptor = BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x12)) == 1 ? LevelUpDescriptorMode1 : LevelUpDescriptor;
		return SpawnLevelUpEffect(actor, descriptor, memory, host);
	}

	/// <summary>
	/// 0x00692AA4: plays the local level-up sound, builds the 0x80-byte level-up effect and the 0x64-byte glow effect (each only when allocated),
	/// resets the glow globals and sets the actor's model fade to 1.0 and 0.5.
	/// </summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="descriptor">The effect descriptor (stack argument, ret 4).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The model fade call's eax.</returns>
	[Original(0x00692AA4)]
	public static uint SpawnLevelUpEffect(uint instance, uint descriptor, INativeMemory memory, ICharacterLevelUpSyncHost host)
	{
		PlayLocalLevelUpSound(instance, memory, host);
		uint effect = host.Allocate(0x80);
		if (effect != 0)
			host.ConstructLevelUpEffect(effect, memory.ReadUInt16(instance + 0x1C), 0xFFFFFFFF, 0x3C, descriptor);
		host.QueueActorLevelUpRecord(memory.ReadUInt16(instance + 0x1C));
		memory.WriteUInt32(GlowOffsetGlobal, 0);
		memory.WriteUInt32(GlowOffsetGlobal + 4, 0xBF800000);
		memory.WriteUInt32(GlowOffsetGlobal + 8, 0);
		memory.WriteUInt32(GlowColorGlobal, 0x3F800000);
		memory.WriteUInt32(GlowColorGlobal + 4, 0x3F800000);
		memory.WriteUInt32(GlowColorGlobal + 8, 0x3F4CCCCD);
		memory.WriteUInt32(GlowColorGlobal + 12, 0x3F2147AE);
		uint glow = host.Allocate(0x64);
		if (glow != 0)
			host.ConstructGlowEffect(glow, GlowColorGlobal, GlowOffsetGlobal, 10, 0x3E4CCCCD, instance, memory.ReadUInt32(EffectParentGlobal));
		return host.SetActorModelFade(memory.ReadUInt16(instance + 0x1C), 0x3F800000, 0x3F000000);
	}

	/// <summary>0x00692BF4: plays sound 0x58D when the actor is the local one (kind 1).</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The sound call's eax, or the sign-extended kind when it is not 1.</returns>
	[Original(0x00692BF4)]
	public static uint PlayLocalLevelUpSound(uint instance, INativeMemory memory, ICharacterLevelUpSyncHost host)
	{
		int kind = unchecked((short)memory.ReadUInt16(instance + 0x32C));
		if (kind != 1)
			return unchecked((uint)kind);
		return host.PlaySound(0x58D, 0, 0, 0);
	}

	/// <summary>
	/// 0x00692C14: for the local actor in active gameplay whose experience reaches the next level, takes a stat snapshot with the equipped items' 0x54 hooks,
	/// recomputes level and stats, takes a second snapshot with the 0x50 hooks and shows the difference.
	/// </summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The eax the original leaves: the kind, 0, the next level, the needed experience or the show call's result.</returns>
	[Original(0x00692C14)]
	public static uint ApplyLocalLevelUp(uint instance, INativeMemory memory, ICharacterLevelUpSyncHost host)
	{
		int kind = unchecked((short)memory.ReadUInt16(instance + 0x32C));
		if (kind != 1)
			return unchecked((uint)kind);
		if (host.IsGameplayActive() == 0)
			return 0;
		int next = ClampLevel(unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x18))) + 1;
		if (next > MaxLevel)
			return unchecked((uint)next);
		uint need = host.LevelExperience(unchecked((sbyte)memory.ReadByte(instance + 0x961)), next);
		if (unchecked((int)need) > unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x1C)))
			return need;
		byte[] before = new byte[0x1C];
		byte[] after = new byte[0x1C];
		byte[] difference = new byte[0x1C];
		CallEquippedHooks(instance, 0x54, memory, host);
		host.ComputeStatSnapshot(before, instance, memory.ReadUInt32(instance + 0x2B4), memory.ReadUInt32(instance + 0x31C), memory.ReadUInt32(instance + 0x320));
		RecomputeLevelAndStats(instance, memory, host);
		host.ComputeStatSnapshot(after, instance, memory.ReadUInt32(instance + 0x2B4), memory.ReadUInt32(instance + 0x31C), memory.ReadUInt32(instance + 0x320));
		CallEquippedHooks(instance, 0x50, memory, host);
		host.DiffStatSnapshots(before, after, difference);
		return host.ShowLevelUpStats(difference, memory.ReadUInt16(instance + 0x1C));
	}

	/// <summary>
	/// 0x00692E84: raises the level while the next record's experience (+8) is within the actor's, resets the seven stat words to the class base, adds
	/// the six increment bytes of every record up to the level and the five material bonuses (times 10 in lobby co-op, else 2), each clamped to the growth caps.
	/// A stored level above 199 is not clamped for the increment pass, which then reads records past the 200-record table as the original does.
	/// </summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1.</returns>
	[Original(0x00692E84)]
	public static uint RecomputeLevelAndStats(uint instance, INativeMemory memory, ICharacterLevelUpSyncHost host)
	{
		int classByte = unchecked((sbyte)memory.ReadByte(instance + 0x961));
		int next = ClampLevel(unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x18))) + 1;
		for (int steps = 0; next <= MaxLevel;)
		{
			uint level = host.LevelRecord(classByte, next);
			if (level == 0)
				break;
			uint stats = memory.ReadUInt32(instance + 0x2B4);
			if (unchecked((int)memory.ReadUInt32(level + 8)) > unchecked((int)memory.ReadUInt32(stats + 0x1C)))
				break;
			memory.WriteUInt32(stats + 0x18, unchecked((uint)next));
			next++;
			steps++;
			if (steps >= MaxLevel)
				break;
		}

		uint base_ = host.BaseStatRecord(classByte);
		for (uint offset = 0; offset <= 0xC; offset += 2)
			memory.WriteUInt16(memory.ReadUInt32(instance + 0x2B4) + offset, memory.ReadUInt16(base_ + offset));
		uint record = host.LevelRecord(classByte, 0);
		uint caps = host.GrowthCapRecord(classByte);
		if (record != 0 && unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x18)) > 0)
		{
			for (int index = 0; index < unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x18)); index++)
			{
				record += 0xC;
				for (uint stat = 0; stat < 6; stat++)
				{
					AddClampedStatRegisters(memory.ReadByte(record + stat), unchecked((uint)(short)memory.ReadUInt16(caps + 2 * stat)),
						memory.ReadUInt32(instance + 0x2B4) + 2 * stat, memory);
				}
			}
		}

		uint multiplier = host.IsLobbyCoopSession() != 0 ? 10u : 2u;
		ReadOnlySpan<uint> statOffsets = [0, 2, 4, 8, 0xC];
		for (uint material = 0; material < 5; material++)
		{
			uint offset = statOffsets[(int)material];
			uint increment = unchecked((uint)(short)(memory.ReadByte(instance + 0x384 + material) * multiplier));
			AddClampedStatRegisters(increment, unchecked((uint)(short)memory.ReadUInt16(caps + offset)), memory.ReadUInt32(instance + 0x2B4) + offset, memory);
		}
		return 1;
	}

	/// <summary>0x00693200: the cdecl entry of <see cref="AddClampedStatRegisters"/>, taking the increment and cap words zero-extended from the stack.</summary>
	/// <param name="increment">The increment (low word used).</param>
	/// <param name="address">The stat word.</param>
	/// <param name="cap">The cap (low word used).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The eax of <see cref="AddClampedStatRegisters"/>.</returns>
	[Original(0x00693200)]
	public static uint AddClampedStat(uint increment, uint address, uint cap, INativeMemory memory) =>
		AddClampedStatRegisters((ushort)increment, (ushort)cap, address, memory);

	/// <summary>
	/// 0x0069320E: adds the increment to the stat word as a signed 16-bit sum, storing 0 when it is negative and the cap when the 16-bit excess over the cap is positive.
	/// </summary>
	/// <param name="increment">The increment (<c>eax</c>).</param>
	/// <param name="cap">The cap (<c>ecx</c>).</param>
	/// <param name="address">The stat word (<c>edx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>0 for a negative sum, else the sign-extended 16-bit excess over the cap.</returns>
	[Original(0x0069320E)]
	public static uint AddClampedStatRegisters(uint increment, uint cap, uint address, INativeMemory memory)
	{
		int sum = unchecked((short)(increment + memory.ReadUInt16(address)));
		if (sum < 0)
		{
			memory.WriteUInt16(address, 0);
			return 0;
		}
		int excess = unchecked((short)(sum - (int)cap));
		memory.WriteUInt16(address, excess > 0 ? (ushort)cap : (ushort)sum);
		return unchecked((uint)excess);
	}

	private static int ClampLevel(int level) => level < 0 ? 0 : level > MaxLevel ? MaxLevel : level;

	private static void CallEquippedHooks(uint instance, uint slot, INativeMemory memory, ICharacterLevelUpSyncHost host)
	{
		for (uint index = 0; index < 13; index++)
		{
			uint item = host.GetEquipSlotItem(instance + 0xDF8, index);
			if (item == 0 || host.AllParentsUnqueued(item) == 0)
				continue;
			uint flags = memory.ReadUInt32(item + 0xDC);
			if ((flags & 4) != 0 && (flags & 8) != 0)
				host.CallVirtual(item, memory.ReadUInt32(memory.ReadUInt32(item) + slot), [1]);
		}
	}
}
