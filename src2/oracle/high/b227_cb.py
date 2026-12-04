"""Batch 227, tag cb: 0x0066982C..0x0066A7C0, the proximity panel family (base class and its model panels).

The panel base (vtable 0xB350E0: constructor, update, player search, area copy), the model panels derived from it (vtables 0xB35140, 0xB351A0,
0xB35200, 0xB352A0 and 0xB352E0: constructors, scroll steps, node tree draws, selector clamps, the text window, the callback task and the frame
point probe) and the Delta factory at 0x0066A3FC that no function table lists.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
PLAYER = 0x40300000
PLAYER2 = 0x40310000
PLAYER3 = 0x40320000
PLAYER4 = 0x40330000
WIN = 0x40340000
VT = 0x40800000
MOTION = 0x40400000
ROOT = 0x40500000
LISTMODEL = 0x40510000
PART = 0x40520000
CHILD = 0x40530000
POINT_TABLE = 0x9C955C

# The virtual targets of the panel vtable: eight bytes apart would corrupt the five byte jumps, so they sit sixteen apart.
GATE, V30, V34, V38, V40, V44 = 0x7BA500, 0x7BA510, 0x7BA520, 0x7BA530, 0x7BA540, 0x7BA550
NULLSUB, NULLSUB3, NULLSUB4, NULLSUB0 = 0x61CDB0, 0x61CDC0, 0x61CDD0, 0x61CDE0

PATCHES = []
for site, target in ((0x669BEF, NULLSUB3), (0x66A01E, NULLSUB3), (0x66A322, NULLSUB0), (0x66A72D, NULLSUB4)):
    PATCHES.append((site, b"\xe8" + struct.pack("<i", target - (site + 5))))

# Callee address -> the name of the replayed list of its return values.
NAMES = {0x68D5A8: "player", 0x78EA50: "distance", 0x689410: "flagged", 0x694780: "controller", 0x7C1160: "pressed", 0x716BA0: "slot_test",
         GATE: "call_%08X" % GATE, V30: "call_%08X" % V30, V34: "call_%08X" % V34, V38: "call_%08X" % V38, V40: "call_%08X" % V40,
         V44: "call_%08X" % V44, 0x80C2A4: "variant", 0x5B8610: "model", 0x5B8638: "motion", 0x6DC358: "build_mode", 0x8581C5: "new",
         0x5CABA4: "alloc", 0x73EC50: "template", 0x7354FC: "window", 0x7A61A4: "scene_mode", 0x792FE8: "unitxt", 0x788938: "task",
         0x6D2DEC: "flags_complete", 0x6C2F54: "scene_result", 0x66D274: "motion_length", 0x66D458: "slot_change"}

STUBS = [
    Stub(0x668B74, regs=("ecx",), args=2, pop=8), Stub(0x68D5A8, args=1), Stub(0x78EA50, args=2, deref=[(0, 12), (1, 12)], st0=True),
    Stub(0x689410, regs=("ecx",)), Stub(0x694780, regs=("ecx",)), Stub(0x7C1160, regs=("ecx",), args=1, pop=4), Stub(0x7127B0, regs=("ecx",)),
    Stub(0x716BA0, args=1), Stub(0x791748, args=1),
    Stub(GATE, regs=("ecx",), args=2, pop=8), Stub(V30, regs=("ecx",)), Stub(V34, regs=("ecx",), args=1, pop=4), Stub(V38, regs=("ecx",)),
    Stub(V40, regs=("ecx",), args=1, pop=4), Stub(V44, regs=("ecx",), args=1, pop=4),
    Stub(0x80C2A4, args=1), Stub(0x815590, regs=("ecx",), args=2, pop=8), Stub(0x7A6114), Stub(0x7B41F4, args=1),
    Stub(0x692398, regs=("ecx",), args=1, pop=4),
    Stub(0x5B8610, regs=("ecx",), args=1, pop=4), Stub(0x5B8638, regs=("ecx",), args=1, pop=4), Stub(0x6DC358), Stub(0x8581C5, args=1),
    Stub(0x640FB4, regs=("ecx",), args=2, pop=8, deref=[(0, 12)]), Stub(0x5CABA4, args=1),
    Stub(0x669048, regs=("ecx",)),
    Stub(0x81A588, args=2), Stub(0x829CC8, regs=("ecx",)), Stub(0x835068), Stub(0x835078), Stub(0x835120, regs=("ecx",)),
    Stub(0x835574, regs=("ecx", "edx"), args=1, pop=4), Stub(0x82D7B0), Stub(0x82DA80), Stub(0x82D990, regs=("ecx",)),
    Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x82E9E4, regs=("ecx", "edx")),
    Stub(0x82DF5C, regs=("ecx", "edx"), args=2, pop=8), Stub(0x82DBAC), Stub(0x82DAB0),
    Stub(0x830AA0, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, struct.pack("<3f", 1.5, 2.5, -3.5))]),
    Stub(0x73EC50, args=1), Stub(0x7354FC, args=3), Stub(0x7A61A4), Stub(0x792FE8, args=2), Stub(0x735DB8, regs=("ecx",), args=4, pop=0x10),
    Stub(0x73608C, regs=("ecx",)), Stub(0x736458, regs=("ecx",)), Stub(0x814298, args=4), Stub(0x788938, regs=("ecx",), args=2, pop=8),
    Stub(0x6D2DEC), Stub(0x6BB100, args=1), Stub(0x7A60DC, args=1), Stub(0x6C2F54),
    Stub(0x66D274, st0=True), Stub(0x66D458), Stub(0x66D184, args=1), Stub(0x66D4A8), Stub(0x66D210, args=1), Stub(0x66D234, args=2),
    Stub(NULLSUB, args=2), Stub(NULLSUB3, args=3), Stub(NULLSUB4, args=4, deref=[(0, 12), (1, 12)]), Stub(NULLSUB0),
]


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


NAN = 0x7FC00000


def build(size, cells=None, seed=0x5A):
    """An image of size bytes (seed filled); cells maps offsets to a dword, ("h", word) or ("f", float)."""
    image = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def stub_with(stub, ret):
    """Copy a stub giving it return values."""
    return Stub(stub.ident, args=stub.args, regs=stub.regs, ret=ret, pop=stub.pop, deref=stub.deref, st0=stub.st0, fills=stub.fills)


def run(read, entry, size, regions, returns=None, ecx=OBJ, stack=(), fills=None, **extra):
    """One vector: the shared stubs with the listed return lists (recorded for the replay) and extra recorded fields."""
    returns = returns or {}
    stubs = []
    for stub in STUBS:
        if stub.ident in returns:
            stub = stub_with(stub, returns[stub.ident])
        if fills and stub.ident == 0x830AA0:
            stub = Stub(stub.ident, args=stub.args, regs=stub.regs, pop=stub.pop, deref=stub.deref, fills=[(0, fills)])
        stubs.append(stub)
    cells = {NAMES[ident]: [v & 0xFFFFFFFF for v in values] for ident, values in returns.items()}
    cells.update(extra)
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), patches=PATCHES, **cells)


def image_region(read, address, size):
    """A region holding the image bytes at address."""
    return address, bytes(read(address, size))


def g(address, value):
    """A global dword."""
    return address, dword(value)


def vtable_region():
    """The vtable of the panels: the virtual targets of the gate and of the slots 0x30, 0x34, 0x38, 0x40 and 0x44."""
    return VT, build(0x60, {0x24: GATE, 0x30: V30, 0x34: V34, 0x38: V38, 0x40: V40, 0x44: V44}, 0x6A)


def panel(cells=None, size=0x200, seed=0x5A):
    """A panel object at OBJ whose vtable is the test vtable."""
    base = {0: VT, 0x38: ("f", 1.5), 0x3C: ("f", -2.0), 0x40: ("f", 7.25), 0xAC: 0x41C80000}
    base.update(cells or {})
    return OBJ, build(size, base, seed)


def player_record(address=PLAYER, cells=None, seed=0x6B, size=0x48):
    """A player object at address with a position."""
    base = {0x38: ("f", 4.0), 0x3C: ("f", 5.0), 0x40: ("f", -6.0), 0x30: 0}
    base.update(cells or {})
    return address, build(size, base, seed)


# ---------------------------------------------------------------------------------------------------------------- the base

def base_vectors(read):
    """The base constructor, the player search and the area copy."""
    vectors = []
    for mode in (0, 1, 0xFFFFFFFF):
        for area in (0, 5, 0xFFFFFFFF):
            for word in (0, 0x1234, 0xFFFFFFFF):
                if (mode == 0 and area) or (mode and word != 0x1234):
                    continue
                regions = [panel({0x84: word}), g(0x9C953C, 0x77665544), g(0xA8FCB4, mode), g(0xAAFCA0, area)]
                vectors.append(run(read, 0x66982C, 86, regions, stack=[0x40990000, 0x55], parent=0x40990000))
    # 0x00669A58: the player search.
    cases = [(25.0, 624.0), (25.0, 625.0), (25.0, 625.5), (25.0, 0.0), (25.0, -1.0), (25.0, float("nan")), (-25.0, 624.0), (0.0, 0.0), (0.0, -1.0),
             (float("inf"), 1e30), (float("nan"), 1.0), (1.5, 2.25), (1.5, 2.2499), (1.5, float("inf"))]
    for radius, distance in cases:
        for flagged in (0, 1):
            if flagged and (radius, distance) not in ((25.0, 624.0), (0.0, -1.0), (float("inf"), 1e30)):
                continue
            slot = 0x12345 if (radius, distance) in ((25.0, 624.0), (1.5, 2.25)) else 3
            returns = {0x68D5A8: [PLAYER], 0x78EA50: [bits(distance)], 0x689410: [flagged]}
            vectors.append(run(read, 0x669A58, 88, [panel(), player_record()], returns, stack=[bits(radius), slot]))
    for flagged in (2, 0x100, 0xFFFFFFFF):
        returns = {0x68D5A8: [PLAYER], 0x78EA50: [bits(1.0)], 0x689410: [flagged]}
        vectors.append(run(read, 0x669A58, 88, [panel(), player_record()], returns, stack=[0x41C80000, 4]))
    for slot in (0, 0xFFFF, 0x10000):
        vectors.append(run(read, 0x669A58, 88, [panel()], {0x68D5A8: [0]}, stack=[0x41C80000, slot]))
    # 0x00669BD8: the area copy.
    for word in (0, 1, 0x1234, 0xFFFFFFFF):
        vectors.append(run(read, 0x669BD8, 32, [panel({0x84: word, 0xC0: 0x11111111})]))
    return vectors


def find(kind, players, distances, flags):
    """Append one player search of the given outcome to the three replay lists."""
    if kind == "none":
        players.append(0)
        return
    players.append(PLAYER)
    if kind == "far":
        distances.append(bits(1e6))
    else:
        distances.append(bits(1.0))
        flags.append(1 if kind == "flagged" else 0)


def update_vector(read, first, v38, window, release=0, second="ok", pressed=0, v40=0, slot_test=0, state=0, window_word=0xFFFF, latch=0x99):
    """One run of the base update: the outcome of the first and second player searches, the answers of the virtual calls and the held window."""
    players, distances, flags = [], [], []
    find(first, players, distances, flags)
    if v38 == 0:
        if window:
            players.append(release)
    else:
        find(second, players, distances, flags)
    cells = {0xB0: window, 0xB8: ("h", 0x5678), 0xBC: latch}
    regions = [panel(cells), vtable_region(), g(0xA9C4F4, 0x12340002), g(0xA0F674, 0x00F000F0), g(0xA0F678, 0x4000),
               player_record(PLAYER, {0x30: state}), player_record(PLAYER2, {0x630: 0x0F0F0F0F}, size=0x640),
               (WIN, build(0x100, {8: ("h", window_word)}, 0x7C))]
    returns = {0x68D5A8: players, V38: [v38], 0x78EA50: distances or [0], 0x689410: flags or [0], 0x694780: [3, 7], 0x7C1160: [pressed], V40: [v40],
               0x716BA0: [slot_test]}
    return run(read, 0x6698E0, 376, regions, returns)


def update_vectors(read):
    """Every branch of the base update."""
    vectors = []
    # No player in range on the virtual probe: the window is released and its player marked.
    for first in ("none", "far", "flagged", "ok"):
        vectors.append(update_vector(read, first, 0, 0))
    for release in (0, PLAYER2):
        for slot_test in (0, 1, 0xFFFFFFFF):
            for first in ("none", "ok"):
                vectors.append(update_vector(read, first, 0, WIN, release=release, slot_test=slot_test))
    # A player in range: the window flags are cleared and the confirm button decides.
    for window in (0, WIN):
        for window_word in (0xFFFF, 0x0014, 0):
            if not window and window_word != 0xFFFF:
                continue
            vectors.append(update_vector(read, "ok", 1, window, second="none", window_word=window_word))
    for second in ("none", "far", "flagged"):
        vectors.append(update_vector(read, "ok", 1, 0, second=second))
        vectors.append(update_vector(read, "none", 1, WIN, second=second))
    vectors.append(update_vector(read, "ok", 1, 0, second="ok", state=0x800))
    vectors.append(update_vector(read, "ok", 1, 0, second="ok", state=0x7FF))
    vectors.append(update_vector(read, "ok", 1, 0, second="ok", state=0xFFFFFFFF))
    for pressed in (1, 0x80000000):
        vectors.append(update_vector(read, "ok", 1, WIN, pressed=pressed))
    for v40 in (0, 1, 0xFFFFFFFF):
        vectors.append(update_vector(read, "ok", 1, WIN, pressed=0, v40=v40))
    vectors.append(update_vector(read, "far", 0xFFFFFFFF, 0, pressed=0, v40=5, latch=0))
    return vectors


# ---------------------------------------------------------------------------------------------------------------- the steps

COUNTS = (0, 1, 2, 5, 8, 9, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF)
SCROLLS = (0.0, 1.0, 3.5, 4.0, -4.0, 6.0, 7.5, 1e30, float("nan"), float("inf"), 4294967290.0, -0.0)


def quiet_returns():
    """The answers that make the base update do nothing: no player in range and no window."""
    return {0x68D5A8: [0], V38: [0]}


def step_vector(read, entry, size, scroll_offset, motion_offset, angle_offset, table, count, scroll, angle=0x1000):
    """One scroll step (the motion's count at +4 and the scroll as a float)."""
    cells = {scroll_offset: ("f", scroll), motion_offset: MOTION, angle_offset: angle, 0xB0: 0}
    regions = [panel(cells), vtable_region(), (MOTION, build(0x10, {4: count}, 0x71)), image_region(read, 0x939998, 0x20),
               image_region(read, 0x939A2C, 4), g(0xA9C4F4, 7)]
    return run(read, entry, size, regions, quiet_returns())


def step_vectors(read):
    """The four scroll steps."""
    vectors = []
    for count in COUNTS:
        for scroll in SCROLLS:
            if count not in (8, 5, 0) and scroll not in (0.0, 3.5, 4.0, 1e30, float("nan")):
                continue
            vectors.append(step_vector(read, 0x669884, 92, 0xC8, 0xD8, 0xCC, 0x9399A8, count, scroll))
    for count in (0, 1, 2, 8, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
        for scroll in (0.0, 3.5, 6.0, 1e30, float("nan"), -4.0):
            vectors.append(step_vector(read, 0x669E24, 92, 0xCC, 0xDC, 0xD0, 0x9399A0, count, scroll, 0xFFFFFFF0))
            vectors.append(step_vector(read, 0x66A1BC, 92, 0xC8, 0xD8, 0xCC, 0x939998, count, scroll, 0x7FFFFF00))
    # The Delta step takes its limit from the panel model's motion length.
    for length in (0.0, 1.0, 8.0, 12.25, -3.0, 1e30, float("nan"), float("inf")):
        for scroll in (0.0, 3.5, 4.0, 7.75, 11.0, 12.0, -4.0, 1e30, float("nan")):
            if length not in (8.0, 0.0, float("nan")) and scroll not in (0.0, 7.75, 12.0):
                continue
            regions = [panel({0xC8: ("f", scroll), 0xB0: 0}), vtable_region(), image_region(read, 0x9399F8, 8), g(0xA9C4F4, 7)]
            returns = quiet_returns()
            returns[0x66D274] = [bits(length)]
            vectors.append(run(read, 0x66A2B8, 64, regions, returns))
    return vectors


# ---------------------------------------------------------------------------------------------------------------- the draws

def tree_regions(shift, parts, children, selector, extra=None, mesh_of_part=True):
    """The regions of a node tree draw: the panel, the root node, the model with the part list, the parts and the child nodes."""
    first_part = PART if parts else 0
    first_child = CHILD if children else 0
    cells = {0x8C: selector, 0x60: 0x2000, 0xC8 + shift: ("f", 3.0), 0xCC + shift: 0x4000, 0xD0 + shift: ROOT, 0xD4 + shift: LISTMODEL,
             0xD8 + shift: MOTION, 0xDC + shift: 0x40E00001}
    cells.update(extra or {})
    regions = [panel(cells), vtable_region(), (MOTION, build(0x10, {}, 0x71)),
               (ROOT, build(0x40, {4: 0x40E10001, 8: ("f", 0.5), 0xC: ("f", 1.5), 0x10: ("f", 2.5), 0x2C: first_child}, 0x72)),
               (LISTMODEL, build(0x40, {0x2C: first_part}, 0x73))]
    for k, model in enumerate(parts):
        nxt = PART + 0x100 * (k + 1) if k + 1 < len(parts) else 0
        regions.append((PART + 0x100 * k, build(0x40, {4: model, 0x2C: nxt}, 0x74 + k)))
    for k in range(children):
        nxt = CHILD + 0x100 * (k + 1) if k + 1 < children else 0
        regions.append((CHILD + 0x100 * k, build(0x40, {4: 0x40E20001 + k, 8: ("f", 10.0 + k), 0xC: ("f", 11.0 + k), 0x10: ("f", 12.0 + k),
                                                      0x14: 0x100 + k, 0x18: 0x200 + k, 0x1C: 0xFFFF0000 + k, 0x2C: 0x1111, 0x30: nxt}, 0x78 + k)))
    return regions


def draw_vectors(read):
    """The node tree draws (the layout and the layout shifted by four) and the Delta draw."""
    vectors = []
    shapes = [([], 0), ([0x40E30001], 0), ([0x40E30001, 0, 0x40E30003], 2), ([0], 1), ([0x40E30001, 0x40E30002], 3)]
    for entry, shift in ((0x669AB0, 0), (0x669E80, 4)):
        for gate in (0, 1, 0xFFFFFFFF):
            for selector in (0, 1):
                for parts, children in shapes:
                    if gate != 1 and (selector or children != 2):
                        continue
                    vectors.append(run(read, entry, 293, tree_regions(shift, parts, children, selector), {GATE: [gate]}))
    vectors.append(run(read, 0x66A2F8, 184, [panel({0x8C: 1, 0x60: 0x2000, 0xC8: ("f", 3.7)}), vtable_region()], {GATE: [0], 0x66D458: [1]}))
    for selector in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        for change in (0, 1):
            for scroll in (3.7, -2.5, 4.0):
                if scroll != 3.7 and (change or selector not in (0, 1)):
                    continue
                regions = [panel({0x8C: selector, 0x60: 0x2000, 0xC8: ("f", scroll)}), vtable_region()]
                vectors.append(run(read, 0x66A2F8, 184, regions, {GATE: [1], 0x66D458: [change]}))
    for scroll in (1e10, -3e9, 2147483647.5, -2147483648.0, -2147483649.0, float("nan"), float("inf"), -0.0, 0.99):
        vectors.append(run(read, 0x66A2F8, 184, [panel({0x8C: 1, 0x60: 0x2000, 0xC8: ("f", scroll)}), vtable_region()], {GATE: [1], 0x66D458: [0]}))
    return vectors


# ---------------------------------------------------------------------------------------------------------------- the selection

def commit_vectors(read):
    """0x00669BF8: the selection commit."""
    vectors = []
    roster_a = [(PLAYER2, 3, 0x1234), (PLAYER3, 3, 0xFFFF), (PLAYER4, 2, 0x1234), (0, 0, 0)]
    roster_b = [(PLAYER, 3, 0x1234), (PLAYER2, 3, 0x1234), (0, 0, 0), (PLAYER3, 0, 0xFFFF)]
    for frame in (0, 1, 2, 5, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000):
        for target in (PLAYER, 0):
            for roster in (roster_a, roster_b):
                if frame in (0, 1, 0x7FFFFFFF, 0x80000000) and roster is not roster_a:
                    continue
                records = {address: (kind, slot) for address, kind, slot in roster if address}
                if target and target not in records:
                    records[target] = (3, 0x1234)
                regions = [panel({0xC0: 0x1234, 0xC8: frame}), g(0xAC9D58, 0x5A5A)]
                regions += [player_record(address, {0x32C: ("h", kind), 0x750: ("h", slot), 0x3D4: 0x13572468}, size=0x760) for address, (kind, slot) in records.items()]
                players = [address for address, _, _ in roster]
                vectors.append(run(read, 0x669BF8, 188, regions, {0x80C2A4: [0x77], 0x68D5A8: players}, stack=[target]))
    return vectors


def clamp_vectors(read):
    """0x00669FA8, 0x0066A218 and 0x0066A3B0: the height and selector clamps."""
    vectors = []
    selectors = (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE, 0x80000000, 0x7FFFFFFF)
    for height in (0.0, -0.0, -1.0, 0.5, 1.0, 399.5, 400.0, 400.5, 1e10, -1e10, float("nan"), float("inf"), float("-inf"), 2147483648.0):
        for selector in selectors:
            if height not in (0.0, 0.5, 400.5) and selector not in (0, 1, 0xFFFFFFFF):
                continue
            regions = [panel({0x68: ("f", height), 0x8C: selector, 0x84: 0x4321, 0xC8: 0x99}), image_region(read, 0x939A0C, 4)]
            vectors.append(run(read, 0x669FA8, 182, regions))
    for selector in selectors:
        for entry, size in ((0x66A218, 86), (0x66A3B0, 74)):
            vectors.append(run(read, entry, size, [panel({0x8C: selector, 0x84: 0x8765})]))
    return vectors


# ---------------------------------------------------------------------------------------------------------------- the builders

def builder_regions(selector, height=3.5, mode=0, area=0, word=0x1234):
    """The regions every constructor reads: the panel, the base globals, the archive globals."""
    return [panel({0x8C: selector, 0x68: ("f", height), 0x84: word}), g(0x9C953C, 0x11111111), g(0x9C9544, 0x22222222), g(0x9C9548, 0x33333333),
            g(0x9C9554, 0x44444444), g(0xA8FCB4, mode), g(0xAAFCA0, area), g(0xA8FCBC, 0x40440000), g(0xA8FCB8, 0x40450000), g(0xACA350, 0x40990000)]


def builder_returns(mode, new):
    """The answers of the archive, the build mode and the allocator."""
    return {0x5B8610: [0x40E00001, 0x40E00002], 0x5B8638: [0x40E10001], 0x6DC358: [mode], 0x8581C5: [new]}


def builder_vectors(read):
    """The Bravo, Charlie and Delta constructors and the Delta factory."""
    vectors = []
    selectors = (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE, 0xFFFFFFFD, 0x80000000, 0x7FFFFFFF)
    for selector in selectors:
        for height in (3.5, -3.7, 0.0):
            if height != 3.5 and selector not in (0, 1, 0xFFFFFFFF):
                continue
            vectors.append(run(read, 0x669CB4, 366, builder_regions(selector, height), builder_returns(0, 0x40600000), stack=[0x40990000, 0x55]))
        vectors.append(run(read, 0x66A4C0, 336, builder_regions(selector), builder_returns(0, 0x40600000), stack=[0x40990000, 0x55]))
        vectors.append(run(read, 0x66A478, 70, builder_regions(selector), builder_returns(0, 0x40600000), stack=[0x40990000, 0x55]))
    for height in (1e10, -3e9, float("nan"), float("inf"), 0.99, 2147483647.5, -2147483648.0):
        vectors.append(run(read, 0x669CB4, 366, builder_regions(1, height), builder_returns(0, 0x40600000), stack=[0x40990000, 0x55]))
    for entry, size in ((0x669CB4, 366), (0x66A4C0, 336), (0x66A478, 70)):
        for mode in (1, 2, 0xFFFFFFFF):
            for new in (0x40600000, 0):
                if mode != 1 and new == 0:
                    continue
                regions = builder_regions(3, 5.5, mode=mode, area=7, word=0)
                regions.append((0x40600000, build(0x100, {}, 0x4E)))
                vectors.append(run(read, entry, size, regions, builder_returns(mode, new), stack=[0x40990000, 0x55]))
    for entry, size in ((0x669CB4, 366), (0x66A4C0, 336), (0x66A478, 70)):
        regions = builder_regions(1, 2.0, mode=1, area=0, word=7)
        regions.append((0x40600000, build(0x100, {}, 0x4E)))
        vectors.append(run(read, entry, size, regions, builder_returns(1, 0x40600000), stack=[0x40990000, 0x55]))
    for alloc in (OBJ, 0):
        for selector in (0, 1, 0xFFFFFFFF):
            if alloc == 0 and selector != 0:
                continue
            vectors.append(run(read, 0x66A3FC, 124, builder_regions(selector), {0x5CABA4: [alloc], 0x5B8610: [0x40E00001, 0x40E00002], 0x5B8638: [0x40E10001],
                                                                                 0x6DC358: [0], 0x8581C5: [0]}, stack=[0x77]))
    return vectors


# ---------------------------------------------------------------------------------------------------------------- the windows

def window_vectors(read):
    """The text window, the callback task, the session callback, the thunk and the frame point probe."""
    vectors = []
    # 0x0066A060: the text window.
    for held in (0, 0x40340000, 0xFFFFFFFF):
        for scene in (0xA, 0, 0x1A, 0xFFFFFFFF):
            if held and scene != 0xA:
                continue
            regions = [panel({0xB0: held, 0xB8: ("h", 0x1111)}), (WIN, build(0x100, {0x84: ("h", 0x0300)}, 0x7D))]
            vectors.append(run(read, 0x66A060, 213, regions, {0x73EC50: [0x40E40001], 0x7354FC: [WIN], 0x7A61A4: [scene], 0x792FE8: [0x40E50001]},
                               stack=[0x12345678]))
    # 0x0066A138: the callback task.
    for alloc in (0x40350000, 0):
        regions = [g(0xACA384, 0x40360000), (0x40350000, build(0x40, {}, 0x7E))]
        vectors.append(run(read, 0x66A138, 131, regions, {0x5CABA4: [alloc], 0x788938: [0x40350000]}, stack=[0x99]))
    vectors.append(run(read, 0x66A138, 131, [g(0xACA384, 1)], {0x5CABA4: [0x40350000], 0x788938: [0x12345678]}, stack=[0x99]))
    # 0x0066A270: the session callback.
    for mode in (0, 1, 2, 0xFFFFFFFF):
        for complete in (0, 1, 5):
            if mode != 0 and complete != 0:
                continue
            vectors.append(run(read, 0x66A270, 69, [g(0xA3B0E8, mode)], {0x6D2DEC: [complete], 0x6C2F54: [0xFFFF0000 + complete]}))
    # 0x0066A610: the thunk.
    vectors.append(run(read, 0x66A610, 6, [panel()]))
    # 0x0066A618: the frame point probe.
    for selector in (0, 1, 2, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        cells = {0x60: 0x2000, 0x68: ("f", 1.0), 0x6C: ("f", 2.0), 0x70: ("f", 3.0), 0x84: 0x4000, 0x8C: selector, 0x100: 0x77}
        for k in range(4):
            cells[0xC0 + 12 * k] = bits(0.25 * k)
            cells[0xC4 + 12 * k] = bits(1.5 + k)
            cells[0xC8 + 12 * k] = bits(-0.75 * k)
        regions = [panel(cells), image_region(read, POINT_TABLE, 0x30), image_region(read, 0x9399E0, 8)]
        fills = struct.pack("<3f", 1.5, 2.5, -3.5) if selector in (0, 1) else struct.pack("<3f", -0.0, float("nan"), 1e30)
        vectors.append(run(read, 0x66A618, 423, regions, fills=fills, transformed=list(struct.unpack("<3I", fills))))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    write("0066982C_proximity_panel_base.json", base_vectors(read) + update_vectors(read))
    write("00669884_proximity_panel_steps.json", step_vectors(read))
    write("00669AB0_proximity_panel_draws.json", draw_vectors(read))
    write("00669BF8_proximity_panel_selection.json", commit_vectors(read) + clamp_vectors(read))
    write("00669CB4_proximity_panel_builders.json", builder_vectors(read))
    write("0066A060_proximity_panel_windows.json", window_vectors(read))
