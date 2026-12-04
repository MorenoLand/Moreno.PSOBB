"""Batch 200, tag ab: 0x006372D4..0x006384B8, the pipe signboards (dokanban01-03), the tank lights and the collision zone."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
ARCH = 0x40400000
TABLE = 0x40410000
TEXTURES = 0x40420000
NODES = 0x40500000
PARENT = 0xACA350
PARENT_VALUE = 0x77665544

IMAGE = {}


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("b", int), ("f", float) or bytes."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def vtable(address):
    """The vtable region."""
    return address, bytes(IMAGE["read"](address, 0x40))


def image_dword(address):
    """A region holding the image's dword at address."""
    return address, bytes(IMAGE["read"](address, 4))


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def cells(**values):
    """The extra values the test hosts replay."""
    return {name: [bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in items] for name, items in values.items()}


def with_returns(stubs, returns):
    """Copy the stubs, giving the ones named in returns (ident -> list) their return values."""
    result = []
    for stub in stubs:
        if stub.ident in returns:
            stub = Stub(stub.ident, args=stub.args, regs=stub.regs, ret=returns[stub.ident], pop=stub.pop, deref=stub.deref,
                        fills=stub.fills, st0=stub.st0)
        result.append(stub)
    return result


def node_image(index, child=0, sibling=0):
    """One model node: model, translation, child and sibling."""
    return build(0x40, [(4, 0x7000 + index), f(8, 1.0 + index), f(0xC, 2.0 + index), f(0x10, 3.0 + index), (0x2C, child), (0x30, sibling)],
                 0x30 + index)


def node(index):
    """The address of node number index."""
    return NODES + 0x100 * index


# The node tree the signboard and lamp draws walk: (index, child, sibling).
TREE = {
    0: (1, 0), 1: (2, 4), 2: (3, 0), 3: (0, 0), 4: (5, 8), 5: (6, 0), 6: (0, 0), 7: (0, 0), 8: (9, 11), 9: (10, 0), 10: (7, 0),
    11: (12, 0), 12: (13, 0), 13: (0, 0),
}


def tree_regions():
    """The node regions of the signboard tree: root 0, its child 1, then the branch heads 4, 8 and 11."""
    return [(node(i), node_image(i, node(c) if c else 0, node(s) if s else 0)) for i, (c, s) in TREE.items()]


def archive_regions():
    """The archive, its model table and the textures."""
    return [(ARCH, build(0x440, [(0x42C, TABLE)], 0x21)), (TABLE, build(0x20, [(8, node(0)), (0xC, TEXTURES)], 0x22)),
            (TEXTURES, build(0x10, [], 0x23))]


# ------------------------------------------------------------------------------------------------ the pipe signboards

DOK = {
    2: {"vtable": 0xB2C9F0, "archive": 0xA8F120, "type": 0x9C64FC, "release": 0x0063758C},
    3: {"vtable": 0xB2CAC0, "archive": 0xA8F12C, "type": 0x9C6518, "release": 0x006377CC},
}


def dok_object(number, fields=(), vtable_value=None):
    """A signboard object image."""
    base = [(0, vtable_value if vtable_value is not None else DOK[number]["vtable"]), (4, 0x11223344), (0x24, 0x40510000), (0x30, 0x12),
            (0x34, node(0)), f(0x38, 1.5), f(0x3C, 3.5), f(0x40, -3.0), (0x60, 0x2000), (0xC0, 0x43FA0000), (0xC4, 0x43960000)]
    return OBJ, build(0xC8, base + list(fields))


def dok_globals(number, archive=ARCH):
    """The globals of the signboard functions."""
    info = DOK[number]
    return [(info["archive"], dword(archive)), (PARENT, dword(PARENT_VALUE)), image_dword(info["type"])]


def dok_stubs():
    """Every callee of the signboard functions."""
    return [
        Stub(0x006131F4, regs=("ecx",)), Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1),
        Stub(0x005CABA4, args=1), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[1]), Stub(0x0082D7B0), Stub(0x0082DA80),
        Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x00830B74, regs=("ecx",), args=3, pop=12),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1), Stub(0x0082DBAC),
        Stub(0x0082DAB0), Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x008581C5, args=1),
        Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
    ]


def dok_run(read, entry, size, number=2, obj=None, ecx=OBJ, stack=(), globals_=None, extra_regions=(), check=1, allocation=ARCH, alloc=OBJ):
    """One signboard vector."""
    regions = [obj or dok_object(number), vtable(DOK[number]["vtable"])] + (globals_ or dok_globals(number)) + tree_regions() + \
        archive_regions() + list(extra_regions)
    returns = {0x007BA468: [check], 0x008581C5: [allocation], 0x005CABA4: [alloc]}
    extra = cells(check=[check], allocation=[allocation], alloc=[alloc])
    return scenario(read, entry, size, regions, with_returns(dok_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def dok_vectors(read):
    """Every function of the signboards."""
    vectors = []
    for number, draw, draw_size in ((2, 0x006372D4, 447), (3, 0x00637914, 583)):
        for check in (0, 1, 7, 0xFFFFFFFF):
            vectors.append(dok_run(read, draw, draw_size, number, obj=dok_object(number, [(0x60, 0x7FFF0000 + check % 0x1000),
                                                                                        (0x24, 0x40510000 + check % 0x100)]), check=check))
    for number, entry in ((1, 0x00637494), (2, 0x006376D4), (3, 0x00637B5C)):
        for allocation in (ARCH, 0):
            vectors.append(dok_run(read, entry, 131, 2 if number == 1 else number, allocation=allocation,
                                   globals_=[(0xA8F114 if number == 1 else DOK[number]["archive"], dword(0x11112222)), (PARENT, dword(PARENT_VALUE))]))
    for number, dd, d, release in ((2, 0x00637518, 0x0063753C, 0x0063758C), (3, 0x00637758, 0x0063777C, 0x006377CC)):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(dok_run(read, dd, 33, number, stack=[flags]))
        vectors.append(dok_run(read, d, 77, number, obj=dok_object(number, vtable_value=0xDEADBEEF)))
        for archive in (0, ARCH, 0xFFFFFFFF):
            vectors.append(dok_run(read, release, 30, number, globals_=dok_globals(number, archive=archive)))
    for number, factory, ctor in ((2, 0x006375AC, 0x00637628), (3, 0x006377EC, 0x00637868)):
        for spawn in (0x40800000, 0, 0xFFFFFFFF):
            vectors.append(dok_run(read, factory, 123, number, stack=[spawn], alloc=OBJ))
        vectors.append(dok_run(read, factory, 123, number, stack=[0x40800000], alloc=0))
        for argument, spawn in ((0x40A00000, 0x40800000), (0, 0xFFFFFFFF), (0xFFFFFFFF, 0)):
            vectors.append(dok_run(read, ctor, 169, number, obj=dok_object(number, vtable_value=0xDEADBEEF, fields=[(0xC0, 0), (0xC4, 0), (0x34, 0), (0x24, 0)]),
                                   stack=[argument, spawn]))
    return vectors


# ------------------------------------------------------------------------------------------------ the tank lights

TNK_VTABLE = 0xB2CB70
TNK_ARCHIVE = 0xA8F140
TNK_TYPE = 0x9C6738
LAMP_ROOT = 20
LAMP_FIRST = 21


def tnk_object(fields=(), vtable_value=TNK_VTABLE):
    """A tank light object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x24, 0x40510000), (0x30, 0x12), (0x34, node(LAMP_ROOT)), f(0x38, 1.5), f(0x3C, 3.5),
            f(0x40, -3.0), (0x60, 0x2000), f(0x68, 0.5), f(0x6C, 0.0), f(0x90, 0.1), f(0x94, 0.2), f(0x98, 0.3), f(0x9C, 0.4),
            b(0xA0, 1), b(0xA1, 0), b(0xA2, 1), b(0xA3, 0), f(0xA4, 0.1), (0xA8, 0x43FA0000), (0xAC, 0x42200000)]
    return OBJ, build(0xB0, base + list(fields))


def tnk_regions():
    """The model tree: a root whose child is the first of four chained lamp nodes."""
    nodes = [(node(LAMP_ROOT), node_image(LAMP_ROOT, node(LAMP_FIRST), 0))]
    for k in range(4):
        sibling = node(LAMP_FIRST + k + 1) if k < 3 else 0
        nodes.append((node(LAMP_FIRST + k), node_image(LAMP_FIRST + k, 0, sibling)))
    table = (TABLE, build(0x20, [(8, node(LAMP_ROOT)), (0xC, TEXTURES)], 0x22))
    return nodes + [(ARCH, build(0x440, [(0x42C, TABLE)], 0x21)), table, (TEXTURES, build(0x10, [], 0x23))]


def tnk_globals(archive=ARCH):
    """The globals of the tank light functions."""
    return [(TNK_ARCHIVE, dword(archive)), (PARENT, dword(PARENT_VALUE)), image_dword(TNK_TYPE)]


def tnk_stubs():
    """Every callee of the tank light functions."""
    return [
        Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1),
        Stub(0x005CABA4, args=1), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[1]), Stub(0x008587A5), Stub(0x0082D7B0), Stub(0x0082DA80),
        Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)),
        Stub(0x008321D8, args=1), Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x008581C5, args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
    ]


def tnk_run(read, entry, size, obj=None, ecx=OBJ, stack=(), globals_=None, check=1, allocation=ARCH, alloc=OBJ, rands=(0,)):
    """One tank light vector."""
    regions = [obj or tnk_object(), vtable(TNK_VTABLE)] + (globals_ or tnk_globals()) + tnk_regions()
    returns = {0x007BA468: [check], 0x008581C5: [allocation], 0x005CABA4: [alloc], 0x008587A5: list(rands)}
    extra = cells(check=[check], allocation=[allocation], alloc=[alloc], rands=list(rands))
    return scenario(read, entry, size, regions, with_returns(tnk_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def tnk_vectors(read):
    """Every function of the tank lights."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(tnk_run(read, 0x00637BE0, 33, stack=[flags]))
    vectors.append(tnk_run(read, 0x00637C04, 77, obj=tnk_object(vtable_value=0xDEADBEEF)))
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(tnk_run(read, 0x00637E8C, 30, globals_=tnk_globals(archive=archive)))
    for allocation in (ARCH, 0):
        vectors.append(tnk_run(read, 0x00637FEC, 131, allocation=allocation, globals_=[(TNK_ARCHIVE, dword(0x11112222))]))
    # The draw.
    for check in (0, 1, 7, 0xFFFFFFFF):
        for lamps in ((1, 0, 1, 0), (1, 1, 1, 1), (0, 0, 0, 0), (0, 1, 2, 1), (2, 0, 0, 1)):
            if check != 1 and lamps not in ((1, 0, 1, 0), (0, 0, 0, 0)):
                continue
            obj = tnk_object([b(0xA0, lamps[0]), b(0xA1, lamps[1]), b(0xA2, lamps[2]), b(0xA3, lamps[3]), (0x60, 0x1234 + check % 0x100)])
            vectors.append(tnk_run(read, 0x00637C54, 147, obj=obj, check=check))
    # The factory and constructor.
    for number, step in enumerate((0.5, 0.0, -0.98, 1.5, float("nan"), 1e30, -1e30, 0.019999981)):
        obj = tnk_object([f(0x68, step), (0x30, 0x12345678), b(0xA0, 9), b(0xA1, 9), b(0xA2, 9), b(0xA3, 9), f(0x90, 7.0), f(0x94, 7.0),
                          f(0x98, 7.0), f(0x9C, 7.0)], vtable_value=0xDEADBEEF)
        vectors.append(tnk_run(read, 0x00637EAC, 317, obj=obj, stack=[0x40800000 + number]))
    vectors.append(tnk_run(read, 0x00637EAC, 317, stack=[0x40800000], alloc=0))
    # The update: the single timer when the shared timer is not positive, the four lamp timers otherwise.
    combos = (((0,), 0.1, 0.2), ((32767,), 0.1, 0.2), ((16384,), 0.25, 0.25), ((8192,), 0.0, 0.25), ((0,), -0.1, 0.05), ((3,), 0.1, float("nan")))
    for master in (0, 1, 2):
        for rands, step, t94 in combos:
            obj = tnk_object([f(0x6C, 0.0), b(0xA1, master), b(0xA0, 1), b(0xA2, 1), b(0xA3, 1), f(0xA4, step), f(0x94, t94)])
            vectors.append(tnk_run(read, 0x00637CE8, 417, obj=obj, rands=rands))
    for timer in (-1.0, -1e-30, float("-inf")):
        for master in (0, 1):
            for rands, step, t94 in combos[:2]:
                obj = tnk_object([f(0x6C, timer), b(0xA1, master), f(0xA4, step), f(0x94, t94)])
                vectors.append(tnk_run(read, 0x00637CE8, 417, obj=obj, rands=rands))
    for timer in (1.0, 1e-30, float("inf"), float("nan")):
        vectors.append(tnk_run(read, 0x00637CE8, 417, obj=tnk_object([f(0x6C, timer)]), rands=(0, 32767, 16384, 5)))
    for lamps in ((0, 0, 0, 0), (1, 1, 1, 1), (1, 0, 2, 1), (0, 1, 0, 3)):
        for rands in ((0, 0, 0, 0), (32767, 32767, 32767, 32767), (0, 32767, 16384, 5), (100, 30000, 2, 32000)):
            for step, timers in ((0.1, (0.1, 0.2, 0.3, 0.4)), (0.0, (0.0, 0.5, 0.0, 0.9)), (-0.5, (0.25, 0.25, 0.25, 0.25)),
                                 (0.1, (float("nan"), 0.2, float("nan"), 1e30))):
                if lamps != (1, 0, 2, 1) and step != 0.1:
                    continue
                obj = tnk_object([f(0x6C, 5.0), b(0xA0, lamps[0]), b(0xA1, lamps[1]), b(0xA2, lamps[2]), b(0xA3, lamps[3]), f(0xA4, step),
                                  f(0x90, timers[0]), f(0x94, timers[1]), f(0x98, timers[2]), f(0x9C, timers[3])])
                vectors.append(tnk_run(read, 0x00637CE8, 417, obj=obj, rands=rands))
    return vectors


# ------------------------------------------------------------------------------------------------ the collision zone

CZ_VTABLE = 0xB2CC20
CZ_TYPE = 0x9C673C
CZ_TABLE = 0xAAD720
CZ_COUNTS = 0xAAE164
CZ_GROUP = 0xAAFCA0
COLLIDERS = 0x40700000
ENTITY = 0x40600000
HEX_FILL = bytes((0x40 + k) & 0xFF for k in range(0x60))
SPHERE_FILL = bytes((0xA0 + k) & 0xFF for k in range(0x10))


def cz_object(fields=(), vtable_value=CZ_VTABLE):
    """A collision zone object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x30, 0x12), f(0x38, 1.5), f(0x3C, 3.5), f(0x40, -3.0), (0x60, 0x2000), (0x84, 0x81),
            (0x88, 0x18), (0x8C, 0), (0x33C, COLLIDERS), f(0x68, 7.0), f(0x6C, 9.0), f(0x70, 11.0)]
    return OBJ, build(0x340, base + list(fields))


def entity_image(index, flags=0, ident=0x100, group=7, fields=()):
    """A field entity image."""
    base = [(0x30, flags), (0x1C, ("h", ident)), (0x3F0, group), f(0x38, 10.0 + index), f(0x3C, 20.0 + index), f(0x40, 30.0 + index)]
    return ENTITY + 0x1000 * index, build(0x400, base + list(fields), 0x60 + index)


def cz_stubs():
    """Every callee of the collision zone functions."""
    return [
        Stub(0x00770660, regs=("ecx",)), Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)),
        Stub(0x00857E98, args=1), Stub(0x0077A1F4, regs=("ecx",)), Stub(0x008581C5, args=1), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8),
        Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)), Stub(0x00638530, regs=("ecx",)), Stub(0x006384D8, regs=("ecx",)),
        Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1), Stub(0x005CABA4, args=1),
        Stub(0x007B97D0, args=6, fills=[(5, HEX_FILL)]), Stub(0x007B97A0, args=5, fills=[(4, SPHERE_FILL)]),
        Stub(0x0083D2FC, args=2, deref=[(0, 0x60), (1, 0x10)]), Stub(0x0083DBD4, args=2, deref=[(0, 0x10), (1, 0x10)]),
    ]


def cz_globals(entities=(), count_a=0, count_b=0, group=7):
    """The entity table, its counts and the zone's entity group."""
    table = bytearray(0x80)
    for slot, address in enumerate(entities):
        struct.pack_into("<I", table, 4 * slot, address)
    return [(CZ_TABLE, bytes(table)), (CZ_COUNTS, struct.pack("<II", count_a, count_b)), (CZ_GROUP, dword(group)), (PARENT, dword(PARENT_VALUE)),
            image_dword(CZ_TYPE)]


def cz_run(read, entry, size, obj=None, ecx=OBJ, stack=(), globals_=None, extra_regions=(), allocation=COLLIDERS, alloc=OBJ, hexes=(1,),
           spheres=(1,)):
    """One collision zone vector."""
    regions = [obj or cz_object(), vtable(CZ_VTABLE), (COLLIDERS, build(0x40, [], 0x77))] + (globals_ or cz_globals()) + list(extra_regions)
    returns = {0x008581C5: [allocation], 0x005CABA4: [alloc], 0x0083D2FC: list(hexes), 0x0083DBD4: list(spheres)}
    extra = cells(allocation=[allocation], alloc=[alloc], hexes=list(hexes), spheres=list(spheres))
    return scenario(read, entry, size, regions, with_returns(cz_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def cz_vectors(read):
    """The constructor, destructor and factory of the collision zone."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(cz_run(read, 0x00638070, 33, stack=[flags]))
    vectors.append(cz_run(read, 0x00638094, 117, obj=cz_object([(0x33C, 0x40700010)], vtable_value=0xDEADBEEF)))
    for spawn in (0x40800000, 0, 0xFFFFFFFF):
        vectors.append(cz_run(read, 0x0063810C, 124, stack=[spawn], alloc=OBJ))
    vectors.append(cz_run(read, 0x0063810C, 124, stack=[0x40800000], alloc=0))
    for argument, spawn, shape in ((0x40A00000, 0x40800000, 0), (0, 0xFFFFFFFF, 1), (0xFFFFFFFF, 0, 0x80000000), (0x1234, 0x5678, 0xFFFFFFFF),
                                   (1, 2, 5)):
        obj = cz_object([(0x8C, shape), (0x2A4, 1), (0x2A8, 2), (0x2AC, 3), (0x298, 4), (0x29C, 5), (0x2A0, 6), (0x44, 7), (0x48, 8), (0x4C, 9)],
                        vtable_value=0xDEADBEEF)
        vectors.append(cz_run(read, 0x00638188, 339, obj=obj, stack=[argument, spawn]))
    return vectors


def cz_update_vectors(read):
    """The collision zone update."""
    vectors = []

    def run(entities, count_a, count_b, shape=0, masks=(0x81, 0x18), group=7, hexes=(1,), spheres=(1,), instance=()):
        regions = [entity_image(i, **e) for i, e in enumerate(entities)]
        table = [ENTITY + 0x1000 * i if e is not None else 0 for i, e in enumerate(entities)]
        obj = cz_object([(0x8C, shape), (0x84, masks[0]), (0x88, masks[1])] + list(instance))
        vectors.append(cz_run(read, 0x006382DC, 473, obj=obj, globals_=cz_globals(table, count_a, count_b, group), extra_regions=regions,
                              hexes=hexes, spheres=spheres))

    plain = {}
    # The skips: an empty table, a null slot, the zone itself, flag 0x800, ids 0xFFFF and 0x1000, another group.
    run([], 0, 0)
    run([plain], 0, 0)
    run([plain], 1, 0)
    run([plain], 0, 1)
    run([plain, plain, plain], 2, 0)
    run([plain, plain, plain], 1, 2)
    run([dict(flags=0x800), dict(flags=0xFFFFF7FF, ident=0xFFFF), dict(ident=0x1000), dict(ident=0xFFF), dict(group=8), dict(ident=0)], 3, 3)
    run([dict(flags=0x800, ident=0x10), dict(flags=0x12345678, ident=0xFFF)], 2, 0, hexes=(1,))
    run([dict(ident=0xFFFF), dict(ident=0x1001), dict(ident=0x8000), dict(ident=0x0FFF, group=0)], 4, 0, group=0)
    # The zone itself in the table.
    regions = [entity_image(0)]
    for shape in (0, 3):
        vectors.append(cz_run(read, 0x006382DC, 473, obj=cz_object([(0x8C, shape)]), globals_=cz_globals([OBJ, ENTITY, 0], 3, 0), extra_regions=regions))
    # The box test: miss, hit and the flag masks.
    for hexes in ((0,), (1,), (5,), (0xFFFFFFFF,)):
        run([dict(flags=0)], 1, 0, shape=0, hexes=hexes)
    for flags in (0, 0x81, 0x18, 0xFF, 0x100, 0xFFFFFFFF, 0x7E, 0x55, 0xAA):
        for masks in ((0x81, 0x18), (0, 0), (0xFF, 0), (0, 0xFF), (0x1FF, 0x1FF), (0x0F, 0x0F), (0x80, 0x01), (0xFFFFFFFF, 0xFFFFFFFF), (0x3C, 0xC3)):
            if flags not in (0, 0x81, 0xFF, 0x55) and masks not in ((0x81, 0x18), (0x0F, 0x0F)):
                continue
            run([dict(flags=flags)], 1, 0, shape=0, masks=masks, hexes=(1,))
    # The sphere test.
    for spheres in ((0,), (1,), (9,), (0xFFFFFFFF,)):
        run([dict(flags=0)], 1, 0, shape=1, spheres=spheres)
    for flags in (0, 0x81, 0x18, 0xFF, 0xFFFFFFFF):
        for masks in ((0x81, 0x18), (0xFF, 0xFF), (0x0F, 0xF0)):
            run([dict(flags=flags)], 1, 0, shape=2, masks=masks, spheres=(1,))
    # Several entities with alternating results.
    run([dict(flags=0x01), dict(flags=0x80), dict(flags=0x18), dict(flags=0)], 4, 0, shape=0, hexes=(1, 0, 1, 0))
    run([dict(flags=0x01), dict(flags=0x80), dict(flags=0x18), dict(flags=0)], 2, 2, shape=7, spheres=(0, 1, 0, 1), masks=(0x0F, 0x55))
    run([dict(flags=0x01), dict(ident=0xFFFF), dict(flags=0x18), dict(flags=0x800), dict(flags=0x7F)], 5, 0, shape=0, hexes=(1, 1, 0))
    run([dict(flags=0x01)], 1, 0, shape=0, masks=(0x81, 0x18), instance=[f(0x38, -1e30), f(0x3C, float("nan")), (0x60, 0xFFFFFFFF)])
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("006372D4_fs_dokanban.json", dok_vectors(read))
    write("00637BE0_fe_tank_hikari.json", tnk_vectors(read))
    write("00638070_fe_collision_zone.json", cz_vectors(read))
    write("006382DC_fe_collision_zone_update.json", cz_update_vectors(read))
