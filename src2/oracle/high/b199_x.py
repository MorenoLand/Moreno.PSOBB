"""Batch 199, tag x: 0x00632F80..0x00634208, the liwa rock field objects (bm_o_rock_cave / fe_obj_liwa family).

Eight model classes on two base constructors (0x006338E8, 0x00633B80): destructor pairs and the intermediate destructor 0x0063323C
(0x00632F80..0x0063333C), the draw slots (0x006333A4, 0x00633438), the archive release (0x006333FC), the break effects and step
(0x00633480..0x00633734), the constructors (0x00633830..0x006340D8) and nine factories no function table lists (0x006337B8,
0x00633920, 0x00633A50, 0x00633BA0, 0x00633CD0, 0x00633E00, 0x00633F30, 0x00634060, 0x00634190).
"""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

OBJ = 0x40200000
PARENT = 0xACA350
ARCHIVES = 0xA8F044
VT_BASE = {0x6338E8: 0xB2BBE0, 0x633B80: 0xB2BC18}

# (constructor, factory, vtable, owner global, archive index, base constructor)
CLASSES = [
    (0x633830, 0x6337B8, 0xB2BCC0, 0x9C6360, 2, 0x6338E8),
    (0x633998, 0x633920, 0xB2BD68, 0x9C6364, 2, 0x6338E8),
    (0x633AC8, 0x633A50, 0xB2BE10, 0x9C6368, 5, 0x633B80),
    (0x633C18, 0x633BA0, 0xB2BEB8, 0x9C636C, 2, 0x6338E8),
    (0x633D48, 0x633CD0, 0xB2BCF8, 0x9C6370, 1, 0x6338E8),
    (0x633E78, 0x633E00, 0xB2BDA0, 0x9C6374, 1, 0x6338E8),
    (0x633FA8, 0x633F30, 0xB2BE48, 0x9C6378, 4, 0x633B80),
    (0x6340D8, 0x634060, 0xB2BEF0, 0x9C637C, 1, 0x6338E8),
]
# (deleting destructor, destructor, vtable stored)
DESTRUCTORS = [
    (0x632F80, 0x632FA4), (0x63300C, 0x633030), (0x633098, 0x6330BC), (0x633124, 0x633148),
    (0x6331B0, 0x6331D4), (0x63328C, 0x6332B0), (0x633318, 0x63333C),
]
VT_BREAK = 0xB2BC60


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def generate(read):
    """Write the four fixtures."""
    write("00632F80_liwa_rock_destructors.json", destructor_vectors(read))
    write("006333A4_liwa_rock_draw.json", draw_vectors(read))
    write("00633480_liwa_rock_break.json", break_vectors(read))
    write("006337B8_liwa_rock_constructors.json", constructor_vectors(read))


FREE = Stub(0x5C2F74, args=1)
UNREGISTER = Stub(0x7B4E84, args=1)
RELEASE_COLLIDERS = Stub(0x7B9C8C, regs=("ecx",))
ROCK_BASE = Stub(0x632B0C, regs=("ecx",))
ROCK_BASE_VARIANT = Stub(0x632C74, regs=("ecx",))
FIELD_CTOR = Stub(0x7B4B48, regs=("ecx",), args=1, pop=4)
APPLY_SPAWN = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)
INIT_COLLIDERS = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8)
UPDATE_COLLIDERS = Stub(0x7B999C, args=1)
REGISTER = Stub(0x7B4F54, regs=("ecx",))
NULLSUB = Stub(0x61CDB0, regs=("ecx",))


def archive_stubs(models, textures):
    """The archive entry lookups."""
    return [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=textures)]


def alloc(*values):
    """The object allocator."""
    return Stub(0x5CABA4, args=1, ret=list(values))


# ----------------------------------------------------------------------------------------------------------------------
# The destructors.

def destructor_vectors(read):
    """The seven deleting destructor / destructor pairs and the intermediate destructor."""
    vectors = []
    stubs = [FREE, UNREGISTER, RELEASE_COLLIDERS, ROCK_BASE, ROCK_BASE_VARIANT]
    for deleting, plain in DESTRUCTORS:
        for flags in (0, 1, 2, 3, 0xFFFFFFFE):
            vectors.append(scenario(read, deleting, 33, [(OBJ, blob(0x100))], stubs, ecx=OBJ, stack=[flags]))
        vectors.append(scenario(read, plain, 102, [(OBJ, blob(0x100))], stubs, ecx=OBJ))
    vectors.append(scenario(read, 0x63323C, 77, [(OBJ, blob(0x100))], stubs, ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The draws and the archive release.

def draw_vectors(read):
    """The two draw slots and the archive release."""
    vectors = []
    drawing = [Stub(0x82D7B0), Stub(0x82DA80), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
               Stub(0x829CC8, regs=("ecx",)), Stub(0x831758, regs=("ecx",))]
    for vtable, entry, size, hooks in ((0xB2BBE0, 0x6333A4, 86, True), (0xB2BC18, 0x633438, 72, False)):
        for check in (0, 1, 7, 0xFFFFFFFF):
            obj = blob(0x100, {0: vtable, 0x24: 0x40510000, 0x34: 0x40520000, 0x60: 0x1234, 0xAC: 0x43FA0000 + check, 0xB0: 0x42200000})
            stubs = [Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=[check]), NULLSUB] + drawing
            vectors.append(scenario(read, entry, size, [(OBJ, obj), image(read, vtable, 0x40)], stubs, ecx=OBJ, check=[check]))
    delete_archive = Stub(0x4066A8, regs=("ecx",), args=1, pop=4)
    for effect_archive in (0, 0x40600000):
        for archive in (0, 0x40610000):
            vectors.append(scenario(read, 0x6333FC, 59, [(ARCHIVES, dword(effect_archive) + dword(archive))], [delete_archive]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The break effects, the break sound and the step.

def break_vectors(read):
    """The effect spawn, the break, the sound and the step."""
    vectors = []
    effect_stubs = [Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                    Stub(0x82EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, struct.pack("<3I", 0x3F800000, 0xBF000000, 0x40400000))]),
                    Stub(0x82DA80), Stub(0x82EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
                    Stub(0x6441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 76)])]
    tables = image(read, 0x933080, 0xC8)
    for position, angle, allocations, effect_archive in (((0x3F800000, 0x40000000, 0xC0400000), 0x1234, [0x40700000] * 6, 0x40600000),
                                                         ((0, 0x7FC00000, 0x80000000), 0xFFFF, [0x40700000, 0, 0x40710000, 0, 0x40720000, 0x40730000], 0x40610000),
                                                         ((0xFFFFFFFF, 1, 2), 0, [0] * 6, 0x40620000)):
        obj = blob(0x100, {0x38: position[0], 0x3C: position[1], 0x40: position[2], 0x60: angle})
        models = [0x40800000 + k for k in range(6)]
        textures = [0x40810000 + k for k in range(6)]
        stubs = effect_stubs + archive_stubs(models, textures) + [alloc(*allocations)]
        world = [(OBJ, obj), tables, (PARENT, dword(0x5A5A1234)), (ARCHIVES, dword(effect_archive) + dword(0))]
        vectors.append(scenario(read, 0x633480, 629, world, stubs, ecx=OBJ, allocations=allocations, models=models, textures=textures))

    for position in ((0x3F800000, 0x40000000, 0x40400000), (0xFFFFFFFF, 0, 0x7FC00000)):
        obj = blob(0x100, {0: VT_BREAK, 0x38: position[0], 0x3C: position[1], 0x40: position[2]})
        vectors.append(scenario(read, 0x6336F8, 34, [(OBJ, obj), image(read, VT_BREAK, 0x50)],
                                [Stub(0x63371C, regs=("ecx",)), Stub(0x50B510, args=2, deref=[(0, 12)])], ecx=OBJ))
    for x, y, z in ((0x3F800000, 0x40000000, 0x40400000), (0xFFFFFFFF, 0, 0x7FC00000)):
        obj2 = blob(0x100, {0x38: x, 0x3C: y, 0x40: z})
        vectors.append(scenario(read, 0x63371C, 22, [(OBJ, obj2)], [Stub(0x814298, args=4, deref=[(1, 12)])], ecx=OBJ))

    step_stubs = [NULLSUB, Stub(0x633480, regs=("ecx",)), Stub(0x6336F8, regs=("ecx",))]
    cases = [
        # (paused, broken, flag id, switch result, word at +8)
        (1, 0, 5, 0, 0x1234),
        (1, 1, 5, 1, 0x1234),
        (0, 1, 5, 0, 0x1234),
        (0, 1, 5, 1, 0xFFFE),
        (0, 2, 5, 1, 0x1234),
        (0, 2, 5, 0, 0x1234),
        (0, 3, 0xFF, 1, 0x1234),
        (0, 0, 0xFF, 0x101, 0x1234),
        (0, 0, 0, 0x100, 0x1234),
        (0, 0, 7, 2, 0x1234),
        (0, 0, 0x100, 1, 0x1234),
        (0, 0, 0xFFFFFFFF, 1, 0x1234),
        (0, 0, 0x80000000, 1, 0x1234),
        (0, 0, 0x7FFFFFFF, 1, 0x1234),
        (0, 0xFFFFFFFF, 9, 1, 0x1234),
    ]
    for paused, broken, flag, switch, word in cases:
        obj3 = blob(0x100, {0: VT_BREAK, 8: word | 0xAAAA0000, 0xB4: broken, 0xB8: flag})
        stubs = step_stubs + [Stub(0x4F7C84, ret=[paused]), Stub(0x8113BC, args=1), Stub(0x816EEC, args=1, ret=[switch])]
        vectors.append(scenario(read, 0x633734, 132, [(OBJ, obj3), image(read, VT_BREAK, 0x50)], stubs, ecx=OBJ, paused=[paused], switch=[switch]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The constructors and the factories.

def construct_world(read, vtable, parent, archive, obj=None):
    """The object, the vtable slot the constructor calls through and the globals the constructors read."""
    return [(OBJ, obj or blob(0x100)), (PARENT, dword(parent)), image(read, 0x9C6354, 0x2C), (ARCHIVES, dword(0) + dword(archive)),
            image(read, vtable, 0x40)]


def construct_stubs(models, textures, allocations=None):
    """Every callee of the model constructors (and of the factories when allocations are given)."""
    stubs = [FIELD_CTOR, APPLY_SPAWN, INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER] + archive_stubs(models, textures)
    if allocations is not None:
        stubs.append(alloc(*allocations))
    return stubs


def constructor_vectors(read):
    """The base constructors, the eight model constructors and the nine factories."""
    vectors = []
    for base, vtable in VT_BASE.items():
        for parent, archive in ((0x5A5A1234, 0x40500000), (0, 0xFFFFFFFF)):
            world = construct_world(read, vtable, parent, archive)
            vectors.append(scenario(read, base, 55 if base == 0x6338E8 else 29, world, [FIELD_CTOR], ecx=OBJ))
    for constructor, factory, vtable, owner, index, base in CLASSES:
        for parent, archive, spawn, model, texture in ((0x5A5A1234, 0x40500000, 0x7C7C7C7C, 0x40800001, 0x40810001),
                                                        (0x11223344, 0x40510000, 0xFFFFFFFF, 0, 0xFFFFFFFF)):
            world = construct_world(read, vtable, parent, archive)
            vectors.append(scenario(read, constructor, 183, world, construct_stubs([model], [texture]), ecx=OBJ, stack=[spawn],
                                    models=[model], textures=[texture]))
        for allocation in (0, OBJ):
            world = construct_world(read, vtable, 0x5A5A1234, 0x40500000)
            vectors.append(scenario(read, factory, 0x78, world, construct_stubs([0x40800002], [0x40810002], [allocation]),
                                    stack=[0x6B6B6B6B], models=[0x40800002], textures=[0x40810002], allocations=[allocation]))
    for allocation in (0, OBJ):
        world = construct_world(read, 0xB2BCC0, 0x5A5A1234, 0x40500000)
        vectors.append(scenario(read, 0x634190, 0x78, world, [Stub(0x634208, regs=("ecx",), args=1, pop=4), alloc(allocation)],
                                stack=[0x6B6B6B6B], allocations=[allocation]))
    return vectors
