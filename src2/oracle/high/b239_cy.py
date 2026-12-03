"""Batch 239, tag cy: 0x0067B85C..0x0067D87C, the photon blast tuning globals, the screen strip builder and the cutscene base object (vtable 0xB380C8).

Callees outside the range are logging stubs. The four point transforms of 0x0067C93C and the two point moves of 0x0067C7D8 have their call sites patched to
separate stubs (idents 0x00700A10, 0x00700A20, 0x00700A30, 0x00700A40 and 0x00700B10, 0x00700B20) so each call can write its own result; the replay logs those idents by call order.
Every stub's return list is kept in the vector under "rets" for the replay. The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NINF = 0xFF800000

OBJ = 0x40200000
PLAYER = 0x40210000
TASKS = [0x40220000, 0x40220100, 0x40220200, 0x40220300]
RECORDS = 0x40230000
REQUEST = 0x40250000
FLAG_RECORD = 0x40260000
STRIP = 0x40270000

TUNING = 0xA90030
TUNING_SIZE = 0x60
SCALES = 0xA903A0
CALLBACK = 0xA903BC
TASK_GLOBALS = 0xACA34C
CONSTANTS = 0x93BAC0
CONSTANTS_SIZE = 0x80

TRANSFORMS = [0x00700A10, 0x00700A20, 0x00700A30, 0x00700A40]
TRANSFORM_SITES = [0x0067CA05, 0x0067CA15, 0x0067CA25, 0x0067CA35]
MOVES = [0x00700B10, 0x00700B20]
MOVE_SITES = [0x0067C800, 0x0067C81B]

IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def tuning_region(**cells):
    """The tuning globals; the named globals (by address) set, the rest a recognizable fill."""
    data = bytearray(bytes([0x5A]) * TUNING_SIZE)
    for address, value in cells.items():
        struct.pack_into("<I", data, int(address, 16) - TUNING, fb(value))
    return (TUNING, bytes(data))


def constants_region():
    """The float constants the functions read, from the image."""
    return (CONSTANTS, IMAGE["read"](CONSTANTS, CONSTANTS_SIZE))


def patches():
    """The call-site patches that send each transform and move to its own stub."""
    return ([(site, b"\xe8" + struct.pack("<i", ident - (site + 5))) for site, ident in zip(TRANSFORM_SITES, TRANSFORMS)]
            + [(site, b"\xe8" + struct.pack("<i", ident - (site + 5))) for site, ident in zip(MOVE_SITES, MOVES)])


def default_xforms():
    """Four different transformed points."""
    return [struct.pack("<3f", 1.5 + k, -2.25 * (k + 1), 0.125 * (k + 3)) for k in range(4)]


def default_moves():
    """Two different moved points."""
    return [struct.pack("<3f", 10.0 + k, 20.5 - k, -3.75 * (k + 1)) for k in range(2)]


def stubs(rets=None, xforms=None, moves=None, strip=None):
    """Every callee outside the range; rets maps the ident to its return list."""
    rets = rets or {}
    xforms = xforms or default_xforms()
    moves = moves or default_moves()

    def ret(ident):
        return rets.get(ident, [0])

    stubs_ = [Stub(0x0068D5A8, args=1, ret=ret(0x0068D5A8)), Stub(0x007A900C, args=2, ret=ret(0x007A900C)),
              Stub(0x004D3374, args=1, deref=[((0, None, 0x14), 4), ((0, None, 0x1C), 24)]),
              Stub(0x004D6864, ret=ret(0x004D6864)), Stub(0x004D30F4, ret=ret(0x004D30F4)), Stub(0x004D31F4, args=1),
              Stub(0x004D3250), Stub(0x004D31DC), Stub(0x005BD1A8, args=2), Stub(0x005BD010, args=1), Stub(0x00578B20), Stub(0x00578B2C),
              Stub(0x0082D990, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082EB80, regs=("ecx",)),
              Stub(0x007A9F38, regs=("ecx",)), Stub(0x0067D87C, regs=("ecx",)), Stub(0x005C2F74, args=1), Stub(0x007A9318),
              Stub(0x0082FAC4, regs=("ecx",)), Stub(0x0083DC24, ret=ret(0x0083DC24)), Stub(0x00836500, regs=("ecx",), deref=[("ecx", 16)]),
              Stub(0x008173B4, regs=("ecx",), ret=ret(0x008173B4)), Stub(0x00508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
              Stub(0x00520C5C, args=2, deref=[(0, 12), (1, 12)]), Stub(0x00857E98, args=1)]
    for ident, data in zip(TRANSFORMS, xforms):
        stubs_.append(Stub(ident, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, data)]))
    for ident, data in zip(MOVES, moves):
        stubs_.append(Stub(ident, args=4, st0=True, fills=[(3, data)]))
    if strip is not None:
        count = strip["count"]
        stubs_ += [Stub(0x0082DCBC, regs=("ecx",), ret=ret(0x0082DCBC), st0=True), Stub(0x0082DDD8, regs=("ecx",), ret=ret(0x0082DDD8), st0=True),
                   Stub(0x0082B558, args=4, deref=[((0, 0, 0), 8 * max(count, 0)), ((0, 4, 0), 4 * max(count, 0)), ((0, None, 8), 8)])]
    return stubs_


def run(entry, size, regions, rets=None, ecx=0, stack=(), xforms=None, moves=None, strip=None):
    """One scenario; every stub's return list and the written points are kept for the replay."""
    xforms = xforms or default_xforms()
    moves = moves or default_moves()
    extra = {"rets": {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in (rets or {}).items()},
             "xforms": [x.hex() for x in xforms], "moves": [m.hex() for m in moves]}
    return scenario(IMAGE["read"], entry, size, regions, stubs(rets, xforms, moves, strip), ecx=ecx, stack=stack, registers=dict(FPU),
                    patches=patches(), **extra)


def lcg(seed):
    """A deterministic stream of dwords."""
    state = seed & 0xFFFFFFFF
    while True:
        state = (state * 1664525 + 1013904223) & 0xFFFFFFFF
        yield state


# ---- the tuning globals ----

def tuning_vectors():
    """0x0067B85C: the channel edit; 0x0067C4FC, 0x0067C5B0 and 0x0067D5C0: the initializers."""
    vectors = []
    base = {"A90050": 0.125, "A90054": 0.5, "A90058": 0x100, "A9005C": 4.0, "A90060": 7.0, "A90064": 8.0, "A90068": 0x77, "A9006C": 9.0,
            "A90070": 0.75, "A90074": 1.5, "A90078": 0x55, "A9007C": 5.0}

    def edit(selector, value, player=PLAYER, difference=0x1234, extra_base=None):
        request = blob(0x10, {4: selector, 8: value}, seed=0)
        cells = dict(base)
        cells.update(extra_base or {})
        vectors.append(run(0x0067B85C, 398, [(REQUEST, request), tuning_region(**cells), constants_region()], stack=[REQUEST],
                           rets={0x0068D5A8: [player], 0x007A900C: [difference]}))

    limits = {0: (0.03333333507180214, 0.5), 1: (1.0, 2.0), 3: (3.0, 32.0)}
    for channel, (low, high) in limits.items():
        low_bits, high_bits = fb(low), fb(high)
        for value in (low_bits, low_bits - 1, low_bits + 1, high_bits, high_bits + 1, high_bits - 1, fb(0.0), fb(-1.0), fb(0.4), fb(1.75), fb(10.0), NAN, INF, NINF, 0x80000000):
            edit(channel, value)
        edit(channel, fb(low + 0.01) if channel == 0 else fb((low + high) / 2), player=0)
        edit(channel + 4, fb((low + high) / 2))
        edit(channel - 4, fb((low + high) / 2))
    for value in (0.0, 3.7, -3.7, 65535.0, 70000.5, -2147483648.0, -2147483648.9, 2147483647.0, 2147483648.0, -2147483649.0, 1e10, -1e10, NAN, INF, NINF):
        edit(2, value)
    for difference in (0, 1, -1, 100, -100, 0x7FFFFFFF, 0x80000000, 0x12345678):
        edit(2, 3.7, difference=difference & 0xFFFFFFFF)
    edit(2, 5.5, player=0)
    edit(6, 5.5)
    edit(-2, 5.5, difference=300)
    edit(0x80000000, 5.5)
    edit(0x7FFFFFFF, 3.5)
    edit(-1, 0.25)
    edit(-3, 5.0)
    edit(0, 0.25, extra_base={"A90050": NAN, "A90070": 0x12345678})
    edit(3, 6.0, extra_base={"A9005C": INF})
    # the initializers
    for angle in (0x12345678, 0, 0xFFFFFFFF):
        vectors.append(run(0x0067C4FC, 180, [tuning_region(A90088=angle)]))
    for words in ((0.25, 1.0, 0x1234, 10.0), (0.5, 2.0, 0xFFFF8000, 3.0), (NAN, INF, 0, NINF)):
        cells = {"A90080": words[0], "A90084": words[1], "A90088": words[2], "A9008C": words[3]}
        vectors.append(run(0x0067C5B0, 72, [tuning_region(**cells)]))
    vectors.append(run(0x0067D5C0, 31, [(SCALES, blob(0x10, seed=0x33))]))
    return vectors


# ---- the screen strip ----

def strip_vectors():
    """0x0067BFD0: the strip builder."""
    vectors = []
    words = lcg(0xC0FFEE)

    def points(count, flags=None):
        """Control point words for entries 0..count+2 (x and y per point, y low bits varied)."""
        cells = {}
        for k in range(0, count + 3):
            x = (next(words) % 41) - 20
            y = (next(words) % 17) - 8
            if flags is not None:
                y = (y & ~1) | flags(k)
            cells[0x14 + 4 * k] = ("h", x)
            cells[0x16 + 4 * k] = ("h", y)
        return cells

    def build(count_value, count, angle=0x2000, scale=0.75, blend=0.375, flags=None, sin=None, cos=None, zero_trig=False):
        cells = points(count if count > 0 else 1, flags)
        cells[0x9C] = blend
        data = blob(0xA0, cells, seed=0x7A)
        trig = [0] if zero_trig else None
        sin = trig or sin or [fb(0.25 * (k + 1) - 0.1) for k in range(16)]
        cos = trig or cos or [fb(0.875 - 0.0625 * k) for k in range(16)]
        regions = [(STRIP, data), tuning_region(A90054=scale, A90058=angle, A9005C=count_value), constants_region()]
        vectors.append(run(0x0067BFD0, 1322, regions, rets={0x0082DCBC: sin, 0x0082DDD8: cos}, ecx=STRIP, strip={"count": count}))

    for count_value, count in ((10.0, 10), (1.0, 1), (2.0, 2), (3.0, 3), (4.0, 4), (5.0, 5), (14.0, 14), (10.9, 10), (1.99, 1), (0.5, 0), (0.0, 0), (-1.0, -1),
                               (-0.5, 0), (NAN, -2147483648), (INF, -2147483648), (1e10, -2147483648), (-3.0, -3)):
        build(count_value, count)
    for count_value, count in ((17.0, 17), (32.0, 32)):
        build(count_value, count, zero_trig=True)
    for count in (1, 2, 3, 6):
        for flags in (lambda k: 0, lambda k: 1, lambda k: k & 1, lambda k: (k + 1) & 1):
            build(float(count), count, flags=flags)
    for angle, scale, blend in ((0, 1.0, 0.0), (0xFFFF8000, -2.0, 1.0), (0x7FFFFFFF, 0.0, 0.5), (0x4000, 1.25, -0.5), (0x1234, 3.0, 2.0)):
        build(4.0, 4, angle=angle, scale=scale, blend=blend)
    build(4.0, 4, blend=NAN)
    build(3.0, 3, sin=[fb(0.5), fb(-0.25), fb(1.0), fb(0.0)], cos=[fb(0.866), fb(0.5), fb(-1.0), fb(1.0)])
    return vectors


# ---- the cutscene base object ----

def object_cells(stage=0, count=3, layout=0, records=RECORDS, flags=0, word=0x1234, vtable=0xB380C8):
    """The object's cells."""
    return {0x00: vtable, 0x08: ("h", word), 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0xFC: stage, 0x100: count, 0x138: layout, 0x148: records, 0x154: flags}


def anchor_cells(base=1.0):
    """The twelve anchor floats at +0x104..+0x130."""
    return {0x104 + 4 * k: base + 0.25 * k for k in range(12)}


def object_region(**kwargs):
    """The object region with its anchors."""
    cells = object_cells(**kwargs)
    cells.update(anchor_cells())
    return (OBJ, blob(0x180, cells, seed=0x11))


def player_region(angle=0x4000, x=10.5, y=-20.25, z=30.125):
    """The player the rig follows."""
    return (PLAYER, blob(0x80, {0x38: x, 0x3C: y, 0x40: z, 0x60: angle}, seed=0))


def interface_regions(link=0, tasks=(1, 1, 1, 1), word=0x0000, hidden=0x55, flag=0x77):
    """The interface globals and the four tasks (a task pointer of 0 is absent)."""
    regions = [(0xAAFC88, blob(4, {0: ("b", hidden)}, seed=0)), (0xAAFCC4, blob(4, {0: link}, seed=0)), (0xA114D0, blob(4, {0: flag}, seed=0)),
               (TASK_GLOBALS, blob(0x10, {4 * k: (TASKS[3 - k] if present else 0) for k, present in enumerate(tasks)}, seed=0))]
    for task in TASKS:
        regions.append((task, blob(0x10, {8: ("h", word)}, seed=0x22)))
    return regions


def rig_regions(slot_value=3, **object_args):
    """The object, the rig slot global and the transform inputs."""
    return [object_region(**object_args), (0xA9C4F4, blob(4, {0: slot_value}, seed=0)), player_region()]


def record_region(entries):
    """The effect records: (task, position, flag) triples of 0x20 bytes each."""
    data = bytearray(bytes([0xDD]) * (0x20 * max(len(entries), 1) + 0x20))
    for k, (task, position, flag) in enumerate(entries):
        struct.pack_into("<I", data, 0x20 * k, task)
        struct.pack_into("<3f", data, 0x20 * k + 4, *position)
        struct.pack_into("<I", data, 0x20 * k + 0x10, flag & 0xFFFFFFFF)
    return (RECORDS, bytes(data))


def lifecycle_vectors():
    """The destructors."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001, 0xFFFFFFFE):
        vectors.append(run(0x0067C5F8, 33, [object_region()], ecx=OBJ, stack=[flags]))
        vectors.append(run(0x0067D858, 33, [object_region(vtable=0xB38150)], ecx=OBJ, stack=[flags]))
    vectors.append(run(0x0067C61C, 87, [object_region()], ecx=OBJ))
    vectors.append(run(0x0067C61C, 87, [object_region(records=0)], ecx=OBJ))
    return vectors


def step_vectors():
    """0x0067C7D8: the per-frame step."""
    vectors = []
    for word in (0x0000, 0x1234, 0xFFFE):
        vectors.append(run(0x0067C7D8, 209, [object_region(stage=0, word=word)], ecx=OBJ))
    for stage in (2, 0xFFFFFFFF, 0x100):
        vectors.append(run(0x0067C7D8, 209, [object_region(stage=stage)], ecx=OBJ))
    for flag in (0x0000, 0x0001, 0x0002, 0xFFFF, 0xFFFE):
        for mode in (5, 0x10005, 4, 0, 0xFFFF0005, 6):
            for word in (0x0000, 0xFFFE, 0x0001):
                regions = [object_region(stage=1, word=word), (FLAG_RECORD, blob(8, {0: 0x11111111, 4: ("h", flag)}, seed=0))]
                vectors.append(run(0x0067C7D8, 209, regions, ecx=OBJ, rets={0x004D6864: [FLAG_RECORD], 0x004D30F4: [mode]}))
    return vectors


def rig_vectors():
    """0x0067C93C, 0x0067C8AC, 0x0067CB70, 0x0067CB60, 0x0067CC08 and 0x0067CC14: the anchors, the start and the end."""
    vectors = []
    for layout in (0, 1, 5, 0xFFFFFFFF):
        for slot in (3, 0xFFFFFFFF):
            for player in (PLAYER, 0):
                vectors.append(run(0x0067C93C, 546, rig_regions(slot, layout=layout), ecx=OBJ, rets={0x0068D5A8: [player]}))
    vectors.append(run(0x0067C93C, 546, [object_region(), (0xA9C4F4, dword(3)), (PLAYER, blob(0x80, {0x38: NAN, 0x3C: INF, 0x40: 0x80000000, 0x60: 0xFFFF8000}, seed=0))],
                       ecx=OBJ, rets={0x0068D5A8: [PLAYER]}, xforms=[struct.pack("<3I", NAN, 0, INF)] * 4))
    vectors.append(run(0x0067C93C, 546, rig_regions(3), ecx=OBJ, rets={0x0068D5A8: [PLAYER]}, xforms=[struct.pack("<3f", -1e-30, 1e30, 1.0000001)] * 4))
    for link in (0, 1, 0x80000000):
        for tasks in ((1, 1, 1, 1), (0, 0, 0, 0), (1, 0, 1, 0), (0, 1, 0, 1)):
            for word in (0x0000, 0xFFFF):
                regions = rig_regions(3) + interface_regions(link, tasks, word)
                vectors.append(run(0x0067C8AC, 142, regions, ecx=OBJ, rets={0x0068D5A8: [PLAYER]}))
    regions = rig_regions(3) + interface_regions(1)
    vectors.append(run(0x0067C8AC, 142, regions, ecx=OBJ, rets={0x0068D5A8: [0]}))
    for flags in (0, 1, 2, 0xFFFFFFFF, 0xFFFFFFFE):
        for link in (0, 1):
            for tasks in ((1, 1, 1, 1), (0, 0, 0, 0), (1, 0, 0, 1), (0, 1, 1, 0)):
                for word in (0xFFFF, 0x0010):
                    regions = [object_region(flags=flags)] + interface_regions(link, tasks, word)
                    vectors.append(run(0x0067CB70, 152, regions, ecx=OBJ))
    vectors.append(run(0x0067CB60, 13, []))
    vectors.append(run(0x0067CC08, 11, []))
    vectors.append(run(0x0067CC14, 9, []))
    return vectors


def record_vectors():
    """0x0067CC20, 0x0067CC34, 0x0067CCC8 and 0x0067CCD8: the record release and upkeep and the per-frame callback."""
    vectors = []
    for records in (RECORDS, 0, 0xFFFFFFFF):
        vectors.append(run(0x0067CC20, 18, [object_region(records=records)], ecx=OBJ))
    vectors.append(run(0x0067CCC8, 13, []))
    entries = [(0x40280000, (1.0, 2.0, 3.0), 5), (0x40280100, (4.0, 5.0, 6.0), 0xFFFFFFFF), (0, (7.0, 8.0, 9.0), 0), (0x40280200, (-1.5, 2.5, -3.5), 0x80000000),
               (0x40280300, (0.0, 0.0, 0.0), 0x7FFFFFFF)]
    for count in (0, 1, 2, 3, 5):
        for unqueued in ([1], [0], [1, 0, 1, 0, 1], [0, 0, 0, 0, 0], [0xFFFFFFFF, 0, 1, 7, 0]):
            if count == 0 and unqueued != [1]:
                continue
            vectors.append(run(0x0067CC34, 147, [object_region(count=count), record_region(entries)], ecx=OBJ, rets={0x008173B4: unqueued}))
    for count in (-1, 0, 1, 3, 5):
        for frame in (0, 1, 5, 0x7FFFFFFF, 0xFFFFFFFF):
            for flags in ([5, 5, 5, 5, 5], [0, 1, 2, 3, 4], [1, 1, 1, 1, 1], [0, 0, 0, 0, 0], [0xFFFFFFFF] * 5):
                if count != 3 and flags != [5, 5, 5, 5, 5] and flags != [1, 1, 1, 1, 1]:
                    continue
                if frame not in (0, 1, 5, 0xFFFFFFFF) and count != 3:
                    continue
                recs = [(0x40280000 + 0x100 * k, (float(k), 2.0 * k, -1.0 * k), flags[k]) for k in range(5)]
                regions = [record_region(recs), (CALLBACK, blob(0x10, {0: RECORDS, 4: count & 0xFFFFFFFF, 8: frame}, seed=0))]
                vectors.append(run(0x0067CCD8, 137, regions))
    return vectors


def install_vectors():
    """0x0067D5E0: the callback installation."""
    vectors = []
    for mode in (1, 2, 0, 3, 0xFFFFFFFF):
        for records, count in ((RECORDS, 3), (0, 0), (0x40280000, 0xFFFFFFFF)):
            regions = [object_region(records=records, count=count), (CALLBACK, blob(0x10, {0: 0x11, 4: 0x22, 8: 0x33}, seed=0))]
            vectors.append(run(0x0067D5E0, 125, regions, ecx=OBJ, rets={0x0083DC24: [mode]}))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0067B85C_blast_tuning.json", tuning_vectors())
    write("0067BFD0_blast_screen_strip.json", strip_vectors())
    write("0067C5F8_blast_cutscene_lifecycle.json", lifecycle_vectors() + step_vectors())
    write("0067C8AC_blast_cutscene_rig.json", rig_vectors())
    write("0067CC20_blast_cutscene_records.json", record_vectors() + install_vectors())
