using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the three doa field doors (models <c>fs_obj_do_doa01r</c>, <c>fs_obj_do_doa02r</c> and
/// <c>fs_obj_do_doa03</c>; vtables <c>0x00B27460</c>, <c>0x00B27580</c> and <c>0x00B276A0</c>), built on the door base
/// (constructor <c>0x00619DF0</c>, destructor <c>0x00619B10</c>).
/// </summary>
public interface IDoaDoorHost
{
	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x00619B10: the door base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyDoorBase(uint instance);

	/// <summary>0x00619DF0: the door base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The first constructor argument.</param>
	void ConstructDoorBase(uint instance, uint argument);

	/// <summary>0x00619C10: plays the latch release sound of the door (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void PlayUnlatchedSound(uint instance);

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> is set (cdecl; the low byte of the result is used).</summary>
	/// <param name="flag">The switch number.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x007B5038: sends an event record for the object (thiscall, one pointer argument to a 4-byte record, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The record: the event word in the low half and the trigger word in the high half.</param>
	void SendEventRecord(uint instance, uint record);

	/// <summary>0x006134C8: whether a player or NPC is within a squared range of the object (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="rangeSquared">The squared range.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x00613244: the view check (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="margin">The minimum radius.</param>
	/// <returns>Non-zero when the object is in view.</returns>
	int IsInView(uint instance, float margin);

	/// <summary>0x007B52C4: ors <paramref name="bits"/> into the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="offset">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x008144B0: plays sound <paramref name="sound"/> for an object at a position record (cdecl, five arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="instance">The object.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="offset">The fourth argument.</param>
	/// <param name="flags">The fifth argument.</param>
	void PlaySoundAt(int sound, uint instance, uint position, uint offset, uint flags);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from a vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0061C84C: the construction tail (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void FinishConstruction(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The model root.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion record of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The native address of the translation vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x00830B74: translates a matrix by three float components (matrix in <c>ecx</c>, three stack arguments, ret 0xC).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="x">The raw bits of the first component.</param>
	/// <param name="y">The raw bits of the second component.</param>
	/// <param name="z">The raw bits of the third component.</param>
	void TranslateMatrixBy(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model (cdecl).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model (<c>ecx</c>) posed by a motion (<c>edx</c>) at a frame (one stack argument, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082D710: sets the render color to the four dwords at <paramref name="color"/> (cdecl).</summary>
	/// <param name="color">The native address of the color record.</param>
	void SetRenderColor(uint color);

	/// <summary>0x0082DBAC: the render-state call made before the translucent panels.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: the render-state call made after the translucent panels.</summary>
	void RestoreRenderState();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint New(int size);

	/// <summary>0x00857E98: releases an allocation made by <see cref="New"/> (cdecl).</summary>
	/// <param name="block">The allocation.</param>
	void Release(uint block);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, uint kind, uint descriptor, uint argument2, uint argument3, uint argument4);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008009DC: loads the texture list named by a string (cdecl).</summary>
	/// <param name="text">The native address of the file name.</param>
	/// <returns>The texture list.</returns>
	uint DuplicateString(uint text);

	/// <summary>0x00800B5C: frees a texture list made by <see cref="DuplicateString"/> (cdecl).</summary>
	/// <param name="text">The texture list.</param>
	void FreeString(uint text);

	/// <summary>0x0078B220: whether the alternate door model applies (cdecl, no arguments).</summary>
	/// <returns>The callee's <c>eax</c>.</returns>
	int UseAlternateModel();
}

/// <summary>The addresses and offsets the three doa doors share.</summary>
internal static class DoaDoorCommon
{
	public const uint TexturesOffset = 0x24;
	public const uint ModelOffset = 0x34;
	public const uint PositionOffset = 0x38;
	public const uint RotationYOffset = 0x60;
	public const uint SpawnOwnerOffset = 0x80;
	public const uint LightLimitOffset = 0x88;
	public const uint StateOffset = 0xAC;
	public const uint FrameOffset = 0xB0;
	public const uint FrameCountOffset = 0xB4;
	public const uint FrameSpeedOffset = 0xB8;
	public const uint MotionOffset = 0xBC;
	public const uint DrawRangeOffset = 0xC0;
	public const uint DrawHeightOffset = 0xC4;
	public const uint SwitchBaseOffset = 0xC8;
	public const uint ModeOffset = 0xCC;
	public const uint FlagsOffset = 0xD0;
	public const uint ArchiveFileRecordOffset = 0x42C;
	public const int ArchiveSize = 0x440;
	public const int PairSize = 8;
	public const int OpenSound = 0x442;
	public const uint LobbyFlagGlobal = 0x009F9860;
	public const uint RenderFlagsGlobal = 0x00AF034C;
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;
	public const uint DefaultColor = 0x009FF9B0;

	public static bool UseAlternate(bool anyNonZeroLobby, INativeMemory memory, IDoaDoorHost host)
	{
		uint lobby = memory.ReadUInt32(LobbyFlagGlobal);
		if (anyNonZeroLobby ? lobby == 0 : lobby != 1)
		{
			return false;
		}
		return host.UseAlternateModel() != 0;
	}

	public static void Destroy(uint instance, uint vtable, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyDoorBase(instance);
	}

	public static void DeletingDestroy(uint instance, uint flags, uint vtable, INativeMemory memory, IDoaDoorHost host)
	{
		Destroy(instance, vtable, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>Moves a fade value by 0.1 per call, setting or clearing the fade bit when it reaches an end; returns the flags.</summary>
	public static uint StepFade(uint instance, uint flags, uint bit, uint valueOffset, INativeMemory memory)
	{
		double value = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + valueOffset));
		if ((flags & bit) != 0)
		{
			double sum = 0.1f + value;
			memory.WriteUInt32(instance + valueOffset, BitConverter.SingleToUInt32Bits((float)sum));
			if (!(sum >= 1.0))
			{
				return flags;
			}
			flags &= ~bit;
		}
		else
		{
			double difference = value - 0.1f;
			memory.WriteUInt32(instance + valueOffset, BitConverter.SingleToUInt32Bits((float)difference));
			if (difference > 0.0)
			{
				return flags;
			}
			flags |= bit;
		}
		memory.WriteUInt32(instance + FlagsOffset, flags);
		return flags;
	}

	/// <summary>Sets the open state, the collider display and, when asked, the open sound.</summary>
	public static void Open(uint instance, bool sound, INativeMemory memory, IDoaDoorHost host)
	{
		memory.WriteUInt32(instance + StateOffset, 1);
		host.SetColliderFlags(instance, 0, 8);
		if (sound)
		{
			host.PlaySound(OpenSound, instance + PositionOffset, 0, 0);
		}
	}

	/// <summary>Sets the hidden state, the collider display and, when asked, the open sound.</summary>
	public static void Hide(uint instance, bool sound, INativeMemory memory, IDoaDoorHost host)
	{
		memory.WriteUInt32(instance + StateOffset, 3);
		host.ClearColliderFlags(instance, 0, 8);
		if (sound)
		{
			host.PlaySound(OpenSound, instance + PositionOffset, 0, 0);
		}
	}

	/// <summary>Hides the door unless its latch bit is set and a player is within range 10000.</summary>
	public static void HideUnlessPlayerNear(uint instance, bool sound, INativeMemory memory, IDoaDoorHost host)
	{
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0 && host.IsPlayerNear(instance, 10000.0f) == 1)
		{
			return;
		}
		Hide(instance, sound, memory, host);
	}

	/// <summary>The draw check (vtable slot 0x24) followed by the view check; true when the door is to be drawn.</summary>
	public static bool ShouldDraw(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
		ReadOnlySpan<uint> arguments = [memory.ReadUInt32(instance + DrawRangeOffset), memory.ReadUInt32(instance + DrawHeightOffset)];
		if (host.CallVirtual(instance, function, arguments) == 0)
		{
			return false;
		}
		return host.IsInView(instance, 30.0f) != 0;
	}

	/// <summary>Pushes the matrix, moves it to the door and turns it by the door's angle.</summary>
	public static void PlaceModel(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + RotationYOffset));
	}

	/// <summary>Translates by a model record's three floats and draws its model.</summary>
	public static void DrawNode(uint node, INativeMemory memory, IDoaDoorHost host)
	{
		host.TranslateMatrixBy(0, memory.ReadUInt32(node + 8), memory.ReadUInt32(node + 0xC), memory.ReadUInt32(node + 0x10));
		host.DrawModel(memory.ReadUInt32(node + 4));
	}

	/// <summary>Translates by a model record's vector (+8) and draws its model.</summary>
	public static void DrawNodeAt(uint node, INativeMemory memory, IDoaDoorHost host)
	{
		host.TranslateMatrix(node + 8);
		host.DrawModel(memory.ReadUInt32(node + 4));
	}

	/// <summary>Saves the render flags and sets bit 4 for the translucent panels.</summary>
	public static void BeginTranslucent(INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(RenderFlagsGlobal);
		memory.WriteUInt32(SavedRenderFlagsGlobal, flags);
		memory.WriteUInt32(RenderFlagsGlobal, flags | 0x10);
	}

	/// <summary>Puts the saved render flags back.</summary>
	public static void EndTranslucent(INativeMemory memory) =>
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));

	/// <summary>Draws the door posed by its motion with the second texture list of the pair.</summary>
	public static void DrawPosed(uint instance, uint pairGlobal, INativeMemory memory, IDoaDoorHost host)
	{
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(pairGlobal) + 4));
		host.DrawPosedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset), memory.ReadUInt32(instance + FrameOffset));
	}

	public static void ReleasePair(uint pairGlobal, INativeMemory memory, IDoaDoorHost host)
	{
		uint pair = memory.ReadUInt32(pairGlobal);
		if (pair == 0)
		{
			return;
		}
		host.FreeString(memory.ReadUInt32(pair));
		pair = memory.ReadUInt32(pairGlobal);
		if (pair != 0)
		{
			host.Release(pair);
			memory.WriteUInt32(pairGlobal, 0);
		}
	}

	public static void ReleaseArchive(uint archiveGlobal, INativeMemory memory, IDoaDoorHost host)
	{
		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(archiveGlobal, 0);
	}

	/// <summary>Allocates the model archive, builds it from <paramref name="descriptor"/> when the allocation worked and publishes it.</summary>
	public static void LoadArchive(uint archiveGlobal, uint descriptor, INativeMemory memory, IDoaDoorHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, descriptor, 0, 0, 0);
		}
		memory.WriteUInt32(archiveGlobal, archive);
	}

	/// <summary>Loads the archive and the texture pair (the loaded texture list, then the archive's own list).</summary>
	public static void LoadWithPair(uint pairGlobal, uint archiveGlobal, uint textureName, INativeMemory memory, IDoaDoorHost host)
	{
		uint list = host.DuplicateString(textureName);
		memory.WriteUInt32(memory.ReadUInt32(pairGlobal), list);
		uint archive = memory.ReadUInt32(archiveGlobal);
		uint pair = memory.ReadUInt32(pairGlobal);
		memory.WriteUInt32(pair + 4, memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveFileRecordOffset) + 0xC));
	}

	/// <summary>The construction steps up to the archive lookups; returns the archive.</summary>
	public static uint BeginConstruct(uint instance, uint argument, uint spawn, uint vtable, uint ownerGlobal, uint archiveGlobal, INativeMemory memory, IDoaDoorHost host)
	{
		host.ConstructDoorBase(instance, argument);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ownerGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x14), [spawn]);
		uint archive = memory.ReadUInt32(archiveGlobal);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(archive, 0));
		memory.WriteUInt32(instance + TexturesOffset, host.GetArchiveTextures(archive, 0));
		return archive;
	}

	/// <summary>Takes the motion from the archive and derives the frame count (length - 1) and the fixed speed.</summary>
	public static void TakeMotion(uint instance, uint archive, INativeMemory memory, IDoaDoorHost host)
	{
		uint motion = host.GetArchiveMotion(archive, 0);
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count) + ((count >> 31) != 0 ? 4294967296.0f : 0.0f);
		frames += -1.0f;
		memory.WriteUInt32(instance + FrameSpeedOffset, 0x3F000000);
		memory.WriteUInt32(instance + FrameCountOffset, BitConverter.SingleToUInt32Bits((float)frames));
	}

	public static void SetUpColliders(uint instance, uint table, IDoaDoorHost host)
	{
		host.InitializeColliders(instance, table, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
	}

	public static void SetColorScale(uint instance, INativeMemory memory, uint first, uint count)
	{
		for (uint index = 0; index < count; index++)
		{
			memory.WriteUInt32(instance + first + 4 * index, 0x3F800000);
		}
	}
}

/// <summary>The first doa door (model <c>fs_obj_do_doa01r</c>, vtable <c>0x00B27460</c>), which lights up to four switch lamps.</summary>
public static class Doa01DoorObject
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B27460;

	/// <summary>The global holding the pair of texture lists.</summary>
	public const uint PairGlobal = 0x00A8EC14;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC18;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerGlobal = 0x009C5220;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5224;

	/// <summary>The archive descriptor used with the alternate model.</summary>
	public const uint AlternateDescriptor = 0x009C5210;

	/// <summary>The archive descriptor.</summary>
	public const uint Descriptor = 0x009C51F0;

	/// <summary>The texture file the alternate model loads (<c>fs_obj_do_doa01r_a.gvm</c>).</summary>
	public const uint AlternateTextureName = 0x00930E4C;

	/// <summary>The texture file the loader loads (<c>fs_obj_do_doa01r.gvm</c>).</summary>
	public const uint TextureName = 0x00930E64;

	/// <summary>The global holding the event table pointer.</summary>
	public const uint EventTableGlobal = 0x00AB02BC;

	private const uint LitCountOffset = 0xD4;
	private const uint UnlitCountOffset = 0xD8;
	private const uint FadeOffset = 0xE0;
	private const uint ColorOffset = 0xDC;

	/// <summary>The <c>0x0061D2B4</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D2B4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IDoaDoorHost host) =>
		DoaDoorCommon.DeletingDestroy(instance, flags, Vtable, memory, host);

	/// <summary>The <c>0x0061D2D8</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the door base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D2D8)]
	public static void Destroy(uint instance, INativeMemory memory, IDoaDoorHost host) =>
		DoaDoorCommon.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The <c>0x0061D340</c> vtable slot <c>0x30</c>: by mode (+0xCC) lights every lamp, or counts the set switches of the door's group
	/// into the lit lamps (+0xD4) and flag bits 16 and up, latching the door (bit 0) when all four are set and, in mode 3, telling the
	/// spawn owner's event record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D340)]
	public static void UpdateSwitchLights(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		switch (memory.ReadUInt32(instance + DoaDoorCommon.ModeOffset))
		{
			case 1:
				host.PlayUnlatchedSound(instance);
				memory.WriteUInt32(instance + LitCountOffset, 4);
				memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) | 0x000F0001);
				return;
			case 2:
				if (CountLights(instance, memory, host) == 4)
				{
					host.PlayUnlatchedSound(instance);
					memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) | 1);
				}
				else
				{
					memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 0xFFFFFFFE);
				}
				return;
			case 3:
				if ((memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 1) != 0)
				{
					memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) | 0x000F0000);
					return;
				}
				if (CountLights(instance, memory, host) != 4)
				{
					return;
				}
				host.PlayUnlatchedSound(instance);
				memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) | 1);
				SendUnlatchEvent(instance, memory, host);
				return;
			default:
				memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 0xFFF0FFFE);
				return;
		}
	}

	private static int CountLights(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 0xFFF0FFFF);
		int total = unchecked((int)memory.ReadUInt32(instance + UnlitCountOffset));
		memory.WriteUInt32(instance + LitCountOffset, unchecked((uint)(4 - total)));
		if (total > 0)
		{
			int index = 0;
			do
			{
				uint flag = unchecked((ushort)((uint)index + memory.ReadUInt32(instance + DoaDoorCommon.SwitchBaseOffset)));
				if ((byte)host.GetSwitchFlag(flag) == 1)
				{
					memory.WriteUInt32(instance + LitCountOffset, unchecked(memory.ReadUInt32(instance + LitCountOffset) + 1));
				}
				index++;
			}
			while (index < unchecked((int)memory.ReadUInt32(instance + UnlitCountOffset)));
		}
		int lit = unchecked((int)memory.ReadUInt32(instance + LitCountOffset));
		if (lit > 0)
		{
			uint flags = memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset);
			for (int bit = 0; bit < lit; bit++)
			{
				flags |= 1u << (bit + 16);
			}
			memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, flags);
		}
		return lit;
	}

	private static void SendUnlatchEvent(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		if (!TryFindEvent(instance, memory, out uint entry))
		{
			return;
		}
		uint record = 1u | ((uint)memory.ReadUInt16(entry + 2) << 16);
		host.SendEventRecord(instance, record);
		if (!TryFindEvent(instance, memory, out entry))
		{
			return;
		}
		memory.WriteUInt16(entry, (ushort)record);
		memory.WriteUInt16(entry + 2, (ushort)(record >> 16));
	}

	private static bool TryFindEvent(uint instance, INativeMemory memory, out uint entry)
	{
		entry = 0;
		uint owner = memory.ReadUInt32(instance + DoaDoorCommon.SpawnOwnerOffset);
		if (owner == 0)
		{
			return false;
		}
		int index = (short)memory.ReadUInt16(owner + 4);
		if (index < 0 || index > 0xB9F)
		{
			return false;
		}
		entry = memory.ReadUInt32(EventTableGlobal) + (uint)index * 4;
		return true;
	}

	/// <summary>
	/// The <c>0x0061D5CC</c> vtable slot <c>0x34</c>: with the latch bit set and a player within range 4900, opens the door and plays
	/// sound 0x442; then fades the value at +0xE0 by 0.1 toward the end that bit 20 of the flags selects.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D5CC)]
	public static void OpenWhenPlayerNear(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 1) != 0 && host.IsPlayerNear(instance, 4900.0f) == 1)
		{
			DoaDoorCommon.Open(instance, true, memory, host);
		}
		DoaDoorCommon.StepFade(instance, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset), 0x100000, FadeOffset, memory);
	}

	/// <summary>
	/// The <c>0x0061D688</c> vtable slot <c>0x3C</c>: unless the latch bit is set and a player is within range 10000, sets state 3,
	/// hides the colliders and plays sound 0x442.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D688)]
	public static void HideUnlessPlayerNear(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DoaDoorCommon.HideUnlessPlayerNear(instance, true, memory, host);
	}

	/// <summary>
	/// The <c>0x0061D6D4</c> draw (vtable slot 2): when the draw check and the view check allow it, draws the posed model once the door
	/// has left state 0, else the four lamp panels, each with the lit or unlit texture list of its flag bit.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D6D4)]
	public static void Render(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!DoaDoorCommon.ShouldDraw(instance, memory, host))
		{
			return;
		}
		DoaDoorCommon.PlaceModel(instance, memory, host);
		if (memory.ReadUInt32(instance + DoaDoorCommon.StateOffset) != 0)
		{
			DoaDoorCommon.DrawPosed(instance, PairGlobal, memory, host);
			host.PopMatrix();
			return;
		}
		uint node = memory.ReadUInt32(memory.ReadUInt32(instance + DoaDoorCommon.ModelOffset) + 0x2C);
		for (int bit = 0x10; bit < 0x14; bit++)
		{
			bool lit = (memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & (1u << bit)) != 0;
			host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(PairGlobal) + (lit ? 4u : 0u)));
			host.PushMatrix();
			DoaDoorCommon.DrawNode(node, memory, host);
			uint second = memory.ReadUInt32(node + 0x2C);
			if (!lit)
			{
				DoaDoorCommon.BeginTranslucent(memory);
				host.SetRenderColor(instance + ColorOffset);
			}
			host.DisableRenderState();
			host.PushMatrix();
			DoaDoorCommon.DrawNode(second, memory, host);
			uint third = memory.ReadUInt32(second + 0x2C);
			host.PushMatrix();
			DoaDoorCommon.DrawNode(third, memory, host);
			host.PopMatrix();
			host.PopMatrix();
			host.RestoreRenderState();
			if (!lit)
			{
				host.SetRenderColor(DoaDoorCommon.DefaultColor);
				DoaDoorCommon.EndTranslucent(memory);
			}
			host.PopMatrix();
			node = memory.ReadUInt32(node + 0x30);
		}
		host.PopMatrix();
	}

	/// <summary>The <c>0x0061D880</c> teardown: frees the texture pair (its list, then itself) and deletes the model archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061D880)]
	public static void ReleaseResources(INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DoaDoorCommon.ReleasePair(PairGlobal, memory, host);
		DoaDoorCommon.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>
	/// The <c>0x0061D948</c> constructor: runs the door base constructor, stores the vtable and owner, applies the spawn, takes the model,
	/// textures and motion from the archive, derives the frame count and speed, sets up the colliders and clamps the lamp count at +0x88 to 0 to 4.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061D948)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = DoaDoorCommon.BeginConstruct(instance, argument, spawn, Vtable, OwnerGlobal, ArchiveGlobal, memory, host);
		DoaDoorCommon.TakeMotion(instance, archive, memory, host);
		DoaDoorCommon.SetUpColliders(instance, ColliderTable, host);
		host.FinishConstruction(instance);
		memory.WriteUInt32(instance + ColorOffset, 0x3F800000);
		int lamps = Math.Clamp(unchecked((int)memory.ReadUInt32(instance + DoaDoorCommon.LightLimitOffset)), 0, 4);
		memory.WriteUInt32(instance + DoaDoorCommon.LightLimitOffset, unchecked((uint)lamps));
		memory.WriteUInt32(instance + FadeOffset, 0x3F800000);
		memory.WriteUInt32(instance + LitCountOffset, unchecked((uint)lamps));
		memory.WriteUInt32(instance + 0xE4, 0x3F800000);
		memory.WriteUInt32(instance + UnlitCountOffset, unchecked((uint)(4 - lamps)));
		memory.WriteUInt32(instance + 0xE8, 0x3F800000);
		return instance;
	}

	/// <summary>
	/// The <c>0x0061DAA0</c> vtable slot 4 (two stack arguments, the second unused): when the event word at <paramref name="record"/> is 1,
	/// latches the door and lights all four lamps.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The native address of the event record.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0061DAA0)]
	public static void OnSwitchEvent(uint instance, uint record, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if ((short)memory.ReadUInt16(record) == 1)
		{
			memory.WriteUInt32(instance + DoaDoorCommon.FlagsOffset, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) | 0x000F0001);
		}
	}

	/// <summary>
	/// The <c>0x0061DAC0</c> loader: allocates the texture pair and builds the model archive (the alternate one when the lobby flag is set
	/// and the alternate model applies), loads the texture list and takes the archive's own list as the second entry.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DAC0)]
	public static void LoadResources(INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(PairGlobal, host.New(DoaDoorCommon.PairSize));
		bool alternate = DoaDoorCommon.UseAlternate(true, memory, host);
		DoaDoorCommon.LoadArchive(ArchiveGlobal, alternate ? AlternateDescriptor : Descriptor, memory, host);
		DoaDoorCommon.LoadWithPair(PairGlobal, ArchiveGlobal, alternate ? AlternateTextureName : TextureName, memory, host);
	}
}

/// <summary>The second doa door (model <c>fs_obj_do_doa02r</c>, vtable <c>0x00B27580</c>), a fading door drawn with a posed or a panel model.</summary>
public static class Doa02DoorObject
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B27580;

	/// <summary>The global holding the pair of texture lists.</summary>
	public const uint PairGlobal = 0x00A8EC20;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC24;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerGlobal = 0x009C5290;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5294;

	/// <summary>The archive descriptor used with the alternate model.</summary>
	public const uint AlternateDescriptor = 0x009C5280;

	/// <summary>The archive descriptor.</summary>
	public const uint Descriptor = 0x009C5260;

	/// <summary>The texture file the alternate model loads (<c>fs_obj_do_doa02r_a.gvm</c>).</summary>
	public const uint AlternateTextureName = 0x00930F0C;

	/// <summary>The texture file the loader loads (<c>fs_obj_do_doa02r.gvm</c>).</summary>
	public const uint TextureName = 0x00930F24;

	private const uint FadeOffset = 0xD8;
	private const uint ColorOffset = 0xD4;

	/// <summary>The <c>0x0061DC08</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DC08)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IDoaDoorHost host) =>
		DoaDoorCommon.DeletingDestroy(instance, flags, Vtable, memory, host);

	/// <summary>The <c>0x0061DC2C</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the door base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DC2C)]
	public static void Destroy(uint instance, INativeMemory memory, IDoaDoorHost host) =>
		DoaDoorCommon.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The <c>0x0061DC94</c> vtable slot <c>0x34</c>: fades the value at +0xD8 by 0.1 toward the end that bit 20 of the flags selects,
	/// then with the latch bit set and a player within range 4900 opens the door and plays sound 0x442.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DC94)]
	public static void OpenWhenPlayerNear(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint flags = DoaDoorCommon.StepFade(instance, memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset), 0x100000, FadeOffset, memory);
		if ((flags & 1) != 0 && host.IsPlayerNear(instance, 4900.0f) == 1)
		{
			DoaDoorCommon.Open(instance, true, memory, host);
		}
	}

	/// <summary>
	/// The <c>0x0061DD40</c> vtable slot <c>0x3C</c>: picks the unlatched or latched texture list, then unless the latch bit is set and a
	/// player is within range 10000 sets state 3, hides the colliders and plays sound 0x442.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DD40)]
	public static void HideUnlessPlayerNear(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool latched = (memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 1) != 0;
		memory.WriteUInt32(instance + DoaDoorCommon.TexturesOffset, memory.ReadUInt32(memory.ReadUInt32(PairGlobal) + (latched ? 4u : 0u)));
		DoaDoorCommon.HideUnlessPlayerNear(instance, true, memory, host);
	}

	/// <summary>
	/// The <c>0x0061DDCC</c> draw (vtable slot 2): when the draw check and the view check allow it, draws the posed model once the door
	/// has left state 0, else the two panel subtrees with the unlatched or latched texture list.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DDCC)]
	public static void Render(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!DoaDoorCommon.ShouldDraw(instance, memory, host))
		{
			return;
		}
		DoaDoorCommon.PlaceModel(instance, memory, host);
		if (memory.ReadUInt32(instance + DoaDoorCommon.StateOffset) == 0)
		{
			bool latched = (memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 1) != 0;
			host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(PairGlobal) + (latched ? 4u : 0u)));
			DrawPanels(instance, memory.ReadUInt32(memory.ReadUInt32(instance + DoaDoorCommon.ModelOffset) + 0x2C), memory, host);
			DrawPanels(instance, memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(instance + DoaDoorCommon.ModelOffset) + 0x2C) + 0x30), memory, host);
		}
		else
		{
			DoaDoorCommon.DrawPosed(instance, PairGlobal, memory, host);
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0061DE88</c> panel draw (thiscall, one argument, ret 4): draws a model record, then its two child records between the
	/// translucent render state with the fade color at +0xD4.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="node">The model record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DE88)]
	public static void DrawPanels(uint instance, uint node, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.PushMatrix();
		DoaDoorCommon.DrawNodeAt(node, memory, host);
		host.DisableRenderState();
		DoaDoorCommon.BeginTranslucent(memory);
		host.SetRenderColor(instance + ColorOffset);
		host.PushMatrix();
		uint child = memory.ReadUInt32(node + 0x2C);
		DoaDoorCommon.DrawNodeAt(child, memory, host);
		host.PopMatrix();
		host.PushMatrix();
		DoaDoorCommon.DrawNodeAt(memory.ReadUInt32(child + 0x30), memory, host);
		host.PopMatrix();
		host.SetRenderColor(DoaDoorCommon.DefaultColor);
		DoaDoorCommon.EndTranslucent(memory);
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>The <c>0x0061DF2C</c> teardown: frees the texture pair (its list, then itself) and deletes the model archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061DF2C)]
	public static void ReleaseResources(INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DoaDoorCommon.ReleasePair(PairGlobal, memory, host);
		DoaDoorCommon.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>
	/// The <c>0x0061DFF4</c> constructor: runs the door base constructor, stores the vtable and owner, applies the spawn, takes the model,
	/// textures and motion from the archive, derives the frame count and speed, sets up the colliders, runs vtable slot 17 and sets the
	/// four color scale values at +0xD4 to 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061DFF4)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = DoaDoorCommon.BeginConstruct(instance, argument, spawn, Vtable, OwnerGlobal, ArchiveGlobal, memory, host);
		DoaDoorCommon.TakeMotion(instance, archive, memory, host);
		DoaDoorCommon.SetUpColliders(instance, ColliderTable, host);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x44), []);
		DoaDoorCommon.SetColorScale(instance, memory, ColorOffset, 4);
		return instance;
	}

	/// <summary>
	/// The <c>0x0061E110</c> loader: allocates the texture pair and builds the model archive (the alternate one when the lobby flag is 1
	/// and the alternate model applies), loads the texture list and takes the archive's own list as the second entry.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E110)]
	public static void LoadResources(INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(PairGlobal, host.New(DoaDoorCommon.PairSize));
		bool alternate = DoaDoorCommon.UseAlternate(false, memory, host);
		DoaDoorCommon.LoadArchive(ArchiveGlobal, alternate ? AlternateDescriptor : Descriptor, memory, host);
		DoaDoorCommon.LoadWithPair(PairGlobal, ArchiveGlobal, alternate ? AlternateTextureName : TextureName, memory, host);
	}
}

/// <summary>The third doa door (model <c>fs_obj_do_doa03</c>, vtable <c>0x00B276A0</c>), a door that lifts and lowers.</summary>
public static class Doa03DoorObject
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B276A0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EC30;

	/// <summary>The global holding the lift speed per step.</summary>
	public const uint SlideSpeedGlobal = 0x00A8EC2C;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerGlobal = 0x009C5300;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5304;

	/// <summary>The archive descriptor used with the alternate model.</summary>
	public const uint AlternateDescriptor = 0x009C52F0;

	/// <summary>The archive descriptor.</summary>
	public const uint Descriptor = 0x009C52D0;

	private const uint HeightOffset = 0x3C;
	private const uint TargetHeightOffset = 0x54;
	private const uint FadeOffset = 0xD8;
	private const uint ColorOffset = 0xD4;

	/// <summary>The <c>0x0061E25C</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E25C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IDoaDoorHost host) =>
		DoaDoorCommon.DeletingDestroy(instance, flags, Vtable, memory, host);

	/// <summary>The <c>0x0061E280</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the door base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E280)]
	public static void Destroy(uint instance, INativeMemory memory, IDoaDoorHost host) =>
		DoaDoorCommon.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The <c>0x0061E2E8</c> vtable slot <c>0x34</c>: with the latch bit set and a player within range 4900 sets state 1 and the collider
	/// display; with it clear fades the value at +0xD8 by 0.1 toward the end that bit 16 of the flags selects.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E2E8)]
	public static void OpenWhenPlayerNear(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint flags = memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset);
		if ((flags & 1) == 0)
		{
			DoaDoorCommon.StepFade(instance, flags, 0x10000, FadeOffset, memory);
			return;
		}
		if (host.IsPlayerNear(instance, 4900.0f) == 1)
		{
			DoaDoorCommon.Open(instance, false, memory, host);
		}
	}

	/// <summary>
	/// The <c>0x0061E37C</c> vtable slot <c>0x38</c>: raises the height at +0x3C by the lift speed, or, once it is 60 or more above the
	/// target at +0x54, sets it to the target plus 60 and the state to 2; then plays sound 0x442 for the door.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E37C)]
	public static void Raise(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double height = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + HeightOffset));
		double target = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + TargetHeightOffset));
		if (height - target >= 60.0f)
		{
			memory.WriteUInt32(instance + HeightOffset, BitConverter.SingleToUInt32Bits((float)(60.0f + target)));
			memory.WriteUInt32(instance + DoaDoorCommon.StateOffset, 2);
		}
		else
		{
			double speed = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(SlideSpeedGlobal));
			memory.WriteUInt32(instance + HeightOffset, BitConverter.SingleToUInt32Bits((float)(height + speed)));
		}
		host.PlaySoundAt(DoaDoorCommon.OpenSound, instance, instance + DoaDoorCommon.PositionOffset, 0, 0);
	}

	/// <summary>
	/// The <c>0x0061E3D0</c> vtable slot <c>0x3C</c>: unless the latch bit is set and a player is within range 10000, sets state 3 and
	/// hides the colliders.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E3D0)]
	public static void HideUnlessPlayerNear(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DoaDoorCommon.HideUnlessPlayerNear(instance, false, memory, host);
	}

	/// <summary>
	/// The <c>0x0061E41C</c> vtable slot <c>0x40</c>: lowers the height at +0x3C by the lift speed while it is above the target at +0x54,
	/// else sets it to the target and the state to 0; then plays sound 0x442 for the door.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E41C)]
	public static void Lower(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double height = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + HeightOffset));
		double target = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + TargetHeightOffset));
		if (height - target > 0.0f)
		{
			double speed = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(SlideSpeedGlobal));
			memory.WriteUInt32(instance + HeightOffset, BitConverter.SingleToUInt32Bits((float)(height - speed)));
		}
		else
		{
			memory.WriteUInt32(instance + DoaDoorCommon.StateOffset, 0);
			memory.WriteUInt32(instance + HeightOffset, memory.ReadUInt32(instance + TargetHeightOffset));
		}
		host.PlaySoundAt(DoaDoorCommon.OpenSound, instance, instance + DoaDoorCommon.PositionOffset, 0, 0);
	}

	/// <summary>
	/// The <c>0x0061E468</c> draw (vtable slot 2): when the draw check and the view check allow it, draws the root model, then two
	/// translucent panels chosen by the latch bit, with the fade color at +0xD4.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E468)]
	public static void Render(uint instance, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!DoaDoorCommon.ShouldDraw(instance, memory, host))
		{
			return;
		}
		host.BindTextures(memory.ReadUInt32(instance + DoaDoorCommon.TexturesOffset));
		DoaDoorCommon.PlaceModel(instance, memory, host);
		DoaDoorCommon.DrawNodeAt(memory.ReadUInt32(instance + DoaDoorCommon.ModelOffset), memory, host);
		host.DisableRenderState();
		DoaDoorCommon.BeginTranslucent(memory);
		host.SetRenderColor(instance + ColorOffset);
		uint root = memory.ReadUInt32(instance + DoaDoorCommon.ModelOffset);
		uint panel = (memory.ReadUInt32(instance + DoaDoorCommon.FlagsOffset) & 1) != 0
			? memory.ReadUInt32(memory.ReadUInt32(root + 0x2C) + 0x30)
			: memory.ReadUInt32(root + 0x2C);
		DoaDoorCommon.DrawNodeAt(panel, memory, host);
		DoaDoorCommon.DrawNodeAt(memory.ReadUInt32(panel + 0x2C), memory, host);
		host.SetRenderColor(DoaDoorCommon.DefaultColor);
		DoaDoorCommon.EndTranslucent(memory);
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>The <c>0x0061E554</c> teardown: deletes the model archive when there is one and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E554)]
	public static void ReleaseResources(INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DoaDoorCommon.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>
	/// The <c>0x0061E5F0</c> constructor: runs the door base constructor, stores the vtable and owner, applies the spawn, takes the model and
	/// textures from the archive, sets up the colliders, runs vtable slot 17 and sets the four color scale values at +0xD4 to 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061E5F0)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DoaDoorCommon.BeginConstruct(instance, argument, spawn, Vtable, OwnerGlobal, ArchiveGlobal, memory, host);
		DoaDoorCommon.SetUpColliders(instance, ColliderTable, host);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x44), []);
		DoaDoorCommon.SetColorScale(instance, memory, ColorOffset, 4);
		return instance;
	}

	/// <summary>The <c>0x0061E6D0</c> initializer: sets the lift speed global to 1.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0061E6D0)]
	public static void ResetSlideSpeed(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(SlideSpeedGlobal, 0x3F800000);
	}

	/// <summary>
	/// The <c>0x0061E6DC</c> loader: builds the model archive (the alternate one when the lobby flag is 1 and the alternate model applies)
	/// and publishes it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E6DC)]
	public static void LoadResources(INativeMemory memory, IDoaDoorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool alternate = DoaDoorCommon.UseAlternate(false, memory, host);
		DoaDoorCommon.LoadArchive(ArchiveGlobal, alternate ? AlternateDescriptor : Descriptor, memory, host);
	}
}
