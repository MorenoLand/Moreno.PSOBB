using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>The callees of the field entity objects on the <c>0x00770748</c>/<c>0x00770660</c> base (<see cref="SuctionHoleObject"/>, <see cref="FieldObjectB24DC0"/>).</summary>
public interface IFieldHoleHost
{
	/// <summary>Runs the field entity base constructor (<c>0x00770748</c>, thiscall, ret 4) with <paramref name="argument"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor's first stack argument.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>Runs the field entity base destructor (<c>0x00770660</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	uint DestroyBase(byte[] instance);

	/// <summary>Copies the spawn record into the object (<c>0x007BA33C</c>, the vtable's slot +0x14, thiscall, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The native address of the spawn record.</param>
	void ApplySpawn(byte[] instance, uint record);

	/// <summary>Removes the object from the field entity registry (<c>0x007B4E84</c>, cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Unregister(byte[] instance);

	/// <summary>Releases the object's colliders (<c>0x007B9C8C</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(byte[] instance);

	/// <summary>Updates the object's body center (<c>0x0077A1F4</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void UpdateBody(byte[] instance);

	/// <summary>Initializes the colliders from a template table (<c>0x007B9A88</c>, thiscall, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The native address of the collider table.</param>
	/// <param name="count">The entry count.</param>
	void InitializeColliders(byte[] instance, uint table, uint count);

	/// <summary>Registers the object as a field entity (<c>0x007B4F54</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void Register(byte[] instance);

	/// <summary><c>0x007B52EC</c> (thiscall, ret 8) with two arguments.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (<c>0</c> here).</param>
	/// <param name="second">The second argument (<c>1</c> here).</param>
	void SetState(byte[] instance, uint first, uint second);

	/// <summary>Frees the object (<c>0x005C2F74</c>, cdecl).</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The deallocator's <c>eax</c>.</returns>
	uint Free(byte[] instance);
}

/// <summary>The destructor shapes shared by the field entity objects on the <c>0x00770748</c>/<c>0x00770660</c> base.</summary>
public static class FieldEntityObject
{
	/// <summary>
	/// The destructor shape of <c>0x0061197C</c> and <c>0x00612364</c>: restores <paramref name="vtable"/>, unregisters the
	/// field entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs the base destructor (<c>0x00770660</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	public static uint Destroy(byte[] instance, uint vtable, IFieldHoleHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		return host.DestroyBase(instance);
	}

	/// <summary>The deleting-destructor shape of <c>0x00611958</c> and <c>0x00612340</c>: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	public static uint DeletingDestroy(byte[] instance, uint flags, uint vtable, IFieldHoleHost host)
	{
		Destroy(instance, vtable, host);
		return (flags & 1) != 0 ? host.Free(instance) : flags;
	}
}

/// <summary>
/// The suction hole field object (vtable <c>0x00B24BA0</c>): pulls entities toward a destination with an area radius
/// and XZ power and a hole radius and Y power, all set up from its spawn parameters.
/// </summary>
public static partial class SuctionHoleObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24BA0;

	/// <summary>The collider template table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C47F0;

	/// <summary>The spawn word copied to the area radius.</summary>
	public const int AreaRadiusSourceOffset = 0x68;

	/// <summary>The spawn float scaled into the area XZ power.</summary>
	public const int AreaPowerSourceOffset = 0x6C;

	/// <summary>The spawn integer (hundredths) converted to the hole radius.</summary>
	public const int HoleRadiusSourceOffset = 0x84;

	/// <summary>The spawn integer (hundredths) converted to the hole Y power.</summary>
	public const int HolePowerSourceOffset = 0x88;

	/// <summary>The dword the constructor clears.</summary>
	public const int ClearedOffset = 0x33C;

	/// <summary>The area radius.</summary>
	public const int AreaRadiusOffset = 0x340;

	/// <summary>The area XZ power.</summary>
	public const int AreaPowerOffset = 0x344;

	/// <summary>The hole radius.</summary>
	public const int HoleRadiusOffset = 0x348;

	/// <summary>The hole Y power.</summary>
	public const int HolePowerOffset = 0x34C;

	/// <summary>The divisor at <c>0x0092FDE4</c>/<c>0x0092FDC8</c> (100.0f) that turns hundredths into units.</summary>
	public const double HundredthsDivisor = 100.0;

	/// <summary>The area power scale at <c>0x0092FDE0</c> (0.8f).</summary>
	public static readonly float AreaPowerScale = BitConverter.UInt32BitsToSingle(0x3F4CCCCD);

	/// <summary>Gets or sets the type-table word at <c>0x009C47EC</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C47EC)]
	public static uint TypeName { get; set; } = 0x00A8EA34;

	/// <summary>
	/// The <c>0x00611A60</c> constructor (thiscall, ret 8): runs the base constructor with <paramref name="baseArgument"/>,
	/// stores <see cref="Vtable"/> and <see cref="TypeName"/>, applies the spawn record, copies the triple at +0x38 to
	/// +0x2A4, from there to +0x298 and from there to +0x44, updates the body (<c>0x0077A1F4</c>), initializes the colliders
	/// from <see cref="ColliderTable"/> (1 entry), registers the entity, calls <c>0x007B52EC</c> with (0, 1), then sets the
	/// area XZ power to the float at +0x6C times 0.8, the hole radius and Y power to the integers at +0x84/+0x88 divided by
	/// 100, the area radius to the word at +0x68 and clears +0x33C. The original returns the object.
	/// </summary>
	/// <param name="instance">The object (at least 0x350 bytes).</param>
	/// <param name="baseArgument">The first stack argument.</param>
	/// <param name="spawnRecord">The second stack argument.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00611A60)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, IFieldHoleHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArgument);
		Write(instance, 0, Vtable);
		Write(instance, 4, TypeName);
		host.ApplySpawn(instance, spawnRecord);
		instance.AsSpan(0x38, 12).CopyTo(instance.AsSpan(0x2A4));
		instance.AsSpan(0x2A4, 12).CopyTo(instance.AsSpan(0x298));
		instance.AsSpan(0x298, 12).CopyTo(instance.AsSpan(0x44));
		host.UpdateBody(instance);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.Register(instance);
		host.SetState(instance, 0, 1);
		float power = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(AreaPowerSourceOffset)));
		WriteSingle(instance, AreaPowerOffset, (float)((double)power * AreaPowerScale));
		WriteHundredths(instance, HoleRadiusOffset, HoleRadiusSourceOffset);
		WriteHundredths(instance, HolePowerOffset, HolePowerSourceOffset);
		Write(instance, AreaRadiusOffset, Read(instance, AreaRadiusSourceOffset));
		Write(instance, ClearedOffset, 0);
	}

	/// <summary>
	/// <c>0x006121EC</c>: when the object is the debug edit target (<c>0x004FBF00</c>), recomputes the hole radius and Y
	/// power from the integers at +0x84/+0x88 divided by 100 and copies the area radius (+0x68) and the unscaled area power
	/// (+0x6C). The debug print calls it makes go to the empty <c>0x0061CDB0</c> and have no effect.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="address">The object's native address.</param>
	/// <param name="isEditTarget">The edit target check <c>0x004FBF00</c>, given the object's address.</param>
	[Original(0x006121EC)]
	public static void RefreshFromEdit(byte[] instance, uint address, Func<uint, bool> isEditTarget)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(isEditTarget);
		if (!isEditTarget(address))
		{
			return;
		}
		WriteHundredths(instance, HoleRadiusOffset, HoleRadiusSourceOffset);
		WriteHundredths(instance, HolePowerOffset, HolePowerSourceOffset);
		Write(instance, AreaRadiusOffset, Read(instance, AreaRadiusSourceOffset));
		Write(instance, AreaPowerOffset, Read(instance, AreaPowerSourceOffset));
	}

	/// <summary>The <c>0x0061197C</c> destructor: see <see cref="FieldEntityObject.Destroy"/> with <see cref="Vtable"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x0061197C)]
	public static uint Destroy(byte[] instance, IFieldHoleHost host) => FieldEntityObject.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x00611958</c> deleting destructor: see <see cref="FieldEntityObject.DeletingDestroy"/> with <see cref="Vtable"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x00611958)]
	public static uint DeletingDestroy(byte[] instance, uint flags, IFieldHoleHost host) => FieldEntityObject.DeletingDestroy(instance, flags, Vtable, host);

	private static void WriteHundredths(byte[] instance, int target, int source) =>
		WriteSingle(instance, target, (float)(BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(source)) / HundredthsDivisor));

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);

	private static void WriteSingle(byte[] instance, int offset, float value) =>
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(offset), BitConverter.SingleToInt32Bits(value));
}

/// <summary>The field entity object with vtable <c>0x00B24DC0</c> (constructor <c>0x00612800</c>), on the <c>0x00770748</c>/<c>0x00770660</c> base.</summary>
public static partial class FieldObjectB24DC0
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24DC0;

	/// <summary>The <c>0x00612364</c> destructor: see <see cref="FieldEntityObject.Destroy"/> with <see cref="Vtable"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00612364)]
	public static uint Destroy(byte[] instance, IFieldHoleHost host) => FieldEntityObject.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x00612340</c> deleting destructor: see <see cref="FieldEntityObject.DeletingDestroy"/> with <see cref="Vtable"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x00612340)]
	public static uint DeletingDestroy(byte[] instance, uint flags, IFieldHoleHost host) => FieldEntityObject.DeletingDestroy(instance, flags, Vtable, host);
}

/// <summary>Three float tuning globals at <c>0x00A8EA28..0x00A8EA30</c> set by the static initializer <c>0x00612320</c>.</summary>
public static class FieldObjectTuning
{
	/// <summary>Gets or sets the first tuning float at <c>0x00A8EA28</c> (initially 1.0).</summary>
	[OriginalGlobal(0x00A8EA28)]
	public static float TuningA { get; set; }

	/// <summary>Gets or sets the second tuning float at <c>0x00A8EA2C</c> (initially 8.0).</summary>
	[OriginalGlobal(0x00A8EA2C)]
	public static float TuningB { get; set; }

	/// <summary>Gets or sets the third tuning float at <c>0x00A8EA30</c> (initially 1.5).</summary>
	[OriginalGlobal(0x00A8EA30)]
	public static float TuningC { get; set; }

	/// <summary><c>0x00612320</c>: stores 1.0, 8.0 and 1.5 in <see cref="TuningA"/>, <see cref="TuningB"/> and <see cref="TuningC"/>.</summary>
	[Original(0x00612320)]
	public static void Initialize()
	{
		TuningA = BitConverter.UInt32BitsToSingle(0x3F800000);
		TuningB = BitConverter.UInt32BitsToSingle(0x41000000);
		TuningC = BitConverter.UInt32BitsToSingle(0x3FC00000);
	}
}
