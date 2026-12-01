namespace PsoBB.Save;

/// <summary>The native services the system save checks at 0x0040312C and 0x00403178 call.</summary>
public interface ISystemSaveCheckHost
{
	/// <summary>0x6C44BC: the system save file name.</summary>
	uint GetSystemSaveName();

	/// <summary>0x82C198: checks a file (cdecl handle, name); zero when it exists, -251 when it is absent.</summary>
	int CheckFile(uint handle, uint name);

	/// <summary>0x82C16C: the file length or a negative check status (cdecl handle, name).</summary>
	int FileLength(uint handle, uint name);

	/// <summary>0x6C3F0C: loads the system save; non-zero when its stored checksum differs.</summary>
	int ChecksumDiffers();
}

/// <summary>The system save checks the scene-2 start-game modes run.</summary>
public static class SystemSaveChecks
{
	/// <summary>The status <c>0x82C198</c> returns for an absent file.</summary>
	public const int MissingStatus = -251;

	/// <summary>
	/// Returns 1 when the check fails other than absent or the file is empty; otherwise (absent or non-empty) returns
	/// whether the loaded checksum differs.
	/// </summary>
	[Original(0x0040312C)]
	public static int CheckSystemSave(ISystemSaveCheckHost host)
	{
		uint name = host.GetSystemSaveName();
		int status = host.CheckFile(0, name);
		if (status == 0)
		{
			if (host.FileLength(0, name) <= 0)
				return 1;
		}
		else if (status != MissingStatus)
			return 1;
		return host.ChecksumDiffers() != 0 ? 1 : 0;
	}

	/// <summary>Returns 1 when the system save file check passes, otherwise 0.</summary>
	[Original(0x00403178)]
	public static int SystemSaveExists(ISystemSaveCheckHost host) => host.CheckFile(0, host.GetSystemSaveName()) == 0 ? 1 : 0;
}
