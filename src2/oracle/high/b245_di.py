"""Batch 245, tag di: 0x00686984 and 0x006871F0..0x00687EF8, the player object state routines (control mode, base data copies,
body motion refresh, action end, and the inventory item intake).

Callees outside the ranges are logging stubs (every virtual call target too). The in-range functions run for real in the fixtures.
Every stub's non-default return list is kept in the vector under "retXXXXXXXX" and every stub fill under "fillXXXXXXXX" for the replay.
The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
IMAGE = {}

P = 0x40200000
BODY = 0x40210000
BVT = 0x40211000
PVT = 0x40212000
MOTIONS = 0x40220000
MOTION_RECORD = 0x40230000
INV = 0x40250000
METSEL = 0x40255000
CHAR = 0x40260000
KEYBUF = 0x40270000
ITEMS = [0x40280000, 0x40281000, 0x40282000]
IVT = 0x40288000
HOLDER = 0x40290000
HVT = 0x40291000
ENTRY = 0x40292000
LOCAL_TAG = 0x40AA0001

SIZES = {0x686984: 148, 0x6871F0: 341, 0x687348: 132, 0x6873CC: 208, 0x68749C: 130, 0x687520: 63, 0x687560: 63, 0x6875A0: 110,
         0x687610: 79, 0x687660: 15, 0x687670: 18, 0x687684: 44, 0x6876B0: 56, 0x6876E8: 199, 0x6877B0: 21, 0x6877C8: 13,
         0x6877D8: 300, 0x687904: 755, 0x687BF8: 78, 0x687C70: 37, 0x687C98: 149, 0x687D30: 85, 0x687D88: 204, 0x687E54: 44}

# virtual call targets: (slot, ident, argument count)
BODY_SLOTS = [(0x0C, 0x700010, 1), (0x10, 0x700020, 3), (0x14, 0x700030, 2), (0x58, 0x700040, 0), (0x130, 0x700050, 0)]
PLAYER_SLOTS = [(0xB8, 0x700100, 0), (0xBC, 0x700110, 0), (0xC0, 0x700120, 0), (0xC4, 0x700130, 0), (0xC8, 0x700140, 1),
                (0xCC, 0x700150, 0), (0xD0, 0x700160, 0), (0xD4, 0x700170, 2), (0xD8, 0x700180, 2)]
ITEM_SLOTS = [(0x48, 0x700200, 0), (0x6C, 0x700210, 0), (0x7C, 0x700220, 0), (0x88, 0x700230, 0)]
HOLDER_SLOTS = [(0x88, 0x700240, 0), (0x90, 0x700250, 1)]


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def noise(size, seed):
    """Recognizable, position-dependent filler."""
    return bytes(((index * 0x1F + seed * 0x35 + 0x11) ^ (index >> 3)) & 0xFF for index in range(size))


def pack(size, value):
    """One field value as little-endian bytes of the given size."""
    return (fb(value) & ((1 << (8 * size)) - 1)).to_bytes(size, "little")


def fields(base, spec, vals=None, seed=1):
    """Regions for the (offset, size) fields of one object: noise filled, with the named offsets set."""
    vals = dict(vals or {})
    regions, end = [], -1
    for offset, size in sorted(spec):
        assert offset >= end, hex(offset)
        end = offset + size
        data = bytearray(noise(size, offset + seed))
        if offset in vals:
            value = vals.pop(offset)
            if isinstance(value, (bytes, bytearray)):
                data[:] = value
            else:
                data[:] = pack(size, value)
        regions.append((base + offset, bytes(data)))
    assert not vals, "values outside the fields: " + ", ".join(hex(k) for k in vals)
    return regions


def blob(base, size, cells=None, seed=1):
    """One region of noise with (offset: value) cells set; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(noise(size, seed))
    for offset, value in (cells or {}).items():
        width = 4
        if isinstance(value, tuple):
            width, value = {"h": 2, "b": 1}[value[0]], value[1]
        data[offset: offset + width] = pack(width, value)
    return (base, bytes(data))


def merge_fields(*lists):
    """The (offset, size) fields of several lists, the larger size where an offset repeats."""
    sizes = {}
    for items in lists:
        for offset, size in items:
            sizes[offset] = max(sizes.get(offset, 0), size)
    return sorted(sizes.items())


def vtable(base, slots, size=None):
    """A vtable region holding the stub idents at their slots (zero elsewhere)."""
    size = size or max(slot for slot, _, _ in slots) + 4
    data = bytearray(size)
    for slot, ident, _ in slots:
        struct.pack_into("<I", data, slot, ident)
    return (base, bytes(data))


def dwords(*values):
    """Dwords packed back to back."""
    return b"".join(dword(fb(v)) for v in values)


CATALOG = {
    0x695F28: dict(regs=("ecx",)),
    0x685F9C: dict(regs=("ecx",)),
    0x696454: dict(regs=("ecx",)),
    0x6960E4: dict(regs=("ecx",), args=1, pop=4),
    0x77A1F4: dict(regs=("ecx",)),
    0x69D1BC: dict(regs=("ecx",)),
    0x7AA624: dict(regs=("ecx",), args=3, pop=12),
    0x6A7B64: dict(regs=("ecx",)),
    0x6A7B80: dict(regs=("ecx",)),
    0x807D60: dict(),
    0x82D7B0: dict(),
    0x8316B4: dict(regs=("ecx", "edx"), deref=[("edx", 12)]),
    0x82D8BC: dict(regs=("ecx", "edx")),
    0x7AAB2C: dict(regs=("ecx",), args=3, pop=12),
    0x82DA80: dict(),
    0x698A08: dict(regs=("ecx",), args=2, pop=8),
    0x69CB24: dict(regs=("ecx",)),
    0x697988: dict(args=1),
    0x69D554: dict(regs=("ecx",)),
    0x68BE84: dict(),
    0x68600C: dict(regs=("ecx",)),
    0x5C3A80: dict(args=1),
    0x69792C: dict(regs=("ecx",), args=1, pop=4),
    0x5C502C: dict(args=2),
    0x5C425C: dict(regs=("ecx",), args=1, pop=4),
    0x6A4E50: dict(regs=("ecx",), args=1, pop=4, deref=[(0, 0x14)]),
    0x6A60DC: dict(regs=("ecx",)),
    0x5CABA4: dict(args=1),
    0x6A3D24: dict(regs=("ecx",), args=1, pop=4),
    0x6A3DE4: dict(regs=("ecx",), args=1, pop=4),
    0x5C4F94: dict(regs=("ecx",), args=1, pop=4),
    0x8172D4: dict(regs=("ecx",), args=1, pop=4),
    0x5C4F2C: dict(regs=("ecx",), args=1, pop=4),
    0x5C4F78: dict(regs=("ecx",)),
    0x770D30: dict(regs=("ecx",), args=1, pop=4),
    0x814298: dict(args=4),
    0x6A8F4C: dict(regs=("ecx",)),
    0x6A8EB0: dict(regs=("ecx",)),
    0x5C5064: dict(regs=("ecx",)),
    0x5D24B0: dict(regs=("ecx",), deref=[("ecx", 0x14)]),
    0x5D29B0: dict(regs=("ecx",), deref=[("ecx", 0x14)]),
    0x7A62F4: dict(regs=("ecx",)),
    0x7A9E24: dict(regs=("ecx",), args=1, pop=4),
    0x696038: dict(regs=("ecx",)),
    0x698678: dict(regs=("ecx",)),
}
for _slots in (BODY_SLOTS, PLAYER_SLOTS, ITEM_SLOTS, HOLDER_SLOTS):
    for _slot, _ident, _count in _slots:
        CATALOG[_ident] = dict(regs=("ecx",), args=_count, pop=4 * _count)


def run(entry, regions, rets=None, fills=None, stores=None, ecx=P, stack=(), **extra):
    """One scenario: every callee is a stub; rets/fills/stores override the defaults per ident and are kept for the replay."""
    rets, fills, stores = rets or {}, fills or {}, stores or {}
    stubs = []
    for ident, shape in CATALOG.items():
        stub = Stub(ident, ret=rets.get(ident, 0), stores=stores.get(ident, ()), **shape)
        if ident in fills:
            stub.fills = [(0, fills[ident])]
        stubs.append(stub)
    for ident, values in rets.items():
        values = list(values) if isinstance(values, (list, tuple)) else [values]
        extra["ret%08X" % ident] = [v & 0xFFFFFFFF for v in (values + [values[-1]] * 16)[:16]]
    for ident, data in fills.items():
        extra["fill%08X" % ident] = [data.hex()]
    for ident, pairs in stores.items():
        extra["store%08X" % ident] = [[a, v & 0xFFFFFFFF] for a, v in pairs]
    return scenario(IMAGE["read"], entry, SIZES[entry], regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# ---- 0x00686984: the control mode ----

def mode_vectors():
    """0x00686984: every mode band, the refresh result 1 and not 1."""
    vectors = []
    spec = [(0x30, 4), (0x32C, 2), (0x3F4, 4)]
    modes = [-5, -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 0x7FFFFFFF, -0x80000000]
    for mode in modes:
        for refresh in (1, 0):
            regions = fields(P, spec, {0x30: 0x01020304, 0x32C: 0x55AA, 0x3F4: 0x12345678})
            vectors.append(run(0x686984, regions, {0x685F9C: [refresh]}, stack=[mode]))
    for mode in (4, 5, 6, 7, 3):
        for refresh in (2, 0x80000001, 0xFFFFFFFF):
            vectors.append(run(0x686984, fields(P, spec, {0x30: 0xFFFFFFFF}), {0x685F9C: [refresh]}, stack=[mode]))
    return vectors


# ---- 0x006871F0, 0x00687348, 0x00687520: the record copies ----

COPY_WORDS = [(0x1C, 0x00), (0x2E, 0x02), (0x32E, 0x20), (0x334, 0x22), (0x904, 0x78), (0x906, 0x7A), (0x808, 0x98), (0x80A, 0x9A)]
COPY_DWORDS = [(0x30, 0x04), (0x5C, 0x14), (0x60, 0x18), (0x64, 0x1C), (0xEB0, 0x68), (0xEB4, 0x6C), (0x8FC, 0x70), (0x900, 0x74),
               (0x908, 0x7C), (0x90C, 0x80), (0x910, 0x84), (0x914, 0x88), (0x918, 0x8C), (0x91C, 0x90), (0x92C, 0x94),
               (0x80C, 0x9C), (0x810, 0xA0), (0x814, 0xA4), (0x818, 0xA8), (0x3EC, 0xAC), (0x3F0, 0x4A8), (0x33C, 0xB0), (0x3C8, 0x64)]


def base_data_vectors():
    """0x006871F0: the base data copy under different fillers."""
    vectors = []
    p_spec = [(d, 2) for d, _ in COPY_WORDS] + [(d, 4) for d, _ in COPY_DWORDS]
    # the record fields: the 16-bit sources and the 32-bit sources overlap (0x64 is a source of 0x3C8 and the middle of 0x60..0x64 block)
    r_spec = sorted({(s, 2) for _, s in COPY_WORDS} | {(s, 4) for _, s in COPY_DWORDS})
    # 0x1C..0x23 words and dwords are disjoint; the 0x64 dword sits inside no other source
    for seed in (1, 2, 3, 4):
        vectors.append(run(0x6871F0, fields(P, p_spec, seed=seed) + fields(CHAR, r_spec, seed=seed + 40), stack=[CHAR]))
    vectors.append(run(0x6871F0, fields(P, p_spec, seed=9) + fields(CHAR, r_spec, {s: 0xFFFFFFFF for _, s in COPY_DWORDS} | {s: 0xFFFF for _, s in COPY_WORDS}, seed=9), stack=[CHAR]))
    vectors.append(run(0x6871F0, fields(P, p_spec, {d: 0xFFFFFFFF for d, _ in COPY_DWORDS}, seed=5) + fields(CHAR, r_spec, {s: 0 for _, s in COPY_DWORDS} | {s: 0 for _, s in COPY_WORDS}, seed=5), stack=[CHAR]))
    return vectors


def character_vectors():
    """0x00687348: the character record copy and the flagged handlers it ends with."""
    vectors = []
    p_spec = [(0, 4), (0x2C0, 2), (0x2C2, 2), (0x30, 4), (0x334, 2), (0x384, 5)]
    r_spec = [(0x22, 6), (0x243, 1), (0x25F, 1), (0x27B, 1), (0x297, 1), (0x2B3, 1)]
    for index, flags in enumerate((0, 0x7F, 0x05, 0x2A, 0x41, 0xFFFFFF80, 0xFFFFFFFF, 0x10)):
        regions = fields(P, p_spec, {0: PVT, 0x30: flags}, seed=index) + fields(CHAR, r_spec, seed=index + 3)
        regions.append(vtable(PVT, PLAYER_SLOTS))
        vectors.append(run(0x687348, regions, {0x6960E4: [0]}, stack=[CHAR]))
    return vectors


def spawn_vectors():
    """0x00687520: the spawn position copy, with the anchor changed by the callee."""
    vectors = []
    p_spec = [(0x38, 4), (0x3C, 4), (0x40, 4), (0x44, 4), (0x48, 4), (0x4C, 4), (0x788, 4), (0x78C, 4)]
    r_spec = [(8, 4), (0xC, 4), (0x10, 4)]
    for index in range(3):
        regions = fields(P, p_spec, seed=index) + fields(CHAR, r_spec, {8: 0x3F800000 + index, 0xC: fb(-2.5), 0x10: 0x41200000 + index}, seed=index + 7)
        vectors.append(run(0x687520, regions, stack=[CHAR]))
    regions = fields(P, p_spec, seed=5) + fields(CHAR, r_spec, {8: 0x11111111, 0xC: 0x22222222, 0x10: 0x33333333}, seed=8)
    vectors.append(run(0x687520, regions, stores={0x77A1F4: [(P + 0x38, 0xAAAA0001), (P + 0x40, 0xBBBB0002)]}, stack=[CHAR]))
    regions = fields(P, p_spec, seed=6) + fields(CHAR, r_spec, {8: 0x44444444, 0xC: 0x55555555, 0x10: 0x66666666}, seed=9)
    vectors.append(run(0x687520, regions, stores={0x77A1F4: [(P + 0x38, 0), (P + 0x40, 0xFFFFFFFF)]}, stack=[CHAR]))
    return vectors


# ---- 0x006873CC, 0x0068749C: the state handlers ----

def handler_vectors():
    """0x006873CC (every flag combination) and 0x0068749C (every code)."""
    vectors = []
    for combo in range(128):
        flags = combo | (0xFFFFFF80 if combo % 3 == 0 else 0x12345600 if combo % 3 == 1 else 0)
        regions = fields(P, [(0, 4), (0x30, 4)], {0: PVT, 0x30: flags}) + [vtable(PVT, PLAYER_SLOTS)]
        vectors.append(run(0x6873CC, regions))
    for code in list(range(0, 0x15)) + [0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE, 0x11, 0x112]:
        for argument in (0, 0x1234ABCD):
            regions = fields(P, [(0, 4)], {0: PVT}) + [vtable(PVT, PLAYER_SLOTS)]
            vectors.append(run(0x68749C, regions, stack=[code & 0xFFFFFFFF, argument]))
    return vectors


# ---- the body object routines: 0x00687560..0x006876E8, 0x00687D30, 0x00687D88 ----

BODY_FIELDS = [(0x1C, 2), (0x30, 4), (0x32C, 2), (0x33C, 4), (0x3F0, 4), (0x38C, 4), (0xE0, 4), (0x961, 1), (0x92C, 4), (0xB8, 2), (0xB0, 4),
               (0x6DC, 4), (0x38, 12), (0x60, 4), (0xF8, 4), (0xD8, 4), (0xC8, 4), (0xF4, 2), (0xC4, 4), (0xC0, 4), (0xB4, 4), (0, 4)]


def body_regions(vals=None, motion=None, record=None, seed=1, tag=None, globals_=True, p_fields=BODY_FIELDS):
    """The player, its body object and vtables, the motion entries, the motion record and the globals the body routines read."""
    p_vals = {0: PVT, 0x38C: BODY, 0xF8: MOTION_RECORD, 0x3F0: LOCAL_TAG, 0x32C: 2, 0x1C: 3, 0x30: 0, 0x33C: 0x0F, 0x92C: 1, 0xB8: 1, 0xB0: 0xFFFFFFFF,
              0x961: 1, 0xD8: 0x1234, 0xC0: fb(10.0), 0x60: 0x4000} | (vals or {})
    regions = fields(P, p_fields, p_vals, seed)
    regions.append(vtable(PVT, PLAYER_SLOTS))
    regions += fields(BODY, [(0, 4), (4, 4)], {0: BVT, 4: 0x7B7B7B7B}, seed + 1)
    regions.append(vtable(BVT, BODY_SLOTS))
    regions.append(blob(MOTIONS, 0x80, motion, seed + 2))
    regions += fields(MOTION_RECORD, [(4, 4), (0xA, 2)], record or {4: 100, 0xA: 0x1230}, seed + 3)
    if globals_:
        regions += [(0xA94250, dword(0x500000)), (0xAAFCA0, dword(tag if tag is not None else LOCAL_TAG)), (0x93C670, IMAGE["read"](0x93C670, 8))]
    return regions


def selector_vectors():
    """0x006875A0: every signed byte class and the high/negative bytes."""
    vectors = []
    for value in list(range(0, 14)) + [0x7F, 0x80, 0xFF, 0xFE, 0xF5]:
        regions = fields(P, [(0x38C, 4), (0x961, 1)], {0x38C: BODY, 0x961: value}) + fields(BODY, [(4, 4)], {4: 0x99999999})
        vectors.append(run(0x6875A0, regions))
    return vectors


def getter_vectors():
    """0x00687660 and 0x00687670: the body state reads (the 16-bit pose is sign-extended)."""
    vectors = []
    regions = fields(P, [(0x38C, 4)], {0x38C: BODY})
    for value in (0, 5, 6, 0x12345):
        vectors.append(run(0x687660, regions, {0x6A7B64: [value]}))
    for value in (0, 0x12, 0x7FFF, 0x8000, 0x18000, 0xFFFF, 0xFFFFFFFF, 0x7FFFFFFF):
        vectors.append(run(0x687670, regions, {0x6A7B80: [value]}))
    return vectors


def motion_vectors():
    """0x00687610: the motion table lookup, with the pose sign-extended."""
    vectors = []
    spec = [(0x38C, 4)]
    for variant, pose, table, frames, speed in ((0, 0, 0x1000, 0x2000, 3), (4, 0x8001, 0x40220000, 0, 0xFFFFFFFF), (5, 0x18, 0, 0x80000000, 0x7FFFFFFF),
                                                  (1, 0xFFFF, 0xFFFFFFFF, 7, 0)):
        regions = fields(P, spec, {0x38C: BODY}) + fields(BODY, [(0, 4)], {0: BVT}) + [vtable(BVT, BODY_SLOTS)]
        vectors.append(run(0x687610, regions, {0x6A7B64: [variant], 0x6A7B80: [pose], 0x700030: [table], 0x700050: [frames], 0x69D1BC: [speed]}))
    return vectors


def refresh_vectors():
    """0x00687684 and 0x00687560: the body motion refresh (the pose reset, the model draw, the action end) and the slot rebinding."""
    vectors = []
    motion = {0x10: ('h', 0x0102), 0x14: 0x2000, 0x18: 0x3000, 0x1C: 0x4000, 0x20: 0x5000}
    for area in (0, 1):
        for state in (2, 1, 0x8002, 0x8000):
            for local in (True, False):
                for pose_ret in (0, 7):
                    regions = body_regions({0x32C: state, 0x3F0: LOCAL_TAG if local else LOCAL_TAG + 1, 0x30: 0x800 * (area + state % 2)}, motion)
                    rets = {0x807D60: [area], 0x6A7B80: [pose_ret, 3], 0x6A7B64: [2], 0x700030: [MOTIONS], 0x7A62F4: [1], 0x700040: [0x12345], 0x68BE84: [1]}
                    vectors.append(run(0x687684, regions, rets))
    for body in (0, 1, 5, 6, 8, 9, 10, 11, 12, 0x80, 0xFF):
        for area in (0, 1):
            slot = (3, 0x7FFF, 0xFFFF)[body % 3]
            regions = body_regions({0x961: body, 0x1C: slot, 0x32C: 2 if area else 1}, motion)
            rets = {0x807D60: [area], 0x6A7B80: [0, 9], 0x6A7B64: [body & 7], 0x700030: [MOTIONS], 0x7A62F4: [1], 0x68BE84: [0]}
            vectors.append(run(0x687560, regions, rets, stack=[0x13572468]))
    return vectors


def draw_vectors():
    """0x006876B0: the body model draw."""
    vectors = []
    for heading, record, size in ((0, 0x40230000, 0x500000), (0xC000, 0, 0xFFFFFFFF), (0x7FFFFFFF, 0x12345678, 0)):
        regions = fields(P, [(0x38, 12), (0x60, 4), (0xE0, 4), (0xF8, 4)], {0x60: heading, 0xE0: size, 0xF8: record})
        vectors.append(run(0x6876B0, regions))
    return vectors


def pose_vectors():
    """0x00687D30: the pose change guard (same pose, mode not active) and the change itself (with the motion entry reapplied)."""
    vectors = []
    motion = {0x10: ('h', 0x0102), 0x14: 0x2000, 0x18: 0x3000, 0x1C: 0x4000}
    spec = [(0x38C, 4), (0x1C, 2), (0xB8, 2)]
    for requested, current, active in ((0, 0, 1), (0, 5, 0), (0, 5, 1), (0x10005, 5, 1), (0xFFFF, 0, 1), (0xFFFF, 0xFFFFFFFF, 1), (0xFFFF8000, 0x8000, 1),
                                       (0x8000, 0xFFFF8000, 1), (0x7FFF, 0x7FFF, 1), (1, 0x10, 1), (0x12340012, 0x12, 1), (0x12, 0x12, 0)):
        regions = body_regions({0xB8: 1, 0x1C: 0x77}, motion)
        rets = {0x6A7B80: [current, 2], 0x7A62F4: [active], 0x6A7B64: [3], 0x700030: [MOTIONS]}
        vectors.append(run(0x687D30, regions, rets, stack=[requested]))
    return vectors


def entry_vectors():
    """0x00687D88: the motion entry selection and the unsigned-to-float conversion with its threshold compare."""
    vectors = []
    entry = lambda word, flags, extra: {0x10: ('h', word), 0x18: extra, 0x1C: flags}
    amounts = [0, 100, 0x1000001, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFEDCBA98]
    thresholds = [fb(0.0), fb(50.0), fb(1.0e9), fb(-1.0), NAN, INF, 0x80000000, fb(4294967296.0), fb(16777216.0), fb(2147483648.0)]
    rets = {0x6A7B64: [4], 0x6A7B80: [6], 0x700030: [MOTIONS]}
    for amount in amounts:
        for threshold in (fb(50.0), fb(1.0e9), fb(4294967296.0)):
            regions = body_regions({0xB8: 1, 0xC0: threshold, 0xB0: 0xFFFFFFFF}, entry(0xCAFE, 0, 0xDEADBEEF), {4: amount, 0xA: 0x1230})
            vectors.append(run(0x687D88, regions, rets))
        for threshold in (fb(50.0), fb(2147483648.0)):
            regions = body_regions({0xB8: 1, 0xC0: threshold, 0xB0: 0xFFFFFFFF}, entry(0xCAFE, 0x20000000, 0xDEADBEEF), {4: amount, 0xA: 0x1230})
            vectors.append(run(0x687D88, regions, rets))
    for flags in (0x0FFFFFFF, 0xFFFFFFFF, 0x20000001, 0xDFFFFFFF):
        regions = body_regions({0xB8: 1, 0xC0: fb(50.0), 0xB0: 0xFFFFFFFF}, entry(0xCAFE, flags, 0xDEADBEEF), {4: 100, 0xA: 0x1230})
        vectors.append(run(0x687D88, regions, rets))
    for threshold in thresholds:
        for amount in (0, 0xFFFFFFFF):
            for flags in (0, 0x20000000):
                regions = body_regions({0xB8: 1, 0xC0: threshold}, entry(0xBEEF, flags, 0x1234), {4: amount, 0xA: 0xFFFF})
                vectors.append(run(0x687D88, regions, {0x6A7B64: [1], 0x6A7B80: [2], 0x700030: [MOTIONS]}))
    for amount, flags in ((0x1000001, 0), (0x1000001, 0x20000000), (0xFEDCBA98, 0), (0xFEDCBA98, 0x20000000), (0x7FFFFFFF, 0), (0x7FFFFFFF, 0x20000000)):
        # the compare uses the unrounded value unless the entry flag reloads the stored single
        for threshold in (fb(16777216.0), fb(4275878528.0), fb(2147483648.0)):
            regions = body_regions({0xB8: 1, 0xC0: threshold}, entry(0xBEEF, flags, 0x1234), {4: amount, 0xA: 0xFFFF})
            vectors.append(run(0x687D88, regions, {0x6A7B64: [1], 0x6A7B80: [2], 0x700030: [MOTIONS]}))
    for index in (0, 2, 0xFFFF, 3, 7):
        # a negative index addresses the entries before the table: the table pointer is moved so the entry still lies inside the region
        regions = body_regions({0xB8: index, 0xC0: fb(1.0)}, {0x00: ("h", 0x1111), 0x08: 7, 0x0C: 0, 0x30: ("h", 0x2222), 0x38: 9, 0x3C: 0x20000000, 0x70: ("h", 0x3333), 0x78: 11, 0x7C: 0x20000000}, {4: 5})
        vectors.append(run(0x687D88, regions, {0x6A7B64: [1], 0x6A7B80: [2], 0x700030: [MOTIONS + 0x40 if index == 0xFFFF else MOTIONS]}))
    return vectors


# ---- the action end and the small ones ----

def action_vectors():
    """0x006876E8, 0x006877B0, 0x006877C8, 0x00687E54."""
    vectors = []
    spec = [(0x30, 4), (0x32C, 2), (0x33C, 4), (0x3F0, 4), (0x38C, 4), (0x92C, 4), (0xB8, 2), (0xB0, 4), (0x6DC, 4), (0, 4)]

    def action(state, local, flags, rule92c=1, battle=0, bit26=0x4000000):
        regions = fields(P, spec, {0: PVT, 0x30: flags, 0x32C: state, 0x33C: 0x0F | bit26, 0x3F0: LOCAL_TAG if local else 0x1111, 0x38C: BODY,
                                   0x92C: rule92c, 0xB0: 0xFFFFFFFF, 0xB8: 0x5A5A}) + [(0xAAFCA0, dword(LOCAL_TAG))]
        regions += fields(BODY, [(0, 4)], {0: BVT}) + [vtable(BVT, BODY_SLOTS), vtable(PVT, PLAYER_SLOTS)]
        return run(0x6876E8, regions, {0x700040: [0x12345], 0x68BE84: [battle]})

    for state in (0, 1, 3, 0x8002, 0xFFFE):
        vectors.append(action(state, True, 0x800))
    vectors.append(action(2, False, 0x800))
    vectors.append(action(2, False, 0))
    for flags in (0x800, 0xFFFFFFFF, 0x1800, 0x800000800):
        for rule92c in (1, 0, 0xFE, 0xFFFFFFFF, 3):
            vectors.append(action(2, True, flags & 0xFFFFFFFF, rule92c))
    for flags in (0, 0xFFFFF7FF, 0x7FF):
        for battle in (0, 5):
            for bit26 in (0x4000000, 0, 0x4000004, 0xFBFFFFFF & 0xFFFFFFF0):
                vectors.append(action(2, True, flags, 1, battle, bit26))
    for tag in (LOCAL_TAG, 0, LOCAL_TAG ^ 1, 0xFFFFFFFF):
        regions = fields(P, [(0x3F0, 4)], {0x3F0: LOCAL_TAG}) + [(0xAAFCA0, dword(tag))]
        vectors.append(run(0x6877B0, regions))
        vectors.append(run(0x6877B0, fields(P, [(0x3F0, 4)], {0x3F0: tag}) + [(0xAAFCA0, dword(LOCAL_TAG))]))
    for stack in (0, 0x12345678):
        vectors.append(run(0x6877C8, fields(P, [(0x634, 4)], {0x634: 0x99999999}), stack=[stack]))
    for flags in (0, 0x400000, 0xFFFFFFFF):
        vectors.append(run(0x687E54, fields(P, [(0x33C, 4), (0x70C, 4)], {0x33C: flags}), stack=[0x1234]))
    return vectors


# ---- the inventory routines: 0x006877D8, 0x00687904, 0x00687BF8, 0x00687C70, 0x00687C98 ----

KEY_PLAIN = bytes(range(0x21, 0x21 + 0x14))
KEY_METSEL = bytes([4]) + bytes(range(0x31, 0x31 + 0x13))
INV_FIELDS = [(0x1C, 2), (0x1C4, 4), (0x1C8, 4)]
INV_P_FIELDS = [(0, 4), (0x1C, 2), (0x2B4, 4), (0x32C, 2), (0x38, 4), (0x3F0, 4), (0xDF4, 4)]


def inventory_regions(count=5, meseta=100, kind=0, sub=0, vals=None, tag=LOCAL_TAG, rule=True, battle=1, item=ITEMS[0], p_fields=INV_P_FIELDS):
    """The player, its inventory, the meseta record, one item with its vtable, a holder and the globals the item intake reads."""
    p_vals = {0: PVT, 0x1C: 0x0102, 0x2B4: METSEL, 0x32C: 1, 0x3F0: LOCAL_TAG, 0xDF4: INV} | (vals or {})
    regions = fields(P, p_fields, p_vals)
    regions.append(vtable(PVT, PLAYER_SLOTS))
    regions += fields(INV, INV_FIELDS, {0x1C: count, 0x1C4: 0xC4C4C4C4, 0x1C8: 0xC8C8C8C8})
    regions += fields(METSEL, [(0x20, 4)], {0x20: meseta})
    regions += fields(item, [(0, 4), (0xF2, 2)], {0: IVT, 0xF2: bytes([kind, sub])})
    regions.append(vtable(IVT, ITEM_SLOTS))
    regions += fields(HOLDER, [(0, 4)], {0: HVT}) + [vtable(HVT, HOLDER_SLOTS)]
    regions += [(0xAAFCA0, dword(tag)), (0xA942C0, dword(battle))]
    return regions


def accept_vectors():
    """0x00687C70 (the item key read) and 0x00687C98 (every acceptance outcome)."""
    vectors = []
    triples = ((10, 4, 6), (10, 4, 7), (-1, 1, -2), (0x7FFFFFFF, -1, 5), (5, 5, 0), (0, 0, 0))
    for valid in (1, 0):
        for entry_found in (1, 0):
            for holder in (HOLDER, 0):
                for triple in triples:
                    if not valid and (entry_found or holder != HOLDER or triple != triples[0]):
                        continue
                    if valid and not entry_found and (holder != HOLDER or triple != triples[0]):
                        continue
                    held, taken, need = triple
                    regions = inventory_regions(count=5) + fields(KEYBUF, [(0, 0x14)], {0: KEY_PLAIN})
                    rets = {0x5D24B0: [valid], 0x6A4E50: [ENTRY if entry_found else 0], 0x6A60DC: [holder], 0x5C5064: [held], 0x700240: [taken], 0x5D29B0: [need]}
                    vectors.append(run(0x687C98, regions, rets, stack=[KEYBUF]))
    for count in (0, 0x1D, 0x1E, 0x1F, 0x7FFF, 0x8000, 0xFFFF):
        for valid, entry_found in ((0, 0), (1, 0)):
            regions = inventory_regions(count=count) + fields(KEYBUF, [(0, 0x14)], {0: KEY_PLAIN})
            vectors.append(run(0x687C98, regions, {0x5D24B0: [valid], 0x6A4E50: [0]}, stack=[KEYBUF]))
    for meseta in (0, 100, 0xF423E, 0xF423F, 0xF4240, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
        regions = inventory_regions(meseta=meseta) + fields(KEYBUF, [(0, 0x14)], {0: KEY_METSEL})
        vectors.append(run(0x687C98, regions, {0x5D24B0: [1]}, stack=[KEYBUF]))
    for first in (4, 3, 0, 0xFF):
        regions = inventory_regions() + fields(KEYBUF, [(0, 0x14)], {0: bytes([first]) + KEY_PLAIN[1:]})
        vectors.append(run(0x687C98, regions, {0x5D24B0: [0]}, stack=[KEYBUF]))
    # 0x00687C70: the key comes from the item
    for key, valid, count in ((KEY_PLAIN, 1, 5), (KEY_METSEL, 1, 5), (KEY_PLAIN, 0, 0x1E), (KEY_METSEL, 0, 3)):
        regions = inventory_regions(count=count, meseta=0xF423F)
        vectors.append(run(0x687C70, regions, {0x5D24B0: [valid], 0x6A4E50: [0]}, fills={0x5C425C: key}, stack=[ITEMS[0]]))
    return vectors


def battle_stat_vectors():
    """0x00687BF8: the three gates and the signed integer to float store."""
    vectors = []
    gates = [(1, 2, 1, 1), (0, 2, 1, 1), (0xFFFF, 2, 1, 1), (2, 2, 1, 1), (1, 1, 1, 1), (1, 0x102, 1, 1), (1, 3, 1, 1), (1, 0, 1, 1), (1, 2, 0, 1), (1, 2, 2, 1),
             (1, 2, 1, 0), (1, 2, 1, 2), (1, 2, 1, 0xFF), (1, 2, 1, 0x101), (0x10001, 2, 1, 1)]
    for state, rule, battle, flag in gates:
        regions = fields(P, [(0x32C, 2), (0x874, 4)], {0x32C: state, 0x874: 0x13131313}) + [(0xA942C0, dword(battle))]
        vectors.append(run(0x687BF8, regions, {0x6A8F4C: [rule], 0x6A8EB0: [flag]}, stack=[1234]))
    for value in (0, 1, -1, 0x7FFFFFFF, 0x80000000, 0x1000001, 0xFEDCBA98, 33554433, 123456789, 0xFFFFFF):
        regions = fields(P, [(0x32C, 2), (0x874, 4)], {0x32C: 1, 0x874: 0x13131313}) + [(0xA942C0, dword(1))]
        vectors.append(run(0x687BF8, regions, {0x6A8F4C: [2], 0x6A8EB0: [1]}, stack=[value & 0xFFFFFFFF]))
    return vectors


def intake_vectors():
    """0x00687904: every item kind path (null item, kind 4, nodes, stack merge, the refusals)."""
    vectors = []
    item = ITEMS[0]
    # null item
    vectors.append(run(0x687904, inventory_regions(), stack=[0]))
    # kind 4 (the key value item): both local and remote players, the stat store gates open and closed
    for tag in (LOCAL_TAG, 7):
        for state, rule in ((1, 2), (0, 2), (1, 1)):
            regions = inventory_regions(kind=4, vals={0x32C: state, 0x3F0: LOCAL_TAG, 0x874: 0x2F2F2F2F} | {}, tag=tag, p_fields=INV_P_FIELDS + [(0x874, 4)])
            rets = {0x5C4F78: [0x1234, 0xFFFFFFF0], 0x6A8F4C: [rule], 0x6A8EB0: [1]}
            vectors.append(run(0x687904, regions, rets, stack=[item]))
    # the refusal of an unacceptable item, kinds above 4, and the plain node path for kinds 0..2 (allocation fails or not)
    for kind in (0, 1, 2, 5, 6, 0xFF):
        for valid in (0, 1):
            for alloc in (0x40300000, 0):
                regions = inventory_regions(kind=kind, count=5 if valid else 0x1E)
                rets = {0x5D24B0: [0], 0x5CABA4: [alloc]}
                vectors.append(run(0x687904, regions, rets, fills={0x5C425C: KEY_PLAIN}, stack=[item]))
    # the refusal by the meseta cap (key kind 4) and by the item count
    vectors.append(run(0x687904, inventory_regions(kind=1, meseta=0xF423F), {0x5D24B0: [1], 0x5CABA4: [0x40300000]}, fills={0x5C425C: KEY_METSEL}, stack=[item]))
    vectors.append(run(0x687904, inventory_regions(kind=1, meseta=0xF423E), {0x5D24B0: [1], 0x5CABA4: [0x40300000]}, fills={0x5C425C: KEY_METSEL}, stack=[item]))
    # kind 3: not stackable, stackable without an entry, stackable with an entry (holder, amount)
    for stackable in (0, 1, 0xFF):
        for entry in (0, ENTRY):
            for holder in (HOLDER, 0):
                for amount in (0, 7):
                    if stackable == 0 and (entry or holder != HOLDER or amount):
                        continue
                    if not entry and (holder != HOLDER or amount):
                        continue
                    if holder == 0 and amount:
                        continue
                    regions = inventory_regions(kind=3, sub=0x42)
                    rets = {0x5D24B0: [0], 0x5C502C: [stackable], 0x6A4E50: [entry], 0x6A60DC: [holder], 0x700230: [amount], 0x5CABA4: [0x40300000]}
                    vectors.append(run(0x687904, regions, rets, fills={0x5C425C: KEY_PLAIN}, stack=[item]))
    # kind 3 with the item count full: refused before anything else
    vectors.append(run(0x687904, inventory_regions(kind=3, sub=1, count=0x1E), {0x5D24B0: [0], 0x5C502C: [1]}, fills={0x5C425C: KEY_PLAIN}, stack=[item]))
    # the node counter wraps
    vectors.append(run(0x687904, inventory_regions(kind=0, count=0xFFFF), {0x5D24B0: [1], 0x6A4E50: [ENTRY], 0x6A60DC: [HOLDER], 0x5C5064: [100], 0x700240: [1],
                                                                          0x5D29B0: [1], 0x5CABA4: [0x40300000]}, fills={0x5C425C: KEY_PLAIN}, stack=[item]))
    return vectors


INV_STORE = {0x68600C: [(P + 0xDF4, INV)]}


def restore_vectors():
    """0x006877D8: the inventory rebuild from a record's item list."""
    vectors = []
    p_fields = merge_fields(BODY_FIELDS, INV_P_FIELDS, [(0x33C, 4), (0xEBC, 4), (0xDF8, 0x40), (0xDF4, 4), (0x874, 4)])

    def regions_for(flags, count, slot_table=None):
        """The player (inventory wired), the item objects, the body and motion data, the record with its entries and the globals."""
        p_vals = {0: PVT, 0x1C: 0x0102, 0x2B4: METSEL, 0x32C: 1, 0x3F0: LOCAL_TAG, 0xDF4: 0, 0x38C: BODY, 0x33C: 0x0F, 0xDF8: bytes(0x40), 0xF8: MOTION_RECORD,
                  0xB8: 1, 0xC0: fb(10.0)}
        regions = fields(P, p_fields, p_vals)
        regions.append(vtable(PVT, PLAYER_SLOTS))
        regions += fields(INV, INV_FIELDS, {0x1C: 3, 0x1C4: 0xC4C4C4C4, 0x1C8: 0xC8C8C8C8})
        regions += fields(METSEL, [(0x20, 4)], {0x20: 100})
        regions += fields(BODY, [(0, 4), (4, 4)], {0: BVT, 4: 0x6E6E6E6E}) + [vtable(BVT, BODY_SLOTS)]
        regions.append(blob(MOTIONS, 0x80, {0x10: ("h", 0x0102), 0x18: 0x3000, 0x1C: 0x4000}, 3))
        regions += fields(MOTION_RECORD, [(4, 4), (0xA, 2)], {4: 100, 0xA: 0x1230})
        for number, address in enumerate(ITEMS):
            regions += fields(address, [(0, 4), (0xF2, 2)], {0: IVT, 0xF2: bytes([number % 3, 0])})
        regions.append(vtable(IVT, ITEM_SLOTS))
        regions += fields(HOLDER, [(0, 4)], {0: HVT}) + [vtable(HVT, HOLDER_SLOTS)]
        body = b"".join(dwords(0x1000 + k, flag, 0x2000 + k, 0, 0, 0, 0) for k, flag in enumerate(flags))
        regions.append((CHAR + 0x15C, dword(count) + body.ljust(0x1C, b"\xAB")))
        regions += [(0xA9424C, dword(0x600000)), (0xAAFCA0, dword(LOCAL_TAG)), (0x93C670, IMAGE["read"](0x93C670, 8))]
        return regions

    base = {0x5D24B0: [0], 0x6A7B80: [0, 0], 0x6A7B64: [1], 0x700030: [MOTIONS], 0x7A62F4: [0], 0x807D60: [1], 0x5CABA4: [0x40300000, 0x40300100, 0x40300200]}
    # an empty list, a zero or negative count, and the pose reset reaching the motion entry (area outside the list or not)
    for count in (0, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x6877D8, regions_for([0], count), base, stores=INV_STORE, stack=[CHAR]))
    for area in (0, 1):
        for pose, active in ((0, 1), (5, 0), (5, 1)):
            rets = base | {0x807D60: [area], 0x6A7B80: [pose, 0], 0x7A62F4: [active]}
            vectors.append(run(0x6877D8, regions_for([0], 0), rets, stores=INV_STORE, stack=[CHAR]))
    # lists: the key lookup misses, the held flag clear or set, the slot taken or free (only the low byte of the slot number counts)
    for flag_set in ([0], [8], [0x108], [0xFFFFFFF7], [8, 0, 8], [0xFFFFFFFF] * 3):
        for lookups in ([0], [ITEMS[0]], [ITEMS[0], 0, ITEMS[1]], [ITEMS[0], ITEMS[1], ITEMS[2]]):
            flags = (flag_set * 3)[:len(lookups)]
            for taken, slot in ((0, 0), (3, 0), (0, 1), (0, 0x103), (0, 0xFFFFFF02), (0, 7)):
                if (taken or slot not in (0,)) and (flag_set != [8] or len(lookups) != 3):
                    continue
                rets = base | {0x5C3A80: lookups, 0x69792C: [taken], 0x700220: [slot]}
                vectors.append(run(0x6877D8, regions_for(flags, len(lookups)), rets, fills={0x5C425C: KEY_PLAIN}, stores=INV_STORE, stack=[CHAR]))
    # the intake refuses (full inventory or no allocation) while the entries carry the held flag
    for alloc in (0, 0x40300000):
        rets = base | {0x5C3A80: [ITEMS[0], ITEMS[1]], 0x5CABA4: [alloc], 0x69792C: [0]}
        vectors.append(run(0x6877D8, regions_for([8, 8], 2), rets, fills={0x5C425C: KEY_PLAIN}, stores=INV_STORE, stack=[CHAR]))
    # a slot number of -1 stores the item over the inventory pointer field
    rets = base | {0x5C3A80: [ITEMS[0]], 0x69792C: [0], 0x700220: [0xFF]}
    vectors.append(run(0x6877D8, regions_for([8], 1), rets, fills={0x5C425C: KEY_PLAIN}, stores=INV_STORE, stack=[CHAR]))
    return vectors


FIXTURES = [
    ("00686984_player_control_mode.json", [mode_vectors]),
    ("006871F0_player_record_copies.json", [base_data_vectors, character_vectors, spawn_vectors]),
    ("006873CC_player_state_handlers.json", [handler_vectors]),
    ("00687560_player_body_motion.json", [selector_vectors, getter_vectors, motion_vectors, refresh_vectors, draw_vectors]),
    ("00687D30_player_pose_motion.json", [pose_vectors, entry_vectors]),
    ("006876E8_player_action_end.json", [action_vectors]),
    ("00687904_player_item_intake.json", [accept_vectors, battle_stat_vectors, intake_vectors]),
    ("006877D8_player_inventory_restore.json", [restore_vectors]),
]


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    for name, makers in FIXTURES:
        vectors = []
        for maker in makers:
            vectors += maker()
        write(name, vectors)
