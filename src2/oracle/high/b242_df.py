"""Batch 242, tag df: 0x00685514..0x006862E8, the field actor entity (vtable 0xB39460) and the actor item records."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

OBJ = 0x40100000
RECORD = 0x40110000
NULL_PAGE = 0x00000000
STORAGE = 0x40400000
BLOCK = 0x40600000
SUB = 0x40610000
EXISTING = 0x40620000
VTABLE = 0x40630000
MEMBER = 0x40640000
ENTITY_BASE = 0x40650000
SPAWN = 0x40660000
FAR_TABLE = 0x00AD4250

GLOBALS = 0x00A94248
GLOBALS_SIZE = 0x80
TYPE_GLOBAL = 0x009CB9A8
LOCK_GLOBAL = 0x00AAB1F4
PARENT_GLOBAL = 0x00ACA374
DELETING_SLOT = 0x004066A8


class EaxStub(Stub):
    """A stub for a callee that takes its argument in eax: it logs eax in the edx field of the entry."""

    def code(self, page):
        """Return the stub body with a mov edx, eax in front (the return table stays at +0x380)."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        return (b"\x89\xc2" + head).ljust(0x380, b"\xcc") + body[0x380:]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int) or ("b", int)."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def globals_image(fields=(), seed=0x77):
    """The actor globals at 0x00A94248..0x00A942C8."""
    return build(GLOBALS_SIZE, [(o - GLOBALS, v) for o, v in fields], seed)


ECX_ONLY = dict(regs=("ecx",))
ONE_ARG_THISCALL = dict(regs=("ecx",), args=1, pop=4)

STUB_SPECS = [
    (0x008003E0, dict(regs=("ecx",), deref=[("ecx", 4)])),
    (0x00800518, dict(regs=("ecx",), deref=[("ecx", 8)])),
    (0x0069D1BC, ECX_ONLY),
    (0x007B4D98, dict(args=1)),
    (0x00687D30, ONE_ARG_THISCALL),
    (0x006A4994, ONE_ARG_THISCALL),
    (0x006A3D24, ONE_ARG_THISCALL),
    (0x00770748, ONE_ARG_THISCALL),
    (0x008193CC, ONE_ARG_THISCALL),
    (0x005CABA4, dict(args=1)),
    (0x00858736, dict(args=5, pop=0x14)),
    (0x008586D6, dict(args=4, pop=0x10)),
    (0x005D6A3C, ECX_ONLY),
    (0x006A8CAC, ECX_ONLY),
    (0x006A6E50, ECX_ONLY),
    (0x006A3754, ECX_ONLY),
    (0x006ACC9C, ECX_ONLY),
    (0x006A7D34, ECX_ONLY),
    (0x006A7BBC, ECX_ONLY),
    (0x006989E0, ECX_ONLY),
    (0x006982EC, ECX_ONLY),
    (0x007C11C0, ECX_ONLY),
    (0x00697F48, ECX_ONLY),
    (0x006A90E4, ECX_ONLY),
    (0x006989D0, ECX_ONLY),
    (0x006A2E30, ECX_ONLY),
    (0x006A2EBC, ECX_ONLY),
    (0x00696454, ECX_ONLY),
    (0x00695F28, ECX_ONLY),
    (0x00696370, ONE_ARG_THISCALL),
    (0x006960E4, ONE_ARG_THISCALL),
    (0x006A92E8, ECX_ONLY),
    (0x007A3C6C, dict()),
    (0x006A7B20, dict()),
    (0x006970A0, dict()),
    (0x006850E8, ONE_ARG_THISCALL),
    (0x00857E98, dict(args=1)),
    (0x0061CDB0, dict(args=1)),
    (0x006862E8, dict(regs=("ecx",), args=4, pop=0x10)),
    (DELETING_SLOT, ONE_ARG_THISCALL),
]

CELLS = {"allocation": 0x005CABA4, "actor": 0x0068D5AC, "registered": 0x007B4D98, "motion": 0x0069D1BC}


def run(read, entry, size, regions, ecx=0, stack=(), **cells):
    """One vector: the regions and the named return value lists for the stubs (also stored in the vector for the replay)."""
    values = {CELLS[name]: [v & 0xFFFFFFFF for v in raw] for name, raw in cells.items()}
    stubs = [Stub(ident, ret=values.get(ident, 0), **spec) for ident, spec in STUB_SPECS]
    stubs.append(EaxStub(0x0068D5AC, regs=("edx",), ret=values.get(0x0068D5AC, 0)))
    extra = {name: [v & 0xFFFFFFFF for v in raw] for name, raw in cells.items()}
    return scenario(read, entry, size, sorted(regions.items()), stubs, ecx=ecx, stack=stack, **extra)


def record_regions(fields=(), size=0x6D8, seed=0x5A, where=OBJ):
    """The regions of a vector that only reads and writes one record, plus the globals the small functions read."""
    return {where: build(size, fields, seed), LOCK_GLOBAL: dword(0)}


def subcommand_vectors(read):
    """0x00685514..0x006859CC: the activation, the locked motion and the actor command."""
    vectors = []
    for kind in (2, 0, 1, 3, 0xFFFE, 0x8002):
        for ident in (0, 0x1234, 0xFFFF):
            regions = record_regions([h(0x32C, kind), h(0x1C, ident)], 0x340)
            vectors.append(run(read, 0x00685514, 47, regions, ecx=OBJ))
    vectors.append(run(read, 0x00685514, 47, record_regions([h(0x32C, 0x0102), h(0x1C, 0x0201)], 0x340), ecx=OBJ))
    vectors.append(run(read, 0x00685514, 47, {NULL_PAGE: build(0x40, [h(0x1C, 0x4321)], 0x3C)}, ecx=0))

    flag_sets = [0, 0x1FFF, 0x2000, 0x4000, 0x8000, 0x10000, 0x20000, 0xFFFE1FFF, 0xFFFFFFFF, 0x1E000, 0x00010000 | 0x1000]
    motions = [0x12345678, 0xFFFF8001, 0, 0x7FFF, 0x80000000, 0x0000FFFF]
    for index, flags in enumerate(flag_sets):
        fields = [(0x328, flags), (0x30, 0x00001234 + index), (0x60, 0xCAFE0000 + index)]
        vectors.append(run(read, 0x00685550, 82, record_regions(fields, 0x6D8), ecx=OBJ, motion=[motions[index % len(motions)]]))
    for index in (1, 2, 3):
        fields = [(0x328, 0x1000 * index), (0x30, 0xFFFFFFFF), (0x60, 0x80000000 + index)]
        vectors.append(run(read, 0x00685544, 10, record_regions(fields, 0x6D8), ecx=0, stack=[OBJ], motion=[motions[index]]))
    vectors.append(run(read, 0x00685544, 10, record_regions([(0x328, 0x20000), (0x30, 0), (0x60, 7)], 0x6D8), ecx=0, stack=[OBJ], motion=[0xFFFFFFFF]))

    for lock in (0, 1, 0x80000000):
        for flags in (0, 0x10000, 0xFFFFFFFF, 0xFFFEFFFF, 0x30000):
            for field_30 in (0xFFFFFFFF, 0x10000, 0):
                regions = {OBJ: build(0x340, [(0x328, flags), (0x30, field_30)]), LOCK_GLOBAL: dword(lock)}
                entry, size = (0x006855B0, 43) if (lock + flags) % 2 == 0 else (0x006855A4, 10)
                vectors.append(run(read, entry, size, regions, ecx=OBJ if entry == 0x006855B0 else 0, stack=[] if entry == 0x006855B0 else [OBJ]))

    for ident in (0, 0xFFFF, 0x1234):
        for argument in (0, 0xFFFFFFFF, 0x12345678):
            vectors.append(run(read, 0x006859A0, 43, record_regions([h(0x1C, ident)], 0x40), ecx=OBJ, stack=[argument]))
    return vectors


def storage_vectors(read):
    """0x006855DC, 0x00685724 and 0x006857F0: the item storage records."""
    vectors = []
    for seed in (0x5A, 0xA7):
        regions = {STORAGE: build(0x500, [], seed)}
        vectors.append(run(read, 0x006855DC, 326, regions, ecx=STORAGE))
        vectors.append(run(read, 0x00685724, 203, regions, ecx=STORAGE))
        vectors.append(run(read, 0x006857F0, 430, regions, ecx=STORAGE))
    return vectors


def construct_regions(fields=(), extra=(), globals_fields=(), type_global=0x11223344, size=0xEC8):
    """The regions of a constructor-family vector."""
    regions = {
        OBJ: build(size, ([(0xDF4, 0)] if size > 0xDF8 else []) + list(fields), 0x5A),
        GLOBALS: globals_image([(0xA9424C, 0x40800000)] + list(globals_fields)),
        TYPE_GLOBAL: dword(type_global),
        VTABLE: dword(DELETING_SLOT) + bytes(12),
        EXISTING: build(0x40, [(0, VTABLE)], 0x44),
        BLOCK: build(0x200, [], 0x61),
        SUB: build(0x200, [], 0x62),
    }
    regions.update(dict(extra))
    return regions


def construct_vectors(read):
    """0x006859CC and the functions it runs for real (0x00685F9C, 0x00685FE4, 0x0068600C), each also on its own."""
    vectors = []
    allocations = [BLOCK, MEMBER, ENTITY_BASE]
    vectors.append(run(read, 0x006859CC, 1487, construct_regions(), ecx=OBJ, stack=[0x11223344, SPAWN], allocation=allocations, actor=[0], registered=[0]))
    vectors.append(run(read, 0x006859CC, 1487, construct_regions([(0xDF4, SUB)]), ecx=OBJ, stack=[0, 0], allocation=[MEMBER, ENTITY_BASE], actor=[0], registered=[0xFFFF]))
    vectors.append(run(read, 0x006859CC, 1487, construct_regions(type_global=0xFFFFFFFF), ecx=OBJ, stack=[0xFFFFFFFF, 0x7FFFFF00], allocation=allocations,
                       actor=[EXISTING], registered=[0x12345678]))
    vectors.append(run(read, 0x006859CC, 1487, construct_regions([(0x30, 0xEFFFFFFF)]), ecx=OBJ, stack=[1, SPAWN], allocation=[BLOCK, 0, 0], actor=[0], registered=[0xABCDFFFF]))

    for ident in (0, 5, 0xB, 0xC, 0x1C):
        for existing, registered in ((0, 0), (0, 0xFFFF), (EXISTING, 0), (EXISTING, 0xFFFF)):
            vectors.append(run(read, 0x00685F9C, 71, construct_regions([h(0x1C, ident)], size=0x40), ecx=OBJ, actor=[existing], registered=[registered]))
    far = construct_regions([h(0x1C, 0xFFFF)], extra=[(FAR_TABLE, bytes(8))], size=0x40)
    vectors.append(run(read, 0x00685F9C, 71, far, ecx=OBJ, actor=[0], registered=[0xFFFF]))
    vectors.append(run(read, 0x00685F9C, 71, far, ecx=OBJ, actor=[0], registered=[0xFFFF0000]))
    vectors.append(run(read, 0x00685F9C, 71, far, ecx=OBJ, actor=[0], registered=[0x1FFFF]))

    for ident, slot in ((0, 0x40800000), (1, 0), (0x7FF, 0xFFFFF000), (0x8000, 0x1000), (0xFFFF, 0x40800000)):
        regions = construct_regions([h(0x1C, ident), (0xDF4, SUB)], globals_fields=[(0xA9424C, slot)])
        vectors.append(run(read, 0x00685FE4, 40, regions, ecx=OBJ, allocation=[MEMBER, ENTITY_BASE]))
    vectors.append(run(read, 0x00685FE4, 40, construct_regions([h(0x1C, 3)]), ecx=OBJ, allocation=allocations))

    for pointer, allocation in ((SUB, [MEMBER, ENTITY_BASE]), (SUB, [0, ENTITY_BASE]), (SUB, [MEMBER, 0]), (SUB, [0, 0]), (0, allocations), (0, [BLOCK, 0, ENTITY_BASE]),
                                (0, [BLOCK, MEMBER, 0]), (0, [BLOCK, 0, 0])):
        vectors.append(run(read, 0x0068600C, 440, construct_regions([(0xDF4, pointer)]), ecx=OBJ, allocation=allocation))
    vectors.append(run(read, 0x0068600C, 440, construct_regions(extra=[(NULL_PAGE, build(0x200, [], 0x33))]), ecx=OBJ, allocation=[0, MEMBER, ENTITY_BASE]))
    vectors.append(run(read, 0x0068600C, 440, construct_regions(extra=[(NULL_PAGE, build(0x200, [], 0x33))]), ecx=OBJ, allocation=[0, 0, 0]))
    return vectors


def globals_regions(owned, first, second, seed=0x77):
    """The regions of a global reset vector."""
    return {GLOBALS: globals_image([(0xA942B4, owned), (0xA9424C, first), (0xA94250, second), (0xA94248, 0x99), (0xA94284, 0x98), (0xA942B8, 0x97),
                                    (0xA942BC, 0x96), (0xA942C0, 0x95)], seed), PARENT_GLOBAL: dword(0x40B00000)}


def global_vectors(read):
    """0x006861C4, 0x00686204 and 0x00686258."""
    vectors = []
    pointers = (0, 0x40900000)
    for owned in pointers:
        for first in pointers:
            for second in pointers:
                vectors.append(run(read, 0x00686204, 82, globals_regions(owned, first, second)))
    vectors.append(run(read, 0x00686204, 82, globals_regions(0xFFFFFFFF, 0x80000000, 1)))
    for owned, first, second in ((0, 0, 0), (0x40900000, 0x40910000, 0x40920000), (0, 0x40910000, 0)):
        vectors.append(run(read, 0x006861C4, 63, globals_regions(owned, first, second, 0x6C)))
    for allocation, parent in (([0], 0x40B00000), ([0x40A00000], 0x40B00000), ([0xFFFFFFFF], 0), ([0x7FFFF000], 0xFFFFFFFF)):
        regions = {PARENT_GLOBAL: dword(parent)}
        vectors.append(run(read, 0x00686258, 141, regions, stack=[0x11111111, 0x22222222, 0x33333333], allocation=allocation))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    write("00685514_field_actor_subcommands.json", subcommand_vectors(read))
    write("006855DC_actor_item_storage.json", storage_vectors(read))
    write("006859CC_field_actor_construct.json", construct_vectors(read))
    write("006861C4_field_actor_globals.json", global_vectors(read))
