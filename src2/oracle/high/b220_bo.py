"""Batch 220, tag bo: 0x0065C844..0x0065E294, the third proximity cue's constructor and resources (vtable 0xB32F30), the labo city props (vtable 0xB330D0) and the forest laser fences (vtables 0xB33200 and 0xB33230).

The six labo prop factories (0x0065CAE8, 0x0065CC94, 0x0065CE40, 0x0065CFEC, 0x0065D198 and 0x0065D344), the laser factory 0x0065DA94 and the laser factory with its constructor inline
(0x0065DEB8) are not in the function table (the lib:crt entries 0x0065CBD1..0x0065D4E8 are the tails of the prop factories). Constructors, destructors and helpers inside the range run
for real. The marker call of 0x0065D89C passes a record with uninitialized padding halves, so a code cave clears them before the call.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
REC = 0x40210000
NEW = 0x40300000
PARENT = 0x40310000
ARCH = 0x40320000
POSE = 0x40330000
ANIM = 0x40350000
ANIM_VT = 0x40351000
VT = 0x40800000
NODES = 0x40500000
COLL = 0x40600000
RECORD_STATE = 0x40610000
CAVE = 0x40F00000
CHECK_FN = 0x00700030
DRAW_FNS = [0x00700040 + 0x10 * k for k in range(6)]

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def run(entry, size, regions, stubs=(), ecx=OBJ, stack=(), **extra):
    """One scenario with the x87 control word the original runs with."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = [v & 0xFFFFFFFF for v in stub.ret]
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0065C844_proximity_cue_third.json", third_cue_vectors())
    write("0065C9D8_labo_prop_lifecycle.json", labo_lifecycle_vectors())
    write("0065CAE8_labo_prop_factories.json", labo_factory_vectors())
    write("0065D4F0_labo_prop_draw.json", labo_draw_vectors())
    write("0065D740_fe_laser_lifecycle.json", laser_lifecycle_vectors())
    write("0065D89C_fe_laser_step.json", laser_step_vectors())
    write("0065D9D0_fe_laser_draw.json", laser_draw_vectors())
    write("0065DA94_fe_laser_construct.json", laser_construct_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The third proximity cue.

def third_cue_vectors():
    """The constructor (0x0065C844), the release (0x0065C8E0) and the loader (0x0065C924)."""
    vectors = []
    ctor_stubs = lambda model, tex: [Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
                                     Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=model), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=tex)]
    for archive, model, tex, desc in ((ARCH, 0x40730000, 0x40740000, 0x009C8000), (0, 0, 0, 0), (0xFFFFFFFF, 0xFFFFFFFF, 0x12345678, 0xFFFFFFFF)):
        regions = [(OBJ, blob(0x100)), (0x9C8124, dword(desc)), (0xB32F44, dword(0x007BA33C)), (0xA8F96C, dword(archive))]
        vectors.append(run(0x0065C844, 156, regions, ctor_stubs(model, tex), stack=[PARENT, REC]))
    release = [Stub(CHECK_FN, regs=("ecx",), args=1, pop=4), Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
    for animator in (0, ANIM):
        for archive in (0, ARCH):
            regions = [(0xA8F96C, dword(archive) + dword(animator) + dword(0x77)), (ANIM, blob(0x40, {0: ANIM_VT})), (ANIM_VT, blob(0x10, {0: CHECK_FN}))]
            vectors.append(run(0x0065C8E0, 68, regions, release))
    load = lambda block, model, animator: [Stub(0x008581C5, args=1, ret=block), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
                                           Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=model), Stub(0x0066F3D4, args=3, ret=animator)]
    for block, model, animator in ((NEW, 0x40750000, 0x40760000), (0, 0, 0), (NEW, 0xFFFFFFFF, 0xFFFFFFFF)):
        regions = [(0xA8F96C, dword(0x11111111) + dword(0x22222222) + dword(0x33333333))]
        vectors.append(run(0x0065C924, 180, regions, load(block, model, animator)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The labo city props.

def dtor_stubs():
    """The callees of the labo prop and laser destructors."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x007B4AEC, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def labo_lifecycle_vectors():
    """The deleting destructor (0x0065C9D8), the destructor (0x0065C9FC), the archive release (0x0065CA88), the draw dispatcher (0x0065CAB8) and the archive loader (0x0065D664)."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFF):
        for pose, word in ((0, 0), (POSE, 0x0002), (POSE, 0xFFFF)):
            vectors.append(run(0x0065C9D8, 33, [(OBJ, blob(0x100, {0: 0x11111111, 0xBC: pose})), (POSE, blob(0x10, {8: 0xAABB0000 | word}))], dtor_stubs(), stack=[flags]))
    for pose, word in ((0, 0), (POSE, 0x0000), (POSE, 0x8001), (POSE, 0x7FFE)):
        vectors.append(run(0x0065C9FC, 138, [(OBJ, blob(0x100, {0xBC: pose})), (POSE, blob(0x10, {8: 0xAABB0000 | word}))], dtor_stubs()))
    delete = [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
    for slots in ([0] * 6, [0x40700000 + 0x1000 * k for k in range(6)], [0, 0x40701000, 0, 0x40703000, 0, 0x40705000], [0x40700000, 0, 0, 0, 0, 0x40705000], [0, 0, 0, 0, 0x40704000, 0]):
        vectors.append(run(0x0065CA88, 46, [(0xA8F984, b"".join(dword(s) for s in slots))], delete))
    check = [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=0)] + [Stub(f, regs=("ecx",)) for f in DRAW_FNS]
    for kind in range(6):
        for answer in (1, 0, 2, 0xFFFFFFFF):
            if answer != 1 and kind not in (0, 5):
                continue
            stubs = [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=answer)] + check[1:]
            regions = [(OBJ, blob(0x100, {0: VT, 0xB0: kind, 0xB4: 400.0, 0xB8: 50.0 + kind})), (VT, blob(0x40, {0x24: CHECK_FN})),
                       (0x9C8140, b"".join(dword(f) for f in DRAW_FNS))]
            vectors.append(run(0x0065CAB8, 46, regions, stubs))
    loader = lambda blocks: [Stub(0x008581C5, args=1, ret=blocks), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)]
    full = image(0x9C82FC, 0x38)
    for blocks in ([NEW + 0x1000 * k for k in range(1, 7)], [NEW, 0, NEW + 0x2000, 0, 0, NEW + 0x5000], [0] * 6):
        vectors.append(run(0x0065D664, 219, [(0xA8F984, blob(0x18, seed=0x5A)), (0x9C82FC, full)], loader(blocks)))
    short = dword(4) + dword(0x9C8288) + dword(1) + dword(0x9C82A0) + dword(4) + dword(0x9C82D0) + dword(0xFFFFFFFF) + dword(0)
    vectors.append(run(0x0065D664, 219, [(0xA8F984, blob(0x18, seed=0x5A)), (0x9C82FC, short)], loader([NEW + 0x1000, NEW + 0x2000, 0])))
    empty = dword(0xFFFFFFFF) + dword(0x9C8288)
    vectors.append(run(0x0065D664, 219, [(0xA8F984, blob(0x18, seed=0x5A)), (0x9C82FC, empty)], loader([NEW])))
    return vectors


FACTORIES = [(0x0065CAE8, 0), (0x0065CC94, 1), (0x0065CE40, 2), (0x0065CFEC, 3), (0x0065D198, 4), (0x0065D344, 5)]


def labo_factory_vectors():
    """The six factories."""
    vectors = []
    record = bytes((0x31 + 7 * i) & 0xFF for i in range(0x40))
    for entry, kind in FACTORIES:
        for alloc in (NEW, 0):
            if alloc == 0 and kind not in (0, 3, 5):
                continue
            stubs = [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x007B4B48, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
                     Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B4F54, regs=("ecx",)),
                     Stub(0x0065F960, args=1, deref=[(0, 60)], ret=POSE + 0x100 * kind)]
            regions = [(NEW, blob(0x100)), (REC, record), (0xACA350, dword(PARENT)), (0x9C82F8, dword(0x009C9999)), (0xB330E4, dword(0x007BA33C)),
                       (0xA8F984, b"".join(dword(0x40700000 + 0x1000 * k) for k in range(6))), (0x9C8160, image(0x9C8160, 0x108))]
            vectors.append(run(entry, 0x1AA, regions, stubs, stack=[REC]))
    return vectors


def node_region(nodes):
    """A region of 0x40-byte model nodes: (flags, child index or None, next index or None) per node, floats identifying each vector."""
    data = bytearray()
    for index, (flags, child, following) in enumerate(nodes):
        cells = {0: flags, 4: 0xA000 + index, 0x2C: 0 if child is None else NODES + 0x40 * child, 0x30: 0 if following is None else NODES + 0x40 * following}
        for part in range(3):
            cells[8 + 4 * part] = 1.0 + index + part / 4
            cells[0x14 + 4 * part] = 2.0 + index + part / 4
            cells[0x20 + 4 * part] = 3.0 + index + part / 4
        data += blob(0x40, cells)
    return NODES, bytes(data)


def draw_stubs(root, tex=0x40770000):
    """The callees of the model tree draw."""
    return [Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=tex), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80),
            Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=root),
            Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x00830DF8, regs=("ecx", "edx"), deref=[("ecx", 12)]), Stub(0x00831290, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x008321D8, args=1)]


TREES = {
    "mixed": [(0, 3, 1), (0x100000 | 8 | 0x20, None, 2), (1 | 2 | 4 | 8 | 0x10, 4, None), (0x20, 5, 4), (0x10, 6, None), (0x100000, None, None), (0, None, None)],
    "single": [(0, None, None)],
    "skipped": [(0x10, 1, None), (0, None, None)],
    "all": [(0xFFFFFFFF, 1, 1), (0xFFFFFFFF, None, None)],
    "bits": [(2, None, 1), (4 | 0x20, None, 2), (8 | 1, None, 3), (0x100000 | 2 | 4 | 8 | 1, None, None)],
    "deep": [(0, 1, 3), (0x20, 2, 4), (0x100000, None, None), (0, None, None), (0x100000 | 0x20, None, None)],
}


def labo_draw_vectors():
    """The model tree draw (0x0065D4F0), its subtree draw (0x0065D5C8) and the dispatcher into it (0x0065CAB8)."""
    vectors = []
    pose = {0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234}
    for name, nodes in TREES.items():
        regions = [(OBJ, blob(0x100, {**pose, 0xAC: ARCH})), node_region(nodes)]
        vectors.append(run(0x0065D4F0, 215, regions, draw_stubs(NODES)))
        vectors.append(run(0x0065D5C8, 153, [(OBJ, blob(0x100, pose)), node_region(nodes)], draw_stubs(NODES), stack=[NODES]))
    regions = [(OBJ, blob(0x100, {**pose, 0: VT, 0xB0: 2, 0xB4: 400.0, 0xB8: 50.0, 0xAC: ARCH})), (VT, blob(0x40, {0x24: CHECK_FN})), (0x9C8140, image(0x9C8140, 0x18)),
               node_region(TREES["mixed"])]
    for answer in (1, 0):
        vectors.append(run(0x0065CAB8, 46, regions, [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=answer)] + draw_stubs(NODES)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The forest laser fences.

def laser_lifecycle_vectors():
    """The deleting destructors and destructors (0x0065D740, 0x0065D764, 0x0065D7CC, 0x0065D7F0), the release (0x0065D858) and the loader (0x0065E174)."""
    vectors = []
    for entry, size, deleting in ((0x0065D740, 33, True), (0x0065D764, 102, False), (0x0065D7CC, 33, True), (0x0065D7F0, 102, False)):
        for flags in ((0, 1, 2, 3, 0xFFFFFFFF) if deleting else (None,)):
            vectors.append(run(entry, size, [(OBJ, blob(0x100, {0: 0x11111111}))], dtor_stubs(), stack=[] if flags is None else [flags]))
    release = [Stub(0x004066A8, regs=("ecx",), args=1, pop=4), Stub(0x00829DE0, regs=("ecx",)), Stub(0x0082E960, args=1)]
    for archive in (0, ARCH):
        for textures in (0, 0x40780000, 0xFFFFFFFF):
            vectors.append(run(0x0065D858, 67, [(0xA8F9B8, dword(archive) + dword(textures))], release))
    table = image(0x938A68, 0x34)
    for area, block in ((0x16, NEW), (0x17, NEW), (0x1D, NEW), (0x1E, NEW), (0x21, NEW), (0x22, NEW), (0x23, NEW), (0x24, NEW), (0, NEW), (0xFFFFFFFF, NEW), (0x17, 0), (0x1E, 0)):
        stubs = [Stub(0x00807AC0, ret=area), Stub(0x008581C5, args=1, ret=block), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x008009DC, args=1, ret=0x40790000)]
        vectors.append(run(0x0065E174, 286, [(0xA8F9B8, dword(0x11111111) + dword(0x22222222)), (0x938A68, table)], stubs))
    return vectors


def marker_cave():
    """The patches that route the call of 0x0065D917 through a cave which clears the padding halves of the three word arguments."""
    clear = b"".join(b"\x81\x64\x24" + bytes([offset]) + struct.pack("<I", 0xFFFF) for offset in (8, 0x10, 0x14))
    cave = clear + b"\xe8" + struct.pack("<i", 0x00805804 - (CAVE + len(clear) + 5)) + b"\xe9" + struct.pack("<i", 0x0065D91C - (CAVE + len(clear) + 10))
    return [(0x0065D917, b"\xe9" + struct.pack("<i", CAVE - (0x0065D917 + 5))), (CAVE, cave)]


def step_regions(state=0, frame=0.5, count=10, flag_word=3, parity=0, yaw=0x1234, mode=2, step=0.9, tables=None):
    """The memory of the laser step helpers."""
    cells = {0xB4: state, 0xB8: frame, 0xC4: RECORD_STATE, 0xB0: ("h", flag_word), 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: yaw, 0x8C: parity}
    return [(OBJ, blob(0x100, cells)), (RECORD_STATE, blob(0x10, {4: count})), (0xAAFDB8, dword(mode)), (0x938ADC, dword(fb(step))),
            (0x938AA0, tables or image(0x938AA0, 0x10))]


def step_stubs(flag=0):
    """The callees of the laser step helpers."""
    return [Stub(0x00816EEC, args=1, ret=flag), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8),
            Stub(0x00805804, args=6, deref=[(0, 12)])]


def laser_step_vectors():
    """The helpers 0x0065D924, 0x0065D954 and 0x0065DD34, the steps 0x0065D89C and 0x0065DD18."""
    vectors = []
    split = dword(0) + dword(0x4F800000) + dword(0) + dword(0x4F000000)
    for flag in (0, 1, 2, 0x100, 0x101, 0xFFFFFF01, 0xFFFFFFFF):
        for flag_word in (3, 0xFFFF):
            vectors.append(run(0x0065D924, 47, step_regions(1, flag_word=flag_word), step_stubs(flag)))
    for entry, size in ((0x0065D954, 122), (0x0065DD34, 122)):
        for frame, count, flag in ((0.0, 10, 0), (0.0, 10, 1), (0.0, 10, 0x201), (8.5, 10, 0), (8.5, 10, 1), (9.1, 10, 2), (0.0, 0, 0), (0.0, 1, 0), (0.0, 1, 1), (0.1, 2, 0x100),
                                   (2.5e9, 0, 0), (2.5e9, 0x80000000, 0), (2.5e9, 0x80000001, 1), (1.0e10, 0, 0), (float("inf"), 5, 0), (-3.0, 5, 0)):
            vectors.append(run(entry, size, step_regions(0, frame, count, tables=split), step_stubs(flag)))
        vectors.append(run(entry, size, step_regions(0, NAN, 5), step_stubs(0)))
        vectors.append(run(entry, size, step_regions(0, 1.0, 5, step=0.25), step_stubs(1)))
    for state in (0, 1, 2, 0xFFFFFFFF):
        for flag in (0, 1):
            vectors.append(run(0x0065DD18, 27, step_regions(state, 8.5, 10), step_stubs(flag)))
    for state, flag in ((0, 0), (0, 1), (0, 5), (1, 0), (1, 1), (1, 0x100), (2, 0), (0xFFFFFFFF, 1)):
        for parity in (0, 1, 2, 3, 0xFFFFFFFF, 0xFFFFFFFE, 0x80000001, 0x7FFFFFFF):
            if parity not in (0, 1, 0xFFFFFFFF, 0x80000001) and (state, flag) not in ((0, 0), (1, 0)):
                continue
            vectors.append(run(0x0065D89C, 133, step_regions(state, 8.5, 10, parity=parity, yaw=0x12345678 + parity), step_stubs(flag), patches=marker_cave()))
    for mode in (0, 1, 3, 0xFFFFFFFF):
        vectors.append(run(0x0065D89C, 133, step_regions(0, 0.5, 10, mode=mode), step_stubs(0), patches=marker_cave()))
    return vectors


def draw_state_regions(state, level=2, check_vt=True, enabled=1, frame=3.5):
    """The memory of the laser draws: the object, its vtable, the textures and frame table."""
    cells = {0: VT, 0xB4: state, 0xB8: frame, 0xAC: level, 0xBC: 0x40810000, 0xC0: 0x40820000, 0xC4: 0x40830000, 0xD8: enabled, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234}
    for part in range(4):
        cells[0xC8 + 4 * part] = 0x40840000 + 0x100 * part
    return [(OBJ, blob(0x100, cells)), (VT, blob(0x40, {0x24: CHECK_FN})), (0xA8F9BC, dword(0x40850000)), (0x938ACC, image(0x938ACC, 8))]


def draw_stubs_laser(check):
    """The callees of the laser draws."""
    return [Stub(CHECK_FN, regs=("ecx",), args=2, pop=8, ret=check), Stub(0x0081A588, args=2), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80),
            Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00831758, regs=("ecx",)), Stub(0x0082DBAC),
            Stub(0x0082DAB0), Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4)]


def laser_draw_vectors():
    """The draws 0x0065D9D0 and 0x0065DDB0 and the static draw 0x0065DE80."""
    vectors = []
    for entry, size in ((0x0065D9D0, 194), (0x0065DDB0, 208)):
        for state in (0, 1, 2, 0xFFFFFFFF):
            for check in (1, 0, 0xFFFFFFFF):
                if check != 1 and state != 0:
                    continue
                for enabled in ((1, 0) if entry == 0x0065DDB0 else (1,)):
                    vectors.append(run(entry, size, draw_state_regions(state, enabled=enabled), draw_stubs_laser(check)))
        for level in (0, 1, 3):
            vectors.append(run(entry, size, draw_state_regions(0, level=level, frame=NAN), draw_stubs_laser(1)))
    vectors.append(run(0x0065DE80, 55, draw_state_regions(1), draw_stubs_laser(1)))
    vectors.append(run(0x0065DE80, 55, draw_state_regions(0, frame=0.0), draw_stubs_laser(1)))
    return vectors


def construct_nodes(chain):
    """A posed model whose +0x2C child chain holds chain nodes; returns its (region base, body) pair."""
    cells = {0x2C: NODES + 0x40 if chain else 0}
    data = bytearray(blob(0x40, cells))
    for index in range(chain):
        data += blob(0x40, {4: 0xB000 + index, 0x30: NODES + 0x40 * (index + 2) if index + 1 < chain else 0})
    return NODES, bytes(data)


def laser_object(cells):
    """An object region of 0xE0 bytes with the collider pointer, the beam id word and the floats the constructors read."""
    base = {0xA4: COLL, 0x68: 1.0, 0x84: 0x12345678, 0x8C: 0, 0x6C: 5.5, 0x70: 6.5, 0xA8: 3, 0x30: 0x00001000}
    base.update(cells)
    return OBJ, blob(0xE0, base)


def construct_regions(cells, chain=2, extra=()):
    """The memory of the laser constructors."""
    return [laser_object(cells), (REC, blob(0x40)), (0xACA350, dword(PARENT)), (0x9C84D8, dword(0x009CAAAA) + dword(0x009CBBBB)), (0xB33214, dword(0x007BA33C)),
            (0xB33244, dword(0x007BA33C)), (0xA8F9B8, dword(ARCH)), construct_nodes(chain), (COLL, blob(0x100, seed=0x6B)), (0x9C82B0, image(0x9C82B0, 0x150))] + list(extra)


def construct_stubs(alloc=OBJ, models=(0x40910000, 0x40920000), motion=0x40930000):
    """The callees of the laser factories and constructors (the models list holds the first and second archive model; the second is the posed model)."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x007B4B48, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
            Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models)), Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=motion),
            Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B4F54, regs=("ecx",)), Stub(0x007B999C, args=1),
            Stub(0x007B52EC, regs=("ecx",), args=2, pop=8)]


def laser_construct_vectors():
    """The first factory (0x0065DA94), the first constructor (0x0065DB10) and the second factory with its constructor inline (0x0065DEB8)."""
    vectors = []
    models = (0x40910000, NODES)
    for alloc in (OBJ, 0):
        vectors.append(run(0x0065DA94, 126, construct_regions({}), construct_stubs(alloc, models), stack=[REC]))
    cases = [dict(), {0x68: 0.0}, {0x68: 1.5}, {0x68: 2.0}, {0x68: 3.0}, {0x68: 7.5}, {0x68: -1.0}, {0x68: -0.0}, {0x68: NAN}, {0x68: 3.0e10}, {0x68: 2.99999},
             {0x8C: 1}, {0x8C: 2}, {0x8C: 3}, {0x8C: 0xFFFFFFFF}, {0x8C: 0xFFFFFFFE}, {0x8C: 0x80000000}, {0x84: 0}, {0x84: 0xFFFF0001}, {0x30: 0xFFFFFFFF}]
    for cells in cases:
        vectors.append(run(0x0065DB10, 518, construct_regions(cells, chain=3), construct_stubs(OBJ, models), stack=[PARENT, REC]))
    for chain in (0, 1, 2, 3, 4, 5, 7):
        for parity in (0, 1):
            vectors.append(run(0x0065DB10, 518, construct_regions({0x8C: parity}, chain=chain), construct_stubs(OBJ, models), stack=[PARENT, REC]))
    for alloc in (OBJ, 0):
        vectors.append(run(0x0065DEB8, 700, construct_regions({0xA8: 3}), construct_stubs(alloc, models), stack=[REC]))
    second_cases = [{0x8C: 0}, {0x8C: 1}, {0x8C: 2}, {0x8C: 0xFFFFFFFF}, {0x8C: 0x80000000}, {0x8C: 0, 0xA8: 0}, {0x8C: 5, 0xA8: 1}, {0x8C: 5, 0xA8: 2}, {0x8C: 5, 0xA8: 6},
                    {0x8C: 5, 0xA8: 0xFFFFFFFF}, {0x8C: 1, 0xA8: 6}, {0x68: 2.0, 0x8C: 1}, {0x68: -4.0}, {0x68: NAN, 0x8C: 1}, {0x68: 9.0e9, 0x84: 0x7FFF}]
    for cells in second_cases:
        for chain in (0, 5):
            if chain == 0 and cells.get(0x8C, 0) not in (1, 0xFFFFFFFF):
                continue
            vectors.append(run(0x0065DEB8, 700, construct_regions({0xA8: 3, **cells}, chain=chain), construct_stubs(OBJ, models), stack=[REC]))
    return vectors
