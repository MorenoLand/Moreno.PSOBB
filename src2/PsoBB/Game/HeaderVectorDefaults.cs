using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// Twelve copies of one header-level static float triple, <c>(1.0, 8.0, 1.5)</c>, that the original
/// gives every translation unit including that header. Each copy is filled by its own CRT dynamic
/// initializer (initializer table entries <c>0x009A261C..0x009A2648</c>); nothing else in the binary
/// reads or writes them.
/// </summary>
public static class HeaderVectorDefaults
{
	/// <summary>The value every initializer stores: <c>(1.0, 8.0, 1.5)</c>.</summary>
	public static readonly Vector3 Value = new(1.0f, 8.0f, 1.5f);

	/// <summary>Gets or sets header triple copy 0 (<c>0x00A8E29C</c>).</summary>
	[OriginalGlobal(0x00A8E29C)]
	public static Vector3 Copy0 { get; set; }

	/// <summary>Gets or sets header triple copy 1 (<c>0x00A8E2A8</c>).</summary>
	[OriginalGlobal(0x00A8E2A8)]
	public static Vector3 Copy1 { get; set; }

	/// <summary>Gets or sets header triple copy 2 (<c>0x00A8E2B4</c>).</summary>
	[OriginalGlobal(0x00A8E2B4)]
	public static Vector3 Copy2 { get; set; }

	/// <summary>Gets or sets header triple copy 3 (<c>0x00A8E2C0</c>).</summary>
	[OriginalGlobal(0x00A8E2C0)]
	public static Vector3 Copy3 { get; set; }

	/// <summary>Gets or sets header triple copy 4 (<c>0x00A8E2CC</c>).</summary>
	[OriginalGlobal(0x00A8E2CC)]
	public static Vector3 Copy4 { get; set; }

	/// <summary>Gets or sets header triple copy 5 (<c>0x00A8E2D8</c>).</summary>
	[OriginalGlobal(0x00A8E2D8)]
	public static Vector3 Copy5 { get; set; }

	/// <summary>Gets or sets header triple copy 6 (<c>0x00A8E2E4</c>).</summary>
	[OriginalGlobal(0x00A8E2E4)]
	public static Vector3 Copy6 { get; set; }

	/// <summary>Gets or sets header triple copy 7 (<c>0x00A8E2F0</c>).</summary>
	[OriginalGlobal(0x00A8E2F0)]
	public static Vector3 Copy7 { get; set; }

	/// <summary>Gets or sets header triple copy 8 (<c>0x00A8E2FC</c>).</summary>
	[OriginalGlobal(0x00A8E2FC)]
	public static Vector3 Copy8 { get; set; }

	/// <summary>Gets or sets header triple copy 9 (<c>0x00A8E308</c>).</summary>
	[OriginalGlobal(0x00A8E308)]
	public static Vector3 Copy9 { get; set; }

	/// <summary>Gets or sets header triple copy 10 (<c>0x00A8E314</c>).</summary>
	[OriginalGlobal(0x00A8E314)]
	public static Vector3 Copy10 { get; set; }

	/// <summary>Gets or sets header triple copy 11 (<c>0x00A8E320</c>).</summary>
	[OriginalGlobal(0x00A8E320)]
	public static Vector3 Copy11 { get; set; }

	/// <summary>
	/// Static initializer at <c>0x006001B0</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 0
	/// (<c>0x00A8E29C</c>).
	/// </summary>
	[Original(0x006001B0)]
	public static void InitializeCopy0() => Copy0 = Value;

	/// <summary>
	/// Static initializer at <c>0x0060054C</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 1
	/// (<c>0x00A8E2A8</c>).
	/// </summary>
	[Original(0x0060054C)]
	public static void InitializeCopy1() => Copy1 = Value;

	/// <summary>
	/// Static initializer at <c>0x00600968</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 2
	/// (<c>0x00A8E2B4</c>).
	/// </summary>
	[Original(0x00600968)]
	public static void InitializeCopy2() => Copy2 = Value;

	/// <summary>
	/// Static initializer at <c>0x00600B98</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 3
	/// (<c>0x00A8E2C0</c>).
	/// </summary>
	[Original(0x00600B98)]
	public static void InitializeCopy3() => Copy3 = Value;

	/// <summary>
	/// Static initializer at <c>0x00600E84</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 4
	/// (<c>0x00A8E2CC</c>).
	/// </summary>
	[Original(0x00600E84)]
	public static void InitializeCopy4() => Copy4 = Value;

	/// <summary>
	/// Static initializer at <c>0x00600EA4</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 5
	/// (<c>0x00A8E2D8</c>).
	/// </summary>
	[Original(0x00600EA4)]
	public static void InitializeCopy5() => Copy5 = Value;

	/// <summary>
	/// Static initializer at <c>0x0060114C</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 6
	/// (<c>0x00A8E2E4</c>).
	/// </summary>
	[Original(0x0060114C)]
	public static void InitializeCopy6() => Copy6 = Value;

	/// <summary>
	/// Static initializer at <c>0x00601680</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 7
	/// (<c>0x00A8E2F0</c>).
	/// </summary>
	[Original(0x00601680)]
	public static void InitializeCopy7() => Copy7 = Value;

	/// <summary>
	/// Static initializer at <c>0x00601A98</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 8
	/// (<c>0x00A8E2FC</c>).
	/// </summary>
	[Original(0x00601A98)]
	public static void InitializeCopy8() => Copy8 = Value;

	/// <summary>
	/// Static initializer at <c>0x00601D80</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 9
	/// (<c>0x00A8E308</c>).
	/// </summary>
	[Original(0x00601D80)]
	public static void InitializeCopy9() => Copy9 = Value;

	/// <summary>
	/// Static initializer at <c>0x00602104</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 10
	/// (<c>0x00A8E314</c>).
	/// </summary>
	[Original(0x00602104)]
	public static void InitializeCopy10() => Copy10 = Value;

	/// <summary>
	/// Static initializer at <c>0x006023E0</c>: stores <c>(1.0, 8.0, 1.5)</c> into header triple copy 11
	/// (<c>0x00A8E320</c>).
	/// </summary>
	[Original(0x006023E0)]
	public static void InitializeCopy11() => Copy11 = Value;
}
