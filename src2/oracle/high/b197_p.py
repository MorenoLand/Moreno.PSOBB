"""Batch 197 tag p: the ancient key switch objects and the ancient door panel, 0x006296A4..0x0062AC24.

The key base (vtable 0x00B29620), the o_key_ancient01 key (0x00B29740), the o_key_ancient02 key (0x00B29860) and the
fs_obj_o_doorpanelg panel (0x00B29980). Callees inside the range run for real; everything else is a logging stub.
Virtual calls go through the real vtables where their targets are in the range or a stub, and through a fake vtable
whose slots are logging stubs where the targets are outside the range.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000

OBJ = 0x40200000
VTF = 0x40220000
SLOT = 0x40F00000
PLAYER = 0x40240000
MSG = 0x40250000
ENT = 0x40260000
ARCHIVE = 0x40400000
MODEL_REC = 0x40410000
MOTION_REC = 0x40420000
MOTION = 0x40430000
BLOCK = 0x40440000
BLOCK2 = 0x40450000
PARTS = 0x40500000
NEWARCH = 0x40600000
NEWBLOCK = 0x40610000

SLOT_MAP = {0x14: 1, 0x30: 0, 0x38: 0, 0x3C: 0, 0x40: 0, 0x44: 0, 0x48: 0, 0x4C: 0, 0x50: 0, 0x54: 0, 0x5C: 0}

VT_BASE, VT_KEY1, VT_KEY2, VT_PANEL = 0xB29620, 0xB29740, 0xB29860, 0xB29980

GAME_AREA = 0x00AAFCA0
LOCAL_PLAYER = 0x00A9C4F4
ENTITY_COUNT = 0x00AAE168
ENTITY_TABLE = 0x00AAD720
BUTTON_MASK = 0x00A0F674
AREA_SOUND = 0x009F9860
SOUND_TABLE = 0x00932180
DESCRIPTOR = 0x009C5DC0


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def img(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with dword or float cells at the given offsets."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, float):
            struct.pack_into("<f", data, offset, value)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def fake_vtable():
    """A vtable whose slots all point at logging stubs at SLOT + 0x10 * slot offset."""
    return img(0x68, {offset: SLOT + 0x10 * offset for offset in range(0, 0x68, 4)})


def slot_stub(offset, ret=0, args=0, st0=False):
    """The logging stub of one fake vtable slot."""
    return Stub(SLOT + 0x10 * offset, regs=("ecx",), args=args, pop=4 * args, ret=ret, st0=st0)


def real_vtables(read):
    """The four real vtables."""
    return [(vt, read(vt, 0x68)) for vt in (VT_BASE, VT_KEY1, VT_KEY2, VT_PANEL)]


def sound_rows(read):
    """The sound table rows for the areas the vectors use."""
    return (SOUND_TABLE, read(SOUND_TABLE, 0xB0))


def dtor_stubs(extra=()):
    """The stubs the base destructor needs."""
    return [Stub(0x6131F4, regs=("ecx",)), Stub(0x5C2F74, args=1)] + list(extra)


def run(read, entry, size, regions, stubs, ecx=0, stack=(), **extra):
    """One vector with the x87 precision control the client runs under; the stubs' return values are recorded for the host."""
    rets = {f"{stub.ident:08x}": [v & 0xFFFFFFFF for v in stub.ret] for stub in stubs if any(stub.ret)}
    if rets:
        extra["rets"] = rets
    stores = {f"{stub.ident:08x}": [[a, v & 0xFFFFFFFF] for a, v in stub.stores] for stub in stubs if stub.stores}
    if stores:
        extra["stores"] = stores
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# 0x006296A4..0x00629CC8 (the base class).

def base_vectors(read):
    """Every function of the key base."""
    vectors = []
    real = real_vtables(read)
    plain = img(0x200, {0: 0x1234})

    # 0x006296A4 / 0x006296C8: the deleting destructor and the destructor.
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x006296A4, 33, [(OBJ, plain)], dtor_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x006296C8, 77, [(OBJ, plain)], dtor_stubs(), ecx=OBJ))

    # 0x00629718: the spawn data application (real vtable: slot 5 is a stub).
    for raw in (0, 1, 0xFF, 0x100, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFFFF01):
        obj = img(0x200, {0: VT_BASE, 0x84: raw, 0xC8: 0x77, 0xD0: 5, 0x38: 1.5, 0x3C: -2.5, 0x40: 7.0, 0x20: 9, 0x74: 1, 0x78: 2, 0x7C: 3})
        vectors.append(run(read, 0x00629718, 51, [(OBJ, obj)] + real,
                           [Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)], ecx=OBJ, stack=[0x40700000 + raw % 0x100]))

    # 0x0062974C: the key id read.
    for raw in (0, 1, 0x7F, 0xFF, 0x100, 0x1000, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFFFF01):
        obj = img(0x200, {0x84: raw, 0xC8: 0x55, 0xD0: 1})
        vectors.append(run(read, 0x0062974C, 55, [(OBJ, obj)], [], ecx=OBJ))

    # 0x00629784: the turned flag refresh.
    for state, key, flag in ((2, 5, 1), (0, 5, 0), (0, 5, 1), (0, 5, 2), (1, 0xFFFF1234, 0), (1, 7, 1), (3, 7, 0x101), (5, 9, 0xFF00),
                             (0, 0xFFFFFFFF, 0xFFFFFF01), (4, 0x100, 0)):
        obj = img(0x200, {0xC8: key, 0xD0: state, 0xD4: 5})
        vectors.append(run(read, 0x00629784, 62, [(OBJ, obj)], [Stub(0x00816EEC, args=1, ret=flag)], ecx=OBJ))

    # 0x006297C4: the interaction check (the local player radius check runs for real).
    player_cells = {0x38: 0.0, 0x3C: 0.0, 0x40: 0.0, 0x3F0: 2}
    for state, turned, player, slot, dist, controller, pressed in (
            (2, 0, PLAYER, 2, 100.0, 0, 1), (0, 1, PLAYER, 2, 100.0, 0, 1), (0, 0, 0, 2, 100.0, 0, 1),
            (0, 0, PLAYER, 3, 100.0, 0, 1), (0, 0, PLAYER, 2, 400.0, 0, 1), (0, 0, PLAYER, 2, 100.0, 1, 1),
            (0, 0, PLAYER, 2, 100.0, 3, 0), (1, 1, PLAYER, 2, 399.0, 2, 5), (1, 0, PLAYER, 2, 401.0, 2, 1),
            (7, 0, PLAYER, 2, 0.0, 0x7FFFFFFF, 0xFFFFFFFF), (0, 0, PLAYER, 2, float("nan"), 0, 1), (1, 0, PLAYER, 2, 100.0, 0xFFFFFFFF, 0x100)):
        obj = img(0x200, {0xD0: state, 0xD4: turned, 0xCC: 20.0, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
        d = NAN if dist != dist else fbits(dist)
        regions = [(OBJ, obj), (PLAYER, img(0x400, player_cells)), (LOCAL_PLAYER, dword(5)), (GAME_AREA, dword(slot)), (BUTTON_MASK, dword(0x4321))]
        stubs = [Stub(0x0068D5A8, args=1, ret=player), Stub(0x0078EA2C, args=2, st0=True, ret=d, deref=[(0, 12), (1, 12)]),
                 Stub(0x00694C6C, ret=controller), Stub(0x007C1160, regs=("ecx",), args=1, pop=4, ret=pressed)]
        vectors.append(run(read, 0x006297C4, 80, regions, stubs, ecx=OBJ))

    # 0x00629814 / 0x0062981C: the slot 20 and 21 forwarders (fake vtable).
    for entry, offset in ((0x00629814, 0x50), (0x0062981C, 0x54)):
        for result in (0, 0x1234, 0xFFFFFFFF):
            vectors.append(run(read, entry, 6, [(OBJ, img(0x200, {0: VTF})), (VTF, fake_vtable())], [slot_stub(offset, ret=result)], ecx=OBJ))

    # 0x00629824: the target probe.
    for state, turned, draw in ((0, 0, 1), (0, 0, 0), (0, 0, 2), (0, 1, 1), (0, 7, 1), (1, 0, 1), (1, 1, 1), (1, 0, 0), (1, 0, 5),
                                (2, 0, 1), (3, 0, 1), (0xFFFFFFFF, 0, 1)):
        obj = img(0x200, {0xD0: state, 0xD4: turned, 0xE4: draw})
        vectors.append(run(read, 0x00629824, 71, [(OBJ, obj)], [Stub(0x006946A8, args=2)], ecx=OBJ))

    # 0x0062986C: the key message.
    for word, key, slot in ((0x1234, 7, 1), (0xFFFF, 0xFFFFFFFF, 0x1234), (0, 0x12345, 3), (0xABCD, 0x80, 0xFF)):
        obj = img(0x200, {0x1C: 0xAAAA0000 | word, 0xC8: key})
        vectors.append(run(read, 0x0062986C, 70, [(OBJ, obj), (GAME_AREA, dword(0x55AA0000 | slot))],
                           [Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 12)])], ecx=OBJ))

    # 0x006298B4 / 0x00629918: the sounds.
    rows = sound_rows(read)
    for area in (0, 1, 2, 3, 0xB, 0xC, 5):
        for state in (0, 1, 2, 3):
            for lobby in ((0, 1) if area == 0xC else (1,)):
                obj = img(0x200, {0xD0: state, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
                regions = [(OBJ, obj), (AREA_SOUND, dword(lobby)), rows]
                vectors.append(run(read, 0x006298B4, 98, regions, [Stub(0x00807E78, ret=area), Stub(0x00814298, args=4, deref=[(1, 12)])], ecx=OBJ))
    for area in (0, 1, 2, 3, 0xB, 0xC, 0xC, 5):
        lobby = 0 if area == 0xC else 1
        obj = img(0x200, {0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
        vectors.append(run(read, 0x00629918, 53, [(OBJ, obj), (AREA_SOUND, dword(lobby)), rows],
                           [Stub(0x00807E78, ret=area), Stub(0x00814298, args=4, deref=[(1, 12)])], ecx=OBJ))
        if area == 0xC:
            vectors.append(run(read, 0x00629918, 53, [(OBJ, obj), (AREA_SOUND, dword(7)), rows],
                               [Stub(0x00807E78, ret=area), Stub(0x00814298, args=4, deref=[(1, 12)])], ecx=OBJ))

    # 0x00629950: the draw range check.
    for result in (0, 1, 2, 0xFFFFFFFF):
        obj = img(0x200, {0xE4: 0x55})
        vectors.append(run(read, 0x00629950, 58, [(OBJ, obj)],
                           [Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=result)], ecx=OBJ, stack=[0x43C80000, 0x42200000]))

    # 0x0062998C: the constructor.
    for descriptor in (0x00A8EDEC, 0):
        for parent in (0, 0x40800000, 0xFFFFFFFF):
            vectors.append(run(read, 0x0062998C, 112, [(OBJ, img(0x200)), (DESCRIPTOR, dword(descriptor))],
                               [Stub(0x006132E4, regs=("ecx",), args=1, pop=4)], ecx=OBJ, stack=[parent]))

    # 0x006299FC: the update (fake vtable).
    update_stubs = [slot_stub(0x30), slot_stub(0x38), slot_stub(0x3C), slot_stub(0x4C)]
    for turned, active, counter in ((0, 0, 5), (0, 1, 5), (0, 1, 1), (0, 1, 0), (0, 1, 0xFFFFFFFF), (0, 1, 0x80000000), (0, 1, 0x7FFFFFFF),
                                    (1, 1, 3), (1, 0, 3), (2, 1, 0), (7, 0, 0), (0xFFFFFFFF, 1, 2)):
        obj = img(0x200, {0: VTF, 0xD4: turned, 0xE0: active, 0xDC: counter})
        vectors.append(run(read, 0x006299FC, 101, [(OBJ, obj), (VTF, fake_vtable())], update_stubs, ecx=OBJ))

    # 0x00629A64: the key id normalization (fake vtable; slot 23 is the 0x0061CDB0 no-op in the real tables).
    for raw in (0, 1, 0xFF, 0x100, 0x101, 0xFFFFFFFF, 0xFFFFFF01, 0xFFFFFF00, 0xFFFFFEFF, 0x7FFFFFFF, 0x80000000, 0x12345, 0xFFFEDCBB, 0x80000001):
        obj = img(0x200, {0: VTF, 0x84: raw, 0xC8: 0x44, 0xD0: 1})
        vectors.append(run(read, 0x00629A64, 111, [(OBJ, obj), (VTF, fake_vtable())], [Stub(0x0061CDB0, args=3), slot_stub(0x5C)], ecx=OBJ))

    # 0x00629AD4: the key message handler (fake vtable).
    for flags, sender, slot, turned, word in ((0, 1, 1, 0, 0x1234), (1, 1, 1, 0, 0x1234), (2, 1, 1, 0, 0xFFFF), (3, 1, 1, 1, 0x4321), (2, 2, 1, 1, 0),
                                              (3, 0xFF, 0xFFFFFFFF, 0, 5), (0x80, 1, 1, 0, 6), (0x83, 1, 1, 2, 7), (0xFF, 0xFF, 0xFFFFFFFF, 1, 8),
                                              (0x82, 0x80, 0xFFFFFF80, 0, 9), (0x82, 0x80, 0x80, 0, 9), (1, 3, 3, 5, 10)):
        message = img(0x20, {8: 0xABCD0000 | word})
        message = message[:0xA] + bytes([sender & 0xFF, flags & 0xFF]) + message[0xC:]
        obj = img(0x200, {0: VTF, 0xD4: turned})
        vectors.append(run(read, 0x00629AD4, 141, [(OBJ, obj), (VTF, fake_vtable()), (MSG, message), (GAME_AREA, dword(slot))],
                           [Stub(0x00816DD8, args=1), Stub(0x00816E60, args=1), Stub(0x00814298, args=4, deref=[(1, 12)]),
                            slot_stub(0x40), slot_stub(0x44)], ecx=OBJ, stack=[MSG]))

    # 0x00629B64: the player turn request.
    for state, turned, player, slot_arg, cooldown in ((2, 0, PLAYER, 2, 0x1C), (0, 1, PLAYER, 2, 0x1C), (0, 0, 0, 2, 0x1C),
                                                      (0, 0, PLAYER, 2, 0x1C), (1, 1, PLAYER, 0x10003, 9), (1, 0, PLAYER, 0xFFFF, 0),
                                                      (3, 3, PLAYER, 1, 0xFFFFFFFF), (0, 0, PLAYER, 0, 0x7F)):
        obj = img(0x200, {0xD0: state, 0xD4: turned, 0xD8: cooldown, 0xDC: 0x66, 0xE0: 0x77, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
        stubs = [Stub(0x0068D5A8, args=1, ret=player), Stub(0x007A90A8, args=2, ret=0xFFFF8123, deref=[(0, 12), (1, 12)]),
                 Stub(0x00694430, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(read, 0x00629B64, 103, [(OBJ, obj), (PLAYER, img(0x400, player_cells))], stubs, ecx=OBJ, stack=[slot_arg]))

    write("006296A4_ancient_key_base.json", vectors)


# 0x00629C44..0x00629D14: the tuning floats and the radius checks.

def radius_vectors(read):
    """0x00629C44, 0x00629C64 and 0x00629CC8."""
    vectors = []
    player_cells = {0x38: 0.0, 0x3C: 0.0, 0x40: 0.0, 0x3F0: 2}
    # 0x00629C44: the tuning floats.
    vectors.append(run(read, 0x00629C44, 31, [(0xA8EDE0, fill(12, 0x5A))], []))
    vectors.append(run(read, 0x00629C44, 31, [(0xA8EDE0, bytes(12))], []))

    # 0x00629C64: the any-entity radius check.
    entities = [(ENT + 0x400 * k) for k in range(6)]

    def entity_regions(count, table, slots, positions):
        regions = [(ENTITY_COUNT, dword(count)), (ENTITY_TABLE, b"".join(dword(v) for v in table) + bytes(0x40 - 4 * len(table))),
                   (GAME_AREA, dword(2))]
        for k, address in enumerate(entities):
            if address not in table:
                continue
            regions.append((address, img(0x400, {0x3F0: slots[k % len(slots)], 0x38: positions[k % len(positions)], 0x3C: 0.0, 0x40: 0.0})))
        return regions

    cases = (
        (0, [], [2], [0.0], [], 50.0),
        (0xFFFFFFFF, [], [2], [0.0], [], 50.0),
        (0x80000000, [entities[0]], [2], [0.0], [], 50.0),
        (1, [entities[0]], [2], [0.0], [fbits(10.0)], 20.0),
        (1, [entities[0]], [2], [0.0], [fbits(400.0)], 20.0),
        (1, [entities[0]], [2], [0.0], [fbits(401.0)], 20.0),
        (1, [entities[0]], [3], [0.0], [fbits(1.0)], 20.0),
        (1, [0], [2], [0.0], [fbits(1.0)], 20.0),
        (3, [0, entities[1], entities[2]], [2], [0.0], [fbits(1.0)], 20.0),
        (4, [entities[0], 0, entities[1], entities[2]], [2], [0.0], [fbits(900.0), fbits(900.0), fbits(1.0)], 20.0),
        (3, [entities[0], entities[1], entities[2]], [3, 2, 2], [0.0], [fbits(900.0), NAN], 20.0),
        (2, [entities[0], entities[1]], [2], [0.0], [fbits(900.0), fbits(900.0)], 20.0),
        (6, [entities[k] for k in range(6)], [2], [0.0], [fbits(900.0)], 20.0),
        (2, [entities[0], entities[1]], [2], [0.0], [fbits(900.0), fbits(1.0)], 0.0),
        (2, [entities[0], entities[1]], [2], [0.0], [fbits(0.0), fbits(1.0)], -30.0),
    )
    for count, table, slots, positions, distances, radius in cases:
        obj = img(0x200, {0xCC: radius, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
        regions = [(OBJ, obj)] + entity_regions(count, table, slots, [fbits(p) for p in positions])
        stub = Stub(0x0078EA2C, args=2, st0=True, ret=distances or 0, deref=[(0, 12), (1, 12)])
        vectors.append(run(read, 0x00629C64, 98, regions, [stub], ecx=OBJ))
    # A distance call that shrinks or grows the entity count while the walk runs.
    for new_count in (1, 3, 0, 0xFFFFFFFF):
        obj = img(0x200, {0xCC: 20.0, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
        regions = [(OBJ, obj)] + entity_regions(3, [entities[0], entities[1], entities[2]], [2], [0])
        stub = Stub(0x0078EA2C, args=2, st0=True, ret=fbits(900.0), deref=[(0, 12), (1, 12)], stores=[(ENTITY_COUNT, new_count)])
        vectors.append(run(read, 0x00629C64, 98, regions, [stub], ecx=OBJ))

    # 0x00629CC8: the local player radius check.
    for player, slot, dist, radius in ((0, 2, 1.0, 20.0), (PLAYER, 3, 1.0, 20.0), (PLAYER, 2, 1.0, 20.0), (PLAYER, 2, 399.0, 20.0),
                                       (PLAYER, 2, 400.0, 20.0), (PLAYER, 2, 401.0, 20.0), (PLAYER, 2, float("nan"), 20.0),
                                       (PLAYER, 2, 0.0, 0.0), (PLAYER, 2, 1.0, -20.0), (PLAYER, 2, 1e20, 1e30), (PLAYER, 2, 0.0, 0.0)):
        d = NAN if dist != dist else fbits(dist)
        obj = img(0x200, {0xCC: radius, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
        regions = [(OBJ, obj), (PLAYER, img(0x400, player_cells)), (LOCAL_PLAYER, dword(5)), (GAME_AREA, dword(slot))]
        stubs = [Stub(0x0068D5A8, args=1, ret=player), Stub(0x0078EA2C, args=2, st0=True, ret=d, deref=[(0, 12), (1, 12)])]
        vectors.append(run(read, 0x00629CC8, 75, regions, stubs, ecx=OBJ))
    write("00629C44_ancient_key_radius.json", vectors)


# Shared draw and load pieces.

def draw_stubs():
    """The stubs of the draw helpers."""
    return [Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00830C04, regs=("ecx", "edx")), Stub(0x0082E9E4, regs=("ecx", "edx")),
            Stub(0x0083C0A0, regs=("ecx", "edx"), deref=[("edx", 12)]), Stub(0x00829CC8, regs=("ecx",)),
            Stub(0x008321D8, args=1), Stub(0x0083BD00, args=1, regs=("ecx", "edx"), pop=4), Stub(0x0082DBAC), Stub(0x0082DAB0),
            Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=1)]


def model_regions():
    """A model chain: part 0 links part 1 at +0x2C, which links parts 2 at +0x2C and 3 at +0x30, and 2 links 3 at +0x30."""
    parts = [PARTS + 0x100 * k for k in range(4)]
    cells = [{4: 0x40900000 + k, 8: 1.0, 0xC: 2.0, 0x10: 3.0, 0x14: 0x1111 + k, 0x18: 0x2222 + k, 0x1C: 0x3333 + k} for k in range(4)]
    cells[0][0x2C] = parts[1]
    cells[1][0x2C] = parts[2]
    cells[1][0x30] = parts[3]
    cells[2][0x30] = parts[3]
    cells[3][0x2C] = parts[2]
    return parts, [(parts[k], img(0x80, cells[k])) for k in range(4)]


def resource_world(read, lists_global, archive_global, lists, archive, extra=()):
    """The globals and blocks a release starts from."""
    regions = [(lists_global, dword(lists)), (archive_global, dword(archive)),
               (BLOCK, img(0x10, {0: 0xAAAA0000, 4: 0xAAAA0001, 8: 0xAAAA0002, 0xC: 0xAAAA0003})),
               (BLOCK2, img(0x10, {0: 0xBBBB0000, 4: 0xBBBB0001, 8: 0xBBBB0002, 0xC: 0xBBBB0003}))]
    return regions + list(extra)


def zero_page():
    """A zero page with a model record pointer at +0x42C (an archive loaded at address 0)."""
    return (0, img(0x1000, {0x42C: MODEL_REC}, 0))


def archive_regions(textures=0x40A00000, motion_frames=30):
    """An archive with its model and motion records."""
    return [(ARCHIVE, img(0x440, {0x42C: MODEL_REC, 0x430: MOTION_REC})), (MODEL_REC, img(0x20, {8: PARTS, 0xC: textures})),
            (MOTION_REC, img(0x10, {4: MOTION})), (MOTION, img(0x10, {4: motion_frames}))]


# 0x00629D14..0x0062A194: the o_key_ancient01 key.

def key1_vectors(read):
    """The o_key_ancient01 key."""
    vectors = []
    real = real_vtables(read)
    unregister, release, free = Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x005C2F74, args=1)
    motion_dtor = Stub(0x006131F4, regs=("ecx",))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x00629D14, 33, [(OBJ, img(0x200))], [free, unregister, release, motion_dtor], ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x00629D38, 102, [(OBJ, img(0x200))], [unregister, release, motion_dtor], ecx=OBJ))

    # 0x00629DA0: the step (fake vtable slot 0x48).
    vectors.append(run(read, 0x00629DA0, 19, [(OBJ, img(0x200, {0: VTF})), (VTF, fake_vtable())], [Stub(0x0061347C, regs=("ecx",)), slot_stub(0x48)], ecx=OBJ))
    vectors.append(run(read, 0x00629DA0, 19, [(OBJ, img(0x200, {0: VTF, 0xB0: 1.0})), (VTF, fake_vtable())],
                       [Stub(0x0061347C, regs=("ecx",)), slot_stub(0x48)], ecx=OBJ))

    # 0x00629DB4: the draw (real vtable: slot 9 runs for real).
    parts, model = model_regions()
    for accepted, turned in ((0, 1), (0, 0), (1, 1), (1, 0), (2, 1), (2, 5), (0xFFFFFFFF, 1), (1, 0xFFFFFFFF)):
        obj = img(0x200, {0: VT_KEY1, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1234, 0x24: 0x40A10000, 0x34: parts[0], 0xBC: 0x40A20000, 0xB0: 1.5,
                          0xD4: turned, 0xC0: 400.0, 0xC4: 40.0, 0xE4: 0x66})
        stubs = draw_stubs()
        stubs[-1] = Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=accepted)
        vectors.append(run(read, 0x00629DB4, 173, [(OBJ, obj)] + model + real, stubs, ecx=OBJ))

    # 0x00629E64: the release.
    block_globals, archive_global = 0xA8EDF0, 0xA8EDF4
    free_list, free_memory = Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1)
    delete_archive = Stub(0x004066A8, regs=("ecx",), args=1, pop=4)
    for lists, archive in ((0, 0), (BLOCK, 0), (0, ARCHIVE), (BLOCK, ARCHIVE)):
        vectors.append(run(read, 0x00629E64, 106, resource_world(read, block_globals, archive_global, lists, archive),
                           [free_list, free_memory, delete_archive]))
    # A free that replaces the list block while it runs (the original reads the global again after each call).
    for stores in ([(block_globals, BLOCK2)], [(block_globals, BLOCK)]):
        vectors.append(run(read, 0x00629E64, 106, resource_world(read, block_globals, archive_global, BLOCK, ARCHIVE),
                           [Stub(0x00800B5C, args=1, stores=stores), free_memory, delete_archive]))

    # 0x00629F4C: the constructor (real vtable: slot 5 is a stub).
    construct_stubs = [Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
                       Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",))]
    lists_region = (0xA8EDF0, dword(BLOCK))
    descriptor = (0x9C5DE4, dword(0x00A8EDF8))
    constants = (0x932260, read(0x932260, 0x20))
    for raw, variant, frames, scale in ((1, 0, 30, 1.0), (1, 1, 30, 1.0), (2, 2, 1, 1.0), (3, 3, 0, 0.0), (4, 4, 0x7FFFFFFF, -0.0),
                                        (5, 5, 0x80000000, -1.0), (0x1000, 0xFFFFFFFF, 0xFFFFFFFF, 0.0), (0, 0x7FFFFFFF, 2, 2.0),
                                        (7, 0x80000000, 61, float("nan")), (0xFF, 0xFFFFFFFE, 100, float("inf")), (0x100, 3, 0x80000001, -float("inf")),
                                        (0xFFFFFFFF, 2, 7, 1.0)):
        regions = [(OBJ, img(0x200, {0x84: raw, 0x88: variant, 0x68: scale})), (DESCRIPTOR, dword(0x00A8EDEC)), lists_region, (0xA8EDF4, dword(ARCHIVE)), descriptor, constants,
                   (0x9C5DE8, read(0x9C5DE8, 0x20)),
                   (BLOCK, img(0x10, {0: 0xAAAA0000, 4: 0xAAAA0001, 8: 0xAAAA0002, 0xC: 0xAAAA0003}))] + archive_regions(motion_frames=frames) + real
        # The key id read leaves state 2 for a raw id outside 0..255; the scale then does not matter.
        vectors.append(run(read, 0x00629F4C, 345, regions, construct_stubs, ecx=OBJ, stack=[0x40800000 + variant % 0x100, 0x40810000 + raw % 0x100]))

    # 0x0062A0A8: the load.
    load_stubs = lambda allocations, lists: [Stub(0x008581C5, args=1, ret=allocations), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
                                             Stub(0x008009DC, args=1, ret=lists)]
    for allocations, lists, zero in (((ARCHIVE, BLOCK2), [0x40B00001, 0x40B00002, 0x40B00003], False),
                                     ((0, BLOCK2), [0x40B00004, 0x40B00005, 0x40B00006], True),
                                     ((NEWARCH, NEWBLOCK), [0, 0xFFFFFFFF, 1], False)):
        regions = archive_regions() + [(0xA8EDF0, dword(0x11112222)), (0xA8EDF4, dword(0x33334444)), (BLOCK2, img(0x10)), (NEWBLOCK, img(0x10)),
                                       (NEWARCH, img(0x440, {0x42C: MODEL_REC, 0x430: MOTION_REC}))]
        if zero:
            regions.append(zero_page())
        vectors.append(run(read, 0x0062A0A8, 234, regions, load_stubs(list(allocations), lists)))
    write("00629D14_ancient_key01.json", vectors)


# 0x0062A194..0x0062A728: the o_key_ancient02 key.

def key2_vectors(read):
    """The o_key_ancient02 key."""
    vectors = []
    real = real_vtables(read)
    unregister, release, free = Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x005C2F74, args=1)
    motion_dtor = Stub(0x006131F4, regs=("ecx",))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x0062A194, 33, [(OBJ, img(0x200))], [free, unregister, release, motion_dtor], ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x0062A1B8, 102, [(OBJ, img(0x200))], [unregister, release, motion_dtor], ecx=OBJ))

    # 0x0062A220 / 0x0062A2A8: the pulse steps (fake vtable slot 0x48).
    constants = (0x932310, read(0x932310, 0x40))
    for entry, size in ((0x0062A220, 134), (0x0062A2A8, 134)):
        for flags, y, xz, counter in ((1, 0.5, 0.5, 0), (1, 1.0899999, 0.5, 5), (1, 1.09, 0.25, 0xFFFFFFF0), (1, 1.1, 0.5, 1), (1, 1.2, 0.5, 2),
                                      (1, -3.0, 1.0, 3), (1, float("nan"), 0.5, 4), (3, 1.0, 1.0, 0x7FFFFFFF), (0xFFFFFFFF, 1.5, 2.5, 0x80000000),
                                      (0, 0.5, 0.5, 0), (0, 1.0, 0.5, 5), (0, 1.01, 0.5, 6), (0, 1.0099999, 0.5, 6), (0, 1.02, 0.5, 7),
                                      (0, 0.0, 0.0, 8), (0, float("nan"), 0.5, 9), (2, 2.0, -1.0, 10), (0x100, 1.0100001, 3.0, 11)):
            y_bits = NAN if y != y else fbits(y)
            obj = img(0x200, {0: VTF, 0xE8: flags, 0x6C: y_bits, 0x68: xz, 0x70: 0.123, 0xEC: counter})
            vectors.append(run(read, entry, size, [(OBJ, obj), (VTF, fake_vtable()), constants], [slot_stub(0x48)], ecx=OBJ))

    # 0x0062A330: the draw (real vtable).
    parts, model = model_regions()
    lists = (0xA8EDFC, dword(BLOCK))
    models = (0xA8EE00, dword(PARTS + 0x300))
    for accepted, turned in ((0, 0), (1, 0), (1, 1), (2, 1), (0xFFFFFFFF, 0), (1, 0xFFFFFFFF)):
        obj = img(0x200, {0: VT_KEY2, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1234, 0x24: 0x40A10000, 0x34: parts[0], 0x68: 1.5, 0x6C: 2.5, 0x70: 3.5,
                          0xD4: turned & 1, 0xEC: 0x4321, 0xC0: 400.0, 0xC4: 40.0, 0xE4: 0x66})
        if turned == 0xFFFFFFFF:
            obj = img(0x200, {0: VT_KEY2, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1234, 0x24: 0x40A10000, 0x34: parts[0], 0x68: 1.5, 0x6C: 2.5, 0x70: 3.5,
                              0xD4: 1, 0xEC: 0xFFFFFFFF, 0xC0: 400.0, 0xC4: 40.0})
        stubs = draw_stubs()
        stubs[-1] = Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=accepted)
        regions = [(OBJ, obj), (BLOCK, img(0x10, {0: 0x40A30000, 4: 0x40A40000})), lists, models] + model + real
        vectors.append(run(read, 0x0062A330, 286, regions, stubs, ecx=OBJ))

    # 0x0062A450: the release.
    free_list, free_memory = Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1)
    delete_archive = Stub(0x004066A8, regs=("ecx",), args=1, pop=4)
    for list_block, archive in ((0, 0), (BLOCK, 0), (0, ARCHIVE), (BLOCK, ARCHIVE)):
        world = resource_world(read, 0xA8EDFC, 0xA8EE04, list_block, archive, [(0xA8EE00, dword(0x1234))])
        vectors.append(run(read, 0x0062A450, 84, world, [free_list, free_memory, delete_archive]))
    for stores in ([(0xA8EDFC, 0)], [(0xA8EDFC, BLOCK2)]):
        world = resource_world(read, 0xA8EDFC, 0xA8EE04, BLOCK, ARCHIVE, [(0xA8EE00, dword(0x1234))])
        vectors.append(run(read, 0x0062A450, 84, world, [Stub(0x00800B5C, args=1, stores=stores), free_memory, delete_archive]))

    # 0x0062A520: the constructor (real vtable).
    construct_stubs = [Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
                       Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
                       Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=0x40900000 | (PARTS & 0xFFFF)),
                       Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=0x40A50000)]
    for raw, variant, height in ((1, 0, 4.5), (2, 0xFFFFFFFF, -50.0), (3, 0x80000000, 0.0), (0x1000, 5, 1e30), (0xFFFFFFFF, 0x7FFFFFFF, 2.0), (7, 0, float("nan")),
                                 (0, 1, 7.25), (0x100, 0xFFFF, 0.3)):
        # The key id read decides the state; the model's height float is at +0x14 of the record the part points at.
        h_bits = NAN if height != height else fbits(height)
        part0 = PARTS
        cells = {4: PARTS + 0x400}
        regions = [(OBJ, img(0x200, {0x84: raw, 0x88: variant})), (DESCRIPTOR, dword(0x00A8EDEC)), (0xA8EE04, dword(ARCHIVE)), (0x9C5E30, dword(0x00A8EE08)),
                   (0x9C5E34, read(0x9C5E34, 0x20))] + real
        regions += [(part0, img(0x80, cells)), (PARTS + 0x400, img(0x80, {0x14: h_bits}))]
        stubs = [s for s in construct_stubs]
        stubs[5] = Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=part0)
        vectors.append(run(read, 0x0062A520, 301, regions, stubs, ecx=OBJ, stack=[0x40800000 + variant % 0x100, 0x40810000 + raw % 0x100]))

    # 0x0062A650: the load.
    for allocations, lists, zero in (((ARCHIVE, BLOCK2), [0x40B00001], False), ((0, BLOCK2), [0x40B00002], True),
                                     ((NEWARCH, NEWBLOCK), [0xFFFFFFFF], False)):
        regions = archive_regions() + [(0xA8EDFC, dword(0x11112222)), (0xA8EE00, dword(0x55556666)), (0xA8EE04, dword(0x33334444)),
                                       (BLOCK2, img(0x10)), (NEWBLOCK, img(0x10)), (NEWARCH, img(0x440))]
        if zero:
            regions.append(zero_page())
        stubs = [Stub(0x008581C5, args=1, ret=list(allocations)), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
                 Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=0x40C00001), Stub(0x008009DC, args=1, ret=lists),
                 Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=0x40C00002)]
        vectors.append(run(read, 0x0062A650, 214, regions, stubs))
    write("0062A194_ancient_key02.json", vectors)


# 0x0062A728..0x0062AC24: the door panel.

def panel_vectors(read):
    """The fs_obj_o_doorpanelg door panel."""
    vectors = []
    real = real_vtables(read)
    motion_dtor = Stub(0x006131F4, regs=("ecx",))
    free = Stub(0x005C2F74, args=1)
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x0062A728, 33, [(OBJ, img(0x200))], [free, motion_dtor], ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x0062A74C, 77, [(OBJ, img(0x200))], [motion_dtor], ecx=OBJ))

    # 0x0062A79C: the slide step.
    step = (0xA8EE10, dword(0xBCBF258C))
    for slide in (-1.0, -0.7, -0.69999, -0.5, 0.0, 0.5, float("nan"), -float("inf"), float("inf")):
        s_bits = NAN if slide != slide else fbits(slide)
        vectors.append(run(read, 0x0062A79C, 28, [(OBJ, img(0x200, {0x6C: s_bits})), step], [], ecx=OBJ))
    vectors.append(run(read, 0x0062A79C, 28, [(OBJ, img(0x200, {0x6C: -0.1})), (0xA8EE10, dword(fbits(0.3)))], [], ecx=OBJ))

    # 0x0062A7B8: the fade step.
    constants = (0x9323C8, read(0x9323C8, 0x10))
    for mode, fade, slide in ((0, 1.0, 0.5), (0, 0.1, 0.5), (0, 0.2, -0.5), (0, 0.0, 0.0), (0, 0.05, -2.0), (0, 0.25, float("nan")), (0, float("nan"), 0.5),
                              (2, 0.5, 0.25), (0xFFFFFFFF, 0.0, -0.1),
                              (1, 0.5, 0.5), (1, 0.9, 0.5), (1, 0.89999, -0.5), (1, 0.8999, 0.0), (1, 1.0, -1.0), (1, 2.0, 0.5), (1, float("nan"), -0.25),
                              (1, -5.0, 0.5), (1, 0.0, float("nan"))):
        f_bits = NAN if fade != fade else fbits(fade)
        s_bits = NAN if slide != slide else fbits(slide)
        vectors.append(run(read, 0x0062A7B8, 135, [(OBJ, img(0x200, {0xF8: mode, 0xEC: f_bits, 0x6C: s_bits})), step, constants], [], ecx=OBJ))
    vectors.append(run(read, 0x0062A7B8, 135, [(OBJ, img(0x200, {0xF8: 0, 0xEC: 0.5, 0x6C: -1.0})), (0xA8EE10, dword(fbits(0.25))), constants], [], ecx=OBJ))

    # 0x0062A840: the sound.
    vectors.append(run(read, 0x0062A840, 22, [(OBJ, img(0x200, {0x38: 1.0, 0x3C: 2.0, 0x40: 3.0}))], [Stub(0x00814298, args=4, deref=[(1, 12)])], ecx=OBJ))

    # 0x0062A858: the draw.
    parts, model = model_regions()
    lists = (0xA8EE14, dword(BLOCK))
    for accepted, turned, flags, saved in ((0, 0, 0x100, 0), (1, 0, 0x100, 0x55), (1, 1, 0x100, 0x55), (2, 0, 0xFFFFFFFF, 1), (1, 7, 0x10, 2),
                                           (0xFFFFFFFF, 1, 0, 0), (1, 0, 0, 3), (1, 0xFFFFFFFF, 0x20, 4)):
        obj = img(0x200, {0: VT_PANEL, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1234, 0x24: 0x40A10000, 0x34: parts[0], 0x68: 1.5, 0x6C: 2.5, 0x70: 3.5,
                          0xD4: turned & 0xFFFFFFFF if turned != 0xFFFFFFFF else 0xFFFFFFFF, 0xE8: 1.0, 0xEC: 0.5, 0xF0: 0.25, 0xF4: 0.125, 0xC0: 400.0, 0xC4: 40.0})
        if turned in (0xFFFFFFFF,):
            # Entry 0xFFFFFFFF indexes the list block with -1 * 4: keep it mapped.
            list_regions = [(0xA8EE14, dword(BLOCK + 0x10)), (BLOCK, img(0x20, {0: 0x40A30000, 4: 0x40A40000, 8: 0x40A50000, 0xC: 0x40A60000, 0x10: 0x40A70000, 0x14: 0x40A80000}))]
        else:
            list_regions = [lists, (BLOCK, img(0x20, {0: 0x40A30000, 4: 0x40A40000, 8: 0x40A50000, 0xC: 0x40A60000}))]
        stubs = draw_stubs()
        stubs[-1] = Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=accepted)
        regions = [(OBJ, obj), (0xAF034C, dword(flags)), (0xAAB518, dword(saved)), (0x9FF9B0, read(0x9FF9B0, 16))] + list_regions + model + real
        vectors.append(run(read, 0x0062A858, 254, regions, stubs, ecx=OBJ))

    # 0x0062A958: the release.
    free_list, free_memory = Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1)
    delete_archive = Stub(0x004066A8, regs=("ecx",), args=1, pop=4)
    for list_block, archive in ((0, 0), (BLOCK, 0), (0, ARCHIVE), (BLOCK, ARCHIVE)):
        vectors.append(run(read, 0x0062A958, 74, resource_world(read, 0xA8EE14, 0xA8EE18, list_block, archive),
                           [free_list, free_memory, delete_archive]))
    for stores in ([(0xA8EE14, 0)], [(0xA8EE14, BLOCK2)]):
        vectors.append(run(read, 0x0062A958, 74, resource_world(read, 0xA8EE14, 0xA8EE18, BLOCK, ARCHIVE),
                           [Stub(0x00800B5C, args=1, stores=stores), free_memory, delete_archive]))

    # 0x0062AA20: the constructor (real vtable).
    construct_stubs = [Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]
    for raw, variant, keep in ((1, 0, 0), (1, 0xFFFFFFFF, 0), (2, 0x80000000, 5), (0x100, 3, 0), (0xFFFFFFFF, 0xFFFFFFFF, 0), (3, 0xFFFFFFFF, 0xFFFFFFFF),
                               (0, 0x7FFFFFFF, 0), (5, 1, 1)):
        model_rec = MODEL_REC
        regions = [(OBJ, img(0x200, {0x84: raw, 0x88: variant})), (DESCRIPTOR, dword(0x00A8EDEC)), (0xA8EE14, dword(BLOCK)), (0xA8EE18, dword(ARCHIVE)), (0x9C5E78, dword(0x00A8EE1C)),
                   (0xAAB1CC, dword(keep)), (BLOCK, img(0x10, {0: 0x40A30000, 4: 0x40A40000})),
                   (ARCHIVE, img(0x440, {0x42C: model_rec})), (model_rec, img(0x20, {8: PARTS})), (PARTS, img(0x80, {4: PARTS + 0x400})),
                   (PARTS + 0x400, img(0x80, {0x14: 0x42480000}))] + real
        vectors.append(run(read, 0x0062AA20, 311, regions, construct_stubs, ecx=OBJ, stack=[0x40800000 + variant % 0x100, 0x40810000 + raw % 0x100]))

    # 0x0062AB58: the step initializer.
    vectors.append(run(read, 0x0062AB58, 11, [(0xA8EE10, fill(4, 0x5A))], []))
    vectors.append(run(read, 0x0062AB58, 11, [(0xA8EE10, dword(0x3F800000))], []))

    # 0x0062AB64: the load.
    for allocations, lists, zero in (((ARCHIVE, BLOCK2), [0x40B00001], False), ((0, BLOCK2), [0x40B00002], True), ((NEWARCH, NEWBLOCK), [0xFFFFFFFF], False)):
        regions = archive_regions() + [(0xA8EE14, dword(0x11112222)), (0xA8EE18, dword(0x33334444)), (BLOCK2, img(0x10)), (NEWBLOCK, img(0x10)),
                                       (NEWARCH, img(0x440, {0x42C: MODEL_REC}))]
        if zero:
            regions.append(zero_page())
        stubs = [Stub(0x008581C5, args=1, ret=list(allocations)), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x008009DC, args=1, ret=lists)]
        vectors.append(run(read, 0x0062AB64, 192, regions, stubs))
    write("0062A728_ancient_door_panel.json", vectors)


def generate(read):
    """Write the four fixtures."""
    base_vectors(read)
    radius_vectors(read)
    key1_vectors(read)
    key2_vectors(read)
    panel_vectors(read)
