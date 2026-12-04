"""Batch 261, tag ec: 0x00699384..0x0069A2CC, the player combat sync members.

The motion step and combo window tick of the player frame (0x00699384, 0x0069941C), the attack and technique subcommand handlers (0x46, 0x44, 0x45,
0x47, 0x8D, 0x33 at 0x00699574, 0x00699CAC, 0x00699D50, 0x00699DF4, 0x0069A030, 0x0069A1E0), the revive request sender (0x0069A18C) and the player's
hit list virtual (slot 0x114, 0x006996F4). Every callee is a logging stub; virtual calls go through vtables in test memory whose slots point at
stubbed addresses (0x00402000..0x00402600). The stubs clamp their call counter at 15 so a callee called more than 16 times keeps returning its last
listed value. The hit report initializer (0x005E4AAC) zeroes its 0x14-byte record like the original. Every stub's return list is kept in the vector
under "ret_XXXXXXXX". The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, scenario

FPU = {"fpcw": 0x027F}
QNAN = 0x7FC00000
INF = 0x7F800000

PLAYER = 0x40200000
PLAYER_VTABLE = 0x40210000
PLAYER_HITBOX = 0x40220000
LEVEL_RECORD = 0x40230000
ITEM = 0x40240000
ITEM_VTABLE = 0x40250000
SECOND_PLAYER = 0x40260000
RECORD = 0x40300000
TARGETS = (0x40400000, 0x40410000, 0x40420000)
TARGET_VTABLE = 0x40480000
TARGET_HITBOXES = (0x40490000, 0x404A0000, 0x404B0000)

FN_ITEM_84 = 0x00402000
FN_TARGET_70 = 0x00402100
FN_TARGET_5C = 0x00402200
FN_TARGET_64 = 0x00402300
FN_TARGET_68 = 0x00402400
FN_PLAYER_134 = 0x00402500
FN_ITEM_70 = 0x00402600
FN_PLAYER_114 = 0x00402700

HIT_CONSTANTS = 0x0093DAD8
DRIFT_LIMIT = 0x0093DAEC
HIT_TABLES = 0x009CB9C0
LOCAL_PLAYER_ID = 0x00ACA374

IMAGE = {}

COUNTER_LOAD = b"\x8b\x15"
CLAMP = b"\x83\xfa\x0f\x76\x05\xba\x0f\x00\x00\x00"
ZERO_RECORD = b"\x31\xc0\x89\x01\x89\x41\x04\x89\x41\x08\x89\x41\x0c\x89\x41\x10"


class CombatSyncStub(Stub):
    """A logging stub whose call counter is clamped at 15 (so calls past the 16th return the last listed value); prefix is code run first."""

    def __init__(self, ident, prefix=b"", **options):
        super().__init__(ident, **options)
        self.prefix = prefix

    def code(self, page):
        """The plain stub body with the clamp after the counter load and the prefix in front."""
        raw = super().code(page)
        marker = COUNTER_LOAD + struct.pack("<I", page + 0x3C0) + b"\x8b\x04\x95"
        at = raw.index(marker) + 6
        extra = len(CLAMP) + len(self.prefix)
        if raw[0x380 - extra:0x380] != b"\xcc" * extra:
            raise ValueError("stub body too long")
        body = self.prefix + raw[:at] + CLAMP + raw[at:0x380 - extra]
        return body + raw[0x380:]


def stub(ident, rets, **options):
    """A clamped stub returning the listed values of rets[ident]."""
    return CombatSyncStub(ident, ret=rets.get(ident, [0]), **options)


def f32(value):
    """The bits of a single-precision value."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def spans(base, cells, ranges, seed=0x5A):
    """Regions of an object: only the (start, length) ranges of a blob holding the cells."""
    size = max(start + length for start, length in ranges)
    full = blob(size, cells, seed)
    return [(base + start, full[start:start + length]) for start, length in ranges]


def image(address, size):
    """A region holding the image bytes at a real global address."""
    return (address, bytes(IMAGE["read"](address, size)))


def merged(base, extra):
    """The return lists of base with those of extra replacing them."""
    return {**base, **extra}


def extras(rets):
    """The return lists kept in the vector."""
    return {"ret_%08X" % ident: [value & 0xFFFFFFFF for value in values] for ident, values in rets.items()}


# ---- 0x00699384 / 0x0069941C: the frame steps ----

def frame_stubs(rets):
    """The callees of the motion step and the combo window tick."""
    return [stub(0x00687670, rets, regs=("ecx",)),
            stub(0x007AAC60, rets, regs=("ecx",), args=2, pop=8, st0=True),
            stub(0x0077774C, rets, regs=("ecx",)),
            stub(0x00694198, rets, regs=("ecx",)),
            stub(0x00693844, rets, regs=("ecx",)),
            stub(0x00777724, rets, regs=("ecx",)),
            stub(0x006A3180, rets, regs=("ecx",)),
            stub(0x006A3190, rets, regs=("ecx",)),
            stub(0x0069792C, rets, regs=("ecx",), args=1, pop=4)]


def motion_step(rets, flags=0x20000000, state=0x20000000, word_b8=0x0012, word_ba=0x0012, limit=0):
    """One 0x00699384 scenario."""
    cells = {0xB0: flags, 0xB4: state, 0xB8: ("h", word_b8), 0xBA: ("h", word_ba)}
    regions = spans(PLAYER, cells, [(0xB0, 0x0C)]) + [(DRIFT_LIMIT, struct.pack("<I", limit))]
    return scenario(IMAGE["read"], 0x00699384, 152, regions, frame_stubs(rets), ecx=PLAYER, registers=dict(FPU), **extras(rets))


def combo_tick(rets, flags=0x10, window=0x00000100, item=None):
    """One 0x0069941C scenario; item is (byte 0xF3, byte 0xF4) or None for an empty weapon slot."""
    rets = dict(rets)
    rets.setdefault(0x0069792C, [ITEM if item else 0])
    regions = spans(PLAYER, {0xB0: flags, 0x8AC: window}, [(0xB0, 4), (0x8AC, 4)])
    if item:
        regions.append((ITEM + 0xF0, blob(8, {3: ("b", item[0]), 4: ("b", item[1])}, seed=0x77)))
    return scenario(IMAGE["read"], 0x0069941C, 183, regions, frame_stubs(rets), ecx=PLAYER, **extras(rets))


def frame_vectors():
    """Every branch of the motion step and the combo window tick."""
    vectors = []
    for pose in (0, 5, 6, 7, 9, 10, 0x10, 0x11, 0x12, 0xFFFF, 0xFFFFFFFA, 0x10009):
        vectors.append(motion_step({0x00687670: [pose], 0x007AAC60: [f32(1.0)], 0x00693844: [0], 0x00777724: [0x1234]}))
    for flags in (4, 0x44, 0x40, 0xFFFFFFFB, 0xFFFFFFBF):
        vectors.append(motion_step({0x00687670: [1], 0x007AAC60: [f32(1.0)], 0x00777724: [0x55]}, flags=flags))
    for b8, ba in ((0x0012, 0x0013), (0x8000, 0x0000), (0xFFFF, 0xFFFF), (0x8001, 0x8001)):
        vectors.append(motion_step({0x00687670: [2], 0x007AAC60: [f32(0.5)], 0x00777724: [7]}, word_b8=b8, word_ba=ba))
    for state in (0, 0xDFFFFFFF, 0x20000000, 0xFFFFFFFF, 0x20000001):
        vectors.append(motion_step({0x00687670: [3], 0x007AAC60: [f32(2.0)], 0x00777724: [9]}, state=state))
    for track in (f32(0.0), 0x80000000, f32(-1.0), f32(1.0), QNAN, 0x80000001, 0x00000001, INF, 0xFF800000):
        for near in (0, 1):
            for blocked in (0, 3):
                rets = {0x00687670: [0x20], 0x007AAC60: [track], 0x00694198: [near], 0x00693844: [blocked], 0x00777724: [0xABCD],
                        0x0077774C: [0x77]}
                vectors.append(motion_step(rets))
    for limit in (f32(-1.0), f32(2.0), QNAN):
        vectors.append(motion_step({0x00687670: [4], 0x007AAC60: [f32(1.0)], 0x00777724: [3]}, limit=limit))

    for pose in (0, 0x10000, 0x8, 0x10008, 1, 0xFFFF, 0x7FFF):
        for flags in (0x10, 0, 0xFFFFFFEF, 0xFFFFFFFF):
            vectors.append(combo_tick({0x00687670: [pose], 0x006A3180: [0x31], 0x006A3190: [0x32]}, flags=flags, item=(0x14, 2)))
    for window in (0, 1, 0xFFFFFFFE, 0x80000000):
        vectors.append(combo_tick({0x00687670: [0]}, flags=0x30, window=window))
    for kind in (0x14, 0x42, 0x43, 0x00, 0x15, 0x41, 0x44, 0xFF):
        for second in (0, 1, 2, 3):
            for flags in (0x10, 0):
                vectors.append(combo_tick({0x00687670: [5], 0x006A3180: [0x61], 0x006A3190: [0x62]}, flags=flags, item=(kind, second)))
    for flags in (0x10, 0x00):
        vectors.append(combo_tick({0x00687670: [5], 0x006A3190: [0x99]}, flags=flags, item=None))
    write("00699384_player_combat_sync_frame_steps.json", vectors)


# ---- the subcommand handlers ----

def handler_stubs(rets):
    """The callees of the subcommand handlers and the revive request sender."""
    return [stub(0x006A2E30, rets, regs=("ecx",)),
            stub(0x006A9C00, rets, regs=("ecx",), deref=[("ecx", 0x30)]),
            stub(0x006A9BD8, rets, regs=("ecx",), deref=[("ecx", 8)]),
            stub(0x006A9C48, rets, regs=("ecx",), deref=[("ecx", 0x30)]),
            stub(0x006A9CC0, rets, regs=("ecx",), deref=[("ecx", 8)]),
            stub(0x006A9ADC, rets, regs=("ecx",), deref=[("ecx", 8)]),
            stub(0x0068D5A8, rets, args=1),
            stub(0x00693468, rets, args=1),
            stub(0x0068A3FC, rets, regs=("ecx",)),
            stub(0x0069792C, rets, regs=("ecx",), args=1, pop=4),
            stub(FN_ITEM_70, rets, regs=("ecx",)),
            stub(FN_PLAYER_114, rets, regs=("ecx",), args=1, pop=4),
            stub(0x006904CC, rets, regs=("ecx",), args=1, pop=4),
            stub(0x006A0994, rets, regs=("ecx",), args=1, pop=4),
            stub(0x006A0624, rets, regs=("ecx",), args=1, pop=4),
            stub(0x006AD1E0, rets, regs=("ecx",)),
            stub(0x006AD144, rets, args=1),
            stub(0x006ACEC8, rets, regs=("ecx",), args=2, pop=8),
            stub(0x00699FD8, rets, regs=("ecx",), args=2, pop=8),
            stub(0x006AD1EC, rets, regs=("ecx",), args=1, pop=4),
            stub(0x0069FE2C, rets, regs=("ecx",), args=1, pop=4),
            stub(0x008003E0, rets, regs=("ecx",), deref=[("ecx", 8)]),
            stub(0x006EF8A4, rets, args=4, deref=[(2, 0x5C)])]


def record_bytes(words):
    """A record from (offset: value) cells over a 0x30-byte body."""
    return blob(0x30, words, seed=0x3C)


def handler(entry, size, rets, record, regions, stack=None):
    """One handler scenario with the record at RECORD."""
    regions = [(RECORD, record)] + regions
    return scenario(IMAGE["read"], entry, size, regions, handler_stubs(rets), stack=stack if stack is not None else [RECORD], **extras(rets))


def attack_hits_vectors():
    """0x00699574 (subcommand 0x46): the hit list copy and its follow-up."""
    vectors = []
    base = {0: 0x0C46 | (0x0003 << 16), 4: 3, 8: 0x00010101, 0xC: 0x00020202}
    for k in range(0x10, 0x30, 4):
        base[k] = 0x11110000 + k
    player = spans(PLAYER, {0: PLAYER_VTABLE}, [(0, 4), (0x8D0, 0x2C)], seed=0x44)
    tables = [(PLAYER_VTABLE + 0x110, blob(8, {4: FN_PLAYER_114})), (ITEM, struct.pack("<I", ITEM_VTABLE)),
              (ITEM_VTABLE + 0x70, struct.pack("<I", FN_ITEM_70))]
    regions = player + tables
    for valid, found, active, mode in ((0, 1, 1, 1), (1, 0, 1, 1), (1, 1, 0, 1), (1, 1, 1, 0)):
        rets = {0x006A9C00: [valid], 0x0068D5A8: [PLAYER if found else 0], 0x00693468: [active], 0x0068A3FC: [mode]}
        vectors.append(handler(0x00699574, 383, rets, record_bytes(base), regions))
    for item_result in (0, 1, 0x12345678):
        rets = {0x006A9C00: [1], 0x0068D5A8: [PLAYER], 0x00693468: [1], 0x0068A3FC: [1], 0x0069792C: [ITEM], FN_ITEM_70: [item_result]}
        vectors.append(handler(0x00699574, 383, rets, record_bytes(base), regions))
    for hit, after in ((0, 0), (0, 0x2F2F), (1, 5), (0xFFFF0000, 5)):
        rets = {0x006A9C00: [1], 0x0068D5A8: [PLAYER], 0x00693468: [1], 0x0068A3FC: [1], 0x0069792C: [0], FN_PLAYER_114: [hit],
                0x006904CC: [after]}
        vectors.append(handler(0x00699574, 383, rets, record_bytes(base), regions))
    for slot in (0x0000, 0x000B, 0xFFFF, 0x8000):
        record = dict(base)
        record[0] = 0x0C46 | (slot << 16)
        record[4] = 0xFFFFFFFF
        rets = {0x006A9C00: [1], 0x0068D5A8: [PLAYER], 0x00693468: [1], 0x0068A3FC: [1], FN_PLAYER_114: [0], 0x006904CC: [0]}
        vectors.append(handler(0x00699574, 383, rets, record_bytes(record), regions))
    return vectors


def attack_step_vectors():
    """0x00699CAC (subcommand 0x44) and 0x00699D50 (subcommand 0x45)."""
    vectors = []
    for entry, start in ((0x00699CAC, 0x006A0994), (0x00699D50, 0x006A0624)):
        for valid, found, active, mode in ((0, 1, 1, 1), (1, 0, 1, 1), (1, 1, 0, 1), (1, 1, 1, 0)):
            rets = {0x006A9BD8: [valid], 0x0068D5A8: [PLAYER if found else 0], 0x00693468: [active], 0x0068A3FC: [mode]}
            regions = spans(PLAYER, {0x328: 0}, [(0x328, 4), (0x3FC, 4), (0x8A4, 4)])
            vectors.append(handler(entry, 163, rets, record_bytes({0: 0x0002AA44, 4: 0x00010005}), regions))
        for lock in (0x200, 0x8000, 0x8200, 0xFFFF7DFF, 0x100):
            for heading, step in ((0x1234, 0x0002), (0x8000, 0xFFFF), (0xFFFF, 0x0000)):
                rets = {0x006A9BD8: [1], 0x0068D5A8: [PLAYER], 0x00693468: [1], 0x0068A3FC: [0x41], start: [0x5150]}
                regions = spans(PLAYER, {0x328: lock}, [(0x328, 4), (0x3FC, 4), (0x8A4, 4)])
                vectors.append(handler(entry, 163, rets, record_bytes({0: 0x0005AA44, 4: heading | (step << 16)}), regions))
    return vectors


def technique_vectors():
    """0x00699DF4 (subcommand 0x47): the technique cast and its target list."""
    vectors = []

    def run(rets, header, entries, lock=0):
        record = {0: 0x00040C47, 4: header}
        for k, value in enumerate(entries):
            record[8 + 4 * k] = value
        regions = spans(PLAYER, {0x328: lock}, [(0x328, 4), (0x460, 8), (0x480, 0x30)], seed=0x66)
        return handler(0x00699DF4, 483, rets, record_bytes(record), regions)

    good = {0x006A9C48: [1], 0x0068D5A8: [PLAYER], 0x0068A3FC: [1], 0x006AD1E0: [3], 0x006AD144: [1], 0x006ACEC8: [1], 0x0069FE2C: [0x2E2E]}
    for valid, found, mode in ((0, 1, 1), (1, 0, 1), (1, 1, 0)):
        rets = merged(good, {0x006A9C48: [valid], 0x0068D5A8: [PLAYER if found else 0], 0x0068A3FC: [mode]})
        vectors.append(run(rets, 0x02000505, [0x00010001, 0x00020002]))
    for lock in (0x200, 0x8000, 0x7DFF):
        vectors.append(run(merged(good, {0x0068A3FC: [0x51]}), 0x02000505, [0x00010001, 0x00020002], lock=lock))
    for technique in (0x00, 0x05, 0x0E, 0x7F, 0x80, 0xFF):
        for level in (0x00, 0x0E, 0x0F, 0x80, 0xFF):
            for sub, sub_ok in ((3, 1), (0xF3, 1), (0x7F, 0), (0x10, 0)):
                rets = merged(good, {0x006AD1E0: [sub], 0x006AD144: [sub_ok]})
                vectors.append(run(rets, technique | (level << 16) | (2 << 24), [0x00030003, 0x00040004]))
    for allowed in (0, 1, 0xFF00):
        vectors.append(run(merged(good, {0x006ACEC8: [allowed]}), 0x01000E03, [0x00050005]))
    for count in (0, 1, 3, 4, 5, 8, 9, 10, 11, 0xFF, 0x80):
        entries = [0x00100000 + 0x00010001 * k for k in range(10)]
        vectors.append(run(dict(good), 0x00000201 | (count << 24), entries))
    return vectors


def level_override_vectors():
    """0x0069A030 (subcommand 0x8D)."""
    vectors = []
    regions = spans(PLAYER, {}, [(0x460, 4)])
    for valid, found in ((0, 1), (1, 0), (1, 1)):
        for value in (0x00, 0x07, 0xFF):
            rets = {0x006A9CC0: [valid], 0x0068D5A8: [PLAYER if found else 0]}
            vectors.append(handler(0x0069A030, 86, rets, record_bytes({0: 0x0004028D, 4: 0x99887700 | value}), regions))
    return vectors


def revive_request_vectors():
    """0x0069A18C: the revive request sender."""
    vectors = []
    for found in (0, 1):
        for state in (0, 1, 2, 3, 0xFFFF, 0x10002):
            for slot, target in ((0x0003, 0x0001), (0x12340002, 0xFFFF0007)):
                rets = {0x0068D5A8: [PLAYER if found else 0], 0x008003E0: [0x8003]}
                regions = spans(PLAYER, {0x32C: state}, [(0x32C, 4)])
                vectors.append(handler(0x0069A18C, 81, rets, record_bytes({}), regions, stack=[slot, target]))
    return vectors


def revive_vectors():
    """0x0069A1E0 (subcommand 0x33): the revive of the local player."""
    vectors = []

    def run(rets, flags=0, owner=0x00000005, local=0x00000005, record=0x00070533):
        regions = spans(SECOND_PLAYER, {0x14: owner, 0x33C: flags}, [(0x14, 4), (0x33C, 4)])
        regions.append((LOCAL_PLAYER_ID, struct.pack("<I", local)))
        return handler(0x0069A1E0, 233, rets, record_bytes({0: record, 4: 0x00000002}), regions)

    for valid, first, second in ((0, 1, 1), (1, 0, 1), (1, 1, 0)):
        rets = {0x006A9ADC: [valid], 0x0068D5A8: [PLAYER if first else 0, SECOND_PLAYER if second else 0]}
        if not first:
            rets[0x0068D5A8] = [0]
        vectors.append(run(rets))
    for flags in (4, 0xFFFFFFFB, 0x04000000, 0xFFFFFFFF):
        vectors.append(run({0x006A9ADC: [1], 0x0068D5A8: [PLAYER, SECOND_PLAYER], 0x006EF8A4: [0x6E]}, flags=flags))
    for owner, local in ((5, 5), (5, 6), (0, 0), (0xFFFFFFFF, 0xFFFFFFFF), (0x80000005, 5)):
        for record in (0x00070533, 0xFFFF0533):
            vectors.append(run({0x006A9ADC: [1], 0x0068D5A8: [PLAYER, SECOND_PLAYER], 0x006EF8A4: [0x6E]}, owner=owner, local=local, record=record))
    return vectors


# ---- 0x006996F4: the hit list ----

def hit_stubs(rets):
    """The callees of the hit list virtual."""
    return [stub(0x007B9DF0, rets, args=2),
            stub(0x007B5290, rets, regs=("ecx",), args=2, pop=8),
            stub(0x006A2E8C, rets, regs=("ecx",)),
            stub(0x006A3250, rets, regs=("ecx",)),
            stub(0x0069792C, rets, regs=("ecx",), args=1, pop=4),
            stub(FN_ITEM_84, rets, regs=("ecx",)),
            stub(FN_TARGET_70, rets, regs=("ecx",), args=3, pop=0xC),
            stub(FN_TARGET_5C, rets, regs=("ecx",), args=2, pop=8, st0=True),
            stub(FN_TARGET_64, rets, regs=("ecx",), args=2, pop=8, st0=True),
            stub(FN_TARGET_68, rets, regs=("ecx",), args=2, pop=8),
            stub(FN_PLAYER_134, rets, regs=("ecx",), args=1, pop=4),
            stub(0x006931F8, rets),
            stub(0x006918B4, rets, regs=("ecx",), args=2, pop=8),
            CombatSyncStub(0x005E4AAC, prefix=ZERO_RECORD, regs=("ecx",)),
            stub(0x005E5098, rets, args=1, deref=[(0, 0x14)]),
            stub(0x007775C4, rets, regs=("ecx",), args=1, pop=4)]


def hit_list(rets, entries, count=None, scale=f32(1.0), cells=None, masks=(0x10, 0x10, 0x10), own_mask=0x10, item=(0x21, 0x22), level=20):
    """One 0x006996F4 scenario; entries are (target id word, hitbox index word) pairs."""
    player = {0: PLAYER_VTABLE, 0xA4: PLAYER_HITBOX, 0x116: ("h", 0), 0x2B4: LEVEL_RECORD, 0x2D4: ("h", 0), 0x32C: ("h", 0),
              0x8A4: ("h", 1), 0x8D0: len(entries) if count is None else count, 0x8FC: 0}
    for k, (ident, index) in enumerate(entries):
        player[0x8D4 + 4 * k] = ident | (index << 16)
    player.update(cells or {})
    regions = spans(PLAYER, player, [(0, 4), (0xA4, 4), (0x114, 4), (0x2B4, 4), (0x2D4, 4), (0x32C, 4), (0x8A4, 4), (0x8D0, 0x30)])
    regions += [(PLAYER_VTABLE + 0x134, struct.pack("<I", FN_PLAYER_134)), (PLAYER_HITBOX + 0x18, struct.pack("<I", own_mask)),
                (LEVEL_RECORD + 0x18, struct.pack("<I", level & 0xFFFFFFFF)),
                (TARGET_VTABLE + 0x5C, blob(0x18, {0: FN_TARGET_5C, 8: FN_TARGET_64, 0xC: FN_TARGET_68, 0x14: FN_TARGET_70})),
                (ITEM, struct.pack("<I", ITEM_VTABLE)), (ITEM + 0xF0, blob(8, {3: ("b", item[0]), 4: ("b", item[1])}, seed=0x77)),
                (ITEM_VTABLE + 0x84, struct.pack("<I", FN_ITEM_84)), image(HIT_CONSTANTS, 0x18), image(HIT_TABLES, 0x50)]
    for target, table in zip(TARGETS, TARGET_HITBOXES):
        regions += [(target, struct.pack("<I", TARGET_VTABLE)), (target + 0xA4, struct.pack("<I", table)),
                    (table, blob(0x84, {0x18 + 0x2C * k: masks[k] for k in range(3)}, seed=0x13))]
    return scenario(IMAGE["read"], 0x006996F4, 1462, regions, hit_stubs(rets), ecx=PLAYER, stack=[scale], registers=dict(FPU), **extras(rets))


def hit_vectors():
    """Every branch of the hit list virtual."""
    vectors = []
    one = [(0x1001, 1)]
    hit = {0x007B9DF0: [TARGETS[0]], 0x006A2E8C: [0, 0], 0x006A3250: [1], FN_TARGET_70: [1], FN_TARGET_5C: [f32(37.75)], 0x0069792C: [ITEM],
           0x006931F8: [199]}

    # the count guard and the empty loop
    for count in (0, 0xFFFFFFFF, 11, 0x80000000, 10):
        vectors.append(hit_list({0x007B9DF0: [0]}, [(0x1000 + k, 0) for k in range(10)], count=count))
    # a missing target, the mode-2 gate and the hitbox mask test repeat the same entry
    vectors.append(hit_list(merged(hit, {0x007B9DF0: [0, TARGETS[1]]}), [(0x1001, 1), (0x1002, 2)]))
    for flag, mode, allowed in ((1, 2, 0), (1, 2, 1), (0, 2, 0), (1, 1, 0), (0xFFFFFFFF, 0xFFFF, 0), (1, 0x10002, 0)):
        rets = merged(hit, {0x007B5290: [allowed]})
        vectors.append(hit_list(rets, one, cells={0x8FC: flag, 0x32C: ("h", mode)}))
    for own, other in ((0x10, 0x12), (0x10, 0x14), (0x10, 0x11), (0x10, 0x18), (0xFF, 0xF9), (0, 0)):
        vectors.append(hit_list(merged(hit, {0x007B9DF0: [TARGETS[0], TARGETS[1]]}), [(0x1001, 1), (0x1002, 0)], masks=(0x10, other, 0x10),
                                own_mask=own))

    # the combo state 2 pre-check: no item, the item's veto, the 0x2D4 word against 0.0
    for item_ok, word in ((None, 0), (1, 0), (0, 0xFFFF), (0, 0), (0, 5), (0, 0x8000), (0, 0x7FFF)):
        rets = merged(hit, {0x006A2E8C: [2, 0], 0x0069792C: [0 if item_ok is None else ITEM, ITEM, ITEM]})
        if item_ok is not None:
            rets[FN_ITEM_84] = [item_ok]
        vectors.append(hit_list(rets, one, cells={0x2D4: ("h", word)}))

    # the hit outcome per second combo state, the damage float and the level clamp
    for state in (0, 1, 2, 3, 0xFFFF, 0x10001):
        for action, step in ((0, 0), (1, 1), (2, 2)):
            rets = merged(hit, {0x006A2E8C: [0, state], 0x006A3250: [step], FN_TARGET_64: [f32(4.5)]})
            vectors.append(hit_list(rets, [(0x1001, 2)], cells={0x8A4: ("h", action)}))
    for state in (0, 1):
        for damage in (f32(37.75), f32(-3.5), f32(0.0), f32(1e10), QNAN, f32(2.5e9), f32(-2.5e9), f32(0.99), f32(-0.99), INF):
            rets = merged(hit, {0x006A2E8C: [0, state], FN_TARGET_5C: [damage]})
            vectors.append(hit_list(rets, one))
        for level, caps in ((-5, [199]), (0, [199]), (198, [199]), (199, [199]), (200, [199]), (300, [250, 180]), (220, [250, 1]),
                            (5, [-1, -1]), (0x7FFFFFFF, [199])):
            rets = merged(hit, {0x006A2E8C: [0, state], 0x006931F8: caps, FN_TARGET_5C: [f32(300.0)]})
            vectors.append(hit_list(rets, one, level=level))
        for scale in (f32(1.0), f32(0.5), QNAN, f32(-2.0), f32(3.0e38)):
            rets = merged(hit, {0x006A2E8C: [0, state]})
            vectors.append(hit_list(rets, one, scale=scale, cells={0x8A4: ("h", 2)}))
        for item, kind in ((0, None), (ITEM, (0x00, 0xFF)), (ITEM, (0x81, 0x7F))):
            rets = merged(hit, {0x006A2E8C: [0, state], 0x0069792C: [item]})
            vectors.append(hit_list(rets, one, item=kind or (0, 0)))

    # the miss modes and the combo state 2 follow-up
    for mode in (0xFFFF, 0, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 0x8000):
        for state in (0, 2):
            rets = merged(hit, {FN_TARGET_70: [0, 1], 0x006A2E8C: [0, state], 0x006A3250: [2]})
            vectors.append(hit_list(rets, one, cells={0x116: ("h", mode)}))
    for second, item in ((0, ITEM), (1, ITEM), (1, 0), (0x100, ITEM)):
        for step in (0, 1, 2):
            rets = merged(hit, {FN_TARGET_70: [0, second], 0x006A2E8C: [0, 2], 0x006A3250: [step], 0x0069792C: [item],
                                FN_TARGET_5C: [f32(55.5)]})
            vectors.append(hit_list(rets, one, cells={0x116: ("h", 1), 0x8A4: ("h", step)}))
    for damage, level in ((f32(-7.25), 3), (QNAN, 0), (f32(1e12), 50)):
        rets = merged(hit, {FN_TARGET_70: [0, 1], 0x006A2E8C: [0, 2], FN_TARGET_5C: [damage]})
        vectors.append(hit_list(rets, one, cells={0x116: ("h", 2)}, level=level))

    # several entries mixing every path, and the full ten-entry list
    rets = {0x007B9DF0: [TARGETS[0], TARGETS[1], 0, TARGETS[2], TARGETS[2]], 0x006A2E8C: [0, 1, 0, 2, 2, 0, 0], 0x006A3250: [0, 2, 1],
            FN_TARGET_70: [1, 1, 0, 1], FN_TARGET_5C: [f32(10.0), f32(20.5), f32(30.25)], FN_TARGET_64: [f32(1.5)], 0x0069792C: [ITEM, 0, ITEM],
            0x006931F8: [199], 0x007775C4: [0]}
    vectors.append(hit_list(rets, [(0x1001, 0), (0x1002, 1), (0x1003, 2), (0x1004, 0)], cells={0x116: ("h", 1)}))
    rets = {0x007B9DF0: [TARGETS[k % 3] for k in range(10)], 0x006A2E8C: [0, 1], 0x006A3250: [1], FN_TARGET_70: [1],
            FN_TARGET_5C: [f32(12.0 + k) for k in range(10)], 0x0069792C: [ITEM], 0x006931F8: [199]}
    vectors.append(hit_list(rets, [(0x2000 + k, k % 3) for k in range(10)], masks=(0x10, 0x10, 0x10)))
    rets = {0x007B9DF0: [TARGETS[0]], 0x006A2E8C: [0, 2], 0x006A3250: [2], FN_TARGET_70: [0, 1], FN_TARGET_5C: [f32(9.0)], 0x0069792C: [ITEM],
            0x006931F8: [199]}
    vectors.append(hit_list(rets, [(0x3000 + k, 0) for k in range(10)], cells={0x116: ("h", 2)}))
    write("006996F4_player_combat_sync_hit_list.json", vectors)


def generate(read):
    """Write the batch 261 tag ec fixtures."""
    IMAGE["read"] = read
    frame_vectors()
    handlers = attack_hits_vectors() + attack_step_vectors() + technique_vectors() + level_override_vectors() + revive_request_vectors()
    handlers += revive_vectors()
    write("00699574_player_combat_sync_subcommands.json", handlers)
    hit_vectors()
