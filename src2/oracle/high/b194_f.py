"""Batch 194, tag f: the two large switch-driven door map objects at 0x0061BED8..0x0061D2B4 (vtables 0xB27240 and 0xB27340)."""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

OBJ = 0x40200000
NAMES_REC = 0x40300000
NAMES_REC2 = 0x40308000
ARCH = 0x40400000
FILEREC = 0x40410000
MOTREC = 0x40420000
MOTION = 0x40430000
SRC1 = 0x40440000
BLOCK = 0x40500000
BLOCK2 = 0x40510000
TABLE = 0x40A00000
TABLE2 = 0x40A10000
TABLE_SIZE = 0x3000
NODES = 0x40B00000
MOTION_PTR = 0x40600000
GLOBALS = 0x00A8EBFC
GLOBALS_SIZE = 0x14
SWITCH_TABLE_PTR = 0x00AB02BC
PROFILE_FALLBACK = 0x00AAB1CC
ARCHIVE_NAME = 0x5A5A1234
FPU = {"fpcw": X87_DOUBLE}

CLASSES = [
    dict(tag="large_door06", wide=True, vtable=0xB27240, names=0xA8EBFC, archive=0xA8EC00, owner=0x9C5160, table=0x9C5164,
         descriptor=0x9C5150, text=0x930C64, max_flag=0xFC, clear=0xDC, display=0xE4,
         entries=dict(delete=0x61BED8, destroy=0x61BEFC, open=0x61BF64, close=0x61C008, update=0x61C0D4, sound=0x61C2DC, draw=0x61C374,
                      release=0x61C628, construct=0x61C6F0, refresh=0x61C84C, notify=0x61C8A4, load=0x61C8C4),
         sizes=dict(delete=33, destroy=102, open=161, close=203, update=520, sound=149, draw=690, release=74, construct=345,
                    refresh=87, notify=30, load=192)),
    dict(tag="large_door05", wide=False, vtable=0xB27340, names=0xA8EC08, archive=0xA8EC0C, owner=0x9C51B0, table=0x9C51B4,
         descriptor=0x9C51A0, text=0x930DA4, max_flag=0xFE, clear=0xD8, display=0xE0,
         entries=dict(delete=0x61C984, destroy=0x61C9A8, open=0x61CA10, close=0x61CAB4, update=0x61CB80, sound=0x61CD18, draw=0x61CDB4,
                      release=0x61CFE8, construct=0x61D0B0, load=0x61D1F4),
         sizes=dict(delete=33, destroy=102, open=162, close=203, update=405, sound=149, draw=563, release=74, construct=323, load=192)),
]


def blob(size, cells=(), seed=0xEE):
    """A recognizable region body with (offset, value[, size]) cells set (size 4 by default, or 2)."""
    data = bytearray(fill(size, seed))
    for cell in cells:
        offset, value = cell[0], cell[1]
        if len(cell) > 2 and cell[2] == 2:
            struct.pack_into("<H", data, offset, value & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def numbered(size, tag, cells=()):
    """A region whose dword k reads tag + k, with (offset, value) cells set."""
    data = bytearray(b"".join(dword(tag + k) for k in range(size // 4)))
    for offset, value in cells:
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def node(k):
    """The address of door part node k."""
    return NODES + 0x100 * k


# The part graph: the model (node 0) holds its group at +0x2C, the group (node 1) the two chains' heads at +0x2C and +0x30, and
# every chain node links to the next through +0x30. P0..P3 are nodes 2..5, Q0..Q3 are nodes 6..9.
MODEL, GROUP = node(0), node(1)
P = [node(2 + i) for i in range(4)]
Q = [node(6 + i) for i in range(4)]


def graph():
    """The regions of the model, its group and the two chains of parts."""
    regions = [(MODEL, numbered(0x40, 0x70000000, [(0x2C, GROUP)])),
               (GROUP, numbered(0x40, 0x71000000, [(0x2C, P[0]), (0x30, Q[0])]))]
    for chain, base in ((P, 0x72000000), (Q, 0x73000000)):
        for i, address in enumerate(chain):
            link = chain[i + 1] if i + 1 < len(chain) else 0
            regions.append((address, numbered(0x40, base + 0x100 * i, [(0x30, link)])))
    return regions


def world(c, read, obj=None, *, table_size=0x20, table2_size=0x20, names=NAMES_REC, archive=ARCH, count=31, zero_page=False, table_ptr=TABLE, fallback=0, name_rec=None,
          archive_data=False, nodes=False):
    """The memory every vector of a class starts from."""
    cells = [(c["names"] - GLOBALS, names), (c["archive"] - GLOBALS, archive)]
    regions = [
        (OBJ, obj if obj is not None else blob(0x100)),
        (GLOBALS, blob(GLOBALS_SIZE, cells, 0x5A)),
        (c["owner"], read(c["owner"], 4)),
        (SWITCH_TABLE_PTR, dword(table_ptr)),
        (PROFILE_FALLBACK, dword(fallback)),
        (TABLE, numbered(table_size, 0x60000000)),
        (TABLE2, numbered(table2_size, 0x61000000)),
        (NAMES_REC, name_rec or blob(0x10, [(0, 0xAAAA0001), (4, 0xAAAA0002)])),
        (NAMES_REC2, blob(0x10, [(0, 0xBBBB0001), (4, 0xBBBB0002)])),
        (BLOCK, blob(0x10, [(4, 5)])),
        (BLOCK2, blob(0x10, [(4, 9)])),
    ]
    if archive_data:
        regions += [(ARCH, blob(0x440, [(0x42C, FILEREC), (0x430, MOTREC)])), (FILEREC, blob(0x20, [(8, SRC1), (0xC, ARCHIVE_NAME)])),
                    (MOTREC, blob(0x10, [(4, MOTION)])), (MOTION, blob(0x10, [(4, count)])), (SRC1, numbered(0x80, 0x11110000))]
    if nodes:
        regions += graph()
    if zero_page:
        regions.append((0, blob(0x1000, [(0x42C, FILEREC)], 0)))
    return regions


def generate(read):
    """Write the two large door fixtures."""
    for c in CLASSES:
        vectors = door_vectors(c, read)
        write(f"{c['entries']['delete']:08X}_{c['tag']}.json", vectors)


def door_vectors(c, read):
    """Every function of one large door class."""
    e, s = c["entries"], c["sizes"]
    vectors = []
    clear, display = c["clear"], c["display"]

    # The deleting destructor and the destructor.
    free = Stub(0x5C2F74, args=1)
    unregister = Stub(0x7B4E84, args=1)
    release_colliders = Stub(0x7B9C8C, regs=("ecx",))
    base_dtor = Stub(0x619B10, regs=("ecx",))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, e["delete"], s["delete"], world(c, read), [free, unregister, release_colliders, base_dtor],
                                ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, e["destroy"], s["destroy"], world(c, read), [unregister, release_colliders, base_dtor],
                            ecx=OBJ, registers=dict(FPU)))

    # The open and close transitions: flag bit 0 at +0xD0, the proximity answer and every area.
    set_display = Stub(0x7B52C4, args=2, regs=("ecx",), pop=8)
    hide = Stub(0x7B52EC, args=2, regs=("ecx",), pop=8)
    sound = Stub(0x814298, args=4)
    areas = list(range(0, 18)) + [0x7FFFFFFF, 0x80000000, 0xFFFFFFFF]
    for flags, near, area in ([(0, 0, 3), (0, 1, 3), (1, 0, 3), (1, 2, 3), (1, 0xFFFFFFFF, 3), (0xFE, 1, 3), (0xFFFFFFFF, 1, 8), (3, 0, 8)]
                              + [(1, 1, a) for a in areas]):
        obj = blob(0x100, [(0xD0, flags), (0xAC, 0x77), (0x24, 0x66), (display, 0x55)])
        proximity = Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[near])
        vectors.append(scenario(read, e["open"], s["open"], world(c, read, obj),
                                [proximity, set_display, Stub(0x807AC0, ret=[area]), sound], ecx=OBJ, registers=dict(FPU),
                                near=near, area=area))
        proximity = Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[near])
        vectors.append(scenario(read, e["close"], s["close"], world(c, read, obj),
                                [proximity, hide, Stub(0x807AC0, ret=[area]), sound], ecx=OBJ, registers=dict(FPU),
                                near=near, area=area))
        vectors.append(scenario(read, e["close"], s["close"], world(c, read, obj),
                                [Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[0]), hide, Stub(0x807AC0, ret=[area]), sound],
                                ecx=OBJ, registers=dict(FPU), near=0, area=area))

    # The open sound.
    for flags in (0, 1, 2, 0xFFFFFFFF):
        for area in areas:
            if flags == 2 and area > 11:
                continue
            obj = blob(0x100, [(0xD0, flags)])
            vectors.append(scenario(read, e["sound"], s["sound"], world(c, read, obj), [Stub(0x807AC0, ret=[area]), sound],
                                    ecx=OBJ, registers=dict(FPU), area=area))

    # The switch update.
    flag_stub = lambda values: Stub(0x816EEC, args=1, ret=list(values))
    report = lambda **kw: Stub(0x7B5038, args=1, regs=("ecx",), pop=4, deref=[(0, 4)], **kw)
    switches = 3 if c["wide"] else 1
    results = [[1] * 4, [0] * 4, [1, 0, 1, 1], [1, 1, 0, 1], [1, 1, 1, 0], [0x101, 1, 1, 1], [2, 1, 1, 1], [1, 0x201, 1, 1],
               [0xFF, 1, 1, 1], [1, 0x100, 1, 1], [1, 1, 1, 0x1FF]]
    for state in (1, 2, 3, 0, 4, 0xFFFFFFFF, 0x80000000):
        for result in (results if state in (2, 3) else results[:1]):
            for flags in (0, 1):
                obj = blob(0x100, [(0xCC, state), (0xD0, flags), (0xC8, 0x1234ABCD), (0xD4, 0x00560078), (0xD8, 0xEEEE0090),
                                   (0x80, BLOCK), (clear, 0x33), (display, 0x44)])
                vectors.append(scenario(read, e["update"], s["update"], world(c, read, obj, table_size=0x40),
                                        [flag_stub(result), Stub(0x807AC0, ret=[8]), sound, report()],
                                        ecx=OBJ, registers=dict(FPU), flags=result, area=8))
    # State 3 with every switch set: the switch record reporting.
    all_set = [1] * 4
    for block, index in ((0, 0), (BLOCK, 5), (BLOCK, 0), (BLOCK, 0xB9F), (BLOCK, 0xBA0), (BLOCK, 0xFFFF), (BLOCK, 0x8000), (BLOCK, 0x7FFF),
                         (BLOCK, 1), (BLOCK2, 9)):
        for flags in (0, 1):
            obj = blob(0x100, [(0xCC, 3), (0xD0, flags), (0x80, block)])
            regions = world(c, read, obj, table_size=TABLE_SIZE if index == 0xB9F else 0x40)
            if block:
                regions = [r for r in regions if r[0] != block] + [(block, blob(0x10, [(0, 0x77770000), (4, index, 2)]))]
            vectors.append(scenario(read, e["update"], s["update"], regions,
                                    [flag_stub(all_set), Stub(0x807AC0, ret=[1]), sound, report()],
                                    ecx=OBJ, registers=dict(FPU), flags=all_set, area=1))
    # A report that replaces the block, its index or the table pointer while it runs: the original reads them again afterwards.
    for stores in ([(OBJ + 0x80, 0)], [(OBJ + 0x80, BLOCK2)], [(BLOCK + 4, 0x000A0007)], [(BLOCK + 4, 0x0000FFFF)],
                   [(BLOCK + 4, 0x0000BA00)], [(SWITCH_TABLE_PTR, TABLE2)], [(SWITCH_TABLE_PTR, TABLE2), (BLOCK + 4, 3)]):
        obj = blob(0x100, [(0xCC, 3), (0xD0, 0), (0x80, BLOCK)])
        vectors.append(scenario(read, e["update"], s["update"], world(c, read, obj, table_size=0x40, table2_size=0x40),
                                [flag_stub(all_set), Stub(0x807AC0, ret=[1]), sound, report(stores=stores)],
                                ecx=OBJ, registers=dict(FPU), flags=all_set, area=1,
                                stores=[[0x7B5038, a, v] for a, v in stores]))

    # The draw.
    check = lambda value: Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[value])
    in_view = lambda value: Stub(0x613244, args=1, regs=("ecx",), pop=4, ret=[value])
    drawing = [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x829CC8, regs=("ecx",)),
               Stub(0x83BD00, args=1, regs=("ecx", "edx"), pop=4), Stub(0x8321D8, args=1), Stub(0x82DBAC), Stub(0x82DAB0),
               Stub(0x82DA80)]
    base = [(0, c["vtable"]), (0x24, 0x40700000), (0x34, MODEL), (0x60, 0x1234), (0xBC, MOTION_PTR), (0xB0, 0x3FC00000),
            (0xB4, 0x41F00000), (0x38, 0x3F800000), (0x3C, 0x40000000), (0x40, 0x40400000), (0xC0, 0x11), (0xC4, 0x22)]
    for draw_check, view in ((0, 1), (5, 0), (0xFFFFFFFF, 0xFFFFFFFF), (0, 0)):
        obj = blob(0x100, base + [(0xAC, 1)])
        vectors.append(scenario(read, e["draw"], s["draw"], world(c, read, obj, nodes=True), [check(draw_check), in_view(view), flag_stub([1])] + drawing,
                                ecx=OBJ, registers=dict(FPU), draw=draw_check, view=view, flags=[1]))
    for state in (1, 3, 2, 4, 0xFFFFFFFF, 0x80000000):
        for frame_count in (0x41F00000, 0, 0x80000000, 0xBF800000, 0x7F800000, 0x7FC00000, 0x00000001, 0xC0A00000):
            if state != 2 and frame_count != 0x41F00000:
                continue
            obj = blob(0x100, [(o, v) for o, v in base if o != 0xB4] + [(0xB4, frame_count), (0xAC, state), (0xB0, 0xC0100000)])
            vectors.append(scenario(read, e["draw"], s["draw"], world(c, read, obj, nodes=True), [check(7), in_view(3), flag_stub([1])] + drawing,
                                    ecx=OBJ, registers=dict(FPU), draw=7, view=3, flags=[1]))
    parts_flags = [[0] * 4, [1] * 4, [0x100, 0x101, 0, 2], [0xFF, 0, 0, 0], [0, 0xFF, 0, 0], [0, 0, 0xFF, 0], [0, 0, 0, 0xFF],
                   [0, 1, 0, 1], [1, 0, 1, 0], [0x200, 0x300, 0x400, 0x500]]
    for result in parts_flags:
        for bit in (0, 1, 2):
            obj = blob(0x100, base + [(0xAC, 0), (0xD0, bit), (0xC8, 0x00010001), (0xD4, 0x00030002), (0xD8, 0xEEEE0004)])
            vectors.append(scenario(read, e["draw"], s["draw"], world(c, read, obj, nodes=True), [check(1), in_view(1), flag_stub(result)] + drawing,
                                    ecx=OBJ, registers=dict(FPU), draw=1, view=1, flags=result))

    # The resource teardown.
    release_block = Stub(0x857E98, args=1)
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    free_text = lambda **kw: Stub(0x800B5C, args=1, **kw)
    for names, archive in ((0, 0), (NAMES_REC, 0), (0, ARCH), (NAMES_REC, ARCH)):
        vectors.append(scenario(read, e["release"], s["release"], world(c, read, names=names, archive=archive),
                                [release_block, free_text(), delete_archive], registers=dict(FPU)))
    # A free that replaces or clears the names pointer while it runs (the original reads the global again afterwards).
    for value in (NAMES_REC2, 0):
        vectors.append(scenario(read, e["release"], s["release"], world(c, read, names=NAMES_REC, archive=ARCH),
                                [release_block, free_text(stores=[(c["names"], value)]), delete_archive], registers=dict(FPU),
                                stores=[[0x800B5C, c["names"], value]]))

    # The constructor (and, for the first door, the state refresh and the notification handler).
    base_ctor = Stub(0x619DF0, args=1, regs=("ecx",), pop=4)
    apply_spawn = Stub(0x7BA33C, args=1, regs=("ecx",), pop=4)
    init_colliders = Stub(0x7B9A88, args=2, regs=("ecx",), pop=8)
    update_colliders = Stub(0x7B999C, args=1)
    register = Stub(0x7B4F54, regs=("ecx",))
    construct_stubs = [base_ctor, apply_spawn, init_colliders, update_colliders, register]
    top = c["max_flag"]
    flag_values = [0, 1, 5, top - 1, top, top + 1, 0x100, 0x101, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE]
    for count, argument, spawn in ((31, 0x40800000, 0x40810000), (1, 5, 6), (0, 0, 0), (2, 1, 2), (61, 0x11, 0x22), (100, 3, 4),
                                   (0x7FFFFFFF, 7, 8), (0x80000000, 9, 10), (0xFFFFFFFF, 11, 12), (0x80000001, 13, 14),
                                   (7, 0xFFFFFFFF, 0xFFFFFFFF)):
        obj = blob(0x100, [(0x84, 3), (0x8C, 0xFFFFFFFF)])
        vectors.append(scenario(read, e["construct"], s["construct"], world(c, read, obj, count=count, archive_data=True), construct_stubs,
                                ecx=OBJ, stack=[argument, spawn], registers=dict(FPU)))
    for flag in flag_values:
        for profile, fallback in ((0, 0), (0xFFFFFFFF, 0), (0x80000000, 5), (0x7FFFFFFF, 0), (0xFFFFFFFF, 0xFFFFFFFF)):
            obj = blob(0x100, [(0x84, flag), (0x8C, profile)])
            vectors.append(scenario(read, e["construct"], s["construct"], world(c, read, obj, fallback=fallback, archive_data=True), construct_stubs,
                                    ecx=OBJ, stack=[0x40800000, 0x40810000], registers=dict(FPU)))
    if "refresh" in e:
        for flag in flag_values + [0x100, 0xFF, 0x102, 0xFFFF]:
            for profile, fallback in ((0, 0), (0xFFFFFFFF, 0), (0x80000000, 5), (0x7FFFFFFF, 0), (0xFFFFFFFF, 0xFFFFFFFF), (1, 0)):
                obj = blob(0x100, [(0x84, flag), (0x8C, profile), (0xC8, 0xDEADBEEF), (0xCC, 0xCAFEBABE)])
                vectors.append(scenario(read, e["refresh"], s["refresh"], world(c, read, obj, fallback=fallback), [],
                                        ecx=OBJ, registers=dict(FPU)))
        record = 0x40C00000
        for word, flags in ((1, 0), (1, 1), (0, 0), (2, 0), (0xFFFF, 0), (0x8001, 0), (0x10001, 0), (0x00010000, 0), (0x0001FFFF, 1)):
            obj = blob(0x100, [(0xD0, flags)])
            regions = world(c, read, obj) + [(record, dword(word) + bytes(12))]
            vectors.append(scenario(read, e["notify"], s["notify"], regions, [], ecx=OBJ, stack=[record, 0x99], registers=dict(FPU)))

    # The loader.
    alloc = lambda *values: Stub(0x8581C5, args=1, ret=list(values))
    construct_archive = Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14)
    duplicate = lambda *values: Stub(0x8009DC, args=1, ret=list(values))
    for allocations, zero_page in (((ARCH, NAMES_REC2), False), ((0, NAMES_REC2), True), ((ARCH, 0), True), ((0, 0), True)):
        regions = world(c, read, names=0x11112222, archive=0x33334444, zero_page=zero_page, archive_data=True)
        vectors.append(scenario(read, e["load"], s["load"], regions, [alloc(*allocations), construct_archive, duplicate(0x40900000)],
                                registers=dict(FPU), allocations=list(allocations)))
    return vectors
