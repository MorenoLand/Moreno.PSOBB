"""Batch 248, tag do: 0x0068CEE8..0x0068DD44, the player network synchronisation handlers.

The player sync record packer (0x0068CEE8) and its range check (0x0068D3E0), the subcommand receivers 0x21, 0x1F, 0x20, 0xAE, 0x2C and 0x27, the effect queuers (0x0068D878, 0x0068D9C4, 0x0068DB00)
with the flag test 0x0068DAE8, and the 0x28 sender pair (0x0068DCC8, 0x0068DCF8). The slot lookup 0x0068D5AC and the functions inside the range run for real; every callee outside the range is a
logging stub. The x87 control word is the 53-bit one the original runs with. The nullsub 0x0061CDB0 logs the register ecx and the first stack word, whatever the caller left there.
"""

import random
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import STUB_PAGE, STUBS, Stub as PlainStub, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
IMAGE = {}

PLAYER_TABLE = 0xA94254
LOCAL_SLOT = 0xA9C4F4
HEIGHT_CONSTANT = 0x93C728
POSITION = 0xAAB4C0
PLAYERS = [0x40300000 + 0x2000 * k for k in range(4)]
PLAYER_SLICES = [(0x00, 0x68), (0xB8, 0xC4), (0x2B4, 0x2B8), (0x328, 0x340), (0x3EC, 0x3F4), (0x808, 0x81C), (0xDF4, 0xDF8)]
PACKET = 0x40800000
EFFECT_OBJECT = 0x40400000
EFFECT_VTABLE = 0x40410000
ENTRY_TOKEN = 0x40420000
SLOT_88 = 0x00700880
SLOT_74 = 0x00700740
SLOT_54 = 0x00700540
SLOT_50 = 0x00700500
INSTANCE = 0x40200000
SOURCE = 0x40210000
DEST = 0x40220000
EQUIPMENT = [0x40500000 + 0x100 * k for k in range(13)]
EQUIPMENT_VTABLE = 0x40600000
NAN = 0x7FC00000

WIDE = 0x41400000
WIDE_ENTRIES = 0x200


class Stub(PlainStub):
    """A logging stub whose return list lives in a wide table (the plain one holds sixteen entries); the last return repeats after the list ends."""

    def wide_base(self, page):
        """The address of this stub's wide table (the call counter follows it)."""
        return WIDE + 0x1000 * ((page - STUBS) // STUB_PAGE)

    def code(self, page):
        """The stub body with its table and counter moved to the wide area."""
        plain = bytearray(super().code(page))
        base = self.wide_base(page)
        old_table, old_counter = struct.pack("<I", page + 0x380), struct.pack("<I", page + 0x3C0)
        body = bytes(plain[:0x380]).replace(old_counter, struct.pack("<I", base + WIDE_ENTRIES * 4)).replace(old_table, struct.pack("<I", base))
        return body + bytes(plain[0x380:])

    def wide_memory(self, page):
        """The wide table and the zero counter, as unrecorded memory."""
        values = (self.ret + [self.ret[-1]] * WIDE_ENTRIES)[:WIDE_ENTRIES]
        return (self.wide_base(page), b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in values) + bytes(0x10))


def run(entry, size, regions, stubs=(), ecx=0, stack=(), registers=None, **extra):
    """One scenario under the x87 control word the original runs with; every stub's non-zero return list is kept for the replay."""
    patches = []
    for index, stub in enumerate(stubs):
        while len(stub.ret) > 1 and stub.ret[-1] == stub.ret[-2]:
            stub.ret.pop()
        patches.append(stub.wide_memory(STUBS + STUB_PAGE * index))
        if any(stub.ret):
            extra["call_%08X" % stub.ident] = list(stub.ret)
    values = dict(FPU)
    values.update(registers or {})
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=list(stack), registers=values, patches=patches, **extra)


def noise(seed, size):
    """Deterministic pseudo-random bytes."""
    generator = random.Random(seed)
    return bytes(generator.getrandbits(8) for _ in range(size))


def blob(size, cells=None, seed=0):
    """A region body of size bytes of noise with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(noise(seed, size))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            kind, number = value
            if kind == "h":
                struct.pack_into("<H", data, offset, number & 0xFFFF)
            else:
                data[offset] = number & 0xFF
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def image(address, size):
    """A region holding the image bytes at the real address."""
    return (address, IMAGE["read"](address, size))


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0068CEE8_player_sync_record.json", pack_vectors())
    write("0068D3F8_player_net_handlers.json", handler_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The sync record packer and the range check.

def pack_stubs(equipment, virtual_slots=True):
    """The callees of the packer; equipment lists the 26 results of 0x0069792C."""
    return [
        Stub(0x6A5340, regs=("ecx",), args=1, pop=4, ret=[0x5A5A1234]),
        Stub(0x69792C, regs=("ecx",), args=1, pop=4, ret=list(equipment)),
        Stub(SLOT_54, regs=("ecx",), args=1, pop=4),
        Stub(SLOT_50, regs=("ecx",), args=1, pop=4),
        Stub(0x6AD238, args=3),
        Stub(0x770B58, regs=("ecx",), args=1, pop=4),
        Stub(0x61CDB0, regs=("ecx",), args=1),
    ]


def equipment_regions():
    """The thirteen equipment objects and their shared vtable."""
    regions = [(EQUIPMENT_VTABLE, blob(0x80, {0x50: SLOT_50, 0x54: SLOT_54}))]
    for address in EQUIPMENT:
        regions.append((address, blob(0x10, {0: EQUIPMENT_VTABLE}, address)))
    return regions


def pack_vectors():
    """0x0068CEE8 over several players, equipment layouts and range-check values, and 0x0068D3E0 on its own."""
    vectors = []
    layouts = [
        [EQUIPMENT[k] for k in range(13)] + [EQUIPMENT[k] for k in range(13)],
        [0] * 26,
        [EQUIPMENT[k] if k % 2 == 0 else 0 for k in range(13)] + [0 if k % 2 == 0 else EQUIPMENT[k] for k in range(13)],
        [0, 0, EQUIPMENT[2]] + [0] * 10 + [EQUIPMENT[12]] + [0] * 12,
    ]
    cases = [
        (1, 3, 0x7FFF1234, 0x8001, 0x0002, 0xAABBCCDD, layouts[0]),
        (2, 0xFFFFFFFF, 0xFFFFFFFF, 0x7FFF, 0xFFFF, 0x01020304, layouts[1]),
        (3, 8, 0x02000000, 0x0000, 0x1234, 0x80000000, layouts[2]),
        (4, 0, 0xFDFFFFFF, 0x8000, 0x0001, 0xFF00FF00, layouts[3]),
        (5, 7, 0x00000000, 0x0001, 0x8000, 0x000000FF, layouts[0]),
        (6, 0x80000000, 0x03FFFFFF, 0xFFFF, 0x7FFF, 0x12345678, layouts[2]),
        (7, 0x7FFFFFFF, 0x5A5A5A5A, 0x1000, 0x0100, 0x00FF0000, layouts[1]),
        (8, 1, 0xA5A5A5A5, 0x00FF, 0xFF00, 0xFF000000, layouts[3]),
    ]
    for seed, range_value, flags, word_334, word_336, packed, equipment in cases:
        cells = {0x3C8: range_value, 0x30: flags, 0x334: ("h", word_334), 0x336: ("h", word_336), 0x454: packed, 0x2B4: SOURCE}
        regions = [
            (INSTANCE, blob(0xF00, cells, seed)),
            (SOURCE, blob(0x40, {}, seed + 100)),
            (DEST, bytes([0xEE]) * 0x4C0),
        ] + equipment_regions()
        vectors.append(run(0x68CEE8, 1272, regions, pack_stubs(equipment), ecx=INSTANCE, stack=[DEST]))
    for value in (0xFFFFFFFF, 0, 3, 7, 8, 9, 0x7FFFFFFF, 0x80000000):
        vectors.append(run(0x68D3E0, 22, [(INSTANCE, blob(0x400, {0x3C8: value}, 9))], ecx=INSTANCE))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The handlers.

def table_region(slots):
    """The player table with the given slot -> player pointers and the local slot global."""
    return (PLAYER_TABLE, b"".join(struct.pack("<I", slots.get(k, 0)) for k in range(12)))


def player_slices(base, cells, seed):
    """The parts of a player object the handlers touch, as regions with the given cells over noise."""
    inside = {offset for offset in cells if any(lo <= offset < hi for lo, hi in PLAYER_SLICES)}
    if inside != set(cells):
        raise ValueError("cells outside the player slices: %s" % sorted(set(cells) - inside))
    return [(base + lo, blob(hi - lo, {o - lo: v for o, v in cells.items() if lo <= o < hi}, seed + lo)) for lo, hi in PLAYER_SLICES]


def player_region(index, cells=None, seed=None):
    """One player object with the given cells over noise."""
    return player_slices(PLAYERS[index], cells or {}, 500 + 17 * index if seed is None else seed)


def players(cells=None, states=(0, 0, 0, 0)):
    """The four players, with cells (index -> cells) and the state word at +0x32C."""
    out = []
    for index in range(4):
        own = {0x32C: ("h", states[index]), 0x1C: ("h", index), 0x2B4: SOURCE}
        own.update((cells or {}).get(index, {}))
        out.extend(player_region(index, own))
    return out


def standard_table():
    """Slots 0, 1, 2 and 11 hold players, the others are empty."""
    return table_region({0: PLAYERS[0], 1: PLAYERS[1], 2: PLAYERS[2], 11: PLAYERS[3]})


def slot_global(value):
    """The local slot global."""
    return (LOCAL_SLOT, struct.pack("<I", value & 0xFFFFFFFF))


def packet_region(*dwords):
    """The packet bytes the handlers copy."""
    return (PACKET, b"".join(struct.pack("<I", d & 0xFFFFFFFF) for d in dwords) + bytes(0x20))


def head(slot, a=0x1111, b=0x2222):
    """The first packet dword: two filler bytes and the slot word."""
    return (slot << 16) | (b & 0xFF00) | (a & 0xFF)


def handler_stubs(rets=None, length=20, fill=None):
    """Every callee of the handlers; rets maps a callee to its successive return values."""
    rets = rets or {}

    def r(ident, **kwargs):
        return Stub(ident, ret=rets.get(ident, [0]), **kwargs)

    return [
        r(0x6A98C0, regs=("ecx",), deref=[("ecx", 8)]),
        r(0x6A9850, regs=("ecx",), deref=[("ecx", 8)]),
        r(0x6A9888, regs=("ecx",), deref=[("ecx", 24)]),
        r(0x6A98E8, regs=("ecx",), deref=[("ecx", 16)]),
        r(0x6A99FC, regs=("ecx",), deref=[("ecx", 20)]),
        r(0x6A9E70, regs=("ecx",), deref=[("ecx", 8)]),
        r(0x80C2DC, args=1),
        r(0x8004FC, regs=("ecx",), deref=[("ecx", 24)]),
        r(0x8003E0, regs=("ecx",), deref=[("ecx", length)]),
        r(0x68BE84),
        r(0x800464, regs=("ecx",), args=1, pop=4, deref=[("ecx", 16)]),
        r(0x698A08, regs=("ecx",), args=2, pop=8),
        r(0x77D578),
        r(0x6877B0, regs=("ecx",)),
        r(0x578EB0, args=3),
        r(0x6A47EC),
        r(0x415CEC),
        r(0x6DC358, args=1),
        r(0x82C204, args=1),
        r(0x814298, args=4),
        r(0x6A6A60, regs=("ecx",), args=1, pop=4),
        r(0x6A60DC, regs=("ecx",)),
        r(0x6A43B8, regs=("ecx",), args=4, pop=0x10, deref=[(2, 20)]),
        Stub(0x5C425C, regs=("ecx",), args=1, pop=4, fills=[(0, fill or bytes(20))]),
        r(0x5D2484, regs=("ecx",), args=1, pop=4, deref=[("ecx", 20)]),
        r(0x5D2998, regs=("ecx",), args=1, pop=4, relative=True),
        r(0x687C48),
        r(0x6A57D8, regs=("ecx",), args=2, pop=8),
        r(0x6A3F9C, regs=("ecx",), args=4, pop=0x10, deref=[(0, 12), (2, 252)]),
        r(0x6A6540, regs=("ecx",), args=3, pop=0xC),
        r(0x68DD44, regs=("ecx",)),
        r(SLOT_88, regs=("ecx",)),
        r(SLOT_74, regs=("ecx",)),
    ]


def effect_regions():
    """The effect object, its vtable and the entry token."""
    return [
        (EFFECT_OBJECT, blob(0x20, {0: EFFECT_VTABLE}, 31)),
        (EFFECT_VTABLE, blob(0x100, {0x74: SLOT_74, 0x88: SLOT_88}, 32)),
    ]


def handler_run(entry, size, regions, rets=None, ecx=0, stack=(), length=20, fill=None, **extra):
    """One handler vector."""
    extra = dict(extra)
    if fill is not None:
        extra["fill5C425C"] = fill.hex()
    return run(entry, size, regions, handler_stubs(rets, length, fill), ecx=ecx, stack=list(stack), **extra)


def handler_vectors():
    """The receivers, the senders and the effect queuers."""
    vectors = []
    constant = image(HEIGHT_CONSTANT, 4)

    # 0x0068D3F8: subcommand 0x21.
    def v21(valid, slot, value, state, current, flags=0x10):
        cells = {0x3F0: current, 0x33C: flags, 0x3EC: 0x77}
        regions = [standard_table(), (PACKET, struct.pack("<II", head(slot), value) + bytes(0x20))] + players({0: cells, 1: cells, 2: cells}, (state, 0, 2, 0))
        return handler_run(0x68D3F8, 144, regions, {0x6A98C0: [valid], 0x80C2DC: [0x4321, 0xFFFFFFFF]}, stack=[PACKET])

    vectors.append(v21(0, 0, 5, 2, 5))
    vectors.append(v21(1, 0xFFFF, 5, 2, 5))
    vectors.append(v21(1, 12, 5, 2, 5))
    vectors.append(v21(1, 3, 5, 2, 5))
    vectors.append(v21(1, 0, 5, 2, 5))
    vectors.append(v21(1, 0, 5, 2, 6))
    vectors.append(v21(1, 1, 9, 0, 6))
    vectors.append(v21(1, 2, 0xFFFFFFFF, 2, 0))
    vectors.append(v21(1, 11, 9, 0, 0))
    vectors.append(v21(1, 0x8000, 9, 2, 0))

    # 0x0068D488: subcommand 0x1F.
    def v1f(valid, slot, value, local, local_state, lock, rets_extra=None):
        cells = {0x3F0: 0x66, 0x33C: 0x12345678, 0xB8: ("h", 0x5555), 0xC0: 0xABCDEF01, 0x38: 0x41000000, 0x3C: 0x42000000, 0x40: 0x43000000, 0x60: 0x44000000}
        regions = [standard_table(), slot_global(local), (PACKET, struct.pack("<II", head(slot), value) + bytes(0x20))] + players({0: cells, 1: cells, 2: cells}, (local_state, 0, 2, 0))
        rets = {0x6A9850: [valid], 0x80C2DC: [0x4321], 0x68BE84: [lock]}
        rets.update(rets_extra or {})
        return handler_run(0x68D488, 288, regions, rets, stack=[PACKET])

    vectors.append(v1f(0, 0, 5, 0, 0, 1))
    vectors.append(v1f(1, 0, 5, 1, 0, 1))
    vectors.append(v1f(1, 0xFFFF, 5, 1, 0, 1))
    vectors.append(v1f(1, 5, 5, 2, 0, 1))
    vectors.append(v1f(1, 1, 7, 0, 0, 0))
    vectors.append(v1f(1, 1, 7, 0xFFFFFFFF, 0, 1))
    vectors.append(v1f(1, 1, 7, 12, 0, 1))
    vectors.append(v1f(1, 1, 7, 3, 0, 1))
    vectors.append(v1f(1, 2, 7, 0, 0, 5))
    vectors.append(v1f(1, 0, 7, 1, 2, 1))
    vectors.append(v1f(1, 0, 7, 11, 0, 1))

    # 0x0068D5C8: subcommand 0x20.
    def v20(valid, slot, flags=0x0F):
        packet = struct.pack("<6I", head(slot), 0x1234, 0xAAAA0001, 0xBBBB0002, 0xCCCC0003, 0xDDDD0004)
        cells = {0x33C: flags, 0x38: 1, 0x3C: 2, 0x40: 3, 0x60: 4}
        regions = [standard_table(), (PACKET, packet + bytes(0x20))] + players({0: cells, 1: cells})
        return handler_run(0x68D5C8, 199, regions, {0x6A9888: [valid], 0x80C2DC: [0xCAFE]}, stack=[PACKET])

    for valid, slot in ((0, 0), (1, 0xFFFF), (1, 3), (1, 12), (1, 0), (1, 1), (1, 11)):
        vectors.append(v20(valid, slot))
    vectors.append(v20(1, 1, 0xFFFFFFFF))

    # 0x0068D690: subcommand 0xAE.
    def vae(valid, slot, lock, flags328, record_flags, flags33c=0x1):
        packet = struct.pack("<4I", head(slot), 0x1234, record_flags, 0x55)
        cells = {0x328: flags328, 0x33C: flags33c}
        regions = [standard_table(), (PACKET, packet + bytes(0x20))] + players({0: cells, 1: cells})
        return handler_run(0x68D690, 161, regions, {0x6A98E8: [valid], 0x68BE84: [lock]}, stack=[PACKET])

    vectors.append(vae(0, 0, 1, 0, 0xFFFFFFFF))
    vectors.append(vae(1, 0xFFFF, 1, 0, 0xFFFFFFFF))
    vectors.append(vae(1, 3, 1, 0, 0xFFFFFFFF))
    vectors.append(vae(1, 0, 0, 0, 0xFFFFFFFF))
    vectors.append(vae(1, 0, 1, 0x1000000, 0xFFFFFFFF))
    vectors.append(vae(1, 0, 1, 0xFEFFFFFF, 0x0BFFFFFF))
    vectors.append(vae(1, 0, 1, 0, 0x04000000))
    vectors.append(vae(1, 1, 1, 0, 0xFFFFFFFF, 0x80000001))
    vectors.append(vae(1, 1, 1, 0, 0x14000000, 0))

    # 0x0068D734: subcommand 0x2C.
    def v2c(valid, slot, flags33c, synced, record=(0x8001, 0x7FFF, 0x11, 0x22, 0x33)):
        packet = struct.pack("<I", head(slot)) + struct.pack("<HH", record[1], record[0]) + struct.pack("<3I", *record[2:])
        cells = {0x33C: flags33c}
        regions = [standard_table(), (PACKET, packet + bytes(0x20))] + players({0: cells, 1: cells})
        return handler_run(0x68D734, 252, regions, {0x6A99FC: [valid], 0x6877B0: [synced]}, stack=[PACKET])

    vectors.append(v2c(0, 0, 0, 1))
    vectors.append(v2c(1, 0xFFFF, 0, 1))
    vectors.append(v2c(1, 3, 0, 1))
    vectors.append(v2c(1, 0, 0, 1))
    vectors.append(v2c(1, 0, 4, 1))
    vectors.append(v2c(1, 1, 0, 0))
    vectors.append(v2c(1, 1, 0xFFFFFFFB, 1))
    vectors.append(v2c(1, 1, 0xFFFFFFFB, 1, (0x0001, 0xFFFF, 0, 0, 0)))

    # 0x0068D878: effect queue by id, both the guard and the main flow.
    fill = noise(41, 20)

    def v878(entry, effect, state, mode, result, net=0, build=(0,), mode6dc=(0,), echo=(1,), fill_bytes=fill, id_=0x33, instance_flags=0x10):
        cells = {0x33C: instance_flags, 0xDF4: 0x40E00000, 0x38: 0x41000000, 0x40: 0x42000000}
        regions = [*player_slices(PLAYERS[0], {**cells, 0x32C: ("h", state), 0x1C: ("h", 0x77)}, 800)] + effect_regions()
        rets = {0x6A47EC: [net], 0x415CEC: list(build), 0x6DC358: list(mode6dc), 0x82C204: list(echo), 0x6A6A60: [entry], 0x6A60DC: [effect],
                SLOT_88: [result]}
        return handler_run(0x68D878, 330, regions, rets, ecx=PLAYERS[0], stack=[id_, mode], fill=fill_bytes)

    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 0, 0x105, 0x200))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 2, 0x105, 0x105))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 0, 0x7F, 0x7E, fill_bytes=noise(42, 20)))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 3, 0xFFFFFFFF, 0, id_=0xFFFFFFFF))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 0, 5, 0x80000000))
    vectors.append(v878(0, EFFECT_OBJECT, 0, 5, 9))
    vectors.append(v878(ENTRY_TOKEN, 0, 0, 5, 9))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 0, 5, 9, net=1, build=(7, 7), mode6dc=(0,), echo=(1,)))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 0, 5, 9, net=1, build=(7,), mode6dc=(1,)))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 0, 5, 9, net=1, build=(7, 7), mode6dc=(0,), echo=(0,)))
    vectors.append(v878(ENTRY_TOKEN, EFFECT_OBJECT, 0, 5, 9, net=1, build=(0x80, 0x80), mode6dc=(0,), echo=(2,)))

    # 0x0068D9C4 and 0x0068DAE8: the active effect queuer.
    def v9c4(state, local, flag, effect_pointer, counts, height=1.5, table=0x40E00000, sources=None):
        source_cells = {0x20: effect_pointer}
        cells = {0xDF4: table, 0x3C: fb(height) if isinstance(height, float) else height, 0x38: 0x41AA0000, 0x40: 0x42BB0000, 0x33C: flag}
        regions = [*player_slices(PLAYERS[0], {**cells, 0x32C: ("h", state), 0x2B4: SOURCE}, 900), (SOURCE, blob(0x40, source_cells, 901)), constant,
                   (POSITION, bytes([0x99]) * 0x10)]
        return handler_run(0x68D9C4, 290, regions, {0x687C48: [local], 0x6A57D8: list(counts)}, ecx=PLAYERS[0])

    for state in (0, 3, 6, 2):
        vectors.append(v9c4(state, 1, 0, 0x6000, [2]))
    vectors.append(v9c4(0, 1, 0, 0x6000, [0]))
    vectors.append(v9c4(0, 1, 0, 0, [3]))
    vectors.append(v9c4(0, 1, 0, 0, [0]))
    vectors.append(v9c4(0, 1, 0x1000000, 0x6000, [5]))
    vectors.append(v9c4(0, 1, 0x1000000, 0, [5]))
    vectors.append(v9c4(0, 1, 2, 0x6000, [8], height=-3.25))
    vectors.append(v9c4(0, 1, 2, 0, [0xFFFFFFFF]))
    vectors.append(v9c4(0, 0, 0, 0x6000, [4]))
    vectors.append(v9c4(0, 0, 0x1000000, 0x6000, [4]))
    vectors.append(v9c4(0, 0, 0, 0x6000, [0]))
    vectors.append(v9c4(0, 0, 0, 0x6000, [0x80000000]))
    vectors.append(v9c4(0, 0, 0, 0x6000, [7], height=NAN))
    vectors.append(v9c4(0, 0, 0, 0x6000, [1], height=1.0e38))
    vectors.append(v9c4(0, 1, 0, 0x6000, [1], table=0))
    for flag in (0, 0x1000000, 0xFEFFFFFF, 0xFFFFFFFF):
        vectors.append(run(0x68DAE8, 22, [*player_slices(PLAYERS[0], {0x33C: flag}, 5)], ecx=PLAYERS[0]))

    # 0x0068DB00: count effect.
    def vb00(count, state, table=0x40E00000):
        cells = {0xDF4: table, 0x33C: 0x4, 0x38: 0x41000000, 0x40: 0x42000000, 0x32C: ("h", state), 0x1C: ("h", 0x66)}
        return handler_run(0x68DB00, 186, [*player_slices(PLAYERS[0], cells, 950)], ecx=PLAYERS[0], stack=[count])

    for count, state in ((0, 0), (0xFFFFFFFF, 0), (0x80000000, 2), (1, 0), (7, 2), (0x7FFFFFFF, 0), (3, 1)):
        vectors.append(vb00(count, state))

    # 0x0068DC5C: subcommand 0x27.
    def v27(valid, slot, entry, effect):
        packet = struct.pack("<II", head(slot), 0x1357)
        regions = [standard_table(), (PACKET, packet + bytes(0x20))] + players({0: {0xDF4: 0x40E00000}}) + effect_regions()
        return handler_run(0x68DC5C, 106, regions, {0x6A9E70: [valid], 0x6A6A60: [entry], 0x6A60DC: [effect]}, stack=[PACKET])

    vectors.append(v27(0, 0, ENTRY_TOKEN, EFFECT_OBJECT))
    vectors.append(v27(1, 0xFFFF, ENTRY_TOKEN, EFFECT_OBJECT))
    vectors.append(v27(1, 3, ENTRY_TOKEN, EFFECT_OBJECT))
    vectors.append(v27(1, 0, 0, EFFECT_OBJECT))
    vectors.append(v27(1, 0, ENTRY_TOKEN, 0))
    vectors.append(v27(1, 0, ENTRY_TOKEN, EFFECT_OBJECT))

    # 0x0068DCC8 and 0x0068DCF8: the 0x28 sender pair.
    def vcc8(state, first, second):
        cells = {0xDF4: 0x40E00000, 0x32C: ("h", state), 0x1C: ("h", 0x3344)}
        return handler_run(0x68DCC8, 47, [*player_slices(PLAYERS[0], cells, 970)], ecx=PLAYERS[0], stack=[first, second], length=12)

    def vcf8(state, first, second):
        cells = {0x32C: ("h", state), 0x1C: ("h", 0x3344)}
        return handler_run(0x68DCF8, 73, [*player_slices(PLAYERS[0], cells, 971)], ecx=PLAYERS[0], stack=[first, second], length=12)

    for state in (0, 2, 3):
        vectors.append(vcc8(state, 0x12345678, 0x9ABCDEF0))
        vectors.append(vcf8(state, 0xFFFFFFFF, 0))
    return vectors
