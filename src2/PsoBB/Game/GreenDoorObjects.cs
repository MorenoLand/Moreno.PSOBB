using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the green switch doors (<c>obj_door_ruins_green.gvm</c> and <c>obj_door_space_green.gvm</c>), built on the
/// sliding field door base; the model, scene, build and debug helpers they use come on top of <see cref="IFieldDoorHost"/>.
/// </summary>
public interface IGreenDoorHost : IFieldDoorHost
{
	/// <summary>0x00619B10: the field door base destructor (thiscall).</summary>
	void DestroyDoorBase(uint instance);

	/// <summary>0x00619DF0: the field door base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructDoorBase(uint instance, uint argument);

	/// <summary>0x00619C10: plays the latch sound of the door (thiscall).</summary>
	void PlayLatchSound(uint instance);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x0078E9B0: finds the node numbered <paramref name="index"/> in a model tree (cdecl, two arguments); zero when there is no model.</summary>
	uint FindNode(uint model, uint index);

	/// <summary>0x0061C84C: the switch mode setup of the first door class (thiscall).</summary>
	void FinishConstruction(uint instance);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModelAtOrigin(uint model);

	/// <summary>0x00829DE0: releases a texture list (list in <c>ecx</c>).</summary>
	void ReleaseTextureList(uint textures);

	/// <summary>0x0082E960: frees the memory of a texture list (cdecl).</summary>
	void FreeTextureListMemory(uint textures);

	/// <summary>
	/// 0x007B5038: sends the switch event of the object (thiscall, one argument, ret 4); the argument points to a four byte record
	/// on the caller's stack holding <paramref name="value"/> and <paramref name="second"/> as words.
	/// </summary>
	void SendSwitchEvent(uint instance, ushort value, ushort second);

	/// <summary>0x007A61A4: the current scene mode (cdecl).</summary>
	uint GetSceneMode();

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x0061CDB0 (cdecl; an empty function in the shipped binary): the debug print of a labelled value.</summary>
	void DebugPrint(uint category, uint format, uint value);

	/// <summary>0x0061CDB0 (cdecl; an empty function in the shipped binary): the debug print of a label with no value.</summary>
	void DebugPrint(uint category, uint format);
}

/// <summary>
/// The code the green switch doors share: the object layout, the switch latch (vtable slot 12), the switch range clamp, and the
/// loader and release of the two globals holding the model archive and its texture list.
/// </summary>
public static class GreenDoor
{
	/// <summary>The offset of the spawn record pointer whose word +4 is the switch event id.</summary>
	public const int SwitchRecordOffset = 0x80;

	/// <summary>The offset of the first switch flag id as the spawn record set it.</summary>
	public const int FirstSwitchOffset = 0x84;

	/// <summary>The offset of the number of switch flags (0 to 4).</summary>
	public const int SwitchCountOffset = 0x88;

	/// <summary>The offset of the signed spawn word that makes the door follow the switch flags directly when not negative.</summary>
	public const int FollowSwitchOffset = 0x8C;

	/// <summary>The offset of the model root.</summary>
	public const int ModelOffset = 0xD4;

	/// <summary>The offset of the first group of four panel nodes.</summary>
	public const int PanelNodesOffset = 0xD8;

	/// <summary>The offset of the second group of four panel nodes.</summary>
	public const int PanelNodes2Offset = 0xE8;

	/// <summary>The offset of the texture list the object draws with when it is unlatched.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the motion.</summary>
	public const int MotionOffset = 0xBC;

	/// <summary>The offset of the float draw range passed to the draw check slot.</summary>
	public const int DrawRangeOffset = 0xC0;

	/// <summary>The offset of the float draw height passed to the draw check slot.</summary>
	public const int DrawHeightOffset = 0xC4;

	/// <summary>The global holding the texture list of the loaded archive.</summary>
	public const uint TexturesGlobal = 0x00A8EC50;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC54;

	/// <summary>The global holding the pointer to the table of two-word switch event records (0xBA0 entries).</summary>
	public const uint SwitchEventTable = 0x00AB02BC;

	/// <summary>The highest switch event id.</summary>
	public const int MaxSwitchEvent = 0xB9F;

	/// <summary>The collider template table of both door classes.</summary>
	public const uint ColliderTable = 0x009C5458;

	/// <summary>The vtable slot that checks the draw range.</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The vtable slot the switch clamp runs to finish a change.</summary>
	public const uint FinishSlot = 0x44;

	/// <summary>The vtable slot that applies the spawn record.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The view margin the renderers check (30).</summary>
	public const float ViewMargin = 30.0f;

	/// <summary>The slide speed the constructors store (0.5).</summary>
	public const uint SlideSpeed = 0x3F000000;

	/// <summary>The model archive size.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The archive record of the ruins door.</summary>
	public const uint RuinsRecord = 0x009C5420;

	/// <summary>The archive record of the space door.</summary>
	public const uint SpaceRecord = 0x009C5440;

	/// <summary>The texture archive name of the ruins door.</summary>
	public const uint RuinsTextures = 0x009311B4;

	/// <summary>The texture archive name of the space door.</summary>
	public const uint SpaceTextures = 0x009311D0;

	/// <summary>The debug print category of the first switch id.</summary>
	public const uint FirstIdCategory = 0x130020;

	/// <summary>The debug print category of the switch count.</summary>
	public const uint SwitchCountCategory = 0x130021;

	/// <summary>The debug print category of the one time note.</summary>
	public const uint OneTimeCategory = 0x130022;

	/// <summary>The debug print format of the first switch id.</summary>
	public const uint FirstIdFormat = 0x009311EC;

	/// <summary>The debug print format of the switch count.</summary>
	public const uint SwitchCountFormat = 0x009311FC;

	/// <summary>The debug print format of the one time note.</summary>
	public const uint OneTimeFormat = 0x00931210;

	/// <summary>The highest value of the first switch id.</summary>
	public const int MaxFirstSwitch = 0xFC;

	/// <summary>The most switch flags a door reads.</summary>
	public const int MaxSwitchCount = 4;

	/// <summary>
	/// The 0x0061FCE0 switch latch (vtable slot 12): mode 1 latches the door; modes 2 and 3 latch it when every switch flag
	/// (0x00816EEC, low byte, ids from +0xC8) is set and unlatch it when one is not (mode 3 only while unlatched, and a
	/// fresh latch also stores the switch event record of the spawn record into the event table); any other mode unlatches it.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061FCE0)]
	public static void UpdateSwitchLatch(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		switch (memory.ReadUInt32(instance + FieldDoor.ModeOffset))
		{
			case 1:
				Latch(instance, memory, host);
				return;
			case 2:
				if (AnySwitchOff(instance, memory, host))
					Unlatch(instance, memory);
				else
					Latch(instance, memory, host);
				return;
			case 3:
				if ((memory.ReadUInt32(instance + FieldDoor.FlagsOffset) & 1) != 0)
					return;
				if (AnySwitchOff(instance, memory, host))
				{
					Unlatch(instance, memory);
					return;
				}
				Latch(instance, memory, host);
				StoreSwitchEvent(instance, memory, host);
				return;
			default:
				Unlatch(instance, memory);
				return;
		}
	}

	/// <summary>
	/// The 0x006203CC switch range clamp (vtable slot 18): limits the first switch id (+0x84) to at most 0xFC and the switch count
	/// (+0x88) to 0 to 4, runs vtable slot 17 and prints the flag id, the count and a one time note to the debug output.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006203CC)]
	public static void ClampSwitchRange(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		int first = unchecked((int)memory.ReadUInt32(instance + FirstSwitchOffset));
		memory.WriteUInt32(instance + FirstSwitchOffset, unchecked((uint)(first >= MaxFirstSwitch ? MaxFirstSwitch : first)));
		int count = unchecked((int)memory.ReadUInt32(instance + SwitchCountOffset));
		if (count <= 0)
			count = 0;
		if (count >= MaxSwitchCount)
			count = MaxSwitchCount;
		uint vtable = memory.ReadUInt32(instance);
		memory.WriteUInt32(instance + SwitchCountOffset, unchecked((uint)count));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + FinishSlot), []);
		host.DebugPrint(FirstIdCategory, FirstIdFormat, memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset));
		host.DebugPrint(SwitchCountCategory, SwitchCountFormat, memory.ReadUInt32(instance + SwitchCountOffset));
		host.DebugPrint(OneTimeCategory, OneTimeFormat);
	}

	/// <summary>
	/// The 0x0061F880 release: releases and frees the texture list global, then deletes the model archive through its deleting
	/// destructor, clearing both globals.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F880)]
	public static void ReleaseResources(INativeMemory memory, IGreenDoorHost host)
	{
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextureList(textures);
			host.FreeTextureListMemory(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The 0x00620450 loader: clears both globals, then builds the model archive and loads its texture archive by area id, the space
	/// door (<see cref="SpaceRecord"/>) in areas 0x15 and 0x16 and the ruins door (<see cref="RuinsRecord"/>) anywhere else.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00620450)]
	public static void LoadResources(INativeMemory memory, IGreenDoorHost host)
	{
		memory.WriteUInt32(ArchiveGlobal, 0);
		memory.WriteUInt32(TexturesGlobal, 0);
		int area = host.GetAreaId();
		bool space = area >= 0x15 && area <= 0x16;
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 5, space ? SpaceRecord : RuinsRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(space ? SpaceTextures : RuinsTextures));
	}

	internal static uint ConstructCommon(uint instance, uint argument, uint record, uint vtable, uint typeWord, ReadOnlySpan<uint> nodes,
		Action finish, INativeMemory memory, IGreenDoorHost host)
	{
		host.ConstructDoorBase(instance, argument);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeWord));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + SpawnSlot), [record]);
		finish();
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + ModelOffset, archive != 0 ? host.GetArchiveModel(archive, 0) : 0);
		archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + TexturesOffset, archive != 0 ? host.GetArchiveTextures(archive, 0) : 0);
		archive = memory.ReadUInt32(ArchiveGlobal);
		uint motion = archive != 0 ? host.GetArchiveMotion(archive, 0) : 0;
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count);
		frames += (memory.ReadUInt32(motion + 4) >> 31) != 0 ? 4294967296.0f : 0.0f;
		frames += -1.0f;
		FieldDoor.WriteSingle(memory, instance + FieldDoor.SlideLimitOffset, (float)frames);
		memory.WriteUInt32(instance + FieldDoor.SlideSpeedOffset, SlideSpeed);
		for (int index = 0; index < nodes.Length; index++)
			memory.WriteUInt32(instance + PanelNodesOffset + (uint)(index * 4), host.FindNode(memory.ReadUInt32(instance + ModelOffset), nodes[index]));
		return instance;
	}

	internal static void Render(uint instance, bool second, INativeMemory memory, IGreenDoorHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [range, height]) != 1)
			return;
		if (host.IsInView(instance, ViewMargin) != 1)
			return;
		uint state = memory.ReadUInt32(instance + FieldDoor.StateOffset);
		if (state == 1 || state == 3 || state == 2)
		{
			host.PushMatrix();
			host.BindTextures(memory.ReadUInt32(TexturesGlobal));
			PlaceAtDoor(instance, memory, host);
			host.DrawPosedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset),
				memory.ReadUInt32(instance + (uint)(state == 2 ? FieldDoor.SlideLimitOffset : FieldDoor.SlideOffset)));
			host.PopMatrix();
			return;
		}
		if (state != 0)
			return;
		uint mode = memory.ReadUInt32(instance + FieldDoor.ModeOffset);
		if (mode != 2 && mode != 3)
		{
			host.PushMatrix();
			host.BindTextures(memory.ReadUInt32(TexturesGlobal));
			PlaceAtDoor(instance, memory, host);
			host.DrawModelAtOrigin(memory.ReadUInt32(instance + ModelOffset));
			host.PopMatrix();
			return;
		}
		Span<int> lit = [1, 1, 1, 1];
		if ((memory.ReadUInt32(instance + FieldDoor.FlagsOffset) & 1) == 0)
		{
			int count = unchecked((int)memory.ReadUInt32(instance + SwitchCountOffset));
			for (int index = 0; index < count; index++)
			{
				ushort flag = unchecked((ushort)(index + memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset)));
				if (index < lit.Length)
					lit[index] = (byte)host.GetSwitchFlag(flag) == 1 ? 1 : 0;
				else
					host.GetSwitchFlag(flag);
			}
		}
		uint model = memory.ReadUInt32(instance + ModelOffset);
		host.PushMatrix();
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		PlaceAtDoor(instance, memory, host);
		if (!second)
		{
			host.DrawModel(memory.ReadUInt32(model + 4));
			host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 4));
		}
		else
		{
			host.TranslateMatrix(model + 8);
			host.PushMatrix();
			uint first = memory.ReadUInt32(model + 0x2C);
			host.TranslateMatrix(first + 8);
			host.DrawModel(memory.ReadUInt32(first + 4));
			host.PopMatrix();
			first = memory.ReadUInt32(model + 0x2C);
			uint next = memory.ReadUInt32(first + 0x30);
			host.TranslateMatrix(next + 8);
			next = memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 0x30);
			host.DrawModel(memory.ReadUInt32(next + 4));
			uint last = memory.ReadUInt32(next + 0x2C);
			host.TranslateMatrix(last + 8);
			host.DrawModel(memory.ReadUInt32(last + 4));
		}
		host.DisableRenderState();
		for (int index = 0; index < 4; index++)
		{
			host.BindTextures(lit[index] == 1 ? memory.ReadUInt32(TexturesGlobal) : memory.ReadUInt32(instance + TexturesOffset));
			DrawNode(memory.ReadUInt32(instance + PanelNodesOffset + (uint)(index * 4)), memory, host);
			DrawNode(memory.ReadUInt32(instance + PanelNodes2Offset + (uint)(index * 4)), memory, host);
		}
		host.RestoreRenderState();
		host.PopMatrix();
	}

	private static void PlaceAtDoor(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		host.TranslateMatrix(instance + FieldDoor.PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + FieldDoor.AngleOffset));
	}

	private static void DrawNode(uint node, INativeMemory memory, IGreenDoorHost host)
	{
		if (node == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(node + 8);
		host.DrawModel(memory.ReadUInt32(node + 4));
		host.PopMatrix();
	}

	private static bool AnySwitchOff(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		bool off = false;
		int count = unchecked((int)memory.ReadUInt32(instance + SwitchCountOffset));
		for (int index = 0; index < count; index++)
		{
			ushort flag = unchecked((ushort)(index + memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset)));
			if ((byte)host.GetSwitchFlag(flag) == 0)
				off = true;
		}
		return off;
	}

	private static void Latch(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		host.PlayLatchSound(instance);
		memory.WriteUInt32(instance + FieldDoor.FlagsOffset, memory.ReadUInt32(instance + FieldDoor.FlagsOffset) | 1);
	}

	private static void Unlatch(uint instance, INativeMemory memory) =>
		memory.WriteUInt32(instance + FieldDoor.FlagsOffset, memory.ReadUInt32(instance + FieldDoor.FlagsOffset) & 0xFFFFFFFE);

	private static bool TryGetEventId(uint instance, INativeMemory memory, out int id)
	{
		uint record = memory.ReadUInt32(instance + SwitchRecordOffset);
		id = record == 0 ? -1 : (short)memory.ReadUInt16(record + 4);
		return id >= 0 && id <= MaxSwitchEvent;
	}

	private static void StoreSwitchEvent(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		if (!TryGetEventId(instance, memory, out int id))
			return;
		uint table = memory.ReadUInt32(SwitchEventTable);
		_ = memory.ReadUInt16(table + (uint)(id * 4));
		ushort second = memory.ReadUInt16(table + (uint)(id * 4) + 2);
		host.SendSwitchEvent(instance, 1, second);
		if (!TryGetEventId(instance, memory, out id))
			return;
		table = memory.ReadUInt32(SwitchEventTable);
		memory.WriteUInt16(table + (uint)(id * 4), 1);
		memory.WriteUInt16(table + (uint)(id * 4) + 2, second);
	}
}

/// <summary>The first green switch door class (vtable <c>0x00B27A20</c>, panel nodes 3, 4, 6, 8, 2, 5, 7 and 9).</summary>
public static class GreenDoorObject1
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B27A20;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint TypeGlobal = 0x009C5450;

	private static readonly uint[] Nodes = [3, 4, 6, 8, 2, 5, 7, 9];

	/// <summary>
	/// The 0x0061F8C4 constructor (thiscall, two arguments): runs the field door constructor, stores <see cref="Vtable"/> and the type word,
	/// applies the spawn record through vtable slot 5, runs the switch mode setup (0x0061C84C), sets up and registers the colliders, takes the
	/// model, textures and motion from the archive global, derives the frame limit (frame count - 1) and finds the eight panel nodes.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0061F8C4)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IGreenDoorHost host) =>
		GreenDoor.ConstructCommon(instance, argument, record, Vtable, TypeGlobal, Nodes, () => host.FinishConstruction(instance), memory, host);

	/// <summary>
	/// The 0x0061FA60 render (vtable slot 2): when the draw check and the view check (margin 30) both return 1, draws the posed model while
	/// the door slides, the plain model when it is closed with no switches, and otherwise the two base models and the eight panels, lit by switch.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061FA60)]
	public static void Render(uint instance, INativeMemory memory, IGreenDoorHost host) => GreenDoor.Render(instance, false, memory, host);
}

/// <summary>The second green switch door class (vtable <c>0x00B27A80</c>, panel nodes 4, 6, 8, 10, 5, 7, 9 and 11).</summary>
public static class GreenDoorObject2
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B27A80;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint TypeGlobal = 0x009C5454;

	private static readonly uint[] Nodes = [4, 6, 8, 10, 5, 7, 9, 11];

	/// <summary>The 0x0061F7F4 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F7F4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGreenDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0061F818 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the field door destructor (0x00619B10).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F818)]
	public static void Destroy(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyDoorBase(instance);
	}

	/// <summary>
	/// The 0x0061FED8 constructor (thiscall, two arguments): the same construction as <see cref="GreenDoorObject1.Construct"/> with this class's
	/// vtable, type word and panel nodes and <see cref="SelectMode"/> as the mode setup.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0061FED8)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IGreenDoorHost host) =>
		GreenDoor.ConstructCommon(instance, argument, record, Vtable, TypeGlobal, Nodes, () => SelectMode(instance, memory, host), memory, host);

	/// <summary>
	/// The 0x00620074 mode setup (vtable slot 17): copies the first switch id (+0x84) to +0xC8 and sets the mode (+0xCC) to 0 above 0x100, 1 below
	/// 0, 2 when the signed word +0x8C is not negative and otherwise 3 in scene mode 11 or build mode 1 and 2 elsewhere. Returns the switch id.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The first switch id.</returns>
	[Original(0x00620074)]
	public static uint SelectMode(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		uint first = memory.ReadUInt32(instance + GreenDoor.FirstSwitchOffset);
		memory.WriteUInt32(instance + FieldDoor.SwitchFlagOffset, first);
		int id = unchecked((int)first);
		if (id > 0x100)
		{
			memory.WriteUInt32(instance + FieldDoor.ModeOffset, 0);
			return first;
		}
		if (id < 0)
		{
			memory.WriteUInt32(instance + FieldDoor.ModeOffset, 1);
			return first;
		}
		if (unchecked((int)memory.ReadUInt32(instance + GreenDoor.FollowSwitchOffset)) >= 0)
		{
			memory.WriteUInt32(instance + FieldDoor.ModeOffset, 2);
			return first;
		}
		bool direct = host.GetSceneMode() == 0xB || host.GetBuildMode() == 1;
		memory.WriteUInt32(instance + FieldDoor.ModeOffset, direct ? 3u : 2u);
		return memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset);
	}

	/// <summary>The 0x006200F8 render (vtable slot 2): the same as <see cref="GreenDoorObject1.Render"/> except that the base models are drawn as a translated chain of three nodes.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006200F8)]
	public static void Render(uint instance, INativeMemory memory, IGreenDoorHost host) => GreenDoor.Render(instance, true, memory, host);
}

internal static class LatchDoorCommon
{
	public static void Destroy(uint instance, uint vtable, INativeMemory memory, IGreenDoorHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		LatchDoorBase.Destroy(instance, memory, host);
	}
}

/// <summary>The base of the latch door classes (vtable <c>0x00B27D40</c>), which wrap the field door destructor.</summary>
public static class LatchDoorBase
{
	/// <summary>The vtable the base destructor stores at +0.</summary>
	public const uint Vtable = 0x00B27D40;

	/// <summary>The 0x006205FC deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006205FC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGreenDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006206AC destructor: stores <see cref="Vtable"/> and runs the field door destructor (0x00619B10).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006206AC)]
	public static void Destroy(uint instance, INativeMemory memory, IGreenDoorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyDoorBase(instance);
	}
}

/// <summary>The latch door class number 1 (vtable <c>0x00B27DA0</c>).</summary>
public static class LatchDoorVariant1
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B27DA0;

	/// <summary>The 0x00620620 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00620620)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGreenDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00620644 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs <see cref="LatchDoorBase.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00620644)]
	public static void Destroy(uint instance, INativeMemory memory, IGreenDoorHost host) =>
		LatchDoorCommon.Destroy(instance, Vtable, memory, host);
}

/// <summary>The latch door class number 2 (vtable <c>0x00B27E00</c>).</summary>
public static class LatchDoorVariant2
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B27E00;

	/// <summary>The 0x006206FC deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006206FC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGreenDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00620720 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs <see cref="LatchDoorBase.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00620720)]
	public static void Destroy(uint instance, INativeMemory memory, IGreenDoorHost host) =>
		LatchDoorCommon.Destroy(instance, Vtable, memory, host);
}

/// <summary>The latch door class number 3 (vtable <c>0x00B27E60</c>).</summary>
public static class LatchDoorVariant3
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B27E60;

	/// <summary>The 0x00620788 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00620788)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGreenDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006207AC destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs <see cref="LatchDoorBase.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006207AC)]
	public static void Destroy(uint instance, INativeMemory memory, IGreenDoorHost host) =>
		LatchDoorCommon.Destroy(instance, Vtable, memory, host);
}

/// <summary>The latch door class number 4 (vtable <c>0x00B27EC0</c>).</summary>
public static class LatchDoorVariant4
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B27EC0;

	/// <summary>The 0x00620814 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00620814)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGreenDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00620838 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs <see cref="LatchDoorBase.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00620838)]
	public static void Destroy(uint instance, INativeMemory memory, IGreenDoorHost host) =>
		LatchDoorCommon.Destroy(instance, Vtable, memory, host);
}
