using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The archive, model, motion and texture globals the player flag zone objects share (0x00A8FCEC..0x00A8FD14) and their loader and release.</summary>
public static class PlayerFlagZoneArchive
{
	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The loader record of the archive built in the areas 8..10.</summary>
	public const uint FirstAreaRecord = 0x009C95E8;

	/// <summary>The loader record of the archive built in the special areas (and the areas 28 and 29).</summary>
	public const uint SpecialAreaRecord = 0x009C960C;

	/// <summary>The loader record of the archive built in every other area.</summary>
	public const uint DefaultRecord = 0x009C95BC;

	/// <summary>The tuning global set to 1.0.</summary>
	public const uint TuningFirstGlobal = 0x00A8FCEC;

	/// <summary>The tuning global set to 8.0.</summary>
	public const uint TuningSecondGlobal = 0x00A8FCF0;

	/// <summary>The tuning global set to 1.5.</summary>
	public const uint TuningThirdGlobal = 0x00A8FCF4;

	/// <summary>The texture list the zones bind second.</summary>
	public const uint SecondTexturesGlobal = 0x00A8FCF8;

	/// <summary>The texture list the zones bind first.</summary>
	public const uint FirstTexturesGlobal = 0x00A8FCFC;

	/// <summary>The second motion.</summary>
	public const uint SecondMotionGlobal = 0x00A8FD00;

	/// <summary>The first motion.</summary>
	public const uint FirstMotionGlobal = 0x00A8FD04;

	/// <summary>The third model.</summary>
	public const uint ThirdModelGlobal = 0x00A8FD08;

	/// <summary>The second model.</summary>
	public const uint SecondModelGlobal = 0x00A8FD0C;

	/// <summary>The first model.</summary>
	public const uint FirstModelGlobal = 0x00A8FD10;

	/// <summary>The model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FD14;

	/// <summary>The <c>0x0066C900</c> release: deletes the archive (<c>0x004066A8</c> with 1) and clears its global when there is one.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C900)]
	public static void ReleaseArchive(INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The <c>0x0066CC08</c> tuning initializer: stores 1.0, 8.0 and 1.5 (floats) at <see cref="TuningFirstGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066CC08)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The <c>0x0066CC28</c> loader (cdecl, no arguments): picks the loader record by the area (8..10, a special area or 28 and 29, anything else), builds the archive into <see cref="ArchiveGlobal"/>
	/// and stores its models, motions and textures in the globals. A failed allocation leaves the global zero and the archive queries still run on it, as in the original.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066CC28)]
	public static void Load(INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int area = unchecked((int)host.GetAreaIndex());
		uint record;
		uint[] entries;
		if (area >= 8 && area <= 10)
		{
			record = FirstAreaRecord;
			entries = [0, 2, 1, 1, 0, 2, 2];
		}
		else if (host.GetSpecialAreaFlag() != 0 || area == 0x1C || area == 0x1D)
		{
			record = SpecialAreaRecord;
			entries = [0, 1, 1, 0, 0, 0, 0];
		}
		else
		{
			record = DefaultRecord;
			entries = [0, 2, 1, 1, 0, 2, 2];
		}

		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, record);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(FirstModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entries[0]));
		memory.WriteUInt32(SecondModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entries[1]));
		memory.WriteUInt32(ThirdModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entries[2]));
		memory.WriteUInt32(FirstMotionGlobal, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), entries[3]));
		memory.WriteUInt32(SecondMotionGlobal, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), entries[4]));
		memory.WriteUInt32(FirstTexturesGlobal, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), entries[5]));
		memory.WriteUInt32(SecondTexturesGlobal, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), entries[6]));
		uint loaded = memory.ReadUInt32(ArchiveGlobal);
		if (loaded != 0)
			host.FinishArchiveLoad(loaded);
	}
}
