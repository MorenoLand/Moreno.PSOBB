"""Batch 216, tag bg: 0x006546F4..0x00655604, the path-following model objects.

Two variants (vtables 0x00B3202C and 0x00B32060) of a model that follows an archive path: constructors, the two factories
(0x006548E4 and 0x00654F04, not in functions.tsv), the resource releases, the steps, the aim along the path and the three draws
(the draw at 0x006546F4 belongs to a neighbouring variant and shares the code shape).
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import STACK, write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
PATH = 0x40300000
MOTION = 0x40310000
GLOBALS = 0xA8F714
GLOBALS_SIZE = 0x14
TUNING = 0x937400
TUNING_SIZE = 0x210
NaN = 0x7FC00000
ENTRY_STACK = STACK - 0x40


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def tuning(read, cells=None):
    """The tuning tables and constants at 0x00937400 from the image, with dword overrides by address."""
    data = bytearray(read(TUNING, TUNING_SIZE))
    for address, value in (cells or {}).items():
        struct.pack_into("<I", data, address - TUNING, value & 0xFFFFFFFF)
    return (TUNING, bytes(data))


def globals_region(cells):
    """The five globals 0x00A8F714..0x00A8F727 (the cells map an address to a dword)."""
    return (GLOBALS, blob(GLOBALS_SIZE, {a - GLOBALS: v for a, v in cells.items()}, 0x5A))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [v & 0xFFFFFFFF for v in values]
    return Stub(ident, ret=[v & 0xFFFFFFFF for v in values], **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


# The constructors, the factories and the releases.

def construct_stubs(extra, motions, rands=None):
    """The callees of both constructors."""
    stubs = [Stub(0x00653C74, regs=("ecx",), args=2, pop=8),
             returns(extra, 0x005B8610, [0x40500001], regs=("ecx",), args=1, pop=4),
             returns(extra, 0x005B8638, motions, regs=("ecx",), args=1, pop=4),
             Stub(0x00656280, regs=("ecx",)), Stub(0x006560A0, regs=("ecx",))]
    if rands is not None:
        stubs.append(returns(extra, 0x008587A5, rands))
    return stubs


VARIANTS = [0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 5]


def construct_vectors(read):
    """0x00654960 and 0x00654F80: every variant clamp edge; the second one with several random draws."""
    vectors = []
    for k, variant in enumerate(VARIANTS):
        extra = {}
        regions = [(OBJ, blob(0x100, {0x84: variant, 0x90: 0x11111111, 0xCC: 0x22222222})), globals_region({0xA8F720: 0x40600000 + k, 0xA8F718: 0x40610000 + k}),
                   tuning(read)]
        stubs = construct_stubs(extra, [0x40500002 + k, 0x40500100 + k])
        vectors.append(run(read, 0x00654960, 231, regions, stubs, ecx=OBJ, stack=[0x1000 + k, 0x2000 + k], **extra))
    for k, (variant, rand) in enumerate(zip(VARIANTS, [0, 0x7FFF, 12345, 1, 0x4000, 0x7FFE, 77, 0x1234])):
        extra = {}
        regions = [(OBJ, blob(0x100, {0x84: variant, 0x90: 0x11111111, 0xCC: 0x22222222})), globals_region({0xA8F720: 0x40600000 + k, 0xA8F718: 0x40610000 + k}),
                   tuning(read)]
        stubs = construct_stubs(extra, [0x40500002 + k, 0x40500100 + k], [rand])
        vectors.append(run(read, 0x00654F80, 308, regions, stubs, ecx=OBJ, stack=[0x1000 + k, 0x2000 + k], **extra))
    extra = {}
    regions = [(OBJ, blob(0x100, {0x84: 1})), globals_region({0xA8F718: 0x40610000}), tuning(read, {0x9375D4: fbits(7.0), 0x9375D0: fbits(-3.5), 0x9375CC: fbits(1e30), 0x9375D8: fbits(2.0)})]
    vectors.append(run(read, 0x00654F80, 308, regions, construct_stubs(extra, [0x40500002, 0x40500003], [0x7FFF]), ecx=OBJ, stack=[1, 2], **extra))
    write("00654960_pathfollow_construct.json", vectors)


def create_vectors(read):
    """0x006548E4 and 0x00654F04, the factories: allocate 0xCC / 0xD0 bytes and construct under the task list."""
    vectors = []
    for entry, size in ((0x006548E4, 124), (0x00654F04, 124)):
        for k, alloc in enumerate([OBJ, OBJ, 0]):
            extra = {}
            regions = [(OBJ, blob(0x100, {0x84: k})), globals_region({0xA8F720: 0x40600000 + k, 0xA8F718: 0x40610000 + k}), tuning(read), (0xACA350, dword(0x40280000 + k))]
            stubs = construct_stubs(extra, [0x40500002 + k, 0x40500100 + k], [0x1234 + k] if entry == 0x00654F04 else None)
            stubs.append(returns(extra, 0x005CABA4, [alloc], args=1))
            vectors.append(run(read, entry, size, regions, stubs, stack=[0x5000 + k], **extra))
    write("006548E4_pathfollow_create.json", vectors)


def release_vectors(read):
    """0x006548A0 and 0x00654EC0: the texture list and the archive, each present or absent."""
    vectors = []
    for entry in (0x006548A0, 0x00654EC0):
        for textures, archive in [(0, 0), (0x40700000, 0), (0, 0x40710000), (0x40700000, 0x40710000)]:
            cells = {0xA8F714: textures, 0xA8F71C: textures, 0xA8F718: archive, 0xA8F720: archive}
            if entry == 0x006548A0:
                cells[0xA8F714] = 0xDEAD0001
                cells[0xA8F718] = 0xDEAD0002
            else:
                cells[0xA8F71C] = 0xDEAD0003
                cells[0xA8F720] = 0xDEAD0004
            stubs = [Stub(0x00829DE0, regs=("ecx",)), Stub(0x0082E960, args=1), Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
            vectors.append(run(read, entry, 67, [globals_region(cells)], stubs))
    write("006548A0_pathfollow_release.json", vectors)


# The three draws.

def draw_stubs(extra, debug):
    """The callees of the draws and of the debug trail."""
    return [returns(extra, 0x004F7C84, [debug]), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00830C04, regs=("ecx", "edx")), Stub(0x0083046C, args=3), Stub(0x0082DA80),
            Stub(0x008304C8, regs=("ecx",), args=1, pop=4), Stub(0x0082FACC, regs=("ecx", "edx"), args=3, pop=0xC), Stub(0x0061CDB0, args=4)]


DRAWS = [(0x006546F4, 0xA8F724, 0x937440, 0x9375FC, 0x9375F8), (0x00654D14, 0xA8F71C, 0x937420, 0x9375E8, 0x9375E4), (0x00655458, 0xA8F714, 0x937400, 0x9375B0, 0x9375AC)]


def draw_vectors(read):
    """The three draws: the debug mode and its suppression, and trails of different lengths, start values and steps."""
    vectors = []
    cases = [(0, 0, 3, 0.0, 1.0), (1, 5, 3, 0.0, 1.0), (2, 0, 3, 0.0, 1.0), (1, 0, 3, 0.0, 1.0), (1, 0, 1, 0.0, 1.0), (1, 0, 4, -0.5, 0.75),
             (1, 0, 0, 0.0, 3e9), (1, 0, 3, 10.0, 1.0), (1, 0, 3, struct.unpack("<f", struct.pack("<I", NaN))[0], 1.0), (0xFFFFFFFF, 0, 3, 0.0, 1.0),
             (1, 0, 2, 1.0, 0.5)]
    for entry, texture, table, start, step in DRAWS:
        for k, (debug, suppress, count, first, increment) in enumerate(cases):
            extra = {}
            cells = {0x38: fbits(1.5), 0x3C: fbits(-2.0), 0x40: fbits(3.25), 0x60: 0x4321 + k, 0x98: 0x40500001, 0x9C: MOTION, 0xA0: PATH, 0xA8: fbits(2.5),
                     0xAC: fbits(4.0), 0xB0: fbits(5.0), 0xB4: fbits(-6.0), 0xB8: 0x1111 + k, 0xC0: 0xFFFF0000 + k}
            regions = [(OBJ, blob(0x100, cells)), globals_region({texture: 0x40800000 + k}), (0xA16380, dword(suppress)), (PATH, blob(0x20, {4: count})),
                       (MOTION, blob(0x20, {4: 9})), tuning(read, {start: struct.unpack("<I", struct.pack("<f", first))[0], step: fbits(increment)})]
            vectors.append(run(read, entry, 428, regions, draw_stubs(extra, debug), ecx=OBJ, **extra))
    write("006546F4_pathfollow_draw.json", vectors)


# The aim and the steps.

def locals_base(entry):
    """The address of the 0x44-byte local block of the aim, by the entry whose run reaches it."""
    if entry in (0x00654AD0, 0x00655214):
        return ENTRY_STACK - 0x50
    if entry == 0x00654A48:
        return ENTRY_STACK - 0x60
    return ENTRY_STACK - 0xE4


def aim_stubs(extra, entry, first, second, ahead_result, angles, steps, difference):
    """The callees of the aim; the two sampled points are stored where the original's local records are."""
    base = locals_base(entry)
    stores = [(base + 4 * k, struct.unpack("<I", struct.pack("<f", v))[0] if isinstance(v, float) else v) for k, v in enumerate(list(first) + list(second))]
    extra["first"] = [v & 0xFFFFFFFF for v in (struct.unpack("<I", struct.pack("<f", v))[0] if isinstance(v, float) else v for v in first)]
    extra["second"] = [v & 0xFFFFFFFF for v in (struct.unpack("<I", struct.pack("<f", v))[0] if isinstance(v, float) else v for v in second)]
    extra["angles"] = [angles[0] & 0xFFFFFFFF, angles[1] & 0xFFFFFFFF]
    return [returns(extra, 0x00653FC4, [0x11110000, ahead_result], regs=("ecx",), args=4, pop=0x10, stores=[(a, v & 0xFFFFFFFF) for a, v in stores]),
            Stub(0x0082F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
            Stub(0x007A8D98, args=3, deref=[(0, 12)], writes=[(1, angles[1]), (2, angles[0])]),
            returns(extra, 0x007A8C74, steps, args=3), returns(extra, 0x007A900C, [difference], args=2)]


POINTS = [((1.0, 2.0, 3.0), (4.0, 2.5, -1.0)), ((0.0, 0.0, 0.0), (0.0, 0.0, 0.0)), ((-5.5, 1.0, 7.25), (-5.5, 3.0, -7.25)), ((1e30, 0.0, -1e30), (-1e30, 1.0, 1e30)),
          ((0.125, 0.0, 0.0), (0.125000015, 0.0, 1e-8)), ((10.0, 0.0, 10.0), (2.0, 0.0, 14.0)), ((0.0, 0.0, 5.0), (0.0, 0.0, 5.0)),
          ((1.0, 0.0, 1.0), (struct.unpack("<f", struct.pack("<I", NaN))[0], 0.0, 2.0))]
DIFFERENCES = [0x31, 0x30, -0x30, -0x31, 0x7FFF, -0x8000, 0, 1]
BANKS = [(0, 0), (0x500, -0x100), (-0x1F00, -0x1E0), (0x100, 0x300), (-0x2000, -0x40), (0x1FF0, 0x1F0), (0x7FFFFFF0, 0x7FFFFFF0), (-0x7FFFFFF0, -0x200)]
FLAGS_BANKS = [(0x100, 5), (0x101, -5), (0x200, 9), (-0x100, 0x40), (-0x101, 0), (-0x300, 1), (0x80000000, 1), (0, 7)]


def int_bits(value):
    """The dword of a signed or unsigned integer."""
    return value & 0xFFFFFFFF


def aim_object(variant, time, heading, pitch, bank, velocity, k=0):
    """The object record the aim reads."""
    return blob(0x100, {0x98: 0x40500001, 0x9C: MOTION, 0xA0: PATH, 0xA4: fbits(time), 0xA8: fbits(0.5), 0xB8: heading, 0xBC: pitch, 0xC0: int_bits(bank),
                        0xC4: int_bits(velocity), 0xC8: variant, 0xAC: 0x01010101, 0xB0: 0x02020202, 0xB4: 0x03030303, 0xCC: 0x00000002})


def aim_vectors(read):
    """0x00654AD0 and 0x00655214: every bank branch with its limits, the sampled points and the second sample's result."""
    vectors = []
    for entry in (0x00654AD0, 0x00655214):
        for k, difference in enumerate(DIFFERENCES):
            for j, (bank, velocity) in enumerate(BANKS if k % 2 == 0 else FLAGS_BANKS):
                extra = {}
                first, second = POINTS[(k + j) % len(POINTS)]
                regions = [(OBJ, aim_object(j % 3, 1.25 + k, 0x1000 + 7 * k, 0x2000 + j, bank, velocity)), tuning(read), (PATH, blob(0x20, {4: 5})), (MOTION, blob(0x20, {4: 5}))]
                stubs = aim_stubs(extra, entry, first, second, (j % 3) and 1, [0x7777 + k, 0x1234 + 17 * j], [0xAAA0 + k, 0xBBB0 + j], difference)
                vectors.append(run(read, entry, 578, regions, stubs, ecx=OBJ, **extra))
    write("00654AD0_pathfollow_aim.json", vectors)


def step_stubs(extra, entry, **kwargs):
    """The aim's callees (see aim_stubs)."""
    return aim_stubs(extra, entry, **kwargs)


def step_vectors(read):
    """0x00654A48 and 0x006550B4: the path time and frame advances, the end resets, and the second one's countdown."""
    vectors = []
    cases = [(0, 0.5, 0.25, 6, 1, 0x10, 0), (1, 1.5, 4.5, 6, 0, 0x20, 1), (2, 0.0, 5.0, 6, 1, 0x30, 2), (0, 2.0, 0.0, 1, 1, 0x40, 3), (1, -1.0, -3.0, 0, 0, 0x50, 4),
             (2, 1e9, 1e9, 9, 1, 0x60, 5), (0, 0.5, 4.5, 6, 0, 0x31, 6), (1, 0.0, 3.4, 6, 1, 0x32, 7)]
    for entry, aim_size in ((0x00654A48, 133), (0x006550B4, 349)):
        for k, (variant, time, frame, count, ahead_result, difference, point) in enumerate(cases):
            for countdown in ([2] if entry == 0x00654A48 else [5, 1, 0, 0xFFFFFFFD, 0x80000000]):
                extra = {}
                first, second = POINTS[point]
                cells = {0x98: 0x40500001, 0x9C: MOTION, 0xA0: PATH, 0xA4: fbits(time), 0xA8: fbits(frame), 0xB8: 0x1000, 0xBC: 0x2000, 0xC0: 0x40, 0xC4: 0x10, 0xC8: variant,
                         0xCC: countdown, 0x38: fbits(1.5), 0x3C: fbits(-2.0), 0x40: fbits(3.25), 0x60: 0x4321 + k, 0xAC: 0x01010101, 0xB0: 0x02020202, 0xB4: 0x03030303}
                regions = [(OBJ, blob(0x100, cells)), tuning(read), (PATH, blob(0x20, {4: 5})), (MOTION, blob(0x20, {4: count}))]
                stubs = step_stubs(extra, entry, first=first, second=second, ahead_result=ahead_result, angles=[0x7777 + k, 0x1234 + k], steps=[0xAAA0 + k, 0xBBB0 + k],
                                   difference=difference)
                if entry == 0x006550B4:
                    stubs += [Stub(0x00830CD8, regs=("ecx",)), Stub(0x008316B4, regs=("ecx", "edx")), Stub(0x00830AA0, regs=("ecx", "edx"), args=1, pop=4),
                              Stub(0x00814298, args=4), Stub(0x0082D8BC, regs=("ecx", "edx")), returns(extra, 0x008587A5, [0x1234 + 0x111 * k, 0x7FFF])]
                vectors.append(run(read, entry, aim_size, regions, stubs, ecx=OBJ, **extra))
    write("00654A48_pathfollow_step.json", vectors)


def generate(read):
    """Write every fixture of this module."""
    construct_vectors(read)
    create_vectors(read)
    release_vectors(read)
    draw_vectors(read)
    aim_vectors(read)
    step_vectors(read)
