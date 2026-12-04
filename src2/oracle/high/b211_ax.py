"""Batch 211, tag ax: 0x0064C304..0x0064CB44, the party gate window object's step (a state machine on the word at +0xE4)."""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OUTER = 0x40510000
INNER = 0x40520000
NEW_INNER = 0x40530000
RELEASE = 0x40540000
PLAYERS = 0x40600000
TABLE = 0x40702000
TABLE_A = 0x40700000
TABLE_B = 0x40701000

SLOT = 0xA9C4F4
ACTIVE = 0x9C9558
AREA = 0xAAFCA0
TABLE_GLOBAL = 0xA8F434
SLOT_VALUE = 0x13572468
AREA_VALUE = 0x2468ACE0
MINUS_ONE = 0xFFFFFFFF


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells, seed):
    """A region body of size bytes (seed filled) with (offset: dword) cells; a ("h", value) cell is a word."""
    data = bytearray(fill(size, seed))
    for offset, value in cells.items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def player(index):
    """The three record fragments of the player behind slot pointer index (0 matching and flagged, 1 matching, 2 other area, 3 matching)."""
    base = PLAYERS + 0x1000 * index
    position = struct.pack("<3I", bits(1.0 + index), bits(2.0), bits(-3.0)) + fill(4, 0x70 + index)
    return [(base + 0x38, position), (base + 0x33C, dword([0xFFFFFFF1, 0xFFFFFFFE, 0x3, 0x0][index])),
            (base + 0x3F0, dword(AREA_VALUE if index != 2 else 0x11111111))]


def pointer(index):
    """The pointer value a slot lookup returns for player index (None: an empty slot)."""
    return 0 if index is None else PLAYERS + 0x1000 * index


def stubs(returns):
    """Every callee of 0x0064C304 as a logging stub; returns maps a stub name to its successive return values."""
    def r(name, default=0):
        return returns.get(name, [default])

    return [
        Stub(0x52CF54, ret=r("gate")),
        Stub(0x64BEF4, regs=("ecx",), args=1, pop=4),
        Stub(0x64CB44, regs=("ecx",)),
        Stub(0x64CBB4, regs=("ecx",), args=1, pop=4, ret=r("range")),
        Stub(0x64CC10, regs=("ecx",), args=1, pop=4),
        Stub(0x68D5A8, args=1, ret=r("players")),
        Stub(0x7127B0, regs=("ecx",)),
        Stub(0x714AB0, args=2, deref=[(1, 8)], ret=r("newouter")),
        Stub(0x714D34, regs=("ecx",), args=2, pop=8),
        Stub(0x714D7C, regs=("ecx",), args=2, pop=8),
        Stub(0x714DF8, regs=("ecx",), args=2, pop=8),
        Stub(0x717D68),
        Stub(0x717F08, args=1),
        Stub(0x718078, args=1),
        Stub(0x73CD8C, args=2, ret=r("newinner")),
        Stub(0x73CE50, regs=("ecx",), ret=r("flag2")),
        Stub(0x73CE70, regs=("ecx",), args=3, pop=12),
        Stub(0x73D0B0, regs=("ecx",), args=3, pop=12),
        Stub(0x73D114, regs=("ecx",), ret=r("flag4")),
        Stub(0x73D134, regs=("ecx",), ret=r("result")),
        Stub(0x73D148, regs=("ecx",), args=1, pop=4),
        Stub(0x73D170, regs=("ecx",)),
        Stub(0x73EC50, args=1, ret=r("text", 0x6000)),
        Stub(0x78EA50, args=2, st0=True, ret=r("dist"), deref=[(0, 12), (1, 12)]),
        Stub(0x791748, args=1),
        Stub(0x79317C, args=1, ret=r("entry", 0x7000)),
        Stub(0x7A61A4, ret=r("scene")),
        Stub(0x8003E0, regs=("ecx",), deref=[("ecx", 6)]),
    ]


def vector(read, state=2, mode=0, c0=0, inner=0, outer=0, count=2, flags=(1, 0, 1, 1), radius=100.0, release=0, active=0,
           **returns):
    """One run of the step; inner and outer are the window pointers at +0x1CC and +0x1C8, extra lists are stub return values."""
    cells = {0x1C: 0x9876ABCD, 0x38: bits(5.0), 0x3C: bits(6.0), 0x40: bits(7.0),
             0xAC: radius if isinstance(radius, int) else bits(radius), 0xB0: release, 0xD4: 0x11111111, 0xD8: 0x22222222,
             0x1B8: count, 0x1C0: c0, 0x1C8: outer, 0x1CC: inner, 0x1D4: 0x33333333, 0x1D8: 0x44444444,
             0xE0: ("h", 0xE0E0), 0xE2: ("h", mode), 0xE4: ("h", state), 0xE6: ("h", 0xE6E6)}
    for slot, flag in enumerate(flags):
        cells[0x1A8 + 4 * slot] = flag
    regions = [(OBJ, blob(0x1E0, cells, 0x5A)), (OUTER + 0x84, dword(0xFFFF0123)),
               (TABLE_A + 8, dword(0xA1B2C3D4)), (TABLE_B + 0x2C, dword(0xE5F60718)),
               (TABLE + 0x42C, struct.pack("<2I", TABLE_A, TABLE_B)), (SLOT, dword(SLOT_VALUE)),
               (ACTIVE, dword(active)), (AREA, dword(AREA_VALUE)), (TABLE_GLOBAL, dword(TABLE))]
    for k in range(4):
        regions += player(k)
    return scenario(read, 0x64C304, 2110, regions, stubs(returns), ecx=OBJ, registers=dict(FPU), **returns)


def generate(read):
    """Write the fixture."""
    vectors = []

    def add(**kwargs):
        vectors.append(vector(read, **kwargs))

    # The guard word and the state dispatch.
    for c0 in (1, 0, 2, 0x80000000, 0xFFFFFFFF):
        add(c0=c0, state=2, inner=INNER, outer=OUTER, flag4=[1])
    add(c0=1, state=0)
    add(c0=1, state=4, range=[1])
    for state in (5, 6, 7, 0x0100, 0x8000, 0xFFFF, 0xFFFE, 0x7FFF):
        add(state=state)
    # State 0: the table globals.
    add(state=0)
    add(state=0, mode=1)
    # State 3: the slot handler.
    add(state=3)
    # State 4: range check, scene gate, party gate and the player loop.
    for rng in (0, 1, 0x80000000, MINUS_ONE):
        add(state=4, range=[rng])
    add(state=4, range=[1], active=0)
    add(state=4, range=[1], active=1, scene=[0xA])
    add(state=4, range=[1], active=1, scene=[0xC])
    add(state=4, range=[1], active=1, scene=[0xB], gate=[0])
    ok_players = [pointer(0), pointer(1), pointer(3), 0]
    base4 = dict(state=4, range=[1], active=1, scene=[0xB], gate=[1])
    add(**base4, players=[0, 0, 0, 0])
    nan, inf = 0x7FC00000, 0x7F800000
    for dist in ([0.0, 5.0, 10000.0], [0.0, 10000.0, 10000.0], [0.0, 10000.0, 10000.5], [0.0, 0.0, nan], [inf, 0.0, 0.0],
                 [0xFF800000, 0.0, 0.0], [1, 0.0, 0.0], [0.0, 0x80000000, nan]):
        add(**base4, players=ok_players, dist=[d if isinstance(d, int) else bits(d) for d in dist])
    add(**base4, players=[pointer(0), pointer(2), pointer(1), pointer(3)], dist=[0, 0, 0])
    add(**base4, players=[pointer(2), 0, 0, 0], dist=[0])
    add(**base4, players=[pointer(2), pointer(2), pointer(2), pointer(2)], dist=[0])
    add(**base4, players=[0, 0, 0, pointer(3)], dist=[bits(99999.0)])
    for radius in (0.0, -50.0, 1e30, float("inf"), 1e-30, nan, 0xFFC00001, 0x80000000):
        add(**base4, players=ok_players, dist=[bits(1.0), bits(2500.0), 0], radius=radius)
    for radius, distance in ((3.0, 9.0), (3.0, 9.000001), (3.0, 8.9999), (0.1, 0.010000001), (1e19, 1e38)):
        add(**base4, players=[pointer(0), 0, 0, 0], dist=[bits(distance)], radius=radius)

    # States 1 and 2 share the window build; state 1 then returns to state 2, state 2 runs the answer logic.
    for release in (0, RELEASE):
        for outer in (0, OUTER):
            add(state=1, range=[0], release=release, outer=outer)
    prep_cases = [
        # mode, inner, created inner, outer, created outer, count, flags, players
        (0, 0, NEW_INNER, 0, OUTER, 3, (1, 0, 5, 9), []),
        (0, 0, 0, 0, OUTER, 3, (1, 0, 5, 9), []),
        (0, INNER, NEW_INNER, 0, OUTER, 1, (0, 0, 0, 0), []),
        (0, INNER, NEW_INNER, OUTER, OUTER, 4, (1, 1, 1, 1), []),
        (0, INNER, 0, OUTER, 0, 0, (1, 1, 1, 1), []),
        (0, INNER, 0, OUTER, 0, MINUS_ONE, (1, 1, 1, 1), []),
        (0, INNER, 0, OUTER, 0, 0x80000000, (1, 1, 1, 1), []),
        (0, INNER, 0, 0, 0, 3, (1, 1, 1, 1), []),
        (0, INNER, 0, 0, OUTER, 0, (1, 1, 1, 1), []),
        (1, 0, NEW_INNER, 0, OUTER, 3, (1, 0, 5, 9), [pointer(0), pointer(1), 0]),
        (1, 0, 0, 0, OUTER, 3, (1, 0, 5, 9), [pointer(3), pointer(0), pointer(2)]),
        (1, INNER, NEW_INNER, OUTER, OUTER, 4, (0, 1, 0, 1), [0, pointer(1), pointer(0), pointer(3)]),
        (1, INNER, 0, OUTER, 0, 5, (1, 1, 1, 1), [pointer(2), pointer(0), 0, pointer(1), pointer(0)]),
        (1, INNER, 0, OUTER, 0, 1, (0,), [pointer(0)]),
        (1, INNER, 0, OUTER, 0, 1, (0,), [pointer(1)]),
        (1, INNER, 0, OUTER, 0, 2, (0, 0), [0, 0]),
        (2, 0, NEW_INNER, 0, OUTER, 2, (1, 1), [pointer(0), pointer(0)]),
        (2, INNER, NEW_INNER, OUTER, OUTER, 2, (1, 1), [pointer(0), pointer(0)]),
        (0xFFFF, 0, NEW_INNER, OUTER, OUTER, 2, (1, 1), [pointer(0), pointer(0)]),
        (0x0100, 0, NEW_INNER, OUTER, OUTER, 2, (1, 1), [pointer(0), pointer(0)]),
    ]
    for state in (1, 2):
        for mode, inner, new_inner, outer, new_outer, count, flags, plist in prep_cases:
            add(state=state, mode=mode, inner=inner, outer=outer, count=count, flags=flags, range=[1], newinner=[new_inner],
                newouter=[new_outer], players=plist + [0, 0, 0, 0], flag4=[1], dist=[0])
    # State 2 answer logic: the inner window flags and result, then the party gate.
    base2 = dict(state=2, mode=2, inner=INNER, outer=OUTER, count=2, flags=(1, 0))
    add(state=2, mode=2, inner=0, outer=OUTER, count=2, flags=(1, 0))
    for flag4, flag2, result in ((1, 0, 0), (1, 1, 1), (5, 1, 0), (0, 0, 0), (0, 0, 1), (0, 1, 0), (0, 1, 1), (0, 1, 2),
                                 (0, 1, MINUS_ONE), (0, 7, 0x100), (0x80000000, 1, 1)):
        add(**base2, flag4=[flag4], flag2=[flag2], result=[result], players=[0, 0, 0, 0])
    gate = dict(base2, flag4=[0], flag2=[0])
    add(**gate, active=0)
    add(**gate, active=1, scene=[0xA])
    add(**gate, active=1, scene=[0xC])
    add(**gate, active=1, scene=[0xB], gate=[0])
    add(**gate, active=1, scene=[0xB], gate=[1], players=[0, 0, 0, 0])
    add(**gate, active=1, scene=[0xB], gate=[1], players=ok_players, dist=[0, bits(10000.0), bits(10000.0)])
    add(**gate, active=1, scene=[0xB], gate=[1], players=ok_players, dist=[0, bits(10000.0), bits(10000.5)])
    add(**gate, active=1, scene=[0xB], gate=[1], players=ok_players, dist=[0, 0, nan])
    add(**gate, active=1, scene=[0xB], gate=[1], players=[pointer(0), pointer(2), 0, 0], dist=[0])
    add(**gate, active=1, scene=[0xB], gate=[1], players=[0, 0, 0, pointer(3)], dist=[bits(99999.0)], radius=-1.0)
    both = dict(base2, flag4=[0], flag2=[1], result=[0])
    add(**both, active=1, scene=[0xB], gate=[1], players=ok_players, dist=[0, 0, 0])
    add(**both, active=1, scene=[0xB], gate=[1], players=[pointer(2), 0, 0, 0])
    add(**both, active=0)
    for state in (2, 1):
        add(state=state, mode=1, inner=INNER, outer=OUTER, count=2, flags=(0, 0), range=[1], flag4=[0], flag2=[1], result=[0],
            players=[pointer(0), pointer(1), 0, 0, 0, 0], active=1, scene=[0xB], gate=[1], dist=[0, 0])

    write("0064C304_party_gate_window_step.json", vectors)
