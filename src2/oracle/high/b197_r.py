"""Batch 197, tag r: 0x0062C11C..0x0062D4F8, the jellyfish (kurage) and the lighthouse light machine field objects."""

import math
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
KUR_VTABLE = 0xB29F40
LIT_VTABLE = 0xB2A010
ARCH = 0x40400000
MODEL = 0x40410000
TEXTURES = 0x40420000
MOTION = 0x40430000
MOTION2 = 0x40431000
MODEL_INFO = 0x40440000
MODEL_CHILD = 0x40450000
CHILD_INFO = 0x40460000
OUT_VECTOR = (1.25, 0.5, -2.5)

IMAGE = {}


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


def vtable(address):
    """The vtable region."""
    return address, bytes(IMAGE["read"](address, 0x40))


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def cells(*pairs):
    """The extra values the test hosts replay."""
    return {name: ([bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values] if isinstance(values, (list, tuple)) else values)
            for name, values in pairs}


# ------------------------------------------------------------------------------------------------ the jellyfish

KUR_ARCHIVE = 0xA8EE70
KUR_FLAGS = 0xAF034C
KUR_SAVED = 0xAAB518
KUR_COLOR = 0x9FF9B0
KUR_TYPE = 0x9C5F94
MATRIX = 0xA21740


def kur_object(fields=(), vtable_value=KUR_VTABLE):
    """A jellyfish object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x24, 0x40510000), (0x30, 0xFFFFFFFF), (0x34, MODEL), f(0x38, 1.5), f(0x3C, 3.5),
            f(0x40, -3.0), f(0x44, 0.5), f(0x48, 1.0), f(0x4C, -2.0), (0x5C, 0x1000), (0x60, 0x2000), (0x64, 0x3000),
            f(0x68, 30.0), f(0x6C, 200.0), f(0x70, 100.0), f(0xB0, 3.25), f(0xB4, 9.0), f(0xB8, 0.5), (0xBC, MOTION),
            f(0xC0, 500.0), (0xC4, 0x77), (0xC8, MOTION2), f(0xD0, 2.0), f(0xD8, 0.1), f(0xDC, 0.25), f(0xE0, -0.2),
            f(0xE4, 1.0), f(0xE8, 2.0), f(0xEC, 3.0), f(0xF0, 0.5), f(0xF4, 0.0), f(0xF8, 0.0), h(0xFC, 5), h(0xFE, 0x1234),
            b(0x100, 0), b(0x101, 0), b(0x102, 0), f(0x104, 1.0), f(0x108, 0.9), f(0x10C, 0.8), f(0x110, 0.7)]
    return OBJ, build(0x120, base + list(fields))


def kur_globals(archive=0, flags=0x1234, saved=0xA5A5A5A5):
    """The globals of the jellyfish functions."""
    return [(KUR_ARCHIVE, dword(archive)), (KUR_FLAGS, dword(flags)), (KUR_SAVED, dword(saved)),
            (KUR_COLOR, bytes(IMAGE["read"](KUR_COLOR, 0x10))), (KUR_TYPE, bytes(IMAGE["read"](KUR_TYPE, 4)))]


def kur_stubs():
    """Every callee of the jellyfish functions."""
    return [
        Stub(0x006131F4, regs=("ecx",)), Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1),
        Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[1]),
        Stub(0x004F7C84), Stub(0x004FBF00, args=1), Stub(0x0061CDB0, args=2), Stub(0x0061347C, regs=("ecx",)),
        Stub(0x006134C8, regs=("ecx",), args=1, pop=4), Stub(0x0082DCBC, regs=("ecx",), st0=True), Stub(0x008587A5),
        Stub(0x0082F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x0082DF08, regs=("ecx",), st0=True, deref=[("ecx", 12)]),
        Stub(0x00836208, args=2, st0=True, deref=[(0, 12), (1, 12)]), Stub(0x007A8C74, args=3),
        Stub(0x0082D990, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")),
        Stub(0x0082DF5C, regs=("ecx", "edx"), args=2, pop=8),
        Stub(0x0082EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, struct.pack("<3f", *OUT_VECTOR))]),
        Stub(0x0082EB80, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x008304E0, args=4),
        Stub(0x005B8610, regs=("ecx",), args=1, pop=4), Stub(0x005B8624, regs=("ecx",), args=1, pop=4),
        Stub(0x005B8638, regs=("ecx",), args=1, pop=4), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x008581C5, args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
    ]


def with_returns(stubs, returns):
    """Copy the stubs, giving the ones named in returns (ident -> list) their return values."""
    result = []
    for stub in stubs:
        if stub.ident in returns:
            stub = Stub(stub.ident, args=stub.args, regs=stub.regs, ret=returns[stub.ident], pop=stub.pop, deref=stub.deref,
                        fills=stub.fills, st0=stub.st0)
        result.append(stub)
    return result


def kur_run(read, entry, size, obj=None, ecx=OBJ, stack=(), globals_=None, extra_regions=(), paused=0, selected=0, sines=(0.5,),
            rands=(0,), lengths=(7.0,), distances=(10.0,), within=0, steps=(0x111,), check=1, allocation=ARCH, models=(0x40000001,),
            textures=(0x40000002,), motions=(MOTION, MOTION2)):
    """One jellyfish vector."""
    regions = [obj or kur_object(), vtable(KUR_VTABLE)] + (globals_ or kur_globals()) + list(extra_regions)
    returns = {
        0x004F7C84: [paused], 0x004FBF00: [selected], 0x0082DCBC: [bits(s) for s in sines], 0x008587A5: list(rands),
        0x0082DF08: [bits(v) for v in lengths], 0x00836208: [bits(v) for v in distances], 0x006134C8: [within],
        0x007A8C74: list(steps), 0x007BA468: [check], 0x008581C5: [allocation], 0x005B8610: list(models),
        0x005B8624: list(textures), 0x005B8638: list(motions),
    }
    extra = cells(("paused", [paused]), ("selected", [selected]), ("sines", [bits(s) for s in sines]), ("rands", list(rands)),
                  ("lengths", [bits(v) for v in lengths]), ("distances", [bits(v) for v in distances]), ("within", [within]),
                  ("steps", list(steps)), ("check", [check]), ("allocation", [allocation]), ("models", list(models)),
                  ("textures", list(textures)), ("motions", list(motions)))
    return scenario(read, entry, size, regions, with_returns(kur_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


SEEDS = [[(seed * 7919 + k * 10007) % 32768 for k in range(14)] for seed in range(1, 9)] + [[0] * 14, [32767] * 14, [16383, 16384] * 7,
                                                                                            [16384, 16383] * 7]
DISTANCES = [(1.0, 41.0, 250.0), (39.0, 1.0, 100.0), (250.0, 250.0, 250.0), (41.0, 39.0, 1.0), (float("nan"), 39.0, float("nan"))]


def kur_helper_vectors(read):
    """The small jellyfish functions."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(kur_run(read, 0x0062C11C, 33, stack=[flags]))
    vectors.append(kur_run(read, 0x0062C140, 77))
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(kur_run(read, 0x0062C190, 30, globals_=kur_globals(archive=archive)))
    # The range check: farther than the return range switches to state 3 unless the state is 4.
    for state in (0, 1, 2, 3, 4, 5):
        for distance in (10.0, 200.0, 200.5, float("nan"), float("inf")):
            vectors.append(kur_run(read, 0x0062CE8C, 51, obj=kur_object([b(0x100, state)]), distances=(distance,)))
    for state in (0, 4):
        for within in (0, 1, 2, 0xFFFFFFFF):
            vectors.append(kur_run(read, 0x0062CEC0, 33, obj=kur_object([b(0x100, state), f(0x68, 12.5)]), within=within))
    vectors.append(kur_run(read, 0x0062CEC0, 33, obj=kur_object([f(0x68, float("nan"))]), within=1))
    # The heading step.
    for fields in ([], [f(0x38, 3.0), f(0x40, -1.0)], [f(0x38, -1000.0), f(0x40, 1000.0)], [f(0x38, 1e30), f(0x40, float("nan"))],
                   [f(0x38, 0.5), f(0x44, 0.5), f(0x40, -2.0), f(0x4C, -2.0)], [(0x5C, 0xFFFF), (0x64, 0x7FFFFFFF)]):
        vectors.append(kur_run(read, 0x0062CEE4, 129, obj=kur_object(fields), steps=(0x2222, 0x3333)))
    # The debug report.
    for selected in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(kur_run(read, 0x0062CF68, 62, selected=selected))
    # The loader.
    for allocation in (ARCH, 0):
        vectors.append(kur_run(read, 0x0062CFA8, 131, globals_=kur_globals(archive=0x11112222), allocation=allocation))
    # The reset.
    vectors.append(kur_run(read, 0x0062D02C, 161))
    vectors.append(kur_run(read, 0x0062D02C, 161, obj=kur_object([f(0x38, -7.5), f(0x3C, 0.0), f(0x40, 123.0), b(0x100, 4), b(0x101, 1),
                                                                    (0xF8, 99), h(0xFC, 0xFFFF)])))
    # The constructor.
    for frames in (31, 1, 0, 0xFFFFFFFF, 0x80000000, 0x80000001, 0x7FFFFFFF, 60):
        motion = (MOTION, build(0x20, [(4, frames)], 0x44))
        vectors.append(kur_run(read, 0x0062C22C, 260, obj=kur_object([b(0x100, 9), b(0x101, 3), h(0xFC, 77)], vtable_value=0xDEADBEEF),
                               stack=[0x40800000 + frames % 0x100, 0x40900000 + frames % 0x100], globals_=kur_globals(archive=ARCH),
                               extra_regions=[motion]))
    return vectors


def kur_draw_vectors(read):
    """The jellyfish draw."""
    vectors = []
    for check in (0, 1, 5, 0xFFFFFFFF):
        for state, alpha, within in ((4, 0.5, 0), (4, -0.5, 0), (4, 0.0, 0), (4, float("nan"), 0), (0, 0.5, 1), (0, -0.5, 1),
                                     (0, -0.5, 0), (0, 0.0, 0), (0, float("nan"), 0), (1, -1e-3, 0), (3, 1.0, 0), (5, -2.0, 0)):
            if check != 1 and (state, alpha, within) != (4, 0.5, 0) and (state, alpha, within) != (0, -0.5, 0):
                continue
            obj = kur_object([b(0x100, state), f(0x104, alpha), f(0x70, 12.25), (0x5C, 0x111), (0x60, 0x222), (0x64, 0x333)])
            vectors.append(kur_run(read, 0x0062C330, 277, obj=obj, check=check, within=within))
    vectors.append(kur_run(read, 0x0062C330, 277, obj=kur_object([b(0x100, 4), f(0x104, 1.0)]), globals_=kur_globals(flags=0xFFFFFFFF)))
    vectors.append(kur_run(read, 0x0062C330, 277, obj=kur_object([b(0x100, 0), f(0x70, float("inf"))]), globals_=kur_globals(flags=0)))
    return vectors


def kur_update_vectors(read):
    """The jellyfish update."""
    vectors = []

    def run(fields=(), **kw):
        vectors.append(kur_run(read, 0x0062C448, 2627, obj=kur_object(fields), **kw))

    for selected in (0, 1, 2):
        run(paused=1, selected=selected)
    run([b(0x100, 3)], paused=1, selected=1)
    run([(0xBC, 0)], rands=SEEDS[0])
    # The height band, the held flag and the bob.
    for held in (0, 1):
        for y in (3.6, 3.5, 2.0, 3.58, 3.7, 4.0, 5.0, 20.0, -10.0, 3.6001, float("nan"), 1e30, -1e30):
            run([f(0x3C, y), b(0x101, held), b(0x100, 0), h(0xFC, 5)], sines=(0.5,), rands=SEEDS[1])
    for held_extra in (4.9, 4.0, 0.0, 5.0, float("nan")):
        run([b(0x101, 1), f(0x3C, 3.7), f(0xF0, held_extra)], sines=(0.5,))
    for sine in (-1.0, 0.0, 1.0, float("inf"), 0.3333333432674408):
        run([f(0x3C, 0.0), b(0x101, 0)], sines=(sine,))
    for phase in (0, 1, 0x7FFF, 0x8000, 0xFFFF, 0x4000):
        run([h(0xFE, phase)], sines=(0.25,))
    # The movement of every state.
    for state in range(0, 6):
        for held in (0, 1):
            for seed in range(0, 3):
                run([b(0x100, state), b(0x101, held), h(0xFC, 5), (0x5C, 0), (0x60, 0x12345), (0x64, 5), b(0x102, seed & 1)],
                    rands=SEEDS[seed], distances=DISTANCES[seed], within=seed % 2, steps=(0x333, 0x444))
    run([b(0x100, 2), b(0x102, 1), h(0xFC, 5), (0x60, 0x7FFFFFF0)], rands=[32767, 32767, 32767])
    run([b(0x100, 2), b(0x102, 0), h(0xFC, 5), (0x60, 0x7FFFFFF0)], rands=[32767, 32767, 32767])
    # The state transitions once the timer ran out.
    for state in range(0, 6):
        for held in (0, 1):
            if state not in (1, 2, 3) and held:
                continue
            for seed, rands in enumerate(SEEDS):
                if state != 3 and held:
                    continue
                run([b(0x100, state), b(0x101, held), h(0xFC, 0), b(0x102, seed & 1)], rands=rands, distances=DISTANCES[seed % 5],
                    within=0, sines=(-0.75,))
    for timer in (1, 0xFFFF, 0x8000, 0x7FFF):
        run([b(0x100, 1), h(0xFC, timer)], rands=SEEDS[2])
    # The distance checks after the transitions.
    for state in (0, 1, 2, 3, 4):
        for distance in (250.0, 10.0):
            run([b(0x100, state), h(0xFC, 3)], distances=(distance, distance, distance), within=1)
    run([b(0x100, 4), h(0xFC, 3), f(0x68, 1.0)], distances=(300.0, 300.0), within=1)
    return vectors


# ------------------------------------------------------------------------------------------------ the light machine

LIT_ARCHIVE = 0xA8EE8C
LIT_MODEL_GLOBAL = 0xA8EE88
LIT_TEXTURES_GLOBAL = 0xA8EE84
LIT_PARENT = 0xACA350
LIT_TYPE = 0x9C5FB4


def lit_object(fields=(), vtable_value=LIT_VTABLE):
    """A light machine object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x24, 0x40510000), (0x30, 0x12), (0x34, MODEL), f(0x38, 1.5), f(0x3C, 3.5),
            f(0x40, -3.0), (0x60, 0x2000), (0x84, 5), (0x88, 7), (0x8C, 0x123), (0x90, 0x40520000), (0x94, 0x40530000),
            f(0x98, 0.5), f(0x9C, 0.25), f(0xA0, 2.0), (0xA4, 0x1000), (0xA8, 0x4000), (0xAC, 0x5000)]
    return OBJ, build(0xB0, base + list(fields))


def lit_globals(archive=0, model=0x40000001, textures=0x40000002):
    """The globals of the light machine functions."""
    return [(LIT_ARCHIVE, dword(archive)), (LIT_MODEL_GLOBAL, dword(model)), (LIT_TEXTURES_GLOBAL, dword(textures)),
            (LIT_PARENT, dword(0x77665544)), (LIT_TYPE, bytes(IMAGE["read"](LIT_TYPE, 4)))]


def lit_stubs():
    """Every callee of the light machine functions."""
    return [
        Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1),
        Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[1]),
        Stub(0x0082DCBC, regs=("ecx",), st0=True), Stub(0x008587A5), Stub(0x0082D7B0), Stub(0x0082DA80),
        Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x00830B74, regs=("ecx",), args=3, pop=12),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1),
        Stub(0x0082DBAC), Stub(0x00831758, regs=("ecx",)), Stub(0x0082DAB0),
        Stub(0x005B8610, regs=("ecx",), args=1, pop=4), Stub(0x005B8624, regs=("ecx",), args=1, pop=4),
        Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x008581C5, args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
    ]


def lit_run(read, entry, size, obj=None, ecx=OBJ, stack=(), globals_=None, extra_regions=(), sines=(0.5,), rands=(0,), check=1,
            allocation=ARCH, models=(MODEL,), textures=(TEXTURES,)):
    """One light machine vector."""
    regions = [obj or lit_object(), vtable(LIT_VTABLE)] + (globals_ or lit_globals()) + list(extra_regions)
    returns = {0x0082DCBC: [bits(s) for s in sines], 0x008587A5: list(rands), 0x007BA468: [check], 0x008581C5: [allocation],
               0x005B8610: list(models), 0x005B8624: list(textures)}
    extra = cells(("sines", [bits(s) for s in sines]), ("rands", list(rands)), ("check", [check]), ("allocation", [allocation]),
                  ("models", list(models)), ("textures", list(textures)))
    return scenario(read, entry, size, regions, with_returns(lit_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def lit_model_regions(draw_height=0x4321):
    """The model tree the constructor and the draw read."""
    return [(MODEL, build(0x40, [(4, MODEL_INFO), (0x2C, MODEL_CHILD)], 0x31)), (MODEL_INFO, build(0x20, [(0x14, draw_height)], 0x32)),
            (MODEL_CHILD, build(0x10, [(4, CHILD_INFO)], 0x33)), (CHILD_INFO, build(0x10, [], 0x34))]


def lit_vectors(read):
    """Every function of the light machine."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(lit_run(read, 0x0062D0D0, 33, stack=[flags]))
    vectors.append(lit_run(read, 0x0062D0F4, 77))
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(lit_run(read, 0x0062D224, 30, globals_=lit_globals(archive=archive)))
    # The draw.
    for check in (0, 1, 7, 0xFFFFFFFF):
        vectors.append(lit_run(read, 0x0062D144, 167, obj=lit_object([f(0x9C, 1.75), (0xAC, 0x6000)]), check=check,
                               extra_regions=lit_model_regions(), globals_=lit_globals(model=0x40000009, textures=0x4000000A)))
    # The update.
    for phase, step, turn, turn_step, amp, sine in ((0x4000, 0x1000, 0x5000, 0x123, 0.5, 0.75), (0xFFFFFFF0, 0x20, 0xFFFFFFFF, 1, -1.5, -0.5),
                                                    (0x7FFFFFFF, 1, 0, 0xFFFFFFFF, 0.0, 1.0), (0, 0, 0, 0, 3.25, float("inf")),
                                                    (0x80000000, 0x80000000, 0x80000000, 0x80000000, 7.0, 0.1)):
        vectors.append(lit_run(read, 0x0062D1EC, 54, obj=lit_object([(0xA8, phase), (0xA4, step), (0xAC, turn), (0x8C, turn_step), f(0x98, amp)]),
                               sines=(sine,)))
    # The constructor.
    for amp_param, rate_param, rand, sine, flags in ((5, 7, 0, 0.5, 0x12), (0, 0, 32767, -0.25, 0), (-3, 7, 16384, 1.0, 0x40000000),
                                                       (100, 100, 1, 0.125, 0xFFFFFFFF), (0x7FFFFFFF, 1, 5, 3.0, 1), (-10, -10, 2, -3.0, 2),
                                                       (-10, 30000, 300, 0.1, 3), (1, 0x80000000, 20000, 0.875, 4), (-100000, 3, 77, 2.5, 5),
                                                       (1000000, 1000000, 9999, 0.0, 6), (-2147483648, 0, 12345, 0.5, 7)):
        obj = lit_object([(0x84, amp_param), (0x88, rate_param), (0x30, flags), (0xAC, 99), (0xA8, 77), (0xA4, 55)], vtable_value=0xDEADBEEF)
        vectors.append(lit_run(read, 0x0062D2BC, 399, obj=obj, stack=[0x40800000 + rand], globals_=lit_globals(archive=ARCH),
                               extra_regions=lit_model_regions(0x4321 + rand), rands=(rand,), sines=(sine,)))
    # The loader.
    for allocation in (ARCH, 0):
        vectors.append(lit_run(read, 0x0062D44C, 169, globals_=lit_globals(archive=0x11112222), allocation=allocation,
                               models=(0x40000011,), textures=(0x40000012,)))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    helpers = kur_helper_vectors(read)
    write("0062C11C_kurage.json", helpers + kur_draw_vectors(read))
    write("0062C448_kurage_update.json", kur_update_vectors(read))
    write("0062D0D0_light_machine.json", lit_vectors(read))
