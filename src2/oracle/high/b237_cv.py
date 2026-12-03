"""Batch 237, tag cv: 0x00678F34..0x00679ED8, the hazard pulse zone (vtable 0xB37900), the hazard motion prop (0xB37B00) and the hazard falling mine (0xB37C00).

The zone, the prop and the mine each have a deleting destructor, destructor, draw, archive release and loader, and the zone and prop a factory and constructor
(the factories sit in the gaps at 0x0067927C and 0x00679678, outside functions.tsv). Callees outside the range are logging stubs; the in-range functions run for real.
The two float-returning damage scales (0x00678FD8, 0x00679910) store their st0 at RESULT through a code cave patched over their final stack cleanup.
The x87 control word is the 53-bit one the original runs with.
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
OBJ = 0x40200000
VT = 0x40210000
EFFECT = 0x40220000
ARCH = 0x40230000
CAMERA = 0x40240000
MOTION = 0x40250000
TABLE = 0x40260000
LINK = 0x40270000
SOURCE = 0x40280000
MODEL, TEXTURES, RIG = 0x40290000, 0x402A0000, 0x402B0000
PLAYER = [0x40300000 + 0x1000 * i for i in range(4)]
PVT = 0x40380000
FN_VIEW = 0x40F00100
FN_HIT = 0x40F00200
RESULT = 0x40F10000
CAVE = 0x40F20000
SCENE = 0x13572468
G_SCENE, G_DIFFICULTY = 0xAAFCA0, 0xA9CD68

TUNING_A = 0xA8FFA8
G_ARCH_A, G_ARCH_B, G_ARCH_C = 0xA8FFB4, 0xA8FFBC, 0xA8FFD0
G_PARENT_A, G_PARENT_B = 0xACA354, 0xACA34C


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


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def glob(address, value):
    """A one-dword global region."""
    return (address, dword(fb(value)))


def obj(cells, base=OBJ):
    """The object in two regions: the low part (below 0x100) and the part at 0x320..0x350."""
    low = {k: v for k, v in cells.items() if k < 0x100}
    high = {k - 0x320: v for k, v in cells.items() if k >= 0x320}
    return [(base, blob(0x100, low)), (base + 0x320, blob(0x30, high))]


def effect_region(word=0x0000, other=0x0000):
    """An effect record: the word at +8, the word at +0x2E and marker bytes elsewhere."""
    return (EFFECT, blob(0x80, {8: ("h", word), 0x2E: ("h", other)}, seed=0x11))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    values = [v & 0xFFFFFFFF for v in values]
    extra.setdefault("rets", {})["%08X" % ident] = values
    return Stub(ident, ret=values, **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, stack=(), extra=None, patches=()):
    """One scenario with the 53-bit x87 control word."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), patches=patches, **(extra or {}))


def player_regions(specs):
    """The player records of the given specs (None: an empty slot), the shared player vtable and the slot pointers."""
    regions = [(PVT, blob(0x80, {0x60: FN_HIT}, seed=0))]
    pointers = []
    for index, spec in enumerate(specs):
        if spec is None:
            pointers.append(0)
            continue
        address = PLAYER[index]
        pointers.append(address)
        cells = {0: PVT, 0x1C: ("h", spec.get("pid", index)), 0x30: spec.get("flags", 0), 0x38: spec.get("x", 1.0), 0x3C: 2.0, 0x40: 3.0}
        regions.append((address, blob(0x44, cells, seed=0x33)))
        regions.append((address + 0x3F0, dword(spec.get("scene", SCENE))))
    return regions, pointers


def tail_patch(jump_at, cave=CAVE):
    """A jump over the final stack cleanup at jump_at into a cave that stores st0 at RESULT and returns (the cave holds fstp, add esp 0x10, ret)."""
    rel = (cave - (jump_at + 5)) & 0xFFFFFFFF
    return [(jump_at, b"\xe9" + struct.pack("<I", rel)), (cave, b"\xd9\x1d" + dword(RESULT) + b"\x83\xc4\x10\xc3")]


# ---------------------------------------------------------------------------------------------------------------------------------------------
# The hazard pulse zone: 0x00678F34..0x00679267.

ZONE_CELLS = {0: VT, 4: 0x11112222, 8: ("h", 0x0123), 0x24: TEXTURES, 0x34: MODEL, 0x38: 10.0, 0x3C: 5.0, 0x40: -3.0, 0xC0: 1.5, 0xF8: 0,
              0x32E: ("h", 0), 0x330: ("h", 0), 0x33C: MOTION, 0x340: 0, 0x344: 0, 0x348: 0}


def zone(cells=None):
    """The zone's regions with the given cells replaced."""
    merged = dict(ZONE_CELLS)
    merged.update(cells or {})
    return obj(merged)


def zone_stubs(extra, pointers=(0, 0, 0, 0), distances=(), in_range=(), view=(1,)):
    """Every callee of the zone's logic."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)), Stub(0x005C2F74, args=1),
            Stub(0x007AA094, regs=("ecx",)), returns(extra, 0x0068D5A8, list(pointers), args=1),
            returns(extra, 0x007A9180, list(distances) or [0], args=2, deref=[(0, 12), (1, 12)], st0=True),
            returns(extra, 0x007B8338, list(in_range) or [0], regs=("ecx",), args=2, pop=8),
            Stub(FN_HIT, regs=("ecx",), args=6, pop=0x18, st0=True),
            Stub(0x00508DAC, regs=("ecx",), args=1, pop=4),
            returns(extra, FN_VIEW, list(view), regs=("ecx",), args=2, pop=8),
            Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x00829CC8, regs=("ecx",)),
            Stub(0x008304E0, args=4)]


def zone_globals(read, difficulty=0, scene=SCENE, base=None):
    """The scene and difficulty globals and the two floats the zone reads from the image (900.0, 10.0)."""
    constants = image(read, 0x93B2A0, 8) if base is None else (0x93B2A0, dword(fb(900.0)) + dword(fb(base)))
    return [glob(G_SCENE, scene), glob(G_DIFFICULTY, difficulty), constants]


def zone_logic_vectors(read):
    """0x00678F34..0x00679267: the destructors, the damage scale, the hit marker, the update, the pulse steps and the draw."""
    vectors = []
    # 0x00678F34 / 0x00678F58: the deleting destructor and the destructor.
    for flags in (0, 1, 2, 3, 0x80000001):
        extra = {}
        regions = zone({0x340: EFFECT}) + [effect_region(0x0000)]
        vectors.append(run(read, 0x00678F34, 33, regions, zone_stubs(extra), ecx=OBJ, stack=[flags], extra=extra))
    vectors.append(run(read, 0x00678F34, 33, zone(), zone_stubs({}), ecx=OBJ, stack=[1], extra={}))
    for word in (0x0000, 0xFFFE, 0x8000, 0x0001, 0xFFFF):
        extra = {}
        vectors.append(run(read, 0x00678F58, 128, zone({0x340: EFFECT}) + [effect_region(word)], zone_stubs(extra), ecx=OBJ, extra=extra))
    vectors.append(run(read, 0x00678F58, 128, zone(), zone_stubs({}), ecx=OBJ, extra={}))
    # 0x00678FD8: the damage scale by difficulty and base.
    for difficulty in (0, 1, 2, 3):
        for base in (None, 2.5, -1.0, 3.1, 0.0):
            regions = zone_globals(read, difficulty, base=base) + [(RESULT, bytes(4))]
            vectors.append(run(read, 0x00678FD8, 53, regions, [], patches=tail_patch(0x679009)))
    # 0x00679010: the hit marker.
    for mask in (0, 0x00000005, 0xFFFFFFFF):
        for bit in (0, 1, 3, 0x1F, 0x20, 0x21, 0xFF, 0x1FF, 0x12345):
            vectors.append(run(read, 0x00679010, 22, zone({0x348: mask}), [], ecx=OBJ, stack=[bit]))
    # 0x00679028: the update.
    near, far = fb(100.0), fb(1000.0)
    update_cases = [
        (0, [None] * 4, [], 0),
        (0, [{}, None, None, None], [near], 0),
        (0, [{}, None, None, None], [near], RIG),
        (0, [{"scene": SCENE + 1}, None, None, None], [], 0),
        (0, [None, {}, None, None], [fb(900.0)], 0),
        (0, [None, {}, None, None], [0x445FFFFF], 0),
        (0, [None, None, {}, None], [NAN], RIG),
        (0, [{}, {}, {}, {}], [far, near, far, near], 0),
        (0, [{}, {}, {}, {}], [far, far, far, far], RIG),
        (0, [{}, {"scene": 0}, {}, None], [INF, fb(-1.0)], 0),
    ]
    for state, specs, distances, rig in update_cases:
        for phase in (0, 1):
            if phase and not distances:
                continue
            extra = {}
            players, pointers = player_regions(specs)
            regions = zone({0x32E: ("h", state), 0x330: ("h", phase + 7), 0xF8: rig}) + players + zone_globals(read)
            vectors.append(run(read, 0x00679028, 142, regions, zone_stubs(extra, pointers, distances), ecx=OBJ, extra=extra))
    for state in (2, 0xFFFF, 3, 0x8001):
        extra = {}
        vectors.append(run(read, 0x00679028, 142, zone({0x32E: ("h", state), 0xF8: RIG}) + zone_globals(read), zone_stubs(extra), ecx=OBJ, extra=extra))
    for effect in (0, EFFECT):
        extra = {}
        regions = zone({0x32E: ("h", 1), 0x330: ("h", 0), 0x340: effect, 0x344: 0x55}) + [effect_region()] + zone_globals(read)
        vectors.append(run(read, 0x00679028, 142, regions, zone_stubs(extra), ecx=OBJ, extra=extra))
    # 0x006790B8 / 0x00679558 / 0x006791DC: the pulse phases.
    for effect in (0, EFFECT):
        for phase in (0, 2):
            extra = {}
            regions = zone({0x330: ("h", phase), 0x32E: ("h", 1), 0x340: effect, 0x344: 0x1234, 0x348: 0xFFFFFFFF}) + [effect_region()] + zone_globals(read)
            vectors.append(run(read, 0x006790B8, 290, regions, zone_stubs(extra), ecx=OBJ, extra=extra))
        extra = {}
        regions = zone({0x340: effect, 0x344: 0x1234, 0x330: ("h", 2)}) + [effect_region()]
        vectors.append(run(read, 0x00679558, 47, regions, zone_stubs(extra), ecx=OBJ, extra=extra))
        extra = {}
        regions = zone({0x340: effect, 0x348: 0xFFFFFFFF, 0x32E: ("h", 1), 0x330: ("h", 2)}) + [effect_region()]
        vectors.append(run(read, 0x006791DC, 44, regions, zone_stubs(extra), ecx=OBJ, extra=extra))
    for phase in (3, 0xFFFF, 0x8000):
        extra = {}
        vectors.append(run(read, 0x006790B8, 290, zone({0x330: ("h", phase)}) + zone_globals(read), zone_stubs(extra), ecx=OBJ, extra=extra))
    for timer in (0x10, 0x98, 0x99, 0x9A, 0xA0, 0, 1, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        extra = {}
        players, pointers = player_regions([{"pid": 0x21}, {}, {"pid": 0xFFFF}, {"pid": 3}])
        regions = zone({0x330: ("h", 1), 0x344: timer, 0x348: 0}) + players + zone_globals(read, 1)
        vectors.append(run(read, 0x006790B8, 290, regions, zone_stubs(extra, pointers, in_range=[1, 0x100, 5, 1]), ecx=OBJ, extra=extra))
    # The hit loop: every guard on its own.
    hit_cases = [
        ([{}, {}, {}, {}], 0, [1, 1, 1, 1]),
        ([None, {}, None, {}], 0, [1, 1]),
        ([{"scene": SCENE ^ 1}, {}, {}, {}], 0, [1, 1, 1]),
        ([{"flags": 0x200}, {"flags": 0x400}, {"flags": 0x800}, {"flags": 0x4000000}], 0, [1]),
        ([{"flags": 0x1000}, {"flags": 0x8000000}, {"flags": 0xFFFFFFFF ^ 0x04000E00}, {"flags": 0x2000000}], 0, [1, 1, 1, 1]),
        ([{}, {}, {}, {}], 0b0101, [1, 1]),
        ([{}, {}, {}, {}], 0b1111, [1]),
        ([{}, {}, {}, {}], 0, [0, 1, 0, 0]),
        ([{"pid": 5}, {"pid": 0x24}, {"pid": 0x1F}, {"pid": 0x20}], 0x10, [1, 1, 1, 1]),
    ]
    for difficulty in (0, 1, 2, 3):
        for specs, mask, in_range in hit_cases:
            if difficulty and in_range == [1, 1, 1, 1] and mask == 0 and specs[0] == {}:
                pass
            elif difficulty > 1 and specs[0] != {}:
                continue
            extra = {}
            players, pointers = player_regions(specs)
            regions = zone({0x330: ("h", 1), 0x344: 0x50, 0x348: mask}) + players + zone_globals(read, difficulty)
            vectors.append(run(read, 0x006790B8, 290, regions, zone_stubs(extra, pointers, in_range=in_range), ecx=OBJ, extra=extra))
    # 0x00679208: the draw.
    for view in (0, 1, 0x10000, 0xFFFFFFFF):
        extra = {}
        regions = zone({0xF8: RIG, 0xC0: 2.25}) + [(VT, blob(0x80, {0x24: FN_VIEW}, seed=0))]
        vectors.append(run(read, 0x00679208, 83, regions, zone_stubs(extra, view=(view,)), ecx=OBJ, extra=extra))
    return vectors


# The archive loader, factory and constructor of the zone: 0x0067925C..0x006794FF.

def zone_setup_stubs(extra, allocations=(OBJ,), effect=EFFECT, models=(0x50000001, 0x50000002, 0x50000003)):
    """Every callee of the zone's constructor, factory, archive loader and release."""
    model, textures, motion = models
    return [returns(extra, 0x005CABA4, list(allocations), args=1), Stub(0x00770748, regs=("ecx",), args=1, pop=4),
            Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8),
            Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",)),
            returns(extra, 0x005B8610, [model], regs=("ecx",), args=1, pop=4), returns(extra, 0x005B8624, [textures], regs=("ecx",), args=1, pop=4),
            returns(extra, 0x005B8638, [motion], regs=("ecx",), args=1, pop=4), Stub(0x007AA4C8, regs=("ecx",), args=1, pop=4),
            returns(extra, 0x00509B24, [effect], args=3, deref=[(0, 12), (1, 12)]), Stub(0x00508F08, regs=("ecx",), args=1, pop=4),
            Stub(0x00508EE4, regs=("ecx",), args=1, pop=4), Stub(0x00508DAC, regs=("ecx",), args=1, pop=4),
            Stub(0x004066A8, regs=("ecx",), args=1, pop=4), returns(extra, 0x008581C5, [ARCH], args=1),
            Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)]


def zone_setup_regions(read, effect_words=(0x0000, 0x0000), archive=ARCH):
    """The regions the constructor reads and writes."""
    return [(G_ARCH_A, dword(archive)), (ARCH, blob(0x440, {0x430: 0x50000430}, seed=0x77)), (G_PARENT_A, dword(0x4A4A4A4A)), image(read, 0x9C9F14, 4),
            (0xB37914, dword(0x7BA33C)), effect_region(*effect_words), (TUNING_A, bytes(12))]


def zone_setup_vectors(read):
    """0x0067925C..0x006794D4: the archive release, the factory, the constructor, the model loader, the tuning initializer and the archive loader."""
    vectors = []
    for archive in (ARCH, 0):
        vectors.append(run(read, 0x0067925C, 30, [(G_ARCH_A, dword(archive))], zone_setup_stubs({}), extra={}))
    for effect in (EFFECT, 0):
        for words in ((0x0000, 0x0000), (0xFFFF, 0x0007), (0x1234, 0x8000)):
            if effect == 0 and words != (0x0000, 0x0000):
                continue
            for parent in (0x4A4A4A4A, 0):
                extra = {}
                regions = zone({0x340: 0xEEEEEEEE, 0x344: 0xEEEEEEEE, 0x348: 0xEEEEEEEE}) + zone_setup_regions(read, words)
                regions = [r for r in regions if r[0] != G_PARENT_A] + [(G_PARENT_A, dword(parent))]
                vectors.append(run(read, 0x006792F8, 403, regions, zone_setup_stubs(extra, effect=effect), ecx=OBJ, stack=[0x1111AAAA, 0x2222BBBB], extra=extra))
    for allocation in (OBJ, 0):
        for effect in (EFFECT, 0):
            extra = {}
            regions = zone({0x340: 0xEEEEEEEE}) + zone_setup_regions(read)
            vectors.append(run(read, 0x0067927C, 124, regions, zone_setup_stubs(extra, [allocation], effect=effect), stack=[0x2222BBBB], extra=extra))
    for archive in (ARCH, 0x12345678):
        extra = {}
        vectors.append(run(read, 0x0067948C, 37, zone() + [(G_ARCH_A, dword(archive))], zone_setup_stubs(extra), ecx=OBJ, extra=extra))
    vectors.append(run(read, 0x006794B4, 31, [(TUNING_A, blob(0x10, seed=0x5A))], [], extra={}))
    for block in (ARCH, 0):
        extra = {}
        vectors.append(run(read, 0x006794D4, 131, [(G_ARCH_A, dword(0xEEEEEEEE))], zone_setup_stubs(extra) if block else [returns(extra, 0x008581C5, [0], args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)], extra=extra))
    return vectors


# ---------------------------------------------------------------------------------------------------------------------------------------------
# The hazard motion prop: 0x00679588..0x00679883.

PROP_CELLS = {0: VT, 4: 0x11112222, 8: ("h", 0x0123), 0x24: TEXTURES, 0x34: MODEL, 0x38: 10.0, 0x3C: 5.0, 0x40: -3.0, 0x84: 0, 0xB0: 3.5, 0xB4: 0.0, 0xB8: 0.0, 0xBC: MOTION}


def prop(cells=None):
    """The prop's region with the given cells replaced."""
    merged = dict(PROP_CELLS)
    merged.update(cells or {})
    return [(OBJ, blob(0xC8, merged))]


def prop_stubs(extra, allocations=(OBJ,), distances=(0,), models=(0x50000001, 0x50000002, MOTION)):
    """Every callee of the prop."""
    model, textures, motion = models
    return [Stub(0x006131F4, regs=("ecx",)), Stub(0x005C2F74, args=1), returns(extra, 0x0078EA2C, list(distances), args=2, deref=[(0, 12), (1, 12)], st0=True),
            Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x00829CC8, regs=("ecx",)),
            Stub(0x0083046C, args=3), Stub(0x004066A8, regs=("ecx",), args=1, pop=4), returns(extra, 0x005CABA4, list(allocations), args=1),
            Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            returns(extra, 0x005B8610, [model], regs=("ecx",), args=1, pop=4), returns(extra, 0x005B8624, [textures], regs=("ecx",), args=1, pop=4),
            returns(extra, 0x005B8638, [motion], regs=("ecx",), args=1, pop=4), returns(extra, 0x008581C5, [ARCH], args=1),
            Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)]


def prop_vectors(read):
    """0x00679588..0x00679800: the destructors, draw, archive release, factory, constructor, index clamp and model loader, and the archive loader."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        extra = {}
        vectors.append(run(read, 0x00679588, 33, prop(), prop_stubs(extra), ecx=OBJ, stack=[flags], extra=extra))
    extra = {}
    vectors.append(run(read, 0x006795AC, 77, prop(), prop_stubs(extra), ecx=OBJ, extra=extra))
    # The draw: the camera distance edges.
    limit = fb(160000.0)
    for distance in (fb(100.0), limit, limit + 1, limit - 1, INF, NAN, fb(-1.0), 0):
        extra = {}
        regions = prop({0xB0: 7.25}) + [glob(0xA48A54, CAMERA), (CAMERA, blob(0x190, seed=0x44)), image(read, 0x93B330, 4)]
        vectors.append(run(read, 0x006795FC, 92, regions, prop_stubs(extra, distances=(distance,)), ecx=OBJ, extra=extra))
    for archive in (ARCH, 0):
        vectors.append(run(read, 0x00679658, 30, [(G_ARCH_B, dword(archive))], prop_stubs({}), extra={}))
    # The constructor and factory.
    for index in (0, 1, 2, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 0xFFFFFFF0, 5):
        for count in (30, 1):
            extra = {}
            regions = prop({0x84: index}) + prop_regions(read, count)
            vectors.append(run(read, 0x006796F4, 169, regions, prop_stubs(extra), ecx=OBJ, stack=[0x1111AAAA, 0x2222BBBB], extra=extra))
    for count in (0, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFF00, 2, 0x1000000, 0x1000001):
        extra = {}
        vectors.append(run(read, 0x006796F4, 169, prop({0x84: 1}) + prop_regions(read, count), prop_stubs(extra), ecx=OBJ, stack=[0x1111AAAA, 0x2222BBBB], extra=extra))
    for parent in (0x4A4A4A4A, 0):
        extra = {}
        regions = [r for r in prop() + prop_regions(read, 30) if r[0] != G_PARENT_B] + [(G_PARENT_B, dword(parent))]
        vectors.append(run(read, 0x006796F4, 169, regions, prop_stubs(extra), ecx=OBJ, stack=[0x1111AAAA, 0x2222BBBB], extra=extra))
    for allocation in (OBJ, 0):
        extra = {}
        vectors.append(run(read, 0x00679678, 124, prop({0x84: 3}) + prop_regions(read, 12), prop_stubs(extra, [allocation]), stack=[0x2222BBBB], extra=extra))
    for value in (0xFFFFFFFF, 0x80000000, 0xFFFF0000, 0, 1, 2, 0x7FFFFFFF, 0x10000):
        vectors.append(run(read, 0x006797A0, 28, prop({0x84: value}), [], ecx=OBJ, extra={}))
    for index in (0, 1, 3):
        extra = {}
        regions = prop({0x34: 0xEEEEEEEE, 0x24: 0xEEEEEEEE, 0xBC: 0xEEEEEEEE, 0x84: index}) + [(G_ARCH_B, dword(ARCH))]
        vectors.append(run(read, 0x006797BC, 68, regions, prop_stubs(extra), ecx=OBJ, extra=extra))
    for allocation in (ARCH, 0):
        extra = {}
        vectors.append(run(read, 0x00679800, 131, [(G_ARCH_B, dword(0xEEEEEEEE))], prop_stubs(extra) if allocation else [returns(extra, 0x008581C5, [0], args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)], extra=extra))
    return vectors


def prop_regions(read, count):
    """The globals and tables the prop's constructor reads: the archive, the motion record, the parent, the unsigned fix table and the setup slot."""
    return [(G_ARCH_B, dword(ARCH)), (MOTION, blob(0x10, {4: count}, seed=0x66)), (G_PARENT_B, dword(0x4A4A4A4A)), image(read, 0x9C9F8C, 4),
            image(read, 0x93B320, 12), (0xB37B14, dword(0x7BA33C))]


# ---------------------------------------------------------------------------------------------------------------------------------------------
# The hazard falling mine: 0x00679884..0x00679ED8.

MINE_CELLS = {0: VT, 4: 0x11112222, 8: ("h", 0x0120), 0x24: TEXTURES, 0x30: 0, 0x34: MODEL, 0x38: 10.0, 0x3C: 5.0, 0x40: -3.0, 0x80: 0, 0xA4: SOURCE,
              0x32E: ("h", 0), 0x33C: 0, 0x340: 0.0}


def mine(cells=None):
    """The mine's regions with the given cells replaced."""
    merged = dict(MINE_CELLS)
    merged.update(cells or {})
    return obj(merged)


def mine_stubs(extra, pointers=(0, 0, 0, 0), distances=(), in_range=(), view=(1,), pause=(0,), floor=(1.0, 0.0, 3.0), allocations=(0x40400000,) * 5,
               models=(0x50000001, 0x50000002)):
    """Every callee of the mine."""
    floor_bytes = struct.pack("<3I", *(fb(v) for v in floor))
    extra["floor"] = floor_bytes.hex()
    model_list, texture_list = list(models) * 5, list(models) * 5
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)), Stub(0x005C2F74, args=1),
            returns(extra, 0x004F7C84, list(pause)), returns(extra, 0x0068D5A8, list(pointers), args=1),
            returns(extra, 0x007A9180, list(distances) or [0], args=2, deref=[(0, 12), (1, 12)], st0=True),
            returns(extra, 0x007B8338, list(in_range) or [0], regs=("ecx",), args=2, pop=8),
            Stub(FN_HIT, regs=("ecx",), args=6, pop=0x18, st0=True),
            Stub(0x00772B44, regs=("ecx",), args=2, pop=8, fills=[(1, floor_bytes)]),
            returns(extra, FN_VIEW, list(view), regs=("ecx",), args=2, pop=8),
            Stub(0x007B5038, regs=("ecx",), args=1, pop=4, deref=[(0, 4)]), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), Stub(0x008113BC, args=1),
            returns(extra, 0x005B8610, model_list, regs=("ecx",), args=1, pop=4), returns(extra, 0x005B8624, texture_list, regs=("ecx",), args=1, pop=4),
            returns(extra, 0x005CABA4, list(allocations), args=1), Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]),
            Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x00814298, args=4, deref=[(1, 12)]),
            Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x00829CC8, regs=("ecx",)),
            Stub(0x0082E760, args=1), Stub(0x00779D4C, regs=("ecx",), args=2, pop=8, deref=[(0, 12)])]


def mine_globals(read, difficulty=0, scene=SCENE, base=None):
    """The scene, difficulty, archive and parent globals, the spawn record template and the float constants the mine reads from the image."""
    return [glob(G_SCENE, scene), glob(G_DIFFICULTY, difficulty), (G_ARCH_C, dword(ARCH)), (G_PARENT_A, dword(0x4A4A4A4A)), image(read, 0x93B540, 0x17C),
            image(read, 0x93B6CC, 0x3C), image(read, 0x93B708, 4) if base is None else (0x93B708, dword(fb(base)))]


def mine_table(entries):
    """The table pointer and the given (index: (first, second)) entries of the two-word entry table, each as its own small region."""
    return [(TABLE + index * 4, struct.pack("<HH", first, second)) for index, (first, second) in entries.items()] + [(0xAB02BC, dword(TABLE))]


def mine_vectors(read):
    """0x00679884..0x00679ED8: the destructors, the damage scale, the update, the proximity step, the detonation, its effects and the draw."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        extra = {}
        vectors.append(run(read, 0x00679884, 33, mine(), mine_stubs(extra), ecx=OBJ, stack=[flags], extra=extra))
    extra = {}
    vectors.append(run(read, 0x006798A8, 102, mine(), mine_stubs(extra), ecx=OBJ, extra=extra))
    for difficulty in (0, 1, 2, 3):
        for base in (None, 2.5, -1.0, 0.7):
            regions = mine_globals(read, difficulty, base=base) + [(RESULT, bytes(4))]
            vectors.append(run(read, 0x00679910, 53, regions, [], patches=tail_patch(0x679941)))
    # 0x00679948: the update.
    near, far = fb(100.0), fb(5000.0)
    update_cases = [
        (0, [None] * 4, [], 0),
        (0, [{}, None, None, None], [near], 0),
        (0, [{"scene": SCENE + 1}, None, None, None], [], 0),
        (0, [None, {}, None, None], [fb(2500.0)], 0),
        (0, [None, {}, None, None], [0x451C3FFF], 0),
        (0, [None, None, {}, None], [NAN], 0),
        (0, [{}, {}, {}, {}], [far, near, far, near], 0),
        (0, [{}, {}, {}, {}], [far, far, far, far], 0),
        (0, [{}, {}, {}, {}], [far, far, far, far], 3),
    ]
    for state, specs, distances, pause in update_cases:
        for paused in (0, 1, 0x100):
            if paused and (state, distances) != (0, [near]):
                continue
            extra = {}
            players, pointers = player_regions(specs)
            regions = mine({0x32E: ("h", state)}) + players + mine_globals(read)
            vectors.append(run(read, 0x00679948, 125, regions, mine_stubs(extra, pointers, distances, pause=(paused,)), ecx=OBJ, extra=extra))
    for state in (2, 0xFFFF, 3, 0x8001):
        extra = {}
        vectors.append(run(read, 0x00679948, 125, mine({0x32E: ("h", state)}) + mine_globals(read), mine_stubs(extra), ecx=OBJ, extra=extra))
    for flags in (0, 0x800000):
        extra = {}
        regions = mine({0x32E: ("h", 1), 0x30: flags, 0x80: 0}) + mine_globals(read) + player_regions([None] * 4)[0]
        vectors.append(run(read, 0x00679948, 125, regions, mine_stubs(extra, floor=(1.0, 4.0, 3.0), allocations=(0x40400000, 0, 0x40400000, 0x40400000, 0)), ecx=OBJ, extra=extra))
    # 0x006799C8: the proximity step, the height edges and the hit loop guards.
    for floor_y in (4.0, 5.0, -5.0, -4.99, 5.0 + 1e-30, 1e30, -1e30, 4.9999995):
        extra = {}
        regions = mine({0x30: 0}) + mine_globals(read) + player_regions([{}, None, None, None])[0]
        vectors.append(run(read, 0x006799C8, 249, regions, mine_stubs(extra, (PLAYER[0], 0, 0, 0), in_range=[1], floor=(1.0, floor_y, 3.0)), ecx=OBJ, extra=extra))
    for floor_y in (NAN, INF, 0xFF800000):
        extra = {}
        regions = mine({0x30: 0}) + mine_globals(read) + player_regions([{}, None, None, None])[0]
        stubs = mine_stubs(extra, (PLAYER[0], 0, 0, 0), in_range=[1], floor=(1.0, floor_y, 3.0))
        vectors.append(run(read, 0x006799C8, 249, regions, stubs, ecx=OBJ, extra=extra))
    mine_hit_cases = [
        ([{}, {}, {}, {}], 0, [1, 1, 1, 1]),
        ([None, {}, None, {}], 0, [1, 1]),
        ([{"scene": SCENE ^ 1}, {}, {}, {}], 0, [1, 1, 1]),
        ([{"flags": 0x200}, {"flags": 0x400}, {"flags": 0x800}, {"flags": 0x4000000}], 0, [1]),
        ([{"flags": 0x1000}, {"flags": 0x8000000}, {"flags": 0xFFFFFFFF ^ 0x04000E00}, {"flags": 0x2000000}], 0, [1, 1, 1, 1]),
        ([{}, {}, {}, {}], 0b0101, [1, 1]),
        ([{}, {}, {}, {}], 0b1111, [1]),
        ([{}, {}, {}, {}], 0, [0, 1, 0, 0]),
    ]
    for difficulty in (0, 1, 2, 3):
        for specs, mask, in_range in mine_hit_cases:
            if difficulty > 1 and specs[0] != {}:
                continue
            extra = {}
            players, pointers = player_regions(specs)
            regions = mine({0x30: 0, 0x33C: mask}) + players + mine_globals(read, difficulty)
            vectors.append(run(read, 0x006799C8, 249, regions, mine_stubs(extra, pointers, in_range=in_range, floor=(1.0, 1.0, 3.0)), ecx=OBJ, extra=extra))
    for flags in (0x800000, 0x7FFFFF, 0xFF800000):
        extra = {}
        players, pointers = player_regions([{}, None, None, None])
        regions = mine({0x30: flags, 0x80: LINK}) + [(LINK, blob(0x10, {4: ("h", 7)}, seed=0))] + mine_table({7: (0x9999, 0x4321)}) + players + mine_globals(read)
        vectors.append(run(read, 0x006799C8, 249, regions, mine_stubs(extra, pointers, in_range=[1]), ecx=OBJ, extra=extra))
    # 0x00679AC4: the detonation.
    for index in (0, 7, 0xB9F, 0xBA0, 0x7FFF, 0x8000, 0xFFFF, 0xFFFE, 0x1234):
        for second in (0x0000, 0xFFFF):
            extra = {}
            regions = mine({0x80: LINK}) + [(LINK, blob(0x10, {4: ("h", index)}, seed=0))] + mine_table({7: (0x9999, second), 0: (0xAAAA, second), 0xB9F: (0xBBBB, 0x4321)})
            vectors.append(run(read, 0x00679AC4, 170, regions, mine_stubs(extra), ecx=OBJ, extra=extra))
    for state_word in (0x0000, 0xFFFE, 0x8000):
        extra = {}
        regions = mine({0x80: 0, 8: ("h", state_word)}) + mine_globals(read)
        vectors.append(run(read, 0x00679AC4, 170, regions, mine_stubs(extra, allocations=(0x40400000, 0, 0x40400000, 0x40400000, 0)), ecx=OBJ, extra=extra))
    # 0x00679B70: the detonation effects.
    positions = [(10.0, 5.0, -3.0), (0.0, 0.0, 0.0), (-1.5e9, -3.25, 7.0), (1.0, INF, 2.0), (1e-20, 3.0e38, -0.0), (123.456, 0.3, 1.0)]
    for x, y, z in positions:
        for allocations in ((0x40400000,) * 5, (0, 0, 0, 0, 0), (0x40400000, 0, 0x40400000, 0, 0x40400000)):
            if allocations != (0x40400000,) * 5 and (x, y, z) != positions[0]:
                continue
            extra = {}
            regions = mine({0x38: x, 0x3C: y, 0x40: z}) + mine_globals(read)
            vectors.append(run(read, 0x00679B70, 652, regions, mine_stubs(extra, allocations=allocations), ecx=OBJ, extra=extra))
    # 0x00679DFC: the draw.
    for view in (0, 1):
        for state in (0, 1, 2, 0xFFFF, 3):
            if view == 0 and state != 1:
                continue
            extra = {}
            regions = mine({0x32E: ("h", state), 0x340: 4.0, 0xA4: SOURCE}) + [(VT, blob(0x80, {0x24: FN_VIEW}, seed=0)), (SOURCE, blob(0x10, {0xC: 5.0}, seed=0x22))] + mine_globals(read)
            vectors.append(run(read, 0x00679DFC, 218, regions, mine_stubs(extra, view=(view,)), ecx=OBJ, extra=extra))
    shadow_cases = [(0.0, 5.0), (50.0, 5.0), (100.0, 5.0), (150.0, 5.0), (4.0, 0.0), (4.0, -5.0), (4.0, NAN), (NAN, 5.0), (INF, 5.0), (0xFF800000, 5.0),
                    (4.0, 1e30), (1e-30, 1e-30), (30.0, 0.0), (-30.0, 7.0)]
    for height, factor in shadow_cases:
        extra = {}
        regions = mine({0x32E: ("h", 1), 0x340: height, 0x3C: 12.5, 0xA4: SOURCE}) + [(VT, blob(0x80, {0x24: FN_VIEW}, seed=0)), (SOURCE, blob(0x10, {0xC: factor}, seed=0x22))] + mine_globals(read)
        vectors.append(run(read, 0x00679DFC, 218, regions, mine_stubs(extra), ecx=OBJ, extra=extra))
    return vectors


def generate(read):
    """Write the four fixtures."""
    write("00678F34_hazard_pulse_zone.json", zone_logic_vectors(read))
    write("0067925C_hazard_pulse_zone_setup.json", zone_setup_vectors(read))
    write("00679588_hazard_motion_prop.json", prop_vectors(read))
    write("00679884_hazard_falling_mine.json", mine_vectors(read))
