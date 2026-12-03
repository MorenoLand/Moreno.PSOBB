"""Batch 227, tag cc: 0x0066A7C0..0x0066B5E4, the warp pad, its floor label and the talk range field objects.

The warp pad (vtable 0x00B35260, constructor 0x0066A7C0, floor label request 0x0066A8B4, tuning initializer 0x0066AD00, resource load 0x0066AD38) builds its floor label
(vtable 0x00B352C0, factory 0x0066A92C, constructor 0x0066A9AC, step 0x0066AA08 with its four state handlers, draw 0x0066AAB4, position lookup 0x0066AC98). The talk range field
object (vtable 0x00B35440: destructors 0x0066ADDC/0x0066AE00, step 0x0066AEEC, phase dispatcher 0x0066B1C4, window flags 0x0066B21C, phase three 0x0066B370, talk release
0x0066B4D8, phase two 0x0066B4FC) and its plainer sister (vtable 0x00B354A0, destructors 0x0066AE68/0x0066AE8C). Every callee outside the range is a logging stub; the functions
inside the range run for real.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NaN = 0x7FC00000
PAD = 0x40200000
CHILD = 0x40210000
NEW_LABEL = 0x40500000
LABEL = 0x40500000
OUT = 0x40600000
TASKLIST = 0x40A00350
TOBJ = 0x40200000
PLAYERS = [0x40300000, 0x40310000, 0x40320000, 0x40330000]
LOCAL = 0x40340000
FAKE_VTABLE = 0x40800000
WINDOWS = {0x1CC: 0x40900000, 0xB0: 0x40910000, 0x1C8: 0x40920000}
LISTING = WINDOWS[0x1C8]
MOTION = 0x40930000
VIRTUAL_PLAYER = 0x779DF0
VIRTUAL_OBJECT = 0x669650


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


# The warp pad.

def pad_object(cells=None):
    """A warp pad body with recognizable fields."""
    base = {0x60: 0x1234, 0x68: fb(1.5), 0x6C: fb(-2.5), 0x70: fb(3.5), 0x88: 0x1F, 0x8C: 3, 0xB4: CHILD, 0x100: 0x77777777}
    base.update(cells or {})
    return (PAD, blob(0x120, base))


def pad_image(read):
    """The class tags and the anchor table."""
    return image(read, 0x9C9500, 0xA0)


def pad_vectors(read):
    """0x0066A7C0, 0x0066A8B4 (with the label factory and constructor it runs), 0x0066AD00 and 0x0066AD38."""
    vectors = []
    ctor_stubs = [Stub(0x668B74, regs=("ecx",), args=2, pop=8), Stub(0x82D990, regs=("ecx",)), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
                  Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)]), Stub(0x82DA80)]
    for mode, child, flags in ((0, 0, 0), (5, CHILD, 0), (0xFFFFFFFD, CHILD, 0x0100), (1, 0, 0), (0x80000000, CHILD, 0xFFFF), (0x7FFFFFFF, CHILD, 0x0014)):
        regions = [pad_object({0x8C: mode, 0xB4: child, 0x60: 0xABCD0123}), (CHILD, blob(0x20, {8: ("h", flags)})), pad_image(read)]
        vectors.append(run(read, 0x66A7C0, 242, regions, ctor_stubs, ecx=PAD, stack=[0x11111111, 0x22222222]))

    def label(text, alloc=NEW_LABEL, flag=1, word=0x0003, floor=0x1F, upper=None, high=0):
        extra = {}
        words = [ord(c) for c in text] + [0] * (32 - len(text))
        data = b"".join(struct.pack("<H", w) for w in words)
        extra["format_dwords"] = list(struct.unpack("<16I", data))
        converted = [(ord((upper or text)[k].upper()) | high) for k in range(len(text))]
        stubs = [Stub(0x857E29, args=3, fills=[(0, data)]), returns(extra, 0x859B37, converted or [0], args=1), returns(extra, 0x5CABA4, [alloc], args=1),
                 Stub(0x8193CC, regs=("ecx",), args=1, pop=4), Stub(0x857DEC, args=3, deref=[(1, 0x40)])]
        regions = [pad_object({0x100: flag, 0x88: floor}), pad_image(read), (NEW_LABEL, blob(0x80)), (0xACA328, dword(TASKLIST))]
        return run(read, 0x66A8B4, 120, regions, stubs, ecx=PAD, stack=[0xDEAD0000 | word], **extra)

    vectors.append(label("1F", flag=0))
    vectors.append(label("1F"))
    vectors.append(label("abc", word=0xFFFF, floor=0xAB))
    vectors.append(label("", word=0))
    vectors.append(label("x", alloc=0, word=7))
    vectors.append(label("ab12cd34ef5678z", word=0x40))
    vectors.append(label("MiXeD", high=0xABCD0000, word=2))
    vectors.append(label("zz", flag=0x80000000, floor=0xFFFFFFF0))

    vectors.append(run(read, 0x66AD00, 31, [(0xA8FCA0, blob(0x30, {0xA8FCA8: 0x11111111, 0xA8FCAC: 0x22222222, 0xA8FCB0: 0x33333333, 0xA8FCB4: 0x44444444}, base=0xA8FCA0))]))
    for alloc, textures in ((0x40B00000, 0x40C00000), (0, 0x40C00010), (0x40B00000, 0)):
        extra = {}
        stubs = [returns(extra, 0x8581C5, [alloc], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x5B90D0, regs=("ecx",)), returns(extra, 0x8009DC, [textures], args=1)]
        vectors.append(run(read, 0x66AD38, 164, [(0xA8FCB0, blob(0x20, {0xA8FCB8: 0x55555555, 0xA8FCBC: 0x66666666}, base=0xA8FCB0))], stubs, **extra))
    write("0066A7C0_warp_pad.json", vectors)
    return len(vectors)


# The floor label.

def label_object(cells=None):
    """A floor label body."""
    base = {0: 0xB352C0, 8: ("h", 0x0040), 0x1C: ("h", 0x31), 0x1E: ("h", 0x46), 0x20: ("h", 0), 0x60: 5, 0x64: fb(100.0), 0x68: ("h", 1), 0x6C: 1}
    base.update(cells or {})
    return (LABEL, blob(0x80, base))


def label_regions(read, cells=None, area=3):
    """The label, its constants and position tables and the area global."""
    return [label_object(cells), image(read, 0x939990, 0x50), image(read, 0x9C9490, 0x70), (0xA48A3C, dword(area))]


def label_vectors(read):
    """0x0066AA08 with its handlers, 0x0066AC98 and 0x0066AAB4."""
    vectors = []
    for state, counter, alpha in ((0, 5, 100.0), (0, 0, 100.0), (0, 0xFFFFFFFF, 1.0), (0, 0x80000000, 1.0), (1, 5, 100.0), (1, 5, 250.0), (1, 5, 245.0), (1, 5, 245.5), (1, 5, 255.0),
                                  (1, 5, None), (1, 5, -20.0), (2, 3, 255.0), (2, 0, 255.0), (2, 0xFFFFFFFF, 255.0), (3, 3, 50.0), (3, 3, 10.0), (3, 3, 9.5), (3, 3, 5.0),
                                  (3, 3, None), (3, 3, 0.0), (4, 3, 50.0), (0xFFFFFFFF, 3, 50.0), (0x100, 3, 50.0)):
        cells = {0x6C: state, 0x60: counter, 0x64: NaN if alpha is None else fb(alpha)}
        vectors.append(run(read, 0x66AA08, 46, label_regions(read, cells), ecx=LABEL))
    for entry, size, states in ((0x66AD20, 21, ((5, 100.0), (0, 100.0), (0x80000000, 100.0))), (0x66AA80, 49, ((0, 100.0), (0, 245.0), (0, 246.0), (0, None), (0, -50.0))),
                                (0x66AA68, 21, ((5, 100.0), (0, 100.0), (0x7FFFFFFF, 100.0))), (0x66AA38, 46, ((0, 100.0), (0, 10.0), (0, 9.0), (0, None), (0, -5.0)))):
        for counter, alpha in states:
            cells = {0x6C: 9, 0x60: counter, 0x64: NaN if alpha is None else fb(alpha), 8: ("h", 0x0100)}
            vectors.append(run(read, entry, size, label_regions(read, cells), ecx=LABEL))

    def lookup(modes, area=3, index=1, entry=0x66AC98, **kwargs):
        extra = {}
        stubs = [returns(extra, 0x6DC358, modes, args=1)]
        regions = [(OUT, blob(0x10)), image(read, 0x9C9490, 0x70), (0xA48A3C, dword(area))]
        return run(read, entry, 101, regions, stubs, stack=[OUT, 0xABCD0000 | index], **extra)

    vectors.append(lookup([0]))
    vectors.append(lookup([2], index=3))
    for area in (2, 3, 4, 5, 0):
        for offset in (0, 1, 2):
            vectors.append(lookup([1, offset], area=area, index=offset))
    vectors.append(lookup([1, 0x20000001], area=2, index=7))
    vectors.append(lookup([1, 0xFFFFFFFF], area=3, index=0xFFFF))

    def draw(width, alpha, modes=(0,), area=3, index=1, cells=None):
        extra = {}
        base = {0x64: NaN if alpha is None else fb(alpha), 0x68: ("h", index)}
        base.update(cells or {})
        stubs = [returns(extra, 0x6DC358, list(modes), args=1), returns(extra, 0x7AC344, [width], args=1), Stub(0x7AC12C, args=4), Stub(0x82DBAC), Stub(0x82DAB0)]
        return run(read, 0x66AAB4, 482, label_regions(read, base, area), stubs, ecx=LABEL, **extra)

    for width, alpha in ((0, 0.0), (1, 255.0), (100, 128.5), (101, 64.25), (0x7FFFFFFF, 200.0), (0xFFFFFFFF, 1.0), (0x80000000, 17.75), (33, -3.5), (33, 3e9), (33, None), (90, 1e30),
                         (34, 0.99), (35, 255.5), (1000, 12345.678), (7, 0.4999)):
        vectors.append(draw(width, alpha))
    vectors.append(draw(60, 255.0, modes=(1, 0), area=2, index=0))
    vectors.append(draw(61, 200.0, modes=(1, 1), area=3, index=2))
    vectors.append(draw(62, 100.0, modes=(1, 2), area=4, index=1))
    vectors.append(draw(63, 50.0, modes=(1, 3), area=9, index=3))
    vectors.append(draw(64, 51.0, modes=(1, 0x20000000), area=2, index=5, cells={0x68: ("h", 5)}))
    write("0066AA08_warp_floor_label.json", vectors)
    return len(vectors)


# The talk range field objects.

def destructor_vectors(read):
    """0x0066ADDC, 0x0066AE00, 0x0066AE68 and 0x0066AE8C."""
    vectors = []
    stubs = [Stub(0x5C2F74, args=1), Stub(0x7B4E84, args=1), Stub(0x66C2AC, regs=("ecx",)), Stub(0x66873C, regs=("ecx",))]
    regions = [(TOBJ, blob(0x40))]
    for entry, size in ((0x66ADDC, 33), (0x66AE68, 33)):
        for flags in (0, 1, 2, 3, 0xFFFFFF00, 0xFFFFFFFF):
            vectors.append(run(read, entry, size, regions, stubs, ecx=TOBJ, stack=[flags]))
    vectors.append(run(read, 0x66AE00, 102, regions, stubs, ecx=TOBJ))
    vectors.append(run(read, 0x66AE8C, 94, regions, stubs, ecx=TOBJ))
    write("0066ADDC_talk_range_destroy.json", vectors)
    return len(vectors)


def talk_stubs(extra, r=None):
    """Every callee of the talk range step, dispatcher and phase handlers; r maps an address to its successive results."""
    r = r or {}

    def s(ident, **kwargs):
        return returns(extra, ident, r[ident], **kwargs) if ident in r else Stub(ident, **kwargs)

    return [
        s(0x4F7C84), s(0x68D5A8, args=1), s(0x78EA50, args=2, deref=[(0, 12), (1, 12)], st0=True), s(0x6936B4, regs=("ecx",)), s(0x857FED, args=2),
        s(0x7127B0, regs=("ecx",)), s(0x68BFA0, regs=("ecx",)), s(0x688BC0, regs=("ecx",)), s(0x688BAC, regs=("ecx",)),
        s(0x66B9E0, regs=("ecx",)), s(0x66B5F8, regs=("ecx",)), s(0x64BC3C, regs=("ecx",)), s(0x689410, regs=("ecx",)), s(VIRTUAL_PLAYER, regs=("ecx",)),
        s(0x64CBB4, regs=("ecx",), args=1, pop=4), s(0x66B5E4, regs=("ecx",)), s(0x64BEF4, args=1, pop=4), s(VIRTUAL_OBJECT, regs=("ecx",), args=1, pop=4),
        s(0x73EC50, args=1), s(0x735708, args=2), s(0x79317C, args=1), s(0x735DB8, regs=("ecx",), args=4, pop=0x10), s(0x73608C, regs=("ecx",)), s(0x736458, regs=("ecx",)),
        s(0x66C268, regs=("ecx",), args=1, pop=4), s(0x717D68), s(0x717D48), s(0x717F08, args=1), s(0x717ED8, args=1), s(0x718048, args=1), s(0x688D54, regs=("ecx",)),
    ]


def talk_object(cells=None):
    """A talk range object body."""
    base = {0: 0xB35440, 0x38: fb(100.0), 0x3C: fb(0.0), 0x40: fb(100.0), 0xAC: fb(19.0), 0xC0: 0x1234, 0xC8: fb(1.0), 0xD8: 0, 0xE0: ("h", 0), 0xE2: ("h", 0),
            0xE4: ("h", 0), 0xE6: ("h", 0), 0x1B8: 3, 0x1BC: 0, 0x1C0: 0, 0x1C8: 0, 0x1CC: 0, 0xB0: 0, 0x1E0: 0x50, 0x1E4: 0, 0xD4: 0x99}
    base.update(cells or {})
    return (TOBJ, blob(0x200, base))


def player_regions(pointer, area, position=(10.0, 0.0, 20.0), vtable=FAKE_VTABLE):
    """The fields of one player the talk range code reads: the vtable at +0, the position at +0x38 and the area at +0x3F0."""
    return [(pointer, blob(0x10, {0: vtable})), (pointer + 0x38, b"".join(dword(fb(v)) for v in position) + fill(4)), (pointer + 0x3F0, dword(area) + fill(0xC))]


def talk_common(read, players=(), local=None, window_flags=None, motion=None, area=7, local_index=2, extra_regions=()):
    """The regions every talk range vector shares."""
    regions = [image(read, 0xB35440, 0x60), image(read, 0x939BC0, 0x80), (0xA9C4F4, dword(local_index)), (0xAAFCA0, dword(area)), (0xA8FD00, dword(0xCAFE0001)),
               (0xA8FD08, dword(0xCAFE0002)), (FAKE_VTABLE, blob(0x100, {0x8C: VIRTUAL_PLAYER}))]
    for pointer, player_area, position in players:
        regions += player_regions(pointer, player_area, position)
    for offset, flags in (window_flags or {}).items():
        regions.append((WINDOWS[offset], blob(0x90, {8: ("h", flags)})))
    if motion is not None:
        regions.append((MOTION, blob(0x10, {4: motion})))
    return regions + list(extra_regions)


def update_vectors(read):
    """0x0066B21C."""
    vectors = []
    for local, virtual, suppressed in ((0, 0, 0), (LOCAL, 0, 0), (LOCAL, 1, 0), (LOCAL, 0, 1), (LOCAL, 0xFFFFFFFF, 1), (LOCAL, 0, 0xFFFFFF00)):
        for windows, flags in (((0x1CC, 0xB0, 0x1C8), 0x0000), ((0x1CC, 0xB0, 0x1C8), 0xFFFF), ((0xB0,), 0x0014), ((0x1C8,), 0x00EB), ((), 0)):
            extra = {}
            cells = {offset: WINDOWS[offset] for offset in windows}
            cells.update({offset: 0 for offset in WINDOWS if offset not in windows})
            r = {0x68D5A8: [local], VIRTUAL_PLAYER: [virtual], 0x689410: [suppressed]}
            regions = [talk_object(cells)] + talk_common(read, [(LOCAL, 7, (1.0, 2.0, 3.0))] if local else (), window_flags={o: flags for o in windows})
            vectors.append(run(read, 0x66B21C, 339, regions, talk_stubs(extra, r), ecx=TOBJ, **extra))
    return vectors


def step_vector(read, cells=None, suspended=0, slots=(0, 0, 0, 0), areas=(7, 7, 7, 7), dists=(), local=0, local_area=7, update=0, names=(0x50500001, 0x50500002, 0x50500003, 0x50500004),
                flagged=(), virtual=0, suppressed=0, switch=False, area=7, motion=None, windows=(), extra_r=None):
    """One talk range step: slots are the player pointers (zero for none), dists the distance results in call order."""
    extra = {}
    sequence = ([update] if switch else []) + list(slots) + [local] + [update]
    r = {0x4F7C84: [suspended], 0x68D5A8: sequence, 0x78EA50: [fb(d) if isinstance(d, float) else d for d in dists] or [0], 0x6936B4: list(names),
         0x68BFA0: list(flagged) or [0], VIRTUAL_PLAYER: [virtual], 0x689410: [suppressed]}
    r.update(extra_r or {})
    players = [(p, areas[k], (10.0 + k, 0.0, 20.0 + k)) for k, p in enumerate(slots) if p]
    if local:
        players.append((local, local_area, (5.0, 6.0, 7.0)))
    if update and update != local:
        players.append((update, 7, (8.0, 9.0, 10.0)))
    base = dict(cells or {})
    for offset in windows:
        base[offset] = WINDOWS[offset]
    regions = [talk_object(base)] + talk_common(read, players, window_flags={o: 0xFFFF & ~0x14 for o in windows}, motion=motion, area=area)
    return run(read, 0x66AEEC, 726, regions, talk_stubs(extra, r), ecx=TOBJ, **extra)


def step_vectors(read):
    """0x0066AEEC with the dispatcher 0x0066B1C4 and the window flags 0x0066B21C."""
    vectors = [step_vector(read, suspended=1), step_vector(read, suspended=2), step_vector(read, suspended=0xFFFFFFFF)]
    g = step_vector
    vectors.append(g(read, cells={0xE6: ("h", 1), 0xE0: ("h", 3), 0xE2: ("h", 4)}))
    vectors.append(g(read, cells={0xE6: ("h", 0x0100), 0xE0: ("h", 3), 0xE2: ("h", 3), 0xE4: ("h", 5)}, update=LOCAL))
    vectors.append(g(read, cells={0xE0: ("h", 1), 0xE2: ("h", 4), 0xE4: ("h", 0)}, switch=True, update=LOCAL, virtual=0, suppressed=0, windows=(0x1CC, 0xB0)))
    vectors.append(g(read, cells={0xE0: ("h", 1), 0xE2: ("h", 0), 0xE4: ("h", 0xFFFF)}))
    vectors.append(g(read, cells={0xE0: ("h", 0xFFFE), 0xE2: ("h", 9), 0xE4: ("h", 7)}, switch=True))
    for phase in (0, 1, 4, 9, 0xFFFF):
        vectors.append(g(read, cells={0xE2: ("h", phase)}, update=LOCAL, virtual=1, windows=(0xB0, 0x1C8)))
    # players inside, outside, the area flag and the counts
    slots = (PLAYERS[0], 0, PLAYERS[2], PLAYERS[3])
    vectors.append(g(read, slots=slots, areas=(0x1234, 7, 7, 7), dists=(100.0, 361.0, 361.5), cells={0x1B8: 3}))
    vectors.append(g(read, slots=slots, areas=(0x1234, 7, 0x1234, 8), dists=(100.0, 360.99), cells={0x1B8: 2}))
    vectors.append(g(read, slots=slots, areas=(7, 7, 7, 7), dists=(NaN, 0.0, 361.0), cells={0x1B8: 3}, windows=(0x1C8,)))
    vectors.append(g(read, slots=slots, areas=(1, 2, 3, 4), dists=(0.0,), cells={0x1B8: 0}))
    vectors.append(g(read, slots=tuple(PLAYERS), areas=(7, 7, 7, 7), dists=(1.0, 2.0, 3.0, 4.0), cells={0x1B8: 4, 0x1C8: LISTING, 0xAC: fb(2.0)}, windows=(0x1C8,)))
    vectors.append(g(read, slots=tuple(PLAYERS), areas=(7, 7, 7, 7), dists=(1.0, 2.0, 3.0, 4.0), cells={0x1B8: 4, 0xAC: fb(2.0)}))
    vectors.append(g(read, slots=(0, 0, 0, PLAYERS[3]), areas=(7, 7, 7, 7), dists=(0.0,), cells={0x1B8: 2, 0x1C8: LISTING}, windows=(0x1C8,)))
    vectors.append(g(read, slots=(0, PLAYERS[1], 0, 0), areas=(7, 0x1234, 7, 7), dists=(4.0,), cells={0x1B8: 1, 0x1C8: LISTING, 0xAC: fb(2.0)}, windows=(0x1C8,)))
    vectors.append(g(read, slots=(0, PLAYERS[1], 0, 0), areas=(7, 0x1234, 7, 7), dists=(4.0,), cells={0x1B8: 0xFFFFFFFF}))
    # the local player
    for flagged, dist, state in (((1,), 100.0, 0), ((0,), 100.0, 0), ((0,), 4000.0, 1), ((0,), 4000.0, 0), ((5,), 4000.0, 1), ((1,), NaN, 1), ((0,), 1936.0, 1), ((1,), 1936.0, 0),
                                 ((1,), 1936.25, 0), ((1,), 1935.75, 0)):
        vectors.append(g(read, dists=(dist,), flagged=flagged, local=LOCAL, local_area=7, cells={0x1E4: state}))
    vectors.append(g(read, dists=(1.0,), flagged=(0,), local=LOCAL, local_area=8, cells={0x1E4: 1}))
    vectors.append(g(read, dists=(1.0,), flagged=(0,), local=LOCAL, local_area=0xFFFFFFFF, cells={0x1E4: 1}, area=0xFFFFFFFF))
    vectors.append(g(read, dists=(0.0,), flagged=(0,), local=LOCAL, cells={0x1E4: 1}, area=0, local_area=0))
    # the hold counter
    for motion, hold in ((4, 1.0), (0, 1.0), (5, 1.0), (6, 1.0), (7, 1.0), (100, 1.0), (0x7FFFFFFF, 1.0), (0xFFFFFFF0, 1.0), (0x80000000, 1.0), (0xFFFFFFFF, 1.0),
                         (10, 0.0), (10, -3.0), (10, 5.5), (10, NaN), (3, 1e30), (6, 0.25)):
        h = hold if isinstance(hold, int) else hold
        vectors.append(g(read, cells={0xD8: MOTION, 0xC8: h if isinstance(h, int) and h > 0xFFFF else fb(h)}, motion=motion))
    vectors.append(g(read, cells={0xD8: 0, 0xC8: fb(3.0)}))
    write("0066AEEC_talk_range_step.json", vectors + update_vectors(read))
    return len(vectors) + len(update_vectors(read))


def phase_vectors(read):
    """0x0066B370, 0x0066B4D8 and 0x0066B4FC."""
    vectors = []

    def three(state, found=0, control=0, flag=0, created=0x40940000, text=0x5000AA00, message=0x5000BB00, local_index=2, window=True):
        extra = {}
        r = {0x64CBB4: [found], 0x73EC50: [text], 0x735708: [created], 0x79317C: [message], 0x68D5A8: [LOCAL, LOCAL]}
        cells = {0xE4: ("h", state), 0xB0: control, 0x1C0: flag}
        regions = [talk_object(cells)] + talk_common(read, [(LOCAL, 7, (1.0, 2.0, 3.0))], window_flags={0xB0: 0x1111} if control else None, local_index=local_index)
        regions.append((0x40940000, blob(0x90, {0x84: ("h", 0x0102)})))
        return run(read, 0x66B370, 359, regions, talk_stubs(extra, r), ecx=TOBJ, **extra)

    for state in (0, 1, 0xFFFF, 2, 7, 0x8000):
        vectors.append(three(state))
    vectors.append(three(1, found=LOCAL, control=0, flag=0))
    vectors.append(three(1, found=LOCAL, control=0, flag=1))
    vectors.append(three(1, found=LOCAL, control=0, created=0))
    vectors.append(three(1, found=LOCAL, control=0, created=0, flag=1))
    vectors.append(three(1, found=LOCAL, control=WINDOWS[0xB0], flag=0))
    vectors.append(three(1, found=LOCAL, control=WINDOWS[0xB0], flag=7))
    vectors.append(three(1, found=0, control=WINDOWS[0xB0], flag=0))
    vectors.append(three(1, found=0, control=0, flag=1))
    vectors.append(three(1, found=0, control=0, flag=0, local_index=0x10001))
    vectors.append(three(0xFFFF, control=WINDOWS[0xB0]))
    vectors.append(three(0xFFFF, control=0, local_index=0xFFFFFFFF))

    for slot, player in ((0, 0), (3, LOCAL), (0x10002, LOCAL), (0xFFFF, 0)):
        extra = {}
        r = {0x68D5A8: [player]}
        regions = [talk_object()] + talk_common(read, [(LOCAL, 7, (1.0, 2.0, 3.0))])
        vectors.append(run(read, 0x66B4D8, 36, regions, talk_stubs(extra, r), ecx=TOBJ, stack=[slot], **extra))

    def two(state, flags=0, session=0, found=0, countdown=0x50, local_index=2):
        extra = {}
        r = {0x66B5E4: [session], 0x64CBB4: [found]}
        cells = {0xE4: ("h", state), 0xE6: ("h", flags), 0x1E0: countdown, 0xAC: fb(21.5)}
        regions = [talk_object(cells)] + talk_common(read, [(LOCAL, 7, (1.0, 2.0, 3.0))], local_index=local_index)
        return run(read, 0x66B4FC, 232, regions, talk_stubs(extra, r), ecx=TOBJ, **extra)

    for state in (0, 2, 3, 7, 0xFFFF):
        for flags in (0, 1, 0xFFFF, 0x0100):
            vectors.append(two(state, flags))
    for session, found, countdown in ((0, LOCAL, 0x50), (0, 0, 0x50), (1, LOCAL, 0x50), (0, LOCAL, 1), (0, 0, 1), (1, 0, 1), (0, 0, 0), (1, 0, 0), (0, LOCAL, 2), (0, LOCAL, 0x80000000),
                                      (1, 0, 0x7FFFFFFF)):
        vectors.append(two(1, session=session, found=found, countdown=countdown))
    vectors.append(two(1, found=LOCAL, local_index=0x12345))
    write("0066B370_talk_range_phases.json", vectors)
    return len(vectors)


def generate(read):
    """Write the batch 227 fixtures."""
    counts = [pad_vectors(read), label_vectors(read), destructor_vectors(read), step_vectors(read), phase_vectors(read)]
    print("b227_cc vector counts: pad %d, label %d, destructors %d, step %d, phases %d" % tuple(counts))
