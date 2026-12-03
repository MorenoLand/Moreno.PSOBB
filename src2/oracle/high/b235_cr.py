"""Batch 235, tag cr: 0x006751A8..0x0067610C, the slot table gate object (vtable 0xB36760), the scaled collider model object (0xB36880), the burst collider model object (0xB36980) and the proximity
repel object (0xB36A80), with their factories, resource loaders, draws and cooldown functions.

Callees outside the range are logging stubs; the functions inside the range run for real (a factory runs its constructor, a constructor runs the registration or the scale and archive steps, the repel runs the
impulse and the cooldown). The vtable slot 5 at the class vtables holds 0x007BA33C in the image, so the spawn record call is stubbed there. The in-view test (vtable slot 9) and the player impulse (player
vtable slot 24) are stubbed at made-up addresses. Memory regions are sparse: only the cells a function reads or writes are given. The float result of 0x00676008 is captured by a code cave that stores st0
as a double and is kept in the vector under "st0". The x87 control word is the 53-bit one the original runs with, and every float vector stays on quiet NaNs.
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
OBJ = 0x40200000
PLAYER = 0x40210000
PLAYER_VTABLE = 0x40211000
VTABLE = 0x40250000
EXTENTS = 0x40260000
EXTENTS_ALIAS = 0x40A00000
PARENT = 0x40280000
SPAWN = 0x40290000
ARCHIVE = 0x402A0000
MODEL = 0x402B0000
TEXTURES = 0x402C0000
ALLOC = 0x40310000
RECORDS = [0x40300000 + 0x100 * k for k in range(4)]
FN_VIEW = 0x0068A100
FN_IMPULSE = 0x0068A200
CAVE = 0x42000000
CAPTURE = 0x42100000

SLOT_TABLE = 0xA8FE80
PLAYER_INDEX = 0xA9C4F4
COOLDOWN_BASE = 0xA8FF00
COOLDOWN_SIZE = 0x100

IMAGE = {}


def image(address, length=4):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def const(address, length=4):
    """A region holding the image's bytes at a real address."""
    return (address, image(address, length))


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


def cells(base, spec):
    """Sparse regions: one per cell of spec (offset: value); ("h", v) is a two-byte cell."""
    regions = []
    for offset, value in sorted(spec.items()):
        if isinstance(value, tuple) and value[0] == "h":
            regions.append((base + offset, struct.pack("<H", value[1] & 0xFFFF)))
        else:
            regions.append((base + offset, dword(fb(value))))
    return regions


def cell(address, value):
    """One dword global."""
    return (address, dword(fb(value)))


def run(entry, size, regions, stubs=(), ecx=0, stack=(), patches=(), registers=None, **extra):
    """One scenario under the x87 control word the original runs with; every stub's non-zero return list is kept for the replay."""
    for stub in stubs:
        if any(stub.ret):
            extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    values = dict(FPU)
    values.update(registers or {})
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=values, patches=patches, **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("006751A8_slot_table_gate.json", gate_vectors())
    write("00675600_scaled_collider_model.json", scaled_vectors())
    write("00675948_burst_collider_model.json", burst_vectors())
    write("00675DFC_proximity_repel.json", repel_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The slot table gate object.

def table_region(entries=None):
    """The table of sixteen slot record pointers (group: pointer)."""
    data = bytearray(64)
    for group, pointer in (entries or {}).items():
        struct.pack_into("<I", data, group * 4, pointer)
    return (SLOT_TABLE, bytes(data))


def table_cell(group, pointer):
    """The single table cell of one group (the original reads and writes only that one)."""
    return (SLOT_TABLE + group * 4, dword(pointer))


def record_region(address, first=0, slots=(0, 0, 0, 0)):
    """A slot record: the single entry and the four slot entries."""
    return (address, struct.pack("<6I", first, *slots, 0x5A5A5A5A))


def gate_alloc(ret):
    """The allocation stub."""
    return Stub(0x008581C5, args=1, ret=ret)


def gate_vectors():
    """0x006751A8..0x006755C8."""
    vectors = []
    # 0x006751A8: the single entry of a group.
    vectors.append(run(0x6751A8, 159, [], [gate_alloc([ALLOC])], stack=[0]))
    for group in (0xFFFFFFFF, 16, 0x7FFFFFFF, 0x80000000, 0x100):
        vectors.append(run(0x6751A8, 159, cells(OBJ, {0xCC: group}), [gate_alloc([ALLOC])], stack=[OBJ]))
    for group in (0, 5, 15):
        for taken in (0, 0x40400000):
            regions = cells(OBJ, {0xCC: group}) + [table_cell(group, RECORDS[0]), record_region(RECORDS[0], first=taken)]
            vectors.append(run(0x6751A8, 159, regions, [gate_alloc([ALLOC])], stack=[OBJ]))
    for group in (0, 7, 15):
        regions = cells(OBJ, {0xCC: group}) + [table_cell(group, 0), (ALLOC, blob(0x18))]
        vectors.append(run(0x6751A8, 159, regions, [gate_alloc([ALLOC])], stack=[OBJ]))
    vectors.append(run(0x6751A8, 159, cells(OBJ, {0xCC: 3}) + [table_cell(3, 0), (0, bytes(0x1000))], [gate_alloc([0])], stack=[OBJ]))
    # 0x00675354: a slot of a group.
    vectors.append(run(0x675354, 197, [], [gate_alloc([ALLOC])], stack=[0]))
    for group, slot in ((0xFFFFFFFF, 0), (16, 0), (0x80000000, 1), (0x7FFFFFFF, 2), (0, 0xFFFFFFFF), (0, 4), (5, 0x80000000), (15, 0x7FFFFFFF), (0x40000000, 0x40000000)):
        vectors.append(run(0x675354, 197, cells(OBJ, {0xCC: group, 0xE4: slot}), [gate_alloc([ALLOC])], stack=[OBJ]))
    for group in (0, 9, 15):
        for slot in range(4):
            for taken in (0, 0x40400000):
                slots = [0, 0, 0, 0]
                slots[slot] = taken
                slots[(slot + 1) % 4] = 0x40500000
                regions = cells(OBJ, {0xCC: group, 0xE4: slot}) + [table_cell(group, RECORDS[1]), record_region(RECORDS[1], first=0x40600000, slots=slots)]
                vectors.append(run(0x675354, 197, regions, [gate_alloc([ALLOC])], stack=[OBJ]))
    for group, slot in ((2, 0), (11, 3)):
        regions = cells(OBJ, {0xCC: group, 0xE4: slot}) + [table_cell(group, 0), (ALLOC, blob(0x18))]
        vectors.append(run(0x675354, 197, regions, [gate_alloc([ALLOC])], stack=[OBJ]))
    vectors.append(run(0x675354, 197, cells(OBJ, {0xCC: 3, 0xE4: 2}) + [table_cell(3, 0), (0, bytes(0x1000))], [gate_alloc([0])], stack=[OBJ]))
    # 0x00675248 and 0x0067525C: the gate messages.
    message = [Stub(0x00674AB4, regs=("ecx",), args=2, pop=8)]
    for code in (0, 1, 0x7FFF, 0x8000, 0xFFFF, 0x12345, 0xFFFF8000, 0x80000001, 4):
        vectors.append(run(0x675248, 20, cells(OBJ, {0xE4: 0x77 + code}), message, ecx=OBJ, stack=[code]))
    for mask in (0, 1, 0x80000000, 0xFFFFFFFF):
        vectors.append(run(0x67525C, 26, cells(OBJ, {0xDC: mask, 0xE4: 0x3}), message, ecx=OBJ, stack=[0x55]))
    # 0x00675278 and 0x00675544: the collider switches.
    for count in (0, 1, 2, 3, 6, 0x80000000, 0xFFFFFFFF):
        vectors.append(run(0x675278, 70, cells(OBJ, {0xA8: count}), [Stub(0x007B52C4, regs=("ecx",), args=2, pop=8)], ecx=OBJ))
    for mask in (0, 1, 0x80000000):
        for count in (0, 1, 2, 4, 0xFFFFFFFF):
            vectors.append(run(0x675544, 77, cells(OBJ, {0xA8: count, 0xDC: mask}), [Stub(0x007B52EC, regs=("ecx",), args=2, pop=8)], ecx=OBJ))
    # 0x006752C0: the constructor, which registers the object for real.
    base = Stub(0x006750E8, regs=("ecx",), args=2, pop=8)
    constructor_globals = [const(0x9C9928)]
    for group, slot in ((0, 0), (15, 3), (4, 2), (16, 1), (0xFFFFFFFF, 0), (6, 4), (6, 0xFFFFFFFF), (0x80000000, 0x80000000)):
        written = {0: 0xAAAA5555, 4: 0xBBBB6666, 0xC8: ("h", 0x7777), 0xCC: 0xCCCC7777, 0xE4: 0xDDDD8888}
        regions = cells(OBJ, {**written, 0x84: group, 0x88: slot}) + constructor_globals
        if group < 16 and slot < 4:
            regions += [table_cell(group, 0), (ALLOC, blob(0x18))]
        vectors.append(run(0x6752C0, 145, regions, [base, gate_alloc([ALLOC])], ecx=OBJ, stack=[PARENT, SPAWN]))
    for taken in (0, 0x40400000):
        regions = cells(OBJ, {0: 1, 4: 2, 0xC8: ("h", 3), 0xCC: 4, 0xE4: 5, 0x84: 8, 0x88: 1}) + constructor_globals
        regions += [table_cell(8, RECORDS[2]), record_region(RECORDS[2], slots=(0, taken, 0, 0))]
        vectors.append(run(0x6752C0, 145, regions, [base, gate_alloc([ALLOC])], ecx=OBJ, stack=[PARENT, SPAWN]))
    regions = cells(OBJ, {0: 1, 4: 2, 0xC8: ("h", 3), 0xCC: 4, 0xE4: 5, 0x84: 10, 0x88: 3}) + constructor_globals + [table_cell(10, 0), (ALLOC, blob(0x18))]
    vectors.append(run(0x6752C0, 145, regions, [base, gate_alloc([ALLOC])], ecx=OBJ, stack=[PARENT, SPAWN]))
    # 0x0067541C: the tuning floats.
    vectors.append(run(0x67541C, 31, [(0xA8FEC0, blob(12))]))
    # 0x0067543C, 0x006754D0, 0x006755A4, 0x006755AC: the player entry and exit.
    entry_stubs = lambda player, has: [Stub(0x0068D5A8, args=1, ret=player), Stub(0x00674D00, regs=("ecx",), args=1, pop=4, ret=has),
                                       Stub(0x006854A8, regs=("ecx",), args=1, pop=4), Stub(0x00685514, regs=("ecx",)), Stub(0x00688D54, regs=("ecx",)),
                                       Stub(0x00694C24, regs=("ecx",), args=1, pop=4), Stub(0x00717D68), Stub(0x00717D48), Stub(0x00718078, args=1),
                                       Stub(0x00717F08, args=1), Stub(0x00718048, args=1), Stub(0x00717ED8, args=1)]
    for entry, size in ((0x67543C, 145), (0x6754D0, 114), (0x6755A4, 6), (0x6755AC, 27)):
        for index in (0, 2, 0xABCD0003):
            vectors.append(run(entry, size, [cell(PLAYER_INDEX, index)] + cells(OBJ, {0xD0: 0xFFFFFFFF}), entry_stubs([0], [0]), ecx=OBJ))
        for has in (0, 1, 7):
            for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001):
                regions = [cell(PLAYER_INDEX, 0x00010005)] + cells(PLAYER, {0x33C: flags}) + cells(OBJ, {0xD0: 0x3F})
                vectors.append(run(entry, size, regions, entry_stubs([PLAYER], [has]), ecx=OBJ))
    # 0x00675594: the flag bit.
    for flags in (0, 8, 0xFFFFFFFF, 0x37):
        vectors.append(run(0x675594, 16, cells(OBJ, {0xD0: flags}), ecx=OBJ))
    # 0x006755C8: the table clear.
    vectors.append(run(0x6755C8, 55, [(SLOT_TABLE, blob(64))]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The scaled collider model object and the burst collider model object share their draw shapes.

def view_stub(results):
    """The in-view test at the made-up vtable slot 9 function."""
    return Stub(FN_VIEW, regs=("ecx",), args=2, pop=8, ret=results)


def object_vtable(cells_extra=None):
    """The object's vtable (slot 9 is the in-view test)."""
    spec = {0x24: FN_VIEW}
    spec.update(cells_extra or {})
    return cells(VTABLE, spec)


def delete_stubs():
    """The callees of a destructor and a deleting destructor."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x006131F4, regs=("ecx",)), Stub(0x0063323C, regs=("ecx",)),
            Stub(0x00770660, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def draw_stubs(view, tree=True):
    """The callees of a model draw (the tree variant also resets the draw state)."""
    stubs = [view_stub(view), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)),
             Stub(0x0082DA80), Stub(0x0082FA0C, regs=("ecx",), args=3, pop=12), Stub(0x0061CDB0, args=1), Stub(0x0082E760, args=1),
             Stub(0x0082E1E8, args=1), Stub(0x00520E88)]
    return stubs


EXTENT_PAIRS = ((1.0, 2.0), (2.0, 1.0), (3.5, 3.5), (0.0, -0.0), (-0.0, 0.0), (NAN, 1.0), (1.0, NAN), (INF, 1.0), (1.0, INF), (-1.5, -2.5), (NINF, -1.0), (1e30, 1e30))
SCALES = ((1.0, 2.0, 3.0), (0.5, 0.0, -2.0), (NAN, 1.5, 2.5), (INF, 3.0, 0.25), (1.0, NAN, 1.0), (2.0, INF, -0.0), (1.0e-30, 7.0e30, 3.0))


def scaled_cells(kind=1, scale=(1.0, 2.0, 3.0), extents=EXTENTS, model=MODEL, textures=TEXTURES, vtable=VTABLE, position=(1.5, -2.0, 3.25), angle=0x4000):
    """The cells of a scaled collider model object that its draw and constructor use."""
    return {0: vtable, 0x24: textures, 0x34: model, 0x38: position[0], 0x3C: position[1], 0x40: position[2], 0x60: angle, 0x68: scale[0], 0x6C: scale[1], 0x70: scale[2],
            0x84: kind, 0xA4: extents}


def scaled_constants():
    """The float constants the scaled collider model object reads, from the image."""
    return [const(0x93A9F4), const(0x93A9EC)]


def scaled_vectors():
    """0x00675600..0x006758E8."""
    vectors = []
    # The deleting destructor and the destructor.
    for flags in (0, 1, 2, 3, 0x100, 0x101, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x675600, 33, cells(OBJ, {0: 0x1111}), delete_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x675624, 102, cells(OBJ, {0: 0x1111}), delete_stubs(), ecx=OBJ))
    # The archive release.
    vectors.append(run(0x675728, 30, [cell(0xA8FEE0, 0)], [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    vectors.append(run(0x675728, 30, [cell(0xA8FEE0, ARCHIVE)], [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    # The loader.
    for allocation in (ARCHIVE, 0):
        vectors.append(run(0x6758C4, 131, [cell(0xA8FEE0, 0x2468ACE0)], [Stub(0x008581C5, args=1, ret=[allocation]), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)]))
    # The archive model step.
    models = [Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[MODEL]), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=[TEXTURES])]
    for kind in (0, 1, 5, 0xFFFFFFFF):
        vectors.append(run(0x675894, 45, cells(OBJ, {0x24: 0x1234, 0x34: 0x5678, 0x84: kind}) + [cell(0xA8FEE0, ARCHIVE)], models, ecx=OBJ))
    # The collider scale step.
    for low, high in EXTENT_PAIRS:
        for scale in SCALES[:4]:
            regions = cells(OBJ, {0xA4: EXTENTS, 0x68: scale[0], 0x70: scale[2]}) + cells(EXTENTS, {0xC: low, 0x10: high})
            vectors.append(run(0x675874, 31, regions, ecx=OBJ))
    # The extents pointer is read again after the first store (its own cell is the first float).
    regions = cells(OBJ, {0xA4: OBJ + 0x98, 0x68: 1.5, 0x70: 2.0}) + cells(EXTENTS_ALIAS + 0x98, {0x10: 5.0})
    vectors.append(run(0x675874, 31, regions, ecx=OBJ))
    # The constructor.
    construct_stubs = [Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8),
                       Stub(0x007B4F54, regs=("ecx",))] + models
    construct_globals = [const(0x9C99E4), const(0xB36894), cell(0xA8FEE0, ARCHIVE)]

    def construct_regions(kind, scale=(1.0, 2.0, 3.0), extents=(1.25, 2.5)):
        written = {0: 0x1111, 4: 0x2222, 0x24: 0x3333, 0x34: 0x4444}
        return (cells(OBJ, {**written, 0x68: scale[0], 0x6C: scale[1], 0x70: scale[2], 0x84: kind, 0xA4: EXTENTS}) + cells(EXTENTS, {0xC: extents[0], 0x10: extents[1]})
                + construct_globals)

    for kind in (0, 1, 3, 7, 0xFFFFFFFF, 0x80000000, 0x40000000, 0x12345678):
        vectors.append(run(0x6757C4, 175, construct_regions(kind), construct_stubs, ecx=OBJ, stack=[PARENT, SPAWN]))
    for scale in SCALES:
        for extents in ((4.0, 0.5), (NAN, 3.0), (INF, -2.0)):
            vectors.append(run(0x6757C4, 175, construct_regions(2, scale, extents), construct_stubs, ecx=OBJ, stack=[PARENT + 0x10, SPAWN + 0x20]))
    # The factory.
    for allocation in (OBJ, 0):
        regions = construct_regions(4) + [cell(0xACA354, PARENT)]
        vectors.append(run(0x675748, 0x7C, regions, [Stub(0x005CABA4, args=1, ret=[allocation])] + construct_stubs, stack=[SPAWN]))
    # The draw.
    for low, high in EXTENT_PAIRS:
        for view in (0, 1):
            regions = cells(OBJ, scaled_cells(extents=EXTENTS)) + object_vtable() + cells(EXTENTS, {0xC: low, 0x10: high}) + scaled_constants()
            vectors.append(run(0x67568C, 156, regions, draw_stubs([view]), ecx=OBJ))
    for scale in SCALES:
        regions = cells(OBJ, scaled_cells(scale=scale)) + object_vtable() + cells(EXTENTS, {0xC: 2.0, 0x10: 5.0}) + scaled_constants()
        vectors.append(run(0x67568C, 156, regions, draw_stubs([7]), ecx=OBJ))
    for model in (0, 0x1234):
        regions = cells(OBJ, scaled_cells(model=model)) + object_vtable() + cells(EXTENTS, {0xC: 2.0, 0x10: 5.0}) + scaled_constants()
        vectors.append(run(0x67568C, 156, regions, draw_stubs([1]), ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The burst collider model object.

def burst_cells(entry=3, extents=EXTENTS, model=MODEL, textures=TEXTURES, vtable=VTABLE, angle=0x4000, view=(400.0, 6.5)):
    """The cells of a burst collider model object that its draw uses."""
    return {0: vtable, 0x24: textures, 0x34: model, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: angle, 0x84: entry, 0xA4: extents, 0xAC: view[0], 0xB0: view[1]}


def burst_vectors():
    """0x00675948..0x00675C74 and the burst spawner."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x100, 0x101, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x675948, 33, cells(OBJ, {0: 0x1111}), delete_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x67596C, 102, cells(OBJ, {0: 0x1111}), delete_stubs(), ecx=OBJ))
    vectors.append(run(0x675BD8, 30, [cell(0xA8FEEC, 0)], [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    vectors.append(run(0x675BD8, 30, [cell(0xA8FEEC, ARCHIVE)], [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    for allocation in (ARCHIVE, 0):
        vectors.append(run(0x675D78, 131, [cell(0xA8FEEC, 0x2468ACE0)], [Stub(0x008581C5, args=1, ret=[allocation]), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)]))
    models = [Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[MODEL]), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=[TEXTURES])]
    vectors.append(run(0x675D50, 37, cells(OBJ, {0x24: 0x1234, 0x34: 0x5678}) + [cell(0xA8FEEC, ARCHIVE)], models, ecx=OBJ))
    # The constructor and the factory.
    construct_stubs = [Stub(0x006347A4, regs=("ecx",)), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8),
                       Stub(0x007B4F54, regs=("ecx",))] + models
    construct_globals = [const(0x9C9A64), const(0xB36994), cell(0xA8FEEC, ARCHIVE), const(0x93AA8C)]

    def construct_regions(entry, extents=(1.25, 2.5)):
        written = {0: 0x1111, 4: 0x2222, 0x24: 0x3333, 0x34: 0x4444, 0xAC: 0x5555, 0xB0: 0x6666, 0xB8: 0x7777}
        return cells(OBJ, {**written, 0x84: entry, 0xA4: EXTENTS}) + cells(EXTENTS, {0xC: extents[0], 0x10: extents[1]}) + construct_globals

    for entry in (0, 1, 0x7F, 0x100, 0x101, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(run(0x675C74, 219, construct_regions(entry), construct_stubs, ecx=OBJ, stack=[PARENT, SPAWN]))
    for low, high in EXTENT_PAIRS:
        vectors.append(run(0x675C74, 219, construct_regions(9, (low, high)), construct_stubs, ecx=OBJ, stack=[PARENT + 0x10, SPAWN + 0x20]))
    for allocation in (OBJ, 0):
        vectors.append(run(0x675BF8, 0x7C, construct_regions(4) + [cell(0xACA354, PARENT)], [Stub(0x005CABA4, args=1, ret=[allocation])] + construct_stubs, stack=[SPAWN]))
    # The draw.
    simple_draw = [view_stub([0]), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)),
                   Stub(0x0082DA80), Stub(0x0082E1E8, args=1)]
    for view in (0, 1, 3):
        for angle in (0, 0x4000, 0xFFFF8000):
            regions = cells(OBJ, burst_cells(angle=angle, view=(400.0, NAN) if angle == 0 else (400.0, 12.5))) + object_vtable()
            vectors.append(run(0x675B8C, 75, regions, [view_stub([view])] + simple_draw[1:], ecx=OBJ))
    # The burst spawner.
    template = image(0x93AA40, 0x4C)
    directions = image(0x9C9A00, 72)

    def burst_regions(count=6, archive=ARCHIVE):
        regions = [(0x93AA40, template), (0x9C9A00, directions), cell(0xA8FEEC, archive), cell(0xACA354, PARENT)]
        return regions + cells(OBJ, {0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4000})

    def burst_stubs(allocations, vector=None):
        return [Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[MODEL]), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=[TEXTURES]),
                Stub(0x0082D990, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082EAB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
                Stub(0x0082EB80, regs=("ecx",)), Stub(0x0082EBAC, regs=("ecx",), deref=[("ecx", 12), ("edx", 12)]),
                Stub(0x005CABA4, args=1, ret=allocations), Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)])]

    effects = [0x40700000 + 0x1000 * k for k in range(6)]
    vectors.append(run(0x6759D4, 440, burst_regions(), burst_stubs(effects), ecx=OBJ))
    vectors.append(run(0x6759D4, 440, burst_regions(), burst_stubs([0, effects[1], 0, effects[3], effects[4], 0]), ecx=OBJ))
    vectors.append(run(0x6759D4, 440, burst_regions(archive=0x2468ACE0), burst_stubs([0] * 6), ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The proximity repel object.

def cooldown_region(mask=0, words=None, counters=None, size=0x40):
    """The cooldown tables: the words, the counters and the mask in one region."""
    data = bytearray(size)
    for index, word in (words or {}).items():
        struct.pack_into("<H", data, 4 + 2 * index, word)
    for index, counter in (counters or {}).items():
        struct.pack_into("<I", data, 0xC + 4 * index, counter)
    struct.pack_into("<I", data, 0x1C, mask)
    return (COOLDOWN_BASE, bytes(data))


def repel_object(word=0x2222, flt=1.5):
    """The cells of a repel object that its step and impulse use."""
    return {0x1C: ("h", word), 0x33C: flt}


def repel_player(word=0, flags=0, markers=0, area=0x77, vtable=PLAYER_VTABLE):
    """The cells of a player entity the repel object touches."""
    return {0: vtable, 0x1C: ("h", word), 0x30: flags, 0x33C: markers, 0x3F0: area}


def repel_player_vtable():
    """The player's vtable with the made-up impulse function at slot 24."""
    return cells(PLAYER_VTABLE, {0x60: FN_IMPULSE})


def impulse_stubs():
    """The player impulse stub."""
    return [Stub(FN_IMPULSE, regs=("ecx",), args=6, pop=0x18, st0=True, ret=[0x3F000000])]


def repel_vectors():
    """0x00675DFC..0x0067610C."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x100, 0x101, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x675DFC, 33, cells(OBJ, {0: 0x1111}), delete_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x675E20, 102, cells(OBJ, {0: 0x1111}), delete_stubs(), ecx=OBJ))
    # The cooldown functions, called with the registers the original passes and through the cdecl entries.
    states = [
        (0, {}, {}),
        (0x1, {0: 0x2222}, {0: 0x3C}),
        (0x1, {0: 0x1111}, {0: 0x3C}),
        (0x2, {1: 0x2222}, {1: 0x1}),
        (0x2, {1: 0x2222}, {1: 0x2}),
        (0x4, {2: 0x2222}, {2: 0x0}),
        (0x8, {3: 0x2222}, {3: 0x80000000}),
        (0x8, {3: 0x2222}, {3: 0x80000001}),
        (0xF, {0: 0xFFFF, 1: 0xFFFF, 2: 0xFFFF, 3: 0xFFFF}, {0: 0xFFFFFFFF, 1: 7, 2: 7, 3: 7}),
        (0xFFFFFFFF, {}, {}),
    ]
    for mask, words, counters in states:
        for index in (0, 1, 2, 3):
            for value in (0x2222, 0xFFFF2222, 0x1111):
                vectors.append(run(0x675F25, 83, [cooldown_region(mask, words, counters)], registers={"eax": index, "edx": value}, eaxIn=index))
    for index, value in ((33, 0x2222), (0x1F, 0), (0x20, 0x10001), (0x3B, 0xFFFFFFFF)):
        vectors.append(run(0x675F25, 83, [cooldown_region(0xFFFFFFFF, {k: 0x2222 for k in range(0, 0x10)}, {k: 3 for k in range(0, 0x10)}, 0x100)],
                           registers={"eax": index, "edx": value}, eaxIn=index))
    for mask, words, counters in states[:4] + states[-2:]:
        for index in (0, 1, 3, 2):
            vectors.append(run(0x675F1C, 92, [cooldown_region(mask, words, counters)], stack=[index, 0xABCD2222]))
            vectors.append(run(0x675F1C, 92, [cooldown_region(mask, words, counters)], stack=[index, 0x2222]))
            vectors.append(run(0x675F7C, 31, [cooldown_region(mask, words, counters)], registers={"eax": index}, eaxIn=index))
            vectors.append(run(0x675F78, 35, [cooldown_region(mask, words, counters)], stack=[index]))
            vectors.append(run(0x67604D, 35, [cooldown_region(mask, words, counters)], registers={"eax": index, "edx": 0x7B7B0000 + index * 0x111}, eaxIn=index))
            vectors.append(run(0x676044, 44, [cooldown_region(mask, words, counters)], stack=[index, 0xCDEF1234]))
    vectors.append(run(0x675F78, 35, [cooldown_region(0xFFFFFFFF, {k: 0x2222 for k in range(0, 0x10)}, {}, 0x100)], stack=[0x21]))
    vectors.append(run(0x676044, 44, [cooldown_region(0, {}, {}, 0x100)], stack=[0x23, 0x4321]))
    # The impulse float: captured through a code cave that stores st0 as a double.
    jump = b"\xe9" + struct.pack("<i", CAVE - (0x67603F + 5))
    cave = b"\xdd\x15" + dword(CAPTURE) + b"\x83\xc4\x10\xc3"
    for difficulty in (0, 1, 2, 3):
        for flt in (0.0, 1.5, -2.25, 1.0e30, NAN, INF, 3.0e-40, 0x80000000, -7.5):
            vector = run(0x676008, 59, [cell(0xA9CD68, difficulty), const(0x93AAF0)] + cells(OBJ, {0x33C: flt}) + [(CAPTURE, bytes(8))], ecx=OBJ, patches=[(0x67603F, jump), (CAVE, cave)])
            regions, after = vector["regions"], vector["after"]
            capture = [entry for entry in after if entry[0] == CAPTURE][0]
            vector["st0"] = capture[1]
            vector["regions"] = [entry for entry in regions if entry[0] != CAPTURE]
            vector["after"] = [entry for entry in after if entry[0] != CAPTURE]
            vectors.append(vector)
    # The repel.
    def repel_regions(difficulty=1, flt=1.5, flags=0x10, markers=0x20, word=0, this_word=0x2222, mask=0, words=None, counters=None):
        return (cells(OBJ, repel_object(this_word, flt)) + cells(PLAYER, repel_player(word, flags, markers)) + repel_player_vtable()
                + [cell(0xA9CD68, difficulty), const(0x93AAF0), cooldown_region(mask, words, counters)])

    for difficulty in (0, 1, 2, 3):
        for flt in (1.5, -0.75, NAN):
            vectors.append(run(0x675F9C, 107, repel_regions(difficulty, flt), impulse_stubs(), ecx=OBJ, stack=[PLAYER]))
    for flags, markers, word, this_word in ((0, 0, 0, 0), (0xFFFFFFFF, 0xFFFFFFFF, 3, 0xFFFF), (0x200, 0x80000000, 2, 0x1234), (0x4000E00, 0x7FFFFFFF, 1, 0x4321)):
        vectors.append(run(0x675F9C, 107, repel_regions(1, 2.0, flags, markers, word, this_word, mask=0xF, words={word: 0x9999}, counters={word: 5}), impulse_stubs(), ecx=OBJ, stack=[PLAYER]))
    # The step.
    def step_stubs(player=PLAYER, hit=1):
        return [Stub(0x0068D5A8, args=1, ret=[player]), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8),
                Stub(0x007B65B4, regs=("ecx",), args=2, pop=8), Stub(0x007B8338, regs=("ecx",), args=2, pop=8, ret=[hit])] + impulse_stubs()

    step_globals = lambda index=2, area=0x77: [cell(PLAYER_INDEX, index), cell(0xAAFCA0, area)]

    def step_regions(flags=0x10, word=1, this_word=0x2222, mask=0, words=None, counters=None, area=0x77, index=2, difficulty=2, flt=1.25):
        return (step_globals(index, 0x77) + cells(OBJ, repel_object(this_word, flt)) + cells(PLAYER, repel_player(word, flags, 0x20, area)) + repel_player_vtable()
                + [cell(0xA9CD68, difficulty), const(0x93AAF0), cooldown_region(mask, words, counters)])

    vectors.append(run(0x675E88, 147, step_globals(), step_stubs(0), ecx=OBJ))
    for index in (0, 0xFFFF0007):
        vectors.append(run(0x675E88, 147, step_globals(index), step_stubs(0), ecx=OBJ))
    for area in (0, 0x78, 0xFFFFFFFF):
        vectors.append(run(0x675E88, 147, step_regions(area=area), step_stubs(), ecx=OBJ))
    cooldowns = [(0, {}, {}), (0x2, {1: 0x9999}, {1: 5}), (0x2, {1: 0x2222}, {1: 0x3C}), (0x2, {1: 0x2222}, {1: 2}), (0x2, {1: 0x2222}, {1: 1}), (0x2, {1: 0x2222}, {1: 0}),
                 (0x2, {1: 0x2222}, {1: 0x80000000}), (0x2, {1: 0x2222}, {1: 0x80000001}), (0x2, {1: 0x2222}, {1: 0xFFFFFFFF})]
    for flags in (0, 0x200, 0x400, 0x800, 0x1000, 0x4000000, 0x4000E00, 0xFFFFFFFF):
        for mask, words, counters in cooldowns:
            for hit in (0, 1):
                if hit == 0 and (flags not in (0, 0x1000) or counters not in ({}, {1: 5}, {1: 0x3C})):
                    continue
                vectors.append(run(0x675E88, 147, step_regions(flags, 1, 0x2222, mask, words, counters), step_stubs(hit=hit), ecx=OBJ))
    for word, this_word in ((0, 0), (3, 0xFFFF), (2, 0x1)):
        vectors.append(run(0x675E88, 147, step_regions(0, word, this_word, 0x9, {word & 3: this_word}, {word & 3: 9}), step_stubs(), ecx=OBJ))
    # The draw.
    for low, high in EXTENT_PAIRS:
        for view in (0, 1):
            regions = cells(OBJ, scaled_cells(extents=EXTENTS)) + object_vtable() + cells(EXTENTS, {0xC: low, 0x10: high}) + [const(0x93AAEC), const(0x93AAE4)]
            vectors.append(run(0x676070, 156, regions, draw_stubs([view]), ecx=OBJ))
    for scale in SCALES:
        regions = cells(OBJ, scaled_cells(scale=scale)) + object_vtable() + cells(EXTENTS, {0xC: 2.0, 0x10: 5.0}) + [const(0x93AAEC), const(0x93AAE4)]
        vectors.append(run(0x676070, 156, regions, draw_stubs([7]), ecx=OBJ))
    for model in (0, 0x1234):
        regions = cells(OBJ, scaled_cells(model=model)) + object_vtable() + cells(EXTENTS, {0xC: 2.0, 0x10: 5.0}) + [const(0x93AAEC), const(0x93AAE4)]
        vectors.append(run(0x676070, 156, regions, draw_stubs([1]), ecx=OBJ))
    return vectors
