"""Batch 246, tag dk: 0x00688CC4..0x00689B50, the per-frame steps of the player entity at vtable 0x00B39460.

Callees outside the range are logging stubs; so are the four already ported in-range callees (0x00688D3C, 0x00689410, 0x00689714, 0x00689B44), which belong to other models.
The other in-range functions run for real. The player lookup 0x0068D5AC takes its argument in eax, so it cannot be logged: it runs for real over the slot table.
Every stub's return list is kept in the vector under "rets" for the replay. The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
VTABLE = 0x00B39460
OBJ = 0x40200000
LINKED = 0x40210000
RECORD = 0x40220000
HANDLE = 0x40230000
ITEM = 0x40240000
ITEM_VTABLE = 0x40250000
SLOT_ENTITIES = 0x40260000
VECTOR = 0x40270000
TABLE = 0x40280000
DEPLETED = 0x40290000
ITEM_SLOT_TARGET = 0x007A00A4
SLOT_TABLE = 0x00A94254
HANDLE_TAG = 0x009FD1A4
FIELD_MODE_FLAG = 0x00AAB1F4
LOCKED_VALUE = 0x00A0F674
AVAILABLE_VALUE = 0x00A0F680
CONSTANTS = 0x0093C790
NO_ARGUMENT_SLOTS = (0x7787DC, 0x68FE48, 0x68FE70, 0x68FE98, 0x68FEC0, 0x68FEE8, 0x68FF10, 0x68FF38, 0x68FF54)

IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    put(data, cells or {})
    return bytes(data)


def put(data, cells, base=0):
    """Write the cells into a bytearray."""
    for offset, value in cells.items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset - base, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset - base] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset - base, fb(value))


def entity(cells=None, kind=1, record_id=5):
    """The entity regions: the base page, the words around +0x808..+0x900 and the pointer at +0xDF4."""
    data = bytearray(bytes([0x5A]) * 0xE00)
    base = {0: VTABLE, 0x1C: ("h", record_id), 0x30: 0, 0x328: 0, 0x32C: ("h", kind), 0x33C: 0, 0x36C: 0, 0x3D8: 0, 0x45C: 0, 0x624: 0, 0x68C: 0,
            0x8FC: 0, 0xDF4: 0}
    base.update(cells or {})
    put(data, base)
    return [(OBJ, bytes(data[:0x800])), (OBJ + 0x800, bytes(data[0x800:0x908])), (OBJ + 0xDF0, bytes(data[0xDF0:0xE00]))]


def vtable_region():
    """The real vtable."""
    return (VTABLE, IMAGE["read"](VTABLE, 0x148))


def constants_region():
    """The float constants the cone and range checks read."""
    return (CONSTANTS, IMAGE["read"](CONSTANTS, 0x10))


def dword_region(address, value):
    """A single global."""
    return (address, dword(fb(value)))


def slot_table(entries):
    """The table of the 12 player entity pointers."""
    return (SLOT_TABLE, b"".join(dword(fb(e)) for e in (list(entries) + [0] * 12)[:12]))


def slot_entity(index, kind):
    """One slot entity: only the kind word at +0x32C is read."""
    return (SLOT_ENTITIES + 0x400 * index + 0x32C, struct.pack("<H", kind & 0xFFFF))


def stubs(rets, packet=4):
    """Every callee outside the range; rets maps the ident to its return list."""

    def ret(ident):
        return rets.get(ident, [0])

    def c(address, **kw):
        return Stub(address, regs=("ecx",), **kw)

    list_ = [c(0x6A37BC, args=1, pop=4), c(0x698678), Stub(0x692014, args=1), c(0x7A3C98), c(0x688D3C), Stub(0x807D60, ret=ret(0x807D60)),
             c(0x69792C, args=1, pop=4, ret=ret(0x69792C)), c(0x687D30, args=1, pop=4), Stub(0x68BE84, ret=ret(0x68BE84)),
             c(0x6A7D6C), c(0x6A7E6C), Stub(0x6A2834), c(0x697770), Stub(0x6AA0CC), Stub(0x789C1C, args=2, ret=ret(0x789C1C)),
             Stub(0x8003E0, deref=[("ecx", packet)]), c(0x6A3720, args=1, pop=4), c(0x6877B0, ret=ret(0x6877B0)), Stub(0x814298, args=4),
             c(0x698A08, args=2, pop=8), Stub(0x7A61A4, ret=ret(0x7A61A4)), Stub(0x7B4D18, args=1, ret=ret(0x7B4D18)),
             c(0x687C70, args=1, pop=4, ret=ret(0x687C70)), c(0x6A7C24, args=1, pop=4, ret=ret(0x6A7C24)), c(0x689410, ret=ret(0x689410)),
             c(0x689B44, ret=ret(0x689B44)), c(0x689714), c(0x7AA094), c(0x77A1F4), c(0x7B6894), c(0x7B798C), c(0x7B7E9C), c(0x6952D4),
             Stub(0x7B999C, args=1), c(0x6981D0, args=1, pop=4), Stub(0x69B6A8, ret=ret(0x69B6A8)), c(0x6A80B4, args=2, pop=8), c(0x6A820C),
             c(0x6A8220, ret=ret(0x6A8220)), c(0x78FD68, args=1, pop=4, ret=ret(0x78FD68)), Stub(0x791B48, ret=ret(0x791B48)), c(0x698374),
             Stub(0x807AC0), Stub(0x807BD4, args=1, ret=ret(0x807BD4)), c(0x6981F8, args=1, pop=4), c(0x69821C, args=1, pop=4), c(0x697714),
             c(0x685514), c(0x6A350C, args=2, pop=8), c(0x6A36BC, args=1, pop=4), Stub(0x6AFC7C, ret=ret(0x6AFC7C)),
             Stub(0x6AFCC8, ret=ret(0x6AFCC8)), Stub(0x687C48, ret=ret(0x687C48)),
             Stub(0x782868, args=1, deref=[(0, 12)], st0=True, ret=ret(0x782868)), c(0x82DCBC, st0=True, ret=ret(0x82DCBC)),
             c(0x82DDD8, st0=True, ret=ret(0x82DDD8)),
             Stub(0x82F9E0, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)], st0=True, ret=ret(0x82F9E0)),
             c(0x68FF70, args=2, pop=8), c(0x69204C, args=1, pop=4, ret=ret(0x69204C)), c(ITEM_SLOT_TARGET, ret=ret(ITEM_SLOT_TARGET))]
    return list_ + [c(address) for address in NO_ARGUMENT_SLOTS]


def run(entry, size, regions, rets=None, ecx=OBJ, edx=0, stack=(), registers=None, packet=4, **extra):
    """One scenario; every stub's return list is kept for the replay."""
    rets = rets or {}
    extra["rets"] = {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in rets.items()}
    return scenario(IMAGE["read"], entry, size, regions, stubs(rets, packet), ecx=ecx, edx=edx, stack=stack, registers=dict(registers or FPU), **extra)


def with_entity(entry, size, cells=None, kind=1, extra_regions=(), **kw):
    """A scenario on the entity at OBJ with the vtable and the given extra regions."""
    return run(entry, size, entity(cells, kind) + [vtable_region()] + list(extra_regions), **kw)


# 0x00688CC4..0x00688FD0: the small helpers.

def small_vectors():
    """The teardown, the release, the resets, the flag tests and the packet commands."""
    vectors = []
    slots = [SLOT_ENTITIES, 0, SLOT_ENTITIES + 0x800, 0, 0, SLOT_ENTITIES + 0x1400, 0, 0, 0, 0, 0, SLOT_ENTITIES + 0x2C00]
    for kind in (1, 2, 3, 0, -1):
        vectors.append(with_entity(0x688CC4, 81, kind=kind, extra_regions=[slot_table(slots)]))
    vectors.append(with_entity(0x688CC4, 81, kind=1, extra_regions=[slot_table([0] * 12)]))
    for linked in (0, LINKED, 0xFFFFFFFF):
        vectors.append(with_entity(0x688D18, 16, {0x45C: linked}))
    for cells in ({0x538: 0x11111111, 0x5AC: 0x22222222}, {0x538: 0, 0x5AC: 0xFFFFFFFF}):
        vectors.append(with_entity(0x688D28, 20, cells))
    for value in (0, 0x12345678, 0xFFFFFFFF):
        vectors.append(with_entity(0x688D54, 11, {0x350: value}))
    for value in (0, 0x800000, 0xFF7FFFFF, 0xFFFFFFFF, 0x7FFFFF, 0x80000000):
        vectors.append(with_entity(0x688E9C, 22, {0x33C: value}))
    for value in (0, 0x400, 0xFFFFFBFF, 0xFFFFFFFF, 0x3FF, 0x80000400):
        vectors.append(with_entity(0x689428, 22, {0x33C: value}))
    for entry, name in ((0x688EB4, "7b"), (0x688F70, "31"), (0x688FA0, "32")):
        for kind, record_id in ((1, 5), (2, 6), (3, 0xFFFE), (0, 0x1234), (6, 0)):
            vectors.append(run(entry, 47, entity(kind=kind, record_id=record_id) + [vtable_region()], packet=4))
    for kind in (2, 1):
        vectors.append(run(0x6895D4, 73, entity(kind=kind, record_id=0x0102) + [vtable_region()], packet=12, stack=[0x11223344, 0x55667788]))
    vectors.append(run(0x6895D4, 73, entity(kind=3, record_id=0xFFFF) + [vtable_region()], packet=12, stack=[0, 0xFFFFFFFF]))
    vectors.append(run(0x6895D4, 73, entity(kind=2, record_id=0xFFFF) + [vtable_region()], packet=12, stack=[1, 2]))
    for which in (0, 1, 2, 0xFFFFFFFF, 0x80000001):
        vectors.append(run(0x6893F0, 31, entity() + [vtable_region()], stack=[which]))
    return vectors


def targeted_vectors():
    """The 0x24 command through its stack entry and its register entry."""
    vectors = []
    entities = [slot_table([SLOT_ENTITIES + 0x400 * i for i in range(12)])] + [slot_entity(i, (1, 2, 3)[i % 3]) for i in range(12)]
    vec = (VECTOR, struct.pack("<3I", 0xAABBCCDD, 0x11223344, 0xFFEEDDCC))
    for ident in (0, 1, 2, 3, 11, 12, 0xFFFF, 0x10005, 0xFFFFFFFF):
        vectors.append(run(0x688EE4, 137, entities + [vec], stack=[ident, VECTOR, 0x13572468], packet=20))
    empty = [slot_table([0, SLOT_ENTITIES + 0x400] + [0] * 10), slot_entity(1, 1), vec]
    for ident in (0, 1):
        vectors.append(run(0x688EE4, 137, empty, stack=[ident, VECTOR, 7], packet=20))
    for ident in (1, 2, 4, 0xABCD0007):
        vectors.append(run(0x688EF1, 124, entities + [vec], registers={"eax": ident, "fpcw": 0x027F}, edx=VECTOR, ecx=0xCAFEF00D, packet=20,
                           eaxIn=ident))
    return vectors


def queue_vectors():
    """The queue refresh with each of its three conditions."""
    vectors = []
    for force in (0, 0x2000000):
        for bit23 in (0, 0x800000):
            for owned in (0, 1):
                vectors.append(with_entity(0x688FD0, 78, {0x33C: bit23, 0x390: ("h", 0xFFF3), 0x38: 1.5, 0x3C: 2.5, 0x40: -3.5},
                                           rets={0x689B44: [force], 0x6877B0: [owned]}))
    return vectors


# 0x00688D60: the frame update.

def frame_vectors():
    """The frame update and the handle refresh."""
    vectors = []
    handles = [(HANDLE, blob(0x10, {4: 0x00A0BEEF, 8: ("h", 0x1230)})), dword_region(HANDLE_TAG, 0x00A0BEEF)]
    item = [(ITEM, blob(0x20, {0: ITEM_VTABLE})), (ITEM_VTABLE, blob(0xA8, {0xA4: ITEM_SLOT_TARGET}))]
    for first, item_ptr, virtual, kind, locked, second in (
            (0, 0, 0, 1, 1, 1), (1, 0, 0, 3, 1, 1), (1, ITEM, 0x1234, 1, 0, 0), (1, ITEM, 0xFFFFFF80, 2, 0, 1), (0, 0, 0, 1, 0, 0), (0, 0, 0, 1, 0, 1),
            (1, ITEM, 0, 1, 1, 1), (0, 0, 0, 0, 0, 0)):
        for handle, bit23, effect in ((0, 0, 0), (HANDLE, 0x800000, 1)):
            vectors.append(with_entity(0x688D60, 221, {0x624: handle, 0x33C: bit23, 0x68C: effect, 0x30: 0xFFFFFFFF, 0x470: 0xFFFFFFFF, 0x520: 0x77777777, 0x1C: ("h", 9)},
                                       kind=kind, extra_regions=handles + item,
                                       rets={0x807D60: [first, second], 0x69792C: [item_ptr], ITEM_SLOT_TARGET: [virtual], 0x68BE84: [locked, 0 if locked else 1],
                                             0x789C1C: [0x40290000]}))
    for handle, tag, locked, result in ((0, 0, 0, 0x40290010), (HANDLE, 0x00A0BEEF, 1, 0), (HANDLE, 0x00A0BEF0, 0, 0x12345678), (HANDLE, 0x00A0BEEF, 0, 0xFFFFFFFF)):
        regions = [(HANDLE, blob(0x10, {4: 0x00A0BEEF, 8: ("h", 0x00F0)})), dword_region(HANDLE_TAG, tag)]
        vectors.append(with_entity(0x688E40, 89, {0x624: handle, 0x1C: ("h", 0xBEEF)}, extra_regions=regions, rets={0x68BE84: [locked], 0x789C1C: [result]}))
    return vectors


# 0x00689174 and 0x006892E8: the action requests and the target tracking.

def request_vectors():
    """The action requests of the four kinds and the target tracking."""
    vectors = []
    mode_regions = lambda flag: [dword_region(FIELD_MODE_FLAG, flag)]
    for flag, mode, after1, after2 in ((0, 3, 0, 0), (1, 0xA, 0, 0), (1, 3, 0, 0), (0, 3, 0x10, 0), (0, 3, 0x20, 0), (0, 0xA, 0x30, 0x30), (1, 0xA, 0xFFFFFFFF, 0)):
        for kind in (1,):
            vectors.append(with_entity(0x689174, 372, {0x33C: after1 | 0x11, 0x32E: ("h", 0xFF85), 0x45C: LINKED}, kind=kind, extra_regions=mode_regions(flag) + [(LINKED + 0x1080, blob(0x30, {0xC: ("h", 0xFFFF)}))],
                                       rets={0x7A61A4: [mode]}))
    for owned, flags in ((0, 0), (1, 0), (0, 4), (1, 4)):
        for state, lockout, word328 in ((0, 0, 0), (2, 0, 0), (2, 1, 4), (2, 1, 0), (3, 1, 4), (2, 1, 5)):
            vectors.append(with_entity(0x689174, 372, {0x33C: flags | 0x10, 0x710: state, 0x328: word328, 0x32E: ("h", 0x0123)}, kind=2,
                                       rets={0x6877B0: [owned], 0x689B44: [lockout]}))
    for kind in (3, 6, 4, 0, 7):
        for flags in (0, 0x20, 0x10, 0x30):
            vectors.append(with_entity(0x689174, 372, {0x33C: flags, 0x32E: ("h", 0x8001)}, kind=kind))
    return vectors


def tracking_vectors():
    """The target tracking of the linked object."""
    vectors = []
    record = lambda state: (RECORD, blob(0x100, {0x98: state}))
    linked = lambda ident: (LINKED + 0x1080, blob(0x30, {0xC: ("h", ident)}))
    globals_ = [dword_region(LOCKED_VALUE, 0x1111)]

    def go(cells, ident, state, rets=None, kind=1, linked_ptr=LINKED):
        merged = {0x45C: linked_ptr, 0x328: 0, 0x33C: 0, 0x350: 0xFFFFFFFF}
        merged.update(cells)
        return with_entity(0x6892E8, 262, merged, kind=kind, extra_regions=[linked(ident), record(state)] + globals_,
                           rets={0x7B4D18: [RECORD, RECORD], **(rets or {})})

    vectors.append(go({}, 0x77, 0, linked_ptr=0))
    vectors.append(go({}, 0xFFFF, 0))
    vectors.append(go({0x33C: 0x400}, 0xFFFF, 0))
    vectors.append(go({}, 0x77, 0, rets={0x7B4D18: [0]}))
    vectors.append(go({0x33C: 0x400}, 0x77, 0))
    vectors.append(go({}, 0x77, 0))
    for state in (1, 2, 3, 5, 0xFFFFFFFF):
        vectors.append(go({0x33C: 0x400 if state == 2 else 0}, 0x77, state))
    # state 4: the 0xE0 mask, the match with and without the lock bit, the lock suppression, the list and the event.
    vectors.append(go({0x328: 0x20}, 0x77, 4))
    vectors.append(go({0x328: 0x100}, 0x77, 4, rets={0x687C70: [1]}))
    vectors.append(go({0x328: 0x100, 0x33C: 0x400}, 0x77, 4, rets={0x687C70: [1]}))
    for suppressed in (1, 0):
        for listed in (0, 1):
            for bit10 in (0, 0x400):
                vectors.append(go({0x33C: bit10}, 0x77, 4, rets={0x687C70: [0], 0x689410: [suppressed], 0x6A7C24: [listed]}))
    return vectors


# 0x00689440 and its helpers.

def local_vectors():
    """The local player step and the flag transitions."""
    vectors = []
    depleted = [(DEPLETED, blob(0x30, {0x24: 0}))]
    for kind in (1, 2):
        for flag in (0, 1):
            for counter in (0xFFFF, 0, 1, 5, 0x8000):
                vectors.append(with_entity(0x689440, 148, {0x33C: flag, 0x808: ("h", counter), 0xDF4: DEPLETED, 0x68C: flag}, kind=kind, extra_regions=depleted, packet=12,
                                           rets={0x69B6A8: [0xFFFF]}))
    for flags, old, slot in ((0x01, 0, 0xFFFF), (0x24, 0x40, 9), (0x300, 0x3, 0x5)):
        vectors.append(with_entity(0x689440, 148, {0x30: flags, 0x3D8: old, 0x33C: 1, 0x808: ("h", 0), 0xDF4: DEPLETED, 0x68C: 1, 0x530: 3}, extra_regions=depleted + [dword_region(AVAILABLE_VALUE, 5)],
                                   packet=12, rets={0x69B6A8: [slot], 0x6A7C24: [1], 0x6A8220: [1]}))
    for old, new in ((0, 0), (0x3F, 0), (0, 1), (0, 2), (1, 0), (0, 3), (0, 0x40), (0x40, 0x7F), (0, 8), (0, 0x10), (0, 0x20), (0, 4), (0, 0x24), (0x30, 0x3C), (0x3F, 0x3F),
                (0xFF, 0x00), (0x03, 0x40), (0x04, 0x00), (0x08, 0x08), (0x80, 0x00)):
        vectors.append(with_entity(0x6894D4, 255, {0x30: new, 0x3D8: old}, packet=12))
    for count in (1, 0, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        for flags in (0, 2, 3):
            vectors.append(with_entity(0x689620, 38, {0xDF4: DEPLETED, 0x33C: flags}, extra_regions=[(DEPLETED, blob(0x30, {0x24: count}))]))
    return vectors


def lock_vectors():
    """The lock target sync and the availability check."""
    vectors = []
    for slot in (0xFFFF, 5, 6, 0x10005, 0xFFFF0006, 0, 0xFFFFFFFF):
        for available in (0, 1):
            vectors.append(with_entity(0x689648, 85, {0x530: 7}, extra_regions=[dword_region(AVAILABLE_VALUE, 0x2222)], rets={0x69B6A8: [slot], 0x6A7C24: [1], 0x6A8220: [available]}))
    vectors.append(with_entity(0x689648, 85, {0x530: 0}, extra_regions=[dword_region(AVAILABLE_VALUE, 0x2222)], rets={0x69B6A8: [6], 0x6A7C24: [1], 0x6A8220: [1]}))
    regions = [dword_region(AVAILABLE_VALUE, 0x2222)]
    for listed in (1, 0):
        for manager in (0, 0x40300000):
            for open_ in (0, 1):
                for suppressed in (0, 1):
                    for word in (0, 0x200):
                        for ready in (0, 1):
                            if listed and (manager or open_):
                                continue
                            vectors.append(with_entity(0x6896A0, 115, {0x328: word}, extra_regions=regions,
                                                       rets={0x6A7C24: [listed], 0x791B48: [manager, manager], 0x78FD68: [open_], 0x689410: [suppressed], 0x6A8220: [ready]}))
    return vectors


# 0x00689020: the entity step and the state update.

def step_vectors():
    """The entity step over the collider cases."""
    vectors = []
    for kind in (1, 2, 3, 6, 4):
        for flag800 in (0, 0x800):
            for high in (0, 1):
                for bit4 in (0, 4):
                    if kind != 2 and bit4:
                        continue
                    if flag800 and (high or bit4):
                        continue
                    vectors.append(with_entity(0x689020, 337, {0x30: flag800, 0x8FC: high, 0x33C: bit4, 0x300: 1.5, 0x304: -2.5, 0x308: 3.75, 0x32E: ("h", 0xFFF1), 0xDF4: DEPLETED,
                                                               0x330: 0x5555}, kind=kind,
                                               extra_regions=[dword_region(FIELD_MODE_FLAG, 1), (DEPLETED, blob(0x30, {0x24: 1}))], packet=12,
                                               rets={0x69B6A8: [0xFFFF], 0x7A61A4: [3]}))
    return vectors


def update_vectors():
    """The state update."""
    vectors = []
    for passed in (0, 1):
        for bit25 in (0, 0x2000000):
            for level in (1, 0, 0x80000000):
                for word334 in (1, 0, 0xFFFF):
                    vectors.append(with_entity(0x689790, 313, {0x33C: bit25 | 0x0000F0F0, 0x720: level, 0x334: ("h", word334), 0x370: 4, 0x30: 0xFFFFFFFF, 0x1C: ("h", 0x0044),
                                                               0x28: ("h", 0x1111), 0x45C: 0},
                                               rets={0x69204C: [passed], 0x807BD4: [0x00D8ABCD]}))
    for counter in (0xFFFFFFFF, 0, 1, 0x80000000, 0x7FFFFFFF, 0xFFFFFFFE, 0x7F):
        vectors.append(with_entity(0x689790, 313, {0x370: counter, 0x720: 0, 0x45C: 0, 0x30: 0x0}, rets={0x69204C: [1]}))
    return vectors


# 0x006898CC and 0x00689998: the linked object range check and the view cone.

def range_vectors():
    """The linked object range check."""
    vectors = []
    start, keep = 2500.0, 3600.0

    def go(flags, ident, range_, linked_ptr=LINKED, record=RECORD, rets=None):
        linked = (LINKED + 0x10A0, blob(0x20, {4: ("h", ident), 8: range_}))
        merged = {0x45C: linked_ptr, 0x30: flags, 0x60: 0x4000, 0x38: 1.0, 0x40: 2.0}
        return with_entity(0x6898CC, 203, merged, extra_regions=[linked, constants_region(), (RECORD, blob(0x100, {0x38: 4.0, 0x3C: 0.0, 0x40: 5.0}))],
                           rets={0x7B4D18: [record, record], 0x82DCBC: [fb(0.5), fb(0.25)], 0x82DDD8: [fb(0.75), fb(0.5), fb(0.0)], 0x82F9E0: [fb(1.0)], **(rets or {})})

    vectors.append(go(0, 5, 100.0, linked_ptr=0))
    for flags in (0, 0x100000, 0xFFFFFFFF):
        vectors.append(go(flags, 0xFFFF, 100.0))
        vectors.append(go(flags, 5, 100.0, record=0))
    for range_ in (0.0, 2499.0, 2500.0, 2501.0, -1.0, NAN, 3599.0, 3600.0, 3601.0, 1e30, 3500.0):
        for dot in (1.0, -1.0):
            vectors.append(go(0, 5, range_, rets={0x82F9E0: [fb(dot)]}))
            vectors.append(go(0x100000, 5, range_, rets={0x82F9E0: [fb(dot)]}))
    return vectors


def cone_vectors():
    """The view cone test."""
    vectors = []
    consts = constants_region()
    for angle in (0, 0x4000, 0xC000, 0xFFFF, 0x12345678):
        for dot, limit in ((1.0, 0.0), (0.0, 0.0), (-1.0, 0.0), (0.5, 0.5), (NAN, 0.0), (1.0, NAN), (0.2499, 0.25), (0.25, 0.2499)):
            if angle not in (0, 0x4000) and (dot, limit) not in ((1.0, 0.0), (0.5, 0.5), (-1.0, 0.0)):
                continue
            position = (VECTOR, struct.pack("<3I", fb(10.5), fb(-3.0), fb(7.25)))
            vectors.append(with_entity(0x689998, 217, {0x60: angle, 0x38: 3.5, 0x40: -4.25}, extra_regions=[consts, position], stack=[VECTOR], ecx=OBJ,
                                       rets={0x82DCBC: [fb(0.6), fb(0.3)], 0x82DDD8: [fb(0.8), fb(-0.4), fb(limit)], 0x82F9E0: [fb(dot)], 0x782868: [fb(2.0)]}))
    for scale_case in ((1e20, -1e20, 1e-30), (3.4e38, 3.4e38, 3.4e38)):
        position = (VECTOR, struct.pack("<3I", fb(scale_case[0]), fb(0.0), fb(scale_case[1])))
        vectors.append(with_entity(0x689998, 217, {0x60: 0x1000, 0x38: scale_case[2], 0x40: scale_case[0]}, extra_regions=[consts, position], stack=[VECTOR],
                                   rets={0x82DCBC: [fb(0.123456789), fb(-0.987654321)], 0x82DDD8: [fb(0.333333), fb(0.7777777), fb(0.0)], 0x82F9E0: [fb(0.1)], 0x782868: [fb(2.0)]}))
    return vectors


# 0x00689A74: the queue flags.

def queue_flag_vectors():
    """The queue flags over the four-entry table."""
    vectors = []
    cases = [(1, 0, 0, 0), (0, 0, 0, 0), (1, 0x8000, 0, 0), (1, 0x400000, 0, 0), (1, 0, 1, 0), (1, 0, 0, 0x800000)]
    for matching in (None, 0, 1, 2, 3):
        for word2 in ((0,) if matching is None else (0, 0xFFFF)):
            entries = [(0x0010, 0), (0x0020, 0), (0x0030, 0), (0x0040, 0)]
            if matching is not None:
                entries[matching] = (0x0044, word2)
            table = (TABLE, b"".join(struct.pack("<HHI", a, b, 0x99999999) for a, b in entries))
            for enabled, blocked, lockout, bit23 in (cases if word2 == 0 else cases[:1]):
                for battle, tail in ((1, 0), (1, 1), (0, 1), (0, 0)):
                    if not battle and (matching not in (None, 1) or (enabled, blocked, lockout, bit23) != cases[0]):
                        continue
                    if tail and matching not in (None, 2, 3) and not (lockout or bit23):
                        continue
                    vectors.append(with_entity(0x689A74, 207, {0x1C: ("h", 0x44), 0x328: blocked | (2 if tail else 0), 0x36C: 4 if tail else 0, 0x33C: bit23,
                                                               0x390: ("h", 0xFFF1)},
                                               extra_regions=[table],
                                               rets={0x687C48: [battle], 0x6AFCC8: [TABLE], 0x6AFC7C: [enabled], 0x689B44: [lockout, lockout, lockout]}))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00688CC4_player_entity_small_steps.json", small_vectors() + queue_vectors())
    write("00688EE4_player_entity_targeted_command.json", targeted_vectors())
    write("00688D60_player_entity_frame_update.json", frame_vectors())
    write("00689174_player_entity_action_requests.json", request_vectors())
    write("006892E8_player_entity_target_tracking.json", tracking_vectors())
    write("00689440_player_entity_local_step.json", local_vectors())
    write("00689648_player_entity_lock_target.json", lock_vectors())
    write("00689020_player_entity_step.json", step_vectors())
    write("00689790_player_entity_state_update.json", update_vectors())
    write("006898CC_player_entity_range_check.json", range_vectors())
    write("00689998_player_entity_view_cone.json", cone_vectors())
    write("00689A74_player_entity_queue_flags.json", queue_flag_vectors())
