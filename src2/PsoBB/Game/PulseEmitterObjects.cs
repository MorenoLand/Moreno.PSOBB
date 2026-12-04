using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The callees of the pulse emitter field objects: the one on vtable <c>0x00B31100</c> (<see cref="PulseEmitterObject"/>) and the
/// sibling on <c>0x00B31260</c> (<see cref="PulseEmitterAltObject"/>). They fire effects while a player stands near, then hurt the players around them.
/// </summary>
public interface IPulseEmitterHost : INativeObjectHost
{
	/// <summary>0x004F7C84: the pause check (cdecl); the objects do not step while it returns non-zero.</summary>
	/// <returns>The callee's <c>eax</c>.</returns>
	uint IsPaused();

	/// <summary>0x0068D5A8: the player entity for a slot (cdecl, one argument); zero when the slot is empty.</summary>
	/// <param name="index">The player slot.</param>
	/// <returns>The player's address.</returns>
	uint GetPlayer(uint index);

	/// <summary>0x007A9180: the squared planar distance between the positions at two addresses, returned in st0 (cdecl, two arguments).</summary>
	/// <param name="first">The first position.</param>
	/// <param name="second">The second position.</param>
	/// <returns>The squared distance.</returns>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0078EA2C: the squared 3D distance between the positions at two addresses, returned in st0 (cdecl, two arguments).</summary>
	/// <param name="first">The first position.</param>
	/// <param name="second">The second position.</param>
	/// <returns>The squared distance.</returns>
	double DistanceSquared(uint first, uint second);

	/// <summary>0x007AA094: advances the object's body animation (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void AnimateBody(uint instance);

	/// <summary>0x006946A8: broadcasts the object's state to the other players (cdecl, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="target">The target argument (-1).</param>
	void BroadcastState(uint instance, int target);

	/// <summary>0x005B8610: the model at an index of a model bank (thiscall, one argument, ret 4).</summary>
	/// <param name="bank">The bank.</param>
	/// <param name="index">The index.</param>
	/// <returns>The model's address.</returns>
	uint GetBankModel(uint bank, uint index);

	/// <summary>0x005B8624: the texture list at an index of a model bank (thiscall, one argument, ret 4).</summary>
	/// <param name="bank">The bank.</param>
	/// <param name="index">The index.</param>
	/// <returns>The texture list's address.</returns>
	uint GetBankTextures(uint bank, uint index);

	/// <summary>0x005B8638: the motion at an index of a model bank (thiscall, one argument, ret 4).</summary>
	/// <param name="bank">The bank.</param>
	/// <param name="index">The index.</param>
	/// <returns>The motion's address.</returns>
	uint GetBankMotion(uint bank, uint index);

	/// <summary>0x0061CDB0: a one-byte no-op (thiscall, no arguments).</summary>
	/// <param name="instance">The object.</param>
	void DoNothing(uint instance);

	/// <summary>0x0050B510: spawns an effect at a position (cdecl, two arguments).</summary>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="effect">The effect id.</param>
	void SpawnEffect(uint position, int effect);

	/// <summary>0x00651190: ends the object's life (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void Expire(uint instance);

	/// <summary>0x00807AC0: the current operation mode (cdecl).</summary>
	/// <returns>The mode.</returns>
	int GetOperationMode();

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="offset">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>The player's vtable slot 0x60 (thiscall, six arguments, ret 0x18), a hit; the target is read from the player's vtable.</summary>
	/// <param name="target">The player.</param>
	/// <param name="source">The first argument, the hitting object.</param>
	/// <param name="kind">The second argument.</param>
	/// <param name="amount">The third argument.</param>
	/// <param name="third">The fourth argument.</param>
	/// <param name="fourth">The fifth argument.</param>
	/// <param name="fifth">The sixth argument.</param>
	/// <returns>The callee's <c>st(0)</c>, which the caller discards.</returns>
	float ApplyHit(uint target, uint source, uint kind, float amount, int third, int fourth, int fifth);

	/// <summary>0x007BA468: vtable slot 9, whether the object may be drawn (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (zero: the stack head).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00831290: scales the transform stack head by the three floats at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The scale vector.</param>
	void ScaleMatrix(uint vector);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x007B52EC: clears bits in the flags of a collider (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x00807DE4: whether the current operation mode maps to category 6 (cdecl).</summary>
	/// <returns>The callee's <c>eax</c>.</returns>
	uint IsModeCategorySix();

	/// <summary>0x005C9874: announces the object at a position (cdecl, three arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="flag">The third argument.</param>
	void AnnounceObject(uint instance, uint position, uint flag);

	/// <summary>0x008113BC: the activation hook run on the object (cdecl, one argument).</summary>
	/// <param name="instance">The object.</param>
	void RunActivationHook(uint instance);

	/// <summary>0x007B5038: stores a four-byte table record for the object (thiscall, one argument, ret 4); the record lives on the stack.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The two words of the record.</param>
	void StoreTableRecord(uint instance, ReadOnlySpan<ushort> record);

	/// <summary>0x00770748: the field entity base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument.</param>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>0x00770660: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyFieldBase(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007BA33C: vtable slot 5, copies the spawn record into the object (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn argument.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x007AA4C8: applies a motion preset to the object (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="preset">The preset.</param>
	void ApplyMotionPreset(uint instance, uint preset);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x004066A8: the deleting destructor of a model bank (bank in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="bank">The bank.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteBank(uint bank, int flags);

	/// <summary>0x00650A40: the sibling object's charging step (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void StepAltCharging(uint instance);

	/// <summary>0x00650790: the sibling object's discharging step (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void StepAltDischarging(uint instance);

	/// <summary>0x00650D24: the sibling's vtable slot 23, a table query (thiscall, two arguments, ret 8, float in st0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (0).</param>
	/// <param name="second">The second argument (1.0).</param>
	/// <returns>The callee's <c>st(0)</c>, which the caller discards.</returns>
	float QueryAltTable(uint instance, uint first, float second);
}

/// <summary>Reads and writes the float fields of the pulse emitter objects.</summary>
internal static class PulseEmitterMemory
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Whether the x87 compare of the two values leaves ZF set (equal or unordered).</summary>
	public static bool EqualOrUnordered(float first, float second) => !(first < second) && !(first > second);

	/// <summary>The low dword of a truncating <c>fistp qword</c>.</summary>
	public static uint TruncatedLow(float value) => unchecked((uint)FloatingPointMath.TruncateToInt64(value));
}

/// <summary>
/// The pulse emitter on vtable <c>0x00B31100</c> (constructor <c>0x006503A0</c>, factory <c>0x00650324</c>): it arms when a player comes near,
/// emits effects every few frames while it charges, then sounds off and hurts the players in range.
/// </summary>
public static class PulseEmitterObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B31100;

	/// <summary>The model bank global.</summary>
	public const uint BankGlobal = 0x00A8F660;

	/// <summary>The parent global passed to the base constructor by the factory.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x378;

	private const uint TypeWordGlobal = 0x009C7830;
	private const uint SecondTypeWord = 0x009C7838;
	private const uint ColliderTable = 0x009C7868;
	private const uint HeightGlobal = 0x009C786C;
	private const uint PlayerAreaGlobal = 0x00AAFCA0;
	private const uint ModeGlobal = 0x00AAFDB8;
	private const uint TableGlobal = 0x00AB02BC;
	private const uint FirstEffectGlobal = 0x00A8F658;
	private const uint SecondEffectGlobal = 0x00A8F65C;

	private const uint StateOffset = 0x32E;
	private const uint TimerOffset = 0x2B8;
	private const uint FadingOffset = 0x364;
	private const uint FadeOffset = 0x36C;

	private const uint ConstantBF0 = 0x00936BF0;
	private const uint ConstantBF8 = 0x00936BF8;
	private const uint ConstantBFC = 0x00936BFC;
	private const uint ConstantC00 = 0x00936C00;
	private const uint ConstantBDC = 0x00936BDC;
	private const uint ConstantBE0 = 0x00936BE0;
	private const uint ConstantBE4 = 0x00936BE4;
	private const uint ConstantBEC = 0x00936BEC;
	private const uint ConstantC0C = 0x00936C0C;
	private const uint ConstantC14 = 0x00936C14;
	private const uint ConstantC18 = 0x00936C18;
	private const uint ConstantC20 = 0x00936C20;
	private const uint ConstantC24 = 0x00936C24;
	private const uint ConstantC28 = 0x00936C28;
	private const uint ConstantC2C = 0x00936C2C;
	private const uint ConstantC30 = 0x00936C30;
	private const uint ConstantC34 = 0x00936C34;
	private const uint ConstantC38 = 0x00936C38;
	private const uint ConstantC3C = 0x00936C3C;
	private const uint ConstantC40 = 0x00936C40;
	private const uint ConstantC48 = 0x00936C48;
	private const uint ConstantC58 = 0x00936C58;

	/// <summary>The 0x0064F918 deleting destructor (vtable slot 0, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F918)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPulseEmitterHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0064F93C destructor: stores <see cref="Vtable"/>, unregisters the entity (0x007B4E84), releases the colliders (0x007B9C8C) and runs the field entity base destructor (0x00770660).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F93C)]
	public static void Destroy(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldBase(instance);
	}

	/// <summary>
	/// The 0x0064FA30 query (vtable slot 25, ret 8): runs the table refresh (slot 23, <see cref="RefreshTableRecord"/>) with (0, 1.0) and returns the constant at 0x00936C58.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant.</returns>
	[Original(0x0064FA30)]
	public static float RefreshAndGetConstant(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		RefreshTableRecord(instance, memory, host);
		return PulseEmitterMemory.ReadSingle(memory, ConstantC58);
	}

	/// <summary>
	/// The 0x00650210 query (vtable slot 24, ret 0x18): for the selectors 0 to 4 and 0x13 runs the table refresh (<see cref="RefreshTableRecord"/>), then returns the constant at 0x00936BE4.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="selector">The second stack argument (the original pops six dwords).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant.</returns>
	[Original(0x00650210)]
	public static float RefreshForSelector(uint instance, uint selector, INativeMemory memory, IPulseEmitterHost host)
	{
		if (selector is 0 or 1 or 2 or 3 or 4 or 0x13)
			RefreshTableRecord(instance, memory, host);
		return PulseEmitterMemory.ReadSingle(memory, ConstantBE4);
	}

	/// <summary>
	/// The 0x00650248 table refresh (vtable slot 23, ret 8): when the word at +0x1C is at least 0x1000 it expires the object, then marks the record
	/// of the word at +4 of the linked record (at +0x80) in the 0xB9F entry table at 0x00AB02BC and stores it. Always returns the constant at 0x00936BE0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant.</returns>
	[Original(0x00650248)]
	public static float RefreshTableRecord(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (memory.ReadUInt16(instance + 0x1C) >= 0x1000)
		{
			host.Expire(instance);
			StoreLinkedRecord(instance, memory, host);
		}
		return PulseEmitterMemory.ReadSingle(memory, ConstantBE0);
	}

	private static void StoreLinkedRecord(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		uint record = memory.ReadUInt32(instance + 0x80);
		if (record == 0)
			return;
		int index = unchecked((short)memory.ReadUInt16(record + 4));
		if (index < 0 || index > 0xB9F)
			return;
		uint table = memory.ReadUInt32(TableGlobal);
		ushort second = memory.ReadUInt16(unchecked((uint)(table + index * 4 + 2)));
		index = unchecked((short)memory.ReadUInt16(record + 4));
		if (index >= 0 && index <= 0xB9F)
		{
			table = memory.ReadUInt32(TableGlobal);
			memory.WriteUInt16(unchecked((uint)(table + index * 4)), 1);
			memory.WriteUInt16(unchecked((uint)(table + index * 4 + 2)), second);
		}
		host.StoreTableRecord(instance, [1, second]);
	}

	/// <summary>The 0x006501E4 range check (vtable slot 20, ret 8): whether the 3D squared distance to another object's position is below the constant at 0x00936BEC.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="other">The other object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when closer, otherwise 0.</returns>
	[Original(0x006501E4)]
	public static uint IsWithinRange(uint instance, uint other, INativeMemory memory, IPulseEmitterHost host)
	{
		double distance = host.DistanceSquared(other + 0x38, instance + 0x38);
		return !(distance >= PulseEmitterMemory.ReadSingle(memory, ConstantBEC)) ? 1u : 0u;
	}

	/// <summary>
	/// The 0x00650140 event handler (vtable slot 4, ret 8): when the word at the record is 1 it arms the object, running <see cref="Arm"/> first
	/// when the second argument is non-zero.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The native address of the event record.</param>
	/// <param name="runArm">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650140)]
	public static void HandleEvent(uint instance, uint record, uint runArm, INativeMemory memory, IPulseEmitterHost host)
	{
		if (unchecked((short)memory.ReadUInt16(record)) != 1)
			return;
		if (runArm != 0)
			Arm(instance, memory, host);
		memory.WriteUInt32(instance + FadingOffset, 1);
	}

	/// <summary>
	/// The 0x00650184 arming step: unless already fading, sets the fading flag, clears collider 0's bit 1, spawns the two effects of the
	/// globals at 0x00A8F658 and 0x00A8F65C at the position at +0x38 and, outside category 6, announces the object, then runs the activation hook.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650184)]
	public static void Arm(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (memory.ReadUInt32(instance + FadingOffset) != 0)
			return;
		memory.WriteUInt32(instance + FadingOffset, 1);
		host.ClearColliderFlags(instance, 0, 1);
		host.SpawnEffect(instance + 0x38, unchecked((int)memory.ReadUInt32(FirstEffectGlobal)));
		host.SpawnEffect(instance + 0x38, unchecked((int)memory.ReadUInt32(SecondEffectGlobal)));
		if (host.IsModeCategorySix() == 0)
			host.AnnounceObject(instance, instance + 0x38, 1);
		host.RunActivationHook(instance);
	}

	/// <summary>The 0x00650304 release: deletes the model bank in <see cref="BankGlobal"/> (flags 1) and clears the global when it is set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650304)]
	public static void ReleaseBank(INativeMemory memory, IPulseEmitterHost host)
	{
		uint bank = memory.ReadUInt32(BankGlobal);
		if (bank == 0)
			return;
		host.DeleteBank(bank, 1);
		memory.WriteUInt32(BankGlobal, 0);
	}

	/// <summary>
	/// The 0x00650324 factory (cdecl, one argument): allocates <see cref="Size"/> bytes and constructs the emitter in them with the parent from
	/// <see cref="ParentGlobal"/>. Returns the object, or zero when the allocation fails.
	/// </summary>
	/// <param name="spawn">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00650324)]
	public static uint Create(uint spawn, INativeMemory memory, IPulseEmitterHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006503A0 constructor (ret 8): runs the base constructor, stores the vtable, applies the spawn record, binds the model, textures and
	/// colliders of the bank, registers the entity, sets the vertical anchors from the height global and runs <see cref="Initialize"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawn">The second stack argument, the spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006503A0)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPulseEmitterHost host)
	{
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeWordGlobal));
		host.ApplySpawn(instance, spawn);
		memory.WriteUInt32(instance + 0x34, host.GetBankModel(memory.ReadUInt32(BankGlobal), 0));
		memory.WriteUInt32(instance + 0x24, host.GetBankTextures(memory.ReadUInt32(BankGlobal), 0));
		memory.WriteUInt32(instance + 0xD8, SecondTypeWord);
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(memory.ReadUInt32(BankGlobal) + 0x430));
		memory.WriteUInt16(instance + 0xB8, 0);
		host.ApplyMotionPreset(instance, 0);
		ushort word = memory.ReadUInt16(instance + 0xB8);
		uint flags = memory.ReadUInt32(instance + 0x30);
		memory.WriteUInt16(instance + 0xB8, word);
		memory.WriteUInt32(instance + 0x30, flags | 0x60000000);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterEntity(instance);
		double anchor = (double)PulseEmitterMemory.ReadSingle(memory, HeightGlobal) / PulseEmitterMemory.ReadSingle(memory, ConstantBDC);
		memory.WriteUInt32(instance + 0x74, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x78, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x7C, memory.ReadUInt32(instance + 0x40));
		float raised = (float)(anchor + PulseEmitterMemory.ReadSingle(memory, instance + 0x78));
		uint x = memory.ReadUInt32(instance + 0x74);
		uint z = memory.ReadUInt32(instance + 0x7C);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x78, raised);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x304, raised);
		memory.WriteUInt32(instance + 0x300, x);
		memory.WriteUInt32(instance + 0x308, z);
		memory.WriteUInt16(instance + StateOffset, 0);
		Initialize(instance, memory);
		return instance;
	}

	/// <summary>
	/// The 0x00650090 initialization: derives the trigger bounds (+0x340..+0x348) and the effect anchors (+0x34C..+0x360) from the spawn
	/// fields and the constants, sets the period (+0x374) to the spawn word +4, clears the fading flag and resets the fade scales to 1.0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00650090)]
	public static void Initialize(uint instance, INativeMemory memory)
	{
		double first = (double)PulseEmitterMemory.ReadSingle(memory, ConstantC00) + PulseEmitterMemory.ReadSingle(memory, instance + 0x68);
		uint period = memory.ReadUInt32(instance + 0x8C);
		uint x = memory.ReadUInt32(instance + 0x38);
		double second = (double)PulseEmitterMemory.ReadSingle(memory, ConstantBFC) + PulseEmitterMemory.ReadSingle(memory, instance + 0x6C);
		double third = (double)PulseEmitterMemory.ReadSingle(memory, ConstantBF8) + PulseEmitterMemory.ReadSingle(memory, instance + 0x70);
		float y = PulseEmitterMemory.ReadSingle(memory, instance + 0x3C);
		float height = PulseEmitterMemory.ReadSingle(memory, HeightGlobal);
		float factor = PulseEmitterMemory.ReadSingle(memory, ConstantBF0);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x340, (float)first);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x344, (float)second);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x348, (float)third);
		double sum = (double)y + height;
		double product = (double)height * factor;
		PulseEmitterMemory.WriteSingle(memory, instance + 0x350, (float)sum);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x35C, (float)(product + sum));
		memory.WriteUInt32(instance + 0x374, unchecked(period + 4));
		uint z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + FadingOffset, 0);
		memory.WriteUInt32(instance + 0x34C, x);
		memory.WriteUInt32(instance + 0x354, z);
		memory.WriteUInt32(instance + 0x358, x);
		memory.WriteUInt32(instance + 0x368, 0x3F800000);
		memory.WriteUInt32(instance + 0x360, z);
		memory.WriteUInt32(instance + FadeOffset, 0x3F800000);
		memory.WriteUInt32(instance + 0x370, 0x3F800000);
	}

	/// <summary>
	/// The 0x00650014 draw (vtable slot 2): when the draw check (slot 9, 300.0 and 20.0) passes it binds the textures, translates to the position, turns by the yaw at +0x60,
	/// scales by the vector at +0x368 while fading and draws the model (posed by the motion at +0xF8 and the frame at +0xC0 unless paused).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650014)]
	public static void Draw(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (host.CheckDraw(instance, 0x43960000, 0x41A00000) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		if (memory.ReadUInt32(instance + FadingOffset) != 0)
			host.ScaleMatrix(instance + 0x368);
		if (host.IsPaused() == 1)
			host.DrawModel(memory.ReadUInt32(instance + 0x34));
		else
			host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xF8), memory.ReadUInt32(instance + 0xC0));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0064FA60 step (vtable slot 1): unless paused it fades a fading object (shrinking the scale at +0x36C and flagging the object once
	/// it has sunk) or runs the state machine at +0x32E (idle, charging, discharging), advances the timer at +0x2B8 and broadcasts the state;
	/// it then rebinds the model from the bank by the motion at +0xF8 and runs the no-op slot.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064FA60)]
	public static void Update(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (host.IsPaused() == 0)
		{
			if (memory.ReadUInt32(instance + FadingOffset) == 0)
			{
				short state = unchecked((short)memory.ReadUInt16(instance + StateOffset));
				float value;
				if (state == 1)
				{
					StepCharging(instance, memory, host);
					value = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
				}
				else if (state == 2)
				{
					StepDischarging(instance, memory, host);
					value = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
				}
				else
				{
					if (state != 0)
					{
						memory.WriteUInt32(instance + TimerOffset, 0xBF800000);
						memory.WriteUInt16(instance + StateOffset, 0);
						memory.WriteUInt16(instance + 0xB8, 0);
					}
					host.AnimateBody(instance);
					value = PollPlayers(instance, memory, host);
				}
				float next = (float)((double)value + PulseEmitterMemory.ReadSingle(memory, ConstantC38));
				uint mode = memory.ReadUInt32(ModeGlobal);
				PulseEmitterMemory.WriteSingle(memory, instance + TimerOffset, next);
				if (mode != 2)
					host.BroadcastState(instance, -1);
			}
			else
				SinkFading(instance, memory);
		}
		RefreshModel(instance, memory, host);
	}

	/// <summary>
	/// The 0x0064FF78 charging step (state 1): advances the body, emits an effect (0x7D) at +0x34C every 15th whole timer value and,
	/// once the timer reaches the constant at 0x00936C0C, resets it to -1.0 and switches to state 2.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064FF78)]
	public static void StepCharging(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		host.AnimateBody(instance);
		float timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		uint whole = PulseEmitterMemory.TruncatedLow(timer);
		if (whole % 15 == 0)
		{
			host.SpawnEffect(instance + 0x34C, 0x7D);
			timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		}
		if (timer >= PulseEmitterMemory.ReadSingle(memory, ConstantC0C))
		{
			memory.WriteUInt32(instance + TimerOffset, 0xBF800000);
			memory.WriteUInt16(instance + StateOffset, 2);
			memory.WriteUInt16(instance + 0xB8, 2);
		}
	}

	/// <summary>
	/// The 0x0064FCE0 discharging step (state 2): advances the body, plays a sound for the operation mode when the timer is at the constant at 0x00936C18,
	/// emits effects (0x7D at +0x358, 0x7E at +0x34C and +0x358) on fixed timer values and at the period, hits each player of the same area within the radius at
	/// +0x348 and expires the object once the timer passes +0x344.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064FCE0)]
	public static void StepDischarging(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		host.AnimateBody(instance);
		float timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		if (PulseEmitterMemory.EqualOrUnordered(timer, PulseEmitterMemory.ReadSingle(memory, ConstantC18)))
		{
			int mode = host.GetOperationMode();
			int sound = mode < 0x17 ? 0x487 : mode <= 0x1B ? 0x4D8 : mode == 0x22 ? 0x545 : mode == 0x23 ? 0x521 : 0x487;
			host.PlaySound(sound, instance + 0x38, 0, 0);
			timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		}
		if (PulseEmitterMemory.EqualOrUnordered(timer, PulseEmitterMemory.ReadSingle(memory, ConstantC18))
			|| PulseEmitterMemory.EqualOrUnordered(timer, PulseEmitterMemory.ReadSingle(memory, ConstantC28))
			|| PulseEmitterMemory.EqualOrUnordered(timer, PulseEmitterMemory.ReadSingle(memory, ConstantC24)))
		{
			host.SpawnEffect(instance + 0x358, 0x7D);
			timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		}
		if (PulseEmitterMemory.EqualOrUnordered(timer, PulseEmitterMemory.ReadSingle(memory, ConstantC20)))
		{
			host.SpawnEffect(instance + 0x34C, 0x7E);
			timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		}
		uint period = memory.ReadUInt32(instance + 0x374);
		uint quotient = 30 / period;
		uint remainder = PulseEmitterMemory.TruncatedLow(timer) % quotient;
		float limit = PulseEmitterMemory.ReadSingle(memory, ConstantC14);
		if (timer > PulseEmitterMemory.ReadSingle(memory, ConstantC24) && limit > timer && remainder == 0)
		{
			host.SpawnEffect(instance + 0x358, 0x7E);
			limit = PulseEmitterMemory.ReadSingle(memory, ConstantC14);
			timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		}
		if (!(limit >= timer) && remainder == 0)
			host.SpawnEffect(instance + 0x34C, 0x7E);
		float radius = PulseEmitterMemory.ReadSingle(memory, instance + 0x348);
		for (uint index = 0; index < 4; index++)
		{
			uint player = host.GetPlayer(index);
			if (player == 0 || memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(PlayerAreaGlobal) || (memory.ReadUInt32(player + 0x30) & 1) != 0)
				continue;
			if (!(host.PlanarDistanceSquared(instance + 0x38, player + 0x38) >= radius))
				host.ApplyHit(player, instance, 0xF, 100.0f, 0, -1, -1);
		}
		if (!(PulseEmitterMemory.ReadSingle(memory, instance + 0x344) > PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset)))
			host.Expire(instance);
	}

	private static float PollPlayers(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (PulseEmitterMemory.ReadSingle(memory, instance + 0x340) > PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset))
		{
			bool near = false;
			for (uint index = 0; index < 4; index++)
			{
				uint player = host.GetPlayer(index);
				if (player != 0 && !(host.PlanarDistanceSquared(instance + 0x38, player + 0x38) >= PulseEmitterMemory.ReadSingle(memory, ConstantC48)))
					near = true;
			}
			if (!near)
				return PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		}
		float armed = PulseEmitterMemory.ReadSingle(memory, ConstantC3C);
		memory.WriteUInt16(instance + StateOffset, 1);
		memory.WriteUInt16(instance + 0xB8, 1);
		return armed;
	}

	private static void SinkFading(uint instance, INativeMemory memory)
	{
		float scale = PulseEmitterMemory.ReadSingle(memory, instance + FadeOffset);
		if (scale > PulseEmitterMemory.ReadSingle(memory, ConstantC34))
		{
			PulseEmitterMemory.WriteSingle(memory, instance + FadeOffset, (float)((double)scale - PulseEmitterMemory.ReadSingle(memory, ConstantC30)));
			return;
		}
		double product = (double)scale * PulseEmitterMemory.ReadSingle(memory, ConstantC40);
		double sunk = (double)PulseEmitterMemory.ReadSingle(memory, instance + 0x3C) - PulseEmitterMemory.ReadSingle(memory, ConstantC2C);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x3C, (float)sunk);
		if (!(sunk > product))
			memory.WriteUInt16(instance + 8, unchecked((ushort)(memory.ReadUInt16(instance + 8) | 1)));
	}

	private static void RefreshModel(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (host.GetBankMotion(memory.ReadUInt32(BankGlobal), 0) == memory.ReadUInt32(instance + 0xF8))
			memory.WriteUInt32(instance + 0x34, host.GetBankModel(memory.ReadUInt32(BankGlobal), 0));
		if (host.GetBankMotion(memory.ReadUInt32(BankGlobal), 1) == memory.ReadUInt32(instance + 0xF8))
			memory.WriteUInt32(instance + 0x34, host.GetBankModel(memory.ReadUInt32(BankGlobal), 1));
		host.DoNothing(instance);
	}
}

/// <summary>
/// The pulse emitter on vtable <c>0x00B31260</c>: the sibling of <see cref="PulseEmitterObject"/> that keeps its fading flag at +0x368, polls
/// every player slot counted at 0x00AAE168 and leaves its charging and discharging steps to its own functions.
/// </summary>
public static class PulseEmitterAltObject
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B31260;

	/// <summary>The model bank global.</summary>
	public const uint BankGlobal = 0x00A8F654;

	private const uint PlayerCountGlobal = 0x00AAE168;
	private const uint ModeGlobal = 0x00AAFDB8;
	private const uint StateOffset = 0x32E;
	private const uint TimerOffset = 0x2B8;
	private const uint FadingOffset = 0x368;
	private const uint FadeOffset = 0x370;
	private const uint ConstantBC8 = 0x00936BC8;
	private const uint ConstantBCC = 0x00936BCC;
	private const uint ConstantBD0 = 0x00936BD0;
	private const uint ConstantC2C = 0x00936C2C;
	private const uint ConstantC30 = 0x00936C30;
	private const uint ConstantC34 = 0x00936C34;
	private const uint ConstantC48 = 0x00936C48;
	private const uint ConstantC50 = 0x00936C50;

	/// <summary>The 0x0064F9A4 deleting destructor (vtable slot 0, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F9A4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPulseEmitterHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0064F9C8 destructor: stores <see cref="Vtable"/>, unregisters the entity (0x007B4E84), releases the colliders (0x007B9C8C) and runs the field entity base destructor (0x00770660).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064F9C8)]
	public static void Destroy(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0064FA48 query (vtable slot 25, ret 8): runs the sibling's slot 23 (0x00650D24) with (0, 1.0) and returns the constant at 0x00936C50.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant.</returns>
	[Original(0x0064FA48)]
	public static float QueryAndGetConstant(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		host.QueryAltTable(instance, 0, 1.0f);
		return PulseEmitterMemory.ReadSingle(memory, ConstantC50);
	}

	/// <summary>
	/// The 0x006504EC step (vtable slot 1): the counterpart of <see cref="PulseEmitterObject.Update"/> for the sibling, whose charging and
	/// discharging steps are 0x00650A40 and 0x00650790 and whose idle poll covers the players counted at 0x00AAE168.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006504EC)]
	public static void Update(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (host.IsPaused() == 0)
		{
			if (memory.ReadUInt32(instance + FadingOffset) == 0)
			{
				short state = unchecked((short)memory.ReadUInt16(instance + StateOffset));
				float value;
				if (state == 1)
				{
					host.StepAltCharging(instance);
					value = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
				}
				else if (state == 2)
				{
					host.StepAltDischarging(instance);
					value = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
				}
				else
				{
					if (state != 0)
					{
						memory.WriteUInt32(instance + TimerOffset, 0xBF800000);
						memory.WriteUInt16(instance + StateOffset, 0);
						memory.WriteUInt16(instance + 0xB8, 0);
					}
					host.AnimateBody(instance);
					value = PollPlayers(instance, memory, host);
				}
				float next = (float)((double)value + PulseEmitterMemory.ReadSingle(memory, ConstantBC8));
				uint mode = memory.ReadUInt32(ModeGlobal);
				PulseEmitterMemory.WriteSingle(memory, instance + TimerOffset, next);
				if (mode != 2)
					host.BroadcastState(instance, -1);
			}
			else
				SinkFading(instance, memory);
		}
		RefreshModel(instance, memory, host);
	}

	private static float PollPlayers(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		float timer = PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		if (!(timer >= PulseEmitterMemory.ReadSingle(memory, instance + 0x344)))
		{
			int count = unchecked((int)memory.ReadUInt32(PlayerCountGlobal));
			if (count <= 0)
				return timer;
			bool near = false;
			uint index = 0;
			do
			{
				uint player = host.GetPlayer((ushort)index);
				if (player != 0 && !(host.PlanarDistanceSquared(instance + 0x38, player + 0x38) >= PulseEmitterMemory.ReadSingle(memory, ConstantC48)))
					near = true;
				index = unchecked(index + 1);
			}
			while ((int)(ushort)index < unchecked((int)memory.ReadUInt32(PlayerCountGlobal)));
			if (!near)
				return PulseEmitterMemory.ReadSingle(memory, instance + TimerOffset);
		}
		float armed = PulseEmitterMemory.ReadSingle(memory, ConstantBCC);
		memory.WriteUInt16(instance + StateOffset, 1);
		memory.WriteUInt16(instance + 0xB8, 1);
		return armed;
	}

	private static void SinkFading(uint instance, INativeMemory memory)
	{
		float scale = PulseEmitterMemory.ReadSingle(memory, instance + FadeOffset);
		if (scale > PulseEmitterMemory.ReadSingle(memory, ConstantC34))
		{
			PulseEmitterMemory.WriteSingle(memory, instance + FadeOffset, (float)((double)scale - PulseEmitterMemory.ReadSingle(memory, ConstantC30)));
			return;
		}
		double product = (double)scale * PulseEmitterMemory.ReadSingle(memory, ConstantBD0);
		double sunk = (double)PulseEmitterMemory.ReadSingle(memory, instance + 0x3C) - PulseEmitterMemory.ReadSingle(memory, ConstantC2C);
		PulseEmitterMemory.WriteSingle(memory, instance + 0x3C, (float)sunk);
		if (!(sunk > product))
			memory.WriteUInt16(instance + 8, unchecked((ushort)(memory.ReadUInt16(instance + 8) | 1)));
	}

	private static void RefreshModel(uint instance, INativeMemory memory, IPulseEmitterHost host)
	{
		if (host.GetBankMotion(memory.ReadUInt32(BankGlobal), 0) == memory.ReadUInt32(instance + 0xF8))
			memory.WriteUInt32(instance + 0x34, host.GetBankModel(memory.ReadUInt32(BankGlobal), 0));
		if (host.GetBankMotion(memory.ReadUInt32(BankGlobal), 1) == memory.ReadUInt32(instance + 0xF8))
			memory.WriteUInt32(instance + 0x34, host.GetBankModel(memory.ReadUInt32(BankGlobal), 1));
		host.DoNothing(instance);
	}
}
