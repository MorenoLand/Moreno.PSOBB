"""Batch 249, tag dq: 0x0068EA40..0x0068F7F0, the player bag subcommand senders and handlers.

The functions build or check subcommand records (byte 0 the command, byte 1 the dword count, word 2 the player id) and act on
the native player object (bag at +0xDF4, equipment table at +0xDF8). The player lookup 0x0068D5AC runs for real against the
slot table at 0x00A94254; every other callee outside the range is a logging stub. Records handed to 0x008003E0, 0x00800518
and 0x006A9E70 are logged up to their own dword count (byte 1), since the stub reads a fixed 28 bytes.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, fill, scenario  # noqa: E402

PLAYER = 0x40200000
PLAYER_SIZE = 0xE40
BAG = 0x40210000
STATS = 0x40220000
ITEMS = 0x40230000
VTABLE = 0x40300000
VIRTUAL = 0x40F00000
REC = 0x40100000
DESC = 0x40110000
VEC = 0x40120000
NODE = 0x40130000
SLOTS = 0x00A94254
SERIAL_KEY = 0x00A9C4F4
FLOOR = 0x00AAFCA0
APPLYING = 0x00AAECF0
PLAYER_ID = 3


class CountedRecordStub(Stub):
    """A stub whose ecx record is logged only up to the dword count in its byte 1."""

    def line(self, entry, frame=None):
        text = super().line(entry, frame)
        head, _, data = text.rpartition(" +")
        return head + " +" + data[: 2 * 4 * entry[0x2C + 1]]


class SlotTableStub(Stub):
    """A stub returning the dword of a 64-entry table indexed by the low byte of its first stack argument."""

    def __init__(self, ident, entries, **kw):
        data = b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in (list(entries) + [0] * 64)[:64])
        super().__init__(ident, table=data, **kw)

    def code(self, page):
        body = super().code(page)
        needle = b"\x0f\xb6\x80" + struct.pack("<I", page + 0x280)
        if body.count(needle) != 1:
            raise ValueError("table load not found")
        return body.replace(needle, b"\x8b\x04\x85" + struct.pack("<I", page + 0x280))


def virtual(slot):
    """The fake function address the test vtable holds for a slot."""
    return VIRTUAL + slot * 0x10


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes; cells maps an offset to a dword, ("h", word) or ("b", byte)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def item(index):
    """The address of test item object index."""
    return ITEMS + 0x100 * index


def item_region(index, flags=0, f2=0, f3=0):
    """An item object with the test vtable, the +0xDC flags and the +0xF2/+0xF3 bytes."""
    return (item(index), blob(0x100, {0: VTABLE, 0xDC: flags, 0xF2: ("b", f2), 0xF3: ("b", f3)}, 0x30 + index))


def vtable_region():
    """The test vtable: each used slot points at its own logging stub."""
    return (VTABLE, blob(0x100, {slot: virtual(slot) for slot in (0x44, 0x48, 0x4C, 0x7C, 0x88)}, 0x77))


def slots_region(player=PLAYER):
    """The player slot table read by 0x0068D5AC: slot 3 holds the player, the rest are empty or junk."""
    cells = {4 * k: 0 for k in range(12)}
    cells[4 * PLAYER_ID] = player
    return (SLOTS, blob(0x30, cells))


def player_region(address=PLAYER, state=0, flags328=0, word334=0x8123, word336=0x4567, status=0x00030001, meseta_stats=STATS):
    """The native player object."""
    cells = {0x1C: ("h", PLAYER_ID), 0x2B4: meseta_stats, 0x328: flags328, 0x32C: ("h", state), 0x334: ("h", word334),
             0x336: ("h", word336), 0x33C: status, 0x3EC: 0x11111111, 0xDF4: BAG}
    for k in range(13):
        cells[0xDF8 + 4 * k] = 0x0E000000 + k
    return (address, blob(PLAYER_SIZE, cells, 0x5A))


def record_region(dwords):
    """A source record of dwords at REC."""
    return (REC, blob(0x80, {4 * k: value for k, value in enumerate(dwords)}, 0x66))


def header(command, count, player_id=PLAYER_ID):
    """The first dword of a record."""
    return command | (count << 8) | (player_id << 16)


def stubs(extra, rets=None, slot_items=None):
    """Every logging stub of the range; rets maps an ident to its successive return values (recorded as ret<IDENT>).

    slot_items: the 13 items 0x0069792C returns by slot (recorded as slotItems), in place of a return list.
    """
    rets = dict(rets or {})

    def r(ident):
        values = [v & 0xFFFFFFFF for v in rets.get(ident, [0])]
        if ident in rets:
            extra[f"ret{ident:08X}"] = values
        return values

    def s(ident, **kw):
        return Stub(ident, ret=r(ident), **kw)

    def c(ident, **kw):
        return CountedRecordStub(ident, ret=r(ident), deref=[("ecx", 28)], regs=("ecx",), **kw)

    return [s(0x0068FB8C, regs=("ecx",)), c(0x008003E0), c(0x00800518), s(0x0068DD44, regs=("ecx",)),
            s(0x006A996C, regs=("ecx",), deref=[("ecx", 12)]), s(0x006A9994, regs=("ecx",), deref=[("ecx", 0x80)]),
            s(0x006A99BC, regs=("ecx",), deref=[("ecx", 24)]), c(0x006A9E70),
            s(0x006A6A60, regs=("ecx",), args=1, pop=4), s(0x006A60DC, regs=("ecx",)), (SlotTableStub(0x0069792C, values_of(extra, "slotItems", slot_items), regs=("ecx",), args=1, pop=4)
             if slot_items is not None else s(0x0069792C, regs=("ecx",), args=1, pop=4)),
            s(0x008173B4, regs=("ecx",)), s(0x005C42F4, regs=("ecx",)), s(0x00691468, regs=("ecx",)),
            s(0x007AA4C8, regs=("ecx",), args=1, pop=4), s(0x00770B58, regs=("ecx",), args=1, pop=4),
            s(0x00775270, regs=("ecx",)), s(0x007776F8, regs=("ecx",)), s(0x005D24B0, regs=("ecx",)),
            s(0x006A4E50, regs=("ecx",), args=1, pop=4), s(0x005D6430, regs=("ecx",)), s(0x005C5064, regs=("ecx",)),
            s(0x005D29B0, regs=("ecx",)), s(0x006A6540, regs=("ecx",), args=3, pop=12), s(0x006A6624, regs=("ecx",), args=4, pop=16),
            s(0x006A67F4, regs=("ecx",), args=3, pop=12, deref=[(1, 120)]),
            s(0x006A6930, regs=("ecx",), args=5, pop=20, deref=[(2, 12)]), s(0x0068BE84),
            s(0x00687C98, regs=("ecx",), args=1, pop=4), s(0x007772BC, regs=("ecx",), args=1, pop=4), s(0x006D7FE4, args=4),
            s(0x00770D30, regs=("ecx",), args=1, pop=4), s(0x005E3AAC, args=1), s(0x0061CDB0, regs=("ecx",), deref=[("ecx", 24)]),
            s(0x00779DF0, regs=("ecx",), args=1, pop=4, deref=[("ecx", 24)]), s(0x005C3A80, args=1, deref=[(0, 24)]),
            s(0x00687904, regs=("ecx",), args=1, pop=4),
            s(virtual(0x44), regs=("ecx",), args=1, pop=4), s(virtual(0x48), regs=("ecx",)), s(virtual(0x4C), regs=("ecx",)),
            s(virtual(0x7C), regs=("ecx",)), s(virtual(0x88), regs=("ecx",))]


def values_of(extra, name, items):
    """Records the replayed values of name in the vector and returns them."""
    extra[name] = [v & 0xFFFFFFFF for v in items]
    return extra[name]


def run(read, entry, size, regions, rets=None, ecx=0, stack=(), registers=None, slot_items=None, **extra):
    """One vector with every stub in place."""
    return scenario(read, entry, size, regions, stubs(extra, rets, slot_items), ecx=ecx, stack=stack, registers=registers, **extra)


def unequip_vector(read, validate=1, rid=PLAYER_ID, node=NODE, found=1, slot=5, f2=0, f3=0, equipped=None, flags328=0,
                   mask=0x1234, alive=None, flags=None):
    """One 0x0068EA40 vector; equipped maps a slot to an item index, alive and flags map an item index to its answers."""
    equipped = equipped or {}
    alive, flags = alive or {}, flags or {}
    slot_items = [item(equipped[k]) if k in equipped else 0 for k in range(13)]
    alive_rets = [alive.get(equipped[k], 1) for k in range(13) if k in equipped]
    regions = [record_region([header(0x26, 3, rid), 0x0BADF00D, 0x55]), player_region(flags328=flags328), slots_region(),
               vtable_region(), item_region(0, f2=f2, f3=f3)]
    regions += [item_region(i, flags=flags.get(i, 0)) for i in sorted(set(equipped.values()))]
    rets = {0x006A996C: [validate], 0x006A6A60: [node], 0x006A60DC: [item(0) if found else 0], virtual(0x7C): [slot],
            0x008173B4: alive_rets or [0], 0x00691468: [mask]}
    return run(read, 0x0068EA40, 514, regions, rets, stack=[REC], slot_items=slot_items)


def unequip_vectors(read):
    """The unequip handler: each early exit, both unit re-seat paths, the mask flag, the detach flag combinations and a negative slot."""
    vectors = [unequip_vector(read, validate=0), unequip_vector(read, rid=0xFFFF), unequip_vector(read, rid=5),
               unequip_vector(read, rid=0x0100), unequip_vector(read, node=0), unequip_vector(read, found=0)]
    many = {0: 1, 3: 2, 9: 3, 11: 4, 12: 5}
    flags = {1: 0x0C, 2: 4, 3: 8, 4: 0xFFFFFFFF, 5: 0}
    for f2, f3 in ((0, 0), (1, 0), (0, 1), (1, 1)):
        vectors.append(unequip_vector(read, f2=f2, f3=f3, equipped=many, flags=flags))
    vectors.append(unequip_vector(read, f2=1, f3=1, equipped={10: 1}, flags328=2, slot=0x1234560B))
    vectors.append(unequip_vector(read, equipped=many, flags=flags, alive={1: 0, 4: 0}, flags328=0xFFFFFFFD, slot=0xC))
    vectors.append(unequip_vector(read, equipped=many, flags=flags, flags328=0x00000002, slot=0xFF))
    vectors.append(unequip_vector(read, slot=0x80))
    return vectors


def room_vector(read, valid=1, kind=0, count=3, node=NODE, found=1, limit=10, stacked=3, quantity=7, kind_limit=99):
    """One 0x0068EC44 vector."""
    regions = [player_region(), (BAG, blob(0x40, {0x1C: ("h", count)})), (DESC, blob(0x40, {0: ("b", kind)})), vtable_region(),
               item_region(0)]
    rets = {0x005D24B0: [valid], 0x006A4E50: [node], 0x006A60DC: [item(0) if found else 0], 0x005C5064: [limit],
            virtual(0x88): [stacked], 0x005D29B0: [quantity], 0x005D6430: [kind_limit]}
    return run(read, 0x0068EC44, 179, regions, rets, ecx=PLAYER, stack=[DESC])


def room_vectors(read):
    """The pickup room: invalid descriptors by bag count, kind 4, no stack by bag count, a stack with each comparison outcome."""
    vectors = [room_vector(read, valid=0, count=c) for c in (0x1D, 0x1E, 0x1F, 0xFFFF, 0)]
    vectors += [room_vector(read, kind=4), room_vector(read, kind=4, count=0x30)]
    vectors += [room_vector(read, node=0, count=c) for c in (0x1E, 0x1D, 0x8000)]
    vectors += [room_vector(read, found=0), room_vector(read), room_vector(read, quantity=8), room_vector(read, quantity=6)]
    vectors += [room_vector(read, limit=5, stacked=9, quantity=0xFFFFFFFF), room_vector(read, limit=5, stacked=9, quantity=0xFFFFFFFC),
                room_vector(read, limit=0x7FFFFFFF, stacked=0xFFFFFFFF, quantity=0)]
    return vectors


def zero_page():
    """A region at address zero for the null-player paths (the original reads the id and the bag through it)."""
    return (0, blob(0xE00, {0x1C: ("h", 0x0777), 0xDF4: BAG}, 0x44))


def sender_vectors(read):
    """The record senders 0xCB, 0xCC, 0x29, 0x2A, 0xC0 and the 0xBD appliers: the guard, the state word, a null player and the full path."""
    vectors = []
    cases = [(PLAYER, 1, 0), (PLAYER, 0, 2), (PLAYER, 0, 0), (PLAYER, 0, 0xFFFF), (PLAYER, 0, 0x0102), (0, 0, 0)]
    for player, guard, state in cases:
        regions = [player_region(state=state)] + ([zero_page()] if player == 0 else []) + [(VEC, blob(0x10, {0: 0x3F800000, 4: 0x7FC00000, 8: 0xC2C80000})),
                   (FLOOR, blob(4, {0: 0xABCD0012})), record_region([header(0x30, 5), 1, 2, 0xFFFFFFFF, 0x13572468])]
        rets = {0x0068FB8C: [guard], 0x006A6540: [0x99]}
        vectors.append(run(read, 0x0068ECF8, 104, regions, rets, ecx=player, stack=[0x11111111, 0x22222222, 0x33333333]))
        vectors.append(run(read, 0x0068EDAC, 96, regions, rets, ecx=player, stack=[0x44444444, 0x55555555]))
        vectors.append(run(read, 0x0068EE54, 96, regions, rets, ecx=player, stack=[0x66666666, 0x77777777]))
        vectors.append(run(read, 0x0068F090, 134, regions, rets, ecx=player, stack=[0x88888888, VEC, 0xFFFF1234]))
        vectors.append(run(read, 0x0068F270, 89, regions, rets, ecx=player, stack=[0x99999999, 0xAAAAAAAA]))
        vectors.append(run(read, 0x0068F344, 134, regions, rets, ecx=player, stack=[0xBBBBBBBB, 0x123456CC]))
        vectors.append(run(read, 0x0068F6C4, 135, regions, rets, ecx=player, stack=[REC, 0x8765ABCD, 0xFFFFFF7E]))
    return vectors


def update_vectors(read):
    """The bag update handlers and their pass-through helpers."""
    vectors = []
    base = [player_region(), slots_region(), (BAG, blob(0x40, {}))]
    pair = [header(0xC0, 3), 0x01020304, 0xA0B0C0D0, 0x5555]
    for rid, guard in ((PLAYER_ID, 0), (PLAYER_ID, 7), (0xFFFF, 0), (5, 0), (12, 0)):
        regions = base + [record_region([header(0xC0, 3, rid)] + pair[1:])]
        rets = {0x0068FB8C: [guard], 0x006A6540: [0x42], 0x006A6624: [0x43], 0x006A9E70: [1]}
        vectors.append(run(read, 0x0068ED60, 50, regions, rets, stack=[REC]))
        vectors.append(run(read, 0x0068EE0C, 72, regions, rets, stack=[REC]))
        vectors.append(run(read, 0x0068EEB4, 54, regions, rets, stack=[REC]))
        vectors.append(run(read, 0x0068EEEC, 60, regions, rets, stack=[REC]))
        vectors.append(run(read, 0x0068F2CC, 118, regions, rets, stack=[REC]))
    regions = base + [record_region(pair)]
    for entry, size in ((0x0068EE0C, 72), (0x0068F2CC, 118)):
        vectors.append(run(read, entry, size, regions, {0x006A9E70: [0]}, stack=[REC]))
    for result in (0, 1, 0xFFFFFFFF):
        vectors.append(run(read, 0x0068ED94, 23, base, {0x006A6540: [result]}, ecx=PLAYER, stack=[0x12, 0x34]))
        vectors.append(run(read, 0x0068EF28, 27, base, {0x006A6624: [result]}, ecx=PLAYER, stack=[0x56, 0x78, 0x9A]))
    ids = [0x00010000 + k for k in range(30)]
    for validate, rid, locked, count in ((0, PLAYER_ID, 0, 3), (1, 0xFFFF, 0, 3), (1, PLAYER_ID, 1, 3), (1, PLAYER_ID, 0, 3),
                                         (1, PLAYER_ID, 0, 30), (1, PLAYER_ID, 0, 0)):
        regions = base + [record_region([header(0x29, 0x20, rid), count] + ids)]
        vectors.append(run(read, 0x0068EF44, 307, regions, {0x006A9994: [validate], 0x0068BE84: [locked], 0x006A67F4: [1]}, stack=[REC]))
    for validate, rid, guard, words in ((0, PLAYER_ID, 0, 0x00050002), (1, 9, 0, 0x00050002), (1, PLAYER_ID, 1, 0x00050002),
                                        (1, PLAYER_ID, 0, 0x00050002), (1, PLAYER_ID, 0, 0x80017FFF), (1, PLAYER_ID, 0, 0xFFFF8000)):
        regions = base + [record_region([header(0x2A, 6, rid), words, 0x00C0FFEE, 0x41200000, 0x7FC00000, 0xC1A00000])]
        vectors.append(run(read, 0x0068F118, 181, regions, {0x006A99BC: [validate], 0x0068FB8C: [guard]}, stack=[REC]))
    return vectors


def buy_vectors(read):
    """The shop buy and the meseta add with its 0xC0 broadcast."""
    vectors = []
    for store, quantity, price, paid in ((0, 1, 100, 1), (1, 3, 100, 0), (1, 3, 100, 1), (1, 0x10000, 0x10000, 1), (1, 0xFFFFFFFF, 7, 1)):
        regions = [player_region(), (DESC, blob(0x40, {0x10: price}))]
        rets = {0x00687C98: [store], 0x005D29B0: [quantity], 0x007772BC: [paid]}
        vectors.append(run(read, 0x0068F1D0, 94, regions, rets, ecx=PLAYER, stack=[DESC, 0x1111, 0x2222]))
    for meseta, amount, guard, state in ((999990, 9, 0, 0), (999990, 10, 0, 0), (0, 0xFFFFFFFF, 0, 0), (0x7FFFFFFF, 1, 0, 0),
                                         (0, 999999, 1, 0), (5, 5, 0, 2), (0xFFFFFFFF, 0xF4240, 0, 0)):
        regions = [player_region(state=state), (STATS, blob(0x40, {0x20: meseta}))]
        vectors.append(run(read, 0x0068F230, 64, regions, {0x0068FB8C: [guard]}, ecx=PLAYER, stack=[0xAAAA0001, amount, 0xBBBB0002]))
    return vectors


def pickup_record(byte1=7, flag=0, rid=PLAYER_ID):
    """A 0x2B pickup record: header, a position, a serial and a trailing dword whose byte 1 is the equip flag."""
    return [header(0x2B, byte1, rid), 0x41200000, 0xC1A00000, 0x40000000, 0x00ABCDEF, 0x13579BDF, 2 | (flag << 8)]


def pickup_vectors(read):
    """The pickup broadcasters, the local pickup apply and the field item handler."""
    vectors = []
    globals_ = [(SERIAL_KEY, blob(4, {0: 0x12340021})), (APPLYING, blob(4, {0: 0x5A5A5A5A}))]
    for serial, guard, state in ((0x00ABCDEF, 0, 0), (0xFFFFFFFF, 0, 0), (0xFFFFFFFF, 0, 2), (0x00ABCDEF, 1, 0), (0xFFFFFFFE, 0, 2)):
        regions = [player_region(state=state), slots_region(), record_region([0x41200000, 0xC1A00000, 0x40000000, serial, 0x13579BDF])] + globals_
        rets = {0x0068FB8C: [guard, 0], 0x005E3AAC: [0x00000777], 0x006A9E70: [1], 0x005C3A80: [item(0)], 0x00687904: [1]}
        vectors.append(run(read, 0x0068F3CC, 190, regions, rets, ecx=PLAYER, stack=[REC]))
        vectors.append(run(read, 0x0068F48C, 231, regions, rets, ecx=PLAYER, stack=[REC]))
    for inner_guard, validate, found, taken in ((1, 1, 1, 1), (0, 0, 1, 1), (0, 1, 0, 1), (0, 1, 1, 0)):
        regions = [player_region(), slots_region(), record_region([0x41200000, 0xC1A00000, 0x40000000, 5, 6])] + globals_
        rets = {0x0068FB8C: [0, inner_guard], 0x006A9E70: [validate], 0x005C3A80: [item(0) if found else 0], 0x00687904: [taken]}
        vectors.append(run(read, 0x0068F48C, 231, regions, rets, ecx=PLAYER, stack=[REC]))
    cases = [dict(validate=0), dict(rid=0xFFFF), dict(rid=7), dict(guard=1), dict(byte1=6, flag=1), dict(found=0), dict(taken=0),
             dict(flag=0), dict(flag=1, occupied=1), dict(flag=1), dict(flag=0x80, slot=0x12345602), dict(flag=1, slot=0xFF),
             dict(byte1=5, flag=1), dict(byte1=3, flag=1)]
    for case in cases:
        record = pickup_record(case.get("byte1", 7), case.get("flag", 0), case.get("rid", PLAYER_ID))
        regions = [player_region(status=0xFFFFFFFF if case.get("slot") == 0xFF else 0x00030001), slots_region(), record_region(record),
                   vtable_region(), item_region(0)]
        rets = {0x006A9E70: [case.get("validate", 1)], 0x0068FB8C: [case.get("guard", 0)], 0x005C3A80: [item(0) if case.get("found", 1) else 0],
                0x00687904: [case.get("taken", 1)], virtual(0x7C): [case.get("slot", 4)], 0x0069792C: [case.get("occupied", 0) and item(1)]}
        vectors.append(run(read, 0x0068F578, 331, regions, rets, registers={"eax": REC}, record=REC))
    for rid, guard, found in ((PLAYER_ID, 0, 1), (PLAYER_ID, 0, 0), (PLAYER_ID, 1, 1), (0xFFFF, 0, 1), (11, 0, 1)):
        regions = [player_region(), slots_region(), record_region([header(0xBE, 7, rid), 1, 2, 3, 4, 5, 6])]
        rets = {0x0068FB8C: [guard], 0x005C3A80: [item(0) if found else 0], 0x00687904: [1]}
        vectors.append(run(read, 0x0068F74C, 163, regions, rets, stack=[REC]))
    return vectors


def generate(read):
    """Write the fixtures."""
    write("0068EA40_player_bag_unequip.json", unequip_vectors(read))
    write("0068EC44_player_bag_room.json", room_vectors(read))
    write("0068ECF8_player_bag_senders.json", sender_vectors(read))
    write("0068ED60_player_bag_updates.json", update_vectors(read))
    write("0068F1D0_player_bag_buy.json", buy_vectors(read))
    write("0068F3CC_player_bag_pickup.json", pickup_vectors(read))
