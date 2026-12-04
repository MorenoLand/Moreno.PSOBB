"""Batch 226, tag ca: 0x00668918..0x0066982C, the slot prompt objects (vtables 0xB34FC0, 0xB35020, 0xB35080, 0xB35140), the destructors of the 0xB35260 and 0xB352C0 objects and the
confirm button tests of their vtable slots.

The callees outside the range are logging stubs. The debug no-op at 0x0061CDB0 is called with two or four arguments, so its stub prints four arguments (and the two records they point to) only when
the third and fourth are 0xFFFF0000. The point transform at 0x00830AA0 hands back a different record on each call (kept in the vector under "xform"). The player lookup at 0x0068D5A8 answers by the
low nibble of its argument, so the stub table is the player list (kept under "ret0068D5A8"). In-range vtable slots run for real in the fixture.
"""

import random
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario, word  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
OBJ = 0x40200000
SPAWN = 0x40210000
PARENT = 0x40220000
PLAYER = 0x40600000
WINDOW = 0x40800000
TRACK = 0x40900000
CURSOR = 0x40A00000
RECORD = 0x40B00000
PLAYER_VTABLE = 0x40700000
PLAYER_SLOT_FUNCTION = 0x0068A000
FREE_VTABLE = 0x40300000

VT_BASE, VT_OBJECT, VT_TIMED, VT_TASK = 0xB34FC0, 0xB35020, 0xB35080, 0xB35140
VT_FIRST, VT_SECOND = 0xB35260, 0xB352C0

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


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


class PlayerSlotStub(Stub):
    """0x0068D5A8: eax is the dword of the 16-entry return table selected by the low nibble of the argument."""

    def code(self, page):
        base = super().code(page)
        counter = page + 0x3C0
        body, tail = base[:0x380].rstrip(b"\xcc"), base[0x380:]
        marker = b"\x8b\x15" + struct.pack("<I", counter)
        at = body.index(marker)
        body = body[:at] + b"\x8b\x54\x24\x04\x83\xe2\x0f" + body[at + len(marker):]
        return body.ljust(0x380, b"\xcc") + tail


class PointStub(Stub):
    """0x00830AA0: copies the record of the call number (counting from 0) into the destination before it returns."""

    def __init__(self, triples):
        super().__init__(0x00830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)])
        self.triples = [tuple(t) for t in triples] + [(0, 0, 0)] * (16 - len(triples))

    def code(self, page):
        base = super().code(page)
        counter, table = page + 0x3C0, page + 0x2C0
        body, tail = base[:0x380].rstrip(b"\xcc"), base[0x380:]
        marker = b"\x8b\x15" + struct.pack("<I", counter)
        at = body.index(marker)
        snippet = (b"\x56\x57" + b"\x8b\x7c\x24\x0c" + b"\xa1" + struct.pack("<I", counter) + b"\x8d\x04\x40" + b"\x8d\x34\x85" + struct.pack("<I", table)
                   + b"\xa5\xa5\xa5" + b"\x5f\x5e")
        body = body[:at] + snippet + body[at:]
        if len(body) >= 0x2C0:
            raise ValueError("stub body too long")
        return body.ljust(0x2C0, b"\xcc") + b"".join(dword(fb(w)) for t in self.triples for w in t) + tail


class TraceStub(Stub):
    """0x0061CDB0: a no-op the original calls with two arguments, or four (two local records, two colors)."""

    def __init__(self):
        super().__init__(0x0061CDB0, args=4, deref=[(0, 12), (1, 12)])

    def line(self, entry, frame=None):
        ident = struct.unpack_from("<I", entry, 0)[0]
        args = struct.unpack_from("<8I", entry, 0x0C)
        if args[2] == 0xFFFF0000 and args[3] == 0xFFFF0000:
            return f"{ident:08x} {word(args[0])} {word(args[1])} {args[2]:08x} {args[3]:08x} +{entry[0x2C:0x38].hex()} +{entry[0x38:0x44].hex()}"
        return f"{ident:08x} {word(args[0])} {word(args[1])}"


TRACE_REGIONS = [(0x130000, bytes(0x100)), (0x41700000, bytes(0x100))]


def triples(rng, count=16, low=-100.0, high=100.0):
    """count random float records (as bit triples)."""
    return [tuple(fb(rng.uniform(low, high)) for _ in range(3)) for _ in range(count)]


# ----------------------------------------------------------------------------------------------------------------------
# Stub sets.

def callee_stubs(over=(), xform=None):
    """A stub for every callee outside the range of the slot prompt functions; over replaces stubs (a list of Stub)."""
    stubs = {
        0x668560: Stub(0x668560, regs=("ecx",)),
        0x8171E8: Stub(0x8171E8, regs=("ecx",)),
        0x5C2F74: Stub(0x5C2F74, args=1),
        0x829DE0: Stub(0x829DE0, regs=("ecx",)),
        0x82E960: Stub(0x82E960, args=1),
        0x4066A8: Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
        0x694C6C: Stub(0x694C6C),
        0x7C1160: Stub(0x7C1160, regs=("ecx",), args=1, pop=4),
        0x791B48: Stub(0x791B48),
        0x78FD68: Stub(0x78FD68, regs=("ecx",), args=1, pop=4),
        0x7B4B48: Stub(0x7B4B48, regs=("ecx",), args=1, pop=4),
        0x66982C: Stub(0x66982C, regs=("ecx",), args=2, pop=8),
        0x7BA33C: Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
        0x7BA468: Stub(0x7BA468, regs=("ecx",), args=2, pop=8),
        0x5CABA4: Stub(0x5CABA4, args=1),
        0x8581C5: Stub(0x8581C5, args=1),
        0x6E83B0: Stub(0x6E83B0, regs=("ecx",), args=3, pop=12),
        0x640FB4: Stub(0x640FB4, regs=("ecx",), args=2, pop=8),
        0x5B8610: Stub(0x5B8610, regs=("ecx",), args=1, pop=4),
        0x5B8638: Stub(0x5B8638, regs=("ecx",), args=1, pop=4),
        0x6DC358: Stub(0x6DC358),
        0x669A58: Stub(0x669A58, regs=("ecx",), args=2, pop=8),
        0x68D5A8: PlayerSlotStub(0x68D5A8, args=1),
        0x689410: Stub(0x689410, regs=("ecx",)),
        0x689428: Stub(0x689428, regs=("ecx",)),
        0x68C0B4: Stub(0x68C0B4, regs=("ecx",)),
        0x694780: Stub(0x694780, regs=("ecx",)),
        0x69B184: Stub(0x69B184, args=3),
        0x78EA50: Stub(0x78EA50, args=2, deref=[(0, 12), (1, 12)], st0=True),
        0x7127B0: Stub(0x7127B0, regs=("ecx",)),
        0x716BA0: Stub(0x716BA0, args=1),
        0x791748: Stub(0x791748, args=1),
        0x73EC50: Stub(0x73EC50, args=1),
        0x7354FC: Stub(0x7354FC, args=3),
        0x792FE8: Stub(0x792FE8, args=2),
        0x735DB8: Stub(0x735DB8, regs=("ecx",), args=4, pop=16),
        0x73608C: Stub(0x73608C, regs=("ecx",)),
        0x736458: Stub(0x736458, regs=("ecx",)),
        0x78B1C4: Stub(0x78B1C4),
        0x80C2DC: Stub(0x80C2DC, args=1),
        0x79313C: Stub(0x79313C, args=1),
        0x80C2A4: Stub(0x80C2A4, args=1),
        0x815590: Stub(0x815590, regs=("ecx",), args=2, pop=8),
        0x7A6114: Stub(0x7A6114),
        0x717F08: Stub(0x717F08, args=1),
        0x7B41F4: Stub(0x7B41F4, args=1),
        0x692398: Stub(0x692398, regs=("ecx",), args=1, pop=4),
        0x814298: Stub(0x814298, args=4),
        0x61CDB0: TraceStub(),
        0x82D990: Stub(0x82D990, regs=("ecx",)),
        0x82D7B0: Stub(0x82D7B0),
        0x82D838: Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        0x82D8BC: Stub(0x82D8BC, regs=("ecx", "edx")),
        0x830AA0: PointStub(xform or []),
        0x82DA80: Stub(0x82DA80),
        0x829CC8: Stub(0x829CC8, regs=("ecx",)),
        0x835068: Stub(0x835068),
        0x835090: Stub(0x835090, regs=("ecx",)),
        0x82DBAC: Stub(0x82DBAC),
        0x835574: Stub(0x835574, regs=("ecx", "edx"), args=1, pop=4),
        0x82DAB0: Stub(0x82DAB0),
        0x835078: Stub(0x835078),
        PLAYER_SLOT_FUNCTION: Stub(PLAYER_SLOT_FUNCTION, regs=("ecx",)),
    }
    for stub in over:
        stubs[stub.ident] = stub
    return list(stubs.values())


def ret(ident, values, **kwargs):
    """A stub of the default shape for ident that returns values in turn."""
    shapes = {s.ident: s for s in callee_stubs()}
    shape = shapes[ident]
    kwargs.setdefault("regs", shape.regs)
    kwargs.setdefault("args", shape.args)
    kwargs.setdefault("pop", shape.pop)
    kwargs.setdefault("deref", shape.deref)
    kwargs.setdefault("st0", shape.st0)
    values = [fb(v) for v in values]
    if isinstance(shape, PlayerSlotStub):
        return PlayerSlotStub(ident, ret=values, **kwargs)
    return Stub(ident, ret=values, **kwargs)


def player_list(*pointers):
    """A 16 entry player table (the stub indexes it by the low nibble of the slot)."""
    return list(pointers) + [0] * (16 - len(pointers))


def player_stub(*pointers):
    """The player lookup stub for the given player pointers (slot 0, 1, ...)."""
    return PlayerSlotStub(0x68D5A8, args=1, ret=player_list(*pointers))


def player_region(k, cells=None, vtable=PLAYER_VTABLE, size=0x80):
    """A player object k: position (1.0 + k, 2.0 + k, 3.0 + k) at +0x38, a vtable pointer and a word id at +0x1C."""
    base = {0: vtable, 0x38: 1.0 + k, 0x3C: 2.0 + k, 0x40: 3.0 + k, 0x1C: ("h", k)}
    base.update(cells or {})
    return PLAYER + 0x1000 * k, blob(0x640 if 0x630 in (cells or {}) else size, base)


def player_ptr(k):
    """The address of player k."""
    return PLAYER + 0x1000 * k


def player_vtable_region():
    """The vtable the players use: slot 0x8C is a stubbed address."""
    cells = {0x8C: PLAYER_SLOT_FUNCTION}
    return PLAYER_VTABLE, blob(0x100, cells, seed=0)


def window_region(k, flags=0x1234):
    """A prompt window object k with the flag word at +0x84 and the word +8."""
    return WINDOW + 0x1000 * k, blob(0x90, {0x84: ("h", flags), 8: ("h", 0xFFFF)})


def window_ptr(k):
    """The address of window k."""
    return WINDOW + 0x1000 * k


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00668918_slot_prompt_destructors.json", destructor_vectors())
    write("00668A00_slot_prompt_input.json", input_vectors())
    write("00668AD8_slot_prompt_object.json", object_vectors())
    write("00668EC8_slot_prompt_timed.json", timed_vectors())
    single, each, rest = selection_vectors()
    write("00669048_slot_prompt_selection_single.json", single)
    write("00669048_slot_prompt_selection_each.json", each)
    write("00669048_slot_prompt_selection_radius.json", rest)
    write("00669410_slot_prompt_task.json", task_vectors())


FLAGS = (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001)


def obj(cells=None, size=0x120, vtable=0):
    """An object region: a vtable pointer at +0 and the fields given."""
    base = {0: vtable, 4: 0x33333333, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25}
    base.update(cells or {})
    return OBJ, blob(size, base)


# ----------------------------------------------------------------------------------------------------------------------
# The destructors.

def destructor_vectors():
    """0x00668918, 0x0066893C, 0x0066898C and 0x006689B0."""
    vectors = []
    for flags in FLAGS:
        vectors.append(run(0x668918, 33, [obj({0: 0x11111111}, 0x100)], callee_stubs(), ecx=OBJ, stack=[flags]))
        vectors.append(run(0x66898C, 33, [obj({0: 0x11111111}, 0x100)], callee_stubs(), ecx=OBJ, stack=[flags]))
    for base in (OBJ, 0x40300000):
        vectors.append(run(0x66893C, 77, [obj({0: 0x11111111}, 0x100)] if base == OBJ else [(base, blob(0x100))], callee_stubs(), ecx=base))
        vectors.append(run(0x6689B0, 77, [obj({0: 0x11111111}, 0x100)] if base == OBJ else [(base, blob(0x100))], callee_stubs(), ecx=base))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The shared globals and the confirm button tests.

def input_vectors():
    """0x00668A00, 0x00668A44 and 0x00668A8C."""
    vectors = []
    for resource, table in ((0, 0), (0x40400000, 0), (0, 0x40500000), (0x40400000, 0x40500000), (0xFFFFFFFF, 1)):
        regions = [words(0xA8FCB8, resource, table)]
        vectors.append(run(0x668A00, 65, regions, callee_stubs()))
    mask = words(0xA0F674, 0x00000001)
    for k, (index, pressed, profiles, key) in enumerate(
            [(0, 0, [0], [0]), (1, 1, [0], [0]), (3, 0x100, [0x1234], [0]), (0, 0, [0x1234, 0x1234], [1]), (2, 0, [0x1234, 0x5678], [2]), (0x1000000, 0, [5, 6], [0x100]),
             (0xFFFFFFFF, 0, [0, 0], [1]), (7, 0xFFFFFFFF, [0x1234], [1]), (0x7FFFFFFF, 0, [0x40000000, 0x40000000], [0]), (0x33333333, 1, [], [1]),
             (4, 0, [0x1234, 0], [1]), (5, 0, [0, 0x1234], [1])]):
        regions = [mask if k % 2 == 0 else words(0xA0F674, 0xFFFF0000 + k)]
        stubs = callee_stubs([ret(0x694C6C, [index]), ret(0x7C1160, [pressed]), ret(0x791B48, profiles or [0]), ret(0x78FD68, key)])
        vectors.append(run(0x668A44, 72, regions, stubs))
        vectors.append(run(0x668A8C, 75, regions, stubs, stack=[index]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The base object and the slot prompt object.

def base_regions(extra_cells=None, vtable_slot=True, window_slot_cursor=None):
    """The object, the set data record and the globals the base constructor reads."""
    regions = [obj(extra_cells, vtable=0x11111111), (SPAWN, blob(0x40)), (0x9C9530, image(0x9C9530, 4)), (0x9C9534, image(0x9C9534, 4)), (0x9C9538, image(0x9C9538, 4)),
               (0x9C9540, image(0x9C9540, 4)), (0xB34FD4, image(0xB34FD4, 4))]
    return regions


def base_stubs(cursor, over=(), xform=None):
    """The base constructor's callees with the cursor allocation result."""
    return callee_stubs([ret(0x5CABA4, [cursor])] + list(over), xform)


def ctor_region_cells(rng):
    """Random angle and position cells for the constructors."""
    return {0x60: rng.choice([0, 0x4000, 0xFFFF, 0x12345678, 0x80000000]), 0x68: fb(rng.uniform(-50, 50)), 0x6C: fb(rng.uniform(-50, 50)), 0x70: fb(rng.uniform(-50, 50))}


def object_vectors():
    """0x00668B74, 0x00668AD8, 0x00668C58, 0x00668D9C, 0x00668DB8 and 0x00668E20."""
    vectors = []
    rng = random.Random(0x668AD8)
    for cursor in (CURSOR, 0, 0xFFFFFFFF, 1):
        for parent, spawn in ((PARENT, SPAWN), (0, 0xFFFFFFFF)):
            vectors.append(run(0x668B74, 225, base_regions(), base_stubs(cursor), ecx=OBJ, stack=[parent, spawn]))
    for k, cursor in enumerate((CURSOR, 0)):
        xform = triples(rng, 4)
        regions = base_regions(ctor_region_cells(rng)) + [(0x9C955C, image(0x9C955C, 0x30))]
        vectors.append(run(0x668AD8, 153, regions, base_stubs(cursor, xform=xform), ecx=OBJ, stack=[PARENT, SPAWN], xform=xform))
    for k in range(3):
        xform = triples(rng, 4)
        regions = base_regions(ctor_region_cells(rng)) + [(0x9C955C, image(0x9C955C, 0x30))]
        vectors.append(run(0x668AD8, 153, regions, base_stubs(CURSOR, xform=xform), ecx=OBJ, stack=[PARENT + k, SPAWN + k], xform=xform))
    # The draw.
    lifts = [5.0, 0.0, -0.0, 1e-30, 1e30, -7.5, NAN, INF, 0.1, 16777216.0, 3.4e38, 1.0]
    for k, lift in enumerate(lifts):
        xform = triples(rng, 8, -20.0, 20.0)
        if k == 2:
            xform = [(NAN, 0x7F800000, 0x80000000)] * 8
        if k == 4:
            xform = [(fb(3.0e38), fb(3.4e38), fb(1.0))] * 8
        if k == 6:
            xform = [(fb(0.1), fb(0.2), fb(0.3)), (fb(1e-45), fb(1e-45), fb(1e-45))] * 4
        cells = {0x60: 0x1000 + k, 0x68: fb(1.5), 0x6C: fb(-2.5), 0x70: fb(3.25), 0x84: 0x2000 * k}
        regions = [obj(cells, vtable=VT_OBJECT), (0x939A54, dword(fb(lift))), (0x9C955C, image(0x9C955C, 0x30))] + TRACE_REGIONS
        vectors.append(run(0x668C58, 321, regions, callee_stubs(xform=xform), ecx=OBJ, xform=xform))
    # The release of all four slots: through the real vtable (the slot 0x48 function runs) and through a free vtable.
    for k in range(3):
        windows = [window_ptr(i) if (i + k) % 2 else 0 for i in range(4)]
        cells = {0xF0 + 4 * i: windows[i] for i in range(4)}
        regions = [obj(cells, vtable=VT_OBJECT), (VT_OBJECT, image(VT_OBJECT, 0x60)), words(0xA0F674, 0x00000010 << k), words(0xA9C4F4, k)]
        regions += [player_region(i, {0x630: 0x0F0F0F00 + i}) for i in range(4)] + [player_vtable_region()]
        stubs = callee_stubs([player_stub(*(player_ptr(i) for i in range(4))), ret(0x716BA0, [k % 2, 1, 0, 1])])
        vectors.append(run(0x668D9C, 27, regions, stubs, ecx=OBJ))
    free_slots = {0x48: 0x66A218}
    for k in range(2):
        regions = [obj({}, vtable=FREE_VTABLE), (FREE_VTABLE, blob(0x100, free_slots, seed=0))]
        stubs = callee_stubs([Stub(0x66A218, regs=("ecx",), args=1, pop=4)])
        vectors.append(run(0x668D9C, 27, regions, stubs, ecx=OBJ))
    # The release of one slot.
    for k, (arg, window, player, tested, flags) in enumerate(
            [(0, 1, 1, 0, 0x5), (1, 1, 1, 1, 0x0), (2, 0, 1, 0, 0x0), (3, 1, 0, 1, 0x7FFFFFFF), (0x10001, 1, 1, 0, 0xFFFF0000), (0xFFFF0001, 1, 1, 1, 1), (2, 1, 1, 7, 0x80000000),
             (1, 0, 0, 0, 0), (0, 1, 0, 0, 0)]):
        slot = arg & 0xFFFF
        cells = {0xF0 + 4 * i: window_ptr(i) if i == slot and window else (0x777 + i) for i in range(4)}
        regions = [obj(cells), words(0xA0F674, 0x00000100 + k), words(0xA9C4F4, k), player_region(0, {0x630: flags})]
        stubs = callee_stubs([player_stub(player_ptr(0) if player else 0), ret(0x716BA0, [tested])])
        vectors.append(run(0x668DB8, 101, regions, stubs, ecx=OBJ, stack=[arg]))
    # The creation of one slot window.
    for k, (slot, existing, flags) in enumerate([(0, 0, 0x1234), (1, 0, 0), (2, 0, 0xFFFF), (3, 0, 0x8000), (0, 1, 0x1234), (2, 1, 0), (4, 0, 0x1234), (5, 0, 0x0F0F)]):
        cells = {0xF0 + 4 * i: 0x555 + i for i in range(6)}
        cells[0xF0 + 4 * slot] = 0x4444 if existing else 0
        regions = [obj(cells), window_region(0, flags)]
        stubs = callee_stubs([ret(0x73EC50, [RECORD]), ret(0x7354FC, [window_ptr(0)]), ret(0x792FE8, [0xABC000 + k])])
        vectors.append(run(0x668E20, 168, regions, stubs, ecx=OBJ, stack=[slot]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The timed object.

def timed_vectors():
    """0x00668EC8, 0x00668FFC, 0x00669394 and 0x00669048."""
    vectors = []
    rng = random.Random(0x668EC8)
    for k, (table, resource) in enumerate(((0x40C00000, 0x40D00000), (0, 0), (0xFFFFFFFF, 0x7FFFFFFF))):
        xform = triples(rng, 4)
        regions = base_regions(ctor_region_cells(rng)) + [(0x9C955C, image(0x9C955C, 0x30)), words(0xA8FCB8, resource, table)]
        stubs = base_stubs(CURSOR, [ret(0x5B8610, [0x1111 + k, 0x2222 + k]), ret(0x5B8638, [0x3333 + k])], xform)
        vectors.append(run(0x668EC8, 308, regions, stubs, ecx=OBJ, stack=[PARENT, SPAWN], xform=xform))
    vectors += update_vectors()
    vectors += draw_vectors()
    return vectors


def update_vectors():
    """0x00668FFC with the build mode 0 and no player in range (the selection reads little)."""
    vectors = []
    cases = [
        (0.0, 3.0, 10), (1.0, 3.0, 5), (6.0, 3.0, 10), (6.0, 3.0, 7), (8.0, 3.0, 10), (3.9999, 4.0, 10), (0.0, 4.0, 1), (0.0, 4.0, 0), (5.0, 4.0, 0), (1e30, 4.0, 10),
        (NAN, 4.0, 10), (0.0, NAN, 10), (-8.0, 4.0, 3), (0.0, 3.0, 0x80000000), (0.0, 3.0, 0x7FFFFFFF), (0.0, 3.0, 0xFFFFFFFF), (2.0, 3.0, 2), (1.0, 3.0, 3),
    ]
    for k, (timer, step, count) in enumerate(cases):
        cells = {0x100: fb(timer), 0x10C: TRACK, 0xAC: fb(10.0), 0xBC: 5, 0xB0: 0, 0xB8: ("h", 0xFFFF)}
        regions = [obj(cells, vtable=VT_TIMED), (VT_TIMED, image(VT_TIMED, 0x60)), (TRACK, blob(0x40, {4: count})), words(0x939A44, fb(step)), (0x9399B0, image(0x9399B0, 8)),
                   words(0xA9C4F4, 0), words(0xA0F678, 4), words(0x9C9558, 1), words(0xAAB1F4, 0)]
        stubs = callee_stubs([ret(0x6DC358, [0]), ret(0x669A58, [0])])
        vectors.append(run(0x668FFC, 75, regions, stubs, ecx=OBJ))
    return vectors


def draw_vectors():
    """0x00669394."""
    vectors = []
    for k, (accept, angle, timer) in enumerate([(1, 0x1000, 2.5), (0, 0x1000, 2.5), (5, 0xFFFF, 0.0), (0x100, 0, NAN), (0xFFFFFFFF, 0x80000000, 1e30), (0, 3, 1.0)]):
        cells = {0x100: fb(timer), 0x104: 0x1001 + k, 0x108: 0x1002 + k, 0x10C: 0x1003 + k, 0x110: 0x1004 + k, 0x60: angle}
        regions = [obj(cells, vtable=VT_TIMED), (VT_TIMED, image(VT_TIMED, 0x60))]
        stubs = callee_stubs([ret(0x7BA468, [accept])])
        vectors.append(run(0x669394, 121, regions, stubs, ecx=OBJ))
    return vectors


def selection_defaults(big=4):
    """The stubs every selection vector needs: the first big players, a window for a created slot, and quiet defaults."""
    return [player_stub(*(player_ptr(i) for i in range(big))), ret(0x7354FC, [window_ptr(4)]), ret(0x73EC50, [RECORD]), ret(0x792FE8, [0xABC000]), ret(0x716BA0, [0, 1]),
            Stub(PLAYER_SLOT_FUNCTION, regs=("ecx",), ret=[0])]


def selection_run(cells, over, build_mode=0, local_slot=1, mask=4, enabled=1, suppressed=0, radius=10.0, confirm=1, big=2):
    """One run of the selection update with the real vtable (the in-range slots run for real)."""
    regions = [obj({**cells, **{0xAC: fb(radius)}}, vtable=VT_TIMED), (VT_TIMED, image(VT_TIMED, 0x60)), words(0xA9C4F4, local_slot), words(0xA0F678, mask),
               words(0xA0F674, confirm), words(0x9C9558, enabled), words(0xAAB1F4, suppressed), player_vtable_region()]
    regions += [player_region(k, {0x630: 0x0F0F0F00 + k}) for k in range(big)] + [window_region(k) for k in range(5)]
    stubs = callee_stubs(selection_defaults(big) + [ret(0x6DC358, [build_mode])] + list(over))
    return run(0x669048, 841, regions, stubs, ecx=OBJ)


def selection_vectors():
    """0x00669048 outside the build mode 1 and inside it (two vector lists)."""
    vectors = []
    windows_all = {0xF0 + 4 * i: window_ptr(i) for i in range(4)}
    no_windows = {0xF0 + 4 * i: 0 for i in range(4)}
    base_cells = {0xB0: 0, 0xBC: 9, 0x84: 0x5550, 0xB8: ("h", 0xFFFF)}
    # Outside the build mode 1.
    for k, (found, enabled, held, active, pressed, controller, choice, windows) in enumerate([
        (0, 0, 0, 1, 0, 0, 0, windows_all), (0, 0, 1, 1, 0, 0, 0, windows_all), (0, 1, 0, 1, 0, 0, 0, windows_all), (0, 1, 1, 1, 0, 0, 0, no_windows),
        (1, 1, 0, 0, 0, 0, 0, windows_all), (1, 1, 1, 0, 0, 0, 0, windows_all), (1, 1, 0, 1, 1, 0, 0, windows_all), (1, 1, 1, 1, 1, 3, 0, windows_all),
        (1, 1, 0, 1, 0, 2, 0, windows_all), (1, 1, 1, 1, 0, 2, 1, windows_all), (1, 1, 0, 1, 0, 0x7FFFFFFF, 1, windows_all), (1, 1, 0, 1, 0, 0xFFFFFFFF, 0, windows_all),
        (1, 1, 0, 1, 0, 1, 1, no_windows), (1, 0, 1, 1, 0, 1, 1, windows_all)]):
        cells = {**windows, **base_cells}
        cells[0xB0] = window_ptr(4) if held else 0
        cells[0x84] = 0x5550 + k
        over = [ret(0x669A58, [player_ptr(1) if found else 0]), ret(0x68C0B4, [active]), ret(0x694780, [controller, controller]), ret(0x7C1160, [pressed, 0]),
                ret(0x791B48, [0x1234 if choice else 0, 0x1234]), ret(0x78FD68, [choice])]
        vectors.append(selection_run(cells, over, enabled=enabled, local_slot=3))
    # Availability: the tracked player (word +0xB8), the flag globals and the player's own slot 0x8C function.
    for k, (tracked, present, excluded, enabled, suppressed, vt_result, blocked, state) in enumerate([
        (0xFFFF, 1, 0, 1, 0, 0, 0, 0), (0xFFFF, 1, 0, 1, 0, 0, 0, 1), (0xFFFF, 1, 0, 0, 0, 0, 0, 0), (0xFFFF, 1, 0, 1, 1, 0, 0, 0), (1, 1, 0, 1, 0, 0, 0, 0), (1, 1, 1, 1, 0, 0, 0, 0),
        (1, 0, 0, 1, 0, 0, 0, 0), (1, 1, 0, 1, 0, 1, 0, 0), (1, 1, 0, 1, 0, 0, 1, 0), (2, 1, 0, 0, 0, 0, 0, 0), (3, 1, 0, 1, 1, 0, 0, 0), (0x10001, 1, 0, 1, 0, 0, 0, 0),
        (0, 1, 0, 1, 0, 0, 0, 1)]):
        cells = {**windows_all, **{0xB0: 0, 0xBC: state, 0x84: 0x6660 + k, 0xB8: ("h", tracked)}}
        pointers = [player_ptr(i) if present and i < 2 else 0 for i in range(4)]
        over = [ret(0x669A58, [player_ptr(1)]), ret(0x68C0B4, [0]), ret(0x689410, [excluded]), ret(0x689428, [blocked]), player_stub(*pointers),
                Stub(PLAYER_SLOT_FUNCTION, regs=("ecx",), ret=[vt_result])]
        vectors.append(selection_run(cells, over, enabled=enabled, suppressed=suppressed))
        if k in (0, 4, 11):
            vectors.append(selection_run(cells, [ret(0x669A58, [0])] + over[1:], enabled=enabled, suppressed=suppressed))
    single, vectors = vectors, []
    # Inside the build mode 1: four slots, each with its own player, distance and window state.
    cases = [
        ([1, 1, 1, 1], windows_all, [0], 1, 0, [1], [0], [0]),
        ([0, 0, 0, 0], windows_all, [0], 1, 0, [1], [0], [0]),
        ([1, 0, 1, 0], windows_all, [0], 1, 0, [1], [0], [0]),
        ([1, 1, 1, 1], no_windows, [0], 1, 0, [1], [0], [1]),
        ([1, 1, 1, 1], no_windows, [0, 1], 1, 0, [1], [0], [0]),
        ([1, 1, 1, 1], windows_all, [0], 0, 0, [1], [0], [0]),
        ([1, 1, 1, 1], windows_all, [0], 1, 1, [1], [0], [0]),
        ([1, 1, 1, 1], windows_all, [0], 1, 0, [0, 1, 1, 1], [0], [0]),
        ([1, 1, 1, 1], windows_all, [0], 1, 0, [1], [0, 1, 0, 0], [0]),
        ([1, 1, 1, 1], windows_all, [0], 1, 0, [1], [0], [1, 0, 1, 1]),
        ([0, 1, 1, 1], no_windows, [0], 1, 0, [1], [0], [0]),
        ([1, 1, 1, 1], windows_all, [1], 1, 0, [1], [0], [0]),
        ([1, 1, 0, 1], windows_all, [0, 0, 1], 1, 0, [1, 0], [0], [1, 0]),
        ([0, 1, 1, 0], no_windows, [0], 1, 0, [1], [0, 0, 1], [1]),
    ]
    for k, (near, windows, excluded, enabled, suppressed, active, pressed, choices) in enumerate(cases):
        cells = {**windows, **{0xBC: 9, 0x84: 0x6660 + k, 0xB0: 0, 0xB8: ("h", 0xFFFF)}}
        pointers = [player_ptr(i) for i in range(4)]
        if k == 10:
            pointers[0] = 0
        distances = [fb(25.0) if near[i] else fb(500.0) for i in range(4)]
        over = [player_stub(*pointers), ret(0x78EA50, distances), ret(0x689410, excluded * 8), ret(0x689428, [0]), ret(0x68C0B4, active * 4), ret(0x694780, [0, 1, 2, 3, 0, 1, 2, 3]),
                ret(0x7C1160, pressed * 8), ret(0x791B48, [0x1234] * 4), ret(0x78FD68, choices * 4)]
        vectors.append(selection_run(cells, over, build_mode=1, local_slot=1, enabled=enabled, suppressed=suppressed, big=4))
    each, vectors = vectors, []
    # The radius test on its own (build mode 1, one player, windows present).
    for k, (radius, distance) in enumerate([(10.0, 99.9), (10.0, 100.0), (10.0, 100.1), (0.0, 0.0), (NAN, 1.0), (10.0, NAN), (-10.0, 99.0), (INF, 1e30), (3.0, 8.9), (3.0, 9.0),
                                            (1e30, 1e30)]):
        over = [player_stub(player_ptr(0), 0, 0, 0), ret(0x78EA50, [fb(distance)]), ret(0x68C0B4, [1]), ret(0x694780, [0, 1, 2, 3]), ret(0x7C1160, [0]), ret(0x791B48, [0, 0]),
                ret(0x78FD68, [0])]
        cells = {**windows_all, **{0xBC: 3, 0xB0: 0, 0xB8: ("h", 0xFFFF), 0x84: 0x7770 + k}}
        vectors.append(selection_run(cells, over, build_mode=1, radius=radius))
    # The apply call and the confirm branch for a player inside the radius (build mode 1), with the second mask.
    for k, (pressed, active, choice, controller) in enumerate([(1, 1, 0, 0), (0, 1, 1, 1), (0, 0, 1, 1), (0, 1, 0, 2), (1, 0, 1, 3), (0, 1, 1, 0xFFFFFFFF)]):
        over = [player_stub(player_ptr(0), player_ptr(1), 0, 0), ret(0x78EA50, [fb(5.0)]), ret(0x68C0B4, [active]), ret(0x694780, [controller]), ret(0x7C1160, [pressed, 0, 0]),
                ret(0x791B48, [0x1234, 0x1234]), ret(0x78FD68, [choice])]
        cells = {**windows_all, **{0xBC: 3, 0xB0: 0, 0xB8: ("h", 0xFFFF), 0x84: 0x9990 + k}}
        vectors.append(selection_run(cells, over, build_mode=1, mask=4 + k))
    return single, each, vectors


# ----------------------------------------------------------------------------------------------------------------------
# The task object.

def task_vectors():
    """0x00669410, 0x00669508, 0x00669550, 0x006695DC, 0x00669644, 0x00669650 and 0x006696A4."""
    vectors = []
    # The availability test.
    for k, (tracked, present, excluded, enabled, suppressed, vt_result, blocked, state) in enumerate([
        (0xFFFF, 1, 0, 1, 0, 0, 0, 0), (0xFFFF, 1, 0, 1, 0, 0, 0, 1), (0xFFFF, 1, 0, 1, 0, 0, 0, 2), (0xFFFF, 1, 0, 0, 0, 0, 0, 0), (0xFFFF, 1, 0, 1, 1, 0, 0, 0),
        (1, 1, 0, 1, 0, 0, 0, 0), (1, 1, 1, 1, 0, 0, 0, 0), (1, 0, 0, 1, 0, 0, 0, 0), (1, 1, 0, 1, 0, 1, 0, 0), (1, 1, 0, 1, 0, 0, 1, 0), (2, 1, 0, 0, 0, 0, 0, 0),
        (3, 1, 0, 1, 1, 0, 0, 0), (0x10001, 1, 0, 1, 0, 0, 0, 0), (0, 1, 5, 1, 0, 0, 0, 0), (1, 1, 0, 1, 0, 0xFFFFFFFF, 0, 0), (1, 1, 0, 1, 0, 0, 0xFFFFFFFF, 0)]):
        cells = {0xB8: ("h", tracked), 0xBC: state}
        regions = [obj(cells, vtable=VT_TASK), words(0x9C9558, enabled), words(0xAAB1F4, suppressed), player_vtable_region()] + [player_region(i) for i in range(4)]
        stubs = callee_stubs([player_stub(*(player_ptr(i) if present else 0 for i in range(4))), ret(0x689410, [excluded]), ret(0x689428, [blocked]),
                              Stub(PLAYER_SLOT_FUNCTION, regs=("ecx",), ret=[vt_result])])
        vectors.append(run(0x669550, 137, regions, stubs, ecx=OBJ))
    # The task availability: the build mode 1 player scan.
    for k, (mode, players, excluded) in enumerate([
        (0, [1, 1, 1, 1], [0]), (0, [0, 0, 0, 0], [1]), (1, [1, 1, 1, 1], [0]), (1, [0, 0, 0, 0], [0]), (1, [1, 1, 1, 1], [1]), (1, [1, 1, 1, 1], [0, 1]), (1, [0, 1, 0, 1], [0, 0, 1]),
        (1, [1, 0, 0, 0], [0]), (1, [0, 0, 0, 1], [0, 1]), (2, [1, 1, 1, 1], [1]), (0xFFFFFFFF, [1, 1, 1, 1], [1]), (1, [0, 0, 1, 1], [1])]):
        cells = {0xB8: ("h", 0xFFFF), 0xBC: k % 3}
        regions = [obj(cells, vtable=VT_TASK), words(0x9C9558, 1), words(0xAAB1F4, 0), player_vtable_region()] + [player_region(i) for i in range(4)]
        stubs = callee_stubs([ret(0x6DC358, [mode]), player_stub(*(player_ptr(i) if players[i] else 0 for i in range(4))), ret(0x689410, excluded), ret(0x689428, [0]),
                              Stub(PLAYER_SLOT_FUNCTION, regs=("ecx",), ret=[0])])
        vectors.append(run(0x669508, 72, regions, stubs, ecx=OBJ))
    # The window creation of the task object.
    for k, (arg, existing, client, event, flags, player, mask) in enumerate([
        (0, 0, 0, 5, 0x1234, 1, 0x1), (1, 0, 1, 5, 0, 1, 0x10), (2, 0, 0, 0xFFFFFFFF, 0xFFFF, 0, 0xFFFFFFFF), (3, 0, 1, 7, 0x8000, 1, 0), (0, 1, 0, 5, 0x1234, 1, 0x1),
        (0x10002, 0, 0, 9, 0x0F0F, 1, 0x5), (0xFFFF, 0, 1, 9, 0x1234, 1, 0x5), (0xFFFFFFFF, 0, 0, 3, 0, 1, 0x5), (5, 0, 2, 3, 0x40, 1, 0x7FFFFFFF)]):
        cells = {0xB0: 0x4444 if existing else 0, 0xC0: event, 0xB8: ("h", 0x5A5A)}
        regions = [obj(cells, vtable=VT_TASK), window_region(0, flags), words(0xA0F674, mask)] + [player_region(i, {0x630: 0xF0F0F0F0}) for i in range(2)]
        stubs = callee_stubs([ret(0x73EC50, [RECORD]), ret(0x7354FC, [window_ptr(0)]), ret(0x78B1C4, [client]), ret(0x80C2DC, [0x7001 + k]), ret(0x79313C, [0x7002 + k]),
                              player_stub(*(player_ptr(i) if player and i < 2 else 0 for i in range(4)))])
        vectors.append(run(0x669410, 248, regions, stubs, ecx=OBJ, stack=[arg]))
    # The event handler.
    for k, (word_value, last, local_slot, player) in enumerate([
        (5, 5, 1, 1), (5, 6, 1, 1), (0xFFFB, 0xFFFFFFFB, 2, 1), (0xFFFB, 0xFFFB, 2, 1), (0, 0, 0, 0), (0, 1, 3, 0), (0x7FFF, 0x7FFF, 1, 1), (0x8000, 0xFFFF8000, 1, 1),
        (0x8000, 0x8000, 1, 0), (1, 2, 0x10001, 1), (1, 2, 0xFFFFFFFF, 1)]):
        regions = [(RECORD, blob(0x40, {4: ("h", word_value)})), words(0xAAFCA0, last), words(0xA9C4F4, local_slot), words(0xAC9D58, 0x88800 + k)]
        regions += [player_region(i) for i in range(4)]
        stubs = callee_stubs([ret(0x80C2A4, [0x5100 + k]), player_stub(*(player_ptr(i) if player else 0 for i in range(4)))])
        vectors.append(run(0x6695DC, 102, regions, stubs, stack=[RECORD]))
    # The event display and its thunk.
    for k, (event, argument, sound) in enumerate([(5, 0x40300000, 0), (0xFFFFFFFF, 0, 0x1234), (0x7FFF, 0xFFFFFFFF, 0xFFFFFFFF), (0, 1, 7)]):
        for entry, size in ((0x669650, 83), (0x669644, 12)):
            regions = [obj({0xC0: event}, vtable=VT_TASK), words(0xAC9D58, 0x99900 + k)]
            stubs = callee_stubs([ret(0x80C2A4, [0x5200 + k]), ret(0x814298, [sound])])
            vectors.append(run(entry, size, regions, stubs, ecx=OBJ, stack=[argument]))
    # The constructor.
    for k, (mode, client, build, new, table, resource) in enumerate([
        (0, 0, 0, 0, 0x40C00000, 0x40D00000), (0, 1, 0, 0, 0x40C00000, 0x40D00000), (1, 1, 0, 0, 0x40C00000, 0x40D00000), (2, 1, 1, CURSOR, 0x40C00000, 0x40D00000),
        (3, 0, 1, CURSOR, 0, 0), (0xFFFFFFFF, 1, 1, CURSOR, 1, 2), (0xFFFFFFFE, 1, 0, 0, 3, 4), (0x7FFFFFFF, 1, 1, 0, 5, 6), (0x80000000, 1, 1, CURSOR, 7, 8), (0x80000001, 0, 1, CURSOR, 9, 10),
        (4, 1, 1, 0, 0xFFFFFFFF, 0xFFFFFFFF), (0, 0, 1, CURSOR, 0x40C00000, 0x40D00000), (0, 2, 1, CURSOR, 11, 12), (1, 0xFFFFFFFF, 0, 0, 13, 14)]):
        cells = {0x8C: mode, 0xC4: 0xDEAD, 8: ("h", 0x7000 + k)}
        regions = [obj(cells, vtable=0x11111111), (SPAWN, blob(0x40)), (0x9C9540, image(0x9C9540, 4)), words(0xA8FCB8, resource, table)]
        stubs = callee_stubs([ret(0x78B1C4, [client]), ret(0x6DC358, [build]), ret(0x8581C5, [new]), ret(0x5B8610, [0x1111, 0x2222]), ret(0x5B8638, [0x3333])])
        vectors.append(run(0x6696A4, 391, regions, stubs, ecx=OBJ, stack=[PARENT, SPAWN]))
    return vectors
