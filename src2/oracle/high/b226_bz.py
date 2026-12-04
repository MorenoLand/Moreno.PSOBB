"""Batch 226, tag bz: 0x006679A4..0x00668918, the player bitmask range object (vtable 0xB34AA8), the narrow and wide fade model objects (0xB34C48, 0xB34C78),
their archive loaders and the held task objects (vtables 0xB34FC0 through 0xB352E0).

0x00667AB4, 0x00667EC8 and 0x00668194 are the factories no function table lists. Every callee outside the range is a stub.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": X87_DOUBLE}
OBJ = 0x40200000
OBJ2 = 0x40210000
SPAWN = 0x40220000
ARCH = 0x40230000
CHILD = 0x40240000
FADE_VT = 0x40250000
HOLDER = 0x40260000
PLAYER = 0x40300000
NaN = 0x7FC00000
INF = 0x7F800000
NEG_INF = 0xFF800000


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword (floats become single-precision bits)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, (fbits(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size, cells=None):
    """A region copied from the image with dword overrides by address."""
    data = bytearray(read(address, size))
    for target, value in (cells or {}).items():
        struct.pack_into("<I", data, target - address, value & 0xFFFFFFFF)
    return (address, bytes(data))


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(v) for v in values))


def run(entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), fills=None):
    """One vector under the 53-bit x87 precision the client runs with; stub results and filled buffers are recorded for the replay."""
    extra = {}
    rets = {"%08X" % s.ident: [v & 0xFFFFFFFF for v in s.ret] for s in stubs if any(s.ret)}
    if rets:
        extra["rets"] = rets
    if fills:
        extra["fills"] = {"%08X" % ident: list(values) for ident, values in fills.items()}
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


IMAGE = {}

NEW = 0x8581C5
ALLOC = 0x5CABA4


def generate(read):
    """Write every fixture of this module."""
    IMAGE["read"] = read
    counts = {
        "archives": archive_vectors(read),
        "bitmask": bitmask_vectors(read),
        "fade_narrow": fade_vectors(read, NARROW),
        "fade_wide": fade_vectors(read, WIDE),
        "held": held_vectors(read),
    }
    print("vector counts:", counts)


# ---------------------------------------------------------------------------------------------------------------------------------
# The archive loaders, releasers and the tuning initializer.

def archive_vectors(read):
    """0x006679A4, 0x00667C3C, 0x0066809C, 0x00668368, 0x00668388 and 0x0066840C."""
    vectors = []
    globals_region = (0xA8FC70, blob(0x30, seed=0x77))
    construct = Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)
    for allocation in (ARCH, 0):
        for texture in (0x41234560, 0):
            stubs = [Stub(NEW, args=1, ret=[allocation]), construct, Stub(0x8009DC, args=1, ret=[texture])]
            vectors.append(run(0x6679A4, 154, [globals_region], stubs))
    for entry in (0x668388, 0x66840C):
        for allocation in (ARCH, 0):
            vectors.append(run(entry, 131, [globals_region], [Stub(NEW, args=1, ret=[allocation]), construct]))
    for entry in (0x66809C, 0x668368):
        for archive in (ARCH, 0):
            slots = {0x66809C: 0xA8FC94, 0x668368: 0xA8FC90}
            region = (0xA8FC70, bytearray(blob(0x30, seed=0x77)))
            struct.pack_into("<I", region[1], slots[entry] - 0xA8FC70, archive)
            vectors.append(run(entry, 30, [(region[0], bytes(region[1]))], [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    vectors.append(run(0x667C3C, 31, [globals_region]))
    write("006679A4_field_effect_archives.json", vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# The player bitmask range object (vtable 0xB34AA8).

ENTITY_CONSTRUCT = Stub(0x7B4B48, regs=("ecx",), args=1, pop=4)
APPLY_SET_DATA = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)
ENTITY_DESTROY = Stub(0x7B4AEC, regs=("ecx",))
FREE = Stub(0x5C2F74, args=1)


def player_region(k, area, x=1.5, y=2.5, z=-3.5):
    """Player k with its area word at +0x3F0 and a position at +0x38."""
    return (PLAYER + 0x1000 * k, blob(0x800, {0x3F0: area, 0x38: x, 0x3C: y, 0x40: z}, 0x5A))


def player_ptr(k):
    """The address of player k."""
    return PLAYER + 0x1000 * k


def bitmask_vectors(read):
    """0x00667A40, 0x00667A64, 0x00667AB4, 0x00667B30 and 0x00667BB4."""
    vectors = []
    vtable = image(read, 0xB34AA8, 0x40)
    type_global = image(read, 0x9C93F4, 4)
    for k, (parent, spawn, field68, word8) in enumerate([(0x6000, 0x7000, 1.5, 0x0000), (0x6001, 0x7001, NaN, 0xFFFF), (0, 0, 0, 0x0010), (0xFFFFFFFF, 0xABCDEF01, 0xFFFFFFFF, 0x1234)]):
        obj = blob(0xC0, {0x68: field68, 0xAC: 0x11111111})
        obj = obj[:8] + struct.pack("<H", word8) + obj[10:]
        vectors.append(run(0x667B30, 132, [(OBJ, obj), vtable, type_global], [ENTITY_CONSTRUCT, APPLY_SET_DATA], ecx=OBJ, stack=[parent, spawn]))
    parent_global = (0xACA350, dword(0xABCD0001))
    for allocation in (OBJ, 0):
        for spawn in (0x7777, 0):
            stubs = [Stub(ALLOC, args=1, ret=[allocation]), ENTITY_CONSTRUCT, APPLY_SET_DATA]
            vectors.append(run(0x667AB4, 124, [(OBJ, blob(0xC0, {0x68: 2.5})), vtable, type_global, parent_global], stubs, stack=[spawn]))
    for flags in (0, 1, 2, 3):
        vectors.append(run(0x667A40, 33, [(OBJ, blob(0xC0))], [ENTITY_DESTROY, FREE], ecx=OBJ, stack=[flags]))
    vectors.append(run(0x667A64, 77, [(OBJ, blob(0xC0))], [ENTITY_DESTROY], ecx=OBJ))
    vectors += check_vectors()
    write("00667A40_player_bitmask_range.json", vectors)
    return len(vectors)


def check_stubs(players, scenes, distances):
    """The callees of the player check: the player lookup, the scene query, the distance (a float in st0) and the bit setters."""
    return [Stub(0x68D5A8, args=1, ret=players), Stub(0x7A61A4, ret=scenes), Stub(0x78EA50, args=2, st0=True, ret=distances, deref=[(0, 12), (1, 12)]),
            Stub(0x825FE0, args=1), Stub(0x825FF4, args=1)]


def check_vector(radius=5.0, limit=1, areas=(7, 7, 7, 7), players=None, scenes=(0xB,), distances=(100.0,), suppress=0, area=7):
    """One run of the check: the object at OBJ with the given radius and flag word, four players of the given areas."""
    players = [player_ptr(k) for k in range(4)] if players is None else players
    distances = [d if isinstance(d, int) else fbits(d) for d in distances]
    regions = [(OBJ, blob(0xC0, {0xAC: radius, 0x84: limit, 0x38: 9.0, 0x3C: 8.0, 0x40: 7.0})), words(0xA95624, suppress), words(0xAAFCA0, area)]
    regions += [player_region(k, areas[k]) for k in range(4)]
    return run(0x667BB4, 136, regions, check_stubs(players, list(scenes), distances), ecx=OBJ)


def check_vectors():
    """The player check: every guard both ways and the radius and distance edges."""
    vectors = [
        check_vector(),
        check_vector(limit=0),
        check_vector(distances=(4.0, 25.0, 0x41C7FFFF, 0x41C80001)),
        check_vector(distances=(NaN, INF, NEG_INF, -1.0)),
        check_vector(scenes=(0xB, 0xA, 0xC, 0xB)),
        check_vector(players=[player_ptr(0), 0, player_ptr(2), 0], scenes=(0xB, 0xB)),
        check_vector(suppress=1),
        check_vector(suppress=2),
        check_vector(areas=(7, 8, 7, 0xFFFFFFFF)),
        check_vector(radius=0.0, distances=(0.0, -1.0, 0.0, -0.0)),
        check_vector(radius=NaN),
        check_vector(radius=1e30, distances=(INF, 1e38, INF, 0x7F7FFFFF)),
        check_vector(radius=-3.0, distances=(9.0, 8.999999, 9.5, 0.0)),
        check_vector(radius=1e-30, distances=(0.0, 1e-45, -0.0, 1.0)),
        check_vector(radius=0x00000001, distances=(0.0, 1e-45, 1.0, 0.0)),
        check_vector(players=[0, 0, 0, 0], scenes=(0xB,)),
    ]
    return vectors


# ---------------------------------------------------------------------------------------------------------------------------------
# The fade model objects (vtables 0xB34C48 and 0xB34C78).

NARROW = dict(vtable=0xB34C48, type_global=0x9C9428, threshold=0x939914, archive=0xA8FC94, collider=0x9C9430, name="narrow", dtor=(0x667C5C, 0x667C80),
              draw=0x667DF0, draw_size=215, factory=0x667EC8, ctor=0x667F44, ctor_size=343, file="00667C5C_fade_model_narrow.json")
WIDE = dict(vtable=0xB34C78, type_global=0x9C942C, threshold=0x9398FC, archive=0xA8FC90, collider=0x9C945C, name="wide", dtor=(0x667D20, 0x667D44),
            draw=0x6680BC, draw_size=215, factory=0x668194, ctor=0x668210, ctor_size=343, file="00667D20_fade_model_wide.json")

FADE_STUBS = dict(
    unregister=Stub(0x7B4E84, args=1), release_colliders=Stub(0x7B9C8C, regs=("ecx",)), destroy_fade=Stub(0x5770EC, regs=("ecx",)))


def fade_vectors(read, spec):
    """The deleting destructor, destructor, draw, factory and constructor of one fade model class (the step of the shared slot with the narrow one)."""
    vectors = []
    vtable = image(read, spec["vtable"], 0x40)
    fade_vtable = words(FADE_VT, *([0x5A5A5A5A] * 6), 0x577194, 0x57955C)
    # Destructors.
    destructor_stubs = [FADE_STUBS["unregister"], FADE_STUBS["release_colliders"], FADE_STUBS["destroy_fade"], ENTITY_DESTROY]
    for child_word in (None, 0x0000, 0x1234, 0xFFFE):
        child = 0 if child_word is None else CHILD
        regions = [(OBJ, blob(0xD0, {0xC8: child})), (CHILD, blob(0x10, {0: 0x1111, 8: child_word or 0}))]
        vectors.append(run(spec["dtor"][1], 159, regions, destructor_stubs, ecx=OBJ))
    for flags in (0, 1):
        regions = [(OBJ, blob(0xD0, {0xC8: CHILD})), (CHILD, blob(0x10, {8: 0x0020}))]
        vectors.append(run(spec["dtor"][0], 33, regions, destructor_stubs + [FREE], ecx=OBJ, stack=[flags]))
    if spec["name"] == "narrow":
        vectors.append(run(0x667DE4, 12, [(OBJ, blob(0xD0))], [Stub(0x5771A4, regs=("ecx",))], ecx=OBJ))
    # Draw.
    for gate, z, build, below, threshold, archive in [(0, 1.0, 0, 1, 5.0, ARCH), (1, 10.0, 0, 1, 5.0, ARCH), (1, 5.0, 0, 1, 5.0, ARCH), (1, 1.0, 0, 1, 5.0, ARCH),
                                                      (1, NaN, 0, 1, 5.0, ARCH), (1, INF, 0, 0, 5.0, ARCH), (1, NEG_INF, 0, 1, 5.0, ARCH), (1, 10.0, 1, 1, 5.0, ARCH),
                                                      (1, 1.0, 2, 0, 5.0, ARCH), (1, 10.0, 0, 1, NaN, ARCH), (1, -1e-45, 0, 1, -0.0, 0), (7, 10.0, 0xFFFFFFFF, 5, 5.0, ARCH)]:
        z_bits = z if isinstance(z, int) else fbits(z)
        regions = [(OBJ, blob(0xD0, {0: spec["vtable"], 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234, 0xAC: FADE_VT})), vtable, fade_vtable,
                   words(spec["threshold"], threshold if isinstance(threshold, int) else fbits(threshold)), words(spec["archive"], archive)]
        stubs = [Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=[gate]),
                 Stub(0x830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)], fills=[(0, dword(0x12345678) + dword(0x9ABCDEF0) + dword(z_bits))]),
                 Stub(0x577234, regs=("ecx",)), Stub(0x57723C, regs=("ecx",)), Stub(0x6DC358, ret=[build]), Stub(0x577244, regs=("ecx",), ret=[below]),
                 Stub(0x577194, regs=("ecx",)), Stub(0x57955C, regs=("ecx",)), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=[0x4455AA00]),
                 Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                 Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[0x66554433]), Stub(0x831758, regs=("ecx",)), Stub(0x82DA80)]
        vectors.append(run(spec["draw"], spec["draw_size"], regions, stubs, ecx=OBJ, fills={0x830AA0: [0x12345678, 0x9ABCDEF0, z_bits]}))
    # Constructor and factory.
    spawn = (SPAWN, bytes((index * 7 + 3) & 0xFF for index in range(0x40)))
    construct_stubs = [ENTITY_CONSTRUCT, Stub(0x57713C, regs=("ecx",)), APPLY_SET_DATA, Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B999C, args=1),
                       Stub(0x7B4F54, regs=("ecx",)), Stub(0x65F960, args=1, ret=[0xABCD1234], deref=[(0, 0x3C)]), Stub(0x57739C, regs=("ecx",))]
    type_global = image(read, spec["type_global"], 4)
    for k, handle in enumerate((0xABCD1234, 0)):
        stubs = [s for s in construct_stubs if s.ident != 0x65F960] + [Stub(0x65F960, args=1, ret=[handle] if handle else [0], deref=[(0, 0x3C)])]
        vectors.append(run(spec["ctor"], spec["ctor_size"], [(OBJ, blob(0xD0)), spawn, vtable, type_global], stubs, ecx=OBJ, stack=[0x6000 + k, SPAWN]))
    parent_global = (0xACA350, dword(0xABCD0001))
    for allocation in (OBJ, 0):
        stubs = [Stub(ALLOC, args=1, ret=[allocation])] + construct_stubs
        vectors.append(run(spec["factory"], 124, [(OBJ, blob(0xD0)), spawn, vtable, type_global, parent_global], stubs, stack=[SPAWN]))
    write(spec["file"], vectors)
    return len(vectors)


# ---------------------------------------------------------------------------------------------------------------------------------
# The held task objects (vtables 0xB34FC0 through 0xB352E0).

TASK = 0x7127B000
MEMBER = 0x40270000


def release_stubs(player=PLAYER, query=0):
    """The callees of the held task release."""
    return [Stub(0x7127B0, regs=("ecx",)), Stub(0x68D5A8, args=1, ret=[player]), Stub(0x716BA0, args=1, ret=[query]), Stub(0x791748, args=1)]


def held_object(task=0, player_id=0x0001, member=0, seed=0xEE):
    """A held task object: the task at +0xB0, the player id word at +0xB8 and the window holder at +0xC4."""
    data = bytearray(blob(0x100, {0xB0: task, 0xC4: member}, seed))
    struct.pack_into("<H", data, 0xB8, player_id)
    return (OBJ, bytes(data))


def held_globals(read, mask=0x00000011, local=0x1234):
    """The globals and tables the held task functions read."""
    return [words(0xA0F674, mask), words(0xA9C4F4, local), image(read, 0xB35020, 0x60), image(read, 0xB350E0, 0x40),
            (PLAYER, blob(0x800, {0x630: 0x00F00000}, 0x5A))]


def held_vectors(read):
    """The held task release, the base destructors and the derived deleting destructors."""
    vectors = []
    globals_regions = held_globals(read)
    base = [ENTITY_DESTROY, FREE]
    holder = [Stub(0x641014, regs=("ecx",)), Stub(0x857E98, args=1)]
    slot = Stub(0x668DB8, regs=("ecx",), args=1, pop=4)
    # The release.
    for task, player_id, player, query in [(0, 1, PLAYER, 0), (TASK, 1, PLAYER, 0), (TASK, 0xFFFF, PLAYER, 5), (TASK, 3, 0, 0), (TASK, 0, 0, 0xFFFFFFFF), (TASK, 2, PLAYER, 1)]:
        vectors.append(run(0x668638, 106, [held_object(task, player_id)] + globals_regions, release_stubs(player, query), ecx=OBJ))
    # The base destructors.
    for entry, size, stack, extra_stubs in [(0x6685DC, 92, (), []), (0x668560, 121, (), [slot]), (0x6684B4, 33, (0,), []), (0x6684B4, 33, (1,), []),
                                           (0x6684D8, 33, (0,), [slot]), (0x6684D8, 33, (1,), [slot]), (0x6684FC, 100, (0,), [slot]), (0x6684FC, 100, (1,), [slot]),
                                           (0x6684FC, 100, (2,), [slot]), (0x6684FC, 100, (3,), [slot])]:
        for task in ((0, TASK) if not stack or stack[0] in (0, 1) else (TASK,)):
            stubs = release_stubs(PLAYER, 0) + base + extra_stubs
            vectors.append(run(entry, size, [held_object(task, 2)] + globals_regions, stubs, ecx=OBJ, stack=list(stack)))
    # The window holder deleting destructor.
    for flags in (0, 1, 2):
        vectors.append(run(0x668490, 33, [(MEMBER, blob(0x40))], holder, ecx=MEMBER, stack=[flags]))
    # The window object destructor and the derived classes.
    destructors = [(0x66873C, 127), (0x6686EC, 77), (0x6687E0, 77), (0x6688C8, 77), (0x668878, 77)]
    deleting = [(0x6686A4, 33), (0x6686C8, 33), (0x6687BC, 33), (0x668830, 33), (0x668854, 33)]
    stubs = release_stubs(PLAYER, 3) + base + holder
    for entry, size in destructors:
        for member, task in ((MEMBER, TASK), (0, TASK), (MEMBER, 0)) if entry == 0x66873C else ((MEMBER, TASK),):
            regions = [held_object(task, 2, member), (MEMBER, blob(0x40))] + globals_regions
            vectors.append(run(entry, size, regions, stubs, ecx=OBJ))
    for entry, size in deleting:
        for flags, member in ((0, 0), (1, MEMBER)) if entry != 0x6686A4 else ((0, 0), (1, MEMBER), (2, MEMBER), (3, 0)):
            regions = [held_object(TASK, 2, member), (MEMBER, blob(0x40))] + globals_regions
            vectors.append(run(entry, size, regions, stubs, ecx=OBJ, stack=[flags]))
    write("00668490_held_task_objects.json", vectors)
    return len(vectors)
