"""Batch 251, tag ds: 0x00690674, the loop that applies the control record at 0x00A94290 to the twelve player slots.

Every callee is a logging stub. The slot-object getter 0x0069792C is a stub whose return is looked up by its index
argument (its 16 values are kept as ret0069792C), since the function calls it up to 22 times per player. The objects'
virtual functions are stubs at fake addresses held by a fake vtable. The x87 control word is the 53-bit one the
original runs with. Every float vector stays on quiet NaNs.
"""

import random
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NINF = 0xFF800000
PLAYER = 0x40100000
OBJECT = 0x40300000
VTABLE = 0x40400000
TARGET = 0x40500000
TARGET_B = 0x40510000
HOLDER = 0x40520000
SLOT_RECORDS = 0x40600000
FUNCTIONS = 0x40F00000
GLOBALS = 0x00A94254
SLOT_GETTER = 0x0069792C

# Player ranges the function touches (offset, length); a negative object index writes below +0xDF8.
PLAYER_RANGES = [(0, 0x40), (0x250, 0x140), (0x45C, 8), (0x770, 4), (0x82C, 4), (0x8FC, 4), (0xBF8, 0x408)]
OBJECT_RANGES = [(0, 4), (0xDC, 0x18)]

GETTERS = [0x006A8EB0, 0x006A8EBC, 0x006A8ECC, 0x006A8EDC, 0x006A8EEC, 0x006A92C4, 0x006A8EFC, 0x006A8F0C, 0x006A8F1C,
           0x006A8F3C, 0x006A8F4C, 0x006A8F5C, 0x006A8F6C, 0x006A8FB0, 0x006A8FE0, 0x006A9020, 0x006A9068]


class IndexedStub(Stub):
    """A stub whose eax is its return dword at the index of its first stack argument (0..12 here), not at its call count."""

    def code(self, page):
        body = bytearray(super().code(page))
        table, counter = page + 0x380, page + 0x3C0
        old = b"\x8b\x15" + struct.pack("<I", counter) + b"\x8b\x04\x95" + struct.pack("<I", table)
        new = b"\x8b\x44\x24\x04\x8b\x04\x85" + struct.pack("<I", table)
        at = body.find(old)
        if at < 0:
            raise ValueError("stub layout changed")
        body[at: at + len(old)] = new.ljust(len(old), b"\x90")
        return bytes(body)


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A body of size bytes with (offset: value) cells; ("h", v) is a word, ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def pieces(base, data, ranges):
    """The regions of data at base that the function may touch."""
    return [(base + offset, data[offset: offset + length]) for offset, length in ranges]


def stubs(rets):
    """Every callee; rets maps the ident to its return list."""
    def ret(ident):
        return rets.get(ident, [0])

    result = [Stub(0x006A91F4, regs=("ecx",))]
    result += [Stub(ident, regs=("ecx",), ret=ret(ident)) for ident in GETTERS]
    result += [
        Stub(0x006A9284, regs=("ecx",), args=1, pop=4, ret=ret(0x006A9284)),
        IndexedStub(SLOT_GETTER, regs=("ecx",), args=1, pop=4, ret=ret(SLOT_GETTER)),
        Stub(0x006A5998, regs=("ecx",), args=2, pop=8), Stub(0x006A5D34, regs=("ecx",), args=3, pop=12),
        Stub(0x005C4214, regs=("ecx",), args=2, pop=8, ret=ret(0x005C4214)), Stub(0x00691468, regs=("ecx",), ret=ret(0x00691468)),
        Stub(0x007AA4C8, regs=("ecx",), args=1, pop=4), Stub(0x008173B4, regs=("ecx",), ret=ret(0x008173B4)),
        Stub(0x005C42F4, regs=("ecx",)), Stub(0x00770B58, regs=("ecx",), args=1, pop=4), Stub(0x00775270, regs=("ecx",)),
        Stub(0x007776F8, regs=("ecx",)), Stub(0x00690D7C, regs=("ecx",), args=1, pop=4), Stub(0x006ACE3C, regs=("ecx",), args=1, pop=4),
        Stub(0x006ACF78, regs=("ecx",), args=1, pop=4), Stub(0x006AD080, regs=("ecx",), args=1, pop=4),
        Stub(0x00697944, regs=("ecx",), args=1, pop=4), Stub(0x006989A0, regs=("ecx",), args=2, pop=8), Stub(0x0068FDA4, regs=("ecx",)),
        Stub(0x006AA0F8, regs=("ecx",), args=1, pop=4),
        Stub(FUNCTIONS + 0x440, regs=("ecx",), args=1, pop=4), Stub(FUNCTIONS + 0x480, regs=("ecx",)), Stub(FUNCTIONS + 0x4C0, regs=("ecx",)),
        Stub(FUNCTIONS + 0x7C0, regs=("ecx",), ret=ret(FUNCTIONS + 0x7C0)), Stub(FUNCTIONS + 0xE40, regs=("ecx",)),
    ]
    return result


def player_cells(rng, kind=None, flags328=None, floats=None, scales=None):
    """A player's cells with random fill for the values the function moves."""
    cells = {0: VTABLE, 0x30: rng.getrandbits(32), 0x328: flags328 if flags328 is not None else rng.choice([0, 2, 0xFFFFFFFD, 0xFFFFFFFF]),
             0x32C: ("h", kind if kind is not None else rng.choice([0, 1, 2, 3, 0xFFFF])), 0x334: ("h", rng.getrandbits(16)),
             0x336: ("h", rng.getrandbits(16)), 0x33C: rng.getrandbits(32), 0x45C: TARGET, 0x2B4: TARGET_B, 0xDF4: HOLDER,
             0x770: 0x11111111, 0x8FC: 0x22222222, 0x82C: 0x33333333}
    values = floats or [rng.uniform(-300.0, 300.0) for _ in range(4)]
    for offset, value in zip((0x260, 0x26C, 0x278, 0x284), values):
        cells[offset] = value
    words = scales or [rng.choice([0, 1, -1, 7, 182, -182, 0x7FFF, -0x8000, rng.randint(-2000, 2000)]) for _ in range(4)]
    for offset, value in zip((0x2C8, 0x2C4, 0x2C6, 0x2CA), words):
        cells[offset] = ("h", value)
    for offset in (0x2CC, 0x2CE, 0x2D0, 0x2D2):
        cells[offset] = ("h", rng.getrandbits(16))
    for k in range(13):
        cells[0xDF8 + 4 * k] = OBJECT + 0x1000 * k + 0x80
    return cells


def run(players, rets, objects=None, slot_index=0, globals_seed=0x5A):
    """One scenario: players maps a table index to (address, cells); objects maps a slot index to its cells."""
    regions = []
    table = [0] * 12
    for index, (address, cells) in players.items():
        table[index] = address
        regions += pieces(address, blob(0x1000, cells), PLAYER_RANGES)
    data = bytearray(blob(0x70, None, globals_seed))
    for index, address in enumerate(table):
        struct.pack_into("<I", data, 4 * index, address)
    regions.append((GLOBALS, bytes(data)))
    regions.append((0x00A94AF0, struct.pack("<I", SLOT_RECORDS + slot_index)))
    regions.append((TARGET, blob(0x40, {0x1C: 0x80000001})))
    regions.append((TARGET_B, blob(0x40, {0x20: 0x12345678})))
    regions.append((VTABLE, blob(0x100, {0x44: FUNCTIONS + 0x440, 0x48: FUNCTIONS + 0x480, 0x4C: FUNCTIONS + 0x4C0, 0x7C: FUNCTIONS + 0x7C0,
                                         0xE4: FUNCTIONS + 0xE40})))
    slots = [0] * 16
    for k, cells in (objects or {}).items():
        slots[k] = OBJECT + 0x1000 * k
        full = {0: VTABLE}
        full.update(cells)
        regions += pieces(slots[k], blob(0x100, full), OBJECT_RANGES)
    rets = dict(rets)
    rets[SLOT_GETTER] = slots
    stub_list = stubs(rets)
    extra = {}
    for stub in stub_list:
        if stub.ident in rets:
            extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], 0x00690674, 1797, regions, stub_list, registers=dict(FPU), **extra)


IMAGE = {}


def objects_for(rng, present=None, f2=None, f3=None):
    """Slot objects for a random subset of the 13 slots (slot 6 always present unless present says otherwise)."""
    keys = present if present is not None else sorted({6} | set(rng.sample(range(13), rng.randint(0, 4))))
    result = {}
    for k in keys:
        result[k] = {0xDC: rng.choice([0, 4, 8, 0xC, 0xFFFFFFFF, 0xFFFFFFF3]), 0xF2: ("b", rng.choice([0, 1, 1, 2])), 0xF3: ("b", rng.choice([0, 1, 1, 0x81]))}
        if k == 6:
            if f2 is not None:
                result[k][0xF2] = ("b", f2)
            if f3 is not None:
                result[k][0xF3] = ("b", f3)
    return result


def random_rets(rng, players):
    """Random getter returns for the given number of players."""
    def pick(*choices):
        return [rng.choice(choices) for _ in range(players)]

    return {
        0x006A8EB0: [1] * players, 0x006A8EBC: pick(0, 1, 2, 3, 0x101, 0x202), 0x006A8ECC: pick(0, 1, 2, 3, 4, 0xFF, 0x103),
        0x006A8EDC: pick(0, 1, 2, 0x301), 0x006A8EEC: pick(0, 1, 2, 3, 0x102), 0x006A92C4: pick(0, 1, 2, 0x101),
        0x006A8EFC: pick(0, 1, 2, 3, 0x502), 0x006A8F0C: pick(0, 1, 2, 0x701), 0x006A8F1C: pick(0, 1, 2, 0x301),
        0x006A8F3C: pick(0, 1, 2, 0x401), 0x006A8F4C: pick(0, 1, 2, 3, 0x100), 0x006A8F5C: pick(0, 1, 2, 0x201),
        0x006A8F6C: pick(0, 1, 2, 0x101), 0x006A8FB0: pick(0, 7, 99, 0xFF, 0x1234), 0x006A8FE0: pick(0, 5, 0x1D, 0x12345634),
        0x006A9020: pick(0, 5, 0x7FFF, 0x8000, 0xFFFFFFFF, 0x12348001), 0x006A9068: pick(0, 50, 99, 0xFFFFFFFF),
        0x006A9284: [rng.choice([0, 3, 20, 0xFFFFFFFF, 0x1234]) for _ in range(16)],
        0x005C4214: pick(0, 0, 0, 1, 0x100), 0x00691468: pick(0, 5, 0xFFFFFFFF),
        0x008173B4: [rng.choice([0, 1, 1, 0x100]) for _ in range(16)],
        FUNCTIONS + 0x7C0: pick(0, 2, 6, 12, 0x105, 0xFE, 0xFF, 0x80, 0xFFFFFF09),
    }


def restore_vectors():
    """0x00690674: the twelve-slot loop."""
    rng = random.Random(0x690674)
    vectors = []
    # No players at all, then a mode byte other than 1 at the first present player (the second is never reached).
    vectors.append(run({}, {}))
    for mode in (0, 2, 0x100):
        vectors.append(run({2: (PLAYER, player_cells(rng)), 7: (PLAYER + 0x10000, player_cells(rng))}, {0x006A8EB0: [mode]}))
    # One player, every byte return zero, slot 6 null.
    vectors.append(run({0: (PLAYER, player_cells(rng, kind=0))}, {0x006A8EB0: [1]}))
    # Each record byte that gates something, set alone.
    singles = [(0x006A8ECC, 1), (0x006A8ECC, 3), (0x006A8ECC, 4), (0x006A8EDC, 1), (0x006A8EEC, 2), (0x006A8EEC, 3), (0x006A92C4, 1),
               (0x006A8EFC, 2), (0x006A8F0C, 1), (0x006A8EBC, 1), (0x006A8EBC, 2), (0x006A8F1C, 1), (0x006A8F3C, 1), (0x006A8F4C, 1),
               (0x006A8F5C, 1), (0x006A8F6C, 1)]
    for ident, value in singles:
        for kind in (1, 3):
            rets = {0x006A8EB0: [1], ident: [value], 0x006A8FB0: [0x1263], 0x006A8FE0: [0xABCD1E], 0x006A9020: [0x8001],
                    0x006A9068: [0x63], 0x006A9284: [0, 5, 20, 0xFFFFFFFF]}
            vectors.append(run({1: (PLAYER, player_cells(rng, kind=kind))}, rets))
    # Slot objects: probe nonzero, then the replace path with every f2/f3 combination and object index.
    vectors.append(run({0: (PLAYER, player_cells(rng))}, {0x006A8EB0: [1], 0x005C4214: [1]}, objects_for(rng)))
    for f2, f3 in ((1, 1), (1, 0), (0, 1), (2, 1)):
        for index in (2, 0x80, 0xFE, 0x10C):
            rets = {0x006A8EB0: [1], FUNCTIONS + 0x7C0: [index], 0x00691468: [0x1F], 0x008173B4: [1, 0, 1, 1, 0x100, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1]}
            vectors.append(run({0: (PLAYER, player_cells(rng, flags328=rng.choice([0, 2])))}, rets,
                               objects_for(rng, present=[0, 3, 5, 6, 9, 10, 12], f2=f2, f3=f3)))
    vectors.append(run({0: (PLAYER, player_cells(rng, flags328=2))}, {0x006A8EB0: [1], FUNCTIONS + 0x7C0: [6]},
                       objects_for(rng, present=[6], f2=1, f3=1)))
    vectors.append(run({0: (PLAYER, player_cells(rng))}, {0x006A8EB0: [1], FUNCTIONS + 0x7C0: [11]},
                       objects_for(rng, present=list(range(13)), f2=1, f3=1)))
    # Float edges: quiet NaN, infinities, overflow past the 32-bit range, negative zero, small fractions.
    edges = [
        ([NAN, 1.5, -2.5, 3.75], [3, 3, 3, 3]),
        ([INF, NINF, 0.0, -0.0], [0, 1, -1, 0]),
        ([1e10, -1e10, 3e9, -3e9], [1, 1, 1, 1]),
        ([0.999, -0.999, 1.0, -1.0], [-0x8000, 0x7FFF, -0x8000, 0x7FFF]),
        ([65535.0, -65537.5, 70000.25, -0.5], [0x7FFF, -0x8000, 2, -3]),
        ([-0.0, NAN, INF, 2.5e-40], [0, 5, 0, -7]),
    ]
    for floats, scales in edges:
        vectors.append(run({4: (PLAYER, player_cells(rng, floats=floats, scales=scales))}, {0x006A8EB0: [1]}))
    return vectors


def mixed_vectors():
    """0x00690674: several players with random record bytes and objects, gaps in the table and the slot record offset."""
    rng = random.Random(0x690675)
    vectors = []
    for count in range(24):
        n = rng.randint(1, 3)
        indexes = sorted(rng.sample(range(12), n))
        players = {index: (PLAYER + 0x10000 * i, player_cells(rng)) for i, index in enumerate(indexes)}
        rets = random_rets(rng, n)
        if count % 6 == 5:
            rets[0x006A8EB0] = [1] * (n - 1) + [0]
        vectors.append(run(players, rets, objects_for(rng), slot_index=rng.choice([0, 0x20])))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00690674_player_slot_state_restore.json", restore_vectors())
    write("00690674_player_slot_state_restore_mixed.json", mixed_vectors())
