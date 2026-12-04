namespace PsoBB.Player;

/// <summary>
/// Represents one queued action/combo slot pair (<c>(short Id, short Flags)</c>).
/// </summary>
public struct PlayerActionQueueSlot
{
	/// <summary>Signed 16-bit target/action slot identifier (<c>-1</c> when empty).</summary>
	public short SlotId;

	/// <summary>Auxiliary 16-bit slot flag word.</summary>
	public short Flags;
}

/// <summary>
/// Holds queued player action command parameters and implements reset/configure/clear helpers (<c>0x006A29B0..0x006A3754</c>).
/// </summary>
public sealed class PlayerActionCommand
{
	/// <summary>Gets or sets the primary action header word at offset <c>+0x00</c>.</summary>
	public short PrimaryAction { get; set; }

	/// <summary>Gets or sets the secondary header word at offset <c>+0x02</c>.</summary>
	public short SecondaryWord { get; set; }

	/// <summary>Gets or sets the duration scalar at offset <c>+0x04</c>.</summary>
	public float DurationScalar { get; set; }

	/// <summary>Gets or sets the command flags bitmask at offset <c>+0x08</c>.</summary>
	public uint CommandFlags { get; set; }

	/// <summary>Gets or sets the action sub-identifier at offset <c>+0x0C</c>.</summary>
	public short ActionId { get; set; }

	/// <summary>Gets or sets the auxiliary 16-bit parameter at offset <c>+0x0E</c>.</summary>
	public short ActionSubParam { get; set; }

	/// <summary>Gets or sets the 32-bit target/effect parameter at offset <c>+0x10</c>.</summary>
	public int TargetParameter { get; set; }

	/// <summary>Gets or sets the cleared status field at offset <c>+0x14</c>.</summary>
	public int AuxiliaryState { get; set; }

	/// <summary>Gets or sets the command opcode/type at offset <c>+0x18</c>.</summary>
	public int CommandType { get; set; }

	/// <summary>Gets or sets the blend timer limit at offset <c>+0x1C</c>.</summary>
	public float TimerLimit { get; set; }

	/// <summary>Gets or sets weight A at offset <c>+0x20</c>.</summary>
	public float WeightA { get; set; }

	/// <summary>Gets or sets weight B at offset <c>+0x24</c>.</summary>
	public float WeightB { get; set; }

	/// <summary>Gets or sets extra vector/state words <c>+0x28</c> and <c>+0x2C</c>.</summary>
	public int ExtraWord28 { get; set; }

	/// <summary>Gets or sets extra state word <c>+0x2C</c>.</summary>
	public int ExtraWord2C { get; set; }

	/// <summary>Gets the 10-entry queued slot table.</summary>
	public PlayerActionQueueSlot[] QueueSlots { get; } = new PlayerActionQueueSlot[10];

	/// <summary>
	/// Clears <see cref="PlayerCharacter.EffectFlags"/> bit <c>0x200</c> and secondary interaction state on the player.
	/// </summary>
	/// <param name="player">The target player character.</param>
	/// <returns>The updated <see cref="PlayerCharacter.EffectFlags"/>.</returns>
	[Original(0x006A29B0)]
	public static uint ClearInteractionFlags(PlayerCharacter player)
	{
		uint updated = player.EffectFlags & ~0x200u;
		player.EffectFlags = updated;
		player.InteractionField378 = 0;
		player.SecondaryPoseFlags &= ~0x40u;
		Array.Clear(player.AuxActionFields);
		return updated;
	}

	/// <summary>
	/// Clears combat interaction and lock flags on the player, returning <c>0xFFFF</c> if a sub-target header is attached.
	/// </summary>
	/// <param name="player">The target player character.</param>
	/// <returns><c>0xFFFF</c> when <see cref="PlayerCharacter.CombatActionTargetId"/> was non-null; otherwise updated pose flags.</returns>
	[Original(0x006A2A90)]
	public static uint ClearCombatInteractionFlags(PlayerCharacter player)
	{
		uint updated = player.SecondaryPoseFlags & ~0x40u;
		player.StatusFlags &= ~0x80u;
		player.EffectFlags &= ~0x400000u;
		player.SecondaryPoseFlags = updated;
		if (player.CombatActionTargetId.HasValue)
		{
			player.CombatActionTargetId = -1;
			return 0xFFFFu;
		}
		return updated;
	}

	/// <summary>
	/// Clears the compact combo slot list and initializes all 10 entries to <c>SlotId = -1, Flags = 0</c>.
	/// </summary>
	/// <returns>Always returns <c>0xFFFF</c>.</returns>
	[Original(0x006A2E30)]
	public int ResetComboSlots()
	{
		PrimaryAction = 0;
		SecondaryWord = 0;
		ResetSlotEntries();
		return 0xFFFF;
	}

	/// <summary>
	/// Initializes the full action command buffer with default weights/timers and empty slots.
	/// </summary>
	/// <returns>Always returns <c>0xFFFF</c>.</returns>
	[Original(0x006A2EBC)]
	public int ResetFullBuffer()
	{
		PrimaryAction = 0;
		SecondaryWord = 0;
		DurationScalar = 1.0f;
		TimerLimit = 20.0f;
		WeightA = 1.0f;
		WeightB = 1.0f;
		ActionId = 0;
		ActionSubParam = 0;
		TargetParameter = 0;
		AuxiliaryState = 0;
		CommandType = 0;
		ExtraWord28 = 0;
		ExtraWord2C = 0;
		ResetSlotEntries();
		return 0xFFFF;
	}

	/// <summary>
	/// Configures command type 6 with an action ID, target parameter, and source-adjusted duration scalar.
	/// </summary>
	/// <param name="source">Source player providing any extra speed/duration bonus.</param>
	/// <param name="actionId">The action identifier.</param>
	/// <param name="targetParameter">The 32-bit target/parameter argument.</param>
	/// <returns>Current <see cref="PrimaryAction"/> value.</returns>
	[Original(0x006A2F54)]
	public int ConfigureAction(PlayerCharacter source, short actionId, int targetParameter)
	{
		CommandType = 6;
		ActionId = actionId;
		TargetParameter = targetParameter;
		float duration = 1.0f;
		DurationScalar = 1.0f;
		ActionSubParam = 0;
		AuxiliaryState = 0;
		CommandFlags &= ~0x1Fu;
		if (source.ActionDurationBonus is float bonus)
		{
			duration += bonus;
			DurationScalar = duration;
		}
		if (PrimaryAction != 0)
			DurationScalar = duration * 1.25f;
		return PrimaryAction;
	}

	/// <summary>
	/// Clears an eight-byte header buffer via <see cref="PlayerSubcommandValidator.ClearCommandHeader"/> and resets command/queue state.
	/// </summary>
	/// <param name="headerBytes">The command header bytes to clear.</param>
	[Original(0x006A3754)]
	public void ResetHeaderedCommand(Span<byte> headerBytes)
	{
		PlayerSubcommandValidator.ClearCommandHeader(headerBytes);
		PrimaryAction = -1;
		SecondaryWord = -1;
		DurationScalar = 0.0f;
		CommandFlags = 0;
		ActionId = 0;
		ActionSubParam = 0;
		TargetParameter = 0;
		AuxiliaryState = 0;
		CommandType = 0;
		TimerLimit = 0.0f;
		WeightA = 0.0f;
		WeightB = 0.0f;
	}

	private void ResetSlotEntries()
	{
		for (int i = 0; i < QueueSlots.Length; i++)
			QueueSlots[i] = new PlayerActionQueueSlot { SlotId = -1, Flags = 0 };
	}
}
