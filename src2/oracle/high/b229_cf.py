"""Batch 229, tag cf: 0x0066C458..0x0066D458, the player flag zone objects, their archive loader and their track functions.

The indexed zone (vtable 0x00B35440, its factory in the gap at 0x0066C4B4 with the tails at 0x0066C610 and 0x0066C6A8), the flag zone (0x00B354A0), the label, track and plain zone
variants (0x00B35540, 0x00B35740 and 0x00B356E0), the archive globals at 0x00A8FCEC..0x00A8FD14 and the track globals at 0x00A8FD24..0x00A8FD5C. Every callee outside the range
is a logging stub; the functions inside the range run for real.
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
NEW = 0x40210000
MODEL = 0x40220000
CHILD = 0x40230000
ZONE = 0x40240000
REC = 0x40250000
CAM = 0x40260000
PLAYERS = [0x40300000 + 0x10000 * k for k in range(4)]
MOTION1 = 0x40400000
MOTION2 = 0x40410000
TRACK = 0x40500000
ARCH = 0x40600000
VTABLE = 0x40700000
RESULT = 0x40800000
SLOT_BASE = 0x00700000
GATE = SLOT_BASE + 0x10 * 0x24
DELETE_SLOT = SLOT_BASE

PLAYER_TABLE = 0xA94254
PLAYER_AREA = 0xAAFCA0
CAMERA_GLOBAL = 0xA48A54
PARENT_GLOBAL = 0xACA350
ARCHIVE_GLOBALS = 0xA8FCEC
ARCHIVE_GLOBAL = 0xA8FD14
TRACK_GLOBALS = 0xA8FD24
TRACK_GLOBALS_SIZE = 0x3C


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def fv(value):
    """The bits of a float, or the value itself when it is already a bit pattern."""
    return value if isinstance(value, int) else fb(value)


def blob(size, cells=None, seed=0xEE, base=0):
    """A region body of size bytes (seed filled); cells maps an offset (or address - base) to a dword or ("h", v) word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        offset -= base
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def vtable_region():
    """A vtable whose slots hold the slot stub addresses."""
    return (VTABLE, blob(0x80, {offset: SLOT_BASE + 0x10 * offset for offset in range(0, 0x80, 4)}, 0))


def zone_stubs(rets, extra):
    """Every callee of the zone objects; rets maps a callee to its successive return values (recorded in the vector as call_XXXXXXXX)."""

    def r(ident, **kwargs):
        values = rets.get(ident)
        if values is None:
            return Stub(ident, **kwargs)
        values = [v & 0xFFFFFFFF for v in values]
        extra["call_%08X" % ident] = values
        return Stub(ident, ret=values, **kwargs)

    return [
        r(0x807AC0), r(0x807DE4), r(0x6DC358), r(0x7A61A4), r(0x80C340),
        Stub(0x61CDB0, args=3),
        Stub(0x66982C, regs=("ecx",), args=2, pop=8),
        Stub(0x66873C, regs=("ecx",)), Stub(0x6698E0, regs=("ecx",)), Stub(0x669BD8, regs=("ecx",)),
        Stub(0x7B4D98, args=1), r(0x7B4D18, args=1),
        r(0x5CABA4, args=1), Stub(0x5C2F74, args=1), r(0x8581C5, args=1),
        Stub(0x640FB4, regs=("ecx",), args=2, pop=8, deref=[(0, 12)]),
        r(GATE, regs=("ecx",), args=2, pop=8),
        Stub(DELETE_SLOT, regs=("ecx",), args=1, pop=4),
        r(0x78EA50, args=2, st0=True, deref=[(0, 12), (1, 12)]),
        r(0x68BFA0, regs=("ecx",)), Stub(0x688BC0, regs=("ecx",)), Stub(0x688BAC, regs=("ecx",)),
        r(0x816EEC, args=1),
        Stub(0x82D7B0), Stub(0x82DA80), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
        Stub(0x829CC8, regs=("ecx",)), Stub(0x835068), Stub(0x835078), Stub(0x835090, regs=("ecx",)),
        Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x835574, regs=("ecx", "edx"), args=1, pop=4),
        Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), r(0x5B8610, regs=("ecx",), args=1, pop=4),
        r(0x5B8624, regs=("ecx",), args=1, pop=4), r(0x5B8638, regs=("ecx",), args=1, pop=4),
        Stub(0x5B90D0, regs=("ecx",)), Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
        r(0x81A588, args=2), r(0x66D458), Stub(0x66D490), Stub(0x66D4A8), Stub(0x66D4B4),
        Stub(0x835F78, regs=("ecx",)), Stub(0x83603C),
    ]


def run(read, entry, size, regions, rets=None, ecx=0, stack=(), patches=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    notes = dict(extra)
    stubs = zone_stubs(rets or {}, notes)
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=list(stack), registers=dict(FPU), patches=patches, **notes)


# The indexed zone, the flag zone and their factories.

def object_regions(read, cells=None, size=0x200):
    """The zone object with the given cells, its vtable and the constants."""
    base = {0: VTABLE}
    base.update(cells or {})
    return [(OBJ, blob(size, base)), vtable_region()]


def indexed_zone_vectors(read):
    """0x0066C458, 0x0066C838 and 0x0066CBC8: the id/index selection and the debug prints."""
    vectors = []
    ids = (0xFFFFFFFF, 0, 0x7F, 0xFF, 0x100, 0x80000000, 0x7FFFFFFF)
    for area in (0, 5):
        for ident in ids:
            vectors.append(run(read, 0x66C458, 91, object_regions(read, {0x88: ident, 0x1D0: 0x11223344}), {0x807AC0: [area]}, ecx=OBJ))
    for area in (0, 5):
        for ident in ids:
            vectors.append(run(read, 0x66C838, 97, object_regions(read, {0x88: ident, 0xF4: 0x55, 0xF8: 0x66}), {0x807AC0: [area]}, ecx=OBJ))
    for area in (0, 5):
        for ident in (0xFFFFFFFF, 0x20, 0x100):
            vectors.append(run(read, 0x66CBC8, 63, object_regions(read, {0x88: ident, 0xF4: 0x55, 0xF8: 0x66}), {0x807AC0: [area]}, ecx=OBJ))
    return vectors


def resource_copy_vectors(read):
    """0x0066C89C and 0x0066C920."""
    vectors = []
    for variant in (0, 1):
        cells = {ARCHIVE_GLOBALS + 0xC + 4 * k: 0x40AA0000 + (0x100 if variant else 0) + k for k in range(7)}
        regions = [(ARCHIVE_GLOBALS, blob(0x30, cells, 0x5A, ARCHIVE_GLOBALS)), (OBJ, blob(0x200, {0xFC: 0x77777777, 0x100: 0x88888888}))]
        vectors.append(run(read, 0x66C89C, 99, regions, ecx=OBJ))
    for found in (ZONE, 0):
        for word2, word4 in ((0x1234, 0x5678), (0xFFFF, 0), (0, 0xFFFF)):
            regions = [(REC, blob(0x10, {0: word2 << 16 | 0xAAAA, 4: word4 | 0xBBBB0000})), (ZONE, blob(0x100, {0xE0: 0x77777777}))]
            vectors.append(run(read, 0x66C920, 33, regions, {0x7B4D18: [found]}, stack=[REC]))
    return vectors


def flag_update_vectors(read):
    """0x0066C944."""
    vectors = []
    constants = [image(read, 0x939BF0, 4), image(read, 0x939BC0, 8)]

    def update(players, flag_index=-1, state=0, active=1, frame=0.0, step=4.0, radius=20.0, counts=(10, 3)):
        """players: per slot None (empty) or (state word, area matches, distance bits, flaggable, slot flag before)."""
        cells = {0x38: fb(1.0), 0x3C: fb(2.0), 0x40: fb(3.0), 0xAC: fv(radius), 0xE4: MOTION1, 0xE8: MOTION2, 0xF4: state, 0xF8: flag_index & 0xFFFFFFFF,
                 0xFC: fv(frame), 0x100: fv(step), 0xC8: 0, 0xCC: 0, 0xD0: 0, 0xD4: 0}
        table, distances, flaggable, regions = [0, 0, 0, 0], [], [], []
        for slot, player in enumerate(players):
            if player is None:
                continue
            word, area_matches, distance, can_flag, before = player
            base = PLAYERS[slot]
            table[slot] = base
            cells[0xC8 + 4 * slot] = before
            regions.append((base + 0x32C, blob(4, {0: word})))
            regions.append((base + 0x38, blob(12, {0: fb(5.0), 4: fb(6.0), 8: fb(7.0)})))
            regions.append((base + 0x3F0, dword(0x1234 if area_matches else 0x4321)))
            if word == 1 and area_matches:
                distances.append(distance)
                flaggable.append(can_flag)
        regions += [(OBJ, blob(0x200, cells)), (PLAYER_TABLE, b"".join(dword(v) for v in table)), (PLAYER_AREA, dword(0x1234)),
                    (MOTION1, blob(0x10, {4: counts[0]})), (MOTION2, blob(0x10, {4: counts[1]}))] + constants
        rets = {0x78EA50: distances or [0], 0x68BFA0: flaggable or [0], 0x816EEC: [active]}
        vectors.append(run(read, 0x66C944, 407, regions, rets, ecx=OBJ))

    near, far = fb(100.0), fb(10000.0)
    for can_flag in (0, 1):
        for before in (0, 1):
            update([(1, True, near, can_flag, before), None, None, None])
            update([(1, True, far, can_flag, before), None, None, None])
    update([(1, True, near, 1, 0), (1, True, far, 1, 1), (1, True, near, 0, 0), (1, True, far, 0, 1)])
    update([(1, True, far, 0, 5), (1, True, near, 1, 0), None, (1, True, far, 0, 0)])
    update([(0, True, near, 1, 0), (2, True, near, 1, 0), (0xFFFF, True, near, 1, 0), (1, False, near, 1, 0)])
    update([None, (1, True, fb(625.0), 1, 0), (1, True, fb(625.0), 0, 1), (1, True, fb(624.0), 1, 0)])
    update([(1, True, NAN, 1, 0), (1, True, NAN, 0, 1), (1, True, fb(0.0), 1, 0), (1, True, fb(-1.0), 0, 1)], radius=-25.0)
    update([(1, True, near, 1, 0), None, None, None], radius=NAN)
    update([(1, True, far, 1, 0), None, None, None], radius=1.0e20)
    for flag_index, active in ((-1, 0), (0, 0), (0, 1), (5, 0x101), (5, 0x100), (0x12345, 1), (0x7FFFFFFF, 2), (-2, 1)):
        for state in (0, 1, 2, 0xFFFFFFFF):
            update([None, None, None, None], flag_index, state, active, frame=1.0, step=2.5)
    for state in (0, 1):
        for frame, step in ((0.0, 4.0), (5.0, 4.0), (6.0, 4.0), (8.5, 0.5), (-3.0, 1.0), (NAN, 1.0), (1.0, NAN), (1.0e30, 1.0e30), (0.0, 0.0)):
            for counts in ((10, 3), (0, 0), (1, 1), (0x80000001, 0x7FFFFFFF), (0xFFFFFFFF, 0x80000000)):
                if (frame, step) in ((0.0, 4.0), (5.0, 4.0), (6.0, 4.0)) or counts == (10, 3):
                    update([None, None, None, None], -1, state, 0, frame=frame, step=step, counts=counts)
    return vectors


def flag_draw_vectors(read):
    """0x0066CADC."""
    vectors = []
    for kind in (0xE, 0x0, 0xD):
        for state in (0, 1, 2, 0xFFFFFFFF):
            if kind == 0xE:
                gates = [0]
                distances = (fb(100.0), fb(160000.0), fb(160001.0), fb(0.0), NAN, fb(-5.0))
            else:
                gates = [0, 1]
                distances = (0,)
            for gate in gates:
                for distance in distances:
                    if state not in (0, 1) and distance not in (0, fb(100.0)):
                        continue
                    cells = {0xC0: kind, 0x38: fb(1.5), 0x3C: fb(2.5), 0x40: fb(3.5), 0x60: 0x1234, 0xD8: 0xD8D8D8D8, 0xDC: 0xDCDCDCDC, 0xE0: 0xE0E0E0E0, 0xE4: 0xE4E4E4E4,
                             0xE8: 0xE8E8E8E8, 0xEC: 0xECECECEC, 0xF0: 0xF0F0F0F0, 0xF4: state, 0xFC: fb(3.25)}
                    regions = object_regions(read, cells) + [(CAMERA_GLOBAL, dword(CAM)), (CAM, blob(0x200, {0x178: fb(10.0), 0x17C: fb(11.0), 0x180: fb(12.0)})),
                                                             image(read, 0x939BE0, 4)]
                    rets = {0x78EA50: [distance], GATE: [gate]}
                    vectors.append(run(read, 0x66CADC, 233, regions, rets, ecx=OBJ))
    return vectors


def factory_vectors(read):
    """0x0066C6CC and 0x0066C4B4."""
    vectors = []
    constants = [image(read, 0x9C9610, 0x20), (PARENT_GLOBAL, dword(0x40AC0000)), (ARCHIVE_GLOBALS, blob(0x30, {ARCHIVE_GLOBALS + 0xC + 4 * k: 0x40AA0000 + k for k in range(7)}, 0x5A, ARCHIVE_GLOBALS))]
    for alloc in (NEW, 0):
        for build in (0, 1):
            for model in (MODEL, 0):
                if build == 0 and model == 0 and alloc == 0:
                    continue
                for area, ident in ((0, 3), (4, 0x20), (4, 0x200)):
                    if alloc == 0 and (area, ident) != (0, 3):
                        continue
                    if model == 0 and (area, ident) != (4, 0x20):
                        continue
                    regions = [(NEW, blob(0x200, {0x88: ident})), (MODEL, blob(0x100)), vtable_region()] + constants
                    rets = {0x6DC358: [build], 0x807AC0: [area], 0x5CABA4: [alloc], 0x8581C5: [model], 0x80C340: [0xC0C0C0C0]}
                    vectors.append(run(read, 0x66C6CC, 361, regions, rets, stack=[0x40AD0001]))
    # 0x0066C4B4: the build mode and the scene state pick the flag zone or the indexed zone.
    for builds, scene, alloc, area, ident, child in (
            ([0, 0, 0], 10, NEW, 4, 0x20, 0), ([0, 0, 1], 10, NEW, 4, 0x20, 0), ([0, 1, 1], 5, NEW, 4, 0x20, 0), ([1, 1, 0], 5, NEW, 4, 0x20, 0),
            ([1, 1, 1], 5, NEW, 0, 0x20, 0), ([2, 0, 0], 5, NEW, 4, 0x20, 0), ([2, 1, 1], 5, NEW, 4, 0x20, 0), ([0, 0], 5, NEW, 4, 0x20, CHILD),
            ([0, 0], 5, NEW, 0, 0x20, CHILD), ([0, 0], 5, NEW, 4, 0xFFFFFFFF, CHILD), ([0, 0], 5, NEW, 4, 0x100, 0), ([0, 0], 5, NEW, 4, 0xFF, CHILD),
            ([0, 0], 5, NEW, 4, 0, 0), ([0, 0], 5, 0, 4, 0x20, 0), ([3, 0], 0xA, 0, 4, 0x20, 0)):
        regions = [(NEW, blob(0x200, {0x88: ident, 0xB4: child, 0xE0: 0x77777777, 0x1A8: 0x11111111, 0x1B4: 0x22222222})), (MODEL, blob(0x100)), (CHILD, blob(0x10, {8: 0x12340000})),
                   vtable_region()] + constants
        rets = {0x6DC358: builds, 0x7A61A4: [scene], 0x807AC0: [area], 0x5CABA4: [alloc], 0x8581C5: [MODEL], 0x80C340: [0xC0C0C0C0]}
        vectors.append(run(read, 0x66C4B4, 536, regions, rets, stack=[0x40AD0002]))
    return vectors


def zone_objects(read):
    """The first fixture: the indexed zone, the flag zone and the factories."""
    vectors = indexed_zone_vectors(read) + resource_copy_vectors(read) + flag_update_vectors(read) + flag_draw_vectors(read) + factory_vectors(read)
    write("0066C458_player_flag_zone_objects.json", vectors)
    return len(vectors)


# The archive globals.

def archive_vectors(read):
    """0x0066C900, 0x0066CC08 and 0x0066CC28."""
    vectors = []
    for archive in (0, ARCH):
        vectors.append(run(read, 0x66C900, 30, [(ARCHIVE_GLOBAL, dword(archive))]))
    vectors.append(run(read, 0x66CC08, 31, [(ARCHIVE_GLOBALS, blob(0x10, {}, 0x5A))]))
    models, motions, textures = [0x40E00001, 0x40E00002, 0x40E00003], [0x40F00001, 0x40F00002], [0x40D00001, 0x40D00002]
    for area, special, alloc in ((7, 0, ARCH), (8, 0, ARCH), (9, 5, ARCH), (10, 0, 0), (11, 0, ARCH), (11, 1, ARCH), (11, 1, 0), (0x1B, 0, ARCH), (0x1C, 0, ARCH), (0x1D, 0, ARCH),
                                 (0x1E, 0, 0), (0, 0, ARCH), (0xFFFFFFFF, 0, ARCH), (0x80000008, 0, ARCH)):
        rets = {0x807AC0: [area], 0x807DE4: [special], 0x8581C5: [alloc], 0x5B8610: models, 0x5B8638: motions, 0x5B8624: textures}
        vectors.append(run(read, 0x66CC28, 776, [(ARCHIVE_GLOBALS, blob(0x30, {}, 0x5A))], rets))
    write("0066C900_player_flag_zone_archive.json", vectors)
    return len(vectors)


# The label, track and plain zone variants.

def variant_vectors(read):
    """0x0066CF30..0x0066D0D0."""
    vectors = []
    cells = {0x38: fb(1.5), 0x3C: fb(2.5), 0x40: fb(3.5), 0x84: 0x84848484, 0xC0: 0xC0C0C0C0}
    for entry, size in ((0x66CF54, 77), (0x66D05C, 77), (0x66D0D0, 77)):
        vectors.append(run(read, entry, size, object_regions(read, cells), ecx=OBJ))
    for entry in (0x66CF30, 0x66D038, 0x66D0AC):
        for flags in (0, 1, 2, 3, 0x100, 0x101, 0xFFFFFFFF):
            vectors.append(run(read, entry, 33, object_regions(read, cells), ecx=OBJ, stack=[flags]))
    for first, second in ((0x40B00001, 0x40B00002), (0, 0xFFFFFFFF)):
        regions = [(OBJ, blob(0x100)), image(read, 0x9C9620, 0x10)]
        vectors.append(run(read, 0x66CFA4, 49, regions, ecx=OBJ, stack=[first, second]))
    vectors.append(run(read, 0x66CFD8, 6, object_regions(read, cells), ecx=OBJ))
    for gate in (0, 1):
        for radius in (fb(20.0), 0, fb(-3.5), NAN, fb(1.0e38), fb(0.1)):
            regions = object_regions(read, {**cells, 0xAC: radius}) + [image(read, 0x939DA4, 4)]
            vectors.append(run(read, 0x66CFE0, 67, regions, {GATE: [gate]}, ecx=OBJ))
        regions = object_regions(read, cells) + [image(read, 0x939DA4, 4)]
        vectors.append(run(read, 0x66D024, 19, regions, {GATE: [gate]}, ecx=OBJ))
    write("0066CF30_player_flag_zone_variants.json", vectors)
    return len(vectors)


# The track globals and the track functions.

def track_regions(globals_cells=None, count=10, with_motion=True):
    """The track globals, the track object, the archive and the motion."""
    cells = {TRACK_GLOBALS: TRACK, TRACK_GLOBALS + 0x34: MOTION1, TRACK_GLOBALS + 0x38: ARCH, TRACK_GLOBALS + 0x30: 0x40C00001, TRACK_GLOBALS + 0x2C: 0x40A00006,
             TRACK_GLOBALS + 0x18: 0x40A00001, TRACK_GLOBALS + 0x1C: 0x40A00002, TRACK_GLOBALS + 0x20: 0x40A00003, TRACK_GLOBALS + 0x24: 0x40A00004,
             TRACK_GLOBALS + 0x28: 0x40A00005}
    cells.update(globals_cells or {})
    regions = [(TRACK_GLOBALS, blob(TRACK_GLOBALS_SIZE, cells, 0x5A, TRACK_GLOBALS)), (TRACK, blob(0x20, {0: VTABLE})), vtable_region()]
    if with_motion:
        regions.append((MOTION1, blob(0x10, {4: count})))
    return regions


def track_vectors(read):
    """0x0066D120..0x0066D2D8."""
    vectors = []
    for track in (TRACK, 0):
        for archive in (ARCH, 0):
            regions = track_regions({TRACK_GLOBALS: track, TRACK_GLOBALS + 0x38: archive})
            vectors.append(run(read, 0x66D120, 100, regions))
    for mode in (0, 1, 2, 0xFFFFFFFF):
        for first, second in ((-1, -1), (0, 0), (7, 9), (0x12345, 0xFFFF0003), (0x80000000, 0x7FFFFFFF)):
            regions = track_regions({TRACK_GLOBALS + 0xC: first & 0xFFFFFFFF, TRACK_GLOBALS + 8: second & 0xFFFFFFFF})
            vectors.append(run(read, 0x66D184, 137, regions, stack=[mode]))
    for index in (0, 1, 0x7FFFFFFF):
        vectors.append(run(read, 0x66D210, 33, track_regions(), {0x5B8610: [0x40E00001]}, stack=[index]))
    for index, frame in ((1, 0), (0, 5), (3, -7), (1, 0x7FFFFFFF), (2, 0x80000000), (1, 16777217), (1, -16777219), (0, 123456789)):
        vectors.append(run(read, 0x66D234, 61, track_regions(), {0x5B8610: [0x40E00002]}, stack=[index, frame & 0xFFFFFFFF]))
    patch = [(0x66D28A, b"\xdd\x1d" + dword(RESULT) + b"\xc3")]
    for count in (0, 1, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x80000001):
        regions = track_regions(count=count) + [image(read, 0x939DC8, 8), (RESULT, bytes(8))]
        vectors.append(run(read, 0x66D274, 23, regions, patches=patch))
    constants = [image(read, 0x939DC0, 8), image(read, 0x939DF8, 4)]
    for count in (10, 0, 1, 2, 0x80000001, 0xFFFFFFFF, 0x7FFFFFFF):
        for frame in (0.0, 5.0, 6.0, 9.0, -4.0, NAN, 1.0e30):
            if count != 10 and frame not in (0.0, 5.0, 6.0):
                continue
            regions = track_regions(count=count) + constants + [(OBJ, blob(0x200, {0xC8: fv(frame)}))]
            vectors.append(run(read, 0x66D28C, 75, regions, ecx=OBJ))
    return vectors


def track_draw_vectors(read):
    """0x0066D2D8."""
    vectors = []

    def draw(gate=1, restarted=0, mode=0, first=3, second=9, frame=3.75):
        cells = {0x38: fb(1.5), 0x3C: fb(2.5), 0x40: fb(3.5), 0x60: 0x1234, 0x8C: mode, 0xC8: fv(frame)}
        regions = track_regions({TRACK_GLOBALS + 0xC: first & 0xFFFFFFFF, TRACK_GLOBALS + 8: second & 0xFFFFFFFF}) + object_regions(read, cells)
        rets = {GATE: [gate], 0x66D458: [restarted], 0x5B8610: [0x40E00001, 0x40E00002]}
        vectors.append(run(read, 0x66D2D8, 382, regions, rets, ecx=OBJ))

    draw(gate=0)
    for restarted in (0, 1):
        for mode in (0, 1, 2, 0x80000000):
            for first, second in ((3, 9), (-1, -1), (0x12345, 0xFFFF0003)):
                if first == -1 and mode == 2:
                    continue
                draw(1, restarted, mode, first, second)
    for frame in (0.0, -0.0, -2.5, 3.999, 123456.75, 2147483520.0, 2147483648.0, -2147483648.0, -2147483904.0, 1.0e30, -1.0e30, NAN, 0x7F800000, 0xFF800000, 1.0):
        draw(1, frame=frame)
    draw(1, 1, 0, 3, 9, 7.5)
    return vectors


def tracks(read):
    """The fourth fixture: the track functions."""
    vectors = track_vectors(read) + track_draw_vectors(read)
    write("0066D120_player_flag_zone_tracks.json", vectors)
    return len(vectors)


def generate(read):
    """Writes the fixtures of batch 229, tag cf."""
    counts = (zone_objects(read), archive_vectors(read), variant_vectors(read), tracks(read))
    print("b229_cf vectors", counts)
