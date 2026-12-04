"""Batch 220, tag bn: 0x0065B784..0x0065C844, the switch rise blocks and the proximity cues.

The blocks (vtables 0x00B32CD0 base, 0x00B32D00, 0x00B32D30 and 0x00B32D60): constructors, the three factories (0x0065BB7C, 0x0065BDAC and 0x0065BF18, not in
functions.tsv), the destructors, the step, the draw and its range check (0x0065B980, run for real as vtable slot 9), the archive loads and releases. The cues (vtables
0x00B32DE0, 0x00B32E60 and 0x00B32F30): destructors, constructors, steps, the third one's draw and factory (0x0065C7C8, not in functions.tsv), the tuning initializers and the
slot timers at 0x0065C1FC (not in functions.tsv), 0x0065C230 (not in functions.tsv) and 0x0065C235.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
CAMERA = 0x40500000
HOLDER = 0x40600000
FAKE_VTABLE = 0x40610000
FAKE_HOLDER_VTABLE = 0x40620000
PLAYER = 0x40700000
NaN = 0x7FC00000


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(v) for v in values))


def image(read, address, size, cells=None):
    """A region copied from the image with dword overrides by address."""
    data = bytearray(read(address, size))
    for target, value in (cells or {}).items():
        struct.pack_into("<I", data, target - address, value & 0xFFFFFFFF)
    return (address, bytes(data))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [v & 0xFFFFFFFF for v in values]
    return Stub(ident, ret=[v & 0xFFFFFFFF for v in values], **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), eax=None, **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    registers = dict(FPU)
    if eax is not None:
        registers["eax"] = eax
        extra["eaxIn"] = eax
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=registers, **extra)


# ---------------------------------------------------------------------------------------------------------------------------------
# The switch rise blocks.

BLOCK_GLOBALS = {"lower": 0x938724, "limit": 0x938730}


def block_constants(read, lower=None, limit=None):
    """The two floats at 0x00938724 (the lowering) and 0x00938730 (the depth limit) from the image, with overrides."""
    return [image(read, 0x938724, 4, {0x938724: lower} if lower is not None else None),
            image(read, 0x938730, 4, {0x938730: limit} if limit is not None else None)]


def destroy_vectors(read):
    """0x0065B784, 0x0065B810 and 0x0065B7EC: the destructors and the deleting wrapper of the third."""
    vectors = []
    stubs = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x65B710, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for entry in (0x65B784, 0x65B810):
        for k, first in enumerate([0x11111111, 0, 0xFFFFFFFF]):
            vectors.append(run(read, entry, 102, [(OBJ, blob(0x100, {0: first}))], stubs, ecx=OBJ))
    for flags in [0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF, 0x80000001]:
        vectors.append(run(read, 0x65B7EC, 33, [(OBJ, blob(0x100, {0: 0x22222222}))], stubs, ecx=OBJ, stack=[flags]))
    write("0065B784_switch_rise_destroy.json", vectors)
    return len(vectors)


def step_vectors(read):
    """0x0065B878: every state, the flag results, the rise against the rest height and the collider loop."""
    vectors = []
    stubs_for = lambda extra, flags: [returns(extra, 0x816EEC, flags, args=1), Stub(0x7B52C4, regs=("ecx",), args=2, pop=8)]

    def vector(state, y=0.0, step=0.15, rest=1.0, count=0, flag=0x1234, flags=(0,), raw_y=None, raw_step=None, raw_rest=None):
        extra = {}
        cells = {0xAC: state, 0x3C: fbits(y) if raw_y is None else raw_y, 0xD0: fbits(step) if raw_step is None else raw_step,
                 0xCC: fbits(rest) if raw_rest is None else raw_rest, 0xA8: count, 0xC8: flag}
        return run(read, 0x65B878, 159, [(OBJ, blob(0x100, cells))], stubs_for(extra, flags), ecx=OBJ, **extra)

    for flags in [0, 1, 2, 0x100, 0x101, 0xFFFFFF00, 0xFFFFFFFF]:
        vectors.append(vector(0, flags=[flags], flag=0xABCD1234))
    for y, step, rest in [(0.0, 0.15, 1.0), (0.9, 0.15, 1.0), (0.85, 0.15, 1.0), (1.0, 0.0, 1.0), (1.0, 0.0, 0.5), (-3.0, 0.15, -2.0), (16777216.0, 1.0, 16777216.0),
                          (16777216.0, 1.0, 16777218.0), (0.1, 0.2, 0.30000001192092896), (1e30, 1e30, 1e38), (3.4e38, 3.4e38, 3.4e38), (-1.0, -0.5, -2.0)]:
        vectors.append(vector(1, y, step, rest))
    for raw in [NaN, 0x7F800000, 0xFF800000, 0x80000000, 0x00000001]:
        vectors.append(vector(1, raw_y=raw, rest=1.0))
        vectors.append(vector(1, y=0.5, raw_rest=raw))
        vectors.append(vector(1, y=0.5, raw_step=raw, rest=1.0))
    for count in [0, 1, 2, 3, 5, 0xFFFFFFFF, 0x80000000]:
        vectors.append(vector(2, count=count))
    for state in [3, 4, 0xFFFFFFFF, 0x80000000, 0x1000]:
        vectors.append(vector(state, y=0.5))
    write("0065B878_switch_rise_step.json", vectors)
    return len(vectors)


def range_stubs(extra, squared, view=None, screen=None):
    """The callees of the draw range check; the transformed and the projected records are written where the original keeps them."""
    stubs = [returns(extra, 0x78EA50, [squared], args=2, st0=True, deref=[(0, 12), (1, 12)])]
    view = view or (0.0, 0.0, 0.0)
    screen = screen or (0.0, 0.0)
    extra["view"] = [fbits(v) if isinstance(v, float) else v for v in view]
    extra["screen"] = [fbits(v) if isinstance(v, float) else v for v in screen]
    stubs.append(Stub(0x830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)], fills=[(0, b"".join(dword(v) for v in extra["view"]))]))
    stubs.append(Stub(0x82F09C, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)], fills=[(0, b"".join(dword(v) for v in extra["screen"]))]))
    return stubs


def range_regions(read, suppress, obj_cells, camera=(1.0, 2.0, 3.0), side=(0.5, 0.25, -0.75), left=0, width=640, limit=None):
    """The regions the draw range check reads."""
    cells = {0x38: fbits(1.5), 0x3C: fbits(-2.25), 0x40: fbits(3.125), 0x1E: 0x0000}
    cells.update(obj_cells)
    return [(OBJ, blob(0x100, cells)), words(0xA16380, suppress), words(0xA48A54, CAMERA),
            (CAMERA + 0x178, b"".join(dword(fbits(v)) for v in camera)),
            (0xA489E8, b"".join(dword(fbits(v)) for v in side)), words(0xA48A4C, left & 0xFFFF), words(0x9ACB68, width & 0xFFFF)] + block_constants(read, limit=limit)


def range_vectors(read):
    """0x0065B980: the suppress global, the radius, the depth limits, both screen edges and the NaN cases."""
    vectors = []

    def vector(suppress, distance, radius, squared, view, screen=(0.0, 0.0), limit=None, left=0, width=640, camera=(1.0, 2.0, 3.0), side=(0.5, 0.25, -0.75), word=0, pos=None):
        extra = {}
        cells = {0x1E: word}
        if pos is not None:
            cells.update({0x38: fbits(pos[0]), 0x3C: fbits(pos[1]), 0x40: fbits(pos[2])})
        regions = range_regions(read, suppress, cells, camera, side, left, width, limit)
        stubs = range_stubs(extra, fbits(squared) if isinstance(squared, float) else squared, view, screen)
        return run(read, 0x65B980, 476, regions, stubs, ecx=OBJ, stack=[fbits(distance), fbits(radius)], **extra)

    for suppress, word in [(1, 0), (1, 1), (1, 0x8001), (1, 0xFFFF), (1, 0x7FFF)]:
        vectors.append(vector(suppress, 400.0, 40.0, 10.0, (0.0, 0.0, 0.0), word=word))
    for suppress in [0, 2, 0xFFFFFFFF]:
        vectors.append(vector(suppress, 400.0, 40.0, 1599.0, (0.0, 0.0, -5.0), (10.0, 0.0), word=0x5555))
    # within the radius, at the radius, outside it, NaN
    for squared in [1599.0, 1600.0, 1600.00012, 0.0, float("nan")]:
        vectors.append(vector(0, 400.0, 40.0, squared, (1.0, 1.0, 5.0), (3.0, 4.0)))
    vectors.append(vector(0, 400.0, 0.0, 0.0, (1.0, 1.0, 5.0), (3.0, 4.0)))
    vectors.append(vector(0, 400.0, -40.0, 1599.0, (1.0, 1.0, 5.0), (3.0, 4.0)))
    vectors.append(vector(0, 400.0, float("nan"), 1.0, (1.0, 1.0, 5.0), (3.0, 4.0)))
    # the depth against the limit and the draw distance
    for z in [1.0, 0.0, -1.0, -400.0, -400.5, -399.99, float("nan"), -0.0]:
        vectors.append(vector(0, 400.0, 40.0, 5000.0, (-1.0, 0.0, z), (7.0, 7.0)))
    for z, limit in [(2.0, 3.0), (3.0, 3.0), (3.5, 3.0), (-3.0, -3.0), (-3.5, -3.0)]:
        vectors.append(vector(0, 400.0, 40.0, 5000.0, (-1.0, 0.0, z), (7.0, 7.0), limit=fbits(limit)))
    for distance in [0.0, -10.0, 1e30, float("nan")]:
        vectors.append(vector(0, distance, 40.0, 5000.0, (-1.0, 0.0, -5.0), (7.0, 7.0)))
    # the first screen edge (the point left of the limit): inside, on the limit, outside, NaN
    for x in [-1.0, -0.5, -1e-20, float("nan")]:
        for sx in [1.0, 0.0, -0.0, -1e-30, -1.0, float("nan"), 1e30]:
            vectors.append(vector(0, 400.0, 40.0, 5000.0, (x, 0.0, -5.0), (sx, 2.0)))
    # the second screen edge: the point at or right of the limit
    for x in [0.0, 1.0, float("nan")]:
        for sx, left, width in [(639.0, 0, 640), (640.0, 0, 640), (640.5, 0, 640), (0.0, 0, 640), (-1.0, 0, 640), (5.0, -3, 8), (5.0, 0x8000, 0x7FFF), (100.5, 50, 50),
                                (100.25, 50, 50), (-2.0, -5, 2), (float("nan"), 0, 640), (2147483648.0, 0x7FFF, 0x7FFF)]:
            vectors.append(vector(0, 400.0, 40.0, 5000.0, (x, 0.0, -5.0), (sx, 2.0), left=left, width=width))
    # edges built from other positions and sides, with limits
    for pos, side, radius in [((0.1, 0.2, 0.3), (0.3, 0.7, 0.9), 7.1), ((1e10, -1e10, 5.5), (1.1, 2.2, 3.3), 3.3), ((-0.0, 0.0, -0.0), (0.0, -0.0, 1e-30), 1e30)]:
        for x in [-1.0, 1.0]:
            vectors.append(vector(0, 400.0, radius, 1e30, (x, 0.0, -5.0), (3.0, 4.0), side=side, pos=pos))
    write("0065B980_switch_rise_range.json", vectors)
    return len(vectors)


def draw_vectors(read):
    """0x0065B918: the draw range check as the real slot 9 and as an overriding virtual, with and without a motion."""
    vectors = []
    draw_stubs = [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x829CC8, regs=("ecx",)),
                  Stub(0x83046C, args=3), Stub(0x831758, regs=("ecx",)), Stub(0x82DA80)]
    base = {0x24: 0x40800001, 0x34: 0x40800002, 0x38: fbits(1.5), 0x3C: fbits(-2.25), 0x40: fbits(3.125), 0x60: 0x4321, 0xB0: fbits(12.5), 0xC0: fbits(400.0),
            0xC4: fbits(40.0), 0x1E: 0}

    def vector(real, accepted, motion, word=0, suppress=1, squared=1.0, view=None, screen=None, vtable=0xB32D00, draw=None, extra_cells=None):
        extra = {}
        cells = dict(base)
        cells.update({0xBC: motion, 0x1E: word})
        cells.update(extra_cells or {})
        if real:
            cells[0] = vtable
            regions = range_regions(read, suppress, cells) + [image(read, vtable, 0x60)]
            stubs = range_stubs(extra, fbits(squared), view, screen) + draw_stubs
        else:
            cells[0] = FAKE_VTABLE
            vtable_words = list(struct.unpack("<24I", read(vtable, 0x60)))
            vtable_words[9] = 0x7BA468
            regions = [(OBJ, blob(0x100, cells)), (FAKE_VTABLE, struct.pack("<24I", *vtable_words))]
            stubs = [returns(extra, 0x7BA468, [accepted], regs=("ecx",), args=2, pop=8)] + draw_stubs
        return run(read, 0x65B918, 102, regions, stubs, ecx=OBJ, **extra)

    # slot 9 is the real range check, suppressed so the stored result decides
    for word in [0, 1, 0x8000, 0xFFFF, 0x7FFF]:
        for motion in [0, 0x40900001]:
            vectors.append(vector(True, None, motion, word=word))
    # slot 9 is the real range check, running in full
    vectors.append(vector(True, None, 0, suppress=0, squared=1599.0))
    vectors.append(vector(True, None, 0x40900002, suppress=0, squared=5000.0, view=(-1.0, 0.0, -5.0), screen=(7.0, 2.0)))
    vectors.append(vector(True, None, 0, suppress=0, squared=5000.0, view=(1.0, 0.0, 5.0), screen=(7.0, 2.0)))
    for vtable in [0xB32D30, 0xB32D60, 0xB32CD0]:
        vectors.append(vector(True, None, 0x40900003, word=1, vtable=vtable))
    # slot 9 is another virtual
    for accepted in [0, 1, 2, 0xFFFFFFFF, 0x100]:
        for motion in [0, 0x40900004]:
            vectors.append(vector(False, accepted, motion))
    write("0065B918_switch_rise_draw.json", vectors)
    return len(vectors)


def archive_vectors(read):
    """0x0065BB5C, 0x0065BD8C and 0x0065BEF8 (the releases), 0x0065C070, 0x0065C0F4 and 0x0065C178 (the loads)."""
    vectors = []
    for entry, glob in ((0x65BB5C, 0xA8F88C), (0x65BD8C, 0xA8F888), (0x65BEF8, 0xA8F884)):
        for archive in [0, 0x40700000, 0xFFFFFFFF]:
            stubs = [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
            vectors.append(run(read, entry, 30, [words(glob, archive)], stubs))
    for entry, glob in ((0x65C070, 0xA8F884), (0x65C0F4, 0xA8F888), (0x65C178, 0xA8F88C)):
        for allocation in [0x40700000, 0, 0x40710000]:
            extra = {}
            stubs = [returns(extra, 0x8581C5, [allocation], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)]
            vectors.append(run(read, entry, 131, [words(glob, 0xDEADBEEF)], stubs, **extra))
    write("0065BB5C_switch_rise_archives.json", vectors)
    return len(vectors)


def construct_stubs(extra, flags, models=(0x40800001,), textures=(0x40800002,), allocation=OBJ):
    """The callees of the constructors and factories."""
    return [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), returns(extra, 0x816EEC, flags, args=1),
            returns(extra, 0x5B8610, models, regs=("ecx",), args=1, pop=4), returns(extra, 0x5B8624, textures, regs=("ecx",), args=1, pop=4),
            Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B4F54, regs=("ecx",)), returns(extra, 0x5CABA4, [allocation], args=1)]


def construct_regions(read, cells=None, lower=None):
    """The object and the globals the constructors read."""
    obj = {0x30: 0x00000010, 0x3C: fbits(10.5), 0x68: fbits(2.5), 0x6C: fbits(0.25), 0x84: 0x00000007, 0xC8: 0x12345678, 0xAC: 0x99, 0xCC: 0x88, 0xD0: 0x77}
    obj.update(cells or {})
    return [(OBJ, blob(0x100, obj)), words(0x9C80C0, 0x41000001, 0x41000002, 0x41000003, 0x41000004, 0x41000005), words(0xA8F884, 0x40900004, 0x40900003, 0x40900002),
            words(0xACA350, 0x40280000)] + block_constants(read, lower=lower)


def construct_vectors(read):
    """The base constructor, the three constructors and the three factories."""
    vectors = []
    cases = [(0x00000007, [0]), (0x00000007, [1]), (0xFFFF0001, [1]), (0x12340000, [0]), (0xFFFFFFFF, [0x101]), (0x00010002, [2]), (0x00000000, [0x100]), (0x80000003, [0xFF])]
    for k, (raw, flags) in enumerate(cases):
        extra = {}
        vectors.append(run(read, 0x65BCA0, 236, construct_regions(read, {0x84: raw, 0x3C: fbits(10.5 + k)}), construct_stubs(extra, flags), ecx=OBJ, stack=[0x1000 + k, 0x2000 + k], **extra))
    for raw_y in [NaN, 0x7F800000, fbits(30.0), fbits(1e30), 0x00000001]:
        extra = {}
        vectors.append(run(read, 0x65BCA0, 236, construct_regions(read, {0x3C: raw_y}), construct_stubs(extra, [0]), ecx=OBJ, stack=[1, 2], **extra))
    vectors_lower = construct_regions(read, {0x3C: fbits(16777216.0)}, lower=fbits(0.5))
    extra = {}
    vectors.append(run(read, 0x65BCA0, 236, vectors_lower, construct_stubs(extra, [0]), ecx=OBJ, stack=[1, 2], **extra))
    for entry, size in ((0x65BBF8, 165), (0x65BE28, 207), (0x65BF94, 217)):
        for k, (raw, flags) in enumerate(cases):
            extra = {}
            if entry != 0x65BBF8:
                flags = [flags[0], (flags[0] + k) & 3 if k % 2 else flags[0]]
            stubs = construct_stubs(extra, flags, models=[0x40800001 + k], textures=[0x40800002 + k])
            vectors.append(run(read, entry, size, construct_regions(read, {0x84: raw, 0x3C: fbits(10.5 + k), 0x68: fbits(2.5 + k)}), stubs, ecx=OBJ, stack=[0x3000 + k, 0x4000 + k], **extra))
    for entry in (0x65BB7C, 0x65BDAC, 0x65BF18):
        for k, allocation in enumerate([OBJ, 0, OBJ]):
            extra = {}
            stubs = construct_stubs(extra, [k & 1, 1 - (k & 1)], allocation=allocation)
            vectors.append(run(read, entry, 126, construct_regions(read, {0x84: 7 + k}), stubs, stack=[0x5000 + k], **extra))
    write("0065BB7C_switch_rise_construct.json", vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# The proximity cues.

def slot_vectors(read):
    """0x0065C1FC, 0x0065C230 and 0x0065C235 (the slot timers), the three tuning initializers and the third cue's step."""
    vectors = []
    table = [0, 0x55AA, 0, 1, 0xFFFFFFFF, 0, 0x12C, 0, 7, 0, 0x80000000, 3]

    def table_region(pattern=0):
        return words(0xA8F8E8, *[v if (k + pattern) % 2 == 0 else (0 if v else 0x777) for k, v in enumerate(table)])

    for slot in [0, 1, 2, 4, 5, 6, 11, 12, 13, 0x8000, 0xFFFF]:
        for pattern in [0, 1]:
            vectors.append(run(read, 0x65C1FC, 52, [(OBJ, blob(0x40, {4: 0xABCD0000 | slot})), table_region(pattern)], ecx=0, stack=[OBJ]))
    for slot in [0, 5, 11, 12, 0xFFFF]:
        vectors.append(run(read, 0x65C230, 26, [table_region()], stack=[0xBEEF0000 | slot]))
    for slot in [0, 3, 11, 12, 100, 0xFFFF, 0x10000]:
        vectors.append(run(read, 0x65C235, 21, [table_region()], eax=0xBEEF0000 | slot))
    for entry, glob in ((0x65C24C, 0xA8F8AC), (0x65C3C4, 0xA8F94C), (0x65C5E0, 0xA8F95C)):
        vectors.append(run(read, entry, 31, [words(glob, 0x11111111, 0x22222222, 0x33333333)]))
    for value, step in [(1.0, 0.5), (16777216.0, 1.0), (0.0, 0.0), (-3.5, 3.5), (1e38, 1e38), (NaN, 1.0), (1.0, NaN), (3.4e38, 3.4e38)]:
        v = value if isinstance(value, int) else fbits(value)
        s = step if isinstance(step, int) else fbits(step)
        vectors.append(run(read, 0x65C674, 16, [(OBJ, blob(0x100, {0x90: v, 0x68: s}))], ecx=OBJ))
    write("0065C1FC_proximity_slots.json", vectors)
    return len(vectors)


def first_vectors(read):
    """0x0065C26C (deleting destructor), 0x0065C2D0 (constructor) and 0x0065C348 (step) of the first cue."""
    vectors = []
    for flags in [0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF]:
        stubs = [Stub(0x7B4AEC, regs=("ecx",)), Stub(0x5C2F74, args=1)]
        vectors.append(run(read, 0x65C26C, 100, [(OBJ, blob(0x100, {0: 0x33333333}))], stubs, ecx=OBJ, stack=[flags]))
    for k, value in enumerate([fbits(5.0), 0, NaN, 0xFFFFFFFF, fbits(-2.5)]):
        stubs = [Stub(0x7B4B48, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(read, 0x65C2D0, 118, [(OBJ, blob(0x100, {0x68: value, 0xAC: 0x44444444})), words(0x9C8104, 0x51510000 + k)], stubs, ecx=OBJ, stack=[0x1000 + k, 0x2000 + k]))
    cases = [  # (range, within, index, pressed, player, locked, busy_word, interaction)
        (3.0, 1, 0, 1, PLAYER, 0, 0, 0), (3.0, 0, 0, 1, PLAYER, 0, 0, 0), (3.0, 2, 0, 1, PLAYER, 0, 0, 0), (3.0, 0xFFFFFFFF, 0, 1, PLAYER, 0, 0, 0),
        (3.0, 1, 2, 0, PLAYER, 0, 0, 0), (3.0, 1, 3, 2, PLAYER, 0, 0, 0), (3.0, 1, 0xFFFFFFFF, 0x100, PLAYER, 0, 0, 0), (3.0, 1, 1, 1, 0, 0, 0, 0),
        (3.0, 1, 1, 1, PLAYER, 1, 0, 0), (3.0, 1, 1, 1, PLAYER, 0x100, 0, 0), (3.0, 1, 1, 1, PLAYER, 0, 5, 0), (3.0, 1, 1, 1, PLAYER, 0, 0, 1), (3.0, 1, 1, 1, 0, 0, 0, 0xFFFFFFFF),
        (-3.0, 1, 1, 1, PLAYER, 0, 0, 0), (1e30, 1, 1, 1, PLAYER, 0, 0, 0), (float("nan"), 1, 1, 1, PLAYER, 0, 0, 0), (0.1, 1, 1, 1, PLAYER, 0, 0, 0), (16777217.0, 1, 1, 1, PLAYER, 0, 0, 0)]
    for k, (value, within, index, pressed, player, locked, dfo, busy) in enumerate(cases):
        extra = {}
        regions = [(OBJ, blob(0x100, {0xAC: fbits(value)})), words(0xA0F674, 0x0000FFFF - k), words(0xA9C4F4, k), words(0xAAB218, busy)]
        if player:
            regions.append(words(PLAYER + 0xDF0, dfo))
        stubs = [returns(extra, 0x661E0C, [within], regs=("ecx",), args=1, pop=4), returns(extra, 0x694C6C, [index]), returns(extra, 0x7C1160, [pressed], regs=("ecx",), args=1, pop=4),
                 returns(extra, 0x68D5A8, [player], args=1), returns(extra, 0x689410, [locked], regs=("ecx",)), Stub(0x79F218)]
        vectors.append(run(read, 0x65C348, 122, regions, stubs, ecx=OBJ, **extra))
    write("0065C26C_proximity_first.json", vectors)
    return len(vectors)


def second_vectors(read):
    """0x0065C3E4, 0x0065C408 (destructors), 0x0065C47C (constructor) and 0x0065C538 (step) of the second cue."""
    vectors = []
    for entry, size in ((0x65C3E4, 33), (0x65C408, 114)):
        for effect in [0, 0x40900001, 0xFFFFFFFF]:
            for flags in ([0, 1, 2, 0xFFFFFFFF] if entry == 0x65C3E4 else [0]):
                stubs = [Stub(0x5CDCC0, args=1), Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
                vectors.append(run(read, entry, size, [(OBJ, blob(0x100, {0x94: effect, 0: 0x55555555}))], stubs, ecx=OBJ, stack=[flags] if entry == 0x65C3E4 else ()))
    for k, (value, limit) in enumerate([(5.0, None), (29.99, None), (30.0, None), (0.0, None), (-0.0, None), (NaN, None), (-1.0, None), (1e30, None), (5.0, 10.0), (10.0, 10.0), (9.9, 10.0),
                                         (-5.0, -10.0), (-15.0, -10.0)]):
        extra = {}
        v = value if isinstance(value, int) else fbits(value)
        regions = [(OBJ, blob(0x100, {0x68: v, 0x90: 0x66666666, 0x94: 0x77777777})), words(0x9C8108, 0x52520000 + k)] + [image(read, 0x938878, 4, {0x938878: fbits(limit)} if limit is not None else None)]
        stubs = [Stub(0x7BA278, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
                 returns(extra, 0x509DC4, [0x40900000 + k], args=4, deref=[(0, 12), (1, 12)])]
        vectors.append(run(read, 0x65C47C, 188, regions, stubs, ecx=OBJ, stack=[0x1000 + k, 0x2000 + k], **extra))
    # the step
    def step(effect, suspended, players, word=0x1234, radius=5.0, area=3, states=None):
        """players: a list of (present, area, state, squared distance) per slot."""
        extra = {}
        regions = [(OBJ, blob(0x100, {0x94: effect, 0x38: fbits(1.5), 0x3C: fbits(2.5), 0x40: fbits(3.5), 0x5C: 0x1111, 0x60: 0x2222, 0x64: 0x3333, 0x90: radius if isinstance(radius, int) else fbits(radius),
                                      8: word})), words(0xAAFCA0, area)]
        pointers, distances = [], []
        for slot, (present, player_area, state, squared) in enumerate(players):
            base = PLAYER + 0x10000 * slot
            pointers.append(base if present else 0)
            if present:
                regions += [words(base + 0x32C, state), words(base + 0x3F0, player_area), (base + 0x38, b"".join(dword(fbits(v)) for v in (slot + 0.5, 0.25, slot - 3.5)))]
                if player_area == area and (state & 0xFFFF) == 1:
                    distances.append(squared if isinstance(squared, int) else fbits(squared))
        stubs = [Stub(0x508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]), Stub(0x508DD0, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]), returns(extra, 0x4FBEEC, [suspended]),
                 returns(extra, 0x68D5A8, pointers or [0], args=1), returns(extra, 0x78EA50, distances or [0], args=2, st0=True, deref=[(0, 12), (1, 12)]),
                 returns(extra, 0x81137C, [1], args=2)]
        return run(read, 0x65C538, 168, regions, stubs, ecx=OBJ, **extra)

    near, far = 24.0, 26.0
    full = [(True, 3, 1, far)] * 4
    vectors.append(step(0, 0, [(False, 0, 0, 0.0)] * 4))
    vectors.append(step(0x40900001, 0, [(False, 0, 0, 0.0)] * 4))
    vectors.append(step(0x40900001, 1, full))
    vectors.append(step(0, 0xFFFFFFFF, full))
    vectors.append(step(0, 0, full))
    vectors.append(step(0, 0, [(True, 3, 1, near)] + [(True, 3, 1, far)] * 3))
    vectors.append(step(0, 0, [(False, 0, 0, 0)] + [(True, 3, 1, near)] + [(True, 3, 1, far)] * 2, word=0xFFFF))
    vectors.append(step(0x40900002, 0, [(False, 0, 0, 0)] * 3 + [(True, 3, 1, near)], word=0))
    vectors.append(step(0, 0, [(True, 4, 1, near), (True, 3, 0, near), (True, 3, 2, near), (True, 3, 0xFFFF0001, near)], word=0x8001))
    vectors.append(step(0, 0, [(True, 3, 0x10001, near)] * 4))
    vectors.append(step(0, 0, [(True, 3, 1, 25.0)] * 4))
    vectors.append(step(0, 0, [(True, 3, 1, float("nan"))] * 4, radius=5.0))
    vectors.append(step(0, 0, [(True, 3, 1, 25.0)] * 4, radius=-5.0))
    vectors.append(step(0, 0, [(True, 3, 1, 1.0)] * 4, radius=NaN))
    vectors.append(step(0, 0, [(True, 3, 1, 1e30)] * 4, radius=1e30))
    vectors.append(step(0, 0, [(True, 3, 1, 0.0)] * 4, radius=0.0))
    write("0065C3E4_proximity_second.json", vectors)
    return len(vectors)


def third_vectors(read):
    """0x0065C600, 0x0065C624 (destructors), 0x0065C684 (draw) and 0x0065C7C8 (factory) of the third cue."""
    vectors = []
    for flags in [0, 1, 2, 0xFFFFFFFF]:
        stubs = [Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
        vectors.append(run(read, 0x65C600, 33, [(OBJ, blob(0x100, {0: 0x44444444}))], stubs, ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x65C624, 77, [(OBJ, blob(0x100, {0: 0x44444444}))], [Stub(0x7BA1F0, regs=("ecx",))], ecx=OBJ))
    for k, allocation in enumerate([OBJ, 0, 0x40A00000]):
        extra = {}
        stubs = [returns(extra, 0x5CABA4, [allocation], args=1), Stub(0x65C844, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(read, 0x65C7C8, 124, [words(0xACA350, 0x40280000 + k)], stubs, stack=[0x6000 + k], **extra))
    vtable = list(struct.unpack("<24I", read(0xB32F30, 0x60)))

    def draw(variant=1, accepted=1, squared=2000.0, tag=5, last_tag=6, holder=HOLDER, value=7.5, limit=None, scale=1.0, dist=None, extra_slots=None, vtable_slot=0x7BA468):
        extra = {}
        obj = {0: FAKE_VTABLE, 0x24: 0x40800001, 0x34: 0x40800002, 0x38: fbits(1.5), 0x3C: fbits(2.5), 0x40: fbits(3.5), 0x5C: 0x1111, 0x60: 0x2222, 0x64: 0x3333, 0x6C: fbits(2.0), 0x70: fbits(scale),
               0x84: variant, 0x90: value if isinstance(value, int) else fbits(value)}
        vt = list(vtable)
        vt[9] = vtable_slot
        regions = [(OBJ, blob(0x100, obj)), (FAKE_VTABLE, struct.pack("<24I", *vt)), image(read, 0x938880, 4, {0x938880: fbits(limit)} if limit is not None else None),
                   words(0xA48A54, CAMERA), (CAMERA + 0x178, b"".join(dword(fbits(v)) for v in (4.0, 5.0, 6.0))), words(0xA9C4EC, tag), words(0xA8F974, last_tag), words(0xA8F970, holder)]
        if holder:
            regions += [(holder, dword(FAKE_HOLDER_VTABLE)), (FAKE_HOLDER_VTABLE, b"".join(dword(v) for v in [0x700000, 0x700100, 0x700200, 0x700300, 0x700400, 0x700500]))]
        stubs = [returns(extra, vtable_slot, [accepted], regs=("ecx",), args=2, pop=8), returns(extra, 0x78EA50, [fbits(squared)], args=2, st0=True, deref=[(0, 12), (1, 12)]),
                 returns(extra, 0x700100, [0x11], regs=("ecx",), args=2, pop=8), Stub(0x835F78, regs=("ecx",)), returns(extra, 0x700300, [0x22], regs=("ecx",), args=1, pop=4),
                 Stub(0x82DBAC), Stub(0x82D7B0), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x83A314, regs=("ecx", "edx"), args=2, pop=8),
                 Stub(0x82FA0C, regs=("ecx",), args=3, pop=0xC), Stub(0x831758, regs=("ecx",)), Stub(0x82DA80), Stub(0x82DAB0), returns(extra, 0x700400, [0x33], regs=("ecx",)), Stub(0x83603C)]
        return run(read, 0x65C684, 322, regions, stubs, ecx=OBJ, **extra)

    for variant in [1, 0, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 2]:
        vectors.append(draw(variant=variant))
    for accepted in [0, 2, 0xFFFFFFFF]:
        vectors.append(draw(accepted=accepted))
    for squared in [1599.0, 1600.0, 1600.5, float("nan"), -1.0, 0.0]:
        vectors.append(draw(squared=squared))
    vectors.append(draw(squared=300.0, limit=250.0))
    vectors.append(draw(squared=200.0, limit=250.0))
    for tag, last_tag in [(5, 5), (5, 6), (0, 0), (0xFFFFFFFF, 0)]:
        vectors.append(draw(tag=tag, last_tag=last_tag))
    for value in [0.0, 5.7, -5.7, 40000.0, -40000.0, 32767.9, 32768.0, 65535.0, 65536.0, 70000.5, 3e9, -3e9, 2147483648.0, -2147483648.0, -2147483904.0, float("nan"), float("inf"), 0.99, -0.99]:
        vectors.append(draw(value=value))
    for scale in [1.0, 0.0, -2.5, 1e30, float("nan")]:
        vectors.append(draw(scale=scale, value=3.0))
    vectors.append(draw(holder=0))
    vectors.append(draw(holder=0, tag=7, last_tag=7))
    vectors.append(draw(holder=0, accepted=0))
    write("0065C600_proximity_third.json", vectors)
    return len(vectors)


def generate(read):
    """Write every fixture of this module."""
    counts = {}
    for name in ("destroy_vectors", "step_vectors", "range_vectors", "draw_vectors", "archive_vectors", "construct_vectors", "slot_vectors", "first_vectors", "second_vectors",
                 "third_vectors"):
        counts[name] = globals()[name](read)
    print("vector counts:", counts)
