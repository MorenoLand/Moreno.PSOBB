"""Batch 196, tag m: the saku fences (4x2, 6x2, 4x4, 6x4) and the jungle grass object at 0x00625698..0x00626B7C."""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario, word

OBJ = 0x40200000
NODE = 0x40500000
ARCH = 0x40700000
FILEREC = 0x40710000
MOTREC = 0x40720000
MOTION = 0x40730000
HOLDER = 0x40600000
DEBUG_GLOBAL = 0x00AAFDB8
FPU = {"fpcw": X87_DOUBLE}

F0, F1, F2 = 0x00000000, 0x3F800000, 0x40000000
NAN, NEG, INF = 0x7FC00000, 0xBF800000, 0x7F800000

VARIANTS = {
    "4x2": dict(vt=0xB28820, typ=0x9C5784, g24=0xA8ED24, g28=0xA8ED28, table=0x9C56E0, count=3, bml=0x9C5774, height=0x42200000,
                deleting=0x6258D0, destroy=0x6258F4, release=0x625980, ctor=0x625A68, load=0x625BD0),
    "6x2": dict(vt=0xB28900, typ=0x9C5844, g24=0xA8ED30, g28=0xA8ED34, table=0x9C57A0, count=3, bml=0x9C5834, height=0x42200000,
                deleting=0x625CBC, destroy=0x625CE0, release=0x625D68, ctor=0x625E50, load=0x625FB8),
    "4x4": dict(vt=0xB289E0, typ=0x9C59E0, g24=0xA8ED3C, g28=0xA8ED40, table=0x9C5860, count=8, bml=0x9C59D0, height=0x42200000,
                deleting=0x6260A4, destroy=0x6260C8, release=0x626160, ctor=0x626248, load=0x6263B0),
    "6x4": dict(vt=0xB28AC0, typ=0x9C5B80, g24=0xA8ED48, g28=0xA8ED4C, table=0x9C5A00, count=8, bml=0x9C5B70, height=0x42480000,
                deleting=0x62649C, destroy=0x6264C0, release=0x626554, ctor=0x626638, load=0x6267A0),
}
TEXTURE_NAMES = (0x931B74, 0x931B8C, 0x931BA4)


class MarkerStub(Stub):
    """The debug marker callee: the upper halves of its word slots are never initialized, so they are masked in the log."""

    def line(self, entry, frame=None):
        ident, _, _ = struct.unpack_from("<3I", entry, 0)
        a = struct.unpack_from("<8I", entry, 0x0C)
        text = f"{ident:08x} {word(a[0])} {word(a[1])} {a[2] & 0xFFFF:08x} {word(a[3])} {a[4] & 0xFFFF:08x} {a[5] & 0xFFFF:08x}"
        return text + " +" + (entry[0x2C:0x38].hex() if a[0] else "null")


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


def world(read, v, obj=None, *, debug=0, textures=HOLDER, archive=ARCH, count=31, zero_page=False, extra=(), small=False):
    """The memory every fence vector starts from; v is the variant record (small: only the object, vtable, debug flag and node)."""
    regions = [
        (OBJ, obj if obj is not None else blob(0xE0)),
        (v["vt"], read(v["vt"], 0x40)),
        (DEBUG_GLOBAL, dword(debug)),
    ]
    if small:
        regions.append((NODE, numbered(0x80, 0x55550000)))
    else:
        regions += [
            (v["typ"], read(v["typ"], 4)),
            (v["g24"], dword(textures) + dword(archive)),
            (HOLDER, numbered(0x10, 0x66660000)),
            (ARCH, blob(0x440, [(0x42C, FILEREC), (0x430, MOTREC)])),
            (FILEREC, numbered(0x20, 0x77770000)),
            (MOTREC, blob(0x10, [(4, MOTION)])),
            (MOTION, blob(0x10, [(4, count)])),
        ]
    regions += list(extra)
    if zero_page:
        regions.append((0, bytes(0x1000)))
    return regions


def obj_cells(vt, **fields):
    """An object body with the vtable and the named dword offsets set."""
    cells = [(0, vt)]
    cells += [(int(name[1:], 16), value) for name, value in fields.items()]
    return blob(0xE0, cells)


def step_stubs(paused=(0,), near=(1,), switch=(1,), debug=None):
    """The callees of the state step with their return values."""
    stubs = [Stub(0x4F7C84, ret=list(paused)), Stub(0x61CDB0, regs=("ecx",)),
             Stub(0x6134C8, args=1, regs=("ecx",), pop=4, ret=list(near)), Stub(0x816EEC, args=1, ret=list(switch)),
             Stub(0x8144B0, args=5, deref=[(2, 12)]), MarkerStub(0x805804, args=6, deref=[(0, 12)]),
             Stub(0x7B52C4, args=2, regs=("ecx",), pop=8), Stub(0x7B52EC, args=2, regs=("ecx",), pop=8)]
    if debug is not None:
        stubs.append(Stub(0x625650, regs=("ecx",), ret=[debug], st0=True))
    return stubs


def check_vectors(read, entry, size):
    """The open or close check over modes, player distances and switch results."""
    vectors = []
    for name in ("4x2", "4x4"):
        v = VARIANTS[name]
        for mode in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000):
            for near in (0, 1, 2, 0xFFFFFFFF):
                for switch in (0, 1):
                    if mode != 1 and near != 1:
                        continue
                    if mode != 2 and switch != 0:
                        continue
                    obj = obj_cells(v["vt"], o0xAC=1 if entry == 0x62581C else 0, o0xC8=mode, o0xCC=0xABCD1234, o0xD0=7)
                    vectors.append(scenario(read, entry, size, world(read, v, obj, small=True), step_stubs(near=[near], switch=[switch]), ecx=OBJ,
                                            registers=dict(FPU), near=[near], switch=[switch]))
        for switch in (1, 0x101, 0x100, 2, 0xFFFFFFFF, 0xFFFFFF01, 0x7FFFFF01):
            obj = obj_cells(v["vt"], o0xAC=1 if entry == 0x62581C else 0, o0xC8=2, o0xCC=0xABCD0123, o0xD0=7)
            vectors.append(scenario(read, entry, size, world(read, v, obj, small=True), step_stubs(switch=[switch]), ecx=OBJ,
                                    registers=dict(FPU), near=[1], switch=[switch]))
        for near in (1, 3, 0x80000001):
            obj = obj_cells(v["vt"], o0xAC=1 if entry == 0x62581C else 0, o0xC8=1, o0xCC=0xFFFF0000, o0xD0=7)
            vectors.append(scenario(read, entry, size, world(read, v, obj, small=True), step_stubs(near=[near]), ecx=OBJ,
                                    registers=dict(FPU), near=[near], switch=[1]))
    return vectors


def update_vectors(read):
    """The state step over every vtable: pause, state, mode, frame wrap and debug marker."""
    vectors = []

    def run(name, *, paused=0, state=0, mode=0, near=1, switch=1, b0=F0, b4=0x40A00000, debug=0, angle=0x1234, debug_ret=NEG,
            flag=0, switch_word=0xABCD1234):
        v = VARIANTS[name]
        obj = obj_cells(v["vt"], o0xAC=state, o0xB0=b0, o0xB4=b4, o0xC8=mode, o0xCC=switch_word, o0xD0=flag, o0x60=angle)
        vectors.append(scenario(read, 0x625740, 218, world(read, v, obj, debug=debug, small=True),
                                step_stubs([paused], [near], [switch], debug_ret if name in ("4x4", "6x4") else None), ecx=OBJ,
                                registers=dict(FPU), paused=[paused], near=[near], switch=[switch], debug=debug_ret))

    for name in VARIANTS:
        for paused in (0, 1, 2, 0xFFFFFFFF):
            run(name, paused=paused, state=0, mode=1)
        wide = name in ("4x2", "4x4")
        for state in (0, 1, 2, 3, 0xFFFFFFFF) if wide else (0, 1, 2):
            for mode in (0, 1, 2, 3) if wide else (1, 2):
                run(name, state=state, mode=mode, near=1, switch=1)
                run(name, state=state, mode=mode, near=0, switch=0)
        for state in (0, 1):
            run(name, state=state, mode=1, near=2)
            run(name, state=state, mode=2, switch=0x101, switch_word=0xFFFF)
    for name in ("4x2", "4x4"):
        # The frame: below the limit, at the edge, above it (wrapping), rounding, negatives, infinities and NaNs.
        for b0, b4 in ((F0, 0x40A00000), (0x40800000, 0x40A00000), (0x40880000, 0x40A00000), (0x40900000, 0x40A00000),
                       (0x4B800000, 0x4B800000), (0x4B800000, 0x4C000000), (0x4B7FFFFF, 0x4B800000), (0xC0000000, 0x40A00000),
                       (NEG, F0), (0x80000000, 0x80000000), (F0, F0), (F1, F0), (INF, 0x40A00000), (INF, INF), (0xFF800000, F0),
                       (NAN, 0x40A00000), (0x40A00000, NAN), (0x00000001, 0x00000001), (0x007FFFFF, F1), (0x7F7FFFFF, 0x7F7FFFFF),
                       (0x3F800000, 0x40000000), (0x41200000, 0x3F000000), (0x42C80000, 0x42C60000), (0x3F7FFFFF, 0x3F7FFFFF)):
            run(name, state=2, b0=b0, b4=b4)
    # The debug marker: every debug mode, both states, the colors and the angle word, and the value slot over its sign cases.
    for name in VARIANTS:
        for debug in (0, 1, 2, 3, 0x80000002):
            run(name, state=2, debug=debug)
        for state in (0, 1, 2):
            run(name, state=state, debug=2, mode=0, angle=0xFFFFC000)
        for angle in (0, 0x1234, 0xFFFF, 0x10000, 0x7FFFFFFF, 0x80000000, 0xFFFFBFFF, 0xFFFFFFFF, 0x12345678):
            run(name, state=1, debug=2, angle=angle)
    for name in ("4x4", "6x4"):
        for debug_ret in (NEG, 0x80000000, F0, 0x00000001, F1, 0x41200000, NAN, 0xFFC00000, 0xFF800000, INF, 0xBF000000, 0x7F7FFFFF):
            run(name, state=2, debug=2, debug_ret=debug_ret)
            run(name, state=0, debug=2, debug_ret=debug_ret, mode=1)
    return vectors


def render_vectors(read):
    """The renderer over the draw check and the open flag, with several node contents."""
    vectors = []
    stubs = lambda draw: [Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[draw]), Stub(0x82D7B0), Stub(0x82DA80),
                          Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
                          Stub(0x829CC8, regs=("ecx",)), Stub(0x83BD00, args=1, regs=("ecx", "edx"), pop=4),
                          Stub(0x830C04, regs=("ecx", "edx")), Stub(0x82E9E4, regs=("ecx", "edx")),
                          Stub(0x831290, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x8321D8, args=1)]
    for name in VARIANTS:
        v = VARIANTS[name]
        for draw in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
            for flag in (0, 1):
                obj = obj_cells(v["vt"], o0x24=0x66660001, o0x34=NODE, o0x38=F1, o0x3C=F2, o0x40=0x40400000, o0x60=0x1234, o0xB0=0x3FC00000,
                                o0xBC=0x40730000, o0xC0=0x43C80000, o0xC4=0x42200000, o0xD0=flag)
                vectors.append(scenario(read, 0x625698, 168, world(read, v, obj, small=True), stubs(draw), ecx=OBJ, registers=dict(FPU), draw=[draw]))
        for flag in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
            for angle, frame, range_, height in ((0, F0, 0x43C80000, 0x42200000), (0xFFFF, 0x7FC00000, 0x42C80000, 0x00000000),
                                                 (0x80000000, 0x3FC00000, 0xFFFFFFFF, 0x7FFFFFFF)):
                obj = obj_cells(v["vt"], o0x24=0x66660002, o0x34=NODE + 0x20, o0x38=0x41200000, o0x3C=0x41A00000, o0x40=0xC0000000,
                                o0x60=angle, o0xB0=frame, o0xBC=0x40730010, o0xC0=range_, o0xC4=height, o0xD0=flag)
                vectors.append(scenario(read, 0x625698, 168, world(read, v, obj, small=True), stubs(1), ecx=OBJ, registers=dict(FPU), draw=[1]))
        if name in ("4x2", "6x4"):
            obj = obj_cells(v["vt"], o0x24=0, o0x34=0x40510000, o0x60=7, o0xD0=1)
            vectors.append(scenario(read, 0x625698, 168, world(read, v, obj, small=True, extra=[(0x40510000, numbered(0x80, 0x99990000))]),
                                    stubs(1), ecx=OBJ, registers=dict(FPU), draw=[1]))
    return vectors


def destroy_vectors(read, v, deleting, destroy):
    """The deleting destructor and the destructor of one fence."""
    vectors = []
    free, unregister = Stub(0x5C2F74, args=1), Stub(0x7B4E84, args=1)
    release, base = Stub(0x7B9C8C, regs=("ecx",)), Stub(0x625600, regs=("ecx",))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, deleting, 33, world(read, v), [free, unregister, release, base], ecx=OBJ, stack=[flags],
                                registers=dict(FPU)))
    vectors.append(scenario(read, destroy, 102, world(read, v), [unregister, release, base], ecx=OBJ, registers=dict(FPU)))
    return vectors


def release_vectors(read, v):
    """The resource release over the texture holder and the archive being set or not."""
    vectors = []
    free_list, free_memory = Stub(0x800B5C, args=1), Stub(0x857E98, args=1)
    delete = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for textures, archive in ((0, 0), (HOLDER, 0), (0, ARCH), (HOLDER, ARCH)):
        vectors.append(scenario(read, v["release"], 106 if v["release"] != 0x626554 else 102, world(read, v, textures=textures, archive=archive),
                                [free_list, free_memory, delete], registers=dict(FPU)))
    # The first list release clears the holder global, so nothing more is freed and the entries are read from page zero.
    clearing = Stub(0x800B5C, args=1, stores=[(v["g24"], 0)])
    vectors.append(scenario(read, v["release"], 106 if v["release"] != 0x626554 else 102,
                            world(read, v, textures=HOLDER, archive=ARCH, zero_page=True),
                            [clearing, free_memory, delete], registers=dict(FPU), stores=[[0x800B5C, v["g24"], 0]]))
    return vectors


def construct_vectors(read, v):
    """The constructor over frame counts, texture variants and open conditions."""
    vectors = []
    stubs = lambda: [Stub(0x625658, args=1, regs=("ecx",), pop=4), Stub(0x7BA33C, args=1, regs=("ecx",), pop=4),
                     Stub(0x7B9A88, args=2, regs=("ecx",), pop=8), Stub(0x7B999C, args=1), Stub(0x7B4F54, regs=("ecx",))]
    for count, argument, record in ((31, 0x40800000, 0x40810000), (1, 5, 6), (0, 0, 0), (2, 1, 2), (61, 0x11, 0x22), (100, 3, 4),
                                    (0x7FFFFFFF, 7, 8), (0x80000000, 9, 10), (0xFFFFFFFF, 11, 12), (0x80000001, 13, 14),
                                    (7, 0xFFFFFFFF, 0xFFFFFFFF)):
        vectors.append(scenario(read, v["ctor"], 360, world(read, v, count=count), stubs(), ecx=OBJ, stack=[argument, record],
                                registers=dict(FPU)))
    for variant in (0, 1, 2, 3, 4, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE):
        obj = blob(0xE0, [(0x88, variant), (0x84, 0x80)])
        vectors.append(scenario(read, v["ctor"], 360, world(read, v, obj), stubs(), ecx=OBJ, stack=[1, 2], registers=dict(FPU)))
    for switch in (0, 1, 0xFF, 0x100, 0x101, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE, 0xFFFF, 0x10000):
        obj = blob(0xE0, [(0x88, 2), (0x84, switch)])
        vectors.append(scenario(read, v["ctor"], 360, world(read, v, obj), stubs(), ecx=OBJ, stack=[3, 4], registers=dict(FPU)))
    return vectors


def load_vectors(read, v):
    """The loader over a failed or a successful archive allocation."""
    vectors = []
    for new, holder, lists in ((ARCH, HOLDER, (0x40B00001, 0x40B00002, 0x40B00003)), (ARCH, HOLDER, (0, 0xFFFFFFFF, 0x80000000)),
                               (0, HOLDER, (5, 6, 7))):
        stubs = [Stub(0x8581C5, args=1, ret=[new, holder]), Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14),
                 Stub(0x8009DC, args=1, ret=list(lists))]
        vectors.append(scenario(read, v["load"], 234, world(read, v, textures=0x11112222, archive=0x33334444, zero_page=new == 0), stubs,
                                registers=dict(FPU), new=[new, holder], list=list(lists)))
    return vectors


def fence_vectors(read, name):
    """Every function of one fence variant that is not shared."""
    v = VARIANTS[name]
    vectors = destroy_vectors(read, v, v["deleting"], v["destroy"])
    vectors += release_vectors(read, v)
    vectors += construct_vectors(read, v)
    vectors += load_vectors(read, v)
    return vectors


def slot_vectors(read, name, open_entry, close_entry, count):
    """The open and close slots: they set or clear bit 8 in the flags of their colliders and the open state."""
    v = VARIANTS[name]
    vectors = []
    stubs = [Stub(0x7B52C4, args=2, regs=("ecx",), pop=8), Stub(0x7B52EC, args=2, regs=("ecx",), pop=8)]
    for entry, size in ((open_entry, 27 if count == 1 else 46), (close_entry, 23 if count == 1 else 43)):
        if entry is None:
            continue
        for state, flag in ((0, 0), (1, 1), (2, 5), (0xFFFFFFFF, 0x80000000)):
            obj = obj_cells(v["vt"], o0xAC=state, o0xD0=flag)
            vectors.append(scenario(read, entry, size, world(read, v, obj, small=True), stubs, ecx=OBJ, registers=dict(FPU)))
    return vectors


def grass_world(read, obj=None, *, textures=HOLDER, archive=ARCH, zero_page=False):
    """The memory of a jungle grass vector."""
    regions = [(OBJ, obj if obj is not None else blob(0xA0)), (0xB28BA0, read(0xB28BA0, 0x40)), (0x9C5BBC, read(0x9C5BBC, 4)),
               (0xA8ED54, dword(textures) + dword(archive)), (HOLDER, numbered(0x10, 0x66660000))]
    if zero_page:
        regions.append((0, bytes(0x1000)))
    return regions


def grass_vectors(read):
    """The jungle grass object: destructors, constructor, renderer, release and loader."""
    vectors = []
    free, base = Stub(0x5C2F74, args=1), Stub(0x7BA1F0, regs=("ecx",))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x62688C, 33, grass_world(read), [free, base], ecx=OBJ, stack=[flags], registers=dict(FPU)))
    vectors.append(scenario(read, 0x6268B0, 77, grass_world(read), [base], ecx=OBJ, registers=dict(FPU)))
    for spawn in (0, 1, 2, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE):
        obj = blob(0xA0, [(0x84, spawn)])
        stubs = [Stub(0x7BA278, args=1, regs=("ecx",), pop=4), Stub(0x7BA33C, args=1, regs=("ecx",), pop=4)]
        vectors.append(scenario(read, 0x626A20, 146, grass_world(read, obj), stubs, ecx=OBJ, stack=[0x40800000 + spawn, 0x40810000],
                                registers=dict(FPU)))
    render_stubs = lambda draw: [Stub(0x7BA468, args=2, regs=("ecx",), pop=8, ret=[draw]), Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0),
                                 Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x82D8BC, regs=("ecx", "edx")),
                                 Stub(0x5B8610, args=1, regs=("ecx",), pop=4, ret=[0x40E00001]), Stub(0x831758, regs=("ecx",)),
                                 Stub(0x82DA80)]
    for draw in (0, 1, 2, 0xFFFFFFFF, 0x80000000):
        for index, angle in ((0, 0x1234), (1, 0xFFFF), (5, 0x80000000)):
            obj = blob(0xA0, [(0, 0xB28BA0), (0x38, F1), (0x3C, F2), (0x40, 0x40400000), (0x60, angle), (0x90, index)])
            vectors.append(scenario(read, 0x626900, 93, grass_world(read, obj), render_stubs(draw), ecx=OBJ, registers=dict(FPU),
                                    draw=[draw]))
    for textures, archive in ((0, 0), (HOLDER, 0), (0, ARCH), (HOLDER, ARCH)):
        stubs = [Stub(0x829DE0, regs=("ecx",)), Stub(0x82E960, args=1), Stub(0x4066A8, args=1, regs=("ecx",), pop=4)]
        vectors.append(scenario(read, 0x626960, 67, grass_world(read, textures=textures, archive=archive), stubs, registers=dict(FPU)))
    stubs = [Stub(0x829DE0, regs=("ecx",), stores=[(0xA8ED54, 0x5A5A0002)]), Stub(0x82E960, args=1), Stub(0x4066A8, args=1, regs=("ecx",), pop=4)]
    vectors.append(scenario(read, 0x626960, 67, grass_world(read), stubs, registers=dict(FPU), stores=[[0x829DE0, 0xA8ED54, 0x5A5A0002]]))
    for new, textures in ((ARCH, 0x40B00001), (0, 0x40B00002), (ARCH, 0), (ARCH, 0xFFFFFFFF)):
        stubs = [Stub(0x8581C5, args=1, ret=[new]), Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14), Stub(0x8009DC, args=1, ret=[textures]),
                 Stub(0x5B8610, args=1, regs=("ecx",), pop=4, ret=[0x40E00001]), Stub(0x6086E8, args=5)]
        vectors.append(scenario(read, 0x626AB4, 198, grass_world(read, textures=0x11112222, archive=0x33334444), stubs,
                                registers=dict(FPU), new=[new], list=[textures]))
    return vectors


def generate(read):
    """Write the saku fence and jungle grass fixtures."""
    write("00625698_saku_fence_render.json", render_vectors(read))
    write("0062581C_saku_fence_checks.json", check_vectors(read, 0x62581C, 76) + check_vectors(read, 0x625868, 104))
    write("00625740_saku_fence_update.json", update_vectors(read))
    vectors = fence_vectors(read, "4x2") + slot_vectors(read, "4x2", 0x625964, None, 1)
    write("006258D0_saku_fence_4x2.json", vectors)
    vectors = fence_vectors(read, "6x2") + slot_vectors(read, "6x2", None, 0x625D50, 1)
    write("00625CBC_saku_fence_6x2.json", vectors)
    vectors = fence_vectors(read, "4x4") + slot_vectors(read, "4x4", 0x626130, None, 4)
    write("006260A4_saku_fence_4x4.json", vectors)
    vectors = fence_vectors(read, "6x4") + slot_vectors(read, "6x4", None, 0x626528, 4)
    write("0062649C_saku_fence_6x4.json", vectors)
    write("0062688C_jungle_grass.json", grass_vectors(read))
