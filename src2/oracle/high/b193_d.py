"""Batch 193 tag d: the sliding field doors, 0x00619AEC..0x0061ABC8.

FieldDoor (vtable 0x00B26B40) and the three door models Door01Object/Door03Object/Door04Object (vtables
0x00B26C40/0x00B26D40/0x00B26E40). Callees inside the range run for real; everything else is a logging stub.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

DOOR = 0x40100000
ARCHIVE = 0x40120000
PAIR = 0x40130000
HOLDER = 0x40131000
MOTION = 0x40132000
NODES = [0x40140000, 0x40141000, 0x40142000, 0x40143000]
NODE_TABLE = 0x40150000
MOTION_TABLE = 0x40151000
GLOBALS = 0x00A8EBA0

X87 = {"fpcw": 0x027F}

AREAS = [0, 1, 3, 6, 8, 11, 16, 17, 18, 19, 21, 23]


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def door_image(seed=0x5A, **fields):
    """A door object body; fields maps hex offsets (as strings) to a dword or a float."""
    image = bytearray(fill(0x100, seed))
    for offset, value in fields.items():
        struct.pack_into("<I", image, int(offset, 16), bits(value) if isinstance(value, float) else value & 0xFFFFFFFF)
    return bytes(image)


def region(read, address, size):
    """A region copied from the original image."""
    return (address, read(address, size))


def sound_stub():
    return Stub(0x00814298, args=4, deref=[(1, 12)])


def run(read, entry, size, regions, stubs, ecx=0, stack=(), **extra):
    """One vector with the x87 precision control the client runs under."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=X87, **extra)


def common_regions(read, vtable=0xB26B40):
    """The vtable, the per-area sound table, the lobby-menu flag and the force-shut flag."""
    globals_image = bytearray(0x40)
    return [region(read, vtable, 0x60), region(read, 0x009C4BE0, 0x1E0), region(read, 0x009F9860, 4),
            (GLOBALS, bytes(globals_image))]


def with_globals(read, regions, force_shut=0, lobby=None, **cells):
    """Return regions with the force-shut flag (and optionally the lobby flag and other global cells) set."""
    result = []
    for address, data in regions:
        if address == GLOBALS:
            image = bytearray(data)
            struct.pack_into("<I", image, 4, force_shut)
            for cell, value in cells.items():
                struct.pack_into("<I", image, int(cell, 16) - GLOBALS, value)
            data = bytes(image)
        elif address == 0x009F9860 and lobby is not None:
            data = dword(lobby)
        result.append((address, data))
    return result


def base_vectors(read):
    vectors = []
    vtable = dword(0xB26B40)

    # 0x00619AEC: the deleting destructor.
    for flags in (0, 1, 2, 3):
        stubs = [Stub(0x006131F4, regs=("ecx",)), Stub(0x005C2F74, args=1)]
        vectors.append(run(read, 0x00619AEC, 33, [(DOOR, door_image())], stubs, ecx=DOOR, stack=[flags]))

    # 0x00619B10: the destructor.
    vectors.append(run(read, 0x00619B10, 77, [(DOOR, door_image())], [Stub(0x006131F4, regs=("ecx",))], ecx=DOOR))
    vectors.append(run(read, 0x00619B10, 77, [(DOOR, door_image(0xC3))], [Stub(0x006131F4, regs=("ecx",))], ecx=DOOR))

    # 0x00619C10: the latch sound.
    for flags in (0, 1, 0xFFFFFFFE, 0xFFFFFFFF):
        for area in (3, 0, 11, 19):
            stubs = [Stub(0x00807AC0, ret=area), sound_stub()]
            vectors.append(run(read, 0x00619C10, 53, [(DOOR, door_image(**{"d0": flags})), region(read, 0x009C4BE0, 0x1E0)],
                               stubs, ecx=DOOR, areas=[area]))

    # 0x00619B60: the latch update (runs 0x00619C10 for real).
    cases = []
    for mode in (0, 1, 2, 3, 4, 0xFFFFFFFF):
        for flags in (0, 1, 0x80000000, 0x80000001):
            for switch in (1, 0):
                cases.append((mode, flags, switch))
    cases += [(2, 0, 0x101), (2, 1, 0x100), (3, 0, 0x101), (3, 1, 0x100), (3, 0, 0xFFFFFF01), (2, 1, 0xFFFFFF00)]
    for index, (mode, flags, switch) in enumerate(cases):
        area = AREAS[index % len(AREAS)]
        stubs = [Stub(0x00816EEC, args=1, ret=switch), Stub(0x00807AC0, ret=area), sound_stub()]
        image = door_image(**{"c8": 0xAAAA1234, "cc": mode, "d0": flags})
        vectors.append(run(read, 0x00619B60, 176, [(DOOR, image), region(read, 0x009C4BE0, 0x1E0)], stubs, ecx=DOOR,
                           areas=[area], switch=[switch]))

    # 0x00619C48: the closed state.
    for area0, lobby in ((0x0F, 0), (0x10, 0), (0x10, 1), (0x11, 0), (0x11, 1), (0x12, 0), (3, 0), (0, 0)):
        for flags in (0, 1, 0x30):
            for near in (1, 0, 2):
                area1 = AREAS[(area0 + near) % len(AREAS)]
                stubs = [Stub(0x00807AC0, ret=[area0, area1]), Stub(0x006134C8, args=1, regs=("ecx",), pop=4, ret=near),
                         Stub(0x007B52C4, args=2, regs=("ecx",), pop=8), sound_stub()]
                regions = [(DOOR, door_image(**{"ac": 7, "d0": flags})), region(read, 0x009C4BE0, 0x1E0), (0x009F9860, dword(lobby))]
                vectors.append(run(read, 0x00619C48, 117, regions, stubs, ecx=DOOR, areas=[area0, area1], near=[near]))

    # 0x00619CC0: the opening state.
    slides = [(0.0, 10.0, 1.0), (9.5, 10.0, 1.0), (9.0, 10.0, 1.0), (10.0, 10.0, 1.0), (0.1, 0.5, 0.2), (3.0, 5.0, -1.0),
              (1e30, 3.0, 1e30), (0.0, float("nan"), 1.0), (float("nan"), 2.0, 1.0), (4.9999995, 5.0, 0.0000004),
              (2.5, 0.0, 0.0), (16777216.0, 16777218.0, 1.0)]
    for index, (slide, limit, speed) in enumerate(slides):
        area = AREAS[index % len(AREAS)]
        stubs = [Stub(0x00807AC0, ret=area), sound_stub()]
        image = door_image(**{"ac": 1, "b0": slide, "b4": limit, "b8": speed})
        vectors.append(run(read, 0x00619CC0, 96, [(DOOR, image), region(read, 0x009C4BE0, 0x1E0)], stubs, ecx=DOOR, areas=[area]))

    # 0x00619D20: the open state.
    for area0, lobby in ((0x0F, 0), (0x10, 0), (0x10, 1), (0x11, 0), (0x12, 0), (3, 0), (1, 0)):
        for flags in (0, 1, 0x30):
            for near in (1, 0, 5):
                area1 = AREAS[(area0 + near) % len(AREAS)]
                stubs = [Stub(0x00807AC0, ret=[area0, area1]), Stub(0x006134C8, args=1, regs=("ecx",), pop=4, ret=near),
                         Stub(0x007B52EC, args=2, regs=("ecx",), pop=8), sound_stub()]
                regions = [(DOOR, door_image(**{"ac": 7, "d0": flags})), region(read, 0x009C4BE0, 0x1E0), (0x009F9860, dword(lobby))]
                vectors.append(run(read, 0x00619D20, 116, regions, stubs, ecx=DOOR, areas=[area0, area1], near=[near]))

    # 0x00619D94: the closing state.
    slides = [(5.0, 0.0, 1.0), (1.0, 1.0, 0.0), (0.5, 0.0, 1.0), (1.0, 3.0, 0.0), (float("nan"), 0.0, 1.0), (0.0, 0.0, 0.0),
              (-0.0, 0.0, 0.0), (7.0, 0.0, 0.1), (0.3, 0.0, 0.1), (10.0, 0.0, 10.0), (3.0, 0.0, float("nan")),
              (1e-30, 0.0, 1e-30), (16777217.0, 0.0, 3.0)]
    for index, (slide, _, speed) in enumerate(slides):
        area = AREAS[index % len(AREAS)]
        stubs = [Stub(0x00807AC0, ret=area), sound_stub()]
        image = door_image(**{"ac": 3, "b0": slide, "b8": speed})
        vectors.append(run(read, 0x00619D94, 92, [(DOOR, image), region(read, 0x009C4BE0, 0x1E0)], stubs, ecx=DOOR, areas=[area]))

    # 0x00619DF0: the base constructor.
    for argument in (0, 0x12345678):
        vectors.append(run(read, 0x00619DF0, 66, [(DOOR, door_image())], [Stub(0x006132E4, args=1, regs=("ecx",), pop=4)],
                           ecx=DOOR, stack=[argument]))

    # 0x00619E34: the update, running the latch and state handlers for real.
    update_regions = lambda image, lobby, shut: with_globals(  # noqa: E731
        read, common_regions(read) + [(DOOR, image)], force_shut=shut, lobby=lobby)
    count = 0
    for paused in (1, 2, 0):
        for shut in (0, 1):
            for state in (0, 1, 2, 3, 4, 0xFFFFFFFF):
                for mode, flags in ((0, 0), (1, 0), (1, 1), (4, 1)):
                    if paused == 1 and (shut or state not in (0, 2) or mode):
                        continue
                    area = AREAS[count % len(AREAS)]
                    count += 1
                    image = door_image(**{"60": 0x1234ABCD, "ac": state, "b0": 0.25, "b4": 1.5, "b8": 0.5, "cc": mode, "d0": flags})
                    stubs = [Stub(0x004F7C84, ret=paused), Stub(0x007B52EC, args=2, regs=("ecx",), pop=8),
                             Stub(0x007B52C4, args=2, regs=("ecx",), pop=8), Stub(0x00816EEC, args=1, ret=1),
                             Stub(0x00807AC0, ret=[area, area ^ 1, area, area ^ 1]),
                             Stub(0x006134C8, args=1, regs=("ecx",), pop=4, ret=[1, 0, 1, 0]), sound_stub(),
                             Stub(0x008056B0, args=5, deref=[(0, 12)])]
                    # The door image holds the vtable at +0.
                    image = vtable + image[4:]
                    vectors.append(run(read, 0x00619E34, 191, update_regions(image, 0, shut), stubs, ecx=DOOR, paused=[paused],
                                       areas=[area, area ^ 1, area, area ^ 1], near=[1, 0, 1, 0], switch=[1]))

    # 0x0061A394 / 0x0061A7F4 are covered with their models below (they share this object).
    return vectors


def fixed_sound_vectors(read, entry, size, vtable):
    """The fixed-sound state overrides (0x0061A394 open state, 0x0061A7F4 closed state)."""
    vectors = []
    closed = entry == 0x0061A7F4
    for flags in (0, 1, 0x30, 0xFFFFFFFF):
        for near in ((1, 0, 2) if flags & 1 else (0,)):
            stubs = [Stub(0x006134C8, args=1, regs=("ecx",), pop=4, ret=near), Stub(0x007B52C4 if closed else 0x007B52EC, args=2,
                     regs=("ecx",), pop=8), sound_stub()]
            image = door_image(**{"ac": 9, "d0": flags})
            vectors.append(run(read, entry, size, [(DOOR, image)], stubs, ecx=DOOR, near=[near]))
    return vectors


def model_vectors(read, vtable, type_word, collider, textures, model, bml, archive_name, entries):
    """Vectors of one door model (destructors, render, release, constructor, loader)."""
    (deleting, destroy, render, release, construct, load) = entries
    vectors = []
    sizes = {deleting: 33, destroy: 102, render: 264, release: 74, construct: 245, load: 192}

    destroy_stubs = lambda: [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x006131F4, regs=("ecx",))]  # noqa: E731
    for flags in (0, 1, 2, 3):
        stubs = destroy_stubs() + [Stub(0x005C2F74, args=1)]
        vectors.append(run(read, deleting, sizes[deleting], [(DOOR, door_image())], stubs, ecx=DOOR, stack=[flags]))
    vectors.append(run(read, destroy, sizes[destroy], [(DOOR, door_image())], destroy_stubs(), ecx=DOOR))

    # The render.
    def node_image(model_word, child=0, sibling=0):
        image = bytearray(fill(0x40, 0x77))
        struct.pack_into("<I", image, 4, model_word)
        struct.pack_into("<3f", image, 8, 1.5, -2.5, 3.25)
        struct.pack_into("<I", image, 0x2C, child)
        struct.pack_into("<I", image, 0x30, sibling)
        return bytes(image)

    def render_stubs(draw, view):
        return [Stub(0x007BA468, args=2, regs=("ecx",), pop=8, ret=draw), Stub(0x00613244, args=1, regs=("ecx",), pop=4, ret=view),
                Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
                Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1), Stub(0x0082DA80), Stub(0x0082DBAC), Stub(0x0082DAB0),
                Stub(0x0083BD00, args=1, regs=("ecx", "edx"), pop=4)]

    render_cases = [(0, 1, 0, 0), (0, 1, 1, 0), (0x40, 1, 1, 0), (1, 0, 0, 0)]
    for draw in (0, 1, 7):
        render_cases.append((draw, 0, 0, 0))
    for flags in (0, 1, 0x30, 0x31):
        for state in (0, 1, 2, 3, 5):
            render_cases.append((flags, 1, 1, state))
    for flags, draw, view, state in [(c[0], c[1], c[2], c[3]) for c in render_cases]:
        image = door_image(**{"34": NODES[0], "38": bits(1.0), "60": 0xABCD4321, "ac": state, "b0": 3.5, "bc": MOTION,
                              "c0": 800.0, "c4": 30.0, "d0": flags})
        image = dword(vtable) + image[4:]
        nodes = [(NODES[0], node_image(0x40160000, NODES[1])), (NODES[1], node_image(0x40160100, 0, NODES[2])),
                 (NODES[2], node_image(0x40160200, 0, NODES[3])), (NODES[3], node_image(0x40160300))]
        image_globals = bytearray(0x40)
        struct.pack_into("<I", image_globals, textures - GLOBALS, PAIR)
        regions = [(DOOR, image), region(read, vtable, 0x60), (PAIR, dword(0x40170000) + dword(0x40170100)),
                   (GLOBALS, bytes(image_globals))] + nodes
        vectors.append(run(read, render, sizes[render], regions, render_stubs(draw, view), ecx=DOOR, draw=[draw], view=[view]))

    # The release.
    for textures_set in (True, False):
        for model_set in (True, False):
            image_globals = bytearray(0x40)
            struct.pack_into("<I", image_globals, textures - GLOBALS, HOLDER if textures_set else 0)
            struct.pack_into("<I", image_globals, model - GLOBALS, ARCHIVE if model_set else 0)
            stubs = [Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1), Stub(0x004066A8, args=1, regs=("ecx",), pop=4)]
            vectors.append(run(read, release, sizes[release], [(GLOBALS, bytes(image_globals)), (HOLDER, dword(0x40170000) + dword(0x40170200))],
                               stubs))

    # The constructor.
    def archive_image(root_pair, motion_pair):
        image = bytearray(fill(0x440, 0x33))
        struct.pack_into("<I", image, 0x42C, root_pair)
        struct.pack_into("<I", image, 0x430, motion_pair)
        return bytes(image)

    counts = [30, 1, 0, 61, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000, 7, 100]
    for index, count in enumerate(counts):
        pair_nodes = (NODE_TABLE, struct.pack("<4I", 0x11111111, 0x22222222, NODES[0], 0x44444444))
        pair_motion = (MOTION_TABLE, struct.pack("<4I", 0x11111111, MOTION, 0x33333333, 0x44444444))
        image_globals = bytearray(0x40)
        struct.pack_into("<I", image_globals, textures - GLOBALS, PAIR)
        struct.pack_into("<I", image_globals, model - GLOBALS, ARCHIVE)
        stubs = [Stub(0x006132E4, args=1, regs=("ecx",), pop=4), Stub(0x007BA33C, args=1, regs=("ecx",), pop=4),
                 Stub(0x007B9A88, args=2, regs=("ecx",), pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
                 Stub(0x0061C84C, regs=("ecx",))]
        regions = [(DOOR, door_image()), region(read, vtable, 0x60), region(read, type_word, 4), (GLOBALS, bytes(image_globals)),
                   (ARCHIVE, archive_image(NODE_TABLE, MOTION_TABLE)), pair_nodes, pair_motion,
                   (PAIR, dword(0x40170000) + dword(0x40170100)), (MOTION, struct.pack("<4I", 0x55555555, count, 0x66666666, 0x77777777))]
        vectors.append(run(read, construct, sizes[construct], regions, stubs, ecx=DOOR, stack=[0x1000 + index, 0x40180000 + index]))

    # The loader.
    root_pair = (NODE_TABLE, struct.pack("<4I", 0x11111111, 0x22222222, 0x33333333, 0xCAFE0000 + vtable))
    for new_holder in (HOLDER, 0x40131100):
        stubs = [Stub(0x008581C5, args=1, ret=[ARCHIVE, new_holder]), Stub(0x005B7A84, args=5, regs=("ecx",), pop=0x14),
                 Stub(0x008009DC, args=1, ret=0x40170900 + (vtable & 0xFFF))]
        image_globals = bytearray(0x40)
        struct.pack_into("<I", image_globals, textures - GLOBALS, 0x11223344)
        struct.pack_into("<I", image_globals, model - GLOBALS, 0x55667788)
        regions = [(GLOBALS, bytes(image_globals)), (ARCHIVE, archive_image(NODE_TABLE, MOTION_TABLE)), root_pair, (new_holder, fill(8, 0x99))]
        vectors.append(run(read, load, sizes[load], regions, stubs, new=[ARCHIVE, new_holder], list=[0x40170900 + (vtable & 0xFFF)]))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    write("00619AEC_field_door.json", base_vectors(read))
    door01 = model_vectors(read, 0xB26C40, 0x009C4FC0, 0x009C4FC4, 0x00A8EBA8, 0x00A8EBAC, 0x009C4FB0, 0x009308E4,
                           (0x00619EF4, 0x00619F18, 0x00619F80, 0x0061A088, 0x0061A150, 0x0061A248))
    write("00619EF4_door01.json", door01)
    door03 = model_vectors(read, 0xB26D40, 0x009C5010, 0x009C5014, 0x00A8EBB4, 0x00A8EBB8, 0x009C5000, 0x0093094C,
                           (0x0061A308, 0x0061A32C, 0x0061A3E0, 0x0061A4E8, 0x0061A5B0, 0x0061A6A8))
    door03 += fixed_sound_vectors(read, 0x0061A394, 75, 0xB26D40)
    write("0061A308_door03.json", door03)
    door04 = model_vectors(read, 0xB26E40, 0x009C5060, 0x009C5064, 0x00A8EBC0, 0x00A8EBC4, 0x009C5050, 0x009309CC,
                           (0x0061A768, 0x0061A78C, 0x0061A840, 0x0061A948, 0x0061AA10, 0x0061AB08))
    door04 += fixed_sound_vectors(read, 0x0061A7F4, 75, 0xB26E40)
    write("0061A768_door04.json", door04)
