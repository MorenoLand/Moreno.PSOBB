"""Batch 241, tag dc: 0x00681D18..0x00682D60, the Golla and Twins photon blast objects.

The Golla body (vtable 0x00B38620) has its debris spawn, draw, tuning initializer and model loader here; the Golla trail (0x00B386C0) its
destructors, constructor, update and tuning initializer; the Twins body (0x00B388D8) its destructors, update, draw, model release, loader and
tuning initializer; the Twins collider object (0x00B38960) its destructors. The float constants live at 0x0093C200..0x0093C2E0.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
ENT = 0x40300000
ANCHOR = 0x40310000
HANDLE = 0x40320000
RECORD = 0x40330000
DEBRIS = 0x40340000
ROOT = 0x40400000
TABLE = 0x40410000
ENTRY = 0x40420000
MODEL = 0x40430000
CONSTANTS, CONSTANTS_SIZE = 0x93C200, 0xE4
NAN = 0x7FC00000
ONE = 0x3F800000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes (seed filled); cells maps an offset to a dword, ("h", int) or ("f", float)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<I", data, offset, bits(value[1]))
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def run(read, entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def values(extra, name, items):
    """Records the replayed values of name in the vector and returns them for a stub."""
    extra[name] = [v & 0xFFFFFFFF for v in items]
    return extra[name]


def vec(cell):
    """A float cell: an int is a raw dword, a float is converted."""
    return cell if isinstance(cell, int) else ("f", cell)


def spawn_stubs(extra, entity=(0,), rand=(0,), alloc=0, transformed=(0, 0, 0)):
    """The stubs of the debris spawn (0x00681D18)."""
    return [Stub(0x007B4D18, args=1, ret=values(extra, "entity", entity)),
            Stub(0x0082F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
            Stub(0x0082DF08, regs=("ecx",), deref=[("ecx", 12)], st0=True, ret=ONE),
            Stub(0x008587A5, ret=values(extra, "rand", rand)),
            Stub(0x0082D990, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x0082EAB8, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)],
                 fills=[(0, b"".join(dword(v) for v in values(extra, "transformed", transformed)))]),
            Stub(0x0082EB80, regs=("ecx",)), Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
            Stub(0x005CABA4, args=1, ret=values(extra, "allocation", [alloc])),
            Stub(0x0067D8F0, regs=("ecx",), args=3, pop=12, deref=[(0, 0x38)])]


def spawn_vectors(read):
    """The debris spawn: the anchor path, the entity path (present and absent), random angles and both allocation results."""
    vectors = []
    constants = image(read, CONSTANTS, CONSTANTS_SIZE)
    entity = (ENT, blob(0x70, {0x3C: ("f", 7.5), 0x60: 0x4000}))
    anchor = (ANCHOR, blob(0x320, {0x300: ("f", 1.0), 0x304: ("f", 2.0), 0x308: ("f", 3.0)}))
    for rand in (0, 1, 16384, 32767, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        extra = {}
        cells = {0x158: ("h", 0x1234), 0x19C: 1, 0x1A8: ANCHOR, 0x1AC: ("f", 0.5), 0x1B0: ("f", -1.0), 0x1B4: ("f", 4.0)}
        vectors.append(run(read, 0x00681D18, 597, [(OBJ, blob(0x400, cells)), anchor, constants], spawn_stubs(extra, rand=[rand], alloc=DEBRIS), ecx=OBJ, **extra))
    for alloc in (DEBRIS, 0):
        extra = {}
        cells = {0x158: ("h", 0xFFFF), 0x19C: 1, 0x1A8: ANCHOR, 0x1AC: NAN, 0x1B0: 0x7F800000, 0x1B4: ("f", -0.0)}
        vectors.append(run(read, 0x00681D18, 597, [(OBJ, blob(0x400, cells)), anchor, constants], spawn_stubs(extra, rand=[100], alloc=alloc), ecx=OBJ, **extra))
    for ent, rand, transformed in ((ENT, 5, (bits(1.0), bits(2.0), bits(3.0))), (ENT, 32000, (NAN, bits(-4.0), 0x7F800000)), (0, 7, (0, 0, bits(100.0)))):
        extra = {}
        cells = {0x158: ("h", 0x00AB), 0x19C: 0, 0x1A8: ANCHOR, 0x38: ("f", 10.0), 0x3C: ("f", 20.0), 0x40: ("f", 30.0), 0x1AC: ("f", 1.0), 0x1B0: ("f", 2.0), 0x1B4: ("f", 3.0)}
        vectors.append(run(read, 0x00681D18, 597, [(OBJ, blob(0x400, cells)), entity, anchor, constants],
                           spawn_stubs(extra, entity=[ent], rand=[rand], alloc=DEBRIS, transformed=transformed), ecx=OBJ, **extra))
    extra = {}
    entity_nan = (ENT, blob(0x70, {0x3C: NAN, 0x60: 0xFFFF0000}))
    cells = {0x158: ("h", 0x00AB), 0x19C: 0, 0x38: NAN, 0x3C: ("f", 20.0), 0x40: 0x7F800000}
    vectors.append(run(read, 0x00681D18, 597, [(OBJ, blob(0x400, cells)), entity_nan, constants], spawn_stubs(extra, entity=[ENT], rand=[9], alloc=DEBRIS), ecx=OBJ, **extra))
    return vectors


def draw_globals(flags):
    """The draw state globals (flags, first and second, the four local words) and their save area."""
    return [(0xAF034C, dword(flags)),
            (0xAF0360, blob(0x20, {0: 0x11111111, 4: 0x22222222, 0x10: 0x33333333, 0x14: 0x44444444, 0x18: 0x55555555, 0x1C: 0x66666666})),
            (0xAAB500, blob(0x20, {}, 0x77))]


def golla_draw_vectors(read):
    """The Golla draw with the guard off and on, several texture words and draw globals, and the tuning and loader functions."""
    vectors = []
    stubs = [Stub(0x0052DDAC, regs=("ecx",), args=2, pop=8), Stub(0x0082DBAC), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0),
             Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0067D5E0, regs=("ecx",)),
             Stub(0x0082FA9C), Stub(0x0082D6FC, args=2), Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x007AA668, regs=("ecx",)),
             Stub(0x0082FAAC), Stub(0x0067CCC8, regs=("ecx",)), Stub(0x0082DA80), Stub(0x0082DAB0)]
    for guard, texture, flags in ((0, 5, 0), (1, 5, 0x11), (1, 0xFFF0, 0xFFFFFFFF), (0x80000000, 0x7FFF, 0x00200820), (1, 0, 0)):
        regions = [(OBJ, blob(0x400, {0x1C4: guard, 0x14C: ("h", texture), 0x24: 0x40ABCD00, 0x38: ("f", 1.5), 0x3C: ("f", -2.5), 0x40: NAN, 0x60: 0x1234,
                                      0x15C: ("f", 1.0), 0x160: ("f", 0.5), 0x164: ("f", 0.25), 0x168: ("f", 0.125)})),
                   (0xA904F4, dword(0x40ABC000))] + draw_globals(flags)
        vectors.append(run(read, 0x00681F70, 306, regions, stubs, ecx=OBJ))
    vectors.append(run(read, 0x006820A4, 31, [(0xA904E8, fill(12, 0x99))]))
    vectors.append(run(read, 0x006824C8, 31, [(0xA904FC, fill(12, 0x99))]))
    vectors.append(run(read, 0x00682C28, 31, [(0xA9050C, fill(12, 0x99))]))
    for alloc in (MODEL, 0):
        extra = {}
        stubs = [Stub(0x008581C5, args=1, ret=values(extra, "new", [alloc])), Stub(0x0052D584, regs=("ecx",), args=2, pop=8)]
        regions = [(0xA9049C, dword(ROOT)), (ROOT + 0x42C, dword(TABLE)), (TABLE + 0x48, dword(0x40BEEF00)), (0xA904F4, dword(0x12121212))]
        vectors.append(run(read, 0x006820C4, 132, regions, stubs, **extra))
    return vectors


def trail_destroy_vectors(read):
    """The trail's deleting destructor with each flag value and the destructor with and without an effect handle."""
    vectors = []
    stubs = [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)), Stub(0x005C2F74, args=1)]
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x00682148, 33, [(OBJ, blob(0x400, {0: 0xDEADBEEF, 0x36C: HANDLE})), (HANDLE, blob(0x10, {8: ("h", 0x0100)}))], stubs, ecx=OBJ, stack=[flags]))
    for handle, word in ((HANDLE, 0x0100), (HANDLE, 0xFFFE), (HANDLE, 0), (0, 0)):
        regions = [(OBJ, blob(0x400, {0: 0xDEADBEEF, 0x36C: handle})), (HANDLE, blob(0x10, {8: ("h", word)}))]
        vectors.append(run(read, 0x0068216C, 138, regions, stubs, ecx=OBJ))
    return vectors


def trail_construct_vectors(read):
    """The trail constructor with several records (including quiet NaN and infinite factors) and handles."""
    vectors = []
    cases = ((("f", 1.0), ("f", 2.0), ("f", 3.0), ("f", 0.5), 0x11), (("f", -1.5), ("f", 1.0e30), ("f", 1.0e-30), ("f", 3.0e10), 0xFFFF),
             (NAN, 0x7F800000, ("f", -0.0), ("f", 2.0), 0), (("f", 4.0), ("f", 5.0), ("f", 6.0), NAN, 0x1234), (("f", 4.0), ("f", 5.0), ("f", 6.0), 0x7F800000, 0x8000),
             (("f", 4.0), ("f", 5.0), ("f", 6.0), ("f", -0.0), 0x4321))
    for k, (a, b, c, scale, word) in enumerate(cases):
        extra = {}
        record = blob(0x30, {0: ("f", 10.0), 4: ("f", 20.0), 8: ("f", 30.0), 0x18: a, 0x1C: b, 0x20: c, 0x24: 0xA5A5A5A5, 0x28: scale, 0x2C: 0x5A5A5A5A})
        stubs = [Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x00509590, args=2, deref=[(0, 12)], ret=values(extra, "effect", [0x40BEEF00 + k]))]
        regions = [(OBJ, blob(0x400)), (RECORD, record), (0x9CB784, dword(0x40777000 + k))]
        vectors.append(run(read, 0x006821F8, 294, regions, stubs, ecx=OBJ, stack=[RECORD, 0x40999000, 0xABCD0000 | word], **extra))
    return vectors


def trail_update_vectors(read):
    """The trail update: the angle counter (negative, wrapping, ordinary), the entity height compare (below, above, NaN, absent) and the handle."""
    vectors = []
    constants = image(read, CONSTANTS, CONSTANTS_SIZE)
    cases = [(0, 10.0, 9.0, HANDLE, ENT), (5, 1.0, 9.0, HANDLE, ENT), (5, 12.0, 9.0, HANDLE, ENT), (5, 9.0, 9.0, HANDLE, ENT), (0x7FFFFFF0, 3.0, 9.0, 0, ENT),
             (0xFFFFFFFF, 3.0, 9.0, HANDLE, ENT), (0x80000000, 3.0, 9.0, HANDLE, ENT), (100, 3.0, 9.0, HANDLE, 0), (100, 3.0, 9.0, 0, 0), (0x40000000, NAN, 9.0, HANDLE, ENT),
             (7, 3.0, NAN, HANDLE, ENT), (0xFFFFFF00, 1.0e38, 0x7F800000, 0, ENT), (1000, 3.0, 9.0, HANDLE, ENT)]
    for count, y, entity_y, handle, entity in cases:
        extra = {}
        stubs = [Stub(0x0082D990, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")),
                 Stub(0x0082EAB8, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)],
                      fills=[(0, b"".join(dword(v) for v in values(extra, "transformed", (bits(1.5), NAN, bits(-2.5)))))]),
                 Stub(0x0082EB80, regs=("ecx",)), Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
                 Stub(0x00508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]), Stub(0x007B4D18, args=1, ret=values(extra, "entity", [entity])),
                 Stub(0x0050B510, args=2, deref=[(0, 12)])]
        cells = {0x348: ("f", 1.0), 0x34C: vec(y), 0x350: ("f", 3.0), 0x354: ("f", 0.5), 0x358: ("f", 0.25), 0x35C: ("f", 0.125),
                 0x36C: handle, 0x370: ("f", 2.0), 0x374: count, 0x378: ("h", 0x77), 8: ("h", 0x0100)}
        regions = [(OBJ, blob(0x400, cells)), (ENT, blob(0x70, {0x3C: vec(entity_y)})), (HANDLE, blob(0x10, {8: ("h", 0x0040)})), constants]
        vectors.append(run(read, 0x00682320, 424, regions, stubs, ecx=OBJ, **extra))
    return vectors


def twins_lifecycle_vectors(read):
    """The Twins destructors, model release and loader."""
    vectors = []
    stubs = [Stub(0x0067CB70, regs=("ecx",)), Stub(0x0067CC20, regs=("ecx",)), Stub(0x0067C61C, regs=("ecx",)), Stub(0x005C2F74, args=1)]
    slot = image(read, 0xB3890C, 4)
    for flags in (0, 1, 2, 3, 0xFFFFFFFF):
        vectors.append(run(read, 0x006824E8, 33, [(OBJ, blob(0x40, {0: 0xDEADBEEF})), slot], stubs, ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x0068250C, 101, [(OBJ, blob(0x40, {0: 0xDEADBEEF})), slot], stubs, ecx=OBJ))
    for model in (0, MODEL, 0xFFFFFFFF):
        vectors.append(run(read, 0x00682574, 30, [(0xA90518, dword(model))], [Stub(0x0044BBAC, regs=("ecx",), args=1, pop=4)]))
    for alloc in (MODEL, 0):
        extra = {}
        stubs = [Stub(0x008581C5, args=1, ret=values(extra, "new", [alloc])), Stub(0x0052D584, regs=("ecx",), args=2, pop=8)]
        regions = [(0xA9049C, dword(ROOT)), (ROOT + 0x42C, dword(TABLE)), (TABLE + 8, dword(ENTRY)), (ENTRY + 0x2C, dword(0x40CAFE00)), (0xA90518, dword(0x12121212))]
        vectors.append(run(read, 0x00682C48, 138, regions, stubs, **extra))
    return vectors


def twins_update_stubs(extra, entity=(0,), alloc=0):
    """The stubs of the Twins update."""
    return [Stub(0x007B4D18, args=1, ret=values(extra, "entity", entity)), Stub(0x005CABA4, args=1, ret=values(extra, "allocation", [alloc])),
            Stub(0x0068327C, regs=("ecx",), args=4, pop=0x10, deref=[(2, 12)]), Stub(0x0067C75C, regs=("ecx",), args=1, pop=4),
            Stub(0x0067D660, regs=("ecx",), args=1, pop=4), Stub(0x0067C7D8, regs=("ecx",)), Stub(0x007AA094, regs=("ecx",)), Stub(0x0067CC34, regs=("ecx",)),
            Stub(0x0067D488, args=4), Stub(0x008144B0, args=5)]


def twins_update_vectors(read):
    """The Twins update across the counter milestones (start, 50 with and without the guard, 109, 130), the state word, the scale fade and the sound."""
    vectors = []
    constants = image(read, CONSTANTS, CONSTANTS_SIZE)
    entity = (ENT, blob(0x70, {0x38: ("f", 5.0), 0x3C: ("f", 6.0), 0x40: ("f", 7.0), 0x1C: ("h", 0x0222)}))
    nan_entity = (ENT, blob(0x70, {0x38: NAN, 0x3C: NAN, 0x40: 0x7F800000, 0x1C: ("h", 0xFFFF)}))
    for counter, guard, state, frame, scale in ((0, 0, 1, 0x00, 1.0), (10, 1, 1, 0xF0, 1.0), (48, 0, 1, 0xFF, 0.5), (49, 1, 1, 0x10, 0.5), (49, 1, 0, 0x10, 0.5),
                                                 (49, 1, 0xFFFF, 0x10, 0.5), (49, 1, 2, 0x10, 0.5), (50, 1, 1, 1, 0.5), (107, 1, 1, 1, 0.5), (108, 1, 1, 1, 0.5),
                                                 (109, 1, 1, 1, -0.5), (109, 1, 1, 1, -1.0), (109, 1, 1, 1, -1.5), (109, 0, 1, 1, NAN), (0x7FFFFFFF, 1, 1, 1, 0.0),
                                                 (0xFFFFFFFF, 1, 1, 1, 0.0), (128, 1, 1, 1, 0.5), (129, 1, 1, 1, 0.5), (130, 1, 1, 1, 0.5), (131, 1, 1, 1, 100.0)):
        extra = {}
        cells = {0x1AC: counter, 0x19C: guard, 0xB8: ("h", state), 0x14C: ("h", frame), 0x17C: ("h", 0x0123), 0x150: 0x9ABC, 0x180: vec(scale), 0x190: ("h", 0x4444)}
        regions = [(OBJ, blob(0x400, cells)), entity, constants]
        vectors.append(run(read, 0x00682894, 594, regions, twins_update_stubs(extra, entity=[ENT, ENT]), ecx=OBJ, **extra))
    for entity_pointer, alloc, region in ((ENT, MODEL, entity), (ENT, 0, entity), (0, MODEL, entity), (ENT, MODEL, nan_entity)):
        extra = {}
        cells = {0x1AC: 49, 0x19C: 0, 0xB8: ("h", 0), 0x14C: ("h", 3), 0x17C: ("h", 0x0123), 0x150: 0x9ABC, 0x180: ("f", 1.0)}
        regions = [(OBJ, blob(0x400, cells)), region, constants]
        vectors.append(run(read, 0x00682894, 594, regions, twins_update_stubs(extra, entity=[entity_pointer], alloc=alloc), ecx=OBJ, **extra))
    for entity_pointer in (ENT, 0):
        extra = {}
        cells = {0x1AC: 129, 0x19C: 1, 0xB8: ("h", 0), 0x14C: ("h", 3), 0x17C: ("h", 0x0123), 0x150: 0x9ABC, 0x180: ("f", 1.0)}
        regions = [(OBJ, blob(0x400, cells)), entity, constants]
        vectors.append(run(read, 0x00682894, 594, regions, twins_update_stubs(extra, entity=[entity_pointer]), ecx=OBJ, **extra))
    return vectors


def twins_draw_vectors(read):
    """The Twins draw with the guard off and on, several texture words and draw globals."""
    vectors = []
    stubs = [Stub(0x0052DDAC, regs=("ecx",), args=2, pop=8), Stub(0x0082DBAC), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0),
             Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082FA9C), Stub(0x0082D6FC, args=2),
             Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x0067D5E0, regs=("ecx",)), Stub(0x007AA668, regs=("ecx",)), Stub(0x0082FAAC),
             Stub(0x0067CCC8, regs=("ecx",)), Stub(0x0082DA80), Stub(0x0082DAB0)]
    for guard, texture, flags in ((0, 5, 0), (1, 5, 0x11), (1, 0xFFF0, 0xFFFFFFFF), (0x80000000, 0x7FFF, 0x00200820), (1, 0, 0)):
        regions = [(OBJ, blob(0x400, {0x19C: guard, 0x14C: ("h", texture), 0x24: 0x40ABCD00, 0x38: ("f", 1.5), 0x3C: ("f", -2.5), 0x40: NAN, 0x60: 0x1234,
                                      0x180: ("f", 1.0), 0x184: ("f", 0.5), 0x188: ("f", 0.25), 0x18C: ("f", 0.125)})),
                   (0xA90518, dword(0x40ABC000))] + draw_globals(flags)
        vectors.append(run(read, 0x00682AE8, 318, regions, stubs, ecx=OBJ))
    return vectors


def collider_destroy_vectors(read):
    """The collider object's deleting destructor with each flag value and its destructor."""
    vectors = []
    stubs = [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)), Stub(0x005C2F74, args=1)]
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x00682CD4, 33, [(OBJ, blob(0x40, {0: 0xDEADBEEF}))], stubs, ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x00682CF8, 102, [(OBJ, blob(0x40, {0: 0xDEADBEEF}))], stubs, ecx=OBJ))
    return vectors


def generate(read):
    """Write the fixtures."""
    write("00681D18_golla_blast_debris.json", spawn_vectors(read))
    write("00681F70_golla_blast_draw.json", golla_draw_vectors(read))
    write("00682148_golla_trail_destroy.json", trail_destroy_vectors(read))
    write("006821F8_golla_trail_construct.json", trail_construct_vectors(read))
    write("00682320_golla_trail_update.json", trail_update_vectors(read))
    write("006824E8_twins_blast_lifecycle.json", twins_lifecycle_vectors(read))
    write("00682894_twins_blast_update.json", twins_update_vectors(read))
    write("00682AE8_twins_blast_draw.json", twins_draw_vectors(read))
    write("00682CD4_twins_collider_destroy.json", collider_destroy_vectors(read))
