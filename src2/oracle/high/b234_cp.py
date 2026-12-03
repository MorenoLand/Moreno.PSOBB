"""Batch 234, tag cp: 0x00673264..0x0067437C, the lobby aquarium (vtable 0xB361C0), tree (0xB36290) and bell (0xB36360) fade decorations with their archive loaders, the lobby swing motion
object (0xB36460), swing phase object (0xB364E0), swing base object (0xB366E0), the swing root deleting destructor (0xB36660 class) and the swing tuning initializer.

The callees outside the range are logging stubs. The matrix transform at 0x00830AA0 rewrites its point in place from the record the vector lists under "xform"; the vector add at 0x007A8C04 writes the
sum into its destination (the generator precomputes it from the two records). The effect spawn at 0x00509590 and the archive lookups answer from the lists kept in the vector ("ret<address>").
The in-range functions run for real in the fixtures, so the factories also exercise the constructors.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
ARCH = 0x40300000
ENTRIES = 0x40310000
MODEL = 0x40320000
EFFECT1 = 0x40400000
EFFECT2 = 0x40401000
TEXTURES = 0x40500000
SPAWN = 0x40600000
PARENT = 0x40700000
RECORD = 0x40800000

FLAGS = (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001)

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
    """A region body of size bytes with (offset: value) dword cells."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(fb(v)) for v in values))


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def add_floats(a, b):
    """The single-precision sum of two float bit patterns."""
    x, y = struct.unpack("<f", struct.pack("<I", a))[0], struct.unpack("<f", struct.pack("<I", b))[0]
    return fb(x + y)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00673264_lobby_aquarium_fade.json", aquarium_vectors())
    write("006736BC_lobby_tree_fade.json", tree_vectors())
    write("006739D0_lobby_bell_fade.json", bell_vectors())
    write("00673DD0_lobby_swing_motion.json", swing_motion_vectors())
    write("00673E5C_lobby_swing_phase.json", swing_phase_vectors())
    write("00674210_lobby_swing_tuning.json", tuning_vectors())
    write("006742D8_lobby_swing_base.json", swing_base_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The fade decorations.

def xform_bytes(values):
    """The three float bits a point transform writes."""
    return b"".join(dword(fb(v)) for v in values)


def decoration_stubs(effects=(0, 0), mode=1, xform=(1.0, 2.0, 3.0), slot=0x7BA33C):
    """The constructor callees shared by the three decorations (0x006132E4, the spawn record function, the matrix and effect calls, 0x00671040)."""
    return [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(slot, regs=("ecx",), args=1, pop=4), Stub(0x82D7B0), Stub(0x830CD8, regs=("ecx",)), Stub(0x82D838, regs=("ecx",)),
            Stub(0x82D8BC, regs=("ecx", "edx")),
            Stub(0x830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, xform_bytes(xform))]),
            Stub(0x509590, args=2, deref=[(0, 12)], ret=list(effects)), Stub(0x82DA80), Stub(0x508F48, regs=("ecx",)), Stub(0x671040, ret=[mode])]


def archive_regions(archive_global, textures_global, archive=ARCH, textures=TEXTURES, model=MODEL):
    """The two class globals and the archive whose first entry holds the model."""
    return [words(textures_global, textures, archive), (archive, blob(0x440, {0x42C: ENTRIES})), (ENTRIES, blob(0x20, {8: model}))]


def release_vectors(function, size, archive_global):
    """The archive release functions: with and without an archive."""
    vectors = []
    for archive in (ARCH, 0, 0xFFFFFFFF):
        vectors.append(run(function, size, [words(archive_global - 4, 0x11111111, archive), words(archive_global + 4, 0x22222222)], [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    return vectors


def load_vectors(function, size, archive_global, table):
    """The archive loader functions: allocation succeeding and failing."""
    vectors = []
    for alloc, textures in ((ARCH, TEXTURES), (0, 0x12345678), (ARCH, 0)):
        stubs = [Stub(0x8581C5, args=1, ret=[alloc]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x671000, ret=[textures])]
        vectors.append(run(function, size, [words(archive_global - 4, 0x11111111, 0x22222222), words(archive_global + 4, 0x33333333)], stubs))
    return vectors


def delete_vectors(delete, destroy, destructor_size, deleting_size, base_stub, flags=FLAGS):
    """The deleting destructor with every flag word and the plain destructor."""
    vectors = []
    stubs = lambda: [Stub(base_stub, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for value in flags:
        vectors.append(run(delete, deleting_size, [(OBJ, blob(0x40, {0: 0x11111111}))], stubs(), ecx=OBJ, stack=[value]))
    vectors.append(run(destroy, destructor_size, [(OBJ, blob(0x40, {0: 0x11111111}))], stubs(), ecx=OBJ))
    return vectors


def create_vectors(factory, size, globals_, extra_regions, stubs_for, extra=None):
    """A factory: allocation succeeding with each lobby mode, and failing."""
    vectors = []
    for alloc, mode, spawn in ((OBJ, 1, SPAWN), (OBJ, 0, 0), (0, 1, SPAWN), (OBJ, 5, 0xFFFFFFFF)):
        stubs = [Stub(0x5CABA4, args=1, ret=[alloc])] + stubs_for(mode)
        regions = [(OBJ, blob(0x1C8)), words(0xACA350, PARENT)] + globals_ + extra_regions
        vectors.append(run(factory, size, regions, stubs, stack=[spawn], **(extra or {})))
    return vectors


def fade_cells(state, alpha, extra=None):
    """The object cells every decoration scenario sets."""
    base = {0xC8: state, 0xCC: alpha, 0x24: TEXTURES, 0x34: MODEL, 0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0x60: 0x1234, 0xB0: 0.0}
    base.update(extra or {})
    return base


FADE_CONSTANTS = [(1.0, 0.1, 0.0, -0.1), (0.5, 0.25, -0.25, -0.5), (0.75, 0.5, 0.0, -0.25)]
EFFECT_PAIRS = [(EFFECT1, EFFECT2), (EFFECT1, 0), (0, EFFECT2), (0, 0)]


def fade_vectors(function, size, constants_address, event_stubs, object_size, effects=False):
    """The shared fade state machine scenarios of one Update function (event_stubs(first, second) builds the lobby event stubs)."""
    vectors = []
    counter = [0]

    def one(constants, state, alpha, first, second):
        extra = {}
        if effects:
            extra = dict(zip((0xD4, 0xD8), EFFECT_PAIRS[counter[0] % 4]))
            counter[0] += 1
        regions = [(OBJ, blob(object_size, fade_cells(state, alpha, extra))), constants]
        vectors.append(run(function, size, regions, event_stubs(first, second), ecx=OBJ))

    for limit_in, step_in, limit_out, step_out in FADE_CONSTANTS:
        constants = words(constants_address, limit_in, step_in, limit_out, step_out)
        for alpha in (0.0, 0.5, limit_in - step_in, limit_in - step_in / 2, limit_in, 0.95, NAN):
            one(constants, 2, alpha, 0, 0)
        for alpha in (0.5, -step_out, -step_out / 2, -0.05, 0.0, NAN, 1.0):
            one(constants, 1, alpha, 0, 0)
    constants = words(constants_address, *FADE_CONSTANTS[0])
    for state in (0, 3, 4, 7, 0xFFFFFFFF):
        for trigger in (0, 1, 2, 0x10):
            one(constants, state, 0.3, trigger, trigger)
    return vectors


# Aquarium ------------------------------------------------------------------------------------------------------------

def aquarium_event_stubs(first, second):
    """0x004F7C84, 0x00671024 (bit 2) and 0x00671008 (bit 1) for the aquarium Update."""
    return [Stub(0x4F7C84, ret=[3]), Stub(0x671024, ret=[first]), Stub(0x671008, ret=[second]), Stub(0x508F48, regs=("ecx",)), Stub(0x509580, regs=("ecx",))]


def aquarium_vectors():
    """0x00673264..0x00673628."""
    v = []
    v += release_vectors(0x673264, 30, 0xA8FE34)
    # The factory runs the constructor for real.
    v += create_vectors(0x673284, 124, [words(0xA8FE30, TEXTURES, ARCH)], [(ARCH, blob(0x440, {0x42C: ENTRIES})), (ENTRIES, blob(0x20, {8: MODEL})), (0x9C9814, image(0x9C9814, 4)), (0xB361D4, image(0xB361D4, 4))],
                        lambda mode: decoration_stubs((EFFECT1, EFFECT2), mode), {"xform": [fb(1.0), fb(2.0), fb(3.0)]})
    ctor_regions = lambda angle, textures=TEXTURES: [(OBJ, blob(0xDC, {0x60: angle, 0x38: 1.5, 0x3C: 2.5, 0x40: -3.5})), words(0xA8FE30, textures, ARCH), (ARCH, blob(0x440, {0x42C: ENTRIES})),
                                                      (ENTRIES, blob(0x20, {8: MODEL})), words(0x9C9814, 0x9C9810 + 0x99), (0xB361D4, image(0xB361D4, 4))]
    cases = [((EFFECT1, EFFECT2), 1, 0x1234, (1.0, 2.0, 3.0)), ((0, 0), 0, 0, (0.0, 0.0, 0.0)), ((EFFECT1, 0), 1, 0x8000, (-5.5, 6.5, 1e9)), ((0, EFFECT2), 0, 0xFFFF, (7.0, 7.0, 7.0)),
             ((EFFECT1, EFFECT2), 5, 0xABCD1234, (0.25, -0.5, 0.125))]
    for effects, mode, angle, xform in cases:
        for parent, spawn in ((PARENT, SPAWN), (0, 0xFFFFFFFF)):
            v.append(run(0x673300, 425, ctor_regions(angle), decoration_stubs(effects, mode, xform), ecx=OBJ, stack=[parent, spawn], xform=[fb(x) for x in xform]))
    v += fade_vectors(0x6734AC, 190, 0x93A88C, aquarium_event_stubs, 0xDC, effects=True)
    for state in (0, 1, 2, 3, 5, 0xFFFFFFFF):
        for first, second in ((0, 0), (EFFECT1, 0), (0, EFFECT2), (EFFECT1, EFFECT2)):
            cells = fade_cells(state, 0.5, {0xD4: first, 0xD8: second})
            v.append(run(0x67356C, 78, [(OBJ, blob(0xDC, cells))], [Stub(0x508F48, regs=("ecx",)), Stub(0x509580, regs=("ecx",))], ecx=OBJ))
    draw_stubs = lambda: [Stub(0x82DBAC), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x82FA0C, regs=("ecx",), args=3, pop=0xC),
                          Stub(0x831758, regs=("ecx",)), Stub(0x82DA80), Stub(0x82DAB0)]
    for state, alpha, textures in ((0, 0.5, TEXTURES), (1, 0.25, TEXTURES), (2, 0.75, TEXTURES), (3, 1.0, TEXTURES), (3, 0.5, 0), (2, NAN, TEXTURES), (5, 0.0, TEXTURES), (0xFFFFFFFF, -0.5, TEXTURES), (1, 0.5, 0)):
        cells = fade_cells(state, alpha)
        cells[0x24] = textures
        v.append(run(0x6735BC, 107, [(OBJ, blob(0xDC, cells))], draw_stubs(), ecx=OBJ))
    v += load_vectors(0x673628, 148, 0xA8FE34, 0x9C9804)
    return v


# Tree ----------------------------------------------------------------------------------------------------------------

def tree_event_stubs(first, second):
    """0x00671024 (bit 2) and 0x00671008 (bit 1) for the tree Update."""
    return [Stub(0x671024, ret=[first]), Stub(0x671008, ret=[second])]


def tree_vectors():
    """0x006736BC..0x0067393C."""
    v = []
    v += delete_vectors(0x6736BC, 0x6736E0, 77, 33, 0x6131F4)
    v += release_vectors(0x673730, 30, 0xA8FE44)
    tree_regions = [(ARCH, blob(0x440, {0x42C: ENTRIES})), (ENTRIES, blob(0x20, {8: MODEL})), (0x9C9830, image(0x9C9830, 4)), (0xB362A4, image(0xB362A4, 4))]
    ctor_stubs = lambda mode: [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), Stub(0x671040, ret=[mode])]
    v += create_vectors(0x673750, 126, [words(0xA8FE40, TEXTURES, ARCH)], tree_regions, ctor_stubs)
    for mode in (0, 1, 7):
        for textures, parent, spawn in ((TEXTURES, PARENT, SPAWN), (0, 0, 0xFFFFFFFF)):
            regions = [(OBJ, blob(0xD0)), words(0xA8FE40, textures, ARCH)] + tree_regions
            v.append(run(0x6737CC, 185, regions, ctor_stubs(mode), ecx=OBJ, stack=[parent, spawn]))
    v += fade_vectors(0x673888, 178, 0x93A8DC, tree_event_stubs, 0xD0)
    v += load_vectors(0x67393C, 148, 0xA8FE44, 0x9C9820)
    return v


# Bell ----------------------------------------------------------------------------------------------------------------

BELL_CONSTANTS = [0.0, 4294967296.0, 1.0, 2.0, -1.0, 1.0, 0.1, 0.0, -0.1]


def bell_stub_set(mode_results, record=RECORD):
    """The Update callees: the debug query, the lobby mode and the archive motion record."""
    return [Stub(0x4F7C84, ret=[1]), Stub(0x670FB8, ret=list(mode_results)), Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=[record])]


def bell_update(state, alpha, frame, count, modes, constants=BELL_CONSTANTS, size=259):
    """One bell Update scenario."""
    cells = fade_cells(state, alpha, {0xB0: frame})
    regions = [(OBJ, blob(0xD4, cells)), words(0x93A920, *constants), words(0xA8FE54, ARCH), (RECORD, blob(0x20, {4: count}))]
    return run(0x673B84, size, regions, bell_stub_set(modes), ecx=OBJ)


def bell_vectors():
    """0x006739D0..0x00673D3C."""
    v = []
    v += delete_vectors(0x6739D0, 0x6739F4, 77, 33, 0x6131F4)
    v += release_vectors(0x673A44, 30, 0xA8FE54)
    ctor_regions = [(0x9C9858, image(0x9C9858, 4)), (0xB36374, image(0xB36374, 4))]
    ctor_stubs = lambda mode: [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), Stub(0x670FB8, ret=[mode])]
    v += create_vectors(0x673A64, 126, [], ctor_regions, ctor_stubs)
    for mode in (0xA, 0, 9, 11, 0xFFFFFFFF):
        for parent, spawn in ((PARENT, SPAWN), (0, 0xFFFFFFFF)):
            v.append(run(0x673AE0, 163, [(OBJ, blob(0xD4))] + ctor_regions, ctor_stubs(mode), ecx=OBJ, stack=[parent, spawn]))
    # The fade state machine, triggered by the lobby mode being 10.
    for constants in ([0.0, 4294967296.0, 1.0, 2.0, -1.0, 1.0, 0.1, 0.0, -0.1], [0.0, 4294967296.0, 1.0, 2.0, -1.0, 0.5, 0.25, -0.25, -0.5]):
        step_in, limit_in = constants[6], constants[5]
        for alpha in (0.0, 0.5, limit_in - step_in, limit_in, 0.95, NAN):
            v.append(bell_update(2, alpha, 3.5, 20, [0xA], constants))
        for alpha in (0.5, -constants[8], 0.05, 0.0, NAN):
            v.append(bell_update(1, alpha, 3.5, 20, [0xA], constants))
    for state in (0, 3, 4, 0xFFFFFFFF):
        for mode in (0xA, 0, 9, 0xFFFFFFFF):
            v.append(bell_update(state, 0.3, 3.5, 20, [mode]))
    # The motion frame: kept below the motion length, wrapped above it, with the unsigned conversion for a negative count.
    for count in (20, 1, 0, 2, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 0xFFFFFFF6):
        for frame in (0.0, 3.5, 17.5, 17.0, 18.0, 21.0, 40.5, -3.0):
            v.append(bell_update(3, 1.0, frame, count, [0xA]))
    v.append(bell_update(3, 1.0, NAN, 20, [0xA]))
    v.append(bell_update(3, 1.0, 5.0, 20, [0xA], [0.0, 4294967296.0, 1.0, -2.5, 7.0, 1.0, 0.1, 0.0, -0.1]))
    v.append(bell_update(3, 1.0, 5.0, 20, [0xA], [0.0, 4294967296.0, 1.0, 1e30, -1e30, 1.0, 0.1, 0.0, -0.1]))
    draw_stubs = lambda models=(0x40900000, 0x40910000): [Stub(0x82DBAC), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                                                          Stub(0x82FA0C, regs=("ecx",), args=3, pop=0xC), Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=list(models)), Stub(0x831758, regs=("ecx",)),
                                                          Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=[RECORD]), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x82DA80), Stub(0x82DAB0)]
    for state, alpha, textures, frame in ((0, 0.5, TEXTURES, 1.0), (1, 0.25, TEXTURES, 2.5), (2, 0.75, TEXTURES, 0.0), (3, 1.0, TEXTURES, 17.25), (3, 0.5, 0, 1.0), (2, NAN, TEXTURES, NAN),
                                          (5, 0.0, TEXTURES, -1.0), (0xFFFFFFFF, -0.5, TEXTURES, 4.0), (1, 0.5, 0, 0.5)):
        cells = fade_cells(state, alpha, {0xB0: frame})
        v.append(run(0x673C88, 177, [(OBJ, blob(0xD4, cells)), words(0xA8FE50, textures, ARCH)], draw_stubs(), ecx=OBJ))
    v += load_vectors(0x673D3C, 148, 0xA8FE54, 0x9C9848)
    return v


# ----------------------------------------------------------------------------------------------------------------------
# The swing objects.

def swing_cells(**cells):
    """The cells of a swing object scenario."""
    base = {0x38: 1.5, 0x3C: 2.5, 0x40: -3.5, 0x60: 0x1234, 0xD0: 0x9, 0xD8: 5, 0xE4: 0.5, 0xE8: -0.25, 0xEC: 0.125, 0xF0: 0x20, 0xF4: 0x40800000, 0xF8: 0, 0xFC: 1, 0xA8: 3}
    base.update({int(k, 16) if isinstance(k, str) else k: v for k, v in cells.items()})
    return base


def swing_motion_vectors():
    """0x00673DD0..0x00674268 and the two thunks."""
    v = []
    destroy_stubs = lambda: [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x67437C, regs=("ecx",)), Stub(0x67439C, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in FLAGS:
        v.append(run(0x673DD0, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy_stubs(), ecx=OBJ, stack=[flags]))
    v.append(run(0x673DF4, 102, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy_stubs(), ecx=OBJ))
    for state, ret in ((0, 0), (3, 0x12345678), (0xFFFFFFFF, 0), (0x40, 1)):
        v.append(run(0x673EE8, 14, [(OBJ, blob(0x100))], [Stub(0x674AB4, regs=("ecx",), args=2, pop=8, ret=[ret])], ecx=OBJ, stack=[state]))
    tick_stubs = lambda expired: [Stub(0x674B1C, regs=("ecx",)), Stub(0x674474, regs=("ecx",)), Stub(0x674E6C, regs=("ecx",)), Stub(0x674D24, regs=("ecx",)), Stub(0x674460, regs=("ecx",), ret=[expired]),
                                  Stub(0x6744A4, regs=("ecx",)), Stub(0x67437C, regs=("ecx",)), Stub(0x674AA0, regs=("ecx",), args=1, pop=4), Stub(0x6744BC, regs=("ecx",))]
    for expired in (0, 1, 8, 0x100):
        v.append(run(0x673EF8, 76, [(OBJ, blob(0x100))], tick_stubs(expired), ecx=OBJ))
    # The step: the counter below zero restarts through the direction words, otherwise the drift is added and the angle turned.
    def step(counter, cells=None, drift=(0.5, -0.25, 0.125), position=(1.5, 2.5, -3.5)):
        cells = swing_cells(**{**(cells or {}), "0xD8": counter, "0xE4": drift[0], "0xE8": drift[1], "0xEC": drift[2], "0x38": position[0], "0x3C": position[1], "0x40": position[2]})
        stored = [struct.unpack("<I", struct.pack("<f", p))[0] for p in position]
        offsets = [struct.unpack("<I", struct.pack("<f", d))[0] for d in drift]
        total = b"".join(dword(add_floats(o, s)) for o, s in zip(offsets, stored))
        stubs = [Stub(0x7A8C04, args=2, deref=[(0, 12), (1, 12)], fills=[(0, total)]), Stub(0x674F18, regs=("ecx",)), Stub(0x674FD0, regs=("ecx",)), Stub(0x674AA0, regs=("ecx",), args=1, pop=4)]
        return run(0x673F44, 115, [(OBJ, blob(0x100, cells))], stubs, ecx=OBJ)
    for counter in (5, 1, 0, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 0x80000001):
        v.append(step(counter))
    for step_value in (0x20, 0xFFFFFF7D, 0x83, 0xFFFF, 0x10000, 0):
        for angle in (0, 0x100, 0x7FF0, 0xFFF0, 0xFFFF, 0x12345678):
            v.append(step(3, {"0xF0": step_value, "0x60": angle}))
    for drift, position in (((0.0, 0.0, 0.0), (0.0, 0.0, 0.0)), ((1e10, -1e10, 1e38), (1e10, 1e10, 1e38)), ((-0.0, 0.1, 100.5), (0.0, 0.2, -100.5))):
        v.append(step(2, None, drift, position))
    for next_direction in (0, 1, 2, 0x80000000):
        for direction in (0, 1):
            v.append(step(0, {"0xFC": next_direction, "0xF8": direction, "0x60": 0x1111}))
    restart_stubs = lambda: [Stub(0x61CDB0, regs=("ecx",))]
    for direction in (0, 1, 2, 0xFFFFFFFF):
        v.append(run(0x674268, 94, [(OBJ, blob(0x100, swing_cells(**{"0xF8": direction})))], restart_stubs(), ecx=OBJ))
    for address, callee, size in ((0x6742C8, 0x6755A4, 6), (0x6742D0, 0x6755AC, 6)):
        for ret in (0, 0xDEADBEEF):
            v.append(run(address, size, [(OBJ, blob(0x40))], [Stub(callee, regs=("ecx",), ret=[ret])], ecx=OBJ))
    # The factory runs the swing base constructor stub, the collider setup and the mask loop.
    factory_stubs = lambda alloc: [Stub(0x5CABA4, args=1, ret=[alloc]), Stub(0x675008, regs=("ecx",), args=2, pop=8), Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B4F54, regs=("ecx",)),
                                   Stub(0x7B52C4, regs=("ecx",), args=2, pop=8)]
    for count in (0, 1, 2, 3, 6, 0xFFFFFFFF, 0x80000000, 9):
        v.append(run(0x673FB8, 237, [(OBJ, blob(0x1C8, {0xA8: count})), words(0xACA350, PARENT), (0x9C9918, image(0x9C9918, 4))], factory_stubs(OBJ), stack=[SPAWN]))
    v.append(run(0x673FB8, 237, [(OBJ, blob(0x1C8, {0xA8: 4})), words(0xACA350, PARENT), (0x9C9918, image(0x9C9918, 4))], factory_stubs(0), stack=[SPAWN]))
    return v


def swing_phase_vectors():
    """0x00673E5C..0x00674260."""
    v = []
    destroy_stubs = lambda: [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x674410, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in FLAGS:
        v.append(run(0x673E5C, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy_stubs(), ecx=OBJ, stack=[flags]))
    v.append(run(0x673E80, 102, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy_stubs(), ecx=OBJ))
    tick_stubs = lambda expired: [Stub(0x6744D4, regs=("ecx",)), Stub(0x674474, regs=("ecx",)), Stub(0x674460, regs=("ecx",), ret=[expired]), Stub(0x6744A4, regs=("ecx",)),
                                  Stub(0x6744BC, regs=("ecx",)), Stub(0x675248, regs=("ecx",), args=1, pop=4)]
    for expired in (0, 1, 8, 0x100):
        v.append(run(0x6740A8, 55, [(OBJ, blob(0x100))], tick_stubs(expired), ecx=OBJ))
    for address, size in ((0x6740E0, 28), (0x6740FC, 28)):
        for counter in (5, 1, 0, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 0x80000001):
            v.append(run(address, size, [(OBJ, blob(0x100, {0xD8: counter}))], [Stub(0x675248, regs=("ecx",), args=1, pop=4)], ecx=OBJ))
    ctor_stubs = lambda: [Stub(0x6752C0, regs=("ecx",), args=2, pop=8), Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B4F54, regs=("ecx",)), Stub(0x675278, regs=("ecx",))]
    regions = lambda: [(OBJ, blob(0xE8)), (0x9C991C, image(0x9C991C, 4))]
    for parent, spawn in ((PARENT, SPAWN), (0, 0xFFFFFFFF)):
        v.append(run(0x674194, 124, regions(), ctor_stubs(), ecx=OBJ, stack=[parent, spawn]))
    for alloc, spawn in ((OBJ, SPAWN), (OBJ, 0), (0, SPAWN)):
        v.append(run(0x674118, 124, regions() + [words(0xACA350, PARENT)], [Stub(0x5CABA4, args=1, ret=[alloc])] + ctor_stubs(), stack=[spawn]))
    for seed in (0xEE, 0x00):
        v.append(run(0x674230, 22, [(OBJ, blob(0x100, {}, seed))], [Stub(0x61CDB0, regs=("ecx",))], ecx=OBJ))
        v.append(run(0x674248, 22, [(OBJ, blob(0x100, {}, seed))], [Stub(0x675544, regs=("ecx",))], ecx=OBJ))
    for ret in (0, 0xCAFEBABE):
        v.append(run(0x674260, 6, [(OBJ, blob(0x40))], [Stub(0x675594, regs=("ecx",), ret=[ret])], ecx=OBJ))
    return v


def tuning_vectors():
    """0x00674210."""
    v = []
    for seed in (0xEE, 0x00):
        v.append(run(0x674210, 31, [(0xA8FE5C, bytes([seed]) * 0x1C)]))
    return v


def swing_base_vectors():
    """0x006742D8..0x00674320."""
    v = []
    for flags in FLAGS:
        v.append(run(0x6742D8, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], [Stub(0x67439C, regs=("ecx",)), Stub(0x5C2F74, args=1)], ecx=OBJ, stack=[flags]))
    base_stubs = lambda: [Stub(0x67437C, regs=("ecx",)), Stub(0x67439C, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in FLAGS:
        v.append(run(0x6742FC, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], base_stubs(), ecx=OBJ, stack=[flags]))
    v.append(run(0x674320, 92, [(OBJ, blob(0x40, {0: 0x11111111}))], base_stubs(), ecx=OBJ))
    return v
