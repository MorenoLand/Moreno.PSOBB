"""Batch 214, tag bb: 0x0064F918..0x00650790, the two pulse emitter field objects (vtables 0x00B31100 and 0x00B31260).

The first emitter (0x00B31100) has its destructors, steps, draw, event handlers, constructor and factory in this range; the sibling
(0x00B31260) only its destructors, the 0x006504EC step and one query. The steps read the float constants at 0x00936BC0.. and the
model banks at 0x00A8F660 and 0x00A8F654.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
VT_A, VT_B = 0xB31100, 0xB31260
KONST, KONST_SIZE = 0x936BC0, 0xA0
BANK_A, BANK_B = 0xA8F660, 0xA8F654
BANK = 0x40400000
PLAYERS = 0x40500000
PLAYER_STRIDE = 0x100
HIT_VT = 0x40510000
HIT_TARGET = 0x00629824
RESULT = 0x40F10000
CAVE = 0x40F20000
RECORD = 0x40600000
TABLE = 0x40610000
TABLE_SIZE = 0xBA0 * 4 + 0x10


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


NAN = 0x7FC00000


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes (seed filled); cells maps an offset to a dword, ("h", int), ("b", int) or ("f", float)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<I", data, offset, bits(value[1]))
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def konst(read, **overrides):
    """The constant block at 0x00936BC0 (overrides map "xxxx" address low bits to a float, or ("raw", dword))."""
    data = bytearray(read(KONST, KONST_SIZE))
    for key, value in overrides.items():
        offset = int(key[1:], 16) - KONST
        struct.pack_into("<I", data, offset, value[1] if isinstance(value, tuple) else bits(value))
    return (KONST, bytes(data))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [v & 0xFFFFFFFF for v in values]
    return Stub(ident, ret=[v & 0xFFFFFFFF for v in values], **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, stack=(), patches=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), patches=patches, **extra)


def player(index):
    """The address of player entity index."""
    return PLAYERS + PLAYER_STRIDE * index


def player_regions(areas=(3, 3, 3, 3), flags=(0, 0, 0, 0), positions=None):
    """Four player entities (hit vtable, position, flags word at +0x30, area at +0x3F0) and the hit vtable."""
    regions = [(HIT_VT, blob(0x68, {0x60: HIT_TARGET}, 0x20))]
    for k in range(4):
        x, y, z = (positions or [(1.0, 2.0, 3.0)] * 4)[k]
        regions.append((player(k), blob(0x48, {0: HIT_VT, 0x30: flags[k], 0x38: ("f", x), 0x3C: ("f", y), 0x40: ("f", z)}, 0x70 + k)))
        regions.append((player(k) + 0x3F0, dword(areas[k])))
    return regions


def object_cells():
    """The default emitter fields."""
    base = {0x08: ("h", 0x1234), 0x1C: ("h", 0x2000), 0x24: 0x40700000, 0x30: 0x10, 0x34: 0x40700100, 0x38: ("f", 10.0), 0x3C: ("f", 2.0),
            0x40: ("f", 5.0), 0x60: 0x4000, 0x68: ("f", 3.0), 0x6C: ("f", 4.0), 0x70: ("f", 5.0), 0x80: RECORD, 0x8C: 1, 0xB8: ("h", 0x77),
            0xC0: 0x55, 0xF8: 0x1234, 0x2B8: ("f", 3.0), 0x32E: ("h", 0), 0x340: ("f", 100.0), 0x344: ("f", 120.0), 0x348: ("f", 80.0),
            0x34C: ("f", 1.0), 0x350: ("f", 2.0), 0x354: ("f", 3.0), 0x358: ("f", 4.0), 0x35C: ("f", 5.0), 0x360: ("f", 6.0), 0x364: 0,
            0x368: ("f", 1.0), 0x36C: ("f", 1.0), 0x370: ("f", 1.0), 0x374: 5}
    return base


def emitter(cells=None, vtable=VT_A):
    """The emitter object regions: the low fields (0..0x100) and the step fields (0x2B0..0x380)."""
    merged = object_cells()
    merged[0] = vtable
    merged.update({(int(k, 16) if isinstance(k, str) else k): v for k, v in (cells or {}).items()})
    body = blob(0x380, merged)
    return [(OBJ, body[:0x100]), (OBJ + 0x2B0, body[0x2B0:])]


def globals_regions(mode=0, area=3, count=4, bank_a=BANK, bank_b=BANK):
    """The mode, player area and count globals and both bank pointers (the bank record holds 0x77665544 at +0x430)."""
    return [(0xAAFDB8, dword(mode)), (0xAAFCA0, dword(area)), (0xAAE168, dword(count)), (BANK_A, dword(bank_a)), (BANK_B, dword(bank_b)),
            (BANK, bytes(4))]


def step_stubs(extra, paused=0, players=(), distances=(), modes=(0x10,), motions=(0x1234, 0x1234), models=(0x6101, 0x6102)):
    """The stubs shared by the steps (each result list is recorded for the host)."""
    return [returns(extra, 0x004F7C84, [paused]), Stub(0x007AA094, regs=("ecx",)), Stub(0x006946A8, args=2),
            returns(extra, 0x0068D5A8, list(players) or [0], args=1),
            returns(extra, 0x007A9180, list(distances) or [0], args=2, st0=True, deref=[(0, 12), (1, 12)]),
            Stub(0x0050B510, args=2, deref=[(0, 12)]), returns(extra, 0x00807AC0, list(modes)),
            Stub(0x00814298, args=4, deref=[(1, 12)]), Stub(HIT_TARGET, regs=("ecx",), args=6, pop=0x18, st0=True, ret=bits(7.0)),
            returns(extra, 0x005B8610, list(models), regs=("ecx",), args=1, pop=4),
            returns(extra, 0x005B8638, list(motions), regs=("ecx",), args=1, pop=4), Stub(0x0061CDB0, regs=("ecx",)),
            Stub(0x00651190, regs=("ecx",)), Stub(0x00650A40, regs=("ecx",)), Stub(0x00650790, regs=("ecx",))]


# 0x0064F918..0x0064F9C8: the destructors.

def destroy_vectors(read):
    """The two deleting destructors with each flag value and the two destructors."""
    stubs = [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)), Stub(0x005C2F74, args=1)]
    vectors = []
    for entry, size in ((0x0064F918, 33), (0x0064F9A4, 33)):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, entry, size, [(OBJ, blob(0x20, {0: 0xDEADBEEF}))], stubs, ecx=OBJ, stack=[flags]))
    for entry, size in ((0x0064F93C, 102), (0x0064F9C8, 102)):
        vectors.append(run(read, entry, size, [(OBJ, blob(0x20, {0: 0xDEADBEEF}))], stubs, ecx=OBJ))
    return vectors


# 0x0064FA30, 0x0064FA48, 0x006501E4..0x00650304: the queries, the event handlers and the bank release.

def table_regions(index, words=(0x1111, 0x2222)):
    """The linked record (index word at +4) and the entry table (zero-filled but for the entry at index)."""
    regions = [(RECORD, blob(0x10, {4: ("h", index & 0xFFFF)}, 0x44)), (0xAB02BC, dword(TABLE))]
    if 0 <= index <= 0xB9F:
        regions.append((TABLE + 4 * index, struct.pack("<HH", *words)))
    return regions


def float_result(at, constant, tail):
    """Patches the final float load at `at` to jump to code that loads the constant, stores it at RESULT and runs the original tail."""
    code = b"\xd9\x05" + dword(constant) + b"\xd9\x1d" + dword(RESULT) + tail
    return [(at, b"\xe9" + struct.pack("<i", CAVE - (at + 5))), (CAVE, code)]


def refresh_stubs():
    """The stubs of the table refresh: the expiry and the record store."""
    return [Stub(0x00651190, regs=("ecx",)), Stub(0x007B5038, regs=("ecx",), args=1, pop=4, deref=[(0, 4)])]


def query_vectors(read):
    """The slot 23, 24 and 25 queries, the range check, the event handler, the arming step and the bank release."""
    vectors = []
    vt_a = image(read, VT_A, 0x70)
    vt_b = image(read, VT_B, 0x70)
    # 0x00650248: the table refresh (the result is the constant at 0x00936BE0, stored by a patch).
    patch = {0x00650248: float_result(0x00650259, 0x936BE0, b"\x83\xc4\x08\x5e\xc2\x08\x00"), 0x00650210: float_result(0x0065023F, 0x936BE4, b"\xc2\x18\x00"),
             0x0064FA30: float_result(0x0064FA3E, 0x936C58, b"\xc2\x08\x00"), 0x0064FA48: float_result(0x0064FA56, 0x936C50, b"\xc2\x08\x00")}
    for word in (0, 0xFFF, 0x1000, 0xFFFF):
        for index in (-1, 0, 7, 0xB9F, 0xBA0, -32768):
            if word < 0x1000 and index not in (7, -1):
                continue
            regions = [*emitter({"0x1C": ("h", word)}), konst(read, x936be0=2.5), (RESULT, bytes(4))] + table_regions(index)
            vectors.append(run(read, 0x00650248, 186, regions, refresh_stubs(), ecx=OBJ, stack=[0, bits(1.0)], patches=patch[0x00650248]))
    regions = [*emitter({"0x1C": ("h", 0x3000), "0x80": 0}), konst(read, x936be0=-0.5), (RESULT, bytes(4))]
    vectors.append(run(read, 0x00650248, 186, regions, refresh_stubs(), ecx=OBJ, stack=[0, bits(1.0)], patches=patch[0x00650248]))
    for constant in (0, 0x7FC00000, 0xBFC00000):
        regions = [*emitter({"0x1C": ("h", 0x10)}), konst(read, x936be0=("raw", constant)), (RESULT, bytes(4))] + table_regions(3)
        vectors.append(run(read, 0x00650248, 186, regions, refresh_stubs(), ecx=OBJ, stack=[0, bits(1.0)], patches=patch[0x00650248]))
    # 0x00650210: the selectors 0..4 and 0x13 run slot 23 (0x00650248, in range).
    for selector in (0, 1, 2, 3, 4, 5, 6, 0x12, 0x13, 0x14, 0xFFFFFFFF, 0x80000000):
        regions = [*emitter({"0x1C": ("h", 0x2000)}), vt_a, konst(read, x936be4=("raw", 0x40490FDB), x936be0=1.5), (RESULT, bytes(4))] + table_regions(5)
        vectors.append(run(read, 0x00650210, 56, regions, refresh_stubs(), ecx=OBJ, stack=[0x1111, selector, 0x3333, 0x4444, 0x5555, 0x6666],
                           patches=patch[0x00650210]))
    # 0x0064FA30 and 0x0064FA48.
    for constant in (0, 0x7FC00000, 0x41200000):
        regions = [*emitter({"0x1C": ("h", 0x1500)}), vt_a, konst(read, x936c58=("raw", constant)), (RESULT, bytes(4))] + table_regions(9)
        vectors.append(run(read, 0x0064FA30, 23, regions, refresh_stubs(), ecx=OBJ, stack=[0x7777, 0x8888], patches=patch[0x0064FA30]))
        regions = [*emitter({}, VT_B), vt_b, konst(read, x936c50=("raw", constant)), (RESULT, bytes(4))]
        stub = Stub(0x00650D24, regs=("ecx",), args=2, pop=8, st0=True, ret=bits(6.5))
        vectors.append(run(read, 0x0064FA48, 23, regions, [stub], ecx=OBJ, stack=[0x7777, 0x8888], patches=patch[0x0064FA48]))
    # 0x006501E4: the range check.
    other = OBJ + 0x1000
    for distance in (0.0, 399.0, 399.99, 400.0, 400.01, 1.0e9, NAN, -1.0):
        extra = {}
        stub = returns(extra, 0x0078EA2C, [distance if isinstance(distance, int) else bits(distance)], args=2, st0=True, deref=[(0, 12), (1, 12)])
        regions = [*emitter(), (other, blob(0x60, {0x38: ("f", 1.5), 0x3C: ("f", -2.5), 0x40: ("f", 9.0)}, 0x21)), konst(read)]
        vectors.append(run(read, 0x006501E4, 44, regions, [stub], ecx=OBJ, stack=[other, 0x1234], **extra))
    # 0x00650140 and 0x00650184: the event handler and the arming step.
    for fading in (0, 1, 7):
        for category in (0, 1, 5):
            extra = {}
            stubs = [Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), Stub(0x0050B510, args=2, deref=[(0, 12)]),
                     returns(extra, 0x00807DE4, [category]), Stub(0x005C9874, args=3, deref=[(1, 12)]), Stub(0x008113BC, args=1)]
            regions = [*emitter({"0x364": fading}), (0xA8F658, dword(0x2468) + dword(0x1357))]
            vectors.append(run(read, 0x00650184, 96, regions, stubs, ecx=OBJ, **extra))
    for word in (1, 0, 2, 0xFFFF, 0x8001):
        for flag in (0, 1, 0x100):
            for fading in (0, 1):
                extra = {}
                stubs = [Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), Stub(0x0050B510, args=2, deref=[(0, 12)]),
                         returns(extra, 0x00807DE4, [0]), Stub(0x005C9874, args=3, deref=[(1, 12)]), Stub(0x008113BC, args=1)]
                regions = [*emitter({"0x364": fading}), (0xA8F658, dword(0x2468) + dword(0x1357)), (RECORD, blob(0x10, {0: ("h", word)}, 0x44))]
                vectors.append(run(read, 0x00650140, 68, regions, stubs, ecx=OBJ, stack=[RECORD, flag], **extra))
    # 0x00650304: the bank release.
    for bank in (0, BANK):
        vectors.append(run(read, 0x00650304, 30, [(BANK_A, dword(bank))], [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    return vectors


# 0x0064FA60, 0x0064FCE0, 0x0064FF78: the step of the first emitter and its charging and discharging steps.

def update_vector(read, entry, size, cells=None, paused=0, players=(0, 0, 0, 0), distances=(), modes=(0x10,), motions=(0x1234, 0x1234),
                  mode=0, area=3, areas=(3, 3, 3, 3), flags=(0, 0, 0, 0), constants=None, models=(0x6101, 0x6102)):
    """One step of the first emitter: the object, the globals, the players and the call results."""
    extra = {}
    regions = [*emitter(cells), konst(read, **(constants or {}))] + globals_regions(mode, area) + player_regions(areas, flags)
    stubs = step_stubs(extra, paused, players, distances, modes, motions, models)
    return run(read, entry, size, regions, stubs, ecx=OBJ, **extra)


ALL = [player(k) for k in range(4)]


def step_vectors(read):
    """The 0x0064FA60 step: paused, fading, idle (polling), charging and discharging."""
    vectors = []
    # Paused: only the bank rebinding.
    for motions, models in (((0x1234, 0x1234), (0x6101, 0x6102)), ((0x1234, 0x9999), (0x6103, 0x6104)), ((0x9999, 0x1234), (0x6105, 0x6106)),
                            ((0x9999, 0x9999), (0x6107, 0x6108))):
        vectors.append(update_vector(read, 0x0064FA60, 637, {"0x32E": ("h", 1)}, paused=1, motions=motions, models=models))
    # Fading: above the threshold, at it, below it, NaN, sunk and flagged or not.
    for scale in (1.0, 0.2, 0.19999, 0.05, 0.0, -1.0, float("nan")):
        for height in (2.0, -8.0, 0.0):
            vectors.append(update_vector(read, 0x0064FA60, 637, {"0x364": 1, "0x36C": ("f", scale), "0x3C": ("f", height), "0x08": ("h", 0x0100)}))
    # Idle: the poll with the trigger bound above and below the timer, the players, the distances and the mode global.
    for timer, bound in ((3.0, 100.0), (50.0, 50.0), (60.0, 50.0), (-1.0, -0.5), (float("nan"), 10.0), (3.0, float("nan"))):
        for players, distances in (((0, 0, 0, 0), ()), ((ALL[0], 0, 0, 0), (bits(100.0),)), ((ALL[0], ALL[1], ALL[2], ALL[3]), (bits(7000.0), bits(6400.0), bits(NAN), bits(6399.0))),
                                   ((0, ALL[1], 0, ALL[3]), (bits(9000.0), bits(0.0))), ((ALL[0], ALL[1], ALL[2], ALL[3]), (bits(9000.0),) * 4)):
            vectors.append(update_vector(read, 0x0064FA60, 637, {"0x2B8": ("f", timer), "0x340": ("f", bound)}, players=players, distances=distances))
    for mode in (2, 0, 3):
        vectors.append(update_vector(read, 0x0064FA60, 637, {"0x32E": ("h", 0)}, mode=mode, players=(ALL[0], 0, 0, 0), distances=(bits(5.0),)))
    # Other states reset and poll again.
    for state in (3, 0xFFFF, 0x8000, 0x7FFF, 0x10001):
        for near in (False, True):
            vectors.append(update_vector(read, 0x0064FA60, 637, {"0x32E": ("h", state), "0x2B8": ("f", 77.0)}, players=(ALL[0], 0, 0, 0),
                                         distances=(bits(10.0 if near else 9000.0),)))
    # Charging and discharging through the step.
    for timer in (0.0, 14.0, 59.0, 60.0, 61.0):
        vectors.append(update_vector(read, 0x0064FA60, 637, {"0x32E": ("h", 1), "0x2B8": ("f", timer)}))
    for timer in (10.0, 12.0, 20.0, 41.0):
        vectors.append(update_vector(read, 0x0064FA60, 637, {"0x32E": ("h", 2), "0x2B8": ("f", timer), "0x344": ("f", 30.0)}, players=(ALL[0], 0, 0, 0),
                                     distances=(bits(10.0),)))
    # The mode global 2 with a charging object (no broadcast).
    vectors.append(update_vector(read, 0x0064FA60, 637, {"0x32E": ("h", 1), "0x2B8": ("f", 5.0)}, mode=2))
    return vectors


def charging_vectors(read):
    """The 0x0064FF78 charging step: whole timer values and the end of the charge."""
    vectors = []
    for timer in (0.0, 1.0, 14.9, 15.0, 15.5, 29.0, 30.0, 44.0, 45.0, 59.9, 60.0, 60.5, 100.0, -1.0, -0.5, -15.0, -16.0, float("nan"), float("inf"), 1.0e20, -1.0e20):
        vectors.append(update_vector(read, 0x0064FF78, 153, {"0x2B8": ("f", timer), "0x32E": ("h", 1), "0x08": ("h", 0x0105)}))
    for limit in (45.0, 60.0, 1000.0, float("nan")):
        vectors.append(update_vector(read, 0x0064FF78, 153, {"0x2B8": ("f", 46.0)}, constants={"x936c0c": limit}))
    return vectors


def discharging_vectors(read):
    """The 0x0064FCE0 discharging step: the sound modes, the timer triggers, the period and the players."""
    vectors = []
    sound_modes = (0x10, 0x16, 0x17, 0x1B, 0x1C, 0x21, 0x22, 0x23, 0x24, 0x7FFFFFFF, 0xFFFFFFFF)
    # The sound at the first timer value and its effect.
    for mode in sound_modes:
        vectors.append(update_vector(read, 0x0064FCE0, 663, {"0x2B8": ("f", 10.0), "0x344": ("f", 200.0)}, modes=(mode,)))
    # The fixed triggers and the periodic ones, for two periods.
    timers = (0.0, 5.0, 10.0, 12.0, 13.0, 14.0, 14.5, 15.0, 20.0, 29.0, 30.0, 36.0, 40.0, 41.0, 59.0, 59.99, 60.0, 61.0, 6.0, 18.0, 24.0, 42.0, 48.0, 54.0,
              -1.0, -6.0, float("nan"), float("inf"), 1.0e20)
    for period in (5, 4):
        for timer in timers:
            vectors.append(update_vector(read, 0x0064FCE0, 663, {"0x2B8": ("f", timer), "0x374": period, "0x344": ("f", 70.0)}))
    for period in (1, 26, 30):
        for timer in (10.0, 20.0, 30.0, 40.0, 59.0):
            vectors.append(update_vector(read, 0x0064FCE0, 663, {"0x2B8": ("f", timer), "0x374": period, "0x344": ("f", 70.0)}))
    # The expiry against +0x344.
    for end in (45.0, 46.0, 47.0, float("nan"), -1.0):
        vectors.append(update_vector(read, 0x0064FCE0, 663, {"0x2B8": ("f", 46.0), "0x344": ("f", end), "0x374": 5}))
    # The players: empty slots, the wrong area, the dead flag, near and far, and the radius.
    cases = [((ALL[0], ALL[1], ALL[2], ALL[3]), (3, 3, 3, 3), (0, 0, 0, 0), (bits(10.0), bits(7000.0), bits(79.0), bits(80.0))),
             ((ALL[0], ALL[1], ALL[2], ALL[3]), (3, 4, 3, 3), (0, 0, 0, 0), (bits(1.0), bits(1.0), bits(1.0))),
             ((ALL[0], ALL[1], ALL[2], ALL[3]), (3, 3, 3, 3), (1, 0, 3, 2), (bits(1.0), bits(2.0))),
             ((0, ALL[1], 0, ALL[3]), (3, 3, 3, 3), (0, 0x10, 0, 0xFFFFFFFE), (bits(1.0), bits(NAN))),
             ((ALL[0], 0, 0, 0), (0x99, 3, 3, 3), (0, 0, 0, 0), (bits(1.0),))]
    for players, areas, flags, distances in cases:
        for area in (3, 0x99):
            vectors.append(update_vector(read, 0x0064FCE0, 663, {"0x2B8": ("f", 21.0), "0x344": ("f", 70.0)}, players=players, distances=distances, area=area,
                                         areas=areas, flags=flags))
    for radius in (80.0, 0.0, -1.0, float("nan")):
        vectors.append(update_vector(read, 0x0064FCE0, 663, {"0x2B8": ("f", 21.0), "0x348": ("f", radius), "0x344": ("f", 70.0)},
                                     players=(ALL[0], ALL[1], 0, 0), distances=(bits(0.0), bits(80.0))))
    return vectors


# 0x006504EC: the step of the sibling.

def alt_vector(read, cells=None, paused=0, players=(), distances=(), motions=(0x1234, 0x1234), mode=0, count=4, constants=None, models=(0x6101, 0x6102)):
    """One step of the sibling emitter (its fading flag at +0x368 is clear unless the cells set it)."""
    cells = dict({"0x368": 0}, **(cells or {}))
    extra = {}
    regions = [*emitter(cells, VT_B), konst(read, **(constants or {}))] + globals_regions(mode, 3, count) + player_regions()
    stubs = step_stubs(extra, paused, players, distances, (0x10,), motions, models)
    return run(read, 0x006504EC, 673, regions, stubs, ecx=OBJ, **extra)


def alt_step_vectors(read):
    """Paused, fading, polling every counted player, the other states and the mode global."""
    vectors = []
    for motions, models in (((0x1234, 0x1234), (0x6101, 0x6102)), ((0x1234, 0x9999), (0x6103, 0x6104)), ((0x9999, 0x1234), (0x6105, 0x6106)),
                            ((0x9999, 0x9999), (0x6107, 0x6108))):
        vectors.append(alt_vector(read, {"0x32E": ("h", 1)}, paused=1, motions=motions, models=models))
    for scale in (1.0, 0.2, 0.19999, 0.05, 0.0, -1.0, float("nan")):
        for height in (2.0, -8.0, 0.0):
            vectors.append(alt_vector(read, {"0x368": 1, "0x370": ("f", scale), "0x3C": ("f", height), "0x08": ("h", 0x0100)}))
    for timer, bound in ((3.0, 100.0), (150.0, 100.0), (100.0, 100.0), (-1.0, -0.5), (float("nan"), 10.0), (3.0, float("nan"))):
        bound_cells = {"0x2B8": ("f", timer), "0x344": ("f", bound)}
        for count, players, distances in ((4, (0, 0, 0, 0), ()), (4, (ALL[0], 0, 0, 0), (bits(100.0),)), (3, (ALL[0], ALL[1], ALL[2]), (bits(9000.0), bits(6400.0), bits(NAN))),
                                          (4, (ALL[0], ALL[1], ALL[2], ALL[3]), (bits(9000.0), bits(9000.0), bits(9000.0), bits(6399.0))), (1, (ALL[2],), (bits(0.0),)),
                                          (2, (0, ALL[1]), (bits(7000.0),)), (0, (ALL[0],), (bits(1.0),)), (-3, (ALL[0],), (bits(1.0),))):
            vectors.append(alt_vector(read, bound_cells, players=players, distances=distances, count=count))
    for mode in (2, 0, 3):
        vectors.append(alt_vector(read, {"0x32E": ("h", 0)}, mode=mode, players=(ALL[0], 0, 0, 0), distances=(bits(5.0),)))
    for state in (3, 0xFFFF, 0x8000, 0x7FFF, 0x10001):
        for near in (False, True):
            vectors.append(alt_vector(read, {"0x32E": ("h", state), "0x2B8": ("f", 77.0)}, players=(ALL[0], 0, 0, 0), distances=(bits(10.0 if near else 9000.0),)))
    for state in (1, 2):
        for timer in (0.0, 59.0, 60.0):
            vectors.append(alt_vector(read, {"0x32E": ("h", state), "0x2B8": ("f", timer)}))
    vectors.append(alt_vector(read, {"0x32E": ("h", 1), "0x2B8": ("f", 5.0)}, mode=2))
    return vectors


# 0x00650014, 0x00650090, 0x006503A0, 0x00650324: the draw, the initialization, the constructor and the factory.

def draw_vectors(read):
    """The draw check, the fading scale, the pause check and the posed or plain model."""
    vectors = []
    for check in (0, 1, 0x80, 0xFFFFFFFF):
        for fading in (0, 1, 9):
            for paused in (0, 1, 2):
                extra = {}
                stubs = [returns(extra, 0x007BA468, [check], regs=("ecx",), args=2, pop=8), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0),
                         Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
                         Stub(0x00831290, regs=("ecx",), deref=[("ecx", 12)]), returns(extra, 0x004F7C84, [paused]), Stub(0x00831758, regs=("ecx",)),
                         Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x0082DA80)]
                regions = [*emitter({"0x364": fading}), konst(read)]
                vectors.append(run(read, 0x00650014, 123, regions, stubs, ecx=OBJ, **extra))
    return vectors


def initialize_vectors(read):
    """The derived bounds and anchors for several spawn fields, periods and constants."""
    vectors = []
    spawns = [(3.0, 4.0, 5.0, 1, 10.0, 2.0, 5.0), (0.0, 0.0, 0.0, 0, 0.0, 0.0, 0.0), (-100.5, 7.25, 1.0e30, 0xFFFFFFFF, -3.5, 1.0e-30, 99.0),
              (float("nan"), 1.0, 2.0, 7, 1.0, 2.0, 3.0), (1.5, float("inf"), -2.0, 30, 123.456, -78.9, 0.001)]
    for a, b, c, period, x, y, z in spawns:
        cells = {"0x68": ("f", a), "0x6C": ("f", b), "0x70": ("f", c), "0x8C": period, "0x38": ("f", x), "0x3C": ("f", y), "0x40": ("f", z)}
        vectors.append(run(read, 0x00650090, 174, [*emitter(cells), konst(read), image(read, 0x9C7868, 0x10)], ecx=OBJ))
    vectors.append(run(read, 0x00650090, 174, [*emitter({"0x364": 5}), konst(read, x936bf0=0.3, x936c00=1.0e-3, x936bf8=-5.0, x936bfc=7.0), image(read, 0x9C7868, 0x10)], ecx=OBJ))
    return vectors


def construct_stubs(extra, parent_global=0x40820000):
    """The stubs of the constructor (the base constructor, the spawn copy, the bank, the preset, the colliders and the registration)."""
    return [Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            returns(extra, 0x005B8610, [0x6101, 0x6102], regs=("ecx",), args=1, pop=4), returns(extra, 0x005B8624, [0x6201, 0x6202], regs=("ecx",), args=1, pop=4),
            Stub(0x007AA4C8, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",))]


def construct_regions(read, cells=None, height=None, divisor=None):
    """The memory of the constructor: the vtable (its slot 5 is the spawn copy), the type words, the bank and the constants."""
    constants = {}
    if divisor is not None:
        constants["x936bdc"] = divisor
    return [*emitter(cells, 0x11223344), image(read, VT_A, 0x30), image(read, 0x9C7830, 0x8), image(read, 0x9C786C, 4), konst(read, **constants),
            (BANK_A, dword(BANK)), (BANK + 0x430, dword(0x77665544)), (0xACA350, dword(0x40820000))]


def construct_vectors(read):
    """The constructor with several positions, flags, divisors and period words, and the factory with both allocation results."""
    vectors = []
    for x, y, z, flags, divisor in ((10.0, 2.0, 5.0, 0x10, None), (-1.5, 100.25, 7.0, 0xFFFFFFFF, 4.0), (0.0, 0.0, 0.0, 0, 1.0), (1.0e30, -1.0e30, 3.0, 0x20000000, 0.5),
                                    (float("nan"), 1.0, 2.0, 0x60000000, 3.0), (3.0, 4.0, 5.0, 0x80000000, 1.0e-30)):
        extra = {}
        cells = {"0x38": ("f", x), "0x3C": ("f", y), "0x40": ("f", z), "0x30": flags, "0xB8": ("h", 0x1357), "0x8C": 3}
        vectors.append(run(read, 0x006503A0, 329, construct_regions(read, cells, divisor=divisor), construct_stubs(extra), ecx=OBJ, stack=[0x40820000, 0x40830000], **extra))
    for alloc in (0x40900000, 0):
        extra = {}
        regions = construct_regions(read, None) + [(0x40900000, blob(0x380, {0x38: ("f", 6.0), 0x3C: ("f", 7.0), 0x40: ("f", 8.0), 0x8C: 9}, 0x5A))]
        stubs = construct_stubs(extra) + [returns(extra, 0x005CABA4, [alloc], args=1)]
        vectors.append(run(read, 0x00650324, 64, regions, stubs, stack=[0x40830000], **extra))
    return vectors


def generate(read):
    """Write the fixtures."""
    write("0064F918_pulse_emitter_destroy.json", destroy_vectors(read))
    write("0064FA30_pulse_emitter_queries.json", query_vectors(read))
    write("0064FA60_pulse_emitter_step.json", step_vectors(read) + charging_vectors(read))
    write("0064FCE0_pulse_emitter_discharge.json", discharging_vectors(read))
    write("006504EC_pulse_emitter_alt_step.json", alt_step_vectors(read))
    write("00650014_pulse_emitter_draw_init.json", draw_vectors(read) + initialize_vectors(read) + construct_vectors(read))
