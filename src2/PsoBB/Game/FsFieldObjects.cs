using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>Helpers shared by the mine, monitor, sekihi and monument field objects.</summary>
internal static class FsFieldCommon
{
	/// <summary>The global holding the task list the constructors pass to their base constructors.</summary>
	internal const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The size of the model archive the loaders allocate.</summary>
	internal const int ArchiveSize = 0x440;

	/// <summary>The offset in a model archive of the pointer to its parts record.</summary>
	internal const uint PartsOffset = 0x42C;

	internal static uint Read(INativeMemory memory, uint instance, uint offset) => memory.ReadUInt32(instance + offset);

	internal static void Write(INativeMemory memory, uint instance, uint offset, uint value) => memory.WriteUInt32(instance + offset, value);

	internal static double ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>Stores a double through a single-precision store (<c>fstp dword</c>).</summary>
	internal static void WriteSingle(INativeMemory memory, uint address, double value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits((float)value));

	internal static double Bits(uint value) => BitConverter.UInt32BitsToSingle(value);

	/// <summary>A deleting destructor: runs <paramref name="destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	internal static void DeletingDestroy(uint instance, uint flags, Action<uint> destroy, IFsFieldObjectHost host)
	{
		destroy(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>Allocates <paramref name="size"/> bytes and runs <paramref name="construct"/> on the block when the allocation succeeded.</summary>
	internal static uint Create(int size, Action<uint> construct, IFsFieldObjectHost host)
	{
		uint instance = host.AllocateObject(size);
		if (instance == 0)
		{
			return 0;
		}
		construct(instance);
		return instance;
	}

	/// <summary>Allocates a model archive, loads it from <paramref name="descriptor"/> with <paramref name="mode"/> and stores it in <paramref name="global"/>.</summary>
	internal static uint LoadArchive(uint global, int mode, uint descriptor, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.LoadModel(archive, mode, descriptor, 0, 0, 0);
		}
		memory.WriteUInt32(global, archive);
		return archive;
	}

	/// <summary>Deletes the model archive held in <paramref name="global"/> (flag 1) and clears the global.</summary>
	internal static void ReleaseArchive(uint global, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint archive = memory.ReadUInt32(global);
		if (archive == 0)
		{
			return;
		}
		host.DestroyModel(archive, 1);
		memory.WriteUInt32(global, 0);
	}
}

/// <summary>
/// The area chime slots (vtable <c>0x00B2AF40</c> slots 10 and 12): the sound the area plays at the object and the sprite
/// effect spawned at its light anchor.
/// </summary>
public static class MineAreaChime
{
	/// <summary>The offset of the position vector the sound plays at.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the light anchor vector the sprite spawns at.</summary>
	public const uint AnchorOffset = 0x300;

	/// <summary>The sprite id of the light effect.</summary>
	public const uint LightSprite = 0x8C;

	/// <summary>The largest area id that has a chime entry.</summary>
	public const uint LastArea = 0x1D;

	/// <summary>
	/// The 0x00630CD0 chime (vtable slot 10): plays the sounds the area id selects at the object's position (+0x38), none for
	/// the areas outside the table. Areas 23 to 27 play sound 0x4D5 and then 0x4F9, areas 28 and 29 only 0x4F9.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630CD0)]
	public static void PlayAreaSound(uint instance, IFsFieldObjectHost host)
	{
		uint area = host.GetAreaId();
		if (area > LastArea)
		{
			return;
		}
		uint position = instance + PositionOffset;
		switch (area)
		{
			case 1:
			case 2:
				host.PlaySound(0x432, position, 0, 0);
				break;
			case 3:
			case 4:
			case 5:
				host.PlaySound(0x44B, position, 0, 0);
				break;
			case 6:
			case 7:
				host.PlaySound(0x463, position, 0, 0);
				break;
			case 8:
			case 9:
			case 10:
				host.PlaySound(0x482, position, 0, 0);
				break;
			case 19:
			case 20:
				host.PlaySound(0x495, position, 0, 0);
				break;
			case 21:
			case 22:
				host.PlaySound(0x4AC, position, 0, 0);
				break;
			case >= 23 and <= 27:
				host.PlaySound(0x4D5, position, 0, 0);
				host.PlaySound(0x4F9, position, 0, 0);
				break;
			case 28:
			case 29:
				host.PlaySound(0x4F9, position, 0, 0);
				break;
		}
	}

	/// <summary>The 0x00630DA8 light spawn (vtable slot 12): spawns sprite <see cref="LightSprite"/> at the light anchor (+0x300).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630DA8)]
	public static void SpawnLight(uint instance, IFsFieldObjectHost host) => host.SpawnSprite(instance + AnchorOffset, LightSprite);
}

/// <summary>
/// The mine object of archive entry 7 (vtable <c>0x00B2AE20</c>): a landmine of <c>bm_o_mine.bml</c> whose model entries 7 and 3 it draws,
/// scaled by its setup parameters.
/// </summary>
public static class ZiraiMine7Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2AE20;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C60A4;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C6068;

	/// <summary>The global holding the mine model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EF98;

	/// <summary>The global holding the mode whose value 3 doubles the light scale.</summary>
	public const uint ModeGlobal = 0x00A9CD68;

	/// <summary>The allocation size of the object.</summary>
	public const int Size = 0x384;

	/// <summary>The vtable slot that applies the set data.</summary>
	public const uint SetDataSlot = 0x14;

	/// <summary>The bits of 1.0.</summary>
	public const uint One = 0x3F800000;

	/// <summary>The bits of 0.5.</summary>
	public const uint Half = 0x3F000000;

	/// <summary>The bits of 2.0.</summary>
	public const uint Two = 0x40000000;

	/// <summary>The bits of 60.0, added to the first light offset.</summary>
	public const uint FirstOffset = 0x42700000;

	/// <summary>The bits of 120.0, added to the second light offset.</summary>
	public const uint SecondOffset = 0x42F00000;

	/// <summary>The 0x00630C44 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630C44)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>The 0x00630C68 destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and runs the mine base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630C68)]
	public static void Destroy(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyMineBase(instance);
	}

	/// <summary>The 0x00630DC0 factory (cdecl, one argument): allocates <see cref="Size"/> bytes and constructs the mine with the task list and <paramref name="spawn"/>.</summary>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00630DC0)]
	public static uint Create(uint spawn, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.Create(Size, value => Construct(value, memory.ReadUInt32(FsFieldCommon.TaskListGlobal), spawn, memory, host), host);

	/// <summary>
	/// The 0x00630E3C constructor (thiscall, two arguments): runs the mine base constructor, stores the vtable and type word, applies the
	/// set data (slot 5), copies the position to the anchor triples at +0x2A4, +0x298 and +0x44 and loads the model entries 7 and 3.
	/// It clamps the parameters at +0x84, +0x88 and +0x8C, derives the light scale at +0x360 and the light offsets at +0x354 and +0x358,
	/// and registers the colliders and the entity.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00630E3C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFsFieldObjectHost host)
	{
		host.ConstructMineBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeWordGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SetDataSlot), [spawn]);
		for (uint component = 0; component < 12; component += 4)
		{
			memory.WriteUInt32(instance + 0x2A4 + component, memory.ReadUInt32(instance + 0x38 + component));
		}
		for (uint component = 0; component < 12; component += 4)
		{
			memory.WriteUInt32(instance + 0x298 + component, memory.ReadUInt32(instance + 0x2A4 + component));
		}
		for (uint component = 0; component < 12; component += 4)
		{
			memory.WriteUInt32(instance + 0x44 + component, memory.ReadUInt32(instance + 0x298 + component));
		}
		host.InitializeMineAnchor(instance);
		FsFieldCommon.Write(memory, instance, 0x34, host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 7));
		FsFieldCommon.Write(memory, instance, 0x24, host.GetLoaderTextures(memory.ReadUInt32(ArchiveGlobal), 7));
		FsFieldCommon.Write(memory, instance, 0x37C, host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 3));
		FsFieldCommon.Write(memory, instance, 0x380, host.GetLoaderTextures(memory.ReadUInt32(ArchiveGlobal), 3));
		memory.WriteUInt16(instance + 0x32E, 0);
		int first = unchecked((int)memory.ReadUInt32(instance + 0x84));
		int second = unchecked((int)memory.ReadUInt32(instance + 0x88));
		first = first > 0 ? first : 0;
		memory.WriteUInt32(instance + 0x84, unchecked((uint)first));
		if (second >= 5)
		{
			second = 5;
		}
		second = second > 0 ? second : 0;
		int third = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		memory.WriteUInt32(instance + 0x88, unchecked((uint)second));
		third = third > 0 ? third : 0;
		memory.WriteUInt32(instance + 0x8C, unchecked((uint)third));
		double mode = unchecked((int)memory.ReadUInt32(ModeGlobal));
		double scale = (FsFieldCommon.Bits(One) + mode + mode) * first;
		if (unchecked((int)memory.ReadUInt32(ModeGlobal)) == 3)
		{
			scale *= FsFieldCommon.Bits(Two);
		}
		FsFieldCommon.WriteSingle(memory, instance + 0x360, scale);
		double half = FsFieldCommon.Bits(Half);
		FsFieldCommon.WriteSingle(memory, instance + 0x354, FsFieldCommon.ReadSingle(memory, instance + 0x68) * half + FsFieldCommon.Bits(FirstOffset));
		FsFieldCommon.WriteSingle(memory, instance + 0x358, FsFieldCommon.ReadSingle(memory, instance + 0x6C) * half + FsFieldCommon.Bits(SecondOffset));
		memory.WriteUInt32(instance + 0x35C, unchecked((uint)second));
		host.InitializeMineState(instance);
		memory.WriteUInt16(instance + 0x364, 0xFFFF);
		FsFieldCommon.Write(memory, instance, 0x30, FsFieldCommon.Read(memory, instance, 0x30) | 0x60000000);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.TransformColliders(instance);
		host.RegisterEntity(instance);
		return instance;
	}
}

/// <summary>
/// The monitor object (vtable <c>0x00B2B040</c>, <c>bm_fs_obj_monitor.bml</c> in <c>0x00A8EFEC</c>): four screens, one of which its mode (+0x84)
/// lights, cycling through them while a wipe ramp runs.
/// </summary>
public static class FsMonitorObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2B040;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C60C0;

	/// <summary>The BML descriptor the loader constructs the archive from.</summary>
	public const uint ModelDescriptor = 0x009C60B0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EFEC;

	/// <summary>The global holding the first of the two screen motion players (the second follows at +4).</summary>
	public const uint ScreenPlayersGlobal = 0x00A8EFD8;

	/// <summary>The global holding the wipe ramp step added to +0xCC.</summary>
	public const uint RampStepGlobal = 0x00A8EFD0;

	/// <summary>The global holding the wipe ramp step added to +0xD0.</summary>
	public const uint RampScaleStepGlobal = 0x00A8EFD4;

	/// <summary>The global holding the node word the loader reads from the sixth chain record.</summary>
	public const uint LastNodeWordGlobal = 0x00A8EFE0;

	/// <summary>The global holding the node word the loader reads from the fifth chain record.</summary>
	public const uint FifthNodeWordGlobal = 0x00A8EFE4;

	/// <summary>The global holding the frame source value the update last saw.</summary>
	public const uint LastSourceGlobal = 0x00A8EFE8;

	/// <summary>The global holding the frame source value the update compares against.</summary>
	public const uint SourceGlobal = 0x00A9C4EC;

	/// <summary>The allocation size of the object.</summary>
	public const int Size = 0xD8;

	/// <summary>The offset of the state word.</summary>
	public const uint StateOffset = 0xAC;

	/// <summary>The offset of the screen mode.</summary>
	public const uint ModeOffset = 0x84;

	/// <summary>The offset of the first wipe value.</summary>
	public const uint RampOffset = 0xCC;

	/// <summary>The offset of the second wipe value.</summary>
	public const uint RampScaleOffset = 0xD0;

	/// <summary>The offset of the hold timer.</summary>
	public const uint TimerOffset = 0xD4;

	/// <summary>The vtable slot that applies the set data.</summary>
	public const uint SetDataSlot = 0x14;

	/// <summary>The 0x00631078 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631078)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>The 0x0063109C destructor: stores <see cref="Vtable"/>, then runs the animated map object destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063109C)]
	public static void Destroy(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyObjectBase(instance);
	}

	/// <summary>
	/// The 0x006310EC draw (vtable slot 2): when the in-view check passes, draws the first screen node shifted by the wipe offset, the node
	/// of the mode's screen scaled by the wipe factor (modes 2, 1, 0 and 3 in node order), the node shifted the other way, and brackets the
	/// two screens that have motion players with their start and end calls.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006310EC)]
	public static void Draw(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		if (host.IsInView(instance, FsFieldCommon.Read(memory, instance, 0xC0), FsFieldCommon.Read(memory, instance, 0xC4)) == 0)
		{
			return;
		}
		host.BeginMotion();
		host.PushMatrix();
		host.Translate(instance + 0x38);
		host.RotateY(0, FsFieldCommon.Read(memory, instance, 0x60));
		host.BindTextures(FsFieldCommon.Read(memory, instance, 0x24));
		uint node = memory.ReadUInt32(FsFieldCommon.Read(memory, instance, 0x34) + 0x2C);
		host.PushMatrix();
		host.TranslateComponents(0, FsFieldCommon.Read(memory, instance, RampOffset) ^ 0x80000000, 0, 0);
		host.DrawModel(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.DisableFog();
		node = memory.ReadUInt32(node + 0x30);
		uint mode = FsFieldCommon.Read(memory, instance, ModeOffset);
		if (mode == 2)
		{
			DrawScaled(instance, node, memory, host);
			mode = FsFieldCommon.Read(memory, instance, ModeOffset);
		}
		node = memory.ReadUInt32(node + 0x30);
		if (mode == 1)
		{
			DrawScreen(instance, ScreenPlayersGlobal + 4, node, memory, host);
		}
		host.RestoreFog();
		node = memory.ReadUInt32(node + 0x30);
		host.PushMatrix();
		host.TranslateComponents(0, FsFieldCommon.Read(memory, instance, RampOffset), 0, 0);
		host.DrawModel(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.DisableFog();
		node = memory.ReadUInt32(node + 0x30);
		mode = FsFieldCommon.Read(memory, instance, ModeOffset);
		if (mode == 0)
		{
			DrawScreen(instance, ScreenPlayersGlobal, node, memory, host);
			mode = FsFieldCommon.Read(memory, instance, ModeOffset);
		}
		node = memory.ReadUInt32(node + 0x30);
		if (mode == 3)
		{
			DrawScaled(instance, node, memory, host);
		}
		host.RestoreFog();
		host.PopMatrix();
		host.EndMotion();
	}

	private static void DrawScaled(uint instance, uint node, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint factor = FsFieldCommon.Read(memory, instance, RampScaleOffset);
		host.PushMatrix();
		host.Scale(0, factor, factor, 0x3F800000);
		host.DrawModel(memory.ReadUInt32(node + 4));
		host.PopMatrix();
	}

	private static void DrawScreen(uint instance, uint playerAddress, uint node, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint player = memory.ReadUInt32(playerAddress);
		if (player != 0)
		{
			host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0xC), [1]);
		}
		DrawScaled(instance, node, memory, host);
		player = memory.ReadUInt32(playerAddress);
		if (player != 0)
		{
			host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0x10), []);
		}
	}

	/// <summary>
	/// The 0x006312EC update (vtable slot 1, thiscall): when the frame source (0x00A9C4EC) changed, remembers it and restarts both screen
	/// motion players. It then steps the state: 1 ramps +0xCC and +0xD0 up to 10 and 1, 2 holds for 300 ticks, 3 ramps them back to zero,
	/// and 0 holds for 60 ticks and advances the mode (+0x84) through 0 to 3.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006312EC)]
	public static void Update(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint source = memory.ReadUInt32(SourceGlobal);
		if (source != memory.ReadUInt32(LastSourceGlobal))
		{
			memory.WriteUInt32(LastSourceGlobal, source);
			for (uint offset = 0; offset < 8; offset += 4)
			{
				uint player = memory.ReadUInt32(ScreenPlayersGlobal + offset);
				if (player != 0)
				{
					host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 8), [1, 0]);
				}
			}
		}
		uint state = FsFieldCommon.Read(memory, instance, StateOffset);
		if (state == 1)
		{
			double ramp = FsFieldCommon.ReadSingle(memory, RampStepGlobal) + FsFieldCommon.ReadSingle(memory, instance + RampOffset);
			double scale = FsFieldCommon.ReadSingle(memory, RampScaleStepGlobal) + FsFieldCommon.ReadSingle(memory, instance + RampScaleOffset);
			if (!(ramp >= FsFieldCommon.Bits(0x41200000)))
			{
				FsFieldCommon.WriteSingle(memory, instance + RampScaleOffset, scale);
				FsFieldCommon.WriteSingle(memory, instance + RampOffset, ramp);
			}
			else
			{
				FsFieldCommon.Write(memory, instance, StateOffset, 2);
				FsFieldCommon.Write(memory, instance, RampOffset, 0x41200000);
				FsFieldCommon.Write(memory, instance, RampScaleOffset, 0x3F800000);
			}
		}
		else if (state == 2)
		{
			double timer = FsFieldCommon.Bits(0x3F800000) + FsFieldCommon.ReadSingle(memory, instance + TimerOffset);
			if (!(timer >= FsFieldCommon.Bits(0x43960000)))
			{
				FsFieldCommon.WriteSingle(memory, instance + TimerOffset, timer);
			}
			else
			{
				FsFieldCommon.Write(memory, instance, StateOffset, 3);
				FsFieldCommon.Write(memory, instance, TimerOffset, 0);
			}
		}
		else if (state == 3)
		{
			double ramp = FsFieldCommon.ReadSingle(memory, instance + RampOffset) - FsFieldCommon.ReadSingle(memory, RampStepGlobal);
			double scale = FsFieldCommon.ReadSingle(memory, instance + RampScaleOffset) - FsFieldCommon.ReadSingle(memory, RampScaleStepGlobal);
			if (ramp > 0.0)
			{
				FsFieldCommon.WriteSingle(memory, instance + RampScaleOffset, scale);
				FsFieldCommon.WriteSingle(memory, instance + RampOffset, ramp);
			}
			else
			{
				FsFieldCommon.Write(memory, instance, StateOffset, 0);
				FsFieldCommon.Write(memory, instance, RampScaleOffset, 0);
				FsFieldCommon.Write(memory, instance, RampOffset, 0);
			}
		}
		else
		{
			double timer = FsFieldCommon.Bits(0x3F800000) + FsFieldCommon.ReadSingle(memory, instance + TimerOffset);
			if (!(timer >= FsFieldCommon.Bits(0x42700000)))
			{
				FsFieldCommon.WriteSingle(memory, instance + TimerOffset, timer);
			}
			else
			{
				int mode = unchecked((int)FsFieldCommon.Read(memory, instance, ModeOffset));
				FsFieldCommon.Write(memory, instance, StateOffset, 1);
				mode++;
				FsFieldCommon.Write(memory, instance, TimerOffset, 0);
				FsFieldCommon.Write(memory, instance, ModeOffset, mode >= 4 ? 0 : unchecked((uint)mode));
			}
		}
	}

	/// <summary>The 0x00631490 release: deletes both screen motion players, clears the frame state and deletes the model archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631490)]
	public static void Release(INativeMemory memory, IFsFieldObjectHost host)
	{
		for (uint offset = 0; offset < 8; offset += 4)
		{
			uint player = memory.ReadUInt32(ScreenPlayersGlobal + offset);
			if (player != 0)
			{
				host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player)), [1]);
				memory.WriteUInt32(ScreenPlayersGlobal + offset, 0);
			}
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(LastSourceGlobal, 0);
		memory.WriteUInt32(LastNodeWordGlobal, 0);
		memory.WriteUInt32(FifthNodeWordGlobal, 0);
		if (archive != 0)
		{
			host.DestroyModel(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The 0x006314EC factory (cdecl, one argument): allocates <see cref="Size"/> bytes and constructs the monitor with
	/// <paramref name="spawn"/>.
	/// </summary>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x006314EC)]
	public static uint Create(uint spawn, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.Create(Size, value => Construct(value, spawn, memory, host), host);

	/// <summary>
	/// The 0x00631564 constructor (thiscall, one argument): runs the animated map object constructor under the task list, stores the vtable
	/// and type word, applies the set data (slot 5) and takes the model and textures of archive entry 0. It sets the view ranges 500 and 15,
	/// bit 30 of the flags, clears the state and wipe values and clamps the mode to 0 to 3.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00631564)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, IFsFieldObjectHost host)
	{
		host.ConstructObjectBase(instance, memory.ReadUInt32(FsFieldCommon.TaskListGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeWordGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SetDataSlot), [spawn]);
		FsFieldCommon.Write(memory, instance, 0x34, host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 0));
		FsFieldCommon.Write(memory, instance, 0x24, host.GetLoaderTextures(memory.ReadUInt32(ArchiveGlobal), 0));
		FsFieldCommon.Write(memory, instance, 0xC0, 0x43FA0000);
		FsFieldCommon.Write(memory, instance, 0xC4, 0x41700000);
		FsFieldCommon.Write(memory, instance, 0x30, FsFieldCommon.Read(memory, instance, 0x30) | 0x40000000);
		int mode = unchecked((int)FsFieldCommon.Read(memory, instance, ModeOffset));
		FsFieldCommon.Write(memory, instance, StateOffset, 0);
		FsFieldCommon.Write(memory, instance, RampOffset, 0);
		FsFieldCommon.Write(memory, instance, RampScaleOffset, 0);
		FsFieldCommon.Write(memory, instance, TimerOffset, 0);
		if (mode < 0)
		{
			FsFieldCommon.Write(memory, instance, ModeOffset, 0);
		}
		else if (mode >= 4)
		{
			FsFieldCommon.Write(memory, instance, ModeOffset, 3);
		}
		return instance;
	}

	/// <summary>The 0x00631668 initializer: stores the wipe ramp steps (2/3 and 1/15 as floats) in <see cref="RampStepGlobal"/> and <see cref="RampScaleStepGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00631668)]
	public static void InitializeConstants(INativeMemory memory)
	{
		memory.WriteUInt32(RampStepGlobal, 0x3F2AAAAB);
		memory.WriteUInt32(RampScaleStepGlobal, 0x3D888889);
	}

	/// <summary>
	/// The 0x00631680 archive loader: allocates and loads the monitor archive, stores it in <see cref="ArchiveGlobal"/>, records two node words
	/// from its parts chain and creates the screen motion players of the fifth and sixth chain nodes. It then clears the frame state.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The second motion player (the original's <c>eax</c>).</returns>
	[Original(0x00631680)]
	public static uint LoadArchive(INativeMemory memory, IFsFieldObjectHost host)
	{
		FsFieldCommon.LoadArchive(ArchiveGlobal, 1, ModelDescriptor, memory, host);
		uint parts = memory.ReadUInt32(memory.ReadUInt32(ArchiveGlobal) + FsFieldCommon.PartsOffset);
		uint node = memory.ReadUInt32(parts + 8);
		node = memory.ReadUInt32(node + 0x2C);
		node = memory.ReadUInt32(node + 0x30);
		node = memory.ReadUInt32(node + 0x30);
		uint fifth = node;
		uint word = memory.ReadUInt32(fifth + 4);
		uint sixth = memory.ReadUInt32(memory.ReadUInt32(fifth + 0x30) + 0x30);
		memory.WriteUInt32(FifthNodeWordGlobal, word);
		memory.WriteUInt32(LastNodeWordGlobal, memory.ReadUInt32(sixth + 4));
		memory.WriteUInt32(ScreenPlayersGlobal, 0);
		memory.WriteUInt32(ScreenPlayersGlobal + 4, 0);
		memory.WriteUInt32(ScreenPlayersGlobal + 4, host.CreateMotionPlayer(1, fifth, 1));
		uint second = host.CreateMotionPlayer(1, memory.ReadUInt32(memory.ReadUInt32(fifth + 0x30) + 0x30), 1);
		memory.WriteUInt32(ScreenPlayersGlobal, second);
		memory.WriteUInt32(LastSourceGlobal, 0);
		return second;
	}
}

/// <summary>
/// The sekihi object (vtable <c>0x00B2B110</c>, <c>bm_fs_obj_o_sekihi01.bml</c> in <c>0x00A8EFF8</c>): a capsule object that draws the three chunk
/// models of its archive.
/// </summary>
public static class FsSekihiObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2B110;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C60E4;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C60E8;

	/// <summary>The BML descriptor the loader constructs the archive from.</summary>
	public const uint ModelDescriptor = 0x009C60D4;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EFF8;

	/// <summary>The allocation size of the object.</summary>
	public const int Size = 0xE4;

	/// <summary>The vtable slot that applies the set data.</summary>
	public const uint SetDataSlot = 0x14;

	/// <summary>The 0x0063178C deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063178C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>The 0x006317B0 destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and runs the capsule base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006317B0)]
	public static void Destroy(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyCapsuleBase(instance);
	}

	/// <summary>
	/// The 0x00631818 draw (vtable slot 2): when the in-view check returns 1, binds the textures, draws chunk models 2 and 1 and then 0 of the
	/// archive at the object's position and angle, the first of them with fog on.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631818)]
	public static void Draw(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		if (host.IsInView(instance, FsFieldCommon.Read(memory, instance, 0xC0), FsFieldCommon.Read(memory, instance, 0xC4)) != 1)
		{
			return;
		}
		host.BindTextures(FsFieldCommon.Read(memory, instance, 0x24));
		host.PushMatrix();
		host.Translate(instance + 0x38);
		host.RotateY(0, FsFieldCommon.Read(memory, instance, 0x60));
		host.DrawChunkModel(host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 2));
		host.DisableFog();
		host.DrawChunkModel(host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 1));
		host.DrawChunkModel(host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 0));
		host.RestoreFog();
		host.PopMatrix();
	}

	/// <summary>The 0x006318A4 release: deletes the model archive and clears <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006318A4)]
	public static void ReleaseArchive(INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.ReleaseArchive(ArchiveGlobal, memory, host);

	/// <summary>The 0x006318C4 factory (cdecl, one argument): allocates <see cref="Size"/> bytes and constructs the object with the task list and <paramref name="spawn"/>.</summary>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x006318C4)]
	public static uint Create(uint spawn, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.Create(Size, value => Construct(value, memory.ReadUInt32(FsFieldCommon.TaskListGlobal), spawn, memory, host), host);

	/// <summary>
	/// The 0x00631940 constructor (thiscall, two arguments): runs the capsule base constructor, stores the vtable and type word, applies the set data
	/// (slot 5), takes the model and textures of archive entry 2, initializes the colliders, registers the entity and decodes the capsule mode.
	/// It sets the view ranges 500 and 50.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00631940)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFsFieldObjectHost host)
	{
		host.ConstructCapsuleBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeWordGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SetDataSlot), [spawn]);
		FsFieldCommon.Write(memory, instance, 0x34, host.GetLoaderModel(memory.ReadUInt32(ArchiveGlobal), 2));
		FsFieldCommon.Write(memory, instance, 0x24, host.GetLoaderTextures(memory.ReadUInt32(ArchiveGlobal), 2));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.TransformColliders(instance);
		host.RegisterEntity(instance);
		host.SetupCapsuleMode(instance);
		FsFieldCommon.Write(memory, instance, 0xC0, 0x43FA0000);
		FsFieldCommon.Write(memory, instance, 0xC4, 0x42480000);
		return instance;
	}

	/// <summary>The 0x00631A0C archive loader: allocates and loads the sekihi archive (mode 5) and stores it, or zero, in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The stored archive (the original's <c>eax</c>).</returns>
	[Original(0x00631A0C)]
	public static uint LoadArchive(INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.LoadArchive(ArchiveGlobal, 5, ModelDescriptor, memory, host);
}

/// <summary>
/// The monument object (vtable <c>0x00B2B200</c>, archive in <c>0x00A8F010</c>): a capsule-style object that shakes and glows while its script
/// state runs, plays an area sound and keeps a tracked effect.
/// </summary>
public static class FsMonumentObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2B200;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C615C;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C6160;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F010;

	/// <summary>The global the draw saves the render flags in.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The render flags global the draw sets bit 5 of.</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>The default color record the draw restores.</summary>
	public const uint DefaultColor = 0x009FF9B0;

	/// <summary>The global holding the table of two-word player state entries.</summary>
	public const uint StateTableGlobal = 0x00AB02BC;

	/// <summary>The global the constructor compares with 1 before it asks for the session kind.</summary>
	public const uint SessionGlobal = 0x009F9860;

	/// <summary>The allocation size of the object.</summary>
	public const int Size = 0xF0;

	/// <summary>The offset of the state word (1 idle, 2 accepted).</summary>
	public const uint StateOffset = 0xAC;

	/// <summary>The offset of the shake mode (1: shaking).</summary>
	public const uint ShakeOffset = 0xC8;

	/// <summary>The offset of the glow direction (0 rising, otherwise falling).</summary>
	public const uint GlowDirectionOffset = 0xCC;

	/// <summary>The offset of the sound id the accepted state plays.</summary>
	public const uint SoundOffset = 0xD4;

	/// <summary>The offset of the glow color record (four floats).</summary>
	public const uint ColorOffset = 0xD8;

	/// <summary>The offset of the tracked effect.</summary>
	public const uint EffectOffset = 0xE8;

	/// <summary>The offset of the in-view result.</summary>
	public const uint ViewResultOffset = 0xEC;

	/// <summary>The vtable slot that applies the set data.</summary>
	public const uint SetDataSlot = 0x14;

	/// <summary>The 0x00631A90 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631A90)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>
	/// The 0x00631AB4 destructor: stores <see cref="Vtable"/>, releases the tracked effect, unregisters the entity, releases the colliders and
	/// runs the animated map object destructor.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631AB4)]
	public static void Destroy(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint effect = FsFieldCommon.Read(memory, instance, EffectOffset);
		memory.WriteUInt32(instance, Vtable);
		host.ReleaseEffect(effect);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyObjectBase(instance);
	}

	/// <summary>
	/// The 0x00631B2C draw (vtable slot 2): stores the in-view result at +0xEC and, when it is 1, draws the model record at +0x34, first shaking the
	/// object by random offsets (+0x68 and +0x70) when the shake mode is 1. In that mode it also steps the glow value (+0xD8) up or down between
	/// -1 and 0 and draws the record's child node a second time under the glow color.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631B2C)]
	public static void Draw(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint view = host.IsInView(instance, FsFieldCommon.Read(memory, instance, 0xC0), FsFieldCommon.Read(memory, instance, 0xC4));
		FsFieldCommon.Write(memory, instance, ViewResultOffset, view);
		if (view != 1)
		{
			return;
		}
		host.PushMatrix();
		if (FsFieldCommon.Read(memory, instance, ShakeOffset) == 1)
		{
			FsFieldCommon.WriteSingle(memory, instance + 0x68, Shake(host.Random()));
			FsFieldCommon.WriteSingle(memory, instance + 0x70, Shake(host.Random()));
			host.Translate(instance + 0x68);
		}
		host.Translate(instance + 0x38);
		host.RotateY(0, FsFieldCommon.Read(memory, instance, 0x60));
		host.BindTextures(FsFieldCommon.Read(memory, instance, 0x24));
		uint record = FsFieldCommon.Read(memory, instance, 0x34);
		host.Translate(record + 8);
		host.DrawModel(memory.ReadUInt32(record + 4));
		if (FsFieldCommon.Read(memory, instance, ShakeOffset) != 1)
		{
			host.PopMatrix();
			return;
		}
		if (FsFieldCommon.Read(memory, instance, GlowDirectionOffset) != 0)
		{
			double glow = FsFieldCommon.Bits(0x3D4CCCCD) + FsFieldCommon.ReadSingle(memory, instance + ColorOffset);
			if (!(glow >= 0.0))
			{
				FsFieldCommon.WriteSingle(memory, instance + ColorOffset, glow);
			}
			else
			{
				FsFieldCommon.Write(memory, instance, GlowDirectionOffset, 0);
				FsFieldCommon.Write(memory, instance, ColorOffset, 0);
			}
		}
		else
		{
			double glow = FsFieldCommon.ReadSingle(memory, instance + ColorOffset) - FsFieldCommon.Bits(0x3D4CCCCD);
			if (glow > FsFieldCommon.Bits(0xBF800000))
			{
				FsFieldCommon.WriteSingle(memory, instance + ColorOffset, glow);
			}
			else
			{
				FsFieldCommon.Write(memory, instance, GlowDirectionOffset, 1);
				FsFieldCommon.Write(memory, instance, ColorOffset, 0xBF800000);
			}
		}
		uint child = memory.ReadUInt32(record + 0x2C);
		host.PushMatrix();
		host.TranslateComponents(0, memory.ReadUInt32(child + 8), memory.ReadUInt32(child + 0xC), memory.ReadUInt32(child + 0x10));
		host.DisableFog();
		uint flags = memory.ReadUInt32(RenderFlags);
		memory.WriteUInt32(SavedRenderFlags, flags);
		memory.WriteUInt32(RenderFlags, flags | 0x20);
		host.SetColor(instance + ColorOffset);
		host.DrawModel(memory.ReadUInt32(child + 4));
		host.SetColor(DefaultColor);
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
		host.RestoreFog();
		host.PopMatrix();
		host.PopMatrix();
	}

	private static double Shake(int random) =>
		(double)random / FsFieldCommon.Bits(0x47000000) * FsFieldCommon.Bits(0x3DCCCCCD) + FsFieldCommon.Bits(0xBD4CCCCD);

	/// <summary>
	/// The 0x00631CDC update (vtable slot 1, thiscall): in state 1 it shows the label (-1) when the build mode is not 1 and the in-view result is 1,
	/// then finishes the tracked effect. In state 2 it plays the sound at +0xD4; in any other state it enters state 1 and finishes the effect.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631CDC)]
	public static void Update(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint state = FsFieldCommon.Read(memory, instance, StateOffset);
		if (state == 1)
		{
			if (host.GetBuildMode() != 1 && FsFieldCommon.Read(memory, instance, ViewResultOffset) == 1)
			{
				host.ShowLabel(instance, -1);
			}
			FinishEffect(instance, memory, host);
		}
		else if (state == 2)
		{
			host.PlayOwnedSound(FsFieldCommon.Read(memory, instance, SoundOffset), instance, instance + 0x38, 0, 0);
		}
		else
		{
			uint effect = FsFieldCommon.Read(memory, instance, EffectOffset);
			FsFieldCommon.Write(memory, instance, StateOffset, 1);
			if (effect != 0)
			{
				host.FinishEffect(effect);
			}
		}
	}

	private static void FinishEffect(uint instance, INativeMemory memory, IFsFieldObjectHost host)
	{
		uint effect = FsFieldCommon.Read(memory, instance, EffectOffset);
		if (effect != 0)
		{
			host.FinishEffect(effect);
		}
	}

	/// <summary>
	/// The 0x00631D58 accept step (vtable slot 11, one argument): in state 1 and with the player of the slot (low word of <paramref name="slot"/>)
	/// present, enters state 2, queues the player's action 0xC at the angle to the object and stores the state in the low word of the player
	/// state table entry of the set data id (0 to 0xB9F), sending the entry as a record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The player slot argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631D58)]
	public static void AcceptPlayer(uint instance, uint slot, INativeMemory memory, IFsFieldObjectHost host)
	{
		if (FsFieldCommon.Read(memory, instance, StateOffset) != 1)
		{
			return;
		}
		uint player = host.GetPlayer((ushort)slot);
		if (player == 0)
		{
			return;
		}
		FsFieldCommon.Write(memory, instance, StateOffset, 2);
		host.QueuePlayerAction(player, 0xC, host.AngleBetween(player + 0x38, instance + 0x38));
		uint record = FsFieldCommon.Read(memory, instance, 0x80);
		if (record == 0)
		{
			return;
		}
		int id = unchecked((short)memory.ReadUInt16(record + 4));
		if (id < 0 || id > 0xB9F)
		{
			return;
		}
		uint entry = memory.ReadUInt32(StateTableGlobal) + (uint)id * 4;
		ushort high = memory.ReadUInt16(entry + 2);
		ushort low = (ushort)FsFieldCommon.Read(memory, instance, StateOffset);
		memory.WriteUInt16(entry, low);
		memory.WriteUInt16(entry + 2, high);
		host.SendStateRecord(instance, [(byte)low, (byte)(low >> 8), (byte)high, (byte)(high >> 8)]);
	}

	/// <summary>The 0x00631E18 release: deletes the model archive and clears <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00631E18)]
	public static void ReleaseArchive(INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.ReleaseArchive(ArchiveGlobal, memory, host);

	/// <summary>The 0x00631E38 factory (cdecl, one argument): allocates <see cref="Size"/> bytes and constructs the object with the task list and <paramref name="spawn"/>.</summary>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00631E38)]
	public static uint Create(uint spawn, INativeMemory memory, IFsFieldObjectHost host) =>
		FsFieldCommon.Create(Size, value => Construct(value, memory.ReadUInt32(FsFieldCommon.TaskListGlobal), spawn, memory, host), host);

	/// <summary>
	/// The 0x00631EB4 constructor (thiscall, two arguments): runs the animated map object constructor, stores the vtable and type word, applies the
	/// set data (slot 5), takes the model and textures from the archive's parts record, initializes the colliders and registers the entity.
	/// It picks the sound by area (4, 7 or other), starts idle and spawns the tracked effect 0x7F at the position.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00631EB4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFsFieldObjectHost host)
	{
		host.ConstructObjectBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeWordGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SetDataSlot), [spawn]);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		FsFieldCommon.Write(memory, instance, 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + FsFieldCommon.PartsOffset) + 8));
		FsFieldCommon.Write(memory, instance, 0x24, memory.ReadUInt32(memory.ReadUInt32(archive + FsFieldCommon.PartsOffset) + 0xC));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.TransformColliders(instance);
		host.RegisterEntity(instance);
		uint area = host.GetAreaId();
		if (area == 4)
		{
			FsFieldCommon.Write(memory, instance, 0xD0, 0x2D);
			FsFieldCommon.Write(memory, instance, SoundOffset, 0x451);
		}
		else if (area == 7)
		{
			FsFieldCommon.Write(memory, instance, 0xD0, 0x2E);
			FsFieldCommon.Write(memory, instance, SoundOffset, 0x468);
		}
		else
		{
			FsFieldCommon.Write(memory, instance, 0xD0, 0x2C);
			FsFieldCommon.Write(memory, instance, SoundOffset, 0x43A);
		}
		FsFieldCommon.Write(memory, instance, 0x98, 3);
		FsFieldCommon.Write(memory, instance, 0xC0, 0x43FA0000);
		FsFieldCommon.Write(memory, instance, StateOffset, 0);
		FsFieldCommon.Write(memory, instance, ShakeOffset, 0);
		FsFieldCommon.Write(memory, instance, GlowDirectionOffset, 0);
		FsFieldCommon.Write(memory, instance, 0xC4, 0x42480000);
		FsFieldCommon.Write(memory, instance, ColorOffset, 0);
		FsFieldCommon.Write(memory, instance, 0xDC, 0);
		FsFieldCommon.Write(memory, instance, 0xE0, 0);
		FsFieldCommon.Write(memory, instance, 0xE4, 0);
		uint effect = host.SpawnTrackedEffect(instance + 0x38, 0x7F);
		FsFieldCommon.Write(memory, instance, ViewResultOffset, 1);
		FsFieldCommon.Write(memory, instance, EffectOffset, effect);
		if (memory.ReadUInt32(SessionGlobal) == 1 && host.GetSessionKind() == 1)
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		}
		return instance;
	}
}
