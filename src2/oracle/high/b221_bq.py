"""Batch 221, tag bq: 0x0065F170..0x00660064, the light probe (vtable 0xB334D8), the triangle wall (vtable 0xB33580) and the script label trigger (vtable 0xB33628).

The light probe factory (0x0065F6FC) is not in the function table. The factories and constructors run the real constructors, the deleting destructors the real
destructors, 0x0065F9E4 the real 0x0065FB08 and 0x0065FB4C, and 0x0065FED0 the real 0x0065FDF0 where a vtable points there.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
SNAN = 0x7F800001
INF = float("inf")
OBJ = 0x40200000
SPAWN = 0x40210000
NEW = 0x40300000
PARENT = 0x40310000
CAMERA = 0x40450000
PLAYERS = [0x40410000, 0x40420000, 0x40430000, 0x40440000]
ENTITIES = [0x40500000, 0x40510000, 0x40520000, 0x40530000, 0x40540000]
THREAD = 0x40600000
MANAGER = 0x40610000
VT_CUSTOM = 0x40800000
SLOT_A = 0x00700030
SLOT_B = 0x00700034
VT_PROBE, VT_WALL, VT_SCRIPT = 0xB334D8, 0xB33580, 0xB33628

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word, ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def run(entry, size, regions, stubs=(), ecx=OBJ, stack=(), **extra):
    """One scenario with the x87 control word the original runs with."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = [v & 0xFFFFFFFF for v in stub.ret]
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0065F170_light_probe_lifecycle.json", probe_lifecycle_vectors())
    write("0065F1F8_light_probe_update.json", probe_update_vectors())
    write("0065F8B0_triangle_wall_lifecycle.json", wall_lifecycle_vectors())
    write("0065FB4C_triangle_wall_faces.json", wall_face_vectors())
    write("0065FD7C_script_label_trigger.json", script_label_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The light probe.

def probe_globals(colors=(1.5, 2.5, 3.5), blends=(0.25, 0.5, 0.75, 1.0)):
    """The tuning color and blend globals the constructor copies (0x00A9D46C.. and 0x00A9D484..)."""
    cells = {0: colors[0], 4: colors[1], 8: colors[2], 0x18: blends[0], 0x1C: blends[1], 0x20: blends[2], 0x24: blends[3]}
    return 0xA9D46C, blob(0x28, cells, 0)


def probe_ctor_stubs(alloc=NEW):
    """The callees of the probe constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]


def probe_ctor_regions(spawn_word=0x0003, flags=0x1234, colors=(1.5, 2.5, 3.5)):
    """The memory of the probe constructor: the object, the spawn record, the vtable and the globals."""
    return [(NEW, blob(0x100, {8: ("h", flags)})), (SPAWN, blob(0x40, {8: ("h", spawn_word)})), (0xACA350, dword(PARENT)), (0x9C8728, dword(0x00A1B2C3)),
            (VT_PROBE, image(VT_PROBE, 0x40)), probe_globals(colors)]


def probe_lifecycle_vectors():
    """The destructors, the factory and the constructor."""
    vectors = []
    destroy = [Stub(0x0081139C, args=2), Stub(0x007BA1F0, regs=("ecx",))]
    vectors.append(run(0x0065F194, 98, [(OBJ, blob(0x100))], destroy))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x0065F170, 33, [(OBJ, blob(0x100))], destroy + [Stub(0x005C2F74, args=1)], stack=[flags]))
    for alloc in (NEW, 0):
        vectors.append(run(0x0065F6FC, 64, probe_ctor_regions(), probe_ctor_stubs(alloc), stack=[SPAWN]))
    for spawn_word, flags in ((0x0003, 0x1234), (0, 0), (1, 0xFFFF), (0x7FFF, 0x0010), (0x8000, 0x8000), (0xFFFF, 0x0001), (0xFFFE, 0xFFEF)):
        vectors.append(run(0x0065F778, 309, probe_ctor_regions(spawn_word, flags), probe_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    vectors.append(run(0x0065F778, 309, probe_ctor_regions(5, 0x20, colors=(NAN, -0.0, INF)), probe_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    return vectors


def probe_object(cells=None):
    """A probe object: the group word, a position, the range ends, the settings and the transformed vector the update reads."""
    cell = {0x28: ("h", 0x0042), 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234, 0x68: 20000.0, 0x6C: 20000.0, 0x70: 7.0, 0x84: 0x0002_0010, 0x88: 0x0003_4000,
            0x8C: 0x100, 0x94: 0x55, 0x9C: 0x40, 0xC0: 1.0, 0xC4: 2.0, 0xC8: 3.0, 0xCC: 0.0, 0xD0: 1.0, 0xD4: 0.5}
    cell.update(cells or {})
    return OBJ, blob(0x100, cell)


def entity_object(index, group=0x0042, ident=0x0007, position=(10.0, 0.0, 20.0)):
    """A table entity: the group word, the light id word and a position."""
    return ENTITIES[index], blob(0x100, {0x28: ("h", group), 0x1C: ("h", ident), 0x38: position[0], 0x3C: position[1], 0x40: position[2]})


def player_object(index, ident=0x0009):
    """A player record: the light id word and a position."""
    return PLAYERS[index], blob(0x100, {0x1C: ("h", ident), 0x38: 5.0, 0x3C: 0.0, 0x40: 6.0})


def probe_update_regions(obj_cells=None, mode=0, first=0, count=0, table=(), entities=(), camera_pointer=CAMERA, extra=()):
    """The memory of the probe update: the object, the camera, the constants, the globals, the entity table, the entities and the players."""
    regions = [probe_object(obj_cells), (0xA48A54, dword(camera_pointer)), (CAMERA, blob(0x188, {0x178: 5.0, 0x17C: 6.0, 0x180: 7.0})),
               (0x938DF0, image(0x938DF0, 0x10)), (0x938E14, image(0x938E14, 0x38)), probe_globals(), (0xAAFDB8, dword(mode)),
               (0xAAE164, dword(count) + dword(first)), (0xAAD720, b"".join(dword(p) for p in (list(table) + [0] * 8)[:8]))]
    return regions + list(entities) + list(extra)


def probe_update_stubs(camera=(0.0,), sines=(0.0,), lengths=(1.0,), planar=(0.0,), players=(0,), area_missing=(1,), kind14=(0,)):
    """The callees of the probe update."""
    return [Stub(0x0078EA2C, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits(camera)), Stub(0x0082DCBC, regs=("ecx",), st0=True, ret=bits(sines)),
            Stub(0x0082D990, regs=("ecx",)), Stub(0x00830C04, regs=("ecx", "edx")), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x00830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)]), Stub(0x0082EB80, regs=("ecx",)),
            Stub(0x0083173C, regs=("ecx",), st0=True, deref=[("ecx", 12)], ret=bits(lengths)), Stub(0x0082DF08, regs=("ecx",), st0=True, deref=[("ecx", 12)]),
            Stub(0x00807D60, ret=list(area_missing)), Stub(0x007A9180, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits(planar)),
            Stub(0x0068D5A8, args=1, ret=list(players)), Stub(0x00794388, args=2, deref=[((1, None, 0xE4), 28)]), Stub(0x0080A640, ret=list(kind14))]


def probe_update(obj_cells=None, mode=0, first=0, count=0, table=(), entities=(), camera_pointer=CAMERA, extra=(), **stub_args):
    """One run of the probe update."""
    regions = probe_update_regions(obj_cells, mode, first, count, table, entities, camera_pointer, extra)
    return run(0x0065F1F8, 1283, regions, probe_update_stubs(**stub_args))


def probe_update_vectors():
    """The far check, the range ends, the angle step, the direction flip and the two blend loops."""
    vectors = []
    # The far squared range (160000).
    for distance in (0.0, 159999.0, 160000.0, 160001.0, 1e30, INF, -1.0, NAN):
        vectors.append(probe_update({0x8: 0x1234, 0x68: 0.0}, camera=[distance]))
    vectors.append(probe_update({0x8: 0xFFFE}, camera=[170000.0]))
    # The two range ends around the near threshold (10000), with the three sides of each.
    ends = (20000.0, 10000.0, 9999.0, 10000.5, -5.0, NAN, INF)
    for first in ends:
        for second in (20000.0, 5.0):
            vectors.append(probe_update({0x68: first, 0x6C: second}, sines=[0.5], lengths=[0.0]))
    vectors.append(probe_update({0x68: 5.0, 0x6C: NAN}, lengths=[0.0]))
    vectors.append(probe_update({0x68: 20000.0, 0x6C: 5.0, 0x70: 0xFFFFFFFF}, lengths=[0.0]))
    # The settings: the step word, the radius word (high half of +0x84) and the scale word (high half of +0x88).
    for setting, yaw in ((0x0002_0010, 0x0003_4000), (0, 0), (0x0000_0000, 0xFFFF_0000), (0xFFFF_FFFF, 0x7FFF_FFFF), (0x8000_8000, 0x8000_0000), (0x0001_FFFF, 0x0100_0001)):
        for ends_pair in ((20000.0, 20000.0), (5.0, 20000.0)):
            vectors.append(probe_update({0x84: setting, 0x88: yaw, 0x68: ends_pair[0], 0x6C: ends_pair[1]}, sines=[0.25], lengths=[0.0]))
    # The angle step: the sine scale and its truncation.
    for sine in (0.0, 1.0, -0.5, 0.123456789, 1e10, -1e10, NAN, 3e-39):
        vectors.append(probe_update({0x68: 5.0, 0x6C: 20000.0, 0x9C: 0xFFFFFFF0}, sines=[sine], lengths=[0.0]))
    for counter in (0x7FFFFFFF, 0xFFFFFFFF):
        vectors.append(probe_update({0x68: 20000.0, 0x6C: 20000.0, 0x8C: counter, 0x94: 0x7FFFFFFF}, lengths=[0.0]))
        vectors.append(probe_update({0x68: 5.0, 0x6C: 20000.0, 0x8C: 0x3000, 0x94: 0x80000000, 0x9C: counter}, sines=[0.75], lengths=[0.0]))
    for turn in (1, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
        vectors.append(probe_update({0x68: 5.0, 0x6C: 5.0, 0x94: turn, 0x8C: 0xFFFFF000}, lengths=[0.0]))
    # The direction: the length against zero, the normalization and the flip rules.
    for length in (0.0, 1.0, NAN):
        for mode, missing in ((0, [1]), (1, [0]), (1, [1]), (2, [0xFFFFFFFF]), (0xFFFFFFFF, [0])):
            vectors.append(probe_update({0x68: 5.0, 0x6C: 5.0}, mode=mode, lengths=[length], area_missing=missing))
    for kept in (0x7FC00001, 0xFFC00001, 0x80000000, 0x3F800000, 0x00000001):
        vectors.append(probe_update({0x68: 5.0, 0x6C: 5.0, 0xD4: kept}, mode=0, lengths=[1.0]))
    # The blend loops: radius zero returns before them.
    vectors.append(probe_update({0x84: 0x0000_0010}, lengths=[1.0], players=[PLAYERS[0]], planar=[1.0], count=2, first=0, table=[ENTITIES[0], ENTITIES[1]],
                                entities=[entity_object(0), entity_object(1)], extra=[player_object(0)]))
    # Entities: null slots, group mismatches, ranges, and the entity count and first index.
    radius_cells = {0x84: 0x0002_0010, 0x88: 0x0003_4000}
    tables = ([ENTITIES[0]], [0, ENTITIES[1]], [ENTITIES[0], ENTITIES[1], ENTITIES[2], ENTITIES[3]])
    for table in tables:
        for planar in ([0.0], [100.0], [100.01], [NAN], [0.001, 99.0, 150.0]):
            entities = [entity_object(0, ident=0x11), entity_object(1, group=0x0043, ident=0x12), entity_object(2, ident=0x13), entity_object(3, ident=0xFFFF)]
            vectors.append(probe_update(radius_cells, lengths=[1.0], planar=planar, count=len(table), first=0, table=table, entities=entities))
    for first, count in ((1, 1), (2, 2), (0, 0), (3, 1)):
        entities = [entity_object(0, ident=0x21), entity_object(1, ident=0x22), entity_object(2, ident=0x23), entity_object(3, ident=0x24), entity_object(4, ident=0x25)]
        vectors.append(probe_update(radius_cells, lengths=[1.0], planar=[10.0], count=count, first=first, table=ENTITIES, entities=entities))
    # The blend values: scale words around one, radius words, and the start and end values.
    for yaw in (0x0000_0000, 0x0005_0000, 0xFFFB_0000, 0x7FFF_0000):
        for planar in (0.0, 20.0, 101.0):
            entities = [entity_object(0, ident=0x31)]
            vectors.append(probe_update({0x84: 0x0002_0010, 0x88: yaw}, lengths=[1.0], planar=[planar], count=1, table=[ENTITIES[0]], entities=entities))
    for cells in ({0xC0: NAN}, {0xC4: INF, 0xB0: 0}, {0xC8: -0.0, 0x70: 0.0}, {0xD0: 1e30, 0xCC: -1e30}, {0xD4: NAN}):
        full = dict(radius_cells)
        full.update(cells)
        vectors.append(probe_update(full, lengths=[1.0], planar=[30.0], count=1, table=[ENTITIES[0]], entities=[entity_object(0, ident=0x41)]))
    # Players: every slot present or absent, ranges and the area kind.
    players_all = [player_object(0, 0x51), player_object(1, 0x52), player_object(2, 0x53), player_object(3, 0x54)]
    for slots in ([0, 0, 0, 0], [0, PLAYERS[1], 0, PLAYERS[3]], list(PLAYERS)):
        for planar in ([5.0] * 4, [500.0] * 4, [5.0, 500.0, 100.0, NAN], [100.0, 0.0, 99.99, 100.01]):
            for kind in ([0], [1], [0xFFFFFFFF], [0, 5, 0, 0]):
                if kind != [0] and planar != [5.0] * 4:
                    continue
                vectors.append(probe_update(radius_cells, lengths=[1.0], planar=planar, players=slots, kind14=kind, extra=players_all))
    # Entities and players together, with the loop bound read again after each call.
    vectors.append(probe_update(radius_cells, lengths=[1.0], planar=[10.0, 20.0, 30.0, 40.0], players=[PLAYERS[1], 0, PLAYERS[2], 0], count=2, table=[ENTITIES[0], ENTITIES[2]],
                                entities=[entity_object(0, ident=0x61), entity_object(2, ident=0x62)], extra=players_all))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The triangle wall.

def wall_ctor_stubs(alloc=NEW):
    """The callees of the wall constructor and factory: the base constructor, the spawn slot, the registry, and the matrix and transform calls."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x007B4B48, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x007A7B30, regs=("ecx",), args=1, pop=4)] + wall_geometry_stubs()


def wall_geometry_stubs():
    """The callees of the face builder."""
    return [Stub(0x0082D990, regs=("ecx",)), Stub(0x008316B4, regs=("ecx",), deref=[("edx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x00830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)]), Stub(0x0082EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)]), Stub(0x0082DA80)]


def corner_cells(seed=1.0):
    """The eight transformed corner points at +0x1F4, distinct per corner."""
    cells = {}
    for index in range(24):
        cells[0x1F4 + 4 * index] = seed * (index * 1.25 - 7.0)
    return cells


def wall_cells(kind=0, flags=0, scale_a=4.0, scale_b=6.0, height=0x40A00000, extra=None):
    """A wall object: position, yaw, the two scales, the height word, the kind and flag words and the corner points."""
    cells = {0x30: 0x00000100, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234, 0x68: scale_a, 0x6C: height, 0x70: scale_b, 0x84: kind, 0x88: flags}
    cells.update(corner_cells())
    cells.update(extra or {})
    return cells


def wall_tables():
    """The direction table, the corner index table, the surface flag table and the type name global the wall reads."""
    return [(0x9C8740, image(0x9C8740, 0xA0)), (0x9FF9A8, dword(0x00D1E2F3)), (VT_WALL, image(VT_WALL, 0x40)), (0x938E14, image(0x938E14, 0x38))]


def wall_lifecycle_vectors():
    """The tuning initializer, the destructors, the surface flags, the factory and the constructor."""
    vectors = [run(0x0065F8B0, 31, [(0xA8FA0C, blob(0x10, {0: 0x11111111, 4: 0x22222222, 8: 0x33333333, 0xC: 0x44444444}))])]
    destroy = [Stub(0x007A7BC8, regs=("ecx",), args=1, pop=4), Stub(0x007B4AEC, regs=("ecx",))]
    for manager in (0, MANAGER):
        vectors.append(run(0x0065F8F4, 105, [(OBJ, blob(0x100)), (0xAAB3F0, dword(manager))], destroy))
        for flags in (0, 1, 2, 3, 0xFFFFFFFE):
            if manager == 0 and flags not in (0, 1):
                continue
            vectors.append(run(0x0065F8D0, 33, [(OBJ, blob(0x100)), (0xAAB3F0, dword(manager))], destroy + [Stub(0x005C2F74, args=1)], stack=[flags]))
    for kind in (0, 1, 2, 5, 6, 7, 0x80000000, 0xFFFFFFFF, 3, 4):
        for flags in (0, 5, 0x40000000, 0xFFFFFFFF, 0x1234):
            if kind not in (0, 1, 6, 0xFFFFFFFF) and flags not in (0, 5):
                continue
            vectors.append(run(0x0065FB08, 66, [(OBJ, blob(0x100, {0x84: kind, 0x88: flags})), (0x9C8740, image(0x9C8740, 0xA0))], ecx=OBJ))
    for alloc in (NEW, 0):
        regions = [(NEW, blob(0x254, wall_cells())), (SPAWN, blob(0x40)), (0xAAB3F0, dword(MANAGER))] + wall_tables()
        vectors.append(run(0x0065F960, 130, regions, wall_ctor_stubs(alloc), stack=[SPAWN]))
    cases = ((0, 0, 4.0, 6.0), (1, 5, 4.0, 6.0), (2, 0x40000000, 0.0, 0.0), (3, 0, -4.0, 6.0), (5, 7, 1e10, 1e-10), (6, 0, 4.0, 6.0), (0xFFFFFFFF, 9, 4.0, 6.0),
             (4, 0, float("inf"), 2.0), (0, 1, NAN, 6.0), (1, 0, 3e38, 3e38), (0x80000000, 0, 4.0, NAN))
    for kind, flags, scale_a, scale_b in cases:
        for manager in (MANAGER, 0):
            if manager == 0 and kind not in (0, 1):
                continue
            regions = [(NEW, blob(0x254, wall_cells(kind, flags, scale_a, scale_b))), (SPAWN, blob(0x40)), (0xAAB3F0, dword(manager))] + wall_tables()
            vectors.append(run(0x0065F9E4, 292, regions, wall_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    return vectors


def wall_face_vectors():
    """The face builder alone: scales, the raw height word, the yaw and the stored flag word."""
    vectors = []
    cases = ((4.0, 6.0, 0x40A00000, 0x1234, 0x40000001), (0.0, 0.0, 0, 0, 0), (-4.0, 2.5, 0xBF800000, 0xFFFFFFFF, 0xFFFFFFFF), (1e20, 1e-20, 0x7F800000, 0x8000, 0x12345678),
             (NAN, 3.0, SNAN, 0x7FFFFFFF, 0x0000FFFF), (3e38, 3e38, NAN, 0x10000, 0xFFFF0000), (3e-39, 5.0, 0x80000000, 1, 0x40000002), (INF, 7.0, 0x3F800000, 2, 3))
    for scale_a, scale_b, height, yaw, flags in cases:
        cells = wall_cells(0, flags, scale_a, scale_b, height, {0x60: yaw})
        vectors.append(run(0x0065FB4C, 560, [(OBJ, blob(0x254, cells))] + wall_tables(), wall_geometry_stubs()))
    for seed in (0.0, -2.0, 1e30, NAN):
        cells = wall_cells(0, 0x40000001)
        cells.update(corner_cells(seed) if seed == seed else {0x1F4 + 4 * i: NAN if i % 5 == 0 else float(i) for i in range(24)})
        vectors.append(run(0x0065FB4C, 560, [(OBJ, blob(0x254, cells))] + wall_tables(), wall_geometry_stubs()))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The script label trigger.

def script_ctor_stubs():
    """The callees of the script label constructor."""
    return [Stub(0x007B4B48, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]


def script_ctor_regions(label=0x1357, kind=1):
    """The memory of the script label constructor."""
    return [(NEW, blob(0x100, {0x84: label, 0x8C: kind, 0xAC: 0x77, 0xB0: 0x88})), (SPAWN, blob(0x40)), (0x9C87E0, dword(0x00C3D4E5)), (VT_SCRIPT, image(VT_SCRIPT, 0x40))]


def script_update_vector(label=0x1357, kind=0, thread=0, started=0, holder_a=0x40700000, holder_b=0x40710000, alloc=THREAD):
    """One run of the script label update."""
    regions = [(OBJ, blob(0x100, {0xAC: thread, 0xB0: started, 0xB4: label, 0xB8: kind})), (0xA95AA4, dword(holder_b) + dword(holder_a)), (0xACA384, dword(0x40720000))]
    stubs = [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x006BC800, regs=("ecx",), args=2, pop=8), Stub(0x008172D4, regs=("ecx",), args=1, pop=4)]
    return run(0x0065FF5C, 264, regions, stubs, stack=[0x12345678])


def script_label_vectors():
    """The destructors, the live check, the constructor, the dispatch, the state print and the update."""
    vectors = []
    destroy = [Stub(0x007B4AEC, regs=("ecx",))]
    vectors.append(run(0x0065FDA0, 77, [(OBJ, blob(0x100))], destroy))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE):
        vectors.append(run(0x0065FD7C, 33, [(OBJ, blob(0x100))], destroy + [Stub(0x005C2F74, args=1)], stack=[flags]))
    for thread, live in ((0, 1), (THREAD, 1), (THREAD, 0), (THREAD, 0xFFFFFFFF), (THREAD, 5)):
        vectors.append(run(0x0065FDF0, 38, [(OBJ, blob(0x100, {0xAC: thread, 0xB0: 1}))], [Stub(0x008173B4, regs=("ecx",), ret=live)]))
    for label, kind in ((0x1357, 1), (0, 0), (5, 0xFFFFFFFF), (0xFFFFFFFF, 0x7FFFFFFF), (7, 0x80000000), (1, 2), (2, 0xFFFFFFFE), (3, 5)):
        vectors.append(run(0x0065FE18, 181, script_ctor_regions(label, kind), script_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    # The dispatch: the started flag selects the vtable slot; slot 0x34 runs the real live check.
    vt = (VT_CUSTOM, blob(0x80, {0x30: SLOT_A, 0x34: 0x0065FDF0}, 0))
    for started in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        for thread in (0, THREAD):
            if started not in (0, 1) and thread:
                continue
            regions = [(OBJ, blob(0x100, {0: VT_CUSTOM, 0xAC: thread, 0xB0: started})), vt]
            stubs = [Stub(SLOT_A, regs=("ecx",)), Stub(0x008173B4, regs=("ecx",), ret=[0])]
            vectors.append(run(0x0065FED0, 27, regions, stubs))
    vectors.append(run(0x0065FED0, 27, [(OBJ, blob(0x100, {0: VT_SCRIPT, 0xB0: 0})), (VT_SCRIPT, image(VT_SCRIPT, 0x40))], [Stub(0x0061CDB0, regs=("ecx",))]))
    # The state print: the clamp of the kind.
    for label, kind in ((0x1357, 0), (0x1357, 1), (0, 5), (0xFFFFFFFF, 0xFFFFFFFF), (9, 0x7FFFFFFF), (9, 0x80000000), (9, 2), (9, 0xFFFFFFFE)):
        vectors.append(run(0x0065FEEC, 111, [(OBJ, blob(0x100, {0x84: label, 0x8C: kind, 0xB4: 0x99, 0xB8: 0x98}))], [Stub(0x0061CDB0, args=3)]))
    # The update: every early return, the holder choice and the thread allocation.
    vectors.append(script_update_vector(label=0))
    for kind in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        vectors.append(script_update_vector(kind=kind))
    vectors.append(script_update_vector(kind=0, started=1))
    vectors.append(script_update_vector(kind=1, started=0xFFFFFFFF))
    vectors.append(script_update_vector(kind=0, thread=THREAD))
    vectors.append(script_update_vector(kind=1, thread=THREAD, started=1))
    vectors.append(script_update_vector(kind=0, holder_a=0))
    vectors.append(script_update_vector(kind=1, holder_b=0))
    vectors.append(script_update_vector(kind=0, alloc=0))
    vectors.append(script_update_vector(kind=1, alloc=0))
    vectors.append(script_update_vector(label=0xFFFFFFFF, kind=1))
    return vectors
