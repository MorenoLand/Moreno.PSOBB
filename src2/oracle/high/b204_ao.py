"""Batch 204, tag ao: 0x00643720..0x006443D0, the spark ring field object and the spawn record task object.

The spark ring (vtable 0xB2F270) has eight effect children and eight sound records; its unlisted factory is 0x00643D60. The task object
(vtable 0xB2F2C8) keeps a spawn record. 0x00643720 is the drift initializer of the sibling class 0xB2F1B8.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
CHILDREN = [0x40210000 + 0x1000 * k for k in range(8)]
EFFECTS = [0x40220000 + 0x100 * k for k in range(8)]
PLAYER = 0x40230000
MOTION = 0x40240000
SPAWN = 0x40250000
ARCHIVE = 0x40260000
VT_RING = 0xB2F270
VT_TASK = 0xB2F2C8
PARENT_TASK = 0xACA350
EFFECT_TYPE = 0xACA344
ARCHIVE_GLOBAL = 0xA8F3D0
COUNTER = 0xA8F3CC
SLOT_VECTORS = 0xA8F360
PLAYER_SLOT = 0xA9C4F4
NAN = 0x7FC00000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def raw(value):
    """A dword from an int, a float or a ("f", float) pair."""
    if isinstance(value, tuple):
        return bits(value[1])
    return value & 0xFFFFFFFF


def fb(value):
    """The dword of a float, of "n" (a quiet NaN) or of a raw int."""
    if isinstance(value, str):
        return NAN
    return bits(value) if isinstance(value, float) else value


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to an int dword, ("f", float), ("h", int) or ("b", int)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, raw(value))
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def run(read, entry, size, regions, stubs=(), ecx=OBJ, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [raw(v) for v in values]
    return Stub(ident, ret=[raw(v) for v in values], **kwargs)


def filled(extra, ident, words, **kwargs):
    """A stub that writes the dwords to its first pushed argument, recorded in the vector for the C# host."""
    words = [raw(w) for w in words]
    extra.setdefault("fills", {})["%08X" % ident] = words
    return Stub(ident, fills=[(0, b"".join(dword(w) for w in words))], **kwargs)


def ring_object(cells=None, children=None, records=None):
    """The spark ring object (0x1C0 bytes, seeded), with its vtable and optional children and record fields."""
    values = {0: VT_RING, 4: 0x11223344}
    for index, child in enumerate(children if children is not None else [0] * 8):
        values[0xCC + 4 * index] = child
    for index, record in enumerate(records or []):
        for field, value in record.items():
            values[0xEC + 0x18 * index + field] = value
    values.update(cells or {})
    return blob(0x1C0, values)


def child_regions(words):
    """One region per child pointer, holding the word at +8 (a zero child pointer gets none)."""
    return [(CHILDREN[k], blob(0x20, {8: ("h", w)})) for k, w in enumerate(words) if w is not None]


def generate(read):
    """Write the fixtures."""
    write("00643720_spark_drift.json", drift_vectors(read))
    write("006437AC_spark_destroy.json", destroy_vectors(read))
    write("00643938_spark_view.json", view_vectors(read))
    write("00643A4C_spark_step.json", step_vectors(read))
    write("00643C84_spark_draw.json", draw_vectors(read))
    write("00643D60_spark_create.json", create_vectors(read))
    write("00643F0C_spark_archive.json", archive_vectors(read))
    write("00643F2C_spark_callback.json", callback_vectors(read))
    write("00643FB0_spark_records.json", record_vectors(read))
    write("006440FC_task_destroy.json", task_destroy_vectors(read))
    write("006441F4_task_construct.json", task_construct_vectors(read))
    write("00644390_task_step.json", task_step_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------
# The drift initializer.

def drift_vectors(read):
    """0x00643720: the position copy and the random fraction."""
    vectors = []
    positions = [(("f", 1.5), ("f", -2.5), ("f", 3.25)), (0, 0, 0), (0x7FC00000, 0x7F800000, 0x80000000), (("f", 100.0), ("f", 0.0), ("f", -7.0))]
    randoms = [0, 1, 0x7FFF, 0x4000, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 12345, 0x12345678, 32767, 0xFFFF8000]
    for index, roll in enumerate(randoms):
        x, y, z = positions[index % len(positions)]
        extra = {}
        stubs = [returns(extra, 0x8587A5, [roll])]
        regions = [(OBJ, blob(0x1C0, {0x38: x, 0x3C: y, 0x40: z})), image(read, 0x9351FC, 8)]
        vectors.append(run(read, 0x643720, 140, regions, stubs, **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The deleting destructor.

def destroy_vectors(read):
    """0x006437AC: the child release, the base destructor and the free."""
    vectors = []
    cases = [
        ([0] * 8, 0), ([0] * 8, 1), (list(CHILDREN), 0), (list(CHILDREN), 1), (list(CHILDREN), 2), (list(CHILDREN), 3),
        ([CHILDREN[0], 0, CHILDREN[2], 0, CHILDREN[4], 0, CHILDREN[6], 0], 0xFFFFFFFF), ([0, CHILDREN[1], 0, CHILDREN[3], 0, CHILDREN[5], 0, CHILDREN[7]], 0x80000001),
        ([0, 0, 0, 0, 0, 0, 0, CHILDREN[7]], 1), ([CHILDREN[0], 0, 0, 0, 0, 0, 0, 0], 0x100),
    ]
    words = [0x0000, 0x1234, 0xFFFF, 0x8001, 0x0001, 0x7FFE, 0x0010, 0xFFF0]
    for children, flags in cases:
        regions = [(OBJ, ring_object(children=children))] + child_regions([words[k] if children[k] else None for k in range(8)])
        stubs = [Stub(0x6131F4, regs=("ecx",)), Stub(0x5C2F74, args=1)]
        vectors.append(run(read, 0x6437AC, 394, regions, stubs, stack=[flags]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The view check.

def view_vectors(read):
    """0x00643938: the depth rejection, the two projection branches and the screen limit."""
    vectors = []
    cases = [
        # (reach, spread, transformed vector, projected vector, short A, short B)
        (400.0, 20.0, (-5.0, 0.0, -500.0), (1.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (-5.0, 0.0, -400.0), (1.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (-5.0, 0.0, -399.0), (-1.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (-5.0, 0.0, -399.0), (0.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (-5.0, 0.0, 0.0), (-0.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (-5.0, 0.0, 0.0), ("n", 0.0, 0.0), 320, 0),
        (400.0, 20.0, (-0.0, 0.0, 10.0), (319.9, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (0.0, 0.0, 10.0), (320.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (3.0, 0.0, 10.0), (320.5, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (3.0, 0.0, 10.0), (-100.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (3.0, 0.0, 10.0), ("n", 0.0, 0.0), 320, 0),
        (400.0, 20.0, ("n", 0.0, 10.0), (-1.0, 0.0, 0.0), 320, 0),
        (400.0, 20.0, ("n", 0.0, 10.0), (0.5, 0.0, 0.0), 320, 0),
        (400.0, 20.0, (1.0, 0.0, "n"), (65534.0, 0.0, 0.0), 0x7FFF, 0x7FFF),
        (400.0, 20.0, (1.0, 0.0, 5.0), (65534.5, 0.0, 0.0), 0x7FFF, 0x7FFF),
        (400.0, 20.0, (1.0, 0.0, 5.0), (-65536.0, 0.0, 0.0), 0x8000, 0x8000),
        (400.0, 20.0, (1.0, 0.0, 5.0), (-65535.5, 0.0, 0.0), 0x8000, 0x8000),
        (400.0, 20.0, (1.0, 0.0, 5.0), (0.0, 0.0, 0.0), 0xFFFF, 1),
        (400.0, 20.0, (1.0, 0.0, 5.0), (0.25, 0.0, 0.0), 0xFFFF, 1),
        (400.0, 20.0, (1.0, 0.0, 5.0), (-0.0, 0.0, 0.0), 0x8000, 0x7FFF),
        (-5.0, 20.0, (-1.0, 0.0, 3.0), (1.0, 0.0, 0.0), 320, 0),
        (-5.0, 20.0, (-1.0, 0.0, 6.0), (1.0, 0.0, 0.0), 320, 0),
        ("n", 20.0, (-1.0, 0.0, 3.0), (1.0, 0.0, 0.0), 320, 0),
        (0.0, 0.0, (2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
        (400.0, 0.0, (-2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
        (400.0, -3.5, (-2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
        (400.0, -3.5, (2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
        (400.0, 1.0e30, (2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
        (400.0, 1.0e30, (-2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
        (400.0, "n", (2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
        (400.0, 16777217.0, (2.0, 0.0, 0.0), (10.0, 0.0, 0.0), 320, 0),
    ]
    positions = [(("f", 1.0), ("f", 2.0), ("f", 3.0)), (("f", -123.456), ("f", 0.0001), ("f", 7.7)), (("f", 16777216.0), ("f", 1.0e-8), ("f", -0.1))]
    cameras = [(("f", 0.5), ("f", 1.0), ("f", -2.0)), (("f", 0.1), ("f", -0.3), ("f", 0.7)), (("f", 1.0e20), ("f", 3.0), ("f", 1.0e-20))]
    for index, (reach, spread, transformed, projected, short_a, short_b) in enumerate(cases):
        pos = positions[index % 3]
        camera = cameras[index % 3]
        extra = {}

        transformed_bits = [fb(v) for v in transformed]
        projected_bits = [fb(v) for v in projected]
        reach_bits = fb(reach)
        spread_bits = fb(spread)
        stubs = [filled(extra, 0x830AA0, transformed_bits, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)]),
                 filled(extra, 0x82F09C, projected_bits, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)])]
        regions = [(OBJ, blob(0x1C0, {0x38: pos[0], 0x3C: pos[1], 0x40: pos[2]})), (0xA489E8, blob(0x10, {0: camera[0], 4: camera[1], 8: camera[2]})),
                   (0xA48A4C, blob(4, {0: ("h", short_a)})), (0x9ACB68, blob(4, {0: ("h", short_b)}))]
        vectors.append(run(read, 0x643938, 273, regions, stubs, stack=[reach_bits, spread_bits], **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The step.

def step_vectors(read):
    """0x00643A4C: the phase advance, the sound records, the player distance and the child switching."""
    vectors = []
    template = [(0.0, 0x55B), (0.5, 0x55C), (1.0, 0x55B), (1.5, 0x55C), (50.0, 0x55B), (-1.0, 0x55C), ("n", 0x55B), (0.8, 0x55C)]

    def records(thresholds, flags):
        out = []
        for index in range(8):
            threshold = thresholds[index]
            out.append({0: ("f", 1.0 + index), 4: ("f", 2.0), 8: ("f", 3.0), 0x0C: NAN if threshold == "n" else ("f", threshold), 0x10: 0x55B + (index & 1),
                        0x14: flags[index]})
        return out

    phases = [
        # (phase, speed, limit, active)
        (("f", 0.0), ("f", 0.8), ("f", 50.0), 1), (("f", 49.0), ("f", 0.8), ("f", 50.0), 1), (("f", 1.0), ("f", 0.5), ("f", 2.5), 1),
        (("f", 0.0), ("f", 0.0), ("f", 0.0), 1), (NAN, ("f", 0.8), ("f", 50.0), 1), (("f", 47.5), ("f", 0.5), ("f", 50.0), 1),
        (("f", 60.0), ("f", 0.1), ("f", 50.0), 1), (("f", 1.0), NAN, ("f", 50.0), 0), (("f", 1.0), ("f", 0.5), NAN, 1),
        (("f", 0.5), ("f", 0.8), ("f", 50.0), 0), (("f", 0.0), ("f", 0.0), ("f", 1.0), 5), (("f", 1.0), ("f", 0.25), ("f", 2.25), 0xFFFFFFFF),
    ]
    flag_sets = [[0] * 8, [1, 0, 0, 1, 0, 1, 0, 0], [0xFFFFFFFF, 2, 0, 0, 0, 0, 0, 0x100]]
    thresholds = [[0.0, 0.5, 1.0, 1.5, 50.0, -1.0, "n", 0.8], [100.0] * 8, [-5.0] * 8]
    player_cases = [
        # (player pointer or None for no player, length result, children)
        (None, 0.0, list(CHILDREN)),
        (PLAYER, 14400.0, list(CHILDREN)),
        (PLAYER, bits(14400.0) + 1, list(CHILDREN)),
        (PLAYER, 1.0e30, list(CHILDREN)),
        (PLAYER, NAN, list(CHILDREN)),
        (PLAYER, -1.0, [0] * 8),
        (PLAYER, 20000.0, [CHILDREN[0], 0, CHILDREN[2], 0, 0, CHILDREN[5], 0, CHILDREN[7]]),
        (PLAYER, 1.0, [0, CHILDREN[1], 0, CHILDREN[3], CHILDREN[4], 0, CHILDREN[6], 0]),
        (PLAYER, 0x7F800000, list(CHILDREN)),
    ]
    words = [0x0000, 0x0010, 0x0001, 0xFFFF, 0xFFEF, 0x8010, 0x0100, 0x1234]
    case = 0
    for phase_index, (phase, speed, limit, active) in enumerate(phases):
        for player_index in range(len(player_cases)):
            if (phase_index + player_index) % 3 != 0 and player_index not in (0, 1, 2, 6):
                continue
            player, length, children = player_cases[player_index]
            flags = flag_sets[(phase_index + player_index) % 3]
            thr = thresholds[(phase_index + 2 * player_index) % 3]
            extra = {}
            length_bits = fb(length)
            stubs = [Stub(0x814298, args=4, deref=[(1, 12)]), returns(extra, 0x68D5A8, [player or 0], args=1),
                     returns(extra, 0x82DEF4, [length_bits], regs=("ecx",), deref=[("ecx", 12)], st0=True), Stub(0x5073A8, regs=("ecx",))]
            ring = ring_object({0x38: ("f", 10.0), 0x3C: ("f", 5.0), 0x40: ("f", -20.0), 0xB0: phase, 0xB8: speed, 0xB4: limit, 0xC8: active},
                               children, records(thr, flag_sets[(phase_index + player_index + 1) % 3]))
            regions = [(OBJ, ring), image(read, 0x93544C, 0x10), (PLAYER_SLOT, dword(7)), (PLAYER, blob(0x100, {0x38: ("f", 13.5), 0x3C: ("f", 1.0), 0x40: ("f", -22.25)}))]
            regions += child_regions([words[k] if children[k] else None for k in range(8)])
            vectors.append(run(read, 0x643A4C, 566, regions, stubs, **extra))
            case += 1
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The draw.

def draw_vectors(read):
    """0x00643C84: the view gate, the model draw with its callback and the effect children."""
    vectors = []
    cases = [
        (0, 0, list(CHILDREN)), (1, 0, list(CHILDREN)), (1, 1, list(CHILDREN)), (0xFFFFFFFF, 1, [0] * 8), (2, 0xFFFFFFFF, [CHILDREN[0], 0, CHILDREN[2], 0, 0, CHILDREN[5], 0, 0]),
        (1, 7, [0, CHILDREN[1], 0, CHILDREN[3], CHILDREN[4], 0, CHILDREN[6], CHILDREN[7]]), (0, 1, [0] * 8), (1, 1, [0] * 8),
    ]
    for view, active, children in cases:
        extra = {}
        stubs = [returns(extra, 0x643938, [view], regs=("ecx",), args=2, pop=8),
                 returns(extra, 0x5B8624, [0x40270001], regs=("ecx",), args=1, pop=4), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0),
                 Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x83A308, args=1), Stub(0x835068),
                 returns(extra, 0x5B8610, [0x40270002], regs=("ecx",), args=1, pop=4), returns(extra, 0x5B8638, [0x40270003], regs=("ecx",), args=1, pop=4),
                 Stub(0x835574, regs=("ecx", "edx"), args=1, pop=4), Stub(0x835078), Stub(0x82DA80), Stub(0x5073D0, regs=("ecx",), args=1, pop=4)]
        ring = ring_object({0x38: ("f", 1.5), 0x3C: ("f", 2.5), 0x40: ("f", 3.5), 0x60: 0x1234, 0xB0: ("f", 12.5), 0xC8: active}, children)
        regions = [(OBJ, ring), image(read, VT_RING, 0x80), (ARCHIVE_GLOBAL, dword(ARCHIVE)), (COUNTER, dword(77))]
        vectors.append(run(read, 0x643C84, 220, regions, stubs, **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The factory.

def create_vectors(read):
    """0x00643D60 with the record placement 0x00643FB0 running for real."""
    vectors = []
    cases = [
        # (allocations, frame count, effect type)
        ([0], 10, 0x12), ([OBJ] + EFFECTS, 10, 0x12), ([OBJ] + EFFECTS, 0, 0), ([OBJ] + EFFECTS, 0x7FFFFFFF, 3), ([OBJ] + EFFECTS, 0x80000000, 4),
        ([OBJ] + EFFECTS, 0xFFFFFFFF, 5), ([OBJ] + EFFECTS, 0x01000001, 6), ([OBJ] + EFFECTS, 0x81000001, 7), ([OBJ] + EFFECTS, 0xC0000001, 8),
        ([OBJ, 0, EFFECTS[1], 0, EFFECTS[3], EFFECTS[4], 0, 0, EFFECTS[7]], 25, 0x13), ([OBJ] + [0] * 8, 25, 0x13),
    ]
    for allocations, frames, effect_type in cases:
        extra = {}
        stubs = [returns(extra, 0x5CABA4, allocations, args=1), Stub(0x6132E4, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
                 returns(extra, 0x5B8638, [MOTION], regs=("ecx",), args=1, pop=4), Stub(0x506D18, regs=("ecx",), args=4, pop=0x10, deref=[(1, 20)]),
                 Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                 filled(extra, 0x830AA0, [bits(1.5), bits(-2.5), bits(8.25)], regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)]), Stub(0x82DA80),
                 Stub(0x82EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)])]
        regions = [(OBJ, blob(0x1C0, {0x60: 0xC000})), image(read, 0x935300, 0x110), image(read, 0x9C701C, 4), image(read, VT_RING, 0x80),
                   (PARENT_TASK, dword(0x5A5A1234)), (EFFECT_TYPE, dword(effect_type)), (ARCHIVE_GLOBAL, dword(ARCHIVE)),
                   (MOTION, blob(0x20, {4: frames})), (SPAWN, blob(0x40, {0: 0x11111111}))]
        vectors.append(run(read, 0x643D60, 428, regions, stubs, ecx=0, stack=[SPAWN], **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The archive and the globals.

def archive_vectors(read):
    """0x00643F0C release, 0x00643F90 parameters and 0x00644064 loader."""
    vectors = []
    for archive in (0, ARCHIVE, 0xFFFFFFFF):
        vectors.append(run(read, 0x643F0C, 30, [(ARCHIVE_GLOBAL, dword(archive))], [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))
    for before in (0, 0x12345678):
        vectors.append(run(read, 0x643F90, 31, [(0xA8F3C0, blob(0x10, {0: before, 4: before, 8: before}))], []))
    for allocation in (0, ARCHIVE, 0xFFFFFFFF):
        extra = {}
        stubs = [returns(extra, 0x8581C5, [allocation], args=1), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x5B90D0, regs=("ecx",))]
        regions = [(COUNTER, dword(99)), (ARCHIVE_GLOBAL, dword(0xABABABAB))]
        vectors.append(run(read, 0x644064, 151, regions, stubs, ecx=0, **extra))
    return vectors


def callback_vectors(read):
    """0x00643F2C: the slots that fire on the counter."""
    vectors = []
    for counter in (0, 3, 6, 9, 12, 15, 18, 21, 24, 1, 2, 4, 0xFFFFFFFF, 0x7FFFFFFF, 30):
        regions = [(COUNTER, dword(counter)), image(read, 0x93541C, 0x20), (SLOT_VECTORS, blob(0x60, {0: ("f", 1.0), 0x24: ("f", 2.0)}))]
        vectors.append(run(read, 0x643F2C, 98, regions, [Stub(0x520C5C, args=2, deref=[(0, 12), (1, 12)])], ecx=0))
    return vectors


def record_vectors(read):
    """0x00643FB0: the standalone record placement."""
    vectors = []
    for angle, position, transformed in ((0, (1.0, 2.0, 3.0), (4.0, 5.0, 6.0)), (0xC000, (-8.5, 0.0, 1.0e10), (0.0, 0.0, 0.0)), (0xFFFF8000, (0.25, 0.5, 0.75), (-1.0, NAN, 2.0))):
        extra = {}
        words = [fb(v) for v in transformed]
        stubs = [Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                 filled(extra, 0x830AA0, words, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)]), Stub(0x82DA80),
                 Stub(0x82EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)])]
        regions = [(OBJ, blob(0x1C0, {0x38: ("f", position[0]), 0x3C: ("f", position[1]), 0x40: ("f", position[2]), 0x60: angle})), image(read, 0x935300, 0x110)]
        vectors.append(run(read, 0x643FB0, 177, regions, stubs, **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The spawn record task object.

def task_object(cells=None):
    """The task object body (0x240 bytes, seeded)."""
    values = {0: VT_TASK, 4: 0x11223344}
    values.update(cells or {})
    return blob(0x240, values)


def task_record():
    """A distinct 0x58 byte spawn record."""
    return bytes((0x30 + k) & 0xFF for k in range(0x58))


def task_destroy_vectors(read):
    """0x006440FC, 0x00644120 and 0x00644170."""
    vectors = []
    base, free = Stub(0x8171E8, regs=("ecx",)), Stub(0x5C2F74, args=1)
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0x100):
        vectors.append(run(read, 0x6440FC, 33, [(OBJ, task_object({0: 0x12345678}))], [base, free], stack=[flags]))
    vectors.append(run(read, 0x644120, 77, [(OBJ, task_object({0: 0x12345678}))], [base]))
    vectors.append(run(read, 0x644120, 77, [(OBJ, task_object())], [base]))
    for source in (0x40290000, 0x402A0000):
        vectors.append(run(read, 0x644170, 132, [(OBJ, task_object()), (source, task_record())], stack=[source]))
    return vectors


def task_construct_vectors(read):
    """0x006441F4 and 0x006442C0."""
    vectors = []
    for results in ([0], [1], [5], [0xFFFFFFFF], [0x100]):
        extra = {}
        stubs = [Stub(0x8193CC, regs=("ecx",), args=1, pop=4), returns(extra, 0x644CD0, results, regs=("ecx",))]
        regions = [(OBJ, task_object({0x230: 0x77})), (SPAWN, task_record()), image(read, 0x9C7020, 4)]
        vectors.append(run(read, 0x6441F4, 201, regions, stubs, stack=[0x5A5A1234, SPAWN], **extra))
    for results in ([0], [1], [5], [0xFFFFFFFF], [0x100]):
        extra = {}
        stubs = [Stub(0x8193CC, regs=("ecx",), args=1, pop=4), returns(extra, 0x644B3C, results, regs=("ecx",), args=1, pop=4)]
        regions = [(OBJ, task_object({0x230: 0x77})), (SPAWN, task_record()), image(read, 0x9C7020, 4)]
        vectors.append(run(read, 0x6442C0, 205, regions, stubs, stack=[0x5A5A1234, SPAWN], **extra))
    return vectors


def task_step_vectors(read):
    """0x00644390 with its virtual slots stubbed, and 0x006443BC."""
    vectors = []
    for flag in (0, 1, 2, 0xFFFFFFFF):
        for word in (0x0000, 0x1234, 0xFFFF, 0x8000):
            extra = {}
            stubs = [Stub(0x6443D0, regs=("ecx",)), returns(extra, 0x6443BC, [flag], regs=("ecx",))]
            regions = [(OBJ, task_object({8: ("h", word)})), image(read, VT_TASK, 0x40)]
            vectors.append(run(read, 0x644390, 41, regions, stubs, **extra))
    for active in (0, 1, 2, 0xFFFFFFFF, 0x100, 0x80000000):
        vectors.append(run(read, 0x6443BC, 17, [(OBJ, task_object({0x230: active}))]))
    return vectors
