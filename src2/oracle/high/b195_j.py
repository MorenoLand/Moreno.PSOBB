"""Batch 195, tag j: the piece doors (fs_obj_doorx4_atui / _u and o_labodoor large / normal) at 0x006208A0..0x006222CC."""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

OBJ = 0x40200000
VT = 0x40280000
NODES = 0x40300000
RECORD = 0x40600000
TABLE = 0x40610000
TABLE_END = TABLE + 0x2E70
ARCH = 0x40700000
MOTION = 0x40710000
FPU = {"fpcw": X87_DOUBLE}
ENTRY_TABLE_GLOBAL = 0x00AB02BC
UPDATE_GLOBAL = 0x00A95624
CTOR_GLOBALS = 0x009C5508
CTOR_GLOBALS_SIZE = 0x14
BASE_VTABLE = 0x00B27D40


def blob(size, cells=(), seed=0xEE):
    """A region body with (offset, value) dword cells set."""
    data = bytearray(fill(size, seed))
    for offset, value in cells:
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def returns(stubs):
    """The values every stub returns by call, keyed by the callee address (the test host replays them)."""
    return {f"{s.ident:08X}": [v & 0xFFFFFFFF for v in s.ret] for s in stubs}


def run(read, entry, size, regions, stubs, **kw):
    """One vector with the stubs' return values recorded."""
    return scenario(read, entry, size, regions, stubs, returns=returns(stubs), **kw)


# ---------------------------------------------------------------------------------------------------------------- piece door base

def vtable():
    """The synthetic vtable the base functions call through: the range check, the construction tail and both texture getters."""
    return (VT, blob(0x60, [(0x24, 0x7BA468), (0x44, 0x61C84C), (0x50, 0x6211A8), (0x54, 0x6211B0)], 0x77))


def addr(index):
    """The address of node number index."""
    return NODES + 0x100 * index


def node(index, flags, child=0, following=0):
    """One model node (0x40 bytes) at NODES + 0x100 * index."""
    return (addr(index), blob(0x40, [(0, flags), (4, 0x5000 + index), (0x2C, child), (0x30, following)], 0xC0 + index))


def door(cells=()):
    """The door object: the synthetic vtable at +0 plus the given (offset, value) cells."""
    return (OBJ, blob(0x100, [(0, VT)] + list(cells), 0xEE))


def render_stubs(check=1, plain=0xA0A0, lit=0xB0B0, switches=(1,)):
    """The callees of the render functions."""
    return [Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[check]),
            Stub(0x6211A8, regs=("ecx",), ret=[plain]), Stub(0x6211B0, regs=("ecx",), ret=[lit]),
            Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82DA80), Stub(0x82D838, regs=("ecx",)),
            Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x835068), Stub(0x835078), Stub(0x835090, regs=("ecx",)),
            Stub(0x835574, args=1, regs=("ecx", "edx"), pop=4), Stub(0x82DBAC), Stub(0x82DAB0),
            Stub(0x830DF8, regs=("ecx", "edx")), Stub(0x831290, regs=("ecx",)), Stub(0x835120, regs=("ecx",)),
            Stub(0x816EEC, args=1, ret=list(switches))]


def tree(flags):
    """Four sibling nodes (indices 0..3) each with one child (indices 4..7); flags is eight values."""
    nodes = []
    for k in range(4):
        nodes.append(node(k, flags[k], child=addr(4 + k), following=addr(k + 1) if k < 3 else 0))
        nodes.append(node(4 + k, flags[4 + k]))
    return nodes


def deep_tree(flags):
    """A chain: a root with a child with a grandchild, and a sibling after the root (indices 0..3)."""
    return [node(0, flags[0], child=addr(1), following=addr(3)), node(1, flags[1], child=addr(2)), node(2, flags[2]),
            node(3, flags[3])]


PIECE_SLOTS = (0xD8, 0xDC, 0xE0, 0xE4, 0xE8, 0xEC, 0xF0, 0xF4)


def pieces(config):
    """The (offset, value) cells of the eight piece pointers: the node of each pair (indices 0..3 and their children 4..7)."""
    firsts = [(offset, addr(k)) for k, offset in enumerate(PIECE_SLOTS[:4])]
    if config == "all":
        return [(offset, addr(k)) for k, offset in enumerate(PIECE_SLOTS)]
    if config == "firsts":
        return firsts + [(offset, 0) for offset in PIECE_SLOTS[4:]]
    if config == "second":
        return firsts + [(offset, addr(k + 4)) for k, offset in enumerate(PIECE_SLOTS[4:])]
    return [(offset, 0) for offset in PIECE_SLOTS]


FLAG_SETS = [
    [0, 0, 0, 0, 0, 0, 0, 0],
    [0x100000, 0x200000, 0x300000, 0x1F, 0x100020, 0x2, 0x4, 0x8],
    [0x10, 0x20, 0x30, 0x3F, 0x100010, 0x200010, 0x300010, 0x1],
    [0x300000, 0x300000, 0x300000, 0x300000, 0x100000, 0x200000, 0x0, 0x7FFFFFFF],
]


def base_vectors(read):
    """The 0x006208A0 render, the 0x006209DC piece render, the node walk, the editor display, the clamp and the update."""
    vectors = []

    # The render: the range check, then the state machine.
    for check in (0, 2, 0xFFFFFFFF, 0x100):
        vectors.append(run(read, 0x6208A0, 314, [door([(0xAC, 0), (0xC0, 0x40A00000), (0xC4, 0x41200000)]), vtable()],
                           render_stubs(check), ecx=OBJ))
    for state, frame, limit in ((1, 0x3F800000, 0x41F00000), (2, 0x3F800000, 0x41F00000), (3, 0x40000000, 0x42000000),
                                (4, 5, 6), (0xFFFFFFFF, 7, 8), (0x80000000, 9, 10), (1, 0, 0), (2, 0x80000000, 0x7FC00000)):
        vectors.append(run(read, 0x6208A0, 314, [door([(0xAC, state), (0xB0, frame), (0xB4, limit), (0xBC, 0x40800000), (0xD4, 0x40810000),
                                                      (0x38, 1), (0x3C, 2), (0x40, 3), (0x60, 0x1234)]), vtable()],
                           render_stubs(), ecx=OBJ))
    for mode in (0, 1, 4, 0xFFFFFFFF):
        vectors.append(run(read, 0x6208A0, 314, [door([(0xAC, 0), (0xCC, mode), (0xD4, 0x40810000), (0x60, 0xFFFF0000)]), vtable()],
                           render_stubs(), ecx=OBJ))

    # The piece render through the render's mode 2 and 3.
    cases = [(1, 2, "all", (1,)), (1, 2, "none", (1,)),
             (0, 0, "all", (1,)), (0, 0xFFFFFFFF, "firsts", (1,)), (0, 0x80000000, "all", (1,)),
             (0, 1, "all", (1,)), (0, 1, "none", (0,)), (0, 1, "firsts", (0x101,)), (0, 1, "all", (2,)),
             (0, 2, "all", (1, 0)), (0, 2, "second", (0, 1)), (0, 2, "firsts", (0x100, 1)), (0, 2, "none", (1, 1)),
             (0, 4, "all", (1, 1, 1, 1)), (0, 4, "all", (1, 0, 0x201, 0xFF)), (0, 4, "firsts", (0, 0, 0, 0)),
             (0, 4, "second", (1, 0, 1, 0)), (0, 4, "none", (1, 0, 1, 0)), (0, 3, "all", (1, 1, 2))]
    for mode, selected in ((2, cases), (3, cases[::3])):
        for number, (latched, count, config, switches) in enumerate(selected):
            flags = FLAG_SETS[1 + number % 3]
            obj = door([(0xAC, 0), (0xCC, mode), (0xD0, 0xFE | latched), (0xC8, 0x1FFF8), (0xF8, count), (0xD4, addr(0)), (0x60, 0xABCD),
                        (0x38, 5), (0x3C, 6), (0x40, 7)] + pieces(config))
            vectors.append(run(read, 0x6208A0, 314, [obj, vtable()] + tree(flags), render_stubs(switches=switches), ecx=OBJ))

    # The node walk on its own.
    for flags in FLAG_SETS:
        vectors.append(run(read, 0x620C44, 192, [door(), vtable()] + tree(flags), render_stubs(), ecx=OBJ, stack=[addr(0)]))
        vectors.append(run(read, 0x620C44, 192, [door(), vtable()] + deep_tree(flags), render_stubs(), ecx=OBJ, stack=[addr(0)]))
    vectors.append(run(read, 0x620C44, 192, [door(), vtable()] + tree(FLAG_SETS[1]), render_stubs(), ecx=OBJ, stack=[addr(2)]))

    # The editor display: the cap at 0xFC, the construction tail, the clamp and the three editor lines.
    for cap, selector, first in ((0, 0, 0), (0xFB, 1, 2), (0xFC, 2, 0x10003), (0xFD, 3, 0xFFFFFFFF), (0x7FFFFFFF, 4, 5),
                                 (0x80000000, 5, 6), (0xFFFFFFFF, 0xFFFFFFFF, 7), (0x1234, 0x7FFFFFFF, 8), (10, 0x80000000, 9)):
        obj = door([(0x84, cap), (0x88, selector), (0xC8, first), (0xF8, 0x55)])
        vectors.append(run(read, 0x620D04, 106, [obj, vtable()], [Stub(0x61C84C, regs=("ecx",)), Stub(0x61CDB0, args=3)],
                           ecx=OBJ, fillers=[0x130021]))

    # The piece count clamp.
    for selector in (0xFFFFFFFB, 0xFFFFFFFF, 0, 1, 3, 4, 5, 0x7FFFFFFF, 0x80000000):
        vectors.append(run(read, 0x620D70, 39, [door([(0x88, selector), (0xF8, 0x66)])], [], ecx=OBJ))

    vectors += update_vectors(read, 0x620D98, 504, False)
    return vectors


# ---------------------------------------------------------------------------------------------------------------- the update

def update_vectors(read, entry, size, large):
    """The update of the piece door base (0x00620D98) or of the large lab door (0x006216B0, over its skip global and first id)."""
    vectors = []
    records = [(0, 0), (1, 0), (1, 5), (1, 0xB9F), (1, 0xBA0), (1, 0xFFFF), (1, 0x8000), (1, 0x7FFF)]

    def add(mode, flags, count, switches, first, skip, record=0, record_index=0):
        obj = (OBJ, blob(0x100, [(0xCC, mode), (0xD0, flags), (0xF8, count), (0xC8, first), (0x80, record)], 0xEE))
        regions = [obj, (ENTRY_TABLE_GLOBAL, dword(TABLE)), (RECORD, blob(0x10, [(4, record_index)], 0x3C)),
                   (TABLE, blob(0x40, [(k * 4, 0xA0B00000 + k) for k in range(16)], 0x11)),
                   (TABLE_END, blob(0x10, [(k * 4, 0xC0D00000 + k) for k in range(4)], 0x22))]
        stubs = [Stub(0x619C10, regs=("ecx",)), Stub(0x7B5038, args=1, regs=("ecx",), pop=4, deref=[(0, 4)]),
                 Stub(0x816EEC, args=1, ret=list(switches))]
        if large:
            regions.append((UPDATE_GLOBAL, dword(skip)))
            stubs.append(Stub(0x816DD8, args=1))
        vectors.append(run(read, entry, size, regions, stubs, ecx=OBJ))

    def full(first, skip):
        for flags in (0, 1, 0xFE):
            add(1, flags, 2, (1,), first, skip)
            add(0, flags, 2, (1,), first, skip)
        add(4, 0, 1, (1,), first, skip)
        add(0xFFFFFFFF, 1, 1, (1,), first, skip)
        for count, switches in ((0, (1,)), (1, (1,)), (1, (0,)), (2, (1, 1)), (2, (1, 0)), (3, (0x101, 0x100, 1)),
                                (4, (1, 1, 1, 1)), (4, (1, 2, 1, 1)), (0xFFFFFFFE, (0,))):
            add(2, 0, count, switches, first, skip)
            add(2, 1, count, switches, first, skip)
            add(3, 1, count, switches, first, skip)
            add(3, 0, count, switches, first, skip, record=RECORD, record_index=5)
        for record, index in records:
            add(3, 0, 2, (1, 1), first, skip, record=RECORD if record else 0, record_index=index)
        add(3, 0, 2, (1, 0), first, skip, record=RECORD, record_index=5)

    def short(first, skip):
        add(1, 0, 2, (1,), first, skip)
        add(2, 0, 2, (1, 1), first, skip)
        add(2, 0, 2, (1, 0), first, skip)
        add(3, 0, 2, (1, 1), first, skip, record=RECORD, record_index=7)
        add(0, 1, 2, (1,), first, skip)

    if not large:
        full(0x20, 0)
        return vectors
    full(1, 0)
    for first, skip in ((2, 0), (0x10001, 0), (1, 1), (1, 0x55), (2, 1), (0, 0)):
        short(first, skip)
    return vectors


# ---------------------------------------------------------------------------------------------------------------- constructors

def constructor_vectors(read, entry, size, archive, kind):
    """The constructors: the head, the model, the motion and the nodes; the motion count takes edge values.

    kind is "four" (eight nodes found), "large" (nodes 1 and 4 found) or "normal" (none found).
    """
    vectors = []
    head = [Stub(0x619DF0, args=1, regs=("ecx",), pop=4), Stub(0x7BA33C, args=1, regs=("ecx",), pop=4), Stub(0x61C84C, regs=("ecx",)),
            Stub(0x7B9A88, args=2, regs=("ecx",), pop=8), Stub(0x7B999C, args=1), Stub(0x7B4F54, regs=("ecx",))]
    for count, argument, spawn, selector in ((31, 0x40800000, 0x40810000, 3), (1, 5, 6, 0), (0, 0, 0, 1), (2, 1, 2, 0xFFFFFFFF),
                                             (61, 0x11, 0x22, 9), (0x7FFFFFFF, 7, 8, 5), (0x80000000, 9, 10, 4),
                                             (0xFFFFFFFF, 11, 12, 2), (0x80000001, 13, 14, 0x80000000), (7, 0xFFFFFFFF, 0xFFFFFFFF, 1)):
        stubs = head + [Stub(0x5B8610, args=1, regs=("ecx",), pop=4, ret=[0x40900000, 0x40900010]),
                        Stub(0x5B8638, args=1, regs=("ecx",), pop=4, ret=[MOTION])]
        if kind == "four":
            stubs.append(Stub(0x78E9B0, args=2, ret=[0x40A00000 + 0x10 * k for k in range(8)]))
        elif kind == "large":
            stubs.append(Stub(0x78E9B0, args=2, ret=[0x40A00000, 0x40A00010]))
        world = [(OBJ, blob(0x100, [(0xD8, 0x7777), (0xE8, 0x7778), (0xF8, 0x8888), (0x88, selector)])),
                 (CTOR_GLOBALS, b"".join(dword(0x91000000 + k) for k in range(CTOR_GLOBALS_SIZE // 4))),
                 (BASE_VTABLE, read(BASE_VTABLE, 0x20)), (archive, dword(ARCH)), (MOTION, blob(0x10, [(4, count)], 0x33))]
        vectors.append(run(read, entry, size, world, stubs, ecx=OBJ, stack=[argument, spawn], registers=dict(FPU)))
    return vectors


# ---------------------------------------------------------------------------------------------------------------- the per-class sets

def release_vectors(read, entry, size, plain, lit, archive):
    """A release: both texture lists and the archive, each present or absent."""
    vectors = []
    stubs = lambda: [Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1), Stub(0x4066A8, args=1, regs=("ecx",), pop=4)]
    for p, l, a in ((0, 0, 0), (0x40900000, 0, 0), (0, 0x40910000, 0), (0, 0, ARCH), (0x40900000, 0x40910000, 0),
                    (0x40900000, 0, ARCH), (0, 0x40910000, ARCH), (0x40900000, 0x40910000, ARCH), (0xFFFFFFFF, 1, 0x80000000)):
        world = [(plain, dword(p)), (lit, dword(l)), (archive, dword(a))]
        vectors.append(run(read, entry, size, world, stubs()))
    return vectors


def getter_vectors(read, entry, global_address):
    """A texture getter: returns the global's dword."""
    return [run(read, entry, 6, [(global_address, dword(value))], []) for value in (0, 0x40900000, 0xFFFFFFFF)]


def loader_vectors(read, entry, size, archive, lit, plain, areas=None):
    """A loader: allocation success and failure (over the areas, for the loaders that look at the area)."""
    vectors = []
    for area in areas if areas is not None else (None,):
        for allocation in (ARCH, 0):
            stubs = [Stub(0x8581C5, args=1, ret=[allocation]), Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14),
                     Stub(0x8009DC, args=1, ret=[0x40B00000, 0x40B10000]), Stub(0x5B90D0, regs=("ecx",))]
            if area is not None:
                stubs.insert(0, Stub(0x807AC0, ret=[area]))
            world = [(archive, dword(0x11112222)), (lit, dword(0x33334444)), (plain, dword(0x55556666))]
            vectors.append(run(read, entry, size, world, stubs))
    return vectors


def editor_vectors(read, entry, size, archive, fillers):
    """The lab door editors: the cap, the tail slot, the model select and the lines."""
    vectors = []
    for cap, selector, first in ((0, 0, 0), (0xFB, 1, 2), (0xFC, 2, 3), (0xFD, 0xFFFFFFFF, 4), (0x7FFFFFFF, 5, 5), (0x80000000, 0x80000000, 6),
                                 (0xFFFFFFFF, 0x7FFFFFFF, 0xFFFFFFFF)):
        stubs = [Stub(0x61C84C, regs=("ecx",)), Stub(0x5B8610, args=1, regs=("ecx",), pop=4, ret=[0x40900000]), Stub(0x61CDB0, args=3)]
        world = [door([(0x84, cap), (0x88, selector), (0xC8, first), (0xD4, 0x99)]), vtable(), (archive, dword(ARCH))]
        vectors.append(run(read, entry, size, world, stubs, ecx=OBJ, fillers=fillers))
    return vectors


def select_vectors(read, entry, size, archive, selectors):
    """The model selects."""
    vectors = []
    for selector in selectors:
        stubs = [Stub(0x5B8610, args=1, regs=("ecx",), pop=4, ret=[0x40900000])]
        world = [door([(0x88, selector), (0xD4, 0x99)]), (archive, dword(ARCH))]
        vectors.append(run(read, entry, size, world, stubs, ecx=OBJ))
    return vectors


def generate(read):
    """Write the five piece door fixtures."""
    areas = (0x1C, 0x1D, 0, 5, 0xFFFFFFFF, 0x1E)
    write("006208A0_piece_door.json", base_vectors(read))

    atui = constructor_vectors(read, 0x620F90, 431, 0xA8EC8C, "four")
    atui += release_vectors(read, 0x621140, 104, 0xA8EC84, 0xA8EC88, 0xA8EC8C)
    atui += getter_vectors(read, 0x6211A8, 0xA8EC84) + getter_vectors(read, 0x6211B0, 0xA8EC88)
    atui += loader_vectors(read, 0x6220FC, 462, 0xA8EC8C, 0xA8EC88, 0xA8EC84, areas)
    write("00620F90_door_x4_atui.json", atui)

    u = constructor_vectors(read, 0x6211B8, 431, 0xA8EC80, "four")
    u += release_vectors(read, 0x621368, 104, 0xA8EC78, 0xA8EC7C, 0xA8EC80)
    u += getter_vectors(read, 0x6213D0, 0xA8EC78) + getter_vectors(read, 0x6213D8, 0xA8EC7C)
    u += loader_vectors(read, 0x621F2C, 462, 0xA8EC80, 0xA8EC7C, 0xA8EC78, areas)
    write("006211B8_door_x4_u.json", u)

    large = release_vectors(read, 0x6213E0, 104, 0xA8EC6C, 0xA8EC70, 0xA8EC74)
    large += editor_vectors(read, 0x621448, 100, 0xA8EC74, [0x130020, 0x130021])
    large += select_vectors(read, 0x6214AC, 78, 0xA8EC74, (0xFFFFFFFF, 0x80000000, 0, 1, 2, 0x7FFFFFFF))
    large += constructor_vectors(read, 0x6214FC, 420, 0xA8EC74, "large")
    large += getter_vectors(read, 0x6216A0, 0xA8EC6C) + getter_vectors(read, 0x6216A8, 0xA8EC70)
    large += update_vectors(read, 0x6216B0, 1066, True)
    large += loader_vectors(read, 0x621E70, 186, 0xA8EC74, 0xA8EC70, 0xA8EC6C)
    write("006213E0_labo_door_large.json", large)

    normal = release_vectors(read, 0x621ADC, 104, 0xA8EC60, 0xA8EC64, 0xA8EC68)
    normal += editor_vectors(read, 0x621B44, 85, 0xA8EC68, [0x130020])
    normal += select_vectors(read, 0x621B9C, 24, 0xA8EC68, (0, 5))
    normal += constructor_vectors(read, 0x621BB4, 495, 0xA8EC68, "normal")
    normal += getter_vectors(read, 0x621DA4, 0xA8EC60) + getter_vectors(read, 0x621DAC, 0xA8EC64)
    normal += loader_vectors(read, 0x621DB4, 186, 0xA8EC68, 0xA8EC64, 0xA8EC60)
    write("00621ADC_labo_door_normal.json", normal)
