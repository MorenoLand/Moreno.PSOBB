using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// The quest board steps that move the board object's state (+0x49C) after a download, a menu close or a reset.
/// </summary>
public static class QuestBoard
{
	/// <summary>The offset of the board's state word.</summary>
	public const int StateOffset = 0x49C;

	/// <summary>The global the close steps clear (<c>0xAAB3AC</c>).</summary>
	public const uint ActiveBoardGlobal = 0x00AAB3AC;

	/// <summary>
	/// 0x006BFDD4: state 2; releases and clears the handle at +0x490, releases the pending sub-object
	/// (<see cref="ResourceHolders.ReleasePendingSubobject"/>) and clears +0x42C.
	/// </summary>
	[Original(0x006BFDD4)]
	public static void Restart(byte[] instance, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, StateOffset, 2);
		uint handle = Read(instance, 0x490);
		if (handle != 0)
		{
			host.ReleaseHandle(handle);
			Write(instance, 0x490, 0);
		}
		ResourceHolders.ReleasePendingSubobject(instance, host);
		Write(instance, 0x42C, 0);
	}

	/// <summary>
	/// 0x006BF22C: in the shipped build mode (<see cref="SystemSave.BuildMode"/> zero) frees and clears the buffer at
	/// +0x460, moves to state 0xB and clears <see cref="ActiveBoardGlobal"/>.
	/// </summary>
	[Original(0x006BF22C)]
	public static void CloseToList(byte[] instance, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (SystemSave.BuildMode() != 0)
		{
			return;
		}
		FreeBuffer(instance, host);
		Write(instance, StateOffset, 0xB);
		host.StoreGlobal(ActiveBoardGlobal, 0);
	}

	/// <summary>
	/// 0x006BEF48: like <see cref="CloseToList"/> but also clears bit 1 of the word at +0x84 of the label at +0x48C and,
	/// when the label has a child at +0x60, runs 0x760ACC(child, 1); then state 0xE.
	/// </summary>
	[Original(0x006BEF48)]
	public static void CloseLabel(byte[] instance, INativeMemory memory, IResourceHolderHost host, Action<uint, int> refreshChild)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(refreshChild);
		if (SystemSave.BuildMode() != 0)
		{
			return;
		}
		FreeBuffer(instance, host);
		uint label = Read(instance, 0x48C);
		if (label != 0)
		{
			memory.WriteUInt16(label + 0x84, (ushort)(memory.ReadUInt16(label + 0x84) & 0xFFFD));
			uint child = memory.ReadUInt32(label + 0x60);
			if (child != 0)
			{
				refreshChild(child, 1);
			}
		}
		Write(instance, StateOffset, 0xE);
		host.StoreGlobal(ActiveBoardGlobal, 0);
	}

	private static void FreeBuffer(byte[] instance, IResourceHolderHost host)
	{
		uint buffer = Read(instance, 0x460);
		if (buffer != 0)
		{
			host.FreeBuffer(buffer);
			Write(instance, 0x460, 0);
		}
	}

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}
