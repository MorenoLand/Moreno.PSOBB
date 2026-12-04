using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Enemy;

namespace PsoBB.Game;

/// <summary>The callees of the air conditioner map objects (<see cref="Aircon01Object"/>, <see cref="Aircon02Object"/>).</summary>
public interface IAirconObjectHost
{
	/// <summary>Runs the base constructor (<c>0x006132E4</c>, thiscall, ret 4) with <paramref name="argument"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor's first stack argument.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>Runs the base destructor (<c>0x006131F4</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	uint DestroyBase(byte[] instance);

	/// <summary>Copies the spawn record into the object (<c>0x007BA33C</c>, the vtable's slot +0x14, thiscall, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The native address of the spawn record.</param>
	void ApplySpawn(byte[] instance, uint record);

	/// <summary>Frees the object (<c>0x005C2F74</c>, cdecl).</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The deallocator's <c>eax</c>.</returns>
	uint Free(byte[] instance);

	/// <summary>The object's virtual at vtable +0x24 (thiscall, ret 8): the draw distance check.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="rangeBits">The float bits of the draw range (+0xC0).</param>
	/// <param name="heightBits">The float bits of the draw height (+0xC4).</param>
	/// <returns>Non-zero when the object should be drawn.</returns>
	uint IsVisible(byte[] instance, uint rangeBits, uint heightBits);

	/// <summary>Pushes the current matrix (<c>0x0082D7B0</c>).</summary>
	void PushMatrix();

	/// <summary>Translates the current matrix by the vector at <paramref name="vector"/> (<c>0x0082D838</c>, <c>ecx</c>).</summary>
	/// <param name="vector">The native address of the vector.</param>
	void Translate(uint vector);

	/// <summary>Rotates about Y (<c>0x0082D8BC</c>, fastcall <c>ecx</c> = <paramref name="matrix"/>, <c>edx</c> = <paramref name="angle"/>).</summary>
	/// <param name="matrix">The matrix (<c>0</c> here, the current one).</param>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>Binds a texture list (<c>0x00829CC8</c>, thiscall on the list).</summary>
	/// <param name="textures">The texture list.</param>
	void SetTextures(uint textures);

	/// <summary>Draws a model node (<c>0x008321D8</c>, cdecl).</summary>
	/// <param name="node">The node.</param>
	void DrawNode(uint node);

	/// <summary>Draws a model (<c>0x00831758</c>, thiscall on the model).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>Pops the current matrix (<c>0x0082DA80</c>).</summary>
	void PopMatrix();
}

/// <summary>
/// Steps shared by the air conditioner map objects on the <c>0x006132E4</c>/<c>0x006131F4</c> base, whose model and
/// textures come from the parts record of a shared BML model archive.
/// </summary>
public static class AirconObject
{
	/// <summary>The type word stored by the constructor.</summary>
	public const int TypeWordOffset = 0x04;

	/// <summary>The texture list taken from word +0xC of the parts record.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The model taken from word +8 of the parts record.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The position vector the draw slots translate by.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The counter <see cref="Aircon01Object.Draw"/> advances by <see cref="SpinStep"/> per drawn frame.</summary>
	public const int SpinOffset = 0x5C;

	/// <summary>The Y rotation the draw slots rotate by.</summary>
	public const int AngleOffset = 0x60;

	/// <summary>The draw range float passed to the visibility check.</summary>
	public const int DrawRangeOffset = 0xC0;

	/// <summary>The draw height float passed to the visibility check.</summary>
	public const int DrawHeightOffset = 0xC4;

	/// <summary>The draw range the constructor stores (500.0f).</summary>
	public const uint DrawRangeBits = 0x43FA0000;

	/// <summary>The draw height the constructor stores (40.0f).</summary>
	public const uint DrawHeightBits = 0x42200000;

	/// <summary>The spin counter step.</summary>
	public const uint SpinStep = 0x106;

	/// <summary>The offset, in the model archive, of the pointer to its parts record.</summary>
	public const int ArchivePartsOffset = 0x42C;

	/// <summary>The offset, in the parts record, of the model word.</summary>
	public const int PartsModelOffset = 0x8;

	/// <summary>The offset, in the parts record, of the texture list word.</summary>
	public const int PartsTexturesOffset = 0xC;

	/// <summary>
	/// The constructor shape of <c>0x0061152C</c> and <c>0x006117D0</c> (thiscall, ret 8): runs the base constructor with
	/// <paramref name="baseArgument"/>, stores <paramref name="vtable"/> and <paramref name="typeWord"/>, applies the spawn
	/// record, copies the model (+0x34) and textures (+0x24) from the parts record of the archive
	/// <paramref name="readArchive"/> returns, and sets the draw range (500) and height (40).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument.</param>
	/// <param name="spawnRecord">The second stack argument.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="typeWord">The word stored at +4.</param>
	/// <param name="readArchive">Reads the class's archive global (read after the spawn call, as the original does).</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, uint vtable, uint typeWord, Func<uint> readArchive,
		INativeMemory memory, IAirconObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(readArchive);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArgument);
		Write(instance, 0, vtable);
		Write(instance, TypeWordOffset, typeWord);
		host.ApplySpawn(instance, spawnRecord);
		uint parts = memory.ReadUInt32(unchecked(readArchive() + ArchivePartsOffset));
		Write(instance, ModelOffset, memory.ReadUInt32(unchecked(parts + PartsModelOffset)));
		Write(instance, TexturesOffset, memory.ReadUInt32(unchecked(parts + PartsTexturesOffset)));
		Write(instance, DrawRangeOffset, DrawRangeBits);
		Write(instance, DrawHeightOffset, DrawHeightBits);
	}

	/// <summary>The destructor shape of <c>0x00611440</c> and <c>0x006116E4</c>: restores <paramref name="vtable"/> and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	public static uint Destroy(byte[] instance, uint vtable, IAirconObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 0, vtable);
		return host.DestroyBase(instance);
	}

	/// <summary>The deleting-destructor shape of <c>0x0061141C</c> and <c>0x006116C0</c>: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	public static uint DeletingDestroy(byte[] instance, uint flags, uint vtable, IAirconObjectHost host)
	{
		Destroy(instance, vtable, host);
		return (flags & 1) != 0 ? host.Free(instance) : flags;
	}

	/// <summary>The archive release shape of <c>0x00611490</c> and <c>0x00611734</c>: when set, deletes the archive (<c>0x004066A8</c> with flags 1) and clears it.</summary>
	/// <param name="archive">The class's archive global.</param>
	/// <param name="host">The archive destructor.</param>
	public static void ReleaseArchive(ref uint archive, INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (archive == 0)
		{
			return;
		}
		host.DestroyModel(archive, 1);
		archive = 0;
	}

	/// <summary>Reads a dword of the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="offset">The field offset.</param>
	/// <returns>The dword.</returns>
	internal static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	/// <summary>Writes a dword of the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="offset">The field offset.</param>
	/// <param name="value">The dword.</param>
	internal static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>
/// The <c>fs_obj_aircon01</c> map object (vtable <c>0x00B24A18</c>, model archive <c>bm_fs_obj_aircon01.bml</c>,
/// descriptor <c>0x009C47BC</c>) whose spinning model comes from the shared archive at <c>0x00A8EA10</c>.
/// </summary>
public static class Aircon01Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24A18;

	/// <summary>The archive descriptor passed to the archive constructor.</summary>
	public const uint ArchiveDescriptor = 0x009C47BC;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8EA10</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8EA10)]
	public static uint Archive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C47CC</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C47CC)]
	public static uint TypeName { get; set; } = 0x00A8EA14;

	/// <summary>The <c>0x0061152C</c> constructor: see <see cref="AirconObject.Construct"/> with <see cref="Vtable"/>, <see cref="TypeName"/> and <see cref="Archive"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument.</param>
	/// <param name="spawnRecord">The second stack argument.</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061152C)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IAirconObjectHost host) =>
		AirconObject.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, () => Archive, memory, host);

	/// <summary>The <c>0x00611440</c> destructor: restores <see cref="Vtable"/> and runs the base destructor (<c>0x006131F4</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00611440)]
	public static uint Destroy(byte[] instance, IAirconObjectHost host) => AirconObject.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0061141C</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x0061141C)]
	public static uint DeletingDestroy(byte[] instance, uint flags, IAirconObjectHost host) => AirconObject.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The <c>0x006115D8</c> draw slot (vtable slot 2): takes the model node from the archive's parts record and, when the
	/// distance check (vtable +0x24 with the range and height) passes, advances the spin counter at +0x5C by 0x106 and
	/// draws word +4 of the node translated to +0x38, rotated by +0x60 about Y, with the textures at +0x24.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="address">The object's native address (for the position vector).</param>
	/// <param name="memory">Memory holding the archive, its parts record and the node.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006115D8)]
	public static void Draw(byte[] instance, uint address, INativeMemory memory, IAirconObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint parts = memory.ReadUInt32(unchecked(Archive + AirconObject.ArchivePartsOffset));
		uint node = memory.ReadUInt32(unchecked(parts + AirconObject.PartsModelOffset));
		if (host.IsVisible(instance, AirconObject.Read(instance, AirconObject.DrawRangeOffset), AirconObject.Read(instance, AirconObject.DrawHeightOffset)) == 0)
		{
			return;
		}
		AirconObject.Write(instance, AirconObject.SpinOffset, unchecked(AirconObject.Read(instance, AirconObject.SpinOffset) + AirconObject.SpinStep));
		host.PushMatrix();
		host.Translate(unchecked(address + AirconObject.PositionOffset));
		host.RotateY(0, AirconObject.Read(instance, AirconObject.AngleOffset));
		host.SetTextures(AirconObject.Read(instance, AirconObject.TexturesOffset));
		host.DrawNode(memory.ReadUInt32(unchecked(node + 4)));
		host.PopMatrix();
	}

	/// <summary>The <c>0x0061163C</c> loader: allocates and constructs the archive from <see cref="ArchiveDescriptor"/> (<see cref="NpcBodyCommon.CreateModel"/>) and stores it, or 0, in <see cref="Archive"/>.</summary>
	/// <param name="host">The allocator and archive constructor.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0061163C)]
	public static uint Load(INpcBodyModelHost host)
	{
		uint archive = NpcBodyCommon.CreateModel(ArchiveDescriptor, host);
		Archive = archive;
		return archive;
	}

	/// <summary>The <c>0x00611490</c> unloader: deletes the archive (<c>0x004066A8</c> with flags 1) and clears <see cref="Archive"/>.</summary>
	/// <param name="host">The archive destructor.</param>
	[Original(0x00611490)]
	public static void Release(INpcBodyModelHost host)
	{
		uint archive = Archive;
		AirconObject.ReleaseArchive(ref archive, host);
		Archive = archive;
	}
}

/// <summary>
/// The <c>fe_obj_aircon02</c> map object (vtable <c>0x00B24AE8</c>, model archive <c>bm_fe_obj_aircon02.bml</c>,
/// descriptor <c>0x009C47D8</c>) whose model comes from the shared archive at <c>0x00A8EA1C</c>.
/// </summary>
public static class Aircon02Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24AE8;

	/// <summary>The archive descriptor passed to the archive constructor.</summary>
	public const uint ArchiveDescriptor = 0x009C47D8;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8EA1C</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8EA1C)]
	public static uint Archive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C47E8</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C47E8)]
	public static uint TypeName { get; set; } = 0x00A8EA20;

	/// <summary>The <c>0x006117D0</c> constructor: see <see cref="AirconObject.Construct"/> with <see cref="Vtable"/>, <see cref="TypeName"/> and <see cref="Archive"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument.</param>
	/// <param name="spawnRecord">The second stack argument.</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006117D0)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IAirconObjectHost host) =>
		AirconObject.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, () => Archive, memory, host);

	/// <summary>The <c>0x006116E4</c> destructor: restores <see cref="Vtable"/> and runs the base destructor (<c>0x006131F4</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x006116E4)]
	public static uint Destroy(byte[] instance, IAirconObjectHost host) => AirconObject.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x006116C0</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x006116C0)]
	public static uint DeletingDestroy(byte[] instance, uint flags, IAirconObjectHost host) => AirconObject.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The <c>0x0061187C</c> draw slot (vtable slot 2): takes the model from the archive's parts record and, when the
	/// distance check (vtable +0x24 with the range and height) passes, draws it (<c>0x00831758</c>) translated to +0x38,
	/// rotated by +0x60 about Y, with the textures at +0x24.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="address">The object's native address (for the position vector).</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061187C)]
	public static void Draw(byte[] instance, uint address, INativeMemory memory, IAirconObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint parts = memory.ReadUInt32(unchecked(Archive + AirconObject.ArchivePartsOffset));
		uint model = memory.ReadUInt32(unchecked(parts + AirconObject.PartsModelOffset));
		if (host.IsVisible(instance, AirconObject.Read(instance, AirconObject.DrawRangeOffset), AirconObject.Read(instance, AirconObject.DrawHeightOffset)) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.Translate(unchecked(address + AirconObject.PositionOffset));
		host.RotateY(0, AirconObject.Read(instance, AirconObject.AngleOffset));
		host.SetTextures(AirconObject.Read(instance, AirconObject.TexturesOffset));
		host.DrawModel(model);
		host.PopMatrix();
	}

	/// <summary>The <c>0x006118D4</c> loader: allocates and constructs the archive from <see cref="ArchiveDescriptor"/> (<see cref="NpcBodyCommon.CreateModel"/>) and stores it, or 0, in <see cref="Archive"/>.</summary>
	/// <param name="host">The allocator and archive constructor.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x006118D4)]
	public static uint Load(INpcBodyModelHost host)
	{
		uint archive = NpcBodyCommon.CreateModel(ArchiveDescriptor, host);
		Archive = archive;
		return archive;
	}

	/// <summary>The <c>0x00611734</c> unloader: deletes the archive (<c>0x004066A8</c> with flags 1) and clears <see cref="Archive"/>.</summary>
	/// <param name="host">The archive destructor.</param>
	[Original(0x00611734)]
	public static void Release(INpcBodyModelHost host)
	{
		uint archive = Archive;
		AirconObject.ReleaseArchive(ref archive, host);
		Archive = archive;
	}
}
