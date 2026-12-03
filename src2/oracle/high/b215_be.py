"""Batch 215, tag be: 0x00652714..0x006535F8, the shatter-pair objects (vtables 0x00B31860 and 0x00B319C0) and the node-tree door object (0x00B31BC0).

The shatter-pair base constructor (0x00652714), the breakable class (constructor 0x00652E34, model loader 0x00652804, debug readout 0x006527D0, draw
0x00652948, state announcement 0x006529B4, break request 0x00652AA8, fragment spawn 0x00652B38, factory 0x00652DB8, tuning globals 0x00652EF8 and the two archive
creations 0x00652F18 and 0x00652FB4) and the node-tree door (destructors 0x00653038 and 0x0065305C, draws 0x006530C4, 0x006530DC, 0x00653164 and 0x00653240,
debug readout 0x00653308, archive release 0x0065332C, constructor 0x006533C8, factory 0x0065334C, steps 0x006534CC and 0x006535BC). Callees outside the range are stubs.
"""

import struct

from vectors import write
from vectors_low import Stub, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OBJ2 = 0x40210000
VIRT = 0x40800000
VIRT_TARGET = 0x7BA600
TABLE = 0x40500000
LINKED = 0x40510000
NODE_A = 0x40600000
NODE_B = 0x40600100
NODE_C = 0x40600200
NODE_D = 0x40600300
NODE_E = 0x40600400
ARCH = 0x40700000
ARCH2 = 0x40710000
MOTION = 0x40720000
STATE_A = 0x40730000
STATE_B = 0x40731000

PRIMARY_ARCHIVE = 0xA8F698
PRIMARY_TEXTURES = 0xA8F694
ALTERNATE_ARCHIVE = 0xA8F6A0
PARENT_TASK = 0xACA350
STATE_TABLE = 0xAB02BC
AREA = 0xAAFCA0
LOCAL = 0xA9C4F4
NODE_ARCHIVE = 0xA8F704
NODE_FIRST = 0xA8F700
NODE_SECOND = 0xA8F6FC
RENDER_FLAGS = 0xAF034C
SAVED_FLAGS = 0xAAB518
NODE_VTABLE = 0xB31BC0


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes (seed filled) with offset: dword cells; a ("h", value) cell is a word."""
    data = bytearray([seed]) * size
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def cell(address, value):
    """A four byte global region."""
    return (address, struct.pack("<I", value & 0xFFFFFFFF))


# Every shatter-pair callee with its calling convention.
SHATTER = {
    0x64DF84: dict(regs=("ecx",), args=2, pop=8),
    0x7B4F54: dict(regs=("ecx",)),
    0x7B9A88: dict(regs=("ecx",), args=2, pop=8),
    0x5B8610: dict(regs=("ecx",), args=1, pop=4),
    0x5B8624: dict(regs=("ecx",), args=1, pop=4),
    0x61CDB0: dict(args=3),
    0x829CC8: dict(regs=("ecx",)),
    0x82D7B0: dict(),
    0x82DA80: dict(),
    0x82D838: dict(regs=("ecx",)),
    0x82D8BC: dict(regs=("ecx", "edx")),
    0x82FA0C: dict(regs=("ecx",), args=3, pop=12),
    0x831758: dict(regs=("ecx",)),
    0x82DBAC: dict(),
    0x82DAB0: dict(),
    0x7B5038: dict(regs=("ecx",), args=1, pop=4, deref=[(0, 4)]),
    0x8003E0: dict(regs=("ecx",), deref=[("ecx", 16)]),
    0x7B52EC: dict(regs=("ecx",), args=2, pop=8),
    0x8113BC: dict(args=1),
    0x50B7A4: dict(args=3),
    0x5CABA4: dict(args=1),
    0x6441F4: dict(regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]),
    0x64DE10: dict(regs=("ecx",)),
    0x8581C5: dict(args=1),
    0x5B7A84: dict(regs=("ecx",), args=5, pop=0x14),
    VIRT_TARGET: dict(regs=("ecx",)),
}

# Every node-tree door callee with its calling convention.
NODE = {
    0x7B4E84: dict(args=1),
    0x7B9C8C: dict(regs=("ecx",)),
    0x619B10: dict(regs=("ecx",)),
    0x619DF0: dict(regs=("ecx",), args=1, pop=4),
    0x5C2F74: dict(args=1),
    0x5CABA4: dict(args=1),
    0x7BA33C: dict(regs=("ecx",), args=1, pop=4),
    0x61C84C: dict(regs=("ecx",)),
    0x7BA468: dict(regs=("ecx",), args=2, pop=8),
    0x7B9A88: dict(regs=("ecx",), args=2, pop=8),
    0x7B999C: dict(args=1),
    0x7B4F54: dict(regs=("ecx",)),
    0x5B8610: dict(regs=("ecx",), args=1, pop=4),
    0x5B8624: dict(regs=("ecx",), args=1, pop=4),
    0x5B8638: dict(regs=("ecx",), args=1, pop=4),
    0x4066A8: dict(regs=("ecx",), args=1, pop=4),
    0x61CDB0: dict(args=3),
    0x81A588: dict(args=2),
    0x829CC8: dict(regs=("ecx",)),
    0x82D7B0: dict(),
    0x82DA80: dict(),
    0x82D838: dict(regs=("ecx",)),
    0x82D8BC: dict(regs=("ecx", "edx")),
    0x830DF8: dict(regs=("ecx", "edx")),
    0x831290: dict(regs=("ecx",)),
    0x8321D8: dict(args=1),
    0x82DBAC: dict(),
    0x82DAB0: dict(),
    0x82D710: dict(args=1, deref=[(0, 16)]),
    0x83BD00: dict(regs=("ecx", "edx"), args=1, pop=4),
    0x6134C8: dict(regs=("ecx",), args=1, pop=4),
    0x7B52C4: dict(regs=("ecx",), args=2, pop=8),
    0x807AC0: dict(),
    0x814298: dict(args=4),
}


def run(read, callees, entry, size, regions, rets=None, stack=(), ecx=OBJ):
    """One vector: every callee stubbed, rets maps a callee address to its successive return values."""
    rets = rets or {}
    stubs = [Stub(address, ret=rets.get(address) or [0], **kwargs) for address, kwargs in callees.items()]
    extra = {f"call_{address:08X}": list(values) for address, values in rets.items()}
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=list(stack), registers=dict(FPU), **extra)


def shatter(read, entry, size, regions, **kwargs):
    """A shatter-pair vector."""
    return run(read, SHATTER, entry, size, regions, **kwargs)


def node(read, entry, size, regions, **kwargs):
    """A node-tree door vector."""
    return run(read, NODE, entry, size, regions, **kwargs)


def generate(read):
    """Write the fixtures."""
    write("00652714_shatter_pair_construct.json", construct_vectors(read))
    write("00652948_shatter_pair_draw.json", draw_vectors(read))
    write("00652EF8_shatter_pair_archives.json", archive_vectors(read))
    write("00653038_node_tree_door_lifecycle.json", lifecycle_vectors(read))
    write("006530C4_node_tree_door_draw.json", node_draw_vectors(read))
    write("006534CC_node_tree_door_step.json", step_vectors(read))


# ---------------------------------------------------------------------------------------------------------------------------------------------
# Shatter pair
# ---------------------------------------------------------------------------------------------------------------------------------------------

def shatter_object(cells=None):
    """The shatter-pair object record."""
    base = {0x24: 0x2468, 0x38: bits(1.5), 0x3C: bits(-2.25), 0x40: bits(100.0), 0x60: 0x4000, 0x80: 0, 0x84: 0x77, 0x88: 0, 0x32E: ("h", 0)}
    base.update(cells or {})
    return (OBJ, blob(0x400, base))


def parent_globals(read):
    """The word and height globals the constructors read."""
    return [image(read, 0x9C7930, 0x20)]


def archive_globals(primary, alternate, textures=0x5151):
    """The archive globals the model loader reads."""
    return [cell(PRIMARY_ARCHIVE, primary), cell(ALTERNATE_ARCHIVE, alternate), cell(PRIMARY_TEXTURES, textures)]


def construct_vectors(read):
    """0x00652714 .. 0x00652E34: the constructors, the model loader, the debug readout and the factory."""
    vectors = []
    positions = [(1.5, -2.25, 100.0), (0.0, 0.0, 0.0), (3.0e38, 3.4028235e38, -3.0e38), (-1.0e-30, 5.5, 7.25), (float("inf"), float("inf"), float("-inf"))]
    for x, y, z in positions:
        regions = parent_globals(read) + [shatter_object({0x38: bits(x), 0x3C: bits(y), 0x40: bits(z)})]
        vectors.append(shatter(read, 0x652714, 188, regions, stack=[0x40990000, 0x40991111]))
    for x, y, z in positions:
        regions = parent_globals(read) + archive_globals(ARCH, ARCH2) + [shatter_object({0x38: bits(x), 0x3C: bits(y), 0x40: bits(z), 0x88: 3})]
        vectors.append(shatter(read, 0x652E34, 196, regions, stack=[0x40990000, 0x40991111],
                               rets={0x5B8610: [0x1001, 0x1002, 0x1003, 0x1004], 0x5B8624: [0x3001]}))

    # The model loader: the slot at +0x88 against both archives present or missing.
    for slot in (0, 0xFFFFFFFF, 0x80000000, 1, 5, 0x7FFFFFFF):
        for primary, alternate in ((ARCH, ARCH2), (0, ARCH2), (ARCH, 0), (0, 0)):
            regions = archive_globals(primary, alternate) + [shatter_object({0x88: slot})]
            vectors.append(shatter(read, 0x652804, 323, regions, rets={0x5B8610: [0x1001, 0x1002, 0x1003, 0x1004], 0x5B8624: [0x3001]}))

    for slot in (0, 2):
        regions = archive_globals(ARCH, ARCH2) + [shatter_object({0x88: slot, 0x84: 0x1234})]
        vectors.append(shatter(read, 0x6527D0, 51, regions, rets={0x5B8610: [0x1001, 0x1002, 0x1003, 0x1004], 0x5B8624: [0x3001]}))

    # The factory: the allocation succeeds (the object is built for real) or fails.
    for allocated in (OBJ2, 0):
        regions = parent_globals(read) + archive_globals(ARCH, ARCH2) + [cell(PARENT_TASK, 0x40AA0000), (OBJ2, blob(0x400, {0x38: bits(2.0), 0x3C: bits(4.0), 0x40: bits(8.0), 0x88: 1}))]
        vectors.append(shatter(read, 0x652DB8, 123, regions, stack=[0x40AB0000], rets={0x5CABA4: [allocated], 0x5B8610: [0x1001, 0x1002, 0x1003, 0x1004], 0x5B8624: [0x3001]}))
    return vectors


def link_regions(read, level, entry, area=0x4321, local=0x2, link_slot=LINKED):
    """The table, linked object and globals of the state announcement."""
    signed = entry - 0x10000 if entry & 0x8000 else entry
    slot = [(TABLE + 4 * signed, blob(8, {0: 0x66666666}, 0x66))] if 0 <= signed <= 0xB9F else []
    return slot + [
        (link_slot, blob(0x40, {4: ("h", entry)}, 0x44)),
        cell(STATE_TABLE, TABLE),
        cell(AREA, area),
        cell(LOCAL, local),
        image(read, 0x937058, 0x10),
    ]


def draw_vectors(read):
    """0x00652948 .. 0x00652B38: the draw, the state announcement, the break request and the fragment spawn."""
    vectors = []
    for flag in (0, 1, 0xFFFF, 0x100, 0x8000):
        vectors.append(shatter(read, 0x652948, 106, [shatter_object({0x32E: ("h", flag), 0x370: 0x1001, 0x37C: 0x1004})]))

    # The state announcement: every guard both ways, the entry edges and a few record values.
    def announce(cells, entry, **kwargs):
        regions = link_regions(read, 0, entry, **kwargs) + [shatter_object(cells)]
        vectors.append(shatter(read, 0x6529B4, 243, regions, stack=[0x11, 0x22]))

    for word in (0, 0xFFF, 0x1000, 0x1234, 0xFFFF):
        announce({0x1C: ("h", word), 0x80: LINKED, 0x84: 0x5566}, 5)
    announce({0x1C: ("h", 0x2000), 0x80: 0}, 5)
    for entry in (0, 1, 0x5A, 0xB9E, 0xB9F, 0xBA0, 0x7FFF, 0xFFFF, 0x8000):
        announce({0x1C: ("h", 0x2000), 0x80: LINKED, 0x84: 0xA1B2C3D4}, entry)
    announce({0x1C: ("h", 0x1ABC), 0x80: LINKED, 0x84: 0}, 0xB9F, area=0, local=0xFFFFFFFF)

    # The break request: the record word and the notify flag.
    for record in (1, 0, 2, 0xFFFF, 0x101):
        for notify in (0, 1, 0x80000000):
            regions = [(OBJ, blob(0x400, {0: VIRT, 8: ("h", 0x1230), 0x32E: ("h", 0x77)})), (VIRT, blob(0x200, {0x144: VIRT_TARGET}, 0x6A)),
                       (0x40520000, blob(8, {0: ("h", record)}, 0x33))]
            vectors.append(shatter(read, 0x652AA8, 142, regions, stack=[0x40520000, notify]))
    for current in (0xFFFE, 0xFFFF):
        regions = [(OBJ, blob(0x400, {0: VIRT, 8: ("h", current), 0x32E: ("h", 0)})), (VIRT, blob(0x200, {0x144: VIRT_TARGET}, 0x6A)),
                   (0x40520000, blob(8, {0: ("h", 1)}, 0x33))]
        vectors.append(shatter(read, 0x652AA8, 142, regions, stack=[0x40520000, 1]))

    # The fragment spawn: the break flag and the allocation results.
    for flag in (0, 1, 0xFFFF, 2):
        for allocations in ([0x40900000, 0x40910000], [0, 0x40910000], [0x40900000, 0], [0, 0]):
            regions = [shatter_object({0x32E: ("h", flag), 0x374: 0x1002, 0x378: 0x1003, 0x24: 0x3003}), image(read, 0x937000, 0x4C), image(read, 0x936FA0, 0x4C),
                       cell(PARENT_TASK, 0x40AA0000)]
            vectors.append(shatter(read, 0x652B38, 638, regions, rets={0x5CABA4: allocations}))
    return vectors


def archive_vectors(read):
    """0x00652EF8 .. 0x00653038: the tuning globals and the two archive creations."""
    vectors = [shatter(read, 0x652EF8, 31, [(0xA8F688, blob(0x10, None, 0x66))])]
    for allocated in (0x40500000, 0):
        regions = [cell(PRIMARY_ARCHIVE, 0x6677), cell(PRIMARY_TEXTURES, 0x7788)]
        vectors.append(shatter(read, 0x652F18, 156, regions, rets={0x8581C5: [allocated], 0x5B8624: [0x9911]}))
        regions = [cell(ALTERNATE_ARCHIVE, 0x6677)]
        vectors.append(shatter(read, 0x652FB4, 131, regions, rets={0x8581C5: [allocated]}))
    return vectors


# ---------------------------------------------------------------------------------------------------------------------------------------------
# Node-tree door
# ---------------------------------------------------------------------------------------------------------------------------------------------

DOOR_TARGETS = {0xB31BD4: 0x7BA33C}


def door_object(cells=None, address=OBJ):
    """The node-tree door record."""
    base = {0: NODE_VTABLE, 0x38: bits(1.5), 0x3C: bits(2.5), 0x40: bits(3.5), 0x60: 0x4000, 0xAC: 7, 0xB0: bits(1.0), 0xB4: bits(2.0), 0xB8: bits(0.5),
            0xC8: 0x99, 0xD0: 0, 0xD4: bits(0.25), 0xD8: bits(0.5), 0xDC: bits(0.75), 0xE0: bits(1.0)}
    base.update(cells or {})
    return (address, blob(0x100, base))


def vtable(read):
    """The real vtable of the door."""
    return image(read, NODE_VTABLE, 0x80)


def lifecycle_vectors(read):
    """0x00653038 .. 0x006533C8: the destructors, debug readout, archive release, constructor and factory."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x10001, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(node(read, 0x653038, 33, [door_object()], stack=[flags]))
    vectors.append(node(read, 0x65305C, 102, [door_object({0: 0x1111})]))

    for archive in (ARCH, 0):
        vectors.append(node(read, 0x65332C, 30, [cell(NODE_ARCHIVE, archive)]))
    vectors.append(node(read, 0x653308, 36, [door_object({0xC8: 0xABCDEF01}), vtable(read)]))

    def construct(entry, count, address=OBJ, **kwargs):
        regions = [door_object(address=address), vtable(read), image(read, 0x9C7988, 0x10), cell(NODE_ARCHIVE, ARCH), (MOTION, blob(0x40, {4: count}, 0x44)),
                   image(read, 0x9371B8, 8), cell(PARENT_TASK, 0x40AA0000)]
        vectors.append(node(read, entry, 259, regions, rets={0x5B8638: [MOTION]}, **kwargs))

    for count in (0, 1, 0x1234, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE):
        construct(0x6533C8, count, stack=[0x40990000, 0x40991111])
    for allocated in (OBJ2, 0):
        regions = [door_object(address=OBJ2), vtable(read), image(read, 0x9C7988, 0x10), cell(NODE_ARCHIVE, ARCH), (MOTION, blob(0x40, {4: 7}, 0x44)),
                   image(read, 0x9371B8, 8), cell(PARENT_TASK, 0x40AA0000)]
        vectors.append(node(read, 0x65334C, 123, regions, stack=[0x40AB0000], rets={0x5CABA4: [allocated], 0x5B8638: [MOTION]}))
    return vectors


def node_record(cells=None, address=NODE_A):
    """One tree node: flags at +0, model at +4, vectors at +8, +0x14 and +0x20, child at +0x2C, sibling at +0x30."""
    base = {0: 0, 4: 0x6001, 0x2C: 0, 0x30: 0}
    base.update(cells or {})
    return (address, blob(0x40, base, 0x22))


FIRST_HIGHLIGHT = 0x40530000
SECOND_HIGHLIGHT = 0x40530100


def node_draw_vectors(read):
    """0x006530C4 .. 0x00653308: the draw dispatch, the idle and active scenes and the node tree."""
    vectors = []
    color = image(read, 0x9FF9B0, 0x10)
    threshold = image(read, 0x9371E8, 8)

    def globals_for(first, second, flags=0x1234):
        return [cell(NODE_FIRST, first), cell(NODE_SECOND, second), cell(RENDER_FLAGS, flags), cell(SAVED_FLAGS, 0x7777), color]

    # The node tree: flag bits, a child chain, siblings, highlighted nodes.
    shapes = {
        "single": [node_record({0: 0})],
        "skip": [node_record({0: 0x0F})],
        "rotation_flag": [node_record({0: 0x20})],
        "nomodel": [node_record({0: 0, 4: 0})],
        "chain": [node_record({0: 0x01, 0x2C: NODE_B, 0x30: NODE_C}), node_record({0: 0x06, 0x30: NODE_D}, NODE_B), node_record({0: 0x08}, NODE_C),
                  node_record({0: 0x00, 0x2C: NODE_E}, NODE_D), node_record({0: 0x27, 4: 0x6005}, NODE_E)],
    }
    for nodes in shapes.values():
        for first, second in ((0, 0), (NODE_A, 0), (0, NODE_A), (NODE_B, NODE_D), (NODE_A, NODE_B)):
            regions = nodes + globals_for(first, second) + [(OBJ, blob(0x100, {0xD4: bits(0.5), 0xD8: bits(0.6), 0xDC: bits(0.7), 0xE0: bits(0.8)}))]
            vectors.append(node(read, 0x653164, 220, regions, stack=[NODE_A], ecx=OBJ))

    # The idle and active scenes: the gate result and the rise against the threshold.
    for entry, size in ((0x6530DC, 135), (0x653240, 198)):
        for gate in (0, 1, 0x80000000):
            for rise in (0.0, 5.0, 20.0, 400.0, float("nan")):
                regions = [door_object({0xB0: bits(rise)}), vtable(read), cell(NODE_ARCHIVE, ARCH), threshold, node_record({0: 0}),
                           (FIRST_HIGHLIGHT, blob(0x20, {4: 0x7101}, 0x44)), (SECOND_HIGHLIGHT, blob(0x20, {4: 0x7102}, 0x45))] + globals_for(FIRST_HIGHLIGHT, SECOND_HIGHLIGHT)
                rets = {0x7BA468: [gate], 0x5B8610: [NODE_A, NODE_A], 0x5B8624: [0x8001], 0x5B8638: [0x8002]}
                vectors.append(node(read, entry, size, regions, rets=rets))

    # The dispatch: bit 0 of +0xD0 picks the scene.
    for state in (0, 1, 0x100000, 0x100001, 0xFFFFFFFE, 0xFFFFFFFF):
        regions = [door_object({0xD0: state, 0xB0: bits(5.0)}), vtable(read), cell(NODE_ARCHIVE, ARCH), threshold, node_record({0: 0}),
                   (FIRST_HIGHLIGHT, blob(0x20, {4: 0x7101}, 0x44)), (SECOND_HIGHLIGHT, blob(0x20, {4: 0x7102}, 0x45))] + globals_for(FIRST_HIGHLIGHT, SECOND_HIGHLIGHT)
        vectors.append(node(read, 0x6530C4, 22, regions, rets={0x7BA468: [1], 0x5B8610: [NODE_A, NODE_A], 0x5B8624: [0x8001], 0x5B8638: [0x8002]}))
    return vectors


def step_vectors(read):
    """0x006534CC .. 0x006535F8: the pulse and trigger step and the rise step."""
    vectors = []
    pulse = image(read, 0x9371CC, 0x10)
    for state in (0, 0x100000, 1, 0x100001, 0xFFEFFFFF, 0xFFFFFFFE):
        for value in (0.0, 0.05, 0.4, 0.45, 0.95, 1.0, 1.5, -1.0, float("nan")):
            regions = [door_object({0xD0: state, 0xD8: bits(value)}), pulse]
            vectors.append(node(read, 0x6534CC, 240, regions, rets={0x6134C8: [0]}))
    for within in (0, 1, 2, 0x100):
        for area in (0, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0xFFFFFFFF, 0x7FFFFFFF):
            regions = [door_object({0xD0: 1, 0xAC: 9}), pulse]
            vectors.append(node(read, 0x6534CC, 240, regions, rets={0x6134C8: [within], 0x807AC0: [area]}))
    base = image(read, 0x9371C8, 4)
    for current, bound_base, step in ((0.0, 2.0, 0.5), (1.0, 2.0, 0.5), (2.0, 2.0, 0.5), (2.0, 2.0, 0.0), (5.0, 1.0, 1.0), (-3.0, -2.0, -0.5),
                                      (float("nan"), 2.0, 0.5), (2.0, float("nan"), 0.5), (1.0e30, 2.0, 1.0e30)):
        regions = [door_object({0xB0: bits(current), 0xB4: bits(bound_base), 0xB8: bits(step), 0xAC: 5}), base]
        vectors.append(scenario(read, 0x6535BC, 59, regions, [], ecx=OBJ, registers=dict(FPU)))
    return vectors
