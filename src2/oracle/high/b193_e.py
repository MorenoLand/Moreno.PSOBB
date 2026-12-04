"""Batch 193, tag e: the three forest door map objects (fs_obj_door07_m_01 .. _03) at 0x0061ABC8..0x0061BED8."""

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
SRC2 = 0x40450000
SRC3 = 0x40460000
MODELS = 0x40500000
MODEL_BLOCK = 0x40510000
GLOBALS = 0x00A8EBCC
GLOBALS_SIZE = 0x30
ARCHIVE_NAME = 0x5A5A1234
FPU = {"fpcw": X87_DOUBLE}

# Per class: the vtable, the three globals, the owner slot, the collider table, the loader's texture names and the addresses.
CLASSES = [
    dict(tag="forest_door1", vtable=0xB26F40, names=0xA8EBCC, archive=0xA8EBD0, models=0xA8EBD4, owner=0x9C5090,
         table=0x9C5094, texts=(0x930A10,), two=False,
         entries=dict(delete=0x61ABC8, destroy=0x61ABEC, show=0x61AC54, hide=0x61ACB8, draw=0x61AD44, release=0x61ADF0,
                      construct=0x61AED0, load=0x61AFC4),
         sizes=dict(delete=33, destroy=102, show=97, hide=139, draw=171, release=100, construct=244, load=594)),
    dict(tag="forest_door2", vtable=0xB27040, names=0xA8EBDC, archive=0xA8EBE0, models=0xA8EBE4, owner=0x9C50C0,
         table=0x9C50C4, texts=(0x930A58, 0x930A74), two=True,
         entries=dict(delete=0x61B218, destroy=0x61B23C, show=0x61B2A4, hide=0x61B308, draw=0x61B394, release=0x61B440,
                      construct=0x61B530, load=0x61B624),
         sizes=dict(delete=33, destroy=102, show=97, hide=139, draw=171, release=114, construct=244, load=595)),
    dict(tag="forest_door3", vtable=0xB27140, names=0xA8EBEC, archive=0xA8EBF0, models=0xA8EBF4, owner=0x9C5110,
         table=0x9C5114, texts=(0x930AFC, 0x930B18), two=True,
         entries=dict(delete=0x61B878, destroy=0x61B89C, show=0x61B904, hide=0x61B968, draw=0x61B9F4, release=0x61BAA0,
                      construct=0x61BB90, load=0x61BC84),
         sizes=dict(delete=33, destroy=102, show=97, hide=139, draw=171, release=114, construct=244, load=595)),
]


def blob(size, cells=(), seed=0xEE):
    """A recognizable region body with (offset, value) dword cells set."""
    data = bytearray(fill(size, seed))
    for offset, value in cells:
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def numbered(size, tag, cells=()):
    """A region whose dword k reads tag + k, with (offset, value) cells set."""
    data = bytearray(b"".join(dword(tag + k) for k in range(size // 4)))
    for offset, value in cells:
        struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def world(c, read, obj=None, *, names=NAMES_REC, archive=ARCH, models=MODELS, count=31, zero_page=False, name_rec=None):
    """The memory every vector of a class starts from."""
    cells = [(c["names"] - GLOBALS, names), (c["archive"] - GLOBALS, archive), (c["models"] - GLOBALS, models)]
    regions = [
        (OBJ, obj if obj is not None else blob(0x100)),
        (GLOBALS, blob(GLOBALS_SIZE, cells, 0x5A)),
        (c["owner"], read(c["owner"], 4)),
        (NAMES_REC, name_rec or blob(0x10, [(0, 0xAAAA0001), (4, 0xAAAA0002)])),
        (NAMES_REC2, blob(0x10, [(0, 0xBBBB0001), (4, 0xBBBB0002)])),
        (ARCH, blob(0x440, [(0x42C, FILEREC), (0x430, MOTREC)])),
        (FILEREC, blob(0x20, [(8, SRC1), (0xC, ARCHIVE_NAME)])),
        (MOTREC, blob(0x10, [(4, MOTION)])),
        (MOTION, blob(0x10, [(4, count)])),
        (SRC1, numbered(0x80, 0x11110000, [(0x2C, SRC2)])),
        (SRC2, numbered(0x80, 0x22220000, [(0x30, SRC3)])),
        (SRC3, numbered(0x80, 0x33330000)),
        (MODELS, blob(0xA8)),
        (MODEL_BLOCK, blob(0xA8, seed=0xCD)),
    ]
    if zero_page:
        regions.append((0, blob(0x1000, [(0x42C, FILEREC)], 0)))
    return regions


def generate(read):
    """Write the three forest door fixtures."""
    for c in CLASSES:
        vectors = door_vectors(c, read)
        write(f"{c['entries']['delete']:08X}_{c['tag']}.json", vectors)


def door_vectors(c, read):
    """Every function of one forest door class."""
    e, s = c["entries"], c["sizes"]
    vectors = []
    free = Stub(0x5C2F74, args=1)
    unregister = Stub(0x7B4E84, args=1)
    release_colliders = Stub(0x7B9C8C, regs=("ecx",))
    base_dtor = Stub(0x619B10, regs=("ecx",))

    # The deleting destructor and the destructor.
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, e["delete"], s["delete"], world(c, read), [free, unregister, release_colliders, base_dtor],
                                ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, e["destroy"], s["destroy"], world(c, read), [unregister, release_colliders, base_dtor],
                            ecx=OBJ, registers=dict(FPU)))

    # The show / hide slots: flag bit 0 at +0xD0, the proximity check's answer.
    set_display = Stub(0x7B52C4, args=2, regs=("ecx",), pop=8)
    hide = Stub(0x7B52EC, args=2, regs=("ecx",), pop=8)
    sound = Stub(0x814298, args=4)
    for flags, near in ((0, 0), (0, 1), (1, 1), (1, 0), (1, 2), (1, 0xFFFFFFFF), (0xFE, 1), (0xFFFFFFFF, 1), (3, 0)):
        obj = blob(0x100, [(0xD0, flags), (0xAC, 0x77), (0x24, 0x66)])
        proximity = Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[near])
        vectors.append(scenario(read, e["show"], s["show"], world(c, read, obj), [proximity, set_display, sound],
                                ecx=OBJ, registers=dict(FPU), near=near))
        proximity = Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[near])
        vectors.append(scenario(read, e["hide"], s["hide"], world(c, read, obj), [proximity, hide, sound],
                                ecx=OBJ, registers=dict(FPU), near=near))

    # The draw: the draw check, the view check, then the posed or the plain models.
    check = lambda value: Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[value])
    in_view = lambda value: Stub(0x613244, args=1, regs=("ecx",), pop=4, ret=[value])
    drawing = [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
               Stub(0x829CC8, regs=("ecx",)), Stub(0x83BD00, args=1, regs=("ecx", "edx"), pop=4),
               Stub(0x831758, regs=("ecx",)), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82DA80)]
    motion = 0x40600000
    for draw_check, view, motion_ptr, frame in (
            (0, 1, motion, 0x3FC00000), (5, 0, motion, 0x3FC00000), (5, 7, 0, 0x3FC00000), (5, 7, 0, 0),
            (5, 7, motion, 0), (5, 7, motion, 0x80000000), (5, 7, motion, 0x3FC00000), (5, 7, motion, 0xC0100000),
            (5, 7, motion, 0x7FC00000), (5, 7, motion, 0x00000001), (0xFFFFFFFF, 0xFFFFFFFF, motion, 0x7F800000)):
        obj = blob(0x100, [(0, c["vtable"]), (0x24, 0x40700000), (0x34, 0x40710000), (0x60, 0x1234), (0xBC, motion_ptr), (0xB0, frame),
                           (0x38, 0x3F800000), (0x3C, 0x40000000), (0x40, 0x40400000)])
        vectors.append(scenario(read, e["draw"], s["draw"], world(c, read, obj), [check(draw_check), in_view(view)] + drawing,
                                ecx=OBJ, registers=dict(FPU), draw=draw_check, view=view))

    # The resource teardown.
    release_block = Stub(0x857E98, args=1)
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    free_text = lambda **kw: Stub(0x800B5C, args=1, **kw)
    cases = [(0, 0, 0), (MODELS, 0, 0), (0, NAMES_REC, 0), (0, 0, ARCH), (MODELS, NAMES_REC, 0), (0, NAMES_REC, ARCH),
             (MODELS, NAMES_REC, ARCH), (MODELS, 0, ARCH)]
    for models, names, archive in cases:
        vectors.append(scenario(read, e["release"], s["release"], world(c, read, names=names, archive=archive, models=models),
                                [release_block, free_text(), delete_archive], registers=dict(FPU)))
    # A free that replaces the names pointer while it runs (the original reads the global again after each call).
    vectors.append(scenario(read, e["release"], s["release"], world(c, read, names=NAMES_REC, archive=ARCH, models=MODELS),
                            [release_block, free_text(stores=[(c["names"], NAMES_REC2)]), delete_archive], registers=dict(FPU),
                            stores=[[0x800B5C, c["names"], NAMES_REC2]]))
    if not c["two"]:
        # A frees the first name only; a free that clears the pointer leaves the record alone.
        vectors.append(scenario(read, e["release"], s["release"], world(c, read, names=NAMES_REC, archive=0, models=MODELS),
                                [release_block, free_text(stores=[(c["names"], 0)]), delete_archive], registers=dict(FPU),
                                stores=[[0x800B5C, c["names"], 0]]))

    # The constructor.
    base_ctor = Stub(0x619DF0, args=1, regs=("ecx",), pop=4)
    apply_spawn = Stub(0x7BA33C, args=1, regs=("ecx",), pop=4)
    init_colliders = Stub(0x7B9A88, args=2, regs=("ecx",), pop=8)
    update_colliders = Stub(0x7B999C, args=1)
    register = Stub(0x7B4F54, regs=("ecx",))
    finish = Stub(0x61C84C, regs=("ecx",))
    for count, argument, spawn in ((31, 0x40800000, 0x40810000), (1, 5, 6), (0, 0, 0), (2, 1, 2), (61, 0x11, 0x22),
                                   (100, 3, 4), (0x7FFFFFFF, 7, 8), (0x80000000, 9, 10), (0xFFFFFFFF, 11, 12),
                                   (0x80000001, 13, 14), (7, 0xFFFFFFFF, 0xFFFFFFFF)):
        vectors.append(scenario(read, e["construct"], s["construct"], world(c, read, count=count),
                                [base_ctor, apply_spawn, init_colliders, update_colliders, register, finish],
                                ecx=OBJ, stack=[argument, spawn], registers=dict(FPU)))

    # The loader.
    alloc = lambda *values: Stub(0x8581C5, args=1, ret=list(values))
    construct_archive = Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14)
    duplicate = lambda *values: Stub(0x8009DC, args=1, ret=list(values))
    dup1, dup2 = 0x40900000, 0x40910000
    for allocations, zero_page in (((ARCH, NAMES_REC2, MODEL_BLOCK), False), ((ARCH, NAMES_REC2, 0), False),
                                   ((0, NAMES_REC2, MODEL_BLOCK), True), ((0, NAMES_REC2, 0), True),
                                   ((ARCH, 0, MODEL_BLOCK), True), ((ARCH, 0, 0), True)):
        regions = world(c, read, names=0x11112222, archive=0x33334444, models=0x55556666, zero_page=zero_page)
        vectors.append(scenario(read, e["load"], s["load"], regions,
                                [alloc(*allocations), construct_archive, duplicate(dup1, dup2), ],
                                registers=dict(FPU), allocations=list(allocations)))
    return vectors
