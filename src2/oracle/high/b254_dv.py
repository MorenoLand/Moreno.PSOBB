"""Batch 254, tag dv: 0x006928E4..0x0069375C, the character level-up sync (subcommand 0x30, the local level and stat
recompute, the clamped stat add) and the character status relay (subcommands 0x7A/0x7B/0x2F/0x24, flag helpers).

Callees outside the range are logging stubs; the functions inside the range run for real. Three stubs return values
picked by their input instead of by call count, because their callers loop past the sixteen-entry return table:
0x0069792C returns slotItems[slot], 0x008173B4 returns unqueuedTable[byte item+0x10], and 0x006AC570 returns the dword
at LEVEL_POINTERS + level * 4 (a region of the vector). The register entry 0x0069320E records its eax input as eaxIn.
0x00693200 (a cdecl entry that loads the registers and falls into 0x0069320E) is not in the function table.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

PACKET = 0x40100000
ACTOR = 0x40200000
STATS = 0x40300000
LEVELS = 0x40400000
LEVEL_POINTERS = 0x40410000
BASE_STATS = 0x40420000
GROWTH_CAPS = 0x40430000
SPAWN_POSITION = 0x40440000
ITEMS = 0x40500000
ITEM_VTABLE = 0x40600000
VFN_UNEQUIP = 0x40700000
VFN_EQUIP = 0x40700100
VFN_SLOT = 0x40700200

GLOW_COLOR = 0x00AAB48C
GLOW_OFFSET = 0x00AAB4F0
EFFECT_PARENT = 0x00ACA344
AREA_EVENT = 0x00AC9D58
INPUT_MASKS = 0x00A0F674

QNAN = 0x7FC00001


class EaxIdStub(Stub):
    """A stub for 0x0068D5AC, which takes its id in eax: it logs eax in the edx field of the entry."""

    def code(self, page):
        """Return the stub body with a mov edx, eax in front (the return table stays at +0x380)."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        return (b"\x89\xc2" + head).ljust(0x380, b"\xcc") + body[0x380:]


class SelectStub(Stub):
    """A stub whose return-table index comes from select (6 bytes setting edx) instead of the call counter."""

    def __init__(self, ident, select, **kwargs):
        super().__init__(ident, **kwargs)
        self.select = select

    def code(self, page):
        """Return the stub body with the counter load replaced by select."""
        body = super().code(page)
        load = b"\x8b\x15" + struct.pack("<I", page + 0x3C0)
        assert body.count(load) == 1 and len(self.select) == 6
        return body.replace(load, self.select)


class PointerTableStub(Stub):
    """The 0x006AC570 stub: returns the dword at LEVEL_POINTERS + level * 4 (level: the second stack argument)."""

    def code(self, page):
        """Return the stub body with the table read replaced by the pointer-table read."""
        body = super().code(page)
        load = b"\x8b\x15" + struct.pack("<I", page + 0x3C0) + b"\x8b\x04\x95" + struct.pack("<I", page + 0x380)
        assert body.count(load) == 1
        return body.replace(load, b"\x8b\x54\x24\x08\x8b\x04\x95" + struct.pack("<I", LEVEL_POINTERS) + b"\x90\x90")


TC = ("ecx",)
SNAPSHOT_FILL = bytes.fromhex("11223344a5a6a7a8")
DIFF_FILL = bytes.fromhex("0102030405060708090a0b0c0d0e0f101112131415161718191a1b1c")


def stubs(rets):
    """Every callee outside the range; rets maps an ident to its return list."""

    def ret(ident, default=0):
        return rets.get(ident, [default])

    return [
        EaxIdStub(0x0068D5AC, regs=("edx",), ret=ret(0x0068D5AC)),
        Stub(0x006A9A78, regs=TC, deref=[("ecx", 20)], ret=ret(0x006A9A78, 1)),
        Stub(0x006A9E70, regs=TC, deref=[("ecx", 4)], ret=ret(0x006A9E70, 1)),
        Stub(0x006A9A34, regs=TC, deref=[("ecx", 12)], ret=ret(0x006A9A34, 1)),
        Stub(0x006A9E44, regs=TC, deref=[("ecx", 20)], ret=ret(0x006A9E44, 1)),
        Stub(0x0068A3FC, regs=TC, ret=ret(0x0068A3FC, 1)),
        Stub(0x006AC420, args=1, st0=True, ret=ret(0x006AC420)),
        Stub(0x006AC434, args=1, st0=True, ret=ret(0x006AC434)),
        Stub(0x00770DA4, regs=TC, args=5, pop=0x14),
        Stub(0x00695388, regs=TC, ret=ret(0x00695388)),
        Stub(0x00695420, regs=TC, ret=ret(0x00695420)),
        Stub(0x005CABA4, args=1, ret=ret(0x005CABA4)),
        Stub(0x00789758, regs=TC, args=4, pop=0x10),
        Stub(0x00697C14, args=1),
        Stub(0x006EB52C, regs=TC, args=6, pop=0x18),
        Stub(0x00794984, args=3, ret=ret(0x00794984)),
        Stub(0x00814298, args=4, ret=ret(0x00814298)),
        Stub(0x00807D60, ret=ret(0x00807D60, 1)),
        Stub(0x006AC5CC, args=2, ret=ret(0x006AC5CC)),
        SelectStub(0x0069792C, b"\x8b\x54\x24\x04\x90\x90", regs=TC, args=1, pop=4, ret=ret(0x0069792C)),
        SelectStub(0x008173B4, b"\x0f\xb6\x51\x10\x90\x90", regs=TC, ret=ret(0x008173B4)),
        Stub(VFN_UNEQUIP, regs=TC, args=1, pop=4, ret=ret(VFN_UNEQUIP)),
        Stub(VFN_EQUIP, regs=TC, args=1, pop=4, ret=ret(VFN_EQUIP)),
        Stub(VFN_SLOT, regs=TC, ret=ret(VFN_SLOT)),
        Stub(0x00698034, args=5, relative=True, deref=[(2, 0x20)], fills=[(0, SNAPSHOT_FILL)]),
        Stub(0x00698150, args=3, relative=True, deref=[(0, 0x1A), (1, 0x1A)], fills=[(2, DIFF_FILL)]),
        Stub(0x00718388, args=2, relative=True, deref=[(0, 0x1C)], ret=ret(0x00718388)),
        PointerTableStub(0x006AC570, args=2),
        Stub(0x006AC950, args=1, ret=ret(0x006AC950, BASE_STATS)),
        Stub(0x006AC470, args=1, ret=ret(0x006AC470, GROWTH_CAPS)),
        Stub(0x00688B8C, ret=ret(0x00688B8C)),
        Stub(0x007B52C4, regs=TC, args=2, pop=8, ret=ret(0x007B52C4)),
        Stub(0x007B52EC, regs=TC, args=2, pop=8, ret=ret(0x007B52EC)),
        Stub(0x008003E0, regs=TC, deref=[("ecx", 4)], ret=ret(0x008003E0)),
        Stub(0x00770B58, regs=TC, args=1, pop=4, ret=ret(0x00770B58)),
        Stub(0x007773D4, regs=TC, args=1, pop=4, ret=ret(0x007773D4)),
        Stub(0x0077A1F4, regs=TC),
        Stub(0x00697E3C, args=3, ret=ret(0x00697E3C)),
        Stub(0x004D2FB4, args=2, ret=ret(0x004D2FB4)),
        Stub(0x0080C2A4, args=1, ret=ret(0x0080C2A4)),
        Stub(0x00815590, regs=TC, args=2, pop=8),
        Stub(0x007A6114),
        Stub(0x006AC804, args=1, ret=ret(0x006AC804)),
        Stub(0x006AC7D4, args=1, ret=ret(0x006AC7D4)),
        Stub(0x006986EC, args=3, deref=[(2, 12)]),
        Stub(0x00692398, regs=TC, args=1, pop=4, stores=[(AREA_EVENT, rets.get("eventStore", [0x5EE05EE0])[0])]),
        Stub(0x007B48C8, ret=ret(0x007B48C8)),
        Stub(0x007B48E0, ret=ret(0x007B48E0)),
        Stub(0x007B4234, args=3, ret=ret(0x007B4234)),
        Stub(0x006AC458, args=1, ret=ret(0x006AC458)),
        Stub(0x006ACC5C, args=1, ret=ret(0x006ACC5C)),
        Stub(0x006ACC80, args=1, ret=ret(0x006ACC80)),
        Stub(0x0069807C, args=5),
        Stub(0x00688D54, regs=TC),
    ]


IMAGE = {}


def run(entry, size, regions, rets=None, ecx=0, stack=(), registers=None, **extra):
    """One vector; every non-zero stub return list (and the input-indexed tables) is stored in the vector for the replay."""
    rets = dict(rets or {})
    stub_list = [s for s in stubs(rets) if s.ident != entry]
    for key, values in rets.items():
        if isinstance(key, str):
            extra[key] = [v & 0xFFFFFFFF for v in values]
    for stub in stub_list:
        if stub.ret != [0]:
            extra["ret%08X" % stub.ident] = [v & 0xFFFFFFFF for v in stub.ret]
    merged = merge(regions)
    return scenario(IMAGE["read"], entry, size, merged, stub_list, ecx=ecx, stack=stack, registers=registers, **extra)


def merge(regions):
    """Sort (address, bytes) pieces and merge adjacent ones into one region."""
    out = []
    for address, data in sorted(regions, key=lambda r: r[0]):
        if out and out[-1][0] + len(out[-1][1]) == address:
            out[-1] = (out[-1][0], out[-1][1] + data)
        else:
            out.append((address, bytes(data)))
    return out


def fields(base, mapping):
    """Pieces at base + offset: ("b", v) a byte, ("h", v) a word, ("raw", bytes), otherwise a dword."""
    pieces = []
    for offset, value in mapping.items():
        if isinstance(value, tuple) and value[0] == "b":
            pieces.append((base + offset, bytes([value[1] & 0xFF])))
        elif isinstance(value, tuple) and value[0] == "h":
            pieces.append((base + offset, struct.pack("<H", value[1] & 0xFFFF)))
        elif isinstance(value, tuple) and value[0] == "raw":
            pieces.append((base + offset, bytes(value[1])))
        else:
            pieces.append((base + offset, dword(value)))
    return pieces


def b(value):
    """A byte field."""
    return ("b", value)


def h(value):
    """A word field."""
    return ("h", value)


def words(*values):
    """Raw little-endian words."""
    return ("raw", b"".join(struct.pack("<H", v & 0xFFFF) for v in values))


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("006928E4_character_level_up_sync.json", level_up_vectors())
    write("00693240_character_status_relay.json", relay_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# Level-up sync: 0x006928E4..0x0069323F.

def stats_record(level, exp, stat_words=(10, 20, 30, 40, 50, 60, 70)):
    """The stats record at STATS: seven words, level at +0x18, experience at +0x1C (0x20 bytes for the snapshot deref)."""
    data = bytearray(0x20)
    for k, value in enumerate(stat_words):
        struct.pack_into("<H", data, 2 * k, value & 0xFFFF)
    struct.pack_into("<H", data, 0x0E, 0xBEEF)
    struct.pack_into("<HH", data, 0x10, 0x1111, 0x2222)
    struct.pack_into("<HH", data, 0x14, 0x3333, 0x4444)
    struct.pack_into("<ii", data, 0x18, level, exp)
    return (STATS, bytes(data))


def level_tables(count, step=100, nulls=(), increments=None):
    """count level records (12 bytes: six increment bytes, padding, exp threshold at +8) and their pointer table."""
    records = bytearray()
    for index in range(count):
        incs = increments(index) if increments else [(index * 7 + k * 3) & 0x1F for k in range(6)]
        records += bytes(incs) + b"\x5a\x5a" + struct.pack("<i", index * step)
    pointers = b"".join(dword(0 if index in nulls else LEVELS + 12 * index) for index in range(count))
    return [(LEVELS, bytes(records)), (LEVEL_POINTERS, pointers)]


def base_caps(base=(5, 6, 7, 8, 9, 10, 11), caps=(0x200, 0x200, 0x200, 0x200, 0x200, 0x200, 0x200)):
    """The base stat record (seven words) and the growth-cap record (seven words used of 0x24)."""
    cap_data = bytearray(0x24)
    for k, value in enumerate(caps):
        struct.pack_into("<H", cap_data, 2 * k, value & 0xFFFF)
    return [(BASE_STATS, b"".join(struct.pack("<H", v & 0xFFFF) for v in base) + b"\x77\x77"), (GROWTH_CAPS, bytes(cap_data))]


def actor_fields(kind=1, class_byte=3, materials=(1, 2, 3, 4, 5), extra=None):
    """The actor cells the level functions read."""
    mapping = {
        0x1C: h(0x0102), 0x2B4: STATS, 0x2BC: h(0x1234), 0x2BE: h(0xFEDC), 0x31C: 0x31C031C0, 0x320: 0x32003200,
        0x32C: h(kind), 0x334: h(0xAAAA), 0x336: h(0xBBBB), 0x33C: 0, 0x384: ("raw", bytes(materials)),
        0x961: b(class_byte),
    }
    mapping.update(extra or {})
    return fields(ACTOR, mapping)


def item_regions(specs):
    """Items: specs maps a slot to (unqueued index byte, flags dword); returns the regions and the slot table."""
    slots = {0x50: VFN_UNEQUIP, 0x54: VFN_EQUIP, 0xA0: VFN_SLOT}
    regions = [(ITEM_VTABLE, b"".join(dword(slots.get(4 * k, 0x0BAD0000 + 4 * k)) for k in range(0x29)))]
    table = [0] * 16
    for slot, (index, flags) in specs.items():
        item = ITEMS + 0x1000 * slot
        regions += fields(item, {0: ITEM_VTABLE, 0x10: index, 0xDC: flags})
        table[slot] = item
    return regions, table


def dedupe(regions):
    """Later pieces win over earlier ones at the same address, and overlapping pieces fold into the earlier one."""
    by_address = {}
    for address, data in regions:
        by_address[address] = data
    pieces = sorted(by_address.items())
    out = []
    for address, data in pieces:
        if out and out[-1][0] <= address < out[-1][0] + len(out[-1][1]):
            start, body = out[-1]
            body = bytearray(body)
            body[address - start: address - start + len(data)] = data
            out[-1] = (start, bytes(body))
        else:
            out.append((address, data))
    return out


def recompute_regions(level, exp, count=24, kind=1, class_byte=3, materials=(1, 2, 3, 4, 5), nulls=(), increments=None,
                      base=(5, 6, 7, 8, 9, 10, 11), caps=(0x200,) * 7, step=100, extra=None):
    """The regions of a 0x00692E84 run."""
    return (actor_fields(kind, class_byte, materials, extra) + [stats_record(level, exp)]
            + level_tables(count, step, nulls, increments) + base_caps(base, caps))


def level_up_vectors():
    """0x006928E4..0x0069323F."""
    vectors = []

    # 0x0069320E: the register form of the clamped add (eax increment, ecx cap, edx word pointer).
    for word, inc, cap in [(10, 5, 100), (90, 20, 100), (100, 0, 100), (0x7FF0, 0x20, 0x7FFF), (5, 0xFFFFFFF0, 100),
                           (5, 0xFFFFFFFB, 100), (0, 0, 0), (50, 10, 0xFFFFFFFF), (50, 10, 0xFFFF0010), (0x10, 0x12340005, 0x15),
                           (0xFFFF, 1, 5), (200, 0x7FFF, 0x8000)]:
        vectors.append(run(0x0069320E, 49, [(STATS, struct.pack("<HH", word, 0xCAFE))], ecx=cap, registers={"eax": inc, "edx": STATS},
                           eaxIn=inc & 0xFFFFFFFF))

    # 0x00693200: the cdecl entry (words zero-extended) falling into 0x0069320E.
    for word, inc, cap in [(10, 5, 100), (90, 20, 100), (0x7FF0, 0x20, 0x7FFF), (5, 0xFFF0, 100), (50, 0xABCD000A, 0xFFFF0020),
                           (50, 10, 0xFFFF), (0, 0, 0)]:
        vectors.append(run(0x00693200, 63, [(STATS, struct.pack("<HH", word, 0xCAFE))], stack=(inc, STATS, cap)))

    # 0x00692E84: level and stat recompute.
    def recompute(level, exp, rets=None, **kw):
        vectors.append(run(0x00692E84, 881, recompute_regions(level, exp, **kw), rets=rets, ecx=ACTOR))

    recompute(3, 350)                          # levels 4..3: none (threshold of 4 is 400)
    recompute(3, 1000)                         # up to level 10
    recompute(3, 1000, rets={0x00688B8C: [1]})  # material multiplier 10
    recompute(-5, 250)                         # negative level clamps to 0, rises to 2
    recompute(-5, 50)                          # stays at -5: no stat loop
    recompute(0, 50)                           # stays at 0: no stat loop
    recompute(250, 0x7FFFFFFF, count=251)      # above 199: no level loop; the stat loop runs 250 times, past the 200 records
    recompute(197, 0x7FFFFFFF, count=200)      # 198, 199, then the 199 cap
    recompute(0, 0x7FFFFFFF, count=200, step=1)  # 199 iterations: the counter bound
    recompute(2, 1000, nulls=(6,))             # the record of level 6 is missing: stops at 5
    recompute(2, 1000, nulls=(0,))             # level-0 record missing: no stat loop
    recompute(2, -1)                           # negative experience
    recompute(5, 600, increments=lambda i: [0xFF, 0x80, 0x7F, 0x01, 0x00, 0xFE], caps=(0x200, 0x7FFF, 0xFFFF, 3, 0x8000, 0))
    recompute(5, 600, base=(0x7F00, 0x7FFF, 0xFFFF, 0x8000, 0x1FF, 0x200, 0x201), materials=(255, 128, 200, 0, 7),
              rets={0x00688B8C: [0x100]})
    recompute(5, 600, class_byte=0x85, materials=(255, 255, 255, 255, 255), caps=(0x10, 0x20, 0xFFFF, 0x8001, 0x7FFF, 0, 0x4000))
    recompute(8, 799, materials=(0, 0, 0, 0, 0))

    # 0x00692BF4: the local level-up sound.
    for kind, sound in [(1, 0x33), (0, 0), (2, 0), (0xFFFF, 0), (0x0101, 0)]:
        vectors.append(run(0x00692BF4, 31, fields(ACTOR, {0x32C: h(kind)}), rets={0x00814298: [sound]}, ecx=ACTOR))

    # 0x00692C14: the local level-up.
    def local(level, exp, kind=1, active=1, need=0, slots=None, rets=None, **kw):
        slots = slots if slots is not None else {}
        item_pieces, table = item_regions(slots)
        r = {0x00807D60: [active], 0x006AC5CC: [need], 0x0069792C: table, 0x008173B4: [0, 1, 0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
             0x00718388: [0x71837100], VFN_UNEQUIP: [0x50505050], VFN_EQUIP: [0x54545454]}
        r.update(rets or {})
        regions = dedupe(recompute_regions(level, exp, kind=kind, **kw) + item_pieces)
        vectors.append(run(0x00692C14, 621, regions, rets=r, ecx=ACTOR))

    local(3, 1000, kind=0)
    local(3, 1000, kind=0xFFFF)
    local(3, 1000, kind=2)
    local(3, 1000, active=0)
    local(199, 1000)
    local(300, 1000)
    local(-3, 1000, need=1001)
    local(3, 1000, need=1001)
    local(3, 1000, need=-1)
    all_flags = {0: (1, 0x0C), 1: (0, 0x0C), 2: (1, 0x04), 3: (1, 0x08), 4: (2, 0x0C), 5: (1, 0xFFFFFF0C), 7: (1, 0x10C),
                 9: (1, 0), 12: (1, 0x0D)}
    local(3, 1000, need=400, slots=all_flags)
    local(3, 1000, need=1000, slots={1: (1, 0x0C), 6: (1, 0x0C)}, rets={0x00688B8C: [1]})
    local(198, 0x7FFFFFFF, need=5, count=200, slots={0: (1, 0x0C)})

    # 0x00692AA4: the level-up effect spawn.
    globals_ = [(GLOW_COLOR, bytes(range(0x40, 0x50))), (GLOW_OFFSET, bytes(range(0x60, 0x6C))), (EFFECT_PARENT, dword(0x0ACA3440))]
    for kind, blocks in [(1, [0x40800000, 0x40810000]), (0, [0, 0x40810000]), (1, [0x40800000, 0]), (2, [0, 0])]:
        regions = fields(ACTOR, {0x1C: h(0x0203), 0x32C: h(kind)}) + globals_
        vectors.append(run(0x00692AA4, 336, regions, rets={0x005CABA4: blocks, 0x00794984: [0x79498400 + kind], 0x00814298: [7]},
                           ecx=ACTOR, stack=(0x0093C800 + 0x18 * (kind & 1),)))

    # 0x006928E4: the level-up subcommand.
    def handler(packet, kind=0, valid=1, actor=ACTOR, palette=1, pending=0, cleared=0, flags=0, rets=None, local_kw=None):
        local_kw = local_kw or {}
        r = {0x006A9A78: [valid], 0x0068D5AC: [actor], 0x0068A3FC: [palette], 0x006AC420: [0x3FC00000], 0x006AC434: [QNAN],
             0x00695388: [pending], 0x00695420: [cleared], 0x005CABA4: [0x40800000, 0x40810000], 0x00794984: [0x79490000],
             0x00807D60: [local_kw.get("active", 0)], 0x006AC5CC: [local_kw.get("need", 0)], 0x0069792C: [0] * 16,
             0x008173B4: [0] * 16, 0x00718388: [0x71830000]}
        r.update(rets or {})
        regions = (recompute_regions(local_kw.get("level", 3), local_kw.get("exp", 1000), kind=kind, extra={0x33C: flags})
                   + [(PACKET, packet)] + globals_)
        vectors.append(run(0x006928E4, 446, regions, rets=r, stack=(PACKET,)))

    def packet(mode, level=7, ident=0x0102):
        return (bytes([0x30, 5]) + struct.pack("<H", ident) + struct.pack("<6H", 0x101, 0x202, 0x8303, 0x404, 0xFFFF, 0x606)
                + struct.pack("<hH", level, mode))

    handler(packet(0), valid=0)
    handler(packet(0), actor=0)
    handler(packet(0))
    handler(packet(1))
    handler(packet(0x0101))
    handler(packet(0xFFFF, level=-2))
    handler(packet(0), palette=0)
    handler(packet(0), pending=1, cleared=0x9542)
    handler(packet(1), flags=4)
    handler(packet(1), flags=0xFFFFFFFB)
    handler(packet(1), pending=3, cleared=0, flags=0x0C)
    handler(packet(1), kind=1)
    handler(packet(0), kind=1, local_kw={"active": 1, "need": 400, "level": 3, "exp": 1000})
    handler(packet(0), kind=2, rets={0x006AC420: [0xC2C80000], 0x006AC434: [0x7FC12345]})
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# Status relay: 0x00693240..0x0069375B.

def relay_vectors():
    """0x00693240..0x0069375B."""
    vectors = []

    # 0x00693240: clears bit 25 of +0x30 and sets collider bit 1.
    for flags in (0xFFFFFFFF, 0x02000000, 0):
        vectors.append(run(0x00693240, 21, fields(ACTOR, {0x30: flags}), rets={0x007B52C4: [0x52C40000 | flags & 0xFF]}, ecx=ACTOR))

    # 0x00693258: sends subcommand 0x7A unless the actor is kind 2 (a null actor reads +0x1C of page zero).
    for kind in (2, 1, 0, 0xFFFF, 0x0102):
        vectors.append(run(0x00693258, 47, fields(ACTOR, {0x1C: h(0x0A0B), 0x32C: h(kind)}), rets={0x008003E0: [0x8003E000]}, ecx=ACTOR))
    vectors.append(run(0x00693258, 47, [(0, bytes(range(0x20)))], rets={0x008003E0: [0x8003E001]}, ecx=0))

    # 0x006932C8 / 0x00693328: the status bit 23 set and clear with the collider flags.
    for flags in (0, 0xFFFFFFFF, 0x00800000):
        vectors.append(run(0x006932C8, 30, fields(ACTOR, {0x33C: flags}), rets={0x007B52C4: [0x52C4]}, ecx=ACTOR))
        vectors.append(run(0x00693328, 30, fields(ACTOR, {0x33C: flags}), rets={0x007B52EC: [0x52EC]}, ecx=ACTOR))

    # 0x00693288 / 0x006932E8: subcommands 0x7A and 0x7B.
    for entry, size in ((0x00693288, 61), (0x006932E8, 61)):
        validator = 0x006A9E70
        for valid, actor in ((0, ACTOR), (1, 0), (1, ACTOR), (0x100, ACTOR)):
            regions = fields(PACKET, {0: 0x0C0D017A + (entry & 1)}) + fields(ACTOR, {0x33C: 0x12345678})
            vectors.append(run(entry, size, regions, rets={validator: [valid], 0x0068D5AC: [actor], 0x007B52C4: [0xC4], 0x007B52EC: [0xEC]},
                               stack=(PACKET,)))

    # 0x006933C0: subcommand 0x2F, the hit point change.
    def hp(mode, amount=0x0123, valid=1, actor=ACTOR, flags=0):
        regions = fields(PACKET, {0: 0x0003032F, 4: mode, 8: (0x0102 << 16) | (amount & 0xFFFF)}) + fields(ACTOR, {0x30: flags, 0x2BC: h(0x8765)})
        vectors.append(run(0x006933C0, 167, regions, rets={0x006A9A34: [valid], 0x0068D5AC: [actor], 0x00770B58: [0x770B5800],
                                                             0x007773D4: [0x7773D400]}, stack=(PACKET,)))

    hp(0, valid=0)
    hp(0, actor=0)
    hp(0, flags=0x800)
    hp(1, flags=0xFFFFF7FF)
    hp(0)
    hp(0, amount=0xFF00)
    hp(1)
    hp(1, amount=0x8000)
    hp(2)
    hp(3)
    hp(0xFFFFFFFF)
    hp(0x100)

    # 0x0069357C: the virtual 0xA0 of the item in equipment slot 1.
    item_pieces, table = item_regions({1: (1, 0)})
    vectors.append(run(0x0069357C, 28, item_pieces, rets={0x0069792C: table, VFN_SLOT: [0xA0A0A0A0]}, ecx=ACTOR))
    vectors.append(run(0x0069357C, 28, item_pieces, rets={0x0069792C: [0] * 16}, ecx=ACTOR))

    # 0x00693498: subcommand 0x24, the position set.
    def position(kind, valid=1, actor=ACTOR, slot=True):
        pieces, table = item_regions({1: (1, 0)} if slot else {})
        regions = dedupe(fields(PACKET, {0: 0x01020524, 4: 0x12345678, 8: 0x3F800000, 12: QNAN, 16: 0xC1200000})
                         + fields(ACTOR, {0x1C: h(0x0304), 0x32C: h(kind), 0x33C: 0x00010001, 0x38: 1, 0x3C: 2, 0x40: 3, 0x60: 4, 0x3FC: 5})
                         + pieces)
        vectors.append(run(0x00693498, 227, regions, rets={0x006A9E44: [valid], 0x0068D5AC: [actor], 0x0069792C: table,
                                                             VFN_SLOT: [0xA0], 0x00697E3C: [0x697E3C00], 0x004D2FB4: [0x4D2FB400]},
                           stack=(PACKET,)))

    position(1, valid=0)
    position(1, actor=0)
    position(1)
    position(0)
    position(2, slot=False)
    position(0x0101)

    # 0x00693598: the warp to the area start (the stack argument is never read).
    for event, store in ((0x00000011, 0x00000022), (0xFFFFFFFF, 0x00000000)):
        regions = [(AREA_EVENT, dword(event)), (SPAWN_POSITION, struct.pack("<3I", 0x3F800000, QNAN, 0x40400000))]
        regions += fields(ACTOR, {0x1C: h(0x0506), 0x33C: 0x00000001 if event == 0x11 else 0xFFFFF7FF, 0x3C0: 0x77})
        vectors.append(run(0x00693598, 135, regions, rets={0x0080C2A4: [0x80C2A400], 0x006AC804: [0x4000], 0x006AC7D4: [SPAWN_POSITION],
                                                             0x007B48C8: [0x7B48C800], 0x007B48E0: [0x7B48E000], 0x007B4234: [0x7B423400],
                                                             "eventStore": [store]}, ecx=ACTOR, stack=(0xDEADBEEF,)))

    # 0x00693620: the class record copy (a null actor returns 0).
    vectors.append(run(0x00693620, 64, [], stack=(0, 0x40990000)))
    vectors.append(run(0x00693620, 64, [], stack=(ACTOR, 0)))
    vectors.append(run(0x00693620, 64, [], rets={0x006AC458: [0x6AC45800], 0x006ACC5C: [0x6ACC5C00], 0x006ACC80: [0x6ACC8000]},
                       stack=(ACTOR, 0x40990000)))

    # 0x00693660 / 0x00693684 / 0x006936A8: flag setters and the +0x428 address.
    for flags, dirty in ((0, 0), (0xFFFFFFFF, 0xFFFFFFFF), (0x12345678, 0x80000001)):
        vectors.append(run(0x00693660, 33, fields(ACTOR, {0x33C: flags, 0x350: dirty}), ecx=ACTOR))
        vectors.append(run(0x00693684, 33, fields(ACTOR, {0x33C: flags, 0x350: dirty}), ecx=ACTOR))
    vectors.append(run(0x006936A8, 9, [], ecx=ACTOR))
    vectors.append(run(0x006936A8, 9, [], ecx=0xFFFFFF00))

    # 0x006936B4: newlines of the name text at +0x980 become spaces.
    for text in ("", "a\nb", "\n\n\n", "plain", "\n", "x\n\ny\n"):
        units = [ord(c) for c in text] + [0, 0x0A, 0x0A]
        vectors.append(run(0x006936B4, 55, fields(ACTOR, {0x980: words(*units)}), ecx=ACTOR))

    # 0x006936EC / 0x00693728: the input mask clear and restore.
    for masks, held, dirty, flags in (((0x1, 0x10, 0x100), 0xFFFFFFFF, 0, 0), ((0, 0, 0), 0x5555AAAA, 0xF0, 0xFFFFFFFF),
                                      ((0xFFFFFFFF, 0, 0x8000), 0x12345678, 0x3, 0x100)):
        regions = [(INPUT_MASKS, struct.pack("<3I", *masks))] + fields(ACTOR, {0x33C: flags, 0x350: dirty, 0x630: held})
        vectors.append(run(0x006936EC, 58, regions, ecx=ACTOR))
        vectors.append(run(0x00693728, 52, regions, ecx=ACTOR))
    return vectors
