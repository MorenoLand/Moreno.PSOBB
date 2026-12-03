using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the distance culled effect objects (vtables <c>0x00B33940</c>, <c>0x00B33970</c> and <c>0x00B339A0</c>).</summary>
public interface IDistanceCulledEffectHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the destructor of the field entity the effect objects derive from (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructFieldEntity(uint instance, uint parent);

	/// <summary>0x007BA33C: the set data application the constructor reaches through the vtable's slot 5, whose target it reads from the image (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function the slot holds.</param>
	/// <param name="setData">The set data record.</param>
	void ApplySetDataThroughSlot(uint instance, uint function, uint setData);

	/// <summary>0x0078EA2C: the squared distance between two position records (cdecl, two arguments; the result is the float in <c>st0</c>).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	double DistanceSquared(uint first, uint second);

	/// <summary>0x00508DB8: moves the effect to a position (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="position">The position record.</param>
	void SetEffectPosition(uint effect, uint position);

	/// <summary>0x00508DD0: sets the effect's target vector (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="target">The vector record.</param>
	void SetEffectTarget(uint effect, uint target);

	/// <summary>0x00508DAC: sets the effect's float at +0x24 (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="valueBits">The raw float.</param>
	void SetEffectLevel(uint effect, uint valueBits);

	/// <summary>0x00508EE4: sets the effect's color word at +0x4C and bit 0x100 of its word +0x2C (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="color">The color.</param>
	void SetEffectColor(uint effect, uint color);

	/// <summary>0x00508F08: sets bits in the effect's word +0x2E (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="bits">The bits.</param>
	void SetEffectHighBits(uint effect, uint bits);

	/// <summary>0x00508F28: clears bits in the effect's word +0x2C (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="bits">The bits.</param>
	void ClearEffectLowBits(uint effect, uint bits);

	/// <summary>0x00508F38: clears bits in the effect's word +0x2E (the effect in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="effect">The effect handle.</param>
	/// <param name="bits">The bits.</param>
	void ClearEffectHighBits(uint effect, uint bits);

	/// <summary>0x00509DC4: creates a particle effect at a position with a record, a kind and flags (cdecl, four arguments).</summary>
	/// <param name="position">The position record.</param>
	/// <param name="record">The second record.</param>
	/// <param name="kind">The particle kind.</param>
	/// <param name="flags">The creation flags.</param>
	/// <returns>The effect handle.</returns>
	uint CreateEffectWithFlags(uint position, uint record, uint kind, uint flags);

	/// <summary>0x00509B24: creates a particle effect at a position with a record and a kind (cdecl, three arguments).</summary>
	/// <param name="position">The position record.</param>
	/// <param name="record">The second record.</param>
	/// <param name="kind">The particle kind.</param>
	/// <returns>The effect handle.</returns>
	uint CreateEffect(uint position, uint record, uint kind);

	/// <summary>0x00807AC0: the current area id (cdecl, no arguments).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x008173B4: whether the task and its parents are not queued for destruction (thiscall).</summary>
	/// <param name="instance">The task.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint AllParentsUnqueued(uint instance);

	/// <summary>0x0061CDB0: the debug print, a one-byte <c>ret</c> in this build (cdecl, four arguments).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	/// <param name="fourth">The fourth argument.</param>
	void DebugPrint(uint first, uint second, uint third, uint fourth);
}

/// <summary>
/// The distance culled effect objects: a field entity that holds one particle effect (+0x90) at its position (+0x38) while the camera is within a squared
/// distance (+0x94), and marks itself for release (bit 0 of the word +8) once the camera is farther. The base class (vtable <c>0x00B33940</c>) only runs that
/// culling; the leaf (vtable <c>0x00B339A0</c>) creates the effect from the spawn data.
/// </summary>
/// <remarks>Spawn data: +0x68 the particle kind, +0x6C the effect's two floats at +0x44 and +0x48, +0x70 the mode, +0x84 the id word, +0x88 the flag pair, +0x8C the color, +0x9C the flags.</remarks>
public static class DistanceCulledEffectObjects
{
	/// <summary>The vtable of the base class.</summary>
	public const uint BaseVtable = 0x00B33940;

	/// <summary>The vtable of the middle class, which only has a destructor in this range.</summary>
	public const uint MiddleVtable = 0x00B33970;

	/// <summary>The vtable of the leaf class.</summary>
	public const uint LeafVtable = 0x00B339A0;

	/// <summary>The vtable slot 5 of the base class the base constructor passes the set data to.</summary>
	public const uint SetDataSlot = 0x00B33954;

	/// <summary>The class id the base constructor stores at +4.</summary>
	public const uint BaseClassGlobal = 0x009C8834;

	/// <summary>The class id the leaf constructor stores at +4.</summary>
	public const uint LeafClassGlobal = 0x009C8838;

	/// <summary>The camera object (position record at +0x178).</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The size of the leaf object.</summary>
	public const int LeafSize = 0x98;

	/// <summary>The offset of the held effect.</summary>
	public const uint EffectOffset = 0x90;

	/// <summary>The offset of the squared culling distance.</summary>
	public const uint LimitOffset = 0x94;

	/// <summary>The squared culling distance of the plain kinds (160000.0).</summary>
	public const uint DefaultLimit = 0x481C4000;

	/// <summary>The squared culling distance of the long range kind (2250000.0).</summary>
	public const uint FarLimit = 0x4A095440;

	/// <summary>The squared culling distance of the very long range kind (100000000.0).</summary>
	public const uint VeryFarLimit = 0x4CBEBC20;

	/// <summary>The number of particle kinds; the kind check accepts 0 up to this.</summary>
	public const int KindCount = 0x240;

	/// <summary>The float at +0x70 from which the mode switch applies.</summary>
	public const uint ModeThreshold = 0x00938F44;

	/// <summary>The divisor of the packed ids at +0x84 (256.0).</summary>
	public const uint IdDivisor = 0x00938F30;

	/// <summary>The zero the ratios are compared with.</summary>
	public const uint RatioZero = 0x00938F2C;

	/// <summary>The smallest nonzero ratio the second id yields (0.0625).</summary>
	public const uint RatioFloor = 0x00938F28;

	/// <summary>The first argument of the kind error print.</summary>
	public const uint KindErrorFormat = 0x00938F4C;

	/// <summary>The second argument of the kind error print.</summary>
	public const uint KindErrorFile = 0x00938F70;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void SetFlagWord(INativeMemory memory, uint address, ushort bits) =>
		memory.WriteUInt16(address, (ushort)(memory.ReadUInt16(address) | bits));

	/// <summary>The 0x006606F8 deleting destructor of the base class (vtable slot 0): runs <see cref="DestroyBase"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006606F8)]
	public static void DeletingDestroyBase(uint instance, int flags, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyBase(address, memory, host), host);
	}

	/// <summary>The 0x0066071C deleting destructor of the leaf class (vtable slot 0): runs <see cref="DestroyLeaf"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066071C)]
	public static void DeletingDestroyLeaf(uint instance, int flags, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyLeaf(address, memory, host), host);
	}

	/// <summary>The 0x00660740 destructor of the leaf class: stores the leaf vtable and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660740)]
	public static void DestroyLeaf(uint instance, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, LeafVtable);
		DestroyBase(instance, memory, host);
	}

	/// <summary>The 0x00660790 destructor of the base class: stores the base vtable, releases the held effect (word +8 |= 1, field cleared) and runs the field entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660790)]
	public static void DestroyBase(uint instance, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, BaseVtable);
		NativeObjects.ReleaseChild(instance, (int)EffectOffset, memory);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>The 0x00660804 deleting destructor of the middle class (vtable slot 0): runs <see cref="DestroyMiddle"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660804)]
	public static void DeletingDestroyMiddle(uint instance, int flags, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyMiddle(address, memory, host), host);
	}

	/// <summary>The 0x00660828 destructor of the middle class: stores the middle vtable and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660828)]
	public static void DestroyMiddle(uint instance, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, MiddleVtable);
		DestroyBase(instance, memory, host);
	}

	/// <summary>
	/// The 0x006608D4 step (vtable slot 1): sets bit 0 of the word +8 when the squared distance from the camera to +0x38 is greater than the limit at +0x94
	/// (a NaN distance is not); otherwise moves the held effect, when there is one, to +0x38 and sets its target to +0x5C.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006608D4)]
	public static void Step(uint instance, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint cameraPosition = memory.ReadUInt32(CameraGlobal) + 0x178;
		double distance = host.DistanceSquared(instance + 0x38, cameraPosition);
		if (distance > Single(memory, instance + LimitOffset))
		{
			SetFlagWord(memory, instance + 8, 1);
			return;
		}

		uint effect = memory.ReadUInt32(instance + EffectOffset);
		if (effect == 0)
			return;
		host.SetEffectPosition(effect, instance + 0x38);
		host.SetEffectTarget(memory.ReadUInt32(instance + EffectOffset), instance + 0x5C);
	}

	/// <summary>The 0x0066092C function (vtable slot 2): returns the base task check's result.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The check's result.</returns>
	[Original(0x0066092C)]
	public static uint CheckTaskState(uint instance, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.AllParentsUnqueued(instance);
	}

	/// <summary>The 0x00660938 factory of the leaf class (cdecl, one argument; not in functions.tsv): allocates <see cref="LeafSize"/> bytes and constructs the object under <see cref="ParentGlobal"/>; zero when the allocation failed.</summary>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x00660938)]
	public static uint CreateLeaf(uint setData, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(LeafSize);
		if (instance == 0)
			return 0;
		return ConstructLeaf(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
	}

	/// <summary>The 0x006609B4 constructor of the leaf class (ret 8): runs <see cref="ConstructBase"/>, stores the leaf vtable and class id and creates the effect.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006609B4)]
	public static uint ConstructLeaf(uint instance, uint parent, uint setData, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ConstructBase(instance, parent, setData, memory, host);
		memory.WriteUInt32(instance, LeafVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(LeafClassGlobal));
		CreateHeldEffect(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00660A1C constructor of the base class (ret 8): field entity base, vtable, class id, the set data through vtable slot 5 (called even when it is zero),
	/// bit 0x10 of the word +8, no effect and the default culling distance.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00660A1C)]
	public static uint ConstructBase(uint instance, uint parent, uint setData, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldEntity(instance, parent);
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseClassGlobal));
		host.ApplySetDataThroughSlot(instance, memory.ReadUInt32(SetDataSlot), setData);
		SetFlagWord(memory, instance + 8, 0x10);
		memory.WriteUInt32(instance + EffectOffset, 0);
		memory.WriteUInt32(instance + LimitOffset, DefaultLimit);
		return instance;
	}

	/// <summary>
	/// The 0x00660AAC effect creation: the particle kind is the truncated float at +0x68 (a kind outside 0..0x23F only prints a debug message); the float at +0x70
	/// picks the creation call (below the threshold or a NaN: flags 2 or 0x42, otherwise by its truncated value 2, 3 or the plain call) with bit 0x2000 for a flag
	/// pair of 1 at +0x88; the held effect goes to +0x90 and the culling distance at +0x94 follows the area and the words at +0x84 and +0x8C.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660AAC)]
	public static void CreateHeldEffect(uint instance, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int kind = FloatingPointMath.TruncateToInt32(Single(memory, instance + 0x68));
		if (!IsKindInRange(kind))
			host.DebugPrint(KindErrorFormat, KindErrorFile, 0xEC, unchecked((uint)kind));
		float mode = Single(memory, instance + 0x70);
		uint position = instance + 0x38;
		uint record = instance + 0x5C;
		uint effect;
		if (mode >= Single(memory, ModeThreshold))
		{
			int selector = FloatingPointMath.TruncateToInt32(mode);
			if (selector == 2)
				effect = host.CreateEffectWithFlags(position, record, unchecked((uint)kind), PairFlags(instance, memory, 8, 0x48));
			else if (selector == 3)
				effect = host.CreateEffectWithFlags(position, record, unchecked((uint)kind), PairFlags(instance, memory, 4, 0x44));
			else
			{
				uint idWord = memory.ReadUInt32(instance + 0x84);
				uint flags = idWord == 1 ? 0x40u : 0u;
				uint pairWord = memory.ReadUInt32(instance + 0x88);
				if (pairWord == 1)
					flags |= 0x2000;
				if (idWord == 1 || pairWord == 1)
					effect = host.CreateEffectWithFlags(position, record, unchecked((uint)kind), flags);
				else
					effect = host.CreateEffect(position, record, unchecked((uint)kind));
			}
		}
		else
		{
			effect = host.CreateEffectWithFlags(position, record, unchecked((uint)kind), PairFlags(instance, memory, 2, 0x42));
		}

		memory.WriteUInt32(instance + EffectOffset, effect);
		uint area = host.GetAreaId();
		bool farKind = area == 0xE || memory.ReadUInt32(instance + 0x84) == 1;
		uint colorWord = memory.ReadUInt32(instance + 0x8C);
		memory.WriteUInt32(instance + LimitOffset, farKind && colorWord != 1 ? FarLimit : DefaultLimit);
		if (colorWord == 1 && memory.ReadUInt32(instance + 0x84) == 1)
			memory.WriteUInt32(instance + LimitOffset, VeryFarLimit);
	}

	/// <summary>The flags of a creation call: <paramref name="whenIdSet"/> when the word at +0x84 is 1 and <paramref name="otherwise"/> if not, plus 0x2000 when the word at +0x88 is 1.</summary>
	private static uint PairFlags(uint instance, INativeMemory memory, uint otherwise, uint whenIdSet)
	{
		uint flags = memory.ReadUInt32(instance + 0x84) == 1 ? whenIdSet : otherwise;
		if (memory.ReadUInt32(instance + 0x88) == 1)
			flags |= 0x2000;
		return flags;
	}

	/// <summary>The 0x00660CE4 kind check (ret 4): whether the kind is in 0..<see cref="KindCount"/> - 1 (signed).</summary>
	/// <param name="kind">The particle kind.</param>
	/// <returns><see langword="true"/> when the kind is valid.</returns>
	[Original(0x00660CE4)]
	public static bool IsKindInRange(int kind) => kind >= 0 && kind < KindCount;

	/// <summary>
	/// The 0x00660D00 refresh: copies +0x6C into the effect's floats at +0x44 and +0x48 (the effect must exist), passes +0x70 to its level, sets the culling distance,
	/// derives the effect's two ratios (+0x64 from bits 8..19 and +0x68 from bits 20..31 of the id word at +0x84, divided by 256, the second raised to 0.0625 when
	/// it is smaller but not zero), updates its flag bits and the word pair and applies the color at +0x8C.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660D00)]
	public static void RefreshEffect(uint instance, INativeMemory memory, IDistanceCulledEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(instance + EffectOffset);
		uint level = memory.ReadUInt32(instance + 0x6C);
		memory.WriteUInt32(effect + 0x44, level);
		memory.WriteUInt32(effect + 0x48, level);
		host.SetEffectLevel(memory.ReadUInt32(instance + EffectOffset), memory.ReadUInt32(instance + 0x70));
		if ((memory.ReadUInt32(instance + 0x9C) & 0x40000001) != 0)
			memory.WriteUInt32(instance + LimitOffset, FarLimit);
		else
			SetCullingLimit(instance, memory.ReadByte(instance + 0x84), memory);
		float divisor = Single(memory, IdDivisor);
		float zero = Single(memory, RatioZero);
		int idWord = unchecked((int)memory.ReadUInt32(instance + 0x84));
		double firstRatio = (double)((idWord >> 8) & 0xFFF) / divisor;
		if (firstRatio != zero)
		{
			effect = memory.ReadUInt32(instance + EffectOffset);
			memory.WriteUInt32(effect + 0x64, BitConverter.SingleToUInt32Bits((float)firstRatio));
			SetFlagWord(memory, effect + 0x2E, 8);
		}
		else if (IsFlagged(instance, memory))
		{
			host.ClearEffectHighBits(memory.ReadUInt32(instance + EffectOffset), 8);
		}

		idWord = unchecked((int)memory.ReadUInt32(instance + 0x84));
		double secondRatio = (double)((idWord >> 20) & 0xFFF) / divisor;
		float floor = Single(memory, RatioFloor);
		if (secondRatio > zero && !(secondRatio >= floor))
			secondRatio = floor;
		if (secondRatio != zero)
		{
			effect = memory.ReadUInt32(instance + EffectOffset);
			memory.WriteUInt32(effect + 0x68, BitConverter.SingleToUInt32Bits((float)secondRatio));
			SetFlagWord(memory, effect + 0x2E, 0x10);
		}
		else if (IsFlagged(instance, memory))
		{
			host.ClearEffectHighBits(memory.ReadUInt32(instance + EffectOffset), 0x10);
		}

		if (!IsFlagged(instance, memory))
			StoreFlagWords(instance, memory);
		uint color = memory.ReadUInt32(instance + 0x8C);
		if (color == 0xFFFFFFFF)
		{
			host.ClearEffectLowBits(memory.ReadUInt32(instance + EffectOffset), 0x100);
			return;
		}

		if (((color >> 24) & 0xFF) == 0)
			host.ClearEffectHighBits(memory.ReadUInt32(instance + EffectOffset), 4);
		else
			host.SetEffectHighBits(memory.ReadUInt32(instance + EffectOffset), 4);
		host.SetEffectColor(memory.ReadUInt32(instance + EffectOffset), color);
	}

	/// <summary>The 0x00660EC4 culling distance by kind (ret 4): 1 gives 2250000.0, 2 gives 100000000.0, 3 gives 40000.0, 4 gives 10000.0 and anything else 160000.0.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="kind">The distance kind.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00660EC4)]
	public static void SetCullingLimit(uint instance, uint kind, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint limit = kind switch
		{
			1 => FarLimit,
			2 => VeryFarLimit,
			3 => 0x471C4000,
			4 => 0x461C4000,
			_ => DefaultLimit,
		};
		memory.WriteUInt32(instance + LimitOffset, limit);
	}

	/// <summary>The 0x00660F20 test: whether bit 31 of the flags at +0x9C is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns><see langword="true"/> when the bit is set.</returns>
	[Original(0x00660F20)]
	public static bool IsFlagged(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return (memory.ReadUInt32(instance + 0x9C) & 0x80000000) != 0;
	}

	/// <summary>The 0x00660F38 store: the high half of the word at +0x88 goes to the word at +0x98 and its low half to the word at +0x9A.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00660F38)]
	public static void StoreFlagWords(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint word = memory.ReadUInt32(instance + 0x88);
		memory.WriteUInt16(instance + 0x98, (ushort)(word >> 16));
		memory.WriteUInt16(instance + 0x9A, (ushort)word);
	}
}
