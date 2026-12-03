"""Batch 199, tag z: 0x00635484..0x00636344, the jungle rock (bm_o_rock_jungle.bml) field objects.

Two fading rock models (vtables 0x00B2C300 and 0x00B2C360, 0x00635484..0x00635B50 plus the factory 0x006358B8 that no function table
lists), the archive loader and constants (0x00635B6C, 0x006360B4), the collider obstacle that pushes objects away (vtable 0x00B2C420,
0x00635C80..0x00636068, 0x006360D4, 0x0063613C and the factory 0x00635D1C no function table lists) and the proximity object
(vtable 0x00B2C5C0, 0x006361A4..0x00636310).
"""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

FPU = {"fpcw": X87_DOUBLE}
NAN = 0x7FC00000
OBJ = 0x40200000
SPAWN = 0x40210000
MODEL = 0x40230000
NODE = 0x40240000
ARCH = 0x40220000
BLOCK = 0x40300000
OTHER = 0x40310000
PLAYER = 0x40380000
TEX = 0x40390000
EFFECT = 0x403A0000
FADE_VTABLE = 0xB06AA8
OUT_VECTOR = (0x3FA00000, 0x3F000000, 0xC0200000)
BOUNDS_FILL = bytes((i * 7 + 3) & 0xFF for i in range(0x60))
SPHERE_FILL = bytes((i * 5 + 0x41) & 0xFF for i in range(0x10))


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: value) cells; floats become single-precision bits."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def generate(read):
    """Write the five fixtures."""
    write("00635484_jungle_rock_model2.json", model2_vectors(read))
    write("006358B8_jungle_rock_model4.json", model4_vectors(read))
    write("00635B6C_jungle_rock_archive.json", archive_vectors(read))
    write("00635C80_jungle_rock_obstacle.json", obstacle_vectors(read))
    write("006361A4_jungle_rock_range.json", range_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------
# Shared stubs.

FREE = Stub(0x5C2F74, args=1)
APPLY_SPAWN = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)
FADE_CTOR = Stub(0x57713C, regs=("ecx",))
FADE_START = Stub(0x57739C, regs=("ecx",))
FADE_STEP = Stub(0x5771A4, regs=("ecx",))
INIT_COLLIDERS = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8)
UPDATE_COLLIDERS = Stub(0x7B999C, args=1)
REGISTER = Stub(0x7B4F54, regs=("ecx",))


def model_stub(model):
    """The archive model lookup."""
    return Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[model])


def handle_stub(handle):
    """The spawn handle creation: it reads the 0x3C byte record."""
    return Stub(0x65F960, args=1, ret=[handle], deref=[(0, 0x3C)])


def globals_region(archive, textures):
    """The archive and texture globals (0x00A8F0AC and 0x00A8F0B0)."""
    return (0xA8F0A0, blob(0x40, {0xC: textures, 0x10: archive}, 0x33))


def spawn_region(seed):
    """A spawn record body."""
    return (SPAWN, bytes((i * 13 + seed) & 0xFF for i in range(0x40)))


def tree(height):
    """The model with a node whose float +0x14 is height."""
    return [(MODEL, blob(0x40, {4: NODE}, 0xAB)), (NODE, blob(0x40, {0x14: height}, 0xCD))]


# ----------------------------------------------------------------------------------------------------------------------
# The fading rock models.

def fade_object(extra=None, fade_offset=0xBC, seed=0xEE):
    """An object with the fade vtable pointer in its fade controller."""
    cells = {fade_offset: FADE_VTABLE}
    cells.update(extra or {})
    return blob(0x110, cells, seed)


def fade_world(read, vtable, obj, extra=()):
    """The object, its vtable, the fade vtable and any extra regions."""
    return [(OBJ, obj), image(read, vtable, 0x50), image(read, FADE_VTABLE, 0x40)] + list(extra)


def construct_vectors(read, entry, size, vtable, base, fade_ctor_family, typename):
    """The constructor of one fading rock model."""
    vectors = []
    cases = [
        (0, 0.0, 0x1111, 0), (1, 1.5, 0x2222, TEX), (0xFF, -50.0, 0x3333, TEX), (0x100, 3.0e38, 0x4444, 0), (0xFFFFFFFF, -0.0, 0x5555, TEX),
        (0x7FFFFFFF, 50.0, 0x6666, 0), (0x80000000, 0.25, 0, TEX), (5, 1.0e-20, 0xFFFFFFFF, 0),
    ]
    for number, (kind, height, handle, texture) in enumerate(cases):
        obj = fade_object({0x84: kind}, 0xBC if fade_ctor_family == 2 else 0xB4)
        regions = fade_world(read, vtable, obj, [spawn_region(number), globals_region(ARCH, texture), image(read, 0x9C6440, 0x30)] + tree(height))
        stubs = [Stub(base, regs=("ecx",)), FADE_CTOR, APPLY_SPAWN, model_stub(MODEL), INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER,
                 handle_stub(handle), FADE_START]
        vectors.append(scenario(read, entry, size, regions, stubs, ecx=OBJ, stack=[SPAWN], registers=dict(FPU), models=[MODEL],
                                handle=[handle]))
    return vectors


def fade_state_vectors(read, entry, size, vtable, fade_offset, flag_offset):
    """The slot 12 fade update and slot 13 fade run of one rock model."""
    vectors = []
    depths = [fb(-38.0), fb(-37.99), fb(-38.01), 0, fb(-100.0), NAN, fb(5.0), 0x80000000]
    for number, depth in enumerate(depths):
        for build, below in ((0, 1), (0, 0), (1, 1), (2, 1)) if number in (0, 4) else ((0, 1),):
            obj = fade_object({0x38: 0x11111111, 0x3C: 0x22222222, 0x40: 0x33333333, flag_offset: 0x77}, fade_offset)
            stubs = [Stub(0x830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)], fills=[(0, dword(0x12345678) + dword(0x9ABCDEF0) + dword(depth))]),
                     FADE_DEC, FADE_INC, Stub(0x6DC358, ret=[build]), Stub(0x577244, regs=("ecx",), ret=[below]),
                     Stub(0x577194, regs=("ecx",)), Stub(0x57955C, regs=("ecx",))]
            vectors.append(scenario(read, entry, size, fade_world(read, vtable, obj), stubs, ecx=OBJ, registers=dict(FPU), build=[build],
                                    below=[below], depth=[depth]))
    return vectors


FADE_DEC = Stub(0x577234, regs=("ecx",))
FADE_INC = Stub(0x57723C, regs=("ecx",))


def run_fade_vectors(read, entry, size, vtable, fade_offset, flag_offset):
    """The slot 13 run of one rock model."""
    vectors = []
    for flag in (0, 1, 2, 0xFFFFFFFF):
        obj = fade_object({flag_offset: flag}, fade_offset)
        stubs = [Stub(0x577194, regs=("ecx",)), Stub(0x57955C, regs=("ecx",))]
        vectors.append(scenario(read, entry, size, fade_world(read, vtable, obj), stubs, ecx=OBJ, registers=dict(FPU)))
    return vectors


def model2_vectors(read):
    """Every function of the first fading rock model."""
    vectors = construct_vectors(read, 0x635484, 454, 0xB2C300, 0x6347A4, 2, 0x9C6450)
    vectors.append(scenario(read, 0x63564C, 23, fade_world(read, 0xB2C300, fade_object()), [FADE_STEP, Stub(0x633734, regs=("ecx",))], ecx=OBJ,
                            registers=dict(FPU)))

    # The debris spawn.
    transform = Stub(0x82EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, struct.pack("<3I", *OUT_VECTOR))])
    for number, (archive, texture, allocation, angle) in enumerate(
            [(ARCH, TEX, EFFECT, 0), (ARCH, 0, EFFECT, 0x1234), (0, TEX, EFFECT, 0xFFFFFFFF), (0, 0, EFFECT, 0x8000), (ARCH, TEX, 0, 0x4000),
             (0, 0, 0, 0)]):
        obj = fade_object({0x38: fb(1.5 + number), 0x3C: fb(-2.0), 0x40: fb(7.25 - number), 0x60: angle})
        regions = fade_world(read, 0xB2C300, obj, [image(read, 0x933500, 0x80), globals_region(archive, texture), (0xACA350, blob(0x10, {0: 0x5A5A1234}))])
        stubs = [Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")), transform, Stub(0x82DA80),
                 Stub(0x82EBAC, regs=("ecx",), deref=[("ecx", 12), ("edx", 12)]), model_stub(MODEL),
                 Stub(0x5CABA4, args=1, ret=[allocation]), Stub(0x6441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)])]
        vectors.append(scenario(read, 0x635664, 425, regions, stubs, ecx=OBJ, registers=dict(FPU), allocation=[allocation], models=[MODEL]))

    # The sound.
    for result in (0, 7, 0xFFFFFFFF):
        stubs = [Stub(0x814298, args=4, deref=[(1, 12)], ret=[result])]
        vectors.append(scenario(read, 0x635810, 22, fade_world(read, 0xB2C300, fade_object({0x38: 0x1A2B3C4D})), stubs, ecx=OBJ,
                                registers=dict(FPU), sound=[result]))

    vectors += fade_state_vectors(read, 0x635828, 116, 0xB2C300, 0xBC, 0xD8)
    vectors += run_fade_vectors(read, 0x63589C, 28, 0xB2C300, 0xBC, 0xD8)
    return vectors


def model4_vectors(read):
    """Every function of the second fading rock model."""
    vectors = []
    for allocation in (0, OBJ):
        extra = [spawn_region(9), globals_region(ARCH, TEX), image(read, 0x9C6440, 0x30)] + tree(2.5)
        regions = fade_world(read, 0xB2C360, fade_object({0x84: 3}, 0xB4), extra)
        stubs = [Stub(0x5CABA4, args=1, ret=[allocation]), Stub(0x6338E8, regs=("ecx",)), FADE_CTOR, APPLY_SPAWN, model_stub(MODEL), INIT_COLLIDERS,
                 UPDATE_COLLIDERS, REGISTER, handle_stub(0x7777), FADE_START]
        vectors.append(scenario(read, 0x6358B8, 0x75, regions, stubs, stack=[SPAWN], registers=dict(FPU), allocation=[allocation],
                                models=[MODEL], handle=[0x7777]))
    vectors += construct_vectors(read, 0x635930, 416, 0xB2C360, 0x6338E8, 4, 0x9C6454)
    vectors.append(scenario(read, 0x635AD0, 12, fade_world(read, 0xB2C360, fade_object(None, 0xB4)), [FADE_STEP], ecx=OBJ, registers=dict(FPU)))
    vectors += fade_state_vectors(read, 0x635ADC, 116, 0xB2C360, 0xB4, 0xD0)
    vectors += run_fade_vectors(read, 0x635B50, 28, 0xB2C360, 0xB4, 0xD0)
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The archive loader and constants.

def archive_vectors(read):
    """The loader and the constant setup."""
    vectors = []
    for allocation, area, texture, model in ((ARCH, 0x1B, TEX, MODEL), (ARCH, 0x1A, TEX, MODEL), (ARCH, 0, 0, MODEL), (ARCH, 0x1C, TEX, 0),
                                             (0, 0x1B, TEX, MODEL), (0, 0x1A, 0, MODEL), (ARCH, 0xFFFFFFFF, TEX, MODEL), (0, 0x19, 0, 0)):
        regions = [(0xA8F0A0, blob(0x40, {0xC: 0x55555555, 0x10: 0x66666666}, 0x44))]
        stubs = [Stub(0x8581C5, args=1, ret=[allocation]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x807AC0, ret=[area]),
                 Stub(0x8009DC, args=1, ret=[texture]), model_stub(model), Stub(0x6086E8, args=5)]
        vectors.append(scenario(read, 0x635B6C, 274, regions, stubs, registers=dict(FPU), blocks=[allocation], area=[area],
                                texture=[texture], models=[model]))
    vectors.append(scenario(read, 0x6360B4, 31, [(0xA8F0C0, blob(0x20, {}, 0x99))], [], registers=dict(FPU)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The obstacle.

OBSTACLE_BASE_DTOR = Stub(0x770660, regs=("ecx",))
UNREGISTER = Stub(0x7B4E84, args=1)
RELEASE_COLLIDERS = Stub(0x7B9C8C, regs=("ecx",))
FREE_MEMORY = Stub(0x857E98, args=1)


def obstacle_object(cells=None, seed=0xEE):
    """An obstacle object body (0x344 bytes)."""
    return blob(0x344, cells, seed)


def obstacle_world(read, obj=None, extra=()):
    """The obstacle, its vtable and the collider block."""
    return [(OBJ, obj if obj is not None else obstacle_object({0x33C: BLOCK})), image(read, 0xB2C420, 0x50), (BLOCK, blob(0x40, {}, 0x4B))] + list(extra)


def obstacle_vectors(read):
    """Every function of the obstacle."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        stubs = [FREE, UNREGISTER, RELEASE_COLLIDERS, FREE_MEMORY, OBSTACLE_BASE_DTOR]
        vectors.append(scenario(read, 0x635C80, 33, obstacle_world(read), stubs, ecx=OBJ, stack=[flags], registers=dict(FPU)))
    for block in (BLOCK, 0):
        obj = obstacle_object({0x33C: block})
        vectors.append(scenario(read, 0x635CA4, 117, obstacle_world(read, obj), [UNREGISTER, RELEASE_COLLIDERS, FREE_MEMORY, OBSTACLE_BASE_DTOR], ecx=OBJ,
                                registers=dict(FPU)))

    # The constructor and the factory.
    ctor_stubs = lambda block: [Stub(0x770748, regs=("ecx",), args=1, pop=4), APPLY_SPAWN, Stub(0x77A1F4, regs=("ecx",)),
                                Stub(0x8581C5, args=1, ret=[block]), INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER]
    construct_extra = [image(read, 0x9C6480, 0x20), image(read, 0x933640, 0x20), (0xACA350, blob(0x10, {0: 0x5A5A1234}))]
    for number, (shape, parameter, sizes) in enumerate([(0, 250, (0x3F800000, 0x40000000, 0x40400000)), (1, 50, (0x41200000, 0x41A00000, 0x42200000)),
                                                       (0, -75, (0, 0xC0000000, 0xFFFFFFFF)), (7, 0, (0x7F800000, 5, 6)), (0, 0x7FFFFFFF, (1, 2, 3)),
                                                       (1, 0x80000000, (1, 2, 3))]):
        obj = obstacle_object({0x38: fb(1.5 + number), 0x3C: fb(-2.5), 0x40: fb(9.0), 0x84: parameter, 0x8C: shape, 0x68: sizes[0], 0x6C: sizes[1],
                               0x70: sizes[2], 0x5C: 0x77, 0x64: 0x88})
        regions = obstacle_world(read, obj, construct_extra)
        vectors.append(scenario(read, 0x635D98, 347, regions, ctor_stubs(BLOCK), ecx=OBJ, stack=[0x5A5A5A5A, SPAWN], registers=dict(FPU),
                                blocks=[BLOCK]))
    for allocation in (0, OBJ):
        regions = obstacle_world(read, obstacle_object({0x8C: 0, 0x84: 40, 0x33C: 0xDEAD}), construct_extra)
        stubs = [Stub(0x5CABA4, args=1, ret=[allocation])] + ctor_stubs(BLOCK)
        vectors.append(scenario(read, 0x635D1C, 0x7B, regions, stubs, stack=[SPAWN], registers=dict(FPU), allocation=[allocation],
                                blocks=[BLOCK]))

    vectors += overlap_vectors(read)
    vectors += push_vectors(read)

    # The two collider setups.
    for entry, size, shape in ((0x6360D4, 101, 1), (0x63613C, 101, 0)):
        for parameter in (0, 100, 250, 0xFFFFFF9C, 0x7FFFFFFF, 0x80000000):
            obj = obstacle_object({0x33C: BLOCK, 0x38: fb(3.5), 0x3C: fb(-4.5), 0x40: fb(5.5), 0x68: 0x41, 0x6C: 0x42, 0x70: 0x43, 0x84: parameter,
                                   0x5C: 0x1234, 0x64: 0x5678, 0x8C: shape})
            vectors.append(scenario(read, entry, size, obstacle_world(read, obj, [image(read, 0x933640, 0x20)]), [], ecx=OBJ, registers=dict(FPU)))
    return vectors


TABLE = 0xAAD720
COUNTS = 0xAAE164
STAMP = 0xAAFCA0


def overlap_vectors(read):
    """The update that pushes every overlapping object."""
    vectors = []

    def other_object(index, flags=0, ident=5, stamp=0x1234):
        data = bytearray(blob(0x800, {0x30: flags, 0x38: fb(index), 0x3C: fb(2.0), 0x40: fb(-index), 0x3F0: stamp}, 0x20 + index))
        struct.pack_into("<H", data, 0x1C, ident)
        return (OTHER + 0x1000 * index, bytes(data))

    def world(shape, others, count_a, count_b, entries, stamp=0x1234):
        obj = obstacle_object({0x33C: BLOCK, 0x8C: shape, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0x60: 0x4000, 0x340: fb(1.5)})
        table = b"".join(dword(OBJ if i == "self" else (0 if i is None else OTHER + 0x1000 * i)) for i in entries)
        return obstacle_world(read, obj, others + [(TABLE, table.ljust(0x40, b"\0")), (COUNTS, dword(count_a) + dword(count_b)), (STAMP, dword(stamp))])

    def run(shape, others, count_a, count_b, entries, overlaps, can_push=1, stamp=0x1234, sines=(0x3F000000,), cosines=(0x3F400000,)):
        stubs = [Stub(0x7B97D0, args=6, fills=[(5, BOUNDS_FILL)]), Stub(0x7B97A0, args=5, fills=[(4, SPHERE_FILL)]),
                 Stub(0x83D2FC, args=2, deref=[(0, 0x60), (1, 0x10)], ret=list(overlaps)),
                 Stub(0x83DBD4, args=2, deref=[(0, 0x10), (1, 0x10)], ret=list(overlaps)),
                 Stub(0x68C414, regs=("ecx",), ret=[can_push]), Stub(0x82DCBC, regs=("ecx",), st0=True, ret=list(sines)),
                 Stub(0x82DDD8, regs=("ecx",), st0=True, ret=list(cosines)), Stub(0x77A0F8, regs=("ecx",), args=2, pop=8)]
        return scenario(read, 0x635EF4, 372, world(shape, others, count_a, count_b, entries, stamp), stubs, ecx=OBJ, registers=dict(FPU),
                        overlaps=list(overlaps), can_push=[can_push], sines=list(sines), cosines=list(cosines))

    normal = [other_object(1), other_object(2), other_object(3)]
    for shape in (0, 1):
        vectors.append(run(shape, normal, 0, 0, [1, 2], [1]))
        vectors.append(run(shape, normal, 1, 1, [1, 2], [1, 0]))
        vectors.append(run(shape, normal, 2, 1, [1, 2, 3], [0, 1, 1]))
        vectors.append(run(shape, normal, 3, 0, [None, "self", 1], [1]))
        vectors.append(run(shape, normal, 3, 0, [1, 2, 3], [1, 1, 1], can_push=0))
        vectors.append(run(shape, normal, 3, 0, [1, 2, 3], [5, 0, 0xFFFFFFFF]))
        vectors.append(run(shape, normal, 0xFFFFFFFF, 0, [1], [1]))
    for flags in (0x800, 0x7FF, 0xFFFFF7FF, 0x801):
        vectors.append(run(0, [other_object(1, flags=flags), other_object(2)], 2, 0, [1, 2], [1]))
    for ident in (0xFFFF, 0x1000, 0xFFFE, 0x0FFF, 0):
        vectors.append(run(1, [other_object(1, ident=ident), other_object(2)], 2, 0, [1, 2], [1]))
    for stamp in (0x1234, 0x1235):
        vectors.append(run(0, [other_object(1, stamp=stamp)], 1, 0, [1], [1], stamp=0x1234))
    return vectors


def push_vectors(read):
    """The push of one object."""
    vectors = []
    cases = [(1, 0.5, 0.75, 0.0, 0x4000), (1, 1.5, -0.5, 0.25, 0), (0, 0.5, 0.5, 2.0, 0x1234), (1, -1.0, 0.25, 0.1, 0xFFFFFFFF),
             (7, 0.3, -0.7, 100.0, 0x8000), (1, 0.0, 1.0, -3.5, 5)]
    for can_push, sine, cosine, scale, angle in cases:
        obj = obstacle_object({0x33C: BLOCK, 0x60: angle, 0x340: scale})
        stubs = [Stub(0x68C414, regs=("ecx",), ret=[can_push]), Stub(0x82DCBC, regs=("ecx",), st0=True, ret=[fb(sine)]),
                 Stub(0x82DDD8, regs=("ecx",), st0=True, ret=[fb(cosine)]), Stub(0x77A0F8, regs=("ecx",), args=2, pop=8)]
        vectors.append(scenario(read, 0x636068, 76, obstacle_world(read, obj), stubs, ecx=OBJ, stack=[OTHER], registers=dict(FPU),
                                can_push=[can_push], sines=[fb(sine)], cosines=[fb(cosine)]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The proximity object.

def range_object(cells=None, seed=0xEE):
    """A proximity object body."""
    return blob(0x110, cells, seed)


def range_world(read, obj, extra=()):
    """The proximity object, its vtable and extra regions."""
    return [(OBJ, obj), image(read, 0xB2C5C0, 0x60)] + list(extra)


def range_vectors(read):
    """Every function of the proximity object."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x6361A4, 33, range_world(read, range_object()), [FREE, Stub(0x6296C8, regs=("ecx",))], ecx=OBJ,
                                stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x6361C8, 77, range_world(read, range_object()), [Stub(0x6296C8, regs=("ecx",))], ecx=OBJ, registers=dict(FPU)))
    for number in range(3):
        obj = range_object({0x38: fb(1.0 + number), 0x3C: fb(2.0), 0x40: fb(-3.0 * number), 0x50: 0x11, 0x54: 0x22, 0x58: 0x33})
        regions = range_world(read, obj, [image(read, 0x9C6480, 0x20)])
        vectors.append(scenario(read, 0x636310, 52, regions, [Stub(0x62998C, regs=("ecx",), args=1, pop=4)], ecx=OBJ, stack=[0x5A5A0000 + number],
                                registers=dict(FPU)))

    def check(latch, mode, radius, player, flags, local, watched, distance):
        obj = range_object({0xD4: latch, 0xD0: mode, 0xCC: radius, 0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0)})
        extra = [(0xA9C4F0, blob(0x10, {4: watched}, 0x66)), (PLAYER, blob(0x80, {0x30: flags, 0x38: fb(4.0), 0x3C: fb(5.0), 0x40: fb(6.0)}, 0x77))]
        stubs = [Stub(0x68D5A8, args=1, ret=[PLAYER if player else 0]), Stub(0x71891C, ret=[local]),
                 Stub(0x7A9180, args=2, st0=True, ret=[distance], deref=[(0, 12), (1, 12)])]
        return scenario(read, 0x636218, 247, range_world(read, obj, extra), stubs, ecx=OBJ, registers=dict(FPU), player=[PLAYER if player else 0],
                        local=[local], distance=[distance])

    radius = fb(3.0)
    for latch in (0, 1, 2):
        for mode in (0, 1, 2, 3):
            vectors.append(check(latch, mode, radius, True, 0x400000, 9, 9, fb(8.0)))
    for flags in (0, 0x400000, 0xFFBFFFFF, 0xFFFFFFFF):
        vectors.append(check(0, 1, radius, True, flags, 9, 9, fb(8.0)))
    vectors.append(check(0, 1, radius, False, 0x400000, 9, 9, fb(8.0)))
    vectors.append(check(0, 2, radius, False, 0, 9, 9, fb(8.0)))
    for local, watched in ((9, 9), (0x10009, 9), (8, 9), (0xFFFF, 0xFFFF), (0xFFFF, 0x1FFFF)):
        vectors.append(check(0, 2, radius, True, 0, local, watched, fb(8.0)))
    for distance in (fb(8.99), fb(9.0), fb(9.01), 0, fb(-1.0), NAN, fb(1e30)):
        vectors.append(check(0, 1, radius, True, 0x400000, 9, 9, distance))
        vectors.append(check(0, 2, radius, True, 0, 9, 9, distance))
    for radius_bits in (0, fb(-3.0), NAN, fb(1e20)):
        vectors.append(check(0, 1, radius_bits, True, 0x400000, 9, 9, fb(8.0)))
    return vectors
