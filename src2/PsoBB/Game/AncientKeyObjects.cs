using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the ancient key switch objects (<see cref="AncientKeyBase"/> and its subclasses) and of the ancient door panel.</summary>
public interface IAncientKeyHost : INativeObjectHost
{
	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyMotionObject(uint instance);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The parent task.</param>
	void ConstructMotionObject(uint instance, uint argument);

	/// <summary>0x0061347C: advances the object's motion frame at +0xB0 by the speed at +0xB8, limited by +0xB4 (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void AdvanceMotionFrame(uint instance);

	/// <summary>0x007BA468: whether the object is within draw range (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument, passed through unchanged.</param>
	/// <param name="second">The second argument, passed through unchanged.</param>
	/// <returns>The result; <c>1</c> means in range.</returns>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The collider count.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position record, or zero.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	void PlaySound(int sound, uint position, uint first, uint second);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> of the local player slot (cdecl; the low byte of the result is used).</summary>
	/// <param name="flag">The flag id.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00816DD8: sets switch flag <paramref name="flag"/> of the local player slot (cdecl).</summary>
	/// <param name="flag">The flag id.</param>
	void SetSwitchFlag(uint flag);

	/// <summary>0x00816E60: clears switch flag <paramref name="flag"/> of the local player slot (cdecl).</summary>
	/// <param name="flag">The flag id.</param>
	void ClearSwitchFlag(uint flag);

	/// <summary>0x00807E78: the current area index (cdecl).</summary>
	/// <returns>The area index.</returns>
	int GetAreaIndex();

	/// <summary>0x0068D5A8: the player character in slot <paramref name="slot"/> (cdecl); zero when the slot is empty.</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player's address, or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x007A90A8: the heading from the position record <paramref name="from"/> to <paramref name="to"/> (cdecl).</summary>
	/// <param name="from">The origin position record.</param>
	/// <param name="to">The target position record.</param>
	/// <returns>The heading in turn units.</returns>
	uint HeadingBetween(uint from, uint to);

	/// <summary>0x00694430: asks a player to start action <paramref name="action"/> facing <paramref name="heading"/> (thiscall on the player, two arguments).</summary>
	/// <param name="player">The player's address.</param>
	/// <param name="action">The action id.</param>
	/// <param name="heading">The heading.</param>
	void RequestPlayerAction(uint player, uint action, uint heading);

	/// <summary>0x00694C6C: the controller index of the local player (cdecl).</summary>
	/// <returns>The controller index.</returns>
	uint GetControllerIndex();

	/// <summary>0x007C1160: whether a button of <paramref name="mask"/> is pressed on a controller record (thiscall, one argument).</summary>
	/// <param name="controller">The controller record.</param>
	/// <param name="mask">The button mask.</param>
	/// <returns>Non-zero when pressed.</returns>
	uint IsButtonPressed(uint controller, uint mask);

	/// <summary>0x006946A8: evaluates the object as a target candidate for every player (cdecl, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="mode">The second argument (always -1).</param>
	void BroadcastTargetProbe(uint instance, int mode);

	/// <summary>0x008003E0: sends a 12-byte message record (thiscall, record in <c>ecx</c>).</summary>
	/// <param name="record">The record bytes.</param>
	void SendMessage(ReadOnlySpan<byte> record);

	/// <summary>0x0078EA2C: the squared 3D distance between two position records, returned in <c>st(0)</c> (cdecl).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	float DistanceSquared(uint first, uint second);

	/// <summary>0x0061CDB0: a one-byte no-op that takes three cdecl arguments (a debug print).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	void DebugPrint(uint first, uint second, uint third);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the depth axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the horizontal axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x0083C0A0: scales a matrix by the vector at <paramref name="vector"/> (matrix in <c>ecx</c>, vector in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="vector">The scale vector.</param>
	void ScaleMatrix(uint matrix, uint vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model (cdecl).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, frame on the stack).</summary>
	/// <param name="root">The model root.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame (float bits).</param>
	void DrawPosedModel(uint root, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x0082D710: sets the four-float render color from the record at <paramref name="color"/> (cdecl).</summary>
	/// <param name="color">The color record.</param>
	void SetRenderColor(uint color);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint New(int size);

	/// <summary>0x00857E98: frees heap memory (cdecl).</summary>
	/// <param name="pointer">The block.</param>
	void FreeMemory(uint pointer);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="record">The file record.</param>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name string.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	/// <param name="textures">The texture list.</param>
	void FreeTextureList(uint textures);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);
}

/// <summary>
/// The key switch base (vtable <c>0x00B29620</c>, built on the animated map object <c>0x006132E4</c>): +0xC8 is the key id (-1
/// for none), +0xD0 the state (0 and 1 armed, 2 disabled), +0xD4 whether the key is turned, +0xCC the interaction radius,
/// +0xD8 / +0xDC / +0xE0 a cooldown and +0xE4 the draw check result. The subclasses are <see cref="AncientKey01Object"/>,
/// <see cref="AncientKey02Object"/> and <see cref="AncientDoorPanelObject"/>.
/// </summary>
public static class AncientKeyBase
{
	/// <summary>The vtable the base constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B29620;

	/// <summary>The global whose value the base constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C5DC0;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the heading word.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the raw key id from the spawn data.</summary>
	public const uint RawKeyIdOffset = 0x84;

	/// <summary>The offset of the key id (-1 for none).</summary>
	public const uint KeyIdOffset = 0xC8;

	/// <summary>The offset of the float interaction radius.</summary>
	public const uint RadiusOffset = 0xCC;

	/// <summary>The offset of the state (0 and 1 armed, 2 disabled).</summary>
	public const uint StateOffset = 0xD0;

	/// <summary>The offset of the turned flag.</summary>
	public const uint TurnedOffset = 0xD4;

	/// <summary>The offset of the cooldown length.</summary>
	public const uint CooldownLengthOffset = 0xD8;

	/// <summary>The offset of the cooldown counter.</summary>
	public const uint CooldownCounterOffset = 0xDC;

	/// <summary>The offset of the cooldown active flag.</summary>
	public const uint CooldownActiveOffset = 0xE0;

	/// <summary>The offset of the draw check result.</summary>
	public const uint DrawCheckOffset = 0xE4;

	/// <summary>The global holding the local player slot.</summary>
	public const uint PlayerSlotGlobal = 0x00AAFCA0;

	/// <summary>The global holding the local player's entity slot.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The global holding the count of the entity table.</summary>
	public const uint EntityCountGlobal = 0x00AAE168;

	/// <summary>The entity table.</summary>
	public const uint EntityTable = 0x00AAD720;

	/// <summary>The offset of the player slot an entity belongs to.</summary>
	public const uint EntityPlayerSlotOffset = 0x3F0;

	/// <summary>The global holding the button mask that triggers the key.</summary>
	public const uint ButtonMaskGlobal = 0x00A0F674;

	/// <summary>The first controller record.</summary>
	public const uint ControllerTable = 0x00AAE75C;

	/// <summary>The global that lets the area 0xC sound play when it is zero.</summary>
	public const uint AreaSoundGlobal = 0x009F9860;

	/// <summary>The sound table (three dwords per area).</summary>
	public const uint SoundTable = 0x00932180;

	/// <summary>The debug text <c>"&lt;- KEY ID : %d"</c>.</summary>
	public const uint KeyIdText = 0x00931930;

	/// <summary>The first tuning float (set to 1).</summary>
	public const uint ParameterOne = 0x00A8EDE0;

	/// <summary>The second tuning float (set to 8).</summary>
	public const uint ParameterTwo = 0x00A8EDE4;

	/// <summary>The third tuning float (set to 1.5).</summary>
	public const uint ParameterThree = 0x00A8EDE8;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint CallSlot(uint instance, uint slot, INativeMemory memory, IAncientKeyHost host, ReadOnlySpan<uint> arguments) =>
		host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + slot)), arguments);

	/// <summary>The <c>0x006296A4</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006296A4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IAncientKeyHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x006296C8</c> destructor: stores <see cref="Vtable"/> and runs the animated map object destructor (<c>0x006131F4</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006296C8)]
	public static void Destroy(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionObject(instance);
	}

	/// <summary>
	/// The <c>0x00629718</c> spawn data application: runs vtable slot 5 (<c>0x14</c>) with <paramref name="setData"/>, reads the key
	/// id, sets +0x20 to 2 and copies the position (+0x38..+0x40) to the home position (+0x74..+0x7C).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="setData">The spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629718)]
	public static void ApplySetData(uint instance, uint setData, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		CallSlot(instance, 0x14, memory, host, [setData]);
		ReadKeyId(instance, memory);
		uint x = Read(memory, unchecked(instance + 0x38));
		uint y = Read(memory, unchecked(instance + 0x3C));
		memory.WriteUInt32(unchecked(instance + 0x20), 2);
		memory.WriteUInt32(unchecked(instance + 0x74), x);
		uint z = Read(memory, unchecked(instance + 0x40));
		memory.WriteUInt32(unchecked(instance + 0x78), y);
		memory.WriteUInt32(unchecked(instance + 0x7C), z);
	}

	/// <summary>
	/// The <c>0x0062974C</c> key id read: when the raw id at +0x84 lies in 0..255 it becomes the key id and the state is armed (0);
	/// otherwise the key id is -1 and the state is 2.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0062974C)]
	public static void ReadKeyId(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int raw = unchecked((int)Read(memory, unchecked(instance + RawKeyIdOffset)));
		if (raw >= 0 && raw <= 0xFF)
		{
			memory.WriteUInt32(unchecked(instance + StateOffset), 0);
			memory.WriteUInt32(unchecked(instance + KeyIdOffset), unchecked((uint)raw));
		}
		else
		{
			memory.WriteUInt32(unchecked(instance + KeyIdOffset), 0xFFFFFFFF);
			memory.WriteUInt32(unchecked(instance + StateOffset), 2);
		}
	}

	/// <summary>
	/// The <c>0x00629784</c> turned flag refresh (vtable slot 12): unless the state is 2, reads the switch flag of the key id
	/// (<c>0x00816EEC</c>) and sets the turned flag to 0 or 1 when its low byte is 0 or 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629784)]
	public static void RefreshTurned(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Read(memory, unchecked(instance + StateOffset)) == 2)
		{
			return;
		}

		uint value = host.GetSwitchFlag(memory.ReadUInt16(unchecked(instance + KeyIdOffset))) & 0xFF;
		if (value == 0)
		{
			memory.WriteUInt32(unchecked(instance + TurnedOffset), 0);
		}

		if (value == 1)
		{
			memory.WriteUInt32(unchecked(instance + TurnedOffset), 1);
		}
	}

	/// <summary>
	/// The <c>0x006297C4</c> interaction check (vtable slot 13): <c>0</c> when the state is 2 or the key is armed and turned, when
	/// the local player is not within the radius (<see cref="IsLocalPlayerWithinRadius"/>) or when the confirm button
	/// (<c>0x007C1160</c> on the local controller) is not pressed; otherwise <c>1</c>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>1</c> when the player is interacting with the key.</returns>
	[Original(0x006297C4)]
	public static uint IsInteracting(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = Read(memory, unchecked(instance + StateOffset));
		if (state == 2 || (state == 0 && Read(memory, unchecked(instance + TurnedOffset)) == 1))
		{
			return 0;
		}

		if (IsLocalPlayerWithinRadius(instance, memory, host) == 0)
		{
			return 0;
		}

		uint index = host.GetControllerIndex();
		uint controller = unchecked(index * 80 + ControllerTable);
		return host.IsButtonPressed(controller, Read(memory, ButtonMaskGlobal)) == 0 ? 0u : 1u;
	}

	/// <summary>The <c>0x00629814</c> function (vtable slot 16): runs the object's virtual at +0x50 and returns its result.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The virtual's <c>eax</c>.</returns>
	[Original(0x00629814)]
	public static uint RunSlot20(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return CallSlot(instance, 0x50, memory, host, []);
	}

	/// <summary>The <c>0x0062981C</c> function (vtable slot 17): runs the object's virtual at +0x54 and returns its result.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The virtual's <c>eax</c>.</returns>
	[Original(0x0062981C)]
	public static uint RunSlot21(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return CallSlot(instance, 0x54, memory, host, []);
	}

	/// <summary>
	/// The <c>0x00629824</c> target probe (vtable slot 18): when the key is armed and not turned (state 0) or in state 1, and the
	/// draw check at +0xE4 is 1, evaluates the object as a target candidate (<c>0x006946A8</c> with -1).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629824)]
	public static void ProbeTarget(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = Read(memory, unchecked(instance + StateOffset));
		if (state == 0)
		{
			if (Read(memory, unchecked(instance + TurnedOffset)) != 0)
			{
				return;
			}
		}
		else if (state != 1)
		{
			return;
		}

		if (Read(memory, unchecked(instance + DrawCheckOffset)) == 1)
		{
			host.BroadcastTargetProbe(instance, -1);
		}
	}

	/// <summary>
	/// The <c>0x0062986C</c> key message (vtable slot 19): sends the 12-byte record <c>05 03</c>, the word at +0x1C, two zero words,
	/// the low word of the key id, the local player slot byte and <c>01</c> (<c>0x008003E0</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062986C)]
	public static void SendKeyMessage(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> record = stackalloc byte[12];
		record[0] = 5;
		record[1] = 3;
		System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(unchecked(instance + 0x1C)));
		System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(record[4..], 0);
		System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(record[6..], 0);
		System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(record[8..], (ushort)Read(memory, unchecked(instance + KeyIdOffset)));
		record[10] = (byte)Read(memory, PlayerSlotGlobal);
		record[11] = 1;
		host.SendMessage(record);
	}

	/// <summary>
	/// The <c>0x006298B4</c> state sound (vtable slot 20): unless the area is 0xC with <see cref="AreaSoundGlobal"/> zero, plays the
	/// area's sound from the first column of <see cref="SoundTable"/> in state 0 or from the second in state 1 at the position.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006298B4)]
	public static void PlayStateSound(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int area = host.GetAreaIndex();
		if (area == 0xC && Read(memory, AreaSoundGlobal) == 0)
		{
			return;
		}

		uint state = Read(memory, unchecked(instance + StateOffset));
		uint row = unchecked((uint)area * 12);
		if (state == 0)
		{
			host.PlaySound(unchecked((int)Read(memory, unchecked(SoundTable + row))), unchecked(instance + PositionOffset), 0, 0);
		}
		else if (state == 1)
		{
			host.PlaySound(unchecked((int)Read(memory, unchecked(SoundTable + 4 + row))), unchecked(instance + PositionOffset), 0, 0);
		}
	}

	/// <summary>
	/// The <c>0x00629918</c> area sound (vtable slot 21): unless the area is 0xC with <see cref="AreaSoundGlobal"/> zero, plays the
	/// area's sound from the third column of <see cref="SoundTable"/> at the position.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629918)]
	public static void PlayAreaSound(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int area = host.GetAreaIndex();
		if (area == 0xC && Read(memory, AreaSoundGlobal) == 0)
		{
			return;
		}

		host.PlaySound(unchecked((int)Read(memory, unchecked(SoundTable + 8 + unchecked((uint)area * 12)))), unchecked(instance + PositionOffset), 0, 0);
	}

	/// <summary>
	/// The <c>0x00629950</c> draw range check (vtable slot 9, ret 8): clears +0xE4, runs the draw check (<c>0x007BA468</c>) with the
	/// two arguments and, when it returns 1, sets +0xE4 and returns 1; otherwise returns 0.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>1</c> when in range.</returns>
	[Original(0x00629950)]
	public static uint CheckDrawRange(uint instance, uint first, uint second, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(unchecked(instance + DrawCheckOffset), 0);
		if (host.CheckDraw(instance, first, second) != 1)
		{
			return 0;
		}

		memory.WriteUInt32(unchecked(instance + DrawCheckOffset), 1);
		return 1;
	}

	/// <summary>
	/// The <c>0x0062998C</c> constructor (ret 4): runs the animated map object constructor with <paramref name="parent"/>, stores
	/// <see cref="Vtable"/>, the descriptor, key id -1, turned 0, cooldown inactive, radius 20, cooldown length and counter 0x1C,
	/// draw check 0, state 2 and +0x98 = 3.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0062998C)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMotionObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), Read(memory, DescriptorGlobal));
		memory.WriteUInt32(unchecked(instance + KeyIdOffset), 0xFFFFFFFF);
		memory.WriteUInt32(unchecked(instance + TurnedOffset), 0);
		memory.WriteUInt32(unchecked(instance + CooldownActiveOffset), 0);
		memory.WriteUInt32(unchecked(instance + RadiusOffset), 0x41A00000);
		memory.WriteUInt32(unchecked(instance + CooldownLengthOffset), 0x1C);
		memory.WriteUInt32(unchecked(instance + CooldownCounterOffset), 0x1C);
		memory.WriteUInt32(unchecked(instance + DrawCheckOffset), 0);
		memory.WriteUInt32(unchecked(instance + StateOffset), 2);
		memory.WriteUInt32(unchecked(instance + 0x98), 3);
		return instance;
	}

	/// <summary>
	/// The <c>0x006299FC</c> update (vtable slot 22): runs slot 12, then while not turned counts the cooldown down (running slot 19
	/// and ending the cooldown when it goes negative) and runs slot 13; when turned (1) runs slot 14 and ends the cooldown.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006299FC)]
	public static void Update(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		CallSlot(instance, 0x30, memory, host, []);
		uint turned = Read(memory, unchecked(instance + TurnedOffset));
		if (turned == 0)
		{
			if (Read(memory, unchecked(instance + CooldownActiveOffset)) != 0)
			{
				uint counter = unchecked(Read(memory, unchecked(instance + CooldownCounterOffset)) - 1);
				memory.WriteUInt32(unchecked(instance + CooldownCounterOffset), counter);
				if (unchecked((int)counter) < 0)
				{
					CallSlot(instance, 0x4C, memory, host, []);
					memory.WriteUInt32(unchecked(instance + CooldownActiveOffset), 0);
				}
			}

			CallSlot(instance, 0x3C, memory, host, []);
		}
		else if (turned == 1)
		{
			CallSlot(instance, 0x38, memory, host, []);
			memory.WriteUInt32(unchecked(instance + CooldownActiveOffset), 0);
		}
	}

	/// <summary>
	/// The <c>0x00629A64</c> key id normalization (vtable slot 24): folds the raw id at +0x84 to its magnitude's low byte with the
	/// original sign and stores it back; a result in 0..255 becomes the key id with state 0, anything else key id -1 with state 2.
	/// Prints the key id (<c>0x0061CDB0</c>) and runs slot 23.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629A64)]
	public static void NormalizeKeyId(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int raw = unchecked((int)Read(memory, unchecked(instance + RawKeyIdOffset)));
		int sign = raw >> 31;
		int value = unchecked((((((raw ^ sign) - sign) & 0xFF) ^ sign) - sign));
		memory.WriteUInt32(unchecked(instance + RawKeyIdOffset), unchecked((uint)value));
		if (value >= 0 && value <= 0xFF)
		{
			memory.WriteUInt32(unchecked(instance + StateOffset), 0);
			memory.WriteUInt32(unchecked(instance + KeyIdOffset), unchecked((uint)value));
		}
		else
		{
			memory.WriteUInt32(unchecked(instance + KeyIdOffset), 0xFFFFFFFF);
			value = -1;
			memory.WriteUInt32(unchecked(instance + StateOffset), 2);
		}

		host.DebugPrint(0x130020, KeyIdText, unchecked((uint)value));
		CallSlot(instance, 0x5C, memory, host, []);
	}

	/// <summary>
	/// The <c>0x00629AD4</c> key message handler (vtable slot 25, ret 4): when bit 1 of the record's flag byte (+0xB) is set and the
	/// sender byte (+0xA) is the local player slot, plays sound 0x58E; then sets (flag bit 0) or clears the switch flag of the
	/// word at +8 (<c>0x00816DD8</c> / <c>0x00816E60</c>) and toggles the turned flag, running slot 16 when it was 0 and slot 17
	/// when it was 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="message">The message record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629AD4)]
	public static void HandleKeyMessage(uint instance, uint message, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int flags = unchecked((sbyte)memory.ReadByte(unchecked(message + 0xB)));
		if ((flags & 2) != 0)
		{
			int sender = unchecked((sbyte)memory.ReadByte(unchecked(message + 0xA)));
			if (unchecked((uint)sender) == Read(memory, PlayerSlotGlobal))
			{
				host.PlaySound(0x58E, 0, 0, 0);
				flags = unchecked((sbyte)memory.ReadByte(unchecked(message + 0xB)));
			}
		}

		uint flag = memory.ReadUInt16(unchecked(message + 8));
		if ((flags & 1) != 0)
		{
			host.SetSwitchFlag(flag);
		}
		else
		{
			host.ClearSwitchFlag(flag);
		}

		uint turned = Read(memory, unchecked(instance + TurnedOffset));
		if (turned == 0)
		{
			CallSlot(instance, 0x40, memory, host, []);
			memory.WriteUInt32(unchecked(instance + TurnedOffset), 1);
		}
		else if (turned == 1)
		{
			CallSlot(instance, 0x44, memory, host, []);
			memory.WriteUInt32(unchecked(instance + TurnedOffset), 0);
		}
	}

	/// <summary>
	/// The <c>0x00629B64</c> player turn request (vtable slot 11, ret 4): unless the state is 2 or the key is armed and turned,
	/// looks up the player in slot <paramref name="playerSlot"/> (low word), and when present asks it to start action 0xC facing the
	/// object (<c>0x007A90A8</c>, <c>0x00694430</c>) and starts the cooldown (+0xE0 = 1, counter = length).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="playerSlot">The player slot (low word used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629B64)]
	public static void TurnPlayerToward(uint instance, uint playerSlot, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = Read(memory, unchecked(instance + StateOffset));
		if (state == 2 || (state == 0 && Read(memory, unchecked(instance + TurnedOffset)) == 1))
		{
			return;
		}

		uint player = host.GetPlayer(playerSlot & 0xFFFF);
		if (player == 0)
		{
			return;
		}

		uint heading = host.HeadingBetween(unchecked(player + PositionOffset), unchecked(instance + PositionOffset));
		host.RequestPlayerAction(player, 0xC, heading);
		uint length = Read(memory, unchecked(instance + CooldownLengthOffset));
		memory.WriteUInt32(unchecked(instance + CooldownActiveOffset), 1);
		memory.WriteUInt32(unchecked(instance + CooldownCounterOffset), length);
	}

	/// <summary>The <c>0x00629C44</c> tuning float initializer: stores 1, 8 and 1.5 at <see cref="ParameterOne"/>, <see cref="ParameterTwo"/> and <see cref="ParameterThree"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00629C44)]
	public static void InitializeParameters(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(ParameterOne, 0x3F800000);
		memory.WriteUInt32(ParameterTwo, 0x41000000);
		memory.WriteUInt32(ParameterThree, 0x3FC00000);
	}

	/// <summary>
	/// The <c>0x00629C64</c> any-player radius check: walks the entity table and returns <c>1</c> for the first entity of the
	/// local player slot (+0x3F0) whose squared distance (<c>0x0078EA2C</c>) is below the squared radius at +0xCC; otherwise <c>0</c>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>1</c> when an entity is within the radius.</returns>
	[Original(0x00629C64)]
	public static uint IsAnyEntityWithinRadius(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = unchecked((int)Read(memory, EntityCountGlobal));
		if (count <= 0)
		{
			return 0;
		}

		for (int index = 0; index < count; index++)
		{
			uint entity = Read(memory, unchecked(EntityTable + (uint)index * 4));
			if (entity != 0 && Read(memory, unchecked(entity + EntityPlayerSlotOffset)) == Read(memory, PlayerSlotGlobal))
			{
				float distance = host.DistanceSquared(unchecked(entity + PositionOffset), unchecked(instance + PositionOffset));
				double radius = ReadSingle(memory, unchecked(instance + RadiusOffset));
				if (radius * radius > distance)
				{
					return 1;
				}

				count = unchecked((int)Read(memory, EntityCountGlobal));
			}
		}

		return 0;
	}

	/// <summary>
	/// The <c>0x00629CC8</c> local player radius check: <c>1</c> when the local player's entity (<c>0x0068D5A8</c> with the slot at
	/// <see cref="LocalPlayerGlobal"/>) belongs to the local player slot and its squared distance is below the squared radius.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>1</c> when the player is within the radius.</returns>
	[Original(0x00629CC8)]
	public static uint IsLocalPlayerWithinRadius(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(Read(memory, LocalPlayerGlobal));
		if (player == 0 || Read(memory, unchecked(player + EntityPlayerSlotOffset)) != Read(memory, PlayerSlotGlobal))
		{
			return 0;
		}

		float distance = host.DistanceSquared(unchecked(player + PositionOffset), unchecked(instance + PositionOffset));
		double radius = ReadSingle(memory, unchecked(instance + RadiusOffset));
		return radius * radius > distance ? 1u : 0u;
	}
}

/// <summary>
/// The key objects that load <c>o_key_ancient01b/g/p.gvm</c> (vtable <c>0x00B29740</c>): a key with three color variants chosen by
/// +0x88, drawn with the archive's model, or posed by its motion while turned.
/// </summary>
public static class AncientKey01Object
{
	/// <summary>The vtable of the class.</summary>
	public const uint Vtable = 0x00B29740;

	/// <summary>The global whose value the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C5DE4;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5DE8;

	/// <summary>The file record the archive loads from.</summary>
	public const uint ArchiveRecord = 0x009C5DD4;

	/// <summary>The global holding the four-entry texture list block (entry 0 is the archive's own list).</summary>
	public const uint TextureListsGlobal = 0x00A8EDF0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EDF4;

	/// <summary>The texture archive names of the three variants (<c>"o_key_ancient01b.gvm"</c>, <c>g</c> and <c>p</c>).</summary>
	public static readonly uint[] TextureNames = [0x009322C0, 0x009322D8, 0x009322F0];

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset of the archive's model record pointer.</summary>
	public const uint ArchiveModelOffset = 0x42C;

	/// <summary>The offset of the archive's motion record pointer.</summary>
	public const uint ArchiveMotionOffset = 0x430;

	/// <summary>The offset of the motion pointer.</summary>
	public const uint MotionOffset = 0xBC;

	/// <summary>The address of the table whose entry 1 is 2^32, added for a negative frame count.</summary>
	public const uint UnsignedFixTable = 0x00932260;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The <c>0x00629D14</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629D14)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IAncientKeyHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x00629D38</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs <see cref="AncientKeyBase.Destroy"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629D38)]
	public static void Destroy(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		AncientKeyBase.Destroy(instance, memory, host);
	}

	/// <summary>The <c>0x00629DA0</c> step (vtable slot 15): advances the motion frame (<c>0x0061347C</c>) and runs slot 18.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629DA0)]
	public static void StepMotion(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.AdvanceMotionFrame(instance);
		host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + 0x48)), []);
	}

	/// <summary>
	/// The <c>0x00629DB4</c> draw (vtable slot 2): when slot 9 accepts the draw range (+0xC0, +0xC4), pushes the matrix, translates to
	/// the position, turns by the heading and binds the textures; draws the model's first part turned by its three angles while the key
	/// is turned (+0xD4 = 1) and the model posed by the motion at the frame (+0xB0) otherwise.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629DB4)]
	public static void Draw(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint accepted = host.CallVirtual(instance, Read(memory, unchecked(Read(memory, instance) + 0x24)),
			[Read(memory, unchecked(instance + 0xC0)), Read(memory, unchecked(instance + 0xC4))]);
		if (accepted == 0)
		{
			return;
		}

		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + AncientKeyBase.PositionOffset));
		host.RotateMatrixY(0, Read(memory, unchecked(instance + AncientKeyBase.AngleOffset)));
		host.BindTextures(Read(memory, unchecked(instance + 0x24)));
		if (Read(memory, unchecked(instance + AncientKeyBase.TurnedOffset)) == 1)
		{
			host.PushMatrix();
			host.TranslateMatrix(unchecked(Read(memory, unchecked(instance + 0x34)) + 8));
			host.RotateMatrixZ(0, Read(memory, unchecked(Read(memory, unchecked(instance + 0x34)) + 0x1C)));
			host.RotateMatrixX(0, Read(memory, unchecked(Read(memory, unchecked(instance + 0x34)) + 0x14)));
			host.RotateMatrixY(0, Read(memory, unchecked(Read(memory, unchecked(instance + 0x34)) + 0x18)));
			host.DrawModel(Read(memory, unchecked(Read(memory, unchecked(instance + 0x34)) + 4)));
			host.PopMatrix();
		}
		else
		{
			host.DrawPosedModel(Read(memory, unchecked(instance + 0x34)), Read(memory, unchecked(instance + MotionOffset)), Read(memory, unchecked(instance + 0xB0)));
		}

		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00629E64</c> resource release: releases texture lists 1..3 of the list block, frees the block and clears
	/// <see cref="TextureListsGlobal"/>, then deletes the archive (<c>0x004066A8</c> with 1) and clears <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00629E64)]
	public static void Release(INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint block = Read(memory, TextureListsGlobal);
		if (block != 0)
		{
			for (uint index = 1; index < 4; index++)
			{
				if (index > 1)
				{
					block = Read(memory, TextureListsGlobal);
				}

				host.FreeTextureList(Read(memory, unchecked(block + index * 4)));
			}

			block = Read(memory, TextureListsGlobal);
			if (block != 0)
			{
				host.FreeMemory(block);
				memory.WriteUInt32(TextureListsGlobal, 0);
			}
		}

		uint archive = Read(memory, ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The <c>0x00629F4C</c> constructor (ret 8): runs <see cref="AncientKeyBase.Construct"/>, stores <see cref="Vtable"/> and the
	/// descriptor, runs slot 5 with <paramref name="setData"/> and the key id read, clamps the variant at +0x88 to 0..3 and takes the
	/// variant's texture list, the archive's model and motion (with the frame count minus one as an unsigned float at +0xB4 and 0.99
	/// at +0xB8), initializes and registers the colliders, sets the draw range 400 and height 40 and the state.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00629F4C)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AncientKeyBase.Construct(instance, parent, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), Read(memory, DescriptorGlobal));
		host.CallVirtual(instance, Read(memory, Vtable + 0x14), [setData]);
		AncientKeyBase.ReadKeyId(instance, memory);
		int variant = unchecked((int)Read(memory, unchecked(instance + 0x88)));
		if (variant >= 3)
		{
			variant = 3;
		}

		if (variant <= 0)
		{
			variant = 0;
		}

		memory.WriteUInt32(unchecked(instance + 0x88), unchecked((uint)variant));
		uint lists = Read(memory, TextureListsGlobal);
		uint archive = Read(memory, ArchiveGlobal);
		memory.WriteUInt32(unchecked(instance + 0x24), Read(memory, unchecked(lists + (uint)variant * 4)));
		memory.WriteUInt32(unchecked(instance + 0x34), Read(memory, unchecked(Read(memory, unchecked(archive + ArchiveModelOffset)) + 8)));
		uint motion = Read(memory, unchecked(Read(memory, unchecked(archive + ArchiveMotionOffset)) + 4));
		memory.WriteUInt32(unchecked(instance + MotionOffset), motion);
		int frames = unchecked((int)Read(memory, unchecked(motion + 4)));
		memory.WriteUInt32(unchecked(instance + 0xB8), 0x3F7D70A4);
		float fix = ReadSingle(memory, unchecked(UnsignedFixTable + (frames < 0 ? 4u : 0u)));
		memory.WriteUInt32(unchecked(instance + 0xB4), BitConverter.SingleToUInt32Bits((float)((double)frames + fix + -1.0)));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		uint state = Read(memory, unchecked(instance + AncientKeyBase.StateOffset));
		memory.WriteUInt32(unchecked(instance + 0xC0), 0x43C80000);
		memory.WriteUInt32(unchecked(instance + 0xC4), 0x42200000);
		bool armed = state != 2 && !(ReadSingle(memory, unchecked(instance + 0x68)) >= 0.0f);
		memory.WriteUInt32(unchecked(instance + AncientKeyBase.StateOffset), armed ? 1u : 0u);
		return instance;
	}

	/// <summary>
	/// The <c>0x0062A0A8</c> resource load: allocates and loads the archive (<c>0x005B7A84</c>) into <see cref="ArchiveGlobal"/>,
	/// allocates the 0x10-byte list block into <see cref="TextureListsGlobal"/> with the archive's own texture list in entry 0 and
	/// loads the three texture archives into entries 1..3.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A0A8)]
	public static void Load(INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
		{
			host.LoadBml(archive, 1, ArchiveRecord);
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		uint block = host.New(0x10);
		uint textures = Read(memory, unchecked(Read(memory, unchecked(Read(memory, ArchiveGlobal) + ArchiveModelOffset)) + 0xC));
		memory.WriteUInt32(TextureListsGlobal, block);
		memory.WriteUInt32(block, textures);
		uint first = host.LoadTextureArchive(TextureNames[0]);
		memory.WriteUInt32(unchecked(Read(memory, TextureListsGlobal) + 4), first);
		uint second = host.LoadTextureArchive(TextureNames[1]);
		memory.WriteUInt32(unchecked(Read(memory, TextureListsGlobal) + 8), second);
		uint third = host.LoadTextureArchive(TextureNames[2]);
		memory.WriteUInt32(unchecked(Read(memory, TextureListsGlobal) + 0xC), third);
	}
}

/// <summary>
/// The key objects that load <c>o_key_ancient02.gvm</c> (vtable <c>0x00B29860</c>): a key made of a base, a plate and a rotating
/// part, whose scale (+0x68..+0x70) pulses while its steps run.
/// </summary>
public static class AncientKey02Object
{
	/// <summary>The vtable of the class.</summary>
	public const uint Vtable = 0x00B29860;

	/// <summary>The global whose value the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C5E30;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5E34;

	/// <summary>The file record the archive loads from.</summary>
	public const uint ArchiveRecord = 0x009C5E20;

	/// <summary>The name of the texture archive (<c>"o_key_ancient02.gvm"</c>).</summary>
	public const uint TextureName = 0x009323A0;

	/// <summary>The global holding the two-entry texture list block.</summary>
	public const uint TextureListsGlobal = 0x00A8EDFC;

	/// <summary>The global holding the model of archive entry 0.</summary>
	public const uint ModelGlobal = 0x00A8EE00;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE04;

	/// <summary>The offset of the pulse flags (bit 0 set while shrinking).</summary>
	public const uint PulseFlagsOffset = 0xE8;

	/// <summary>The offset of the pulse counter and rotation.</summary>
	public const uint PulseCounterOffset = 0xEC;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The <c>0x0062A194</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A194)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IAncientKeyHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x0062A1B8</c> destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and runs <see cref="AncientKeyBase.Destroy"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A1B8)]
	public static void Destroy(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		AncientKeyBase.Destroy(instance, memory, host);
	}

	/// <summary>The <c>0x0062A220</c> pulse step (vtable slot 14): adds 0x444 to the pulse counter and runs slot 18; see <see cref="Pulse"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A220)]
	public static void StepPulseFast(uint instance, INativeMemory memory, IAncientKeyHost host) =>
		Pulse(instance, 0x444, memory, host);

	/// <summary>The <c>0x0062A2A8</c> pulse step (vtable slot 15): adds 0x222 to the pulse counter and runs slot 18; see <see cref="Pulse"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A2A8)]
	public static void StepPulseSlow(uint instance, INativeMemory memory, IAncientKeyHost host) =>
		Pulse(instance, 0x222, memory, host);

	/// <summary>
	/// The pulse step both slots share: while bit 0 of +0xE8 is set the Y scale (+0x6C) grows by 0.01 and X/Z (+0x68, +0x70) by 0.05
	/// and the bit clears once Y reaches 1.1; otherwise they shrink by the same amounts and the bit sets once Y is at most 1.0. The counter
	/// at +0xEC grows by <paramref name="counterStep"/> and slot 18 runs.
	/// </summary>
	private static void Pulse(uint instance, uint counterStep, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint flags = Read(memory, unchecked(instance + PulseFlagsOffset));
		double y;
		double xz;
		if ((flags & 1) != 0)
		{
			y = (double)0.01f + ReadSingle(memory, unchecked(instance + 0x6C));
			xz = (double)0.05f + ReadSingle(memory, unchecked(instance + 0x68));
			WriteSingle(memory, unchecked(instance + 0x6C), (float)y);
			WriteSingle(memory, unchecked(instance + 0x68), (float)xz);
			WriteSingle(memory, unchecked(instance + 0x70), (float)xz);
			if (!(y < (double)1.1f) && !double.IsNaN(y))
			{
				memory.WriteUInt32(unchecked(instance + PulseFlagsOffset), flags & 0xFFFFFFFE);
			}
		}
		else
		{
			y = (double)-0.01f + ReadSingle(memory, unchecked(instance + 0x6C));
			xz = (double)-0.05f + ReadSingle(memory, unchecked(instance + 0x68));
			WriteSingle(memory, unchecked(instance + 0x6C), (float)y);
			WriteSingle(memory, unchecked(instance + 0x68), (float)xz);
			WriteSingle(memory, unchecked(instance + 0x70), (float)xz);
			if (!(y > 1.0))
			{
				memory.WriteUInt32(unchecked(instance + PulseFlagsOffset), flags | 1);
			}
		}

		uint counter = unchecked(Read(memory, unchecked(instance + PulseCounterOffset)) + counterStep);
		uint vtable = Read(memory, instance);
		memory.WriteUInt32(unchecked(instance + PulseCounterOffset), counter);
		host.CallVirtual(instance, Read(memory, unchecked(vtable + 0x48)), []);
	}

	/// <summary>
	/// The <c>0x0062A330</c> draw (vtable slot 2): when slot 9 accepts the draw range, draws the base model with the object's textures,
	/// its first child scaled by +0x68 with render state 0x1C off, its second child, and then the plate model and rotating child from the
	/// shared texture list chosen by the turned flag.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A330)]
	public static void Draw(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint accepted = host.CallVirtual(instance, Read(memory, unchecked(Read(memory, instance) + 0x24)),
			[Read(memory, unchecked(instance + 0xC0)), Read(memory, unchecked(instance + 0xC4))]);
		if (accepted == 0)
		{
			return;
		}

		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + AncientKeyBase.PositionOffset));
		host.RotateMatrixY(0, Read(memory, unchecked(instance + AncientKeyBase.AngleOffset)));
		host.BindTextures(Read(memory, unchecked(instance + 0x24)));
		uint part = Read(memory, unchecked(instance + 0x34));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(part + 8));
		host.DrawModel(Read(memory, unchecked(part + 4)));
		part = Read(memory, unchecked(part + 0x2C));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(part + 8));
		host.ScaleMatrix(0, unchecked(instance + 0x68));
		host.DisableRenderState();
		host.DrawModel(Read(memory, unchecked(part + 4)));
		host.RestoreRenderState();
		host.PopMatrix();
		part = Read(memory, unchecked(part + 0x30));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(part + 8));
		host.DrawModel(Read(memory, unchecked(part + 4)));
		host.PopMatrix();
		host.PopMatrix();
		host.BindTextures(Read(memory, unchecked(Read(memory, TextureListsGlobal) + Read(memory, unchecked(instance + AncientKeyBase.TurnedOffset)) * 4)));
		host.DisableRenderState();
		uint plate = Read(memory, ModelGlobal);
		host.PushMatrix();
		host.TranslateMatrix(unchecked(plate + 8));
		host.DrawModel(Read(memory, unchecked(plate + 4)));
		plate = Read(memory, unchecked(plate + 0x2C));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(plate + 8));
		host.RotateMatrixY(0, Read(memory, unchecked(instance + PulseCounterOffset)));
		host.DrawModel(Read(memory, unchecked(plate + 4)));
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0062A450</c> resource release: releases the shared texture list (entry 1), frees the block and clears
	/// <see cref="TextureListsGlobal"/>, deletes the archive and clears <see cref="ArchiveGlobal"/>, and always clears <see cref="ModelGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A450)]
	public static void Release(INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AncientKeyListRelease.Release(TextureListsGlobal, ArchiveGlobal, memory, host);
		memory.WriteUInt32(ModelGlobal, 0);
	}

	/// <summary>
	/// The <c>0x0062A520</c> constructor (ret 8): runs <see cref="AncientKeyBase.Construct"/>, stores <see cref="Vtable"/> and the
	/// descriptor, runs slot 5 with <paramref name="setData"/> and the key id read, takes the archive's entry 1 model and textures,
	/// initializes and registers the colliders, sets draw range 400, the height from the model, the state and unit scale.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0062A520)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AncientKeyBase.Construct(instance, parent, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), Read(memory, DescriptorGlobal));
		host.CallVirtual(instance, Read(memory, Vtable + 0x14), [setData]);
		AncientKeyBase.ReadKeyId(instance, memory);
		uint model = host.GetArchiveModel(Read(memory, ArchiveGlobal), 1);
		memory.WriteUInt32(unchecked(instance + 0x34), model);
		uint textures = host.GetArchiveTextures(Read(memory, ArchiveGlobal), 1);
		memory.WriteUInt32(unchecked(instance + 0x24), textures);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		uint state = Read(memory, unchecked(instance + AncientKeyBase.StateOffset));
		memory.WriteUInt32(unchecked(instance + 0xC0), 0x43C80000);
		float height = (float)(50.0 + ReadSingle(memory, unchecked(Read(memory, unchecked(Read(memory, unchecked(instance + 0x34)) + 4)) + 0x14)));
		WriteSingle(memory, unchecked(instance + 0xC4), height);
		memory.WriteUInt32(unchecked(instance + PulseFlagsOffset), 0);
		memory.WriteUInt32(unchecked(instance + PulseCounterOffset), 0);
		bool armed = state != 2 && unchecked((int)Read(memory, unchecked(instance + 0x88))) < 0;
		memory.WriteUInt32(unchecked(instance + AncientKeyBase.StateOffset), armed ? 1u : 0u);
		memory.WriteUInt32(unchecked(instance + 0x70), 0x3F800000);
		memory.WriteUInt32(unchecked(instance + 0x6C), 0x3F800000);
		memory.WriteUInt32(unchecked(instance + 0x68), 0x3F800000);
		return instance;
	}

	/// <summary>
	/// The <c>0x0062A650</c> resource load: allocates and loads the archive into <see cref="ArchiveGlobal"/>, allocates the 8-byte list
	/// block into <see cref="TextureListsGlobal"/> with the archive's entry 0 texture list and the loaded texture archive, and stores the
	/// entry 0 model in <see cref="ModelGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A650)]
	public static void Load(INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(AncientKey01Object.ArchiveSize);
		if (archive != 0)
		{
			host.LoadBml(archive, 1, ArchiveRecord);
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		uint block = host.New(8);
		memory.WriteUInt32(TextureListsGlobal, block);
		uint first = host.GetArchiveTextures(Read(memory, ArchiveGlobal), 0);
		memory.WriteUInt32(Read(memory, TextureListsGlobal), first);
		uint second = host.LoadTextureArchive(TextureName);
		memory.WriteUInt32(unchecked(Read(memory, TextureListsGlobal) + 4), second);
		uint model = host.GetArchiveModel(Read(memory, ArchiveGlobal), 0);
		memory.WriteUInt32(ModelGlobal, model);
	}
}

/// <summary>The release shared by the key objects that keep a two-entry list block (entry 1 is a loaded texture list) and an archive.</summary>
internal static class AncientKeyListRelease
{
	/// <summary>Releases entry 1 of the block at <paramref name="listGlobal"/>, frees the block and deletes the archive at <paramref name="archiveGlobal"/>, clearing both globals.</summary>
	/// <param name="listGlobal">The global holding the list block.</param>
	/// <param name="archiveGlobal">The global holding the archive.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	public static void Release(uint listGlobal, uint archiveGlobal, INativeMemory memory, IAncientKeyHost host)
	{
		uint block = memory.ReadUInt32(listGlobal);
		if (block != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(unchecked(block + 4)));
			block = memory.ReadUInt32(listGlobal);
			if (block != 0)
			{
				host.FreeMemory(block);
				memory.WriteUInt32(listGlobal, 0);
			}
		}

		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(archiveGlobal, 0);
		}
	}
}

/// <summary>
/// The door panel objects that load <c>fs_obj_o_doorpanelg.gvm</c> (vtable <c>0x00B29980</c>): a panel whose body slides (+0x68..+0x70)
/// and whose color record (+0xE8..+0xF4) fades while it is used.
/// </summary>
public static class AncientDoorPanelObject
{
	/// <summary>The vtable of the class.</summary>
	public const uint Vtable = 0x00B29980;

	/// <summary>The global whose value the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C5E78;

	/// <summary>The file record the archive loads from.</summary>
	public const uint ArchiveRecord = 0x009C5E68;

	/// <summary>The name of the texture archive (<c>"fs_obj_o_doorpanelg.gvm"</c>).</summary>
	public const uint TextureName = 0x0093240C;

	/// <summary>The global holding the float step the slide uses (set by <see cref="InitializeStep"/>).</summary>
	public const uint StepGlobal = 0x00A8EE10;

	/// <summary>The global holding the two-entry texture list block.</summary>
	public const uint TextureListsGlobal = 0x00A8EE14;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE18;

	/// <summary>The offset of the color record.</summary>
	public const uint ColorOffset = 0xE8;

	/// <summary>The offset of the fade mode (0 fading out, 1 fading in).</summary>
	public const uint FadeModeOffset = 0xF8;

	/// <summary>The sound the use plays.</summary>
	public const int UseSound = 0x47E;

	/// <summary>The global that holds the render flags the draw sets bit 4 of.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The global the draw saves the render flags in.</summary>
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The default render color record.</summary>
	public const uint DefaultColor = 0x009FF9B0;

	/// <summary>The global that, when non-zero, keeps the constructor from changing the state.</summary>
	public const uint KeepStateGlobal = 0x00AAB1CC;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The <c>0x0062A728</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A728)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IAncientKeyHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x0062A74C</c> destructor: stores <see cref="Vtable"/> and runs <see cref="AncientKeyBase.Destroy"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A74C)]
	public static void Destroy(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, Vtable);
		AncientKeyBase.Destroy(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x0062A79C</c> slide step (vtable slot 14): when the slide (+0x6C) is above -0.7, adds <see cref="StepGlobal"/> to it.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0062A79C)]
	public static void SlideDown(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		float slide = ReadSingle(memory, unchecked(instance + 0x6C));
		if (slide > -0.7f)
		{
			WriteSingle(memory, unchecked(instance + 0x6C), (float)((double)ReadSingle(memory, StepGlobal) + slide));
		}
	}

	/// <summary>
	/// The <c>0x0062A7B8</c> fade step (vtable slot 15): while the fade mode (+0xF8) is not 1 the fade value (+0xEC) falls by 0.1 and the
	/// mode becomes 1 once it is no longer above 0; in mode 1 it rises by 0.1 and the mode clears once it reaches 1. Then a negative slide
	/// (+0x6C) is lowered by <see cref="StepGlobal"/>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0062A7B8)]
	public static void StepFade(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if (Read(memory, unchecked(instance + FadeModeOffset)) != 1)
		{
			double fade = (double)ReadSingle(memory, unchecked(instance + 0xEC)) - 0.1f;
			WriteSingle(memory, unchecked(instance + 0xEC), (float)fade);
			if (!(fade > 0.0))
			{
				memory.WriteUInt32(unchecked(instance + FadeModeOffset), 1);
			}
		}
		else
		{
			double fade = (double)0.1f + ReadSingle(memory, unchecked(instance + 0xEC));
			WriteSingle(memory, unchecked(instance + 0xEC), (float)fade);
			if (!(fade < 1.0) && !double.IsNaN(fade))
			{
				memory.WriteUInt32(unchecked(instance + FadeModeOffset), 0);
			}
		}

		float slide = ReadSingle(memory, unchecked(instance + 0x6C));
		if (!(slide >= 0.0f))
		{
			WriteSingle(memory, unchecked(instance + 0x6C), (float)((double)slide - ReadSingle(memory, StepGlobal)));
		}
	}

	/// <summary>The <c>0x0062A840</c> use sound (vtable slots 16 and 17): plays sound <see cref="UseSound"/> at the position (<c>0x00814298</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A840)]
	public static void PlayUseSound(uint instance, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.PlaySound(UseSound, unchecked(instance + AncientKeyBase.PositionOffset), 0, 0);
	}

	/// <summary>
	/// The <c>0x0062A858</c> draw (vtable slot 2): when slot 9 accepts the draw range, binds the texture list for the turned flag, draws
	/// the body, the sliding child translated by +0x68 and its child with render state 0x1C off; unless turned the color record is made
	/// current with render flag bit 4 set around the children and the saved render flags are restored afterwards.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A858)]
	public static void Draw(uint instance, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint accepted = host.CallVirtual(instance, Read(memory, unchecked(Read(memory, instance) + 0x24)),
			[Read(memory, unchecked(instance + 0xC0)), Read(memory, unchecked(instance + 0xC4))]);
		if (accepted == 0)
		{
			return;
		}

		host.BindTextures(Read(memory, unchecked(Read(memory, TextureListsGlobal) + Read(memory, unchecked(instance + AncientKeyBase.TurnedOffset)) * 4)));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + AncientKeyBase.PositionOffset));
		host.RotateMatrixY(0, Read(memory, unchecked(instance + AncientKeyBase.AngleOffset)));
		uint part = Read(memory, unchecked(instance + 0x34));
		host.TranslateMatrix(unchecked(part + 8));
		host.DrawModel(Read(memory, unchecked(part + 4)));
		if (Read(memory, unchecked(instance + AncientKeyBase.TurnedOffset)) != 1)
		{
			uint flags = Read(memory, RenderFlagsGlobal);
			memory.WriteUInt32(SavedRenderFlagsGlobal, flags);
			memory.WriteUInt32(RenderFlagsGlobal, flags | 0x10);
			host.SetRenderColor(unchecked(instance + ColorOffset));
		}

		part = Read(memory, unchecked(part + 0x2C));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + 0x68));
		host.TranslateMatrix(unchecked(part + 8));
		host.DrawModel(Read(memory, unchecked(part + 4)));
		part = Read(memory, unchecked(part + 0x2C));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(part + 8));
		host.DisableRenderState();
		host.DrawModel(Read(memory, unchecked(part + 4)));
		host.RestoreRenderState();
		host.PopMatrix();
		host.PopMatrix();
		if (Read(memory, unchecked(instance + AncientKeyBase.TurnedOffset)) != 1)
		{
			host.SetRenderColor(DefaultColor);
			memory.WriteUInt32(RenderFlagsGlobal, Read(memory, SavedRenderFlagsGlobal));
		}

		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0062A958</c> resource release: releases the shared texture list (entry 1), frees the block and clears
	/// <see cref="TextureListsGlobal"/>, deletes the archive and clears <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062A958)]
	public static void Release(INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AncientKeyListRelease.Release(TextureListsGlobal, ArchiveGlobal, memory, host);
	}

	/// <summary>
	/// The <c>0x0062AA20</c> constructor (ret 8): runs <see cref="AncientKeyBase.Construct"/>, stores <see cref="Vtable"/> and the
	/// descriptor, runs slot 5 with <paramref name="setData"/> and the key id read, takes the first texture list and the archive's
	/// model, sets draw range 400, radius 10 and the height from the model, sets the state unless <see cref="KeepStateGlobal"/> is
	/// set, and resets the color record, fade mode and slide.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0062AA20)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AncientKeyBase.Construct(instance, parent, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), Read(memory, DescriptorGlobal));
		host.CallVirtual(instance, Read(memory, Vtable + 0x14), [setData]);
		AncientKeyBase.ReadKeyId(instance, memory);
		uint lists = Read(memory, TextureListsGlobal);
		uint archive = Read(memory, ArchiveGlobal);
		memory.WriteUInt32(unchecked(instance + 0x24), Read(memory, lists));
		uint model = Read(memory, unchecked(Read(memory, unchecked(archive + AncientKey01Object.ArchiveModelOffset)) + 8));
		memory.WriteUInt32(unchecked(instance + 0xC0), 0x43C80000);
		memory.WriteUInt32(unchecked(instance + 0x34), model);
		uint height = Read(memory, unchecked(Read(memory, unchecked(model + 4)) + 0x14));
		memory.WriteUInt32(unchecked(instance + 0xCC), 0x41200000);
		memory.WriteUInt32(unchecked(instance + 0xC4), height);
		if (Read(memory, KeepStateGlobal) == 0)
		{
			bool armed = Read(memory, unchecked(instance + AncientKeyBase.StateOffset)) != 2
				&& unchecked((int)Read(memory, unchecked(instance + 0x88))) < 0;
			memory.WriteUInt32(unchecked(instance + AncientKeyBase.StateOffset), armed ? 1u : 0u);
		}

		memory.WriteUInt32(unchecked(instance + 0xE8), 0x3F800000);
		memory.WriteUInt32(unchecked(instance + 0xEC), 0x3F800000);
		memory.WriteUInt32(unchecked(instance + 0xF0), 0x3F800000);
		memory.WriteUInt32(unchecked(instance + 0xF4), 0x3F800000);
		memory.WriteUInt32(unchecked(instance + FadeModeOffset), 0);
		memory.WriteUInt32(unchecked(instance + 0x70), 0);
		memory.WriteUInt32(unchecked(instance + 0x6C), 0);
		memory.WriteUInt32(unchecked(instance + 0x68), 0);
		return instance;
	}

	/// <summary>The <c>0x0062AB58</c> step initializer: stores -0.0233 (<c>0xBCBF258C</c>) in <see cref="StepGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0062AB58)]
	public static void InitializeStep(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(StepGlobal, 0xBCBF258C);
	}

	/// <summary>
	/// The <c>0x0062AB64</c> resource load: allocates and loads the archive into <see cref="ArchiveGlobal"/>, allocates the 8-byte list
	/// block into <see cref="TextureListsGlobal"/> with the archive's own texture list and the loaded texture archive.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062AB64)]
	public static void Load(INativeMemory memory, IAncientKeyHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(AncientKey01Object.ArchiveSize);
		if (archive != 0)
		{
			host.LoadBml(archive, 1, ArchiveRecord);
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		uint block = host.New(8);
		uint textures = Read(memory, unchecked(Read(memory, unchecked(Read(memory, ArchiveGlobal) + AncientKey01Object.ArchiveModelOffset)) + 0xC));
		memory.WriteUInt32(TextureListsGlobal, block);
		memory.WriteUInt32(block, textures);
		uint second = host.LoadTextureArchive(TextureName);
		memory.WriteUInt32(unchecked(Read(memory, TextureListsGlobal) + 4), second);
	}
}
