"""Batch 196 tag n: the turiten signal objects, 0x00626B7C..0x00628088.

Three signal variants on vtables 0x00B28EE0 (timed), 0x00B29040 (switched) and 0x00B291A0 (sequenced) over the base vtable
0x00B28D80: destructors, factory, constructors, step, render, the per-variant reset and update slots and the loader.
Callees inside the range run for real; everything else is a logging stub.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

OBJ = 0x40100000
COLLIDER = 0x40100800
ARCHIVE = 0x40130000
MOTION = 0x40132000
CAMERA = 0x40140000
HOLDER = 0x40150000
NODES = 0x40160000
RECORD = 0x40180000
PLAYER_VTABLE = 0x40120000
PLAYER_FN = 0x0068A020
PLAYER = 0x40200000
GLOBALS = 0x00A8ED60
GROUP = 0x00AAFCA0
PARENT = 0x00ACA350
CAMERA_GLOBAL = 0x00A48A54

BASE = 0x00B28D80
TIMED = 0x00B28EE0
SWITCHED = 0x00B29040
SEQUENCED = 0x00B291A0

X87 = {"fpcw": 0x027F}
NAN = 0x7FC00000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def fl(value):
    """The float of a dword."""
    return struct.unpack("<f", struct.pack("<I", value & 0xFFFFFFFF))[0]


def image(seed=0x5A, **fields):
    """An object body; fields maps hex offsets to a dword or float, and 'off:w' to a word."""
    data = bytearray(fill(0x370, seed))
    data[0xA4:0xA8] = struct.pack("<I", COLLIDER)
    for key, value in fields.items():
        if key.endswith(":w"):
            struct.pack_into("<H", data, int(key[:-2], 16), value & 0xFFFF)
        else:
            struct.pack_into("<I", data, int(key, 16), bits(value) if isinstance(value, float) else value & 0xFFFFFFFF)
    return bytes(data)


def collider(flags=0x1234):
    """The collider block with its flags at +0x18."""
    data = bytearray(fill(0x40, 0x66))
    struct.pack_into("<I", data, 0x18, flags)
    return bytes(data)


def region(read, address, size):
    """A region copied from the original image."""
    return (address, read(address, size))


def run(read, entry, size, regions, stubs, ecx=0, stack=(), **extra):
    """One vector with the x87 precision control the client runs under."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=X87, **extra)


def globals_image(**cells):
    """The loader globals 0x00A8ED60..0x00A8ED8F with some cells set (keys are hex addresses)."""
    data = bytearray(fill(0x30, 0x4B))
    for address, value in cells.items():
        struct.pack_into("<I", data, int(address, 16) - GLOBALS, value)
    return (GLOBALS, bytes(data))


def standard_globals(node=0, archive=ARCHIVE, holder=HOLDER, motion=0, model=0):
    """The globals the objects read, with the node tree root, archive, holder and entry indices."""
    return globals_image(**{"a8ed70": motion, "a8ed74": model, "a8ed78": node, "a8ed80": archive, "a8ed84": holder})


def holder_image(a=0x40170000, b=0x40170100, c=0x40170200):
    return (HOLDER, struct.pack("<4I", a, b, c, 0x77777777))


def motion_image(frames):
    return (MOTION, struct.pack("<4I", 0x11111111, frames, 0x22222222, 0x33333333))


def vtables(read, *tables):
    return [region(read, vtable, 0x160) for vtable in tables]


def destroy_stubs():
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00770660, regs=("ecx",))]


def archive_stubs(model=0x40190000, motion=MOTION):
    return [Stub(0x005B8610, args=1, regs=("ecx",), pop=4, ret=model), Stub(0x005B8638, args=1, regs=("ecx",), pop=4, ret=motion)]


def construct_stubs(model=0x40190000, motion=MOTION):
    return [Stub(0x00770748, args=1, regs=("ecx",), pop=4), Stub(0x007BA33C, args=1, regs=("ecx",), pop=4)] + archive_stubs(model, motion) + [
        Stub(0x007B9A88, args=2, regs=("ecx",), pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",))]


# ---------------------------------------------------------------------------------------------------------------------
# Fixture 1: destructors, release, factory, constructors, parameter setup
# ---------------------------------------------------------------------------------------------------------------------

CLASSES = [("timed", TIMED, 0x00627160, 101, 0x00626BA0, 0x00626BC4), ("switched", SWITCHED, 0x006270F8, 101, 0x00626C7C, 0x00626CA0),
           ("sequenced", SEQUENCED, 0x00626F2C, 116, 0x00626CF0, 0x00626D14)]


def destructor_vectors(read):
    vectors = []
    entries = [(0x00626B7C, 33), (0x00626BA0, 33), (0x00626C7C, 33), (0x00626CF0, 33)]
    for entry, size in entries:
        for flags in (0, 1, 2, 3):
            stubs = destroy_stubs() + [Stub(0x005C2F74, args=1)]
            vectors.append(run(read, entry, size, [(OBJ, image())], stubs, ecx=OBJ, stack=[flags]))
    for entry, size in ((0x00626C14, 102), (0x00626BC4, 77), (0x00626CA0, 77), (0x00626D14, 77)):
        for seed in (0x5A, 0xC3):
            vectors.append(run(read, entry, size, [(OBJ, image(seed))], destroy_stubs(), ecx=OBJ))
    return vectors


def release_vectors(read):
    vectors = []
    for holder_set in (True, False):
        for archive_set in (True, False):
            cells = {"a8ed84": HOLDER if holder_set else 0, "a8ed80": ARCHIVE if archive_set else 0}
            stubs = [Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1), Stub(0x004066A8, args=1, regs=("ecx",), pop=4)]
            vectors.append(run(read, 0x00626D70, 88, [globals_image(**cells), holder_image()], stubs))
    return vectors


def slot_vectors(read):
    vectors = []
    for entry, constant in ((0x00626D64, 0x00931E98), (0x006271C8, 0x00931E64), (0x006271D4, 0x00931E60)):
        vectors.append(run(read, entry, 9, [region(read, constant, 4)], [], ecx=OBJ, stack=[1, 2, 3, 4, 5, 6]))
    return vectors


def reset_vectors(read):
    vectors = []
    for seed in (0x5A, 0xC3):
        vectors.append(run(read, 0x00627070, 30, [(OBJ, image(seed))], [], ecx=OBJ))
    return vectors


def constructor_regions(read, vtable, body, frames, collider_flags=0x1234, node=0):
    return ([(OBJ, body), (COLLIDER, collider(collider_flags)), standard_globals(node=node), holder_image(), motion_image(frames),
             region(read, 0x009C5C0C, 0x10)] + vtables(read, BASE, vtable))


def base_constructor_vectors(read):
    vectors = []
    for flags in (0, 0x1080, 0xFFFFFFFF, 0x80, 0x7FFFEF7F):
        for parent, record in ((0x40180100, 0x40180200), (0, 0xFFFFFFFF)):
            regions = ([(OBJ, image()), (COLLIDER, collider(flags)), standard_globals(model=3, motion=1), motion_image(24)] + vtables(read, BASE))
            stubs = construct_stubs()
            vectors.append(run(read, 0x00626FA0, 208, regions, stubs, ecx=OBJ, stack=[parent, record]))
    return vectors


def derived_constructor_vectors(read):
    vectors = []
    cases = [(0, 1.5, 2.5, 3.5, 0x11, 24), (1, 0.0, -4.0, 8.25, 0x22, 0), (2, -7.5, 0.125, 1000.0, 0x33, 1), (3, 5.0, 5.0, 5.0, 0x44, 0x7FFFFFFF),
             (0xFFFFFFFF, 100.0, 0.0, -100.0, 0x55, 0x80000000), (2, 0.5, 0.25, 0.75, 0x66, 0xFFFFFFFF), (7, 1.0e30, -1.0e30, 3.0e-5, 0x77, 70)]
    for name, vtable, entry, size, deleting, destroy in CLASSES:
        for mode, x, y, z, switch, frames in cases:
            body = image(**{"68": x, "6C": y, "70": z, "84": switch, "8c": mode, "32e:w": 0x1234})
            for state in ((0, 3) if mode == 2 else (0,)):
                body2 = body[:0x32E] + struct.pack("<H", state) + body[0x330:]
                regions = constructor_regions(read, vtable, body2, frames)
                vectors.append(run(read, entry, size, regions, construct_stubs(), ecx=OBJ, stack=[0x40180100, 0x40180200]))
    return vectors


def parameter_vectors(read):
    vectors = []
    cases = [(0, 1.5, 2.5, 3.5, 0x11, 24), (1, 0.0, -4.0, 8.25, 0x22, 5), (2, -7.5, 0.125, 1000.0, 0x33, 1), (3, 5.0, 5.0, 5.0, 0x44, 2),
             (0x80000000, 100.0, 0.0, -100.0, 0x55, 0xFFFFFFFF), (0xFFFFFFFF, 1.0e30, float("nan"), 3.0e-5, 0x66, 0)]
    for name, vtable, entry, size, deleting, destroy in CLASSES:
        for mode, x, y, z, switch, frames in cases:
            body = image(**{"0": vtable, "68": x, "6C": y, "70": z, "84": switch, "8c": mode})
            regions = constructor_regions(read, vtable, body, frames)
            vectors.append(run(read, 0x00627090, 104, regions, archive_stubs(), ecx=OBJ))
    return vectors


def factory_vectors(read):
    vectors = []
    for variant in (0, 1, 2, 3, 0x80000000, 0xFFFFFFFF):
        for allocated in (OBJ, 0):
            if variant > 2 and allocated == 0:
                continue
            record = bytearray(fill(0x40, 0x31))
            struct.pack_into("<I", record, 0x38, variant)
            body = image(**{"68": 1.0, "6C": 2.0, "70": 3.0, "84": 7, "8c": 1})
            regions = ([(OBJ, body), (COLLIDER, collider()), standard_globals(), holder_image(), motion_image(24), (RECORD, bytes(record)),
                        (PARENT, dword(0x40180300)), region(read, 0x009C5C0C, 0x10)] + vtables(read, BASE, TIMED, SWITCHED, SEQUENCED))
            stubs = [Stub(0x005CABA4, args=1, ret=allocated)] + construct_stubs()
            vectors.append(run(read, 0x00626DC8, 356, regions, stubs, stack=[RECORD], new=[allocated]))
    stubs = [Stub(0x005CABA4, args=1, ret=OBJ)] + construct_stubs()
    vectors.append(run(read, 0x00626DC8, 356, [(PARENT, dword(0x40180300))], stubs, stack=[0], new=[OBJ]))
    return vectors


# ---------------------------------------------------------------------------------------------------------------------
# Fixture 2: step, state sound, activity test and render
# ---------------------------------------------------------------------------------------------------------------------

def camera_regions():
    return [(CAMERA_GLOBAL, dword(CAMERA)), (CAMERA, fill(0x200, 0x2D))]


def active_stubs(dist, view, point):
    """The stubs of the activity test: distance, in-view slot, transform."""
    return [Stub(0x0078EA50, args=2, st0=True, ret=bits(dist), deref=[(0, 12), (1, 12)]),
            Stub(0x007BA468, args=2, regs=("ecx",), pop=8, ret=view),
            Stub(0x00835C3C, args=2, deref=[(0, 12)], fills=[(1, point)])]


def point_bytes(z):
    return struct.pack("<3f", 1.5, -2.5, z)


def sound_vectors(read):
    vectors = []
    for state in (0, 1, 2, 3, 0xFFFF, 0x8001, 0x0102):
        for area in (0, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0xFFFFFFFB):
            stubs = [Stub(0x00807AC0, ret=area), Stub(0x008144B0, args=5, deref=[(2, 12)])]
            body = image(**{"32e:w": state})
            vectors.append(run(read, 0x00627234, 125, [(OBJ, body)], stubs, ecx=OBJ, area=[area]))
    return vectors


def active_vectors(read):
    vectors = []
    cases = [(0.0, 0, -100.0), (1.0e5, 0, -100.0), (2499.9998, 0, 0.0), (float("nan"), 1, -50.0), (2500.0, 0, 5.0), (2500.0, 1, -100.0),
             (2500.0, 1, -35.0), (2500.0, 1, -34.999996), (2500.0, 1, -35.000004), (2500.0, 1, 0.0), (2500.0, 1, float("nan")),
             (1.0e30, 5, -1.0e30), (2500.0001, 0xFFFFFFFF, 12.5), (float("inf"), 1, float("-inf"))]
    for dist, view, z in cases:
        regions = [(OBJ, image(**{"0": BASE, "1c": 0x5A5A5A5A})), *camera_regions()] + vtables(read, BASE)
        point = point_bytes(z)
        vectors.append(run(read, 0x006272B4, 138, regions, active_stubs(dist, view, point), ecx=OBJ, dist=[bits(dist)], view=[view],
                           point=point.hex()))
    return vectors


def step_vectors(read):
    vectors = []

    def one(vtable, state, pause, dist, view, z, motion_ret, area=0x13, seed=0x5A):
        point = point_bytes(z)
        regions = [(OBJ, image(seed, **{"0": vtable, "32e:w": state, "358": 1.0, "35c": 3.0, "c0": 3.0, "c4": 100.0, "c8": 1.0})),
                   *camera_regions(), (COLLIDER, collider())] + vtables(read, BASE, TIMED) + [standard_globals(), holder_image(), motion_image(24)]
        stubs = [Stub(0x004F7C84, ret=pause), Stub(0x0061CDB0, regs=("ecx",)), Stub(0x00807AC0, ret=area),
                 Stub(0x008144B0, args=5, deref=[(2, 12)])] + active_stubs(dist, view, point) + [
            Stub(0x007AAA30, args=1, regs=("ecx",), pop=4, ret=motion_ret), Stub(0x0050B510, args=2, deref=[(0, 12)])]
        return run(read, 0x006271E0, 84, regions, stubs, ecx=OBJ, pause=[pause], area=[area], dist=[bits(dist)], view=[view], point=point.hex(),
                   hold=[motion_ret])

    for pause in (1, 0xFFFFFFFF, 7):
        vectors.append(one(BASE, 0, pause, 0.0, 0, -100.0, 1))
    for state in (0, 1, 2, 3, 0x8001):
        for motion_ret in (0, 1):
            vectors.append(one(BASE, state, 0, 10.0, 0, -100.0, motion_ret))
    vectors.append(one(BASE, 0, 0, 5000.0, 0, -100.0, 1))
    vectors.append(one(BASE, 2, 0, 5000.0, 0, -100.0, 1, area=0x15))
    vectors.append(one(BASE, 1, 0, 5000.0, 1, -100.0, 1, area=0x16))
    vectors.append(one(BASE, 1, 0, 5000.0, 1, -10.0, 1, area=0x12))
    vectors.append(one(BASE, 2, 0, 0.0, 0, 0.0, 1, area=0x14))
    vectors.append(one(TIMED, 0, 0, 0.0, 0, 0.0, 1))
    vectors.append(one(TIMED, 3, 0, 0.0, 0, 0.0, 1))
    return vectors


def tree_regions(count=4):
    """A node chain root -> n1 -> n2 -> n3 with the mesh of each node."""
    regions = []
    for index in range(count):
        data = bytearray(fill(0x40, 0x70 + index))
        struct.pack_into("<I", data, 4, 0x40170000 + 0x100 * index)
        struct.pack_into("<I", data, 0x2C, NODES + 0x100 * (index + 1) if index < count - 1 else 0)
        regions.append((NODES + 0x100 * index, bytes(data)))
    return regions


def render_stubs(pause, dist, view, point, switch=(1,)):
    return [Stub(0x004F7C84, ret=pause)] + active_stubs(dist, view, point) + [
        Stub(0x00835068), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
        Stub(0x00829CC8, regs=("ecx",)), Stub(0x00835574, args=1, regs=("ecx", "edx"), pop=4), Stub(0x0082DBAC), Stub(0x00835120, regs=("ecx",)),
        Stub(0x00835090, regs=("ecx",)), Stub(0x00816EEC, args=1, ret=list(switch)), Stub(0x0082DAB0), Stub(0x0082DA80), Stub(0x00835078)]


def render_vector(read, fields, node=NODES, pause=0, dist=10.0, view=0, z=-100.0, switch=(1,)):
    point = point_bytes(z)
    body = image(**{"0": TIMED, "38": 1.5, "3c": -2.5, "40": 7.0, "60": 0xABCD4321, "34": 0, "f8": 0, **fields})
    regions = [(OBJ, body), *camera_regions(), standard_globals(node=node), holder_image()]
    regions += tree_regions() + vtables(read, TIMED)
    return run(read, 0x00627340, 496, regions, render_stubs(pause, dist, view, point, switch), ecx=OBJ, pause=[pause], dist=[bits(dist)], view=[view],
               point=point.hex(), switch=list(switch))


def render_vectors(read):
    vectors = []
    for pause in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(render_vector(read, {"360": 0}, pause=pause, dist=5000.0, view=0))
    vectors.append(render_vector(read, {"360": 0}, pause=0, dist=5000.0, view=1, z=-100.0))
    vectors.append(render_vector(read, {"360": 0}, pause=0, dist=5000.0, view=1, z=10.0))
    vectors.append(render_vector(read, {"360": 0}, pause=1, dist=5000.0, view=1, z=10.0))
    for model, motion in ((0, 0), (0x40191000, 0), (0, 0x40192000), (0x40191000, 0x40192000)):
        vectors.append(render_vector(read, {"34": model, "f8": motion, "c0": 12.5, "360": 0}, node=0))
    levels = [(1.0, 0.5), (1.0, 1.0), (1.0, 1.5), (1.0, 2.0), (1.0, 2.5), (1.0, 3.0), (1.0, 3.5), (0.0, 0.0), (-1.0, -1.0), (-1.0, 1.0),
              (float("nan"), 1.0), (1.0, float("nan")), (2.0, 5.9999995), (2.0, 6.0), (0.3, 0.9), (0.0, 1.0e-30)]
    for level, threshold in levels:
        vectors.append(render_vector(read, {"34": 0x40191000, "f8": 0x40192000, "c0": 2.0, "358": level, "35c": threshold, "360": 0}))
    for mode in (1, 2, 0xFFFFFFFF):
        for switch in (1, 0, 0x101, 0x100, 0xFFFFFF01):
            vectors.append(render_vector(read, {"360": mode, "364:w": 0x1234, "34": 0x40191000, "f8": 0x40192000}, switch=(switch,)))
    return vectors


# ---------------------------------------------------------------------------------------------------------------------
# Fixtures 3: the motion advance and the three variants' reset and update slots
# ---------------------------------------------------------------------------------------------------------------------

def timer_vectors(read):
    vectors = []
    nan = float("nan")
    cases = [(1.0, 1.0, 10.0), (9.0, 1.0, 10.0), (9.5, 1.0, 10.0), (0.0, 0.0, 0.0), (0.0, 0.0, -1.0), (-5.0, 2.5, -2.0), (nan, 1.0, 10.0),
             (1.0, nan, 10.0), (1.0, 1.0, nan), (float("inf"), 1.0, 10.0), (1.0e30, 1.0e30, 1.0e38), (0.1, 0.2, 0.30000001192092896),
             (16777216.0, 1.0, 1.0e9), (-0.0, -0.0, -0.0)]
    for time, step, limit in cases:
        vectors.append(run(read, 0x00627A34, 43, [(OBJ, image(**{"c0": time, "c8": step, "c4": limit}))], [], ecx=OBJ))
    return vectors


def player_specs():
    """Player configurations: (name, players by slot -> (group), marked list, count, radius results, group global)."""
    return [
        ("none", {}, [], 0, [1], 7),
        ("one", {0: 7}, [], 0, [1], 7),
        ("mismatch", {0: 8}, [], 0, [1], 7),
        ("far", {0: 7}, [], 0, [0], 7),
        ("marked", {0: 7}, [0], 1, [1], 7),
        ("five", {0: 7, 3: 7, 4: 7, 8: 7, 11: 7}, [], 0, [1, 1, 1, 1, 1], 7),
        ("full", {2: 7}, [5, 6, 7, 8], 4, [1], 7),
        ("beyond", {1: 7}, [5, 6], 6, [1], 7),
        ("pair", {0: 7, 1: 7, 2: 7, 3: 7, 4: 7}, [1, 3], 2, [1, 0, 1, 1], 7),
        ("mixed", {0: 7, 1: 9, 5: 7, 6: 7, 7: 8}, [], 0, [1, 0, 1], 7),
    ]


def player_regions(spec):
    name, players, marked, count, radius, group = spec
    regions = [(GROUP, dword(group)), (PLAYER_VTABLE, bytes(0x60) + dword(PLAYER_FN) + bytes(0x20))]
    slots = []
    for slot in range(12):
        if slot in players:
            address = PLAYER + 0x1000 * slot
            regions += [(address, dword(PLAYER_VTABLE)), (address + 0x30, dword(0x8100 + slot)), (address + 0x3F0, dword(players[slot]))]
            slots.append(address)
        else:
            slots.append(0)
    return regions, slots


def marked_body(spec):
    """The object fields of the marked table: the pointers (of players 0..) and the count."""
    name, players, marked, count, radius, group = spec
    fields = {"354": count}
    for index, entry in enumerate(marked):
        fields[format(0x344 + 4 * index, "x")] = PLAYER + 0x1000 * entry if entry < 12 else entry
    return fields


def mark_stubs(spec, slots, strengths):
    name, players, marked, count, radius, group = spec
    return [Stub(0x0068D5A8, args=1, ret=slots), Stub(0x007B8338, args=2, regs=("ecx",), pop=8, ret=radius),
            Stub(0x0063DA1C, args=1, regs=("ecx",), pop=4, st0=True, ret=[bits(value) for value in strengths]),
            Stub(PLAYER_FN, args=6, regs=("ecx",), pop=0x18, st0=True, ret=[0])]


def update_vector(read, entry, size, vtable, state, spec, fields, flags=0x1234, switch=(1,), extra_stubs=(), frames=24, strengths=(0.5, 1.5, 2.5, -1.0),
                  **kwargs):
    players, slots = player_regions(spec)
    base = {"0": vtable, "32e:w": state, "340": 3.5, "364:w": 0x1234, "358": 2.0, "35c": 5.0, **marked_body(spec), **fields}
    regions = ([(OBJ, image(**base)), (COLLIDER, collider(flags)), standard_globals(), holder_image(), motion_image(frames)] + players
               + vtables(read, vtable))
    stubs = (mark_stubs(spec, slots, strengths) + [Stub(0x00816EEC, args=1, ret=list(switch)), Stub(0x00816E60, args=1)]
             + archive_stubs() + list(extra_stubs))
    return run(read, entry, size, regions, stubs, ecx=OBJ, players=slots, radius=list(spec[4]), strength=[bits(v) for v in strengths],
               switch=list(switch), **kwargs)


def running_vectors(read, entry, size, vtable, c0_values, extra_c0=()):
    """State 1 over the player configurations and motion times."""
    vectors = []
    for spec in player_specs():
        for c0 in c0_values:
            vectors.append(update_vector(read, entry, size, vtable, 1, spec, {"c0": c0, "c4": 100.0, "c8": 1.0}))
    nan = float("nan")
    one = player_specs()[1]
    for c0, step, limit in extra_c0:
        vectors.append(update_vector(read, entry, size, vtable, 1, one, {"c0": c0, "c4": limit, "c8": step}))
    return vectors


def timed_vectors(read):
    vectors = []
    nan = float("nan")
    spec = player_specs()[1]
    for threshold in (5.0, 0.5, 1.0, 0.0, -1.0, nan, 1.0e30, float("inf"), 0.99999994):
        vectors.append(update_vector(read, 0x00627530, 390, TIMED, 0, spec, {"35c": threshold, "358": 1.0}))
    for state in (0x7FFF, 4, 0xFFFF, 5):
        vectors.append(update_vector(read, 0x00627530, 390, TIMED, state, spec, {}))
    vectors += running_vectors(read, 0x00627530, 390, TIMED, (3.0, 22.0, 10.0), extra_c0=[
        (nan, 1.0, 100.0), (99.5, 1.0, 100.0), (3.0, 1.0, nan), (3.0, nan, 100.0), (22.0, 1.0, 22.5), (22.0, 0.0, 100.0), (-1.0, 5.0, 100.0)])
    for c0 in (49.0, 48.0, 20.0, 29.0, 49.5):
        for limit in (100.0, 50.0, 30.0):
            vectors.append(update_vector(read, 0x00627530, 390, TIMED, 2, spec, {"c0": c0, "c4": limit, "c8": 1.0}))
    vectors.append(update_vector(read, 0x00627530, 390, TIMED, 2, spec, {"c0": nan, "c4": 100.0, "c8": 1.0}))
    vectors.append(update_vector(read, 0x00627530, 390, TIMED, 2, spec, {"c0": 1.0, "c4": nan, "c8": 1.0}))
    # reaching 23 while already in state 2 does not happen from state 1, but state 1 with the limit below 23 wraps first
    vectors.append(update_vector(read, 0x00627530, 390, TIMED, 1, spec, {"c0": 22.0, "c4": 22.5, "c8": 1.0}, frames=0))
    vectors.append(update_vector(read, 0x00627530, 390, TIMED, 1, spec, {"c0": 22.0, "c4": 100.0, "c8": 1.0}, frames=0x80000001))
    vectors.append(update_vector(read, 0x00627530, 390, TIMED, 1, spec, {"c0": 22.0, "c4": 100.0, "c8": 1.0}, frames=0xFFFFFFFF))
    vectors.append(update_vector(read, 0x00627530, 390, TIMED, 1, spec, {"c0": 3.0, "c4": 100.0, "c8": 1.0}, flags=0xFFFFFFFF))
    vectors.append(update_vector(read, 0x00627530, 390, TIMED, 1, spec, {"c0": 3.0, "c4": 100.0, "c8": 1.0}, flags=0))
    for frames in (24, 0, 0x80000000, 0xFFFFFFFF, 1):
        for state in (0, 1, 3):
            vectors.append(reset_vector(read, 0x00627758, 161, TIMED, state, frames))
    return vectors


def reset_vector(read, entry, size, vtable, state, frames, flags=0x1234):
    body = image(**{"0": vtable, "32e:w": state, "358": 2.25, "35c": 9.0, "c0": 5.0, "c4": 6.0, "c8": 7.0, "f8": 0x1234, "24": 0x5555})
    regions = [(OBJ, body), (COLLIDER, collider(flags)), standard_globals(motion=1), holder_image(), motion_image(frames)]
    return run(read, entry, size, regions, archive_stubs()[1:], ecx=OBJ)


def switched_vectors(read):
    vectors = []
    nan = float("nan")
    spec = player_specs()[1]
    vectors += running_vectors(read, 0x006277FC, 566, SWITCHED, (3.0, 22.0, 10.0), extra_c0=[
        (nan, 1.0, 100.0), (99.5, 1.0, 100.0), (3.0, 1.0, nan), (22.0, 1.0, 22.5), (22.0, 0.0, 100.0)])
    for c0 in (49.0, 48.0, 29.0, 29.5):
        for limit in (100.0, 50.0, 30.0):
            vectors.append(update_vector(read, 0x006277FC, 566, SWITCHED, 2, spec, {"c0": c0, "c4": limit, "c8": 1.0}))
    for state in (2, 1):
        vectors.append(update_vector(read, 0x006277FC, 566, SWITCHED, 2, spec, {"c0": 29.0, "c4": 30.0, "c8": 1.0, "32e:w": state}))
    vectors.append(update_vector(read, 0x006277FC, 566, SWITCHED, 2, spec, {"c0": nan, "c4": 100.0, "c8": 1.0}))
    for switch in (0, 1, 0x101, 0x100, 0xFFFFFF01, 0xFF):
        for c0, limit in ((5.0, 3.0), (3.0, 5.0), (3.0, 3.0), (nan, 3.0), (3.0, nan)):
            vectors.append(update_vector(read, 0x006277FC, 566, SWITCHED, 3, spec, {"c0": c0, "c4": limit, "c8": 1.0}, switch=(switch,)))
    for state in (0, 4, 0xFFFF):
        vectors.append(update_vector(read, 0x006277FC, 566, SWITCHED, state, spec, {}))
    vectors.append(update_vector(read, 0x006277FC, 566, SWITCHED, 3, spec, {"c0": 3.0, "c4": 100.0, "c8": 1.0}, frames=0x80000000))
    for frames in (24, 0, 0x80000000, 0xFFFFFFFF, 1):
        for state in (0, 3, 1):
            vectors.append(reset_vector(read, 0x00627A60, 159, SWITCHED, state, frames))
    return vectors


def sequenced_vectors(read):
    vectors = []
    nan = float("nan")
    spec = player_specs()[1]
    vectors += running_vectors(read, 0x00627B00, 743, SEQUENCED, (3.0, 4.0, 22.0, 10.0), extra_c0=[
        (nan, 1.0, 100.0), (99.5, 1.0, 100.0), (3.0, 1.0, nan), (22.0, 1.0, 22.5), (22.0, 0.0, 100.0)])
    for c0 in (0.0, 5.0, 48.0, 49.0, 50.0, nan, -1.0):
        for limit in (100.0, 30.0):
            vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, 2, spec, {"c0": c0, "c4": limit, "c8": 1.0}, switch=(1,)))
    chain = [0.0, 52.0, 53.0, 54.0, 64.0, 65.0, 66.0, 72.0, 73.0, 74.0, 76.0, 77.0, 78.0, 84.0, 85.0, 86.0, 99.0, 100.0, 101.0, 200.0, nan, -5.0]
    for c0 in chain:
        vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, 2, spec, {"c0": c0, "c4": 100.0, "c8": 1.0}, switch=(0,)))
    vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, 2, spec, {"c0": 90.0, "c4": 80.0, "c8": 1.0}, switch=(0x100,)))
    vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, 2, spec, {"c0": 10.0, "c4": nan, "c8": 1.0}, switch=(0,)))
    vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, 2, spec, {"c0": 90.0, "c4": nan, "c8": 1.0}, switch=(0,)))
    for switch in (0, 1, 0x101, 0x100, 0xFFFFFF01, 0xFF):
        for c0, limit in ((5.0, 3.0), (3.0, 5.0), (3.0, 3.0), (nan, 3.0), (3.0, nan)):
            vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, 3, spec, {"c0": c0, "c4": limit, "c8": 1.0}, switch=(switch,)))
    for state in (0, 4, 0xFFFF):
        vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, state, spec, {}))
    vectors.append(update_vector(read, 0x00627B00, 743, SEQUENCED, 3, spec, {"c0": 3.0, "c4": 100.0, "c8": 1.0}, frames=0x80000000))
    for frames in (24, 0, 0x80000000, 0xFFFFFFFF, 1):
        for state in (0, 3, 1):
            vectors.append(reset_vector(read, 0x00627DE8, 159, SEQUENCED, state, frames))
    return vectors


# ---------------------------------------------------------------------------------------------------------------------
# Fixture 4: the loader
# ---------------------------------------------------------------------------------------------------------------------

def loader_vectors(read):
    vectors = [run(read, 0x00627E88, 31, [globals_image()], [])]
    for area in (0x12, 0x13, 0x14, 0x15, 0xFFFFFFFF, 0x7FFFFFFF, 0, 0x80000000):
        for archive in (ARCHIVE, 0):
            stubs = [Stub(0x00807AC0, ret=area), Stub(0x008581C5, args=1, ret=[archive, HOLDER]),
                     Stub(0x005B7A84, args=5, regs=("ecx",), pop=0x14), Stub(0x005B90D0, regs=("ecx",)),
                     Stub(0x008009DC, args=1, ret=[0x40170000, 0x40170100]),
                     Stub(0x005B8624, args=1, regs=("ecx",), pop=4, ret=[0x40170200, 0x40170300]),
                     Stub(0x005B8610, args=1, regs=("ecx",), pop=4, ret=0x40190000)]
            regions = [globals_image(**{"a8ed70": 5, "a8ed74": 6, "a8ed78": 7, "a8ed7c": 8, "a8ed80": 9, "a8ed84": 10}), (HOLDER, fill(0x10, 0x99))]
            vectors.append(run(read, 0x00627EA8, 477, regions, stubs, area=[area], new=[archive, HOLDER], list=[0x40170000, 0x40170100],
                               textures=[0x40170200, 0x40170300], node=[0x40190000]))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    one = destructor_vectors(read) + release_vectors(read) + slot_vectors(read) + reset_vectors(read) + base_constructor_vectors(read)
    one += derived_constructor_vectors(read) + parameter_vectors(read) + factory_vectors(read)
    write("00626B7C_turiten_signal_lifecycle.json", one)

    two = sound_vectors(read) + active_vectors(read) + step_vectors(read) + render_vectors(read)
    write("006271E0_turiten_signal_step.json", two)

    write("00627530_turiten_signal_timed.json", timer_vectors(read) + timed_vectors(read))
    write("006277FC_turiten_signal_switched.json", switched_vectors(read))
    write("00627B00_turiten_signal_sequenced.json", sequenced_vectors(read))
    write("00627E88_turiten_signal_loader.json", loader_vectors(read))
