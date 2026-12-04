"""Batch 221, tag bp: 0x0065E294..0x0065F170, the flag gated motion object (vtable 0xB332D8) and the fade key motion object (vtable 0xB333E0).

The two factories (0x0065E540 and 0x0065EC80) are not in the function table. The factories run the real constructors, the deleting destructors the real
destructors, 0x0065E388 the real 0x0065E3D4 and 0x0065E3A4, 0x0065E450 the real 0x0065E508 and 0x0065E8B8 the real draw body. The draw checks, the animator
and the fade member virtuals are patched stubs behind a test vtable.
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
TEX = 0x40330000
MODEL_A = 0x40340000
MODEL_B = 0x40350000
MOTION_A = 0x40360000
MOTION_B = 0x40370000
ANIM = 0x40380000
ANIM_VT = 0x40381000
FADE_VT = 0x40382000
CAMERA = 0x40450000
PARTS = 0x40500000
VT_CUSTOM = 0x40800000
CHECK_FN = 0x00700030
ANIM_SLOT4 = 0x00700040
ANIM_SLOTC = 0x00700050
ANIM_SLOT10 = 0x00700060
ANIM_DELETE = 0x00700070
FADE_V18 = 0x00700090
FADE_V1C = 0x007000A0
SLOT48 = 0x007000B0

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


def vtable_region(base=VT_CUSTOM, cells=None):
    """A vtable region."""
    return base, blob(0x80, cells or {}, 0)


def model_regions(count, base=MODEL_A, parts=PARTS):
    """A model whose +0x2C starts a chain of count parts (id 0xA0+i at +4, next at +0x30)."""
    regions = [(base, blob(0x40, {0x2C: parts if count else 0}))]
    for index in range(count):
        following = parts + 0x100 * (index + 1) if index + 1 < count else 0
        regions.append((parts + 0x100 * index, blob(0x40, {4: 0xA0 + index, 0x30: following})))
    return regions


def table_region(address, length, patches=None):
    """An image table with dword (offset: bits) patches."""
    data = bytearray(image(address, length))
    for offset, value in (patches or {}).items():
        struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return address, bytes(data)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0065E294_flag_gated_motion_lifecycle.json", flag_gated_lifecycle_vectors())
    write("0065E320_flag_gated_motion_behavior.json", flag_gated_behavior_vectors())
    write("0065E7EC_fade_key_motion_lifecycle.json", fade_key_lifecycle_vectors())
    write("0065E8B8_fade_key_motion_draw.json", fade_key_draw_vectors())
    write("0065EBEC_fade_key_motion_steps.json", fade_key_step_vectors())
    write("0065EF3C_fade_key_motion_loader.json", fade_key_loader_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The flag gated motion object.

def destroy_stubs():
    """The callees of both destructors (the base destructor differs, see below)."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def flag_destroy_stubs():
    """The callees of the flag gated motion object destructor."""
    return destroy_stubs() + [Stub(0x007B4AEC, regs=("ecx",))]


def flag_ctor_stubs(alloc=NEW, models=(MODEL_A, MODEL_B), motion=MOTION_A):
    """The callees of the flag gated motion object constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x007B4B48, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models)), Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=motion),
            Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B4F54, regs=("ecx",)), Stub(0x007B999C, args=1)]


def flag_ctor_regions(projection=1.0, switch=0x12345678, variant=0, chain=2, archive=ARCH, extra=()):
    """The memory of the constructor: the object the base constructor left, the spawn record, the globals and tables it reads."""
    spawn = bytearray(0x40)
    for index in range(0x40):
        spawn[index] = (0x31 + 7 * index) & 0xFF
    return ([(NEW, blob(0x100, {0x68: projection, 0x84: switch, 0x8C: variant, 0x30: 0x100, 0xAC: 0x77, 0xB0: 0x88, 0xB8: 0x99})), (SPAWN, bytes(spawn)),
             (0xACA350, dword(PARENT)), (0x9C8698, image(0x9C8698, 8)), (0xB332EC, dword(0x007BA33C)), (0xA8F9B8, dword(archive)),
             table_region(0x938C70, 0x40), (0x9C8400, image(0x9C8400, 0x300))] + model_regions(chain) + [(MODEL_B, blob(0x40))] + list(extra))


def flag_gated_lifecycle_vectors():
    """The destructors, the factory and the constructor."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001):
        vectors.append(run(0x0065E294, 33, [obj({0: 0x11111111})], flag_destroy_stubs(), stack=[flags]))
    vectors.append(run(0x0065E2B8, 102, [obj({0: 0x11111111})], flag_destroy_stubs()))
    for alloc in (NEW, 0):
        vectors.append(run(0x0065E540, 124, flag_ctor_regions(), flag_ctor_stubs(alloc=alloc), stack=[SPAWN]))
    for projection in (0.0, 1.0, 2.9, 3.0, 3.5, 100.0, -0.5, -1.0, -100.0, 3e9, -3e9, NAN, float("inf"), float("-inf"), 2147483648.0, -2147483648.0, 0x80000001, 0x7F7FFFFF):
        vectors.append(run(0x0065E5BC, 560, flag_ctor_regions(projection), flag_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    for variant in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE, 0x80000000, 0x7FFFFFFF, 0x80000001, 0x100, 0xFFFFFF01):
        vectors.append(run(0x0065E5BC, 560, flag_ctor_regions(2.0, variant=variant), flag_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    for chain in (0, 1, 3, 11, 12, 13, 14):
        vectors.append(run(0x0065E5BC, 560, flag_ctor_regions(1.0, variant=1, chain=chain), flag_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    for switch in (0, 1, 0xFFFF, 0x10000, 0xFFFFFFFF):
        vectors.append(run(0x0065E5BC, 560, flag_ctor_regions(0.0, switch=switch, archive=0), flag_ctor_stubs(motion=0), ecx=NEW, stack=[PARENT, SPAWN]))
    return vectors


def flag_check_vector(mode, second, distance, check, word=0x1234):
    """One run of the 0x0065E320 draw check."""
    regions = [obj({0x1E: ("h", word)}), (0xA16380, dword(mode)), (0xA48A54, dword(CAMERA)), (CAMERA, blob(0x200, {0x178: 5.0, 0x17C: 6.0, 0x180: 7.0}))]
    stubs = [Stub(0x0078EA50, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits([distance])), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=check)]
    return run(0x0065E320, 104, regions, stubs, stack=[0x43960000, bits([second])[0]])


def update_vector(entry, size, state, switch, frame, frames, step=0.9, ident=0xBEEF):
    """One run of the update (0x0065E388) or of one of its two states (0x0065E3D4, 0x0065E3A4)."""
    regions = [obj({0xAC: state, 0xB0: frame, 0xBA: ("h", ident), 0xC4: MOTION_A}), (MOTION_A, blob(0x10, {4: frames})), table_region(0x938C70, 0x40, {0x1C: step})]
    stubs = [Stub(0x00816EEC, args=1, ret=switch), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8)]
    return run(entry, size, regions, stubs)


def flag_draw_stubs(check=1):
    """The callees of the flag gated motion object draws."""
    return [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x0081A588, args=2), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0),
            Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00831758, regs=("ecx",)), Stub(0x0082DBAC),
            Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x0082DAB0), Stub(0x0082DA80)]


def flag_draw_object(state, frame=0x55, yaw=0x1234, position_frame=2.5):
    """A drawable object whose vtable holds the draw check; the twelve part pointers are distinct."""
    cells = {0: VT_CUSTOM, 0xAC: state, 0xB8: ("h", frame), 0xBC: 0x40340000, 0xC0: 0x40350000, 0xC4: 0x40360000, 0xB0: position_frame, 0x60: yaw}
    for index in range(12):
        cells[0xC8 + 4 * index] = 0x40900000 + 0x100 * index
    return obj(cells)


def flag_gated_behavior_vectors():
    """The draw check, the update and its two states, and the two draws."""
    vectors = []
    for mode in (1, 0, 2, 0x10001, 0xFFFFFFFF):
        for word in (0, 1, 0x7FFF, 0x8000, 0xFFFF):
            if mode != 1 and word not in (0, 0x8000):
                continue
            vectors.append(flag_check_vector(mode, 20.0, 400.0, 1, word))
    for second in (20.0, 0.0, -20.0, 1e10, NAN, float("inf"), 0.1, 3e38):
        for distance in (0.0, 399.0, 400.0, 401.0, 1e30, NAN, float("inf"), -5.0):
            if second not in (20.0, NAN) and distance not in (400.0, 0.0):
                continue
            for check in (0, 1, 5):
                if check and distance not in (400.0, 401.0):
                    continue
                vectors.append(flag_check_vector(0, second, distance, check))
    # The update dispatch and the two states.
    for state in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        for switch in (0, 1, 2, 0x100, 0x101, 0xFF):
            if state not in (0, 1) and switch != 1:
                continue
            vectors.append(update_vector(0x0065E388, 27, state, switch, 1.5, 10))
    for entry, size in ((0x0065E3D4, 122), (0x0065E3A4, 47)):
        for switch in (0, 1, 2, 0x100, 0x101, 0xFF):
            vectors.append(update_vector(entry, size, 0x55, switch, 1.5, 10))
    for frame in (0.0, 1.5, 3.0, 8.0, 8.1, 8.5, 9.0, 9.1, -1.0, NAN, float("inf"), 1e30, 2147483648.0):
        for frames in (10, 0, 1, 2):
            if frame not in (0.0, 8.1, 8.5, 9.0, 9.1, NAN, float("inf")) and frames != 10:
                continue
            vectors.append(update_vector(0x0065E3D4, 122, 0, 1, frame, frames))
    for frames in (0x80000000, 0x80000001, 0x7FFFFFFF, 0xFFFFFFFF, 0xFFFFFFFE, 0x40000000):
        for frame in (0.0, 1.5, 3e9):
            vectors.append(update_vector(0x0065E3D4, 122, 0, 0, frame, frames))
    for step in (0.0, 1.0, -2.0, 0.9, 16777216.0, NAN, float("inf"), 0x7F7FFFFF):
        vectors.append(update_vector(0x0065E3D4, 122, 0, 1, 7.5, 9, step=step))
    for ident in (0, 0x1234, 0x8000, 0xFFFF):
        vectors.append(update_vector(0x0065E3D4, 122, 0, 1, 1.5, 10, ident=ident))
        vectors.append(update_vector(0x0065E3A4, 47, 1, 0, 1.5, 10, ident=ident))
    # The draws.
    texture = (0xA8F9BC, dword(TEX))
    vt = vtable_region(VT_CUSTOM, {0x24: CHECK_FN})
    for check in (0, 1, 2, 0xFFFFFFFF):
        for state in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
            if check == 0 and state:
                continue
            if check in (2, 0xFFFFFFFF) and state not in (0, 1):
                continue
            vectors.append(run(0x0065E450, 184, [flag_draw_object(state), vt, texture], flag_draw_stubs(check)))
    for frame in (0, 0x55, 0xFFFF):
        vectors.append(run(0x0065E450, 184, [flag_draw_object(0, frame), vt, texture], flag_draw_stubs(1)))
    vectors.append(run(0x0065E508, 55, [flag_draw_object(1), vt, texture], flag_draw_stubs(1)))
    vectors.append(run(0x0065E508, 55, [flag_draw_object(0, yaw=0xFFFFFFFF), vt, (0xA8F9BC, dword(0))], flag_draw_stubs(1)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The fade key motion object.

def fade_destroy_stubs():
    """The callees of the fade key motion object destructor."""
    return destroy_stubs() + [Stub(0x006111BC, regs=("ecx",)), Stub(0x006296C8, regs=("ecx",))]


def fade_ctor_stubs(alloc=NEW):
    """The callees of the fade key motion object constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x0062998C, regs=("ecx",), args=1, pop=4), Stub(0x0061120C, regs=("ecx",)), Stub(0x00629718, regs=("ecx",), args=1, pop=4),
            Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B4F54, regs=("ecx",)), Stub(0x00611408, regs=("ecx",))]


def fade_ctor_regions(identity=3, flags=0x100):
    """The memory of the constructor: the object the key base left, the spawn record, the type name, the frame word table and the collider template."""
    return [(NEW, blob(0x120, {0x8C: identity, 0x30: flags, 0xB8: 0x77, 0xEC: 0x88, 0xE8: ("h", 0x99), 0x10C: 0x11, 0x110: 0x22})), (SPAWN, blob(0x40)), (0xACA350, dword(PARENT)),
            (0x9C86F8, image(0x9C86F8, 8)), table_region(0x938CC0, 0x20), (0x9C86FC, image(0x9C86FC, 0x60))]


def fade_key_lifecycle_vectors():
    """The destructors, the update, the factory and the constructor."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001):
        vectors.append(run(0x0065E7EC, 33, [obj({0: 0x11111111})], fade_destroy_stubs(), stack=[flags]))
    vectors.append(run(0x0065E810, 123, [obj({0: 0x11111111})], fade_destroy_stubs()))
    update = [Stub(0x0061132C, regs=("ecx",)), Stub(0x006587B8, regs=("ecx",))]
    for depth in (0.0, 1.0, -0.2, 16777216.0, 1e30, NAN, float("inf"), float("-inf"), 0.1, 3e-39, -1e30):
        vectors.append(run(0x0065E88C, 41, [obj({0x110: depth}), table_region(0x938CD0, 0x20)], update))
    for step in (0.0, 1.0, -1e30, NAN, float("inf"), 16777216.0, 0x7F7FFFFF):
        vectors.append(run(0x0065E88C, 41, [obj({0x110: 0.5}), table_region(0x938CD0, 0x20, {0xC: step})], update))
    for alloc in (NEW, 0):
        vectors.append(run(0x0065EC80, 124, fade_ctor_regions(), fade_ctor_stubs(alloc), stack=[SPAWN]))
    for identity in (0, 1, 2, 3, 4, 5, 7, 8, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0x80000001, 0xFFFFFFFC):
        vectors.append(run(0x0065ECFC, 258, fade_ctor_regions(identity), fade_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    vectors.append(run(0x0065ECFC, 258, fade_ctor_regions(1, 0x80000000), fade_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    return vectors


def fade_globals(animator=ANIM, textures=TEX, frames=(0x40A00000, 0x40A10000, 0x40A20000), model_a=MODEL_A, model_b=MODEL_B, motion_a=MOTION_A, motion_b=MOTION_B, archive=ARCH):
    """The globals 0x00A8F9D8..0x00A8FA0B the draw, the steps and the release read."""
    return 0xA8F9D8, blob(0x34, {0x04: animator, 0x08: frames[0], 0x0C: frames[1], 0x10: frames[2], 0x14: 0xCCCC0001, 0x18: textures, 0x1C: motion_a, 0x20: motion_b,
                                  0x24: model_a, 0x28: model_b, 0x2C: archive}, 0)


def fade_draw_stubs(check=1, rng=1, fading=0, clear4=False, clear_c=False):
    """The callees of the fade key motion object draw."""
    return [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x006113A0, regs=("ecx",), args=1, pop=4, deref=[(0, 12)], ret=rng), Stub(0x00611374, regs=("ecx",), ret=fading),
            Stub(FADE_V18, regs=("ecx",)), Stub(FADE_V1C, regs=("ecx",)), Stub(0x0081A588, args=2), Stub(0x00829CC8, regs=("ecx",)),
            Stub(ANIM_SLOT4, regs=("ecx",), args=2, pop=8, stores=[(0xA8F9DC, 0)] if clear4 else []), Stub(ANIM_SLOTC, regs=("ecx",), args=1, pop=4, stores=[(0xA8F9DC, 0)] if clear_c else []),
            Stub(ANIM_SLOT10, regs=("ecx",)), Stub(0x00835F78, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00831758, regs=("ecx",)), Stub(0x0082DBAC), Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4),
            Stub(0x0082DAB0), Stub(0x0082DA80), Stub(0x0083603C)]


def fade_draw_regions(state=0, animator=ANIM, frame=1.5, flags=0x1, extra=()):
    """The memory of the draw: the object (vtable and fade vtable custom), the globals, the animator and its vtable."""
    cells = {0: VT_CUSTOM, 0xF0: FADE_VT, 0xD4: state, 0xB0: 2.25, 0xEC: 3.75, 0xE8: ("h", 0x55), 0x110: frame, 0x60: 0x1234}
    return ([obj(cells), vtable_region(VT_CUSTOM, {0x24: CHECK_FN}), vtable_region(FADE_VT, {0x18: FADE_V18, 0x1C: FADE_V1C}), fade_globals(animator),
             (ANIM, blob(0x10, {0: ANIM_VT}, 0)), (ANIM_VT, blob(0x20, {0: ANIM_DELETE, 4: ANIM_SLOT4, 0xC: ANIM_SLOTC, 0x10: ANIM_SLOT10}, 0)), (0xAF034C, dword(flags))] + list(extra))


def fade_key_draw_vectors():
    """The draw: the three gates, the fade branches, both states, the animator guards and the truncated float."""
    vectors = []
    for check in (0, 1, 2, 0xFFFFFFFF):
        for rng in (0, 1, 7):
            for fading in (0, 1, 2):
                for state in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
                    if check == 0 and (rng, fading, state) != (1, 0, 0):
                        continue
                    if rng == 0 and (check, fading, state) != (1, 0, 0):
                        continue
                    if check in (2, 0xFFFFFFFF) and (rng, fading, state) != (1, 1, 1):
                        continue
                    if rng == 7 and (check, fading, state) != (1, 1, 1):
                        continue
                    if state not in (0, 1) and (check, rng, fading) != (1, 1, 0):
                        continue
                    vectors.append(run(0x0065E8B8, 820, fade_draw_regions(state), fade_draw_stubs(check, rng, fading)))
    for fading in (0, 1):
        for state in (0, 1):
            vectors.append(run(0x0065E8B8, 820, fade_draw_regions(state, animator=0), fade_draw_stubs(1, 1, fading)))
            vectors.append(run(0x0065E8B8, 820, fade_draw_regions(state), fade_draw_stubs(1, 1, fading, clear4=True), clear4=1))
            vectors.append(run(0x0065E8B8, 820, fade_draw_regions(state), fade_draw_stubs(1, 1, fading, clear_c=True), clear_c=1))
    for frame in (0.0, 1.5, -1.5, 32767.0, 32768.0, 65535.0, 65536.0, 65537.0, -32769.0, -65536.0, 3e9, -3e9, NAN, float("inf"), float("-inf"), 2147483648.0, -2147483648.0, 0.99, -0.99):
        vectors.append(run(0x0065E8B8, 820, fade_draw_regions(0, frame=frame), fade_draw_stubs(1, 1, 1)))
    for flags in (0, 0x1000000, 0xFFFFFFFF, 0xFEFFFFFF):
        vectors.append(run(0x0065E8B8, 820, fade_draw_regions(1, flags=flags), fade_draw_stubs(1, 1, 0)))
    return vectors


def step_vector(entry, size, frame, step, second, frames_a, frames_b, motion_a=MOTION_A, motion_b=MOTION_B, fixup=True):
    """One run of a frame step: the frames at +0xB0 and +0xEC, the step at +0xB8, the two motions' word +4 and the fixup tables."""
    regions = [obj({0: VT_CUSTOM, 0xB0: frame, 0xB8: step, 0xEC: second}), vtable_region(VT_CUSTOM, {0x48: SLOT48}), (0xA8F9F4, dword(motion_a) + dword(motion_b)),
               (motion_a, blob(0x10, {4: frames_a})), (motion_b, blob(0x10, {4: frames_b})), table_region(0x938C98, 0x10)]
    return run(entry, size, regions, [Stub(SLOT48, regs=("ecx",))])


def fade_key_step_vectors():
    """The slot 0x60 handler, the release, the tuning initializer, the two frame steps and the two rewinds."""
    vectors = []
    handler = [Stub(0x00629A64, regs=("ecx",)), Stub(0x0061CDB0, args=2)]
    for identity in (0, 1, 2, 3, 4, 5, 7, 8, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFFFFFC):
        vectors.append(run(0x0065EBEC, 68, [obj({0x8C: identity, 0xE8: ("h", 0x99)}), table_region(0x938CC0, 0x20)], handler))
    stubs = [Stub(ANIM_DELETE, regs=("ecx",), args=1, pop=4), Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x00800B5C, args=1)]
    for animator in (ANIM, 0):
        for archive in (ARCH, 0):
            for textures in (TEX, 0):
                vectors.append(run(0x0065EC30, 80, [fade_globals(animator, textures, archive=archive), (ANIM, blob(0x10, {0: ANIM_VT}, 0)), (ANIM_VT, blob(0x20, {0: ANIM_DELETE}, 0))], stubs))
    vectors.append(run(0x0065EF1C, 31, [(0xA8F9C8, blob(0x20, {4: 0x11111111, 8: 0x22222222, 0xC: 0x33333333, 0x10: 0x44444444}))]))
    for frame in (0.0, 1.5, 5.0, 7.5, 8.0, 8.9, 9.0, 9.5, -3.0, NAN, float("inf"), 1e30):
        for step in (2.0, 0.0, -2.0, 0.5, 0x7F7FFFFF):
            if frame not in (0.0, 7.5, 8.0, 8.9, 9.0, NAN) and step != 2.0:
                continue
            vectors.append(step_vector(0x0065EE00, 75, frame, step, 0.0, 10, 4))
            vectors.append(step_vector(0x0065EE4C, 142, frame, step, 2.0 if frame != 5.0 else 0.0, 10, 4))
    for frames_a, frames_b in ((0, 0), (1, 1), (2, 3), (10, 4), (0x80000000, 0x80000001), (0xFFFFFFFF, 0xFFFFFFFE), (0x7FFFFFFF, 1)):
        for frame, second in ((0.0, 0.0), (1.5, 2.5), (3.0, 3.0), (3e9, -3e9), (NAN, 1.0), (1.0, NAN)):
            vectors.append(step_vector(0x0065EE00, 75, frame, 2.0, 0.0, frames_a, frames_b))
            vectors.append(step_vector(0x0065EE4C, 142, frame, 2.0, second, frames_a, frames_b))
    for frame, second in ((1.0, 2.0), (float("inf"), 1.0), (0.0, float("-inf"))):
        vectors.append(step_vector(0x0065EE4C, 142, frame, 0.5, second, 3, 3))
    for entry, callee in ((0x0065EEDC, 0x0062981C), (0x0065EEFC, 0x00629814)):
        for first, second in ((0.0, 0.0), (1.5, 2.5), (NAN, 0xFFFFFFFF)):
            vectors.append(run(entry, 32, [obj({0xB0: first, 0xEC: second})], [Stub(callee, regs=("ecx",))]))
    return vectors


def loader_stubs(alloc=NEW, mode=0, category=0, textures=0x40390000):
    """The callees of the resource loader."""
    return [Stub(0x00807AC0, ret=mode), Stub(0x00807DE4, ret=category), Stub(0x008581C5, args=1, ret=alloc), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
            Stub(0x008009DC, args=1, ret=textures), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[MODEL_A, MODEL_B]),
            Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=[MOTION_A, MOTION_B]), Stub(0x0078E9B0, args=2, ret=0x403A0000), Stub(0x0066F3D4, args=3, ret=ANIM)]


def fade_key_loader_vectors():
    """The resource loader: the three texture archive choices, the allocation failure and the part chains."""
    vectors = []
    seed = {0x04: 0x66, 0x08: 0x77, 0x0C: 0x88, 0x10: 0x99, 0x14: 0xAA, 0x18: 0xBB, 0x1C: 0xCC, 0x20: 0xDD, 0x24: 0xEE, 0x28: 0xFF, 0x2C: 0x11}

    def regions(session=0, chain=3):
        return [(0xA8F9D8, blob(0x34, seed, 0xAA)), (0xA9CD68, dword(session))] + model_regions(chain)

    for mode, category in ((0, 0), (0x1C, 0), (0x1D, 0), (0x1B, 0), (0x1E, 0), (0xFFFFFFFF, 0), (0, 1), (0, 2), (0x1C, 1), (0, 0x101), (0x1D, 7)):
        for session in (3, 0):
            if (mode, category) not in ((0, 0), (0x1C, 0), (0x1D, 0)) and session == 0:
                continue
            vectors.append(run(0x0065EF3C, 563, regions(session), loader_stubs(mode=mode, category=category)))
    for session in (2, 4, 0xFFFFFFFF):
        vectors.append(run(0x0065EF3C, 563, regions(session), loader_stubs()))
    for alloc in (0,):
        for mode, session in ((0, 3), (0, 0), (0x1C, 0)):
            vectors.append(run(0x0065EF3C, 563, regions(session), loader_stubs(alloc=alloc, mode=mode)))
    for chain in (0, 1, 2, 3, 4, 6):
        vectors.append(run(0x0065EF3C, 563, regions(3, chain), loader_stubs()))
    return vectors
