"""Batch 225, tag bx: 0x00665CAC..0x00666AD0, the beat clock glow object and the beat clock digit task.

The glow object (vtable 0x00B347E0) with its target and direction setup (0x00665CAC, 0x00665CFC), its draw (0x00665DD0) and sprite draw (0x006662D4), its
constructor (0x00666964) and the global asset release at 0x0066654C, and the digit task update (vtable 0x00B347C8, 0x00666608). Every callee outside the range
is a logging stub; the functions inside the range run for real.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
ENTRY = 0x40500000
REC = 0x40510000
GLOW = 0x40300000
TASK = 0x40400000
GL = 0x00A8FBA0
GL_SIZE = 0xB0
CONSTS = 0x00939698
AF = 0x00AF0340
AAB = 0x00AAB500
NaN = 0x7FC00000
STORE_RENDER = [(0xAF034C, 0x13572468), (0xAF0360, 0x2468ACE0)]
STORE_COLOR = [(0xAF0370, 0x11111111), (0xAF0374, 0x22222222)]


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE, base=0):
    """A region body of size bytes; cells maps an address (minus base) to a dword, ("h", value) to a word or ("b", value) to a byte."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        offset -= base
        if isinstance(value, tuple):
            if value[0] == "h":
                struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
            else:
                data[offset] = value[1] & 0xFF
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


def glow_object(cells=None):
    """A glow object body with recognizable fields."""
    base = {0: 0xB347E0, 0x38: fb(10.0), 0x3C: fb(2.0), 0x40: fb(-4.0), 0x44: fb(0.5), 0x48: fb(0.25), 0x4C: fb(0.125), 0x5C: 0x1111, 0x60: 0x22222222,
            0x64: 0x33333333, 0x33C: 0xAAAA1234, 0x340: 0x5555, 0x34C: fb(3.0), 0x354: fb(4.0), 0x35C: 3, 0x360: 0, 0x128: 0x77, 0x350: 0x66, 0x358: 0x99}
    base.update(cells or {})
    return blob(0x3B0, base)


def globals_block(cells=None):
    """The settings and state globals at 0x00A8FBA0 (0xB0 bytes)."""
    base = {0xA8FBA0: 0x11111111, 0xA8FBA4: 0x22222222, 0xA8FBAC: fb(1.5), 0xA8FBB0: fb(-2.5), 0xA8FBB4: ("h", 0xFFFE), 0xA8FBBC: fb(2.0), 0xA8FBC0: fb(1.0),
            0xA8FBC4: fb(2.0), 0xA8FBC8: fb(3.0), 0xA8FBE8: ("h", 0), 0xA8FBEC: fb(0.5), 0xA8FBF0: fb(-0.5), 0xA8FC00: fb(1.0), 0xA8FC04: fb(2.0),
            0xA8FC08: fb(3.0), 0xA8FC0C: 0x4000, 0xA8FC10: ("h", 0x7777), 0xA8FC12: ("h", 0), 0xA8FC14: 5, 0xA8FC18: ("b", 0), 0xA8FC1C: 0x40700000,
            0xA8FC20: 0x40710020, 0xA8FC24: 0x40710024, 0xA8FC28: 0x40710028, 0xA8FC2C: 0x4071002C, 0xA8FC30: 0x40710030, 0xA8FC34: 0x40710034,
            0xA8FC38: 0x40710038, 0xA8FC3C: 0x4071003C, 0xA8FC40: 0x40710040, 0xA8FC44: 0x00010002, 0xA8FC48: 0x00020003}
    base.update(cells or {})
    return (GL, blob(GL_SIZE, base, base=GL))


def render_block(cells=None):
    """The render registers around 0x00AF0340 and the saved copies at 0x00AAB500."""
    base = {0xAF034C: 0x00000010, 0xAF0360: 0xA0A0A0A0, 0xAF0364: 0xB0B0B0B0, 0xAF0370: fb(0.25), 0xAF0374: fb(0.5), 0xAF0378: fb(0.75), 0xAF037C: fb(1.0)}
    base.update(cells or {})
    return [(AF, blob(0x40, base, base=AF)), (AAB, fill(0x20, 0x5A))]


def sprite_regions(read, entry=ENTRY, texture=0x40800000, area=None):
    """The sprite texture global, the entry record and its float area, the constants and the constant color."""
    area = area or [fb(1.0), fb(2.0), fb(3.0), fb(0.0), fb(1.0), fb(0.0)]
    return [(0xA73344, dword(texture)), (ENTRY, blob(0x20, {4: REC})), (REC, b"".join(dword(v) for v in area) + fill(8)),
            image(read, CONSTS, 0x30), image(read, 0x9FF9B0, 0x10)]


def glow_stubs(extra, length=2.5, rot=(0x3FC00000, 0x40000000, 0xC0400000), turn_write=(0x12345678, 0x0000BEEF), squared=3.0, entry=ENTRY,
               distance=3.0, turn_returns=(0x1000, 0x2000), models=(0x40600000, 0x40600100), angles_out=(0x1111, 0x2222)):
    """The callees of the glow object functions."""
    extra["rot"] = list(rot)
    extra["turn_write"] = list(turn_write)
    extra["angles_out"] = list(angles_out)
    return [
        Stub(0x770748, regs=("ecx",), args=1, pop=4),
        Stub(0x7B9CCC, regs=("ecx",), args=1, pop=4),
        Stub(0x7B4F54, regs=("ecx",)),
        returns(extra, 0x83173C, [fb(length)], regs=("ecx",), deref=[("ecx", 12)], st0=True),
        Stub(0x7829F4, args=3, deref=[(1, 12)], fills=[(0, b"".join(dword(v) for v in rot))]),
        Stub(0x7A8E2C, args=3, deref=[(0, 12)], writes=[(1, turn_write[0]), (2, turn_write[1])]),
        Stub(0x82DF08, regs=("ecx",), deref=[("ecx", 12)], st0=True),
        Stub(0x82D990, regs=("ecx",)),
        Stub(0x82D8BC, regs=("ecx", "edx")),
        Stub(0x830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)]),
        Stub(0x82EB80, regs=("ecx",)),
        Stub(0x82D6FC, args=2, stores=STORE_RENDER),
        returns(extra, 0x7A8C74, list(turn_returns), args=3),
        Stub(0x8316B4, regs=("ecx",), deref=[("edx", 12)]),
        Stub(0x82FA0C, regs=("ecx",), args=3, pop=12),
        Stub(0x82D710, args=1, deref=[(0, 16)], stores=STORE_COLOR),
        returns(extra, 0x82DEF4, [fb(squared)], regs=("ecx",), deref=[("ecx", 12)], st0=True),
        Stub(0x83CDB0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)]),
        Stub(0x829CC8, regs=("ecx",)),
        Stub(0x7A954C),
        Stub(0x7A9558),
        Stub(0x7A9564),
        returns(extra, 0x5B8610, list(models), regs=("ecx",), args=1, pop=4),
        Stub(0x82E1E8, args=1),
        returns(extra, 0x7806DC, [entry], args=3, deref=[(0, 12)]),
        returns(extra, 0x836208, [fb(distance)], args=2, deref=[(0, 24), (1, 12)], st0=True),
        Stub(0x7A8D98, args=3, deref=[(0, 12)], relative=True, writes=[(1, angles_out[0]), (2, angles_out[1])]),
        Stub(0x82D7B0),
        Stub(0x82DA80),
        Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x830B74, regs=("ecx",), args=3, pop=12),
        Stub(0x830C04, regs=("ecx", "edx")),
        Stub(0x82E9E4, regs=("ecx", "edx")),
        Stub(0x831290, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x82DBAC),
        Stub(0x82DAB0),
        Stub(0x82BCB4, args=3, deref=[(0, 32)]),
        Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x800B5C, args=1),
    ]


def target_vectors(read):
    """0x00665CAC and 0x00665CFC."""
    vectors = []
    for applied in (0, 1, 0x8000):
        for serial, current in ((5, 3), (3, 3), (2, 3), (0xFFFFFFFF, 0), (0, 0xFFFFFFFF), (0x7FFFFFFF, 0x80000000)):
            extra = {}
            regions = [(OBJ, glow_object({0x35C: current})), globals_block({0xA8FC12: ("h", applied), 0xA8FC14: serial})]
            vectors.append(run(read, 0x00665CAC, 78, regions, glow_stubs(extra), ecx=OBJ, **extra))
    for flag in (1, 0xFF):
        for serial, current in ((5, 3), (2, 3)):
            extra = {}
            regions = [(OBJ, glow_object({0x35C: current})), globals_block({0xA8FC14: serial, 0xA8FC18: ("b", flag)})]
            vectors.append(run(read, 0x00665CAC, 78, regions, glow_stubs(extra, length=0.5), ecx=OBJ, **extra))
    for flag in (0, 1, 0xFF, 2):
        for angle in (0, 0x4000, 0xFFFFC000):
            extra = {}
            regions = [(OBJ, glow_object()), globals_block({0xA8FC18: ("b", flag)})]
            vectors.append(run(read, 0x00665CFC, 210, regions, glow_stubs(extra), ecx=OBJ, stack=[angle], **extra))
    for length in (0.0, -1.0, 1.0e20, 6.0e-39):
        extra = {}
        regions = [(OBJ, glow_object()), globals_block()]
        vectors.append(run(read, 0x00665CFC, 210, regions, glow_stubs(extra, length=length), ecx=OBJ, stack=[0x1234], **extra))
    extra = {}
    vectors.append(run(read, 0x00665CFC, 210, [(OBJ, glow_object()), globals_block()], glow_stubs(extra, length=float("nan")), ecx=OBJ, stack=[7], **extra))
    write("00665CAC_glow_target.json", vectors)


def draw_regions(read, obj=None, gl=None, render=None, texture=0x40800000, entry=ENTRY, area=None):
    """The regions of a glow object draw."""
    return [(OBJ, glow_object(obj)), globals_block(gl), *render_block(render), *sprite_regions(read, entry, texture, area)]


def draw_vectors(read):
    """0x00665DD0 and 0x006662D4."""
    vectors = []

    def draw(obj=None, gl=None, render=None, texture=0x40800000, area=None, **options):
        extra = {}
        stubs = glow_stubs(extra, **options)
        vectors.append(run(read, 0x00665DD0, 1284, draw_regions(read, obj, gl, render, texture, options.get("entry", ENTRY), area), stubs, ecx=OBJ, **extra))

    for mode in (0, 1, 2, 3, 6, 4, 5):
        draw(gl={0xA8FBE8: ("h", mode)})
    draw(gl={0xA8FBE8: ("h", 3), 0xA8FBEA: ("h", 0x1234)})
    for length in (0.0, -3.0, 0.5, 1.0e-9, 1.0e12, 3.0e-3):
        draw(gl={0xA8FBE8: ("h", 3)}, length=length)
    draw(length=0.0, obj={0x44: fb(9.0), 0x48: fb(8.0), 0x4C: fb(7.0)})
    draw(length=float("nan"), gl={0xA8FBE8: ("h", 1)})
    draw(gl={0xA8FC1C: 0})
    draw(gl={0xA8FC1C: 0, 0xA8FBE8: ("h", 6)})
    draw(obj={0x360: 5})
    draw(obj={0x360: 0xFFFF0000})
    for squared in (0.0, -2.0):
        draw(squared=squared)
    draw(gl={0xA8FBBC: fb(0.0)})
    draw(gl={0xA8FBBC: fb(-3.5)}, obj={0x3C: fb(1.0e8)})
    draw(turn_write=(0x0000BEEF, 0xFFFF0001), turn_returns=(0xDEADBEEF, 0x01020304))
    draw(render={0xAF034C: 0xFFFFFFFF, 0xAF0370: fb(9.0), 0xAF0364: 7})
    draw(obj={0x5C: 0xFFFFFFF0, 0x33C: 0xFFFFFFFF}, length=2.0)
    draw(entry=0)
    draw(texture=0)
    for distance in (0.0, 1.0, -0.5, -1.0, 100.0, -0.25, 1.0e30):
        draw(distance=distance)
    draw(distance=-0.1, area=[fb(-1.0), fb(5.0), fb(0.5), fb(1.0), fb(0.0), fb(-1.0)])
    draw(angles_out=(0xFFFFC000, 0x4000), distance=2.0)
    for distance in (0.0, 3.0, -0.5, -1.0, 1.0e30):
        extra = {}
        vectors.append(run(read, 0x006662D4, 630, draw_regions(read), glow_stubs(extra, distance=distance), ecx=OBJ, **extra))
    for texture, entry in ((0, ENTRY), (0x40800000, 0)):
        extra = {}
        vectors.append(run(read, 0x006662D4, 630, draw_regions(read, texture=texture, entry=entry), glow_stubs(extra, entry=entry), ecx=OBJ, **extra))
    extra = {}
    vectors.append(run(read, 0x006662D4, 630, draw_regions(read), glow_stubs(extra, distance=float("nan")), ecx=OBJ, **extra))
    write("00665DD0_glow_draw.json", vectors)


def assets_vectors(read):
    """0x0066654C and 0x00666964."""
    vectors = []
    for bank in (0, 0x40700000):
        for slots in ((0x40710020,) * 9, (0, 0x40710024, 0, 0x4071002C, 0, 0, 0x40710038, 0, 7)):
            extra = {}
            cells = {0xA8FC1C: bank, 0xA8FC12: ("h", 0x55)}
            for index, slot in enumerate(slots):
                cells[0xA8FC20 + 4 * index] = slot
            vectors.append(run(read, 0x0066654C, 115, [globals_block(cells)], glow_stubs(extra), **extra))
    for position, flag in (((1.0, 2.0, 3.0), 0), ((0.0, -2.0, 0.5), 1)):
        extra = {}
        cells = {0xA8FBC0: fb(position[0]), 0xA8FBC4: fb(position[1]), 0xA8FBC8: fb(position[2]), 0xA8FC18: ("b", flag), 0xA8FC10: ("h", 0x4321)}
        regions = [(OBJ, glow_object({0x364: 0x55, 0x368: 0x66, 0x36C: 0x77, 0x398: 0x88})), globals_block(cells)]
        vectors.append(run(read, 0x00666964, 363, regions, glow_stubs(extra), ecx=OBJ, stack=[0x40A00000 + flag], **extra))
    write("0066654C_glow_assets.json", vectors)


def pending_vectors(read):
    """0x006665C0, a function missing from the function table."""
    vectors = []
    packet = 0x40A10000
    for index, (serial, angle, flag, x, z) in enumerate(((1, 0x4000, 0, fb(5.0), fb(-6.0)), (0xFFFFFFFF, 0, 1, 0, 0x80000000), (7, 0xFFFFC000, 0xFF, fb(1.5), fb(2.5)),
                                                         (0x80000000, 0x1234, 0x1FF, NaN, 0x7F800000), (0, 1, 2, 0xDEADBEEF, 0xCAFEBABE), (9, 9, 0x80, 9, 9))):
        cells = {4: serial, 8: angle, 0xC: x, 0x10: z, 0x14: flag}
        gl = globals_block({0xA8FC12: ("h", 0x55 + index), 0xA8FC04: 0x77777777, 0xA8FC18: ("b", 0x33 if index % 2 else 0)})
        vectors.append(run(read, 0x006665C0, 69, [(packet, blob(0x20, cells)), gl], stack=[packet]))
    write("006665C0_glow_pending_target.json", vectors)


def task_stubs(extra, pad_word=1, pad_button=1, beat=123, change=None, allocs=(GLOW, 0x40310000, 0x40320000, 0x40330000, 0x40340000)):
    """The callees of the digit task and of the glow object it builds."""
    if change is None:
        change = fb(1.0)
    return [
        returns(extra, 0x7C1100, [pad_word], regs=("ecx",), args=1, pop=4),
        returns(extra, 0x7C1160, [pad_button], regs=("ecx",), args=1, pop=4),
        returns(extra, 0x77BAB4, [beat]),
        returns(extra, 0x82E900, [change], args=1, pop=4, st0=True),
        returns(extra, 0x5CABA4, list(allocs), args=1),
        Stub(0x6671CC, regs=("ecx",), args=4, pop=0x10, deref=[(0, 12)]),
        Stub(0x667178, regs=("ecx",), args=5, pop=0x14, deref=[(0, 12)]),
        Stub(0x770748, regs=("ecx",), args=1, pop=4),
        Stub(0x7B9CCC, regs=("ecx",), args=1, pop=4),
        Stub(0x7B4F54, regs=("ecx",)),
    ]


def task_regions(read, last=122, cells=None):
    """The task, the globals, the tables and the glow object a triggered update builds."""
    return [(TASK, blob(0x40, {0x1C: last})), globals_block(cells), (0xA0F67C, dword(0x5678) + fill(8) + dword(0x1234)),
            (0xACA360, dword(0x40900002) + fill(0x10) + dword(0x40900001)), image(read, 0x9C9000, 0x348), image(read, 0x9C9370, 0x20), (GLOW, glow_object())]


def task_vectors(read):
    """0x00666608."""
    vectors = []

    def update(beat=123, last=122, counters=(0x00010002, 0x00020003), pad=(1, 1), change=None, **options):
        extra = {}
        cells = {0xA8FC44: counters[0], 0xA8FC48: counters[1]}
        if change is None:
            delta = struct.unpack("<f", struct.pack("<f", float((beat - last + 2**31) % 2**32 - 2**31)))[0]
            change = fb(abs(delta))
        stubs = task_stubs(extra, pad_word=pad[0], pad_button=pad[1], beat=beat, change=change, **options)
        vectors.append(run(read, 0x00666608, 860, task_regions(read, last, cells), stubs, ecx=TASK, **extra))

    for pad in ((0, 0), (1, 0), (1, 1), (0xFFFF0000, 2)):
        for counters in ((0x00010002, 0x00020003), (0x000103E6, 0x000203E6), (0x000003E7, 0x00007FFF), (0x0001FFFF, 0xFFFF03E7), (0x00018000, 0x00008000), (0x03E70000, 0x03E70000)):
            update(pad=pad, counters=counters, beat=50, last=50)
    for beat, last in ((123, 122), (0, 999), (999, 0), (7, 7), (7, 5), (1, 0), (1000, 1001), (50, 51), (-13, -14), (2000009, 2000008), (9, 8), (10, 9)):
        update(beat=beat, last=last)
    update(change=NaN)
    update(change=fb(-1.0))
    update(change=0x7F800000)
    update(allocs=(0, 0x40310000, 0x40320000, 0x40330000, 0x40340000))
    update(allocs=(GLOW, 0, 0x40320000, 0, 0x40340000))
    update(allocs=(GLOW, 0x40310000, 0, 0x40330000, 0))
    update(allocs=(GLOW, 0, 0, 0, 0))
    update(pad=(1, 1), counters=(0x00010002, 0x00020003), beat=5, last=4)
    write("00666608_beat_digit_task.json", vectors)


def generate(read):
    """Write every fixture of this module."""
    target_vectors(read)
    draw_vectors(read)
    assets_vectors(read)
    pending_vectors(read)
    task_vectors(read)
