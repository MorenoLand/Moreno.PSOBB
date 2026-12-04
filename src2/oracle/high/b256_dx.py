"""Batch 256, tag dx: 0x00695254..0x006960E4, field actor entity (vtable 0x00B39460) runtime and setup steps.

Callees outside the range are logging stubs; 0x00695388, 0x00695420 and 0x00695DD8 run for real under their callers.
Virtual calls go through vtables in test memory whose slots name real image addresses that are stubbed.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

OBJ = 0x40100000
OBJ_SIZE = 0xEC0
VTABLE = 0x40130000
ITEM_VTABLE = 0x40131000
HIT = 0x40140000
HIT_VECTOR = 0x40141000
BASE = 0x40150000
BASE_SIZE = 0x600
REC = 0x40160000
MANAGER = 0x40170000
NODES = 0x40180000
NODE_SIZE = 0x100
ACTORS = 0x40190000
ITEMS = 0x401A0000
SPOT = 0x401B0000
NULL_PAGE = 0x00000000

MANAGER_GLOBAL = 0x00ACA348
KEY_GLOBAL = 0x009C8840
GLOBALS = 0x00A94248
GLOBALS_SIZE = 0x80
SHORTCUT_GLOBAL = 0x00A95624

ENTITY_SLOT_38 = 0x00770D1C
ITEM_SLOT_7C = 0x00406700
ITEM_SLOT_48 = 0x00406720

KEY = 0x00B4C0DE
QNAN = 0x7FC00000


class FieldActorRuntimeEaxStub(Stub):
    """A stub for a callee that takes its argument in eax: it logs eax in the edx field of the entry."""

    def code(self, page):
        """Return the stub body with a mov edx, eax in front (the return table stays at +0x380)."""
        body = super().code(page)
        head = body[:0x380].rstrip(b"\xcc")
        return (b"\x89\xc2" + head).ljust(0x380, b"\xcc") + body[0x380:]


def f32(value):
    """The dword bits of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


TC = ("ecx",)
# (ident, cell name, stub keyword arguments)
STUB_SPECS = [
    (0x007806DC, "ground", dict(args=3, deref=[(0, 12)])),
    (0x0082DCBC, "sine", dict(regs=TC, st0=True)),
    (0x0082DDD8, "cosine", dict(regs=TC, st0=True)),
    (0x00694F0C, None, dict(regs=TC)),
    (0x007A406C, None, dict(regs=TC)),
    (0x00807ED0, "table", dict()),
    (0x006ACC5C, "row_a", dict(args=1)),
    (0x006ACC80, "row_b", dict(args=1)),
    (0x0069807C, None, dict(args=5)),
    (0x0069872C, "slot_check", dict(regs=TC, args=1, pop=4)),
    (0x00687C48, "status", dict()),
    (ENTITY_SLOT_38, "slot38", dict(regs=TC)),
    (0x00698748, "probe", dict(regs=TC, args=2, pop=8)),
    (0x0069891C, "probe_b", dict(regs=TC, args=2, pop=8)),
    (0x007A9180, "distance", dict(args=2, st0=True)),
    (0x008587A5, "random", dict()),
    (0x008003E0, None, dict(regs=TC, deref=[("ecx", 24)])),
    (0x006A9EA4, "valid", dict(regs=TC, deref=[("ecx", 8)])),
    (0x0062F830, "attendant", dict(args=3)),
    (0x00698954, "spend", dict(regs=TC, args=2, pop=8)),
    (0x007191D0, "notify", dict(args=1)),
    (0x006950B8, None, dict()),
    (0x006A7AF4, None, dict()),
    (0x006A796C, None, dict()),
    (0x006A7ABC, None, dict()),
    (0x006A7A84, None, dict()),
    (0x006A7A18, None, dict()),
    (0x007A41D0, None, dict()),
    (0x006970E8, None, dict()),
    (0x006AA0CC, "cleared", dict()),
    (0x0068BE84, "shortcut", dict()),
    (0x00692804, None, dict(regs=TC)),
    (0x00793228, "mode", dict()),
    (0x00691A98, None, dict(regs=TC)),
    (0x0068600C, None, dict(regs=TC)),
    (0x00687D30, None, dict(regs=TC, args=1, pop=4)),
    (0x005E3AAC, "counter", dict(args=1)),
    (0x005C3A80, "item", dict(args=1)),
    (0x00687904, "accepted", dict(regs=TC, args=1, pop=4)),
    (ITEM_SLOT_7C, "slot7c", dict(regs=TC)),
    (ITEM_SLOT_48, None, dict(regs=TC)),
    (0x0069792C, "equipped", dict(regs=TC, args=1, pop=4)),
    (0x00807D60, "lobby", dict()),
    (0x00688C58, None, dict(regs=TC)),
    (0x00688C68, "stamp", dict(regs=TC)),
    (0x006893F0, "block", dict(regs=TC, args=1, pop=4)),
    (0x006DC358, "system", dict()),
    (0x005CABA4, "allocation", dict(args=1)),
    (0x007A37DC, None, dict(regs=TC, args=2, pop=8)),
    (0x007B9CCC, "bound", dict(regs=TC, args=1, pop=4)),
    (0x006875A0, None, dict(regs=TC)),
    (0x00695188, None, dict(regs=TC, args=1, pop=4)),
    (0x00687610, None, dict(regs=TC)),
    (0x006876B0, "placed", dict(regs=TC)),
    (0x006A3A30, None, dict(regs=TC, args=1, pop=4)),
    (0x006AD264, None, dict(regs=TC, args=1, pop=4)),
    (0x006ACE3C, None, dict(regs=TC, args=1, pop=4)),
    (0x006AD0E4, None, dict(args=3)),
    (0x00699FD8, "technique", dict(regs=TC, args=2, pop=8)),
]
EAX_STUB = (0x0068D5AC, "actor")

PICK_RECORD = {0x008003E0: dict(regs=TC, deref=[("ecx", 20)])}

IMAGE = {}


def run(entry, size, regions, ecx=0, stack=(), overrides=None, extras=None, **cells):
    """One vector: the regions (address -> bytes) and the named return value lists of the stubs (kept in the vector).

    overrides maps a stub ident to the keyword arguments that replace its entry in STUB_SPECS for this vector; extras are
    further vector fields. A stub answers from its 16-entry return list, so no stub is called more than 16 times with one.
    """
    values = {name: [v & 0xFFFFFFFF for v in (raw if isinstance(raw, (list, tuple)) else [raw])] for name, raw in cells.items()}
    known = {name for _, name, _ in STUB_SPECS if name} | {EAX_STUB[1]}
    unknown = set(values) - known
    if unknown:
        raise ValueError(f"unknown cells {unknown}")
    overrides = overrides or {}
    stubs = [Stub(ident, ret=values.get(name, [0]), **overrides.get(ident, spec)) for ident, name, spec in STUB_SPECS]
    stubs.append(FieldActorRuntimeEaxStub(EAX_STUB[0], regs=("edx",), ret=values.get(EAX_STUB[1], [0])))
    return scenario(IMAGE["read"], entry, size, sorted(regions.items()), stubs, ecx=ecx, stack=stack, **values, **(extras or {}))


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int) or ("b", int)."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def entity(fields=(), seed=0x5A):
    """The entity object with its vtable at VTABLE."""
    return build(OBJ_SIZE, [(0, VTABLE)] + list(fields), seed)


def entity_vtable():
    """The entity vtable: slot 0x38 names the stubbed image function."""
    return build(0x100, [(0x38, ENTITY_SLOT_38)], 0x00)


def motion_vectors():
    """0x00695254..0x00695444: the ground snap, the angle update, the stat refresh and the small entity queries."""
    vectors = []
    hit_record = build(0x10, [(4, HIT_VECTOR)], 0x31)
    hit_vector = build(0x10, [(0, 0x11111111), (4, 0x22222222), (8, 0x33333333)], 0x32)
    for index, (cursor, ground) in enumerate([(0, HIT), (1, HIT), (5, 0), (0x10, HIT), (0x11, 0), (0x80000000, HIT), (0xFFFFFFFF, HIT), (0x0F, 0)]):
        fields = [(0x784, cursor), (0x3C, 0xC0000000 + index)]
        for slot in range(0x11):
            fields += [(0x788 + slot * 8, 0x10000 * slot + 0x100 + index), (0x78C + slot * 8, 0x20000 * slot + 0x200)]
        regions = {OBJ: entity(fields), HIT: hit_record, HIT_VECTOR: hit_vector}
        vectors.append(run(0x00695254, 126, regions, ecx=OBJ, ground=ground))

    for gate, ext, a, c, sine, cosine in [(0, 0, 0, 4, 0.5, -1.0), (0, 0x40000000, 4, 4, 1.0, 0.0), (1, 0, 0, 4, -0.25, 2.5), (1, 0x40000000, 4, 4, 0.75, 0.125),
                                          (1, 0, 0, 0, QNAN, 1.0), (1, 0, 8, 0x10, 3.0, 4.0), (1, 0, 0x10, 0x18, -2.0, 5.0), (0xFFFFFFFF, 1, 0xC, 0x3C, 1e-20, -1e20),
                                          (1, 0, 0x12345678, 0x0F0F0F0C, 0.0, -0.0)]:
        fields = [(0x60, 0x4000 + gate), (0x45C, ext), (0x36C, a), (0x374, c), (0x370, 0xAAAA5555)]
        raw = [v if isinstance(v, int) and v == QNAN else f32(v) for v in (sine, cosine)]
        vectors.append(run(0x006952D4, 107, {OBJ: entity(fields)}, ecx=OBJ, sine=raw[0], cosine=raw[1], table=gate))

    for argument, stats, rows in [(0x40200000, 0x40210000, (0x968A60, 0x9688E0)), (0, 0, (0, 0)), (0xFFFFFFFF, 0x12345678, (0x80000000, 1))]:
        vectors.append(run(0x00695340, 52, {OBJ: entity([(0x2B4, stats)])}, ecx=OBJ, stack=[argument], row_a=rows[0], row_b=rows[1]))

    for argument, result in [(0, 0), (3, 1), (0xFFFFFFFF, 0x12345678)]:
        vectors.append(run(0x00695374, 18, {OBJ: entity()}, ecx=OBJ, stack=[argument], slot_check=result))

    for status, flags in [(0, 0x10), (0, 0), (1, 0x10), (0xFFFFFFFF, 0xFFFFFFFF), (0, 0xFFFFFFEF), (0x100, 0x10)]:
        vectors.append(run(0x00695388, 33, {OBJ: entity([(0x964, flags)])}, ecx=OBJ, status=status))

    for entry, size, cell in [(0x006953F0, 47, "probe"), (0x00695420, 34, "probe_b")]:
        for kind, slot, result in [(0x05, 0x1234, 0), (0xFE, 0, 1), (0x80, 0xFFFFFFFF, 0x100), (0x7F, 7, 0xFFFFFFFF)]:
            regions = {OBJ: entity([b(0x961, kind)]), VTABLE: entity_vtable()}
            vectors.append(run(entry, size, regions, ecx=OBJ, slot38=slot, **{cell: result}))
    return vectors


def node(key, flag, next_node, rank, position, motion, seed):
    """One list node (0x100 bytes) of the manager list."""
    fields = [(4, key), (0x10, next_node), (0x84, flag), (0x68, f32(rank)), (0x60, motion),
              (0x38, position[0]), (0x3C, position[1]), (0x40, position[2])]
    return build(NODE_SIZE, fields, seed)


def node_list(specs):
    """Regions for a chain of nodes at NODES; specs are (key, flag, rank) and return (regions, head)."""
    regions = {}
    for index, (key, flag, rank) in enumerate(specs):
        address = NODES + index * NODE_SIZE
        following = NODES + (index + 1) * NODE_SIZE if index + 1 < len(specs) else 0
        regions[address] = node(key, flag, following, rank, (0x01000000 + index, 0x02000000 + index, 0x03000000 + index), 0x7000 + index, 0x60 + index)
    return regions, (NODES if specs else 0)


def neighbour_globals(head, actors=(), key=KEY):
    """The manager global, the list key and the actor table of 12 entries."""
    table = list(actors) + [0] * (12 - len(actors))
    globals_image = bytearray(fill(GLOBALS_SIZE, 0x77))
    for index, actor in enumerate(table):
        struct.pack_into("<I", globals_image, 0xC + index * 4, actor)
    return {MANAGER_GLOBAL: dword(MANAGER), MANAGER: build(0x40, [(0x18, head)], 0x44), KEY_GLOBAL: dword(key), GLOBALS: bytes(globals_image)}


def actor_blocks(count):
    """count actor records (0x100 bytes each) at ACTORS."""
    return {ACTORS + 0x100 * index: build(0x100, [(0x38, 0x0A000000 + index)], 0x20 + index) for index in range(count)}


def neighbour_vectors():
    """0x00695444, 0x00695650 and 0x00695930: the nearby-player pick, the id lookup in the manager list and the attendant subcommand."""
    vectors = []
    far, near = f32(3000.0), f32(10.0)
    own = [h(0x1C, 2), h(0x32C, 0), (0x38, 0xAAAA0001), (0x3C, 0xAAAA0002), (0x40, 0xAAAA0003), (0x60, 0xAAAA0004)]
    actors = [ACTORS + 0x100 * k for k in range(3)]

    def pick(fields=own, specs=(), table=(), distance=(far,), random=(0,), ecx=OBJ, extra=None):
        regions, head = node_list(specs)
        regions.update(neighbour_globals(head, table))
        regions.update(actor_blocks(3))
        if ecx == OBJ:
            regions[OBJ] = entity(fields)
        else:
            regions[NULL_PAGE] = build(0x400, fields, 0x3C)
        regions.update(extra or {})
        vectors.append(run(0x00695444, 521, regions, ecx=ecx, distance=list(distance), random=list(random), overrides=PICK_RECORD))

    pick()
    pick(fields=own[:1] + [h(0x32C, 2)] + own[2:])
    pick(specs=[(KEY, 0, 3.7)], table=[actors[0], actors[1], OBJ], distance=[far, far], random=[0])
    pick(specs=[(KEY, 0, 3.7)], table=[actors[0], actors[1], OBJ], distance=[far, far], random=[0x7FFF])
    pick(specs=[(KEY, 0, 3.7)], table=[actors[0], actors[1], OBJ], distance=[far, near], random=[0x7FFF])
    pick(specs=[(KEY, 0, 3.7)], table=[actors[0], actors[1], OBJ], distance=[QNAN], random=[0x4000])
    pick(specs=[(KEY, 0, -2.5), (KEY + 1, 0, 1.0), (KEY, 1, 2.0), (KEY, 0, 70000.9), (KEY, 0, 1e10)], table=[0, actors[2]],
         distance=[far, f32(2500.0), far, far], random=[0x7FFF])
    for random in (0, 0x2000, 0x4000, 0x6000, 0x7FFF, 12345):
        specs = [(KEY, 0, float(k)) for k in range(7)]
        pick(specs=specs, table=[actors[0]], distance=[far], random=[random])
    pick(fields=[h(0x1C, 0xFFFF), h(0x32C, 2)], specs=[(KEY, 0, 1.5), (KEY, 0, 2.5)], table=actors, distance=[far], random=[0x7FFF])
    pick(fields=[h(0x1C, 1), h(0x32C, 3)], specs=[(KEY, 0, 1.5), (KEY, 0, 2.5)], table=actors, distance=[far, far, far, far, f32(2499.0)], random=[0x7FFF])
    pick(fields=[h(0x1C, 0), h(0x32C, 0xFFFF)], specs=[(KEY, 0, 9.0)], table=[OBJ] + actors, distance=[f32(-1.0)], random=[0x10])
    pick(fields=[h(0x1C, 5), h(0x32C, 2)], ecx=NULL_PAGE)
    pick(fields=[h(0x1C, 5), h(0x32C, 2)], specs=[(KEY, 0, 4.0)], table=[actors[0]], distance=[far], random=[0x7FFF], ecx=NULL_PAGE)

    def lookup(ident, specs=(), fields=(h(0x1C, 3), h(0x32C, 0)), ecx=OBJ, key=KEY):
        regions, head = node_list(specs)
        regions.update(neighbour_globals(head, (), key))
        if ecx == OBJ:
            regions[OBJ] = entity(list(fields))
        else:
            regions[NULL_PAGE] = build(0x400, list(fields), 0x3C)
        vectors.append(run(0x00695650, 223, regions, ecx=ecx, stack=[ident]))

    lookup(7)
    lookup(7, specs=[(KEY + 1, 0, 7.0), (KEY, 1, 7.0), (KEY, 0, 6.0)])
    lookup(7, specs=[(KEY, 0, 6.5), (KEY, 0, 7.9), (KEY, 0, 7.0)])
    lookup(7, specs=[(KEY, 0, 7.2)], fields=(h(0x1C, 3), h(0x32C, 2)))
    lookup(0x10007, specs=[(KEY, 0, 7.2)], fields=(h(0x1C, 0xFFFF), h(0x32C, 0xFFFF)))
    lookup(0xFFFF, specs=[(KEY, 0, -3.5), (KEY, 0, 65535.5)])
    lookup(0, specs=[(KEY, 0, -0.5)], ecx=NULL_PAGE, fields=(h(0x1C, 9), h(0x32C, 2)))
    lookup(2, specs=[(KEY, 0, 1e12), (KEY, 0, 2.0)], key=0)

    def attendant(record, valid=1, actor=ACTORS, created=1, spent=1, kind=1, notified=0x55):
        regions = {REC: build(0x10, [(0, record[0]), (4, record[1])], 0x11), ACTORS: build(0x400, [h(0x32C, kind), h(0x1C, 0x0102)], 0x22)}
        vectors.append(run(0x00695930, 144, regions, stack=[REC], valid=valid, actor=actor, attendant=created, spend=spent, notify=notified))

    attendant((0x00030283, 0x00050004), valid=0)
    attendant((0x00030283, 0x00050004), actor=0)
    attendant((0x00030283, 0x00050004), created=0)
    attendant((0x00030283, 0x00050004), kind=0)
    attendant((0xFFFF0283, 0x8001FFFF), kind=1, spent=0)
    attendant((0x0000FFFF, 0x00000000), kind=0xFFFF, spent=0x1234)
    attendant((0x000B0283, 0x7FFF8000), kind=1, notified=0xFFFFFFFF)
    return vectors


def setup_vectors():
    """0x00695A80..0x006960E4: the global setup and the per-entity setup steps of the constructor."""
    vectors = []
    for cleared in (0, 0x12345678):
        vectors.append(run(0x00695A80, 83, {GLOBALS: fill(GLOBALS_SIZE, 0x77)}, cleared=cleared))

    for seed in (0x00, 0x5A, 0xFF):
        base = build(BASE_SIZE, [b(o, 0x10 + k) for k, o in enumerate((7, 0x23, 0x3F, 0x5B, 0x77, 0x93, 0xAF, 0xCB))] if seed == 0x5A else [], seed)
        vectors.append(run(0x00695AD4, 116, {OBJ: entity(seed=0xA5), BASE: base}, ecx=OBJ, stack=[BASE]))

    def apply_c(kind=0, flags=0, shortcut=0, lobby=0, status=1, mode=0, probe=0):
        fields = [h(0x32C, kind), (0x964, flags), h(0x2BC, 0x1234), h(0x2BE, 0xFEDC), h(0x1C, 3), b(0x961, 2), (0x33C, 0x00F0F0F0)]
        base = build(BASE_SIZE, [b(0x173, 0x81), b(0x18F, 0x02), b(0x1AB, 0xF3)], 0x66)
        regions = {OBJ: entity(fields), BASE: base, SHORTCUT_GLOBAL: dword(lobby), VTABLE: entity_vtable()}
        vectors.append(run(0x00695B48, 197, regions, ecx=OBJ, stack=[BASE], shortcut=shortcut, status=status, mode=mode, probe_b=probe, slot38=0x77))

    apply_c()
    apply_c(kind=2, shortcut=0, lobby=0)
    apply_c(kind=2, shortcut=1, lobby=0)
    apply_c(kind=2, shortcut=0, lobby=1)
    apply_c(kind=2, shortcut=0, lobby=2, flags=0x10, status=0, mode=0x1FF)
    apply_c(kind=1, flags=0x10, status=0, mode=5, probe=0xABCD)
    apply_c(kind=0xFFFF, flags=0xFFFFFFEF, status=0, mode=0x80)
    apply_c(kind=2, flags=0x10, status=1, mode=1)

    def apply_b(entries, count=None, kind=0, flag_global=0, shortcut=0, lobby=1, items=(), accepted=(), slots=(), equipped=(), counters=(), record=REC, extra=None):
        fields = [h(0x32C, kind), h(0x1C, 2), (0x33C, 0x0F0F0F0F)]
        rec = bytearray(fill(0x200, 0x13))
        rec[0] = len(entries) if count is None else count
        for index, (flags, ident) in enumerate(entries):
            struct.pack_into("<II", rec, 4 + index * 0x1C + 4, flags, ident)
        globals_image = build(GLOBALS_SIZE, [(0, flag_global), (4, 0x40800000)], 0x77)
        regions = {OBJ: entity(fields), GLOBALS: globals_image, ITEMS: build(0x400, [(k * 0x40, ITEM_VTABLE) for k in range(8)], 0x45),
                   ITEM_VTABLE: build(0x100, [(0x7C, ITEM_SLOT_7C), (0x48, ITEM_SLOT_48)], 0)}
        if record == REC:
            regions[REC] = bytes(rec)
        regions.update(extra or {})
        vectors.append(run(0x00695C10, 379, regions, ecx=OBJ, stack=[record], shortcut=shortcut, lobby=lobby, item=list(items) or [0],
                           accepted=list(accepted) or [0], slot7c=list(slots) or [0], equipped=list(equipped) or [0], counter=list(counters) or [0]))

    item = lambda k: ITEMS + k * 0x40
    apply_b([], kind=2, shortcut=1)
    apply_b([(8, 1)], kind=2, shortcut=0, items=[0], counters=[0x99])
    apply_b([], lobby=0)
    apply_b([(8, 1), (8, 2), (8, 3)], flag_global=1, items=[0, 0, 0], lobby=0)
    apply_b([(8, 1), (0, 2), (8, 3), (8, 4), (0xFFFFFFFF, 5)], items=[0, item(1), item(2), item(3), item(4)], accepted=[1, 0, 1, 1],
            slots=[2, 0x83, 0x83], equipped=[1, 0], counters=[0x10, 0x20, 0x30, 0x40, 0x50])
    apply_b([(8, 1), (8, 2)], items=[item(0), item(5)], accepted=[1, 1], slots=[0xFFFFFF05, 0xFFFFFF05, 0x0C, 0x0C], equipped=[0, 0], lobby=0, counters=[1, 2])
    apply_b([(8, 7)] * 3, count=0x10, flag_global=0xFFFFFFFE, items=[0], counters=[0xABC])
    apply_b([], record=0xFFFFFFFC, extra={0xFFFFFF00: fill(0x100, 0x00)}, lobby=0)

    for kind, stamp in [(6, 0x1234), (5, 0), (0xFFFF, 7), (0x10006, 9)]:
        vectors.append(run(0x00695D8C, 31, {OBJ: entity([h(0x32C, kind)])}, ecx=OBJ, stamp=stamp))

    for seed, blocks in [(0x00, [OBJ + 0x538, OBJ + 0x538]), (0xC3, [SPOT, SPOT + 0x80]), (0x5A, [OBJ + 0x600, OBJ + 0x5AC])]:
        regions = {OBJ: entity(seed=0x5A), BASE: build(BASE_SIZE, [(k * 4, 0x01010101 * k) for k in range(0x3A)], seed), SPOT: fill(0x100, 0x99)}
        vectors.append(run(0x00695DAC, 43, regions, ecx=OBJ, stack=[BASE], block=blocks))
    for blocks in ([OBJ + 0x538, OBJ + 0x538], [SPOT, SPOT + 0x40]):
        vectors.append(run(0x00695DD8, 39, {OBJ: entity(), SPOT: fill(0x100, 0x99)}, ecx=OBJ, block=blocks))

    for system, kind, extension, allocation in [(1, 0, 0x40500000, SPOT), (1, 0, 0, SPOT), (1, 0, 0, 0), (0, 1, 0, SPOT), (0, 3, 0, SPOT), (0, 3, 0x40500000, SPOT),
                                                (0, 1, 0, 0), (0, 0, 0, SPOT), (0, 0xFFFF, 0, SPOT), (2, 2, 0, SPOT), (0, 1, 0x40500000, 0)]:
        regions = {OBJ: entity([h(0x32C, kind), h(0x1C, 0x0203), (0x45C, extension)])}
        vectors.append(run(0x00695E00, 293, regions, ecx=OBJ, system=system, allocation=allocation))

    for kind in (0xFFFF, 0, 1, 2, 3, 4, 5, 6, 7, 0x8003):
        for flag in (0, 1):
            if flag and kind not in (1, 2, 3, 6):
                continue
            fields = [h(0x32C, kind), (0x8FC, flag * 0x80000000), (0x38, 0x11), (0x3C, 0x22), (0x40, 0x33), (0x770, 0xDEADBEEF)]
            vectors.append(run(0x00695F28, 212, {OBJ: entity(fields)}, ecx=OBJ, bound=0x100 + kind))

    for ident, base in [(0, 0x40800000), (3, 0x40800000), (0xFFFF, 0xFFFF0000)]:
        regions = {OBJ: entity([h(0x1C, ident)]), GLOBALS: build(GLOBALS_SIZE, [(8, base)], 0x77)}
        vectors.append(run(0x00695FFC, 57, regions, ecx=OBJ, placed=0x5000 + ident))

    for ident in (0, 0x1234, 0xFFFF):
        vectors.append(run(0x00696038, 39, {OBJ: entity([h(0x1C, ident)])}, ecx=OBJ))

    for seed, kind, results in [(0x00, 0x00, [0]), (0x5A, 0x05, [1, 2, 3, 0xFFFFFFFF]), (0xFF, 0xFF, [0x80000000])]:
        base = bytearray(fill(BASE_SIZE, seed))
        base[0x3A1] = kind
        if seed == 0x5A:
            for k in range(19):
                base[0x4C8 + k] = (k * 37) & 0xFF
                base[6 + k * 0x1C] = (k * 91 + 7) & 0xFF
        regions = {OBJ: entity([h(0x1C, 0x0102), b(0x961, 0x80 if seed == 0xFF else 3)]), BASE: bytes(base)}
        table = [(results[k % len(results)] + k * 0x01010101) & 0xFFFFFFFF for k in range(0x100)]
        packed = bytes((value & 0xFF) for value in table)
        overrides = {0x00699FD8: dict(regs=TC, args=2, pop=8, table=packed)}
        vectors.append(run(0x00696060, 130, regions, ecx=OBJ, stack=[BASE], overrides=overrides, extras={"technique_table": list(packed)}))
    return vectors


def generate(read):
    """Write the four fixtures."""
    IMAGE["read"] = read
    write("00695254_field_actor_runtime_motion.json", motion_vectors())
    write("00695444_field_actor_runtime_neighbours.json", neighbour_vectors())
    setup = setup_vectors()
    split = next(index for index, vector in enumerate(setup) if vector["entry"] == 0x00695D8C)
    write("00695A80_field_actor_runtime_setup.json", setup[:split])
    write("00695D8C_field_actor_runtime_steps.json", setup[split:])
