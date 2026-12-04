using System;
using System.Runtime.InteropServices;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the Pilla blast task (vtable <c>0x00B38CF0</c>), the blast ring task (<c>0x00B38D50</c>), the Youlla companion task (<c>0x00B38DD0</c>), the composite blast task (<c>0x00B39460</c>) and the
/// entity helpers at <c>0x00684494..0x00685513</c>. Matrix, blend and render state operations act on the shared renderer state.
/// </summary>
public interface IPhotonBlastTailHost : INativeObjectHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The new block, or 0.</returns>
	uint New(int size);

	/// <summary>0x00857E98: frees a block (cdecl, one argument).</summary>
	/// <param name="block">The block.</param>
	void FreeMemory(uint block);

	/// <summary>0x007B4D18: the field entity of a slot index, or zero (cdecl, one argument).</summary>
	/// <param name="slot">The slot index.</param>
	/// <returns>The entity record, or 0.</returns>
	uint FindFieldEntity(uint slot);

	/// <summary>0x00683398: constructs the aura task in place (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="instance">The new task block.</param>
	/// <param name="owner">The owning blast task.</param>
	/// <param name="kind">The blast type.</param>
	/// <param name="position">The three raw floats of the start position (passed by pointer).</param>
	/// <param name="duration">The duration.</param>
	/// <param name="fadeStep">The raw float fade step.</param>
	void ConstructAuraTask(uint instance, uint owner, uint kind, ReadOnlySpan<uint> position, uint duration, uint fadeStep);

	/// <summary>0x006821F8: constructs the shockwave task in place (thiscall, record pointer, owner and slot, ret 12).</summary>
	/// <param name="instance">The new task block.</param>
	/// <param name="record">The twelve dwords of the spawn record (passed by pointer).</param>
	/// <param name="owner">The owning blast task.</param>
	/// <param name="slot">The slot word.</param>
	void ConstructShockwaveTask(uint instance, ReadOnlySpan<uint> record, uint owner, uint slot);

	/// <summary>0x0067C7D8: steps the blast sub-object (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void StepBlastSubObject(uint instance);

	/// <summary>0x007AA094: advances the object's animation (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void AdvanceAnimation(uint instance);

	/// <summary>0x0067CC34: refreshes the blast sub-object after the animation step (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void RefreshBlastSubObject(uint instance);

	/// <summary>0x0067C75C: sets the cutscene mode of the blast (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The blast task.</param>
	/// <param name="mode">The mode.</param>
	void SetCutsceneMode(uint instance, uint mode);

	/// <summary>0x0067D660: spawns the emitters of the blast (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The blast task.</param>
	/// <param name="kind">The emitter preset.</param>
	void SpawnEmitters(uint instance, uint kind);

	/// <summary>0x007B51C4: clears the transient entity hit buffer (cdecl, no arguments).</summary>
	void ClearHitBuffer();

	/// <summary>0x007B8980: runs the collider pass of the object (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void RunColliderPass(uint instance);

	/// <summary>0x0067D488: registers a target marker entry (cdecl, four arguments).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	/// <param name="fourth">The fourth argument.</param>
	void RegisterTargetMarker(uint first, uint second, uint third, uint fourth);

	/// <summary>0x008144B0: plays an entity sound (cdecl, five arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="source">The source object.</param>
	/// <param name="first">The first flag word.</param>
	/// <param name="second">The second flag word.</param>
	/// <param name="third">The third flag word.</param>
	void PlaySound(uint sound, uint source, uint first, uint second, uint third);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to <paramref name="vector"/> (<c>ecx</c>), in place.</summary>
	/// <param name="vector">The three floats of the target.</param>
	/// <param name="addend">The address of the added vector.</param>
	void AddVector(Span<float> vector, uint addend);

	/// <summary>0x0052DDAC: selects an entry of the archive object in <c>ecx</c> (thiscall, entry word and zero, ret 8).</summary>
	/// <param name="archive">The archive object.</param>
	/// <param name="entry">The sign-extended entry word.</param>
	void SelectArchiveEntry(uint archive, int entry);

	/// <summary>0x0052D584: constructs the archive object in place (thiscall, handle and zero, ret 8).</summary>
	/// <param name="instance">The new object block.</param>
	/// <param name="handle">The archive handle.</param>
	void ConstructArchiveObject(uint instance, uint handle);

	/// <summary>0x0082DBAC: switches the render state to the blast pass.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x00830B74: translates the matrix stack head by three raw floats (<c>ecx</c> zero, three arguments, ret 12).</summary>
	/// <param name="x">The first value.</param>
	/// <param name="y">The second value.</param>
	/// <param name="z">The third value.</param>
	void TranslateMatrixBy(uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates the matrix stack head around the vertical axis (<c>ecx</c> zero, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082E1E8: draws a model (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082FA9C: sets bit 0 of the renderer flag word at <c>0x00AE6DC8</c>.</summary>
	void BeginBlendPass();

	/// <summary>0x0082FAAC: clears bit 0 of the renderer flag word at <c>0x00AE6DC8</c>.</summary>
	void EndBlendPass();

	/// <summary>0x00830B08: stores a render stage value and forwards it (cdecl, one argument).</summary>
	/// <param name="value">The stage value.</param>
	void SetRenderStage(uint value);

	/// <summary>0x0082D6FC: stores the two blend factors at <c>0x00AF0360</c> (cdecl, two arguments).</summary>
	/// <param name="first">The first factor.</param>
	/// <param name="second">The second factor.</param>
	void SetBlendFactors(uint first, uint second);

	/// <summary>0x0082D710: stores the blend color at <c>0x00AF0370</c> from four dwords (cdecl, one pointer argument).</summary>
	/// <param name="color">The address of the four color dwords.</param>
	void SetBlendColor(uint color);

	/// <summary>0x0067D5E0: prepares the blast body for drawing (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void PrepareBodyDraw(uint instance);

	/// <summary>0x007AA668: draws the blast body (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void DrawBody(uint instance);

	/// <summary>0x0067CCC8: restores the blast body state after drawing (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void RestoreBodyState(uint instance);

	/// <summary>0x007BA1F0: the destructor of the field entity base (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x0067CC20: frees the buffer at +0x148 when set (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void FreeTrailBuffer(uint instance);

	/// <summary>0x0067C61C: the destructor of the blast sub-object (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void DestroyBlastSubObject(uint instance);

	/// <summary>0x006A91EC: the destructor of the member at +0x82C (thiscall).</summary>
	/// <param name="member">The member's address.</param>
	void DestroyTailMember(uint member);

	/// <summary>0x006A37B0: the destructor of the member at +0x390 (thiscall).</summary>
	/// <param name="member">The member's address.</param>
	void DestroyListMember(uint member);

	/// <summary>0x0061CDB0: the one-byte member destructor (thiscall, no effect).</summary>
	/// <param name="member">The member's address.</param>
	void DestroyEmptyMember(uint member);

	/// <summary>0x00770660: the destructor of the field object base (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldObjectBase(uint instance);

	/// <summary>0x008586D6: destroys <paramref name="count"/> elements of <paramref name="size"/> bytes with the destructor at <paramref name="destructor"/> (stdcall, four arguments, ret 0x10).</summary>
	/// <param name="array">The first element.</param>
	/// <param name="size">The element size.</param>
	/// <param name="count">The element count.</param>
	/// <param name="destructor">The element destructor's address.</param>
	void DestroyElementArray(uint array, uint size, uint count, uint destructor);

	/// <summary>0x0048C9FC: releases the resources the blast task holds (cdecl, one argument).</summary>
	/// <param name="instance">The blast task.</param>
	void ReleaseBlastResources(uint instance);

	/// <summary>0x004E6F8C: releases the render resources the blast task holds (cdecl, one argument).</summary>
	/// <param name="instance">The blast task.</param>
	void ReleaseBlastRenderResources(uint instance);

	/// <summary>0x007B9DE0: clears the two collider words at +0x9C and +0xA4 (thiscall).</summary>
	/// <param name="instance">The blast task.</param>
	void ClearColliderWords(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>Calls a virtual function with the object in <c>ecx</c> and the given stack arguments (the callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x006A7EE0: steps the fade member at +0x4E4 down (thiscall, one raw float argument, ret 4).</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="amount">The raw float amount.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint StepFadeDown(uint member, uint amount);

	/// <summary>0x006A7F88: steps the fade member at +0x4E4 up (thiscall, one raw float argument, ret 4).</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="amount">The raw float amount.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint StepFadeUp(uint member, uint amount);

	/// <summary>0x008003E0: sends a 20-byte entity message record (<c>ecx</c> = the record).</summary>
	/// <param name="record">The record bytes.</param>
	void SendEntityMessage(ReadOnlySpan<byte> record);
}

/// <summary>
/// The Pilla photon blast task at <c>0x00684494..0x006849FF</c> (vtable <c>0x00B38CF0</c>; the constructor is <see cref="PhotonBlastInitializers.InitializePilla"/>).
/// </summary>
public static class PillaBlastTaskObject
{
	/// <summary>The global holding the archive object the draw selects entries of.</summary>
	public const uint ArchiveObjectGlobal = 0x00A9056C;

	/// <summary>The blast asset root global.</summary>
	public const uint AssetRootGlobal = 0x00A9049C;

	/// <summary>The three tuning floats (1.0, 8.0 and 1.5) the initializer stores.</summary>
	public const uint TuningGlobals = 0x00A90560;

	/// <summary>The table of 16 collider owner pointers walked by the update.</summary>
	public const uint OwnerTable = 0x00AAD6E0;

	/// <summary>The table of start offsets (12 bytes each) added to the shockwave position.</summary>
	public const uint ShockwaveOffsets = 0x009CB8E0;

	/// <summary>The float 50.0 the timer wraps at.</summary>
	public const uint WrapLimit = 0x0093C4D4;

	/// <summary>The float 30.0 added to the aura start height.</summary>
	public const uint AuraHeightOffset = 0x0093C4DC;

	// The floats 80, 82, 84, 86, 88 and 90 that spawn a shockwave, in the order the update compares them.
	private static readonly uint[] ShockwaveTimerConstants = [0x0093C4BC, 0x0093C4D0, 0x0093C4CC, 0x0093C4C8, 0x0093C4C4, 0x0093C4C0];

	/// <summary>The float 110.0 at which the collider pass runs.</summary>
	public const uint ColliderTimerConstant = 0x0093C4B8;

	/// <summary>
	/// The <c>0x00684494</c> update (vtable slot 1): counts the timer at +0x1A8 (the first time it reaches 50 while the task is idle it starts and spawns the aura task), copies the sub-state word, steps the sub-object, advances the
	/// animation, spawns a shockwave at timers 80 to 90, runs the collider pass at 110 and plays the sound while running. The aura start position of a missing entity is the uninitialized stack, modelled as zeros.
	/// </summary>
	/// <param name="instance">The blast task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684494)]
	public static void Update(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint timer = unchecked(memory.ReadUInt32(instance + 0x1A8) + 1);
		if (timer == 0x32 && memory.ReadUInt32(instance + 0x1A4) == 0)
		{
			uint slot = memory.ReadUInt16(instance + 0x17C);
			memory.WriteUInt32(instance + 0x1A4, 1);
			memory.WriteUInt32(instance + 0x1A8, 0);
			uint entity = host.FindFieldEntity(slot);
			Span<uint> position = stackalloc uint[3];
			if (entity != 0)
			{
				position[0] = memory.ReadUInt32(entity + 0x38);
				position[1] = memory.ReadUInt32(entity + 0x3C);
				position[2] = memory.ReadUInt32(entity + 0x40);
			}

			position[1] = BitConverter.SingleToUInt32Bits((float)(ReadFloat(memory, AuraHeightOffset) + (double)BitConverter.UInt32BitsToSingle(position[1])));
			uint block = host.Allocate(0xD0);
			if (block != 0)
				host.ConstructAuraTask(block, instance, 3, position, 0xD2, 0x3F000000);
			timer = memory.ReadUInt32(instance + 0x1A8);
		}
		else
		{
			memory.WriteUInt32(instance + 0x1A8, timer);
		}

		int state;
		if ((double)unchecked((int)timer) == ReadFloat(memory, WrapLimit))
		{
			state = (short)memory.ReadUInt16(instance + 0xB8);
			if (state == 1 && memory.ReadUInt32(instance + 0x1A4) == 1)
			{
				host.SetCutsceneMode(instance, 4);
				memory.WriteUInt32(instance + 0x1A8, 0);
				memory.WriteUInt16(instance + 0xB8, 0);
				host.SpawnEmitters(instance, 3);
				state = (short)memory.ReadUInt16(instance + 0xB8);
			}
		}
		else
		{
			state = (short)memory.ReadUInt16(instance + 0xB8);
		}

		memory.WriteUInt16(instance + 0x198, unchecked((ushort)state));
		host.StepBlastSubObject(instance);
		host.AdvanceAnimation(instance);
		host.RefreshBlastSubObject(instance);
		double frame = unchecked((int)memory.ReadUInt32(instance + 0x1A8));
		memory.WriteUInt16(instance + 0x14C, (byte)(memory.ReadUInt16(instance + 0x14C) + 0xF));
		bool spawn = false;
		foreach (uint constant in ShockwaveTimerConstants)
		{
			if (frame == ReadFloat(memory, constant))
			{
				spawn = true;
				break;
			}
		}

		if (spawn)
		{
			SpawnShockwave(instance, memory, host);
			frame = unchecked((int)memory.ReadUInt32(instance + 0x1A8));
		}

		if (frame == ReadFloat(memory, ColliderTimerConstant))
		{
			host.ClearHitBuffer();
			host.RunColliderPass(instance);
			if ((memory.ReadUInt32(memory.ReadUInt32(instance + 0xA4) + 0x18) & 0x100000) != 0)
			{
				for (uint index = 0; index < 16; index++)
				{
					uint owner = memory.ReadUInt32(OwnerTable + 4 * index);
					if (owner != 0)
						host.RegisterTargetMarker(memory.ReadUInt16(owner + 0x1C), 2, memory.ReadUInt32(instance + 0x150), 0);
				}
			}
		}

		if (memory.ReadUInt32(instance + 0x1A4) != 0)
			host.PlaySound(0xB6, instance, 0, 0, 0);
	}

	/// <summary>
	/// The <c>0x00684748</c> shockwave spawn: builds the start position from the task's X and Z and a height of 300.0, adds the offset row selected by the counter at +0x194 (which it increments), and constructs the
	/// 0x388-byte shockwave task from a spawn record. The counter indexes the offset table without a bound, so the row read can lie past the table.
	/// </summary>
	/// <param name="instance">The blast task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684748)]
	public static void SpawnShockwave(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<uint> position = [memory.ReadUInt32(instance + 0x38), 0x43960000, memory.ReadUInt32(instance + 0x40)];
		uint row = unchecked(memory.ReadUInt32(instance + 0x194) * 12 + ShockwaveOffsets);
		host.AddVector(MemoryMarshal.Cast<uint, float>(position), row);
		memory.WriteUInt32(instance + 0x194, unchecked(memory.ReadUInt32(instance + 0x194) + 1));
		Span<uint> record =
		[
			position[0], position[1], position[2], 0, 0, 0, 0, 0xBF800000, 0, 0x43960000, 0x41F00000, 0x41F00000,
		];
		uint block = host.Allocate(0x388);
		if (block != 0)
			host.ConstructShockwaveTask(block, record, instance, memory.ReadUInt16(instance + 0x17C));
	}

	/// <summary>
	/// The <c>0x00684854</c> draw (vtable slot 2): while running, selects the archive entry from the word at +0x14C, draws the blast body at the task's position and angle with the additive blend state, and restores the
	/// blend globals.
	/// </summary>
	/// <param name="instance">The blast task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684854)]
	public static void Draw(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0x1A4) == 0)
			return;
		host.SelectArchiveEntry(memory.ReadUInt32(ArchiveObjectGlobal), (short)memory.ReadUInt16(instance + 0x14C));
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrixBy(memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40));
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		host.PrepareBodyDraw(instance);
		BlastBlendState.Save(memory);
		host.BeginBlendPass();
		host.SetBlendFactors(0xFFFFFFFF, 0x800);
		host.SetBlendColor(instance + 0x180);
		host.DrawBody(instance);
		host.EndBlendPass();
		BlastBlendState.Restore(memory);
		host.RestoreBodyState(instance);
		host.PopMatrix();
		host.RestoreRenderState();
	}

	/// <summary>The <c>0x00684990</c> tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="TuningGlobals"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00684990)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, 0x3F800000);
		memory.WriteUInt32(TuningGlobals + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobals + 8, 0x3FC00000);
	}

	/// <summary>
	/// The <c>0x006849B0</c> archive loader: allocates the 20-byte archive object, constructs it from the handle at <c>[[[0xA9049C]+0x42C]+8]+0x2C</c> and stores the block at <see cref="ArchiveObjectGlobal"/> (zero when the
	/// allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006849B0)]
	public static void LoadArchive(INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint block = host.New(0x14);
		if (block != 0)
		{
			uint entry = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(AssetRootGlobal) + 0x42C) + 8);
			host.ConstructArchiveObject(block, memory.ReadUInt32(entry + 0x2C));
		}

		memory.WriteUInt32(ArchiveObjectGlobal, block);
	}

	internal static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}

/// <summary>The renderer blend globals the blast draws save, force and restore.</summary>
internal static class BlastBlendState
{
	private const uint FlagWord = 0x00AF034C;
	private const uint FactorFirst = 0x00AF0360;
	private const uint FactorSecond = 0x00AF0364;
	private const uint ColorFirst = 0x00AF0370;
	private const uint ColorSecond = 0x00AF0374;
	private const uint ColorThird = 0x00AF0378;
	private const uint ColorFourth = 0x00AF037C;
	private const uint SavedFactorSecond = 0x00AAB500;
	private const uint SavedFactorFirst = 0x00AAB504;
	private const uint SavedColorFirst = 0x00AAB508;
	private const uint SavedColorSecond = 0x00AAB50C;
	private const uint SavedColorThird = 0x00AAB510;
	private const uint SavedColorFourth = 0x00AAB514;
	private const uint SavedFlags = 0x00AAB518;

	/// <summary>Copies the blend globals to the save area and ors <c>0x00200820</c> into the flag word.</summary>
	/// <param name="memory">The native memory.</param>
	public static void Save(INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(FlagWord);
		memory.WriteUInt32(SavedFlags, flags);
		memory.WriteUInt32(SavedColorFirst, memory.ReadUInt32(ColorFirst));
		memory.WriteUInt32(SavedColorSecond, memory.ReadUInt32(ColorSecond));
		memory.WriteUInt32(SavedColorThird, memory.ReadUInt32(ColorThird));
		memory.WriteUInt32(SavedColorFourth, memory.ReadUInt32(ColorFourth));
		memory.WriteUInt32(SavedFactorFirst, memory.ReadUInt32(FactorFirst));
		memory.WriteUInt32(SavedFactorSecond, memory.ReadUInt32(FactorSecond));
		memory.WriteUInt32(FlagWord, flags | 0x00200820);
	}

	/// <summary>Copies the save area back to the blend globals.</summary>
	/// <param name="memory">The native memory.</param>
	public static void Restore(INativeMemory memory)
	{
		memory.WriteUInt32(FactorFirst, memory.ReadUInt32(SavedFactorFirst));
		memory.WriteUInt32(FactorSecond, memory.ReadUInt32(SavedFactorSecond));
		memory.WriteUInt32(ColorFirst, memory.ReadUInt32(SavedColorFirst));
		memory.WriteUInt32(ColorSecond, memory.ReadUInt32(SavedColorSecond));
		memory.WriteUInt32(ColorThird, memory.ReadUInt32(SavedColorThird));
		memory.WriteUInt32(ColorFourth, memory.ReadUInt32(SavedColorFourth));
		memory.WriteUInt32(FlagWord, memory.ReadUInt32(SavedFlags));
	}
}
