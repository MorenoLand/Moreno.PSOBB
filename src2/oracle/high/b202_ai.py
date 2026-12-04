"""Batch 202, tag ai: 0x0063DDC0..0x0063EBBC, the jungle nokogiri saw and blade field objects.

The saw (vtable 0x00B2DCA0, bm_obj_jungle_nokogiri.bml): destructors, constructor, switch virtuals, archive accessors, loader and releaser
(0x0063DDC0..0x0063E250). The blade (vtable 0x00B2E060): draw callback, area sounds, target search, entity notification, child
spawn, step, advance, draws and the spawn parameter setup (0x0063E270..0x0063EA98), plus the three sibling deleting destructors.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

X87_DOUBLE = 0x027F

OBJ = 0x40200000
VTABLE = 0x40300000
TARGET = 0x40400000
PLAYER = 0x40410000
DATA = 0x40420000
MOTION = 0x40430000
POBJ = 0x40440000
PVTABLE = 0x40450000
NODES = 0x40500000
ENTITY1 = 0x40600000
ENTITY2 = 0x40610000
ENTITY_VTABLE = 0x40620000
EFFECT = 0x40700000
ARCHIVE = 0x40800000

SAW_VTABLE = 0xB2DCA0
CANNED = struct.pack("<3I", 0x3F800000, 0xBF000000, 0x40400000)

# Real functions whose first bytes the harness patches with stubs, used as virtual call targets.
SLOT_A, SLOT_B, SLOT_C, SLOT_D, SLOT_E = 0x5C5024, 0x418C60, 0x779C64, 0x779C90, 0x779CD8


def fbits(value):
    """The raw dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def run(read, entry, size, regions, stubs, **kw):
    """One scenario with the stubs' return values recorded as the vector's rets (hex ident: values)."""
    rets = {f"{s.ident:08X}": s.ret for s in stubs if s.ret != [0]}
    return scenario(read, entry, size, regions, stubs, rets=rets, **kw)


def generate(read):
    """Write the fixtures."""
    write("0063DDC0_nokogiri_saw.json", saw_vectors(read))
    write("0063E270_nokogiri_blade.json", blade_vectors(read))
    write("0063E444_nokogiri_target.json", target_vectors(read))
    write("0063E594_nokogiri_spawn.json", spawn_vectors(read))
    write("0063E72C_nokogiri_step.json", step_vectors(read))
    write("0063E834_nokogiri_draw.json", draw_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------
# The saw.

FREE = Stub(0x5C2F74, args=1)
BASE_DTOR = Stub(0x6131F4, regs=("ecx",))


def saw_vectors(read):
    """The saw's destructors, constructor, virtuals, accessors, loader and releaser."""
    vectors = []
    vectors.append(run(read, 0x63DE5C, 77, [(OBJ, blob(0x100))], [BASE_DTOR], ecx=OBJ))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE):
        vectors.append(run(read, 0x63E22C, 33, [(OBJ, blob(0x100))], [FREE, BASE_DTOR], ecx=OBJ, stack=[flags]))
    for entry, callee in ((0x63E1C0, 0x63CFCC), (0x63E1E4, 0x63D400), (0x63E208, 0x63D8DC)):
        for flags in (0, 1, 2, 0xFFFFFFFF):
            vectors.append(run(read, entry, 33, [(OBJ, blob(0x100))], [FREE, Stub(callee, regs=("ecx",))], ecx=OBJ, stack=[flags]))

    construct = [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), Stub(0x63DC68, regs=("ecx",))]
    for parent, record in ((0x5A5A1234, 0x6B6B6B6B), (0, 0xFFFFFFFF)):
        regions = [(OBJ, blob(0x100)), image(read, 0x9C6A50, 4), image(read, SAW_VTABLE, 0x78)]
        vectors.append(run(read, 0x63DEAC, 161, regions, construct, ecx=OBJ, stack=[parent, record]))

    # The switch virtuals.
    for switch, flag, pair, mode in ((0, 1, 0x12345678, 0), (5, 0, 0xFFFF0000, 0x00010000), (255, 0x101, 0, 0x0000FFFF),
                                     (256, 2, 0xFFFFFFFF, 0xFFFFFFFF), (0xFFFF, 0xFFFFFF01, 0x00010001, 0x00020000),
                                     (200, 0, 0x7FFF8000, 0x80000000)):
        obj = blob(0x100, {0x84: 0xAAAA0000 | switch, 0x88: pair, 0x8C: mode})
        vectors.append(run(read, 0x63DDC0, 153, [(OBJ, obj)], [Stub(0x816EEC, args=1, ret=[flag])], ecx=OBJ))
    for switch, flag in ((0, 1), (7, 0), (0xFFFF, 0x301)):
        obj = blob(0x100, {0: SAW_VTABLE, 0xE8: 0xBBBB0000 | switch})
        stubs = [Stub(0x63DA54, regs=("ecx",)), Stub(0x63DCD0, regs=("ecx",)), Stub(0x816EEC, args=1, ret=[flag])]
        vectors.append(run(read, 0x63DF50, 63, [(OBJ, obj), image(read, SAW_VTABLE, 0x78)], stubs, ecx=OBJ))
    for check in (1, 0, 2, 0xFFFFFFFF):
        stubs = [Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=[check]), Stub(0x61CDB0, regs=("ecx",))]
        vectors.append(run(read, 0x63DF90, 36, [(OBJ, blob(0x100, {0: SAW_VTABLE})), image(read, SAW_VTABLE, 0x78)], stubs, ecx=OBJ))

    # The archive accessors.
    for entry, callee in ((0x63DFB4, 0x5B8624), (0x63DFCC, 0x5B8638), (0x63DFE4, 0x5B8610)):
        for archive in (0, ARCHIVE):
            for index in (0, 0xFFFFFFFF):
                stubs = [Stub(callee, regs=("ecx",), args=1, pop=4, ret=[0x40900001])]
                vectors.append(run(read, entry, 23, [(0xA8F1F8, dword(archive))], stubs, stack=[index]))

    # The releaser, the loader and the parameter reset.
    for archive in (0, ARCHIVE):
        vectors.append(run(read, 0x63DFFC, 82, [(0xA8F1F8, blob(0x2C, {0: archive}))], [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    nodes = [0x40910000 + 0x10 * k for k in range(8)]
    for allocation, model3, model4 in ((0, 0, 0), (ARCHIVE, 0x40920000, 0x40930000), (ARCHIVE, 0, 0x40930000),
                                       (ARCHIVE, 0x40920000, 0), (ARCHIVE, 0, 0)):
        stubs = [Stub(0x8581C5, args=1, ret=[allocation]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=20), Stub(0x5B90D0, regs=("ecx",)),
                 Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[model3, model4]), Stub(0x78E9B0, args=2, ret=nodes)]
        vectors.append(run(read, 0x63E050, 366, [(0xA8F1F8, blob(0x2C))], stubs))
    vectors.append(run(read, 0x63E250, 31, [(0xA8F234, blob(0x10))], []))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The blade: callback, area sounds, release.

PLAY_OWNED = Stub(0x8144B0, args=5, ret=[0x40A00001], deref=[(2, 12)])
PLAY_AT = Stub(0x814298, args=4, ret=[0x40A00002], deref=[(1, 12)])


def blade_vectors(read):
    """The draw callback, the two area sounds and the player release."""
    vectors = []
    for pass_id, current in ((3, 3), (3, 4), (0, 0)):
        vectors.append(run(read, 0x63E270, 24, [(0xA8F24C, dword(current))], [Stub(0x82DAB0), Stub(0x82DBAC)], stack=[pass_id]))
    for entry, size, owned in ((0x63E288, 149, True), (0x63E320, 141, False)):
        for area in (0x16, 0x17, 0x19, 0x1B, 0x1C, 0x1D, 0x1E, 0x21, 0x22, 0x23, 0x24, 0xFFFFFFFF):
            stubs = [Stub(0x807AC0, ret=[area]), PLAY_OWNED if owned else PLAY_AT]
            obj = blob(0x400, {0x38: 0x3F800000, 0x3C: 0x40000000, 0x40: 0xC0400000, 0x360: 0x12345678})
            vectors.append(run(read, entry, size, [(OBJ, obj)], stubs, ecx=OBJ))

    # The player release.
    cases = [
        # (mode, target, id, local, player, held, flags)
        (1, 0, 0, 0, 0, 0, 0),
        (1, 1, 5, 0, 0, 0, 0),
        (1, 1, 5, 0, 1, 1, 0xFFFFFFFF),
        (1, 1, 5, 0, 1, 2, 0x00020000),
        (0, 0, 0, 0, 0, 0, 0),
        (0, 1, 3, 4, 1, 1, 0),
        (0, 1, 3, 3, 0, 0, 0),
        (0, 1, 3, 3, 1, 0xFFFFFFFF, 0),
        (2, 1, 3, 3, 1, 0, 0),
    ]
    for mode, has_target, ident, local, has_player, held, flags in cases:
        target = TARGET if has_target else 0
        player = PLAYER if has_player else 0
        stubs = [Stub(0x770738, regs=("ecx",), ret=[target]), Stub(0x6DC358, ret=[mode]), Stub(0x68D5A8, args=1, ret=[player]),
                 Stub(0x685514, regs=("ecx",))]
        regions = [(OBJ, blob(0x100)), (0xA9C4F4, dword(local)), (TARGET, blob(0x100, {0x1C: 0xCCCC0000 | ident})),
                   (PLAYER, blob(0x400, {0x33C: held, 0x30: flags if flags else 0xFFFFFFFF}))]
        vectors.append(run(read, 0x63E3B0, 148, regions, stubs, ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The target search and the entity notification.

def target_vectors(read):
    """The target search and the entity notification."""
    vectors = []
    cases = [
        # (id, target, mode, local, radius, ground, data, distance, area)
        (0xFFFF, 0, 0, 0, 15.0, 5.0, 50.0, 0x17),
        (3, 0, 0, 0, 15.0, 5.0, 50.0, 0x17),
        (3, 1, 1, 0, 15.0, 5.0, 50.0, 0x17),
        (3, 1, 0, 3, 15.0, 5.0, 50.0, 0x1E),
        (3, 1, 0, 4, 15.0, 5.0, 50.0, 0x22),
        (3, 1, 2, 3, 15.0, 5.0, 50.0, 0x1C),
        (3, 1, 1, 3, 15.0, 5.0, 100.0, 0x17),
        (3, 1, 1, 3, 15.0, 5.0, 200.0, 0x17),
        (3, 1, 1, 3, 15.0, 5.0, float("nan"), 0x17),
        (7, 1, 1, 7, 15.0, 20.0, 10.0, 0x23),
        (7, 1, 0, 7, 0.5, 0.25, 0.0625, 0x24),
    ]
    for ident, has_target, mode, local, radius, ground, distance, area in cases:
        target = TARGET if has_target else 0
        stubs = [Stub(0x7706B0, regs=("ecx",), args=1, pop=4), Stub(0x7714CC, regs=("ecx",), args=2, pop=8, ret=[ident]),
                 Stub(0x770738, regs=("ecx",), ret=[target]), Stub(0x68D5A8, args=1, ret=[PLAYER]), Stub(0x6DC358, ret=[mode]),
                 Stub(0x7A9180, args=2, st0=True, ret=[0x7FC00000 if distance != distance else fbits(distance)], deref=[(0, 12), (1, 12)]),
                 Stub(0x6937C8, regs=("ecx",), args=4, pop=16, deref=[(0, 12)]), Stub(0x807AC0, ret=[area]), PLAY_OWNED]
        obj = blob(0x400, {0x33C: fbits(radius), 0x340: fbits(15.0), 0x344: 0xAAAA0000, 0x38: 0x3F800000, 0x3C: 0x40000000, 0x40: 0x40400000})
        regions = [(OBJ, obj), (0xA9C4F4, dword(local)), (TARGET, blob(0x100, {0xA4: DATA, 0x38: 0x41000000, 0x3C: 0x41100000, 0x40: 0x41200000})),
                   (DATA, blob(0x40, {0xC: fbits(ground)}))]
        vectors.append(run(read, 0x63E444, 223, regions, stubs, ecx=OBJ, registers={"fpcw": X87_DOUBLE}))

    # The entity notification.
    live_all = [1] * 16

    def mixed_live(slots):
        return [0 if slot == 0 or index % 5 == 4 else 1 for index, slot in enumerate(slots)]

    for slots, live, state, factor, kind in (
            ([ENTITY1] * 16, live_all, 2, fbits(1.5), 0x1234),
            ([ENTITY1, ENTITY2, 0] * 5 + [ENTITY1], None, 7, fbits(-2.0), 0x1234),
            ([ENTITY1, ENTITY2] * 8, None, 0xFFFFFFFF, 0x7FC00000, 0x1234),
            ([ENTITY1] * 16, live_all, 5, 0, 0x1234),
            ([ENTITY1] * 16, live_all, 4, 0x80000000, 0x4321)):
        live = live or mixed_live(slots)
        regions = [(OBJ, blob(0x400, {0x358: state, 0x35C: factor})), (0xAAD6E0, b"".join(dword(s) for s in slots)), (0x9CB9A8, dword(kind)),
                   (ENTITY1, blob(0x100, {0: ENTITY_VTABLE, 4: 0x1234})), (ENTITY2, blob(0x100, {0: ENTITY_VTABLE, 4: 0x7777})),
                   (ENTITY_VTABLE, blob(0x100, {0x60: SLOT_A, 0x68: SLOT_B}))]
        stubs = [Stub(0x6EA71C, args=1, ret=live), Stub(SLOT_A, regs=("ecx",), args=6, pop=0x18, st0=True, ret=[fbits(0.75)]),
                 Stub(SLOT_B, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(read, 0x63E524, 110, regions, stubs, ecx=OBJ, stack=[0x5555]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The child spawn.

def spawn_vectors(read):
    """The child spawn: six children, their matrices and sprites, and the area sound."""
    vectors = []
    cases = [
        # (area, allocations, effects, position, angle)
        (0x17, [ARCHIVE + 0x1000 * k for k in range(6)], [EFFECT] * 6, (0x3F800000, 0x40000000, 0xC0400000), 0x1234),
        (0x1E, [0, ARCHIVE + 0x1000, 0, ARCHIVE + 0x3000, ARCHIVE + 0x4000, 0], [EFFECT, 0, EFFECT, EFFECT, 0, EFFECT], (0, 0x7FC00000, 0x80000000), 0xFFFF),
        (0x22, [0] * 6, [0] * 6, (0xFFFFFFFF, 1, 2), 0),
    ]
    for area, allocations, effects, position, angle in cases:
        models = [0x40B00000 + 0x100 * k for k in range(6)]
        stubs = [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x5CABA4, args=1, ret=allocations),
                 Stub(0x6649BC, regs=("ecx",), args=2, pop=8, relative=True, deref=[(1, 0x58)]),
                 Stub(0x830CD8, regs=("ecx",), relative=True),
                 Stub(0x8316B4, regs=("ecx", "edx"), relative=True, deref=[("edx", 12)]),
                 Stub(0x82D8BC, regs=("ecx", "edx"), relative=True),
                 Stub(0x830AA0, regs=("ecx", "edx"), args=1, pop=4, relative=True, deref=[("edx", 12)], fills=[(0, CANNED)]),
                 Stub(0x50B510, args=2, relative=True, ret=effects, deref=[(0, 12)]),
                 Stub(0x807AC0, ret=[area]), Stub(0x814298, args=4, ret=[0x40A00002], deref=[(1, 12)])]
        obj = blob(0x400, {0x38: position[0], 0x3C: position[1], 0x40: position[2], 0x60: angle})
        regions = [(OBJ, obj), image(read, 0x934480, 0x4C), image(read, 0x9C6A60, 0x78), (0xA8F250, dword(0x40C00000)),
                   (0xA8F254, dword(0x40D00000)), (EFFECT, blob(0x100))]
        vectors.append(run(read, 0x63E594, 408, regions, stubs, ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The step and the advance.

def blade_vtable():
    """The custom vtable of the blade objects used by the step and the setup."""
    return blob(0x200, {0x114: SLOT_C, 0x5C: SLOT_D, 0x164: SLOT_E})


def step_vectors(read):
    """The step and the frame advance."""
    vectors = []
    for timer, area, has_target in ((5, 0x17, 1), (1, 0x1C, 1), (0x80000000, 0x22, 0), (0, 0x17, 1), (0, 0x17, 0), (0xFFFFFFFD, 0x1E, 1)):
        target = TARGET if has_target else 0
        stubs = [Stub(0x7B52C4, regs=("ecx",), args=2, pop=8), Stub(0x7B51C4), Stub(0x7B6894, regs=("ecx",)),
                 Stub(SLOT_C, regs=("ecx",), args=1, pop=4), Stub(0x770738, regs=("ecx",), ret=[target]),
                 Stub(SLOT_D, regs=("ecx",), args=2, pop=8, st0=True, ret=[fbits(1.0)]), Stub(0x6946A8, args=2),
                 Stub(0x807AC0, ret=[area]), PLAY_OWNED]
        obj = blob(0x400, {0: VTABLE, 0xA4: DATA, 0x350: timer, 0x38: 0x3F800000, 0x3C: 0x40000000, 0x40: 0x40400000})
        regions = [(OBJ, obj), (VTABLE, blade_vtable()), (DATA, blob(0x40))]
        vectors.append(run(read, 0x63E72C, 120, regions, stubs, ecx=OBJ))

    advance = [
        # (frame, speed, count)
        (8.5, 0.25, 10),
        (8.5, 0.5, 10),
        (8.9, 0.25, 10),
        (0.0, 0.0, 1),
        (0.5, 0.25, 1),
        (5.0, 1.0, 0),
        (float("nan"), 1.0, 10),
        (-3.0, -1.0, 10),
        (3.0e9, 0.0, 0x80000001),
        (2.0e9, 0.0, 0x80000001),
    ]
    for frame, speed, count in advance:
        stubs = [Stub(0x77A1F4, regs=("ecx",)), Stub(0x7B52EC, regs=("ecx",), args=2, pop=8), Stub(0x7B52C4, regs=("ecx",), args=2, pop=8),
                 Stub(0x7706B0, regs=("ecx",), args=1, pop=4), Stub(0x7714CC, regs=("ecx",), args=2, pop=8, ret=[0xFFFF])]
        frame_bits = 0x7FC00000 if frame != frame else fbits(frame)
        obj = blob(0x400, {0xC0: frame_bits, 0xC8: fbits(speed), 0xF8: MOTION, 0x30: 0xFFFFFFFF, 0x32E: 0xAAAA, 0x33C: fbits(15.0)})
        regions = [(OBJ, obj), (MOTION, blob(0x40, {4: count})), image(read, 0x9344D0, 8)]
        vectors.append(run(read, 0x63E7A4, 144, regions, stubs, ecx=OBJ, registers={"fpcw": X87_DOUBLE}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The draws.

def node(flags, model, child=0, sibling=0):
    """A model node record (0x34 bytes)."""
    cells = {0: flags, 4: model, 8: 0x3F800000, 0xC: 0x40000000, 0x10: 0x40400000, 0x14: 0x3F000000, 0x18: 0x3E800000, 0x1C: 0x3E000000,
             0x20: 0x40800000, 0x24: 0x40A00000, 0x28: 0x40C00000, 0x2C: child, 0x30: sibling}
    return blob(0x34, cells)


def tree(*nodes):
    """Nodes laid out consecutively (0x40 bytes apart) from NODES."""
    data = bytearray(0x40 * len(nodes))
    for index, body in enumerate(nodes):
        data[0x40 * index: 0x40 * index + len(body)] = body
    return (NODES, bytes(data))


def at(index):
    """The address of node number index."""
    return NODES + 0x40 * index


TREE_STUBS = [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x830DF8, regs=("ecx", "edx"), deref=[("ecx", 12)]),
              Stub(0x831290, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x8321D8, args=1), Stub(0x82DA80), Stub(0x501FB8, args=1),
              Stub(0x829CC8, regs=("ecx",)), Stub(0x5022DC, args=1), Stub(0x5022A0)]


def draw_vectors(read):
    """The model draw, the node tree draws and the spawn parameter setup."""
    vectors = []
    po_vtable = blob(0x40, {8: SLOT_C, 0xC: SLOT_D, 0x10: SLOT_E})
    cases = [
        # (frame, last, id, value, pass object)
        (7, 6, 0x0F, 0x20, 1),
        (7, 7, 0x0F, 0x20, 1),
        (7, 6, 0, 0x20, 1),
        (7, 6, 0x0F, 0xFFFFFFFF, 1),
        (7, 6, 0x0F, 0x20, 0),
        (7, 7, 0x0F, 0x20, 0),
    ]
    for frame, last, ident, value, has_object in cases:
        passes = POBJ if has_object else 0
        stubs = [Stub(0x829CC8, regs=("ecx",)), Stub(0x835F78, regs=("ecx",)), Stub(0x83A308, args=1), Stub(0x82D7B0),
                 Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x7A9350),
                 Stub(0x7A94A0, args=1), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x7A94B0), Stub(0x7A9318),
                 Stub(0x82DBAC), Stub(0x7A9380), Stub(0x82DAB0), Stub(0x82DA80), Stub(0x83603C),
                 Stub(SLOT_C, regs=("ecx",), args=2, pop=8), Stub(SLOT_D, regs=("ecx",), args=1, pop=4), Stub(SLOT_E, regs=("ecx",))]
        obj = blob(0x400, {0x34: 0x40E00000, 0x38: 0x3F800000, 0x3C: 0x40000000, 0x40: 0x40400000, 0x60: 0x4321, 0xC0: fbits(2.5), 0xF8: 0x40E10000})
        regions = [(OBJ, obj), (0xA8F240, struct.pack("<5I", passes, value, last, ident, 0x40F00000)), (0xA9C4EC, dword(frame)),
                   (POBJ, blob(0x40, {0: PVTABLE})), (PVTABLE, po_vtable)]
        vectors.append(run(read, 0x63E834, 314, regions, stubs, ecx=OBJ))

    # The node tree draw.
    trees = [
        (0, [node(0, 0x40E00000)]),
        (0, [node(0x1F, 0x40E00001, child=at(1)), node(0, 0x40E00002)]),
        (0, [node(0x20, 0x40E00003, child=at(1), sibling=at(3)), node(0, 0x40E00004, sibling=at(2)), node(2, 0x40E00005),
             node(4, 0x40E00006)]),
        (1, [node(0, 0x40E00007)]),
        (1, [node(8, 0x40E00008, child=at(1)), node(0x10, 0x40E00009, child=at(2)), node(0, 0x40E0000A)]),
        (0, [node(0x08, 0x40E0000B, child=at(1)), node(0x17, 0x40E0000C)]),
    ]
    for flag, nodes in trees:
        obj = blob(0x400, {0x354: flag})
        vectors.append(run(read, 0x63E970, 186, [(OBJ, obj), tree(*nodes), (0xA8F250, dword(0x40F00000))], TREE_STUBS, ecx=OBJ, stack=[at(0)]))

    # The object draw.
    draw_stubs = [Stub(0x7A9350), Stub(0x7A94A0, args=1), Stub(0x82DBAC), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x7A94B0), Stub(0x7A9318),
                  Stub(0x82DAB0), Stub(0x482A10, ret=[0])]
    for flag, debug in ((0, 0), (1, 0), (1, 0x123)):
        stubs = [s for s in TREE_STUBS if s.ident not in (0x82D8BC,)] + draw_stubs
        stubs = [Stub(0x482A10, ret=[debug]) if s.ident == 0x482A10 else s for s in stubs]
        obj = blob(0x400, {0x34: at(0), 0x38: 0x3F800000, 0x3C: 0x40000000, 0x40: 0x40400000, 0x60: 0x1234, 0x354: flag})
        vectors.append(run(read, 0x63EA2C, 108, [(OBJ, obj), tree(node(0, 0x40E00000)), (0xA8F250, dword(0x40F00000))], stubs, ecx=OBJ))

    # The spawn parameter setup.
    setups = [
        # (speed, length, flag, reach, index)
        (0.05, 0, 0, -1.0, -1),
        (float("nan"), 1, 1, 0.0, 0),
        (0.1, 30, 5, 2.5, 3),
        (5.0, 60, 0xFFFFFFFD, float("nan"), 5),
        (10.0, 100, 1, 7.0, 9),
        (20.0, 0xFFFFFFFB, 0, 1.0, 4),
        (0.1, 2, 1, 3.0, 0x80000000),
    ]
    for speed, length, flag, reach, index in setups:
        speed_bits = 0x7FC00000 if speed != speed else fbits(speed)
        reach_bits = 0x7FC00000 if reach != reach else fbits(reach)
        obj = blob(0x400, {0: VTABLE, 0x68: speed_bits, 0x6C: reach_bits, 0x84: length, 0x88: flag, 0x8C: index})
        regions = [(OBJ, obj), (VTABLE, blade_vtable()), image(read, 0x9344E8, 0x18), image(read, 0x934508, 0x10)]
        stubs = [Stub(SLOT_E, regs=("ecx",), args=1, pop=4, st0=True, ret=[fbits(0.625)])]
        vectors.append(run(read, 0x63EA98, 289, regions, stubs, ecx=OBJ, registers={"fpcw": X87_DOUBLE}))
    return vectors
