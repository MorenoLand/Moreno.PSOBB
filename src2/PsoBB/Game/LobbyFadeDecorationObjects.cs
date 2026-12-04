using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the lobby fade decoration objects (the aquarium, tree and bell, vtables <c>0x00B361C0</c>, <c>0x00B36290</c> and <c>0x00B36360</c>) at
/// <c>0x00673264..0x00673D3B</c>.
/// </summary>
public interface ILobbyFadeDecorationHost : INativeObjectHost
{
	/// <summary>0x004066A8: deletes an archive object (thiscall, one argument, ret 4; the argument is 1).</summary>
	void DeleteArchive(uint archive);

	/// <summary>0x006132E4: the map object base constructor (thiscall, the parent, ret 4).</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>0x006131F4: the map object base destructor (thiscall).</summary>
	void DestroyMapObject(uint instance);

	/// <summary>0x007BA33C: applies the spawn record to the object (thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint instance, uint spawn);

	/// <summary>0x0082D7B0: pushes the transformation stack (cdecl).</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the transformation stack (cdecl).</summary>
	void PopMatrix();

	/// <summary>0x00830CD8: loads the identity into a matrix (thiscall, 0 stands for the stack head).</summary>
	void LoadIdentity(uint matrix);

	/// <summary>0x0082D838: translates the stack head by the vector at <paramref name="vector"/> (thiscall).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates the matrix about the Y axis (thiscall on <paramref name="matrix"/>, the angle in edx).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales the matrix (thiscall on <paramref name="matrix"/>, three float bit patterns on the stack, ret 0xC).</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00830AA0: transforms the point by the stack head in place (thiscall with ecx 0, the point in edx and on the stack, ret 4).</summary>
	void TransformPointInPlace(Span<uint> point);

	/// <summary>0x00509590: spawns an effect at the position record with the given effect id (cdecl, record address and id); returns the effect or zero.</summary>
	uint SpawnEffect(ReadOnlySpan<uint> position, uint effectId);

	/// <summary>0x00508F48: sets bit 0 of the effect's word at +0x2C (thiscall).</summary>
	void SetEffectFlag(uint effect);

	/// <summary>0x00509580: clears bit 0 of the effect's word at +0x2C (thiscall).</summary>
	void ClearEffectFlag(uint effect);

	/// <summary>0x004F7C84: whether the debug display is on (cdecl); the callers discard the answer.</summary>
	uint IsDebugDisplayEnabled();

	/// <summary>0x00671008: whether bit 1 of the lobby event word is set (cdecl).</summary>
	uint IsLobbyEventBit1Set();

	/// <summary>0x00671024: whether bit 2 of the lobby event word is set (cdecl).</summary>
	uint IsLobbyEventBit2Set();

	/// <summary>0x00671040: whether the lobby mode is non-zero (cdecl).</summary>
	uint IsLobbyModeActive();

	/// <summary>0x00670FB8: the lobby mode number (cdecl); 10 selects the bell's lit state.</summary>
	uint GetLobbyMode();

	/// <summary>0x00671000: the lobby texture list (cdecl).</summary>
	uint GetLobbyTextureList();

	/// <summary>0x008581C5: operator new (cdecl, size).</summary>
	uint AllocateRaw(uint size);

	/// <summary>0x005B7A84: constructs an archive object (thiscall, five arguments: a mode, the file table and three zeros, ret 0x14).</summary>
	void ConstructArchive(uint archive, uint mode, uint table);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion record of archive entry <paramref name="index"/> (thiscall, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00829CC8: makes a texture list current (thiscall).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082DBAC: sets render state 0x1C to 0 through the device (cdecl).</summary>
	void DisableRenderLayer();

	/// <summary>0x0082DAB0: sets render state 0x1C to 1 unless the flag at 0x00ACBF14 is set (cdecl).</summary>
	void RestoreRenderLayer();

	/// <summary>0x00831758: draws a model (thiscall).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws an animated model at a frame (thiscall on the model, the motion in edx, the frame bits on the stack, ret 4).</summary>
	void DrawAnimatedModel(uint model, uint motion, uint frameBits);
}

/// <summary>The lobby fade decoration objects' shared field offsets and effect ids.</summary>
internal static class LobbyFadeDecorationFields
{
	public const uint StateOffset = 0xC8, AlphaOffset = 0xCC, TexturesOffset = 0x24, ModelOffset = 0x34, PositionOffset = 0x38, AngleOffset = 0x60;

	public const uint FirstEffectOffset = 0xD4, SecondEffectOffset = 0xD8, EffectId = 0x222;

	public const uint ArchiveEntriesOffset = 0x42C, ArchiveMode = 5, ArchiveSize = 0x440, ParentGlobal = 0x00ACA350;

	public const uint HiddenState = 0, FadingInState = 2, VisibleState = 3, FadingOutState = 1;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Starts a fade-in step: the state becomes visible at alpha 1.</summary>
	public static void ShowFully(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + StateOffset, VisibleState);
		memory.WriteUInt32(instance + AlphaOffset, 0x3F800000);
	}

	/// <summary>Ends a fade-out step: the state becomes hidden at alpha 0.</summary>
	public static void HideFully(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + StateOffset, HiddenState);
		memory.WriteUInt32(instance + AlphaOffset, 0);
	}

	/// <summary>The effect pair both the aquarium constructor creates, at the given local position: spawns, stores and flags the effect.</summary>
	public static void SpawnPositionedEffect(uint instance, uint slotOffset, ReadOnlySpan<uint> local, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		Span<uint> point = stackalloc uint[3];
		local.CopyTo(point);
		host.PushMatrix();
		host.LoadIdentity(0);
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.TransformPointInPlace(point);
		memory.WriteUInt32(instance + slotOffset, host.SpawnEffect(point, EffectId));
		host.PopMatrix();
		uint effect = memory.ReadUInt32(instance + slotOffset);
		if (effect != 0)
			host.SetEffectFlag(effect);
	}

	/// <summary>The shared archive loader: allocates and constructs the archive, stores it and the lobby texture list in the class globals.</summary>
	public static uint LoadArchive(uint archiveGlobal, uint texturesGlobal, uint table, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint archive = host.AllocateRaw(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, ArchiveMode, table);
		memory.WriteUInt32(archiveGlobal, archive);
		uint textures = host.GetLobbyTextureList();
		memory.WriteUInt32(texturesGlobal, textures);
		return textures;
	}

	/// <summary>The shared model setup of the tree and bell constructors: reads the first model of the archive and the texture list.</summary>
	public static void TakeArchiveModel(uint instance, uint archiveGlobal, uint texturesGlobal, INativeMemory memory)
	{
		uint archive = memory.ReadUInt32(archiveGlobal);
		uint textures = memory.ReadUInt32(texturesGlobal);
		memory.WriteUInt32(instance + ModelOffset, memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveEntriesOffset) + 8));
		memory.WriteUInt32(instance + TexturesOffset, textures);
	}
}

/// <summary>
/// The lobby aquarium decoration (vtable <c>0x00B361C0</c>, 0xDC bytes, archive <c>bm_obj_lobby_suisou.bml</c>): a model that fades in and out by a lobby event bit and keeps two bubble effects at +0xD4 and +0xD8.
/// </summary>
public static class LobbyAquariumFadeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B361C0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xDC;

	/// <summary>The globals holding the loaded archive and the lobby texture list.</summary>
	public const uint ArchiveGlobal = 0x00A8FE34, TexturesGlobal = 0x00A8FE30;

	/// <summary>The dword stored at +4 and the archive file table.</summary>
	public const uint NameGlobal = 0x009C9814, ArchiveTable = 0x009C9804;

	/// <summary>The address of the vtable slot 5 pointer the constructor calls (the spawn record function).</summary>
	public const uint SpawnSlot = 0x00B361D4;

	/// <summary>The fade-in limit and step, then the fade-out limit and step.</summary>
	public const uint FadeInLimitGlobal = 0x0093A88C, FadeInStepGlobal = 0x0093A890, FadeOutLimitGlobal = 0x0093A894, FadeOutStepGlobal = 0x0093A898;

	/// <summary>The 0x00673264 function: deletes the archive in <see cref="ArchiveGlobal"/> and clears the global; does nothing while it is empty.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673264)]
	public static void ReleaseArchive(INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00673284 factory (cdecl, one argument): allocates the object and runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00673284)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(LobbyFadeDecorationFields.ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x00673300 constructor (thiscall, parent and spawn record, ret 8): runs the map object base constructor, stores the vtable and name, applies the spawn record, spawns the two bubble effects (effect 0x222 at local
	/// (0, 0, 60) and (0, 0, -60), each flagged) and sets the state from the lobby mode (0 when active, else 3), the alpha to 1, the model from the archive and the texture list. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00673300)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(NameGlobal));
		host.ApplySpawnRecord(instance, spawn);
		LobbyFadeDecorationFields.SpawnPositionedEffect(instance, LobbyFadeDecorationFields.FirstEffectOffset, [0, 0, 0x42700000], memory, host);
		LobbyFadeDecorationFields.SpawnPositionedEffect(instance, LobbyFadeDecorationFields.SecondEffectOffset, [0, 0, 0xC2700000], memory, host);
		memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, host.IsLobbyModeActive() != 0 ? LobbyFadeDecorationFields.HiddenState : LobbyFadeDecorationFields.VisibleState);
		LobbyFadeDecorationFields.TakeArchiveModel(instance, ArchiveGlobal, TexturesGlobal, memory);
		memory.WriteUInt32(instance + LobbyFadeDecorationFields.AlphaOffset, 0x3F800000);
		return instance;
	}

	/// <summary>
	/// The 0x006734AC function (vtable slot 1): queries the debug display (discarded), then steps the fade: hidden turns to fading-in when lobby event bit 2 is set; fading-in adds the step to the alpha and turns visible at alpha 1 once it
	/// reaches the limit; visible turns to fading-out when event bit 1 is set; fading-out adds its step and turns hidden at alpha 0 once the sum is not above its limit. Then runs <see cref="UpdateEffects"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006734AC)]
	public static void Update(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		host.IsDebugDisplayEnabled();
		uint state = memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset);
		if (state == 0)
		{
			if (host.IsLobbyEventBit2Set() != 0)
				memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, LobbyFadeDecorationFields.FadingInState);
		}
		else if (state == LobbyFadeDecorationFields.FadingInState)
		{
			double alpha = (double)LobbyFadeDecorationFields.ReadSingle(memory, FadeInStepGlobal) + LobbyFadeDecorationFields.ReadSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset);
			if (!(alpha >= LobbyFadeDecorationFields.ReadSingle(memory, FadeInLimitGlobal)))
				LobbyFadeDecorationFields.WriteSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset, (float)alpha);
			else
				LobbyFadeDecorationFields.ShowFully(instance, memory);
		}
		else if (state == LobbyFadeDecorationFields.FadingOutState)
		{
			double alpha = (double)LobbyFadeDecorationFields.ReadSingle(memory, FadeOutStepGlobal) + LobbyFadeDecorationFields.ReadSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset);
			if (alpha > LobbyFadeDecorationFields.ReadSingle(memory, FadeOutLimitGlobal))
				LobbyFadeDecorationFields.WriteSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset, (float)alpha);
			else
				LobbyFadeDecorationFields.HideFully(instance, memory);
		}
		else if (host.IsLobbyEventBit1Set() != 0)
		{
			memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, LobbyFadeDecorationFields.FadingOutState);
		}
		UpdateEffects(instance, memory, host);
	}

	/// <summary>The 0x0067356C function: while the state is not visible (3) sets flag bit 0 of each existing bubble effect, otherwise clears it.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067356C)]
	public static void UpdateEffects(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		bool visible = memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset) == LobbyFadeDecorationFields.VisibleState;
		uint first = memory.ReadUInt32(instance + LobbyFadeDecorationFields.FirstEffectOffset);
		if (first != 0)
		{
			if (visible)
				host.ClearEffectFlag(first);
			else
				host.SetEffectFlag(first);
		}
		uint second = memory.ReadUInt32(instance + LobbyFadeDecorationFields.SecondEffectOffset);
		if (second != 0)
		{
			if (visible)
				host.ClearEffectFlag(second);
			else
				host.SetEffectFlag(second);
		}
	}

	/// <summary>
	/// The 0x006735BC function (vtable slot 2): draws nothing while the state is 0 or no texture list is held; otherwise switches the render layer off, binds the texture list, positions and turns the matrix, scales it by the alpha on X and Z
	/// unless the state is 3, draws the model and restores the layer.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006735BC)]
	public static void Draw(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		if (memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset) == 0)
			return;
		uint textures = memory.ReadUInt32(instance + LobbyFadeDecorationFields.TexturesOffset);
		if (textures == 0)
			return;
		host.DisableRenderLayer();
		host.BindTextures(textures);
		host.PushMatrix();
		host.TranslateMatrix(instance + LobbyFadeDecorationFields.PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + LobbyFadeDecorationFields.AngleOffset));
		if (memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset) != LobbyFadeDecorationFields.VisibleState)
		{
			uint alpha = memory.ReadUInt32(instance + LobbyFadeDecorationFields.AlphaOffset);
			host.ScaleMatrix(0, alpha, 0x3F800000, alpha);
		}
		host.DrawModel(memory.ReadUInt32(instance + LobbyFadeDecorationFields.ModelOffset));
		host.PopMatrix();
		host.RestoreRenderLayer();
	}

	/// <summary>The 0x00673628 function (cdecl): allocates and constructs the aquarium archive (mode 5), stores it in <see cref="ArchiveGlobal"/> and the lobby texture list in <see cref="TexturesGlobal"/>. Returns the texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The lobby texture list.</returns>
	[Original(0x00673628)]
	public static uint LoadArchive(INativeMemory memory, ILobbyFadeDecorationHost host) =>
		LobbyFadeDecorationFields.LoadArchive(ArchiveGlobal, TexturesGlobal, ArchiveTable, memory, host);
}

/// <summary>The lobby tree decoration (vtable <c>0x00B36290</c>, 0xD0 bytes, archive <c>bm_obj_lobby_tree.bml</c>): a model that fades in and out by the lobby event bits.</summary>
public static class LobbyTreeFadeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36290;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD0;

	/// <summary>The globals holding the loaded archive and the lobby texture list.</summary>
	public const uint ArchiveGlobal = 0x00A8FE44, TexturesGlobal = 0x00A8FE40;

	/// <summary>The dword stored at +4 and the archive file table.</summary>
	public const uint NameGlobal = 0x009C9830, ArchiveTable = 0x009C9820;

	/// <summary>The fade-in limit and step, then the fade-out limit and step.</summary>
	public const uint FadeInLimitGlobal = 0x0093A8DC, FadeInStepGlobal = 0x0093A8E0, FadeOutLimitGlobal = 0x0093A8E4, FadeOutStepGlobal = 0x0093A8E8;

	/// <summary>The 0x006736BC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006736BC)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbyFadeDecorationHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006736E0 destructor: stores the vtable and runs the map object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006736E0)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMapObject(instance);
	}

	/// <summary>The 0x00673730 function: deletes the archive in <see cref="ArchiveGlobal"/> and clears the global; does nothing while it is empty.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673730)]
	public static void ReleaseArchive(INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00673750 factory (cdecl, one argument): allocates the object and runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00673750)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(LobbyFadeDecorationFields.ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x006737CC constructor (thiscall, parent and spawn record, ret 8): runs the map object base constructor, stores the vtable and name, applies the spawn record, sets the state from the lobby mode (0 when active, else 3), the alpha to 1,
	/// the model from the archive and the texture list. Reads the archive's entry table, which is out of bounds while <see cref="ArchiveGlobal"/> is empty. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006737CC)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(NameGlobal));
		host.ApplySpawnRecord(instance, spawn);
		memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, host.IsLobbyModeActive() != 0 ? LobbyFadeDecorationFields.HiddenState : LobbyFadeDecorationFields.VisibleState);
		memory.WriteUInt32(instance + LobbyFadeDecorationFields.AlphaOffset, 0x3F800000);
		LobbyFadeDecorationFields.TakeArchiveModel(instance, ArchiveGlobal, TexturesGlobal, memory);
		return instance;
	}

	/// <summary>The 0x00673888 function (vtable slot 1): steps the fade exactly as <see cref="LobbyAquariumFadeObject.Update"/> does, without the debug display query and the effects.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673888)]
	public static void Update(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint state = memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset);
		if (state == 0)
		{
			if (host.IsLobbyEventBit2Set() != 0)
				memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, LobbyFadeDecorationFields.FadingInState);
		}
		else if (state == LobbyFadeDecorationFields.FadingInState)
		{
			double alpha = (double)LobbyFadeDecorationFields.ReadSingle(memory, FadeInStepGlobal) + LobbyFadeDecorationFields.ReadSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset);
			if (!(alpha >= LobbyFadeDecorationFields.ReadSingle(memory, FadeInLimitGlobal)))
				LobbyFadeDecorationFields.WriteSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset, (float)alpha);
			else
				LobbyFadeDecorationFields.ShowFully(instance, memory);
		}
		else if (state == LobbyFadeDecorationFields.FadingOutState)
		{
			double alpha = (double)LobbyFadeDecorationFields.ReadSingle(memory, FadeOutStepGlobal) + LobbyFadeDecorationFields.ReadSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset);
			if (alpha > LobbyFadeDecorationFields.ReadSingle(memory, FadeOutLimitGlobal))
				LobbyFadeDecorationFields.WriteSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset, (float)alpha);
			else
				LobbyFadeDecorationFields.HideFully(instance, memory);
		}
		else if (host.IsLobbyEventBit1Set() != 0)
		{
			memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, LobbyFadeDecorationFields.FadingOutState);
		}
	}

	/// <summary>The 0x0067393C function (cdecl): allocates and constructs the tree archive (mode 5), stores it in <see cref="ArchiveGlobal"/> and the lobby texture list in <see cref="TexturesGlobal"/>. Returns the texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The lobby texture list.</returns>
	[Original(0x0067393C)]
	public static uint LoadArchive(INativeMemory memory, ILobbyFadeDecorationHost host) =>
		LobbyFadeDecorationFields.LoadArchive(ArchiveGlobal, TexturesGlobal, ArchiveTable, memory, host);
}

/// <summary>
/// The lobby bell decoration (vtable <c>0x00B36360</c>, 0xD4 bytes, archive <c>bm_obj_lobby_bell.bml</c>): a model that fades by the lobby mode and plays a looping motion (frame at +0xB0).
/// </summary>
public static class LobbyBellFadeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36360;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD4;

	/// <summary>The globals holding the loaded archive and the lobby texture list.</summary>
	public const uint ArchiveGlobal = 0x00A8FE54, TexturesGlobal = 0x00A8FE50;

	/// <summary>The dword stored at +4 and the archive file table.</summary>
	public const uint NameGlobal = 0x009C9858, ArchiveTable = 0x009C9848;

	/// <summary>The lobby mode that makes the bell visible.</summary>
	public const uint LitMode = 0xA;

	/// <summary>The offset of the motion frame.</summary>
	public const uint FrameOffset = 0xB0;

	/// <summary>The fade-in limit, step, then the fade-out limit and step.</summary>
	public const uint FadeInLimitGlobal = 0x0093A934, FadeInStepGlobal = 0x0093A938, FadeOutLimitGlobal = 0x0093A93C, FadeOutStepGlobal = 0x0093A940;

	/// <summary>The frame step, the wrap offset and the two-entry unsigned conversion table the motion update reads.</summary>
	public const uint FrameStepGlobal = 0x0093A92C, FrameLimitOffsetGlobal = 0x0093A930, UnsignedTableGlobal = 0x0093A920;

	/// <summary>The 0x006739D0 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006739D0)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbyFadeDecorationHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006739F4 destructor: stores the vtable and runs the map object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006739F4)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMapObject(instance);
	}

	/// <summary>The 0x00673A44 function: deletes the archive in <see cref="ArchiveGlobal"/> and clears the global; does nothing while it is empty.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673A44)]
	public static void ReleaseArchive(INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00673A64 factory (cdecl, one argument): allocates the object and runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00673A64)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(LobbyFadeDecorationFields.ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x00673AE0 constructor (thiscall, parent and spawn record, ret 8): runs the map object base constructor, stores the vtable and name, applies the spawn record, sets the state from the lobby mode (3 when it is 10, else 0), the
	/// alpha to 1 and the frame to 0. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00673AE0)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(NameGlobal));
		host.ApplySpawnRecord(instance, spawn);
		memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, host.GetLobbyMode() == LitMode ? LobbyFadeDecorationFields.VisibleState : LobbyFadeDecorationFields.HiddenState);
		memory.WriteUInt32(instance + LobbyFadeDecorationFields.AlphaOffset, 0x3F800000);
		memory.WriteUInt32(instance + FrameOffset, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00673B84 function (vtable slot 1): queries the debug display (discarded), then steps the fade like <see cref="LobbyAquariumFadeObject.Update"/> but triggered by the lobby mode being 10 (hidden turns to fading-in when it is,
	/// visible turns to fading-out when it is not), then advances the motion frame: the frame plus the step is kept while the motion length (unsigned count plus the wrap offset) is above it, otherwise it wraps by that length.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673B84)]
	public static void Update(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		host.IsDebugDisplayEnabled();
		uint state = memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset);
		if (state == 0)
		{
			if (host.GetLobbyMode() == LitMode)
				memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, LobbyFadeDecorationFields.FadingInState);
		}
		else if (state == LobbyFadeDecorationFields.FadingInState)
		{
			double alpha = (double)LobbyFadeDecorationFields.ReadSingle(memory, FadeInStepGlobal) + LobbyFadeDecorationFields.ReadSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset);
			if (!(alpha >= LobbyFadeDecorationFields.ReadSingle(memory, FadeInLimitGlobal)))
				LobbyFadeDecorationFields.WriteSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset, (float)alpha);
			else
				LobbyFadeDecorationFields.ShowFully(instance, memory);
		}
		else if (state == LobbyFadeDecorationFields.FadingOutState)
		{
			double alpha = (double)LobbyFadeDecorationFields.ReadSingle(memory, FadeOutStepGlobal) + LobbyFadeDecorationFields.ReadSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset);
			if (alpha > LobbyFadeDecorationFields.ReadSingle(memory, FadeOutLimitGlobal))
				LobbyFadeDecorationFields.WriteSingle(memory, instance + LobbyFadeDecorationFields.AlphaOffset, (float)alpha);
			else
				LobbyFadeDecorationFields.HideFully(instance, memory);
		}
		else if (host.GetLobbyMode() != LitMode)
		{
			memory.WriteUInt32(instance + LobbyFadeDecorationFields.StateOffset, LobbyFadeDecorationFields.FadingOutState);
		}
		uint record = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		double length = (double)(int)memory.ReadUInt32(record + 4);
		double advanced = (double)LobbyFadeDecorationFields.ReadSingle(memory, FrameStepGlobal) + LobbyFadeDecorationFields.ReadSingle(memory, instance + FrameOffset);
		uint sign = memory.ReadUInt32(record + 4) >> 31;
		double limit = length + LobbyFadeDecorationFields.ReadSingle(memory, UnsignedTableGlobal + 4 * sign) + LobbyFadeDecorationFields.ReadSingle(memory, FrameLimitOffsetGlobal);
		LobbyFadeDecorationFields.WriteSingle(memory, instance + FrameOffset, limit >= advanced ? (float)advanced : (float)(advanced - limit));
	}

	/// <summary>
	/// The 0x00673C88 function (vtable slot 2): draws nothing while the state is 0 or no texture list is held; otherwise switches the render layer off, binds the texture list, positions and turns the matrix, scales it by the alpha on X
	/// and Z unless the state is 3, draws the archive's first model and its second model animated by the first motion at the frame, and restores the layer.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673C88)]
	public static void Draw(uint instance, INativeMemory memory, ILobbyFadeDecorationHost host)
	{
		if (memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset) == 0)
			return;
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures == 0)
			return;
		host.DisableRenderLayer();
		host.BindTextures(textures);
		host.PushMatrix();
		host.TranslateMatrix(instance + LobbyFadeDecorationFields.PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + LobbyFadeDecorationFields.AngleOffset));
		if (memory.ReadUInt32(instance + LobbyFadeDecorationFields.StateOffset) != LobbyFadeDecorationFields.VisibleState)
		{
			uint alpha = memory.ReadUInt32(instance + LobbyFadeDecorationFields.AlphaOffset);
			host.ScaleMatrix(0, alpha, 0x3F800000, alpha);
		}
		host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		uint animated = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		host.DrawAnimatedModel(animated, motion, memory.ReadUInt32(instance + FrameOffset));
		host.PopMatrix();
		host.RestoreRenderLayer();
	}

	/// <summary>The 0x00673D3C function (cdecl): allocates and constructs the bell archive (mode 5), stores it in <see cref="ArchiveGlobal"/> and the lobby texture list in <see cref="TexturesGlobal"/>. Returns the texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The lobby texture list.</returns>
	[Original(0x00673D3C)]
	public static uint LoadArchive(INativeMemory memory, ILobbyFadeDecorationHost host) =>
		LobbyFadeDecorationFields.LoadArchive(ArchiveGlobal, TexturesGlobal, ArchiveTable, memory, host);
}
