"""Batch 196, tag o: the moto field objects at 0x00628088..0x006296A4.

The hanger moto (vtable 0x00B293A0), the kaifuku moto recovery machine (0x00B29458), the capsule object base
(0x00B294E0) and the jungle tree (0x00B295C0) with their resource loaders, releases and static initializers.
"""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

FPU = {"fpcw": X87_DOUBLE}
NAN = 0x7FC00000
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


def numbered(size, tag, cells=None):
    """A region whose dword k reads tag + k, with dword cells set."""
    data = bytearray(b"".join(dword(tag + k) for k in range(size // 4)))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


OBJ = 0x40200000
VT = 0x40210000
PVT = 0x40220000
PLAYER = [0x40600000 + 0x1000 * k for k in range(4)]
SLOT = 0x40F00000
SLOT_VIEW, SLOT_COND, SLOT_PLAYER = SLOT + 0x100, SLOT + 0x200, SLOT + 0x300
NULLSUB = 0x61CDB0
ARCH = 0x40240000
PARTS = 0x40250000
CHAIN = [0x40400000 + 0x100 * k for k in range(8)]
LOCAL = 0xA9C4F4


def chain(links, tag=0x11000000, cells=None, count=8):
    """The model nodes of a draw chain: links is {node: {offset: target node}}, cells {(node, offset): value}."""
    regions = []
    for k, address in enumerate(CHAIN[:count]):
        node_cells = {4: 0x40500000 + 0x10 * k}
        for offset, target in links.get(k, {}).items():
            node_cells[offset] = CHAIN[target]
        for (node, offset), value in (cells or {}).items():
            if node == k:
                node_cells[offset] = value
        regions.append((address, numbered(0x40, tag + 0x100 * k, node_cells)))
    return regions


def vtable_regions():
    """The vtable slots of the capsule objects: slot 9 view check, slot 12 condition, slots 13 and 14 empty."""
    return [(VT + 0x24, img(0x18, {0: SLOT_VIEW, 0xC: SLOT_COND, 0x10: NULLSUB, 0x14: NULLSUB}))]


def matrix_stubs():
    """The matrix and model draw callees."""
    return [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
            Stub(0x829CC8, regs=("ecx",)), Stub(0x8321D8, args=1), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82DA80)]


def view_stub(view):
    """The in-view slot with its return list."""
    return Stub(SLOT_VIEW, regs=("ecx",), args=2, pop=8, ret=view)


def destructor_vectors(read, entry, size, deleting, stubs, obj_cells=None):
    """The deleting destructor over flag values, or the plain destructor once."""
    vectors = []
    regions = [(OBJ, img(0x100, obj_cells))]
    if deleting:
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001):
            vectors.append(scenario(read, entry, size, regions, stubs + [Stub(0x5C2F74, args=1)], ecx=OBJ, stack=[flags]))
    else:
        vectors.append(scenario(read, entry, size, regions, stubs, ecx=OBJ))
    return vectors


def release_vectors(read, entry, archive_global):
    """The archive release over a set and a clear global."""
    delete = Stub(0x4066A8, regs=("ecx",), args=1, pop=4)
    return [scenario(read, entry, 30, [(archive_global, dword(value))], [delete])
            for value in (ARCH, 0, 1, 0xFFFFFFFF)]


def loader_vectors(read, entry, size, archive_global, descriptor, area=None):
    """The archive loader over a successful and a failed allocation (and areas, when the loader selects by area)."""
    vectors = []
    cases = [(None, ARCH), (None, 0)] if area is None else [(a, ARCH) for a in area] + [(area[0], 0), (0x23, 0)]
    for value, allocation in cases:
        stubs = [Stub(0x8581C5, args=1, ret=allocation), Stub(0x5B7A84, regs=("ecx",), args=5, pop=20)]
        extra = {}
        if value is not None:
            stubs.append(Stub(0x807AC0, ret=value))
            extra["rets"] = {"area": [value]}
        vectors.append(scenario(read, entry, size, [(archive_global, dword(0x5A5A5A5A))], stubs, allocated=allocation, **extra))
    return vectors


def constructor_stubs(base, colliders=True, transform=True):
    """The constructor callees."""
    stubs = [base, Stub(0x7BA33C, regs=("ecx",), args=1, pop=4), Stub(0x7B9A88, regs=("ecx",), args=2, pop=8)]
    if transform:
        stubs.append(Stub(0x7B999C, args=1))
    stubs.append(Stub(0x7B4F54, regs=("ecx",)))
    return stubs


# 0x00628088..0x00628430: the hanger moto.

def hanger_vectors(read):
    """The hanger moto destructors, draw, update, archive release, constructor and loader."""
    vectors = []
    dtor = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x6131F4, regs=("ecx",))]
    vectors += destructor_vectors(read, 0x628088, 33, True, dtor)
    vectors += destructor_vectors(read, 0x6280AC, 102, False, dtor)

    links = {0: {0x2C: 1}, 1: {0x30: 2}, 2: {0x30: 3}, 3: {0x2C: 4, 0x30: 5}, 5: {0x2C: 6, 0x30: 7}}

    def draw(view, gate_c, gate_d, angle=0x1234, node_cells=None, base=0x20):
        obj_cells = {0: VT, 0x24: 0x66660001, 0x34: CHAIN[0], 0x60: 0x1234, 0x68: gate_d, 0x6C: gate_c, 0xC0: fb(500.0),
                     0xC4: fb(50.0), 0xC8: angle}
        regions = [(OBJ, img(0x100, obj_cells)), *vtable_regions()] + chain(links, cells=node_cells)
        stubs = [view_stub([view])] + matrix_stubs() + [Stub(0x830C04, regs=("ecx", "edx")), Stub(0x82E9E4, regs=("ecx", "edx"))]
        vectors.append(scenario(read, 0x628114, 398, regions, stubs, ecx=OBJ, registers=dict(FPU), rets={"view": [view]}))

    for view in (0, 1, 7, 0x80000000):
        draw(view, fb(1.0), fb(1.0))
    for gate_c, gate_d in ((0, fb(1.0)), (fb(1.0), 0), (fb(-1.0), fb(2.0)), (NAN, fb(1.0)), (fb(1.0), NAN), (0x80000000, 0x80000000),
                           (1, 0x80000001), (INF, NINF), (NINF, INF), (fb(1e-40), fb(-1e-40)), (fb(5.0), fb(6.0))):
        draw(1, gate_c, gate_d)
    draw(1, fb(1.0), fb(1.0), angle=0xFFFFFFF0, node_cells={(4, 0x18): 0x20, (6, 0x18): 0xFFFFFFFF})
    draw(1, fb(1.0), fb(1.0), angle=0, node_cells={(4, 0x18): 0x80000000, (6, 0x18): 0x7FFFFFFF})
    draw(1, fb(1.0), fb(1.0), angle=0x7FFFFFFF, node_cells={(4, 0x18): 1, (6, 0x18): 0x80000001})

    for angle in (0, 1, 0xFFFFF778, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 0x12345678):
        vectors.append(scenario(read, 0x6282A4, 18, [(OBJ, img(0x100, {0xC8: angle}))], [], ecx=OBJ))

    vectors += release_vectors(read, 0x6282B8, 0xA8ED94)

    parent, type_word = 0x40280000, 0xA8ED98
    for flags in (0, 0x12345678, 0x40000000, 0xFFFFFFFF):
        regions = [(OBJ, img(0x100, {0x30: flags})), (0xACA350, dword(parent)), (0x9C5C5C, dword(type_word)), (0xA8ED94, dword(ARCH)),
                   (ARCH, img(0x440, {0x42C: PARTS})), (PARTS, img(0x20, {8: CHAIN[0], 0xC: 0x40270000}))]
        vectors.append(scenario(read, 0x628350, 224, regions, constructor_stubs(Stub(0x6132E4, regs=("ecx",), args=1, pop=4)), ecx=OBJ,
                                stack=[0x40290000 + flags % 0x100]))
    regions = [(OBJ, img(0x100, {0x30: 0xFFFF0000})), (0xACA350, dword(parent)), (0x9C5C5C, dword(type_word)), (0xA8ED94, dword(ARCH)),
               (ARCH, img(0x440, {0x42C: PARTS})), (PARTS, img(0x20, {8: CHAIN[1], 0xC: 0x40270010}))]
    stubs = constructor_stubs(Stub(0x6132E4, regs=("ecx",), args=1, pop=4))
    stubs[1] = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4, stores=[(OBJ + 0x30, 0x00001234)])
    vectors.append(scenario(read, 0x628350, 224, regions, stubs, ecx=OBJ, stack=[0x40290055], setdata=0x1234, setoff=0x30))

    vectors += loader_vectors(read, 0x628430, 131, 0xA8ED94, 0x9C5C4C)
    write("00628088_hanger_moto.json", vectors)


# 0x006284B4..0x00628C80: the kaifuku moto.

def player_image(slot, hp, hp_max, tp, tp_max, flags=0):
    """A player record with the fields the kaifuku moto reads (words masked by the code that reads them)."""
    return [(0, numbered(0x48, 0x77000000, {0: PVT, 0x1C: 0xAAAA0000 | slot, 0x30: flags})),
            (0x2BC, dword((tp_max << 16) | hp_max & 0xFFFF) + dword(0x77777777)),
            (0x334, dword((tp << 16) | hp & 0xFFFF) + dword(0x78787878) + dword(0x79797979) + dword(0x7A7A7A7A))]


def kaifuku_stubs(rets, with_view=False):
    """The callees of the kaifuku update and its steps; rets holds every return list by name."""
    def r(name, default=0):
        return rets.setdefault(name, [default])

    return [Stub(0x4F7C84, ret=r("pause")), Stub(0x6DC358, ret=r("build")), Stub(0x68D5A8, args=1, ret=r("player")),
            Stub(0x7B5264, regs=("ecx",), args=1, pop=4, st0=True, ret=r("radius", fb(4.0))),
            Stub(0x7A9180, args=2, st0=True, ret=r("dist", fb(1.0)), deref=[(0, 12), (1, 12)]),
            Stub(0x7773D4, regs=("ecx",), args=1, pop=4), Stub(0x777368, regs=("ecx",), args=1, pop=4),
            Stub(0x693348, args=3), Stub(0x68BFE0, regs=("ecx",), ret=r("mask")), Stub(0x695388, regs=("ecx",), ret=r("sta")),
            Stub(0x6953F0, regs=("ecx",), ret=r("stb")), Stub(0x695420, regs=("ecx",)),
            Stub(0x6937C8, regs=("ecx",), args=4, pop=16), Stub(SLOT_PLAYER, regs=("ecx",)),
            Stub(0x50B7A4, args=3, ret=r("effect")), Stub(0x508F14, regs=("ecx",), args=1, pop=4), Stub(0x814298, args=4)]


def kaifuku_regions(obj_cells, players=(), count=0, local=3, step=fb(0.5), table=None):
    """The objects and globals of a kaifuku vector: the object, the player table, the player count and the local slot."""
    entries = list(table) if table is not None else [PLAYER[k] for k in range(len(players))]
    regions = [(OBJ, img(0x100, obj_cells)), (0xAAE168, dword(count)), (0xAAD720, b"".join(dword(e) for e in entries) + bytes(0x20)),
               (LOCAL, dword(local)), (0xA8EDA0, dword(step)), (PVT + 0xD0, dword(SLOT_PLAYER))]
    for k in range(len(players)):
        regions += [(PLAYER[k] + offset, data) for offset, data in players[k]]
    if 0 in entries:
        regions.append((0, img(0x1000, {0x1C: 0xAAAA0003}, 0x11)))
    return regions


def kaifuku_vectors(read):
    """The kaifuku moto destructor, slot checks, draw, update and its steps, release, initializer and loader."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE):
        for effects in ((0, 0), (0x40300000, 0), (0, 0x40300010), (0x40300000, 0x40300010)):
            vectors.append(scenario(read, 0x6284B4, 168,
                                    [(OBJ, img(0x100, {0xEC: effects[0], 0xF0: effects[1]}))],
                                    [Stub(0x5CDCC0, args=1), Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)),
                                     Stub(0x6131F4, regs=("ecx",)), Stub(0x5C2F74, args=1)], ecx=OBJ, stack=[flags]))
    vectors.append(scenario(read, 0x62855C, 9, [], [], ecx=OBJ))
    vectors.append(scenario(read, 0x62855C, 9, [], [], ecx=0xFFFFFF00))

    for build, slot, local in ((1, 3, 3), (1, 4, 3), (0, 3, 3), (0, 4, 3), (2, 0x10005, 5), (0, 0x10005, 5), (0, 0x10005, 0x10005),
                               (0, 0xFFFF, 0xFFFF), (3, 0, 0), (0xFFFFFFFF, 7, 8)):
        vectors.append(scenario(read, 0x628568, 36, [(LOCAL, dword(local))], [Stub(0x6DC358, ret=build)], ecx=OBJ, stack=[slot], rets={"build": [build]}))

    links = {0: {0x2C: 1}, 1: {0x30: 2}}
    for view, angle, node_y, ramp in ((1, 0x1234, 1.5, 0.25), (0, 1, 1.0, 1.0), (7, 0x80000000, 0.0, 0.0), (1, 0xFFFFFFFF, 3.4e38, -3.4e38),
                                      (1, 0, float("nan"), 1.0), (1, 0x7FFFFFFF, 1.0, float("nan")), (1, 5, -0.0, 0.0),
                                      (1, 0x20, 1e-30, -1e-30), (0x80000000, 1, 2.0, 1.0)):
        obj_cells = {0: VT, 0x24: 0x66660001, 0x34: CHAIN[0], 0x60: 0x4321, 0xC0: fb(500.0), 0xC4: fb(50.0), 0xCC: angle,
                     0xD0: fb(ramp) if ramp == ramp else NAN}
        regions = [(OBJ, img(0x100, obj_cells)), *vtable_regions()] + chain(
            links, cells={(2, 0xC): fb(node_y) if node_y == node_y else NAN})
        stubs = [view_stub([view])] + matrix_stubs() + [Stub(0x830B74, regs=("ecx",), args=3, pop=12)]
        vectors.append(scenario(read, 0x62858C, 206, regions, stubs, ecx=OBJ, registers=dict(FPU), rets={"view": [view]}))

    # 0x00628960: the restore step.
    def heal(entry, size, slot, player_present, flags, dist, hp=10, ramp=fb(3.0), step=fb(0.5), y=fb(1.0), local=3, build=0,
             wide=False):
        players = [player_image(5, hp, 100, 20, 50, flags)]
        obj_cells = {0x38: fb(1.0), 0x3C: y, 0x40: fb(3.0), 0xCC: 0x100, 0xD0: ramp, 0xE4: 0x5A5A5A5A, 0xF4: 0xBBBB0000 | slot, 0xAC: 1}
        rets = {"player": [PLAYER[0] if player_present else 0], "dist": [dist], "build": [build]}
        vectors.append(scenario(read, entry, size, kaifuku_regions(obj_cells, players, 1, local, step), kaifuku_stubs(rets), ecx=OBJ,
                                registers=dict(FPU), rets=rets))

    for slot in (0xFFFF, 0x1000, 0xFFF, 0, 0x7FFF):
        for present in (True, False):
            heal(0x628960, 99, slot, present, 0, fb(1.0))
    for flags in (0, 0x800, 0x7FF, 0xFFFFFFFF):
        heal(0x628960, 99, 5, True, flags, fb(1.0))
    for dist in (0, fb(224.0), fb(224.99), fb(225.0), fb(225.01), fb(1e30), NAN, INF, NINF, fb(-1.0)):
        heal(0x628960, 99, 5, True, 0, dist)

    # 0x006289C4 (state 1 step) and 0x006288B4 (state 2 step).
    for ramp, step in ((fb(3.0), fb(0.5)), (fb(21.9), fb(0.5)), (fb(22.0), fb(0.3)), (fb(22.3), fb(0.0)), (fb(22.3), fb(-1.0)),
                       (fb(0.0), fb(0.0)), (NAN, fb(1.0)), (fb(1.0), NAN), (INF, fb(1.0)), (fb(1e30), fb(1e30)), (fb(-5.0), fb(1.0)),
                       (fb(22.299999), fb(0.000001)), (fb(22.2), fb(0.1)), (fb(22.2), fb(0.100001))):
        for y in (fb(1.0), fb(-77.25), NAN):
            heal(0x6289C4, 101, 5, True, 0, fb(1.0), ramp=ramp, step=step, y=y)
    for ramp, step in ((fb(3.0), fb(0.5)), (fb(0.5), fb(0.5)), (fb(0.5), fb(0.25)), (fb(0.0), fb(0.0)), (fb(0.0), fb(-1.0)),
                       (fb(1e-30), fb(0.0)), (NAN, fb(1.0)), (fb(1.0), NAN), (INF, fb(1.0)), (fb(1e30), fb(1e30)), (fb(-5.0), fb(1.0)),
                       (fb(22.3), fb(0.1)), (0x80000000, 0)):
        for y in (fb(1.0), NAN):
            heal(0x6288B4, 170, 5, True, 0, fb(1.0), ramp=ramp, step=step, y=y)
    for slot, present, hp, local, build in ((5, True, 10, 5, 0), (5, True, 0, 5, 0), (5, True, -3, 5, 0), (5, True, 10, 4, 0),
                                            (5, True, 10, 4, 1), (5, False, 10, 5, 0), (0xFFFF, True, 10, 0xFFFF, 0), (5, True, 0x7FFF, 5, 0),
                                            (5, True, 0x8000, 5, 0), (0x10, True, 1, 0x10, 0), (5, True, 10, 0x10005, 0)):
        heal(0x6288B4, 170, slot, present, 0, fb(1.0), ramp=fb(0.25), step=fb(0.5), local=local, build=build, hp=hp)

    # 0x0062865C: the update step.
    def update(state, pause=0, count=0, players=(), table=None, rets=None, local=3, obj_extra=None, step=fb(0.5)):
        rets = dict(rets or {})
        rets.setdefault("pause", [pause])
        obj_cells = {0: VT, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0xAC: state, 0xCC: 0x500, 0xD0: fb(3.0), 0xE4: 0x5A5A5A5A,
                     0xF4: 0xBBBB0000 | 4}
        obj_cells.update(obj_extra or {})
        vectors.append(scenario(read, 0x62865C, 599, kaifuku_regions(obj_cells, players, count, local, step, table),
                                kaifuku_stubs(rets), ecx=OBJ, registers=dict(FPU), rets=rets))

    for pause in (1, 0, 2, 0xFFFFFFFF):
        for state in (0, 1, 2):
            update(state, pause=pause, count=1, players=[player_image(5, 10, 100, 20, 50)],
                   rets={"player": [PLAYER[0]], "dist": [fb(1.0)]})
    for state in (3, 4, 0xFFFFFFFF, 0x80000001):
        update(state, count=1, players=[player_image(5, 10, 100, 20, 50)])
    update(1, count=1, players=[player_image(5, 10, 100, 20, 50)], rets={"player": [PLAYER[0]], "dist": [fb(1.0)]},
           obj_extra={0xF4: 0xBBBB0005, 0xD0: fb(21.0)})
    update(2, count=1, players=[player_image(5, 10, 100, 20, 50)], rets={"player": [PLAYER[0]], "dist": [fb(1.0)]},
           obj_extra={0xF4: 0xBBBB0005, 0xD0: fb(1.0)}, local=5)

    # State 0: the scan.
    def scan(label, players, count=None, table=None, local=3, build=0, radius=(fb(4.0),), dist=(fb(35.0),), mask=(0,), sta=(0, 0),
             stb=(0,), effect=(0, 0), obj_extra=None):
        rets = {"build": [build], "radius": list(radius), "dist": list(dist), "mask": list(mask), "sta": list(sta), "stb": list(stb),
                "effect": list(effect), "player": [0]}
        update(0, count=len(players) if count is None else count, players=players, table=table, rets=rets, local=local,
               obj_extra=obj_extra)

    hurt, tired, fine = player_image(5, 10, 100, 50, 50), player_image(5, 100, 100, 10, 50), player_image(5, 100, 100, 50, 50)
    cases = (("hp", hurt, (0,), (0, 0), (0,)), ("tp", tired, (0,), (0, 0), (0,)), ("mask", fine, (4,), (0, 0), (0,)),
             ("none", fine, (0,), (0, 0), (0,)), ("a", fine, (0,), (1, 1), (1,)), ("b", fine, (0,), (1, 0), (0,)),
             ("b2", fine, (0,), (1, 1), (0,)), ("a2", fine, (0,), (0, 1), (0,)))
    for name, player, mask, sta, stb in cases:
        for build, local in ((1, 3), (0, 5), (0, 4)):
            scan(name, [player], build=build, local=local, mask=mask, sta=sta,
                 stb=stb)
    for sta in ((1, 1), (1, 0), (0, 1)):
        for effect in ((0, 0), (0x40310000, 0), (0, 0x40310010), (0x40310000, 0x40310010)):
            scan("effects", [tired], sta=sta, effect=effect, build=1)
    for dist in (fb(35.0), fb(36.0), fb(36.01), fb(0.0), NAN, INF, NINF, fb(-1.0), fb(1e30)):
        scan("dist", [hurt], dist=(dist,))
    for radius in (fb(4.0), fb(10.0), fb(12.0), fb(-3.0), NAN, INF, NINF, fb(0.0), fb(1e30), fb(-1e30)):
        scan("radius", [hurt], radius=(radius,), dist=(fb(35.0),))
    scan("slot", [player_image(0x1000, 10, 100, 50, 50)])
    scan("slot", [player_image(0xFFFF, 10, 100, 50, 50)])
    scan("slot", [player_image(0xFFF, 10, 100, 50, 50)], local=0xFFF)
    scan("slot", [player_image(0, 10, 100, 50, 50)], local=0)
    scan("none", [], count=0)
    scan("neg", [hurt], count=0xFFFFFFFF)
    scan("neg", [hurt], count=0x80000000)
    scan("zero", [hurt], count=1, table=[0])
    scan("second", [hurt, tired], count=2, table=[0, PLAYER[1]], radius=(fb(4.0), fb(4.0)), dist=(fb(35.0), fb(35.0)))
    scan("skip", [hurt, tired], count=2, radius=(fb(4.0), fb(4.0)), dist=(fb(40.0), fb(10.0)))
    scan("none", [fine, fine], count=2, radius=(fb(4.0), fb(4.0)), dist=(fb(1.0), fb(1.0)))
    scan("count", [hurt], count=3, table=[PLAYER[0], 0, PLAYER[0]], dist=(fb(40.0), fb(30.0)))
    scan("flags", [player_image(5, 10, 100, 50, 50, 0xFFFFFFFF)])
    scan("signed", [player_image(5, 0x8000, 0x7FFF, 50, 50)])
    scan("signed", [player_image(5, 0x7FFF, 0x8000, 50, 50)])
    scan("signed", [player_image(5, 100, 100, 0x8000, 0x7FFF)])
    scan("signed", [player_image(5, 100, 100, -1, 0)])

    vectors += release_vectors(read, 0x628A2C, 0xA8EDB4)
    vectors.append(scenario(read, 0x628C4C, 51, [(0xA8EDA0, fill(0x14, 0x5A))], []))
    vectors += loader_vectors(read, 0x628C80, 237, 0xA8EDB4, 0x9C5C94, area=[0, 0x16, 0x17, 0x1B, 0x1D, 0x1E, 0x20, 0x21, 0x22, 0x23, 0x24,
                                                                              0x30, 0x7FFFFFFF, 0xFFFFFFFF, 0xFFFFFFE9])
    write("006284B4_kaifuku_moto.json", vectors)


# 0x00628D70..0x00629050: the capsule object base.

def capsule_vectors(read):
    """The capsule base destructors, mode setup, setters, condition, constructor, contact, draw and update."""
    vectors = []
    base = [Stub(0x6131F4, regs=("ecx",))]
    vectors += destructor_vectors(read, 0x628D70, 33, True, base)
    vectors += destructor_vectors(read, 0x628D94, 77, False, base)

    for value in (0x100, 0xFF, 0x7FFFFFFF, 0, 1, 0xFFFFFFFF, 0x80000000, 0xFFFFFF00, 0x7F, 0x80):
        for selector, label in ((0xFFFFFFFF, 0), (0, 5), (0x7FFFFFFF, 0x80000000), (100, 0xFFFFFFFF)):
            vectors.append(scenario(read, 0x628DE4, 94, [(OBJ, img(0x100, {0x84: value, 0x88: selector, 0x8C: label}))], [], ecx=OBJ))
    for entry in (0x628E44, 0x628E5C):
        for value in (0, 1, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x1234, 0xFFFFFF00):
            vectors.append(scenario(read, entry, 24, [(OBJ, img(0x100))], [], ecx=OBJ, stack=[value]))

    for mode, near, flag, word in ((1, 0, 0, 0), (1, 1, 0, 0), (1, 5, 0, 0), (1, 0x80000000, 0, 0), (2, 0, 1, 0x1234), (2, 0, 0x101, 0x5678),
                                   (2, 0, 0x100, 0x9ABC), (2, 0, 2, 0), (2, 0, 0xFFFFFF01, 0xFFFF), (0, 0, 0, 0), (3, 1, 1, 0),
                                   (0xFFFFFFFF, 1, 1, 0), (0x80000001, 1, 1, 0)):
        for stored in (0, 1, 0x55):
            obj_cells = {0xC8: mode, 0xCC: stored, 0xD0: 0xABCD0000 | word}
            vectors.append(scenario(read, 0x628E74, 127, [(OBJ, img(0x100, obj_cells))],
                                    [Stub(0x6134C8, regs=("ecx",), args=1, pop=4, ret=near), Stub(0x816EEC, args=1, ret=flag)], ecx=OBJ,
                                    rets={"near": [near], "flag": [flag]}))

    for argument in (0x40280000, 0, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x628EF4, 91, [(OBJ, img(0x100))], [Stub(0x6132E4, regs=("ecx",), args=1, pop=4)], ecx=OBJ,
                                stack=[argument]))

    record = 0x40260000
    for value in (0, 1, 2, 3, 0x7FFF, 0x8000, 0xFFFF, 0x12345678, 0xFFFF8000):
        vectors.append(scenario(read, 0x628F50, 16, [(OBJ, img(0x100)), (record, dword(value) + bytes(4))], [], ecx=OBJ,
                                stack=[record, 0xAAAA5555]))

    def contact(argument, label, local, state, present):
        obj_cells = {0xAC: state, 0xD8: label, 0x94: 0x5A5A, 0xCC: 0x77}
        rets = {"player": [PLAYER[0] if present else 0]}
        vectors.append(scenario(read, 0x628F60, 97, [(OBJ, img(0x100, obj_cells)), (LOCAL, dword(local))],
                                [Stub(0x68D5A8, args=1, ret=rets["player"]), Stub(0x6854A8, regs=("ecx",), args=1, pop=4)], ecx=OBJ,
                                stack=[argument], rets=rets))

    for label in (1, 0, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        for argument, local in ((5, 5), (5, 6), (0x10005, 5), (0xABCD0005, 5), (5, 0x10005)):
            contact(argument, label, local, 1, True)
    for state in (0, 1, 2, 3, 0xFFFFFFFF):
        contact(7, 1, 7, state, True)
    contact(7, 1, 7, 1, False)

    def draw(view, mode, motion, frame=0x1234):
        obj_cells = {0: VT, 0x24: 0x66660001, 0x34: CHAIN[0], 0x60: 0x1234, 0xB0: frame, 0xBC: motion, 0xC0: fb(500.0), 0xC4: fb(50.0),
                     0xCC: mode, 0xE0: 0x55}
        regions = [(OBJ, img(0x100, obj_cells)), *vtable_regions()] + chain({}, count=1)
        stubs = [view_stub([view])] + matrix_stubs() + [Stub(0x83046C, args=3), Stub(0x82E1E8, args=1), Stub(0x82E6B0, args=1)]
        vectors.append(scenario(read, 0x628FC4, 137, regions, stubs, ecx=OBJ, rets={"view": [view]}))

    for view in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        draw(view, 1, 0x40700000)
    for mode, motion in ((1, 0), (1, 0x40700000), (0, 0), (0, 0x40700000), (2, 0x40700000), (0xFFFFFFFF, 0), (0x80000001, 0x40700000)):
        draw(1, mode, motion, 0x3F800000)

    vectors += capsule_update_vectors(read)
    write("00628D70_capsule_base.json", vectors)


def capsule_update_vectors(read):
    """The capsule update over its pause, every state, the script holders and the float step."""
    vectors = []
    thread_obj = 0x40270000
    holder_a, holder_b, parent = 0x40280000, 0x40290000, 0x402A0000

    def update(state, pause=0, cond=1, near=1, label=5, selector=0, slot=3, local=3, thread=0, lives=(1,), holder_sel=holder_a,
               holder_def=holder_b, alloc=thread_obj, player_flags=1, present=True, b0=fb(1.5), b4=fb(10.0)):
        obj_cells = {0: VT, 0xAC: state, 0xD4: selector, 0xD8: label, 0xDC: thread, 0x94: 0xABCD0000 | slot, 0xB0: b0, 0xB4: b4}
        rets = {"pause": [pause], "cond": [cond], "near": [near], "live": list(lives), "alloc": [alloc],
                "player": [PLAYER[0] if present else 0]}
        regions = [(OBJ, img(0x100, obj_cells)), *vtable_regions(), (LOCAL, dword(local)), (0xA95AA8, dword(holder_sel)),
                   (0xA95AA4, dword(holder_def)), (0xACA384, dword(parent)), (PLAYER[0] + 0x33C, dword(player_flags))]
        stubs = [Stub(0x4F7C84, ret=rets["pause"]), Stub(SLOT_COND, regs=("ecx",), ret=rets["cond"]), Stub(NULLSUB, regs=("ecx",)),
                 Stub(0x6134C8, regs=("ecx",), args=1, pop=4, ret=rets["near"]), Stub(0x6946A8, args=2), Stub(0x4D83F4),
                 Stub(0x4D7E4C), Stub(0x8173B4, regs=("ecx",), ret=rets["live"]), Stub(0x5CABA4, args=1, ret=rets["alloc"]),
                 Stub(0x6BC800, regs=("ecx",), args=2, pop=8), Stub(0x8172D4, regs=("ecx",), args=1, pop=4),
                 Stub(0x68D5A8, args=1, ret=rets["player"]), Stub(0x685514, regs=("ecx",))]
        vectors.append(scenario(read, 0x629050, 798, regions, stubs, ecx=OBJ, registers=dict(FPU), rets=rets))

    for pause in (1, 0, 2, 0xFFFFFFFF):
        update(0, pause=pause)
    for cond in (0, 1, 7):
        for near in (0, 1):
            for label in (0, 5, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 1):
                update(0, cond=cond, near=near, label=label)
    update(1)
    update(1, b0=fb(0.0), b4=fb(0.0))
    for slot, local in ((3, 4), (3, 3), (0x1003, 3), (0xFFFF, 0xFFFF)):
        for selector in (0, 99, 100, 500, 999, 1000, 0xFFFFFFFF, 0x7FFFFFFF):
            update(2, slot=slot, local=local, selector=selector)
    for lives in ((1,), (0,), (1, 1), (0, 1), (1, 0), (0, 0)):
        for holder_sel, holder_def in ((holder_a, holder_b), (0, holder_b), (holder_a, 0), (0, 0)):
            for selector in (100, 50):
                update(2, selector=selector, lives=lives, holder_sel=holder_sel, holder_def=holder_def)
    update(2, selector=500, alloc=0)
    update(2, selector=5, alloc=0)
    update(2, selector=500, label=0x1234, thread=0x40270010)
    for thread, lives in ((0, (1,)), (thread_obj, (1,)), (thread_obj, (0,)), (thread_obj, (5,))):
        for slot, local in ((3, 3), (3, 4)):
            for flags in (0, 1, 0xFFFFFFFE, 0x12345):
                update(3, thread=thread, lives=lives + (1,), slot=slot, local=local, player_flags=flags)
    update(3, thread=thread_obj, lives=(0,), present=False)
    for state in (4, 5, 0xFFFFFFFF, 0x80000000):
        update(state)
    for b0, b4 in ((fb(1.5), fb(10.0)), (fb(1.5), fb(2.5)), (fb(1.5), fb(2.4)), (fb(1.5), fb(2.6)), (fb(1.5), fb(-1.0)), (fb(0.0), fb(0.0)),
                   (fb(-1.0), fb(0.0)), (fb(1e30), fb(1e30)), (NAN, fb(1.0)), (fb(1.0), NAN), (INF, fb(1.0)), (fb(1.0), INF),
                   (NINF, fb(1.0)), (fb(1e-30), fb(1e-30)), (fb(100.5), fb(50.0)), (fb(-5.0), fb(-4.0)), (fb(3.0), fb(3.9999999))):
        update(1, b0=b0, b4=b4)
    return vectors


# 0x00629370..0x006296A4: the jungle tree.

def jungle_vectors(read):
    """The jungle tree destructors, release, draw, variant setup, constructor, loader and static initializer."""
    vectors = []
    dtor = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x7B4AEC, regs=("ecx",))]
    vectors.append(scenario(read, 0x629370, 31, [(0xA8EDC4, fill(0x10, 0x5A))], []))
    vectors += destructor_vectors(read, 0x629390, 33, True, dtor)
    vectors += destructor_vectors(read, 0x6293B4, 102, False, dtor)
    vectors += release_vectors(read, 0x62941C, 0xA8EDD4)

    for view in (1, 0, 2, 0xFFFFFFFF, 0x80000000):
        obj_cells = {0: VT, 0x24: 0x66660001, 0x38: fb(1.0), 0x5C: 0x1111, 0x60: 0x2222, 0x64: 0x3333, 0xAC: 0x40800000}
        stubs = [view_stub([view]), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
                 Stub(0x83A314, regs=("ecx", "edx"), args=2, pop=8), Stub(0x831758, regs=("ecx",)), Stub(0x82DA80)]
        vectors.append(scenario(read, 0x62943C, 82, [(OBJ, img(0x100, obj_cells)), *vtable_regions()], stubs, ecx=OBJ,
                                rets={"view": [view]}))

    table = read(0x9320E4, 12)
    models = [0x40810000, 0x40820000, 0x40830000, 0x40840000]
    for value in (0, 1, 2, 3, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE):
        for archive in (ARCH, 0):
            regions = [(OBJ, img(0x100, {0x84: value})), (0xA8EDD4, dword(archive)), (0x9320E4, table)]
            stubs = [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=[0x40850000])]
            vectors.append(scenario(read, 0x629490, 81, regions, stubs, ecx=OBJ, rets={"model": models, "textures": [0x40850000]}))
    for index in (0, 1, 2, 3, 0xFFFFFFFF, 0x12345678):
        for archive in (ARCH, 0):
            vectors.append(scenario(read, 0x6294E8, 20, [(0xA8EDD4, dword(archive))],
                                    [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models)], registers={"eax": index},
                                    rets={"model": models}, index=index))

    for value in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        for archive in (ARCH, 0):
            regions = [(OBJ, img(0x100, {0x84: 0x5A5A5A5A})), (0xA8EDD4, dword(archive)), (0x9320E4, table), (0x9C5DA4, dword(0xA8EDD8))]
            stubs = constructor_stubs(Stub(0x7B4B48, regs=("ecx",), args=1, pop=4), transform=False)
            stubs[1] = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4, stores=[(OBJ + 0x84, value)])
            stubs += [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=[0x40850000])]
            vectors.append(scenario(read, 0x629578, 167, regions, stubs, ecx=OBJ, stack=[0x40290000 + value % 0x100, 0x402A0000],
                                    rets={"model": models, "textures": [0x40850000]}, setdata=value))

    vectors += loader_vectors(read, 0x629620, 131, 0xA8EDD4, 0x9C5D94)
    write("00629370_jungle_tree.json", vectors)


def generate(read):
    """Write the moto object fixtures."""
    hanger_vectors(read)
    kaifuku_vectors(read)
    capsule_vectors(read)
    jungle_vectors(read)
