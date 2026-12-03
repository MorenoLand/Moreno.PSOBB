"""Batch 229, tag cg: 0x0066D458..0x0066E3BC, the beam display objects, the beam selector panel and the field entity base objects.

The beam display objects (vtables 0x00B35740 and 0x00B356E0) with their animator globals at 0x00A8FD24..0x00A8FD5C and their two factories (0x0066D4C4 and 0x0066D840,
which are not in functions.tsv); the beam selector panel (vtable 0x00B35800) with its archive at 0x00A8FD68; the field entity base object (vtable 0x00B35888) and the
window-holding entity (vtable 0x00B35940). Every callee outside the range is a logging stub; the functions inside the range run for real.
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
ANIM = 0x40220000
AVT = 0x40230000
MOTION = 0x40240000
REGION = 0x40260000
ARCH = 0x40270000
ARCH2 = 0x40271000
REC1 = 0x40272000
REC2 = 0x40273000
WIN = 0x40280000
TEXTURES = 0x40290000
MODEL0 = 0x402A0000
MODEL1 = 0x402A0100
POSTABLE = 0x402B0000
FN_VIEW = 0x40300000
FN_8 = 0x40300100
FN_C = 0x40300200
FN_10 = 0x40300300
FN_30 = 0x40300400
FN_38 = 0x40300500
GL = 0x00A8FD20
GL_SIZE = 0x60


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to an int dword, a float or ("h", int)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, float):
            struct.pack_into("<I", data, offset, bits(value))
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host as call_XXXXXXXX."""
    values = [v & 0xFFFFFFFF for v in values]
    extra["call_%08X" % ident] = values
    return Stub(ident, ret=values, **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=dict(FPU), **extra)


def globals_region(cells=None):
    """The beam globals at 0x00A8FD20..0x00A8FD80 (absolute address -> value)."""
    base = {0xA8FD24: ANIM, 0xA8FD28: 5, 0xA8FD2C: 7, 0xA8FD30: 9, 0xA8FD34: 0x1111, 0xA8FD38: 0xC0DE0006,
            0xA8FD3C: 0xC0DE0000, 0xA8FD40: 0xC0DE0001, 0xA8FD44: 0xC0DE0002, 0xA8FD48: 0xC0DE0003, 0xA8FD4C: 0xC0DE0004, 0xA8FD50: 0xC0DE0005,
            0xA8FD54: TEXTURES, 0xA8FD58: MOTION, 0xA8FD5C: ARCH, 0xA8FD68: ARCH2, 0xA8FD6C: POSTABLE}
    base.update(cells or {})
    return (GL, blob(GL_SIZE, {a - GL: v for a, v in base.items()}))


def serial_region(serial=0x2222, word=0x00040003):
    """The serial word at 0x00A9C4EC and the panel state word at 0x00A9C4F4."""
    return (0xA9C4E0, blob(0x20, {0xC: serial, 0x14: word}))


def object_blob(vtable, cells=None, size=0x100):
    """An object body with recognizable fields."""
    base = {0: vtable, 4: 0x12345678, 8: ("h", 0x0100), 0x38: 1.5, 0x3C: -2.5, 0x40: 3.5, 0x60: 0x2468, 0x88: 1, 0x8C: 0, 0xAC: 0x11AC, 0xB0: 0, 0xBC: 0x77,
            0xC0: 0x66, 0xC4: 0x1234, 0xC8: 0.0, 0xCC: 0.0, 0xD0: 5, 0xDC: POSTABLE}
    base.update(cells or {})
    return blob(size, base)


def vtable_region(address, cells=None):
    """The class vtable at its real address, whose slots hold the logging stub addresses."""
    base = {8: FN_8, 0xC: FN_C, 0x10: FN_10, 0x24: FN_VIEW, 0x30: FN_30, 0x38: FN_38}
    base.update(cells or {})
    return (address, blob(0x80, base))


def animator_regions():
    """The animator object and its vtable (slots 8, 0xC and 0x10)."""
    return [(ANIM, blob(0x20, {0: AVT})), (AVT, blob(0x20, {8: FN_8, 0xC: FN_C, 0x10: FN_10}))]


def animator_stubs(extra):
    """The animator's three virtuals."""
    return [returns(extra, FN_8, [0x8888], regs=("ecx",), args=2, pop=8), returns(extra, FN_C, [0x9999], regs=("ecx",), args=1, pop=4),
            returns(extra, FN_10, [0xAAAA], regs=("ecx",))]


def constants(read):
    """The beam constants (0x00939DB0..0x00939E00) and the type words at 0x009C9640."""
    return [image(read, 0x939DB0, 0x50), image(read, 0x9C9640, 0x70)]


# ----------------------------------------------------------------------------------------------------------------------
# The animator globals, the poll and the update.

def beam_global_vectors(read):
    """0x0066D458, 0x0066D490, 0x0066D4A8, 0x0066D4B4 and 0x0066D6B4."""
    vectors = []
    for serial, last, texture, animator in ((0x2222, 0x2222, 5, ANIM), (0x2222, 0x1111, 5, ANIM), (0x2222, 0x1111, 0xFFFFFFFF, ANIM), (0, 0xFFFFFFFF, 0, ANIM),
                                            (0x2222, 0x1111, 5, 0), (0x2222, 0x1111, 0x80000000, 0), (0xFFFFFFFF, 0, 0x7FFFFFFF, ANIM)):
        extra = {}
        regions = [globals_region({0xA8FD24: animator, 0xA8FD28: texture, 0xA8FD34: last}), serial_region(serial), *animator_regions()]
        vectors.append(run(read, 0x66D458, 55, regions, animator_stubs(extra), **extra))
    for animator, texture in ((ANIM, 5), (ANIM, 0xFFFFFFFF), (0, 5)):
        extra = {}
        regions = [globals_region({0xA8FD24: animator, 0xA8FD28: texture}), *animator_regions()]
        vectors.append(run(read, 0x66D490, 22, regions, animator_stubs(extra), **extra))
    for animator in (ANIM, 0):
        extra = {}
        regions = [globals_region({0xA8FD24: animator}), *animator_regions()]
        vectors.append(run(read, 0x66D4B4, 16, regions, animator_stubs(extra), **extra))
    for textures in (TEXTURES, 0):
        vectors.append(run(read, 0x66D4A8, 12, [globals_region({0xA8FD54: textures})], [Stub(0x829CC8, regs=("ecx",))]))
    nan = NAN
    for frame, count in ((0.0, 10), (5.0, 10), (5.5, 10), (-10.0, 10), (nan, 10), (1.0e30, 10), (-4.0, 1), (0.0, 0), (123456.0, 0), (-3.0, 0x80000001),
                         (4.0e9, 0xFFFFFFFF), (0.0, 0x80000000), (2.25, 6), (1.0, 6), (0.5, 7)):
        regions = [(OBJ, object_blob(0xB35740, {0xC8: frame})), globals_region(), (MOTION, blob(0x20, {4: count})), *constants(read)]
        vectors.append(run(read, 0x66D6B4, 75, regions, [Stub(0x6698E0, regs=("ecx",))], ecx=OBJ))
    write("0066D458_beam_display_globals.json", vectors)


# ----------------------------------------------------------------------------------------------------------------------
# The constructors and factories.

def construct_stubs(extra, session, build, absolute, region):
    """The callees of the two constructors."""
    return [Stub(0x66982C, regs=("ecx",), args=2, pop=8), returns(extra, 0x78B1C4, [session]), returns(extra, 0x6DC358, [build]),
            returns(extra, 0x82E900, [absolute], args=1, pop=4, st0=True), returns(extra, 0x8581C5, [region], args=1),
            Stub(0x640FB4, regs=("ecx",), args=2, pop=8, deref=[(0, 12)])]


def construct_regions(read, vtable, mode, flags=0x0100):
    """The object, the parent task global and the type words."""
    return [(OBJ, object_blob(vtable, {0x8C: mode, 8: ("h", flags)})), (0xACA340, blob(0x20, {0x10: 0x40A00350})), *constants(read)]


def construct_vectors(read):
    """0x0066D540, 0x0066D8BC and the factories 0x0066D4C4 and 0x0066D840."""
    vectors = []
    modes = (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFD, 0x80000000, 0x80000001, 0x7FFFFFFF)
    for entry, size, vtable in ((0x66D540, 369, 0xB35740), (0x66D8BC, 362, 0xB356E0)):
        for mode in modes:
            signed = mode - (1 << 32) if mode >= 1 << 31 else mode
            absolute = bits(float(abs(signed) & 1))
            for session in (1, 2):
                extra = {}
                stubs = construct_stubs(extra, session, 1, absolute, REGION)
                vectors.append(run(read, entry, size, construct_regions(read, vtable, mode), stubs, ecx=OBJ, stack=[0x40A00350, 0xCAFE], **extra))
        for absolute, mode in ((bits(1.9), 3), (bits(2.5), 3), (bits(-1.0), 0xFFFFFFFF), (NAN, 1), (bits(3.0e9), 1), (bits(0.5), 1), (bits(0.0), 1)):
            extra = {}
            stubs = construct_stubs(extra, 1, 1, absolute, REGION)
            vectors.append(run(read, entry, size, construct_regions(read, vtable, mode), stubs, ecx=OBJ, stack=[0x40A00350, 0xCAFE], **extra))
        for session, build, region in ((0, 1, REGION), (1, 0, REGION), (2, 2, REGION), (0, 1, 0), (0, 0, 0)):
            for mode in (1, 0):
                extra = {}
                stubs = construct_stubs(extra, session, build, bits(float(mode)), region)
                vectors.append(run(read, entry, size, construct_regions(read, vtable, mode, 0x00F0), stubs, ecx=OBJ, stack=[0x40A00350, 0xCAFE], **extra))
    for entry, size in ((0x66D4C4, 123), (0x66D840, 123)):
        for alloc in (OBJ, 0):
            for session in (1, 0):
                extra = {}
                stubs = construct_stubs(extra, session, 1, bits(1.0), REGION) + [returns(extra, 0x5CABA4, [alloc], args=1)]
                vectors.append(run(read, entry, size, construct_regions(read, 0xB35740, 1), stubs, stack=[0xBEEF], **extra))
    write("0066D4C4_beam_display_constructors.json", vectors)


# ----------------------------------------------------------------------------------------------------------------------
# The draw.

def draw_stubs(extra, view, models=(MODEL0, MODEL1)):
    """The callees of the draw."""
    return [returns(extra, FN_VIEW, [view], regs=("ecx",), args=2, pop=8), *animator_stubs(extra), Stub(0x81A588, args=2),
            Stub(0x835F78, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
            Stub(0x835068), returns(extra, 0x5B8610, list(models), regs=("ecx",), args=1, pop=4), Stub(0x835090, regs=("ecx",)), Stub(0x82DBAC),
            Stub(0x835574, regs=("ecx", "edx"), args=1, pop=4), Stub(0x82DAB0), Stub(0x835078), Stub(0x82DA80), Stub(0x83603C), Stub(0x829CC8, regs=("ecx",))]


def draw_vectors(read):
    """0x0066D700."""
    vectors = []

    def draw(view=1, mode=0, serial=0x2222, last=0x1111, gl=None, animator=ANIM, frame=3.0):
        extra = {}
        cells = {0xA8FD34: last, 0xA8FD24: animator}
        cells.update(gl or {})
        regions = [(OBJ, object_blob(0xB35740, {0x8C: mode, 0xC8: frame})), vtable_region(0xB35740), globals_region(cells), serial_region(serial), *animator_regions()]
        vectors.append(run(read, 0x66D700, 319, regions, draw_stubs(extra, view), ecx=OBJ, **extra))

    draw(view=0)
    draw(view=0x80000000, mode=1)
    for mode in (0, 1, 2, 0xFFFFFFFF):
        draw(mode=mode)
        draw(mode=mode, serial=0x1111)
    draw(mode=0, gl={0xA8FD30: 0xFFFFFFFF})
    draw(mode=0, gl={0xA8FD30: 0x12345678}, serial=0x1111)
    draw(mode=1, gl={0xA8FD2C: 0xFFFFFFFF})
    draw(mode=1, gl={0xA8FD2C: 0x80000000}, serial=0x1111)
    draw(mode=1, gl={0xA8FD2C: 0xABCDEF01})
    draw(mode=0, gl={0xA8FD28: 0xFFFFFFFF})
    draw(mode=0, animator=0)
    draw(mode=1, animator=0, serial=0x1111, frame=-7.5)
    write("0066D700_beam_display_draw.json", vectors)


# ----------------------------------------------------------------------------------------------------------------------
# The resource load.

def resource_regions(read, zero_count_node=False):
    """The model node graph the load walks (every node a 0x40-byte record of recognizable parts)."""
    nodes = {MODEL1: {0x2C: 0x402C0000}, 0x402C0000: {0x2C: 0x402C1000, 0x30: 0x402D0000}, 0x402C1000: {4: 0xA0, 0x30: 0x402C2000}, 0x402C2000: {4: 0xA1, 0x30: 0x402C3000},
             0x402C3000: {4: 0xA2, 0x30: 0x402C4000}, 0x402C4000: {4: 0xA3, 0x30: 0x402C5000}, 0x402C5000: {4: 0xA4}, 0x402D0000: {4: 0xA5, 0x30: 0x402D1000},
             0x402D1000: {0x30: 0x402D2000}, 0x402D2000: {4: 0xA6}}
    return [(address, blob(0x40, cells)) for address, cells in nodes.items()]


def resource_vectors(read):
    """0x0066DB88."""
    vectors = []
    for archive in (ARCH, 0):
        for textures in ((3, 4, 5), (0xFFFFFFFF, 0, 0x7FFFFFFF), (0, 0xFFFFFFFF, 1)):
            extra = {}
            stubs = [returns(extra, 0x8581C5, [archive], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x5B90D0, regs=("ecx",)),
                     returns(extra, 0x5B8638, [MOTION], regs=("ecx",), args=1, pop=4), returns(extra, 0x5B8624, [TEXTURES], regs=("ecx",), args=1, pop=4),
                     returns(extra, 0x5B8610, [MODEL1], regs=("ecx",), args=1, pop=4), returns(extra, 0x81A630, list(textures), args=2),
                     returns(extra, 0x66F3D4, [ANIM], args=3)]
            regions = [globals_region({a: 0x0BADF00D for a in range(0xA8FD24, 0xA8FD5C, 4)}), *resource_regions(read)]
            vectors.append(run(read, 0x66DB88, 416, regions, stubs, **extra))
    write("0066DB88_beam_resources.json", vectors)


# ----------------------------------------------------------------------------------------------------------------------
# The beam selector panel.

def window_blob(flags, state, extra=None):
    """A window record with the flag word at +0x84 and the state word at +0x86 (the dword at +8 holds the closing flags)."""
    cells = {0x84: ("h", flags), 0x86: ("h", state), 8: ("h", 0x0200)}
    cells.update(extra or {})
    return blob(0x100, cells)


def choice_vectors(read):
    """0x0066DA28, 0x0066DAB4 and 0x0066DB7C."""
    vectors = []
    cases = [(0, 0, 0, 0, 0, 0), (0x02, 1, 0, 0, 1, 1), (0x06, 0, 0, 0, 1, 2), (0x00, 1, 0, 0, 1, 0), (0, 0, 1, 1, 1, 0), (0, 1, 1, 1, 1, 0), (0, 1, 1, 1, 1, 2),
             (0, 0xFFFF, 1, 1, 1, 0), (0, 1, 1, 0, 1, 0), (0, 2, 1, 1, 1, 0), (0x0A, 1, 1, 1, 1, 5), (0x01, 1, 1, 1, 1, 3)]
    for flags, state, active, check_accept, hold, slot in cases:
        extra = {}
        regions = [(OBJ, object_blob(0xB35800, {0xB0: WIN if hold else 0})), (WIN, window_blob(flags, state)), *constants(read)]
        stubs = [returns(extra, 0x7365F4, [slot], regs=("ecx",)), returns(extra, 0x791B48, [WIN if active else 0]), returns(extra, 0x78FD68, [check_accept], regs=("ecx",), args=1, pop=4)]
        vectors.append(run(read, 0x66DA28, 139, regions, stubs, ecx=OBJ, stack=[0x5555], **extra))
    vectors.append(run(read, 0x66DA28, 139, [(OBJ, object_blob(0xB35800, {0xB0: 0})), *constants(read)], [], ecx=OBJ, stack=[0x5555]))
    for held, argument in ((WIN, 0x1234), (0, 0x12345678), (0, 0xFFFFFFFF), (0, 0)):
        extra = {}
        stubs = [returns(extra, 0x73EC50, [0x40A00500], args=1), returns(extra, 0x7354FC, [WIN], args=3), returns(extra, 0x792FE8, [0x40A00600, 0x40A00700, 0x40A00800], args=2),
                 Stub(0x735C90, regs=("ecx",), args=3, pop=12), Stub(0x73608C, regs=("ecx",)), Stub(0x736458, regs=("ecx",)), Stub(0x717D68), Stub(0x791748, args=1)]
        regions = [(OBJ, object_blob(0xB35800, {0xB0: held})), (WIN, window_blob(0x0001, 1)), *constants(read)]
        vectors.append(run(read, 0x66DAB4, 199, regions, stubs, ecx=OBJ, stack=[argument], **extra))
    vectors.append(run(read, 0x66DB7C, 11, [], [Stub(0x668638, regs=("ecx",)), Stub(0x717D48)], ecx=OBJ))
    write("0066DA28_beam_selector_choice.json", vectors)


def panel_lifecycle_vectors(read):
    """0x0066DD28, 0x0066DD4C, 0x0066DD9C, 0x0066E158, 0x0066E1C4 and 0x0066E1E0."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(read, 0x66DD28, 33, [(OBJ, object_blob(0xB35800))], [Stub(0x66873C, regs=("ecx",)), Stub(0x5C2F74, args=1)], ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x66DD4C, 77, [(OBJ, object_blob(0xB35800, {0: 0x1234}))], [Stub(0x66873C, regs=("ecx",))], ecx=OBJ))
    for selection in (0, 1, 2, 5, 0xFFFFFFFF, 0xFFFFFFFE, 0x80000000, 0x7FFFFFFF):
        for count in (9, 0):
            regions = [(OBJ, object_blob(0xB35800, {0x88: selection})), globals_region({0xA8FD68: ARCH2}), (ARCH2, blob(0x440, {0x430: REC2})),
                       (REC2, blob(0x20, {4: count})), *constants(read)]
            vectors.append(run(read, 0x66DD9C, 181, regions, [Stub(0x66982C, regs=("ecx",), args=2, pop=8)], ecx=OBJ, stack=[0x40A00350, 0xCAFE]))
    for selection in (0, 1, 2, 5, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(run(read, 0x66E158, 105, [(OBJ, object_blob(0xB35800, {0x88: selection, 0xD0: 0x5A}))],
                           [Stub(0x669BD8, regs=("ecx",)), Stub(0x61CDB0, args=2)], ecx=OBJ))
    for archive in (ARCH2, 0):
        vectors.append(run(read, 0x66E1C4, 28, [globals_region({0xA8FD68: archive})], [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    for archive in (ARCH2, 0):
        extra = {}
        stubs = [returns(extra, 0x8581C5, [archive], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)]
        regions = [globals_region({0xA8FD68: 0x0BADF00D, 0xA8FD6C: 0x0BADF00D}), (ARCH2, blob(0x440, {0x42C: REC1})), (REC1, blob(0x20, {0xC: 0xFEEDF00D})),
                   *([(0, blob(0x1000, {0x42C: REC1}))] if not archive else [])]
        vectors.append(run(read, 0x66E1E0, 146, regions, stubs, **extra))
    write("0066DD28_beam_selector_lifecycle.json", vectors)


def update_stubs(extra, condition, accept, slot_results=(0x4444,), cursor=(1,), active=(0,), category=(1,), text=0x40A00900):
    """The callees of the selector update."""
    return [returns(extra, 0x669A58, [condition], regs=("ecx",), args=2, pop=8), returns(extra, FN_38, [accept], regs=("ecx",)), returns(extra, FN_30, [slot_results[0]], regs=("ecx",)),
            returns(extra, 0x7365F4, list(cursor), regs=("ecx",)), Stub(0x717D48), Stub(0x79F500, args=1), returns(extra, 0x791B48, list(active)),
            returns(extra, 0x78FD68, list(category), regs=("ecx",), args=1, pop=4), returns(extra, 0x735708, [WIN], args=2, deref=[(0, 8)]),
            returns(extra, 0x793168, [text], args=1),
            Stub(0x857E29, args=4, fills=[(0, b"".join(dword(w) for w in (0x00410041, 0x002D0042, 0x00310030, 0x00000032, 0x00000000, 0, 0, 0)))]),
            Stub(0x735C90, regs=("ecx",), args=3, pop=12, deref=[(0, 0x40)]), Stub(0x73608C, regs=("ecx",)), Stub(0x736458, regs=("ecx",)), Stub(0x717D68), Stub(0x791748, args=1)]


def update_vectors(read):
    """0x0066DE54."""
    vectors = []

    def update(condition=1, accept=1, held=WIN, flags=0x0000, state=0, suppress=0, frame=2.0, turn=1.0, count=9, active=(0,), category=(1,), cursor=(1,), word=0x00040003,
               extra_cells=None):
        extra = {}
        cells = {0xB0: held, 0xCC: frame, 0xC8: turn, 0xDC: POSTABLE, 0xAC: 0x11AC}
        cells.update(extra_cells or {})
        regions = [(OBJ, object_blob(0xB35800, cells)), vtable_region(0xB35800), (WIN, window_blob(flags, state)), (POSTABLE, blob(0x20, {4: count})), serial_region(word=word),
                   (0xAAB200, blob(0x40, {0x18: suppress})), *constants(read), image(read, 0x939EA0, 0x60)]
        stubs = update_stubs(extra, condition, accept, active=active, category=category, cursor=cursor)
        vectors.append(run(read, 0x66DE54, 646, regions, stubs, ecx=OBJ, **extra))

    # The shown paths on an existing window.
    update(flags=0x04)
    update(flags=0x06)
    update(flags=0x02, cursor=(3,))
    update(flags=0x0A, cursor=(0,))
    update(flags=0x00, active=(0,))
    update(flags=0x00, active=(WIN,), state=1, category=(1,), cursor=(2,))
    update(flags=0x00, active=(WIN,), state=0)
    update(flags=0x00, active=(WIN,), state=0xFFFF)
    update(flags=0x00, active=(WIN,), state=1, category=(0,))
    update(flags=0x01, active=(WIN,), state=1, category=(0x100,), cursor=(0xFFFFFFFF,))
    # The window is built when missing, unless the suppress word is set.
    update(held=0)
    update(held=0, flags=0x14)
    update(held=0, suppress=1)
    update(held=0, suppress=0xFFFFFFFF)
    update(held=0, flags=0x04, word=0xFFFF0000)
    # The condition fails or the virtual refuses.
    update(condition=0)
    update(condition=0, held=0)
    update(condition=0x100, accept=0)
    update(accept=0, held=0)
    update(accept=0x80000000, flags=0x04)
    # Frame stepping.
    nan = NAN
    for frame, count in ((0.0, 9), (5.0, 9), (5.5, 9), (nan, 9), (-2.0, 1), (2.0, 0), (0.0, 0x80000000), (1.0e30, 9), (4.0, 6)):
        update(frame=frame, count=count)
    for turn in (0.0, 336.0, -1.0e10, nan, 1.0e-30):
        update(turn=turn, condition=0, held=0)
    update(flags=0x04, word=0)
    write("0066DE54_beam_selector_update.json", vectors)


def draw_panel_vectors(read):
    """0x0066E0DC."""
    vectors = []
    for flag, accept in ((0, 1), (0xFFFFFFFF, 0), (1, 0x100), (1, 1), (5, 1)):
        extra = {}
        regions = [(OBJ, object_blob(0xB35800, {0xD0: flag, 0xCC: 0.75, 0x60: 0x1357})), vtable_region(0xB35800), globals_region({0xA8FD68: ARCH2, 0xA8FD6C: 0x402B0000}),
                   (ARCH2, blob(0x440, {0x42C: REC1, 0x430: REC2})), (REC1, blob(0x20, {8: MODEL0})), (REC2, blob(0x20, {4: MOTION}))]
        stubs = [returns(extra, FN_VIEW, [accept], regs=("ecx",), args=2, pop=8), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
                 Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x82DBAC), Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x82DAB0), Stub(0x82DA80)]
        vectors.append(run(read, 0x66E0DC, 124, regions, stubs, ecx=OBJ, **extra))
    write("0066E0DC_beam_selector_draw.json", vectors)


# ----------------------------------------------------------------------------------------------------------------------
# The field entity base objects.

def entity_vectors(read):
    """0x0066E274, 0x0066E298, 0x0066E2E8 and 0x0066E318."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(read, 0x66E274, 33, [(OBJ, object_blob(0xB35888))], [Stub(0x7B4AEC, regs=("ecx",)), Stub(0x5C2F74, args=1)], ecx=OBJ, stack=[flags]))
    vectors.append(run(read, 0x66E298, 77, [(OBJ, object_blob(0x1234))], [Stub(0x7B4AEC, regs=("ecx",))], ecx=OBJ))
    for parent in (0x40A00350, 0, 0xFFFFFFFF):
        vectors.append(run(read, 0x66E2E8, 47, [(OBJ, object_blob(0x1234))], [Stub(0x7B4B48, regs=("ecx",), args=1, pop=4)], ecx=OBJ, stack=[parent]))
    for flags in (0, 1, 2, 0xFFFFFFFF):
        for held in ((0, 0, 0, 0), (0x40A10000, 0, 0x40A10010, 0), (0, 0x40A10020, 0, 0x40A10030), (0x40A10040, 0x40A10050, 0x40A10060, 0x40A10070)):
            cells = {0x90 + 4 * i: value for i, value in enumerate(held)}
            stubs = [Stub(0x7127B0, regs=("ecx",)), Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
            vectors.append(run(read, 0x66E318, 164, [(OBJ, object_blob(0xB35940, cells))], stubs, ecx=OBJ, stack=[flags]))
    write("0066E274_field_entity_base.json", vectors)


def generate(read):
    """Write every fixture of the batch."""
    beam_global_vectors(read)
    construct_vectors(read)
    draw_vectors(read)
    resource_vectors(read)
    choice_vectors(read)
    panel_lifecycle_vectors(read)
    update_vectors(read)
    draw_panel_vectors(read)
    entity_vectors(read)
