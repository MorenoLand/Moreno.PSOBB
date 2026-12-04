"""Batch 246, tag dl: 0x00689B50..0x0068A40C, the draw pass of the player task (vtable 0x00B39460).

Callees outside the range are logging stubs; the in-range functions (including the +0x24 range gate the draw calls through the vtable) run for real.
Every stub's return list is kept in the vector under "rets", the two angles the direction conversion writes under "angles" and the attach point
the +0x10C virtual writes under "point". The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NEG_INF = 0xFF800000
OBJ = 0x40200000
VTABLE = 0xB39460
RENDER_FLAGS = 0xAF034C
OVERLAY_MODE = 0xACA300
THRESHOLDS = 0x93C760
IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


WINDOWS = [(0x000, 0x100), (0x250, 0x10), (0x320, 0x24), (0x68C, 0x84), (0x9A0, 0x10), (0xDF0, 0x10)]

DEFAULTS = {0: VTABLE, 0x1C: ("h", 3), 0x38: 10.0, 0x3C: 5.0, 0x40: -2.5, 0x60: 0x1234, 0xC0: 0x3F800000, 0xE0: 0x40300000, 0xF8: 0xABCD,
            0x250: 0.25, 0x254: 0.5, 0x258: 0.75, 0x694: 1.5, 0x698: 2.5, 0x69C: 3.5, 0x6D4: 0.5, 0x6FC: 2.0}


def object_regions(cells=None):
    """The object's windows with the default cells overridden by cells; ("h", v) is a word."""
    merged = dict(DEFAULTS)
    merged.update(cells or {})
    regions = []
    for start, size in WINDOWS:
        data = bytearray(size)
        for offset, value in merged.items():
            width = 2 if isinstance(value, tuple) else 4
            if start <= offset and offset + width <= start + size:
                if isinstance(value, tuple):
                    struct.pack_into("<H", data, offset - start, value[1] & 0xFFFF)
                else:
                    struct.pack_into("<I", data, offset - start, fb(value))
        regions.append((OBJ + start, bytes(data)))
    return regions


def global_regions(flags=0, overlay=0, threshold=1.0, height=-0.25):
    """The render flags word, the overlay mode word, the fade threshold and the height offset."""
    thresholds = bytearray(0x10)
    struct.pack_into("<I", thresholds, 4, fb(threshold))
    struct.pack_into("<I", thresholds, 0xC, fb(height))
    return [(RENDER_FLAGS, struct.pack("<I", fb(flags))), (OVERLAY_MODE, struct.pack("<I", fb(overlay))), (THRESHOLDS, bytes(thresholds))]


def vtable_regions():
    """The two vtable slots the draw reads: the range gate and the attach point."""
    return [(VTABLE + 0x24, IMAGE["read"](VTABLE + 0x24, 4)), (VTABLE + 0x10C, IMAGE["read"](VTABLE + 0x10C, 4))]


def stubs(rets, angles, point):
    """Every callee outside the range."""

    def ret(ident):
        return rets.get(ident, [0])

    ctx = ("ecx",)
    both = ("ecx", "edx")
    return [Stub(0x00807AC0, ret=ret(0x00807AC0)), Stub(0x007BA638, regs=ctx, args=3, pop=12, ret=ret(0x007BA638)),
            Stub(0x00694320, regs=ctx, args=2, pop=8, fills=[(1, struct.pack("<3I", *point))]),
            Stub(0x00505B00, ret=ret(0x00505B00)), Stub(0x00505A9C, args=2, ret=ret(0x00505A9C)), Stub(0x00505BF8, args=1),
            Stub(0x00502C78, args=2, ret=ret(0x00502C78)), Stub(0x00688E9C, regs=ctx, ret=ret(0x00688E9C)),
            Stub(0x0069D6D8, regs=ctx, ret=ret(0x0069D6D8)), Stub(0x0068A3FC, regs=ctx, ret=ret(0x0068A3FC)),
            Stub(0x00698A08, regs=ctx, args=2, pop=8), Stub(0x00794548, args=1), Stub(0x00794750), Stub(0x0069830C, regs=ctx),
            Stub(0x00698348, regs=ctx), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D990, regs=ctx), Stub(0x0082DAB0),
            Stub(0x0082DBAC), Stub(0x008316B4, deref=[("edx", 12)]), Stub(0x0082D8BC, regs=both), Stub(0x0082E9E4, regs=both),
            Stub(0x00830C04, regs=both), Stub(0x00830B74, regs=ctx, args=3, pop=12), Stub(0x0082FA0C, regs=ctx, args=3, pop=12),
            Stub(0x007A8D98, args=3, deref=[(0, 12)], writes=[(1, angles[0]), (2, angles[1])]), Stub(0x0082D6F0, args=1),
            Stub(0x0082D6FC, args=2), Stub(0x0082D710, args=1, deref=[(0, 16)]), Stub(0x007A9044), Stub(0x007A950C),
            Stub(0x00829CC8, regs=ctx), Stub(0x0082FA9C), Stub(0x0082FAAC), Stub(0x007AA8C8, regs=ctx), Stub(0x007AA984, regs=ctx),
            Stub(0x007AAB2C, regs=ctx, args=3, pop=12), Stub(0x0052D46C, args=1), Stub(0x0082E1E8, args=1), Stub(0x007A94A0, args=1),
            Stub(0x007A94B0), Stub(0x004E71A8), Stub(0x004E71C8), Stub(0x004E70C4, args=4)]


def run(entry, size, cells=None, rets=None, stack=(), flags=0, overlay=0, threshold=1.0, height=-0.25, angles=(0x1111, 0x2222), point=(0x3F800000, 0x40000000, 0x40400000)):
    """One scenario; the stub return lists, the angles and the attach point are kept for the replay."""
    rets = rets or {}
    extra = {"rets": {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in rets.items()}, "angles": [fb(a) for a in angles],
             "point": [fb(p) for p in point]}
    regions = object_regions(cells) + global_regions(flags, overlay, threshold, height) + vtable_regions()
    return scenario(IMAGE["read"], entry, size, regions, stubs(rets, [fb(a) for a in angles], [fb(p) for p in point]), ecx=OBJ, stack=stack,
                    registers=dict(FPU), **extra)


def range_gate_vectors():
    """0x00689B50: the area id and the range result."""
    vectors = []
    for area in (0x2C, 0x2B, 0, 0xFFFFFFFF):
        for result in (0, 1, 0xFFFFFFFF, 0x12345678):
            if area in (0, 0xFFFFFFFF) and result in (1, 0x12345678):
                continue
            vectors.append(run(0x00689B50, 47, rets={0x00807AC0: [area], 0x007BA638: [result]}, stack=[0x43C80000, 0x41A00000]))
    return vectors


FAR = {0x00807AC0: [0x10]}


def gate(result, more=None):
    """The stub returns of a draw whose range gate returns result."""
    return {0x00807AC0: [0x10], 0x007BA638: [result], **(more or {})}


def render_vectors():
    """0x00689B80: the skip conditions, the range gate result, the overlay path and the plain draw."""
    vectors = []
    skips = [{0x30: 0x2000000}, {0x30: 0xFFFFFFFF}, {0xDF0: 1}, {0x33C: 4, 0x330: ("h", 1)}, {0x33C: 4, 0x330: ("h", 0xFFFF)}, {0x33C: 0xFFFFFFFF, 0x330: ("h", 0x8000)}]
    for cells in skips:
        for fade in (2.0, 0.5):
            vectors.append(run(0x00689B80, 427, {**cells, 0x6FC: fade}, gate(5)))
    vectors.append(run(0x00689B80, 427, {0x30: 0x2000000, 0xC0: 0xDEAD, 0xF8: 0xBEEF, 0xE0: 0x40000000, 0x6FC: NAN}, gate(5)))
    for cells in ({0x33C: 4, 0x330: ("h", 0)}, {0x33C: 0, 0x330: ("h", 1)}):
        vectors.append(run(0x00689B80, 427, cells, gate(3), flags=0x1))
    for fade in (2.0, 0.5):
        vectors.append(run(0x00689B80, 427, {0x30: 0x11, 0x6FC: fade, 0xC0: 0x42280000}, gate(0)))
    vectors.append(run(0x00689B80, 427, {0x30: 0xF7FFFFFF}, gate(0)))
    # The overlay path.
    for overlay in (0x20, 0xFFFFFFFF, 0x1F):
        for area_gate in (0, 1):
            vectors.append(run(0x00689B80, 427, {0x1C: ("h", 0xFFFF)}, gate(7, {0x00505B00: [area_gate], 0x00505A9C: [1]}), overlay=overlay))
    vectors.append(run(0x00689B80, 427, {0x1C: ("h", 5)}, gate(7, {0x00505B00: [1], 0x00505A9C: [0]}), overlay=0x20))
    for result in (1, 2, 0x7FFFFFFF, 0xFFFFFFFB, 0x01000001):
        for status, word in ((0, 0), (1, 2), (1, 1), (0, 2)):
            vectors.append(run(0x00689B80, 427, {0x32C: ("h", word), 0x6FC: 0.5}, gate(result, {0x00505B00: [1], 0x00505A9C: [1], 0x00688E9C: [status]}), overlay=0x20))
    # The plain draw.
    for result in (1, 2, 3, 0xFFFFFFFF, 0x80000000):
        for word8 in (0, 0x400):
            for scale in (0, 1):
                vectors.append(run(0x00689B80, 427, {8: ("h", word8), 0x68C: scale, 0x30: 0x8000000}, gate(result), flags=0x1 if result == 3 else 0x800))
    return vectors


def distance_vectors():
    """0x00689D2C: the body-only path, the integer draw path and the float to integer conversion."""
    vectors = []
    arg = fb(2.0)
    for word8 in (0, 0x400):
        vectors.append(run(0x00689D2C, 190, {0x32C: ("h", 2), 8: ("h", word8), 0x30: 0xFFFFFFFF}, {0x00688E9C: [1]}, stack=[arg], flags=0x5))
    for status, word in ((1, 1), (1, 0xFFFE), (0, 2), (0, 0)):
        vectors.append(run(0x00689D2C, 190, {0x32C: ("h", word), 0x30: 0x8000001}, {0x00688E9C: [status]}, stack=[arg]))
    for value in (0.0, 2.0, 2.9, -1.5, 1.0e10, NAN, NEG_INF, 70000.5, 3.0, -0.5, 2147483648.0, 1.0):
        vectors.append(run(0x00689D2C, 190, {0x32C: ("h", 2), 0x6FC: 0.25}, {0x00688E9C: [0]}, stack=[fb(value)], flags=0x1 if value == 3.0 else 0x40))
    vectors.append(run(0x00689D2C, 190, {0x68C: 1}, {0x00688E9C: [0]}, stack=[fb(5.5)], flags=0xFFFFFFFF))
    return vectors


def model_vectors():
    """0x00689DEC: the two attach-point shapes, the draw modes, the flag words and the float arithmetic."""
    vectors = []
    for mode in (0, 2, 1, 0xFFFFFFFF, 3):
        for scale in (0, 1):
            for word8 in (0, 0x400):
                vectors.append(run(0x00689DEC, 666, {0x68C: scale, 8: ("h", word8), 0xB0: 0x12345678 if mode != 2 else 0x00000400}, stack=[mode], flags=0x2))
    for b0 in (0, 0x400, 0xFFFFFFFF):
        vectors.append(run(0x00689DEC, 666, {0xB0: b0, 0x68C: 0xFFFFFFFE}, stack=[2]))
        vectors.append(run(0x00689DEC, 666, {0xB0: b0, 0x68C: 0x3}, stack=[0]))
    floats = [(0.5, 10.0), (NAN, 1.0), (INF, NEG_INF), (16777216.0, 1.0), (0.1, 0.2), (1.0e-45, 3.0e38), (-0.0, 0.0), (3.4028235e38, 3.4028235e38)]
    for y, offset in floats:
        for scale in (0, 1):
            vectors.append(run(0x00689DEC, 666, {0x3C: y, 0x6D4: offset, 0x68C: scale}, stack=[0], height=offset))
    for angles in ((0, 0), (0xFFFF, 0x8000), (0x4000, 0xC000)):
        for point in ((1.0, 2.0, 3.0), (NAN, 5.0, INF), (-7.5, 0.0, 1.0e20)):
            for scale in (0, 1):
                vectors.append(run(0x00689DEC, 666, {0x68C: scale, 0x6FC: 0.0, 0x694: 0.0 if point[0] == 1.0 else 2.0}, stack=[0], angles=angles, point=point))
    return vectors


def attachment_vectors():
    """0x0068A088: each attachment present or absent, with the dim bit on and off."""
    vectors = []
    for first in (0, 0x40500000):
        for second in (0, 0x40510000):
            for third in (0, 0x40520000):
                for word8 in (0, 0x400):
                    vectors.append(run(0x0068A088, 286, {0x9A8: first, 0x9A4: second, 0x9A0: third, 8: ("h", word8), 0xE0: 0x40300000 if first or second else 0xFFFFF000}))
    return vectors


def pose_vectors():
    """0x0068A1A8: the body pose with a few arguments and fields."""
    vectors = []
    for argument in (0, 0x3F800000, 0xFFFFFFFF):
        vectors.append(run(0x0068A1A8, 60, {0x38: NAN, 0xF8: 0x1234 + argument}, stack=[argument]))
    return vectors


def fade_vectors():
    """0x0068A1E4: the fade value against the threshold."""
    vectors = []
    for value, threshold in ((0.5, 1.0), (1.0, 1.0), (2.0, 1.0), (NAN, 1.0), (NEG_INF, 1.0), (INF, 1.0), (1.0, NAN), (-0.0, 0.0), (0.0, -0.0), (1.0e-45, 0.0)):
        for flags in (0, 0xFFFFFFFF):
            vectors.append(run(0x0068A1E4, 71, {0x6FC: value}, threshold=threshold, flags=flags))
    return vectors


def near_view_vectors():
    """0x0068A22C: the view radius test, the skip conditions and the draw."""
    vectors = []
    vectors.append(run(0x0068A22C, 241, {0x340: 0xFFFFFFFF, 8: ("h", 0x0001)}, {0x00502C78: [0]}))
    vectors.append(run(0x0068A22C, 241, {0x340: 0x3, 8: ("h", 0x0000)}, {0x00502C78: [0]}))
    skips = [{0x30: 0x2000000}, {0xDF0: 1}, {0x33C: 4, 0x330: ("h", 1)}]
    for cells in skips:
        for word8 in (0, 0x400, 0xFFFF):
            vectors.append(run(0x0068A22C, 241, {**cells, 8: ("h", word8), 0x340: 0xFFFFFFFE}, {0x00502C78: [1]}))
    for result in (0, 1, 2, 0xFFFFFFFF):
        for word8 in (0, 0x400, 0x0401):
            for fade in (2.0, 0.5):
                vectors.append(run(0x0068A22C, 241, {0x33C: 4, 0x330: ("h", 0), 8: ("h", word8), 0x340: 0x10, 0x30: 0xFFFFFFFF, 0x6FC: fade, 0x68C: result & 1},
                                   {0x00502C78: [1], 0x00807AC0: [0x10], 0x007BA638: [result]}, flags=result))
    return vectors


def action_vectors():
    """0x0068A320 and 0x0068A3E0: the action selection and the readiness check."""
    vectors = []
    for usable in (0, 1):
        for flags in (0x20, 0x0, 0x3F, 0xFFFFFFDF):
            vectors.append(run(0x0068A3E0, 26, {0x30: flags}, {0x0068A3FC: [usable]}))
    for usable in (0, 1):
        vectors.append(run(0x0068A320, 191, {0x30: 0x20 | 0x200 | 0x10000, 0x6CA: ("h", 7)}, {0x0068A3FC: [usable]}))
    vectors.append(run(0x0068A320, 191, {0x30: 0x200 | 0x10000, 0x6CA: ("h", 7)}, {0x0068A3FC: [1]}))
    for flags in (0x200, 0x600, 0x400, 0x10000, 0x300, 0x4000100):
        for recent in (0, 1):
            vectors.append(run(0x0068A320, 191, {0x30: flags, 0x6CA: ("h", 9)}, {0x0069D6D8: [recent]}))
    for word in (0x10, 5, 0, 0xFFFF, 0x8000):
        for flags in (0x10000, 0x10000 | 0xFFFE, 0xFFFFFFFF & ~0x600):
            vectors.append(run(0x0068A320, 191, {0x30: flags, 0x6CA: ("h", word)}))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00689B50_player_task_draw_range.json", range_gate_vectors() + render_vectors() + distance_vectors())
    write("00689DEC_player_task_draw_model.json", model_vectors() + attachment_vectors() + pose_vectors() + fade_vectors())
    write("0068A22C_player_task_near_view.json", near_view_vectors() + action_vectors())
