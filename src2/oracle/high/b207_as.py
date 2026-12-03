"""Batch 207, tag as: 0x006472C8..0x0064835C, the swinging prop and the three tri-model field object classes.

The prop (0x006472C8 step, 0x00647394 draw, 0x00647404 reset), the destructors of the shared base, three model classes and the sibling classes
(0x0064741C..0x0064799C), the three model constructors (0x00647A84, 0x00647D5C, 0x00648050), four factories no function table lists
(0x00647A08, 0x00647CE0, 0x00647FD4, 0x006482E0), and the steps and draws of the model classes.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
MODEL = 0x40300000
PARTS = 0x40310000
MOTION = 0x40320000
FRAMES = 0x40330000
CHILD = 0x40400000
CHILD2 = 0x40401000
GLOBALS = 0xA8F430
PARENTS = 0xACA330

# (deleting destructor, destructor, destructor size, vtable stored, +offsets of the child tasks released)
DESTRUCTORS = [
    (0x64741C, 0x6474FC, 112, 0xB2FE28, ()),
    (0x647440, 0x647464, 149, 0xB2FE58, (0xB8, 0xBC)),
    (0x64756C, 0x647590, 113, 0xB2FE88, (0xB4,)),
    (0x647604, 0x647628, 113, 0xB2FEB8, (0xB4,)),
    (0x64769C, 0x6476C0, 77, 0xB2FEE8, ()),
    (0x647710, 0x647734, 77, 0xB2FF14, ()),
    (0x647784, 0x6477A8, 113, 0xB2FF40, (0xB8,)),
    (0x64781C, 0x647840, 77, 0xB2FF70, ()),
    (0x647890, 0x6478B4, 77, 0xB2FFA4, ()),
    (0x647904, 0x647928, 77, 0xB2FFD0, ()),
    (0x647978, 0x64799C, 107, 0xB30000, (0x2C,)),
]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells; a ("h", value) cell is a word."""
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


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def generate(read):
    """Write the five fixtures."""
    write("006472C8_tri_model_swing.json", swing_vectors(read))
    write("0064741C_tri_model_destructors.json", destructor_vectors(read))
    write("00647A08_tri_model_constructors.json", constructor_vectors(read))
    steps, draws = model_vectors(read)
    write("00647C30_tri_model_steps.json", steps)
    write("00647C68_tri_model_draws.json", draws)


# Shared callees.
FREE = Stub(0x5C2F74, args=1)
BASE_DESTRUCTOR = Stub(0x8171E8, regs=("ecx",))
ENTITY_DESTRUCTOR = Stub(0x7B4AEC, regs=("ecx",))
FIELD_ENTITY_DESTRUCTOR = Stub(0x7BA1F0, regs=("ecx",))
UNREGISTER = Stub(0x7B4E84, args=1)
RELEASE_COLLIDERS = Stub(0x7B9C8C, regs=("ecx",))
ENTITY_CONSTRUCTOR = Stub(0x7B4B48, regs=("ecx",), args=1, pop=4)
APPLY_SPAWN = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)
INIT_COLLIDERS = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 0x2C)])
REGISTER = Stub(0x7B4F54, regs=("ecx",))
SIBLING_CONSTRUCTOR = Stub(0x64835C, regs=("ecx",), args=2, pop=8)


def spawn_child(*values):
    """The child task spawner."""
    return Stub(0x509590, args=2, deref=[(0, 12)], ret=list(values))


def gate(value):
    """The draw gate behind vtable slot 9."""
    return Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=[value])


def alloc(*values):
    """The object allocator."""
    return Stub(0x5CABA4, args=1, ret=list(values))


def draw_stubs(extra=()):
    """The matrix and texture callees of the draws."""
    return [Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
            Stub(0x82DA80)] + list(extra)


# ----------------------------------------------------------------------------------------------------------------------
# The swinging prop.

def swing_vectors(read):
    """0x006472C8 (the phases), 0x00647394 (the draw) and 0x00647404 (the reset)."""
    vectors = []
    constants = image(read, 0x935B10, 12)

    def step(phase, last=0, counter=0, offset=0.0, raw=None):
        obj = blob(0x200, {0x90: phase, 0x94: last, 0x98: counter, 0x9C: bits(offset) if raw is None else raw}, 0x5A)
        vectors.append(scenario(read, 0x6472C8, 203, [(OBJ, obj), constants], ecx=OBJ, registers=dict(FPU)))

    for counter in (5, 1, 2, 0, 0xFFFFFFFF, 0x80000000, 0x80000001, 0x7FFFFFFF, 0x12C):
        for last in (0, 1, 2, 3, 0xFFFFFFFF):
            if counter not in (1, 2, 0, 0xFFFFFFFF) and last not in (0, 2):
                continue
            step(0, last=last, counter=counter, offset=3.5)
    for offset in (0.0, 1.5, 197.9, 197.99998, 198.0, 198.00002, 199.0, 250.0, -1000.0, 1e30, float("nan"), float("inf"), -float("inf"), 1e-30, -0.0):
        step(1, offset=offset)
        step(2, offset=offset)
    for raw in (0x7FC00000, 0xFFC00001, 0x00000001, 0x80000001, 0x7F800001):
        step(1, raw=raw)
        step(2, raw=raw)
    for phase in (3, 4, 0xFFFFFFFF, 0x80000000, 0x100):
        step(phase, offset=7.0)

    vectors.append(scenario(read, 0x647404, 21, [(OBJ, blob(0x200, {0x90: 2, 0x9C: 0x42C80000}, 0x5B))], ecx=OBJ))

    for phase in (0, 1, 2, 0x100, 0xFFFFFFFF):
        for verdict in (0, 1, 0x80000000):
            if phase == 0 and verdict:
                continue
            for offset in (0.0, 123.5, -200.0, float("nan")):
                if phase not in (1, 0x100) and offset not in (0.0, 123.5):
                    continue
                obj = blob(0x200, {0: 0xB2F928, 0x38: 0x41200000, 0x3C: 0x41A00000, 0x40: 0xC1200000, 0x60: 0x1234, 0x90: phase, 0x9C: bits(offset)}, 0x5C)
                world = [(OBJ, obj), image(read, 0xB2F928, 0x30), (GLOBALS, blob(0x10, {0: 0x40800000}, 0x5D))]
                stubs = draw_stubs([Stub(0x830B74, regs=("ecx",), args=3, pop=12), Stub(0x645AE8, args=1, ret=[0x40700000]),
                                    Stub(0x831758, regs=("ecx",)), gate(verdict)])
                vectors.append(scenario(read, 0x647394, 109, world, stubs, ecx=OBJ, registers=dict(FPU),
                                        call_007BA468=[verdict], part_model=[0x40700000]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The destructors.

def destructor_vectors(read):
    """The eleven deleting destructors and destructors."""
    vectors = []
    stubs = [FREE, BASE_DESTRUCTOR, ENTITY_DESTRUCTOR, FIELD_ENTITY_DESTRUCTOR, UNREGISTER, RELEASE_COLLIDERS]

    def world(offsets, children, colliders):
        cells = {0: 0xDEADBEEF, 0xA4: colliders}
        for offset, child in zip(offsets, children):
            cells[offset] = child
        return [(OBJ, blob(0x200, cells, 0x5A)), (CHILD, blob(0x40, {8: ("h", 0x1234)}, 0x6A)), (CHILD2, blob(0x40, {8: ("h", 0xFFFE)}, 0x6B))]

    for deleting, plain, size, _, offsets in DESTRUCTORS:
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(scenario(read, deleting, 33, world(offsets, (CHILD, CHILD2), 0x40500000), stubs, ecx=OBJ, stack=[flags]))
        shapes = [((CHILD, CHILD2), 0x40500000)]
        if plain in (0x6474FC, 0x647464, 0x647590, 0x647628, 0x6477A8, 0x647840):
            shapes += [((0, 0), 0), ((CHILD, 0), 0x40500000), ((0, CHILD2), 1)]
        for children, colliders in shapes:
            vectors.append(scenario(read, plain, size, world(offsets, children, colliders), stubs, ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The constructors and the factories.

def table(first, second, third):
    """The globals page: model table entries."""
    return (GLOBALS, blob(0x90, {0x84: first, 0x88: second, 0x8C: third}, 0x5E))


def construct_world(read, obj, tables, parent=0x5A5A1234, parent2=0x6B6B1234):
    """The object, the constants, the vtable slot the constructors call through and the globals."""
    return [(OBJ, obj), table(*tables), (PARENTS, blob(0x30, {0: parent2, 0x20: parent}, 0x5F)), image(read, 0xB2FE28, 0x30),
            image(read, 0x935C1C, 0x30), image(read, 0x9C7134, 12)]


POSITIONS = [(0x41200000, 0x41A00000, 0xC1200000), (0, 0, 0), (0xFFFFFFFF, 0x7FC00000, 0x80000000), (0x3F800000, 0x7F7FFFFF, 0x7F800000),
             (0x42C80000, 0xC2C80000, 0x00000001), (0x80000000, 0xFF800000, 0x3F800000), (7, 0x4B800001, 9)]


def constructor_vectors(read):
    """The three constructors and the four factories."""
    vectors = []
    constructors = [(0x647A84, 426, 0), (0x647D5C, 371, 1), (0x648050, 371, 2)]
    for entry, size, index in constructors:
        for present in (0x40800000, 0, 0xFFFFFFFF):
            for position in POSITIONS[:5] if present else POSITIONS[:2]:
                entries = [0x40810000, 0x40820000, 0x40830000]
                entries[index] = present
                obj = blob(0x200, {0x38: position[0], 0x3C: position[1], 0x40: position[2], 0xA4: 0x1234, 0xB0: 0x77, 0xB4: 0x88}, 0x5A)
                spawned = [0x40500000 + 0x1000 * k for k in range(2)]
                stubs = [ENTITY_CONSTRUCTOR, APPLY_SPAWN, INIT_COLLIDERS, REGISTER, spawn_child(*spawned)]
                vectors.append(scenario(read, entry, size, construct_world(read, obj, entries), stubs, ecx=OBJ, stack=[0x5A5A1234, 0x7C7C7C7C],
                                        registers=dict(FPU), spawned=spawned))
        for position in POSITIONS[5:]:
            entries = [0x40810000, 0x40820000, 0x40830000]
            obj = blob(0x200, {0x38: position[0], 0x3C: position[1], 0x40: position[2]}, 0x5B)
            vectors.append(scenario(read, entry, size, construct_world(read, obj, entries), [ENTITY_CONSTRUCTOR, APPLY_SPAWN, INIT_COLLIDERS,
                                    REGISTER, spawn_child(0x40501000, 0x40502000)], ecx=OBJ, stack=[0, 0xFFFFFFFF], registers=dict(FPU),
                                    spawned=[0x40501000, 0x40502000]))
    factories = [(0x647A08, 0x7B, 0), (0x647CE0, 0x7B, 1), (0x647FD4, 0x7B, 2), (0x6482E0, 0x7B, None)]
    for entry, size, index in factories:
        for allocation in (0, OBJ):
            entries = [0x40810000, 0x40820000, 0x40830000]
            obj = blob(0x200, {0x38: 0x41200000, 0x3C: 0x41A00000, 0x40: 0xC1200000}, 0x5C)
            spawned = [0x40500000, 0x40501000]
            stubs = [alloc(allocation), ENTITY_CONSTRUCTOR, APPLY_SPAWN, INIT_COLLIDERS, REGISTER, spawn_child(*spawned), SIBLING_CONSTRUCTOR]
            vectors.append(scenario(read, entry, size, construct_world(read, obj, entries), stubs, stack=[0x6B6B6B6B], registers=dict(FPU),
                                    allocations=[allocation], spawned=spawned))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The steps and the draws.

def model_world(read, index, frames=0x0B, offset=0.0, model=MODEL, counter=0, vtable=0xB2FE58, textures=None, table_index=None):
    """An object of the model class, the model table, the model with its part table and motion, and the constants."""
    entries = [0x40810000, 0x40820000, 0x40830000]
    entries[index] = model
    obj = blob(0x200, {0: vtable, 0x38: 0x41200000, 0x3C: 0x41A00000, 0x40: 0xC1200000, 0x60: 0x1234, 0xAC: index if table_index is None else table_index,
                       0xB0: bits(offset), 0xB4: counter}, 0x5A)
    cells = {0x42C: PARTS, 0x430: MOTION}
    parts = blob(0xA0, {k: 0x70000000 + k for k in range(0, 0xA0, 4)}, 0x6A)
    motion = blob(0x40, {0xC: FRAMES, **{k: 0x71000000 + k for k in (0, 4, 8, 0x10, 0x14)}}, 0x6B)
    return [(OBJ, obj), (MODEL, blob(0x440, cells, 0x6C)), (PARTS, parts), (MOTION, motion), (FRAMES, blob(0x10, {4: frames}, 0x6D)),
            (GLOBALS, blob(0x90, {0: 0x40800000, 0x6C: 0x40900000, 0x70: 0x40910000, 0x74: 0x40920000, 0x84: entries[0], 0x88: entries[1],
                                  0x8C: entries[2]}, 0x5E)),
            image(read, 0x935B10, 0x40), image(read, 0x935BF4, 4), image(read, 0x935C08, 4), image(read, vtable, 0x30)]


def model_vectors(read):
    """The three steps and the three draws, as two vector lists."""
    vectors = []
    # The counter step of the first class.
    for model in (MODEL, 0):
        for counter in (0, 2, 252, 253, 254, 0x7FFFFFFE, 0xFFFFFFFF, 0x80000000, 0x1234):
            if model == 0 and counter not in (0, 252):
                continue
            vectors.append(scenario(read, 0x647C30, 53, model_world(read, 0, model=model, counter=counter), ecx=OBJ))
    # The scroll steps.
    for entry, size, index in ((0x647ED0, 94, 1), (0x6481C4, 94, 2)):
        vectors.append(scenario(read, entry, size, model_world(read, index, model=0, offset=1.0), ecx=OBJ, registers=dict(FPU)))
        for frames in (0x0B, 1, 0, 0x80000000, 0x80000001, 0xFFFFFFFF):
            for offset in (0.0, 9.7, 9.8, 10.0, 12.0, -3.0, 1e10, float("nan"), float("inf")):
                if frames != 0x0B and offset not in (0.0, 9.8, float("nan")):
                    continue
                vectors.append(scenario(read, entry, size, model_world(read, index, frames=frames, offset=offset), ecx=OBJ, registers=dict(FPU)))
    draw_vectors = []
    # The draws.
    draws = [
        (0x647C68, 118, 0, 0xB2FE58, [Stub(0x82E1E8, args=1)]),
        (0x647F30, 164, 1, 0xB2FE88, [Stub(0x7A954C), Stub(0x7A9558), Stub(0x7A9564), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4)]),
        (0x648224, 186, 2, 0xB2FEB8, [Stub(0x82E760, args=1), Stub(0x830A28, args=3)]),
    ]
    for entry, size, index, vtable, extra in draws:
        draw_vectors.append(scenario(read, entry, size, model_world(read, index, model=0, vtable=vtable), draw_stubs(extra) + [gate(1)], ecx=OBJ,
                                call_007BA468=[1]))
        for verdict in (0, 1, 0x80000000, 0xFF):
            for offset in (0.0, 3.25, float("nan")):
                if verdict != 1 and offset != 3.25:
                    continue
                draw_vectors.append(scenario(read, entry, size, model_world(read, index, offset=offset, vtable=vtable),
                                        draw_stubs(extra) + [gate(verdict)], ecx=OBJ, call_007BA468=[verdict]))
    return vectors, draw_vectors
