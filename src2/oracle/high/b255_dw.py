"""Batch 255, tag dw: 0x0069375C..0x00695254, the field actor roster operations (vtable 0xB39460 methods and roster globals).

Every callee outside the range is a logging stub; 0x00694848 and 0x00695044 run for real under their callers.
Virtual calls go through a vtable in test memory whose slots point at logging stubs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

OBJ = 0x40100000
ACTORS = [0x40110000 + 0x1000 * k for k in range(12)]
POINT = 0x40130000
BLOCK = 0x40140000
BLOCK_SIZE = 0x1100
MATRICES = 0x40150000
RECORD = 0x40160000
VTABLE = 0x40170000
MOTION = 0x40180000
NULL_PAGE = 0x00000000

V_LEVEL = 0x40700000
V_DELETE = 0x40700400
V_MOTION = 0x40700800

GLOBALS = 0x00A94140
GLOBALS_SIZE = 0x190
TABLE = 0x00A94254
LOCK = 0x00AAB1F4
LOCAL_ID = 0x00A9C4F4
PARENT = 0x00ACA374
KEYS = 0x00A0F684
SPAWN = 0x00A905A0
SPAWN_SIZE = 12 * 0x4F8

TC = ("ecx",)
SPECS = {
    0x008003E0: dict(regs=TC, deref=[("ecx", 0x14)]),
    0x0069D1BC: dict(regs=TC),
    0x0082D990: dict(regs=TC),
    0x0083B410: dict(regs=("ecx", "edx"), deref=[("edx", 0x40)]),
    0x004D455C: dict(),
    0x0083A668: dict(args=2),
    0x00830AA0: dict(regs=TC, args=1, pop=4, deref=[("edx", 12)]),
    0x0082DA80: dict(),
    0x00685544: dict(args=1),
    0x006855A4: dict(args=1),
    0x0069B69C: dict(),
    0x006877B0: dict(regs=TC),
    0x007A2B5C: dict(regs=TC, args=3, pop=0xC),
    0x00807AC0: dict(),
    0x006AC5CC: dict(args=2),
    0x006AC5E4: dict(args=1),
    0x006AA17C: dict(regs=TC),
    0x006AA0F8: dict(regs=TC, args=1, pop=4),
    0x005CABA4: dict(args=1),
    0x006862E8: dict(regs=TC, args=4, pop=0x10),
    0x006A92E8: dict(regs=TC),
    0x00858736: dict(args=5, pop=0x14),
    0x008586D6: dict(args=4, pop=0x10),
    0x0085909D: dict(args=1),
    0x00689410: dict(regs=TC),
    0x007917B8: dict(),
    0x007BE19C: dict(args=2),
    0x006A7C58: dict(regs=TC, args=1, pop=4),
    0x00791B48: dict(),
    0x0078FCD4: dict(regs=TC, args=1, pop=4),
    0x0068AA24: dict(regs=TC),
    0x006AB3F0: dict(regs=TC, args=1, pop=4),
    0x008581C5: dict(args=1),
    0x007C1160: dict(regs=TC, args=1, pop=4),
    0x006DC358: dict(),
    0x0078B1C4: dict(),
    0x007A61A4: dict(),
    V_LEVEL: dict(regs=TC),
    V_DELETE: dict(regs=TC, args=1, pop=4),
    V_MOTION: dict(regs=TC, args=1, pop=4),
}
PROBE = 0x007B62A0
DOT = 0x0082F9E0
ACTOR_BY_ID = 0x0068D5AC


class RosterEaxStub(Stub):
    """A stub for a callee that takes its argument in eax: it logs eax in the edx field of the entry."""

    def code(self, page):
        """Return the stub body with a mov edx, eax in front (the return table stays at +0x380)."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        return (b"\x89\xc2" + head).ljust(0x380, b"\xcc") + body[0x380:]


def f32(value):
    """The dword bits of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


QNAN = 0x7FC00000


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


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def globals_image(fields=(), seed=0x77):
    """The roster globals at 0x00A94140..0x00A942D0; fields use absolute addresses."""
    return build(GLOBALS_SIZE, [(o - GLOBALS, v) for o, v in fields], seed)


def table(actors):
    """Absolute fields placing the actor pointers into the table (index -> pointer)."""
    return [(TABLE + 4 * k, p) for k, p in actors.items()]


IMAGE = {}


def run(entry, size, regions, ecx=0, stack=(), rets=None, probe_fill=None):
    """One vector; rets maps a callee to its return values (also stored in the vector as r<ident> for the replay)."""
    rets = {k: [v & 0xFFFFFFFF for v in (vs if isinstance(vs, (list, tuple)) else [vs])] for k, vs in (rets or {}).items()}
    stubs = [Stub(ident, ret=rets.get(ident, 0), **spec) for ident, spec in SPECS.items()]
    stubs.append(RosterEaxStub(ACTOR_BY_ID, regs=("edx",), ret=rets.get(ACTOR_BY_ID, 0)))
    stubs.append(Stub(DOT, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)], st0=True, relative=True, ret=rets.get(DOT, 0)))
    fills = [(2, probe_fill)] if probe_fill is not None else []
    stubs.append(Stub(PROBE, regs=TC, args=3, pop=0xC, deref=[(1, 12)], fills=fills, relative=True, ret=rets.get(PROBE, 0)))
    extra = {f"r{ident:08x}": values for ident, values in rets.items()}
    if probe_fill is not None:
        extra["probe_fill"] = probe_fill.hex()
    regions = dict(regions)
    regions.setdefault(VTABLE, build(0x40, [(0, V_DELETE), (0xC, V_MOTION), (0x38, V_LEVEL)], 0x33))
    return scenario(IMAGE["read"], entry, size, sorted(regions.items()), stubs, ecx=ecx, stack=stack, **extra)


def actor(fields=(), seed=0x5A, extent=0x40):
    """An actor image whose vtable is the test vtable, covering every field and at least extent bytes."""
    size = max([extent] + [offset + 4 for offset, _ in fields])
    return build((size + 0xF) & ~0xF, [(0, VTABLE)] + list(fields), seed)


def sparse(base, fields=(), seed=0x5A, cells=()):
    """An actor given as runs of dword cells: the vtable, every field and the extra cell offsets (writes the port makes)."""
    fields = [(0, VTABLE)] + list(fields)
    offsets = sorted({offset & ~3 for offset, _ in fields} | {offset & ~3 for offset in cells})
    image = build(offsets[-1] + 4, fields, seed)
    runs, start, end = {}, offsets[0], offsets[0] + 4
    for offset in offsets[1:]:
        if offset != end:
            runs[base + start] = image[start:end]
            start = offset
        end = offset + 4
    runs[base + start] = image[start:end]
    return runs


def subcommand_vectors():
    """0x0069375C and 0x006937C8: the 0x2C subcommands."""
    vectors = []
    for kind in (2, 0, 1, 0xFFFE, 0x8002, 0x0102):
        for first, second in ((0x1234, 0x5678), (0xFFFF0001, 0xABCDFFFF)):
            regions = {OBJ: actor([h(0x32C, kind), h(0x1C, 0x4321), (0x38, f32(1.5)), (0x40, f32(-2.25))])}
            vectors.append(run(0x0069375C, 108, regions, ecx=OBJ, stack=[first, second], rets={0x008003E0: 0x11223344}))
    vectors.append(run(0x0069375C, 108, {NULL_PAGE: build(0x80, [h(0x1C, 0x0BAD), (0x38, 7), (0x40, 9)], 0x3C)}, ecx=0,
                       stack=[1, 2], rets={0x008003E0: 5}))
    for kind in (2, 0, 1, 3):
        for radius in (2.5, -3.0, 1e20, 1e-30, float("inf")):
            regions = {OBJ: actor([h(0x32C, kind), h(0x1C, 0x00FF)]), POINT: build(0x10, [(0, f32(4.0)), (8, f32(-8.5))])}
            vectors.append(run(0x006937C8, 123, regions, ecx=OBJ, stack=[POINT, f32(radius), 0x9ABC, 0xFFFF7777],
                               rets={0x008003E0: 0x55}))
    regions = {OBJ: actor([h(0x32C, 1), h(0x1C, 7)]), POINT: build(0x10, [(0, QNAN), (8, 0xFFFFFFFF)])}
    vectors.append(run(0x006937C8, 123, regions, ecx=OBJ, stack=[POINT, QNAN, 0, 0], rets={0x008003E0: 0}))
    vectors.append(run(0x006937C8, 123, {NULL_PAGE: build(0x80, [h(0x1C, 0x0ACE)], 0x3C), POINT: build(0x10, [], 0x41)},
                       ecx=0, stack=[POINT, f32(0.5), 3, 4], rets={0x008003E0: 9}))
    write("0069375C_roster_subcommands.json", vectors)


def probe_result(flags, x, z, seed=0x6B):
    """The 0x2C-byte probe result: flags at +0x18, x at +0x1C, z at +0x24."""
    return build(0x2C, [(0x18, flags), (0x1C, f32(x) if isinstance(x, float) else x), (0x24, f32(z) if isinstance(z, float) else z)], seed)


def motion_vectors():
    """0x00694198..0x00694430: the slide probe, the damping, the locked motion entries and the bone origin."""
    vectors = []
    moving = [(0x38, f32(10.0)), (0x30C, f32(0.75)), (0x40, f32(-4.0)), (0x314, f32(1.25))]
    cases = [
        (0, 0, 1.0, 1.0, 0.0), (1, 0x100, 1.0, 1.0, -1.0), (1, 0xFFFFFEFF, 9.0, -5.0, -0.5), (1, 0, 9.0, -5.0, 0.0),
        (1, 0, 9.0, -5.0, 2.0), (1, 0, 9.0, -5.0, -1e-30), (1, 0, 9.0, -5.0, QNAN), (7, 0x200, 1e30, -1e30, -3.0),
    ]
    for hit, flags, x, z, dot in cases:
        dot_bits = dot if isinstance(dot, int) else f32(dot)
        vectors.append(run(0x00694198, 151, {OBJ: actor(moving)}, ecx=OBJ, rets={PROBE: hit, DOT: dot_bits},
                           probe_fill=probe_result(flags, x, z)))
    vectors.append(run(0x00694198, 151, {OBJ: actor([(0x38, QNAN), (0x30C, f32(1.0)), (0x40, f32(3e38)), (0x314, f32(3e38))])},
                       ecx=OBJ, rets={PROBE: 1, DOT: f32(-1.0)}, probe_fill=probe_result(0, 1.0, -3e38)))

    eps = 9.999999747378752e-06
    values = [0.0, -0.0, 1.0, -1.0, eps, -eps, f32(eps) - 1, f32(eps) + 1, 0x80000001, 0x00000001, 1e-6, -1e-6, QNAN,
              0x7F800000, 0xFF800000, 0x00800000, 3e38, 0x00000003]
    for k, x in enumerate(values):
        z = values[(k * 7 + 3) % len(values)]
        fx = x if isinstance(x, int) else f32(x)
        fz = z if isinstance(z, int) else f32(z)
        vectors.append(run(0x00694230, 114, {OBJ: actor([(0x30C, fx), (0x314, fz)])}, ecx=OBJ))

    for flags in (4, 0, 0xFFFFFFFB, 0x84):
        for word, stored in ((0x1234, 0x1234), (0xFFFF1234, 0x1234), (0x1234, 0x1235), (0xFFFF, 0xFFFF)):
            vectors.append(run(0x006942A4, 37, {OBJ: actor([(0xB0, flags), h(0xBC, stored)])}, ecx=OBJ, stack=[word]))

    for seed, motion in ((0x5A, 0x12345678), (0x00, 0xFFFF8001), (0xFF, 0)):
        vectors.append(run(0x006942CC, 60, {OBJ: actor([(0x60, 0xCAFEBABE)], seed, 0x6E0)}, ecx=OBJ, rets={0x0069D1BC: motion}))

    for lock in (0, 1, 0xFFFFFFFF):
        for flags in (0x10000, 0xFFFFFFFF, 0):
            vectors.append(run(0x00694308, 22, {OBJ: actor([(0x30, flags)]), LOCK: dword(lock)}, ecx=OBJ))

    matrices = bytes(range(256)) * 2
    for index, dest in ((0, 0x40190000), (1, 0x40190010), (7, 0), (0x04000000, 0x12345678)):
        base = MATRICES - index * 64 & 0xFFFFFFFF if index >= 4 else MATRICES
        vectors.append(run(0x00694320, 109, {OBJ: actor([(0xE0, base)]), MATRICES: matrices}, ecx=OBJ, stack=[index, dest],
                           rets={0x004D455C: 0x00AF1234, 0x0082DA80: 0x00AF0300 + index}))

    for state in (0, 1, 5, 31, 32, 0xFFFF, 0x8003, 0x12345678):
        for motion in (0xFFFF, 0x0010, 0xFFFFFFFF, 0x1234FFFE):
            vectors.append(run(0x00694390, 78, {OBJ: actor([h(0x32E, 0xBEEF), (0x33C, 0x01000001)], 0x3D)}, ecx=OBJ,
                               stack=[state, motion]))

    for flags in (0, 0x1FFF, 0x2000, 0x10000, 0x1E000, 0xFFFE1FFF):
        for word in (0x1234, 0xFFFFFFFF):
            vectors.append(run(0x006943E0, 80, {OBJ: actor([(0x328, flags), (0x60, 0x0BADF00D)], extent=0x6E0)}, ecx=OBJ, stack=[word]))

    for flags in (0, 0x4000, 0xFFFE1FFF):
        for state, current in ((3, 3), (3, 4), (0xFFFF0003, 3), (0x8000, 0x8000), (0, 0xFFFF)):
            vectors.append(run(0x00694430, 92, {OBJ: actor([(0x328, flags), h(0x32E, current), h(0xB8, 0x7777), (0x60, 0x0D0D0D0D)], extent=0x6E0)},
                               ecx=OBJ, stack=[state, 0xDEADBEEF]))
    write("00694198_roster_motion.json", vectors)


def roster(kinds, extra=(), seed=0x5A):
    """Actor images for the table slots (index -> kind word; None leaves the slot empty) and the globals."""
    regions, slots = {}, {}
    for k, kind in kinds.items():
        if kind is None:
            slots[k] = 0
            continue
        regions.update(sparse(ACTORS[k], [h(0x32C, kind), (0x30, 0x00010F0F + k), (0x60, 0x6060 + k)] + list(extra), seed + k, (0x6C8, 0x6CC, 0x6D0)))
        slots[k] = ACTORS[k]
    regions[GLOBALS] = globals_image(table(slots))
    return regions


def table_vectors():
    """0x0069448C..0x00695214: the loops over the actor table and the small global queries."""
    vectors = []
    mixes = [
        {k: None for k in range(12)},
        {k: 1 for k in range(12)},
        {0: 1, 1: 0, 2: None, 3: 2, 4: 1, 5: 0xFFFF, 6: None, 7: 1, 8: 0x0101, 9: 1, 10: None, 11: 3},
        {0: 0, 1: None, 2: 1, 3: None, 4: None, 5: None, 6: None, 7: None, 8: None, 9: None, 10: None, 11: 1},
    ]
    for mix in mixes:
        regions = roster(mix)
        vectors.append(run(0x0069448C, 44, regions, rets={0x00685544: [3, 0, 7, 9, 11, 13, 15, 17, 19, 21, 23, 25]}))
        vectors.append(run(0x006944B8, 49, regions, rets={0x006855A4: [3, 4, 5], 0x0069B69C: 0xA5A5}))
        vectors.append(run(0x00694514, 107, regions, rets={0x0069D1BC: [0x11112222, 0xFFFF0000, 0x8001, 0x5]}))
        for lock in (0, 1):
            vectors.append(run(0x00694580, 121, {**regions, LOCK: dword(lock)}))

    for id_, found, state in ((5, ACTORS[0], 1), (0xFFFF0005, ACTORS[0], 0), (0xFFFF, 0, 1), (3, ACTORS[0], 0xFFFFFFFF)):
        vectors.append(run(0x006944EC, 39, {ACTORS[0]: actor()}, stack=[id_], rets={ACTOR_BY_ID: found, 0x006877B0: state}))

    def block_image(bits, seed=0x2C):
        fields = [h(0x84 + 0x124 * k + 2, value) for k, value in enumerate(bits)]
        return build(BLOCK_SIZE, fields + [h(0x108C, 0x4567)], seed)

    bits = [0, 1, 2, 3, 0xFFFF, 0xFFFE, 0x100, 0x101, 0, 0, 1, 1, 0x8000, 0x7FFF]
    for target, id_, found, block in (
        (0, 2, ACTORS[0], BLOCK), (0x40190000, 0xFFFF, ACTORS[0], BLOCK), (0x40190000, 0x1000, ACTORS[0], BLOCK),
        (0x40190000, 0xFFFF0FFF, ACTORS[0], BLOCK), (0x40190000, 0x0FFF, 0, BLOCK), (0x40190000, 7, ACTORS[0], 0),
        (0x40190000, 0x10007, ACTORS[0], BLOCK),
    ):
        regions = {ACTORS[0]: actor([(0x45C, block)]), BLOCK: block_image(bits)}
        vectors.append(run(0x006945FC, 171, regions, stack=[target, id_], rets={ACTOR_BY_ID: found, 0x007A2B5C: 0x77}))
    vectors.append(run(0x006945FC, 171, {ACTORS[0]: actor([(0x45C, BLOCK)]), BLOCK: block_image([1] * 14, 0x00)},
                       stack=[1, 1], rets={ACTOR_BY_ID: ACTORS[0]}))
    vectors.append(run(0x006945FC, 171, {ACTORS[0]: actor([(0x45C, BLOCK)]), BLOCK: block_image([0] * 14, 0xFF)},
                       stack=[1, 1], rets={ACTOR_BY_ID: ACTORS[0]}))

    for id_, found, block in ((1, ACTORS[0], BLOCK), (0xFFFF0001, 0, BLOCK), (2, ACTORS[0], 0)):
        regions = {ACTORS[0]: actor([(0x45C, block)]), BLOCK: block_image(bits)}
        vectors.append(run(0x00694754, 41, regions, stack=[id_], rets={ACTOR_BY_ID: found}))

    for local, found in ((3, ACTORS[0]), (0xFFFF0003, 0), (0x12345678, ACTORS[0])):
        regions = {ACTORS[0]: actor([(0x3DC, 0x3D3D3D3D)]), LOCAL_ID: dword(local), GLOBALS: globals_image([(0x00A94244, 0x44444444)])}
        vectors.append(run(0x00694C6C, 30, regions, rets={ACTOR_BY_ID: found}))

    for entry in (0x00694C8C, 0x00694CA0, 0x00694CB4, 0x00694CC8):
        callee = {0x00694C8C: 0x006DC358, 0x00694CA0: 0x0078B1C4, 0x00694CB4: 0x0078B1C4, 0x00694CC8: 0x007A61A4}[entry]
        for value in (0, 1, 2, 0xB, 0xFFFFFFFF, 0x101):
            vectors.append(run(entry, 17, {}, rets={callee: value}))

    for value in (0, 0x1234, 0xFFFFFFFF):
        vectors.append(run(0x0069479C, 6, {}, ecx=0x40100000, rets={0x00807AC0: value}))

    for mask, answers in ((0x10, [0, 0, 0, 0]), (0x20, [1]), (0x40, [0, 5]), (0xFFFFFFFF, [0, 0, 0, 0xFFFFFFFF]), (0, [0, 0, 1])):
        vectors.append(run(0x00695214, 63, {GLOBALS: globals_image([(0x00A94244, 0x99999999)])}, stack=[mask],
                           rets={0x007C1160: answers}))
    write("0069448C_roster_table.json", vectors)


def field_vectors():
    """0x00694780..0x006951A0: the small field accessors, the level lookups, the input-held update and the flag setters."""
    vectors = []
    for value in (0, 0x12345678, 0xFFFFFFFF):
        vectors.append(run(0x00694780, 7, sparse(OBJ, [(0x3DC, value)]), ecx=OBJ))
    for value in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(run(0x00694788, 19, sparse(OBJ, [(0x3E4, value)]), ecx=OBJ))

    for level, kind in ((0, 0), (5, 3), (198, 0xFF), (199, 1), (200, 2), (0xFFFFFFFF, 0x80), (0x80000000, 0x7F)):
        vectors.append(run(0x006947A4, 53, sparse(OBJ, [b(0x961, kind)]), ecx=OBJ, rets={V_LEVEL: level, 0x006AC5CC: 0x4242}))

    for current, amount, cap in ((10, 5, 100), (10, 500, 100), (0, 0xFFFFFFF0, 100), (0x7FFFFFFF, 1, 0x7FFFFFFF),
                                 (50, 0, 0xFFFFFFFF), (50, 0, 50), (0x80000000, 0, 5)):
        regions = {OBJ: actor([(0x2B4, RECORD)]), RECORD: build(0x40, [(0x1C, current)])}
        vectors.append(run(0x006947DC, 57, regions, ecx=OBJ, stack=[amount], rets={0x006AC5E4: cap}))

    for flags in (0, 8, 0xFFFFFFF7, 0xFFFFFFFF):
        for level in (0, 1, 5, 25, 37, 99, 100, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 0xFFFFFF9C):
            vectors.append(run(0x00694848, 145, sparse(OBJ, [(0x964, flags)]), ecx=OBJ, rets={V_LEVEL: level}))

    for counter, level, flags in ((0, 0, 0), (19, 99, 8), (20, 99, 8), (59, 0, 0), (58, 0, 0), (0xFFFFFFFF, 0, 0), (0x7FFFFFFF, 1, 8)):
        vectors.append(run(0x00694818, 46, sparse(OBJ, [(0x37C, counter), (0x964, flags)]), ecx=OBJ, rets={V_LEVEL: level}))

    for bit in (0, 1, 5, 31, 32, 33, 0xFFFFFFFF):
        for mask in (0, 0xFFFFFFFF, 0x80000022):
            vectors.append(run(0x00694C24, 22, sparse(OBJ, [(0x350, mask)]), ecx=OBJ, stack=[bit]))
            vectors.append(run(0x00694C3C, 34, sparse(OBJ, [(0x350, mask)]), ecx=OBJ, stack=[bit]))
    vectors.append(run(0x00694C60, 9, {}, ecx=OBJ))
    vectors.append(run(0x00694C60, 9, {}, ecx=0xFFFFFF00))

    keys = build(8, [(0, 0x20), (4, 0x80)])
    input_cases = [
        dict(flagged=1, mirror=2), dict(flagged=1, mirror=0xFFFFFFFD), dict(flagged=5, mirror=0xFFFFFFFF),
        dict(kind=0), dict(kind=0xFFFE), dict(kind=0x0101), dict(locale=0), dict(locale=0x100), dict(locale=0xFFFFFF01),
        dict(option=1, key=1, mirror=2), dict(option=0, key=1, mirror=0), dict(option=7, key=0, window=0, mirror=2),
        dict(key=0, window=0x40190000, window_test=1, mirror=2), dict(key=0, window=0x40190000, window_test=0, mirror=2),
        dict(key=0, window=0x40190000, window_test=0, mirror=0), dict(key=0, window=0x40190000, window_test=3, mirror=0xFFFFFFFF),
    ]
    for case in input_cases:
        fields = [h(0x32C, case.get("kind", 1)), h(0x1C, 0x0203), (0x524, case.get("mirror", 0)), (0x538, 0x53535353), (0x5AC, 0x5A5A5A5A)]
        rets = {
            0x00689410: case.get("flagged", 0), 0x007917B8: case.get("locale", 0x409), 0x007BE19C: case.get("option", 0),
            0x006A7C58: case.get("key", 0), 0x00791B48: case.get("window", 0), 0x0078FCD4: case.get("window_test", 0),
            0x0068AA24: 0x40191000, 0x006AB3F0: 0x6AB3,
        }
        vectors.append(run(0x00694F0C, 311, {**sparse(OBJ, fields), KEYS: keys}, ecx=OBJ, rets=rets))
    vectors.append(run(0x00695044, 20, {}, ecx=OBJ, rets={0x0068AA24: 0, 0x006AB3F0: 0xFFFFFFFF}))

    for flags in (0, 8, 0x10, 0x18, 0x20, 0x40, 0x60, 0x50, 0xFFFFFFFF, 0xFFFFFF8F):
        vectors.append(run(0x00695058, 47, sparse(OBJ, [(0x964, flags)], cells=(0x3E4,)), ecx=OBJ))
        vectors.append(run(0x00695088, 47, sparse(OBJ, [(0x964, flags)], cells=(0x3E8,)), ecx=OBJ))
        vectors.append(run(0x006951A0, 82, sparse(OBJ, [(0x964, flags)], cells=(0x2E8,)), ecx=OBJ))

    for motion, word in ((MOTION, 0x1234), (MOTION, 0xFFFF8765), (0, 0x55)):
        regions = {**sparse(OBJ, [(0x38C, motion)]), MOTION: build(0x10, [(0, VTABLE)])}
        vectors.append(run(0x00695188, 24, regions, ecx=OBJ, stack=[word]))
    write("00694780_roster_fields.json", vectors)


def spawn_image(flags, seed=0x31):
    """The twelve spawn records with the given +0x4E8 flags and recognizable fields."""
    image = bytearray(fill(SPAWN_SIZE, seed))
    for k, value in enumerate(flags):
        base = k * 0x4F8
        struct.pack_into("<I", image, base + 0x4E8, value)
        for offset in (0, 4, 8, 0x4EC, 0x4F0, 0x4F4):
            struct.pack_into("<I", image, base + offset, 0xA0000000 + k * 0x1000 + offset)
    return bytes(image)


def rebuilt(k):
    """The two field runs the rebuild writes in an allocated actor (+0x41C..+0x428 and +0xEB0..+0xEB8)."""
    return {ACTORS[k] + 0x41C: build(12, [], 0x10 + k), ACTORS[k] + 0xEB0: build(8, [], 0x20 + k)}


def spawn_vectors():
    """0x00694CDC..0x006950B8: the spawn record save and rebuild, the static initializer and its exit routine and the buffer setup."""
    vectors = []
    for mix in ({k: None for k in range(12)}, {k: 1 for k in range(12)},
                {0: 1, 1: 0, 2: None, 3: 2, 4: 1, 5: None, 6: 0xFFFF, 7: 1, 8: None, 9: 0x8001, 10: 1, 11: None}):
        regions = roster(mix)
        vectors.append(run(0x00694CDC, 103, regions, rets={0x006AA17C: [1, 2, 3], V_DELETE: [0x10, 0x20]}))

    allocations = [ACTORS[k] for k in range(12)]
    for flags, allocs in (
        ([0] * 12, allocations), ([1] * 12, allocations), ([0xFFFFFFFF, 2, 3, 0, 0x80000001, 0, 1, 0, 0, 1, 0, 0xFFFFFFFE], allocations),
    ):
        regions = {SPAWN: spawn_image(flags), PARENT: dword(0xCAFE0001)}
        for k in range(12):
            regions.update(rebuilt(k))
        vectors.append(run(0x00694D44, 295, regions, rets={0x005CABA4: allocs, 0x006862E8: 0x99}))
    regions = {SPAWN: spawn_image([1, 0, 1] + [0] * 9), PARENT: dword(0), NULL_PAGE: build(0x1000, [], 0x3C), **rebuilt(2)}
    vectors.append(run(0x00694D44, 295, regions, rets={0x005CABA4: [0, ACTORS[2]]}))

    for seed in (0x00, 0xFF):
        regions = {GLOBALS: globals_image(seed=seed)}
        vectors.append(run(0x00694E6C, 135, regions, rets={0x0085909D: 0, 0x00858736: 1}))
    vectors.append(run(0x00694E6C, 135, {GLOBALS: globals_image()}, rets={0x0085909D: 0xFFFFFFFF}))
    vectors.append(run(0x00694EF4, 23, {}, rets={0x008586D6: 0x00A905A0}))
    vectors.append(run(0x00694EF4, 23, {}, rets={0x008586D6: 0}))

    states = [
        ({}, [0x50000000, 0x60000000, 0x70000000]),
        ({0x00A94250: 1, 0x00A9424C: 2, 0x00A942B4: 3}, [0x51]),
        ({0x00A94250: 1}, [0x60000000, 0]),
        ({0x00A9424C: 0xFFFFFFFF}, [0, 0x70000000]),
        ({0x00A942B4: 0x12}, [0, 0]),
    ]
    for cells, allocs in states:
        fields = [(a, 0) for a in (0x00A94250, 0x00A9424C, 0x00A942B4)] + list(cells.items())
        vectors.append(run(0x006950B8, 208, {GLOBALS: globals_image(fields)}, rets={0x008581C5: allocs}))
    write("00694CDC_roster_spawn.json", vectors)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    subcommand_vectors()
    motion_vectors()
    table_vectors()
    field_vectors()
    spawn_vectors()
