"""Batch 237, tag cu: 0x00677FBC..0x00678F34, the episode 4 bohu object (vtable 0xB374D0), the nameko object (0xB375A0), the nameko spore emitter (0xB376C0) and the nameko spore (0xB37700),
with their factories, resource loaders and the two tuning global initializers.

The callees outside the range are logging stubs; the functions inside the range run for real (a factory runs its constructor, the emitter step runs the spawn and the spore factory and constructor).
The vtable slot 5 of every class holds 0x007BA33C in the image, so the spawn record call is stubbed there; the in-view virtual (+0x24, 0x007BA468 in the image) is a stub too, and the player damage
virtual (+0x60) is stubbed at a made-up address. The floating results the stubs return are floats the fixture keeps in the vector ("ret" lists). The float result of 0x00678D2C is captured by a code cave.
Every float vector stays on quiet NaNs. The x87 control word is the 53-bit one the original runs with.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NINF = 0xFF800000

A_OBJ = 0x40200000
B_OBJ = 0x40210000
D_OBJ = 0x40220000
C_OBJ = 0x40230000
ARCH = 0x40300000
MODEL = 0x40310000
TEXTURES = 0x40311000
MREC = 0x40320000
EFFECT = 0x40330000
PARENT = 0x40340000
SPAWN = 0x40350000
PLAYER = 0x40360000
PVT = 0x40370000
COLL = 0x40380000
CAM = 0x40390000
POS = 0x403A0000
VEL = 0x403A1000
RESULT = 0x403B0000
CAVE = 0x403C0000

FN_HIT = 0x0068A100
FN_VIEW = 0x007BA468

VT_A, VT_B, VT_C, VT_D = 0xB374D0, 0xB375A0, 0xB37700, 0xB376C0

XFORM = struct.pack("<3f", 1.5, -2.0, 3.25)
ADDFILL = struct.pack("<3f", 0.25, 7.0, -9.5)

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(fb(v)) for v in values))


def image_region(address, length):
    """A region holding the image bytes at the address."""
    return (address, image(address, length))


SPECS = {
    0x5CABA4: dict(args=1),
    0x5C2F74: dict(args=1),
    0x8581C5: dict(args=1),
    0x6132E4: dict(regs=("ecx",), args=1, pop=4),
    0x6131F4: dict(regs=("ecx",)),
    0x7BA33C: dict(regs=("ecx",), args=1, pop=4),
    0x5B7A84: dict(regs=("ecx",), args=5, pop=0x14),
    0x4066A8: dict(regs=("ecx",), args=1, pop=4),
    0x5B8610: dict(regs=("ecx",), args=1, pop=4),
    0x5B8624: dict(regs=("ecx",), args=1, pop=4),
    0x5B8638: dict(regs=("ecx",), args=1, pop=4),
    0x6797A0: dict(regs=("ecx",)),
    0x61347C: dict(regs=("ecx",)),
    0x6132AC: dict(regs=("ecx",), args=1, pop=4),
    0x82D7B0: dict(),
    0x82DA80: dict(),
    0x82D990: dict(regs=("ecx",)),
    0x82D838: dict(regs=("ecx",), deref=[("ecx", 12)]),
    0x830C04: dict(regs=("ecx", "edx")),
    0x82E9E4: dict(regs=("ecx", "edx")),
    0x82D8BC: dict(regs=("ecx", "edx")),
    0x829CC8: dict(regs=("ecx",)),
    0x82FA0C: dict(regs=("ecx",), args=3, pop=12),
    0x830AA0: dict(regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
    0x8304E0: dict(args=4),
    0x830A28: dict(args=3),
    0x82E760: dict(args=1),
    0x61CDB0: dict(args=1),
    0x520E88: dict(),
    0x7A8C04: dict(args=2, deref=[(0, 12), (1, 12)]),
    0x50B510: dict(args=2, deref=[(0, 12)]),
    0x50CD1C: dict(args=1),
    0x508F08: dict(regs=("ecx",), args=1, pop=4),
    0x508EE4: dict(regs=("ecx",), args=1, pop=4),
    0x508DAC: dict(regs=("ecx",), args=1, pop=4),
    0x508DD0: dict(regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
    0x508DB8: dict(regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
    0x50981C: dict(args=3, deref=[(0, 12)]),
    0x770748: dict(regs=("ecx",), args=1, pop=4),
    0x770660: dict(regs=("ecx",)),
    0x7BA278: dict(regs=("ecx",), args=1, pop=4),
    0x7BA1F0: dict(regs=("ecx",)),
    0x7B4E84: dict(args=1),
    0x7B9C8C: dict(regs=("ecx",)),
    0x7B9A88: dict(regs=("ecx",), args=2, pop=8),
    0x7B52C4: dict(regs=("ecx",), args=2, pop=8),
    0x7B4F54: dict(regs=("ecx",)),
    0x7B999C: dict(args=1),
    0x68D5A8: dict(args=1),
    0x7B65B4: dict(regs=("ecx",), args=2, pop=8),
    0x7B8338: dict(regs=("ecx",), args=2, pop=8),
    0x4F7C84: dict(),
    0x814298: dict(args=4, deref=[(1, 12)]),
    0x78EA2C: dict(args=2, st0=True, deref=[(0, 12), (1, 12)]),
    0x82DCBC: dict(regs=("ecx",), st0=True),
    0x82DDD8: dict(regs=("ecx",), st0=True),
    0x8587A5: dict(),
    0x82EBAC: dict(regs=("ecx", "edx")),
    FN_VIEW: dict(regs=("ecx",), args=2, pop=8),
    FN_HIT: dict(regs=("ecx",), args=6, pop=0x18, st0=True),
}


def stubs(idents, rets=None):
    """The stubs of the named callees; rets maps an ident to its list of return values."""
    out = []
    for ident in idents:
        kw = dict(SPECS[ident])
        if rets and ident in rets:
            kw["ret"] = list(rets[ident]) or [0]
        if ident == 0x830AA0:
            kw["fills"] = [(0, XFORM)]
        if ident == 0x7A8C04:
            kw["fills"] = [(0, ADDFILL)]
        out.append(Stub(ident, **kw))
    return out


def run(entry, size, regions, idents=(), rets=None, ecx=0, stack=(), patches=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    stub_list = stubs(idents, rets)
    for stub in stub_list:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    extra["xform"] = list(struct.unpack("<3I", XFORM))
    extra["addfill"] = list(struct.unpack("<3I", ADDFILL))
    return scenario(IMAGE["read"], entry, size, regions, stub_list, ecx=ecx, stack=list(stack), registers=dict(FPU), patches=list(patches), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00677FBC_ep4_bohu_object.json", bohu_vectors())
    write("006783F0_ep4_nameko_object.json", nameko_vectors())
    emitter, step = spore_vectors()
    write("00678808_ep4_nameko_spore_emitter.json", emitter)
    write("00678D2C_ep4_nameko_spore_step.json", step)


# ----------------------------------------------------------------------------------------------------------------------
# Shared regions.

def motion_record(count):
    """The motion record whose +4 holds the signed count."""
    return (MREC, blob(0x20, {4: count}, seed=0))


FLOATS = [0.0, 1.0, -1.0, 0.5, 2.0, 3.0, 10.0, -2.5, 100.7, 1e30, -1e30, 3.0e38, 1e-40, NAN, INF, NINF]


# ----------------------------------------------------------------------------------------------------------------------
# The bohu object.

A_CELLS = {0: VT_A, 0x1E: ("h", 1), 0x24: 0x11110000, 0x34: 0x22220000, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x5C: 0x1000, 0x60: 0x2000, 0x64: 0x3000, 0x68: 0.75, 0x6C: 2.0, 0x84: 0,
           0xAC: 0x0A0A0A0A, 0xB0: 3.5, 0xB4: 20.0, 0xB8: 0.5, 0xBC: MREC}


def a_with(cells):
    """The bohu object region with the cells (a dict of offset to value) replaced."""
    merged = dict(A_CELLS)
    merged.update(cells)
    return (A_OBJ, blob(0x100, merged))


BOHU_STEP_STUBS = [0x61347C, 0x6132AC, 0x82D990, 0x830C04, 0x82E9E4, 0x82D8BC, 0x830AA0, 0x82DA80, 0x7A8C04, 0x50B510, 0x50CD1C, 0x508F08, 0x508EE4, 0x508DD0]
BOHU_DRAW_STUBS = [FN_VIEW, 0x82D7B0, 0x82D838, 0x830C04, 0x82E9E4, 0x82D8BC, 0x829CC8, 0x82FA0C, 0x61CDB0, 0x8304E0, 0x520E88, 0x82DA80]
BOHU_BUILD_STUBS = [0x5CABA4, 0x6132E4, 0x7BA33C, 0x5B8610, 0x5B8624, 0x5B8638]


def effect_region():
    """The effect the step spawns: the sizes at +0x44 and +0x48 start as a marker."""
    return (EFFECT, blob(0x50, seed=0x33))


def bohu_vectors():
    """0x00677FBC..0x0067836C."""
    vectors = []
    vt = image_region(VT_A, 0x40)
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(0x677FBC, 33, [a_with({})], [0x6131F4, 0x5C2F74], ecx=A_OBJ, stack=[flags]))
    vectors.append(run(0x677FE0, 77, [a_with({})], [0x6131F4], ecx=A_OBJ))

    # The step: the motion record, the window test, the word at +0x1E, the effect creation and the kind table.
    def step(cells, window=1, effect=EFFECT):
        regions = [a_with(cells), effect_region(), image_region(0x93B100, 0x40)]
        return run(0x678030, 261, regions, BOHU_STEP_STUBS, {0x6132AC: [window], 0x50B510: [effect]}, ecx=A_OBJ)

    vectors.append(step({}))
    vectors.append(step({0xBC: 0}))
    vectors.append(step({}, window=0))
    vectors.append(step({0xBC: 0}, window=0))
    for word in (0, 1, 0x8000, 0xFFFF, 0x0100):
        vectors.append(step({0x1E: ("h", word)}))
    vectors.append(step({}, effect=0))
    for kind in (0, 1, 2, 3, 5, 0xFFFFFFFF, 0xFFFFFFFE, 0xFFFFFFFA):
        vectors.append(step({0x84: kind}))
    for scale in FLOATS:
        vectors.append(step({0x6C: fb(scale), 0x84: 1}))
    for rotation in ((0, 0, 0), (0xFFFF0001, 0x80000000, 0x7FFFFFFF)):
        vectors.append(step({0x5C: rotation[0], 0x60: rotation[1], 0x64: rotation[2]}))

    # The draw: the in-view virtual and the scale.
    def draw(cells, view=1):
        return run(0x678138, 147, [a_with(cells), vt, image_region(0x93B100, 0x40)], BOHU_DRAW_STUBS, {FN_VIEW: [view]}, ecx=A_OBJ)

    for view in (0, 1, 0x100, 0xFFFFFFFF):
        vectors.append(draw({}, view))
    for scale in FLOATS + [3.0, 7.0, 0.1, 1.0 / 3.0, 16777217.0]:
        vectors.append(draw({0x6C: fb(scale)}))
    vectors.append(draw({0x24: 0, 0x34: 0, 0xBC: 0, 0xB0: NAN}))

    # The resources.
    for archive in (ARCH, 0):
        vectors.append(run(0x6781CC, 30, [words(0xA8FF78, archive)], [0x4066A8]))
    for alloc in (ARCH, 0):
        vectors.append(run(0x67836C, 131, [words(0xA8FF78, 0x99999999)], [0x8581C5, 0x5B7A84], {0x8581C5: [alloc]}))

    # The kind normalization and the archive binding.
    for kind in (0, 1, 2, 7, 0xFFFFFFFF, 0xFFFFFFFB, 0x80000000, 0x7FFFFFFF):
        for speed in (0.75, NAN, 0xFF800001):
            vectors.append(run(0x6782E8, 37, [a_with({0x84: kind, 0x68: fb(speed)})], ecx=A_OBJ))
    binding_regions = lambda count, kind=0: [a_with({0x84: kind}), words(0xA8FF78, ARCH), image_region(0x93B100, 0x40), motion_record(count)]
    binding_rets = {0x5B8610: [MODEL], 0x5B8624: [TEXTURES], 0x5B8638: [MREC]}
    for count in (0, 1, 2, 100, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 0x80000001, 16777217, 0xFEFFFFFF, 0x12345678):
        vectors.append(run(0x678310, 92, binding_regions(count), BOHU_BUILD_STUBS[3:], binding_rets, ecx=A_OBJ))
    for kind in (1, 5, 0xFFFFFFFF):
        vectors.append(run(0x678310, 92, binding_regions(10, kind), BOHU_BUILD_STUBS[3:], binding_rets, ecx=A_OBJ))

    # The constructor and the factory.
    build_regions = lambda kind, speed, count: [a_with({0x84: kind, 0x68: fb(speed)}), words(0xACA354, PARENT), image_region(0x9C9E60, 0x10), image_region(VT_A, 0x40),
                                                words(0xA8FF78, ARCH), image_region(0x93B100, 0x40), motion_record(count)]
    for kind in (0, 1, 7, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(run(0x678268, 125, build_regions(kind, 0.75, 5), BOHU_BUILD_STUBS, binding_rets, ecx=A_OBJ, stack=[PARENT + 8, SPAWN + 0x10]))
    for speed, count in ((NAN, 0), (4.5, 0xFFFFFFFF), (-0.25, 0x80000000)):
        vectors.append(run(0x678268, 125, build_regions(1, speed, count), BOHU_BUILD_STUBS, binding_rets, ecx=A_OBJ, stack=[PARENT, SPAWN]))
    for alloc in (A_OBJ, 0):
        vectors.append(run(0x6781EC, 123, build_regions(3, 1.25, 9), BOHU_BUILD_STUBS, {**binding_rets, 0x5CABA4: [alloc]}, stack=[SPAWN + 4]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The nameko object.

B_CELLS = {0: VT_B, 0x24: 0x11110000, 0x34: 0x22220000, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x5C: 0x1000, 0x60: 0x2000, 0x64: 0x3000, 0x68: 0.75, 0x6C: 2.0, 0x84: 0,
           0xAC: 0, 0xB0: 3.5, 0xB4: 20.0, 0xB8: 0.5, 0xBC: MREC}


def b_with(cells):
    """The nameko object region with the cells (a dict of offset to value) replaced."""
    merged = dict(B_CELLS)
    merged.update(cells)
    return (B_OBJ, blob(0x100, merged))


def player_regions(entries, area=5):
    """The four players (None for an empty slot) and the area global: each entry is a dict of cells; every present player has the player vtable."""
    regions = [words(0xAAFCA0, area), (PVT, blob(0x80, {0x60: FN_HIT}, seed=0))]
    for index, cells in enumerate(entries):
        if cells is not None:
            merged = {0: PVT, 0x1C: ("h", index), 0x30: 0, 0x38: 1.0, 0x3C: 10.0, 0x40: 2.0, 0x3F0: area}
            merged.update(cells)
            low = {offset: value for offset, value in merged.items() if offset < 0x100}
            regions.append((PLAYER + 0x1000 * index, blob(0x48, low)))
            regions.append((PLAYER + 0x1000 * index + 0x3F0, blob(4, {0: merged[0x3F0]})))
    return regions


def player_slots(entries):
    """The 0x0068D5A8 return list for the slots."""
    return [0 if cells is None else PLAYER + 0x1000 * index for index, cells in enumerate(entries)]


NAMEKO_DRAW_STUBS = [FN_VIEW, 0x82D7B0, 0x82D838, 0x830C04, 0x82E9E4, 0x82D8BC, 0x829CC8, 0x830A28, 0x82E760, 0x82DA80]
NAMEKO_BUILD_STUBS = [0x5CABA4, 0x6132E4, 0x7BA33C, 0x6797A0, 0x7B9A88, 0x7B52C4, 0x7B4F54, 0x5B8610, 0x5B8624, 0x5B8638]


def nameko_vectors():
    """0x006783F0..0x006788A0 below the spore classes."""
    vectors = []
    vt = image_region(VT_B, 0x40)
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(0x6783F0, 33, [b_with({})], [0x7B4E84, 0x7B9C8C, 0x6131F4, 0x5C2F74], ecx=B_OBJ, stack=[flags]))
    vectors.append(run(0x678414, 102, [b_with({})], [0x7B4E84, 0x7B9C8C, 0x6131F4], ecx=B_OBJ))

    # The step: waiting for players, the area test, the range test (which does not stop the loop) and the playing state.
    step_stubs = [0x68D5A8, 0x7B65B4]
    full = [dict(), dict(), dict(), dict()]
    scenarios = [
        ([None, None, None, None], [0, 0, 0, 0]),
        (full, [0, 0, 0, 0]),
        (full, [1, 0, 0, 0]),
        (full, [0, 0, 0, 1]),
        (full, [1, 1, 1, 1]),
        (full, [0, 0xFFFFFFFF, 0, 0]),
        ([{0x3F0: 9}, {0x3F0: 6}, dict(), {0x3F0: 0}], [1, 1, 1, 1]),
        ([None, dict(), None, dict()], [1, 0, 1, 0]),
        ([dict(), None, None, None], [2]),
    ]
    for entries, probes in scenarios:
        regions = [b_with({0xAC: 0})] + player_regions(entries)
        vectors.append(run(0x67847C, 109, regions, step_stubs, {0x68D5A8: player_slots(entries), 0x7B65B4: probes}, ecx=B_OBJ))
    for state in (1, 2, 3, 0xFFFFFFFF, 0x80000000):
        regions = [b_with({0xAC: state})] + player_regions(full)
        vectors.append(run(0x67847C, 109, regions, step_stubs, {0x68D5A8: player_slots(full), 0x7B65B4: [1]}, ecx=B_OBJ))

    # The frame advance.
    frames = [(0.0, 1.0, 5.0), (4.5, 0.5, 5.0), (4.75, 0.5, 5.0), (5.0, 0.0, 5.0), (-1.0, -1.0, -5.0), (-6.0, -1.0, -5.0), (16777216.0, 1.0, 16777216.0), (16777216.0, 1.0, 1e9),
              (16777216.0, 1.0, 16777217.0), (1.0, 2.0, NAN), (NAN, 1.0, 5.0), (1.0, NAN, 5.0), (INF, 1.0, 5.0), (1.0, INF, INF), (NINF, 1.0, 5.0), (3.4e38, 3.4e38, INF), (1e-40, 1e-40, 1e-40)]
    for frame, step, limit in frames:
        for state in (1, 0x77):
            vectors.append(run(0x6784EC, 53, [b_with({0xB0: fb(frame), 0xB8: fb(step), 0xB4: fb(limit), 0xAC: state})], ecx=B_OBJ))

    # The draw.
    def draw(cells, view=1):
        return run(0x678524, 129, [b_with(cells), vt], NAMEKO_DRAW_STUBS, {FN_VIEW: [view]}, ecx=B_OBJ)

    for view in (0, 1, 0x100, 0xFFFFFFFF):
        vectors.append(draw({0xAC: 1}, view))
    for state in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(draw({0xAC: state}))
    vectors.append(draw({0xAC: 1, 0xB0: NAN, 0xBC: 0}))

    # The resources.
    for archive in (ARCH, 0):
        vectors.append(run(0x6785A8, 30, [words(0xA8FF8C, archive)], [0x4066A8]))
    for alloc in (ARCH, 0):
        vectors.append(run(0x678784, 131, [words(0xA8FF8C, 0x99999999)], [0x8581C5, 0x5B7A84], {0x8581C5: [alloc]}))
    vectors.append(run(0x678764, 31, [words(0xA8FF80, 0x11111111, 0x22222222, 0x33333333)]))

    binding_rets = {0x5B8610: [MODEL], 0x5B8624: [TEXTURES], 0x5B8638: [MREC]}
    for kind in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        regions = [b_with({0x84: kind}), words(0xA8FF8C, ARCH)]
        vectors.append(run(0x678724, 64, regions, NAMEKO_BUILD_STUBS[7:], binding_rets, ecx=B_OBJ))

    # The constructor and the factory.
    build_regions = lambda kind, speed, count: [b_with({0x84: kind, 0x68: fb(speed), 0xAC: 0x0A0A0A0A}), words(0xACA354, PARENT), image_region(0x9C9E88, 0x10), image_region(VT_B, 0x40),
                                                words(0xA8FF8C, ARCH), image_region(0x93B180, 0x40), motion_record(count)]
    for kind in (0, 1, 7, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x678644, 221, build_regions(kind, 0.75, 5), NAMEKO_BUILD_STUBS, binding_rets, ecx=B_OBJ, stack=[PARENT + 8, SPAWN + 0x10]))
    for speed, count in ((NAN, 0), (4.5, 0xFFFFFFFF), (-0.25, 0x80000000), (1.0, 0x7FFFFFFF), (2.0, 1), (2.0, 0xFEFFFFFF)):
        vectors.append(run(0x678644, 221, build_regions(1, speed, count), NAMEKO_BUILD_STUBS, binding_rets, ecx=B_OBJ, stack=[PARENT, SPAWN]))
    for alloc in (B_OBJ, 0):
        vectors.append(run(0x6785C8, 123, build_regions(2, 1.25, 9), NAMEKO_BUILD_STUBS, {**binding_rets, 0x5CABA4: [alloc]}, stack=[SPAWN + 4]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The spore emitter and the spore.

D_CELLS = {0: VT_D, 0x28: ("h", 0x2468), 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x5C: 0x1000, 0x60: 0x2000, 0x68: 1.5, 0x6C: 4.0, 0x84: 3, 0x90: 5}
C_CELLS = {0: VT_C, 8: ("h", 0x1234), 0x28: ("h", 0xEEEE), 0x38: 1.0, 0x3C: 10.0, 0x40: 2.0, 0x50: 1.0, 0x54: 4.0, 0x58: 2.0, 0xA4: COLL, 0x30C: 0.5, 0x310: 1.0, 0x314: 0.25,
           0x33C: EFFECT, 0x340: 3.0, 0x344: 0}


def d_with(cells):
    """The emitter region with the cells replaced."""
    merged = dict(D_CELLS)
    merged.update(cells)
    return (D_OBJ, blob(0xA0, merged))


def c_with(cells, at=C_OBJ):
    """The spore region with the cells replaced."""
    merged = dict(C_CELLS)
    merged.update(cells)
    return (at, blob(0x350, merged))


def effect_with(word=0x0000):
    """The effect task: its word at +8 and a marker everywhere else."""
    return (EFFECT, blob(0x50, {8: ("h", word)}, seed=0x33))


SPORE_BUILD_STUBS = [0x5CABA4, 0x770748, 0x7B9A88, 0x7B52C4, 0x7B4F54, 0x50981C, 0x508F08, 0x508EE4, 0x508DAC]
SPORE_STEP_STUBS = [0x82EBAC, 0x508DB8, 0x7B999C, 0x4F7C84, 0x68D5A8, 0x7B8338, FN_HIT, 0x814298]
SPAWN_STUBS = [0x82DDD8, 0x82DCBC] + SPORE_BUILD_STUBS


def spore_vectors():
    """0x00678808..0x00678F34."""
    vectors = []
    vt_d = image_region(VT_D, 0x40)
    vt_c = image_region(VT_C, 0x40)

    # The emitter destructors.
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(0x678808, 33, [d_with({})], [0x7BA1F0, 0x5C2F74], ecx=D_OBJ, stack=[flags]))
    vectors.append(run(0x67882C, 77, [d_with({})], [0x7BA1F0], ecx=D_OBJ))

    # The spore destructors: the effect task, marked for release when there is one.
    destroy_stubs = [0x7B4E84, 0x7B9C8C, 0x770660, 0x5C2F74]
    for word in (0x0000, 0x0001, 0xFFFE, 0x8000):
        vectors.append(run(0x6788A0, 138, [c_with({}), effect_with(word)], destroy_stubs[:3], ecx=C_OBJ))
    vectors.append(run(0x6788A0, 138, [c_with({0x33C: 0})], destroy_stubs[:3], ecx=C_OBJ))
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(0x67887C, 33, [c_with({}), effect_with()], destroy_stubs, ecx=C_OBJ, stack=[flags]))
    vectors.append(run(0x67887C, 33, [c_with({0x33C: 0})], destroy_stubs, ecx=C_OBJ, stack=[1]))

    # The emitter constructor and factory: the random countdown.
    emitter_regions = lambda kind: [d_with({0x84: kind}), words(0xACA350, PARENT), image_region(0x9C9EB8, 0x10), vt_d, image_region(0x93B240, 0x40)]
    emitter_stubs = [0x5CABA4, 0x7BA278, 0x7BA33C, 0x8587A5]
    for kind in (0, 1, 3, 5, 100, 0xFFFFFFFD, 0x7FFFFFFF, 0x80000000):
        for rand in (0, 1, 0x4000, 0x7FFF, 12345, 0xFFFFFFFF, 0x80000000):
            vectors.append(run(0x678C7C, 175, emitter_regions(kind), emitter_stubs, {0x8587A5: [rand]}, ecx=D_OBJ, stack=[PARENT + 4, SPAWN + 8]))
    for alloc in (D_OBJ, 0):
        vectors.append(run(0x678C00, 124, emitter_regions(4), emitter_stubs, {0x5CABA4: [alloc], 0x8587A5: [0x1234]}, stack=[SPAWN + 0x20]))

    # The spore constructor and factory.
    pos_region = (POS, blob(0x10, {0: 1.5, 4: 2.5, 8: 3.5}))
    vel_region = (VEL, blob(0x10, {0: 0.25, 4: 0.5, 8: 0.75}))
    spore_regions = lambda: [c_with({}), words(0xACA350, PARENT), image_region(0x9C9EC0, 0x10), vt_c, pos_region, vel_region, effect_with()]
    for effect in (EFFECT, 0):
        for limit in (3.0, NAN, 0xFF800000):
            vectors.append(run(0x678A8C, 372, spore_regions(), SPORE_BUILD_STUBS, {0x50981C: [effect]}, ecx=C_OBJ, stack=[PARENT + 4, POS, VEL, fb(limit)]))
    for alloc in (C_OBJ, 0):
        for effect in (EFFECT, 0):
            vectors.append(run(0x678A08, 129, spore_regions(), SPORE_BUILD_STUBS, {0x5CABA4: [alloc], 0x50981C: [effect]}, stack=[POS, VEL, fb(6.5)]))

    # The emitter spawn: the trigonometric values, the allocation and the effect.
    def spawn(cells, sines, cosines, alloc=C_OBJ, effect=EFFECT):
        regions = [d_with(cells), c_with({}), words(0xACA350, PARENT), image_region(0x9C9EC0, 0x10), vt_c, effect_with()]
        rets = {0x82DCBC: sines, 0x82DDD8: cosines, 0x5CABA4: [alloc], 0x50981C: [effect]}
        return run(0x678980, 135, regions, SPAWN_STUBS, rets, ecx=D_OBJ)

    float_sets = [([0.6, -0.8], [0.8, 0.28, 0.55]), ([0.123456789, 0.987654321], [0.3333333, 0.7071067, 0.1]), ([1.0, 0.0], [0.0, 1.0, 1.0]), ([NAN, 0.5], [0.5, NAN, 0.25]),
                  ([3.0e38, 3.0], [3.0e38, 2.0e-38, 5.0]), ([0.1, 0.2], [0.3, 0.4, 0.9])]
    for sines, cosines in float_sets:
        vectors.append(spawn({}, [fb(v) for v in sines], [fb(v) for v in cosines]))
    for speed in (0.0, -2.0, 7.0, 1e30):
        vectors.append(spawn({0x68: fb(speed), 0x6C: fb(speed)}, [fb(0.6), fb(0.7)], [fb(0.8), fb(0.9)]))
    vectors.append(spawn({}, [fb(0.6), fb(0.7)], [fb(0.8), fb(0.9)], alloc=0))
    vectors.append(spawn({}, [fb(0.6), fb(0.7)], [fb(0.8), fb(0.9)], effect=0))
    vectors.append(spawn({0x28: ("h", 0xFFFF), 0x5C: 0xFFFFFFFF, 0x60: 0x80000000}, [fb(0.6), fb(0.7)], [fb(0.8), fb(0.9)]))

    # The emitter step: the countdown, the reset and the distance to the camera.
    def step(cells, distance, camera=CAM):
        regions = [d_with(cells), words(0xA48A54, camera), (CAM + 0x178, blob(0x20, {0: 5.0, 4: 6.0, 8: 7.0})), c_with({}), words(0xACA350, PARENT), image_region(0x9C9EC0, 0x10), vt_c,
                   effect_with(), image_region(0x93B240, 0x40)]
        rets = {0x78EA2C: [fb(distance)], 0x82DCBC: [fb(0.6), fb(0.7)], 0x82DDD8: [fb(0.8), fb(0.9)], 0x5CABA4: [C_OBJ], 0x50981C: [EFFECT]}
        return run(0x67892C, 81, regions, [0x78EA2C] + SPAWN_STUBS, rets, ecx=D_OBJ)

    for counter in (5, 3, 2, 0x7FFFFFFF):
        vectors.append(step({0x90: counter}, 10.0))
    for counter in (1, 0, 0xFFFFFFFF, 0x80000000, 0x80000001):
        vectors.append(step({0x90: counter, 0x84: 7}, 10.0))
    for distance in (0.0, 99999.0, 100000.0, 100001.0, 1e30, NAN, INF, -5.0):
        vectors.append(step({0x90: 1}, distance))

    emitter_vectors, vectors = vectors, []

    # The damage scale and the hit mask.
    cave = b"\xdd\x1d" + dword(RESULT) + b"\x83\xc4\x10\xc3"
    patches = [(0x678D5D, b"\xe9" + struct.pack("<i", CAVE - (0x678D5D + 5))), (CAVE, cave)]
    for index in (0, 1, 2, 3):
        vectors.append(run(0x678D2C, 53, [words(0xA9CD68, index), image_region(0x93B240, 0x40), (RESULT, bytes(8))], patches=patches))
    for mask in (0, 0x80000001, 0xFFFFFFFF):
        for slot in (0, 1, 3, 7, 31, 32, 33, 0xFFFF, 0x10005):
            vectors.append(run(0x678D64, 22, [c_with({0x344: mask})], ecx=C_OBJ, stack=[slot]))

    # The tuning global.
    vectors.append(run(0x678F14, 31, [words(0xA8FF94, 0x11111111, 0x22222222, 0x33333333)]))

    # The spore step.
    def hit(cells, entries, probes, debug=0, area=5, difficulty=0, collider=None):
        regions = [c_with(cells), effect_with(), (COLL, blob(0x10, {0xC: 6.0 if collider is None else collider})), words(0xA9CD68, difficulty)] + player_regions(entries, area) + [image_region(0x93B240, 0x40)]
        rets = {0x4F7C84: [debug], 0x68D5A8: player_slots(entries), 0x7B8338: probes}
        return run(0x678D7C, 407, regions, SPORE_STEP_STUBS, rets, ecx=C_OBJ)

    present = [dict(), dict(), dict(), dict()]
    nobody = [None, None, None, None]
    # Falling and the rise limit.
    gravity_cancel = 0x3DDF0123
    for velocity in (2.0, 1.0, gravity_cancel, 0.1088, 0.0, -1.0, -0.0, NAN, INF, NINF):
        for limit in (3.0, 6.0, 8.0):
            vectors.append(hit({0x310: fb(velocity), 0x340: fb(limit)}, nobody, []))
    for limit in (NAN, INF, NINF):
        vectors.append(hit({0x310: fb(-1.0), 0x340: fb(limit)}, nobody, []))
    for position_y, start_y in ((10.0, 4.0), (4.0, 10.0), (NAN, 4.0), (10.0, NAN), (INF, INF), (3.4e38, -3.4e38)):
        vectors.append(hit({0x310: fb(-1.0), 0x3C: fb(position_y), 0x54: fb(start_y)}, nobody, []))
    vectors.append(hit({0x33C: 0}, nobody, []))
    for word in (0x0000, 0xFFFE, 0x8000):
        vectors.append(hit({0x310: fb(-1.0), 0x340: fb(8.0), 8: ("h", word)}, nobody, []))
    for value in (0.0, NAN, 0xFF800000, 1.0e30):
        vectors.append(hit({0x30C: fb(value), 0x310: fb(value)}, nobody, []))
    # The debug display and the player loop.
    vectors.append(hit({}, present, [1, 1, 1, 1], debug=1))
    vectors.append(hit({}, present, [1, 1, 1, 1], debug=0xFFFFFFFF))
    vectors.append(hit({}, [None, {0x1C: ("h", 7)}, None, None], [1]))
    vectors.append(hit({}, present, [0, 0, 0, 0]))
    vectors.append(hit({}, present, [1, 1, 1, 1]))
    vectors.append(hit({}, present, [0, 1, 0, 1]))
    vectors.append(hit({}, [dict(), {0x3F0: 6}, {0x3F0: 0}, {0x3F0: 0xFFFFFFFF}], [1, 1, 1]))
    for flag in (0x200, 0x400, 0x800, 0x04000000, 0x01000000, 0x80000000, 0x04000E00, 0x100):
        vectors.append(hit({}, [{0x30: flag}, None, None, None], [1]))
    vectors.append(hit({0x344: 0b1010}, present, [1, 1]))
    vectors.append(hit({0x344: 0xFFFFFFFF}, present, [1, 1, 1, 1]))
    vectors.append(hit({0x344: 0x80000000}, present, [1, 1, 1, 1]))
    for word in (0, 1, 31, 32, 33, 0xFFFF, 0x8000):
        vectors.append(hit({}, [{0x1C: ("h", word), 0x30: 0x11}, None, None, None], [1]))
    for difficulty in (0, 1, 2, 3):
        vectors.append(hit({}, [dict(), None, None, None], [1], difficulty=difficulty))
    # The vertical reach: the player below, at and above the reach (center 10.0, radius 6.0, margin 25.0).
    for player_y in (-30.0, -15.0, -14.9, 0.0, 4.0, 9.99, 10.0, 15.99, 16.0, 16.01, 100.0, NAN, INF, NINF, 1e30):
        vectors.append(hit({}, [{0x3C: fb(player_y)}, None, None, None], [1]))
    for radius in (0.0, 1.0, 9.0, -3.0, NAN, INF, 40.0):
        for player_y in (-14.0, 10.0, 17.0):
            vectors.append(hit({}, [{0x3C: fb(player_y)}, None, None, None], [1], collider=radius))
    for position_y in (-100.0, 0.5, 100.0, 1e30):
        vectors.append(hit({0x3C: fb(position_y), 0x54: fb(position_y - 6.0 if abs(position_y) < 1e10 else 0.0), 0x340: 3.0}, [dict(), None, dict(), None], [1, 0]))
    return emitter_vectors, vectors
