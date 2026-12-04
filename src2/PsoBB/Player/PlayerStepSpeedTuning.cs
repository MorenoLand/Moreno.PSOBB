using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// The four movement tuning floats at 0x00A94300..0x00A9430C and the step speed record at player +0x6B8 (scale, then a cleared dword).
/// </summary>
public static class PlayerStepSpeedTuning
{
	/// <summary>The step speed scale global (1.0 after initialisation); the record's scale starts from it.</summary>
	public const uint StepSpeedScaleGlobal = 0x00A94300;

	/// <summary>The second tuning float (8.0 after initialisation).</summary>
	public const uint SecondTuningGlobal = 0x00A94304;

	/// <summary>The third tuning float (1.5 after initialisation).</summary>
	public const uint ThirdTuningGlobal = 0x00A94308;

	/// <summary>The fourth tuning float (62500.0, 250 squared, after initialisation).</summary>
	public const uint FourthTuningGlobal = 0x00A9430C;

	/// <summary>The 0x0069864C static initialiser: stores 1.0, 8.0, 1.5 and 62500.0 into the four tuning globals.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0069864C)]
	public static void InitializeGlobals(INativeMemory memory)
	{
		memory.WriteUInt32(StepSpeedScaleGlobal, 0x3F800000);
		memory.WriteUInt32(SecondTuningGlobal, 0x41000000);
		memory.WriteUInt32(ThirdTuningGlobal, 0x3FC00000);
		memory.WriteUInt32(FourthTuningGlobal, 0x47742400);
	}

	/// <summary>The 0x006989E0 reset of the step speed record: copies the scale global to +0 and clears +4.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The scale global's dword (the original's <c>eax</c>).</returns>
	[Original(0x006989E0)]
	public static uint ResetRecord(uint instance, INativeMemory memory)
	{
		uint scale = memory.ReadUInt32(StepSpeedScaleGlobal);
		memory.WriteUInt32(instance, scale);
		memory.WriteUInt32(instance + 4, 0);
		return scale;
	}
}
