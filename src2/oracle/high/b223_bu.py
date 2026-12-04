"""Batch 223, tag bu: 0x00662F6C..0x00663E0C, the holder select field object (vtable 0xB34000), the proximity record arm (0xB341E0) and toggle (0xB3420C) objects,
the switch color marker (0xB34238), the falling streak field (0xB34290) and spawner (0xB34320), and the destructors of the objects at 0xB34500 and 0xB344A0.

The callees outside the range are logging stubs. The random number, sine and cosine stubs wrap after 16 calls so one vector can run a whole field; the debug print (0x0061CDB0)
is logged with its argument only when it was called with 5 (the trailer call at the end of the draw pushes nothing).
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
SPAWN = 0x40210000
PARENT = 0x40220000
FIELD = 0x40300000
CAMERA = 0x40450000
RECORD = 0x40460000
CHILD = 0x40470000
PLAYER = 0x40600000
NEW = 0x40700000

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


class WrapStub(Stub):
    """A stub whose table index wraps modulo 16, so a long run of calls cycles through the 16 return values."""

    def code(self, page):
        base = super().code(page)
        counter = page + 0x3C0
        body, tail = base[:0x380].rstrip(b"\xcc"), base[0x380:]
        marker = b"\x8b\x15" + struct.pack("<I", counter)
        at = body.index(marker) + len(marker)
        body = body[:at] + b"\x83\xe2\x0f" + body[at:]
        return body.ljust(0x380, b"\xcc") + tail


class DebugPrintStub(Stub):
    """The debug print stub: it logs the argument only when it is 5 (the one call that pushes it)."""

    def __init__(self):
        super().__init__(0x0061CDB0, args=1)

    def line(self, entry, frame=None):
        ident = struct.unpack_from("<I", entry, 0)[0]
        first = struct.unpack_from("<I", entry, 0x0C)[0]
        return f"{ident:08x}" + (" 00000005" if first == 5 else "")


def run(entry, size, regions, stubs=(), ecx=OBJ, stack=(), **extra):
    """One scenario with the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def obj(cells=None, size=0x100, base=OBJ):
    """An object region (position (1.5, -2.5, 3.25) at +0x38)."""
    cell = {0x38: 1.5, 0x3C: -2.5, 0x40: 3.25} if size >= 0x44 else {}
    cell.update(cells or {})
    return base, blob(size, cell)


def players(count=4):
    """The player regions, with a distinct position each."""
    return [(PLAYER + 0x1000 * k, blob(0x100, {0x38: 10.0 + k, 0x3C: 20.0 + k, 0x40: 30.0 + k})) for k in range(count)]


def player_ptr(k):
    """The address of player k."""
    return PLAYER + 0x1000 * k


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00662F6C_holder_select_field.json", holder_select_vectors())
    write("00663000_proximity_record_arm.json", arm_vectors())
    write("00663064_proximity_record_toggle.json", toggle_vectors())
    write("006630D8_switch_color_marker.json", marker_vectors())
    write("006636F8_falling_streak_field.json", streak_field_vectors())
    write("00663ADC_falling_streak_spawner.json", streak_spawner_vectors())
    write("00663CD0_collider_field_destructors.json", destructor_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# Shared destructor stubs.

def entity_destroy_stubs():
    """The callees of the proximity object destructors."""
    return [Stub(0x007BA1F0, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def base_destroy_stubs():
    """The callees of the task object base destructors."""
    return [Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)]


FLAGS = (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001)


# ----------------------------------------------------------------------------------------------------------------------
# The holder select field object.

def holder_select_vectors():
    """The constructor and the tuning initializer."""
    vectors = []
    stubs = lambda: [Stub(0x00661EEC, regs=("ecx",), args=2, pop=8)]
    for mode in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFFFFFE, 0x100):
        regions = [obj({0x88: mode}), (SPAWN, blob(0x40)), (0x9C8868, image(0x9C8868, 4)), (0xA95AA8, dword(0x40500000)), (0xA95AA4, dword(0x40510000))]
        vectors.append(run(0x00662F6C, 116, regions, stubs(), stack=[PARENT, SPAWN]))
    vectors.append(run(0x00662FE0, 31, [(0xA8FA70, bytes([0xEE]) * 0x10)]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The proximity record arm object.

def arm_regions(radius, state, cooldown, flags=0x0010, record=0x1234, local_slot=2):
    """The object, the players, the local slot global and the position of every player."""
    return [obj({0x90: radius, 0x94: record, 0x98: state, 0x9C: cooldown, 8: ("h", flags)}), (0xA9C4F4, dword(local_slot))] + players()


def arm_stubs(mode, slots, locks, dists):
    """The callees of the arm object's update."""
    return [Stub(0x00805400, args=1), Stub(0x0080539C, args=1), Stub(0x006DC358, ret=mode), Stub(0x0068D5A8, args=1, ret=list(slots)),
            Stub(0x00689B44, regs=("ecx",), ret=list(locks)), Stub(0x0078EA50, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits(dists))]


def arm_vectors():
    """The deleting destructor, the constructor and the update with its local player variant."""
    vectors = []
    for flags in FLAGS:
        vectors.append(run(0x00663000, 100, [obj({0: 0x11111111})], entity_destroy_stubs(), stack=[flags]))
    for radius, record, flags in ((50.0, 0x1234, 0), (0.0, 0x8000, 0xFFFF), (NAN, 0xFFFFFFFF, 0x0010), (-3.0, 0, 0xFFEF)):
        regions = [obj({0x68: radius, 0x84: record, 8: ("h", flags), 0x98: 0x77, 0x9C: 0x88}), (SPAWN, blob(0x40)), (0x9C886C, image(0x9C886C, 4)), (0xB341F4, image(0xB341F4, 4))]
        stubs = [Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(0x006632C8, 168, regions, stubs, stack=[PARENT, SPAWN]))
    # The update: state 0 arms the record (the word is sign extended), other states do nothing, state 1 depends on the build mode.
    for record in (0, 1, 0x1234, 0x7FFF, 0x8000, 0xFFFF, 0x12348000):
        vectors.append(run(0x0066314C, 260, arm_regions(10.0, 0, 3, record=record), arm_stubs([1], [0] * 8, [0], [0.0])))
    for state in (2, 0xFFFFFFFF, 0x80000000, 0x100):
        vectors.append(run(0x0066314C, 260, arm_regions(10.0, state, 0), arm_stubs([1], [player_ptr(0)] * 8, [0], [1.0])))
    # State 1 in the build mode 1: all four slots are asked, in both loops.
    slots_all = [player_ptr(k) for k in range(4)]
    for slots, locks, cooldown, dists, label in (
        ([0, 0, 0, 0], [0], 0, [1.0], "empty"),
        (slots_all, [0, 0, 0, 0], 3, [1.0], "cooldown"),
        (slots_all, [0, 0, 0, 0], 1, [1.0], "cooldown one"),
        (slots_all, [0, 0, 0, 0], 0, [500.0, 500.0, 500.0, 500.0], "all far"),
        (slots_all, [0, 0, 0, 0], 0, [50.0], "first near"),
        (slots_all, [0, 0, 0, 0], 0, [500.0, 50.0], "second near"),
        (slots_all, [0, 0, 0, 0], 0, [500.0, 500.0, 500.0, 99.0], "last near"),
        (slots_all, [0, 0, 0, 0], 0, [100.0], "on the edge"),
        (slots_all, [0, 0, 0, 0], 0, [NAN], "not comparable"),
        (slots_all, [0, 0, 0x2000000, 0], 0, [50.0], "locked out"),
        (slots_all, [0x2000000, 0, 0, 0], 3, [50.0], "locked out cooling"),
        (slots_all, [0x2000000, 0x2000000, 0x2000000, 0x2000000], 0, [50.0], "all locked out"),
        (slots_all, [0, 0, 0, 0], 0xFFFFFFFF, [50.0], "negative cooldown"),
        (slots_all, [0, 0, 0, 0], 0x80000000, [500.0, 50.0], "minimum cooldown"),
        (slots_all, [0, 0, 0, 0], 0x7FFFFFFF, [50.0], "large cooldown"),
        ([0, slots_all[1], 0, slots_all[3]], [0, 0], 0, [500.0, 50.0], "sparse"),
        ([0, 0, slots_all[2], 0], [0], 0, [50.0], "sparse third"),
        ([0, slots_all[1], 0, 0], [0x2000000], 0, [50.0], "sparse locked"),
        ):
        regions = arm_regions(10.0, 1, cooldown)
        vectors.append(run(0x0066314C, 260, regions, arm_stubs([1], slots + slots, locks, dists)))
    for radius in (0.0, 9.99, 10.0, NAN, float("inf"), -10.0, 1e20):
        vectors.append(run(0x0066314C, 260, arm_regions(radius, 1, 0), arm_stubs([1], slots_all * 2, [0] * 4, [100.0, 1e30, 0.0])))
    for flags in (0, 0xFFFE, 0xFFFF, 0x0010):
        vectors.append(run(0x0066314C, 260, arm_regions(10.0, 1, 0, flags=flags, record=0x8001), arm_stubs([1], slots_all * 2, [0] * 4, [5.0])))
    # State 1 outside the build mode 1 runs the local player variant.
    for mode in (0, 2, 5, 0xFFFFFFFF, 0x100):
        vectors.append(run(0x0066314C, 260, arm_regions(10.0, 1, 0), arm_stubs([mode], [player_ptr(2)] * 8, [0], [50.0])))
    # The local player variant on its own.
    for slot, player, lock, cooldown, dist, radius in (
        (2, 0, 0, 0, 1.0, 10.0), (2, player_ptr(2), 0, 0, 50.0, 10.0), (2, player_ptr(2), 0, 0, 100.0, 10.0), (2, player_ptr(2), 0, 0, 150.0, 10.0),
        (2, player_ptr(2), 0x2000000, 0, 50.0, 10.0), (2, player_ptr(2), 1, 0, 50.0, 10.0), (2, player_ptr(2), 0, 4, 50.0, 10.0), (2, player_ptr(2), 0, 1, 50.0, 10.0),
        (2, player_ptr(2), 0, 0xFFFFFFFF, 50.0, 10.0), (0xFFFFFFFF, player_ptr(1), 0, 0, 50.0, 10.0), (2, player_ptr(2), 0, 0, NAN, 10.0),
        (2, player_ptr(2), 0, 0, 50.0, NAN), (2, player_ptr(2), 0, 0, 50.0, -10.0), (2, player_ptr(2), 0, 0x80000000, 50.0, 10.0)):
        vectors.append(run(0x00663250, 118, arm_regions(radius, 1, cooldown, local_slot=slot), arm_stubs([1], [player] * 4, [lock] * 4, [dist])))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The proximity record toggle object.

def toggle_vector(player, toggle, radius, dist, flags=0x10):
    """One run of the toggle object's update."""
    regions = [obj({0x90: radius, 0x94: toggle, 8: ("h", flags)}), (0xA9C4F4, dword(3))] + players()
    stubs = [Stub(0x0068D5A8, args=1, ret=player), Stub(0x0078EA2C, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits([dist])), Stub(0x008055E4), Stub(0x008055C0)]
    return run(0x00663400, 104, regions, stubs)


def toggle_vectors():
    """The deleting destructor, the destructor, the constructor and the update."""
    vectors = []
    for flags in FLAGS:
        vectors.append(run(0x00663064, 33, [obj({0: 0x11111111})], entity_destroy_stubs(), stack=[flags]))
    vectors.append(run(0x00663088, 77, [obj({0: 0x11111111})], entity_destroy_stubs()))
    for radius, flags in ((50.0, 0), (0.0, 0xFFFF), (NAN, 0x0010), (-3.0, 0xFFEF)):
        regions = [obj({0x68: radius, 8: ("h", flags), 0x94: 0x77, 0x90: 0x88}), (SPAWN, blob(0x40)), (0x9C8870, image(0x9C8870, 4)), (0xB34220, image(0xB34220, 4))]
        stubs = [Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(0x00663370, 142, regions, stubs, stack=[PARENT, SPAWN]))
    for player in (0, player_ptr(1)):
        for toggle in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF, 0x100):
            for dist in (50.0, 150.0):
                if not player and (toggle or dist != 50.0):
                    continue
                vectors.append(toggle_vector(player, toggle, 10.0, dist))
    for radius in (0.0, 9.99, 10.0, NAN, float("inf"), -10.0, 1e20):
        for dist in (100.0, 99.99, NAN, float("inf"), 0.0):
            for toggle in (0, 1):
                if radius not in (10.0, NAN) and dist != 100.0:
                    continue
                vectors.append(toggle_vector(player_ptr(0), toggle, radius, dist))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The switch color marker.

def marker_update_vector(state, count, first, switches, heading=0x1234, size=2.5, color=0xFF123456):
    """One run of the marker's update (+0x90 state, +0x94 count, +0x98 first switch id)."""
    regions = [obj({0x90: state, 0x94: count, 0x98: first, 0x9C: size, 0xA0: color, 0x60: heading})]
    stubs = [Stub(0x00816EEC, args=1, ret=list(switches)), Stub(0x00805804, args=6, deref=[(0, 12)])]
    return run(0x00663468, 213, regions, stubs)


def marker_read_vector(mode, packed, size, color=0x00ABCDEF, entry=0x00663540):
    """One run of the set data reader."""
    regions = [obj({0x84: mode, 0x88: packed, 0x8C: color, 0x68: size, 0x90: 0x77, 0x94: 0x78, 0x98: 0x79, 0x9C: 0x7A, 0xA0: 0x7B}), (0x939070, image(0x939070, 4))]
    return run(entry, 152, regions)


def marker_vectors():
    """The destructors, the update, the set data reader, the constructor and the tuning initializer."""
    vectors = []
    for flags in FLAGS:
        vectors.append(run(0x006630D8, 33, [obj({0: 0x11111111})], entity_destroy_stubs(), stack=[flags]))
    vectors.append(run(0x006630FC, 77, [obj({0: 0x11111111})], entity_destroy_stubs()))
    for count in (0, 0xFFFFFFFF, 0x80000000):
        vectors.append(marker_update_vector(0, count, 5, [1]))
    for count in (1, 2, 3, 12):
        for switches in ([1] * 12, [0] * 12, [1, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1], [1] * 11 + [0], [0x100, 1, 1], [0x101] * 12, [0xFF, 1, 1], [1, 1, 0x200]):
            vectors.append(marker_update_vector(0, count, 5, switches))
    for first in (0, 0xFFFE, 0xFFFF, 0x10000, 0xFFFFFFFF, 0x12345678):
        vectors.append(marker_update_vector(0, 3, first, [1, 1, 1]))
    for state in (1, 2, 0xFFFFFFFF, 0x80000000, 0x100):
        for color in (0xFF123456, 0, 0xFFFFFFFF):
            if state not in (1,) and color != 0xFF123456:
                continue
            vectors.append(marker_update_vector(state, 3, 5, [1, 1, 1], color=color))
    for heading in (0, 0xFFFF, 0x10000, 0x12345678):
        vectors.append(marker_update_vector(1, 3, 5, [1], heading=heading))
        vectors.append(marker_update_vector(0, 2, 5, [1, 1], heading=heading))
    for size in (0.0, 1.0, 1e9, -1.0, -0.0, NAN, float("inf"), float("-inf"), 0x7F7FFFFF, 0x00000001):
        vectors.append(marker_update_vector(1, 3, 5, [1], size=size))
    # The set data reader.
    for mode in (0, 1, 2, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0x100):
        vectors.append(marker_read_vector(mode, 0x00050010, 2.0))
    for packed in (0, 0x00010001, 0x000C00FF, 0x000B0010, 0x000D0010, 0xFFFF0010, 0x80000010, 0x7FFF00FF, 0x0005FFFF, 0x0005FFF0, 0x000500F3, 0x000500F2, 0x00000100, 0x00FF0000):
        vectors.append(marker_read_vector(1, packed, 3.5))
    for size in (0.0, 2.0, -2.0, -0.0, 1e30, NAN, float("inf"), float("-inf"), 0x80000000, 0x00000001):
        vectors.append(marker_read_vector(0, 0x00020005, size))
    for color in (0, 0xFFFFFFFF):
        vectors.append(marker_read_vector(0, 0x00020005, 1.0, color=color))
    for flags in (0, 0x0010, 0xFFEF, 0xFFFF):
        for size in (2.0, NAN):
            regions = [obj({0x68: size, 0x84: 1, 0x88: 0x00070040, 0x8C: 0x55, 8: ("h", flags)}), (SPAWN, blob(0x40)), (0x9C8874, image(0x9C8874, 4)), (0xB3424C, image(0xB3424C, 4)),
                       (0x939070, image(0x939070, 4))]
            stubs = [Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]
            vectors.append(run(0x00663654, 131, regions, stubs, stack=[PARENT, SPAWN]))
    vectors.append(run(0x006636D8, 31, [(0xA8FAC0, bytes([0xEE]) * 0x10)]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The falling streak field and spawner.

RANDS = [0, 32767, 1, 16384, 0x7FFFFFFF, 12345, 0xFFFFFFFB, 0x80000000, 3, 30000, 8192, 77, 500, 24576, 10, 0xFFFFFFFF]
TRIGS = [0.5, -0.25, 1.0, 0.0, -1.0, 0.75, 1e-3, -0.9, 0.3, NAN, 123.0, -0.0, 0.125, 2.0, -3.5, 0.6]


def scatter_stubs(rands=RANDS, sines=TRIGS, cosines=TRIGS[::-1]):
    """The random, sine and cosine stubs the scatter runs against."""
    return [WrapStub(0x008587A5, ret=list(rands)), WrapStub(0x0082DCBC, regs=("ecx",), st0=True, ret=bits(sines)), WrapStub(0x0082DDD8, regs=("ecx",), st0=True, ret=bits(cosines))]


def camera_regions(x=100.0, y=-20.0, z=50.0, angle=0x1000):
    """The camera and the global that points at it."""
    return [(0xA48A54, dword(CAMERA)), (CAMERA, blob(0x200, {0x178: x, 0x17C: y, 0x180: z, 0x194: angle}))]


def constant_regions(extra=0):
    """The scatter's float constants (0x00939098..0x009390C7) from the image."""
    return [(0x939098, image(0x939098, 0x30 + extra))]


def field_region(count, cells=None, base=FIELD):
    """A falling streak field of 0x220 bytes with the streak count at +0x21C."""
    cell = {0x21C: count, 8: ("h", 0x1000)}
    cell.update(cells or {})
    return base, blob(0x220, cell)


def entry_cells(index, active, x, y, z, vx, vy, vz, floor, base=0x1C):
    """The cells of streak index (active word, position, velocity, floor)."""
    start = base + 0x20 * index
    return {start: active, start + 4: x, start + 8: y, start + 0xC: z, start + 0x10: vx, start + 0x14: vy, start + 0x18: vz, start + 0x1C: floor}


def scatter_vector(count, rands=RANDS, sines=TRIGS, cosines=TRIGS[::-1], camera=None):
    """One run of the scatter over a field of count streaks."""
    regions = [field_region(count)] + camera_regions(**(camera or {})) + constant_regions()
    return run(0x00663964, 376, regions, scatter_stubs(rands, sines, cosines), ecx=FIELD)


def update_streak_vector(entries, count=None):
    """One run of the update over streaks given as (active, y, floor) tuples."""
    cells = {}
    for index, (active, y, floor) in enumerate(entries):
        cells.update(entry_cells(index, active, 1.0 + index, y, 3.0, 0.5, -1.0, 0.25, floor))
    regions = [field_region(len(entries) if count is None else count, cells)]
    return run(0x006637AC, 114, regions, [Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)])], ecx=FIELD)


def draw_vector(entries, dists, lengths=(2.0,), limit=None):
    """One run of the draw over streaks given as (active, x, y, z, vx, vy, vz) tuples."""
    cells = {}
    for index, (active, x, y, z, vx, vy, vz) in enumerate(entries):
        cells.update(entry_cells(index, active, x, y, z, vx, vy, vz, -20.0))
    regions = [field_region(len(entries), cells), (0x9C889C, dword(RECORD) + bytes([0x11]) * 12), (RECORD, bytes([0xEE]) * 0x40), (0x9390C4, image(0x9390C4, 4))] + camera_regions()
    stubs = [Stub(0x007A902C), Stub(0x007A9044), DebugPrintStub(), Stub(0x0078EA50, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits(dists)),
             Stub(0x0082DF08, regs=("ecx",), deref=[("ecx", 12)], st0=True, ret=bits(lengths)), Stub(0x0082F9C4, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
             Stub(0x0082C07C, args=3, deref=[(0, 16)])]
    return run(0x00663820, 324, regions, stubs, ecx=FIELD)


def streak_field_vectors():
    """The destructors, the constructor, the update, the draw and the scatter."""
    vectors = []
    for flags in FLAGS:
        vectors.append(run(0x006636F8, 33, [obj({0: 0x11111111})], base_destroy_stubs(), stack=[flags]))
    vectors.append(run(0x0066371C, 77, [obj({0: 0x11111111})], base_destroy_stubs()))
    for count in (0, 1, 2, 5, 15, 16, 17, 0x24, 0xFFFFFFFF, 0x80000000):
        regions = [field_region(0x77), (0x9C8878, image(0x9C8878, 4))] + camera_regions() + constant_regions()
        vectors.append(run(0x0066376C, 63, regions, scatter_stubs() + [Stub(0x008193CC, regs=("ecx",), args=1, pop=4)], ecx=FIELD, stack=[PARENT, count]))
    # The scatter alone: counts, random values, camera angles.
    for count in (0, 1, 2, 3, 16):
        vectors.append(scatter_vector(count))
    for shift in range(1, 5):
        vectors.append(scatter_vector(3, rands=RANDS[shift:] + RANDS[:shift], sines=TRIGS[shift:] + TRIGS[:shift], cosines=TRIGS[::-1][shift:] + TRIGS[::-1][:shift]))
    for angle in (0, 0xFFFF, 0x10000, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x1234):
        vectors.append(scatter_vector(2, camera={"angle": angle}))
    for camera in ({"x": 0.0, "y": 0.0, "z": 0.0}, {"x": -1e9, "y": 1e9, "z": 3e38}, {"x": NAN, "y": NAN, "z": NAN}, {"x": float("inf"), "y": float("-inf"), "z": 0.5}):
        vectors.append(scatter_vector(2, camera=camera))
    vectors.append(scatter_vector(2, rands=[0], sines=[0.0], cosines=[1.0]))
    vectors.append(scatter_vector(2, rands=[0x7FFFFFFF, 0x80000000, 1, 2, 3], sines=[0.5], cosines=[0.5]))
    # The update.
    for entries in ([], [(0, 5.0, 0.0)], [(1, 5.0, -20.0)], [(1, -25.0, -20.0)], [(1, -20.0, -20.0)], [(1, NAN, -20.0)], [(1, 5.0, NAN)], [(1, 5.0, -20.0), (0, 1.0, 0.0), (1, -30.0, -20.0)],
                    [(1, -30.0, -20.0), (1, -30.0, -20.0)], [(0, 5.0, 0.0), (0, 5.0, 0.0)], [(2, 5.0, 0.0), (0xFFFFFFFF, 6.0, 0.0)], [(1, 1e30, 0.0)], [(1, float("-inf"), -20.0)],
                    [(1, -19.99, -20.0)] * 16, [(1, -21.0, -20.0)] * 16, [(1, -21.0, -20.0)] * 15 + [(1, 3.0, -20.0)]):
        vectors.append(update_streak_vector(entries))
    for flags in (0, 1, 0xFFFE, 0xFFFF):
        cells = {8: ("h", flags)}
        cells.update(entry_cells(0, 1, 1.0, -30.0, 3.0, 0.5, -1.0, 0.25, -20.0))
        regions = [field_region(1, cells)]
        vectors.append(run(0x006637AC, 114, regions, [Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)])], ecx=FIELD))
    # The draw.
    one = (1, 10.5, 20.5, 30.5, 1.0, -2.0, 3.0)
    for entries, dists in (([], [0.0]), ([(0, 1.0, 2.0, 3.0, 1.0, 1.0, 1.0)], [0.0]), ([one], [0.0]), ([one], [89999.0]), ([one], [90000.0]), ([one], [90001.0]), ([one], [NAN]),
                           ([one], [float("inf")]), ([one], [-1.0]), ([one, (0, 1.0, 2.0, 3.0, 4.0, 5.0, 6.0), (1, 7.5, 8.5, 9.5, 0.0, 0.0, 0.0)], [100.0, 1e9]),
                           ([one, one], [1e9, 100.0]), ([(2, 1.5, 2.5, 3.5, 4.5, 5.5, 6.5), (0xFFFFFFFF, 1.5, 2.5, 3.5, 4.5, 5.5, 6.5)], [100.0]), ([one] * 16, [100.0, 1e9, 5.0, NAN] * 4)):
        vectors.append(draw_vector(entries, dists))
    vectors.append(draw_vector([one], [100.0], lengths=(0.0,)))
    vectors.append(draw_vector([one], [100.0], lengths=(NAN,)))
    return vectors


def spawner_update_vector(countdown, mode, alloc):
    """One run of the spawner's update with the field constructed for real."""
    regions = [obj({0x1C: countdown}, 0x20), (0xACA334, dword(PARENT)), field_region(0x77, base=NEW), (0x9C8878, image(0x9C8878, 4))] + camera_regions() + constant_regions()
    stubs = [Stub(0x00807AC0, ret=mode), Stub(0x005CABA4, args=1, ret=alloc), Stub(0x008193CC, regs=("ecx",), args=1, pop=4)] + scatter_stubs()
    return run(0x00663B50, 217, regions, stubs)


def streak_spawner_vectors():
    """The destructors, the update, the factory and the constructor."""
    vectors = []
    for flags in FLAGS:
        vectors.append(run(0x00663ADC, 33, [obj({0: 0x11111111})], base_destroy_stubs(), stack=[flags]))
    vectors.append(run(0x00663B00, 77, [obj({0: 0x11111111})], base_destroy_stubs()))
    for countdown in (5, 2, 1, 0x7FFFFFFF):
        vectors.append(spawner_update_vector(countdown, 0, NEW))
    for countdown in (0, 0xFFFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFE):
        for mode, alloc in ((0, NEW), (0x1E, NEW), (0x1F, NEW), (0x1D, NEW), (0xFFFFFFE2, NEW), (0x1E, 0), (0, 0)):
            if countdown not in (0, 0xFFFFFFFF) and (mode not in (0x1E,) or alloc == 0):
                continue
            vectors.append(spawner_update_vector(countdown, mode, alloc))
    for mode in (0, 1, 2, 5, 0xFFFFFFFF, 0x100):
        for alloc in (NEW, 0):
            regions = [(0xACA334, dword(PARENT)), (NEW, bytes([0xEE]) * 0x20), (0x9C88AC, image(0x9C88AC, 4))]
            stubs = [Stub(0x006DC358, ret=mode), Stub(0x005CABA4, args=1, ret=alloc), Stub(0x008193CC, regs=("ecx",), args=1, pop=4)]
            vectors.append(run(0x00663C2C, 119, regions, stubs))
    for countdown in (0, 7, 0xFFFFFFFF):
        regions = [obj({0x1C: countdown, 0: 0x55555555}, 0x20), (0x9C88AC, image(0x9C88AC, 4))]
        vectors.append(run(0x00663CA4, 42, regions, [Stub(0x008193CC, regs=("ecx",), args=1, pop=4)], stack=[PARENT]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The destructors of the objects at 0xB34500 and 0xB344A0.

def held_stubs(base):
    """The callees of the destructors (the base destructor differs)."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(base, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def destructor_vectors():
    """The two deleting destructors and the two destructors."""
    vectors = []
    for flags in FLAGS:
        vectors.append(run(0x00663CD0, 33, [obj({0: 0x11111111, 0xD8: CHILD}, 0x120), (CHILD, blob(0x20, {8: ("h", 0x1000)}))], held_stubs(0x006131F4), stack=[flags]))
        vectors.append(run(0x00663D80, 33, [obj({0: 0x11111111})], held_stubs(0x0063323C), stack=[flags]))
    for child_word in (0, 1, 0x1000, 0xFFFE, 0xFFFF):
        vectors.append(run(0x00663CF4, 138, [obj({0: 0x11111111, 0xD8: CHILD}, 0x120), (CHILD, blob(0x20, {8: ("h", child_word)}))], held_stubs(0x006131F4)))
    vectors.append(run(0x00663CF4, 138, [obj({0: 0x11111111, 0xD8: 0}, 0x120)], held_stubs(0x006131F4)))
    vectors.append(run(0x00663DA4, 102, [obj({0: 0x11111111})], held_stubs(0x0063323C)))
    return vectors
