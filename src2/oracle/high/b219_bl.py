"""Batch 219, tag bl: 0x00659144..0x0065A2E0, the quest flag gate, the scroll archive, the area sound emitters and the slot-linked objects.

The quest flag gate refresh (0x00659144, 0x006591A4, 0x006591C0), the scroll archive loader and offsets (0x006591C8, 0x0065929C, 0x00659320,
0x00659F88) and the area sound play (0x00659264), the three area sound emitter classes (vtables 0x00B32748, 0x00B32774 and 0x00B327A0: destructors,
steps, constructors, the factories in the gaps 0x00659648, 0x006599C0 and 0x00659C14), the proximity notice object (vtable 0x00B32848), the message
dispatch (0x00659F5C) and the two slot-linked objects (vtables 0x00B32970 and 0x00B329A0). Callees outside the range are logging stubs; the callees
inside it (the sound filter, the range test, the initializers, the constructors) run for real.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000

OBJ = 0x40200000
PLAYER = 0x40300000
LISTENER = 0x40400000
ARCHIVE = 0x40500000
MOTION_U = 0x40510000
MOTION_V = 0x40520000
NEW_OBJ = 0x40600000
VTABLE = 0x40700000
ENTITY = 0x40800000
LINK_VTABLE = 0x40900000
MESSAGE = 0x40A00000

SLOT_BASE = 0x00700000


def slot_target(offset):
    """The stub address a fake vtable holds for the slot at offset."""
    return SLOT_BASE + 0x10 * offset


G_ARCHIVE = 0xA8F80C
G_SCROLL_FIRST = 0xA8F814
G_SCROLL_SECOND = 0xA8F838
G_PLAYER_FLAGS = 0xA9CD68
G_LISTENER = 0xA48A54
G_AREA_SLOT = 0xAAFCA0
G_LOCAL_SLOT = 0xA9C4F4
G_PARENT = 0xACA350
G_EFFECT = 0xACA344
G_CLASS_IDS = 0x9C7E44
FLAG_TABLE = 0x937B60
SCROLL_CONSTANTS = 0x937CF0
AREA_ROWS = 0x937FC0
EMITTER_CONSTANTS = 0x938140
EMITTER_ARRAYS_SIZE = 0x180


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes (seed filled) with offset: value cells; ("h", v) is a word and ("f", v) a float."""
    data = bytearray([seed]) * size
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            if value[0] == "h":
                struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
            else:
                struct.pack_into("<I", data, offset, bits(value[1]))
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size, cells=None):
    """A region holding the image bytes at the real address, with dword overrides by address."""
    data = bytearray(read(address, size))
    for target, value in (cells or {}).items():
        struct.pack_into("<I", data, target - address, value & 0xFFFFFFFF)
    return (address, bytes(data))


def emitter_tables(read, rows=None, constants=None):
    """The area row table and the constant and sound arrays the emitters read; rows and constants override dwords by address."""
    return [image(read, AREA_ROWS, 0xA0, rows), image(read, EMITTER_CONSTANTS, EMITTER_ARRAYS_SIZE, constants)]


def class_ids():
    """The class id globals 0x009C7E44..0x009C7E5B."""
    return (G_CLASS_IDS, b"".join(dword(0x0C1A5500 + k) for k in range(6)))


def callees(rets):
    """Every callee outside the range with its calling convention (rets: ident -> successive return values)."""
    def r(ident):
        return rets.get(ident) or [0]

    return [
        Stub(0x6BB450, args=2, ret=r(0x6BB450)),
        Stub(0x6BB2DC, args=2, ret=r(0x6BB2DC)),
        Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=r(0x5B8638)),
        Stub(0x807AC0, ret=r(0x807AC0)),
        Stub(0x814298, args=4, deref=[(1, 12)]),
        Stub(0x8581C5, args=1, ret=r(0x8581C5)),
        Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14),
        Stub(0x7BA1F0, regs=("ecx",)),
        Stub(0x5C2F74, args=1),
        Stub(0x7BA278, regs=("ecx",), args=1, pop=4),
        Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x8144B0, args=5, ret=r(0x8144B0)),
        Stub(0x78EA2C, args=2, st0=True, ret=r(0x78EA2C), deref=[(0, 12), (1, 12)]),
        Stub(0x78EA50, args=2, st0=True, ret=r(0x78EA50), deref=[(0, 12), (1, 12)]),
        Stub(0x7A9180, args=2, st0=True, ret=r(0x7A9180), deref=[(0, 12), (1, 12)]),
        Stub(0x6DC358, ret=r(0x6DC358)),
        Stub(0x5CABA4, args=1, ret=r(0x5CABA4)),
        Stub(0x82E900, args=1, pop=4, st0=True, ret=r(0x82E900)),
        Stub(0x7B4AEC, regs=("ecx",)),
        Stub(0x7B4B48, regs=("ecx",), args=1, pop=4),
        Stub(0x68D5A8, args=1, ret=r(0x68D5A8)),
        Stub(0x8003E0, regs=("ecx",), deref=[("ecx", 16)], relative=True),
        Stub(0x81137C, args=2),
        Stub(0x7B4E84, args=1),
        Stub(0x7B9C8C, regs=("ecx",)),
        Stub(0x7ADBE0, args=1, ret=r(0x7ADBE0)),
        Stub(0x686258, args=3, ret=r(0x686258)),
        Stub(0x688EE4, args=3),
        Stub(0x69ADC8, regs=("ecx",)),
        Stub(0x8171E8, regs=("ecx",)),
        Stub(0x7B52C4, regs=("ecx",), args=2, pop=8),
        Stub(0x7B52EC, regs=("ecx",), args=2, pop=8),
        Stub(0x65A2E0, regs=("ecx",), args=6, pop=0x18),
        Stub(0x80D274, args=3, ret=r(0x80D274)),
        Stub(0x80D188, args=2, ret=r(0x80D188)),
        Stub(slot_target(0x48), regs=("ecx",), ret=r(slot_target(0x48))),
        Stub(slot_target(0x50), regs=("ecx",), ret=r(slot_target(0x50))),
        Stub(slot_target(0x00), regs=("ecx",), args=1, pop=4, ret=r(slot_target(0x00))),
    ]


def run(read, entry, size, regions, rets=None, stack=(), ecx=OBJ, extra=None):
    """One vector: every callee stubbed, rets maps a callee to its successive return values."""
    rets = rets or {}
    notes = {f"call_{ident:08X}": list(values) for ident, values in rets.items()}
    notes.update(extra or {})
    return scenario(read, entry, size, regions, callees(rets), ecx=ecx, stack=list(stack), registers=dict(FPU), **notes)


def fake_vtable():
    """A vtable whose slots hold the stub addresses."""
    return (VTABLE, blob(0x60, {offset: slot_target(offset) for offset in range(0, 0x60, 4)}, 0))


# ----------------------------------------------------------------------------------------------------------------------
# The quest flag gate.

def gate_vectors(read):
    """0x00659144, 0x006591A4 and 0x006591C0."""
    vectors = []
    flags = image(read, FLAG_TABLE, 0x20)
    for mode in (0, 1, 2, 3, 0xFFFFFFFF):
        for state in (0, 1):
            for flag in (0, 1, 0xFFFFFFFF):
                regions = [(OBJ, blob(0xD8, {0: VTABLE, 0xC8: 0, 0xD0: mode, 0xD4: state})), (G_PLAYER_FLAGS, dword(0x1234)), flags, fake_vtable()]
                vectors.append(run(read, 0x659144, 95, regions, rets={0x6BB450: [flag], slot_target(0x50): [0x77]}))
    for index in (2, 7, 0x40000000):
        for flag in (0, 1):
            regions = [(OBJ, blob(0xD8, {0: VTABLE, 0xC8: index, 0xD0: 0, 0xD4: 1})), (G_PLAYER_FLAGS, dword(0x1234)), flags, fake_vtable()]
            vectors.append(run(read, 0x659144, 95, regions, rets={0x6BB450: [flag]}))
    for index in (0, 1, 2, 5, 0x40000000):
        regions = [(OBJ, blob(0xCC, {0xC8: index})), (G_PLAYER_FLAGS, dword(0x5678)), flags]
        vectors.append(run(read, 0x6591A4, 28, regions, rets={0x6BB2DC: [0x4321]}))
    for result in (0, 1, 0x1234, 0xFFFFFFFF):
        vectors.append(run(read, 0x6591C0, 6, [(OBJ, blob(0x10, {0: VTABLE})), fake_vtable()], rets={slot_target(0x48): [result]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The scroll archive, the scroll offsets and the area sound.

def scroll_vectors(read):
    """0x006591C8: the two scroll offsets, their steps and wraps."""
    vectors = []
    cases = [
        # (u, v, step u, step v, count of the first motion, count of the second motion)
        (0.0, 0.0, 1.0, 1.0, 3, 3), (1.5, 0.5, 1.0, 1.0, 3, 3), (2.5, 2.5, 1.0, 1.0, 3, 3), (2.0, 2.0, 0.0, 0.0, 3, 3), (1.0, 1.0, 0.25, 0.25, 3, 3),
        (-5.0, -5.0, 1.0, 1.0, 3, 3), (0.0, 0.0, 1.0, 1.0, 1, 1), (0.0, 0.0, 1.0, 1.0, 0, 0), (0.0, 0.0, 1.0, 1.0, 0x80000000, 0x80000000),
        (0.0, 0.0, 1.0, 1.0, 0xFFFFFFFF, 0xFFFFFFFF), (3.0e9, 3.0e9, 1.0, 1.0, 0x7FFFFFFF, 3),
        (1.0, 1.0, 1.0, 1.0, 100, 2), (0.5, 0.5, 0.25, 0.75, 5, 5), (1.9999999, 1.9999999, 1.0e-7, 1.0e-7, 3, 3),
    ]
    for k, (u, v, step_u, step_v, count_u, count_v) in enumerate(cases):
        consts = {SCROLL_CONSTANTS + 0xC: bits(step_u), SCROLL_CONSTANTS + 8: bits(step_v)}
        regions = [(OBJ, blob(0xF0, {0xE8: ("f", u), 0xEC: ("f", v)})), (G_ARCHIVE, dword(ARCHIVE)), image(read, SCROLL_CONSTANTS, 0x10, consts),
                   (MOTION_U, blob(0x20, {4: count_u}, 0x44)), (MOTION_V, blob(0x20, {4: count_v}, 0x44))]
        vectors.append(run(read, 0x6591C8, 155, regions, rets={0x5B8638: [MOTION_U, MOTION_V]}))
    for k, (u, v) in enumerate(((NAN, NAN), (INF, 0xFF800000), (0x80000000, 0x80000000), (bits(1.0e-38), bits(-1.0e38)), (bits(3.0e38), bits(3.0e38)))):
        regions = [(OBJ, blob(0xF0, {0xE8: u, 0xEC: v})), (G_ARCHIVE, dword(ARCHIVE)), image(read, SCROLL_CONSTANTS, 0x10),
                   (MOTION_U, blob(0x20, {4: 3}, 0x44)), (MOTION_V, blob(0x20, {4: 4}, 0x44))]
        vectors.append(run(read, 0x6591C8, 155, regions, rets={0x5B8638: [MOTION_U, MOTION_V]}))
    for nan_cell in (SCROLL_CONSTANTS + 0xC, SCROLL_CONSTANTS + 8, SCROLL_CONSTANTS, SCROLL_CONSTANTS + 4):
        regions = [(OBJ, blob(0xF0, {0xE8: ("f", 1.0), 0xEC: ("f", 1.0)})), (G_ARCHIVE, dword(ARCHIVE)), image(read, SCROLL_CONSTANTS, 0x10, {nan_cell: NAN}),
                   (MOTION_U, blob(0x20, {4: 0}, 0x44)), (MOTION_V, blob(0x20, {4: 0}, 0x44))]
        vectors.append(run(read, 0x6591C8, 155, regions, rets={0x5B8638: [MOTION_U, MOTION_V]}))
    return vectors


def area_sound_vectors(read):
    """0x00659264: the sound id by area (0x22, 0x23 and the rest)."""
    vectors = []
    for area in (0, 1, 0x21, 0x22, 0x23, 0x24, 0xFFFFFFFF):
        vectors.append(run(read, 0x659264, 56, [(OBJ, blob(0x44, {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0)}))], rets={0x807AC0: [area]}))
    return vectors


def archive_vectors(read):
    """0x0065929C (the archive loader) and the two tuning-global initializers."""
    vectors = []
    for allocated in (NEW_OBJ, 0, 0xFFFFFFFF):
        vectors.append(run(read, 0x65929C, 131, [(G_ARCHIVE, dword(0x11112222))], rets={0x8581C5: [allocated]}))
    vectors.append(run(read, 0x659320, 31, [(G_SCROLL_FIRST, blob(12, None, 0x66))]))
    vectors.append(run(read, 0x659F88, 31, [(G_SCROLL_SECOND, blob(12, None, 0x66))]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The three area sound emitter classes.

EMITTER_DESTROY = [(0x659340, 0x659364), (0x6593B4, 0x6593D8), (0x659428, 0x65944C)]


def destroy_vectors(read):
    """The deleting destructors and destructors of the three emitter classes and of the proximity notice object."""
    vectors = []
    for deleting, plain in EMITTER_DESTROY + [(0x659D24, 0x659D48)]:
        for flags in (0, 1, 2, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, deleting, 33, [(OBJ, blob(0x10))], stack=[flags]))
        vectors.append(run(read, plain, 77, [(OBJ, blob(0x10))]))
    return vectors


def row_override(area, pointer=None, count=None):
    """The area row cells (pointer at AREA_ROWS+8*area, count after it)."""
    cells = {}
    if pointer is not None:
        cells[AREA_ROWS + 8 * area] = pointer
    if count is not None:
        cells[AREA_ROWS + 8 * area + 4] = count
    return cells


def first_emitter(cells=None):
    """An emitter of the first class: radius +0x70, index +0x84, pan +0x88."""
    values = {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x70: ("f", 150.0), 0x84: 1, 0x88: 20, 0x08: ("h", 0x1234), 0x90: 0x11111111,
              0x94: 0x22222222, 0x98: 0x33333333, 0x9C: 0x44444444}
    values.update(cells or {})
    return blob(0xA0, values)


def emitter_a_vectors(read):
    """0x0065957C, 0x00659514, 0x00659544 and the update 0x0065949C of the first class (the filter and the range test run for real)."""
    vectors = []
    init_cases = []
    for area in (0, 1, 3, 8, 16, 19):
        for index in (0xFFFFFFFF, 0x80000000, 0, 1, 5, 0x7FFFFFFF):
            init_cases.append((area, index, None, 150.0, 20))
    for area in (11, 15):
        init_cases.append((area, 1, None, 150.0, 20))
    for radius in (0.0, -1.0, 1.0e-30, 200.0, float("nan"), 3.0e38):
        init_cases.append((0, 1, None, radius, 20))
    for pan in (0x7F, 0x80, 0x7E, 0xFFFFFF81, 0xFFFFFF80, 0xFFFFFF00, 0x7FFFFFFF, 0x80000000, 5):
        init_cases.append((0, 1, None, 150.0, pan))
    for count in (0, 1, 0x80000000, 0xFFFFFFFF):
        for index in (0, 3):
            init_cases.append((0, index, count, 150.0, 20))
    for area, index, count, radius, pan in init_cases:
        cells = row_override(0, count=count) if count is not None else {}
        regions = emitter_tables(read, cells) + [(OBJ, first_emitter({0x70: ("f", radius) if radius == radius else NAN, 0x84: index, 0x88: pan}))]
        vectors.append(run(read, 0x65957C, 201, regions, rets={0x807AC0: [area]}))
    # The two-call and three-call index paths with different areas.
    for areas in ([0, 1, 0], [0, 1, 1], [1, 0, 8], [0, 8, 8]):
        for index in (0, 5):
            regions = emitter_tables(read) + [(OBJ, first_emitter({0x84: index}))]
            vectors.append(run(read, 0x65957C, 201, regions, rets={0x807AC0: areas}))
    # The sound filter 0x00659544.
    for build in (0, 1, 2):
        for area in (0, 2):
            for sound in (0x424, 0x425, 0x426, 0x427, 0xFFFFFFFF, 0x80000425):
                vectors.append(run(read, 0x659544, 55, [(OBJ, blob(0x10))], rets={0x6DC358: [build], 0x807AC0: [area]}, stack=[sound]))
    # The range test 0x00659514 (the listener's position at +0x178).
    for dist, radius_squared in ((100.0, 200.0), (200.0, 200.0), (300.0, 200.0), (NAN, 1.0), (0.0, NAN), (0.0, 0.0), (-1.0, 0.0), (1.0e30, 1.0e30)):
        d = dist if isinstance(dist, int) else bits(dist)
        regions = [(OBJ, blob(0x44, {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0)})), (G_LISTENER, dword(LISTENER)), (LISTENER, blob(0x190, {0x178: ("f", 4.0), 0x17C: ("f", 5.0), 0x180: ("f", 6.0)}))]
        vectors.append(run(read, 0x659514, 45, regions, rets={0x78EA2C: [d]}, stack=[radius_squared if isinstance(radius_squared, int) else bits(radius_squared)]))
    # The update.
    listener = [(G_LISTENER, dword(LISTENER)), (LISTENER, blob(0x190, {0x178: ("f", 4.0), 0x17C: ("f", 5.0), 0x180: ("f", 6.0)}))]
    cases = [(10.0, dist, build, area, mode, sound)
             for dist in (0.0, 50.0, 1.0e30, NAN)
             for build, area, mode, sound in ((0, 0, 1, 0x300), (0, 0, 2, 0x300), (0, 0, 0, 0x300), (0, 0, 3, 0x300), (1, 0, 1, 0x300), (1, 2, 1, 0x300),
                                              (1, 2, 2, 0x425), (1, 2, 2, 0x426))]
    cases += [(radius, dist, 0, 0, 2, 0x300) for radius in (0.0, -3.0, 1.0e20, float("nan")) for dist in (0.0, 50.0)]
    for radius, dist, build, area, mode, sound in cases:
        d = dist if isinstance(dist, int) else bits(dist)
        cells = {0x90: ("f", radius), 0x98: sound, 0x9C: mode, 0x94: 0x5A5A5A5A, 0: VTABLE}
        vectors.append(run(read, 0x65949C, 117, [(OBJ, first_emitter(cells))] + listener,
                           rets={0x78EA2C: [d], 0x6DC358: [build], 0x807AC0: [area], 0x8144B0: [0x99]}))
    return vectors


def emitter_construct_vectors(read, entry, size, constructor, class_cell, tail_regions):
    """The constructor of a class under a parent and spawn data."""
    vectors = []
    for parent, set_data in ((0x40990000, 0x40991111), (0, 0), (0xFFFFFFFF, 0x80000000)):
        regions = [class_ids()] + tail_regions + [(OBJ, blob(0xB0, {0x08: ("h", 0x7777), 0x84: 1, 0x88: 20, 0x70: ("f", 100.0), 0x6C: ("f", -2.5)}))]
        vectors.append(run(read, constructor, size, regions, rets={0x807AC0: [0, 0, 0]}, stack=[parent, set_data]))
    return vectors


def emitter_factory_vectors(read, entry, size, tail_regions):
    """A factory: the build mode check, the allocation and the construction under the global parent."""
    vectors = []
    for build in (0, 1, 0xFFFFFFFF):
        for allocated in (NEW_OBJ, 0):
            regions = [class_ids(), (G_PARENT, dword(0x40880000)), (NEW_OBJ, blob(0xB0, {0x84: 1, 0x88: 20, 0x70: ("f", 100.0)}))] + tail_regions
            vectors.append(run(read, entry, size, regions, rets={0x6DC358: [build], 0x5CABA4: [allocated], 0x807AC0: [0, 0, 0]}, stack=[0x40991111]))
    return vectors


def emitter_a_construct_vectors(read):
    """0x006596E0 (constructor) and 0x00659648 (factory) of the first class."""
    return (emitter_construct_vectors(read, 0x6596E0, 131, 0x6596E0, 0, emitter_tables(read))
            + emitter_factory_vectors(read, 0x659648, 149, emitter_tables(read)))


def second_emitter(cells=None):
    """An emitter of the second class (the ramp): +0x6C raw float, +0x70 radius, pan +0x88, ramp +0x90..+0xA4."""
    values = {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x6C: ("f", -4.5), 0x70: ("f", 150.0), 0x84: 1, 0x88: 20, 0x08: ("h", 0x1234),
              0x90: 100, 0x94: ("f", 10.0), 0x98: ("f", 2.0), 0x9C: 0x300, 0xA0: 1, 0xA4: ("f", 100.0)}
    values.update(cells or {})
    return blob(0xA8, values)


def emitter_b_init_vectors(read):
    """0x006598E0: the area row, the index clamp, the absolute value, the radius and the pan."""
    vectors = []
    cases = []
    for area in (0, 1, 8, 11):
        for index in (0xFFFFFFFF, 0, 2, 5, 0x7FFFFFFF):
            cases.append((area, index, 150.0, 20, None))
    for radius in (0.0, -1.0, 200.0, float("nan"), 3.0e38):
        cases.append((0, 1, radius, 20, None))
    for pan in (0x7F, 0x80, 0xFFFFFF81, 0xFFFFFF80, 0x80000000, 0):
        cases.append((0, 1, 150.0, pan, None))
    for count in (0, 0x80000000):
        for index in (0, 3):
            cases.append((0, index, 150.0, 20, count))
    for area, index, radius, pan, count in cases:
        cells = row_override(0, count=count) if count is not None else {}
        constants = {}
        regions = emitter_tables(read, cells, constants) + [(OBJ, second_emitter({0x70: ("f", radius) if radius == radius else NAN, 0x84: index, 0x88: pan}))]
        vectors.append(run(read, 0x6598E0, 221, regions, rets={0x807AC0: [area], 0x82E900: [bits(4.5)]}))
    for areas in ([0, 1, 0], [1, 0, 8], [0, 8, 8]):
        for index in (0, 5):
            regions = emitter_tables(read) + [(OBJ, second_emitter({0x84: index}))]
            vectors.append(run(read, 0x6598E0, 221, regions, rets={0x807AC0: areas, 0x82E900: [bits(0.0)]}))
    for value in (0, NAN, bits(-0.0), bits(1.0e30), INF):
        regions = emitter_tables(read) + [(OBJ, second_emitter({0x6C: value}))]
        vectors.append(run(read, 0x6598E0, 221, regions, rets={0x807AC0: [0, 0, 0], 0x82E900: [value]}))
    for constant in (NAN, bits(10.0), bits(200.0)):
        regions = emitter_tables(read, None, {0x938158: constant}) + [(OBJ, second_emitter({0x70: ("f", 5.0)}))]
        vectors.append(run(read, 0x6598E0, 221, regions, rets={0x807AC0: [0, 0, 0], 0x82E900: [bits(1.0)]}))
    return vectors


def ramp_distance_cases():
    """(distance squared, radius, max, current, step, mode, sound) cases of the ramp step."""
    cases = []
    base = (100.0, 10.0, 100, 10.0, 2.0, 1, 0x300)
    for dist in (0.0, 99.0, 100.0, 1.0e30, NAN):
        for mode in (0, 1, 2, 3):
            cases.append((dist,) + base[1:5] + (mode, 0x300))
    for current, step, maximum in ((10.0, 2.0, 100), (99.0, 2.0, 100), (100.0, 0.0, 100), (50.0, 60.0, 100), (-5.0, -3.0, 100), (3.9, 0.0, 100), (1.5, 1.2, -4),
                                   (NAN, 1.0, 100), (1.0, NAN, 100), (1.0e30, 1.0e30, 0x7FFFFFFF), (-1.0e30, 1.0, 0x80000000)):
        for dist in (0.0, 1.0e6):
            for mode in (1, 2):
                cases.append((dist, 10.0, maximum, current, step, mode, 0x301))
    return cases


def emitter_b_step_vectors(read):
    """0x00659764: the ramp up inside the radius and the ramp down outside it, with the three sound modes."""
    vectors = []
    for dist, radius, maximum, current, step, mode, sound in ramp_distance_cases():
        d = dist if isinstance(dist, int) else bits(dist)
        cells = {0x90: maximum, 0x94: ("f", current), 0x98: ("f", step), 0x9C: sound, 0xA0: mode, 0xA4: ("f", radius)}
        regions = emitter_tables(read) + [(OBJ, second_emitter(cells)), (G_LISTENER, dword(LISTENER)),
                                          (LISTENER, blob(0x190, {0x178: ("f", 4.0), 0x17C: ("f", 5.0), 0x180: ("f", 6.0)}))]
        vectors.append(run(read, 0x659764, 380, regions, rets={0x78EA50: [d], 0x8144B0: [0x99]}))
    for constant in (NAN, bits(0.0), bits(5.0), bits(-1.0)):
        for current, step in ((10.0, 2.0), (-100.0, 5.0), (-130.0, -3.0), (1.0, NAN)):
            for mode in (1, 2):
                cells = {0x94: ("f", current) if current == current else NAN, 0x98: ("f", step) if step == step else NAN, 0xA0: mode, 0xA4: ("f", 10.0)}
                regions = emitter_tables(read, None, {0x938160: constant}) + [(OBJ, second_emitter(cells)), (G_LISTENER, dword(LISTENER)),
                                                                                (LISTENER, blob(0x190, {0x178: ("f", 4.0), 0x17C: ("f", 5.0), 0x180: ("f", 6.0)}))]
                vectors.append(run(read, 0x659764, 380, regions, rets={0x78EA50: [bits(5000.0)], 0x8144B0: [0x99]}))
    return vectors


def emitter_b_construct_vectors(read):
    """0x00659A58 (constructor), 0x006599C0 (factory)."""
    return (emitter_construct_vectors(read, 0x659A58, 141, 0x659A58, 0, emitter_tables(read) + [])
            + emitter_factory_vectors(read, 0x6599C0, 155, emitter_tables(read)))


def third_emitter(cells=None):
    """An emitter of the third class: value +0x90, sound +0x94, mode +0x98, index +0x84, pan source +0x88."""
    values = {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x84: 1, 0x88: 20, 0x90: ("f", 7.5), 0x94: 0x300, 0x98: 1, 0x08: ("h", 0x1234)}
    values.update(cells or {})
    return blob(0xA0, values)


def emitter_c_vectors(read):
    """0x00659AE8 (the update) and 0x00659B58 (the initializer)."""
    vectors = []
    for mode in (0, 1, 2, 3, 0xFFFFFFFF):
        for value in (7.5, -7.5, 0.0, 2147483647.0, -2147483648.0, 3.0e9, -3.0e9, float("nan"), float("inf"), 0.99999994, -0.99999994, 1.0e-30):
            if mode != 2 and value != 7.5:
                continue
            v = NAN if value != value else bits(value)
            vectors.append(run(read, 0x659AE8, 111, [(OBJ, third_emitter({0x98: mode, 0x90: v}))], rets={0x8144B0: [0x99]}))
    cases = []
    for area in (0, 1, 8, 11):
        for index in (0xFFFFFFFF, 0, 2, 5, 0x7FFFFFFF):
            cases.append((area, index, 20, None))
    for pan in (0, 126, 127, 128, 0xFFFFFFFF, 0xFFFFFF81, 0xFFFFFF80, 0x80000000):
        cases.append((0, 1, pan, None))
    for count in (0, 0x80000000):
        for index in (0, 3):
            cases.append((0, index, 20, count))
    for area, index, pan, count in cases:
        cells = row_override(0, count=count) if count is not None else {}
        regions = emitter_tables(read, cells) + [(OBJ, third_emitter({0x84: index, 0x88: pan}))]
        vectors.append(run(read, 0x659B58, 186, regions, rets={0x807AC0: [area]}))
    for areas in ([0, 1, 0], [1, 0, 8], [0, 8, 8]):
        for index in (0, 5):
            regions = emitter_tables(read) + [(OBJ, third_emitter({0x84: index}))]
            vectors.append(run(read, 0x659B58, 186, regions, rets={0x807AC0: areas}))
    for high, low in ((NAN, bits(127.0)), (bits(-127.0), NAN), (bits(10.0), bits(20.0)), (bits(30.0), bits(20.0)), (bits(25.0), bits(25.0)), (bits(20.0), bits(20.0)),
                      (bits(30.0), bits(10.0)), (bits(-30.0), bits(-10.0))):
        for pan in (19, 20, 21, 26):
            regions = emitter_tables(read, None, {0x93814C: high, 0x938148: low}) + [(OBJ, third_emitter({0x88: pan}))]
            vectors.append(run(read, 0x659B58, 186, regions, rets={0x807AC0: [0, 0, 0]}))
    return vectors


def emitter_c_construct_vectors(read):
    """0x00659CAC (constructor), 0x00659C14 (factory)."""
    return (emitter_construct_vectors(read, 0x659CAC, 117, 0x659CAC, 0, emitter_tables(read))
            + emitter_factory_vectors(read, 0x659C14, 154, emitter_tables(read)))


# ----------------------------------------------------------------------------------------------------------------------
# The proximity notice object.

def notice(cells=None):
    """A proximity notice object: radius +0xAC, countdown +0xB4, index +0x1C (word), id +0x84."""
    values = {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x1C: ("h", 0x4321), 0x84: 0x5544, 0xAC: ("f", 10.0), 0xB4: 2, 0x08: ("h", 0x1234),
              0x68: ("f", 42.0), 0xB0: 0x6677}
    values.update(cells or {})
    return blob(0xB8, values)


def notice_step_vectors(read):
    """0x00659D98: the countdown, the player lookup, the range test and the message."""
    vectors = []
    player = blob(0x44, {0x38: ("f", 7.0), 0x3C: ("f", 8.0), 0x40: ("f", 9.0)})
    for countdown in (0, 1, 2, 3, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x80000001):
        regions = [(OBJ, notice({0xB4: countdown})), (G_LOCAL_SLOT, dword(2)), (G_AREA_SLOT, dword(0x55AA0001)), (PLAYER, player)]
        vectors.append(run(read, 0x659D98, 167, regions, rets={0x68D5A8: [PLAYER], 0x78EA2C: [bits(50.0)]}))
    for found in (0, PLAYER):
        for dist in (0.0, 99.0, 100.0, NAN, INF, bits(-1.0)):
            for radius in (10.0, 0.0, float("nan"), -10.0):
                if found == 0 and (dist != 0.0 or radius != 10.0):
                    continue
                r = NAN if radius != radius else bits(radius)
                d = dist if isinstance(dist, int) else bits(dist)
                regions = [(OBJ, notice({0xAC: r, 0xB4: 1})), (G_LOCAL_SLOT, dword(5)), (G_AREA_SLOT, dword(0x55AA0002)), (PLAYER, player)]
                vectors.append(run(read, 0x659D98, 167, regions, rets={0x68D5A8: [found], 0x78EA2C: [d]}))
    return vectors


def notice_construct_vectors(read):
    """0x00659EBC (constructor) and 0x00659E40 (factory)."""
    vectors = []
    for parent, set_data in ((0x40990000, 0x40991111), (0, 0), (0xFFFFFFFF, 0x80000000)):
        regions = [class_ids(), (OBJ, notice({0x08: ("h", 0x7777), 0x68: 0x11223344, 0x84: 0x55667788}))]
        vectors.append(run(read, 0x659EBC, 158, regions, stack=[parent, set_data]))
    for allocated in (NEW_OBJ, 0):
        regions = [class_ids(), (G_PARENT, dword(0x40880000)), (NEW_OBJ, notice({0x68: 7, 0x84: 9}))]
        vectors.append(run(read, 0x659E40, 125, regions, rets={0x5CABA4: [allocated]}, stack=[0x40991111]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The message dispatch and the two slot-linked objects.

def dispatch_vectors(read):
    """0x00659F5C: the target equal to or different from the area slot."""
    vectors = []
    for target, slot in ((1, 1), (1, 2), (0, 0), (0xFFFFFFFF, 0xFFFFFFFF), (0x12345678, 0), (0, 0x12345678)):
        for result in (0, 0x77):
            regions = [(MESSAGE, blob(0x20, {4: target, 8: 0x13572468})), (G_AREA_SLOT, dword(slot))]
            vectors.append(run(read, 0x659F5C, 46, regions, rets={0x80D274: [result], 0x80D188: [result + 5]}, stack=[MESSAGE], ecx=0))
    return vectors


def linked(cells=None):
    """A slot-linked object: slot id +0xAC (word), state +0xB4, class +0x8C, radius +0x68, key +0x34, +0x30 word, +0x38 mode."""
    values = {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0xAC: ("h", 3), 0xB4: 0, 0x8C: 0x1234, 0x68: ("f", 10.0), 0x60: 0x6060, 0x88: 0x8888,
              0xB0: 0xB0B0, 0x34: 0x3434, 0x30: ("h", 0x3030), 0x1C: 0x1C1C, 0x28: 0x2828, 0x08: ("h", 0x1234), 0: LINK_VTABLE}
    values.update(cells or {})
    return blob(0xB8, values)


def linked_destroy_vectors(read):
    """The slot-linked destructors."""
    vectors = []
    for deleting, plain in ((0x659FA8, 0x659FCC), (0x65A064, 0x65A088)):
        for flags in (0, 1, 2, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, deleting, 33, [(OBJ, linked())], stack=[flags]))
    held_vtable = (LINK_VTABLE, blob(0x10, {0: slot_target(0)}, 0))
    held = (PLAYER, blob(0x10, {0: LINK_VTABLE}))
    for slot in (0, 3, 0xFFFE, 0xFFFF, 0x10000 - 2):
        for found in (0, PLAYER):
            regions = [(OBJ, linked({0xAC: ("h", slot)})), held_vtable, held]
            vectors.append(run(read, 0x659FCC, 150, regions, rets={0x68D5A8: [found], slot_target(0): [0x42]}))
    entity = blob(0x14, {0: 0x11111111, 0x10: 0x22220000}, 0x33)
    for found in (0, ENTITY):
        for mode in (0, 1, 2, 0xFFFFFFFF):
            regions = [(OBJ, linked({0x38: mode})), (ENTITY + 0x32C, entity)]
            vectors.append(run(read, 0x65A088, 203, regions, rets={0x7ADBE0: [0x99887766], 0x686258: [found]}))
    for key, word in ((0, 0), (0xFFFFFFFF, 0xFFFF), (0x12345678, 1)):
        regions = [(OBJ, linked({0x34: key, 0x30: ("h", word), 0x38: 1})), (ENTITY + 0x32C, entity)]
        vectors.append(run(read, 0x65A088, 203, regions, rets={0x7ADBE0: [key ^ 0x55], 0x686258: [ENTITY]}))
    return vectors


def linked_step_vectors(read):
    """0x0065A154: the class check, the player lookup, the in-range and out-of-range paths."""
    vectors = []
    classes = (G_CLASS_IDS, blob(0x18, {0x14: 0x1234}, 0))

    def player_regions(blocked=0):
        return [(PLAYER, blob(0x50, {0x38: ("f", 7.0), 0x3C: ("f", 8.0), 0x40: ("f", 9.0), 0x08: ("h", 0x4321)}, 0)), (PLAYER + 0xDF0, dword(blocked))]

    for class_id in (0x1234, 0x1235, 0):
        regions = [(OBJ, linked({0x8C: class_id})), classes, (G_LOCAL_SLOT, dword(2)), (G_EFFECT, dword(0x31313131))] + player_regions()
        vectors.append(run(read, 0x65A154, 393, regions, rets={0x68D5A8: [PLAYER], 0x7A9180: [bits(1.0)], 0x5CABA4: [NEW_OBJ]}))
    regions = [(OBJ, linked()), classes, (G_LOCAL_SLOT, dword(2)), (G_EFFECT, dword(0x31313131))] + player_regions()
    vectors.append(run(read, 0x65A154, 393, regions, rets={0x68D5A8: [0], 0x7A9180: [bits(1.0)]}))

    def step(dist, radius, state, allocated, blocked, second, third):
        d = dist if isinstance(dist, int) else bits(dist)
        r = bits(radius)
        regions = [(OBJ, linked({0x68: r, 0xB4: state})), classes, (G_LOCAL_SLOT, dword(2)), (G_EFFECT, dword(0x31313131))] + player_regions(blocked)
        vectors.append(run(read, 0x65A154, 393, regions, rets={0x68D5A8: [PLAYER, second, third], 0x7A9180: [d], 0x5CABA4: [allocated]}))

    def inside(dist, radius):
        d = struct.unpack("<f", struct.pack("<I", dist if isinstance(dist, int) else bits(dist)))[0]
        r = struct.unpack("<f", struct.pack("<f", radius))[0]
        return r * r >= d

    for dist, radius in ((0.0, 10.0), (99.0, 10.0), (100.0, 10.0), (101.0, 10.0), (NAN, 10.0), (0.0, float("nan")), (INF, 1.0e30), (0.0, 0.0), (0.0, -10.0)):
        if inside(dist, radius):
            for state in (0, 1):
                for allocated in (NEW_OBJ, 0):
                    step(dist, radius, state, allocated, 0, PLAYER, PLAYER)
        else:
            for state in (0, 1, 2, 0xFFFFFFFF):
                for blocked in ((0, 5) if state == 1 else (0,)):
                    for third in ((PLAYER, 0) if (state == 1 and blocked == 0) else (PLAYER,)):
                        step(dist, radius, state, NEW_OBJ, blocked, PLAYER, third)
    step(101.0, 10.0, 1, NEW_OBJ, 0, 0, PLAYER)
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def generate(read):
    """Write the fixtures."""
    write("00659144_quest_flag_gate.json", gate_vectors(read))
    write("006591C8_scroll_archive.json", scroll_vectors(read) + area_sound_vectors(read) + archive_vectors(read))
    write("00659340_area_emitter_destroy.json", destroy_vectors(read))
    write("0065949C_area_emitter_first.json", emitter_a_vectors(read) + emitter_a_construct_vectors(read))
    write("00659764_area_emitter_ramp.json", emitter_b_init_vectors(read) + emitter_b_step_vectors(read) + emitter_b_construct_vectors(read))
    write("00659AE8_area_emitter_third.json", emitter_c_vectors(read) + emitter_c_construct_vectors(read))
    write("00659D98_proximity_notice.json", notice_step_vectors(read) + notice_construct_vectors(read))
    write("00659F5C_slot_linked.json", dispatch_vectors(read) + linked_destroy_vectors(read) + linked_step_vectors(read))
