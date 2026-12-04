"""Batch 232, tag cl: 0x006703C4..0x0067137F, the scene decoration fade objects: the hover drift draw object (vtable 0x00B35BB0), the area twelve fade object (0x00B35C80), the area five fade
object (0x00B35D50), the model segment cycle object (0x00B35DF8) and the shared area/texture list helpers (0x00670FB8..0x00671040, 0x00671240).

The callees outside the range are logging stubs; the in-range functions run for real in the fixture (an in-range callee is never stubbed). The floating point constants the fades read are given as
regions copied from the image. The vtable slot calls (0x007BA33C slot 5, 0x007BA468 slot 9) are stubbed at their real addresses and found through the vtable regions. The segment table loader at 0x005B9780
writes its count through the second argument; the vector keeps that count under "count5B9780".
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
SPAWN = 0x40300000
MODEL = 0x40400000
TABLE = 0x40410000
RECORD = 0x40500000
ENTRIES = 0x40600000
RECORDS = 0x40610000
SINGLETON = 0x40620000
BLOCKS = 0x40630000
GLOBALS = 0xA8FDA0
G_A_MODEL, G_B_LIST, G_B_MODEL, G_C_LIST, G_C_MODEL = 0xA8FDA8, 0xA8FDBC, 0xA8FDC0, 0xA8FDCC, 0xA8FDD0
G_SEGMENT_LIST, G_SINGLETON, G_FLAGS, G_LIST = 0xA8FDDC, 0xA8FDE0, 0xA8FDE4, 0xA8FDE8
G_AREA, G_PARENT, G_TIMER = 0xAAB210, 0xACA350, 0xA9C4EC
PARENT = 0x40800000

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
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word, ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def glob(cells=None):
    """The global block 0x00A8FDA0..0x00A8FDEF."""
    return (GLOBALS, blob(0x50, {address - GLOBALS: value for address, value in (cells or {}).items()}))


def area(value):
    """The area number global."""
    return (G_AREA, blob(4, {0: value}))


def constants_a():
    """The hover drift fade and random constants."""
    return [(0x939FC8, image(0x939FC8, 0x28))]


def constants_b():
    """The area twelve fade constants and its vtable."""
    return [(0x93A0E0, image(0x93A0E0, 0x10)), (0xB35C80, image(0xB35C80, 0x30)), (0x9C96D8, image(0x9C96D8, 4))]


def constants_c():
    """The area five fade constants and its vtable."""
    return [(0x93A130, image(0x93A130, 0x10)), (0xB35D50, image(0xB35D50, 0x30)), (0x9C96F4, image(0x9C96F4, 4))]


def parent_region():
    """The parent global the factories pass on."""
    return (G_PARENT, blob(4, {0: PARENT}))


def model_regions(entry_value=0x1234):
    """A shared model object whose entry table's +8 dword is entry_value."""
    return [(MODEL, blob(0x440, {0x42C: TABLE})), (TABLE, blob(0x20, {8: entry_value}))]


def flag_regions(flags):
    """The flag record global and the record (None: no record)."""
    if flags is None:
        return [], 0
    return [(RECORD, blob(0x40, {0x1C: flags}))], RECORD


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("006703C4_hover_drift_draw_object.json", hover_drift_vectors())
    write("00670800_area_twelve_fade_object.json", area_twelve_vectors())
    write("00670B3C_area_five_fade_object.json", area_five_vectors())
    write("00670ED4_model_segment_cycle_object.json", segment_cycle_vectors())
    write("00670FB8_scene_area_state.json", area_state_vectors())


ALPHAS_RAISE = (0.0, 0.5, 0.9, 0x3F666667, 1.0, NAN, INF, -0.25, 0x3F800001)
ALPHAS_LOWER = (0.5, 0.1, 0x3DCCCCCE, 0.0, -0.5, NAN, 1.0, 0x3DCCCCCC)
ALPHA_VALUES = (0.0, 0.5, 1.0, 0.25, NAN)


# ----------------------------------------------------------------------------------------------------------------------
# The hover drift draw object (vtable 0x00B35BB0).

def hover_object(state=0, alpha=1.0, **cells):
    """The object record: vtable, position, rotation, model fields and the fade."""
    base = {0: 0xB35BB0, 4: 0x11111111, 0x34: 0x22222222, 0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0x60: 0x4000, 0x90: state, 0x94: alpha,
            0xB0: 0.75, 0xC4: 0xC4C4C4C4, 0xC8: 0xC8C8C8C8}
    base.update(cells)
    return (OBJ, blob(0xE0, base))


def hover_stubs(view=1, ret_part=0x77, entry_first=(0x1111,), entry_second=(0x2222,), rand=(0x1234,), alloc=0):
    """Every callee of the hover drift functions outside the range."""
    return [Stub(0x7BA278, regs=("ecx",), args=1, pop=4), Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=[view]),
            Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=list(entry_first)), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=list(entry_second)),
            Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=[ret_part]), Stub(0x8587A5, ret=list(rand)), Stub(0x5CABA4, args=1, ret=[alloc]),
            Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x82E9E4, regs=("ecx", "edx")),
            Stub(0x82FA0C, regs=("ecx",), args=3, pop=0xC), Stub(0x82DA80), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x829CC8, regs=("ecx",)),
            Stub(0x8581C5, args=1, ret=[alloc]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]


def hover_regions(obj, flags=None, model=0x40400000, area_value=1, spawn=None):
    """The memory the hover drift functions read: globals, constants, the object and the optional spawn record."""
    records, pointer = flag_regions(flags)
    regions = [obj, glob({G_A_MODEL: model, G_FLAGS: pointer}), area(area_value), parent_region(), (0x9C96BC, image(0x9C96BC, 4))] + records + constants_a()
    regions.append((0xB35BB0, image(0xB35BB0, 0x30)))
    if spawn is not None:
        regions.append(spawn)
    return regions


def spawn_record(extra=None):
    """A spawn record with distinct dwords in +0x0C..+0x30."""
    cells = {0x0C: 0x3F800000, 0x10: 0x40000000, 0x14: 0xC0400000, 0x18: 0x1A1A1A1A, 0x1C: 0x2B2B2B2B, 0x20: 0x3C3C3C3C, 0x24: 0x4D4D4D4D, 0x28: 0x5E5E5E5E,
             0x2C: 0x6F6F6F6F, 0x30: 0}
    cells.update(extra or {})
    return (SPAWN, blob(0x40, cells))


def hover_drift_vectors():
    """0x006703C4, 0x00670478, 0x006704B0, 0x00670518, 0x00670594, 0x00670774, 0x006706D0 and 0x006706F0."""
    vectors = []
    for flags in (None, 0, 4, 2, 6, 0xFFFFFFFF, 0xFFFFFFFB):
        vectors.append(run(0x6703C4, 178, hover_regions(hover_object(0, 0.25), flags), ecx=OBJ))
    for alpha in ALPHAS_RAISE:
        vectors.append(run(0x6703C4, 178, hover_regions(hover_object(2, alpha), 2), ecx=OBJ))
    for alpha in ALPHAS_LOWER:
        vectors.append(run(0x6703C4, 178, hover_regions(hover_object(1, alpha), 4), ecx=OBJ))
    for state, flags in ((3, None), (3, 0), (3, 2), (3, 6), (4, 2), (0xFFFFFFFF, 0), (0x80000000, 0xFFFFFFFF)):
        vectors.append(run(0x6703C4, 178, hover_regions(hover_object(state, 0.5), flags), ecx=OBJ))

    for view, state, alpha in ((0, 3, 1.0), (1, 0, 0.5), (1, 3, 1.0), (1, 1, 0.5), (1, 2, 0.25), (1, 2, NAN), (0, 0, 0.5)):
        vectors.append(run(0x670478, 56, hover_regions(hover_object(state, alpha)), hover_stubs(view=view), ecx=OBJ))
    for state, alpha in ((3, 1.0), (0, 0.5), (1, 0.25), (2, NAN), (5, 0.0)):
        vectors.append(run(0x6704B0, 104, hover_regions(hover_object(state, alpha)), hover_stubs(), ecx=OBJ))

    for alloc, area_value, positive in ((OBJ, 1, 0), (OBJ, 2, 5), (OBJ, 0, 0x7FFFFFFF), (OBJ, 13, 0x80000000), (OBJ, 6, 0xFFFFFFFF), (OBJ, 14, 1), (0, 3, 1)):
        regions = hover_regions(hover_object(7, 7), None, area_value=area_value, spawn=spawn_record({0x30: positive}))
        vectors.append(run(0x670518, 0x7C, regions, hover_stubs(alloc=alloc, entry_first=(0xA1, 0xA2), entry_second=(0xB1, 0xB2)), stack=[SPAWN]))
    for area_value, positive in ((1, 0), (2, 1), (4, 0xFFFFFFFE), (6, 9), (13, 0)):
        regions = hover_regions(hover_object(7, 7), 2, area_value=area_value, spawn=spawn_record({0x30: positive}))
        vectors.append(run(0x670594, 315, regions, hover_stubs(), ecx=OBJ, stack=[PARENT, SPAWN]))
    for rand in (0, 1, 0x7FFF, 0x12345, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x670774, 140, hover_regions(hover_object(0, 1.0)), hover_stubs(rand=(rand,)), ecx=OBJ))

    for alloc in (OBJ, 0):
        for model in (0, 0x55550000):
            vectors.append(run(0x6706F0, 131, hover_regions(hover_object(0, 1.0), model=model), hover_stubs(alloc=alloc)))
    for model in (0, 0x40400000):
        vectors.append(run(0x6706D0, 30, hover_regions(hover_object(0, 1.0), model=model), hover_stubs()))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The area twelve fade object (vtable 0x00B35C80) and the area five fade object (vtable 0x00B35D50).

def fade_object(vtable, state, alpha, **cells):
    """The fade object record: vtable, position, rotation, texture list, model node and the state at +0xC8."""
    base = {0: vtable, 4: 0x11111111, 0x24: 0x24242424, 0x34: 0x34343434, 0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0x60: 0x2000, 0xC0: 0x43480000, 0xC4: 0x41200000,
            0xC8: state, 0xCC: alpha}
    base.update(cells)
    return (OBJ, blob(0xE0, base))


def fade_stubs(view=1, alloc=0, display=0):
    """Every callee of the fade object functions outside the range."""
    return [Stub(0x6131F4, regs=("ecx",)), Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=[view]), Stub(0x4F7C84, ret=[display]), Stub(0x5CABA4, args=1, ret=[alloc]),
            Stub(0x5C2F74, args=1), Stub(0x8581C5, args=1, ret=[alloc]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
            Stub(0x82DBAC), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
            Stub(0x82FA0C, regs=("ecx",), args=3, pop=0xC), Stub(0x831758, regs=("ecx",)), Stub(0x82DA80), Stub(0x82DAB0)]


def fade_regions(obj, constants, model_global, list_global, area_value, model=MODEL, list_value=0x61616161, texture_list=0x0A0A0A0A, spawn=None):
    """The memory the fade object functions read."""
    regions = [obj, glob({model_global: model, list_global: list_value, G_LIST: texture_list}), area(area_value), parent_region()] + constants + model_regions()
    if spawn is not None:
        regions.append(spawn)
    return regions


def fade_vectors(vtable, constants, wanted, model_global, list_global, base, update_size, ctor, ctor_size, factory, factory_size, delete, destroy, release, release_size, shared, shared_size, also=()):
    """The vectors the two fade objects share (the state machine, the constructors, the factories and the shared model loader)."""
    vectors = []
    others = [0, 1, 3, 5, 12, 13, 14, 2, 6]
    others = [value for value in others if value != wanted]
    updates = lambda state, alpha, area_value: run(base, update_size, fade_regions(fade_object(vtable, state, alpha), constants, model_global, list_global, area_value),
                                                   fade_stubs(), ecx=OBJ)
    for area_value in [wanted] + others[:4] + list(also):
        vectors.append(updates(0, 0.25, area_value))
    for alpha in ALPHAS_RAISE:
        vectors.append(updates(2, alpha, others[0]))
    vectors.append(updates(2, 0.9, wanted))
    for alpha in ALPHAS_LOWER:
        vectors.append(updates(1, alpha, wanted))
    for state in (3, 4, 0xFFFFFFFF):
        for area_value in (wanted, others[1]):
            vectors.append(updates(state, 0.5, area_value))

    for flags in (0, 1, 2, 3):
        vectors.append(run(delete, 33, [fade_object(vtable, 0, 0.0)], fade_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(destroy, 77, [fade_object(vtable, 0, 0.0)], fade_stubs(), ecx=OBJ))

    for area_value in [wanted] + others[:3] + list(also):
        regions = fade_regions(fade_object(vtable, 9, 9.0), constants, model_global, list_global, area_value, spawn=spawn_blob())
        vectors.append(run(ctor, ctor_size, regions, fade_stubs(), ecx=OBJ, stack=[PARENT, SPAWN]))
    for alloc, area_value in ((OBJ, wanted), (OBJ, others[0]), (0, wanted)):
        regions = fade_regions(fade_object(vtable, 9, 9.0), constants, model_global, list_global, area_value, spawn=spawn_blob())
        vectors.append(run(factory, factory_size, regions, fade_stubs(alloc=alloc), stack=[SPAWN]))

    for model in (0, OBJ):
        regions = fade_regions(fade_object(vtable, 9, 9.0), constants, model_global, list_global, 1, model=model)
        vectors.append(run(release, release_size, regions, fade_stubs()))
    for alloc in (OBJ, 0):
        for texture_list in (0, 0x0A0A0A0A):
            regions = fade_regions(fade_object(vtable, 9, 9.0), constants, model_global, list_global, 1, texture_list=texture_list)
            vectors.append(run(shared, shared_size, regions, fade_stubs(alloc=alloc)))
    return vectors


def spawn_blob():
    """A spawn record the constructors hand to the vtable function (it is only passed on)."""
    return (SPAWN, blob(0x40))


def area_twelve_vectors():
    """0x00670800, 0x00670824, 0x00670874, 0x00670894, 0x00670910, 0x006709D0, 0x00670A90 and 0x00670AA8."""
    vectors = fade_vectors(0xB35C80, constants_b(), 12, G_B_MODEL, G_B_LIST, 0x6709D0, 189, 0x670910, 189, 0x670894, 0x7C, 0x670800, 0x670824, 0x670874, 30, 0x670AA8, 148, also=(13,))
    for area_value in (0, 1, 2, 3, 4, 5, 6, 7, 11, 12, 13, 14, 15, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x670A90, 22, [area(area_value)], ecx=OBJ))
    return vectors


def area_five_vectors():
    """0x00670B3C, 0x00670B60, 0x00670BB0, 0x00670BD0, 0x00670C4C, 0x00670D08, 0x00670DBC and 0x00670E40."""
    vectors = fade_vectors(0xB35D50, constants_c(), 5, G_C_MODEL, G_C_LIST, 0x670D08, 180, 0x670C4C, 186, 0x670BD0, 0x7C, 0x670B3C, 0x670B60, 0x670BB0, 30, 0x670E40, 148)
    for view, state, alpha, list_value in ((1, 0, 0.5, 0x61616161), (1, 3, 1.0, 0), (0, 3, 1.0, 0x61616161), (1, 3, 1.0, 0x61616161), (1, 1, 0.5, 0x61616161),
                                           (1, 2, 0.25, 0x61616161), (1, 2, NAN, 0x61616161), (1, 7, 1.0, 0x61616161), (0, 0, 0.5, 0)):
        regions = fade_regions(fade_object(0xB35D50, state, alpha), constants_c(), G_C_MODEL, G_C_LIST, 5, list_value=list_value)
        vectors.append(run(0x670DBC, 132, regions, fade_stubs(view=view), ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The model segment cycle object (vtable 0x00B35DF8).

ENTRY_SIZE = 0x6C


def segment_entry(frame=0, value=0, frames=0, divisor=1, records=0, block=0, seed=0xEE):
    """One 0x6C byte segment entry: slot flag (+0x60), frame byte (+0x61), record count (+0x62), divisor (+0x64), records (+0x68)."""
    return blob(ENTRY_SIZE, {0x60: ("b", frame), 0x61: ("b", value), 0x62: ("h", frames), 0x64: divisor, 0x68: records or block}, seed)


def segment_object(count, entries=ENTRIES, **cells):
    """The segment cycle object: vtable, entry count (+0x1C) and entry array (+0x20)."""
    base = {0: 0xB35DF8, 4: 0x11111111, 0x1C: count, 0x20: entries}
    base.update(cells)
    return (OBJ, blob(0x40, base))


def records_region(pairs):
    """The frame records: (value word, threshold word) pairs."""
    data = b"".join(struct.pack("<HH", value & 0xFFFF, threshold & 0xFFFF) for value, threshold in pairs)
    return (RECORDS, data + bytes(8))


def segment_stubs(table=0x40700000, count=3, alloc=OBJ):
    """Every callee of the segment cycle functions outside the range."""
    return [Stub(0x857E98, args=1), Stub(0x8171E8, regs=("ecx",)), Stub(0x5C2F74, args=1), Stub(0x82DBAC), Stub(0x7A9044), Stub(0x82D7B0), Stub(0x829CC8, regs=("ecx",)),
            Stub(0x829D68, regs=("ecx",), ret=[1]), Stub(0x82B2F0, args=3), Stub(0x82DA80), Stub(0x82DAB0), Stub(0x5CABA4, args=1, ret=[alloc]),
            Stub(0x8193CC, regs=("ecx",), args=1, pop=4), Stub(0x5B9780, args=2, ret=[table], writes=[(1, count)]), Stub(0x671384, regs=("ecx",), args=2, pop=8),
            Stub(0x82E960, args=1)]


def segment_globals(list_value=0x0A0A0A0A, singleton=0, timer=0):
    """The global block with the segment texture list and the singleton, plus the timer."""
    return [glob({G_SEGMENT_LIST: list_value, G_SINGLETON: singleton}), (G_TIMER, blob(4, {0: timer}))]


def segment_cycle_vectors():
    """0x00670ED4, 0x00671050, 0x006711B8, 0x00671268 and 0x006712F0."""
    vectors = []
    positions = (0x93A260, image(0x93A260, 0xA0))

    # The deleting destructor.
    block = lambda k: BLOCKS + 0x100 * k
    entries = lambda blocks: b"".join(segment_entry(block=value) for value in blocks)
    for flags in (0, 1, 3, 2):
        regions = [segment_object(3), (ENTRIES, entries([block(1), 0, block(3)])), (SINGLETON, blob(0x10, {8: ("h", 0x0004)}))] + segment_globals(singleton=SINGLETON)
        vectors.append(run(0x670ED4, 228, regions, segment_stubs(), ecx=OBJ, stack=[flags]))
    for count, blocks in ((0, []), (-2, [block(1)]), (1, [0]), (2, [0, 0]), (1, [block(1)])):
        regions = [segment_object(count), (ENTRIES, entries(blocks) or bytes(0x10))] + segment_globals()
        vectors.append(run(0x670ED4, 228, regions, segment_stubs(), ecx=OBJ, stack=[1]))
    vectors.append(run(0x670ED4, 228, [segment_object(2, entries=0)] + segment_globals(singleton=SINGLETON) + [(SINGLETON, blob(0x10, {8: ("h", 0xFFFE)}))], segment_stubs(), ecx=OBJ, stack=[1]))
    vectors.append(run(0x670ED4, 228, [segment_object(2, entries=0)] + segment_globals(), segment_stubs(), ecx=OBJ, stack=[0]))

    # The update slot.
    def update(count, entry_blobs, pairs, timer=0, entries=ENTRIES):
        regions = [segment_object(count, entries), (ENTRIES, b"".join(entry_blobs) or bytes(0x10)), records_region(pairs), positions] + segment_globals(timer=timer)
        return run(0x671050, 358, regions, [], ecx=OBJ)

    base_pairs = [(1, 3), (14, 6)]
    for timer, divisor in ((5, 10), (2, 10), (9, 10), (15, 10), (0, 1), (0xFFFFFFFF, 7), (6, 6), (3, 0xFFFFFFFF)):
        for old in (0, 14, 1):
            vectors.append(update(1, [segment_entry(frame=1, value=old, frames=2, divisor=divisor, records=RECORDS)], base_pairs, timer))
    value_cases = (3, 13, 0xF3, 127, 0x80, 0x29, 8, 9, 20, 0xFF, 0x7E, 89, 0xB0)
    for value in value_cases:
        vectors.append(update(1, [segment_entry(frame=0, value=3, frames=3, divisor=100, records=RECORDS)], [(value, 0x8000), (0, 0), (0x55, 0)], 4))
    vectors.append(update(1, [segment_entry(frame=1, value=9, frames=3, divisor=100, records=RECORDS)], [(5, 0x8000), (7, 0x0008), (9, 0x0004)], 6))
    for frames in (0, 1, 0xFFFF, 0x8000):
        vectors.append(update(1, [segment_entry(frame=1, value=5, frames=frames, divisor=10, records=RECORDS)], base_pairs, 1))
    vectors.append(update(3, [segment_entry(frame=1, value=0, frames=2, divisor=10, records=RECORDS), segment_entry(frame=0, value=1, frames=1, divisor=3, records=RECORDS),
                              segment_entry(frame=1, value=21, frames=2, divisor=9, records=RECORDS)], [(5, 4), (22, 8)], 7))
    vectors.append(update(0, [segment_entry(frame=1, value=0, frames=2, divisor=10, records=RECORDS)], base_pairs, 5))
    vectors.append(update(-1, [segment_entry(frame=1, value=0, frames=2, divisor=10, records=RECORDS)], base_pairs, 5))
    vectors.append(run(0x671050, 358, [segment_object(2, 0)] + segment_globals(), [], ecx=OBJ))

    # The draw slot.
    for list_value, count, slots in ((0, 2, (1, 2)), (0x0A0A0A0A, 0, ()), (0x0A0A0A0A, -1, ()), (0x0A0A0A0A, 1, (3,)), (0x0A0A0A0A, 3, (0, 0xFF, 0x7F)), (0x0A0A0A0A, 2, (0x80, 5))):
        regions = [segment_object(count), (ENTRIES, b"".join(segment_entry(frame=slot) for slot in slots) or bytes(0x10))] + segment_globals(list_value=list_value)
        vectors.append(run(0x6711B8, 133, regions, segment_stubs(), ecx=OBJ))

    # The factory and the constructor.
    for existing, alloc, table, count in ((0, OBJ, 0x40700000, 3), (SINGLETON, OBJ, 0x40700000, 3), (0, 0, 0x40700000, 3), (0, OBJ, 0, 0), (0, OBJ, 0x40700000, 0)):
        regions = [segment_object(9, 0x13131313)] + segment_globals(singleton=existing) + [(G_PARENT, blob(4, {0: PARENT})), (0x9C96F8, image(0x9C96F8, 4))]
        vectors.append(run(0x671268, 133, regions, segment_stubs(table=table, count=count, alloc=alloc), count5B9780=count))
    for table, count in ((0x40700000, 5), (0, 0), (0x40700000, 0xFFFFFFFF)):
        regions = [segment_object(9, 0x13131313)] + segment_globals() + [(0x9C96F8, image(0x9C96F8, 4))]
        vectors.append(run(0x6712F0, 146, regions, segment_stubs(table=table, count=count), ecx=OBJ, stack=[PARENT], count5B9780=count))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The shared area and texture list helpers.

def area_state_vectors():
    """0x00670FB8, 0x00670FD8, 0x00671000, 0x00671008, 0x00671024, 0x00671040 and 0x00671240."""
    vectors = []
    for area_value in list(range(0, 16)) + [0xFFFFFFFF, 0x80000000, 0x40000000]:
        regions = [area(area_value)]
        vectors.append(run(0x670FB8, 29, regions))
        vectors.append(run(0x671040, 16, regions))
    stubs = [Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1)]
    for entry, size, global_address in ((0x670FD8, 38, G_LIST), (0x671240, 38, G_SEGMENT_LIST)):
        for value in (0, 0x61616161):
            vectors.append(run(entry, size, [glob({global_address: value})], stubs))
    for value in (0, 0x61616161):
        vectors.append(run(0x671000, 6, [glob({G_LIST: value})]))
    for entry in (0x671008, 0x671024):
        for flags in (None, 0, 2, 4, 6, 0xFFFFFFFF, 0xFFFFFFF9, 0xFFFFFFFB, 0xFFFFFFFD):
            records, pointer = flag_regions(flags)
            vectors.append(run(entry, 27, [glob({G_FLAGS: pointer})] + records))
    return vectors
