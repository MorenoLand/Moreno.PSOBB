using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native services the <see cref="LaserGuardObject"/> functions call.</summary>
public interface ILaserGuardHost
{
	/// <summary>0x007B4E84: removes the object from the field entity list (cdecl).</summary>
	void UnregisterFieldEntity(uint instance);

	/// <summary>0x007B9C8C: releases the colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x00619B10: the base destructor (thiscall).</summary>
	void DestroyBase(uint instance);

	/// <summary>0x005C2F74: frees the object (cdecl).</summary>
	void Free(uint instance);

	/// <summary>0x00807E78: the current episode index.</summary>
	int GetEpisode();

	/// <summary>0x008144B0: plays <paramref name="sound"/> for the object at <paramref name="position"/> (cdecl, five arguments).</summary>
	void PlaySound(uint sound, uint instance, uint position, uint third, uint fourth);

	/// <summary>0x0061347C: advances the texture animation frame at +0xB0 (thiscall).</summary>
	void AdvanceFrame(uint instance);

	/// <summary>0x007B52C4: ors <paramref name="bits"/> into the flags of collider <paramref name="collider"/> (thiscall).</summary>
	void SetColliderFlags(uint instance, int collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall).</summary>
	void ClearColliderFlags(uint instance, int collider, uint bits);

	/// <summary>The object's vtable slot <c>0x24</c>: whether it is in view, given the two draw-check floats (thiscall).</summary>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082D838: translates the current matrix to the vector at <paramref name="position"/> (ecx).</summary>
	void Translate(uint position);

	/// <summary>0x0082D8BC: rotates matrix <paramref name="matrix"/> (ecx) about Y by <paramref name="angle"/> (edx).</summary>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00829CC8: binds the texture list (ecx).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082DBAC: begins a model draw.</summary>
	void BeginModelDraw();

	/// <summary>0x0083BD00: draws <paramref name="model"/> (ecx) with the texture animation record (edx) at <paramref name="frame"/>.</summary>
	void DrawAnimatedModel(uint model, uint textureRecord, uint frame);

	/// <summary>0x0082DAB0: ends the model draw.</summary>
	void EndModelDraw();

	/// <summary>0x00831758: draws <paramref name="model"/> (ecx).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	void ReleaseTextures(uint textures);

	/// <summary>0x00857E98: frees a heap block (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>0x004066A8: the archive's deleting destructor (thiscall).</summary>
	void DestroyArchive(uint archive, uint flags);

	/// <summary>0x00619DF0: the base constructor (thiscall).</summary>
	void ConstructBase(uint instance, uint parent);

	/// <summary>0x007BA33C (vtable slot 5, called directly): applies the spawn argument (thiscall).</summary>
	void ApplyArgument(uint instance, uint argument);

	/// <summary>0x005B8610: the archive's model <paramref name="index"/> (thiscall).</summary>
	uint GetModel(uint archive, int index);

	/// <summary>0x005B8638: the archive's texture animation record <paramref name="index"/> (thiscall; frame count at +4).</summary>
	uint GetTextureRecord(uint archive, int index);

	/// <summary>0x007B9A88: initializes <paramref name="count"/> colliders from <paramref name="table"/> (thiscall).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: adds the object to the collision list (cdecl).</summary>
	void AddToCollisionList(uint instance);

	/// <summary>0x007B4F54: registers the object as a field entity (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>The object's vtable slot <c>0x44</c> (<c>0x0061C84C</c>), run by the constructor.</summary>
	void RunSlot44(uint instance);

	/// <summary>0x008581C5: operator new (cdecl); zero on failure.</summary>
	uint AllocateMemory(int size);

	/// <summary>0x005B7A84: loads the archive (thiscall, five arguments).</summary>
	void LoadArchive(uint archive, int mode, uint name, uint third, uint fourth, uint fifth);

	/// <summary>0x008009DC: loads a texture list file (cdecl).</summary>
	uint LoadTextures(uint name);

	/// <summary>0x005B8624: the archive's texture list <paramref name="index"/> (thiscall).</summary>
	uint GetTextures(uint archive, int index);
}

/// <summary>
/// The laser guard map object whose vtable is <c>0x00B24FC0</c> (constructor <c>0x00612FE4</c>, textures
/// <c>fs_obj_laz_guard_r.gvm</c>): an animated beam that switches between an on (texture block +4) and off (texture
/// block +0) look through vtable slots 13..16, each also playing the episode's sound. Its archive, shared model and
/// texture block are loaded once (<c>0x006130E8</c>) and released by <c>0x00612F1C</c>. The object is addressed
/// natively through <see cref="INativeMemory"/>.
/// </summary>
public static partial class LaserGuardObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24FC0;

	/// <summary>The collider table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C4874;

	/// <summary>The archive name record passed to <c>0x005B7A84</c>.</summary>
	public const uint ArchiveName = 0x009C4860;

	/// <summary>The address of the string <c>fs_obj_laz_guard_r.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092FF64;

	/// <summary>The per-episode sound id table (dwords).</summary>
	public const uint SoundTable = 0x0092FEA0;

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The size of the texture block (gvm list, on list, off list).</summary>
	public const int TextureBlockSize = 0xC;

	/// <summary>The offset of the current texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position (three floats).</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the Y rotation.</summary>
	public const int RotationYOffset = 0x60;

	/// <summary>The offset of the switch state (0..3).</summary>
	public const int SwitchStateOffset = 0xAC;

	/// <summary>The offset of the float animation frame.</summary>
	public const int FrameOffset = 0xB0;

	/// <summary>The offset of the float last frame (frame count minus one).</summary>
	public const int LastFrameOffset = 0xB4;

	/// <summary>The offset of the float frame step the constructor sets to 2.</summary>
	public const int FrameStepOffset = 0xB8;

	/// <summary>The offset of the texture animation record.</summary>
	public const int TextureRecordOffset = 0xBC;

	/// <summary>The offset of the first draw-check float.</summary>
	public const int DrawCheckFirstOffset = 0xC0;

	/// <summary>The offset of the second draw-check float.</summary>
	public const int DrawCheckSecondOffset = 0xC4;

	/// <summary>The offset of the option flags (bit 0 inverts the on/off look).</summary>
	public const int OptionsOffset = 0xD0;

	/// <summary>Gets or sets the type-table word at <c>0x009C4870</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4870)]
	public static uint TypeName { get; set; } = 0x00A8EA54;

	/// <summary>Gets or sets the first tuning float set to 1.0 by <see cref="InitializeParameters"/> (<c>0x00A8EA38</c>).</summary>
	[OriginalGlobal(0x00A8EA38)]
	public static float ParameterA { get; set; }

	/// <summary>Gets or sets the second tuning float set to 8.0 by <see cref="InitializeParameters"/> (<c>0x00A8EA3C</c>).</summary>
	[OriginalGlobal(0x00A8EA3C)]
	public static float ParameterB { get; set; }

	/// <summary>Gets or sets the third tuning float set to 1.5 by <see cref="InitializeParameters"/> (<c>0x00A8EA40</c>).</summary>
	[OriginalGlobal(0x00A8EA40)]
	public static float ParameterC { get; set; }

	/// <summary>Gets or sets the address of the 12-byte texture block (gvm list, on list, off list) (<c>0x00A8EA48</c>).</summary>
	[OriginalGlobal(0x00A8EA48)]
	public static uint TextureBlock { get; set; }

	/// <summary>Gets or sets the archive's model 0, drawn over every guard (<c>0x00A8EA4C</c>).</summary>
	[OriginalGlobal(0x00A8EA4C)]
	public static uint SharedModel { get; set; }

	/// <summary>Gets or sets the loaded archive object (<c>0x00A8EA50</c>).</summary>
	[OriginalGlobal(0x00A8EA50)]
	public static uint Archive { get; set; }

	/// <summary>The <c>0x00612D18</c> static initializer: sets the three tuning floats to 1.0, 8.0 and 1.5.</summary>
	[Original(0x00612D18)]
	public static void InitializeParameters()
	{
		ParameterA = 1.0f;
		ParameterB = 8.0f;
		ParameterC = 1.5f;
	}

	/// <summary>The <c>0x00612D38</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612D38)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILaserGuardHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x00612D5C</c> destructor: stores <see cref="Vtable"/>, unregisters the field entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs the base destructor (<c>0x00619B10</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612D5C)]
	public static void Destroy(uint instance, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00612DC4</c> handler (vtable slot 13): advances the frame (<c>0x0061347C</c>), plays the switch sound
	/// (<see cref="PlaySwitchSound"/>) and, when option bit 0 is set, enters state 1, sets collider flag 8
	/// (<c>0x007B52C4</c>) and shows the on textures (texture block +4).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612DC4)]
	public static void SwitchOn(uint instance, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.AdvanceFrame(instance);
		PlaySwitchSound(instance, memory, host);
		if ((memory.ReadUInt32(instance + OptionsOffset) & 1) == 0)
			return;
		memory.WriteUInt32(instance + SwitchStateOffset, 1);
		host.SetColliderFlags(instance, 0, 8);
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(TextureBlock + 4));
	}

	/// <summary>The <c>0x00612E04</c> switch sound: plays the sound the table at <see cref="SoundTable"/> holds for the episode (<c>0x00807E78</c>) at the position (<c>0x008144B0</c> with <c>(sound, this, this + 0x38, 0, 0)</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory (the sound table is read through it).</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612E04)]
	public static void PlaySwitchSound(uint instance, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int episode = host.GetEpisode();
		uint sound = memory.ReadUInt32(unchecked(SoundTable + (uint)episode * 4));
		host.PlaySound(sound, instance, instance + PositionOffset, 0, 0);
	}

	/// <summary>The <c>0x00612E28</c> handler (vtable slot 14): advances the frame, plays the switch sound and enters state 2.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612E28)]
	public static void SwitchHold(uint instance, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.AdvanceFrame(instance);
		PlaySwitchSound(instance, memory, host);
		memory.WriteUInt32(instance + SwitchStateOffset, 2);
	}

	/// <summary>
	/// The <c>0x00612E48</c> handler (vtable slot 15): advances the frame, plays the switch sound and, when option bit 0
	/// is clear, enters state 3, clears collider flag 8 (<c>0x007B52EC</c>) and shows the off textures (texture block +0).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612E48)]
	public static void SwitchOff(uint instance, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.AdvanceFrame(instance);
		PlaySwitchSound(instance, memory, host);
		if ((memory.ReadUInt32(instance + OptionsOffset) & 1) != 0)
			return;
		memory.WriteUInt32(instance + SwitchStateOffset, 3);
		host.ClearColliderFlags(instance, 0, 8);
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(TextureBlock));
	}

	/// <summary>The <c>0x00612E84</c> handler (vtable slot 16): advances the frame, enters state 0 and plays the switch sound.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612E84)]
	public static void SwitchReset(uint instance, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.AdvanceFrame(instance);
		memory.WriteUInt32(instance + SwitchStateOffset, 0);
		PlaySwitchSound(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x00612EA4</c> draw (vtable slot 2): when vtable slot <c>0x24</c> passes with the draw-check floats,
	/// pushes the matrix, translates to the position, rotates by +0x60, binds the object's textures, draws the model at
	/// +0x34 with the texture animation record at +0xBC and frame +0xB0, then binds the off textures (texture block +8)
	/// and draws <see cref="SharedModel"/>, and pops the matrix.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612EA4)]
	public static void Draw(uint instance, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, memory.ReadUInt32(instance + DrawCheckFirstOffset), memory.ReadUInt32(instance + DrawCheckSecondOffset)) == 0)
			return;
		host.PushMatrix();
		host.Translate(instance + PositionOffset);
		host.RotateY(0, memory.ReadUInt32(instance + RotationYOffset));
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		host.BeginModelDraw();
		host.DrawAnimatedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + TextureRecordOffset), memory.ReadUInt32(instance + FrameOffset));
		host.EndModelDraw();
		host.BindTextures(memory.ReadUInt32(TextureBlock + 8));
		host.DrawModel(SharedModel);
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00612F1C</c> resource release: with a texture block, releases its gvm list (<c>0x00800B5C</c>), frees
	/// the block (<c>0x00857E98</c>) and clears it; with an archive, runs its deleting destructor with 1
	/// (<c>0x004066A8</c>) and clears it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612F1C)]
	public static void ReleaseResources(INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (TextureBlock != 0)
		{
			host.ReleaseTextures(memory.ReadUInt32(TextureBlock));
			if (TextureBlock != 0)
			{
				host.FreeMemory(TextureBlock);
				TextureBlock = 0;
			}
		}
		if (Archive != 0)
		{
			host.DestroyArchive(Archive, 1);
			Archive = 0;
		}
	}

	/// <summary>
	/// The <c>0x00612FE4</c> constructor (thiscall, two arguments): base constructor (<c>0x00619DF0</c>),
	/// <see cref="Vtable"/> and <see cref="TypeName"/>, the spawn argument (<c>0x007BA33C</c>), model 1 of the archive at
	/// +0x34, the off textures at +0x24, texture animation record 0 at +0xBC, frame step 2.0, last frame = the record's
	/// unsigned frame count minus one (as a float), the colliders from <see cref="ColliderTable"/>, the collision list
	/// (<c>0x007B999C</c>), field entity registration, vtable slot <c>0x44</c>, and draw-check floats 400 and 40.
	/// Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent passed to the base constructor.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00612FE4)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, TypeName);
		host.ApplyArgument(instance, argument);
		memory.WriteUInt32(instance + ModelOffset, host.GetModel(Archive, 1));
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(TextureBlock));
		uint record = host.GetTextureRecord(Archive, 0);
		memory.WriteUInt32(instance + TextureRecordOffset, record);
		memory.WriteUInt32(instance + FrameStepOffset, 0x40000000);
		float last = (float)((double)memory.ReadUInt32(record + 4) + -1.0);
		memory.WriteUInt32(instance + LastFrameOffset, BitConverter.SingleToUInt32Bits(last));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.AddToCollisionList(instance);
		host.RegisterFieldEntity(instance);
		host.RunSlot44(instance);
		memory.WriteUInt32(instance + DrawCheckFirstOffset, 0x43C80000);
		memory.WriteUInt32(instance + DrawCheckSecondOffset, 0x42200000);
		return instance;
	}

	/// <summary>
	/// The <c>0x006130E8</c> resource load: allocates the archive (0x440 bytes, <c>0x008581C5</c>) and loads it
	/// (<c>0x005B7A84</c> with <c>(1, 0x9C4860, 0, 0, 0)</c>) when the allocation succeeds, stores it (or zero) in
	/// <see cref="Archive"/>, stores model 0 in <see cref="SharedModel"/>, allocates the 12-byte texture block and fills
	/// it with the loaded <c>fs_obj_laz_guard_r.gvm</c> list (<c>0x008009DC</c>) and the archive's texture lists 1 and 0
	/// (<c>0x005B8624</c>).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006130E8)]
	public static void LoadResources(INativeMemory memory, ILaserGuardHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateMemory(ArchiveSize);
		if (archive != 0)
			host.LoadArchive(archive, 1, ArchiveName, 0, 0, 0);
		Archive = archive;
		SharedModel = host.GetModel(archive, 0);
		TextureBlock = host.AllocateMemory(TextureBlockSize);
		memory.WriteUInt32(TextureBlock, host.LoadTextures(TextureFileName));
		memory.WriteUInt32(TextureBlock + 4, host.GetTextures(Archive, 1));
		memory.WriteUInt32(TextureBlock + 8, host.GetTextures(Archive, 0));
	}
}
