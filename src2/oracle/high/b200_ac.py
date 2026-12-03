"""Batch 200, tag ac: 0x006384B8..0x00639440, the switch blast object and its effect link, the ancient key count gate and the switch latch."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
IMAGE = {}

BLAST_VT = 0xB2CE70
LINK_VT = 0xB2CE9C
GATE_VT = 0xB2CF40
LATCH_VT = 0xB2D038

OBJ = 0x40200000
LINK = 0x40210000
EFFECT = 0x40220000
LATCH = 0x40230000
ENT_BASE = 0x40300000
ENT_STRIDE = 0x1000
HIT_VT = 0x40380000
BLOCK = 0x40390000
BLOCK_ARRAY = 0x403A0000
CAMERA = 0x403B0000
PLAYER_OBJ = 0x403C0000

HIT_TARGET = 0x00629824
COUNT_TARGET = 0x00629B64


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("b", int), ("f", float) or bytes."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def b(offset, value):
    """A byte field."""
    return offset, ("b", value)


def vtable(address, size=0x80):
    """A vtable region read from the image."""
    return address, bytes(IMAGE["read"](address, size))


def cells(**values):
    """The extra values the test hosts replay (floats become their bits)."""
    return {name: [bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in vs] if isinstance(vs, (list, tuple)) else vs
            for name, vs in values.items()}


def run(read, entry, size, regions, stubs, ecx=0, stack=(), **extra):
    """One vector."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# ------------------------------------------------------------------------------------------------ the switch blast object

DEFAULT_BLAST = [(0, BLAST_VT), (4, 0x11223344), (0x18, 0), f(0x38, 1.5), f(0x3C, 3.5), f(0x40, -3.0), b(0x5C, 7), f(0x68, 30.0),
                 f(0x6C, 2.0), f(0x70, 100.0), (0x84, 5), (0x88, 7), (0x8C, 1), (0x90, bits(100.0)), f(0x94, 100.0), f(0x98, 5.0),
                 (0x9C, 0), h(0xA0, 0x20), h(0xA2, 0x21), h(0xA4, 1), b(0xA6, 0), b(0xA7, 0), (0xA8, 0)]


def blast_object(fields=()):
    """A blast object image (the later fields win)."""
    return OBJ, build(0xB0, DEFAULT_BLAST + list(fields))


def entity_regions(areas=(3, 3, 3), positions=None):
    """The player entities the blast loops touch (three of them), and their hit vtable."""
    regions = [(HIT_VT, build(0x68, [(0x60, HIT_TARGET)], 0x20))]
    for index, area in enumerate(areas):
        address = ENT_BASE + ENT_STRIDE * index
        position = (positions or [(0.0, 0.0, 0.0)] * len(areas))[index]
        regions.append((address, build(0x48, [(0, HIT_VT), f(0x38, position[0]), f(0x3C, position[1]), f(0x40, position[2])], 0x70 + index)))
        regions.append((address + 0x3F0, dword(area)))
    return regions


def ent(index):
    """The address of player entity index."""
    return ENT_BASE + ENT_STRIDE * index


def block_regions(count=3, array_pointer=BLOCK_ARRAY):
    """One entity block with its record array."""
    return [(BLOCK + 0xA4, dword(array_pointer) + dword(count)), (BLOCK_ARRAY, build(0x2C * 4, [], 0x66))]


def blast_globals(players=0, blocks=0, area=3, seed=0x10, parent=0x77665544, type_name=0x11111111, link_type=0x22222222,
                  slot=2, camera=CAMERA):
    """The globals of the blast functions."""
    return [(0xAAE164, dword(blocks) + dword(players)), (0xAAFCA0, dword(area)), (0xA9CD68, dword(seed)), (0x9C6740, dword(type_name)),
            (0x9C6744, dword(link_type)), (0xACA350, dword(parent)), (0xA9C4F4, dword(slot)), (0xA48A54, dword(camera))]


def blast_stubs(flags=(0,), parts=(0,), found=(0,), distances=(0.0,), alloc=0, effect=0, player=0):
    """Every callee of the blast functions."""
    return [
        Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x005C2F74, args=1), Stub(0x005CABA4, args=1, ret=[alloc]), Stub(0x008171E8, regs=("ecx",)),
        Stub(0x008193CC, regs=("ecx",), args=1, pop=4), Stub(0x00816EEC, args=1, ret=list(flags)),
        Stub(0x007B9DF0, args=2, ret=list(parts)), Stub(0x007B4D18, args=1, ret=list(found)),
        Stub(0x007A9180, args=2, st0=True, deref=[(0, 12), (1, 12)], ret=[bits(d) for d in distances]),
        Stub(0x0050B7A4, args=3, deref=[(0, 12)]), Stub(0x004D4288, args=1), Stub(0x00814298, args=4, deref=[(1, 12)]),
        Stub(0x00509DC4, args=4, deref=[(0, 12), (1, 12)], ret=[effect]), Stub(0x0068D5A8, args=1, ret=[player]),
        Stub(0x00508F48, regs=("ecx",)), Stub(0x00509580, regs=("ecx",)),
        Stub(HIT_TARGET, regs=("ecx",), args=6, pop=0x18, st0=True),
    ]


def blast_run(read, entry, size, obj=None, ecx=OBJ, stack=(), flags=(0,), parts=(0,), found=(0,), distances=(0.0,), alloc=0, effect=0,
              player=0, extra_regions=(), globals_=None, with_entities=True, with_blocks=True, areas=(3, 3, 3)):
    """One blast vector."""
    regions = [obj or blast_object(), vtable(BLAST_VT, 0x40)] + (globals_ or blast_globals()) + list(extra_regions)
    if with_entities:
        regions += entity_regions(areas)
    if with_blocks:
        regions += block_regions()
    extra = cells(flags=list(flags), parts=list(parts), found=list(found), distances=list(distances), allocation=[alloc], effect=[effect],
                  player=[player])
    return run(read, entry, size, regions, blast_stubs(flags, parts, found, distances, alloc, effect, player), ecx=ecx, stack=stack, **extra)


def link_object(fields=(), vtable_value=LINK_VT):
    """A link object image."""
    base = [(0, vtable_value), (4, 0x99887766), b(0x8, 0x24), b(0x9, 0x02), h(0x1C, 0x30), h(0x1E, 0x31), (0x20, EFFECT), f(0x24, 1.0), f(0x28, 2.0),
            f(0x2C, 3.0)]
    return LINK, build(0x30, base + list(fields), 0x6B)


def effect_region():
    """The effect record a link holds."""
    return EFFECT, build(0x50, [h(0x8, 0x1234), h(0x2C, 0x0F0F)], 0x77)


def camera_regions(player_position=(1.0, 2.0, 3.0), camera_position=(4.0, 5.0, 6.0)):
    """The camera and player records of the link update."""
    return [(CAMERA, build(0x188, [f(0x178, camera_position[0]), f(0x17C, camera_position[1]), f(0x180, camera_position[2])], 0x44)),
            (PLAYER_OBJ, build(0x48, [f(0x38, player_position[0]), f(0x3C, player_position[1]), f(0x40, player_position[2])], 0x45))]


def blast_update_vectors(read):
    """The 0x00638844 update."""
    vectors = []

    def update(fields=(), **kw):
        try:
            vectors.append(blast_run(read, 0x00638844, 776, obj=blast_object(fields), **kw))
        except Exception:
            print("FAIL", fields, {k: v for k, v in kw.items() if k != "globals_"})
            raise

    # The delay counts down and the fired-once early return.
    for delay in (5, 1, 0, 0xFFFFFFFD, 0x80000000, 0x7FFFFFFF):
        update([(0xA8, delay), h(0xA4, 0), (0x9C, 1)])
    update([(0xA8, 3), h(0xA4, 0), (0x9C, 0)], flags=(0, 0))
    update([(0xA8, 3), h(0xA4, 0), (0x9C, 2)], flags=(0, 0))
    update([(0xA8, 3), h(0xA4, 1), (0x9C, 1)], flags=(0, 0))
    # The release and trigger flags.
    for release in (0x10, 0x100, 0x101, 0xFFFF):
        for release_value in (0, 1, 2, 0x101, 0xFFFFFF01):
            for trigger in (0x20, 0x100, 0x101):
                for latch in (0, 1):
                    if release > 0x100 and (release_value != 0 or latch):
                        continue
                    if release <= 0x100 and trigger != 0x20 and release_value != 1 and latch:
                        continue
                    update([h(0xA2, release), h(0xA0, trigger), b(0xA6, latch)], flags=(release_value, 0, 0), with_entities=False,
                           with_blocks=False)
    for trigger_value in (0, 1, 2, 0x101, 0xFFFFFF01, 0xFFFFFF00):
        for latch in (0, 1, 7):
            update([h(0xA2, 0x30), h(0xA0, 0x31), b(0xA6, latch), b(0xA7, 1)], flags=(0, trigger_value), parts=(ent(0), ent(1)),
                   with_entities=False, with_blocks=False)
    # The blast over the player entities.
    players = (ent(0), ent(1), ent(2))
    for count in (0, 1, 2, 3):
        for areas, distances in (((3, 3, 3), (1.0, 99.0, 100.0)), ((3, 4, 3), (1.0, 1.0, 1.0)), ((9, 9, 9), (1.0, 1.0, 1.0)),
                                 ((3, 3, 3), (float("nan"), 100.5, -1.0)), ((3, 3, 3), (200.0, 300.0, 400.0))):
            update([b(0xA7, 1)], flags=(0, 1), parts=players if count else (0,), distances=distances, with_blocks=False,
                   globals_=blast_globals(players=count, blocks=0), areas=areas)
    update([b(0xA7, 1)], flags=(0, 1), parts=(0, ent(1), 0), distances=(1.0, 1.0), globals_=blast_globals(players=3), areas=(3, 3, 3))
    update([b(0xA7, 1), f(0x98, -2.5)], flags=(0, 1), parts=(ent(0),), distances=(0.5,), globals_=blast_globals(players=1))
    # The blast over the entity blocks.
    for players_count, blocks_count, found in ((0, 1, (BLOCK,)), (1, 1, (BLOCK,)), (2, 2, (BLOCK, 0)), (0, 1, (0,)), (0, 3, (BLOCK, BLOCK, BLOCK))):
        for distances, parts in (((1.0, 200.0, 5.0), (ent(0), ent(1), ent(2), ent(0))), ((200.0, 200.0, 200.0), (ent(0),)),
                                 ((float("nan"), 1.0, 1.0), (0, ent(1), ent(2)))):
            update([b(0xA7, 1)], flags=(0, 1), parts=players[:players_count] + parts, found=found, distances=(1.0,) * players_count + distances,
                   globals_=blast_globals(players=players_count, blocks=blocks_count))
    update([b(0xA7, 1)], flags=(0, 1), parts=(ent(0), ent(1)), found=(BLOCK,), distances=(1.0, 1.0, 1.0),
           extra_regions=[(BLOCK + 0xA4, dword(BLOCK_ARRAY) + dword(0))], globals_=blast_globals(players=0, blocks=1), with_blocks=False)
    # The variant effects after the hits.
    for variant in (0, 1, 2, 3, 4, 10, 0x13, 0x14, 0x15, 0x16, 0x80, 0xFF):
        for parent_task in (0, 0x40600000):
            for delay in (0, 9):
                if variant not in (2, 3, 10) and (parent_task or delay):
                    continue
                if variant != 2 and delay:
                    continue
                for alloc, effect in ((LINK, EFFECT), (0, 0), (LINK, 0)):
                    if variant not in (3, 10, 0x14) and (alloc, effect) != (LINK, EFFECT):
                        continue
                    update([b(0xA7, variant), (0x18, parent_task), (0xA8, delay), h(0xA0, 0x40), h(0xA2, 0x41), f(0x3C, -4.25)], flags=(0, 1),
                           alloc=alloc, effect=effect, parts=(0,), globals_=blast_globals(players=0, blocks=0),
                           extra_regions=[link_object(), effect_region()] if variant >= 3 else [])
    update([b(0xA7, 2), f(0x3C, float("nan")), f(0x38, 7.0), f(0x40, -7.5)], flags=(0, 1))
    update([b(0xA7, 2), f(0x3C, 1e30)], flags=(0, 1))
    update([b(0xA7, 0), (0xA8, 0x20)], flags=(0, 1), parts=(ent(0),), distances=(1.0,), globals_=blast_globals(players=1))
    return vectors


def blast_other_vectors(read):
    """The other blast object functions."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(blast_run(read, 0x00638584, 31, stack=[flags], with_entities=False, with_blocks=False))
    vectors.append(blast_run(read, 0x006385A8, 77, with_entities=False, with_blocks=False))
    vectors.append(blast_run(read, 0x006385A8, 77, obj=blast_object([(0, 0xDEADBEEF)]), with_entities=False, with_blocks=False))
    for alloc in (OBJ, 0):
        for spawn in (0x40700000, 0):
            vectors.append(blast_run(read, 0x00638688, 124, obj=blast_object([(0, 0xDEADBEEF)]),
                                     ecx=0, stack=[spawn], alloc=alloc, with_entities=False, with_blocks=False,
                                     globals_=blast_globals(parent=0x40800000 + spawn % 0x100)))
    # The constructor and the spawn setup.
    cases = (
        ([b(0x5C, 0), f(0x68, 30.0), f(0x6C, 2.0), (0x84, 5), (0x88, 7), (0x8C, 1)], 0x10),
        ([b(0x5C, 0x14), f(0x68, -3.0), f(0x6C, 0.5), (0x84, 0xFF), (0x88, 0x100), (0x8C, 0)], 0x7FFFFFFF),
        ([b(0x5C, 0x15), f(0x68, 1e20), f(0x6C, -2.0), (0x84, 0x100), (0x88, 0xFFFF), (0x8C, 0xFFFF)], 0xFFFFFFFF),
        ([b(0x5C, 0xFF), f(0x68, 0.0), f(0x6C, 1e30), (0x84, 0xFFFF), (0x88, 0), (0x8C, 0x10000)], 0x80000000),
        ([b(0x5C, 0x7F), f(0x68, 12.5), f(0x6C, 3.0), (0x84, 0xFFFFFFFF), (0x88, 0x12345), (0x8C, 0x80000000)], 0x12345678),
        ([b(0x5C, 0x20), f(0x68, float("inf")), f(0x6C, float("nan")), (0x84, 0), (0x88, 0xFF), (0x8C, 0x7FFF)], 0xFFFFFFFE),
    )
    for fields, seed in cases:
        obj = blast_object(fields + [(0, 0xDEADBEEF), b(0xA6, 9), (0xA8, 77)])
        vectors.append(blast_run(read, 0x00638704, 131, obj=obj, stack=[0x40800000, 0x40900000 + seed % 0x100],
                                 globals_=blast_globals(seed=seed, type_name=seed ^ 0x5555), with_entities=False, with_blocks=False))
        vectors.append(blast_run(read, 0x00638788, 187, obj=blast_object(fields), globals_=blast_globals(seed=seed), with_entities=False,
                                 with_blocks=False))
    vectors.append(run(read, 0x00638ED8, 31, [(0xA8F15C, fill(12, 0x33))], [], ecx=0))
    return vectors


def link_run(read, entry, size, obj=None, ecx=LINK, stack=(), flags=(0,), alloc=0, effect=0, player=0, distances=(0.0,), globals_=None,
             extra_regions=()):
    """One link vector."""
    regions = [obj or link_object(), vtable(BLAST_VT, 0x40)] + (globals_ or blast_globals()) + list(extra_regions)
    extra = cells(flags=list(flags), allocation=[alloc], effect=[effect], player=[player], distances=list(distances))
    return run(read, entry, size, regions, blast_stubs(flags, (0,), (0,), distances, alloc, effect, player), ecx=ecx, stack=stack, **extra)


def link_vectors(read):
    """The effect link functions."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(link_run(read, 0x006385F8, 33, stack=[flags], extra_regions=[effect_region()]))
    for held in (EFFECT, 0):
        for vt in (LINK_VT, 0xDEADBEEF):
            vectors.append(link_run(read, 0x0063861C, 107, obj=link_object([(0x20, held)], vt), extra_regions=[effect_region()]))
    owner = blast_object([f(0x38, -1.25), f(0x3C, 8.5), f(0x40, 0.125)])
    for kind in list(range(0, 0x12)) + [0x12, 0x13, 0x100, 0xFFFFFFFF]:
        for scale, effect in ((2.5, EFFECT), (-1.5, EFFECT)) if kind in (0, 1, 10, 0x11) else ((2.5, EFFECT),):
            vectors.append(link_run(read, 0x00638B4C, 123, ecx=0, stack=[OWNER_ADDRESS, 0x12340021, 0x12340031, kind, bits(scale)], alloc=LINK,
                                    effect=effect, extra_regions=[owner, effect_region()]))
    vectors.append(link_run(read, 0x00638B4C, 123, ecx=0, stack=[OWNER_ADDRESS, 0x21, 0x31, 0, bits(2.5)], alloc=0, extra_regions=[owner]))
    vectors.append(link_run(read, 0x00638B4C, 123, ecx=0, stack=[OWNER_ADDRESS, 0xFFFF, 0, 10, bits(2.0)], alloc=LINK, effect=0, extra_regions=[owner]))
    for kind, scale in ((10, 0.0), (10, float("inf")), (10, 1e30), (10, 3.3333333), (9, 1.0), (11, -0.0), (10, float("nan"))):
        vectors.append(link_run(read, 0x00638BC8, 595, obj=link_object([(0, 0xDEADBEEF), b(0x8, 0x03), b(0x9, 0xFF)]), ecx=LINK,
                                stack=[OWNER_ADDRESS, 0x1111, 0x2222, kind, bits(scale)], alloc=0, effect=EFFECT,
                                extra_regions=[owner, effect_region()]))
    # The update.
    cases = [(0, 0), (1, 0), (1, 1), (2, 1), (0x101, 1), (0, 1), (3, 5), (0xFFFFFF01, 1), (0xFFFFFF00, 0), (0, 0x100), (0x100, 0x100)]
    for first, second in cases:
        vectors.append(link_run(read, 0x00638E1C, 187, flags=(first, second), player=PLAYER_OBJ, distances=(10.0, 4.0),
                                extra_regions=[effect_region()] + camera_regions()))
    for player_distance, own_distance in ((10.0, 4.0), (8.0, 4.0), (8.5, 4.0), (7.9, 4.0), (0.0, 0.0), (1.0, 0.0), (float("nan"), 4.0),
                                          (4.0, float("nan")), (float("inf"), float("inf")), (-1.0, -1.0), (-3.0, -2.0), (1e30, 1e30)):
        vectors.append(link_run(read, 0x00638E1C, 187, flags=(0, 1), player=PLAYER_OBJ, distances=(player_distance, own_distance),
                                extra_regions=[effect_region()] + camera_regions()))
    vectors.append(link_run(read, 0x00638E1C, 187, flags=(0, 1), player=PLAYER_OBJ, distances=(1.0, 1.0), obj=link_object([(0x20, 0)]),
                            extra_regions=[effect_region()] + camera_regions()))
    vectors.append(link_run(read, 0x00638E1C, 187, flags=(0, 1), player=0, distances=(1.0, 1.0), extra_regions=[effect_region()] + camera_regions()))
    vectors.append(link_run(read, 0x00638E1C, 187, flags=(0, 1), player=PLAYER_OBJ, distances=(1.0, 1.0), globals_=blast_globals(camera=0),
                            extra_regions=[effect_region()] + camera_regions()))
    return vectors


OWNER_ADDRESS = OBJ


# ------------------------------------------------------------------------------------------------ the ancient key count gate

GATE_FIELD_BASE = 0x40300000
GATE_ELEMENT_VT = 0x40380000


def gate_object(fields=()):
    """A gate object image."""
    base = [(0, GATE_VT), (4, 0x11223344), h(0x1C, 0x55), f(0x38, 1.0), f(0x3C, 2.0), f(0x40, 3.0), f(0x68, 6.0), (0x84, 3), (0x88, 3), (0x8C, 2),
            (0xC8, 0x123456), f(0xE8, 36.0), (0xEC, 0), (0xF0, 0), (0xF4, 1)]
    return OBJ, build(0xF8, base + list(fields), 0x5A)


def gate_globals(area=0x1234, parent=0x77665544, type_name=0x11111111):
    """The globals of the gate functions."""
    return [(0xAAFCA0, dword(area)), (0xACA350, dword(parent)), (0x9C6768, dword(type_name))]


def element_address(index):
    """The address of list element index."""
    return GATE_FIELD_BASE + 0x1000 * index


def element_regions(states):
    """The list elements (states are (hidden, kind, sub) triples) and their vtable."""
    regions = [(GATE_ELEMENT_VT, build(0x90, [(0x88, COUNT_TARGET)], 0x31))]
    for index, (hidden, kind, sub) in enumerate(states):
        regions.append((element_address(index), build(0x44, [(0, GATE_ELEMENT_VT), f(0x38, 0.5)], 0x40 + index)))
        regions.append((element_address(index) + 0xF0, bytes([0x66 + index, hidden & 0xFF, kind & 0xFF, sub & 0xFF])))
    return regions


def gate_stubs(entities=(0,), count=0, distances=(0.0,), contributions=(0,), counts=(0,), debug=0, alloc=0):
    """Every callee of the gate functions."""
    return [
        Stub(0x006296C8, regs=("ecx",)), Stub(0x0062998C, regs=("ecx",), args=1, pop=4), Stub(0x0062974C, regs=("ecx",)),
        Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1), Stub(0x005CABA4, args=1, ret=[alloc]),
        Stub(0x005C5598, ret=[count]), Stub(0x005C55A0, args=1, ret=list(entities)), Stub(0x005C4F78, regs=("ecx",), ret=list(contributions)),
        Stub(0x007A9180, args=2, st0=True, deref=[(0, 12), (1, 12)], ret=[bits(d) for d in distances]),
        Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x004F7C84, ret=[debug]), Stub(0x0061CDB0, args=3, deref=[(2, 16)]),
        Stub(0x006299FC, regs=("ecx",)), Stub(COUNT_TARGET, regs=("ecx",), ret=list(counts)),
    ]


def gate_run(read, entry, size, obj=None, ecx=OBJ, stack=(), states=(), distances=(0.0,), contributions=(0,), counts=(0,), debug=0, alloc=0,
             globals_=None, extra_regions=()):
    """One gate vector."""
    regions = [obj or gate_object(), vtable(GATE_VT, 0x80)] + (globals_ or gate_globals()) + element_regions(states) + list(extra_regions)
    entities = [element_address(i) for i in range(len(states))] or [0]
    extra = cells(entities=entities, listed=[len(states)], distances=list(distances), contributions=list(contributions), counts=list(counts),
                  debug=[debug], allocation=[alloc])
    return run(read, entry, size, regions, gate_stubs(entities, len(states), distances, contributions, counts, debug, alloc), ecx=ecx,
               stack=stack, **extra)


ELEMENT_STATES = [(0, 0, 0), (0, 1, 1), (0, 1, 2), (0, 1, 3), (0, 2, 0), (0, 3, 0), (0, 4, 0), (1, 0, 0)]


def gate_vectors(read):
    """The gate functions."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(gate_run(read, 0x00638EF8, 33, stack=[flags]))
    for vt in (GATE_VT, 0xDEADBEEF):
        vectors.append(gate_run(read, 0x00638F1C, 77, obj=gate_object([(0, vt)])))
    # The announcement.
    for active in (0, 1, 2, 0xFFFFFF00, 0xFFFFFFFF):
        for area in (0x1234, 0xFF, 0x100, 0xFFFFFFFF):
            if area != 0x1234 and active > 1:
                continue
            vectors.append(gate_run(read, 0x00638F6C, 88, obj=gate_object([(0xEC, active), h(0x1C, 0xBEEF), (0xC8, 0xCAFE1234)]),
                                    globals_=gate_globals(area=area)))
    # The factory and the constructor.
    for alloc in (OBJ, 0):
        for spawn in (0x40700000, 0):
            vectors.append(gate_run(read, 0x00638FC4, 124, obj=gate_object([(0, 0xDEADBEEF), (0xEC, 9)]), ecx=0, stack=[spawn], alloc=alloc,
                                    globals_=gate_globals(parent=0x40800000 + spawn % 0x100)))
    for spawn in (0x40700000, 0x12345678):
        vectors.append(gate_run(read, 0x00639040, 127, obj=gate_object([(0, 0xDEADBEEF), (0xEC, 9), (0xE8, 0x12345678), (0xF0, 99), (0xF4, 5)]),
                                stack=[0x40800000 + spawn % 0x100, spawn], globals_=gate_globals(type_name=spawn ^ 0x5A5A)))
    # The spawn setup.
    for fields in ([f(0x68, 6.0), (0x88, 3), (0x8C, 2)], [f(0x68, -2.5), (0x88, 7), (0x8C, 0)], [f(0x68, 1e20), (0x88, 8), (0x8C, 0xFFFFFFFF)],
                   [f(0x68, 0.0), (0x88, 0xFFFFFFFF), (0x8C, 0x7FFFFFFF)], [f(0x68, 3.3333333), (0x88, 0x80000000), (0x8C, 0x80000000)],
                   [f(0x68, float("nan")), (0x88, 0), (0x8C, 5)], [f(0x68, float("inf")), (0x88, 0x7FFFFFFF), (0x8C, 1)], [(0x88, 0xFFFFFFF8)]):
        vectors.append(gate_run(read, 0x006390C0, 67, obj=gate_object(fields + [(0xE8, 0x11111111), (0xF0, 0x22222222), (0xF4, 0x33333333)])))
    # The debug draw.
    for debug in (0, 1, 2, 0xFFFFFFFF):
        for range_squared in (36.0, 0.0, -4.0, 2.0, float("inf"), float("nan"), 1e30):
            if debug != 1 and range_squared != 36.0:
                continue
            vectors.append(gate_run(read, 0x006392C8, 92, obj=gate_object([f(0xE8, range_squared)]), debug=debug))
    # The update: every mode over the element states.
    for mode in range(0, 8):
        for threshold, active in ((1, 0), (1, 1), (2, 0), (3, 1), (0x7FFFFFFF, 1), (0xFFFFFFFF, 0)):
            vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, mode), (0xF4, threshold), (0xEC, active)]),
                                    states=ELEMENT_STATES, distances=(1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0), contributions=(2, 3, 4),
                                    counts=(1, 2, 3, 4, 5, 6, 7, 8)))
    for mode in (0, 6, 7):
        for threshold, active in ((1, 0), (2, 1), (5, 0), (100, 1)):
            vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, mode), (0xF4, threshold), (0xEC, active)]),
                                    states=[(0, 3, 0), (0, 4, 0), (0, 3, 1), (0, 4, 2)], distances=(100.0, 1.0, 1.0, 1.0),
                                    contributions=(0xFFFFFFFF, 3, 0x7FFFFFFF), counts=(0xFFFFFFFE, 9, 0x80000000)))
    for mode in (8, 9, 0xFFFFFFFF, 0x80000000):
        vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, mode), (0xF4, 0)]), states=ELEMENT_STATES[:3],
                                distances=(1.0, 1.0, 1.0)))
    for distances in ((36.0, 35.9, 36.1), (float("nan"), 0.0, 1e30), (0.0, -1.0, float("inf"))):
        vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, 0), (0xF4, 1), (0xEC, 0)]), states=ELEMENT_STATES[:3],
                                distances=distances))
    for hidden in (0, 1, 0x80, 0xFF, 2):
        vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, 0), (0xF4, 1)]), states=[(hidden, 0, 0), (0, 0, 0)],
                                distances=(1.0, 1.0)))
    vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, 0), (0xF4, 0), (0xEC, 0)]), states=[]))
    vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, 0), (0xF4, 0), (0xEC, 1)]), states=[]))
    vectors.append(gate_run(read, 0x00639104, 452, obj=gate_object([(0xF0, 0), (0xF4, 1), (0xEC, 1)]), states=[]))
    return vectors


# ------------------------------------------------------------------------------------------------ the switch latch and the child link helpers

def latch_object(fields=(), vtable_value=LATCH_VT):
    """A latch object image."""
    base = [(0, vtable_value), (4, 0x99887766), (0x98, 0), h(0xA8, 0x1234), h(0xB4, 0x0007)]
    return LATCH, build(0xB8, base + list(fields), 0x6C)


def latch_stubs(alloc=0):
    """Every callee of the latch functions."""
    return [Stub(0x007BA1F0, regs=("ecx",)), Stub(0x005C2F74, args=1), Stub(0x005CABA4, args=1, ret=[alloc]),
            Stub(0x00639440, regs=("ecx",), args=2, pop=8), Stub(0x00816E78, args=2)]


def latch_run(read, entry, size, obj=None, ecx=LATCH, stack=(), alloc=0, parent=0x77665544):
    """One latch vector."""
    regions = [obj or latch_object(), (0xACA350, dword(parent))]
    return run(read, entry, size, regions, latch_stubs(alloc), ecx=ecx, stack=stack, **cells(allocation=[alloc]))


def latch_vectors(read):
    """The latch functions."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(latch_run(read, 0x00639324, 33, stack=[flags]))
    for hold in (0, 1, 0xFFFFFFFF, 0x100):
        for flag, value in ((0x1234, 7), (0, 0), (0xFFFF, 0xFFFF), (0x100, 0x8000), (0x7FFF, 0x7FFF), (0x8000, 0xFFFE), (5, 0x12345678)):
            for vt in (LATCH_VT, 0xDEADBEEF):
                if vt != LATCH_VT and (flag, value) != (0x1234, 7):
                    continue
                vectors.append(latch_run(read, 0x00639348, 121, obj=latch_object([(0x98, hold), h(0xA8, flag), (0xB4, value)], vt)))
    for alloc in (LATCH, 0):
        for spawn in (0x40700000, 0, 0xFFFFFFFF):
            vectors.append(latch_run(read, 0x006393C4, 127, ecx=0, stack=[spawn], alloc=alloc, parent=0x40800000 + spawn % 0x100))
    return vectors


def link_helper_vectors(read):
    """The child link helpers."""
    vectors = []
    for fill_value in (0x33, 0x00):
        vectors.append(run(read, 0x006384B8, 31, [(0xA8F14C, fill(12, fill_value))], []))
    child = 0x40240000
    for entry, size in ((0x006384D8, 86), (0x00638530, 83)):
        for scale in ((1.0, 2.0, 3.0), (0.0, -1.0, 1e30), (float("nan"), 7.5, 0.125)):
            owner = build(0x340, [f(0x38, 1.5), f(0x3C, -2.5), f(0x40, 9.0), (0x5C, 0x1111), (0x60, 0x2222), (0x64, 0x3333), f(0x68, scale[0]),
                                  f(0x6C, scale[1]), f(0x70, scale[2]), (0x33C, child)], 0x4D)
            regions = [(OBJ + 0x30, owner[0x30:0x80]), (OBJ + 0x33C, dword(child)), (child, build(0x30, [], 0x6E))]
            vectors.append(run(read, entry, size, regions, [], ecx=OBJ))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("006384B8_child_link.json", link_helper_vectors(read))
    write("00638584_switch_blast.json", blast_other_vectors(read) + link_vectors(read) + blast_update_vectors(read))
    write("00638EF8_key_count_gate.json", gate_vectors(read))
    write("00639324_switch_latch.json", latch_vectors(read))
