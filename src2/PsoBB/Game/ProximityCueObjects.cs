using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the proximity cue objects (the vtables <c>0x00B32DE0</c>, <c>0x00B32E60</c> and <c>0x00B32F30</c>).</summary>
public interface IProximityCueHost
{
	/// <summary>0x005CABA4: allocates an object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint Allocate(int size);

	/// <summary>0x005C2F74: frees an object (cdecl).</summary>
	/// <param name="pointer">The object.</param>
	void Free(uint pointer);

	/// <summary>0x007B4AEC: the field entity base destructor of the first cue (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor of the first cue (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The constructor argument.</param>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007BA1F0: the field entity destructor of the second and third cue (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntity(uint instance);

	/// <summary>0x007BA278: the field entity constructor of the second cue (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The constructor argument.</param>
	void ConstructEntity(uint instance, uint parent);

	/// <summary>0x0065C844: the constructor of the third cue (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument, the task list.</param>
	/// <param name="record">The set data record.</param>
	void ConstructThird(uint instance, uint parent, uint record);

	/// <summary>0x007BA33C: applies the set data record to the object; the original calls it through vtable slot 5 (<c>0x00B32DF4</c> or <c>0x00B32E74</c>; thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The set data record.</param>
	void ApplySetData(uint instance, uint record);

	/// <summary>0x005CDCC0: marks an effect record for release by setting bit 0 of its word at +8 (cdecl, one argument).</summary>
	/// <param name="effect">The effect record.</param>
	void ReleaseEffect(uint effect);

	/// <summary>0x00509DC4: creates an effect record at <paramref name="position"/> displaced by the vector <paramref name="offset"/> (cdecl, four arguments); zero on failure.</summary>
	/// <param name="position">The position record.</param>
	/// <param name="offset">The offset vector.</param>
	/// <param name="effectId">The effect id.</param>
	/// <param name="flags">The flags.</param>
	/// <returns>The effect record, or zero.</returns>
	uint CreateEffect(uint position, uint offset, uint effectId, uint flags);

	/// <summary>0x00508DB8: moves an effect to the position record (thiscall on the effect, one pointer argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="position">The position record.</param>
	void SetEffectPosition(uint effect, uint position);

	/// <summary>0x00508DD0: turns an effect to the angle record (thiscall on the effect, one pointer argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="angles">The angle record.</param>
	void SetEffectAngles(uint effect, uint angles);

	/// <summary>0x004FBEEC: 1 when the byte at <c>0x00A727C4</c> is set, otherwise 0 (no arguments).</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsEffectUpdateSuspended();

	/// <summary>0x0068D5A8: the player of a slot, 0 when none (cdecl, one argument).</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player, or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x0078EA50: the squared planar distance between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	float SquaredDistance(uint first, uint second);

	/// <summary>0x0081137C: ors the low word of <paramref name="bits"/> into the word at +2 of the record at the object's +0x80; 0 when there is no record (cdecl, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="bits">The bits.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint AddEntityBits(uint instance, uint bits);

	/// <summary>0x00661E0C: whether the first player is within the squared range (thiscall on the object, one float argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="squaredRange">The squared range.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsPlayerWithin(uint instance, float squaredRange);

	/// <summary>0x00694C6C: the controller index of the local player (cdecl).</summary>
	/// <returns>The index.</returns>
	uint GetControllerIndex();

	/// <summary>0x007C1160: whether a button of <paramref name="mask"/> is pressed on a controller record (thiscall, one argument, ret 4).</summary>
	/// <param name="controller">The controller record.</param>
	/// <param name="mask">The button mask.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsButtonPressed(uint controller, uint mask);

	/// <summary>0x00689410: whether bit <c>0x100</c> of the player's status flags (+0x33C) is set (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsPlayerLocked(uint player);

	/// <summary>0x0079F218: starts the interaction the first cue is for (no arguments).</summary>
	void StartInteraction();

	/// <summary>Runs the object's virtual <paramref name="function"/> (thiscall, <paramref name="arguments"/> on the stack).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082DBAC: switches the fog off (no arguments).</summary>
	void DisableFog();

	/// <summary>0x0082DAB0: switches the fog back on (no arguments).</summary>
	void RestoreFog();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void Translate(uint vector);

	/// <summary>0x0083A314: rotates a matrix by three angles (matrix in <c>ecx</c>, first angle in <c>edx</c>, two stack arguments, ret 8).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="first">The first angle.</param>
	/// <param name="second">The second angle.</param>
	/// <param name="third">The third angle.</param>
	void RotateAngles(uint matrix, uint first, uint second, uint third);

	/// <summary>0x0082FA0C: scales the rows of a matrix (matrix in <c>ecx</c>, three float arguments, ret 0xC).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="first">The first factor.</param>
	/// <param name="second">The second factor.</param>
	/// <param name="third">The third factor.</param>
	void ScaleRows(uint matrix, uint first, uint second, uint third);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x00835F78: begins the motion state of the draw (<c>ecx</c> = 0, no arguments).</summary>
	void BeginMotion();

	/// <summary>0x0083603C: ends the motion state of the draw (no arguments).</summary>
	void EndMotion();
}

/// <summary>
/// The proximity cues: three small field objects keyed to the area the local player is in. The first (vtable <c>0x00B32DE0</c>) starts an interaction when the player stands
/// within its range and presses the button; the second (<c>0x00B32E60</c>) keeps an effect at its position and removes itself once a player comes within its radius; the third
/// (<c>0x00B32F30</c>) draws a scaled model when the viewer is far enough away and keeps a global sound object up to date.
/// </summary>
public static class ProximityCueObjects
{
	/// <summary>The vtable of the first cue.</summary>
	public const uint FirstVtable = 0x00B32DE0;

	/// <summary>The vtable of the second cue.</summary>
	public const uint SecondVtable = 0x00B32E60;

	/// <summary>The vtable of the third cue.</summary>
	public const uint ThirdVtable = 0x00B32F30;

	/// <summary>The descriptor the first cue stores at +4.</summary>
	public const uint FirstDescriptorGlobal = 0x009C8104;

	/// <summary>The descriptor the second cue stores at +4.</summary>
	public const uint SecondDescriptorGlobal = 0x009C8108;

	/// <summary>The array of 12 slot timers.</summary>
	public const uint SlotTimerTable = 0x00A8F8E8;

	/// <summary>The number of slot timers.</summary>
	public const int SlotCount = 12;

	/// <summary>The value a slot timer is set to.</summary>
	public const uint SlotTimerStart = 0x12C;

	/// <summary>The first cue's tuning triple.</summary>
	public const uint FirstTuningGlobal = 0x00A8F8AC;

	/// <summary>The second cue's tuning triple.</summary>
	public const uint SecondTuningGlobal = 0x00A8F94C;

	/// <summary>The third cue's tuning triple.</summary>
	public const uint ThirdTuningGlobal = 0x00A8F95C;

	/// <summary>The array of the controller records (80 bytes each).</summary>
	public const uint ControllerTable = 0x00AAE75C;

	/// <summary>The button mask of the interaction.</summary>
	public const uint ButtonMaskGlobal = 0x00A0F674;

	/// <summary>The player slot of the local player.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The global that holds the interaction back while it is nonzero.</summary>
	public const uint InteractionBusyGlobal = 0x00AAB218;

	/// <summary>The area id players are compared with.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The pointer to the camera record whose +0x178 is the viewer position.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The sound object the third cue keeps up to date.</summary>
	public const uint SoundObjectGlobal = 0x00A8F970;

	/// <summary>The tag the sound object was last set for.</summary>
	public const uint SoundTagGlobal = 0x00A8F974;

	/// <summary>The tag the third cue compares with <see cref="SoundTagGlobal"/>.</summary>
	public const uint CurrentTagGlobal = 0x00A9C4EC;

	/// <summary>The float limit of the third cue (also the draw range factor).</summary>
	public const uint FarLimitGlobal = 0x00938880;

	/// <summary>The float below which the second cue uses a radius of 30.</summary>
	public const uint MinimumRadiusGlobal = 0x00938878;

	/// <summary>The task list the third cue's factory constructs under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The offset of the third cue's float value (the sound value).</summary>
	public const uint ThirdValueOffset = 0x90;

	/// <summary>The size of the third cue's object.</summary>
	public const int ThirdObjectSize = 0x94;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the angle record of the third cue's draw.</summary>
	public const uint AngleRecordOffset = 0x5C;

	/// <summary>The offset of the float timer or radius of the first cue.</summary>
	public const uint RangeOffset = 0xAC;

	/// <summary>The offset of the second cue's trigger radius.</summary>
	public const uint RadiusOffset = 0x90;

	/// <summary>The offset of the second cue's effect.</summary>
	public const uint EffectOffset = 0x94;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteTuning(uint address, INativeMemory memory)
	{
		memory.WriteUInt32(address, 0x3F800000);
		memory.WriteUInt32(address + 4, 0x41000000);
		memory.WriteUInt32(address + 8, 0x3FC00000);
	}

	/// <summary>The <c>0x0065C24C</c> tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="FirstTuningGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065C24C)]
	public static void InitializeFirstTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		WriteTuning(FirstTuningGlobal, memory);
	}

	/// <summary>The <c>0x0065C3C4</c> tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="SecondTuningGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065C3C4)]
	public static void InitializeSecondTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		WriteTuning(SecondTuningGlobal, memory);
	}

	/// <summary>The <c>0x0065C5E0</c> tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="ThirdTuningGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065C5E0)]
	public static void InitializeThirdTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		WriteTuning(ThirdTuningGlobal, memory);
	}

	/// <summary>The <c>0x0065C235</c> slot timer start (the id arrives in <c>eax</c>): sets the timer of slot <paramref name="id"/> to <see cref="SlotTimerStart"/> when the slot exists.</summary>
	/// <param name="id">The slot id (its low word).</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065C235)]
	public static void StartSlotTimer(uint id, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint slot = id & 0xFFFF;
		if (slot >= SlotCount)
		{
			return;
		}

		memory.WriteUInt32(SlotTimerTable + slot * 4, SlotTimerStart);
	}

	/// <summary>The <c>0x0065C230</c> slot timer start taking the id as a word on the stack (cdecl): runs <see cref="StartSlotTimer"/>.</summary>
	/// <param name="id">The stack dword; its low word is the slot id.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065C230)]
	public static void StartSlotTimerFromStack(uint id, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		StartSlotTimer(id & 0xFFFF, memory);
	}

	/// <summary>The <c>0x0065C1FC</c> slot timer toggle (cdecl, one argument not in functions.tsv): takes the slot id from the word at +4 of the record; clears the timer when it runs, otherwise starts it.</summary>
	/// <param name="record">The record whose word at +4 is the slot id.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065C1FC)]
	public static void ToggleSlotTimer(uint record, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint slot = memory.ReadUInt16(record + 4);
		if (slot < SlotCount && memory.ReadUInt32(SlotTimerTable + slot * 4) != 0)
		{
			memory.WriteUInt32(SlotTimerTable + slot * 4, 0);
			return;
		}

		StartSlotTimer(slot, memory);
	}

	/// <summary>The <c>0x0065C26C</c> deleting destructor of the first cue (vtable slot 0, ret 4): stores <see cref="FirstVtable"/>, runs the entity base destructor and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C26C)]
	public static void DeleteFirst(uint instance, uint flags, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, FirstVtable);
		host.DestroyEntityBase(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x0065C2D0</c> constructor of the first cue (ret 8): runs the entity base constructor, stores <see cref="FirstVtable"/> and the descriptor, applies the set data
	/// and copies the float at +0x68 to the range at +0xAC.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065C2D0)]
	public static uint ConstructFirst(uint instance, uint parent, uint record, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, FirstVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(FirstDescriptorGlobal));
		host.ApplySetData(instance, record);
		memory.WriteUInt32(instance + RangeOffset, memory.ReadUInt32(instance + 0x68));
		return instance;
	}

	/// <summary>
	/// The <c>0x0065C348</c> step of the first cue (vtable slot 1): when the first player is within the squared range at +0xAC, the local controller presses the button, the
	/// local player is neither locked nor busy and no interaction is running, starts the interaction.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C348)]
	public static void StepFirst(uint instance, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double range = Single(memory, instance + RangeOffset);
		if (host.IsPlayerWithin(instance, (float)(range * range)) != 1)
		{
			return;
		}

		uint controller = unchecked(ControllerTable + host.GetControllerIndex() * 80);
		if (host.IsButtonPressed(controller, memory.ReadUInt32(ButtonMaskGlobal)) == 0)
		{
			return;
		}

		uint player = host.GetPlayer(memory.ReadUInt32(LocalPlayerGlobal));
		if (player != 0)
		{
			if (host.IsPlayerLocked(player) != 0 || memory.ReadUInt32(player + 0xDF0) != 0)
			{
				return;
			}
		}

		if (memory.ReadUInt32(InteractionBusyGlobal) != 0)
		{
			return;
		}

		host.StartInteraction();
	}

	/// <summary>The <c>0x0065C408</c> destructor of the second cue: stores <see cref="SecondVtable"/>, marks the effect (+0x94) for release and clears the field, then runs the entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C408)]
	public static void DestroySecond(uint instance, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(instance + EffectOffset);
		memory.WriteUInt32(instance, SecondVtable);
		if (effect != 0)
		{
			host.ReleaseEffect(effect);
			memory.WriteUInt32(instance + EffectOffset, 0);
		}

		host.DestroyEntity(instance);
	}

	/// <summary>The <c>0x0065C3E4</c> deleting destructor of the second cue (ret 4): runs <see cref="DestroySecond"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C3E4)]
	public static void DeleteSecond(uint instance, uint flags, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DestroySecond(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x0065C47C</c> constructor of the second cue (ret 8): runs the entity constructor, stores <see cref="SecondVtable"/> and the descriptor, applies the set data, takes the
	/// trigger radius from +0x68 (30.0 when that is below <see cref="MinimumRadiusGlobal"/> or not a number) and creates the effect 0x1CA with flags 0x40 at the position.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065C47C)]
	public static uint ConstructSecond(uint instance, uint parent, uint record, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, SecondVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(SecondDescriptorGlobal));
		host.ApplySetData(instance, record);
		float radius = Single(memory, instance + 0x68);
		uint bits = memory.ReadUInt32(instance + 0x68);
		memory.WriteUInt32(instance + EffectOffset, 0);
		memory.WriteUInt32(instance + RadiusOffset, radius >= Single(memory, MinimumRadiusGlobal) ? bits : 0x41F00000);
		memory.WriteUInt32(instance + EffectOffset, host.CreateEffect(instance + PositionOffset, instance + AngleRecordOffset, 0x1CA, 0x40));
		return instance;
	}

	/// <summary>
	/// The <c>0x0065C538</c> step of the second cue (vtable slot 1): moves the effect to the position and angles, then unless effect updates are suspended looks for a player of
	/// this area (+0x3F0) in state 1 (+0x32C) within the squared radius at +0x90 and, on the first, ors the bits 8 into the entity record and marks the object for release.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C538)]
	public static void StepSecond(uint instance, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + EffectOffset) != 0)
		{
			host.SetEffectPosition(memory.ReadUInt32(instance + EffectOffset), instance + PositionOffset);
			host.SetEffectAngles(memory.ReadUInt32(instance + EffectOffset), instance + AngleRecordOffset);
		}

		if (host.IsEffectUpdateSuspended() != 0)
		{
			return;
		}

		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0 || memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(AreaGlobal) || unchecked((short)memory.ReadUInt16(player + 0x32C)) != 1)
			{
				continue;
			}

			float squared = host.SquaredDistance(player + PositionOffset, instance + PositionOffset);
			double radius = Single(memory, instance + RadiusOffset);
			if (radius * radius > squared)
			{
				host.AddEntityBits(instance, 8);
				memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
				return;
			}
		}
	}

	/// <summary>The <c>0x0065C624</c> destructor of the third cue: stores <see cref="ThirdVtable"/> and runs the entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C624)]
	public static void DestroyThird(uint instance, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, ThirdVtable);
		host.DestroyEntity(instance);
	}

	/// <summary>The <c>0x0065C600</c> deleting destructor of the third cue (ret 4): runs <see cref="DestroyThird"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C600)]
	public static void DeleteThird(uint instance, uint flags, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DestroyThird(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x0065C674</c> step of the third cue (vtable slot 1): adds the float at +0x68 to the float at +0x90.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065C674)]
	public static void StepThird(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double sum = (double)Single(memory, instance + ThirdValueOffset) + Single(memory, instance + 0x68);
		memory.WriteUInt32(instance + ThirdValueOffset,BitConverter.SingleToUInt32Bits((float)sum));
	}

	/// <summary>
	/// The <c>0x0065C684</c> draw of the third cue (vtable slot 2): when the object's virtual at +0x24 accepts a reach of 1500.0 (400.0 when the word at +0x84 is not positive) and a
	/// radius of the far limit times the scale at +0x70, and the squared distance to the viewer is not below the far limit, refreshes the sound object when the area tag changed, then draws
	/// the model turned by the angles at +0x5C..+0x64 and scaled by +0x70, +0x6C and +0x70.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C684)]
	public static void DrawThird(uint instance, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint reach = unchecked((int)memory.ReadUInt32(instance + 0x84)) > 0 ? 0x44BB8000u : 0x43C80000u;
		float radius = (float)((double)Single(memory, FarLimitGlobal) * Single(memory, instance + 0x70));
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
		if (host.CallVirtual(instance, function, [reach, BitConverter.SingleToUInt32Bits(radius)]) == 0)
		{
			return;
		}

		float squared = host.SquaredDistance(instance + PositionOffset, memory.ReadUInt32(CameraGlobal) + 0x178);
		if (!(squared >= Single(memory, FarLimitGlobal)))
		{
			return;
		}

		uint tag = memory.ReadUInt32(CurrentTagGlobal);
		if (tag != memory.ReadUInt32(SoundTagGlobal))
		{
			uint holder = memory.ReadUInt32(SoundObjectGlobal);
			memory.WriteUInt32(SoundTagGlobal, tag);
			if (holder != 0)
			{
				int truncated = FloatingPointMath.TruncateToInt32(Single(memory, instance + ThirdValueOffset));
				host.CallVirtual(holder, memory.ReadUInt32(memory.ReadUInt32(holder) + 4), [0, unchecked((uint)(int)(short)truncated)]);
			}
		}

		if (memory.ReadUInt32(SoundObjectGlobal) != 0)
		{
			host.BeginMotion();
			uint holder = memory.ReadUInt32(SoundObjectGlobal);
			host.CallVirtual(holder, memory.ReadUInt32(memory.ReadUInt32(holder) + 0xC), [0]);
		}

		host.DisableFog();
		host.PushMatrix();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.Translate(instance + PositionOffset);
		host.RotateAngles(0, memory.ReadUInt32(instance + AngleRecordOffset), memory.ReadUInt32(instance + 0x60), memory.ReadUInt32(instance + 0x64));
		host.ScaleRows(0, memory.ReadUInt32(instance + 0x70), memory.ReadUInt32(instance + 0x6C), memory.ReadUInt32(instance + 0x70));
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
		host.RestoreFog();
		uint finish = memory.ReadUInt32(SoundObjectGlobal);
		if (finish != 0)
		{
			host.CallVirtual(finish, memory.ReadUInt32(memory.ReadUInt32(finish) + 0x10), []);
			host.EndMotion();
		}
	}

	/// <summary>
	/// The <c>0x0065C7C8</c> factory of the third cue (cdecl, one argument; not in functions.tsv): allocates <see cref="ThirdObjectSize"/> bytes and, when that succeeds, runs the
	/// constructor <c>0x0065C844</c> with the task list <c>0x00ACA350</c> and the argument.
	/// </summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065C7C8)]
	public static uint CreateThird(uint record, INativeMemory memory, IProximityCueHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ThirdObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		host.ConstructThird(instance, memory.ReadUInt32(TaskListGlobal), record);
		return instance;
	}
}
