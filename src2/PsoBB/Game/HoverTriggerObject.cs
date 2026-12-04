using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the hover trigger object (<see cref="HoverTriggerObject"/>, vtable <c>0x00B267C0</c>).</summary>
public interface IHoverTriggerObjectHost
{
	/// <summary>0x007865E8: the field actor base constructor (thiscall, one argument).</summary>
	void ConstructActorBase(uint instance, uint argument);

	/// <summary>0x00786848, reached through the pointer at 0x00B2690C: copies the spawn record into the actor (thiscall, one argument).</summary>
	void ConstructFromSpawnRecord(uint instance, uint record);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x007B52C4: sets bits in the flags of collider <paramref name="index"/> (thiscall, two arguments).</summary>
	void SetColliderFlags(uint instance, int index, uint bits);

	/// <summary>0x007B52EC: clears bits in the flags of collider <paramref name="index"/> (thiscall, two arguments).</summary>
	void ClearColliderFlags(uint instance, int index, uint bits);

	/// <summary>0x007BA468, vtable slot 0x24: tests whether the object is in view (thiscall, two arguments).</summary>
	int ProbeVisibility(uint instance, uint center, uint radius);

	/// <summary>0x004F7C84: the pause check; the objects do not advance when it returns 1.</summary>
	int CheckPause();

	/// <summary>0x007780A8, vtable slot 0xA4: ticks the actor's status timer; nonzero ends the step (thiscall).</summary>
	int TickStatusTimer(uint instance);

	/// <summary>0x006946A8: broadcasts the object's target probe (cdecl, two arguments).</summary>
	void BroadcastTargetProbe(uint instance, int mode);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st0 (angle in ecx).</summary>
	float SineLookup(int angle);

	/// <summary>0x00772B44: integrates gravity and clamps the actor to the floor, with the contact written to <paramref name="position"/> (thiscall, two arguments).</summary>
	void UpdateGravityAndGroundClamp(uint instance, float height, uint position);

	/// <summary>0x00555974: marks an entity destroyed (thiscall).</summary>
	void MarkDestroyed(uint entity);

	/// <summary>0x00787710: lets the actor rewrite a record in place (thiscall, one argument).</summary>
	void ApplyRecord(uint instance, Span<byte> record);

	/// <summary>0x007866B8, vtable slot 0x144: publishes a record (thiscall, one argument).</summary>
	void PublishRecord(uint instance, ReadOnlySpan<byte> record);

	/// <summary>0x0050B510: spawns a simple effect at a position (cdecl, two arguments).</summary>
	void SpawnSimpleEffect(uint position, int sprite);

	/// <summary>0x00807AC0: the current operation mode.</summary>
	int GetOperationMode();

	/// <summary>0x00814298: plays a sound at a position (cdecl, four arguments).</summary>
	void PlaySound(int sound, uint position, int offset, int flags);

	/// <summary>0x008113BC: marks the sound or effect held at +0x80 for release (cdecl).</summary>
	void ReleaseAttachedEffect(uint instance);

	/// <summary>0x0082D7B0: pushes a copy of the head matrix.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the head matrix by the vector at <paramref name="vector"/> (ecx).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates the head matrix around the vertical axis (matrix 0 in ecx, angle in edx).</summary>
	void RotateY(int angle);

	/// <summary>0x0082E9E4: rotates the head matrix around X (matrix 0 in ecx, angle in edx).</summary>
	void RotateX(int angle);

	/// <summary>0x00830C04: rotates the head matrix around Z (matrix 0 in ecx, angle in edx).</summary>
	void RotateZ(int angle);

	/// <summary>0x00830B74: translates the head matrix (matrix 0 in ecx, three stack arguments).</summary>
	void Translate(float x, float y, float z);

	/// <summary>0x00831290: scales the head matrix by the vector in ecx.</summary>
	void ScaleByVector(float x, float y, float z);

	/// <summary>0x0082FA0C: scales the head matrix rows (matrix 0 in ecx, three stack arguments).</summary>
	void ScaleRows(float first, float second, float third);

	/// <summary>0x00829CC8: makes a texture list current (list in ecx).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x007A8D98: converts the direction at <paramref name="direction"/> to X and Z angles (cdecl, three arguments).</summary>
	void DirectionToAngles(uint direction, out int angleX, out int angleZ);

	/// <summary>0x0082DBAC: switches fog off.</summary>
	void DisableFog();

	/// <summary>0x0082DAB0: switches fog back on unless it is held off.</summary>
	void RestoreFog();

	/// <summary>0x0052D46C: draws the blob shadow (cdecl, one argument).</summary>
	void DrawBlobShadow(int mode);

	/// <summary>0x00772E60: tests the melee hitbox against an attacker (thiscall, two arguments).</summary>
	int TestMeleeHitbox(uint instance, uint attacker, float multiplier);

	/// <summary>0x007732B8: applies the attacker's physical damage, returned in st0 (thiscall, two arguments).</summary>
	float ApplyAttackDamage(uint instance, uint attacker, float multiplier);

	/// <summary>0x0078A468: spawns a floating text popup (cdecl, four arguments).</summary>
	void SpawnTextPopup(ReadOnlySpan<byte> position, uint color, int size, uint text);
}

/// <summary>
/// The hover trigger object (vtable <c>0x00B267C0</c>): a bobbing model chain that opens, spins and closes in six states,
/// and fires a record effect, a sound and a sweep of its neighbours in state 6.
/// </summary>
public static class HoverTriggerObject
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B267C0;

	/// <summary>The global the constructor copies into +0x04.</summary>
	public const uint ObjectIdGlobal = 0x009C4B9C;

	/// <summary>The collider template the constructor registers.</summary>
	public const uint ColliderTemplate = 0x009C4BA0;

	/// <summary>The resource table pointer.</summary>
	public const uint ResourceTableGlobal = 0x00A8EB88;

	/// <summary>The scale gain used by the draw routine.</summary>
	public const uint ScaleGainGlobal = 0x00A8EB6C;

	/// <summary>The per-step increment of the first fade ramp (+0x38C).</summary>
	public const uint FirstRampStepGlobal = 0x00A8EB70;

	/// <summary>The per-step increment of the second ramp (+0x390).</summary>
	public const uint SecondRampStepGlobal = 0x00A8EB74;

	/// <summary>The first of the seven timing constants written by <see cref="InitializeTimingConstants"/>.</summary>
	public const uint TimingConstantsBase = 0x00A8EB6C;

	/// <summary>The base of the 12-byte records indexed by +0x2C.</summary>
	public const uint RecordTableGlobal = 0x00AB02B8;

	/// <summary>The first entity slot index.</summary>
	public const uint EntityStartGlobal = 0x00AAE168;

	/// <summary>The entity slot count.</summary>
	public const uint EntityCountGlobal = 0x00AAE164;

	/// <summary>The entity table.</summary>
	public const uint EntityTable = 0x00AAD720;

	/// <summary>The class descriptor that neighbours must carry in +0x04.</summary>
	public const uint NeighbourClassGlobal = 0x009BDD3C;

	/// <summary>The address of the UTF-16 text <c>MISS</c>.</summary>
	public const uint MissText = 0x00930848;

	/// <summary>The highest valid record index.</summary>
	public const int MaxRecordIndex = 0xB4F;

	private const uint Group = 0x28;
	private const uint RecordIndex = 0x2C;
	private const uint Flags = 0x30;
	private const uint Position = 0x38;
	private const uint Facing = 0x60;
	private const uint State = 0x32E;
	private const uint Textures = 0x24;
	private const uint ModelTree = 0x34;
	private const uint Probe = 0x300;
	private const uint DirectionVector = 0x250;
	private const uint BobAngle = 0x388;
	private const uint BobHeight = 0x384;
	private const uint FirstRamp = 0x38C;
	private const uint SecondRamp = 0x390;
	private const uint Spin = 0x394;
	private const uint GroundContact = 0x398;
	private const uint VisibilityCenter = 0x37C;
	private const uint VisibilityRadius = 0x380;
	private const uint Visible = 0x3A4;
	private const uint Nearby = 0x370;

	private const double BobAngleStep = 2184.0;
	private const double BobAmplitude = 1.0;
	private const double IdleBobBase = 60.0;
	private const double ActiveBobBase = 20.0;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static void CopyVector(INativeMemory memory, uint source, uint destination)
	{
		memory.WriteUInt32(destination, memory.ReadUInt32(source));
		memory.WriteUInt32(destination + 4, memory.ReadUInt32(source + 4));
		memory.WriteUInt32(destination + 8, memory.ReadUInt32(source + 8));
	}

	/// <summary>Builds the object around the spawn record and registers it; returns the object.</summary>
	[Original(0x00618AE4)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		host.ConstructActorBase(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ObjectIdGlobal));
		host.ConstructFromSpawnRecord(instance, spawn);
		CopyVector(memory, instance + Position, instance + 0x2A4);
		CopyVector(memory, instance + 0x2A4, instance + 0x298);
		CopyVector(memory, instance + 0x298, instance + 0x44);
		uint entry = memory.ReadUInt32(memory.ReadUInt32(ResourceTableGlobal) + 0x42C);
		memory.WriteUInt32(instance + ModelTree, memory.ReadUInt32(entry + 8));
		entry = memory.ReadUInt32(memory.ReadUInt32(ResourceTableGlobal) + 0x42C);
		memory.WriteUInt32(instance + Textures, memory.ReadUInt32(entry + 0xC));
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.UpdateColliders(instance);
		host.RegisterFieldEntity(instance);
		host.SetColliderFlags(instance, 0, 0x8000000);
		uint tree = memory.ReadUInt32(instance + ModelTree);
		memory.WriteUInt32(instance + VisibilityCenter, BitConverter.SingleToUInt32Bits(400.0f));
		memory.WriteUInt16(instance + State, 0);
		memory.WriteUInt16(instance + 0x334, 0x12C);
		memory.WriteUInt16(instance + 0x2BC, 0x12C);
		memory.WriteUInt32(instance + VisibilityRadius, memory.ReadUInt32(memory.ReadUInt32(tree + 4) + 0x14));
		memory.WriteUInt32(instance + BobHeight, BitConverter.SingleToUInt32Bits(60.0f));
		memory.WriteUInt32(instance + BobAngle, 0);
		memory.WriteUInt32(instance + FirstRamp, 0);
		memory.WriteUInt32(instance + SecondRamp, 0);
		memory.WriteUInt32(instance + Spin, 0);
		memory.WriteUInt32(instance + GroundContact, memory.ReadUInt32(instance + 0x50));
		memory.WriteUInt32(instance + GroundContact + 4, memory.ReadUInt32(instance + 0x54));
		memory.WriteUInt32(instance + GroundContact + 8, memory.ReadUInt32(instance + 0x58));
		memory.WriteUInt32(instance + Visible, 1);
		return instance;
	}

	/// <summary>Draws the model chain when the visibility probe returns 1, then the shadow pass.</summary>
	[Original(0x00618C90)]
	public static void Draw(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		int visible = host.ProbeVisibility(instance, memory.ReadUInt32(instance + VisibilityCenter), memory.ReadUInt32(instance + VisibilityRadius));
		memory.WriteUInt32(instance + Visible, (uint)visible);
		if (visible == 1)
		{
			host.PushMatrix();
			host.TranslateByVector(instance + Position);
			host.RotateY((int)memory.ReadUInt32(instance + Facing));
			host.BindTextures(memory.ReadUInt32(instance + Textures));
			uint node = memory.ReadUInt32(instance + ModelTree);
			host.TranslateByVector(node + 8);
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PushMatrix();
			node = memory.ReadUInt32(node + 0x2C);
			uint x = memory.ReadUInt32(node + 8);
			float lifted = (float)((double)Single(memory, instance + FirstRamp) + Single(memory, node + 0xC));
			uint z = memory.ReadUInt32(node + 0x10);
			host.Translate(BitConverter.UInt32BitsToSingle(x), lifted, BitConverter.UInt32BitsToSingle(z));
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PopMatrix();
			host.PushMatrix();
			node = memory.ReadUInt32(node + 0x30);
			x = memory.ReadUInt32(node + 8);
			float lowered = (float)((double)Single(memory, node + 0xC) - Single(memory, instance + FirstRamp));
			z = memory.ReadUInt32(node + 0x10);
			host.Translate(BitConverter.UInt32BitsToSingle(x), lowered, BitConverter.UInt32BitsToSingle(z));
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PopMatrix();
			host.PushMatrix();
			node = memory.ReadUInt32(node + 0x30);
			host.TranslateByVector(node + 8);
			host.RotateY((int)memory.ReadUInt32(instance + Spin));
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.DisableFog();
			host.PushMatrix();
			node = memory.ReadUInt32(node + 0x2C);
			host.TranslateByVector(node + 8);
			float stretch = Single(memory, instance + SecondRamp);
			host.ScaleRows(stretch, 1.0f, stretch);
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PopMatrix();
			host.RestoreFog();
			host.PopMatrix();
			host.PopMatrix();
		}

		host.PushMatrix();
		host.DirectionToAngles(instance + DirectionVector, out int angleX, out int angleZ);
		float hover = (float)(0.3f + (double)Single(memory, instance + GroundContact + 4));
		host.Translate(Single(memory, instance + GroundContact), hover, Single(memory, instance + GroundContact + 8));
		host.RotateZ(angleZ);
		host.RotateX(angleX);
		host.RotateY((int)memory.ReadUInt32(instance + Facing));
		host.RotateX(-0x4000);
		float gain = Single(memory, ScaleGainGlobal);
		float scale = (float)(-(double)gain * ((double)Single(memory, instance + BobHeight) - ActiveBobBase) + 1.0);
		host.ScaleByVector(scale, scale, 1.0f);
		host.DrawBlobShadow(0);
		host.PopMatrix();
	}

	/// <summary>Advances the state machine one frame unless the game is paused.</summary>
	[Original(0x00618E90)]
	public static void Step(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		if (host.CheckPause() == 1)
			return;
		int state;
		if ((memory.ReadUInt32(instance + Flags) & 0x800) != 0)
		{
			state = 6;
			memory.WriteUInt16(instance + State, 6);
		}
		else
		{
			if (host.TickStatusTimer(instance) != 0)
			{
				host.UpdateColliders(instance);
				host.BroadcastTargetProbe(instance, -1);
				return;
			}

			state = (short)memory.ReadUInt16(instance + State);
		}

		switch (state)
		{
			case 0:
				StepIdle(instance, memory, host);
				break;
			case 1:
				StepOpen(instance, memory, host);
				break;
			case 2:
				StepExtend(instance, memory, host);
				break;
			case 3:
				StepSpin(instance, memory, host);
				break;
			case 4:
				StepRetract(instance, memory, host);
				break;
			case 5:
				StepClose(instance, memory, host);
				break;
			case 6:
				Collect(instance, memory, host);
				break;
		}

		CopyVector(memory, instance + Position, instance + Probe);
		host.UpdateColliders(instance);
		host.BroadcastTargetProbe(instance, -1);
	}

	private static void StepIdle(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		AdvanceBob(instance, IdleBobBase, memory, host);
		int index = (int)memory.ReadUInt32(EntityStartGlobal);
		int end = (int)(memory.ReadUInt32(EntityCountGlobal) + (uint)index);
		for (; index < end; index++)
		{
			uint other = memory.ReadUInt32(EntityTable + (uint)(index * 4));
			if (other != 0 && other != instance && (memory.ReadUInt32(other + Flags) & 0x800) != 0
				&& memory.ReadUInt32(other + 4) == memory.ReadUInt32(NeighbourClassGlobal)
				&& memory.ReadUInt32(other + Nearby) == 0
				&& (short)memory.ReadUInt16(instance + Group) == (short)memory.ReadUInt16(other + Group))
				memory.WriteUInt16(instance + State, 1);
		}
	}

	/// <summary>The shared bobbing step: advances the angle, then lowers the actor to the floor probe around the sine.</summary>
	private static void AdvanceBob(uint instance, double baseHeight, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		int angle = FloatingPointMath.TruncateToInt32((double)(int)memory.ReadUInt32(instance + BobAngle) + BobAngleStep);
		memory.WriteUInt32(instance + BobAngle, (uint)angle);
		float height = (float)((double)host.SineLookup(angle) * BobAmplitude + baseHeight);
		WriteSingle(memory, instance + BobHeight, height);
		host.UpdateGravityAndGroundClamp(instance, height, instance + GroundContact);
	}

	/// <summary>State 1: bobs while the first ramp rises to 1, then goes to state 2.</summary>
	[Original(0x00619350)]
	public static void StepOpen(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		AdvanceBob(instance, ActiveBobBase, memory, host);
		double ramp = (double)Single(memory, FirstRampStepGlobal) + Single(memory, instance + FirstRamp);
		if (ramp > 1.0f)
		{
			WriteSingle(memory, instance + FirstRamp, 1.0f);
			memory.WriteUInt16(instance + State, 2);
		}
		else
		{
			WriteSingle(memory, instance + FirstRamp, (float)ramp);
		}
	}

	/// <summary>State 2: bobs while the second ramp rises to 1, then clears and sets collider flags and goes to state 3.</summary>
	[Original(0x00619290)]
	public static void StepExtend(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		AdvanceBob(instance, ActiveBobBase, memory, host);
		double ramp = (double)Single(memory, SecondRampStepGlobal) + Single(memory, instance + SecondRamp);
		if (ramp > 1.0f)
		{
			WriteSingle(memory, instance + SecondRamp, 1.0f);
			memory.WriteUInt16(instance + State, 3);
			host.ClearColliderFlags(instance, 0, 0x8000004);
			host.SetColliderFlags(instance, 0, 2);
		}
		else
		{
			WriteSingle(memory, instance + SecondRamp, (float)ramp);
		}
	}

	/// <summary>State 3: bobs while the model spins.</summary>
	[Original(0x00619210)]
	public static void StepSpin(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		AdvanceBob(instance, ActiveBobBase, memory, host);
		memory.WriteUInt32(instance + Spin, memory.ReadUInt32(instance + Spin) + 0x147);
	}

	/// <summary>State 4: the second ramp falls to 0, then goes to state 5.</summary>
	[Original(0x006191D8)]
	public static void StepRetract(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		double ramp = (double)Single(memory, instance + SecondRamp) - Single(memory, SecondRampStepGlobal);
		if (ramp >= 0.0f)
		{
			WriteSingle(memory, instance + SecondRamp, (float)ramp);
		}
		else
		{
			memory.WriteUInt32(instance + SecondRamp, 0);
			memory.WriteUInt16(instance + State, 5);
		}
	}

	/// <summary>State 5: the first ramp falls to 0, then returns to state 0 and sets the collider flag.</summary>
	[Original(0x00619198)]
	public static void StepClose(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		double ramp = (double)Single(memory, instance + FirstRamp) - Single(memory, FirstRampStepGlobal);
		if (ramp >= 0.0f)
		{
			WriteSingle(memory, instance + FirstRamp, (float)ramp);
		}
		else
		{
			memory.WriteUInt32(instance + FirstRamp, 0);
			memory.WriteUInt16(instance + State, 0);
			host.SetColliderFlags(instance, 0, 0x8000000);
		}
	}

	/// <summary>State 6: applies the record, spawns the effects and sound, destroys the matching neighbours and releases the object.</summary>
	[Original(0x00619050)]
	public static void Collect(uint instance, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		int index = (short)memory.ReadUInt16(instance + RecordIndex);
		if (index < 0 || index > MaxRecordIndex)
			return;
		Span<byte> record = stackalloc byte[12];
		uint entry = memory.ReadUInt32(RecordTableGlobal) + (uint)(index * 12);
		BitConverter.TryWriteBytes(record, 1u);
		BitConverter.TryWriteBytes(record[4..], memory.ReadUInt32(entry + 4));
		BitConverter.TryWriteBytes(record[8..], memory.ReadUInt32(entry + 8));
		host.ApplyRecord(instance, record);
		index = (short)memory.ReadUInt16(instance + RecordIndex);
		if (index >= 0 && index <= MaxRecordIndex)
		{
			uint target = memory.ReadUInt32(RecordTableGlobal) + (uint)(index * 12);
			memory.WriteUInt32(target, BitConverter.ToUInt32(record));
			memory.WriteUInt32(target + 4, BitConverter.ToUInt32(record[4..]));
			memory.WriteUInt32(target + 8, BitConverter.ToUInt32(record[8..]));
		}

		host.PublishRecord(instance, record);
		host.SpawnSimpleEffect(instance + Position, 0x45);
		host.SpawnSimpleEffect(instance + Position, 0x46);
		int mode = host.GetOperationMode();
		if (mode < 0x13 || mode > 0x16)
			host.PlaySound(0x13B, instance + Position, 0, 0);
		int slot = (int)memory.ReadUInt32(EntityStartGlobal);
		int end = (int)(memory.ReadUInt32(EntityCountGlobal) + (uint)slot);
		for (; slot < end; slot++)
		{
			uint other = memory.ReadUInt32(EntityTable + (uint)(slot * 4));
			if (other != 0 && other != instance && memory.ReadUInt32(other + 4) == memory.ReadUInt32(NeighbourClassGlobal)
				&& memory.ReadUInt32(other + Nearby) == 0
				&& (short)memory.ReadUInt16(instance + Group) == (short)memory.ReadUInt16(other + Group))
			{
				host.MarkDestroyed(other);
				end = (int)(memory.ReadUInt32(EntityStartGlobal) + memory.ReadUInt32(EntityCountGlobal));
			}
		}

		host.ReleaseAttachedEffect(instance);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>The virtual hit entry: while open it tests the melee hitbox, then takes the attacker's damage or pops up <c>MISS</c>.</summary>
	[Original(0x006193F8)]
	public static float ReceiveMeleeHit(uint instance, uint attacker, uint hitSource, INativeMemory memory, IHoverTriggerObjectHost host)
	{
		if ((short)memory.ReadUInt16(instance + State) == 0)
			return 0.0f;
		if (host.TestMeleeHitbox(instance, attacker, 1.0f) == 0)
		{
			uint source = hitSource != 0 ? hitSource + 0x1C : instance + Probe;
			Span<byte> position = stackalloc byte[12];
			BitConverter.TryWriteBytes(position, memory.ReadUInt32(source));
			BitConverter.TryWriteBytes(position[4..], memory.ReadUInt32(source + 4));
			BitConverter.TryWriteBytes(position[8..], memory.ReadUInt32(source + 8));
			host.SpawnTextPopup(position, 0xFFFF0000, 0x14, MissText);
			return 0.0f;
		}

		return host.ApplyAttackDamage(instance, attacker, 1.0f);
	}

	/// <summary>Stores the object's timing constants.</summary>
	[Original(0x0061949C)]
	public static void InitializeTimingConstants(INativeMemory memory)
	{
		WriteSingle(memory, 0x00A8EB78, 1.0f);
		WriteSingle(memory, 0x00A8EB7C, 8.0f);
		WriteSingle(memory, 0x00A8EB80, 1.5f);
		memory.WriteUInt32(0x00A8EB84, 0x47742400);
		memory.WriteUInt32(TimingConstantsBase, 0x3CCCCCCD);
		memory.WriteUInt32(FirstRampStepGlobal, 0x3DCCCCCD);
		memory.WriteUInt32(SecondRampStepGlobal, 0x3DCCCCCD);
	}
}
