using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the switch glow object and its sound marker (<see cref="GlowSwitchObject"/>, <see cref="GlowSwitchMarker"/>).</summary>
public interface IGlowSwitchHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not step when it returns 1.</summary>
	int IsPaused();

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> is set (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetAreaId();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments).</summary>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x0081A9B8: makes a texture list current (cdecl).</summary>
	void BindTextureList(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082DF5C: rotates a matrix by three angles (matrix in <c>ecx</c>, first angle in <c>edx</c>, two stack arguments).</summary>
	void RotateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00831290: scales the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void ScaleByVector(uint vector);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082D710: sets the diffuse color record (cdecl, one pointer argument to four floats).</summary>
	void SetColor(uint color);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns the render state back on.</summary>
	void RestoreRenderState();
}

/// <summary>
/// The switch glow field object, vtable <c>0x00B28400</c>: a two part model that fades and slides in when its switch
/// flag (+0x98) is set and out when it is clear, spawning a <see cref="GlowSwitchMarker"/> sound marker on each change.
/// </summary>
public static class GlowSwitchObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B28400;

	/// <summary>The global holding the type name pointer the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C5680;

	/// <summary>The global holding the float step the slide moves by per frame (set by <see cref="InitializeStep"/>).</summary>
	public const uint SlideStep = 0x00A8ECF4;

	/// <summary>The float the slide step is set to.</summary>
	public const uint SlideStepValue = 0xBCBF258C;

	/// <summary>The render flags global the draw sets bit 4 of.</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>The global the draw saves the render flags in.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The default color record the draw restores.</summary>
	public const uint DefaultColor = 0x009FF9B0;

	/// <summary>The offset of the texture list in use.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the flags dword (bit 27 is cleared while paused).</summary>
	public const int FlagsOffset = 0x30;

	/// <summary>The offset of the model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position vector.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the three rotation angles.</summary>
	public const int RotationOffset = 0x5C;

	/// <summary>The offset of the scale vector.</summary>
	public const int ScaleOffset = 0x68;

	/// <summary>The offset of the switch word (spawn parameter).</summary>
	public const int SwitchParameterOffset = 0x84;

	/// <summary>The offset of the first spawn parameter dword.</summary>
	public const int ModeParameterOffset = 0x88;

	/// <summary>The offset of the second spawn parameter dword.</summary>
	public const int SoundParameterOffset = 0x8C;

	/// <summary>The offset of the texture list shown while the switch is off.</summary>
	public const int OffTexturesOffset = 0x90;

	/// <summary>The offset of the texture list shown while the switch is on.</summary>
	public const int OnTexturesOffset = 0x94;

	/// <summary>The offset of the switch flag id word (0x100 and up: none).</summary>
	public const int SwitchIdOffset = 0x98;

	/// <summary>The offset of the state word (0 off, 1 on).</summary>
	public const int StateOffset = 0x9A;

	/// <summary>The offset of the four color floats.</summary>
	public const int ColorOffset = 0x9C;

	/// <summary>The offset of the float green component the fade moves (color +4).</summary>
	public const int FadeOffset = 0xA0;

	/// <summary>The offset of the slide vector.</summary>
	public const int SlideOffset = 0xAC;

	/// <summary>The offset of the float slide height.</summary>
	public const int SlideHeightOffset = 0xB0;

	/// <summary>The offset of the fade direction (1 fading in).</summary>
	public const int FadeDirectionOffset = 0xB8;

	/// <summary>The offset of the first parameter word of the spawn.</summary>
	public const int MarkerSwitchOffset = 0xBC;

	/// <summary>The offset of the marker sound kind (0 to 6).</summary>
	public const int MarkerKindOffset = 0xC0;

	/// <summary>The offset of the marker mode (1: no marker when the switch goes off).</summary>
	public const int MarkerModeOffset = 0xC4;

	/// <summary>The offset of the marker delay.</summary>
	public const int MarkerDelayOffset = 0xC8;

	/// <summary>The offset of the turn angle.</summary>
	public const int TurnOffset = 0xCC;

	/// <summary>The offset of the turn flag.</summary>
	public const int TurnFlagOffset = 0xD0;

	/// <summary>The 0x006240EC deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006240EC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGlowSwitchHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00624110 destructor: stores <see cref="Vtable"/> and runs the field entity base destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624110)]
	public static void Destroy(uint instance, INativeMemory memory, IGlowSwitchHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x00624250 constructor (thiscall, two arguments): runs the field entity base constructor (0x007BA278) with
	/// <paramref name="parent"/>, stores the vtable and type name, calls vtable slot 5 with <paramref name="spawn"/>, sets
	/// the colors to opaque white, clears the slide and starts fading in, then runs <see cref="Initialize"/>. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent given to the base constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00624250)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IGlowSwitchHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [spawn]);
		memory.WriteUInt32(instance + 0xA8, 0x3F800000);
		memory.WriteUInt32(instance + 0xA4, 0x3F800000);
		memory.WriteUInt32(instance + 0xA0, 0x3F800000);
		memory.WriteUInt32(instance + 0x9C, 0x3F800000);
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt32(instance + FadeDirectionOffset, 1);
		Initialize(instance, memory, host);
		memory.WriteUInt32(instance + TurnOffset, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00624320 spawn parameter decoder: takes the switch id and state from the spawn parameters, splits the marker
	/// switch, delay, sound kind and mode out of them and clears the turn flag.
	/// It then picks the model and texture lists of the current area, none outside areas 1 to 0x23.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624320)]
	public static void Initialize(uint instance, INativeMemory memory, IGlowSwitchHost host)
	{
		ushort parameter = memory.ReadUInt16(instance + SwitchParameterOffset);
		memory.WriteUInt32(instance + TurnFlagOffset, 0);
		if (parameter >= 0x100)
		{
			memory.WriteUInt16(instance + SwitchIdOffset, 0xFFFF);
			memory.WriteUInt16(instance + StateOffset, 1);
		}
		else
		{
			memory.WriteUInt16(instance + SwitchIdOffset, parameter);
			memory.WriteUInt16(instance + StateOffset, (byte)host.GetSwitchFlag(parameter));
		}
		uint mode = memory.ReadUInt32(instance + ModeParameterOffset);
		memory.WriteUInt32(instance + MarkerSwitchOffset, (ushort)mode);
		memory.WriteUInt32(instance + MarkerDelayOffset, (ushort)(mode >> 16));
		uint sound = memory.ReadUInt32(instance + SoundParameterOffset);
		uint kind = (ushort)sound;
		memory.WriteUInt32(instance + MarkerKindOffset, unchecked((int)kind) > 6 ? 0 : kind);
		uint marker = (ushort)(sound >> 16);
		memory.WriteUInt32(instance + MarkerModeOffset, unchecked((int)marker) > 1 ? 0 : marker);
		int area = host.GetAreaId();
		uint index = unchecked((uint)(area - 1));
		if (index > 0x22)
		{
			Clear(instance, memory);
			return;
		}
		switch (AreaKinds[index])
		{
			case 1:
				SelectModel(instance, 0x00A8EE2C, 0x00A8EE28, memory, host);
				memory.WriteUInt32(instance + TurnFlagOffset, 1);
				break;
			case 2:
				if (memory.ReadUInt32(instance + MarkerSwitchOffset) == 0)
					SelectModel(instance, 0x00A8EE2C, 0x00A8EE28, memory, host);
				else
					SelectModel(instance, 0x00A8EE64, 0x00A8EE60, memory, host);
				break;
			case 3:
				SelectModel(instance, 0x00A8EE18, 0x00A8EE14, memory, host);
				break;
			case 4:
				SelectModel(instance, 0x00A8EE2C, 0x00A8EE28, memory, host);
				break;
			case 5:
				SelectModel(instance, 0x00A8EE64, 0x00A8EE60, memory, host);
				break;
			default:
				Clear(instance, memory);
				break;
		}
	}

	/// <summary>
	/// The 0x00624514 draw (vtable slot 2): when the draw check (slot 9, 400.0 and 20.0) passes and the model and texture
	/// list are set, draws the model's root node, then, with the render state off, its two child nodes, the first moved
	/// by the turn angle (turn flag set) or the slide vector, and in state 0 under the object's color record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624514)]
	public static void Draw(uint instance, INativeMemory memory, IGlowSwitchHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x24), [0x43C80000, 0x41A00000]) == 0)
			return;
		uint model = memory.ReadUInt32(instance + ModelOffset);
		if (model == 0)
			return;
		uint textures = memory.ReadUInt32(instance + TexturesOffset);
		if (textures == 0)
			return;
		host.BindTextureList(textures);
		host.PushMatrix();
		host.TranslateByVector(instance + PositionOffset);
		host.RotateMatrix(0, memory.ReadUInt32(instance + RotationOffset), memory.ReadUInt32(instance + RotationOffset + 4), memory.ReadUInt32(instance + RotationOffset + 8));
		host.ScaleByVector(instance + ScaleOffset);
		host.DrawModel(memory.ReadUInt32(model + 4));
		if (memory.ReadUInt16(instance + StateOffset) == 0)
		{
			uint flags = memory.ReadUInt32(RenderFlags);
			memory.WriteUInt32(SavedRenderFlags, flags);
			memory.WriteUInt32(RenderFlags, flags | 0x10);
			host.SetColor(instance + ColorOffset);
		}
		host.DisableRenderState();
		uint first = memory.ReadUInt32(model + 0x2C);
		if (memory.ReadUInt32(instance + TurnFlagOffset) != 0)
			host.RotateMatrixY(0, memory.ReadUInt32(instance + TurnOffset));
		else
			host.TranslateByVector(instance + SlideOffset);
		host.TranslateByVector(first + 8);
		host.DrawModel(memory.ReadUInt32(first + 4));
		uint second = memory.ReadUInt32(first + 0x2C);
		host.TranslateByVector(second + 8);
		host.DrawModel(memory.ReadUInt32(second + 4));
		if (memory.ReadUInt16(instance + StateOffset) == 0)
		{
			host.SetColor(DefaultColor);
			memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
		}
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00624628 update (vtable slot 1): while paused it clears bit 27 of the flags; when the switch flag changed it
	/// stores the new state and (except when switching off in marker mode 1) spawns a <see cref="GlowSwitchMarker"/>
	/// (0x24 bytes) for the sound kind and delay. It then picks the texture list of the state and moves the slide height
	/// (state 0: up by the slide step to 0; state 1: down to -0.7), the fade (0.1 per frame) and the turn angle.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624628)]
	public static void Update(uint instance, INativeMemory memory, IGlowSwitchHost host)
	{
		if (host.IsPaused() == 1)
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xF7FFFFFF);
		ushort switchId = memory.ReadUInt16(instance + SwitchIdOffset);
		if (switchId < 0x100)
		{
			uint value = (byte)host.GetSwitchFlag(switchId);
			uint state = memory.ReadUInt16(instance + StateOffset);
			if (value != state)
			{
				uint mode = memory.ReadUInt32(instance + MarkerModeOffset);
				memory.WriteUInt16(instance + StateOffset, (ushort)value);
				if (mode != 1 || value != 0)
				{
					uint marker = host.Allocate(0x24);
					if (marker != 0)
						GlowSwitchMarker.Construct(marker, instance, memory.ReadUInt32(instance + MarkerKindOffset), memory.ReadUInt32(instance + MarkerDelayOffset), memory, host);
				}
			}
		}
		if (memory.ReadUInt16(instance + StateOffset) != 1)
			StepOff(instance, memory);
		else
			StepOn(instance, memory);
	}

	/// <summary>The 0x006249E0 constant setup: stores the slide step <see cref="SlideStepValue"/> in <see cref="SlideStep"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006249E0)]
	public static void InitializeStep(INativeMemory memory) => memory.WriteUInt32(SlideStep, SlideStepValue);

	private static void StepOff(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(instance + OffTexturesOffset));
		double height = ReadSingle(memory, instance + SlideHeightOffset);
		if (!(height >= 0.0))
		{
			double next = height - ReadSingle(memory, SlideStep);
			if (!double.IsNaN(next) && !(next < 0.0))
				next = 0.0;
			WriteSingle(memory, instance + SlideHeightOffset, (float)next);
		}
		if (memory.ReadUInt32(instance + FadeDirectionOffset) == 1)
		{
			double sum = 0.1f + (double)ReadSingle(memory, instance + FadeOffset);
			if (double.IsNaN(sum) || sum < 1.0)
			{
				WriteSingle(memory, instance + FadeOffset, (float)sum);
			}
			else
			{
				memory.WriteUInt32(instance + FadeDirectionOffset, 0);
				memory.WriteUInt32(instance + FadeOffset, 0x3F800000);
			}
		}
		else
		{
			double next = (double)ReadSingle(memory, instance + FadeOffset) - 0.1f;
			if (next > 0.0)
			{
				WriteSingle(memory, instance + FadeOffset, (float)next);
			}
			else
			{
				memory.WriteUInt32(instance + FadeDirectionOffset, 1);
				memory.WriteUInt32(instance + FadeOffset, 0);
			}
		}
		int turn = unchecked((int)memory.ReadUInt32(instance + TurnOffset));
		if (turn > 0)
			memory.WriteUInt32(instance + TurnOffset, unchecked((uint)(turn - 0x333)));
	}

	private static void StepOn(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(instance + OnTexturesOffset));
		double height = ReadSingle(memory, instance + SlideHeightOffset);
		if (height > -0.7f)
		{
			double next = (double)ReadSingle(memory, SlideStep) + height;
			if (!(next > -0.7f))
				next = -0.7f;
			WriteSingle(memory, instance + SlideHeightOffset, (float)next);
		}
		int turn = unchecked((int)memory.ReadUInt32(instance + TurnOffset));
		if (turn < 0x2000)
			memory.WriteUInt32(instance + TurnOffset, unchecked((uint)(turn + 0x333)));
	}

	private static void SelectModel(uint instance, uint archiveGlobal, uint recordGlobal, INativeMemory memory, IGlowSwitchHost host)
	{
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(archiveGlobal), 0));
		memory.WriteUInt32(instance + OffTexturesOffset, memory.ReadUInt32(memory.ReadUInt32(recordGlobal)));
		memory.WriteUInt32(instance + OnTexturesOffset, memory.ReadUInt32(memory.ReadUInt32(recordGlobal) + 4));
	}

	private static void Clear(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + ModelOffset, 0);
		memory.WriteUInt32(instance + OffTexturesOffset, 0);
		memory.WriteUInt32(instance + OnTexturesOffset, 0);
	}

	/// <summary>The model selection of each area, 1 to 0x23: 0 none, 1 first archive plus turn flag, 2 by marker switch, 3 and 4 and 5 the fixed archives.</summary>
	private static readonly byte[] AreaKinds =
	[
		5, 5, 4, 4, 4, 5, 5, 3, 3, 3, 0, 0, 0, 0, 0, 2, 2, 0, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1,
	];

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}

/// <summary>
/// The sound marker of a switch glow object, vtable <c>0x00B2842C</c>: counts a delay down, plays its sound kind once and
/// releases itself.
/// </summary>
public static class GlowSwitchMarker
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2842C;

	/// <summary>The global holding the type name pointer the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C5684;

	/// <summary>The offset of the sound kind.</summary>
	public const int KindOffset = 0x1C;

	/// <summary>The offset of the delay in frames.</summary>
	public const int DelayOffset = 0x20;

	/// <summary>The 0x00624160 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624160)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGlowSwitchHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00624184 destructor: stores <see cref="Vtable"/> and runs the task object base destructor (0x008171E8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624184)]
	public static void Destroy(uint instance, INativeMemory memory, IGlowSwitchHost host) =>
		NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The 0x00624870 constructor (thiscall, three arguments): runs the task object base constructor (0x008193CC) under
	/// <paramref name="parent"/>, stores the kind and delay, the vtable and the type name; a delay of zero or less plays
	/// the sound at once and releases the object. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="kind">The sound kind.</param>
	/// <param name="delay">The delay in frames.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00624870)]
	public static uint Construct(uint instance, uint parent, uint kind, uint delay, INativeMemory memory, IGlowSwitchHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance + DelayOffset, delay);
		memory.WriteUInt32(instance + KindOffset, kind);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		if (unchecked((int)delay) <= 0)
		{
			PlaySound(instance, memory, host);
			MarkReleased(instance, memory);
		}
		return instance;
	}

	/// <summary>
	/// The 0x00624908 sound: kind 1 plays 0x58E, 2 plays 0x575, 3 and 4 play 0x581 and 0x582 outside areas 0x10 and 0x11,
	/// 5 plays 0x35 and 6 plays 0x92 (all with zero position, offset and flags).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00624908)]
	public static void PlaySound(uint instance, INativeMemory memory, IGlowSwitchHost host)
	{
		switch (memory.ReadUInt32(instance + KindOffset))
		{
			case 1:
				host.PlaySound(0x58E, 0, 0, 0);
				break;
			case 2:
				host.PlaySound(0x575, 0, 0, 0);
				break;
			case 3:
				if (host.GetAreaId() is not (0x10 or 0x11))
					host.PlaySound(0x581, 0, 0, 0);
				break;
			case 4:
				if (host.GetAreaId() is not (0x10 or 0x11))
					host.PlaySound(0x582, 0, 0, 0);
				break;
			case 5:
				host.PlaySound(0x35, 0, 0, 0);
				break;
			case 6:
				host.PlaySound(0x92, 0, 0, 0);
				break;
		}
	}

	private static void MarkReleased(uint instance, INativeMemory memory) =>
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));

	/// <summary>The 0x006249BC update (vtable slot 1): counts the delay down and, when it reaches zero, plays the sound and releases the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006249BC)]
	public static void Update(uint instance, INativeMemory memory, IGlowSwitchHost host)
	{
		uint delay = unchecked(memory.ReadUInt32(instance + DelayOffset) - 1);
		memory.WriteUInt32(instance + DelayOffset, delay);
		if (delay != 0)
			return;
		PlaySound(instance, memory, host);
		MarkReleased(instance, memory);
	}
}
