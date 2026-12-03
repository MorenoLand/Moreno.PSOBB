using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The proximity repel object (vtable <c>0x00B36A80</c>): while the player is within reach and nothing blocks it, its first collider is on and it repels the player with an impulse; otherwise the collider is
/// off. The per-player cooldowns live in the words at 0x00A8FF04, the counters at 0x00A8FF0C and the mask at 0x00A8FF1C.
/// </summary>
public static class ProximityRepelObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36A80;

	/// <summary>The global holding the index of the player the object acts on.</summary>
	public const uint PlayerIndexGlobal = 0x00A9C4F4;

	/// <summary>The global the player's +0x3F0 word must match.</summary>
	public const uint PlayerAreaGlobal = 0x00AAFCA0;

	/// <summary>The player flag bits that switch the collider off.</summary>
	public const uint BlockingPlayerFlags = 0x04000E00;

	/// <summary>The cooldown words (one per player, 0xFFFF when free).</summary>
	public const uint CooldownWords = 0x00A8FF04;

	/// <summary>The cooldown counters (one per player).</summary>
	public const uint CooldownCounters = 0x00A8FF0C;

	/// <summary>The mask of the players that have a cooldown.</summary>
	public const uint CooldownMask = 0x00A8FF1C;

	/// <summary>The counter a cooldown starts with.</summary>
	public const uint CooldownStart = 0x3C;

	/// <summary>The global index into the impulse factor table.</summary>
	public const uint DifficultyGlobal = 0x00A9CD68;

	/// <summary>The float the impulse is based on.</summary>
	public const uint ImpulseBaseGlobal = 0x0093AAF0;

	/// <summary>The impulse factors by difficulty.</summary>
	public static readonly float[] ImpulseFactors = [1.0f, 2.0f, 3.0f, 6.0f];

	/// <summary>The float factor <see cref="Draw"/> multiplies the larger collider extent by, and the float it divides by the factor at +0x6C.</summary>
	public const uint ExtentFactorGlobal = 0x0093AAEC, ScaleHintGlobal = 0x0093AAE4;

	/// <summary>The float word 400.0 that <see cref="Draw"/> passes first to the in-view test.</summary>
	public const uint ViewRange = 0x43C80000;

	/// <summary>The 0x00675DFC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675DFC)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISlotGateModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00675E20 destructor: stores the vtable, removes the object from the field entity table, releases its colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675E20)]
	public static void Destroy(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyProximityBase(instance);
	}

	/// <summary>
	/// The 0x00675E88 function (vtable slot 1): with a player of the index in 0x00A9C4F4 whose +0x3F0 matches 0x00AAFCA0, it looks up the player's cooldown. When the player has a blocking flag (0x04000E00 in +0x30)
	/// or the cooldown matches, the first collider is cleared of 0x100 and the player is collided within 10000.0; otherwise the collider gets 0x100 and a player hit within 100.0 repels the player.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675E88)]
	public static void Step(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		uint player = host.FindPlayer(memory.ReadUInt32(PlayerIndexGlobal));
		if (player == 0)
			return;
		if (memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(PlayerAreaGlobal))
			return;
		uint matched = MatchCooldown(memory.ReadUInt16(player + 0x1C), memory.ReadUInt16(instance + 0x1C), memory);
		if ((memory.ReadUInt32(player + 0x30) & BlockingPlayerFlags) != 0 || matched != 0)
		{
			host.ClearColliderFlags(instance, 0, 0x100);
			host.CollidePlayerWithin(instance, player, 0x461C4000);
			return;
		}
		host.SetColliderFlags(instance, 0, 0x100);
		if (host.CollidePlayerRadius(instance, player, 0x42C80000) == 0)
			return;
		Repel(instance, player, memory, host);
	}

	/// <summary>
	/// The 0x00675F1C function (cdecl, index and word): <see cref="MatchCooldown"/> with the index argument and the low word of the second argument. The reads of the cooldown tables are not range checked.
	/// </summary>
	/// <param name="index">The cooldown index.</param>
	/// <param name="value">The value to compare; only the low word counts.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the cooldown holds, else 0.</returns>
	[Original(0x00675F1C)]
	public static uint MatchCooldownEntry(uint index, uint value, INativeMemory memory) => MatchCooldown(index, value, memory);

	/// <summary>
	/// The 0x00675F25 function (index in <c>eax</c>, value in <c>edx</c>): when the index's bit is set in the cooldown mask, a different stored word gives 1; the same word counts the cooldown down by one,
	/// giving 1 while the counter stays above zero and otherwise clearing the cooldown (counter 0, <see cref="ClearCooldown"/>) and giving 0. Without the mask bit the result is 0. The tables are not range checked.
	/// </summary>
	/// <param name="index">The cooldown index.</param>
	/// <param name="value">The value to compare; only the low word counts.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the cooldown holds, else 0.</returns>
	[Original(0x00675F25)]
	public static uint MatchCooldown(uint index, uint value, INativeMemory memory)
	{
		uint bit = 1u << (int)(index & 31);
		if ((memory.ReadUInt32(CooldownMask) & bit) == 0)
			return 0;
		if ((value & 0xFFFF) != memory.ReadUInt16(unchecked(CooldownWords + index * 2)))
			return 1;
		uint counterAddress = unchecked(CooldownCounters + index * 4);
		int counter = unchecked((int)memory.ReadUInt32(counterAddress) - 1);
		if (counter > 0)
		{
			memory.WriteUInt32(counterAddress, unchecked((uint)counter));
			return 1;
		}
		memory.WriteUInt32(counterAddress, 0);
		ClearCooldown(index, memory);
		return 0;
	}

	/// <summary>The 0x00675F78 function (cdecl, one argument): <see cref="ClearCooldown"/> for the index argument.</summary>
	/// <param name="index">The cooldown index.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00675F78)]
	public static void ClearCooldownEntry(uint index, INativeMemory memory) => ClearCooldown(index, memory);

	/// <summary>The 0x00675F7C function (index in <c>eax</c>): clears the index's bit in the cooldown mask and sets its cooldown word to 0xFFFF.</summary>
	/// <param name="index">The cooldown index.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00675F7C)]
	public static void ClearCooldown(uint index, INativeMemory memory)
	{
		memory.WriteUInt32(CooldownMask, memory.ReadUInt32(CooldownMask) & ~(1u << (int)(index & 31)));
		memory.WriteUInt16(unchecked(CooldownWords + index * 2), 0xFFFF);
	}

	/// <summary>
	/// The 0x00675F9C function (thiscall, the player entity, ret 4): applies the impulse of <see cref="ComputeImpulse"/> to the player through its vtable slot 24 (source the object, direction 0, flags 0, -1 and -1),
	/// sets bit 9 of the player's +0x30 and the sign bit of its +0x33C and starts the cooldown of the player's word at +0x1C with the object's word at +0x1C.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="player">The player entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675F9C)]
	public static void Repel(uint instance, uint player, INativeMemory memory, ISlotGateModelHost host)
	{
		float impulse = (float)ComputeImpulse(instance, memory);
		host.ApplyPlayerImpulse(memory.ReadUInt32(memory.ReadUInt32(player) + 0x60), player, instance, SlotGateMemory.Bits(impulse));
		uint flags = memory.ReadUInt32(player + 0x30);
		uint markers = memory.ReadUInt32(player + 0x33C);
		memory.WriteUInt32(player + 0x30, flags | 0x200);
		memory.WriteUInt32(player + 0x33C, markers | 0x80000000);
		StartCooldown(memory.ReadUInt16(player + 0x1C), memory.ReadUInt16(instance + 0x1C), memory);
	}

	/// <summary>
	/// The 0x00676008 function (thiscall, the float result stays in st0): the base float 0x0093AAF0 plus the float at +0x33C of the object, times the factor 1, 2, 3 or 6 chosen by the difficulty at 0x00A9CD68.
	/// The original indexes its on-stack table unchecked and reads the stack for a difficulty outside 0..3.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The value in st0, at double precision.</returns>
	[Original(0x00676008)]
	public static double ComputeImpulse(uint instance, INativeMemory memory)
	{
		int difficulty = unchecked((int)memory.ReadUInt32(DifficultyGlobal));
		double sum = (double)SlotGateMemory.ReadSingle(memory, ImpulseBaseGlobal) + SlotGateMemory.ReadSingle(memory, instance + 0x33C);
		return sum * ImpulseFactors[difficulty];
	}

	/// <summary>The 0x00676044 function (cdecl, index and word): <see cref="StartCooldown"/> with the index argument and the low word of the second argument.</summary>
	/// <param name="index">The cooldown index.</param>
	/// <param name="value">The word to remember; only the low word counts.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00676044)]
	public static void StartCooldownEntry(uint index, uint value, INativeMemory memory) => StartCooldown(index, value, memory);

	/// <summary>The 0x0067604D function (index in <c>eax</c>, word in <c>edx</c>): sets the counter of the index to 0x3C, its cooldown word to the low word of the value and its bit in the cooldown mask.</summary>
	/// <param name="index">The cooldown index.</param>
	/// <param name="value">The word to remember; only the low word counts.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067604D)]
	public static void StartCooldown(uint index, uint value, INativeMemory memory)
	{
		uint bit = 1u << (int)(index & 31);
		memory.WriteUInt32(unchecked(CooldownCounters + index * 4), CooldownStart);
		memory.WriteUInt16(unchecked(CooldownWords + index * 2), (ushort)value);
		memory.WriteUInt32(CooldownMask, memory.ReadUInt32(CooldownMask) | bit);
	}

	/// <summary>
	/// The 0x00676070 function (vtable slot 2): the larger of the two collider floats (+0xC and +0x10) times the factor at 0x0093AAEC is the in-view size; with a model (+0x34) and a positive in-view test
	/// (range 400.0) it draws the model at the position (+0x38) turned by the angle (+0x60) and scaled by the factors at +0x68, +0x6C and +0x68.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676070)]
	public static void Draw(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		uint extents = memory.ReadUInt32(instance + 0xA4);
		float larger = SlotGateMemory.Larger(SlotGateMemory.ReadSingle(memory, extents + 0xC), SlotGateMemory.ReadSingle(memory, extents + 0x10));
		uint model = memory.ReadUInt32(instance + 0x34);
		double size = (double)larger * SlotGateMemory.ReadSingle(memory, ExtentFactorGlobal);
		if (model == 0)
			return;
		if (host.IsInView(memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), instance, ViewRange, SlotGateMemory.Bits((float)size)) == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		uint scale = memory.ReadUInt32(instance + 0x68);
		host.ScaleMatrix(0, scale, memory.ReadUInt32(instance + 0x6C), scale);
		double hint = (double)SlotGateMemory.ReadSingle(memory, ScaleHintGlobal) / SlotGateMemory.ReadSingle(memory, instance + 0x6C);
		host.ReportDrawScale(SlotGateMemory.Bits((float)hint));
		host.DrawModelTree(memory.ReadUInt32(instance + 0x34));
		host.ResetDrawState();
		host.PopMatrix();
	}
}
