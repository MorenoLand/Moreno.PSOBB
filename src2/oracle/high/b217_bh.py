"""Batch 217, tag bh: 0x00655604..0x00656460, the lobby pigeon and the jungle seagull and bird set-ups.

The lobby pigeon: archive release (0x00655604), the factory in the gap (0x00655624), constructor (0x006556A0), state flags (0x006557EC), fade
(0x006559D0), lobby event (0x00655A90), update (0x00655880), path following (0x00655AA8), draw (0x00655CEC), pose set-up (0x00655EC8) and the resource
loader (0x0065600C). The seagull and bird: pose set-ups (0x006560A0, 0x00656280) and resource loaders (0x006561E4, 0x006563C4).
"""

import random
import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

X87_DOUBLE = 0x027F

OBJ = 0x40200000
ARCHIVE = 0x40300000
PATH = 0x40310000
IDLE = 0x40320000
MODEL = 0x40330000
TEXTURES = 0x40340000
POSES = 0x41200000
POINTS = 0x41210000

G_BIRDS = 0xA8F700
G_BIRDS_SIZE = 0x30
G_DEBUG = 0xA16380
G_PARENT = 0xACA350
TABLES = 0x937390
TABLES_SIZE = 0x230

SIGNED = 0xFFFFFFFF


def fbits(value):
    """The raw dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


class SplicedStub(Stub):
    """A logging stub that also runs extra code (built by splice(page, counter)) before it fetches its return value."""

    def __init__(self, ident, splice, **kw):
        super().__init__(ident, **kw)
        self.splice = splice

    def code(self, page):
        """Splice the extra code in before the return-value fetch."""
        base = super().code(page)
        counter = page + 0x3C0
        at = base.index(b"\x8b\x15" + struct.pack("<I", counter))
        body = (base[:at] + self.splice(page, counter) + base[at:0x380])[:0x380]
        return body + base[0x380:]


def point_through_edx(table):
    """The code that copies the next three dwords of a table to the point in edx."""
    def make(page, counter):
        extra = b"\xa1" + struct.pack("<I", counter) + b"\x8d\x04\x40"
        for k in (0, 4, 8):
            extra += b"\xff\x34\x85" + struct.pack("<I", table + k)
            extra += b"\x8f\x02" if k == 0 else b"\x8f\x42" + bytes([k])
        return extra
    return make


def point_through_argument(table, index):
    """The code that copies the next three dwords of a table to the pointer in stack argument index."""
    def make(page, counter):
        extra = b"\xa1" + struct.pack("<I", counter) + b"\x8d\x04\x40" + b"\x8b\x54\x24" + bytes([4 + 4 * index])
        for k in (0, 4, 8):
            extra += b"\xff\x34\x85" + struct.pack("<I", table + k)
            extra += b"\x8f\x02" if k == 0 else b"\x8f\x42" + bytes([k])
        return extra
    return make


def subtract_vectors(page, counter):
    """The body of 0x0082F9C4 (without its ret): the vector at edx is subtracted from the vector at ecx."""
    return bytes.fromhex("d901d822d94104d94108d9cad919d86204d95904d86208d95908")


def table_bytes(values):
    """An unrecorded table of raw dwords."""
    return b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in values).ljust(64 * 12, b"\0")


def triple(rng, low=-200.0, high=200.0):
    """Three raw float dwords."""
    return [fbits(rng.uniform(low, high)) for _ in range(3)]


def pose_stubs(angles=(0x1234, 0x2345), found=(1,)):
    """The pose callees: motion frame, posed point, motion point sample, vector subtraction and direction angles."""
    return [Stub(0x008304C8, regs=("ecx",), args=1, pop=4),
            SplicedStub(0x0082FACC, point_through_edx(POSES), regs=("ecx",), args=3, pop=12),
            SplicedStub(0x00653FC4, point_through_argument(POINTS, 3), args=4, pop=0x10, ret=list(found)),
            SplicedStub(0x0082F9C4, subtract_vectors, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
            Stub(0x007A8D98, args=3, deref=[(0, 12)], writes=[(1, angles[0]), (2, angles[1])])]


def run(read, entry, size, regions, stubs, poses=None, points=None, angles=None, **kw):
    """One vector under the 53-bit x87 precision the client runs with; the stubs' results are recorded as rets."""
    rets = {f"{s.ident:08X}": [v & 0xFFFFFFFF for v in s.ret] for s in stubs if s.ret != [0]}
    patches, extra = [], {}
    if poses is not None:
        patches.append((POSES, table_bytes([v for p in poses for v in p])))
        extra["poses"] = [v for p in poses for v in p]
    if points is not None:
        patches.append((POINTS, table_bytes([v for p in points for v in p])))
        extra["points"] = [v for p in points for v in p]
    if angles is not None:
        extra["angles"] = list(angles)
    registers = dict(kw.pop("registers", {}) or {})
    registers["fpcw"] = X87_DOUBLE
    return scenario(read, entry, size, regions, stubs, registers=registers, patches=patches, rets=rets, **extra, **kw)


def pigeon_regions(read, cells=None, birds=None, debug=0, parent=0x40280000, count=5, idle_count=7):
    """The pigeon, its motions, the tuning tables and the globals."""
    base = {0x38: fbits(1.5), 0x3C: fbits(-2.25), 0x40: fbits(8.0), 0x60: 0x4321, 0xA8: MODEL, 0xAC: IDLE, 0xB0: PATH}
    base.update(cells or {})
    return [(OBJ, blob(0x400, base)), (ARCHIVE, blob(0x40, seed=0x77)), (PATH, blob(0x40, {4: count}, seed=0x66)),
            (IDLE, blob(0x40, {4: idle_count}, seed=0x55)), image(read, TABLES, TABLES_SIZE),
            (G_BIRDS, blob(G_BIRDS_SIZE, birds or {}, seed=0x5A)), (G_DEBUG, dword(debug)), (G_PARENT, dword(parent))]


def birds_cells(**cells):
    """The globals block cells by address."""
    return {int(a, 16) - G_BIRDS: v for a, v in cells.items()}


# The lifecycle: release, factory, constructor, loader.

def lifecycle_vectors(read):
    """0x00655604, 0x00655624, 0x006556A0 and 0x0065600C."""
    vectors = []
    for archive in (ARCHIVE, 0):
        regions = pigeon_regions(read, birds=birds_cells(**{"A8F710": archive}))
        vectors.append(run(read, 0x00655604, 30, regions, [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    rng = random.Random(0x655)

    def construct_stubs(alloc, event, ahead, rand, models, motions, step, diff, angles, found):
        return [Stub(0x005CABA4, args=1, ret=[alloc]), Stub(0x00653C74, regs=("ecx",), args=2, pop=8),
                Stub(0x00670FB8, ret=[event]), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=models),
                Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=motions), Stub(0x008587A5, ret=[rand])] + pose_stubs(angles, found)

    # (alloc, variant, flag, count, event, archive, rand, models, motions)
    cases = [(OBJ, 0, 1, 1, 5, ARCHIVE, 0, [MODEL], [IDLE, PATH]), (OBJ, 1, 0, 2, 3, ARCHIVE, 32767, [MODEL + 4], [IDLE, PATH]),
             (OBJ, 2, 0, 1, 9, ARCHIVE, 16384, [MODEL + 8], [IDLE, PATH]), (OBJ, -3, 0, 0, 0, ARCHIVE, 1, [MODEL], [IDLE, PATH]),
             (OBJ, 7, -1, 5, 10, 0, 100, [MODEL], [IDLE, PATH]), (0, 0, 0, 0, 0, ARCHIVE, 0, [MODEL], [IDLE, PATH]),
             (OBJ, 1, 1, 3, 4, ARCHIVE, 0x7FFFFFFF, [MODEL], [IDLE, PATH]), (OBJ, 0, 0, 1, 10, ARCHIVE, 0xFFFFFFFF, [MODEL], [IDLE, PATH])]
    for k, (alloc, variant, flag, count, event, archive, rand, models, motions) in enumerate(cases):
        cells = {0x84: variant, 0x88: count, 0x8C: flag, 0xA0: 0x1111, 0x90: 0x55555555}
        poses, points = [triple(rng)], [triple(rng), triple(rng)]
        regions = pigeon_regions(read, cells, birds_cells(**{"A8F710": archive}), parent=0x40280000 + k)
        stubs = construct_stubs(alloc, event, 0, rand, models, motions, 0, 0, (0x1000 + k, 0x2000 + k), (k & 1,))
        vectors.append(run(read, 0x00655624, 123, regions, stubs, poses, points, (0x1000 + k, 0x2000 + k), stack=[0x7000 + k]))
        if alloc:
            vectors.append(run(read, 0x006556A0, 330, regions, stubs[1:], poses, points, (0x1000 + k, 0x2000 + k), ecx=OBJ,
                               stack=[0x40280000 + k, 0x7000 + k]))
    for alloc, textures in ((ARCHIVE, TEXTURES), (0, 0), (ARCHIVE, 0)):
        regions = pigeon_regions(read, birds=birds_cells(**{"A8F70C": 0x99999999, "A8F710": 0x88888888}))
        vectors.append(run(read, 0x0065600C, 148, regions, [Stub(0x008581C5, args=1, ret=[alloc]),
                                                              Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x00671000, ret=[textures])]))
    write("00655604_pigeon_lifecycle.json", vectors)


# The state flags, the lobby event and the fade.

def state_vectors(read):
    """0x006557EC, 0x00655A90 and 0x006559D0."""
    vectors = []
    for flag in (5, 1, 0, -1):
        for count in (0, -2, 1, 2, 9):
            target = 0 if count <= 0 else 5 if flag > 0 else 3 if count > 1 else 0xA
            for event in (target, target ^ 0x10):
                cells = {0x8C: flag, 0x88: count, 0x98: 0x7777, 0xA0: 0x1234, 0xA4: 0x4321}
                vectors.append(run(read, 0x006557EC, 146, pigeon_regions(read, cells), [Stub(0x00670FB8, ret=[event])], ecx=OBJ))
    for event in (3, 9, 0, 5, 0xFFFFFFFF, 12):
        vectors.append(run(read, 0x00655A90, 22, pigeon_regions(read), [Stub(0x00670FB8, ret=[event])], ecx=OBJ))
    nan, inf = 0x7FC00000, 0x7F800000
    for state in (0, 3, 4, 0xFFFFFFFF):
        for event in (5, 3):
            cells = {0x98: state, 0x9C: fbits(0.5), 0xA4: 5}
            vectors.append(run(read, 0x006559D0, 190, pigeon_regions(read, cells), [Stub(0x00670FB8, ret=[event])], ecx=OBJ))
    for state, scales in ((1, [0.0, 0.05, 0.1, 0.15, 0.5, 1.5, -0.25]), (2, [0.0, 0.5, 0.85, 0.9, 0.95, 1.0, 1.5, -1.0])):
        for scale in [fbits(s) for s in scales] + [nan, inf]:
            cells = {0x98: state, 0x9C: scale, 0xA4: 5}
            vectors.append(run(read, 0x006559D0, 190, pigeon_regions(read, cells), [Stub(0x00670FB8, ret=[5])], ecx=OBJ))
    write("006557EC_pigeon_state.json", vectors)


# The path following and the update.

def path_vectors(read):
    """0x00655AA8 (every roll branch) and 0x00655880."""
    vectors = []
    rng = random.Random(0x6555AA)
    rolls = [(0x31, -0x80, 0), (0x100, 0, 0x1F00), (0x7FFF, 0x10, -0x1FF0), (0x31, 0x70, -0x2000), (0x100, -0x1F0, -0x1F80), (0x31, -0x10, 5),
             (-0x31, 0x80, 0), (-0x100, 0, -0x1F00), (-0x7FFF, -0x10, 0x1FF0), (-0x31, -0x70, 0x2000), (-0x100, 0x1F0, 0x1F80), (-0x31, 0x10, 5),
             (0, 0x40, 0x300), (0x30, 0, 0x100), (-0x30, 0x10, 0x101), (5, -0x40, 0x50), (-5, 0x40, 0), (0, 0, -0x50), (0, 0x10, -0x100), (0, 0, -0x101),
             (0, 0, -0x300), (0, 0, -0xFF)]
    for k, (diff, speed, roll) in enumerate(rolls):
        for variant in ((0, 2) if k < 8 else (1,)):
            cells = {0xB4: fbits(1.25 * k), 0xD8: variant, 0xCC: 0x1111 + k, 0xC8: 0x2222 + k, 0xD0: roll, 0xD4: speed}
            stubs = pose_stubs((0x4000 + k, 0x5000 + k), (k % 2,)) + [Stub(0x007A8C74, args=3, ret=[0x6000 + k, 0x6100 + k]),
                                                                       Stub(0x007A900C, args=2, ret=[diff])]
            vectors.append(run(read, 0x00655AA8, 578, pigeon_regions(read, cells), stubs, [], [triple(rng), triple(rng, -9.0, 9.0)],
                               (0x4000 + k, 0x5000 + k), ecx=OBJ))
    # The point deltas that give the signs of the heading.
    for dx, dz in ((1.0, 1.0), (-1.0, 1.0), (1.0, -1.0), (-1.0, -1.0), (0.0, 5.0), (5.0, 0.0), (0.0, 0.0), (-0.0, -3.0), (1e-3, 7e4)):
        first = [fbits(10.0), fbits(2.0), fbits(-7.5)]
        second = [fbits(10.0 + dx), fbits(3.0), fbits(-7.5 + dz)]
        stubs = pose_stubs((0x100, 0x200), (1,)) + [Stub(0x007A8C74, args=3, ret=[0x6000]), Stub(0x007A900C, args=2, ret=[0])]
        vectors.append(run(read, 0x00655AA8, 578, pigeon_regions(read, {0xB4: fbits(0.1), 0xD8: 0}), stubs, [], [first, second], (0x100, 0x200), ecx=OBJ))
    for k, (timer, rand, found, diff, fade) in enumerate([(5, 0, 1, 0, 3), (1, 7, 0, 0x40, 3), (0, 123, 1, -0x40, 3), (0, 32767, 0, 0, 3), (-1, 0, 1, 0, 3),
                                                          (0x80000000, 5, 1, 0, 3), (0, 1000, 1, 0, 0), (1, 1000, 1, 0, 1), (0, 16384, 1, 0, 2), (3, 0, 1, 0, 3)]):
        cells = {0xDC: timer, 0xB4: fbits(2.5 + k), 0xB8: fbits(0.5 * k), 0xD8: k % 3, 0x98: fade, 0x9C: fbits(0.5)}
        for idle_count, walk in ((7, fbits(1.0 * k)), (1, fbits(3.0)), (0, fbits(1.0))) if k < 3 else ((5, fbits(1.5 * k)),):
            cells[0xB8] = walk
            stubs = [Stub(0x00670FB8, ret=[5])] + pose_stubs((0x4000 + k, 0x5000 + k), (found,)) + [
                Stub(0x007A8C74, args=3, ret=[0x6000 + k, 0x6100 + k]), Stub(0x007A900C, args=2, ret=[diff]), Stub(0x00830CD8, regs=("ecx",)),
                Stub(0x008316B4, regs=("ecx", "edx"), deref=[("edx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
                Stub(0x00830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)]), Stub(0x008587A5, ret=[rand])]
            vectors.append(run(read, 0x00655880, 333, pigeon_regions(read, cells, idle_count=idle_count), stubs, [], [triple(rng), triple(rng, -9, 9)],
                               (0x4000 + k, 0x5000 + k), ecx=OBJ))
    write("00655880_pigeon_update.json", vectors)


# The draw.

def draw_vectors(read):
    """0x00655CEC: the normal draw and the debug path."""
    vectors = []
    rng = random.Random(0x655CEC)

    def stubs(paused):
        return [Stub(0x004F7C84, ret=[paused]), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
                Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00830C04, regs=("ecx", "edx")), Stub(0x0082FA0C, regs=("ecx",), args=3, pop=12),
                Stub(0x0083046C, args=3), Stub(0x0082DA80), Stub(0x008304C8, regs=("ecx",), args=1, pop=4),
                SplicedStub(0x0082FACC, point_through_edx(POSES), regs=("ecx",), args=3, pop=12),
                Stub(0x0061CDB0, args=4, deref=[(0, 12), (1, 12)])]

    for fade, textures, paused, debug in ((0, TEXTURES, 0, 0), (1, TEXTURES, 0, 0), (2, TEXTURES, 2, 5), (3, TEXTURES, 0, 0), (3, 0, 0, 0), (1, 0, 1, 7),
                                          (0, TEXTURES, 1, 3), (0xFFFFFFFF, TEXTURES, 0xFFFFFFFF, 0)):
        cells = {0x98: fade, 0x9C: fbits(0.75), 0xBC: fbits(1.0), 0xC0: fbits(2.0), 0xC4: fbits(3.0), 0xC8: 0x1111, 0xD0: 0x2222, 0xB8: fbits(3.5)}
        regions = pigeon_regions(read, cells, birds_cells(**{"A8F70C": textures}), debug=debug)
        vectors.append(run(read, 0x00655CEC, 476, regions, stubs(paused), [], None, ecx=OBJ))
    for count, fade, textures in ((1, 1, TEXTURES), (2, 3, TEXTURES), (3, 0, TEXTURES), (5, 2, 0), (2, 0, 0)):
        poses = [triple(rng) for _ in range(2 * count + 2)]
        cells = {0x98: fade, 0x9C: fbits(0.25), 0xB8: fbits(1.5)}
        regions = pigeon_regions(read, cells, birds_cells(**{"A8F70C": textures}), debug=0, count=count)
        vectors.append(run(read, 0x00655CEC, 476, regions, stubs(1), poses, None, ecx=OBJ))
    write("00655CEC_pigeon_draw.json", vectors)


# The pose set-ups.

def pose_vectors(read):
    """0x00655EC8, 0x006560A0 and 0x00656280, and the two loaders in the flight set-up fixture."""
    rng = random.Random(0x655EC8)
    pigeon = []
    for k, (variant, count, found, angles) in enumerate([(0, 7, 1, (0x1234, 0x2345)), (1, 1, 0, (0, 0)), (2, 0, 1, (0xFFFF, 0x8000)), (0, 2, 1, (0x12345678, 1)),
                                                         (1, 0xFFFFFFFF, 0, (5, 6)), (2, 100, 1, (0xFFFF8000, 7)), (0, 1, 1, (3, 4))]):
        cells = {0xC8: 0x1111, 0xCC: 0x2222, 0xD0: 0x3333, 0xD4: 0x4444, 0xD8: variant}
        points = [[fbits(5.0), fbits(1.0), fbits(2.0)], triple(rng)] if k % 2 else [triple(rng), triple(rng)]
        pigeon.append(run(read, 0x00655EC8, 323, pigeon_regions(read, cells, count=count), pose_stubs(angles, (found,)), [triple(rng)], points, angles, ecx=OBJ))
    for dx, dz in ((1.0, 1.0), (-2.0, 3.0), (3.0, -4.0), (-5.0, -6.0), (0.0, 0.0)):
        points = [[fbits(1.0), fbits(2.0), fbits(3.0)], [fbits(1.0 + dx), fbits(0.5), fbits(3.0 + dz)]]
        pigeon.append(run(read, 0x00655EC8, 323, pigeon_regions(read, {0xD8: 1}), pose_stubs((9, 9), (1,)), [triple(rng)], points, (9, 9), ecx=OBJ))
    write("00655EC8_pigeon_pose.json", pigeon)

    flights = []
    for entry in (0x006560A0, 0x00656280):
        for k, (variant, count, found, angles) in enumerate([(0, 7, 1, (0x1234, 0x2345)), (1, 1, 0, (0, 0)), (2, 0, 1, (0xFFFF, 0x8000)), (1, 4, 1, (77, 78)),
                                                             (0, 0xFFFFFFFF, 0, (5, 6))]):
            cells = {0x98: MODEL, 0xA0: PATH, 0xAC: 0x1111, 0xB0: 0x2222, 0xB4: 0x3333, 0xB8: 0x4444, 0xBC: 0x5555, 0xC0: 0x6666, 0xC4: 0x7777, 0xC8: variant}
            regions = pigeon_regions(read, cells, count=count)
            points = [triple(rng), triple(rng)]
            flights.append(run(read, entry, 323, regions, pose_stubs(angles, (found,)), [triple(rng)], points, angles, ecx=OBJ))
    for ident, size, archive_global, texture_global, name, record in ((0x006561E4, 154, 0xA8F718, 0xA8F714, 0x937908, 0x9C7A70),
                                                                     (0x006563C4, 154, 0xA8F720, 0xA8F71C, 0x9378F4, 0x9C7A44)):
        for alloc, textures in ((ARCHIVE, TEXTURES), (0, 0x40350000), (ARCHIVE, 0)):
            regions = pigeon_regions(read, birds=birds_cells(**{"A8F718": 0x88888888, "A8F714": 0x99999999, "A8F720": 0x88888889, "A8F71C": 0x9999999A}))
            flights.append(run(read, ident, size, regions, [Stub(0x008581C5, args=1, ret=[alloc]), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
                                                            Stub(0x008009DC, args=1, ret=[textures])]))
    write("006560A0_flight_setup.json", flights)


def generate(read):
    """Write every fixture of the batch."""
    lifecycle_vectors(read)
    state_vectors(read)
    path_vectors(read)
    draw_vectors(read)
    pose_vectors(read)
