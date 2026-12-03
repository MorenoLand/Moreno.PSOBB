"""Batch 216, tag bf: 0x006535F8..0x006546F4, the ex-doa track doors (vtables 0x00B31F90 and the five variants after it).

The door switch activation and release timer (0x006535F8, 0x006536E8), the archive loader (0x00653724), the resource releases
(0x00653ACC, 0x006541E4), the destructors (0x006537DC..0x00653A44), the two virtuals (0x00653A94, 0x00653A9C), the factories in the gaps
(0x00653B10, 0x00654228), the constructors (0x00653B8C, 0x00653C74, 0x006542A4), the steps and track followers (0x00653CF8, 0x00653D80,
0x00653FC4, 0x00654390, 0x00654420) and the draw (0x00654028). Callees outside the range are stubs; the vector add and subtract stubs
(0x0082EBAC, 0x0082F9C4) run the original arithmetic and the pose stub (0x0082FACC) writes the next row of a pose table.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000

OBJ = 0x40200000
VTABLE = 0x40210000
MODEL = 0x40300000
MOT_A = 0x40310000
MOT_B = 0x40320000
FLOOR = 0x40400000
FLOOR_NODE = 0x40401000
OUT = 0x40500000
NEW_OBJ = 0x40510000
ARCHIVE = 0x40520000
CHAIN = [0x40600000 + 0x1000 * k for k in range(7)]
POSES = 0x41200000
SLOT = {offset: 0x00700000 + 0x10 * offset for offset in (0x24, 0x2C, 0x30)}

G_LOADED = 0xA8F6FC       # 0xA8F6FC, 0xA8F700, 0xA8F704
G_FIRST = 0xA8F72C        # texture list, archive
G_SECOND = 0xA8F724       # texture list, archive
G_PARENT = 0xACA350
G_CLASS = 0x9C7AB0
G_SUPPRESS = 0xA16380
FIRST_TABLE = 0x9372A0
SECOND_TABLE = 0x937320


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes (seed filled) with offset: value cells; ("h", v) is a word and ("f", v) a float."""
    data = bytearray([seed]) * size
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            if value[0] == "h":
                struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
            else:
                struct.pack_into("<I", data, offset, bits(value[1]))
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def rows_of(rows):
    """Position rows as dwords, padded to sixteen rows with the last one."""
    out = [[v if isinstance(v, int) else bits(v) for v in row] for row in rows]
    while len(out) < 16:
        out.append(list(out[-1]))
    return out


def pose_table(rows):
    """The unrecorded pose table: three dwords per call."""
    return b"".join(struct.pack("<I", v & 0xFFFFFFFF) for row in rows for v in row)


class PoseStub(Stub):
    """A stub for 0x0082FACC that also writes the next row of the pose table to the three floats at edx."""

    def code(self, page):
        """Splice the pose copy in before the return-value fetch."""
        base = super().code(page)
        counter = page + 0x3C0
        at = base.index(b"\x8b\x15" + struct.pack("<I", counter))
        extra = b"\xa1" + struct.pack("<I", counter) + b"\x8d\x04\x40"
        for k in (0, 4, 8):
            extra += b"\xff\x34\x85" + struct.pack("<I", POSES + k)
            extra += b"\x8f\x02" if k == 0 else b"\x8f\x42" + bytes([k])
        return (base[:at] + extra + base[at:0x380])[:0x380] + base[0x380:]


class ArithmeticStub(Stub):
    """A stub that logs like Stub and then runs the original arithmetic body (the code of the replaced function without its ret)."""

    def __init__(self, ident, body, **kwargs):
        super().__init__(ident, **kwargs)
        self.body = body

    def code(self, page):
        """Splice the original body in before the return-value fetch (ecx and edx still hold the inputs)."""
        base = super().code(page)
        counter = page + 0x3C0
        at = base.index(b"\x8b\x15" + struct.pack("<I", counter))
        return (base[:at] + self.body + base[at:0x380])[:0x380] + base[0x380:]


def arithmetic_body(read, address):
    """The 26 bytes of a 27-byte vector function without its ret."""
    body = read(address, 27)
    assert body[26] == 0xC3
    return body[:26]


def callees(read, rets, angles=(0, 0)):
    """Every callee of the range with its calling convention (rets: ident -> successive return values)."""
    sub, add = arithmetic_body(read, 0x82F9C4), arithmetic_body(read, 0x82EBAC)

    def r(ident):
        return rets.get(ident) or [0]

    return [
        Stub(0x7BA1F0, regs=("ecx",)),
        Stub(0x7BA278, regs=("ecx",), args=1, pop=4),
        Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x807AC0, ret=r(0x807AC0)),
        Stub(0x814298, args=4, deref=[(1, 12)]),
        Stub(0x6134C8, regs=("ecx",), args=1, pop=4, ret=r(0x6134C8)),
        Stub(0x7B52EC, regs=("ecx",), args=2, pop=8),
        Stub(0x5CABA4, args=1, ret=r(0x5CABA4)),
        Stub(0x5C2F74, args=1),
        Stub(0x8581C5, args=1, ret=r(0x8581C5)),
        Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14),
        Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=r(0x5B8610)),
        Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=r(0x5B8638)),
        Stub(0x829DE0, regs=("ecx",)),
        Stub(0x82E960, args=1),
        Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x656644, regs=("ecx",)),
        Stub(0x656460, regs=("ecx",)),
        Stub(0x8304C8, args=1, pop=4),
        PoseStub(0x82FACC, regs=("ecx",), args=3, pop=12),
        ArithmeticStub(0x82F9C4, sub, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        ArithmeticStub(0x82EBAC, add, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
        Stub(0x7A8D98, args=3, deref=[(0, 12)], writes=[(1, angles[0]), (2, angles[1])]),
        Stub(0x7A8C74, args=3, ret=r(0x7A8C74)),
        Stub(0x7A900C, args=2, ret=r(0x7A900C)),
        Stub(0x780630, args=2, deref=[(0, 12)], ret=r(0x780630)),
        Stub(0x61CDB0, args=4, deref=[(0, 12), (1, 12)]),
        Stub(0x4F7C84, ret=r(0x4F7C84)),
        Stub(0x829CC8, regs=("ecx",)),
        Stub(0x82D7B0),
        Stub(0x82DA80),
        Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x82D8BC, regs=("ecx", "edx")),
        Stub(0x830C04, regs=("ecx", "edx")),
        Stub(0x82FA9C),
        Stub(0x82FAAC),
        Stub(0x83046C, args=3),
        Stub(SLOT[0x24], regs=("ecx",), args=2, pop=8, ret=r(SLOT[0x24])),
        Stub(SLOT[0x2C], regs=("ecx",), ret=r(SLOT[0x2C])),
        Stub(SLOT[0x30], regs=("ecx",), ret=r(SLOT[0x30])),
    ]


def run(read, entry, size, regions, rets=None, stack=(), ecx=OBJ, positions=None, angles=(0, 0), registers=None, extra=None):
    """One vector: every callee stubbed, rets maps a callee to its successive return values."""
    rets = rets or {}
    values = dict(FPU)
    values.update(registers or {})
    notes = {f"call_{ident:08X}": list(v) for ident, v in rets.items()}
    notes["angle_x"] = [angles[0] & 0xFFFFFFFF]
    notes["angle_z"] = [angles[1] & 0xFFFFFFFF]
    patches = ()
    if positions is not None:
        rows = rows_of(positions)
        notes["positions"] = rows
        patches = [(POSES, pose_table(rows))]
    notes.update(extra or {})
    return scenario(read, entry, size, regions, callees(read, rets, angles), ecx=ecx, stack=list(stack), registers=values, patches=patches,
                    **notes)


def generate(read):
    """Write the fixtures."""
    write("006535F8_ex_doa_track_door_switch.json", switch_vectors(read))
    write("00653724_ex_doa_track_door_archives.json", archive_vectors(read))
    write("006537DC_ex_doa_track_door_destroy.json", destroy_vectors(read))
    write("00653A94_ex_doa_track_door_virtuals.json", virtual_vectors(read))
    write("00653B10_ex_doa_track_door_construct.json", construct_vectors(read))
    sampler, first_steps, first_follow, second_steps, second_follow = step_vectors(read)
    write("00653CF8_ex_doa_track_door_first_steps.json", first_steps + sampler)
    write("00653D80_ex_doa_track_door_first_follow.json", first_follow)
    write("00654390_ex_doa_track_door_second_steps.json", second_steps)
    write("00654420_ex_doa_track_door_second_follow.json", second_follow)
    write("00654028_ex_doa_track_door_draw.json", draw_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------

def switch_vectors(read):
    """0x006535F8 (activation) and 0x006536E8 (release timer)."""
    vectors = []
    areas = (0, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF)
    for area in areas:
        for flags in (0, 1):
            vectors.append(run(read, 0x6535F8, 237, [(OBJ, blob(0x100, {0xD0: flags, 0xAC: 9}))], rets={0x807AC0: [area], 0x6134C8: [0]}))
    for flags, near, area in ((1, 1, 0x15), (1, 5, 0), (1, 0xFFFFFFFF, 0x13), (0xFFFFFFFE, 1, 0x13), (0x100000, 1, 0x13), (0xFFFFFFFF, 0, 0x14),
                              (0xFFFFFFFF, 3, 0x14), (0x100001, 0, 0x16)):
        vectors.append(run(read, 0x6535F8, 237, [(OBJ, blob(0x100, {0xD0: flags, 0xAC: 9}))], rets={0x807AC0: [area], 0x6134C8: [near]}))
    for timer, step in ((5.0, 2.0), (2.0, 2.0), (1.0, 2.0), (NAN, 1.0), (1.0, NAN), (0.0, 0.0), (0x80000000, 0.0), (3.0e38, -3.0e38),
                        (16777216.0, 1.0), (1.0, 1.0000001), (0.5, 0.25), (-1.0, -2.0), (-1.0, 2.0), (0x7F800000, 0x7F800000),
                        (0x7F800000, 1.0), (1.0e-45, 1.0e-45), (0x00000001, 0)):
        cells = {0xB0: timer if isinstance(timer, int) else ("f", timer), 0xB8: step if isinstance(step, int) else ("f", step), 0xAC: 3}
        vectors.append(run(read, 0x6536E8, 57, [(OBJ, blob(0x100, cells))]))
    return vectors


def archive_vectors(read):
    """0x00653724 (the archive loader) and the two resource releases."""
    vectors = []
    nodes = [(CHAIN[0] + 0x2C, CHAIN[1]), (CHAIN[1] + 0x30, CHAIN[2]), (CHAIN[2] + 0x2C, CHAIN[3]), (CHAIN[3] + 0x2C, CHAIN[4]),
             (CHAIN[4] + 0x30, CHAIN[5])]
    for allocated in (ARCHIVE, 0):
        regions = [(G_LOADED, blob(12, None, 0x66))] + [(c, blob(0x40, {a - c: v for a, v in nodes if c <= a < c + 0x40})) for c in CHAIN[:5]]
        vectors.append(run(read, 0x653724, 184, regions, rets={0x8581C5: [allocated], 0x5B8610: [CHAIN[0]]}))
    for entry, size, base in ((0x653ACC, 67, G_FIRST), (0x6541E4, 67, G_SECOND)):
        for texture in (0, 0x40700000, 0xFFFFFFFF):
            for archive in (0, 0x40710000, 0x80000000):
                vectors.append(run(read, entry, size, [(base, dword(texture) + dword(archive))]))
    return vectors


def destroy_vectors(read):
    """The deleting destructors and destructors of the base and the five variants."""
    vectors = []
    deleting = [(0x6537DC, 33), (0x653800, 33), (0x6538C4, 33), (0x653938, 33), (0x6539AC, 33), (0x653A20, 33)]
    plain = [(0x653824, 77), (0x653874, 77), (0x6538E8, 77), (0x65395C, 77), (0x6539D0, 77), (0x653A44, 77)]
    for entry, size in deleting:
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, entry, size, [(OBJ, blob(0x100))], stack=[flags]))
    for entry, size in plain:
        vectors.append(run(read, entry, size, [(OBJ, blob(0x100))]))
    return vectors


def virtual_vectors(read):
    """0x00653A94 and 0x00653A9C through a vtable the object points at."""
    vectors = []
    table = blob(0x100, {0x24: SLOT[0x24], 0x2C: SLOT[0x2C], 0x30: SLOT[0x30]}, 0)
    obj = blob(0x100, {0: VTABLE, 0x90: bits(500.0), 0x94: bits(150.0)})
    vectors.append(run(read, 0x653A94, 6, [(OBJ, obj), (VTABLE, table)], rets={SLOT[0x2C]: [0x77]}))
    for suppress in (0, 1, 2, 0xFFFFFFFF, 0x80000001):
        for verdict in (0, 1, 5, 0xFFFFFFFF):
            if suppress not in (0, 1) and verdict not in (0, 1):
                continue
            vectors.append(run(read, 0x653A9C, 45, [(OBJ, obj), (VTABLE, table), (G_SUPPRESS, dword(suppress))],
                               rets={SLOT[0x24]: [verdict], SLOT[0x30]: [0x55]}))
    return vectors


def construct_vectors(read):
    """The base constructor, the two variant constructors and the two factories."""
    vectors = []
    base_globals = [image(read, G_CLASS, 4)]
    for parent, setdata in ((0x40990000, 0x40991111), (0, 0), (0xFFFFFFFF, 0x80000000)):
        vectors.append(run(read, 0x653C74, 129, base_globals + [(OBJ, blob(0x100))], stack=[parent, setdata]))
    first = [(G_FIRST + 4, dword(0x40720000)), image(read, FIRST_TABLE, 100)]
    second = [(G_SECOND + 4, dword(0x40730000)), image(read, SECOND_TABLE, 72)]
    for variant in (0, 1, 2, 3, 4, 5, 100, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFB):
        cells = {0x84: variant}
        rets = {0x5B8610: [0x40800000], 0x5B8638: [0x40810000, 0x40820000]}
        vectors.append(run(read, 0x653B8C, 231, base_globals + first + [(OBJ, blob(0x100, cells))], rets=rets, stack=[0x40990000, 0x40991111]))
        vectors.append(run(read, 0x6542A4, 235, base_globals + second + [(OBJ, blob(0x100, cells))], rets=rets, stack=[0x40990000, 0x40991111]))
    for allocated in (NEW_OBJ, 0):
        for entry, size, variant_globals in ((0x653B10, 124, first), (0x654228, 124, second)):
            regions = base_globals + variant_globals + [(G_PARENT, dword(0x40880000)), (NEW_OBJ, blob(0x100, {0x84: 1}))]
            rets = {0x5CABA4: [allocated], 0x5B8610: [0x40800000], 0x5B8638: [0x40810000, 0x40820000]}
            vectors.append(run(read, entry, size, regions, rets=rets, stack=[0x40991111]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def motion(count):
    """A motion record: the frame count at +4."""
    return blob(0x20, {4: count}, 0x44)


def second_table(read, flags=None):
    """The tuning table of the second variant, optionally with the flags of every entry replaced."""
    data = bytearray(read(SECOND_TABLE, 72))
    if flags is not None:
        for k in range(3):
            struct.pack_into("<I", data, 24 * k + 0x14, flags)
    return (SECOND_TABLE, bytes(data))


def door(cells=None):
    """A door object: model +0x98, action motion +0x9C, motion +0xA0, times +0xA4/+0xA8, speed +0xC0, swing +0xC4, variant +0xC8."""
    values = {0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x98: MODEL, 0x9C: MOT_B, 0xA0: MOT_A, 0xA4: ("f", 0.0), 0xA8: ("f", 0.0),
              0xAC: 0x11111111, 0xB0: 0x22222222, 0xB4: 0x33333333, 0xB8: 0x1000, 0xBC: 0x2000, 0xC0: 0, 0xC4: 0, 0xC8: 0,
              0x1E: ("h", 0), 0x60: 0x4000}
    values.update(cells or {})
    return blob(0x100, values)


def step_vectors(read):
    """0x00653CF8, 0x00653D80, 0x00653FC4, 0x00654390 and 0x00654420."""
    vectors = []
    sampler, first_steps, first_follow, second_steps, second_follow = [], [], [], [], []
    first = image(read, FIRST_TABLE, 100)

    def follow(target, entry, size, table, cells, count, rows, angles=(0x1234, 5), turns=(0x2111, 0x2222), difference=0, extra_regions=(), rets=None,
               second=3):
        regions = [table, (OBJ, door(cells)), (MODEL, blob(0x20)), (MOT_A, motion(count)), (MOT_B, motion(second))] + list(extra_regions)
        values = {0x7A8C74: list(turns), 0x7A900C: [difference & 0xFFFFFFFF]}
        values.update(rets or {})
        target.append(run(read, entry, size, regions, rets=values, positions=rows, angles=angles))

    walk = [(0.0, 0.0, 0.0), (1.0, 2.0, 3.0)]
    no_floor = {0x780630: [0]}
    probe_regions = [(FLOOR, blob(0x20, {4: FLOOR_NODE})), (FLOOR_NODE, blob(0x20, {4: 0x3F2A5C29}))]

    # The sampler on its own (eax = inside): times, counts and clamping.
    for count in (3, 1, 0, 1000, 0x80000000, 0xFFFFFFFF, 0x7FFFFFFF):
        for time in (0.0, 1.5, 2.0, 2.5, -1.0, 1.0e30, float("nan"), float("inf"), 4294967294.0):
            regions = [(MOT_A, motion(count)), (MODEL, blob(0x20)), (OUT, blob(0x10, None, 0x77))]
            sampler.append(run(read, 0x653FC4, 98, regions, positions=[(1.5, 2.5, 3.5)], stack=[MODEL, MOT_A, bits(time), OUT]))

    # The first-variant track follower.
    out = first_follow
    for entry_index in range(5):
        follow(out, 0x653D80, 578, first, {0xC8: entry_index, 0xA4: ("f", 0.5)}, 10, walk)
    for count, time in ((3, 0.5), (3, 1.0), (3, 1.95), (3, 2.0), (3, 2.5), (1, 0.0), (0, 0.0), (0x80000000, 5.0), (0xFFFFFFFF, 5.0)):
        follow(out, 0x653D80, 578, first, {0xA4: ("f", time)}, count, walk)
    for time in (float("nan"), -1.0, float("inf")):
        follow(out, 0x653D80, 578, first, {0xA4: ("f", time)}, 10, walk)
    for angles in ((0x1234, 5), (0, 0), (-5, 7), (0x7FFFFFFF, 0)):
        follow(out, 0x653D80, 578, first, {}, 10, walk, angles=angles)
    yaw_rows = [
        [(0.0, 0.0, 0.0), (1.0, 5.0, 1.0)], [(0.0, 0.0, 0.0), (-1.0, 5.0, 1.0)], [(0.0, 0.0, 0.0), (1.0, 5.0, -1.0)],
        [(0.0, 0.0, 0.0), (-1.0, 5.0, -1.0)], [(0.0, 0.0, 0.0), (0.0, 0.0, 0.0)], [(0.0, 0.0, 0.0), (0.0, 0.0, -0.0)],
        [(0.0, 0.0, 0.0), (1.0, 0.0, 0.0)], [(0.0, 0.0, 0.0), (0.0, 0.0, -2.0)], [(0.0, 0.0, 0.0), (NAN, 0.0, 1.0)],
        [(0.0, 0.0, 0.0), (1.0e30, 0.0, 1.0e-30)], [(1.0e-45, 0.0, 0.0), (3.0e-45, 0.0, 1.0e-45)], [(-0.0, 0.0, -0.0), (0.0, 0.0, 0.0)],
        [(3.0e38, 0.0, 3.0e38), (-3.0e38, 0.0, -3.0e38)], [(0.0, 0.0, 0.0), (0x7F800000, 0.0, 0x7F800000)],
    ]
    for rows in yaw_rows:
        follow(out, 0x653D80, 578, first, {}, 10, rows)
    # Speed and swing steering: both signs, the limits and the dead zone.
    steer = ((5, 0), (0, 0), (-5, 0), (-0x1C0, 0x1000), (-0x1C1, -0x1FF0), (-0x1FF, 0), (-0x200, -0x2000), (0x1C0, 0x1000), (0x1C1, 0x1FF0),
             (0x1FF, 0), (0x200, 0x2000), (0x7FFFFFFF, 0x7FFFFFFF), (-0x7FFFFFFF, -0x7FFFFFFF), (0x80000000, 5))
    for difference in (0x31, -0x31, 0x7FFFFFFF, -0x80000000):
        for swing, speed in steer:
            follow(out, 0x653D80, 578, first, {0xC4: swing, 0xC0: speed}, 10, walk, difference=difference)
    for difference in (0x30, 0x2F, -0x30, -0x2F, 0, 0x7FFF, -0x8000):
        follow(out, 0x653D80, 578, first, {0xC4: 5, 0xC0: 0x77}, 10, walk, difference=difference)
    for speed in (0x300, 0x101, 0x100, 0x50, 0, -0x50, -0x100, -0x101, -0x300, 0x7FFFFFFF, -0x7FFFFFFF, 0x80000000):
        follow(out, 0x653D80, 578, first, {0xC0: speed, 0xC4: 77}, 10, walk, difference=0x10)

    # The second-variant track follower: flags, the floor probe and the steering.
    out = second_follow
    for flags in (0, 1, 2, 3, 4, 5, 6, 7, 0xFFFFFFF8, 0xFFFFFFFF):
        for entry_index in (0, 2):
            follow(out, 0x654420, 722, second_table(read, flags), {0xC8: entry_index, 0x1E: ("h", 0)}, 10, walk, rets=no_floor, difference=0x40)
    for word in (0x1, 0xFFFF, 0x8000, 0x7FFF, 0x10000, 0):
        for found in (0, FLOOR):
            follow(out, 0x654420, 722, second_table(read, 1), {0x1E: ("h", word), 0xC8: 1}, 10, walk, extra_regions=probe_regions,
                   rets={0x780630: [found]}, difference=-0x40)
    for rows in ([(0.5, 1.5, 2.5), (2.5, 3.5, 4.5)], [(1.0e38, 1.0e38, 0.0), (0.0, 0.0, 0.0)], [(0.0, -10000.0, 0.0), (0.0, 0.0, 0.0)],
                 [(0.0, NAN, 0.0), (0.0, 0.0, 0.0)], [(0.0, 3.0e38, 0.0), (1.0, 1.0, 1.0)]):
        follow(out, 0x654420, 722, second_table(read, 1), {0x1E: ("h", 1), 0x38: ("f", 7.0), 0x3C: ("f", 8.0), 0x40: ("f", 9.0)}, 10, rows,
               extra_regions=probe_regions, rets={0x780630: [FLOOR]})
    for flags in (1, 0, 4, 5):
        for count, time in ((3, 0.5), (3, 2.0), (3, 2.5), (1, 0.0), (0, 0.0)):
            follow(out, 0x654420, 722, second_table(read, flags), {0xA4: ("f", time)}, count, walk, rets=no_floor)
    for difference in (0x31, -0x31, 0x7FFFFFFF):
        for swing, speed in steer[:8] + steer[11:13]:
            follow(out, 0x654420, 722, second_table(read, 1), {0xC4: swing, 0xC0: speed}, 10, walk, difference=difference, rets=no_floor)
    for flags in (3, 1 | 2, 0x11):
        follow(out, 0x654420, 722, second_table(read, flags), {0xC4: 0x100, 0xC0: 0x1000}, 10, walk, difference=0x31, rets=no_floor)
    for difference in (0x30, -0x30, 0, 0x7FFF, -0x8000):
        follow(out, 0x654420, 722, second_table(read, 1), {0xC4: 5, 0xC0: 0x77}, 10, walk, difference=difference, rets=no_floor)
    for speed in (0x300, 0x101, 0x100, 0x50, 0, -0x50, -0x100, -0x101, -0x300, 0x7FFFFFFF, -0x7FFFFFFF):
        follow(out, 0x654420, 722, second_table(read, 1), {0xC0: speed, 0xC4: 99}, 10, walk, difference=0x10, rets=no_floor)
    for rows in yaw_rows[:8]:
        follow(out, 0x654420, 722, second_table(read, 1), {}, 10, rows, rets=no_floor)

    # The steps: the time advance, the track end reset and the second timer.
    for entry_index in range(5):
        for time, count in ((0.0, 10), (0.5, 3), (1.9, 3), (2.5, 2), (0.0, 0)):
            follow(first_steps, 0x653CF8, 133, first, {0xC8: entry_index, 0xA4: ("f", time)}, count, walk)
    for second_time, length in ((0.0, 3), (1.0, 3), (1.9, 3), (2.3, 3), (2.4, 3), (5.0, 3), (0.0, 100), (0.0, 1), (0.0, 0), (0.0, 0x80000000),
                                (0.0, 0xFFFFFFFF), (9.0e9, 0xFFFFFFFF), (float("nan"), 10), (-5.0, 10), (float("inf"), 10)):
        follow(first_steps, 0x653CF8, 133, first, {0xA8: ("f", second_time)}, 10, walk, second=length)
    for flags in (1, 0, 5, 4, 3):
        for entry_index in range(3):
            for time, count in ((0.0, 10), (0.5, 3), (1.99, 3), (2.5, 2), (0.0, 0)):
                follow(second_steps, 0x654390, 141, second_table(read, flags), {0xC8: entry_index, 0xA4: ("f", time)}, count, walk, rets=no_floor)
    for second_time, length in ((0.0, 3), (1.0, 3), (1.9, 3), (2.4, 3), (5.0, 3), (0.0, 100), (0.0, 0), (0.0, 0xFFFFFFFF), (float("nan"), 10),
                                (-5.0, 10), (float("inf"), 10)):
        follow(second_steps, 0x654390, 141, second_table(read, 1), {0xA8: ("f", second_time)}, 10, walk, second=length, rets=no_floor)
    return sampler, first_steps, first_follow, second_steps, second_follow


def draw_vectors(read):
    """0x00654028: the debug path and the model draw."""
    vectors = []
    globals_ = [(G_FIRST, dword(0x40740000)), (G_SUPPRESS, dword(0))]
    path = [(float(k), 0.5 * k, -float(k)) for k in range(8)]

    def draw(suspended, suppress, count, cells=None, rows=path):
        regions = [(OBJ, door(cells)), (MOT_A, motion(count)), (MODEL, blob(0x20)), (G_FIRST, dword(0x40740000)), (G_SUPPRESS, dword(suppress))]
        vectors.append(run(read, 0x654028, 441, regions, rets={0x4F7C84: [suspended]}, positions=rows))

    for suspended in (0, 1, 2, 0xFFFFFFFF):
        for suppress in (0, 1, 7, 0xFFFFFFFF):
            for count in (1, 2, 3, 5):
                if suspended != 1 and count != 3:
                    continue
                if suspended == 1 and suppress == 0 and count not in (1, 2, 3, 5):
                    continue
                draw(suspended, suppress, count)
    draw(1, 0, 3, {0x60: 0x1234, 0xB8: 0x5678, 0xC0: 0x9ABC, 0xA8: ("f", 1.25), 0x98: MODEL, 0x9C: 0x40320000})
    draw(1, 0, 2, rows=[(float("nan"), 0.0, 0.0)] * 2 + path)
    draw(1, 0, 4, rows=[(1.0e30, -1.0e30, 0.0)] * 8)
    return vectors
