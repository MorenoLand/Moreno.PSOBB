using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the panel field objects (<c>fs_obj_do_doa_panel</c>, the trigger on the same base, <c>fs_obj_hanyousu_light</c>
/// and <c>fs_obj_ki_doa_panel</c>): field entities on the base constructor <c>0x0062998C</c> that raise or light up a panel.
/// </summary>
public interface IPanelObjectHost : INativeObjectHost
{
	/// <summary>0x006296C8: the field object base destructor (thiscall).</summary>
	void DestroyFieldBase(uint instance);

	/// <summary>0x0062998C: the field object base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>0x0062974C: derives the map object id at +0xC8 and the kind at +0xD0 from the spawn record (thiscall).</summary>
	void ApplySpawnFlags(uint instance);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x0061347C: steps the animation frame of the object (thiscall).</summary>
	void StepFrame(uint instance);

	/// <summary>0x00629CC8: whether the local player is within the radius at +0xCC of the object (thiscall).</summary>
	int IsLocalPlayerInRange(uint instance);

	/// <summary>0x00629C64: whether any player is within the radius at +0xCC of the object (thiscall).</summary>
	int IsAnyPlayerInRange(uint instance);

	/// <summary>0x00807E68: the sound category of the current operation mode (cdecl).</summary>
	int GetModeCategory();

	/// <summary>0x00807AC0: the current operation mode (cdecl).</summary>
	int GetCurrentMode();

	/// <summary>0x00807DE4: whether the current operation mode maps to category 6 (cdecl).</summary>
	int IsModeCategorySix();

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x008003E0: broadcasts a twelve-byte switch record (record in <c>ecx</c>).</summary>
	void SendSwitchRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModelNode(uint node);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: the render-state call made before the overlay parts are drawn.</summary>
	void BeginOverlay();

	/// <summary>0x0082DAB0: the render-state call made after the overlay parts are drawn.</summary>
	void EndOverlay();

	/// <summary>0x0082D710: sets the four-float render color from the record at <paramref name="color"/> (cdecl).</summary>
	void SetRenderColor(uint color);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x00857E98: releases an allocation made by <see cref="NewMemory"/> (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	void ConstructArchive(uint archive, int kind, uint descriptor, int second, int third, int fourth);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008009DC: loads the texture archive named at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	void FreeTextureList(uint textures);
}

/// <summary>Reads and writes the float fields and vtable slots the panel objects share.</summary>
internal static class PanelMemory
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	public static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>The float gain the doa panel and its siblings apply: <c>float(a + b)</c> in double precision.</summary>
	public static float AddSingles(float first, float second) => (float)((double)first + second);
}

/// <summary>
/// The functions the panel objects on vtables <c>0x00B29AC0</c>, <c>0x00B29BC0</c> and <c>0x00B29E20</c> share: the proximity
/// check (slot 13), the state sync (slot 1) and the sound forwarder (slot 17), plus the ramp helpers their steps use.
/// </summary>
public static class PanelObjectCommon
{
	/// <summary>The offset of the toggle word (0 or 1) that selects the panel position.</summary>
	public const uint ToggleOffset = 0xD4;

	/// <summary>The global whose low word is sent in the switch record.</summary>
	public const uint SwitchIdGlobal = 0x00A9C4F4;

	/// <summary>The global whose low byte is sent in the switch record.</summary>
	public const uint SwitchAreaGlobal = 0x00AAFCA0;

	private const uint KindOffset = 0xD0;
	private const uint ObjectIdOffset = 0xC8;
	private const uint ClassOffset = 0x1C;

	/// <summary>
	/// The 0x0062BB1C check (vtable slot 13): with the kind at +0xD0 zero, 1 when the local player is in range or the toggle at +0xD4
	/// is 1; with kind 1, whether any player is in range; otherwise zero.
	/// </summary>
	[Original(0x0062BB1C)]
	public static uint CheckTriggered(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint kind = memory.ReadUInt32(instance + KindOffset);
		if (kind == 0)
		{
			int near = host.IsLocalPlayerInRange(instance);
			return memory.ReadUInt32(instance + ToggleOffset) == 1 || near == 1 ? 1u : 0u;
		}
		return kind == 1 ? unchecked((uint)host.IsAnyPlayerInRange(instance)) : 0u;
	}

	/// <summary>
	/// The 0x0062BC40 state sync (vtable slot 1): runs slot 12, then with the toggle at +0xD4 equal to 1 runs slot 14 and, unless slot 13
	/// answers 1, broadcasts the switch record with flag 0, runs slot 17 and clears the toggle. Otherwise it runs slot 15 and, when slot 13
	/// answers 1, broadcasts the record with flag 1, runs slot 16 and sets the toggle.
	/// </summary>
	[Original(0x0062BC40)]
	public static void SyncToggle(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x30), []);
		if (memory.ReadUInt32(instance + ToggleOffset) == 1)
		{
			host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x38), []);
			if (host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x34), []) == 1)
				return;
			host.SendSwitchRecord(BuildRecord(instance, memory, 0));
			host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x44), []);
			memory.WriteUInt32(instance + ToggleOffset, 0);
			return;
		}
		host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x3C), []);
		if (host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x34), []) != 1)
			return;
		host.SendSwitchRecord(BuildRecord(instance, memory, 1));
		host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x40), []);
		memory.WriteUInt32(instance + ToggleOffset, 1);
	}

	/// <summary>The 0x0062BC38 sound forwarder (vtable slot 17): runs vtable slot 16.</summary>
	[Original(0x0062BC38)]
	public static void ForwardSound(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x40), []);
	}

	/// <summary>
	/// The common tail of the lowering steps: subtracts the float global <paramref name="step"/> from the float at +0x6C unless that float
	/// is already at least the float global <paramref name="floor"/>.
	/// </summary>
	internal static void LowerHeight(uint instance, uint floor, uint step, INativeMemory memory)
	{
		float height = PanelMemory.ReadSingle(memory, instance + 0x6C);
		if (!(height >= PanelMemory.ReadSingle(memory, floor)))
			PanelMemory.WriteSingle(memory, instance + 0x6C, (float)((double)height - PanelMemory.ReadSingle(memory, step)));
	}

	/// <summary>
	/// The fade of the lowering steps: with the phase at +0xF8 not 1 the float at +0xEC loses <paramref name="delta"/> and the phase becomes 1
	/// unless the result is above <paramref name="bottom"/>; with phase 1 it gains <paramref name="delta"/> and the phase returns to 0
	/// once the result reaches <paramref name="top"/> (all three are float globals).
	/// </summary>
	internal static void StepFade(uint instance, uint bottom, uint delta, uint top, INativeMemory memory)
	{
		if (memory.ReadUInt32(instance + 0xF8) != 1)
		{
			double value = (double)PanelMemory.ReadSingle(memory, instance + 0xEC) - PanelMemory.ReadSingle(memory, delta);
			PanelMemory.WriteSingle(memory, instance + 0xEC, (float)value);
			if (!(value > PanelMemory.ReadSingle(memory, bottom)))
				memory.WriteUInt32(instance + 0xF8, 1);
		}
		else
		{
			double value = (double)PanelMemory.ReadSingle(memory, delta) + PanelMemory.ReadSingle(memory, instance + 0xEC);
			PanelMemory.WriteSingle(memory, instance + 0xEC, (float)value);
			if (value >= PanelMemory.ReadSingle(memory, top))
				memory.WriteUInt32(instance + 0xF8, 0);
		}
	}

	/// <summary>Adds the float global <paramref name="step"/> to the float at +0x6C when that float is above the float global <paramref name="threshold"/>.</summary>
	internal static void RaiseHeight(uint instance, uint threshold, uint step, INativeMemory memory)
	{
		float height = PanelMemory.ReadSingle(memory, instance + 0x6C);
		if (height > PanelMemory.ReadSingle(memory, threshold))
			PanelMemory.WriteSingle(memory, instance + 0x6C, PanelMemory.AddSingles(PanelMemory.ReadSingle(memory, step), height));
	}

	/// <summary>
	/// The sound of the panel steps: nothing for the listed category in area zero, otherwise the sound of the category's table entry at the
	/// object's position.
	/// </summary>
	internal static void PlayCategorySound(uint instance, uint table, bool zeroCategoryIsSilent, INativeMemory memory, IPanelObjectHost host)
	{
		int category = host.GetModeCategory();
		bool silent = (category == 0xC || (zeroCategoryIsSilent && category == 0)) && memory.ReadUInt32(AreaGlobal) == 0;
		if (silent)
			return;
		host.PlaySound(unchecked((int)memory.ReadUInt32(unchecked(table + (uint)category * 4))), instance + 0x38, 0, 0);
	}

	/// <summary>The global holding the area index.</summary>
	public const uint AreaGlobal = 0x009F9860;

	private static byte[] BuildRecord(uint instance, INativeMemory memory, byte flag)
	{
		byte[] record = new byte[12];
		record[0] = 5;
		record[1] = 3;
		BitConverter.TryWriteBytes(record.AsSpan(2), (ushort)memory.ReadUInt32(instance + ClassOffset));
		BitConverter.TryWriteBytes(record.AsSpan(4), (ushort)memory.ReadUInt32(SwitchIdGlobal));
		BitConverter.TryWriteBytes(record.AsSpan(8), (ushort)memory.ReadUInt32(instance + ObjectIdOffset));
		record[10] = (byte)memory.ReadUInt32(SwitchAreaGlobal);
		record[11] = flag;
		return record;
	}
}

/// <summary>
/// The <c>fs_obj_do_doa_panel</c> / <c>fs_obj_key_jungle</c> panel object on vtable <c>0x00B29AC0</c>: a field entity that raises its
/// panel model and draws the panel with two overlay parts. The loader picks the archive and texture archive by operation mode.
/// </summary>
public static class DoaPanelObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B29AC0;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5EAC;

	/// <summary>The global holding the texture record (the texture list at +0, a file record value at +4).</summary>
	public const uint TextureRecordGlobal = 0x00A8EE28;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE2C;

	/// <summary>The global that is 0 when the doa panel archive is loaded and 1 for the jungle key archive.</summary>
	public const uint VariantGlobal = 0x00A8EE30;

	/// <summary>The float global added to the height by the raising step.</summary>
	public const uint RaiseStepGlobal = 0x00A8EE24;

	/// <summary>The BML descriptor of <c>bm_fs_obj_do_doa_panel.bml</c>.</summary>
	public const uint DoaDescriptor = 0x009C5E84;

	/// <summary>The BML descriptor of <c>fs_obj_key_jungle.bml</c>.</summary>
	public const uint JungleDescriptor = 0x009C5E9C;

	/// <summary>The address of the texture archive name <c>fs_obj_do_doa_panelr.gvm</c>.</summary>
	public const uint DoaTextureName = 0x00932540;

	/// <summary>The address of the texture archive name <c>fs_obj_key_jungle_red.gvm</c>.</summary>
	public const uint JungleTextureName = 0x00932524;

	/// <summary>The table of sounds by mode category.</summary>
	public const uint SoundTable = 0x00932440;

	/// <summary>The global holding the render flags.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The global the render flags are saved in around the draw.</summary>
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The default render color record.</summary>
	public const uint DefaultColorRecord = 0x009FF9B0;

	/// <summary>The global holding the parent task passed to the constructor.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The global that is nonzero when the kind at +0xD0 is left alone.</summary>
	public const uint KeepKindGlobal = 0x00AAB1CC;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x100;

	private const int ArchiveSize = 0x440;
	private const uint RaiseThreshold = 0x009324A8;
	private const uint FadeBottom = 0x009324A4;
	private const uint FadeStep = 0x0093249C;
	private const uint FadeTop = 0x009324A0;
	private const uint AngleOffset = 0xFC;

	/// <summary>The 0x0062AC24 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0062AC24)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0062AC48 destructor: stores <see cref="Vtable"/>, then runs the field object base destructor.</summary>
	[Original(0x0062AC48)]
	public static void Destroy(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>
	/// The 0x0062AC98 raising step (vtable slot 14): lifts the height at +0x6C by <see cref="RaiseStepGlobal"/> when it is above the
	/// threshold, and advances the angle at +0xFC by 0x333 while it is below 0x2000.
	/// </summary>
	[Original(0x0062AC98)]
	public static void StepRaise(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		PanelObjectCommon.RaiseHeight(instance, RaiseThreshold, RaiseStepGlobal, memory);
		int angle = unchecked((int)memory.ReadUInt32(instance + AngleOffset));
		if (angle < 0x2000)
			memory.WriteUInt32(instance + AngleOffset, unchecked((uint)(angle + 0x333)));
	}

	/// <summary>
	/// The 0x0062ACCC lowering step (vtable slot 15): runs the fade of the float at +0xEC and the phase at +0xF8, lowers the height at
	/// +0x6C by <see cref="RaiseStepGlobal"/> while it is below the fade floor and winds the angle at +0xFC back by 0x333 while it is positive.
	/// </summary>
	[Original(0x0062ACCC)]
	public static void StepLower(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		PanelObjectCommon.StepFade(instance, FadeBottom, FadeStep, FadeTop, memory);
		PanelObjectCommon.LowerHeight(instance, FadeBottom, RaiseStepGlobal, memory);
		int angle = unchecked((int)memory.ReadUInt32(instance + AngleOffset));
		if (angle > 0)
			memory.WriteUInt32(instance + AngleOffset, unchecked((uint)(angle - 0x333)));
	}

	/// <summary>
	/// The 0x0062AD68 sound step (vtable slot 16): plays the sound of the mode category at the object's position, except for category 12
	/// in area zero.
	/// </summary>
	[Original(0x0062AD68)]
	public static void PlayStepSound(uint instance, INativeMemory memory, IPanelObjectHost host) =>
		PanelObjectCommon.PlayCategorySound(instance, SoundTable, false, memory, host);

	/// <summary>
	/// The 0x0062AD9C draw (vtable slot 2): when the draw check (slot 9) passes, draws the panel model and, bracketed by the overlay calls,
	/// two overlay parts (the second of the variant at <see cref="VariantGlobal"/> turned by the angle at +0xFC). With the toggle at +0xD4
	/// not 1 the render flags gain bit 4 and the object's color record is set around the overlay parts.
	/// </summary>
	[Original(0x0062AD9C)]
	public static void Draw(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x24), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(TextureRecordGlobal) + memory.ReadUInt32(instance + PanelObjectCommon.ToggleOffset) * 4));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint node = memory.ReadUInt32(instance + 0x34);
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		if (memory.ReadUInt32(instance + PanelObjectCommon.ToggleOffset) != 1)
		{
			uint flags = memory.ReadUInt32(RenderFlagsGlobal);
			memory.WriteUInt32(SavedRenderFlagsGlobal, flags);
			memory.WriteUInt32(RenderFlagsGlobal, flags | 0x10);
			host.SetRenderColor(instance + 0xE8);
		}
		host.BeginOverlay();
		node = memory.ReadUInt32(node + 0x2C);
		host.PushMatrix();
		uint variant = memory.ReadUInt32(VariantGlobal);
		if (variant == 0)
			host.TranslateMatrix(instance + 0x68);
		else if (variant == 1)
			host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		node = memory.ReadUInt32(node + 0x2C);
		host.PushMatrix();
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PopMatrix();
		host.EndOverlay();
		if (memory.ReadUInt32(instance + PanelObjectCommon.ToggleOffset) != 1)
		{
			host.SetRenderColor(DefaultColorRecord);
			memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));
		}
		host.PopMatrix();
	}

	/// <summary>The 0x0062AEB8 release: frees the texture record (and its list) and deletes the model archive, clearing their globals.</summary>
	[Original(0x0062AEB8)]
	public static void ReleaseResources(INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint record = memory.ReadUInt32(TextureRecordGlobal);
		if (record != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(record));
			record = memory.ReadUInt32(TextureRecordGlobal);
			if (record != 0)
			{
				host.FreeMemory(record);
				memory.WriteUInt32(TextureRecordGlobal, 0);
			}
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>The 0x0062AF04 factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	[Original(0x0062AF04)]
	public static uint Create(uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0062AF80 constructor (thiscall, two arguments, ret 8): runs the field object base constructor, stores the vtable and owner slot,
	/// applies the spawn record, takes the texture list and model from the globals, sets the draw check pair (0x43C80000, 0x41A00000), range
	/// 10.0 and resets the fade state; a kind of 2 or a non-negative +0x88 is cleared to 0 and otherwise set to 1 unless
	/// <see cref="KeepKindGlobal"/> is nonzero. Returns the object.
	/// </summary>
	[Original(0x0062AF80)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [spawn]);
		host.ApplySpawnFlags(instance);
		uint record = memory.ReadUInt32(TextureRecordGlobal);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(record));
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		memory.WriteUInt32(instance + 0xC0, 0x43C80000);
		memory.WriteUInt32(instance + 0xC4, 0x41A00000);
		memory.WriteUInt32(instance + 0xCC, 0x41200000);
		if (memory.ReadUInt32(KeepKindGlobal) == 0)
		{
			if (memory.ReadUInt32(instance + 0xD0) == 2 || unchecked((int)memory.ReadUInt32(instance + 0x88)) >= 0)
				memory.WriteUInt32(instance + 0xD0, 0);
			else
				memory.WriteUInt32(instance + 0xD0, 1);
		}
		memory.WriteUInt32(instance + 0xF8, 0);
		memory.WriteUInt32(instance + AngleOffset, 0);
		memory.WriteUInt32(instance + 0xE8, 0x3F800000);
		memory.WriteUInt32(instance + 0xEC, 0x3F800000);
		memory.WriteUInt32(instance + 0xF0, 0x3F800000);
		memory.WriteUInt32(instance + 0xF4, 0x3F800000);
		memory.WriteUInt32(instance + 0x70, 0);
		memory.WriteUInt32(instance + 0x6C, 0);
		memory.WriteUInt32(instance + 0x68, 0);
		return instance;
	}

	/// <summary>The 0x0062B0BC initializer: stores the raise step -0.0233 (<c>0xBCBF258C</c>) in <see cref="RaiseStepGlobal"/>.</summary>
	[Original(0x0062B0BC)]
	public static void InitializeConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(RaiseStepGlobal, 0xBCBF258C);
	}

	/// <summary>
	/// The 0x0062B0C8 loader: constructs the doa panel archive and its texture archive, or, when the mode is 0x1C or 0x1D or its category is
	/// 6, the jungle key archive; publishes the archive and the texture record (list at +0, the archive's file record value at +4) and the variant.
	/// </summary>
	[Original(0x0062B0C8)]
	public static void LoadResources(INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int mode = host.GetCurrentMode();
		bool jungle = host.IsModeCategorySix() == 1 || mode == 0x1C || mode == 0x1D;
		uint archive = host.NewMemory(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 1, jungle ? JungleDescriptor : DoaDescriptor, 0, 0, 0);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TextureRecordGlobal, host.NewMemory(8));
		uint list = host.LoadTextureArchive(jungle ? JungleTextureName : DoaTextureName);
		memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal), list);
		uint file = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(ArchiveGlobal) + 0x42C) + 0xC);
		memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal) + 4, file);
		memory.WriteUInt32(VariantGlobal, jungle ? 1u : 0u);
	}
}

/// <summary>
/// The model-less trigger object on vtable <c>0x00B29BC0</c>, built on the same field base as <see cref="DoaPanelObject"/>: it draws
/// nothing and its steps are empty, so it only synchronizes the toggle through the shared slots.
/// </summary>
public static class DoaPanelTriggerObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B29BC0;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5EB0;

	/// <summary>The float global added to the radius at +0xCC.</summary>
	public const uint RadiusOffsetGlobal = 0x0093255C;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xE8;

	/// <summary>The 0x0062B268 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0062B268)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0062B28C destructor: stores <see cref="Vtable"/>, then runs the field object base destructor.</summary>
	[Original(0x0062B28C)]
	public static void Destroy(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0062B2DC factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	[Original(0x0062B2DC)]
	public static uint Create(uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(DoaPanelObject.ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0062B358 constructor (thiscall, two arguments, ret 8): runs the field object base constructor, stores the vtable and owner slot,
	/// applies the spawn record, sets the radius at +0xCC to the float at +0x68 plus <see cref="RadiusOffsetGlobal"/>, the draw check pair
	/// (0x43C80000, 0x42480000) and the kind at +0xD0 (0 when it is 2 or +0x88 is non-negative, else 1). Returns the object.
	/// </summary>
	[Original(0x0062B358)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [spawn]);
		host.ApplySpawnFlags(instance);
		uint kind = memory.ReadUInt32(instance + 0xD0);
		PanelMemory.WriteSingle(memory, instance + 0xCC, PanelMemory.AddSingles(PanelMemory.ReadSingle(memory, RadiusOffsetGlobal), PanelMemory.ReadSingle(memory, instance + 0x68)));
		memory.WriteUInt32(instance + 0xC0, 0x43C80000);
		memory.WriteUInt32(instance + 0xC4, 0x42480000);
		if (kind == 2 || unchecked((int)memory.ReadUInt32(instance + 0x88)) >= 0)
			memory.WriteUInt32(instance + 0xD0, 0);
		else
			memory.WriteUInt32(instance + 0xD0, 1);
		return instance;
	}
}

/// <summary>
/// The <c>fs_obj_hanyousu_light</c> panel object on vtable <c>0x00B29D00</c>: a lamp that draws a body model and a posed light model,
/// switched between two textures by the toggle at +0xD4.
/// </summary>
public static class HanyousuLightObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B29D00;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5F24;

	/// <summary>The global holding the texture record (body texture list at +0, the light texture lists at +4 and +8).</summary>
	public const uint TextureRecordGlobal = 0x00A8EE44;

	/// <summary>The global holding the body model archive.</summary>
	public const uint BodyArchiveGlobal = 0x00A8EE48;

	/// <summary>The global holding the light model archive.</summary>
	public const uint LightArchiveGlobal = 0x00A8EE4C;

	/// <summary>The BML descriptor of the body archive in the normal case.</summary>
	public const uint BodyDescriptor = 0x009C5EBC;

	/// <summary>The BML descriptor of the light archive in the normal case.</summary>
	public const uint LightDescriptor = 0x009C5EDC;

	/// <summary>The BML descriptor of the body archive in the alternate case (<c>_j</c>).</summary>
	public const uint BodyDescriptorAlternate = 0x009C5EF4;

	/// <summary>The BML descriptor of the light archive in the alternate case (<c>_j</c>).</summary>
	public const uint LightDescriptorAlternate = 0x009C5F14;

	/// <summary>The address of the texture archive name <c>fs_obj_hanyousu_light_ao.GVM</c>.</summary>
	public const uint TextureName = 0x0093266C;

	/// <summary>The address of the texture archive name <c>fs_obj_hanyousu_light_ao_j.GVM</c>.</summary>
	public const uint TextureNameAlternate = 0x0093264C;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5F28;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xFC;

	private const int ArchiveSize = 0x440;
	private const uint FrameScaleTable = 0x00932568;
	private const uint FrameOffset = 0x00932580;
	private const uint KindLimit = 0x00932578;

	/// <summary>The 0x0062B420 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0062B420)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0062B444 destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and runs the field object base destructor.</summary>
	[Original(0x0062B444)]
	public static void Destroy(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0062B4AC switch-on step (vtable slot 14): steps the frame, runs vtable slot 18 and sets the flags (+0xEC and +0xF0 to 1, +0xF4 and +0xF8 to 0).</summary>
	[Original(0x0062B4AC)]
	public static void SwitchOn(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.StepFrame(instance);
		host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x48), []);
		memory.WriteUInt32(instance + 0xEC, 1);
		memory.WriteUInt32(instance + 0xF4, 0);
		memory.WriteUInt32(instance + 0xF8, 0);
		memory.WriteUInt32(instance + 0xF0, 1);
	}

	/// <summary>The 0x0062B4E0 switch-off step (vtable slot 15): steps the frame, runs vtable slot 18 and sets the flags (+0xF4 and +0xF8 to 1, +0xEC and +0xF0 to 0).</summary>
	[Original(0x0062B4E0)]
	public static void SwitchOff(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.StepFrame(instance);
		host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x48), []);
		memory.WriteUInt32(instance + 0xF4, 1);
		memory.WriteUInt32(instance + 0xEC, 0);
		memory.WriteUInt32(instance + 0xF0, 0);
		memory.WriteUInt32(instance + 0xF8, 1);
	}

	/// <summary>
	/// The 0x0062B514 draw (vtable slot 2): when the draw check (slot 9) passes, draws the body model with the body texture list, then,
	/// bracketed by the overlay calls, the light model posed by the motion at +0xBC and the frame at +0xB0 with the light texture list that the
	/// toggle at +0xD4 selects (0 or 1; any other value keeps the body list).
	/// </summary>
	[Original(0x0062B514)]
	public static void Draw(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x24), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]) == 0)
			return;
		host.PushMatrix();
		uint record = memory.ReadUInt32(TextureRecordGlobal);
		uint bodyArchive = memory.ReadUInt32(BodyArchiveGlobal);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(record));
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(bodyArchive + 0x42C) + 8));
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
		host.BeginOverlay();
		host.PushMatrix();
		uint toggle = memory.ReadUInt32(instance + PanelObjectCommon.ToggleOffset);
		if (toggle == 0)
			memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(TextureRecordGlobal) + 4));
		else if (toggle == 1)
			memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(TextureRecordGlobal) + 8));
		uint lightArchive = memory.ReadUInt32(LightArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(lightArchive + 0x42C) + 8));
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB0));
		host.PopMatrix();
		host.EndOverlay();
	}

	/// <summary>
	/// The 0x0062B5FC release: frees the texture record (its light list at +8, then the record), and deletes the light and body archives,
	/// clearing their globals.
	/// </summary>
	[Original(0x0062B5FC)]
	public static void ReleaseResources(INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint record = memory.ReadUInt32(TextureRecordGlobal);
		if (record != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(record + 8));
			record = memory.ReadUInt32(TextureRecordGlobal);
			if (record != 0)
			{
				host.FreeMemory(record);
				memory.WriteUInt32(TextureRecordGlobal, 0);
			}
		}
		uint light = memory.ReadUInt32(LightArchiveGlobal);
		if (light != 0)
		{
			host.DeleteArchive(light, 1);
			memory.WriteUInt32(LightArchiveGlobal, 0);
		}
		uint body = memory.ReadUInt32(BodyArchiveGlobal);
		if (body != 0)
		{
			host.DeleteArchive(body, 1);
			memory.WriteUInt32(BodyArchiveGlobal, 0);
		}
	}

	/// <summary>The 0x0062B664 factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	[Original(0x0062B664)]
	public static uint Create(uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(DoaPanelObject.ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0062B6E0 constructor (thiscall, two arguments, ret 8): runs the field object base constructor, stores the vtable and owner slot,
	/// applies the spawn record, takes the model, the motion at +0xBC and the frame limit at +0xB4 (the motion's count plus an unsigned
	/// correction and a constant) from the light archive, sets the frame speed 2.0, initializes the collider (one entry from
	/// <see cref="ColliderTable"/>), registers the object, sets the draw check pair (0x43C80000, 0x42200000), the kind at +0xD0 and the mode byte at
	/// +0xE8, and clears the flags. Returns the object.
	/// </summary>
	[Original(0x0062B6E0)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [spawn]);
		host.ApplySpawnFlags(instance);
		uint archive = memory.ReadUInt32(LightArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		memory.WriteUInt32(instance + 0xBC, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count) + PanelMemory.ReadSingle(memory, FrameScaleTable + (count >> 31) * 4);
		PanelMemory.WriteSingle(memory, instance + 0xB4, (float)(frames + PanelMemory.ReadSingle(memory, FrameOffset)));
		memory.WriteUInt32(instance + 0xB8, 0x40000000);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(TextureRecordGlobal) + 4));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		uint kind = memory.ReadUInt32(instance + 0xD0);
		memory.WriteUInt32(instance + 0xC0, 0x43C80000);
		memory.WriteUInt32(instance + 0xC4, 0x42200000);
		if (kind != 2 && !(PanelMemory.ReadSingle(memory, instance + 0x68) >= PanelMemory.ReadSingle(memory, KindLimit)))
			memory.WriteUInt32(instance + 0xD0, 1);
		else
			memory.WriteUInt32(instance + 0xD0, 0);
		memory.WriteByte(instance + 0xE8, (byte)host.GetCurrentMode());
		memory.WriteUInt32(instance + 0xEC, 0);
		memory.WriteUInt32(instance + 0xF0, 0);
		memory.WriteUInt32(instance + 0xF4, 0);
		memory.WriteUInt32(instance + 0xF8, 0);
		return instance;
	}

	/// <summary>
	/// The 0x0062B840 loader: constructs the body and light archives (the <c>_j</c> descriptors when the mode is 0x1C or 0x1D or its
	/// category is 6) and a twelve-byte texture record holding the body file record value, the light file record value and the texture list.
	/// </summary>
	[Original(0x0062B840)]
	public static void LoadResources(INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int mode = host.GetCurrentMode();
		bool alternate = host.IsModeCategorySix() == 1 || mode == 0x1C || mode == 0x1D;
		uint body = host.NewMemory(ArchiveSize);
		if (body != 0)
			host.ConstructArchive(body, 1, alternate ? BodyDescriptorAlternate : BodyDescriptor, 0, 0, 0);
		memory.WriteUInt32(BodyArchiveGlobal, body);
		uint light = host.NewMemory(ArchiveSize);
		if (light != 0)
			host.ConstructArchive(light, 1, alternate ? LightDescriptorAlternate : LightDescriptor, 0, 0, 0);
		memory.WriteUInt32(LightArchiveGlobal, light);
		uint record = host.NewMemory(0xC);
		memory.WriteUInt32(TextureRecordGlobal, record);
		memory.WriteUInt32(record, memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(BodyArchiveGlobal) + 0x42C) + 0xC));
		memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal) + 4, memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(LightArchiveGlobal) + 0x42C) + 0xC));
		uint list = host.LoadTextureArchive(alternate ? TextureNameAlternate : TextureName);
		memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal) + 8, list);
	}
}

/// <summary>
/// The <c>fs_obj_ki_doa_panel</c> panel object on vtable <c>0x00B29E20</c>: a panel that raises and draws two overlay parts,
/// sharing the shared slots with <see cref="DoaPanelObject"/>.
/// </summary>
public static class KiDoaPanelObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B29E20;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5F6C;

	/// <summary>The global holding the texture record (the texture list at +0, a file record value at +4).</summary>
	public const uint TextureRecordGlobal = 0x00A8EE60;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE64;

	/// <summary>The float global added to the height by the raising step.</summary>
	public const uint RaiseStepGlobal = 0x00A8EE5C;

	/// <summary>The BML descriptor of <c>bm_fs_obj_ki_doa_panel.bml</c>.</summary>
	public const uint Descriptor = 0x009C5F5C;

	/// <summary>The address of the texture archive name <c>fs_obj_ki_doa_panel_r.gvm</c>.</summary>
	public const uint TextureName = 0x0093273C;

	/// <summary>The table of sounds by mode category.</summary>
	public const uint SoundTable = 0x009326A0;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xFC;

	private const int ArchiveSize = 0x440;
	private const uint RaiseThreshold = 0x00932708;
	private const uint FadeBottom = 0x00932704;
	private const uint FadeStep = 0x009326FC;
	private const uint FadeTop = 0x00932700;

	/// <summary>The 0x0062BAA8 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0062BAA8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0062BACC destructor: stores <see cref="Vtable"/>, then runs the field object base destructor.</summary>
	[Original(0x0062BACC)]
	public static void Destroy(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0062BB60 raising step (vtable slot 14): lifts the height at +0x6C by <see cref="RaiseStepGlobal"/> when it is above the threshold.</summary>
	[Original(0x0062BB60)]
	public static void StepRaise(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		PanelObjectCommon.RaiseHeight(instance, RaiseThreshold, RaiseStepGlobal, memory);
	}

	/// <summary>
	/// The 0x0062BB7C lowering step (vtable slot 15): runs the fade of the float at +0xEC and the phase at +0xF8 and lowers the height at
	/// +0x6C by <see cref="RaiseStepGlobal"/> while it is below the fade floor.
	/// </summary>
	[Original(0x0062BB7C)]
	public static void StepLower(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		PanelObjectCommon.StepFade(instance, FadeBottom, FadeStep, FadeTop, memory);
		PanelObjectCommon.LowerHeight(instance, FadeBottom, RaiseStepGlobal, memory);
	}

	/// <summary>
	/// The 0x0062BC04 sound step (vtable slot 16): plays the sound of the mode category at the object's position, except for categories
	/// 0 and 12 in area zero.
	/// </summary>
	[Original(0x0062BC04)]
	public static void PlayStepSound(uint instance, INativeMemory memory, IPanelObjectHost host) =>
		PanelObjectCommon.PlayCategorySound(instance, SoundTable, true, memory, host);

	/// <summary>
	/// The 0x0062BD3C draw (vtable slot 2): when the draw check (slot 9) passes, draws the panel model and, bracketed by the overlay calls,
	/// two overlay parts after a translation by the vector at +0x68. With the toggle at +0xD4 not 1 the render flags gain bit 4 and the
	/// object's color record is set around the overlay parts.
	/// </summary>
	[Original(0x0062BD3C)]
	public static void Draw(uint instance, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, PanelMemory.ReadSlot(memory, instance, 0x24), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(TextureRecordGlobal) + memory.ReadUInt32(instance + PanelObjectCommon.ToggleOffset) * 4));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint node = memory.ReadUInt32(instance + 0x34);
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		if (memory.ReadUInt32(instance + PanelObjectCommon.ToggleOffset) != 1)
		{
			uint flags = memory.ReadUInt32(DoaPanelObject.RenderFlagsGlobal);
			memory.WriteUInt32(DoaPanelObject.SavedRenderFlagsGlobal, flags);
			memory.WriteUInt32(DoaPanelObject.RenderFlagsGlobal, flags | 0x10);
			host.SetRenderColor(instance + 0xE8);
		}
		host.BeginOverlay();
		node = memory.ReadUInt32(node + 0x2C);
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x68);
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		node = memory.ReadUInt32(node + 0x2C);
		host.PushMatrix();
		host.TranslateMatrix(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PopMatrix();
		host.EndOverlay();
		if (memory.ReadUInt32(instance + PanelObjectCommon.ToggleOffset) != 1)
		{
			host.SetRenderColor(DoaPanelObject.DefaultColorRecord);
			memory.WriteUInt32(DoaPanelObject.RenderFlagsGlobal, memory.ReadUInt32(DoaPanelObject.SavedRenderFlagsGlobal));
		}
		host.PopMatrix();
	}

	/// <summary>The 0x0062BE3C release: frees the texture list, clears the list slot and frees the texture record, then deletes the model archive, clearing their globals.</summary>
	[Original(0x0062BE3C)]
	public static void ReleaseResources(INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint record = memory.ReadUInt32(TextureRecordGlobal);
		if (record != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(record));
			memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal), 0);
			record = memory.ReadUInt32(TextureRecordGlobal);
			if (record != 0)
			{
				host.FreeMemory(record);
				memory.WriteUInt32(TextureRecordGlobal, 0);
			}
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>The 0x0062BE90 factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	[Original(0x0062BE90)]
	public static uint Create(uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(DoaPanelObject.ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0062BF0C constructor (thiscall, two arguments, ret 8): runs the field object base constructor, stores the vtable and owner slot,
	/// applies the spawn record, takes the texture list and model from the globals, sets the draw check pair (0x43C80000, 0x41200000), range
	/// 10.0 and resets the fade state; a kind of 2 or a non-negative +0x88 is cleared to 0 and otherwise set to 1 unless
	/// <see cref="DoaPanelObject.KeepKindGlobal"/> is nonzero. Returns the object.
	/// </summary>
	[Original(0x0062BF0C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [spawn]);
		host.ApplySpawnFlags(instance);
		uint record = memory.ReadUInt32(TextureRecordGlobal);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(record));
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		memory.WriteUInt32(instance + 0xC0, 0x43C80000);
		memory.WriteUInt32(instance + 0xC4, 0x41200000);
		memory.WriteUInt32(instance + 0xCC, 0x41200000);
		if (memory.ReadUInt32(DoaPanelObject.KeepKindGlobal) == 0)
		{
			if (memory.ReadUInt32(instance + 0xD0) == 2 || unchecked((int)memory.ReadUInt32(instance + 0x88)) >= 0)
				memory.WriteUInt32(instance + 0xD0, 0);
			else
				memory.WriteUInt32(instance + 0xD0, 1);
		}
		memory.WriteUInt32(instance + 0xE8, 0x3F800000);
		memory.WriteUInt32(instance + 0xEC, 0x3F800000);
		memory.WriteUInt32(instance + 0xF0, 0x3F800000);
		memory.WriteUInt32(instance + 0xF4, 0x3F800000);
		memory.WriteUInt32(instance + 0xF8, 0);
		memory.WriteUInt32(instance + 0x70, 0);
		memory.WriteUInt32(instance + 0x6C, 0);
		memory.WriteUInt32(instance + 0x68, 0);
		return instance;
	}

	/// <summary>The 0x0062C044 initializer: stores the raise step (<c>0xBCBF258C</c>) in <see cref="RaiseStepGlobal"/>.</summary>
	[Original(0x0062C044)]
	public static void InitializeConstants(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(RaiseStepGlobal, 0xBCBF258C);
	}

	/// <summary>The 0x0062C050 loader: constructs the model archive and allocates the texture record (list at +0, the archive's file record value at +4).</summary>
	[Original(0x0062C050)]
	public static void LoadResources(INativeMemory memory, IPanelObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.NewMemory(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 1, Descriptor, 0, 0, 0);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TextureRecordGlobal, host.NewMemory(8));
		uint list = host.LoadTextureArchive(TextureName);
		memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal), list);
		uint file = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(ArchiveGlobal) + 0x42C) + 0xC);
		memory.WriteUInt32(memory.ReadUInt32(TextureRecordGlobal) + 4, file);
	}
}
