using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the photon blast cutscene objects (<see cref="BlastCutsceneBaseObject"/>, <see cref="BlastCutsceneTuning"/>, <see cref="BlastScreenStrip"/>).</summary>
public interface IBlastCutsceneHost : INativeObjectHost
{
	/// <summary>0x0068D5A8: the player character in slot <paramref name="index"/>, or zero (cdecl, one argument).</summary>
	/// <param name="index">The slot index.</param>
	/// <returns>The player's address or zero.</returns>
	uint GetPlayerBySlot(int index);

	/// <summary>0x007A900C: the signed difference of two 16-bit turn angles (cdecl, two arguments).</summary>
	/// <param name="first">The first angle.</param>
	/// <param name="second">The second angle.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	int SignedAngleDifference(uint first, uint second);

	/// <summary>0x0082DCBC: the sine of a turn angle (thiscall, angle in <c>ecx</c>, result in <c>st0</c>).</summary>
	/// <param name="angle">The angle.</param>
	/// <returns>The sine.</returns>
	float Sine(uint angle);

	/// <summary>0x0082DDD8: the cosine of a turn angle (thiscall, angle in <c>ecx</c>, result in <c>st0</c>).</summary>
	/// <param name="angle">The angle.</param>
	/// <returns>The cosine.</returns>
	float Cosine(uint angle);

	/// <summary>
	/// 0x0082B558: draws a screen strip from a descriptor (cdecl, four arguments: the descriptor, the vertex count, the raw float <paramref name="width"/> and <paramref name="style"/>).
	/// The descriptor holds the vertex array, the color array, a zero dword and the vertex count.
	/// </summary>
	/// <param name="vertices">The raw float dwords of the x and y of each vertex.</param>
	/// <param name="colors">The color of each vertex.</param>
	/// <param name="count">The vertex count.</param>
	/// <param name="width">The raw float second argument.</param>
	/// <param name="style">The style argument.</param>
	void DrawStrip(ReadOnlySpan<uint> vertices, ReadOnlySpan<uint> colors, int count, uint width, uint style);

	/// <summary>0x007A8F28: moves the point at <paramref name="origin"/> toward the point at <paramref name="target"/> by at most a raw float distance, writing <paramref name="destination"/> (cdecl, four arguments, result in <c>st0</c> ignored).</summary>
	/// <param name="origin">The address of the starting point.</param>
	/// <param name="target">The address of the target point.</param>
	/// <param name="distance">The raw float distance.</param>
	/// <param name="destination">The address that receives the moved point.</param>
	void MovePointToward(uint origin, uint target, uint distance, uint destination);

	/// <summary>0x004D3374: applies a camera override record (cdecl, one pointer argument); the record's field of view dword is at +0x14 and its eye and target vectors at +0x1C.</summary>
	/// <param name="fieldOfView">The field of view dword.</param>
	/// <param name="eyeAndTarget">The six raw float dwords of the eye vector and the target vector.</param>
	void ApplyCameraOverride(uint fieldOfView, ReadOnlySpan<uint> eyeAndTarget);

	/// <summary>0x004D6864: the camera flag record whose word at +2 is tested (cdecl, no arguments).</summary>
	/// <returns>The record's address.</returns>
	uint GetCameraFlagRecord();

	/// <summary>0x004D30F4: the current camera mode number in <c>ax</c> (cdecl, no arguments).</summary>
	/// <returns>The returned <c>eax</c>.</returns>
	uint GetCameraMode();

	/// <summary>0x004D31F4: requests a camera mode (cdecl, one argument).</summary>
	/// <param name="mode">The mode.</param>
	void RequestCameraMode(uint mode);

	/// <summary>0x004D3250: restores the default camera target and mode (cdecl, no arguments).</summary>
	void RestoreDefaultCamera();

	/// <summary>0x004D31DC: releases the temporary camera mode (cdecl, no arguments).</summary>
	void ReleaseTemporaryCamera();

	/// <summary>0x005BD1A8: starts a screen layer transition with a state and a flag (cdecl, two arguments).</summary>
	/// <param name="state">The state.</param>
	/// <param name="flag">The flag.</param>
	void StartLayerTransition(uint state, uint flag);

	/// <summary>0x005BD010: starts the screen layer transition for a flag (cdecl, one argument).</summary>
	/// <param name="flag">The flag.</param>
	void StartLayerTransitionAll(uint flag);

	/// <summary>0x00578B20: the notification the cutscene end calls (cdecl, no arguments).</summary>
	void NotifyCutsceneEnded();

	/// <summary>0x00578B2C: the notification the cutscene start calls (cdecl, no arguments).</summary>
	void NotifyCutsceneStarted();

	/// <summary>0x0082D990: pushes the matrix at <paramref name="matrix"/> on the matrix stack (thiscall with the matrix address in <c>ecx</c>).</summary>
	/// <param name="matrix">The matrix address.</param>
	void PushMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates the matrix stack head around the vertical axis (<c>ecx</c> zero, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint angle);

	/// <summary>0x00830AA0: transforms a point by the matrix stack head in place (<c>ecx</c> zero, point in <c>edx</c> and pushed, ret 4).</summary>
	/// <param name="point">The three raw float dwords of the point, transformed in place.</param>
	void TransformPoint(Span<uint> point);

	/// <summary>0x0082EB80: pops the matrix stack by the count in <c>ecx</c> (thiscall).</summary>
	/// <param name="count">The count.</param>
	void PopMatrix(uint count);

	/// <summary>0x007A9F38: the destructor of the base class of the cutscene object (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyCutsceneBase(uint instance);

	/// <summary>0x0067D87C: the destructor of the attached-effect object with vtable <c>0x00B38150</c> (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyAttachedEffectObject(uint instance);

	/// <summary>0x007A9318: the cutscene teardown step (cdecl, no arguments).</summary>
	void TeardownCutsceneState();

	/// <summary>0x0082FAC4: installs the per-frame callback (thiscall, callback address in <c>ecx</c>, zero removes it).</summary>
	/// <param name="callback">The callback address or zero.</param>
	void SetPerFrameCallback(uint callback);

	/// <summary>0x0083DC24: the display mode number (cdecl, no arguments).</summary>
	/// <returns>The mode.</returns>
	uint GetDisplayMode();

	/// <summary>0x00836500: applies a four-dword layout record (thiscall, record address in <c>ecx</c>).</summary>
	/// <param name="record">The four dwords of the record.</param>
	void ApplyLayoutRecord(ReadOnlySpan<uint> record);

	/// <summary>0x008173B4: whether the task and every parent remain unqueued for destruction (thiscall on the task, which may be zero).</summary>
	/// <param name="task">The task address.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint AreParentsUnqueued(uint task);

	/// <summary>0x00508DB8: moves an effect record to a position (thiscall, one pointer argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="position">The address of the position vector.</param>
	void MoveEffect(uint effect, uint position);

	/// <summary>0x00520C5C: fills a three-dword output vector from a position record (cdecl, two pointer arguments); the caller passes a zeroed local and ignores the result.</summary>
	/// <param name="output">The three dwords of the zeroed output vector.</param>
	/// <param name="position">The address of the position record.</param>
	void QueryEffectPosition(ReadOnlySpan<uint> output, uint position);

	/// <summary>0x00857E98: releases a block (cdecl, one argument).</summary>
	/// <param name="block">The block's address.</param>
	void ReleaseBlock(uint block);
}

/// <summary>
/// The photon blast tuning globals at <c>0x00A90030..0x00A90090</c>: four channels, each with a base value, a per-frame step, a live target value and a default.
/// </summary>
public static class BlastCutsceneTuning
{
	/// <summary>The base value of channel 0.</summary>
	public const uint BaseChannel0 = 0x00A90050;

	/// <summary>The base value of channel 1 (the strip scale).</summary>
	public const uint BaseChannel1 = 0x00A90054;

	/// <summary>The base value of channel 2 (the strip angle, an integer).</summary>
	public const uint BaseChannel2 = 0x00A90058;

	/// <summary>The base value of channel 3 (the strip vertex count).</summary>
	public const uint BaseChannel3 = 0x00A9005C;

	/// <summary>The per-frame step of channel 0.</summary>
	public const uint StepChannel0 = 0x00A90060;

	/// <summary>The per-frame step of channel 1.</summary>
	public const uint StepChannel1 = 0x00A90064;

	/// <summary>The per-frame step of channel 2 (an integer).</summary>
	public const uint StepChannel2 = 0x00A90068;

	/// <summary>The per-frame step of channel 3.</summary>
	public const uint StepChannel3 = 0x00A9006C;

	/// <summary>The target value of channel 0.</summary>
	public const uint TargetChannel0 = 0x00A90070;

	/// <summary>The target value of channel 1.</summary>
	public const uint TargetChannel1 = 0x00A90074;

	/// <summary>The target value of channel 2 (an integer).</summary>
	public const uint TargetChannel2 = 0x00A90078;

	/// <summary>The target value of channel 3.</summary>
	public const uint TargetChannel3 = 0x00A9007C;

	/// <summary>The default value of channel 0.</summary>
	public const uint DefaultChannel0 = 0x00A90080;

	/// <summary>The default value of channel 1.</summary>
	public const uint DefaultChannel1 = 0x00A90084;

	/// <summary>The default value of channel 2.</summary>
	public const uint DefaultChannel2 = 0x00A90088;

	/// <summary>The default value of channel 3.</summary>
	public const uint DefaultChannel3 = 0x00A9008C;

	/// <summary>The float the step is scaled by (1/30).</summary>
	public const uint StepScale = 0x0093BAC4;

	/// <summary>The lower limit of channel 0 edits.</summary>
	public const uint Channel0Minimum = 0x0093BB24;

	/// <summary>The upper limit of channel 0 edits.</summary>
	public const uint Channel0Maximum = 0x0093BB20;

	/// <summary>The lower limit of channel 1 edits.</summary>
	public const uint Channel1Minimum = 0x0093BB2C;

	/// <summary>The upper limit of channel 1 edits.</summary>
	public const uint Channel1Maximum = 0x0093BB28;

	/// <summary>The lower limit of channel 3 edits.</summary>
	public const uint Channel3Minimum = 0x0093BB34;

	/// <summary>The upper limit of channel 3 edits.</summary>
	public const uint Channel3Maximum = 0x0093BB30;

	/// <summary>The per-frame step scale of the second scale triplet: 1.0 at <c>0x00A903A0</c>.</summary>
	public const uint ScaleTripletFirst = 0x00A903A0;

	/// <summary>The second element of the triplet: 8.0 at <c>0x00A903A4</c>.</summary>
	public const uint ScaleTripletSecond = 0x00A903A4;

	/// <summary>The third element of the triplet: 1.5 at <c>0x00A903A8</c>.</summary>
	public const uint ScaleTripletThird = 0x00A903A8;

	/// <summary>
	/// The <c>0x0067B85C</c> channel edit (cdecl): the record at <paramref name="request"/> holds a selector at +4 and a value at +8; the selector's C remainder by four picks the
	/// channel and the value is stored when the player of that slot exists and the value is inside the channel's limits (channel 2 takes the truncated integer).
	/// </summary>
	/// <param name="request">The request record's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067B85C)]
	public static void ApplyChannelEdit(uint request, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint rawValue = memory.ReadUInt32(request + 8);
		float value = BitConverter.UInt32BitsToSingle(rawValue);
		int channel = unchecked((int)memory.ReadUInt32(request + 4)) % 4;
		if (host.GetPlayerBySlot(channel) == 0)
		{
			return;
		}

		switch (channel)
		{
			case 0:
				StoreLimitedChannel(memory, value, rawValue, Channel0Minimum, Channel0Maximum, TargetChannel0, BaseChannel0, StepChannel0);
				break;
			case 1:
				StoreLimitedChannel(memory, value, rawValue, Channel1Minimum, Channel1Maximum, TargetChannel1, BaseChannel1, StepChannel1);
				break;
			case 2:
				int angle = TruncateToInt32(value);
				memory.WriteUInt32(TargetChannel2, unchecked((uint)angle));
				int difference = host.SignedAngleDifference(memory.ReadUInt32(BaseChannel2), unchecked((uint)angle));
				memory.WriteUInt32(StepChannel2, unchecked((uint)TruncateToInt32((double)difference * ReadSingle(memory, StepScale))));
				break;
			case 3:
				StoreLimitedChannel(memory, value, rawValue, Channel3Minimum, Channel3Maximum, TargetChannel3, BaseChannel3, StepChannel3);
				break;
		}
	}

	/// <summary>
	/// The <c>0x0067C4FC</c> initializer: stores the default tuning values in the globals at <c>0x00A90030..0x00A9008C</c>; the base and target of channel 2 take the default of channel 2 read first.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067C4FC)]
	public static void InitializeDefaults(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint angleDefault = memory.ReadUInt32(DefaultChannel2);
		memory.WriteUInt32(0x00A90040, 0x3F800000);
		memory.WriteUInt32(0x00A90044, 0x41000000);
		memory.WriteUInt32(DefaultChannel1, 0x3F800000);
		memory.WriteUInt32(0x00A90048, 0x3FC00000);
		memory.WriteUInt32(0x00A9003C, 0x3DBF258C);
		memory.WriteUInt32(BaseChannel1, 0x3F800000);
		memory.WriteUInt32(BaseChannel2, angleDefault);
		memory.WriteUInt32(0x00A90038, 0x3E4CCCCD);
		memory.WriteUInt32(0x00A9004C, 0x3F800000);
		memory.WriteUInt32(TargetChannel1, 0x3F800000);
		memory.WriteUInt32(TargetChannel2, angleDefault);
		memory.WriteUInt32(0x00A90030, 0x00001999);
		memory.WriteUInt32(0x00A90034, 0x40B9999A);
		memory.WriteUInt32(DefaultChannel0, 0x3E800000);
		memory.WriteUInt32(DefaultChannel3, 0x41200000);
		memory.WriteUInt32(BaseChannel0, 0x3E800000);
		memory.WriteUInt32(BaseChannel3, 0x41200000);
		memory.WriteUInt32(TargetChannel0, 0x3E800000);
		memory.WriteUInt32(TargetChannel3, 0x41200000);
	}

	/// <summary>The <c>0x0067C5B0</c> reset: copies the four default values into both the target and the base of each channel.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067C5B0)]
	public static void ResetToDefaults(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint first = memory.ReadUInt32(DefaultChannel0);
		uint second = memory.ReadUInt32(DefaultChannel1);
		uint third = memory.ReadUInt32(DefaultChannel2);
		uint fourth = memory.ReadUInt32(DefaultChannel3);
		memory.WriteUInt32(TargetChannel0, first);
		memory.WriteUInt32(TargetChannel1, second);
		memory.WriteUInt32(TargetChannel2, third);
		memory.WriteUInt32(TargetChannel3, fourth);
		memory.WriteUInt32(BaseChannel0, first);
		memory.WriteUInt32(BaseChannel1, second);
		memory.WriteUInt32(BaseChannel2, third);
		memory.WriteUInt32(BaseChannel3, fourth);
	}

	/// <summary>The <c>0x0067D5C0</c> initializer: stores 1.0, 8.0 and 1.5 in the three floats at <c>0x00A903A0</c>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067D5C0)]
	public static void InitializeScaleTriplet(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(ScaleTripletFirst, 0x3F800000);
		memory.WriteUInt32(ScaleTripletSecond, 0x41000000);
		memory.WriteUInt32(ScaleTripletThird, 0x3FC00000);
	}

	/// <summary>Converts like the x87 <c>fistp</c> with truncation: values outside the 32-bit range and NaN give <see cref="int.MinValue"/>.</summary>
	/// <param name="value">The value.</param>
	/// <returns>The truncated integer.</returns>
	internal static int TruncateToInt32(double value) =>
		value > -2147483649.0 && value < 2147483648.0 ? (int)Math.Truncate(value) : int.MinValue;

	internal static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void StoreLimitedChannel(INativeMemory memory, float value, uint rawValue, uint minimum, uint maximum, uint target, uint baseValue, uint step)
	{
		if (!(value >= ReadSingle(memory, minimum)))
		{
			return;
		}

		if (value > ReadSingle(memory, maximum))
		{
			return;
		}

		memory.WriteUInt32(target, rawValue);
		float stored = ReadSingle(memory, target);
		float scale = ReadSingle(memory, StepScale);
		memory.WriteUInt32(step, BitConverter.SingleToUInt32Bits((float)(((double)stored - ReadSingle(memory, baseValue)) * scale)));
	}
}

/// <summary>
/// The screen strip builder (<c>0x0067BFD0</c>): projects the control points at +0x14 of its object through the strip tuning and draws the strip.
/// </summary>
public static class BlastScreenStrip
{
	/// <summary>The offset of the control point words: a signed x and a signed y word per point, four bytes apart.</summary>
	public const uint PointsOffset = 0x14;

	/// <summary>The offset of the interpolation factor float.</summary>
	public const uint BlendOffset = 0x9C;

	/// <summary>The float 240.0 added to every projected y.</summary>
	public const uint CenterY = 0x0093BAFC;

	/// <summary>The float 320.0 added to every projected x.</summary>
	public const uint CenterX = 0x0093BB00;

	/// <summary>The float 0.5 added to an x whose y word is odd.</summary>
	public const uint HalfPixel = 0x0093BB04;

	/// <summary>The float 30.0 the odd x is scaled by.</summary>
	public const uint PixelScale = 0x0093BB08;

	/// <summary>The vertex color stored for every strip point.</summary>
	public const uint VertexColor = 0x20FFFFFF;

	/// <summary>
	/// The <c>0x0067BFD0</c> strip builder (thiscall): builds <c>(int)[0x00A9005C]</c> vertices, the first and last interpolated between two projected points by the float at +0x9C and the rest single projected points
	/// (control point <c>i + 2</c> for vertex <c>i</c>), then draws them. The original keeps the vertex and color arrays in a 0x1D4-byte frame that holds at most 32 vertices; a larger count overruns that frame and the port does not model that.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067BFD0)]
	public static void Draw(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = BlastCutsceneTuning.TruncateToInt32(BlastCutsceneTuning.ReadSingle(memory, BlastCutsceneTuning.BaseChannel3));
		uint[] vertices = new uint[count > 0 ? 2 * count : 0];
		uint[] colors = new uint[count > 0 ? count : 0];
		for (int index = 0; index < count; index++)
		{
			if (index == 0)
			{
				WriteBlended(memory, host, instance, instance + 0x1C, instance + 0x20, vertices, 0);
			}
			else if (index == count - 1)
			{
				uint first = instance + PointsOffset + 4 * (uint)count;
				WriteBlended(memory, host, instance, first, first + 4, vertices, index);
			}
			else
			{
				(double x, double y) = Project(memory, host, instance + 0x1C + 4 * (uint)index);
				vertices[2 * index] = BitConverter.SingleToUInt32Bits((float)x);
				vertices[2 * index + 1] = BitConverter.SingleToUInt32Bits((float)y);
			}

			colors[index] = VertexColor;
		}

		host.DrawStrip(vertices, colors, count, 0xC2EA0000, 0x42);
	}

	private static void WriteBlended(INativeMemory memory, IBlastCutsceneHost host, uint instance, uint firstPoint, uint secondPoint, uint[] vertices, int index)
	{
		(double firstX, double firstY) = Project(memory, host, firstPoint);
		float x1 = (float)firstX;
		float y1 = (float)firstY;
		(double x2, double y2) = Project(memory, host, secondPoint);
		double blend = BlastCutsceneTuning.ReadSingle(memory, instance + BlendOffset);
		vertices[2 * index] = BitConverter.SingleToUInt32Bits((float)(x2 + ((double)x1 - x2) * blend));
		vertices[2 * index + 1] = BitConverter.SingleToUInt32Bits((float)(y2 + blend * ((double)y1 - y2)));
	}

	private static (double X, double Y) Project(INativeMemory memory, IBlastCutsceneHost host, uint point)
	{
		int x = unchecked((short)memory.ReadUInt16(point));
		int y = unchecked((short)memory.ReadUInt16(point + 2));
		float scaledX = (y & 1) != 0
			? (float)(((double)x + BlastCutsceneTuning.ReadSingle(memory, HalfPixel)) * BlastCutsceneTuning.ReadSingle(memory, PixelScale))
			: (float)(30 * x);
		float offsetX = (float)((double)scaledX - BlastCutsceneTuning.ReadSingle(memory, CenterX));
		float offsetY = (float)((double)(25 * y) - BlastCutsceneTuning.ReadSingle(memory, CenterY));
		float sine = host.Sine(memory.ReadUInt32(BlastCutsceneTuning.BaseChannel2));
		float cosine = host.Cosine(memory.ReadUInt32(BlastCutsceneTuning.BaseChannel2));
		double scale = BlastCutsceneTuning.ReadSingle(memory, BlastCutsceneTuning.BaseChannel1);
		double projectedX = ((double)cosine * offsetX + (double)offsetY * -(double)sine) * scale + BlastCutsceneTuning.ReadSingle(memory, CenterX);
		double projectedY = ((double)sine * offsetX + (double)cosine * offsetY) * scale + BlastCutsceneTuning.ReadSingle(memory, CenterY);
		return (projectedX, projectedY);
	}
}

/// <summary>
/// The photon blast cutscene base object (vtable <c>0x00B380C8</c>): a camera rig of four anchor points at +0x104..+0x130 that follows the player, with a list of effect records at +0x148 (+0x100 of them, 0x20 bytes each).
/// </summary>
public static class BlastCutsceneBaseObject
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B380C8;

	/// <summary>The vtable of the attached-effect object destroyed by <see cref="DeletingDestroyAttachedEffectObject"/>.</summary>
	public const uint AttachedEffectVtable = 0x00B38150;

	/// <summary>The offset of the effect record count.</summary>
	public const uint RecordCountOffset = 0x100;

	/// <summary>The offset of the pointer to the effect records.</summary>
	public const uint RecordsOffset = 0x148;

	/// <summary>The offset of the stage word (0 following the player, 1 cutscene camera).</summary>
	public const uint StageOffset = 0xFC;

	/// <summary>The offset of the camera layout selector (0 or nonzero).</summary>
	public const uint LayoutOffset = 0x138;

	/// <summary>The offset of the flags word whose bit 0 marks the cutscene as ended.</summary>
	public const uint FlagsOffset = 0x154;

	/// <summary>The address of the global holding the player slot used by the camera rig.</summary>
	public const uint RigPlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The address of the matrix the rig pushes.</summary>
	public const uint RigMatrix = 0x00A21740;

	/// <summary>The per-frame callback address (<c>0x0067CCD8</c>).</summary>
	public const uint PerFrameCallback = 0x0067CCD8;

	/// <summary>The effect record list base of the callback (<c>0x00A903BC</c>).</summary>
	public const uint CallbackRecordsGlobal = 0x00A903BC;

	/// <summary>The effect record count of the callback (<c>0x00A903C0</c>).</summary>
	public const uint CallbackCountGlobal = 0x00A903C0;

	/// <summary>The frame counter of the callback (<c>0x00A903C4</c>).</summary>
	public const uint CallbackFrameGlobal = 0x00A903C4;

	/// <summary>The byte at <c>0x00AAFC88</c>: 0 while the cutscene hides the interface, 1 after.</summary>
	public const uint InterfaceHiddenGlobal = 0x00AAFC88;

	/// <summary>The dword at <c>0x00AAFCC4</c> that enables the dependent flag.</summary>
	public const uint InterfaceLinkGlobal = 0x00AAFCC4;

	/// <summary>The dword at <c>0x00A114D0</c> written with the same value as <see cref="InterfaceHiddenGlobal"/>.</summary>
	public const uint InterfaceLinkedFlagGlobal = 0x00A114D0;

	/// <summary>The four interface task globals whose word at +8 gets bit 0x10 set and cleared.</summary>
	public static ReadOnlySpan<uint> InterfaceTaskGlobals => [0x00ACA358, 0x00ACA354, 0x00ACA350, 0x00ACA34C];

	/// <summary>The <c>0x0067C5F8</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067C5F8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x0067C61C</c> destructor: stores <see cref="Vtable"/>, clears the record pointer at +0x148 and runs the base destructor (<c>0x007A9F38</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067C61C)]
	public static void Destroy(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + RecordsOffset, 0);
		host.DestroyCutsceneBase(instance);
	}

	/// <summary>The <c>0x0067D858</c> deleting destructor of the attached-effect object (thiscall, ret 4): runs its destructor (<c>0x0067D87C</c>) and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067D858)]
	public static void DeletingDestroyAttachedEffectObject(uint instance, uint flags, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DestroyAttachedEffectObject(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x0067C7D8</c> per-frame step (thiscall): in stage 0 it moves the anchors at +0x110 and +0x104 toward +0x128 and +0x11C by 0.48 and 0.55 and applies them as a camera override with field of view 16930;
	/// in stage 1 it sets bit 0 of the word at +8 unless the camera flag record's word at +2 has bit 0 clear and the camera mode is 5.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067C7D8)]
	public static void StepCameraRig(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint stage = memory.ReadUInt32(instance + StageOffset);
		if (stage == 0)
		{
			host.MovePointToward(instance + 0x110, instance + 0x128, 0x3EF5C28F, instance + 0x110);
			host.MovePointToward(instance + 0x104, instance + 0x11C, 0x3F0CCCCD, instance + 0x104);
			uint[] eyeAndTarget =
			[
				memory.ReadUInt32(instance + 0x110),
				memory.ReadUInt32(instance + 0x114),
				memory.ReadUInt32(instance + 0x118),
				memory.ReadUInt32(instance + 0x104),
				memory.ReadUInt32(instance + 0x108),
				memory.ReadUInt32(instance + 0x10C),
			];
			host.ApplyCameraOverride(0x4222, eyeAndTarget);
			return;
		}

		if (stage != 1)
		{
			return;
		}

		uint flagWord = memory.ReadUInt16(host.GetCameraFlagRecord() + 2);
		if ((flagWord & 1) == 0 && (host.GetCameraMode() & 0xFFFF) == 5)
		{
			return;
		}

		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The <c>0x0067C8AC</c> start (vtable slot 12, thiscall): places the camera anchors, clears the interface-hidden byte (and the linked flag when the link dword is set), starts the layer transition and sets bit 0x10 of the word at +8 of each
	/// interface task that exists.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067C8AC)]
	public static void BeginCutscene(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		PlaceCameraAnchors(instance, memory, host);
		uint link = memory.ReadUInt32(InterfaceLinkGlobal);
		memory.WriteByte(InterfaceHiddenGlobal, 0);
		if (link != 0)
		{
			memory.WriteUInt32(InterfaceLinkedFlagGlobal, 0);
		}

		StartLayerTransitionToDefault(host);
		host.NotifyCutsceneStarted();
		foreach (uint global in InterfaceTaskGlobals)
		{
			uint task = memory.ReadUInt32(global);
			if (task != 0)
			{
				memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 0x10));
			}
		}
	}

	/// <summary>
	/// The <c>0x0067CB70</c> end (vtable slot 13, thiscall): unless bit 0 of the flags at +0x154 is set it releases the camera, sets the interface-hidden byte (and the linked flag when the link dword is set), starts the layer transition for
	/// flag 0 and notifies the end; then it clears bit 0x10 of the word at +8 of each interface task that exists.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067CB70)]
	public static void EndCutscene(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
		{
			ReleaseCamera(host);
			uint link = memory.ReadUInt32(InterfaceLinkGlobal);
			memory.WriteByte(InterfaceHiddenGlobal, 1);
			if (link != 0)
			{
				memory.WriteUInt32(InterfaceLinkedFlagGlobal, 1);
			}

			StartLayerTransitionForFlag(host);
			host.NotifyCutsceneEnded();
		}

		foreach (uint global in InterfaceTaskGlobals)
		{
			uint task = memory.ReadUInt32(global);
			if (task != 0)
			{
				memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) & 0xFFEF));
			}
		}
	}

	/// <summary>
	/// The <c>0x0067C93C</c> anchor placement (thiscall): builds four anchor points relative to the player of the slot in <c>0x00A9C4F4</c> (the set depends on the layout word at +0x138), rotates them by the player's angle at +0x60 through the matrix stack,
	/// adds the player's position at +0x38 and stores them at +0x110, +0x128, +0x104 and +0x11C, then requests camera mode 9. It does nothing when the player does not exist.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067C93C)]
	public static void PlaceCameraAnchors(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool defaultLayout = memory.ReadUInt32(instance + LayoutOffset) == 0;
		uint[][] points =
		[
			[0xC0400000, 0x40D66666, 0x41300000],
			[defaultLayout ? 0x41E651ECu : 0xC1100000u, defaultLayout ? 0x422FAE14u : 0x42680000u, 0x42000000u],
			[0x00000000, 0x41000000, 0x00000000],
			[0x00000000, defaultLayout ? 0x421C0000u : 0x42600000u, 0x00000000],
		];
		uint player = host.GetPlayerBySlot(unchecked((int)memory.ReadUInt32(RigPlayerSlotGlobal)));
		if (player == 0)
		{
			return;
		}

		host.PushMatrix(RigMatrix);
		host.RotateMatrixY(memory.ReadUInt32(player + 0x60));
		foreach (uint[] point in points)
		{
			host.TransformPoint(point);
		}

		host.PopMatrix(1);
		float playerX = BlastCutsceneTuning.ReadSingle(memory, player + 0x38);
		float playerY = BlastCutsceneTuning.ReadSingle(memory, player + 0x3C);
		float playerZ = BlastCutsceneTuning.ReadSingle(memory, player + 0x40);
		(uint Offset, int Point)[] destinations = [(0x110, 0), (0x128, 1), (0x104, 2), (0x11C, 3)];
		foreach ((uint offset, int index) in destinations)
		{
			uint[] point = points[index];
			memory.WriteUInt32(instance + offset, AddPlayerOffset(point[0], playerX));
			memory.WriteUInt32(instance + offset + 4, AddPlayerOffset(point[1], playerY));
			memory.WriteUInt32(instance + offset + 8, AddPlayerOffset(point[2], playerZ));
		}

		host.RequestCameraMode(9);
	}

	/// <summary>The <c>0x0067CB60</c> layer transition: starts the transition for state 0x3F with flag 0.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0067CB60)]
	public static void StartLayerTransitionToDefault(IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.StartLayerTransition(0x3F, 0);
	}

	/// <summary>The <c>0x0067CC08</c> camera release: restores the default camera target and mode, then releases the temporary camera mode.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0067CC08)]
	public static void ReleaseCamera(IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.RestoreDefaultCamera();
		host.ReleaseTemporaryCamera();
	}

	/// <summary>The <c>0x0067CC14</c> layer transition: starts the transition for flag 0.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0067CC14)]
	public static void StartLayerTransitionForFlag(IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.StartLayerTransitionAll(0);
	}

	/// <summary>The <c>0x0067CC20</c> record release (thiscall): releases the effect record block at +0x148 when it exists.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067CC20)]
	public static void ReleaseRecords(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint records = memory.ReadUInt32(instance + RecordsOffset);
		if (records != 0)
		{
			host.ReleaseBlock(records);
		}
	}

	/// <summary>
	/// The <c>0x0067CC34</c> effect record upkeep (thiscall): for each of the +0x100 records of 0x20 bytes it clears the task pointer at +0 when that task is queued for destruction, then, while the pointer remains,
	/// moves the effect to the record's position at +4 or, when the dword at +0x10 is negative, to the object's position at +0x38.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067CC34)]
	public static void UpdateRecordEffects(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + RecordCountOffset) == 0)
		{
			return;
		}

		uint offset = 0;
		uint index = 0;
		do
		{
			uint firstRecords = memory.ReadUInt32(instance + RecordsOffset);
			if (host.AreParentsUnqueued(memory.ReadUInt32(offset + firstRecords)) == 0)
			{
				memory.WriteUInt32(offset + memory.ReadUInt32(instance + RecordsOffset), 0);
			}

			uint records = memory.ReadUInt32(instance + RecordsOffset);
			uint effect = memory.ReadUInt32(offset + records);
			if (effect != 0)
			{
				if (unchecked((int)memory.ReadUInt32(offset + records + 0x10)) < 0)
				{
					host.MoveEffect(effect, instance + 0x38);
				}
				else
				{
					host.MoveEffect(effect, records + offset + 4);
				}
			}

			offset += 0x20;
			index++;
		}
		while (index < memory.ReadUInt32(instance + RecordCountOffset));
	}

	/// <summary>The <c>0x0067CCC8</c> callback removal: runs the cutscene teardown step and removes the per-frame callback.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0067CCC8)]
	public static void RemovePerFrameCallback(IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.TeardownCutsceneState();
		host.SetPerFrameCallback(0);
	}

	/// <summary>
	/// The <c>0x0067CCD8</c> per-frame callback (no arguments): queries the effect position of each global record whose dword at +0x10 equals the frame counter at <see cref="CallbackFrameGlobal"/>
	/// (into a zeroed local vector the original discards), then increments the frame counter.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067CCD8)]
	public static void RunPerFrameCallback(INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = unchecked((int)memory.ReadUInt32(CallbackCountGlobal));
		uint frame = memory.ReadUInt32(CallbackFrameGlobal);
		if (count > 0)
		{
			uint offset = 0;
			int index = 0;
			do
			{
				uint records = memory.ReadUInt32(CallbackRecordsGlobal);
				if (frame == memory.ReadUInt32(records + offset + 0x10))
				{
					host.QueryEffectPosition([0, 0, 0], records + offset + 4);
					count = unchecked((int)memory.ReadUInt32(CallbackCountGlobal));
					frame = memory.ReadUInt32(CallbackFrameGlobal);
				}

				offset += 0x20;
				index++;
			}
			while (index < count);
		}

		memory.WriteUInt32(CallbackFrameGlobal, frame + 1);
	}

	/// <summary>
	/// The <c>0x0067D5E0</c> callback installation (thiscall): publishes the record list and count of the object at <c>0x00A903BC</c> and <c>0x00A903C0</c>, resets the frame counter, installs <see cref="PerFrameCallback"/>
	/// and applies a four-dword layout record chosen by the display mode (1 or 2). For any other mode the original passes four uninitialized stack dwords; the port passes zeros.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067D5E0)]
	public static void InstallPerFrameCallback(uint instance, INativeMemory memory, IBlastCutsceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint records = memory.ReadUInt32(instance + RecordsOffset);
		uint count = memory.ReadUInt32(instance + RecordCountOffset);
		memory.WriteUInt32(CallbackFrameGlobal, 0);
		memory.WriteUInt32(CallbackRecordsGlobal, records);
		memory.WriteUInt32(CallbackCountGlobal, count);
		host.SetPerFrameCallback(PerFrameCallback);
		uint mode = host.GetDisplayMode();
		uint[] record = [0, 0, 0, 0];
		if (mode == 1)
		{
			record = [1, 0, 0, 1];
		}
		else if (mode == 2)
		{
			record = [2, 1, 0, 2];
		}

		host.ApplyLayoutRecord(record);
	}

	private static uint AddPlayerOffset(uint pointBits, float playerValue) =>
		BitConverter.SingleToUInt32Bits((float)((double)BitConverter.UInt32BitsToSingle(pointBits) + playerValue));
}
