"""Batch 225, tag by: 0x00666AD0..0x006679A4, the input pulse effect objects and the collider decoration entity.

The controller (vtable 0x00B347C8, factory 0x00666AE4), the pulse object (0x00B34940, built by 0x00667178 and 0x006671CC), the burst object (0x00B34950) and its
resource loader at 0x00667570, then the collider decoration entity (0x00B34A00) with its factory at 0x00667860 (not listed in functions.tsv). Every callee
outside the range is a logging stub; the functions inside the range run for real.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OBJ2 = 0x40210000
POS = 0x40220000
SETDATA = 0x40230000
TASK = 0x40310000
MODEL = 0x40300000
SUB1 = 0x40301000
SUB2 = 0x40302000
SUB3 = 0x40303000
ARCH = 0x40400000
TEXTURES = 0x40500000
GL = 0xA8FBB0
GL_SIZE = 0xD0
NaN = 0x7FC00000
VTABLE_PULSE = 0xB34940
VTABLE_BURST = 0xB34950
VTABLE_ENTITY = 0xB34A00

MODE, MASK, LIMIT = 0xA8FBE8, 0xA8FC10, 0xA8FBB4
ARCHIVE = 0xA8FC1C
BURST_TEX1, BURST_TEX2 = 0xA8FC30, 0xA8FC34
PULSE_TEX1, PULSE_TEX2 = 0xA8FC3C, 0xA8FC40
ENT_TEX, ENT_ARCH = 0xA8FC70, 0xA8FC74


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE, base=0):
    """A region body of size bytes (seed filled); cells maps an offset (or address - base) to a dword, ("h", v) word or ("b", v) byte."""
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


def globals_region(cells=None):
    """The block of globals at 0x00A8FBB0 (absolute address -> value cells)."""
    return (GL, blob(GL_SIZE, cells, base=GL))


def parents_region():
    """The task list globals at 0x00ACA348, 0x00ACA350 and 0x00ACA374."""
    return (0xACA340, blob(0x40, {0xACA348: 0x40A00348, 0xACA350: 0x40A00350, 0xACA374: 0x40A00374}, base=0xACA340))


def constants(read):
    """The float constants the pulse and burst read (0x00939620..0x00939670)."""
    return image(read, 0x939620, 0x50)


def model_regions():
    """The model node chain the pulse draw follows."""
    return [
        (MODEL, blob(0x40, {4: 0x11111111, 0x2C: SUB1})),
        (SUB1, blob(0x40, {4: 0x22222222, 0x30: SUB2})),
        (SUB2, blob(0x40, {4: 0x33333333, 0x30: SUB3})),
        (SUB3, blob(0x40, {4: 0x44444444})),
    ]


def pulse_stubs(extra, alloc=OBJ2, beat=0, task=TASK, models=(MODEL,)):
    """The callees of the controller, the pulse and burst objects."""
    return [
        Stub(0x8193CC, regs=("ecx",), args=1, pop=4),
        Stub(0x8171E8, regs=("ecx",)),
        Stub(0x5C2F74, args=1),
        returns(extra, 0x5CABA4, [alloc], args=1),
        returns(extra, 0x77BAB4, [beat]),
        Stub(0x717E44),
        Stub(0x50B7A4, args=3, deref=[(0, 12)]),
        Stub(0x50B510, args=2, deref=[(0, 12)]),
        Stub(0x4D4288, args=1),
        Stub(0x814298, args=4, deref=[(1, 12)]),
        returns(extra, 0x509DC4, [task], args=4, deref=[(0, 12), (1, 12)]),
        Stub(0x508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
        Stub(0x6EB9F8, regs=("ecx",), args=5, pop=0x14, deref=[(0, 12)]),
        returns(extra, 0x5B8610, list(models), regs=("ecx",), args=1, pop=4),
        Stub(0x829CC8, regs=("ecx",)),
        Stub(0x82D7B0),
        Stub(0x82DA80),
        Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x82D8BC, regs=("ecx", "edx")),
        Stub(0x830C04, regs=("ecx", "edx")),
        Stub(0x82FA0C, regs=("ecx",), args=3, pop=12),
        Stub(0x8321D8, args=1),
        Stub(0x82E1E8, args=1),
    ]


def object_cells(vtable, cells=None):
    """An effect object body: position (1.5, 2.5, -3.5) at +0x1C, recognizable fields elsewhere and the given overrides."""
    base = {0: vtable, 4: 0x12345678, 0x1C: fb(1.5), 0x20: fb(2.5), 0x24: fb(-3.5), 8: ("h", 0x0100)}
    base.update(cells or {})
    return base


# The controller.

def controller_vectors(read):
    """0x00666AD0, 0x00666AE4, 0x00666B54 and 0x00666BC8."""
    vectors = []
    for word in (0, 0x33, 0xFFFF, 0xFFCC, 0x1234, 0x8001):
        vectors.append(run(read, 0x666AD0, 19, [globals_region({MASK: ("h", word)})]))
    vectors.append(run(read, 0x666BC8, 31, [globals_region({0xA8FBF4: 0x11111111, 0xA8FBF8: 0x22222222, 0xA8FBFC: 0x33333333})]))
    for beat in (0, 999, 0xFFFFFFFF):
        extra = {}
        regions = [(OBJ, blob(0x40, {4: 0x11111111})), globals_region({0xA8FC44: 0x5555, 0xA8FC48: 0x6666})]
        vectors.append(run(read, 0x666B54, 115, regions, pulse_stubs(extra, beat=beat), ecx=OBJ, stack=[0x40A00100 + beat], **extra))
    for alloc, beat in ((OBJ, 17), (OBJ2, 998), (0, 5)):
        extra = {}
        regions = [(OBJ, blob(0x40, {4: 0x11111111})), (OBJ2, blob(0x40, {4: 0x22222222})), globals_region({0xA8FC44: 0x5555, 0xA8FC48: 0x6666}), parents_region()]
        vectors.append(run(read, 0x666AE4, 110, regions, pulse_stubs(extra, alloc=alloc, beat=beat), **extra))
    write("00666AD0_input_pulse_controller.json", vectors)
    return len(vectors)


# The pulse and burst objects.

def pulse_regions(read, cells=None, gl=None, models=True):
    """A pulse object with its constants, globals, task lists and model chain."""
    regions = [(OBJ, blob(0xA0, object_cells(VTABLE_PULSE, cells))), (OBJ2, blob(0x60)), globals_region(gl), constants(read), parents_region()]
    return regions + (model_regions() if models else [])


def step_vectors(read):
    """0x00666BE8 in every mode."""
    vectors = []

    def step(mode, counter, side=0, alt=0, alloc=OBJ2, limit=0x0010, y=2.5):
        extra = {}
        cells = {0x28: side, 0x30: counter - 1, 0x40: alt, 0x20: y if isinstance(y, int) else fb(y)}
        vectors.append(run(read, 0x666BE8, 936, pulse_regions(read, cells, {MODE: ("h", mode), LIMIT: ("h", limit), 0xA8FC10: ("h", 0x33)}, models=False),
                           pulse_stubs(extra, alloc=alloc), ecx=OBJ, **extra))

    for side in (0, 1):
        for alt in (0, 1):
            step(0, 1, side, alt, limit=(0x0010, 0xFFF0, 0x7FFF, 0x8000)[side * 2 + alt])
    step(0, 1, alloc=0)
    step(0, 1, 1, 1, alloc=0)
    for counter in (0, 2, 5, -1, 0x7FFFFFFF):
        step(0, counter, 1, 0)
    for counter in (1, 4, 5, 10, 29, 30, 31, 35, 0, -5, -4, 0x7FFFFFFF):
        step(6, counter, counter & 1)
    step(6, 5, 0, y=NaN)
    step(6, 10, 1, y=-1.0e30)
    for counter in (1, 2, 0, 5, -1):
        for side in (0, 1):
            step(2, counter, side)
    step(2, 1, 1, y=NaN)
    for mode in (1, 3, 5, 7, 0xFFFF):
        for side in (0, 1):
            for counter in (5, 50, 51, 55, 10, 3, 0, -5, 0x7FFFFFFF):
                if (mode, side) in ((1, 0), (1, 1), (7, 1)) or counter in (5, 51, 0):
                    step(mode, counter, side)
    step(1, 5, 0, alloc=0)
    step(3, 25, 1, alloc=0)
    step(1, 5, 1, y=NaN)
    step(1, 15, 0, y=3.0e38)
    return vectors


def draw_pulse_vectors(read):
    """0x00666F90."""
    vectors = []
    for held in (0, 1):
        spins = (0, 0x100, 0x3C71, 0x3C72, 0x4000, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000) if held else (0, 0x38E, 0x38F, 0x500, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF)
        for spin in spins:
            for side in (0, 1):
                if side == 0 and spin in (0x100, 0x38F, 0x7FFFFFFF):
                    continue
                extra = {}
                cells = {0x28: side, 0x38: spin, 0x3C: held}
                gl = {ARCHIVE: ARCH, PULSE_TEX1: 0x40C00001, PULSE_TEX2: 0x40C00002}
                vectors.append(run(read, 0x666F90, 253, pulse_regions(read, cells, gl), pulse_stubs(extra), ecx=OBJ, **extra))
    for held in (0, 1):
        extra = {}
        gl = {ARCHIVE: ARCH, PULSE_TEX1: 0x40C00001, PULSE_TEX2: 0x40C00002}
        vectors.append(run(read, 0x666F90, 253, pulse_regions(read, {0x28: 1, 0x38: 0x1000, 0x3C: held}, gl), pulse_stubs(extra, models=(0,)), ecx=OBJ, **extra))
    return vectors


def update_pulse_vectors(read):
    """0x00667090."""
    vectors = []
    hits = {(1, 0): 0x01, (1, 1): 0x10, (0, 0): 0x02, (0, 1): 0x20}
    timers = [(0, 5), (5, 5), (7, 5), (0xFFFFFFFF, 0), (3, 0xFFFFFFFE)]
    k = 0
    for (side, alt), bit in hits.items():
        for word in (bit, 0, 0x33 & ~bit, 0xFFFF, 0x8000 | bit, 0x8000):
            elapsed, duration = timers[k % len(timers)]
            mode = (0, 2, 6, 1)[k % 4]
            k += 1
            extra = {}
            cells = {0x28: side, 0x40: alt, 0x2C: elapsed, 0x34: duration, 0x30: 0x77, 0x3C: 0x99, 0x38: 0x1111}
            gl = {MASK: ("h", word), MODE: ("h", mode), LIMIT: ("h", 0x20)}
            vectors.append(run(read, 0x667090, 151, pulse_regions(read, cells, gl, models=False), pulse_stubs(extra), ecx=OBJ, **extra))
    return vectors


def pulse_object_vectors(read):
    """The pulse destructors and constructors."""
    vectors = []
    extra = {}
    vectors.append(run(read, 0x667128, 77, pulse_regions(read, models=False), pulse_stubs(extra), ecx=OBJ, **extra))
    for flags in (0, 1, 2, 3):
        extra = {}
        vectors.append(run(read, 0x6676CC, 33, pulse_regions(read, models=False), pulse_stubs(extra), ecx=OBJ, stack=[flags], **extra))
    position = (POS, blob(0x20, {0: fb(10.5), 4: fb(-20.25), 8: 0x40490FDB}))
    for side, alt, duration, parent in ((0, 0, 30, 0x40A00001), (1, 1, 0x7FFFFFFF, 0x40A00002), (7, 0xFFFFFFFF, 0, 0x40A00003)):
        extra = {}
        regions = [(OBJ, blob(0x100)), position]
        vectors.append(run(read, 0x667178, 84, regions, pulse_stubs(extra), ecx=OBJ, stack=[POS, side, alt, duration, parent], **extra))
    for side, duration, parent in ((0, 30, 0x40A00001), (1, 0x7FFFFFFF, 0x40A00002)):
        extra = {}
        regions = [(OBJ, blob(0x100)), position]
        vectors.append(run(read, 0x6671CC, 81, regions, pulse_stubs(extra), ecx=OBJ, stack=[POS, side, duration, parent], **extra))
    return vectors


def burst_regions(read, cells=None, gl=None, models=False):
    """A burst object with its constants, globals, task lists, an effect task and the model chain."""
    regions = [(OBJ, blob(0xA0, object_cells(VTABLE_BURST, cells))), (OBJ2, blob(0x60)), (TASK, blob(0x40, {8: ("h", 0x0100)})), globals_region(gl),
               constants(read), parents_region()]
    return regions + (model_regions() if models else [])


def draw_burst_vectors(read):
    """0x00667220."""
    vectors = []
    cases = []
    for archive in (0, ARCH):
        for second in (0, 0x40C00030):
            for mode in (0, 6, 2):
                for side in (1, 0, 2):
                    cases.append((archive, second, mode, side))
    for archive, second, mode, side in cases:
        if archive == 0 and second == 0 and mode != 0:
            continue
        if side == 2 and (mode == 2 or second == 0):
            continue
        extra = {}
        cells = {0x50: side, 0x34: 0x1234 + side}
        gl = {ARCHIVE: archive, BURST_TEX1: second, BURST_TEX2: 0x40C00034, MODE: ("h", mode)}
        vectors.append(run(read, 0x667220, 139, burst_regions(read, cells, gl), pulse_stubs(extra, models=(MODEL,)), ecx=OBJ, **extra))
    return vectors


def update_burst_vectors(read):
    """0x006672AC."""
    vectors = []

    def update(cells=None, gl=None, task=TASK, y=None):
        extra = {}
        base = {0x44: 0, 0x48: 100, 0x4C: 0, 0x50: 1, 0x54: 0, 0x3C: 0, 0x40: 0, 0x34: 0x1000}
        base.update(cells or {})
        if y is not None:
            base[0x20] = y
        gl_cells = {MASK: ("h", 0), MODE: ("h", 0)}
        gl_cells.update(gl or {})
        vectors.append(run(read, 0x6672AC, 488, burst_regions(read, base, gl_cells), pulse_stubs(extra, task=task), ecx=OBJ, **extra))

    for elapsed, limit in ((5, 5), (6, 5), (0, 0), (4, 5), (0xFFFFFFFF, 3), (3, 0xFFFFFFFF), (0x7FFFFFFF, 0x7FFFFFFF)):
        update({0x44: elapsed, 0x48: limit, 0x4C: elapsed & 1})
    for side in (0, 1):
        for alt in (0, 1):
            bit = {(1, 0): 0x01, (1, 1): 0x10, (0, 0): 0x02, (0, 1): 0x20}[(side, alt)]
            for word in (bit, 0, 0x33 & ~bit, 0xFFFF, 0x8000 | bit, 0x8000):
                update({0x50: side, 0x54: alt}, {MASK: ("h", word)})
    for step in (0, 1, 18, 19, 20, 21, 998, 999, 1000, 0x7FFFFFFF, 0xFFFFFFFF, 0xFFFFFF9C, 0x80000000, 0x80000001):
        update({0x4C: 1, 0x40: step, 0x34: 0x7FFFFF00 + step % 16}, task=TASK)
    update({0x4C: 1, 0x40: 5, 0x3C: TASK})
    update({0x4C: 1, 0x40: 25, 0x3C: TASK, 0x34: 0xFFFFFFFF})
    update({0x4C: 1, 0x40: 5}, task=0)
    update({0x4C: 1, 0x40: 25}, task=0)
    update({0x4C: 1, 0x40: 5}, {MODE: ("h", 6)})
    update({0x4C: 1, 0x40: 30}, {MODE: ("h", 6)})
    update({0x4C: 1, 0x40: 5, 0x3C: TASK}, {MODE: ("h", 6)})
    for y in (NaN, fb(-1.0e30), fb(3.0e38), 0, fb(123456.75)):
        update({0x4C: 1, 0x40: 12}, y=y)
        update({0x4C: 1, 0x40: 500, 0x3C: TASK}, y=y)
    update({0x4C: 1, 0x40: 5, 0x3C: TASK, 0x44: 99, 0x48: 100})
    update({0x4C: 1, 0x40: 5, 0x3C: TASK, 0x44: 100, 0x48: 100})
    return vectors


def burst_object_vectors(read):
    """The burst constructor and destructors."""
    vectors = []
    for y, parent in ((fb(-20.25), 0x40A00011), (NaN, 0x40A00012), (fb(1.0e38), 0x40A00013), (0, 0x40A00014)):
        for side, alt in ((1, 0), (0, 1)):
            extra = {}
            position = (POS, blob(0x20, {0: fb(10.5), 4: y, 8: 0x40490FDB}))
            vectors.append(run(read, 0x667500, 110, [(OBJ, blob(0x100)), position, constants(read)], pulse_stubs(extra), ecx=OBJ,
                               stack=[POS, 0x10 + side, side, alt, parent], **extra))
    for task in (0, TASK):
        extra = {}
        vectors.append(run(read, 0x667494, 107, burst_regions(read, {0x3C: task}), pulse_stubs(extra), ecx=OBJ, **extra))
    for flags in (0, 1, 2, 3):
        extra = {}
        vectors.append(run(read, 0x6676F0, 33, burst_regions(read, {0x3C: TASK if flags & 2 else 0}), pulse_stubs(extra), ecx=OBJ, stack=[flags], **extra))
    return vectors


def effects_vectors(read):
    """The 0x00666BE8 fixture."""
    steps = step_vectors(read)
    write("00666BE8_input_pulse_step.json", steps)
    vectors = []
    for part in (draw_pulse_vectors, update_pulse_vectors, pulse_object_vectors, draw_burst_vectors, update_burst_vectors, burst_object_vectors):
        vectors.extend(part(read))
    write("00666F90_input_pulse_objects.json", vectors)
    return len(steps), len(vectors)


def resource_vectors(read):
    """0x00667570."""
    vectors = []
    names = [0x40C10001 + k for k in range(9)]
    for alloc in (ARCH, 0):
        extra = {}
        stubs = [returns(extra, 0x8581C5, [alloc], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), returns(extra, 0x8009DC, names, args=1)]
        vectors.append(run(read, 0x667570, 346, [globals_region({0xA8FC00: 1, 0xA8FC12: ("h", 0x77), 0xA8FC18: ("b", 0x55), 0xA8FC44: 5, 0xA8FC48: 6})], stubs, **extra))
    extra = {}
    stubs = [returns(extra, 0x8581C5, [ARCH], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), returns(extra, 0x8009DC, [0, 1, 2, 3, 4, 5, 6, 7, 0xFFFFFFFF], args=1)]
    vectors.append(run(read, 0x667570, 346, [globals_region()], stubs, **extra))
    write("00667570_input_pulse_resources.json", vectors)
    return len(vectors)


# The collider decoration entity.

def entity_stubs(extra, alloc=OBJ, visible=1, models=(MODEL,)):
    """The callees of the entity."""
    return [
        Stub(0x8171E8, regs=("ecx",)),
        Stub(0x5C2F74, args=1),
        returns(extra, 0x5CABA4, [alloc], args=1),
        Stub(0x7B4B48, regs=("ecx",), args=1, pop=4),
        Stub(0x7B4AEC, regs=("ecx",)),
        Stub(0x7B4E84, args=1),
        Stub(0x7B9C8C, regs=("ecx",)),
        Stub(0x7B9A88, regs=("ecx",), args=2, pop=8),
        Stub(0x7B4F54, regs=("ecx",)),
        returns(extra, 0x7BA468, [visible], regs=("ecx",), args=2, pop=8),
        returns(extra, 0x5B8610, list(models), regs=("ecx",), args=1, pop=4),
        Stub(0x829CC8, regs=("ecx",)),
        Stub(0x82D7B0),
        Stub(0x82DA80),
        Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x82D8BC, regs=("ecx", "edx")),
        Stub(0x831758, regs=("ecx",)),
        Stub(0x829DE0, regs=("ecx",)),
        Stub(0x82E960, args=1),
        Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
    ]


def entity_regions(read, cells=None, gl=None):
    """An entity with its vtable, globals and task lists."""
    base = {0: VTABLE_ENTITY, 4: 0x12345678, 0x30: 0x00000010, 0x38: fb(5.5), 0x3C: fb(6.5), 0x40: fb(7.5), 0x60: 0x2468}
    base.update(cells or {})
    return [(OBJ, blob(0x100, base)), image(read, VTABLE_ENTITY, 0x40), globals_region(gl), parents_region(), (OBJ2, blob(0x100))]


def entity_vectors(read):
    """0x00667714 to 0x006678DC."""
    vectors = []
    vectors.append(run(read, 0x667714, 31, [globals_region({0xA8FC60: 0x11111111, 0xA8FC64: 0x22222222, 0xA8FC68: 0x33333333})]))
    extra = {}
    vectors.append(run(read, 0x667758, 102, entity_regions(read), entity_stubs(extra), ecx=OBJ, **extra))
    for flags in (0, 1, 2, 3):
        extra = {}
        vectors.append(run(read, 0x667734, 33, entity_regions(read), entity_stubs(extra), ecx=OBJ, stack=[flags], **extra))
    for visible in (0, 1, 7):
        for textures in (0, TEXTURES):
            extra = {}
            gl = {ENT_TEX: textures, ENT_ARCH: ARCH}
            vectors.append(run(read, 0x6677C0, 89, entity_regions(read, gl=gl), entity_stubs(extra, visible=visible), ecx=OBJ, **extra))
    for textures in (0, TEXTURES):
        for archive in (0, ARCH):
            extra = {}
            gl = {ENT_TEX: textures, ENT_ARCH: archive}
            vectors.append(run(read, 0x66781C, 67, entity_regions(read, gl=gl), entity_stubs(extra), **extra))
    setdata = (SETDATA, blob(0x40, {k: 0x50000000 + k for k in range(0, 0x40, 4)}))
    tag = image(read, 0x9C93C0, 0x10)
    for alloc in (OBJ, 0, OBJ2):
        extra = {}
        regions = entity_regions(read) + [setdata, tag]
        vectors.append(run(read, 0x667860, 124, regions, entity_stubs(extra, alloc=alloc), stack=[SETDATA], **extra))
    for flag in (0, 0xFFFFFFFF, 0x12345678):
        extra = {}
        regions = entity_regions(read, {0x30: flag}) + [setdata, tag]
        vectors.append(run(read, 0x6678DC, 197, regions, entity_stubs(extra), ecx=OBJ, stack=[0x40A00350, SETDATA], **extra))
    write("00667714_collider_decoration_entity.json", vectors)
    return len(vectors)


def generate(read):
    """Write the batch 225 fixtures."""
    steps, objects = effects_vectors(read)
    counts = [controller_vectors(read), steps, objects, resource_vectors(read), entity_vectors(read)]
    print("b225_by vector counts: controller %d, step %d, objects %d, resources %d, entity %d" % tuple(counts))
