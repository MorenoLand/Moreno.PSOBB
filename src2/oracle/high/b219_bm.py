"""Batch 219, tag bm: 0x0065A2E0..0x0065B784, three small field object classes and the ambient flock object.

The player-character data load object (vtable 0x00B329A0), the collider prop (0x00B32970), the ambient flock object (0x00B32A70, whose
update at 0x0065A5F0 and factory at 0x0065B068 are not in functions.tsv), the destructors of the collider map objects (0x00B32D00 on
0x00B32CD0) and the tuning-global initializers in between. The absolute value (0x0082E900) and the signed square root (0x0082DC9C) run for
real in the update; every other callee outside the range is a logging stub.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
AUX = 0x40210000
PART = 0x40300000
ENT = 0x40400000
CAM = 0x40500000
VT = 0x40600000
ARCH = 0x40700000
NaN = 0x7FC00000
G_PARENT = 0xACA350
G_VARIANT = 0xA8F87C
G_ARCHIVE = 0xA8F878
G_SUPPRESS = 0xA16380
G_CAMERA = 0xA48A54
G_AVOID = 0xA9C4F4
CONSTS = 0x938300
CONSTS_SIZE = 0xF0
ANGLES = 0x9382F0
SLOT_IN_VIEW = 0x7BA468
RANDS = [0x1234, 0x7FFF, 0, 0x4000, 0x2000, 0x6000, 0x0100, 0x7000, 0x0777, 0x3333, 0x5555, 0x0ABC, 0x7FFE, 1, 0x2222, 0x6666]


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


def consts(read, cells=None):
    """The tuning constants and tables at 0x00938300 from the image, with dword overrides by address."""
    data = bytearray(read(CONSTS, CONSTS_SIZE))
    for address, value in (cells or {}).items():
        struct.pack_into("<I", data, address - CONSTS, value & 0xFFFFFFFF)
    return (CONSTS, bytes(data))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host as call_XXXXXXXX."""
    values = [v & 0xFFFFFFFF for v in values]
    extra["call_%08X" % ident] = values
    return Stub(ident, ret=values, **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


def check_rands(vector):
    """The rand stub holds sixteen results: a vector must not call it more often."""
    count = sum(1 for line in vector["calls"] if line.startswith("008587a5"))
    assert count <= 16, count
    return vector


# The player-character data load object.

def load_object_vectors(read):
    """0x0065A2E0 and 0x0065A4E8."""
    vectors = []
    cases = [(0x11111111, 0x22222222, 0x33333333, 0x1234, 0x44444444, 0x55555555, 0x66666666), (0, 0, 0, 0, 0, 0, 0),
             (0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFF, 0xFFFFFFFF, 0, 0x77777777), (1, 2, 3, 0xABCD1234 & 0xFFFFFFFF, 6, 7, 8), (0x40, 0x41, 0x42, 0x8000, 0x43, 0x44, 0x45),
             (9, 8, 7, 6, 5, 4, 3)]
    for k, (a, b, c, word, d, e, parent) in enumerate(cases):
        regions = [(OBJ, blob(0x100, {0x2C: 0xDEAD0000 + k})), (AUX, blob(0x20, {0: a, 4: b, 8: c})), (0xAACAC0, dword(0x40800000 + k))]
        stubs = [Stub(0x8193CC, regs=("ecx",), args=1, pop=4), Stub(0x7B34C0), Stub(0x5BA3F4, args=4)]
        vectors.append(run(read, 0x0065A2E0, 210, regions, stubs, ecx=OBJ, stack=[AUX, d, word, e, 0x1000 + k, parent]))
    for loaded in (1, 0, 2, 0xFFFFFFFF, 0x10001, 0x80000001):
        for flags in (0, 0x8000, 0xFFFF, 0xFFFE):
            vectors.append(run(read, 0x0065A4E8, 23, [(OBJ, blob(0x100, {0x2C: loaded, 8: ("h", flags)}))], ecx=OBJ))
    write("0065A2E0_npcplayerchar_data_load.json", vectors)


# The collider prop.

def prop_vectors(read):
    """0x0065A3B4, 0x0065A430 and the two template head setters."""
    vectors = []

    def stubs(extra):
        return [Stub(0x7B4B48, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), Stub(0x7B9A88, regs=("ecx",), args=2, pop=8),
                Stub(0x7B4F54, regs=("ecx",))]

    for k, raw in enumerate([0, 5, 0xFFFFFFFF, 0x80000000, 0x12345678]):
        extra = {}
        regions = [(OBJ, blob(0x100, {0x84: raw, 0xAC: 0x11111111, 0xB0: 0x22222222, 0xB4: 0x33333333})), (0xB32984, dword(0x7BA33C))]
        vectors.append(run(read, 0x0065A430, 158, regions, stubs(extra), ecx=OBJ, stack=[0x40280000 + k, 0x9000 + k]))
    for k, allocated in enumerate([OBJ, 0, OBJ]):
        extra = {}
        regions = [(OBJ, blob(0x100, {0x84: 7 + k})), (G_PARENT, dword(0x40280000 + k)), (0xB32984, dword(0x7BA33C))]
        s = stubs(extra) + [returns(extra, 0x5CABA4, [allocated], args=1)]
        vectors.append(run(read, 0x0065A3B4, 123, regions, s, stack=[0xA000 + k], **extra))
    for k, value in enumerate([0, 1, 0xFFFFFFFF, 0x12345678]):
        vectors.append(run(read, 0x0065A4D0, 10, [(0x9C7E58, dword(0xEEEEEEEE))], stack=[value]))
    vectors.append(run(read, 0x0065A4DC, 11, [(0x9C7E58, dword(0))]))
    vectors.append(run(read, 0x0065A4DC, 11, [(0x9C7E58, dword(0x12345678))]))
    write("0065A3B4_collider_prop.json", vectors)


# The tuning-global initializers.

def tuning_vectors(read):
    """0x0065A500, 0x0065A520, 0x0065A52C, 0x0065A538 and 0x0065B218."""
    vectors = []
    for seed in (0xEE, 0x00):
        for entry, size, address, length in ((0x0065A500, 31, 0xA8F848, 12), (0x0065A538, 31, 0xA8F858, 12), (0x0065B218, 31, 0xA8F86C, 12),
                                             (0x0065A520, 11, 0xA8F864, 4), (0x0065A52C, 11, 0xA8F864, 4)):
            vectors.append(run(read, entry, size, [(address, fill(length, seed))]))
    write("0065A500_flock_tuning_globals.json", vectors)


# The destructors of the flock.

def flock_destroy_vectors(read):
    """0x0065A558 and 0x0065A57C."""
    vectors = []
    stubs = [Stub(0x82E960, args=1), Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for particles in (0, PART):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            regions = [(OBJ, blob(0x100, {0xA0: particles}))]
            vectors.append(run(read, 0x0065A558, 33, regions, stubs, ecx=OBJ, stack=[flags]))
    for particles in (0, PART, 1):
        vectors.append(run(read, 0x0065A57C, 114, [(OBJ, blob(0x100, {0xA0: particles}))], stubs, ecx=OBJ))
    write("0065A558_ambient_flock_destroy.json", vectors)


# The update.

def particle(pos=(0.0, 0.0, 0.0), target=(1.0, 1.0, 1.0), vel=(0.0, 0.0, 0.0), yaw=0, phase=0.0, shown=0, aim=0, kind=0, timer=0, mode=0, retarget=0):
    """One 0x44-byte particle record."""
    cells = {}
    for k in range(3):
        cells[0 + 4 * k] = fb(pos[k])
        cells[0xC + 4 * k] = fb(target[k])
        cells[0x18 + 4 * k] = fb(vel[k])
    cells.update({0x24: yaw, 0x28: fb(phase), 0x2C: ("h", shown), 0x2E: ("h", aim), 0x30: ("h", kind), 0x32: ("h", timer), 0x34: retarget, 0x38: mode})
    return blob(0x44, cells, 0x5A)


def flock_object(particles, count, frame, bounds=(10.0, 10.0, 10.0), pos=(0.0, 0.0, 0.0), yaw=0, state=3, state_timer=0, array=PART, vtable=None):
    """The ambient flock object."""
    cells = {0xA0: array, 0x94: count, 0x98: frame, 0x60: yaw, 0x90: ("h", state), 0x92: ("h", state_timer)}
    for k in range(3):
        cells[0x38 + 4 * k] = fb(pos[k])
        cells[0x68 + 4 * k] = fb(bounds[k])
    if vtable is not None:
        cells[0] = vtable
    return blob(0x100, cells)


def update_vector(read, particles, count, frame, entity=None, avoid=0x1234, variant=0, constants=None, rands=None, **object_cells):
    """One update vector: the particles, the entity the particles avoid (a position, or none) and the replayed random values."""
    extra = {}
    body = b"".join(particles) + bytes(0x20)
    regions = [(OBJ, flock_object(particles, count, frame, **object_cells)), (PART, body), (G_AVOID, dword(avoid)), (G_VARIANT, dword(variant)),
               consts(read, constants), image(read, ANGLES, 0x10)]
    if entity is not None:
        regions.append((ENT, blob(0x100, {0x38: fb(entity[0]), 0x3C: fb(entity[1]), 0x40: fb(entity[2])})))
    stubs = [returns(extra, 0x7B4D18, [ENT if entity is not None else 0], args=1), returns(extra, 0x8587A5, rands or RANDS)]
    return check_rands(run(read, 0x0065A5F0, 1592, regions, stubs, ecx=OBJ, **extra))


def update_vectors(read):
    """0x0065A5F0: every branch of the step, the avoidance, the wander and the three angle updates."""
    vectors = []
    calm = dict(vel=(0.01, 0.0, 0.01))
    V = lambda *a, **k: vectors.append(update_vector(read, *a, **k))  # noqa: E731

    # The guards and the frame counter.
    regions = [(OBJ, blob(0x100, {0xA0: 0, 0x94: 3, 0x98: 5}))]
    vectors.append(run(read, 0x0065A5F0, 1592, regions, [], ecx=OBJ))
    V([], 0, 7)
    V([], 0, 0xFFFFFFFF)

    # The timer.
    for timer in (6, 2, 1, 0, 0xFFFF, 0x8000, 0x7FFF):
        V([particle(timer=timer, **calm)], 1, 1)

    # The bounds, per axis and together, with their velocities.
    for pos, vel in [((9.5, 0.0, 0.0), (1.0, 0.1, 0.1)), ((-9.5, 0.0, 0.0), (-1.0, 0.1, 0.1)), ((0.0, 9.9, 0.0), (0.1, 0.5, 0.1)), ((0.0, -10.0, 0.0), (0.1, -0.5, 0.1)),
                     ((0.0, 0.0, 9.5), (0.1, 0.1, 1.0)), ((0.0, 0.0, -9.5), (0.1, 0.1, -1.0)), ((11.0, -11.0, 12.0), (0.5, -0.5, 0.5)), ((10.0, 10.0, 10.0), (0.0, 0.0, 0.0)),
                     ((1.0, 2.0, 3.0), (0.2, 0.1, 0.3))]:
        V([particle(pos=pos, vel=vel, timer=5)], 1, 3)
    V([particle(pos=(0.0, 0.0, 0.0), vel=(0.1, 0.1, 0.1), timer=5)], 1, 3, bounds=(float("nan"), 10.0, 10.0))
    V([particle(pos=(0.0, 0.0, 0.0), vel=(0.1, 0.1, 0.1), timer=5)], 1, 3, bounds=(0.0, 0.0, 0.0))
    V([particle(pos=(5.0, 5.0, 5.0), vel=(float("nan"), 0.1, 0.1), timer=5)], 1, 3)

    # The gate (frame plus remaining a multiple of eight, timer run out) with and without the avoided entity.
    near = (3.0, 4.0, 5.0)
    for entity in (None, (100.0, 100.0, 100.0), near, (0.5, 0.5, 0.5), (5.0, -5.0, 2.0), (float("nan"), 0.0, 0.0)):
        for k, avoid in enumerate((0x1234, 0xFFFF)):
            V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.5, 0.5), timer=1)], 1, 0, entity=entity, avoid=avoid, pos=(0.0, 0.0, 0.0))
    # The gate closed by the frame or by the timer.
    for frame in (1, 4, 7, 8, 0xFFFFFFF8):
        V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.5, 0.5), timer=1)], 1, frame, entity=near)
    V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.5, 0.5), timer=9)], 1, 0, entity=near)

    # The speed test (slow and fast), the wander test and the jitter roll.
    for vel in ((0.0, 0.0, 0.0), (0.01, 0.0, 0.01), (0.5, 0.5, 0.5), (-2.0, 3.0, -4.0), (0.0001, 0.0001, 0.0001)):
        for target in ((1.0, 1.0, 1.0), (50.0, 50.0, 50.0), (0.0, 0.0, 0.0)):
            V([particle(pos=(1.0, 1.0, 1.0), vel=vel, target=target, timer=1)], 1, 0, entity=None)
    for chance in (0.0, 0.25, 0.5, 6.0, float("nan")):
        for rands in (RANDS, RANDS[::-1]):
            V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.5, 0.5), timer=1)], 1, 0, constants={0x9383C4: fb(chance)}, rands=rands)
    for chance in (0.0, 6.0):
        V([particle(pos=(1.0, 1.0, 1.0), vel=(0.0, 0.0, 0.0), timer=1)], 1, 0, constants={0x9383C4: fb(chance)})
        V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.5, 0.5), timer=1)], 1, 0, entity=near, constants={0x9383C4: fb(chance)})

    # The wander mode.
    for mode in (0, 1, 2, 0xFFFFFFFF):
        for target in ((1.0, 1.0, 1.0), (200.0, 0.0, 0.0), (0.0, 120.0, 0.0), (90.0, 90.0, 0.0)):
            for frame in (0, 8, 1, 3):
                V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.5, 0.5), target=target, mode=mode, timer=1)], 1, frame)
    V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.5, 0.5), target=(float("nan"), 0.0, 0.0), mode=1, timer=1)], 1, 0)

    # The heading, the yaw and the phase: every residue of the step count, speeds either side of the heading threshold, every variant and kind.
    for frame in (0, 1, 2, 3, 4):
        for vel in ((0.0, 0.0, 0.0), (0.5, 0.0, 0.5), (0.5, 0.0, -0.5), (-0.5, 0.0, -0.5), (0.3, 0.1, -0.0), (0.2, 0.0, float("nan"))):
            V([particle(pos=(1.0, 1.0, 1.0), vel=vel, target=(3.0, 1.0, 5.0), shown=0x1000, aim=0x2000, yaw=0x300, timer=5)], 1, frame, yaw=0x1111)
    for threshold in (0.0, 0.2, 1.0):
        V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.0, 0.5), target=(3.0, 1.0, 5.0), shown=0x7000, aim=0x9000, yaw=-5, timer=5)], 1, 0, constants={0x9383E8: fb(threshold)})
    for shown, aim, yaw in ((0, 0, 0), (0x7FFF, 0x8000, 0xFFFFFF00), (0x8000, 0x7FFF, 0x7FFF0000), (0xFFFF, 1, 0x80000000), (0x1234, 0x4321, 5)):
        V([particle(pos=(1.0, 1.0, 1.0), vel=(0.5, 0.0, 0.5), target=(3.0, 1.0, 5.0), shown=shown, aim=aim, yaw=yaw, timer=5)], 1, 0, yaw=0x2222)
    for variant in range(5):
        for kind in (0, 1, 2, 3, 0xFFFF, 0x8000, 5):
            V([particle(pos=(1.0, 1.0, 1.0), vel=(0.1, 0.1, 0.1), target=(3.0, 1.0, 5.0), phase=1.5, kind=kind, timer=5)], 1, 1, variant=variant)
    for phase in (0.0, 25.0, 29.5, 31.0, 100.0, -3.0, float("nan")):
        V([particle(pos=(1.0, 1.0, 1.0), vel=(0.1, 0.1, 0.1), target=(3.0, 1.0, 5.0), phase=phase, kind=1, timer=5)], 1, 1, variant=2)

    # Several particles: the remaining count, the frame and the retarget flag.
    group = [particle(pos=(1.0 * k, 1.0, 1.0), vel=(0.5, 0.5, 0.5), timer=1 + k, retarget=k) for k in range(3)]
    for frame in (0, 1, 6, 0xFFFFFFFE):
        V(group, 3, frame, entity=near)
    group = [particle(pos=(2.0 * k, 1.0, 1.0), vel=(0.0, 0.0, 0.0), timer=1, kind=k, mode=1, target=(40.0 * k, 0.0, 0.0)) for k in range(2)]
    for frame in (0, 5):
        V(group, 2, frame)
    write("0065A5F0_ambient_flock_update.json", vectors)


# The draw, the state step and the particle initialization.

def draw_stubs(extra, view, triggers, areas, textures=0x40900000, models=0x40910000, motions=0x40920000):
    """Every callee of the draw and of the state step."""
    return [returns(extra, SLOT_IN_VIEW, [view], regs=("ecx",), args=2, pop=8), returns(extra, 0x671040, triggers),
            Stub(0x82D7B0), Stub(0x82DA80), Stub(0x8316B4, regs=("ecx", "edx")), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x7A94A0, args=1), Stub(0x7A94B0), returns(extra, 0x807AC0, areas),
            returns(extra, 0x5B8624, [textures, textures + 1, textures + 2], regs=("ecx",), args=1, pop=4),
            returns(extra, 0x5B8610, [models, models + 1, models + 2], regs=("ecx",), args=1, pop=4),
            returns(extra, 0x5B8638, [motions, motions + 1, motions + 2], regs=("ecx",), args=1, pop=4),
            Stub(0x829CC8, regs=("ecx",)), Stub(0x831758, regs=("ecx",)), Stub(0x82FA9C), Stub(0x82FAAC), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4)]


def draw_vector(read, particles, count, suppress=0, view=1, variant=3, state=3, state_timer=0, triggers=(0,), areas=(0x1C,), camera=None, **object_cells):
    """One draw vector."""
    extra = {}
    cam = CAM if camera is not None else 0
    regions = [(OBJ, flock_object(particles, count, 0, state=state, state_timer=state_timer, vtable=VT, **object_cells)), (PART, b"".join(particles) + bytes(0x20)),
               (VT, blob(0x40, {0x24: SLOT_IN_VIEW})), (G_SUPPRESS, dword(suppress)), (G_CAMERA, dword(cam)), (G_VARIANT, dword(variant)), (G_ARCHIVE, dword(ARCH)),
               consts(read)]
    if camera is not None:
        regions.append((CAM, blob(0x200, {0x178: fb(camera[0]), 0x17C: fb(camera[1]), 0x180: fb(camera[2])})))
    return run(read, 0x0065AC28, 912, regions, draw_stubs(extra, view, list(triggers), list(areas)), ecx=OBJ, **extra)


def draw_vectors(read):
    """0x0065AC28: the early exits, the camera retarget and every model path."""
    vectors = []
    one = [particle(pos=(1.0, 2.0, 3.0), target=(4.0, 5.0, 6.0), yaw=0x1234, shown=0x0100, kind=0, retarget=1, phase=1.5)]
    # The early exits.
    for suppress in (1, 0, 2, 0xFFFFFFFF):
        vectors.append(draw_vector(read, one, 1, suppress=suppress))
    vectors.append(draw_vector(read, one, 1, view=0))
    vectors.append(draw_vector(read, one, 1, array=0))
    vectors.append(draw_vector(read, one, 1, variant=0, triggers=(1,), state=0))
    vectors.append(draw_vector(read, one, 1, variant=0, triggers=(0,), state=0))
    vectors.append(draw_vector(read, one, 0))
    # Both model paths, every kind, with and without the camera.
    for area in (0x1C, 0x18, 0, 0xFFFFFFFF):
        for kind in (0, 1, 2, 3, 0xFFFF):
            for camera in (None, (10.0, 20.0, 30.0)):
                p = [particle(pos=(1.0, 2.0, 3.0), target=(4.0, 5.0, 6.0), yaw=0x5000, shown=0x0100, kind=kind, retarget=1, phase=1.5)]
                vectors.append(draw_vector(read, p, 1, areas=(area,), camera=camera))
    # The turn word.
    for yaw, shown in ((0, 0), (0x4000, 0), (0x3FFF, 0), (0x8000, 0x10), (0xFFFFFFFF, 0xFFFF), (0x7FFF, 0x8000), (0x4001, 0), (0x10000, 0), (5, 0x4000)):
        p = [particle(pos=(1.0, 2.0, 3.0), yaw=yaw, shown=shown, kind=1, retarget=1)]
        vectors.append(draw_vector(read, p, 1, camera=(1.0, 1.0, 1.0)))
    # The retarget: the flag, and the camera point nearer or farther than the old target.
    for flag in (0, 1, 7):
        for target in ((4.0, 5.0, 6.0), (1.0, 2.0, 3.0), (10.0, 20.0, 30.0), (100.0, 100.0, 100.0), (float("nan"), 0.0, 0.0)):
            p = [particle(pos=(1.0, 2.0, 3.0), target=target, yaw=0x100, shown=0x10, kind=0, retarget=flag)]
            vectors.append(draw_vector(read, p, 1, camera=(10.0, 20.0, 30.0)))
    # Several particles and the rotation of the flock.
    group = [particle(pos=(1.0 * k, 2.0, 3.0), target=(4.0, 5.0 * k, 6.0), yaw=0x400 * k, shown=0x10 * k, kind=k, retarget=k % 2) for k in range(3)]
    vectors.append(draw_vector(read, group, 3, camera=(2.0, 1.0, 0.5), areas=(0x1C, 0x18, 0x1C), pos=(7.0, 8.0, 9.0), yaw=0x2345))
    vectors.append(draw_vector(read, group, 3, camera=None, areas=(0, 0x1C, 0), pos=(7.0, 8.0, 9.0), yaw=0xFFFF0000))
    write("0065AC28_ambient_flock_draw.json", vectors)


def state_vectors(read):
    """0x0065AFB8: the variant guard and every state with the trigger set and clear."""
    vectors = []
    for variant in (1, 0xFFFFFFFF):
        extra = {}
        vectors.append(run(read, 0x0065AFB8, 173, [(OBJ, blob(0x100, {0x90: ("h", 2), 0x92: ("h", 5)})), (G_VARIANT, dword(variant))], [returns(extra, 0x671040, [0])], ecx=OBJ, **extra))
    for state in (0, 1, 2, 3, 4, 0xFFFF, 0x8000):
        for timer in ((40, 2, 1, 0, 0xFFFF, 0x8000) if state == 2 else (7,)):
            for trigger in (0, 1):
                extra = {}
                regions = [(OBJ, blob(0x100, {0x90: ("h", state), 0x92: ("h", timer)})), (G_VARIANT, dword(0))]
                vectors.append(run(read, 0x0065AFB8, 173, regions, [returns(extra, 0x671040, [trigger])], ecx=OBJ, **extra))
    write("0065AFB8_ambient_flock_state.json", vectors)


def data_record(counts, bounds=(10.0, 20.0, 30.0), position=(1.0, 2.0, 3.0)):
    """The spawn data record: position, rotation, bounds and the three counts."""
    cells = {0xC: fb(position[0]), 0x10: fb(position[1]), 0x14: fb(position[2]), 0x18: 0x11, 0x1C: 0x22, 0x20: 0x33, 0x24: fb(bounds[0]), 0x28: fb(bounds[1]), 0x2C: fb(bounds[2]),
             0x30: counts[0], 0x34: counts[1], 0x38: counts[2]}
    return blob(0x40, cells)


def create_vectors(read):
    """0x0065B068, 0x0065B0E4 and 0x0065B468."""
    vectors = []

    def stubs(extra, allocation, block, triggers=(0,), rands=None):
        s = [Stub(0x7BA278, regs=("ecx",), args=1, pop=4), returns(extra, 0x671040, triggers), returns(extra, 0x82E940, [block], args=1), returns(extra, 0x8587A5, rands or RANDS)]
        if allocation is not None:
            s.append(returns(extra, 0x5CABA4, [allocation], args=1))
        return s

    def regions(counts, variant=0, bounds=(10.0, 20.0, 30.0)):
        return [(OBJ, blob(0xB0)), (AUX, data_record(counts, bounds)), (PART, blob(0x100)), (G_PARENT, dword(0x40280000)), (G_VARIANT, dword(variant)), (0x9C7FA8, dword(0x40290000)),
                consts(read)]

    counts = [(1, 1, 1), (3, 0, 0), (0, 0, 0), (1, 2, 0), (0, 1, 2), (2, 1, 0), (0, 0, 3), (-1, 0, 0), (1, 0, 0), (0xFFFFFFFF, 2, 0), (0, 0, 2), (0x7FFFFFFF, 0x7FFFFFFF, 2)]
    for k, c in enumerate(counts):
        extra = {}
        vectors.append(run(read, 0x0065B0E4, 275, regions(c, variant=k % 2), stubs(extra, None, PART, triggers=(k % 2,)), ecx=OBJ, stack=[0x40280000 + k, AUX], **extra))
    for bounds in ((10.0, 20.0, 30.0), (30.0, 20.0, 10.0), (5.0, 5.0, 5.0), (float("nan"), 1.0, 1.0), (1.0, float("nan"), 1.0), (-3.0, -2.0, -1.0)):
        extra = {}
        r = regions((1, 1, 0), bounds=bounds)
        vectors.append(run(read, 0x0065B0E4, 275, r, stubs(extra, None, PART), ecx=OBJ, stack=[0x40280000, AUX], **extra))
    extra = {}
    vectors.append(run(read, 0x0065B0E4, 275, regions((1, 1, 1)), stubs(extra, None, 0), ecx=OBJ, stack=[0x40280000, AUX], **extra))
    for k, allocation in enumerate([OBJ, 0, OBJ]):
        extra = {}
        vectors.append(run(read, 0x0065B068, 127, regions((1, 1, 0)), stubs(extra, allocation, PART), stack=[AUX], **extra))
    # The particle initialization on its own: the state, the allocation and the kinds.
    for variant, trigger in ((0, 1), (0, 0), (1, 1), (0xFFFFFFFF, 0)):
        for n in (1, 2, 3):
            extra = {}
            r = [(OBJ, blob(0x100, {0x94: n})), (AUX, blob(0x20, {0: fb(10.0), 4: fb(-4.0), 8: fb(0.0)})), (PART, blob(0x100)), (G_VARIANT, dword(variant)), consts(read)]
            vectors.append(run(read, 0x0065B468, 502, r, stubs(extra, None, PART, triggers=(trigger,)), ecx=OBJ, stack=[AUX, 1, 1], **extra))
    for n in (0, 0xFFFFFFFF, 0x80000000):
        extra = {}
        r = [(OBJ, blob(0x100, {0x94: n})), (AUX, blob(0x20)), (PART, blob(0x100)), (G_VARIANT, dword(0)), consts(read)]
        vectors.append(run(read, 0x0065B468, 502, r, stubs(extra, None, PART), ecx=OBJ, stack=[AUX, 1, 1], **extra))
    for first, second in ((0, 0), (2, 0), (0, 2), (1, 0xFFFFFFFF), (0x7FFFFFFF, 0x7FFFFFFF), (0xFFFFFFFF, 1)):
        extra = {}
        r = [(OBJ, blob(0x100, {0x94: 3})), (AUX, blob(0x20, {0: fb(2.0), 4: fb(3.0), 8: fb(4.0)})), (PART, blob(0x100)), (G_VARIANT, dword(2)), consts(read)]
        vectors.append(run(read, 0x0065B468, 502, r, stubs(extra, None, PART), ecx=OBJ, stack=[AUX, first, second], **extra))
    for constants in ({0x938300: fb(1000.0)}, {0x938310: fb(0.25), 0x938308: fb(3.0), 0x93830C: fb(100.0)}, {0x938300: fb(-5.0)}):
        extra = {}
        r = [(OBJ, blob(0x100, {0x94: 2})), (AUX, blob(0x20, {0: fb(2.0), 4: fb(3.0), 8: fb(4.0)})), (PART, blob(0x100)), (G_VARIANT, dword(2)), consts(read, constants)]
        vectors.append(run(read, 0x0065B468, 502, r, stubs(extra, None, PART), ecx=OBJ, stack=[AUX, 1, 0], **extra))
    write("0065B068_ambient_flock_create.json", vectors)


def archive_vectors(read):
    """0x0065B1F8 and 0x0065B238."""
    vectors = []
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(run(read, 0x0065B1F8, 30, [(G_ARCHIVE, dword(archive))], [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    for area in (0x18, 0x1B, 0x22, 0x1C, 0x1D, 0, 0x17, 0x19, 0x1E, 0xFFFFFFFF, 0x23):
        for created in (ARCH, 0):
            extra = {}
            stubs = [returns(extra, 0x807AC0, [area]), returns(extra, 0x8581C5, [created], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)]
            vectors.append(run(read, 0x0065B238, 560, [(G_ARCHIVE, dword(0xEEEEEEEE)), (G_VARIANT, dword(0xEEEEEEEE))], stubs, **extra))
    write("0065B1F8_ambient_flock_archive.json", vectors)


def map_destroy_vectors(read):
    """0x0065B660, 0x0065B684, 0x0065B6A8, 0x0065B710 and 0x0065B760."""
    vectors = []
    stubs = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x6131F4, regs=("ecx",)), Stub(0x5C2F74, args=1), Stub(0x65B784, regs=("ecx",))]
    for entry, size in ((0x0065B660, 33), (0x0065B684, 33), (0x0065B760, 33)):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, entry, size, [(OBJ, blob(0x100))], stubs, ecx=OBJ, stack=[flags]))
    for entry, size in ((0x0065B6A8, 102), (0x0065B710, 77)):
        vectors.append(run(read, entry, size, [(OBJ, blob(0x100))], stubs, ecx=OBJ))
    write("0065B660_collider_map_object_destroy.json", vectors)


def generate(read):
    """Write every fixture of this module."""
    load_object_vectors(read)
    prop_vectors(read)
    tuning_vectors(read)
    flock_destroy_vectors(read)
    update_vectors(read)
    draw_vectors(read)
    state_vectors(read)
    create_vectors(read)
    archive_vectors(read)
    map_destroy_vectors(read)
