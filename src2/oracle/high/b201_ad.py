"""Batch 201, tag ad: 0x00639440..0x0063A270, the symbol chat field objects (switch, collision zone and model objects)."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
IMAGE = {}

NAN = float("nan")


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


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def vtable(address, size=0x40):
    """The vtable region."""
    return address, bytes(IMAGE["read"](address, size))


def cells(*pairs):
    """The extra values the test hosts replay."""
    return {name: ([bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values] if isinstance(values, (list, tuple)) else values)
            for name, values in pairs}


def with_returns(stubs, returns):
    """Copy the stubs, giving the ones named in returns (ident -> list) their return values."""
    result = []
    for stub in stubs:
        if stub.ident in returns:
            stub = Stub(stub.ident, args=stub.args, regs=stub.regs, ret=returns[stub.ident], pop=stub.pop, deref=stub.deref,
                        fills=stub.fills, st0=stub.st0)
        result.append(stub)
    return result


def globals_image(*pairs):
    """Dword globals as regions."""
    return [(address, dword(value)) for address, value in pairs]


def constants():
    """The image constants the ports read from native memory."""
    return [(0x00933CE0, bytes(IMAGE["read"](0x00933CE0, 4))), (0x00933CD8, bytes(IMAGE["read"](0x00933CD8, 4))),
            (0x00933CD0, bytes(IMAGE["read"](0x00933CD0, 4)))]


# ------------------------------------------------------------------------------------------------ the symbol chat switch

SW_VTABLE = 0xB2D038
SW_AREA = 0xAAFCA0
SW_PARENT = 0xACA350
SW_TYPE = 0x9C676C
PARENT_TASK = 0x40300000
NODE1 = 0x40310000
NODE2 = 0x40311000
NODE3 = 0x40312000
RECORD = 0x40320000


def sw_object(fields=(), vtable_value=SW_VTABLE):
    """A symbol chat switch object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x24, 0x40510000), f(0x38, 1.5), f(0x3C, 3.5), f(0x40, -3.0), (0x5C, 1), (0x60, 1),
            (0x64, 4), (0x84, 0x00020005), (0x88, 0x00010000), (0x8C, 0x00030000), (0x90, 0), (0x94, 7), (0x98, 0), (0x9C, 1), (0xA0, 9),
            (0xA4, 3), h(0xA8, 5), h(0xAA, 1), h(0xAC, 2), h(0xAE, 3), b(0xB0, 0), (0xB4, 0x1234)]
    return OBJ, build(0xB8, base + list(fields))


def sw_globals(area=3, parent=PARENT_TASK, type_name=0x40000044):
    """The globals of the switch functions."""
    return globals_image((SW_AREA, area), (SW_PARENT, parent), (SW_TYPE, type_name))


def sw_stubs():
    """Every callee of the switch functions."""
    return [
        Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x00816EEC, args=1),
        Stub(0x00816DF0, args=2), Stub(0x00816E78, args=2), Stub(0x00816F04, args=2),
        Stub(0x008003E0, regs=("ecx",), deref=[(("ecx", None, 0), 2), (("ecx", None, 4), 5)]),
        Stub(0x00814298, args=4), Stub(0x008144B0, args=5), Stub(0x004F7C84), Stub(0x0061CDB0, args=3, deref=[(2, 16)]),
    ]


def sw_run(read, entry, size, obj=None, ecx=OBJ, stack=(), globals_=None, extra_regions=(), flags=(0,), area_flags=(0,), paused=(0,)):
    """One switch vector."""
    regions = [obj or sw_object(), vtable(SW_VTABLE)] + (globals_ or sw_globals()) + list(extra_regions)
    returns = {0x00816EEC: list(flags), 0x00816F04: list(area_flags), 0x004F7C84: list(paused)}
    extra = cells(("flags", list(flags)), ("area_flags", list(area_flags)), ("paused", list(paused)))
    return scenario(read, entry, size, regions, with_returns(sw_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def sw_construct_vectors(read):
    """The switch constructor."""
    vectors = []

    def run(fields=(), flags=(0,), area=3, vtable_value=0xDEADBEEF):
        vectors.append(sw_run(read, 0x00639440, 418, obj=sw_object(fields, vtable_value), stack=[0x40800001, 0x40900002], flags=flags,
                              globals_=sw_globals(area=area)))

    run()
    for mode in (0, 1, 2, 3, 0x80000000, 0xFFFFFFFF):
        run([(0x5C, mode)])
    for repeat in (0, 1, 2, 3, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
        run([(0x60, repeat)])
    for seconds in (0xFFFFFFFB, 0, 1, 2, 3, 5, 29, 30, 100, 0x7FFFFFFF, 0x55555555, 0x55555556, 0x2AAAAAAB, 0x80000000, 0xFFFFFFFF):
        run([(0x64, seconds)])
    for word in (0, 5, 0xFF, 0x100, 0x101, 0xFFFF):
        for flags in (0, 1, 2, 0x101, 0xFFFFFF01):
            if word >= 0x100 and flags:
                continue
            run([(0x84, 0x00020000 | word)], flags=(flags,))
    for high in (0, 0xFF, 0x100, 0xFFFF, 0x8000):
        for offset in (0x84, 0x88, 0x8C):
            run([(offset, (high << 16) | 0x1234)])
    for area in (0, 0xFFFFFFFF, 0x12345678):
        run(area=area)
    return vectors


def sw_apply_vectors(read):
    """The flag record handler."""
    vectors = []
    def parent(first):
        return [(PARENT_TASK, build(0x40, [(0x18, first)], 0x66))]

    def node(address, nxt, type_name=0x40000044, state=0, flag=7, area=3):
        return [(address, build(0xC0, [(4, type_name), (0x10, nxt), (0x90, state), h(0xA8, flag), (0xB4, area)], 0x77))]

    def run(area, flag, mode, area_global=3, area_flags=(1,), nodes=(), first=0):
        record = [(RECORD, build(0x10, [h(4, area), h(6, flag), b(8, mode)], 0x55))]
        vectors.append(sw_run(read, 0x006395E4, 203, ecx=0, stack=[RECORD], globals_=sw_globals(area=area_global), area_flags=area_flags,
                              extra_regions=record + parent(first) + [region for n in nodes for region in n]))

    for mode in (1, 0, 2, 0xFF):
        for area in (3, 0, 17, 0x7FFF, 0xFFFF, 0xFFFE):
            run(area, 7, mode, area_global=3)
    run(3, 0xFFFF, 1)
    run(3, 7, 0, area_global=3, area_flags=(0,))
    run(3, 7, 0, area_global=3, area_flags=(2,))
    run(3, 7, 0, area_global=3, area_flags=(0x101,))
    run(3, 7, 0, area_global=3, area_flags=(1,), first=0)
    # The list walk: no matches, each way of not matching, then a match.
    n1, n2, n3 = NODE1, NODE2, NODE3
    run(3, 7, 0, nodes=[node(n1, 0)], first=n1)
    run(3, 7, 0, nodes=[node(n1, 0, type_name=0x40000045)], first=n1)
    run(3, 7, 0, nodes=[node(n1, 0, flag=8)], first=n1)
    run(3, 7, 0, nodes=[node(n1, 0, area=4)], first=n1)
    run(3, 7, 0, nodes=[node(n1, 0, state=1)], first=n1)
    run(3, 7, 0, nodes=[node(n1, n2, state=1), node(n2, n3, flag=9), node(n3, 0)], first=n1)
    run(3, 7, 0, nodes=[node(n1, n2, state=1), node(n2, n3, flag=9), node(n3, 0, state=0, flag=7, area=3)], first=n1)
    run(3, 7, 0, nodes=[node(n1, n2, type_name=1), node(n2, 0, area=0xFFFFFFFF)], first=n1)
    run(0xFFFF, 7, 0, area_global=0xFFFFFFFF, nodes=[node(n1, 0, area=0xFFFFFFFF)], first=n1)
    run(0xFFFF, 7, 0, area_global=0xFFFF, nodes=[node(n1, 0, area=0xFFFF)], first=n1)
    return vectors


def sw_update_vectors(read):
    """The switch update."""
    vectors = []

    def run(fields=(), **kw):
        vectors.append(sw_run(read, 0x006396B0, 486, obj=sw_object(fields), **kw))

    # Waiting: the flag follows the state byte.
    for current in (0, 1, 2):
        for flag in (0, 1, 2, 0x101, 0xFFFFFF00, 0xFFFFFF01):
            for mode in (0, 1, 2):
                run([b(0xB0, current), (0x98, mode), (0x90, 0)], flags=(flag,))
    run([b(0xB0, 1), (0x90, 0), h(0xA8, 0xFFFF)], flags=(1,))
    # Counting without a repeat sound.
    for counter in (0, 1, 8, 9, 10, 0xFFFFFFFF):
        for mode in (0, 1):
            run([(0x90, 1), (0x94, counter), (0x9C, 0), (0x98, mode), (0xA0, 9)])
    run([(0x90, 1), (0x94, 9), (0x9C, 2), (0xA0, 9)])
    # Counting with the repeat sound.
    for counter in (0, 1, 29, 30, 31, 59, 60, 61, 0xFFFFFFE2, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        for limit in (50, 0, 0x80000000):
            run([(0x90, 1), (0x94, counter), (0x9C, 1), (0xA4, limit), (0xA0, 200), (0x98, 1)])
    for counter in (49, 50, 51, 90, 0xFFFFFFFE):
        run([(0x90, 1), (0x94, counter), (0x9C, 1), (0xA4, 50), (0xA0, counter), (0x98, 0), h(0xA8, 5)])
    # The counter reaching its limit with a single flag.
    for flag in (0, 5, 0xFF, 0x100, 0x101, 0xFFFF):
        for area in (0, 3, 0xFFFF1234, 0xFFFFFFFF):
            if flag in (0, 0x101) and area not in (0, 3):
                continue
            run([(0x90, 1), (0x94, 20), (0xA0, 20), (0x9C, 0), (0x98, 0), h(0xA8, flag), (0xB4, area)], flags=(1,))
    # The counter reaching its limit with the three flags.
    for words in ((1, 2, 3), (0x100, 2, 0xFFFF), (0x100, 0x100, 0x100), (5, 0x100, 7), (0xFF, 0xFFFF, 0), (0x100, 0xFF, 0x101)):
        for repeat in (0, 1):
            run([(0x90, 1), (0x94, 20), (0xA0, 20), (0x9C, repeat), (0x98, 1), h(0xAA, words[0]), h(0xAC, words[1]), h(0xAE, words[2]),
                 (0xB4, 0xFFFF0007)])
    run([(0x90, 1), (0x94, 20), (0xA0, 0x80000000), (0x9C, 0), (0x98, 1)])
    # Other states do nothing.
    for state in (2, 3, 0x80000000, 0xFFFFFFFF):
        run([(0x90, state), (0x94, 20), (0xA0, 20)])
    return vectors


def sw_draw_vectors(read):
    """The switch debug draw."""
    vectors = []
    for paused in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(sw_run(read, 0x00639898, 78, paused=(paused,)))
    return vectors


# ------------------------------------------------------------------------------------------------ the symbol chat collision zone

CZ_VTABLE = 0xB2D0C0
CZ_TYPE = 0x9C6774
CZ_NAME = 0x9C6770
CZ_TABLE = 0xA8F184
CZ_OVERRIDES = 0xA8F178
CZ_PARENT = 0xACA350
TABLE = 0x40230000
INSTANCE = 0x40220000
PLAYERS = [0x40240000 + 0x1000 * k for k in range(4)]
FILE = 0x40250000
BLOCK = 0x40260000


def cz_object(fields=(), vtable_value=CZ_VTABLE):
    """A collision zone object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x24, 0x40510000), f(0x38, 10.0), f(0x3C, 20.0), f(0x40, 30.0), h(0x1C, 0x4321),
            f(0x68, 6.5), (0x84, 0x00020003), (0x88, 0x00010005), (0x8C, 0x00000017), f(0x33C, 42.25), (0x340, 0), (0x344, 0), (0x348, 0),
            (0x34C, 0), h(0x380, 1), h(0x382, 2), h(0x384, 3), (0x374, 0x111), (0x378, 0x222), (0x37C, 0x333)]
    return INSTANCE, build(InstanceSize, base + list(fields))


InstanceSize = 0x38C


def cz_globals(table=TABLE, overrides=(0, 0, 0), name=0x40000099):
    """The globals of the collision zone functions."""
    return globals_image((CZ_TABLE, table), (CZ_OVERRIDES, overrides[0]), (CZ_OVERRIDES + 4, overrides[1]), (CZ_OVERRIDES + 8, overrides[2]),
                         (CZ_PARENT, 0x77665544), (CZ_TYPE, 0x40000033), (CZ_NAME, name))


def cz_stubs():
    """Every callee of the collision zone functions."""
    return [
        Stub(0x005CABA4, args=1), Stub(0x005C2F74, args=1), Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x00770660, regs=("ecx",)),
        Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",)),
        Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00771160, regs=("ecx",), args=1, pop=4, deref=[(0, 0x24)]),
        Stub(0x007B4D18, args=1), Stub(0x007A9180, args=2, st0=True, deref=[(0, 12), (1, 12)]), Stub(0x00816EEC, args=1),
        Stub(0x00718554, args=4), Stub(0x0082DC9C, args=1, pop=4, st0=True), Stub(0x004F7C84), Stub(0x0061CDB0, args=3, deref=[(2, 16)]),
        Stub(0x008581C5, args=1), Stub(0x005B9554, args=1), Stub(0x00788154, args=2), Stub(0x0082E960, args=1), Stub(0x00857E98, args=1),
    ]


def player_regions(index, state=1, flags=0, position=(1.0, 2.0, 3.0)):
    """The few fields of one player the zone reads."""
    base = PLAYERS[index]
    return [(base + 0x38, struct.pack("<3f", *position)), (base + 0x32C, build(0x14, [h(0, state), (0x10, flags)], 0x21))]


def cz_run(read, entry, size, obj=None, ecx=INSTANCE, stack=(), globals_=None, extra_regions=(), allocation=INSTANCE, entities=(0,),
           distances=(1.0,), flags=(0,), paused=(0,), roots=(2.0,), files=(FILE,), news=(BLOCK,)):
    """One collision zone vector."""
    regions = [obj or cz_object(), vtable(CZ_VTABLE)] + (globals_ or cz_globals()) + list(extra_regions)
    returns = {0x005CABA4: [allocation], 0x007B4D18: list(entities), 0x007A9180: [bits(v) for v in distances], 0x00816EEC: list(flags),
               0x004F7C84: list(paused), 0x0082DC9C: [bits(v) for v in roots], 0x005B9554: list(files), 0x008581C5: list(news)}
    extra = cells(("allocation", [allocation]), ("entities", list(entities)), ("distances", [bits(v) for v in distances]),
                  ("flags", list(flags)), ("paused", list(paused)), ("roots", [bits(v) for v in roots]), ("files", list(files)),
                  ("news", list(news)))
    return scenario(read, entry, size, regions, with_returns(cz_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def cz_vectors(read):
    """The collision zone functions."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(cz_run(read, 0x006398E8, 33, stack=[flags]))
    vectors.append(cz_run(read, 0x0063990C, 102, obj=cz_object(vtable_value=0xDEADBEEF)))
    # The release.
    for value in (TABLE, 0, 0x12345678):
        vectors.append(cz_run(read, 0x00639974, 23, globals_=cz_globals(table=value), ecx=0))
    # The loader.
    for news in (BLOCK, 0):
        for files in (FILE, 0):
            vectors.append(cz_run(read, 0x00639DD4, 77, ecx=0, globals_=cz_globals(overrides=(1, 2, 3)), news=(news,), files=(files,)))
    # The debug draw.
    for paused in (0, 1, 2, 0xFFFFFFFF):
        for radius_squared, root in ((42.25, 6.5), (0.0, 0.0), (-4.0, -2.0), (NAN, NAN), (float("inf"), float("inf"))):
            if paused != 1 and radius_squared != 42.25:
                continue
            vectors.append(cz_run(read, 0x00639D78, 92, obj=cz_object([f(0x33C, radius_squared)]), paused=(paused,), roots=(root,)))
    # The factory.
    vectors.append(cz_run(read, 0x0063998C, 739, stack=[0x40800123], allocation=0))
    for radius, height in ((6.5, 20.0), (0.0, 0.0), (-3.0, -7.5), (1e30, 1e-30), (NAN, 3.0), (1.0, float("inf")), (1.5, -0.0)):
        vectors.append(cz_run(read, 0x0063998C, 739, stack=[0x40800123], obj=cz_object([f(0x68, radius), f(0x3C, height)], 0xDEADBEEF)))
    for word0 in (0x00020003, 0x00FF0017, 0x00FFFFFF, 0xFFFF0018, 0x01000000, 0x00000000, 0x80000019, 0xFFFFFFFF):
        for offset in (0x84, 0x88, 0x8C):
            vectors.append(cz_run(read, 0x0063998C, 739, stack=[0x40800123], obj=cz_object([(offset, word0)], 0xDEADBEEF)))
    for overrides in ((0x1111, 0, 0), (0, 0x2222, 0), (0, 0, 0x3333), (0x1111, 0x2222, 0x3333)):
        for word in (0x00020003, 0x00000030):
            vectors.append(cz_run(read, 0x0063998C, 739, stack=[0x40800123], globals_=cz_globals(overrides=overrides),
                                  obj=cz_object([(0x84, word), (0x88, word), (0x8C, word)], 0xDEADBEEF)))
    return vectors


def cz_update_vectors(read):
    """The collision zone update."""
    vectors = []

    def run(fields=(), entities=(0, 0, 0, 0), states=(1, 1, 1, 1), distances=(1.0,), flags=(0,)):
        regions = [region for k in range(4) for region in player_regions(k, states[k])]
        vectors.append(cz_run(read, 0x00639C70, 263, obj=cz_object(fields), entities=entities, distances=distances, flags=flags,
                              extra_regions=regions))

    players = tuple(PLAYERS)
    run()
    run(entities=players, states=(0, 2, 0xFFFF, 0x8001))
    run(entities=(PLAYERS[0], 0, PLAYERS[2], 0))
    # Entering with every flag outcome.
    for flags in ((0,), (1, 0, 0), (0, 1, 0), (0, 0, 1), (1, 1, 1), (0, 1, 1), (2, 0, 0), (0x101, 0x201, 0x301), (0xFFFFFF00, 0, 0xFFFFFF01)):
        for marks in ((0, 0, 0, 0), (1, 0, 1, 0)):
            run([(0x340 + 4 * k, marks[k]) for k in range(4)], entities=players, distances=(1.0, 2.0, 3.0, 4.0), flags=flags)
    # The entry slots.
    for entries in ((0, 0, 0), (0x500, 0, 0), (0, 0x600, 0), (0, 0, 0x700), (0x500, 0x600, 0x700)):
        for flags in ((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1)):
            run([(0x374, entries[0]), (0x378, entries[1]), (0x37C, entries[2])], entities=(PLAYERS[0], 0, 0, 0), flags=flags)
    # The distance against the squared radius.
    for distance in (0.0, 42.0, 42.25, 42.5, -1.0, NAN, float("inf"), -float("inf")):
        for mark in (0, 1, 0xFFFFFFFF):
            run([(0x340, mark), (0x344, mark)], entities=(PLAYERS[0], PLAYERS[1], 0, 0), distances=(distance, 10.0))
    for radius in (0.0, NAN, -1.0, float("inf")):
        run([f(0x33C, radius), (0x340, 1)], entities=(PLAYERS[0], 0, 0, 0), distances=(0.0,))
    return vectors


# ------------------------------------------------------------------------------------------------ the symbol chat model object

MD_VTABLE = 0xB2D260
MD_TYPE = 0x9C67A4
MD_TABLE = 0xAB02BC
MD_ENTRY = 0x40270000
MD_RECORD = 0x40280000
MD_MESSAGE = 0x40290000
TBL = 0x40400000


def md_object(fields=(), vtable_value=MD_VTABLE):
    """A symbol chat model object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x24, 0x40510000), (0x34, 0x40520000), f(0x38, 10.0), f(0x3C, 20.0), f(0x40, 30.0),
            (0x60, 0x2000), h(0x1C, 0x4321), h(8, 0x1234), (0x80, 0), (0xC0, 0x1111), (0xF8, 0x2222), (0x33C, 0), (0x340, 0), h(0x344, 0xFFFF),
            (0x348, 1), h(0x32E, 0), h(0x32C, 1)]
    return OBJ, build(0x350, base + list(fields))


def md_globals(table=TBL, ptr_type=0x40000055):
    """The globals of the model object functions."""
    return globals_image((MD_TABLE, table), (MD_TYPE, ptr_type), (0xACA350, 0x77665544)) + constants()


def md_stubs():
    """Every callee of the model object functions (the virtual targets in range run for real)."""
    return [
        Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x00770660, regs=("ecx",)), Stub(0x00770738, regs=("ecx",)),
        Stub(0x004F7C84), Stub(0x0067E408), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0083046C, args=3), Stub(0x0082E1E8, args=1),
        Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x0068D5A8, args=1), Stub(0x007BA980, regs=("ecx",)), Stub(0x00685514, regs=("ecx",)),
        Stub(0x007B5038, args=1, pop=4, deref=[(0, 4)]), Stub(0x008113BC, args=1),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8),
        Stub(0x0063A3D8, regs=("ecx",)), Stub(0x0063A3BC, regs=("ecx",)), Stub(0x0063A2F8, regs=("ecx",)), Stub(0x0063A270, regs=("ecx",)),
        Stub(0x0061CDB0, regs=("ecx",)),
    ]


def md_run(read, entry, size, obj=None, ecx=OBJ, stack=(), globals_=None, extra_regions=(), motions=(0,), paused=(0,), warping=(0,),
           checks=(1,), players=(0,), tags=(0,)):
    """One model object vector."""
    regions = [obj or md_object(), vtable(MD_VTABLE, 0x180)] + (globals_ or md_globals()) + list(extra_regions)
    returns = {0x00770738: list(motions), 0x004F7C84: list(paused), 0x0067E408: list(warping), 0x007BA468: list(checks),
               0x0068D5A8: list(players), 0x007BA980: list(tags)}
    extra = cells(("motions", list(motions)), ("paused", list(paused)), ("warping", list(warping)), ("checks", list(checks)),
                  ("players", list(players)), ("tags", list(tags)))
    return scenario(read, entry, size, regions, with_returns(md_stubs(), returns), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def md_player_regions(index, state=1, flags=0):
    """The fields of one player the model object functions read."""
    return [(PLAYERS[index] + 0x32C, build(0x14, [h(0, state), (0x10, flags)], 0x21))]


def md_table_regions(second=0xBEEF, first=0xCAFE, last=0x1234):
    """The state table words of the entries the functions use."""
    return [(TBL, build(0x40, [h(0, first), h(2, second), h(0x14, 0x5555), h(0x16, 0x6666)], 0x31)), (TBL + 0xB9F * 4, build(4, [h(0, last), h(2, 0x7777)]))]


def md_small_vectors(read):
    """The constructor, destructor and simple queries."""
    vectors = []
    vectors.append(md_run(read, 0x0063A148, 77, obj=md_object(vtable_value=0xDEADBEEF)))
    for parent in (0x40800001, 0, 0xFFFFFFFF):
        vectors.append(md_run(read, 0x0063A198, 77, obj=md_object([(0x340, 9), h(0x344, 3), (0x33C, 0x77), (0x348, 5)], 0xDEADBEEF), stack=[parent]))
    for motion, wanted in ((5, 5), (5, 6), (0xFFFF, 0xFFFF), (0, 0xFFFFFFFF), (0x10000, 0)):
        vectors.append(md_run(read, 0x00639FA0, 42, stack=[wanted, 0x99999999], motions=(motion,)))
        vectors.append(md_run(read, 0x00639FCC, 42, stack=[wanted, 1, 2, 3, 4], motions=(motion,)))
        vectors.append(md_run(read, 0x00639FF8, 20, stack=[wanted, 1, 2, 3], motions=(motion,)))
        vectors.append(md_run(read, 0x0063A00C, 20, stack=[wanted, 1], motions=(motion,)))
        vectors.append(md_run(read, 0x0063A020, 20, stack=[wanted, 1, 2], motions=(motion,)))
    vectors.append(md_run(read, 0x0063A1E8, 30))
    # The flagged player test.
    flags = [0x10000, 0, 0xFFFEFFFF, 0xFFFFFFFF]
    for players, tags in (((0, 0, 0, 0), (0,)), ((PLAYERS[0], 0, 0, 0), (7, 7)), ((PLAYERS[0], 0, 0, 0), (7, 8)),
                          ((0, PLAYERS[1], PLAYERS[2], 0), (1, 2, 3, 2, 3, 3)), ((PLAYERS[0], PLAYERS[1], PLAYERS[2], PLAYERS[3]), (0xFFFF, 0xFFFF, 1, 0, 0, 0, 5, 5)),
                          ((PLAYERS[0], PLAYERS[1], PLAYERS[2], PLAYERS[3]), (0x10005, 5, 4, 0x20004, 3, 3, 9, 9)),
                          ((PLAYERS[3], PLAYERS[3], PLAYERS[3], PLAYERS[3]), (8, 8, 9, 9, 0x8000, 0x8000, 0x7FFF, 0xFFFF8000))):
        for flag_set in range(len(flags)):
            regions = [region for k in range(4) for region in md_player_regions(k, flags=flags[(flag_set + k) % 4])]
            vectors.append(md_run(read, 0x0063A208, 103, extra_regions=regions, players=players, tags=tags))
    return vectors


def md_message_vectors(read):
    """The message handler."""
    vectors = []
    for kind in (4, 3, 5, 0xFFFC, 0x10004, 0):
        for flag in (0, 1, 2, 0xFFFFFFFF):
            for word in (0x1234, 0xFFFE, 0xFFFF):
                if flag not in (0, 1) and word != 0x1234:
                    continue
                vectors.append(md_run(read, 0x00639E50, 64, obj=md_object([h(8, word)]), stack=[MD_MESSAGE, flag],
                                      extra_regions=[(MD_MESSAGE, build(0x10, [h(0, kind)], 0x44))]))
    return vectors


def md_mark_vectors(read):
    """The state write (and its player commit)."""
    vectors = []

    def run(fields=(), entry_fields=None, record=MD_RECORD, record_fields=(), players=(0,), state=1, flags=1, table=None, stack_record=None):
        regions = [(MD_RECORD, build(0x40, [h(0x1C, 0x10)] + list(record_fields), 0x42))]
        if entry_fields is not None:
            regions.append((MD_ENTRY, build(0x10, entry_fields, 0x43)))
        regions += md_player_regions(0, state, flags) + (table if table is not None else md_table_regions())
        vectors.append(md_run(read, 0x00639E90, 269, obj=md_object(fields), stack=[record if stack_record is None else stack_record, 0x77777777],
                              extra_regions=regions, players=players))

    entry = [(0x80, MD_ENTRY)]
    for ident in (0x3FFF, 0x4000, 0x4001, 0xFFFF):
        run(entry + [h(0x1C, ident)], entry_fields=[h(4, 2)], players=(PLAYERS[0],))
    run([], entry_fields=[h(4, 2)])
    for index in (0, 1, 5, 0xB9F, 0xBA0, 0x7FFF, 0x8000, 0xFFFF, 0xFFFE):
        run(entry, entry_fields=[h(4, index)], players=(PLAYERS[0],))
    for old in (0, 4, 0xFFFF):
        run(entry, entry_fields=[h(4, 2)], table=md_table_regions(second=old, first=old), players=(PLAYERS[0],))
    # The player commit.
    for slot in (0, 3, 0xFFF, 0x1000, 0x1001, 0xFFFF):
        run(entry, entry_fields=[h(4, 2)], record_fields=[h(0x1C, slot)], players=(PLAYERS[0],))
    run(entry, entry_fields=[h(4, 2)], record_fields=[h(0x1C, 2)], players=(0,))
    for state in (0, 1, 2, 0xFFFF):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            run(entry, entry_fields=[h(4, 2)], record_fields=[h(0x1C, 1)], players=(PLAYERS[0],), state=state, flags=flags)
    run(entry, entry_fields=[h(4, 2)], stack_record=0, players=(PLAYERS[0],))
    # Reached through the motion request (record zero) and with the table index at the end of the range.
    run(entry, entry_fields=[h(4, 0xB9F)], stack_record=0)
    return vectors


def md_motion_request_vectors(read):
    """The motion request through the state write, with the state table in place."""
    vectors = []
    for motion, wanted in ((5, 5), (5, 6)):
        for ident in (0x3FFF, 0x4000):
            regions = [(MD_ENTRY, build(0x10, [h(4, 3)], 0x43))] + md_table_regions()
            vectors.append(md_run(read, 0x00639FA0, 42, obj=md_object([(0x80, MD_ENTRY), h(0x1C, ident)]), stack=[wanted, 0], motions=(motion,),
                                  extra_regions=regions))
            vectors.append(md_run(read, 0x00639FCC, 42, obj=md_object([(0x80, MD_ENTRY), h(0x1C, ident)]), stack=[wanted, 0, 0, 0, 0],
                                  motions=(motion,), extra_regions=regions))
    return vectors


def md_update_vectors(read):
    """The model object update."""
    vectors = []
    flagged = [region for k in range(4) for region in md_player_regions(k, flags=0x10000)]
    plain = [region for k in range(4) for region in md_player_regions(k, flags=0)]

    def run(fields=(), **kw):
        extra = kw.pop("extra_regions", flagged)
        vectors.append(md_run(read, 0x0063A034, 146, obj=md_object(fields), extra_regions=extra, **kw))

    for paused in (0, 1, 2):
        for warping in (0, 1, 7):
            for state in (0, 1, 2, 3, 4, 5, 0xFFFF, 0x8000):
                if paused != 0 and (warping, state) != (0, 0):
                    continue
                if warping and state > 1:
                    continue
                run([h(0x32E, state)], paused=(paused,), warping=(warping,))
    # State 0 through the flagged player test: the first player slot finds a teammate or not.
    for players, tags in (((PLAYERS[0], 0, 0, 0), (7, 7)), ((PLAYERS[0], 0, 0, 0), (7, 8)), ((0, 0, 0, 0), (1,))):
        for extra in (flagged, plain):
            run([h(0x32E, 0)], players=players, tags=tags, extra_regions=extra)
    return vectors


def md_draw_vectors(read):
    """The model object draw."""
    vectors = []
    for warping in (0, 1, 3):
        for check in (0, 1, 2, 0xFFFFFFFF):
            for paused in (0, 1, 2):
                if warping and (check != 1 or paused):
                    continue
                if paused and check != 1:
                    continue
                vectors.append(md_run(read, 0x0063A0C8, 126, obj=md_object([(0x348, 0x55)]), warping=(warping,), checks=(check,), paused=(paused,)))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("00639440_symbol_chat_switch.json",
          sw_construct_vectors(read) + sw_apply_vectors(read) + sw_update_vectors(read) + sw_draw_vectors(read))
    write("006398E8_symbol_chat_collision.json", cz_vectors(read) + cz_update_vectors(read))
    write("00639E50_symbol_chat_model.json", md_message_vectors(read) + md_small_vectors(read))
    write("00639E90_symbol_chat_model_mark.json", md_mark_vectors(read) + md_motion_request_vectors(read))
    write("0063A034_symbol_chat_model_step.json", md_update_vectors(read) + md_draw_vectors(read))
