"""Batch 208, tag at: 0x0064835C..0x006493F0, the field model props and the sound cue emitter.

Seven object families (vtables 0xB2FEE8, 0xB2FF14, 0xB2FF40, 0xB2FF70, 0xB2FFA4, 0xB2FFD0, 0xB30000): constructors, updates and draws, the four
factories the function table does not list (0x0064858C, 0x006488AC, 0x00648BF0, 0x00648D84), the clip helpers and the sound cue.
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
NEW = 0x40220000
ARCH = 0x40300000
MODELS = 0x40310000
MOTIONS = 0x40320000
ENTRIES = 0x40330000
CAMERA = 0x40500000
VIEW = 0x40510000
HANDLE = 0x40700000
POSITION = 0x40710000
ARCHIVE_TABLE = 0xA8F4B4
PARENT_GLOBAL = 0xACA350
VT_STATIC, VT_SPINNING, VT_LOOPING, VT_CLIP, VT_SCROLLING, VT_EMITTER, VT_CUE = (0xB2FEE8, 0xB2FF14, 0xB2FF40, 0xB2FF70, 0xB2FFA4,
                                                                                 0xB2FFD0, 0xB30000)


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def vtable(read, address):
    """The vtable region (the C# side reads the draw check slot from it)."""
    return (address, bytes(read(address, 0x40)))


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def generate(read):
    """Write the fixtures."""
    write("0064835C_fieldprop_static.json", static_vectors(read))
    write("00648608_fieldprop_construct.json", construct_vectors(read))
    write("00648788_fieldprop_looping.json", animated_vectors(read))
    write("00648A38_fieldprop_clip.json", clip_vectors(read))
    write("00648BDC_fieldprop_scrolling.json", scrolling_vectors(read))
    write("00648E78_fieldprop_emitter.json", emitter_vectors(read))
    write("00649174_fieldprop_cue.json", cue_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------
# Shared stubs.

def draw_stubs(check, models=1, texture_args=False):
    """The callees of the draws; the check is the virtual draw check's result."""
    stubs = [Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[check]), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0),
             Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
             Stub(0x0082E1E8, args=1), Stub(0x00831758, regs=("ecx",)), Stub(0x0083046C, args=3), Stub(0x0052DDAC, regs=("ecx",), args=2, pop=8),
             Stub(0x00520D18, args=4, deref=[(0, 12), (1, 12), (3, 12)])]
    return stubs


def archive_image(entry_count=4, counts=(3, 5, 7, 9)):
    """The archive record (+0x42C the model table, +0x430 the motion table) and the tables it points to."""
    arch = blob(0x438, {0x42C: MODELS, 0x430: MOTIONS})
    models = blob(0x60, {k * 4: 0x60000000 + k * 0x111 for k in range(0x18)})
    motions = bytearray(blob(0x20))
    entries = bytearray(blob(0x40))
    for clip in range(4):
        struct.pack_into("<I", motions, clip * 8 + 4, ENTRIES + clip * 0x10)
        struct.pack_into("<I", entries, clip * 0x10 + 4, counts[clip] & 0xFFFFFFFF)
    return [(ARCH, arch), (MODELS, models), (MOTIONS, bytes(motions)), (ENTRIES, bytes(entries))]


# ----------------------------------------------------------------------------------------------------------------------
# The static and spinning model props.

def static_vectors(read):
    """Constructors, the spinning update and both draws."""
    vectors = []
    ctor_stubs = [Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]
    for entry, size, type_global in ((0x64835C, 109, 0x9C7140), (0x6484A8, 109, 0x9C7144)):
        for parent, spawn, name in ((0x5A5A1234, SPAWN, 0x12345678), (0, 0x40211000, 0xFFFFFFFF)):
            vectors.append(scenario(read, entry, size, [(OBJ, blob(0xC0)), (type_global, dword(name))], ctor_stubs, ecx=OBJ,
                                    stack=[parent, spawn]))
    # The spinning update.
    for archive in (0, ARCH):
        for yaw in (0, 0x1234, 0xFFFFFFC0, 0xFFFFFFFF, 0x7FFFFFC0):
            vectors.append(scenario(read, 0x648518, 19, [(OBJ, blob(0xC0, {0x60: yaw})), (0xA8F4C0, dword(archive))], [], ecx=OBJ))
    # The draws: the static one (archive 0xA8F4BC, textures 0xA8F4A4, model +0x58) and the spinning one (0xA8F4C0, 0xA8F4A8, model +8).
    for entry, size, vt, archive_global, textures_global in ((0x6483CC, 95, VT_STATIC, 0xA8F4BC, 0xA8F4A4),
                                                             (0x64852C, 95, VT_SPINNING, 0xA8F4C0, 0xA8F4A8)):
        for archive in (0, ARCH):
            for check in (0, 1, 0x12345678):
                obj = blob(0xC0, {0: vt, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0xCAFE if check != 1 else 0x8000})
                regions = [(OBJ, obj), vtable(read, vt), (archive_global, dword(archive)), (textures_global, dword(0x40800000 + check))]
                regions += archive_image()
                vectors.append(scenario(read, entry, size, regions, draw_stubs(check), ecx=OBJ, check=[check]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The constructors and factories.

def table_image(**slots):
    """The archive table 0xA8F4B4.. with the given slot index: pointer values."""
    image = bytearray(blob(0x24, seed=0x00))
    for index, value in slots.items():
        struct.pack_into("<I", image, int(index[1:]) * 4, value)
    return ARCHIVE_TABLE, bytes(image)


def construct_stubs(allocation=0, handle=0x40800040):
    """The callees of every constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=[allocation]), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x007B4B48, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B4F54, regs=("ecx",)),
            Stub(0x00509590, args=2, deref=[(0, 12)], ret=[handle])]


def construct_vectors(read):
    """The six constructors with and without their archive, and the four factories with and without an allocation."""
    vectors = []
    positions = [(1.5, -2.0, 3.25), (-100.0, 0.0, 7.5), (0.0, 1e30, -0.0)]
    spawn = blob(0x40)
    # The looping (index 4) and clip (index 5) props: both archive states, both outcomes of the collision handle.
    for entry, size, slot, name_global in ((0x648608, 381, "s4", 0x9C7148), (0x648928, 271, "s5", 0x9C714C)):
        for archive in (0, ARCH):
            for x, y, z in positions:
                obj = blob(0xC0, {0x38: x, 0x3C: y, 0x40: z, 0xA4: 0x77777777, 0xB0: 0.5, 0xB4: 9, 0xB8: 0x55555555})
                regions = [(OBJ, obj), (name_global, dword(0x9C7000)), table_image(**{slot: archive}), (SPAWN, spawn)]
                vectors.append(scenario(read, entry, size, regions, construct_stubs()[1:], ecx=OBJ, stack=[0x5A5A1234, SPAWN],
                                        handle=[0x40800040]))
    nan_obj = blob(0xC0, {0x38: 2.0, 0x3C: NAN, 0x40: 3.0})
    vectors.append(scenario(read, 0x648608, 381, [(OBJ, nan_obj), (0x9C7148, dword(0x9C7000)), table_image(s4=ARCH), (SPAWN, spawn)],
                            construct_stubs()[1:], ecx=OBJ, stack=[0, SPAWN], handle=[0x40800040]))
    # The scrolling and emitter constructors.
    simple = [Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]
    for entry, name_global in ((0x648C6C, 0x9C7150), (0x648E00, 0x9C7154)):
        for parent in (0, 0x5A5A1234):
            vectors.append(scenario(read, entry, 119, [(OBJ, blob(0xA0)), (name_global, dword(0x9C7000 + parent))], simple, ecx=OBJ,
                                    stack=[parent, SPAWN]))
    # The factories.
    for entry, size, slot, name_global, block in ((0x64858C, 123, "s4", 0x9C7148, 0xC0), (0x6488AC, 124, "s5", 0x9C714C, 0xB8),
                                                  (0x648BF0, 123, None, 0x9C7150, 0xA0), (0x648D84, 124, None, 0x9C7154, 0xA0)):
        for allocation in (NEW, 0):
            for archive in (0, ARCH):
                if slot is None and archive:
                    continue
                regions = [(NEW, blob(block, {0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})), (PARENT_GLOBAL, dword(0x5A5A4321)), (name_global, dword(0x9C7000)),
                           table_image(**({slot: archive} if slot else {})), (SPAWN, spawn)]
                vectors.append(scenario(read, entry, size, regions, construct_stubs(allocation), stack=[SPAWN], allocation=[allocation],
                                        handle=[0x40800040]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The looping and clip-driven props.

FRAME_COUNTS = [1, 4, 10, 0, 0x80000001]


def frame_cases(count):
    """Frames around the wrap point of an animation of count frames."""
    last = (count - 1 + (1 << 31)) % (1 << 32) - (1 << 31)
    maximum = last + (4294967296 if last < 0 else 0)
    base = [0.2, -5.0, NAN]
    around = [maximum - 0.35, maximum - 0.3, maximum - 0.29, float(maximum)]
    return base + [v for v in around if abs(v) < 1e12]


def animated_vectors(read):
    """The looping update and draw, and the clip helpers, update and draw."""
    vectors = []
    # The looping update: frame wrap by animation length, the 2-step counter.
    for count in FRAME_COUNTS:
        for k, frame in enumerate(frame_cases(count)):
            counter = [0, 0xFC, 0xFD, 0xFE, 0xFF, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000][k % 8]
            regions = [(OBJ, blob(0xC0, {0xAC: 4, 0xB0: frame, 0xB4: counter})), table_image(s4=ARCH)] + archive_image(counts=(count, 1, 1, 1))
            vectors.append(scenario(read, 0x648788, 130, regions, [], ecx=OBJ, registers=dict(FPU)))
    for counter in (0, 0xFC, 0xFD, 0xFE):
        regions = [(OBJ, blob(0xC0, {0xAC: 4, 0xB0: 1.0, 0xB4: counter})), table_image(s4=0)] + archive_image()
        vectors.append(scenario(read, 0x648788, 130, regions, [], ecx=OBJ, registers=dict(FPU)))
    # The looping draw.
    for archive in (0, ARCH):
        for check in (0, 1, 7):
            for counter in (0, 5, 0x8001, 0xFFFF, 0x12345678):
                obj = blob(0xC0, {0: VT_LOOPING, 0xAC: 4, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0xCAFE, 0xB0: 2.5, 0xB4: counter})
                regions = [(OBJ, obj), vtable(read, VT_LOOPING), table_image(s4=archive), (0xA8F4AC, dword(0x40800010)), (0xA8F498, dword(0x40800020))]
                regions += archive_image()
                if archive == 0 and counter != 0:
                    continue
                if check == 7 and counter not in (0, 0x8001):
                    continue
                vectors.append(scenario(read, 0x64880C, 158, regions, draw_stubs(check), ecx=OBJ, check=[check]))
    return vectors


def clip_vectors(read):
    """The clip chooser, frame step, update and draw."""
    vectors = []
    for value in (0, 1, 3, 4, 5, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 100):
        vectors.append(scenario(read, 0x648A54, 24, [(OBJ, blob(0xC0, {0x84: value}))], [], ecx=OBJ))
    for clip in range(4):
        for step in (0.3, 0.0, -0.5, 100.0, NAN):
            for frame in (0.0, 1.5, 6.9, 8.8):
                regions = [(OBJ, blob(0xC0, {0xAC: 5, 0xB0: frame})), table_image(s5=ARCH)] + archive_image(counts=(2, 5, 8, 10))
                vectors.append(scenario(read, 0x648A6C, 110, regions, [], ecx=OBJ, stack=[clip, fb(step) if isinstance(step, float) else step],
                                        registers=dict(FPU)))
    for archive in (0, ARCH):
        vectors.append(scenario(read, 0x648A6C, 110, [(OBJ, blob(0xC0, {0xAC: 5, 0xB0: 1.0})), table_image(s5=archive)] + archive_image(), [],
                                ecx=OBJ, stack=[2, fb(0.3)], registers=dict(FPU)))
    # The clip update through the chooser.
    for value in (0xFFFFFFFB, 0, 1, 2, 3, 4, 9):
        for frame in (0.0, 4.9, 6.8):
            regions = [(OBJ, blob(0xC0, {0xAC: 5, 0xB0: frame, 0x84: value})), table_image(s5=ARCH)] + archive_image(counts=(2, 5, 8, 10))
            vectors.append(scenario(read, 0x648A38, 25, regions, [], ecx=OBJ, registers=dict(FPU)))
    vectors.append(scenario(read, 0x648A38, 25, [(OBJ, blob(0xC0, {0xAC: 5, 0x84: 2})), table_image(s5=0)] + archive_image(), [], ecx=OBJ,
                            registers=dict(FPU)))
    # The clip draw.
    for archive in (0, ARCH):
        for check in (0, 1, 9):
            for value in (0xFFFFFFFB, 0, 1, 2, 3, 4, 9):
                if (archive == 0 or check != 1) and value not in (0, 3):
                    continue
                obj = blob(0xC0, {0: VT_CLIP, 0xAC: 5, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0xCAFE, 0xB0: 2.5, 0x84: value})
                regions = [(OBJ, obj), vtable(read, VT_CLIP), table_image(s5=archive), (0xA8F4B0, dword(0x40800030))] + archive_image()
                vectors.append(scenario(read, 0x648ADC, 256, regions, draw_stubs(check), ecx=OBJ, check=[check]))
    # A ground mark height from a NaN and from a huge value.
    for height in (NAN, 1e38, -1e38):
        obj = blob(0xC0, {0: VT_CLIP, 0xAC: 5, 0x38: 1.5, 0x3C: height, 0x40: 3.25, 0x60: 7, 0xB0: 0.5, 0x84: 1})
        regions = [(OBJ, obj), vtable(read, VT_CLIP), table_image(s5=ARCH), (0xA8F4B0, dword(0x40800030))] + archive_image()
        vectors.append(scenario(read, 0x648ADC, 256, regions, draw_stubs(1), ecx=OBJ, check=[1]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The scrolling prop and the emitter helpers.

def scrolling_vectors(read):
    """The no-op call, the scrolling update and draw."""
    vectors = [scenario(read, 0x648BDC, 19, [], [Stub(0x0061CDB0, args=2)])]
    for counter in (0, 1, 0xFD, 0xFE, 0xFF, 0x100, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000):
        vectors.append(scenario(read, 0x648CE4, 36, [(OBJ, blob(0xA0, {0x90: counter}))], [], ecx=OBJ))
    for archive in (0, 0x40800050):
        for check in (0, 1, 3):
            for counter in (0, 0x7F, 0x8000, 0xFFFF, 0x12345678):
                if (archive == 0 or check != 1) and counter != 0:
                    continue
                obj = blob(0xA0, {0: VT_SCROLLING, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0x4321, 0x90: counter})
                regions = [(OBJ, obj), vtable(read, VT_SCROLLING), (0xA8F494, dword(archive)), (0xA8F488, dword(0x40800060)), (0xA8F484, dword(0x40800070)),
                           (0xA8F490, dword(0x40800080)), (0xA8F48C, dword(0x40800090))]
                vectors.append(scenario(read, 0x648D08, 122, regions, draw_stubs(check), ecx=OBJ, check=[check]))
    return vectors


def emitter_vectors(read):
    """The emitter update (with the sound cue constructor), its effect start and note, and the cue constructor."""
    vectors = []
    cue_stubs = [Stub(0x008193CC, regs=("ecx",), args=1, pop=4)]
    for parent in (0, 0x5A5A1234):
        for x, y, z, limit in ((1.5, -2.0, 3.25, 0.5), (0.0, 0.0, 0.0, 1e30)):
            regions = [(NEW, blob(0x40)), (POSITION, struct.pack("<3I", *bits([x, y, z]))), (0x9C7158, dword(0x9C7000))]
            vectors.append(scenario(read, 0x64905C, 86, regions, cue_stubs, ecx=NEW, stack=[parent, POSITION, fb(limit)]))
    # The emitter update.
    def update(pending, remaining, rands, length, dot, allocation, field84=10, fields=None, camera_ptr=CAMERA):
        obj = blob(0xA0, {0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x68: 4.0, 0x6C: 0.25, 0x70: 6.0, 0x84: field84, 0x90: remaining, **(fields or {})})
        stubs = [Stub(0x0064948C, regs=("ecx",), ret=[pending]), Stub(0x0082F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
                 Stub(0x00782868, args=1, st0=True, deref=[(0, 12)], ret=bits([length])), Stub(0x0082F9E0, regs=("ecx", "edx"), st0=True,
                                                                                          deref=[("ecx", 12), ("edx", 12)], ret=bits([dot])),
                 Stub(0x008587A5, ret=bits(rands) if rands else [0]), Stub(0x005CABA4, args=1, ret=[allocation])] + cue_stubs
        regions = [(OBJ, obj), (0xA48A54, dword(camera_ptr)), (CAMERA, blob(0x200, {0x178: 10.0, 0x17C: 20.0, 0x180: 30.0})),
                   (0xA4878C, struct.pack("<3I", *bits([0.0, 1.0, 0.0]))), (NEW, blob(0x40)), (0x9C7158, dword(0x9C7000))]
        return scenario(read, 0x648E78, 483, regions, stubs, ecx=OBJ, registers=dict(FPU), pending=[pending], rands=bits(rands) if rands else [0],
                        lengths=bits([length]), dots=bits([dot]), allocation=[allocation])
    rand_sets = [[0, 0, 0, 0], [0x7FFF, 0x7FFF, 0x7FFF, 0x7FFF], [0x1234, 0x5678, 0x2345, 0x6789], [0x4000, 0x4000, 0x4000, 0x4000], [1, 2, 3, 0x7FFF]]
    vectors.append(update(0, 5, rand_sets[0], 100.0, 0.5, NEW))
    vectors.append(update(0, 0, rand_sets[0], 100.0, 0.5, NEW))
    for remaining in (5, 1, 0, 0xFFFFFFFF, 0x80000000):
        vectors.append(update(7, remaining, rand_sets[2], 100.0, 0.5, NEW))
    for length in (100.0, 449.0, 449.99, 450.0, 451.0, NAN, -5.0, 1e30):
        for dot in (0.5, 0.0, -0.5, NAN, 1e-30):
            for allocation in (NEW, 0):
                if (length, dot) not in ((100.0, 0.5), (449.99, 0.5), (450.0, 0.5), (NAN, 0.5), (-5.0, 0.0), (100.0, 0.0), (100.0, NAN), (1e30, 0.5),
                                         (100.0, -0.5), (451.0, 0.5), (449.0, 1e-30)) and allocation == 0:
                    continue
                vectors.append(update(1, 0, rand_sets[len(vectors) % 5], length, dot, allocation))
    for field84 in (0, 0x3C, 0xFFFFFFC4, 0xFFFFFF00, 0x7FFFFFFF, 0x80000000, 1000):
        for rands in rand_sets[:4]:
            vectors.append(update(1, 0, rands, 100.0, 0.5, NEW, field84=field84))
    vectors.append(update(1, 0, rand_sets[2], 100.0, 0.5, NEW, fields={0x68: NAN}))
    vectors.append(update(1, 0, rand_sets[2], 100.0, 0.5, NEW, fields={0x3C: 1e30, 0x6C: 1e30, 0x70: -1e30}))
    # The effect start and the note.
    for entry, size in ((0x6490FC, 119), (0x6490B4, 69)):
        for check in (0, 1, 5):
            for second in (6.0, NAN, -1.5):
                obj = blob(0xA0, {0: VT_EMITTER, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x5C: 0x1111, 0x64: 0x2222, 0x68: 4.0, 0x70: second})
                if entry == 0x6490B4 and second != 6.0:
                    continue
                stubs = [Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[check]),
                         Stub(0x0061CDB0, args=2 if entry == 0x6490B4 else 4, deref=[] if entry == 0x6490B4 else [(2, 12), (3, 16)])]
                vectors.append(scenario(read, entry, size, [(OBJ, obj), vtable(read, VT_EMITTER)], stubs, ecx=OBJ, check=[check]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The sound cue update.

def cue_vectors(read):
    """Every state of the sound cue update."""
    vectors = []

    def cue(state, counter=0, handle=0, timer=0.0, limit=100.0, y=5.0, sound=0x87, flags=0x4000, rands=(), created=HANDLE):
        obj = blob(0x40, {0x1C: 1.5, 0x20: y, 0x24: -3.0, 0x28: state, 0x2C: handle, 0x30: limit, 0x34: counter, 0x38: sound, 0x3C: timer, 8: ("h", flags)})
        stubs = [Stub(0x0050981C, args=3, deref=[(0, 12)], ret=[created]), Stub(0x00508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
                 Stub(0x0050B7A4, args=3, deref=[(0, 12)]), Stub(0x0050BD5C, args=4, deref=[(0, 12), (1, 12)]),
                 Stub(0x008587A5, ret=bits(rands) if rands else [0])]
        regions = [(OBJ, obj), (HANDLE, blob(0x20, {8: ("h", 0x0100)})), (0x40710000, blob(0x20))]
        return scenario(read, 0x649174, 636, regions, stubs, ecx=OBJ, registers=dict(FPU), rands=bits(rands) if rands else [0], created=[created])

    # State 0: no handle yet (the start fails or works), and a handle with the timer below, at and above the limit.
    for created in (0, HANDLE):
        vectors.append(cue(0, handle=0, created=created))
    for timer, limit in ((0.0, 100.0), (95.9, 100.0), (96.0, 100.0), (96.1, 100.0), (500.0, 100.0), (0.0, NAN), (NAN, 100.0), (-50.0, -40.0), (1e30, 1e30)):
        for y in (5.0, -1e30, NAN):
            if y != 5.0 and (timer, limit) not in ((0.0, 100.0), (96.0, 100.0)):
                continue
            vectors.append(cue(0, handle=HANDLE, timer=timer, limit=limit, y=y))
    # State 1: the sound counter, then the random next state.
    for counter in (0, 1, 8, 9, 10, 11, 13, 14, 15, 16, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        vectors.append(cue(1, counter=counter, rands=[0]))
    for roll in (0, 10813, 10814, 21626, 21627, 0x7FFF, 0x4000):
        vectors.append(cue(1, counter=14, rands=[roll]))
    # States 2 and 3: the sound steps and the sink.
    for state in (2, 3):
        for counter in (0, 1, 3, 4, 5, 7, 8, 9, 12, 0xFFFFFFFF, 0x7FFFFFFF):
            vectors.append(cue(state, counter=counter, sound=0x88, rands=[0x1234, 0x7FFF]))
    for rands in ([0, 0], [0x7FFF, 0x7FFF], [0x4000, 1], [0x0001, 0x4000]):
        vectors.append(cue(3, counter=4, rands=rands))
    for y in (NAN, 1e38, -1e38):
        vectors.append(cue(2, counter=1, y=y))
    # State 4, an unknown state, and the flag word.
    for flags in (0, 1, 0x0100, 0xFFFE, 0xFFFF):
        vectors.append(cue(4, flags=flags))
    for state in (5, 6, 0xFFFFFFFF, 0x80000000):
        vectors.append(cue(state))
    return vectors
