"""Batch 239, tag cz: 0x0067D87C..0x0067E4C4, the weaving bolt (vtable 0xB38150), the lock marker owner (vtable 0xB38328), its slot pair list and the marker record table.

Callees outside the range are logging stubs (the entity base, the effect spawners, the vector and matrix helpers, the camera and player services).
The float-returning callees (vector length, point distance, sine) return their listed value in st0. Every stub's return list is kept in the vector under "ret_XXXXXXXX".
The in-range functions run for real in the fixtures. The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40200000
CHILD = 0x40210000
OWNER = 0x40220000
RECORD = 0x40230000
OUT = 0x40240000
PLAYER = 0x40300000

CONSTANTS = 0x93BC28
CONSTANTS_SIZE = 0x24
OWNER_GLOBAL = 0x9CB490
MARKER_TABLE = 0xA90400
MARKER_SIZE = 0xD0
LOCAL_SLOT = 0xA9C4F4
CLAIM_GROUP = 0xAAFCA0
CUE_TABLE = 0x9CB4C0
CUE_SIZE = 0x340
CUE_GLOBAL = 0xACA344

IMAGE = {}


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


def image(address, size):
    """Image bytes as a region."""
    return (address, IMAGE["read"](address, size))


def run(entry, size, regions, stubs, rets=None, ecx=0, stack=(), **extra):
    """One scenario; every stub's return list is kept for the replay."""
    for ident, values in (rets or {}).items():
        extra["ret_%08X" % ident] = values
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# ---------------------------------------------------------------------------------------------------- the weaving bolt

def bolt_stubs(rets=None, xform=(0x3F800000, 0x40000000, 0x40400000)):
    """Every callee of the bolt outside the range."""
    rets = rets or {}

    def ret(ident):
        return rets.get(ident, [0])

    return [Stub(0x007B4AEC, regs=("ecx",)), Stub(0x007B4B48, regs=("ecx",), args=1, pop=4), Stub(0x007B4D18, args=1, ret=ret(0x007B4D18)),
            Stub(0x00509590, args=2, deref=[(0, 12)], ret=ret(0x00509590)), Stub(0x0050B510, args=2, deref=[(0, 12)]),
            Stub(0x0082F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
            Stub(0x0083173C, regs=("ecx",), deref=[("ecx", 12)], ret=ret(0x0083173C), st0=True),
            Stub(0x00836208, args=2, deref=[(0, 12), (1, 12)], ret=ret(0x00836208), st0=True),
            Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
            Stub(0x0082DCBC, regs=("ecx",), ret=ret(0x0082DCBC), st0=True), Stub(0x0082D990, regs=("ecx",)), Stub(0x0082EB80, regs=("ecx",)),
            Stub(0x00830C04, regs=("ecx", "edx")), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x0082EAB8, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)], fills=[(0, b"".join(dword(v) for v in xform))]),
            Stub(0x00508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)])]


def bolt_run(entry, size, regions, rets=None, ecx=OBJ, stack=(), xform=(0x3F800000, 0x40000000, 0x40400000)):
    """One bolt scenario."""
    return run(entry, size, regions, bolt_stubs(rets, xform), rets, ecx, stack, xform=list(xform))


def child_region(word=0x0000, seed=0x11):
    """The trail effect record, whose word at +8 holds the given value."""
    return (CHILD, blob(0x40, {8: ("h", word)}, seed=seed))


def bolt_cells(cells=None):
    """The bolt's cells (the position, previous position, step, target, distance, limit and turn)."""
    base = {0x00: 0xB38150, 0x04: 0x11112222, 0x08: ("h", 0x0010), 0xAC: 1.0, 0xB0: 2.0, 0xB4: 3.0, 0xB8: 4.0, 0xBC: 5.0, 0xC0: 6.0,
            0xC4: 0.5, 0xC8: 0.25, 0xCC: -0.5, 0xD0: 40.0, 0xD4: 50.0, 0xD8: 60.0, 0xDC: 7.0, 0xE0: 8.0, 0xE4: 100.0, 0xE8: 9.0, 0xEC: 0x1000,
            0xF0: 10.0, 0xF8: CHILD, 0xFC: OWNER}
    base.update(cells or {})
    return base


def bolt_regions(cells, child_word=0x0000, owner_heading=0x4000):
    """The bolt, its trail effect, its owner entity and the float constants."""
    return [(OBJ, blob(0x100, cells)), child_region(child_word), (OWNER, blob(0x80, {0x60: owner_heading}, seed=0x22)), image(CONSTANTS, CONSTANTS_SIZE)]


def bolt_lifecycle_vectors():
    """0x0067D87C and 0x0067D8F0: the destructor and the constructor."""
    vectors = []
    for child, word in ((0, 0), (CHILD, 0x0000), (CHILD, 0xFFFE), (CHILD, 0x8001), (CHILD, 0x0001)):
        cells = bolt_cells({0xF8: child})
        vectors.append(bolt_run(0x0067D87C, 113, [(OBJ, blob(0x100, cells)), child_region(word)], ecx=OBJ))
    record = {0: 1.5, 4: -2.5, 8: 3.5, 0xC: 10.0, 0x10: 20.0, 0x14: 30.0, 0x18: 1.0, 0x1C: -2.0, 0x20: 4.0, 0x24: 0x11111111, 0x28: 2.0,
              0x2C: 0x22222222, 0x30: 0x33333333, 0x34: 0x44444444}
    scales = [2.0, 0.0, -1.5, 0.3333333432674408, 1e30, 1e-30, NAN, INF]
    for scale in scales:
        cells = dict(record)
        cells[0x28] = scale
        for owner_id in (0x0005, 0x12340007):
            regions = [(OBJ, blob(0x100)), (RECORD, blob(0x40, cells, seed=0x55)), image(OWNER_GLOBAL, 4)]
            vectors.append(bolt_run(0x0067D8F0, 337, regions, {0x007B4D18: [OWNER], 0x00509590: [CHILD]}, stack=[RECORD, 0x40250000, owner_id]))
    for first, scale in ((NAN, 2.0), (INF, 0.0), (0x00000001, 1e30), (0x7F7FFFFF, 2.0), (0x80000000, -1.0)):
        cells = dict(record)
        cells.update({0x18: first, 0x1C: first, 0x20: first, 0x28: scale})
        regions = [(OBJ, blob(0x100)), (RECORD, blob(0x40, cells, seed=0x55)), image(OWNER_GLOBAL, 4)]
        vectors.append(bolt_run(0x0067D8F0, 337, regions, {0x007B4D18: [0], 0x00509590: [0]}, stack=[RECORD, 0, 0xFFFF]))
    return vectors


def bolt_update_vectors():
    """0x0067DA44: the update."""
    vectors = []

    def go(rets, cells=None, child_word=0x0010, owner_heading=0x4000, xform=(0x3F800000, 0x40000000, 0x40400000)):
        full = bolt_cells(cells)
        vectors.append(bolt_run(0x0067DA44, 771, bolt_regions(full, child_word, owner_heading), rets, xform=xform))

    # the end branch: the remaining distance is below the end distance (10.0), equal to it, above it or not a number
    for remaining in (3.0, 0.0, 9.999999, -1.0, 10.0, 10.5, NAN, INF, 0xFF800000):
        for child_word in (0x0010, 0xFFFE):
            go({0x0083173C: [fb(remaining), fb(7.0)], 0x00836208: [fb(1.0)]}, child_word=child_word)
    # the limit branch: the last step against the limit at +0xE4
    for stepped in (5.0, 100.0, 100.001, 99.999, 0.0, NAN, INF):
        go({0x0083173C: [fb(50.0), fb(30.0)], 0x00836208: [fb(stepped)], 0x0082DCBC: [fb(0.5)]})
    for limit in (0.0, NAN, -1.0):
        go({0x0083173C: [fb(50.0), fb(30.0)], 0x00836208: [fb(1.0)], 0x0082DCBC: [fb(0.5)]}, {0xE4: limit})
    # the sway: the length, the sine, the turn word, the owner and the trail
    swings = [(100.0, 50.0, 0.5), (100.0, 0.0, 0.25), (100.0, 0xFFFFFFFF, -1.0), (100.0, NAN, 0.75), (100.0, 0x80000000, 1.0), (30.0, 1e-5, -0.5),
              (1e30, 1.0, 0.5), (1e8, 0.001, 2.0), (12.0, -5.0, 0.125), (12.0, 0xFF800000, 0.0), (12.0, INF, 1.0), (20.0, 3.7, -0.8660254)]
    for remaining, length, sine in swings:
        for owner in (OWNER, 0):
            go({0x0083173C: [fb(remaining), fb(length)], 0x00836208: [fb(1.0)], 0x0082DCBC: [fb(sine)]}, {0xFC: owner})
    for spin in (0, 0x1000, 0xC000, 0xFFFF, 0x7FFFFFFF, 0x80000000, 0xFFFF8000, 0xFFFFFFFF, 0x12345678):
        go({0x0083173C: [fb(100.0), fb(40.0)], 0x00836208: [fb(1.0)], 0x0082DCBC: [fb(0.5)]}, {0xEC: spin})
    for heading in (0x5A, 0x4000, 0x10, 0x80000000, 0xFFFF0000, 0x7FFFFFFF, 0xFFFFFFA6):
        go({0x0083173C: [fb(100.0), fb(40.0)], 0x00836208: [fb(1.0)], 0x0082DCBC: [fb(-0.5)]}, owner_heading=heading)
    for effect in (0, CHILD):
        go({0x0083173C: [fb(100.0), fb(40.0)], 0x00836208: [fb(1.0)], 0x0082DCBC: [fb(0.5)]}, {0xF8: effect}, xform=(0xC0400000, NAN, 0x3F000000))
    go({0x0083173C: [fb(100.0), fb(40.0)], 0x00836208: [fb(1.0)], 0x0082DCBC: [fb(0.5)]}, {0xDC: 1.0})
    return vectors


# ---------------------------------------------------------------------------------------------------- the lock marker owner and its pair list

def marker_table(seed=0xEE, states=None):
    """The marker record table region with the given record states (the rest seeded)."""
    data = bytearray(bytes([seed]) * MARKER_SIZE)
    for slot, state in (states or {}).items():
        struct.pack_into("<I", data, 0x24 * slot + 0x20, state)
    return (MARKER_TABLE, bytes(data))


def owner_stubs(rets=None):
    """Every callee of the lock marker owner outside the range."""
    rets = rets or {}
    return [Stub(0x00814EF8), Stub(0x0069B640, args=1), Stub(0x0068D5A8, args=1, ret=rets.get(0x0068D5A8, [0])), Stub(0x00718108, args=1),
            Stub(0x004D31DC), Stub(0x004D3250), Stub(0x004D2FB4, args=2), Stub(0x005BCECC, args=2), Stub(0x008171E8, regs=("ecx",)),
            Stub(0x005C2F74, args=1)]


def owner_vectors():
    """0x0067DD74: the deleting destructor."""
    vectors = []
    for held in (0, 0x40260000):
        for players in ([0], [0x40270000, 0x40270000], [0x40270000, 0x40280000]):
            if held == 0 and len(players) > 1:
                continue
            for flags in (0, 1, 2, 0x80000001):
                cells = {0x00: 0x11111111, 0x3C: ("h", 2), 0x4C: held, 0x60: 0, 0x64: 1, 0x68: 2, 0x6C: 3}
                regions = [(OBJ, blob(0x100, cells)), marker_table(), (LOCAL_SLOT, dword(5))]
                vectors.append(run(0x0067DD74, 433, regions, owner_stubs({0x0068D5A8: players}), rets={0x0068D5A8: players}, ecx=OBJ, stack=[flags]))
    for slot in (0xFFFF, 0, 1, 3, 4, 5, 0x1234):
        for records in ((0, 1, 2, 3), (3, 3, 3, 3), (4, 0xFFFFFFFF, 2, 7), (1, 0x80000002, 0, 3)):
            cells = {0x3C: ("h", slot), 0x4C: 0}
            cells.update({0x60 + 4 * index: value for index, value in enumerate(records)})
            regions = [(OBJ, blob(0x100, cells)), marker_table(), (LOCAL_SLOT, dword(0))]
            vectors.append(run(0x0067DD74, 433, regions, owner_stubs(), ecx=OBJ, stack=[1]))
    return vectors


def pair_list_vectors():
    """0x0067DF28, 0x0067DF3C and 0x0067DFA8: the pair list entry constructor, the constructor and the destructor."""
    vectors = []
    for seed in (0xEE, 0x00, 0xFF):
        vectors.append(run(0x0067DF28, 17, [(OBJ, blob(0x40, seed=seed))], [], ecx=OBJ + 8))
    stubs = [Stub(0x00858736, args=5, pop=0x14), Stub(0x006A85F0, regs=("ecx",)), Stub(0x008586D6, args=4, pop=0x10)]
    for seed in (0xEE, 0x00):
        vectors.append(run(0x0067DF3C, 107, [(OBJ, blob(0x40, seed=seed))], stubs, ecx=OBJ))
        vectors.append(run(0x0067DFA8, 87, [(OBJ, blob(0x40, seed=seed))], stubs, ecx=OBJ))
    return vectors


def tuning_vectors():
    """0x0067DD48 and 0x0067DD54: the render pass and the tuning initializer."""
    vectors = [run(0x0067DD48, 11, [], [Stub(0x0082DBAC), Stub(0x0082DAB0)])]
    for seed in (0xEE, 0x00):
        vectors.append(run(0x0067DD54, 31, [(0xA903E8, blob(0x10, seed=seed))], []))
    return vectors


# ---------------------------------------------------------------------------------------------------- the marker record table

def table_vectors():
    """0x0067E01C and 0x0067E334: the initializer and the getter."""
    vectors = []
    init_stubs = [Stub(0x0078B0A0, args=2), Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
    for held in (0, 0x40260000, 0xFFFFFFFF):
        regions = [(MARKER_TABLE, blob(MARKER_SIZE, {0x9C: held}))]
        vectors.append(run(0x0067E01C, 147, regions, init_stubs))
    for slot in (0, 1, 2, 3, 4):
        for state in (0, 1, 2, 3, 0xFFFFFFFF):
            table = bytearray(blob(MARKER_SIZE))
            for index in range(5):
                struct.pack_into("<I", table, 0x24 * index + 0x20, state if index == slot else 0x7)
                for field in range(8):
                    struct.pack_into("<I", table, 0x24 * index + 4 * field, 0x1000 * (index + 1) + field)
            vectors.append(run(0x0067E334, 209, [(MARKER_TABLE, bytes(table)), (OUT, blob(0x40, seed=0x99))], [], stack=[OUT, slot]))
    return vectors


def cue_vectors():
    """0x0067E0B0: the cue spawner."""
    vectors = []
    for kind in (0, 1, 2, 3, 4, 5, 6, 7, 0xFFFFFFFF):
        for mode in (1, 0, 2, 0xFFFF):
            for allocated in (0x40290000, 0):
                player = 0x40300000
                regions = [image(CUE_TABLE, CUE_SIZE), (player, blob(0x400, {0x32C: ("h", mode), 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0}, seed=0x44)), (CUE_GLOBAL, dword(0x40310000))]
                rets = {0x0068D5A8: [player], 0x005CABA4: [allocated]}
                if (mode, allocated) not in ((1, 0x40290000), (1, 0)) and kind not in (0, 3, 0xFFFFFFFF, 5):
                    continue
                vectors.append(run(0x0067E0B0, 642, regions, cue_stubs(rets), rets=rets, stack=[kind, 0x12340002]))
    vectors.append(run(0x0067E0B0, 642, [image(CUE_TABLE, CUE_SIZE), (CUE_GLOBAL, dword(0x40310000))], cue_stubs({0x0068D5A8: [0]}), rets={0x0068D5A8: [0]},
                       stack=[2, 3]))
    return vectors


def cue_stubs(rets):
    """Every callee of the cue spawner outside the range."""
    return [Stub(0x0068D5A8, args=1, ret=rets.get(0x0068D5A8, [0])), Stub(0x006854A8, regs=("ecx",), args=1, pop=4), Stub(0x0050B510, args=2, deref=[(0, 12)]),
            Stub(0x004D4288, args=1), Stub(0x005CABA4, args=1, ret=rets.get(0x005CABA4, [0])), Stub(0x006830E0, regs=("ecx",), args=3, pop=12)]


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0067D87C_weaving_bolt_lifecycle.json", bolt_lifecycle_vectors())
    write("0067DA44_weaving_bolt_update.json", bolt_update_vectors())
    write("0067DD48_lock_marker_owner.json", tuning_vectors() + owner_vectors() + pair_list_vectors())
    write("0067E01C_lock_marker_table.json", table_vectors() + cue_vectors())
