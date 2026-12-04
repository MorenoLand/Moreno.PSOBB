using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the piece doors: the four-part <c>fs_obj_doorx4</c> doors and the two <c>o_labodoor</c> doors,
/// all built on the sliding door base (vtable <c>0x00B26B40</c>) through the piece door base vtable <c>0x00B27D40</c>.
/// </summary>
public interface IPieceDoorHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments; returns its <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> is set (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00816DD8: sets switch flag <paramref name="flag"/> (cdecl).</summary>
	void SetSwitchFlag(uint flag);

	/// <summary>0x00619C10: plays the door unlatched sound and marker (thiscall).</summary>
	void PlayUnlatchedSound(uint instance);

	/// <summary>0x007B5038: sends the entry event of the object with the four byte record <paramref name="record"/> (thiscall, one pointer argument; the callee only reads the record).</summary>
	void SendEntryEvent(uint instance, uint record);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00835068: starts a model draw (no arguments).</summary>
	void BeginModelDraw();

	/// <summary>0x00835078: ends a model draw (no arguments).</summary>
	void EndModelDraw();

	/// <summary>0x00835090: draws a model node tree (root in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x00835574: draws a model node tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00830DF8: applies the rotation vector at <paramref name="rotation"/> (<c>ecx</c>) with the node's 0x20 flag in <c>edx</c>.</summary>
	void ApplyNodeRotation(uint rotation, uint flag);

	/// <summary>0x00831290: applies the scale vector at <paramref name="scale"/> (<c>ecx</c>).</summary>
	void ApplyNodeScale(uint scale);

	/// <summary>0x00835120: draws the model of one node (model in <c>ecx</c>).</summary>
	void DrawNodeModel(uint model);

	/// <summary>0x0061CDB0: shows an editor field with a label and a value (cdecl, three arguments).</summary>
	void ShowEditorValue(uint id, uint text, uint value);

	/// <summary>0x0061CDB0: shows an editor label (cdecl, two arguments).</summary>
	void ShowEditorLabel(uint id, uint text);

	/// <summary>0x00619DF0: the door base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructBase(uint instance, uint argument);

	/// <summary>0x0061C84C: the construction tail (thiscall).</summary>
	void FinishConstruction(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x005B8610: the model root number <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion number <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetMotion(uint archive, uint index);

	/// <summary>0x0078E9B0: finds the node with number <paramref name="id"/> in a model tree (cdecl, two arguments).</summary>
	uint FindNode(uint model, uint id);

	/// <summary>0x00829DE0: releases the contents of a texture list (thiscall).</summary>
	void ReleaseTextures(uint textures);

	/// <summary>0x0082E960: frees a texture list (cdecl).</summary>
	void FreeTextures(uint textures);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetAreaId();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x005B90D0: registers the textures of a loaded model archive (thiscall).</summary>
	void RegisterArchiveTextures(uint archive);
}

/// <summary>
/// The piece door base (vtable <c>0x00B27D40</c>): a sliding door that draws a tree of model pieces and latches from switch flags.
/// Mode +0xCC runs 1 always latched, 2 and 3 follow the switch flags +0xC8..+0xC8+count; +0xF8 is the piece count.
/// </summary>
public static class PieceDoor
{
	/// <summary>The vtable the piece door constructors store first.</summary>
	public const uint Vtable = 0x00B27D40;

	/// <summary>The model pieces (nodes) the door draws, eight slots from +0xD8; +0xF8 counts the live ones.</summary>
	public const int PiecesOffset = 0xD8;

	/// <summary>The offset of the model root node.</summary>
	public const int ModelOffset = 0xD4;

	/// <summary>The offset of the motion.</summary>
	public const int MotionOffset = 0xBC;

	/// <summary>The offset of the piece count.</summary>
	public const int PieceCountOffset = 0xF8;

	/// <summary>The offset of the piece selector the spawn record fills (clamped to the piece count or the model number).</summary>
	public const int SelectorOffset = 0x88;

	/// <summary>The offset of the clamped editor value.</summary>
	public const int EditorValueOffset = 0x84;

	/// <summary>The offset of the record pointer whose word at +4 is a signed index of the entry table.</summary>
	public const int EntryRecordOffset = 0x80;

	/// <summary>The global table whose words the entry event rewrites.</summary>
	public const uint EntryTable = 0x00AB02BC;

	/// <summary>The largest index of <see cref="EntryTable"/>.</summary>
	public const int EntryTableLast = 0xB9F;

	/// <summary>The vtable slot of the draw range check.</summary>
	public const uint RangeSlot = 0x24;

	/// <summary>The vtable slot of the construction tail.</summary>
	public const uint FinishSlot = 0x44;

	/// <summary>The vtable slot that returns the plain texture list.</summary>
	public const uint PlainTexturesSlot = 0x50;

	/// <summary>The vtable slot that returns the lit texture list.</summary>
	public const uint LitTexturesSlot = 0x54;

	/// <summary>The address of the base vtable's slot 5, which applies the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B27D54;

	/// <summary>The global the constructors copy to +4 first.</summary>
	public const uint TypeNameGlobal = 0x009C5508;

	/// <summary>The collider template table every piece door uses.</summary>
	public const uint ColliderTable = 0x009C551C;

	/// <summary>The node flag: use the lit texture list.</summary>
	public const uint NodeLit = 0x100000;

	/// <summary>The node flag: draw with render state 0x1C off.</summary>
	public const uint NodeNoFog = 0x200000;

	/// <summary>The offset of the draw range passed to the range check.</summary>
	public const int DrawRangeOffset = 0xC0;

	/// <summary>The offset of the draw height passed to the range check.</summary>
	public const int DrawHeightOffset = 0xC4;

	/// <summary>The editor id of the first field.</summary>
	public const uint EditorFirstId = 0x130020;

	/// <summary>The editor id of the second field.</summary>
	public const uint EditorSecondId = 0x130021;

	/// <summary>The editor id of the last label.</summary>
	public const uint EditorLastId = 0x130022;

	/// <summary>The text of the editor's last label.</summary>
	public const uint EditorLastText = 0x00931210;

	private const uint EditorMaximum = 0xFC;

	/// <summary>The raw bits of the slide speed 0.5 every piece door constructor stores.</summary>
	public const uint SlideSpeedBits = 0x3F000000;

	/// <summary>
	/// The 0x006208A0 render (vtable slot 2): after the range check it draws the door model at its slide position,
	/// or the piece tree when the door follows switch flags and is closed.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006208A0)]
	public static void Render(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeSlot), [range, height]) != 1)
			return;
		uint state = memory.ReadUInt32(instance + FieldDoor.StateOffset);
		if (state == 1 || state == 3)
		{
			DrawPosed(instance, memory.ReadUInt32(instance + FieldDoor.SlideOffset), memory, host);
			return;
		}
		if (state == 2)
		{
			DrawPosed(instance, memory.ReadUInt32(instance + FieldDoor.SlideLimitOffset), memory, host);
			return;
		}
		if (state != 0)
			return;
		uint mode = memory.ReadUInt32(instance + FieldDoor.ModeOffset);
		if (mode == 2 || mode == 3)
		{
			RenderPieces(instance, memory, host);
			return;
		}
		host.PushMatrix();
		BindLitTextures(instance, memory, host);
		host.TranslateMatrix(instance + FieldDoor.PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + FieldDoor.AngleOffset));
		host.BeginModelDraw();
		host.DrawModel(memory.ReadUInt32(instance + ModelOffset));
		host.EndModelDraw();
		host.PopMatrix();
	}

	private static void BindLitTextures(uint instance, INativeMemory memory, IPieceDoorHost host) =>
		host.BindTextures(host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + LitTexturesSlot), []));

	private static void DrawPosed(uint instance, uint frame, INativeMemory memory, IPieceDoorHost host)
	{
		host.PushMatrix();
		BindLitTextures(instance, memory, host);
		host.TranslateMatrix(instance + FieldDoor.PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + FieldDoor.AngleOffset));
		host.BeginModelDraw();
		host.DrawPosedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset), frame);
		host.EndModelDraw();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x006209DC piece render: marks the first piece of each pair lit and fog free, shows or hides the second pieces by their
	/// switch flags while the door is unlatched, then draws the node tree from +0xD4.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006209DC)]
	public static void RenderPieces(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		MarkPiece(instance, memory, 0xD8, 0xD8);
		MarkPiece(instance, memory, 0xE8, 0xD8);
		MarkPiece(instance, memory, 0xDC, 0xDC);
		MarkPiece(instance, memory, 0xEC, 0xDC);
		MarkPiece(instance, memory, 0xE0, 0xE0);
		MarkPiece(instance, memory, 0xF0, 0xE0);
		MarkPiece(instance, memory, 0xE4, 0xE4);
		MarkPiece(instance, memory, 0xF4, 0xE4);
		if ((memory.ReadUInt32(instance + FieldDoor.FlagsOffset) & 1) == 0)
		{
			int count = unchecked((int)memory.ReadUInt32(instance + PieceCountOffset));
			if (count > 0)
			{
				for (int index = 0; index < unchecked((int)memory.ReadUInt32(instance + PieceCountOffset)); index++)
				{
					uint flag = unchecked((ushort)(index + memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset)));
					bool on = (byte)host.GetSwitchFlag(flag) == 1;
					SetLit(memory, memory.ReadUInt32(instance + PiecesOffset + (uint)index * 4), on);
					SetLit(memory, memory.ReadUInt32(instance + 0xE8 + (uint)index * 4), on);
				}
			}
		}
		host.PushMatrix();
		host.TranslateMatrix(instance + FieldDoor.PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + FieldDoor.AngleOffset));
		host.BeginModelDraw();
		RenderNode(instance, memory.ReadUInt32(instance + ModelOffset), memory, host);
		host.EndModelDraw();
		host.PopMatrix();
		host.RestoreRenderState();
	}

	private static void MarkPiece(uint instance, INativeMemory memory, uint lit, uint noFog)
	{
		uint piece = memory.ReadUInt32(instance + lit);
		if (piece == 0)
			return;
		memory.WriteUInt32(piece, memory.ReadUInt32(piece) | NodeLit);
		piece = memory.ReadUInt32(instance + noFog);
		memory.WriteUInt32(piece, memory.ReadUInt32(piece) | NodeNoFog);
	}

	private static void SetLit(INativeMemory memory, uint piece, bool lit)
	{
		if (piece == 0)
			return;
		uint flags = memory.ReadUInt32(piece);
		memory.WriteUInt32(piece, lit ? flags | NodeLit : flags & ~NodeLit);
	}

	/// <summary>
	/// The 0x00620C44 node walk (thiscall, one argument, ret 4): draws a node and its siblings, binding the plain or the lit textures
	/// by each node's flags and recursing into the children.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="node">The first node.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00620C44)]
	public static void RenderNode(uint instance, uint node, INativeMemory memory, IPieceDoorHost host)
	{
		do
		{
			uint flags = memory.ReadUInt32(node);
			uint slot = (flags & NodeLit) != 0 ? LitTexturesSlot : PlainTexturesSlot;
			host.BindTextures(host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + slot), []));
			if ((memory.ReadUInt32(node) & NodeNoFog) != 0)
				host.DisableRenderState();
			else
				host.RestoreRenderState();
			host.PushMatrix();
			if ((flags & 1) == 0)
				host.TranslateMatrix(node + 8);
			if ((flags & 2) == 0)
				host.ApplyNodeRotation(node + 0x14, flags & 0x20);
			if ((flags & 4) == 0)
				host.ApplyNodeScale(node + 0x20);
			if ((flags & 8) == 0)
				host.DrawNodeModel(memory.ReadUInt32(node + 4));
			if ((flags & 0x10) == 0)
			{
				uint child = memory.ReadUInt32(node + 0x2C);
				if (child != 0)
					RenderNode(instance, child, memory, host);
			}
			host.PopMatrix();
			node = memory.ReadUInt32(node + 0x30);
		}
		while (node != 0);
	}

	/// <summary>The 0x00620D70 piece count clamp: limits the selector at +0x88 to 0..4 and copies it to the piece count at +0xF8.</summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00620D70)]
	public static void ClampPieceCount(uint instance, INativeMemory memory)
	{
		int count = unchecked((int)memory.ReadUInt32(instance + SelectorOffset));
		if (count <= 0)
			count = 0;
		if (count >= 4)
			count = 4;
		memory.WriteUInt32(instance + SelectorOffset, unchecked((uint)count));
		memory.WriteUInt32(instance + PieceCountOffset, unchecked((uint)count));
	}

	/// <summary>
	/// The 0x00620D04 editor display (vtable slot 0x48): caps +0x84 at 0xFC, runs the construction tail, clamps the piece count and shows the
	/// first id, the switch number and the trailing label.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00620D04)]
	public static void ShowEditorFields(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		CapEditorValue(instance, memory);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + FinishSlot), []);
		ClampPieceCount(instance, memory);
		host.ShowEditorValue(EditorFirstId, 0x009311EC, memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset));
		host.ShowEditorValue(EditorSecondId, 0x009311FC, memory.ReadUInt32(instance + SelectorOffset));
		host.ShowEditorLabel(EditorLastId, EditorLastText);
	}

	internal static void CapEditorValue(uint instance, INativeMemory memory)
	{
		int value = unchecked((int)memory.ReadUInt32(instance + EditorValueOffset));
		if (value >= EditorMaximum)
			value = unchecked((int)EditorMaximum);
		memory.WriteUInt32(instance + EditorValueOffset, unchecked((uint)value));
	}

	/// <summary>
	/// The 0x00620D98 update (vtable slot 0x0C): mode 1 latches at once, modes 2 and 3 latch while every switch flag is set (mode 3 once and
	/// reports the entry), anything else clears the latch.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00620D98)]
	public static void Update(uint instance, INativeMemory memory, IPieceDoorHost host) => UpdateLatch(instance, memory, host);

	internal static void UpdateLatch(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		uint mode = memory.ReadUInt32(instance + FieldDoor.ModeOffset);
		if (mode == 1)
		{
			Latch(instance, memory, host);
			return;
		}
		if (mode == 2)
		{
			if (AnySwitchOff(instance, memory, host))
				Unlatch(instance, memory);
			else
				Latch(instance, memory, host);
			return;
		}
		if (mode != 3)
		{
			Unlatch(instance, memory);
			return;
		}
		if ((memory.ReadUInt32(instance + FieldDoor.FlagsOffset) & 1) != 0)
			return;
		if (AnySwitchOff(instance, memory, host))
		{
			Unlatch(instance, memory);
			return;
		}
		Latch(instance, memory, host);
		ReportEntry(instance, memory, host);
	}

	private static bool AnySwitchOff(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		bool any = false;
		if (unchecked((int)memory.ReadUInt32(instance + PieceCountOffset)) <= 0)
			return false;
		for (int index = 0; index < unchecked((int)memory.ReadUInt32(instance + PieceCountOffset)); index++)
		{
			uint flag = unchecked((ushort)(index + memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset)));
			if ((byte)host.GetSwitchFlag(flag) == 0)
				any = true;
		}
		return any;
	}

	private static void Latch(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		host.PlayUnlatchedSound(instance);
		memory.WriteUInt32(instance + FieldDoor.FlagsOffset, memory.ReadUInt32(instance + FieldDoor.FlagsOffset) | 1);
	}

	private static void Unlatch(uint instance, INativeMemory memory) =>
		memory.WriteUInt32(instance + FieldDoor.FlagsOffset, memory.ReadUInt32(instance + FieldDoor.FlagsOffset) & 0xFFFFFFFE);

	private static bool TryReadEntryIndex(uint instance, INativeMemory memory, out int index)
	{
		index = 0;
		uint record = memory.ReadUInt32(instance + EntryRecordOffset);
		if (record == 0)
			return false;
		index = (short)memory.ReadUInt16(record + 4);
		return index >= 0 && index <= EntryTableLast;
	}

	private static void ReportEntry(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		if (!TryReadEntryIndex(instance, memory, out int index))
			return;
		uint table = memory.ReadUInt32(EntryTable);
		ushort second = memory.ReadUInt16(table + (uint)index * 4 + 2);
		host.SendEntryEvent(instance, 1u | (uint)second << 16);
		if (!TryReadEntryIndex(instance, memory, out index))
			return;
		table = memory.ReadUInt32(EntryTable);
		memory.WriteUInt16(table + (uint)index * 4, 1);
		memory.WriteUInt16(table + (uint)index * 4 + 2, second);
	}

	/// <summary>The constructor head every piece door shares: the base constructor, the base vtable, the spawn record and zeroed pieces, then the door's own vtable and colliders.</summary>
	internal static void ConstructHead(uint instance, uint argument, uint record, uint vtable, uint typeGlobal, INativeMemory memory, IPieceDoorHost host)
	{
		host.ConstructBase(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlotAddress), [record]);
		host.FinishConstruction(instance);
		for (uint offset = PiecesOffset; offset <= PieceCountOffset; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeGlobal));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
	}

	/// <summary>Stores the slide limit (the motion's frame count less one, as the original's x87 sum) and the fixed slide speed.</summary>
	internal static void WriteSlide(uint instance, uint motion, INativeMemory memory)
	{
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count);
		frames += (count >> 31) != 0 ? 4294967296.0 : 0.0;
		frames += -1.0;
		memory.WriteUInt32(instance + FieldDoor.SlideLimitOffset, BitConverter.SingleToUInt32Bits((float)frames));
		memory.WriteUInt32(instance + FieldDoor.SlideSpeedOffset, SlideSpeedBits);
	}

	/// <summary>The shared tail of the four-part door constructors: the model, the motion and the eight piece nodes.</summary>
	internal static uint ConstructFourPart(uint instance, uint archiveGlobal, ReadOnlySpan<uint> nodes, INativeMemory memory, IPieceDoorHost host)
	{
		memory.WriteUInt32(instance + ModelOffset, host.GetModel(memory.ReadUInt32(archiveGlobal), 0));
		uint motion = host.GetMotion(memory.ReadUInt32(archiveGlobal), 0);
		memory.WriteUInt32(instance + MotionOffset, motion);
		WriteSlide(instance, motion, memory);
		for (int index = 0; index < 8; index++)
		{
			uint node = host.FindNode(memory.ReadUInt32(instance + ModelOffset), nodes[index]);
			memory.WriteUInt32(instance + PiecesOffset + (uint)index * 4, node);
		}
		ClampPieceCount(instance, memory);
		return instance;
	}

	/// <summary>The release shared by every piece door: both texture lists, then the model archive.</summary>
	internal static void ReleaseResources(uint plain, uint lit, uint archive, INativeMemory memory, IPieceDoorHost host)
	{
		ReleaseTextureList(plain, memory, host);
		ReleaseTextureList(lit, memory, host);
		uint model = memory.ReadUInt32(archive);
		if (model != 0)
		{
			host.DeleteArchive(model, 1);
			memory.WriteUInt32(archive, 0);
		}
	}

	private static void ReleaseTextureList(uint global, INativeMemory memory, IPieceDoorHost host)
	{
		uint textures = memory.ReadUInt32(global);
		if (textures == 0)
			return;
		host.ReleaseTextures(textures);
		host.FreeTextures(memory.ReadUInt32(global));
		memory.WriteUInt32(global, 0);
	}

	/// <summary>The loader shared by every piece door: the model archive from its file record, then the lit and plain texture archives.</summary>
	internal static void LoadResources(uint archiveGlobal, uint record, uint litGlobal, uint litName, uint plainGlobal, uint plainName,
		INativeMemory memory, IPieceDoorHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 5, record);
		memory.WriteUInt32(archiveGlobal, archive);
		memory.WriteUInt32(litGlobal, host.LoadTextureArchive(litName));
		memory.WriteUInt32(plainGlobal, host.LoadTextureArchive(plainName));
		uint loaded = memory.ReadUInt32(archiveGlobal);
		if (loaded != 0)
			host.RegisterArchiveTextures(loaded);
	}
}

/// <summary>The four-part atui door (vtable <c>0x00B27DA0</c>, models fs_obj_doorx4_atui).</summary>
public static class DoorX4AtuiObject
{
	/// <summary>The vtable.</summary>
	public const uint Vtable = 0x00B27DA0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC8C;

	/// <summary>The global holding the plain texture list.</summary>
	public const uint PlainTexturesGlobal = 0x00A8EC84;

	/// <summary>The global holding the lit texture list.</summary>
	public const uint LitTexturesGlobal = 0x00A8EC88;

	/// <summary>The global copied to +4.</summary>
	public const uint TypeGlobal = 0x009C550C;

	/// <summary>The file record of the model archive.</summary>
	public const uint ArchiveRecord = 0x009C5494;

	private static readonly uint[] Nodes = [2, 4, 9, 0xB, 3, 5, 0xA, 0xC];

	/// <summary>
	/// The 0x00620F90 constructor (thiscall, two arguments, ret 8): the shared head, the archive's first model and motion and the eight
	/// piece nodes 2, 4, 9, 0xB, 3, 5, 0xA and 0xC.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="argument">The first constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The door.</returns>
	[Original(0x00620F90)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IPieceDoorHost host)
	{
		PieceDoor.ConstructHead(instance, argument, record, Vtable, TypeGlobal, memory, host);
		return PieceDoor.ConstructFourPart(instance, ArchiveGlobal, Nodes, memory, host);
	}

	/// <summary>The 0x00621140 release: frees both texture lists and deletes the model archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621140)]
	public static void Release(INativeMemory memory, IPieceDoorHost host) =>
		PieceDoor.ReleaseResources(PlainTexturesGlobal, LitTexturesGlobal, ArchiveGlobal, memory, host);

	/// <summary>The 0x006211A8 vtable slot 0x50: the plain texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x006211A8)]
	public static uint GetPlainTextures(INativeMemory memory) => memory.ReadUInt32(PlainTexturesGlobal);

	/// <summary>The 0x006211B0 vtable slot 0x54: the lit texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x006211B0)]
	public static uint GetLitTextures(INativeMemory memory) => memory.ReadUInt32(LitTexturesGlobal);

	/// <summary>The 0x006220FC loader: the model archive and the green and normal texture archives, the green names in area 0x1D.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006220FC)]
	public static void Load(INativeMemory memory, IPieceDoorHost host)
	{
		bool second = host.GetAreaId() == 0x1D;
		PieceDoor.LoadResources(ArchiveGlobal, ArchiveRecord, LitTexturesGlobal, second ? 0x009313D8u : 0x009313A0u,
			PlainTexturesGlobal, second ? 0x009313F8u : 0x009313C0u, memory, host);
	}
}

/// <summary>The four-part u door (vtable <c>0x00B27E00</c>, models fs_obj_doorx4_u).</summary>
public static class DoorX4UObject
{
	/// <summary>The vtable.</summary>
	public const uint Vtable = 0x00B27E00;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC80;

	/// <summary>The global holding the plain texture list.</summary>
	public const uint PlainTexturesGlobal = 0x00A8EC78;

	/// <summary>The global holding the lit texture list.</summary>
	public const uint LitTexturesGlobal = 0x00A8EC7C;

	/// <summary>The global copied to +4.</summary>
	public const uint TypeGlobal = 0x009C5510;

	/// <summary>The file record of the model archive.</summary>
	public const uint ArchiveRecord = 0x009C54B4;

	private static readonly uint[] Nodes = [2, 4, 7, 9, 3, 5, 8, 0xA];

	/// <summary>
	/// The 0x006211B8 constructor (thiscall, two arguments, ret 8): the shared head, the archive's first model and motion and the eight
	/// piece nodes 2, 4, 7, 9, 3, 5, 8 and 0xA.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="argument">The first constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The door.</returns>
	[Original(0x006211B8)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IPieceDoorHost host)
	{
		PieceDoor.ConstructHead(instance, argument, record, Vtable, TypeGlobal, memory, host);
		return PieceDoor.ConstructFourPart(instance, ArchiveGlobal, Nodes, memory, host);
	}

	/// <summary>The 0x00621368 release: frees both texture lists and deletes the model archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621368)]
	public static void Release(INativeMemory memory, IPieceDoorHost host) =>
		PieceDoor.ReleaseResources(PlainTexturesGlobal, LitTexturesGlobal, ArchiveGlobal, memory, host);

	/// <summary>The 0x006213D0 vtable slot 0x50: the plain texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x006213D0)]
	public static uint GetPlainTextures(INativeMemory memory) => memory.ReadUInt32(PlainTexturesGlobal);

	/// <summary>The 0x006213D8 vtable slot 0x54: the lit texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x006213D8)]
	public static uint GetLitTextures(INativeMemory memory) => memory.ReadUInt32(LitTexturesGlobal);

	/// <summary>The 0x00621F2C loader: the model archive and the green and normal texture archives, the usui names in area 0x1D.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621F2C)]
	public static void Load(INativeMemory memory, IPieceDoorHost host)
	{
		bool second = host.GetAreaId() == 0x1D;
		PieceDoor.LoadResources(ArchiveGlobal, ArchiveRecord, LitTexturesGlobal, second ? 0x00931444u : 0x00931414u,
			PlainTexturesGlobal, second ? 0x00931464u : 0x00931430u, memory, host);
	}
}

/// <summary>The large lab door (vtable <c>0x00B27E60</c>, models obj_o_labodoor_l).</summary>
public static class LaboDoorLargeObject
{
	/// <summary>The vtable.</summary>
	public const uint Vtable = 0x00B27E60;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC74;

	/// <summary>The global holding the plain texture list.</summary>
	public const uint PlainTexturesGlobal = 0x00A8EC6C;

	/// <summary>The global holding the lit texture list.</summary>
	public const uint LitTexturesGlobal = 0x00A8EC70;

	/// <summary>The global copied to +4.</summary>
	public const uint TypeGlobal = 0x009C5514;

	/// <summary>The file record of the model archive.</summary>
	public const uint ArchiveRecord = 0x009C54D8;

	/// <summary>The global the update reads to skip setting the switch flag.</summary>
	public const uint UpdateSkipGlobal = 0x00A95624;

	private static readonly int[] Nodes = [1, -1, -1, -1, 4, -1, -1, -1];

	/// <summary>The 0x006214AC model select: limits the selector at +0x88 to 0..1 and takes that model of the archive.</summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006214AC)]
	public static void SelectModel(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		int selector = unchecked((int)memory.ReadUInt32(instance + PieceDoor.SelectorOffset));
		if (selector <= 0)
			selector = 0;
		if (selector >= 1)
			selector = 1;
		memory.WriteUInt32(instance + PieceDoor.SelectorOffset, unchecked((uint)selector));
		memory.WriteUInt32(instance + PieceDoor.ModelOffset, host.GetModel(memory.ReadUInt32(ArchiveGlobal), unchecked((uint)selector)));
	}

	/// <summary>The 0x00621448 editor display (vtable slot 0x48): caps +0x84, runs the construction tail, selects the model and shows the id, the model label and the trailing label.</summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621448)]
	public static void ShowEditorFields(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		PieceDoor.CapEditorValue(instance, memory);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + PieceDoor.FinishSlot), []);
		SelectModel(instance, memory, host);
		host.ShowEditorValue(PieceDoor.EditorFirstId, 0x009314B8, memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset));
		host.ShowEditorLabel(PieceDoor.EditorSecondId, 0x009314C8);
		host.ShowEditorLabel(PieceDoor.EditorLastId, PieceDoor.EditorLastText);
	}

	/// <summary>
	/// The 0x006214FC constructor (thiscall, two arguments, ret 8): the shared head, the selected model, the archive's first motion and
	/// the nodes 1 and 4, with one live piece and the draw range 50.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="argument">The first constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The door.</returns>
	[Original(0x006214FC)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IPieceDoorHost host)
	{
		PieceDoor.ConstructHead(instance, argument, record, Vtable, TypeGlobal, memory, host);
		SelectModel(instance, memory, host);
		uint motion = host.GetMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		memory.WriteUInt32(instance + PieceDoor.MotionOffset, motion);
		PieceDoor.WriteSlide(instance, motion, memory);
		for (int index = 0; index < 8; index++)
		{
			if (Nodes[index] == -1)
				continue;
			uint node = host.FindNode(memory.ReadUInt32(instance + PieceDoor.ModelOffset), unchecked((uint)Nodes[index]));
			memory.WriteUInt32(instance + PieceDoor.PiecesOffset + (uint)index * 4, node);
		}
		memory.WriteUInt32(instance + PieceDoor.PieceCountOffset, 1);
		memory.WriteUInt32(instance + PieceDoor.DrawHeightOffset, 0x42480000);
		return instance;
	}

	/// <summary>The 0x006213E0 release: frees both texture lists and deletes the model archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006213E0)]
	public static void Release(INativeMemory memory, IPieceDoorHost host) =>
		PieceDoor.ReleaseResources(PlainTexturesGlobal, LitTexturesGlobal, ArchiveGlobal, memory, host);

	/// <summary>The 0x006216A0 vtable slot 0x50: the plain texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x006216A0)]
	public static uint GetPlainTextures(INativeMemory memory) => memory.ReadUInt32(PlainTexturesGlobal);

	/// <summary>The 0x006216A8 vtable slot 0x54: the lit texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x006216A8)]
	public static uint GetLitTextures(INativeMemory memory) => memory.ReadUInt32(LitTexturesGlobal);

	/// <summary>The 0x006216B0 update (vtable slot 0x0C): sets switch flag 1 first when the first id is 1 and the global at 0x00A95624 is clear, then runs the piece door latch.</summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006216B0)]
	public static void Update(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		if (memory.ReadUInt32(UpdateSkipGlobal) == 0)
		{
			uint first = memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset);
			if (first == 1)
				host.SetSwitchFlag((ushort)first);
		}
		PieceDoor.UpdateLatch(instance, memory, host);
	}

	/// <summary>The 0x00621E70 loader: the model archive and the lit and plain texture archives.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621E70)]
	public static void Load(INativeMemory memory, IPieceDoorHost host) =>
		PieceDoor.LoadResources(ArchiveGlobal, ArchiveRecord, LitTexturesGlobal, 0x00931480, PlainTexturesGlobal, 0x0093149C, memory, host);
}

/// <summary>The normal lab door (vtable <c>0x00B27EC0</c>, models o_labodoor_nrm).</summary>
public static class LaboDoorNormalObject
{
	/// <summary>The vtable.</summary>
	public const uint Vtable = 0x00B27EC0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC68;

	/// <summary>The global holding the plain texture list.</summary>
	public const uint PlainTexturesGlobal = 0x00A8EC60;

	/// <summary>The global holding the lit texture list.</summary>
	public const uint LitTexturesGlobal = 0x00A8EC64;

	/// <summary>The global copied to +4.</summary>
	public const uint TypeGlobal = 0x009C5518;

	/// <summary>The file record of the model archive.</summary>
	public const uint ArchiveRecord = 0x009C54F8;

	/// <summary>The 0x00621B9C model select: takes the first model of the archive.</summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621B9C)]
	public static void SelectModel(uint instance, INativeMemory memory, IPieceDoorHost host) =>
		memory.WriteUInt32(instance + PieceDoor.ModelOffset, host.GetModel(memory.ReadUInt32(ArchiveGlobal), 0));

	/// <summary>The 0x00621B44 editor display (vtable slot 0x48): caps +0x84, runs the construction tail, selects the model and shows the id and the trailing label.</summary>
	/// <param name="instance">The door.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621B44)]
	public static void ShowEditorFields(uint instance, INativeMemory memory, IPieceDoorHost host)
	{
		PieceDoor.CapEditorValue(instance, memory);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + PieceDoor.FinishSlot), []);
		SelectModel(instance, memory, host);
		host.ShowEditorValue(PieceDoor.EditorFirstId, 0x009314B8, memory.ReadUInt32(instance + FieldDoor.SwitchFlagOffset));
		host.ShowEditorLabel(PieceDoor.EditorLastId, PieceDoor.EditorLastText);
	}

	/// <summary>
	/// The 0x00621BB4 constructor (thiscall, two arguments, ret 8): the shared head, the model, the archive's first motion and zeroed
	/// pieces 0 and 4, with one live piece and the draw range 50.
	/// </summary>
	/// <param name="instance">The door.</param>
	/// <param name="argument">The first constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The door.</returns>
	[Original(0x00621BB4)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IPieceDoorHost host)
	{
		PieceDoor.ConstructHead(instance, argument, record, Vtable, TypeGlobal, memory, host);
		SelectModel(instance, memory, host);
		uint motion = host.GetMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		memory.WriteUInt32(instance + PieceDoor.MotionOffset, motion);
		PieceDoor.WriteSlide(instance, motion, memory);
		memory.WriteUInt32(instance + PieceDoor.PiecesOffset, 0);
		memory.WriteUInt32(instance + PieceDoor.PiecesOffset + 0x10, 0);
		memory.WriteUInt32(instance + PieceDoor.PieceCountOffset, 1);
		memory.WriteUInt32(instance + PieceDoor.DrawHeightOffset, 0x42480000);
		return instance;
	}

	/// <summary>The 0x00621ADC release: frees both texture lists and deletes the model archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621ADC)]
	public static void Release(INativeMemory memory, IPieceDoorHost host) =>
		PieceDoor.ReleaseResources(PlainTexturesGlobal, LitTexturesGlobal, ArchiveGlobal, memory, host);

	/// <summary>The 0x00621DA4 vtable slot 0x50: the plain texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x00621DA4)]
	public static uint GetPlainTextures(INativeMemory memory) => memory.ReadUInt32(PlainTexturesGlobal);

	/// <summary>The 0x00621DAC vtable slot 0x54: the lit texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The texture list.</returns>
	[Original(0x00621DAC)]
	public static uint GetLitTextures(INativeMemory memory) => memory.ReadUInt32(LitTexturesGlobal);

	/// <summary>The 0x00621DB4 loader: the model archive and the lit and plain texture archives.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00621DB4)]
	public static void Load(INativeMemory memory, IPieceDoorHost host) =>
		PieceDoor.LoadResources(ArchiveGlobal, ArchiveRecord, LitTexturesGlobal, 0x009314D8, PlainTexturesGlobal, 0x009314F4, memory, host);
}
