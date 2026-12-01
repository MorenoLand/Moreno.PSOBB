using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the save probe steps call.</summary>
public interface ISaveProbeHost
{
	/// <summary>0x6C44AC: the character save name, "PSO_CHARACTER" (cdecl; <c>SaveFileCheck.GetCharacterName</c>).</summary>
	uint GetCharacterSaveName();

	/// <summary>0x82C198: zero when the named save exists on the handle, otherwise a status (cdecl; <c>SaveFileCheck.Check</c>).</summary>
	int CheckSaveFile(int handle, uint name);

	/// <summary>0x6C3158: starts the PSO_SYSTEM load; zero or the file-check status (cdecl; <c>SystemSave.Start</c>).</summary>
	int StartSystemLoad();
}

/// <summary>Step handlers 1 and 2 of the step table at <c>0x9A2D7C</c> (step 0 <c>0x427BB4</c>, step 3 <c>0x61CDB0</c>).</summary>
public static class SaveProbeSteps
{
	/// <summary>The status the file check returns for a missing save.</summary>
	public const int MissingStatus = -251;

	/// <summary>Step 1: moves to step 2 when the character save check on handle 0 returns non-zero.</summary>
	[Original(0x004027C8)]
	public static void StepCheckCharacterSave(uint instance, INativeMemory memory, ISaveProbeHost host)
	{
		if (host.CheckSaveFile(0, host.GetCharacterSaveName()) != 0)
			memory.WriteUInt32(instance + 0x1C, 2);
	}

	/// <summary>Step 2: starts the system save load and moves to step 3 unless it reports a missing save (-251).</summary>
	[Original(0x004027E8)]
	public static void StepStartSystemLoad(uint instance, INativeMemory memory, ISaveProbeHost host)
	{
		if (host.StartSystemLoad() != MissingStatus)
			memory.WriteUInt32(instance + 0x1C, 3);
	}
}
