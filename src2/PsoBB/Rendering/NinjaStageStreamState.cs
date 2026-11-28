using PsoBB.Mathematics;
namespace PsoBB.Rendering;

/// <summary>
/// Per-stage texture stream state for the Ninja chunk path: the transform states each stage binds,
/// the stage flag table, and the stream projection matrix the stage matrices come from.
/// </summary>
public static class NinjaStageStreamState
{
	/// <summary>Gets the transform state identifiers per stream stage at <c>0x0098A5E0</c>.</summary>
	[OriginalGlobal(0x0098A5E0)]
	public static int[] TransformStates { get; } = [16, 17, 18, 19];

	/// <summary>Gets the per-index stream flag bits at <c>0x00A219A0</c>.</summary>
	[OriginalGlobal(0x00A219A0)]
	public static uint[] StageFlags { get; } = [0x00000000, 0x00020000, 0x00010000, 0x00030000, 0x00000004, 0x00000010, 0x0000000D, 0x00000007];

	/// <summary>Gets the stream projection matrix bound from <c>0x00A21800</c>.</summary>
	[OriginalGlobal(0x00A21800)]
	public static float[] StreamMatrix { get; } =
		[0.5f, 0.0f, 0.0f, 0.0f, 0.0f, -0.5f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.5f, 0.5f, 0.0f, 1.0f];

	/// <summary>Gets the clear matrix buffer bound from <c>0x00ACC000</c>.</summary>
	[OriginalGlobal(0x00ACC000)]
	public static float[] ClearMatrix { get; } = new float[16];

	/// <summary>Resets the clear matrix buffer to zeroes.</summary>
	public static void ResetGlobals() => Array.Clear(ClearMatrix);

	/// <summary>
	/// Selects texture stage state twenty-four mode two for a stage and binds the stream projection matrix to its transform state.
	/// </summary>
	/// <param name="stage">The stream stage index.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	/// <param name="submitTransform">Receives each transform update as (state, matrix).</param>
	[Original(0x00835DB4)]
	public static void SetStageStreamMatrix(int stage, Action<int, int, int>? submitStageState, Action<int, Matrix4x4>? submitTransform)
	{
		submitStageState?.Invoke(stage, 24, 2);
		submitTransform?.Invoke(TransformStates[stage], ToMatrix(StreamMatrix));
	}

	/// <summary>
	/// Selects texture stage state twenty-four mode zero for a stage and binds the clear matrix to its transform state.
	/// </summary>
	/// <param name="stage">The stream stage index.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	/// <param name="submitTransform">Receives each transform update as (state, matrix).</param>
	[Original(0x00835DE8)]
	public static void ClearStageStreamMatrix(int stage, Action<int, int, int>? submitStageState, Action<int, Matrix4x4>? submitTransform)
	{
		submitStageState?.Invoke(stage, 24, 0);
		submitTransform?.Invoke(TransformStates[stage], ToMatrix(ClearMatrix));
	}

	/// <summary>
	/// Reads a sixteen-float block into a matrix in row-major order.
	/// </summary>
	/// <param name="block">The sixteen floats.</param>
	/// <returns>The matrix.</returns>
	private static Matrix4x4 ToMatrix(ReadOnlySpan<float> block) => new(
		block[0], block[1], block[2], block[3],
		block[4], block[5], block[6], block[7],
		block[8], block[9], block[10], block[11],
		block[12], block[13], block[14], block[15]);

	/// <summary>
	/// Writes texture stage state eleven for a stage, merging the value with the stream flag bits of an index.
	/// </summary>
	/// <param name="stage">The stream stage index.</param>
	/// <param name="index">The index into the stage flag table.</param>
	/// <param name="value">The flag value merged with the table bits.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	[Original(0x00835E1C)]
	public static void SetStageStreamFlags(int stage, int index, int value, Action<int, int, int>? submitStageState)
	{
		submitStageState?.Invoke(stage, 11, value | (int)StageFlags[index]);
	}

	/// <summary>
	/// Selects texture stage state twenty-four mode 259 for a stage and binds a matrix to its transform state.
	/// </summary>
	/// <param name="stage">The stream stage index.</param>
	/// <param name="matrix">The matrix bound to the stage transform state.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	/// <param name="submitTransform">Receives each transform update as (state, matrix).</param>
	[Original(0x00835CFC)]
	public static void SetStageStreamMatrixAlternate(
		int stage,
		Matrix4x4 matrix,
		Action<int, int, int>? submitStageState,
		Action<int, Matrix4x4>? submitTransform)
	{
		submitStageState?.Invoke(stage, 24, 259);
		submitTransform?.Invoke(TransformStates[stage], matrix);
	}

	/// <summary>
	/// Combines a matrix with the stage's current transform and rebinds the stage stream matrix.
	/// </summary>
	/// <param name="stage">The stream stage index.</param>
	/// <param name="matrix">The matrix combined with the stage's current transform.</param>
	/// <param name="getTransform">Returns the stage's current transform; the machine reads it through device vtable slot 152.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	/// <param name="submitTransform">Receives each transform update as (state, matrix).</param>
	[Original(0x00835D6C)]
	public static void CombineStageStreamMatrix(
		int stage,
		Matrix4x4 matrix,
		Func<int, Matrix4x4>? getTransform,
		Action<int, int, int>? submitStageState,
		Action<int, Matrix4x4>? submitTransform)
	{
		Matrix4x4 current = getTransform?.Invoke(TransformStates[stage]) ?? default;
		Matrix4x4 combined = Matrix4x4.Multiply(matrix, current);
		submitStageState?.Invoke(stage, 24, 2);
		submitTransform?.Invoke(TransformStates[stage], combined);
	}
}
