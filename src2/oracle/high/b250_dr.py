"""Batch 250, tag dr: 0x0068F7F0..0x00690673, the player gear, frame, status tick and received-command members (PlayerGearNative).

Callees outside the range are logging stubs; the functions inside the range run for real. The item record clearer 0x005D6A3C runs for
real (the port's host clears its span the same way), so the records the callees get are logged whole. The player table lookup 0x0068D5AC
takes its slot in eax; its stub copies eax to edx first and logs edx. Virtual slots go through test vtables whose entries are stubbed.
The x87 control word is the 53-bit one the original runs with. Every float vector stays on quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
NNAN = 0xFFC00000
INF = 0x7F800000
NINF = 0xFF800000

PLAYER = 0x40200000
PLAYER_B = 0x40210000
PLAYER_C = 0x40220000
ITEM_A = 0x40300000
ITEM_B = 0x40301000
ITEM_C = 0x40302000
RECORD = 0x40100000
MESSAGE = 0x40110000
ENTRIES = 0x40120000
VT_PLAYER = 0x40400000
VT_ITEM = 0x40410000
INVENTORY = 0x40500000
LIST = 0x40510000
NODES = 0x40520000
OBJECTS = 0x40530000

FN_48 = 0x40F00100
FN_7C = 0x40F00200
FN_D0 = 0x40F00300
FN_E4 = 0x40F00400

LOW, HIGH = 0x0068F7F0, 0x00690674
NODE_CLASS = 0x00A0B0C0

IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word, ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(struct.pack("<I", fb(v)) for v in values))


class EaxStub(Stub):
    """A stub for a callee that takes its argument in eax: eax is copied to edx first and edx is logged."""

    def code(self, page):
        raw = super().code(page)
        return b"\x89\xc2" + raw[:0x380 - 2] + raw[0x380:]


def stub_specs(packet, record):
    """The stub shapes of every callee outside the range."""
    ecx = {"regs": ("ecx",)}
    specs = {
        0x005C3A80: dict(args=1, deref=[(0, 20)], relative=True),
        0x00687904: dict(regs=("ecx",), args=1, pop=4),
        0x0069792C: dict(regs=("ecx",), args=1, pop=4),
        0x006A5340: dict(regs=("ecx",), args=1, pop=4, deref=[(0, 0x348)], relative=True),
        0x006A4F94: dict(regs=("ecx",), args=1, pop=4),
        0x0068600C: ecx,
        0x005E3AAC: dict(args=1),
        0x00687D30: dict(regs=("ecx",), args=1, pop=4),
        0x00807D60: {},
        0x006A4E50: dict(regs=("ecx",), args=1, pop=4, deref=[(0, 20)]),
        0x006A60DC: ecx,
        0x006A6A08: dict(regs=("ecx",), args=2, pop=8),
        0x006A60F4: ecx,
        0x008076D4: dict(args=1),
        0x006A4B74: dict(regs=("ecx",), args=2, pop=8, deref=[(0, 20)]),
        0x008173B4: ecx,
        0x008003E0: dict(regs=("ecx",), deref=[("ecx", packet)]),
        0x006A350C: dict(regs=("ecx",), args=2, pop=8),
        0x006877B0: ecx,
        0x00814298: dict(args=4),
        0x00770B58: dict(regs=("ecx",), args=1, pop=4),
        0x0068A3FC: ecx,
        0x00689B44: ecx,
        0x00687C48: {},
        0x00777BC8: ecx, 0x00777D10: ecx, 0x00777F00: ecx, 0x00777FD4: ecx,
        0x007780A8: ecx, 0x0077818C: ecx, 0x007782B4: ecx, 0x00778580: ecx,
        0x006A9E70: dict(regs=("ecx",), deref=[("ecx", record)]),
        0x0068749C: dict(regs=("ecx",), args=2, pop=8),
        0x0068CB54: dict(regs=("ecx",), args=2, pop=8),
        0x006AC6F8: dict(args=1),
        0x006982B0: ecx,
        0x006982D8: ecx,
        FN_48: ecx, FN_7C: ecx, FN_D0: ecx, FN_E4: ecx,
    }
    return specs


def run(entry, size, regions, rets=None, ecx=PLAYER, stack=(), packet=4, record=4, fill=None):
    """One scenario; rets maps a callee to its return list, fill is the bytes 0x006A5340 copies into the buffer."""
    rets = rets or {}
    stubs, extra = [], {}
    for ident, spec in stub_specs(packet, record).items():
        if LOW <= ident < HIGH:
            continue
        spec = dict(spec)
        if ident in rets:
            spec["ret"] = rets[ident]
            extra["ret%08X" % ident] = ((list(rets[ident]) + [rets[ident][-1]] * 16)[:16])
        if ident == 0x006A5340 and fill:
            spec["fills"] = [(0, fill)]
            extra["fill006A5340"] = fill.hex()
        stubs.append(Stub(ident, **spec))
    stubs.append(EaxStub(0x0068D5AC, regs=("edx",), ret=rets.get(0x0068D5AC, [0])))
    if 0x0068D5AC in rets:
        extra["ret0068D5AC"] = (list(rets[0x0068D5AC]) + [rets[0x0068D5AC][-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def player(cells=None, address=PLAYER, size=0x900):
    """A player object region with the test player vtable (the inventory pointer only when the region reaches it)."""
    base = {0: VT_PLAYER, 0x1C: ("h", 0x0003), 0x30: 0xFFFFFFFF, 0x33C: 0x00020011, 0x32C: ("h", 1), 0x2BC: ("h", 0x0123), 0x2BE: ("h", 0x4567),
            0x336: ("h", 0x1111), 0x3EC: 0x13572468, 0x390: ("h", 0x0009), 0xB0: 0x00000011, 0xD0: 0x12345678, 0x714: 0x00000005,
            0x770: 0x11111111, 0x8FC: 0x22222222}
    base[0xDF4] = INVENTORY
    base = {offset: value for offset, value in base.items() if offset + 4 <= size}
    base.update(cells or {})
    return (address, blob(size, base))


def vtables():
    """The test vtables."""
    return [(VT_PLAYER, blob(0x100, {0xD0: FN_D0, 0xE4: FN_E4})), (VT_ITEM, blob(0x100, {0x48: FN_48, 0x7C: FN_7C}))]


def items():
    """The item objects."""
    return [(address, blob(0x100, {0: VT_ITEM})) for address in (ITEM_A, ITEM_B, ITEM_C)]


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0068F7F0_player_gear_equip.json", equip_vectors())
    write("0068FA48_player_gear_inventory.json", inventory_vectors())
    write("0068FD68_player_gear_frame.json", frame_vectors())
    write("0068FE48_player_gear_status_ticks.json", tick_vectors())
    write("0068FF70_player_gear_packets.json", packet_vectors())
    write("00690018_player_gear_commands.json", command_vectors())


# ----------------------------------------------------------------------------------------------------------------------

def entry_bytes(flags, item_seed, lead=(1, 2, 3, 4)):
    """One 0x1C-byte inventory buffer entry."""
    data = bytearray(lead) + struct.pack("<I", flags)
    data += bytes((item_seed + k) & 0xFF for k in range(20))
    return bytes(data)


def equip_vectors():
    """0x0068F7F0, 0x0068F880, 0x0068FA2C."""
    vectors = []
    base = vtables() + items()

    def record(flags):
        return (RECORD, blob(0x40, {4: flags}))

    # The record path: no item, cannot equip, flag bit clear, slot taken, free slots at several indices.
    vectors.append(run(0x0068F7F0, 144, [player(size=0xE30), record(8)] + base, {0x005C3A80: [0]}, stack=[RECORD]))
    vectors.append(run(0x0068F7F0, 144, [player(size=0xE30), record(8)] + base, {0x005C3A80: [ITEM_A], 0x00687904: [0]}, stack=[RECORD]))
    for flags in (7, 0xFFFFFFF7, 0):
        vectors.append(run(0x0068F7F0, 144, [player(size=0xE30), record(flags)] + base, {0x005C3A80: [ITEM_A], 0x00687904: [1]}, stack=[RECORD]))
    vectors.append(run(0x0068F7F0, 144, [player(size=0xE30), record(8)] + base, {0x005C3A80: [ITEM_A], 0x00687904: [1], 0x0069792C: [ITEM_C], FN_7C: [3]}, stack=[RECORD]))
    for slot in (3, 0, 12, 0xABCDEF83, 0x7F, 0xFF, 0x80, 0x0D, 0x12345600):
        for gear in ((0x00020011, 0xFFFFFFFF) if slot in (3, 0x80) else (0x00000000,)):
            vectors.append(run(0x0068F7F0, 144, [player({0x33C: gear}, size=0x1000), record(0x0000000C)] + base,
                               {0x005C3A80: [ITEM_B], 0x00687904: [2], 0x0069792C: [0], FN_7C: [slot]}, stack=[RECORD]))
    vectors.append(run(0x0068F7F0, 144, [player(size=0xE30), record(8)] + base, {0x005C3A80: [ITEM_B], 0x00687904: [1], 0x0069792C: [0], FN_7C: [5, 9]}, stack=[RECORD]))

    # The collector.
    vectors.append(run(0x0068FA2C, 27, [player(size=0xE30), (ENTRIES, blob(0x348))], {0x006A5340: [7]}, stack=[ENTRIES]))
    vectors.append(run(0x0068FA2C, 27, [player({0xDF4: 0}, size=0xE30), (ENTRIES, blob(0x348))], {0x006A5340: [7]}, stack=[ENTRIES]))

    # The release and re-equip.
    inventory = (INVENTORY, blob(0x200, {8: ("h", 0x8000)}))
    vectors.append(run(0x0068F880, 428, [player({0xDF4: 0}, size=0xE30), inventory] + base, {0x006A5340: [3]}))
    for unlisted in (0, 1):
        vectors.append(run(0x0068F880, 428, [player(size=0xE30), inventory] + base, {0x006A5340: [0], 0x00807D60: [unlisted]}))
    fill = entry_bytes(8, 0x10) + entry_bytes(0, 0x30) + entry_bytes(8, 0x50)
    vectors.append(run(0x0068F880, 428, [player(size=0xE30), inventory] + base,
                       {0x006A5340: [3], 0x005E3AAC: [0x100, 0x101, 0x102], 0x005C3A80: [ITEM_A, ITEM_B, ITEM_C], 0x00687904: [1, 1, 0],
                        0x0069792C: [0], FN_7C: [4, 4], 0x00807D60: [0]}, fill=fill))
    fill = entry_bytes(8, 0x10) + entry_bytes(0xFFFFFFFF, 0x30) + entry_bytes(8, 0x50)
    vectors.append(run(0x0068F880, 428, [player({0x33C: 0}, size=0xE30), (INVENTORY, blob(0x200, {8: ("h", 0x0001)}))] + base,
                       {0x006A5340: [3], 0x005E3AAC: [0xA000, 0xA001, 0xA002], 0x005C3A80: [ITEM_A, ITEM_C, 0], 0x00687904: [1, 3],
                        0x0069792C: [ITEM_B, 0], FN_7C: [2, 0xABCDEF83, 0xABCDEF83], 0x00807D60: [1]}, fill=fill))
    fill = entry_bytes(8, 0x70)
    for count in (1, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x0068F880, 428, [player({0x1C: ("h", 0xFFFE)}, size=0x1000), inventory] + base,
                           {0x006A5340: [count], 0x005E3AAC: [0x7777], 0x005C3A80: [ITEM_A], 0x00687904: [1], 0x0069792C: [0], FN_7C: [0x7F],
                            0x00807D60: [0]}, fill=fill))
    fill = b"".join(entry_bytes(8 if k % 2 == 0 else 0x18, 0x11 * k) for k in range(5))
    vectors.append(run(0x0068F880, 428, [player(size=0xE30), inventory] + base,
                       {0x006A5340: [5], 0x005E3AAC: [1, 2, 3, 4, 5], 0x005C3A80: [ITEM_A, ITEM_B, ITEM_C, ITEM_A, ITEM_B], 0x00687904: [1],
                        0x0069792C: [0, ITEM_A, 0, 0, 0], FN_7C: [1, 1, 2, 3, 3, 4, 4, 5, 5], 0x00807D60: [0]}, fill=fill))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def inventory_vectors():
    """0x0068FA48, 0x0068FB3C, 0x0068FB70, 0x0068FB8C, 0x0068FB9C, 0x0068FBF4, 0x0068FD14."""
    vectors = []
    entry_object = (OBJECTS, blob(0x100, {0xD8: 0x0BADF00D}))
    for entry, item in ((0, 0), (0x40540000, 0), (0x40540000, OBJECTS)):
        for key in ((1, 2, 3), (0xFFFFFF80, 0x1234567F, 0)):
            vectors.append(run(0x0068FA48, 95, [player(size=0xE00), entry_object], {0x006A4E50: [entry], 0x006A60DC: [item]}, stack=list(key)))
    vectors.append(run(0x0068FA48, 95, [player(size=0xE00), (OBJECTS, blob(0x100, {0xD8: 0xFFFFFFFF}))], {0x006A4E50: [1], 0x006A60DC: [OBJECTS]}, stack=[9, 8, 7]))

    for control in (1, 0, 2, 0x0101, 0xFFFF):
        for pair in ((5, 6), (0xFFFFFFFF, 6), (5, 0xFFFFFFFF), (0xFFFFFFFE, 0)):
            vectors.append(run(0x0068FB3C, 52, [player({0x32C: ("h", control)}, size=0xE00)], stack=list(pair)))
    vectors.append(run(0x0068FB3C, 52, [player({0xDF4: 0}, size=0xE00)], stack=[5, 6]))

    for control in (1, 0, 3, 0x10001 & 0xFFFF, 0xFFFF):
        vectors.append(run(0x0068FB70, 28, [player({0x32C: ("h", control)}, size=0xE00)]))
    vectors.append(run(0x0068FB70, 28, [player({0xDF4: 0}, size=0xE00)]))

    for value in (0, 0xDEADBEEF):
        vectors.append(run(0x0068FB8C, 13, [player(size=0xE00)], {0x008076D4: [value]}))

    for inventory in (0, INVENTORY):
        for key in ((1, 2, 3, 4), (0xFFFFFFFF, 0x80, 0x7F, 0xFFFFFFFF)):
            vectors.append(run(0x0068FB9C, 85, [player({0xDF4: inventory}, size=0xE00)], {0x006A4B74: [0x55AA55AA]}, stack=list(key)))

    # The id packet: an empty list, then a list with every skip reason and a few live ids.
    def node_list(classes):
        regions, cells = [], {}
        for k, cls in enumerate(classes):
            address = NODES + 0x40 * k
            following = NODES + 0x40 * (k + 1) if k + 1 < len(classes) else 0
            cells[0x40 * k + 4] = cls
            cells[0x40 * k + 0x10] = following
        regions.append((NODES, blob(0x40 * max(len(classes), 1), cells)))
        return regions

    def objects(ids):
        return [(OBJECTS + 0x100 * k, blob(0x100, {0xD8: value})) for k, value in enumerate(ids)]

    def inventory_regions(head, classes, ids):
        return ([player(size=0xE00), (INVENTORY, blob(0x200, {0x1C4: LIST})), (LIST, blob(0x40, {0x18: head})), words(0x009CBA2C, NODE_CLASS)]
                + node_list(classes) + objects(ids))

    vectors.append(run(0x0068FBF4, 286, inventory_regions(0, [], []), packet=0x7C))
    classes = [0x12345678, NODE_CLASS, NODE_CLASS, NODE_CLASS, NODE_CLASS, NODE_CLASS, NODE_CLASS]
    vectors.append(run(0x0068FBF4, 286, inventory_regions(NODES, classes, [0xFFFFFFFF, 0x1234, 7, 0, 0xFFFFFFFE]),
                       {0x008173B4: [0, 1, 1, 1, 1, 2], 0x006A60DC: [0, OBJECTS, OBJECTS + 0x100, OBJECTS + 0x200, OBJECTS + 0x300, OBJECTS + 0x400]},
                       packet=0x7C))
    many = [NODE_CLASS] * 14
    vectors.append(run(0x0068FBF4, 286, inventory_regions(NODES, many, list(range(0x500, 0x50E))),
                       {0x008173B4: [1], 0x006A60DC: [OBJECTS + 0x100 * k for k in range(14)]}, packet=0x7C))

    for local in (0, 1, 0x100):
        for slot in (0x0009, 0xFFF3):
            vectors.append(run(0x0068FD14, 84, [player({0x390: ("h", slot)}, size=0xE00)], {0x006877B0: [local]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def frame_vectors():
    """0x0068FD68, 0x0068FD74, 0x0068FDA4, 0x0068FDC8, 0x0068FDDC, 0x006903A0, 0x0069046C."""
    vectors = []
    base = vtables()
    for frame in (0x0123, 0x8001, 0xFFFF):
        vectors.append(run(0x0068FDA4, 34, [player({0x2BC: ("h", frame)}, size=0x340)]))
        vectors.append(run(0x0068FD74, 48, [player({0x2BC: ("h", frame)}, size=0x340)] + base))
    for state, gear in ((0xFFFFFFFF, 0xFFFFFFFF), (0, 0), (0x00000E01, 0x00000001)):
        vectors.append(run(0x0068FD68, 10, [player({0x30: state, 0x33C: gear}, size=0x340)] + base, ecx=0, stack=[PLAYER]))
        vectors.append(run(0x0069046C, 48, [player({0x30: state, 0x33C: gear}, size=0x340)] + base + [words(0x00A95624, 1)]))

    # The scaled frame: each condition that keeps the full frame, then the halves.
    for flag, usable, battle, control in ((1, 1, 0, 1), (0, 0, 0, 1), (0, 1, 1, 1), (0, 1, 0, 3), (2, 1, 0, 1), (0, 1, 0, 0x10003 & 0xFFFF), (0xFFFFFFFF, 1, 0, 0)):
        vectors.append(run(0x0068FDDC, 105, [player({0x32C: ("h", control)}, size=0x340), words(0x00A95624, flag)], {0x0068A3FC: [usable], 0x00687C48: [battle]}))
    for frame in (7, 0xFFF9, 0xFFFF, 0x8000, 0x7FFF, 0, 1, 0xFFFE):
        vectors.append(run(0x0068FDDC, 105, [player({0x2BC: ("h", frame)}, size=0x340), words(0x00A95624, 0)], {0x0068A3FC: [1], 0x00687C48: [0]}))
        vectors.append(run(0x0069046C, 48, [player({0x2BC: ("h", frame)}, size=0x340), words(0x00A95624, 0)] + base, {0x0068A3FC: [1], 0x00687C48: [0]}))
    for usable in (0, 1):
        vectors.append(run(0x0068FDC8, 17, [player({0x30: 0xFFFFFFFF}, size=0x340), words(0x00A95624, 0)], {0x0068A3FC: [usable], 0x00687C48: [0]}))

    # The table walk.
    table = words(0x00A94254, PLAYER, 0, PLAYER_B, PLAYER_C, PLAYER)
    vectors.append(run(0x006903A0, 90, [player({0x32C: ("h", 3)}, size=0x340), player({0x32C: ("h", 1)}, PLAYER_B, size=0x340), player({0x32C: ("h", 3), 0x2BC: ("h", 0xFFFE)}, PLAYER_C, size=0x340), table] + base, ecx=0))
    vectors.append(run(0x006903A0, 90, [words(0x00A94254, 0, 0, 0, 0, PLAYER)] + base, ecx=0))
    vectors.append(run(0x006903A0, 90, [player({0x32C: ("h", 0x0103)}, size=0x340), words(0x00A94254, PLAYER, PLAYER, 0, PLAYER)] + base, ecx=0))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

TICKS = ((0x0068FE48, 0x00777BC8, True), (0x0068FE70, 0x00777D10, True), (0x0068FE98, 0x00777F00, True), (0x0068FEC0, 0x00777FD4, True),
         (0x0068FEE8, 0x007780A8, True), (0x0068FF10, 0x0077818C, True), (0x0068FF38, 0x007782B4, False), (0x0068FF54, 0x00778580, False))


def tick_vectors():
    """0x0068FE48..0x0068FF6E: the status tick wrappers."""
    vectors = []
    for entry, tick, lockout in TICKS:
        size = 38 if lockout else 27
        for usable, locked in ((0, 0), (1, 0), (1, 1), (5, 0)):
            vectors.append(run(entry, size, [player({}, size=0x340)], {0x0068A3FC: [usable], 0x00689B44: [locked], tick: [0xC0DE0000 | tick & 0xFFFF]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def packet_vectors():
    """0x0068FF70, 0x006903FC, 0x00690534, 0x006905D4."""
    vectors = []
    for control in (2, 0, 1, 3, 0x0102, 0xFFFF):
        for pair in ((0x11223344, 0x55667788), (0, 0xFFFFFFFF)):
            vectors.append(run(0x0068FF70, 73, [player({0x32C: ("h", control), 0x1C: ("h", 0xBEEF)}, size=0x340)], stack=list(pair), packet=12))
        for entry, size in ((0x006903FC, 47), (0x00690534, 47), (0x006905D4, 47)):
            vectors.append(run(entry, size, [player({0x32C: ("h", control), 0x1C: ("h", 0x8001)}, size=0x340)], packet=4))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def command_vectors():
    """0x00690018..0x00690670: received commands, the motion scale, the command sound, the flag block and the held mode."""
    vectors = []
    base = vtables()
    message = (MESSAGE, blob(0x20, {0: 0x00050C03, 4: 0x11112222, 8: 0x33334444}))
    for valid, found in ((0, PLAYER), (1, 0), (1, PLAYER), (2, PLAYER_B)):
        rets = {0x006A9E70: [valid], 0x0068D5AC: [found]}
        vectors.append(run(0x00690018, 83, [player(), player({}, PLAYER_B), message] + base, rets, ecx=0, stack=[MESSAGE], record=12))
        for entry, size in ((0x006902C0, 64), (0x00690360, 61), (0x0069042C, 61), (0x00690564, 61), (0x00690604, 61)):
            regions = [player({0x32C: ("h", 3)}), player({0x32C: ("h", 1)}, PLAYER_B), message, words(0x00A95624, 0)] + base
            vectors.append(run(entry, size, regions, {**rets, 0x0068A3FC: [1], 0x00687C48: [0]}, ecx=0, stack=[MESSAGE]))
    vectors.append(run(0x00690018, 83, [player(), (MESSAGE, blob(0x20, {0: 0xFFFF0000, 4: 0xFFFFFFFF, 8: 0}))] + base,
                       {0x006A9E70: [1], 0x0068D5AC: [PLAYER]}, ecx=0, stack=[MESSAGE], record=12))

    # The motion scale.
    for usable, state in ((0, 8), (1, 8), (1, 0xFFFFFFF7), (1, 0xFFFFFFFF), (3, 0)):
        for value in ((1.5, 0.0, -2.0, NAN, NNAN, INF, NINF, 0x00000001, 0x80000000, 3.0e38, 0x007FFFFF, 1.0e-40) if usable == 1 and state == 8 else (1.5, NAN, 0x00000001)):
            vectors.append(run(0x00690300, 65, [player({0x30: state}, size=0x100), (0x0093C710, bytes(IMAGE["read"](0x0093C710, 4)))], {0x0068A3FC: [usable]}, stack=[fb(value)]))
    for usable, state in ((0, 8), (1, 8), (1, 0xFFFFFFF7), (2, 0x18)):
        vectors.append(run(0x00690344, 26, [player({0x30: state}, size=0x100)], {0x0068A3FC: [usable]}))

    # The command sound.
    for check, local in ((0, 1), (1, 0), (1, 1), (7, 2)):
        vectors.append(run(0x0069049C, 45, [player()], {0x0068CB54: [check], 0x006AC6F8: [0x0000ABCD], 0x006877B0: [local]}, stack=[0x12, 0x34]))
    for local in (0, 1):
        vectors.append(run(0x006904CC, 38, [player()], {0x006877B0: [local]}, stack=[0xFFFFFFFF]))

    # The flag block and the held mode.
    for flags in (0, 0xFFFFFFFF, 2, 0x5):
        vectors.append(run(0x006904F4, 16, [player({0x714: flags})]))
        vectors.append(run(0x00690504, 16, [player({0x714: flags})]))
    vectors.append(run(0x00690514, 12, [player()]))
    vectors.append(run(0x00690520, 12, [player()]))
    for held in (0, 1, 0xCAFEBABE):
        vectors.append(run(0x0069052C, 7, [player({0x8FC: held})]))
    for control in (3, 1, 0x0103, 0xFFFF):
        vectors.append(run(0x006905A4, 45, [player({0x32C: ("h", control)})]))
        vectors.append(run(0x00690644, 45, [player({0x32C: ("h", control)})]))
    return vectors
