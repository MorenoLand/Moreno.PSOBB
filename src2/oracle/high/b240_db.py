"""Batch 240, tag db: 0x006807E0..0x00681D18, the Estlla (vtable 0xB38418), Farlla (0xB38508) and Golla (0xB38620) photon blast objects: the Estlla trail effect, draws, model loaders and tuning,
the Farlla and Golla deleting destructors, model releases and per-frame steps.

Callees outside the range are logging stubs (the destructors run 0x00680B08 and 0x00681444 for real from the deleting destructors). A stub can write a dword into the object ("stores") so the step's
re-reads of the frame counter are exercised; the C# host replays the same writes from the vector's "stores" map. The x87 control word is the 53-bit one the original runs with, and every float vector stays
on quiet NaNs. The position records the steps build on the stack stay zero when the entity is missing (the stack of the harness is zeroed), which the port models with zeros.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
ENT = 0x40210000
GAME = 0x40230000
SCENE = 0x40240000
RECORD = 0x40250000
COLL = 0x40270000
TARGETS = [0x40280000 + 0x100 * k for k in range(16)]
TARGET_NODE = 0x40290000
VTABLE_TEXT = 0x40220000
MODEL_ESTLLA = 0x40260000
EFFECT = 0x402A0000
ALLOC = 0x402B0000

GLOBALS = 0xA904C0
MODEL_E = 0xA904CC
MODEL_F = 0xA904E0
MODEL_G = 0xA904F4
TARGET_TABLE = 0xAAD6E0
RENDER = 0xAF034C
SAVE = 0xAAB500
GAME_GLOBAL = 0xA9049C

IMAGE = {}


def image(address, length=4):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def const(address, length=4):
    """A region holding the image's bytes at a real address."""
    return (address, image(address, length))


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's non-zero return list is kept for the replay."""
    for stub in stubs:
        if any(stub.ret):
            extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
        if stub.stores:
            extra.setdefault("stores", {})["%08X" % stub.ident] = [[a, v & 0xFFFFFFFF] for a, v in stub.stores]
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("006807E0_estlla_blast.json", estlla_vectors())
    write("00680AE4_farlla_blast.json", farlla_vectors())
    write("00681420_golla_blast.json", golla_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# Stubs shared by the objects.

def draw_stubs():
    """The callees of the Estlla and Farlla draws."""
    return [Stub(0x0052DDAC, regs=("ecx",), args=2, pop=8), Stub(0x0082DBAC), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0),
            Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0067D5E0, regs=("ecx",)),
            Stub(0x0082FA9C), Stub(0x0082D6FC, args=2), Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x007AA668, regs=("ecx",)),
            Stub(0x0082FAAC), Stub(0x0067CCC8, regs=("ecx",)), Stub(0x0082DA80), Stub(0x0082DAB0)]


def destroy_stubs():
    """The callees of the blast destructors (the slot 13 function sits at 0x0067CB70 in the image)."""
    return [Stub(0x0067CB70, regs=("ecx",)), Stub(0x0067CC20, regs=("ecx",)), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)),
            Stub(0x0067C61C, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def render_regions(seed):
    """The render words the draw saves and the save cells."""
    return [(RENDER, blob(0x34, {k * 4: 0x11110000 * (seed + 1) + k for k in range(13)})), (SAVE, blob(0x20, {k * 4: 0x22220000 + seed + k for k in range(8)}))]


# ----------------------------------------------------------------------------------------------------------------------
# Estlla.

def estlla_object(cells=None):
    """The Estlla object body."""
    base = {0x17C: ("h", 0x0123), 0x150: 0x5A5A0150, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x4000, 0x24: 0x40300000, 0x14C: ("h", 0xFF85), 0x19C: 1, 0x180: 0.5, 0x184: 0.25, 0x188: 0.75, 0x18C: 1.0}
    base.update(cells or {})
    return (OBJ, blob(0x200, base))


def entity_region(angle=0x2000, x=7.5, y=8.5, z=-9.5):
    """An entity: position and angle."""
    return (ENT, blob(0x80, {0x38: x, 0x3C: y, 0x40: z, 0x60: angle}))


def trail_vector(entity, alloc, cells=None, direction=(1.0, 2.0, 3.0)):
    """0x006807E0."""
    stubs = [Stub(0x007B4D18, args=1, ret=ENT if entity else 0), Stub(0x0082D990, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")),
             Stub(0x0082EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, struct.pack("<3I", *[fb(v) for v in direction]))]),
             Stub(0x0082EB80, regs=("ecx",)), Stub(0x005CABA4, args=1, ret=alloc), Stub(0x00682D60, regs=("ecx",), args=3, pop=12, deref=[(0, 32)])]
    return run(0x006807E0, 277, [estlla_object(cells), entity_region()], stubs, ecx=OBJ, transformed=[fb(v) for v in direction])


def estlla_draw_vector(seed, cells=None, enable=1):
    """0x006808F8."""
    return run(0x006808F8, 314, [estlla_object({0x19C: enable, **(cells or {})}), (MODEL_E, dword(MODEL_ESTLLA)), *render_regions(seed)], draw_stubs(), ecx=OBJ)


def game_regions(model_cell):
    """The game state the loaders walk: GAME -> +0x42C scene -> +0x98 record -> +0x2C model, and +8 of the scene."""
    return [(GAME_GLOBAL, dword(GAME)), (GAME, blob(0x440, {0x42C: SCENE})), (SCENE, blob(0xA0, {0x08: 0x4C4C0008, 0x98: RECORD})), (RECORD, blob(0x40, {0x2C: 0x4D4D002C})), (model_cell, dword(0xDEADBEEF))]


def estlla_vectors():
    """0x006807E0..0x00680A54."""
    vectors = [
        trail_vector(True, ALLOC),
        trail_vector(False, ALLOC, {0x17C: ("h", 0xFFFF)}, direction=(-1.0, 0.0, 0.5)),
        trail_vector(True, 0, {0x150: 0}),
        trail_vector(False, 0),
        trail_vector(True, ALLOC, {0x38: 0.0, 0x3C: 0.0, 0x40: 0.0}, direction=(0.0, 0.0, 1.0)),
    ]
    vectors += [estlla_draw_vector(0), estlla_draw_vector(1, {0x14C: ("h", 0x007B), 0x38: -4.0, 0x60: 0xFFFF}), estlla_draw_vector(2, enable=0), estlla_draw_vector(3, {0x19C: 0x100}, enable=0x100)]
    vectors.append(run(0x00680A34, 31, [(GLOBALS, blob(0x14, {0: 0x11111111, 4: 0x22222222, 8: 0x33333333, 0xC: 0x44444444, 0x10: 0x55555555}))]))
    for alloc in (ALLOC, 0):
        stubs = [Stub(0x008581C5, args=1, ret=alloc), Stub(0x0052D584, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(0x00680A54, 141, game_regions(MODEL_E), stubs))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# Farlla.

def farlla_object(cells=None):
    """The Farlla object body."""
    base = {0x17C: ("h", 0x0045), 0x150: 0x5A5A0150, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x4000, 0x24: 0x40300000, 0x14C: ("h", 0xFF85), 0x1A0: 1, 0x180: 0.5, 0x184: 0.25, 0x188: 0.75, 0x18C: 1.0,
            0xB8: ("h", 0), 0x194: ("h", 0x1234), 0x1A4: 0, 0xA4: COLL}
    base.update(cells or {})
    return (OBJ, blob(0x200, base))


def farlla_draw_vector(seed, cells=None, enable=1):
    """0x00681240."""
    return run(0x00681240, 314, [farlla_object({0x1A0: enable, **(cells or {})}), (MODEL_F, dword(MODEL_ESTLLA)), *render_regions(seed)], draw_stubs(), ecx=OBJ)


def step_stubs(entity=True, alloc=ALLOC, stores=None, targets=False):
    """The callees of the Farlla step; stores maps a callee address to the dwords it writes."""
    stores = stores or {}

    def stub(ident, **kwargs):
        return Stub(ident, stores=stores.get(ident, ()), **kwargs)

    return [stub(0x007B4D18, args=1, ret=ENT if entity else 0), stub(0x005CABA4, args=1, ret=alloc), stub(0x0068327C, regs=("ecx",), args=4, pop=16, deref=[(2, 12)]),
            stub(0x0067C75C, regs=("ecx",), args=1, pop=4), stub(0x0067D660, regs=("ecx",), args=1, pop=4), stub(0x0067C7D8, regs=("ecx",)), stub(0x007AA094, regs=("ecx",)),
            stub(0x0067CC34, regs=("ecx",)), stub(0x0050B510, args=2, deref=[(0, 12)]), stub(0x007B51C4), stub(0x007B8980, regs=("ecx",)), stub(0x0067D488, args=4), stub(0x008144B0, args=5)]


def target_regions(slots):
    """The target table (the listed indices point at nodes with a word at +0x1C) and the nodes."""
    table = bytearray(64)
    regions = []
    for index in slots:
        struct.pack_into("<I", table, index * 4, TARGET_NODE + 0x40 * index)
        regions.append((TARGET_NODE + 0x40 * index, blob(0x40, {0x1C: ("h", 0x1000 + index)})))
    return [(TARGET_TABLE, bytes(table))] + regions


def farlla_step_vector(frame, cells=None, entity=True, alloc=ALLOC, flags=0x100000, slots=(0, 3, 15), stores=None, entity_cells=None):
    """0x00680EFC with the frame counter at frame - 1 so that the step reaches frame."""
    body = {0x1A4: (frame - 1) & 0xFFFFFFFF}
    body.update(cells or {})
    entity_body = entity_region(**(entity_cells or {}))
    regions = [farlla_object(body), entity_body, (COLL, blob(0x40, {0x18: flags})), const(0x93C108, 0x28), *target_regions(slots)]
    return run(0x00680EFC, 833, regions, step_stubs(entity, alloc, stores), ecx=OBJ)


def farlla_vectors():
    """0x00680AE4..0x00681444."""
    vectors = []
    destroy_regions = [(OBJ, blob(0x40)), const(0xB3853C, 4)]
    for flags in (0, 1, 3, 0xFFFFFFFE):
        vectors.append(run(0x00680AE4, 33, destroy_regions, destroy_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x00680B08, 118, destroy_regions, destroy_stubs(), ecx=OBJ))
    for model in (EFFECT, 0):
        vectors.append(run(0x00680B80, 30, [(MODEL_F, dword(model))], [Stub(0x0044BBAC, regs=("ecx",), args=1, pop=4)]))
    vectors.append(run(0x0068137C, 31, [(GLOBALS + 0x14, blob(0x0C, {0: 0x11111111, 4: 0x22222222, 8: 0x33333333}))]))
    for alloc in (ALLOC, 0):
        stubs = [Stub(0x008581C5, args=1, ret=alloc), Stub(0x0052D584, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(0x0068139C, 132, game_regions(MODEL_F), stubs))
    vectors += [farlla_draw_vector(0), farlla_draw_vector(1, {0x14C: ("h", 0x007B), 0x38: -4.0, 0x60: 0xFFFF}), farlla_draw_vector(2, enable=0), farlla_draw_vector(3, {0x1A0: 0x100}, enable=0x100)]

    steps = [
        farlla_step_vector(1), farlla_step_vector(2, {0x14C: ("h", 0xFFF5), 0x194: ("h", 0x77), 0xB8: ("h", 0xFFFE), 0x1A0: 0}),
        # frame 50: the pulse effect on the first pass, never on later ones
        farlla_step_vector(0x32, {0x1A0: 0}), farlla_step_vector(0x32, {0x1A0: 0}, entity=False), farlla_step_vector(0x32, {0x1A0: 0}, alloc=0), farlla_step_vector(0x32, {0x1A0: 1}),
        farlla_step_vector(0x32, {0x1A0: 0}, entity_cells={"y": 0.0}),
        # frame 100: the next phase only when the word at +0xB8 is 1
        farlla_step_vector(0x64, {0xB8: ("h", 1)}), farlla_step_vector(0x64, {0xB8: ("h", 0)}), farlla_step_vector(0x64, {0xB8: ("h", 0xFFFF)}), farlla_step_vector(0x64, {0xB8: ("h", 2)}),
        # frames 130, 133, 135 and 138..: effects at the entity
        farlla_step_vector(130), farlla_step_vector(130, entity=False), farlla_step_vector(133), farlla_step_vector(133, entity=False), farlla_step_vector(135),
        farlla_step_vector(135, entity=False, entity_cells={"y": 100.0}), farlla_step_vector(130, entity_cells={"y": -50.5}), farlla_step_vector(131), farlla_step_vector(134), farlla_step_vector(136),
        # frame 140: the collider pass and the target marks
        farlla_step_vector(140), farlla_step_vector(140, flags=0), farlla_step_vector(140, flags=0x100000, slots=()), farlla_step_vector(140, flags=0xFFEFFFFF),
        farlla_step_vector(140, slots=tuple(range(16))), farlla_step_vector(139), farlla_step_vector(141),
        # the fade after frame 138
        farlla_step_vector(138, {0x184: 0.5}), farlla_step_vector(139, {0x184: 0.5}), farlla_step_vector(139, {0x184: -0.5}), farlla_step_vector(139, {0x184: -1.0}),
        farlla_step_vector(139, {0x184: -1.5}), farlla_step_vector(139, {0x184: -0.99}), farlla_step_vector(150, {0x184: NAN}), farlla_step_vector(150, {0x184: 123456.789}),
        farlla_step_vector(200, {0x184: 1.0e-20}), farlla_step_vector(137, {0x184: 0.5}), farlla_step_vector(0x7FFFFFFF - 0, {0x184: 0.5, 0x1A0: 0}),
        # the counter wraps: an unsigned counter of 0xFFFFFFFF becomes 0, one of 0x7FFFFFFF becomes a negative frame
        farlla_step_vector(0, {0x184: 0.5}), farlla_step_vector(0x80000000, {0x184: 0.5}),
        # the event
        farlla_step_vector(5, {0x1A0: 1}), farlla_step_vector(5, {0x1A0: 0}), farlla_step_vector(5, {0x1A0: 0x80000000}),
        # a callee that rewrites the counter changes which frame the later compares see
        farlla_step_vector(140, stores={0x007B8980: [(OBJ + 0x1A4, 130)]}),
        farlla_step_vector(140, stores={0x007B8980: [(OBJ + 0x1A4, 139)]}, cells={0x184: 0.5}),
        farlla_step_vector(130, stores={0x007B4D18: [(OBJ + 0x1A4, 135)]}),
        farlla_step_vector(20, stores={0x007AA094: [(OBJ + 0x1A4, 133)]}),
        farlla_step_vector(20, stores={0x0067CC34: [(OBJ + 0x1A4, 140)]}),
        farlla_step_vector(0x32, {0x1A0: 0}, stores={0x0068327C: [(OBJ + 0x1A4, 0x64)]}),
        farlla_step_vector(0x32, {0x1A0: 0, 0xB8: ("h", 1)}, stores={0x0068327C: [(OBJ + 0x1A4, 0x64)], 0x0067C75C: [(OBJ + 0xB8, 1)]}),
        farlla_step_vector(0x64, {0xB8: ("h", 1)}, stores={0x0067D660: [(OBJ + 0xB8, 7)]}),
        farlla_step_vector(0x64, {0xB8: ("h", 1)}, stores={0x0067C75C: [(OBJ + 0x1A4, 0x64)]}),
        farlla_step_vector(0x64, {0xB8: ("h", 3)}, stores={0x0067C7D8: [(OBJ + 0x1A4, 138)]}, ),
    ]
    vectors += steps
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# Golla.

def golla_object(cells=None):
    """The Golla object body."""
    base = {0x158: ("h", 0x0045), 0x150: 0x5A5A0150, 0x38: 1.5, 0x14C: ("h", 0xFF85), 0x148: TARGET_NODE, 0xB8: ("h", 0), 0x1B8: ("h", 0x1234), 0x1C4: 1, 0x1C8: 0,
            0x1AC: 0x11111111, 0x1B0: 0x22222222, 0x1B4: 0x33333333}
    base.update(cells or {})
    return (OBJ, blob(0x200, base))


def golla_step_vector(frame, cells=None, entity=True, alloc=ALLOC, stores=None, node_cells=None, entity_cells=None):
    """0x00681AC8 with the frame counter at frame - 1 so that the step reaches frame."""
    body = {0x1C8: (frame - 1) & 0xFFFFFFFF}
    body.update(cells or {})
    stores = stores or {}

    def stub(ident, **kwargs):
        return Stub(ident, stores=stores.get(ident, ()), **kwargs)

    stubs = [stub(0x007B4D18, args=1, ret=ENT if entity else 0), stub(0x005CABA4, args=1, ret=alloc), stub(0x00683398, regs=("ecx",), args=5, pop=20, deref=[(2, 12)]),
             stub(0x0067C75C, regs=("ecx",), args=1, pop=4), stub(0x0067D660, regs=("ecx",), args=1, pop=4), stub(0x0067C7D8, regs=("ecx",)), stub(0x007AA094, regs=("ecx",)),
             stub(0x0067CC34, regs=("ecx",)), stub(0x0050B510, args=2, deref=[(0, 12)]), stub(0x00681D18, regs=("ecx",)), stub(0x008144B0, args=5)]
    node = {0x44: 11.5, 0x48: -12.5, 0x4C: 13.75}
    node.update(node_cells or {})
    regions = [golla_object(body), entity_region(**(entity_cells or {})), (TARGET_NODE, blob(0x80, node)), const(0x93C214, 0x10)]
    return run(0x00681AC8, 592, regions, stubs, ecx=OBJ)


def golla_vectors():
    """0x00681420..0x00681AC8."""
    vectors = []
    destroy_regions = [(OBJ, blob(0x40)), const(0xB38654, 4)]
    for flags in (0, 1, 3, 0xFFFFFFFE):
        vectors.append(run(0x00681420, 33, destroy_regions, destroy_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x00681444, 118, destroy_regions, destroy_stubs(), ecx=OBJ))
    for model in (EFFECT, 0):
        vectors.append(run(0x006814BC, 30, [(MODEL_G, dword(model))], [Stub(0x0044BBAC, regs=("ecx",), args=1, pop=4)]))
    vectors += [
        golla_step_vector(1), golla_step_vector(2, {0x14C: ("h", 0xFFF5), 0x1B8: ("h", 0x77), 0xB8: ("h", 0xFFFE), 0x1C4: 0}),
        # frame 50: the first pass builds the ring, later passes fall through to the phase test
        golla_step_vector(0x32, {0x1C4: 0}), golla_step_vector(0x32, {0x1C4: 0}, entity=False), golla_step_vector(0x32, {0x1C4: 0}, alloc=0),
        golla_step_vector(0x32, {0x1C4: 0}, entity_cells={"y": 0.0}), golla_step_vector(0x32, {0x1C4: 0}, entity_cells={"y": -50.25}),
        golla_step_vector(0x32, {0x1C4: 1, 0xB8: ("h", 1)}), golla_step_vector(0x32, {0x1C4: 1, 0xB8: ("h", 0)}), golla_step_vector(0x32, {0x1C4: 7, 0xB8: ("h", 0xFFFF)}),
        golla_step_vector(0x32, {0x1C4: 0, 0xB8: ("h", 1)}),
        # frame 80: the target position is copied and played
        golla_step_vector(0x50), golla_step_vector(0x50, {0x1C4: 0}, node_cells={0x44: 0.0, 0x48: 0.0, 0x4C: 0.0}),
        # every sixth frame from 86 to 116 runs the periodic action
        *[golla_step_vector(frame) for frame in (0x56, 0x5C, 0x62, 0x68, 0x6E, 0x74, 0x55, 0x57, 0x5B, 0x75, 0x4F, 0x51, 100, 200)],
        golla_step_vector(0, {0x1C4: 0}), golla_step_vector(0x80000000), golla_step_vector(0xFFFFFFFF),
        # the event
        golla_step_vector(5, {0x1C4: 1}), golla_step_vector(5, {0x1C4: 0}), golla_step_vector(5, {0x1C4: 0x80000000}),
        # callees that rewrite the counter or the phase word
        golla_step_vector(0x32, {0x1C4: 0}, stores={0x00683398: [(OBJ + 0x1C8, 0x32)]}),
        golla_step_vector(0x32, {0x1C4: 0, 0xB8: ("h", 1)}, stores={0x00683398: [(OBJ + 0x1C8, 0x32)]}),
        golla_step_vector(0x32, {0x1C4: 0}, stores={0x00683398: [(OBJ + 0x1C8, 0x56)]}),
        golla_step_vector(0x4F, stores={0x00681D18: [(OBJ + 0x1C8, 0x56)]}),
        golla_step_vector(0x4F, stores={0x00681D18: [(OBJ + 0x1C8, 0x50)]}),
        golla_step_vector(0x4F, stores={0x0067CC34: [(OBJ + 0x1C8, 0x74)]}),
        golla_step_vector(0x32, {0x1C4: 1, 0xB8: ("h", 1)}, stores={0x0067C75C: [(OBJ + 0x1C8, 0x4F)], 0x0067D660: [(OBJ + 0xB8, 9)]}),
        golla_step_vector(0x32, {0x1C4: 1, 0xB8: ("h", 1)}, stores={0x0067D660: [(OBJ + 0x1C8, 0x56)]}),
    ]
    return vectors
