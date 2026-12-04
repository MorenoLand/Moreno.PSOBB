"""Batch 194 tag g: the doa field doors, 0x0061D2B4..0x0061E7C4.

Three door classes (vtables 0x00B27460, 0x00B27580 and 0x00B276A0, models fs_obj_do_doa01r, doa02r and doa03). Callees
inside the range run for real; everything else is a logging stub (all of them are always installed, so a vector logs
exactly the calls the function makes).
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

MASK = 0xFFFFFFFF
X87 = {"fpcw": 0x027F}

OBJ = 0x40100000
PAIR = 0x40110000
NEW_PAIR = 0x40111000
ARCHIVE = 0x40112000
FILE_RECORD = 0x40114000
MOTION = 0x40115000
NODE = 0x40200000
WINDOW = 0x40300000
OWNER = 0x40310000
GLOBALS = 0x00A8EC10
GLOBALS_SIZE = 0x30
LOBBY = 0x009F9860
RENDER_FLAGS = 0x00AF034C
SAVED_FLAGS = 0x00AAB518
EVENT_TABLE = 0x00AB02BC
DEFAULT_COLOR = 0x009FF9B0

# vtable, pair global, archive global, owner global
CLASS1 = dict(vtable=0xB27460, pair=0xA8EC14, archive=0xA8EC18, owner=0x9C5220)
CLASS2 = dict(vtable=0xB27580, pair=0xA8EC20, archive=0xA8EC24, owner=0x9C5290)
CLASS3 = dict(vtable=0xB276A0, pair=None, archive=0xA8EC30, owner=0x9C5300)

RETURNS = {"switch": 0x00816EEC, "near": 0x006134C8, "view": 0x00613244, "draw": 0x007BA468, "new": 0x008581C5,
           "alt": 0x0078B220, "list": 0x008009DC, "model": 0x005B8610, "textures": 0x005B8624, "motion": 0x005B8638}


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def region(read, address, size):
    """A region copied from the original image."""
    return (address, read(address, size))


def door_image(seed=0x5A, **fields):
    """A door object body; fields maps hex offsets (as strings) to a dword or a float."""
    image = bytearray(fill(0x100, seed))
    for offset, value in fields.items():
        struct.pack_into("<I", image, int(offset, 16), bits(value) if isinstance(value, float) else value & MASK)
    return bytes(image)


def with_vtable(image, vtable):
    """The door image with the vtable at +0."""
    return dword(vtable) + image[4:]


def cells(base, size, **values):
    """A zeroed region of globals with the dwords at the given hex addresses set."""
    image = bytearray(size)
    for address, value in values.items():
        struct.pack_into("<I", image, int(address, 16) - base, value & MASK)
    return (base, bytes(image))


def stubs_for(returns, clears=()):
    """Every callee outside the range as a logging stub; returns maps a name of RETURNS to the successive results."""
    def result(name):
        return returns.get(name, [0])

    stores = [(address, 0) for address in clears]
    return [
        Stub(0x005C2F74, args=1), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00619B10, regs=("ecx",)),
        Stub(0x00619DF0, regs=("ecx",), args=1, pop=4), Stub(0x00619C10, regs=("ecx",)),
        Stub(0x00816EEC, args=1, ret=result("switch")),
        Stub(0x007B5038, regs=("ecx",), args=1, pop=4, deref=[(0, 4)]),
        Stub(0x006134C8, regs=("ecx",), args=1, pop=4, ret=result("near")),
        Stub(0x00613244, regs=("ecx",), args=1, pop=4, ret=result("view")),
        Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8),
        Stub(0x00814298, args=4, deref=[(1, 12)]), Stub(0x008144B0, args=5, deref=[(2, 12)]),
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=result("draw")),
        Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x0061C84C, regs=("ecx",)),
        Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
        Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=result("model")),
        Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=result("textures")),
        Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=result("motion")),
        Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)),
        Stub(0x008321D8, args=1), Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x0082D710, args=1, deref=[(0, 16)]),
        Stub(0x0082DBAC), Stub(0x0082DAB0),
        Stub(0x008581C5, args=1, ret=result("new")), Stub(0x00857E98, args=1),
        Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x008009DC, args=1, ret=result("list")), Stub(0x00800B5C, args=1, stores=stores),
        Stub(0x0078B220, ret=result("alt")),
    ]


def run(read, entry, size, regions, returns=None, ecx=0, stack=(), clears=(), **extra):
    """One vector; returns and clears are also stored so the C# host can answer the same way."""
    returns = returns or {}
    for name, values in returns.items():
        extra[name] = [value & MASK for value in values]
    if clears:
        extra["clears"] = list(clears)
    return scenario(read, entry, size, regions, stubs_for(returns, clears), ecx=ecx, stack=stack, registers=X87, **extra)


def vtable_region(read, vtable):
    return region(read, vtable, 0x60)


def destroy_vectors(read, entries, sizes, klass):
    """The deleting destructor and the destructor."""
    deleting, destroy = entries
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(read, deleting, sizes[deleting], [(OBJ, door_image())], ecx=OBJ, stack=[flags]))
    vectors.append(run(read, destroy, sizes[destroy], [(OBJ, door_image())], ecx=OBJ))
    vectors.append(run(read, destroy, sizes[destroy], [(OBJ, with_vtable(door_image(0xC3), klass["vtable"]))], ecx=OBJ))
    return vectors


FADE_UP = [0.0, 0.5, 0.9, 0.89999998, 0.95, 1.0, 0.99999994, 5.0, float("nan"), -5.0, 1e30, float("inf"), 1e-30, 0.8999999]
FADE_DOWN = [0.0, 0.1, 0.10000001, 0.2, 1.0, float("nan"), -1.0, 0.099999994, 1e-30, 0.1000000015, float("inf"), 5.0]
OTHER_FLAGS = [0, 0x30, 0xF0000, 0x00A00000, 0xFFFFFFFF, 0xFFEFFFFF, 0x00010000, 0xFFFEFFFF]


def fade_vectors(read, entry, size, fade_bit, fade_offset):
    """Vectors of a fade-and-open handler: every fade value in both directions, the latch bit and the player check."""
    vectors = []
    count = 0
    for latched in (0, 1):
        for fade_on in (0, 1):
            values = FADE_UP if fade_on else FADE_DOWN
            for value in values:
                other = OTHER_FLAGS[count % len(OTHER_FLAGS)]
                flags = (other & ~(fade_bit | 1)) | (fade_bit if fade_on else 0) | latched
                near = [1, 0, 2, 0xFFFFFFFF][count % 4]
                image = door_image(**{"d0": flags, f"{fade_offset:x}": value, "ac": 7})
                vectors.append(run(read, entry, size, [(OBJ, image)], {"near": [near]}, ecx=OBJ))
                count += 1
    for near in (1, 0):
        for fade_on in (0, 1):
            image = door_image(**{"d0": 1 | (fade_bit if fade_on else 0), f"{fade_offset:x}": 0.5, "ac": 9})
            vectors.append(run(read, entry, size, [(OBJ, image)], {"near": [near]}, ecx=OBJ))
    return vectors


def hide_vectors(read, entry, size, pair_global=None):
    """Vectors of a hide handler: the latch bit and the player check (with the texture pair when the class has one)."""
    vectors = []
    for flags in (0, 1, 0x30, 0xFFFFFFFE, 0xFFFFFFFF):
        for near in (1, 0, 2, 0xFFFFFFFF):
            image = door_image(**{"d0": flags, "ac": 7, "24": 0x77777777})
            regions = [(OBJ, image)]
            if pair_global is not None:
                regions += [cells(GLOBALS, GLOBALS_SIZE, **{f"{pair_global:x}": PAIR}), (PAIR, dword(0x40170000) + dword(0x40170100))]
            vectors.append(run(read, entry, size, regions, {"near": [near]}, ecx=OBJ))
    return vectors


def node_image(model, x=1.5, y=-2.5, z=3.25, child=0, sibling=0, seed=0x77):
    """A model record: model word at +4, the three floats at +8, child at +0x2C and sibling at +0x30."""
    image = bytearray(fill(0x40, seed))
    struct.pack_into("<I", image, 4, model)
    struct.pack_into("<3f", image, 8, x, y, z)
    struct.pack_into("<I", image, 0x2C, child)
    struct.pack_into("<I", image, 0x30, sibling)
    return bytes(image)


def node_at(index):
    return NODE + 0x100 * index


def render_cases():
    """(flags, draw, view, state) tuples covering every guard."""
    cases = [(0, 0, 1, 0), (0, 7, 0, 0), (1, 0, 0, 5), (0, 1, 1, 0), (1, 1, 1, 0), (0, 1, 1, 1), (1, 1, 1, 2), (0x30, 7, 1, 3)]
    for flags in (0, 0x10000, 0x20000, 0x40000, 0x80000, 0xF0000, 0xA0000, 0x50000, 0xFFFFFFFF, 0x1):
        cases.append((flags, 1, 1, 0))
    return cases


def render_vectors1(read, entry, size):
    """The first class: four lamp panels."""
    vectors = []
    klass = CLASS1
    for index, (flags, draw, view, state) in enumerate(render_cases()):
        nodes = [(node_at(0), node_image(0x40160000, child=node_at(1)))]
        for lamp in range(4):
            first, second, third = node_at(1 + lamp * 3), node_at(2 + lamp * 3), node_at(3 + lamp * 3)
            sibling = node_at(1 + (lamp + 1) * 3) if lamp < 3 else node_at(14)
            nodes.append((first, node_image(0x40161000 + lamp, 1.5 + lamp, -2.5, 3.25, second, sibling)))
            nodes.append((second, node_image(0x40162000 + lamp, 4.5, lamp, 0.0, third)))
            nodes.append((third, node_image(0x40163000 + lamp, -7.0, 8.0, lamp)))
        nodes.append((node_at(14), node_image(0x4016FFFF)))
        image = door_image(**{"34": node_at(0), "38": 1.0, "60": 0xABCD4321, "ac": state, "b0": 3.5, "bc": 0x40180000, "c0": 800.0,
                              "c4": 30.0, "d0": flags})
        regions = [(OBJ, with_vtable(image, klass["vtable"])), vtable_region(read, klass["vtable"]),
                   cells(GLOBALS, GLOBALS_SIZE, **{f"{klass['pair']:x}": PAIR}), (PAIR, dword(0x40170000) + dword(0x40170100)),
                   (RENDER_FLAGS, dword(0x00000A0F)), (SAVED_FLAGS, dword(0xDEAD0000 + index)), region(read, DEFAULT_COLOR, 16)] + nodes
        vectors.append(run(read, entry, size, regions, {"draw": [draw], "view": [view]}, ecx=OBJ))
    return vectors


def render_vectors2(read, entry, size):
    """The second class: two panel subtrees."""
    vectors = []
    klass = CLASS2
    for index, (flags, draw, view, state) in enumerate(render_cases()):
        nodes = [(node_at(0), node_image(0x40160000, child=node_at(1))),
                 (node_at(1), node_image(0x40161000, 1.0, 2.0, 3.0, node_at(2), node_at(5))),
                 (node_at(2), node_image(0x40162000, 4.0, 5.0, 6.0, 0, node_at(3))),
                 (node_at(3), node_image(0x40163000, 7.0, 8.0, 9.0)),
                 (node_at(5), node_image(0x40165000, -1.0, -2.0, -3.0, node_at(6), 0)),
                 (node_at(6), node_image(0x40166000, -4.0, -5.0, -6.0, 0, node_at(7))),
                 (node_at(7), node_image(0x40167000, -7.0, -8.0, -9.0))]
        image = door_image(**{"34": node_at(0), "38": 1.0, "60": 0xABCD4321, "ac": state, "b0": 3.5, "bc": 0x40180000, "c0": 800.0,
                              "c4": 30.0, "d0": flags})
        regions = [(OBJ, with_vtable(image, klass["vtable"])), vtable_region(read, klass["vtable"]),
                   cells(GLOBALS, GLOBALS_SIZE, **{f"{klass['pair']:x}": PAIR}), (PAIR, dword(0x40170000) + dword(0x40170100)),
                   (RENDER_FLAGS, dword(0x00000A0F)), (SAVED_FLAGS, dword(0xDEAD0000 + index)), region(read, DEFAULT_COLOR, 16)] + nodes
        vectors.append(run(read, entry, size, regions, {"draw": [draw], "view": [view]}, ecx=OBJ))
    return vectors


def panel_vectors(read, entry, size):
    """The panel draw helper called directly."""
    vectors = []
    for index, flags in enumerate((0x00000A0F, 0, 0xFFFFFFEF, 0xFFFFFFFF)):
        nodes = [(node_at(1), node_image(0x40161000, 1.0, 2.0, 3.0, node_at(2), 0)),
                 (node_at(2), node_image(0x40162000, 4.0, 5.0, 6.0, 0, node_at(3))),
                 (node_at(3), node_image(0x40163000, 7.0, 8.0, 9.0))]
        regions = [(OBJ, door_image()), (RENDER_FLAGS, dword(flags)), (SAVED_FLAGS, dword(0xDEAD0000 + index)),
                   region(read, DEFAULT_COLOR, 16)] + nodes
        vectors.append(run(read, entry, size, regions, ecx=OBJ, stack=[node_at(1)]))
    return vectors


def render_vectors3(read, entry, size):
    """The third class: the root model and two translucent panels."""
    vectors = []
    klass = CLASS3
    cases = [(0, 0, 1), (0, 7, 0), (1, 0, 0), (0, 1, 1), (1, 1, 1), (0x30, 1, 1), (0xFFFFFFFE, 1, 1), (0xFFFFFFFF, 1, 1)]
    for index, (flags, draw, view) in enumerate(cases):
        nodes = [(node_at(0), node_image(0x40160000, 1.0, 2.0, 3.0, node_at(1))),
                 (node_at(1), node_image(0x40161000, 4.0, 5.0, 6.0, node_at(2), node_at(3))),
                 (node_at(2), node_image(0x40162000, 7.0, 8.0, 9.0)),
                 (node_at(3), node_image(0x40163000, 10.0, 11.0, 12.0, node_at(4))),
                 (node_at(4), node_image(0x40164000, 13.0, 14.0, 15.0))]
        image = door_image(**{"34": node_at(0), "38": 1.0, "60": 0xABCD4321, "24": 0x40170200 + index, "c0": 800.0, "c4": 30.0,
                              "d0": flags})
        regions = [(OBJ, with_vtable(image, klass["vtable"])), vtable_region(read, klass["vtable"]),
                   (RENDER_FLAGS, dword(0x00000A0F)), (SAVED_FLAGS, dword(0xDEAD0000 + index)), region(read, DEFAULT_COLOR, 16)] + nodes
        vectors.append(run(read, entry, size, regions, {"draw": [draw], "view": [view]}, ecx=OBJ))
    return vectors


def release_vectors(read, entry, size, klass):
    """The teardown: texture pair and archive set or clear, the pair global cleared by the free callback."""
    vectors = []
    pair_global, archive_global = klass["pair"], klass["archive"]
    for pair_set in ((True, False) if pair_global else (False,)):
        for archive_set in (True, False):
            values = {f"{archive_global:x}": ARCHIVE if archive_set else 0}
            if pair_global:
                values[f"{pair_global:x}"] = PAIR if pair_set else 0
            regions = [cells(GLOBALS, GLOBALS_SIZE, **values), (PAIR, dword(0x40170000) + dword(0x40170200))]
            vectors.append(run(read, entry, size, regions))
    if pair_global:
        regions = [cells(GLOBALS, GLOBALS_SIZE, **{f"{pair_global:x}": PAIR, f"{archive_global:x}": ARCHIVE}),
                   (PAIR, dword(0x40170000) + dword(0x40170200))]
        vectors.append(run(read, entry, size, regions, clears=[pair_global]))
    return vectors


COUNTS = [30, 1, 0, 61, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 16777217, 100, 0x80000001, 33554435, 2]
LAMPS = [0xFFFFFFFB, 0, 1, 3, 4, 5, 0x7FFFFFFF, 0x80000000, 2, 0xFFFFFFFF, 6, 0x80000001]


def construct_vectors(read, entry, size, klass, kind):
    """The constructors; kind 1 clamps the lamp count, 2 and 3 run vtable slot 17 and set the color scale."""
    vectors = []
    for index in range(len(COUNTS) if kind != 3 else 3):
        values = {f"{klass['archive']:x}": ARCHIVE}
        if klass["pair"]:
            values[f"{klass['pair']:x}"] = PAIR
        image = door_image(**{"88": LAMPS[index % len(LAMPS)], "d4": 0x11111111, "d8": 0x22222222, "dc": 0x33333333,
                              "e0": 0x44444444, "e4": 0x55555555, "e8": 0x66666666})
        regions = [(OBJ, image), vtable_region(read, klass["vtable"]), cells(GLOBALS, GLOBALS_SIZE, **values),
                   region(read, klass["owner"], 4), (MOTION, struct.pack("<4I", 0x55555555, COUNTS[index], 0x66666666, 0x77777777))]
        returns = {"model": [0x40190000 + index], "textures": [0x401A0000 + index], "motion": [MOTION]}
        vectors.append(run(read, entry, size, regions, returns, ecx=OBJ, stack=[0x1000 + index, 0x40180000 + index]))
    return vectors


def load_vectors(read, entry, size, klass, kind):
    """The loaders: every lobby flag value and alternate-model result, and (for the third class) a failed allocation."""
    vectors = []
    lobbies = (0, 1, 2, 0xFFFFFFFF, 7)
    for lobby in lobbies:
        for alt in (0, 1, 5, 0xFFFFFFFF):
            if lobby in (0, 7) and alt not in (0, 1):
                continue
            allocations = ([NEW_PAIR] if kind != 3 else []) + [ARCHIVE]
            regions = [cells(GLOBALS, GLOBALS_SIZE, **{f"{klass['archive']:x}": 0x11112222}), (LOBBY, dword(lobby)),
                       (ARCHIVE, bytes(0x42C) + dword(FILE_RECORD) + bytes(0x10)),
                       (FILE_RECORD, fill(0x20, 0x44)), (NEW_PAIR, fill(8, 0x99))]
            vectors.append(run(read, entry, size, regions, {"new": allocations, "alt": [alt], "list": [0x40170900 + lobby % 16]}))
    if kind == 3:
        for lobby, alt in ((0, 0), (1, 1), (1, 0), (2, 1)):
            regions = [cells(GLOBALS, GLOBALS_SIZE, **{f"{klass['archive']:x}": 0x11112222}), (LOBBY, dword(lobby))]
            vectors.append(run(read, entry, size, regions, {"new": [0], "alt": [alt]}))
    return vectors


def switch_vectors(read, entry, size):
    """0x0061D340: the switch lamp update of the first class."""
    vectors = []
    klass = CLASS1
    switch_sets = [[], [1], [0], [1, 1], [1, 0], [0, 0], [0x101, 0x201, 0xFF01, 0], [1, 1, 1], [1, 1, 1, 1], [2, 0x100, 1, 1, 1], [1] * 6]

    def event_regions(owner, index, window_index=None):
        table = (WINDOW - 4 * (index if window_index is None else window_index)) & MASK
        owner_record = fill(0x10, 0x55)
        owner_record = owner_record[:4] + struct.pack("<h", index) + owner_record[6:]
        return [(OWNER, owner_record), (WINDOW, bytes([0xA1, 0xA2, 0xA3, 0xA4, 0xB1, 0xB2, 0xB3, 0xB4, 0xC1, 0xC2, 0xC3, 0xC4, 0xD1, 0xD2, 0xD3, 0xD4])),
                cells(EVENT_TABLE, 4, **{f"{EVENT_TABLE:x}": table})]

    for mode in (0, 4, 0xFFFFFFFF, 5):
        for flags in (0, 1, 0x00F10001, 0xFFFFFFFF):
            image = door_image(**{"cc": mode, "d0": flags, "d4": 0x1111, "d8": 2, "c8": 40})
            vectors.append(run(read, entry, size, [(OBJ, image)], ecx=OBJ))
    for flags in (0, 1, 0xFFF1FFFE, 0xFFFFFFFF):
        image = door_image(**{"cc": 1, "d0": flags, "d4": 0x1111, "d8": 2})
        vectors.append(run(read, entry, size, [(OBJ, image)], ecx=OBJ))
    def patterns(total):
        if total <= 0 or total > 0x10:
            return [[]]
        mixed = [1, 0] * total
        return [[1] * total, [0] * total, [1] * (total - 1) + [0], mixed[:total], [0x101] * total, [0xFF01, 2, 0x100, 0x1FF][:total] or [0]]

    for mode in (2, 3):
        for total in (0, 1, 2, 3, 4, 5, 6, 0xFFFFFFFF, 0xFFFFFFFD, 0xFFFFFFF0, 0x80000000):
            for switches in patterns(total if total < 0x80000000 else 0):
                for flags in ((0, 0xFFFFFFF1) if mode == 2 else (0, 0xFFF1FFFE)):
                    base = (0x12345678, 0xFFFF)[len(switches) % 2]
                    image = door_image(**{"cc": mode, "d0": flags & MASK, "d4": 0x1111, "d8": total, "c8": base, "80": OWNER})
                    regions = [(OBJ, image)] + event_regions(OWNER, 7)
                    vectors.append(run(read, entry, size, regions, {"switch": switches or [0]}, ecx=OBJ))
    # Mode 3 with the latch bit set.
    for flags in (1, 0x80000001, 0xFFFFFFFF):
        image = door_image(**{"cc": 3, "d0": flags, "d4": 0x1111, "d8": 2})
        vectors.append(run(read, entry, size, [(OBJ, image)], ecx=OBJ))
    # Mode 3 reaching the event record: every owner and index.
    base_image = lambda owner: door_image(**{"cc": 3, "d0": 0, "d4": 0x1111, "d8": 0, "c8": 3, "80": owner})  # noqa: E731
    vectors.append(run(read, entry, size, [(OBJ, base_image(0))] + event_regions(OWNER, 7), ecx=OBJ))
    for index in (-1, -0x8000, 0xBA0, 0x7FFF):
        vectors.append(run(read, entry, size, [(OBJ, base_image(OWNER))] + event_regions(OWNER, index, 0), ecx=OBJ))
    for index in (0, 1, 5, 0xB9F):
        vectors.append(run(read, entry, size, [(OBJ, base_image(OWNER))] + event_regions(OWNER, index), ecx=OBJ))
    return vectors


def class1_vectors(read):
    sizes = {0x61D2B4: 33, 0x61D2D8: 102, 0x61D340: 649, 0x61D5CC: 186, 0x61D688: 76, 0x61D6D4: 426, 0x61D880: 73,
             0x61D948: 341, 0x61DAA0: 32, 0x61DAC0: 327}
    klass = CLASS1
    vectors = destroy_vectors(read, (0x61D2B4, 0x61D2D8), sizes, klass)
    vectors += switch_vectors(read, 0x61D340, sizes[0x61D340])
    vectors += fade_vectors(read, 0x61D5CC, sizes[0x61D5CC], 0x100000, 0xE0)
    vectors += hide_vectors(read, 0x61D688, sizes[0x61D688])
    vectors += render_vectors1(read, 0x61D6D4, sizes[0x61D6D4])
    vectors += release_vectors(read, 0x61D880, sizes[0x61D880], klass)
    vectors += construct_vectors(read, 0x61D948, sizes[0x61D948], klass, 1)
    for record, extra in ((1, 0), (0, 0), (2, 5), (0xFFFF, 1), (0x10001, 1), (0x20000, 1), (0x8001, 0), (0xFFFF0000, 0)):
        image = door_image(**{"d0": 0x5A5A0000})
        regions = [(OBJ, image), (OWNER, dword(record) + dword(0xCAFEBABE))]
        vectors.append(run(read, 0x61DAA0, sizes[0x61DAA0], regions, ecx=OBJ, stack=[OWNER, extra]))
    vectors += load_vectors(read, 0x61DAC0, sizes[0x61DAC0], klass, 1)
    return vectors


def class2_vectors(read):
    sizes = {0x61DC08: 33, 0x61DC2C: 102, 0x61DC94: 169, 0x61DD40: 139, 0x61DDCC: 186, 0x61DE88: 162, 0x61DF2C: 73,
             0x61DFF4: 284, 0x61E110: 332}
    klass = CLASS2
    vectors = destroy_vectors(read, (0x61DC08, 0x61DC2C), sizes, klass)
    vectors += fade_vectors(read, 0x61DC94, sizes[0x61DC94], 0x100000, 0xD8)
    vectors += hide_vectors(read, 0x61DD40, sizes[0x61DD40], klass["pair"])
    vectors += render_vectors2(read, 0x61DDCC, sizes[0x61DDCC])
    vectors += panel_vectors(read, 0x61DE88, sizes[0x61DE88])
    vectors += release_vectors(read, 0x61DF2C, sizes[0x61DF2C], klass)
    vectors += construct_vectors(read, 0x61DFF4, sizes[0x61DFF4], klass, 2)
    vectors += load_vectors(read, 0x61E110, sizes[0x61E110], klass, 2)
    return vectors


LIFT_PAIRS = [(0.0, 0.0), (59.0, 0.0), (60.0, 0.0), (61.0, 0.0), (59.99999, 0.0), (160.0, 100.0), (159.9, 100.0), (-10.0, -70.0),
              (-10.0, -69.999), (1e30, 1.0), (1.0, 1e30), (float("nan"), 1.0), (1.0, float("nan")), (float("inf"), 1.0),
              (float("inf"), float("inf")), (16777216.0, 16777156.0), (100.0, 100.0), (0.5, 0.25), (-0.0, 0.0), (3.0, 4.0),
              (1e-30, 0.0), (5e-324, 0.0), (-1e30, 1.0)]
LIFT_SPEEDS = [1.0, 0.5, 100.0, float("nan"), -2.0, 0.0, 1e30, 0.1]


def lift_vectors(read, entry, size, klass):
    """The two lift steps of the third class."""
    vectors = []
    for index, (height, target) in enumerate(LIFT_PAIRS):
        speed = LIFT_SPEEDS[index % len(LIFT_SPEEDS)]
        image = door_image(**{"3c": height, "54": target, "ac": 7})
        regions = [(OBJ, image), cells(GLOBALS, GLOBALS_SIZE, **{"a8ec2c": bits(speed)})]
        vectors.append(run(read, entry, size, regions, ecx=OBJ))
    return vectors


def class3_vectors(read):
    sizes = {0x61E25C: 33, 0x61E280: 102, 0x61E2E8: 148, 0x61E37C: 83, 0x61E3D0: 76, 0x61E41C: 73, 0x61E468: 234, 0x61E554: 30,
             0x61E5F0: 224, 0x61E6D0: 11, 0x61E6DC: 230}
    klass = CLASS3
    vectors = destroy_vectors(read, (0x61E25C, 0x61E280), sizes, klass)
    vectors += fade_vectors(read, 0x61E2E8, sizes[0x61E2E8], 0x10000, 0xD8)
    vectors += lift_vectors(read, 0x61E37C, sizes[0x61E37C], klass)
    vectors += hide_vectors(read, 0x61E3D0, sizes[0x61E3D0])
    vectors += lift_vectors(read, 0x61E41C, sizes[0x61E41C], klass)
    vectors += render_vectors3(read, 0x61E468, sizes[0x61E468])
    vectors += release_vectors(read, 0x61E554, sizes[0x61E554], klass)
    vectors += construct_vectors(read, 0x61E5F0, sizes[0x61E5F0], klass, 3)
    for before in (0, 0x40000000, 0xFFFFFFFF):
        vectors.append(run(read, 0x61E6D0, sizes[0x61E6D0], [cells(GLOBALS, GLOBALS_SIZE, **{"a8ec2c": before})]))
    vectors += load_vectors(read, 0x61E6DC, sizes[0x61E6DC], klass, 3)
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    write("0061D2B4_doa01.json", class1_vectors(read))
    write("0061DC08_doa02.json", class2_vectors(read))
    write("0061E25C_doa03.json", class3_vectors(read))
