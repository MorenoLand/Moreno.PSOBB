namespace PsoBB.Rendering;

using PsoBB.Mathematics;

/// <summary>
/// Ninja chunk draw state: the render values the chunk pipeline sets before a draw list runs, the
/// walk phase marker, the active stage selector, and the constant color floats mirrored to device
/// render state sixty.
/// </summary>
public static class NinjaChunkState
{
	private const float ColorScale = 255.0f;

	/// <summary>Gets or sets the value device render state twenty-four was last set to at <c>0x00ACC100</c>.</summary>
	[OriginalGlobal(0x00ACC100)]
	public static int StateValue { get; set; }

	/// <summary>Gets or sets the active render path mode at <c>0x00ACCAA0</c>.</summary>
	[OriginalGlobal(0x00ACCAA0)]
	public static int RenderPathMode { get; set; }

	/// <summary>Gets or sets the active chunk stage selector at <c>0x00ACCA80</c>.</summary>
	[OriginalGlobal(0x00ACCA80)]
	public static int StageSelector { get; set; }

	/// <summary>Gets the constant color floats at <c>0x00ACC170</c>: alpha, red, green, blue.</summary>
	[OriginalGlobal(0x00ACC170)]
	public static float[] ConstantColorFloats { get; } = new float[4];

	/// <summary>Gets the stage address mode table at <c>0x00A21944</c>.</summary>
	[OriginalGlobal(0x00A21944)]
	public static uint[] StageAddressTable { get; } = [3, 2];

	/// <summary>Gets the chunk texture handle table at <c>0x00A21950</c>.</summary>
	[OriginalGlobal(0x00A21950)]
	public static uint[] ChunkTextureTable { get; } = [1, 2, 3, 4, 5, 6, 7, 8];

	/// <summary>
	/// Writes the render states of a render path mode: mode one keeps lighting with the saved render
	/// value, mode two disables lighting, and mode zero restores lighting with the saved value.
	/// </summary>
	/// <param name="mode">The render path mode to apply (zero through two).</param>
	/// <param name="submitRenderState">Receives each device render state update as (state, value).</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	[Original(0x008363EC)]
	public static void SetRenderPathModeState(
		int mode,
		Action<int, int>? submitRenderState,
		Action<int, int, int>? submitStageState)
	{
		if (mode == 1)
		{
			submitRenderState?.Invoke(27, 1);
			submitStageState?.Invoke(StageSelector, 4, 4);
			submitRenderState?.Invoke(14, 1);
			submitRenderState?.Invoke(24, StateValue);
		}
		else if (mode == 2)
		{
			submitRenderState?.Invoke(27, 1);
			submitStageState?.Invoke(StageSelector, 4, 4);
			submitRenderState?.Invoke(14, 0);
			submitRenderState?.Invoke(24, 0);
		}
		else if (mode == 0)
		{
			submitRenderState?.Invoke(27, 0);
			submitStageState?.Invoke(StageSelector, 4, 3);
			submitRenderState?.Invoke(14, 1);
			submitRenderState?.Invoke(24, StateValue);
		}
	}

	/// <summary>
	/// Transitions between render path modes, applying the leaving mode's teardown states and the
	/// entering mode's setup states, and records the new mode.
	/// </summary>
	/// <param name="mode">The render path mode to transition to (zero through two).</param>
	/// <param name="submitRenderState">Receives each device render state update as (state, value).</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	[Original(0x008362F0)]
	public static void TransitionRenderPathMode(
		int mode,
		Action<int, int>? submitRenderState,
		Action<int, int, int>? submitStageState)
	{
		if (RenderPathMode == mode)
			return;
		if (RenderPathMode != 0)
		{
			if (RenderPathMode == 1)
			{
				if (mode != 0)
				{
					submitRenderState?.Invoke(14, 0);
					submitRenderState?.Invoke(24, 0);
				}
				else
				{
					submitRenderState?.Invoke(27, 0);
					submitStageState?.Invoke(StageSelector, 4, 3);
				}
				RenderPathMode = mode;
				return;
			}
			if (RenderPathMode == 2)
			{
				if (mode != 0)
				{
					submitRenderState?.Invoke(14, 1);
					submitRenderState?.Invoke(24, StateValue);
				}
				else
				{
					SetRenderPathModeState(0, submitRenderState, submitStageState);
				}
				RenderPathMode = mode;
				return;
			}
		}
		else if (mode == 1)
		{
			submitRenderState?.Invoke(27, 1);
			submitStageState?.Invoke(StageSelector, 4, 4);
			RenderPathMode = mode;
			return;
		}
		SetRenderPathModeState(mode, submitRenderState, submitStageState);
		RenderPathMode = mode;
	}

	/// <summary>
	/// Resets the chunk draw state globals to their shipped values.
	/// </summary>
	public static void ResetGlobals()
	{
		StateValue = 0;
		RenderPathMode = 0;
		StageSelector = 0;
		Array.Clear(ConstantColorFloats);
	}

	/// <summary>
	/// Applies the chunk pipeline's opening render states, packs the constant color floats into
	/// render state sixty, and clears the saved render value.
	/// </summary>
	/// <param name="submitRenderState">Receives each device render state update as (state, value).</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	[Original(0x0083205C)]
	public static void BeginChunkStates(Action<int, int>? submitRenderState, Action<int, int, int>? submitStageState)
	{
		submitRenderState?.Invoke(137, 0);
		submitRenderState?.Invoke(19, 5);
		submitRenderState?.Invoke(20, 6);
		submitRenderState?.Invoke(14, 1);
		uint packed =
			(unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)ConstantColorFloats[3] * ColorScale)))
			| (unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)ConstantColorFloats[2] * ColorScale)) << 8)
			| (unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)ConstantColorFloats[1] * ColorScale)) << 16)
			| (unchecked((uint)(byte)FloatingPointMath.TruncateToInt64((double)ConstantColorFloats[0] * ColorScale)) << 24);
		submitRenderState?.Invoke(60, unchecked((int)packed));
		submitStageState?.Invoke(0, 3, 3);
		submitStageState?.Invoke(0, 6, 3);
		SetStateValue(0, submitRenderState);
	}

	/// <summary>
	/// Sets the saved render value and writes it to device render state twenty-four.
	/// </summary>
	/// <param name="value">The value to save and write.</param>
	/// <param name="submitRenderState">Receives the device render state update as (state, value).</param>
	[Original(0x00830B08)]
	public static void SetStateValue(int value, Action<int, int>? submitRenderState)
	{
		StateValue = value;
		submitRenderState?.Invoke(24, value);
	}

	/// <summary>
	/// Sets the render path mode to three.
	/// </summary>
	[Original(0x008362E4)]
	public static void SetRenderPathModeThree() => RenderPathMode = 3;

	/// <summary>
	/// Binds a chunk record's two texture handles to render states nineteen and twenty while the
	/// texture strip flag is clear, then records the record's draw phase in the walk marker.
	/// </summary>
	/// <param name="record">The chunk record words.</param>
	/// <param name="submitRenderState">Receives each device render state update as (state, value).</param>
	/// <returns>The draw phase written to the walk marker.</returns>
	[Original(0x00832B68)]
	public static uint BindChunkTextures(ReadOnlySpan<uint> record, Action<int, int>? submitRenderState)
	{
		if ((NinjaColorState.StreamStateFlags & 0x20u) == 0)
		{
			submitRenderState?.Invoke(19, (int)ChunkTextureTable[(int)record[1]]);
			submitRenderState?.Invoke(20, (int)ChunkTextureTable[(int)record[2]]);
		}

		uint result = record[2] != 1u || (record[1] != 4u && record[1] != 1u) ? 1u : 0u;
		NinjaMaterialState.DrawPhase = result;
		return result;
	}

	/// <summary>
	/// Records a chunk record's draw phase in the walk marker.
	/// </summary>
	/// <param name="record">The chunk record words.</param>
	/// <returns>The draw phase written to the walk marker.</returns>
	[Original(0x00832BE8)]
	public static uint SetDrawPhase(ReadOnlySpan<uint> record)
	{
		uint result = record[2] != 1u || (record[1] != 4u && record[1] != 1u) ? 1u : 0u;
		NinjaMaterialState.DrawPhase = result;
		return result;
	}

	/// <summary>
	/// Writes a chunk record's two stage address modes for the active stage selector.
	/// </summary>
	/// <param name="record">The chunk record words.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	[Original(0x00832C4C)]
	public static void BindStageAddressModes(ReadOnlySpan<uint> record, Action<int, int, int>? submitStageState)
	{
		submitStageState?.Invoke(StageSelector, 13, (int)StageAddressTable[(int)record[1]]);
		submitStageState?.Invoke(StageSelector, 14, (int)StageAddressTable[(int)record[2]]);
	}

	/// <summary>
	/// Writes a chunk record's value to device render state one hundred thirty-seven.
	/// </summary>
	/// <param name="record">The chunk record words.</param>
	/// <param name="submitRenderState">Receives the device render state update as (state, value).</param>
	[Original(0x00832F98)]
	public static void SetRecordState(ReadOnlySpan<uint> record, Action<int, int>? submitRenderState)
	{
		submitRenderState?.Invoke(137, (int)record[1]);
	}

	/// <summary>
	/// Enables or disables the chunk vertex streams for a record, updating the stream flag and the
	/// walk marker.
	/// </summary>
	/// <param name="record">The chunk record words.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	/// <param name="submitTransform">Receives each transform update as (state, matrix).</param>
	[Original(0x00832FB4)]
	public static void BindChunkStreams(ReadOnlySpan<uint> record, Action<int, int, int>? submitStageState, Action<int, Matrix4x4>? submitTransform)
	{
		if (record[1] != 0u)
		{
			NinjaColorState.StreamStateFlags |= 2u;
			NinjaStageStreamState.SetStageStreamMatrix(0, submitStageState, submitTransform);
			NinjaStageStreamState.SetStageStreamFlags(0, 2, 0, submitStageState);
			NinjaMaterialState.DrawPhase = 0;
		}
		else if ((NinjaColorState.StreamStateFlags & 2u) != 0)
		{
			NinjaColorState.StreamStateFlags &= ~2u;
			NinjaStageStreamState.ClearStageStreamMatrix(0, submitStageState, submitTransform);
			NinjaStageStreamState.SetStageStreamFlags(0, 0, 0, submitStageState);
		}
	}
}
