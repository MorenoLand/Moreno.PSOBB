"""Batch 197, tag q: 0x0062AC24..0x0062C11C.

Four panel field object classes on the field base 0x006296C8/0x0062998C: the doa panel / jungle key panel (vtable 0x00B29AC0,
0x0062AC24..0x0062B0C8), its model-less trigger (vtable 0x00B29BC0, 0x0062B268..0x0062B358), the hanyousu light (vtable 0x00B29D00,
0x0062B420..0x0062B840) and the ki_doa panel (vtable 0x00B29E20, 0x0062BAA8..0x0062C050), plus the slots the vtables share
(0x0062BB1C, 0x0062BC38, 0x0062BC40) and four factories no function table lists (0x0062AF04, 0x0062B2DC, 0x0062B664, 0x0062BE90).
"""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

FPU = {"fpcw": X87_DOUBLE}
NAN = 0x7FC00000
OBJ = 0x40200000
ARCH = 0x40400000
ARCH2 = 0x40410000
FILEREC = 0x40420000
FILEREC2 = 0x40430000
MOTREC = 0x40440000
MOTION = 0x40450000
TEXREC = 0x40600000
TEX0, TEX1, TEX2 = 0x40610000, 0x40620000, 0x40630000
NODES = [0x40500000 + 0x100 * k for k in range(4)]
SCRATCH = 0x00AAB4A0
RENDER = 0x00AF0340
VT = {1: 0xB29AC0, 2: 0xB29BC0, 3: 0xB29D00, 4: 0xB29E20}
FLOATS = [0.0, -0.5, 0.5, 1.0, -1.0, 0.05, -0.7, 0.1, 0.9, 5.0]


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: value) cells; floats become single-precision bits."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def tree(links):
    """Model tree node regions: node k holds model dword 0x7700+k at +4 and the (offset, node) links."""
    regions = []
    for k, address in enumerate(NODES):
        cells = {4: 0x7700 + k, 8: fb(float(k)), 0xC: fb(k + 0.5), 0x10: fb(-k)}
        for offset, target in links.get(k, {}).items():
            cells[offset] = NODES[target]
        regions.append((address, blob(0x40, cells, 0xAB)))
    return regions


def common():
    """The render flag globals the draws save and set."""
    return [(SCRATCH, blob(0x80, {}, 0x6B)), (RENDER, blob(0x40, {0xC: 0x1234, 0x30: 0x5678}, 0x5A))]


def generate(read):
    """Write the five fixtures."""
    write("0062AC24_doa_panel.json", doa_vectors(read))
    write("0062B268_doa_panel_trigger.json", trigger_vectors(read))
    write("0062B420_hanyousu_light.json", hanyousu_vectors(read))
    write("0062BAA8_ki_doa_panel.json", ki_vectors(read))
    write("0062BB1C_panel_common.json", common_vectors(read))


# Stubs shared by the families (the callee, then its ABI as the call sites use it).
FREE = Stub(0x5C2F74, args=1)
BASE_DTOR = Stub(0x6296C8, regs=("ecx",))
BASE_CTOR = Stub(0x62998C, regs=("ecx",), args=1, pop=4)
SPAWN_FLAGS = Stub(0x62974C, regs=("ecx",))
APPLY_SPAWN = Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)
NULLSUB = Stub(0x61CDB0, regs=("ecx",))
UNREGISTER = Stub(0x7B4E84, args=1)
RELEASE_COLLIDERS = Stub(0x7B9C8C, regs=("ecx",))
INIT_COLLIDERS = Stub(0x7B9A88, regs=("ecx",), args=2, pop=8)
UPDATE_COLLIDERS = Stub(0x7B999C, args=1)
REGISTER = Stub(0x7B4F54, regs=("ecx",))
STEP_FRAME = Stub(0x61347C, regs=("ecx",))
SLOT_48 = Stub(0x629824, regs=("ecx",))
DRAWING = [Stub(0x82D7B0), Stub(0x82DA80), Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
           Stub(0x829CC8, regs=("ecx",)), Stub(0x8321D8, args=1), Stub(0x831758, regs=("ecx",)),
           Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x82D710, args=1, deref=[(0, 16)])]


def check(value):
    """The slot 9 draw check."""
    return Stub(0x629950, args=2, regs=("ecx",), pop=8, ret=[value])


def alloc(*values):
    """The 0x008581C5 allocator (the 0x005CABA4 object allocator is built the same way with allocation)."""
    return Stub(0x8581C5, args=1, ret=list(values))


def mode_stubs(mode, cat6):
    """The operation mode queries the loaders make."""
    return [Stub(0x807AC0, ret=[mode]), Stub(0x807DE4, ret=[cat6])]


def construct_archive():
    """The archive constructor."""
    return Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14)


def vtable_region(read, family):
    """The vtable the object (or the constructor) reads slots from."""
    return image(read, VT[family], 0x50)


def doa_world(read, obj, extra=()):
    """The object, its vtable and the doa panel globals."""
    return [(OBJ, obj), vtable_region(read, 1)] + list(extra)


# ----------------------------------------------------------------------------------------------------------------------
# The doa panel (vtable 0x00B29AC0).

def doa_vectors(read):
    """Every function of the doa panel."""
    vectors = []
    consts = image(read, 0x932400, 0x140)
    step_global = (0xA8EE24, dword(0xBCBF258C) + dword(TEXREC) + dword(ARCH) + dword(0))

    def world(obj=None, extra=()):
        return [(OBJ, obj if obj is not None else blob(0x110, {0: VT[1]})), consts, step_global] + list(extra)

    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x62AC24, 33, world(), [FREE, BASE_DTOR], ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x62AC48, 77, world(), [BASE_DTOR], ecx=OBJ, registers=dict(FPU)))

    # The raising step.
    for height in (-0.7, -0.69, -1.0, 5.0, NAN, -0.0):
        for angle in (0, 0x1FFF, 0x2000, 0xFFFFFFFF):
            obj = blob(0x110, {0x6C: height, 0xFC: angle})
            vectors.append(scenario(read, 0x62AC98, 52, world(obj), [], ecx=OBJ, registers=dict(FPU)))

    # The lowering step: fade, phase, height and angle.
    fades = {0: [1.0, 0.15, 0.1, -0.5, NAN], 1: [0.9, 0.91, 0.8999999761581421, 0.0, NAN]}
    phases = (0, 1, 2, 0xFFFFFFFF)
    for phase in phases:
        for fade in fades[1 if phase == 1 else 0]:
            for height, angle in ((0.0, 0x333), (-1.0, 0), (NAN, 0x334)):
                obj = blob(0x110, {0xEC: fade, 0xF8: phase, 0x6C: height, 0xFC: angle})
                vectors.append(scenario(read, 0x62ACCC, 156, world(obj), [], ecx=OBJ, registers=dict(FPU)))

    # The sound step.
    sound = Stub(0x814298, args=4, deref=[(1, 12)])
    for category in (0, 5, 0xB, 0xC, 0xD, 0x1F, 0xFFFFFFFF):
        for area in (0, 1, 7):
            extra = [(0x9F9860, dword(area))]
            vectors.append(scenario(read, 0x62AD68, 50, world(extra=extra), [Stub(0x807E68, ret=[category]), sound], ecx=OBJ,
                                    registers=dict(FPU), category=[category]))

    # The draw.
    links = {0: {0x2C: 1}, 1: {0x2C: 2}}
    texture = [(TEXREC, blob(0x10, {0: TEX0, 4: TEX1, 8: TEX2}))]
    for draw_check, toggle, variant, angle in ((0, 0, 0, 0x40), (5, 0, 0, 0x40), (5, 1, 0, 0x41), (5, 2, 0, 0x42), (5, 0, 1, 0x43),
                                              (5, 1, 1, 0x44), (5, 2, 1, 0x45), (5, 0, 2, 0x46), (5, 1, 2, 0x47), (0xFFFFFFFF, 0, 0, 0x48),
                                              (5, 3, 1, 0x49)):
        obj = blob(0x110, {0: VT[1], 0x34: NODES[0], 0x60: 0x1234, 0xC0: 0x44480000, 0xC4: 0x43480000, 0xD4: toggle, 0xFC: angle,
                           0xE8: 0.25, 0xEC: 0.5, 0xF0: 0.75, 0xF4: 1.0})
        extra = texture + tree(links) + common() + [image(read, 0x9FF9B0, 0x10)]
        vectors.append(scenario(read, 0x62AD9C, 283, doa_draw_world(read, obj, extra, variant), [check(draw_check)] + DRAWING, ecx=OBJ,
                                registers=dict(FPU), check=[draw_check]))

    # The release.
    free_list = Stub(0x800B5C, args=1)
    free_memory = Stub(0x857E98, args=1)
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for record in (0, TEXREC):
        for archive in (0, ARCH):
            extra = [(TEXREC, blob(0x10, {0: TEX0}))]
            vectors.append(scenario(read, 0x62AEB8, 73, release_world(record, archive, extra), [free_list, free_memory, delete_archive],
                                    registers=dict(FPU)))

    # The factory and the constructor.
    construct_extra = lambda keep, parent=0x5A5A1234, kind=0, flag=0, archive=ARCH, record=TEXREC: [
        (0xACA350, dword(parent)), (0x9C5EAC, dword(0x9C5EAC + 5)), (0xAAB1CC, dword(keep)),
        (0xA8EE24, dword(0xBCBF258C) + dword(record) + dword(archive) + dword(0)), (TEXREC, blob(0x10, {0: TEX0, 4: TEX1})),
        (archive, blob(0x440, {0x42C: FILEREC})), (FILEREC, blob(0x20, {8: 0x40880000, 0xC: 0x77})), vtable_region(read, 1)]
    stubs = [BASE_CTOR, APPLY_SPAWN, SPAWN_FLAGS]
    for keep in (0, 1):
        for kind in (0, 1, 2, 0xFFFFFFFF):
            for neg in (0x80000000, 0, 0xFFFFFFFF):
                obj = blob(0x110, {0xD0: kind, 0x88: neg, 0x6C: 0x1234})
                vectors.append(scenario(read, 0x62AF80, 313, [(OBJ, obj)] + construct_extra(keep), stubs, ecx=OBJ,
                                        stack=[0x5A5A5A5A, 0x6B6B6B6B], registers=dict(FPU)))
    for allocation in (0, OBJ):
        extra = construct_extra(0) + [(OBJ, blob(0x110, {0xD0: 2}))]
        vectors.append(scenario(read, 0x62AF04, 0x7B, extra, [Stub(0x5CABA4, args=1, ret=[allocation])] + stubs, stack=[0x7C7C7C7C],
                                registers=dict(FPU), allocation=[allocation]))

    # The initializer and the loader.
    vectors.append(scenario(read, 0x62B0BC, 11, [(0xA8EE24, blob(0x10, {}, 0x33))], [], registers=dict(FPU)))
    construct = construct_archive()
    for mode, cat6 in ((0, 0), (0, 1), (5, 0), (0x1C, 0), (0x1D, 0), (0x1C, 1), (0x1B, 0), (0x1E, 0), (0xFFFFFFFF, 2), (0, 0xFFFFFFFF)):
        for allocations in ((ARCH, TEXREC), (0, TEXREC)):
            vectors.append(scenario(read, 0x62B0C8, 413, loader_world(allocations[0] == 0),
                                    mode_stubs(mode, cat6) + [alloc(*allocations), construct, Stub(0x8009DC, args=1, ret=[0x40990000])],
                                    registers=dict(FPU), mode=[mode], cat6=[cat6], alloc=list(allocations)))
    return vectors


def release_world(record, archive, extra):
    """The globals of the family 1 release."""
    return [(0xA8EE24, dword(0xBCBF258C) + dword(record) + dword(archive) + dword(0))] + list(extra)


def doa_draw_world(read, obj, extra, variant):
    """The draw world: the object, its vtable, the consts and the globals."""
    return [(OBJ, obj), vtable_region(read, 1), (0xA8EE24, dword(0xBCBF258C) + dword(TEXREC) + dword(ARCH) + dword(variant))] + \
        [e for e in extra if e[0] != 0xA8EE28]


def loader_world(zero_page):
    """The loader world: the archive and file record the second half reads, and the page at zero."""
    regions = [(0xA8EE24, blob(0x10, {}, 0x44)), (ARCH, blob(0x440, {0x42C: FILEREC})), (FILEREC, blob(0x20, {0xC: 0x77})),
               (TEXREC, blob(0x20, {}, 0x55))]
    if zero_page:
        regions.append((0, blob(0x1000, {0x42C: FILEREC}, 0)))
    return regions


# ----------------------------------------------------------------------------------------------------------------------
# The trigger (vtable 0x00B29BC0).

def trigger_vectors(read):
    """Every function of the model-less trigger."""
    vectors = []
    for flags in (0, 1, 2, 0xFFFFFFFF):
        world = [(OBJ, blob(0x110, {0: VT[2]}))]
        vectors.append(scenario(read, 0x62B268, 33, world, [FREE, BASE_DTOR], ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x62B28C, 77, [(OBJ, blob(0x110))], [BASE_DTOR], ecx=OBJ, registers=dict(FPU)))
    stubs = [BASE_CTOR, APPLY_SPAWN, SPAWN_FLAGS]
    world = lambda obj: [(OBJ, obj), (0x9C5EB0, dword(0x9C5EB0 + 7)), image(read, 0x93255C, 4), vtable_region(read, 2),
                         (0xACA350, dword(0x5A5A1234))]
    for kind in (0, 1, 2, 0xFFFFFFFF):
        for neg in (0x80000000, 0, 5, 0xFFFFFFFF):
            for radius in (0.0, 2.5, -10.0, 1e30, NAN):
                obj = blob(0x110, {0xD0: kind, 0x88: neg, 0x68: radius})
                vectors.append(scenario(read, 0x62B358, 197, world(obj), stubs, ecx=OBJ, stack=[0x5A5A5A5A, 0x6B6B6B6B],
                                        registers=dict(FPU)))
    for allocation in (0, OBJ):
        vectors.append(scenario(read, 0x62B2DC, 0x7B, world(blob(0x110, {0xD0: 2})), [Stub(0x5CABA4, args=1, ret=[allocation])] + stubs,
                                stack=[0x7C7C7C7C], registers=dict(FPU), allocation=[allocation]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The hanyousu light (vtable 0x00B29D00).

def hanyousu_vectors(read):
    """Every function of the hanyousu light."""
    vectors = []
    for flags in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x62B420, 33, [(OBJ, blob(0x110, {0: VT[3]}))], [FREE, UNREGISTER, RELEASE_COLLIDERS, BASE_DTOR],
                                ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x62B444, 102, [(OBJ, blob(0x110))], [UNREGISTER, RELEASE_COLLIDERS, BASE_DTOR], ecx=OBJ,
                            registers=dict(FPU)))

    # The switch steps.
    for entry in (0x62B4AC, 0x62B4E0):
        for fill_seed in (0x00, 0x11, 0xFF):
            vectors.append(scenario(read, entry, 50, [(OBJ, blob(0x110, {0: VT[3]}, fill_seed)), vtable_region(read, 3)],
                                    [STEP_FRAME, SLOT_48], ecx=OBJ, registers=dict(FPU)))

    # The draw.
    model_file = [(ARCH, blob(0x440, {0x42C: FILEREC})), (ARCH2, blob(0x440, {0x42C: FILEREC2})),
                  (FILEREC, blob(0x20, {8: 0x40880000})), (FILEREC2, blob(0x20, {8: 0x40990000}))]
    for draw_check, toggle in ((0, 0), (5, 0), (5, 1), (5, 2), (5, 0xFFFFFFFF), (0xFFFFFFFF, 1)):
        obj = blob(0x110, {0: VT[3], 0x24: 0x1111, 0x34: 0x2222, 0x60: 0x1234, 0xB0: 0.5, 0xBC: MOTION, 0xC0: 0x44480000, 0xC4: 0x43480000,
                           0xD4: toggle})
        world = [(OBJ, obj), vtable_region(read, 3), (0xA8EE44, dword(TEXREC) + dword(ARCH) + dword(ARCH2)),
                 (TEXREC, blob(0x10, {0: TEX0, 4: TEX1, 8: TEX2}))] + model_file
        vectors.append(scenario(read, 0x62B514, 229, world, [check(draw_check)] + DRAWING, ecx=OBJ, registers=dict(FPU),
                                check=[draw_check]))

    # The release.
    free_list = Stub(0x800B5C, args=1)
    free_memory = Stub(0x857E98, args=1)
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for record in (0, TEXREC):
        for light in (0, ARCH):
            for body in (0, ARCH2):
                world = [(0xA8EE44, dword(record) + dword(body) + dword(light)), (TEXREC, blob(0x10, {0: TEX0, 4: TEX1, 8: TEX2}))]
                vectors.append(scenario(read, 0x62B5FC, 103, world, [free_list, free_memory, delete_archive], registers=dict(FPU)))

    # The constructor and the factory.
    stubs = [BASE_CTOR, APPLY_SPAWN, SPAWN_FLAGS, INIT_COLLIDERS, UPDATE_COLLIDERS, REGISTER]
    counts = (31, 1, 0, 2, 100, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x80000001)

    def world(obj, count=31):
        return [(OBJ, obj), (0xACA350, dword(0x5A5A1234)), (0x9C5F24, dword(0x9C5F24 + 3)), vtable_region(read, 3),
                image(read, 0x932560, 0x30), (0xA8EE44, dword(TEXREC) + dword(ARCH) + dword(ARCH2)), (TEXREC, blob(0x10, {4: TEX1})),
                (ARCH2, blob(0x440, {0x42C: FILEREC2, 0x430: MOTREC})), (FILEREC2, blob(0x20, {8: 0x40990000})),
                (MOTREC, blob(0x10, {4: MOTION})), (MOTION, blob(0x10, {4: count}))]

    for count in counts:
        obj = blob(0x110, {0xD0: 0, 0x68: 0.5})
        vectors.append(scenario(read, 0x62B6E0, 349, world(obj, count), stubs + [Stub(0x807AC0, ret=[7])], ecx=OBJ,
                                stack=[0x5A5A5A5A, 0x6B6B6B6B], registers=dict(FPU), mode=[7]))
    for kind in (0, 1, 2, 0xFFFFFFFF):
        for coordinate in (0.0, -1.0, 0.5, NAN):
            for mode in (0x1234,):
                obj = blob(0x110, {0xD0: kind, 0x68: coordinate})
                vectors.append(scenario(read, 0x62B6E0, 349, world(obj), stubs + [Stub(0x807AC0, ret=[mode])], ecx=OBJ,
                                        stack=[0x5A5A5A5A, 0x6B6B6B6B], registers=dict(FPU), mode=[mode]))
    for allocation in (0, OBJ):
        vectors.append(scenario(read, 0x62B664, 0x7B, world(blob(0x110, {0xD0: 2})),
                                [Stub(0x5CABA4, args=1, ret=[allocation])] + stubs + [Stub(0x807AC0, ret=[3])], stack=[0x7C7C7C7C],
                                registers=dict(FPU), allocation=[allocation], mode=[3]))

    # The loader.
    construct = construct_archive()
    for mode, cat6 in ((0, 0), (0, 1), (0x1C, 0), (0x1D, 0), (0x1B, 0), (0xFFFFFFFF, 2)):
        for allocations in ((ARCH, ARCH2, TEXREC), (0, ARCH2, TEXREC), (ARCH, 0, TEXREC), (ARCH, ARCH2, 0)):
            regions = [(0xA8EE44, blob(0x10, {}, 0x44)), (ARCH, blob(0x440, {0x42C: FILEREC})), (ARCH2, blob(0x440, {0x42C: FILEREC2})),
                       (FILEREC, blob(0x20, {0xC: 0x77})), (FILEREC2, blob(0x20, {0xC: 0x88})), (TEXREC, blob(0x20, {}, 0x55))]
            if 0 in allocations:
                regions.append((0, blob(0x1000, {0x42C: FILEREC2}, 0)))
            vectors.append(scenario(read, 0x62B840, 614, regions,
                                    mode_stubs(mode, cat6) + [alloc(*allocations), construct, Stub(0x8009DC, args=1, ret=[0x40990000])],
                                    registers=dict(FPU), mode=[mode], cat6=[cat6], alloc=list(allocations)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The ki_doa panel (vtable 0x00B29E20).

def ki_vectors(read):
    """Every function of the ki_doa panel."""
    vectors = []
    consts = image(read, 0x932680, 0xC0)
    step_global = (0xA8EE5C, dword(0xBCBF258C) + dword(0) + dword(0))
    ki_globals = lambda record=TEXREC, archive=ARCH: [(0xA8EE5C, dword(0xBCBF258C) + dword(record) + dword(archive))]

    def world(obj=None, extra=()):
        return [(OBJ, obj if obj is not None else blob(0x110, {0: VT[4]})), consts, step_global] + list(extra)

    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x62BAA8, 33, world(), [FREE, BASE_DTOR], ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x62BACC, 77, world(), [BASE_DTOR], ecx=OBJ, registers=dict(FPU)))

    for height in (-0.7, -0.69, -0.71, -1.0, 0.0, 5.0, NAN, -0.0):
        vectors.append(scenario(read, 0x62BB60, 28, world(blob(0x110, {0x6C: height})), [], ecx=OBJ, registers=dict(FPU)))
    fades = {0: [1.0, 0.15, 0.1, -0.5, NAN], 1: [0.9, 0.91, 0.8999999761581421, 0.0, NAN]}
    for phase in (0, 1, 2, 0xFFFFFFFF):
        for fade in fades[1 if phase == 1 else 0]:
            for height in (0.0, -1.0, NAN):
                obj = blob(0x110, {0xEC: fade, 0xF8: phase, 0x6C: height})
                vectors.append(scenario(read, 0x62BB7C, 135, world(obj), [], ecx=OBJ, registers=dict(FPU)))

    sound = Stub(0x814298, args=4, deref=[(1, 12)])
    for category in (0, 5, 0xB, 0xC, 0xD, 0x1F, 0xFFFFFFFF):
        for area in (0, 1, 7):
            extra = [(0x9F9860, dword(area))]
            vectors.append(scenario(read, 0x62BC04, 52, world(extra=extra), [Stub(0x807E68, ret=[category]), sound], ecx=OBJ,
                                    registers=dict(FPU), category=[category]))

    links = {0: {0x2C: 1}, 1: {0x2C: 2}}
    texture = [(TEXREC, blob(0x10, {0: TEX0, 4: TEX1, 8: TEX2}))]
    for draw_check, toggle in ((0, 0), (5, 0), (5, 1), (5, 2), (5, 3), (0xFFFFFFFF, 1)):
        obj = blob(0x110, {0: VT[4], 0x34: NODES[0], 0x60: 0x1234, 0xC0: 0x44480000, 0xC4: 0x43480000, 0xD4: toggle, 0xE8: 0.25,
                           0xEC: 0.5, 0xF0: 0.75, 0xF4: 1.0})
        extra = texture + tree(links) + common() + [image(read, 0x9FF9B0, 0x10), vtable_region(read, 4)] + ki_globals()
        vectors.append(scenario(read, 0x62BD3C, 254, [(OBJ, obj)] + extra, [check(draw_check)] + DRAWING, ecx=OBJ, registers=dict(FPU),
                                check=[draw_check]))

    free_list = Stub(0x800B5C, args=1)
    free_memory = Stub(0x857E98, args=1)
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for record in (0, TEXREC):
        for archive in (0, ARCH):
            extra = [(TEXREC, blob(0x10, {0: TEX0}))]
            vectors.append(scenario(read, 0x62BE3C, 84, ki_globals(record, archive) + extra, [free_list, free_memory, delete_archive],
                                    registers=dict(FPU)))

    def construct_world(keep, obj):
        return [(OBJ, obj), (0xACA350, dword(0x5A5A1234)), (0x9C5F6C, dword(0x9C5F6C + 5)), (0xAAB1CC, dword(keep)),
                (0xA8EE5C, dword(0xBCBF258C) + dword(TEXREC) + dword(ARCH)), (TEXREC, blob(0x10, {0: TEX0, 4: TEX1})),
                (ARCH, blob(0x440, {0x42C: FILEREC})), (FILEREC, blob(0x20, {8: 0x40880000, 0xC: 0x77})), vtable_region(read, 4)]

    stubs = [BASE_CTOR, APPLY_SPAWN, SPAWN_FLAGS]
    for keep in (0, 1):
        for kind in (0, 1, 2, 0xFFFFFFFF):
            for neg in (0x80000000, 0, 0xFFFFFFFF):
                obj = blob(0x110, {0xD0: kind, 0x88: neg, 0x6C: 0x1234})
                vectors.append(scenario(read, 0x62BF0C, 309, construct_world(keep, obj), stubs, ecx=OBJ, stack=[0x5A5A5A5A, 0x6B6B6B6B],
                                        registers=dict(FPU)))
    for allocation in (0, OBJ):
        vectors.append(scenario(read, 0x62BE90, 0x7B, construct_world(0, blob(0x110, {0xD0: 2})),
                                [Stub(0x5CABA4, args=1, ret=[allocation])] + stubs, stack=[0x7C7C7C7C], registers=dict(FPU),
                                allocation=[allocation]))

    vectors.append(scenario(read, 0x62C044, 11, [(0xA8EE5C, blob(0x10, {}, 0x33))], [], registers=dict(FPU)))
    construct = construct_archive()
    for allocations in ((ARCH, TEXREC), (0, TEXREC)):
        regions = [(0xA8EE5C, blob(0x10, {}, 0x44)), (ARCH, blob(0x440, {0x42C: FILEREC})), (FILEREC, blob(0x20, {0xC: 0x77})),
                   (TEXREC, blob(0x20, {}, 0x55))]
        if allocations[0] == 0:
            regions.append((0, blob(0x1000, {0x42C: FILEREC}, 0)))
        vectors.append(scenario(read, 0x62C050, 204, regions, [alloc(*allocations), construct, Stub(0x8009DC, args=1, ret=[0x40990000])],
                                registers=dict(FPU), alloc=list(allocations)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The slots the three vtables share.

def common_vectors(read):
    """The proximity check, the toggle sync and the sound forwarder."""
    vectors = []
    for kind in (0, 1, 2, 5, 0xFFFFFFFF):
        for toggle in (0, 1, 2):
            for answer in (0, 1, 2, 0xFFFFFFFF):
                obj = blob(0x110, {0xD0: kind, 0xD4: toggle})
                vectors.append(scenario(read, 0x62BB1C, 65, [(OBJ, obj)],
                                        [Stub(0x629CC8, regs=("ecx",), ret=[answer]), Stub(0x629C64, regs=("ecx",), ret=[answer])],
                                        ecx=OBJ, registers=dict(FPU), answer=[answer]))

    targets = {1: [0x629784, 0x62AC98, 0x62BB1C, 0x62BC38, 0x62ACCC, 0x62AD68],
               2: [0x629784, 0x61CDB0, 0x62BB1C],
               4: [0x629784, 0x62BB60, 0x62BB1C, 0x62BC38, 0x62BB7C, 0x62BC04]}
    for family, calls in targets.items():
        sound_slot = {1: 0x62AD68, 2: 0x61CDB0, 4: 0x62BC04}[family]
        vectors.append(scenario(read, 0x62BC38, 6, [(OBJ, blob(0x110, {0: VT[family]})), vtable_region(read, family)],
                                [Stub(sound_slot, regs=("ecx",))], ecx=OBJ, registers=dict(FPU)))
        for toggle in (0, 1, 2, 0xFFFFFFFF):
            for answer in (0, 1, 2, 0xFFFFFFFF):
                obj = blob(0x110, {0: VT[family], 0xD4: toggle, 0x1C: 0x12345678, 0xC8: 0x9ABCDEF0})
                world = [(OBJ, obj), vtable_region(read, family), (0xA9C4F4, dword(0x13572468)), (0xAAFCA0, dword(0x2468ACE0))]
                stubs = [Stub(t, regs=("ecx",), ret=[answer] if t == 0x62BB1C else [0]) for t in dict.fromkeys(calls)]
                stubs.append(Stub(0x8003E0, regs=("ecx",), deref=[("ecx", 12)]))
                vectors.append(scenario(read, 0x62BC40, 250, world, stubs, ecx=OBJ, registers=dict(FPU), trigger=[answer]))
    return vectors
