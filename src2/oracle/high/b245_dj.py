"""Batch 245, tag dj: 0x00687EF8..0x00688CC4, the player object (vtable 0xB39460) rebuild, per-frame update and its position, reset and flag steps.

Callees outside the listed functions are logging stubs, the ported ones in the range (0x00688B34, 0x00688B44, 0x00688B8C, 0x00688BAC, 0x00688BC0) included.
The register-convention callees 0x00688EF1 and 0x0068D5AC log their eax through a code cave that pushes it (the callee ignores the pushed word).
Every stub's return list is kept in the vector under "rets". The x87 control word is the 53-bit one the original runs with, vectors use quiet NaNs only.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
NAN2 = 0x7FC12345
INF = 0x7F800000
NINF = 0xFF800000
NZERO = 0x80000000
DENORM = 0x00000001

OBJ = 0x40200000
REC = 0x40300000
START = 0x40320000
LIST = 0x40400000
NODES = [0x40410000, 0x40420000, 0x40430000, 0x40440000]
PLAYER = 0x40600000
MARKER = 0x40610000
EFFECT = 0x40620000
SEND = 0x40630000

G_MODE = 0xAAFDB8
G_SUPPRESS = 0xA95624
G_LOCAL = 0xA9C4F4
G_EFFECT_PARENT = 0xACA350
G_MARKER_PARENT = 0xACA378
G_PLAYER_PARENT = 0xACA374
G_LIST = 0xACA348
G_MATCH = 0x9C8840
G_CONST = 0x93C7AC
G_AREA = 0xAAFCA0
G_FLAG = 0xA94248
G_SLOTS = 0xA94254
G_RECORDS = 0xA94AF0
SAVED = 0xA94140
SAVED_SIZE = 0x40
CAVE_EF1 = 0x41200000
CAVE_68D5AC = 0x41200100


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None):
    """A region body of size bytes with a varied fill and (offset: value) cells; ("h", v) is a word, ("b", v) a byte."""
    data = bytearray(((i * 31 + 7) & 0xFF) for i in range(size))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def glob(address, value):
    """A one-dword global region."""
    return (address, dword(fb(value)))


def cave(call_site, callee, cave_address):
    """Patches that route the call at call_site through a cave pushing eax as the callee's only stack argument."""
    body = b"\x50" + b"\xe8" + struct.pack("<i", callee - (cave_address + 6)) + b"\x83\xc4\x04\xc3"
    return [(call_site, b"\xe8" + struct.pack("<i", cave_address - (call_site + 5))), (cave_address, body)]


def stubs():
    """Every callee outside the ported functions."""
    return [Stub(0x005CABA4, args=1), Stub(0x006862E8, regs=("ecx",), args=4, pop=16), Stub(0x00718108, args=1),
            Stub(0x007BA40C, regs=("ecx",)), Stub(0x007B4C1C, regs=("ecx",)), Stub(0x007A9FC4, regs=("ecx",)), Stub(0x00770A68, regs=("ecx",)),
            Stub(0x00687684, regs=("ecx",)), Stub(0x00688B34), Stub(0x00688B44, regs=("ecx",)),
            Stub(0x00688CC4, regs=("ecx",)), Stub(0x00688D18, regs=("ecx",)), Stub(0x00688D28, regs=("ecx",)), Stub(0x00688D60, regs=("ecx",)),
            Stub(0x00688F70, regs=("ecx",)), Stub(0x00688FA0, regs=("ecx",)), Stub(0x00688FD0, regs=("ecx",)),
            Stub(0x00695388, regs=("ecx",)), Stub(0x00695420, regs=("ecx",)), Stub(0x0069D554, regs=("ecx",)),
            Stub(0x006AC7A4, args=1), Stub(0x006AC7C4, args=1), Stub(0x00688EF1, regs=("ecx", "edx"), args=1, deref=[("edx", 12)]),
            Stub(0x006427E8, args=1), Stub(0x006CECB4, regs=("ecx",), args=2, pop=8),
            Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 0x14)]), Stub(0x008004FC, regs=("ecx",), deref=[("ecx", 8)]),
            Stub(0x006A2EBC, regs=("ecx",)), Stub(0x006982EC, regs=("ecx",)),
            Stub(0x00697F48, regs=("ecx",)), Stub(0x007A61A4), Stub(0x006E9630, args=2), Stub(0x0077A1F4, regs=("ecx",)),
            Stub(0x006981D0, regs=("ecx",), args=1, pop=4), Stub(0x006DC358), Stub(0x004D2FB4, args=2), Stub(0x007BA9D8, regs=("ecx",)),
            Stub(0x0068D5AC, args=1), Stub(0x00815648, regs=("ecx",)), Stub(0x006AC820, args=1), Stub(0x006AC838, args=1),
            Stub(0x00698588, regs=("ecx",), args=2, pop=8), Stub(0x006BB450, args=2), Stub(0x00807AC0),
            Stub(0x00687C48), Stub(0x00688B8C), Stub(0x00807DB8), Stub(0x00807D60),
            Stub(0x00688BAC, regs=("ecx",)), Stub(0x00688BC0, regs=("ecx",)),
            Stub(0x40E00100, regs=("ecx",), args=1), Stub(0x40E00200, regs=("ecx",))]


def run(entry, size, regions, rets=None, ecx=OBJ, stack=(), patches=None, stores=None):
    """One scenario; every stub's return list is kept for the replay (stores: {ident: [(address, value)]} the stub writes)."""
    rets = rets or {}
    extra = {"rets": {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in rets.items()}}
    if stores:
        extra["stores"] = {"%08X" % ident: [[address, value] for address, value in pairs] for ident, pairs in stores.items()}
    stub_list = stubs()
    for stub in stub_list:
        if stub.ident in rets:
            stub.ret = list(rets[stub.ident])
        if stores and stub.ident in stores:
            stub.stores = list(stores[stub.ident])
    all_patches = cave(0x00688200, 0x00688EF1, CAVE_EF1) + cave(0x00688703, 0x0068D5AC, CAVE_68D5AC) + (patches or [])
    return scenario(IMAGE["read"], entry, size, regions, stub_list, ecx=ecx, stack=stack, registers=dict(FPU), patches=all_patches, **extra)


IMAGE = {}

TRIPLES = [(1.5, 2.5, -3.5), (0.0, NZERO, DENORM), (NAN, INF, NINF), (-123456.75, 0.001953125, 1.0e30), (NAN2, DENORM, 3.0e-39), (1.0e38, -1.0e-38, 0.5)]


# ---- 0x00687EF8: the rebuild ----

def rebuild_vectors():
    """0x00687EF8: delete the old objects, build the new ones from the slot records and update them once."""
    vectors = []
    old_vt, new_vt = 0x40500000, 0x40510000

    def case(slots, flag, extra_ret=None, vt_shift=0):
        regions = [glob(G_FLAG, flag), (G_SLOTS, dword(0) * 12), glob(G_RECORDS, 0x40800000), glob(G_PLAYER_PARENT, 0x40990000),
                   (old_vt, dword(0x40E00100) + bytes(12)), (new_vt, bytes(0x18) + dword(0x40E00200))]
        slot_table = bytearray(48)
        created = []
        for slot in slots:
            old = 0x40700000 + 0x1000 * slot
            new = 0x40900000 + 0x1000 * slot
            struct.pack_into("<I", slot_table, 4 * slot, old)
            regions.append((old, dword(old_vt) + bytes(0x3C)))
            regions.append((new, dword(new_vt + vt_shift) + bytes(0x3C)))
            regions.append((new + 0x41C, bytes(0x10)))
            regions.append((new + 0xEB0, bytes(0x10)))
            entry = 0x40800000 + 0x4F8 * slot
            regions.append((entry, blob(0x10, {0: 0xAA000000 + slot, 4: 0xBB000000 + slot, 8: 0xCC000000 + slot})))
            regions.append((entry + 0x4EC, blob(0xC, {0: 0x11000000 + slot, 4: 0x22000000 + slot, 8: 0x33000000 + slot})))
            created.append(new)
        regions[1] = (G_SLOTS, bytes(slot_table))
        rets = {0x005CABA4: created or [0]}
        return run(0x00687EF8, 468, regions, rets)

    vectors.append(case([], 0))
    vectors.append(case([], 0xFFFFFFFF))
    for flag in (0, 1, 0x80000002, 0xFFFFFFFE):
        vectors.append(case([0], flag))
    for slot in (1, 5, 11):
        vectors.append(case([slot], 0x10))
    vectors.append(case([2, 7], 3))
    vectors.append(case([0, 3, 4, 11], 0))
    vectors.append(case(list(range(12)), 1))
    return vectors


# ---- 0x0068839C: the reset ----

def reset_vectors():
    """0x0068839C: the reset of the scroll, scale, counter and flag words."""
    vectors = []
    for flags in (0, 0xFFFFFFFF, 0x00000283, 0xFFFFFD7C, 0x80000000, 0x12345678):
        for word92c in (0, 0xFFFFFFFF, 0x2, 0x5):
            regions = [(OBJ, blob(0x930, {0x33C: flags, 0x92C: word92c}))]
            vectors.append(run(0x0068839C, 272, regions))
    return vectors


# ---- 0x006884AC: the position update ----

def globals_for_position(mode, local=PLAYER, marker_parent=0x40990010, spawn_list=LIST, match=0x1234, constant=2.75, suppress=0):
    """The globals the position update reads."""
    return [glob(G_MODE, mode), glob(G_SUPPRESS, suppress), glob(G_LOCAL, local), glob(G_MARKER_PARENT, marker_parent), glob(G_LIST, spawn_list),
            glob(G_MATCH, match), glob(G_CONST, constant), (SAVED, blob(SAVED_SIZE))]


def position_case(cells, mode=0, rets=None, regions=(), stores=None, saved=None, size=0x820, **global_args):
    """One position update run: an object, the globals, extra regions and the stub returns."""
    regions = list(regions)
    global_regions = globals_for_position(mode, **global_args)
    if saved is not None:
        global_regions[-1] = (SAVED, saved)
    base = {0x1C: ("h", 2), 0x32C: ("h", 0), 0x33C: 0, 0x38: 1.5, 0x3C: 2.5, 0x40: -3.5, 0x3D4: 0xFFFFFFFF, 0x60: 0x1234}
    base.update(cells)
    return run(0x006884AC, 1377, [(OBJ, blob(size, base))] + global_regions + regions, rets or {}, stores=stores)


def saved_table(index, flag, heading, x, y, z):
    """The saved start positions region with the given entry set."""
    data = bytearray(blob(SAVED_SIZE))
    struct.pack_into("<5I", data, 20 * index, flag, heading, fb(x), fb(y), fb(z))
    return bytes(data)


def spawn_regions(nodes, head=True):
    """The spawn list object and its nodes: nodes is a list of dicts (match, id, key, x, y, z, heading)."""
    regions = [(LIST, blob(0x40, {0x18: NODES[0] if nodes and head else 0}))]
    for index, node in enumerate(nodes):
        following = NODES[index + 1] if index + 1 < len(nodes) else 0
        regions.append((NODES[index], blob(0x90, {0x04: node["match"], 0x10: following, 0x38: node["x"], 0x3C: node["y"], 0x40: node["z"], 0x60: node["heading"],
                                                  0x68: node["id"], 0x84: node["key"]})))
    return regions


def position_vectors():
    """0x006884AC: every branch of the position update."""
    vectors = []
    # the object's own position (state 2), every mode, with the tails
    for index, mode in enumerate((0, 1, 2, 0xFFFFFFFF, 7, 0x80000000)):
        x, y, z = TRIPLES[index]
        vectors.append(position_case({0x32C: ("h", 2), 0x38: x, 0x3C: y, 0x40: z}, mode, {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [0]}))
    vectors.append(position_case({0x32C: ("h", 2)}, 0, {0x007A61A4: [0], 0x006DC358: [1]}))
    vectors.append(position_case({0x32C: ("h", 2)}, 1, {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [1]}))
    vectors.append(position_case({0x32C: ("h", 2)}, 1, {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [1], 0x0068D5AC: [PLAYER]}, [(PLAYER, bytes(0x20))]))
    vectors.append(position_case({0x32C: ("h", 2)}, 1, {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [1], 0x0068D5AC: [0]}, local=3))
    vectors.append(position_case({0x32C: ("h", 2)}, 1, {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [5], 0x0068D5AC: [0x40640000]}, local=0xFFFFFFFF))
    # the start position found: every mode (the position trail pairs are written outside 0..1)
    for index, mode in enumerate((0xFFFFFFFF, 0, 1, 2, 5)):
        x, y, z = TRIPLES[(index + 1) % len(TRIPLES)]
        record = (REC, blob(0x20, {0: x, 4: y, 8: z}))
        for state in (0, 1) if index < 2 else (3,):
            rets = {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [1 if state == 1 else 0], 0x006E9630: [REC]}
            vectors.append(position_case({0x32C: ("h", state)}, mode, rets, [record]))
    vectors.append(position_case({0x32C: ("h", 0xFFFF)}, 0xFFFFFFFF, {0x007A61A4: [3], 0x006DC358: [0], 0x007BA9D8: [0], 0x006E9630: [REC]}, [(REC, blob(0x20, {0: 0.125, 4: 0.25, 8: 0.5}))]))
    # no start position: the saved one
    for state, flag in ((0, 1), (1, 1), (0, 0), (0, 2), (1, 0xFFFFFFFF)):
        x, y, z = TRIPLES[state + flag % 3]
        saved = saved_table(2, flag, 0x5A5A, x, y, z)
        rets = {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [0], 0x006E9630: [0]}
        vectors.append(position_case({0x32C: ("h", state)}, 1, rets, spawn_regions([]), saved=saved))
    # the stub moves the player to state 2 before the saved-position test
    saved = saved_table(2, 1, 0x7777, 5.0, 6.0, 7.0)
    vectors.append(position_case({0x32C: ("h", 1)}, 1, {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [0], 0x006E9630: [0]}, spawn_regions([]), saved=saved,
                                 stores={0x006E9630: [(OBJ + 0x32C, 2)]}))
    # the spawn list: key from the session state or from the object, matching and not
    node = lambda **kw: {"match": 0x1234, "id": 2.0, "key": 1, "x": 10.0, "y": 11.0, "z": 12.0, "heading": 0x4321, **kw}
    base_rets = {0x007A61A4: [0], 0x006DC358: [0], 0x007BA9D8: [0], 0x006E9630: [0]}
    for session in (0, 1, 2, 3, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        key = 1 if session in (0, 3, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF) else 0
        vectors.append(position_case({0x32C: ("h", 0)}, 1, {**base_rets, 0x00815648: [session]}, spawn_regions([node(key=key)])))
    for key in (0, 1, 5, 0x7FFFFFFF):
        vectors.append(position_case({0x32C: ("h", 0), 0x3D4: key}, 1, base_rets, spawn_regions([node(key=key)])))
        vectors.append(position_case({0x32C: ("h", 0), 0x3D4: key}, 1, base_rets, spawn_regions([node(key=key ^ 1)])))
    vectors.append(position_case({0x32C: ("h", 0)}, 1, {**base_rets, 0x00815648: [1]}, spawn_regions([])))
    vectors.append(position_case({0x32C: ("h", 0)}, 1, {**base_rets, 0x00815648: [1]}, spawn_regions([node(match=0x9999)])))
    vectors.append(position_case({0x32C: ("h", 0)}, 1, {**base_rets, 0x00815648: [1]}, spawn_regions([node(id=3.0)])))
    vectors.append(position_case({0x32C: ("h", 0)}, 1, {**base_rets, 0x00815648: [1]}, spawn_regions([node(match=0x9999), node(id=7.0), node(key=0), node()])))
    vectors.append(position_case({0x32C: ("h", 0)}, 1, {**base_rets, 0x00815648: [1]}, spawn_regions([node(match=0x9999), node(id=7.0), node(key=0), node(x=NAN, y=NZERO, z=INF)])))
    for value in (2.9, 2.0001, 1.9999, -0.0, NAN, 1.0e10, -1.0e10, 2147483648.0, -2147483648.0, INF, DENORM):
        vectors.append(position_case({0x32C: ("h", 0), 0x1C: ("h", 0)}, 1, base_rets, spawn_regions([node(id=value)]), saved=saved_table(2, 0, 0, 0.0, 0.0, 0.0)))
    vectors.append(position_case({0x32C: ("h", 0), 0x1C: ("h", 2)}, 1, base_rets, spawn_regions([node(id=2.9)])))
    # id 0xFFFF reads the saved table far outside its region: supply the entry
    far = SAVED + 20 * 0xFFFF
    vectors.append(position_case({0x32C: ("h", 0), 0x1C: ("h", 0xFFFF)}, 1, {**base_rets, 0x007A61A4: [0]},
                                 spawn_regions([node(id=65535.0)]) + [(far, bytes(20))]))
    # the scene mode 0xA branches
    ten = {0x007A61A4: [0xA]}
    for state in (2, 1):
        vectors.append(position_case({0x32C: ("h", state)}, 1, {**ten, 0x006DC358: [1, 0], 0x006E9630: [REC]}, [(REC, blob(0x20, {0: 7.0, 4: 8.0, 8: 9.0}))]))
    for state in (0, 2, 3):
        vectors.append(position_case({0x32C: ("h", state)}, 1, {**ten, 0x006DC358: [0, 0], 0x006E9630: [REC]}, [(REC, blob(0x20, {0: 7.0, 4: 8.0, 8: 9.0}))]))
    record = [(REC, blob(0x20, {0: 7.0, 4: 8.0, 8: 9.0}))]
    # state 1: the pad test blocks it, the flag bit is set, the operation mode is outside category 13
    vectors.append(position_case({0x32C: ("h", 1)}, 1, {**ten, 0x006DC358: [0, 0], 0x006E9630: [REC], 0x007BA9D8: [0]}, record, suppress=1))
    vectors.append(position_case({0x32C: ("h", 1)}, 1, {**ten, 0x006DC358: [0, 0], 0x006E9630: [REC], 0x006BB450: [0, 0, 1, 0]}, record, suppress=0))
    vectors.append(position_case({0x32C: ("h", 1), 0x33C: 0x100000}, 1, {**ten, 0x006DC358: [0, 0], 0x006E9630: [REC], 0x006BB450: [0]}, record))
    vectors.append(position_case({0x32C: ("h", 1)}, 2, {**ten, 0x006DC358: [0, 0], 0x006E9630: [REC], 0x006BB450: [0], 0x00688B34: [0]}, record))
    vectors.append(position_case({0x32C: ("h", 1)}, 0, {**ten, 0x006DC358: [0, 0], 0x006E9630: [REC], 0x006BB450: [0], 0x00688B34: [0]}, record))
    vectors.append(position_case({0x32C: ("h", 1)}, 3, {**ten, 0x006DC358: [0, 0], 0x006E9630: [REC], 0x00688B34: [0]}, record))
    # state 1: the mode's start position (the heavy path)
    start = [(START, blob(0x20, {0: -4.5, 4: 6.25, 8: 100.0})), (MARKER, bytes(0x30))]
    heavy_rets = {**ten, 0x006DC358: [0, 0], 0x006BB450: [0], 0x00688B34: [1], 0x006AC820: [START], 0x006AC838: [0xBEEF], 0x005CABA4: [MARKER], 0x007BA9D8: [0]}
    for flags in (0, 0x1, 0xFFEFFFFF & 0x000FFFFF):
        vectors.append(position_case({0x32C: ("h", 1), 0x33C: flags}, 1, heavy_rets, start))
    vectors.append(position_case({0x32C: ("h", 1)}, 1, {**heavy_rets, 0x005CABA4: [0]}, start))
    vectors.append(position_case({0x32C: ("h", 1)}, 1, heavy_rets, start, stores={0x006AC838: [(OBJ + 0x32C, 2)]}))
    vectors.append(position_case({0x32C: ("h", 1)}, 1, {**heavy_rets, 0x006DC358: [0, 1]}, start))
    vectors.append(position_case({0x32C: ("h", 1)}, 1, {**heavy_rets, 0x006DC358: [0, 0], 0x007BA9D8: [1]}, start))
    vectors.append(position_case({0x32C: ("h", 1)}, 1, heavy_rets, [(START, blob(0x20, {0: NAN, 4: NZERO, 8: INF})), (MARKER, bytes(0x30))]))
    return vectors


# ---- 0x00688A10 and the smaller flag functions ----

def pad_vectors():
    """0x00688A10: whether the lock buttons block the player."""
    vectors = []
    for mode in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 7):
        for suppress in (0, 1, 2):
            for pads in ([0, 0, 0, 0], [1, 0, 0, 0], [0, 7, 0, 0], [0, 0, 0xFFFFFFFF, 0], [0, 0, 0, 1]):
                if suppress == 2 and pads != [0, 0, 0, 0]:
                    continue
                regions = [glob(G_MODE, mode), glob(G_SUPPRESS, suppress)]
                vectors.append(run(0x00688A10, 289, regions, {0x006BB450: pads}))
    return vectors


def lock_ban_vectors():
    """0x00688B4C: the lock-ban flag evaluation."""
    vectors = []
    for battle in (0, 1):
        for lobby in (0, 1):
            for category in (0, 1):
                for gameplay in (0, 1):
                    rets = {0x00687C48: [battle], 0x00688B8C: [lobby], 0x00807DB8: [category], 0x00807D60: [gameplay]}
                    vectors.append(run(0x00688B4C, 64, [(OBJ, blob(0x40))], rets))
    for value in (2, 0xFFFFFFFF):
        vectors.append(run(0x00688B4C, 64, [(OBJ, blob(0x40))], {0x00687C48: [value], 0x00688B8C: [0], 0x00807DB8: [0], 0x00807D60: [1]}))
        vectors.append(run(0x00688B4C, 64, [(OBJ, blob(0x40))], {0x00687C48: [0], 0x00688B8C: [0], 0x00807DB8: [0], 0x00807D60: [value]}))
    return vectors


def small_flag_vectors():
    """0x00688BD4, 0x00688C08, 0x00688C58, 0x00688C68 and 0x00688C74."""
    vectors = []
    for flags in (0, 0xFFFFFFFF, 0x20000, 0xFFFDFFFF, 0x12345678):
        for gameplay in (0, 1, 7):
            vectors.append(run(0x00688BD4, 50, [(OBJ, blob(0x340, {0x33C: flags}))], {0x00807D60: [gameplay]}))
    for area in (0, 5, 0xFFFFFFFF):
        vectors.append(run(0x00688C58, 16, [(OBJ, blob(0x400))], {0x00807AC0: [area]}))
    for value in (0, 7, 0x80000001):
        vectors.append(run(0x00688C68, 12, [(OBJ, blob(0x400)), glob(G_AREA, value)]))
    for flags in (0, 0xFFFFFFFF, 0x400000):
        for state in (0, 1, 2, 3, 0xFFFF):
            vectors.append(run(0x00688C74, 80, [(OBJ, blob(0x400, {0x33C: flags, 0x32C: ("h", state), 0x1C: ("h", 9), 0x3F0: 0xCAFE0001}))], {0x008004FC: [0]}))
    for state in (2, 1, 0):
        for scene, local in ((0xB, 1), (0xB, 0), (0xA, 1), (0, 0), (0xFFFFFFFF, 1), (0xB, 7)):
            for flags in (0xFFBFFFFF, 0x400000, 0):
                if state == 2 and (scene, local) != (0xB, 1):
                    continue
                regions = [(OBJ, blob(0x400, {0x33C: flags, 0x32C: ("h", state), 0x1C: ("h", 3), 0x3F0: 0x5511})), glob(G_AREA, 0x6677)]
                vectors.append(run(0x00688C08, 78, regions, {0x00807AC0: [0x44], 0x007A61A4: [scene], 0x007BA9D8: [local]}))
    for state in (2, 1):
        vectors.append(run(0x00688C08, 78, [(OBJ, blob(0x400, {0x33C: 0xFFFFFFFF, 0x32C: ("h", state), 0x1C: ("h", 3)})), glob(G_AREA, 0x6666)],
                           {0x00807AC0: [0x77], 0x007A61A4: [0xB], 0x007BA9D8: [1]}))
    return vectors


# ---- 0x006880CC: the per-frame update ----

def update_case(cells, rets, regions=(), mode=0, stores=None, suppress=0):
    """One per-frame update run: an object, the globals and stub returns for the real position, reset and flag steps."""
    base = {0x1C: ("h", 2), 0x32C: ("h", 0), 0x33C: 0, 0x30: 0, 0x334: ("h", 0), 0x3C0: 0, 0x38: 1.5, 0x3C: 2.5, 0x40: -3.5, 0x3D4: 0xFFFFFFFF, 0x60: 0x1234, 0x3F0: 0x7788}
    base.update(cells)
    regions = [(OBJ, blob(0x930, base)), (REC, blob(0x20, {0: 3.5, 4: -1.0, 8: 0.75})), (SEND, blob(0x20, {0: 1.25, 4: 2.25, 8: 3.25}))] + list(regions)
    regions += [glob(G_MODE, mode), glob(G_SUPPRESS, suppress), glob(G_LOCAL, 1), glob(G_MARKER_PARENT, 0x40990010), glob(G_LIST, LIST), glob(G_MATCH, 0x1234), glob(G_CONST, 2.75),
                (SAVED, blob(SAVED_SIZE)), glob(G_EFFECT_PARENT, 0x40990020), glob(G_AREA, 0x4321), (LIST, blob(0x40))]
    defaults = {0x007A61A4: [0, 0], 0x006DC358: [1], 0x006E9630: [REC], 0x007BA9D8: [0], 0x00807D60: [1], 0x006AC7A4: [SEND], 0x006AC7C4: [0x5A5A], 0x00807AC0: [0x66]}
    defaults.update(rets)
    return run(0x006880CC, 720, regions, defaults, stores=stores)


def update_vectors():
    """0x006880CC: the per-frame update, every branch."""
    vectors = []
    # states other than 1 skip the lock handling
    for state in (0, 2, 3, 0xFFFF):
        vectors.append(update_case({0x32C: ("h", state), 0x33C: 0x800}, {}))
    # state 1: the category-13 test, the flag tests, the 0x334 word and the suppress global
    vectors.append(update_case({0x32C: ("h", 1)}, {0x00688B34: [0]}))
    vectors.append(update_case({0x32C: ("h", 1), 0x33C: 0x800}, {0x00688B34: [1]}))
    for flags30, word334 in ((0, 0), (0x800, 5), (0, 5), (0, 0xFFFF), (0x800, 0), (0xFFFFFFFF, 0x7FFF)):
        for suppress in (0, 1):
            vectors.append(update_case({0x32C: ("h", 1), 0x30: flags30, 0x334: ("h", word334), 0x33C: 0x12340000}, {0x00688B34: [1]}, suppress=suppress))
    # the message section: pending 0, 1 and other, the status test, the effect allocation
    sent = {0x00688B34: [0]}
    for pending in (0, 1, 2, 0xFFFFFFFF):
        for status in (0, 1):
            for allocation in (EFFECT, 0):
                if pending != 0 and allocation == 0:
                    continue
                vectors.append(update_case({0x32C: ("h", 1), 0x33C: 0x800, 0x3C0: pending}, {**sent, 0x00695388: [status], 0x005CABA4: [allocation]}, [(EFFECT, bytes(0x40))]))
    # a callee that moves the player to state 2 skips the notice
    vectors.append(update_case({0x32C: ("h", 1), 0x33C: 0x800, 0x3C0: 5}, sent, stores={0x00718108: [(OBJ + 0x32C, 2)]}))
    vectors.append(update_case({0x32C: ("h", 1), 0x33C: 0x800, 0x3C0: 5}, sent, stores={0x00718108: [(OBJ + 0x32C, 3)]}))
    # the real position and flag steps with other scene modes and positions
    vectors.append(update_case({0x32C: ("h", 2), 0x33C: 0xFFFFFFFF, 0x30: 0xFFFFFFFF}, {0x007A61A4: [0, 0xB], 0x006DC358: [1], 0x007BA9D8: [1]}))
    vectors.append(update_case({0x32C: ("h", 0), 0x33C: 0x400000}, {0x007A61A4: [0, 0xB], 0x006DC358: [1], 0x007BA9D8: [1], 0x00807D60: [0]}))
    vectors.append(update_case({0x32C: ("h", 0)}, {0x006DC358: [0], 0x007BA9D8: [1], 0x007A61A4: [0, 0xB]}, mode=0xFFFFFFFF))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00687EF8_player_object_rebuild.json", rebuild_vectors())
    write("0068839C_player_state_reset.json", reset_vectors())
    write("006884AC_player_position_update.json", position_vectors())
    write("00688A10_player_lock_and_flag_steps.json", pad_vectors() + lock_ban_vectors() + small_flag_vectors())
    write("006880CC_player_frame_update.json", update_vectors())
