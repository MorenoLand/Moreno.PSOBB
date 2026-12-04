"""Batch 195, tag k: 0x006222CC..0x006238C0.

Three map object classes: the bm_o_door_vo_ship object (vtable 0x00B27FC0, 0x006222CC..0x00622844), the fs_obj_o_vs2door01l
sliding door (vtable 0x00B280A0, 0x006228C8..0x00622DF0) and the tombo dragonfly base and model classes (vtables 0x00B281D0 and
0x00B28204, 0x00622EC0..0x006237D4).
"""

import math
import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

FPU = {"fpcw": X87_DOUBLE}
NAN = 0x7FC00000
OBJ = 0x40200000
ARCH = 0x40400000
FILEREC = 0x40410000
MOTREC = 0x40420000
MOTION = 0x40430000
MODEL = 0x40440000
MODELP = 0x40450000
NODES = [0x40500000 + 0x100 * k for k in range(8)]
TEXREC = 0x40600000
TEX0, TEX1 = 0x40610000, 0x40620000
SCRATCH = 0x00AAB4A0
RENDER = 0x00AF0340
FLOATS = [0.0, -0.5, 0.5, 1.0, -1.0, 0.05, -0.05, 19.0, 100.0, 30.0, 1e-5]


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: value) cells; floats become single-precision bits."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def tree(links):
    """Model tree node regions: node k holds model dword 0x7700+k at +4 and the (offset, node) links."""
    regions = []
    for k, address in enumerate(NODES):
        cells = {4: 0x7700 + k, 8: fb(float(k)), 0xC: fb(k + 0.5), 0x10: fb(-k)}
        for offset, target in links.get(k, {}).items():
            cells[offset] = NODES[target]
        regions.append((address, blob(0x40, cells, 0xAB)))
    return regions


def globals_regions(read, *addresses):
    """Real-address globals the function reads: their image values."""
    return [(a, read(a, 4)) for a in addresses]


def common(read):
    """The scratch and render flag globals every fixture shares."""
    return [(SCRATCH, blob(0x80, {}, 0x6B)), (RENDER, blob(0x40, {0xC: 0x1234, 0x30: 0x5678}, 0x5A))]


def generate(read):
    """Write the three fixtures."""
    write("006222CC_vo_ship_door.json", vo_ship_vectors(read))
    write("006228C8_vs2door01l.json", vs2_vectors(read))
    write("00622EC0_tombo.json", tombo_vectors(read))


# bm_o_door_vo_ship: 0x006222CC..0x00622844.

def vo_ship_vectors(read):
    """Every function of the vo_ship door object."""
    vectors = []
    free = Stub(0x5C2F74, args=1)
    unregister = Stub(0x7B4E84, args=1)
    release_colliders = Stub(0x7B9C8C, regs=("ecx",))
    motion_dtor = Stub(0x6131F4, regs=("ecx",))
    archive_global = 0xA8ECA4

    def world(obj=None, archive=ARCH, extra=()):
        return [(OBJ, obj if obj is not None else blob(0x110)), (archive_global, dword(archive))] + common(read) + list(extra)

    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x6222CC, 33, world(), [free, unregister, release_colliders, motion_dtor],
                                ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x6222F0, 102, world(), [unregister, release_colliders, motion_dtor], ecx=OBJ, registers=dict(FPU)))

    # The draw.
    check = lambda value: Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[value])
    drawing = [Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x829CC8, regs=("ecx",)),
               Stub(0x8304E0, args=4), Stub(0x82D710, args=1), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82E6B0, args=1),
               Stub(0x82DA80)]
    links = {0: {0x2C: 1}, 1: {0x30: 2}, 2: {0x30: 3}}
    for draw_check, flags in ((0, 0xE), (5, 0), (5, 1), (5, 0x10), (5, 2), (5, 4), (5, 8), (5, 6), (5, 0xA), (5, 0xC), (5, 0xE),
                              (5, 0x1E), (0xFFFFFFFF, 0xFFFFFFFF)):
        obj = blob(0x110, {0: 0xB27FC0, 0x24: 0x40700000, 0x34: 0x40710000, 0x60: 0x1234, 0xB0: 0x3FC00000, 0xBC: 0x40720000,
                           0xC0: 0x44480000, 0xC4: 0x43480000, 0xCC: flags, 0xD0: 0x40730000, 0xD4: NODES[0], 0xD8: 0x40740000,
                           0xDC: 0x11, 0xE0: 0x22})
        vectors.append(scenario(read, 0x622358, 330, world(obj, extra=tree(links)), [check(draw_check)] + drawing,
                                ecx=OBJ, registers=dict(FPU), checkdraw=[draw_check]))

    # The update: the fade float, the flag bit it flips and the four quest flag answers.
    step = Stub(0x61347C, regs=("ecx",))
    clear = Stub(0x7B52EC, args=2, regs=("ecx",), pop=8)
    quests = [[0, 0, 0, 0], [1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1], [5, 0xFFFFFFFF, 2, 3]]
    for flags in (0, 0x10, 2, 4, 8, 0xE, 0x12, 0x1C, 0x1E, 0xFFFFFFFF):
        for color in (0.0, -0.5, -0.04, -0.96, -0.95, -1.0, 0.04, 0.03, 1.0, NAN):
            quest = quests[0]
            obj = blob(0x110, {0xCC: flags, 0xDC: fb(color) if isinstance(color, float) else color})
            vectors.append(scenario(read, 0x6224A4, 261, world(obj), [step, Stub(0x6BB254, args=1, ret=quest), clear],
                                    ecx=OBJ, registers=dict(FPU), quest=quest))
    for quest in quests[1:]:
        for flags in (0xE, 0x1E, 0xFFFFFFFF, 0x2, 0x12):
            obj = blob(0x110, {0xCC: flags, 0xDC: -0.5})
            vectors.append(scenario(read, 0x6224A4, 261, world(obj), [step, Stub(0x6BB254, args=1, ret=quest), clear],
                                    ecx=OBJ, registers=dict(FPU), quest=quest))

    # The release.
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for archive in (0, ARCH):
        vectors.append(scenario(read, 0x6225AC, 30, world(archive=archive), [delete_archive], registers=dict(FPU)))

    # The constructor.
    base_ctor = Stub(0x6132E4, args=1, regs=("ecx",), pop=4)
    apply_spawn = Stub(0x7BA33C, args=1, regs=("ecx",), pop=4)
    entries = lambda ident, values: Stub(ident, args=1, regs=("ecx",), pop=4, ret=values)
    init_colliders = Stub(0x7B9A88, args=2, regs=("ecx",), pop=8)
    update_colliders = Stub(0x7B999C, args=1)
    register = Stub(0x7B4F54, regs=("ecx",))
    models, textures, motions = [0x40810000, 0x40811000], [0x40820000, 0x40821000], [MOTION, 0x40830000]
    owner = globals_regions(read, 0x9C5570)
    counts = (31, 1, 0, 2, 100, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x80000001)
    for count in counts:
        for quest in (quests[0], quests[5]) if count in (31, 0x80000000) else (quests[0],):
            extra = owner + [(MOTION, blob(0x10, {4: count}))]
            stubs = [base_ctor, apply_spawn, entries(0x5B8610, models), entries(0x5B8624, textures), entries(0x5B8638, motions),
                     init_colliders, update_colliders, register, Stub(0x6BB254, args=1, ret=quest), clear]
            vectors.append(scenario(read, 0x622648, 507, world(extra=extra), stubs, ecx=OBJ, stack=[0x40800000, 0x40801000],
                                    registers=dict(FPU), quest=quest, models=models, textures=textures, motions=motions))

    # The loader.
    alloc = lambda value: Stub(0x8581C5, args=1, ret=[value])
    construct_archive = Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14)
    for allocation in (ARCH, 0):
        vectors.append(scenario(read, 0x622844, 131, world(archive=0x11112222), [alloc(allocation), construct_archive],
                                registers=dict(FPU), allocations=[allocation]))
    return vectors


# fs_obj_o_vs2door01l: 0x006228C8..0x00622DF0.

def vs2_vectors(read):
    """Every function of the vs2door01l sliding door."""
    vectors = []
    archive_global, record_global = 0xA8ECB0, 0xA8ECAC
    free = Stub(0x5C2F74, args=1)
    unregister = Stub(0x7B4E84, args=1)
    release_colliders = Stub(0x7B9C8C, regs=("ecx",))
    door_dtor = Stub(0x619B10, regs=("ecx",))

    def world(obj=None, archive=ARCH, record=TEXREC, extra=(), zero_page=False):
        regions = [(OBJ, obj if obj is not None else blob(0x110)), (record_global, dword(record) + dword(archive))]
        regions += common(read) + list(extra)
        if zero_page:
            regions.append((0, blob(0x1000, {0x42C: FILEREC}, 0)))
        return regions

    def tex_record(*, base=TEXREC):
        return [(base, blob(0x10, {0: TEX0, 4: TEX1}))]

    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x6228C8, 33, world(), [free, unregister, release_colliders, door_dtor],
                                ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x6228EC, 102, world(), [unregister, release_colliders, door_dtor], ecx=OBJ, registers=dict(FPU)))

    # The closed and open states.
    near = lambda value: Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[value])
    set_flags = Stub(0x7B52C4, args=2, regs=("ecx",), pop=8)
    clear_flags = Stub(0x7B52EC, args=2, regs=("ecx",), pop=8)
    sound = Stub(0x814298, args=4, deref=[(1, 12)])
    for flags, answer in ((0, 0), (0, 1), (1, 0), (1, 1), (1, 2), (1, 0xFFFFFFFF), (0xFE, 1), (0xFFFFFFFF, 1), (3, 0)):
        obj = blob(0x110, {0xD0: flags, 0xAC: 0x77, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})
        vectors.append(scenario(read, 0x622954, 75, world(obj), [near(answer), set_flags, sound], ecx=OBJ, registers=dict(FPU), near=[answer]))
        vectors.append(scenario(read, 0x6229D8, 75, world(obj), [near(answer), clear_flags, sound], ecx=OBJ, registers=dict(FPU), near=[answer]))

    # The slide steps.
    for position, speed in ((0.0, 0.5), (18.0, 1.0), (18.5, 0.25), (18.9, 0.1), (19.0, 0.0), (20.0, 1.0), (0.0, 0.6333), (-1.0, -3.0),
                            (NAN, 1.0), (1.0, NAN), (3.0e38, 3.0e38), (1.0, 1.0), (1.0, 0.5), (0.5, 1.0), (0.0, 0.0), (-2.0, 1.0)):
        cells = {0xD4: position if isinstance(position, float) else position, 0xB8: speed if isinstance(speed, float) else speed,
                 0xAC: 0x66}
        for entry, size in ((0x6229A0, 54), (0x622A24, 51)):
            vectors.append(scenario(read, entry, size, world(blob(0x110, cells)), [], ecx=OBJ, registers=dict(FPU)))

    # The draw.
    check = lambda value: Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[value])
    in_view = lambda value: Stub(0x613244, args=1, regs=("ecx",), pop=4, ret=[value])
    drawing = [Stub(0x835068), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
               Stub(0x829CC8, regs=("ecx",)), Stub(0x830B74, args=3, regs=("ecx",), pop=12), Stub(0x835120, regs=("ecx",)),
               Stub(0x82DA80), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x835078)]
    links = {0: {0x2C: 1}, 1: {0x2C: 2, 0x30: 4}, 2: {0x30: 3}, 4: {0x30: 5}}
    for draw_check, view, state, flags, slide in ((0, 1, 0, 0, 1.5), (5, 0, 0, 0, 1.5), (5, 7, 0, 0, 1.5), (5, 0, 3, 1, -2.0),
                                                  (5, 7, 2, 1, 19.0), (5, 0, 1, 3, 0.0), (5, 0xFFFFFFFF, 0xFFFFFFFF, 0xFFFFFFFE, 7.25),
                                                  (0xFFFFFFFF, 0, 0, 1, 2.5), (5, 0, 0xFFFFFFFF, 0, NAN), (5, 1, 0, 1, 0x80000000)):
        obj = blob(0x110, {0: 0xB280A0, 0x34: NODES[0], 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1234, 0xAC: state,
                           0xC0: 0x44480000, 0xC4: 0x43480000, 0xD0: flags, 0xD4: slide})
        extra = tex_record() + tree(links)
        vectors.append(scenario(read, 0x622A58, 499, world(obj, extra=extra), [check(draw_check), in_view(view)] + drawing,
                                ecx=OBJ, registers=dict(FPU), checkdraw=[draw_check], view=[view]))

    # The release.
    free_list = lambda **kw: Stub(0x800B5C, args=1, **kw)
    free_memory = Stub(0x857E98, args=1)
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for record, archive in ((0, 0), (TEXREC, 0), (0, ARCH), (TEXREC, ARCH)):
        vectors.append(scenario(read, 0x622C4C, 73, world(archive=archive, record=record, extra=tex_record()),
                                [free_list(), free_memory, delete_archive], registers=dict(FPU)))
    vectors.append(scenario(read, 0x622C4C, 73, world(extra=tex_record()),
                            [free_list(stores=[(record_global, 0)]), free_memory, delete_archive], registers=dict(FPU),
                            stores=[[0x800B5C, record_global, 0]]))

    # The constructor.
    base_ctor = Stub(0x619DF0, args=1, regs=("ecx",), pop=4)
    apply_spawn = Stub(0x7BA33C, args=1, regs=("ecx",), pop=4)
    init_colliders = Stub(0x7B9A88, args=2, regs=("ecx",), pop=8)
    update_colliders = Stub(0x7B999C, args=1)
    register = Stub(0x7B4F54, regs=("ecx",))
    finish = Stub(0x61C84C, regs=("ecx",))
    owner = globals_regions(read, 0x9C55B8)
    for argument, spawn in ((0x40800000, 0x40801000), (1, 2), (0, 0), (0xFFFFFFFF, 0xFFFFFFFF)):
        extra = owner + tex_record() + [(ARCH, blob(0x440, {0x42C: FILEREC})), (FILEREC, blob(0x20, {8: MODEL, 0xC: 0x5A5A}))]
        vectors.append(scenario(read, 0x622D14, 217, world(extra=extra), [base_ctor, apply_spawn, init_colliders, update_colliders,
                                                                          register, finish],
                                ecx=OBJ, stack=[argument, spawn], registers=dict(FPU)))

    # The loader.
    alloc = lambda *values: Stub(0x8581C5, args=1, ret=list(values))
    construct_archive = Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14)
    prepare = Stub(0x5B90D0, regs=("ecx",))
    texts = lambda value: Stub(0x8009DC, args=1, ret=[value])
    for allocations, zero_page in (((ARCH, TEXREC), False), ((ARCH, 0), True), ((0, TEXREC), True), ((0, 0), True)):
        extra = [(ARCH, blob(0x440, {0x42C: FILEREC})), (FILEREC, blob(0x20, {0xC: 0x6B6B}))]
        if TEXREC in allocations:
            extra.append((TEXREC, blob(0x10, {0: 0x99, 4: 0x98})))
        vectors.append(scenario(read, 0x622DF0, 206, world(archive=0x11112222, record=0x33334444, extra=extra, zero_page=zero_page),
                                [alloc(*allocations), construct_archive, prepare, texts(0x40900000)], registers=dict(FPU),
                                allocations=list(allocations), texts=[0x40900000]))
    return vectors


# The tombo classes: 0x00622EC0..0x006237D4.

def tombo_vectors(read):
    """Every function of the tombo base and model classes."""
    vectors = []
    free = Stub(0x5C2F74, args=1)
    motion_dtor = Stub(0x6131F4, regs=("ecx",))
    archive_global = 0xA8ECC8

    def world(obj=None, archive=ARCH, extra=(), zero_page=False):
        regions = [(OBJ, obj if obj is not None else blob(0x110)), (archive_global, dword(archive))] + common(read) + list(extra)
        if zero_page:
            regions.append((0, blob(0x1000, {}, 0)))
        return regions

    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x622EC0, 33, world(), [free, motion_dtor], ecx=OBJ, stack=[flags], registers=dict(FPU)))
        vectors.append(scenario(read, 0x622EE4, 33, world(), [free, motion_dtor], ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x622F08, 77, world(), [motion_dtor], ecx=OBJ, registers=dict(FPU)))
    vectors.append(scenario(read, 0x622F58, 77, world(), [motion_dtor], ecx=OBJ, registers=dict(FPU)))

    # The target picking: the scratch vector, the two random rolls, the transform and the normalization.
    def pick_stubs(rolls, normalize, transformed, normalized, sines=None):
        return [Stub(0x8587A5, ret=rolls), Stub(0x82D990, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                Stub(0x82EAB8, args=1, regs=("ecx", "edx"), pop=4, stores=transformed),
                Stub(0x82DA80), Stub(0x82EBAC, regs=("ecx", "edx")), Stub(0x82F9C4, regs=("ecx", "edx")),
                Stub(0x7A9158, args=1, ret=[normalize], stores=normalized)]

    def vec(x, y, z):
        return [(0xAAB4F0, fb(x)), (0xAAB4F4, fb(y)), (0xAAB4F8, fb(z))]

    def pick(arg, rolls, normalize, transformed, normalized, radius=2.0, reach=100.0, extra_cells=None, **kw):
        cells = {0: 0xB281D0, 0x50: 10.0, 0x54: 20.0, 0x58: 30.0, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x70: radius, 0xD0: reach,
                 0xAC: 0x55, 0xCC: 0x44}
        cells.update(extra_cells or {})
        stores = [[0x82EAB8, a, v] for a, v in transformed] + [[0x7A9158, a, v] for a, v in normalized]
        return scenario(read, 0x623120, 398, world(blob(0x110, cells)), pick_stubs(rolls, normalize, transformed, normalized),
                        ecx=OBJ, stack=[arg], registers=dict(FPU), stores=stores, random=rolls, normalize=[normalize], **kw)

    pickings = [
        (fb(5.0), [0, 0], 1, vec(1.0, 0.0, 2.0), vec(0.6, 0.0, 0.8)),
        (fb(-5.0), [32767, 16384], 1, vec(-1.0, 3.0, -2.0), vec(-0.6, 0.5, -0.8)),
        (0, [1, 1], 0, vec(1.0, 0.0, 2.0), vec(0.6, 0.0, 0.8)),
        (NAN, [0x7FFFFFFF, 0x7FFFFFFF], 1, vec(0.0, 1.0, 0.0), vec(0.0, 0.0, 0.0)),
        (fb(1.5), [0xFFFFFFFF, 0x80000000], 1, vec(0.0, 1.0, 1.0), vec(0.0, 0.2, 0.0)),
        (fb(1.5), [100, 200], 2, vec(0.0, 1.0, 1.0), vec(-0.0, 0.2, -0.0)),
        (fb(1.5), [100, 200], 1, vec(0.0, 1.0, 1.0), vec(0.0, 0.2, -1.0)),
        (fb(1.5), [100, 200], 1, vec(0.0, 1.0, 1.0), vec(-1.0, 0.2, 0.0)),
        (fb(1.5), [100, 200], 1, vec(0.0, 1.0, 1.0), vec(-0.0, 0.0, 0.0)),
        (fb(1.5), [100, 200], 1, vec(0.0, 1.0, 1.0), vec(0.7, -0.7, -0.1)),
    ]
    for arg, rolls, normalize, transformed, normalized in pickings:
        vectors.append(pick(arg, rolls, normalize, transformed, normalized))
    vectors.append(pick(fb(2.0), [5000, 25000], 1, vec(1.0, 0.0, 2.0), vec(0.3, 0.1, 0.9), radius=-3.5, reach=0.0))
    vectors.append(pick(fb(2.0), [5000, 25000], 1, vec(1.0, 0.0, 2.0), vec(0.3, 0.1, 0.9), radius=NAN, reach=NAN))

    # The state steps, directly and through the update: distance to the target against the arrival radius.
    def distance_vector(entry, size, state, radius, distance, near=None):
        cells = {0: 0xB281D0, 0xAC: state, 0x70: radius, 0xD4: 1.0, 0xD8: 2.0, 0xDC: 3.0, 0x38: 4.0, 0x3C: 5.0, 0x40: 6.0,
                 0xE0: 0.5, 0xE4: 0.25, 0xE8: 0.125, 0xCC: 0x44, 0x6C: 1.5}
        stubs = [Stub(0x7A9180, args=2, st0=True, ret=[distance], deref=[(0, 12), (1, 12)]), Stub(0x82EBAC, regs=("ecx", "edx")),
                 Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[near if near is not None else 0])] + pick_stubs([77, 88], 1, [], [])
        return scenario(read, entry, size, world(blob(0x110, cells)), stubs, ecx=OBJ, registers=dict(FPU),
                        distance=[distance], near=[near if near is not None else 0], random=[77, 88], normalize=[1])

    for radius, distance in ((0.5, fb(0.1)), (0.5, fb(1.0)), (0.0, fb(0.0)), (0.0, fb(1e-10)), (-1.0, fb(0.0)), (NAN, fb(1.0)),
                             (0.5, NAN), (3.0, fb(8.0)), (3.0, fb(9.0)), (3.0, fb(10.0))):
        vectors.append(distance_vector(0x623028, 72, 3, radius, distance))
        vectors.append(distance_vector(0x6232B0, 137, 1, radius, distance, near=0))

    # The scare checks of the resting, wandering and hovering steps, and the tick counter.
    def step_vector(entry, size, state, near, ticks, rolls, normalize, step_length=1.5):
        cells = {0: 0xB281D0, 0xAC: state, 0x70: 2.0, 0x6C: step_length, 0xCC: ticks, 0xD0: 100.0, 0xD4: 1.0, 0xD8: 2.0, 0xDC: 3.0,
                 0x38: 4.0, 0x3C: 5.0, 0x40: 6.0, 0x50: 7.0}
        transformed, normalized = vec(1.0, 0.0, 2.0), vec(0.6, 0.0, 0.8)
        stubs = [Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[near]),
                 Stub(0x7A9180, args=2, st0=True, ret=[fb(100.0)], deref=[(0, 12), (1, 12)])] + pick_stubs(rolls, normalize, transformed,
                                                                                                           normalized)
        stores = [[0x82EAB8, a, v] for a, v in transformed] + [[0x7A9158, a, v] for a, v in normalized]
        return scenario(read, entry, size, world(blob(0x110, cells)), stubs, ecx=OBJ, registers=dict(FPU), stores=stores, near=[near],
                        random=rolls, normalize=[normalize], distance=[fb(100.0)])

    for entry, size, state in ((0x62333C, 168, 0), (0x623070, 173, 2)):
        for near, ticks, rolls, normalize in ((1, 0x44, [5, 6], 1), (1, 0x44, [5, 6], 0), (2, 0x44, [5, 6], 1), (0, 0x44, [5, 6], 1),
                                              (0, 0x1E, [5, 6], 1), (0, 0x1F, [32768 // 4, 6], 1), (0, 0x1F, [32767, 6], 0),
                                              (0, 0x1F, [0, 6], 1), (0, 0x7FFFFFFF, [0xFFFFFFFF, 6], 1), (0, 0xFFFFFFFF, [100, 6], 1),
                                              (0, 0x80000000, [32768, 3], 1), (0xFFFFFFFF, 0x10, [5, 6], 1), (1, 0x10, [5, 6], 1)):
            vectors.append(step_vector(entry, size, state, near, ticks, rolls, normalize))
    vectors.append(step_vector(0x62333C, 168, 0, 0, 0x1F, [40000, 6], 1, step_length=NAN))
    vectors.append(step_vector(0x623070, 173, 2, 0, 0x1F, [40000, 6], 1, step_length=-2.0))
    for near, rolls, normalize in ((1, [5, 6], 1), (1, [5, 6], 0), (2, [5, 6], 1)):
        vectors.append(step_vector(0x6232B0, 137, 1, near, 0x44, rolls, normalize))

    # The update: the bobbing phase and offset, the pause check and the dispatch on the state.
    def update_vector(state, paused, sine, near=0, phase=0x1000, speed=0x0100, amplitude=2.0, distance=100.0):
        cells = {0: 0xB281D0, 0xAC: state, 0xFC: phase, 0xF8: speed, 0xEC: amplitude, 0x70: 2.0, 0x6C: 1.5, 0xCC: 0x44, 0xD0: 100.0,
                 0xD4: 1.0, 0xD8: 2.0, 0xDC: 3.0, 0x38: 4.0, 0x3C: 5.0, 0x40: 6.0, 0x50: 7.0, 0xE0: 0.5, 0xE4: 0.25, 0xE8: 0.125}
        transformed, normalized = vec(1.0, 0.0, 2.0), vec(0.6, 0.0, 0.8)
        stubs = [Stub(0x82DCBC, regs=("ecx",), st0=True, ret=[sine]), Stub(0x4F7C84, ret=[paused]), Stub(0x61CDB0, regs=("ecx",)),
                 Stub(0x61347C, regs=("ecx",)), Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=[near]),
                 Stub(0x7A9180, args=2, st0=True, ret=[fb(distance)], deref=[(0, 12), (1, 12)])] + pick_stubs([5, 6], 1, transformed,
                                                                                                         normalized)
        stores = [[0x82EAB8, a, v] for a, v in transformed] + [[0x7A9158, a, v] for a, v in normalized]
        return scenario(read, 0x622FA8, 128, world(blob(0x110, cells)), stubs, ecx=OBJ, registers=dict(FPU), stores=stores,
                        sine=[sine], paused=[paused], near=[near], random=[5, 6], normalize=[1], distance=[fb(distance)])

    for state in (0, 1, 2, 3, 4, 0xFFFFFFFF):
        vectors.append(update_vector(state, 0, fb(0.5)))
    for paused in (1, 2, 0xFFFFFFFF):
        vectors.append(update_vector(1, paused, fb(-0.75)))
    vectors.append(update_vector(0, 0, fb(1.0), near=1))
    vectors.append(update_vector(1, 0, fb(1.0), near=1))
    vectors.append(update_vector(2, 0, fb(1.0), near=1))
    vectors.append(update_vector(3, 0, fb(1.0), distance=0.5))
    vectors.append(update_vector(1, 0, fb(1.0), distance=0.5))
    vectors.append(update_vector(0, 0, NAN, phase=0xFFFFFF00, speed=0x200))
    vectors.append(update_vector(3, 0, fb(0.0), phase=0x7FFFFFFF, speed=1, amplitude=-1.0))

    # The draw.
    check = lambda value: Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[value])
    drawing = [Stub(0x82D7B0), Stub(0x830B74, args=3, regs=("ecx",), pop=12), Stub(0x82D838, regs=("ecx",)),
               Stub(0x82D8BC, regs=("ecx", "edx")), Stub(0x829CC8, regs=("ecx",)),
               Stub(0x83BD00, args=1, regs=("ecx", "edx"), pop=4), Stub(0x82DA80)]
    for vtable, draw_check, bob in ((0xB281D0, 0, 1.0), (0xB281D0, 5, 1.0), (0xB28204, 5, -2.5), (0xB28204, 0xFFFFFFFF, 0.0),
                                    (0xB281D0, 5, 0x80000000)):
        obj = blob(0x110, {0: vtable, 0x24: 0x40700000, 0x34: 0x40710000, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x1234,
                           0xB0: 0x3FC00000, 0xBC: 0x40720000, 0xC0: 0x43FA0000, 0xC4: 0x11223344, 0xF0: bob})
        vectors.append(scenario(read, 0x6233E4, 101, world(obj), [check(draw_check)] + drawing, ecx=OBJ, registers=dict(FPU),
                                checkdraw=[draw_check]))

    # The release.
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for archive in (0, ARCH):
        vectors.append(scenario(read, 0x62344C, 30, world(archive=archive), [delete_archive], registers=dict(FPU)))

    # The base constructor.
    base_ctor = Stub(0x6132E4, args=1, regs=("ecx",), pop=4)
    owner = globals_regions(read, 0x9C5644, 0x9C5648) + [(0xACA350, dword(0x5A5A1234))]

    def base_construct(size_a, size_b, offset68, roll, sine, position=(4.0, 5.0, 6.0)):
        cells = {0x84: size_a, 0x88: size_b, 0x68: offset68, 0x38: position[0], 0x3C: position[1], 0x40: position[2]}
        stubs = [base_ctor, Stub(0x8587A5, ret=[roll]), Stub(0x82DCBC, regs=("ecx",), st0=True, ret=[sine])]
        return scenario(read, 0x623690, 322, world(blob(0x110, cells), extra=owner), stubs, ecx=OBJ, registers=dict(FPU),
                        random=[roll], sine=[sine])

    for size_a, size_b, offset68, roll, sine in ((0, 0, 0.0, 0, fb(0.5)), (5, 7, 10.0, 12345, fb(-0.25)), (1, 1, -20.0, 32767, fb(1.0)),
                                                 (0xFFFFFFFF, 0xFFFFFFFF, 3.0, 0x7FFFFFFF, fb(0.0)), (0x7FFFFFFF, 0x80000000, 1.0, 0xFFFFFFFF, NAN),
                                                 (0x80000000, 3, 0.5, 40000, fb(2.0)), (10, 0, NAN, 1, fb(1.5)), (-5 & 0xFFFFFFFF, 9, 0.0, 300, fb(0.1))):
        vectors.append(base_construct(size_a, size_b, offset68, roll, sine))

    # The model constructor.
    def derived_construct(count, size_a, size_b, spawn, roll, sine):
        cells = {0x84: size_a, 0x88: size_b, 0x68: 2.0, 0x38: 4.0, 0x3C: 5.0, 0x40: 6.0}
        extra = owner + [(ARCH, blob(0x440, {0x42C: FILEREC, 0x430: MOTREC})), (FILEREC, blob(0x20, {8: MODEL, 0xC: 0x5A5A})),
                         (MOTREC, blob(0x10, {4: MOTION})), (MOTION, blob(0x10, {4: count})), (MODEL, blob(0x10, {4: MODELP})),
                         (MODELP, blob(0x20, {0x14: 0x43AF0000}))]
        stubs = [base_ctor, Stub(0x7BA33C, args=1, regs=("ecx",), pop=4), Stub(0x8587A5, ret=[roll, roll // 2]),
                 Stub(0x82DCBC, regs=("ecx",), st0=True, ret=[sine])]
        return scenario(read, 0x6234E4, 425, world(blob(0x110, cells), extra=extra), stubs, ecx=OBJ, stack=[spawn],
                        registers=dict(FPU), random=[roll, roll // 2], sine=[sine])

    for count, size_a, size_b, spawn, roll, sine in ((31, 0, 0, 0x40800000, 0, fb(0.5)), (1, 5, 7, 1, 12345, fb(-0.25)),
                                                     (0, 1, 1, 0xFFFFFFFF, 32767, fb(1.0)), (2, 0xFFFFFFFF, 0xFFFFFFFF, 0, 0x7FFFFFFF, fb(0.0)),
                                                     (0x7FFFFFFF, 0x7FFFFFFF, 0x80000000, 5, 0xFFFFFFFF, NAN),
                                                     (0x80000000, 0x80000000, 3, 6, 40000, fb(2.0)),
                                                     (0xFFFFFFFF, 10, 0, 7, 1, fb(1.5)), (100, -5 & 0xFFFFFFFF, 9, 8, 300, fb(0.1))):
        vectors.append(derived_construct(count, size_a, size_b, spawn, roll, sine))

    # The loader.
    alloc = lambda value: Stub(0x8581C5, args=1, ret=[value])
    construct_archive = Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14)
    for area in (0x10, 0x15, 0x16, 0x14, 0x17, 0, 0xF, 0x11, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000, 1):
        for allocation in (ARCH, 0):
            if allocation == 0 and area not in (0x10, 0x14, 0x16):
                continue
            vectors.append(scenario(read, 0x6237D4, 235, world(archive=0x11112222), [Stub(0x807AC0, ret=[area]), alloc(allocation),
                                                                                       construct_archive],
                                    registers=dict(FPU), areas=[area], allocations=[allocation]))
    return vectors
