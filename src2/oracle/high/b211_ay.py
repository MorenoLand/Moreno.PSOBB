"""Batch 211, tag ay: 0x0064CB44..0x0064D9AC, the prop actor helpers, the two-model toggle prop, the ambient fade holders and the stage resource slots.

Fixtures: the prop actor (0x0064CB44..0x0064CD74), the toggle prop's lifecycle (0x0064CD94 destructors, factory 0x0064D080 and constructor
0x0064D0FC, tuning reset 0x0064D210), its steps and draws, its shared resources (0x0064CFC0, 0x0064D010, 0x0064D230), the fade holders
(0x0064D3C8..0x0064D978) and the resource slots (0x0064D724..0x0064D7F0).
"""

import struct

from vectors import write
from vectors_low import Stub, fill, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OTHER = 0x40210000
PLAYER = 0x40220000
CAMERA = 0x40230000
SCENE = 0x40240000
PARTS = 0x40250000
MOTION = 0x40260000
HELD = 0x40270000
HELD2 = 0x40271000
MODEL = 0x40280000
OVERLAY = 0x40281000
SET = 0x40290000
LIST = 0x402A0000
ENTRY0 = 0x402B0000
ENTRY1 = 0x402B1000
PLAYER0 = 0x402C0000
PLAYER1 = 0x402C1000
VT = 0x40800000
HVT = 0x40801000
MVT = 0x40802000
PVT = 0x40803000
# Decimal-digit-only targets, so the replay names (call_<hex>) have one spelling.
GATE = 0x40900000
SLOT = 0x40901000
MSLOT_18 = 0x40902000
MSLOT_1C = 0x40903000
HSLOT_4 = 0x40904000
HSLOT_C = 0x40905000
HSLOT_10 = 0x40906000
PDEL = 0x40907000
SLOT_14C = 0x40908000


def fb(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells; a ("h", value) cell is a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def generate(read):
    """Write the fixtures."""
    write("0064CB44_prop_actor_helpers.json", prop_actor_vectors(read))
    write("0064CD94_toggle_prop_lifecycle.json", toggle_lifecycle_vectors(read))
    write("0064CE20_toggle_prop_steps_draws.json", toggle_step_draw_vectors(read))
    write("0064CFC0_toggle_prop_resources.json", toggle_resource_vectors(read))
    write("0064D3C8_ambient_fade_holders.json", fade_holder_vectors(read))
    write("0064D724_stage_resource_slots.json", resource_slot_vectors(read))


def vtable(address, slots, size=0x200):
    """A vtable region with (byte offset: target) slots."""
    return (address, blob(size, dict(slots), 0x3C))


# ----------------------------------------------------------------------------------------------------------------------
# The prop actor.

DRAW_STUBS = [Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
              Stub(0x831758, regs=("ecx",)), Stub(0x82DBAC), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x82DAB0), Stub(0x82DA80)]


def prop_actor_vectors(read):
    """0x0064CB44, 0x0064CBB4, 0x0064CC10, 0x0064CC4C, 0x0064CD10 and 0x0064CD74."""
    vectors = []

    # The release.
    stubs = [Stub(0x73D160, regs=("ecx",)), Stub(0x7127B0, regs=("ecx",)), Stub(0x718048, args=1), Stub(0x717D48), Stub(0x717ED8, args=1)]
    for a in (0, HELD):
        for b in (0, HELD2):
            for c in (0, HELD, 0xFFFFFFFF):
                if c == 0xFFFFFFFF and (a, b) != (HELD, HELD2):
                    continue
                for index in (0, 5, 0xFFFFFFFF):
                    if index and (a, b, c) not in ((HELD, HELD2, HELD), (0, 0, 0)):
                        continue
                    obj = blob(0x200, {0x1CC: a, 0xB0: b, 0x1C8: c}, 0x5A)
                    vectors.append(scenario(read, 0x64CB44, 109, [(OBJ, obj), (0xA9C4F4, blob(4, {0: index}, 0x5B))], stubs, ecx=OBJ))

    # The proximity check.
    def near(radius, distance, player, level, mine, flags=0):
        obj = blob(0x100, {0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0)}, 0x5C)
        who = blob(0x400, {0x3F0: level, 0x38: fb(4.0)}, 0x5D)
        regions = [(OBJ, obj), (PLAYER, who), (0xA9C4F4, blob(4, {0: 2}, 0x5E)), (0xAAFCA0, blob(4, {0: mine}, 0x5F))]
        stubs = [Stub(0x68D5A8, args=1, ret=[PLAYER if player else 0]), Stub(0x78EA50, args=2, st0=True, ret=[distance])]
        return scenario(read, 0x64CBB4, 90, regions, stubs, ecx=OBJ, stack=[radius], registers=dict(FPU), player=[PLAYER if player else 0],
                        distance=[distance])

    vectors.append(near(fb(10.0), fb(1.0), False, 7, 7))
    for level, mine in ((7, 7), (7, 8), (0, 0), (0xFFFFFFFF, 0xFFFFFFFF), (1, 0)):
        for radius, distance in ((10.0, 99.0), (10.0, 100.0), (10.0, 101.0), (0.0, 0.0), (0.0, 1e-3), (-10.0, 99.0), (-10.0, 100.0), (3.0, -1.0),
                                 (float("inf"), 1e30), (float("inf"), float("inf")), (float("nan"), 1.0), (10.0, float("nan")), (1e20, 1e30), (1e19, 1e38)):
            if (level, mine) != (7, 7) and (radius, distance) not in ((10.0, 99.0), (0.0, 0.0)):
                continue
            vectors.append(near(fb(radius), fb(distance), True, level, mine))

    # The mark.
    for slot in (0, 3, 0xFFFFFFFF):
        for player in (0, PLAYER):
            for flags in (0, 0x20000, 0xFFFFFFFF, 0x1234):
                if player == 0 and flags:
                    continue
                regions = [(OBJ, blob(0x200, {0x1D8: 0x77}, 0x5A)), (PLAYER, blob(0x400, {0x30: flags}, 0x5B))]
                stubs = [Stub(0x68D5A8, args=1, ret=[player]), Stub(0x6854A8, regs=("ecx",), args=1, pop=4)]
                vectors.append(scenario(read, 0x64CC10, 58, regions, stubs, ecx=OBJ, stack=[slot], player=[player]))

    # The draw.
    def draw(state, distance=None, verdict=1, camera=CAMERA, scene_models=PARTS):
        obj = blob(0x200, {0: VT, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x60: 0x1234, 0xC0: state, 0xC8: 0x2468}, 0x5A)
        regions = [(OBJ, obj), vtable(VT, {0x24: GATE}), (0xA8F430, blob(8, {0: LIST, 4: SCENE}, 0x5B)), (0xA48A54, blob(4, {0: camera}, 0x5C)),
                   (CAMERA, blob(0x200, {0x178: fb(5.0)}, 0x5D)), (SCENE, blob(0x440, {0x42C: PARTS, 0x430: MOTION}, 0x5E)),
                   (PARTS, blob(0x100, {8: 0x70000008, 0xC8: 0x700000C8}, 0x5F)), (MOTION, blob(0x40, {0x2C: 0x7100002C}, 0x6A)),
                   image(read, 0x936584, 4)]
        stubs = [Stub(0x78EA50, args=2, st0=True, ret=[distance if distance is not None else 0]), Stub(GATE, regs=("ecx",), args=2, pop=8, ret=[verdict])] + DRAW_STUBS
        return scenario(read, 0x64CC4C, 194, regions, stubs, ecx=OBJ, registers=dict(FPU), distance=[distance if distance is not None else 0],
                        **{f"call_{GATE:08X}".lower(): [verdict]})

    for distance in (0.0, 159999.98, 160000.0, 160000.02, 1e30, float("inf"), float("nan"), -1.0, 1e-30):
        vectors.append(draw(0xE, fb(distance)))
    for state in (0, 1, 0xD, 0xF, 0xFFFFFFFF, 0x8000000E):
        for verdict in (0, 1, 0x80000000, 0xFF00):
            vectors.append(draw(state, verdict=verdict))

    # The slot selection.
    for identifier in (0, 1, 0x7F, 0xFE, 0xFF, 0x100, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFF00, 0x1234):
        for mode in (0, 1, 0xFFFFFFFF):
            if mode and identifier not in (0, 0xFF, 0x100, 0xFFFFFFFF):
                continue
            obj = blob(0x200, {0x88: identifier, 0x84: 0x5A5A1234, 0x1D0: 0x77}, 0x5A)
            vectors.append(scenario(read, 0x64CD10, 97, [(OBJ, obj)], [Stub(0x807AC0, ret=[mode]), Stub(0x61CDB0, args=3)], ecx=OBJ, mode=[mode]))

    # The tuning reset.
    vectors.append(scenario(read, 0x64CD74, 31, [(0xA8F528, blob(0x10, {}, 0x5A))]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The toggle prop.

def toggle_lifecycle_vectors(read):
    """0x0064CD94, 0x0064CDB8, 0x0064D080, 0x0064D0FC and 0x0064D210."""
    vectors = []
    destroy_stubs = [Stub(0x5C2F74, args=1), Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x65FDA0, regs=("ecx",))]
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x64CD94, 33, [(OBJ, blob(0x200, {0: 0xDEADBEEF}, 0x5A))], destroy_stubs, ecx=OBJ, stack=[flags]))
    vectors.append(scenario(read, 0x64CDB8, 102, [(OBJ, blob(0x200, {0: 0xDEADBEEF}, 0x5B))], destroy_stubs, ecx=OBJ))

    construct_stubs = [Stub(0x65FE18, regs=("ecx",), args=2, pop=8), Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[0x40280000]),
                       Stub(0x7B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 0x2C)]), Stub(0x7B4F54, regs=("ecx",))]

    def construct_world(choice, set_pointer, word=0x1234, flags=0x11111111):
        obj = blob(0x200, {0x88: choice, 0x30: flags, 0x98: 0x55, 0xC0: 0x66, 0xBC: 0x77, 0xC4: 0x88, 0: 0xDEADBEEF, 4: 0xCAFE}, 0x5A)
        obj = obj[:8] + struct.pack("<H", word) + obj[10:]
        cells = {0: 0x40101000, 4: 0x40102000, 8: 0x40103000, 0xC: 0x40104000, 0x14: set_pointer}
        return [(OBJ, obj), (0xA8F568, blob(0x20, cells, 0x5B)), image(read, 0x936600, 0x40), image(read, 0x9C7350, 0x40),
                (0xACA350, blob(4, {0: 0x40C00000}, 0x5C))]

    for choice in (0, 1, 2, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE):
        for set_pointer in (SET, 0):
            for word in (0x1234, 0xFFFE, 0xFFFF, 0):
                if word != 0x1234 and choice not in (0, 1):
                    continue
                world = construct_world(choice, set_pointer, word)
                vectors.append(scenario(read, 0x64D0FC, 276, world, construct_stubs, ecx=OBJ, stack=[0x5A5A1234, 0x7C7C7C7C], model_entry=[0x40280000]))

    # The factory (the constructor runs for real behind it).
    for allocation in (0, OBJ):
        for set_pointer in (SET, 0):
            world = construct_world(1, set_pointer)
            stubs = [Stub(0x5CABA4, args=1, ret=[allocation])] + construct_stubs
            vectors.append(scenario(read, 0x64D080, 124, world, stubs, stack=[0x6B6B6B6B], allocations=[allocation], model_entry=[0x40280000]))

    vectors.append(scenario(read, 0x64D210, 31, [(0xA8F55C, blob(0x10, {}, 0x5A))]))
    return vectors


PLAYER_STUBS = [Stub(HSLOT_4, regs=("ecx",), args=2, pop=8), Stub(HSLOT_C, regs=("ecx",), args=1, pop=4), Stub(HSLOT_10, regs=("ecx",)),
                Stub(0x835F78, regs=("ecx",)), Stub(0x83603C)]


DRAW_BASE = [Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
             Stub(0x830DF8, regs=("ecx", "edx")), Stub(0x831758, regs=("ecx",)), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82DA80)]


def toggle_draw_world(read, choice=0, model=MODEL, held=HELD, counter=0.0, flags=0x20, overlay=OVERLAY, word=0x2468, held2=HELD2, spare=0x77):
    """An object with its model records, held player object, texture list and word."""
    obj = blob(0x200, {0: VT, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x60: 0x1234, 0x88: choice, 0xBC: model, 0xC0: fb(counter), 0xC4: held}, 0x5A)
    regions = [(OBJ, obj), vtable(VT, {0x24: GATE}), (HELD, blob(0x40, {0: HVT}, 0x5B)), (HELD2, blob(0x40, {0: HVT}, 0x5B)),
               vtable(HVT, {4: HSLOT_4, 0xC: HSLOT_C, 0x10: HSLOT_10}), (MODEL, blob(0x80, {0: flags, 0x2C: overlay}, 0x5C)),
               (0xA8F570, blob(0x20, {4: word, 8: LIST}, 0x5D)), image(read, 0x936600, 0x100), image(read, 0x93661C, 4)]
    return regions


def toggle_step_draw_vectors(read):
    """0x0064CE20, 0x0064CE54, 0x0064CE74 and 0x0064CE98."""
    vectors = []
    for held in (0, HELD):
        for counter in (0.0, 0.1, -0.2, 3.5, 1e30, -1e30, float("nan"), float("inf"), 1e-30, 16777216.0):
            if held == 0 and counter not in (0.0, 3.5, float("nan")):
                continue
            obj = blob(0x200, {0xB4: held, 0xC0: fb(counter)}, 0x5A)
            region = [(OBJ, obj), image(read, 0x93661C, 4)]
            vectors.append(scenario(read, 0x64CE20, 51, region, [Stub(0x61CDB0, regs=("ecx",)), Stub(0x6946A8, args=2)], ecx=OBJ, registers=dict(FPU)))
    for counter in (0.0, 0.1, -0.2, 3.5, 1e30, float("nan"), float("-inf"), 16777216.0):
        obj = blob(0x200, {0xC0: fb(counter)}, 0x5B)
        vectors.append(scenario(read, 0x64CE54, 30, [(OBJ, obj), image(read, 0x93661C, 4)], [Stub(0x65FDF0, regs=("ecx",))], ecx=OBJ, registers=dict(FPU)))

    # The gated draw runs the draw for real when the gate accepts.
    for verdict in (0, 1, 0x80000000, 0xFF):
        stubs = [Stub(GATE, regs=("ecx",), args=2, pop=8, ret=[verdict])] + DRAW_BASE + PLAYER_STUBS
        vectors.append(scenario(read, 0x64CE74, 33, toggle_draw_world(read), stubs, ecx=OBJ, registers=dict(FPU),
                                **{f"call_{GATE:08X}".lower(): [verdict]}))

    # The draw.
    def draw(regions, extra_stubs=(), **extra):
        stubs = DRAW_BASE + list(extra_stubs)
        return scenario(read, 0x64CE98, 293, regions, stubs, ecx=OBJ, registers=dict(FPU), **extra)

    def player_stubs(held_stores=(), prepare_stores=()):
        return [Stub(HSLOT_4, regs=("ecx",), args=2, pop=8, stores=held_stores), Stub(HSLOT_C, regs=("ecx",), args=1, pop=4),
                Stub(HSLOT_10, regs=("ecx",)), Stub(0x835F78, regs=("ecx",), stores=prepare_stores), Stub(0x83603C)]

    vectors.append(draw(toggle_draw_world(read, model=0), player_stubs()))
    for choice in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE, 0x40):
        for counter in (0.0, 3.7, -3.7):
            if choice != 0 and counter != 3.7:
                continue
            vectors.append(draw(toggle_draw_world(read, choice=choice, counter=counter), player_stubs()))
    for counter in (65535.9, 65536.0, 32767.5, 32768.0, 40000.5, -32768.5, -40000.5, 1e10, -1e10, 2147483648.0, -2147483648.0, -2147483904.0,
                    float("nan"), float("inf"), 123456.75):
        vectors.append(draw(toggle_draw_world(read, counter=counter), player_stubs()))
    for flags in (0, 0x20, 0x1F, 0xFFFFFFDF, 0xFFFFFFFF):
        vectors.append(draw(toggle_draw_world(read, flags=flags), player_stubs()))
    for word in (0, 1, 0xFFFF, 0x12345678):
        vectors.append(draw(toggle_draw_world(read, word=word), player_stubs()))
    vectors.append(draw(toggle_draw_world(read, overlay=0), player_stubs()))
    vectors.append(draw(toggle_draw_world(read, held=0), player_stubs()))
    vectors.append(draw(toggle_draw_world(read, choice=1, held=0), player_stubs()))
    # The first held call clears the held pointer; the preparation swaps it for a second player object.
    vectors.append(draw(toggle_draw_world(read), player_stubs(held_stores=[(OBJ + 0xC4, 0)]), stores={"40904000": [[OBJ + 0xC4, 0]]}))
    vectors.append(draw(toggle_draw_world(read), player_stubs(prepare_stores=[(OBJ + 0xC4, HELD2)]), stores={"00835f78": [[OBJ + 0xC4, HELD2]]}))
    return vectors


def toggle_resource_vectors(read):
    """0x0064CFC0, 0x0064D010 and 0x0064D230."""
    vectors = []

    # The reinitialization.
    for choice in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE, 0x7FFFFFFF, 0x80000000, 0x80000001, 0x40, 0x1234567):
        obj = blob(0x200, {0x88: choice, 0xBC: 0x77}, 0x5A)
        regions = [(OBJ, obj), (0xA8F57C, blob(4, {0: SET}, 0x5B)), image(read, 0x936600, 0x40)]
        stubs = [Stub(0x65FEEC, regs=("ecx",)), Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[0x40280000]), Stub(0x61CDB0, args=2)]
        vectors.append(scenario(read, 0x64CFC0, 80, regions, stubs, ecx=OBJ, model_entry=[0x40280000]))

    # The release of the shared resources.
    for first in (0, PLAYER0):
        for second in (0, PLAYER1):
            for texture in (0, LIST):
                for model_set in (0, SET):
                    regions = [(0xA8F568, blob(0x18, {0: first, 4: second, 8: 0x4444, 0x10: texture, 0x14: model_set}, 0x5A)),
                               (PLAYER0, blob(0x40, {0: PVT}, 0x5B)), (PLAYER1, blob(0x40, {0: PVT}, 0x5B)), vtable(PVT, {0: PDEL}), (LIST, blob(0x20, {}, 0x5C))]
                    stubs = [Stub(PDEL, regs=("ecx",), args=1, pop=4), Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1), Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
                    vectors.append(scenario(read, 0x64D010, 111, regions, stubs))

    # The loader.
    for mode in (0x16, 0x17, 0x18, 0x1C, 0x1D, 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0, 0xFFFFFFFF, 0x80000017, 0x7FFFFFFF):
        for allocation in (SET, 0):
            if allocation == 0 and mode not in (0x17, 0x1E):
                continue
            regions = [(0xA8F568, blob(0x20, {0: 0x1111, 4: 0x2222, 8: 0x3333, 0xC: 0x4444, 0x10: 0x5555, 0x14: 0x6666}, 0x5A)),
                       (ENTRY0, blob(0x40, {0x2C: 0x7000000C}, 0x5B)), (ENTRY1, blob(0x40, {0x2C: 0x7100000C}, 0x5C))]
            stubs = [Stub(0x807AC0, ret=[mode & 0xFFFFFFFF]), Stub(0x8581C5, args=1, ret=[allocation]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=20),
                     Stub(0x8009DC, args=1, ret=[LIST]), Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[ENTRY1, ENTRY0]),
                     Stub(0x66F3D4, args=3, ret=[PLAYER1, PLAYER0])]
            vectors.append(scenario(read, 0x64D230, 407, regions, stubs, mode=[mode & 0xFFFFFFFF], allocations=[allocation], texture_list=[LIST],
                                    model_entry=[ENTRY1, ENTRY0], entry_player=[PLAYER1, PLAYER0]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The ambient fade holders.

HOLDERS = [(0x64D3C8, 0x64D3EC), (0x64D474, 0x64D498), (0x64D520, 0x64D544), (0x64D5CC, 0x64D5F0), (0x64D678, 0x64D69C)]


def fade_holder_vectors(read):
    """The five deleting destructors and destructors, the step, the placement update, the lock request and the range test."""
    vectors = []
    stubs = [Stub(0x5C2F74, args=1), Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x6111BC, regs=("ecx",)), Stub(0x770660, regs=("ecx",))]
    for deleting, plain in HOLDERS:
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(scenario(read, deleting, 33, [(OBJ, blob(0x400, {0: 0xDEADBEEF}, 0x5A))], stubs, ecx=OBJ, stack=[flags]))
        vectors.append(scenario(read, plain, 135, [(OBJ, blob(0x400, {0: 0xDEADBEEF}, 0x5B))], stubs, ecx=OBJ))

    # The step.
    vectors.append(scenario(read, 0x64D824, 26, [(OBJ, blob(0x400, {0: VT}, 0x5A)), vtable(VT, {0x148: SLOT}, 0x300)],
                            [Stub(0x61132C, regs=("ecx",)), Stub(SLOT, regs=("ecx",))], ecx=OBJ))

    # The placement update.
    def update(verdict, contains, visible):
        obj = blob(0x400, {0: VT, 0x33C: 0x1111, 0x340: 0x2222, 0x36C: 0x77, 0x348: MVT}, 0x5A)
        regions = [(OBJ, obj), vtable(VT, {0x24: GATE, 0x14C: SLOT_14C}, 0x300), vtable(MVT, {0x18: MSLOT_18, 0x1C: MSLOT_1C}, 0x40)]
        stubs = [Stub(GATE, regs=("ecx",), args=2, pop=8, ret=[verdict]), Stub(0x6113A0, regs=("ecx",), args=1, pop=4, ret=[contains]),
                 Stub(0x611374, regs=("ecx",), ret=[visible]), Stub(SLOT_14C, regs=("ecx",)), Stub(MSLOT_18, regs=("ecx",)), Stub(MSLOT_1C, regs=("ecx",))]
        return scenario(read, 0x64D840, 133, regions, stubs, ecx=OBJ, contains=[contains], visible=[visible], **{f"call_{GATE:08X}".lower(): [verdict]})

    for verdict in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(update(verdict, 1, 1))
    for contains in (0, 1, 2, 0x100000001 & 0xFFFFFFFF, 0xFFFFFFFF):
        for visible in (0, 1, 2, 0xFFFFFFFF):
            if contains != 1 and visible != 1:
                continue
            vectors.append(update(1, contains, visible))

    # The lock request.
    for word in (0, 1, 0xFFFF, 0x8000, 0x10000, 0xFFFF0000):
        for verdict in (0, 1, 0x100, 0xFFFFFFFF):
            if word not in (0, 1) and verdict != 1:
                continue
            obj = blob(0x400, {0x36C: verdict}, 0x5A)
            obj = obj[:0x32E] + struct.pack("<H", word & 0xFFFF) + obj[0x330:]
            vectors.append(scenario(read, 0x64D8C8, 33, [(OBJ, obj)], [Stub(0x6946A8, args=2)], ecx=OBJ))

    # The range flag.
    for value in (1.0, 1e-30, 0.0, -0.0, -1.0, float("nan"), float("inf"), float("-inf")):
        obj = blob(0x400, {0x68: fb(value), 0x368: 0x77, 0x84: 0x11111111, 0x88: 0x22222222, 0x8C: 0x33333333}, 0x5A)
        vectors.append(scenario(read, 0x64D8EC, 139, [(OBJ, obj), image(read, 0x93680C, 4)],
                                [Stub(0x61CDB0, args=2), Stub(0x83DDC4, args=1, deref=[((0, None, 0x30), 12)])], ecx=OBJ, registers=dict(FPU)))

    # The range test.
    for radius, distance in ((100.0, 99.0), (100.0, 100.0), (100.0, 101.0), (0.0, 0.0), (float("nan"), 1.0), (1.0, float("nan")), (-1.0, 0.0),
                             (float("inf"), 1e30), (float("inf"), float("inf")), (1e30, float("inf")), (0.0, -1.0)):
        regions = [(OBJ, blob(0x400, {0x344: fb(radius), 0x38: fb(1.0)}, 0x5A)), (OTHER, blob(0x100, {0x38: fb(2.0)}, 0x5B))]
        vectors.append(scenario(read, 0x64D978, 49, regions, [Stub(0x78EA2C, args=2, st0=True, ret=[fb(distance)])], ecx=OBJ, stack=[OTHER, 0x5A5A5A5A],
                                registers=dict(FPU), distance=[fb(distance)]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The stage resource slots.

def resource_slot_vectors(read):
    """0x0064D724, 0x0064D7A4, 0x0064D770 and 0x0064D7F0."""
    vectors = []
    # The releases: (entry, list global, flag global, set global).
    for entry, list_global, flag_global, set_global in ((0x64D724, 0xA8F600, 0xA8F5FC, 0xA8F604), (0x64D7A4, 0xA8F5D8, 0xA8F5D4, 0xA8F5DC)):
        for texture in (0, LIST):
            for flag in (0, 1, 0xFFFFFFFF):
                for model_set in (0, SET):
                    if texture == 0 and flag != 1:
                        continue
                    cells = {list_global - 0xA8F5C0: texture, flag_global - 0xA8F5C0: flag, set_global - 0xA8F5C0: model_set}
                    stubs = [Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1), Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
                    vectors.append(scenario(read, entry, 76, [(0xA8F5C0, blob(0x60, cells, 0x5A))], stubs))

    # The refreshes: (entry, slot global, last global, mode).
    for entry, slot_global, last_global, mode in ((0x64D770, 0xA8F5F4, 0xA8F5F0, 3), (0x64D7F0, 0xA8F5CC, 0xA8F5C8, 2)):
        for flag in (0, 1, 0xFFFFFFFF, 0x100):
            for slot in (0, 0x40300000):
                for current, last in ((5, 5), (5, 6), (0, 0), (0xFFFFFFFF, 0), (0, 0xFFFFFFFF)):
                    if (flag != 0 or slot == 0) and (current, last) != (5, 6):
                        continue
                    cells = {slot_global - 0xA8F5C0: slot, last_global - 0xA8F5C0: last}
                    regions = [(0xA8F5C0, blob(0x60, cells, 0x5A)), (0xA9C4EC, blob(4, {0: current}, 0x5B))]
                    vectors.append(scenario(read, entry, 52, regions, [Stub(0x81A2B0, args=4)], stack=[0x1111, flag]))
    return vectors
