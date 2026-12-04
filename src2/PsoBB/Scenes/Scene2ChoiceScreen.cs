using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the shared screen state 8 at 0x0040D870..0x0040DC18 calls.</summary>
public interface IScene2ChoiceScreenHost : INativeObjectHost
{
	/// <summary>0x7A6198: stores the scene parameter (cdecl).</summary>
	void SetSceneParameter(uint value);

	/// <summary>0x4010B0: constructs the 0x24-byte window element under an owner (thiscall, ret 4).</summary>
	void ConstructWindowElement(uint element, uint owner);

	/// <summary>0x4012CC: constructs the 0x28-byte window cursor under an owner (thiscall, ret 4).</summary>
	void ConstructWindowCursor(uint cursor, uint owner);

	/// <summary>0x410934: constructs the 0x24-byte task of vtable <c>0xAF2E88</c> under an owner (thiscall, ret 4).</summary>
	void ConstructVtableAF2E88(uint instance, uint owner);

	/// <summary>0x415154: constructs the 0x240-byte task of vtable <c>0xAF3500</c> under an owner with a value (thiscall, ret 8).</summary>
	void ConstructVtableAF3500(uint instance, uint owner, int value);

	/// <summary>0x41571C: constructs the 0x9C-byte task of vtable <c>0xAF3538</c> under an owner (thiscall, ret 4).</summary>
	void ConstructVtableAF3538(uint instance, uint owner);

	/// <summary>0x412F2C: constructs the 0xE0-byte task of vtable <c>0xAF3280</c> from an owner, a record and an index (thiscall, ret 12).</summary>
	void ConstructVtableAF3280(uint instance, uint owner, uint record, int index);

	/// <summary>0x412354: constructs the 0x204-byte menu of vtable <c>0xAF3158</c> (thiscall owner, two tables, flags; ret 16).</summary>
	void ConstructMenu(uint menu, uint owner, uint positions, uint layout, int flags);

	/// <summary>0x412094: adds a menu item at the (x, y) float pair <paramref name="position"/> (thiscall on the menu, ret 4).</summary>
	void AddMenuItem(uint menu, uint position);

	/// <summary>0x40B72C: constructs the 0x44-byte label of vtable <c>0xAF2810</c> under an owner (thiscall, ret 4).</summary>
	void ConstructLabel(uint label, uint owner);

	/// <summary>0x40B7B4: sets the text of one label line (thiscall on the label, line, text; ret 8).</summary>
	void SetLabelText(uint label, int line, uint text);

	/// <summary>0x792FE8: looks up a message by group and id (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x4088B8: creates a 0x2C-byte child task of the given type under the parent (cdecl parent, type, flags).</summary>
	uint CreateChild(uint parent, int type, int flags);

	/// <summary>0x81E1F4: switches the camera to mode 9 at the origin, looking along (0, 0, -100) (cdecl).</summary>
	void ResetCamera();

	/// <summary>0x40E220: whether the button mask is pressed or repeating on the pad at <c>0xAAE89C</c> (cdecl mask).</summary>
	int IsPressedOrRepeating(uint mask);

	/// <summary>0x814298: plays a sound (cdecl id, position, offset, flags).</summary>
	void PlaySound(int sound, uint position, int offset, int flags);

	/// <summary>0x7A60DC: requests a transition to a scene (cdecl).</summary>
	void RequestScene(uint scene);

	/// <summary>0x8215A0: selects shared screen state 6 (cdecl).</summary>
	void SelectLobbyScreenState();

	/// <summary>0x81E1D4: selects shared screen state 5 (cdecl).</summary>
	void SelectScreenState5();

	/// <summary>0x821560: selects shared screen state 3 (cdecl).</summary>
	void SelectScreenState3();
}

/// <summary>
/// Shared screen state 8 (vtable <c>0xAF2BA0</c>, 0x24 bytes): a three-entry menu (+0x1C) with a caption label (+0x20)
/// whose second line follows the menu selection (messages 0x2F, 1..3).
/// </summary>
public static class Scene2ChoiceScreen
{
	/// <summary>The screen's vtable.</summary>
	public const uint Vtable = 0x00AF2BA0;

	/// <summary>The global whose dword the constructor copies to +4.</summary>
	public const uint Tag = 0x009A3178;

	/// <summary>The global the destructor clears.</summary>
	public const uint Held = 0x00A3AE18;

	/// <summary>The menu selection the caption shows.</summary>
	public const uint ShownSelection = 0x00A3AE1C;

	/// <summary>The cancel button mask.</summary>
	public const uint CancelMask = 0x00A0F678;

	/// <summary>The records the three 0xAF3280 tasks are built from (12 bytes each).</summary>
	public const uint TaskRecords = 0x009A3154;

	/// <summary>The menu item positions (three (x, y) float pairs).</summary>
	public const uint ItemPositions = 0x008FA208;

	/// <summary>The menu layout table.</summary>
	public const uint MenuLayout = 0x008FA220;

	/// <summary>The menu (+0x1C).</summary>
	public const uint Menu = 0x1C;

	/// <summary>The caption label (+0x20).</summary>
	public const uint Label = 0x20;

	/// <summary>The message group of the caption texts.</summary>
	public const int MessageGroup = 0x2F;

	/// <summary>The sound the cancel button plays.</summary>
	public const int CancelSound = 0x585;

	/// <summary>The deleting destructor.</summary>
	[Original(0x0040D870)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IScene2ChoiceScreenHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The destructor: stores the vtable, clears <c>0xA3AE18</c>, then runs the base destructor.</summary>
	[Original(0x0040D894)]
	public static void Destroy(uint instance, INativeMemory memory, IScene2ChoiceScreenHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(Held, 0);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The constructor (thiscall, ret 4): sets scene parameter 2, builds the window element, cursor, panels, three
	/// record tasks, the menu with three items and the caption label, then a type-10 child task.
	/// </summary>
	[Original(0x0040D8EC)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IScene2ChoiceScreenHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		host.SetSceneParameter(2);
		memory.WriteUInt32(ShownSelection, 0);
		uint created = host.Allocate(0x24);
		if (created != 0)
			host.ConstructWindowElement(created, instance);
		created = host.Allocate(0x28);
		if (created != 0)
			host.ConstructWindowCursor(created, instance);
		created = host.Allocate(0x24);
		if (created != 0)
			host.ConstructVtableAF2E88(created, instance);
		created = host.Allocate(0x240);
		if (created != 0)
			host.ConstructVtableAF3500(created, instance, 4);
		created = host.Allocate(0x9C);
		if (created != 0)
			host.ConstructVtableAF3538(created, instance);
		for (int index = 0; index < 3; index++)
		{
			created = host.Allocate(0xE0);
			if (created != 0)
				host.ConstructVtableAF3280(created, instance, TaskRecords + 12 * (uint)index, 0x12 + index);
		}

		uint menu = host.Allocate(0x204);
		if (menu != 0)
			host.ConstructMenu(menu, instance, ItemPositions, MenuLayout, 0);
		memory.WriteUInt32(instance + Menu, menu);
		for (uint index = 0; index < 3; index++)
			host.AddMenuItem(memory.ReadUInt32(instance + Menu), ItemPositions + 8 * index);
		uint label = host.Allocate(0x44);
		if (label != 0)
			host.ConstructLabel(label, instance);
		memory.WriteUInt32(instance + Label, label);
		uint text = host.GetMessage(MessageGroup, 0);
		host.SetLabelText(memory.ReadUInt32(instance + Label), 0, text);
		text = host.GetMessage(MessageGroup, 1);
		host.SetLabelText(memory.ReadUInt32(instance + Label), 1, text);
		host.CreateChild(instance, 10, 0);
		return instance;
	}

	/// <summary>
	/// The step: cancel plays sound 0x585 and requests scene 2; otherwise the caption follows a changed selection, and a
	/// decided menu (+0x4C == 1) selects screen state 6, 5 or 3 for entries 0, 1 and 2.
	/// </summary>
	[Original(0x0040DC18)]
	public static void Step(uint instance, INativeMemory memory, IScene2ChoiceScreenHost host)
	{
		host.ResetCamera();
		if (host.IsPressedOrRepeating(memory.ReadUInt32(CancelMask)) != 0)
		{
			host.PlaySound(CancelSound, 0, 0, 0);
			host.RequestScene(2);
			return;
		}

		uint menu = memory.ReadUInt32(instance + Menu);
		uint selection = memory.ReadUInt32(menu + 0x44);
		if (selection != memory.ReadUInt32(ShownSelection))
		{
			uint text = host.GetMessage(MessageGroup, (int)selection + 1);
			host.SetLabelText(memory.ReadUInt32(instance + Label), 1, text);
			menu = memory.ReadUInt32(instance + Menu);
			selection = memory.ReadUInt32(menu + 0x44);
		}

		uint decided = memory.ReadUInt32(menu + 0x4C);
		memory.WriteUInt32(ShownSelection, selection);
		if (decided != 1)
			return;
		switch (selection)
		{
			case 0: host.SelectLobbyScreenState(); break;
			case 1: host.SelectScreenState5(); break;
			case 2: host.SelectScreenState3(); break;
		}
	}
}
