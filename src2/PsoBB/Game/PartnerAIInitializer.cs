using System.Buffers.Binary;
using PsoBB.Game.Tasks;

namespace PsoBB.Game;

/// <summary>
/// One 0x108-byte partner slot object built by <see cref="PartnerAIInitializer"/>. The raw state
/// mirrors the original field writes; the pointer-valued dwords (<c>+0x94</c> entity, <c>+0xA8</c>
/// sub-object) are modelled as managed references and left zero in <see cref="State"/>.
/// </summary>
public sealed class PartnerAIChild
{
	/// <summary>Gets the raw child state (0x108 bytes).</summary>
	public byte[] State { get; } = new byte[0x108];

	/// <summary>Gets or sets the entity resolved by <c>0x007B4D18</c> (stored at <c>+0x94</c>).</summary>
	public object? Entity { get; set; }

	/// <summary>Gets the 172-byte sub-object allocated at <c>+0xA8</c>.</summary>
	public byte[] SubObject { get; } = new byte[172];
}

/// <summary>
/// The partner-AI controller built by <see cref="PartnerAIInitializer.Initialize"/>: two technique
/// children, the preset block copied from the <c>0xA02EA0</c> table, and the technique-kind applier
/// state at <c>+0x34</c>/<c>+0x50</c>/<c>+0x51</c>.
/// </summary>
public sealed class PartnerAIController
{
	/// <summary>Gets the raw controller state (0x140 bytes).</summary>
	public byte[] State { get; } = new byte[0x140];

	/// <summary>Gets or sets the first partner child (<c>+0x74</c>).</summary>
	public PartnerAIChild? ChildA { get; set; }

	/// <summary>Gets or sets the second partner child (<c>+0x78</c>).</summary>
	public PartnerAIChild? ChildB { get; set; }

	/// <summary>Gets or sets the list-linked task (<c>0x008193CC</c> construction argument).</summary>
	public GameTask? Task { get; set; }
}

/// <summary>
/// Constructs the partner-AI controller, its two technique children and their sub-objects, then
/// applies the technique pair for the second child's entity (<c>0x007AEA10</c>). The original
/// links the new controller into the task list at argument <c>a5</c> through the absorbed
/// <c>0x008193CC</c> constructor, modelled here by <paramref name="task"/>.
/// </summary>
public static class PartnerAIInitializer
{
	/// <summary>The controller vtable tag written at <c>+0x00</c> (<c>off_B46578</c>).</summary>
	public const uint ControllerVtable = 0x00B46578u;

	/// <summary>Base of the preset block copied from the <c>0xA02EA0</c> table (<c>+0x30</c>), ten dwords.</summary>
	public const int PresetOffset = 0x30;

	/// <summary>Byte offset of the technique preset selector (<c>+0x2C</c> word).</summary>
	public const int PresetSelectorOffset = 0x2C;

	/// <summary>
	/// The first preset entry of the <c>0xA02EA0</c> table (ten dwords at <c>0xA02EA0</c>), selected
	/// by a zero preset selector.
	/// </summary>
	public static readonly uint[] PresetEntry =
		[0x40000u, 0x40u, 0x42C80000u, 0x41200000u, 0x41500000u, 0x41F00000u, 0x41F00000u, 0x42C80000u, 0x0F0900u, 0x42480000u];

	/// <summary>
	/// Constructs the controller for the two 16-bit entity ids (<c>0x007AEA10</c>).
	/// <paramref name="findEntity"/> is the ported <c>0x007B4D18</c> lookup;
	/// <paramref name="allocateSubObject"/> the 172-byte allocation;
	/// <paramref name="subObjectLinked"/> and <paramref name="childInitialized"/> mark the original's
	/// <c>0x007B4B48</c> and <c>0x007B9A88</c> calls;
	/// <paramref name="techniqueContext"/> is the resolved partner context the original obtains from
	/// the second child's entity for the <c>0x007AE924</c> applier.
	/// </summary>
	[Original(0x007AEA10)]
	public static PartnerAIController Initialize(
		ushort idA,
		ushort idB,
		GameTask? task,
		byte[] techniqueContext,
		Func<ushort, object?> findEntity,
		Func<int, byte[]> allocateSubObject,
		Action<byte[]>? subObjectLinked = null,
		Action<byte[]>? childInitialized = null)
	{
		ArgumentNullException.ThrowIfNull(findEntity);
		ArgumentNullException.ThrowIfNull(allocateSubObject);
		ArgumentNullException.ThrowIfNull(techniqueContext);
		PartnerAIController controller = new()
		{
			Task = task,
		};
		byte[] state = controller.State;
		BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(0x00), ControllerVtable);
		for (int offset = 92; offset <= 112; offset += 2)
			BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(offset), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(0x04), 0xAACAC4);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x24), 25);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x1C), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x20), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0xC4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0xAC), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0xC8), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0xCC), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(0x2C), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0xB0), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x80), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x7C), 0);
		state[0x8C] = 0;
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0xB4), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(0x8E), 0);
		state[0x8D] = 0;
		for (int offset = 0xD0; offset <= 0xE4; offset += 4)
			BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(offset), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x88), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x58), 0);
		controller.ChildA = BuildChild(idA, techniqueContext, findEntity, allocateSubObject, subObjectLinked, childInitialized);
		controller.ChildB = BuildChild(idB, techniqueContext, findEntity, allocateSubObject, subObjectLinked, childInitialized);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x74), 0);
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x78), 0);
		int selector = BinaryPrimitives.ReadInt16LittleEndian(state.AsSpan(PresetSelectorOffset)) * 5;
		for (int i = 0; i < 10; i++)
			BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(PresetOffset + 4 * i), PresetEntry[i]);
		PartnerAIChild? childB = controller.ChildB;
		object? childBEntity = childB?.Entity;
		if (childB is not null && childBEntity is not null)
		{
			PartnerTechniqueApplier applier = new()
			{
				Flags = BinaryPrimitives.ReadInt32LittleEndian(childB.State.AsSpan(0x34)),
				LevelA = childB.State[0x50],
				LevelB = childB.State[0x51],
				Context = techniqueContext,
			};
			applier.Apply();
		}
		BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(0x84), 0);
		return controller;
	}

	private static PartnerAIChild BuildChild(
		ushort id,
		byte[] techniqueContext,
		Func<ushort, object?> findEntity,
		Func<int, byte[]> allocateSubObject,
		Action<byte[]>? subObjectLinked,
		Action<byte[]>? childInitialized)
	{
		PartnerAIChild child = new();
		byte[] state = child.State;
		child.Entity = findEntity(id);
		Span<byte> s = state.AsSpan();
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(156, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(148, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(160, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(140, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(164, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(144, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(12, 4), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(s.Slice(138, 2), id);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(24, 4), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(s.Slice(136, 2), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(132, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(36, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(0, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(4, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(16, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(48, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(28, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(40, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(52, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(60, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(64, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(76, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(88, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(72, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(100, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(112, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(260, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(84, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(192, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(96, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(108, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(120, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(172, 4), 0);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(176, 4), 0);
		BinaryPrimitives.WriteSingleLittleEndian(s.Slice(180, 4), 5f);
		BinaryPrimitives.WriteSingleLittleEndian(s.Slice(184, 4), 19f);
		BinaryPrimitives.WriteSingleLittleEndian(s.Slice(188, 4), 5f);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(196, 4), 4355);
		byte[] subObject = allocateSubObject(172);
		if (subObject.Length != 0)
			subObjectLinked?.Invoke(subObject);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(168, 4), 0);
		if (subObject.Length != 0)
			childInitialized?.Invoke(state);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(124, 4), 0xFFFF);
		BinaryPrimitives.WriteInt32LittleEndian(s.Slice(128, 4), 0xFFFF);
		return child;
	}
}
