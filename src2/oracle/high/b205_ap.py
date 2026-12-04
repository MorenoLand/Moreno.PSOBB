"""Batch 205, tag ap: 0x006443D0..0x00645364, the burst effect object helpers and the track light object.

The burst effect (vtable 0xB2F2C8) step, visibility test, draws and spawners, and the track light (vtable 0xB2F3B0 on 0xB2F3A0) with its
destructors, track sampler, position update and update slot.
"""

import random
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import extended_from_double, write  # noqa: E402
from vectors_low import STUB_PAGE, STUBS, Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
POINT = 0x40300000
ANGLES = 0x40310000
OUT = 0x40320000
RECORDS = [0x40330000, 0x40340000]
ANIMATION = 0x40350000
CHILD = 0x40360000
VTABLE = 0x40370000
SLOT_HIGH, SLOT_LOW = 0x40500100, 0x40500200
NAN = 0x7FC00000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size=0x240, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to an int dword, ("f", float) or ("h", int)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", data, offset, value[1])
        elif isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def run(read, entry, size, regions, stubs=(), ecx=OBJ, edx=0, stack=(), registers=None, **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    values = dict(FPU)
    values.update(registers or {})
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=values, **extra)


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector under rets for the C# host."""
    extra.setdefault("rets", {})[f"{ident:08X}"] = list(values)
    return Stub(ident, ret=list(values), **kwargs)


class EdxTableStub(Stub):
    """A stub that also writes the n-th call's three dwords through edx (a position output)."""

    def __init__(self, ident, rows, **kwargs):
        super().__init__(ident, **kwargs)
        self.rows = [list(row) for row in rows]

    def code(self, page):
        raw = super().code(page)
        table = page + 0x300
        prefix = b"\x50\x56\xa1" + struct.pack("<I", page + 0x3C0) + b"\x8d\x04\x40\x8d\x34\x85" + struct.pack("<I", table)
        prefix += b"\x8b\x06\x89\x02\x8b\x46\x04\x89\x42\x04\x8b\x46\x08\x89\x42\x08\x5e\x58"
        body = prefix + raw[:0x380].rstrip(b"\xcc")
        if len(body) > 0x300:
            raise ValueError("stub body too long")
        rows = (self.rows + [self.rows[-1]] * 8)[:8]
        data = b"".join(struct.pack("<3I", *(v & 0xFFFFFFFF for v in row)) for row in rows)
        return body.ljust(0x300, b"\xcc") + data.ljust(0x80, b"\x00") + raw[0x380:]


# ----------------------------------------------------------------------------------------------------------------------
# The burst effect.

def particle(position=(0.0, 0.0, 0.0), velocity=(0.0, 0.0, 0.0), angles=(0, 0, 0), speeds=(0, 0, 0), alpha=1.0, life=0):
    """The cells of one 0x38-byte particle."""
    cells = {}
    for k in range(3):
        cells[4 * k] = position[k] if isinstance(position[k], int) else ("f", position[k])
        cells[0xC + 4 * k] = velocity[k] if isinstance(velocity[k], int) else ("f", velocity[k])
        cells[0x18 + 4 * k] = angles[k]
        cells[0x24 + 4 * k] = speeds[k]
    cells[0x30] = alpha if isinstance(alpha, int) else ("f", alpha)
    cells[0x34] = life
    return cells


def burst(count, flags, particles=(), cells=None):
    """The burst effect object body: count, flags and the first particles; cells adds or overrides fields."""
    data = {0x54: count, 0x6C: flags, 0x230: 0x77, 0x24: ("f", 0.5), 0x28: ("f", 0.05), 0x2C: ("f", 0.2), 0x5C: ("f", 0.0),
            0x60: ("f", 1.5), 0x64: 0x40800000, 0x68: 0x40810000, 0x30: ("f", 1.0), 0x34: ("f", 2.0), 0x38: ("f", 3.0), 0x3C: ("f", 4.0),
            0x40: ("f", 5.0), 0x44: ("f", 6.0), 0x48: 100, 0x4C: -50, 0x50: 7, 0x58: 20}
    for k, one in enumerate(particles):
        for offset, value in one.items():
            data[0x70 + 0x38 * k + offset] = value
    data.update(cells or {})
    return blob(0x240, data)


def step_vectors(read):
    """The particle step slot, 0x006443D0."""
    vectors = []
    rng = random.Random(0x6443D0)
    lives = [0, 0, 0, 1, 3, 0xFFFFFFFF]
    alphas = [0.0, 0.05, 0.1, 0.1000001, 0.2, 1.0, -1.0, 100.0]
    ints = [0, 1, -1, 0x7FFFFFFF, -0x80000000, 1000, -1000, 0x12345678, 3, -7]
    for case in range(48):
        count = rng.choice([0, 1, 2, 3, 8, 8, 5])
        flags = rng.choice([0, 2, 4, 6, 4, 6, 0x10, 0x12, 0xFFFFFFFF])
        floor = rng.choice([0.0, 0.0, 1.5, -2.0, 1e30])
        entries = []
        for _ in range(count):
            entries.append(particle(
                position=(rng.uniform(-5, 5), rng.choice([rng.uniform(-3, 3), floor, floor + 1e-6]), rng.uniform(-5, 5)),
                velocity=(rng.uniform(-2, 2), rng.choice([rng.uniform(-3, 0), rng.uniform(0, 3), 0.0, -0.0]), rng.uniform(-2, 2)),
                angles=tuple(rng.choice(ints) for _ in range(3)), speeds=tuple(rng.choice(ints) for _ in range(3)),
                alpha=rng.choice(alphas), life=rng.choice(lives)))
        cells = {0x5C: ("f", floor), 0x24: ("f", rng.choice([0.5, 0.0, 1.0, -0.25])), 0x28: ("f", rng.choice([0.05, 0.0, 1.0])),
                 0x2C: ("f", rng.choice([0.2, 0.0, -0.4, 3.0]))}
        vectors.append(run(read, 0x6443D0, 498, [(OBJ, burst(count, flags, entries, cells))]))
    # Special values: not-a-number and infinite fields, and a floor equal to the particle height.
    specials = [
        particle(position=(NAN, 0.0, 1.0), velocity=(1.0, 0.5, 2.0), speeds=(5, 6, 7), alpha=NAN, life=0),
        particle(position=(0.0, NAN, 0.0), velocity=(0.0, -1.0, 0.0), speeds=(5, 6, 7), alpha=1.0, life=2),
        particle(position=(0.0, 0.0, 0.0), velocity=(float("inf"), -float("inf"), 1.0), speeds=(-5, -6, -7), alpha=float("inf"), life=0),
        particle(position=(0.0, -1.0, 0.0), velocity=(1.0, -1.0, 1.0), speeds=(0x7FFFFFFF, -0x80000000, -1), alpha=0.5, life=0),
        particle(position=(0.0, 0.0, 0.0), velocity=(1.0, -1.0, 1.0), speeds=(9, 9, 9), alpha=0.5, life=1),
    ]
    for flags in (6, 4, 2):
        vectors.append(run(read, 0x6443D0, 498, [(OBJ, burst(len(specials), flags, specials, {0x5C: ("f", 0.0), 0x28: ("f", 0.1)}))]))
    return vectors


def view_vectors(read):
    """The visibility test, 0x006445C4."""
    vectors = []
    globals_ = lambda first, second, vec=(1.5, 2.5, 0.75): [
        (0xA489E8, blob(0x70, {0: ("f", vec[0]), 4: ("f", vec[1]), 8: ("f", vec[2]), 0x64: ("h", first)})), (0x9ACB68, blob(8, {0: ("h", second)}))]
    cases = [
        # (view, edge, maxDepth, radius, extents, point)
        ((1.0, 2.0, 5.0), (1.0, 0.0, 0.0), 10.0, 3.0, (100, 200), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, 0.0), (1.0, 0.0, 0.0), 10.0, 3.0, (100, 200), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, -4.0), (1.0, 0.0, 0.0), 10.0, 3.0, (100, 200), (1.0, 2.0, 3.0)),
        ((-1.0, 2.0, -4.0), (1.0, 0.0, 0.0), 10.0, 3.0, (100, 200), (1.0, 2.0, 3.0)),
        ((-1.0, 2.0, -4.0), (-1.0, 0.0, 0.0), 10.0, 3.0, (100, 200), (-1.0, 2.0, 3.0)),
        ((-1.0, 2.0, -4.0), (0.0, 0.0, 0.0), 10.0, 3.0, (100, 200), (1.0, 2.0, 3.0)),
        ((-1.0, 2.0, -4.0), (-0.0, 0.0, 0.0), 10.0, 3.0, (100, 200), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, -4.0), (50.0, 0.0, 0.0), 10.0, 3.0, (20, 30), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, -4.0), (50.0, 0.0, 0.0), 10.0, 3.0, (20, 30), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, -4.0), (50.0, 0.0, 0.0), 10.0, 3.0, (20, 30), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (49.0, 0.0, 0.0), 10.0, 3.0, (20, 30), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (51.0, 0.0, 0.0), 10.0, 3.0, (20, 30), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (-3.0, 0.0, 0.0), 10.0, 3.0, (-10, -20), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (-31.0, 0.0, 0.0), 10.0, 3.0, (-10, -20), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (-30.0, 0.0, 0.0), 10.0, 3.0, (-10, -20), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (-29.0, 0.0, 0.0), 10.0, 3.0, (-10, -20), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (5.0, 0.0, 0.0), 4.0, 3.0, (32767, -32768), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (5.0, 0.0, 0.0), 3.9999, 3.0, (32767, 32767), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (5.0, 0.0, 0.0), -5.0, 3.0, (32767, 32767), (1.0, 2.0, 3.0)),
        ((0.0, 2.0, -4.0), (5.0, 0.0, 0.0), 10.0, -3.0, (-1, 1), (1.0, 2.0, 3.0)),
        ((NAN, 2.0, -4.0), (5.0, 0.0, 0.0), 10.0, 3.0, (-1, 1), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, NAN), (5.0, 0.0, 0.0), 10.0, 3.0, (100, 1), (1.0, 2.0, 3.0)),
        ((-1.0, 2.0, -4.0), (NAN, 0.0, 0.0), 10.0, 3.0, (100, 1), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, -4.0), (NAN, 0.0, 0.0), 10.0, 3.0, (100, 1), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, -4.0), (5.0, 0.0, 0.0), NAN, 3.0, (100, 1), (1.0, 2.0, 3.0)),
        ((1.0, 2.0, -4.0), (5.0, 0.0, 0.0), 10.0, NAN, (100, 1), (1.0, 2.0, 3.0)),
        ((-1.0, 2.0, -4.0), (5.0, 0.0, 0.0), 10.0, 1.0e20, (100, 1), (1.0e30, -2.0e30, 3.0)),
        ((1.0, 2.0, -4.0), (5.0, 0.0, 0.0), 10.0, 1.0e20, (100, 1), (1.0e30, -2.0e30, 3.0)),
    ]
    for k, (view, edge, depth, radius, extents, point) in enumerate(cases):
        extra = {"view": [v if isinstance(v, int) else bits(v) for v in view], "edge": [v if isinstance(v, int) else bits(v) for v in edge]}
        view_words = struct.pack("<3I", *extra["view"])
        edge_words = struct.pack("<3I", *extra["edge"])
        stubs = [Stub(0x830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)], fills=[(0, view_words)]),
                 Stub(0x82F09C, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, edge_words)])]
        regions = [(POINT, blob(0x20, {0: ("f", point[0]), 4: ("f", point[1]), 8: ("f", point[2])}))] + globals_(extents[0], extents[1])
        regions[1] = (0xA489E8, regions[1][1])
        vectors.append(run(read, 0x6445C4, 303, regions, stubs, ecx=0, stack=[POINT, bits(depth), bits(radius)], **extra))
    return vectors


def draw_stubs():
    """The matrix, render and draw callees of the particle draws."""
    return [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x83A314, regs=("ecx", "edx"), args=2, pop=8),
            Stub(0x82FA0C, regs=("ecx",), args=3, pop=12), Stub(0x831758, regs=("ecx",)), Stub(0x82E1E8, args=1),
            Stub(0x82DA80), Stub(0x82D710, args=1, deref=[(0, 16)]), Stub(0x836248, regs=("ecx", "edx"), args=2, pop=8),
            Stub(0x82D6FC, args=2)]


def draw_regions(read, count, flags, base_flags):
    """The object, the render globals and the default color record of a draw vector."""
    entries = [particle(position=(1.0 + k, 2.0, 3.0), angles=(0x100 + k, 0x200 + k, 0x300 + k), alpha=0.25 * (k + 1) if k < 3 else 0.5) for k in range(max(count, 0))]
    return [(OBJ, burst(count, flags, entries)), (0xAF034C, blob(0x30, {0: base_flags, 0x14: 0x11112222, 0x18: 0x33334444})),
            (0xAAB500, blob(0x30, {0: 0xABCD0001, 4: 0xABCD0002, 0x18: 0xABCD0003})), image(read, 0x9FF9B0, 0x10)]


def draw_vectors(read):
    """The model hand-off 0x006446F4 and the two particle draws, 0x00644718 and 0x0064487C."""
    vectors = []
    for flags in (0x10, 0, 0x1F, 0xFFFFFFEF):
        regions = [(OBJ, burst(2, flags)), (VTABLE, blob(0x80, {0x28: SLOT_HIGH, 0x2C: SLOT_LOW}))]
        regions[0] = (OBJ, burst(2, flags, cells={0: VTABLE}))
        stubs = [Stub(0x829CC8, regs=("ecx",)), Stub(SLOT_HIGH, regs=("ecx",)), Stub(SLOT_LOW, regs=("ecx",))]
        vectors.append(run(read, 0x6446F4, 36, regions, stubs))
    for entry, size in ((0x644718, 354), (0x64487C, 702)):
        for flags in (0, 8, 4, 0xC, 0x10, 0xFFFFFFFF):
            for count in (0, 1, 3, -1):
                base = 0x1234 if flags & 4 else 0xFFFFFFFF
                vectors.append(run(read, entry, size, draw_regions(read, count, flags, base), draw_stubs()))
    return vectors


def spawn_vectors(read):
    """The particle spawners, 0x00644B3C and 0x00644CD0."""
    vectors = []
    pools = [[0, 32767, 16384, 1, 12345, 3, 20000, 7, 32766, 2, 9999, 100, 5, 6, 8, 11], [16384] * 16, [32767] * 16, [0] * 16]
    for entry, size, with_angles in ((0x644B3C, 403, True), (0x644CD0, 380, False)):
        for count in (0, 1, 2, 3, 8, 9, -1, 0x7FFFFFFF):
            for pool in pools[: 4 if count in (1, 2, 3) else 2]:
                extra = {}
                needed = 6 * max(0, count) if count <= 8 else 0
                values = (pool + [pool[-1]] * 16)[:16]
                actual = [values[i] if i < 16 else (16 if i == 16 else 0) for i in range(needed)]
                extra["rand"] = actual
                cells = {0x58: 0x1234, 0x48: 0x100 if pool[0] else -300, 0x30: ("f", 1.5), 0x34: ("f", -2.5), 0x38: ("f", 0.25),
                         0x3C: ("f", 3.0 if pool[0] else -1.0)}
                regions = [(OBJ, burst(count, 0, cells=cells)), (ANGLES, blob(0x10, {0: 0x11110001, 4: 0x22220002, 8: 0x33330003}))]
                stubs = [Stub(0x8587A5, ret=pool)]
                vectors.append(run(read, entry, size, regions, stubs, stack=[ANGLES] if with_angles else [], **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The track light.

TRACK_TABLES = (0x9355C0, 0x28)


def light(cells=None):
    """The track light object body."""
    data = {0: VTABLE, 8: 0x00020004, 0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x5C: 5, 0x60: 0x1000, 0x64: 7,
            0x90: ("f", 1.0), 0x94: ("f", 0.5), 0x98: 1, 0x9C: 0, 0xA0: 300, 0xA4: 3, 0xA8: 0}
    data.update(cells or {})
    return blob(0xB0, data)


def record(count):
    """A track record: the length at +4."""
    return blob(0x10, {4: count})


def word_rows(rows):
    """Position rows as dwords."""
    return [[v if isinstance(v, int) else bits(v) for v in row] for row in rows]


def sample_stubs(extra, lengths, rows, handles=(ANIMATION,), differences=(0,)):
    """The callees of the track sampler and the position update."""
    extra["positions"] = word_rows(rows)
    stubs = [returns(extra, 0x645B00, [RECORDS[0], RECORDS[1]], args=1), Stub(0x8304C8, args=1, pop=4), returns(extra, 0x645AE8, list(handles), args=1),
             EdxTableStub(0x82FACC, extra["positions"], regs=("ecx",), args=3, pop=12)]
    return stubs


def sampler_regions(read, lengths):
    """The track tables and the two track records."""
    return [image(read, *TRACK_TABLES), (RECORDS[0], record(lengths[0])), (RECORDS[1], record(lengths[1])), (ANIMATION, blob(0x20))]


def track_vectors(read):
    """The destructors, the track sampler, the position update and the update slot."""
    vectors = []
    # Destructors.
    for flags in (0, 1, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x644E4C, 33, [(OBJ, light({0xA8: CHILD})), (CHILD, blob(0x20))], [Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)], stack=[flags]))
        vectors.append(run(read, 0x644EE4, 33, [(OBJ, light())], [Stub(0x8171E8, regs=("ecx",)), Stub(0x5C2F74, args=1)], stack=[flags]))
    for child_word in (0, 0xFFFE, 0x0001, 0x1234):
        vectors.append(run(read, 0x644E70, 113, [(OBJ, light({0xA8: CHILD})), (CHILD, blob(0x20, {8: child_word}))], [Stub(0x7BA1F0, regs=("ecx",))]))
    vectors.append(run(read, 0x644E70, 113, [(OBJ, light({0xA8: 0}))], [Stub(0x7BA1F0, regs=("ecx",))]))
    vectors.append(run(read, 0x644F08, 77, [(OBJ, light())], [Stub(0x8171E8, regs=("ecx",))]))

    # The track sampler on its own: eax = track, edx = output, st0 = time.
    sampler = [
        (0, 10, 3.0), (1, 10, 9.0), (2, 10, 9.5), (3, 10, 20.0), (4, 1, 0.0), (0, 0, 0.0), (1, 0, -1.0), (2, 0x80000001, 5.0e9), (3, 0xFFFFFFFF, 1.0),
        (4, 0xFFFFFFFF, 5.0e9), (1, 5, NAN), (2, 100, 0.25), (0, 3, 2.0), (0, 3, 2.0000001), (0, 3, 3.0),
    ]
    for track, length, time in sampler:
        extra = {"track": track}
        time_bits = time if isinstance(time, int) else bits(time)
        extra["time"] = time_bits
        value = struct.unpack("<f", struct.pack("<I", time_bits))[0]
        stubs = sample_stubs(extra, [length, length], [(1.5, 2.5, 3.5)])
        regions = sampler_regions(read, [length, length]) + [(OUT, blob(0x10))]
        vectors.append(run(read, 0x6450D4, 142, regions, stubs, edx=OUT, registers={"eax": track, "st0": extended_from_double(value)}, **extra))
    # A time that is not a float, rounded by the store to single precision.
    wide = 2.0 + struct.unpack("<f", struct.pack("<f", 0.1))[0]
    extra = {"track": 2, "time": bits(wide)}
    stubs = sample_stubs(extra, [10, 10], [(1.5, 2.5, 3.5)])
    vectors.append(run(read, 0x6450D4, 142, sampler_regions(read, [10, 10]) + [(OUT, blob(0x10))], stubs, edx=OUT,
                       registers={"eax": 2, "st0": extended_from_double(wide)}, **extra))

    # The position update: two samples, the yaw easing and the result.
    updates = [
        # (track, time, lengths, rows, difference, swing, speed, yaw)
        (0, 1.0, (10, 10), [(0.0, 0.0, 0.0), (1.0, 2.0, 3.0)], 0x31, 5, 0x100, 0x10),
        (1, 1.0, (10, 10), [(0.0, 0.0, 0.0), (1.0, 2.0, 3.0)], 0x30, -5, 0x100, 0x10),
        (2, 1.0, (10, 10), [(1.0, 0.0, 1.0), (-2.0, 2.0, 3.0)], -0x31, 5, -0x3800, 0x10),
        (3, 9.5, (10, 10), [(1.0, 0.0, 1.0), (2.0, 2.0, -3.0)], -0x30, -5, 0x3800, 0x10),
        (4, 8.5, (10, 5), [(1.0, 0.0, 1.0), (2.0, 2.0, -3.0)], 0x7FFF, 0x1FF, 0x1000, 0x10),
        (0, 1.0, (10, 10), [(1.0, 0.0, 1.0), (1.0, 5.0, 1.0)], 0x40, 0x7FFFFFFF, 0x7FFFFFFF, 0x10),
        (0, 1.0, (10, 10), [(0.0, 0.0, 0.0), (0.0, 0.0, 0.0)], -0x40, -0x7FFFFFFF, -0x7FFFFFFF, 0x10),
        (0, 1.0, (10, 10), [(0.0, 0.0, 0.0), (-3.0, 0.0, 0.0)], 0, 5, 0x101, 0x10),
        (1, 1.0, (10, 10), [(0.0, 0.0, 0.0), (0.0, 0.0, -2.0)], 0x10, 5, -0x101, -0x20),
        (1, 1.0, (10, 10), [(0.0, 0.0, 0.0), (0.0, 0.0, -2.0)], -0x10, 5, -0x100, 0x7FFFFFFF),
        (2, 1.0, (10, 10), [(0.0, 0.0, 0.0), (0.0, 0.0, -2.0)], 0x10, 5, 0x100, 0x80000000),
        (2, 1.0, (10, 10), [(0.0, 0.0, 0.0), (NAN, 0.0, -2.0)], 0x10, 5, 0x7FFFFFFF, 0x80000000),
        (3, 1.0, (10, 10), [(0.0, 0.0, 0.0), (1.0e30, 0.0, -1.0e-30)], 0x10, 0x0200, -0x100, 0),
        (3, 1.0, (10, 10), [(5.0, 0.0, 5.0), (5.0, 0.0, 5.0)], 0x10, -0x200, -0x101, 0),
    ]
    for track, time, lengths, rows, difference, swing, speed, yaw in updates:
        extra = {}
        stubs = sample_stubs(extra, lengths, rows)
        extra["added"] = word_rows([(0.5, 1.5, -2.5)])
        stubs += [returns(extra, 0x7A900C, [difference & 0xFFFFFFFF], args=2),
                  Stub(0x82EBAC, regs=("ecx",), deref=[("edx", 12)], stores=[(OBJ + 0x38 + 4 * k, extra["added"][0][k]) for k in range(3)])]
        regions = [(OBJ, light({0x98: track, 0x90: ("f", time), 0x5C: swing, 0x64: speed, 0x60: yaw}))] + sampler_regions(read, lengths)
        vectors.append(run(read, 0x644F58, 366, regions, stubs, **extra))
    return vectors


def update_vectors(read):
    """The track light update slot, 0x00645164."""
    vectors = []
    cases = [
        # (track, time, speed, variant, light enabled, counter, cursor, handle, length)
        (0, 1.0, 0.5, 0, 1, 300, 3, 0, 10),
        (1, 15.0, 0.25, 0, 1, 5, 39, CHILD, 100),
        (1, 15.0, 0.5, 0, 1, 9, 38, CHILD, 100),
        (1, 34.5, 0.5, 4, 1, 10, 0x27, CHILD, 100),
        (1, 35.0, 0.5, 1, 1, 0, 0, CHILD, 100),
        (1, 35.1, 0.5, 0, 1, 0, 0, CHILD, 100),
        (1, 35.0, 0.5, 2, 0, 0, 0, 0, 100),
        (2, 14.0, 0.5, 0, 1, 20, 4, CHILD, 100),
        (2, 14.25, 0.75, 0, 1, 20, 4, CHILD, 100),
        (2, 14.5, 0.5, 4, 1, 20, 4, 0, 100),
        (2, 34.0, 1.0, 4, 0, 20, 4, CHILD, 100),
        (2, 34.5, 1.0, 3, 1, 20, 4, CHILD, 100),
        (2, 20.0, 0.0, 0, 1, 20, 4, CHILD, 100),
        (2, 20.0, 0.0, 0xFFFFFFFF, 1, -5, -1, CHILD, 100),
        (3, 20.0, 1.0, 0, 1, 20, 4, CHILD, 100),
        (4, 20.0, 1.0, 4, 0, 20, 4, CHILD, 100),
        (0, 9.5, 0.5, 0, 1, 0x7FFFFFF0, 0x7FFFFFFF, CHILD, 10),
        (1, 2.0, 1.0, 0, 1, -0x80000000, 0x27, CHILD, 5),
        (1, NAN, 1.0, 0, 1, 11, 0x1000, CHILD, 5),
        (1, 20.0, NAN, 4, 1, 11, 0x1000, CHILD, 100),
        (2, 20.0, 0.5, 0, 1, 20, 4, CHILD, 100),
    ]
    for track, time, speed, variant, enabled, counter, cursor, handle, length in cases:
        extra = {}
        rows = [(0.0, 0.0, 0.0), (1.0, 2.0, 3.0)]
        stubs = sample_stubs(extra, [length, length], rows)
        extra["added"] = word_rows([(0.5, 1.5, -2.5)])
        extra["rets"]["7A900C"] = [0x20]
        stubs += [Stub(0x7A900C, args=2, ret=[0x20]), Stub(0x82EBAC, regs=("ecx",), deref=[("edx", 12)], stores=[(OBJ + 0x38 + 4 * k, extra["added"][0][k]) for k in range(3)])]
        stubs += [returns(extra, 0x8144B0, [0x77, 0x88], args=5, deref=[(2, 12)]), Stub(0x814664, args=3),
                  returns(extra, 0x50981C, [CHILD], args=3),
                  returns(extra, 0x82DCBC, [bits(0.5), bits(-1.25)], regs=("ecx",), st0=True),
                  returns(extra, 0x82DDD8, [bits(0.75), bits(2.5)], regs=("ecx",), st0=True),
                  Stub(0x508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)])]
        time_cell = time if isinstance(time, int) else ("f", time)
        speed_cell = speed if isinstance(speed, int) else ("f", speed)
        regions = [(OBJ, light({0x98: track, 0x90: time_cell, 0x94: speed_cell, 0x9C: variant, 0xA0: counter, 0xA4: cursor, 0xA8: handle})),
                   (0xA8F3E4, dword(enabled)), (CHILD, blob(0x20))] + sampler_regions(read, [length, length])
        vectors.append(run(read, 0x645164, 511, regions, stubs, **extra))
    return vectors


def generate(read):
    """Write the fixtures."""
    write("006443D0_burst_step.json", step_vectors(read))
    write("006445C4_burst_view.json", view_vectors(read))
    write("006446F4_burst_draw.json", draw_vectors(read))
    write("00644B3C_burst_spawn.json", spawn_vectors(read))
    write("00644E4C_track_light.json", track_vectors(read) + update_vectors(read))
