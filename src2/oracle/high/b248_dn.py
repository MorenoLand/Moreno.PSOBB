"""Batch 248, tag dn: 0x0068AA8C..0x0068CEE8, the player slot command logic and the effects attached to a player.

Three fixtures: the slot command functions (two files) (the lock check, the charge scale, the use checks, the palette slot dispatch, the mode float, the stat block merge, the palette bank bytes and tests) and the
attached effect functions (the effect applications, the hit class and the hit record lookup). Callees outside the range are logging stubs; the functions inside the range run for real, and so does the register
argument stat leaf 0x0068C574 under the stat merge (the logging stub cannot see eax). The register argument slot lookup 0x0068D5AC is stubbed with a stub that moves eax into edx first, so the id is logged
as the edx column. The float returning callees return their listed value in st0. The two float returning entries (0x0068C330 and the stub returns) store st0 at RESULT through a jump patched over their
returns. Every stub's non-zero return list is kept under "retXXXXXXXX" in the vector. The x87 control word is the 53-bit one the original runs with and every float vector uses quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
IMAGE = {}

PLAYER = 0x40100000
BANK = 0x40110000
BANK_HALF = 0x40120000
LISTENER = 0x40130000
LISTENER_VTABLE = 0x40131000
RECORD_BLOCK = 0x40140000
ENTRY = 0x40150000
ENTRY_VTABLE = 0x40151000
PLAYER_VTABLE = 0x40160000
STAT_CURRENT = 0x40170000
STAT_DELTAS = 0x40171000
STAT_LIMITS = 0x40172000
CUBE = 0x40180000
RESULT = 0x40190000
RECORD_SOURCE = 0x401A0000
GLOBALS = 0x0093C744
HIT_RECORD = 0x401B0000
HIT_INNER = 0x401C0000
POSITION = 0x401D0000
SECOND_BANK = 0x401E0000

FN_SLOT_2C = 0x40F20000
FN_SLOT_70 = 0x40F22000
FN_SLOT_3C = 0x40F23000
FN_SLOT_10C_SLOT = 0x40F24000


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


SLOT_PLAYER_PARTS = [(0x00, 0x40), (0x60, 0x8), (0x90, 0x8), (0x2B4, 0x4), (0x320, 0x40), (0x45C, 0x10), (0x4E6, 0x4), (0x8A4, 0x4), (0xDF8, 0x4)]
EFFECT_PLAYER_PARTS = [(0x3C, 0x4), (0x2B4, 0x4), (0x36C, 0x54), (0x448, 0xC)]


def player(cells, parts, base=PLAYER):
    """The player object as a list of small regions (offset ranges in parts); every cell must fall inside a part."""
    regions = []
    for start, size in parts:
        local = {k - start: v for k, v in cells.items() if start <= k < start + size}
        regions.append((base + start, blob(size, local, seed=0x33)))
    placed = sum(1 for k in cells if any(s <= k < s + z for s, z in parts))
    if placed != len(cells):
        raise ValueError("a cell outside the player parts")
    return regions


def words(values, seed=0xEE, size=None):
    """A region body of 16-bit words."""
    data = b"".join(struct.pack("<H", v & 0xFFFF) for v in values)
    return data.ljust(size or len(data), bytes([seed]))


def globals_region(a=360.0, b=32768.0, c=65536.0, threshold=0.1, mode_float=1.5):
    """The floats read from 0x0093C744..0x0093C757: the mode float, the multiplier, the base, the divisor and the threshold."""
    return (GLOBALS, dword(fb(mode_float)) + dword(fb(c)) + dword(fb(a)) + dword(fb(b)) + dword(fb(threshold)))


class EaxStub(Stub):
    """A logging stub for a callee with a register argument in eax: eax moves to edx before the body, so a stub with regs=("edx",) logs it."""

    def code(self, page):
        """The stub body with the move in front (the table stays at +0x380)."""
        full = super().code(page)
        return b"\x89\xc2" + full[:0x380 - 2] + full[0x380:]


# ----------------------------------------------------------------------------------------------------------------------
# The stub tables: ident -> keyword arguments of the logging stub.

SLOT_STUBS = {
    0x00689410: dict(regs=("ecx",)),
    0x0068AABC: dict(regs=("ecx",)),
    0x00807D60: dict(),
    0x008587A5: dict(),
    0x0068A3FC: dict(regs=("ecx",)),
    0x006A9F0C: dict(args=1),
    0x006A9FE8: dict(args=1),
    0x0068AA24: dict(regs=("ecx",)),
    0x0068AA04: dict(regs=("ecx",), args=1, pop=4),
    0x0068AA6C: dict(regs=("ecx",), args=1, pop=4),
    0x00698A08: dict(regs=("ecx",), args=2, pop=8),
    0x006994D4: dict(regs=("ecx",), args=1, pop=4),
    0x0069A088: dict(regs=("ecx",), args=1, pop=4),
    0x0069A8C0: dict(regs=("ecx",), args=1, pop=4),
    0x0068AADC: dict(regs=("ecx",), args=1, pop=4),
    0x006A7C8C: dict(regs=("ecx",), st0=True),
    0x006A7CAC: dict(regs=("ecx",)),
    0x006AA040: dict(args=1),
    FN_SLOT_2C: dict(regs=("ecx",), args=1, pop=4),
    0x007732B8: dict(args=2, pop=8, st0=True),
    0x006AC778: dict(args=1),
    0x006AC420: dict(args=1, st0=True),
    0x006AC434: dict(args=1, st0=True),
    0x00770DA4: dict(regs=("ecx",), args=5, pop=0x14),
    0x00775270: dict(regs=("ecx",)),
    0x007776F8: dict(regs=("ecx",)),
    0x0067E408: dict(),
    0x0077A23C: dict(regs=("ecx",)),
    0x006A979C: dict(regs=("ecx",), deref=[("ecx", 8)]),
    0x006ACFBC: dict(regs=("ecx",), args=1, pop=4),
    0x006AC458: dict(args=1),
    0x0069792C: dict(regs=("ecx",), args=1, pop=4),
    FN_SLOT_70: dict(regs=("ecx",)),
    0x005030BC: dict(args=1, deref=[(0, 12)]),
    0x006893F0: dict(regs=("ecx",), args=1, pop=4),
    0x00689428: dict(regs=("ecx",)),
    0x007A31BC: dict(regs=("ecx",), args=2, pop=8),
    FN_SLOT_3C: dict(regs=("ecx",), args=1, pop=4),
    FN_SLOT_10C_SLOT: dict(regs=("ecx",), args=2, pop=8),
}

EFFECT_STUBS = {
    0x00689B44: dict(regs=("ecx",)),
    0x00688E9C: dict(regs=("ecx",)),
    0x006A350C: dict(regs=("ecx",), args=2, pop=8),
    0x006A354C: dict(regs=("ecx",), args=2, pop=8),
    0x006A34F8: dict(regs=("ecx",), args=2, pop=8),
    0x006A35AC: dict(regs=("ecx",), args=1, pop=4),
    0x006A3658: dict(regs=("ecx",), args=1, pop=4),
    0x006A39E8: dict(regs=("ecx",), args=1, pop=4),
    0x006A39FC: dict(regs=("ecx",), args=1, pop=4),
    0x00697428: dict(regs=("ecx",)),
    0x00807ED0: dict(),
    0x007AAA30: dict(regs=("ecx",), args=1, pop=4),
    0x007806DC: dict(args=3, deref=[(0, 12)]),
}

RECORD_FILL = struct.pack("<3I", 0x11223344, 0x55667788, 0x99AABBCC)


def run(entry, size, regions, table, rets=None, ecx=0, stack=(), eax=None, patches=(), fills=None, **extra):
    """One scenario under the x87 control word the original runs with; every stub's non-zero return list is kept for the replay."""
    stubs = []
    rets = dict(rets or {})
    for ident, kw in table.items():
        kw = dict(kw)
        values = rets.pop(ident, [0])
        if any(values):
            extra["ret%08X" % ident] = [v & 0xFFFFFFFF for v in values]
        if fills and ident in fills:
            kw["fills"] = fills[ident]
        stubs.append((EaxStub if ident == 0x0068D5AC else Stub)(ident, ret=values, **kw))
    if rets:
        raise ValueError("returns for a stub not in the table: %s" % [hex(k) for k in rets])
    registers = dict(FPU)
    if eax is not None:
        registers["eax"] = eax
        extra["argEax"] = eax & 0xFFFFFFFF
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=registers, patches=list(patches), **extra)


SLOT_STUBS[0x0068D5AC] = dict(regs=("edx",))


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    first, second = slot_vectors()
    write("0068AA8C_player_slot_dispatch.json", first)
    write("0068C330_player_slot_banks.json", second)
    write("0068C92C_player_attached_effect.json", effect_vectors())


def slot_player(cells=None, **kw):
    """The slot command player: the default cells with the given ones replaced."""
    merged = {0x00: PLAYER_VTABLE, 0x1C: ("h", 0x0003), 0x30: 0, 0x60: 0x11111111, 0x94: ("h", 0xFFFF), 0x2B4: STAT_CURRENT, 0x328: 0x1E, 0x32C: ("h", 0), 0x32E: ("h", 0), 0x33C: 0,
              0x354: ("b", 0x77), 0x355: ("b", 0x66), 0x45C: BANK, 0x464: ("h", 0x1234), 0x4E6: ("h", 0x5678), 0x8A4: ("h", 0x9ABC), 0xDF8: 0}
    merged.update(cells or {})
    return player(merged, SLOT_PLAYER_PARTS)


def bank_region(flags=0, first=0, base=BANK):
    """A palette bank pointed to by +0x45C: flags at +0x1C and entries from +0x84."""
    return [(base, blob(0x20, {0x1C: flags}, seed=0x44))]


def bank_half(first=0, bytes_at=None, base=BANK_HALF):
    """The active palette bank: the first dword (zero picks the half at +4) and the entry cells."""
    cells = {0: first}
    cells.update(bytes_at or {})
    return [(base, blob(0x80, cells, seed=0x55))]


# ----------------------------------------------------------------------------------------------------------------------
# The slot command fixture.

def slot_vectors():
    """0x0068AA8C..0x0068CEC0 minus the effect functions."""
    first = lock_check_vectors() + charge_scale_vectors() + use_check_vectors() + dispatch_vectors()
    second = mode_float_vectors() + call_vectors() + stat_merge_vectors() + bank_vectors()
    return first, second


def lock_check_vectors():
    """0x0068AA8C: the lock check."""
    vectors = []
    cases = [([1], [], []), ([0x100], [], []), ([0], [0], []), ([0], [0x200], [0]), ([0], [1], [0x400]), ([0], [1], [1]), ([0], [0x80000000], [0x10000])]
    for lock, bank, mode in cases:
        vectors.append(run(0x0068AA8C, 45, slot_player(), SLOT_STUBS, {0x00689410: lock, 0x0068AABC: bank or [0], 0x00807D60: mode or [0]}, ecx=PLAYER))
    return vectors


def charge_scale_vectors():
    """0x0068C038, 0x0068C098 and the use test."""
    vectors = []
    for flags in (0x10, 0, 0xFFFFFFFF, 0x20, 0x1F):
        for mode_ok in (0, 1, 0x100):
            vectors.append(run(0x0068C098, 26, slot_player({0x30: flags}), SLOT_STUBS, {0x0068A3FC: [mode_ok]}, ecx=PLAYER))
    randoms = [0, 1, 32767, 12345, 20000, 777, 0x7FFF, 3]
    for index, value in enumerate(randoms):
        for argument in (0x12345678, 0xFFFFFFFF):
            vectors.append(run(0x0068C038, 93, slot_player({0x30: 0x10}) + [globals_region()], SLOT_STUBS, {0x0068A3FC: [1], 0x008587A5: [value]}, ecx=PLAYER, stack=[argument]))
    vectors.append(run(0x0068C038, 93, slot_player({0x30: 0}) + [globals_region()], SLOT_STUBS, {0x0068A3FC: [1], 0x008587A5: [100]}, ecx=PLAYER, stack=[0xCAFE]))
    vectors.append(run(0x0068C038, 93, slot_player({0x30: 0x10}) + [globals_region()], SLOT_STUBS, {0x0068A3FC: [0], 0x008587A5: [100]}, ecx=PLAYER, stack=[0xCAFE]))
    for a, b, c, value in [(0.0, 32768.0, 65536.0, 5), (1.0, 3.0, 7.0, 1), (360.0, 32768.0, 1.0e30, 32767), (-360.0, 32768.0, 65536.0, 9), (360.0, 0.0, 65536.0, 7), (360.0, 0.0, 65536.0, 0),
                           (1.0e-20, 3.0, 5.0e30, 100), (NAN, 32768.0, 65536.0, 1), (360.0, NAN, 65536.0, 1), (3.5, 7.25, -2.0, 123), (360.0, 32768.0, 65536.0, 0x7FFFFFFF), (360.0, 1.0, 65536.0, 32767), (3.0e38, 0.5, 1.0e10, 2000)]:
        vectors.append(run(0x0068C038, 93, slot_player({0x30: 0x10}) + [globals_region(a, b, c)], SLOT_STUBS, {0x0068A3FC: [1], 0x008587A5: [value]}, ecx=PLAYER, stack=[0x55]))
    return vectors


def use_check_vectors():
    """0x0068C0B4 and 0x0068C10D."""
    vectors = []
    base = {0x45C: BANK, 0x94: ("h", 0xFFFF), 0x33C: 0, 0x328: 0x1E}
    cases = [
        ({0x45C: 0}, 0, 0),
        ({0x94: ("h", 0)}, 0, 0),
        ({0x94: ("h", 0xFFFE)}, 0, 0),
        ({}, 1, 0),
        ({}, 0x8000, 0),
        ({}, 0, 1),
        ({}, 0, 0x3),
        ({0x33C: 0x40000000}, 0, 0),
        ({0x33C: 0xBFFFFFFF}, 0, 0),
        ({0x328: 0}, 0, 0),
        ({0x328: 0xFFFFFFE1}, 0, 0),
        ({0x328: 0x2}, 0, 0),
        ({0x328: 0x4}, 0, 0),
        ({0x328: 0x8}, 0, 0),
        ({0x328: 0x10}, 0, 0),
        ({0x328: 0xFFFFFFFF, 0x33C: 0x3FFFFFFF}, 0, 0xFFFFFFFE),
    ]
    for override, lock, flags in cases:
        cells = dict(base)
        cells.update(override)
        vectors.append(run(0x0068C0B4, 82, slot_player(cells) + bank_region(flags), SLOT_STUBS, {0x00689410: [lock]}, ecx=PLAYER))
    ids = [0x0003, 0x12340003, 0xFFFF, 0x0000, 0x000B, 0x8000]
    for slot_id in ids:
        for valid, ready, lock, mode in [(0, 1, 0, 1), (1, 0, 0, 1), (1, 1, 1, 1), (1, 1, 0, 0), (1, 1, 0, 1), (0x100, 0x200, 0, 0x300), (1, 1, 0x80, 1)]:
            rets = {0x006A9F0C: [valid], 0x0068D5AC: [PLAYER if slot_id & 0xFFFF != 0xFFFF else 0], 0x006A9FE8: [ready], 0x00689410: [lock], 0x0068A3FC: [mode]}
            vectors.append(run(0x0068C10D, 80, [(RESULT, bytes(8))], SLOT_STUBS, rets, eax=slot_id))
    return vectors


def dispatch_vectors():
    """0x0068C160 and the palette slot dispatch 0x0068C190."""
    vectors = []
    for bank in (0, BANK):
        for first in (0, 1, 0x80000000):
            for flag_a, flag_b in ((0, 0), (1, 0), (0, 5), (7, 7)):
                cells = {0x45C: bank}
                half = bank_half(first, {5: ("b", flag_a), 0x3D: ("b", flag_b)})
                vectors.append(run(0x0068C160, 46, slot_player(cells) + half, SLOT_STUBS, {0x0068AA24: [BANK_HALF]}, ecx=PLAYER))
    listener = [(LISTENER, blob(0x10, {0: LISTENER_VTABLE}, seed=0x66)), (LISTENER_VTABLE, blob(0x40, {0x2C: FN_SLOT_2C}, seed=0x66))]
    usable = {0x45C: BANK, 0x94: ("h", 0xFFFF), 0x33C: 0, 0x328: 0x1E}
    unusable = {0x45C: 0}

    def dispatch(category, sub, cells=None, rets=None, slot=5, listener_pointer=LISTENER, extra_regions=()):
        rets = dict(rets or {})
        rets[0x0068AA04] = [category]
        rets[0x0068AA6C] = [sub]
        regions = slot_player(cells) + listener + bank_region() + [globals_region(), (RESULT, bytes(8))] + list(extra_regions)
        vectors.append(run(0x0068C190, 414, regions, SLOT_STUBS, rets, ecx=PLAYER, stack=[slot, listener_pointer]))

    for category in (0, 0xFFFF0000, 0x00010007, 7, 0x7FFF, 0xFFFF, 0x12348000):
        dispatch(category, 0x0004)
    dispatch(0, 0x1234FFFF)
    # Category 1: the listener is called when the bank allows it.
    dispatch(1, 0x0002, usable, {}, listener_pointer=0)
    dispatch(0x30001, 0x0002, unusable, {})
    dispatch(1, 0x0002, usable, {0x00689410: [1]})
    dispatch(1, 0x0002, usable, {})
    dispatch(1, 0x8002, usable, {})
    dispatch(1, 0x0002, {**usable, 0x1C: ("h", 0xFFFF)}, {})
    dispatch(1, 0x0002, {**usable, 0x33C: 0x40000000}, {})
    # Category 2: the technique, the charge and the action.
    charges = [0.0, 0.05, 0.1, fb(0.1) + 1, 0.5, -1.0, NAN, 100.0]
    for category in (2, 0x20002):
        for tech in (0, 1, 0x100):
            for charge in charges[:3]:
                dispatch(category, 0x0006, {0x30: 0x10}, {0x006994D4: [tech], 0x006A7C8C: [fb(charge)], 0x006A7CAC: [0x4321], 0x0068A3FC: [1], 0x008587A5: [1000]})
    for charge in charges:
        dispatch(2, 0xFFF6, {0x30: 0x10}, {0x006994D4: [1], 0x006A7C8C: [fb(charge)], 0x006A7CAC: [0x4321], 0x0068A3FC: [1], 0x008587A5: [20000]})
    dispatch(2, 0x0006, {0x30: 0}, {0x006994D4: [1], 0x006A7C8C: [fb(0.5)], 0x006A7CAC: [77], 0x0068A3FC: [1], 0x008587A5: [20000]})
    dispatch(2, 0x0006, {0x30: 0x10}, {0x006994D4: [1], 0x006A7C8C: [fb(0.5)], 0x006A7CAC: [0xFFFFFFFF], 0x0068A3FC: [0], 0x008587A5: [20000]})
    # Categories 3 and 5: the weapon and item actions.
    for category, entry in ((3, 0x0069A088), (5, 0x0069A8C0)):
        for result in (0, 1, 0x10000):
            for sub in (0x0007, 0x8001, 0xFFFF):
                dispatch(category, sub, {}, {entry: [result]})
    # Category 4: the hotbar item.
    for lock, bank, mode, use in [(1, 1, 1, 1), (0, 0, 1, 1), (0, 1, 0, 1), (0, 1, 1, 0), (0, 1, 1, 1), (0, 1, 1, 0x200), (0x100, 1, 1, 1)]:
        for sub in (0x0003, 0xFFFE):
            dispatch(4, sub, {}, {0x00689410: [lock], 0x0068AABC: [bank], 0x00807D60: [mode], 0x0068AADC: [use]})
    # Category 6: the activation.
    for valid, ready, lock, mode in [(0, 1, 0, 1), (1, 0, 0, 1), (1, 1, 1, 1), (1, 1, 0, 0), (1, 1, 0, 1)]:
        dispatch(6, 0x0001, {}, {0x006A9F0C: [valid], 0x0068D5AC: [PLAYER], 0x006A9FE8: [ready], 0x00689410: [lock], 0x0068A3FC: [mode]})
    dispatch(6, 0x0001, {0x1C: ("h", 0xFFFF)}, {0x006A9F0C: [1], 0x0068D5AC: [0], 0x006A9FE8: [1], 0x00689410: [0], 0x0068A3FC: [1]})
    return vectors


def mode_float_vectors():
    """0x0068C330: the mode float."""
    vectors = []
    cave_a, cave_b = 0x40F30000, 0x40F30100
    patches = [
        (0x0068C33C, b"\xe9" + struct.pack("<i", cave_a - (0x0068C33C + 5))),
        (cave_a, b"\xd9\x05" + dword(GLOBALS) + b"\xd9\x1d" + dword(RESULT) + b"\xc2\x08\x00"),
        (0x0068C352, b"\xe9" + struct.pack("<i", cave_b - (0x0068C352 + 5))),
        (cave_b, b"\xd9\x1d" + dword(RESULT) + b"\xc2\x08\x00"),
    ]
    for mode in (2, 0, 1, 3, 0xFFFE, 0x10002, 0x8002):
        for value in (1.25, -3.5, 0.0, NAN):
            for pair in ((0x11111111, 0x22222222),):
                vectors.append(run(0x0068C330, 37, slot_player({0x32C: ("h", mode)}) + [globals_region(mode_float=2.75), (RESULT, bytes(4))], SLOT_STUBS, {0x007732B8: [fb(value)]},
                                   ecx=PLAYER, stack=list(pair), patches=patches))
    return vectors


def call_vectors():
    """0x0068C358, 0x0068C378, 0x0068C414, 0x0068C478, 0x0068C8E8 and 0x0068CBD8."""
    vectors = []
    slots = [(PLAYER_VTABLE, blob(0x120, {0x10C: FN_SLOT_10C_SLOT}, seed=0x77))]
    record = (RECORD_BLOCK, blob(0x20, {0x10: 0x01020304, 0x14: 0x05060708}, seed=0x88))
    for argument in (0, 0xFFFFFFFF, 0x3F800000):
        vectors.append(run(0x0068C358, 31, slot_player() + slots + [record], SLOT_STUBS, {0x006AC778: [RECORD_BLOCK]}, ecx=PLAYER, stack=[argument]))
    # 0x0068C378: the shortcut byte.
    for found in (0, 1, 0x100):
        for slot_object in (0x40400000, 0):
            for word in (0x0003, 0xFFFF, 0x00AB):
                source = struct.pack("<BBHBBBB", 0x01, 0x02, word, 0x5A, 0xC1, 0xC2, 0xC3)
                vectors.append(run(0x0068C378, 97, [(RECORD_SOURCE, source)], SLOT_STUBS, {0x006A979C: [found], 0x0068D5AC: [slot_object]}, stack=[RECORD_SOURCE]))
    # 0x0068C414: the player check.
    for mode in (9, 0, 8, 0xFFF9, 0x10009):
        for blocked in (0, 1):
            for flags in (0, 1, 2, 0xFFFFFFFE, 0xFFFFFFFF):
                vectors.append(run(0x0068C414, 64, slot_player({0x32E: ("h", mode), 0x33C: flags}), SLOT_STUBS, {0x0067E408: [blocked], 0x0077A23C: [0x1357]}, ecx=PLAYER))
    vectors.append(run(0x0068C414, 64, slot_player(), SLOT_STUBS, {0x0077A23C: [0]}, ecx=PLAYER))
    # 0x0068C478: the float pair.
    for first, second in [(1.0, 2.0), (0.0, -0.0), (NAN, 3.5), (1.0e30, -1.0e-30), (-7.5, NAN)]:
        vectors.append(run(0x0068C478, 75, slot_player(), SLOT_STUBS, {0x006AC420: [fb(first)], 0x006AC434: [fb(second)]}, ecx=PLAYER))
    # 0x0068C8E8: the table entry or the record fill.
    entry_regions = [(ENTRY, blob(0x10, {0: ENTRY_VTABLE}, seed=0x99)), (ENTRY_VTABLE, blob(0x80, {0x70: FN_SLOT_70}, seed=0x99))]
    vectors.append(run(0x0068C8E8, 66, slot_player() + slots + entry_regions, SLOT_STUBS, {0x0069792C: [ENTRY]}, ecx=PLAYER))
    vectors.append(run(0x0068C8E8, 66, slot_player() + slots + entry_regions, SLOT_STUBS, {0x0069792C: [0]}, ecx=PLAYER, fills={FN_SLOT_10C_SLOT: [(1, RECORD_FILL)]}, record=RECORD_FILL.hex()))
    vectors.append(run(0x0068C8E8, 66, slot_player() + slots + entry_regions, SLOT_STUBS, {0x0069792C: [0]}, ecx=PLAYER, fills={FN_SLOT_10C_SLOT: [(1, bytes(12))]}, record=bytes(12).hex()))
    # 0x0068CBD8: the thunk.
    obj = [(CUBE, blob(0x60, {0: ENTRY_VTABLE}, seed=0xAA)), (ENTRY_VTABLE, blob(0x80, {0x3C: FN_SLOT_3C}, seed=0xAA))]
    vectors.append(run(0x0068CBD8, 10, obj, SLOT_STUBS, ecx=CUBE))
    return vectors


def stat_merge_vectors():
    """0x0068C4C4: the stat block merge."""
    vectors = []
    cases = [
        ([10, 20, 30, 40, 50, 60, 70], [5, -5, 0, 100, -100, 1, -1], [100, 100, 100, 100, 100, 100, 100]),
        ([95, 5, 0, 99, 1, 100, 0], [10, -10, 5, 5, -5, 1, -1], [100, 100, 100, 100, 100, 100, 100]),
        ([0x7FFF, 0x8000, 0xFFFF, 1, 0, 300, -300], [1, -1, 1, 0x7FFF, 0x8000, 0x7FFF, 0x8000], [0x7FFF, 0x7FFF, 0, 1, 0, 400, 100]),
        ([0, 0, 0, 0, 0, 0, 0], [0, 0, 0, 0, 0, 0, 0], [0, 0, 0, 0, 0, 0, 0]),
        ([50, 50, 50, 50, 50, 50, 50], [60, 50, 49, 51, -50, -51, -49], [100, 100, 100, 100, 100, 100, 100]),
        ([-5, -20, 7, 1000, 32000, -32000, 5], [10, 30, -9, 500, 800, -900, 3], [50, 50, 50, 1200, 32767, 5, 0]),
    ]
    for current, delta, limits in cases:
        regions = slot_player() + [(STAT_CURRENT, words(current, size=0x20)), (STAT_DELTAS, words(delta, size=0x20)), (STAT_LIMITS, words(limits, size=0x20))]
        vectors.append(run(0x0068C4C4, 174, regions, SLOT_STUBS, {0x006AC458: [STAT_LIMITS]}, ecx=PLAYER, stack=[STAT_DELTAS]))
    return vectors


def bank_vectors():
    """0x0068CD34, 0x0068CDA4, 0x0068CDB8, 0x0068CDE0, 0x0068CE14, 0x0068CE58 and 0x0068CEC0."""
    vectors = []
    # 0x0068CD34: the entry search (the bank pointer is only added to, so a small region holds the bytes the port reads).
    for bank in (0, BANK):
        for results in ([0], [1], [0, 1], [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x400], [0] * 13 + [1], [0] * 14, [0, 0, 0x80000000]):
            for b354, b355 in ((0x77, 0x66), (0, 0xFF)):
                vectors.append(run(0x0068CD34, 90, slot_player({0x45C: bank, 0x354: ("b", b354), 0x355: ("b", b355)}), SLOT_STUBS, {0x007A31BC: results}, ecx=PLAYER))
    # 0x0068CDA4: the bank flag.
    for bank in (0, BANK):
        for flags in (0, 1, 0xFFFFFFFE, 0x80000001):
            vectors.append(run(0x0068CDA4, 20, slot_player({0x45C: bank}) + bank_region(flags), SLOT_STUBS, ecx=PLAYER))
    # 0x0068CDB8 and 0x0068CDE0: the palette bank entry bytes.
    entries = {4 + 4 * i + j: ("b", 0x10 * i + j + 1) for i in range(8) for j in range(2)}
    entries.update({0x3C + 4 * i + j: ("b", 0xA0 + 0x10 * i + j) for i in range(8) for j in range(2)})
    for kind in (0, 1, 7):
        for half in (0, 1, 0x80000000):
            for index in (0, 3, 7):
                vectors.append(run(0x0068CDB8, 37, slot_player() + [(SECOND_BANK, blob(0x80, entries, seed=0x12))], SLOT_STUBS, {0x006893F0: [SECOND_BANK]}, ecx=PLAYER, stack=[kind, half, index]))
                for category, sub in ((0x1234, 0x5678), (0xFFFF, 0), (0x00AB, 0xCD00)):
                    vectors.append(run(0x0068CDE0, 51, slot_player() + [(SECOND_BANK, blob(0x80, entries, seed=0x12))], SLOT_STUBS, {0x006893F0: [SECOND_BANK]}, ecx=PLAYER,
                                       stack=[kind, half, index, category, sub]))
    # 0x0068CE14, 0x0068CE58 and 0x0068CEC0: the active bank tests.
    for first in (0, 1, 0xFFFFFFFF):
        vectors.append(run(0x0068CE14, 20, slot_player() + bank_half(first), SLOT_STUBS, {0x0068AA24: [BANK_HALF]}, ecx=PLAYER))
    for first in (0, 1):
        for slot in (0, 2, 5, 0xB):
            for flag in (0, 1, 2, 3, 0xFE, 0xFF):
                cells = {4 + 4 * slot + 2: ("h", flag)} if first == 0 else {0x3C + 4 * slot + 2: ("h", flag)}
                vectors.append(run(0x0068CE58, 101, slot_player() + bank_half(first, cells), SLOT_STUBS, {0x0068AA24: [BANK_HALF]}, ecx=PLAYER, stack=[slot]))
    for override in (0, 1, 0x400):
        for bank in (0, BANK):
            for first in (0, 1):
                for byte in (0, 1, 0xFF):
                    for flag in (0, 1):
                        cells = {4 + 4 + 2: ("h", flag)} if first == 0 else {0x3C + 4 + 2: ("h", flag)}
                        cells[5 if first == 0 else 0x3D] = ("b", byte)
                        vectors.append(run(0x0068CE58, 101, slot_player({0x45C: bank}) + bank_half(first, cells), SLOT_STUBS, {0x00689428: [override], 0x0068AA24: [BANK_HALF]}, ecx=PLAYER, stack=[1]))
    for bank in (0, BANK):
        for first in (0, 1):
            for byte in (0, 1, 0x80):
                vectors.append(run(0x0068CEC0, 40, slot_player({0x45C: bank}) + bank_half(first, {5: ("b", byte), 0x3D: ("b", byte)}), SLOT_STUBS, {0x0068AA24: [BANK_HALF]}, ecx=PLAYER))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The attached effect fixture.

def effect_player(cells=None):
    """The effect player: the default cells with the given ones replaced."""
    merged = {0x2B4: STAT_CURRENT, 0x36C: 0, 0x370: 0xFFFFFFFF, 0x390: ("h", 0x0123), 0x394: ENTRY, 0x398: HIT_INNER}
    merged.update(cells or {})
    return player(merged, EFFECT_PLAYER_PARTS)


def target(identifier):
    """A linked target object with the id word at +0x1C."""
    return blob(0x20, {0x1C: ("h", identifier)}, seed=0x21)


def effect_vectors():
    """0x0068C92C..0x0068CBE4 effect functions."""
    vectors = []
    targets = [(ENTRY, target(0x0345)), (HIT_INNER, target(0xFFFF))]
    # The four application and removal functions.
    for entry, size in ((0x0068C92C, 86), (0x0068C984, 86)):
        for lock, suppress in ((0, 0), (1, 0), (0x100, 0), (0, 1), (0, 0x8000)):
            for first, second in ((ENTRY, HIT_INNER), (0, HIT_INNER), (ENTRY, 0), (0, 0)):
                regions = effect_player({0x394: first, 0x398: second}) + targets
                vectors.append(run(entry, size, regions, EFFECT_STUBS, {0x00689B44: [lock], 0x00688E9C: [suppress]}, ecx=PLAYER))
    for entry, size in ((0x0068C9DC, 55), (0x0068CA14, 55)):
        for lock, suppress in ((0, 0), (1, 0), (0, 1), (0x40, 0x80)):
            for identifier in (0x0123, 0xFFFF, 0):
                vectors.append(run(entry, size, effect_player({0x390: ("h", identifier)}), EFFECT_STUBS, {0x00689B44: [lock], 0x00688E9C: [suppress]}, ecx=PLAYER))
    # 0x0068CB90.
    for lock in (0, 1, 0x200):
        for second in (HIT_INNER, 0):
            vectors.append(run(0x0068CB90, 71, effect_player({0x398: second}) + targets, EFFECT_STUBS, {0x00689B44: [lock]}, ecx=PLAYER))
    # 0x0068CB54: the class.
    for results in ([1], [0, 1], [0, 0], [0x100], [0, 0x8000]):
        for first, second in ((0x3F800000, 0x40000000), (0, 0xFFFFFFFF)):
            vectors.append(run(0x0068CB54, 57, effect_player(), EFFECT_STUBS, {0x007AAA30: results}, ecx=PLAYER, stack=[first, second]))
    # 0x0068CB24: the effect state.
    for hit_class in (0, 1, 2, 3, 0xFFFFFFFF, 0x10001):
        vectors.append(run(0x0068CB24, 48, effect_player(), EFFECT_STUBS, ecx=PLAYER, stack=[hit_class]))
    # 0x0068CA4C: the hit effect.
    for lock in (0, 1):
        for classes in ([0, 0], [1], [0, 1], [0x100]):
            for mode in (0, 1, 2, 3, 4, 5, 0xFFFFFFFF, 0x80000000):
                for table in (0, 0x5):
                    for stored in (0xFFFFFFFF, 0, 7):
                        rets = {0x00689B44: [lock], 0x007AAA30: classes, 0x00697428: [mode], 0x00807ED0: [table]}
                        if lock and (mode, table, stored) != (0, 0, 0xFFFFFFFF):
                            continue
                        if mode > 4 and mode != 0xFFFFFFFF and (table, stored) != (0, 0xFFFFFFFF):
                            continue
                        vectors.append(run(0x0068CA4C, 216, effect_player({0x370: stored}), EFFECT_STUBS, rets, ecx=PLAYER, stack=[0x3F000000, 0x40400000]))
    # 0x0068CBE4: the hit record lookup.
    for flags in (0, 1, 2, 4, 8, 0x10, 0x11, 0x15, 0x1F, 0x1E, 0x6, 0xA, 0xFFFFFFFF, 0x20):
        for table in (0, 3):
            for found in (HIT_RECORD, 0):
                inner = blob(0x70, {k: 0x1000 + k for k in range(0, 0x70, 4)}, seed=0x31)
                position = blob(0x10, {0: 1.5, 4: 2.25, 8: -3.5}, seed=0x32)
                regions = effect_player({0x36C: 0x7777}) + [(HIT_RECORD, blob(0x10, {0: flags, 4: HIT_INNER}, seed=0x30)), (HIT_INNER, inner), (POSITION, position),
                                                            (STAT_CURRENT, blob(0x20, {0x10: 0.5}, seed=0x33))]
                vectors.append(run(0x0068CBE4, 333, regions, EFFECT_STUBS, {0x007806DC: [found], 0x00807ED0: [table]}, ecx=PLAYER, stack=[POSITION]))
    for y, lift in ((1.0e30, 1.0e30), (NAN, 1.0), (1.0, NAN), (0.1, 0.2), (-0.0, 0.0), (3.0e38, 3.0e38), (16777217.0, 1.0)):
        regions = effect_player() + [(HIT_RECORD, blob(0x10, {0: 0x1, 4: HIT_INNER}, seed=0x30)), (HIT_INNER, blob(0x70, {}, seed=0x31)), (POSITION, blob(0x10, {0: 1.5, 4: y, 8: -3.5}, seed=0x32)),
                                     (STAT_CURRENT, blob(0x20, {0x10: lift}, seed=0x33))]
        vectors.append(run(0x0068CBE4, 333, regions, EFFECT_STUBS, {0x007806DC: [HIT_RECORD]}, ecx=PLAYER, stack=[POSITION]))
    return vectors
