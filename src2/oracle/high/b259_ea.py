"""Batch 259, tag ea: 0x0069755C..0x00698374, the player slot tasks, the body scale record, the move speed record and small player records.

Callees outside the range are logging stubs; the in-range functions run for real. Every stub's return list is kept in the vector
under "rets", the attach point the +0x10C virtual writes under "point". The float result of 0x006978A0 is captured by a code cave
that stores st0 at RESULT. The x87 control word is the 53-bit one the original runs with, and every float vector stays on quiet NaNs.
"""

import struct

from vectors import write
from vectors_low import Stub, scenario

FPU = {"fpcw": 0x027F}
QNAN = 0x7FC00000
NEG_QNAN = 0xFFC12345
INF = 0x7F800000
TASK = 0x40200000
PLAYER = 0x40300000
PLAYER_VT = 0x40310000
CAMERA = 0x40400000
PACKET = 0x40210000
SPEED = 0x40220000
HEAD = 0x40230000
OUT = 0x40240000
ITEM = 0x40250000
WEAPON = 0x40260000
UNIT = 0x40270000
SECOND = 0x40280000
RESULT = 0x40F10000
CAVE = 0x41200000
CALLBACK = 0x006AA448
ATTACH = 0x00694320
IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def block(base, size, cells=None, seed=0):
    """A region of size bytes at base; cells map offsets to dwords/floats, ("h", v) words or ("b", v) bytes."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            kind, raw = value
            if kind == "h":
                struct.pack_into("<H", data, offset, raw & 0xFFFF)
            else:
                data[offset] = raw & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return (base, bytes(data))


def run(entry, size, regions, stubs, ecx=0, stack=(), rets=None, patches=(), **extra):
    """One scenario with the 53-bit control word; the stub return lists are kept under "rets"."""
    rets = rets or {}
    extra["rets"] = {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in rets.items()}
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), patches=patches, **extra)


def ret(rets, ident):
    """The return list of one stub."""
    return rets.get(ident, [0])


# ---------------------------------------------------------------------------------------------------------------------------
# 0x0069755C, 0x006976A8: the slot marker task (vtable 0x00B39878).

MARKER_FLAGS = 0x00AF034C
MARKER_COLOR = 0x00AF0370
MARKER_SAVE = 0x00AAB508
MARKER_VIEW = 0x00A48A54
MARKER_MODEL = 0x00AAB330
MARKER_TABLE = 0x0093C900


def marker_stubs(rets):
    """Every callee of the marker draw."""
    skip = (MARKER_FLAGS - (PLAYER + 0x920)) & 0xFFFFFFFF
    stores = [(MARKER_FLAGS, 0x0BAD0001), (MARKER_COLOR, 0x0BAD0002), (MARKER_COLOR + 4, 0x0BAD0003), (MARKER_COLOR + 8, 0x0BAD0004),
              (MARKER_COLOR + 12, 0x0BAD0005)]
    return [Stub(0x0068D5A8, args=1, ret=ret(rets, 0x0068D5A8)), Stub(0x008173B4, regs=("ecx",), ret=ret(rets, 0x008173B4)),
            Stub(0x00689B44, regs=("ecx",), ret=ret(rets, 0x00689B44)), Stub(0x0082D7B0), Stub(0x0082DBAC), Stub(0x00829CC8, regs=("ecx",)),
            Stub(0x008316B4, regs=("ecx", "edx"), deref=[("edx", 12), (("edx", None, skip), 4)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x0082FA0C, regs=("ecx",), args=3, pop=12), Stub(0x0082D710, args=1, deref=[(0, 16)]),
            Stub(0x0082E1E8, args=1, stores=stores), Stub(0x0082DAB0), Stub(0x0082DA80, ret=ret(rets, 0x0082DA80))]


def marker_run(entry, size, counter=3, slot=0x0002, angle=0x1000, rets=None, flags=0x00000100, view=0x00004000, model=0x12345678):
    """One marker scenario."""
    rets = rets or {}
    regions = [block(TASK, 0x24, {0: 0x00B39878, 0x1C: ("b", counter), 0x1D: ("b", 0x5A), 0x1E: ("h", slot), 0x20: angle}, 0x11),
               block(PLAYER + 0x920, 12, {0: 1.5, 4: -2.0, 8: 3.25}), block(MARKER_FLAGS, 4, {0: flags}),
               block(MARKER_COLOR, 16, {0: 0.25, 4: 0.5, 8: 0.75, 12: 1.0}), block(MARKER_SAVE, 20, {}, 0x33),
               block(MARKER_VIEW, 4, {0: CAMERA}), block(CAMERA + 0x190, 8, {4: view}), block(MARKER_MODEL, 4, {0: model}),
               (MARKER_TABLE, IMAGE["read"](MARKER_TABLE, 0xD0))]
    return run(entry, size, regions, marker_stubs(rets), ecx=TASK, rets=rets)


def marker_vectors():
    """0x0069755C and 0x006976A8: each exit and the full draw."""
    vectors = []
    for counter in (0, 1, 5, 12, 13, 0x80, 0xFF):
        vectors.append(marker_run(0x006976A8, 16, counter=counter))
    vectors.append(marker_run(0x0069755C, 330, rets={0x0068D5A8: [0]}))
    vectors.append(marker_run(0x0069755C, 330, rets={0x0068D5A8: [PLAYER], 0x008173B4: [0]}))
    for counter in (0, 13, 0xFF):
        vectors.append(marker_run(0x0069755C, 330, counter=counter, rets={0x0068D5A8: [PLAYER], 0x008173B4: [1]}))
    for hidden in (1, 0xFFFFFFFF, 0x80000000):
        vectors.append(marker_run(0x0069755C, 330, rets={0x0068D5A8: [PLAYER], 0x008173B4: [7], 0x00689B44: [hidden]}))
    for counter, angle, view, flags in ((1, 0, 0, 0), (12, 0xFFFFF800, 0x00008000, 0xFFFFFFFF), (7, 0x7FFFFFFF, 0x7FFFFFFF, 0x11),
                                        (3, 0x12345, 0xFFFF0000, 0xEE)):
        for result in (0, 0x5555AAAA):
            vectors.append(marker_run(0x0069755C, 330, counter=counter, slot=0xFFFF, angle=angle, view=view, flags=flags,
                                      rets={0x0068D5A8: [PLAYER], 0x008173B4: [1], 0x00689B44: [0], 0x0082DA80: [result]}))
    return vectors


# ---------------------------------------------------------------------------------------------------------------------------
# 0x00697988..0x00697F47: the slot tasks (vtables 0x00B39888, 0x00B398C8, 0x00B398D8, 0x00B39898, 0x00B398A8, 0x00B39444).

PARENT_A = 0x00ACA348
PARENT_B = 0x00ACA344
LINK_A = 0x009CB9C4


def task_stubs(rets, point):
    """Every callee of the slot tasks."""
    return [Stub(0x0068D5A8, args=1, ret=ret(rets, 0x0068D5A8)), Stub(0x005CABA4, args=1, ret=ret(rets, 0x005CABA4)),
            Stub(0x008193CC, regs=("ecx",), args=1, pop=4), Stub(0x00509590, args=2, ret=ret(rets, 0x00509590)),
            Stub(0x0050B7A4, args=3, ret=ret(rets, 0x0050B7A4)), Stub(0x00508F14, regs=("ecx",), args=1, pop=4),
            Stub(0x00807D60, ret=ret(rets, 0x00807D60)), Stub(0x006877B0, regs=("ecx",), ret=ret(rets, 0x006877B0)),
            Stub(0x00697268, regs=("ecx",), ret=ret(rets, 0x00697268)),
            Stub(ATTACH, regs=("ecx",), args=2, pop=8, fills=[(1, struct.pack("<3I", *point))]),
            Stub(0x00508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)], ret=ret(rets, 0x00508DB8)),
            Stub(CALLBACK, args=1, ret=ret(rets, CALLBACK))]


def task_run(entry, size, task=None, player=None, stack=(), rets=None, point=(1.0, 2.0, 3.0), ecx=TASK):
    """One slot task scenario."""
    rets = rets or {}
    point = [fb(p) for p in point]
    cells = {0: 0xDEADBEEF, 4: 0x44444444, 8: ("h", 0x0400), 0x1C: ("h", 0x0003), 0x1E: ("h", 0x0005), 0x20: 0}
    cells.update(task or {})
    pcells = {0: PLAYER_VT, 0x1C: ("h", 0x0002), 0x328: 0x8000, 0x32C: ("h", 2), 0x33C: 0x00010000, 0xDF0: 0}
    pcells.update(player or {})
    regions = [block(TASK, 0x28, cells, 0x77), block(PLAYER, 0x20, {k: v for k, v in pcells.items() if k < 0x20}),
               block(PLAYER + 0x328, 0x18, {k - 0x328: v for k, v in pcells.items() if 0x328 <= k < 0x340}),
               block(PLAYER + 0xDF0, 4, {0: pcells[0xDF0]}), block(PLAYER_VT + 0x10C, 4, {0: ATTACH}),
               block(PARENT_A, 4, {0: 0x40500000}), block(PARENT_B, 4, {0: 0x40510000}), block(LINK_A, 8, {0: 0x00A94318, 4: 0x00A94314})]
    return run(entry, size, regions, task_stubs(rets, point), ecx=ecx, stack=stack, rets=rets, point=point)


def task_vectors():
    """The factories, constructors and updates of the slot tasks."""
    vectors = []
    # 0x00697988: the guard flags and states, the allocation and the constructor paths.
    for flags, state in ((0x8000, 2), (0xFFFFFFFF, 0), (0x00010000, 3), (0x00010000, 6), (0x8000, 3)):
        vectors.append(task_run(0x00697988, 199, player={0x33C: flags, 0x32C: ("h", state)}, stack=[PLAYER], ecx=0))
    for state in (2, 0xFFFF, 7, 0x8003):
        vectors.append(task_run(0x00697988, 199, player={0x32C: ("h", state), 0x1C: ("h", 0xFFFE)}, stack=[PLAYER], ecx=0,
                                rets={0x005CABA4: [0]}))
    for player, effect in ((0, 0), (PLAYER, 0), (PLAYER, 0x40600000)):
        vectors.append(task_run(0x00697988, 199, player={0x1C: ("h", 0x0001)}, stack=[PLAYER], ecx=0,
                                rets={0x005CABA4: [TASK], 0x0068D5A8: [player], 0x00509590: [effect]}))
    # 0x00697A50, 0x00697B00, 0x00697B2C directly.
    for player, effect, word8 in ((0, 0, 0x0400), (PLAYER, 0, 0x0000), (PLAYER, 0, 0xFFFE), (PLAYER, 0x40600000, 0x0401)):
        vectors.append(task_run(0x00697A50, 175, task={8: ("h", word8)}, stack=[0x40500000, 0xABCD0004],
                                rets={0x0068D5A8: [player], 0x00509590: [effect]}))
    vectors.append(task_run(0x00697B00, 42, stack=[0x40510000, 0x12345678]))
    for player in (0, PLAYER):
        vectors.append(task_run(0x00697B2C, 12, task={0x1C: ("h", 0x8001)}, rets={0x0068D5A8: [player]}))
    # 0x00697B38: each exit and the effect move.
    vectors.append(task_run(0x00697B38, 133, rets={0x0068D5A8: [0]}))
    vectors.append(task_run(0x00697B38, 133, player={0x328: 0xFFFF7FFF}, rets={0x0068D5A8: [PLAYER]}))
    vectors.append(task_run(0x00697B38, 133, rets={0x0068D5A8: [PLAYER], 0x00807D60: [0]}))
    vectors.append(task_run(0x00697B38, 133, task={8: ("h", 0xFFFF)}, rets={0x0068D5A8: [PLAYER], 0x00807D60: [1], 0x006877B0: [0]}))
    vectors.append(task_run(0x00697B38, 133, rets={0x0068D5A8: [PLAYER], 0x00807D60: [1], 0x006877B0: [5], 0x00697268: [0]}))
    for point in ((1.0, 2.0, 3.0), (-7.5, -10.0, 0.0), (QNAN, 1.0e30, INF), (0.0, NEG_QNAN, 1.0), (5.0, 1.0e-40, -2.0), (0.0, 0.1, 0.0)):
        vectors.append(task_run(0x00697B38, 133, player={0x328: 0xFFFFFFFF}, point=point,
                                rets={0x0068D5A8: [PLAYER], 0x00807D60: [1], 0x006877B0: [1], 0x00697268: [0x40600000],
                                      0x00508DB8: [0x13579BDF]}))
    # 0x00697BC0: the countdown, the effect and the release.
    for counter in (5, 1, 0x80000000):
        vectors.append(task_run(0x00697BC0, 82, task={0x20: counter}))
    for counter, player, effect, word8 in ((0, 0, 0, 0x0400), (0xFFFFFFFF, PLAYER, 0, 0x0000), (0, PLAYER, 0x40600000, 0xFFFF),
                                           (0x80000001, PLAYER, 0x40600000, 0x8000)):
        vectors.append(task_run(0x00697BC0, 82, task={0x20: counter, 8: ("h", word8), 0x1C: ("h", 0xF00D)},
                                rets={0x0068D5A8: [player], 0x0050B7A4: [effect]}))
    # 0x00697C14 and 0x00697C88.
    for alloc, player, effect in ((0, 0, 0), (TASK, 0, 0), (TASK, PLAYER, 0), (TASK, PLAYER, 0x40600000)):
        vectors.append(task_run(0x00697C14, 115, stack=[0xFFFF0007], ecx=0, rets={0x005CABA4: [alloc], 0x0068D5A8: [player], 0x0050B7A4: [effect]}))
    vectors.append(task_run(0x00697C88, 157, stack=[0x40510000, 0x00128009], rets={0x0068D5A8: [PLAYER], 0x0050B7A4: [0x40600000]}))
    # 0x00697D28: the member update with the +0xDF0 gate.
    vectors.append(task_run(0x00697D28, 54, rets={0x0068D5A8: [0]}))
    for gate in (1, 0x80000000):
        vectors.append(task_run(0x00697D28, 54, player={0xDF0: gate}, task={0x20: CALLBACK}, rets={0x0068D5A8: [PLAYER]}))
    for callback, word8 in ((0, 0x0400), (CALLBACK, 0x0000), (CALLBACK, 0xFFFF)):
        vectors.append(task_run(0x00697D28, 54, task={0x20: callback, 8: ("h", word8)}, rets={0x0068D5A8: [PLAYER], CALLBACK: [0x99]}))
    # 0x00697D60 and 0x00697DD8.
    for alloc in (0, TASK):
        vectors.append(task_run(0x00697D60, 119, stack=[0x5A5A0009, CALLBACK], ecx=0, rets={0x005CABA4: [alloc]}))
    vectors.append(task_run(0x00697DD8, 53, stack=[0xFFFFFFFF, 0x00685490]))
    # 0x00697E10.
    vectors.append(task_run(0x00697E10, 44, rets={0x0068D5A8: [0]}))
    for callback, word8 in ((0, 0x0400), (CALLBACK, 0x1234), (CALLBACK, 0xFFFE)):
        vectors.append(task_run(0x00697E10, 44, task={0x20: callback, 8: ("h", word8)}, rets={0x0068D5A8: [PLAYER]}))
    # 0x00697E3C and 0x00697EB8.
    for alloc, delay in ((0, 2), (TASK, 2), (TASK, 0xFFFF8000), (TASK, 0x0001FFFF)):
        vectors.append(task_run(0x00697E3C, 124, stack=[0xABCD0003, delay, CALLBACK], ecx=0, rets={0x005CABA4: [alloc]}))
    vectors.append(task_run(0x00697EB8, 63, stack=[0x00010002, 0xFFFF7FFF, 0x00685490]))
    # 0x00697EF8: the delayed callback.
    for word8 in (0x0400, 0xFFFF):
        vectors.append(task_run(0x00697EF8, 79, task={8: ("h", word8)}, rets={0x0068D5A8: [0]}))
    for delay in (5, 1, 0x8000):
        vectors.append(task_run(0x00697EF8, 79, task={0x1E: ("h", delay), 0x20: CALLBACK}, rets={0x0068D5A8: [PLAYER]}))
    for delay, callback, word8 in ((0, CALLBACK, 0x0000), (0xFFFF, 0, 0x0400), (0x8001, CALLBACK, 0x0001), (0, 0, 0xFFFE)):
        vectors.append(task_run(0x00697EF8, 79, task={0x1E: ("h", delay), 0x20: callback, 8: ("h", word8)}, rets={0x0068D5A8: [PLAYER]}))
    return vectors


# ---------------------------------------------------------------------------------------------------------------------------
# 0x006976B8..0x0069792B: the body scale record (player +0x688) and the move speed record (player +0x6B8).

LOCAL_SLOT = 0x00A9C4F4
ONLINE = 0x00A95624
BASE_SPEED = 0x00A94300


def scale_stubs(rets, packet):
    """Every callee of the body scale and move speed functions; packet is the length of the record 0x008003E0 sends."""
    return [Stub(0x0068D5A8, args=1, ret=ret(rets, 0x0068D5A8)), Stub(0x008003E0, regs=("ecx",), deref=[("ecx", packet)], ret=ret(rets, 0x008003E0)),
            Stub(0x004D85BC, args=3, deref=[(0, 12), (1, 12)], ret=ret(rets, 0x004D85BC)),
            Stub(0x006A9B30, regs=("ecx",), deref=[("ecx", 8)], ret=ret(rets, 0x006A9B30)),
            Stub(0x006A9E70, regs=("ecx",), deref=[("ecx", 4)], ret=ret(rets, 0x006A9E70)), Stub(0x00690344, regs=("ecx",), ret=ret(rets, 0x00690344))]


def result_cave():
    """Routes the final float load of 0x006978A0 through a cave that also stores it at RESULT."""
    jump = b"\xe9" + struct.pack("<i", CAVE - (0x0069790B + 5))
    body = b"\xd9\x04\x24" + b"\xd9\x15" + struct.pack("<I", RESULT) + b"\x59\x5d\xc2\x08\x00"
    return [(0x0069790B, jump), (CAVE, body)]


def scale_run(entry, size, record=None, player=None, speed=None, stack=(), rets=None, packet=8, local=2, online=1, base=1.25,
              ecx=TASK, capture=False):
    """One body scale or move speed scenario."""
    rets = rets or {}
    rcells = {0: ("h", 0x0002), 2: ("h", 0x5555), 4: 0x00000010, 8: 1.5}
    rcells.update(record or {})
    pcells = {0x32C: ("h", 0), 0x68C: 0x10, 0x690: 2.0}
    pcells.update(player or {})
    scells = {0: 0x0BADF00D, 8: 0x0BADF00E, 0xC: 0}
    scells.update(speed or {})
    regions = [block(TASK, 0x30, rcells, 0x66), block(PLAYER + 0x32C, 4, {0: pcells[0x32C]}),
               block(PLAYER + 0x688, 0x10, {4: pcells[0x68C], 8: pcells[0x690]}, 0x22), block(SPEED, 0x10, scells),
               block(LOCAL_SLOT, 4, {0: local}), block(ONLINE, 4, {0: online}), block(BASE_SPEED, 4, {0: base})]
    patches = ()
    if capture:
        regions.append(block(RESULT, 4, {0: 0xCCCCCCCC}))
        patches = result_cave()
    return run(entry, size, regions, scale_stubs(rets, packet), ecx=ecx, stack=stack, rets=rets, patches=patches)


def scale_vectors():
    """The scale subcommands, their handlers and the move speed scaling."""
    vectors = []
    # 0x006976B8: the state-2 exit, the local player camera offsets and the send.
    vectors.append(scale_run(0x006976B8, 92, player={0x32C: ("h", 2)}, rets={0x0068D5A8: [PLAYER]}))
    for state, local, slot in ((2, 2, 2), (1, 2, 2), (0xFFFF, 3, 2), (0x0102, 0x10002, 2)):
        for scale in (1.5, 0.0, -3.0e-39):
            vectors.append(scale_run(0x006976B8, 92, record={0: ("h", slot), 8: scale}, player={0x32C: ("h", state)}, local=local,
                                     rets={0x0068D5A8: [PLAYER if state != 0xFFFF else 0], 0x008003E0: [0x2468], 0x004D85BC: [0x77]}))
    vectors.append(scale_run(0x006976B8, 92, record={0: ("h", 0xFFFF), 8: QNAN}, local=0xFFFF, rets={0x0068D5A8: [0]}))
    # 0x00697714 directly.
    for scale in (1.0, 2.5, -0.75, 3.0e38, 1.0e-30, QNAN, INF, 0.1):
        vectors.append(scale_run(0x00697714, 91, record={8: scale}, rets={0x004D85BC: [0xFEDC]}))
    # 0x00697770.
    vectors.append(scale_run(0x00697770, 63, player={0x32C: ("h", 2)}, packet=4, rets={0x0068D5A8: [PLAYER]}))
    for player, state in ((0, 2), (PLAYER, 3), (PLAYER, 0xFFFE)):
        vectors.append(scale_run(0x00697770, 63, record={0: ("h", 0xC0DE)}, player={0x32C: ("h", state)}, packet=4,
                                 rets={0x0068D5A8: [player], 0x008003E0: [0x1357]}))
    # 0x006977B0 and 0x00697824: the handlers.
    packet = (PACKET, struct.pack("<BBHI", 0x87, 2, 0x0003, fb(4.5)) + b"\x99" * 8)
    for valid, player, online in ((0, PLAYER, 1), (1, 0, 1), (1, PLAYER, 0), (1, PLAYER, 2), (1, PLAYER, 1), (0x100, PLAYER, 1)):
        for flags in (0x10, 0xFFFFFFFE):
            vectors.append(handler_run(0x006977B0, 95, packet, player, online, flags, {0x006A9B30: [valid], 0x0068D5A8: [player]}))
    for valid, player, online in ((0, PLAYER, 1), (1, 0, 1), (1, PLAYER, 0), (1, PLAYER, 1), (7, PLAYER, 1)):
        for flags in (0x11, 0xFFFFFFFF):
            vectors.append(handler_run(0x00697824, 72, packet, player, online, flags, {0x006A9E70: [valid], 0x0068D5A8: [player]}))
    # 0x00697810 and 0x0069786C directly.
    for flags in (0, 1, 0xFFFFFFFE):
        vectors.append(scale_run(0x00697810, 19, record={4: flags}, stack=[fb(0.25)]))
        vectors.append(scale_run(0x0069786C, 10, record={4: flags}))
    # 0x006978A0 and 0x0069788C: the slow, flag-8 and multiplier paths, the float result captured.
    for slowed, flag8, scaled in ((1, 0, 0), (1, 8, 1), (0, 8, 0), (0, 8, 1), (0, 0, 0), (0, 0xFFFFFFF7, 1), (0xFF000000, 0, 1)):
        for value, multiplier in ((4.0, 2.0), (0.3, 1.7), (QNAN, 2.0), (1.0, NEG_QNAN), (3.0e38, 4.0), (1.0e-39, 0.5), (-2.0, INF)):
            if scaled == 0 and multiplier != 2.0:
                continue
            vectors.append(scale_run(0x006978A0, 115, player={0x68C: 0xFFFFFFFF if scaled else 0xFFFFFFFE, 0x690: multiplier},
                                     speed={0xC: flag8}, stack=[PLAYER, fb(value)], ecx=SPEED, capture=True, rets={0x00690344: [slowed]}))
    for base, scaled in ((1.25, 1), (0.5, 0), (QNAN, 1)):
        vectors.append(scale_run(0x0069788C, 18, player={0x68C: scaled, 0x690: 0.8}, speed={0xC: 8}, base=base, stack=[PLAYER], ecx=SPEED,
                                 capture=True))
    # 0x00697878 and 0x00697914: the stored results.
    for scaled, slowed in ((1, 0), (0, 1), (0, 0)):
        vectors.append(scale_run(0x00697878, 20, player={0x68C: scaled, 0x690: 1.1}, base=0.9, stack=[PLAYER], ecx=SPEED, rets={0x00690344: [slowed]}))
        vectors.append(scale_run(0x00697914, 24, player={0x68C: scaled, 0x690: 1.1}, speed={0xC: 0x8}, stack=[PLAYER, fb(7.25)], ecx=SPEED,
                                 rets={0x00690344: [slowed]}))
    return vectors


def handler_run(entry, size, packet, player, online, flags, rets):
    """One handler scenario with the packet region."""
    rcells = {0x32C: ("h", 0), 0x68C: flags, 0x690: 2.0}
    regions = [block(PLAYER + 0x32C, 4, {0: rcells[0x32C]}), block(PLAYER + 0x688, 0x10, {4: flags, 8: 2.0}, 0x22),
               block(ONLINE, 4, {0: online}), packet]
    return run(entry, size, regions, scale_stubs(rets, 8), ecx=0, stack=[PACKET], rets=rets)


# ---------------------------------------------------------------------------------------------------------------------------
# 0x00697944..0x00698373: the bounded counters, the trail record, the stat snapshots, the head position, the status timer and
# the render state record.

TIMER_TABLE = 0x00AAFCA0
RENDER_STATE = (0x00AF034C, 0x00AF0360, 0x00AF0370)


def record_stubs(rets):
    """Every callee of the small records."""
    return [Stub(0x007BA980, regs=("ecx",), ret=ret(rets, 0x007BA980)), Stub(0x008114B0, args=2, ret=ret(rets, 0x008114B0)),
            Stub(0x00814C5C, args=1, ret=ret(rets, 0x00814C5C)), Stub(0x0082D6F0, args=1), Stub(0x0082D6FC, args=2),
            Stub(0x0082D710, args=1, deref=[(0, 16)], ret=ret(rets, 0x0082D710))]


def record_run(entry, size, regions, stack=(), rets=None, ecx=TASK):
    """One small-record scenario."""
    return run(entry, size, regions, record_stubs(rets or {}), ecx=ecx, stack=stack, rets=rets or {})


def record_vectors():
    """The small player records."""
    vectors = []
    values = (0xFFFFFFFF, 0, 1, 50, 99, 100, 0x7FFFFFFF, 0x80000000)
    for value in values:
        vectors.append(record_run(0x00697944, 20, [block(TASK, 8, {0: 0x5555})], stack=[value]))
        vectors.append(record_run(0x00697958, 14, [block(TASK, 8, {0: value})]))
    for value, amount in ((10, 3), (10, 10), (10, 11), (0, 0), (0x80000000, 1), (0x7FFFFFFF, 0xFFFFFFFF), (5, 0xFFFFFFFB), (0xFFFFFFFF, 0)):
        vectors.append(record_run(0x00697968, 31, [block(TASK, 8, {0: value, 4: 0x1111})], stack=[amount]))
        vectors.append(record_run(0x006981F8, 34, [block(TASK, 0xC, {0: 0x2222, 4: value, 8: 0x3333})], stack=[amount]))
    vectors.append(record_run(0x00697F48, 234, [block(TASK, 0x90, {}, 0xEE)]))
    # 0x00698034: the combined stats and the two words from the player.
    stat_sets = [
        ({0: ("h", 100), 2: ("h", 50), 4: ("h", 20), 8: ("h", 30), 0xA: ("h", 15), 0xC: ("h", 7)}, {2: ("h", 40), 4: ("h", 25)},
         {0: ("h", 5), 2: ("h", 1), 4: ("h", 2), 6: ("h", 3), 8: ("h", 4), 0xA: ("h", 5), 0x1C: 10}),
        ({0: ("h", 0xFFF0), 4: ("h", 0x8000), 8: ("h", 0xFF00), 0xA: ("h", 0xFFF6), 0xC: ("h", 0xFFFF)}, {2: ("h", 3), 4: ("h", 0xFFFD)},
         {0: ("h", 0x7FFF), 0x1C: 0x0001FFFF}),
        ({0: ("h", 0x7FFF), 8: ("h", 0x7FFF), 0xA: ("h", 0x7FFF), 4: ("h", 1)}, {2: ("h", 0x7FFF), 4: ("h", 0x7FFF)}, {0: ("h", 0xFFFF), 0x1C: 1}),
        ({0xA: ("h", 0x8000)}, {4: ("h", 0x8000)}, {0x1C: 0xFFFF0000}),
    ]
    for item, weapon, unit in stat_sets:
        regions = [block(OUT, 0x20, {}, 0xAB), block(PLAYER + 0x2B8, 8, {4: ("h", 0x1234), 6: ("h", 0xFEDC)}), block(ITEM, 0x10, item, 0x01),
                   block(WEAPON, 8, weapon, 0x02), block(UNIT, 0x20, unit, 0x03)]
        vectors.append(record_run(0x00698034, 70, regions, stack=[OUT, PLAYER, ITEM, WEAPON, UNIT], ecx=0))
    # 0x00698150: the word differences.
    for first, second in ((0x10, 0x30), (0xFFFF, 0x0001), (0x8000, 0x7FFF)):
        regions = [block(ITEM, 0x1C, {k: ("h", first + k) for k in (0, 2, 4, 6, 8, 0xA, 0x16, 0x18)}, 0x41),
                   block(WEAPON, 0x1C, {k: ("h", second * (k + 1)) for k in (0, 2, 4, 6, 8, 0xA, 0x16, 0x18)}, 0x42), block(OUT, 0x1C, {}, 0x43)]
        vectors.append(record_run(0x00698150, 126, regions, stack=[ITEM, WEAPON, OUT], ecx=0))
    regions = [block(ITEM, 0x1C, {k: ("h", k * 3) for k in (0, 2, 4, 6, 8, 0xA, 0x16, 0x18)}, 0x41),
               block(WEAPON, 0x1C, {k: ("h", k * 7) for k in (0, 2, 4, 6, 8, 0xA, 0x16, 0x18)}, 0x42)]
    vectors.append(record_run(0x00698150, 126, regions, stack=[ITEM, WEAPON, ITEM], ecx=0))
    # 0x006981D0: the head position.
    for height, y in ((10.0, 2.0), (0.1, 0.3), (QNAN, 1.0), (1.0, NEG_QNAN), (3.0e38, 3.0e38), (-1.0e-40, 0.0), (INF, -5.5)):
        regions = [block(TASK, 0x10, {}, 0x5C), block(PLAYER + 0x38, 0xC, {0: 4.5, 4: y, 8: -8.25}), block(PLAYER + 0x2B4, 4, {0: HEAD}),
                   block(HEAD + 0x10, 4, {0: height})]
        vectors.append(record_run(0x006981D0, 39, regions, stack=[PLAYER]))
    # 0x0069821C, 0x006982B0, 0x006982BC, 0x006982D8: the status timer.
    for flags in (2, 0xFFFFFFFF):
        vectors.append(record_run(0x0069821C, 148, [block(TASK, 8, {0: flags, 4: 7}), block(TIMER_TABLE, 4, {0: 0x40700000})], stack=[PLAYER]))
    for flags, counter, active in ((1, 7, 0x10), (0x11, 0, 1), (0, 5, 1), (0, 1, 1), (0, 0, 0xFFFFFFFF), (0, 0xFFFFFFFF, 1), (0x80, 0x80000000, 1),
                                   (1, 3, 0), (0, 3, 0), (0xFFFFFFFC, 9, 0), (0xFFFFFFFD, 9, 0)):
        vectors.append(record_run(0x0069821C, 148, [block(TASK, 8, {0: flags, 4: counter}), block(TIMER_TABLE, 4, {0: 0x40700000})],
                                  stack=[PLAYER], rets={0x007BA980: [0x2A], 0x008114B0: [active], 0x00814C5C: [0xA5A5]}))
    for flags in (0, 1, 0xFFFFFFFE):
        vectors.append(record_run(0x006982B0, 12, [block(TASK, 8, {0: flags, 4: 3})], rets={0x00814C5C: [0x31]}))
        vectors.append(record_run(0x006982D8, 19, [block(TASK, 8, {0: flags, 4: 3})], rets={0x00814C5C: [0x32]}))
    for counter in (0, 1, 2, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(record_run(0x006982BC, 26, [block(TASK, 8, {0: 0x1, 4: counter})]))
    # 0x006982EC, 0x0069836C, 0x0069830C, 0x00698348: the render state record.
    vectors.append(record_run(0x006982EC, 29, [block(TASK, 0x30, {}, 0xC3)]))
    vectors.append(record_run(0x0069836C, 8, [block(TASK, 0x24, {}, 0xC4)]))
    for seed in (0x10, 0xF0):
        regions = [block(TASK, 0x20, {}, 0x99), block(RENDER_STATE[0], 4, {0: seed * 0x01010101}), block(RENDER_STATE[1], 8, {0: seed + 1, 4: seed + 2}),
                   block(RENDER_STATE[2], 0x10, {0: seed + 3, 4: seed + 4, 8: seed + 5, 12: seed * 0x1000000 + 6})]
        vectors.append(record_run(0x0069830C, 57, regions))
    for result in (0, 0x7777):
        regions = [block(TASK, 0x20, {0: 0x00000811, 4: 0xFFFFFFFF, 8: 0x800, 0xC: 0.5, 0x10: 0.25, 0x14: 1.0, 0x18: QNAN})]
        vectors.append(record_run(0x00698348, 35, regions, rets={0x0082D710: [result]}))
    return vectors


def combat_overflow_vectors():
    """0x0069807C (already ported, cdecl with an unused second argument): accuracy sums past the 16-bit range and mixed signs."""
    vectors = []
    sums = ((0x7FFF, 0x7FFF), (0x8000, 0x8000), (0x7FFF, 0x8000), (0x8000, 0x0001), (0x7FFF, 0x0010), (0xFFF6, 0x0003), (0x0064, 0xFF9C),
            (0x4000, 0x4000), (0xC000, 0xBFFF))
    for accuracy, bonus in sums:
        regions = [block(OUT, 0x20, {}, 0xAB), block(ITEM, 0x10, {0: ("h", 0x0102), 2: ("h", 0x0304), 4: ("h", 0x0011), 8: ("h", 0xFFF0), 0xA: ("h", accuracy),
                                                                 0xC: ("h", 0x0506)}, 0x01),
                   block(WEAPON, 8, {2: ("h", 0x0708), 4: ("h", bonus)}, 0x02), block(UNIT, 0x20, {0: ("h", 0xFFFE), 0x1C: 0x00010020}, 0x03)]
        vectors.append(record_run(0x0069807C, 212, regions, stack=[OUT, PLAYER, ITEM, WEAPON, UNIT], ecx=0))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0069755C_player_attached_task_marker.json", marker_vectors())
    write("006976B8_player_body_scale_record.json", scale_vectors())
    write("00697944_player_auxiliary_records.json", record_vectors())
    write("00697988_player_attached_task_updates.json", task_vectors())
    write("0069807C_player_combat_stats_overflow.json", combat_overflow_vectors())
