"""Batch 222, tag bs: 0x00660F68..0x00661FC8, the emitter effect object and its definition table, the scale clamp task object and the proximity toggle entities.

The emitter effect object (vtable 0x00B33970) and its definition table (0x00B339D0), the scale clamp task object (0x00B33A50) with its factory at
0x00661728 and the proximity toggle entity family (0x00B33E98 .. 0x00B34088) with its factory at 0x00661E48. The two factories and the emitter effect
factory at 0x00661158 are not listed in functions.tsv. Every callee outside the range is a logging stub; the functions inside the range run for real.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OBJ2 = 0x40210000
AUX = 0x40220000
AUX2 = 0x40230000
PLAYER = 0x40240000
TASK = 0x40300000
RECS = 0x40400000
TBL = 0x40500000
NAME = 0x40100000
FILE_END = 0x40600000
NaN = 0x7FC00000


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword, or ("h", value) to a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host as call_XXXXXXXX."""
    values = [v & 0xFFFFFFFF for v in values]
    extra["call_%08X" % ident] = values
    return Stub(ident, ret=values, **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


# The emitter effect object.

def effect_stubs(extra, live=1, suppressed=0, root=0x41200000, view=0, valid=1, task=TASK, alloc=OBJ2, log=4):
    """The callees of the emitter effect object and its factories."""
    return [
        returns(extra, 0x8173B4, [live], regs=("ecx",)),
        Stub(0x508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
        Stub(0x508DD0, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
        Stub(0x508DAC, regs=("ecx",), args=1, pop=4),
        Stub(0x508DEC, regs=("ecx",), args=1, pop=4),
        Stub(0x508F08, regs=("ecx",), args=1, pop=4),
        returns(extra, 0x509DC4, [task], args=4, deref=[(0, 12), (1, 12)]),
        Stub(0x830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)]),
        returns(extra, 0x82DC9C, [root], args=1, pop=4, st0=True),
        returns(extra, 0x7BA468, [view], regs=("ecx",), args=2, pop=8),
        Stub(0x82EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x660A1C, regs=("ecx",), args=2, pop=8),
        returns(extra, 0x660CE4, [valid], args=1, pop=4),
        Stub(0x660D00, regs=("ecx",)),
        returns(extra, 0x660F20, [suppressed], regs=("ecx",)),
        Stub(0x660F38, regs=("ecx",)),
        Stub(0x61CDB0, args=log),
        returns(extra, 0x5CABA4, [alloc], args=1),
    ]


def effect_object(cells=None):
    """An emitter effect object body with the vtable and recognizable fields."""
    base = {0: 0xB33970, 0x90: TASK, 0x9C: 0, 0x70: 0x3F800000, 0x94: fb(9.0), 0x88: 0x00050003, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0),
            0x5C: 0x11, 0x60: 0x22, 0x64: 0x33, 0x50: fb(4.0), 0x54: fb(5.0), 0x58: fb(6.0), 8: ("h", 0x0100), 0x8A: ("h", 0), 0x98: ("h", 0), 0x9A: ("h", 0)}
    base.update(cells or {})
    return blob(0x100, base)


def effect_regions(read, cells=None):
    """The object and its vtable."""
    return [(OBJ, effect_object(cells)), image(read, 0xB33970, 0x40)]


def update_vectors(read):
    """0x00660F68, 0x00660FD4, 0x00661054, 0x0066107C, 0x006610A0, 0x00661124 and 0x0066167C."""
    vectors = []
    timers = [(0, 0), (5, 0), (5, 3)]
    for task, live in ((0, 1), (TASK, 0)):
        for released in (0x0100, 0x0101):
            extra = {}
            vectors.append(run(read, 0x00660F68, 108, effect_regions(read, {0x90: task, 8: ("h", released)}), effect_stubs(extra, live=live), ecx=OBJ, **extra))
    for flags in (0, 1, 0x40000000, 0x80000000, 0x80000001, 0x40000001):
        for suppressed in (0, 1):
            for view in (0, 1):
                for lifetime, counter in timers:
                    extra = {}
                    cells = {0x9C: flags, 0x8A: ("h", lifetime), 0x98: ("h", counter)}
                    vectors.append(run(read, 0x00660F68, 108, effect_regions(read, cells), effect_stubs(extra, suppressed=suppressed, view=view), ecx=OBJ, **extra))
    for flags in (0, 2):
        for delay in (1, 0xFFFF):
            extra = {}
            cells = {0x9C: flags, 0x9A: ("h", delay), 0x8A: ("h", 4), 0x98: ("h", 2)}
            vectors.append(run(read, 0x00660F68, 108, effect_regions(read, cells), effect_stubs(extra), ecx=OBJ, **extra))
    for flags in (0, 0x80000000):
        for suppressed in (0, 1):
            for view in (0, 1):
                for lifetime, counter in timers:
                    for delay in (0, 2):
                        extra = {}
                        cells = {0x9C: flags, 0x8A: ("h", lifetime), 0x98: ("h", counter), 0x9A: ("h", delay), 8: ("h", 0x0101)}
                        vectors.append(run(read, 0x00660FD4, 128, effect_regions(read, cells), effect_stubs(extra, suppressed=suppressed, view=view, root=0x40490FDB), ecx=OBJ, **extra))
    for root in (0, 0x7FC00000, 0xC1200000):
        extra = {}
        cells = {0x94: root}
        vectors.append(run(read, 0x00660FD4, 128, effect_regions(read, cells), effect_stubs(extra, root=root), ecx=OBJ, **extra))
    for flags in (0, 0x100, 0x80000000):
        for suppressed in (0, 1):
            for view in (0, 1):
                for lifetime, counter in timers:
                    for delay in (0, 1, 0xFFFF):
                        extra = {}
                        cells = {0x9C: flags, 0x8A: ("h", lifetime), 0x98: ("h", counter), 0x9A: ("h", delay), 8: ("h", 0x0101)}
                        vectors.append(run(read, 0x006610A0, 131, effect_regions(read, cells), effect_stubs(extra, suppressed=suppressed, view=view), ecx=OBJ, **extra))
    for lifetime in (0, 1, 7):
        for counter in (0, 1, 0xFFFF):
            for flags in (0, 1):
                extra = {}
                cells = {0x8A: ("h", lifetime), 0x98: ("h", counter), 0x9C: flags, 8: ("h", 0x0100)}
                vectors.append(run(read, 0x00661054, 39, effect_regions(read, cells), effect_stubs(extra), ecx=OBJ, **extra))
    for shown in (0, 0x3F800000, 0xFFFFFFFF, 0x12345678):
        for flags in (0, 1, 0xFFFFFFFD):
            extra = {}
            vectors.append(run(read, 0x0066107C, 34, effect_regions(read, {0x70: shown, 0x9C: flags}), effect_stubs(extra), ecx=OBJ, **extra))
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000002):
        extra = {}
        vectors.append(run(read, 0x0066167C, 56, effect_regions(read, {0x9C: flags, 8: ("h", 0x0100)}), effect_stubs(extra), ecx=OBJ, **extra))
    for task in (0, TASK):
        for matrix in (0, 0x40260000, 0xFFFFFFFF):
            extra = {}
            vectors.append(run(read, 0x00661124, 49, effect_regions(read, {0x90: task}), effect_stubs(extra), ecx=OBJ, stack=[matrix], **extra))
    write("00660F68_emitter_effect.json", vectors)


EFFECT_IDS = [0, fb(5.7), fb(-1.0), fb(575.0), fb(576.0), fb(1.0e10), NaN, fb(-2.5)]


def factory_vectors(read):
    """0x00661158 and 0x006614CC."""
    vectors = []
    globals_ = [(0xACA350, dword(0x40A00000)), (0x9C883C, dword(0x1234ABCD))]
    extra = {}
    vectors.append(run(read, 0x00661158, 328, [(OBJ2, blob(0x100)), *globals_], effect_stubs(extra, alloc=0), stack=[0x5000], **extra))
    for k, bits in enumerate(EFFECT_IDS):
        for valid in (0, 1):
            extra = {}
            regions = [(OBJ2, blob(0x100, {0x68: bits, 8: ("h", 0x0100), 0x9C: 0x55555555})), *globals_]
            vectors.append(run(read, 0x00661158, 328, regions, effect_stubs(extra, valid=valid), stack=[0x5000 + k], **extra))
    extra = {}
    vectors.append(run(read, 0x00661158, 328, [(OBJ2, blob(0x100, {0x68: fb(7.0), 8: ("h", 0x0100)})), *globals_], effect_stubs(extra, task=0), stack=[0x5100], **extra))
    positions = [(AUX, struct.pack("<3f", 0.5, 1.5, -2.5)), (AUX2, struct.pack("<3I", 0xFFFF, 0x10000, 0xFFFFFFFF))]
    cases = [(0, 0), (AUX, 0), (0, AUX2), (AUX, AUX2)]
    for k, (position, offsets) in enumerate(cases):
        for valid, task in ((1, TASK), (0, TASK), (1, 0)):
            extra = {}
            cells = {0x68: fb(12.0), 8: ("h", 0x0100), 0x5C: 0x0000FFFF, 0x60: 0x7FFFFFFF, 0x64: 3, 0x9C: 0x77777777}
            regions = [(OBJ2, blob(0x100, cells)), *globals_, *positions]
            stubs = effect_stubs(extra, valid=valid, task=task)
            vectors.append(run(read, 0x006614CC, 397, regions, stubs, stack=[0x40A00000 + k, 0x40B00000 + k, position, offsets], **extra))
    for bits in (fb(-3.5), NaN, fb(1.0e10)):
        extra = {}
        cells = {0x68: bits, 8: ("h", 0x0100)}
        vectors.append(run(read, 0x006614CC, 397, [(OBJ2, blob(0x100, cells)), *globals_, *positions], effect_stubs(extra), stack=[0x40A10000, 0x40B10000, AUX, AUX2], **extra))
    extra = {}
    vectors.append(run(read, 0x006614CC, 397, [(OBJ2, blob(0x100)), *globals_], effect_stubs(extra, alloc=0), stack=[1, 2, 3, 4], **extra))
    write("00661158_emitter_effect_factories.json", vectors)


# The definition table.

def records(entries):
    """Definition records: (key word, kind byte) pairs."""
    data = bytearray()
    for index, (key, kind) in enumerate(entries):
        record = bytearray(fill(0x44, 0x10 + index))
        struct.pack_into("<H", record, 0xA, key & 0xFFFF)
        record[0x34] = kind & 0xFF
        data += record
    return bytes(data)


def simulate_groups(entries, count):
    """The number of groups the constructor builds, including the quirk of a first record keyed -1 that raises the loop bound."""
    groups, previous, index = 0, -1, 0
    extra_filler = struct.unpack("<h", b"\xee\xee")[0]
    while index < count:
        key = entries[index][0] if index < len(entries) else extra_filler
        key = struct.unpack("<h", struct.pack("<H", key & 0xFFFF))[0]
        if previous != key:
            groups += 1
            previous = key
        elif groups == 0:
            count += 1
        index += 1
    return groups


def table_vectors(read):
    """0x006612A0, 0x00661430, 0x00661448 and 0x0066165C."""
    vectors = []
    cases = [
        (0, [(1, 0)]),
        (67, [(1, 0)]),
        (68, [(1, 0)]),
        (68 * 3, [(1, 0), (1, 1), (1, 2)]),
        (68 * 5 + 40, [(1, 0), (2, 1), (2, 2), (3, 3), (1, 4)]),
        (68 * 4, [(0xFFFF, 0), (5, 1), (5, 2), (7, 3)]),
        (68 * 3, [(0xFFFF, 0), (0xFFFF, 1), (9, 2)]),
        (68 * 2, [(0x8000, 0), (0x7FFF, 1)]),
        (68 * 6, [(4, 0), (4, 1), (4, 2), (3, 3), (3, 4), (3, 5)]),
    ]
    extra = {}
    stubs = [returns(extra, 0x5B9328, [0xFFFFFFFF], args=1), Stub(0x61CDB0, args=2)]
    vectors.append(run(read, 0x006612A0, 400, [(OBJ, blob(0x40))], stubs, ecx=OBJ, stack=[NAME], **extra))
    extra = {}
    stubs = [returns(extra, 0x5B9328, [0x80000000], args=1), Stub(0x61CDB0, args=2)]
    vectors.append(run(read, 0x006612A0, 400, [(OBJ, blob(0x40))], stubs, ecx=OBJ, stack=[NAME + 8], **extra))
    extra = {}
    stubs = [returns(extra, 0x5B9328, [68 * 2], args=1), returns(extra, 0x8581C5, [0], args=1), Stub(0x61CDB0, args=1)]
    vectors.append(run(read, 0x006612A0, 400, [(OBJ, blob(0x40))], stubs, ecx=OBJ, stack=[NAME + 16], **extra))
    for k, (size, entries) in enumerate(cases):
        count = size * 0xF0F0F0F1 >> 38
        data = records(entries[:count])
        groups = simulate_groups(entries, count)
        extra = {}
        stubs = [returns(extra, 0x5B9328, [size], args=1), Stub(0x5B9910, args=2), returns(extra, 0x8581C5, [RECS, TBL], args=1),
                 Stub(0x86B6B8, args=3, deref=[(1, 12 * groups)]), Stub(0x61CDB0, args=2)]
        regions = [(OBJ, blob(0x40, {4: 0x11111111, 8: 0x22222222})), (RECS, data.ljust(0x800, b"\xee")), (TBL, blob(0x400))]
        vectors.append(run(read, 0x006612A0, 400, regions, stubs, ecx=OBJ, stack=[NAME + 0x20 + k], **extra))
    for first, second in ((0, 0), (RECS, 0), (0, TBL), (RECS, TBL), (1, 1)):
        vectors.append(run(read, 0x00661430, 23, [(OBJ, blob(0x40, {4: first, 8: second}))], ecx=OBJ))
    entries = [(1, 0x10), (1, 0x11), (2, 0x20), (2, 0x21), (2, 0x22), (3, 0x30), (1, 0x40), (1, 0x41)]
    recs = records(entries)
    groups = [(1, 0, 2), (2, 2, 3), (3, 5, 1), (1, 6, 2)]
    table = b"".join(struct.pack("<iII", key, RECS + first * 0x44, count) for key, first, count in groups) + struct.pack("<iII", -1, 0, 0)
    globals_ = [(0xACA350, dword(0x40A00000)), (0x9C883C, dword(0x1234ABCD))]
    positions = [(AUX, struct.pack("<3f", 0.5, 1.5, -2.5)), (AUX2, struct.pack("<3I", 3, 4, 5))]
    lookups = [(1, 0x10), (1, 0x11), (2, 0x22), (2, 0x20), (3, 0x30), (1, 0x41), (1, 0x40), (3, 0x31), (4, 0x10), (2, 0x120), (0, 0x10), (1, 0xFFFFFF10),
               (0xFFFFFFFF, 0x10)]
    for k, (key, kind) in enumerate(lookups):
        extra = {}
        regions = [(OBJ, blob(0x40, {4: RECS, 8: TBL})), (RECS, recs.ljust(0x400, b"\xee")), (TBL, table.ljust(0x100, b"\xee")), (OBJ2, blob(0x100, {0x68: fb(8.0), 8: ("h", 0x0100)})),
                   *globals_, *positions]
        stack = [0x40A00000 + k, key, kind, AUX if k % 2 == 0 else 0, AUX2 if k % 3 == 0 else 0]
        vectors.append(run(read, 0x00661448, 132, regions, effect_stubs(extra), ecx=OBJ, stack=stack, **extra))
    empty = struct.pack("<iII", -1, 0, 0)
    for table_bytes in (empty, struct.pack("<iII", 0xFFFF & 0xFFFFFFFF, RECS, 1) + empty, struct.pack("<iII", -5, RECS, 1) + empty):
        extra = {}
        regions = [(OBJ, blob(0x40, {4: RECS, 8: TBL})), (RECS, recs.ljust(0x400, b"\xee")), (TBL, table_bytes.ljust(0x100, b"\xee")), (OBJ2, blob(0x100, {0x68: fb(8.0), 8: ("h", 0x0100)})),
                   *globals_, *positions]
        vectors.append(run(read, 0x00661448, 132, regions, effect_stubs(extra), ecx=OBJ, stack=[0x40A00000, 0xFFFF, 0x10, AUX, AUX2], **extra))
    for first, second in ((0, 0), (RECS, 0), (0, TBL)):
        extra = {}
        vectors.append(run(read, 0x00661448, 132, [(OBJ, blob(0x40, {4: first, 8: second}))], effect_stubs(extra), ecx=OBJ, stack=[1, 2, 3, 4, 5], **extra))
    for seed in (0xEE, 0x00):
        vectors.append(run(read, 0x0066165C, 31, [(0xA8FA48, fill(12, seed))]))
    write("006612A0_emitter_effect_table.json", vectors)


# The scale clamp task object.

def clamp_vectors(read):
    """0x006616B4, 0x006616D8, 0x00661728 and 0x006617A4."""
    vectors = []
    minimum = struct.unpack("<I", read(0x938FE4, 4))[0]
    stubs = [Stub(0x7BA278, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x006616B4, 33, [(OBJ, blob(0x100))], stubs, ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x006616D8, 77, [(OBJ, blob(0x100))], stubs, ecx=OBJ))
    globals_ = [(0x9C8840, dword(0x5678CDEF)), (0xACA348, dword(0x40A20000)), (0x938FE4, dword(minimum)), image(read, 0xB33A50, 0x40)]
    scales = [minimum, (minimum - 1) & 0xFFFFFFFF, minimum + 1, 0, fb(-1.0), fb(1.0e20), NaN, 0x80000000, 0xFF800000, 0x7F800000]
    counts = [0, 1, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 5]
    for k, scale in enumerate(scales):
        for count in counts[k % 3:: 3] or counts[:1]:
            cells = {0x68: scale, 0x84: count, 8: ("h", 0x0100 + k)}
            vectors.append(run(read, 0x006617A4, 179, [(OBJ, blob(0x100, cells)), *globals_], stubs, ecx=OBJ, stack=[0x40A30000 + k, 0x7000 + k]))
    for count in counts:
        vectors.append(run(read, 0x006617A4, 179, [(OBJ, blob(0x100, {0x68: fb(2.0), 0x84: count, 8: ("h", 0xFFFF)})), *globals_], stubs, ecx=OBJ, stack=[1, 2]))
    for alloc in (0, OBJ):
        extra = {}
        regions = [(OBJ, blob(0x100, {0x68: fb(0.25), 0x84: 3})), *globals_]
        vectors.append(run(read, 0x00661728, 124, regions, stubs + [returns(extra, 0x5CABA4, [alloc], args=1)], stack=[0x6000 + alloc & 0xFFFF], **extra))
    write("006616B4_scale_clamp.json", vectors)


# The proximity toggle entities.

def toggle_object(cells=None, vtable=0xB33ED4):
    """A proximity toggle entity body."""
    base = {0: vtable, 0xAC: fb(5.0), 0xB4: 1, 0xB8: 0, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x1C: ("h", 0x1234), 0x68: fb(6.5), 0x84: 0x99}
    base.update(cells or {})
    return blob(0x100, base)


def destroy_vectors(read):
    """0x00661858 .. 0x00661C98: the destructors and the deleting wrappers."""
    vectors = []
    for seed in (0xEE, 0x00):
        vectors.append(run(read, 0x00661858, 31, [(0xA8FA60, fill(12, seed))]))
    singleton_vt = 0x40270000
    singleton = 0x40280000
    stubs = [Stub(0x7B4AEC, regs=("ecx",)), Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x5C2F74, args=1), Stub(0x8171E8, regs=("ecx",)),
             Stub(0x662858, regs=("ecx",), args=1, pop=4)]
    flags_values = (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF)
    for entry, size in ((0x00661878, 33), (0x0066189C, 100), (0x00661954, 100), (0x006619B8, 33), (0x00661A44, 100), (0x00661AA8, 100), (0x00661B0C, 100),
                        (0x00661B70, 33), (0x00661C0C, 33), (0x00661C98, 100)):
        for flags in flags_values:
            count = 5 if flags & 1 else 0x80000000
            regions = [(OBJ, blob(0x100)), (0xA8FA7C, dword(count)), (0xA8FA80, dword(0))]
            vectors.append(run(read, entry, size, regions, stubs, ecx=OBJ, stack=[flags]))
    for entry, size in ((0x00661900, 84), (0x006619DC, 102), (0x00661C30, 102)):
        for count in (0, 1, 0x80000000):
            vectors.append(run(read, entry, size, [(OBJ, blob(0x100)), (0xA8FA7C, dword(count))], stubs, ecx=OBJ))
    for slot in (0, singleton):
        regions = [(OBJ, blob(0x100)), (0xA8FA7C, dword(3)), (0xA8FA80, dword(slot)), (singleton, blob(0x40, {0: singleton_vt})), (singleton_vt, dword(0x662858) + fill(0x3C))]
        for entry, size, args in ((0x00661B94, 117, ()), (0x00661B70, 33, (1,)), (0x00661B70, 33, (0,))):
            vectors.append(run(read, entry, size, regions, stubs, ecx=OBJ, stack=list(args)))
    write("00661858_proximity_toggle_destroy.json", vectors)


def toggle_stubs(extra, view=0, wants=0, created=0, live=1, player=PLAYER, distance=fb(4.0), entity_id=0x77, alloc=OBJ2):
    """The callees of the proximity toggle entities."""
    return [
        returns(extra, 0x7BA468, [view], regs=("ecx",), args=2, pop=8),
        Stub(0x61CDB0, args=3),
        returns(extra, 0x8173B4, [live], regs=("ecx",)),
        returns(extra, 0x662060, [wants], regs=("ecx",)),
        returns(extra, 0x662724, [created], regs=("ecx",)),
        returns(extra, 0x68D5A8, [player], args=1),
        returns(extra, 0x78EA2C, [distance], args=2, deref=[(0, 12), (1, 12)], st0=True),
        Stub(0x7B4B48, regs=("ecx",), args=1, pop=4),
        Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
        returns(extra, 0x7BA898, [entity_id], args=1),
        returns(extra, 0x5CABA4, [alloc], args=1),
    ]


def toggle_regions(read, cells=None, vtable=0xB33F10, extra_regions=()):
    """The object, its vtable and the globals the family reads."""
    return [(OBJ, toggle_object(cells, vtable)), image(read, vtable, 0x40), image(read, 0x939058, 4), (0xA9C4F4, dword(2)), (PLAYER, blob(0x100, {0x38: fb(8.0), 0x3C: fb(9.0), 0x40: fb(10.0)})),
            *extra_regions]


def toggle_vectors(read):
    """0x00661CFC .. 0x00661EEC."""
    vectors = []
    for view in (0, 1):
        for radius in (fb(5.0), fb(0.0), fb(-3.0), fb(1.0e30), NaN):
            extra = {}
            vectors.append(run(read, 0x00661CFC, 67, toggle_regions(read, {0xAC: radius}), toggle_stubs(extra, view=view), ecx=OBJ, **extra))
    for task in (0, TASK):
        for live in (0, 1):
            for wants in (0, 1):
                for created in (0, 0x40290000):
                    extra = {}
                    vectors.append(run(read, 0x00661D40, 76, toggle_regions(read, {0xB8: task}), toggle_stubs(extra, live=live, wants=wants, created=created), ecx=OBJ, **extra))
    for toggle in (0, 1, 2):
        for distance in (fb(3.0), fb(25.0), fb(30.0), fb(0.0), NaN):
            for radius in (fb(5.0), fb(-5.0), fb(0.0), fb(1.0e20)):
                extra = {}
                cells = {0xB4: toggle, 0xAC: radius}
                vectors.append(run(read, 0x00661D8C, 25, toggle_regions(read, cells), toggle_stubs(extra, distance=distance), ecx=OBJ, **extra))
    for toggle in (0, 1):
        for player in (0, PLAYER):
            for distance in (fb(2.0), fb(16.0), NaN):
                extra = {}
                vectors.append(run(read, 0x00661DA8, 97, toggle_regions(read, {0xB4: toggle}), toggle_stubs(extra, player=player, distance=distance), ecx=OBJ, stack=[fb(4.0)], **extra))
    for player in (0, PLAYER):
        for distance in (fb(0.0), fb(15.9), fb(16.0), fb(16.1), fb(-1.0), NaN, 0x7F800000):
            for radius in (fb(16.0), fb(0.0), fb(-4.0), NaN):
                extra = {}
                vectors.append(run(read, 0x00661E0C, 59, toggle_regions(read, {}), toggle_stubs(extra, player=player, distance=distance), ecx=OBJ, stack=[radius], **extra))
    globals_ = [(0x9C8844, dword(0x31323334)), (0x9C8848, dword(0x41424344)), (0xA8FA7C, dword(7)), (0xA8FA80, dword(0x402A0000)), (0xA8FA94, dword(0xFFFF)),
                image(read, 0xB33E98, 0x40)]
    for entry, size, with_parent in ((0x00661EEC, 217, True), (0x00661EC4, 39, True)):
        for ident in (0xFFFF, 0x1234, 0):
            for number in (0, 0xFFFF, 0x1234):
                extra = {}
                cells = {0x1C: ("h", ident), 0x68: fb(12.5), 0x84: 0xCAFE0000 + number, 0xB4: 0x5555, 0xB8: 0x6666, 0xAC: 0x7777, 0xB0: 0x8888}
                regions = [(OBJ, toggle_object(cells, 0xDEAD0000)), *globals_[:3], (0xA8FA94, dword(number)), (0xA8FA80, dword(0x402A0000)), globals_[5]]
                vectors.append(run(read, entry, size, regions, toggle_stubs(extra, entity_id=0x1A2B3C4D + ident), ecx=OBJ, stack=[0x40A40000 + ident, 0x7100 + number], **extra))
    for alloc in (0, OBJ2):
        extra = {}
        cells = {0x1C: ("h", 0xFFFF), 0x68: fb(2.5), 0x84: 4}
        regions = [(OBJ2, toggle_object(cells, 0xDEAD0000)), *globals_]
        vectors.append(run(read, 0x00661E48, 124, regions, toggle_stubs(extra, alloc=alloc), stack=[0x7200 + (alloc & 0xFF)], **extra))
    write("00661CFC_proximity_toggle.json", vectors)


def generate(read):
    """Write every fixture of this module."""
    update_vectors(read)
    factory_vectors(read)
    table_vectors(read)
    clamp_vectors(read)
    destroy_vectors(read)
    toggle_vectors(read)
