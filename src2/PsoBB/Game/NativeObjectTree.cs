using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// Queries over the native task tree: a node keeps its kind at +4, its flag word at +8, its next sibling at +0x10 and
/// its first child at +0x18.
/// </summary>
public static class NativeObjectTree
{
	/// <summary>The offset of a node's kind.</summary>
	public const int KindOffset = 4;

	/// <summary>The offset of a node's flag word.</summary>
	public const int FlagsOffset = 8;

	/// <summary>The offset of a node's next sibling.</summary>
	public const int NextSiblingOffset = 0x10;

	/// <summary>The offset of a node's first child.</summary>
	public const int FirstChildOffset = 0x18;

	/// <summary>The 0x006BCA2C test: whether the kind of <paramref name="node"/> equals <paramref name="kind"/>.</summary>
	[Original(0x006BCA2C)]
	public static bool IsKind(uint node, int kind, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return (int)memory.ReadUInt32(node + KindOffset) == kind;
	}

	/// <summary>
	/// The 0x006BC9DC sweep: every child of <paramref name="parent"/> whose kind is <paramref name="kind"/> (the value at
	/// <c>0x9CEA28</c>) gets bit 0 of its flag word; any other child is swept in turn. The walk takes each sibling
	/// before visiting a child and stops when the parent's first child becomes zero.
	/// </summary>
	[Original(0x006BC9DC)]
	public static void MarkChildrenOfKind(uint parent, int kind, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint next = memory.ReadUInt32(parent + FirstChildOffset);
		while (next != 0)
		{
			uint child = next;
			next = memory.ReadUInt32(child + NextSiblingOffset);
			if (IsKind(child, kind, memory))
			{
				memory.WriteUInt16(child + FlagsOffset, (ushort)(memory.ReadUInt16(child + FlagsOffset) | 1));
			}
			else
			{
				MarkChildrenOfKind(child, kind, memory);
			}
			if (memory.ReadUInt32(parent + FirstChildOffset) == 0)
			{
				break;
			}
		}
	}

	/// <summary>The 0x006BC9D8 entry that takes the parent from the stack and falls into <see cref="MarkChildrenOfKind"/>.</summary>
	[Original(0x006BC9D8)]
	public static void MarkChildrenOfKindFromStack(uint parent, int kind, INativeMemory memory) => MarkChildrenOfKind(parent, kind, memory);
}
