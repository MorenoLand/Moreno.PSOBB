"""Batch 199, tag y: 0x00634208..0x00635484, the rock cave field objects (bm_o_rock_cave / bm_fe_obj_rb_liwa archives).

Four plain rocks, three link rocks on the link base 0x006347A4, the effect rock (0x006350B8) with its spawner (0x00635260),
the destructors of three rock classes, the archive loader / releaser and eight factories no function table lists
(0x006342C0, 0x006343F0, 0x00634520, 0x00634650, 0x006347D8, 0x0063492C, 0x00635040, 0x0063540C).
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": X87_DOUBLE}
OBJ = 0x40200000
RECORD = 0x40300000
ARCH = 0x40400000
ARCH2 = 0x40410000
MODEL = 0x40420000
MODEL2 = 0x40430000
NODE = 0x40440000
TEXTURES = 0x40450000
CHILD = 0x40460000
EFFECT = 0x40470000
EFFECT_OBJ = 0x40480000
OUT_VECTOR = (1.25, 0.5, -2.5)

VTABLES = (0xB2BD30, 0xB2BDD8, 0xB2BE80, 0xB2BF28, 0xB2BF60, 0xB2BFC0, 0xB2C020, 0xB2C2A0)


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes (seed filled) with (offset: value) dword cells; floats become single-precision bits."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, bytes(read(address, size)))


def globals_regions(read):
    """The image globals and vtables the rock constructors read."""
    regions = [image(read, 0x9C6380, 0x20), image(read, 0x9C635C, 4), image(read, 0x9C644C, 4), image(read, 0x9C6458, 12),
               image(read, 0x9334A0, 0x4C), image(read, 0x93356C, 4)]
    regions += [image(read, vtable, 0x40) for vtable in VTABLES]
    return regions


def archive_globals(cave=0, lava=0, textures=0, shared=0):
    """The archive globals 0x00A8F038..0x00A8F0B8."""
    return (0xA8F038, _archive_image(cave, lava, textures, shared))


def _archive_image(cave, lava, textures, shared):
    data = bytearray(fill(0x80, 0x33))
    struct.pack_into("<I", data, 0xA8F044 - 0xA8F038, lava)
    struct.pack_into("<I", data, 0xA8F048 - 0xA8F038, cave)
    struct.pack_into("<I", data, 0xA8F0AC - 0xA8F038, textures)
    struct.pack_into("<I", data, 0xA8F0B0 - 0xA8F038, shared)
    return bytes(data)


def spawn_record():
    """The spawn record the effect rock copies: 0x3C varied bytes."""
    return (RECORD, bytes((index * 7 + 3) & 0xFF for index in range(0x40)))


# Stubs.
CTOR_BASE = Stub(0x6338E8, regs=("ecx",))
CTOR_BASE_VARIANT = Stub(0x633B80, regs=("ecx",))
APPLY_SPAWN = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)
INIT_COLLIDERS = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8)
UPDATE_COLLIDERS = Stub(0x7B999C, args=1)
REGISTER = Stub(0x7B4F54, regs=("ecx",))
UNREGISTER = Stub(0x7B4E84, args=1)
RELEASE_COLLIDERS = Stub(0x7B9C8C, regs=("ecx",))
FREE = Stub(0x5C2F74, args=1)
DESTROY_LINK = Stub(0x63323C, regs=("ecx",))
DESTROY_FIELD = Stub(0x632B0C, regs=("ecx",))
DESTROY_HOLDER = Stub(0x5770EC, regs=("ecx",))
CONSTRUCT_CHILD = Stub(0x635484, regs=("ecx",), args=1, pop=4)
CREATE_EFFECT = Stub(0x65F960, args=1, ret=[EFFECT], deref=[(0, 0x3C)])


def models(*values):
    """The archive model getter."""
    return Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=list(values) or [0])


def textures_stub(*values):
    """The archive texture getter."""
    return Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=list(values) or [0])


def alloc_stub(*values):
    """The object allocator."""
    return Stub(0x5CABA4, args=1, ret=list(values))


def construct_stubs(model=MODEL, textures=TEXTURES, allocation=OBJ):
    """Every callee of the rock constructors and factories."""
    return [CTOR_BASE, CTOR_BASE_VARIANT, APPLY_SPAWN, models(model), textures_stub(textures), INIT_COLLIDERS, UPDATE_COLLIDERS,
            REGISTER, CREATE_EFFECT, CONSTRUCT_CHILD, alloc_stub(allocation)]


def rock_object(cells=None):
    """A rock object body."""
    return (OBJ, blob(0xE0, cells or {}, 0x5A))


def generate(read):
    """Write the fixture."""
    write("00634208_rock_cave.json", vectors(read))


def vectors(read):
    """Every vector of the rock cave functions."""
    out = []
    common = globals_regions(read)
    world = lambda cave=ARCH, cells=None, extra=(): ([rock_object(cells), spawn_record(), archive_globals(cave)] + common + list(extra))

    # The plain rocks and their factories.
    plain = [(0x634208, False), (0x634338, False), (0x634468, True), (0x634598, False)]
    for entry, _ in plain:
        for model, textures in ((MODEL, TEXTURES), (0, 0)):
            out.append(scenario(read, entry, 183, world(), construct_stubs(model, textures), ecx=OBJ, stack=[RECORD], registers=dict(FPU),
                                models=[model], textures=[textures]))
        out.append(scenario(read, entry, 183, world(0), construct_stubs(MODEL2, 0), ecx=OBJ, stack=[RECORD + 4], registers=dict(FPU),
                            models=[MODEL2], textures=[0]))
    for entry in (0x6342C0, 0x6343F0, 0x634520):
        for allocation in (0, OBJ):
            out.append(scenario(read, entry, 0x78, world(), construct_stubs(allocation=allocation), stack=[RECORD], registers=dict(FPU),
                                allocation=[allocation], models=[MODEL], textures=[TEXTURES]))

    # The link base, the link rocks and their factories.
    out.append(scenario(read, 0x6347A4, 49, [rock_object(), archive_globals()] + common, [CTOR_BASE], ecx=OBJ, registers=dict(FPU)))
    for entry in (0x6346C8, 0x634850, 0x6349A4):
        for entry_index in (0, 0x7F, 0xFF, 0x100, 0xFFFFFFFF, 0x80000000, 5):
            out.append(scenario(read, entry, 220, world(cells={0x84: entry_index}), construct_stubs(), ecx=OBJ, stack=[RECORD],
                                registers=dict(FPU), models=[MODEL], textures=[TEXTURES]))
    for entry in (0x634650, 0x6347D8, 0x63492C):
        for allocation, entry_index in ((0, 0), (OBJ, 0x20), (OBJ, 0x100)):
            out.append(scenario(read, entry, 0x78, world(cells={0x84: entry_index}), construct_stubs(allocation=allocation),
                                stack=[RECORD], registers=dict(FPU), allocation=[allocation], models=[MODEL], textures=[TEXTURES]))

    # The effect rock, its factory and the child holder factory.
    def effect_world(archive, textures, entry_index, height, extra=()):
        node = (NODE, blob(0x40, {0x14: height}, 0x77))
        model = (MODEL, blob(0x20, {4: NODE}, 0x66))
        regions = [rock_object({0x84: entry_index}), spawn_record(), archive_globals(0, 0, textures, archive), node, model] + common
        if archive == 0:
            regions.append((0, blob(0x1000, {4: NODE}, 0)))
        return regions + list(extra)

    for archive in (ARCH, 0):
        for textures in (TEXTURES, 0):
            for entry_index, height in ((5, 1.5), (0x100, -3.25), (0xFFFFFFFF, 0.1), (0x80000000, 100.0)):
                if archive == 0 and (textures == 0 or entry_index != 5):
                    continue
                stubs = construct_stubs() if archive else construct_stubs(0)
                out.append(scenario(read, 0x6350B8, 422, effect_world(archive, textures, entry_index, height), stubs, ecx=OBJ,
                                    stack=[RECORD], registers=dict(FPU), models=[MODEL], textures=[0], effect=[EFFECT]))
    for allocation in (0, OBJ):
        out.append(scenario(read, 0x635040, 0x78, effect_world(ARCH, TEXTURES, 7, 2.0), construct_stubs(allocation=allocation),
                            stack=[RECORD], registers=dict(FPU), allocation=[allocation], models=[MODEL], effect=[EFFECT]))
        out.append(scenario(read, 0x63540C, 0x78, world(), construct_stubs(allocation=allocation), stack=[RECORD], registers=dict(FPU),
                            allocation=[allocation]))

    # The spawner.
    position = {0x38: 12.5, 0x3C: -4.0, 0x40: 99.0, 0x60: 0x4000}
    transform = Stub(0x82EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, struct.pack("<3f", *OUT_VECTOR))])
    spawner_stubs = [Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")), transform, Stub(0x82DA80),
                     Stub(0x82EBAC, regs=("ecx",), deref=[("ecx", 12), ("edx", 12)])]
    for archive in (ARCH, 0):
        for textures in (TEXTURES, 0):
            for allocation in (EFFECT_OBJ, 0):
                regions = [rock_object(position), archive_globals(0, 0, textures, archive), (0xACA350, dword(0x1234ABCD))] + common
                stubs = spawner_stubs + [models(MODEL2), alloc_stub(allocation), Stub(0x6441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)])]
                out.append(scenario(read, 0x635260, 425, regions, stubs, ecx=OBJ, registers=dict(FPU), models=[MODEL2], allocation=[allocation]))

    # The destructors.
    dtors = [(0x634DE8, 0xBC, 0x634DC4), (0x634E98, 0xDC, 0x634E74), (0x634F5C, 0xD4, 0x634F38)]
    dtor_stubs = [UNREGISTER, RELEASE_COLLIDERS, DESTROY_LINK, DESTROY_FIELD, DESTROY_HOLDER, FREE]
    for entry, child_offset, wrapper in dtors:
        for child in (0, CHILD):
            cells = {child_offset: child}
            regions = [(OBJ, blob(0xE0, cells, 0x5A)), (CHILD, blob(0x20, {0: 0x1234, 4: 0x5678, 8: 0xAAAA0000}, 0x44))]
            size = 138 if entry == 0x634DE8 else 159
            out.append(scenario(read, entry, size, regions, dtor_stubs, ecx=OBJ, registers=dict(FPU)))
            for flags in (0, 1, 3):
                out.append(scenario(read, wrapper, 33, regions, dtor_stubs, ecx=OBJ, stack=[flags], registers=dict(FPU)))

    # The cave float reset, the archive loader and the archive release.
    out.append(scenario(read, 0x634A80, 31, [(0xA8F038, bytes(fill(0x10, 0x44)))], [], registers=dict(FPU)))
    construct = Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)
    for area in (3, 4, 5, 0, 7, 0xFFFFFFFF):
        for allocations in ((ARCH, ARCH2), (0, ARCH2), (ARCH, 0), (0, 0)):
            out.append(scenario(read, 0x634AA0, 801, [archive_globals(0x1111, 0x2222)],
                                [Stub(0x807AC0, ret=[area]), Stub(0x8581C5, args=1, ret=list(allocations)), construct],
                                registers=dict(FPU), area=[area], archives=list(allocations)))
    for textures in (TEXTURES, 0):
        for archive in (ARCH, 0):
            out.append(scenario(read, 0x634FFC, 67, [archive_globals(0x1111, 0x2222, textures, archive)],
                                [Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1), Stub(0x4066A8, regs=("ecx",), args=1, pop=4)],
                                registers=dict(FPU)))
    return out
