using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The float and word helpers the attendant ports share.</summary>
internal static class AttendantMemory
{
	/// <summary>Reads a float.</summary>
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>Writes a float.</summary>
	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Reads a sign-extended word.</summary>
	public static int ReadShort(INativeMemory memory, uint address) => unchecked((short)memory.ReadUInt16(address));

	/// <summary>Sets bit 0 of the word at +8 and leaves its other bits, the way the original marks a task for release.</summary>
	public static void MarkForRelease(INativeMemory memory, uint instance) =>
		memory.WriteUInt16(unchecked(instance + 8), (ushort)(memory.ReadUInt16(unchecked(instance + 8)) | 1));

	/// <summary>Reads the model-state word pair the entity's spawn record indexes in the table at 0x00AB02BC; false when the index is out of range.</summary>
	public static bool TryReadStateIndex(INativeMemory memory, uint record, out uint address)
	{
		int index = ReadShort(memory, unchecked(record + 4));
		address = 0;
		if (index < 0 || index > AttendantBaseObject.StateTableLastIndex)
			return false;
		address = unchecked(memory.ReadUInt32(AttendantBaseObject.StateTableGlobal) + (uint)index * 4);
		return true;
	}
}

/// <summary>
/// The attendant object base (vtable <c>0x00B2A440</c>, built on the task entity base <c>0x00770748</c>): a follower that orbits
/// its owner, takes a target, and is drawn with a glow pass; this class holds its state machine and the functions its
/// derived attendant (<see cref="AttendantFollowerObject"/>) shares.
/// </summary>
public static class AttendantBaseObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2A440;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C6058;

	/// <summary>The offset of the position (three floats).</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the previous position (three floats).</summary>
	public const uint PreviousPositionOffset = 0x44;

	/// <summary>The offset of the angle dword.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the flags dword.</summary>
	public const uint FlagsOffset = 0x30;

	/// <summary>The offset of the linked object pointer the attendant keeps its link object in.</summary>
	public const uint LinkOffset = 0xA4;

	/// <summary>The offset of the spawn record pointer.</summary>
	public const uint SpawnRecordOffset = 0x80;

	/// <summary>The offset of the countdown that ends the hit state.</summary>
	public const uint CountdownOffset = 0x8C;

	/// <summary>The offset of the effect position (three floats).</summary>
	public const uint EffectPositionOffset = 0x300;

	/// <summary>The offset of the word state: 0 and 2 look for a target, 3 acts, 4 strikes, 6 ends.</summary>
	public const uint StateOffset = 0x32E;

	/// <summary>The offset of the word latched once the target scan ran.</summary>
	public const uint ScanLatchOffset = 0x330;

	/// <summary>The offset of the target position (three floats).</summary>
	public const uint TargetPositionOffset = 0x33C;

	/// <summary>The offset of the flags dword; bit 1 stops the hover rise.</summary>
	public const uint HoverFlagsOffset = 0x348;

	/// <summary>The offset of the kind dword: 1 scans for partners, 2 follows the target.</summary>
	public const uint KindOffset = 0x34C;

	/// <summary>The offset of the group dword the scan compares.</summary>
	public const uint GroupOffset = 0x350;

	/// <summary>The offset of the target search range.</summary>
	public const uint SearchRangeOffset = 0x354;

	/// <summary>The offset of the strike range.</summary>
	public const uint StrikeRangeOffset = 0x358;

	/// <summary>The offset of the action dword the strike applies.</summary>
	public const uint ActionOffset = 0x35C;

	/// <summary>The offset of the action parameter.</summary>
	public const uint ActionParameterOffset = 0x360;

	/// <summary>The offset of the word holding the target's id (0xFFFF when none).</summary>
	public const uint TargetIdOffset = 0x364;

	/// <summary>The offset of the render parameter block of the glow pass.</summary>
	public const uint GlowBlockOffset = 0x368;

	/// <summary>The offset of the draw angle dword.</summary>
	public const uint DrawAngleOffset = 0x378;

	/// <summary>The offset of the glow model.</summary>
	public const uint GlowModelOffset = 0x37C;

	/// <summary>The offset of the glow texture list.</summary>
	public const uint GlowTexturesOffset = 0x380;

	/// <summary>The global holding the first live index of the entity table.</summary>
	public const uint EntityStartGlobal = 0x00AAE164;

	/// <summary>The global holding the count of the entity table's first section.</summary>
	public const uint EntityCountGlobal = 0x00AAE168;

	/// <summary>The global holding the end index of the entity table.</summary>
	public const uint EntityEndGlobal = 0x00AAE16C;

	/// <summary>The entity table, one pointer per index.</summary>
	public const uint EntityTable = 0x00AAD720;

	/// <summary>The transient hit buffer of sixteen entities.</summary>
	public const uint HitBuffer = 0x00AAD6E0;

	/// <summary>The table of state word pairs indexed by the spawn record.</summary>
	public const uint StateTableGlobal = 0x00AB02BC;

	/// <summary>The last valid index of the state table.</summary>
	public const int StateTableLastIndex = 0xB9F;

	/// <summary>The sound id table indexed by the sound index (<c>0x00807E78</c>).</summary>
	public const uint SoundTable = 0x00932AA0;

	/// <summary>The global holding the render flags.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The global the render flags are saved in around the glow pass.</summary>
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The render parameter block that ends the glow pass.</summary>
	public const uint DefaultRenderBlock = 0x009FF9B0;

	/// <summary>The float global the follow step compares the squared distance with.</summary>
	public const uint FollowLimitGlobal = 0x00A8EF7C;

	/// <summary>The class id globals of the attendants that answer the partner scan.</summary>
	public static readonly uint[] PartnerTypeGlobals = [0x009C6098, 0x009C609C, 0x009C60A0, 0x009C60A4];

	/// <summary>The bits of 400.0f, the range the draw asks the in-view check for.</summary>
	public const uint DrawRangeBits = 0x43C80000;

	/// <summary>The bits of 20.0f, the height the draw asks the in-view check for.</summary>
	public const uint DrawHeightBits = 0x41A00000;

	/// <summary>The bits of 1.5f the puff effect's two scale fields receive.</summary>
	public const uint PuffScaleBits = 0x3FA00000;

	/// <summary>The float constants of the hover and follow steps (25.0f lift, 0.5f blend).</summary>
	private const float HoverLift = 25.0f;

	private const float HoverBlend = 0.5f;

	private const float HoverStart = 1.0f;

	private const float ScaledResultFactor = 0.1f;

	/// <summary>The float every return-by-st0 function of this family yields (the constant at 0x00932BDC, 0x00932BD4 and 0x00932BCC).</summary>
	public const float ZeroResult = 0.0f;

	/// <summary>The (address, bits) pairs <see cref="InitializeConstants"/> stores, in the original's order.</summary>
	public static readonly (uint Address, uint Value)[] ConstantWrites =
	[
		(0x00A8EF80, 0x47742400), (0x00A8EF84, 0x3F800000), (0x00A8EF88, 0x41000000), (0x00A8EF8C, 0x3FC00000),
		(0x00A8EF7C, 0x40000000), (0x00A8EF90, 0x442F0000), (0x00A8EEC4, 0x3F800000), (0x00A8EEC8, 0x3F800000),
		(0x00A8EECC, 0x3F933333), (0x00A8EED0, 0x3F933333), (0x00A8EED4, 0x3F933333), (0x00A8EED8, 0x3FA66666),
		(0x00A8EEDC, 0x3FA66666), (0x00A8EEE0, 0x3FB9999A), (0x00A8EEE4, 0x3FB9999A), (0x00A8EEE8, 0x3FB9999A),
		(0x00A8EF0C, 0x3F800000), (0x00A8EF10, 0x3F800000), (0x00A8EF14, 0x3F933333), (0x00A8EF18, 0x3F933333),
		(0x00A8EF1C, 0x3FA66666), (0x00A8EF20, 0x3FA66666), (0x00A8EF24, 0x3FA66666), (0x00A8EF28, 0x3FA66666),
		(0x00A8EF2C, 0x3FA66666), (0x00A8EF30, 0x3FB9999A), (0x00A8EF34, 0x3FB9999A), (0x00A8EF48, 0x3FB9999A),
		(0x00A8EF4C, 0x3FB9999A), (0x00A8EF50, 0x3F800000), (0x00A8EF54, 0x3F800000), (0x00A8EF58, 0x3F800000),
		(0x00A8EF5C, 0x3F800000), (0x00A8EF60, 0x3F800000), (0x00A8EF64, 0x3F800000), (0x00A8EF68, 0x3F800000),
		(0x00A8EF6C, 0x3F800000), (0x00A8EF78, 0x3F800000),
	];

	/// <summary>
	/// The <c>0x0062DFCC</c> sound step (vtable slot 0x14C of the attendants): plays the sound the sound table lists for the
	/// current sound index (<c>0x00807E78</c>) at the position (<c>0x00814298</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062DFCC)]
	public static void PlayAmbientSound(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int index = host.GetSoundIndex();
		host.PlayPositionedSound(memory.ReadUInt32(unchecked(SoundTable + (uint)index * 4)), unchecked(instance + PositionOffset), 0, 0);
	}

	/// <summary>
	/// The <c>0x0062DFF0</c> puff effect step (vtable slot 0x150): spawns effect 0x45 at the effect position (<c>0x0050B510</c>) and
	/// sets the record's two scale words at +0x44 and +0x48 to 1.5f.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062DFF0)]
	public static void SpawnPuffEffect(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		SpawnScaledPuff(instance, memory, host);
	}

	internal static void SpawnScaledPuff(uint instance, INativeMemory memory, IAttendantHost host)
	{
		uint effect = host.SpawnEffect(unchecked(instance + EffectPositionOffset), 0x45);
		if (effect != 0)
		{
			memory.WriteUInt32(unchecked(effect + 0x44), PuffScaleBits);
			memory.WriteUInt32(unchecked(effect + 0x48), PuffScaleBits);
		}
	}

	/// <summary>
	/// The <c>0x0062E014</c> draw (vtable slot 2): in state 3 and when the in-view check (slot 0x24, range 400, height 20) passes,
	/// draws the body at the position rotated by the draw angle, then the glow model with fog off and the glow render block.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E014)]
	public static void Draw(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (AttendantMemory.ReadShort(memory, unchecked(instance + StateOffset)) != 3)
			return;
		if (host.IsInView(instance, DrawRangeBits, DrawHeightBits) == 0)
			return;
		host.PushMatrix();
		host.Translate(unchecked(instance + PositionOffset));
		host.RotateY(0, memory.ReadUInt32(unchecked(instance + DrawAngleOffset)));
		DrawBody(instance, memory, host);
		host.DisableFog();
		uint flags = memory.ReadUInt32(RenderFlagsGlobal);
		memory.WriteUInt32(SavedRenderFlagsGlobal, flags);
		memory.WriteUInt32(RenderFlagsGlobal, flags | 0x20);
		host.ApplyRenderBlock(unchecked(instance + GlowBlockOffset));
		DrawGlow(instance, memory, host);
		host.ApplyRenderBlock(DefaultRenderBlock);
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));
		host.RestoreFog();
		host.PopMatrix();
	}

	/// <summary>The <c>0x0062E0A8</c> body draw: binds the texture list at +0x24 and draws the model at +0x34.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E0A8)]
	public static void DrawBody(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BindTextures(memory.ReadUInt32(unchecked(instance + 0x24)));
		host.DrawModel(memory.ReadUInt32(unchecked(instance + 0x34)));
	}

	/// <summary>The <c>0x0062E0C0</c> glow draw: binds the texture list at +0x380 and draws the model at +0x37C.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E0C0)]
	public static void DrawGlow(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BindTextures(memory.ReadUInt32(unchecked(instance + GlowTexturesOffset)));
		host.DrawModel(memory.ReadUInt32(unchecked(instance + GlowModelOffset)));
	}

	/// <summary>
	/// The <c>0x0062E0DC</c> update (vtable slot 1): idle while paused (<c>0x004F7C84</c> is 1); otherwise runs the update hook
	/// (slot 0x144) and the hover step, then by state: 0 and 2 look for a target and publish the target position, 3 counts down
	/// (to state 4 below zero) and follows or scans by kind, 4 strikes the hit entities and ends in state 6.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E0DC)]
	public static void Update(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetPauseState() == 1)
			return;
		host.UpdateHook(instance);
		StepHover(instance, memory, host);
		int state = AttendantMemory.ReadShort(memory, unchecked(instance + StateOffset));
		if (state == 0 || state == 2)
		{
			AcquireTarget(instance, memory, host);
			PublishTargetPosition(instance, memory);
			return;
		}
		if (state == 3)
		{
			uint countdown = memory.ReadUInt32(unchecked(instance + CountdownOffset));
			memory.WriteUInt32(unchecked(instance + CountdownOffset), unchecked(countdown - 1));
			if (unchecked((int)countdown) < 0)
				memory.WriteUInt16(unchecked(instance + StateOffset), 4);
			uint kind = memory.ReadUInt32(unchecked(instance + KindOffset));
			if (kind == 1)
			{
				if (AttendantMemory.ReadShort(memory, unchecked(instance + ScanLatchOffset)) == 0)
				{
					int first = unchecked((int)memory.ReadUInt32(EntityStartGlobal));
					memory.WriteUInt16(unchecked(instance + ScanLatchOffset), 1);
					uint end = memory.ReadUInt32(EntityEndGlobal);
					for (int index = first; index < unchecked((int)end); index++)
					{
						if (AlertPartner(instance, memory.ReadUInt32(unchecked(EntityTable + (uint)index * 4)), memory, host))
							end = memory.ReadUInt32(EntityEndGlobal);
					}
				}
				PlaceAtTarget(instance, memory, host);
			}
			else if (kind == 2)
				FollowTarget(instance, memory, host);
			else
				PlaceAtTarget(instance, memory, host);
			host.BroadcastTargetProbe(instance, -1);
			return;
		}
		if (state != 4)
			return;
		host.SetColliderFlags(instance, 0, 2);
		memory.WriteUInt32(unchecked(memory.ReadUInt32(unchecked(instance + LinkOffset)) + 0xC), memory.ReadUInt32(unchecked(instance + StrikeRangeOffset)));
		host.ClearHitBuffer();
		host.CollectHits(instance);
		host.ApplyHits(instance);
		for (uint slot = 0; slot < 0x40; slot += 4)
		{
			uint entity = memory.ReadUInt32(unchecked(HitBuffer + slot));
			if (host.IsEntityLive(entity) == 0)
				continue;
			float result = host.ApplyAction(entity, instance, memory.ReadUInt32(unchecked(instance + ActionOffset)),
				memory.ReadUInt32(unchecked(instance + ActionParameterOffset)), 0, -1, -1);
			if (unchecked((int)memory.ReadUInt32(unchecked(instance + ActionOffset))) < 5)
				host.ApplyScaledResult(entity, instance, (float)((double)result * ScaledResultFactor));
		}
		memory.WriteUInt16(unchecked(instance + StateOffset), 6);
		host.ClearColliderFlags(instance, 0, 1);
		host.ApplyStrength(instance, 0, 1.0f);
	}

	/// <summary>Reports a partner of a scan back to the state-3 attendant and returns whether it did (the original then reloads the end index).</summary>
	private static bool AlertPartner(uint instance, uint other, INativeMemory memory, IAttendantHost host)
	{
		if (other == 0 || other == instance)
			return false;
		uint type = memory.ReadUInt32(unchecked(other + 4));
		bool partner = false;
		foreach (uint global in PartnerTypeGlobals)
		{
			if (type == memory.ReadUInt32(global))
			{
				partner = true;
				break;
			}
		}
		if (!partner || memory.ReadUInt32(unchecked(other + KindOffset)) != 1)
			return false;
		if (memory.ReadUInt32(unchecked(other + GroupOffset)) != memory.ReadUInt32(unchecked(instance + GroupOffset)))
			return false;
		if (memory.ReadUInt16(unchecked(other + 0x1C)) < 0x4000)
			return false;
		uint record = memory.ReadUInt32(unchecked(other + SpawnRecordOffset));
		if (record == 0 || !AttendantMemory.TryReadStateIndex(memory, record, out uint pair))
			return false;
		ushort second = memory.ReadUInt16(unchecked(pair + 2));
		memory.WriteUInt16(unchecked(other + StateOffset), 3);
		host.ReportStateRecord(other, 3, second);
		return true;
	}

	/// <summary>
	/// The <c>0x0062E3E0</c> placement: copies the target position (+0x33C) to the position (+0x38) and updates the colliders
	/// (<c>0x007B999C</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E3E0)]
	public static void PlaceAtTarget(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint x = memory.ReadUInt32(unchecked(instance + TargetPositionOffset));
		uint y = memory.ReadUInt32(unchecked(instance + TargetPositionOffset + 4));
		memory.WriteUInt32(unchecked(instance + PositionOffset), x);
		memory.WriteUInt32(unchecked(instance + PositionOffset + 4), y);
		memory.WriteUInt32(unchecked(instance + PositionOffset + 8), memory.ReadUInt32(unchecked(instance + TargetPositionOffset + 8)));
		host.TransformColliders(instance);
	}

	/// <summary>
	/// The <c>0x0062E404</c> hover step: while bit 1 of the hover flags is clear, eases the target height (+0x340) up toward the
	/// position's height plus 25 and sets the bit on arrival; once set, adds 0x800 to the angle (+0x5C) and the sine
	/// (<c>0x0082DCBC</c>) of it to the target height.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E404)]
	public static void StepHover(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint flags = memory.ReadUInt32(unchecked(instance + HoverFlagsOffset));
		uint heightAddress = unchecked(instance + TargetPositionOffset + 4);
		if ((flags & 2) == 0)
		{
			double limit = (double)HoverLift + AttendantMemory.ReadSingle(memory, unchecked(instance + 0x54));
			double height = AttendantMemory.ReadSingle(memory, heightAddress);
			double eased = ((double)HoverStart + height) + (limit - height) * HoverBlend;
			if (eased >= limit)
			{
				AttendantMemory.WriteSingle(memory, heightAddress, (float)limit);
				memory.WriteUInt32(unchecked(instance + HoverFlagsOffset), flags | 2);
				return;
			}
			AttendantMemory.WriteSingle(memory, heightAddress, (float)eased);
			return;
		}
		uint angle = unchecked(memory.ReadUInt32(unchecked(instance + 0x5C)) + 0x800);
		memory.WriteUInt32(unchecked(instance + 0x5C), angle);
		float sine = host.Sine(unchecked((int)angle));
		AttendantMemory.WriteSingle(memory, heightAddress, (float)((double)AttendantMemory.ReadSingle(memory, heightAddress) + sine));
	}

	/// <summary>
	/// The <c>0x0062E478</c> follow step (state 3, kind 2): without a live target (id word 0xFFFF or no target entity) returns to
	/// state 2; otherwise remembers the position, steps toward the target (limited to the follow limit global), eases the height
	/// toward the target's height plus 25, resolves the push-out, updates the body and sets the angle toward the move.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E478)]
	public static void FollowTarget(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint target = host.GetTarget(instance);
		if (memory.ReadUInt16(unchecked(instance + TargetIdOffset)) == 0xFFFF || target == 0)
		{
			memory.WriteUInt16(unchecked(instance + StateOffset), 2);
			return;
		}
		uint x = memory.ReadUInt32(unchecked(instance + PositionOffset));
		uint y = memory.ReadUInt32(unchecked(instance + PositionOffset + 4));
		uint z = memory.ReadUInt32(unchecked(instance + PositionOffset + 8));
		memory.WriteUInt32(unchecked(instance + PreviousPositionOffset), x);
		memory.WriteUInt32(unchecked(instance + PreviousPositionOffset + 4), y);
		memory.WriteUInt32(unchecked(instance + PreviousPositionOffset + 8), z);
		float[] step =
		[
			AttendantMemory.ReadSingle(memory, unchecked(target + PositionOffset)),
			BitConverter.UInt32BitsToSingle(y),
			AttendantMemory.ReadSingle(memory, unchecked(target + PositionOffset + 8)),
		];
		host.SubtractVector(step, unchecked(instance + PositionOffset));
		float limit = AttendantMemory.ReadSingle(memory, FollowLimitGlobal);
		if ((double)host.LengthSquared(step) > limit)
		{
			host.Normalize(step);
			step[0] = (float)((double)step[0] * limit);
			step[2] = (float)((double)step[2] * limit);
		}
		host.AddVector(unchecked(instance + PositionOffset), step);
		host.ResolvePushOut(instance);
		double lifted = (double)HoverLift + AttendantMemory.ReadSingle(memory, unchecked(target + PositionOffset + 4));
		double previous = AttendantMemory.ReadSingle(memory, unchecked(instance + PreviousPositionOffset + 4));
		AttendantMemory.WriteSingle(memory, unchecked(instance + PositionOffset + 4), (float)(previous + (lifted - previous) * HoverBlend));
		host.UpdateBodyCenter(instance);
		memory.WriteUInt32(unchecked(instance + AngleOffset),
			unchecked((uint)FloatingPointMath.TruncateToInt32(Math.Atan2(step[0], step[2]) * 65536.0 / 6.283184051513672)));
		host.TransformColliders(instance);
	}

	/// <summary>
	/// The <c>0x0062E590</c> target search: asks for a target within the search range (+0x354, <c>0x007714CC</c>), stores its id
	/// word at +0x364 and, when one was found, makes it the target (<c>0x007706B0</c>) and reports its state record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>: the raw search result when nothing was found, otherwise the stored id word.</returns>
	[Original(0x0062E590)]
	public static uint AcquireTarget(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint result = host.FindTargetId(instance, memory.ReadUInt32(unchecked(instance + SearchRangeOffset)), 0);
		memory.WriteUInt16(unchecked(instance + TargetIdOffset), (ushort)result);
		if ((ushort)result == 0xFFFF)
			return result;
		host.SetTarget(instance, host.GetPlayer((ushort)result));
		ReportStateRecord(instance, memory, host);
		return memory.ReadUInt16(unchecked(instance + TargetIdOffset));
	}

	/// <summary>
	/// The <c>0x0062E5D4</c> state report: for an entity id of 0x4000 or more with a spawn record whose state index is in range,
	/// sets state 3 and reports the record (state 3 with the table's second word, <c>0x007B5038</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E5D4)]
	public static void ReportStateRecord(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt16(unchecked(instance + 0x1C)) < 0x4000)
			return;
		uint record = memory.ReadUInt32(unchecked(instance + SpawnRecordOffset));
		if (record == 0 || !AttendantMemory.TryReadStateIndex(memory, record, out uint pair))
			return;
		ushort second = memory.ReadUInt16(unchecked(pair + 2));
		memory.WriteUInt16(unchecked(instance + StateOffset), 3);
		host.ReportStateRecord(instance, 3, second);
	}

	/// <summary>
	/// The <c>0x0062E634</c> idle step (vtable slot 0x160): state 2, sets bit 1 of the collider flags (<c>0x007B52C4</c>), clears
	/// bit 0x40000 of the flags, updates the body, the colliders and plays the sound (slot 0x14C).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E634)]
	public static void EnterIdle(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt16(unchecked(instance + StateOffset), 2);
		host.SetColliderFlags(instance, 0, 1);
		memory.WriteUInt32(unchecked(instance + FlagsOffset), memory.ReadUInt32(unchecked(instance + FlagsOffset)) & 0xFFFBFFFF);
		host.UpdateBodyCenter(instance);
		host.TransformColliders(instance);
		host.PlaySound(instance);
	}

	/// <summary>
	/// The <c>0x0062E674</c> candidate check (vtable slot 20, ret 8): false when a link of the candidate's slot (id below 4) is
	/// still active in the link list at +0x18, false for the target itself in kind 2, and otherwise whether the candidate is
	/// a live player (word +0x32C is 1).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="candidate">The candidate entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0062E674)]
	public static int IsValidCandidate(uint instance, uint candidate, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return CheckCandidate(instance, candidate, memory, host);
	}

	/// <summary>The <c>0x0062E7F0</c> candidate check (vtable slot 21, ret 0x10): the same check as <see cref="IsValidCandidate"/> taking two unused further arguments.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="candidate">The candidate entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0062E7F0)]
	public static int IsValidCandidateWide(uint instance, uint candidate, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return CheckCandidate(instance, candidate, memory, host);
	}

	private static int CheckCandidate(uint instance, uint candidate, INativeMemory memory, IAttendantHost host)
	{
		uint target = host.GetTarget(instance);
		if (candidate != 0 && memory.ReadUInt16(unchecked(candidate + 0x1C)) < 4)
		{
			uint link = memory.ReadUInt32(unchecked(instance + 0x18));
			while (link != 0)
			{
				if (memory.ReadUInt16(unchecked(candidate + 0x1C)) == memory.ReadUInt16(unchecked(link + 0xA8))
					&& memory.ReadUInt32(unchecked(link + 0xA4)) != 2)
					return 0;
				link = memory.ReadUInt32(unchecked(link + 0x10));
			}
		}
		if (memory.ReadUInt32(unchecked(instance + KindOffset)) == 2 && candidate == target)
			return 0;
		return AttendantMemory.ReadShort(memory, unchecked(candidate + 0x32C)) == 1 ? 1 : 0;
	}

	/// <summary>
	/// The <c>0x0062E6F0</c> reaction (vtable slot 24, ret 0x18): for a live player below id 4 without an active link, with an
	/// action of 0 to 4 or 0x13, applies strength 1.0 (slot 0x5C); always returns the zero constant.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="entity">The first argument: the player.</param>
	/// <param name="action">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float the original leaves in <c>st(0)</c>.</returns>
	[Original(0x0062E6F0)]
	public static float ReactToAction(uint instance, uint entity, int action, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (entity == 0)
			return ZeroResult;
		uint id = memory.ReadUInt16(unchecked(entity + 0x1C));
		if (id < 4)
		{
			uint link = memory.ReadUInt32(unchecked(instance + 0x18));
			while (link != 0)
			{
				if (id == memory.ReadUInt16(unchecked(link + 0xA8)) && memory.ReadUInt32(unchecked(link + 0xA4)) != 2)
					return ZeroResult;
				link = memory.ReadUInt32(unchecked(link + 0x10));
			}
		}
		if (id >= 4 || AttendantMemory.ReadShort(memory, unchecked(entity + 0x32C)) != 1)
			return ZeroResult;
		if ((action >= 0 && action <= 4) || action == 0x13)
			host.ApplyStrength(instance, 0, 1.0f);
		return ZeroResult;
	}

	/// <summary>
	/// The <c>0x0062E77C</c> reaction (vtable slot 25, ret 8): like <see cref="ReactToAction"/> without the action filter; a live
	/// player whose word +0x116 is set receives strength 1.0 (slot 0x5C).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="entity">The first argument: the player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float the original leaves in <c>st(0)</c>.</returns>
	[Original(0x0062E77C)]
	public static float ReactToPlayer(uint instance, uint entity, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (entity != 0)
		{
			uint id = memory.ReadUInt16(unchecked(entity + 0x1C));
			uint link = id < 4 ? memory.ReadUInt32(unchecked(instance + 0x18)) : 0;
			while (link != 0)
			{
				if (id == memory.ReadUInt16(unchecked(link + 0xA8)) && memory.ReadUInt32(unchecked(link + 0xA4)) != 2)
					return ZeroResult;
				link = memory.ReadUInt32(unchecked(link + 0x10));
			}
		}
		if (AttendantMemory.ReadShort(memory, unchecked(entity + 0x32C)) == 1 && AttendantMemory.ReadShort(memory, unchecked(entity + 0x116)) != 0)
			host.ApplyStrength(instance, 0, 1.0f);
		return ZeroResult;
	}

	/// <summary>
	/// The <c>0x0062E86C</c> hit report (vtable slot 23, ret 8): for an entity id of 0x4000 or more whose spawn record state index
	/// is in range, sets state 5 and reports the record with the table's second word (<c>0x007B5038</c>); returns the zero constant.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float the original leaves in <c>st(0)</c>.</returns>
	[Original(0x0062E86C)]
	public static float ReportHit(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt16(unchecked(instance + 0x1C)) >= 0x4000)
		{
			uint record = memory.ReadUInt32(unchecked(instance + SpawnRecordOffset));
			if (record != 0 && AttendantMemory.TryReadStateIndex(memory, record, out uint pair))
			{
				ushort second = memory.ReadUInt16(unchecked(pair + 2));
				memory.WriteUInt16(unchecked(instance + StateOffset), 5);
				host.ReportStateRecord(instance, 5, second);
			}
		}
		return ZeroResult;
	}

	/// <summary>
	/// The <c>0x0062E8EC</c> state record handler (vtable slot 4, ret 8): a record of state 3 enters state 3 as in
	/// <see cref="EnterIdle"/> and stores the record in the state table; one of state 5 (after the death effects when the second
	/// argument is 1) releases the entity, marks the task and stores the record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The record address (two words).</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E8EC)]
	public static void HandleStateRecord(uint instance, uint record, int flag, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int state = AttendantMemory.ReadShort(memory, record);
		if (state == 5)
		{
			if (flag == 1)
				SpawnDeathEffects(instance, memory, host);
			host.ReleaseEntityResources(instance);
			AttendantMemory.MarkForRelease(memory, instance);
			StoreStateRecord(instance, record, memory);
			return;
		}
		if (state != 3)
			return;
		memory.WriteUInt16(unchecked(instance + StateOffset), 3);
		host.SetColliderFlags(instance, 0, 1);
		memory.WriteUInt32(unchecked(instance + FlagsOffset), memory.ReadUInt32(unchecked(instance + FlagsOffset)) & 0xFFFBFFFF);
		host.UpdateBodyCenter(instance);
		host.TransformColliders(instance);
		host.PlaySound(instance);
		StoreStateRecord(instance, record, memory);
		host.FinishTask(instance);
	}

	private static void StoreStateRecord(uint instance, uint record, INativeMemory memory)
	{
		uint spawn = memory.ReadUInt32(unchecked(instance + SpawnRecordOffset));
		if (spawn == 0 || !AttendantMemory.TryReadStateIndex(memory, spawn, out uint pair))
			return;
		memory.WriteUInt16(pair, memory.ReadUInt16(record));
		memory.WriteUInt16(unchecked(pair + 2), memory.ReadUInt16(unchecked(record + 2)));
	}

	/// <summary>
	/// The <c>0x0062E9E0</c> death effects: spawns effect 0x47 at the effect position (<c>0x0050B510</c>), then runs the effect
	/// slot (0x150) and slot 0x148.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062E9E0)]
	public static void SpawnDeathEffects(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SpawnEffect(unchecked(instance + EffectPositionOffset), 0x47);
		host.SpawnEffectSlot(instance);
		host.Slot148(instance);
	}

	/// <summary>The <c>0x0062EA0C</c> release: deletes the shared model archive at <see cref="AttendantFollowerObject.ArchiveGlobal"/> (<c>0x004066A8</c>, flag 1) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062EA0C)]
	public static void ReleaseArchive(INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(AttendantFollowerObject.ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(AttendantFollowerObject.ArchiveGlobal, 0);
	}

	/// <summary>The <c>0x0062EA2C</c> name lookup (vtable slot 10): the unitxt string of group 0x11 and index 0x10 (<c>0x00792FE8</c>).</summary>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0062EA2C)]
	public static uint GetName(IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.GetUnitxtString(0x11, 0x10);
	}

	/// <summary>
	/// The <c>0x0062EA3C</c> spawn data step (vtable slot 5, ret 4): applies the data (<c>0x007BA33C</c>), runs slot 0x154 (creates the
	/// link) and copies the position to the target position (+0x33C).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The spawn data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062EA3C)]
	public static void ApplySpawnData(uint instance, uint argument, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ApplySetData(instance, argument);
		host.CreateLink(instance);
		uint x = memory.ReadUInt32(unchecked(instance + PositionOffset));
		uint y = memory.ReadUInt32(unchecked(instance + PositionOffset + 4));
		memory.WriteUInt32(unchecked(instance + TargetPositionOffset), x);
		memory.WriteUInt32(unchecked(instance + TargetPositionOffset + 4), y);
		memory.WriteUInt32(unchecked(instance + TargetPositionOffset + 8), memory.ReadUInt32(unchecked(instance + PositionOffset + 8)));
	}

	/// <summary>
	/// The <c>0x0062EBF4</c> constant initializer: stores the float constants of the attendants' tuning tables (the follow limit,
	/// the area scale table at 0x00A8EEC0 and its companions) at their globals.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0062EBF4)]
	public static void InitializeConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		foreach ((uint address, uint value) in ConstantWrites)
			memory.WriteUInt32(address, value);
	}

	/// <summary>
	/// The <c>0x0062ED74</c> constructor (ret 4): runs the base constructor (<c>0x00770748</c>), stores the vtable and the class id
	/// and clears the state, target and render fields; the flags gain 0x60000000 and lose 0x40000.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062ED74)]
	public static uint Construct(uint instance, uint argument, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructAttendantBase(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		memory.WriteUInt32(unchecked(instance + 0x358), 0);
		memory.WriteUInt16(unchecked(instance + ScanLatchOffset), 0);
		memory.WriteUInt32(unchecked(instance + SearchRangeOffset), 0);
		memory.WriteUInt32(unchecked(instance + ActionOffset), 0);
		memory.WriteUInt16(unchecked(instance + TargetIdOffset), 0xFFFF);
		uint flags = memory.ReadUInt32(unchecked(instance + FlagsOffset)) | 0x60000000;
		memory.WriteUInt32(unchecked(instance + ActionParameterOffset), 0);
		memory.WriteUInt32(unchecked(instance + HoverFlagsOffset), 0);
		memory.WriteUInt32(unchecked(instance + GlowBlockOffset), 0);
		memory.WriteUInt32(unchecked(instance + DrawAngleOffset), 0);
		memory.WriteUInt32(unchecked(instance + FlagsOffset), flags & 0xFFFBFFFF);
		memory.WriteUInt32(unchecked(instance + 0x36C), 0);
		memory.WriteUInt32(unchecked(instance + 0x370), 0);
		memory.WriteUInt32(unchecked(instance + 0x374), 0);
		return instance;
	}

	/// <summary>The <c>0x0062EE7C</c> destructor: stores <see cref="Vtable"/> and runs the base destructor (<c>0x00770660</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062EE7C)]
	public static void Destroy(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyAttendantBase(instance);
	}

	/// <summary>
	/// The <c>0x00630128</c> link creator (vtable slot 0x154 of the base): allocates 0xAC bytes (<c>0x005CABA4</c>), constructs the link
	/// (<see cref="AttendantLinkObject.Construct"/>) for the display slot at 0x00A9C4F4 and copies the two position vectors at +0x50 and +0x38.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630128)]
	public static void CreateLink(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint link = host.Allocate(AttendantLinkObject.Size);
		if (link == 0)
			return;
		AttendantLinkObject.Construct(link, instance, memory.ReadUInt16(AttendantFollowerObject.DisplaySlotGlobal), memory, host);
		CopyVectors(instance, link, memory);
	}

	internal static void CopyVectors(uint source, uint destination, INativeMemory memory)
	{
		for (uint offset = 0; offset < 12; offset += 4)
			memory.WriteUInt32(unchecked(destination + 0x50 + offset), memory.ReadUInt32(unchecked(source + 0x50 + offset)));
		for (uint offset = 0; offset < 12; offset += 4)
			memory.WriteUInt32(unchecked(destination + 0x38 + offset), memory.ReadUInt32(unchecked(source + 0x38 + offset)));
	}

	internal static void PublishTargetPosition(uint instance, INativeMemory memory)
	{
		uint x = memory.ReadUInt32(unchecked(instance + TargetPositionOffset));
		uint y = memory.ReadUInt32(unchecked(instance + TargetPositionOffset + 4));
		uint z = memory.ReadUInt32(unchecked(instance + TargetPositionOffset + 8));
		memory.WriteUInt32(unchecked(instance + EffectPositionOffset), x);
		memory.WriteUInt32(unchecked(instance + EffectPositionOffset + 4), y);
		memory.WriteUInt32(unchecked(instance + EffectPositionOffset + 8), z);
		uint link = memory.ReadUInt32(unchecked(instance + LinkOffset));
		memory.WriteUInt32(unchecked(link + 0x1C), x);
		memory.WriteUInt32(unchecked(link + 0x20), y);
		memory.WriteUInt32(unchecked(link + 0x24), z);
	}
}
