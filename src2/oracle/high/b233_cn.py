"""Batch 233, tag cn: 0x00671C0C..0x00672208, the lobby billboard object (vtable 0xB35EA8) and its two texture list initializers.

Callees outside the range are logging stubs (the lobby event at 0x00670FB8, the matrix stack, the effect records, the model archive, the draw-state objects' virtuals).
The point transform at 0x00830AA0 writes the point the vector lists under "xform". Every stub's return list is kept in the vector under "rets" for the replay.
The in-range functions run for real in the fixtures. The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40200000
EFFECT_A = 0x40210000
EFFECT_B = 0x40220000
MOTION = 0x40230000
MODEL = 0x40240000
OBJECT_VTABLE = 0x40250000
STATE_A = 0x40260000
STATE_A_VTABLE = 0x40261000
STATE_B = 0x40270000
STATE_B_VTABLE = 0x40271000

FN_VIEW = 0x00700024
FN_A_SYNC, FN_A_SET, FN_A_RESTORE = 0x00700108, 0x00700118, 0x00700128
FN_B_SYNC, FN_B_SET, FN_B_RESTORE = 0x00700208, 0x00700218, 0x00700228

G_BASE = 0xA8FDD8
G_SIZE = 0x38
G_BILLBOARD, G_MAIN, G_FIRST, G_SECOND, G_SYNCED, G_TEXTURES, G_ARCHIVE = 0xA8FDDC, 0xA8FDE8, 0xA8FDF0, 0xA8FDF4, 0xA8FE00, 0xA8FE04, 0xA8FE08
G_AREA = 0xA9C4EC
TABLES = 0x93A4C0
TABLES_SIZE = 0x80

IMAGE = {}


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


def obj_cells(state=2, event=0, anim=0, default_anim=0x1234, progress=1.0, frame=0.0, angle=0x4000, effect_a=0, effect_b=0, vtable=OBJECT_VTABLE, view=(400.0, 200.0)):
    """The object's cells."""
    return {0x00: vtable, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: angle, 0xB0: frame, 0xC0: view[0], 0xC4: view[1], 0xC8: state, 0xCC: event,
            0xD0: ("h", anim), 0xD2: ("h", default_anim), 0xD4: progress, 0xD8: effect_a, 0xDC: effect_b}


def g_cells(**cells):
    """The globals region: the named globals (by address) set, the rest zero."""
    data = bytearray(G_SIZE)
    for address, value in cells.items():
        struct.pack_into("<I", data, int(address, 16) - G_BASE, fb(value))
    return bytes(data)


def effect_region(address, word=0x0000):
    """An effect record whose word at +8 holds the given value (and +0x2C a marker)."""
    return (address, blob(0x40, {8: ("h", word)}, seed=0x11))


def stubs(rets=None, xform=None):
    """Every callee outside the range; rets maps the ident to its return list."""
    rets = rets or {}
    xform = xform or struct.pack("<3f", 1.5, -2.0, 3.25)

    def ret(ident):
        return rets.get(ident, [0])

    return [Stub(0x008009DC, args=1, ret=ret(0x008009DC)), Stub(0x005C2F74, args=1), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)),
            Stub(0x006131F4, regs=("ecx",)), Stub(0x004F7C84, ret=ret(0x004F7C84)), Stub(0x00670FB8, ret=ret(0x00670FB8)),
            Stub(0x00508D4C, regs=("ecx",), args=1, pop=4), Stub(0x00508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
            Stub(0x00508F48, regs=("ecx",)), Stub(0x00509580, regs=("ecx",)),
            Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x00830CD8, regs=("ecx",)), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, xform)]),
            Stub(0x0082FA0C, regs=("ecx",), args=3, pop=12), Stub(0x00835F78, regs=("ecx",)), Stub(0x0083603C), Stub(0x00829CC8, regs=("ecx",)),
            Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8610)), Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8638)),
            Stub(0x00831758, regs=("ecx",)), Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4),
            Stub(FN_VIEW, regs=("ecx",), args=2, pop=8, ret=ret(FN_VIEW)),
            Stub(FN_A_SYNC, regs=("ecx",), args=2, pop=8), Stub(FN_A_SET, regs=("ecx",), args=1, pop=4), Stub(FN_A_RESTORE, regs=("ecx",)),
            Stub(FN_B_SYNC, regs=("ecx",), args=2, pop=8), Stub(FN_B_SET, regs=("ecx",), args=1, pop=4), Stub(FN_B_RESTORE, regs=("ecx",))]


def run(entry, size, regions, rets=None, ecx=OBJ, stack=(), xform=None):
    """One scenario; every stub's return list is kept for the replay."""
    extra = {"rets": {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in (rets or {}).items()},
             "xform": (xform or struct.pack("<3f", 1.5, -2.0, 3.25)).hex()}
    return scenario(IMAGE["read"], entry, size, regions, stubs(rets, xform), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def tables():
    """The motion table and the float constants the object reads, from the image."""
    return (TABLES, IMAGE["read"](TABLES, TABLES_SIZE))


def vtable_regions():
    """The object's vtable (slot 0x24) and the two draw-state objects with their vtables (slots 8, 0xC, 0x10)."""
    return [(OBJECT_VTABLE, blob(0x40, {0x24: FN_VIEW}, seed=0)),
            (STATE_A, blob(0x10, {0: STATE_A_VTABLE}, seed=0)), (STATE_A_VTABLE, blob(0x20, {8: FN_A_SYNC, 0xC: FN_A_SET, 0x10: FN_A_RESTORE}, seed=0)),
            (STATE_B, blob(0x10, {0: STATE_B_VTABLE}, seed=0)), (STATE_B_VTABLE, blob(0x20, {8: FN_B_SYNC, 0xC: FN_B_SET, 0x10: FN_B_RESTORE}, seed=0))]


def object_regions(cells, globals_cells=None, motion_count=30, area=0, effects=(0, 0), words=(0, 0), with_virtuals=False):
    """The object, its effect records, the motion record, the globals, the area global and the image tables."""
    regions = [(OBJ, blob(0x100, cells)), effect_region(EFFECT_A, words[0]), effect_region(EFFECT_B, words[1]),
               (MOTION, blob(0x40, {4: motion_count}, seed=0)), (MODEL, blob(0x40, seed=0)), (G_BASE, g_cells(**(globals_cells or {}))),
               (G_AREA, dword(area)), tables()]
    return regions + (vtable_regions() if with_virtuals else [])


def lifecycle_vectors():
    """0x00671C0C..0x00671C58: the texture list initializers, the deleting destructor and the destructor."""
    vectors = []
    for texture in (0, 0x40240000, 0xFFFFFFFF):
        vectors.append(run(0x00671C0C, 17, [(G_BASE, blob(G_SIZE))], {0x008009DC: [texture]}))
        vectors.append(run(0x00671C20, 17, [(G_BASE, blob(G_SIZE))], {0x008009DC: [texture]}))
    for flags in (0, 1, 2, 3, 0x80000001):
        cells = obj_cells(effect_a=EFFECT_A, effect_b=EFFECT_B)
        vectors.append(run(0x00671C34, 33, [(OBJ, blob(0x100, cells)), effect_region(EFFECT_A), effect_region(EFFECT_B)], stack=[flags]))
    vectors.append(run(0x00671C34, 33, [(OBJ, blob(0x100, obj_cells()))], stack=[1]))
    for first, second in ((0, 0), (EFFECT_A, 0), (0, EFFECT_B), (EFFECT_A, EFFECT_B)):
        for words in ((0x0000, 0x0000), (0xFFFE, 0x8000), (0x0001, 0xFFFF)):
            cells = obj_cells(effect_a=first, effect_b=second)
            vectors.append(run(0x00671C58, 174, [(OBJ, blob(0x100, cells)), effect_region(EFFECT_A, words[0]), effect_region(EFFECT_B, words[1])]))
    return vectors


def step_vectors():
    """0x00671D08..0x00671ED4: the update, the event check and lookup, the fade steps, the animation selection and the effect placement."""
    vectors = []
    for event in list(range(0, 16)) + [0x10, 0xFFFFFFFF]:
        vectors.append(run(0x00671D78, 25, [], {0x00670FB8: [event]}))
    for event, stored in ((5, 5), (5, 6), (12, 0), (12, 12), (13, 8), (13, 13), (0, 0), (0, 0xFFFFFFFF)):
        cells = obj_cells(state=2, event=stored, progress=0.5)
        vectors.append(run(0x00671D50, 40, [(OBJ, blob(0x100, cells))], {0x00670FB8: [event]}))
    for progress in (0.0, 0.5, 0.85, 0.8999999762, 0.9, 0.95, 1.0, 5.0, -1.0, 0.0999999940395, NAN, INF, 0x80000000):
        vectors.append(run(0x00671D94, 54, [(OBJ, blob(0x100, obj_cells(state=1, progress=progress))), tables()]))
    for progress in (1.0, 0.5, 0.2, 0.15, 0.1, 0.0999999940395, 0.0, -0.5, NAN, INF, 0x80000000):
        for event, effects in ((3, (EFFECT_A, EFFECT_B)), (2, (EFFECT_A, EFFECT_B))):
            cells = obj_cells(state=0, progress=progress, frame=7.5, anim=9, default_anim=3, effect_a=effects[0], effect_b=effects[1])
            vectors.append(run(0x00671DCC, 80, [(OBJ, blob(0x100, cells)), effect_region(EFFECT_A), effect_region(EFFECT_B), tables()],
                               {0x00670FB8: [event]}))
    for event in list(range(0, 16)) + [0xFFFFFFFF]:
        cells = obj_cells(event=0x55, anim=0x77)
        vectors.append(run(0x00671E1C, 182, [(OBJ, blob(0x100, cells))], {0x00670FB8: [event]}))
    for anim, effects in ((3, (EFFECT_A, EFFECT_B)), (3, (EFFECT_A, 0)), (3, (0, EFFECT_B)), (3, (0, 0)), (2, (EFFECT_A, EFFECT_B)), (4, (EFFECT_A, EFFECT_B)),
                          (0xFFFD, (EFFECT_A, EFFECT_B)), (0x0003, (EFFECT_A, EFFECT_B))):
        cells = obj_cells(anim=anim, effect_a=effects[0], effect_b=effects[1])
        vectors.append(run(0x00671ED4, 246, [(OBJ, blob(0x100, cells)), effect_region(EFFECT_A), effect_region(EFFECT_B)]))
    vectors.append(run(0x00671ED4, 246, [(OBJ, blob(0x100, obj_cells(anim=3, effect_a=EFFECT_A, effect_b=EFFECT_B, angle=0xFFFF8000))), effect_region(EFFECT_A),
                                         effect_region(EFFECT_B)], xform=struct.pack("<3I", NAN, INF, 0)))
    for state, progress, event, stored, paused in ((0, 0.5, 2, 2, 0), (0, 0.1, 3, 2, 1), (0, 0.1, 2, 2, 0), (1, 0.5, 2, 2, 0), (1, 0.95, 2, 2, 1),
                                                    (2, 1.0, 5, 5, 0), (2, 1.0, 5, 6, 1), (3, 0.25, 12, 0, 0), (0xFFFFFFFF, 0.25, 13, 8, 0)):
        for anim in (3, 7):
            for area, synced in ((0, 0), (4, 0)):
                cells = obj_cells(state=state, progress=progress, event=stored, anim=anim, default_anim=3, frame=2.5, effect_a=EFFECT_A, effect_b=EFFECT_B)
                regions = object_regions(cells, {"%X" % G_FIRST: STATE_A, "%X" % G_SECOND: STATE_B, "%X" % G_SYNCED: synced, "%X" % G_ARCHIVE: 0x40280000},
                                         motion_count=12, area=area, effects=(EFFECT_A, EFFECT_B), with_virtuals=True)
                vectors.append(run(0x00671D08, 71, regions, {0x00670FB8: [event, event], 0x004F7C84: [paused], 0x005B8638: [MOTION]}))
    return vectors


def sync_vectors():
    """0x00671FCC..0x0067206C: the draw-state synchronization, the frame advance and the effect visibility."""
    vectors = []
    for area, synced, first, second in ((7, 7, STATE_A, STATE_B), (7, 6, STATE_A, STATE_B), (0, 1, STATE_A, 0), (3, 0, 0, STATE_B), (0xFFFFFFFF, 0, 0, 0),
                                        (0x12345678, 0x12345679, STATE_A, STATE_B)):
        regions = [(G_BASE, g_cells(**{"%X" % G_FIRST: first, "%X" % G_SECOND: second, "%X" % G_SYNCED: synced})), (G_AREA, dword(area))] + vtable_regions()
        vectors.append(run(0x00671FCC, 60, regions))
    for anim in (0, 7, 8, 9, 15, 16, 17):
        for frame, count in ((0.0, 30), (1.5, 30), (27.5, 30), (28.0, 30), (28.5, 30), (29.0, 30), (100.0, 30), (3.0, 1), (0.0, 0), (5.0, 2),
                             (1.0, 0x80000000), (1.0, 0xFFFFFFFF), (NAN, 30), (-5.5, 30), (INF, 30), (0.25, 0x7FFFFFFF)):
            if anim not in (7, 8, 17) and (count not in (30, 0x80000000)):
                continue
            cells = obj_cells(anim=anim, frame=frame)
            regions = object_regions(cells, {"%X" % G_ARCHIVE: 0x40280000}, motion_count=count)
            vectors.append(run(0x00672008, 97, regions, {0x005B8638: [MOTION]}))
    for state in (0, 1, 2, 3, 0xFFFFFFFF):
        for anim in (3, 2, 0xFFFF, 0x0003):
            for effects in ((EFFECT_A, EFFECT_B), (EFFECT_A, 0), (0, EFFECT_B), (0, 0)):
                if anim in (0xFFFF, 0x0003) and state not in (2, 0):
                    continue
                cells = obj_cells(state=state, anim=anim, effect_a=effects[0], effect_b=effects[1])
                vectors.append(run(0x0067206C, 122, [(OBJ, blob(0x100, cells)), effect_region(EFFECT_A), effect_region(EFFECT_B)]))
    return vectors


def draw_vectors():
    """0x006720E8: the draw."""
    vectors = []
    models = {0x005B8610: [MODEL], 0x005B8638: [MOTION]}
    for textures, view in ((0, 1), (0x40290000, 0), (0x40290000, 1)):
        cells = obj_cells(state=2, anim=0, view=(400.0, 200.0))
        regions = object_regions(cells, {"%X" % G_TEXTURES: textures, "%X" % G_ARCHIVE: 0x40280000, "%X" % G_FIRST: STATE_A, "%X" % G_SECOND: STATE_B},
                                 with_virtuals=True)
        vectors.append(run(0x006720E8, 288, regions, {**models, FN_VIEW: [view]}))
    for state, progress in ((2, 1.0), (0, 0.5), (1, 0.25), (1, NAN), (3, 0.75)):
        for anim in (0, 7, 8, 9, 3, 15, 17):
            for first, second in ((STATE_A, STATE_B), (0, 0)):
                cells = obj_cells(state=state, progress=progress, anim=anim, frame=4.5, view=(NAN, -1.0))
                regions = object_regions(cells, {"%X" % G_TEXTURES: 0x40290000, "%X" % G_ARCHIVE: 0x40280000, "%X" % G_FIRST: first, "%X" % G_SECOND: second},
                                         with_virtuals=True)
                if anim not in (0, 7, 3) and (state, first) != (0, STATE_A):
                    continue
                vectors.append(run(0x006720E8, 288, regions, {**models, FN_VIEW: [1]}))
    vectors.append(run(0x006720E8, 288, object_regions(obj_cells(state=0, anim=7, progress=0.5), {"%X" % G_TEXTURES: 0x40290000, "%X" % G_ARCHIVE: 0x40280000,
                                                                                                "%X" % G_FIRST: STATE_A, "%X" % G_SECOND: 0},
                                                       with_virtuals=True), {**models, FN_VIEW: [1]}))
    vectors.append(run(0x006720E8, 288, object_regions(obj_cells(state=0, anim=7, progress=0.5), {"%X" % G_TEXTURES: 0x40290000, "%X" % G_ARCHIVE: 0x40280000,
                                                                                                "%X" % G_FIRST: 0, "%X" % G_SECOND: STATE_B},
                                                       with_virtuals=True), {**models, FN_VIEW: [1]}))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00671C0C_lobby_billboard_lifecycle.json", lifecycle_vectors())
    write("00671D08_lobby_billboard_steps.json", step_vectors())
    write("00671FCC_lobby_billboard_sync.json", sync_vectors())
    write("006720E8_lobby_billboard_draw.json", draw_vectors())
