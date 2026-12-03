"""Batch 224, tag bw: 0x00664E20..0x00665CAB, the textured quad object (vtable 0xB345D8) with its texture archive, the ray bounce object (vtable 0xB347E0) and the cleanup task object (vtable 0xB347C8).

The quad factory (0x006650C8) and the two cdecl entries that fall through into usercall functions (0x006652A8 into 0x006652B0 and 0x00665BA4 into 0x00665BB0) are not in the function table.
The deleting destructors run the real destructors, the quad constructor and factory the real constructor, the archive loader and the 0x006652A8 entry the real 0x006652B0, the update the real
0x00665864, 0x00665BB0 and 0x00665C34.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = float("nan")
INF = float("inf")
OBJ = 0x40200000
SPAWN = 0x40210000
NEW = 0x40300000
PARENT = 0x40310000
PLAYER = 0x40410000
PLAYER2 = 0x40420000
HIT = 0x40500000
SURFACE = 0x40510000
LIST_ENTRY = 0x40600000
SOURCE = 0x40800000
BUF1, BUF2 = 0x40900000, 0x40910000
NAME = 0x40A00000

VT_QUAD, VT_BOUNCE, VT_CLEANUP = 0xB345D8, 0xB347E0, 0xB347C8

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word, ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def run(entry, size, regions, stubs=(), ecx=OBJ, edx=0, stack=(), eax=None, **extra):
    """One scenario with the x87 control word the original runs with; the stubs' return lists become extra keys the C# test host replays."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = [v & 0xFFFFFFFF for v in stub.ret]
        if stub.fills:
            extra["fill%08X" % stub.ident] = [list(struct.unpack("<%dI" % (len(data) // 4), data)) for _, data in stub.fills]
    registers = dict(FPU)
    if eax is not None:
        registers["eax"] = eax
        extra["inEax"] = eax
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, edx=edx, stack=stack, registers=registers, **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00664E20_textured_quad_lifecycle.json", quad_lifecycle_vectors())
    write("00664E94_textured_quad_draw.json", quad_draw_vectors())
    write("006651B4_quad_texture_archive.json", archive_vectors())
    write("00665360_bounce_cleanup_lifecycle.json", cleanup_lifecycle_vectors())
    write("0066546C_ray_bounce_update.json", bounce_update_vectors())
    write("00665864_ray_bounce_proximity.json", bounce_proximity_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The textured quad object: lifecycle and draw.

def quad_ctor_stubs(alloc=NEW):
    """The callees of the quad constructor and factory."""
    return [Stub(0x005CABA4, args=1, ret=alloc), Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4)]


def quad_ctor_regions(type_name=0x00A1B2C3, parent=PARENT):
    """The memory of the quad constructor: the object, the spawn record, the vtable and the globals."""
    return [(NEW, blob(0x100)), (SPAWN, blob(0x40)), (0xACA350, dword(parent)), (0x9C8FE0, dword(type_name)), (VT_QUAD, image(VT_QUAD, 0x40))]


def quad_lifecycle_vectors():
    """The deleting destructor, the destructor, the factory and the constructor."""
    vectors = []
    destroy = [Stub(0x007BA1F0, regs=("ecx",))]
    vectors.append(run(0x00664E44, 77, [(OBJ, blob(0x100))], destroy))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x00664E20, 33, [(OBJ, blob(0x100))], destroy + [Stub(0x005C2F74, args=1)], stack=[flags]))
    for alloc in (NEW, 0):
        vectors.append(run(0x006650C8, 125, quad_ctor_regions(), quad_ctor_stubs(alloc), stack=[SPAWN]))
    for type_name, parent in ((0x00A1B2C3, PARENT), (0, 0), (0xFFFFFFFF, 0x12345678)):
        vectors.append(run(0x00665144, 109, quad_ctor_regions(type_name, parent), quad_ctor_stubs(), ecx=NEW, stack=[PARENT, SPAWN]))
    return vectors


def quad_draw_stubs():
    """The callees of the quad draw."""
    return [Stub(0x007A9044), Stub(0x00829CC8, regs=("ecx",)), Stub(0x00829D68, regs=("ecx",)), Stub(0x0082DBAC), Stub(0x0082D7B0),
            Stub(0x00830B74, regs=("ecx",), args=3, pop=12), Stub(0x00830C04, regs=("ecx", "edx")), Stub(0x0082E9E4, regs=("ecx", "edx")),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082FA0C, regs=("ecx",), args=3, pop=12), Stub(0x0082B2F0, args=3, deref=[(0, 96)]),
            Stub(0x0082DA80), Stub(0x0082DAB0)]


def quad_draw(disabled=0, archive=0x40900000, cells=None, template=None):
    """One run of the quad draw."""
    obj = {0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x5C: 0x1111, 0x60: 0x2222, 0x64: 0x3333, 0x68: 1.0, 0x6C: 2.0, 0x70: 3.0}
    obj.update(cells or {})
    corners = {0: 0.0, 4: 0.0, 8: 11.0, 0x14: 12.0, 0x20: 13.0, 0x2C: 14.0}
    corners.update(template or {})
    regions = [(OBJ, blob(0x100, obj)), (0xA16380, dword(disabled)), (0xA8FB3C, dword(archive)), (0x9395C4, blob(0x30, corners))]
    return run(0x00664E94, 563, regions, quad_draw_stubs(), ecx=OBJ)


def quad_draw_vectors():
    """The two guards and the draw with different object and template values."""
    vectors = []
    for disabled in (1, 0, 2, 0xFFFFFFFF, 0x80000000):
        vectors.append(quad_draw(disabled=disabled))
    vectors.append(quad_draw(archive=0))
    vectors.append(quad_draw(disabled=1, archive=0))
    vectors.append(quad_draw(archive=1))
    vectors.append(quad_draw(cells={0x38: -0.0, 0x3C: float("inf"), 0x40: NAN, 0x5C: 0, 0x60: 0xFFFFFFFF, 0x64: 0x80000000, 0x68: NAN, 0x6C: -4.5, 0x70: 1e30}))
    vectors.append(quad_draw(template={8: 0x7FC00000, 0x14: 0xFFFFFFFF, 0x20: 0x80000000, 0x2C: 0x00000001}))
    vectors.append(quad_draw(template={8: -1.0, 0x14: -2.0, 0x20: -3.0, 0x2C: -4.0, 0: 5.0, 4: 6.0}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The texture archive.

def archive_stubs(finds=(5,), queries=(0,), info=None, allocs=(BUF1, BUF2), builds=(0,), area=1, clear=0):
    """The callees of the archive loader and store."""
    info_bytes = b"".join(dword(v) for v in info) if info else bytes(0x74)
    return [Stub(0x00807E10, ret=area), Stub(0x008288E0, args=1, ret=list(finds)), Stub(0x005B9204),
            Stub(0x0082C2D8, args=3, ret=list(queries), fills=[(2, info_bytes)]), Stub(0x0082E940, args=1, ret=list(allocs)),
            Stub(0x0086B688, args=3), Stub(0x006DC358, args=1, ret=list(builds)), Stub(0x0082C21C, args=2, ret=clear), Stub(0x0082E960, args=1),
            Stub(0x0086B6B8, args=3), Stub(0x0082A9DC, regs=("ecx", "edx"), args=3, pop=12), Stub(0x0082AA0C, regs=("ecx", "edx"), args=2, pop=8),
            Stub(0x0081A7A8, args=1), Stub(0x00829DE0, regs=("ecx",))]


def file_info(pages=3, source=SOURCE, size=0x1234, length=0x30000):
    """The 29 dwords the file query fills: the length, the page count word and the data pointer and size the store takes."""
    info = [0xDEAD0000 + k for k in range(29)]
    info[0] = length
    info[1] = 0xABCD0000 | (pages & 0xFFFF)
    info[27] = source
    info[28] = size
    return info


def archive_regions(archive=0, list_head=0, extra=()):
    """The archive globals, the file name global and the texture list entry."""
    globals_region = bytearray(blob(0x100))
    struct.pack_into("<I", globals_region, 0x3C, archive)
    struct.pack_into("<I", globals_region, 0x6C, list_head)
    return [(0xA8FB00, bytes(globals_region)), (0x9C8FE4, dword(NAME)), (LIST_ENTRY, blob(0x40))] + list(extra)


def archive_load(**stub_args):
    """One run of the archive loader."""
    archive = stub_args.pop("archive", 0)
    stub_args.setdefault("info", file_info())
    return run(0x006651B4, 244, archive_regions(archive), archive_stubs(**stub_args))


def archive_vectors():
    """The loader's guards and loops, the store entries, the release and the forget."""
    vectors = []
    vectors.append(archive_load(area=0))
    vectors.append(archive_load(archive=0x1234))
    vectors.append(archive_load(finds=[-1]))
    vectors.append(archive_load(finds=[-2, -2, 6]))
    vectors.append(archive_load(finds=[-2, -1]))
    vectors.append(archive_load(queries=[-1, -1, 0]))
    vectors.append(archive_load(queries=[7]))
    vectors.append(archive_load(queries=[-1, 0xFFFFFFFE]))
    vectors.append(archive_load(allocs=[0]))
    vectors.append(archive_load())
    vectors.append(archive_load(builds=[1, 1, 1, 0]))
    vectors.append(archive_load(builds=[0, 5, 0]))
    vectors.append(archive_load(clear=3))
    vectors.append(archive_load(allocs=[BUF1, 0]))
    vectors.append(archive_load(info=file_info(pages=0, source=0, size=0)))
    vectors.append(archive_load(info=file_info(pages=0xFFFF, source=0xFFFFFFFF, size=0xFFFFFFFF)))
    vectors.append(archive_load(info=file_info(pages=1, source=SOURCE + 0x40, size=0x8000), allocs=[BUF2, BUF1]))
    # The cdecl entry and the usercall store.
    for allocs in ([BUF1], [0]):
        vectors.append(run(0x006652A8, 118, archive_regions(), archive_stubs(allocs=allocs), stack=[SOURCE, 0x2000]))
        vectors.append(run(0x006652B0, 110, archive_regions(), archive_stubs(allocs=allocs), eax=SOURCE + 0x100, edx=0x3000))
    vectors.append(run(0x006652B0, 110, archive_regions(archive=0x5555, list_head=0x1111), archive_stubs(allocs=[BUF2]), eax=0, edx=0))
    # The release: no archive, a list entry with and without content, and the clear.
    for archive, list_head, content in ((0, LIST_ENTRY, 5), (0x40900000, LIST_ENTRY, 5), (0x40900000, LIST_ENTRY, 0), (0x40900000, LIST_ENTRY, 0xFFFFFFFF)):
        regions = archive_regions(archive, list_head)
        regions[2] = (LIST_ENTRY, blob(0x40, {8: content}))
        vectors.append(run(0x00665320, 49, regions, archive_stubs()))
    for archive in (0, 0x40900000, 0xFFFFFFFF):
        vectors.append(run(0x00665354, 11, archive_regions(archive), archive_stubs()))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The cleanup lifecycles.

def cleanup_lifecycle_vectors():
    """The destructors and deleting destructors of the ray bounce object and the cleanup task object."""
    vectors = []
    bounce = [Stub(0x007B4E84, args=1), Stub(0x007B9DE0, regs=("ecx",)), Stub(0x00770660, regs=("ecx",))]
    vectors.append(run(0x00665384, 102, [(OBJ, blob(0x40))], bounce))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x00665360, 33, [(OBJ, blob(0x40))], bounce + [Stub(0x005C2F74, args=1)], stack=[flags]))
    task = [Stub(0x00717E04, regs=("ecx",)), Stub(0x008171E8, regs=("ecx",))]
    vectors.append(run(0x00665410, 92, [(OBJ, blob(0x100))], task))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x006653EC, 33, [(OBJ, blob(0x100))], task + [Stub(0x005C2F74, args=1)], stack=[flags]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The ray bounce object: the shared memory and stubs.

def constants():
    """The float constants and the heading conversion doubles, as the image has them."""
    return [(0x9396D4, image(0x9396D4, 0x18)), (0x939638, image(0x939638, 0x10))]


def lst(values):
    """A stub return list; a stub with no values returns zero."""
    return list(values) or [0]


def bounce_stubs(beat=0, players=(0, 0), distances=(), lengths=(), hits=(), dots=(), pads=(0,), masks=(0,), project=(0x3F800000, 0x40000000)):
    """The callees of the ray bounce update, the proximity update and the two messages."""
    return [Stub(0x0077B950, ret=beat), Stub(0x0050B7A4, args=3, deref=[(0, 12)]), Stub(0x007184F8, args=3), Stub(0x00665CAC, regs=("ecx",)),
            Stub(0x0068D5A8, args=1, ret=lst(players)), Stub(0x00836208, args=2, st0=True, deref=[(0, 12), (1, 12)], ret=lst(bits(distances))),
            Stub(0x0083173C, regs=("ecx",), st0=True, deref=[("ecx", 12)], ret=lst(bits(lengths))), Stub(0x0082DF08, regs=("ecx",), st0=True, deref=[("ecx", 12)]),
            Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]), Stub(0x0077FFFC, args=3, deref=[(0, 12), (1, 12)], ret=lst(hits)),
            Stub(0x0082F9E0, regs=("ecx", "edx"), st0=True, deref=[("ecx", 12), ("edx", 12)], ret=lst(bits(dots))), Stub(0x00694C6C, ret=lst(pads)),
            Stub(0x007C1100, regs=("ecx",), args=1, pop=4, ret=lst(masks)), Stub(0x00814298, args=4),
            Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 2), (("ecx", None, 4), 12), (("ecx", None, 0x10), 5)]),
            Stub(0x0069BB6C, regs=("ecx",), args=3, pop=12, fills=[(1, dword(project[0])), (2, dword(project[1]))])]


def bounce_object(cells=None):
    """The two regions of a ray bounce object that the code touches: flags, ids and position, then gravity, damping, velocity and the spin word."""
    cell = {0x08: ("h", 0x0100), 0x1C: ("h", 0x0077), 0x30: 0, 0x38: 1.5, 0x3C: 2.5, 0x40: -3.5, 0x344: -0.05, 0x348: 0.75, 0x34C: 0.5, 0x350: -0.25, 0x354: 0.125,
            0x358: 0x11111111, 0x35C: 7, 0x360: 0, 0x364: 0, 0x368: 0, 0x39C: 0.9}
    cell.update(cells or {})
    data = blob(0x3A0, cell)
    return [(OBJ, data[:0x80]), (OBJ + 0x340, data[0x340:])]


def bounce_globals(limit=2000, lift=3.0, near=10.0, status=0, counter_a=100, counter_b=200, point_a=(1.0, 2.0, 3.0), point_b=(4.0, 5.0, 6.0), pad_mask=0x0100):
    """The shared globals: the phase limit, the lift and near floats, the proximity points, the status word, the counters, the slot and the pad mask."""
    cells = {0x04: ("h", limit), 0x0C: lift, 0x1C: point_a[0], 0x20: point_a[1], 0x24: point_a[2], 0x28: point_b[0], 0x2C: point_b[1], 0x30: point_b[2], 0x34: near,
             0x60: ("h", status), 0x94: counter_a, 0x98: counter_b}
    return [(0xA8FBB0, blob(0xB0, cells)), (0x9C9370, blob(0x20, {0: 7.0, 4: 8.0, 8: 9.0, 0xC: 10.0, 0x10: 11.0, 0x14: 12.0})), (0xA9C4F4, dword(0x00030002)),
            (0xA0F674, dword(pad_mask))]


def player_object(cells=None):
    """A player record: the id word, a position and the heading."""
    cell = {0x1C: ("h", 0x0009), 0x38: 5.0, 0x3C: 0.0, 0x40: 6.0, 0x60: 0x4000}
    cell.update(cells or {})
    return PLAYER, blob(0x80, cell)


def surface(normal=(0.0, 1.0, 0.0), point=(1.0, 0.5, -2.0)):
    """A hit record, its surface record (the hit point and the normal) and nothing else."""
    return [(HIT, blob(0x20, {4: SURFACE})), (SURFACE, blob(0x20, {0: point[0], 4: point[1], 8: point[2], 0xC: normal[0], 0x10: normal[1], 0x14: normal[2]}))]


def bounce_update_regions(obj_cells=None, globals_cells=None, normal=(0.0, 1.0, 0.0), point=(1.0, 0.5, -2.0), player=None):
    """The memory of the ray bounce update."""
    regions = bounce_object(obj_cells) + constants() + bounce_globals(**(globals_cells or {})) + surface(normal, point)
    if player is not None:
        regions.append(player_object(player))
        regions.append((PLAYER2, blob(0x80, {0x60: 0x2000, 0x38: 1.0, 0x40: 2.0})))
    return regions


def bounce_update(obj_cells=None, globals_cells=None, normal=(0.0, 1.0, 0.0), point=(1.0, 0.5, -2.0), player=None, **stub_args):
    """One run of the ray bounce update."""
    return run(0x0066546C, 1014, bounce_update_regions(obj_cells, globals_cells, normal, point, player), bounce_stubs(**stub_args), ecx=OBJ)


def bounce_update_vectors():
    """The beat phase, the sound branch, the fall flag and the three bounce steps."""
    vectors = []
    # The beat modulo 2592 against the signed phase limit.
    for beat, limit in ((100, 50), (100, 100), (100, 101), (2592, 0), (2591, 2000), (1000, 2000), (-5, -3), (-5, -10), (-5, -5), (0x7FFFFFFF, 1000), (0x80000000, -2000),
                        (0xFFFFFFFF, 0), (2593, 1), (5184, 0), (5185, 1), (1 << 20, 0x7FFF), (7777, -32768), (7777, 0x8000), (0, 0), (0, 1), (-2592, 0), (-2593, -1)):
        vectors.append(bounce_update(globals_cells={"limit": limit}, beat=beat, hits=[0], lengths=[1.0]))
    # The sound branch: the lift and the position words, and the flag word.
    for lift, cells in ((3.0, {}), (-3.0, {0x3C: 100.0}), (NAN, {}), (float("inf"), {0x3C: -float("inf")}), (0.0, {0x38: NAN, 0x40: 0xFFFFFFFF}), (1e-30, {0x08: ("h", 0xFFFF)})):
        vectors.append(bounce_update(cells, {"limit": 0, "lift": lift}, beat=5, hits=[0], lengths=[1.0]))
    # The fall limit (-500): both sides, equal and NaN.
    for y in (-499.0, -500.0, -500.5, -1e30, 0.0, NAN, float("inf"), -float("inf")):
        vectors.append(bounce_update({0x3C: y, 0x08: ("h", 0x0100)}, beat=1, hits=[0], lengths=[1.0]))
    # The velocity length: zero, tiny, NaN and a normal one.
    for length in (0.0, -0.0, 1e-30, 1.0, NAN, float("inf")):
        vectors.append(bounce_update(beat=1, hits=[0], lengths=[length]))
    # One to three bounces: each step is (speed, hit, dot, probe).
    steps_list = (
        [(1.0, True, -2.0, 0.5)],
        [(1.0, True, -2.0, 0.5), (1.0, False, 0, 0)],
        [(1.0, True, -2.0, 0.5), (0.8, True, -1.5, 0.5)],
        [(1.0, True, -2.0, 0.5), (0.8, True, -1.5, 0.5), (0.6, True, 0.5, 0.5)],
        [(1.0, True, -2.0, 0.1)],
        [(1.0, True, -2.0, 0.1), (0.5, True, -1.0, 0.1), (0.5, True, 1.0, 0.1)],
        [(1.0, True, 0.0, 0.25)],
        [(1.0, True, 0.0, NAN)],
        [(1.0, True, NAN, 0.5)],
        [(1.0, True, -1e30, 1e30)],
        [(1.0, True, -2.0, 0.5), (0.0, True, 0, 0)],
        [(1.0, False, 0, 0)],
        [(NAN, True, 0, 0)],
    )
    normals = ((0.0, 1.0, 0.0), (0.6, 0.8, 0.0), (-0.267, 0.534, -0.801), (NAN, 1.0, 0.0), (1e20, -1e20, 0.0))
    for index, steps in enumerate(steps_list):
        for normal in normals if index in (0, 3, 5) else normals[:2]:
            lengths, hits, dots = [], [], []
            for speed, hit, dot, probe in steps:
                lengths.append(speed)
                hits.append(HIT if hit else 0)
                if hit:
                    lengths += [0.7, probe]
                    dots.append(dot)
            vectors.append(bounce_update(beat=1, hits=hits, lengths=lengths, dots=dots or [0.0], normal=normal))
    # The damping and the velocity, the spin and the lift scale.
    for damping in (0.75, 1.0, 0.0, 2.0, -0.5, NAN, 0.999):
        vectors.append(bounce_update({0x348: damping}, beat=1, hits=[HIT, 0], lengths=[1.0, 0.7, 0.3, 1.0], dots=[-2.0]))
    for cells in ({0x39C: 0.0}, {0x39C: NAN}, {0x39C: -3.5}, {0x344: 0.5, 0x350: 0xFFFFFFFF}, {0x34C: 1e30, 0x354: -1e30}, {0x38: 1e38, 0x40: 1e38}):
        vectors.append(bounce_update(cells, beat=1, hits=[HIT, 0], lengths=[1.0, 0.7, 0.9, 1.0], dots=[-1.0]))
    # The segment is traced from the object and the position: a position offset.
    vectors.append(bounce_update({0x38: -100.0, 0x3C: 200.0, 0x40: 300.0, 0x34C: 5.0, 0x350: -6.0, 0x354: 7.0}, beat=1, hits=[HIT, 0], lengths=[2.0, 0.7, 0.9, 1.0], dots=[3.0],
                                 point=(-99.0, 197.0, 301.0)))
    # With a player the proximity update runs first.
    vectors.append(bounce_update(beat=1, hits=[0], lengths=[1.0, 1.0], players=[PLAYER, PLAYER2], distances=[100.0, 100.0, 100.0, 100.0, 100.0], player={}))
    vectors.append(bounce_update(beat=1, hits=[0], lengths=[0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0], players=[PLAYER, PLAYER2], distances=[1.0, 1.0, 1.0, 1.0, 1.0], player={}, masks=[1], pads=[2]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The ray bounce object: the proximity update and the two messages.

def proximity(gates=(0, 0, 0, 0), final=(100.0, 1.0), speed=1.0, status=0, flag368=0, flag360=0, flag30=0, cells=None, globals_cells=None, slot=0x00030002, player_cells=None,
              players=(PLAYER, PLAYER2), **stub_args):
    """One run of the proximity update; each gate is 0 (out of range), 1 (in range, moving), 2 (in range, standing still) or the pair (distance, length)."""
    near = 10.0
    distances, lengths = [], []
    for gate in gates:
        if isinstance(gate, tuple):
            distances.append(gate[0])
            if gate[0] is not None and not gate[0] > near:
                lengths.append(gate[1])
            continue
        distances.append(100.0 if gate == 0 else 2.0)
        if gate:
            lengths.append(0.0 if gate == 2 else 3.0)
    distances.append(final[0])
    lengths.append(speed)
    obj = {0x368: flag368, 0x360: flag360, 0x30: flag30}
    obj.update(cells or {})
    globals_args = {"status": status, "near": near}
    globals_args.update(globals_cells or {})
    regions = bounce_object(obj) + constants() + bounce_globals(**globals_args) + [player_object(player_cells), (PLAYER2, blob(0x80, {0x60: 0x2000, 0x38: 1.0, 0x40: 2.0}))]
    stub_args.setdefault("players", list(players))
    return run(0x00665864, 829, regions, bounce_stubs(distances=distances, lengths=lengths, **stub_args), ecx=OBJ, stack=[slot])


def message_regions(globals_cells=None):
    """The memory of the two message functions."""
    return bounce_object() + constants() + bounce_globals(**(globals_cells or {})) + [player_object(), (PLAYER2, blob(0x80, {0x60: 0x2000, 0x38: 1.0, 0x40: 2.0}))]


def bounce_proximity_vectors():
    """The player lookup, the four gates, the status word, the standing still text and the hit message."""
    vectors = []
    vectors.append(proximity(players=(0, 0)))
    vectors.append(proximity(players=(0, 0), slot=0xFFFF0005))
    # Every gate state alone and together, with and without the reported flag.
    states = (0, 1, 2)
    for first in states:
        for second in states:
            for third in states:
                for fourth in states:
                    if (first + 2 * second + 3 * third + 5 * fourth) % 4 and (first, second, third, fourth) not in ((2, 2, 2, 2), (1, 1, 1, 1)):
                        continue
                    vectors.append(proximity(gates=(first, second, third, fourth)))
    for index in range(4):
        gates = [0, 0, 0, 0]
        gates[index] = 2
        for flag in (0, 1):
            vectors.append(proximity(gates=tuple(gates), flag368=flag, speed=2.0))
    # Distances and lengths at the edges: equal to the near distance, NaN, negative.
    vectors.append(proximity(gates=((10.0, 0.0), (10.0, 0.0), (10.0, 0.0), (10.0, 0.0))))
    vectors.append(proximity(gates=((10.001, 0.0), (9.999, 0.0), (NAN, 0.0), (-1.0, NAN))))
    vectors.append(proximity(gates=((NAN, NAN), (NAN, 1.0), (1.0, NAN), (1.0, -0.0))))
    vectors.append(proximity(gates=((5.0, float("inf")), (5.0, -3.0), (5.0, 1e-30), (5.0, 0.0))))
    # The status word: the near text and the reported flag.
    for status in (0, 1, 2, 4, 8, 0x10, 0x20, 0x30, 0x33, 0x0C, 0x05, 0x09, 0x03, 0x40, 0x80, 0x7FFF, 0xFFFF, 0x8000, 0x8011, 0x0035):
        for flag in (0, 1):
            vectors.append(proximity(status=status, flag368=flag))
    vectors.append(proximity(gates=(2, 0, 0, 0), status=0x0004, flag368=0))
    vectors.append(proximity(gates=(0, 0, 0, 2), status=0x0008, flag368=0))
    # The standing still tracking: speed zero, moving and NaN with both previous states.
    for speed in (0.0, -0.0, 1.0, NAN, 1e-30, float("inf")):
        for flag360 in (0, 1, 0xFFFFFFFF):
            vectors.append(proximity(speed=speed, flag360=flag360, final=(100.0, 1.0)))
    # The final distance (against the lift float 3.0) and the already reported flag at +0x30.
    for distance in (100.0, 3.0, 3.001, 2.999, 0.0, -1.0, NAN, float("inf")):
        for flag30 in (0, 1, 2, 0xFFFFFFFF):
            vectors.append(proximity(final=(distance, 1.0), flag30=flag30, speed=0.0))
    # The hit message: positions around the player, heading values and every pad outcome.
    for cells, player_cells in (({0x38: 5.0, 0x40: 6.0}, {0x38: 5.0, 0x40: 6.0}), ({0x38: 7.0, 0x40: -2.0}, {0x38: 1.0, 0x40: 1.0}), ({0x38: 0.0, 0x40: 0.0}, {0x38: 0.0, 0x40: 0.0}),
                                ({0x38: -1.5, 0x40: 8.0}, {0x38: 100.0, 0x40: -100.0}), ({0x38: NAN, 0x40: 1.0}, {}), ({0x38: 1e30, 0x40: 1e-30}, {0x38: -1e30}),
                                ({0x38: 1.0, 0x40: 1.0}, {0x38: 1.0, 0x40: 0.0}), ({0x38: 3.0, 0x40: 0.0}, {0x38: 0.0, 0x40: 0.0}), ({0x38: 0.0, 0x40: -4.0}, {0x38: 0.0, 0x40: 0.0})):
        for masks, pads in (([0], [0]), ([1], [3]), ([0xFFFFFFFF], [7])):
            vectors.append(proximity(speed=0.0, final=(2.0, 1.0), cells={**cells, 0x358: 0x00001234}, player_cells=player_cells, masks=masks, pads=pads))
    vectors.append(proximity(speed=0.0, final=(2.0, 1.0), slot=0x00000000, players=(PLAYER, 0)))
    vectors.append(proximity(speed=0.0, final=(2.0, 1.0), players=(PLAYER, 0)))
    for project in ((0x3F800000, 0x40000000), (0, 0), (0xFFFFFFFF, 0x7FC00000), (0x12345678, 0x9ABCDEF0)):
        vectors.append(proximity(speed=0.0, final=(2.0, 1.0), project=project, slot=0xFFFF1234))
    # The message entries on their own.
    for position in (OBJ + 0x38, PLAYER + 0x38):
        for masks, pads in (([0], [0]), ([1], [1]), ([5], [0xFFFFFFFF])):
            vectors.append(run(0x00665BB0, 130, message_regions(), bounce_stubs(masks=masks, pads=pads), eax=position, ecx=0xAAAA5555, edx=0x5555AAAA))
            vectors.append(run(0x00665BA4, 142, message_regions(), bounce_stubs(masks=masks, pads=pads), stack=[position, 0x5555AAAA, 0xAAAA5555]))
    for players in ((0, 0), (PLAYER, 0), (PLAYER2, PLAYER2)):
        for project in ((0x3F800000, 0xBF800000), (0xDEADBEEF, 0x01020304)):
            vectors.append(run(0x00665C34, 119, message_regions(), bounce_stubs(players=players, project=project), ecx=OBJ))
    vectors.append(run(0x00665C34, 119, message_regions({}), bounce_stubs(players=(PLAYER,)), ecx=0))
    return vectors
