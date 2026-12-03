"""Batch 238, tag cw: 0x00679ED8..0x0067ABF8, the Episode 4 stalactite, sea lily, kogomi and player name show objects.

Callees outside the range are logging stubs (the base constructors and destructors, the archive tables, the collider and matrix calls, the camera and text draws).
The in-range functions run for real in the fixtures. Every stub's return list is kept in the vector under "rets" for the replay, and the three dwords the floor snap
rewrites in its stack vector are kept under "snap". The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NEG_INF = 0xFF800000
OBJ = 0x40200000
REC = 0x40210000
ARCH = 0x40220000
MOTION = 0x40230000
MODEL = 0x40240000
TEXTURES = 0x40250000
COLLIDER = 0x40260000
CHILD = 0x40270000
HANDLE = 0x40280000
PARENT = 0x40290000
SPARE = 0x402A0000

IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def image(address, size):
    """A region holding bytes of the image (a vtable or a constant table)."""
    return (address, IMAGE["read"](address, size))


def stubs(rets, snap):
    """Every callee outside the range; rets maps the ident to its return list, snap is what the floor snap writes into its vector."""

    def ret(ident):
        return rets.get(ident, [0])

    cam = [((0, None, 0x14), 4), ((0, None, 0x1C), 0x18)]
    return [Stub(0x005CABA4, args=1, ret=ret(0x005CABA4)), Stub(0x008581C5, args=1, ret=ret(0x008581C5)),
            Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x005C2F74, args=1),
            Stub(0x006131F4, regs=("ecx",)), Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x00770748, regs=("ecx",), args=1, pop=4),
            Stub(0x007BA1F0, regs=("ecx",)), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=ret(0x007BA468)),
            Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8610)), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8624)),
            Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=ret(0x005B8638)),
            Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",)),
            Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8),
            Stub(0x008113BC, args=1), Stub(0x00679B70, regs=("ecx",)),
            Stub(0x007B4C58, regs=("ecx",), args=2, pop=8, deref=[(0, 12)], fills=[(0, snap)]),
            Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x007127B0, regs=("ecx",)), Stub(0x008587A5, ret=ret(0x008587A5)),
            Stub(0x004D3250), Stub(0x0068D5A8, args=1, ret=ret(0x0068D5A8)), Stub(0x004D31F4, args=1), Stub(0x004D3374, args=1, deref=cam),
            Stub(0x0067ABF8, regs=("ecx",), args=1, pop=4),
            Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082FA0C, regs=("ecx",), args=3, pop=12),
            Stub(0x0083046C, args=3), Stub(0x008304E0, args=4), Stub(0x00451EE4, args=4), Stub(0x007A93D8), Stub(0x007A9318),
            Stub(0x007AC344, args=1, ret=ret(0x007AC344)), Stub(0x007AC150, args=5)]


def run(entry, size, regions, rets=None, ecx=OBJ, edx=0, stack=(), snap=(0, 0, 0)):
    """One scenario; every stub's return list and the snap dwords are kept for the replay."""
    rets = rets or {}
    extra = {"rets": {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in rets.items()}, "snap": [fb(v) for v in snap]}
    return scenario(IMAGE["read"], entry, size, regions, stubs(rets, struct.pack("<3I", *extra["snap"])), ecx=ecx, edx=edx, stack=stack,
                    registers=dict(FPU), **extra)


def obj_region(cells, size=0x400):
    """The object."""
    return (OBJ, blob(size, cells))


def dword_region(address, value):
    """A single global."""
    return (address, dword(fb(value)))


def destructor_vectors(base, vtable, delete_entry, destroy_entry, extra=(), destroy_size=0):
    """The deleting destructor with every flag word and the destructor itself."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001, 0xFFFFFFFE):
        vectors.append(run(delete_entry, 33, [obj_region({0: 0xDEADBEEF})] + list(extra), stack=[flags]))
    vectors.append(run(destroy_entry, destroy_size, [obj_region({0: 0xDEADBEEF})] + list(extra)))
    return vectors


def release_vectors(entry, archive_global):
    """The archive release: nothing held, then a held archive."""
    return [run(entry, 30, [dword_region(archive_global, 0)]), run(entry, 30, [dword_region(archive_global, ARCH)]),
            run(entry, 30, [dword_region(archive_global, 0xFFFFFFFF)])]


def loader_vectors(entry, archive_global):
    """The loader: the allocation failing and working, over a held global."""
    vectors = []
    for allocated in (0, ARCH, 0x40300000):
        for before in (0, 0x55555555):
            vectors.append(run(entry, 131, [dword_region(archive_global, before)], {0x008581C5: [allocated]}))
    return vectors


# 0x00679ED8..0x0067A0FC: the stalactite.

ST_VTABLE = 0xB37C00
ST_GLOBALS = 0xA8FFC0
ST_ARCHIVE = 0xA8FFD0
ST_DESCRIPTOR = 0x9C9FB4
ST_PARENT = 0xACA354


def st_globals(archive=ARCH, defaults=(0, 0, 0)):
    """The stalactite globals: the defaults at 0xA8FFC4, the archive at 0xA8FFD0."""
    return (ST_GLOBALS, blob(0x20, {4: defaults[0], 8: defaults[1], 0xC: defaults[2], 0x10: archive}, seed=0x5A))


def st_object(position=(100.0, 50.0, -25.0), word8=0x0000, state=0x7777, extra=None):
    """A stalactite object; the position at +0x38."""
    cells = {0: 0xDEADBEEF, 8: ("h", word8), 0x32E: ("h", state), 0x33C: 0x1234, 0x340: 0x5678, 0x38: position[0], 0x3C: position[1], 0x40: position[2]}
    cells.update(extra or {})
    return obj_region(cells)


def st_ctor_regions(position=(100.0, 50.0, -25.0), archive=ARCH):
    """The regions the stalactite constructor reads and writes."""
    return [st_object(position), image(ST_VTABLE, 0x40), dword_region(ST_DESCRIPTOR, 0x00A8FFD4), st_globals(archive)]


STATE_RETS = {0x005B8610: [MODEL], 0x005B8624: [TEXTURES]}


def stalactite_vectors():
    """The stalactite functions."""
    vectors = []
    for word in (1, 0, 2, 0xFFFF, 0x10001, 0x8001, 0x0100):
        for flag in (0, 1, 0x80000000):
            vectors.append(run(0x00679ED8, 27, [st_object(word8=0xFFFE), (REC, blob(0x10, {0: ("h", word)}))], ecx=OBJ, stack=[REC, flag]))
    for flag in (0, 1, 0xFFFFFFFF, 2):
        for word8 in (0x0000, 0xFFFE, 0x8000, 0x0001, 0xFFFF):
            vectors.append(run(0x00679EF4, 66, [st_object(word8=word8)], stack=[flag]))
    vectors += release_vectors(0x00679F38, ST_ARCHIVE)
    for allocated in (0, OBJ):
        for position, snap in (((100.0, 50.0, -25.0), (100.0, 49.0, -25.0)), ((1.0, 0.0, 2.0), (1.0, 0.0, 2.0))):
            regions = st_ctor_regions(position) + [dword_region(ST_PARENT, PARENT)]
            vectors.append(run(0x00679F58, 0x7B, regions, {0x005CABA4: [allocated], **STATE_RETS}, ecx=0, stack=[REC], snap=snap))
    for position, snap in (((100.0, 50.0, -25.0), (90.0, 12.5, 0.0)), ((0.0, 0.0, 0.0), (0.0, 0.0, 0.0)), ((1.0e30, 1.0e30, 1.0), (0.0, -1.0e30, 1.0)),
                           ((-3.5, -3.5, -3.5), (7.0, -3.5, 7.0)), ((0.1, 0.1, 0.1), (0.3, 0.2, 0.3)), ((1.0, NAN, 1.0), (1.0, 5.0, 1.0)),
                           ((1.0, 5.0, 1.0), (1.0, NAN, 1.0)), ((1.0, INF, 1.0), (1.0, INF, 1.0)), ((1.0, 3.0e38, 1.0), (1.0, -3.0e38, 1.0)),
                           ((1.0, 1.0e-45, 1.0), (1.0, 0.0, 1.0)), ((1.0, 16777217.0, 1.0), (1.0, 0.0001, 1.0))):
        for parent in (PARENT, 0, 0xFFFFFFFF):
            vectors.append(run(0x00679FD4, 222, st_ctor_regions(position), STATE_RETS, stack=[parent, REC], snap=snap))
    for archive in (ARCH, 0x40300000):
        vectors.append(run(0x0067A0B4, 37, [st_object(), st_globals(archive)], {0x005B8610: [MODEL], 0x005B8624: [TEXTURES]}))
        vectors.append(run(0x0067A0B4, 37, [st_object(), st_globals(archive)], {0x005B8610: [0], 0x005B8624: [0xFFFFFFFF]}))
    for defaults in ((0, 0, 0), (0x11111111, 0x22222222, 0x33333333), (0xFFFFFFFF, 0, 0xFFFFFFFF)):
        vectors.append(run(0x0067A0DC, 31, [st_globals(0x77777777, defaults)]))
    vectors += loader_vectors(0x0067A0FC, ST_ARCHIVE)
    return vectors


# 0x0067A180..0x0067A3B0: the sea lily.

SL_VTABLE = 0xB37E00
SL_ARCHIVE = 0xA8FFDC
SL_DESCRIPTOR = 0x9CA004
SL_PARENT = 0xACA34C
SL_TABLE = (0x93B790, 0xC)


def sl_ctor_regions(frames=30, archive=ARCH):
    """The regions the sea lily constructor reads and writes."""
    return [obj_region({0: 0xDEADBEEF, 0xB0: 0x1111, 0xB4: 0x2222, 0xB8: 0x3333, 0xBC: 0x4444}), image(SL_VTABLE, 0x40), dword_region(SL_DESCRIPTOR, 0x00A8FFE0),
            dword_region(SL_ARCHIVE, archive), (MOTION, blob(0x20, {4: frames}, seed=0x77)), image(*SL_TABLE)]


def draw_range_object(vtable, cells):
    """An object whose vtable (slot 9 at +0x24) is the real one."""
    values = {0: vtable, 0x24: TEXTURES, 0x34: MODEL, 0xBC: MOTION, 0xB0: 0x40800000, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25}
    values.update(cells)
    return obj_region(values)


def sea_lily_vectors():
    """The sea lily functions."""
    vectors = destructor_vectors(OBJ, SL_VTABLE, 0x0067A180, 0x0067A1A4, destroy_size=77)
    for check in (0, 1, 0x80000000, 0xFFFFFFFF):
        vectors.append(run(0x0067A1F4, 77, [draw_range_object(SL_VTABLE, {}), image(SL_VTABLE, 0x40)], {0x007BA468: [check]}))
    vectors += release_vectors(0x0067A244, SL_ARCHIVE)
    for allocated in (0, OBJ):
        regions = sl_ctor_regions() + [dword_region(SL_PARENT, PARENT)]
        vectors.append(run(0x0067A264, 0x7B, regions, {0x005CABA4: [allocated], 0x005B8610: [MODEL], 0x005B8624: [TEXTURES], 0x005B8638: [MOTION]}, ecx=0, stack=[REC]))
    for frames in (0, 1, 2, 30, 31, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x12345678, 0xC0000000, 0x00FFFFFF):
        for parent in (PARENT, 0xFFFFFFFF):
            vectors.append(run(0x0067A2E0, 206, sl_ctor_regions(frames), {0x005B8610: [MODEL], 0x005B8624: [TEXTURES], 0x005B8638: [MOTION]}, stack=[parent, REC]))
    vectors.append(run(0x0067A2E0, 206, sl_ctor_regions(30), {0x005B8610: [0], 0x005B8624: [0], 0x005B8638: [MOTION]}, stack=[0, 0]))
    vectors += loader_vectors(0x0067A3B0, SL_ARCHIVE)
    return vectors


# 0x0067A434..0x0067A6D8: the kogomi.

KG_VTABLE = 0xB37ED0
KG_ARCHIVE = 0xA8FFE4
KG_DESCRIPTOR = 0x9CA02C
KG_PARENT = 0xACA354
KG_TABLE = (0x93B7F0, 0x10)


def kg_ctor_regions(frames=30, scale=2.0, collider_value=1.5, archive=ARCH):
    """The regions the kogomi constructor reads and writes."""
    return [obj_region({0: 0xDEADBEEF, 0x68: scale, 0xA4: COLLIDER, 0xB0: 0x1111, 0xB4: 0x2222, 0xBC: 0x4444}), image(KG_VTABLE, 0x40),
            dword_region(KG_DESCRIPTOR, 0x00A8FFE8), dword_region(KG_ARCHIVE, archive), (MOTION, blob(0x20, {4: frames}, seed=0x77)), image(*KG_TABLE),
            (COLLIDER, blob(0x20, {0xC: collider_value}, seed=0x66))]


def kogomi_vectors():
    """The kogomi functions."""
    vectors = destructor_vectors(OBJ, KG_VTABLE, 0x0067A434, 0x0067A458, destroy_size=102)
    for check in (0, 1, 0x80000000):
        cells = {0x60: 0x4000, 0x68: 2.0, 0x6C: 3.0}
        vectors.append(run(0x0067A4C0, 104, [draw_range_object(KG_VTABLE, cells), image(KG_VTABLE, 0x40)], {0x007BA468: [check]}))
    vectors += release_vectors(0x0067A528, KG_ARCHIVE)
    for allocated in (0, OBJ):
        regions = kg_ctor_regions() + [dword_region(KG_PARENT, PARENT)]
        vectors.append(run(0x0067A548, 0x7B, regions, {0x005CABA4: [allocated], 0x005B8610: [MODEL], 0x005B8624: [TEXTURES], 0x005B8638: [MOTION], 0x008587A5: [77]},
                           ecx=0, stack=[REC]))
    for frames in (0, 1, 30, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x40000000):
        for random in (0, 1, 0x7FFF, 0x4000, 0xFFFFFFFF, 0x80000000, 12345):
            if frames not in (30, 0x80000000) and random not in (0, 0x7FFF, 12345):
                continue
            vectors.append(run(0x0067A5C4, 273, kg_ctor_regions(frames), {0x005B8610: [MODEL], 0x005B8624: [TEXTURES], 0x005B8638: [MOTION], 0x008587A5: [random]},
                               stack=[PARENT, REC]))
    for scale, value in ((2.0, 1.5), (0.0, 1.5), (-1.0, 1.0e30), (NAN, 2.0), (3.0, NAN), (INF, 0.0), (0.1, 0.3), (1.0e30, 1.0e30), (1.0e-30, 1.0e-30)):
        vectors.append(run(0x0067A5C4, 273, kg_ctor_regions(30, scale, value), {0x005B8610: [MODEL], 0x005B8624: [TEXTURES], 0x005B8638: [MOTION], 0x008587A5: [999]},
                           stack=[PARENT, REC]))
    vectors.append(run(0x0067A5C4, 273, kg_ctor_regions(30), {0x005B8610: [0], 0x005B8624: [0], 0x005B8638: [0], 0x008587A5: [999]}, stack=[0, 0]))
    vectors += loader_vectors(0x0067A6D8, KG_ARCHIVE)
    return vectors


# 0x0067A75C..0x0067AB80: the player name show.

PN_ARCHIVE = 0xA90018
PN_BSS = 0xA8FFEC
PN_TABLES = [(0x93B880, 4), (0x93B8A8, 0x18), (0x9CA53C, 0x28)]
SLOT = 0xA8
VECS = 0x402B0000


def pn_bss(flags=0, camera=(1.0, 2.0, 3.0), position=(0xAAAAAAAA, 0xBBBBBBBB, 0xCCCCCCCC), offset=10.0):
    """The bss cells the draw and update use: the flag byte at 0xA8FFEC, the camera at 0xA8FFF0, the show position at 0xA8FFFC and the offset at 0xA90008."""
    return (PN_BSS, blob(0x20, {0: ("b", flags), 4: camera[0], 8: camera[1], 0xC: camera[2], 0x10: position[0], 0x14: position[1], 0x18: position[2], 0x1C: offset},
                         seed=0x33))


def pn_slot(index, live, ident=0x0003, text=0x0041, extra=None):
    """The cells of one 0x38-byte slot at +0xA8; a live slot has a nonzero first dword."""
    base = SLOT + 0x38 * index
    cells = {base: 1 if live else 0, base + 4: ("h", ident), base + 6: ("h", text), base + 8: ("h", 0), base + 0x28: VECS + 0x10 * index, base + 0x2C: 0x2000, base + 0x30: 1.5,
             base + 0x34: 0x4321}
    cells.update(extra or {})
    return cells


def pn_object(count, slots=(), state=0, frame=-0.3, frames=0, word8=0, child=0, handle=0, vtable=0xDEADBEEF):
    """The player name show object: the live flags of the slots as a tuple of booleans."""
    cells = {0: vtable, 8: ("h", word8), 0x188: count, 0x18C: frames, 0x190: frame, 0x194: handle, 0x198: child, 0xA4: state, 0x90: MODEL, 0x94: TEXTURES, 0x98: MOTION}
    for index, live in enumerate(slots):
        cells.update(pn_slot(index, live, ident=0x10 + index, text=0x41 + index))
    return obj_region(cells, 0x1A0)


def pn_vectors():
    """The four translation vectors the slots point at."""
    return (VECS, b"".join(struct.pack("<3f", 1.5 + index, -2.0 * index, 0.25) + bytes(4) for index in range(4)))


def player_name_show_vectors():
    """The player name show functions."""
    vectors = []
    for flags in (0, 1, 2, 3, 0x80000001):
        for child, handle in ((0, 0), (CHILD, HANDLE), (CHILD, 0), (0, HANDLE)):
            vectors.append(run(0x0067A75C, 33, [pn_object(0, child=child, handle=handle), (CHILD, blob(0x10, {8: ("h", 0x8000)}))], stack=[flags]))
    for word in (0x0000, 0xFFFE, 0x8000, 0x0001):
        for child, handle in ((0, 0), (CHILD, HANDLE), (CHILD, 0), (0, HANDLE)):
            vectors.append(run(0x0067A780, 133, [pn_object(0, child=child, handle=handle), (CHILD, blob(0x10, {8: ("h", word)}))]))
    for handle in (0, HANDLE, 0xFFFFFFFF):
        vectors.append(run(0x0067A808, 32, [pn_object(0, handle=handle)]))
    vectors += release_vectors(0x0067AB60, PN_ARCHIVE)
    for allocated in (0, OBJ):
        vectors.append(run(0x0067AB80, 117, [pn_object(0)], {0x005CABA4: [allocated]}, ecx=0, stack=[REC]))
    # update: the slot clearing
    for count in (0, 1, 2, 3, 4, 0x80000000, 0xFFFFFFFF):
        for live in ((False,) * 4, (True,) * 4, (True, False, True, False), (False, True, False, True)):
            lives = {0: [1], 1: [1, 0], 2: [0, 1, 1], 3: [1, 1, 0, 0], 4: [0, 1, 0, 1]}
            vectors.append(run(0x0067A828, 328, [pn_object(count, live, state=2, frames=3), pn_bss(), *PN_TABLES], {0x0068D5A8: lives.get(count, [1, 0, 1, 0])}))
    # update: the state machine
    for state in (0, 1, 2, 3, 0xFFFFFFFF):
        vectors.append(run(0x0067A828, 328, [pn_object(0, state=state, frames=0x1C0), pn_bss(camera=(0x11111111, 0x22222222, 0x33333333)), *PN_TABLES]))
    for frame in (-0.3, 0.0, 16.0, 16.6, 16.69, 16.7, 16.8, 17.0, 17.3, 100.0, NAN, INF, NEG_INF, 0x80000000, 16.700000762939453):
        vectors.append(run(0x0067A828, 328, [pn_object(0, state=2, frame=frame, frames=5), pn_bss(), *PN_TABLES]))
    for frames in (0, 0x1BF, 0x1C0, 0x1C1, 0x1C2, 0x1C3, 0x7FFFFFFF, 0xFFFFFFFF, 0x80000000):
        for word8 in (0, 0xFFFE):
            vectors.append(run(0x0067A828, 328, [pn_object(0, state=7, frames=frames, word8=word8, frame=5.0), pn_bss(), *PN_TABLES]))
    # draw
    tables = list(PN_TABLES)
    for flags in (0, 1, 2, 3, 0xFC, 0xFD, 0xFE, 0xFF):
        for count in (0, 1, 2):
            vectors.append(run(0x0067A970, 496, [pn_object(count, (True, True, True, True), frame=2.5), pn_bss(flags), pn_vectors(), *tables],
                               {0x007AC344: [40, 6, 0x7FFF]}))
    for widths in ([0], [1], [2], [3], [100], [0xFFFFFFFE], [0xFFFFFFFF], [0x80000000], [0x80000001], [0x7FFFFFFF], [0x12345678]):
        vectors.append(run(0x0067A970, 496, [pn_object(4, (True, True, True, True), frame=1.5), pn_bss(0), pn_vectors(), *tables], {0x007AC344: widths}))
    for live in ((False,) * 4, (True, False, True, False), (False, True, False, True), (True, True, True, True)):
        for count in (4, 3, 0x80000000, 0xFFFFFFFF):
            vectors.append(run(0x0067A970, 496, [pn_object(count, live, frame=NAN), pn_bss(2, camera=(NAN, INF, 1.0), offset=NAN), pn_vectors(), *tables], {0x007AC344: [20, 30, 41, 52]}))
    for camera, offset in (((1.0, 2.0, 3.0), 10.0), ((0.0, 0.0, 0.0), 0.0), ((-5.5, 7.25, 1.0e30), 1.0e30), ((1.0, 2.0, 0.1), 0.2), ((9.0, 8.0, NAN), 1.0)):
        vectors.append(run(0x0067A970, 496, [pn_object(2, (True, True), frame=0.5), pn_bss(0, camera, offset=offset), pn_vectors(), *tables], {0x007AC344: [64, 21]}))
    return vectors


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00679ED8_ep4_stalactite.json", stalactite_vectors())
    write("0067A180_ep4_sea_lily.json", sea_lily_vectors())
    write("0067A434_ep4_kogomi.json", kogomi_vectors())
    write("0067A75C_ep4_player_name_show.json", player_name_show_vectors())
