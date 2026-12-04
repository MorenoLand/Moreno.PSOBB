using System.Buffers.Binary;
using PsoBB.Mathematics;
using PsoBB.Rendering;

namespace PsoBB.Game;

/// <summary>
/// The slot-request builders (<c>0x007B3714</c>, <c>0x007B3D2C</c>): the absorbed
/// <c>0x68D5A8</c> slot lookup is modelled by delegates and the absorbed
/// <c>0x8003E0</c>/<c>0x69B184</c> sinks by callbacks.
/// </summary>
public static class SlotRequests
{
	/// <summary>Radians-per-turn constant at <c>0x97DF08</c> used by the facing angle (<c>6.283184051513672</c>).</summary>
	public const double TwoPiApprox = 6.283184051513672;

	/// <summary>Angle-units-per-turn constant at <c>0x97DF10</c> (<c>65536</c>).</summary>
	public const double AngleUnitsPerTurn = 65536.0;

	/// <summary>
	/// Builds the kind <c>0x69</c>/3 slot record — id at +4, resolved slot at +6, zero at +8,
	/// param at +10 — and returns the sink's result (<c>0x007B3714</c>): a nonzero
	/// <paramref name="busyFlag"/> picks slot 1, otherwise the first of slots 0-3 whose
	/// <paramref name="slotState"/> returns zero wins (slot 1 when all are busy).
	/// </summary>
	[Original(0x007B3714)]
	public static int SubmitSlotRequest(ushort id, ushort param, int busyFlag, Func<ushort, int> slotState, Func<byte[], int> submit)
	{
		ArgumentNullException.ThrowIfNull(slotState);
		ArgumentNullException.ThrowIfNull(submit);
		ushort slot;
		if (busyFlag != 0)
		{
			slot = 1;
		}
		else
		{
			slot = 0xFFFF;
			for (ushort index = 0; index < 4; index++)
			{
				if (slotState(index) == 0)
				{
					slot = index;
					break;
				}
			}
			if (slot == 0xFFFF)
				slot = 1;
		}
		byte[] record = new byte[12];
		record[0] = 0x69;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), id);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6), slot);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), param);
		return submit(record);
	}

	/// <summary>
	/// Builds the kind <c>0x69</c>/3 release record — id at +4, param at +6, 3 at +8, arg at +10 —
	/// releases the first busy slot (<c>0x007B3790</c>) through <paramref name="releaseSlot"/> and
	/// returns the sink's result.
	/// </summary>
	[Original(0x007B3790)]
	public static int SubmitSlotReleaseRequest(ushort id, ushort param, ushort arg, Func<ushort, byte[]?> findSlot, Action<byte[]> releaseSlot, Func<byte[], int> submit)
	{
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(releaseSlot);
		ArgumentNullException.ThrowIfNull(submit);
		for (ushort slot = 0; slot < 4; slot++)
		{
			byte[]? state = findSlot(slot);
			if (state is not null)
			{
				releaseSlot(state);
				break;
			}
		}
		byte[] record = new byte[12];
		record[0] = 0x69;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), id);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6), param);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), 3);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), arg);
		return submit(record);
	}

	/// <summary>
	/// Builds the kind <c>0x69</c>/3 use record — id at +4, slot at +6, 0 at +8, param at +10 —
	/// resolving the slot like <see cref="SubmitSlotRequest"/> (<c>0x007B37F0</c>), then calls
	/// <paramref name="prepareSlot"/> with the slot and <paramref name="extra"/> dwords, submits the
	/// record and returns <paramref name="notifySlot"/>'s result.
	/// </summary>
	[Original(0x007B37F0)]
	public static int SubmitSlotUseRequest(ushort id, ushort param, int[] extra, int arg, int busyFlag, Func<ushort, byte[]?> findSlot, Action<int, int, int[]> prepareSlot, Func<byte[], int> submit, Func<int, int[], int, int> notifySlot)
	{
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(prepareSlot);
		ArgumentNullException.ThrowIfNull(submit);
		ArgumentNullException.ThrowIfNull(notifySlot);
		ArgumentNullException.ThrowIfNull(extra);
		ushort slot;
		if (busyFlag != 0)
		{
			slot = 1;
		}
		else
		{
			slot = 0xFFFF;
			for (ushort index = 0; index < 4; index++)
			{
				if (findSlot(index) is null)
				{
					slot = index;
					break;
				}
			}
			if (slot == 0xFFFF)
				slot = 1;
		}
		prepareSlot(slot, arg, extra);
		byte[] record = new byte[12];
		record[0] = 0x69;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), id);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6), slot);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), param);
		submit(record);
		return notifySlot(slot, extra, arg);
	}

	/// <summary>
	/// Releases the first busy slot, builds the kind <c>0x69</c>/3 prepared record — id at +4,
	/// param at +6, 3 at +8, arg at +10 — calls <paramref name="prepareSlot"/> and returns the
	/// sink's result (<c>0x007B38FC</c>).
	/// </summary>
	[Original(0x007B38FC)]
	public static int SubmitPreparedSlotRequest(ushort id, ushort param, ushort arg, int[] extra, int notifyArg, Func<ushort, byte[]?> findSlot, Action<byte[]> releaseSlot, Action<int, int, int[]> prepareSlot, Func<byte[], int> submit)
	{
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(releaseSlot);
		ArgumentNullException.ThrowIfNull(prepareSlot);
		ArgumentNullException.ThrowIfNull(submit);
		ArgumentNullException.ThrowIfNull(extra);
		for (ushort slot = 0; slot < 4; slot++)
		{
			byte[]? state = findSlot(slot);
			if (state is not null)
			{
				releaseSlot(state);
				break;
			}
		}
		prepareSlot(param, notifyArg, extra);
		byte[] record = new byte[12];
		record[0] = 0x69;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), id);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6), param);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), 3);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), arg);
		return submit(record);
	}

	/// <summary>
	/// Resolves the slot for <paramref name="id"/>, runs <paramref name="resetSlot"/> and
	/// <paramref name="closeSlot"/> on it when present (<c>0x007B3984</c>), then clears the
	/// selection window (<paramref name="window"/> word 0 = 0xFFFF, dword 4 = 0) and the mode flag
	/// (<paramref name="flag"/> = 0xFFFF).
	/// </summary>
	[Original(0x007B3984)]
	public static void CloseSlotSelection(ushort id, byte[] window, byte[] flag, Func<ushort, byte[]?> findSlot, Action<byte[]> resetSlot, Action<byte[]> closeSlot)
	{
		ArgumentNullException.ThrowIfNull(window);
		ArgumentNullException.ThrowIfNull(flag);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(resetSlot);
		ArgumentNullException.ThrowIfNull(closeSlot);
		byte[]? slot = findSlot(id);
		if (slot is not null)
		{
			resetSlot(slot);
			closeSlot(slot);
		}
		BinaryPrimitives.WriteUInt16LittleEndian(window.AsSpan(0), 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(window.AsSpan(4), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(flag.AsSpan(0), 0xFFFF);
	}

	/// <summary>
	/// Runs <paramref name="closeSlot"/> on every slot whose context mode at <c>+0x32C</c> is 3
	/// (<c>0x007B39C8</c>), then clears <paramref name="window"/> and <paramref name="flag"/> the
	/// same way as <see cref="CloseSlotSelection"/>.
	/// </summary>
	[Original(0x007B39C8)]
	public static void CloseModeSlots(byte[] window, byte[] flag, Func<ushort, byte[]?> findSlot, Action<byte[]> closeSlot)
	{
		ArgumentNullException.ThrowIfNull(window);
		ArgumentNullException.ThrowIfNull(flag);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(closeSlot);
		for (ushort slot = 0; slot < 4; slot++)
		{
			byte[]? state = findSlot(slot);
			if (state is not null && BinaryPrimitives.ReadInt16LittleEndian(state.AsSpan(0x32C)) == 3)
				closeSlot(state);
		}
		BinaryPrimitives.WriteUInt16LittleEndian(window.AsSpan(0), 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(window.AsSpan(4), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(flag.AsSpan(0), 0xFFFF);
	}

	/// <summary>
	/// Sets bit 2 of the context word at <c>+8</c>, submits the release request as
	/// <see cref="SubmitSlotReleaseRequest"/> with param 1 (<c>0x006B2768</c>) and clears bit 2
	/// again; a null context skips only the flag toggles. Returns the cleared flags word when a
	/// context is present, otherwise the sink's result.
	/// </summary>
	[Original(0x006B2768)]
	public static int SubmitSlotReleaseFromGlobals(ushort id, ushort arg, byte[]? context, Func<ushort, byte[]?> findSlot, Action<byte[]> releaseSlot, Func<byte[], int> submit)
	{
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(releaseSlot);
		ArgumentNullException.ThrowIfNull(submit);
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags | 0x0004));
		}
		int result = SubmitSlotReleaseRequest(id, 1, arg, findSlot, releaseSlot, submit);
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags & 0xFFFB));
			return BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
		}
		return result;
	}

	/// <summary>Angle-units-per-degree scale at <c>0x969978</c> (<c>65536</c>).</summary>
	public const float TableAngleScale = 65536f;

	/// <summary>Degrees-per-turn divisor at <c>0x969974</c> (<c>360</c>).</summary>
	public const float TableAngleDegrees = 360f;

	/// <summary>
	/// Loads six dwords from <paramref name="table"/> at <paramref name="index"/> — three become the
	/// float block, one the truncated angle, one the id and one the param — toggles context bit 2
	/// around <see cref="SubmitSlotUseRequest"/> (<c>0x006B2B90</c>). Returns the cleared flags word
	/// when a context is present, otherwise the notify result.
	/// </summary>
	[Original(0x006B2B90)]
	public static int SubmitSlotUseFromTable(byte index, int[] table, byte[]? context, int busyFlag, Func<ushort, byte[]?> findSlot, Action<int, int, int[]> prepareSlot, Func<byte[], int> submit, Func<int, int[], int, int> notifySlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(prepareSlot);
		ArgumentNullException.ThrowIfNull(submit);
		ArgumentNullException.ThrowIfNull(notifySlot);
		int baseIndex = index;
		int[] extra =
		[
			BitConverter.SingleToInt32Bits((float)table[baseIndex]),
			BitConverter.SingleToInt32Bits((float)table[baseIndex + 1]),
			BitConverter.SingleToInt32Bits((float)table[baseIndex + 2]),
		];
		int angle = (int)((double)(float)table[baseIndex + 3] * TableAngleScale / TableAngleDegrees);
		ushort id = (ushort)table[baseIndex + 4];
		ushort param = (ushort)table[baseIndex + 5];
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags | 0x0004));
		}
		int result = SubmitSlotUseRequest(id, param, extra, angle, busyFlag, findSlot, prepareSlot, submit, notifySlot);
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags & 0xFFFB));
			return BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
		}
		return result;
	}

	/// <summary>
	/// Loads seven dwords from <paramref name="table"/> at <paramref name="index"/> — three become
	/// the float block, one the truncated angle (the notify arg), one the id, one the param (low16)
	/// and one the arg — toggles context bit 2 around <see cref="SubmitPreparedSlotRequest"/>
	/// (<c>0x006B27B4</c>). Returns the cleared flags word when a context is present, otherwise the
	/// sink's result.
	/// </summary>
	[Original(0x006B27B4)]
	public static int SubmitPreparedSlotRequestFromTable(byte index, int[] table, byte[]? context, Func<ushort, byte[]?> findSlot, Action<byte[]> releaseSlot, Action<int, int, int[]> prepareSlot, Func<byte[], int> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(releaseSlot);
		ArgumentNullException.ThrowIfNull(prepareSlot);
		ArgumentNullException.ThrowIfNull(submit);
		int baseIndex = index;
		int[] extra =
		[
			BitConverter.SingleToInt32Bits((float)table[baseIndex]),
			BitConverter.SingleToInt32Bits((float)table[baseIndex + 1]),
			BitConverter.SingleToInt32Bits((float)table[baseIndex + 2]),
		];
		int angle = (int)((double)(float)table[baseIndex + 3] * TableAngleScale / TableAngleDegrees);
		ushort id = (ushort)table[baseIndex + 4];
		int arg = table[baseIndex + 5];
		ushort param = (ushort)table[baseIndex + 6];
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags | 0x0004));
		}
		int result = SubmitPreparedSlotRequest(id, param, (ushort)arg, extra, angle, findSlot, releaseSlot, prepareSlot, submit);
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags & 0xFFFB));
			return BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
		}
		return result;
	}

	/// <summary>
	/// Builds the kind <c>0x69</c>/3 direct record — id at +4, param at +6, 0 at +8, arg at +10 —
	/// calls <paramref name="prepareSlot"/> and submits it (<c>0x007B3894</c>), then returns
	/// <paramref name="notifySlot"/>'s result.
	/// </summary>
	[Original(0x007B3894)]
	public static int SubmitDirectSlotRequest(ushort id, ushort param, ushort arg, int[] block, int arg5, Action<int, int, int[]> prepareSlot, Func<byte[], int> submit, Func<int, int[], int, int> notifySlot)
	{
		ArgumentNullException.ThrowIfNull(block);
		ArgumentNullException.ThrowIfNull(prepareSlot);
		ArgumentNullException.ThrowIfNull(submit);
		ArgumentNullException.ThrowIfNull(notifySlot);
		prepareSlot(param, arg5, block);
		byte[] record = new byte[12];
		record[0] = 0x69;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), id);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6), param);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), arg);
		submit(record);
		return notifySlot(param, block, arg5);
	}

	/// <summary>
	/// Loads seven dwords from <paramref name="table"/> at <paramref name="index"/> — three become
	/// the float block, one the truncated angle (the notify arg), one the id, one the param (low16)
	/// and one the arg — toggles context bit 2 around <see cref="SubmitDirectSlotRequest"/>
	/// (<c>0x006B2C38</c>). Returns the cleared flags word when a context is present, otherwise the
	/// notify result.
	/// </summary>
	[Original(0x006B2C38)]
	public static int SubmitDirectSlotRequestFromTable(byte index, int[] table, byte[]? context, Func<ushort, byte[]?> findSlot, Action<int, int, int[]> prepareSlot, Func<byte[], int> submit, Func<int, int[], int, int> notifySlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(prepareSlot);
		ArgumentNullException.ThrowIfNull(submit);
		ArgumentNullException.ThrowIfNull(notifySlot);
		int baseIndex = index;
		int[] extra =
		[
			BitConverter.SingleToInt32Bits((float)table[baseIndex]),
			BitConverter.SingleToInt32Bits((float)table[baseIndex + 1]),
			BitConverter.SingleToInt32Bits((float)table[baseIndex + 2]),
		];
		int angle = (int)((double)(float)table[baseIndex + 3] * TableAngleScale / TableAngleDegrees);
		ushort id = (ushort)table[baseIndex + 4];
		ushort param = (ushort)table[baseIndex + 5];
		int arg = table[baseIndex + 6];
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags | 0x0004));
		}
		int result = SubmitDirectSlotRequest(id, param, (ushort)arg, extra, angle, prepareSlot, submit, notifySlot);
		if (context is not null)
		{
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(context.AsSpan(8), (ushort)(flags & 0xFFFB));
			return BinaryPrimitives.ReadUInt16LittleEndian(context.AsSpan(8));
		}
		return result;
	}

	/// <summary>
	/// Loads a float pair and a selector word from <paramref name="table"/> at
	/// <paramref name="index"/> (dword stride: +0, +8, +0xC), resolves the selector through
	/// <paramref name="findSlot"/> and builds the kind <c>0x40</c>/4 record with a flags dword from
	/// the slot's <c>+0x30</c> bit <c>0x100000</c> (<c>0x006B2DB8</c>); returns the sink's result,
	/// or 0 when the slot is absent.
	/// </summary>
	[Original(0x006B2DB8)]
	public static int SubmitSlotStateFromTable(byte index, int[] table, Func<ushort, byte[]?> findSlot, Func<byte[], int> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(submit);
		int baseIndex = index;
		ushort selector = (ushort)table[baseIndex + 3];
		byte[]? slot = findSlot(selector);
		if (slot is null)
			return 0;
		byte[] record = new byte[16];
		record[0] = 0x40;
		record[1] = 4;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), selector);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(4), table[baseIndex]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(8), table[baseIndex + 2]);
		int flags = BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x30));
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(12), (flags & 0x100000) != 0 ? 8 : 0);
		return submit(record);
	}

	/// <summary>
	/// Copies three raw table dwords at <paramref name="index"/>, truncates the angle float and
	/// calls <paramref name="createObject"/> with (block, arg, 0, truncated) (<c>0x006B2E34</c>);
	/// when the created object is non-null it is destroyed through <paramref name="destroyObject"/>
	/// with the 0x40 size tag.
	/// </summary>
	[Original(0x006B2E34)]
	public static void DestroySlotObjectFromGlobals(int index, int[] table, float angle, int arg, Func<int[], int, int, int, object?> createObject, Action<object, int> destroyObject)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(createObject);
		ArgumentNullException.ThrowIfNull(destroyObject);
		int[] block =
		[
			table[index],
			table[index + 1],
			table[index + 2],
		];
		int truncated = (int)angle;
		object? created = createObject(block, arg, 0, truncated);
		if (created is not null)
			destroyObject(created, 0x40);
	}

	/// <summary>
	/// Loads three table dwords at <paramref name="index"/> as a float block, a sign-extended word
	/// (movsx) at +0xC as the second create arg and dword +0x10 as the fourth, and calls
	/// <paramref name="createObject"/> with (block, movsxArg, 0, arg4) (<c>0x006B2EA8</c>); returns
	/// the created object (null when the create fails).
	/// </summary>
	[Original(0x006B2EA8)]
	public static object? CreateSlotObjectFromTable(byte index, int[] table, Func<int[], int, int, int, object?> createObject)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(createObject);
		int[] block =
		[
			BitConverter.SingleToInt32Bits((float)table[index]),
			BitConverter.SingleToInt32Bits((float)table[index + 1]),
			BitConverter.SingleToInt32Bits((float)table[index + 2]),
		];
		int movsxArg = (short)table[index + 3];
		int arg4 = table[index + 4];
		return createObject(block, movsxArg, 0, arg4);
	}

	/// <summary>
	/// Same create as <see cref="CreateSlotObjectFromTable"/> (<c>0x006B2EE8</c>) and destroys the
	/// created object through <paramref name="destroyObject"/> with the 0x40 size tag when non-null.
	/// </summary>
	[Original(0x006B2EE8)]
	public static void CreateAndDestroySlotObjectFromTable(byte index, int[] table, Func<int[], int, int, int, object?> createObject, Action<object, int> destroyObject)
	{
		object? created = CreateSlotObjectFromTable(index, table, createObject);
		if (created is not null)
			destroyObject(created, 0x40);
	}

	/// <summary>
	/// Loads a movsx word (id), a dword (arg), an entity word and a float addend from
	/// <paramref name="table"/> at <paramref name="index"/>; resolves the entity via
	/// <paramref name="findEntity"/>, builds the block from entity +0x38/+0x3C/+0x40 (adding the
	/// float addend to the +0x3C value in float domain) and creates the object through
	/// <paramref name="createObject"/> (<c>0x006B2F38</c>); null when the entity is absent.
	/// </summary>
	[Original(0x006B2F38)]
	public static object? CreateSlotObjectFromEntityTable(byte index, int[] table, Func<ushort, byte[]?> findEntity, Func<int[], int, int, int, object?> createObject)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findEntity);
		ArgumentNullException.ThrowIfNull(createObject);
		short movsxWord = (short)table[index];
		int arg4 = table[index + 1];
		ushort entityId = (ushort)table[index + 2];
		float addend = table[index + 3];
		byte[]? entity = findEntity(entityId);
		if (entity is null)
			return null;
		int[] block =
		[
			BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x38)),
			BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x3C)),
			BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x40)),
		];
		block[1] = BitConverter.SingleToInt32Bits(BitConverter.Int32BitsToSingle(block[1]) + addend);
		return createObject(block, movsxWord, 0, arg4);
	}

	/// <summary>
	/// Same entity-table create as <see cref="CreateSlotObjectFromEntityTable"/> — movsx word id at
	/// +0, dword arg at +4, entity word at +8, float addend at +0xC — and destroys the created
	/// object through <paramref name="destroyObject"/> with the 0x40 size tag when non-null
	/// (<c>0x006B2FA0</c>).
	/// </summary>
	[Original(0x006B2FA0)]
	public static void CreateDestroySlotObjectFromEntityTable(byte index, int[] table, Func<ushort, byte[]?> findEntity, Func<int[], int, int, int, object?> createObject, Action<object, int> destroyObject)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findEntity);
		ArgumentNullException.ThrowIfNull(createObject);
		ArgumentNullException.ThrowIfNull(destroyObject);
		short id = (short)table[index];
		int arg4 = table[index + 1];
		ushort entityId = (ushort)table[index + 2];
		float addend = table[index + 3];
		byte[]? entity = findEntity(entityId);
		if (entity is null)
			return;
		int[] block =
		[
			BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x38)),
			BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x3C)),
			BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x40)),
		];
		block[1] = BitConverter.SingleToInt32Bits(BitConverter.Int32BitsToSingle(block[1]) + addend);
		object? created = createObject(block, id, 0, arg4);
		if (created is not null)
			destroyObject(created, 0x40);
	}

	/// <summary>
	/// Computes a 0/1 ratio flag into <paramref name="table"/> at <paramref name="index"/>
	/// (<c>0x006B309C</c>): when the table float is 0 it stays 0; otherwise it becomes the
	/// reciprocal 1/value and stays 1 only when the resolved slot's signed word ratio
	/// <c>+0x334 / +0x2BC</c> is below the reciprocal; every other path writes 0.
	/// </summary>
	[Original(0x006B309C)]
	public static void ComputeSlotRatioFlag(int index, int[] table, ushort arg, Func<ushort, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		float value = table[index];
		if (value == 0f)
		{
			table[index] = 0;
			return;
		}
		value = 1f / value;
		byte[]? slot = findSlot(arg);
		if (slot is null)
		{
			table[index] = 0;
			return;
		}
		short numerator = BinaryPrimitives.ReadInt16LittleEndian(slot.AsSpan(0x334));
		short denominator = BinaryPrimitives.ReadInt16LittleEndian(slot.AsSpan(0x2BC));
		float ratio = (float)numerator / (float)denominator;
		if (ratio >= value)
		{
			table[index] = 0;
			return;
		}
		table[index] = 1;
	}

	/// <summary>
	/// Loads three float table dwords at the byte-wrapping <paramref name="index"/> (plus 1/2/3),
	/// notifies <paramref name="notifySlot"/> with (id, block, truncated angle) through the absorbed
	/// <c>0x688EE4</c> (<c>0x006B31BC</c>), then resolves <c>0x68D5A8(id)</c> and, when the id
	/// matches <paramref name="globalId"/>, closes it via absorbed <c>0x4D2FB4</c>.
	/// </summary>
	[Original(0x006B31BC)]
	public static void NotifyAndMaybeCloseSlot(byte id, byte index, int[] table, ushort globalId, Func<ushort, byte[]?> findSlot, Action<int, int[], int> notifySlot, Action<byte[], int> closeSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(notifySlot);
		ArgumentNullException.ThrowIfNull(closeSlot);
		int[] block =
		[
			BitConverter.SingleToInt32Bits((float)table[index]),
			BitConverter.SingleToInt32Bits((float)table[(byte)(index + 1)]),
			BitConverter.SingleToInt32Bits((float)table[(byte)(index + 2)]),
		];
		int angle = (int)((double)(float)table[(byte)(index + 3)] * TableAngleScale / TableAngleDegrees);
		notifySlot(id, block, angle);
		byte[]? slot = findSlot(id);
		if (slot is null)
			return;
		if (id != globalId)
			return;
		closeSlot(slot, 0);
	}

	/// <summary>
	/// Copies three raw table dwords at <paramref name="index"/> into a block and dispatches it
	/// with the movzx word at <paramref name="index"/> + 12 through the absorbed <c>0x6E87F0</c>
	/// handler (<c>0x006B326C</c>).
	/// </summary>
	[Original(0x006B326C)]
	public static void DispatchSlotBlockFromTable(byte index, int[] table, Action<ushort, int[]> handler)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(handler);
		ushort word = (ushort)table[index + 3];
		int[] block =
		[
			table[index],
			table[index + 1],
			table[index + 2],
		];
		handler(word, block);
	}

	/// <summary>
	/// Resolves the global slot pointer from <c>0xA9C4F4</c> through <c>0x68D5A8</c>
	/// (<c>0x006B32A4</c>) and, when present, runs the absorbed <c>0x688D3C</c> dispatch-flag clear
	/// and the absorbed <c>0x68CD90</c> linked-flag clear (invoked only when the slot's +0x45C
	/// linked pointer is non-zero).
	/// </summary>
	[Original(0x006B32A4)]
	public static void ResetGlobalSlotState(byte[]? slot, Action<byte[]> clearSlotDispatch, Action<byte[]> clearLinkedFlag)
	{
		ArgumentNullException.ThrowIfNull(clearSlotDispatch);
		ArgumentNullException.ThrowIfNull(clearLinkedFlag);
		if (slot is null)
			return;
		clearSlotDispatch(slot);
		if (BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x45C)) != 0)
			clearLinkedFlag(slot);
	}

	/// <summary>
	/// The absorbed <c>0x688D3C</c>: clears bit 0x400 of the slot's +0x33C dword and zeroes the
	/// +0x350 dword (the tail call to 0x688D54 absorbed).
	/// </summary>
	[Original(0x00688D3C)]
	public static void ClearSlotDispatchFlags(byte[] slot)
	{
		ArgumentNullException.ThrowIfNull(slot);
		int flags = BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x33C));
		BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x33C), flags & ~0x400);
		BinaryPrimitives.WriteInt32LittleEndian(slot.AsSpan(0x350), 0);
	}

	/// <summary>
	/// The absorbed <c>0x68CD90</c>: clears bit 1 of the linked object's +0x1C dword
	/// (<paramref name="linked"/> is the pointer read from the slot's +0x45C in the machine).
	/// </summary>
	[Original(0x0068CD90)]
	public static void ClearLinkedFlag(byte[] linked)
	{
		ArgumentNullException.ThrowIfNull(linked);
		int flags = BinaryPrimitives.ReadInt32LittleEndian(linked.AsSpan(0x1C));
		BinaryPrimitives.WriteInt32LittleEndian(linked.AsSpan(0x1C), flags & ~1);
	}

	/// <summary>
	/// Loads three int-to-float conversions from <paramref name="table"/> at
	/// <paramref name="index"/> and hands (float block, raw dword +0xC, raw dword +0x10) to the
	/// absorbed <c>0x4D5B20</c> create (<c>0x006B2D18</c>).
	/// </summary>
	[Original(0x006B2D18)]
	public static void SubmitSlotFloatTripleFromTable(byte index, int[] table, Func<int[], int, int, object?> createObject)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(createObject);
		int[] floats =
		[
			BitConverter.SingleToInt32Bits((float)table[index]),
			BitConverter.SingleToInt32Bits((float)table[index + 1]),
			BitConverter.SingleToInt32Bits((float)table[index + 2]),
		];
		createObject(floats, table[index + 3], table[index + 4]);
	}

	/// <summary>
	/// Shared core for the 0x006B3450-family: runs <paramref name="initRecord"/> over the
	/// caller-frame block the machine passes to its callee, stores <paramref name="floatSlots"/>
	/// int-to-float conversions of table[index..] into +0xC/+0x10/+0x14 then +0x24.., a fifth
	/// conversion of table[<paramref name="fifthIndex"/>] into +0x28 when
	/// <paramref name="floatSlots"/> is 5, the raw dword table[<paramref name="dwordIndex"/>] into
	/// +0x30 (all indexes byte-truncated, as the machine's movzx does), and dispatches (record,
	/// table[<paramref name="blockIndex"/>..+2]) through <paramref name="inner"/> — the machine
	/// passes &amp;record and &amp;table[blockIndex], and the real callees write a word back
	/// through the latter pointer.
	/// </summary>
	private static void SubmitTableRecordCore(byte index, byte blockIndex, int[] table, int floatSlots, int fifthIndex, int dwordIndex, Action<byte[]> initRecord, Action<byte[], byte[]> inner)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(inner);
		byte[] record = new byte[0x38];
		initRecord(record);
		for (int i = 0; i < floatSlots; i++)
		{
			BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(i < 3 ? 0x0C + i * 4 : 0x24 + (i - 3) * 4), table[(byte)(index + i)]);
		}
		if (floatSlots == 5)
		{
			BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x28), table[(byte)fifthIndex]);
		}
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)dwordIndex]);
		byte[] tableBlock = new byte[12];
		BinaryPrimitives.WriteInt32LittleEndian(tableBlock.AsSpan(0), table[blockIndex]);
		BinaryPrimitives.WriteInt32LittleEndian(tableBlock.AsSpan(4), table[blockIndex + 1]);
		BinaryPrimitives.WriteInt32LittleEndian(tableBlock.AsSpan(8), table[blockIndex + 2]);
		inner(record, tableBlock);
	}

	/// <summary>The 0x006B3450 variant dispatching through the absorbed 0x661FC8.</summary>
	[Original(0x006B3450)]
	public static void SubmitTableRecordA(byte index, int[] table, Action<byte[]> initRecord, Action<byte[], byte[]> inner)
	{
		SubmitTableRecordCore(index, index, table, 4, 0, index + 4, initRecord, inner);
	}

	/// <summary>The 0x006B34BC variant dispatching through the absorbed 0x6621B0.</summary>
	[Original(0x006B34BC)]
	public static void SubmitTableRecordB(byte index, int[] table, Action<byte[]> initRecord, Action<byte[], byte[]> inner)
	{
		SubmitTableRecordCore(index, index, table, 4, 0, index + 4, initRecord, inner);
	}

	/// <summary>The 0x006B3528 variant dispatching through the absorbed 0x662474.</summary>
	[Original(0x006B3528)]
	public static void SubmitTableRecordC(byte index, int[] table, Action<byte[]> initRecord, Action<byte[], byte[]> inner)
	{
		SubmitTableRecordCore(index, index, table, 4, 0, index + 4, initRecord, inner);
	}

	/// <summary>The 0x006B3594 variant: a fifth float from table[index+4] at +0x28 and the raw dword from table[index+5], dispatching through the absorbed 0x6625CC.</summary>
	[Original(0x006B3594)]
	public static void SubmitTableRecordD(byte index, int[] table, Action<byte[]> initRecord, Action<byte[], byte[]> inner)
	{
		SubmitTableRecordCore(index, index, table, 5, index + 4, index + 5, initRecord, inner);
	}

	/// <summary>
	/// The 0x006B360C variant: a fifth float from table[(byte)(index+5)] at +0x28, the raw dword
	/// from table[index+4] at +0x30, and a second stack byte selecting the table block passed to
	/// the absorbed 0x6622F4.
	/// </summary>
	[Original(0x006B360C)]
	public static void SubmitTableRecordE(byte index, byte blockIndex, int[] table, Action<byte[]> initRecord, Action<byte[], byte[]> inner)
	{
		SubmitTableRecordCore(index, blockIndex, table, 5, index + 5, index + 4, initRecord, inner);
	}

	/// <summary>
	/// The 0x006B368C variant: like the 0x006B360C layout with the block at table[index] and the
	/// absorbed 0x662798 — when it returns non-null, f32 conversions of table[index+6..index+8]
	/// are written to its +0xC0/+0xC4/+0xC8.
	/// </summary>
	[Original(0x006B368C)]
	public static void SubmitTableRecordF(byte index, int[] table, Func<byte[], byte[], byte[]> inner, Action<byte[]> initRecord)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(inner);
		ArgumentNullException.ThrowIfNull(initRecord);
		byte[] record = new byte[0x38];
		initRecord(record);
		for (int i = 0; i < 4; i++)
		{
			BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(i < 3 ? 0x0C + i * 4 : 0x24), table[(byte)(index + i)]);
		}
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x28), table[(byte)(index + 5)]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)(index + 4)]);
		byte[] tableBlock = new byte[12];
		BinaryPrimitives.WriteInt32LittleEndian(tableBlock.AsSpan(0), table[index]);
		BinaryPrimitives.WriteInt32LittleEndian(tableBlock.AsSpan(4), table[(byte)(index + 1)]);
		BinaryPrimitives.WriteInt32LittleEndian(tableBlock.AsSpan(8), table[(byte)(index + 2)]);
		byte[] target = inner(record, tableBlock);
		if (target != null)
		{
			BinaryPrimitives.WriteSingleLittleEndian(target.AsSpan(0xC0), table[(byte)(index + 6)]);
			BinaryPrimitives.WriteSingleLittleEndian(target.AsSpan(0xC4), table[(byte)(index + 7)]);
			BinaryPrimitives.WriteSingleLittleEndian(target.AsSpan(0xC8), table[(byte)(index + 8)]);
		}
	}

	/// <summary>
	/// The 0x006B3954 variant: four conversions of table[index..index+3] into +0xC/+0x10/+0x14/+0x24
	/// (untruncated indexes), the degree fixed-point trunc(table[index+4])*65536/360 into +0x1C, raw
	/// dwords table[index+5..index+7] into +0x30..+0x38, and the record through the absorbed 0x65A3B4.
	/// </summary>
	[Original(0x006B3954)]
	public static void SubmitTableRecordG(byte index, int[] table, Action<byte[]> initRecord, Action<byte[]> inner)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(inner);
		byte[] record = new byte[0x48];
		initRecord(record);
		for (int i = 0; i < 4; i++)
		{
			BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(i < 3 ? 0x0C + i * 4 : 0x24), table[index + i]);
		}
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x1C), (int)(table[index + 4] * 65536.0 / 360.0));
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[index + 5]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x34), table[index + 6]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x38), table[index + 7]);
		inner(record);
	}

	/// <summary>
	/// The 0x006B3A60 view-offset builder: converts table[index..index+5] to floats and hands
	/// (eye, target) to the absorbed 0x4D85BC with its 0xFFFF id argument.
	/// </summary>
	[Original(0x006B3A60)]
	public static void SubmitViewFloatsFromTable(byte index, int[] table, Action<System.Numerics.Vector3, System.Numerics.Vector3> applyView)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(applyView);
		System.Numerics.Vector3 eye = new(table[index], table[index + 1], table[index + 2]);
		System.Numerics.Vector3 target = new(table[index + 3], table[index + 4], table[index + 5]);
		applyView(eye, target);
	}

	/// <summary>Clears the selection id global <c>0xA95F68</c> (<c>0x006B3AF4</c>).</summary>
	[Original(0x006B3AF4)]
	public static void ResetSelectionId(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), -1);
	}

	/// <summary>Clears the aux selection id global <c>0xA95F6C</c> (<c>0x006B3B00</c>).</summary>
	[Original(0x006B3B00)]
	public static void ResetSelectionAuxId(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), -1);
	}

	/// <summary>
	/// The 0x006B3B0C teardown: looks up the id global (<c>0xA954CC</c>) through the absorbed
	/// <c>0x68D5A8</c>; when it matches the target-id global (<c>0xA9C4F4</c>) submits a kind-0xC9/2
	/// record carrying the value global (<c>0xA954D0</c>) through the thiscall sink <c>0x800518</c>,
	/// otherwise runs the slot method <c>0x770D30</c> with that value on the found slot.
	/// </summary>
	[Original(0x006B3B0C)]
	public static void SubmitSlotTeardown(byte[] idCell, byte[] valueCell, byte[] targetIdCell, Func<ushort, byte[]?> findSlot, Action<byte[], int> releaseSlot, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(releaseSlot);
		ArgumentNullException.ThrowIfNull(submit);
		uint id = BinaryPrimitives.ReadUInt32LittleEndian(idCell.AsSpan(0));
		byte[]? slot = findSlot((ushort)id);
		if (slot is null)
			return;
		uint value = BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0));
		if (id == BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)))
		{
			submit(BuildTeardownRecord(value));
		}
		else
		{
			releaseSlot(slot, (int)value);
		}
	}

	/// <summary>
	/// The 0x006B3B64 variant: looks up the target-id global (<c>0xA9C4F4</c>) itself and, when
	/// found, submits the kind-0xC9/2 record carrying the id global (<c>0xA954CC</c>) through
	/// <c>0x800518</c>.
	/// </summary>
	[Original(0x006B3B64)]
	public static void SubmitSlotTeardownTarget(byte[] idCell, byte[] targetIdCell, Func<ushort, byte[]?> findSlot, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(submit);
		byte[]? slot = findSlot((ushort)BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
			return;
		submit(BuildTeardownRecord(BinaryPrimitives.ReadUInt32LittleEndian(idCell.AsSpan(0))));
	}

	private static byte[] BuildTeardownRecord(uint value)
	{
		byte[] record = new byte[8];
		record[0] = 0xC9;
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), value);
		return record;
	}

	/// <summary>
	/// Shared core for the 0x006B3BB8 family: looks up the target-id global (0xA9C4F4) through
	/// 0x68D5A8 (table[targetIndex] = -1 when absent), builds a frame of
	/// <paramref name="sourceCount"/> byte-truncated table bytes via <paramref name="initFrame"/>,
	/// resolves the id through 0x5E3AAC, queries <paramref name="queryFrame"/>(slot, frame) —
	/// table[targetIndex] = -1 when it returns &lt;= 0 — then submits the kind-0xCA/6 record
	/// (0xFFFF, frame+0/+4/+8, id, frame+0x10) through 0x800518 and stores the id into
	/// table[targetIndex].
	/// </summary>
	private static void SubmitSelectionChangeCore(byte srcIndex, byte targetIndex, int sourceCount, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Action<byte[]> initFrame, Func<byte[], byte[], int> queryFrame, Func<ushort, int> resolveId, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findTargetSlot);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(queryFrame);
		ArgumentNullException.ThrowIfNull(resolveId);
		ArgumentNullException.ThrowIfNull(submit);
		ushort targetId = BinaryPrimitives.ReadUInt16LittleEndian(targetIdCell.AsSpan(0));
		byte[]? slot = findTargetSlot((ushort)BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[] frame = new byte[0x14];
		initFrame(frame);
		for (int i = 0; i < sourceCount; i++)
		{
			frame[i] = (byte)table[(byte)(srcIndex + i)];
		}
		int id = resolveId(targetId);
		if (queryFrame(slot, frame) <= 0)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[] record = new byte[0x18];
		record[0] = 0xCA;
		record[1] = 6;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), BinaryPrimitives.ReadUInt32LittleEndian(frame.AsSpan(0)));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(8), BinaryPrimitives.ReadUInt32LittleEndian(frame.AsSpan(4)));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xC), BinaryPrimitives.ReadUInt32LittleEndian(frame.AsSpan(8)));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x10), (uint)id);
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x14), BinaryPrimitives.ReadUInt32LittleEndian(frame.AsSpan(0x10)));
		submit(record);
		table[targetIndex] = id;
	}

	/// <summary>The 0x006B3BB8 variant copying three table bytes into the frame.</summary>
	[Original(0x006B3BB8)]
	public static void SubmitSelectionChange(byte srcIndex, byte targetIndex, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Action<byte[]> initFrame, Func<byte[], byte[], int> queryFrame, Func<ushort, int> resolveId, Action<byte[]> submit)
	{
		SubmitSelectionChangeCore(srcIndex, targetIndex, 3, table, targetIdCell, findTargetSlot, initFrame, queryFrame, resolveId, submit);
	}

	/// <summary>The 0x006B3CB4 variant copying twelve table bytes into the frame.</summary>
	[Original(0x006B3CB4)]
	public static void SubmitSelectionChangeWide(byte srcIndex, byte targetIndex, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Action<byte[]> initFrame, Func<byte[], byte[], int> queryFrame, Func<ushort, int> resolveId, Action<byte[]> submit)
	{
		SubmitSelectionChangeCore(srcIndex, targetIndex, 12, table, targetIdCell, findTargetSlot, initFrame, queryFrame, resolveId, submit);
	}

	/// <summary>
	/// The 0x006B3E30 query chain: returns without writing when <paramref name="targetIndex"/> is
	/// over 0xF4; otherwise resolves the target-id global (0xA9C4F4) through 0x68D5A8 (absent ->
	/// table[targetIndex] = -1), walks slot+0xDF4 through 0x6A6A60(table[value]) and 0x6A60DC
	/// (each null -> -1), fills a 12-byte frame through 0x5C425C, stores the frame bytes into
	/// table[targetIndex..] (zero-extended, except sign-extended at +7/+9/+11, indexes byte-truncated),
	/// and notifies the slot through 0x68EE54(slot, 1, table[value]).
	/// </summary>
	[Original(0x006B3E30)]
	public static void SubmitQueryBytes(byte value, byte targetIndex, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Func<byte[], int, byte[]?> queryEntry, Func<byte[], byte[]?> resolveEntry, Action<byte[]> buildFrame, Action<byte[], int, int> notify)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findTargetSlot);
		ArgumentNullException.ThrowIfNull(queryEntry);
		ArgumentNullException.ThrowIfNull(resolveEntry);
		ArgumentNullException.ThrowIfNull(buildFrame);
		ArgumentNullException.ThrowIfNull(notify);
		if (targetIndex > 0xF4)
			return;
		byte[]? slot = findTargetSlot((ushort)BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[]? entry = queryEntry(slot, table[value]);
		if (entry is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[]? subject = resolveEntry(entry);
		if (subject is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[] frame = new byte[12];
		buildFrame(frame);
		for (int i = 0; i < 12; i++)
		{
			table[(byte)(targetIndex + i)] = i is 7 or 9 or 11 ? (sbyte)frame[i] : frame[i];
		}
		notify(slot, 1, table[value]);
	}

	/// <summary>
	/// The 0x006B3F94 sibling: same 0xF4 guard, -1 paths, and 12-byte frame spread as 0x006B3E30,
	/// but the frame is constructed via 0x5D6A3C, pre-filled with the byte-truncated
	/// table[value..value+2], queried through 0x6A4E50(slot+0xDF4, &amp;frame), and the notification
	/// carries the dword at frame+0xC.
	/// </summary>
	[Original(0x006B3F94)]
	public static void SubmitQueryBytesFromFrame(byte value, byte targetIndex, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Action<byte[]> initFrame, Func<byte[], byte[], byte[]?> queryEntry, Func<byte[], byte[]?> resolveEntry, Action<byte[]> buildFrame, Action<byte[], int, int> notify)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findTargetSlot);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(queryEntry);
		ArgumentNullException.ThrowIfNull(resolveEntry);
		ArgumentNullException.ThrowIfNull(buildFrame);
		ArgumentNullException.ThrowIfNull(notify);
		if (targetIndex > 0xF4)
			return;
		byte[]? slot = findTargetSlot((ushort)BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[] frame = new byte[0x10];
		initFrame(frame);
		frame[0] = (byte)table[value];
		frame[1] = (byte)table[(byte)(value + 1)];
		frame[2] = (byte)table[(byte)(value + 2)];
		byte[]? entry = queryEntry(slot, frame);
		if (entry is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[]? subject = resolveEntry(entry);
		if (subject is null)
		{
			table[targetIndex] = -1;
			return;
		}
		buildFrame(frame);
		for (int i = 0; i < 12; i++)
		{
			table[(byte)(targetIndex + i)] = i is 7 or 9 or 11 ? (sbyte)frame[i] : frame[i];
		}
		notify(slot, 1, BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(0xC)));
	}

	/// <summary>
	/// Shared core for the 0x006B4120 family: resolves the target-id global (0xA9C4F4) through
	/// 0x68D5A8 (absent -> table[targetIndex] = -1), builds an 8-byte frame (ctor via 0x5D6A3C,
	/// then <paramref name="sourceCount"/> byte-truncated table bytes of table[srcIndex..] at
	/// +0/+1/+2 and +4), walks it through 0x6A4E50 and 0x6A60DC (each null -> -1) and stores
	/// the dword at resolved+0xD8 into table[targetIndex].
	/// </summary>
	private static void SubmitResolveEntryCore(byte srcIndex, byte targetIndex, int sourceCount, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Action<byte[]> initFrame, Func<byte[], byte[], byte[]?> queryEntry, Func<byte[], byte[]?> resolveEntry)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findTargetSlot);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(queryEntry);
		ArgumentNullException.ThrowIfNull(resolveEntry);
		byte[]? slot = findTargetSlot((ushort)BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[] frame = new byte[8];
		initFrame(frame);
		for (int i = 0; i < sourceCount; i++)
		{
			frame[i < 3 ? i : 4] = (byte)table[(byte)(srcIndex + i)];
		}
		byte[]? entry = queryEntry(slot, frame);
		if (entry is null)
		{
			table[targetIndex] = -1;
			return;
		}
		byte[]? subject = resolveEntry(entry);
		if (subject is null)
		{
			table[targetIndex] = -1;
			return;
		}
		table[targetIndex] = BinaryPrimitives.ReadInt32LittleEndian(subject.AsSpan(0xD8));
	}

	/// <summary>The 0x006B4120 variant: two indexes - table[srcIndex..srcIndex+2] fills frame[0..2], the id lands in table[targetIndex].</summary>
	[Original(0x006B4120)]
	public static void SubmitTableIdFromEntry(byte srcIndex, byte targetIndex, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Action<byte[]> initFrame, Func<byte[], byte[], byte[]?> queryEntry, Func<byte[], byte[]?> resolveEntry)
	{
		SubmitResolveEntryCore(srcIndex, targetIndex, 3, table, targetIdCell, findTargetSlot, initFrame, queryEntry, resolveEntry);
	}

	/// <summary>The 0x006B41EC variant: frame[0..2] and frame[4] carry table[srcIndex..srcIndex+3].</summary>
	[Original(0x006B41EC)]
	public static void SubmitTableIdFromEntryWide(byte srcIndex, byte targetIndex, int[] table, byte[] targetIdCell, Func<ushort, byte[]?> findTargetSlot, Action<byte[]> initFrame, Func<byte[], byte[], byte[]?> queryEntry, Func<byte[], byte[]?> resolveEntry)
	{
		SubmitResolveEntryCore(srcIndex, targetIndex, 4, table, targetIdCell, findTargetSlot, initFrame, queryEntry, resolveEntry);
	}

	/// <summary>Sets both duplicate-guard globals (<c>0xA8EBA4</c>, <c>0xA8F744</c>) to 1 (<c>0x006B42FC</c>).</summary>
	[Original(0x006B42FC)]
	public static void SetDuplicateGuard(byte[] firstCell, byte[] secondCell)
	{
		ArgumentNullException.ThrowIfNull(firstCell);
		ArgumentNullException.ThrowIfNull(secondCell);
		BinaryPrimitives.WriteInt32LittleEndian(firstCell.AsSpan(0), 1);
		BinaryPrimitives.WriteInt32LittleEndian(secondCell.AsSpan(0), 1);
	}

	/// <summary>Clears both duplicate-guard globals (<c>0xA8EBA4</c>, <c>0xA8F744</c>) to 0 (<c>0x006B430C</c>).</summary>
	[Original(0x006B430C)]
	public static void ClearDuplicateGuard(byte[] firstCell, byte[] secondCell)
	{
		ArgumentNullException.ThrowIfNull(firstCell);
		ArgumentNullException.ThrowIfNull(secondCell);
		BinaryPrimitives.WriteInt32LittleEndian(firstCell.AsSpan(0), 0);
		BinaryPrimitives.WriteInt32LittleEndian(secondCell.AsSpan(0), 0);
	}

	/// <summary>
	/// The 0x006B43E8 record: kind 0x67/4 with the counter global (<c>0xAAFCA0</c>) at +4, the
	/// selection global (<c>0xA954CC</c>) at +8 and zero at +0xC, through the thiscall sink
	/// <c>0x8003E0</c>.
	/// </summary>
	[Original(0x006B43E8)]
	public static void SubmitInventoryCounter(byte[] selectionCell, byte[] counterCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(counterCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[16];
		record[0] = 0x67;
		record[1] = 4;
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), BinaryPrimitives.ReadUInt32LittleEndian(counterCell.AsSpan(0)));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(8), BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0)));
		submit(record);
	}

	/// <summary>
	/// The 0x006B4468 slot teardown: resolves the target-id global (0xA9C4F4) and, when found,
	/// runs the slot methods 0x6904F4 then 0x690514 on it.
	/// </summary>
	[Original(0x006B4468)]
	public static void RunSlotExitActions(byte[] targetIdCell, Func<ushort, byte[]?> findSlot, Action<byte[]> firstAction, Action<byte[]> secondAction)
	{
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(firstAction);
		ArgumentNullException.ThrowIfNull(secondAction);
		byte[]? slot = findSlot((ushort)BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
			return;
		firstAction(slot);
		secondAction(slot);
	}

	/// <summary>
	/// The 0x006B4490 slot setup: resolves the target-id global (0xA9C4F4) and, when found, runs
	/// the slot methods 0x690520 then 0x690504 on it.
	/// </summary>
	[Original(0x006B4490)]
	public static void RunSlotEnterActions(byte[] targetIdCell, Func<ushort, byte[]?> findSlot, Action<byte[]> firstAction, Action<byte[]> secondAction)
	{
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(firstAction);
		ArgumentNullException.ThrowIfNull(secondAction);
		byte[]? slot = findSlot((ushort)BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
			return;
		firstAction(slot);
		secondAction(slot);
	}

	/// <summary>
	/// The 0x006B44E0 record: kind 0x77/3 with the low word of the selection global
	/// (<c>0xA954CC</c>) at +4 and the value global (<c>0xA954D0</c>) at +8, through the thiscall
	/// sink <c>0x8003E0</c>.
	/// </summary>
	[Original(0x006B44E0)]
	public static void SubmitSelectionValue(byte[] selectionCell, byte[] valueCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[12];
		record[0] = 0x77;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), (ushort)BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0)));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(8), BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0)));
		submit(record);
	}

	/// <summary>
	/// The 0x006B450C view builder: converts table[index..index+5] to floats and hands
	/// (eye, target) to the absorbed cutscene fixed view 0x4D5D48.
	/// </summary>
	[Original(0x006B450C)]
	public static void SubmitCutsceneFloatsFromTable(byte index, int[] table, Action<System.Numerics.Vector3, System.Numerics.Vector3> applyView)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(applyView);
		System.Numerics.Vector3 eye = new(table[index], table[index + 1], table[index + 2]);
		System.Numerics.Vector3 target = new(table[index + 3], table[index + 4], table[index + 5]);
		applyView(eye, target);
	}

	/// <summary>
	/// The 0x006B45C8 byte query: builds a 6-byte frame (ctor 0x5D6A3C, then byte-truncated
	/// table[srcIndex..srcIndex+5]) and stores query(frame) != 0 ? 1 : 0 into table[targetIndex].
	/// </summary>
	[Original(0x006B45C8)]
	public static void SubmitByteQueryFlag(byte srcIndex, byte targetIndex, int[] table, Action<byte[]> initFrame, Func<byte[], int> query)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(query);
		byte[] frame = new byte[8];
		initFrame(frame);
		for (int i = 0; i < 6; i++)
		{
			frame[i] = (byte)table[(byte)(srcIndex + i)];
		}
		table[targetIndex] = query(frame) != 0 ? 1 : 0;
	}

	/// <summary>
	/// The 0x006B4668 record: kind 0x67/4 with the selection global (<c>0xA954CC</c>) at +4 and
	/// the value global (<c>0xA954D0</c>) at +8, through the thiscall sink <c>0x8003E0</c>.
	/// </summary>
	[Original(0x006B4668)]
	public static void SubmitSelectionCounter(byte[] selectionCell, byte[] valueCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[16];
		record[0] = 0x67;
		record[1] = 4;
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4), BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0)));
		BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(8), BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0)));
		submit(record);
	}

	/// <summary>Sets the follow-mode flag global <c>0x9C9558</c> to 1 (<c>0x006B46A0</c>).</summary>
	[Original(0x006B46A0)]
	public static void SetFollowModeFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 1);
	}

	/// <summary>Clears the follow-mode flag global <c>0x9C9558</c> to 0 (<c>0x006B46AC</c>).</summary>
	[Original(0x006B46AC)]
	public static void ClearFollowModeFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 0);
	}

	/// <summary>
	/// The 0x006B46E0 record: kind 5/3 with 0xFFFF at +2, zero words at +4 and +6, the low word of
	/// table[index] at +8 and the bytes of table[(byte)(index+1..+2)] at +0xA/+0xB, through the
	/// thiscall sink <c>0x8003E0</c>.
	/// </summary>
	[Original(0x006B46E0)]
	public static void SubmitSlotStateBytes(byte index, int[] table, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[12];
		record[0] = 5;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0xFFFF);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), (ushort)table[index]);
		record[10] = (byte)table[(byte)(index + 1)];
		record[11] = (byte)table[(byte)(index + 2)];
		submit(record);
	}

	/// <summary>
	/// The 0x006B47E8 position ints: resolves table[idIndex] through the absorbed 0x68D5A8 (absent
	/// -> no write) and stores the round-chop truncations of the slot floats at +0x38/+0x3C/+0x40
	/// into table[targetIndex..targetIndex+2] (indexes byte-truncated).
	/// </summary>
	[Original(0x006B47E8)]
	public static void SubmitSlotPositionInts(byte targetIndex, byte idIndex, int[] table, Func<int, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		byte[]? slot = findSlot(table[idIndex]);
		if (slot is null)
			return;
		table[targetIndex] = (int)BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x38));
		table[(byte)(targetIndex + 1)] = (int)BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x3C));
		table[(byte)(targetIndex + 2)] = (int)BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x40));
	}

	/// <summary>Sets the duplicate-dispatch flag global <c>0xAAFBD0</c> to 1 (<c>0x006B48A8</c>).</summary>
	[Original(0x006B48A8)]
	public static void SetDispatchFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 1);
	}

	/// <summary>Clears the duplicate-dispatch flag global <c>0xAAFBD0</c> to 0 (<c>0x006B48B4</c>).</summary>
	[Original(0x006B48B4)]
	public static void ClearDispatchFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 0);
	}

	/// <summary>
	/// The 0x006B48C0 span dispatch: hands (sign-extended word table[(byte)(index+2)],
	/// table[index], table[(byte)(index+1)], table[(byte)(index+3)], table[(byte)(index+4)]) to
	/// the absorbed 0x6BA474 — the +2 entry is read as a WORD and passed first.
	/// </summary>
	[Original(0x006B48C0)]
	public static void SubmitSpanDispatch(byte index, int[] table, Action<int, int, int, int, int> dispatch)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(dispatch);
		dispatch(
			(short)table[(byte)(index + 2)],
			table[index],
			table[(byte)(index + 1)],
			table[(byte)(index + 3)],
			table[(byte)(index + 4)]);
	}

	/// <summary>
	/// The 0x006B4994 palette selector: returns without writing when the selection global
	/// (<c>0xA954CC</c>) exceeds 0x11 (unsigned); otherwise reads the dword at
	/// paletteTable[selection * 4] and fills the 0x24-byte state block (<c>0xAC9D4C</c>):
	/// -1 at +0, the value at +4, value+1 at +8 and +0xC, zeros at +0x10..+0x20.
	/// </summary>
	[Original(0x006B4994)]
	public static void SelectPaletteEntry(byte[] selectionCell, byte[] paletteTable, byte[] stateBlock)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(paletteTable);
		ArgumentNullException.ThrowIfNull(stateBlock);
		uint selection = BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0));
		if (selection > 0x11)
			return;
		uint value = BinaryPrimitives.ReadUInt32LittleEndian(paletteTable.AsSpan((int)selection * 4));
		BinaryPrimitives.WriteInt32LittleEndian(stateBlock.AsSpan(0x00), -1);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x04), value);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x08), value + 1);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x0C), value + 1);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x10), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x14), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x18), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x1C), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(stateBlock.AsSpan(0x20), 0);
	}

	/// <summary>
	/// The 0x006BA474 quest set-slot-action primitive: returns 0 when <paramref name="slotIndex"/>
	/// exceeds 17 (the machine leaves the caller's eax there) and <paramref name="actionIndex"/>
	/// when it exceeds 46; kinds 0 and 2 submit through the absorbed 0x80C248 (with 0 / argB as
	/// the fourth argument) and store the kind in <paramref name="actionKinds"/>[slotIndex]; kinds
	/// 1 and 3 store the kind without submitting; any other kind only returns the action index.
	/// The submit runs before the flag store, as the machine orders it.
	/// </summary>
	[Original(0x006BA474)]
	public static int SetSlotSpan(short kind, int slotIndex, int actionIndex, int argA, int argB, ushort[] actionKinds, Func<int, int, int, int, int> submit)
	{
		ArgumentNullException.ThrowIfNull(actionKinds);
		ArgumentNullException.ThrowIfNull(submit);
		if (slotIndex > 17)
			return 0;
		if (actionIndex > 46)
			return actionIndex;
		switch (kind)
		{
			case 0:
			{
				int result = submit(slotIndex, actionIndex, argA, 0);
				actionKinds[slotIndex] = 0;
				return result;
			}
			case 2:
			{
				int result = submit(slotIndex, actionIndex, argA, argB);
				actionKinds[slotIndex] = 2;
				return result;
			}
			case 1:
			case 3:
				actionKinds[slotIndex] = (ushort)kind;
				return actionIndex;
			default:
				return actionIndex;
		}
	}

	/// <summary>
	/// The 0x006B4908 stream span opcode: reads five bytes through the absorbed quest reader
	/// 0x6B4948 (buffer[cursor], cursor++) and returns <see cref="SetSlotSpan"/> dispatched as
	/// (kind = third, slotIndex = first, actionIndex = second, argA = fourth, argB = fifth).
	/// </summary>
	[Original(0x006B4908)]
	public static int SubmitStreamSpan(byte[] cursorCell, byte[] buffer, ushort[] actionKinds, Func<int, int, int, int, int> submit)
	{
		ArgumentNullException.ThrowIfNull(cursorCell);
		ArgumentNullException.ThrowIfNull(buffer);
		ArgumentNullException.ThrowIfNull(actionKinds);
		ArgumentNullException.ThrowIfNull(submit);
		int first = ReadStreamByte(cursorCell, buffer);
		int second = ReadStreamByte(cursorCell, buffer);
		int third = ReadStreamByte(cursorCell, buffer);
		int fourth = ReadStreamByte(cursorCell, buffer);
		int fifth = ReadStreamByte(cursorCell, buffer);
		return SetSlotSpan((short)third, first, second, fourth, fifth, actionKinds, submit);
	}

	/// <summary>Mirrors the absorbed 0x6B4948 reader: buffer[cursor], then cursor++.</summary>
	private static int ReadStreamByte(byte[] cursorCell, byte[] buffer)
	{
		int cursor = (int)BinaryPrimitives.ReadUInt32LittleEndian(cursorCell.AsSpan(0));
		int value = buffer[cursor];
		BinaryPrimitives.WriteUInt32LittleEndian(cursorCell.AsSpan(0), (uint)(cursor + 1));
		return value;
	}

	/// <summary>
	/// The 0x006B572C group counter: zeroes table[counterIndex], resolves table[groupIndex]
	/// through the absorbed 0x68D5A8 (absent -> no count), then counts slots 0..11 sharing the
	/// slot's +0x3F0 tag whose squared distance from the slot (via the ported 0x78EA2C) is below
	/// the squared (float)table[(byte)(groupIndex+1)] threshold, incrementing table[counterIndex]
	/// per match.
	/// </summary>
	[Original(0x006B572C)]
	public static void CountGroupSlots(byte groupIndex, byte counterIndex, int[] table, Func<int, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		int groupId = table[groupIndex];
		float threshold = table[(byte)(groupIndex + 1)];
		table[counterIndex] = 0;
		byte[]? slot = findSlot(groupId);
		if (slot is null)
			return;
		int groupTag = BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x3F0));
		for (int i = 0; i < 12; i++)
		{
			if (i == groupId)
				continue;
			byte[]? other = findSlot(i);
			if (other is null || BinaryPrimitives.ReadInt32LittleEndian(other.AsSpan(0x3F0)) != groupTag)
				continue;
			PsoBB.Mathematics.Vector3 first = new(
				BinaryPrimitives.ReadSingleLittleEndian(other.AsSpan(0x38)),
				BinaryPrimitives.ReadSingleLittleEndian(other.AsSpan(0x3C)),
				BinaryPrimitives.ReadSingleLittleEndian(other.AsSpan(0x40)));
			PsoBB.Mathematics.Vector3 second = new(
				BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x38)),
				BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x3C)),
				BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x40)));
			if (PsoBB.Rendering.StageCellVisibility.DistanceSquared3D(first, second) < (double)threshold * threshold)
				table[counterIndex] += 1;
		}
	}

	/// <summary>
	/// The 0x006B5894 resolve: builds a 6-byte frame (ctor 0x5D6A3C, then byte-truncated
	/// table[index..index+5]), resolves the word target-id global (0xA9C4F4) through 0x5E3AAC,
	/// and passes frame[4..8] to the absorbed 0x4DAA98 — table[targetIndex] = non-null ? 1 : 0.
	/// </summary>
	[Original(0x006B5894)]
	public static int SubmitByteFrameResolve(byte index, byte targetIndex, int[] table, byte[] targetIdCell, Action<byte[]> initFrame, Func<ushort, int> resolveId, Func<byte[], object?> query)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(resolveId);
		ArgumentNullException.ThrowIfNull(query);
		byte[] frame = new byte[8];
		initFrame(frame);
		for (int i = 0; i < 6; i++)
		{
			frame[i] = (byte)table[(byte)(index + i)];
		}
		int id = resolveId((ushort)BinaryPrimitives.ReadUInt16LittleEndian(targetIdCell.AsSpan(0)));
		object? result = query(frame.AsSpan(4, 4).ToArray());
		table[targetIndex] = result is not null ? 1 : 0;
		return id;
	}

	/// <summary>Clears the tracked flag global <c>0xA8EF94</c> to 0 (<c>0x006B5994</c>).</summary>
	[Original(0x006B5994)]
	public static void ClearTrackedFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 0);
	}

	/// <summary>Sets the tracked flag global <c>0xA8EF94</c> to 1 (<c>0x006B5988</c>).</summary>
	[Original(0x006B5988)]
	public static void SetTrackedFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 1);
	}

	/// <summary>
	/// The 0x006B657C span record: entry = pointerTable[index*2] (a dword), offset = offsetCell —
	/// entry + offset == 0 returns without submitting; otherwise copies 0x30 bytes from
	/// source[entry + offset] into a record and submits it through the absorbed cdecl 0x77A9C4.
	/// </summary>
	[Original(0x006B657C)]
	public static void SubmitSpanRecordWide(ushort index, byte[] pointerTable, byte[] source, byte[] offsetCell, Action<byte[]> submit)
	{
		SubmitSpanRecordCore(index, pointerTable, source, offsetCell, 0x30, submit);
	}

	/// <summary>The 0x006B6638 variant copying 0x20 bytes through the absorbed cdecl 0x77AD04.</summary>
	[Original(0x006B6638)]
	public static void SubmitSpanRecordNarrow(ushort index, byte[] pointerTable, byte[] source, byte[] offsetCell, Action<byte[]> submit)
	{
		SubmitSpanRecordCore(index, pointerTable, source, offsetCell, 0x20, submit);
	}

	/// <summary>The 0x006B66C4 variant copying 0x30 bytes through the absorbed cdecl 0x77AF50.</summary>
	[Original(0x006B66C4)]
	public static void SubmitSpanRecordDword(ushort index, byte[] pointerTable, byte[] source, byte[] offsetCell, Action<byte[]> submit)
	{
		SubmitSpanRecordCore(index, pointerTable, source, offsetCell, 0x30, submit);
	}

	private static void SubmitSpanRecordCore(ushort index, byte[] pointerTable, byte[] source, byte[] offsetCell, int length, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(pointerTable);
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(offsetCell);
		ArgumentNullException.ThrowIfNull(submit);
		int entry = (int)BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(index * 4));
		int offset = BinaryPrimitives.ReadInt32LittleEndian(offsetCell.AsSpan(0));
		if (entry + offset == 0)
			return;
		byte[] record = new byte[length];
		Buffer.BlockCopy(source, entry + offset, record, 0, length);
		submit(record);
	}

	/// <summary>
	/// The 0x006B6824 random clamp: t[targetIndex] = max(table[indexA],
	/// round-chop(table[(byte)(indexA+1)] x readRandom() / 32768.0)) — the machine's extended
	/// precision fild/fdiv/fmulp/fistp chain with the 32768.0 constant at 0x969944.
	/// </summary>
	[Original(0x006B6824)]
	public static void SubmitRandomClamp(byte indexA, byte targetIndex, int[] table, Func<int> readRandom)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(readRandom);
		int current = table[indexA];
		int next = table[(byte)(indexA + 1)];
		int random = readRandom();
		int scaled = (int)(next * (random / 32768f));
		table[targetIndex] = current > scaled ? current : scaled;
	}

	/// <summary>
	/// The 0x006B69D4 selection floats: byte index from the selection global (0xA954CC); ctor
	/// 0x80CA60 over a 0x38-byte frame; frame+0x1C = 0, +0x20 = 1, +0x10/+0x14/+0x18 = f32
	/// table[idx..idx+2], +0x28 = f32 table[idx+3], +0x34 = dword table[idx+4] (byte-truncated);
	/// then 0x615E70(&amp;frame[4]).
	/// </summary>
	[Original(0x006B69D4)]
	public static void SubmitSelectionFloats(byte[] selectionCell, int[] table, Action<byte[]> initFrame, Func<byte[], byte[]?> query)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(query);
		byte index = (byte)BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0));
		byte[] frame = new byte[0x38];
		initFrame(frame);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x1C), 0);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x20), 1);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x10), table[index]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x14), table[(byte)(index + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x18), table[(byte)(index + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x28), table[(byte)(index + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x34), table[(byte)(index + 4)]);
		query(frame);
	}

	/// <summary>
	/// The 0x006B6A48 span-globals submit: f32 table[index..index+3] at frame+0x10/+0x14/+0x18/+0x28,
	/// dwords table[index+4..+6] at +0x34/+0x38/+0x3C; the WORD table[index+7] indexes the pointer
	/// table (+ offsetCell) into cursorA, table[index+8] into cursorB, table[index+9] into cursorC;
	/// then the frame tail through the absorbed cdecl 0x63998C and all three cursors zeroed.
	/// </summary>
	[Original(0x006B6A48)]
	public static void SubmitSpanGlobals(byte index, int[] table, byte[] pointerTable, byte[] offsetCell, byte[] cursorA, byte[] cursorB, byte[] cursorC, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(pointerTable);
		ArgumentNullException.ThrowIfNull(offsetCell);
		ArgumentNullException.ThrowIfNull(cursorA);
		ArgumentNullException.ThrowIfNull(cursorB);
		ArgumentNullException.ThrowIfNull(cursorC);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] frame = new byte[0x40];
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x10), table[index]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x14), table[(byte)(index + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x18), table[(byte)(index + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x28), table[(byte)(index + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x34), table[(byte)(index + 4)]);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x38), table[(byte)(index + 5)]);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x3C), table[(byte)(index + 6)]);
		int offset = BinaryPrimitives.ReadInt32LittleEndian(offsetCell.AsSpan(0));
		ushort word7 = (ushort)table[(byte)(index + 7)];
		ushort word8 = (ushort)table[(byte)(index + 8)];
		ushort word9 = (ushort)table[(byte)(index + 9)];
		BinaryPrimitives.WriteInt32LittleEndian(cursorA.AsSpan(0), (int)(BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(word7 * 4)) + offset));
		BinaryPrimitives.WriteInt32LittleEndian(cursorB.AsSpan(0), (int)(BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(word8 * 4)) + offset));
		BinaryPrimitives.WriteInt32LittleEndian(cursorC.AsSpan(0), (int)(BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(word9 * 4)) + offset));
		submit(frame.AsSpan(4, 8).ToArray());
		BinaryPrimitives.WriteInt32LittleEndian(cursorA.AsSpan(0), 0);
		BinaryPrimitives.WriteInt32LittleEndian(cursorB.AsSpan(0), 0);
		BinaryPrimitives.WriteInt32LittleEndian(cursorC.AsSpan(0), 0);
	}

	/// <summary>Sets the word-list flag global <c>0xA94AD4</c> to 1 (<c>0x006B5FFC</c>).</summary>
	[Original(0x006B5FFC)]
	public static void SetWordListFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 1);
	}

	/// <summary>Clears the word-list flag global <c>0xA94AD4</c> to 0 (<c>0x006B6008</c>).</summary>
	[Original(0x006B6008)]
	public static void ClearWordListFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 0);
	}

	/// <summary>
	/// The 0x006B71A8 slot position fill: f32 table[wordIndex..wordIndex+2] staged on the frame,
	/// the low word of table[positionIndex] resolved through the absorbed 0x662A0C — found ->
	/// the three floats land at slot+0x38/+0x3C/+0x40.
	/// </summary>
	[Original(0x006B71A8)]
	public static void SubmitSlotCutscenePositions(byte positionIndex, byte wordIndex, int[] table, Func<ushort, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		float first = table[wordIndex];
		float second = table[wordIndex + 1];
		float third = table[wordIndex + 2];
		ushort word = (ushort)table[positionIndex];
		byte[]? slot = findSlot(word);
		if (slot is null)
			return;
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x38), first);
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x3C), second);
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x40), third);
	}

	/// <summary>
	/// The 0x006B7204 cutscene view: six dwords table[selection..selection+5] from the selection
	/// global (0xA954CC, a dword index) staged as (eye, target) Vector3s and forwarded to the
	/// ported 0x4D8610 cutscene fixed view.
	/// </summary>
	[Original(0x006B7204)]
	public static void SubmitCutsceneFixedViewFromTable(byte[] selectionCell, int[] table)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(table);
		int index = (int)BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0));
		var eye = new PsoBB.Mathematics.Vector3(
			System.BitConverter.Int32BitsToSingle(table[index]),
			System.BitConverter.Int32BitsToSingle(table[index + 1]),
			System.BitConverter.Int32BitsToSingle(table[index + 2]));
		var target = new PsoBB.Mathematics.Vector3(
			System.BitConverter.Int32BitsToSingle(table[index + 3]),
			System.BitConverter.Int32BitsToSingle(table[index + 4]),
			System.BitConverter.Int32BitsToSingle(table[index + 5]));
		PsoBB.Rendering.FieldCameraFollowMode.SetCutsceneFixedView(eye, target);
	}

	/// <summary>
	/// The 0x006B7254 cutscene player view: three dwords table[offset..offset+2] from the offset
	/// global (0xA954D0) staged as the eye Vector3, the word selection global (0xA954CC) as the
	/// target client id, forwarded to the ported 0x4D865C cutscene player view.
	/// </summary>
	[Original(0x006B7254)]
	public static void SubmitCutscenePlayerViewFromTable(byte[] offsetCell, byte[] selectionCell, int[] table)
	{
		ArgumentNullException.ThrowIfNull(offsetCell);
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(table);
		int offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(offsetCell.AsSpan(0));
		short targetClientId = (short)BinaryPrimitives.ReadUInt16LittleEndian(selectionCell.AsSpan(0));
		var eye = new PsoBB.Mathematics.Vector3(
			System.BitConverter.Int32BitsToSingle(table[offset]),
			System.BitConverter.Int32BitsToSingle(table[offset + 1]),
			System.BitConverter.Int32BitsToSingle(table[offset + 2]));
		PsoBB.Rendering.FieldCameraFollowMode.SetCutscenePlayerView(eye, targetClientId);
	}

	/// <summary>The 0x006B7290 thunk: clears all cutscene camera overrides through the ported 0x4D869C.</summary>
	[Original(0x006B7290)]
	public static void ClearSlotCutsceneView()
	{
		PsoBB.Rendering.FieldCameraFollowMode.ClearCutsceneView();
	}

	/// <summary>
	/// The 0x006B6B30 group average: slot = table[groupIndex] via 0x68D5A8 (absent or the slot's
	/// signed word at +0x32C == 2 -> no write); total = (float)table[valueIndex] +
	/// table[(byte)(valueIndex+1)] / table[(byte)(valueIndex+2)] (the division only when the
	/// divisor is > 0, all indexes byte-truncated); the machine's fst sequence replicates total
	/// to slot+0x690/+0x69C/+0x698/+0x694.
	/// </summary>
	[Original(0x006B6B30)]
	public static void SubmitGroupAverage(byte groupIndex, byte valueIndex, int[] table, Func<int, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		byte[]? slot = findSlot(table[groupIndex]);
		if (slot is null || (short)BinaryPrimitives.ReadInt16LittleEndian(slot.AsSpan(0x32C)) == 2)
			return;
		float total = table[valueIndex];
		int next = table[(byte)(valueIndex + 1)];
		int limit = table[(byte)(valueIndex + 2)];
		if (limit > 0)
		{
			total += (float)next / limit;
		}
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x690), total);
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x69C), total);
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x698), total);
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(0x694), total);
	}

	/// <summary>
	/// The 0x006B6FB8 span query: builds a kind 0x42/3 12-byte record (0xFFFF word? no — the low
	/// word of table[(byte)(index+3)] at +2, float table[index] at +4, float table[index+2] at
	/// +8) and resolves the same word through 0x68D5A8 — found -> submits through the thiscall
	/// sink 0x8003E0; absent -> no submit.
	/// </summary>
	[Original(0x006B6FB8)]
	public static void SubmitSpanWordRecord(byte index, int[] table, Func<int, byte[]?> findSlot, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(submit);
		float first = table[index];
		float second = table[index + 2];
		ushort word = (ushort)table[(byte)(index + 3)];
		byte[]? slot = findSlot(word);
		if (slot is null)
			return;
		byte[] record = new byte[12];
		record[0] = 0x42;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), word);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(4), first);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(8), second);
		submit(record);
	}

	/// <summary>Writes the low byte of the value global (0xA954D0) through the pointer global (0xA954CC) (<c>0x006B6DEC</c>).</summary>
	[Original(0x006B6DEC)]
	public static void WritePointerByte(byte[] pointerCell, byte[] valueCell, byte[] destination)
	{
		ArgumentNullException.ThrowIfNull(pointerCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(destination);
		destination[(int)BinaryPrimitives.ReadUInt32LittleEndian(pointerCell.AsSpan(0))] = (byte)BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0));
	}

	/// <summary>Writes the low word of the value global (0xA954D0) through the pointer global (0xA954CC) (<c>0x006B6DFC</c>).</summary>
	[Original(0x006B6DFC)]
	public static void WritePointerWord(byte[] pointerCell, byte[] valueCell, byte[] destination)
	{
		ArgumentNullException.ThrowIfNull(pointerCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(destination);
		BinaryPrimitives.WriteUInt16LittleEndian(destination.AsSpan((int)BinaryPrimitives.ReadUInt32LittleEndian(pointerCell.AsSpan(0))), (ushort)BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0)));
	}

	/// <summary>Writes the dword value global (0xA954D0) through the pointer global (0xA954CC) (<c>0x006B6E0C</c>).</summary>
	[Original(0x006B6E0C)]
	public static void WritePointerDword(byte[] pointerCell, byte[] valueCell, byte[] destination)
	{
		ArgumentNullException.ThrowIfNull(pointerCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(destination);
		BinaryPrimitives.WriteUInt32LittleEndian(destination.AsSpan((int)BinaryPrimitives.ReadUInt32LittleEndian(pointerCell.AsSpan(0))), BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0)));
	}

	/// <summary>
	/// The 0x006B6F15 slot-state write: slot = table[index]; the base pointer global (0xA95DF0)
	/// must be non-zero and the slot signed 0..0xFC, then the dword value global (0xA95580) is
	/// stored at destination[base + slot + 0x10].
	/// </summary>
	[Original(0x006B6F15)]
	public static void WriteSlotStateEntry(byte index, int[] table, byte[] baseCell, byte[] valueCell, byte[] destination)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(baseCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(destination);
		int slot = table[index];
		int basePointer = BinaryPrimitives.ReadInt32LittleEndian(baseCell.AsSpan(0));
		if (basePointer == 0 || slot < 0 || slot >= 0xFD)
			return;
		BinaryPrimitives.WriteUInt32LittleEndian(destination.AsSpan(basePointer + slot + 0x10), BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0)));
	}

	/// <summary>
	/// The 0x006B6448 selection group: byte index from the selection global (0xA954CC), dword
	/// value from 0xA954D0; ctor 0x80CA60 over a 0x38-byte frame, fills frame+0x10/+0x14/+0x18
	/// (f32 table[idx..idx+2]), +0x28 (f32 table[idx+3]) and +0x34 (dword table[idx+4], all
	/// byte-truncated), then 0x615E70(&amp;frame[4]) — non-null result is applied to the value
	/// through the thiscall 0x616650(result, value).
	/// </summary>
	[Original(0x006B6448)]
	public static void SubmitSelectionGroup(byte[] selectionCell, byte[] valueCell, int[] table, Action<byte[]> initFrame, Func<byte[], byte[]?> query, Action<byte[], int> apply)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(query);
		ArgumentNullException.ThrowIfNull(apply);
		byte index = (byte)BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0));
		int value = BinaryPrimitives.ReadInt32LittleEndian(valueCell.AsSpan(0));
		byte[] frame = new byte[0x38];
		initFrame(frame);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x10), table[index]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x14), table[(byte)(index + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x18), table[(byte)(index + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(frame.AsSpan(0x28), table[(byte)(index + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x34), table[(byte)(index + 4)]);
		byte[]? result = query(frame.AsSpan(4, 8).ToArray());
		if (result is not null)
		{
			apply(result, value);
		}
	}

	/// <summary>
	/// The 0x006B64D8 span record: entry = pointerTable[index] (a dword), offset = offsetCell —
	/// entry + offset == 0 returns without submitting; otherwise copies 0x24 bytes from
	/// source[entry + offset] into a record and submits it through the absorbed cdecl 0x77A70C.
	/// </summary>
	[Original(0x006B64D8)]
	public static void SubmitSpanRecordFromTable(ushort index, byte[] pointerTable, byte[] source, byte[] offsetCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(pointerTable);
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(offsetCell);
		ArgumentNullException.ThrowIfNull(submit);
		int entry = (int)BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(index * 4));
		int offset = BinaryPrimitives.ReadInt32LittleEndian(offsetCell.AsSpan(0));
		if (entry + offset == 0)
			return;
		byte[] record = new byte[0x24];
		Buffer.BlockCopy(source, entry + offset, record, 0, 0x24);
		submit(record);
	}

	/// <summary>
	/// The 0x006B7688 submit: reads the low word of table[indexA] and table[indexB], builds the
	/// offset-cell + pointer-table sum, skips the 0x7B44BC submit when it is zero (returning
	/// table[indexB]); otherwise the callee receives (sum, table[indexB], word) and its return is returned.
	/// </summary>
	[Original(0x006B7688)]
	public static int SubmitTableWordEntry(byte indexA, byte indexB, ushort wordIndex, int[] table, byte[] pointerTable, byte[] offsetCell, Func<int, int, ushort, int> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(pointerTable);
		ArgumentNullException.ThrowIfNull(offsetCell);
		ArgumentNullException.ThrowIfNull(submit);
		int valueB = table[indexB];
		ushort wordA = (ushort)table[indexA];
		int sum = (int)(BinaryPrimitives.ReadUInt32LittleEndian(offsetCell.AsSpan(0)) + BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(wordIndex * 4)));
		if (sum == 0)
		{
			return valueB;
		}
		return submit(sum, valueB, wordA);
	}

	/// <summary>
	/// The 0x006B7714 record: init-fills a 0x3C-byte record, stores table[indexA..+4] as float32s
	/// (+0xC/+0x10/+0x14/+0x24, byte-wrapped indexes) plus the raw dword at +0x30, hands
	/// (record, indexA) to the 0x661FC8 submit and stores the word at result+0x1C into table[indexB]
	/// when it returns a record; the machine's return is that word (0 when the callee returns null).
	/// </summary>
	[Original(0x006B7714)]
	public static int SubmitSpanRecordFromTable(byte indexA, byte indexB, int[] table, Action<byte[]> initRecord, Func<byte[], int, byte[]?> submitRecord)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(submitRecord);
		byte[] record = new byte[0x3C];
		initRecord(record);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0xC), table[indexA]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x10), table[(byte)(indexA + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x14), table[(byte)(indexA + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x24), table[(byte)(indexA + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)(indexA + 4)]);
		byte[]? result = submitRecord(record, indexA);
		if (result == null)
		{
			return 0;
		}
		int word = BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(0x1C));
		table[indexB] = word;
		return word;
	}

	/// <summary>
	/// The 0x006B7798 twin: byte-identical to 0x006B7714 except the submit callee is 0x6621B0.
	/// </summary>
	[Original(0x006B7798)]
	public static int SubmitSpanRecordFromTableWide(byte indexA, byte indexB, int[] table, Action<byte[]> initRecord, Func<byte[], int, byte[]?> submitRecord)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(submitRecord);
		byte[] record = new byte[0x3C];
		initRecord(record);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0xC), table[indexA]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x10), table[(byte)(indexA + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x14), table[(byte)(indexA + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x24), table[(byte)(indexA + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)(indexA + 4)]);
		byte[]? result = submitRecord(record, indexA);
		if (result == null)
		{
			return 0;
		}
		int word = BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(0x1C));
		table[indexB] = word;
		return word;
	}

	/// <summary>
	/// The 0x006B781C twin: byte-identical to 0x006B7714 except the submit callee is 0x662474.
	/// </summary>
	[Original(0x006B781C)]
	public static int SubmitSpanRecordFromTableAlt(byte indexA, byte indexB, int[] table, Action<byte[]> initRecord, Func<byte[], int, byte[]?> submitRecord)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(submitRecord);
		byte[] record = new byte[0x3C];
		initRecord(record);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0xC), table[indexA]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x10), table[(byte)(indexA + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x14), table[(byte)(indexA + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x24), table[(byte)(indexA + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)(indexA + 4)]);
		byte[]? result = submitRecord(record, indexA);
		if (result == null)
		{
			return 0;
		}
		int word = BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(0x1C));
		table[indexB] = word;
		return word;
	}

	/// <summary>
	/// The 0x006B78A0 record: like 0x006B7714 but table[indexA+4] goes to +0x28 as a float32 and the raw
	/// dword at +0x30 is table[indexA+5]; the submit callee is 0x6625CC (record, indexA).
	/// </summary>
	[Original(0x006B78A0)]
	public static int SubmitSpanRecordExtendedFromTable(byte indexA, byte indexB, int[] table, Action<byte[]> initRecord, Func<byte[], int, byte[]?> submitRecord)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(submitRecord);
		byte[] record = new byte[0x3C];
		initRecord(record);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0xC), table[indexA]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x10), table[(byte)(indexA + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x14), table[(byte)(indexA + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x24), table[(byte)(indexA + 3)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x28), table[(byte)(indexA + 4)]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)(indexA + 5)]);
		byte[]? result = submitRecord(record, indexA);
		if (result == null)
		{
			return 0;
		}
		int word = BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(0x1C));
		table[indexB] = word;
		return word;
	}

	/// <summary>
	/// The 0x006B7930 record: float32 table[indexA..+3] at +0xC/+0x10/+0x14/+0x24, raw table[indexA+4] at +0x30
	/// and float32 table[indexA+5] at +0x28, submitted to 0x6622F4 with the table slot of indexB (not indexA).
	/// </summary>
	[Original(0x006B7930)]
	public static int SubmitSpanRecordExtendedToSlot(byte indexA, byte indexB, int[] table, Action<byte[]> initRecord, Func<byte[], int, byte[]?> submitRecord)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(submitRecord);
		byte[] record = new byte[0x3C];
		initRecord(record);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0xC), table[indexA]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x10), table[(byte)(indexA + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x14), table[(byte)(indexA + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x24), table[(byte)(indexA + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)(indexA + 4)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x28), table[(byte)(indexA + 5)]);
		byte[]? result = submitRecord(record, indexB);
		if (result == null)
		{
			return 0;
		}
		int word = BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(0x1C));
		table[indexB] = word;
		return word;
	}

	/// <summary>
	/// The 0x006B79C4 record: the 0x006B7930 layout submitted to 0x662798 with indexA; a returned record gets
	/// float32 table[indexA+6..+8] at +0xC0/+0xC4/+0xC8 before its +0x1C word lands in table[indexB].
	/// </summary>
	[Original(0x006B79C4)]
	public static int SubmitSpanRecordExtendedWithTriple(byte indexA, byte indexB, int[] table, Action<byte[]> initRecord, Func<byte[], int, byte[]?> submitRecord)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initRecord);
		ArgumentNullException.ThrowIfNull(submitRecord);
		byte[] record = new byte[0x3C];
		initRecord(record);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0xC), table[indexA]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x10), table[(byte)(indexA + 1)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x14), table[(byte)(indexA + 2)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x24), table[(byte)(indexA + 3)]);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), table[(byte)(indexA + 4)]);
		BinaryPrimitives.WriteSingleLittleEndian(record.AsSpan(0x28), table[(byte)(indexA + 5)]);
		byte[]? result = submitRecord(record, indexA);
		if (result == null)
		{
			return 0;
		}
		BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(0xC0), table[(byte)(indexA + 6)]);
		BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(0xC4), table[(byte)(indexA + 7)]);
		BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(0xC8), table[(byte)(indexA + 8)]);
		int word = BinaryPrimitives.ReadUInt16LittleEndian(result.AsSpan(0x1C));
		table[indexB] = word;
		return word;
	}

	/// <summary>
	/// The 0x006B7AA8 store: reads table[source] as a float32 bit pattern and writes its x87 chop
	/// (toward zero, integer indefinite on overflow or NaN) into table[target].
	/// </summary>
	[Original(0x006B7AA8)]
	public static void TruncateTableFloat(byte target, byte source, int[] table)
	{
		ArgumentNullException.ThrowIfNull(table);
		table[target] = PsoBB.Mathematics.FloatingPointMath.TruncateToInt32(BitConverter.Int32BitsToSingle(table[source]));
	}

	/// <summary>
	/// The 0x006B7C5C tangent: divides the float32-rounded sine of the angle global (<c>0xA954D0</c>) by its
	/// cosine and stores the float32 bits in table[low byte of <c>0xA954CC</c>], returning them.
	/// </summary>
	[Original(0x006B7C5C)]
	public static int StoreTableTangent(byte[] indexCell, byte[] angleCell, int[] table)
	{
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(angleCell);
		ArgumentNullException.ThrowIfNull(table);
		int angle = BinaryPrimitives.ReadInt32LittleEndian(angleCell.AsSpan(0));
		float sine = (float)PsoBB.Mathematics.FixedPointTrigonometry.Sine(angle);
		double cosine = PsoBB.Mathematics.FixedPointTrigonometry.Cosine(angle);
		int bits = BitConverter.SingleToInt32Bits((float)(sine / cosine));
		table[indexCell[0]] = bits;
		return bits;
	}

	/// <summary>
	/// The 0x006B7C9C bearing: chops atan2(<c>0xA954D0</c>, <c>0xA954D4</c>) in 65536-per-turn units into
	/// table[low byte of <c>0xA954CC</c>] and returns it.
	/// </summary>
	[Original(0x006B7C9C)]
	public static int StoreTableBearing(byte[] indexCell, byte[] firstCell, byte[] secondCell, int[] table)
	{
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(firstCell);
		ArgumentNullException.ThrowIfNull(secondCell);
		ArgumentNullException.ThrowIfNull(table);
		double first = BinaryPrimitives.ReadSingleLittleEndian(firstCell.AsSpan(0));
		double second = BinaryPrimitives.ReadSingleLittleEndian(secondCell.AsSpan(0));
		int value = PsoBB.Mathematics.FloatingPointMath.TruncateToInt32(Math.Atan2(first, second) * AngleUnitsPerTurn / TwoPiApprox);
		table[indexCell[0]] = value;
		return value;
	}

	/// <summary>
	/// The 0x006B7CEC query: looks up the slot for the full id global (<c>0xA954CC</c>) and, when found,
	/// stores the thiscall 0x691DFC result into table[low byte of <c>0xA954D0</c>]; returns that result, or 0.
	/// </summary>
	[Original(0x006B7CEC)]
	public static int StoreSlotQuery(byte[] idCell, byte[] indexCell, int[] table, Func<int, byte[]?> findSlot, Func<byte[], int> query)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(query);
		byte index = indexCell[0];
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(idCell.AsSpan(0)));
		if (slot is null)
			return 0;
		int value = query(slot);
		table[index] = value;
		return value;
	}

	/// <summary>
	/// The 0x006B7D18 apply: looks up the slot for the low word of table[index] and, when found, stores the
	/// thiscall 0x68FB9C(low bytes of table[index+1..+3], 0) result into table[target]; returns it, or 0.
	/// </summary>
	[Original(0x006B7D18)]
	public static int ApplySlotBytesFromTable(byte index, byte target, int[] table, Func<ushort, byte[]?> findSlot, Func<byte[], int, int, int, int, int> apply)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(apply);
		ushort id = (ushort)table[index];
		byte first = (byte)table[(byte)(index + 1)];
		byte second = (byte)table[(byte)(index + 2)];
		byte third = (byte)table[(byte)(index + 3)];
		byte[]? slot = findSlot(id);
		if (slot is null)
			return 0;
		int value = apply(slot, first, second, third, 0);
		table[target] = value;
		return value;
	}

	/// <summary>
	/// The 0x006B7DCC store: passes the low word of the id global (<c>0xA954CC</c>) to the cdecl 0x6A9F60
	/// and stores its result into table[low byte of <c>0xA954D0</c>], returning it.
	/// </summary>
	[Original(0x006B7DCC)]
	public static int StoreWordIdQueryAtFirst(byte[] idCell, byte[] indexCell, int[] table, Func<int, int> query)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(query);
		byte index = indexCell[0];
		int value = query(BinaryPrimitives.ReadUInt16LittleEndian(idCell.AsSpan(0)));
		table[index] = value;
		return value;
	}

	/// <summary>
	/// The 0x006B7DF0 twin of 0x006B7DCC: the callee is 0x6A9FE8 and the index is the low byte of <c>0xA954D4</c>.
	/// </summary>
	[Original(0x006B7DF0)]
	public static int StoreWordIdQueryAtSecond(byte[] idCell, byte[] indexCell, int[] table, Func<int, int> query)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(query);
		byte index = indexCell[0];
		int value = query(BinaryPrimitives.ReadUInt16LittleEndian(idCell.AsSpan(0)));
		table[index] = value;
		return value;
	}

	/// <summary>
	/// The 0x006B7F04 unpack: looks up the object for the id global (<c>0xA954CC</c>) via 0x5C5528 and has the
	/// thiscall 0x5C425C fill a 12-byte descriptor, spread into table[index..index+11] (bytes 7, 9 and 11
	/// sign-extended, index = the full <c>0xA954D0</c> dword); a missing object stores -1 at table[index].
	/// </summary>
	[Original(0x006B7F04)]
	public static void UnpackDescriptorToTable(byte[] idCell, byte[] indexCell, int[] table, Func<int, byte[]?> findObject, Action<byte[], byte[]> describe)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findObject);
		ArgumentNullException.ThrowIfNull(describe);
		int index = BinaryPrimitives.ReadInt32LittleEndian(indexCell.AsSpan(0));
		byte[]? found = findObject(BinaryPrimitives.ReadInt32LittleEndian(idCell.AsSpan(0)));
		if (found is null)
		{
			table[index] = -1;
			return;
		}
		byte[] descriptor = new byte[0x14];
		describe(found, descriptor);
		for (int k = 0; k < 12; k++)
		{
			table[index + k] = k is 7 or 9 or 11 ? (sbyte)descriptor[k] : descriptor[k];
		}
	}

	/// <summary>
	/// The 0x006B801C descriptor record: looks up the object for the id global (<c>0xA954CC</c>) via 0x5C5528 and,
	/// when found, builds a 28-byte record (0xD6, 7, the low word of the target id <c>0xA9C4F4</c>, the cleared and
	/// then filled 20-byte 0x5C425C descriptor at +4, and the low byte of <c>0xA954D0</c> at +0x18), runs the
	/// thiscall 0x61CDB0 on the item at +4 and submits the record through 0x800518.
	/// </summary>
	[Original(0x006B801C)]
	public static void SubmitDescriptorRecord(byte[] idCell, byte[] indexCell, byte[] targetIdCell, Func<int, byte[]?> findObject, Action<byte[], byte[]> describe, Action<byte[], int> finalizeItem, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findObject);
		ArgumentNullException.ThrowIfNull(describe);
		ArgumentNullException.ThrowIfNull(finalizeItem);
		ArgumentNullException.ThrowIfNull(submit);
		byte low = indexCell[0];
		byte[]? found = findObject(BinaryPrimitives.ReadInt32LittleEndian(idCell.AsSpan(0)));
		if (found is null)
		{
			return;
		}
		byte[] descriptor = new byte[0x14];
		describe(found, descriptor);
		byte[] record = new byte[0x1C];
		record[0] = 0xD6;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0xFFFF);
		record[1] = 7;
		PsoBB.Save.CharacterSaveFixup.ClearItem(record.AsSpan(4, 0x14));
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		descriptor.CopyTo(record, 4);
		record[0x18] = low;
		finalizeItem(record, 4);
		submit(record);
	}

	/// <summary>
	/// The 0x006B80AC cell store: table[index] = the dword global <c>0xA9CD44</c>, index = the full
	/// <c>0xA954CC</c> dword.
	/// </summary>
	[Original(0x006B80AC)]
	public static void StoreCellFromGlobal(byte[] indexCell, byte[] valueCell, int[] table)
	{
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(table);
		table[BinaryPrimitives.ReadInt32LittleEndian(indexCell.AsSpan(0))] = BinaryPrimitives.ReadInt32LittleEndian(valueCell.AsSpan(0));
	}

	/// <summary>
	/// The 0x006B810C dword pair: table[index] = the dword at +0x20 of the target slot's (0x68D5A8 on
	/// <c>0xA9C4F4</c>) +0x2B4 sub-record, or -1 without a slot; table[index+1] (untruncated) = the dword at +0x220
	/// of the 0x6C1BD4(0xFFFF) system record, or -1 when that pointer plus 0x21C wraps to zero.
	/// </summary>
	[Original(0x006B810C)]
	public static void StoreSlotAndSystemDwords(byte index, int[] table, byte[] targetIdCell, Func<int, uint> findSlot, Func<int, uint> getSystemRecord, Func<uint, int> readDword)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(getSystemRecord);
		ArgumentNullException.ThrowIfNull(readDword);
		uint slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		table[index] = slot != 0 ? readDword((uint)readDword(slot + 0x2B4) + 0x20) : -1;
		uint record = getSystemRecord(0xFFFF);
		table[index + 1] = record + 0x21C != 0 ? readDword(record + 0x220) : -1;
	}

	/// <summary>
	/// The 0x006B7FB4 descriptor hand-off: looks up the object for the id global (<c>0xA954CC</c>) via 0x5C5528, has
	/// 0x5C425C fill a 20-byte descriptor, then finds the target slot (0x68D5A8 on <c>0xA9C4F4</c>), runs the thiscall
	/// 0x68EE54(id, 1) on it, normalizes the descriptor with 0x5D2A5C and hands it to 0x68F3CC when the
	/// 0x68EC44 check returns a positive count.
	/// </summary>
	[Original(0x006B7FB4)]
	public static void ApplyDescriptorToTargetSlot(byte[] idCell, byte[] targetIdCell, Func<int, byte[]?> findObject, Action<byte[], byte[]> describe, Func<int, byte[]?> findSlot, Action<byte[], int, int> prepare, Action<byte[]> normalize, Func<byte[], byte[], int> canAccept, Action<byte[], byte[]> accept)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findObject);
		ArgumentNullException.ThrowIfNull(describe);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(prepare);
		ArgumentNullException.ThrowIfNull(normalize);
		ArgumentNullException.ThrowIfNull(canAccept);
		ArgumentNullException.ThrowIfNull(accept);
		int id = BinaryPrimitives.ReadInt32LittleEndian(idCell.AsSpan(0));
		byte[]? found = findObject(id);
		if (found is null)
		{
			return;
		}
		byte[] descriptor = new byte[0x14];
		describe(found, descriptor);
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			return;
		}
		prepare(slot, id, 1);
		normalize(descriptor);
		if (canAccept(slot, descriptor) > 0)
		{
			accept(slot, descriptor);
		}
	}

	/// <summary>
	/// The 0x006B8280 slot word pair: for the slot found by 0x68D5A8 on the full id global (<c>0xA954CC</c>),
	/// table[index] = its dword at +0x3F0 and table[(byte)(index+1)] = the sign-extended word returned by the
	/// thiscall 0x7BA980 on it (index = the low byte of <c>0xA954D0</c>); without a slot both cells get -1.
	/// </summary>
	[Original(0x006B8280)]
	public static void StoreSlotWordPair(byte[] idCell, byte[] indexCell, int[] table, Func<int, byte[]?> findSlot, Func<byte[], int> query)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(query);
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(idCell.AsSpan(0)));
		byte index = indexCell[0];
		if (slot is null)
		{
			table[index] = -1;
			table[(byte)(index + 1)] = -1;
			return;
		}
		table[index] = BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x3F0));
		table[(byte)(index + 1)] = (short)query(slot);
	}

	/// <summary>
	/// The 0x006B8328 pair record: submits the 12-byte record (0xD2, 3, 0xFFFF, the <c>0xA954CC</c> dword,
	/// the <c>0xA954D0</c> dword) through 0x8003E0.
	/// </summary>
	[Original(0x006B8328)]
	public static void SubmitPairRecord(byte[] idCell, byte[] indexCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[12];
		record[0] = 0xD2;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0xFFFF);
		idCell.AsSpan(0, 4).CopyTo(record.AsSpan(4));
		indexCell.AsSpan(0, 4).CopyTo(record.AsSpan(8));
		submit(record);
	}

	/// <summary>
	/// The 0x006B8360 system item match: table[target] = -1, then when the 0x6C1BD4(0xFFFF) system record plus
	/// 0x21C does not wrap to zero, builds a cleared 20-byte item whose bytes 0, 1, 2 and 4 are the low bytes of
	/// table[source..source+3] (byte-wrapped) and stores 1 or 0 by whether the thiscall 0x6C8970 on record+0x21C
	/// finds it.
	/// </summary>
	[Original(0x006B8360)]
	public static void StoreSystemItemMatch(byte source, byte target, int[] table, Func<int, uint> getSystemRecord, Func<uint, byte[], int> findItem)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(getSystemRecord);
		ArgumentNullException.ThrowIfNull(findItem);
		table[target] = -1;
		uint items = getSystemRecord(0xFFFF) + 0x21C;
		if (items == 0)
		{
			return;
		}
		byte[] item = new byte[0x14];
		PsoBB.Save.CharacterSaveFixup.ClearItem(item);
		item[0] = (byte)table[source];
		item[1] = (byte)table[(byte)(source + 1)];
		item[2] = (byte)table[(byte)(source + 2)];
		item[4] = (byte)table[(byte)(source + 3)];
		table[target] = findItem(items, item) != 0 ? 1 : 0;
	}

	/// <summary>
	/// The 0x006B863C area effect: releases the current effect (<c>0xA95480</c>, thiscall 0x7127B0) when set,
	/// creates a new one through 0x73C9CC from the float pair (cell0, cell1) and the float pair
	/// (cell2 * 14 + 20, cell3 * 20 + 14) of the six cells at <c>0xA954CC</c>, stores it, applies cell4 through the
	/// thiscall 0x73CB1C and (cell5, 3) through 0x73CADC, sets the mode global <c>0xA954A0</c> to 4, runs
	/// 0x71802C, 0x718198(target id <c>0xA9C4F4</c>) and 0x717D68, then sets bit 1 of the word at +0x1C of the
	/// object at <c>0xA98478</c> when there is one.
	/// </summary>
	[Original(0x006B863C)]
	public static void SpawnAreaEffect(byte[] cells, uint[] effectCell, int[] modeCell, byte[] targetIdCell, byte[]? owner, Action<uint> release, Func<float[], float[], uint> create, Action<uint, int> applyFirst, Action<uint, int, int> applySecond, Action prepare, Action<int> focus, Action commit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(effectCell);
		ArgumentNullException.ThrowIfNull(modeCell);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(release);
		ArgumentNullException.ThrowIfNull(create);
		ArgumentNullException.ThrowIfNull(applyFirst);
		ArgumentNullException.ThrowIfNull(applySecond);
		ArgumentNullException.ThrowIfNull(prepare);
		ArgumentNullException.ThrowIfNull(focus);
		ArgumentNullException.ThrowIfNull(commit);
		Span<int> cell = stackalloc int[6];
		for (int k = 0; k < 6; k++)
		{
			cell[k] = BinaryPrimitives.ReadInt32LittleEndian(cells.AsSpan(k * 4));
		}
		if (effectCell[0] != 0)
		{
			release(effectCell[0]);
		}
		float[] origin = [(float)cell[0], (float)cell[1]];
		float[] extent = [(float)((double)unchecked(cell[2] * 14) + 20.0), (float)((double)unchecked(cell[3] * 20) + 14.0)];
		uint effect = create(origin, extent);
		effectCell[0] = effect;
		applyFirst(effect, cell[4]);
		applySecond(effectCell[0], cell[5], 3);
		modeCell[0] = 4;
		prepare();
		focus(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		commit();
		if (owner is not null)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(owner.AsSpan(0x1C), (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(owner.AsSpan(0x1C)) | 2));
		}
	}

	/// <summary>
	/// The 0x006B8740 handle select: an id (<c>0xA954CC</c>) below 100 is the handle itself; otherwise the entity
	/// pointers at <c>0xAAD720</c>[start..start+count) (<c>0xAAE168</c>/<c>0xAAE16C</c>) are scanned for a word
	/// handle (+0x1C) below 0x4000 whose +0x3B4 id matches (taken at once when +0x398 is set or the mode global
	/// <c>0xAAFDB8</c> is not 2, else the first is kept) or one at 0x4000 and above whose +0xD4 id matches.
	/// Unless the result is 0xFFFF, 0x7184B4(handle, <c>0xA954D0</c>) and 0x718930(handle) run on its low word.
	/// </summary>
	[Original(0x006B8740)]
	public static void SelectHandleForId(byte[] idCell, byte[] argCell, byte[] rangeCells, IReadOnlyList<byte[]?> entities, byte[] modeCell, Action<int, int> select, Action<int> notify)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(argCell);
		ArgumentNullException.ThrowIfNull(rangeCells);
		ArgumentNullException.ThrowIfNull(entities);
		ArgumentNullException.ThrowIfNull(modeCell);
		ArgumentNullException.ThrowIfNull(select);
		ArgumentNullException.ThrowIfNull(notify);
		int id = BinaryPrimitives.ReadInt32LittleEndian(idCell.AsSpan(0));
		int arg = BinaryPrimitives.ReadInt32LittleEndian(argCell.AsSpan(0));
		int result = id;
		if (id >= 100)
		{
			result = FindHandle(id, rangeCells, entities, BinaryPrimitives.ReadInt32LittleEndian(modeCell.AsSpan(0)));
		}
		if (result == 0xFFFF)
		{
			return;
		}
		int handle = (ushort)result;
		select(handle, arg);
		notify(handle);
	}

	/// <summary>
	/// The 0x006B8834 table-bound area effect: like 0x6B863C, releases the current effect (<c>0xA95480</c>) when
	/// set and creates one through 0x73CBA0 from (cell0, cell1), (cell2 * 14 + 20, cell3 * 20 + 14) and a pointer to
	/// table[cell6] (untruncated), then applies cell4 (0x73CB1C), (cell7, 0x13) (0x73CADC) and cell5 (0x73CCD4)
	/// before storing the new effect; the eight cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B8834)]
	public static void SpawnTableAreaEffect(byte[] cells, uint[] effectCell, Action<uint> release, Func<float[], float[], int, uint> create, Action<uint, int> applyFirst, Action<uint, int, int> applySecond, Action<uint, int> applyThird)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(effectCell);
		ArgumentNullException.ThrowIfNull(release);
		ArgumentNullException.ThrowIfNull(create);
		ArgumentNullException.ThrowIfNull(applyFirst);
		ArgumentNullException.ThrowIfNull(applySecond);
		ArgumentNullException.ThrowIfNull(applyThird);
		Span<int> cell = stackalloc int[8];
		for (int k = 0; k < 8; k++)
		{
			cell[k] = BinaryPrimitives.ReadInt32LittleEndian(cells.AsSpan(k * 4));
		}
		if (effectCell[0] != 0)
		{
			release(effectCell[0]);
		}
		float[] origin = [(float)cell[0], (float)cell[1]];
		float[] extent = [(float)((double)unchecked(cell[2] * 14) + 20.0), (float)((double)unchecked(cell[3] * 20) + 14.0)];
		uint effect = create(origin, extent, cell[6]);
		applyFirst(effect, cell[4]);
		applySecond(effect, cell[7], 0x13);
		applyThird(effect, cell[5]);
		effectCell[0] = effect;
	}

	/// <summary>
	/// The 0x006B8B48 argument push: appends the address of table[index] (table base <c>0xA954B0</c>) to the
	/// argument cells at <c>0xA954CC</c> and bumps the count at <c>0xA954C8</c>.
	/// </summary>
	[Original(0x006B8B48)]
	public static void PushTableCellAddress(byte index, uint tableBase, int[] countCell, uint[] cells)
	{
		ArgumentNullException.ThrowIfNull(countCell);
		ArgumentNullException.ThrowIfNull(cells);
		int count = countCell[0];
		cells[count] = unchecked(tableBase + (uint)index * 4);
		countCell[0] = count + 1;
	}

	/// <summary>
	/// The 0x006B8B70 argument push: appends the address of the dword at a word index into the table at
	/// <c>0xA954AC</c> to the argument cells at <c>0xA954CC</c> and bumps the count at <c>0xA954C8</c>.
	/// </summary>
	[Original(0x006B8B70)]
	public static void PushWordTableAddress(ushort index, uint tableBase, int[] countCell, uint[] cells)
	{
		ArgumentNullException.ThrowIfNull(countCell);
		ArgumentNullException.ThrowIfNull(cells);
		int count = countCell[0];
		cells[count] = unchecked(tableBase + (uint)index * 4);
		countCell[0] = count + 1;
	}

	/// <summary>
	/// The 0x006B8BD4 check store: table[low byte of cell0] = 1 when 0x616A64(word of cell1, cell2) is non-zero,
	/// else 0; the cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B8BD4)]
	public static void StoreCheckResult(byte[] cells, int[] table, Func<int, int, int> check)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(check);
		byte index = cells[0];
		int result = check(BinaryPrimitives.ReadUInt16LittleEndian(cells.AsSpan(4)), BinaryPrimitives.ReadInt32LittleEndian(cells.AsSpan(8)));
		table[index] = result != 0 ? 1 : 0;
	}

	/// <summary>
	/// The 0x006B8C44 record copy: has 0x77E2E0(word of <c>0xA954CC</c>, buffer) fill a 15-dword record and copies
	/// it to table[index..index+14] (index = the low byte of <c>0xA954D0</c>, the run itself untruncated).
	/// </summary>
	[Original(0x006B8C44)]
	public static void CopyRecordToTable(byte[] idCell, byte[] indexCell, int[] table, Action<int, int[]> fill)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(fill);
		byte index = indexCell[0];
		int[] record = new int[15];
		fill(BinaryPrimitives.ReadUInt16LittleEndian(idCell.AsSpan(0)), record);
		record.CopyTo(table, index);
	}

	/// <summary>
	/// The 0x006B8D48 descriptor state: table[low byte of <c>0xA954D0</c>] = 2 when no object answers the id
	/// global (<c>0xA954CC</c>, 0x5C5528); otherwise 0 when the thiscall 0x5D29E4 on its 0x5C425C descriptor is
	/// non-zero, else 1.
	/// </summary>
	[Original(0x006B8D48)]
	public static void StoreDescriptorState(byte[] idCell, byte[] indexCell, int[] table, Func<int, byte[]?> findObject, Action<byte[], byte[]> describe, Func<byte[], int> query)
	{
		ArgumentNullException.ThrowIfNull(idCell);
		ArgumentNullException.ThrowIfNull(indexCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findObject);
		ArgumentNullException.ThrowIfNull(describe);
		ArgumentNullException.ThrowIfNull(query);
		byte index = indexCell[0];
		byte[]? found = findObject(BinaryPrimitives.ReadInt32LittleEndian(idCell.AsSpan(0)));
		int state = 2;
		if (found is not null)
		{
			byte[] descriptor = new byte[0x14];
			describe(found, descriptor);
			state = query(descriptor) != 0 ? 0 : 1;
		}
		table[index] = state;
	}

	private static readonly byte[] PresetIndexTable = BuildPresetIndexTable();

	private static byte[] BuildPresetIndexTable()
	{
		byte[] values = new byte[18 * 4];
		for (int k = 0; k < 18; k++)
		{
			BinaryPrimitives.WriteInt32LittleEndian(values.AsSpan(k * 4), k);
		}
		return values;
	}

	/// <summary>
	/// The 0x006B8D98 preset selector: 0x6B4994 over the identity preset table copied from 0x969820 (0..17), so a
	/// selection up to 0x11 (unsigned) fills the 0x24-byte state block (<c>0xAC9D4C</c>) with -1, the selection,
	/// selection+1 twice and zeros.
	/// </summary>
	[Original(0x006B8D98)]
	public static void SelectPresetEntry(byte[] selectionCell, byte[] stateBlock) => SelectPaletteEntry(selectionCell, PresetIndexTable, stateBlock);

	/// <summary>
	/// The 0x006B8EEC wide cell record: submits through 0x8003E0 a 0x30-byte record (0xD5, 0x0C, the low word of
	/// the target id <c>0xA9C4F4</c>; the low bytes of cells 0..2 at +4 and of cells 3..5 at +0x18; the low words of
	/// cells 6 and 7 at +0x2C and +0x2E) and keeps those two words in the globals <c>0xA95504</c> and
	/// <c>0xA95508</c>; the cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B8EEC)]
	public static void SubmitWideCellRecord(byte[] cells, byte[] targetIdCell, byte[] savedWords, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(savedWords);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[0x30];
		record[0] = 0xD5;
		record[1] = 0x0C;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cells[0];
		record[5] = cells[4];
		record[6] = cells[8];
		record[0x18] = cells[12];
		record[0x19] = cells[16];
		record[0x1A] = cells[20];
		cells.AsSpan(24, 2).CopyTo(record.AsSpan(0x2C));
		cells.AsSpan(28, 2).CopyTo(record.AsSpan(0x2E));
		cells.AsSpan(24, 2).CopyTo(savedWords.AsSpan(0));
		cells.AsSpan(28, 2).CopyTo(savedWords.AsSpan(4));
		submit(record);
	}

	/// <summary>
	/// The 0x006B8FA4 short cell record: submits through 0x8003E0 a 0x1C-byte record (0xD7, 7, the low word of
	/// the target id <c>0xA9C4F4</c>, the low bytes of cells 0..2 at +4, the low words of cells 3 and 4 at +0x18
	/// and +0x1A); the cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B8FA4)]
	public static void SubmitShortCellRecord(byte[] cells, byte[] targetIdCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[0x1C];
		record[0] = 0xD7;
		record[1] = 7;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cells[0];
		record[5] = cells[4];
		record[6] = cells[8];
		cells.AsSpan(12, 2).CopyTo(record.AsSpan(0x18));
		cells.AsSpan(16, 2).CopyTo(record.AsSpan(0x1A));
		submit(record);
	}

	/// <summary>
	/// The 0x006B9018 item pair record: submits through 0x8003E0 a 0x38-byte record (0xD9, byte 1 left unset,
	/// the low word of the target id <c>0xA9C4F4</c>; two cleared items at +4 and +0x18 whose first three bytes
	/// carry cells 0 and 1 high byte first; cells 2 and 3 xored with the target id at +0x2C and +0x30; the low
	/// words of cells 4 and 5 at +0x34 and +0x36); the cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B9018)]
	public static void SubmitItemPairRecord(byte[] cells, byte[] targetIdCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[0x38];
		record[0] = 0xD9;
		PsoBB.Save.CharacterSaveFixup.ClearItem(record.AsSpan(4, 0x14));
		PsoBB.Save.CharacterSaveFixup.ClearItem(record.AsSpan(0x18, 0x14));
		int target = BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0));
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cells[2];
		record[5] = cells[1];
		record[6] = cells[0];
		record[0x18] = cells[6];
		record[0x19] = cells[5];
		record[0x1A] = cells[4];
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x2C), BinaryPrimitives.ReadInt32LittleEndian(cells.AsSpan(8)) ^ target);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x30), BinaryPrimitives.ReadInt32LittleEndian(cells.AsSpan(12)) ^ target);
		cells.AsSpan(16, 2).CopyTo(record.AsSpan(0x34));
		cells.AsSpan(20, 2).CopyTo(record.AsSpan(0x36));
		submit(record);
	}

	/// <summary>
	/// The 0x006B90B8 short record: submits through 0x8003E0 a 12-byte record (0xDE, 2, the low word of the
	/// target id <c>0xA9C4F4</c>, the low bytes of cells 0 and 1, the low words of cells 2 and 3; bytes 10 and 11
	/// left unset); the cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B90B8)]
	public static void SubmitByteWordRecord(byte[] cells, byte[] targetIdCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[12];
		record[0] = 0xDE;
		record[1] = 2;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cells[0];
		record[5] = cells[4];
		cells.AsSpan(8, 2).CopyTo(record.AsSpan(6));
		cells.AsSpan(12, 2).CopyTo(record.AsSpan(8));
		submit(record);
	}

	/// <summary>
	/// The 0x006B9104 short record: submits through 0x8003E0 a 12-byte record (0xE1, 3, the low word of the
	/// target id <c>0xA9C4F4</c>, the low bytes of cells 0..2, a zero byte, the low words of cells 3 and 4); the
	/// cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B9104)]
	public static void SubmitTripleByteRecord(byte[] cells, byte[] targetIdCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[12];
		record[0] = 0xE1;
		record[1] = 3;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cells[0];
		record[5] = cells[4];
		record[6] = cells[8];
		cells.AsSpan(12, 2).CopyTo(record.AsSpan(8));
		cells.AsSpan(16, 2).CopyTo(record.AsSpan(10));
		submit(record);
	}

	/// <summary>
	/// The 0x006B915C slot status record: zeroes the dword at <c>0xA955AC</c> and clears the pending item at
	/// <c>0xA95598</c>, then for the target slot (0x68D5A8 on <c>0xA9C4F4</c>) submits through 0x800518 a 16-byte
	/// record (0xE2, 4, the low word of the target id, the low byte of <c>0xA954CC</c>, the low byte of
	/// <c>0xAAFCA0</c>, the low byte of the thiscall 0x7BA980 on the slot, a zero byte, and the slot's dwords at
	/// +0x38 and +0x40).
	/// </summary>
	[Original(0x006B915C)]
	public static void SubmitSlotStatusRecord(byte[] cellCell, byte[] targetIdCell, byte[] modeCell, byte[] pending, Func<int, byte[]?> findSlot, Func<byte[], int> query, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cellCell);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(modeCell);
		ArgumentNullException.ThrowIfNull(pending);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(query);
		ArgumentNullException.ThrowIfNull(submit);
		BinaryPrimitives.WriteInt32LittleEndian(pending.AsSpan(0x14), 0);
		PsoBB.Save.CharacterSaveFixup.ClearItem(pending.AsSpan(0, 0x14));
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			return;
		}
		byte[] record = new byte[16];
		record[0] = 0xE2;
		record[1] = 4;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cellCell[0];
		record[5] = modeCell[0];
		record[6] = (byte)query(slot);
		slot.AsSpan(0x38, 4).CopyTo(record.AsSpan(8));
		slot.AsSpan(0x40, 4).CopyTo(record.AsSpan(12));
		submit(record);
	}

	/// <summary>
	/// The 0x006B920C pair record: submits through 0x8003E0 a 0x24-byte record (0xD8, 9, the low word of the
	/// target id <c>0xA9C4F4</c>; the low bytes of cells 1..3 at +4; cells 0 and 4 at +0x18 and +0x1C; the low
	/// words of cells 5 and 6 at +0x20 and +0x22); the cells start at <c>0xA954CC</c>.
	/// </summary>
	[Original(0x006B920C)]
	public static void SubmitCellPairRecord(byte[] cells, byte[] targetIdCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[0x24];
		record[0] = 0xD8;
		record[1] = 9;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cells[4];
		record[5] = cells[8];
		record[6] = cells[12];
		cells.AsSpan(0, 4).CopyTo(record.AsSpan(0x18));
		cells.AsSpan(16, 4).CopyTo(record.AsSpan(0x1C));
		cells.AsSpan(20, 2).CopyTo(record.AsSpan(0x20));
		cells.AsSpan(24, 2).CopyTo(record.AsSpan(0x22));
		submit(record);
	}

	/// <summary>
	/// The 0x006B9294 flagged record: <see cref="SubmitFlaggedCellRecord(byte[], byte[], int, Action{byte[]})"/>
	/// with flag 0.
	/// </summary>
	[Original(0x006B9294)]
	public static void SubmitClearedFlagRecord(byte[] cells, byte[] targetIdCell, Action<byte[]> submit) => SubmitFlaggedCellRecord(cells, targetIdCell, 0, submit);

	/// <summary>
	/// The 0x006B932C flagged record: <see cref="SubmitFlaggedCellRecord(byte[], byte[], int, Action{byte[]})"/>
	/// with flag 1.
	/// </summary>
	[Original(0x006B932C)]
	public static void SubmitSetFlagRecord(byte[] cells, byte[] targetIdCell, Action<byte[]> submit) => SubmitFlaggedCellRecord(cells, targetIdCell, 1, submit);

	/// <summary>
	/// Shared body of 0x6B9294 / 0x6B932C: submits through 0x8003E0 a 0x2C-byte record (0xDA, 0x0B, the low word
	/// of the target id <c>0xA9C4F4</c>; the low bytes of cells 1..3 at +4; cells 0, 4 and 5 at +0x18, +0x1C and
	/// +0x20; the flag at +0x24; the low words of cells 6 and 7 at +0x28 and +0x2A).
	/// </summary>
	public static void SubmitFlaggedCellRecord(byte[] cells, byte[] targetIdCell, int flag, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[0x2C];
		record[0] = 0xDA;
		record[1] = 0x0B;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = cells[4];
		record[5] = cells[8];
		record[6] = cells[12];
		cells.AsSpan(0, 4).CopyTo(record.AsSpan(0x18));
		cells.AsSpan(16, 8).CopyTo(record.AsSpan(0x1C));
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x24), flag);
		cells.AsSpan(24, 2).CopyTo(record.AsSpan(0x28));
		cells.AsSpan(28, 2).CopyTo(record.AsSpan(0x2A));
		submit(record);
	}

	/// <summary>
	/// The 0x006B93C4 selection store: copies the <c>0xA954CC</c> dword into the global <c>0x9F766C</c>.
	/// </summary>
	[Original(0x006B93C4)]
	public static void StoreSelectionGlobal(byte[] cell, int[] selection)
	{
		ArgumentNullException.ThrowIfNull(cell);
		ArgumentNullException.ThrowIfNull(selection);
		selection[0] = BinaryPrimitives.ReadInt32LittleEndian(cell.AsSpan(0));
	}

	/// <summary>
	/// The 0x006B941C slot mode record: for the target slot (0x68D5A8 on <c>0xA9C4F4</c>) submits through
	/// 0x800518 a 16-byte record (0xE0, 4, the low word of the target id, the low byte of <c>0xAAFCA0</c>, the low
	/// byte of <c>0xA954CC</c>, the low byte of the thiscall 0x7BA980 on the slot, a zero byte, and the
	/// <c>0xA954D0</c> and <c>0xA954D4</c> dwords).
	/// </summary>
	[Original(0x006B941C)]
	public static void SubmitSlotModeRecord(byte[] cells, byte[] targetIdCell, byte[] modeCell, Func<int, byte[]?> findSlot, Func<byte[], int> query, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(modeCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(query);
		ArgumentNullException.ThrowIfNull(submit);
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			return;
		}
		byte[] record = new byte[16];
		record[0] = 0xE0;
		record[1] = 4;
		record[2] = targetIdCell[0];
		record[3] = targetIdCell[1];
		record[4] = modeCell[0];
		record[6] = (byte)query(slot);
		record[5] = cells[0];
		cells.AsSpan(4, 8).CopyTo(record.AsSpan(8));
		submit(record);
	}

	/// <summary>
	/// The 0x006B96A4 target notify: runs 0x6163A0(value) and then 0x616A2C(low word of the target id
	/// <c>0xA9C4F4</c>, value).
	/// </summary>
	[Original(0x006B96A4)]
	public static void NotifyTargetValue(int value, byte[] targetIdCell, Action<int> first, Action<int, int> second)
	{
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(first);
		ArgumentNullException.ThrowIfNull(second);
		first(value);
		second(BinaryPrimitives.ReadUInt16LittleEndian(targetIdCell.AsSpan(0)), value);
	}

	/// <summary>The 0x006B96C4 scale defaults: stores 1.0, 8.0 and 1.5 to the floats at <c>0xA9558C</c>..<c>0xA95594</c>.</summary>
	[Original(0x006B96C4)]
	public static void StoreDefaultScales(float[] scales)
	{
		ArgumentNullException.ThrowIfNull(scales);
		scales[0] = 1.0f;
		scales[1] = 8.0f;
		scales[2] = 1.5f;
	}

	/// <summary>The 0x006B96E4 text target store: the two arguments go to <c>0xA9550C</c> and the text cursor <c>0xA95510</c>.</summary>
	[Original(0x006B96E4)]
	public static void StoreTextTarget(int buffer, int cursor, int[] bufferCell, int[] cursorCell)
	{
		ArgumentNullException.ThrowIfNull(bufferCell);
		ArgumentNullException.ThrowIfNull(cursorCell);
		bufferCell[0] = buffer;
		cursorCell[0] = cursor;
	}

	/// <summary>
	/// The 0x006B96F8 word store: the low words of cells 0, 1 and 2 (<c>0xA954CC</c>) go to <c>0xA95588</c>,
	/// <c>0xA954FC</c> and <c>0xA95500</c>.
	/// </summary>
	[Original(0x006B96F8)]
	public static void StoreCellWords(byte[] cells, byte[] first, byte[] second, byte[] third)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(first);
		ArgumentNullException.ThrowIfNull(second);
		ArgumentNullException.ThrowIfNull(third);
		cells.AsSpan(0, 2).CopyTo(first);
		cells.AsSpan(4, 2).CopyTo(second);
		cells.AsSpan(8, 2).CopyTo(third);
	}

	/// <summary>
	/// The 0x006B9720 range flags: takes the X, Z and radius integers at table cells <paramref name="origin"/>,
	/// +1 and +2 (byte-wrapped) as floats; for slots 0..3 (0x68D5A8) clears table cell
	/// <paramref name="firstFlag"/>+i (byte-wrapped) and sets it to 1 when the slot's XZ position (+0x38/+0x40)
	/// lies strictly inside the radius (0x78EA50 squared distance below the squared radius).
	/// </summary>
	[Original(0x006B9720)]
	public static void FlagSlotsInRange(byte origin, byte firstFlag, int[] table, Func<int, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		var centre = new Vector3(table[origin], 0f, table[(byte)(origin + 1)]);
		double radius = (float)table[(byte)(origin + 2)];
		for (int i = 0; i < 4; i++)
		{
			int flag = (byte)(firstFlag + i);
			table[flag] = 0;
			byte[]? slot = findSlot(i);
			if (slot is null)
			{
				continue;
			}
			var position = new Vector3(BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x38)), BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x3C)),
				BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(0x40)));
			if (radius * radius > StageCellVisibility.PlanarDistanceSquaredXZ(position, centre))
			{
				table[flag] = 1;
			}
		}
	}

	/// <summary>The 0x006B9870 flag clear: stores 0 to <c>0x9C6094</c>.</summary>
	[Original(0x006B9870)]
	public static void ClearScriptFlag(int[] flag)
	{
		ArgumentNullException.ThrowIfNull(flag);
		flag[0] = 0;
	}

	/// <summary>The 0x006B987C flag set: stores 1 to <c>0x9C6094</c>.</summary>
	[Original(0x006B987C)]
	public static void SetScriptFlag(int[] flag)
	{
		ArgumentNullException.ThrowIfNull(flag);
		flag[0] = 1;
	}

	/// <summary>The 0x006B98E4 state clear: zeroes the eleven dwords at <c>0xA95514</c>.</summary>
	[Original(0x006B98E4)]
	public static void ClearTextState(uint[] state)
	{
		ArgumentNullException.ThrowIfNull(state);
		Array.Clear(state, 0, 11);
	}

	/// <summary>The 0x006B990C handle reset: stores -1 to <c>0xA95F70</c>.</summary>
	[Original(0x006B990C)]
	public static void ResetPrimaryHandle(int[] handle)
	{
		ArgumentNullException.ThrowIfNull(handle);
		handle[0] = -1;
	}

	/// <summary>The 0x006B9924 handle reset: stores -1 to <c>0xA95F64</c>.</summary>
	[Original(0x006B9924)]
	public static void ResetSecondaryHandle(int[] handle)
	{
		ArgumentNullException.ThrowIfNull(handle);
		handle[0] = -1;
	}

	/// <summary>
	/// The 0x006B993C target refresh: for the target slot (0x68D5A8 on the full <c>0xA9C4F4</c> dword) runs the
	/// thiscalls 0x693660 and then 0x68CDA4.
	/// </summary>
	[Original(0x006B993C)]
	public static void RefreshTargetSlot(byte[] targetIdCell, Func<int, byte[]?> findSlot, Action<byte[]> first, Action<byte[]> second)
	{
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(first);
		ArgumentNullException.ThrowIfNull(second);
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		if (slot is null)
		{
			return;
		}
		first(slot);
		second(slot);
	}

	/// <summary>The language suffixes 0x006B9A54 picks for <c>0xA9CD44</c> 0..4 (<c>0x969B68</c>..<c>0x969B88</c>).</summary>
	public static readonly string[] LanguageBinSuffixes = ["_j.bin", "_e.bin", "_g.bin", "_f.bin", "_s.bin"];

	/// <summary>The data suffix at <c>0x969B90</c>.</summary>
	public const string DataSuffix = "_j.dat";

	/// <summary>
	/// The 0x006B9A54 file names: builds (0x78E574) the language .bin name into <c>0xA95604</c> with the suffix
	/// for <paramref name="language"/> (<c>_e.bin</c> outside 0..4), then the <c>_j.dat</c> name into <c>0xA955E4</c>.
	/// </summary>
	[Original(0x006B9A54)]
	public static void BuildLanguageFileNames(int language, string name, byte[] binName, byte[] dataName, Action<byte[], string, string> build)
	{
		ArgumentNullException.ThrowIfNull(binName);
		ArgumentNullException.ThrowIfNull(dataName);
		ArgumentNullException.ThrowIfNull(build);
		build(binName, name, (uint)language < (uint)LanguageBinSuffixes.Length ? LanguageBinSuffixes[language] : LanguageBinSuffixes[1]);
		build(dataName, name, DataSuffix);
	}

	/// <summary>
	/// The 0x006B9B44 notice record: submits through 0x8003E0 a 12-byte record (0x75, 3, bytes 2..3 unset, the
	/// low words of both arguments, the low word of <c>0xA9CD68</c>, a zero word).
	/// </summary>
	[Original(0x006B9B44)]
	public static void SubmitStoredNoticeRecord(int first, int second, byte[] valueCell, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(valueCell);
		SubmitNoticeRecord(first, second, BinaryPrimitives.ReadInt32LittleEndian(valueCell.AsSpan(0)), submit);
	}

	/// <summary>The 0x006B9B84 notice record: as 0x006B9B44 with the third word from the third argument.</summary>
	[Original(0x006B9B84)]
	public static void SubmitNoticeRecord(int first, int second, int third, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[12];
		record[0] = 0x75;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), (ushort)first);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6), (ushort)second);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), (ushort)third);
		submit(record);
	}

	/// <summary>
	/// The 0x006B9BC0 file-name reset: zeroes <c>0xA95624</c>, <c>0xA955E0</c> and the 32-byte names at
	/// <c>0xA95604</c> and <c>0xA955E4</c>.
	/// </summary>
	[Original(0x006B9BC0)]
	public static void ClearFileNames(int[] binState, int[] dataState, byte[] binName, byte[] dataName)
	{
		ArgumentNullException.ThrowIfNull(binState);
		ArgumentNullException.ThrowIfNull(dataState);
		ArgumentNullException.ThrowIfNull(binName);
		ArgumentNullException.ThrowIfNull(dataName);
		binState[0] = 0;
		dataState[0] = 0;
		binName.AsSpan(0, 32).Clear();
		dataName.AsSpan(0, 32).Clear();
	}

	/// <summary>The 0x006BA59C record flag: sets bit 1 of the word at +0x1C of the record at <c>0xA98478</c>, if any.</summary>
	[Original(0x006BA59C)]
	public static void SetRecordUpdateFlag(byte[]? record)
	{
		if (record is null)
		{
			return;
		}
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x1C), (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(0x1C)) | 2));
	}

	/// <summary>The 0x006BB0C0 record flag clear: clears bit 1 of the word at +0x1C of the record at <c>0xA98478</c>, if any.</summary>
	[Original(0x006BB0C0)]
	public static void ClearRecordUpdateFlag(byte[]? record)
	{
		if (record is null)
		{
			return;
		}
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x1C), (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(0x1C)) & 0xFFFD));
	}

	/// <summary>The 0x006BAD94 scale defaults: stores 1.0, 8.0 and 1.5 to the floats at <c>0xA95654</c>..<c>0xA9565C</c>.</summary>
	[Original(0x006BAD94)]
	public static void StoreQuestDefaultScales(float[] scales) => StoreDefaultScales(scales);

	/// <summary>The 0x006BB0AC trace hook: passes 0x40008 and a message to the empty 0x61CDB0, so it has no effect.</summary>
	[Original(0x006BB0AC)]
	public static void TraceQuestState()
	{
	}

	private static int FindHandle(int id, byte[] rangeCells, IReadOnlyList<byte[]?> entities, int mode)
	{
		int start = BinaryPrimitives.ReadInt32LittleEndian(rangeCells.AsSpan(0));
		int end = unchecked(start + BinaryPrimitives.ReadInt32LittleEndian(rangeCells.AsSpan(4)));
		int best = 0xFFFF;
		for (int i = start; i < end; i++)
		{
			byte[]? entity = entities[i];
			if (entity is null)
			{
				continue;
			}
			int handle = BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(0x1C));
			if (handle >= 0x4000)
			{
				if (id == BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0xD4)))
				{
					return handle;
				}
				continue;
			}
			if (id != BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x3B4)))
			{
				continue;
			}
			if (BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x398)) != 0 || mode != 2)
			{
				return handle;
			}
			if (best == 0xFFFF)
			{
				best = handle;
			}
		}
		return best;
	}

	/// <summary>
	/// The 0x006B63A4 ratio block: builds ten float ratios table[index+2k] / table[index+2k+1]
	/// (untruncated pointer indexing) in a 40-byte block and hands it to the absorbed 0x4DEF94
	/// (thiscall, this = the block).
	/// </summary>
	[Original(0x006B63A4)]
	public static void SubmitRatioBlock(byte index, int[] table, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] ratios = new byte[40];
		for (int k = 0; k < 10; k++)
		{
			BinaryPrimitives.WriteSingleLittleEndian(ratios.AsSpan(k * 4), (float)table[index + k * 2] / table[index + k * 2 + 1]);
		}
		submit(ratios);
	}

	/// <summary>
	/// The 0x006B74C8 span config: cells[0..5] mirror the globals 0xA954CC/D0/D4/D8/DC/E0; the
	/// word cell indexes the pointer table (+offset cell) into esi — zero -> discard the loaded
	/// float cell and skip; else the float cell is round-chopped to frame+0x1C and the span callee
	/// receives (esi, a, b, chopped, c, &amp;frame); the callee's return and the frame's first three dwords
	/// land in table[dCell..dCell+3].
	/// </summary>
	[Original(0x006B74C8)]
	public static int SubmitSpanConfig(int[] cells, byte[] pointerTable, byte[] offsetCell, int[] table, Func<int, int, int, int, int, byte[], int> spanCall)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(pointerTable);
		ArgumentNullException.ThrowIfNull(offsetCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(spanCall);
		int a = cells[0];
		int b = cells[1];
		float loaded = System.BitConverter.Int32BitsToSingle(cells[2]);
		int c = cells[3];
		int d = cells[4];
		ushort word = (ushort)cells[5];
		int esi = (int)(BinaryPrimitives.ReadUInt32LittleEndian(offsetCell.AsSpan(0)) + BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(word * 4)));
		byte[] frame = new byte[0x20];
		if (esi == 0)
		{
			return 0;
		}
		int chopped = (int)loaded;
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x1C), chopped);
		int result = spanCall(esi, a, b, chopped, c, frame);
		table[d] = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(0));
		table[d + 1] = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(4));
		table[d + 2] = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(8));
		table[d + 3] = result;
		return result;
	}


	/// <summary>
	/// The 0x006B75A8 variant: the span callee receives (esi, a, b, chopped, c, &amp;frame, 100) with the
	/// same guards, frame round-chop and table[dCell..dCell+3] writeback as 0x006B74C8.
	/// </summary>
	[Original(0x006B75A8)]
	public static int SubmitSpanConfigWide(int[] cells, byte[] pointerTable, byte[] offsetCell, int[] table, Func<int, int, int, int, int, byte[], int, int> spanCall)
	{
		ArgumentNullException.ThrowIfNull(cells);
		ArgumentNullException.ThrowIfNull(pointerTable);
		ArgumentNullException.ThrowIfNull(offsetCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(spanCall);
		int a = cells[0];
		int b = cells[1];
		float loaded = System.BitConverter.Int32BitsToSingle(cells[2]);
		int c = cells[3];
		int d = cells[4];
		ushort word = (ushort)cells[5];
		int esi = (int)(BinaryPrimitives.ReadUInt32LittleEndian(offsetCell.AsSpan(0)) + BinaryPrimitives.ReadUInt32LittleEndian(pointerTable.AsSpan(word * 4)));
		byte[] frame = new byte[0x20];
		if (esi == 0)
		{
			return 0;
		}
		int chopped = (int)loaded;
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(0x1C), chopped);
		int result = spanCall(esi, a, b, chopped, c, frame, 100);
		table[d] = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(0));
		table[d + 1] = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(4));
		table[d + 2] = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(8));
		table[d + 3] = result;
		return result;
	}

	/// <summary>
	/// The 0x006B5CB8 release: resolves table[indexA] through the absorbed 0x68D5A8 — absent ->
	/// table[(byte)(indexB+1)] = 0; then 0x7772BC(slot, table[(byte)(indexA+1)]): non-zero ->
	/// submits a kind-0xC9/2 record carrying the NEGATED table value through the thiscall sink
	/// 0x800518 and table[indexB] = 1; zero -> table[indexB] = 0.
	/// </summary>
	[Original(0x006B5CB8)]
	public static void SubmitNegatedStateSpan(byte indexA, byte indexB, int[] table, Func<int, byte[]?> findSlot, Func<byte[], int, int> releaseSlot, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(releaseSlot);
		ArgumentNullException.ThrowIfNull(submit);
		byte[]? slot = findSlot(table[indexA]);
		if (slot is null)
		{
			table[(byte)(indexB + 1)] = 0;
			return;
		}
		int value = table[(byte)(indexA + 1)];
		if (releaseSlot(slot, value) != 0)
		{
			byte[] record = new byte[8];
			record[0] = 0xC9;
			record[1] = 2;
			BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0xFFFF);
			BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(4), -value);
			submit(record);
			table[indexB] = 1;
			return;
		}
		table[indexB] = 0;
	}

	/// <summary>
	/// The 0x006B4DE4 record: kind 5/3 with 0xFFFF at +2, zeros at +4/+6, the low word of the
	/// value global (<c>0xA954D0</c>) at +8, the low byte of the selection global
	/// (<c>0xA954CC</c>) at +0xA and 1 at +0xB, through the thiscall sink <c>0x8003E0</c>.
	/// </summary>
	[Original(0x006B4DE4)]
	public static void SubmitStateSpanRecord(byte[] selectionCell, byte[] valueCell, Action<byte[]> submit)
	{
		SubmitStateSpanRecordCore(selectionCell, valueCell, 1, submit);
	}

	/// <summary>The 0x006B4E30 variant of the kind 5/3 record with 0 at +0xB.</summary>
	[Original(0x006B4E30)]
	public static void SubmitStateSpanRecordClear(byte[] selectionCell, byte[] valueCell, Action<byte[]> submit)
	{
		SubmitStateSpanRecordCore(selectionCell, valueCell, 0, submit);
	}

	private static void SubmitStateSpanRecordCore(byte[] selectionCell, byte[] valueCell, byte tail, Action<byte[]> submit)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(valueCell);
		ArgumentNullException.ThrowIfNull(submit);
		byte[] record = new byte[12];
		record[0] = 5;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0xFFFF);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), (ushort)BinaryPrimitives.ReadUInt32LittleEndian(valueCell.AsSpan(0)));
		record[0xA] = (byte)BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0));
		record[0xB] = tail;
		submit(record);
	}

	/// <summary>
	/// The 0x006B4F34 float accumulator: resolves table[index] through the absorbed 0x68D5A8
	/// (absent -> no write) and adds (float)table[(byte)(index+1)], table[(byte)(index+2)],
	/// table[(byte)(index+3)] onto the slot floats at +0x6A0/+0x6A4/+0x6A8.
	/// </summary>
	[Original(0x006B4F34)]
	public static void AddTableFloatsToSlotA(byte index, int[] table, Func<int, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		byte[]? slot = findSlot(table[index]);
		if (slot is null)
			return;
		AddSlotFloat(slot, 0x6A0, table[(byte)(index + 1)]);
		AddSlotFloat(slot, 0x6A4, table[(byte)(index + 2)]);
		AddSlotFloat(slot, 0x6A8, table[(byte)(index + 3)]);
	}

	/// <summary>The 0x006B4FA4 variant accumulating onto the slot floats at +0x6AC/+0x6B0/+0x6B4.</summary>
	[Original(0x006B4FA4)]
	public static void AddTableFloatsToSlotB(byte index, int[] table, Func<int, byte[]?> findSlot)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		byte[]? slot = findSlot(table[index]);
		if (slot is null)
			return;
		AddSlotFloat(slot, 0x6AC, table[(byte)(index + 1)]);
		AddSlotFloat(slot, 0x6B0, table[(byte)(index + 2)]);
		AddSlotFloat(slot, 0x6B4, table[(byte)(index + 3)]);
	}

	private static void AddSlotFloat(byte[] slot, int offset, int value)
	{
		BinaryPrimitives.WriteSingleLittleEndian(slot.AsSpan(offset), BinaryPrimitives.ReadSingleLittleEndian(slot.AsSpan(offset)) + value);
	}

	/// <summary>Copies the low byte of the selection global (<c>0xA954CC</c>) into a byte cell (<c>0x006B52EC</c> writes <c>0xA95520</c>).</summary>
	[Original(0x006B52EC)]
	public static void CopySelectionIdByte(byte[] selectionCell, byte[] byteCell)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(byteCell);
		byteCell[0] = (byte)BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0));
	}

	/// <summary>Copies the selection global (<c>0xA954CC</c>) into a dword cell (<c>0x006B5314</c> writes <c>0xA114AC</c>).</summary>
	[Original(0x006B5314)]
	public static void CopySelectionId(byte[] selectionCell, byte[] idCell)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(idCell);
		BinaryPrimitives.WriteUInt32LittleEndian(idCell.AsSpan(0), BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0)));
	}

	/// <summary>Copies the selection global (<c>0xA954CC</c>) into a dword cell (<c>0x006B5320</c> writes <c>0xAAFC94</c>).</summary>
	[Original(0x006B5320)]
	public static void CopySelectionIdAlt(byte[] selectionCell, byte[] idCell)
	{
		CopySelectionId(selectionCell, idCell);
	}

	/// <summary>Sets the gate flag global <c>0xA8FCB4</c> to 1 (<c>0x006B532C</c>).</summary>
	[Original(0x006B532C)]
	public static void SetSlotGateFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 1);
	}

	/// <summary>Clears the gate flag global <c>0xA8FCB4</c> to 0 (<c>0x006B5338</c>).</summary>
	[Original(0x006B5338)]
	public static void ClearSlotGateFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 0);
	}

	/// <summary>Sets the lock flag global <c>0xAAFC90</c> to 1 (<c>0x006B5344</c>).</summary>
	[Original(0x006B5344)]
	public static void SetSlotLockFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 1);
	}

	/// <summary>Clears the lock flag global <c>0xAAFC90</c> to 0 (<c>0x006B5350</c>).</summary>
	[Original(0x006B5350)]
	public static void ClearSlotLockFlag(byte[] cell)
	{
		BinaryPrimitives.WriteInt32LittleEndian(cell.AsSpan(0), 0);
	}

	/// <summary>
	/// The 0x006B536C word-frame query: ctor 0x5D6A3C over a frame pre-filled with the
	/// byte-truncated table[index+1..index+3], then hands (the low word of table[index], frame)
	/// to the absorbed cdecl 0x5CA9C8.
	/// </summary>
	[Original(0x006B536C)]
	public static void SubmitWordFrameQuery(byte index, int[] table, Action<byte[]> initFrame, Action<ushort, byte[]> query)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(query);
		ushort word = (ushort)table[index];
		byte[] frame = new byte[8];
		initFrame(frame);
		frame[0] = (byte)table[(byte)(index + 1)];
		frame[1] = (byte)table[(byte)(index + 2)];
		frame[2] = (byte)table[(byte)(index + 3)];
		query(word, frame);
	}

	/// <summary>Copies the low byte of the selection global (<c>0xA954CC</c>) into a byte cell (<c>0x006B5424</c> writes <c>0xA95526</c>).</summary>
	[Original(0x006B5424)]
	public static void CopySelectionIdByteAlt(byte[] selectionCell, byte[] byteCell)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(byteCell);
		byteCell[0] = (byte)BinaryPrimitives.ReadUInt32LittleEndian(selectionCell.AsSpan(0));
	}

	/// <summary>Clears eight consecutive words in a cell (<c>0x006B5430</c> writes <c>0xA94AD8..0xA94AE6</c>).</summary>
	[Original(0x006B5430)]
	public static void ClearWordSpan(byte[] wordSpan)
	{
		ArgumentNullException.ThrowIfNull(wordSpan);
		wordSpan.AsSpan(0, 16).Clear();
	}

	/// <summary>
	/// The 0x006B54F4 compound query: returns without action unless the word selection global
	/// (<c>0xA954CC</c>) equals the target-id global (0xA9C4F4) and the slot through 0x68D5A8 is
	/// found; then ctor 0x5D6464 over an 8-byte frame with (table[byteCell byte], pointerCell
	/// dword), 0x5D66C0 must return exactly 1, 0x68EC44(slot, frame) must return &gt; 0, and
	/// 0x68F3CC(slot, frame) commits.
	/// </summary>
	[Original(0x006B54F4)]
	public static void SubmitCompoundSlotQuery(byte[] selectionCell, byte[] byteCell, byte[] pointerCell, byte[] targetIdCell, int[] table, Func<ushort, byte[]?> findSlot, Action<byte[], int, int> initFrame, Func<byte[], int> evaluate, Func<byte[], byte[], int> queryFrame, Action<byte[], byte[]> commitFrame)
	{
		ArgumentNullException.ThrowIfNull(selectionCell);
		ArgumentNullException.ThrowIfNull(byteCell);
		ArgumentNullException.ThrowIfNull(pointerCell);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(evaluate);
		ArgumentNullException.ThrowIfNull(queryFrame);
		ArgumentNullException.ThrowIfNull(commitFrame);
		ushort selection = BinaryPrimitives.ReadUInt16LittleEndian(selectionCell.AsSpan(0));
		if (selection != BinaryPrimitives.ReadUInt32LittleEndian(targetIdCell.AsSpan(0)))
			return;
		byte[]? slot = findSlot(selection);
		if (slot is null)
			return;
		byte[] frame = new byte[8];
		initFrame(frame, table[BinaryPrimitives.ReadInt32LittleEndian(byteCell.AsSpan(0))], BinaryPrimitives.ReadInt32LittleEndian(pointerCell.AsSpan(0)));
		if (evaluate(frame) != 1)
			return;
		if (queryFrame(slot, frame) <= 0)
			return;
		commitFrame(slot, frame);
	}

	/// <summary>
	/// The 0x006B5684 byte query: reads a byte through the absorbed 0x6BD288, ctor 0x5D6464 over
	/// an 8-byte frame with it, then 0x4DAA98(&amp;frame) — table[targetIndex] = query returned
	/// non-null ? 1 : 0.
	/// </summary>
	[Original(0x006B5684)]
	public static void SubmitByteQueryWriteback(byte targetIndex, int[] table, Func<byte> readByte, Action<byte[], byte> initFrame, Func<byte[], byte[]?> query)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(readByte);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(query);
		byte[] frame = new byte[8];
		byte value = readByte();
		initFrame(frame, value);
		table[targetIndex] = query(frame) is not null ? 1 : 0;
	}

	/// <summary>
	/// The 0x006B4BF4 query: builds a 6-byte frame (ctor 0x5D6A3C, then byte-truncated
	/// table[targetIndex+3..targetIndex+8]) and returns the id resolved from the word target-id
	/// global (0xA9C4F4) through the absorbed 0x5E3AAC; the frame itself is not passed on.
	/// </summary>
	[Original(0x006B4BF4)]
	public static int SubmitTableBytesForId(byte targetIndex, int[] table, byte[] targetIdCell, Action<byte[]> initFrame, Func<ushort, int> resolveId)
	{
		ArgumentNullException.ThrowIfNull(table);
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(initFrame);
		ArgumentNullException.ThrowIfNull(resolveId);
		byte[] frame = new byte[8];
		initFrame(frame);
		for (int i = 0; i < 6; i++)
		{
			frame[i] = (byte)table[(byte)(targetIndex + 3 + i)];
		}
		return resolveId((ushort)BinaryPrimitives.ReadUInt16LittleEndian(targetIdCell.AsSpan(0)));
	}

	/// <summary>
	/// Resolves the <paramref name="id"/> and <paramref name="targetId"/> slots and reports the
	/// truncated bearing from <paramref name="position"/> to the target slot's +0x38/+0x40 floats
	/// (<c>0x007B3D2C</c>) unless the target slot is missing, the id is zero, or the slot's
	/// +0x750 word is the unset sentinel.
	/// </summary>
	[Original(0x007B3D2C)]
	public static void SubmitFacingRequest(ushort id, float[] position, int arg, ushort targetId, Func<ushort, byte[]?> findSlot, Action<ushort, float[], int> submitFacing)
	{
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(submitFacing);
		ArgumentNullException.ThrowIfNull(position);
		byte[] mine = findSlot(id)!;
		byte[]? target = findSlot(targetId);
		if (target is null || id == 0)
			return;
		if (BinaryPrimitives.ReadUInt16LittleEndian(mine.AsSpan(0x750)) == 0xFFFF)
			return;
		double angle = Math.Atan2(position[0] - BinaryPrimitives.ReadSingleLittleEndian(target.AsSpan(0x38)), position[2] - BinaryPrimitives.ReadSingleLittleEndian(target.AsSpan(0x40)));
		angle = angle * AngleUnitsPerTurn / TwoPiApprox;
		submitFacing(id, position, (int)angle);
	}
}
