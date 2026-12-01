using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native services called by the triggered map objects built on the shared object base <c>0x005E959C</c>
/// (<see cref="SpinnerObject"/>, <see cref="SpinnerPart"/>, <see cref="RiseAndFallObject"/>, <see cref="EffectSwitchObject"/>
/// and the <see cref="ToggleScaleObject"/> destructors).
/// </summary>
public interface ITriggeredMapObjectHost
{
	/// <summary>0x005E959C: the shared object base constructor (thiscall, parent and spawn record).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent object (the original passes <see cref="TriggeredMapObjects.ObjectRoot"/>).</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	void ConstructBase(byte[] instance, uint parent, uint spawnRecord);

	/// <summary>0x005E61C8: the shared object base destructor.</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees an object's memory.</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>0x005CABA4: allocates memory; zero on failure.</summary>
	/// <param name="size">The size in bytes.</param>
	/// <returns>The address, or zero.</returns>
	uint Allocate(int size);

	/// <summary>Resolves an allocated address to the object's bytes.</summary>
	/// <param name="address">The address <see cref="Allocate"/> returned.</param>
	/// <returns>The object's bytes.</returns>
	byte[] Resolve(uint address);

	/// <summary>0x005E43E8: the model part base constructor (thiscall, four arguments).</summary>
	/// <param name="part">The part.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	/// <param name="fourth">The fourth argument.</param>
	void ConstructPartBase(byte[] part, uint first, uint second, uint third, uint fourth);

	/// <summary>0x005E90B0: whether the object's switch condition currently holds.</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The original's non-zero <c>eax</c>.</returns>
	bool IsTriggered(byte[] instance);

	/// <summary>0x005E90E8: the update the spinner runs while it is not triggered.</summary>
	/// <param name="instance">The object.</param>
	void UpdateUntriggered(byte[] instance);

	/// <summary>0x005E7534: updates the collision area (thiscall, one pointer argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="area">The area inside the object.</param>
	void UpdateCollision(byte[] instance, Span<byte> area);

	/// <summary>0x005C36CC: sends the object's state event (subcommand 0x61) with a value.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="value">The value.</param>
	void SendStateEvent(byte[] instance, int value);

	/// <summary>0x005E5B88: constructs a delayed call at <paramref name="timer"/> (thiscall on the timer).</summary>
	/// <param name="timer">The allocated timer.</param>
	/// <param name="owner">The owner object address.</param>
	/// <param name="callback">The callback address.</param>
	/// <param name="frames">The delay in frames.</param>
	void ConstructDelayedCall(uint timer, uint owner, uint callback, int frames);

	/// <summary>0x005E641C: the proximity update the spinner runs while turning slowly (thiscall, one float).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="range">The range.</param>
	void CheckProximity(byte[] instance, float range);

	/// <summary>0x005E84A8: updates the object's model state.</summary>
	/// <param name="instance">The object.</param>
	void UpdateModel(byte[] instance);

	/// <summary>0x005E6254: renders the object's model (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="mode">The argument.</param>
	void RenderModel(byte[] instance, int mode);

	/// <summary>0x005E83C8: writes the position of a model part (thiscall, index and destination).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="part">The part index.</param>
	/// <param name="destination">Where the twelve-byte vector goes.</param>
	void GetPartPosition(byte[] instance, int part, Span<byte> destination);

	/// <summary>0x005E6334: applies model flags (thiscall, one byte argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The flags.</param>
	void SetModelFlags(byte[] instance, int flags);

	/// <summary>The virtual call through vtable offset <c>+0xC8</c> (<c>0x005E6578</c> in the base vtables): runs an action record.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="action">The action record inside the object.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	/// <param name="fourth">The fourth argument.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	int RunAction(byte[] instance, Span<byte> action, int second, int third, int fourth);

	/// <summary>0x0050B510: spawns a simple sprite effect at a position (cdecl).</summary>
	/// <param name="position">The twelve-byte position.</param>
	/// <param name="spriteId">The sprite id.</param>
	void SpawnSprite(ReadOnlySpan<byte> position, int spriteId);

	/// <summary>0x005FED94: spawns an effect bound to a source vector with a 15-frame timer (cdecl, five arguments).</summary>
	/// <param name="root">The object root (<see cref="TriggeredMapObjects.ObjectRoot"/>).</param>
	/// <param name="owner">The object.</param>
	/// <param name="source">The source vector inside the object.</param>
	/// <param name="offset">The three-float offset.</param>
	/// <param name="rotation">The three-int rotation.</param>
	void SpawnTimedEffect(uint root, byte[] owner, Span<byte> source, ReadOnlySpan<float> offset, ReadOnlySpan<int> rotation);

	/// <summary>0x005FEC70: spawns an effect of a type (cdecl, five arguments).</summary>
	/// <param name="root">The object root (<see cref="TriggeredMapObjects.ObjectRoot"/>).</param>
	/// <param name="owner">The object.</param>
	/// <param name="type">The effect type.</param>
	/// <param name="offset">The three-float offset.</param>
	/// <param name="rotation">The three-int rotation.</param>
	void SpawnTypedEffect(uint root, byte[] owner, int type, ReadOnlySpan<float> offset, ReadOnlySpan<int> rotation);

	/// <summary>0x00814298: plays a sound (cdecl id, position, offset, flags).</summary>
	/// <param name="soundId">The sound id.</param>
	/// <param name="position">The position address.</param>
	/// <param name="offset">The offset argument.</param>
	/// <param name="flags">The flags argument.</param>
	/// <returns>The sound handle.</returns>
	uint PlaySound(int soundId, uint position, int offset, int flags);

	/// <summary>0x00814664: sets a parameter of a playing sound (cdecl).</summary>
	/// <param name="handle">The sound handle.</param>
	/// <param name="parameter">The parameter.</param>
	/// <param name="value">The value.</param>
	void SetSoundParameter(uint handle, int parameter, int value);

	/// <summary>0x005E45C0: whether a model part should be drawn.</summary>
	/// <param name="part">The part.</param>
	/// <returns>The original's non-zero <c>eax</c>.</returns>
	bool IsPartVisible(byte[] part);

	/// <summary>0x0082D7B0: pushes a copy of the current transformation matrix.</summary>
	void PushMatrix();

	/// <summary>0x0081A9B8: binds a texture list (cdecl).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D838: translates the current matrix by the vector at <c>ecx</c>.</summary>
	/// <param name="translation">The twelve-byte translation.</param>
	void Translate(ReadOnlySpan<byte> translation);

	/// <summary>0x0082D8BC: rotates the current matrix around the vertical axis (<c>ecx</c> 0, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateY(int angle);

	/// <summary>0x0082E9E4: rotates the current matrix around the X axis (<c>ecx</c> 0, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateX(int angle);

	/// <summary>0x00831758: draws a model (<c>ecx</c> = model).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DA80: pops the current transformation matrix.</summary>
	void PopMatrix();
}

/// <summary>
/// Globals and shared steps of the triggered map objects built on the shared object base <c>0x005E959C</c>.
/// </summary>
public static class TriggeredMapObjects
{
	/// <summary>The offset of the owner (the object's player/room context) pointer.</summary>
	public const int OwnerOffset = 0xF8;

	/// <summary>The offset of the model pointer.</summary>
	public const int ModelOffset = 0xFC;

	/// <summary>The offset of the object flags the constructors extend.</summary>
	public const int ObjectFlagsOffset = 0x1DC;

	/// <summary>The offset of the angle field inside the owner (16-bit turn units).</summary>
	public const int OwnerAngleOffset = 0x60;

	/// <summary>The rotation component the effect placements use, a quarter turn.</summary>
	public const int QuarterTurn = 0x4000;

	/// <summary>Gets or sets the map object root at <c>0x00ACA36C</c>: the parent the factories pass to the constructors and the root of spawned effects.</summary>
	public static uint ObjectRoot
	{
		get => MapObjectGlobals.ObjectManager;
		set => MapObjectGlobals.ObjectManager = value;
	}

	/// <summary>Gets or sets the render pass at <c>0x00A8D84C</c> that the translation steps test.</summary>
	public static int RenderPass
	{
		get => MapObjectGlobals.RenderPass;
		set => MapObjectGlobals.RenderPass = value;
	}

	internal static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	internal static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);

	/// <summary>
	/// The factory shape: returns 0 for a null <paramref name="spawnRecord"/>; otherwise allocates <paramref name="size"/>
	/// bytes (0x005CABA4) and, when that succeeds, runs <paramref name="construct"/> on it with <see cref="ObjectRoot"/>.
	/// </summary>
	/// <param name="size">The object size.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	/// <param name="construct">The class constructor (instance, parent, spawn record, host).</param>
	/// <returns>The new object's address, or 0.</returns>
	public static uint Create(int size, uint spawnRecord, ITriggeredMapObjectHost host, Action<byte[], uint, uint, ITriggeredMapObjectHost> construct)
	{
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(construct);
		if (spawnRecord == 0)
		{
			return 0;
		}
		uint address = host.Allocate(size);
		if (address != 0)
		{
			construct(host.Resolve(address), ObjectRoot, spawnRecord, host);
		}
		return address;
	}

	/// <summary>The destructor shape: restores <paramref name="vtable"/> and runs the base destructor (0x005E61C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void Destroy(byte[] instance, uint vtable, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 0, vtable);
		host.DestroyBase(instance);
	}

	/// <summary>The deleting destructor shape: <see cref="Destroy"/>, then frees the object (0x005C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void DeletingDestroy(byte[] instance, uint flags, uint vtable, ITriggeredMapObjectHost host)
	{
		Destroy(instance, vtable, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The effect placement the rise-and-fall and effect-switch objects build on the stack: the offset is
	/// (sin, 1.0, cos) of the owner's angle plus <paramref name="delta"/> (0x0082DCBC/0x0082DDD8, rounded to single precision)
	/// and the rotation is (0x4000, owner angle, 0).
	/// </summary>
	/// <param name="memory">Memory that holds the owner.</param>
	/// <param name="owner">The owner address.</param>
	/// <param name="delta">The angle added to the owner's angle.</param>
	/// <param name="offset">Receives the three floats.</param>
	/// <param name="rotation">Receives the three ints.</param>
	public static void PlaceEffect(INativeMemory memory, uint owner, int delta, Span<float> offset, Span<int> rotation)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int ownerAngle = unchecked((int)memory.ReadUInt32(owner + OwnerAngleOffset));
		int angle = unchecked(ownerAngle + delta);
		offset[0] = (float)FixedPointTrigonometry.Sine(angle);
		offset[1] = 1.0f;
		offset[2] = (float)FixedPointTrigonometry.Cosine(angle);
		rotation[0] = QuarterTurn;
		rotation[1] = ownerAngle;
		rotation[2] = 0;
	}

	/// <summary>Translates the current matrix by the vector at <paramref name="offset"/> when <see cref="RenderPass"/> is <paramref name="pass"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="offset">The vector offset.</param>
	/// <param name="pass">The render pass that applies it.</param>
	/// <param name="host">The callees.</param>
	public static void TranslateInPass(byte[] instance, int offset, int pass, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (RenderPass == pass)
		{
			host.Translate(instance.AsSpan(offset, 12));
		}
	}
}

/// <summary>
/// The 0x280-byte map object whose vtable is <c>0xB1CFE0</c> (constructed by 0x00601A20 on top of the shared object base
/// 0x005E959C, created by 0x0060198C). When switched on (0x006018AC) it rises: +0x248, the Y component of the translation
/// vector at +0x244 that render pass 2 applies (0x00601974), climbs by 0.3 per update to 0.9, spawns two effects at the part
/// positions +0x268/+0x274 and falls back to zero (0x00601714).
/// </summary>
public static class RiseAndFallObject
{
	/// <summary>The vtable written at +0 by the constructor and destructor.</summary>
	public const uint Vtable = 0x00B1CFE0;

	/// <summary>The object size the factory allocates.</summary>
	public const int Size = 0x280;

	/// <summary>The offset of the motion state (0 idle, 1 falling, 2 rising, 3 at the top).</summary>
	public const int StateOffset = 0x240;

	/// <summary>The offset of the translation vector applied in render pass 2.</summary>
	public const int TranslationOffset = 0x244;

	/// <summary>The offset of the height (the translation's Y component, float).</summary>
	public const int HeightOffset = 0x248;

	/// <summary>The offset of the first action record (part 3 position).</summary>
	public const int FirstActionOffset = 0x250;

	/// <summary>The offset of the second action record (part 3 position).</summary>
	public const int SecondActionOffset = 0x25C;

	/// <summary>The offset of the first effect source (part 1 position).</summary>
	public const int FirstEffectOffset = 0x268;

	/// <summary>The offset of the second effect source (part 1 position).</summary>
	public const int SecondEffectOffset = 0x274;

	/// <summary>The raw bits of the height step at <c>0x0092E1C8</c> (0.29999998f).</summary>
	public const int StepBits = 0x3E999999;

	/// <summary>The raw bits of the top height at <c>0x0092E1C4</c> (0.9f).</summary>
	public const int TopBits = 0x3F666666;

	/// <summary>The sprite id spawned at the action records when switched on.</summary>
	public const int SpriteId = 9;

	/// <summary>
	/// The 0x00601A20 constructor: runs the base constructor (0x005E959C) with <paramref name="parent"/> and
	/// <paramref name="spawnRecord"/>, stores <see cref="Vtable"/>, clears +0x238, the state and the translation, sets the byte
	/// at +0x1F4 to 3, ORs 0x203 into the object flags, stores 0x005CF288 at +0x234 and 20.0f at +0x208.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent object.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601A20)]
	public static void Construct(byte[] instance, uint parent, uint spawnRecord, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent, spawnRecord);
		TriggeredMapObjects.Write(instance, 0, Vtable);
		TriggeredMapObjects.Write(instance, 0x238, 0);
		instance[0x1F4] = 3;
		TriggeredMapObjects.Write(instance, TriggeredMapObjects.ObjectFlagsOffset, TriggeredMapObjects.Read(instance, TriggeredMapObjects.ObjectFlagsOffset) | 0x203);
		TriggeredMapObjects.Write(instance, StateOffset, 0);
		TriggeredMapObjects.Write(instance, 0x234, 0x005CF288);
		TriggeredMapObjects.Write(instance, 0x208, 0x41A00000);
		TriggeredMapObjects.Write(instance, 0x24C, 0);
		TriggeredMapObjects.Write(instance, 0x248, 0);
		TriggeredMapObjects.Write(instance, 0x244, 0);
	}

	/// <summary>The 0x0060198C factory: <see cref="TriggeredMapObjects.Create"/> with <see cref="Size"/> and <see cref="Construct"/>.</summary>
	/// <param name="spawnRecord">The spawn record address (0 returns 0).</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0060198C)]
	public static uint Create(uint spawnRecord, ITriggeredMapObjectHost host) => TriggeredMapObjects.Create(Size, spawnRecord, host, Construct);

	/// <summary>The 0x006016C4 destructor: restores <see cref="Vtable"/> and runs the base destructor (0x005E61C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006016C4)]
	public static void Destroy(byte[] instance, ITriggeredMapObjectHost host) => TriggeredMapObjects.Destroy(instance, Vtable, host);

	/// <summary>The 0x006016A0 deleting destructor: <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006016A0)]
	public static void DeletingDestroy(byte[] instance, uint flags, ITriggeredMapObjectHost host) =>
		TriggeredMapObjects.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The 0x00601714 update. State 2 adds the step to the height and moves to state 3 with the height set to 0.9 once the
	/// sum is not below 0.9 (a NaN sum is stored); state 1 subtracts the step and moves to state 0 with the height cleared
	/// once the result is not above zero; state 3 moves to state 1 and, while the owner is set, spawns the timed effects at
	/// +0x268 (owner angle - 0x4000) and +0x274 (owner angle + 0x4000). Other states do nothing.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory that holds the owner.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601714)]
	public static void Update(byte[] instance, INativeMemory memory, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int state = unchecked((int)TriggeredMapObjects.Read(instance, StateOffset));
		double step = BitConverter.Int32BitsToSingle(StepBits);
		double height = BitConverter.Int32BitsToSingle(unchecked((int)TriggeredMapObjects.Read(instance, HeightOffset)));
		if (state == 1)
		{
			double lowered = height - step;
			if (lowered > 0.0)
			{
				WriteHeight(instance, (float)lowered);
				return;
			}
			TriggeredMapObjects.Write(instance, StateOffset, 0);
			TriggeredMapObjects.Write(instance, HeightOffset, 0);
			return;
		}
		if (state == 2)
		{
			double raised = step + height;
			if (raised < BitConverter.Int32BitsToSingle(TopBits) || double.IsNaN(raised))
			{
				WriteHeight(instance, (float)raised);
				return;
			}
			TriggeredMapObjects.Write(instance, StateOffset, 3);
			TriggeredMapObjects.Write(instance, HeightOffset, TopBits);
			return;
		}
		if (state != 3)
		{
			return;
		}
		TriggeredMapObjects.Write(instance, StateOffset, 1);
		Span<float> offset = stackalloc float[3];
		Span<int> rotation = stackalloc int[3];
		uint owner = TriggeredMapObjects.Read(instance, TriggeredMapObjects.OwnerOffset);
		if (owner == 0)
		{
			return;
		}
		TriggeredMapObjects.PlaceEffect(memory, owner, -TriggeredMapObjects.QuarterTurn, offset, rotation);
		host.SpawnTimedEffect(TriggeredMapObjects.ObjectRoot, instance, instance.AsSpan(FirstEffectOffset, 12), offset, rotation);
		owner = TriggeredMapObjects.Read(instance, TriggeredMapObjects.OwnerOffset);
		if (owner == 0)
		{
			return;
		}
		TriggeredMapObjects.PlaceEffect(memory, owner, TriggeredMapObjects.QuarterTurn, offset, rotation);
		host.SpawnTimedEffect(TriggeredMapObjects.ObjectRoot, instance, instance.AsSpan(SecondEffectOffset, 12), offset, rotation);
	}

	/// <summary>
	/// The 0x006018AC switch-on handler: sets the state to 2 (rising), runs the action at +0x250 with (0, 0, 1) through the
	/// vtable's <c>+0xC8</c> slot, then the action at +0x25C with (0, 0, 0) when the first returned non-zero and (0, 0, 1)
	/// otherwise, and spawns sprite 9 (0x0050B510) at +0x250 and +0x25C.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006018AC)]
	public static void Activate(byte[] instance, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		TriggeredMapObjects.Write(instance, StateOffset, 2);
		int first = host.RunAction(instance, instance.AsSpan(FirstActionOffset, 12), 0, 0, 1);
		host.RunAction(instance, instance.AsSpan(SecondActionOffset, 12), 0, 0, first != 0 ? 0 : 1);
		host.SpawnSprite(instance.AsSpan(FirstActionOffset, 12), SpriteId);
		host.SpawnSprite(instance.AsSpan(SecondActionOffset, 12), SpriteId);
	}

	/// <summary>
	/// The 0x0060191C model step: updates the model (0x005E84A8), stores part 3's position at +0x250 and part 1's at +0x268
	/// (0x005E83C8), applies model flags 0x23 (0x005E6334), then stores part 3's position at +0x25C and part 1's at +0x274.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060191C)]
	public static void UpdatePartPositions(byte[] instance, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.UpdateModel(instance);
		host.GetPartPosition(instance, 3, instance.AsSpan(FirstActionOffset, 12));
		host.GetPartPosition(instance, 1, instance.AsSpan(FirstEffectOffset, 12));
		host.SetModelFlags(instance, 0x23);
		host.GetPartPosition(instance, 3, instance.AsSpan(SecondActionOffset, 12));
		host.GetPartPosition(instance, 1, instance.AsSpan(SecondEffectOffset, 12));
	}

	/// <summary>The 0x00601974 render step: translates by the vector at +0x244 (0x0082D838) when <see cref="TriggeredMapObjects.RenderPass"/> is 2.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601974)]
	public static void ApplyTranslation(byte[] instance, ITriggeredMapObjectHost host) =>
		TriggeredMapObjects.TranslateInPass(instance, TranslationOffset, 2, host);

	private static void WriteHeight(byte[] instance, float height) =>
		TriggeredMapObjects.Write(instance, HeightOffset, unchecked((uint)BitConverter.SingleToInt32Bits(height)));
}

/// <summary>
/// The 0x250-byte map object whose vtable is <c>0xB1D140</c> (constructed by 0x00601D20 on top of the shared object base
/// 0x005E959C, created by 0x00601C8C). Switched on (0x00601B2C) it marks +0x24C with 2 and spawns a type-3 effect and
/// sprite 9 at part 2's position; render pass 1 translates by its vector at +0x240 (0x00601C74).
/// </summary>
public static class EffectSwitchObject
{
	/// <summary>The vtable written at +0 by the constructor and destructor.</summary>
	public const uint Vtable = 0x00B1D140;

	/// <summary>The object size the factory allocates.</summary>
	public const int Size = 0x250;

	/// <summary>The offset of the translation vector applied in render pass 1.</summary>
	public const int TranslationOffset = 0x240;

	/// <summary>The offset of the state word the switch-on handler sets to 2.</summary>
	public const int StateOffset = 0x24C;

	/// <summary>
	/// The 0x00601D20 constructor: runs the base constructor (0x005E959C) with <paramref name="parent"/> and
	/// <paramref name="spawnRecord"/>, stores <see cref="Vtable"/>, clears +0x238, +0x240..+0x24C, stores 0x005CF288 at
	/// +0x234 and 20.0f at +0x208.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent object.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601D20)]
	public static void Construct(byte[] instance, uint parent, uint spawnRecord, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent, spawnRecord);
		TriggeredMapObjects.Write(instance, 0, Vtable);
		TriggeredMapObjects.Write(instance, 0x238, 0);
		TriggeredMapObjects.Write(instance, StateOffset, 0);
		TriggeredMapObjects.Write(instance, 0x234, 0x005CF288);
		TriggeredMapObjects.Write(instance, 0x208, 0x41A00000);
		TriggeredMapObjects.Write(instance, 0x248, 0);
		TriggeredMapObjects.Write(instance, 0x244, 0);
		TriggeredMapObjects.Write(instance, 0x240, 0);
	}

	/// <summary>The 0x00601C8C factory: <see cref="TriggeredMapObjects.Create"/> with <see cref="Size"/> and <see cref="Construct"/>.</summary>
	/// <param name="spawnRecord">The spawn record address (0 returns 0).</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00601C8C)]
	public static uint Create(uint spawnRecord, ITriggeredMapObjectHost host) => TriggeredMapObjects.Create(Size, spawnRecord, host, Construct);

	/// <summary>The 0x00601ADC destructor: restores <see cref="Vtable"/> and runs the base destructor (0x005E61C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601ADC)]
	public static void Destroy(byte[] instance, ITriggeredMapObjectHost host) => TriggeredMapObjects.Destroy(instance, Vtable, host);

	/// <summary>The 0x00601AB8 deleting destructor: <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601AB8)]
	public static void DeletingDestroy(byte[] instance, uint flags, ITriggeredMapObjectHost host) =>
		TriggeredMapObjects.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The 0x00601B2C switch-on handler: sets +0x24C to 2, spawns a type-3 effect (0x005FEC70) placed at the owner's angle
	/// minus 0x4000 (the owner at +0xF8 is not null-checked), then reads part 2's position into a local (0x005E83C8) and
	/// spawns sprite 9 there (0x0050B510).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory that holds the owner.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601B2C)]
	public static void Activate(byte[] instance, INativeMemory memory, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		TriggeredMapObjects.Write(instance, StateOffset, 2);
		Span<float> offset = stackalloc float[3];
		Span<int> rotation = stackalloc int[3];
		TriggeredMapObjects.PlaceEffect(memory, TriggeredMapObjects.Read(instance, TriggeredMapObjects.OwnerOffset), -TriggeredMapObjects.QuarterTurn, offset, rotation);
		host.SpawnTypedEffect(TriggeredMapObjects.ObjectRoot, instance, 3, offset, rotation);
		Span<byte> position = stackalloc byte[12];
		host.GetPartPosition(instance, 2, position);
		host.SpawnSprite(position, RiseAndFallObject.SpriteId);
	}

	/// <summary>The 0x00601C74 render step: translates by the vector at +0x240 (0x0082D838) when <see cref="TriggeredMapObjects.RenderPass"/> is 1.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601C74)]
	public static void ApplyTranslation(byte[] instance, ITriggeredMapObjectHost host) =>
		TriggeredMapObjects.TranslateInPass(instance, TranslationOffset, 1, host);
}
