"""Batch 215, tag bd: 0x00651644..0x00652714, the flash marker object (vtable 0x00B31458) and the box container objects.

The flash marker has a flash element at +0xF0 and a model archive with a texture global (0x00A8F678/0x00A8F67C). The box container
objects (vtables 0x00B31700, 0x00B31860, 0x00B319C0, 0x370 bytes) come in two layouts: textures in a global (0x00A8F694/0x00A8F698) or
textures taken from the archive (0x00A8F6A0). Their factories at 0x00652140 and 0x00652698 are not in functions.tsv.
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
VT = 0x40210000
VT2 = 0x40220000
PLAYER = 0x40230000
FN_VIEW = 0x40300000
FN_FLASH_ON = 0x40300100
FN_FLASH_OFF = 0x40300200
FN_SPAWN = 0x40300300
FN_HIT = 0x40300400
ARCHIVE = 0x40240000
TEXTURES = 0x40250000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def fb(value):
    """The dword of a float, of "n" (a quiet NaN) or of a raw int."""
    if isinstance(value, str):
        return NAN
    return bits(value) if isinstance(value, float) else value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to an int dword, a float or ("h", int)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    values = [fb(v) for v in values]
    extra.setdefault("rets", {})["%08X" % ident] = values
    return Stub(ident, ret=values, **kwargs)


def filled(extra, ident, words, **kwargs):
    """A stub that writes the dwords to its first pushed argument, recorded in the vector for the C# host."""
    words = [fb(w) for w in words]
    extra.setdefault("fills", {})["%08X" % ident] = words
    return Stub(ident, fills=[(0, b"".join(dword(w) for w in words))], **kwargs)


def run(read, entry, size, regions, stubs, extra, ecx=OBJ, stack=(), fpu=False):
    """One vector; fpu selects the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU) if fpu else None, **extra)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


# ----------------------------------------------------------------------------------------------------------------------
# The flash marker object.

MARKER_VT = 0xB31458


def marker_tuning_vectors(read):
    """0x00651AA4: the three tuning floats."""
    return [run(read, 0x651AA4, 31, [(0xA8F66C, blob(0x10, seed=0x5A))], [], {})]


def marker_release_vectors(read):
    """0x00651734: the texture list and archive release."""
    vectors = []
    for textures in (0, TEXTURES):
        for archive in (0, ARCHIVE):
            stubs = [Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1), Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
            regions = [(0xA8F678, dword(textures) + dword(archive))]
            vectors.append(run(read, 0x651734, 67, regions, stubs, {}))
    return vectors


def marker_load_vectors(read):
    """0x00651AC4: the archive and texture load."""
    vectors = []
    for allocation in (ARCHIVE, 0):
        for textures in (TEXTURES, 0):
            extra = {}
            stubs = [returns(extra, 0x8581C5, [allocation], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14),
                     returns(extra, 0x8009DC, [textures], args=1)]
            regions = [(0xA8F678, blob(8, seed=0x5A))]
            vectors.append(run(read, 0x651AC4, 154, regions, stubs, extra))
    return vectors


def marker_draw_vectors(read):
    """0x00651644: the view virtual, the build mode, the flash element step and the two model draws."""
    vectors = []
    cases = []
    for visible in (0, 1, 0x80000000):
        cases.append((visible, 0, 0, TEXTURES, ARCHIVE))
    for build in (1, 7):
        cases.append((1, build, 0, TEXTURES, ARCHIVE))
        cases.append((1, build, 0, 0, ARCHIVE))
    for step in (0, 1, 3):
        for textures in (TEXTURES, 0):
            cases.append((1, 0, step, textures, ARCHIVE))
    cases.append((1, 0, 1, TEXTURES, 0))
    for visible, build, step, textures, archive in cases:
        extra = {}
        stubs = [returns(extra, FN_VIEW, [visible], regs=("ecx",), args=2, pop=8), returns(extra, 0x6DC358, [build]),
                 returns(extra, 0x57725C, [step], regs=("ecx",), args=1, pop=4),
                 returns(extra, FN_FLASH_ON, [0x1111], regs=("ecx",)), returns(extra, FN_FLASH_OFF, [0x2222], regs=("ecx",)),
                 Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                 Stub(0x82E9E4, regs=("ecx", "edx")), returns(extra, 0x5B8610, [0x40260001, 0x40260002], regs=("ecx",), args=1, pop=4),
                 Stub(0x831758, regs=("ecx",)), Stub(0x82DA80)]
        cells = {0: MARKER_VT, 0xF0: VT2, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.5, 0xC0: 7.0, 0x5C: 0xC000 + step, 0x60: 0x1234 + build}
        regions = [(OBJ, blob(0x400, cells)), (MARKER_VT, blob(0x40, {0x24: FN_VIEW})), (VT2, blob(0x40, {0x18: FN_FLASH_ON, 0x1C: FN_FLASH_OFF})),
                   (0xA8F678, dword(textures) + dword(archive))]
        # The object's own vtable is the marker's real one; slot 0x24 is patched to the logging stub.
        vectors.append(run(read, 0x651644, 238, regions, stubs, extra))
    return vectors


def marker_create_vectors(read):
    """0x00651778: the allocation, the field setup, the count clamp, the id fill and the step division."""
    vectors = []

    def create(spawn, allocation, cells, textures=0):
        extra = {}
        stubs = [returns(extra, 0x5CABA4, [allocation], args=1), Stub(0x66E2E8, regs=("ecx",), args=1, pop=4), Stub(0x57713C, regs=("ecx",)),
                 Stub(FN_SPAWN, regs=("ecx",), args=1, pop=4), Stub(0x57739C, regs=("ecx",)),
                 Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B4F54, regs=("ecx",))]
        regions = [(OBJ, blob(0x400, cells)), (MARKER_VT, blob(0x40, {0x14: FN_SPAWN})), (0xACA350, dword(0x40270000)), (0x9C78B0, dword(0x5A5A1234))]
        return run(read, 0x651778, 444, regions, stubs, extra, ecx=0, stack=[spawn], fpu=True)

    vectors.append(create(0x40280000, 0, {}))
    counts = [-5, 0, 1, 2, 3, 4, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF]
    for index, count in enumerate(counts):
        cells = {0x38: 1.25, 0x3C: -7.5, 0x40: 100.0, 0x88: count, 0x84: 10 * index + 3, 0x8C: index % 3, 0x68: [1.0, 100.0, -3.5, 0.0, 1.0e30, "n", 7.0, 0.1, 5.0, 16777217.0][index],
                 0x6C: 0x3F000000 + index, 0x30: 0x12345678 + index, 0xDC: 0x7777, 0xCC: 0x11111111}
        vectors.append(create(0x40280000 + index, OBJ, cells))
    return vectors


def marker_view_vectors(read):
    """0x00651934: the transformed depth, the player distance and the projected screen tests."""
    vectors = []
    cases = []

    def case(first, second, dist, view, project, limit=0.5, divisor=2.0, camera=(1.5, -2.25, 0.75), screens=(640, 100), position=(10.0, 20.0, 30.0)):
        cases.append((first, second, dist, view, project, limit, divisor, camera, screens, position))

    # Inside the squared radius: returns at once.
    case(20.0, 10.0, 50.0, (0.0, 0.0, -10.0), (0.0, 0.0, 0.0))
    case(20.0, -10.0, 99.0, (0.0, 0.0, -10.0), (0.0, 0.0, 0.0))
    case(20.0, 10.0, 100.0, (1.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    case(20.0, 10.0, "n", (1.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    case(20.0, "n", 5.0, (1.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    # The depth plus the scaled range above the limit.
    case(20.0, 3.0, 100.0, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0))
    case(20.0, 3.0, 100.0, (0.0, 0.0, -1.0), (0.6, 0.0, 0.0))
    case(20.0, 3.0, 100.0, (0.0, 0.0, -1.0000001), (0.6, 0.0, 0.0))
    case(20.0, 3.0, 100.0, (0.0, 0.0, "n"), (0.6, 0.0, 0.0))
    case(20.0, 3.0, 100.0, (0.0, 0.0, -10.0), (0.6, 0.0, 0.0), limit="n")
    # Minus the first argument above the depth.
    case(5.0, 3.0, 100.0, (0.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    case(10.0, 3.0, 100.0, (0.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    case(9.999, 3.0, 100.0, (0.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    case("n", 3.0, 100.0, (0.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    case(-20.0, 3.0, 100.0, (0.0, 0.0, -10.0), (0.6, 0.0, 0.0))
    # The transformed x below the limit: the camera vector is added; the projected x is compared with the limit.
    for projected in (0.5, 0.4999, 0.6, -1.0, 1.0e30, "n", 0.0):
        case(20.0, 3.0, 100.0, (-1.0, 4.0, -10.0), (projected, 1.0, 2.0))
    case(20.0, 3.0, 100.0, (0.49, 4.0, -10.0), (0.6, 1.0, 2.0))
    case(20.0, 3.0, 100.0, (0.5, 4.0, -10.0), (0.6, 1.0, 2.0))
    case(20.0, 0.3, 100.0, (-1.0, 4.0, -10.0), (0.7, 1.0, 2.0), camera=(1.0e20, -3.0, 1.0e-20), position=(16777216.0, 1.0e-8, -0.1))
    # The transformed x at or above the limit (or not a number): the camera vector is subtracted; the projected x is compared with the screen limits.
    for projected in (740.0, 739.9, 740.5, 800.0, -3.0, "n", 0.0):
        case(20.0, 3.0, 100.0, (3.0, 4.0, -10.0), (projected, 1.0, 2.0))
    case(20.0, 3.0, 100.0, ("n", 4.0, -10.0), (700.0, 1.0, 2.0))
    case(20.0, 3.0, 100.0, (3.0, 4.0, -10.0), (95.0, 1.0, 2.0), screens=(-5, 100))
    case(20.0, 3.0, 100.0, (3.0, 4.0, -10.0), (96.0, 1.0, 2.0), screens=(-5, 100))
    case(20.0, 3.0, 100.0, (3.0, 4.0, -10.0), (-32768.0, 1.0, 2.0), screens=(-32768, 0))
    case(20.0, 3.0, 100.0, (3.0, 4.0, -10.0), (65535.0, 1.0, 2.0), screens=(32767, 32768))
    case(20.0, 0.3, 100.0, (3.0, 4.0, -10.0), (1.0, 1.0, 2.0), camera=(1.0e20, -3.0, 1.0e-20), position=(16777216.0, 1.0e-8, -0.1))
    case(20.0, 3.0, 100.0, (3.0, 4.0, -10.0), (1.0, 1.0, 2.0), camera=(0.1, 0.2, 0.3), position=(-123.456, 0.0001, 7.7))

    for first, second, dist, view, project, limit, divisor, camera, screens, position in cases:
        extra = {}
        stubs = [filled(extra, 0x830AA0, view, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)]),
                 returns(extra, 0x78EA2C, [dist], args=2, st0=True, deref=[(0, 12), (1, 12)]),
                 filled(extra, 0x82F09C, project, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)])]
        regions = [(OBJ, blob(0x400, {0x38: position[0], 0x3C: position[1], 0x40: position[2], 0xC0: 3.0, 0xC4: 4.0, 0xC8: 5.0})),
                   (0xA48A54, dword(PLAYER)), (PLAYER, blob(0x200, {0x178: 1.0, 0x17C: 2.0, 0x180: 3.0})),
                   (0x936D5C, blob(8, {0: limit, 4: divisor})), (0xA489E8, blob(12, {0: camera[0], 4: camera[1], 8: camera[2]})),
                   (0xA48A4C, blob(4, {0: ("h", screens[0])})), (0x9ACB68, blob(4, {0: ("h", screens[1])}))]
        vectors.append(run(read, 0x651934, 365, regions, stubs, extra, stack=[fb(first), fb(second)], fpu=True))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The box container objects.

VT_FIRST = 0xB31700
VT_SECOND = 0xB31860
VT_THIRD = 0xB319C0


def destroy_vectors(read):
    """0x00651B60..0x00651CDC: the three destructors and their deleting forms."""
    vectors = []
    stubs = [Stub(0x6111BC, regs=("ecx",)), Stub(0x770660, regs=("ecx",)), Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for entry in (0x651B60, 0x651C0C, 0x651CB8):
        for flags in (0, 1, 2, 3, 0x80000001):
            vectors.append(run(read, entry, 33, [(OBJ, fill(0x400))], stubs, {}, stack=[flags]))
    for entry in (0x651B84, 0x651C30, 0x651CDC):
        vectors.append(run(read, entry, 135, [(OBJ, fill(0x400))], stubs, {}))
    return vectors


def box_release_vectors(read):
    """0x00651D64 and 0x00652278: the archive releases."""
    vectors = []
    for archive in (0, ARCHIVE):
        stubs = [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(read, 0x651D64, 30, [(0xA8F6A0, blob(4, {0: archive}))], stubs, {}))
    for archive in (0, ARCHIVE):
        for textures in (0, TEXTURES):
            stubs = [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]
            vectors.append(run(read, 0x652278, 30, [(0xA8F694, dword(textures) + dword(archive))], stubs, {}))
    return vectors


def draw_stubs(extra, models, textures=None):
    """The draw callees shared by the two layouts."""
    stubs = [Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
             Stub(0x82FA0C, regs=("ecx",), args=3, pop=12), returns(extra, 0x5B8610, models, regs=("ecx",), args=1, pop=4),
             Stub(0x831758, regs=("ecx",)), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82DA80)]
    if textures is not None:
        stubs.append(returns(extra, 0x5B8624, textures, regs=("ecx",), args=1, pop=4))
    return stubs


def box_draw_vectors(read):
    """0x00651D84 and 0x00652298: the box draws."""
    vectors = []
    for archive in (0, ARCHIVE):
        for state in (0, 1, 2, 0xFFFF, 0x8000, 0x7FFF):
            extra = {}
            regions = [(OBJ, blob(0x400, {0x32E: ("h", state), 0x38: 1.0, 0x60: 0x4321})), (0xA8F694, dword(TEXTURES) + dword(archive))]
            vectors.append(run(read, 0x651D84, 136, regions, draw_stubs(extra, [0x40260001, 0x40260003]), extra))
    for archive in (0, ARCHIVE):
        for state in (0, 1, 2, 0xFFFF, 0x8000):
            extra = {}
            regions = [(OBJ, blob(0x400, {0x32E: ("h", state), 0x38: 1.0, 0x60: 0x4321})), (0xA8F6A0, dword(archive))]
            vectors.append(run(read, 0x652298, 171, regions, draw_stubs(extra, [0x40260001, 0x40260003], [0x40270001]), extra))
    return vectors


def box_hit_vectors(read):
    """0x00651E0C and 0x00652344: the hit handlers."""
    vectors = []
    hit = 0x40260000
    for entry, size in ((0x651E0C, 156), (0x652344, 128)):
        for kind in (1, 0, 2, 0xFFFF, 0x10001, 0x8001):
            for flag in (0, 1, 0x100):
                if kind not in (1, 0xFFFF, 0x10001) and flag:
                    continue
                word = 0x0100 + kind % 7
                regions = [(OBJ, blob(0x400, {0: VT, 8: 0xEEEE0000 | word, 0x32E: 0xEE00, 0x80: 0x40270000})), (VT, blob(0x200, {0x144: FN_HIT})),
                           (hit, blob(0x10, {0: kind}))]
                stubs = [Stub(FN_HIT, regs=("ecx",)), Stub(0x5C9874, args=3), Stub(0x7B52EC, regs=("ecx",), args=2, pop=8),
                         Stub(0x64EB14, regs=("ecx",), args=1, pop=4), Stub(0x8113BC, args=1)]
                vectors.append(run(read, entry, size, regions, stubs, {}, stack=[hit, flag]))
    return vectors


def break_stubs(extra, allocations, models, textures=None):
    """The break callees; allocations is the successive results of the fragment allocation."""
    stubs = [returns(extra, 0x5B8610, models, regs=("ecx",), args=1, pop=4), Stub(0x50B7A4, args=3, deref=[(0, 12)]),
             returns(extra, 0x5CABA4, allocations, args=1), Stub(0x6441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]),
             Stub(0x64DE10, regs=("ecx",))]
    if textures is not None:
        stubs.append(returns(extra, 0x5B8624, textures, regs=("ecx",), args=1, pop=4))
    return stubs


def box_break_vectors(read):
    """0x00651EA8 and 0x006523C4: the breaks into two fragment objects."""
    vectors = []
    cells = {0x38: 100.5, 0x3C: -20.25, 0x40: 33.0}
    allocation_sets = [[0x40F20000, 0x40F30000], [0x40F20000, 0], [0, 0x40F30000], [0, 0]]
    first_templates = [image(read, 0x936E80, 0x4C), image(read, 0x936E20, 0x4C)]
    for state in (0, 1, 2, 0xFFFF, 0x8000, 0x7FFF):
        extra = {}
        regions = [(OBJ, blob(0x400, {**cells, 0x32E: ("h", state)})), (0xA8F694, dword(TEXTURES) + dword(ARCHIVE)), (0xACA350, dword(0x40280000))] + first_templates
        vectors.append(run(read, 0x651EA8, 664, regions, break_stubs(extra, allocation_sets[0], [0x40E00001, 0x40E00002]), extra))
    for allocations in allocation_sets[1:]:
        extra = {}
        regions = [(OBJ, blob(0x400, cells)), (0xA8F694, dword(TEXTURES) + dword(ARCHIVE)), (0xACA350, dword(0x40280000))] + first_templates
        vectors.append(run(read, 0x651EA8, 664, regions, break_stubs(extra, allocations, [0x40E00001, 0x40E00002]), extra))
    second_templates = [image(read, 0x936F40, 0x4C), image(read, 0x936EE0, 0x4C)]
    for archive in (ARCHIVE, 0):
        for allocations in allocation_sets:
            extra = {}
            regions = [(OBJ, blob(0x400, cells)), (0xA8F6A0, dword(archive)), (0xACA350, dword(0x40280000))] + second_templates
            vectors.append(run(read, 0x6523C4, 722, regions, break_stubs(extra, allocations, [0x40E00001, 0x40E00002], [0x40E10001, 0x40E10002]), extra))
    return vectors


def box_construct_vectors(read):
    """0x006521BC, 0x00652140 and 0x00652698: the constructor and the two factories."""
    vectors = []
    lifts = [0.0, 1.5, -2.0e30, "n", 0.1, 16777216.0]
    positions = [(1.0, 2.0, 3.0), (-5.5, 0.1, 9.0), (0.0, "n", 1.0), (7.0, 16777217.0, -1.0), (1.0, 1.0e38, 2.0), (3.0, -2.0e30, 4.0)]
    for lift, position in zip(lifts, positions):
        extra = {}
        stubs = [returns(extra, 0x64DF84, [0], regs=("ecx",), args=2, pop=8), Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B4F54, regs=("ecx",))]
        regions = [(OBJ, blob(0x400, {0x38: position[0], 0x3C: position[1], 0x40: position[2]})), (0x9C792C, blob(0x20, {0: 0x1357, 0x10: lift}))]
        vectors.append(run(read, 0x6521BC, 188, regions, stubs, extra, stack=[0x40280000, 0x40290000], fpu=True))
    for allocation in (OBJ, 0):
        extra = {}
        stubs = [returns(extra, 0x5CABA4, [allocation], args=1), returns(extra, 0x64DF84, [0], regs=("ecx",), args=2, pop=8),
                 Stub(0x7B9A88, regs=("ecx",), args=2, pop=8), Stub(0x7B4F54, regs=("ecx",))]
        regions = [(OBJ, blob(0x400, {0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})), (0x9C792C, blob(0x20, {0: 0x1357, 0x10: 0.5})), (0xACA350, dword(0x402A0000))]
        vectors.append(run(read, 0x652140, 124, regions, stubs, extra, ecx=0, stack=[0x40290000], fpu=True))
    for allocation in (OBJ, 0):
        extra = {}
        stubs = [returns(extra, 0x5CABA4, [allocation], args=1), Stub(0x652714, regs=("ecx",), args=2, pop=8)]
        regions = [(OBJ, blob(0x400)), (0xACA350, dword(0x402A0000))]
        vectors.append(run(read, 0x652698, 124, regions, stubs, extra, ecx=0, stack=[0x40290000]))
    return vectors


def generate(read):
    """Write every fixture of this module."""
    vectors = marker_draw_vectors(read) + marker_release_vectors(read) + marker_create_vectors(read) + marker_view_vectors(read)
    vectors += marker_tuning_vectors(read) + marker_load_vectors(read)
    write("00651644_flash_marker.json", vectors)
    write("00651B60_box_container_destroy.json", destroy_vectors(read))
    vectors = box_release_vectors(read) + box_draw_vectors(read) + box_hit_vectors(read) + box_break_vectors(read) + box_construct_vectors(read)
    write("00651D64_box_container.json", vectors)
