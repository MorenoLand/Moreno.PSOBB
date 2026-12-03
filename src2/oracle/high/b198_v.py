"""Batch 198, tag v: the field objects at 0x00630C44..0x00632000.

The seventh-entry landmine (vtable 0x00B2AE20) with the area chime slots (0x00630CD0, 0x00630DA8), the monitor (0x00B2B040),
the sekihi capsule object (0x00B2B110) and the monument (0x00B2B200), with their factories (0x00630DC0, 0x006314EC, 0x006318C4,
0x00631E38), loaders, releases and static initializer.
"""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

FPU = {"fpcw": X87_DOUBLE}
NAN = 0x7FC00000
NNAN = 0xFFC00000
INF = 0x7F800000
NINF = 0xFF800000


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def img(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with dword cells at the given offsets."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


OBJ = 0x40200000
VT = 0x40210000
EFFECTS = [0x40220000, 0x40224000]
EFFECT_VT = 0x40230000
ARCH = 0x40240000
PARTS = 0x40250000
CHAIN = [0x40400000 + 0x100 * k for k in range(8)]
PLAYER = 0x40600000
TABLE = 0x40700000
PARENT = 0x40280000
SLOT_VIEW = 0x40F00100
SLOT_SET = 0x40F00200
SLOT_E0 = 0x40F00300
SLOT_E8 = 0x40F00400
SLOT_EC = 0x40F00500
SLOT_E10 = 0x40F00600
FLAGS = (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001)


def object_region(size, cells=None):
    """The object region, with the vtable slot region the in-view check reads."""
    return [(OBJ, img(size, {0: VT, **(cells or {})})), (VT, img(0x40, {0x24: SLOT_VIEW}))]


def view_stub(views):
    """The in-view slot with its return list."""
    return Stub(SLOT_VIEW, regs=("ecx",), args=2, pop=8, ret=views)


def deleting_vectors(read, entry, size, plain, stubs, cells=None, obj_size=0x400):
    """The deleting destructor over flag values, or the plain destructor once."""
    regions = [(OBJ, img(obj_size, cells))]
    if plain:
        return [scenario(read, entry, size, regions, stubs, ecx=OBJ)]
    return [scenario(read, entry, size, regions, stubs + [Stub(0x5C2F74, args=1)], ecx=OBJ, stack=[flags]) for flags in FLAGS]


def release_vectors(read, entry, size, archive_global):
    """The archive release over a set and a clear global."""
    delete = Stub(0x4066A8, regs=("ecx",), args=1, pop=4)
    return [scenario(read, entry, size, [(archive_global, dword(value))], [delete]) for value in (ARCH, 0, 1, 0xFFFFFFFF)]


def loader_vectors(read, entry, size, archive_global, extra_regions=(), extra_stubs=(), extra=None):
    """The archive loader over a successful allocation."""
    stubs = [Stub(0x8581C5, args=1, ret=ARCH), Stub(0x5B7A84, regs=("ecx",), args=5, pop=20)] + list(extra_stubs)
    regions = [(archive_global, dword(0x5A5A5A5A)), (ARCH, img(0x440, {0x42C: PARTS}))] + list(extra_regions)
    return scenario(read, entry, size, regions, stubs, allocated=ARCH, **(extra or {}))


def create_vector(read, entry, alloc, regions, stubs, spawn, rets):
    """A factory call: allocation result, task list global and the constructor's regions and stubs."""
    rets = dict(rets, alloc=[alloc])
    return scenario(read, entry, 0x7B, regions + [(0xACA350, dword(PARENT))], [Stub(0x5CABA4, args=1, ret=alloc)] + stubs,
                    stack=[spawn], registers=dict(FPU), rets=rets)


# 0x00630C44..0x00630E3C: the seventh-entry landmine and the chime slots.

def mine_stubs(models, textures):
    """The landmine constructor's callees."""
    return [Stub(0x62ED74, regs=("ecx",), args=1, pop=4), Stub(SLOT_SET, regs=("ecx",), args=1, pop=4), Stub(0x77A1F4, regs=("ecx",)),
            Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=textures),
            Stub(0x62DF24, regs=("ecx",)), Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B999C, args=1), Stub(0x7B4F54, regs=("ecx",))]


def mine_regions(cells, mode, typeword=0x66660001):
    """The landmine constructor's object and globals."""
    return [(OBJ, img(0x400, cells)), (0x9C60A4, dword(typeword)), (0xA8EF98, dword(ARCH)), (0xA9CD68, dword(mode)),
            (0xB2AE34, dword(SLOT_SET))]


MINE_MODELS, MINE_TEXTURES = [0x40810000, 0x40820000], [0x40830000, 0x40840000]


def mine_vectors(read):
    """The landmine destructors, constructor and factory and the chime slots."""
    vectors = []
    dtor = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x62EE7C, regs=("ecx",))]
    vectors += deleting_vectors(read, 0x630C44, 33, False, dtor)
    vectors += deleting_vectors(read, 0x630C68, 102, True, dtor)

    rets = {"model": MINE_MODELS, "textures": MINE_TEXTURES}

    def construct(cells, mode):
        cells = dict({0x30: 0x00001234, 0x38: fb(1.5), 0x3C: fb(-2.5), 0x40: fb(3.5), 0x68: fb(2.0), 0x6C: fb(4.0),
                      0x84: 1, 0x88: 1, 0x8C: 1}, **{}) | cells
        vectors.append(scenario(read, 0x630E3C, 571, mine_regions(cells, mode), mine_stubs(MINE_MODELS, MINE_TEXTURES), ecx=OBJ,
                                stack=[PARENT, 0x40290000], registers=dict(FPU), rets=rets))

    for first, second, third, mode in ((0, 0, 0, 0), (1, 1, 1, 1), (3, 2, 2, 3), (5, 5, 5, 3), (0xFFFFFFFF, 0xFFFFFFFF, 0xFFFFFFFF, 2),
                                       (7, 6, 9, 3), (0x7FFFFFFF, 0x7FFFFFFF, 0x7FFFFFFF, 0), (0x80000000, 0x80000000, 0x80000000, 1),
                                       (2, 4, 0, 3), (4, 5, 1, 0xFFFFFFFF), (100, 0, 5, 3), (1, 0xFFFFFFFB, 2, 5), (16777217, 3, 3, 0),
                                       (3, 3, 0x80000001, 4), (0x10000, 1, 0x7FFFFFFE, 3)):
        construct({0x84: first, 0x88: second, 0x8C: third}, mode)
    for a, b in ((fb(1.0), fb(1.0)), (0, 0x80000000), (fb(3.4e38), fb(-3.4e38)), (NAN, INF), (INF, NINF), (NNAN, fb(123.456)),
                 (fb(1e-40), fb(-0.25)), (fb(-120.0), fb(-60.0)), (fb(0.1), fb(0.3))):
        for mode in (0, 3):
            construct({0x68: a, 0x6C: b}, mode)
    for flags in (0, 0xFFFFFFFF, 0x60000000, 0x9F9FFFFF):
        construct({0x30: flags}, 3)

    for alloc in (OBJ, 0):
        for spawn in (0x40290000, 0xFFFFFFFF):
            vectors.append(create_vector(read, 0x630DC0, alloc, mine_regions({0x84: 2, 0x88: 2, 0x8C: 2}, 3), mine_stubs(MINE_MODELS, MINE_TEXTURES),
                                         spawn, rets))

    for area in list(range(0x20)) + [0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x1D, 0x1E, 0x100]:
        vectors.append(scenario(read, 0x630CD0, 215, [], [Stub(0x807AC0, ret=area), Stub(0x814298, args=4)], ecx=OBJ,
                                rets={"area": [area]}))
    for ecx in (OBJ, 0x40200010, 0xFFFFFD00):
        vectors.append(scenario(read, 0x630DA8, 21, [], [Stub(0x50B510, args=2)], ecx=ecx))
    write("00630C44_mine_object7.json", vectors)


# 0x00631078..0x00631818: the monitor.

def matrix_stubs():
    """The matrix and model draw callees."""
    return [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
            Stub(0x829CC8, regs=("ecx",)), Stub(0x8321D8, args=1), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82DA80),
            Stub(0x830B74, regs=("ecx",), args=3, pop=12)]


def chain_regions(count, tag, cells=None):
    """Model nodes: node k has model tag+k at +4 and node k+1 at +0x30 (the last has none); cells {(node, offset): value}."""
    regions = []
    for k in range(count):
        node = {4: tag + 0x10 * k, 0x30: CHAIN[k + 1] if k + 1 < count else 0}
        for (index, offset), value in (cells or {}).items():
            if index == k:
                node[offset] = value
        regions.append((CHAIN[k], img(0x40, node, 0x33)))
    return regions


def effect_regions(players):
    """The two screen motion players (a value of 0 means none)."""
    regions = [(EFFECT_VT, img(0x20, {0: SLOT_E0, 8: SLOT_E8, 0xC: SLOT_EC, 0x10: SLOT_E10}))]
    for k, present in enumerate(players):
        if present:
            regions.append((EFFECTS[k], img(0x20, {0: EFFECT_VT})))
    return regions


def players_global(players):
    """The 0x00A8EFD8 pair of motion player pointers."""
    return [(0xA8EFD8, dword(EFFECTS[0] if players[0] else 0) + dword(EFFECTS[1] if players[1] else 0))]


def monitor_vectors(read):
    """The monitor destructors, draw, update, release, initializer, constructor, factory and loader."""
    vectors = []
    dtor = [Stub(0x6131F4, regs=("ecx",))]
    vectors += deleting_vectors(read, 0x631078, 33, False, dtor)
    vectors += deleting_vectors(read, 0x63109C, 77, True, dtor)

    def draw(view, mode, players, cc=fb(3.25), d0=fb(0.75), extra_cells=None):
        cells = {0x24: 0x66660001, 0x34: PARTS, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x60: 0x1234, 0x84: mode, 0xC0: fb(500.0),
                 0xC4: fb(15.0), 0xCC: cc, 0xD0: d0}
        cells.update(extra_cells or {})
        regions = object_region(0x100, cells) + [(PARTS, img(0x40, {0x2C: CHAIN[0]}, 0x44))] + chain_regions(6, 0x70000000)
        regions += players_global(players) + effect_regions(players)
        stubs = [view_stub([view]), Stub(0x835F78), Stub(0x82FA0C, regs=("ecx",), args=3, pop=12), Stub(0x83603C),
                 Stub(SLOT_EC, regs=("ecx",), args=1, pop=4), Stub(SLOT_E10, regs=("ecx",))] + matrix_stubs()
        vectors.append(scenario(read, 0x6310EC, 511, regions, stubs, ecx=OBJ, registers=dict(FPU), rets={"view": [view]}))

    for view in (0, 1, 2, 0xFFFFFFFF):
        draw(view, 1, (True, True))
    for mode in (0, 1, 2, 3, 4, 0xFFFFFFFF, 0x80000000):
        for players in ((True, True), (False, False), (True, False), (False, True)):
            draw(1, mode, players)
    for cc, d0 in ((0, 0), (0x80000000, 0x80000000), (NAN, NAN), (INF, NINF), (fb(-7.5), fb(1e30))):
        for mode in (0, 1, 2, 3):
            draw(1, mode, (True, True), cc=cc, d0=d0)

    def update(state, source=5, last=5, players=(True, True), s0=fb(0.25), s1=fb(0.125), cc=fb(1.0), d0=fb(0.5), d4=fb(1.0), mode=1):
        regions = [(OBJ, img(0x100, {0x84: mode, 0xAC: state, 0xCC: cc, 0xD0: d0, 0xD4: d4})), (0xA9C4EC, dword(source)),
                   (0xA8EFE8, dword(last)), (0xA8EFD0, dword(s0) + dword(s1))] + players_global(players) + effect_regions(players)
        vectors.append(scenario(read, 0x6312EC, 420, regions, [Stub(SLOT_E8, regs=("ecx",), args=2, pop=8)], ecx=OBJ,
                                registers=dict(FPU)))

    for source, last in ((5, 5), (6, 5), (0, 0xFFFFFFFF), (0xFFFFFFFF, 0)):
        for players in ((True, True), (False, False), (True, False), (False, True)):
            update(1, source, last, players)
    for state in (1, 2, 3, 0, 4, 0xFFFFFFFF, 0x80000000):
        update(state)
    for cc, d0 in ((fb(9.5), fb(0.5)), (fb(9.75), fb(0.5)), (fb(9.7499), fb(0.0)), (fb(10.0), fb(0.0)), (fb(20.0), fb(7.0)), (0, 0), (NAN, fb(1.0)),
                   (fb(1.0), NAN), (INF, fb(1.0)), (NINF, NINF), (fb(-5.0), fb(-5.0)), (0x80000000, 0x80000000), (fb(1e-30), fb(1e-30))):
        for s0, s1 in ((fb(0.25), fb(0.125)), (fb(0.0), fb(0.0)), (fb(-0.25), fb(-1.0)), (NAN, fb(1.0)), (fb(0.6666667), fb(0.06666667))):
            update(1, cc=cc, d0=d0, s0=s0, s1=s1)
    for d4 in (fb(298.0), fb(299.0), fb(299.5), fb(300.0), fb(0.0), NAN, INF, fb(-5.0), fb(1e30), 0x80000000, fb(299.99997)):
        update(2, d4=d4)
    for cc, d0 in ((fb(1.0), fb(1.0)), (fb(0.25), fb(0.125)), (fb(0.3), fb(0.1)), (fb(10.0), fb(1.0)), (0, 0), (0x80000000, fb(2.0)), (NAN, fb(1.0)),
                   (fb(1.0), NAN), (INF, INF), (NINF, fb(1.0)), (fb(-1.0), fb(-1.0)), (fb(0.2500001), fb(5.0))):
        for s0, s1 in ((fb(0.25), fb(0.125)), (fb(0.0), fb(0.0)), (fb(-0.5), fb(0.5)), (NAN, NAN)):
            update(3, cc=cc, d0=d0, s0=s0, s1=s1)
    for state in (0, 4):
        for d4 in (fb(58.0), fb(59.0), fb(59.5), fb(60.0), fb(0.0), NAN, INF, NINF, fb(-5.0), fb(1e30), 0x80000000, fb(58.99999)):
            update(state, d4=d4)
    for mode in (0, 1, 2, 3, 4, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE):
        update(0, d4=fb(59.5), mode=mode)

    for players in ((True, True), (False, False), (True, False), (False, True)):
        for archive in (ARCH, 0):
            regions = [(0xA8EFD8, dword(EFFECTS[0] if players[0] else 0) + dword(EFFECTS[1] if players[1] else 0) + dword(0x1111) +
                        dword(0x2222) + dword(0x3333) + dword(archive)), (0xA8EFD0, dword(0x4444) + dword(0x5555))] + effect_regions(players)
            vectors.append(scenario(read, 0x631490, 89, regions, [Stub(SLOT_E0, regs=("ecx",), args=1, pop=4),
                                                                   Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    vectors.append(scenario(read, 0x631668, 21, [(0xA8EFD0, fill(8, 0x5A))], []))

    parent, typeword = PARENT, 0x66660002
    for mode in (0, 1, 2, 3, 4, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
        for flags in (0, 0xFFFFFFFF):
            regions = [(OBJ, img(0x100, {0x30: flags, 0x84: mode})), (0xACA350, dword(parent)), (0x9C60C0, dword(typeword)),
                       (0xA8EFEC, dword(ARCH)), (0xB2B054, dword(SLOT_SET))]
            stubs = [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(SLOT_SET, regs=("ecx",), args=1, pop=4),
                     Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[0x40810000]), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=[0x40830000])]
            vectors.append(scenario(read, 0x631564, 257, regions, stubs, ecx=OBJ, stack=[0x40290000 + mode % 0x100],
                                    rets={"model": [0x40810000], "textures": [0x40830000]}))
    ctor_regions = [(OBJ, img(0x100, {0x84: 2})), (0x9C60C0, dword(typeword)), (0xA8EFEC, dword(ARCH)), (0xB2B054, dword(SLOT_SET))]
    ctor_stubs = [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(SLOT_SET, regs=("ecx",), args=1, pop=4),
                  Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[0x40810000]), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=[0x40830000])]
    for alloc in (OBJ, 0):
        vectors.append(scenario(read, 0x6314EC, 0x75, ctor_regions + [(0xACA350, dword(PARENT))], [Stub(0x5CABA4, args=1, ret=alloc)] + ctor_stubs,
                                stack=[0x40290077], rets={"alloc": [alloc], "model": [0x40810000], "textures": [0x40830000]}))

    chain = [(PARTS, img(0x40, {8: CHAIN[1]}, 0x44)), (CHAIN[1], img(0x40, {0x2C: CHAIN[2]}, 0x45)), (CHAIN[2], img(0x40, {0x30: CHAIN[3]}, 0x46)),
             (CHAIN[3], img(0x40, {0x30: CHAIN[4]}, 0x47)), (CHAIN[4], img(0x40, {4: 0x70000044, 0x30: CHAIN[5]}, 0x48)),
             (CHAIN[5], img(0x40, {0x30: CHAIN[6]}, 0x49)), (CHAIN[6], img(0x40, {4: 0x70000066}, 0x4A))]
    players = [0x40220000, 0x40224000]
    vectors.append(loader_vectors(read, 0x631680, 267, 0xA8EFEC, chain + [(0xA8EFD8, fill(0x14, 0x5A))], [Stub(0x66F3D4, args=3, ret=players)],
                                  {"rets": {"motion": players}}))
    write("00631078_fs_monitor.json", vectors)


# 0x0063178C..0x00631A90: the sekihi object.

def sekihi_vectors(read):
    """The sekihi destructors, draw, release, constructor, factory and loader."""
    vectors = []
    dtor = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x628D94, regs=("ecx",))]
    vectors += deleting_vectors(read, 0x63178C, 33, False, dtor, obj_size=0x100)
    vectors += deleting_vectors(read, 0x6317B0, 102, True, dtor, obj_size=0x100)

    models = [0x40810000, 0x40820000, 0x40830000]
    for view in (1, 0, 2, 0xFFFFFFFF, 0x80000000):
        regions = object_region(0x100, {0x24: 0x66660001, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x60: 0x1234, 0xC0: fb(500.0), 0xC4: fb(50.0)})
        regions.append((0xA8EFF8, dword(ARCH)))
        stubs = [view_stub([view]), Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x831758, regs=("ecx",))] + matrix_stubs()
        vectors.append(scenario(read, 0x631818, 137, regions, stubs, ecx=OBJ, rets={"view": [view], "model": models}))

    vectors += release_vectors(read, 0x6318A4, 30, 0xA8EFF8)

    def constructor(cells, flags_entry=0x631940, size=204, alloc=None):
        regions = [(OBJ, img(0x100, cells)), (0x9C60E4, dword(0x66660003)), (0xA8EFF8, dword(ARCH)), (0xB2B124, dword(SLOT_SET))]
        stubs = [Stub(0x628EF4, regs=("ecx",), args=1, pop=4), Stub(SLOT_SET, regs=("ecx",), args=1, pop=4),
                 Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[0x40810000]), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=[0x40830000]),
                 Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B999C, args=1), Stub(0x7B4F54, regs=("ecx",)), Stub(0x628DE4, regs=("ecx",))]
        return regions, stubs

    for spawn in (0x40290000, 0, 0xFFFFFFFF):
        regions, stubs = constructor({0x30: 0x1234})
        vectors.append(scenario(read, 0x631940, 204, regions, stubs, ecx=OBJ, stack=[PARENT, spawn],
                                rets={"model": [0x40810000], "textures": [0x40830000]}))
    for alloc in (OBJ, 0):
        regions, stubs = constructor({0x30: 0x1234})
        vectors.append(create_vector(read, 0x6318C4, alloc, regions, stubs, 0x40290077, {"model": [0x40810000], "textures": [0x40830000]}))

    for alloc in (ARCH, 0):
        stubs = [Stub(0x8581C5, args=1, ret=alloc), Stub(0x5B7A84, regs=("ecx",), args=5, pop=20)]
        vectors.append(scenario(read, 0x631A0C, 131, [(0xA8EFF8, dword(0x5A5A5A5A))], stubs, allocated=alloc))
    write("0063178C_fs_sekihi.json", vectors)


# 0x00631A90..0x00632000: the monument.

def monument_vectors(read):
    """The monument destructors, draw, update, accept step, release, factory and constructor."""
    vectors = []
    dtor = [Stub(0x5CDCC0, args=1), Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x6131F4, regs=("ecx",))]
    for effect in (0, 0x40260000):
        vectors += deleting_vectors(read, 0x631A90, 33, False, dtor, {0xE8: effect}, 0x100)
        vectors += deleting_vectors(read, 0x631AB4, 117, True, dtor, {0xE8: effect}, 0x100)

    record = 0x40270000
    child = 0x40280000

    def draw(view, shake, direction, glow, randoms=(0x1234, 0x4321), flags=0x12, color_floats=None):
        cells = {0x24: 0x66660001, 0x34: record, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x60: 0x1234, 0xC0: fb(500.0), 0xC4: fb(50.0),
                 0xC8: shake, 0xCC: direction, 0xD8: glow, 0xDC: fb(0.25), 0xE0: fb(0.5), 0xE4: fb(0.75)}
        regions = object_region(0x100, cells)
        regions += [(record, img(0x40, {4: 0x70000001, 8: fb(4.0), 0xC: fb(5.0), 0x10: fb(6.0), 0x2C: child}, 0x44)),
                    (child, img(0x40, {4: 0x70000002, 8: fb(7.0), 0xC: fb(8.0), 0x10: fb(9.0)}, 0x45)),
                    (0xAF034C, dword(flags)), (0xAAB518, dword(0x5A5A5A5A)), (0x9FF9B0, dword(fb(1.0)) * 4)]
        stubs = [view_stub([view]), Stub(0x8587A5, ret=list(randoms)), Stub(0x82D710, args=1, deref=[(0, 16)])] + matrix_stubs()
        vectors.append(scenario(read, 0x631B2C, 432, regions, stubs, ecx=OBJ, registers=dict(FPU), rets={"view": [view], "random": list(randoms)}))

    for view in (1, 0, 2, 0xFFFFFFFF, 0x80000000):
        draw(view, 1, 1, fb(-0.5))
        draw(view, 0, 1, fb(-0.5))
    for shake in (0, 1, 2, 0xFFFFFFFF):
        for direction in (0, 1, 7):
            draw(1, shake, direction, fb(-0.5))
    for glow in (fb(-0.05), fb(-0.0501), fb(-0.0499), fb(-0.06), 0, 0x80000000, fb(0.1), NAN, INF, NINF, fb(-1.0), fb(-0.9499), fb(-0.9501),
                 fb(-2.0), fb(-1e30), fb(1e30)):
        for direction in (0, 1):
            draw(1, 1, direction, glow)
    for randoms in ((0, 0), (0x7FFF, 0x7FFF), (0xFFFFFFFF, 0x80000000), (1, 0x7FFFFFFF), (0x4000, 0xC000)):
        draw(1, 1, 1, fb(-0.5), randoms=randoms)
    for flags in (0, 0xFFFFFFFF, 0x20, 0x5A5A5A5A):
        draw(1, 1, 0, fb(-0.5), flags=flags)

    def update(state, build=0, view=1, effect=0x40260000, sound=0x1234):
        regions = [(OBJ, img(0x100, {0xAC: state, 0xEC: view, 0xE8: effect, 0xD4: sound, 0x38: fb(1.0)}))]
        stubs = [Stub(0x6DC358, ret=build), Stub(0x6946A8, args=2), Stub(0x508F48, regs=("ecx",)), Stub(0x8144B0, args=5)]
        vectors.append(scenario(read, 0x631CDC, 122, regions, stubs, ecx=OBJ, rets={"build": [build]}))

    for state in (1, 2, 0, 3, 0xFFFFFFFF, 0x80000000):
        for build in (0, 1, 2):
            for view in (1, 0, 2):
                for effect in (0x40260000, 0):
                    update(state, build, view, effect)
    for sound in (0, 0xFFFFFFFF, 0x451):
        update(2, sound=sound)

    def accept(slot, state=1, player=PLAYER, record_ptr=record, ident=5, angle=0x1234, table_hi=0x7777, low_start=0x9999):
        entry = TABLE
        table_ptr = (entry - ident * 4) & 0xFFFFFFFF
        cells = {0xAC: state, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x80: record_ptr}
        regions = [(OBJ, img(0x100, cells)), (PLAYER, img(0x80, {0x38: fb(10.0), 0x3C: fb(20.0), 0x40: fb(30.0)}, 0x66)),
                   (0xAB02BC, dword(table_ptr)), (TABLE, struct.pack("<HH", low_start, table_hi) + bytes(8)),
                   (record, img(0x40, {4: ident & 0xFFFF}, 0x55))]
        stubs = [Stub(0x68D5A8, args=1, ret=player), Stub(0x7A90A8, args=2, ret=angle, deref=[(0, 12), (1, 12)]),
                 Stub(0x694430, regs=("ecx",), args=2, pop=8), Stub(0x7B5038, regs=("ecx",), args=1, pop=4, deref=[(0, 4)])]
        vectors.append(scenario(read, 0x631D58, 191, regions, stubs, ecx=OBJ, stack=[slot], rets={"player": [player], "angle": [angle]}))

    for slot in (3, 0x12345, 0xFFFF0003, 0xFFFFFFFF, 0):
        accept(slot)
    for state in (0, 2, 3, 0xFFFFFFFF, 1):
        accept(7, state)
    accept(7, player=0)
    accept(7, record_ptr=0)
    for ident in (0, 1, 0xB9E, 0xB9F, 0xBA0, 0x7FFF, 0x8000, 0xFFFF, 0xF000, 0x1000, 0x5):
        accept(7, ident=ident)
    for table_hi, low in ((0, 0), (0xFFFF, 0xFFFF), (0x8000, 1)):
        accept(7, table_hi=table_hi, low_start=low)
    accept(7, angle=0)
    accept(7, angle=0xFFFFFFFF)

    vectors += release_vectors(read, 0x631E18, 30, 0xA8F010)

    def construct_regions(area_session, cells=None):
        return [(OBJ, img(0x100, cells)), (0x9C615C, dword(0x66660004)), (0xA8F010, dword(ARCH)), (ARCH, img(0x440, {0x42C: PARTS})),
                (PARTS, img(0x20, {8: 0x40810000, 0xC: 0x40830000}, 0x44)), (0x9F9860, dword(area_session)), (0xB2B214, dword(SLOT_SET))]

    def construct_stubs(area, tracked, session):
        return [Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(SLOT_SET, regs=("ecx",), args=1, pop=4), Stub(0x7B9A88, regs=("ecx",), args=2, pop=8),
                Stub(0x7B999C, args=1), Stub(0x7B4F54, regs=("ecx",)), Stub(0x807AC0, ret=area), Stub(0x509590, args=2, ret=tracked),
                Stub(0x78B1C4, ret=session)]

    for area in (4, 7, 0, 1, 5, 6, 8, 0xFFFFFFFF, 0x80000004):
        for flag, session in ((1, 1), (0, 1), (1, 2), (1, 0), (2, 1), (0xFFFFFFFF, 1)):
            if area not in (4, 0) and (flag, session) != (1, 1):
                continue
            vectors.append(scenario(read, 0x631EB4, 426, construct_regions(flag, {0x8: 0x12340000, 0x30: 0x77}), construct_stubs(area, 0x40260000, session),
                                    ecx=OBJ, stack=[PARENT, 0x40290000], rets={"area": [area], "session": [session], "tracked": [0x40260000]}))
    for alloc in (OBJ, 0):
        vectors.append(create_vector(read, 0x631E38, alloc, construct_regions(0), construct_stubs(7, 0x40260000, 1), 0x40290055,
                                     {"area": [7], "session": [1], "tracked": [0x40260000]}))
    write("00631A90_fs_monument.json", vectors)


def generate(read):
    """Write the landmine, monitor, sekihi and monument fixtures."""
    mine_vectors(read)
    monitor_vectors(read)
    sekihi_vectors(read)
    monument_vectors(read)
