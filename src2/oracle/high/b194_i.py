"""Batch 194, tag i: the green switch doors (obj_door_ruins_green / obj_door_space_green) at 0x0061F7F4..0x006208A0."""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

OBJ = 0x40200000
ARCH = 0x40400000
FILEREC = 0x40410000
MOTREC = 0x40420000
MOTION = 0x40430000
MODEL = 0x40500000
CHILD1 = 0x40510000
CHILD2 = 0x40520000
CHILD3 = 0x40530000
TEXTURES_MODEL = 0x40540000
NODES = 0x40900000
TABLE = 0x40800000
RECORD = 0x40810000
RECORD2 = 0x40811000
GLOBALS = 0x00A8EC50
TYPES = 0x009C5450
TABLE_GLOBAL = 0x00AB02BC
VTABLE1 = 0xB27A20
VTABLE2 = 0xB27A80
TEX_GLOBAL = 0x5A5A0001
FPU = {"fpcw": X87_DOUBLE}
SWITCH_REC = 0x40820000


def blob(size, cells=(), seed=0xEE):
    """A recognizable region body with (offset, value) dword cells set."""
    data = bytearray(fill(size, seed))
    for offset, value in cells:
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def numbered(size, tag, cells=()):
    """A region whose dword k reads tag + k, with (offset, value) cells set."""
    data = bytearray(b"".join(dword(tag + k) for k in range(size // 4)))
    for offset, value in cells:
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def world(read, obj=None, *, textures=TEX_GLOBAL, archive=ARCH, count=31, zero_page=False, table_words=None):
    """The memory every vector starts from."""
    table = bytearray(fill(0x3000, 0x77))
    for index, (first, second) in (table_words or {}).items():
        struct.pack_into("<HH", table, index * 4, first, second)
    regions = [
        (OBJ, obj if obj is not None else blob(0x200)),
        (GLOBALS, blob(8, [(0, textures), (4, archive)], 0x5A)),
        (TYPES, read(TYPES, 8)),
        (VTABLE1, read(VTABLE1, 0x80)),
        (VTABLE2, read(VTABLE2, 0x80)),
        (TABLE_GLOBAL, dword(TABLE)),
        (TABLE, bytes(table)),
        (RECORD, blob(0x10, [(0, 0x1234), (4, 5)])),
        (ARCH, blob(0x440, [(0x42C, FILEREC), (0x430, MOTREC)])),
        (FILEREC, blob(0x20)),
        (MOTREC, blob(0x10, [(4, MOTION)])),
        (MOTION, blob(0x10, [(4, count)])),
        (MODEL, numbered(0x80, 0x11110000, [(0x2C, CHILD1)])),
        (CHILD1, numbered(0x80, 0x22220000, [(0x30, CHILD2)])),
        (CHILD2, numbered(0x80, 0x33330000, [(0x2C, CHILD3)])),
        (CHILD3, numbered(0x80, 0x44440000)),
        (NODES, numbered(0x1000, 0x55550000)),
    ]
    if zero_page:
        regions.append((0, blob(0x1000, [(4, 7)], 0)))
    return regions


def node_cells(second_nodes=True, first_nodes=True, pattern=(1, 1, 1, 1)):
    """Object cells that point the eight panel node fields at records in the node region (or leave them null)."""
    cells = []
    for index in range(4):
        cells.append((0xD8 + 4 * index, NODES + 0x80 * index if first_nodes and pattern[index] else 0))
        cells.append((0xE8 + 4 * index, NODES + 0x80 * (index + 4) if second_nodes and pattern[index] else 0))
    return cells


def generate(read):
    """Write the green door fixtures."""
    write("0061F7F4_green_door2.json", door2_vectors(read))
    write("0061F880_green_door_resources.json", resource_vectors(read))
    write("0061F8C4_green_door1.json", door1_vectors(read))
    write("0061FCE0_green_door_switches.json", switch_vectors(read))
    write("00620620_latch_doors.json", latch_vectors(read))


def construct_stubs(door2):
    """The callees of both constructors; the second class runs its own mode setup for real."""
    stubs = [Stub(0x619DF0, args=1, regs=("ecx",), pop=4), Stub(0x7BA33C, args=1, regs=("ecx",), pop=4),
             Stub(0x7B9A88, args=2, regs=("ecx",), pop=8), Stub(0x7B999C, args=1), Stub(0x7B4F54, regs=("ecx",)),
             Stub(0x5B8610, args=1, regs=("ecx",), pop=4, ret=[MODEL]),
             Stub(0x5B8624, args=1, regs=("ecx",), pop=4, ret=[TEXTURES_MODEL]),
             Stub(0x5B8638, args=1, regs=("ecx",), pop=4, ret=[MOTION]),
             Stub(0x78E9B0, args=2, ret=[0x40A00001 + k for k in range(8)])]
    if door2:
        stubs += [Stub(0x7A61A4, ret=[0xB]), Stub(0x6DC358, ret=[0])]
    else:
        stubs.append(Stub(0x61C84C, regs=("ecx",)))
    return stubs


def construct_vectors(read, entry, size, door2):
    """The constructor of one class over frame counts, arguments, an empty archive and (second class) every mode."""
    vectors = []
    for count, argument, record in ((31, 0x40800000, 0x40810000), (1, 5, 6), (0, 0, 0), (2, 1, 2), (61, 0x11, 0x22),
                                    (100, 3, 4), (0x7FFFFFFF, 7, 8), (0x80000000, 9, 10), (0xFFFFFFFF, 11, 12),
                                    (0x80000001, 13, 14), (7, 0xFFFFFFFF, 0xFFFFFFFF)):
        vectors.append(scenario(read, entry, size, world(read, count=count), construct_stubs(door2), ecx=OBJ,
                                stack=[argument, record], registers=dict(FPU)))
    vectors.append(scenario(read, entry, size, world(read, archive=0, zero_page=True), construct_stubs(door2), ecx=OBJ,
                            stack=[1, 2], registers=dict(FPU)))
    if door2:
        for first, follow, scene, build in ((0x101, 0, 3, 0), (0x100, 0xFFFFFFFF, 0xB, 0), (5, 0xFFFFFFFF, 3, 1),
                                            (0x80000000, 0, 3, 0), (7, 0xFFFFFFFF, 3, 0)):
            obj = blob(0x200, [(0x84, first), (0x8C, follow)])
            stubs = construct_stubs(True)
            stubs[-2], stubs[-1] = Stub(0x7A61A4, ret=[scene]), Stub(0x6DC358, ret=[build])
            vectors.append(scenario(read, entry, size, world(read, obj), stubs, ecx=OBJ, stack=[3, 4], registers=dict(FPU),
                                    scene=scene, build=build))
    return vectors


def render_vectors(read, entry, size, vtable):
    """The renderer of one class over the draw and view checks, every door state and mode and the switch lighting."""
    vectors = []
    check = lambda value: Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[value])
    in_view = lambda value: Stub(0x613244, args=1, regs=("ecx",), pop=4, ret=[value])

    def stubs(draw, view, switches=(1,)):
        return [check(draw), in_view(view), Stub(0x7B9C8C), Stub(0x816EEC, args=1, ret=list(switches)),
                Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
                Stub(0x829CC8, regs=("ecx",)), Stub(0x83BD00, args=1, regs=("ecx", "edx"), pop=4),
                Stub(0x831758, regs=("ecx",)), Stub(0x8321D8, args=1), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82DA80)]

    def run(draw, view, state, mode, flags=0, count=0, switches=(1,), base=0, nodes=(), cells=()):
        obj = blob(0x200, [(0, vtable), (0x24, 0x66660001), (0x38, 0x3F800000), (0x3C, 0x40000000), (0x40, 0x40400000),
                           (0x60, 0x1234), (0x88, count), (0xAC, state), (0xB0, 0x3FC00000), (0xB4, 0x41200000),
                           (0xBC, 0x40430000), (0xC0, 0x43C80000), (0xC4, 0x41A00000), (0xC8, base), (0xCC, mode),
                           (0xD0, flags), (0xD4, MODEL)] + (list(nodes) or node_cells()) + list(cells))
        vectors.append(scenario(read, entry, size, world(read, obj), stubs(draw, view, switches), ecx=OBJ, registers=dict(FPU),
                                draw=[draw], view=[view], switch=list(switches)))

    for draw, view in ((0, 1), (2, 1), (0xFFFFFFFF, 1), (1, 0), (1, 2), (1, 0xFFFFFFFF)):
        run(draw, view, 0, 0)
    for state in (1, 2, 3, 4, 0xFFFFFFFF, 0x80000000):
        run(1, 1, state, 0)
        run(1, 1, state, 2, flags=1)
    for mode in (0, 1, 4, 0xFFFFFFFF):
        run(1, 1, 0, mode)
    for flags, count, switches, base, nodes in (
            (0, 0, (1,), 0, ()), (0, 1, (1,), 0, ()), (0, 1, (0,), 0, ()), (0, 2, (1, 0), 5, ()), (0, 2, (0, 1), 5, ()),
            (0, 3, (1, 1, 1), 0xFFFFFFFE, ()), (0, 4, (1, 0, 1, 0), 0x1FFFF, ()), (0, 4, (1, 1, 1, 1), 0, ()),
            (0, 4, (0x101, 0x100, 0xFFFFFFFF, 0x1), 7, ()), (0, 4, (0, 0, 0, 0), 0, ()), (0, -1, (1,), 0, ()),
            (0, 0x80000000, (1,), 0, ()), (1, 4, (0, 0, 0, 0), 0, ()), (3, 2, (0, 1), 0, ()),
            (0, 4, (1, 0, 1, 1), 0, node_cells(False, True)), (0, 4, (1, 0, 1, 1), 0, node_cells(True, False)),
            (0, 4, (0, 1, 0, 1), 0, node_cells(True, True, (1, 0, 1, 0))), (1, 4, (1, 1, 1, 1), 0, node_cells(False, False))):
        for mode in (2, 3):
            run(1, 1, 0, mode, flags=flags, count=count, switches=switches, base=base, nodes=nodes)
    return vectors


def door2_vectors(read):
    """The second class: destructors, constructor, mode setup and renderer."""
    vectors = []
    free, unregister = Stub(0x5C2F74, args=1), Stub(0x7B4E84, args=1)
    release, base = Stub(0x7B9C8C, regs=("ecx",)), Stub(0x619B10, regs=("ecx",))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x61F7F4, 33, world(read), [free, unregister, release, base], ecx=OBJ, stack=[flags],
                                registers=dict(FPU)))
    vectors.append(scenario(read, 0x61F818, 102, world(read), [unregister, release, base], ecx=OBJ, registers=dict(FPU)))
    vectors += construct_vectors(read, 0x61FED8, 409, True)
    for first, follow, scene, build in ((0x101, 0, 3, 0), (0x7FFFFFFF, 0xFFFFFFFF, 0xB, 1), (0x100, 0, 3, 0),
                                        (0x100, 0xFFFFFFFF, 3, 0), (0x100, 0xFFFFFFFF, 0xB, 0), (0x100, 0xFFFFFFFF, 3, 1),
                                        (0x100, 0xFFFFFFFF, 0xB, 1), (0, 0x80000000, 4, 2), (0, 0, 0xB, 1), (5, 0x7FFFFFFF, 0, 0),
                                        (0xFFFFFFFF, 0, 3, 0), (0x80000000, 0xFFFFFFFF, 0xB, 1), (0xFC, 0xFFFFFFFF, 5, 0)):
        obj = blob(0x200, [(0x84, first), (0x8C, follow)])
        vectors.append(scenario(read, 0x620074, 131, world(read, obj), [Stub(0x7A61A4, ret=[scene]), Stub(0x6DC358, ret=[build])],
                                ecx=OBJ, registers=dict(FPU), scene=scene, build=build))
    vectors += render_vectors(read, 0x6200F8, 722, VTABLE2)
    return vectors


def door1_vectors(read):
    """The first class: constructor and renderer."""
    vectors = construct_vectors(read, 0x61F8C4, 409, False)
    vectors += render_vectors(read, 0x61FA60, 639, VTABLE1)
    return vectors


def resource_vectors(read):
    """The resource release and the loader."""
    vectors = []
    list_release, list_free = Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1)
    delete = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for textures, archive in ((0, 0), (TEX_GLOBAL, 0), (0, ARCH), (TEX_GLOBAL, ARCH)):
        vectors.append(scenario(read, 0x61F880, 67, world(read, textures=textures, archive=archive),
                                [list_release, list_free, delete], registers=dict(FPU)))
    vectors.append(scenario(read, 0x61F880, 67, world(read, textures=TEX_GLOBAL, archive=ARCH),
                            [Stub(0x829DE0, regs=("ecx",), stores=[(GLOBALS, 0x5A5A0002)]), list_free, delete], registers=dict(FPU),
                            stores=[[0x829DE0, GLOBALS, 0x5A5A0002]]))
    for area in (0, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
        for new, textures in ((ARCH, 0x40B00001), (0, 0x40B00002)):
            stubs = [Stub(0x807AC0, ret=[area]), Stub(0x8581C5, args=1, ret=[new]),
                     Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14), Stub(0x8009DC, args=1, ret=[textures])]
            vectors.append(scenario(read, 0x620450, 426, world(read, textures=0x11112222, archive=0x33334444), stubs,
                                    registers=dict(FPU), area=area, new=[new], list=[textures]))
    return vectors


def switch_vectors(read):
    """The switch latch and the switch range clamp."""
    vectors = []

    def latch(mode, flags, count, base, switches, record=RECORD, record_id=5, words=None, stores=()):
        obj = blob(0x200, [(0x80, record), (0x88, count), (0xC8, base), (0xCC, mode), (0xD0, flags)])
        regions = world(read, obj, table_words=words)
        regions.append((RECORD2, blob(0x10, [(4, 0xFFFF)])))
        if record:
            regions = [(a, d) if a != RECORD else (a, blob(0x10, [(0, 0x1234), (4, record_id)])) for a, d in regions]
        stubs = [Stub(0x619C10, regs=("ecx",)), Stub(0x816EEC, args=1, ret=list(switches)),
                 Stub(0x7B5038, args=1, regs=("ecx",), pop=4, deref=[(0, 4)], stores=list(stores))]
        extra = dict(switch=list(switches))
        if stores:
            extra["stores"] = [[0x7B5038, a, v] for a, v in stores]
        vectors.append(scenario(read, 0x61FCE0, 504, regions, stubs, ecx=OBJ, registers=dict(FPU), **extra))

    for mode in (0, 4, 0xFFFFFFFF, 0x80000000):
        for flags in (0, 1, 0xFFFFFFFF):
            latch(mode, flags, 2, 0, (1, 1))
    for flags in (0, 1, 0xFFFFFFFF):
        latch(1, flags, 2, 0, (1, 1))
    for mode in (2, 3):
        for flags in (0, 1):
            for count, base, switches in ((0, 0, (1,)), (-1, 0, (1,)), (1, 0, (1,)), (1, 0, (0,)), (2, 5, (1, 0)), (2, 5, (0, 1)),
                                          (3, 0xFFFFFFFE, (1, 1, 1)), (4, 0x1FFFF, (1, 1, 1, 1)), (4, 0, (1, 0, 1, 0)),
                                          (4, 7, (0x101, 0x100, 0xFFFFFFFF, 0x1)), (4, 0, (0, 0, 0, 0)), (2, 0, (0x100, 1))):
                latch(mode, flags, count, base, switches)
    for record, record_id, words in ((0, 5, None), (RECORD, 0, {0: (0x1111, 0x2222)}), (RECORD, 5, {5: (0x3333, 0x4444)}),
                                     (RECORD, 0xB9F, {0xB9F: (7, 8)}), (RECORD, 0xBA0, None), (RECORD, 0xFFFF, None),
                                     (RECORD, 0x8000, None), (RECORD, 0xFFFF8000, None), (RECORD, 0x7FFF, None)):
        latch(3, 0, 2, 0, (1, 1), record, record_id, words)
    latch(3, 0, 2, 0, (1, 1), RECORD, 5, {5: (0x3333, 0x4444)}, stores=[(OBJ + 0x80, 0)])
    latch(3, 0, 2, 0, (1, 1), RECORD, 5, {5: (0x3333, 0x4444), 0xB9F: (1, 2)}, stores=[(OBJ + 0x80, RECORD2)])

    # The switch range clamp; the first class runs its mode setup through the stub, the second for real.
    for vtable in (VTABLE1, VTABLE2):
        for first, count, follow in ((0, 0x80000000, 0), (0xFB, 0xFFFFFFFF, 0xFFFFFFFF), (0xFC, 0, 0), (0xFD, 1, 0xFFFFFFFF),
                                     (0x7FFFFFFF, 3, 0xFFFFFFFF), (0x80000000, 4, 0), (0xFFFFFFFF, 5, 0xFFFFFFFF),
                                     (5, 0x7FFFFFFF, 0xFFFFFFFF), (0xFC, 2, 0xFFFFFFFF)):
            obj = blob(0x200, [(0, vtable), (0x84, first), (0x88, count), (0x8C, follow), (0xC8, 0x77), (0xCC, 3)])
            stubs = [Stub(0x61C84C, regs=("ecx",)), Stub(0x7A61A4, ret=[3]), Stub(0x6DC358, ret=[0]),
                     Stub(0x61CDB0, args=3)]
            vectors.append(scenario(read, 0x6203CC, 131, world(read, obj), stubs, ecx=OBJ, registers=dict(FPU), scene=3, build=0))
    return vectors


def latch_vectors(read):
    """The latch door destructors."""
    vectors = []
    free, unregister = Stub(0x5C2F74, args=1), Stub(0x7B4E84, args=1)
    release, base = Stub(0x7B9C8C, regs=("ecx",)), Stub(0x619B10, regs=("ecx",))
    for deleting, destroy in ((0x620620, 0x620644), (0x6206FC, 0x620720), (0x620788, 0x6207AC), (0x620814, 0x620838)):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(scenario(read, deleting, 33, world(read), [free, unregister, release, base], ecx=OBJ, stack=[flags],
                                    registers=dict(FPU)))
        vectors.append(scenario(read, destroy, 102, world(read), [unregister, release, base], ecx=OBJ, registers=dict(FPU)))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x6205FC, 33, world(read), [free, base], ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x6206AC, 77, world(read), [base], ecx=OBJ, registers=dict(FPU)))
    return vectors
