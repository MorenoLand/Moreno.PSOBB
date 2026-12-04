using System.Buffers.Binary;
using PsoBB.Mathematics;
using PsoBB.Player;

namespace PsoBB.Enemy;

/// <summary>
/// Represents a field enemy unit with initialized combat stats and multi-part boss/formation chain links.
/// </summary>
public sealed class EnemyUnit
{
	private const uint InactiveMask = 0x800u;
	private const uint NoTpFlag = 4u;

	/// <summary>
	/// Initializes a new enemy unit wrapped in its <see cref="FieldEntityEntry"/>.
	/// </summary>
	/// <param name="entityId">The 16-bit entity identifier (typically in <c>0x1000..0x3FFF</c>).</param>
	public EnemyUnit(ushort entityId)
	{
		Entry = new FieldEntityEntry(entityId, this);
	}

	/// <summary>Gets the backing <see cref="FieldEntityEntry"/> for <see cref="FieldEntityRegistry"/>.</summary>
	public FieldEntityEntry Entry { get; }

	/// <summary>Gets or sets the 16-bit entity identifier (<c>+0x1C</c>).</summary>
	public ushort EntityId
	{
		get => Entry.EntityId;
		set => Entry.EntityId = value;
	}

	/// <summary>Gets or sets the enemy subtype/kind identifier (<c>+0x28</c>).</summary>
	public ushort SubtypeId { get; set; }

	/// <summary>Gets or sets the entity state bitmask (<c>+0x30</c>).</summary>
	public uint StateFlags { get; set; }

	/// <summary>Gets or sets the primary stat difficulty multiplier (<c>+0x278</c>).</summary>
	public float PrimaryStatScale { get; set; }

	/// <summary>Gets or sets the secondary stat difficulty multiplier (<c>+0x284</c>).</summary>
	public float SecondaryStatScale { get; set; }

	/// <summary>Gets or sets the base enemy template record (<c>+0x2B4</c>).</summary>
	public byte[]? BaseTemplate { get; set; }

	/// <summary>Gets or sets the area modifier record (<c>+0x31C</c>).</summary>
	public byte[]? AreaModifiers { get; set; }

	/// <summary>Gets or sets the elemental/resistance record (<c>+0x320</c>).</summary>
	public byte[]? ElementTable { get; set; }

	/// <summary>Gets or sets current HP (<c>+0x2BC</c>).</summary>
	public short CurrentHp { get; set; }

	/// <summary>Gets or sets current TP (<c>+0x2BE</c>).</summary>
	public short CurrentTp { get; set; }

	/// <summary>Gets or sets base ATP (<c>+0x2C4</c>).</summary>
	public short BaseAtp { get; set; }

	/// <summary>Gets or sets base DFP (<c>+0x2C6</c>).</summary>
	public short BaseDfp { get; set; }

	/// <summary>Gets or sets base MST (<c>+0x2C8</c>).</summary>
	public short BaseMst { get; set; }

	/// <summary>Gets or sets base EVP (<c>+0x2CA</c>).</summary>
	public short BaseEvp { get; set; }

	/// <summary>Gets or sets scaled effective ATP (<c>+0x2CC</c>).</summary>
	public short EffectiveAtp { get; set; }

	/// <summary>Gets or sets scaled effective DFP (<c>+0x2CE</c>).</summary>
	public short EffectiveDfp { get; set; }

	/// <summary>Gets or sets effective MST (<c>+0x2D0</c>).</summary>
	public short EffectiveMst { get; set; }

	/// <summary>Gets or sets scaled effective EVP (<c>+0x2D2</c>).</summary>
	public short EffectiveEvp { get; set; }

	/// <summary>Gets or sets ATA (<c>+0x2D4</c>).</summary>
	public ushort Ata { get; set; }

	/// <summary>Gets or sets LCK (<c>+0x2D6</c>).</summary>
	public ushort Lck { get; set; }

	/// <summary>Gets or sets combat initialization flags (<c>+0x2E8</c>, bit <c>4</c> suppresses TP).</summary>
	public uint InitFlags { get; set; }

	/// <summary>Gets or sets fire resistance (<c>+0x2F6</c>).</summary>
	public ushort ResistFire { get; set; }

	/// <summary>Gets or sets ice resistance (<c>+0x2F8</c>).</summary>
	public ushort ResistIce { get; set; }

	/// <summary>Gets or sets thunder resistance (<c>+0x2FA</c>).</summary>
	public ushort ResistThunder { get; set; }

	/// <summary>Gets or sets light resistance (<c>+0x2FC</c>).</summary>
	public ushort ResistLight { get; set; }

	/// <summary>Gets or sets dark resistance (<c>+0x2FE</c>).</summary>
	public ushort ResistDark { get; set; }

	/// <summary>Gets or sets maximum HP (<c>+0x334</c>).</summary>
	public short MaxHp { get; set; }

	/// <summary>Gets or sets maximum TP (<c>+0x336</c>).</summary>
	public short MaxTp { get; set; }

	/// <summary>Gets or sets chain hierarchy role (<c>+0x33C</c>: <c>0</c>, <c>1</c>, or <c>2</c>).</summary>
	public int ChainRole { get; set; }

	/// <summary>Gets or sets initial unbuffered max HP (<c>+0x346</c>).</summary>
	public short OriginalMaxHp { get; set; }

	/// <summary>Gets or sets the parent link in a multi-part chain (<c>+0x348</c>).</summary>
	public EnemyUnit? ChainParent { get; set; }

	/// <summary>Gets or sets the previous sibling link in a multi-part chain (<c>+0x34C</c>).</summary>
	public EnemyUnit? ChainPrevious { get; set; }

	/// <summary>Gets or sets the next sibling link in a multi-part chain (<c>+0x350</c>).</summary>
	public EnemyUnit? ChainNext { get; set; }

	/// <summary>Gets or sets the first child link in a multi-part chain (<c>+0x354</c>).</summary>
	public EnemyUnit? ChainChild { get; set; }

	/// <summary>Gets or sets the shared multi-part chain group identifier (<c>+0x374</c>).</summary>
	public int ChainGroupId { get; set; }

	/// <summary>
	/// Initializes HP, TP, core stats, and elemental resistances from the supplied or previously assigned tables.
	/// </summary>
	/// <param name="baseTemplate">Optional base stat record (<c>+0x2B4</c>, at least 28 bytes).</param>
	/// <param name="areaModifiers">Optional area modifier record (<c>+0x31C</c>, at least 6 bytes).</param>
	/// <param name="elementTable">Optional elemental resistance record (<c>+0x320</c>, at least 32 bytes).</param>
	/// <returns><see langword="true"/> when all three tables are available; otherwise <see langword="false"/>.</returns>
	[Original(0x007868F8)]
	public bool InitializeStats(byte[]? baseTemplate = null, byte[]? areaModifiers = null, byte[]? elementTable = null)
	{
		if (baseTemplate is not null)
		{
			BaseTemplate = baseTemplate;
			ReadOnlySpan<byte> tpl = baseTemplate;
			int hpBonus = BinaryPrimitives.ReadInt32LittleEndian(tpl.Slice(24, 4));
			short hp = unchecked((short)(BinaryPrimitives.ReadUInt16LittleEndian(tpl.Slice(6, 2)) + hpBonus));
			CurrentHp = hp;
			MaxHp = hp;
			OriginalMaxHp = hp;

			short tp = (InitFlags & NoTpFlag) != 0
				? (short)0
				: unchecked((short)(BinaryPrimitives.ReadUInt16LittleEndian(tpl.Slice(2, 2)) + hpBonus));
			CurrentTp = tp;
			MaxTp = tp;
		}
		else if (BaseTemplate is not null)
		{
			baseTemplate = BaseTemplate;
		}
		else
		{
			return false;
		}

		if (areaModifiers is not null)
			AreaModifiers = areaModifiers;
		else if (AreaModifiers is not null)
			areaModifiers = AreaModifiers;
		else
			return false;

		if (elementTable is not null)
			ElementTable = elementTable;
		else if (ElementTable is not null)
			elementTable = ElementTable;
		else
			return false;

		ReadOnlySpan<byte> b = baseTemplate;
		ReadOnlySpan<byte> m = areaModifiers;
		ReadOnlySpan<byte> e = elementTable;

		short baseAtp = BinaryPrimitives.ReadInt16LittleEndian(b.Slice(0, 2));
		BaseAtp = baseAtp;
		EffectiveAtp = unchecked((short)(baseAtp + FloatingPointMath.TruncateToInt32((double)baseAtp * PrimaryStatScale)));

		short baseDfp = unchecked((short)(BinaryPrimitives.ReadUInt16LittleEndian(m.Slice(2, 2)) - BinaryPrimitives.ReadUInt16LittleEndian(m.Slice(0, 2))));
		BaseDfp = baseDfp;
		EffectiveDfp = unchecked((short)(baseDfp + FloatingPointMath.TruncateToInt32((double)baseDfp * PrimaryStatScale)));

		short baseMst = unchecked((short)(BinaryPrimitives.ReadUInt16LittleEndian(e.Slice(0, 2)) + BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(4, 2))));
		BaseMst = baseMst;
		EffectiveMst = baseMst;

		short baseEvp = unchecked((short)(BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(8, 2)) + BinaryPrimitives.ReadInt32LittleEndian(e.Slice(28, 4))));
		BaseEvp = baseEvp;
		EffectiveEvp = unchecked((short)(baseEvp + FloatingPointMath.TruncateToInt32((double)baseEvp * SecondaryStatScale)));

		Ata = unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(m.Slice(4, 2)) + BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(10, 2))));
		Lck = BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(12, 2));

		ResistFire = BinaryPrimitives.ReadUInt16LittleEndian(e.Slice(2, 2));
		ResistIce = BinaryPrimitives.ReadUInt16LittleEndian(e.Slice(6, 2));
		ResistThunder = BinaryPrimitives.ReadUInt16LittleEndian(e.Slice(4, 2));
		ResistLight = BinaryPrimitives.ReadUInt16LittleEndian(e.Slice(10, 2));
		ResistDark = BinaryPrimitives.ReadUInt16LittleEndian(e.Slice(8, 2));
		return true;
	}

	/// <summary>
	/// Links this unattached enemy unit into matching group members in <see cref="FieldEntityRegistry"/> by <see cref="ChainRole"/>.
	/// </summary>
	[Original(0x00786C54)]
	public void LinkChain()
	{
		if (ChainGroupId <= 0 || ChainParent is not null || ChainPrevious is not null)
			return;

		EnemyUnit? parentLink = null;
		EnemyUnit? prevLink = null;
		int start = FieldEntityRegistry.NpcCount;
		int end = start + FieldEntityRegistry.EnemyCount;

		for (int i = start; i < end; i++)
		{
			if (FieldEntityRegistry.Entities[i]?.Target is not EnemyUnit candidate
				|| ReferenceEquals(candidate, this)
				|| candidate.EntityId < 0x1000
				|| candidate.EntityId >= 0x4000
				|| (candidate.StateFlags & InactiveMask) != 0
				|| candidate.ChainGroupId != ChainGroupId
				|| candidate.SubtypeId != SubtypeId)
			{
				continue;
			}

			switch (ChainRole)
			{
				case 2:
					if (candidate.ChainRole == 2 && ChainNext is null && prevLink is null)
						prevLink = WalkChainTail(candidate);
					break;

				case 1:
					if (candidate.ChainRole == 2)
					{
						if (parentLink is null)
						{
							if (candidate.ChainChild is null)
								parentLink = candidate;
							else if (ChainNext is null && prevLink is null)
								prevLink = WalkChainTail(candidate.ChainChild);
						}
					}
					else if (candidate.ChainRole == 1 && ChainNext is null && prevLink is null)
					{
						prevLink = WalkChainTail(candidate);
					}
					break;

				case 0:
					if (candidate.ChainRole == 2)
					{
						if (parentLink is null)
						{
							EnemyUnit? mid = candidate.ChainChild;
							if (mid is null)
								parentLink = candidate;
							else if (mid.ChainChild is null)
								parentLink = mid;
							else if (ChainNext is null && prevLink is null)
								prevLink = WalkChainTail(mid.ChainChild);
						}
					}
					else if (candidate.ChainRole == 1)
					{
						if (candidate.ChainChild is null)
							parentLink = candidate;
						else if (ChainNext is null && prevLink is null)
							prevLink = WalkChainTail(candidate.ChainChild);
					}
					else if (ChainNext is null && prevLink is null)
					{
						prevLink = WalkChainTail(candidate);
					}
					break;
			}
		}

		if (parentLink is not null)
		{
			ChainParent = parentLink;
			parentLink.ChainChild = this;
		}
		else if (prevLink is not null)
		{
			ChainPrevious = prevLink;
			prevLink.ChainNext = this;
		}
	}

	/// <summary>
	/// Detaches this unit from its multi-part chain hierarchy, re-splicing child and sibling pointers, and clears all four links.
	/// </summary>
	[Original(0x00786F64)]
	public void UnlinkChain()
	{
		if (ChainParent is not null)
		{
			if (ChainNext is not null)
			{
				if (ChainChild is not null)
					AttachOrAppendChild(ChainNext, ChainChild);
				ChainParent.ChainChild = ChainNext;
				ChainNext.ChainParent = ChainParent;
				ChainNext.ChainPrevious = null;
			}
			else
			{
				ChainParent.ChainChild = ChainChild;
				if (ChainChild is not null)
					ChainChild.ChainParent = ChainParent;
			}
		}
		else if (ChainPrevious is not null)
		{
			if (ChainNext is not null)
			{
				if (ChainChild is not null)
					AttachOrAppendChild(ChainNext, ChainChild);
				ChainPrevious.ChainNext = ChainNext;
				ChainNext.ChainPrevious = ChainPrevious;
			}
			else
			{
				if (ChainChild is not null)
					AttachOrAppendChild(ChainPrevious, ChainChild);
				ChainPrevious.ChainNext = null;
			}
		}
		else if (ChainNext is not null)
		{
			if (ChainChild is not null)
				AttachOrAppendChild(ChainNext, ChainChild);
			ChainNext.ChainPrevious = null;
		}
		else if (ChainChild is not null)
		{
			ChainChild.ChainParent = null;
		}

		ChainParent = null;
		ChainPrevious = null;
		ChainNext = null;
		ChainChild = null;
	}

	/// <summary>
	/// Walks backward through <see cref="ChainPrevious"/> to the head of this sibling chain and returns whether it has a <see cref="ChainParent"/>.
	/// </summary>
	/// <returns><see langword="true"/> when the sibling head is parented; otherwise <see langword="false"/>.</returns>
	[Original(0x00786BF0)]
	public bool HasChainRootParent()
	{
		EnemyUnit current = this;
		while (current.ChainPrevious is not null)
			current = current.ChainPrevious;
		return current.ChainParent is not null;
	}

	/// <summary>
	/// Counts the immediate child node plus all following <see cref="ChainNext"/> sibling nodes under <see cref="ChainChild"/>.
	/// </summary>
	/// <returns>The number of direct children in the child list.</returns>
	[Original(0x00786C24)]
	public int CountChainChildren()
	{
		EnemyUnit? child = ChainChild;
		if (child is null)
			return 0;

		int count = 0;
		for (EnemyUnit? next = child.ChainNext; next is not null; next = next.ChainNext)
			count++;
		return count + 1;
	}

	private static EnemyUnit WalkChainTail(EnemyUnit node)
	{
		while (node.ChainNext is not null)
			node = node.ChainNext;
		return node;
	}

	private static void AttachOrAppendChild(EnemyUnit target, EnemyUnit child)
	{
		if (target.ChainChild is null)
		{
			target.ChainChild = child;
			child.ChainParent = target;
			return;
		}

		EnemyUnit tail = WalkChainTail(target.ChainChild);
		tail.ChainNext = child;
		child.ChainParent = null;
		child.ChainPrevious = tail;
	}
}
