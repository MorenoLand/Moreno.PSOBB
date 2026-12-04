"""Batch 234 tag cq: the lobby swing rider objects, 0x0067437C..0x006751A7 (26 functions).

Three fixtures: the constructors and destructors (0x0067437C, 0x0067439C, 0x006743EC, 0x00674410, 0x00675008, 0x006750E8), the
state and seat command functions (0x00674460..0x00674AF4, the seat table and the stack argument lookup at 0x006748E8), and the rider roster and panel functions
(0x00674B1C..0x00674FD0). Every callee outside the range is a logging stub; the virtual calls go through a vtable whose slots
hold stub addresses, and the per-call return values and the memory writes of a stub are stored in the vector for the C# host.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

OBJ = 0x40100000
SEAT = 0x40200000
REC = 0x40800000
TREC = 0x40900000
SEATS = 0x40A00000
HANDLE = 0x40B00000
PLAYERS = 0x40700000
VT = 0x40500000
PVT = 0x40520000
SLOTS = 0x40510000
PSLOTS = 0x40530000
TABLE = 0x00A8FE80
MATCH = 0x00AAFCA0
LOCAL = 0x00A9C4F4
GLOBALS = 0x009C9920
SETDATA_SLOT = 0x00B36674
SETDATA = 0x40540014
NAMES = 0x40C00000
X87 = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000


def bits(value):
    """The dword of a float (an int stands for the raw dword)."""
    if isinstance(value, int):
        return value
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A recognizable body with the given cells: offset -> value, or offset -> (value, width in bytes)."""
    data = bytearray(size) if seed is None else bytearray(((i * 13 + seed) & 0xFF) for i in range(size))
    for offset, value in (cells or {}).items():
        width = 4
        if isinstance(value, tuple):
            value, width = value
        data[offset:offset + width] = (value & ((1 << (8 * width)) - 1)).to_bytes(width, "little")
    return bytes(data)


def slot_ident(slot):
    """The stub address a vtable slot holds."""
    return SLOTS + slot * 8


def vtable_region():
    """The shared object vtable: slot k holds the stub address of slot k."""
    return (VT, b"".join(dword(slot_ident(slot)) for slot in range(0, 0x80, 4)))


def player_vtable_region():
    """The player vtable: only slot 0x8C is used."""
    return (PVT, blob(0x90, {0x8C: PSLOTS + 0x8C}))


def slot_stub(slot, args=0, pop=0, ret=0, stores=()):
    """A logging stub for one vtable slot of the object (thiscall)."""
    return Stub(slot_ident(slot), regs=("ecx",), args=args, pop=pop, ret=ret, stores=stores)


def player(index):
    """The address of player object number index."""
    return PLAYERS + 0x1000 * index


def player_regions(index, x=1.5, y=-2.5, z=3.25, heading=0x1234, key=None, vtable=False):
    """The cells of player number index the ports read or write (position, heading, match key and vtable)."""
    base = player(index)
    regions = [(base + 0x38, blob(0x30, {0: bits(x), 4: bits(y), 8: bits(z), 0x28: heading}, 0x30 + index))]
    if key is not None:
        regions.append((base + 0x3F0, dword(key)))
    if vtable:
        regions.append((base, dword(PVT)))
    return regions


class Runner:
    """Builds vectors: records the return values and memory writes of the stubs for the C# host."""

    def __init__(self, read):
        self.read = read
        self.vectors = []

    def run(self, entry, size, regions, stubs, **kw):
        """Run one function and keep the vector."""
        rets = {f"{s.ident:08x}": s.ret for s in stubs if any(s.ret)}
        stores = {f"{s.ident:08x}": [[a, v & 0xFFFFFFFF] for a, v in s.stores] for s in stubs if s.stores}
        for values in rets.values():
            if len(values) > 16:
                raise ValueError("a stub returns at most 16 distinct values")
        vector = scenario(self.read, entry, size, regions, stubs, rets=rets, stores=stores, **kw)
        self.vectors.append(vector)
        return vector


def lifecycle(read):
    """The constructors and destructors."""
    r = Runner(read)
    base_dtor = Stub(0x006131F4, regs=("ecx",))
    free = Stub(0x005C2F74, args=1)
    # 0x0067437C: release the panel handle
    for handle in (0, HANDLE, 0xFFFFFFFF, 1):
        r.run(0x0067437C, 30, [(OBJ, blob(0x200, {0xF4: handle}))], [Stub(0x007127B0, regs=("ecx",))], ecx=OBJ)
    # 0x0067439C and 0x00674410: the destructors
    for entry, size in ((0x0067439C, 77), (0x00674410, 77)):
        for seed in (0x11, 0xA7):
            r.run(entry, size, [(OBJ, blob(0x100, {}, seed))], [base_dtor], ecx=OBJ)
    # 0x006743EC: the deleting destructor frees only when bit 0 is set
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF, 0x80000001):
        r.run(0x006743EC, 33, [(OBJ, blob(0x100))], [base_dtor, free], ecx=OBJ, stack=[flags])
    # 0x006750E8: the constructor
    for flags, parent, spawn, g1 in ((0, 0x1111, 0x2222, 0x3F800000), (0x80000000, 0, 0xFFFFFFFF, 0), (0xFFFFFFFF, 0xDEAD, 0x40000000, 0x7FC00000),
                                     (0x12345678, 0x40100000, 0x40800000, 0xC2C80000)):
        regions = [(OBJ, blob(0x200, {0x30: flags})), (GLOBALS, dword(g1) + dword(g1 ^ 0x55555555)), (SETDATA_SLOT, dword(SETDATA))]
        stubs = [Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(SETDATA, regs=("ecx",), args=1, pop=4)]
        r.run(0x006750E8, 192, regions, stubs, ecx=OBJ, stack=[parent, spawn])
    # 0x00675008: the derived constructor
    for flags, source, parent, spawn, g1 in ((0, 0x7777, 0x1111, 0x2222, 0x3F800000), (0x80000000, 0, 0, 0xFFFFFFFF, 0),
                                              (0xFFFFFFFF, 0xFFFFFFFF, 0xDEAD, 0x40000000, 0x7FC00000), (0x12345678, 0x89ABCDEF, 0x40100000, 0x40800000, 0xC2C80000)):
        regions = [(OBJ, blob(0x1E0, {0x30: flags, 0x84: source})), (GLOBALS, dword(g1 ^ 0x1234) + dword(g1)), (SETDATA_SLOT, dword(SETDATA))]
        stubs = [Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(SETDATA, regs=("ecx",), args=1, pop=4), Stub(0x0086B688, args=3),
                 Stub(0x006751A8, args=1)]
        r.run(0x00675008, 222, regions, stubs, ecx=OBJ, stack=[parent, spawn])
    write("0067437C_lobby_swing_rider_lifecycle.json", r.vectors)
    return r.vectors


def seat_regions(table, records):
    """The table region and the record regions of a seat table: records maps entry -> (head, [seat addresses])."""
    cells = {4 * k: record for k, record in table.items()}
    regions = [(TABLE, blob(0x40, cells, None))]
    for k, (head, seats) in records.items():
        cells = {0: head}
        for j, seat in enumerate(seats):
            cells[4 + 4 * j] = seat
        regions.append((TREC + 0x20 * k, blob(0x20, cells, None)))
    return regions


def state_and_commands(read):
    """The state, command and seat table functions."""
    r = Runner(read)
    # 0x00674460: the finished test
    for flags in (0, 8, 0xFFFFFFF7, 0xFFFFFFFF, 1, 0x10, 0x18, 0x80000008):
        r.run(0x00674460, 19, [(OBJ, blob(0x100, {0xD0: flags}))], [], ecx=OBJ)
    # 0x00674474: the countdown
    for flags, count in ((0, 5), (1, 5), (1, 1), (1, 0), (1, 0xFFFFFFFF), (1, 0x80000000), (9, 0), (8, 5), (0x1F, 0), (0x30, 0), (0xFFFFFFF1, 0), (1, 0x7FFFFFFF),
                         (0x11, 2), (0xFFFFFFFF, 0)):
        r.run(0x00674474, 48, [(OBJ, blob(0x100, {0xD0: flags, 0xD8: count}))], [], ecx=OBJ)
    # 0x006744A4: the ride sound
    for seed in (0x10, 0x90):
        r.run(0x006744A4, 22, [(OBJ, blob(0x100, {}, seed))], [Stub(0x00814298, args=4, deref=[(1, 12)])], ecx=OBJ)
    # 0x006744BC: the target evaluation
    for flags in (0, 8, 0xFFFFFFF7, 0x10, 0xFFFFFFFF, 1):
        r.run(0x006744BC, 22, [(OBJ, blob(0x100, {0xD0: flags}))], [Stub(0x006946A8, args=2)], ecx=OBJ)
    # 0x006744D4: the player match
    r.vectors.extend(player_match_vectors(read, 0x006744D4, 142))
    # 0x00674564: the state step
    flags_list = (0x10, 0x00, 0x1F, 0xFFFFFFFF, 0xFFFFFFEF, 0x0F)
    for debug in (1,):
        r.run(0x00674564, 215, [(OBJ, blob(0x100, {0: VT, 0xD0: 0x10, 0xD4: (1, 2)})), vtable_region()], step_stubs(debug), ecx=OBJ)
    for flags in flags_list:
        for state in (0, 1, 2, 3, 4, 0xFFFF, 0x7FFF, 0x8000):
            r.run(0x00674564, 215, [(OBJ, blob(0x100, {0: VT, 0xD0: flags, 0xD4: (state, 2), 0xD6: (0x55AA, 2)})), vtable_region()], step_stubs(0), ecx=OBJ)
    # handlers that change the flag and the state: the second switch uses the reloaded state
    for first_state, new_state, new_flags in ((0, 2, 0x10), (0, 3, 0), (1, 0, 0x30), (2, 1, 0x10), (3, 3, 0xFFFFFFFF), (2, 7, 0x10), (0, 0xFFFF, 0x10)):
        stores = [(OBJ + 0xD0, new_flags), (OBJ + 0xD4, new_state | 0x77770000)]
        slot = {0: 0x30, 1: 0x38, 2: 0x40, 3: 0x48}[first_state]
        stubs = [Stub(0x004F7C84)] + [slot_stub(s, stores=stores if s == slot else ()) for s in (0x30, 0x34, 0x38, 0x3C, 0x40, 0x44, 0x48, 0x4C)]
        r.run(0x00674564, 215, [(OBJ, blob(0x100, {0: VT, 0xD0: 0x10, 0xD4: (first_state, 2)})), vtable_region()], stubs, ecx=OBJ)
    # 0x0067463C: the face request
    for slot, found in ((0, player(0)), (2, player(2)), (3, 0), (0x10002, player(2)), (0xFFFF0001, player(1)), (0x1234, 0)):
        regions = [(OBJ, blob(0x100, {0xD0: 0x6, 0xD8: 0x99}))]
        stubs = [Stub(0x0068D5A8, args=1, ret=found), Stub(0x007A90A8, args=2, ret=0x4321), Stub(0x00694430, regs=("ecx",), args=2, pop=8)]
        r.run(0x0067463C, 80, regions, stubs, ecx=OBJ, stack=[slot])
    # 0x0067468C and 0x006748EC: the seat table
    release_stub = Stub(0x00857E98, args=1)
    tables = [
        {},
        {k: 0x40900000 + 0x20 * k for k in range(16)},
        {k: 0x40900000 + 0x20 * k for k in range(0, 16, 2)},
        {0: 0x40900000, 15: 0x40900000 + 0x1E0, 7: 0x40900000 + 0xE0},
        {1: 0x77777777},
    ]
    for table in tables:
        r.run(0x0067468C, 46, seat_regions(table, {}), [release_stub])
    records = {0: (0x1000, []), 3: (0x2000, []), 5: (0, []), 15: (0xFFFFFFFF, [])}
    table = {0: TREC, 3: TREC + 0x60, 5: TREC + 0xA0, 15: TREC + 0x1E0, 8: 0}
    for index in (0, 3, 5, 15, 8, 1, 16, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 17, 0xFFFFFFF0):
        r.run(0x006748EC, 39, seat_regions(table, records), [], registers={"eax": index}, index=index)
    # 0x006748E8: the same lookup with the index on the stack (the stack argument is loaded into eax and falls into 0x006748EC)
    for index in (0, 3, 15, 8, 16, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        r.run(0x006748E8, 43, seat_regions(table, records), [], stack=[index])
    # 0x00674914: the command to one seat
    for command in (0, 1, 2, 3, 4, 5, 6, 0xFFFF, 0x8000, 0x7FFF, 0x10003):
        for state in (0, 1, 2, 3, 5):
            if command in (6, 0xFFFF, 0x8000, 0x7FFF, 0x10003) and state != 0:
                continue
            regions = [(SEAT, blob(0x100, {0: VT, 0xD0: 0x100, 0xD4: (state, 2), 0xD6: (0x77, 2)})), (REC, blob(0x20, {4: (command, 2), 6: (3, 1)})),
                       vtable_region()]
            r.run(0x00674914, 396, regions, seat_command_stubs(), ecx=SEAT, stack=[REC])
    # 0x006746BC: the command broadcast
    r.vectors.extend(broadcast_vectors(read))
    # 0x00674AA0 and 0x00674AB4: the phase command
    for value, f8, cc in ((0x1234, 0x56, 0x78), (0x8000, 0x1FF, 0xFFFFFF01), (0xFFFF, 0x80000000, 0), (0x12348765, 0xFFFFFFFF, 0x12345678), (0, 0, 0x7F), (0x7FFF, 0x100, 0x180)):
        r.run(0x00674AA0, 20, [(OBJ, blob(0x100, {0xF8: f8, 0xCC: cc}))], [Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 8)])], ecx=OBJ, stack=[value])
    for first, second, cc in ((0x11223344, 0x55667788, 0x99AABBCC), (0, 0, 0), (0xFFFFFFFF, 0xFFFFFFFF, 0xFFFFFFFF), (0x8000, 0x80, 0x100)):
        r.run(0x00674AB4, 63, [(OBJ, blob(0x100, {0xCC: cc}))], [Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 8)])], ecx=OBJ, stack=[first, second])
    # 0x00674AF4: the seat pick
    for value in (0, 1, 2, 3, 4, 0x7F, 0x80, 0xFF, 0xFC):
        r.run(0x00674AF4, 39, [(OBJ, blob(0x100, {0xFC: 0xAAAA})), (REC, blob(0x20, {7: (value, 1)}))], [], ecx=OBJ, stack=[REC])
    write("00674460_lobby_swing_rider_state.json", r.vectors)
    return r.vectors


def step_stubs(debug):
    """The stubs of the state step: the debug test and the eight handler slots."""
    return [Stub(0x004F7C84, ret=debug)] + [slot_stub(s) for s in (0x30, 0x34, 0x38, 0x3C, 0x40, 0x44, 0x48, 0x4C)]


def seat_command_stubs():
    """The six command handler slots of a seat (thiscall, one argument, ret 4)."""
    return [slot_stub(s, args=1, pop=4) for s in (0x54, 0x58, 0x5C, 0x60, 0x64, 0x68)]


def player_match_vectors(read, entry, size):
    """The vectors of the player match loop at 0x006744D4."""
    r = Runner(read)
    cases = [
        # (counts at +0xA8, players, match key, player keys, entity test results)
        (4, [0, 0, 0, 0], 0x55, [0x55] * 4, [1]),
        (1, [1, 1, 1, 1], 0x55, [0x55] * 4, [1]),
        (0, [1, 1, 1, 1], 0x55, [0x55] * 4, [1]),
        (0xFFFFFFFF, [1, 1, 1, 1], 0x55, [0x55] * 4, [1]),
        (2, [1, 1, 1, 1], 0x55, [0x55] * 4, [1]),
        (2, [1, 1, 1, 1], 0x55, [0x55] * 4, [0]),
        (3, [1, 0, 1, 1], 0x55, [0x55] * 4, [0, 1, 0, 0, 1, 1]),
        (4, [1, 1, 1, 1], 0x55, [0x55, 0x56, 0x55, 0x57], [0, 0, 1, 0, 1, 0, 0, 1]),
        (5, [1, 1, 1, 1], 0x55, [0x55] * 4, [0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0]),
        (3, [1, 1, 1, 1], 0x55, [0x54] * 4, [1]),
        (3, [1, 1, 1, 1], 0, [0] * 4, [0xFFFFFFFF, 0, 0x100, 2]),
    ]
    for count, present, key, keys, results in cases:
        players = [player(k) if present[k] else 0 for k in range(4)]
        regions = [(OBJ, blob(0x100, {0xA8: count, 0xDC: 0xFFFFFFFF, 0xE0: 0x43480000})), (MATCH, dword(key))]
        for k in range(4):
            regions.append((player(k) + 0x3F0, dword(keys[k])))
        stubs = [Stub(0x0068D5A8, args=1, ret=players), Stub(0x007B4D18, args=1, ret=[0x100, 0x101, 0x102, 0x103]),
                 Stub(0x007B647C, regs=("ecx",), args=3, pop=12, ret=results)]
        r.run(entry, size, regions, stubs, ecx=OBJ)
    return r.vectors


def broadcast_vectors(read):
    """The vectors of the command broadcast at 0x006746BC."""
    r = Runner(read)

    def seat(k, state, flags=0x100):
        return (SEATS + 0x100 * k, blob(0xE0, {0: VT, 0xD0: flags, 0xD4: (state, 2), 0xD6: (0x66, 2)}, 0x70 + k))

    def entry_case(command, index, head, seats, states, table_entry=3):
        record = TREC + 0x20 * table_entry
        regions = [(REC, blob(0x20, {4: (command, 2), 6: (index, 1)})), vtable_region()]
        table = {table_entry: record}
        regions += seat_regions(table, {table_entry: (head, seats)})
        for k, address in enumerate([head] + list(seats)):
            if address:
                regions.append(seat(address - SEATS >> 8, states[k % len(states)], 0x100 + k))
        return regions

    seats = [SEATS + 0x100, SEATS + 0x200, 0, SEATS + 0x300]
    head = SEATS
    for command in (0, 1, 2, 3, 4, 5):
        for states in ((0,), (3, 1, 2, 0), (2, 2, 2, 2, 2), (1,)):
            r.run(0x006746BC, 553, entry_case(command, 3, head, seats, states), seat_command_stubs(), stack=[REC])
    # invalid commands return at once
    for command in (6, 0xFFFF, 0x7FFF, 0x8000, 0x10002, 0xFFFE):
        r.run(0x006746BC, 553, entry_case(command, 3, head, seats, (0,)), seat_command_stubs(), stack=[REC])
    # no head, no seats, head only
    r.run(0x006746BC, 553, entry_case(4, 3, 0, seats, (0,)), seat_command_stubs(), stack=[REC])
    r.run(0x006746BC, 553, entry_case(5, 3, head, [0, 0, 0, 0], (1,)), seat_command_stubs(), stack=[REC])
    r.run(0x006746BC, 553, entry_case(2, 3, 0, [0, 0, 0, 0], (1,)), seat_command_stubs(), stack=[REC])
    r.run(0x006746BC, 553, entry_case(1, 3, head, [SEATS + 0x100, SEATS + 0x200, SEATS + 0x300, SEATS + 0x400], (0, 3), ), seat_command_stubs(), stack=[REC])
    # entry index out of range or empty
    for index in (0xFF, 16, 0x7F, 0x80, 0, 15, 0xF0):
        r.run(0x006746BC, 553, entry_case(0, index, head, seats, (1,)), seat_command_stubs(), stack=[REC])
    return r.vectors


def rider_roster(read):
    """The roster, panel and placement functions."""
    r = Runner(read)
    # 0x00674D00: the mark test
    for mask in (0, 0xFFFFFFFF, 0x5, 0x80000001, 0x10):
        for index in (0, 1, 2, 4, 31, 32, 33, 0xFFFF, 0x10003, 0xFFFF0000, 0x20):
            r.run(0x00674D00, 35, [(OBJ, blob(0x100, {0xDC: mask}))], [], ecx=OBJ, stack=[index])
    # 0x00674B1C: the roster refresh
    r.vectors.extend(roster_vectors(read))
    # 0x00674D24: the panel update
    r.vectors.extend(panel_vectors(read))
    # 0x00674E6C: the panel highlight
    for local, mask, found, virtual, ready, handle, word in (
            (1, 0x2, player(0), 1, 0, HANDLE, 0xFFFF), (1, 0x2, player(0), 0, 1, HANDLE, 0), (1, 0x2, player(0), 0, 0, HANDLE, 0xFFFF),
            (1, 0x2, player(0), 5, 0, HANDLE, 0x1234), (1, 0x0, player(0), 1, 1, HANDLE, 0xFFFF), (1, 0x2, 0, 1, 1, HANDLE, 0xFFFF),
            (1, 0x2, player(0), 1, 1, 0, 0), (1, 0x0, player(0), 1, 1, 0, 0), (1, 0x2, 0, 1, 1, 0, 0), (0x10001, 0x2, player(0), 0, 0, HANDLE, 0xEEEE),
            (3, 0x2, player(0), 0, 0, HANDLE, 0x1010), (1, 0x0, 0, 0, 0, HANDLE, 0x14)):
        regions = [(OBJ, blob(0x100, {0xDC: mask, 0xF4: handle, 0xD0: 0xABC})), (LOCAL, dword(local)), (HANDLE, blob(0x20, {8: (word, 2)}))]
        regions += [(player(0), dword(PVT)), player_vtable_region()]
        stubs = [Stub(0x0068D5A8, args=1, ret=found), Stub(0x007127B0, regs=("ecx",)), Stub(PSLOTS + 0x8C, regs=("ecx",), ret=virtual),
                 Stub(0x00689410, regs=("ecx",), ret=ready)]
        r.run(0x00674E6C, 170, regions, stubs, ecx=OBJ)
    # 0x00674F18: the rider placement
    r.vectors.extend(placement_vectors(read))
    # 0x00674FD0: the local player action
    for local, mask, found in ((1, 0x2, player(0)), (1, 0x0, player(0)), (1, 0x2, 0), (0x30002, 0x4, player(1)), (0, 0xFFFFFFFE, player(0)), (0, 0x1, player(2))):
        regions = [(OBJ, blob(0x100, {0xDC: mask})), (LOCAL, dword(local))]
        stubs = [Stub(0x0068D5A8, args=1, ret=found), Stub(0x0069D554, regs=("ecx",))]
        r.run(0x00674FD0, 53, regions, stubs, ecx=OBJ)
    write("00674B1C_lobby_swing_rider_roster.json", r.vectors)
    return r.vectors


def roster_vectors(read):
    """The vectors of the roster refresh at 0x00674B1C."""
    r = Runner(read)
    names = [NAMES + 0x40 * k for k in range(4)]

    def one(counts, loop1, loop2, local, local_slot, results, lockable, flags, store=None, entity=(0x100, 0x101, 0x102, 0x103), keys=(0x55,) * 4, match=0x55, mask=None):
        regions = [(OBJ, blob(0x200, {0xA8: counts, 0xD0: flags, 0xE0: 0x1234, 0x104: 0x99, 0xDC: 0x1234})), (MATCH, dword(match)), (LOCAL, dword(local_slot))]
        for k in range(4):
            regions.append((player(k) + 0x3F0, dword(keys[k])))
        players = [player(k) if loop1[k] else 0 for k in range(4)] + [player(k) if loop2[k] else 0 for k in range(4)] + [local]
        copy = Stub(0x00857FED, args=2, stores=[(OBJ + 0x104, store)] if store is not None else [])
        stubs = [Stub(0x0068D5A8, args=1, ret=players), Stub(0x007B4D18, args=1, ret=list(entity)),
                 Stub(0x007B647C, regs=("ecx",), args=3, pop=12, ret=results), Stub(0x006936B4, regs=("ecx",), ret=names), copy,
                 Stub(0x0068BFA0, regs=("ecx",), ret=lockable), Stub(0x00688BC0, regs=("ecx",)), Stub(0x00688BAC, regs=("ecx",))]
        r.run(0x00674B1C, 482, regions, stubs, ecx=OBJ)

    full = [1, 1, 1, 1]
    # all four players, marked local, lockable or not
    one(2, full, full, player(1), 1, [1], 1, 0)
    one(2, full, full, player(1), 1, [1], 0, 0)
    one(2, full, full, player(1), 1, [1], 1, 2)
    one(2, full, full, player(1), 1, [1], 0, 2)
    # local slot not marked: unlock when it is set and not lockable
    one(2, full, full, player(1), 1, [0], 1, 2)
    one(2, full, full, player(1), 1, [0], 0, 2)
    one(2, full, full, player(1), 1, [0], 0, 0)
    one(2, full, full, player(1), 1, [0], 1, 0)
    one(2, full, full, player(1), 1, [0], 0, 0xFFFFFFFF)
    # no local player
    one(2, full, full, 0, 1, [1], 1, 0)
    # fewer players: the names are packed and the rest of the rows are padded with '0'
    one(3, [1, 0, 1, 0], [1, 0, 1, 0], player(2), 2, [1, 0, 1, 1], 1, 0)
    one(3, [0, 0, 0, 0], [0, 0, 0, 0], player(2), 2, [1], 1, 0)
    one(3, [0, 1, 0, 0], [0, 1, 0, 0], player(1), 1, [0, 1], 0, 2)
    one(4, [1, 1, 1, 0], [1, 1, 1, 0], player(0), 0, [0, 1, 0, 1, 1, 0], 1, 0)
    one(4, [1, 1, 1, 1], [1, 1, 1, 1], player(3), 3, [0, 0, 1, 1, 0, 1, 0, 1, 0, 1, 0, 1], 1, 0, keys=(0x55, 0x54, 0x55, 0x53))
    one(5, [1, 0, 0, 1], [1, 0, 0, 1], player(3), 3, [1, 0, 0, 1], 1, 0, match=0)
    one(1, full, full, player(1), 0x10005, [1], 1, 0)
    # a negative name count (a stub that stores it) runs the unrolled padding of the original
    for stored in (0xFFFFFFFC, 0xFFFFFFFD, 0xFFFFFFFE, 0xFFFFFFFF, 0x3):
        one(2, full, full, player(1), 1, [1], 1, 0, store=stored)
        one(2, [1, 0, 0, 0], [1, 0, 0, 0], player(1), 1, [1], 1, 0, store=stored)
    return r.vectors


def panel_vectors(read):
    """The vectors of the panel update at 0x00674D24."""
    r = Runner(read)
    resource = 0x40D00000

    def one(handle, mask, local, count, created, flagged=0):
        regions = [(OBJ, blob(0x200, {0xF4: handle, 0xDC: mask, 0x104: count})), (LOCAL, dword(local)), (HANDLE, blob(0xA0, {0x84: (flagged, 2)}))]
        stubs = [Stub(0x0073EC50, args=1, ret=resource), Stub(0x00714AB0, args=2, deref=[(1, 8)], ret=created),
                 Stub(0x00714D34, regs=("ecx",), args=2, pop=8), Stub(0x00714D7C, regs=("ecx",), args=2, pop=8),
                 Stub(0x00714DF8, regs=("ecx",), args=2, pop=8)]
        r.run(0x00674D24, 325, regions, stubs, ecx=OBJ)

    # no panel: created only when the local slot is marked
    for count in (0, 1, 3, 4, 0xFFFFFFFF):
        one(0, 0xF, 1, count, HANDLE)
    one(0, 0x0, 1, 3, HANDLE)
    one(0, 0x5, 1, 3, HANDLE)
    one(0, 0x5, 0x10000, 3, HANDLE)
    one(0, 0x5, 0x10002, 2, HANDLE, 0x1234)
    one(0, 0xF, 2, 4, 0, 0)
    one(0, 0xF, 1, 2, HANDLE, 0xFFFF)
    # an existing panel
    for count in (0, 1, 2, 4, 0xFFFFFFFF):
        for mask in (0x0, 0x5, 0xFFFFFFFF):
            one(HANDLE, mask, 1, count, HANDLE)
    one(HANDLE, 0xF, 0, 3, 0)
    return r.vectors


def placement_vectors(read):
    """The vectors of the rider placement at 0x00674F18."""
    r = Runner(read)
    xform = [bits(0.5), bits(-0.25), bits(7.5)]

    def one(mask, found, positions, obj_position=(10.0, 20.0, 30.0), heading=0x100, player_heading=0x200):
        regions = [(OBJ, blob(0x100, {0x38: bits(obj_position[0]), 0x3C: bits(obj_position[1]), 0x40: bits(obj_position[2]), 0xDC: mask,
                                       0xE4: 0x3F800000, 0xE8: 0x40000000, 0xEC: 0x40400000, 0xF0: heading}))]
        for k in range(4):
            x, y, z = positions[k]
            regions += player_regions(k, x, y, z, player_heading + k)
        stubs = [Stub(0x0068D5A8, args=1, ret=[player(k) if found[k] else 0 for k in range(4)]), Stub(0x0082D990, regs=("ecx",)),
                 Stub(0x008316B4, regs=("ecx", "edx"), deref=[("edx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
                 Stub(0x00830AA0, regs=("ecx",), args=1, deref=[("edx", 12)], fills=[(0, b"".join(dword(v) for v in xform))], pop=4),
                 Stub(0x0082DA80), Stub(0x007A8C04, args=2)]
        r.run(0x00674F18, 184, regions, stubs, ecx=OBJ, registers=X87, xform=xform)

    normal = [(1.5, -2.5, 3.25), (100.0, 200.0, -300.0), (0.1, 0.2, 0.3), (-7.0, 8.0, 9.0)]
    one(0xF, [1, 1, 1, 1], normal)
    one(0x5, [1, 1, 1, 1], normal)
    one(0xF, [1, 0, 1, 0], normal)
    one(0xFFFFFFF0, [1, 1, 1, 1], normal)
    one(0x0, [1, 1, 1, 1], normal)
    one(0xA, [0, 0, 0, 0], normal)
    one(0xF, [1, 1, 1, 1], normal, heading=0xFFFF0005, player_heading=0xFFFE)
    one(0x8, [1, 1, 1, 1], normal, heading=0x7FFF, player_heading=0x8000)
    one(0xF, [1, 1, 1, 1], normal, heading=0, player_heading=0)
    # float cases: overflow, underflow, infinities and quiet NaNs
    cases = [
        [(3.0e38, 1.0e-40, -1.0e-40), (-3.0e38, 3.0e38, 1.0e10), (1.0e-40, 0.0, -0.0), (16777217.0, 1.0e10, 0.3)],
        [(INF, 1.0, 1.0), (1.0, 1.0, 1.0), (1.0, 1.0, 1.0), (1.0, 1.0, 1.0)],
        [(NAN | 1, 1.0, 1.0), (1.0, 2.0, 3.0), (4.0, 5.0, 6.0), (7.0, 8.0, 9.0)],
        [(0.0, 0.0, 0.0), (-0.0, -0.0, -0.0), (1.0e-45, -1.0e-45, 1.0e-30), (1.0, 2.0, 3.0)],
    ]
    for positions in cases:
        one(0xF, [1, 1, 1, 1], positions, obj_position=(1.0e10, -0.0, 5.0e-45))
        one(0x3, [1, 1, 1, 1], positions, obj_position=(INF, 1.0, NAN | 0x123))
    return r.vectors


def generate(read):
    """Write the three fixtures of this batch."""
    return lifecycle(read) + state_and_commands(read) + rider_roster(read)
