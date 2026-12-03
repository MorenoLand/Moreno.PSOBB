using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the input pulse effect objects (vtables <c>0x00B347C8</c>, <c>0x00B34940</c> and <c>0x00B34950</c>).</summary>
public interface IInputPulseEffectHost : INativeObjectHost
{
	/// <summary>0x0077BAB4: the current Swatch beat (cdecl, no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetSwatchBeat();

	/// <summary>0x00717E44: creates the lazily created member at +0x30 of the object at 0x00A98478 when it is missing (cdecl, no arguments).</summary>
	void EnsureSharedMember();

	/// <summary>0x0050B7A4: creates a sprite spawn record at the position record in object memory (cdecl, three arguments).</summary>
	/// <param name="position">The address of the position record.</param>
	/// <param name="sprite">The sprite table id.</param>
	/// <param name="flags">The caller flags.</param>
	void SpawnSprite(uint position, int sprite, int flags);

	/// <summary>0x0050B7A4: creates a sprite spawn record at a position record the caller built in a local (cdecl, three arguments).</summary>
	/// <param name="position">The twelve bytes of the local position record.</param>
	/// <param name="sprite">The sprite table id.</param>
	/// <param name="flags">The caller flags.</param>
	void SpawnSpriteAtLocal(ReadOnlySpan<byte> position, int sprite, int flags);

	/// <summary>0x0050B510: spawns a simple sprite effect at a position record the caller built in a local (cdecl, two arguments).</summary>
	/// <param name="position">The twelve bytes of the local position record.</param>
	/// <param name="sprite">The sprite id.</param>
	void SpawnSimpleSpriteAtLocal(ReadOnlySpan<byte> position, int sprite);

	/// <summary>0x004D4288: selects a camera shake level (cdecl, one argument).</summary>
	/// <param name="level">The level.</param>
	void SetShakeLevel(int level);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The address of the position record.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	void PlaySound(int sound, uint position, uint first, uint second);

	/// <summary>0x00509DC4: creates an effect task from a position record in object memory, a vector the caller built in a local, an effect id and a mode (cdecl, four arguments); zero on failure.</summary>
	/// <param name="position">The address of the position record.</param>
	/// <param name="vector">The twelve bytes of the local vector record.</param>
	/// <param name="effect">The effect id.</param>
	/// <param name="mode">The mode.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CreateEffectTask(uint position, ReadOnlySpan<byte> vector, int effect, int mode);

	/// <summary>0x00508DB8: moves the effect task to the position record (thiscall, one argument, ret 4).</summary>
	/// <param name="task">The effect task.</param>
	/// <param name="position">The address of the position record.</param>
	void SetEffectPosition(uint task, uint position);

	/// <summary>0x006EB9F8: constructs the burst effect object at <paramref name="instance"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The address of the position record.</param>
	/// <param name="kind">The second argument.</param>
	/// <param name="sprite">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	/// <param name="parent">The task list.</param>
	void ConstructBurstEffect(uint instance, uint position, uint kind, uint sprite, uint flags, uint parent);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the depth axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales a matrix by three factors (matrix in <c>ecx</c>, three float arguments, ret 0xC).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="x">The first factor (float bits).</param>
	/// <param name="y">The second factor (float bits).</param>
	/// <param name="z">The third factor (float bits).</param>
	void ScaleMatrixByFactors(uint matrix, uint x, uint y, uint z);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	/// <param name="model">The model node.</param>
	void DrawModel(uint model);

	/// <summary>0x0082E1E8: draws a model node applying the transform stored in its own header (cdecl).</summary>
	/// <param name="model">The model node.</param>
	void DrawTransformedModel(uint model);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="record">The file record.</param>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name string.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);
}

/// <summary>
/// The input pulse effect family: a controller (vtable <see cref="ControllerVtable"/>, 0x20 bytes) that clears the pressed-button mask, pulse objects
/// (<see cref="PulseVtable"/>, built by 0x00667178 and 0x006671CC) that follow the button state and spawn effects while it is held, and burst objects
/// (<see cref="BurstVtable"/>, 0x58 bytes) that play a sound, spawn sprites and drift upwards. All of them draw from the model archive at
/// <see cref="ArchiveGlobal"/>.
/// </summary>
public static class InputPulseEffectObjects
{
	/// <summary>The controller vtable.</summary>
	public const uint ControllerVtable = 0x00B347C8;

	/// <summary>The pulse object vtable.</summary>
	public const uint PulseVtable = 0x00B34940;

	/// <summary>The burst object vtable.</summary>
	public const uint BurstVtable = 0x00B34950;

	/// <summary>The size of the controller.</summary>
	public const int ControllerSize = 0x20;

	/// <summary>The size of the burst object the pulse allocates.</summary>
	public const int BurstSize = 0x58;

	/// <summary>The size of the object the pulse allocates for its burst effect.</summary>
	public const int BurstEffectSize = 0x28;

	/// <summary>The 16-bit pressed-button mask (bits 0x01 and 0x10 for the first side, 0x02 and 0x20 for the second).</summary>
	public const uint ButtonMaskGlobal = 0x00A8FC10;

	/// <summary>The 16-bit mode word that selects what the pulse spawns.</summary>
	public const uint ModeGlobal = 0x00A8FBE8;

	/// <summary>The 16-bit value passed as the second constructor argument of the burst object (sign extended).</summary>
	public const uint BurstLimitGlobal = 0x00A8FBB4;

	/// <summary>The task list the controller constructs under.</summary>
	public const uint ControllerParentGlobal = 0x00ACA374;

	/// <summary>The task list the burst object constructs under.</summary>
	public const uint BurstParentGlobal = 0x00ACA348;

	/// <summary>The task list the burst effect constructs under.</summary>
	public const uint BurstEffectParentGlobal = 0x00ACA350;

	/// <summary>The first dword the controller constructor clears.</summary>
	public const uint ControllerClearedGlobal = 0x00A8FC44;

	/// <summary>The second dword the controller constructor clears.</summary>
	public const uint ControllerClearedSecondGlobal = 0x00A8FC48;

	/// <summary>The model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FC1C;

	/// <summary>The texture list loaded from the first name in <see cref="NameTable"/>.</summary>
	public const uint FirstTextureListGlobal = 0x00A8FC20;

	/// <summary>The texture list the pulse binds for its first side.</summary>
	public const uint PulseFirstTexturesGlobal = 0x00A8FC3C;

	/// <summary>The texture list the pulse binds for its second side.</summary>
	public const uint PulseSecondTexturesGlobal = 0x00A8FC40;

	/// <summary>The texture list the burst binds when its side is 1.</summary>
	public const uint BurstFirstTexturesGlobal = 0x00A8FC30;

	/// <summary>The texture list the burst binds otherwise.</summary>
	public const uint BurstSecondTexturesGlobal = 0x00A8FC34;

	/// <summary>The file record the archive is loaded from.</summary>
	public const uint ArchiveRecord = 0x009C9360;

	/// <summary>The addresses of the nine texture archive names, in the order of the globals from <see cref="FirstTextureListGlobal"/>.</summary>
	public static readonly uint[] NameTable = [0x009397AC, 0x009397BC, 0x009397CC, 0x009397DC, 0x009397EC, 0x00939804, 0x00939820, 0x00939830, 0x00939848];

	/// <summary>The float the pulse adds to the height of its position record before spawning sprites.</summary>
	public const uint SpawnHeightConstant = 0x00939664;

	/// <summary>The float the burst adds to its height while it ascends.</summary>
	public const uint AscentStepConstant = 0x00939658;

	/// <summary>The float the burst adds to its height before spawning its small sprite.</summary>
	public const uint SmallSpriteHeightConstant = 0x0093965C;

	/// <summary>The float the burst constructor adds to the height of its position.</summary>
	public const uint BurstHeightConstant = 0x00939654;

	/// <summary>The first of the three floats that make the vector of the burst effect task.</summary>
	public const uint EffectVectorConstant = 0x00939628;

	/// <summary>The first tuning global the initializer at 0x00666BC8 sets.</summary>
	public const uint TuningGlobal = 0x00A8FBF4;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x1C;

	/// <summary>The offset of the word that holds the release bit.</summary>
	public const uint FlagWordOffset = 8;

	private const uint PulseSideOffset = 0x28;
	private const uint PulseCounterOffset = 0x30;
	private const uint PulseSpinOffset = 0x38;
	private const uint PulseHeldOffset = 0x3C;
	private const uint PulseAlternateOffset = 0x40;
	private const uint PulseElapsedOffset = 0x2C;
	private const uint PulseDurationOffset = 0x34;

	private const uint BurstValueOffset = 0x34;
	private const uint BurstEffectOffset = 0x3C;
	private const uint BurstStepOffset = 0x40;
	private const uint BurstElapsedOffset = 0x44;
	private const uint BurstLimitOffset = 0x48;
	private const uint BurstTriggeredOffset = 0x4C;
	private const uint BurstSideOffset = 0x50;
	private const uint BurstAlternateOffset = 0x54;

	/// <summary>The <c>0x00666AD0</c> controller vtable slot 2: clears the pressed-button bits 0x33 of <see cref="ButtonMaskGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00666AD0)]
	public static void ClearButtonMask(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt16(ButtonMaskGlobal, (ushort)(memory.ReadUInt16(ButtonMaskGlobal) & 0xFFCC));
	}

	/// <summary>The <c>0x00666AE4</c> factory (cdecl, no arguments): allocates <see cref="ControllerSize"/> bytes and, when that succeeds, constructs the controller under <see cref="ControllerParentGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new controller, or zero when the allocation failed.</returns>
	[Original(0x00666AE4)]
	public static uint CreateController(INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ControllerSize);
		if (instance == 0)
			return 0;
		return ConstructController(instance, memory.ReadUInt32(ControllerParentGlobal), memory, host);
	}

	/// <summary>
	/// The <c>0x00666B54</c> controller constructor (ret 4): runs the task base constructor, stores the vtable, takes the current beat at +0x1C, runs <c>0x00717E44</c> and
	/// clears the two dwords at <see cref="ControllerClearedGlobal"/>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00666B54)]
	public static uint ConstructController(uint instance, uint parent, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, ControllerVtable);
		memory.WriteUInt32(instance + 0x1C, host.GetSwatchBeat());
		host.EnsureSharedMember();
		memory.WriteUInt32(ControllerClearedGlobal, 0);
		memory.WriteUInt32(ControllerClearedSecondGlobal, 0);
		return instance;
	}

	/// <summary>The <c>0x00666BC8</c> tuning initializer: stores 1.0, 8.0 and 1.5 (floats) at <see cref="TuningGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00666BC8)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>
	/// The <c>0x00666BE8</c> pulse step: counts the step at +0x30, then by the mode word spawns the burst object (mode 0), sprite and sound effects (modes 6 and 2) or a sprite and a burst effect (other modes).
	/// Modes 6 and other modes act on every fifth step up to step 30 and 50, mode 0 and mode 2 on the first step only.
	/// </summary>
	/// <param name="instance">The pulse object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00666BE8)]
	public static void RunPulseStep(uint instance, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint position = instance + PositionOffset;
		int mode = memory.ReadUInt16(ModeGlobal);
		int counter = unchecked((int)memory.ReadUInt32(instance + PulseCounterOffset) + 1);
		memory.WriteUInt32(instance + PulseCounterOffset, unchecked((uint)counter));
		if (mode == 0)
		{
			if (counter != 1)
				return;
			uint burst = host.Allocate(BurstSize);
			if (burst != 0)
				ConstructBurst(burst, position, unchecked((uint)(int)(short)memory.ReadUInt16(BurstLimitGlobal)), memory.ReadUInt32(instance + PulseSideOffset),
					memory.ReadUInt32(instance + PulseAlternateOffset), memory.ReadUInt32(BurstParentGlobal), memory, host);
			return;
		}

		if (mode == 6)
		{
			if (counter % 5 != 0 || counter > 0x1E)
				return;
			host.SpawnSpriteAtLocal(SpawnRecord(instance, memory), 0x20D, 0x40);
			host.PlaySound(0x51, position, 0, 0);
			return;
		}

		if (mode == 2)
		{
			if (counter != 1)
				return;
			host.SetShakeLevel(2);
			byte[] record = SpawnRecord(instance, memory);
			host.SpawnSpriteAtLocal(record, 0x45, 0x40);
			host.SpawnSpriteAtLocal(record, 0x189, 0x40);
			host.PlaySound(0x35, position, 0, 0);
			return;
		}

		if (counter % 5 != 0 || counter > 0x32)
			return;
		host.SpawnSpriteAtLocal(SpawnRecord(instance, memory), memory.ReadUInt32(instance + PulseSideOffset) != 0 ? 0x20E : 0x20F, 0x40);
		uint effect = host.Allocate(BurstEffectSize);
		if (effect != 0)
			host.ConstructBurstEffect(effect, position, 5, 0x93, 0, memory.ReadUInt32(BurstEffectParentGlobal));
	}

	/// <summary>
	/// The <c>0x00666F90</c> pulse draw (vtable slot 2): moves the spin at +0x38 by 910 towards 0x4000 while the held flag at +0x3C is set and towards zero otherwise.
	/// It then draws the four parts of archive model 1, with the spin applied to the third and its negation to the fourth.
	/// </summary>
	/// <param name="instance">The pulse object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00666F90)]
	public static void DrawPulse(uint instance, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int spin = unchecked((int)memory.ReadUInt32(instance + PulseSpinOffset));
		if (memory.ReadUInt32(instance + PulseHeldOffset) != 0)
		{
			spin = unchecked(spin + 0x38E);
			if (!(spin < 0x4000))
				spin = 0x4000;
		}
		else
		{
			spin = unchecked(spin - 0x38E);
			if (!(spin > 0))
				spin = 0;
		}

		memory.WriteUInt32(instance + PulseSpinOffset, unchecked((uint)spin));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		if (model == 0)
			return;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(instance + PulseSideOffset) != 0 ? PulseFirstTexturesGlobal : PulseSecondTexturesGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.DrawModel(memory.ReadUInt32(model + 4));
		host.PushMatrix();
		uint second = memory.ReadUInt32(model + 0x2C);
		host.DrawModel(memory.ReadUInt32(second + 4));
		host.PopMatrix();
		host.PushMatrix();
		host.RotateMatrixZ(0, memory.ReadUInt32(instance + PulseSpinOffset));
		host.RotateMatrixY(0, 0x8000);
		uint third = memory.ReadUInt32(second + 0x30);
		host.DrawModel(memory.ReadUInt32(third + 4));
		host.PopMatrix();
		host.PushMatrix();
		host.RotateMatrixZ(0, unchecked((uint)-(int)memory.ReadUInt32(instance + PulseSpinOffset)));
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(third + 0x30) + 4));
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00667090</c> pulse update (vtable slot 1): while the button of its side is down it sets the held flag at +0x3C and runs <see cref="RunPulseStep"/>, otherwise it clears the held flag and the step counter.
	/// It then counts the lifetime at +0x2C and sets the release bit once it reaches the duration at +0x34.
	/// </summary>
	/// <param name="instance">The pulse object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667090)]
	public static void UpdatePulse(uint instance, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int mask = ButtonMask(memory.ReadUInt32(instance + PulseSideOffset) != 0, memory.ReadUInt32(instance + PulseAlternateOffset) != 0);
		if ((mask & (short)memory.ReadUInt16(ButtonMaskGlobal)) != 0)
		{
			memory.WriteUInt32(instance + PulseHeldOffset, 1);
			RunPulseStep(instance, memory, host);
		}
		else
		{
			memory.WriteUInt32(instance + PulseHeldOffset, 0);
			memory.WriteUInt32(instance + PulseCounterOffset, 0);
		}

		int elapsed = unchecked((int)memory.ReadUInt32(instance + PulseElapsedOffset));
		memory.WriteUInt32(instance + PulseElapsedOffset, unchecked((uint)(elapsed + 1)));
		if (elapsed >= unchecked((int)memory.ReadUInt32(instance + PulseDurationOffset)))
			memory.WriteUInt16(instance + FlagWordOffset, (ushort)(memory.ReadUInt16(instance + FlagWordOffset) | 1));
	}

	/// <summary>The <c>0x006676CC</c> pulse deleting destructor (ret 4): runs <see cref="DestroyPulse"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006676CC)]
	public static void DeletingDestroyPulse(uint instance, uint flags, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyPulse(value, memory, host), host);
	}

	/// <summary>The <c>0x00667128</c> pulse destructor: stores <see cref="PulseVtable"/> and runs the task base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667128)]
	public static void DestroyPulse(uint instance, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Destroy(instance, PulseVtable, memory, host);
	}

	/// <summary>
	/// The <c>0x00667178</c> pulse constructor (ret 0x14): runs the task base constructor under <paramref name="parent"/>, stores the vtable and the position, side, duration and
	/// alternate flag, and clears the lifetime, counter, spin and held flag.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The address of the position record to copy.</param>
	/// <param name="side">The side stored at +0x28.</param>
	/// <param name="alternate">The alternate flag stored at +0x40.</param>
	/// <param name="duration">The duration stored at +0x34.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00667178)]
	public static uint ConstructPulse(uint instance, uint position, uint side, uint alternate, uint duration, uint parent, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		StorePulse(instance, position, side, duration, alternate, memory);
		return instance;
	}

	/// <summary>
	/// The <c>0x006671CC</c> pulse constructor without the alternate flag (ret 0x10): as <see cref="ConstructPulse"/>, with the alternate flag at +0x40 cleared.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The address of the position record to copy.</param>
	/// <param name="side">The side stored at +0x28.</param>
	/// <param name="duration">The duration stored at +0x34.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006671CC)]
	public static uint ConstructPulsePlain(uint instance, uint position, uint side, uint duration, uint parent, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		StorePulse(instance, position, side, duration, 0, memory);
		return instance;
	}

	/// <summary>
	/// The <c>0x00667220</c> burst draw (vtable slot 6): unless the mode word is 6 or neither the archive nor the first burst texture list exists, it draws archive model 4 at the position, rotated by +0x34 and scaled by 1.5.
	/// With no archive the model lookup reads from address 0x42C.
	/// </summary>
	/// <param name="instance">The burst object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667220)]
	public static void DrawBurst(uint instance, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(ArchiveGlobal) == 0 && memory.ReadUInt32(BurstFirstTexturesGlobal) == 0)
			return;
		if (memory.ReadUInt16(ModeGlobal) == 6)
			return;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(instance + BurstSideOffset) == 1 ? BurstFirstTexturesGlobal : BurstSecondTexturesGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + BurstValueOffset));
		host.ScaleMatrixByFactors(0, 0x3FC00000, 0x3FC00000, 0x3FC00000);
		host.DrawTransformedModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 4));
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x006672AC</c> burst update (vtable slot 5): counts the age at +0x44, and at the limit at +0x48 spawns sprites 0x45 and 0x46 and sets the release bit.
	/// Otherwise it waits for the button of its side, then creates its effect task and, each step, spins, lifts its height by the square of the step and moves the task along (releasing at step 1000).
	/// </summary>
	/// <param name="instance">The burst object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006672AC)]
	public static void UpdateBurst(uint instance, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint position = instance + PositionOffset;
		int age = unchecked((int)memory.ReadUInt32(instance + BurstElapsedOffset));
		memory.WriteUInt32(instance + BurstElapsedOffset, unchecked((uint)(age + 1)));
		if (age >= unchecked((int)memory.ReadUInt32(instance + BurstLimitOffset)))
		{
			host.SpawnSprite(position, 0x45, 0x40);
			host.SpawnSprite(position, 0x46, 0x40);
			memory.WriteUInt16(instance + FlagWordOffset, (ushort)(memory.ReadUInt16(instance + FlagWordOffset) | 1));
			return;
		}

		if (memory.ReadUInt32(instance + BurstTriggeredOffset) == 0)
		{
			int mask = ButtonMask(memory.ReadUInt32(instance + BurstSideOffset) != 0, memory.ReadUInt32(instance + BurstAlternateOffset) != 0);
			if ((mask & (short)memory.ReadUInt16(ButtonMaskGlobal)) != 0)
			{
				host.PlaySound(0x8C, position, 0, 0);
				host.PlaySound(0x584, position, 0, 0);
				memory.WriteUInt32(instance + BurstTriggeredOffset, 1);
			}

			return;
		}

		uint effect = memory.ReadUInt32(instance + BurstEffectOffset);
		if (effect == 0)
		{
			byte[] vector = new byte[12];
			BinaryPrimitives.WriteUInt32LittleEndian(vector, memory.ReadUInt32(EffectVectorConstant));
			BinaryPrimitives.WriteUInt32LittleEndian(vector.AsSpan(4), memory.ReadUInt32(EffectVectorConstant + 4));
			BinaryPrimitives.WriteUInt32LittleEndian(vector.AsSpan(8), memory.ReadUInt32(EffectVectorConstant + 8));
			if (memory.ReadUInt16(ModeGlobal) != 6)
			{
				effect = host.CreateEffectTask(position, vector, 0xC0, 2);
				memory.WriteUInt32(instance + BurstEffectOffset, effect);
			}
		}

		int step = unchecked((int)memory.ReadUInt32(instance + BurstStepOffset));
		int next = unchecked(step + 1);
		memory.WriteUInt32(instance + BurstStepOffset, unchecked((uint)next));
		if (step >= 0x3E8)
		{
			memory.WriteUInt16(instance + FlagWordOffset, (ushort)(memory.ReadUInt16(instance + FlagWordOffset) | 1));
			return;
		}

		memory.WriteUInt32(instance + BurstValueOffset, unchecked(memory.ReadUInt32(instance + BurstValueOffset) + 0x16C));
		if (!(next > 0x14))
			host.SpawnSimpleSpriteAtLocal(HeightRecord(instance, SmallSpriteHeightConstant, memory), 0x1DB);
		float ascent = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(AscentStepConstant));
		float height = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x20));
		memory.WriteUInt32(instance + 0x20, BitConverter.SingleToUInt32Bits((float)((double)unchecked(next * next) * ascent + height)));
		if (effect != 0)
			host.SetEffectPosition(effect, position);
	}

	/// <summary>The <c>0x006676F0</c> burst deleting destructor (ret 4): runs <see cref="DestroyBurst"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006676F0)]
	public static void DeletingDestroyBurst(uint instance, uint flags, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyBurst(value, memory, host), host);
	}

	/// <summary>The <c>0x00667494</c> burst destructor: stores <see cref="BurstVtable"/>, marks the effect task at +0x3C for release and clears the field, then runs the task base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667494)]
	public static void DestroyBurst(uint instance, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, BurstVtable);
		NativeObjects.ReleaseChild(instance, (int)BurstEffectOffset, memory);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00667500</c> burst constructor (ret 0x14): runs the task base constructor under <paramref name="parent"/>, stores the vtable, copies the position (the height
	/// raised by <see cref="BurstHeightConstant"/> at +0x20, the raw position again at +0x28), and stores the limit, side and alternate flag with the counters cleared.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The address of the position record to copy.</param>
	/// <param name="limit">The age limit stored at +0x48.</param>
	/// <param name="side">The side stored at +0x50.</param>
	/// <param name="alternate">The alternate flag stored at +0x54.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00667500)]
	public static uint ConstructBurst(uint instance, uint position, uint limit, uint side, uint alternate, uint parent, INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, BurstVtable);
		uint x = memory.ReadUInt32(position);
		uint y = memory.ReadUInt32(position + 4);
		uint z = memory.ReadUInt32(position + 8);
		float raised = (float)((double)BitConverter.UInt32BitsToSingle(y) + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(BurstHeightConstant)));
		memory.WriteUInt32(instance + 0x1C, x);
		memory.WriteUInt32(instance + 0x20, BitConverter.SingleToUInt32Bits(raised));
		memory.WriteUInt32(instance + 0x24, z);
		memory.WriteUInt32(instance + 0x28, x);
		memory.WriteUInt32(instance + 0x2C, y);
		memory.WriteUInt32(instance + 0x30, z);
		memory.WriteUInt32(instance + BurstEffectOffset, 0);
		memory.WriteUInt32(instance + BurstValueOffset, 0);
		memory.WriteUInt32(instance + 0x38, 0);
		memory.WriteUInt32(instance + BurstLimitOffset, limit);
		memory.WriteUInt32(instance + BurstElapsedOffset, 0);
		memory.WriteUInt32(instance + BurstStepOffset, 0);
		memory.WriteUInt32(instance + BurstSideOffset, side);
		memory.WriteUInt32(instance + BurstAlternateOffset, alternate);
		memory.WriteUInt32(instance + BurstTriggeredOffset, 0);
		return instance;
	}

	/// <summary>
	/// The <c>0x00667570</c> resource load: resets the globals at 0x00A8FC00..0x00A8FC18 and the controller's two cleared dwords, then allocates the archive (0x440 bytes), loads it from <see cref="ArchiveRecord"/> and stores it at <see cref="ArchiveGlobal"/> (zero when the allocation failed).
	/// It then loads the nine texture archives of <see cref="NameTable"/> into the globals from <see cref="FirstTextureListGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667570)]
	public static void LoadResources(INativeMemory memory, IInputPulseEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(0x00A8FC00, 0x427C0000);
		memory.WriteUInt16(0x00A8FC12, 1);
		memory.WriteUInt32(0x00A8FC0C, 0);
		memory.WriteUInt32(0x00A8FC04, 0);
		memory.WriteUInt32(0x00A8FC08, 0x427C0000);
		memory.WriteByte(0x00A8FC18, 0);
		memory.WriteUInt32(ControllerClearedGlobal, 0);
		memory.WriteUInt32(ControllerClearedSecondGlobal, 0);
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 5, ArchiveRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		for (int index = 0; index < NameTable.Length; index++)
			memory.WriteUInt32(FirstTextureListGlobal + (uint)(4 * index), host.LoadTextureArchive(NameTable[index]));
	}

	private static int ButtonMask(bool side, bool alternate) => side ? alternate ? 0x10 : 0x01 : alternate ? 0x20 : 0x02;

	private static void StorePulse(uint instance, uint position, uint side, uint duration, uint alternate, INativeMemory memory)
	{
		memory.WriteUInt32(instance, PulseVtable);
		memory.WriteUInt32(instance + 0x1C, memory.ReadUInt32(position));
		memory.WriteUInt32(instance + 0x20, memory.ReadUInt32(position + 4));
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(position + 8));
		memory.WriteUInt32(instance + PulseSideOffset, side);
		memory.WriteUInt32(instance + PulseElapsedOffset, 0);
		memory.WriteUInt32(instance + PulseDurationOffset, duration);
		memory.WriteUInt32(instance + PulseSpinOffset, 0);
		memory.WriteUInt32(instance + PulseCounterOffset, 0);
		memory.WriteUInt32(instance + PulseHeldOffset, 0);
		memory.WriteUInt32(instance + PulseAlternateOffset, alternate);
	}

	private static byte[] SpawnRecord(uint instance, INativeMemory memory) => HeightRecord(instance, SpawnHeightConstant, memory);

	private static byte[] HeightRecord(uint instance, uint constant, INativeMemory memory)
	{
		byte[] record = new byte[12];
		float raised = (float)((double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(constant)) + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x20)));
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(instance + 0x1C));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), BitConverter.SingleToUInt32Bits(raised));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(8), memory.ReadUInt32(instance + 0x24));
		return record;
	}
}
