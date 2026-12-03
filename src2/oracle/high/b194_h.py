"""Batch 194 tag h: the ki_doa lock doors, 0x0061E7C4..0x0061F7F4.

KiDoaDoorObject (vtable 0x00B277C0, four-lock door, texture archive fs_obj_ki_doa_r.gvm), KiDoa2DoorObject (vtable
0x00B278E0, fs_obj_ki_doa2_r.gvm) and the destructors of the door with vtable 0x00B27A20. Callees inside the range
run for real; everything else is a logging stub.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

DOOR = 0x40100000
ARCHIVE = 0x40120000
HOLDER = 0x40131000
HOLDER2 = 0x40131100
MOTION = 0x40132000
NODES = 0x40140000
NODE_TABLE = 0x40150000
MOTION_TABLE = 0x40151000
GLOBALS = 0x00A8EC38
RENDER_FLAGS = 0x00AF034C
SAVED_FLAGS = 0x00AAB518
LOBBY = 0x009F9860
COLOR_DEFAULT = 0x009FF9B0

X87 = {"fpcw": 0x027F}

# The two doors: vtable, type word, holder and archive global offsets inside GLOBALS, loader records and names.
A_DOOR = dict(vtable=0xB277C0, type_word=0x009C5370, holder=0x00A8EC38, archive=0x00A8EC3C,
              records=(0x009C5340, 0x009C5360), names=(0x00931060, 0x00931048))
B_DOOR = dict(vtable=0xB278E0, type_word=0x009C53E0, holder=0x00A8EC44, archive=0x00A8EC48,
              records=(0x009C53B0, 0x009C53D0), names=(0x009310F0, 0x009310D8))


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def image(seed=0x5A, **fields):
    """A door object body; fields maps hex offsets (as strings) to a dword or a float."""
    data = bytearray(fill(0x100, seed))
    for offset, value in fields.items():
        struct.pack_into("<I", data, int(offset, 16), bits(value) if isinstance(value, float) else value & 0xFFFFFFFF)
    return bytes(data)


def region(read, address, size):
    """A region copied from the original image."""
    return (address, read(address, size))


def run(read, entry, size, regions, stubs, ecx=0, stack=(), **extra):
    """One vector with the x87 precision control the client runs under."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=X87, **extra)


def sound_stub():
    return Stub(0x00814298, args=4, deref=[(1, 12)])


def globals_image(**cells):
    """The four texture/archive globals of both doors (0x00A8EC38..0x00A8EC4B) with some cells set."""
    data = bytearray(0x20)
    for address, value in cells.items():
        struct.pack_into("<I", data, int(address, 16) - GLOBALS, value)
    return (GLOBALS, bytes(data))


def destroy_stubs():
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00619B10, regs=("ecx",))]


def destructor_vectors(read, deleting, destroy, deleting_size, vtable):
    """The deleting destructor with every flag value and the destructor alone."""
    vectors = []
    for flags in (0, 1, 2, 3):
        stubs = destroy_stubs() + [Stub(0x005C2F74, args=1)]
        vectors.append(run(read, deleting, deleting_size, [(DOOR, image())], stubs, ecx=DOOR, stack=[flags]))
    vectors.append(run(read, destroy, 102, [(DOOR, image())], destroy_stubs(), ecx=DOOR))
    vectors.append(run(read, destroy, 102, [(DOOR, image(0xC3))], destroy_stubs(), ecx=DOOR))
    return vectors


def closed_vectors(read, entry, size, timer, hidden):
    """The closed state: latch, nearness, hidden flag and blink timer."""
    vectors = []
    timers = [0.0, 0.05, 0.1, 0.5, 0.8999999, 0.9, 0.99999994, 1.0, -0.3, -0.0, 1e30, float("nan"), 0.1000001]
    for flags in (0, 1, hidden, hidden | 1, 0xFFFFFFFF, 0xFFFFFFFE):
        for near in ((1, 0, 2) if flags & 1 else (0,)):
            for value in timers:
                stubs = [Stub(0x006134C8, args=1, regs=("ecx",), pop=4, ret=near), Stub(0x007B52C4, args=2, regs=("ecx",), pop=8),
                         sound_stub()]
                body = image(**{"ac": 9, "d0": flags, format(timer, "x"): value})
                vectors.append(run(read, entry, size, [(DOOR, body)], stubs, ecx=DOOR, near=[near]))
    return vectors


def open_vectors(read):
    """The open state (0x0061F2A8)."""
    vectors = []
    for flags in (0, 1, 0x30, 0xFFFFFFFE, 0xFFFFFFFF):
        for near in ((1, 0, 2) if flags & 1 else (0,)):
            stubs = [Stub(0x006134C8, args=1, regs=("ecx",), pop=4, ret=near), Stub(0x007B52EC, args=2, regs=("ecx",), pop=8),
                     sound_stub()]
            vectors.append(run(read, 0x0061F2A8, 76, [(DOOR, image(**{"ac": 2, "d0": flags}))], stubs, ecx=DOOR, near=[near]))
    return vectors


def latch_vectors(read):
    """The 0x0061E850 latch update with every mode, switch count and switch result pattern."""
    vectors = []
    switch_lists = [[1], [0], [1, 1, 1, 1], [0, 0, 0, 0], [1, 0, 1, 0], [0, 1, 0, 1], [1, 1, 0, 1], [0x101, 0x100, 1, 0xFFFFFF01],
                    [1, 1, 1, 0], [0xFF01, 1, 1, 1]]
    counts = [4, 3, 2, 1, 0, -1, -2, 5, 8, 0x80000000, 0xFFFFFFF0]
    base_flags = (0, 1, 0x00010000, 0x000F0001, 0xFFFFFFFF, 0x100000)
    cases = []
    for mode in (2, 3):
        for count in counts:
            for switches in switch_lists:
                for flags in (0, 0x000F0001, 0xFFFFFFFF):
                    cases.append((mode, count, switches, flags, 0xAAAA1234))
    for mode in (0, 1, 4, 0xFFFFFFFF, 0x80000002):
        for flags in base_flags:
            cases.append((mode, 4, [1], flags, 0xAAAA1234))
    for base in (0xFFFF, 0xFFFE, 0x12340010, 0xFFFFFFFC):
        cases.append((2, 4, [1, 1, 1, 1], 0, base))
        cases.append((3, 4, [1, 0, 1, 1], 0x30000, base))
        cases.append((3, 1, [1], 0, base))
        cases.append((2, 1, [1], 0, base))
    for mode, count, switches, flags, base in cases:
        body = image(**{"c8": base, "cc": mode, "d0": flags, "d4": 0x77, "d8": count})
        stubs = [Stub(0x00816EEC, args=1, ret=switches), Stub(0x00619C10, regs=("ecx",))]
        vectors.append(run(read, 0x0061E850, 646, [(DOOR, body)], stubs, ecx=DOOR, switch=switches))
    return vectors


def node_image(model, position, child=0, sibling=0, seed=0x77):
    data = bytearray(fill(0x40, seed))
    struct.pack_into("<I", data, 4, model)
    struct.pack_into("<3f", data, 8, *position)
    struct.pack_into("<I", data, 0x2C, child)
    struct.pack_into("<I", data, 0x30, sibling)
    return bytes(data)


def render_stubs(draw, view):
    return [Stub(0x007BA468, args=2, regs=("ecx",), pop=8, ret=draw), Stub(0x00613244, args=1, regs=("ecx",), pop=4, ret=view),
            Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1), Stub(0x0082DA80), Stub(0x0082DBAC), Stub(0x0082DAB0),
            Stub(0x00830B74, args=3, regs=("ecx",), pop=12), Stub(0x0082D710, args=1, deref=[(0, 16)]),
            Stub(0x0083BD00, args=1, regs=("ecx", "edx"), pop=4)]


def tree_a():
    """The model nodes of the four-lock door: frame, four panels with their lit child pairs."""
    names = ["root", "n1", "n2", "n3", "p1", "p1c", "p2", "p2c", "p3", "p3c", "p4", "p4c"]
    at = {name: NODES + 0x100 * index for index, name in enumerate(names)}
    links = {"root": (at["n1"], 0), "n1": (at["p1"], at["n2"]), "n2": (at["p2"], at["n3"]), "n3": (at["p4"], 0),
             "p1": (at["p1c"], 0), "p2": (at["p2c"], at["p3"]), "p3": (at["p3c"], 0), "p4": (at["p4c"], 0)}
    return names, at, links


def tree_b():
    """The model nodes of the single-lock door: frame, first panel with a child and a sibling, then the frame's next sibling."""
    names = ["root", "a", "b", "c", "d"]
    at = {name: NODES + 0x100 * index for index, name in enumerate(names)}
    links = {"root": (at["a"], 0), "a": (at["b"], at["d"]), "b": (0, at["c"])}
    return names, at, links


def render_regions(read, door, tree, fields, textures=(0x40170000, 0x40170100)):
    names, at, links = tree
    nodes = []
    for index, name in enumerate(names):
        child, sibling = links.get(name, (0, 0))
        nodes.append((at[name], node_image(0x40160000 + 0x100 * index, (1.5 + index, -2.5 * index, 3.25 + 0.5 * index), child, sibling,
                                           seed=0x70 + index)))
    body = image(**{"34": at["root"], "60": 0xABCD4321, "bc": MOTION, "c0": 800.0, "c4": 30.0, **fields})
    body = dword(door["vtable"]) + body[4:]
    cells = {format(door["holder"], "x"): HOLDER}
    return [(DOOR, body), region(read, door["vtable"], 0x60), globals_image(**cells), (HOLDER, dword(textures[0]) + dword(textures[1])),
            (RENDER_FLAGS, dword(0x00000A05)), (SAVED_FLAGS, dword(0x1234)), region(read, COLOR_DEFAULT, 16)] + nodes


def render_vectors(read, entry, size, door, tree, panel_bits, timer_fields):
    vectors = []
    cases = [(0, 1, 0, 0), (0, 1, 1, 0), (0x40, 1, 1, 0), (1, 0, 0, 0)]
    for draw in (0, 1, 7):
        cases.append((draw, 0, 0, 0))
    flag_values = [0, 1, 0x30, 0x31]
    if len(panel_bits) > 1:
        flag_values += [mask << 16 for mask in range(16)] + [(mask << 16) | 1 for mask in (3, 15)] + [0xFFFFFFFF]
    for flags in flag_values:
        for state in (0, 1, 2, 3, 5):
            if state not in (0, 1) and flags not in (0, 0x10000, 1, 0x30):
                continue
            cases.append((flags, 1, 1, state))
    for flags, draw, view, state in cases:
        fields = {"ac": state, "b0": 3.5, "d0": flags, **timer_fields}
        regions = render_regions(read, door, tree, fields)
        vectors.append(run(read, entry, size, regions, render_stubs(draw, view), ecx=DOOR, draw=[draw], view=[view]))
    return vectors


def panel_pair_vectors(read):
    """The 0x0061ED5C panel pair drawn directly (also exercised by the render)."""
    vectors = []
    names, at, links = tree_a()
    for lit in (0, 1, 2, 0xFFFFFFFF):
        for node_name in ("p1", "p2", "p3", "p4"):
            regions = render_regions(read, A_DOOR, tree_a(), {"ac": 0})
            vectors.append(run(read, 0x0061ED5C, 160, regions, render_stubs(1, 1), ecx=DOOR, stack=[at[node_name], lit]))
    return vectors


def release_vectors(read, entry, size, door):
    vectors = []
    for holder_set in (True, False):
        for archive_set in (True, False):
            cells = {format(door["holder"], "x"): HOLDER if holder_set else 0, format(door["archive"], "x"): ARCHIVE if archive_set else 0}
            stubs = [Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1), Stub(0x004066A8, args=1, regs=("ecx",), pop=4)]
            vectors.append(run(read, entry, size, [globals_image(**cells), (HOLDER, dword(0x40170000) + dword(0x40170200))], stubs))
    return vectors


def archive_image(root_pair, motion_pair):
    data = bytearray(fill(0x440, 0x33))
    struct.pack_into("<I", data, 0x42C, root_pair)
    struct.pack_into("<I", data, 0x430, motion_pair)
    return bytes(data)


def construct_vectors(read, entry, size, door, switch_counts):
    vectors = []
    counts = [30, 1, 0, 61, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 7, 100]
    index = 0
    for count in counts:
        for switches in switch_counts:
            pair_nodes = (NODE_TABLE, struct.pack("<4I", 0x11111111, 0x22222222, NODES, 0x40170000 + index))
            pair_motion = (MOTION_TABLE, struct.pack("<4I", 0x11111111, MOTION, 0x33333333, 0x44444444))
            cells = {format(door["archive"], "x"): ARCHIVE}
            stubs = [Stub(0x00619DF0, args=1, regs=("ecx",), pop=4), Stub(0x007BA33C, args=1, regs=("ecx",), pop=4),
                     Stub(0x007B9A88, args=2, regs=("ecx",), pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
                     Stub(0x0061C84C, regs=("ecx",))]
            body = image(**({"88": switches} if switches is not None else {}), **{"d0": 0x5, "d4": 0x6, "d8": 0x7})
            regions = [(DOOR, body), region(read, door["vtable"], 0x60), region(read, door["type_word"], 4), globals_image(**cells),
                       (ARCHIVE, archive_image(NODE_TABLE, MOTION_TABLE)), pair_nodes, pair_motion,
                       (MOTION, struct.pack("<4I", 0x55555555, count, 0x66666666, 0x77777777))]
            vectors.append(run(read, entry, size, regions, stubs, ecx=DOOR, stack=[0x1000 + index, 0x40180000 + index]))
            index += 1
    return vectors


def load_vectors(read, entry, size, door):
    vectors = []
    for lobby in (0, 1, 2, 0xFFFFFFFF):
        for variant in ((0, 1, 7) if lobby == 1 else (0,)):
            for holder in (HOLDER, HOLDER2):
                list_word = 0x40170900 + (door["vtable"] & 0xFFF)
                stubs = [Stub(0x008581C5, args=1, ret=[holder, ARCHIVE]), Stub(0x0078B220, ret=variant),
                         Stub(0x005B7A84, args=5, regs=("ecx",), pop=0x14), Stub(0x008009DC, args=1, ret=list_word)]
                cells = {format(door["holder"], "x"): 0x11223344, format(door["archive"], "x"): 0x55667788}
                regions = [globals_image(**cells), (ARCHIVE, archive_image(NODE_TABLE, MOTION_TABLE)),
                           (NODE_TABLE, struct.pack("<4I", 0x11111111, 0x22222222, 0x33333333, 0xCAFE0000 + door["vtable"])),
                           (holder, fill(8, 0x99)), (LOBBY, dword(lobby))]
                vectors.append(run(read, entry, size, regions, stubs, new=[holder, ARCHIVE], list=[list_word], variant=[variant]))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    a = destructor_vectors(read, 0x0061E7C4, 0x0061E7E8, 33, A_DOOR["vtable"])
    a += latch_vectors(read)
    a += closed_vectors(read, 0x0061EAD8, 186, 0xE0, 0x100000)
    a += render_vectors(read, 0x0061EB94, 453, A_DOOR, tree_a(), (0x10000, 0x20000, 0x40000, 0x80000), {"d4": 0x2222, "dc": 0.5, "e0": 0.25})
    a += panel_pair_vectors(read)
    a += release_vectors(read, 0x0061EDFC, 73, A_DOOR)
    a += construct_vectors(read, 0x0061EEC4, 335, A_DOOR, [None, 4, 3, 2, 1, 0, 0xFFFFFFFF, 0x80000000, 5, 0x7FFFFFFF, 100])
    a += load_vectors(read, 0x0061F014, 332, A_DOOR)
    write("0061E7C4_ki_doa_door.json", a)

    b = destructor_vectors(read, 0x0061F160, 0x0061F184, 33, B_DOOR["vtable"])
    b += closed_vectors(read, 0x0061F1EC, 186, 0xD8, 0x10000)
    b += open_vectors(read)
    b += render_vectors(read, 0x0061F2F4, 323, B_DOOR, tree_b(), (0x1,), {"d4": 0x2222, "d8": 0.25})
    b += release_vectors(read, 0x0061F438, 73, B_DOOR)
    b += construct_vectors(read, 0x0061F500, 281, B_DOOR, [None])
    b += load_vectors(read, 0x0061F61C, 332, B_DOOR)
    write("0061F160_ki_doa2_door.json", b)

    c = destructor_vectors(read, 0x0061F768, 0x0061F78C, 33, 0xB27A20)
    write("0061F768_fs_ex_door_destroy.json", c)
