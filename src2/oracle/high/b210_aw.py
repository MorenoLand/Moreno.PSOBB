"""Batch 210, tag aw: 0x0064B5E4..0x0064C304, the player-range field object (vtable 0x00B303C0).

The debug readout (0x0064B5E4), the tuning globals (0x0064B65C), the archive creation (0x0064B688), the flag reset (0x0064B70C), the
destructors (0x0064B720, 0x0064B744), the constructor (0x0064B7AC), the step (0x0064B948), the phase dispatcher (0x0064BBFC) and the phase
handlers (0x0064BC3C, 0x0064BC90, 0x0064BDF0, 0x0064BEF4, 0x0064BF20). 0x0064C304 and the callees outside the range are stubs.
"""

import struct

from vectors import write
from vectors_low import Stub, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
PLAYER = [0x40300000 + 0x1000 * k for k in range(5)]
TABLE = 0x40400000
REC_A = 0x40401000
REC_B = 0x40401100
MOTION = 0x40402000
CHILD = 0x40403000
PARENT_RECORD = 0x40404000
VTABLE = 0xB303C0
AREA = 0xAAFCA0
LOCAL = 0xA9C4F4
SESSION = 0x9C9558
ID_GLOBAL = 0xA8F534
TABLE_GLOBAL = 0xA8F434
PARENT_GLOBAL = 0x9C731C
AREA_VALUE = 0x4321
OTHER_AREA = 0x4322


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells; a ("h", value) cell is a word."""
    data = bytearray([seed]) * size
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


# Every callee with its calling convention; ret values are filled per vector.
CALLEES = {
    0x64B38C: dict(regs=("ecx",)),
    0x61CDB0: dict(args=3),
    0x8581C5: dict(args=1),
    0x5B7A84: dict(regs=("ecx",), args=5, pop=0x14),
    0x64A428: dict(),
    0x7B4E84: dict(args=1),
    0x64CB44: dict(regs=("ecx",)),
    0x66873C: dict(regs=("ecx",)),
    0x66982C: dict(regs=("ecx",), args=2, pop=8),
    0x7B4D98: dict(args=1),
    0x807AC0: dict(),
    0x4F7C84: dict(),
    0x68D5A8: dict(args=1),
    0x78EA50: dict(args=2, st0=True),
    0x6936B4: dict(regs=("ecx",)),
    0x857FED: dict(args=2),
    0x7127B0: dict(regs=("ecx",)),
    0x68BFA0: dict(regs=("ecx",)),
    0x688BC0: dict(regs=("ecx",)),
    0x688BAC: dict(regs=("ecx",)),
    0x64C304: dict(regs=("ecx",)),
    0x64CBB4: dict(regs=("ecx",), args=1, pop=4),
    0x64CC10: dict(regs=("ecx",), args=1, pop=4),
    0x816EEC: dict(args=1),
    0x66B5E4: dict(regs=("ecx",)),
    0x685514: dict(regs=("ecx",)),
    0x669650: dict(regs=("ecx",), args=1, pop=4),
    0x814298: dict(args=4),
    0x73EC50: dict(args=1),
    0x79317C: dict(args=1),
    0x735708: dict(args=2),
    0x735DB8: dict(regs=("ecx",), args=4, pop=0x10),
    0x73608C: dict(regs=("ecx",)),
    0x736458: dict(regs=("ecx",)),
    0x718048: dict(args=1),
    0x717D48: dict(),
    0x717ED8: dict(args=1),
    0x718078: dict(args=1),
    0x717D68: dict(),
    0x717F08: dict(args=1),
    0x73CD8C: dict(args=2),
    0x73CE70: dict(regs=("ecx",), args=3, pop=12),
    0x73D0B0: dict(regs=("ecx",), args=3, pop=12),
    0x73D148: dict(regs=("ecx",), args=1, pop=4),
    0x73D170: dict(regs=("ecx",)),
    0x714AB0: dict(args=2, deref=[(1, 8)]),
    0x714D34: dict(regs=("ecx",), args=2, pop=8),
    0x714D7C: dict(regs=("ecx",), args=2, pop=8),
    0x714DF8: dict(regs=("ecx",), args=2, pop=8),
    0x791748: dict(args=1),
    0x52CF54: dict(),
    0x8003E0: dict(regs=("ecx",), deref=[("ecx", 6)]),
    0x5C2F74: dict(args=1),
}


def run(read, entry, size, regions, rets=None, stack=(), ecx=OBJ, registers=None):
    """One vector: every callee stubbed, rets maps a callee address to its successive return values."""
    rets = rets or {}
    stubs = [Stub(address, ret=rets.get(address) or [0], **kwargs) for address, kwargs in CALLEES.items()]
    extra = {f"call_{address:08X}": list(values) for address, values in rets.items()}
    values = dict(FPU)
    values.update(registers or {})
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=list(stack), registers=values, **extra)


def player(area=AREA_VALUE, position=0.0, flags=0, hold=0):
    """A player record as (offset, bytes) pieces: flags at +0x30, position at +0x38, state at +0x33C, area at +0x3F0."""
    return [
        (0x30, blob(0x20, {0: hold, 8: bits(position), 0x10: bits(position)}, 0x77)),
        (0x33C, blob(4, {0: flags}, 0x77)),
        (0x3F0, blob(4, {0: area}, 0x77)),
    ]


def obj_blob(cells=None):
    """The object record."""
    return blob(0x1F0, cells, 0x5A)


def globals_regions(read, area=AREA_VALUE, local=0, session=1, identity=0x7788):
    """The real globals the object touches."""
    return [
        (AREA, struct.pack("<I", area)),
        (LOCAL, struct.pack("<I", local)),
        (SESSION, struct.pack("<I", session)),
        (ID_GLOBAL, struct.pack("<I", identity)),
        (TABLE_GLOBAL, struct.pack("<I", TABLE)),
        image(read, 0x936568, 8),
        image(read, 0x9365A0, 0x10),
        (TABLE + 0x42C, blob(8, {0: REC_A, 4: REC_B}, 0x44)),
        (REC_A + 8, blob(4, {0: 0x1357}, 0x33)),
        (REC_B + 0x2C, blob(4, {0: MOTION}, 0x33)),
        (MOTION + 4, blob(4, {0: 100}, 0x22)),
        image(read, VTABLE, 0x48),
    ]


def with_players(regions, specs):
    """Adds the player records (None leaves the slot empty) and returns the pointers the stub hands out."""
    pointers = []
    for index, spec in enumerate(specs):
        if spec is None:
            pointers.append(0)
        else:
            regions.extend((PLAYER[index] + offset, data) for offset, data in spec)
            pointers.append(PLAYER[index])
    return pointers


def generate(read):
    """Write the fixtures."""
    write("0064B5E4_player_range_object.json", object_vectors(read))
    write("0064B948_player_range_step.json", step_vectors(read))
    others, phase_one_vectors = phase_vectors(read)
    write("0064BC3C_player_range_phases.json", others)
    write("0064BF20_player_range_phase_one.json", phase_one_vectors)


def object_vectors(read):
    """0x0064B5E4 .. 0x0064B7AC: the debug readout, globals, archive, reset, destructors and constructor."""
    vectors = []
    for kind in (0, 1, 5, 7, 11):
        regions = [(OBJ, obj_blob({0x8C: kind})), image(read, 0x9C72DC, 0x80)]
        vectors.append(run(read, 0x64B5E4, 118, regions, registers={"ebx": 0x5E5E5E5E}, ecx=OBJ))
    vectors.append(run(read, 0x64B65C, 41, [(0xA8F504, blob(0x10, None, 0x66))]))

    for allocated in (0x40500000, 0):
        regions = [(0xA8F514, blob(4, None, 0x66))]
        vectors.append(run(read, 0x64B688, 131, regions, rets={0x8581C5: [allocated]}))

    vectors.append(run(read, 0x64B70C, 20, [(0xA8F500, blob(4, None, 0x66))], rets={0x64A428: [0x1234]}))

    for flags in (0, 1, 2, 3, 0x10001, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x64B720, 33, [(OBJ, obj_blob())], stack=[flags]))
    vectors.append(run(read, 0x64B744, 102, [(OBJ, obj_blob())]))

    # The constructor: the area mode, the slot at +0x88, the held child at +0xB4.
    for mode, slot, held in ((0, 3, 0), (1, 3, 0), (1, 0, 0), (1, 255, CHILD), (1, 256, 0), (1, 0x80000000, CHILD), (1, 0xFFFFFFFF, 0),
                             (1, 0x7FFFFFFF, 0), (2, 77, CHILD)):
        regions = globals_regions(read) + [(OBJ, obj_blob({0x84: 0x3C3C, 0x88: slot, 0xB4: held})), (CHILD + 8, blob(2, {0: ("h", 0x1230)}, 0x21)),
                                           (PARENT_GLOBAL, struct.pack("<I", PARENT_RECORD))]
        vectors.append(run(read, 0x64B7AC, 409, regions, rets={0x807AC0: [mode]}, stack=[0x40990000, 0x40991111]))
    return vectors


def step_vectors(read):
    """0x0064B948 (the step) with the dispatcher and the phase handlers running for real."""
    vectors = []

    def step(cells, players, distances, names=(0x40600000,) * 4, suspended=0, local=0, flagged=(0,), area=AREA_VALUE, extra=None, session=1,
             local_player=None, phases=None):
        regions = globals_regions(read, area=area, local=local, session=session)
        specs = list(players) + [None] * (4 - len(players))
        pointers = with_players(regions, specs)
        if local_player is not None:
            regions.extend((PLAYER[4] + offset, data) for offset, data in local_player)
            pointers.append(PLAYER[4])
        else:
            pointers.append(pointers[local] if local < 4 else 0)
        regions.append((OBJ, obj_blob(cells)))
        
        rets = {0x4F7C84: [suspended], 0x68D5A8: pointers, 0x78EA50: [bits(d) for d in distances], 0x6936B4: list(names),
                0x68BFA0: list(flagged)}
        rets.update(extra or {})
        vectors.append(run(read, 0x64B948, 690, regions, rets=rets))

    base = {0xAC: bits(5.0), 0x38: bits(1.0), 0x40: bits(1.0), 0xC0: 0x42, 0xD8: MOTION, 0xC8: bits(10.0), 0xE0: ("h", 3), 0xE2: ("h", 3),
            0xE4: ("h", 0), 0xE6: ("h", 0), 0x1C8: 0x40700000, 0x1B8: 0}
    a = {0x40700000: 0}

    # Suspended and not.
    step(base, [player(position=1.0)] * 2, [10.0, 30.0], suspended=1)
    step(base, [player(position=1.0)] * 2, [10.0, 30.0], suspended=2)
    # The slot count, the radius test (r*r = 25.0), the area compare and the listing release.
    pl = lambda **k: player(**k)
    step(base, [pl(), pl(), pl(), pl()], [25.0, 25.0001, 24.9999, 0.0, 1.0])
    step(base, [pl(), pl(area=OTHER_AREA), pl(), None], [float("nan"), 3.0, 4.0])
    step(base, [pl(area=0x42), pl(area=0x42), None, pl(area=0x42)], [1.0, 2.0, 3.0])
    step({**base, **{0x1B8: 3}}, [pl(), pl(), pl()], [1.0, 2.0, 3.0, 4.0])
    step({**base, **{0x1B8: 2}}, [pl(), pl(), pl(), pl()], [1.0, 2.0, 3.0, 4.0, 5.0])
    step({**base, **{0x1B8: 4, 0x1C8: 0}}, [pl(), pl(), pl(), pl()], [1.0, 2.0, 3.0, 4.0, 5.0])
    step({**base, **{0x1B8: 0}}, [None, None, None, None], [])
    step({**base, **{0x1B8: 0}}, [pl(), pl(), pl(), pl()], [float("inf"), -float("inf"), 0.0, 1e30, 3.0])
    # The local player and the range flag: the bonus radius is 5.0 + 25.0 -> 900.0.
    for local_dist in (0.0, 899.9, 900.0, 900.1, float("nan"), float("inf")):
        for flag in (0, 1, 0x80000000):
            step(base, [pl(), None, None, None], [10.0, local_dist], local=0, flagged=(flag,))
    step(base, [None, None, None, None], [], local=0)
    step(base, [pl()], [10.0, 3.0], local_player=pl(area=OTHER_AREA), local=0)
    step({**base, **{0xAC: bits(-5.0)}}, [pl()], [10.0, 1.0, 2.0], local=2)
    step({**base, **{0xAC: bits(0.0)}}, [pl()], [0.0, 0.0], local=0)
    step({**base, **{0xAC: 0x7FC00000}}, [pl()], [0.0, 0.0], local=0)
    # The hold counter at +0xC8: step 4.0, then compared against the motion's frame count.
    for hold in (0.0, 10.0, 94.9, 95.0, 95.5, 96.0, 100.0, -50.0, float("nan"), float("inf"), 1e30):
        step({**base, **{0xC8: bits(hold)}}, [None, None, None, None], [])
    for frames in (0, 1, 99, 100, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x80000001):
        regions = globals_regions(read)
        regions = [r for r in regions if r[0] != MOTION + 4] + [(MOTION + 4, blob(4, {0: frames}, 0x22))]
        regions += [(OBJ, obj_blob({**base, **{0xC8: bits(95.9375)}}))]
        vectors.append(run(read, 0x64B948, 690, regions, rets={0x4F7C84: [0], 0x68D5A8: [0]}))
    step({**base, **{0xD8: 0}}, [None, None, None, None], [])
    # The phase switch: requested != current, the sub-state -1 skip, the +0xE6 gate.
    for requested, current, sub, gate in ((3, 3, 0, 0), (0, 3, 0, 0), (0, 3, -1, 0), (4, 3, 1, 0), (4, 0, 0, 1), (4, 0, 0, 0), (9, 3, 0, 0)):
        step({**base, **{0xE0: ("h", requested), 0xE2: ("h", current), 0xE4: ("h", sub), 0xE6: ("h", gate)}}, [None] * 4, [])
    for phase in (0, 1, 2, 3, 4, 5):
        step({**base, **{0xE0: ("h", phase), 0xE2: ("h", phase), 0xE4: ("h", 2)}}, [pl()], [1.0, 2.0])
    return vectors


def phase_vectors(read):
    """0x0064BBFC, 0x0064BC3C, 0x0064BC90, 0x0064BDF0, 0x0064BEF4 and 0x0064BF20."""
    vectors = []
    base = {0xAC: bits(5.0), 0x38: bits(1.0), 0x40: bits(1.0), 0xC0: 0x42, 0xD8: MOTION, 0xC8: 0, 0xE0: ("h", 2), 0xE2: ("h", 2),
            0xE4: ("h", 0), 0xE6: ("h", 0), 0x1B8: 0, 0x1C8: 0, 0x1CC: 0, 0xB0: 0, 0x1C0: 0, 0x1D0: 3, 0x1C4: 50, 0x1D4: 0, 0x1E0: 5, 0x1C: ("h", 0x1234)}

    def go(entry, size, cells, rets=None, players=(), stack=(), area=AREA_VALUE, local=1, session=1, extra=()):
        regions = globals_regions(read, area=area, local=local, session=session)
        regions.append((OBJ, obj_blob(cells)))
        pointers = with_players(regions, list(players) + [None] * (4 - len(players)))
        pointers = (pointers + [0] * 8)[:8]
        merged = {0x68D5A8: pointers}
        merged.update(rets or {})
        regions += list(extra)
        vectors.append(run(read, entry, size, regions, rets=merged, stack=stack))

    # 0x0064BBFC: every phase.
    for phase in (0, 1, 2, 3, 4, 5, -1, 0x7FFF, 0x100):
        go(0x64BBFC, 61, {**base, **{0xE2: ("h", phase), 0xE4: ("h", 2), 0xE0: ("h", 7)}})

    # 0x0064BC3C: phase four.
    for state in (0, 1, 2, -1):
        for slot in (0, 5, 0xFF, 0x10001, 0xFFFFFFFF, 0x80000000):
            for verdict in (0, 1, 2, 0x101, 0x100):
                if state != 1 and (slot != 0 or verdict != 0):
                    continue
                go(0x64BC3C, 82, {**base, **{0xE4: ("h", state), 0x1D0: slot, 0xE0: ("h", 7)}}, rets={0x816EEC: [verdict]})

    # 0x0064BEF4: the hold release.
    for slot, holder in ((0, 0x20000), (1, 0xFFFFFFFF), (2, 0), (3, 0x30)):
        regions = globals_regions(read) + [(OBJ, obj_blob(base))]
        pointers = [PLAYER[0], PLAYER[1], 0, PLAYER[3]]
        for k in (0, 1, 3):
            regions.extend((PLAYER[k] + o, d) for o, d in player(hold=holder))
        vectors.append(run(read, 0x64BEF4, 42, regions, rets={0x68D5A8: [pointers[slot]]}, stack=[slot]))

    # 0x0064BC90: phase three.
    for state in (0, 1, -1, 2, 3):
        for found in (0, PLAYER[1]):
            for control in (0, CHILD):
                for hold in (0, 1):
                    for created in (0, 0x40505000):
                        if state not in (1, -1) and (found or control or hold or created):
                            continue
                        if state == -1 and (found or hold or created):
                            continue
                        if created and (control or not found):
                            continue
                        go(0x64BC90, 350, {**base, **{0xE4: ("h", state), 0xB0: control, 0x1C0: hold, 0xE0: ("h", 7), 0xE2: ("h", 3)}},
                           rets={0x64CBB4: [found], 0x735708: [created], 0x73EC50: [0x40510000], 0x79317C: [0x40520000]},
                           extra=[(CHILD + 0x84, blob(2, {0: ("h", 0x5555)}, 0x35)), (0x40505000 + 0x84, blob(2, {0: ("h", 0x00FF)}, 0x35))])

    # 0x0064BDF0: phase two.
    for state in (0, 1, 2, 3, -1):
        for block in (0, 1):
            for found in (0, PLAYER[1]):
                for counter in (5, 2, 1, 0, 0xFFFFFFFF, 0x80000000):
                    if state != 1 and (block or found or counter != 5):
                        continue
                    if block and found:
                        continue
                    go(0x64BDF0, 257, {**base, **{0xE4: ("h", state), 0x1E0: counter, 0xE6: ("h", 0x8001), 0xE0: ("h", 7), 0x0: VTABLE}},
                       rets={0x66B5E4: [block], 0x64CBB4: [found]}, players=[None, pl_hold()])

    # 0x0064BF20: phase one.
    others = vectors[:]
    del vectors[:]
    phase_one(read, go)
    return others, vectors


def pl_hold():
    """A player with the hold flag set."""
    return player(hold=0x20000)


def phase_one(read, go):
    """The vectors of 0x0064BF20."""
    window = 0x40508000
    listing = 0x40509000
    windows = [(window + 0x84, blob(2, {0: ("h", 0x0003)}, 0x41)), (listing + 0x84, blob(2, {0: ("h", 0x0001)}, 0x41))]
    prompt = {0x73CD8C: [window], 0x73EC50: [0x40510000], 0x79317C: [0x40520000], 0x714AB0: [listing]}

    base = {0xAC: bits(5.0), 0x38: bits(1.0), 0x40: bits(1.0), 0xD8: MOTION, 0xE0: ("h", 2), 0xE2: ("h", 0), 0xE4: ("h", 1), 0x1B8: 2,
            0x1C8: 0, 0x1CC: 0, 0x1C0: 0, 0x1C4: 50, 0x1D4: 0, 0x1A8: 1, 0x1AC: 0, 0x1B0: 1, 0x1B4: 1, 0x1C: ("h", 0x1234)}

    def one(cells, found=0, players=(), distances=(1.0, 1.0, 1.0, 1.0, 1.0, 1.0), session_active=1, session=1, extra=None, area=AREA_VALUE):
        rets = {0x64CBB4: [found], 0x52CF54: [session_active], 0x78EA50: [bits(d) for d in distances]}
        rets.update(prompt)
        rets.update(extra or {})
        go(0x64BF20, 995, cells, rets=rets, players=players, session=session, area=area, extra=windows)

    pl = lambda **k: player(**k)
    # The sub-states.
    for state in (0, 2, -1, 3, -2):
        one({**base, **{0xE4: ("h", state)}})
    # Not in range: only the countdown tail runs.
    for session in (0, 1):
        for counter in (50, 1, 2, 0, 0x80000000, 0xFFFFFFFF):
            for active in (0, 1):
                one({**base, **{0x1C4: counter}}, session=session, session_active=active, players=[pl(), pl(), pl(), pl()],
                    distances=(1.0, 1.0, 1.0, 1.0))
    # The all-players-in-range test.
    for distances, specs in (
        ((1.0, 2.0, 3.0, 4.0), [pl(), pl(), pl(), pl()]),
        ((1.0, 26.0, 3.0, 4.0), [pl(), pl(), pl(), pl()]),
        ((1.0, float("nan"), 3.0, 4.0), [pl(), pl(), pl(), pl()]),
        ((25.0, 25.0, 25.0, 25.0), [pl(), pl(), pl(), pl()]),
        ((1.0, 2.0, 3.0, 4.0), [pl(), pl(area=OTHER_AREA), pl(), pl()]),
        ((1.0, 2.0, 3.0, 4.0), [None, None, None, None]),
        ((1.0, 2.0, 3.0, 4.0), [pl(), None, pl(), None]),
    ):
        one(base, players=specs, distances=distances)
    # In range: the prompt windows per phase and the listing.
    for phase in (0, 1, 3):
        for have_window in (0, 0x40508800):
            for created in (window, 0):
                if have_window and created != window:
                    continue
                for count in (0, 1, 3):
                    for have_listing in (0, listing):
                        for done in (0, 1):
                            if (count == 3 and have_window) or (have_listing and not count and have_window):
                                continue
                            cells = {**base, **{0xE2: ("h", phase), 0x1CC: have_window, 0x1C8: have_listing, 0x1B8: count, 0x1D4: done}}
                            one(cells, found=PLAYER[1], players=[pl(flags=1), pl(flags=2), pl(flags=0x101), None], extra={0x73CD8C: [created]})
    # The listing creation failing and the color rule (phase 1 with the player flag bit 0).
    one({**base, **{0xE2: ("h", 1), 0x1B8: 3}}, found=PLAYER[1], players=[pl(flags=1), pl(flags=0), pl(flags=0x101), None],
        extra={0x714AB0: [0]})
    one({**base, **{0xE2: ("h", 1), 0x1B8: 3, 0x1C8: listing, 0x1CC: window}}, found=PLAYER[1],
        players=[pl(flags=1), pl(flags=0), None, pl(flags=0x101)])
    one({**base, **{0xE2: ("h", 1), 0x1B8: 0x80000000, 0x1C8: listing, 0x1CC: window}}, found=PLAYER[1], players=[pl(flags=1)])
    one({**base, **{0xE2: ("h", 0), 0x1B8: 4, 0x1C8: 0, 0x1CC: 0}}, found=PLAYER[1], players=[pl(flags=1), pl(), pl(), pl()])


def pl(**kwargs):
    """A player record for the phase handlers."""
    return player(**kwargs)
