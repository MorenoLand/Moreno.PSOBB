"""Batch 260, tag eb: 0x00698374..0x00699384, the player's opacity fade, height ramp, the slot task at vtable 0x00B398B8, android trap stock,
saved start slots, state dispatch, two movement subcommand receivers and the attack combo step.

Callees outside the range are logging stubs; so is the already ported in-range 0x0069862C (its port is a managed model).
The other in-range functions run for real. Every stub's return list is kept in the vector under "rets" for the replay.
The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
IMAGE = {}

RECORD = 0x40200000
PLAYER = 0x40210000
OBJECT = 0x40220000
OBJECT_VTABLE = 0x40230000
VIRTUAL = 0x40240000
TARGET = 0x40250000
TARGET_VTABLE = 0x40260000
TARGET_VIRTUAL = 0x40270000
BANK = 0x40280000
PACKET = 0x40290000
VECTOR = 0x402A0000
EQUIPMENT = 0x402B0000

CONSTANTS = 0x0093C9E0
SKIP_FADE_GLOBAL = 0x00A48A9C
MARKER_NAME_GLOBAL = 0x009CB9CC
TUNING = 0x00A94300
SAVED = 0x00A94140

STATE_HANDLERS = (0x006A1AC0, 0x0069B93C, 0x006A1A60, 0x006A139C, 0x006A0EB8, 0x006A0994, 0x006A0624, 0x0069FE2C, 0x0069F648,
                  0x0069F384, 0x0069F148, 0x0069EF04, 0x0069EBC8, 0x0069E718, 0x0069E15C, 0x0069DD60, 0x0069D8F4, 0x0069D43C,
                  0x0069D1E4, 0x0069CD20, 0x0069C988, 0x0069C6C0, 0x0069BDF0)


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0x5A):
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


def constants():
    """The real float constants at 0x0093C9E0..0x0093CA0F."""
    return (CONSTANTS, IMAGE["read"](CONSTANTS, 0x30))


def stub(rets, ident, **kw):
    """A stub whose return list comes from rets."""
    return Stub(ident, ret=rets.get(ident, [0]), **kw)


def ecx_stub(rets, ident, **kw):
    """A thiscall stub that logs ecx."""
    return stub(rets, ident, regs=("ecx",), **kw)


def run(entry, size, regions, stubs, rets=None, ecx=0, stack=(), **extra):
    """One scenario; every stub's return list is kept for the replay."""
    rets = rets or {}
    extra["rets"] = {"%08X" % ident: (list(values) + [values[-1]] * 16)[:16] for ident, values in rets.items()}
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# 0x00698374, 0x00698678: the opacity fade record at player +0x70C (slot word, countdown word, state dword).

def fade_stubs(rets):
    return [stub(rets, 0x0068D5A8, args=1), ecx_stub(rets, 0x00693240), ecx_stub(rets, 0x00688E9C), ecx_stub(rets, 0x006928A8),
            ecx_stub(rets, 0x006877B0), stub(rets, 0x005CBB04, args=1), ecx_stub(rets, 0x0069357C), ecx_stub(rets, 0x00692804)]


def fade_regions(slot, countdown, state, opacity=0.5, flags30=0, flags328=0, flags33c=0x400000, busy=0, skip=0):
    return [(RECORD, blob(8, {0: ("h", slot), 2: ("h", countdown), 4: state})),
            (PLAYER, blob(0x40, {0x30: flags30})), (PLAYER + 0x320, blob(0x20, {8: flags328, 0x1C: flags33c})),
            (PLAYER + 0x6F8, blob(8, {4: opacity})), (PLAYER + 0xDF0, blob(4, {0: busy})), (SKIP_FADE_GLOBAL, dword(skip)), constants()]


def fade_vectors():
    vectors = []

    def step(regions, player=PLAYER, **rets):
        table = {0x0068D5A8: [player]}
        table.update({int(k[1:], 16): v for k, v in rets.items()})
        vectors.append(run(0x00698374, 430, regions, fade_stubs(table), table, ecx=RECORD))

    step(fade_regions(3, 2, 1), player=0)
    for opacity in (0.5, 0.95, 0.9, 0.899999, -5.0, 1.0, NAN):
        step(fade_regions(3, 2, 1, opacity))
    for flags328 in (0x100000, 0x200000):
        step(fade_regions(3, 2, 2, 0.3, flags328=flags328), x688E9C=[1])
    step(fade_regions(3, 2, 2, 0.3), x688E9C=[0])
    for flags328, opacity in ((2, 1.0), (2, 0.35), (3, 0.35), (4, 0.0), (0x10, 0.9), (0, 0.0), (0, 0.85), (0, 0.8), (0, 1.0), (0x20, 0.5),
                              (0, NAN), (1, -3.0)):
        step(fade_regions(3, 2, 2, opacity, flags328=flags328), x688E9C=[1])
    for state in (3, 0xFFFFFFFF):
        step(fade_regions(3, 2, state))
    step(fade_regions(3, 0, 0, busy=1))
    step(fade_regions(3, 0, 0), x6928A8=[1])
    step(fade_regions(3, 0, 0, flags33c=0xFFBFFFFF))
    step(fade_regions(3, 0, 0), x6877B0=[0])
    for countdown in (3, 0x8000):
        step(fade_regions(3, countdown, 0), x6877B0=[1])
    step(fade_regions(3, 0, 0, skip=1), x6877B0=[1])
    step(fade_regions(0x10007, 0xFFFF, 0, skip=0x80000000), x6877B0=[1])
    step(fade_regions(9, 0, 0, flags30=0x800), x6877B0=[1])
    step(fade_regions(9, 0, 0, flags30=0xFFFFF7FF), x6877B0=[1])

    def reset(regions, player=PLAYER):
        table = {0x0068D5A8: [player]}
        vectors.append(run(0x00698678, 52, regions, fade_stubs(table), table, ecx=RECORD))

    reset(fade_regions(4, 9, 1), player=0)
    for state in (1, 0, 2, 7):
        reset(fade_regions(4, 9, state))
    return vectors


# 0x00698524, 0x00698530: the height ramp record at player +0x6D4 (product, offset, ramp).

def ramp_vectors():
    vectors = []
    for offset, ramp in ((2.0, 0.5), (3.0, 0.0), (-4.0, 0.25), (1.1, 0.7), (1.0e30, 1.0e10), (NAN, 2.0), (0.1, 0.3)):
        vectors.append(run(0x00698524, 9, [(RECORD, blob(12, {4: offset, 8: ramp}))], [], ecx=RECORD))
    for height, level in ((0.0, 0.0), (-10.0, 0.0), (10.0, 0.0), (0.5, 1.25), (-2.0, 0.0), (5.0, 0.0), (0.3, 0.7), (1.0, -3.0),
                          (NAN, 0.0), (-1.0e20, 0.0)):
        fill = struct.pack("<3I", fb(7.5), fb(height), fb(-1.5))
        virtual = Stub(VIRTUAL, regs=("ecx",), args=2, pop=8, fills=[(1, fill)])
        regions = [(RECORD, blob(8)), (OBJECT, blob(0x40, {0: OBJECT_VTABLE, 0x3C: level})),
                   (OBJECT_VTABLE, blob(0x110, {0x10C: VIRTUAL})), constants()]
        vectors.append(run(0x00698530, 88, regions, [virtual], ecx=RECORD, stack=[OBJECT], fill=list(struct.unpack("<3I", fill))))
    return vectors


# 0x00698588, 0x006985C8: the 0x24-byte player-slot task at vtable 0x00B398B8 (constructor and target notification update).

def marker_vectors():
    vectors = []
    for parent, id_ in ((0x40330000, 5), (0, 0x1234FFFE)):
        regions = [(OBJECT, blob(0x24)), (MARKER_NAME_GLOBAL, IMAGE["read"](MARKER_NAME_GLOBAL, 4))]
        vectors.append(run(0x00698588, 63, regions, [Stub(0x008193CC, regs=("ecx",), args=1, pop=4)], ecx=OBJECT, stack=[parent, id_]))

    def update(resolved, alive, ready, found, flags=0x1234):
        rets = {0x0069862C: [resolved], 0x0068C0B4: [alive], 0x0068C160: [ready], 0x007B4D18: [found]}
        stubs = [ecx_stub(rets, 0x0069862C), ecx_stub(rets, 0x0068C0B4), ecx_stub(rets, 0x0068C160), stub(rets, 0x007B4D18, args=1),
                 Stub(TARGET_VIRTUAL, regs=("ecx",), args=1, pop=4, ret=0x77)]
        regions = [(OBJECT, blob(0x24, {8: ("h", flags), 0x1C: ("h", 2), 0x20: PLAYER})), (PLAYER, blob(0x20, {0x1C: ("h", 0x8123)})),
                   (PLAYER + 0x45C, dword(BANK)), (BANK + 0x108C, blob(4, {0: ("h", 0xC0DE)})),
                   (TARGET, blob(8, {0: TARGET_VTABLE})), (TARGET_VTABLE, blob(0x30, {0x2C: TARGET_VIRTUAL}))]
        vectors.append(run(0x006985C8, 99, regions, stubs, rets, ecx=OBJECT))

    update(0, 1, 1, TARGET)
    update(1, 0, 1, TARGET)
    update(1, 1, 0, TARGET)
    update(1, 1, 1, 0)
    update(1, 1, 1, TARGET)
    update(5, 2, 3, TARGET, flags=0xFFFE)
    return vectors


# 0x0069864C, 0x006989E0: the step speed tuning globals and the step speed record at player +0x6B8.

def tuning_vectors():
    vectors = [run(0x0069864C, 41, [(TUNING, blob(0x10))], [])]
    for value in (0x3F800000, 0x12345678):
        vectors.append(run(0x006989E0, 15, [(RECORD, blob(8)), (TUNING, blob(0x10, {0: value}))], [], ecx=RECORD))
    return vectors


# 0x006986AC, 0x006986EC: the saved start-position slots at 0x00A94140 (flag, word, x, y, z per player).

def saved_vectors():
    vectors = []
    for id_, word, x, y, z in ((0, 0x10, 1.0, 2.0, 3.0), (3, 0xFFFFFFFF, -4.5, 0.0, 7.25), (11, 0x8000, 9.0, -9.0, 0.5),
                               (0xABCD0002, 0x22, 5.0, 6.0, 7.0)):
        vectors.append(run(0x006986AC, 64, [(SAVED, blob(0xF0))], [], stack=[id_, word, fb(x), fb(y), fb(z)]))
    for id_, word in ((1, 0x31), (11, 0x7FFF), (0x55550007, 0xFFFF8000)):
        regions = [(SAVED, blob(0xF0)), (VECTOR, blob(12, {0: 1.5, 4: -2.5, 8: 100.0}))]
        vectors.append(run(0x006986EC, 64, regions, [], stack=[id_, word, VECTOR]))
    return vectors


# 0x0069872C..0x006989D0: the android trap stock at player +0x89C (four signed counts, index 2 unused).

def trap_vectors():
    vectors = []
    for level in (0, 1, 9, 10, 99, 199, 1812, 1300, -1, -2, -15, -22, -100, 0x7FFFFFFF):
        for kind in (2, 4, 5, 9):
            for index in (0, 1, 3):
                vectors.append(run(0x00698790, 396, [], [], stack=[level, kind, index]))
    for level, kind, index in ((50, 2, 2), (50, 5, 2), (50, 0, 0), (50, 3, 1), (50, 0xFF, 3), (50, 0x102, 0), (50, 0x109, 1),
                               (50, 4, 4), (50, 9, 0xFFFFFFFF), (899, 9, 1), (2570, 9, 0), (1279, 5, 1)):
        vectors.append(run(0x00698790, 396, [], [], stack=[level, kind, index]))

    def counts(*values):
        return [(RECORD, bytes(v & 0xFF for v in values))]

    for values, level, kind in (((7, 7, 0, 7), 48, 4), ((20, 20, 20, 20), 2000, 2), ((6, 7, 0, 7), 48, 4), ((7, 6, 0, 7), 48, 4),
                                ((7, 7, 0, 6), 48, 4), ((7, 7, -5, 7), 48, 4), ((0, 0, 0, 0), 48, 0), ((0, -1, 0, 0), 48, 0),
                                ((-128, 0, 0, 0), 48, 7), ((127, 127, 127, 127), 99, 0x109)):
        vectors.append(run(0x00698748, 72, counts(*values), [], ecx=RECORD, stack=[level, kind]))
    for level, kind in ((48, 4), (2000, 2), (99, 9), (99, 1), (-50, 5), (0, 0x105)):
        vectors.append(run(0x0069891C, 53, counts(1, 2, 3, 4), [], ecx=RECORD, stack=[level, kind]))
    for values, amount, index in (((5, 5, 5, 5), 2, 0), ((5, 2, 5, 5), 5, 1), ((5, 5, 5, 127), 0xFF, 3), ((0x80, 5, 5, 5), 0, 0),
                                  ((5, 5, 5, 3), 0x1203, 3), ((5, 5, 9, 5), 9, 2), ((0, 0, 0, 0), 0, 1), ((20, 0, 0, 0), 0x81, 0)):
        vectors.append(run(0x00698954, 45, counts(*values), [], ecx=RECORD, stack=[amount, index]))
    for values, index in (((0, 1, 2, 3), 0), ((0, 1, 2, 3), 1), ((0, -1, 2, 3), 1), ((0, 1, 2, 127), 3), ((0, 1, -128, 3), 2)):
        vectors.append(run(0x0069872C, 25, counts(*values), [], ecx=RECORD, stack=[index]))
    for value, index in ((0, 0), (20, 1), (21, 3), (-1, 0), (5, 2), (0x1FF, 1), (0x114, 3), (0x80, 0), (127, 1)):
        vectors.append(run(0x006989A0, 29, counts(9, 9, 9, 9), [], ecx=RECORD, stack=[value, index]))
    vectors.append(run(0x006989C0, 14, counts(9, -9, 3, 20), [], ecx=RECORD))
    vectors.append(run(0x006989D0, 14, counts(1, 2, 3, 4), [], ecx=RECORD))
    return vectors


# 0x006989F0, 0x00698A08: the flag-clear callback and the player state entry dispatch through the table at 0x0093CA60.

def state_vectors():
    vectors = []
    for flags in (0xFFFFFFFF, 0x200, 0x12345678):
        vectors.append(run(0x006989F0, 22, [(PLAYER + 0x33C, dword(flags))], [], stack=[PLAYER]))
    rets = {ident: [0x5000 + index] for index, ident in enumerate(STATE_HANDLERS)}
    stubs = [ecx_stub(rets, ident, args=1, pop=4) for ident in STATE_HANDLERS]
    for state in list(range(0, 27)) + [0xFFFF, 0x10017, 0x8000, 0x7FFF]:
        argument = (0x12340005, 0xFFFE, 0, 0x8000)[state % 4]
        vectors.append(run(0x00698A08, 362, [], stubs, rets, ecx=PLAYER, stack=[state, argument]))
    return vectors


# 0x00698CD0, 0x00698F10: the 0x3F set-position and 0x43 attack-start subcommand receivers.

def receiver_vectors():
    vectors = []

    def position(allowed, player, words, floats=(1.5, -2.25, 30.0), flags30=0x00100000, warp=0x40400000):
        rets = {0x006A9B68: [allowed], 0x0068D5A8: [player], 0x0080C2DC: [warp], 0x006A1AC0: [0x99]}
        stubs = [ecx_stub(rets, 0x006A9B68, deref=[("ecx", 0x18)]), stub(rets, 0x0068D5A8, args=1), stub(rets, 0x0080C2DC, args=1),
                 Stub(0x007BA924, regs=("ecx",), args=1, pop=4), ecx_stub(rets, 0x006A1AC0, args=1, pop=4)]
        cells = {0: ("b", 0x3F), 1: ("b", 6)}
        for k, w in enumerate(words):
            cells[2 + 2 * k] = ("h", w)
        cells.update({0xC: floats[0], 0x10: floats[1], 0x14: floats[2]})
        regions = [(PACKET, blob(0x18, cells)), (PLAYER, blob(0x70, {0x30: flags30})), (PLAYER + 0x33C, dword(0x00000011)),
                   (PLAYER + 0x3EC, blob(8))]
        vectors.append(run(0x00698CD0, 266, regions, stubs, rets, stack=[PACKET]))

    position(0, PLAYER, (2, 1, 0x100, 3, 4))
    position(1, 0, (2, 1, 0x100, 3, 4))
    position(1, PLAYER, (2, 1, 0x100, 3, 4), flags30=0)
    position(1, PLAYER, (5, 0, 0x8000, 0xFFFF, 0xFFFF), flags30=0xFFFFFFFF)
    position(1, PLAYER, (5, 0x101, 0x7FFF, 0, 0xFFFF), floats=(NAN, 0.0, -1.0))
    position(1, PLAYER, (5, 1, 0x4000, 0xFFFF, 7))

    def attack(allowed, player, live, ready, flags328=0, words=(1, 0x8001, 0x2345)):
        rets = {0x006A9BD8: [allowed], 0x0068D5A8: [player], 0x00693468: [live], 0x0068A3FC: [ready], 0x006A0EB8: [0x123]}
        stubs = [ecx_stub(rets, 0x006A9BD8, deref=[("ecx", 8)]), stub(rets, 0x0068D5A8, args=1), stub(rets, 0x00693468, args=1),
                 ecx_stub(rets, 0x0068A3FC), ecx_stub(rets, 0x006A0EB8, args=1, pop=4)]
        cells = {0: ("b", 0x43), 1: ("b", 2), 2: ("h", words[0]), 4: ("h", words[1]), 6: ("h", words[2])}
        regions = [(PACKET, blob(8, cells)), (PLAYER + 0x328, dword(flags328)), (PLAYER + 0x3FC, dword(0x11111111)),
                   (PLAYER + 0x8A4, blob(4))]
        vectors.append(run(0x00698F10, 151, regions, stubs, rets, stack=[PACKET]))

    attack(0, PLAYER, 1, 1)
    attack(1, 0, 1, 1)
    attack(1, PLAYER, 0, 1)
    attack(1, PLAYER, 1, 0)
    attack(1, PLAYER, 1, 7, flags328=0x8000)
    attack(1, PLAYER, 1, 7, flags328=0x200)
    attack(1, PLAYER, 1, 7, flags328=0xFFFF7DFF)
    attack(1, PLAYER, 1, 1, words=(3, 0x7FFF, 0xFFFF))
    return vectors


# 0x00698FA8, 0x00699058, 0x00699248: the attack combo step, its hit counting and the 0x46 hit-list packet.

def combo_stubs(rets):
    return [stub(rets, 0x007A8CB8, args=2), ecx_stub(rets, 0x006A2AD4), ecx_stub(rets, 0x007AA484), ecx_stub(rets, 0x00699384),
            ecx_stub(rets, 0x0069941C), ecx_stub(rets, 0x0069792C, args=1, pop=4), ecx_stub(rets, 0x00687670),
            stub(rets, 0x006AC48C, args=1, st0=True), ecx_stub(rets, 0x007AAA30, args=1, pop=4), ecx_stub(rets, 0x006A2FB4, args=1, pop=4),
            ecx_stub(rets, 0x0068A3FC), ecx_stub(rets, 0x006A3004, args=1, pop=4), ecx_stub(rets, 0x00689B44), ecx_stub(rets, 0x006A2E30),
            Stub(0x008003E0, deref=[("ecx", 0x30)])]


def combo_regions(step=3, kind=2, hits=0, hit_word=0x10, timer=5, flags8ac=0, flagsb0=0x11, count=3, equipment=None):
    player = {0x1C: ("h", 0x0102), 0x60: 0x4000}
    tail = {0x8: flags8ac, 0xE: ("h", hit_word), 0x14: hits, 0x18: timer, 0x2C: count}
    for k in range(1, 11):
        tail[0x2C + 4 * k] = 0x00010000 * k + 0x100 + k
    regions = [(PLAYER, blob(0x70, player)), (PLAYER + 0xB0, dword(flagsb0)),
               (PLAYER + 0x328, blob(0x10, {4: ("h", kind), 8: ("h", step)})), (PLAYER + 0x3FC, dword(0x2000)),
               (PLAYER + 0x8A4, blob(0x58, tail))]
    if equipment is not None:
        kind_byte, mode, limit = equipment
        regions += [(EQUIPMENT + 0xF0, blob(8, {3: ("b", kind_byte), 4: ("b", mode)})), (EQUIPMENT + 0x1F4, blob(4, {0: ("b", limit)}))]
    return regions


def combo_vectors():
    vectors = []

    def go(entry, size, regions, **rets):
        table = {0x007A8CB8: [0x4321], 0x0069941C: [0x941C], 0x006AC48C: [fb(2.5)], 0x006A2FB4: [0x2FB4], 0x0069792C: [EQUIPMENT]}
        table.update({int(k[1:], 16): v for k, v in rets.items()})
        vectors.append(run(entry, size, regions, combo_stubs(table), table, ecx=PLAYER))

    # 0x00698FA8
    for step, hit in ((0, 0), (0, 1), (1, 0), (1, 3)):
        go(0x00698FA8, 175, combo_regions(step=step), x7AA484=[hit])
    for timer in (5, 1, 0, 0x80000000):
        go(0x00698FA8, 175, combo_regions(step=2, timer=timer, flagsb0=0xFFFFFFFF))
    go(0x00698FA8, 175, combo_regions(step=3, flags8ac=8), x687670=[8])
    for step in (4, 0xFFFF):
        go(0x00698FA8, 175, combo_regions(step=step))

    # 0x00699058, combo kind 8
    eq = (0x10, 0, 3)
    go(0x00699058, 494, combo_regions(flags8ac=8, equipment=eq), x687670=[0x10008])
    go(0x00699058, 494, combo_regions(equipment=eq), x687670=[8], x7AAA30=[0])
    go(0x00699058, 494, combo_regions(hits=0, equipment=eq), x687670=[8], x7AAA30=[1], x68A3FC=[0])
    go(0x00699058, 494, combo_regions(hits=2, kind=3, equipment=eq), x687670=[8], x7AAA30=[1])
    go(0x00699058, 494, combo_regions(hits=5, kind=1, equipment=(0x10, 0, 0xFF)), x687670=[8], x7AAA30=[1], x6A3004=[1])
    # 0x00699058, the other kinds: no weapon, and the weapon kind and mode pairs
    go(0x00699058, 494, combo_regions(), x687670=[3], x69792C=[0], x7AAA30=[0])
    go(0x00699058, 494, combo_regions(kind=3, hit_word=0xFFFF), x687670=[3], x69792C=[0], x7AAA30=[1])
    for kind_byte, mode in ((0x14, 1), (0x42, 2), (0x43, 0), (0x10, 1), (0x14, 0)):
        go(0x00699058, 494, combo_regions(kind=3, equipment=(kind_byte, mode, 2)), x687670=[0x18], x7AAA30=[1])
    for kind_byte, mode in ((0x14, 2), (0x42, 1), (0x43, 1)):
        go(0x00699058, 494, combo_regions(hits=2, kind=3, equipment=(kind_byte, mode, 2)), x687670=[0], x7AAA30=[1])
    go(0x00699058, 494, combo_regions(flags8ac=0xFFFFFFFF, equipment=(0x42, 1, 2)), x687670=[0])
    go(0x00699058, 494, combo_regions(equipment=(0x43, 1, 2)), x687670=[0], x7AAA30=[0])
    for hits, limit in ((0, 2), (0, 0), (1, 2), (5, 2), (-1, 0), (-4, 0), (8, 3), (11, 4)):
        go(0x00699058, 494, combo_regions(hits=hits, kind=3, flagsb0=0x22, equipment=(0x43, 1, limit)), x687670=[0], x7AAA30=[1])

    # 0x00699248
    go(0x00699248, 315, combo_regions(kind=2), x68A3FC=[0])
    go(0x00699248, 315, combo_regions(kind=2), x68A3FC=[1], x6A3004=[0])
    go(0x00699248, 315, combo_regions(kind=2), x68A3FC=[1], x6A3004=[1], x689B44=[1])
    go(0x00699248, 315, combo_regions(kind=2), x68A3FC=[1], x6A3004=[1], x689B44=[0])
    for count in (0, 3, 10, 11, -1, 0x80000000):
        go(0x00699248, 315, combo_regions(kind=3, count=count))
    go(0x00699248, 315, combo_regions(kind=3), x689B44=[5])
    go(0x00699248, 315, combo_regions(kind=1, count=7), x6A3004=[1])
    go(0x00699248, 315, combo_regions(kind=0xFFFF, count=1), x6A3004=[0])
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00698374_player_opacity_fade.json", fade_vectors())
    write("00698524_player_height_ramp.json", ramp_vectors())
    write("00698588_player_attached_task_conditions.json", marker_vectors())
    write("0069864C_player_step_speed_tuning.json", tuning_vectors())
    write("006986AC_player_saved_start_slot.json", saved_vectors())
    write("0069872C_android_trap_stock.json", trap_vectors())
    write("006989F0_player_state_entry.json", state_vectors())
    write("00698CD0_player_subcommand_receivers.json", receiver_vectors())
    write("00698FA8_player_attack_combo.json", combo_vectors())
