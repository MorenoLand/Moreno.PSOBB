"""Batch 199, tag w: 0x00632000..0x00632F80, the monument loader, the rainbow (niji) and rotating floor (yukakaiten) field objects and the field entity destructor chains."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
PLAYER = 0x40300000
REC = 0x40310000
SLOT = 0x40311000
TABLE = 0x40320000
ARCH = 0x40400000
TBL = 0x40401000
MODEL = 0x40402000
TEX = 0x40403000
PTR = 0x40404000
MOTION = 0x40405000
INFO = 0x40406000
CHILD = 0x40407000
GRAND = 0x40408000
CHILD_INFO = 0x40409000
GRAND_INFO = 0x4040A000

NIJI_VTABLE = 0xB2B2D0
YUKA_VTABLE = 0xB2B3A0

IMAGE = {}


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("f", float) or bytes."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def cells(*pairs):
    """The extra values the test host replays."""
    return {name: ([bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values] if isinstance(values, (list, tuple)) else values)
            for name, values in pairs}


def image(address, size):
    """A region copied from the image."""
    return address, bytes(IMAGE["read"](address, size))


def stubs():
    """Every callee of the batch's functions."""
    return [
        Stub(0x006131F4, regs=("ecx",)), Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1),
        Stub(0x005CABA4, args=1), Stub(0x004F7C84), Stub(0x0061345C, regs=("ecx",)), Stub(0x007B4D18, args=1),
        Stub(0x007A9180, args=2, st0=True, deref=[(0, 12), (1, 12)]), Stub(0x0082D7B0), Stub(0x0082DA80),
        Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082E9E4, regs=("ecx", "edx")),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00830C04, regs=("ecx", "edx")),
        Stub(0x00831290, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1),
        Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x00831758, regs=("ecx",)), Stub(0x0082D710, args=1, deref=[(0, 16)]),
        Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x008581C5, args=1), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
        Stub(0x00807AC0), Stub(0x006BB100, args=1), Stub(0x006BB254, args=1), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)),
        Stub(0x007B4AEC, regs=("ecx",)), Stub(0x0063323C, regs=("ecx",)), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[1]),
    ]


NAMES = {0x004F7C84: "paused", 0x007B4D18: "player", 0x007A9180: "distances", 0x00807AC0: "area", 0x006BB254: "flags",
         0x008581C5: "allocation", 0x005CABA4: "allocation", 0x007BA468: "check"}


def run(read, entry, size, obj=None, ecx=OBJ, stack=(), globals_=(), regions=(), vtable=NIJI_VTABLE, **values):
    """One vector; values name lists the stubs of NAMES return (paused, player, distances, area, flags, allocation, check)."""
    returns = {}
    extra = {}
    for ident, name in NAMES.items():
        if name in values:
            data = values[name]
            data = list(data) if isinstance(data, (list, tuple)) else [data]
            returns[ident] = [bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in data]
            extra[name] = returns[ident]
    stub_list = []
    for stub in stubs():
        if stub.ident in returns:
            stub = Stub(stub.ident, args=stub.args, regs=stub.regs, ret=returns[stub.ident], pop=stub.pop, deref=stub.deref,
                        fills=stub.fills, st0=stub.st0)
        stub_list.append(stub)
    memory = [obj] if obj else []
    memory += [image(vtable, 0x40)] + list(globals_) + list(regions)
    return scenario(read, entry, size, memory, stub_list, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def dwords(**cells_):
    """Dword globals as regions, given as ADDR_hex=value keyword pairs."""
    return [(int(name, 16), dword(value)) for name, value in cells_.items()]


def obj_of(fields=(), size=0x100, vtable_value=NIJI_VTABLE):
    """An object image."""
    base = [(0, vtable_value), (4, 0x11223344), (0x24, 0x40510000), (0x34, MODEL), f(0x38, 1.5), f(0x3C, 3.5), f(0x40, -3.0),
            (0x5C, 0x1000), (0x60, 0x2000), (0x64, 0x3000), f(0x68, 30.0), f(0x6C, 200.0), f(0x70, 100.0), (0x80, SLOT),
            (0x84, 600), (0x8C, 300), (0xAC, 7), (0xC0, 0x111), (0xC4, 0x222)]
    return OBJ, build(size, base + list(fields))


def archive_regions(frames=31, draw_height=0x4321):
    """The archive, its tables, the model tree and the motion the constructors and draws read."""
    return [(ARCH, build(0x440, [(0x42C, TBL), (0x430, PTR)], 0x31)), (TBL, build(0x20, [(8, MODEL), (0xC, TEX)], 0x32)),
            (MODEL, build(0x40, [(4, INFO), (0x2C, CHILD)], 0x33)), (INFO, build(0x20, [(0x14, draw_height)], 0x34)),
            (CHILD, build(0x40, [(4, CHILD_INFO), (0x2C, GRAND)], 0x35)), (GRAND, build(0x40, [(4, GRAND_INFO)], 0x36)),
            (CHILD_INFO, build(0x10, [], 0x37)), (GRAND_INFO, build(0x10, [], 0x38)), (TEX, build(0x10, [], 0x39)),
            (PTR, build(0x10, [(4, MOTION)], 0x3A)), (MOTION, build(0x20, [(4, frames)], 0x3B))]


# ------------------------------------------------------------------------------------------------ the monument

def monument_vectors(read):
    """The monument loader, defaults and progress update."""
    vectors = [run(read, 0x00632114, 31, globals_=[(0xA8F004, fill(12, 0x5A))])]
    for area, allocation in ((4, ARCH), (7, ARCH), (0, ARCH), (3, ARCH), (5, ARCH), (-1, ARCH), (4, 0), (7, 0), (0xFF, 0)):
        vectors.append(run(read, 0x00632134, 320, globals_=dwords(A8F010=0x12345678), area=area, allocation=allocation))
    window = (TABLE, build(0x10, [], 0x66))

    def table_for(index):
        """The table global placing the entry of a valid index at the 16-byte window."""
        return dwords(AB02BC=(TABLE - (index * 4 if 0 <= index <= 0xB9F else 0)) & 0xFFFFFFFF), [window]

    for state in (2, 1, 0, 3, 0xFFFF, 0x8000, 0x7FFF):
        for flags in ([0, 1, 1, 1], [1, 0, 0, 0], [1, 1, 0, 0], [1, 1, 1, 0], [0, 1, 1, 0], [0, 0, 0, 0]):
            record = (REC, build(0x10, [h(0, state), h(2, 0x1357 + state)], 0x44))
            vectors.append(run(read, 0x00632060, 179, obj=obj_of([(0xD0, 0x30), (0x80, SLOT)], vtable_value=0xB2B200),
                               stack=[REC, 0xAAAA5555], globals_=table_for(5)[0], regions=[record, (SLOT, build(0x10, [h(4, 5)], 0x45))] + [window],
                               flags=flags))
    for index in (0, 1, 0xB9F, 0xBA0, 0x7FFF, 0xFFFF, 0x8000, 0x8001):
        record = (REC, build(0x10, [h(0, 1), h(2, 0x2468 + index)], 0x44))
        vectors.append(run(read, 0x00632060, 179, obj=obj_of([(0xD0, 0x30), (0x80, SLOT)]), stack=[REC, 0], globals_=table_for(index)[0],
                           regions=[record, (SLOT, build(0x10, [h(4, index)], 0x45))] + [window], flags=[0, 0, 0, 0]))
    record = (REC, build(0x10, [h(0, 2), h(2, 0x2468)], 0x44))
    vectors.append(run(read, 0x00632060, 179, obj=obj_of([(0xD0, 0x30), (0x80, 0)]), stack=[REC, 0], globals_=table_for(0)[0],
                       regions=[record] + [window], flags=[1, 1, 1]))
    return vectors


# ------------------------------------------------------------------------------------------------ the rainbow

NIJI_ARCHIVE = 0xA8F024
NIJI_GLOBALS = dict(A8F024=ARCH, ACA350=0x40880000, A9C4F4=0x11112003, AF034C=0x1234, AAB518=0xA5A5A5A5)


def niji_globals(**overrides):
    """The globals of the rainbow functions."""
    return dwords(**dict(NIJI_GLOBALS, **overrides)) + [image(0x9C61A4, 4), image(0x9FF9B0, 16)]


def niji_vectors(read):
    """The rainbow."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x00632274, 33, obj=obj_of(), stack=[flags], globals_=niji_globals()))
    vectors.append(run(read, 0x00632298, 77, obj=obj_of()))
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(run(read, 0x006322E8, 30, globals_=niji_globals(A8F024=archive)))
    for allocation in (0, OBJ):
        vectors.append(run(read, 0x00632308, 0x7B, obj=obj_of([(0x84, 5), (0x8C, 6)], vtable_value=0xDEADBEEF), stack=[0x40990000],
                           globals_=niji_globals(), regions=archive_regions(), allocation=allocation))
    spawn_params = ((600, 300), (0, 0), (1024, 40000), (-1024, -40000), (0x7FFFFFFF, 0x7FFFFFFF), (-0x80000000, -0x80000000),
                    (-30720, 5), (-30719, -1), (1, 1), (30720, 0))
    for first, second in spawn_params:
        vectors.append(run(read, 0x00632384, 186, obj=obj_of([(0x84, first), (0x8C, second), (0xCC, 0x77), f(0x68, 1.0), f(0x6C, 2.0), f(0x70, -3.0)],
                                                          vtable_value=0xDEADBEEF),
                           stack=[0x40880000, 0x40990000], globals_=niji_globals(), regions=archive_regions()))
        vectors.append(run(read, 0x00632440, 78, obj=obj_of([(0x84, first), (0x8C, second)]), globals_=niji_globals()))
    # The proximity check.
    for slot_word in (0x11112003, 0, 7):
        for player in (0, PLAYER):
            for distance in (0.0, 99.9, 100.0, 100.1, float("inf"), float("nan"), -5.0):
                if player == 0 and distance != 0.0:
                    continue
                vectors.append(run(read, 0x00632678, 61, obj=obj_of(), stack=[bits(100.0), 0x5555], globals_=niji_globals(A9C4F4=slot_word),
                                   regions=[(PLAYER, build(0x60, [f(0x38, 1.0), f(0x3C, 2.0), f(0x40, 3.0)], 0x77))], player=player, distances=distance))
    for range_ in (0.0, float("nan"), float("-inf"), 1e30):
        vectors.append(run(read, 0x00632678, 61, obj=obj_of(), stack=[bits(range_)], globals_=niji_globals(),
                           regions=[(PLAYER, build(0x60, [], 0x77))], player=PLAYER, distances=100.0))
    # The update: near and far with every clamp.
    cases = [(-0.5, 0.25), (-0.1, 0.25), (-0.5, 0.75), (-1.0, 0.0), (0.0, 0.5), (-0.99, 0.05), (-0.25, 0.25), (-0.25, 0.2500001),
             (float("nan"), 0.5), (-0.5, float("nan")), (-0.5, float("inf")), (-0.5, -0.25), (0.5, 0.25), (-2.0, 0.5), (-0.0, 0.0)]
    for fade, step in cases:
        for player, distance in ((PLAYER, 10.0), (PLAYER, 1e9), (0, 0.0)):
            vectors.append(run(read, 0x00632490, 128, obj=obj_of([f(0xCC, fade), f(0xC8, step), f(0xD0, 1000.0)]), globals_=niji_globals(),
                               regions=[(PLAYER, build(0x60, [], 0x77))], player=player, distances=distance))
    # The draw.
    for check in (0, 1, 5):
        for fade in (-0.5, -1.0, -1.5, 0.0, 0.5, float("nan"), float("-inf"), float("inf"), -0.999999):
            if check == 0 and fade != -0.5:
                continue
            for paused in (0, 1, 2):
                if paused and fade not in (-0.5, 0.0):
                    continue
                vectors.append(run(read, 0x00632510, 226, obj=obj_of([f(0xCC, fade), f(0xD4, 1.0), f(0xD8, 2.0), f(0xDC, 3.0)]),
                                   globals_=niji_globals(), check=check, paused=paused))
    vectors.append(run(read, 0x00632510, 226, obj=obj_of([f(0xCC, -0.25)]), globals_=niji_globals(AF034C=0xFFFFFFFF, AAB518=0), check=1, paused=0))
    vectors.append(run(read, 0x00632510, 226, obj=obj_of([f(0xCC, -0.25)]), globals_=niji_globals(AF034C=0x20, AAB518=0x55), check=1, paused=0))
    for allocation in (ARCH, 0):
        vectors.append(run(read, 0x006325F4, 131, globals_=niji_globals(A8F024=0x11112222), allocation=allocation))
    return vectors


# ------------------------------------------------------------------------------------------------ the rotating floor

YUKA_GLOBALS = dict(A8F030=ARCH, ACA350=0x40880000)


def yuka_globals(**overrides):
    """The globals of the rotating floor functions."""
    return dwords(**dict(YUKA_GLOBALS, **overrides)) + [image(0x9C61C8, 4)]


def yuka_vectors(read):
    """The rotating floor."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x006326B8, 33, obj=obj_of(vtable_value=YUKA_VTABLE), stack=[flags], globals_=yuka_globals(), vtable=YUKA_VTABLE))
    vectors.append(run(read, 0x006326DC, 77, obj=obj_of(vtable_value=YUKA_VTABLE), vtable=YUKA_VTABLE))
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(run(read, 0x0063272C, 30, globals_=yuka_globals(A8F030=archive), vtable=YUKA_VTABLE))
    for allocation in (0, OBJ):
        vectors.append(run(read, 0x0063274C, 0x7B, obj=obj_of([f(0x68, 45.0)], vtable_value=0xDEADBEEF), stack=[0x40990000],
                           globals_=yuka_globals(), regions=archive_regions(), vtable=YUKA_VTABLE, allocation=allocation))
    for frames in (31, 1, 0, 0xFFFFFFFF, 0x80000000, 0x80000001, 0x7FFFFFFF, 60):
        vectors.append(run(read, 0x006327C8, 277, obj=obj_of([f(0x68, 45.0), (0xB4, 5), (0xC8, 99)], vtable_value=0xDEADBEEF),
                           stack=[0x40880000, 0x40990000 + frames % 0x100], globals_=yuka_globals(),
                           regions=archive_regions(frames=frames, draw_height=0x4321 + frames % 0x100), vtable=YUKA_VTABLE))
    for speed in (0.0, 360.0, -360.0, 1.0, 100000.0, -100000.0, 1e30, float("nan"), float("inf"), 0.00001, 0.49, 0.5, 2.718281828, 5.5):
        vectors.append(run(read, 0x006327C8, 277, obj=obj_of([f(0x68, speed)], vtable_value=0xDEADBEEF), stack=[0x40880000, 0x40990000],
                           globals_=yuka_globals(), regions=archive_regions(), vtable=YUKA_VTABLE))
    for paused in (0, 1, 2):
        for angle, step in ((0, 0), (0x1000, 0x2000), (0xFFFFFFF0, 0x20), (0x7FFFFFFF, 1), (0x80000000, 0x80000000)):
            vectors.append(run(read, 0x006328E0, 22, obj=obj_of([(0xC8, angle), (0xCC, step)]), vtable=YUKA_VTABLE, paused=paused))
    for check in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(run(read, 0x006328F8, 152, obj=obj_of([(0xC8, 0x4444)], vtable_value=YUKA_VTABLE), regions=archive_regions(),
                           vtable=YUKA_VTABLE, check=check))
    for allocation in (ARCH, 0):
        vectors.append(run(read, 0x00632990, 131, globals_=yuka_globals(A8F030=0x11112222), vtable=YUKA_VTABLE, allocation=allocation))
    return vectors


# ------------------------------------------------------------------------------------------------ the destructor chains

DELETING = (0x00632A14, 0x00632A38, 0x00632A5C, 0x00632A80, 0x00632B5C, 0x00632BE8, 0x00632CC4, 0x00632D50, 0x00632DDC, 0x00632E68,
            0x00632EF4)
DESTRUCTORS = {0x00632B0C: 77, 0x00632C74: 77, 0x00632AA4: 102, 0x00632B80: 102, 0x00632C0C: 102, 0x00632CE8: 102, 0x00632D74: 102,
               0x00632E00: 102, 0x00632E8C: 102, 0x00632F18: 102}


def destructor_vectors(read):
    """The destructor chains."""
    vectors = []
    for entry in DELETING:
        for flags in (0, 1, 2, 3, 0xFFFFFFFF):
            vectors.append(run(read, entry, 33, obj=obj_of(vtable_value=0xDEADBEEF), stack=[flags]))
    for entry, size in sorted(DESTRUCTORS.items()):
        vectors.append(run(read, entry, size, obj=obj_of(vtable_value=0xDEADBEEF)))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("00632060_fs_monument.json", monument_vectors(read))
    write("00632274_fs_niji.json", niji_vectors(read))
    write("006326B8_fs_yukakaiten.json", yuka_vectors(read))
    write("00632A14_fs_destructors.json", destructor_vectors(read))
