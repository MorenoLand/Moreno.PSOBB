using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the two large switch-driven door map objects (vtables <c>0x00B27240</c> and <c>0x00B27340</c>), built on the
/// map object base (constructor <c>0x00619DF0</c>, destructor <c>0x00619B10</c>).
/// </summary>
public interface ILargeDoorHost
{
	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UnregisterFieldEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x00619B10: the map object base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(uint instance);

	/// <summary>0x00619DF0: the map object base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The first constructor argument.</param>
	void ConstructBase(uint instance, uint argument);

	/// <summary>0x007BA33C: vtable slot 5, copies the spawn record into the object (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The second constructor argument.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x006134C8: whether a player or NPC is within a squared range of the object (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="rangeSquared">The squared range.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x007B52C4: sets the object's display mode (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void SetDisplay(uint instance, int first, int second);

	/// <summary>0x007B52EC: hides the object (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void Hide(uint instance, int first, int second);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="offset">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	void PlaySound(int sound, uint position, int offset, int flags);

	/// <summary>0x00816EEC: tests a quest flag (cdecl, one word argument).</summary>
	/// <param name="flag">The flag number.</param>
	/// <returns>The callee's <c>al</c>.</returns>
	byte IsFlagSet(ushort flag);

	/// <summary>
	/// 0x007B5038: reports a switch record to the server (thiscall, one pointer argument, ret 4); the record is two words on the caller's
	/// stack.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first word of the record.</param>
	/// <param name="second">The second word of the record.</param>
	void ReportSwitchRecord(uint instance, ushort first, ushort second);

	/// <summary>0x007BA468: vtable slot 9, whether the object may be drawn (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first stack argument.</param>
	/// <param name="second">The second stack argument.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x00613244: the view check (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="margin">The minimum radius.</param>
	/// <returns>Non-zero when the object is in view.</returns>
	int IsInView(uint instance, float margin);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The native address of the translation vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0083BD00: draws a model (<c>ecx</c>) posed by a motion (<c>edx</c>) at a frame (one stack argument, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawAnimatedModel(uint model, uint motion, uint frame);

	/// <summary>0x008321D8: draws a mesh (cdecl, one argument).</summary>
	/// <param name="mesh">The mesh.</param>
	void DrawMesh(uint mesh);

	/// <summary>0x0082DBAC: the render-state call made before the door parts.</summary>
	void DisableFog();

	/// <summary>0x0082DAB0: the render-state call made after the door parts.</summary>
	void RestoreFog();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint Allocate(int size);

	/// <summary>0x00857E98: releases an allocation made by <see cref="Allocate"/> (cdecl).</summary>
	/// <param name="block">The allocation.</param>
	void Release(uint block);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008009DC: duplicates a string (cdecl).</summary>
	/// <param name="text">The native address of the string.</param>
	/// <returns>The copy.</returns>
	uint DuplicateString(uint text);

	/// <summary>0x00800B5C: frees a string made by <see cref="DuplicateString"/> (cdecl).</summary>
	/// <param name="text">The string.</param>
	void FreeString(uint text);
}

/// <summary>The addresses, globals and shape that tell the two large door classes apart; everything else they do is shared.</summary>
/// <param name="Vtable">The class vtable.</param>
/// <param name="Names">The global holding the pointer to the record of two texture names.</param>
/// <param name="Archive">The global holding the model archive.</param>
/// <param name="OwnerSlot">The global dword stored at +4 of every object.</param>
/// <param name="ColliderTable">The collider template table.</param>
/// <param name="ArchiveDescriptor">The BML descriptor the loader builds the archive from.</param>
/// <param name="TextureName">The texture name the loader duplicates.</param>
/// <param name="OpenTexture">The index of the name used while the door is lit (its flag is set).</param>
/// <param name="DisplayOffset">The offset of the display dword the open and close transitions set and clear.</param>
/// <param name="StateOffset">The offset of the first of the dwords the constructor clears; the switch update sets it while every switch is on.</param>
/// <param name="SwitchCount">The number of switch flags after the first (the words at +0xD4 on).</param>
/// <param name="MaxFlag">The largest base flag the constructor allows.</param>
internal readonly record struct LargeDoorLayout(
	uint Vtable, uint Names, uint Archive, uint OwnerSlot, uint ColliderTable, uint ArchiveDescriptor, uint TextureName, int OpenTexture,
	uint DisplayOffset, uint StateOffset, int SwitchCount, int MaxFlag);

/// <summary>The code the two large door classes share, parametrized by <see cref="LargeDoorLayout"/>.</summary>
internal static class LargeDoorCommon
{
	public const int TexturesOffset = 0x24;
	public const int ModelOffset = 0x34;
	public const int PositionOffset = 0x38;
	public const int RotationYOffset = 0x60;
	public const int SwitchBlockOffset = 0x80;
	public const int BaseFlagOffset = 0x84;
	public const int ProfileOffset = 0x8C;
	public const int AnimationStateOffset = 0xAC;
	public const int FrameOffset = 0xB0;
	public const int FrameCountOffset = 0xB4;
	public const int FrameSpeedOffset = 0xB8;
	public const int MotionOffset = 0xBC;
	public const int DrawFirstOffset = 0xC0;
	public const int DrawSecondOffset = 0xC4;
	public const int FirstFlagOffset = 0xC8;
	public const int SwitchStateOffset = 0xCC;
	public const int FlagsOffset = 0xD0;
	public const int SwitchFlagsOffset = 0xD4;
	public const uint ArchiveFileRecordOffset = 0x42C;
	public const uint ArchiveMotionRecordOffset = 0x430;
	public const int ArchiveSize = 0x440;
	public const uint SwitchTable = 0x00AB02BC;
	public const int SwitchTableLimit = 0xB9F;
	public const uint ProfileFallback = 0x00AAB1CC;

	public static void DeletingDestroy(uint instance, uint flags, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		Destroy(instance, layout, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	public static void Destroy(uint instance, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, layout.Vtable);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyBase(instance);
	}

	private static uint TextureList(LargeDoorLayout layout, int index, INativeMemory memory) =>
		memory.ReadUInt32(memory.ReadUInt32(layout.Names) + (uint)(index * 4));

	private static int ClosedTexture(LargeDoorLayout layout) => 1 - layout.OpenTexture;

	// The area-indexed sound tables: areas 3-5, 6-7 and 8-10 share a sound; the open sound also has areas 0 and 1-2.
	private static int TransitionSound(uint area) => area switch
	{
		>= 3 and <= 5 => 0x442,
		6 or 7 => 0x45A,
		>= 8 and <= 10 => 0x479,
		_ => 0,
	};

	private static int OpenSound(uint area) => area switch
	{
		0 => 0x41B,
		1 or 2 => 0x428,
		>= 3 and <= 5 => 0x442,
		6 or 7 => 0x459,
		>= 8 and <= 10 => 0x478,
		_ => 0,
	};

	private static void PlayTransitionSound(uint instance, ILargeDoorHost host)
	{
		int sound = TransitionSound(host.GetAreaId());
		if (sound != 0)
		{
			host.PlaySound(sound, instance + PositionOffset, 0, 0);
		}
	}

	public static void BeginOpening(uint instance, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
		{
			return;
		}
		if (host.IsPlayerNear(instance, 4900.0f) != 1)
		{
			return;
		}
		memory.WriteUInt32(instance + AnimationStateOffset, 1);
		memory.WriteUInt32(instance + TexturesOffset, TextureList(layout, layout.OpenTexture, memory));
		host.SetDisplay(instance, 0, 8);
		memory.WriteUInt32(instance + layout.DisplayOffset, 1);
		PlayTransitionSound(instance, host);
	}

	public static void BeginClosing(uint instance, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
		{
			memory.WriteUInt32(instance + AnimationStateOffset, 3);
			memory.WriteUInt32(instance + TexturesOffset, TextureList(layout, ClosedTexture(layout), memory));
			host.Hide(instance, 0, 8);
			memory.WriteUInt32(instance + layout.DisplayOffset, 0);
			return;
		}
		memory.WriteUInt32(instance + TexturesOffset, TextureList(layout, layout.OpenTexture, memory));
		if (host.IsPlayerNear(instance, 10000.0f) == 1)
		{
			return;
		}
		memory.WriteUInt32(instance + AnimationStateOffset, 3);
		host.Hide(instance, 0, 8);
		memory.WriteUInt32(instance + layout.DisplayOffset, 0);
		PlayTransitionSound(instance, host);
	}

	public static void PlayOpenSound(uint instance, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0)
		{
			return;
		}
		int sound = OpenSound(host.GetAreaId());
		if (sound != 0)
		{
			host.PlaySound(sound, instance + PositionOffset, 0, 0);
		}
	}

	private static bool IsSet(uint instance, int offset, INativeMemory memory, ILargeDoorHost host) =>
		host.IsFlagSet(memory.ReadUInt16(instance + (uint)offset)) == 1;

	private static bool AllSwitchesSet(uint instance, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		for (int index = 0; index < layout.SwitchCount; index++)
		{
			if (!IsSet(instance, SwitchFlagsOffset + index * 2, memory, host))
			{
				return false;
			}
		}
		return true;
	}

	public static void UpdateSwitches(uint instance, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = memory.ReadUInt32(instance + SwitchStateOffset);
		if (state == 1)
		{
			PlayOpenSound(instance, memory, host);
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 1);
			return;
		}
		if (state == 2)
		{
			if (IsSet(instance, FirstFlagOffset, memory, host) && AllSwitchesSet(instance, layout, memory, host))
			{
				PlayOpenSound(instance, memory, host);
				memory.WriteUInt32(instance + layout.StateOffset, 1);
				memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 1);
				return;
			}
			memory.WriteUInt32(instance + layout.StateOffset, 0);
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFE);
			return;
		}
		if (state != 3)
		{
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFE);
			return;
		}
		if (!IsSet(instance, FirstFlagOffset, memory, host) || !AllSwitchesSet(instance, layout, memory, host))
		{
			return;
		}
		PlayOpenSound(instance, memory, host);
		memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 1);
		ReportSwitch(instance, memory, host);
	}

	/// <summary>Reports the object's switch record (first word forced to 1) and writes it back into the global switch table.</summary>
	private static void ReportSwitch(uint instance, INativeMemory memory, ILargeDoorHost host)
	{
		uint block = memory.ReadUInt32(instance + SwitchBlockOffset);
		if (block == 0)
		{
			return;
		}
		int index = unchecked((short)memory.ReadUInt16(block + 4));
		if (index < 0 || index > SwitchTableLimit)
		{
			return;
		}
		uint table = memory.ReadUInt32(SwitchTable);
		ushort second = memory.ReadUInt16(table + (uint)(index * 4) + 2);
		host.ReportSwitchRecord(instance, 1, second);
		block = memory.ReadUInt32(instance + SwitchBlockOffset);
		if (block == 0)
		{
			return;
		}
		index = unchecked((short)memory.ReadUInt16(block + 4));
		if (index < 0 || index > SwitchTableLimit)
		{
			return;
		}
		table = memory.ReadUInt32(SwitchTable);
		memory.WriteUInt16(table + (uint)(index * 4), 1);
		memory.WriteUInt16(table + (uint)(index * 4) + 2, second);
	}

	public static void Draw(uint instance, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, memory.ReadUInt32(instance + DrawFirstOffset), memory.ReadUInt32(instance + DrawSecondOffset)) == 0)
		{
			return;
		}
		if (host.IsInView(instance, 30.0f) == 0)
		{
			return;
		}
		uint state = memory.ReadUInt32(instance + AnimationStateOffset);
		if (state == 1 || state == 3)
		{
			host.PushMatrix();
			host.TranslateMatrix(instance + PositionOffset);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + RotationYOffset));
			host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
			host.DrawAnimatedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset), memory.ReadUInt32(instance + FrameOffset));
			host.PopMatrix();
			return;
		}
		if (state == 2)
		{
			host.PushMatrix();
			host.TranslateMatrix(instance + PositionOffset);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + RotationYOffset));
			host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
			float frame = (float)((double)-1.0f + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + FrameCountOffset)));
			host.DrawAnimatedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset), BitConverter.SingleToUInt32Bits(frame));
			host.PopMatrix();
			return;
		}
		if (state != 0)
		{
			return;
		}
		DrawParts(instance, layout, memory, host);
	}

	// The door parts hang off the model as two chains linked through +0x30; the four-pair door pairs them in the order the original stores them.
	private static uint[] ReadParts(uint model, LargeDoorLayout layout, INativeMemory memory)
	{
		uint group = memory.ReadUInt32(model + 0x2C);
		uint first = memory.ReadUInt32(group + 0x2C);
		uint second = memory.ReadUInt32(group + 0x30);
		if (layout.SwitchCount == 1)
		{
			return [first, memory.ReadUInt32(first + 0x30), second, memory.ReadUInt32(second + 0x30)];
		}
		uint first1 = memory.ReadUInt32(first + 0x30);
		uint first2 = memory.ReadUInt32(first1 + 0x30);
		uint first3 = memory.ReadUInt32(first2 + 0x30);
		uint second1 = memory.ReadUInt32(second + 0x30);
		uint second2 = memory.ReadUInt32(second1 + 0x30);
		uint second3 = memory.ReadUInt32(second2 + 0x30);
		return [first, first1, first2, first3, second, second2, second1, second3];
	}

	private static void DrawParts(uint instance, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		uint model = memory.ReadUInt32(instance + ModelOffset);
		uint[] parts = ReadParts(model, layout, memory);
		int count = layout.SwitchCount + 1;
		bool[] lit = new bool[count];
		for (int index = 0; index < count; index++)
		{
			int offset = index == 0 ? FirstFlagOffset : SwitchFlagsOffset + (index - 1) * 2;
			byte result = host.IsFlagSet(memory.ReadUInt16(instance + (uint)offset));
			lit[index] = result != 0 || (memory.ReadUInt32(instance + FlagsOffset) & 1) != 0;
		}
		host.PushMatrix();
		host.BindTextures(TextureList(layout, ClosedTexture(layout), memory));
		host.TranslateMatrix(instance + PositionOffset);
		host.TranslateMatrix(model + 8);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + RotationYOffset));
		host.DrawMesh(memory.ReadUInt32(model + 4));
		host.DrawMesh(memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 4));
		host.DisableFog();
		for (int index = 0; index < count; index++)
		{
			host.BindTextures(TextureList(layout, lit[index] ? layout.OpenTexture : ClosedTexture(layout), memory));
			for (int side = 0; side < 2; side++)
			{
				uint part = parts[index * 2 + side];
				host.PushMatrix();
				host.TranslateMatrix(part + 8);
				host.DrawMesh(memory.ReadUInt32(part + 4));
				host.PopMatrix();
			}
		}
		host.RestoreFog();
		host.PopMatrix();
	}

	public static uint Construct(uint instance, uint argument, uint spawn, LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, argument);
		memory.WriteUInt32(instance, layout.Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(layout.OwnerSlot));
		host.ApplySpawn(instance, spawn);
		uint names = memory.ReadUInt32(layout.Names);
		uint archive = memory.ReadUInt32(layout.Archive);
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(names));
		memory.WriteUInt32(instance + ModelOffset, memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveFileRecordOffset) + 8));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveMotionRecordOffset) + 4);
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count) + ((count >> 31) != 0 ? 4294967296.0 : 0.0) + -1.0;
		memory.WriteUInt32(instance + FrameCountOffset, BitConverter.SingleToUInt32Bits((float)frames));
		memory.WriteUInt32(instance + FrameSpeedOffset, BitConverter.SingleToUInt32Bits((float)(frames / 30.0)));
		host.InitializeColliders(instance, layout.ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterFieldEntity(instance);
		int flag = unchecked((int)memory.ReadUInt32(instance + BaseFlagOffset));
		if (flag >= layout.MaxFlag)
		{
			flag = layout.MaxFlag;
		}
		if (flag <= 0)
		{
			flag = 0;
		}
		memory.WriteUInt32(instance + BaseFlagOffset, unchecked((uint)flag));
		RefreshSwitchState(instance, memory);
		for (int index = 0; index < layout.SwitchCount; index++)
		{
			memory.WriteUInt16(instance + (uint)(SwitchFlagsOffset + index * 2), unchecked((ushort)(flag + 1 + index)));
		}
		for (int index = 0; index < 4; index++)
		{
			memory.WriteUInt32(instance + layout.StateOffset + (uint)(index * 4), 0);
		}
		return instance;
	}

	public static void RefreshSwitchState(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int flag = unchecked((int)memory.ReadUInt32(instance + BaseFlagOffset));
		memory.WriteUInt32(instance + FirstFlagOffset, unchecked((uint)flag));
		if (flag > 0x100)
		{
			memory.WriteUInt32(instance + SwitchStateOffset, 0);
		}
		else if (flag < 0)
		{
			memory.WriteUInt32(instance + SwitchStateOffset, 1);
		}
		else if (unchecked((int)memory.ReadUInt32(instance + ProfileOffset)) >= 0 || memory.ReadUInt32(ProfileFallback) != 0)
		{
			memory.WriteUInt32(instance + SwitchStateOffset, 2);
		}
		else
		{
			memory.WriteUInt32(instance + SwitchStateOffset, 3);
		}
	}

	public static void ReleaseResources(LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint names = memory.ReadUInt32(layout.Names);
		if (names != 0)
		{
			host.FreeString(memory.ReadUInt32(names + 4));
			names = memory.ReadUInt32(layout.Names);
			if (names != 0)
			{
				host.Release(names);
				memory.WriteUInt32(layout.Names, 0);
			}
		}
		uint archive = memory.ReadUInt32(layout.Archive);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(layout.Archive, 0);
		}
	}

	public static void LoadResources(LargeDoorLayout layout, INativeMemory memory, ILargeDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, layout.ArchiveDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(layout.Archive, archive);
		uint names = host.Allocate(8);
		archive = memory.ReadUInt32(layout.Archive);
		uint archiveName = memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveFileRecordOffset) + 0xC);
		memory.WriteUInt32(layout.Names, names);
		memory.WriteUInt32(names, archiveName);
		uint copy = host.DuplicateString(layout.TextureName);
		memory.WriteUInt32(memory.ReadUInt32(layout.Names) + 4, copy);
	}
}

/// <summary>The first large door (vtable <c>0x00B27240</c>, four switch flags, texture <c>fs_obj_o_door06l_r.gvm</c>).</summary>
public static class LargeDoor06Object
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B27240;

	/// <summary>The global holding the pointer to the texture name record.</summary>
	public const uint NamesGlobal = 0x00A8EBFC;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC00;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5160;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5164;

	/// <summary>The BML descriptor of the model archive.</summary>
	public const uint ArchiveDescriptor = 0x009C5150;

	/// <summary>The texture name the loader duplicates.</summary>
	public const uint TextureName = 0x00930C64;

	private static readonly LargeDoorLayout Layout =
		new(Vtable, NamesGlobal, ArchiveGlobal, OwnerSlotGlobal, ColliderTable, ArchiveDescriptor, TextureName, 0, 0xE4, 0xDC, 3, 0xFC);

	/// <summary>The <c>0x0061BED8</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061BED8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.DeletingDestroy(instance, flags, Layout, memory, host);

	/// <summary>The <c>0x0061BEFC</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061BEFC)]
	public static void Destroy(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.Destroy(instance, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061BF64</c> open transition: for a lit door with a player within range 4900, sets state 1, the lit texture and the display, and plays the
	/// transition sound of the current area.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061BF64)]
	public static void BeginOpening(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.BeginOpening(instance, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061C008</c> close transition: an unlit door goes to state 3 with the closed texture; a lit one with no player within range 10000 does the
	/// same and plays the transition sound.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C008)]
	public static void BeginClosing(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.BeginClosing(instance, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061C0D4</c> per-frame switch update: by the switch state, lights the door while its flags are all set (playing the open sound on the edge)
	/// and, in state 3, reports the door's switch record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C0D4)]
	public static void UpdateSwitches(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.UpdateSwitches(instance, Layout, memory, host);

	/// <summary>The <c>0x0061C2DC</c> open sound: unless the door is already lit, plays the open sound of the current area at the door.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C2DC)]
	public static void PlayOpenSound(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.PlayOpenSound(instance, memory, host);

	/// <summary>
	/// The <c>0x0061C374</c> draw (vtable slot 2): after the draw and view checks, draws the posed model in the animated states and the door parts, textured
	/// by their lit flags, in state 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C374)]
	public static void Draw(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.Draw(instance, Layout, memory, host);

	/// <summary>The <c>0x0061C628</c> teardown: releases the texture name record (its duplicated name, then itself) and the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C628)]
	public static void ReleaseResources(INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.ReleaseResources(Layout, memory, host);

	/// <summary>
	/// The <c>0x0061C6F0</c> constructor: builds the object on the base constructor, takes model, texture and motion from the archive, derives the frame count
	/// and speed, sets up the colliders and numbers the switch flags after the clamped base flag.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061C6F0)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.Construct(instance, argument, spawn, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061C84C</c> switch state refresh (shared by both large doors): copies the base flag to +0xC8 and sets the switch state at +0xCC from it
	/// and the profile word.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0061C84C)]
	public static void RefreshSwitchState(uint instance, INativeMemory memory) =>
		LargeDoorCommon.RefreshSwitchState(instance, memory);

	/// <summary>The <c>0x0061C8A4</c> notification handler (ret 8): lights the door when the record's first word is 1.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The native address of the record.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0061C8A4)]
	public static void OnSwitchRecord(uint instance, uint record, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if (unchecked((short)memory.ReadUInt16(record)) == 1)
		{
			memory.WriteUInt32(instance + LargeDoorCommon.FlagsOffset, memory.ReadUInt32(instance + LargeDoorCommon.FlagsOffset) | 1);
		}
	}

	/// <summary>The <c>0x0061C8C4</c> loader: builds the model archive and the texture name record (the archive's name, then a copy of <see cref="TextureName"/>).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C8C4)]
	public static void LoadResources(INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.LoadResources(Layout, memory, host);
}

/// <summary>The second large door (vtable <c>0x00B27340</c>, two switch flags, texture <c>fs_obj_o_door05l_g.gvm</c>).</summary>
public static class LargeDoor05Object
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B27340;

	/// <summary>The global holding the pointer to the texture name record.</summary>
	public const uint NamesGlobal = 0x00A8EC08;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC0C;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C51B0;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C51B4;

	/// <summary>The BML descriptor of the model archive.</summary>
	public const uint ArchiveDescriptor = 0x009C51A0;

	/// <summary>The texture name the loader duplicates.</summary>
	public const uint TextureName = 0x00930DA4;

	private static readonly LargeDoorLayout Layout =
		new(Vtable, NamesGlobal, ArchiveGlobal, OwnerSlotGlobal, ColliderTable, ArchiveDescriptor, TextureName, 1, 0xE0, 0xD8, 1, 0xFE);

	/// <summary>The <c>0x0061C984</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C984)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.DeletingDestroy(instance, flags, Layout, memory, host);

	/// <summary>The <c>0x0061C9A8</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061C9A8)]
	public static void Destroy(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.Destroy(instance, Layout, memory, host);

	/// <summary>The <c>0x0061CA10</c> open transition; see <see cref="LargeDoor06Object.BeginOpening"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061CA10)]
	public static void BeginOpening(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.BeginOpening(instance, Layout, memory, host);

	/// <summary>The <c>0x0061CAB4</c> close transition; see <see cref="LargeDoor06Object.BeginClosing"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061CAB4)]
	public static void BeginClosing(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.BeginClosing(instance, Layout, memory, host);

	/// <summary>The <c>0x0061CB80</c> per-frame switch update; see <see cref="LargeDoor06Object.UpdateSwitches"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061CB80)]
	public static void UpdateSwitches(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.UpdateSwitches(instance, Layout, memory, host);

	/// <summary>The <c>0x0061CD18</c> open sound; see <see cref="LargeDoor06Object.PlayOpenSound"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061CD18)]
	public static void PlayOpenSound(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.PlayOpenSound(instance, memory, host);

	/// <summary>The <c>0x0061CDB4</c> draw (vtable slot 2); see <see cref="LargeDoor06Object.Draw"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061CDB4)]
	public static void Draw(uint instance, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.Draw(instance, Layout, memory, host);

	/// <summary>The <c>0x0061CFE8</c> teardown: releases the texture name record (its duplicated name, then itself) and the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061CFE8)]
	public static void ReleaseResources(INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.ReleaseResources(Layout, memory, host);

	/// <summary>The <c>0x0061D0B0</c> constructor; see <see cref="LargeDoor06Object.Construct"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061D0B0)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.Construct(instance, argument, spawn, Layout, memory, host);

	/// <summary>The <c>0x0061D1F4</c> loader: builds the model archive and the texture name record (the archive's name, then a copy of <see cref="TextureName"/>).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D1F4)]
	public static void LoadResources(INativeMemory memory, ILargeDoorHost host) =>
		LargeDoorCommon.LoadResources(Layout, memory, host);
}
