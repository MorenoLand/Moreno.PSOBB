"""Batch 201, tag af: 0x0063B0F0..0x0063BF48, the torabasami field trap (bm_fs_obj_o_torabasami / bm_obj_ruins_pillar / bm_obj_seabed_pillar, vtable 0xB2D940).

The countdown and release (0x0063B0F0, 0x0063B2CC), the sibling deleting destructor (0x0063B370), the parameter initializer (0x0063B394), the hit slot
(0x0063B3B4), the factory no function table lists (0x0063B4E8), the destructor (0x0063B564), the constructor (0x0063B5B4) and the vtable slots 0x160, 0x150,
0x14C and 0x144 (0x0063B7F8, 0x0063B828, 0x0063B930, 0x0063BE8C).
"""

import math
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from unicorn.x86_const import UC_X86_REG_EAX, UC_X86_REG_ST0  # noqa: E402
from vectors import execute, extension_read, read_extended, write  # noqa: E402
from vectors_low import (FS_BASE, FS_SENTINEL, LOG, LOG_ENTRY, LOG_SIZE, STUB_PAGE, STUBS, Stub, dword,  # noqa: E402
                         fill, scenario)

FPCW = {"fpcw": 0x027F}
OBJ = 0x40200000
TVT = 0x40300000
TARGET = 0x40500000
LINKED = 0x40510000
PLAYER = 0x40600000
TABLE = 0x40700000
RECORD = 0x40710000
INFO = 0x40800000
INFO2 = 0x40810000
SLOT60 = 0x40E00600
VTABLE = 0xB2D940
SPAWN_SLOT = 0xB2D954
SCRATCH = 0xAAB4E4

NAN = 0x7FC00000
INF = 0x7F800000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=()):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("f", float) or bytes."""
    image = bytearray(fill(size, 0x00))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, tuple) and value[0] == "b":
            struct.pack_into("<I", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def vec(x, y, z):
    """Three floats as bytes."""
    return struct.pack("<3f", x, y, z)


def f(value):
    """A float field."""
    return ("f", value)


def h(value):
    """A word field."""
    return ("h", value)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return address, read(address, size)


def catalog(rets, normalized=None, transformed=None, record_write=None, record_stores=()):
    """Every callee of the torabasami functions, with the results the vector replays."""
    def r(ident):
        return rets.get(ident, [0])

    def stub(ident, **kw):
        return Stub(ident, ret=r(ident), **kw)

    return [
        stub(0x7706B0, args=1, regs=("ecx",), pop=4), stub(0x770738, regs=("ecx",)),
        stub(0x7714CC, args=2, regs=("ecx",), pop=8), stub(0x77A1F4, regs=("ecx",)),
        stub(0x7B52C4, args=2, regs=("ecx",), pop=8), stub(0x7B52EC, args=2, regs=("ecx",), pop=8),
        stub(0x807AC0), stub(0x8144B0, args=5, deref=[(2, 12)]), stub(0x50B510, args=2, deref=[(0, 12)]),
        stub(0x68D5A8, args=1), stub(0x7A9180, args=2, deref=[(0, 12), (1, 12)], st0=True),
        stub(0x6937C8, args=4, regs=("ecx",), pop=16), stub(0x685514, regs=("ecx",)), stub(0x6DC358),
        stub(0x7B5038, args=1, regs=("ecx",), pop=4, deref=[(0, 4)],
             writes=[(0, record_write)] if record_write is not None else [], stores=list(record_stores)),
        stub(0x639E50, args=2, regs=("ecx",), pop=8, deref=[(0, 4)]),
        stub(0x63DA1C, args=1, regs=("ecx",), pop=4, st0=True), stub(0x7B5264, args=1, regs=("ecx",), pop=4, st0=True),
        stub(0x63BF48, regs=("ecx",)), stub(0x63C638, args=2, regs=("ecx",), pop=8), stub(0x63C5D0, regs=("ecx",)),
        stub(0x63A81C, regs=("ecx",)), stub(0x7BA33C, args=1, regs=("ecx",), pop=4), stub(0x4FBF00, args=1),
        stub(0x61CDB0, regs=("ecx",)), stub(0x6946A8, args=2), stub(0x816EEC, args=1),
        stub(0x782868, args=1, deref=[(0, 12)], st0=True, fills=[(0, normalized)] if normalized is not None else []),
        stub(0x82F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]), stub(0x82D990, regs=("ecx",)),
        stub(0x82D8BC, regs=("ecx", "edx")),
        stub(0x82EAB8, args=1, regs=("ecx",), pop=4, deref=[("edx", 12)], fills=[(0, transformed)] if transformed is not None else []),
        stub(0x82DA80), stub(0x6E3408, args=4, deref=[(1, 12), (2, 12)]), stub(0x6E9E14, args=4, deref=[(1, 12), (2, 12)]),
        stub(0x6E38E0, args=4, deref=[(1, 12)]), stub(0x6E46AC, args=3, deref=[(1, 12)]),
        stub(0x6F3BA4, args=7, regs=("ecx",), pop=0x1C, deref=[(1, 12), (2, 12)]), stub(0x814298, args=4, deref=[(1, 12)]),
        stub(0x5CABA4, args=1), stub(0x5C2F74, args=1),
        stub(SLOT60, args=6, regs=("ecx",), pop=0x18, st0=True),
    ]


def run(read, entry, size, regions, rets=None, st0=False, ecx=0, stack=(), normalized=None, transformed=None, record_write=None,
        record_stores=(), vtable=False, **extra):
    """Run one function with every torabasami callee stubbed; st0 also records the float it returns."""
    rets = {k: ([v] if isinstance(v, int) else list(v)) for k, v in (rets or {}).items()}
    regions = list(regions) + ([image(read, VTABLE, 0x170)] if vtable else [])
    stubs = catalog(rets, normalized, transformed, record_write, record_stores)
    extra["rets"] = {f"{k:08x}": [x & 0xFFFFFFFF for x in v] for k, v in rets.items()}
    if normalized is not None:
        extra["normalized"] = list(struct.unpack("<3I", normalized))
    if transformed is not None:
        extra["transformed"] = list(struct.unpack("<3I", transformed))
    if record_write is not None:
        extra["record_write"] = record_write
    if record_stores:
        extra["record_stores"] = [[a, v] for a, v in record_stores]
    if not st0:
        return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=FPCW, **extra)
    regions = [(address, bytes(data)) for address, data in regions]
    regions.append((FS_BASE, struct.pack("<I", FS_SENTINEL) + bytes(0x7C)))
    memory = list(regions) + [(LOG, bytes(LOG_SIZE))]
    by_ident = {}
    for index, stub in enumerate(stubs):
        page = STUBS + STUB_PAGE * index
        memory.append((page, stub.code(page)))
        memory.append((stub.ident, b"\xe9" + struct.pack("<i", page - (stub.ident + 5))))
        by_ident[stub.ident & 0xFFFFFFFF] = stub
    values = dict(FPCW)
    values.setdefault("ecx", ecx)
    values.setdefault("edx", 0)
    machine, captured = execute(read, None, entry, size, stack, values, memory,
                                [(a, len(d)) for a, d in regions] + [(LOG, LOG_SIZE)], fs_base=FS_BASE, count=1000000)
    log = bytes(captured[LOG])
    calls, frame = [], {}
    for k in range(struct.unpack_from("<I", log, 0)[0]):
        raw = log[0x100 + LOG_ENTRY * k: 0x100 + LOG_ENTRY * (k + 1)]
        calls.append(by_ident[struct.unpack_from("<I", raw, 0)[0]].line(raw, frame))
    result = read_extended(extension_read(machine, UC_X86_REG_ST0))
    vector = {"entry": entry, "ecx": values["ecx"], "edx": 0, "stack": [v & 0xFFFFFFFF for v in stack]}
    vector.update(extra)
    vector["st0"] = bits(result)
    vector["eax"] = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    vector["regions"] = [[a, d.hex()] for a, d in regions]
    vector["after"] = [[a, bytes(captured[a]).hex()] for a, _ in regions]
    vector["calls"] = calls
    return vector


def generate(read):
    """Write the fixtures."""
    write("0063B0F0_torabasami_countdown.json", countdown_vectors(read))
    write("0063B2CC_torabasami_release.json", release_vectors(read))
    write("0063B370_torabasami_slots.json", slot_vectors(read))
    write("0063B4E8_torabasami_construct.json", construct_vectors(read))
    phases, scans = snap_vectors(read)
    write("0063B930_torabasami_snap_phases.json", phases)
    write("0063B930_torabasami_snap_scan.json", scans)


def target_world(obj_fields=(), target_fields=(), linked=-3.0, player=None, extra_regions=()):
    """The object, a target entity with its linked record, three words of a player and the vtable of the target."""
    words = {0x30: 0xFFFFFFFF, 0x33C: 1, 0x3F0: 0x1234}
    words.update(player or {})
    return [
        (OBJ, build(0x378, [(0x30, 0xFFFFFFFF), (0x38, f(1.5)), (0x3C, f(2.5)), (0x40, f(3.5)), (0x33C, f(50.0)), (0x340, f(40.0)),
                            (0x1C, h(0x4000)), (0x2E, h(7)), (0x28, h(5))] + list(obj_fields))),
        (TARGET, build(0x330, [(0, TVT), (0x1C, h(0x2222)), (0x28, h(5)), (0x2E, h(7)), (0x30, 0xFFFFFFFF), (0x32C, h(1)), (0x38, f(10.0)),
                               (0x3C, f(11.0)), (0x40, f(12.0)), (0xA4, LINKED), (0x300, f(4.0)), (0x304, f(5.0)), (0x308, f(6.0))] + list(target_fields))),
        (LINKED, build(0x10, [(0xC, f(linked))])),
        (TVT + 0x60, dword(SLOT60)),
        (0xA9C4F4, dword(0x2222)), (0xAAFCA0, dword(0x1234)),
    ] + [(PLAYER + offset, dword(value)) for offset, value in words.items()] + list(extra_regions)


# ----------------------------------------------------------------------------------------------------------------------
# The countdown, the release and the scan slot.

def countdown_vectors(read):
    """0x0063B0F0, the countdown."""
    vectors = []
    # The countdown while it stays positive: every area id around the jump table.
    for area in (0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 20, 21, 22, 23, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000):
        world = target_world([(0x6C, f(2.0)), (0x354, f(1.0))])
        vectors.append(run(read, 0x63B0F0, 475, world, rets={0x807AC0: area}, ecx=OBJ, area=area))
    for lift in (-0.5, 0.0):  # sum exactly at the edge: 0.5 + (-0.5) = 0 is not positive
        world = target_world([(0x6C, f(0.5)), (0x354, f(lift))])
        vectors.append(run(read, 0x63B0F0, 475, world, rets={0x807AC0: 4, 0x7714CC: 0xFFFF}, ecx=OBJ))
    # The spring: no target, target id without entity, entity in and out of reach, held and not held.
    spring = [(0x6C, f(-1.0)), (0x354, f(0.5))]
    vectors.append(run(read, 0x63B0F0, 475, target_world(spring), rets={0x7714CC: 0xFFFF}, ecx=OBJ))
    vectors.append(run(read, 0x63B0F0, 475, target_world([(0x6C, ("b", NAN)), (0x354, f(1.0))]), rets={0x7714CC: 0x10001}, ecx=OBJ))
    vectors.append(run(read, 0x63B0F0, 475, target_world(spring), rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: 0}, ecx=OBJ))
    for distance, state, remainder, linked in ((1000.0, 1, 40.0, -3.0), (1000.0, 2, 40.0, -3.0), (1000.0, 1, 40.0, 10.0),
                                               (1600.0, 1, 50.0, 10.0), (1599.0, 1, 50.0, 10.0), (0.0, 0, 50.0, 10.0),
                                               (1000.0, -1, 40.0, -3.0), (4000.0, 1, 40.0, -3.0), (1000.0, 1, 40.0, 1.0e9)):
        world = target_world(spring + [(0x340, f(remainder))], [(0x32C, h(state))], linked=linked)
        vectors.append(run(read, 0x63B0F0, 475, world,
                           rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: TARGET, 0x7A9180: bits(distance)}, ecx=OBJ))
    vectors.append(run(read, 0x63B0F0, 475, target_world(spring + [(0x340, ("b", NAN))]),
                       rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: TARGET, 0x7A9180: bits(10.0)}, ecx=OBJ))
    vectors.append(run(read, 0x63B0F0, 475, target_world(spring + [(0x340, ("b", INF))]),
                       rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: TARGET, 0x7A9180: bits(10.0)}, ecx=OBJ))

    return vectors


def release_vectors(read):
    """0x0063B2CC (release) and 0x0063BE8C (scan slot)."""
    vectors = []
    for build_mode in (0, 1, 2):
        for target in (0, TARGET):
            for local, ident in ((0x2222, 0x2222), (0x2222, 0x3333), (0x12345678, 0x2222)):
                for flag in (1, 0, 2):
                    world = target_world([], [(0x1C, h(ident))], player={0x33C: flag})
                    world = [(a, d) for a, d in world if a != 0xA9C4F4] + [(0xA9C4F4, dword(local))]
                    vectors.append(run(read, 0x63B2CC, 164, world,
                                       rets={0x6DC358: build_mode, 0x770738: target, 0x68D5A8: PLAYER}, ecx=OBJ))
    world = target_world()
    vectors.append(run(read, 0x63B2CC, 164, world, rets={0x6DC358: 1, 0x770738: TARGET, 0x68D5A8: 0}, ecx=OBJ))
    vectors.append(run(read, 0x63B2CC, 164, world, rets={0x6DC358: 0, 0x770738: TARGET, 0x68D5A8: 0}, ecx=OBJ))

    # The scan slot.
    for switch, flag in ((0xFFFFFFFF, 0), (5, 1), (5, 0), (5, 0x101), (0x12345, 1), (0x12345, 3), (0, 1), (0xFF, 1)):
        world = target_world([(0x36C, switch)])
        vectors.append(run(read, 0x63BE8C, 187, world, rets={0x816EEC: flag, 0x7714CC: 0xFFFF}, ecx=OBJ))
    scan = [(0x36C, 0xFFFFFFFF)]
    vectors.append(run(read, 0x63BE8C, 187, target_world(scan), rets={0x7714CC: 0xFFFF}, ecx=OBJ))
    vectors.append(run(read, 0x63BE8C, 187, target_world(scan), rets={0x7714CC: 0x1FFFF}, ecx=OBJ))
    vectors.append(run(read, 0x63BE8C, 187, target_world(scan), rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: 0}, ecx=OBJ))
    for reach, distance in ((50.0, 2000.0), (50.0, 2500.0), (50.0, 3000.0), (-50.0, 2000.0), (0.0, 0.0), (0.0, -1.0), (1.0e20, 1.0e30),
                            (NAN, 1.0)):
        reach_field = ("b", reach) if isinstance(reach, int) else f(reach)
        world = target_world(scan + [(0x33C, reach_field)])
        vectors.append(run(read, 0x63BE8C, 187, world,
                           rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: TARGET, 0x7A9180: bits(distance)}, ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The sibling deleting destructor, the parameter initializer, the hit slot, the destructor and the idle slots.

def slot_vectors(read):
    """0x0063B370, 0x0063B394, 0x0063B3B4, 0x0063B564, 0x0063B7F8 and 0x0063B828."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(read, 0x63B370, 33, [(OBJ, build(0x40))], ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x63B394, 31, [(0xA8F1B8, dword(0x11111111) * 3)]))
    vectors.append(run(read, 0x63B564, 77, [(OBJ, build(0x40, [(0, 0x99999999)]))], ecx=OBJ))
    for edit in (1, 0, 2, 0xFFFFFFFF):
        vectors.append(run(read, 0x63B7F8, 48, [(OBJ, build(0x80))], rets={0x4FBF00: edit}, ecx=OBJ))

    # The hit slot.
    def hit(fields, rets=None, spawn_index=3, table=None, **kw):
        regions = [(OBJ, build(0x380, [(0, VTABLE), (0x1C, h(0x4000)), (0x80, RECORD), (0x38, f(1.5)), (0x3C, f(2.5)), (0x40, f(3.5)),
                                       (0x34C, f(0.25)), (0x350, f(0.125)), (0x370, 1)] + list(fields))),
                   (RECORD, build(0x40, [(4, h(spawn_index)), (0x24, h(5))])), (0xAB02BC, dword(TABLE)),
                   (TABLE, table if table is not None else build(0x40, [(0x0C, 0x00020001), (0x10, 0x00040003), (0x14, 0xABCD1234)]))]
        return run(read, 0x63B3B4, 308, regions, rets=rets, st0=True, ecx=OBJ, stack=[0x1111, 0x2222], vtable=True, **kw)

    vectors.append(hit([(0x1C, h(0x3FFF))]))
    vectors.append(hit([(0x1C, h(0))]))
    vectors.append(hit([(0x1C, h(0xFFFF))]))
    vectors.append(hit([(0x80, 0)]))
    for count in (2, 3, 0x7FFFFFFF):
        vectors.append(hit([(0x370, count)]))
    for count in (1, 0, 0xFFFFFFFF, 0x80000000):
        vectors.append(hit([(0x370, count)]))
    for index in (0, 1, 3, 0xB9F, 0xBA0, 0xFFFF, 0x8000, 0xFFFE):
        table = build(0x2E84, [(0x0C, 0x00020001), (0x10, 0x00040003), (0x2E7C, 0x00060005)])
        vectors.append(hit([], spawn_index=index, table=table))
    vectors.append(hit([(0x34C, f(1.0e10)), (0x350, f(-1.0e10)), (0x3C, f(3.0))]))
    vectors.append(hit([(0x34C, ("b", NAN))]))
    vectors.append(hit([], record_write=0x00660055))
    vectors.append(hit([], record_write=0x00040000))
    vectors.append(hit([], record_stores=[(OBJ + 0x80, 0)]))
    vectors.append(hit([], record_stores=[(OBJ + 0x80, RECORD + 0x20)]))
    vectors.append(hit([], record_stores=[(OBJ + 0x80, RECORD)]))

    # The cooldown slot.
    def cooldown(phase, fields=(), rets=None):
        regions = [(OBJ, build(0x380, [(0x330, h(phase))] + list(fields)))]
        return run(read, 0x63B828, 264, regions, rets=rets, ecx=OBJ)

    for phase in (-1, -0x8000, 0, 1, 2, 5, 0x7FFF):
        vectors.append(cooldown(phase, [(0x35C, 5), (0x358, 9)]))
    vectors.append(cooldown(1, [(0x35C, 0), (0x358, 9)]))
    vectors.append(cooldown(2, [(0x35C, 0), (0x358, 9)]))
    vectors.append(cooldown(2, [(0x35C, 0xFFFFFFFF), (0x358, 9)]))
    vectors.append(cooldown(2, [(0x35C, 0x80000000), (0x358, 9)]))
    vectors.append(cooldown(2, [(0x35C, 1), (0x358, 9)]))
    for reopen in (5.0, 1.0, 0.5, 0.0, -2.0, 1.0e30):
        vectors.append(cooldown(3, [(0x350, f(reopen)), (0x34C, f(6.0)), (0x32E, h(3))]))
    vectors.append(cooldown(3, [(0x350, ("b", NAN))]))
    for cycle in (5.0, 1.0, 0.5, 0.0, -2.0):
        vectors.append(cooldown(4, [(0x34C, f(cycle)), (0x32E, h(3)), (0x344, h(5))]))
    vectors.append(cooldown(4, [(0x34C, ("b", NAN)), (0x32E, h(3)), (0x344, h(5))]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The factory and the constructor.

def construct_world(fields=(), parent=0x5A5A1234, size=0x380, info_dwords=(0x11112222, 0x33334444), vtable_slot=None):
    """The object, the globals the constructor reads and the info records."""
    return [
        (OBJ, build(size, [(0x38, f(1.5)), (0x3C, f(2.5)), (0x40, f(3.5)), (0x68, f(20.0)), (0x6C, f(7.0)), (0x84, 100), (0x88, 12),
                           (0x8C, 2), (0x64, 5)] + list(fields))),
        (0xACA350, dword(parent)), (0x9C6848, dword(0x77665544)), (0xA8F1D0, dword(INFO)),
        (INFO, build(0x440, [(0x42C, INFO2)])),
        (INFO2, build(0x10, [(8, info_dwords[0]), (0xC, info_dwords[1])])),
    ]


def construct_vectors(read):
    """0x0063B4E8 (factory) and 0x0063B5B4 (constructor)."""
    vectors = []
    for allocation in (0, OBJ):
        world = construct_world()
        vectors.append(run(read, 0x63B4E8, 0x7C, world, rets={0x5CABA4: allocation}, stack=[0x6B6B6B6B], vtable=True, allocation=allocation))
    cases = [
        [],
        [(0x68, f(0.0))], [(0x68, f(-100.0))], [(0x68, f(2.5e9))], [(0x68, ("b", NAN))],
        [(0x84, 0)], [(0x84, 0xFFFFFFE2)], [(0x84, 0xFFFFFFE3)], [(0x84, 0xFFFFFFE1)], [(0x84, 0x7FFFFFF0)], [(0x84, 0x80000000)],
        [(0x88, 0)], [(0x88, 0xFF)], [(0x88, 0x100)], [(0x88, 0xFFFFFFFF)], [(0x88, 0x80000000)], [(0x88, 0x7FFFFFFF)],
        [(0x8C, 0)], [(0x8C, 1)], [(0x8C, 3)], [(0x8C, 4)], [(0x8C, 5)], [(0x8C, 0xFFFFFFFF)], [(0x8C, 0x7FFFFFFF)],
        [(0x6C, f(0.0))], [(0x6C, f(0.9))], [(0x6C, f(1.0))], [(0x6C, f(255.5))], [(0x6C, f(256.0))], [(0x6C, f(256.5))],
        [(0x6C, f(-3.5))], [(0x6C, f(3.0e9))], [(0x6C, ("b", NAN))], [(0x6C, ("b", INF))],
        [(0x64, 0)], [(0x64, 1)], [(0x64, 0xFFFFFFFF)], [(0x64, 0x80000000)], [(0x64, 0x7FFFFFFF)],
        [(0x6C, f(100.0)), (0x84, 5), (0x88, 255), (0x8C, 4), (0x64, 9), (0x68, f(41.0))],
    ]
    for fields in cases:
        world = construct_world(fields)
        vectors.append(run(read, 0x63B5B4, 577, world, ecx=OBJ, stack=[0x5A5A1234, 0x6B6B6B6B], vtable=True))
    world = construct_world(info_dwords=(0xFFFFFFFF, 0))
    vectors.append(run(read, 0x63B5B4, 577, world, ecx=OBJ, stack=[0, 0xFFFFFFFF], vtable=True))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The snap slot.

UNIT = struct.pack("<3I", bits(0.6), 0, bits(0.8))


def snap_vectors(read):
    """0x0063B930, the snap slot: every phase and every branch of the scan."""
    vectors = []

    def snap(phase, fields=(), rets=None, target_fields=(), player=None, linked=0.0, **kw):
        world = target_world([(0, VTABLE), (0x330, h(phase)), (0x34C, f(2.0)), (0x350, f(3.0)), (0x364, 0), (0x368, 7), (0x60, 0x1234),
                              (0x33C, f(50.0))] + list(fields), target_fields, linked, player,
                             extra_regions=[(0xAAB4E4, build(0x18, [(0, 0x11111111), (4, 0x22222222), (8, 0x33333333), (0xC, 0x44444444),
                                                                   (0x10, 0x55555555), (0x14, 0x66666666)])),
                                            (0xACA344, dword(0x5A5A0001))])
        return run(read, 0x63B930, 1369, world, rets=rets, ecx=OBJ, vtable=True, **kw)

    for phase in (-1, -0x8000, 5, 0x7FFF):
        vectors.append(snap(phase))
    for cycle in (0.0, 5.5, 6.0, 6.5, 7.0, 7.5, 100.0, -1.0):
        vectors.append(snap(0, [(0x34C, f(cycle))]))
    vectors.append(snap(0, [(0x34C, ("b", NAN))]))
    for reopen in (0.0, 5.0, 8.9, 9.0, 9.14, 9.15, 9.2, 100.0, -100.0):
        vectors.append(snap(1, [(0x350, f(reopen))]))
    vectors.append(snap(1, [(0x350, ("b", NAN))]))
    for reopen in (5.0, 1.0, 0.5, 0.0, -2.0):
        vectors.append(snap(3, [(0x350, f(reopen))]))
    vectors.append(snap(3, [(0x350, ("b", NAN))]))
    for cycle in (5.0, 1.0, 0.5, 0.0, -2.0):
        vectors.append(snap(4, [(0x34C, f(cycle)), (0x32E, h(3)), (0x344, h(5))]))
    vectors.append(snap(4, [(0x34C, ("b", NAN)), (0x32E, h(3)), (0x344, h(5))]))

    # The scan.
    phases, vectors = vectors, []
    vectors.append(snap(2, rets={0x7714CC: 0xFFFF, 0x770738: [0, 0]}))
    vectors.append(snap(2, rets={0x7714CC: 0xFFFF, 0x770738: [TARGET]}))
    vectors.append(snap(2, rets={0x7714CC: 0x1FFFF, 0x770738: [TARGET]}))
    vectors.append(snap(2, rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: [0, 0]}))
    vectors.append(snap(2, rets={0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: [0, TARGET]}))
    ok = {0x7714CC: 3, 0x68D5A8: PLAYER, 0x770738: [TARGET, TARGET], 0x7A9180: bits(1000.0), 0x7B5264: bits(5.0)}

    def with_(changes):
        merged = dict(ok)
        merged.update(changes)
        return merged

    # Team and group checks.
    vectors.append(snap(2, rets=ok, player={0x3F0: 0x9999}))
    for own_2e, their_2e, own_28, their_28, expect in ((7, 7, 1, 2, "ok"), (7, 8, 5, 5, "ok"), (7, 8, 1, 7, "ok"), (7, 8, 1, 2, "no"),
                                                       (0x7FFF, 0xFFFF7FFF, 1, 2, "ok"), (1, 2, 3, 4, "no"), (0x8000, 0x8000, 0, 1, "ok"),
                                                       (0xFFFF, 0xFFFF, 9, 8, "ok"), (-1, 0xFFFF, 9, 8, "ok"), (3, 4, 0xFFFF, 0xFFFF, "ok"),
                                                       (3, 4, 0x8003, 0x0003, "no"), (3, 4, 0x0003, 0x8003, "no")):
        vectors.append(snap(2, [(0x2E, h(own_2e)), (0x28, h(own_28))], rets=ok, target_fields=[(0x2E, h(their_2e)), (0x28, h(their_28))]))

    # The reach check.
    for distance, reach_extra, own_reach in ((1000.0, 5.0, 50.0), (3025.0, 5.0, 50.0), (3024.0, 5.0, 50.0), (2000.0, 5.0, 50.0), (0.0, 0.0, 0.0),
                                              (100.0, -5.0, 50.0), (1.0e30, 5.0, 1.0e20), (-1.0, 5.0, 50.0)):
        vectors.append(snap(2, [(0x33C, f(own_reach))], rets=with_({0x7A9180: bits(distance), 0x7B5264: bits(reach_extra)})))
    vectors.append(snap(2, [(0x33C, f(50.0))], rets=with_({0x7B5264: NAN})))
    vectors.append(snap(2, [(0x33C, ("b", NAN))], rets=ok))
    vectors.append(snap(2, [(0x33C, ("b", INF))], rets=with_({0x7B5264: bits(1.0)})))
    vectors.append(snap(2, [(0x33C, f(50.0))], rets=with_({0x770738: [TARGET, 0]})))
    vectors.append(snap(2, [(0x33C, f(1000.0))], rets=with_({0x7A9180: bits(10.0), 0x770738: [TARGET, 0]})))

    # The strike: every kind, with and without a direction.
    for kind in (0, 1, 2, 3, 4, 5, 0xFFFFFFFF, 0x7FFFFFFF):
        for normalized, length in ((UNIT, 1.0), (struct.pack("<3I", bits(-0.6), 0, bits(-0.8)), 1.0), (struct.pack("<3I", 0, 0, bits(-1.0)), 2.0)):
            transformed = struct.pack("<3I", bits(0.8), 0, bits(0.6))
            vectors.append(snap(2, [(0x364, kind), (0x368, 7)], rets=with_({0x782868: bits(length), 0x6937C8: 0, 0x63DA1C: bits(2.5),
                                                                               SLOT60: bits(1.5), 0x5CABA4: 0x40900000}),
                                normalized=normalized, transformed=transformed))
    for length in (0.0, 1.0e-5, 1.1e-5, 9.0e-6, 1.0e-30, -1.0, NAN, INF):
        length_bits = length if isinstance(length, int) else bits(length)
        if isinstance(length, float) and (math.isnan(length) or math.isinf(length)):
            length_bits = bits(length)
        transformed = struct.pack("<3I", bits(0.8), 0, bits(0.6))
        for kind in (0, 2):
            vectors.append(snap(2, [(0x364, kind), (0x368, 9)], rets=with_({0x782868: length_bits, 0x7B5264: bits(5.0)}),
                                normalized=UNIT, transformed=transformed))
    vectors.append(snap(2, [(0x364, 2)], rets=with_({0x782868: bits(1.0)}), normalized=struct.pack("<3I", 0, 0, 0), transformed=struct.pack("<3I", 0, 0, 0)))
    vectors.append(snap(2, [(0x364, 2)], rets=with_({0x782868: bits(1.0)}), normalized=struct.pack("<3I", bits(1.0), 0, 0)))
    vectors.append(snap(2, [(0x364, 2)], rets=with_({0x782868: bits(1.0)}), normalized=struct.pack("<3I", bits(-1.0), 0, 0)))
    vectors.append(snap(2, [(0x364, 2)], rets=with_({0x782868: bits(1.0)}), normalized=struct.pack("<3I", bits(0.3), 0, bits(-0.9))))
    vectors.append(snap(2, [(0x364, 2)], rets=with_({0x782868: bits(1.0)}), normalized=struct.pack("<3I", NAN, 0, bits(1.0))))
    vectors.append(snap(2, [(0x364, 1), (0x368, 0xFFFFFFFF)], rets=with_({0x782868: bits(1.0), 0x5CABA4: 0}), normalized=UNIT))
    vectors.append(snap(2, [(0x364, 1), (0x368, 0x7FFFFFFF), (0x33C, f(33.0))], rets=with_({0x782868: bits(1.0), 0x5CABA4: 0x40900000, 0x63DA1C: bits(-4.0)}),
                        normalized=UNIT))
    vectors.append(snap(2, [(0x364, 1), (0x350, f(2.0)), (0x34C, f(1.0e10))], rets=with_({0x782868: bits(1.0), 0x5CABA4: 0x40900000}), normalized=UNIT))
    vectors.append(snap(2, [(0x364, 0)], rets=with_({0x782868: bits(1.0), 0x770738: [TARGET, 0]}), normalized=UNIT))
    return phases, vectors
