"""Batch 252, tag dt: 0x00690D7C..0x00691C54, the player's level, equipment and material growth and the battle subcommands."""

import random
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

PLAYER = 0x40100000
STATS = 0x40110000
BASE = 0x40120000
GROWTH = 0x40130000
CAPS = 0x40140000
ITEMS = 0x40200000
ITEM_SIZE = 0x100
ITEM_VTABLE = 0x40300000
MOTION = 0x40400000
MOTION_VTABLE = 0x40410000
ENTITY = 0x40500000
NAME_VTABLE = 0x40510000
TARGET = 0x40520000
PLAYER2 = 0x40530000
PACKET = 0x40540000
NULL_PAGE = 0x00000000

PLAYER_TYPE_GLOBAL = 0x009CB9A8
X87_DOUBLE = 0x027F

ITEM_VIRTUAL = 0x40F00000
MOTION_VIRTUAL = 0x40E00000
NAME_VIRTUAL = 0x40D00000

ITEM_SLOTS = (0x44, 0x48, 0x4C, 0x7C)
MOTION_SLOTS = (0x24, 0x38, 0x3C, 0x40, 0x44, 0x4C, 0x58, 0x60, 0x64, 0x68, 0x6C, 0x70, 0x12C)


def item_virtual(offset):
    """The stub address an item vtable slot points at."""
    return ITEM_VIRTUAL + offset * 0x10


def motion_virtual(offset):
    """The stub address a motion object vtable slot points at."""
    return MOTION_VIRTUAL + offset * 0x10


def item(index):
    """The address of test item index."""
    return ITEMS + ITEM_SIZE * index


LONG_TABLES = 0x41400000
LONG_TABLE_SIZE = 0x800


class LongReturnStub(Stub):
    """A stub whose return table holds 256 values (the harness page holds 16) at its own address, repeating the last value."""

    def __init__(self, ident, long_table, **spec):
        super().__init__(ident, **spec)
        self.long_table = long_table

    def code(self, page):
        """Return the harness body with its return table and call counter moved to long_table."""
        body = super().code(page)
        head = body[:0x380]
        head = head.replace(struct.pack("<I", page + 0x380), struct.pack("<I", self.long_table))
        head = head.replace(struct.pack("<I", page + 0x3C0), struct.pack("<I", self.long_table + 0x400))
        return head + body[0x380:]

    def table_patch(self):
        """The (address, bytes) of the moved return table and its zeroed counter."""
        values = (self.ret + [self.ret[-1]] * 256)[:256]
        return self.long_table, b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in values) + bytes(4)


class EaxStub(LongReturnStub):
    """A stub for a callee that takes its argument in eax: it logs eax in the edx field of the entry."""

    def code(self, page):
        """Return the stub body with a mov edx, eax in front (the return table stays at +0x380)."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        return (b"\x89\xc2" + head).ljust(0x380, b"\xcc") + body[0x380:]


class EaxArgumentStub(LongReturnStub):
    """A stub for a callee that takes eax, ecx and edx: a wrapper pushes eax so the body logs it as the first argument."""

    def code(self, page):
        """Return push eax; call body; add esp, 4; ret in front of the body."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        wrapper = b"\x50\xe8" + struct.pack("<i", 0x10 - 6) + b"\x83\xc4\x04\xc3"
        return (wrapper.ljust(0x10, b"\x90") + head).ljust(0x380, b"\xcc") + body[0x380:]


ECX = dict(regs=("ecx",))


def ecx_args(count):
    """A thiscall stub spec with count stack arguments."""
    return dict(regs=("ecx",), args=count, pop=4 * count)


STUB_SPECS = [
    (0x0069792C, ecx_args(1)),
    (0x006A55F0, ecx_args(1)),
    (0x006AC950, dict(args=1)),
    (0x006AC570, dict(args=2)),
    (0x006AC470, dict(args=1)),
    (0x006AC5CC, dict(args=2)),
    (0x006AC420, dict(args=1, st0=True)),
    (0x006AC434, dict(args=1, st0=True)),
    (0x00770DA4, ecx_args(5)),
    (0x005C4214, ecx_args(2)),
    (0x007AA4C8, ecx_args(1)),
    (0x008173B4, ECX),
    (0x005C42F4, ECX),
    (0x00770B58, ecx_args(1)),
    (0x00775270, ECX),
    (0x007776F8, ECX),
    (0x0069D1BC, ECX),
    (0x006A20A4, ECX),
    (0x00688B8C, dict()),
    (0x006AC458, dict(args=1)),
    (0x006A6EF4, ecx_args(3)),
    (0x00816D30, dict()),
    (0x00816CB8, dict(args=1)),
    (0x00815F24, dict(args=1)),
    (0x00718300, dict(args=2)),
    (0x006A8F2C, ECX),
    (0x006A9078, ecx_args(2)),
    (0x00814298, dict(args=4)),
    (0x00687C48, dict()),
    (0x006A9800, dict(regs=("ecx",), deref=[("ecx", 8)])),
    (0x006A9828, dict(regs=("ecx",), deref=[("ecx", 8)])),
    (0x006A9E70, dict(regs=("ecx",), deref=[("ecx", 4)])),
    (0x007B4D18, dict(args=1)),
    (0x007BA0BC, ecx_args(2)),
    (0x007BA0EC, ecx_args(2)),
    (0x008003E0, dict(regs=("ecx",), deref=[("ecx", 4)])),
    (NAME_VIRTUAL + 0x28 * 0x10, ECX),
]
STUB_SPECS += [(item_virtual(o), ecx_args(1) if o == 0x44 else ECX) for o in ITEM_SLOTS]
STUB_SPECS += [(motion_virtual(o), ecx_args(1) if o == 0x12C else ECX) for o in MOTION_SLOTS]


def run(read, entry, size, regions, ecx=0, edx=0, stack=(), eax=None, rets=None):
    """One vector; rets maps a stub address to its eax value list (also stored in the vector as r<address> for the replay)."""
    rets = {ident: [v & 0xFFFFFFFF for v in (values if isinstance(values, (list, tuple)) else [values])] for ident, values in (rets or {}).items()}
    stubs = [LongReturnStub(ident, LONG_TABLES + LONG_TABLE_SIZE * index, ret=rets.get(ident, 0), **spec) for index, (ident, spec) in enumerate(STUB_SPECS)]
    stubs.append(EaxStub(0x0068D5AC, LONG_TABLES + LONG_TABLE_SIZE * len(stubs), regs=("edx",), ret=rets.get(0x0068D5AC, 0)))
    stubs.append(EaxArgumentStub(0x0069320E, LONG_TABLES + LONG_TABLE_SIZE * len(stubs), regs=("ecx", "edx"), args=1))
    extra = {f"r{ident:08x}": values for ident, values in rets.items()}
    registers = {"ecx": ecx & 0xFFFFFFFF, "edx": edx & 0xFFFFFFFF, "fpcw": X87_DOUBLE}
    if eax is not None:
        registers["eax"] = eax
        extra["eax_in"] = eax & 0xFFFFFFFF
    return scenario(read, entry, size, sorted(regions.items()), stubs, stack=stack, registers=registers,
                    patches=[stub.table_patch() for stub in stubs], **extra)


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int) or ("b", int)."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def player_image(fields=(), slots=None, seed=0x5A, size=0xE30):
    """The player record with the stats, motion and owner pointers; slots fills the 13-slot equipment table."""
    base = [(0x2B4, STATS), (0x38C, MOTION), (0xDF4, 0x40990000), b(0x961, 3), (0x328, 0), h(0x32E, 0), h(0x2BC, 0x1234), h(0x2BE, 0x0567),
            (0x33C, 0x00F00000), h(0x334, 0xFFFF), h(0x336, 0x2222)]
    for index, value in enumerate(slots or [0] * 13):
        base.append((0xDF8 + 4 * index, value))
    return build(size, [(o, v) for o, v in base if o < size - 3] + list(fields), seed)


def item_image(kind, subkind, flags=0, seed=0x66):
    """One item: vtable, +0xDC flags, +0xF2 kind and +0xF3 subkind."""
    return build(ITEM_SIZE, [(0, ITEM_VTABLE), (0xDC, flags), b(0xF2, kind), b(0xF3, subkind)], seed)


def item_vtable():
    """The item vtable: each slot points at its stub."""
    image = bytearray(fill(0x80, 0xCD))
    for offset in ITEM_SLOTS:
        struct.pack_into("<I", image, offset, item_virtual(offset))
    return bytes(image)


def motion_regions():
    """The motion object at +0x38C and its vtable."""
    table = bytearray(fill(0x130, 0xCE))
    for offset in MOTION_SLOTS:
        struct.pack_into("<I", table, offset, motion_virtual(offset))
    return {MOTION: build(0x10, [(0, MOTION_VTABLE)], 0x71), MOTION_VTABLE: bytes(table)}


def equip_regions(player_fields=(), slots=None, items=(), extra=None, size=0xE30, item_count=None):
    """The regions of an equipment vector: the player, its stats, motion object, the items and their vtable."""
    regions = {PLAYER: player_image(player_fields, slots, size=size), STATS: build(0x40, [], 0x31)}
    regions.update(motion_regions())
    count = len(items) if item_count is None else item_count
    if count:
        image = bytearray()
        for index in range(count):
            image += items[index] if index < len(items) and items[index] is not None else item_image(0, 0, 0, 0x60 + index)
        regions[ITEMS] = bytes(image)
        regions[ITEM_VTABLE] = item_vtable()
    regions.update(extra or {})
    return regions


def float_bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


QNAN = 0x7FC00000


def level_regions(rng, level_cap, base_words, cap_words, player_fields=(), items=(), extra=None, growth_seed=None, item_count=None):
    """The regions of a level vector: the growth table covers level_cap + 1 records."""
    regions = equip_regions(player_fields, None, items, extra, item_count=item_count)
    regions[BASE] = b"".join(struct.pack("<H", w & 0xFFFF) for w in base_words) + bytes(2)
    regions[CAPS] = b"".join(struct.pack("<H", w & 0xFFFF) for w in cap_words) + bytes(0x24 - 2 * len(cap_words))
    growth = bytearray()
    for _ in range(level_cap + 2):
        growth += bytes(rng.randrange(0x100) if growth_seed is None else growth_seed for _ in range(12))
    regions[GROWTH] = bytes(growth)
    return regions


def level_vectors(read):
    """0x00690D7C: the level set with the base stats, the growth loop, the combat window and the re-equip passes."""
    vectors = []
    rng = random.Random(0x690D7C)
    common = {0x006AC950: BASE, 0x006AC570: GROWTH, 0x006AC470: CAPS, 0x006AC5CC: 0x00012345,
              0x006AC420: float_bits(1.5), 0x006AC434: float_bits(-0.25)}
    caps = [0x0100, 0x7FFF, 0x0050, 0xFFF0, 0x0000, 0x03E7, 0x1234]

    # Level clamping and the growth loop, with no equipped items.
    for level, base in ((-5, 0x0010), (0, 0x0020), (1, 0x0030), (3, 0x7FF0), (10, 0x8000), (199, 0x0001), (250, 0x0040), (0x7FFFFFFF, 0x7F00)):
        cap = min(max(level, 0), 199)
        regions = level_regions(rng, cap, [base, base + 1, base ^ 0xFF00, 0xFFFE, 0x0005, 0x7FFF, 0x4321], caps)
        vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[level], rets=common))

    # Big growth values against small caps and negative sums.
    regions = level_regions(rng, 4, [0x7FF0, 0x0000, 0xFF80, 0x0010, 0x7F80, 0x0000, 0x8001], [0x7FFF, 0x0001, 0x0000, 0x8000, 0x7FFF, 0x0020, 0xFFFF], growth_seed=0xFF)
    vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[4], rets=common))

    # No growth table: the loop is skipped; class byte negative.
    regions = level_regions(rng, 5, [1, 2, 3, 4, 5, 6, 7], caps, player_fields=[b(0x961, 0x85)])
    vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[5], rets={**common, 0x006AC570: 0, 0x006AC420: QNAN, 0x006AC434: float_bits(3.0e38)}))

    # Equipped items: collection, the first pass (non-units) and the second pass (units).
    unit, weapon, frame = item_image(1, 3), item_image(0, 0), item_image(1, 1)
    items = [weapon, unit, frame, unit, item_image(2, 0), unit]
    slots = [item(0), 0, item(1), item(2), 0, 0, 0, item(3), 0, item(4), 0, item(5), 0]
    for can_equip, second in (([0], [0]), ([1], [0]), ([0, 1, 0, 1, 1, 0], [0]), ([0, 0, 0, 1], [item(3), 0])):
        regions = level_regions(rng, 2, [10, 20, 30, 40, 50, 60, 70], caps, items=items)
        rets = {**common, 0x0069792C: slots + second, 0x005C4214: can_equip, item_virtual(0x7C): [0, 9, 1, 11, 2, 10, 0x80, 0xFF]}
        vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[2], rets=rets))

    # Equip passes with the motion preset flag and a replaced item.
    regions = level_regions(rng, 1, [10, 20, 30, 40, 50, 60, 70], caps, player_fields=[(0x328, 2), h(0x32E, 4)], items=items, item_count=8)
    rets = {**common, 0x0069792C: slots + [item(6), 0, 0, 0, 0, item(7), 0], 0x005C4214: [1], item_virtual(0x7C): [0, 9, 1, 11, 2, 10, 0, 1],
            motion_virtual(0x70): [0x00018001], 0x008173B4: [1, 0]}
    vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[1], rets=rets))

    # Ten equipped items: the tenth overwrites the frame's slot table pointer.
    ten = [item(i) for i in range(10)] + [0, 0, 0]
    regions = level_regions(rng, 1, [10, 20, 30, 40, 50, 60, 70], caps, items=[weapon] * 3 + [unit] * 7)
    rets = {**common, 0x0069792C: ten + [0x7777], 0x005C4214: [0], item_virtual(0x7C): list(range(10))}
    vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[1], rets=rets))
    rets = {**common, 0x0069792C: ten + [0], 0x005C4214: [0, 0, 0, 1, 0], item_virtual(0x7C): list(range(10))}
    vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[1], rets=rets))

    # Eleven items: the eleventh (at a low address) also overwrites the frame's level word.
    eleven = [item(i) for i in range(10)] + [0x40, 0, 0]
    null_page = {NULL_PAGE: build(0x100, [(0x40, ITEM_VTABLE)], 0x3C)}
    regions = level_regions(rng, 0x40, [10, 20, 30, 40, 50, 60, 70], caps, items=[weapon] * 10, extra=null_page)
    rets = {**common, 0x0069792C: eleven, 0x005C4214: [0], item_virtual(0x7C): list(range(11))}
    vectors.append(run(read, 0x00690D7C, 1159, regions, ecx=PLAYER, stack=[3], rets=rets))
    return vectors


def equip_vectors(read):
    """0x00691204 and 0x00691210: equipping one item, with the unit clamp, the replaced item and the unit re-equip passes."""
    vectors = []
    unit, weapon, frame, other = item_image(1, 3), item_image(0, 0), item_image(1, 1), item_image(1, 2)
    alive_flags = item_image(0, 0, 0x0C)

    def equip(slot, items, rets, fields=(), cdecl=False, size=0xE30):
        regions = equip_regions(fields, None, items, size=size)
        if cdecl:
            return run(read, 0x00691204, 12, regions, stack=[PLAYER, item(0), slot], rets=rets)
        return run(read, 0x00691210, 598, regions, eax=PLAYER, edx=item(0), ecx=slot, rets=rets)

    # Units: the slot clamps to 9..12.
    for slot in (-1, 0, 8, 9, 10, 12, 13, 0x109, 0x7FFFFFFF):
        vectors.append(equip(slot, [unit], {0x0069792C: [0]}))
    # Other items: the slot comes from the vtable (sign-extended low byte).
    for slot_word in (0, 2, 9, 0x7F, 0x80, 0xFFFFFFFF, 0x12345603):
        vectors.append(equip(0x55, [weapon], {0x0069792C: [0], item_virtual(0x7C): [slot_word]}, size=0x1000))
    # The same item already in the slot; the motion preset flag with several motion kinds.
    for kind in (0, 2, 4, 9, 15, 16):
        vectors.append(equip(1, [weapon], {0x0069792C: [item(0)], item_virtual(0x7C): [1], motion_virtual(0x6C): [0x00028123],
                                           motion_virtual(0x70): [0x7FFF], 0x0069D1BC: [0xABCD1234], 0x006A20A4: [0x00010002]},
                             fields=[(0x328, 2), h(0x32E, kind)]))
    vectors.append(equip(1, [weapon], {0x0069792C: [0], item_virtual(0x7C): [1]}, fields=[(0x328, 0xFFFFFFFD)]))

    # A different item in the slot: the replace path.
    replace_items = [weapon, other, unit, unit, alive_flags, item_image(0, 0, 0x04), item_image(0, 0, 0x08)]
    for fields, current, rest, alive in (
            ([], item(1), [0, 0, 0, 0] + [0] * 13, [0]),
            ([(0x328, 2), h(0x32E, 5)], item(1), [item(2), 0, item(3), 0] + [item(i % 7) for i in range(13)], [1, 0, 1, 1, 1, 1, 1, 1, 0, 1, 1, 1, 1]),
            ([h(0x334, 0x8000), h(0x336, 0xFFFF)], item(1), [0, item(2), 0, item(3)] + [item(4), 0, item(5), item(6), item(4)] + [0] * 8, [1]),
    ):
        rets = {0x0069792C: [current] + rest, item_virtual(0x7C): [2, 0xFE], motion_virtual(0x3C): [0xFFFF7FFF], 0x008173B4: alive}
        vectors.append(equip(2, replace_items, rets, fields))
    # Replacing a frame (kind 1, subkind 1) unequips the units first.
    frame_items = [weapon, frame, unit, unit]
    for subkind_item in (frame, other, item_image(2, 1)):
        rets = {0x0069792C: [item(1), item(2), 0, item(3), 0, 0, item(2), 0, item(3)] + [0] * 13, item_virtual(0x7C): [1, 1], 0x008173B4: [1]}
        vectors.append(equip(1, [weapon, subkind_item, unit, unit], rets, [(0x328, 3), h(0x32E, 3)]))
    # A unit replacing a unit, with the replaced item's slot outside the table.
    rets = {0x0069792C: [item(1), 0, 0, 0, 0] + [0] * 13, item_virtual(0x7C): [0xFF], 0x008173B4: [0]}
    vectors.append(equip(11, [unit, unit], rets))
    # The cdecl entry.
    vectors.append(equip(10, [unit], {0x0069792C: [0]}, cdecl=True))
    vectors.append(equip(3, frame_items, {0x0069792C: [item(1), 0, 0, 0, 0] + [0] * 13, item_virtual(0x7C): [3, 3]}, cdecl=True))
    return vectors


def motion_vectors(read):
    """0x00691468 and 0x00691478: the motion word by motion kind."""
    vectors = []
    rets = {motion_virtual(o): [0x10000 * (o + 1) + 0x8000 + o] for o in MOTION_SLOTS}
    rets[motion_virtual(0x68)] = [0x00001234, 0xFFFF0042]
    rets[0x0069D1BC] = [0xDEADBEEF]
    rets[0x006A20A4] = [0x80000001]
    for kind in (-1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 0x7FFFFFFF, -0x80000000):
        vectors.append(run(read, 0x00691478, 245, equip_regions(size=0x390), ecx=PLAYER, stack=[kind], rets=rets))
    for kind in (0xFFFF, 0x8004, 2, 12, 15, 0x0110):
        vectors.append(run(read, 0x00691468, 14, equip_regions([h(0x32E, kind)], size=0x390), ecx=PLAYER, rets=rets))
    return vectors


def material_vectors(read):
    """0x00691B30..0x00691C54: the motion state word and the power and mind materials."""
    vectors = []
    for ready in (0, 1, 0x80000000):
        for value in (0, 0x12345678):
            rets = {motion_virtual(0x24): [ready], motion_virtual(0x12C): [value]}
            vectors.append(run(read, 0x00691B30, 66, equip_regions(size=0x390), ecx=PLAYER, rets=rets))
    caps_regions = {CAPS: build(0x24, [h(0, 0x01F4), h(2, 0x8001)], 0x22)}
    for entry, size in ((0x00691B74, 67), (0x00691BE0, 69)):
        for amount in (0, 2, 0x33, 0x34, 0xFF, 0x12345602):
            for coop in (0, 1, 2):
                for counted in (0, 1):
                    if counted and amount not in (2, 0x34):
                        continue
                    regions = equip_regions([b(0x961, 0xFE if amount == 0xFF else 4)], extra=caps_regions, size=0x970)
                    rets = {0x00688B8C: [coop], 0x006AC458: [CAPS], 0x006A6EF4: [counted]}
                    vectors.append(run(read, entry, size, regions, ecx=PLAYER, stack=[amount], rets=rets))
    for entry, size in ((0x00691BB8, 39), (0x00691C28, 43)):
        for amount in (0, 5, 0xFFFF, 0x18000, -3):
            vectors.append(run(read, entry, size, equip_regions(extra=caps_regions, size=0x970), ecx=PLAYER, stack=[amount], rets={0x006AC458: [CAPS]}))
    return vectors


def entity_image(fields=(), seed=0x48):
    """A battle entity with its four score trackers at +0x834..+0x864 and the +0x880 factor."""
    return build(0x8A0 + 0x60 + 0x10, [(0, NAME_VTABLE), (0x2B4, STATS)] + list(fields), seed)


def name_vtable():
    """The name vtable: slot 0x28 points at its stub."""
    return build(0x40, [(0x28, NAME_VIRTUAL + 0x28 * 0x10)], 0xCF)


def score_regions(fields=(), stat=0, type_word=0x11112222, type_global=0x11112222):
    """The regions of a score vector."""
    return {ENTITY: entity_image([(4, type_word)] + list(fields)), NAME_VTABLE: name_vtable(), STATS: build(0x40, [(0x20, stat)], 0x31),
            PLAYER_TYPE_GLOBAL: dword(type_global)}


def score_fields(a, b_, c, d, factor, flags):
    """The four tracker floats (+0x864, +0x854, +0x834, +0x844), the +0x880 factor and the +0x30 flags."""
    values = []
    for offset, value in ((0x864, a), (0x854, b_), (0x834, c), (0x844, d), (0x880, factor)):
        values.append((offset, value) if isinstance(value, int) else f(offset, value))
    return values + [(0x30, flags)]


def score_vectors(read):
    """0x00691578..0x006916DC: the score line printers and the battle score."""
    vectors = []
    cases = [
        (10.0, 3.0, 5.5, 2.9, 1.5, 0, 7),
        (0.0, 0.0, 0.0, 0.0, 0.0, 0x800, 1000),
        (-7.9, 8.1, -0.5, 0.99, -2.0, 0, 13),
        (100.25, -50.75, 1e9, -1e9, 0.1, 0, 3),
        (3e9, 0.0, 0.0, 0.0, 1.0, 0, 0),
        (QNAN, 1.0, 2.0, 3.0, 1.0, 0, 1),
        (1.0, 2.0, 3.0, 4.0, QNAN, 0, 2),
        (1.0, 2.0, 3.0, 4.0, 1.0e10, 0, 5),
        (1.0, 2.0, 3.0, 4.0, 1.0e10, 0x800, 5),
        (2147483520.0, -2147483648.0, 0.0, 0.0, 0.0, 0x800, 0),
        (5.0, 1.0, 0.0, 0.0, 0.333333343, 0xFFFFF7FF, -3),
        (5.0, 1.0, 0.0, 0.0, 0.333333343, 0xFFFFFFFF, -3),
        (-2147483648.0, 2147483520.0, -2147483648.0, 2147483520.0, 1.0, 0, -2147483648),
        (12.0, 4.0, 0.0, 0.0, 0.7, 0, 0x7FFFFFFF),
    ]
    for a, b_, c, d, factor, flags, stat in cases:
        fields = score_fields(a, b_, c, d, factor, flags)
        vectors.append(run(read, 0x00691600, 219, score_regions(fields, stat), ecx=ENTITY))
    for type_word, name, show in ((0x11112222, 0x40660000, 0x55), (0x33334444, 0x40660000, 0x66), (0x11112222, 0, 0x77), (0x33334444, 0, 0x88)):
        fields = score_fields(9.5, 2.0, 1.0, 0.0, 2.0, 0)
        rets = {NAME_VIRTUAL + 0x28 * 0x10: [name], 0x00718300: [show]}
        vectors.append(run(read, 0x00691578, 79, score_regions(fields, 4, type_word), ecx=0x40999990, stack=[ENTITY, 0x40888880], rets=rets))
    vectors.append(run(read, 0x006915C8, 54, {}, ecx=0x12, stack=[0x40888880, 0x40777770], rets={0x00718300: [0x99]}))
    vectors.append(run(read, 0x006916DC, 73, {}, ecx=0x13, stack=[0x40888880, 0x40777770, 0xFFFFFFF6], rets={0x00718300: [0x9A]}))
    return vectors


def damage_regions(player_fields=(), target_fields=(), type_global=0x11112222):
    """The regions of a damage score vector: the player at PLAYER and the target at TARGET."""
    return {PLAYER: build(0x910, list(player_fields), 0x5A), TARGET: build(0x910, list(target_fields), 0x4B), PLAYER_TYPE_GLOBAL: dword(type_global)}


def damage_vectors(read):
    """0x00691728, 0x0069178C and 0x006918B4: the damage score trackers."""
    vectors = []
    for target_type, rule, same_team in ((0x11112222, 1, True), (0x11112222, 1, False), (0x11112222, 0, True), (0x11112222, 0x201, True),
                                         (0x11112222, 0x100, True), (0x99999999, 1, True), (0x11112222, 2, True)):
        player_fields = [(0x900, 0x00000007)]
        target_fields = [(4, target_type), (0x900, 0x00000007 if same_team else 0xFFFFFFFF)]
        rets = {0x006A8F2C: [rule], 0x006A9078: [0x1234], 0x00814298: [0x5678]}
        vectors.append(run(read, 0x00691728, 97, damage_regions(player_fields, target_fields), ecx=PLAYER, stack=[TARGET, 0xFFFFFFF0], rets=rets))
    for damage in (0, 5, -1):
        vectors.append(run(read, 0x0069178C, 22, {}, ecx=PLAYER, stack=[TARGET, damage], rets={0x006A9078: [0xABCD0000 + (damage & 0xFF)]}))
    for battle in (0, 1, 2):
        for flags in (0, 0x10000000, 0xEFFFFFFF):
            for kind in (1, 0, 2, 0xFFFF, 0x10001):
                if battle != 1 and (flags, kind) != (0, 1):
                    continue
                rets = {0x00687C48: [battle], 0x006A9078: [0x2468]}
                regions = damage_regions([h(0x32C, kind)], [(0x30, flags)])
                vectors.append(run(read, 0x006918B4, 69, regions, ecx=PLAYER, stack=[TARGET, 0x77], rets=rets))
    return vectors


def packet(*words):
    """A packet region of dwords."""
    return b"".join(dword(w) for w in words) + bytes(8)


def sync_vectors(read):
    """0x006918FC and 0x006919B0: the battle damage and team subcommands 0x8F and 0x90."""
    vectors = []
    for valid, player, entity, same_id, flags, owner in (
            (0, PLAYER, TARGET, False, 0, PLAYER2), (1, 0, TARGET, False, 0, PLAYER2), (1, PLAYER, 0, False, 0, PLAYER2),
            (1, PLAYER, TARGET, False, 0, PLAYER2), (1, PLAYER, TARGET, True, 0, PLAYER2), (1, PLAYER, TARGET, False, 0x10000000, PLAYER2),
            (1, PLAYER, TARGET, True, 0x10000000, PLAYER2), (1, PLAYER, TARGET, False, 0xFFFFFFFF, 0), (2, PLAYER, TARGET, False, 0x10000000, PLAYER2)):
        regions = {PLAYER: build(0x40, [h(0x1C, 0x0003)], 0x5A), TARGET: build(0x40, [h(0x1C, 0x0003 if same_id else 0x1005), (0x30, flags)], 0x4B),
                   PACKET: packet(0x0005028F, 0x80011234)}
        rets = {0x006A9800: [valid], 0x0068D5AC: [player, owner], 0x007B4D18: [entity], 0x006A9078: [0x31]}
        vectors.append(run(read, 0x006918FC, 177, regions, stack=[PACKET], rets=rets))
    for valid, player, team in ((0, PLAYER, 1), (1, 0, 1), (1, PLAYER, 1), (1, PLAYER, 0), (1, PLAYER, 2), (1, PLAYER, 0xFFFFFFFF), (3, PLAYER, 0x101)):
        regions = {PLAYER: build(0x910, [(0xA4, 0x40ABCDE0)], 0x5A), PACKET: packet(0x00070290, team)}
        rets = {0x006A9828: [valid], 0x0068D5AC: [player]}
        vectors.append(run(read, 0x006919B0, 118, regions, stack=[PACKET], rets=rets))
    return vectors


def flag_vectors(read):
    """0x00691A28..0x00691B1C: the subcommands 0x81 and 0x82 that set and clear bit 24 of +0x33C."""
    vectors = []
    for entry, size in ((0x00691A28, 47), (0x00691AAC, 47)):
        for kind, ident in ((2, 0x0004), (1, 0x0004), (0, 0xFFFF), (0x10002, 0x8001), (0xFFFF, 0x0000)):
            vectors.append(run(read, entry, size, {PLAYER: build(0x340, [h(0x32C, kind), h(0x1C, ident)])}, ecx=PLAYER))
        vectors.append(run(read, entry, size, {NULL_PAGE: build(0x40, [h(0x1C, 0x0B0A)], 0x3C)}, ecx=0))
    for entry, size in ((0x00691A58, 61), (0x00691ADC, 61)):
        for valid, player in ((0, PLAYER), (1, 0), (1, PLAYER), (0x100, PLAYER)):
            for flags in (0, 0xFFFFFFFF):
                regions = {PLAYER: build(0x340, [(0x33C, flags)]), PACKET: packet(0x00030181)}
                vectors.append(run(read, entry, size, regions, stack=[PACKET], rets={0x006A9E70: [valid], 0x0068D5AC: [player]}))
    for entry, size in ((0x00691A98, 18), (0x00691B1C, 18)):
        for flags in (0, 0x01000000, 0xFEFFFFFF, 0xFFFFFFFF, 0x12345678):
            vectors.append(run(read, entry, size, {PLAYER: build(0x340, [(0x33C, flags)])}, ecx=PLAYER))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    write("00690D7C_player_growth_level.json", level_vectors(read))
    write("00691204_player_growth_equip.json", equip_vectors(read))
    write("00691468_player_growth_motion.json", motion_vectors(read))
    write("00691B30_player_growth_material.json", material_vectors(read))
    write("00691578_player_battle_score.json", score_vectors(read))
    write("00691728_player_battle_damage.json", damage_vectors(read))
    write("006918FC_player_battle_sync.json", sync_vectors(read))
    write("00691A28_player_battle_flags.json", flag_vectors(read))
