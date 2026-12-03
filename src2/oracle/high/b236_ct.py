"""Batch 236, tag ct: 0x00677034..0x00677FBC, the episode 4 bee motion tail, crystal (vtable 0xB37100), door (0xB37300) and desert rock (0xB37400) field objects.

Callees outside the range are logging stubs; the functions inside the range run for real (a factory runs its constructor, the constructors run the model binding and the level selection).
The virtual calls (slots 0x24, 0x44 and 0x144) go through the real vtables of the image, so their targets are stubbed at the addresses the vtables hold.
The x87 control word is the 53-bit one the original runs with. Every float vector stays on quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40200000
ARCHIVE = 0x40300000
ARCHIVE_B = 0x40310000
MOTION = 0x40320000
MOTION_B = 0x40330000
MODEL = 0x40340000
NODE_FIRST = 0x40400000
NODE_FIRST_CHILD = 0x40401000
NODE_SECOND = 0x40410000
NODE_SECOND_CHILD = 0x40411000
CHAIN_A = 0x40420000
CHAIN_B = 0x40421000
CHAIN_C = 0x40422000
RECORD = 0x40500000
SPAWN = 0x40600000
PARENT = 0x40700000

FN_SLOT_IN_VIEW = 0x007BA468
FN_SLOT_SPAWN = 0x007BA33C
FN_DOOR_SLOT_17 = 0x0061C84C

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def image_region(address, length):
    """A region holding the image bytes at their real address."""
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


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(struct.pack("<I", fb(v)) for v in values))


def virtual_slot(vtable, offset):
    """The function the image vtable holds at the given byte offset."""
    return struct.unpack("<I", image(vtable + offset, 4))[0]


CRYSTAL_SLOT_81 = None


def stubs(rets=None):
    """Every callee outside the range; rets maps the ident to its return list."""
    rets = rets or {}

    def ret(ident):
        return rets.get(ident, [0])

    return [
        Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x006111BC, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)),
        Stub(0x00619B10, regs=("ecx",)), Stub(0x006131F4, regs=("ecx",)), Stub(0x0064DF84, regs=("ecx",), args=2, pop=8),
        Stub(0x00619DF0, regs=("ecx",), args=1, pop=4), Stub(0x006132E4, regs=("ecx",), args=1, pop=4),
        Stub(FN_SLOT_SPAWN, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",)),
        Stub(0x008581C5, args=1, ret=ret(0x008581C5)), Stub(0x005CABA4, args=1, ret=ret(0x005CABA4)), Stub(0x005C2F74, args=1),
        Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8610)), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8624)),
        Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8638)),
        Stub(0x00613244, regs=("ecx",), args=1, pop=4, ret=ret(0x00613244)),
        Stub(FN_SLOT_IN_VIEW, regs=("ecx",), args=2, pop=8, ret=ret(FN_SLOT_IN_VIEW)),
        Stub(FN_DOOR_SLOT_17, regs=("ecx",), ret=ret(FN_DOOR_SLOT_17)),
        Stub(CRYSTAL_SLOT_81, regs=("ecx",), ret=ret(CRYSTAL_SLOT_81)),
        Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)),
        Stub(0x0082E760, args=1), Stub(0x00830A28, args=3), Stub(0x0082E8E4, args=1, ret=ret(0x0082E8E4)),
        Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x00814298, args=4, deref=[(1, 12)]),
        Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]), Stub(0x005C9874, args=3, deref=[(1, 12)]),
        Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 16)]), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), Stub(0x008113BC, args=1),
    ]


def run(entry, size, regions, rets=None, ecx=OBJ, stack=()):
    """One scenario; every stub's return list is kept for the replay."""
    stub_list = [stub for stub in stubs(rets) if stub.ident != entry]
    extra = {}
    for stub in stub_list:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, stub_list, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    global CRYSTAL_SLOT_81
    IMAGE["read"] = read
    CRYSTAL_SLOT_81 = virtual_slot(0x00B37100, 0x144)
    write("00677034_ep4_bee_motion.json", bee_vectors())
    write("00677260_ep4_crystal_object.json", crystal_vectors())
    write("0067787C_ep4_door_object.json", door_vectors())
    write("00677CD0_ep4_desert_rock_object.json", rock_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The bee motion tail.

def bee_cells(frame=1.0, end=10.0, speed=1.0, number=0, motion=0x1234, hidden=0x7777):
    """The bee object's cells."""
    return {0x24: 0x2468, 0x34: 0x1357, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4000, 0xC0: frame, 0xC4: end, 0xC8: speed, 0xF8: motion,
            0x32E: ("h", hidden), 0x33C: number}


def bee_regions(cells, archives=(ARCHIVE, ARCHIVE_B), count=30):
    """The object, the two archive globals, the motion record and the unsigned correction table."""
    return [(OBJ, blob(0x344, cells)), words(0xA8FF38, *archives), (MOTION, blob(0x20, {4: count}, seed=0)), (MOTION_B, blob(0x20, {4: count + 1}, seed=0)),
            image_region(0x93AC48, 8)]


def bee_vectors():
    """0x00677034..0x006771DC: the motion restart, the draw, the archive release and loaders."""
    vectors = []
    nan, inf = NAN, INF
    for number in (0, 1):
        for frame, end, speed in ((1.0, 10.0, 1.0), (8.5, 10.0, 1.0), (9.0, 10.0, 1.0), (9.5, 10.0, 1.0), (10.0, 10.0, 1.0), (20.0, 10.0, 0.5), (0.0, 0.0, 0.0),
                                  (-3.0, -2.0, 1.0), (nan, 10.0, 1.0), (1.0, nan, 1.0), (1.0, 10.0, nan), (inf, 10.0, 1.0), (1.0, 0xFF800000, 1.0)):
            for count in (30, 0, 0x7FFFFFFF):
                if count != 30 and (frame, end, speed) not in ((9.5, 10.0, 1.0), (1.0, 10.0, 1.0)):
                    continue
                vectors.append(run(0x00677034, 107, bee_regions(bee_cells(frame, end, speed, number), count=count), {0x005B8638: [MOTION if number == 0 else MOTION_B]}))
    for count in (0x80000000, 0xFFFFFFF0, 0xFFFFFFFF):
        vectors.append(run(0x00677034, 107, bee_regions(bee_cells(9.5, 10.0, 1.0, 0), count=count), {0x005B8638: [MOTION]}))
    for frame in (0.0, 4.5, NAN):
        vectors.append(run(0x006770A0, 64, bee_regions(bee_cells(frame=frame)), {}))
    for mask in range(4):
        archives = (ARCHIVE if mask & 1 else 0, ARCHIVE_B if mask & 2 else 0)
        vectors.append(run(0x006770E0, 44, [words(0xA8FF38, *archives)]))
    vectors.append(run(0x0067710C, 31, [words(0xA8FF2C, 0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE)]))
    for first, second in ((ARCHIVE, ARCHIVE_B), (0, ARCHIVE_B), (ARCHIVE, 0), (0, 0)):
        vectors.append(run(0x0067712C, 173, [words(0xA8FF38, 0xEEEEEEEE, 0xEEEEEEEE), image_region(0x9C9CA4, 8)], {0x008581C5: [first, second]}))
    for alloc in (ARCHIVE, 0):
        vectors.append(run(0x006771DC, 131, [words(0xA8FF40, 0xEEEEEEEE)], {0x008581C5: [alloc]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The crystal object.

def crystal_cells(level=0, hidden=0x0000, flags=0x0000, value=0.0, vtable=0x00B37100):
    """The crystal object's cells."""
    return {0x00: vtable, 0x08: ("h", flags), 0x1C: ("h", 0x3344), 0x24: 0x2468, 0x34: 0x1357, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4000, 0x68: value,
            0x84: 0x5566, 0x32E: ("h", hidden), 0x370: level, 0x348: 0x1111}


def crystal_regions(cells=None, archive=ARCHIVE, parent=PARENT, thresholds=True):
    """The object, the archive and parent globals, the vtable, the thresholds and the descriptor constants."""
    regions = [(OBJ, blob(0x380, cells if cells is not None else crystal_cells())), words(0xA8FF4C, archive), words(0xACA34C, parent),
               image_region(0x00B37100, 0x160), words(0xAAFCA0, 0xA1B2C3D4), words(0xA9C4F4, 0x0BADF00D)]
    if thresholds:
        regions += [image_region(0x93AFC4, 12), image_region(0x9C9CE4, 0x10), image_region(0x93AEE0, 0xE4)]
    return regions


def crystal_vectors():
    """0x00677260..0x006777F8: the destructors, draw, message handler, break effects, factory, constructor, binding, level selection and loaders."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x00677260, 33, crystal_regions(thresholds=False), stack=[flags]))
    vectors.append(run(0x00677284, 135, crystal_regions(thresholds=False)))
    for model, hidden in ((0x1357, 0), (0, 0), (0x1357, 1), (0x1357, 2), (0x1357, 0xFFFF), (0x1357, 0x0001), (0x1357, 0x8001)):
        cells = crystal_cells(hidden=hidden)
        cells[0x34] = model
        vectors.append(run(0x0067730C, 69, crystal_regions(cells, thresholds=False)))
    # The message handler: the message word, the flag and the level.
    for word in (1, 0, 2, 0xFFFF, 0x8001, 0x10001 & 0xFFFF):
        for flag in (0, 1, 0xFFFFFFFF):
            for level in (0, 1, 2, 3, 4, 5, 0xFFFFFFFF):
                if word != 1 and (flag, level) != (1, 3):
                    continue
                if word == 1 and flag != 1 and level not in (0, 3):
                    continue
                cells = crystal_cells(level=level, flags=0xFFFE if level == 2 else 0x0000)
                regions = crystal_regions(cells, thresholds=False) + [(RECORD, blob(0x10, {0: ("h", word)}))]
                vectors.append(run(0x00677354, 208, regions, {CRYSTAL_SLOT_81: [0x55]}, stack=[RECORD, flag]))
    for flags in (0x0001, 0x8000, 0xFFFF):
        cells = crystal_cells(level=3, flags=flags)
        vectors.append(run(0x00677354, 208, crystal_regions(cells, thresholds=False) + [(RECORD, blob(0x10, {0: ("h", 1)}))], stack=[RECORD, 1]))
    # The break effects: each allocation fails or works.
    for allocs in ((0x40800000, 0x40810000, 0x40820000), (0, 0x40810000, 0x40820000), (0x40800000, 0, 0x40820000), (0x40800000, 0x40810000, 0), (0, 0, 0)):
        vectors.append(run(0x00677424, 457, crystal_regions(), {0x005CABA4: list(allocs), 0x005B8610: [0x40910000, 0x40920000, 0x40930000, 0x40940000],
                                                                0x005B8624: [0x40A10000, 0x40A20000, 0x40A30000, 0x40A40000]}))
    vectors.append(run(0x00677424, 457, crystal_regions(archive=0), {0x005CABA4: [0x40800000, 0x40810000, 0x40820000]}))
    for archive in (ARCHIVE, 0):
        vectors.append(run(0x006775F0, 30, [words(0xA8FF4C, archive)]))
    # The factory runs the constructor for real.
    for alloc in (OBJ, 0):
        vectors.append(run(0x00677610, 124, crystal_regions(crystal_cells(value=2.5)), {0x005CABA4: [alloc], 0x005B8610: [0x40910000], 0x005B8624: [0x40A10000]}, stack=[SPAWN]))
    for value, height in ((0.0, 1.0), (2.5, -2.0), (NAN, 0.5), (INF, 1.0), (0x80000000, 3.0)):
        cells = crystal_cells(value=value)
        cells[0x3C] = height
        vectors.append(run(0x0067768C, 187, crystal_regions(cells), {0x005B8610: [0x40910000], 0x005B8624: [0x40A10000]}, stack=[PARENT, SPAWN]))
    vectors.append(run(0x0067768C, 187, crystal_regions(archive=0), {0x005B8610: [0], 0x005B8624: [0]}, stack=[0x1234, 0x5678]))
    for archive in (ARCHIVE, 0):
        vectors.append(run(0x00677748, 37, crystal_regions(thresholds=False, archive=archive), {0x005B8610: [0x40910000], 0x005B8624: [0x40A10000]}))
    for value in (0.0, 0.5, 0.999, 1.0, 1.5, 1.999, 2.0, 2.5, 2.999, 3.0, 3.5, 100.0, -1.0, 0x80000000, NAN, INF, 0xFF800000):
        vectors.append(run(0x00677770, 133, crystal_regions(crystal_cells(value=value))))
    for alloc in (ARCHIVE, 0):
        vectors.append(run(0x006777F8, 131, crystal_regions(thresholds=False, archive=0x11111111), {0x008581C5: [alloc]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The door object.

def door_cells(state=1, latched=0, view=(1.5, 2.5), frame=0.5, motion=0x4444, model=0x1357, count=None):
    """The door object's cells."""
    return {0x00: 0x00B37300, 0x24: 0x2468, 0x34: model, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4000, 0xAC: state, 0xB0: frame, 0xBC: motion,
            0xC0: view[0], 0xC4: view[1], 0xD0: latched}


def door_nodes(first_flags=0xFFFFFFF0, first_child=0x0000000F, second_flags=0x12345678, second_child=0x87654321):
    """The two node chains the draw toggles and the globals that point at them."""
    return [words(0xA8FF58, 0xEEEEEEEE, NODE_FIRST, NODE_SECOND, ARCHIVE),
            (NODE_FIRST, blob(0x40, {0: first_flags, 0x30: NODE_FIRST_CHILD})), (NODE_FIRST_CHILD, blob(0x10, {0: first_child})),
            (NODE_SECOND, blob(0x40, {0: second_flags, 0x30: NODE_SECOND_CHILD})), (NODE_SECOND_CHILD, blob(0x10, {0: second_child}))]


def door_regions(cells=None, archive=ARCHIVE, count=30):
    """The object, the vtable, the archive global, the node chains, the motion record and the constants."""
    regions = [(OBJ, blob(0xE0, cells if cells is not None else door_cells())), image_region(0x00B37300, 0x100), image_region(0x93B038, 0x18),
               image_region(0x9C9D34, 4), (MOTION, blob(0x20, {4: count}, seed=0)), words(0xACA354, PARENT)]
    return regions + door_nodes()[1:] + [words(0xA8FF58, 0xEEEEEEEE, NODE_FIRST, NODE_SECOND, archive)]


def door_vectors():
    """0x0067787C..0x00677C1C: the destructors, the draw callback, the draw, the factory, the constructor and the loaders."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x0067787C, 33, door_regions(), stack=[flags]))
    vectors.append(run(0x006778A0, 102, door_regions()))
    for counter in (0xFFFFFFFF, 0, 1, 2, 3, 4, 5, 6, 7, 0x7FFFFFFF, 0x80000000):
        for flag in (0, 1, 0xFFFFFFFF):
            regions = [words(0xA8FF58, counter)]
            vectors.append(run(0x00677908, 57, regions, stack=[0xAAAA, flag]))
    # The draw: the in-view virtual, the view check, the state and the latch bit.
    base = {FN_SLOT_IN_VIEW: [1], 0x00613244: [1], 0x0082E8E4: [0x00123456]}
    for visible, in_view, state, latched in ((0, 1, 1, 0), (1, 0, 1, 0), (1, 1, 2, 0), (1, 1, 1, 0), (1, 1, 1, 1), (1, 1, 0, 0), (1, 1, 0, 1), (1, 1, 5, 2),
                                             (1, 1, 5, 3), (1, 1, 0xFFFFFFFF, 0x80000001), (7, 0xFF, 1, 0xFFFFFFFE)):
        rets = dict(base)
        rets[FN_SLOT_IN_VIEW] = [visible]
        rets[0x00613244] = [in_view]
        vectors.append(run(0x00677944, 282, door_regions(door_cells(state=state, latched=latched)), rets))
    vectors.append(run(0x00677944, 282, door_regions(door_cells(state=1, latched=1, view=(NAN, 0x80000000))), base))
    for archive in (ARCHIVE, 0):
        vectors.append(run(0x00677A60, 30, door_regions(archive=archive)))
    # The factory runs the constructor for real.
    ctor_rets = {0x005B8610: [0x40910000], 0x005B8624: [0x40A10000], 0x005B8638: [MOTION]}
    for alloc in (OBJ, 0):
        vectors.append(run(0x00677A80, 124, door_regions(door_cells(view=(3.0, 6.0))), {**ctor_rets, 0x005CABA4: [alloc]}, stack=[SPAWN]))
    for archive, count, view in ((ARCHIVE, 30, (3.0, 6.0)), (ARCHIVE, 1, (NAN, 1.0)), (ARCHIVE, 0, (1.0, NAN)), (ARCHIVE, 0x7FFFFFFF, (INF, 0.5)),
                                 (ARCHIVE, 0x80000000, (0.0, 0x80000000)), (ARCHIVE, 0xFFFFFFFF, (-2.0, -9.0)), (0, 30, (3.0, 6.0))):
        vectors.append(run(0x00677AFC, 286, door_regions(door_cells(view=view), archive=archive, count=count), ctor_rets, stack=[PARENT, SPAWN]))
    for alloc in (ARCHIVE, 0):
        regions = [words(0xA8FF58, 0xEEEEEEEE, 0xEEEEEEEE, 0xEEEEEEEE, 0x11111111), (MODEL, blob(0x40, {0x2C: CHAIN_A}, seed=0)),
                   (CHAIN_A, blob(0x40, {0x30: CHAIN_B}, seed=0)), (CHAIN_B, blob(0x40, {0x2C: CHAIN_C}, seed=0)), (CHAIN_C, blob(0x40, {0x2C: 0x40999999}, seed=0))]
        vectors.append(run(0x00677C1C, 177, regions, {0x008581C5: [alloc], 0x005B8610: [MODEL]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The desert rock object.

def rock_cells(kind=2, model=0x1357, record=RECORD):
    """The desert rock object's cells."""
    return {0x00: 0x00B37400, 0x24: 0x2468, 0x34: model, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4000, 0x84: kind, 0xA4: record}


def rock_regions(cells=None, archive=ARCHIVE, radius=4.0):
    """The object, the vtable, the archive and parent globals, the radius record and the constants."""
    return [(OBJ, blob(0xD0, cells if cells is not None else rock_cells())), image_region(0x00B37400, 0x100), words(0xA8FF6C, archive), words(0xACA354, PARENT),
            (RECORD, blob(0x20, {0xC: radius}, seed=0)), image_region(0x93B0A0, 4), image_region(0x9C9E24, 4)]


def rock_vectors():
    """0x00677CD0..0x00677F38: the destructors, draw, factory, constructor, binding and loaders."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        vectors.append(run(0x00677CD0, 33, rock_regions(), stack=[flags]))
    vectors.append(run(0x00677CF4, 102, rock_regions()))
    for model, visible, radius in ((0x1357, 1, 4.0), (0x1357, 0, 4.0), (0, 1, 4.0), (0x1357, 1, NAN), (0x1357, 1, 0.0), (0x1357, 1, INF), (0x1357, 5, -3.5), (0, 0, NAN)):
        vectors.append(run(0x00677D5C, 101, rock_regions(rock_cells(model=model), radius=radius), {FN_SLOT_IN_VIEW: [visible]}))
    for archive in (ARCHIVE, 0):
        vectors.append(run(0x00677DC4, 30, rock_regions(archive=archive)))
    ctor_rets = {0x005B8610: [0x40910000, 0x40910100], 0x005B8624: [0x40A10000, 0x40A10100]}
    templates = image_region(0x9C9D80, 44 * 10)
    for alloc in (OBJ, 0):
        vectors.append(run(0x00677DE4, 124, rock_regions(rock_cells(kind=3)) + [templates], {**ctor_rets, 0x005CABA4: [alloc]}, stack=[SPAWN]))
    for kind in (0, 1, 2, 3, 5):
        vectors.append(run(0x00677E60, 167, rock_regions(rock_cells(kind=kind)) + [templates], ctor_rets, stack=[PARENT, SPAWN]))
    for kind in (0, 4):
        for archive in (ARCHIVE, 0):
            vectors.append(run(0x00677F08, 45, rock_regions(rock_cells(kind=kind), archive=archive), ctor_rets))
    for alloc in (ARCHIVE, 0):
        vectors.append(run(0x00677F38, 131, rock_regions(archive=0x11111111), {0x008581C5: [alloc]}))
    return vectors
