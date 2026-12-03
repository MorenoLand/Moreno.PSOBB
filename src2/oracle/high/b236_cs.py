"""Batch 236, tag cs: 0x0067610C..0x00677033, the Episode 4 cactus field objects (bm_obj_ep4_sabotena.bml): the plain cactus (vtable 0xB36A80) and its archive resources, the breakable cactus
(vtable 0xB36D60) with its chunk spawner, and the needle burst (vtable 0xB36EC0), with the two factories at 0x0067612C and 0x00676ADC that the function table does not list.

The callees outside the range are logging stubs; the functions inside the range run for real (a factory runs its constructor, a step runs the chase step, the breakable cactus's hit and step run the burst factory).
The slot 5 function at the class vtables holds 0x007BA33C in the image, so the spawn record call is stubbed there; the vtable calls through made-up vtables are stubbed at made-up addresses.
Every float vector stays on quiet NaNs.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40400000
SPAWN = 0x40410000
RECORD = 0x40420000
MOTION = 0x40430000
HIT = 0x40440000
PARENT = 0x40700000
BURST = 0x40A00000
ARCH0 = 0x40510000
ARCH1 = 0x40520000
ARCH_PLAIN = 0x40530000
ARCH_BREAK = 0x40540000
TARGET = 0x40450000
SPRITE = 0x40460000
VT_OBJ = 0x40B00000
VT_PLAYER = 0x40900000
PLAYER = [0x40800000 + 0x1000 * i for i in range(4)]
FN_PLAYER = 0x0068A200
FN_TURN = 0x0068A300
FN_CHUNKS = 0x0068A400

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(fb(v)) for v in values))


def consts(*spans):
    """Image regions for (address, length) spans."""
    return [(address, image(address, length)) for address, length in spans]


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
        if stub.fills:
            extra["fill%08X" % stub.ident] = [data.hex() for _, data in stub.fills]
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0067610C_sabotena_plain_cactus.json", plain_vectors())
    write("006763B4_sabotena_breakable_cactus.json", breakable_vectors())
    write("006768B0_sabotena_breakable_spawn.json", breakable_spawn_vectors())
    write("00676460_sabotena_needle_burst.json", burst_vectors())


def ctor_stub(ident, args=1):
    """A thiscall stub that pops its arguments."""
    return Stub(ident, regs=("ecx",), args=args, pop=4 * args)


# ----------------------------------------------------------------------------------------------------------------------
# The plain cactus.

def plain_object(kind=1, count=7, scale=2.0, seed=0xEE):
    """The plain cactus object and the record it points at."""
    return [(OBJ, blob(0x344, {0x84: kind, 0x88: count, 0xA4: RECORD, 0x68: scale, 0x33C: 0x12345678}, seed)), (RECORD, blob(0x40, {0xC: 1.5, 0x10: -2.5}))]


def plain_globals(archive=ARCH_PLAIN):
    """The globals the plain cactus constructor reads."""
    return [words(0xACA354, PARENT), words(0xA8FF20, archive)] + consts((0x9C9B44, 4), (0xB36A94, 4))


def plain_stubs(alloc=OBJ, models=(0x1111, 0x2222), textures=(0x3333, 0x4444)):
    """The callees of the plain cactus factory and constructor."""
    return [Stub(0x5CABA4, args=1, ret=[alloc]), ctor_stub(0x770748), ctor_stub(0x7BA33C), ctor_stub(0x7B9A88, 2), Stub(0x7B4F54, regs=("ecx",)), ctor_stub(0x7B52C4, 2),
            Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=list(models)), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=list(textures))]


def plain_vectors():
    """0x0067610C, 0x0067612C, 0x006761A8, 0x00676268, 0x00676294, 0x006762C4, 0x006762E4 and 0x00676374."""
    vectors = []
    for archive in (0, ARCH_PLAIN):
        vectors.append(run(0x67610C, 30, [words(0xA8FF20, archive)], [ctor_stub(0x4066A8)]))
    for alloc in (OBJ, 0):
        vectors.append(run(0x67612C, 124, plain_object(1) + plain_globals(), plain_stubs(alloc), stack=[SPAWN]))
    for kind, count, scale in ((0, 7, 2.0), (1, -3, 0.5), (2, 0x7FFFFFFF, NAN), (0xFFFFFFFF, 0x80000000, INF), (0x7FFFFFFF, 0, -0.0), (3, 0x01000001, 3.25)):
        vectors.append(run(0x6761A8, 190, plain_object(kind, count, scale) + plain_globals(), plain_stubs(), ecx=OBJ, stack=[PARENT + 0x10, SPAWN + 0x20]))
    for count in (0, 1, 7, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 0x01000001, 0x00FFFFFF):
        for scale in (2.0, NAN):
            vectors.append(run(0x676268, 43, plain_object(1, count, scale), ecx=OBJ))
    for scale in (INF, 0xFF800000, 0x80000000, 1.0e-30):
        vectors.append(run(0x676268, 43, plain_object(1, 5, scale), ecx=OBJ))
    for kind in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(run(0x676294, 45, plain_object(kind) + plain_globals(), plain_stubs(), ecx=OBJ))
    vectors.append(run(0x6762C4, 31, [(0xA8FEF8, blob(0x10))]))
    for alloc in (ARCH_PLAIN, 0):
        stubs = [Stub(0x8581C5, args=1, ret=[alloc]), Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)]
        vectors.append(run(0x6762E4, 143, [(0xA8FF00, blob(0x30)), words(0xA8FF20, 0x13572468)], stubs))
    vectors.append(run(0x676374, 61, [(0xA8FF00, blob(0x30))]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The needle burst support shared by the breakable cactus (its factory is run for real there).

def burst_globals(frames=0x40, kind_table=(ARCH0, ARCH1), blank=True):
    """The globals and the objects the burst factory and constructor read (a blank burst object unless the vector brings its own)."""
    return ([words(0xACA354, PARENT), words(0xA8FF38, *kind_table), (MOTION, blob(0x20, {4: frames}))] + ([(BURST, blob(0x348))] if blank else [])
            + consts((0x9C9CA0, 4), (0x93AC78, 8), (0x93AC50, 8)))


def burst_stubs(alloc=BURST, models=(0x5151,), textures=(0x5252,), motions=(MOTION,)):
    """The callees of the burst factory, constructor and archive binding."""
    return [Stub(0x5CABA4, args=1, ret=[alloc]), ctor_stub(0x770748), ctor_stub(0x7706B0), Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=list(motions)),
            Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=list(models)), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=list(textures)),
            ctor_stub(0x7B9A88, 2), ctor_stub(0x7B52C4, 2), Stub(0x7B4F54, regs=("ecx",))]


# ----------------------------------------------------------------------------------------------------------------------
# The breakable cactus.

def breakable_object(kind=0, c0=0.5, c4=2.0, state=0, count=5, vtable=VT_OBJ, seed=0xEE, extra=None):
    """The breakable cactus object."""
    cells = {0: vtable, 0x84: kind, 0xC0: c0, 0xC4: c4, 0xC8: 1.0, 0x32E: ("h", state), 0x370: count, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1234, 0x68: 1.5, 0x6C: 2.5,
             0x28: ("h", 0x4321), 0x34: 0x7777, 0x24: 0x8888, 0xF8: 0x9999, 0xA4: RECORD, 0x30C: 0x7E7E7E7E, 0x8: ("h", 0x0100), 0x36C: 0}
    cells.update(extra or {})
    return [(OBJ, blob(0x378, cells, seed)), (VT_OBJ, blob(0x148, {0x144: FN_CHUNKS, 0x48: FN_TURN})), (RECORD, blob(0x40, {0xC: 1.5, 0x10: -2.5}))]


def breakable_destroy_stubs():
    """The callees of the breakable cactus destructor."""
    return [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x6111BC, regs=("ecx",)), Stub(0x770660, regs=("ecx",)), Stub(0x5C2F74, args=1)]


def player_regions(slot, area=7, flags=0, ident=0x21, vtable=VT_PLAYER, x=100.0, z=-50.0):
    """A player record."""
    return [(PLAYER[slot], blob(0x44, {0: vtable, 0x1C: ("h", ident), 0x30: flags, 0x38: x, 0x40: z})), (PLAYER[slot] + 0x3F0, dword(area))]


def proximity_stubs(debug, players, distances, sprite, burst_alloc=BURST):
    """The callees of the breakable cactus step, with the burst factory stubs."""
    return [Stub(0x4F7C84, ret=[debug]), Stub(0x64D8C8, regs=("ecx",)), Stub(0x68D5A8, args=1, ret=list(players)),
            Stub(0x78EA50, args=2, st0=True, ret=[fb(d) for d in distances], deref=[(0, 12), (1, 12)]), Stub(0x50B510, args=2, deref=[(0, 12)], ret=[sprite]),
            ctor_stub(0x508EE4), ctor_stub(0x508DAC)] + burst_stubs(burst_alloc)


def chunk_stubs(allocs, sprite, models=(0x6101, 0x6102, 0x6103), textures=(0x6201, 0x6202, 0x6203)):
    """The callees of the chunk spawner."""
    return [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=list(models)), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=list(textures)), Stub(0x5CABA4, args=1, ret=list(allocs)),
            Stub(0x6441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]), Stub(0x50B510, args=2, deref=[(0, 12)], ret=[sprite]), ctor_stub(0x508EE4), ctor_stub(0x508DAC)]


def construct_stubs(rolls, alloc=OBJ, models=(0x1111, 0x1112), textures=(0x2221, 0x2222), motions=(MOTION,)):
    """The callees of the breakable cactus factory and constructor."""
    return [Stub(0x5CABA4, args=1, ret=[alloc]), Stub(0x64DF84, regs=("ecx",), args=2, pop=8), ctor_stub(0x7BA33C), Stub(0x8587A5, ret=list(rolls)), ctor_stub(0x7B9A88, 2),
            Stub(0x7B4F54, regs=("ecx",)), Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=list(models)), Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=list(textures)),
            Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=list(motions))]


def construct_globals(archive=ARCH_BREAK, frames=0x40):
    """The globals the breakable cactus constructor reads."""
    return ([words(0xACA354, PARENT), words(0xA8FF40, archive), (MOTION, blob(0x20, {4: frames}))] + consts((0x9C9C9C, 4), (0xB36D74, 4), (0x93ACFC, 8), (0x93AC70, 8), (0x9C9B64, 4)))


def breakable_vectors():
    """0x006763B4, 0x006763D8, 0x006764EC, 0x006767D4, 0x00676854 and 0x00676ABC."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001):
        vectors.append(run(0x6763B4, 33, breakable_object(), breakable_destroy_stubs(), ecx=OBJ, stack=[flags]))
    vectors.append(run(0x6763D8, 135, breakable_object(), breakable_destroy_stubs(), ecx=OBJ))
    for archive in (0, ARCH_BREAK):
        vectors.append(run(0x676ABC, 30, [words(0xA8FF40, archive)], [ctor_stub(0x4066A8)]))

    # The proximity step: debug display, the time advance, the missing player, the distance test and the countdown.
    step_globals = [words(0xA9C4F4, 2)] + consts((0x93AD24, 4), (0x93AD28, 4))
    vectors.append(run(0x6764EC, 209, breakable_object() + step_globals + burst_globals(), proximity_stubs(1, [PLAYER[2]], [1.0], SPRITE), ecx=OBJ))
    for c0, c4 in ((0.5, 2.0), (2.0, 2.0), (3.0, 2.0), (NAN, 2.0), (0.5, NAN), (1.0e30, INF)):
        vectors.append(run(0x6764EC, 209, breakable_object(c0=c0, c4=c4) + step_globals + burst_globals(), proximity_stubs(0, [0], [1.0], SPRITE), ecx=OBJ))
    for distance in (0.0, 89999.0, 90000.0, 90001.0, NAN, -1.0, INF):
        vectors.append(run(0x6764EC, 209, breakable_object(count=5) + step_globals + player_regions(2) + burst_globals(), proximity_stubs(0, [PLAYER[2]], [distance], SPRITE), ecx=OBJ))
    for count in (1, 2, 0, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(run(0x6764EC, 209, breakable_object(count=count) + step_globals + player_regions(2) + burst_globals(), proximity_stubs(0, [PLAYER[2]], [10.0], SPRITE), ecx=OBJ))
    for burst_alloc, sprite in ((BURST, SPRITE), (0, SPRITE), (BURST, 0), (0, 0)):
        vectors.append(run(0x6764EC, 209, breakable_object(count=1, kind=1) + step_globals + player_regions(2) + burst_globals(), proximity_stubs(0, [PLAYER[2]], [10.0], sprite, burst_alloc), ecx=OBJ))

    # The draw: the missing model, the broken state, the model at a frame and the plain model.
    draw_stubs = [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x82FA0C, regs=("ecx",), args=3, pop=0xC), Stub(0x829CC8, regs=("ecx",)),
                  Stub(0x830A28, args=3), Stub(0x82E760, args=1), Stub(0x82DA80)]
    for model, state, c0, c4 in ((0, 0, 0.5, 2.0), (0x7777, 1, 0.5, 2.0), (0x7777, 0xFFFF, 0.5, 2.0), (0x7777, 2, 0.5, 2.0), (0x7777, 0, 0.5, 2.0), (0x7777, 0, 2.0, 2.0), (0x7777, 0, 3.0, 2.0),
                                (0x7777, 0, NAN, 2.0), (0x7777, 0, 1.0, NAN), (0x7777, 0, 0x80000000, 0x00000000), (0x7777, 0, 0x80000000, 0x80000001)):
        vectors.append(run(0x6767D4, 127, breakable_object(c0=c0, c4=c4, state=state, extra={0x34: model}), draw_stubs, ecx=OBJ))

    # The hit handler.
    hit_stubs = [ctor_stub(0x7B52EC, 2), Stub(0x8113BC, args=1), Stub(FN_CHUNKS, regs=("ecx",))]
    for word, flag in ((0, 0), (1, 0), (2, 5), (0xFFFF, 1), (1, 1), (1, 0x80000000), (1, 0xFFFFFFFF)):
        regions = breakable_object() + burst_globals() + [(HIT, blob(0x10, {0: ("h", word)}))]
        vectors.append(run(0x676854, 92, regions, hit_stubs + burst_stubs(BURST), ecx=OBJ, stack=[HIT, flag]))
    vectors.append(run(0x676854, 92, breakable_object(kind=1) + burst_globals() + [(HIT, blob(0x10, {0: ("h", 1)}))], hit_stubs + burst_stubs(0), ecx=OBJ, stack=[HIT, 1]))

    return vectors


def breakable_spawn_vectors():
    """0x006768B0, 0x00676ADC, 0x00676B58, 0x00676C58 and 0x00676CD4."""
    vectors = []
    chunk_regions = [(0xA8FF40, dword(ARCH_BREAK)), (0xACA34C, dword(PARENT + 0x44))] + consts((0x93AB60, 0xE4))
    for kind in (0, 1, 2, 3):
        for allocs, sprite in (([0x40C00000, 0x40C10000, 0x40C20000], SPRITE), ([0x40C00000, 0, 0x40C20000], 0), ([0, 0, 0], SPRITE)):
            vectors.append(run(0x6768B0, 521, breakable_object(kind=kind) + chunk_regions + [(SPRITE, blob(0x80, {0x2E: ("h", 0x0101)}))], chunk_stubs(allocs, sprite), ecx=OBJ))
    vectors.append(run(0x6768B0, 521, breakable_object(kind=0, extra={0x38: NAN, 0x3C: INF, 0x40: 0x80000000}) + chunk_regions + [(SPRITE, blob(0x80, {0x2E: ("h", 0xFFFF)}))],
                       chunk_stubs([0x40C00000, 0x40C10000, 0x40C20000], SPRITE), ecx=OBJ))

    # The factory, constructor, kind selection and center placement.
    for alloc in (OBJ, 0):
        vectors.append(run(0x676ADC, 124, breakable_object() + construct_globals(), construct_stubs([100], alloc), stack=[SPAWN]))
    for rolls in ([0], [1], [0x7FFF], [0x1234], [0xFFFFFFFF], [0x7FFFFFFF], [0x80000000], [0x40000000]):
        vectors.append(run(0x676B58, 254, breakable_object(kind=1) + construct_globals(), construct_stubs(rolls), ecx=OBJ, stack=[PARENT + 0x10, SPAWN + 0x20]))
    for kind in (0, 1, 2, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFFFFFE):
        for frames in (0x40, 0xFFFFFFF0):
            vectors.append(run(0x676B58, 254, breakable_object(kind=kind, extra={0x68: 3.0}) + construct_globals(frames=frames), construct_stubs([500]), ecx=OBJ, stack=[PARENT, SPAWN]))
    for kind in (0, 1, 2, 5, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0xFFFFFFFE):
        for frames in (0, 7, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
            vectors.append(run(0x676C58, 122, breakable_object(kind=kind) + construct_globals(frames=frames), construct_stubs([0]), ecx=OBJ))
    for height in (2.0, 0.0, -7.5, NAN, INF, 0x80000000, 1.0e-45):
        vectors.append(run(0x676CD4, 43, breakable_object(extra={0x3C: height, 0x38: 0x11223344, 0x40: 0x55667788}) + consts((0x9C9B64, 4)), ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The needle burst.

def burst_object(kind=0, c0=0.5, c4=2.0, c8=1.0, state=0, mask=0, yaw=0x1234, extra=None, seed=0xEE):
    """The needle burst object."""
    cells = {0: VT_OBJ, 0x33C: kind, 0x340: mask, 0x32E: ("h", state), 0xC0: c0, 0xC4: c4, 0xC8: c8, 0x38: 4.0, 0x3C: 5.0, 0x40: 6.0, 0x60: yaw, 0x8: ("h", 0x0100), 0x310: 0x77, 0xF8: 0x9999}
    cells.update(extra or {})
    return [(BURST, blob(0x348, cells, seed)), (VT_OBJ, blob(0x4C, {0x48: FN_TURN}))]


def spawn_record(kind=0):
    """The spawn record the burst constructor copies from."""
    return (SPAWN, blob(0x100, {0x38: 1.25, 0x3C: -2.5, 0x40: 8.0, 0x60: 0x4567, 0x84: kind}))


def step_stubs(debug=0, traces=(0,), players=(0, 0, 0, 0), in_range=(1,), rolls=(0,), function_ret=None):
    """The callees of the burst step and of its chase step."""
    return [Stub(0x4F7C84, ret=[debug]), Stub(0x8144B0, args=5), Stub(0x677034, regs=("ecx",)), Stub(0x82EBAC, regs=("ecx", "edx")), Stub(0x77FFFC, args=3, ret=list(traces)),
            Stub(0x7B999C, args=1), Stub(0x68D5A8, args=1, ret=list(players)), Stub(0x7B8338, regs=("ecx",), args=2, pop=8, ret=list(in_range)), Stub(0x8587A5, ret=list(rolls)),
            Stub(FN_PLAYER, regs=("ecx",), args=6, pop=0x18)] + chase_stubs()


def chase_stubs(target=0, found=(0xFFFF,), direction=(1.0, 0.0, 2.0), angle=(0,), entity=(0,), reachable=(0,)):
    """The callees of the chase step."""
    return [Stub(0x770738, regs=("ecx",), ret=[target]), Stub(0x7714CC, regs=("ecx",), args=2, pop=8, ret=list(found), fills=[(1, b"".join(dword(fb(v)) for v in direction))]),
            Stub(0x7A9018, args=2, ret=list(angle)), Stub(0x7B4D18, args=1, ret=list(entity)), ctor_stub(0x7706B0), Stub(0x771C8C, regs=("ecx",), args=4, pop=0x10, ret=list(reachable)),
            ctor_stub(0x772358), Stub(FN_TURN, regs=("ecx",), args=2, pop=8), Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=[MOTION])]


def chase_globals(frames=0x40):
    """The globals the chase step reads."""
    return [words(0xA8FF38, ARCH0, ARCH1), (MOTION, blob(0x20, {4: frames})), (TARGET, blob(0x80, {0x38: 9.0, 0x3C: 8.0, 0x40: 7.0}))] + consts((0x93AC50, 8), (0x93AC58, 16))


def step_globals(difficulty=1, area=7):
    """The globals the burst step reads."""
    return ([words(0xAAFCA0, area), words(0xA9CD68, difficulty)] + consts((0x93ACB8, 4), (0x93ACA4, 12), (0x93ACC0, 0x60)) + [(VT_PLAYER, blob(0x64, {0x60: FN_PLAYER}))] + chase_globals())


def burst_vectors():
    """0x00676460, 0x00676484, 0x006765C0, 0x0067663C, 0x00676784, 0x00676D00, 0x00676D18 and 0x00676EF4."""
    vectors = []
    destroy = [Stub(0x7B4E84, args=1), Stub(0x7B9C8C, regs=("ecx",)), Stub(0x770660, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001):
        vectors.append(run(0x676460, 33, burst_object(), destroy, ecx=BURST, stack=[flags]))
    vectors.append(run(0x676484, 102, burst_object(), destroy, ecx=BURST))

    for alloc in (BURST, 0):
        vectors.append(run(0x6765C0, 123, [spawn_record(1)] + burst_globals(), burst_stubs(alloc), stack=[SPAWN]))
    for kind in (0, 1):
        for frames in (0x40, 0, 0x7FFFFFFF, 0x80000000, 0xFFFFFFF0):
            vectors.append(run(0x67663C, 328, [spawn_record(kind)] + burst_globals(frames), burst_stubs(), ecx=BURST, stack=[PARENT + 0x10, SPAWN]))
    for kind in (0, 1):
        vectors.append(run(0x676784, 77, burst_object(kind=kind) + burst_globals(blank=False), burst_stubs(), ecx=BURST))

    for player in (0, 1, 2, 3, 0x1F, 0x20, 0x21, 0xFFFF):
        vectors.append(run(0x676D00, 22, burst_object(mask=0x0101), ecx=BURST, stack=[player]))

    # The step: the debug display, the animation time, the states and the player loop.
    for debug in (1, 5):
        vectors.append(run(0x676D18, 476, burst_object(state=2) + step_globals(), step_stubs(debug), ecx=BURST))
    for c0, c4, c8 in ((0.5, 2.0, 1.0), (1.5, 2.0, 0.5), (1.0, 2.0, 1.0), (2.0, 2.0, 1.0), (3.0, 2.0, 1.0), (NAN, 2.0, 1.0), (0.5, NAN, 1.0), (0.5, 2.0, NAN), (1.0e30, 1.0, 1.0), (0.5, INF, 1.0)):
        vectors.append(run(0x676D18, 476, burst_object(state=0, c0=c0, c4=c4, c8=c8) + step_globals(), step_stubs(), ecx=BURST))
    for height in (0.0, 3.0, NAN, INF):
        vectors.append(run(0x676D18, 476, burst_object(state=0, extra={0x3C: height}) + step_globals(), step_stubs(), ecx=BURST))
    for state in (3, 0xFFFF, 0x8000, 4, 0x7FFF):
        vectors.append(run(0x676D18, 476, burst_object(state=state) + step_globals(), step_stubs(), ecx=BURST))
    for trace in (1, 0xFFFFFFFF):
        vectors.append(run(0x676D18, 476, burst_object(state=2) + step_globals(), step_stubs(traces=[trace]), ecx=BURST))

    def player_set(config):
        regions = []
        for slot, entry in enumerate(config):
            if entry is not None:
                regions += player_regions(slot, **entry)
        return regions, [PLAYER[slot] if entry is not None else 0 for slot, entry in enumerate(config)]

    cases = [
        ([None, None, None, None], (1,), (0,), 1, 0),
        ([{}, {}, {}, {}], (1,), (0,), 1, 0),
        ([{}, {}, {}, {}], (1,), (100,), 1, 0),
        ([{}, {}, {}, {}], (1, 0, 1, 0), (0x7FFF, 0, 5, 0), 2, 0),
        ([{"area": 8}, {"flags": 0x200}, {"flags": 0x4000000}, {"flags": 0x400}], (1,), (0,), 1, 0),
        ([{}, {}, {}, {}], (1,), (0,), 1, 0x0F),
        ([{}, {}, {}, {}], (1,), (0,), 1, 0x05),
        ([{"ident": 0x1F}, {"ident": 0x20}, {"ident": 0x21}, {"ident": 0xFFFF}], (1,), (0,), 3, 0),
        ([{}, {}, {}, {}], (1, 1, 0, 1), (3000, 3000, 0, 16000), 0, 0),
        ([{}, {}, {}, {}], (1,), (0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 0), 3, 0),
        ([{}, None, {}, None], (0, 1, 1), (1, 2, 3), 1, 0),
    ]
    for config, in_range, rolls, difficulty, mask in cases:
        regions, found = player_set(config)
        vectors.append(run(0x676D18, 476, burst_object(state=2, mask=mask) + step_globals(difficulty) + regions + [(SPRITE, blob(0x40))],
                           step_stubs(players=found, in_range=in_range, rolls=rolls), ecx=BURST))
    # Difficulty indices around the damage table and an area mismatch with mask bits.
    for difficulty in (0, 2, 3, 4, 0xFFFFFFFF):
        regions, found = player_set([{}, {}, {}, {}])
        vectors.append(run(0x676D18, 476, burst_object(state=2) + step_globals(difficulty) + regions, step_stubs(players=found, in_range=(1,), rolls=(0x100, 0x2000, 0x7FFF, 0x4000)), ecx=BURST))

    # The chase step run through the step's state 1.
    vectors.append(run(0x676D18, 476, burst_object(state=1) + step_globals(), step_stubs(), ecx=BURST))

    # The chase step.
    for found, direction, angle, entity in ((0xFFFF, (1.0, 0.0, 2.0), 0, 0), (0x0001FFFF, (1.0, 0.0, 2.0), 0, 0), (0x1234, (1.0, 0.0, 2.0), 0x1FFF, 0xBEEF), (0x1234, (-3.0, 0.0, -4.0), 0x2000, 0xBEEF),
                                            (0x1234, (0.0, 0.0, 0.0), 0, 0), (0x1234, (NAN, 0.0, 1.0), 0, 0), (0x5, (5.0, 0.0, -0.0), 0xFFFF, 0), (0x5, (-0.0, 0.0, -2.0), 0, 0x77),
                                            (0xABCD, (1.0e30, 0.0, 1.0e-30), 0x2001, 0), (0x7, (INF, 0.0, 1.0), 0x1000, 0x99), (0x7, (0.25, 0.0, 0xFF800000), 0x1000, 0x99)):
        for c0 in (0.5, 5.0):
            vectors.append(run(0x676EF4, 318, burst_object(state=1, c0=c0) + chase_globals(), chase_stubs(0, [found], direction, [angle], [entity]), ecx=BURST))
    for reachable in (0, 1, 0x100):
        for c0, c4, c8 in ((0.5, 2.0, 1.0), (1.0, 2.0, 1.0), (1.5, 2.0, 1.0), (NAN, 2.0, 1.0), (0.5, NAN, 1.0), (0.5, 2.0, NAN)):
            vectors.append(run(0x676EF4, 318, burst_object(state=1, c0=c0, c4=c4, c8=c8) + chase_globals(), chase_stubs(TARGET, reachable=[reachable]), ecx=BURST))
    for frames in (0x40, 0, 0x7FFFFFFF, 0x80000000, 0xFFFFFFF0):
        for kind in (0, 1):
            vectors.append(run(0x676EF4, 318, burst_object(state=1, kind=kind, c0=2.0) + chase_globals(frames), chase_stubs(TARGET, reachable=[1]), ecx=BURST))
    return vectors
