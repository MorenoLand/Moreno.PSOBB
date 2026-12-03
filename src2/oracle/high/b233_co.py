"""Batch 233, tag co: 0x00672208..0x00673264, the lobby scenery objects: the main scene object (vtable 0xB35EA8), the niji sprite object (0xB35F50), the rainbow model object (0xB36020),
the stained glass model object (0xB360F0) and the twin sprite object (0xB361C0), with their factories, fade steps and resource loaders.

The callees outside the range are logging stubs; the functions inside the range run for real (a factory runs its constructor, the constructors run the stage and state functions). The vtable slot 5
at the class vtables holds 0x007BA33C in the image, so the spawn record call is stubbed there. The deleting destructor the main scene's release function calls through the object vtable is stubbed at two
made-up addresses. Every float vector stays on quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40400000
SPRITE = 0x40500000
SPRITE2 = 0x40510000
ARCHIVE = 0x40600000
TABLE = 0x40610000
VTABLE_A = 0x40700000
VTABLE_B = 0x40710000
OBJECT_A = 0x40720000
OBJECT_B = 0x40730000
FUNCTION_A = 0x0068A000
FUNCTION_B = 0x0068A100
CHAIN = 0x40800000
SPAWN = 0x40900000
PARENT = 0x40280000

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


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


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(fb(v)) for v in values))


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00672208_lobby_main_scene.json", main_scene_vectors())
    write("00672618_lobby_niji_sprite.json", niji_vectors())
    write("00672AE8_lobby_rainbow_model.json", rainbow_vectors())
    write("00672E58_lobby_stendglass_model.json", stendglass_vectors())
    write("006731A8_lobby_twin_sprite.json", twin_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# Shared stubs and regions.

def base_stubs(alloc=OBJ):
    """The callees of a factory and a constructor that every class shares: the allocation, the map object base and the vtable slot 5 function."""
    return [Stub(0x5CABA4, args=1, ret=[alloc]), Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)]


def class_globals(descriptor, slot):
    """The parent global, the descriptor global and the vtable slot 5 the constructors read."""
    return [words(0xACA350, PARENT), (descriptor, image(descriptor, 4)), (slot, image(slot, 4))]


def sprite_cells(**cells):
    """The cells of a sprite object."""
    return dict(cells)


# ----------------------------------------------------------------------------------------------------------------------
# The main scene object.

MAIN_GLOBALS = 0xA8FDF0


def main_object_regions(kind=3, seed=0xEE):
    """The object, its globals and the constants the main scene object reads."""
    return [(OBJ, blob(0xE0, {0x84: kind, 0xD2: ("h", 0x7777)}, seed))] + class_globals(0x9C9774, 0xB35EBC)


def main_construct_stubs(alloc=OBJ, sprites=(SPRITE, SPRITE2)):
    """The callees of the main scene object's factory and constructor."""
    return base_stubs(alloc) + [
        Stub(0x509590, args=2, ret=list(sprites)), Stub(0x508EFC, regs=("ecx",), args=1, pop=4), Stub(0x508F48, regs=("ecx",)),
        Stub(0x671E1C, regs=("ecx",)), Stub(0x671ED4, regs=("ecx",)),
        Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B999C, args=1), Stub(0x7B4F54, regs=("ecx",))]


def main_scene_vectors():
    """0x00672208, 0x00672254, 0x006722D0, 0x00672410 and 0x006724B4."""
    vectors = []
    # Releasing the globals: each of the two scene objects and the archive may be present or zero.
    for mask in range(8):
        objects = [(0xA8FDF4, OBJECT_A, VTABLE_A, FUNCTION_A), (0xA8FDF0, OBJECT_B, VTABLE_B, FUNCTION_B)]
        regions = [words(0xA8FDF0, OBJECT_B if mask & 2 else 0, OBJECT_A if mask & 1 else 0, 0x13572468), words(0xA8FE08, ARCHIVE if mask & 4 else 0)]
        regions += [(OBJECT_A, blob(0x20, {0: VTABLE_A})), (OBJECT_B, blob(0x20, {0: VTABLE_B})),
                    (VTABLE_A, blob(0x20, {0: FUNCTION_A, 4: 0x1111})), (VTABLE_B, blob(0x20, {0: FUNCTION_B, 4: 0x2222}))]
        stubs = [Stub(FUNCTION_A, regs=("ecx",), args=1, pop=4), Stub(FUNCTION_B, regs=("ecx",), args=1, pop=4), Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(0x672208, 74, regions, stubs))
    # The factory, which runs the constructor and the stage word for real.
    for alloc in (OBJ, 0):
        vectors.append(run(0x672254, 0x25F, main_object_regions(kind=5), main_construct_stubs(alloc), stack=[SPAWN]))
    # The constructor: the sprites that fail to be created, and every kind.
    for sprites in ((SPRITE, SPRITE2), (0, SPRITE2), (SPRITE, 0), (0, 0)):
        vectors.append(run(0x6722D0, 319, main_object_regions(kind=4), main_construct_stubs(OBJ, sprites), ecx=OBJ, stack=[PARENT + 0x10, SPAWN + 0x20]))
    for kind in (0, 1, 2, 9, 10, 0xFFFFFFFF, 0x80000000):
        vectors.append(run(0x6722D0, 319, main_object_regions(kind=kind), main_construct_stubs(), ecx=OBJ, stack=[PARENT, SPAWN]))
    # The stage word on its own.
    for kind in (0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 0x10001, 0xFFFFFFFF):
        vectors.append(run(0x672410, 163, main_object_regions(kind=kind), ecx=OBJ))
    # The loader: the chains below the four archive models, with a working allocation and without one.
    for alloc, textures in ((ARCHIVE, 0x40A00000), (0, 0), (ARCHIVE, 0)):
        regions, models = model_chains()
        regions.append(words(0xA8FDF0, 0x11111111, 0x22222222, 0x33333333, 0x44444444, 0x55555555, 0x66666666, 0x77777777))
        stubs = [Stub(0x8581C5, args=1, ret=[alloc]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x671000, ret=[textures]),
                 Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x66F3D4, args=3, ret=[0xAAAA0001, 0xBBBB0002])]
        vectors.append(run(0x6724B4, 353, regions, stubs))
    return vectors


def model_chains():
    """The four archive models the loader walks: 6 (seven hops), 2 (four hops), 6 and 2 again, each a chain of blocks (+0x2C then +0x30) with a payload at +4."""
    regions, models = [], []
    for k, hops in enumerate((7, 4, 7, 4)):
        base = CHAIN + 0x1000 * k
        nodes = [base + 0x100 * j for j in range(hops + 1)]
        regions.append((nodes[0], blob(0x80, {0x2C: nodes[1]})))
        for j in range(1, hops + 1):
            cells = {4: 0x5000 + 0x100 * k + j, 0x34: 0xC0DE0000 + j}
            if j < hops:
                cells[0x30] = nodes[j + 1]
            regions.append((nodes[j], blob(0x80, cells)))
        models.append(nodes[0])
    return regions, models


# ----------------------------------------------------------------------------------------------------------------------
# The niji sprite object.

NIJI_CONSTANTS = (0x93A7C4, 0x14)
STAGE_TARGETS = {1: 1, 2: 5, 3: 7, 4: 3, 5: 9, 6: 8, 7: 4, 8: 0xA, 9: 0xB}


def niji_regions(cells=None, sprite_cells=None, extra=()):
    """The niji object, its sprite and the globals it reads."""
    object_cells = {0x84: 3, 0x88: 0, 0x8C: 0, 0x68: 10.0, 0x70: 0.0, 0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0xC8: 0, 0xCC: 0.5, 0xD0: 0, 0xD4: SPRITE}
    object_cells.update(cells or {})
    regions = [(OBJ, blob(0xD8, object_cells)), (SPRITE, blob(0x60, {8: ("h", 0x1234), 0x44: 0x44444444, 0x48: 0x48484848} | (sprite_cells or {})))]
    regions += class_globals(0x9C97C0, 0xB35F64)
    regions.append((NIJI_CONSTANTS[0], image(*NIJI_CONSTANTS)))
    return regions + list(extra)


def state_stubs(stage=0):
    """The callees of the niji state function."""
    return [Stub(0x671D78, ret=[stage]), Stub(0x508D4C, regs=("ecx",), args=1, pop=4), Stub(0x508EFC, regs=("ecx",), args=1, pop=4), Stub(0x508DB8, regs=("ecx",), args=1, pop=4)]


def niji_construct_stubs(alloc=OBJ, sprite=SPRITE, stage=0):
    """The callees of the niji factory and constructor."""
    return base_stubs(alloc) + [Stub(0x509590, args=2, ret=[sprite])] + state_stubs(stage)


def niji_vectors():
    """0x00672618, 0x0067263C, 0x006726B0, 0x0067272C, 0x006727C4 and 0x006729D0."""
    vectors = []
    destroy_stubs = lambda: [Stub(0x6131F4, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        for sprite_word in (0x0000, 0xFFFE):
            vectors.append(run(0x672618, 33, niji_regions(sprite_cells={8: ("h", sprite_word)}), destroy_stubs(), ecx=OBJ, stack=[flags]))
        vectors.append(run(0x672618, 33, niji_regions(cells={0xD4: 0}), destroy_stubs(), ecx=OBJ, stack=[flags]))
    for cells in ({}, {0xD4: 0}):
        vectors.append(run(0x67263C, 113, niji_regions(cells=cells), destroy_stubs(), ecx=OBJ))
    for alloc in (OBJ, 0):
        vectors.append(run(0x6726B0, 0x7C + 0x20, niji_regions(cells={0x84: 2, 0x68: 600.0, 0x70: 3.0, 0x88: 1}), niji_construct_stubs(alloc, SPRITE, 7), stack=[SPAWN]))
    for sprite in (SPRITE, 0):
        for stage in (0, 7):
            vectors.append(run(0x67272C, 150, niji_regions(cells={0x84: 3, 0x68: 33.9}), niji_construct_stubs(OBJ, sprite, stage), ecx=OBJ, stack=[PARENT + 4, SPAWN + 8]))
    # The state function: every kind, the frame clamp, the flag selection and the stage compare.
    kinds = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 0xFFFFFFFF, 0x80000000]
    for kind in kinds:
        target = STAGE_TARGETS.get(kind, 0)
        for stage in (target, target ^ 1):
            vectors.append(run(0x6727C4, 522, niji_regions(cells={0x84: kind}), state_stubs(stage), ecx=OBJ))
    frames = [0.0, -3.5, -0.5, 1.9, 100.7, 575.9, 576.0, 576.5, 1e12, -1e12, NAN, INF, 0xFF800000]
    for frame in frames:
        vectors.append(run(0x6727C4, 522, niji_regions(cells={0x68: fb(frame)}), state_stubs(), ecx=OBJ))
    modes = [-1.0, -0.0, NAN, 0xFF800000, 0.0, 0.5, 1.0, 1.99, 2.0, 2.9, 3.0, 3.5, 4.0, INF, 3.0e9]
    for mode in modes:
        for first, second in ((0, 0), (1, 1), (1, 0), (0, 1), (2, 7)):
            vectors.append(run(0x6727C4, 522, niji_regions(cells={0x70: fb(mode), 0x88: first, 0x8C: second}), state_stubs(), ecx=OBJ))
    vectors.append(run(0x6727C4, 522, niji_regions(cells={0xD4: 0, 0x70: 2.0, 0x88: 1, 0x8C: 1}), state_stubs(), ecx=OBJ))
    vectors.append(run(0x6727C4, 522, niji_regions(cells={0xD4: 0, 0x70: -1.0}), state_stubs(), ecx=OBJ))
    # The step: the debug display, then each phase.
    step_stubs = lambda debug=0, stages=(0,): [Stub(0x4F7C84, ret=[debug]), Stub(0x671D78, ret=list(stages)), Stub(0x508F48, regs=("ecx",))]
    vectors.append(run(0x6729D0, 278, niji_regions(cells={0xC8: 2}), step_stubs(1), ecx=OBJ))
    vectors.append(run(0x6729D0, 278, niji_regions(cells={0xC8: 0}), step_stubs(1), ecx=OBJ))
    for debug in (0, 2, 0xFFFFFFFF):
        for stage in (0, 5):
            for sprite in (SPRITE, 0):
                vectors.append(run(0x6729D0, 278, niji_regions(cells={0xC8: 0, 0xD0: 5, 0xD4: sprite}), step_stubs(debug, (stage,)), ecx=OBJ))
    alphas = [0.0, 0.25, 0.5, 0.85, 0.8999999761581421, 0.9, 0.95, 1.0, 2.0, -0.5, -0.1, NAN, INF, 0xFF800000]
    for alpha in alphas:
        for sprite in (SPRITE, 0):
            vectors.append(run(0x6729D0, 278, niji_regions(cells={0xC8: 2, 0xCC: fb(alpha), 0xD4: sprite}), step_stubs(), ecx=OBJ))
    alphas = [0.0, 0.05, 0.1, 0.1000000015, 0.15, 0.5, 1.0, 3.0, -1.0, NAN, INF, 0xFF800000]
    for alpha in alphas:
        for sprite in (SPRITE, 0):
            vectors.append(run(0x6729D0, 278, niji_regions(cells={0xC8: 1, 0xCC: fb(alpha), 0xD4: sprite}), step_stubs(), ecx=OBJ))
    for phase in (3, 4, 0xFFFFFFFF, 0x80000000):
        for stage in (0, 5):
            vectors.append(run(0x6729D0, 278, niji_regions(cells={0xC8: phase, 0xD0: 5}), step_stubs(0, (stage,)), ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The rainbow model object.

RAINBOW_CONSTANTS = (0x93A7E0, 0x10)


def archive_regions(archive_global, model=0x40B00000, textures=0x40B10000):
    """The archive a model object takes its model and texture list from: +0x42C points to a table whose +8 and +0xC hold them."""
    return [words(archive_global, ARCHIVE), (ARCHIVE, blob(0x440, {0x42C: TABLE})), (TABLE, blob(0x20, {8: model, 0xC: textures}))]


def model_object_regions(constants, descriptor, slot, cells=None):
    """A model object (+0xC8 phase, +0xCC alpha) with its class globals and constants."""
    object_cells = {0x24: 0x1111, 0x34: 0x2222, 0x38: 1.5, 0x3C: 2.5, 0x40: 3.5, 0x60: 0x4000, 0x84: 1, 0xC8: 0, 0xCC: 0.5, 0xD0: 0}
    object_cells.update(cells or {})
    return [(OBJ, blob(0xD8, object_cells)), (constants[0], image(*constants))] + class_globals(descriptor, slot)


def delete_stubs():
    """The callees of the deleting destructors."""
    return [Stub(0x6131F4, regs=("ecx",)), Stub(0x5C2F74, args=1)]


def archive_delete_vectors(entry, size, archive_global, regions_for):
    """The resource release function: with and without an archive."""
    vectors = []
    for archive in (ARCHIVE, 0):
        regions = [words(archive_global, archive)] + regions_for
        vectors.append(run(entry, size, regions, [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    return vectors


def loader_vectors(entry, size, archive_global, mode_stubs, extra_regions=(), textures_global=None):
    """A resource loader: the allocation works or fails."""
    vectors = []
    for alloc in (ARCHIVE, 0):
        stubs = [Stub(0x8581C5, args=1, ret=[alloc]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)] + list(mode_stubs)
        regions = [words(archive_global, 0x99999999)] + list(extra_regions)
        vectors.append(run(entry, size, regions, stubs))
    return vectors


def rainbow_vectors():
    """0x00672AE8, 0x00672B0C, 0x00672B5C, 0x00672B7C, 0x00672BF8, 0x00672CB8, 0x00672D6C and 0x00672DD4."""
    vectors = []
    regions = lambda **cells: model_object_regions(RAINBOW_CONSTANTS, 0x9C97DC, 0xB36034, cells)
    for flags in (0, 1, 2, 3, 0xFFFFFFFF):
        vectors.append(run(0x672AE8, 33, regions(), delete_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x672B0C, 77, regions(), delete_stubs(), ecx=OBJ))
    vectors += archive_delete_vectors(0x672B5C, 30, 0xA8FE14, [])
    construct_stubs = lambda alloc=OBJ, event=1: base_stubs(alloc) + [Stub(0x671040, ret=[event])]
    construct_regions = lambda: regions() + archive_regions(0xA8FE14)
    for alloc in (OBJ, 0):
        vectors.append(run(0x672B7C, 0x7C + 0xC0, construct_regions(), construct_stubs(alloc), stack=[SPAWN]))
    for event in (0, 1, 2):
        vectors.append(run(0x672BF8, 191, construct_regions(), construct_stubs(OBJ, event), ecx=OBJ, stack=[PARENT + 4, SPAWN + 4]))
    # The step.
    step_stubs = lambda four=0, two=0: [Stub(0x671024, ret=[four]), Stub(0x671008, ret=[two])]
    for four in (0, 1, 2):
        vectors.append(run(0x672CB8, 178, regions(), step_stubs(four), ecx=OBJ))
    for two in (0, 1, 0x100):
        for phase in (3, 4, 0xFFFFFFFF):
            vectors.append(run(0x672CB8, 178, model_object_regions(RAINBOW_CONSTANTS, 0x9C97DC, 0xB36034, {0xC8: phase}), step_stubs(0, two), ecx=OBJ))
    for alpha in (0.0, 0.25, 0.85, 0.8999999761581421, 0.9, 0.95, 1.0, -0.5, NAN, INF):
        vectors.append(run(0x672CB8, 178, model_object_regions(RAINBOW_CONSTANTS, 0x9C97DC, 0xB36034, {0xC8: 2, 0xCC: fb(alpha)}), step_stubs(), ecx=OBJ))
    for alpha in (0.0, 0.05, 0.1, 0.1000000015, 0.15, 0.5, 1.0, -1.0, NAN, INF):
        vectors.append(run(0x672CB8, 178, model_object_regions(RAINBOW_CONSTANTS, 0x9C97DC, 0xB36034, {0xC8: 1, 0xCC: fb(alpha)}), step_stubs(), ecx=OBJ))
    # The draw.
    draw_stubs = lambda: [Stub(0x82DBAC), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                          Stub(0x82FA0C, regs=("ecx",), args=3, pop=12), Stub(0x831758, regs=("ecx",)), Stub(0x82DA80), Stub(0x82DAB0)]
    for phase in (0, 1, 2, 3, 4, 0xFFFFFFFF):
        for alpha in (0.5, 0.0, NAN):
            vectors.append(run(0x672D6C, 102, model_object_regions(RAINBOW_CONSTANTS, 0x9C97DC, 0xB36034, {0xC8: phase, 0xCC: fb(alpha)}), draw_stubs(), ecx=OBJ))
    vectors += loader_vectors(0x672DD4, 131, 0xA8FE14, [])
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The stained glass model object.

GLASS_CONSTANTS = (0x93A828, 0x10)


def stendglass_vectors():
    """0x00672E58, 0x00672E7C, 0x00672ECC, 0x00672EEC, 0x00672F68, 0x0067300C, 0x00673054 and 0x00673114."""
    vectors = []
    regions = lambda **cells: model_object_regions(GLASS_CONSTANTS, 0x9C97F8, 0xB36104, cells)
    with_cells = lambda cells: model_object_regions(GLASS_CONSTANTS, 0x9C97F8, 0xB36104, cells)
    for flags in (0, 1, 2, 3, 0xFFFFFFFF):
        vectors.append(run(0x672E58, 33, regions(), delete_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x672E7C, 77, regions(), delete_stubs(), ecx=OBJ))
    vectors += archive_delete_vectors(0x672ECC, 30, 0xA8FE24, [])
    construct_regions = lambda cells=None: with_cells(cells) + archive_regions(0xA8FE24) + [words(0xA8FE20, 0x40C00000)]
    construct_stubs = lambda alloc=OBJ, event=1: base_stubs(alloc) + [Stub(0x670FB8, ret=[event])]
    for alloc in (OBJ, 0):
        vectors.append(run(0x672EEC, 0x7C + 0x40, construct_regions({0x84: 3}), construct_stubs(alloc, 1), stack=[SPAWN]))
    for kind in (0, 1, 0xFFFFFFFF, 0x80000000, 7):
        for event in (0, 1, 2):
            vectors.append(run(0x672F68, 162, construct_regions({0x84: kind}), construct_stubs(OBJ, event), ecx=OBJ, stack=[PARENT, SPAWN]))
    for kind in (0, 1, 5, 0xFFFFFFFF, 0x80000000):
        for event in (0, 1):
            vectors.append(run(0x67300C, 72, with_cells({0x84: kind}), [Stub(0x670FB8, ret=[event])], ecx=OBJ))
    step_stubs = lambda debug=0, events=(0,): [Stub(0x4F7C84, ret=[debug]), Stub(0x670FB8, ret=list(events))]
    for phase in (0, 3, 4, 0xFFFFFFFF):
        for event in (0, 1):
            for debug in (0, 1):
                vectors.append(run(0x673054, 191, with_cells({0xC8: phase, 0xD0: 1}), step_stubs(debug, (event,)), ecx=OBJ))
    for alpha in (0.0, 0.25, 0.85, 0.8999999761581421, 0.9, 0.95, 1.0, -0.5, NAN, INF):
        vectors.append(run(0x673054, 191, with_cells({0xC8: 2, 0xCC: fb(alpha)}), step_stubs(), ecx=OBJ))
    for alpha in (0.0, 0.05, 0.1, 0.1000000015, 0.15, 0.5, 1.0, -1.0, NAN, INF):
        vectors.append(run(0x673054, 191, with_cells({0xC8: 1, 0xCC: fb(alpha)}), step_stubs(), ecx=OBJ))
    for alloc, textures in ((ARCHIVE, 0x40C00000), (0, 0)):
        stubs = [Stub(0x8581C5, args=1, ret=[alloc]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x671000, ret=[textures])]
        vectors.append(run(0x673114, 148, [words(0xA8FE20, 0x88888888, 0x99999999)], stubs))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The twin sprite object.

def twin_vectors():
    """0x006731A8 and 0x006731CC."""
    vectors = []
    regions = lambda first, second, words_=(0x1234, 0x4321): [
        (OBJ, blob(0xE0, {0xD4: first, 0xD8: second})), (SPRITE, blob(0x20, {8: ("h", words_[0])})), (SPRITE2, blob(0x20, {8: ("h", words_[1])}))]
    stubs = lambda: [Stub(0x6131F4, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for first, second in ((SPRITE, SPRITE2), (0, SPRITE2), (SPRITE, 0), (0, 0)):
        vectors.append(run(0x6731CC, 149, regions(first, second, (0xFFFE, 0x0000)), stubs(), ecx=OBJ))
        for flags in (0, 1, 2, 3, 0xFFFFFFFF):
            vectors.append(run(0x6731A8, 33, regions(first, second), stubs(), ecx=OBJ, stack=[flags]))
    return vectors
