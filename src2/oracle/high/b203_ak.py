"""Batch 203, tag ak: 0x0063FCBC..0x00640EF8, the bm_o_vs2.bml field objects (node parts, breakable control object, gate, start/goal)."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
SUB = 0x40210000
SUB_VTABLE = 0x40220000
LINK = 0x40230000
RECORD = 0x40300000
ARCH1 = 0x40400000
ARCH2 = 0x40410000
TEXTURES2 = 0x40420000
MODEL = 0x40500000
MODEL_BODY = 0x40501000
MOTION = 0x40520000
TABLE = 0x40600000
PARENT = 0xACA350
PARENT_VALUE = 0x77665544

IMAGE = {}

# Callee address -> the name of the replayed list of its return values.
NAMES = {0x005B8610: "model", 0x005B8624: "textures", 0x005B8638: "motion", 0x005CABA4: "alloc", 0x007BA468: "check",
         0x0057725C: "ready", 0x006DC358: "mode", 0x004F7C84: "frozen", 0x0065F960: "attached", 0x007B4D18: "found",
         0x0078B1C4: "kind", 0x008581C5: "new"}


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("b", int), ("f", float) or bytes."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def image_region(address, size):
    """A region holding the image's bytes at address."""
    return address, bytes(IMAGE["read"](address, size))


def stub_with(stub, ret):
    """Copy a stub giving it return values."""
    return Stub(stub.ident, args=stub.args, regs=stub.regs, ret=ret, pop=stub.pop, deref=stub.deref, st0=stub.st0)


STUBS = [
    Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
    Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",)), Stub(0x0065F960, args=1),
    Stub(0x005B8610, regs=("ecx",), args=1, pop=4), Stub(0x005B8624, regs=("ecx",), args=1, pop=4),
    Stub(0x005B8638, regs=("ecx",), args=1, pop=4), Stub(0x008581C5, args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
    Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x00800B5C, args=1), Stub(0x006086E8, args=5),
    Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x0077A1F4, regs=("ecx",)), Stub(0x0057713C, regs=("ecx",)),
    Stub(0x0057739C, regs=("ecx",)), Stub(0x005771A4, regs=("ecx",)), Stub(0x0057725C, regs=("ecx",), args=1, pop=4),
    Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), Stub(0x006DC358),
    Stub(0x004F7C84), Stub(0x008113BC, args=1), Stub(0x006946A8, args=2), Stub(0x007B4D18, args=1),
    Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]), Stub(0x0050B510, args=2, deref=[(0, 12)]),
    Stub(0x00814298, args=4), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[1]),
    Stub(0x00570100, regs=("ecx",)), Stub(0x00570200, regs=("ecx",)), Stub(0x005CABA4, args=1), Stub(0x005C2F74, args=1),
    Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
    Stub(0x00829CC8, regs=("ecx",)), Stub(0x00831758, regs=("ecx",)), Stub(0x0082DBAC), Stub(0x0082DAB0),
    Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4),
    Stub(0x00668560, regs=("ecx",)), Stub(0x00668AD8, regs=("ecx",), args=2, pop=8), Stub(0x00669048, regs=("ecx",)),
    Stub(0x00668C58, regs=("ecx",)), Stub(0x0066873C, regs=("ecx",)), Stub(0x0066982C, regs=("ecx",), args=2, pop=8),
    Stub(0x006698E0, regs=("ecx",)), Stub(0x00669BD8, regs=("ecx",)), Stub(0x0061CDB0, args=2), Stub(0x0078B1C4),
]


def globals_regions(archive=ARCH1, archive2=ARCH2, textures2=TEXTURES2):
    """The globals the objects read: the task list, the two archives, the texture list and the type words."""
    regions = [(PARENT, dword(PARENT_VALUE)), (0xA8F268, dword(archive)), (0xA8F2B4, dword(textures2)), (0xA8F2B8, dword(archive2))]
    for address in (0x9C6CE4, 0x9C6CF8, 0x9C6CFC, 0x9C6D00, 0x9C6D98, 0x9C6D9C):
        regions.append(image_region(address, 4))
    return regions


def model_regions(value=1.5):
    """The model the constructors read the height from: a node whose +4 points at a body with a float at +0x14."""
    return [(MODEL, build(0x10, [(4, MODEL_BODY)], 0x31)), (MODEL_BODY, build(0x20, [f(0x14, value)], 0x32))]


def run(read, entry, size, regions, returns=None, ecx=OBJ, stack=(), **extra):
    """One vector: the shared stubs with the listed return lists, and the lists recorded for the replay."""
    returns = returns or {}
    stubs = [stub_with(s, returns[s.ident]) if s.ident in returns else s for s in STUBS]
    cells = {NAMES[ident]: [v & 0xFFFFFFFF for v in values] for ident, values in returns.items()}
    cells.update(extra)
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **cells)


# ------------------------------------------------------------------------------------------------ node parts

def node_object(fields=()):
    """A node part object image."""
    return OBJ, build(0xD0, [(0, 0xDEADBEEF), (4, 0x11223344), (0x24, 0x12121212), (0x34, 0x13131313), (0xC4, 0x14141414), (0xC8, 0x15151515),
                              (0xCC, 0x16161616)] + list(fields))


def node_run(read, entry, size, stack=(), ecx=OBJ, value=1.5, attached=0x40AA0000, alloc=None, models=(MODEL,), archive=ARCH1):
    """One node part vector."""
    regions = [node_object()] + globals_regions(archive) + model_regions(value)
    returns = {0x005B8610: list(models), 0x005B8624: [0x40E10001, 0x40E10002], 0x0065F960: [attached]}
    if alloc is not None:
        returns[0x005CABA4] = [alloc]
    return run(read, entry, size, regions, returns, ecx=ecx, stack=stack)


def node_vectors(read):
    """The entry 4 and 5 constructors and the entry 5 factory."""
    vectors = []
    for entry, size in ((0x0063FCBC, 228), (0x0063FE18, 228)):
        for parent, value, attached in ((0x40800000, 1.5, 0x40AA0000), (0, -3.0, 0), (0xFFFFFFFF, 1e30, 0xFFFFFFFF), (0x12345678, float("nan"), 7),
                                        (0x40800000, -50.0, 1), (0x40800000, 0.1, 2)):
            vectors.append(node_run(read, entry, size, stack=[parent], value=value, attached=attached))
    for alloc in (OBJ, 0):
        vectors.append(node_run(read, 0x0063FDA0, 120, stack=[0x40800000], alloc=alloc))
    vectors.append(node_run(read, 0x0063FDA0, 120, stack=[0], alloc=OBJ, value=2.5, attached=9))
    return vectors


# ------------------------------------------------------------------------------------------------ the control object

CONTROL_SIZE = 0x368
TEMPLATE_ONE = 0x9346C0
TEMPLATE_TWO = 0x934720


def control_object(fields=(), vtable_value=0xB2E500):
    """A control object image."""
    base = [(0, vtable_value), (4, 0x11223344), (8, 0x00010002), (0x24, 0x40510000), (0x30, 0x12), (0x34, MODEL), f(0x38, 1.5), f(0x3C, 3.5),
            f(0x40, -3.0), (0x60, 0x2000), (0x80, 0), (0x84, 0x1000), f(0x300, 10.0), f(0x304, 20.0), f(0x308, 30.0), h(0x32E, 0),
            (0x33C, 0x44480000), (0x340, 0x43FA0000), (0x344, 0x55), (0x348, SUB_VTABLE), (0x364, 0x77)]
    return OBJ, build(CONTROL_SIZE, base + list(fields))


def control_regions(fields=(), extra=(), archive=ARCH1, with_sub=True):
    """The regions every control object vector shares."""
    regions = [control_object(fields), image_region(0xB2E500, 0x40), image_region(TEMPLATE_ONE, 0x4C), image_region(TEMPLATE_TWO, 0x4C)]
    regions += globals_regions(archive) + model_regions(1.5)
    if with_sub:
        regions.append((SUB_VTABLE, build(0x40, [(0x18, 0x00570100), (0x1C, 0x00570200)], 0x44)))
    regions += [(0xAAB500, build(0x20, [(0, 0xA1), (4, 0xA2), (0x18, 0xA3)], 0x66)),
                (0xAF0340, build(0x30, [(0xC, 0xB1), (0x20, 0xB2), (0x24, 0xB3)], 0x77))]
    return regions + list(extra)


def control_run(read, entry, size, fields=(), extra=(), returns=None, stack=(), ecx=OBJ, **more):
    """One control object vector."""
    returns = dict(returns or {})
    return run(read, entry, size, control_regions(fields, extra), returns, ecx=ecx, stack=stack, **more)


ALLOCS = [0x40B00000 + 0x1000 * k for k in range(9)]
MODELS = [0x40E00001 + k for k in range(9)]
TEXTURES = [0x40E10001 + k for k in range(9)]


def shatter_returns(allocs=ALLOCS):
    """The returns the nine fragment spawns consume."""
    return {0x005CABA4: list(allocs), 0x005B8610: list(MODELS), 0x005B8624: list(TEXTURES)}


def control_vectors(read):
    """Every function of the control object."""
    vectors = []
    # The factory and the constructor.
    for alloc in (OBJ, 0):
        vectors.append(control_run(read, 0x0063FEFC, 120, returns={0x005CABA4: [alloc], 0x005B8610: [MODEL, 0x40E00002]}, stack=[0x40800000]))
    for link, parent, flags in ((0x1000, 0x40800000, 0x12345678), (0, 0, 0), (0xFFFFFF80, 0xFFFFFFFF, 0xFFFFFFFF), (0x7FFFFF00, 0x12, 0x60000000)):
        vectors.append(control_run(read, 0x0063FF74, 315, [(0x84, link), (0x30, flags), (0, 0xDEADBEEF), h(0x32E, 0x1234), (0x364, 0x99)],
                                   returns={0x005B8610: [MODEL], 0x005B8624: [0x40E10001]}, stack=[parent]))
    # The draw: the check, the session mode and the part's trigger.
    for check in (0, 1, 7, 0xFFFFFFFF):
        for mode in (0, 1, 5):
            for ready in (0, 1, 0xFFFFFFFF):
                if check != 1 and (mode, ready) != (0, 0):
                    continue
                if mode == 1 and ready != 0:
                    continue
                vectors.append(control_run(read, 0x006400B0, 236, [(0x364, 0x55)], returns={0x007BA468: [check], 0x006DC358: [mode], 0x0057725C: [ready]}))
    # The update: the suspension and the state word.
    for frozen in (0, 1, 5, 0xFFFFFFFF):
        for state in (0, 1, 2, 0xFFFF, 0x7FFF, 0x8000):
            if frozen != 0 and state not in (0, 1):
                continue
            vectors.append(control_run(read, 0x0064019C, 56, [h(0x32E, state), h(8, 0x1234)], returns={0x004F7C84: [frozen]}))
    for word in (0, 1, 0xFFFE, 0xFFFF, 0x8001):
        vectors.append(control_run(read, 0x006401D4, 25, [h(8, word)]))
    vectors.append(control_run(read, 0x006401F0, 12))
    # The set-data: a record or none, the mode and the flag.
    for record, mode in ((0, 0), (0, 1), (0, 2), (0, 0xFFFF), (RECORD, 0), (RECORD, 1), (RECORD, 2), (RECORD, 0xFFFF), (RECORD, 0x8000), (RECORD, 0x7FFF)):
        for flag in (0, 1, 0xFFFFFFFF):
            if mode not in (1,) and flag != 1:
                continue
            fields = [h(0x32E, mode if record == 0 else 0x4242)]
            extra = [(RECORD, build(0x20, [h(0, mode)], 0x55))] if record else []
            vectors.append(control_run(read, 0x006401FC, 500, fields, extra, returns=shatter_returns(), stack=[record, flag]))
    vectors.append(control_run(read, 0x006401FC, 500, [h(0x32E, 0)], [(RECORD, build(0x20, [h(0, 1)], 0x55))],
                               returns=shatter_returns([ALLOCS[0], 0, ALLOCS[2], ALLOCS[3], 0, ALLOCS[5], ALLOCS[6], 0, ALLOCS[8]]), stack=[RECORD, 3]))
    vectors.append(control_run(read, 0x006401FC, 500, [h(0x32E, 0), f(0x300, float("nan")), (0x3C, 0xFFFFFFFF), (0x308, 0)],
                               [(RECORD, build(0x20, [h(0, 1)], 0x55))], returns=shatter_returns(), stack=[RECORD, 1]))
    return vectors


def table_regions():
    """The per-entity state table: the entries around the table start, a block of sixteen and the last two."""
    return [(TABLE - 8, build(0x18, [], 0x61)), (TABLE + 4 * 0x10, build(0x40, [(0, 0x00020001), (4, 0x00040003), (8, 0x00060005)], 0x62)),
            (TABLE + 4 * 0xB9F, build(0x10, [], 0x63)), (0xAB02BC, dword(TABLE))]


def receive_run(read, record_fields, found=OBJ, obj_fields=(), link=None, entries=(), allocs=ALLOCS, record=RECORD):
    """One record receiver vector: record_fields are the record's words, link the (word at +4, value) of the object's link record."""
    fields = list(obj_fields)
    extra = [(RECORD, build(0x20, record_fields, 0x56))] + table_regions()
    if link is not None:
        fields.append((0x80, LINK))
        extra.append((LINK, build(0x20, [h(4, link)], 0x57)))
    extra = [e for e in extra if not any(e[0] == x[0] for x in entries)] + list(entries)
    returns = {0x007B4D18: [found]}
    returns.update(shatter_returns(allocs))
    return control_run(read, 0x006403F0, 0x2F4, fields, extra, returns=returns, stack=[record])


def receive_vectors(read):
    """The record receiver."""
    vectors = []
    typ = 0x9C6D00
    type_value = int.from_bytes(IMAGE["read"](typ, 4), "little")
    vectors.append(receive_run(read, [], record=0))
    for ident in (0xFFFF, 0x3FFF, 0x0000, 0x4000, 0x4001, 0x8000):
        vectors.append(receive_run(read, [h(2, ident), (8, 0x10), h(0xC, 0), h(0xE, 5)], obj_fields=[(4, type_value), h(0x32E, 0)], link=0x10))
    # The type check.
    vectors.append(receive_run(read, [h(2, 0x4000), h(0xC, 0), h(0xE, 5)], obj_fields=[(4, type_value ^ 1), h(0x32E, 0)], link=0x10))
    # Mode 0: the state and the value against +0x344.
    for state in (0, 1, 2, 0xFFFF, 0x8000):
        for value, current in ((5, 0x55), (0x55, 0x55), (0x56, 0x55), (0xFFFF, 0xFFFFFFFF), (0, 0x80000000), (0xFFFF, 0), (1, 1)):
            if state not in (0, 1) and (value, current) not in ((5, 0x55), (0x56, 0x55)):
                continue
            vectors.append(receive_run(read, [h(2, 0x4001), h(0xC, 0), h(0xE, value)], obj_fields=[(4, type_value), h(0x32E, state), (0x344, current)], link=0x11))
    # The other modes.
    for mode in (2, 3, 0xFFFF, 0x8000):
        vectors.append(receive_run(read, [h(2, 0x4001), h(0xC, mode), h(0xE, 9)], obj_fields=[(4, type_value), h(0x32E, 1)], link=0x12))
        vectors.append(receive_run(read, [h(2, 0x4001), h(0xC, mode), h(0xE, 9)], obj_fields=[(4, type_value), h(0x32E, 7)], link=0x12))
    # Mode 1: the break.
    vectors.append(receive_run(read, [h(2, 0x4001), h(0xC, 1), h(0xE, 9)], obj_fields=[(4, type_value), h(0x32E, 0)], link=0x13))
    vectors.append(receive_run(read, [h(2, 0x4001), h(0xC, 1), h(0xE, 9)], obj_fields=[(4, type_value), h(0x32E, 1), f(0x300, 7.5)], link=0x13,
                               allocs=[ALLOCS[0], 0, ALLOCS[2], 0, ALLOCS[4], 0, ALLOCS[6], 0, ALLOCS[8]]))
    # The link record: none, in range, at the limits and out of range.
    for link in (None, 0, 0x10, 0x1F, 0xB9F, 0xBA0, 0xFFFF, 0x8000, 0x7FFF, 0xFFFE):
        for state in (0, 1):
            if link in (0x1F, 0xBA0, 0x7FFF, 0xFFFE) and state == 1:
                continue
            vectors.append(receive_run(read, [h(2, 0x4002), h(0xC, 0), h(0xE, 3)], obj_fields=[(4, type_value), h(0x32E, state)], link=link))
    # The record without an object: the entry's first word 1 stops it.
    for index, first in ((0x10, 1), (0x11, 0), (0x12, 2), (0x13, 0xFFFF), (0x10, 0x8001), (0xB9F, 0), (0xBA0, 0), (0xFFFFFFFF, 0), (0xFFFFFFFF, 1), (0xFFFFFFFE, 0)):
        vectors.append(receive_run(read, [h(2, 0x4003), (4, 0xAABBCCDD), (8, index), h(0xC, 1), h(0xE, 3)], found=0,
                                   entries=[(TABLE + 4 * 0x10, build(0x40, [h(0, first if index == 0x10 else 0), h(2, 0x7777), h(4, first), h(6, 0x7778),
                                                                              h(8, first), h(0xA, 0x7779), h(0xC, first), h(0xE, 0x777A)], 0x62)),
                                            (TABLE - 8, build(0x18, [h(4, first), h(6, 0x1357)], 0x61)),
                                            (TABLE + 4 * 0xB9F, build(0x10, [h(0, first), h(2, 0x2468), h(4, first), h(6, 0x2469)], 0x63))]))
    return vectors


# ------------------------------------------------------------------------------------------------ gate and start/goal

GATE_SIZE = 0x120
GOAL_SIZE = 0xF0


def gate_object(fields=(), vtable_value=0xB2E8E0):
    """A gate object image."""
    base = [(0, vtable_value), (4, 0x11223344), (8, 0x00010002), f(0x38, 1.5), f(0x3C, 3.5), f(0x40, -3.0), (0x60, 0x2000), (0x88, 3),
            (0x100, 0x40800000), (0x104, 0x40E00001), (0x108, 0x40E00002), (0x10C, 0x40E00003), (0x110, 0x40E10001), (0x114, 0x40E10002),
            (0x118, 0x40E10003), (0x11C, MOTION)]
    return OBJ, build(GATE_SIZE, base + list(fields))


def goal_object(fields=(), vtable_value=0xB2E940):
    """A start/goal object image."""
    base = [(0, vtable_value), (4, 0x11223344), (8, 0x00010002), f(0x38, 1.5), f(0x3C, 3.5), f(0x40, -3.0), (0x60, 0x2000), (0x8C, 3),
            (0xC4, 0x77), (0xC8, 0x40800000), (0xCC, 0x3E800000), (0xD0, 0x40E00001), (0xD4, 0x40E00002), (0xD8, 0x40E00003), (0xDC, 0x40E10001),
            (0xE0, 0x40E10002), (0xE4, 0x40E10003), (0xE8, MOTION), (0xEC, MOTION + 0x10)]
    return OBJ, build(GOAL_SIZE, base + list(fields))


def motion_regions(first=8, second=8):
    """The two motions the update steps compare against."""
    return [(MOTION, build(0x10, [(4, first)], 0x71)), (MOTION + 0x10, build(0x10, [(4, second)], 0x72))]


def gate_regions(obj, vtable, extra=(), archive2=ARCH2):
    """The regions of a gate or start/goal vector."""
    regions = [obj, image_region(vtable, 0x60)] + globals_regions(ARCH1, archive2) + motion_regions()
    replaced = {address for address, _ in extra}
    return [r for r in regions if r[0] not in replaced] + list(extra)


def gate_run(read, entry, size, obj, vtable, returns=None, stack=(), extra=(), archive2=ARCH2):
    """One gate or start/goal vector."""
    return run(read, entry, size, gate_regions(obj, vtable, extra, archive2), returns or {}, ecx=OBJ, stack=stack)


COUNTS = (0, 1, 2, 5, 8, 9, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF)
FRAMES = (0.0, 1.0, 3.5, 4.0, -4.0, 6.0, 7.5, 1e30, float("nan"), float("inf"), 4294967290.0)


def update_vectors(read):
    """The gate and start/goal updates."""
    vectors = []
    for direction in (0xFFFFFFFF, 0, 3, 0x80000000, 0x7FFFFFFF):
        for count in COUNTS:
            for frame in FRAMES:
                if direction != 3 and (count, frame) not in ((8, 4.0), (5, 6.0), (0, 0.0)):
                    continue
                if direction == 3 and count in (0x7FFFFFFF, 0x80000000, 0xFFFFFFFF) and frame not in (4.0, 1e30, float("nan")):
                    continue
                vectors.append(gate_run(read, 0x006408D8, 85, gate_object([(0x88, direction), f(0x100, frame)]), 0xB2E8E0,
                                        extra=[(MOTION, build(0x10, [(4, count)], 0x71))]))
    for count1, count2 in ((8, 8), (1, 1), (2, 3), (0, 0), (5, 9), (0x7FFFFFFF, 0x80000000), (0xFFFFFFFF, 0xFFFFFFFF), (0x80000001, 4)):
        for frame1, frame2 in ((0.0, 0.0), (4.0, 0.25), (3.0, 1.0), (-4.0, -0.25), (1e30, float("nan")), (float("nan"), 7.75), (6.0, 6.0), (2.0, 0.5),
                               (4294967290.0, 3.5)):
            if (count1, count2) not in ((8, 8), (2, 3), (1, 1), (0xFFFFFFFF, 0xFFFFFFFF)) and (frame1, frame2) not in ((0.0, 0.0), (4.0, 0.25), (1e30, float("nan"))):
                continue
            extra = [(MOTION, build(0x10, [(4, count1)], 0x71)), (MOTION + 0x10, build(0x10, [(4, count2)], 0x72))]
            vectors.append(gate_run(read, 0x00640B84, 140, goal_object([f(0xC8, frame1), f(0xCC, frame2)]), 0xB2E940, extra=extra))
    return vectors


def gate_vectors(read):
    """Every function of the gate and start/goal objects."""
    vectors = []
    obj_gate, obj_goal = gate_object, goal_object
    # The deleting destructors and destructors.
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(gate_run(read, 0x006407BC, 33, obj_gate(), 0xB2E8E0, stack=[flags]))
        vectors.append(gate_run(read, 0x00640830, 33, obj_goal(), 0xB2E940, stack=[flags]))
    vectors.append(gate_run(read, 0x006407E0, 77, obj_gate(vtable_value=0xDEADBEEF), 0xB2E8E0))
    vectors.append(gate_run(read, 0x00640854, 77, obj_goal(vtable_value=0xDEADBEEF), 0xB2E940))
    vectors += update_vectors(read)
    # The draws.
    for check in (0, 1, 7, 0xFFFFFFFF):
        for direction in (0xFFFFFFFF, 0, 3, 0x80000000):
            if check != 1 and direction not in (0xFFFFFFFF, 3):
                continue
            vectors.append(gate_run(read, 0x00640930, 154, obj_gate([(0x88, direction), (0x100, 0x41200000 + check % 0x100)]), 0xB2E8E0, returns={0x007BA468: [check]}))
        vectors.append(gate_run(read, 0x00640C10, 156, obj_goal([(0xC8, 0x41200000 + check % 0x100), (0xCC, 0x3F000000)]), 0xB2E940, returns={0x007BA468: [check]}))
    # The direction texts.
    for direction in (0xFFFFFFFF, 0, 3, 0x80000000, 0x7FFFFFFF):
        vectors.append(gate_run(read, 0x006409CC, 53, obj_gate([(0x88, direction)]), 0xB2E8E0))
        vectors.append(gate_run(read, 0x00640CAC, 90, obj_goal([(0x8C, direction), (0xDC, 0x66666666)]), 0xB2E940, returns={0x005B8624: [0x40E10077]}))
    # The factories and constructors.
    for alloc in (OBJ, 0):
        vectors.append(gate_run(read, 0x00640A04, 127, obj_gate(), 0xB2E8E0, returns={0x005CABA4: [alloc], 0x005B8610: [0x40E00001], 0x005B8624: [0x40E10001],
                                                                                  0x005B8638: [MOTION]}, stack=[0x40800000]))
        vectors.append(gate_run(read, 0x00640D08, 126, obj_goal(), 0xB2E940, returns={0x005CABA4: [alloc], 0x005B8610: [0x40E00001], 0x005B8624: [0x40E10001],
                                                                                  0x005B8638: [MOTION]}, stack=[0x40800000]))
    gate_returns = {0x005B8610: [0x40E00001, 0x40E00002, 0x40E00003], 0x005B8624: [0x40E10001, 0x40E10002, 0x40E10003], 0x005B8638: [MOTION]}
    for first, second in ((0x40800000, 0x40A00000), (0, 0xFFFFFFFF), (0xFFFFFFFF, 0)):
        vectors.append(gate_run(read, 0x00640A80, 259, obj_gate(vtable_value=0xDEADBEEF, fields=[(0x100, 0x12345678)]), 0xB2E8E0, returns=gate_returns,
                                stack=[first, second]))
    goal_returns = {0x005B8610: [0x40E00001, 0x40E00002, 0x40E00003], 0x005B8624: [0x40E10001, 0x40E10002, 0x40E10003, 0x40E10004],
                    0x005B8638: [MOTION, MOTION + 0x10]}
    for direction in (0, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        for kind in (0, 1, 2, 0xFFFFFFFF):
            if direction not in (0, 0xFFFFFFFF) and kind != 1:
                continue
            returns = dict(goal_returns)
            returns[0x0078B1C4] = [kind]
            vectors.append(gate_run(read, 0x00640D84, 371, obj_goal(vtable_value=0xDEADBEEF, fields=[(0x8C, direction), (0xC4, 0x99), (0xCC, 0x12), (0xC8, 0x13), h(8, 0x1230)]),
                                    0xB2E940, returns=returns, stack=[0x40800000, 0x40A00000]))
    return vectors


def archive_vectors(read):
    """The tuning reset, the loader and the release."""
    vectors = []
    vectors.append(run(read, 0x006406E4, 31, [(0xA8F25C, build(0x10, [], 0x41))]))
    vectors.append(run(read, 0x006406E4, 31, [(0xA8F25C, build(0x10, [(0, 0x3F800000), (4, 0x41000000), (8, 0x3FC00000)], 0x42))]))
    for new in (ARCH1, 0, 0xFFFFFFFF):
        vectors.append(run(read, 0x00640704, 183, [(0xA8F268, dword(0x11112222))],
                           {0x008581C5: [new], 0x005B8610: [0x40E00001], 0x005B8624: [0x40E10001]}))
    for textures, archive in ((TEXTURES2, ARCH2), (0, ARCH2), (TEXTURES2, 0), (0, 0)):
        vectors.append(run(read, 0x006408A4, 52, [(0xA8F2B4, dword(textures)), (0xA8F2B8, dword(archive))]))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("0063FCBC_vs2_control.json", node_vectors(read) + control_vectors(read))
    write("006403F0_vs2_receive.json", receive_vectors(read))
    write("006406E4_vs2_gates.json", archive_vectors(read) + gate_vectors(read))
