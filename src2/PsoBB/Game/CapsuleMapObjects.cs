using PsoBB.Core;
using PsoBB.Enemy;
using PsoBB.Net;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the cakeya (<c>0x00B25410</c>), capsule01 (<c>0x00B254E0</c>), labo infocapsule
/// (<c>0x00B255C0</c>) and cap_moto (<c>0x00B256A0</c>) map objects: construction, destruction, the in-view check,
/// the transformation matrix stack, the model draw routines and the cap_moto motion object's virtual calls.
/// </summary>
public interface ICapsuleMapObjectHost
{
	/// <summary>Frees an object's memory (<c>0x005C2F74</c>, cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void Free(uint instance);

	/// <summary>Releases the object's colliders (<c>0x007B9C8C</c>, thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>Removes the object from the field entity registry (<c>0x007B4E84</c>, cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>Runs the map object base destructor <c>0x006131F4</c> (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyObjectBase(uint instance);

	/// <summary>Runs the capsule object base destructor <c>0x00628D94</c> (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyCapsuleBase(uint instance);

	/// <summary>Runs the capsule object base constructor <c>0x00628EF4</c> (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The constructor's first argument.</param>
	void ConstructCapsuleBase(uint instance, uint argument);

	/// <summary>Applies the object's set data (vtable slot 5, <c>0x007BA33C</c>, thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The constructor's second argument.</param>
	void ApplySetData(uint instance, uint argument);

	/// <summary>Initializes the object's collider set from a template table (<c>0x007B9A88</c>, thiscall, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The native address of the collider table.</param>
	/// <param name="count">The second argument (always <c>1</c> here).</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>Sets the object's display mode (<c>0x007B52C4</c>, thiscall, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument (always <c>0</c> here).</param>
	/// <param name="second">The second argument (always <c>0x1288</c> here).</param>
	void SetDisplay(uint instance, int first, int second);

	/// <summary>Transforms the object's colliders into world space (<c>0x007B999C</c>, cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void TransformColliders(uint instance);

	/// <summary>Registers the object in the field entity registry (<c>0x007B4F54</c>, thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>Runs the capsule object construction tail <c>0x00628DE4</c> (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void FinishCapsuleConstruction(uint instance);

	/// <summary>Returns the multiplayer session kind (<c>0x0078B1C4</c>).</summary>
	/// <returns><c>1</c> local, <c>2</c> battle, or <c>0</c> normal.</returns>
	int GetMultiplayerSessionKind();

	/// <summary>Returns the model of a loader entry (<c>0x005B8610</c>, thiscall on the loader).</summary>
	/// <param name="loader">The loader (may be <c>0</c>).</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetLoaderModel(uint loader, int index);

	/// <summary>Returns the texture list of a loader entry (<c>0x005B8624</c>, thiscall on the loader).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetLoaderTextures(uint loader, int index);

	/// <summary>Prepares a freshly loaded model archive's parts once (<c>0x005B90D0</c>, thiscall).</summary>
	/// <param name="loader">The model archive.</param>
	void PrepareLoader(uint loader);

	/// <summary>Finds a node of a model and returns the address of its flags (<c>0x0078E9B0</c>, cdecl).</summary>
	/// <param name="model">The model.</param>
	/// <param name="index">The node index.</param>
	/// <returns>The node flags address, or <c>0</c>.</returns>
	uint FindModelNode(uint model, int index);

	/// <summary>Pushes a copy of the current transformation matrix (<c>0x0082D7B0</c>).</summary>
	void PushMatrix();

	/// <summary>Translates the current matrix by the vector at <paramref name="vector"/> (<c>0x0082D838</c>, vector in <c>ecx</c>).</summary>
	/// <param name="vector">The native address of the vector.</param>
	void Translate(uint vector);

	/// <summary>Rotates a matrix around the vertical axis (<c>0x0082D8BC</c>, matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (always <c>0</c>, the stack head, here).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>Makes a texture list current (<c>0x00829CC8</c>, list in <c>ecx</c>).</summary>
	/// <param name="list">The texture list.</param>
	void BindTextures(uint list);

	/// <summary>Draws a model (<c>0x008321D8</c>, cdecl).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>Turns render state <c>0x1C</c> off (<c>0x0082DBAC</c>).</summary>
	void DisableFog();

	/// <summary>Turns render state <c>0x1C</c> back on unless it is locked (<c>0x0082DAB0</c>).</summary>
	void RestoreFog();

	/// <summary>Pops the current transformation matrix (<c>0x0082DA80</c>).</summary>
	void PopMatrix();

	/// <summary>Scales a matrix by three float factors (<c>0x0082FA0C</c>, matrix in <c>ecx</c>, stdcall factors).</summary>
	/// <param name="matrix">The matrix (always <c>0</c> here).</param>
	/// <param name="x">The first factor's bits.</param>
	/// <param name="y">The second factor's bits.</param>
	/// <param name="z">The third factor's bits.</param>
	void Scale(uint matrix, uint x, uint y, uint z);

	/// <summary>Translates a matrix by three float components (<c>0x00830B74</c>, matrix in <c>ecx</c>).</summary>
	/// <param name="matrix">The matrix (always <c>0</c> here).</param>
	/// <param name="x">The X component's bits.</param>
	/// <param name="y">The Y component's bits.</param>
	/// <param name="z">The Z component's bits.</param>
	void TranslateComponents(uint matrix, uint x, uint y, uint z);

	/// <summary>Starts a map mesh draw (<c>0x00835068</c>).</summary>
	void BeginMeshDraw();

	/// <summary>Ends a map mesh draw (<c>0x00835078</c>).</summary>
	void EndMeshDraw();

	/// <summary>Draws a map mesh (<c>0x00835120</c>, mesh in <c>ecx</c>).</summary>
	/// <param name="mesh">The mesh.</param>
	void DrawMesh(uint mesh);

	/// <summary>Draws a map mesh node (<c>0x00835090</c>, node in <c>ecx</c>).</summary>
	/// <param name="node">The node.</param>
	void DrawMeshNode(uint node);

	/// <summary>Draws a chunk model (<c>0x00831758</c>, model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawChunkModel(uint model);

	/// <summary>Starts a motion draw (<c>0x00835F78</c>).</summary>
	void BeginMotion();

	/// <summary>Ends a motion draw (<c>0x0083603C</c>).</summary>
	void EndMotion();

	/// <summary>Returns the next C runtime random number (<c>0x008587A5</c>).</summary>
	/// <returns>The random number.</returns>
	int Random();

	/// <summary>The object's in-view check (vtable slot 9, <c>+0x24</c>; thiscall with the two range dwords).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The dword at +0xC0.</param>
	/// <param name="second">The dword at +0xC4.</param>
	/// <returns>Nonzero (the capsule classes require exactly <c>1</c>) when the object should be drawn.</returns>
	int IsInView(uint instance, uint first, uint second);

	/// <summary>Calls slot 2 (<c>+0x8</c>) of the motion object's vtable (thiscall, two arguments).</summary>
	/// <param name="motion">The motion object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void MotionSlot2(uint motion, int first, int second);

	/// <summary>Calls slot 3 (<c>+0xC</c>) of the motion object's vtable (thiscall, one argument).</summary>
	/// <param name="motion">The motion object.</param>
	/// <param name="argument">The argument.</param>
	void MotionSlot3(uint motion, int argument);

	/// <summary>Calls slot 4 (<c>+0x10</c>) of the motion object's vtable (thiscall).</summary>
	/// <param name="motion">The motion object.</param>
	void MotionSlot4(uint motion);
}

/// <summary>Code shared by the capsule-family map objects in <c>0x00614D4C</c>..<c>0x00615A2C</c>.</summary>
public static class CapsuleMapObjectCommon
{
	/// <summary>The offset of the angle the second draw part is rotated by (stepped by <see cref="InfoCapsuleObject.AdvanceAngle"/>).</summary>
	public const int AngleOffset = 0xE4;

	/// <summary>The offset of the first in-view range dword (<c>500.0f</c>).</summary>
	public const int RangeAOffset = 0xC0;

	/// <summary>The offset of the second in-view range dword.</summary>
	public const int RangeBOffset = 0xC4;

	/// <summary>The offset where the capsule draw steps store the in-view result.</summary>
	public const int ViewResultOffset = 0xE0;

	/// <summary>The offset of the mode dword (<c>1</c> selects the open/visible variant).</summary>
	public const int ModeOffset = 0xCC;

	/// <summary>The offset of the model record (+0x34) the draw steps walk.</summary>
	public const int RecordOffset = 0x34;

	/// <summary>The offset of the texture list (+0x24).</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the object's position vector.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the object's yaw.</summary>
	public const int YawOffset = 0x60;

	/// <summary>The offset of the flags word whose bit 0 the constructors set in a local multiplayer session.</summary>
	public const int FlagsWordOffset = 8;

	/// <summary>The bits of <c>500.0f</c>, stored at +0xC0 by the constructors.</summary>
	public const uint RangeA = 0x43FA0000;

	/// <summary>
	/// The deleting-destructor shape: runs <paramref name="destroy"/>, then frees the object (<c>0x005C2F74</c>) when bit 0
	/// of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroy">The class's destructor.</param>
	/// <param name="host">The engine services.</param>
	public static void DeletingDestroy(uint instance, uint flags, Action<uint> destroy, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(destroy);
		ArgumentNullException.ThrowIfNull(host);
		destroy(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The destructor shared by <c>0x00614D70</c> and <c>0x00615948</c>: stores <paramref name="vtable"/>, releases the
	/// colliders (<c>0x007B9C8C</c>), unregisters the entity (<c>0x007B4E84</c>) and runs the base destructor <c>0x006131F4</c>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="vtable">The vtable written at +0.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	public static void DestroyPlain(uint instance, uint vtable, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.ReleaseColliders(instance);
		host.UnregisterEntity(instance);
		host.DestroyObjectBase(instance);
	}

	/// <summary>
	/// The destructor shared by <c>0x006151F0</c> and <c>0x00615564</c>: stores <paramref name="vtable"/>, unregisters the
	/// entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs the base destructor <c>0x00628D94</c>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="vtable">The vtable written at +0.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	public static void DestroyCapsule(uint instance, uint vtable, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyCapsuleBase(instance);
	}

	/// <summary>
	/// The constructor tail shared by <c>0x006153A8</c> and <c>0x0061575C</c>: initializes the colliders from
	/// <paramref name="colliderTable"/> (<c>0x007B9A88</c> with count 1), sets the display (<c>0x007B52C4</c> with
	/// <c>0, 0x1288</c>), transforms the colliders (<c>0x007B999C</c>), registers the entity (<c>0x007B4F54</c>), runs
	/// <c>0x00628DE4</c>, stores <see cref="RangeA"/> at +0xC0, <paramref name="rangeB"/> at +0xC4 and zero at +0xE4,
	/// and, when the flag at <c>0x009F9860</c> is 1 and the session kind (<c>0x0078B1C4</c>) is 1, sets bit 0 of the word at +8.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="colliderTable">The collider template table.</param>
	/// <param name="rangeB">The bits stored at +0xC4.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address (the original's <c>eax</c>).</returns>
	public static uint FinishConstruction(uint instance, uint colliderTable, uint rangeB, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.InitializeColliders(instance, colliderTable, 1);
		host.SetDisplay(instance, 0, 0x1288);
		host.TransformColliders(instance);
		host.RegisterEntity(instance);
		host.FinishCapsuleConstruction(instance);
		memory.WriteUInt32(unchecked(instance + RangeAOffset), RangeA);
		memory.WriteUInt32(unchecked(instance + RangeBOffset), rangeB);
		memory.WriteUInt32(unchecked(instance + AngleOffset), 0);
		if (GamePacketHandlers.LobbyMenuUseDeclaredCount == 1 && host.GetMultiplayerSessionKind() == 1)
		{
			uint address = unchecked(instance + FlagsWordOffset);
			memory.WriteUInt16(address, (ushort)(memory.ReadUInt16(address) | 1));
		}
		return instance;
	}

	/// <summary>Reads the float at <paramref name="address"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="address">The address.</param>
	/// <returns>The float.</returns>
	public static float ReadSingle(INativeMemory memory, uint address)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return BitConverter.Int32BitsToSingle(unchecked((int)memory.ReadUInt32(address)));
	}

	/// <summary>Writes <paramref name="value"/> as a float at <paramref name="address"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="address">The address.</param>
	/// <param name="value">The float.</param>
	public static void WriteSingle(INativeMemory memory, uint address, float value)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(address, unchecked((uint)BitConverter.SingleToInt32Bits(value)));
	}
}

/// <summary>
/// The cakeya map object (vtable <c>0x00B25410</c>, constructed by <c>0x00614FB4</c> on the <c>0x006132E4</c> base) whose
/// unit loads <c>bm_fs_obj_cakeya.bml</c> (descriptor <c>0x009C4970</c>) into <c>0x00A8EA98</c>. Eight child nodes of its
/// model blink: each has a state byte at +0xEC and a float at +0xCC stepped by <see cref="BlinkStep"/>.
/// </summary>
public static class CakeyaObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B25410;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C4970;

	/// <summary>The offset of the first of the eight blink floats.</summary>
	public const int BlinkValueOffset = 0xCC;

	/// <summary>The offset of the first of the eight blink state bytes.</summary>
	public const int BlinkStateOffset = 0xEC;

	/// <summary>The number of blink slots.</summary>
	public const int BlinkCount = 8;

	/// <summary>The per-frame step (the float at <c>0x00930270</c>).</summary>
	public const float BlinkStep = 0.05f;

	/// <summary>The divisor turning a <c>rand()</c> result into a chance (the float at <c>0x00930258</c>).</summary>
	public const double RandomScale = 32768.0;

	/// <summary>Gets or sets the unit's loaded model at <c>0x00A8EA98</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8EA98)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00614D4C</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00614D4C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>
	/// The <c>0x00614D70</c> destructor: stores <see cref="Vtable"/>, releases the colliders, unregisters the entity and
	/// runs the base destructor <c>0x006131F4</c> (<see cref="CapsuleMapObjectCommon.DestroyPlain"/>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00614D70)]
	public static void Destroy(uint instance, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DestroyPlain(instance, Vtable, memory, host);

	/// <summary>
	/// The <c>0x00614DD8</c> draw step (vtable slot 2). When the in-view check (slot 9) passes it pushes the matrix,
	/// translates to the position (+0x38), rotates by the yaw (+0x60), binds the textures (+0x24), translates by the model
	/// record's vector (+8) and draws its model (+4); then, with render state 0x1C off, walks the record's eight child
	/// nodes (first at +0x2C, next at +0x30) and draws each node whose blink float is below zero (or NaN) scaled by
	/// <c>(1 - value, 1 - value, 0)</c> under its own pushed matrix, and finally restores the state and pops the matrix.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00614DD8)]
	public static void Draw(uint instance, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint ReadAt(int offset) => memory.ReadUInt32(unchecked(instance + (uint)offset));
		if (host.IsInView(instance, ReadAt(CapsuleMapObjectCommon.RangeAOffset), ReadAt(CapsuleMapObjectCommon.RangeBOffset)) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.Translate(unchecked(instance + CapsuleMapObjectCommon.PositionOffset));
		host.RotateY(0, ReadAt(CapsuleMapObjectCommon.YawOffset));
		host.BindTextures(ReadAt(CapsuleMapObjectCommon.TexturesOffset));
		uint record = ReadAt(CapsuleMapObjectCommon.RecordOffset);
		host.Translate(unchecked(record + 8));
		host.DrawModel(memory.ReadUInt32(unchecked(record + 4)));
		uint node = memory.ReadUInt32(unchecked(record + 0x2C));
		host.DisableFog();
		for (int i = 0; i < BlinkCount; i++)
		{
			float value = CapsuleMapObjectCommon.ReadSingle(memory, unchecked(instance + (uint)(BlinkValueOffset + 4 * i)));
			if (!(value >= 0f))
			{
				host.PushMatrix();
				host.Translate(unchecked(node + 8));
				uint scale = unchecked((uint)BitConverter.SingleToInt32Bits(1f - value));
				host.Scale(0, scale, scale, 0);
				host.DrawModel(memory.ReadUInt32(unchecked(node + 4)));
				host.PopMatrix();
			}
			node = memory.ReadUInt32(unchecked(node + 0x30));
		}
		host.RestoreFog();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00614EAC</c> update step (vtable slot 1): steps each of the eight blink slots. State 1 counts the float
	/// down by <see cref="BlinkStep"/> until it would reach -1 or less, then sets state 2 and the float to -1. State 2
	/// counts it up by the step (stored) and returns to state 0 once the unrounded sum is above zero. Any other state
	/// counts it up by the step and rolls <c>rand()</c> (<c>0x008587A5</c>): when <c>rand()/32768</c> is below the
	/// stored float (or the compare is unordered) it sets state 1 and the float to zero.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services (only <see cref="ICapsuleMapObjectHost.Random"/> is used).</param>
	[Original(0x00614EAC)]
	public static void Update(uint instance, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (int i = 0; i < BlinkCount; i++)
		{
			uint stateAddress = unchecked(instance + (uint)(BlinkStateOffset + i));
			uint valueAddress = unchecked(instance + (uint)(BlinkValueOffset + 4 * i));
			byte state = memory.ReadByte(stateAddress);
			float value = CapsuleMapObjectCommon.ReadSingle(memory, valueAddress);
			if (state == 1)
			{
				// The x87 compares the unrounded difference; double holds it exactly near the -1 boundary.
				if ((double)value - BlinkStep > -1.0)
				{
					CapsuleMapObjectCommon.WriteSingle(memory, valueAddress, value - BlinkStep);
				}
				else
				{
					memory.WriteByte(stateAddress, 2);
					memory.WriteUInt32(valueAddress, 0xBF800000);
				}
			}
			else if (state == 2)
			{
				bool above = (double)value + BlinkStep > 0.0;
				CapsuleMapObjectCommon.WriteSingle(memory, valueAddress, value + BlinkStep);
				if (above)
				{
					memory.WriteByte(stateAddress, 0);
				}
			}
			else
			{
				CapsuleMapObjectCommon.WriteSingle(memory, valueAddress, value + BlinkStep);
				double chance = host.Random() / RandomScale;
				float stored = CapsuleMapObjectCommon.ReadSingle(memory, valueAddress);
				if (!(chance >= stored))
				{
					memory.WriteByte(stateAddress, 1);
					memory.WriteUInt32(valueAddress, 0);
				}
			}
		}
	}

	/// <summary>
	/// The <c>0x00614F94</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x00614F94)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint model = Model;
		if (model == 0)
		{
			return;
		}
		host.DestroyModel(model, 1);
		Model = 0;
	}

	/// <summary>
	/// The <c>0x00615148</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00615148)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}
}

/// <summary>
/// The capsule01 map object (vtable <c>0x00B254E0</c>, on the <c>0x00628EF4</c> capsule base) whose unit loads
/// <c>bm_fe_obj_o_capsule01.bml</c> (descriptor <c>0x009C49B8</c>) into <c>0x00A8EAA4</c>. Its draw adds a rotating
/// second part while its mode (+0xCC) is 1.
/// </summary>
public static class CapsuleObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B254E0;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8EAA8</c>).</summary>
	public const uint TypeWordGlobal = 0x009C49C8;

	/// <summary>The collider template table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C49CC;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C49B8;

	/// <summary>The bits of <c>10.0f</c>, stored at +0xC4.</summary>
	public const uint RangeB = 0x41200000;

	/// <summary>Gets or sets the unit's loaded model at <c>0x00A8EAA4</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8EAA4)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x006151CC</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006151CC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>
	/// The <c>0x006151F0</c> destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and
	/// runs the capsule base destructor <c>0x00628D94</c> (<see cref="CapsuleMapObjectCommon.DestroyCapsule"/>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006151F0)]
	public static void Destroy(uint instance, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DestroyCapsule(instance, Vtable, memory, host);

	/// <summary>
	/// The <c>0x00615258</c> draw step (vtable slot 2): stores the in-view result (slot 9) at +0xE0 and draws only when it
	/// is 1. It pushes the matrix, translates to the position (+0x38), rotates by the yaw (+0x60), binds the textures
	/// (+0x24), translates by the model record's three floats (+8..+0x10, <c>0x00830B74</c>) and draws its model (+4).
	/// While the mode (+0xCC) is 1 it then, with render state 0x1C off, draws the record's child (+0x2C) under a pushed
	/// matrix translated by the child's floats and rotated by the angle at +0xE4. It finally pops the matrix.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00615258)]
	public static void Draw(uint instance, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint ReadAt(uint address) => memory.ReadUInt32(address);
		int view = host.IsInView(instance, ReadAt(unchecked(instance + CapsuleMapObjectCommon.RangeAOffset)),
			ReadAt(unchecked(instance + CapsuleMapObjectCommon.RangeBOffset)));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.ViewResultOffset), unchecked((uint)view));
		if (view != 1)
		{
			return;
		}
		host.PushMatrix();
		host.Translate(unchecked(instance + CapsuleMapObjectCommon.PositionOffset));
		host.RotateY(0, ReadAt(unchecked(instance + CapsuleMapObjectCommon.YawOffset)));
		host.BindTextures(ReadAt(unchecked(instance + CapsuleMapObjectCommon.TexturesOffset)));
		uint record = ReadAt(unchecked(instance + CapsuleMapObjectCommon.RecordOffset));
		host.TranslateComponents(0, ReadAt(unchecked(record + 8)), ReadAt(unchecked(record + 0xC)), ReadAt(unchecked(record + 0x10)));
		host.DrawModel(ReadAt(unchecked(record + 4)));
		if (ReadAt(unchecked(instance + CapsuleMapObjectCommon.ModeOffset)) == 1)
		{
			host.DisableFog();
			uint child = ReadAt(unchecked(record + 0x2C));
			host.PushMatrix();
			host.TranslateComponents(0, ReadAt(unchecked(child + 8)), ReadAt(unchecked(child + 0xC)), ReadAt(unchecked(child + 0x10)));
			host.RotateY(0, ReadAt(unchecked(instance + CapsuleMapObjectCommon.AngleOffset)));
			host.DrawModel(ReadAt(unchecked(child + 4)));
			host.PopMatrix();
			host.RestoreFog();
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0061530C</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x0061530C)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint model = Model;
		if (model == 0)
		{
			return;
		}
		host.DestroyModel(model, 1);
		Model = 0;
	}

	/// <summary>
	/// The <c>0x006153A8</c> constructor (thiscall, two arguments): runs the capsule base constructor <c>0x00628EF4</c>
	/// with <paramref name="baseArg"/>, stores <see cref="Vtable"/> and the dword at <see cref="TypeWordGlobal"/> at +4,
	/// applies the set data (slot 5, <c>0x007BA33C</c>) with <paramref name="setArg"/>, loads +0x34 and +0x24 from the
	/// parts record of <see cref="Model"/> (+0x42C, words +8 and +0xC) and finishes with
	/// <see cref="CapsuleMapObjectCommon.FinishConstruction"/> (<see cref="ColliderTable"/>, <see cref="RangeB"/>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor).</param>
	/// <param name="setArg">The second argument (passed to the set data slot).</param>
	/// <param name="memory">The native memory (object, type word, model and parts record).</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x006153A8)]
	public static uint Construct(uint instance, uint baseArg, uint setArg, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructCapsuleBase(instance, baseArg);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeWordGlobal));
		host.ApplySetData(instance, setArg);
		uint model = Model;
		uint parts = memory.ReadUInt32(unchecked(model + NpcBodyCommon.ModelPartsOffset));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.RecordOffset), memory.ReadUInt32(unchecked(parts + 8)));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.TexturesOffset), memory.ReadUInt32(unchecked(parts + 0xC)));
		return CapsuleMapObjectCommon.FinishConstruction(instance, ColliderTable, RangeB, memory, host);
	}

	/// <summary>
	/// The <c>0x006154BC</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x006154BC)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}
}

/// <summary>
/// The labo infocapsule map object (vtable <c>0x00B255C0</c>, on the <c>0x00628EF4</c> capsule base) whose unit loads
/// <c>bm_obj_labo_infocapsule.bml</c> (descriptor <c>0x009C4A00</c>) into <c>0x00A8EAB4</c> and keeps the flags of the
/// model's node 3 at <c>0x00A8EAB0</c>; the draw shows that node only while the mode (+0xCC) is 1.
/// </summary>
public static class InfoCapsuleObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B255C0;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8EAB8</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4A10;

	/// <summary>The collider template table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C4A14;

	/// <summary>The BML descriptor the loader factory loads.</summary>
	public const uint ModelDescriptor = 0x009C4A00;

	/// <summary>The bits of <c>50.0f</c>, stored at +0xC4.</summary>
	public const uint RangeB = 0x42480000;

	/// <summary>The node flag bit the draw sets to hide node 3 (cleared while the mode is 1).</summary>
	public const uint HiddenBit = 8;

	/// <summary>The amount <see cref="AdvanceAngle"/> adds to the angle at +0xE4.</summary>
	public const uint AngleStep = 0x222;

	/// <summary>Gets or sets the unit's loaded model archive at <c>0x00A8EAB4</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8EAB4)]
	public static uint Loader { get; set; }

	/// <summary>Gets or sets the native address of the flags of the archive model's node 3 at <c>0x00A8EAB0</c> (<c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8EAB0)]
	public static uint HiddenNodeFlags { get; set; }

	/// <summary>
	/// The <c>0x00615540</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00615540)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>
	/// The <c>0x00615564</c> destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and
	/// runs the capsule base destructor <c>0x00628D94</c> (<see cref="CapsuleMapObjectCommon.DestroyCapsule"/>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00615564)]
	public static void Destroy(uint instance, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DestroyCapsule(instance, Vtable, memory, host);

	/// <summary>
	/// The <c>0x006155CC</c> draw step (vtable slot 2): stores the in-view result (slot 9) at +0xE0 and draws only when it
	/// is 1. It binds the textures (+0x24), clears <see cref="HiddenBit"/> in <see cref="HiddenNodeFlags"/> while the mode
	/// (+0xCC) is 1 and sets it otherwise (when the pointer is set), then inside a map mesh draw (<c>0x00835068</c> ..
	/// <c>0x00835078</c>) draws the record's mesh (+4) at the position, yaw and record vector, its child's mesh rotated by
	/// the angle at +0xE4 under a second pushed matrix, and, with render state 0x1C off, the grandchild node translated by
	/// its vector (<c>0x00835090</c>); then it restores the state and pops both matrices.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006155CC)]
	public static void Draw(uint instance, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint ReadAt(uint address) => memory.ReadUInt32(address);
		int view = host.IsInView(instance, ReadAt(unchecked(instance + CapsuleMapObjectCommon.RangeAOffset)),
			ReadAt(unchecked(instance + CapsuleMapObjectCommon.RangeBOffset)));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.ViewResultOffset), unchecked((uint)view));
		if (view != 1)
		{
			return;
		}
		host.BindTextures(ReadAt(unchecked(instance + CapsuleMapObjectCommon.TexturesOffset)));
		uint flags = HiddenNodeFlags;
		if (flags != 0)
		{
			uint current = ReadAt(flags);
			memory.WriteUInt32(flags, ReadAt(unchecked(instance + CapsuleMapObjectCommon.ModeOffset)) == 1 ? current & ~HiddenBit : current | HiddenBit);
		}
		uint record = ReadAt(unchecked(instance + CapsuleMapObjectCommon.RecordOffset));
		host.BeginMeshDraw();
		host.PushMatrix();
		host.Translate(unchecked(instance + CapsuleMapObjectCommon.PositionOffset));
		host.RotateY(0, ReadAt(unchecked(instance + CapsuleMapObjectCommon.YawOffset)));
		host.Translate(unchecked(record + 8));
		host.DrawMesh(ReadAt(unchecked(record + 4)));
		uint child = ReadAt(unchecked(record + 0x2C));
		host.PushMatrix();
		host.Translate(unchecked(child + 8));
		host.RotateY(0, ReadAt(unchecked(instance + CapsuleMapObjectCommon.AngleOffset)));
		host.DrawMesh(ReadAt(unchecked(child + 4)));
		uint node = ReadAt(unchecked(child + 0x2C));
		host.DisableFog();
		host.Translate(unchecked(node + 8));
		host.DrawMeshNode(node);
		host.RestoreFog();
		host.PopMatrix();
		host.PopMatrix();
		host.EndMeshDraw();
	}

	/// <summary>
	/// The <c>0x006156AC</c> angle step (vtable slot 13 of both <c>0x00B254E0</c> and <c>0x00B255C0</c>): adds
	/// <see cref="AngleStep"/> to the angle dword at +0xE4 (wrapping).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006156AC)]
	public static void AdvanceAngle(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint address = unchecked(instance + CapsuleMapObjectCommon.AngleOffset);
		memory.WriteUInt32(address, unchecked(memory.ReadUInt32(address) + AngleStep));
	}

	/// <summary>
	/// The <c>0x006156C0</c> loader release: when <see cref="Loader"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it (<see cref="HiddenNodeFlags"/> is left alone).
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x006156C0)]
	public static void ReleaseLoader(INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint loader = Loader;
		if (loader == 0)
		{
			return;
		}
		host.DestroyModel(loader, 1);
		Loader = 0;
	}

	/// <summary>
	/// The <c>0x0061575C</c> constructor (thiscall, two arguments): runs the capsule base constructor <c>0x00628EF4</c>
	/// with <paramref name="baseArg"/>, stores <see cref="Vtable"/> and the dword at <see cref="TypeWordGlobal"/> at +4,
	/// applies the set data (slot 5, <c>0x007BA33C</c>) with <paramref name="setArg"/>, stores the model (<c>0x005B8610</c>)
	/// and texture list (<c>0x005B8624</c>) of entry 0 of <see cref="Loader"/> at +0x34 and +0x24, and finishes with
	/// <see cref="CapsuleMapObjectCommon.FinishConstruction"/> (<see cref="ColliderTable"/>, <see cref="RangeB"/>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor).</param>
	/// <param name="setArg">The second argument (passed to the set data slot).</param>
	/// <param name="memory">The native memory (object and type word).</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061575C)]
	public static uint Construct(uint instance, uint baseArg, uint setArg, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructCapsuleBase(instance, baseArg);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeWordGlobal));
		host.ApplySetData(instance, setArg);
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.RecordOffset), host.GetLoaderModel(Loader, 0));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.TexturesOffset), host.GetLoaderTextures(Loader, 0));
		return CapsuleMapObjectCommon.FinishConstruction(instance, ColliderTable, RangeB, memory, host);
	}

	/// <summary>
	/// The <c>0x0061586C</c> loader factory: allocates and loads the archive from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) into <see cref="Loader"/>, prepares it (<c>0x005B90D0</c>) when the load
	/// happened, and, when entry 0 of <see cref="Loader"/> has a model (<c>0x005B8610</c>, called even on a null loader),
	/// stores the flags of its node 3 (<c>0x0078E9B0</c>) in <see cref="HiddenNodeFlags"/>.
	/// </summary>
	/// <param name="modelHost">The allocator and loader.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The stored node flags address, or <c>0</c> when entry 0 has no model (the original's <c>eax</c>).</returns>
	[Original(0x0061586C)]
	public static uint CreateLoader(INpcBodyModelHost modelHost, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint loader = NpcBodyCommon.CreateModel(ModelDescriptor, modelHost);
		Loader = loader;
		if (loader != 0)
		{
			host.PrepareLoader(loader);
		}
		uint model = host.GetLoaderModel(Loader, 0);
		if (model == 0)
		{
			return 0;
		}
		uint flags = host.FindModelNode(model, 3);
		HiddenNodeFlags = flags;
		return flags;
	}
}
