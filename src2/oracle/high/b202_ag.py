"""Batch 202, tag ag: 0x0063BF48..0x0063CE0C, the torabasami field objects.

The base object (vtable 0x00B2D7C0: factory 0x0063BFD4, constructor 0x0063C638, destructors, archive loader and release, draws, timer
and trigger steps, effect update), the functions of the derived object (vtable 0x00B2D940) and of the part object that sit in the range.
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
ARCH = 0x40400000
RECORD = 0x40401000
NODE = 0x40402000
EFFECT = 0x40410000
EFFECT_VT = 0x40411000
ATT = 0x40420000
PLAYER = 0x40430000
REACH = 0x40440000
TREE = [0x40500000 + 0x100 * k for k in range(4)]
PART_VT = 0x40510000
VT_A = 0xB2D7C0
VT_B = 0xB2D940
SWITCH_ID = 0x1234
EFFECT_SLOTS = {0x00: 0x0066F600, 0x08: 0x0066F700, 0x0C: 0x0066F800, 0x10: 0x0066F900}
PART_SLOTS = {0x50: 0x00640500, 0x54: 0x00640600}


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: value) cells; floats become single-precision bits, ("h", v) a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def word(value):
    """A word cell."""
    return ("h", value)


def image(read, address, size):
    """A region copied from the image."""
    return address, bytes(read(address, size))


# Every callee: ident -> (Stub keywords, return name or None).
DEFS = {
    0x5CABA4: (dict(args=1), "allocation"), 0x5C2F74: (dict(args=1), None),
    0x63A198: (dict(regs=("ecx",), args=1, pop=4), None), 0x63A148: (dict(regs=("ecx",)), None), 0x63B564: (dict(regs=("ecx",)), None),
    0x63DCD0: (dict(regs=("ecx",)), None), 0x77A1F4: (dict(regs=("ecx",)), None),
    0x7B9A88: (dict(regs=("ecx",), args=2, pop=8), None), 0x7B999C: (dict(args=1), None), 0x7B4F54: (dict(regs=("ecx",)), None),
    0x7B4E84: (dict(args=1), None), 0x7B9C8C: (dict(regs=("ecx",)), None), 0x8581C5: (dict(args=1), "allocation"),
    0x5B7A84: (dict(regs=("ecx",), args=5, pop=0x14), None), 0x4066A8: (dict(regs=("ecx",), args=1, pop=4), None),
    0x5B8610: (dict(regs=("ecx",), args=1, pop=4), "model"), 0x78E9B0: (dict(args=2), "node"), 0x66F3D4: (dict(args=3), "effect"),
    0x807AC0: (dict(), "area"), 0x770738: (dict(regs=("ecx",)), "attached"), 0x7706B0: (dict(regs=("ecx",), args=1, pop=4), None),
    0x6946A8: (dict(args=2), None), 0x7714CC: (dict(regs=("ecx",), args=2, pop=8), "target"), 0x68D5A8: (dict(args=1), "player"),
    0x685514: (dict(regs=("ecx",)), None), 0x7A9180: (dict(args=2, st0=True, deref=[(0, 12), (1, 12)]), "distance"),
    0x6937C8: (dict(regs=("ecx",), args=3, pop=0x10), None), 0x8144B0: (dict(args=5), None), 0x482A10: (dict(), "scene"),
    0x506798: (dict(args=1), "claim"), 0x7A94A0: (dict(args=1), None), 0x7A94B0: (dict(), None), 0x82D7B0: (dict(), None),
    0x82DA80: (dict(), None), 0x82D838: (dict(regs=("ecx",), deref=[("ecx", 12)]), None), 0x82D8BC: (dict(regs=("ecx", "edx")), None),
    0x830B74: (dict(regs=("ecx",), args=3, pop=0xC), None), 0x50212C: (dict(args=2), None), 0x5022DC: (dict(args=1), None),
    0x5022A0: (dict(), None), 0x829CC8: (dict(regs=("ecx",)), None), 0x8321D8: (dict(args=1), None), 0x82DBAC: (dict(), None),
    0x82DAB0: (dict(), None), 0x835F78: (dict(), None), 0x83603C: (dict(), None), 0x835068: (dict(), None), 0x835078: (dict(), None),
    0x835574: (dict(regs=("ecx", "edx"), args=1, pop=4), None), 0x83A308: (dict(args=1), None),
    0x7BA33C: (dict(regs=("ecx",), args=1, pop=4), None), 0x7BA468: (dict(regs=("ecx",), args=2, pop=8), "visible"),
    0x63B3B4: (dict(regs=("ecx",), args=2, pop=8), "virtual"), 0x63BE8C: (dict(regs=("ecx",)), "virtual"),
    0x66F600: (dict(regs=("ecx",), args=1, pop=4), None), 0x66F700: (dict(regs=("ecx",), args=2, pop=8), None),
    0x66F800: (dict(regs=("ecx",), args=1, pop=4), None), 0x66F900: (dict(regs=("ecx",)), None),
    0x640500: (dict(regs=("ecx",)), "virtual"), 0x640600: (dict(regs=("ecx",)), "virtual"),
}


def run(read, entry, size, regions, idents, ecx=0, edx=0, stack=(), **returns):
    """One vector: the regions, stubs for the idents (returns name the lists the named stubs return) and the extra values the test host replays."""
    extra = {}
    stubs = []
    for ident in idents:
        keywords, name = DEFS[ident]
        keywords = dict(keywords)
        if name is not None and name in returns:
            values = returns[name]
            values = list(values) if isinstance(values, (list, tuple)) else [values]
            keywords["ret"] = [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]
            extra[name] = keywords["ret"]
        stubs.append(Stub(ident, **keywords))
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the eight fixtures."""
    write("0063BF48_torabasami_derived.json", derived_vectors(read))
    write("0063BFD4_torabasami_construct.json", construct_vectors(read))
    write("0063C050_torabasami_archive.json", archive_vectors(read))
    write("0063C2BC_torabasami_draw.json", draw_vectors(read))
    timer, trigger, effects = step_vectors(read)
    write("0063C7F4_torabasami_timer.json", timer)
    write("0063C990_torabasami_trigger.json", trigger)
    write("0063CBE4_torabasami_effects.json", effects)
    write("0063CD20_torabasami_part.json", part_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------

def derived_vectors(read):
    """The level store, the deleting destructor and the three forwarders of the derived object."""
    vectors = []
    for rank in (0, 1, 2, 3, 4, 5, 0xFFFFFFFF, 0xFFFFFFF0, 0x7FFFFFFF, 0x80000000, 0x3FFFFFFF):
        for height in (0.0, 1.5, -2.0, -0.5, 5.0, 12.9, 27.3, 100.0, -100.0, 1e10, -1e10, NAN):
            regions = [(OBJ, blob(0x380, {0x70: height, 0x368: 0x13572468})), (0xA9CD68, dword(rank))]
            vectors.append(run(read, 0x63BF48, 140, regions, [], ecx=OBJ))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x63CCD8, 33, [(OBJ, blob(0x380, {0: VT_B}))], [0x63B564, 0x5C2F74], ecx=OBJ, stack=[flags]))
    world = [(OBJ, blob(0x380, {0: VT_B})), image(read, VT_B, 0x148)]
    for result in (0, 1, 0x12345678):
        vectors.append(run(read, 0x63CCAC, 15, world, [0x63B3B4], ecx=OBJ, stack=[0x1111, 0x2222], virtual=[result]))
        vectors.append(run(read, 0x63CCBC, 15, world, [0x63B3B4], ecx=OBJ, stack=[1, 2, 3, 4, 5, 6], virtual=[result]))
        vectors.append(run(read, 0x63CCCC, 9, world, [0x63BE8C], ecx=OBJ, virtual=[result]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def construct_world(read, obj, record_cells=None, parent=0x5A5A1234):
    """The object, the archive, its file record and the globals the constructor reads."""
    return [(OBJ, obj), image(read, VT_A, 0x28), (0xACA350, dword(parent)), (0x9C6844, dword(0x9C6844 + 5)),
            (0xA8F1D0, dword(ARCH)), (ARCH, blob(0x440, {0x42C: RECORD})),
            (RECORD, blob(0x20, record_cells or {8: 0x40880000, 0xC: 0x77}))]


def construct_vectors(read):
    """The factory, the constructor and the destructors."""
    vectors = []
    ctor_stubs = [0x63A198, 0x7BA33C, 0x77A1F4, 0x7B9A88, 0x7B999C, 0x7B4F54]
    for radius in (0.0, 50.0, -3.0, NAN):
        for budget in (0xFFFFFFE1, 0xFFFFFFE2, 5, 0x7FFFFFF0):
            for armed, flags in ((0xFFFFFFFF, 0), (1, 0x80000000)):
                obj = blob(0x380, {0x68: radius, 0x84: budget, 0x64: armed, 0x30: flags, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25})
                vectors.append(run(read, 0x63C638, 443, construct_world(read, obj), ctor_stubs, ecx=OBJ,
                                   stack=[0x5A5A5A5A, 0x6B6B6B6B]))
    for record in ({8: 0, 0xC: 0}, {8: 0xFFFFFFFF, 0xC: 0x80000000}):
        obj = blob(0x380, {0x68: 4.0, 0x84: 10, 0x64: 3})
        vectors.append(run(read, 0x63C638, 443, construct_world(read, obj, record), ctor_stubs, ecx=OBJ, stack=[0xAAAA0001, 0x6B6B6B6B]))
    for allocation in (0, OBJ):
        obj = blob(0x380, {0x68: 8.0, 0x84: 0x20, 0x64: 1})
        vectors.append(run(read, 0x63BFD4, 124, construct_world(read, obj), [0x5CABA4] + ctor_stubs, stack=[0x7C7C7C7C],
                           allocation=[allocation]))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x63CCFC, 33, [(OBJ, blob(0x380, {0: VT_A}))], [0x7B4E84, 0x7B9C8C, 0x63A148, 0x5C2F74],
                           ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x63C5D0, 102, [(OBJ, blob(0x380, {0: 0x12345678}))], [0x7B4E84, 0x7B9C8C, 0x63A148], ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def effect_regions(read):
    """The effect object with a vtable that points at stubbed slots."""
    cells = {slot: target for slot, target in EFFECT_SLOTS.items()}
    return [(EFFECT, blob(0x40, {0: EFFECT_VT})), (EFFECT_VT, blob(0x40, cells))]


def archive_vectors(read):
    """The archive release and loader."""
    vectors = []
    for effect in (0, EFFECT):
        for archive in (0, ARCH):
            regions = [(0xA8F1D0, dword(archive) + dword(effect))] + effect_regions(read)
            vectors.append(run(read, 0x63C050, 58, regions, [0x66F600, 0x4066A8]))
    area_values = [0, 1, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x1C, 0x1D, 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x30,
                   0xFFFFFFFF, 0x7FFFFFFF, 0x80000013]
    for area in area_values:
        for allocation in (ARCH, 0):
            regions = [(0xA8F1C4, blob(0x14, {}, 0x6B)), (NODE, blob(0x20, {4: 0x7788AA}))]
            vectors.append(run(read, 0x63C08C, 559, regions, [0x807AC0, 0x8581C5, 0x5B7A84, 0x5B8610, 0x78E9B0, 0x66F3D4],
                               area=[area], allocation=[allocation], model=[0x4321], node=[NODE], effect=[EFFECT]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def tree_regions():
    """The model tree: node 0 -> node 1 (+0x2C) -> node 2 (+0x2C) -> node 3 (+0x30)."""
    links = {0: {0x2C: TREE[1]}, 1: {0x2C: TREE[2]}, 2: {0x30: TREE[3]}}
    regions = []
    for k, address in enumerate(TREE):
        cells = {4: 0x7700 + k, 8: float(k) + 0.25, 0xC: float(k) + 0.5, 0x10: -float(k)}
        cells.update(links.get(k, {}))
        regions.append((address, blob(0x40, cells, 0xAB)))
    return regions


DRAW_STUBS = [0x82D7B0, 0x82DA80, 0x82D838, 0x82D8BC, 0x830B74, 0x50212C, 0x5022DC, 0x5022A0, 0x829CC8, 0x8321D8, 0x82DBAC, 0x82DAB0,
              0x835F78, 0x83603C, 0x66F800, 0x66F900]


def draw_object(cells=None):
    """The object image the draws read."""
    base = {0: VT_A, 0x24: 0x40990000, 0x34: TREE[0], 0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0x60: 0x1234, 0x34C: 0.5, 0x350: 1.25,
            0x354: 0x4567, 0x360: 1}
    base.update(cells or {})
    return OBJ, blob(0x380, base)


def draw_vectors(read):
    """The two draws and the draw gate."""
    vectors = []
    lifts = ((0.5, 1.25), (0.0, 0.0), (-3.0, 2.0), (1e30, -1e30), (NAN, 1.0), (1.0, NAN))
    for first, second in lifts:
        world = [draw_object({0x34C: first, 0x350: second})] + tree_regions()
        vectors.append(run(read, 0x63C2BC, 384, world, DRAW_STUBS, ecx=OBJ))
    for effect in (0, EFFECT):
        for first, second in lifts:
            world = [draw_object({0x34C: first, 0x350: second, 0x360: 0}), (0xA8F1D4, dword(effect)), (0xA8F1C4, dword(2))]
            world += tree_regions() + effect_regions(read)
            vectors.append(run(read, 0x63C43C, 285, world, DRAW_STUBS, ecx=OBJ))
    gate_stubs = DRAW_STUBS + [0x7BA468, 0x482A10, 0x506798, 0x7A94A0, 0x7A94B0]
    cases = [(1, 1, 0, 0, 0)] + [(0, visible, 0, 0, 0) for visible in (0, 2, 0xFFFFFFFF)] + \
        [(0, 1, flag, scene, claim) for flag, scene, claim in ((0, 0, 0), (0, 5, 5), (1, 0, 0), (1, 5, 0), (1, 5, 7), (1, 0xFFFFFFFF, 1))]
    for suppress, visible, flag, scene, claim in cases:
        for effect in (0, EFFECT) if (suppress, visible, flag) == (0, 1, 0) else (EFFECT,):
            world = [draw_object({0x360: flag, 0x348: 0x31415926}), (0xA16380, dword(suppress)), (0xA8F1D4, dword(effect)),
                     (0xA8F1C4, dword(1)), image(read, VT_A, 0x28)] + tree_regions() + effect_regions(read)
            vectors.append(run(read, 0x63C55C, 114, world, gate_stubs, ecx=OBJ, visible=[visible], scene=[scene], claim=[claim]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

STEP_STUBS = [0x770738, 0x6946A8, 0x7706B0, 0x68D5A8, 0x685514, 0x7714CC, 0x7A9180, 0x6937C8]


def step_object(cells=None):
    """The object image the steps read."""
    base = {0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0x32E: word(0), 0x330: word(0), 0x33C: 40.0, 0x344: word(0xFFFF), 0x34C: 3.0, 0x350: 3.0,
            0x354: 0x10, 0x358: 77, 0x35C: 9}
    base.update(cells or {})
    return OBJ, blob(0x380, base)


def step_world(obj, tag=SWITCH_ID, bit=1, switch=SWITCH_ID):
    """The object, the attached object (word +0x1C = tag), a player (flag bit) and the switch id."""
    return [obj, (ATT, blob(0x100, {0x1C: word(tag), 0x30: 0x100, 0xB0: 0x55, 0xD0: 0x77, 0xA4: REACH, 0x38: 4.5, 0x3C: 5.5, 0x40: 6.5}, 0x44)),
            (PLAYER + 0x300, blob(0x40, {0x3C: bit}, 0x45)), (REACH, blob(0x20, {0xC: 10.0}, 0x46)), (0xA9C4F4, dword(switch))]


def step_vectors(read):
    """The timer step, the trigger step and the effect update."""
    vectors = []
    floats = (2.0, 1.0, 0.5, 0.0, -1.0, NAN)
    # The timer step.
    for phase in (0xFFFF, 0, 1, 2):
        for attached in (0, ATT):
            for delay in (5, 1, 0, 0xFFFFFFFF):
                for tag, player, bit in ((SWITCH_ID, 0, 0), (SWITCH_ID, PLAYER, 0), (SWITCH_ID, PLAYER, 1), (0x777, PLAYER, 1)):
                    if attached == 0 and (tag, player, bit) != (SWITCH_ID, 0, 0):
                        continue
                    if delay in (5, 1) and (player, bit) != (0, 0):
                        continue
                    world = step_world(step_object({0x330: word(phase), 0x35C: delay}), tag, bit)
                    vectors.append(run(read, 0x63C7F4, 412, world, STEP_STUBS, ecx=OBJ, attached=[attached], player=[player]))
    for phase, offset in ((3, 0x350), (4, 0x34C)):
        for value in floats:
            for attached in (0, ATT):
                world = step_world(step_object({0x330: word(phase), offset: value}))
                vectors.append(run(read, 0x63C7F4, 412, world, STEP_STUBS, ecx=OBJ, attached=[attached]))
    for phase in (5, 0x7FFF, 0x8000):
        vectors.append(run(read, 0x63C7F4, 412, step_world(step_object({0x330: word(phase)})), STEP_STUBS, ecx=OBJ, attached=[ATT]))
    timer, vectors = vectors, []
    # The trigger step: phases 0, 1, 3, 4 and out-of-range phases.
    for value in (0.0, 5.5, 6.0, 6.5, 7.0, 1e30, -1.0, NAN):
        vectors.append(run(read, 0x63C990, 595, step_world(step_object({0x330: word(0), 0x34C: value})), STEP_STUBS, ecx=OBJ))
    for value in (0.0, 8.0, 9.0, 9.1499996185302734, 9.15, 9.2, -5.0, NAN):
        vectors.append(run(read, 0x63C990, 595, step_world(step_object({0x330: word(1), 0x350: value})), STEP_STUBS, ecx=OBJ))
    for phase, offset in ((3, 0x350), (4, 0x34C)):
        for value in floats:
            vectors.append(run(read, 0x63C990, 595, step_world(step_object({0x330: word(phase), offset: value})), STEP_STUBS, ecx=OBJ,
                               attached=[ATT]))
    for phase in (0xFFFF, 5, 0x8000):
        vectors.append(run(read, 0x63C990, 595, step_world(step_object({0x330: word(phase)})), STEP_STUBS, ecx=OBJ))
    # Phase 2: the target search.
    for found in (0xFFFF, 0xABCDFFFF):
        for final in (0, ATT):
            vectors.append(run(read, 0x63C990, 595, step_world(step_object({0x330: word(2)})), STEP_STUBS, ecx=OBJ, target=[found],
                               attached=[final], player=[PLAYER]))
    for found in (0x1234, SWITCH_ID, 0xFFFE0000 | (SWITCH_ID)):
        vectors.append(run(read, 0x63C990, 595, step_world(step_object({0x330: word(2)})), STEP_STUBS, ecx=OBJ, target=[found],
                           attached=[0, 0], player=[PLAYER]))
        vectors.append(run(read, 0x63C990, 595, step_world(step_object({0x330: word(2)})), STEP_STUBS, ecx=OBJ, target=[found],
                           attached=[0, ATT], player=[PLAYER]))
    for found in (0x1234, SWITCH_ID):
        for radius in (40.0, 10.0, 20.0, 5.0, -4.0, NAN, 1e20):
            for distance in (0.0, 100.0, 900.0, 1e30, NAN):
                for final in (0, ATT):
                    if (radius, distance) not in ((40.0, 0.0), (40.0, 900.0), (10.0, 100.0), (20.0, 100.0), (5.0, 0.0), (-4.0, 100.0),
                                                  (NAN, 0.0), (1e20, 1e30), (40.0, NAN), (10.0, 1e30)):
                        continue
                    obj = step_object({0x330: word(2), 0x33C: radius, 0x35C: 0x1357})
                    vectors.append(run(read, 0x63C990, 595, step_world(obj), STEP_STUBS, ecx=OBJ, target=[found],
                                       attached=[ATT, final], player=[PLAYER], distance=[distance]))
    trigger, vectors = vectors, []
    # The effect update.
    effect_stubs = [0x807AC0, 0x8144B0, 0x66F700]
    for sync, synced, data, effect in ((5, 5, 1, EFFECT), (5, 6, 1, EFFECT), (5, 6, 0, EFFECT), (5, 6, 1, 0), (0xFFFFFFFF, 0, 0x99, EFFECT)):
        for mode in (0, 1):
            world = [step_object({0x32E: word(mode), 0x354: 0xFFFFFFF0}), (0xA9C4EC, dword(sync)), (0xA8F1C4, blob(0x14, {4: data, 8: synced,
                                                                                                                 0xC: 0, 0x10: effect}, 0x6B))]
            world += effect_regions(read)
            vectors.append(run(read, 0x63CBE4, 199, world, effect_stubs, ecx=OBJ, area=[3]))
    for mode in (0xFFFF, 0, 1, 2, 3, 4, 0x8000, 0x7FFF):
        world = [step_object({0x32E: word(mode)}), (0xA9C4EC, dword(1)), (0xA8F1C4, blob(0x14, {4: 0, 8: 1, 0xC: 0, 0x10: 0}, 0x6B))]
        vectors.append(run(read, 0x63CBE4, 199, world, effect_stubs, ecx=OBJ, area=[4]))
    for area in list(range(0, 0x19)) + [0xFFFFFFFF, 0x80000003]:
        world = [step_object({0x32E: word(2)}), (0xA9C4EC, dword(7)), (0xA8F1C4, blob(0x14, {4: 0, 8: 7, 0xC: 0, 0x10: 0}, 0x6B))]
        vectors.append(run(read, 0x63CBE4, 199, world, effect_stubs, ecx=OBJ, area=[area]))
    return timer, trigger, vectors


# ----------------------------------------------------------------------------------------------------------------------

def part_vectors(read):
    """The part object's forwarders, constant initializer, guarded update and posed draw."""
    vectors = []
    world = [(OBJ, blob(0x120, {0: PART_VT})), (PART_VT, blob(0x80, PART_SLOTS))]
    for result in (0, 7, 0xFFFFFFFF):
        vectors.append(run(read, 0x63CD20, 7, world, [0x640500], ecx=OBJ, virtual=[result]))
        vectors.append(run(read, 0x63CD28, 7, world, [0x640600], ecx=OBJ, virtual=[result]))
    vectors.append(run(read, 0x63CD30, 31, [(0xA8F1EC, blob(0xC, {}, 0x33))], []))
    for flag in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(run(read, 0x63CD50, 18, [(OBJ, blob(0x120, {0xF0: flag}))], [0x63DCD0], ecx=OBJ))
    draw_stubs = [0x835068, 0x829CC8, 0x82D7B0, 0x82D838, 0x82D8BC, 0x83A308, 0x835574, 0x82DBAC, 0x82DAB0, 0x82DA80, 0x835078]
    for flag in (0, 1, 2, 0xFFFFFFFF):
        obj = blob(0x120, {0x24: 0x40990000, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1111, 0xB4: 0x41200000, 0xBC: 0x40BC0000,
                           0xC8: 0x40C80000, 0xD4: 0x2222, 0xF0: flag, 0xFC: 0x40FC0000, 0x100: 0x41000000, 0x104: 0x3F800000})
        vectors.append(run(read, 0x63CD64, 167, [(OBJ, obj)], draw_stubs, ecx=OBJ))
    return vectors
