"""Batch 228, tag ce: 0x0066B9E0, the update of the player-range gathering object.

The whole function runs for real; every callee (including 0x0066C254, 0x0066C268, 0x0066C2AC and 0x0066C340 of the neighbouring range) is a
logging stub. Three fixtures split by sub-state: the simple states and the wait for everyone (0, 3, 4, -1 and the unknown ones), the listing and
prompt phase that starts the gathering (1) and the one that waits for the prompt answer (2).
"""

import struct

from vectors import write
from vectors_low import Stub, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
PLAYER = [0x40300000 + 0x1000 * k for k in range(5)]
WINDOW = 0x40508000
LISTING = 0x40509000
OLD_PROMPT = 0x40508800
OLD_LISTING = 0x40509800
AREA = 0xAAFCA0
LOCAL = 0xA9C4F4
SESSION = 0x9C9558
AREA_VALUE = 0x4321
OTHER_AREA = 0x4322
NaN = 0x7FC00000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def dist(values):
    """Distances as dwords; an int is taken as raw bits."""
    return [d if isinstance(d, int) else bits(d) for d in values]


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


CALLEES = {
    0x7127B0: dict(regs=("ecx",)),
    0x64CBB4: dict(regs=("ecx",), args=1, pop=4),
    0x64BEF4: dict(regs=("ecx",), args=1, pop=4),
    0x64CC10: dict(regs=("ecx",), args=1, pop=4),
    0x68D5A8: dict(args=1),
    0x78EA50: dict(args=2, st0=True),
    0x52CF54: dict(),
    0x7A61A4: dict(),
    0x8003E0: dict(regs=("ecx",), deref=[("ecx", 6)]),
    0x66C254: dict(regs=("ecx",)),
    0x66C268: dict(regs=("ecx",), args=1, pop=4),
    0x66C2AC: dict(regs=("ecx",)),
    0x66C340: dict(regs=("ecx",)),
    0x73CD8C: dict(args=2),
    0x79317C: dict(args=1),
    0x73EC50: dict(args=1),
    0x73CE70: dict(regs=("ecx",), args=3, pop=12),
    0x73D0B0: dict(regs=("ecx",), args=3, pop=12),
    0x73D148: dict(regs=("ecx",), args=1, pop=4),
    0x73D170: dict(regs=("ecx",)),
    0x717D68: dict(),
    0x717F08: dict(args=1),
    0x73D114: dict(regs=("ecx",)),
    0x73CE50: dict(regs=("ecx",)),
    0x73D134: dict(regs=("ecx",)),
    0x714AB0: dict(args=2, deref=[(1, 8)]),
    0x714D34: dict(regs=("ecx",), args=2, pop=8),
    0x714D7C: dict(regs=("ecx",), args=2, pop=8),
    0x714DF8: dict(regs=("ecx",), args=2, pop=8),
    0x791748: dict(args=1),
}


def player(area=AREA_VALUE, flags=0):
    """A player record: state flags at +0x33C and the area at +0x3F0."""
    return [(0x33C, blob(4, {0: flags}, 0x77)), (0x3F0, blob(4, {0: area}, 0x77))]


BASE = {0xAC: bits(5.0), 0x38: bits(1.0), 0x40: bits(1.0), 0xE0: ("h", 2), 0xE2: ("h", 0), 0xE4: ("h", 1), 0x1B8: 2, 0x1C8: 0, 0x1CC: 0,
        0x1C0: 0, 0x1D4: 0, 0x1D8: 0x77, 0x1A8: 1, 0x1AC: 0, 0x1B0: 1, 0x1B4: 1, 0x1C: ("h", 0x1234), 0xB0: 0, 0xD4: 5, 0xD8: 6}


def make(read, vectors):
    """Return the vector builder appending to vectors."""

    def go(cells, rets=None, players=(), local=0x12345, session=1, area=AREA_VALUE, extra=()):
        regions = [(AREA, struct.pack("<I", area)), (LOCAL, struct.pack("<I", local)), (SESSION, struct.pack("<I", session)),
                   (0xA8FD00, blob(0x10, {4: 0x3F800001, 0xC: 0x40000002}, 0x66))]
        regions.append((OBJ, blob(0x1F0, {**BASE, **cells}, 0x5A)))
        pointers = []
        specs = list(players) + [None] * (4 - len(players))
        for index, spec in enumerate(specs[:4]):
            if spec is None:
                pointers.append(0)
            else:
                regions.extend((PLAYER[index] + offset, data) for offset, data in spec)
                pointers.append(PLAYER[index])
        regions += list(extra)
        rets = dict(rets or {})
        rets.setdefault(0x68D5A8, pointers + pointers)
        stubs = []
        extras = {}
        for address, kwargs in CALLEES.items():
            values = rets.get(address) or [0]
            stubs.append(Stub(address, ret=values, **kwargs))
            if address in rets:
                extras[f"call_{address:08X}"] = list(values)
        vectors.append(scenario(read, 0x66B9E0, 2163, regions, stubs, ecx=OBJ, registers=dict(FPU), **extras))

    return go


WINDOWS = [(WINDOW + 0x84, blob(2, {0: ("h", 0x0003)}, 0x41)), (LISTING + 0x84, blob(2, {0: ("h", 0x0001)}, 0x41)),
           (OLD_PROMPT + 0x84, blob(2, {0: ("h", 0x0000)}, 0x41)), (OLD_LISTING + 0x84, blob(2, {0: ("h", 0x0000)}, 0x41))]


def basic_vectors(read):
    """The simple sub-states, the wait for everyone (4) and the request at +0x1C0."""
    vectors = []
    go = make(read, vectors)
    pl = player
    for request in (1, 0, 2, 0x100, 0xFFFFFFFF):
        for state in (1, 4):
            go({0x1C0: request, 0xE4: ("h", state)})
    for state in (0, 3, 5, -1, -2, 6, 0x7FFF, 0x8000, 0x100, 0x10001):
        go({0xE4: ("h", state)})
    go({0xE4: ("h", 0), 0x1D4: 9, 0x1D8: 8, 0xD4: 0, 0xD8: 0}, local=0)
    go({0xE4: ("h", 3)}, local=0xFFFFFFFF)
    players_all = [pl(), pl(), pl(), pl()]
    for found in (0, PLAYER[1]):
        for session in (0, 1):
            for scene in (0xB, 3, 0, 0xC):
                for active in (0, 1):
                    if not found and (session != 1 or scene != 0xB or active != 1):
                        continue
                    if not session and (scene != 0xB or active != 1):
                        continue
                    go({0xE4: ("h", 4)}, rets={0x64CBB4: [found], 0x7A61A4: [scene], 0x52CF54: [active],
                                                 0x78EA50: dist((1.0, 2.0, 3.0, 4.0))}, players=players_all, session=session)
    for distances, specs in (
        ((1.0, 26.0, 3.0, 4.0), players_all),
        ((1.0, 25.0, 3.0, 25.0), players_all),
        ((1.0, NaN, 3.0, 4.0), players_all),
        ((1.0, 2.0, 3.0, 4.0), [pl(), pl(area=OTHER_AREA), pl(), pl()]),
        ((1.0, 2.0, 3.0, 4.0), [None, None, None, None]),
        ((1.0, 2.0, 3.0, 4.0), [pl(), None, pl(), None]),
        ((1.0, 2.0, 3.0, 4.0), [None, pl(), pl(area=OTHER_AREA), pl()]),
        ((1.0, 2.0), [pl(), pl()]),
    ):
        go({0xE4: ("h", 4)}, rets={0x64CBB4: [PLAYER[1]], 0x7A61A4: [0xB], 0x52CF54: [1], 0x78EA50: dist(distances)}, players=specs)
    for radius in (0.0, -3.0, 1e20, 5.0):
        go({0xE4: ("h", 4), 0xAC: bits(radius)}, rets={0x64CBB4: [PLAYER[1]], 0x7A61A4: [0xB], 0x52CF54: [1],
                                                       0x78EA50: dist((0.0, 25.0, 9.0, 1e10))}, players=players_all)
    go({0xE4: ("h", 4), 0x1C: ("h", 0xFFFF)}, rets={0x64CBB4: [PLAYER[1]], 0x7A61A4: [0xB], 0x52CF54: [1], 0x78EA50: dist((1.0,) * 4)},
       players=players_all)
    return vectors


def listing_cells(count, window, prompt, done, phase, sub):
    """The object cells of a listing and prompt vector."""
    return {0xE2: ("h", phase), 0xE4: ("h", sub), 0x1B8: count, 0x1C8: window, 0x1CC: prompt, 0x1D4: done}


def one_vectors(read):
    """Sub-state 1: the cancel tests, the prompt windows, the listing and the move to sub-state 2."""
    vectors = []
    go = make(read, vectors)
    pl = player
    for cancelled in (1, 0):
        for held in (0, OLD_PROMPT):
            for listing in (0, OLD_LISTING):
                go({**listing_cells(2, listing, 0, 0, 0, 1), 0xB0: held}, rets={0x66C340: [cancelled], 0x64CBB4: [0]}, extra=WINDOWS)
    go({**listing_cells(2, OLD_LISTING, 0, 0, 0, 1), 0xB0: OLD_PROMPT}, rets={0x66C340: [1], 0x64CBB4: [PLAYER[1]]}, extra=WINDOWS)
    prompt = {0x73CD8C: [WINDOW], 0x73EC50: [0x40510000, 0x40510100], 0x79317C: [0x40520000], 0x714AB0: [LISTING],
              0x66C340: [0], 0x64CBB4: [PLAYER[1]], 0x66C254: [0]}
    specs = [pl(flags=1), pl(flags=2), pl(flags=0x101), None]
    for phase in (0, 1, 2, -1, 0x10001):
        for suppressed in (0, 1):
            if phase != 0 and suppressed:
                continue
            for have_prompt in (0, OLD_PROMPT):
                for created in (WINDOW, 0):
                    if have_prompt and created != WINDOW:
                        continue
                    if phase not in (0, 1) and (have_prompt or created != WINDOW):
                        continue
                    for count in (0, 1, 3):
                        for have_listing in (0, OLD_LISTING):
                            if count == 3 and have_prompt:
                                continue
                            go(listing_cells(count, have_listing, have_prompt, 0, phase, 1),
                               rets={**prompt, 0x66C254: [suppressed], 0x73CD8C: [created]}, players=specs, extra=WINDOWS)
    for created_listing in (LISTING, 0):
        for count in (0, 2, 4):
            for phase in (0, 1):
                go(listing_cells(count, 0, OLD_PROMPT, 0, phase, 1), rets={**prompt, 0x714AB0: [created_listing]},
                   players=[pl(flags=1), pl(flags=0), pl(flags=0x101), pl(flags=0x100)], extra=WINDOWS)
    go(listing_cells(0x80000000, OLD_LISTING, OLD_PROMPT, 0, 1, 1), rets=prompt, players=[pl(flags=1)], extra=WINDOWS)
    go({**listing_cells(3, OLD_LISTING, OLD_PROMPT, 0, 1, 1), 0x1A8: 0, 0x1AC: 5, 0x1B0: 0xFFFFFFFF}, rets=prompt,
       players=[pl(flags=1), pl(flags=0x100), pl(flags=0xFFFF)], extra=WINDOWS)
    go(listing_cells(3, OLD_LISTING, OLD_PROMPT, 5, 1, 1), rets=prompt, players=specs, extra=WINDOWS, local=0xFFFFFFFF)
    go(listing_cells(3, OLD_LISTING, OLD_PROMPT, 0xFFFFFFFF, 0, 1), rets=prompt, players=specs, extra=WINDOWS, local=0)
    return vectors


def two_vectors(read):
    """Sub-state 2: the prompt, the listing, the prompt answer, the cancel test, the broadcast and the window release."""
    vectors = []
    go = make(read, vectors)
    pl = player
    prompt = {0x73CD8C: [WINDOW], 0x73EC50: [0x40510000, 0x40510100], 0x79317C: [0x40520000], 0x714AB0: [LISTING],
              0x66C340: [0], 0x64CBB4: [PLAYER[1]], 0x66C254: [0], 0x7A61A4: [0xB], 0x52CF54: [1],
              0x78EA50: dist((1.0, 2.0, 3.0, 4.0))}
    specs = [pl(flags=1), pl(flags=2), pl(flags=0x101), None]
    full = [pl(), pl(), pl(), pl()]
    for phase in (0, 1, 2):
        for suppressed in (0, 1):
            if phase != 0 and suppressed:
                continue
            for have_prompt in (0, OLD_PROMPT):
                for created in (WINDOW, 0):
                    if have_prompt and created != WINDOW:
                        continue
                    if phase == 2 and (have_prompt or created != WINDOW):
                        continue
                    for count in (0, 1, 3):
                        for have_listing in (0, OLD_LISTING):
                            if count == 3 and have_prompt:
                                continue
                            go(listing_cells(count, have_listing, have_prompt, 0, phase, 2),
                               rets={**prompt, 0x66C254: [suppressed], 0x73CD8C: [created]}, players=specs, extra=WINDOWS)
    for flag4 in (1, 0):
        for flag2 in (0, 1):
            for result in (0, 1, 2, 0xFFFFFFFF):
                if flag4 and (flag2 or result):
                    continue
                if not flag2 and result:
                    continue
                for done in (0, 1):
                    for phase in (0, 1):
                        go(listing_cells(2, OLD_LISTING, OLD_PROMPT, done, phase, 2),
                           rets={**prompt, 0x73D114: [flag4], 0x73CE50: [flag2], 0x73D134: [result]}, players=specs, extra=WINDOWS,
                           local=0x12345 if result == 0 else 0x7)
    for cancelled in (0, 1):
        for session in (0, 1):
            for scene in (0xB, 3):
                for active in (0, 1):
                    if not session and (scene != 0xB or active != 1):
                        continue
                    go(listing_cells(2, OLD_LISTING, OLD_PROMPT, 0, 1, 2), rets={**prompt, 0x66C340: [cancelled], 0x7A61A4: [scene],
                                                                              0x52CF54: [active]}, players=full, session=session,
                       extra=WINDOWS)
    for distances, players in (
        ((1.0, 26.0, 3.0, 4.0), full),
        ((1.0, NaN, 3.0, 4.0), full),
        ((1.0, 2.0, 3.0, 4.0), [pl(), pl(area=OTHER_AREA), pl(), pl()]),
        ((1.0, 2.0, 3.0, 4.0), [None, None, None, None]),
        ((1.0, 2.0, 3.0, 4.0), [pl(), None, pl(), None]),
    ):
        go(listing_cells(2, OLD_LISTING, OLD_PROMPT, 0, 1, 2), rets={**prompt, 0x78EA50: dist(distances)}, players=players,
           extra=WINDOWS)
    go(listing_cells(2, OLD_LISTING, 0, 0, 5, 2), rets={**prompt, 0x73CD8C: [0], 0x66C340: [1]}, players=full, extra=WINDOWS)
    go(listing_cells(2, OLD_LISTING, OLD_PROMPT, 0, 0, 2), rets={**prompt, 0x73D114: [1], 0x66C340: [1], 0x52CF54: [0]}, players=full,
       extra=WINDOWS)
    go({**listing_cells(2, OLD_LISTING, OLD_PROMPT, 0, 1, 2), 0x1C: ("h", 0xFFFF)}, rets=prompt, players=full, extra=WINDOWS)
    return vectors


def generate(read):
    """Write the fixtures."""
    write("0066B9E0_player_range_update_basic.json", basic_vectors(read))
    write("0066B9E0_player_range_update_one.json", one_vectors(read))
    write("0066B9E0_player_range_update_two.json", two_vectors(read))
