"""Batch 238, tag cx2: 0x0067ABF8..0x0067B85C, the ending credits scene (vtable 0xB37FC8), its panel group (0xB38080) and panels (0xB38090).

Callees outside the range are logging stubs (the allocator, the task base constructors, the archive accessors, the pad, the message sender, the float and angle helpers).
The in-range functions run for real in the fixtures (the scene constructor runs the panel factory and the Challenge result creation).
Every stub's return list is kept in the vector under "rets" for the replay. The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40200000
GROUP = 0x40300000
PANELS = [0x40310000, 0x40320000, 0x40330000, 0x40340000]
PLAYERS = [0x40600000, 0x40601000, 0x40602000, 0x40603000]
ARCHIVE = 0x40500000
PARENT_VALUE = 0x40700000
RESULT = 0x40360000

G_BASE = 0xA8FFF0
G_SIZE = 0xA0
G_ARCHIVE = 0xA90018
G_RATES_INIT = 0xA90020
G_STEPS = 0xA90030
G_CURRENT = 0xA90050
G_RATE = 0xA90060
G_TARGET = 0xA90070
G_START = 0xA90080
G_PARENT = 0xACA350
G_CHALLENGE = 0xA49510
G_MASK_A, G_MASK_B = 0xA0F688, 0xA0F684
G_SLOT = 0xA9C4F4
TABLES = 0x9CA060
TABLES_SIZE = 0x580
CLAMPS = 0x93BB48
CLAMPS_SIZE = 0x28

IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def fl(bits):
    """The float of the given bits."""
    return struct.unpack("<f", struct.pack("<I", bits & 0xFFFFFFFF))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def g_cells(**cells):
    """The globals region 0xA8FFF0..0xA90090: the named globals (by hex address) set, the rest zero."""
    data = bytearray(G_SIZE)
    for address, value in cells.items():
        struct.pack_into("<I", data, int(address, 16) - G_BASE, fb(value))
    return bytes(data)


def tables(pairs=None):
    """The image tables the scene and the factory read; pairs overrides the outline point words at 0x9CA5D0 (four (first, second) pairs)."""
    data = bytearray(IMAGE["read"](TABLES, TABLES_SIZE))
    for index, (first, second) in enumerate(pairs or ()):
        struct.pack_into("<hh", data, 0x9CA5D0 - TABLES + 4 * index, first, second)
    return (TABLES, bytes(data))


def clamps():
    """The float constants the update and the stepping read, from the image."""
    return (CLAMPS, IMAGE["read"](CLAMPS, CLAMPS_SIZE))


def stubs():
    """Every callee outside the range."""
    return [Stub(0x005CABA4, args=1), Stub(0x008193CC, regs=("ecx",), args=1, pop=4), Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1),
            Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x00807AC0), Stub(0x005B8610, regs=("ecx",), args=1, pop=4),
            Stub(0x005B8624, regs=("ecx",), args=1, pop=4), Stub(0x005B8638, regs=("ecx",), args=1, pop=4), Stub(0x0068D5A8, args=1),
            Stub(0x00857DEC, args=3, deref=[(1, 0x20)]), Stub(0x004D3250), Stub(0x00814AFC, args=1), Stub(0x0067C5B0),
            Stub(0x004DA1AC), Stub(0x004DA158, args=1), Stub(0x004DA4E8), Stub(0x004DA6A0), Stub(0x00713220, regs=("ecx",), args=3, pop=12),
            Stub(0x008581C5, args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=20), Stub(0x007C1100, regs=("ecx",), args=1, pop=4),
            Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082E900, args=1, pop=4, st0=True), Stub(0x007A9018, args=2)]


def run(entry, size, regions, rets=None, ecx=OBJ, stack=()):
    """One scenario; every stub's return list is kept for the replay."""
    rets = rets or {}
    extra = {"rets": {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in rets.items()}}
    stub_list = stubs()
    for stub in stub_list:
        if stub.ident in rets:
            stub.ret = list(rets[stub.ident])
    return scenario(IMAGE["read"], entry, size, regions, stub_list, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def player_region(address, area, variant, seed=0x11):
    """A player object: the area word at +0x3EC, the variant byte at +0x961 and the wide name at +0x980."""
    data = bytearray(bytes([seed]) * 0x9C0)
    struct.pack_into("<I", data, 0x3EC, area)
    data[0x961] = variant & 0xFF
    for k in range(16):
        struct.pack_into("<H", data, 0x980 + 2 * k, 0x41 + k if k < 5 else 0)
    return (address, bytes(data))


def panel_regions():
    """The group and four panel bodies."""
    return [(GROUP, blob(0x20)), *[(address, blob(0xA0)) for address in PANELS]]


# ---- the scene fixture ----

def scene_regions(area_word=0xFFFE, archive=ARCHIVE, challenge=0, initial=(0x3F800000, 0x40000000, 0xC0400000, 0x41200000), players=(), pairs=None):
    """The scene object, the tables, the globals, the parent global, the challenge flag, the players and the group and panel bodies."""
    cells = {0x08: ("h", area_word)}
    regions = [(OBJ, blob(0x1C0, cells)), tables(pairs),
               (G_BASE, g_cells(**{"%X" % G_ARCHIVE: archive, "%X" % G_RATES_INIT: initial[0], "%X" % (G_RATES_INIT + 4): initial[1],
                                   "%X" % (G_RATES_INIT + 8): initial[2], "%X" % (G_RATES_INIT + 12): initial[3]})),
               (G_PARENT, dword(PARENT_VALUE)), (G_CHALLENGE, dword(challenge))]
    regions += [player_region(PLAYERS[slot], area, variant) for slot, (area, variant) in enumerate(players) if area is not None]
    return regions + panel_regions()


def scene_vectors():
    """0x0067ABF8: the scene constructor with the panel factory and the Challenge result creation."""
    vectors = []
    even_pairs = [(3, 2), (4, 2), (5, 4), (2, 6)]
    for area in (0x0E, 0x1F, 0x2C):
        for slots in (((area, 0), (area, 1), (area, 2), (area, 3)), ((None, 0), (area, 2), (area + 1, 1), (area, -1)), ((None, 0),) * 4,
                      ((area ^ 1, 0), (area, 5), (None, 0), (area, 11))):
            regions = scene_regions(players=slots)
            rets = {0x00807AC0: [area], 0x0068D5A8: [PLAYERS[k] if slots[k][0] is not None else 0 for k in range(4)],
                    0x005CABA4: [GROUP] + PANELS + [RESULT], 0x005B8610: [0x40800000], 0x005B8624: [0x40800010],
                    0x005B8638: [0x40800020, 0x40800030, 0x40800040, 0x40800050, 0x40800060]}
            vectors.append(run(0x0067ABF8, 702, regions, rets, stack=[0x40900000]))
    # the variants of the factory inside the constructor
    for allocations in ([0], [GROUP, 0, PANELS[1], 0, PANELS[3], RESULT], [GROUP, PANELS[0], PANELS[1], PANELS[2], PANELS[3], 0]):
        regions = scene_regions(challenge=1, players=((0x0E, 0), (None, 0), (None, 0), (None, 0)), pairs=even_pairs)
        rets = {0x00807AC0: [0x0E], 0x0068D5A8: [PLAYERS[0], 0, 0, 0], 0x005CABA4: allocations, 0x004DA1AC: [4], 0x004DA158: [5],
                0x004DA4E8: [1234], 0x004DA6A0: [0xFFFFFFFF]}
        vectors.append(run(0x0067ABF8, 702, regions, rets, stack=[0x40900000]))
    # the other areas return early
    for area, word in ((0, 0xFFFE), (0x0D, 0x0000), (0x1E, 0x8000), (0xFFFFFFFF, 0x0001), (0x2D, 0x1234)):
        vectors.append(run(0x0067ABF8, 702, scene_regions(area_word=word), {0x00807AC0: [area]}, stack=[0x40900000]))
    return vectors


def challenge_vectors():
    """0x0067AEB8: the Challenge result creation."""
    vectors = []
    for challenge in (0, 1, 0xFFFFFFFF):
        for stage, count in ((4, 5), (3, 5), (0xFFFFFFFF, 0), (0, 1), (8, 9), (7, 9), (0xFFFFFFFF, 0xFFFFFFFF), (0x7FFFFFFF, 0x80000000)):
            for allocation in (RESULT, 0):
                rets = {0x004DA1AC: [stage], 0x004DA158: [count], 0x005CABA4: [allocation], 0x004DA4E8: [0x1234], 0x004DA6A0: [0x03E7]}
                vectors.append(run(0x0067AEB8, 211, [(OBJ, blob(0x1C0)), (G_CHALLENGE, dword(challenge))], rets))
    return vectors


def archive_vectors():
    """0x0067AF8C and 0x0067AFCC: the tuning initializer and the archive creation."""
    vectors = [run(0x0067AF8C, 61, [(G_BASE, blob(G_SIZE, seed=0x5A))])]
    for existing in (0, ARCHIVE, 0xFFFFFFFF):
        for allocation in (0x40510000, 0):
            vectors.append(run(0x0067AFCC, 154, [(G_BASE, g_cells(**{"%X" % G_ARCHIVE: existing}))], {0x008581C5: [allocation]}))
    return vectors


# ---- the panel fixture ----

def object_region(address=OBJ, size=0x40):
    """A small object body."""
    return (address, blob(size))


def destructor_vectors():
    """0x0067B068, 0x0067B08C, 0x0067B0DC and 0x0067B100: the destructors and the deleting destructors."""
    vectors = []
    for entry, size in ((0x0067B068, 33), (0x0067B0DC, 33)):
        for flags in (0, 1, 2, 3, 0x80000001, 0xFFFFFFFE):
            vectors.append(run(entry, size, [object_region()], ecx=OBJ, stack=[flags]))
    for entry in (0x0067B08C, 0x0067B100):
        vectors.append(run(entry, 77, [object_region()], ecx=OBJ))
    return vectors


def factory_vectors():
    """0x0067B544: the panel factory."""
    vectors = []
    pairs_sets = [
        [(3, 0), (3, 1), (4, 0), (4, 1)],        # remainders 0 and 1 with even and odd seconds
        [(5, 1), (2, 1), (4, 0), (1, 0)],        # 2 with odd, 2 with odd, 1 with even
        [(21, 1), (20, 1), (21, 0), (19, 0)],    # the nudge up or down at the 0x16 boundary
        [(-1, 1), (-4, 0), (-2, 1), (-3, 0)],    # negative first words (remainders -1, -1, -2, 0)
        [(0x7FFF, 1), (-0x8000, 0), (0x1234, -1), (0, 0)],
        [(22, 0), (22, 1), (23, 1), (-22, 0)],
    ]
    for pairs in pairs_sets:
        rets = {0x005CABA4: [GROUP] + PANELS}
        vectors.append(run(0x0067B544, 790, [tables(pairs), (G_BASE, g_cells(**{"%X" % G_RATES_INIT: 0x11111111, "%X" % (G_RATES_INIT + 4): NAN,
                                                                                 "%X" % (G_RATES_INIT + 8): 0x80000000, "%X" % (G_RATES_INIT + 12): 3})),
                                              *panel_regions()], rets, stack=[PARENT_VALUE]))
    for allocations in ([0], [GROUP, 0, 0, 0, 0], [GROUP, PANELS[0], 0, PANELS[2], 0], [GROUP, 0, PANELS[1], PANELS[2], PANELS[3]], [GROUP, PANELS[0], PANELS[1], PANELS[2], 0]):
        vectors.append(run(0x0067B544, 790, [tables([(5, 1), (4, 0), (6, 1), (7, 0)]), (G_BASE, g_cells()), *panel_regions()],
                           {0x005CABA4: allocations}, stack=[0]))
    return vectors


def scroll_cells(current=(0.0, 0.0, 0, 0.0), rate=(0.0, 0.0, 0, 0.0), target=(0.0, 0.0, 0, 0.0), steps=(0.0, 0.0, 0, 0.0), mask_a=0x1, mask_b=0x2, slot=0):
    """The globals for the stepping and the update."""
    cells = {}
    for k in range(4):
        cells["%X" % (G_CURRENT + 4 * k)] = current[k]
        cells["%X" % (G_RATE + 4 * k)] = rate[k]
        cells["%X" % (G_TARGET + 4 * k)] = target[k]
        cells["%X" % (G_STEPS + 4 * k)] = steps[k]
    return g_cells(**cells)


def scroll_regions(globals_body, mask_a=0x1, mask_b=0x2, slot=0):
    """The globals, the masks, the slot and the clamp constants."""
    return [(G_BASE, globals_body), (G_MASK_B, dword(mask_b) + dword(mask_a)), (G_SLOT, dword(slot)), clamps()]


def model_abs(rate, current, target):
    """The stub returns for one float value: the absolute distance and the absolute rate (as the real callee would answer)."""
    try:
        distance = struct.unpack("<f", struct.pack("<f", fl(fb(target)) - fl(fb(current))))[0]
    except OverflowError:
        distance = float("inf")
    return [abs_float_bits(distance), fb(rate) & 0x7FFFFFFF]


def abs_float_bits(value):
    """The bits of abs(value) as a single."""
    return struct.unpack("<I", struct.pack("<f", abs(value)))[0]


def float_axis_cases():
    """(current, rate, target) triples for one float value: skips, steps, snaps and reversed rates."""
    return [(0.0, 0.0, 10.0), (0.0, 0x80000000, 10.0), (0.0, NAN, 10.0), (0.0, INF, 10.0),
            (0.0, 1.0, 10.0), (0.0, 10.0, 10.0), (0.0, 11.0, 10.0), (0.0, 9.9999, 10.0), (0.0, 0.5, 0.25),
            (10.0, 1.0, 0.0), (10.0, -1.0, 0.0), (0.0, -1.0, -10.0), (0.0, -11.0, -10.0), (5.0, 2.0, 5.0), (5.0, -2.0, 5.0),
            (NAN, 1.0, 10.0), (0.0, 1.0, NAN), (0.0, 1.0, INF), (3.0e38, 1.0e38, -3.0e38), (1.0e-30, 1.0e-35, 2.0e-30)]


def step_vectors():
    """0x0067B340: the scroll value stepping."""
    vectors = []
    for axis in (0, 1, 3):
        for current, rate, target in float_axis_cases():
            cur, rt, tg = [0.0] * 4, [0.0] * 4, [0.0] * 4
            cur[axis], rt[axis], tg[axis] = current, rate, target
            for k in (0, 1, 3):
                if k != axis:
                    cur[k], rt[k], tg[k] = 1.0, 0.0, 2.0
            cur[2], rt[2], tg[2] = 0, 0, 0
            body = scroll_cells(tuple(cur), tuple(rt), tuple(tg))
            rets = {0x0082E900: model_abs(rate, current, target)}
            vectors.append(run(0x0067B340, 516, scroll_regions(body), rets))
            if (current, rate, target) == (0.0, 1.0, 10.0) or (current, rate, target) == (0.0, 11.0, 10.0):
                # an answer from the stub that disagrees with the real absolute value
                vectors.append(run(0x0067B340, 516, scroll_regions(body), {0x0082E900: [0x40000000, 0x3F800000]}))
                vectors.append(run(0x0067B340, 516, scroll_regions(body), {0x0082E900: [0x3F800000, 0x40000000]}))
                vectors.append(run(0x0067B340, 516, scroll_regions(body), {0x0082E900: [NAN, 0x3F800000]}))
                vectors.append(run(0x0067B340, 516, scroll_regions(body), {0x0082E900: [0x3F800000, NAN]}))
    # all three float values moving at once, each branch of each
    body = scroll_cells((0.0, 5.0, 0, 7.0), (1.0, -1.0, 0, 20.0), (3.0, 0.0, 0, 70.0))
    vectors.append(run(0x0067B340, 516, scroll_regions(body), {0x0082E900: [0x3F800000, 0x3F800000, 0x40A00000, 0x3F800000, 0x41A00000, 0x41A00000]}))
    vectors.append(run(0x0067B340, 516, scroll_regions(body), {0x0082E900: [0x40400000, 0x3F800000, 0x40A00000, 0x3F800000, 0x41A00000, 0x41A00000]}))
    # the angle value
    angle_cases = [(0x1000, 0x10, 0x2000, [0x1000, 0x10]), (0x1000, 0x10, 0x1008, [0x8, 0x10]), (0x1000, 0x10, 0x1010, [0x10, 0x10]), (0xFFF0, 0x20, 0x0010, [0x20, 0x20]),
                   (0xFFF0, 0x20, 0x0010, [0x19, 0x20]), (0x1000, 0xFFF0, 0x0000, [0x1000, 0x10]), (0x1000, 0xFFFFFFF0, 0x0800, [0x800, 0x10]),
                   (0x12345678, 0x7FFFFFFF, 0x12345678, [0, 0x8000]), (0xFFFFFFFF, 1, 0, [1, 1]), (0x1000, 0, 0x2000, [0x1000, 0x10]),
                   (0x1000, 0x10, 0x2000, [0xFFFFFFFF, 0]), (0x1000, 0x10, 0x2000, [0, 0xFFFFFFFF]), (0x1000, 0x10, 0x2000, [0x80000000, 0x7FFFFFFF]),
                   (0x1000, 0x10, 0x2000, [5, 5]), (0x1000, 0x80000000, 0x2000, [0x8000, 0x8000])]
    for current, rate, target, answers in angle_cases:
        body = scroll_cells((0.0, 0.0, current, 0.0), (0.0, 0.0, rate, 0.0), (0.0, 0.0, target, 0.0))
        vectors.append(run(0x0067B340, 516, scroll_regions(body), {0x007A9018: answers}))
    return vectors


def update_vectors():
    """0x0067B150: the group update."""
    vectors = []

    def update(timer, pad, slot=0, body=None, mask_a=0x1, mask_b=0x2):
        regions = scroll_regions(body if body is not None else scroll_cells(), mask_a, mask_b, slot) + [(OBJ, blob(0x40, {0x1C: timer}))]
        return run(0x0067B150, 494, regions, {0x007C1100: pad})

    for timer in (0, 1, 2, 0x1E, 0x80000000, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000001):
        for pad in ([1, 1], [0, 1]):
            vectors.append(update(timer, pad))
    for slot in (0, 1, 2, 3, 4, 5, 6, 7, 0xFFFFFFFF, 0xFFFFFFFE, 0xFFFFFFFD, 0xFFFFFFFC, 0xFFFFFFFB, 0x80000000, 0x7FFFFFFF, 0x80000001):
        body = scroll_cells(current=(0.25, 1.5, 0x1234, 4.0), steps=(0.0625, 0.5, 0x10, 0.25))
        for pad in ([1, 1], [1, 0]):
            vectors.append(update(0, pad, slot, body))
    # index 2: the angle moved by the input step
    for angle, step in ((0x1234, 0x10), (0xFFF8, 0x10), (0x0008, 0x10), (0x12345678, 0xFFFFFFF0), (0x1F0000, 0x20000), (0xFFFF, 0xFFFFFFFF)):
        body = scroll_cells(current=(0.0, 0.0, angle, 0.0), steps=(0.0, 0.0, step, 0.0))
        for pad in ([1, 1], [1, 0]):
            vectors.append(update(0, pad, 2, body))
    # indices 0, 1, 3: the limits come from the image (0.0333/0.5, 1/2, 3/32); the stub-chosen path, both ways
    limit_cases = {0: (0.0333, 0.25, 0.1875, 0.5, 0.0625), 1: (1.0, 1.5, 0.5, 2.0, 0.75), 3: (3.0, 16.0, 8.0, 32.0, 1.0)}
    step_position = {0: 3, 1: 2, 3: 1}
    for index, (low, current, step, high, small) in limit_cases.items():
        values = [(current, step), (current, small), (current, high), (high, step), (low, step), (low, 0.0), (NAN, step), (current, NAN), (INF, step), (-INF, step),
                  (0.0, 0.0), (1.0e38, 1.0e38), (current, 0x80000000), (0x80000000, step), (high, 0.0), (low + step, step)]
        for cur_value, step_value in values:
            cur, stp = [0.0, 0.0, 0, 0.0], [0.0, 0.0, 0, 0.0]
            cur[index], stp[step_position[index]] = cur_value, step_value
            body = scroll_cells(current=tuple(cur), steps=tuple(stp))
            for pad in ([1, 1], [1, 0]):
                vectors.append(update(0, pad, index, body))
    # the stepping that follows: a moving float value and a moving angle
    body = scroll_cells(current=(0.0, 0.0, 0x1000, 0.0), rate=(1.0, 0.0, 0x10, 0.0), target=(5.0, 0.0, 0x2000, 0.0))
    vectors.append(run(0x0067B150, 494, scroll_regions(body, slot=0) + [(OBJ, blob(0x40, {0x1C: 5}))], {0x0082E900: [0x40A00000, 0x3F800000], 0x007A9018: [0x1000, 0x10]}))
    vectors.append(run(0x0067B150, 494, scroll_regions(body, slot=0) + [(OBJ, blob(0x40, {0x1C: 1}))],
                       {0x007C1100: [1, 1], 0x0082E900: [0x40A00000, 0x3F800000], 0x007A9018: [0x1000, 0x10]}))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0067ABF8_ending_credits_scene.json", scene_vectors() + challenge_vectors() + archive_vectors())
    write("0067B068_ending_credits_panels.json", destructor_vectors() + factory_vectors() + step_vectors() + update_vectors())
