"""Batch 213, tag ba: 0x0064E97C..0x0064F918, the shard-breaking field objects.

Three constructors (vtables 0x00B30D20, 0x00B30E80, 0x00B30900) that take a model from one of two shared archives (0xA8F604 and 0xA8F5DC), the draw
(0x0064EA4C/0x0064EFF8 around the 0x0064EA84 model draw), the hit effect and the two identical breaks into fragments (0x0064EB30/0x0064F190), the entry
sender, the hit handler, the float defaults and the two resource set-ups by area (0x0064F448 and 0x0064F674).
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
GLOBALS = 0xA8F5B0
GLOBALS_SIZE = 0x70
OBJ = 0x40200000
VT = 0x40210000
SLOT = 0x40F00000
CALLBACK = 0x40F00500
RESULT = 0x40F10000
NaN = 0x7FC00000


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword or ("h", word)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def globals_region(cells=None):
    """The 0x70 byte block of globals at 0xA8F5B0; cells maps an address to a dword."""
    return (GLOBALS, blob(GLOBALS_SIZE, {a - GLOBALS: v for a, v in (cells or {}).items()}, 0x5A))


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [v & 0xFFFFFFFF for v in values]
    return Stub(ident, ret=[v & 0xFFFFFFFF for v in values], **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), registers=None, **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    values = dict(FPU)
    values.update(registers or {})
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=values, **extra)


# The three constructors.

def construct_vectors(read):
    """0x0064E97C, 0x0064EE44 and 0x0064EF28: the base constructor, the model of entry 1 or 2, the colliders and the position copies."""
    vectors = []
    positions = [(1.5, -2.25, 100.0), (1e30, 0.0, -3.5), (0.0, 0.0, 0.0), (-6.0, -6.0, -6.0), (5.9999995, 7.0, 8.0)]
    raw = [(0x7F800000, 0x7FC00000, 0x7F7FFFFF), (0x80000000, 0x00000001, 0xFF800000), (0xC0C00000, 0x7F7FFFFF, 0x12345678)]
    entries = [(0x0064E97C, 207, 0xA8F604, 1), (0x0064EE44, 227, 0xA8F5DC, 2), (0x0064EF28, 207, 0xA8F5DC, 2)]
    for entry, size, archive_global, _ in entries:
        cases = [tuple(fbits(v) for v in p) for p in positions] + raw
        for k, (x, y, z) in enumerate(cases):
            extra = {}
            archive = 0 if k == 2 else 0x40600000 + k
            regions = [(OBJ, blob(0x400, {0x38: x, 0x3C: y, 0x40: z, 0x30: 0x00000010 * (k + 1), 0x32E: 0x7777EEEE, 0x78: 0x55AA55AA})),
                       image(read, 0x9C7790, 0x30), globals_region({archive_global: archive})]
            stubs = [Stub(0x0064DF84, regs=("ecx",), args=2, pop=8), returns(extra, 0x005B8610, [0x40700000 + k], regs=("ecx",), args=1, pop=4),
                     Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",))]
            vectors.append(run(read, entry, size, regions, stubs, ecx=OBJ, stack=[0x1000 + k, 0x2000 + k], **extra))
    write("0064E97C_shard_construct.json", vectors)


def create_vectors(read):
    """0x0064EDC8, the factory of the lit object (not in functions.tsv): allocate 0x370 bytes and construct under the task list."""
    vectors = []
    for k, alloc in enumerate([OBJ, OBJ, OBJ, 0]):
        extra = {}
        regions = [(OBJ, blob(0x400, {0x38: fbits(2.5 + k), 0x3C: fbits(-1.0), 0x40: fbits(8.0)})), image(read, 0x9C7790, 0x30),
                   globals_region({0xA8F5DC: 0x40600000 + k}), (0xACA350, dword(0x40280000 + k))]
        stubs = [returns(extra, 0x005CABA4, [alloc], args=1), Stub(0x0064DF84, regs=("ecx",), args=2, pop=8),
                 returns(extra, 0x005B8610, [0x40700000 + k], regs=("ecx",), args=1, pop=4),
                 Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",))]
        vectors.append(run(read, 0x0064EDC8, 124, regions, stubs, stack=[0x5000 + k], **extra))
    write("0064EDC8_shard_create.json", vectors)


# 0x0064EA4C / 0x0064EA84 / 0x0064EFF8: the draw.

def draw_stubs(extra):
    """The callees of the model draw."""
    return [Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082DA80), Stub(0x00805CC4, args=1),
            returns(extra, 0x0082E8E4, [0x11110000, 0x22220000], args=1), Stub(0x0082E760, args=1),
            Stub(CALLBACK, args=2)]


def draw_regions(state, archive, direct, callback, angle=0x4321):
    """The object, its globals and the callback's code page."""
    cells = {0x34: 0x40800000, 0x38: fbits(1.5), 0x3C: fbits(-2.0), 0x40: fbits(3.25), 0x60: angle, 0x32E: ("h", state)}
    return [(OBJ, blob(0x400, cells)),
            globals_region({0xA8F5D8: 0x40900000, 0xA8F5DC: archive, 0xA8F5D4: direct, 0xA8F5C0: callback, 0xA8F5C4: 0x33330000, 0xA8F5D0: 0x99999999})]


def draw_vectors(read):
    """0x0064EA4C and 0x0064EFF8 (the guards), 0x0064EA84 (both draw paths, with and without the callback)."""
    vectors = []
    for entry in (0x0064EA4C, 0x0064EFF8):
        for state, archive, direct, callback in [(0, 0, 1, 0), (1, 0x40A00000, 1, 0), (0xFFFF, 0x40A00000, 1, 0), (0x8000, 0x40A00000, 0, CALLBACK),
                                                 (2, 0x40A00000, 0, CALLBACK), (0, 0x40A00000, 1, CALLBACK), (0, 0x40A00000, 0x80000000, 0),
                                                 (0, 0x40A00000, 0, CALLBACK), (0, 0x40A00000, 0, 0), (0, 1, 0, CALLBACK)]:
            extra = {}
            vectors.append(run(read, entry, 44, draw_regions(state, archive, direct, callback), draw_stubs(extra), ecx=OBJ, **extra))
    for direct, callback, angle in [(1, 0, 0), (0, 0, 0xFFFF0000), (0, CALLBACK, 0x12345678), (0xFFFFFFFF, CALLBACK, 1)]:
        extra = {"model": 0x40B00000 + angle % 0x100}
        vectors.append(run(read, 0x0064EA84, 144, draw_regions(0, 0x40A00000, direct, callback, angle), draw_stubs(extra),
                           ecx=OBJ + 0x5C, edx=OBJ + 0x38, registers={"eax": extra["model"]}, **extra))
    write("0064EA4C_shard_draw.json", vectors)


# 0x0064EB14 / 0x0064EB30 / 0x0064F190: the hit effect and the break.

def break_vectors(read):
    """0x0064EB14, 0x0064EB30 and 0x0064F190."""
    vectors = []
    for argument, value in [(0x40C00000, 0x1234), (0, 0xFFFFFFFF)]:
        extra = {}
        regions = [(OBJ, blob(0x400, {0x368: value, 0x38: fbits(1.0), 0x3C: fbits(2.0), 0x40: fbits(3.0)}))]
        vectors.append(run(read, 0x0064EB14, 25, regions, [Stub(0x005C9874, args=3, deref=[(1, 12)])], ecx=OBJ, stack=[argument], **extra))
    pairs = [(0x9C7638, 0x9C7684), (0x9C75A0, 0x9C75EC)]
    templates = [image(read, a, 0x4C) for a in (0x9C7638, 0x9C7684, 0x9C75A0, 0x9C75EC)]
    for entry, size in ((0x0064EB30, 662), (0x0064F190, 662)):
        cases = [(0, [0x40F20000, 0x40F30000], 0), (1, [0x40F20000, 0x40F30000], 0), (2, [0x40F20000, 0x40F30000], 0), (0xFFFF, [0x40F20000, 0x40F30000], 1),
                 (0x8000, [0x40F20000, 0x40F30000], 1), (0, [0x40F20000, 0], 1), (0, [0, 0x40F30000], 0), (0, [0, 0], 1)]
        for state, alloc, which in cases:
            extra = {"alloc": alloc}
            first, second = pairs[which]
            regions = [(OBJ, blob(0x400, {0x38: fbits(100.5), 0x3C: fbits(-20.25), 0x40: fbits(33.0), 0x32E: ("h", state)})),
                       globals_region({0xA8F5D8: 0x40900000 + which, 0xA8F5DC: 0x40A00000, 0xA8F5E4: first, 0xA8F5E0: second}),
                       (0xACA350, dword(0x40280000))] + templates
            stubs = [returns(extra, 0x005B8610, [0x40E00001, 0x40E00002], regs=("ecx",), args=1, pop=4),
                     Stub(0x0050B7A4, args=3, deref=[(0, 12)]), returns(extra, 0x005CABA4, alloc, args=1),
                     Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]), Stub(0x0064DE10, regs=("ecx",))]
            vectors.append(run(read, entry, size, regions, stubs, ecx=OBJ, **extra))
    write("0064EB14_shard_break.json", vectors)


# 0x0064F024 / 0x0064F118 / 0x0064F428: the entry sender, the hit handler and the float defaults.

TABLE = 0x40220000
LINK = 0x40230000
ENTRY_PATCH = [(0x0064F109, b"\xd9\x1d" + dword(RESULT) + b"\x83\xc4\x18\x5f\xc2\x08\x00")]


def entry_vectors(read):
    """0x0064F024: the type guard, the link, every table index edge, and the written-back table words."""
    vectors = []
    cases = [(0x0FFF, LINK, 5), (0x1000, 0, 5), (0x1000, LINK, 5), (0xFFFF, LINK, 0), (0x1234, LINK, 0xB9F), (0x1234, LINK, 0xBA0),
             (0x1234, LINK, 0xFFFF), (0x1234, LINK, 0x8000), (0x0000, LINK, 5), (0x8000, LINK, 1), (0x1001, LINK, 0x7FFF), (0xFFFF, LINK, 0x00B9E)]
    for k, (kind, link, index) in enumerate(cases):
        table = bytearray(fill(0xBA0 * 4 + 8, 0x3C))
        for position in range(0, len(table) - 3, 4):
            struct.pack_into("<HH", table, position, (0x1111 * (position // 4 + 1)) & 0xFFFF, (0x0101 * (position // 4 + 3)) & 0xFFFF)
        regions = [(OBJ, blob(0x400, {0x1C: ("h", kind), 0x80: link, 0x84: 0xBEEF0000 + k})), (LINK, blob(0x20, {4: ("h", index)})),
                   (TABLE, bytes(table)), (0xAB02BC, dword(TABLE)), (0xAAFCA0, dword(0x13572468 + k)), (0xA9C4F4, dword(0x24681357 + k)),
                   image(read, 0x9367D8, 4), (RESULT, bytes(4))]
        stubs = [Stub(0x007B5038, regs=("ecx",), args=1, pop=4, deref=[(0, 4)]), Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 0x10)])]
        vectors.append(run(read, 0x0064F024, 243, regions, stubs, ecx=OBJ, stack=[0x1111, 0x2222], patches=ENTRY_PATCH))
    write("0064F024_shard_entry.json", vectors)


def hit_vectors(read):
    """0x0064F118 and 0x0064F428."""
    vectors = []
    record = 0x40240000
    for word_value in (1, 0, 2, 0xFFFF, 0x8001, 0x10001):
        for flag in (0, 1, 0x100, 0x80000000):
            if word_value not in (1, 0x10001) and flag not in (0, 1):
                continue
            regions = [(OBJ, blob(0x400, {0: VT, 8: 0xEEEE0100 | word_value % 0x100, 0x32E: 0xEE00})), (VT, blob(0x200, {0x144: SLOT})),
                       (record, blob(0x10, {0: word_value}))]
            stubs = [Stub(SLOT, regs=("ecx",)), Stub(0x008113BC, args=1)]
            vectors.append(run(read, 0x0064F118, 119, regions, stubs, ecx=OBJ, stack=[record, flag]))
    vectors.append(run(read, 0x0064F428, 31, [(0xA8F5B4, fill(12, 0x5A))]))
    vectors.append(run(read, 0x0064F428, 31, [(0xA8F5B4, bytes(12))]))
    write("0064F118_shard_hit.json", vectors)


# 0x0064F448 / 0x0064F674: the resource set-ups.

MODEL = 0x40500000
NODE_A, NODE_B, NODE_C = 0x40510000, 0x40520000, 0x40530000
FLAGS_NODE = 0x40540000
ARCHIVE = 0x40550000
AREAS = [0x1B, 0x1C, 0x1D, 0x1E, 0x1F, 0x20, 0x23, 0x24, 0x28, 0x2C, 0x2D, 0xFFFFFFFF, 0x80000000, 0]


def setup_regions():
    """The globals block and the model node chain the set-ups follow."""
    return [globals_region({a: 0x11111111 + a for a in range(GLOBALS, GLOBALS + GLOBALS_SIZE, 4)}), (MODEL, blob(0x40, {0x2C: NODE_A})),
            (NODE_A, blob(0x40, {0x30: NODE_B})), (NODE_B, blob(0x10, {4: NODE_C})), (NODE_C, blob(0x10, {4: 0x2468ACE0})), (FLAGS_NODE, blob(8, {0: 0x00030007}))]


def setup_stubs(extra, area, alloc, alternate=0, node=FLAGS_NODE):
    """The callees of both set-ups."""
    return [returns(extra, 0x00807AC0, [area]), returns(extra, 0x008581C5, [alloc], args=1),
            Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), returns(extra, 0x005B8624, [0x40560000], regs=("ecx",), args=1, pop=4),
            returns(extra, 0x005B8610, [MODEL], regs=("ecx",), args=1, pop=4), returns(extra, 0x008009DC, [0x40570000, 0x40580000], args=1),
            returns(extra, 0x0078B220, [alternate]), returns(extra, 0x0078E9B0, [node], args=2), Stub(0x006086E8, args=5)]


def setup_vectors(read):
    """0x0064F448 and 0x0064F674 for every case of the area table, a failed allocation and the optional callees."""
    vectors = []
    for area in AREAS:
        extra = {}
        vectors.append(run(read, 0x0064F448, 555, setup_regions(), setup_stubs(extra, area, ARCHIVE), **extra))
    for area in (0x24, 0x1C, 0x1E, 0x2D):
        extra = {}
        vectors.append(run(read, 0x0064F448, 555, setup_regions(), setup_stubs(extra, area, 0), **extra))
    for area in AREAS:
        extra = {}
        vectors.append(run(read, 0x0064F674, 674, setup_regions(), setup_stubs(extra, area, ARCHIVE, alternate=area & 1), **extra))
    for area, alternate in ((0x1E, 0), (0x1E, 0x80), (0x2D, 0xFFFFFFFF)):
        extra = {}
        vectors.append(run(read, 0x0064F674, 674, setup_regions(), setup_stubs(extra, area, ARCHIVE, alternate=alternate), **extra))
    extra = {}
    vectors.append(run(read, 0x0064F674, 674, setup_regions(), setup_stubs(extra, 0x1C, ARCHIVE, node=0), **extra))
    for area in (0x24, 0x1C, 0x1E, 0x2D):
        extra = {}
        vectors.append(run(read, 0x0064F674, 674, setup_regions(), setup_stubs(extra, area, 0), **extra))
    write("0064F448_shard_setup.json", vectors)


def generate(read):
    """Write every fixture of this module."""
    construct_vectors(read)
    create_vectors(read)
    draw_vectors(read)
    break_vectors(read)
    entry_vectors(read)
    hit_vectors(read)
    setup_vectors(read)
