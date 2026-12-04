using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Player;

/// <summary>The native callees of the player task's draw pass (<see cref="PlayerTaskDrawPass"/>).</summary>
public interface IPlayerTaskDrawPassHost
{
	/// <summary>0x00807AC0: the current area id (cdecl, no arguments).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x007BA638 (thiscall, three float words on the stack, ret 0xC): tests the task against a draw range.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="first">The first float word.</param>
	/// <param name="second">The second float word (the far distance).</param>
	/// <param name="third">The third float word.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint MeasureDrawRange(uint instance, uint first, uint second, uint third);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the task in <c>ecx</c> and the given stack arguments (the +0x24 slot, ret 8); returns <c>eax</c>.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="function">The function the vtable slot holds.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>The +0x10C virtual function (thiscall, two stack arguments, ret 8): writes the world position of attach point <paramref name="index"/> into <paramref name="point"/>.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="function">The function the vtable slot holds.</param>
	/// <param name="index">The attach point index.</param>
	/// <param name="point">Receives the three float words of the point, a local of the original's frame.</param>
	void GetAttachPoint(uint instance, uint function, uint index, Span<uint> point);

	/// <summary>0x00505B00: whether the overlay area gate holds (cdecl, no arguments).</summary>
	/// <returns>Non-zero when it holds.</returns>
	uint IsOverlayAreaActive();

	/// <summary>0x00505A9C: begins the player overlay draw for a slot (cdecl, two arguments).</summary>
	/// <param name="slot">The 16-bit slot at +0x1C.</param>
	/// <param name="mode">The second argument.</param>
	/// <returns>Non-zero when the overlay began.</returns>
	uint BeginPlayerOverlay(uint slot, uint mode);

	/// <summary>0x00505BF8: ends the player overlay draw (cdecl, one argument).</summary>
	/// <param name="mode">The argument.</param>
	void EndPlayerOverlay(uint mode);

	/// <summary>0x00502C78: whether a position lies inside a radius of the view (cdecl, a position pointer and a float word).</summary>
	/// <param name="position">The address of the position.</param>
	/// <param name="radius">The raw float radius.</param>
	/// <returns>Non-zero when inside.</returns>
	uint IsPositionInViewRadius(uint position, uint radius);

	/// <summary>0x00688E9C: whether bit 0x800000 of the word at +0x33C is set (thiscall).</summary>
	/// <param name="instance">The task.</param>
	/// <returns>One when set, otherwise zero.</returns>
	uint IsStatusBit800000Set(uint instance);

	/// <summary>0x0069D6D8: whether bit 0x100 of the word at +0x30 is set while bit 0x4000000 is clear (thiscall).</summary>
	/// <param name="instance">The task.</param>
	/// <returns>One when so, otherwise zero.</returns>
	uint IsFlag100WithoutFlag4000000(uint instance);

	/// <summary>0x0068A3FC: whether the task's action mode permits palette execution (thiscall).</summary>
	/// <param name="instance">The task.</param>
	/// <returns>Non-zero when permitted.</returns>
	uint CanUseActionMode(uint instance);

	/// <summary>0x00698A08: starts an action on the task (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The task.</param>
	/// <param name="action">The action id.</param>
	/// <param name="priority">The second argument.</param>
	void StartAction(uint instance, int action, uint priority);

	/// <summary>0x00794548: prepares the task's draw state (cdecl, one argument).</summary>
	/// <param name="instance">The task.</param>
	void PrepareDrawState(uint instance);

	/// <summary>0x00794750: restores the draw state (cdecl, no arguments).</summary>
	void RestoreDrawState();

	/// <summary>0x0069830C: initializes a render state record (thiscall).</summary>
	/// <param name="record">The record.</param>
	void InitializeRenderStateRecord(uint record);

	/// <summary>0x00698348: applies a render state record (thiscall).</summary>
	/// <param name="record">The record.</param>
	void ApplyRenderStateRecord(uint record);

	/// <summary>0x0082D7B0: pushes the matrix stack (cdecl, no arguments).</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack (cdecl, no arguments).</summary>
	void PopMatrix();

	/// <summary>0x0082D990: pushes a copy of a matrix on the matrix stack (matrix in <c>ecx</c>).</summary>
	/// <param name="matrix">The matrix.</param>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082DAB0: restores the render state (cdecl, no arguments).</summary>
	void RestoreRenderState();

	/// <summary>0x0082DBAC: turns render state 0x1C off (cdecl, no arguments).</summary>
	void DisableRenderState();

	/// <summary>0x008316B4 (<c>ecx</c> 0, vector in <c>edx</c>): translates the matrix stack head by a vector.</summary>
	/// <param name="vector">The three float words.</param>
	void TranslateStackHead(ReadOnlySpan<uint> vector);

	/// <summary>0x0082D8BC (<c>ecx</c> 0, angle in <c>edx</c>): rotates the matrix stack head around the vertical axis.</summary>
	/// <param name="angle">The angle.</param>
	void RotateStackHeadY(uint angle);

	/// <summary>0x0082E9E4 (<c>ecx</c> 0, angle in <c>edx</c>): rotates the matrix stack head around the horizontal axis.</summary>
	/// <param name="angle">The angle.</param>
	void RotateStackHeadX(uint angle);

	/// <summary>0x00830C04 (<c>ecx</c> 0, angle in <c>edx</c>): rotates the matrix stack head around the depth axis.</summary>
	/// <param name="angle">The angle.</param>
	void RotateStackHeadZ(uint angle);

	/// <summary>0x00830B74 (<c>ecx</c> 0, three stack arguments, ret 12): translates the matrix stack head by three float words.</summary>
	/// <param name="x">The first word.</param>
	/// <param name="y">The second word.</param>
	/// <param name="z">The third word.</param>
	void TranslateStackHead(uint x, uint y, uint z);

	/// <summary>0x0082FA0C (<c>ecx</c> 0, three stack arguments, ret 12): scales the matrix stack head by three float words.</summary>
	/// <param name="x">The first word.</param>
	/// <param name="y">The second word.</param>
	/// <param name="z">The third word.</param>
	void ScaleStackHead(uint x, uint y, uint z);

	/// <summary>0x007A8D98 (cdecl, three pointers): converts the direction at <paramref name="direction"/> to two angles written through arguments 1 and 2.</summary>
	/// <param name="direction">The address of the direction.</param>
	/// <param name="first">The value written through argument 1.</param>
	/// <param name="second">The value written through argument 2.</param>
	void ComputeDirectionAngles(uint direction, out uint first, out uint second);

	/// <summary>0x0082D6F0: stores the render flags word at 0x00AF034C (cdecl, one argument).</summary>
	/// <param name="flags">The new value.</param>
	void SetRenderFlags(uint flags);

	/// <summary>0x0082D6FC: sets the depth range registers (cdecl, two arguments).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void SetDepthRange(int first, uint second);

	/// <summary>0x0082D710: makes the four-dword color record at an address current (cdecl, one argument).</summary>
	/// <param name="color">The record address.</param>
	void ApplyColor(uint color);

	/// <summary>0x007A9044: resets the view render state (cdecl, no arguments).</summary>
	void ResetViewRenderState();

	/// <summary>0x007A950C: applies the dim render color and raises render flag 0x400 (cdecl, no arguments).</summary>
	void ApplyDimRenderColor();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082FA9C: opens a posed-model draw (cdecl, no arguments).</summary>
	void BeginPosedModelDraw();

	/// <summary>0x0082FAAC: closes the posed-model draw (cdecl, no arguments).</summary>
	void EndPosedModelDraw();

	/// <summary>0x007AA8C8: updates the task's model pose (thiscall).</summary>
	/// <param name="instance">The task.</param>
	void UpdateModelPose(uint instance);

	/// <summary>0x007AA984: updates the task's model pose in its flagged form (thiscall).</summary>
	/// <param name="instance">The task.</param>
	void UpdateModelPoseFlagged(uint instance);

	/// <summary>0x007AAB2C: updates the body model (thiscall, three arguments, ret 0xC).</summary>
	/// <param name="instance">The task.</param>
	/// <param name="first">The first argument (the word at +0xF8).</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument (the word at +0xE0).</param>
	void UpdateBodyModel(uint instance, uint first, uint second, uint third);

	/// <summary>0x0052D46C: draws the blob shadow (cdecl, one argument).</summary>
	/// <param name="mode">The argument.</param>
	void DrawBlobShadow(uint mode);

	/// <summary>0x0082E1E8: draws a model record plainly (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x007A94A0: selects a draw pass (cdecl, one argument).</summary>
	/// <param name="pass">The pass.</param>
	void SelectDrawPass(uint pass);

	/// <summary>0x007A94B0: restores the saved draw pass (cdecl, no arguments).</summary>
	void RestoreDrawPass();

	/// <summary>0x004E71A8: begins an attachment overlay (cdecl, no arguments).</summary>
	void BeginAttachmentOverlay();

	/// <summary>0x004E71C8: ends the attachment overlay (cdecl, no arguments).</summary>
	void EndAttachmentOverlay();

	/// <summary>0x004E70C4: draws an attachment (cdecl, four arguments).</summary>
	/// <param name="model">The attachment model.</param>
	/// <param name="record">The address of the attachment record.</param>
	/// <param name="value">The word at +0x6FC.</param>
	/// <param name="dim">One when the dim pass is on.</param>
	void DrawAttachment(uint model, uint record, uint value, uint dim);
}

/// <summary>
/// The draw pass of the player task (vtable <c>0x00B39460</c>): poses and draws the body model, its three attachments, the shadow and the action-start check.
/// </summary>
public static class PlayerTaskDrawPass
{
	/// <summary>The task's vtable.</summary>
	public const uint Vtable = 0x00B39460;

	/// <summary>The render flags word the draw raises bits of.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The word whose bit 0x20 turns the overlay draw on.</summary>
	public const uint OverlayModeGlobal = 0x00ACA300;

	/// <summary>The float below which a task is drawn faded.</summary>
	public const uint FadeThresholdGlobal = 0x0093C764;

	/// <summary>The float added to the task's height for the shadow-less draw.</summary>
	public const uint HeightOffsetGlobal = 0x0093C76C;

	private const uint RangeGate = 0x24;
	private const uint AttachPoint = 0x10C;
	private const uint DrawRangeNear = 0x43160000;
	private const uint DrawRangeFar = 0x43C80000;
	private const uint DrawRangeFarArea = 0x461C4000;
	private const uint DrawRangeWidth = 0x41A00000;
	private const uint GateRangeSquared = 0x43C80000;
	private const uint GateRangeNear = 0x41A00000;
	private const uint LongRangeArea = 0x2C;
	private const uint NearViewRadius = 0x41200000;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>
	/// The 0x00689B50 range gate (vtable +0x24, ret 8): tests the task against the draw range, which is longer in area 0x2C.
	/// It ignores its two stack arguments.
	/// </summary>
	[Original(0x00689B50)]
	public static uint IsWithinDrawRange(uint instance, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint far = host.GetAreaId() == LongRangeArea ? DrawRangeFarArea : DrawRangeFar;
		return host.MeasureDrawRange(instance, DrawRangeNear, far, DrawRangeWidth);
	}

	/// <summary>
	/// Whether the pose draw is skipped: bit 0x2000000 of +0x30, a word at +0xDF0, or bit 4 of +0x33C together with a non-zero word at +0x330.
	/// </summary>
	private static bool IsPoseSkipped(uint instance, INativeMemory memory) =>
		(memory.ReadUInt32(instance + 0x30) & 0x2000000) != 0
		|| memory.ReadUInt32(instance + 0xDF0) != 0
		|| ((memory.ReadUInt32(instance + 0x33C) & 4) != 0 && unchecked((short)memory.ReadUInt16(instance + 0x330)) != 0);

	private static uint CallRangeGate(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeGate), [GateRangeSquared, GateRangeNear]);

	/// <summary>The shared tail: resets the +0x6E0 render state record, fades when needed and applies the record.</summary>
	private static void FinishRenderState(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		uint record = unchecked(instance + 0x6E0);
		host.InitializeRenderStateRecord(record);
		ApplyFadeRenderState(instance, memory, host);
		host.ApplyRenderStateRecord(record);
	}

	/// <summary>
	/// The 0x00689B80 draw (vtable +0x08): skips the pose when the range gate fails or the pose is skipped, draws the overlay when it is on,
	/// and otherwise draws the model with the range gate's result as the draw mode.
	/// </summary>
	[Original(0x00689B80)]
	public static void Render(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (IsPoseSkipped(instance, memory))
		{
			DrawBodyOnly(instance, memory, host);
			FinishRenderState(instance, memory, host);
			return;
		}

		uint range = CallRangeGate(instance, memory, host);
		if (range == 0)
		{
			memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x8000000);
			DrawBodyOnly(instance, memory, host);
			FinishRenderState(instance, memory, host);
			return;
		}

		if ((memory.ReadUInt32(OverlayModeGlobal) & 0x20) != 0 && host.IsOverlayAreaActive() != 0)
		{
			if (host.BeginPlayerOverlay(memory.ReadUInt16(instance + 0x1C), 1) != 0)
			{
				RenderWithOverlayDistance(instance, (float)unchecked((int)range), memory, host);
				host.EndPlayerOverlay(1);
			}

			return;
		}

		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xF7FFFFFF);
		host.RestoreRenderState();
		host.PrepareDrawState(instance);
		if ((memory.ReadUInt16(instance + 8) & 0x400) == 0)
		{
			DrawWithRenderFlag1(instance, range, memory, host);
		}

		FinishRenderState(instance, memory, host);
		host.RestoreDrawState();
	}

	private static void DrawBodyOnly(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		host.BeginPosedModelDraw();
		PoseBodyModel(instance, memory.ReadUInt32(instance + 0xC0), memory, host);
		host.EndPosedModelDraw();
	}

	private static void DrawWithRenderFlag1(uint instance, uint mode, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) | 1);
		DrawPlayerModel(instance, mode, memory, host);
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) & 0xFFFFFFFE);
	}

	/// <summary>
	/// The 0x00689D2C draw with an overlay distance (thiscall, one float argument, ret 4): draws the body model when the status bit and the word at +0x32C
	/// say so, otherwise draws the full model with the distance truncated to an integer draw mode.
	/// </summary>
	[Original(0x00689D2C)]
	public static void RenderWithOverlayDistance(uint instance, float distance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xF7FFFFFF);
		host.RestoreRenderState();
		host.PrepareDrawState(instance);
		if (host.IsStatusBit800000Set(instance) != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
		{
			PoseBodyModel(instance, memory.ReadUInt32(instance + 0xC0), memory, host);
		}
		else if ((memory.ReadUInt16(instance + 8) & 0x400) == 0)
		{
			uint mode = unchecked((uint)FloatingPointMath.TruncateToInt32(distance));
			DrawWithRenderFlag1(instance, mode, memory, host);
		}

		FinishRenderState(instance, memory, host);
		host.RestoreDrawState();
	}

	/// <summary>
	/// The 0x00689DEC model draw (thiscall, one argument, ret 4): draws the model at the task's position with its heading, scale and attachments;
	/// mode 2 selects the flagged pose, and the blob shadow follows an attach point unless the scale flag is set.
	/// </summary>
	[Original(0x00689DEC)]
	public static void DrawPlayerModel(uint instance, uint mode, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.PushMatrix();
		uint height = BitConverter.SingleToUInt32Bits((float)((double)ReadSingle(memory, instance + 0x3C) + ReadSingle(memory, instance + 0x6D4)));
		host.TranslateStackHead([memory.ReadUInt32(instance + 0x38), height, memory.ReadUInt32(instance + 0x40)]);
		host.RotateStackHeadY(memory.ReadUInt32(instance + 0x60));
		if ((memory.ReadUInt32(instance + 0x68C) & 1) != 0)
			host.ScaleStackHead(memory.ReadUInt32(instance + 0x694), memory.ReadUInt32(instance + 0x698), memory.ReadUInt32(instance + 0x69C));
		uint record = unchecked(instance + 0x6E0);
		host.InitializeRenderStateRecord(record);
		host.SetRenderFlags(8);
		ApplyFadeRenderState(instance, memory, host);
		if ((memory.ReadUInt16(instance + 8) & 0x400) != 0)
		{
			memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) | 0x810);
			host.SetDepthRange(-1, 0x800);
			host.ApplyDimRenderColor();
		}

		host.BindTextures(unchecked(instance + 0xDE8));
		host.BeginPosedModelDraw();
		if (mode == 2)
		{
			memory.WriteUInt32(instance + 0xB0, memory.ReadUInt32(instance + 0xB0) | 0x400);
			host.UpdateModelPoseFlagged(instance);
		}
		else
		{
			memory.WriteUInt32(instance + 0xB0, memory.ReadUInt32(instance + 0xB0) & 0xFFFFFBFF);
			host.UpdateModelPose(instance);
		}

		host.EndPosedModelDraw();
		DrawAttachedModels(instance, memory, host);
		host.ApplyRenderStateRecord(record);
		host.PopMatrix();
		bool scaled = (memory.ReadUInt32(instance + 0x68C) & 1) != 0;
		Span<uint> point = stackalloc uint[3];
		host.GetAttachPoint(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + AttachPoint), 1, point);
		host.PushMatrix();
		host.ComputeDirectionAngles(unchecked(instance + 0x250), out uint first, out uint second);
		uint shadowHeight = BitConverter.SingleToUInt32Bits((float)((double)ReadSingle(memory, HeightOffsetGlobal) + ReadSingle(memory, instance + 0x3C)));
		host.TranslateStackHead(point[0], shadowHeight, point[2]);
		host.RotateStackHeadZ(second);
		host.RotateStackHeadX(first);
		host.RotateStackHeadY(memory.ReadUInt32(instance + 0x60));
		host.RotateStackHeadX(0xFFFFC000);
		if (scaled && unchecked(instance + 0x694) != 0)
			host.ScaleStackHead(memory.ReadUInt32(instance + 0x694), memory.ReadUInt32(instance + 0x69C), 0x3F800000);
		host.DrawBlobShadow(0);
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0068A088 attachment draw (thiscall): draws the three attachment models held at +0x9A8, +0x9A4 and +0x9A0 under the matrices of the object at +0xE0.
	/// </summary>
	[Original(0x0068A088)]
	public static void DrawAttachedModels(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0x9A8) != 0)
		{
			host.PushMatrixCopy(unchecked(memory.ReadUInt32(instance + 0xE0) + 0xE80));
			host.BindTextures(unchecked(instance + 0xC7C));
			if ((memory.ReadUInt16(instance + 8) & 0x400) != 0)
				host.ApplyDimRenderColor();
			host.DrawModel(memory.ReadUInt32(instance + 0x9A8));
			host.ResetViewRenderState();
			host.PopMatrix();
		}

		if (memory.ReadUInt32(instance + 0x9A4) != 0)
		{
			host.PushMatrixCopy(unchecked(memory.ReadUInt32(instance + 0xE0) + 0xEC0));
			host.BindTextures(unchecked(instance + 0xB10));
			if ((memory.ReadUInt16(instance + 8) & 0x400) != 0)
				host.ApplyDimRenderColor();
			host.SelectDrawPass(3);
			host.BeginAttachmentOverlay();
			host.DrawModel(memory.ReadUInt32(instance + 0x9A4));
			host.EndAttachmentOverlay();
			host.RestoreDrawPass();
			host.ResetViewRenderState();
			host.PopMatrix();
		}

		if (memory.ReadUInt32(instance + 0x9A0) != 0)
		{
			host.PushMatrixCopy(unchecked(memory.ReadUInt32(instance + 0xE0) + 0xEC0));
			host.BindTextures(unchecked(instance + 0xB10));
			uint dim = (memory.ReadUInt16(instance + 8) & 0x400) != 0 ? 1u : 0u;
			host.BeginAttachmentOverlay();
			host.DrawAttachment(memory.ReadUInt32(instance + 0x9A0), unchecked(instance + 0x930), memory.ReadUInt32(instance + 0x6FC), dim);
			host.EndAttachmentOverlay();
			host.ResetViewRenderState();
			host.PopMatrix();
		}
	}

	/// <summary>The 0x0068A1A8 body pose (thiscall, one argument, ret 4): translates to the task position, rotates by its heading and updates the body model.</summary>
	[Original(0x0068A1A8)]
	public static void PoseBodyModel(uint instance, uint argument, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.PushMatrix();
		host.TranslateStackHead([memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40)]);
		host.RotateStackHeadY(memory.ReadUInt32(instance + 0x60));
		host.UpdateBodyModel(instance, memory.ReadUInt32(instance + 0xF8), argument, memory.ReadUInt32(instance + 0xE0));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0068A1E4 fade state (thiscall): when the float at +0x6FC is below the global threshold (or is a NaN), resets the view state, raises render flags
	/// 0x810, sets the depth range and applies the color at +0x6FC.
	/// </summary>
	[Original(0x0068A1E4)]
	public static void ApplyFadeRenderState(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float value = ReadSingle(memory, instance + 0x6FC);
		float threshold = ReadSingle(memory, FadeThresholdGlobal);
		if (value >= threshold)
			return;
		host.ResetViewRenderState();
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) | 0x810);
		host.SetDepthRange(-1, 0x800);
		host.ApplyColor(unchecked(instance + 0x6FC));
	}

	/// <summary>
	/// The 0x0068A22C near-view draw (vtable +0x0C): when the task's position lies within radius 10 of the view, draws it with the draw mode the range gate returns,
	/// unless the pose is skipped.
	/// </summary>
	[Original(0x0068A22C)]
	public static void RenderNearView(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance + 0x340, memory.ReadUInt32(instance + 0x340) & 0xFFFFFFFE);
		if (host.IsPositionInViewRadius(unchecked(instance + 0x38), NearViewRadius) == 0)
			return;
		memory.WriteUInt16(instance + 8, unchecked((ushort)(memory.ReadUInt16(instance + 8) | 0x400)));
		host.DisableRenderState();
		if (!IsPoseSkipped(instance, memory))
		{
			uint range = CallRangeGate(instance, memory, host);
			memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xF7FFFFFF);
			DrawPlayerModel(instance, range, memory, host);
			uint record = unchecked(instance + 0x6E0);
			host.InitializeRenderStateRecord(record);
			ApplyFadeRenderState(instance, memory, host);
			memory.WriteUInt32(instance + 0x340, memory.ReadUInt32(instance + 0x340) | 1);
			host.ApplyRenderStateRecord(record);
		}

		host.RestoreRenderState();
		memory.WriteUInt16(instance + 8, unchecked((ushort)(memory.ReadUInt16(instance + 8) & 0xFBFF)));
	}

	/// <summary>
	/// The 0x0068A320 action start (thiscall): starts action 0x13 when <see cref="IsActionReady"/> holds, else 0xE or 0xD (by bit 0x400 of +0x30) when bit 0x200 is set,
	/// else 0xA when bit 0x100 is set without bit 0x4000000, else the word at +0x6CA (or 0x10) when bit 0x10000 is set; returns one when an action started.
	/// </summary>
	[Original(0x0068A320)]
	public static uint StartPendingAction(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (IsActionReady(instance, memory, host) != 0)
		{
			host.StartAction(instance, 0x13, 5);
			return 1;
		}

		uint flags = memory.ReadUInt32(instance + 0x30);
		if ((flags & 0x200) != 0)
		{
			host.StartAction(instance, (flags & 0x400) != 0 ? 0xE : 0xD, 5);
			return 1;
		}

		if (host.IsFlag100WithoutFlag4000000(instance) != 0)
		{
			host.StartAction(instance, 0xA, 5);
			return 1;
		}

		flags = memory.ReadUInt32(instance + 0x30);
		if ((flags & 0x10000) == 0)
			return 0;
		if (unchecked((short)memory.ReadUInt16(instance + 0x6CA)) == 0x10)
		{
			host.StartAction(instance, 0x10, 5);
			return 1;
		}

		int action = unchecked((short)memory.ReadUInt16(instance + 0x6CA));
		memory.WriteUInt32(instance + 0x30, flags & 0xFFFEFFFF);
		host.StartAction(instance, action, 5);
		memory.WriteUInt16(instance + 0x6CA, 0);
		return 1;
	}

	/// <summary>The 0x0068A3E0 check (thiscall): returns bit 0x20 of the word at +0x30 when the action mode permits palette execution, otherwise zero.</summary>
	[Original(0x0068A3E0)]
	public static uint IsActionReady(uint instance, INativeMemory memory, IPlayerTaskDrawPassHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CanUseActionMode(instance) == 0)
			return 0;
		return memory.ReadUInt32(instance + 0x30) & 0x20;
	}
}
