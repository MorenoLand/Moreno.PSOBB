"""Batch 218, tag bk: 0x006581D4..0x00659144, the jungle main door (vtable 0xB32340), the numbered plate switch (vtable 0xB32440) and the flag readout switch (vtable 0xB32560).

The three factories (0x00658218, 0x00658A90 and 0x00658EAC) are not in the function table. The factories run the real constructors, 0x006586B0 and 0x00658E00 the
real destructors, 0x006587C8 the real draws (0x0065893C and 0x00658824), 0x00658408 the real 0x006585E4 and 0x006587B8 the real 0x006587C0 where its vtable points there.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
SPAWN = 0x40210000
NEW = 0x40300000
PARENT = 0x40310000
ARCH = 0x40320000
LIGHT = 0x40330000
NUMBER_MODEL = 0x40340000
ANIM = 0x40350000
ANIM_VT = 0x40351000
TABLE = 0x40600000
LINK = 0x40610000
PLAYERS = [0x40410000, 0x40420000, 0x40430000, 0x40440000]
CAMERA = 0x40450000
VT_CUSTOM = 0x40800000
CHECK_FN = 0x00700030
ANIM_SLOT8 = 0x00700040
ANIM_SLOTC = 0x00700050
ANIM_SLOT10 = 0x00700060
ANIM_DELETE = 0x00700070
SLOT58 = 0x00700080
VT_DOOR, VT_PLATE, VT_FLAG = 0xB32340, 0xB32440, 0xB32560

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word, ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def run(entry, size, regions, stubs=(), ecx=OBJ, stack=(), **extra):
    """One scenario with the x87 control word the original runs with."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = [v & 0xFFFFFFFF for v in stub.ret]
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def obj(cells=None, size=0x120, base=OBJ):
    """An object region (position (1.5, -2.5, 3.25) at +0x38, yaw +0x60)."""
    cell = {0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234}
    cell.update(cells or {})
    return base, blob(size, cell)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("006581D4_jungle_door_resources.json", door_resource_vectors())
    write("00658218_jungle_door_construct.json", door_construct_vectors())
    write("006585E4_jungle_door_gate.json", door_gate_vectors())
    write("00658760_plate_switch_actions.json", plate_action_vectors())
    write("006587C8_plate_switch_draw.json", plate_draw_vectors())
    write("00658A3C_plate_switch_construct.json", plate_construct_vectors())
    write("00658E00_flag_switch.json", flag_switch_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The jungle main door.

def door_resource_vectors():
    """The release (0x006581D4), the tuning initializer (0x006585C4) and the loader (0x0065860C)."""
    vectors = []
    release = [Stub(0x00829DE0, regs=("ecx",)), Stub(0x0082E960, args=1), Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
    for textures in (0, 0x40700000, 0xFFFFFFFF):
        for archive in (0, 0x40710000):
            vectors.append(run(0x006581D4, 67, [(0xA8F7B8, dword(textures) + dword(archive))], release))
    vectors.append(run(0x006585C4, 31, [(0xA8F7A8, blob(0x10, {0: 0x11111111, 4: 0x22222222, 8: 0x33333333, 0xC: 0x44444444}))]))
    loader = [Stub(0x008581C5, args=1, ret=NEW), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x005B90D0, regs=("ecx",)),
              Stub(0x008009DC, args=1, ret=0x40720000)]
    for block in (NEW, 0):
        loader_stubs = [Stub(0x008581C5, args=1, ret=block), loader[1], loader[2], loader[3]]
        vectors.append(run(0x0065860C, 164, [(0xA8F7B8, dword(0x77777777) + dword(0x88888888))], loader_stubs))
    return vectors


def door_ctor_stubs(motion=0x40730000, pose=0x40740000, alloc=NEW):
    """The callees of the door constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x00619DF0, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=motion), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]),
            Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)), Stub(0x0065F960, args=1, deref=[(0, 60)], ret=pose)]


def door_ctor_regions(spawn_seed=0x31, archive=ARCH, extra=()):
    """The memory of the door constructor: the object, the spawn record and the globals it reads."""
    spawn = bytearray(bytes([spawn_seed]) * 0x40)
    for index in range(0x40):
        spawn[index] = (spawn_seed + 7 * index) & 0xFF
    return [(NEW, blob(0x100)), (SPAWN, bytes(spawn)), (0xACA350, dword(PARENT)), (0x9C7C98, image(0x9C7C98, 0x50)), (0xB32354, dword(0x007BA33C)),
            (0xA8F7BC, dword(archive))] + list(extra)


def door_construct_vectors():
    """The factory (0x00658218) and the constructor (0x00658294)."""
    vectors = []
    for alloc in (NEW, 0):
        vectors.append(run(0x00658218, 123, door_ctor_regions(), door_ctor_stubs(alloc=alloc), stack=[SPAWN]))
    for seed, motion, archive in ((0x31, 0x40730000, ARCH), (0x00, 0, 0), (0xFF, 0xFFFFFFFF, 0xFFFFFFFF), (0x80, 0x12345678, ARCH)):
        vectors.append(run(0x00658294, 370, door_ctor_regions(seed, archive), door_ctor_stubs(motion), ecx=NEW, stack=[PARENT, SPAWN]))
    return vectors


def gate_regions(player=0x7, group=5):
    """The globals of the gate: the session state, the flag table and reach, the player group and the hit table pointer."""
    return [(0xA9CD68, dword(player)), (0x937B60, image(0x937B60, 0x20)), (0xAAFCA0, dword(group)), (0xAB02BC, dword(TABLE))]


def player_region(index, group=5, position=(10.0, 0.0, 20.0)):
    """A player record: position at +0x38 and the group at +0x3F0."""
    base = PLAYERS[index]
    return base, blob(0x400, {0x38: position[0], 0x3C: position[1], 0x40: position[2], 0x3F0: group})


def hit_table(link_word, word):
    """The hit record table: the second word of the entry of the (signed) id in the link record's word +4."""
    cells = {0: 0xAAAA5555}
    index = link_word - 0x10000 if link_word >= 0x8000 else link_word
    size = 8
    if 0 <= index <= 0xB9F:
        cells[4 * index + 2] = ("h", word)
        size = 4 * index + 8
    return TABLE, blob(size, cells)


def update_vector(flags, previous, state=0, players=(), distances=(), group=5, link=LINK, link_word=2, word=0xBEEF, extra=()):
    """One run of the 0x00658410 update."""
    cells = {0xD0: state, 0xD4: previous, 0x80: link}
    regions = [obj(cells)] + gate_regions(0x7, group) + [hit_table(link_word, word), (LINK, blob(8, {0: 0, 4: ("h", link_word)}))] + list(extra)
    stubs = [Stub(0x006BB450, args=2, ret=list(flags) or [0]), Stub(0x00814298, args=4, deref=[(1, 12)]), Stub(0x0068D5A8, args=1, ret=list(players) or [0]),
             Stub(0x0078EA50, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits(distances) or [0]), Stub(0x007B5038, regs=("ecx",), args=1, pop=4, deref=[(0, 4)])]
    return run(0x00658410, 357, regions, stubs)


def door_gate_vectors():
    """The flag clear, the update and the draw check."""
    vectors = []
    clear = [Stub(0x006BB394, args=2)]
    for player in (0, 3, 0xFFFFFFFF):
        for entry, size in ((0x006585E4, 40), (0x00658408, 6)):
            vectors.append(run(entry, size, [(0xA9CD68, dword(player)), (0x937B60, image(0x937B60, 12))], clear))
    # The update: open bit already set, then every flag pattern with several previous counts.
    vectors.append(update_vector([1, 1, 1], 0, state=1))
    vectors.append(update_vector([1, 1, 1], 2, state=0xFFFFFFFF))
    for flags in ([0, 0, 0], [1, 0, 0], [0, 1, 0], [1, 1, 0], [0xFFFFFFFF, 0, 0], [0xFFFFFFFF, 0xFFFFFFFF, 1], [2, 0, 0], [1, 0, 1]):
        for previous in (0, 1, 2, 3, 0xFFFFFFFF):
            if previous not in (0, 1, 2) and flags not in ([1, 0, 0], [1, 1, 0]):
                continue
            vectors.append(update_vector(flags, previous, state=0x80000000 if previous == 2 else 0))
    # Three flags: the player search.
    close = [PLAYERS[0], PLAYERS[1], PLAYERS[2], PLAYERS[3]]
    regions = [player_region(0), player_region(1, group=6), player_region(2), player_region(3)]
    for previous in (0, 3):
        vectors.append(update_vector([1, 1, 1], previous, players=[0, 0, 0, 0], extra=regions))
    for distance in (0.0, 2499.0, 2500.0, 2501.0, 1e30, float("inf"), NAN, -1.0):
        vectors.append(update_vector([1, 1, 1], 3, players=[close[0]], distances=[distance], extra=regions))
    vectors.append(update_vector([1, 1, 1], 3, players=[close[1], close[0]], distances=[10.0], extra=regions))
    vectors.append(update_vector([1, 1, 1], 3, players=[0, close[1], close[2]], distances=[5000.0, 10.0], extra=regions))
    vectors.append(update_vector([1, 1, 1], 3, players=[close[0], close[1], close[2], close[3]], distances=[9000.0, 9000.0, 9000.0], extra=regions))
    vectors.append(update_vector([1, 1, 1], 3, players=[close[0], close[1], close[2], close[3]], distances=[9000.0, 9000.0, 9000.0], extra=regions, group=0x80000005))
    vectors.append(update_vector([1, 1, 1], 3, players=[close[0], close[1], close[2], close[3]], distances=[9000.0, 9000.0, 3.0], extra=regions))
    vectors.append(update_vector([1, 1, 1], 3, players=[close[0], close[1], close[2], close[3]], distances=[9000.0, 9000.0, 9000.0, 1.0], extra=regions))
    # The hit report: the linked id range.
    for link_word in (0, 1, 2, 0xB9F, 0xBA0, 0x7FFF, 0xFFFF, 0x8000):
        vectors.append(update_vector([1, 1, 1], 3, players=[close[0]], distances=[1.0], link_word=link_word, extra=regions, word=0x1234 + (link_word & 0xFF)))
    vectors.append(update_vector([1, 1, 1], 3, players=[close[0]], distances=[1.0], link=0, extra=regions))
    vectors.append(update_vector([1, 1, 1], 3, players=[close[0]], distances=[1.0], word=0, extra=regions))
    # The draw check (0x00658578).
    for second in (20.0, 0.0, -20.0, 1e10, NAN, float("inf"), 0.1, 3e38):
        for distance in (0.0, 399.0, 400.0, 401.0, 1e30, NAN, float("inf"), -5.0):
            if second not in (20.0, NAN) and distance not in (400.0, 0.0):
                continue
            for check in (0, 1, 5):
                if check and distance not in (400.0, 401.0):
                    continue
                vectors.append(check_vector(second, distance, check))
    return vectors


def check_vector(second, distance, check, first=0x43C80000):
    """One run of the 0x00658578 draw check."""
    regions = [obj(), (0xA48A54, dword(CAMERA)), (CAMERA, blob(0x200, {0x178: 5.0, 0x17C: 6.0, 0x180: 7.0}))]
    stubs = [Stub(0x0078EA50, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits([distance])), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=check)]
    return run(0x00658578, 76, regions, stubs, stack=[first, bits([second])[0]])


# ----------------------------------------------------------------------------------------------------------------------
# The numbered plate switch.

def vtable_region(base=VT_CUSTOM, cells=None):
    """A vtable region."""
    return base, blob(0x80, cells or {}, 0)


def plate_destroy_stubs():
    """The callees of the plate destructor."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x006296C8, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def plate_action_vectors():
    """The step, the press, the virtual thunks and the slot 0x60 handler."""
    vectors = []
    for first, second in ((0, 0), (5, 7), (0xFFFFFFFF, 0xFFFFFFF0), (0xFFFFFFEC, 0xFFFFFE00), (0x7FFFFFFF, 0x7FFFFFFF)):
        vectors.append(run(0x00658760, 34, [obj({0xF0: first, 0xF4: second})]))
    press = [Stub(0x00807E78, ret=0), Stub(0x00814298, args=4, deref=[(1, 12)])]
    for index in (0, 1, 5, 0x1F, 0xFFFFFFFF, 0x15555556, 0xFFFFFFF0):
        press = [Stub(0x00807E78, ret=index), Stub(0x00814298, args=4, deref=[(1, 12)])]
        vectors.append(run(0x00658784, 52, [obj({0xE8: 0}), (0x932000, image(0x932000, 0x400))], press))
    # The slot 0x58 thunk through the real vtable (0x006587C0 then 0x006299FC) and through a custom slot.
    thunk_stubs = [Stub(0x006299FC, regs=("ecx",)), Stub(SLOT58, regs=("ecx",))]
    vectors.append(run(0x006587B8, 6, [obj({0: VT_PLATE}), (VT_PLATE, image(VT_PLATE, 0x80))], thunk_stubs))
    vectors.append(run(0x006587B8, 6, [obj({0: VT_CUSTOM}), vtable_region(VT_CUSTOM, {0x58: SLOT58})], thunk_stubs))
    vectors.append(run(0x006587C0, 6, [obj()], thunk_stubs))
    # The slot 0x60 handler: plate numbers around the clamps and a few lifts.
    handler = [Stub(0x00629A64, regs=("ecx",)), Stub(0x0061CDB0, args=3)]
    consts = (0x937C4C, image(0x937C4C, 8))
    for number in (0, 1, 5, 8, 9, 10, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFF7):
        vectors.append(run(0x006589E0, 92, [obj({0x8C: number}), consts], handler))
    for lift in (0.0, -8.0, 1e30, NAN, float("inf"), 3e-39, 16777217.0, -0.0):
        vectors.append(run(0x006589E0, 92, [obj({0x8C: 3, 0x3C: lift}), consts], handler))
    return vectors


def draw_globals(stamp=0x10, applied=0x10, animator=ANIM, archive=0x40360000, floor=0x40370000, arrow=0x40380000, number=NUMBER_MODEL, textures=0x40390000,
                 render_flags=0x1, extra=()):
    """The globals and records the plate draws read."""
    globals_block = blob(0x24, {0x00: animator, 0x04: applied, 0x08: ("h", 0x55), 0x0C: archive, 0x10: floor, 0x14: arrow, 0x18: number, 0x1C: textures}, 0)
    return [(0xA8F7E4, globals_block), (0xA9C4EC, dword(stamp)), (0xAF034C, dword(render_flags)), (0xAAB518, dword(0x99999999)),
            (NUMBER_MODEL, blob(0x20, {4: 0x403A0000})), (ANIM, blob(0x10, {0: ANIM_VT}, 0)),
            (ANIM_VT, blob(0x20, {0: ANIM_DELETE, 8: ANIM_SLOT8, 0xC: ANIM_SLOTC, 0x10: ANIM_SLOT10}, 0)), (0x9C7CC0, image(0x9C7CC0, 0xE0)),
            (0x9FF9B0, image(0x9FF9B0, 0x10))] + list(extra)


def draw_stubs(check=1):
    """The callees of the plate draws."""
    return [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x00508F48, regs=("ecx",)), Stub(0x00509580, regs=("ecx",)),
            Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x00831758, regs=("ecx",)), Stub(0x0082DBAC), Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x0081A588, args=2), Stub(0x0082DAB0),
            Stub(0x0082DA80), Stub(0x00835F78, regs=("ecx",)), Stub(0x0083603C), Stub(ANIM_SLOT8, regs=("ecx",), args=2, pop=8),
            Stub(ANIM_SLOTC, regs=("ecx",), args=1, pop=4), Stub(ANIM_SLOT10, regs=("ecx",)), Stub(ANIM_DELETE, regs=("ecx",), args=1, pop=4)]


def plate_object(state=0, number=3, yaw=0x1234, turn=0x500, light=LIGHT):
    """A plate object whose vtable (custom) holds the draw check."""
    return obj({0: VT_CUSTOM, 0xD4: state, 0x8C: number, 0x60: yaw, 0xF0: turn, 0xF8: light})


def plate_draw_vectors():
    """The draw (0x006587C8) with both draw states, and the two draws directly."""
    vectors = []
    vt = vtable_region(VT_CUSTOM, {0x24: CHECK_FN})
    for check in (0, 1, 2, 0xFFFFFFFF):
        for light in (0, LIGHT):
            for state in (0, 1, 2, 0x80000000):
                if check == 0 and state:
                    continue
                if check in (2, 0xFFFFFFFF) and (state not in (0, 1) or not light):
                    continue
                vectors.append(run(0x006587C8, 89, [plate_object(state, light=light), vt] + draw_globals(), draw_stubs(check)))
    for number in (0, 5, 9, 10, 0xFFFFFFFF):
        for stamp, applied, animator in ((0x10, 0x10, ANIM), (0x11, 0x10, ANIM), (0x11, 0x10, 0), (0x10, 0x10, 0), (0xFFFFFFFF, 0, ANIM)):
            if number not in (5, 0xFFFFFFFF) and (stamp, applied, animator) not in ((0x11, 0x10, ANIM), (0x10, 0x10, 0)):
                continue
            vectors.append(run(0x00658824, 280, [plate_object(1, number, light=0), vt] + draw_globals(stamp, applied, animator), draw_stubs()))
    for number in (0, 5, 9, 0xFFFFFFFF):
        vectors.append(run(0x0065893C, 164, [plate_object(0, number), vt] + draw_globals(), draw_stubs()))
    return vectors


def plate_ctor_stubs(light=0x403B0000, alloc=NEW):
    """The callees of the plate constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x0062998C, regs=("ecx",), args=1, pop=4), Stub(0x00629718, regs=("ecx",), args=1, pop=4),
            Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B4F54, regs=("ecx",)),
            Stub(0x0050981C, args=3, deref=[(0, 12)], ret=light)]


def plate_ctor_regions(counter=0, number=3, lift=0.0, extra=()):
    """The memory of the plate constructor."""
    return [(NEW, blob(0x120, {0x8C: number, 0x38: 1.5, 0x3C: lift, 0x40: -3.5, 0x30: 0x100})), (SPAWN, blob(0x40)), (0xACA350, dword(PARENT)),
            (0x9C7DA0, image(0x9C7DA0, 0x60)), (0xA8F7EC, dword(counter)), (0x937C4C, image(0x937C4C, 8))] + list(extra)


def plate_ctor_object(number, lift):
    """The object region the constructor starts from: the key base constructor is stubbed, so +0x8C, +0x30 and the position hold what the spawn left."""
    return NEW, blob(0x120, {0x8C: number, 0x38: 1.5, 0x3C: lift, 0x40: -3.5, 0x30: 0x100})


def release_vectors():
    """The release of the plate archive and animator (0x00658A3C)."""
    vectors = []
    stubs = [Stub(ANIM_DELETE, regs=("ecx",), args=1, pop=4), Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x00800B5C, args=1)]
    for animator in (ANIM, 0):
        for archive in (0, ARCH):
            regions = [(0xA8F7E4, blob(0x24, {0: animator, 4: 0x77, 0xC: archive, 0x1C: 0x40390000}, 0)), (ANIM, blob(0x10, {0: ANIM_VT}, 0)),
                       (ANIM_VT, blob(0x20, {0: ANIM_DELETE}, 0))]
            vectors.append(run(0x00658A3C, 82, regions, stubs))
    return vectors


def list_node(first_child):
    """A list head record whose first child is at +0x18."""
    return blob(0x40, {0x18: first_child}, 0)


def activation_vectors():
    """The plate activation by number."""
    vectors = []
    type_name = 0x40A00001
    for plate in (3, 0x12340003, 4):
        for latch in (0, 1, 0xFE, 0xFF):
            heads = [0x40500000, 0x40510000, 0x40520000]
            nodes = {0x40600000: (type_name, 3, 0x40601000), 0x40601000: (type_name, 4, 0), 0x40602000: (type_name, 3, 0), 0x40603000: (0x40A00009, 3, 0)}
            vector = activation_vector_with_lists(plate, latch, heads, nodes, {0x40500000: 0x40600000, 0x40510000: 0x40602000, 0x40520000: 0x40603000}, type_name)
            vectors.append(vector)
    for plate in (3, 0xFFFF, 0x10000):
        vectors.append(activation_vector_with_lists(plate, 1, [0x40500000, 0x40510000, 0x40520000], {0x40603000: (0x40A00009, 3, 0x40604000), 0x40604000: (type_name, 3, 0)},
                                                    {0x40500000: 0, 0x40510000: 0x40603000, 0x40520000: 0}, type_name))
    vectors.append(activation_vector_with_lists(3, 1, [0, 0x40510000, 0], {}, {0x40510000: 0}, type_name))
    vectors.append(activation_vector_with_lists(3, 0, [0x40500000, 0, 0x40520000], {}, {0x40500000: 0}, type_name, sources=(0x40500000, 0, 0x40520000)))
    vectors.append(activation_vector_with_lists(3, 1, [0x40500000, 0x40510000, 0x40520000], {0x40600000: (type_name, 9, 0)},
                                                {0x40500000: 0x40600000, 0x40510000: 0, 0x40520000: 0}, type_name, terminator=0x40530000, tail={0x40530000: 0x40600000}))
    return vectors


def activation_vector_with_lists(plate, latch, heads, nodes, children, type_name, sources=(0x40500000, 0x40510000, 0x40520000), terminator=0, tail=None):
    """The activation with list head records whose first children are given and a latch byte; the heads are what 0x00A8F7C8.. holds (or what the latch copies from the sources)."""
    block = blob(0x18, {0: ("b", latch), 4: heads[0], 8: heads[1], 0xC: heads[2], 0x10: terminator}, 0)
    source_cells = dword(sources[2]) + dword(sources[0]) + dword(sources[1])
    regions = [(0xA8F7C0, block), (0xACA34C, source_cells), (0x9C7DA0, dword(type_name))]
    seen = set()
    for address in list(heads) + list(sources) + [terminator]:
        if address and address not in seen:
            seen.add(address)
            regions.append((address, list_node(children.get(address, (tail or {}).get(address, 0)))))
    for address, (kind, ident, following) in nodes.items():
        regions.append((address, blob(0x100, {4: kind, 0xA: ("h", ident), 0x10: following, 0xE8: 0})))
    return run(0x00658C40, 158, regions, [], stack=[plate])


def plate_construct_vectors():
    """The release, the factory and constructor, the activation, the tuning initializer, the loader and the destructors."""
    vectors = release_vectors()
    for alloc in (NEW, 0):
        vectors.append(run(0x00658A90, 123, plate_ctor_regions(counter=7), plate_ctor_stubs(alloc=alloc), stack=[SPAWN]))
    for counter, number, lift, light in ((0, 3, 0.0, 0x403B0000), (0xFFFF, 0, 2.5, 0), (5, 9, -10.0, 0xFFFFFFFF), (0x1234, 10, NAN, 0x1), (1, 0xFFFFFFFF, 1e30, 5),
                                         (2, 0x7FFFFFFF, float("inf"), 6), (3, 0x80000000, 3e-39, 7), (4, 8, 16777217.0, 8), (6, 1, -0.0, 9)):
        vectors.append(run(0x00658B0C, 307, plate_ctor_regions(counter, number, lift), plate_ctor_stubs(light), ecx=NEW, stack=[PARENT, SPAWN]))
    vectors.extend(activation_vectors())
    vectors.append(run(0x00658CE0, 31, [(0xA8F7D4, blob(0x10, {0: 1, 4: 2, 8: 3, 0xC: 4}))]))
    loader = [Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x008009DC, args=1, ret=0x40390000),
              Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[0x40370000, 0x40380000, 0x40340000]), Stub(0x0066F3D4, args=3, ret=ANIM)]
    for block in (NEW, 0):
        vectors.append(run(0x00658D00, 256, [(0xA8F7E4, blob(0x24, {0: 0x55, 4: 0x66, 8: ("h", 0x77), 0xC: 0x88}, 0xAA))],
                           [Stub(0x008581C5, args=1, ret=block)] + loader))
    # The destructors (the deleting destructor runs the real one).
    for light_word in (0, 1, 0x1234, 0xFFFF, 0xFFFE):
        for light in (LIGHT, 0):
            for flags in (0, 1, 3, 0xFFFFFFFE):
                if (light_word, light) != (0x1234, LIGHT) and flags not in (0, 1):
                    continue
                regions = [obj({0xF8: light}), (LIGHT, blob(0x20, {8: ("h", light_word)}))]
                vectors.append(run(0x006586B0, 33, regions, plate_destroy_stubs(), stack=[flags]))
    for light in (LIGHT, 0):
        vectors.append(run(0x006586D4, 138, [obj({0xF8: light}), (LIGHT, blob(0x20, {8: ("h", 0x4000)}))], plate_destroy_stubs()))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The flag readout switch.

def flag_ctor_stubs(alloc=NEW):
    """The callees of the flag switch constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x0062998C, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x0062974C, regs=("ecx",)), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B999C, args=1),
            Stub(0x007B4F54, regs=("ecx",))]


def flag_ctor_regions(raw=1):
    """The memory of the flag switch constructor."""
    return [(NEW, blob(0x100, {0x84: raw, 0xD0: 0x77, 0xC8: 0x88, 0xE8: 0x99, 0xEC: 0xAA})), (SPAWN, blob(0x40)), (0xACA350, dword(PARENT)),
            (0x9C7E08, image(0x9C7E08, 0x40)), (0xB32574, dword(0x007BA33C))]


def flag_draw_vector(check, state, archive=ARCH):
    """One run of the 0x00659000 draw."""
    stubs = [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[0x40370000, 0x40380000]),
             Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=0x40390000), Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=[0x403C0000, 0x403D0000]),
             Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
             Stub(0x00831758, regs=("ecx",)), Stub(0x0082DA80), Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x0082DBAC), Stub(0x0082DAB0)]
    regions = [obj({0: VT_CUSTOM, 0xC0: 0x11111111, 0xC4: 0x22222222, 0xD4: state, 0xE8: 0x33333333, 0xEC: 0x44444444}), vtable_region(VT_CUSTOM, {0x24: CHECK_FN}),
               (0xA8F80C, dword(archive))]
    return run(0x00659000, 264, regions, stubs)


def flag_switch_vectors():
    """The destructors, the archive release, the factory and constructor, the draw and the readout print."""
    vectors = []
    for light in (0,):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE):
            vectors.append(run(0x00658E00, 33, [obj()], plate_destroy_stubs(), stack=[flags]))
    vectors.append(run(0x00658E24, 102, [obj()], plate_destroy_stubs()))
    for archive in (0, ARCH):
        vectors.append(run(0x00658E8C, 30, [(0xA8F80C, dword(archive))], [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    for alloc in (NEW, 0):
        vectors.append(run(0x00658EAC, 119, flag_ctor_regions(), flag_ctor_stubs(alloc), stack=[SPAWN]))
    for raw in (0, 1, 2, 3, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 0x100):
        vectors.append(run(0x00658F28, 216, flag_ctor_regions(raw), flag_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    for check in (0, 1, 2, 0xFFFFFFFF):
        for state in (0, 1, 2, 0xFFFFFFFF):
            if check != 1 and state:
                continue
            vectors.append(flag_draw_vector(check, state))
    vectors.append(flag_draw_vector(1, 1, archive=0))
    for raw in (0, 1, 2, 3, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        vectors.append(run(0x00659108, 58, [obj({0x84: raw, 0xC8: 0x77}), (0x937B60, image(0x937B60, 0x20))], [Stub(0x0061CDB0, args=3)]))
    return vectors
