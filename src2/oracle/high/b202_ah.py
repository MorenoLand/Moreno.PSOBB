"""Batch 202, tag ah: 0x0063CE0C..0x0063DDC0, the bm_obj_jungle_nokogiri field objects.

Three classes on the animated base constructor 0x0063DEAC: the single nokogiri (vtable 0xB2DE20), the pair (0xB2DDA0, built by 0x0063D688)
that spawns two blade children (0xB2DD20), the two unlisted factories (0x0063D134, 0x0063D688) and the slots the vtables share (0x0063D9A8..0x0063DCD0).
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
OBJ = 0x40200000
CHILD1 = 0x40210000
CHILD2 = 0x40220000
MOTION1 = 0x40230000
MOTION2 = 0x40240000
SPAWN = 0x40250000
TARGET = 0x40260000
TARGET_VT = 0x40270000
PLAYERS = [0x40280000, 0x40290000, 0x402A0000, 0x402B0000]
PARENT_TASK = 0xACA350
LOCAL_ID = 0xAAFCA0
PLAYER_SLOT = 0xA9C4F4
DIFFICULTY = 0xA9CD68
OVERLAY = 0xA8F1FC
VT_SAW, VT_PAIR, VT_BLADE = 0xB2DE20, 0xB2DDA0, 0xB2DD20
NULLSUB = 0x61CDB0
ONE = 0x3F800000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size=0x110, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to an int dword, ("f", float) or ("h", int)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", data, offset, value[1])
        elif isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def scenario_st0(read, entry, size, regions, stubs=(), ecx=0, stack=(), registers=None, **extra):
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
    vector["st0"] = bits(result)
    vector["eax"] = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    vector["regions"] = [[a, d.hex()] for a, d in regions]
    vector["after"] = [[a, bytes(captured[a]).hex()] for a, _ in regions]
    vector["calls"] = calls
    return vector


def run(read, entry, size, regions, stubs=(), ecx=OBJ, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# ----------------------------------------------------------------------------------------------------------------------
# The stubs: every callee outside the range.

def returns(extra, name, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector under name for the C# host."""
    extra[name] = list(values)
    return Stub(ident, ret=list(values), **kwargs)


BASE_CTOR = Stub(0x63DEAC, regs=("ecx",), args=2, pop=8, deref=[(1, 60)])
BASE_DTOR = Stub(0x63DE5C, regs=("ecx",))
SETUP = Stub(0x63DDC0, regs=("ecx",))
UNREGISTER = Stub(0x7B4E84, args=1)
RELEASE = Stub(0x7B9C8C, regs=("ecx",))
INIT_COLLIDERS = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8)
UPDATE_COLLIDERS = Stub(0x7B999C, args=1)
REGISTER = Stub(0x7B4F54, regs=("ecx",))
SET_FLAGS = Stub(0x7B52C4, regs=("ecx",), args=2, pop=8)
CLEAR_FLAGS = Stub(0x7B52EC, regs=("ecx",), args=2, pop=8)
PLAY_SOUND = Stub(0x8144B0, args=5, deref=[(2, 12)])
SWITCH_RECORD = Stub(0x8003E0, regs=("ecx",), deref=[("ecx", 12)])
DEBUG = Stub(NULLSUB, args=2)
THUNKS = [Stub(0x63CD20, regs=("ecx",)), Stub(0x63CD28, regs=("ecx",))]
SLOT_STUBS = [Stub(address, regs=("ecx",)) for address in (NULLSUB, 0x63D248, 0x63D1E0, 0x63D1B0)]


def archive_stubs(extra, models, motions, textures):
    """The nokogiri archive entry lookups (cdecl, one argument each)."""
    return [returns(extra, "models", 0x63DFE4, models, args=1), returns(extra, "motions", 0x63DFCC, motions, args=1),
            returns(extra, "textures", 0x63DFB4, textures, args=1)]


def alloc(extra, values):
    """The object allocator."""
    return returns(extra, "allocations", 0x5CABA4, values, args=1)


def drawing_stubs():
    """The draw calls of the shared draw slot."""
    return [Stub(0x835068), Stub(0x835078), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82DA80),
            Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
            Stub(0x835574, regs=("ecx", "edx"), args=1, pop=4)]


def tables(read):
    """The sound, unsigned-correction and constant tables at 0x00934220..0x00934290."""
    return image(read, 0x934220, 0x70)


def generate(read):
    """Write the four fixtures."""
    write("0063CE0C_nokogiri_saw.json", saw_vectors(read))
    write("0063D1B0_nokogiri_pair.json", pair_vectors(read))
    write("0063D704_nokogiri_blade.json", blade_vectors(read))
    write("0063D9A8_nokogiri_base.json", base_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------
# The single nokogiri.

SELECTORS = [("f", 0.0), ("f", 0.5), ("f", 1.0), ("f", 1.75), ("f", -1.0), ("f", 3.0e9), 0x7FC00000, ("f", -0.25), ("f", 2.0)]


def saw_vectors(read):
    """The step slot, the switch record, the animation initializer, the constructor, the factory, the destructor and the small slots."""
    vectors = []
    motion_count = lambda count: blob(0x20, {4: count})
    # 0x0063CE0C: the step slot.
    cases = [
        # (direction, motion1 frames or None, frame1, step1, motion2 frames, frame2, step2, reversed, mode)
        (0, 10, ("f", 1.0), ("f", 0.5), 10, ("f", 2.0), ("f", 0.5), 0, 0),
        (1, 10, ("f", 8.75), ("f", 0.5), 10, ("f", 8.75), ("f", 0.5), 1, 0x22),
        (0, None, 0, 0, 10, ("f", 8.5), ("f", 0.5), 1, 0x23),
        (1, 0, ("f", 5.0), ("f", 1.0), 0, ("f", 0.0), ("f", 0.0), 0, 5),
        (0, 10, 0x7FC00000, ("f", 0.5), 10, 0x7FC00000, ("f", 0.5), 1, 0x22),
        (0, 10, ("f", 3.0), ("f", -1.0), 10, ("f", 3.0), ("f", -1.0), 0, 0x22),
        (1, 1, ("f", 0.0), ("f", 0.0), 1, ("f", 0.0), ("f", 0.0), 1, 0x23),
        (0, 0x7FFFFFFF, ("f", 1.0e10), ("f", 0.0), 0x7FFFFFFF, ("f", 1.0e10), ("f", 0.0), 0, 0),
        (1, 0x80000000, ("f", 1.0), ("f", 1.0), 0x80000000, ("f", 1.0), ("f", 1.0), 1, 0),
        (0, 0xFFFFFFFF, ("f", 1.0), ("f", 1.0), 0xFFFFFFFF, ("f", 3.0e9), ("f", 1.0e9), 0, 0x22),
        (1, 2, ("f", 0.75), ("f", 0.25), 2, ("f", 0.75), ("f", 0.25), 1, 0x23),
        (0, 3, ("f", 2.5), ("f", 0.5), 3, ("f", 2.5), ("f", 0.5), 0, 0x23),
    ]
    for direction, count1, frame1, step1, count2, frame2, step2, reversed_, mode in cases:
        extra = {}
        obj = blob(0x110, {0xF4: direction, 0xBC: MOTION1 if count1 is not None else 0, 0xB4: frame1, 0xB8: step1, 0x100: MOTION2,
                           0x104: frame2, 0x108: step2, 0xF0: reversed_, 0x38: ("f", 1.5), 0x3C: ("f", 2.5), 0x40: ("f", 3.5)})
        regions = [(OBJ, obj), (MOTION1, motion_count(count1 or 0)), (MOTION2, motion_count(count2)), tables(read), image(read, 0x9C6880, 8)]
        stubs = THUNKS + [returns(extra, "modes", 0x807AC0, [mode]), PLAY_SOUND]
        vectors.append(run(read, 0x63CE0C, 151, regions, stubs, **extra))
    # 0x0063CEA4: the switch record.
    for switch_id, local in ((0x1234, 0x5A), (0xFFFF8765, 0xFF), (0, 0), (0x12345678, 0x80)):
        obj = blob(0x110, {0xE8: switch_id})
        vectors.append(run(read, 0x63CEA4, 73, [(OBJ, obj), (LOCAL_ID, dword(0xAB000000 | local))], [SWITCH_RECORD], stack=[0x40300000]))
    # 0x0063CEF0: the animation initializer.
    for selector in SELECTORS:
        extra = {}
        stubs = archive_stubs(extra, [0x40800001, 0x40800002], [0x40810001, 0x40810002], [0x40820001])
        vectors.append(run(read, 0x63CEF0, 210, [(OBJ, blob(0x110, {0x70: selector}))], stubs, **extra))
    # 0x0063CFC4, 0x0063D120: the wrappers.
    vectors.append(run(read, 0x63CFC4, 6, [(OBJ, blob())], [SETUP]))
    vectors.append(run(read, 0x63D120, 19, [], [DEBUG]))
    # 0x0063D0E0: the overlay callback.
    nodes = [0x40300000 + 0x10 * k for k in range(10)]
    node_region = (OVERLAY, b"".join(dword(n) for n in nodes[:5]) + b"".join(dword(n) for n in nodes[5:]) + bytes(8))
    # the second list starts at 0xA8F210, which is 0x14 bytes after the first.
    for node in (nodes[0], nodes[4], nodes[5], nodes[9], 0x40300FFF, 0, 0xFFFFFFFF):
        vectors.append(run(read, 0x63D0E0, 62, [node_region], [Stub(0x82DBAC), Stub(0x82DAB0)], stack=[node]))
    # 0x0063D034: the constructor.
    ctor_regions = lambda selector: [(OBJ, blob(0x110, {0x70: selector})), (SPAWN, blob(0x40, {0: 0x11111111, 0x10: 0x22222222})), image(read, 0x9C6A50, 0x20)]
    for selector in SELECTORS[:5]:
        extra = {}
        stubs = ([BASE_CTOR, SETUP, INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER] + archive_stubs(extra, [0x40800001, 0x40800002], [0x40810001, 0x40810002], [0x40820001]))
        vectors.append(run(read, 0x63D034, 170, ctor_regions(selector), stubs, stack=[0x5A5A1234, SPAWN], **extra))
    # 0x0063D134: the factory.
    for allocation in (0, OBJ):
        extra = {}
        stubs = ([alloc(extra, [allocation]), BASE_CTOR, SETUP, INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER]
                 + archive_stubs(extra, [0x40800001, 0x40800002], [0x40810001, 0x40810002], [0x40820001]))
        regions = ctor_regions(("f", 1.0)) + [(PARENT_TASK, dword(0x5A5A1234))]
        vectors.append(run(read, 0x63D134, 0x7B, regions, stubs, ecx=0, stack=[SPAWN], **extra))
    # 0x0063CFCC: the destructor.
    vectors.append(run(read, 0x63CFCC, 102, [(OBJ, blob())], [BASE_DTOR, UNREGISTER, RELEASE]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The pair and its blade children.

def pair_vectors(read):
    """The pair object slots, the constructor with its two blade children and the factory."""
    vectors = []
    stubs_tail = lambda: []
    # 0x0063D1B0: the cursor copy.
    for first, second in ((0, 0), (CHILD1, 0), (0, CHILD2), (CHILD1, CHILD2)):
        obj = blob(0x110, {0x104: first, 0x108: second, 0xD4: 0x1234567})
        vectors.append(run(read, 0x63D1B0, 45, [(OBJ, obj), (CHILD1, blob()), (CHILD2, blob())]))
    # 0x0063D1E0: the counter step.
    for counter, first, second, mode in ((0, CHILD1, CHILD2, 0), (3, CHILD1, CHILD2, 0x22), (4, CHILD1, CHILD2, 0x23), (4, 0, CHILD2, 0), (8, CHILD1, CHILD2, 0),
                                         (9, CHILD1, CHILD2, 0x22), (9, CHILD1, 0, 0x23), (10, CHILD1, CHILD2, 0), (0xFFFFFFFF, CHILD1, CHILD2, 5), (5, CHILD1, CHILD2, 0)):
        extra = {}
        obj = blob(0x110, {0x100: counter, 0x104: first, 0x108: second, 0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0)})
        stubs = [returns(extra, "modes", 0x807AC0, [mode]), PLAY_SOUND]
        regions = [(OBJ, obj), (CHILD1, blob(0x110, {0x100: 7})), (CHILD2, blob(0x110, {0x100: 0xFFFFFFFF})), tables(read)]
        vectors.append(run(read, 0x63D1E0, 103, regions, stubs, **extra))
    # 0x0063D248: the counter reset.
    vectors.append(run(read, 0x63D248, 11, [(OBJ, blob())]))
    # 0x0063D254: the shared draw slot.
    for angle, cursor, frame in ((0x1234, 0x5678, ("f", 2.5)), (0xFFFF0000, 0, 0x7FC00001)):
        obj = blob(0x110, {0x24: 0x40310000, 0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x60: angle, 0xD4: cursor, 0xB4: frame, 0xC8: 0x40320000, 0xBC: 0x40330000})
        vectors.append(run(read, 0x63D254, 97, [(OBJ, obj)], drawing_stubs()))
    # 0x0063D2B8: the hit slot.
    for strength, flags, link in ((("f", 3.0), 0, 1), (("f", -0.5), 0x400, 0x7FFFFFFF), (0x7F800000, 0xFFFFFFFF, 0), (("f", 12.0), 0x1234, 0xFFFFFFFF)):
        extra = {}
        strength_bits = bits(strength[1]) if isinstance(strength, tuple) else strength
        extra["strength"] = [strength_bits]
        hit = Stub(0x7B4B48, regs=("ecx",), args=6, pop=0x18, st0=True, ret=[ONE])
        scale = Stub(0x63DA1C, regs=("ecx",), args=1, pop=4, st0=True, ret=[strength_bits])
        regions = [(OBJ, blob(0x110, {0: VT_PAIR, 0xFC: link})), image(read, VT_PAIR, 0x80),
                   (TARGET, blob(0x110, {0: TARGET_VT, 0x30: flags})), (TARGET_VT, blob(0x80, {0x60: 0x7B4B48}))]
        vectors.append(run(read, 0x63D2B8, 81, regions, [scale, hit], stack=[TARGET], **extra))
    # 0x0063D30C: the animation initializer.
    for selector in SELECTORS:
        extra = {}
        stubs = archive_stubs(extra, [0x40800001], [0x40810001], [0x40820001])
        vectors.append(run(read, 0x63D30C, 161, [(OBJ, blob(0x110, {0x70: selector}))], stubs, **extra))
    # 0x0063D3B0: the spawn setup and the linked value.
    vectors.append(run(read, 0x63D3B0, 21, [(OBJ, blob(0x110, {0x6C: 0x1234ABCD}))], [SETUP]))
    # 0x0063D3C8: the collider flags.
    for reversed_, direction, count in ((0, 0, 10), (1, 1, 10), (1, 0, 3), (2, 1, 0), (0xFFFFFFFF, 0, 5)):
        obj = blob(0x110, {0xF0: reversed_, 0xF4: direction, 0xBC: MOTION1, 0xB4: ("f", 2.0), 0xB8: ("f", 1.0)})
        regions = [(OBJ, obj), (MOTION1, blob(0x20, {4: count})), tables(read), image(read, 0x9C6880, 8)]
        vectors.append(run(read, 0x63D3C8, 53, regions, THUNKS + [SET_FLAGS, CLEAR_FLAGS]))
    # 0x0063D400, 0x0063D664: the destructor and the debug slot.
    vectors.append(run(read, 0x63D400, 102, [(OBJ, blob())], [BASE_DTOR, UNREGISTER, RELEASE]))
    vectors.append(run(read, 0x63D664, 34, [], [DEBUG]))
    # 0x0063D468: the constructor with its children; 0x0063D688: the factory.
    records = [
        {0: 0x11111111, 0x0C: ("f", 1.0), 0x10: ("f", 100.0), 0x14: ("f", -2.0), 0x38: 0x5A5A5A5A},
        {0: 0x22222222, 0x0C: ("f", 0.0), 0x10: ("f", -3.25), 0x14: 0, 0x38: 0},
        {0: 0x33333333, 0x0C: 0x7F800000, 0x10: ("f", 3.0e38), 0x14: 0x80000000, 0x38: 0xFFFFFFFF},
    ]
    construct_cases = [
        (("f", 0.0), ("f", 0.0), ("f", 1.0), (CHILD1, CHILD2), records[0]),
        (("f", 1.0), ("f", 1.0), ("f", 0.0), (CHILD1, CHILD2), records[1]),
        (("f", 5.0), ("f", 0.0), ("f", 3.0), (0, CHILD2), records[2]),
        (("f", 0.5), ("f", 1.0), ("f", 1.0), (CHILD1, 0), records[0]),
        (("f", -1.0), ("f", 0.0), ("f", 0.0), (0, 0), records[1]),
    ]

    def construct_world(selector, height, child_selector1, children, record):
        obj = blob(0x110, {0x70: selector, 0x3C: height})
        regions = [(OBJ, obj), (SPAWN, blob(0x40, record)), tables(read), image(read, 0x9C6A40, 0x28), image(read, VT_BLADE, 0x40),
                   (CHILD1, blob(0x110, {0x70: child_selector1})), (CHILD2, blob(0x110, {0x70: ("f", 1.0)}))]
        return regions

    for selector, height, child_selector, children, record in construct_cases:
        extra = {}
        stubs = ([alloc(extra, list(children)), BASE_CTOR, SETUP, INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER]
                 + archive_stubs(extra, [0x40800001, 0x40800002, 0x40800003], [0x40810001, 0x40810002, 0x40810003], [0x40820001, 0x40820002, 0x40820003]))
        vectors.append(run(read, 0x63D468, 508, construct_world(selector, height, child_selector, children, record), stubs,
                           stack=[0x5A5A1234, SPAWN], **extra))
    for allocations in ((0,), (OBJ, CHILD1, CHILD2), (OBJ, 0, CHILD2), (OBJ, CHILD1, 0)):
        extra = {}
        stubs = ([alloc(extra, list(allocations)), BASE_CTOR, SETUP, INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER]
                 + archive_stubs(extra, [0x40800001, 0x40800002, 0x40800003], [0x40810001, 0x40810002, 0x40810003], [0x40820001, 0x40820002, 0x40820003]))
        regions = construct_world(("f", 1.0), ("f", 4.0), ("f", 0.0), allocations, records[0]) + [(PARENT_TASK, dword(0x5A5A1234))]
        vectors.append(run(read, 0x63D688, 0x7B, regions, stubs, ecx=0, stack=[SPAWN], **extra))
    # 0x0063DCD0: the player strike slot.
    strike_cases = [
        # (build mode, slot global, player results, vtable 0x44 results, local id, player ids, in-range results)
        (0, 2, [PLAYERS[2]], [0], 0x77, [0x77] * 4, [1]),
        (0, 1, [PLAYERS[1]], [0], 0x77, [0x77] * 4, [0]),
        (0, 0, [PLAYERS[0]], [1], 0x77, [0x77] * 4, [1]),
        (0, 3, [PLAYERS[3]], [0], 0x77, [0x78] * 4, [1]),
        (0, 5, [0], [0], 0x77, [0x77] * 4, [1]),
        (1, 0, [PLAYERS[0], PLAYERS[1], PLAYERS[2], PLAYERS[3]], [0, 0, 0, 0], 0x77, [0x77] * 4, [1, 0, 1, 1]),
        (1, 0, [PLAYERS[0], 0, PLAYERS[2], 0], [1, 0], 0x77, [0x77, 0, 0x77, 0], [1]),
        (1, 0, [0, PLAYERS[1], 0, PLAYERS[3]], [0, 0], 0x77, [0, 0x77, 0, 0x76], [0, 1]),
        (1, 0, [0, 0, 0, 0], [0], 0x77, [0x77] * 4, [1]),
        (0xFFFFFFFF, 0, [PLAYERS[0]], [0], 0x77, [0x77] * 4, [1]),
    ]
    for mode, slot, players, slot44, local, ids, in_range in strike_cases:
        extra = {}
        obj = blob(0x110, {0: VT_PAIR, 0x60: 0x1000, 0xD4: 0x234})
        regions = [(OBJ, obj), image(read, VT_PAIR, 0x80), (LOCAL_ID, dword(local)), (PLAYER_SLOT, dword(slot))]
        regions += [(PLAYERS[k], blob(0x400, {0x3F0: ids[k]})) for k in range(4)]
        stubs = [returns(extra, "build_modes", 0x6DC358, [mode]), returns(extra, "players", 0x68D5A8, players, args=1),
                 returns(extra, "slot44", 0x63DC9C, slot44, regs=("ecx",), args=1, pop=4),
                 returns(extra, "in_range", 0x7B8338, in_range, regs=("ecx",), args=2, pop=8),
                 Stub(0x63D2B8, regs=("ecx",), args=1, pop=4), Stub(0x63DC7C, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(read, 0x63DCD0, 238, regions, stubs, **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The blade children.

def blade_vectors(read):
    """The blade animation initializer, the steps, the destructor and the constructor."""
    vectors = []
    for selector in SELECTORS:
        extra = {}
        stubs = archive_stubs(extra, [0x40800001], [0x40810001], [0x40820001])
        vectors.append(run(read, 0x63D704, 161, [(OBJ, blob(0x110, {0x70: selector}))], stubs, **extra))
    # The steps: (state, counter, limit, step, cursor).
    runs = [
        (0, 0, 100, 5, 10), (0, 3, 100, 5, 10), (0, 0xFFFFFFFF, 100, 5, 10), (0, 1, 7, -3, 4), (2, 5, 100, 5, 10), (0xFFFFFFFF, 5, 100, 5, 10),
        (1, 5, 100, 5, 10), (1, 5, 100, 5, 96), (1, 5, 100, 5, 95), (1, 5, 100, -5, 3), (1, 5, 100, -5, 5), (1, 5, 100, -5, 4), (1, 5, 100, 0, 0),
        (1, 5, -10, 5, -20), (1, 5, -10, 5, 0), (1, 5, 0, -7, 3), (1, 5, 0x7FFFFFFF, 0x7FFFFFFF, 0x7FFFFFFF), (1, 5, 100, 0x80000000, 0),
        (1, 5, 100, 0x80000000, 0x7FFFFFFF), (1, 5, 5, 0x7FFFFFFF, 0x80000000), (1, 5, 50, -50, 50), (1, 5, 50, -51, 50), (1, 5, 50, 50, 0),
    ]
    for entry, size in ((0x63D7F0, 235), (0x63D7A8, 70)):
        for state, counter, limit, step, cursor in runs:
            obj = blob(0x110, {0x104: state, 0x100: counter, 0xCC: limit, 0xD0: step, 0xD4: cursor, 0xF8: 0x31313131})
            vectors.append(run(read, entry, size, [(OBJ, obj)]))
    vectors.append(run(read, 0x63D8DC, 77, [(OBJ, blob())], [BASE_DTOR]))
    for selector in SELECTORS[:5]:
        extra = {}
        regions = [(OBJ, blob(0x110, {0x70: selector})), (SPAWN, blob(0x40, {0: 0x44444444, 0x30: 0x55555555})), image(read, VT_BLADE, 0x40),
                   image(read, 0x9C6A40, 0x28)]
        stubs = [BASE_CTOR, SETUP] + archive_stubs(extra, [0x40800001], [0x40810001], [0x40820001])
        vectors.append(run(read, 0x63D92C, 124, regions, stubs, stack=[0x5A5A1234, SPAWN], **extra))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The shared slots.

def base_vectors(read):
    """The sound lookup, the difficulty scale, the animation step, the cursor steps and the hit counters."""
    vectors = []
    # 0x0063D9A8: the sound id lookup.
    for mode, index in ((0, 0), (0, 1), (0, 2), (0, 5), (0x22, 0), (0x22, 1), (0x22, 2), (0x22, 5), (0x23, 0), (0x23, 1), (0x23, 2), (0x21, 8)):
        extra = {}
        vectors.append(run(read, 0x63D9A8, 114, [tables(read)], [returns(extra, "modes", 0x807AC0, [mode])], ecx=0, stack=[index], **extra))
    # 0x0063DA1C: the difficulty scale (st0).
    for difficulty in range(4):
        for value in (("f", 1.5), ("f", -7.25), ("f", 0.0), ("f", 5.0e37), ("f", 3.3)):
            raw = bits(value[1]) if isinstance(value, tuple) else value
            vectors.append(scenario_st0(read, 0x63DA1C, 53, [(DIFFICULTY, dword(difficulty))], [], ecx=0, stack=[raw], registers=dict(FPU)))
    # 0x0063DA54: the animation step.
    cases = [
        (0, 10, ("f", 1.0), ("f", 0.5)), (1, 10, ("f", 8.75), ("f", 0.5)), (0, 10, ("f", 8.5), ("f", 0.5)), (1, 0, ("f", 5.0), ("f", 1.0)),
        (0, 10, 0x7FC00000, ("f", 0.5)), (1, 1, ("f", 0.0), ("f", 0.0)), (0, 0x80000000, ("f", 1.0e9), ("f", 1.0e9)),
        (1, 0xFFFFFFFF, ("f", 4.0e9), ("f", 1.0e8)), (0, 3, ("f", 0.0), ("f", -1.0)),
    ]
    for direction, count, frame, step in cases:
        obj = blob(0x110, {0xF4: direction, 0xBC: MOTION1, 0xB4: frame, 0xB8: step})
        regions = [(OBJ, obj), (MOTION1, blob(0x20, {4: count})), tables(read), image(read, 0x9C6880, 8)]
        vectors.append(run(read, 0x63DA54, 93, regions, THUNKS))
    vectors.append(run(read, 0x63DA54, 93, [(OBJ, blob(0x110, {0xF4: 1, 0xBC: 0, 0xB4: ("f", 3.0)})), tables(read), image(read, 0x9C6880, 8)], THUNKS))
    # 0x0063DAB4 and 0x0063DB0C: the cursor steps, on the saw and the pair vtables.
    for vtable in (VT_SAW, VT_PAIR):
        for reversed_, cursor, step in ((0, 0, 3), (0, 5, 3), (0, 0xFFFFFFFF, 1), (1, 10, 3), (1, 3, 3), (1, 2, 5), (1, 0, 0), (1, 0x7FFFFFFF, 0x80000000), (2, 0, 7)):
            obj = blob(0x110, {0: vtable, 0xF0: reversed_, 0xD4: cursor, 0xD0: step})
            vectors.append(run(read, 0x63DAB4, 87, [(OBJ, obj), image(read, vtable, 0x80)], SLOT_STUBS))
        bounded = [
            # (reversed, delay, cursor, step, limit, spawn word)
            (0, 5, 0, 3, 100, 4), (0, 1, 7, 3, 100, 4), (0, 0, 0, 3, 100, 4), (0, 0, 10, 3, 100, 4), (0, 0, 98, 3, 100, 4), (0, 0, 97, 3, 100, 4),
            (0, 0, 100, 0, 100, 4), (0, 0, 2, -3, 100, 4), (0, 0, 3, -3, 100, 4), (0, 0, 5, -3, 100, 0xFFFF), (0, 0xFFFFFFFF, 5, 3, 100, 4),
            (0, 0, 5, -9, 100, 0), (0, 0, 0, 5, -5, 4), (0, 0, 0, 0x7FFFFFFF, 0x7FFFFFFF, 4), (0, 0, 0x7FFFFFFF, 1, 0x7FFFFFFF, 4),
            (0, 0, 0x80000000, 0x80000000, 100, 4), (0, 0, 0, 0x80000000, 100, 4),
            (1, 0, 10, 3, 100, 4), (1, 0, 10, -3, 100, 4), (1, 0, 2, 5, 100, 4), (1, 0, 5, 5, 100, 4), (1, 0, 0, 0, 100, 4), (1, 0, 20, 0x7FFFFFFF, 100, 4),
            (1, 0, 0x7FFFFFFF, 0x80000000, 100, 4), (1, 0, 10, 0x01000001, 100, 4), (3, 0, 4, -4, 100, 4),
        ]
        for reversed_, delay, cursor, step, limit, word in bounded:
            obj = blob(0x110, {0: vtable, 0xF0: reversed_, 0xEC: delay, 0xD4: cursor, 0xD0: step, 0xCC: limit, 0x8C: ("h", word)})
            vectors.append(run(read, 0x63DB0C, 346, [(OBJ, obj), image(read, vtable, 0x80)], SLOT_STUBS))
    # 0x0063DC68, 0x0063DC7C, 0x0063DC9C: the hit counters.
    vectors.append(run(read, 0x63DC68, 20, [(OBJ, blob())]))
    for slot in (0, 1, 3, 4, 0xFFFF, 0x8000):
        player = blob(0x40, {0x1C: ("h", slot)})
        vectors.append(run(read, 0x63DC7C, 31, [(OBJ, blob()), (PLAYERS[0], player)], stack=[PLAYERS[0]]))
    for slot, counter in ((0, 5), (1, 1), (2, 0), (3, 0xFFFFFFFF), (3, 150), (4, 5), (0xFFFF, 5), (0, 0x7FFFFFFF)):
        player = blob(0x40, {0x1C: ("h", slot)})
        obj = blob(0x110, {0xD8 + 4 * min(slot, 3): counter})
        vectors.append(run(read, 0x63DC9C, 51, [(OBJ, obj), (PLAYERS[0], player)], stack=[PLAYERS[0]]))
    return vectors
