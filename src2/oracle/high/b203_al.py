"""Batch 203, tag al: 0x00640EF8..0x006420A0, the warp ancient field objects (bm_o_warp_ancient.bml).

The model loader and its constants (0x00640EF8, 0x00640F18, 0x00641050, 0x00641538), the party name list window (0x00640FB4,
0x00641014, 0x00641070), the destructors of the base class, five model classes and two burst classes (0x00641180..0x006414E8), the
constructors (0x006415EC..0x00641C18), six factories no function table lists (0x00641574, 0x006416C8, 0x0064181C, 0x00641970, 0x00641AC4,
0x00642028) and the burst step (0x00641CC0).
"""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
VEC = 0x40210000
WIN = 0x40220000
WIN2 = 0x40230000
PARENT = 0xACA350
PART_ARCHIVE = 0xA8F2D8
BURST_ARCHIVE = 0xA8F2D4
BASE_VTABLE = 0xB2ED68

# (deleting destructor, destructor, vtable stored)
DESTRUCTORS = [
    (0x6411A4, 0x6411C8, 0xB2ED98), (0x641280, 0x6412A4, 0xB2EDC8), (0x6412F4, 0x641318, 0xB2EDF8),
    (0x641368, 0x64138C, 0xB2EE28), (0x6413DC, 0x641400, 0xB2EE58), (0x641450, 0x6414E8, 0xB2EE88),
    (0x641474, 0x641498, 0xB2EEB8),
]
# (constructor, factory, vtable, type global, archive entry)
CLASSES = [
    (0x6415EC, 0x641574, 0xB2ED98, 0x9C6F60, 1),
    (0x641740, 0x6416C8, 0xB2EDC8, 0x9C6F64, 4),
    (0x641894, 0x64181C, 0xB2EDF8, 0x9C6F68, 3),
    (0x6419E8, 0x641970, 0xB2EE28, 0x9C6F6C, 6),
    (0x641B3C, 0x641AC4, 0xB2EE58, 0x9C6F70, 5),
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
    write("00640EF8_warp_ancient_model.json", model_vectors(read))
    write("00640FB4_warp_ancient_name_list.json", name_list_vectors(read))
    write("00641180_warp_ancient_destructors.json", destructor_vectors(read))
    write("00641574_warp_ancient_parts.json", part_vectors(read))
    write("00641CC0_warp_ancient_burst.json", burst_vectors(read))


# Shared stubs of the entity and allocation callees.
FREE = Stub(0x5C2F74, args=1)
UNREGISTER = Stub(0x7B4E84, args=1)
RELEASE_COLLIDERS = Stub(0x7B9C8C, regs=("ecx",))
ENTITY_DESTRUCTOR = Stub(0x7B4AEC, regs=("ecx",))
ENTITY_CONSTRUCTOR = Stub(0x7B4B48, regs=("ecx",), args=1, pop=4)
APPLY_SPAWN = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)
INIT_COLLIDERS = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8)
REGISTER = Stub(0x7B4F54, regs=("ecx",))


def alloc(*values):
    """The object allocator."""
    return Stub(0x5CABA4, args=1, ret=list(values))


def archive_stubs(models, textures):
    """The archive entry lookups."""
    return [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=textures)]


# ----------------------------------------------------------------------------------------------------------------------
# The model loader, the constants and the archive release.

def model_vectors(read):
    """0x00640EF8, 0x00640F18, 0x00641050 and 0x00641538."""
    vectors = [
        scenario(read, 0x640EF8, 31, [(0xA8F2A8, blob(12, seed=0x11))]),
        scenario(read, 0x641050, 31, [(0xA8F2C8, blob(12, seed=0x22))]),
    ]
    for allocation in (0x40500000, 0):
        for textures in (0x40600000, 0, 0xFFFFFFFF):
            stubs = [Stub(0x8581C5, args=1, ret=[allocation]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14),
                     Stub(0x8009DC, args=1, ret=[textures])]
            vectors.append(scenario(read, 0x640F18, 154, [(0xA8F2B4, blob(8, seed=0x33))], stubs, allocation=[allocation],
                                    textures=[textures]))
    delete_archive = Stub(0x4066A8, regs=("ecx",), args=1, pop=4)
    for burst in (0, 0x40700000):
        for part in (0, 0x40710000, 0xFFFFFFFF):
            vectors.append(scenario(read, 0x641538, 59, [(BURST_ARCHIVE, dword(burst) + dword(part))], [delete_archive]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The party name list window.

def name_list_stubs(count=3, text=0x40800000, window=WIN, players=(0x40900000,) * 4, names=(0x40910000,) * 4):
    """Every callee of the name list functions."""
    return [
        Stub(0x86B688, args=3), Stub(0x691F70, ret=[count]), Stub(0x7127B0, regs=("ecx",)), Stub(0x73EC50, args=1, ret=[text]),
        Stub(0x714B7C, args=3, ret=[window]), Stub(0x68D5A8, args=1, ret=list(players)), Stub(0x6936B4, regs=("ecx",), ret=list(names)),
        Stub(0x857DEC, args=3), Stub(0x714D34, regs=("ecx",), args=2, pop=8),
    ]


def name_list_extra(count=3, text=0x40800000, window=WIN, players=(0x40900000,) * 4, names=(0x40910000,) * 4):
    """The values the test host replays."""
    return {"counts": [count], "texts": [text], "windows": [window], "players": list(players), "names": list(names)}


def name_list_vectors(read):
    """The constructor, the release and the window build."""
    vectors = []

    def run(entry, size, obj=None, win=None, value=0x1234, stack=(), registers=None, **kw):
        regions = [(OBJ, obj or blob(0x200, seed=0x5A)), (VEC, blob(12, {0: 0x3F800000, 4: 0xC0000000, 8: 0x7FC00000}, 0x66)),
                   (WIN, win or blob(0x100, {0x84: ("h", 0x0101), 8: ("h", 0xFFFF)}, 0x77)),
                   (WIN2, blob(0x100, {0x84: ("h", 0xFFFF), 8: ("h", 0x0014)}, 0x78)), (0xA9C4F4, dword(value))]
        vectors.append(scenario(read, entry, size, regions, name_list_stubs(**kw), ecx=OBJ, stack=stack, registers=registers or {},
                                **name_list_extra(**kw)))

    for radius in (2.0, -3.5, 0.0, 1e20, 1e-30, float("nan"), float("inf"), 0.1):
        run(0x640FB4, 94, obj=blob(0x200, {0x24: 0x40230000, 0x28: 0x11111111}, 0x5B), stack=[VEC, bits(radius)], registers=dict(FPU))
    run(0x640FB4, 94, stack=[VEC, bits(5.0)], registers=dict(FPU), count=0, window=0)
    run(0x640FB4, 94, stack=[VEC, bits(5.0)], registers=dict(FPU), count=12, players=(0, 0x40900000, 0, 0x40900001))

    for window_word in (0, WIN, 0x40230000):
        for flags in (0xFFFF, 0, 0x0004, 0x0010, 0x0014, 0xFFEB):
            win = blob(0x100, {8: ("h", flags)}, 0x79)
            run(0x641014, 57, obj=blob(0x200, {0x24: window_word}, 0x5C), win=win)
    for old in (0, WIN2):
        for window in (WIN, 0):
            for players in ((0x40900000,) * 4, (0, 0, 0, 0), (0x40900000, 0, 0x40900001, 0), (0, 0x40900000, 0, 0x40900002)):
                for word in (0, 0x0101, 0xFFFF, 0x0040, 0x0080):
                    if (window == 0 or old) and (players != (0x40900000,) * 4 or word not in (0, 0xFFFF)):
                        continue
                    win = blob(0x100, {0x84: ("h", word)}, 0x7A)
                    run(0x641070, 269, obj=blob(0x200, {0x24: old}, 0x5D), win=win, window=window, players=players,
                        names=(0x40910000, 0x40910001, 0x40910002, 0x40910003))
    for value in (0, 0xFFFFFFFF):
        run(0x641070, 269, value=value)
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The destructors.

def destructor_vectors(read):
    """The base destructors and the eight deleting destructor / destructor pairs."""
    vectors = []
    stubs = [FREE, UNREGISTER, RELEASE_COLLIDERS, ENTITY_DESTRUCTOR]
    world = [(OBJ, blob(0x100, {0: 0xDEADBEEF}))]
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x641180, 33, world, stubs, ecx=OBJ, stack=[flags]))
    vectors.append(scenario(read, 0x641218, 102, world, stubs, ecx=OBJ))
    for deleting, plain, _ in DESTRUCTORS:
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(scenario(read, deleting, 33, world, stubs, ecx=OBJ, stack=[flags]))
        vectors.append(scenario(read, plain, 77, world, stubs, ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The constructors and the factories.

def construct_world(read, vtable, parent, archive, loaded=None):
    """The object, the vtable slot the constructors call through and the globals they read."""
    return [(OBJ, loaded or blob(0x100)), (PARENT, dword(parent)), image(read, 0x9C6F5C, 0x20), (PART_ARCHIVE, dword(archive)),
            image(read, vtable, 0x40)]


def construct_stubs(models, textures, allocations=None):
    """Every callee of the model constructors (and of the factories when allocations are given)."""
    stubs = [ENTITY_CONSTRUCTOR, APPLY_SPAWN, INIT_COLLIDERS, REGISTER] + archive_stubs(models, textures)
    if allocations is not None:
        stubs.append(alloc(*allocations))
    return stubs


def part_vectors(read):
    """The base constructor, the five model constructors and the six factories."""
    vectors = []
    for index in (0, 1, 5, 0xFFFFFFFF):
        world = construct_world(read, BASE_VTABLE, 0x5A5A1234, 0x40500000, blob(0x100, {0: 0xDEADBEEF, 0xAC: 0x12345678}))
        vectors.append(scenario(read, 0x641C18, 165, world, archive_stubs([0x40800000 + (index & 0xFF)], [0x40810000 + (index & 0xFF)]) + [ENTITY_CONSTRUCTOR],
                                ecx=OBJ, stack=[index], models=[0x40800000 + (index & 0xFF)], textures=[0x40810000 + (index & 0xFF)]))
    for constructor, factory, vtable, _, _ in CLASSES:
        for parent, archive, spawn, model, texture in ((0x5A5A1234, 0x40500000, 0x7C7C7C7C, 0x40800001, 0x40810001),
                                                        (0x11223344, 0x40510000, 0xFFFFFFFF, 0, 0xFFFFFFFF),
                                                        (0, 0, 0, 0x40800003, 0)):
            world = construct_world(read, vtable, parent, archive, blob(0x100, {0: 0xDEADBEEF, 4: 0x1234, 0xAC: 0x77, 0xB0: 0x88}))
            vectors.append(scenario(read, constructor, 220, world, construct_stubs([model], [texture]), ecx=OBJ, stack=[spawn],
                                    models=[model], textures=[texture]))
        for allocation in (0, OBJ):
            world = construct_world(read, vtable, 0x5A5A1234, 0x40500000)
            vectors.append(scenario(read, factory, 0x78, world, construct_stubs([0x40800002], [0x40810002], [allocation]),
                                    stack=[0x6B6B6B6B], models=[0x40800002], textures=[0x40810002], allocations=[allocation]))
    for allocation in (0, OBJ):
        world = construct_world(read, BASE_VTABLE, 0x5A5A1234, 0x40500000)
        vectors.append(scenario(read, 0x642028, 0x78, world, [Stub(0x6420A0, regs=("ecx",), args=1, pop=4), alloc(allocation)],
                                stack=[0x6B6B6B6B], allocations=[allocation]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The burst step.

def burst_vectors(read):
    """0x00641CC0: the pause check, the going-off state, the switch flag and the nine effects."""
    vectors = []
    nine = [0x40800000 + k for k in range(9)]
    nine_textures = [0x40810000 + k for k in range(9)]
    all_allocations = [0x40A00000 + 0x1000 * k for k in range(9)]

    def run(paused=0, state=0, flag=5, switch=1, word=0x1234, allocations=tuple(all_allocations), position=(0x3F800000, 0x40000000, 0xC0400000),
            angle=0x1234, archive=0x40600000, parent=0x5A5A1234):
        obj = blob(0x100, {0: BASE_VTABLE, 8: word | 0xAAAA0000, 0x38: position[0], 0x3C: position[1], 0x40: position[2], 0x60: angle,
                           0xB4: state, 0xB8: flag})
        world = [(OBJ, obj), (PARENT, dword(parent)), (BURST_ARCHIVE, dword(archive)), image(read, 0x934C60, 0xCC)]
        stubs = [Stub(0x4F7C84, ret=[paused]), Stub(0x8113BC, args=1), Stub(0x816EEC, args=1, ret=[switch]),
                 Stub(0x814298, args=4, deref=[(1, 12)]), Stub(0x50B510, args=2, deref=[(0, 12)]),
                 Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                 Stub(0x82EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, struct.pack("<3I", 0x3F800000, 0xBF000000, 0x40400000))]),
                 Stub(0x82DA80), Stub(0x82EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
                 Stub(0x6441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 76)]), alloc(*allocations)] + archive_stubs(nine, nine_textures)
        vectors.append(scenario(read, 0x641CC0, 871, world, stubs, ecx=OBJ, paused=[paused], switch=[switch], allocations=list(allocations),
                                models=nine, textures=nine_textures))

    for paused in (0, 1, 2, 0xFFFFFFFF):
        run(paused=paused)
    for state in (1, 2, 3, 0xFFFFFFFF):
        for word in (0x1234, 0xFFFE, 0xFFFF, 0):
            run(state=state, word=word)
    for flag in (0, 5, 0xFF, 0x100, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0x1FF):
        for switch in (0, 1, 2, 0x101, 0x100):
            if flag in (0, 0x1FF) and switch not in (0, 1):
                continue
            run(flag=flag, switch=switch)
    for allocations in ([0] * 9, [0x40A00000, 0, 0x40A10000, 0, 0x40A20000, 0x40A30000, 0, 0, 0x40A40000]):
        run(allocations=tuple(allocations))
    for position, angle, archive, parent in (((0, 0x7FC00000, 0x80000000), 0xFFFF, 0x40610000, 0), ((0xFFFFFFFF, 1, 2), 0, 0, 0xFFFFFFFF),
                                             ((0x42C80000, 0xC2C80000, 0x3F800000), 0x80000000, 0xFFFFFFFF, 0x12345678)):
        run(position=position, angle=angle, archive=archive, parent=parent)
    return vectors
