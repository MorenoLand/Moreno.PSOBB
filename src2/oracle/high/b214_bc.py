"""Batch 214, tag bc: 0x00650790..0x00651644, the pulse blast object (vtable 0xB31260) and the ember drift object (vtable 0xB31458).

The pulse blast updates, draw, state helpers, factory (0x00650DF0, which the function table does not list), constructor, tuning/selection globals and
resource loader; the ember drift deleting destructor, destructor and update. 0x00650C24 and 0x00650CEC run the real 0x00651190, 0x00650C84 and
0x00650D24 inside the fixtures, and the factory runs the real constructor.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from unicorn.x86_const import UC_X86_REG_EAX, UC_X86_REG_ST0  # noqa: E402
from vectors import execute, extension_read, read_extended, write  # noqa: E402
from vectors_low import (FS_BASE, FS_SENTINEL, LOG, LOG_ENTRIES, LOG_ENTRY, LOG_SIZE, STUB_PAGE, STUBS, Stub,  # noqa: E402
                         dword, fill, scenario)

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
NEW = 0x40300000
ARCH = 0x40310000
PLAYER_VTABLE = 0x40400000
PLAYERS = [0x40410000, 0x40420000, 0x40430000]
PLAYER_FUNCTION = 0x00700010
STAGE = 0x40500000
LINK = 0x40510000
TABLE = 0x40600000
VT_BLAST = 0xB31260
VT_DRIFT = 0xB31458


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def float_scenario(read, entry, size, regions, stubs=(), ecx=0, stack=(), registers=None, **extra):
    """Like scenario, but also records the float the function leaves in st(0) as its dword ("st0")."""
    regions = [(address, bytes(data)) for address, data in regions]
    regions.append((FS_BASE, struct.pack("<I", FS_SENTINEL) + bytes(0x7C)))
    memory = list(regions) + [(LOG, bytes(LOG_SIZE))]
    by_ident = {}
    for index, stub in enumerate(stubs):
        page = STUBS + STUB_PAGE * index
        memory.append((page, stub.code(page)))
        memory.append((stub.ident, b"\xe9" + struct.pack("<i", page - (stub.ident + 5))))
        by_ident[stub.ident & 0xFFFFFFFF] = stub
    values = dict(registers or {})
    values.setdefault("ecx", ecx)
    values.setdefault("edx", 0)
    machine, captured = execute(read, None, entry, size, stack, values, memory,
                                [(a, len(d)) for a, d in regions] + [(LOG, LOG_SIZE)], fs_base=FS_BASE, count=1000000)
    log = bytes(captured[LOG])
    calls, frame = [], {}
    for k in range(struct.unpack_from("<I", log, 0)[0]):
        raw = log[0x100 + LOG_ENTRY * k: 0x100 + LOG_ENTRY * (k + 1)]
        calls.append(by_ident[struct.unpack_from("<I", raw, 0)[0]].line(raw, frame))
    result = read_extended(extension_read(machine, UC_X86_REG_ST0))
    vector = {"entry": entry, "ecx": values["ecx"], "edx": 0, "stack": [v & 0xFFFFFFFF for v in stack]}
    vector.update(extra)
    vector["st0"] = fb(result)
    vector["eax"] = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    vector["regions"] = [[a, d.hex()] for a, d in regions]
    vector["after"] = [[a, bytes(captured[a]).hex()] for a, _ in regions]
    vector["calls"] = calls
    return vector


IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00650790_pulse_blast_update.json", update_vectors(read))
    write("00650B58_pulse_blast_state.json", state_vectors(read))
    write("00650DF0_pulse_blast_construct.json", construct_vectors(read))
    write("006511AC_ember_drift.json", drift_vectors(read))


def blast_vtable():
    """The pulse blast vtable region (slots 0x14, 0x24 and 0x5C are read)."""
    return VT_BLAST, image(VT_BLAST, 0x80)


def blast_object(cells=None, size=0x380):
    """A pulse blast object image."""
    base = {0x00: VT_BLAST, 0x1C: 0x1234, 0x24: 0x40700000, 0x30: 0x11110000, 0x34: 0x40710000, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234,
            0x64: ("h", 3), 0x80: 0, 0x8C: 7, 0x2B8: -5.0, 0x334: ("h", 9), 0x340: ("h", 4), 0x348: 50.0, 0x34C: 400.0, 0x368: 0, 0x36C: 1.0,
            0x378: 3, 0xC0: 0x41B00000, 0xF8: 0x40720000}
    base.update(cells or {})
    return OBJ, blob(size, base)


def player_regions(base, flags=0, group=0x5, position=(10.0, 0.0, 20.0)):
    """The cells of a player the update reads: the vtable pointer, the flags and position, and the group."""
    return [(base, dword(PLAYER_VTABLE)), (base + 0x30, blob(0x20, {0: flags, 8: position[0], 0xC: position[1]})), (base + 0x3F0, dword(group))]


def player_vtable():
    """The vtable of the players (slot 0x60 holds the hit function)."""
    return PLAYER_VTABLE, blob(0x70, {0x60: PLAYER_FUNCTION})


# ----------------------------------------------------------------------------------------------------------------------
# The updates and the draw.

def update_stubs(players=(), distances=(), area=0):
    """The callees of the two updates (0x00651190 runs for real)."""
    return [Stub(0x007AA094, regs=("ecx",)), Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x0068D5A8, args=1, ret=list(players) or [0]),
            Stub(0x007A9180, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits(distances) or [0]), Stub(0x00807AC0, ret=area),
            Stub(0x00814298, args=4, deref=[(1, 12)]), Stub(PLAYER_FUNCTION, regs=("ecx",), args=6, pop=0x18, st0=True)]


def update_vector(timer, divisor=3, area=0, radius=400.0, limit=50.0, count=0, players=(), distances=(), extra_regions=()):
    """One run of the 0x00650790 update."""
    obj = blast_object({0x2B8: timer, 0x378: divisor, 0x34C: radius, 0x348: limit})
    regions = [obj, (0xAAE168, dword(count)), (0xAAFCA0, dword(0x5))] + list(extra_regions)
    return float_free(0x00650790, 687, regions, update_stubs(players, distances, area), players=list(players), distances=bits(distances), area=area)


def float_free(entry, size, regions, stubs=(), ecx=OBJ, stack=(), **extra):
    """A scenario with the x87 control word the original runs with."""
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def update_vectors(read):
    """The schedule update, the repeater update and the draw."""
    vectors = []
    # The marks 10, 12, 14 and 40 with the sound of each area, and an unordered timer.
    for area in (0x10, 0x16, 0x17, 0x1B, 0x1C, 0x21, 0x22, 0x23, 0x24, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        vectors.append(update_vector(10.0, area=area))
    for timer in (12.0, 14.0, 40.0, 11.0, 13.0, 39.5):
        vectors.append(update_vector(timer))
    vectors.append(update_vector(NAN, area=0x22))
    # The periodic phase: every combination of timer and divisor around the 14 and 60 limits.
    timers = (-1.0, 0.0, 13.9, 14.5, 15.0, 20.0, 21.0, 24.0, 28.0, 30.0, 59.0, 59.9, 60.0, 61.0, 63.0, 66.0, 70.0, 1e10, 3e9, 4294967296.0,
              1e30, -1e30, float("inf"), float("-inf"), 9.223372036854776e18)
    for timer in timers:
        vectors.append(update_vector(timer))
    for timer in (20.0, 24.0, 28.0, 30.0, 60.0, 70.0):
        for divisor in (1, 7, 30):
            vectors.append(update_vector(timer, divisor=divisor))
    # The area hit loop: the count, and every condition of each player.
    for count in (0, 0xFFFFFFFB, 0xFFFFFFFF, 0x80000000):
        vectors.append(update_vector(-5.0, count=count))
    vectors.append(update_vector(-5.0, count=1, players=[0]))
    for distance in (0.0, 399.0, 400.0, 401.0, float("inf"), NAN):
        vectors.append(update_vector(-5.0, count=1, players=[PLAYERS[0]], distances=[distance],
                                     extra_regions=player_regions(PLAYERS[0]) + [player_vtable()]))
    vectors.append(update_vector(-5.0, radius=0.0, count=1, players=[PLAYERS[0]], distances=[0.0],
                                 extra_regions=player_regions(PLAYERS[0]) + [player_vtable()]))
    for flags, group in ((1, 5), (0x80000001, 5), (0x80000000, 5), (0xFFFFFFFE, 5), (0, 6), (1, 6), (0, 0x80000005)):
        vectors.append(update_vector(-5.0, count=1, players=[PLAYERS[0]], distances=[100.0],
                                     extra_regions=player_regions(PLAYERS[0], flags, group) + [player_vtable()]))
    two = [PLAYERS[0], PLAYERS[1], PLAYERS[2]]
    regions = (player_regions(PLAYERS[0], 0, 5) + player_regions(PLAYERS[1], 1, 5) + player_regions(PLAYERS[2], 0, 5) + [player_vtable()])
    for count, players, distances in ((3, two, [100.0, 100.0, 100.0]), (3, [two[0], 0, two[2]], [500.0, 100.0]), (2, two, [100.0, 100.0]),
                                      (3, two, [500.0, 100.0, 100.0]), (3, [0, two[1], two[2]], [100.0, 100.0])):
        vectors.append(update_vector(-5.0, count=count, players=players, distances=distances, extra_regions=regions))
    # The end test of the timer against the limit (+0x348).
    for limit in (50.0, -5.0, -6.0, -4.0, NAN, float("inf")):
        vectors.append(update_vector(-5.0, limit=limit))
    # The repeater update.
    for timer in (-1.0, 0.0, 14.9, 15.0, 30.0, 59.0, 60.0, 60.5, 75.0, -15.0, NAN, 1e30):
        vectors.append(float_free(0x00650A40, 153, [blast_object({0x2B8: timer, 0x32E: ("h", 0x77), 0xB8: ("h", 0x66)})],
                                  [Stub(0x007AA094, regs=("ecx",)), Stub(0x0050B510, args=2, deref=[(0, 12)])]))
    # The draw.
    for check in (0, 1, 5, 0xFFFFFFFF, 0x12345678):
        for started, paused in ((0, 0), (1, 1), (0x80000000, 2), (1, 0xFFFFFFFF), (0, 1)):
            if check == 0 and (started, paused) != (0, 0):
                continue
            stubs = [Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80),
                     Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00831290, regs=("ecx",), deref=[("ecx", 12)]),
                     Stub(0x004F7C84, ret=paused), Stub(0x00831758, regs=("ecx",)), Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4)]
            vectors.append(float_free(0x00650ADC, 123, [blast_object({0x368: started}), blast_vtable()], stubs, check=[check], paused=[paused]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The state helpers.

def global_block(first_effect=0x230, second_effect=0x231, current=0x40320000, loaded=0x40330000, store_first=0x77, store_second=0x88):
    """The globals 0x00A8F640..0x00A8F668 as one region."""
    return 0xA8F640, blob(0x30, {0x0C: first_effect, 0x10: second_effect, 0x14: current, 0x18: store_first, 0x1C: store_second, 0x20: loaded})


def collider_table(lift=8.0):
    """The collider template table at 0x009C7868 (the second dword is the lift the path reads)."""
    data = bytearray(image(0x9C7868, 0x2C))
    struct.pack_into("<I", data, 4, fb(lift) if isinstance(lift, float) else lift)
    return 0x9C7868, bytes(data)


def state_vectors(read):
    """The path initialization, the stage setter, the start, the virtual helpers, the hit counter and the three global routines."""
    vectors = []
    # 0x00650B58: the offsets, the lifted heights and the limit word.
    for stages in (-32768, -1, 0, 1, 2, 3, 0x7FFF):
        vectors.append(float_free(0x00650B58, 202, [blast_object({0x64: ("h", stages)}), collider_table()]))
    for lift in (-3.5, 1e20, 0.1, 0.0, float("inf"), NAN, 3e-39):
        vectors.append(float_free(0x00650B58, 202, [blast_object({0x3C: 123456.789}), collider_table(lift)]))
    for height, a, b, d in ((1e10, 1e-3, 5.5, -1e9), (-0.0, 0.5, 0.25, 0.125), (1e30, 3e38, -3e38, 1.0), (16777217.0, 16777217.0, 0.1, 1.0)):
        vectors.append(float_free(0x00650B58, 202, [blast_object({0x3C: height, 0x68: a, 0x6C: b, 0x70: d, 0x8C: 0xFFFFFFFE}), collider_table(0.3)]))
    for frames in (0, 0xFFFFFFFC, 0xFFFFFFFD, 0x7FFFFFFF):
        vectors.append(float_free(0x00650B58, 202, [blast_object({0x8C: frames, 0x38: -0.0, 0x40: NAN}), collider_table()]))
    # 0x00650C24 with the real 0x00651190 and 0x00650C84.
    for index, (stage, limit, restart, started) in enumerate(((-5, 3, 0, 0), (0, 3, 0, 0), (3, 3, 0, 0), (4, 3, 0, 0), (0x7FFF, 0x7FFF, 0, 0), (-32768, -32768, 0, 5),
                                           (-5, 3, 1, 0), (0, 3, 1, 1), (3, 3, 1, 0), (4, 3, 1, 0), (4, 3, 0x80000000, 0), (2, 3, 1, 0xFFFFFFFF),
                                           (1, -32768, 1, 0), (-1, 0x7FFF, 7, 0))):
        mode = (index * 7) % 3
        start_stubs = [Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x00807DE4, ret=mode),
                       Stub(0x005C9874, args=3, deref=[(1, 12)]), Stub(0x008113BC, args=1)]
        regions = [blast_object({0x334: ("h", limit), 0x368: started, 0x340: ("h", 0x55)}), (STAGE, blob(8, {0: ("h", stage)})), global_block()]
        vectors.append(float_free(0x00650C24, 95, regions, start_stubs, stack=[STAGE, restart], mode=[mode]))
    # 0x00650C84.
    for started in (0, 1, 0xFFFFFFFF):
        for mode in (0, 1, 0xFFFF):
            if started and mode:
                continue
            stubs = [Stub(0x007B52EC, regs=("ecx",), args=2, pop=8), Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x00807DE4, ret=mode),
                     Stub(0x005C9874, args=3, deref=[(1, 12)]), Stub(0x008113BC, args=1)]
            vectors.append(float_free(0x00650C84, 96, [blast_object({0x368: started}), global_block(0x45, 0x46)], stubs, mode=[mode]))
    # 0x00650CE4.
    vectors.append(float_free(0x00650CE4, 8, [blast_object()], [], stack=[1, 2, 3, 4]))
    # 0x00650CEC and 0x00650D24 (the relay's slot 0x5C is the real hit counter).
    hit_stubs = [Stub(0x007B5038, regs=("ecx",), args=1, pop=4, deref=[(0, 4)])]
    for event in (0, 1, 2, 3, 4, 0x13, 5, 6, 0x12, 0x14, 0x113, 0xFFFFFFFF, 0x100000000 - 0x13):
        regions = [blast_object({0x1C: 0x1000, 0x340: ("h", 0x7FFF), 0x80: LINK}), blast_vtable(), (0xAB02BC, dword(TABLE)), (LINK, blob(8, {0: 0, 4: ("h", 2)})),
                   (TABLE + 8, blob(4, {0: 0xAAAA5555}))]
        vectors.append(float_scenario(read, 0x00650CEC, 56, regions, hit_stubs, ecx=OBJ, stack=[0x11, event, 0x22, 0x33, 0x44, 0x55], registers=dict(FPU)))
    for flag, counter, link, slot, high in ((0xFFF, 0, 1, 0, 0), (0x1000, 0, 1, 0, 0x1234), (0xFFFF, 0x7FFF, 1, 5, 0xFFFF), (0, 0, 1, 0, 0),
                                            (0x2000, 0xFFFF, 1, 0xB9F, 0x8000), (0x1000, 0x7FFE, 1, 1, 0x1), (0x1000, 5, 0, 0, 0),
                                            (0x1000, 5, 1, -1, 0), (0x1000, 5, 1, 0xBA0, 0), (0x1000, 5, 1, 0x7FFF, 0), (0x1000, 5, 1, -32768, 0),
                                            (0x8000, 0x8000, 1, 2, 0xBEEF)):
        link_address = LINK if link else 0
        entry = TABLE + 4 * slot if 0 <= slot <= 0xB9F else TABLE
        regions = [blast_object({0x1C: flag, 0x340: ("h", counter), 0x80: link_address}), (0xAB02BC, dword(TABLE)),
                   (LINK, blob(8, {0: 0, 4: ("h", slot)})), (entry, blob(4, {0: (high << 16) | 0x4321}))]
        vectors.append(float_scenario(read, 0x00650D24, 189, regions, hit_stubs, ecx=OBJ, stack=[0x66, 0x77], registers=dict(FPU)))
    # The three global routines and the timer reset.
    for archive in (0, 0x40320000):
        vectors.append(float_free(0x00650DE4, 11, [global_block(current=archive)], [], ecx=0))
    vectors.append(float_free(0x00650FB8, 31, [global_block()], [], ecx=0))
    for loaded, first, second in ((0x40330000, 0x230, 0x231), (0, 0x45, 0x46), (0xFFFFFFFF, 0, 0xFFFFFFFF)):
        vectors.append(float_free(0x00650FD8, 35, [global_block(loaded=loaded, store_first=first, store_second=second)], [], ecx=0))
    for timer in (-1.0, 10.0, NAN):
        vectors.append(float_free(0x00651190, 27, [blast_object({0x2B8: timer, 0x32E: ("h", 0x1234), 0xB8: ("h", 0x4321)})], []))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# Construction and loading.

def construct_stubs(allocation=NEW, model=0x40340000, textures=0x40350000):
    """The callees of the factory and the constructor (0x00650B58 runs for real)."""
    return [Stub(0x005CABA4, args=1, ret=allocation), Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=model), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=textures),
            Stub(0x007AA4C8, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B4F54, regs=("ecx",))]


def construct_regions(base, archive=ARCH, current=None, lift=8.0, type_name=0x009C7000):
    """The object, vtable, globals, archive and collider table the constructor reads."""
    return [(base, blob(0x380, {0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x30: 0x0000ABCD, 0x68: 2.0, 0x6C: 3.0, 0x70: 4.0, 0x8C: 9, 0x64: ("h", 2)})), blast_vtable(),
            (0xA8F654, dword(archive if current is None else current)), (0x9C7834, dword(type_name)), collider_table(lift),
            (ARCH, blob(0x440, {0x430: 0x40360000}))]


def construct_vectors(read):
    """The factory, the constructor and the resource loader."""
    vectors = []
    for allocation in (NEW, 0):
        for spawn in (0x40370000, 0):
            regions = construct_regions(NEW) + [(0xACA350, dword(0x5A5A4321))]
            vectors.append(float_free(0x00650DF0, 124, regions, construct_stubs(allocation), ecx=0, stack=[spawn], allocation=[allocation],
                                      models=[0x40340000], textures=[0x40350000]))
    for position, lift in (((1.5, -2.5, 3.25), 8.0), ((0.0, 0.0, 0.0), 0.0), ((-1e10, 1e10, 7.5), -3.5), ((1e30, 16777217.0, -0.0), 0.1),
                           ((NAN, NAN, NAN), 1e20), ((3.0, float("inf"), 5.0), 3e-39)):
        regions = construct_regions(OBJ, lift=lift)
        regions[0] = (OBJ, blob(0x380, {0x38: position[0], 0x3C: position[1], 0x40: position[2], 0x30: 0x0000ABCD, 0x68: 2.0, 0x6C: 3.0, 0x70: 4.0, 0x8C: 9,
                                        0x64: ("h", 2)}))
        vectors.append(float_free(0x00650E6C, 329, regions, construct_stubs()[1:], stack=[0x5A5A1234, 0x40370000], models=[0x40340000], textures=[0x40350000]))
    for motion, parent, spawn in ((0, 0, 0), (0xFFFFFFFF, 0xFFFFFFFF, 0x1), (0x12345678, 0x5A5A1234, 0xFFFFFFFF)):
        regions = construct_regions(OBJ)
        regions[-1] = (ARCH, blob(0x440, {0x430: motion}))
        vectors.append(float_free(0x00650E6C, 329, regions, construct_stubs(model=7, textures=9)[1:], stack=[parent, spawn], models=[7], textures=[9]))
    # The resource loader (a failed allocation reads the null archive and cannot be replayed).
    for mode in (0, 1, 0x1234, 0xFFFFFFFF):
        stubs = [Stub(0x00807DE4, ret=mode), Stub(0x008581C5, args=1, ret=ARCH), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
                 Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=0x40380000), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=0x40390000),
                 Stub(0x0060895C, args=6, deref=[(5, 14)])]
        regions = [global_block(0, 0, 0xFFFF, 0x1111, 0x2222, 0x3333), (ARCH, blob(0x440, {0x430: 0x403A0000})), (0x936B64, image(0x936B64, 0x10))]
        vectors.append(float_free(0x00650FFC, 404, regions, stubs, ecx=0, mode=[mode], new=[ARCH], models=[0x40380000], textures=[0x40390000]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The ember drift object.

def drift_vtable():
    """The ember drift vtable region (slot 0x24 is the draw check)."""
    return VT_DRIFT, image(VT_DRIFT, 0x40)


def drift_object(cells=None):
    """A ember drift object image (the loop reads the ids at +0xCC and the count at +0xDC)."""
    base = {0x00: VT_DRIFT, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x5C: 0x1111, 0x60: 0x2222, 0xC0: 100.0, 0xC4: -3.0, 0xC8: 5.0, 0xCC: 0x11, 0xD0: 0x22,
            0xD4: 0x33, 0xD8: 0x44, 0xDC: 0, 0xE0: 0, 0xE4: 0.0, 0xE8: 1.0, 0xEC: 3.0}
    base.update(cells or {})
    return OBJ, blob(0x100, base)


def drift_stubs(flags=(), distances=(), rands=(), check=1, transformed=(0, 0, 0)):
    """The callees of the ember drift update."""
    fills = [(0, b"".join(dword(v) for v in bits(transformed)))]
    return [Stub(0x00816EEC, args=1, ret=list(flags) or [0]), Stub(0x00836208, args=2, deref=[(0, 12), (1, 12)], st0=True, ret=bits(distances) or [0]),
            Stub(0x00814298, args=4, deref=[(1, 12)]), Stub(0x008144B0, args=5, deref=[(2, 12)]), Stub(0x0082D990, regs=("ecx",)),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082E9E4, regs=("ecx", "edx")),
            Stub(0x0082EAB8, regs=("ecx", "edx"), args=1, deref=[("edx", 12)], fills=fills, pop=4),
            Stub(0x00830AA0, regs=("ecx", "edx"), args=1, deref=[("edx", 12)], fills=fills, pop=4), Stub(0x0082DA80),
            Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x008587A5, ret=list(rands) or [0]),
            Stub(0x00651934, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x005771A4, regs=("ecx",))]


def drift_vector(cells=None, flags=(), distances=(), rands=(), check=1, transformed=(0.5, -0.25, 7.5)):
    """One run of the 0x0065124C update."""
    words = bits(transformed)
    return float_free(0x0065124C, 1016, [drift_object(cells), drift_vtable()], drift_stubs(flags, distances, rands, check, transformed), flags=list(flags),
                      distances=bits(distances), rands=list(rands), check=[check], transformed=words * 3)


def drift_vectors(read):
    """The deleting destructor, the destructor and the update."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000000, 0xFFFFFFFF):
        vectors.append(float_free(0x006511AC, 33, [drift_object()], [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x005770EC, regs=("ecx",)),
                                                    Stub(0x0066E298, regs=("ecx",)), Stub(0x005C2F74, args=1)], stack=[flags]))
    for _ in range(2):
        vectors.append(float_free(0x006511D0, 123, [drift_object({0: 0x12345678})], [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)),
                                                                                       Stub(0x005770EC, regs=("ecx",)), Stub(0x0066E298, regs=("ecx",))]))
    # The flag counting loop and the drift direction decision.
    for count, results in ((0, []), (1, [1]), (1, [0]), (2, [1, 1]), (2, [0, 1]), (3, [1, 0, 1]), (4, [1, 1, 1, 1]), (4, [0, 0, 0, 0]), (2, [0x101, 2]),
                           (2, [0x100, 0xFFFFFF01]), (3, [3, 1, 0x7F01]), (0xFFFFFFFF, []), (0x80000000, [])):
        for flags0, before in ((0, 0.0), (0xF, 5.0), (0x5, 1.0), (0x2000000, 2.5), (0x3000000, 0.0)):
            if count in (0xFFFFFFFF, 0x80000000) and flags0:
                continue
            vectors.append(drift_vector({0xDC: count, 0xE0: flags0, 0xE4: before}, flags=results, distances=[1000.0]))
    for before, step in ((0.0, 1.0), (10.0, 1.0), (1.0, 5.0), (-3.0, 1.0), (NAN, 1.0), (1e30, -1e30), (2.0, NAN), (1.0, float("inf"))):
        vectors.append(drift_vector({0xDC: 2, 0xE0: 0x0, 0xE4: before, 0xE8: step}, flags=[1, 1], distances=[1000.0]))
        vectors.append(drift_vector({0xDC: 2, 0xE0: 0x2000000, 0xE4: before, 0xE8: step}, flags=[0, 1], distances=[1000.0]))
    # Both drift branches against the accumulated amount (2.0 here), with both states of the sound latch, and the spark gates after a drift.
    for state in (0x0, 0x2000000):
        for distance in (0.0, 1.5, 2.0, 2.5, 100.0, NAN, float("inf"), -1.0):
            for latch in (0, 0x1000000):
                cells = {0xDC: 2, 0xE0: state | latch | 0x3, 0xE4: 1.0, 0xE8: 1.0, 0xEC: 3.0}
                vectors.append(drift_vector(cells, flags=[1, 1], distances=[distance], rands=[0, 12345, 54321], check=1))
        for blocked in (0, 0x8000000):
            for rand, check in ((0, 1), (13107, 1), (13108, 1), (32767, 1), (0xFFFFFFFF, 1), (0, 0), (5, 7)):
                cells = {0xDC: 2, 0xE0: state | blocked | 0x3, 0xE4: 1.0, 0xE8: 1.0, 0xEC: 3.0}
                vectors.append(drift_vector(cells, flags=[1, 1], distances=[100.0 if state else 1.5], rands=[rand, 12345, 54321], check=check))
    for ec, transformed in ((0.0, (0.0, 0.0, 0.0)), (-2.0, (1e10, -1e10, 0.1)), (1e30, (3.0, NAN, -0.0)), (3.0, (16777217.0, 0.3, 123456.789))):
        for state in (0x0, 0x2000000):
            cells = {0xDC: 1, 0xE0: state | 0x1, 0xE4: 0.0, 0xE8: 5.0, 0xEC: ec, 0x38: 123456.789, 0x3C: 1e-3, 0x40: -0.0}
            vectors.append(drift_vector(cells, flags=[1], distances=[1.0 if state == 0 else 9.0], rands=[100, 0x7FFF, -5 & 0xFFFFFFFF], transformed=transformed))
    for rand in (0x80000000, 0xFFFFFFFF, 0x7FFFFFFF, 3277):
        vectors.append(drift_vector({0xDC: 1, 0xE0: 0x1, 0xE8: 5.0}, flags=[1], distances=[1.0], rands=[rand, 0xFFFFFFFF, 0x80000000, 1]))
    return vectors
