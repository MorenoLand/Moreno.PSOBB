"""Batch 249, tag dp: 0x0068DD44..0x0068EA40, the equipment-slot synchronisation routines of the player character.

Callees outside the range are logging stubs; the functions inside the range run for real (0x68DE54 and 0x68DFD8 run 0x68DD44
and 0x68DEB8 for real). The slot objects' virtual methods (+0x44, +0x48, +0x4C, +0x5C, +0x7C) go through a synthetic vtable in
test memory, whose entries are stubbed. Callees that take their arguments in registers (0x68D5AC, 0x691210) log eax as the first
argument. The x87 control word is the 53-bit one the original runs with; every float vector stays on quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
import vectors_low  # noqa: E402
from vectors_low import Stub, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
PLAYER = 0x40200000
SLOTS = 0x40210000
VTABLE = 0x40700000
STAT_SRC = 0x40300000
ITEM_SRC = 0x40310000
UNIT_SRC = 0x40320000
CLASS_REC = 0x40330000
OUT = 0x40500000
RECORD = 0x40400000
INVENTORY = 0x40610000
DATA = 0x40800000
TARGET = 0x40900000
BATTLE_RULES = 0x00A94290

V_RELEASE, V_PREPARE, V_RESTORE, V_STATS, V_SLOT = 0x40F00480, 0x40F004C0, 0x40F00440, 0x40F00500, 0x40F00540
VTABLE_ENTRIES = {0x44: V_RESTORE, 0x48: V_RELEASE, 0x4C: V_PREPARE, 0x5C: V_STATS, 0x7C: V_SLOT}


class ClampStub(Stub):
    """A logging stub whose return table repeats its last entry for every call past the sixteenth."""

    def code(self, page):
        """Return the stub page with the return index clamped to 15."""
        data = super().code(page)
        body, rest = data[:0x380], data[0x380:]
        marker = b"\x8b\x15" + struct.pack("<I", page + 0x3C0)
        index = body.index(marker) + len(marker)
        body = body[:index] + b"\x83\xfa\x0f\x76\x05\xba\x0f\x00\x00\x00" + body[index:]
        if body[0x380:].strip(b"\xcc"):
            raise ValueError("stub body too long")
        return body[:0x380] + rest


class EaxStub(ClampStub):
    """A stub that also logs eax, as the first stack argument (for callees that take a register argument)."""

    def code(self, page):
        """Return the stub page with a store of eax into the first logged argument."""
        data = super().code(page)
        body, rest = data[:0x380], data[0x380:]
        scratch = page + 0x3E0
        marker = b"\xff\x05" + struct.pack("<I", vectors_low.LOG_COUNT)
        index = body.index(marker)
        inject = b"\x8b\x35" + struct.pack("<I", scratch) + b"\x89\x70\x0c"
        body = b"\xa3" + struct.pack("<I", scratch) + body[:index] + inject + body[index:]
        if body[0x380:].strip(b"\xcc"):
            raise ValueError("stub body too long")
        return body[:0x380] + rest


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body with (offset: value) cells; ("h", v) is a word, ("b", v) a byte, anything else a dword."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def pattern(size, seed):
    """A deterministic non-uniform body."""
    return bytes((i * 7 + seed) & 0xFF for i in range(size))


def with_words(body, words):
    """body with (offset: signed or unsigned word) cells."""
    data = bytearray(body)
    for offset, value in words.items():
        struct.pack_into("<H", data, offset, value & 0xFFFF)
    return bytes(data)


def slot_object(address, ident=0x1111, flags=0, f2=0, f3=0):
    """A slot object with the shared synthetic vtable."""
    return (address, blob(0x100, {0: VTABLE, 0xD8: ident, 0xDC: flags, 0xF2: ("b", f2), 0xF3: ("b", f3)}))


def vtable_region():
    """The synthetic slot vtable."""
    return (VTABLE, blob(0x100, {offset: address for offset, address in VTABLE_ENTRIES.items()}))


def player(status=1, ident=0x0007, slots=None, extra=None, scale1=0.5, scale2=0.25, flags=0):
    """The player object: id, status, the scalars, the three stat source pointers, the inventory and the slot table."""
    cells = {0x1C: ("h", ident), 0x32C: ("h", status), 0x278: scale1, 0x284: scale2, 0x2B4: STAT_SRC, 0x31C: ITEM_SRC, 0x320: UNIT_SRC,
             0xDF4: INVENTORY, 0x328: flags, 0x334: ("h", 0x0123), 0x336: ("h", 0x0456)}
    table = slots or {}
    for index in range(13):
        cells[0xDF8 + 4 * index] = table.get(index, 0)
    cells.update(extra or {})
    return (PLAYER, blob(0xE40, cells))


def record_region(op, sub, ident=0x0003, first=0x00001234, second=0x00005678, address=RECORD):
    """A 12-byte record."""
    return (address, blob(0x20, {0: ("b", op), 1: ("b", sub), 2: ("h", ident), 4: first, 8: second}))


def make_stub(ident, rets):
    """The logging stub of one callee outside the range."""
    ret = rets.get(ident, [0])
    table = {
        0x0069792C: lambda: ClampStub(ident, regs=("ecx",), args=1, pop=4, ret=ret),
        0x005C4214: lambda: ClampStub(ident, regs=("ecx",), args=2, pop=8, ret=ret),
        0x008003E0: lambda: ClampStub(ident, regs=("ecx",), deref=[("ecx", 12)], ret=ret),
        0x006A9E70: lambda: ClampStub(ident, regs=("ecx",), deref=[("ecx", 12)], ret=ret),
        0x0068D5AC: lambda: EaxStub(ident, args=1, ret=ret),
        0x006A6A60: lambda: ClampStub(ident, regs=("ecx",), args=1, pop=4, ret=ret),
        0x006A60DC: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        0x005C507C: lambda: ClampStub(ident, regs=("ecx",), args=1, pop=4, ret=ret),
        0x00687C48: lambda: ClampStub(ident, ret=ret),
        0x006A8ECC: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        0x006A8EDC: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        0x006A996C: lambda: ClampStub(ident, regs=("ecx",), deref=[("ecx", 12)], ret=ret),
        0x00691210: lambda: EaxStub(ident, regs=("ecx", "edx"), args=1, ret=ret),
        0x005D330C: lambda: ClampStub(ident, regs=("ecx",), args=5, pop=0x14, deref=[("ecx", 12), (1, 0x30), (2, 0x20), (3, 0x24)], ret=ret),
        0x006AC458: lambda: ClampStub(ident, args=1, ret=ret),
        0x007A8F0C: lambda: ClampStub(ident, args=3, ret=ret),
        V_STATS: lambda: ClampStub(ident, regs=("ecx",), args=3, pop=0xC, deref=[(0, 0x30), (1, 0x20), (2, 0x24)], ret=ret),
        V_SLOT: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        V_PREPARE: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        V_RELEASE: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        V_RESTORE: lambda: ClampStub(ident, regs=("ecx",), args=1, pop=4, ret=ret),
        0x00691468: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        0x007AA4C8: lambda: ClampStub(ident, regs=("ecx",), args=1, pop=4, ret=ret),
        0x008173B4: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        0x005C42F4: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        0x00770B58: lambda: ClampStub(ident, regs=("ecx",), args=1, pop=4, ret=ret),
        0x00775270: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
        0x007776F8: lambda: ClampStub(ident, regs=("ecx",), ret=ret),
    }
    return table[ident]()


def combine_stub(fill):
    """The 0x69807C stub, which writes fill (five dwords) through its output pointer."""
    return Stub(0x0069807C, args=5, deref=[(2, 0x24), (3, 0x30), (4, 0x20)], fills=[(0, fill)])


def run(entry, size, regions, idents, rets=None, ecx=PLAYER, stack=(), fill=None):
    """One scenario; every stub's return list (and the 0x69807C fill) is kept for the replay."""
    rets = rets or {}
    stubs = [make_stub(ident, rets) for ident in idents]
    extra = {}
    for ident in idents:
        if ident in rets:
            extra["ret%08X" % ident] = [v & 0xFFFFFFFF for v in (rets[ident] + [rets[ident][-1]] * 16)[:16]]
    if fill is not None:
        stubs.append(combine_stub(fill))
        extra["fill"] = list(struct.unpack("<5I", fill))
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


IMAGE = {}


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0068DD44_equip_slot_notices.json", notice_vectors())
    write("0068DDB4_equip_slot_records.json", record_vectors())
    write("0068E030_equip_slot_stats.json", stat_vectors())
    write("0068E8A8_equip_slot_release.json", release_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# 0x68DD44, 0x68DE54, 0x68DEB8, 0x68DFD8.

NOTICE_STUBS = [0x0069792C, 0x005C4214, 0x008003E0]
CHECK_STUBS = [0x00687C48, 0x006A8ECC, 0x006A8EDC, 0x006A6A60, 0x006A60DC]


def notice_vectors():
    """Batch 249: the slot-6 release notice, the equip and unequip broadcasts and the battle-rule gate."""
    vectors = []
    slot_a = SLOTS
    data_a = DATA
    slot_regions = [slot_object(slot_a, ident=0xCAFE0001)]

    def release(status, rets, regions=None):
        return run(0x0068DD44, 112, [player(status=status)] + slot_regions + (regions or []), NOTICE_STUBS, rets)

    vectors.append(release(1, {0x0069792C: [0]}))
    vectors.append(release(1, {0x0069792C: [slot_a], 0x005C4214: [1]}))
    vectors.append(release(1, {0x0069792C: [slot_a], 0x005C4214: [0xFFFF0000]}))
    vectors.append(release(2, {0x0069792C: [slot_a], 0x005C4214: [0]}))
    vectors.append(release(1, {0x0069792C: [slot_a], 0x005C4214: [0], 0x008003E0: [0x1234ABCD]}))
    vectors.append(release(0xFFFE, {0x0069792C: [slot_a], 0x005C4214: [0], 0x008003E0: [0xFFFFFFFF]}))

    def gate(item, rets, status=1, regions=None, ecx=PLAYER):
        return run(0x0068DEB8, 154, [player(status=status)] + (regions or []), CHECK_STUBS, rets,
                   stack=(item,), ecx=ecx)

    def data_region(f2):
        return [(data_a, blob(0x100, {0xF2: ("b", f2)}))]

    vectors.append(gate(0x11, {0x00687C48: [0]}))
    node = 0x40A00000
    vectors.append(gate(0x11, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [0]}, regions=data_region(0)))
    vectors.append(gate(0x11, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [node], 0x006A60DC: [0]}, regions=data_region(0)))
    vectors.append(gate(0x11, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [node], 0x006A60DC: [data_a]}, regions=data_region(0)))
    vectors.append(gate(0x11, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [node], 0x006A60DC: [data_a], 0x006A8EDC: [0]}, regions=data_region(3)))
    vectors.append(gate(0x11, {0x00687C48: [1], 0x006A8ECC: [0x102], 0x006A6A60: [node], 0x006A60DC: [data_a], 0x006A8EDC: [0x101]}, regions=data_region(3)))
    vectors.append(gate(0x12, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [node, 0], 0x006A60DC: [data_a], 0x006A8EDC: [1]}, regions=data_region(1)))
    vectors.append(gate(0x12, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [node, node], 0x006A60DC: [data_a, 0], 0x006A8EDC: [1]}, regions=data_region(1)))
    vectors.append(gate(0x12, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [node, node], 0x006A60DC: [data_a, data_a], 0x006A8EDC: [1]}, regions=data_region(2)))
    vectors.append(gate(0x12, {0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [node, node], 0x006A60DC: [data_a, data_a], 0x006A8EDC: [1]}, regions=data_region(1)))
    vectors.append(gate(0x13, {0x00687C48: [1], 0x006A8ECC: [1], 0x006A6A60: [0], 0x006A8EDC: [1]}, regions=data_region(1)))
    vectors.append(gate(0x13, {0x00687C48: [1], 0x006A8ECC: [3], 0x006A6A60: [node], 0x006A60DC: [0], 0x006A8EDC: [1]}, regions=data_region(1)))
    vectors.append(gate(0x13, {0x00687C48: [1], 0x006A8ECC: [1], 0x006A6A60: [node], 0x006A60DC: [data_a], 0x006A8EDC: [1]}, regions=data_region(2)))
    vectors.append(gate(0x13, {0x00687C48: [1], 0x006A8ECC: [1], 0x006A6A60: [node], 0x006A60DC: [data_a], 0x006A8EDC: [2]}, regions=data_region(2)))
    vectors.append(gate(0x13, {0x00687C48: [1], 0x006A8ECC: [4], 0x006A6A60: [node], 0x006A60DC: [data_a], 0x006A8EDC: [1]}, regions=data_region(5)))

    def equip(rets, status=1, stack=(0x4455, 0x6677)):
        regions = [player(status=status)] + slot_regions + data_region(1)
        return run(0x0068DE54, 100, regions, NOTICE_STUBS + CHECK_STUBS, rets, stack=stack)

    vectors.append(equip({0x00687C48: [1], 0x006A8ECC: [2], 0x006A6A60: [0]}))
    vectors.append(equip({0x00687C48: [0]}, status=2))
    vectors.append(equip({0x00687C48: [0], 0x0069792C: [0], 0x008003E0: [0x55]}))
    vectors.append(equip({0x00687C48: [0], 0x0069792C: [slot_a], 0x005C4214: [3]}))
    vectors.append(equip({0x00687C48: [0], 0x0069792C: [slot_a], 0x005C4214: [0], 0x008003E0: [0x11, 0x22]}))
    vectors.append(equip({0x00687C48: [0], 0x0069792C: [slot_a], 0x005C4214: [0]}, stack=(0xFFFFFFFF, 0)))

    def unequip(rets, status=1, stack=(0x8899,)):
        return run(0x0068DFD8, 85, [player(status=status)] + slot_regions, NOTICE_STUBS, rets, stack=stack)

    vectors.append(unequip({}, status=2))
    vectors.append(unequip({0x0069792C: [0], 0x008003E0: [0x77]}))
    vectors.append(unequip({0x0069792C: [slot_a], 0x005C4214: [1]}))
    vectors.append(unequip({0x0069792C: [slot_a], 0x005C4214: [0], 0x008003E0: [0x33, 0x44]}))
    vectors.append(unequip({0x0069792C: [slot_a], 0x005C4214: [0]}, status=0xFFFE, stack=(0,)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# 0x68DDB4, 0x68DF54.

def record_vectors():
    """Batch 249: the item-pair record handler and the equip record handler."""
    vectors = []
    node, data = 0x40A00000, 0x40A10000
    target_region = (TARGET, blob(0xE40, {0xDF4: INVENTORY}))
    ids = [0x006A9E70, 0x0068D5AC, 0x006A6A60, 0x006A60DC, 0x005C507C]

    def pair(rets, ident=0x0003, first=0x00001234, second=0x00005678):
        return run(0x0068DDB4, 157, [record_region(0x11, 0x22, ident, first, second), target_region], ids, rets, stack=(RECORD,))

    vectors.append(pair({0x006A9E70: [0]}))
    vectors.append(pair({0x006A9E70: [5], 0x0068D5AC: [0]}))
    vectors.append(pair({0x006A9E70: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [0]}))
    vectors.append(pair({0x006A9E70: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [node], 0x006A60DC: [0]}))
    vectors.append(pair({0x006A9E70: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [node, 0], 0x006A60DC: [data]}))
    vectors.append(pair({0x006A9E70: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [node, node + 0x10], 0x006A60DC: [data, 0]}))
    vectors.append(pair({0x006A9E70: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [node, node + 0x10], 0x006A60DC: [data, data + 0x20]}, ident=0xFFFF))
    vectors.append(pair({0x006A9E70: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [node, node + 0x10], 0x006A60DC: [data, data + 0x20]}, ident=0x000B, first=0xFFFFFFFF, second=0))

    ids2 = [0x006A996C, 0x0068D5AC, 0x006A6A60, 0x006A60DC, 0x00691210]

    def equip(rets, ident=0x0003, first=0x00001234, second=0x00005678):
        return run(0x0068DF54, 131, [record_region(0x25, 0x03, ident, first, second), target_region], ids2, rets, stack=(RECORD,))

    vectors.append(equip({0x006A996C: [0]}))
    vectors.append(equip({0x006A996C: [3], 0x0068D5AC: [0]}))
    vectors.append(equip({0x006A996C: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [0]}))
    vectors.append(equip({0x006A996C: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [node], 0x006A60DC: [0]}))
    vectors.append(equip({0x006A996C: [1], 0x0068D5AC: [TARGET], 0x006A6A60: [node], 0x006A60DC: [data]}))
    vectors.append(equip({0x006A996C: [0x100], 0x0068D5AC: [TARGET], 0x006A6A60: [node], 0x006A60DC: [data]}, ident=0xFFFF, first=0, second=0x80000000))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# 0x68E030, 0x68E4E8.

STATS_IDS = [0x0069792C, 0x005D330C, 0x006AC458, 0x007A8F0C, V_STATS]


def fill_words(*words):
    """Five dwords for the 0x69807C stub: the first ten words of the 22-byte result."""
    values = list(words) + [0] * (10 - len(words))
    return struct.pack("<10H", *[v & 0xFFFF for v in values])


def source_regions(stat=None, item=None, unit=None, class_words=None):
    """The three source blocks the player points at, and the class record."""
    return [(STAT_SRC, with_words(pattern(0x40, 0x11), stat or {})), (ITEM_SRC, with_words(pattern(0x40, 0x23), item or {})),
            (UNIT_SRC, with_words(pattern(0x40, 0x35), unit or {})), (CLASS_REC, with_words(pattern(0x40, 0x47), class_words or {})),
            (OUT, pattern(0x20, 0x59))]


def clamp_rets(*values):
    """Six clamp results, padded."""
    return list(values)


def stat_vectors():
    """Batch 249: the effective stat builders of a record and of an inventory item."""
    vectors = []
    slot_a, slot_b, slot_c = SLOTS, SLOTS + 0x1000, SLOTS + 0x2000

    def by_record(kind, sub, rets=None, out=OUT, record=True, stat=None, item=None, unit=None, scale1=0.5, scale2=0.25, objects=None, fill=None,
                  stack_record=RECORD):
        regions = [player(scale1=scale1, scale2=scale2), record_region(kind, sub), vtable_region()] + (objects if objects is not None else []) \
            + source_regions(stat, item, unit)
        rets = dict(rets or {})
        rets.setdefault(0x006AC458, [CLASS_REC])
        rets.setdefault(0x007A8F0C, [0x11, 0x22, 0x33, 0x44, 0x55, 0x66])
        return run(0x0068E030, 1208, regions, STATS_IDS, rets, stack=(out, stack_record if record else 0), fill=fill or fill_words(0x1111, 0x0064, 0x2222, 0x3333, 0x4444))

    plain = [slot_object(slot_a), slot_object(slot_b), slot_object(slot_c)]
    vectors.append(by_record(0, 0, out=0))
    vectors.append(by_record(0, 0, record=False))
    vectors.append(by_record(0, 0, rets={0x0069792C: [0]}))
    vectors.append(by_record(0, 0, rets={0x0069792C: [slot_a]}, objects=[slot_object(slot_a, f2=0, f3=0)]))
    vectors.append(by_record(0, 0, rets={0x0069792C: [slot_a]}, objects=[slot_object(slot_a, f2=1, f3=0)]))
    vectors.append(by_record(0, 0, rets={0x0069792C: [slot_a]}, objects=[slot_object(slot_a, f2=2, f3=1)]))
    vectors.append(by_record(0, 0, rets={0x0069792C: [slot_a, slot_b, 0, slot_c, slot_a]}, objects=[slot_object(slot_a, f2=1, f3=1), slot_object(slot_b), slot_object(slot_c)]))
    vectors.append(by_record(1, 1, rets={0x0069792C: [slot_b]}, objects=plain))
    vectors.append(by_record(1, 2, rets={0x0069792C: [slot_c]}, objects=plain))
    vectors.append(by_record(1, 3, rets={0x0069792C: [slot_c]}, objects=plain))
    vectors.append(by_record(1, 0, rets={0x0069792C: [slot_c]}, objects=plain))
    vectors.append(by_record(2, 0, rets={0x0069792C: [slot_a]}, objects=plain))
    vectors.append(by_record(3, 1, rets={0x0069792C: [slot_a]}, objects=plain))
    vectors.append(by_record(0xFF, 1, rets={0x0069792C: [slot_a]}, objects=plain))
    # Scale and rounding variations with the slot path off.
    vectors.append(by_record(3, 0, stat={0: 100, 2: 7}, item={0: 50, 2: 80}, scale1=0.5, scale2=0.25))
    vectors.append(by_record(3, 0, stat={0: -100, 2: 7}, item={0: -50, 2: 30}, scale1=-1.5, scale2=-2.0, fill=fill_words(0, 0x8000)))
    vectors.append(by_record(3, 0, stat={0: 0x7FFF}, item={0: 0x7FFF, 2: 0}, scale1=3.0e9, scale2=3.0e9, fill=fill_words(0, 0x7FFF)))
    vectors.append(by_record(3, 0, stat={0: 0x1234}, item={0: 0x7FFF, 2: 0xFFFF}, scale1=NAN, scale2=NAN, fill=fill_words(0, 5)))
    vectors.append(by_record(3, 0, stat={0: 9}, item={0: 3, 2: 0x8001}, scale1=0.1, scale2=-0.1, fill=fill_words(0, -7)))
    vectors.append(by_record(3, 0, stat={0: 0x8000}, item={0: 0x8000, 2: 0x7FFF}, scale1=1.0e-3, scale2=1.0e9, fill=fill_words(0, 0x4000)))
    vectors.append(by_record(3, 0, rets={0x007A8F0C: [0xFFFF8001, 0x10000, 7, -2, 0x12345678, 0]}, stat={0: 11}, item={0: 12, 2: 13}))

    def by_item(item_id, rets, flags=0, slot_regions=None, out=OUT, scale1=0.5, scale2=0.25, stat=None, item=None, unit=None, fill=None, ecx=PLAYER):
        data_obj = (DATA, blob(0x100, {0: VTABLE, 0xDC: flags, 0xF2: ("b", 1), 0xF3: ("b", 1)}))
        regions = [player(scale1=scale1, scale2=scale2), vtable_region(), data_obj] + (slot_regions or []) + source_regions(stat, item, unit)
        rets = dict(rets)
        rets.setdefault(0x006AC458, [CLASS_REC])
        ids = [0x006A6A60, 0x006A60DC, 0x0069792C, V_SLOT, V_STATS]
        return run(0x0068E4E8, 958, regions, ids, rets, stack=(out, item_id), fill=fill or fill_words(0x0101, 0x0064, 0x2222, 0x3333, 0x4444))

    node = 0x40A00000
    both = 0xC
    vectors.append(by_item(0x77, {0x006A6A60: [0]}))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [0]}))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], V_SLOT: [3], 0x0069792C: [0]}, flags=0))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], V_SLOT: [3], 0x0069792C: [0]}, flags=0x4))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], V_SLOT: [3], 0x0069792C: [0]}, flags=0x8))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], V_SLOT: [0xFF], 0x0069792C: [0]}, flags=0x3))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], V_SLOT: [0x13], 0x0069792C: [slot_a, slot_b, slot_c, 0, slot_a]}, flags=0x1,
                           slot_regions=plain, scale1=2.0, scale2=1.5, stat={0: 20}, item={0: 4, 2: 9}))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], 0x0069792C: [slot_a, slot_b, 0, slot_c, slot_a]}, flags=both, slot_regions=plain))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], 0x0069792C: [0]}, flags=both, scale1=-3.0, scale2=1.0e9, stat={0: 0x7FFF}, item={0: 0x7FFF, 2: 0},
                           fill=fill_words(0, 0x7FFF)))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], 0x0069792C: [0]}, flags=both, scale1=NAN, scale2=NAN, stat={0: 5}, item={0: 5, 2: 1}, fill=fill_words(0, 1)))
    vectors.append(by_item(0x77, {0x006A6A60: [node], 0x006A60DC: [DATA], 0x0069792C: [0]}, flags=both, scale1=0.75, scale2=-0.5, stat={0: -9}, item={0: 0x8000, 2: 0x7FFF},
                           fill=fill_words(0, -9)))

    # A data object whose flags byte pair is not (1, 1): no slot loop.
    def by_item_quiet(f2, f3):
        data_obj = (DATA, blob(0x100, {0: VTABLE, 0xDC: both, 0xF2: ("b", f2), 0xF3: ("b", f3)}))
        regions = [player(), vtable_region(), data_obj] + source_regions()
        rets = {0x006A6A60: [node], 0x006A60DC: [DATA], 0x006AC458: [CLASS_REC]}
        return run(0x0068E4E8, 958, regions, [0x006A6A60, 0x006A60DC, 0x0069792C, V_SLOT, V_STATS], rets, stack=(OUT, 0x55), fill=fill_words(0x0102, 0x0064))

    vectors.append(by_item_quiet(0, 0))
    vectors.append(by_item_quiet(1, 0))
    vectors.append(by_item_quiet(2, 1))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# 0x68E8A8.

RELEASE_IDS = [0x0069792C, 0x00691468, 0x007AA4C8, 0x008173B4, 0x005C42F4, 0x00770B58, 0x00775270, 0x007776F8, V_SLOT, V_PREPARE, V_RELEASE, V_RESTORE]


def release_vectors():
    """Batch 249: the slot object release, the slot-table refresh and the stat clamps."""
    vectors = []
    held = SLOTS + 0x8000

    def release(rets, held_object=None, objects=None, flags=0, p_status=1):
        regions = [player(flags=flags, status=p_status, slots={n: 0x40220000 + n for n in range(13)}), vtable_region(),
                   held_object or slot_object(held, ident=0x77, f2=0, f3=0, flags=0)] + (objects or [])
        return run(0x0068E8A8, 408, regions, RELEASE_IDS, rets, stack=(PLAYER, held))

    others = [slot_object(SLOTS + 0x1000 * n, ident=0x100 + n, flags=0xC if n % 2 else 0x4) for n in range(8)]
    a, b, c, d, e = [SLOTS + 0x1000 * n for n in range(5)]
    base = {V_SLOT: [3], 0x0069792C: [0]}
    vectors.append(release(base))
    vectors.append(release({V_SLOT: [0xFF], 0x0069792C: [0]}))
    vectors.append(release({V_SLOT: [12], 0x0069792C: [0], 0x00691468: [0x44], 0x007AA4C8: [1]}, flags=2))
    vectors.append(release({V_SLOT: [3], 0x0069792C: [0], 0x00691468: [0x55]}, flags=0x1FF))
    vectors.append(release({V_SLOT: [3], 0x0069792C: [0]}, flags=0xFD))
    vectors.append(release(base, held_object=slot_object(held, f2=1, f3=0)))
    vectors.append(release(base, held_object=slot_object(held, f2=2, f3=1)))
    # f2 = f3 = 1: the release loop over slots 9..12 runs first, then the main loop sees the slots again.
    loop = {V_SLOT: [3], 0x0069792C: [a, 0, c, d] + [0, 0, 0, 0] + [a, b, c, d] + [0] * 8}
    vectors.append(release(loop, held_object=slot_object(held, f2=1, f3=1), objects=others))
    vectors.append(release({V_SLOT: [3], 0x0069792C: [0, 0, 0, 0] + [e, 0, a, b] + [0] * 8}, held_object=slot_object(held, f2=1, f3=1), objects=others))
    # The refresh loop over slots 0..12: dead (8173B4 == 0), live and unflagged, live and flagged.
    sweep = {V_SLOT: [3], 0x0069792C: [0, 0, 0, 0] + [a, b, c, d, e, 0, a, b, c, d, e, a],
             0x008173B4: [1, 0, 1, 1, 1, 1, 1, 1, 0, 1, 1, 1, 1]}
    vectors.append(release(sweep, objects=others, flags=0))
    vectors.append(release({V_SLOT: [0x83], 0x0069792C: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, a, b], 0x00691468: [0xFFFFFFFF]}, objects=others, flags=3))
    return vectors
