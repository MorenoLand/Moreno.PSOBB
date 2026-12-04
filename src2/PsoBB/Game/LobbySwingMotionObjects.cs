using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the lobby swing motion objects (vtables <c>0x00B36460</c>, <c>0x00B364E0</c>, <c>0x00B366E0</c> and <c>0x00B36660</c>) at <c>0x00673DD0..0x0067437B</c>.
/// </summary>
public interface ILobbySwingMotionHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl, one argument).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, table and count, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B52C4: sets the collider's flag mask (thiscall, collider index and mask, ret 8).</summary>
	void SetColliderMask(uint instance, uint index, uint mask);

	/// <summary>0x0067437C: releases the timer handle at +0xF4 and clears it (thiscall).</summary>
	void ReleaseTimerHandle(uint instance);

	/// <summary>0x0067439C: the swing root object destructor (thiscall): stores vtable 0x00B36660 and runs the map object base destructor.</summary>
	void DestroySwingRoot(uint instance);

	/// <summary>0x00674410: the swing phase base destructor (thiscall): stores vtable 0x00B36760 and runs <see cref="DestroySwingRoot"/>.</summary>
	void DestroySwingPhaseBase(uint instance);

	/// <summary>0x00675008: the swing motion base constructor (thiscall, parent and spawn record, ret 8).</summary>
	void ConstructSwingMotionBase(uint instance, uint parent, uint spawn);

	/// <summary>0x006752C0: the swing phase base constructor (thiscall, parent and spawn record, ret 8).</summary>
	void ConstructSwingPhaseBase(uint instance, uint parent, uint spawn);

	/// <summary>0x00675278: registers the swing phase object's timer (thiscall).</summary>
	void RegisterPhaseTimer(uint instance);

	/// <summary>0x007A8C04: adds the vector at <paramref name="source"/> to the vector at <paramref name="destination"/> (cdecl, two addresses).</summary>
	void AddVector(uint destination, uint source);

	/// <summary>0x0061CDB0: the virtual no-op (thiscall).</summary>
	void NoOperation(uint instance);

	/// <summary>0x00674B1C: updates the player contact mask and attached player of the swing motion object (thiscall).</summary>
	void UpdatePlayerContacts(uint instance);

	/// <summary>0x006744D4: updates the player contact mask of the swing phase object (thiscall).</summary>
	void UpdatePlayerContactMask(uint instance);

	/// <summary>0x00674474: counts down the expiry timer at +0xD8 while flag 1 is set and flag 8 is not, setting flag 8 when it runs out (thiscall).</summary>
	void AdvanceExpiryTimer(uint instance);

	/// <summary>0x00674460: whether flag 8 of the word at +0xD0 is set (thiscall).</summary>
	uint HasExpired(uint instance);

	/// <summary>0x006744A4: plays the expiry sound 0x587 at the object's position (thiscall).</summary>
	void PlayExpirySound(uint instance);

	/// <summary>0x006744BC: sends the idle notification (0x006946A8 with -1) unless flag 8 of the word at +0xD0 is set (thiscall).</summary>
	void SendIdleNotification(uint instance);

	/// <summary>0x00674E6C: runs the first contact response (thiscall).</summary>
	void RunContactResponseFirst(uint instance);

	/// <summary>0x00674D24: runs the second contact response (thiscall).</summary>
	void RunContactResponseSecond(uint instance);

	/// <summary>0x00674F18: moves the attached players with the object (thiscall).</summary>
	void MoveAttachedPlayers(uint instance);

	/// <summary>0x00674FD0: releases the attached players (thiscall).</summary>
	void ReleaseAttachedPlayers(uint instance);

	/// <summary>0x00674AA0: broadcasts the swing state with the direction word at +0xF8 (thiscall, the state, ret 4).</summary>
	void BroadcastSwingState(uint instance, uint state);

	/// <summary>0x00675248: broadcasts the phase state with the word at +0xE4 (thiscall, the state, ret 4).</summary>
	void BroadcastPhaseState(uint instance, uint state);

	/// <summary>0x00674AB4: broadcasts a state with an explicit second word (thiscall, the state and -1, ret 8); returns eax.</summary>
	uint BroadcastState(uint instance, uint state);

	/// <summary>0x006755AC: the swing motion body of vtable slot 12 (thiscall); returns eax.</summary>
	uint RunSwingSlot12(uint instance);

	/// <summary>0x006755A4: the swing motion body of vtable slot 14 (thiscall); returns eax.</summary>
	uint RunSwingSlot14(uint instance);

	/// <summary>0x00675594: the swing phase body of vtable slot 12 (thiscall); returns eax.</summary>
	uint RunPhaseSlot12(uint instance);

	/// <summary>0x00675544: the swing phase body of vtable slot 14 (thiscall).</summary>
	void RunPhaseSlot14(uint instance);
}

/// <summary>The three floats the swing tuning initializer stores at <c>0x00A8FE5C</c>.</summary>
public static class LobbySwingTuning
{
	/// <summary>The first tuning float.</summary>
	public const uint Global = 0x00A8FE5C;

	/// <summary>The 0x00674210 initializer: stores 1.0, 8.0 and 1.5 at <see cref="Global"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00674210)]
	public static void Initialize(INativeMemory memory)
	{
		memory.WriteUInt32(Global, 0x3F800000);
		memory.WriteUInt32(Global + 4, 0x41000000);
		memory.WriteUInt32(Global + 8, 0x3FC00000);
	}
}

/// <summary>The lobby swing motion object (vtable <c>0x00B36460</c>, 0x1C8 bytes): a rotating, drifting platform that counts down a step timer and reverses.</summary>
public static class LobbySwingMotionObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36460;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x1C8;

	/// <summary>The dword stored at +4, the collider template table and the dword the factory passes as the parent.</summary>
	public const uint NameGlobal = 0x009C9918, ColliderTable = 0x009C98C0, ParentGlobal = 0x00ACA350;

	/// <summary>The offsets of the step counter, the drift vector, the angle step, the direction word and its next value.</summary>
	public const uint CounterOffset = 0xD8, DriftOffset = 0xE4, AngleStepOffset = 0xF0, DirectionOffset = 0xF8, NextDirectionOffset = 0xFC;

	/// <summary>The 0x00673DD0 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673DD0)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbySwingMotionHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00673DF4 destructor: stores the vtable, removes the object from the entity table, releases the colliders and runs the swing base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673DF4)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySwingMotionHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		LobbySwingBaseObject.Destroy(instance, memory, host);
	}

	/// <summary>The 0x00673EE8 function (vtable slot 20, shared by the swing classes; thiscall, one argument, ret 4): broadcasts the argument with -1 as the second word. Returns eax of the callee.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="state">The state.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The callee's eax.</returns>
	[Original(0x00673EE8)]
	public static uint BroadcastNoTarget(uint instance, uint state, ILobbySwingMotionHost host) => host.BroadcastState(instance, state);

	/// <summary>
	/// The 0x00673EF8 function (vtable slot 13): updates the player contacts, the expiry timer and the two contact responses; when the object has expired it plays the expiry sound, releases the timer handle and broadcasts swing state 3,
	/// otherwise it sends the idle notification.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673EF8)]
	public static void Tick(uint instance, ILobbySwingMotionHost host)
	{
		host.UpdatePlayerContacts(instance);
		host.AdvanceExpiryTimer(instance);
		host.RunContactResponseFirst(instance);
		host.RunContactResponseSecond(instance);
		if (host.HasExpired(instance) != 0)
		{
			host.PlayExpirySound(instance);
			host.ReleaseTimerHandle(instance);
			host.BroadcastSwingState(instance, 3);
			return;
		}
		host.SendIdleNotification(instance);
	}

	/// <summary>
	/// The 0x00673F44 function (vtable slot 17): counts the step counter down; while it is not below zero adds the drift vector (+0xE4) to the position (+0x38), turns the angle (+0x60) by the angle step (+0xF0, kept to 16 bits) and moves the attached
	/// players. When it goes below zero it copies the next direction (+0xFC) to the direction (+0xF8), sets the angle to 0x8000 when that is non-zero and to 0 otherwise, releases the attached players and broadcasts swing state 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673F44)]
	public static void Step(uint instance, INativeMemory memory, ILobbySwingMotionHost host)
	{
		int counter = unchecked((int)memory.ReadUInt32(instance + CounterOffset)) - 1;
		memory.WriteUInt32(instance + CounterOffset, unchecked((uint)counter));
		if (counter >= 0)
		{
			host.AddVector(instance + 0x38, instance + DriftOffset);
			uint angle = unchecked(memory.ReadUInt32(instance + 0x60) + memory.ReadUInt32(instance + AngleStepOffset));
			memory.WriteUInt32(instance + 0x60, angle & 0xFFFF);
			host.MoveAttachedPlayers(instance);
			return;
		}
		uint next = memory.ReadUInt32(instance + NextDirectionOffset);
		memory.WriteUInt32(instance + DirectionOffset, next);
		memory.WriteUInt32(instance + 0x60, next != 0 ? 0x8000u : 0u);
		host.ReleaseAttachedPlayers(instance);
		host.BroadcastSwingState(instance, 1);
	}

	/// <summary>
	/// The 0x00674268 function (vtable slot 16): runs the virtual no-op, restarts the step counter at 250 and sets the drift by the direction word (+0xF8): when it is non-zero the next direction is 0, the drift X -1 and the angle step -131;
	/// otherwise the angle step 131, the next direction 1 and the drift X 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674268)]
	public static void Restart(uint instance, INativeMemory memory, ILobbySwingMotionHost host)
	{
		host.NoOperation(instance);
		uint direction = memory.ReadUInt32(instance + DirectionOffset);
		memory.WriteUInt32(instance + CounterOffset, 0xFA);
		if (direction != 0)
		{
			memory.WriteUInt32(instance + NextDirectionOffset, 0);
			memory.WriteUInt32(instance + DriftOffset, 0xBF800000);
			memory.WriteUInt32(instance + AngleStepOffset, 0xFFFFFF7D);
			return;
		}
		memory.WriteUInt32(instance + AngleStepOffset, 0x83);
		memory.WriteUInt32(instance + NextDirectionOffset, 1);
		memory.WriteUInt32(instance + DriftOffset, 0x3F800000);
	}

	/// <summary>The 0x006742C8 function (vtable slot 14): runs the swing motion body for slot 14 and returns its eax.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The callee's eax.</returns>
	[Original(0x006742C8)]
	public static uint RunSlot14(uint instance, ILobbySwingMotionHost host) => host.RunSwingSlot14(instance);

	/// <summary>The 0x006742D0 function (vtable slot 12): runs the swing motion body for slot 12 and returns its eax.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The callee's eax.</returns>
	[Original(0x006742D0)]
	public static uint RunSlot12(uint instance, ILobbySwingMotionHost host) => host.RunSwingSlot12(instance);

	/// <summary>
	/// The 0x00673FB8 factory (cdecl, one argument): allocates the object and runs the swing base constructor with the parent global and the spawn record, stores the vtable and name, initializes the two colliders from
	/// <see cref="ColliderTable"/>, registers the object and, for each further collider (index 1 up to the count at +0xA8), sets its mask to 0x300. Returns the object or zero.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00673FB8)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbySwingMotionHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		host.ConstructSwingMotionBase(instance, memory.ReadUInt32(ParentGlobal), spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(NameGlobal));
		host.InitializeColliders(instance, ColliderTable, 2);
		host.RegisterEntity(instance);
		if (unchecked((int)memory.ReadUInt32(instance + 0xA8)) > 1)
		{
			uint index = 1;
			do
			{
				host.SetColliderMask(instance, index, 0x300);
				index++;
			}
			while (unchecked((int)index) < unchecked((int)memory.ReadUInt32(instance + 0xA8)));
		}
		return instance;
	}
}

/// <summary>The lobby swing phase object (vtable <c>0x00B364E0</c>, 0xE8 bytes): a timed object that cycles through broadcast phases.</summary>
public static class LobbySwingPhaseObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B364E0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xE8;

	/// <summary>The dword stored at +4 and the collider template table.</summary>
	public const uint NameGlobal = 0x009C991C, ColliderTable = 0x009C9860;

	/// <summary>The offset of the phase counter.</summary>
	public const uint CounterOffset = 0xD8;

	/// <summary>The 0x00673E5C deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673E5C)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbySwingMotionHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00673E80 destructor: stores the vtable, removes the object from the entity table, releases the colliders and runs the swing phase base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673E80)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySwingMotionHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroySwingPhaseBase(instance);
	}

	/// <summary>
	/// The 0x006740A8 function (vtable slot 13): updates the player contact mask and the expiry timer; when the object has expired it plays the expiry sound and broadcasts phase state 3, otherwise it sends the idle notification.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006740A8)]
	public static void Tick(uint instance, ILobbySwingMotionHost host)
	{
		host.UpdatePlayerContactMask(instance);
		host.AdvanceExpiryTimer(instance);
		if (host.HasExpired(instance) != 0)
		{
			host.PlayExpirySound(instance);
			host.BroadcastPhaseState(instance, 3);
			return;
		}
		host.SendIdleNotification(instance);
	}

	/// <summary>The 0x006740E0 function (vtable slot 15): counts the phase counter down and, once it is below zero, broadcasts phase state 5.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006740E0)]
	public static void ExpireToFinalPhase(uint instance, INativeMemory memory, ILobbySwingMotionHost host) => CountDown(instance, 5, memory, host);

	/// <summary>The 0x006740FC function (vtable slot 19): counts the phase counter down and, once it is below zero, broadcasts phase state 2.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006740FC)]
	public static void ExpireToSecondPhase(uint instance, INativeMemory memory, ILobbySwingMotionHost host) => CountDown(instance, 2, memory, host);

	private static void CountDown(uint instance, uint phase, INativeMemory memory, ILobbySwingMotionHost host)
	{
		int counter = unchecked((int)memory.ReadUInt32(instance + CounterOffset)) - 1;
		memory.WriteUInt32(instance + CounterOffset, unchecked((uint)counter));
		if (counter < 0)
			host.BroadcastPhaseState(instance, phase);
	}

	/// <summary>The 0x00674118 factory (cdecl, one argument): allocates the object and runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00674118)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbySwingMotionHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(LobbySwingMotionObject.ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x00674194 constructor (thiscall, parent and spawn record, ret 8): runs the swing phase base constructor, stores the vtable and name, initializes the two colliders from <see cref="ColliderTable"/>, registers the object and its timer.
	/// Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00674194)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbySwingMotionHost host)
	{
		host.ConstructSwingPhaseBase(instance, parent, spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(NameGlobal));
		host.InitializeColliders(instance, ColliderTable, 2);
		host.RegisterEntity(instance);
		host.RegisterPhaseTimer(instance);
		return instance;
	}

	/// <summary>The 0x00674230 function (vtable slot 18): runs the virtual no-op and sets the phase counter to 30.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674230)]
	public static void ResetCounter(uint instance, INativeMemory memory, ILobbySwingMotionHost host)
	{
		host.NoOperation(instance);
		memory.WriteUInt32(instance + CounterOffset, 30);
	}

	/// <summary>The 0x00674248 function (vtable slot 14): runs the swing phase body for slot 14 and sets the phase counter to 30.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674248)]
	public static void RestartCounter(uint instance, INativeMemory memory, ILobbySwingMotionHost host)
	{
		host.RunPhaseSlot14(instance);
		memory.WriteUInt32(instance + CounterOffset, 30);
	}

	/// <summary>The 0x00674260 function (vtable slot 12): runs the swing phase body for slot 12 and returns its eax.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The callee's eax.</returns>
	[Original(0x00674260)]
	public static uint RunSlot12(uint instance, ILobbySwingMotionHost host) => host.RunPhaseSlot12(instance);
}

/// <summary>The lobby swing base object (vtable <c>0x00B366E0</c>): the destructor layer between the swing motion object and the swing root object.</summary>
public static class LobbySwingBaseObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B366E0;

	/// <summary>The 0x006742FC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006742FC)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbySwingMotionHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00674320 destructor: stores the vtable, releases the timer handle and runs the swing root destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674320)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySwingMotionHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.ReleaseTimerHandle(instance);
		host.DestroySwingRoot(instance);
	}
}

/// <summary>The lobby swing root object (vtable <c>0x00B36660</c>): the base class of the swing objects.</summary>
public static class LobbySwingRootObject
{
	/// <summary>The 0x006742D8 deleting destructor (thiscall, flags, ret 4): runs the swing root destructor, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006742D8)]
	public static void Delete(uint instance, uint flags, ILobbySwingMotionHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), host.DestroySwingRoot, host);
}
