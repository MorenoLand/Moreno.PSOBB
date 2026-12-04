"""Batch 201, tag ae: 0x0063A270..0x0063B0F0, the ancient trap (bm_o_trap_ancient01.bml) field object."""

import math
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
LINKED = 0x40210000
RECORD = 0x40220000
FOUND_ENTITY = 0x40230000
ENTITIES = 0x40240000
MODEL = 0x40250000
CHILD = 0x40251000
ARCH = 0x40260000
COLLIDER = 0x40270000
EFFECT = 0x40280000
EVENT = 0x40290000

VTABLE = 0xB2D4E0
FLASH_VTABLE = 0xB06AA8
ARCHIVE_GLOBAL = 0xA8F1AC
GLOBALS_A = 0xA8F1A0
TYPE_NAME = 0x9C67CC
PARENT_GLOBAL = 0xACA350
EFFECT_PARENT = 0xACA348
RENDER_FLAGS = 0xAF034C
RENDER_STATE = 0xAF0360
SAVED_RENDER = 0xAAB500
ENTITY_TABLE = 0xAAD6E0
ENTITY_TYPE = 0x9CB9A8
TEMPLATES = 0x933D60

IMAGE = {}


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("b", int) or ("f", float)."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def image(address, length):
    """Bytes of the original image."""
    return bytes(IMAGE["read"](address, length))


def obj_image(fields=(), vtable=VTABLE):
    """An ancient trap object image."""
    base = [(0, vtable), (4, 0x11223344), h(8, 0x1234), (0x24, 0x40510000), (0x30, 0x12), (0x34, MODEL), f(0x38, 1.5), f(0x3C, 3.5),
            f(0x40, -3.0), (0x60, 0x2000), f(0x68, 6.0), f(0x6C, 2.5), f(0x70, 4.0), (0x84, 3), (0x88, 2), (0x8C, 7), (0xA4, COLLIDER),
            f(0x33C, 5.0), f(0x340, 3.0), h(0x32E, 9), h(0x344, 0x1111), (0x34C, 3), (0x350, bits(0.25)), f(0x35C, 4.0), (0x360, FLASH_VTABLE)]
    return OBJ, build(0x3E0, base + list(fields))


def linked_image(fields=()):
    """A linked entity image."""
    base = [h(0x1C, 5), h(0x32C, 1), (0x33C, 1), f(0x38, 10.0), f(0x3C, 0.0), f(0x40, 12.0)]
    return LINKED, build(0x400, base + list(fields), 0x6B)


def record_image(fields=()):
    """An entity record image."""
    base = [h(0x32C, 1), (0x33C, 1)]
    return RECORD, build(0x400, base + list(fields), 0x3C)


def model_regions(child_vector=(1.0, 2.0, 3.0)):
    """The model and its child."""
    model = build(0x40, [(4, 0x40AA0004), f(8, 0.5), f(0xC, 0.25), f(0x10, 0.125), (0x2C, CHILD)], 0x31)
    child = build(0x20, [(4, 0x40BB0004), f(8, child_vector[0]), f(0xC, child_vector[1]), f(0x10, child_vector[2])], 0x32)
    return [(MODEL, model), (CHILD, child)]


def base_regions():
    """The globals and tables every vector has."""
    return {
        VTABLE: image(VTABLE, 0x170),
        FLASH_VTABLE: image(FLASH_VTABLE, 0x20),
        ARCHIVE_GLOBAL: dword(ARCH),
        GLOBALS_A: build(0x0C, [], 0x77),
        TYPE_NAME: image(TYPE_NAME, 4),
        PARENT_GLOBAL: dword(0x77665544),
        EFFECT_PARENT: dword(0x88776655),
        RENDER_FLAGS: dword(0x1234),
        RENDER_STATE: build(8, [(0, 0x55667788), (4, 0x99AABBCC)]),
        SAVED_RENDER: build(0x1C, [], 0xA5),
        ENTITY_TYPE: dword(0x00A942C8),
        ENTITY_TABLE: bytes(0x40),
        TEMPLATES: image(TEMPLATES, 0x10C),
        COLLIDER: build(0x20, [], 0x6C),
    }


STUB_SPECS = [
    (0x0077A1F4, dict(regs=("ecx",))),
    (0x007B999C, dict(args=1)),
    (0x006946A8, dict(args=2)),
    (0x00770738, dict(regs=("ecx",))),
    (0x007706B0, dict(regs=("ecx",), args=1, pop=4)),
    (0x007714CC, dict(regs=("ecx",), args=2, pop=8)),
    (0x0068D5A8, dict(args=1)),
    (0x00685514, dict(regs=("ecx",))),
    (0x007A9180, dict(args=2, st0=True, deref=[(0, 12), (1, 12)])),
    (0x006937C8, dict(regs=("ecx",), args=4, pop=16)),
    (0x0063A148, dict(regs=("ecx",))),
    (0x0063A198, dict(regs=("ecx",), args=1, pop=4)),
    (0x0063B2CC, dict(regs=("ecx",))),
    (0x008113BC, dict(args=1)),
    (0x00639E90, dict(regs=("ecx",), args=2, pop=8, st0=True)),
    (0x005C2F74, dict(args=1)),
    (0x005CABA4, dict(args=1)),
    (0x005771A4, dict(regs=("ecx",))),
    (0x0057725C, dict(regs=("ecx",), args=1, pop=4)),
    (0x0057739C, dict(regs=("ecx",))),
    (0x004F7C84, dict()),
    (0x008587A5, dict()),
    (0x0082D7B0, dict()),
    (0x0082DA80, dict()),
    (0x0082D838, dict(regs=("ecx",), deref=[("ecx", 12)])),
    (0x0082D8BC, dict(regs=("ecx", "edx"))),
    (0x00830B74, dict(regs=("ecx",), args=3, pop=12)),
    (0x00829CC8, dict(regs=("ecx",))),
    (0x008321D8, dict(args=1)),
    (0x0082DBAC, dict()),
    (0x0082DAB0, dict()),
    (0x007BA33C, dict(regs=("ecx",), args=1, pop=4)),
    (0x007BA468, dict(regs=("ecx",), args=2, pop=8)),
    (0x0063DA1C, dict(regs=("ecx",), args=1, pop=4, st0=True)),
    (0x00639FCC, dict(regs=("ecx",), args=6, pop=0x18, st0=True)),
    (0x00618A44, dict(regs=("ecx",), args=2, pop=8)),
    (0x00577194, dict(regs=("ecx",))),
    (0x0057955C, dict(regs=("ecx",))),
    (0x005B8610, dict(regs=("ecx",), args=1, pop=4)),
    (0x005B8624, dict(regs=("ecx",), args=1, pop=4)),
    (0x004066A8, dict(regs=("ecx",), args=1, pop=4)),
    (0x008581C5, dict(args=1)),
    (0x005B7A84, dict(regs=("ecx",), args=5, pop=0x14)),
    (0x006086E8, dict(args=5)),
    (0x00858736, dict(args=5, pop=0x14)),
    (0x008586D6, dict(args=4, pop=0x10)),
    (0x007B4E84, dict(args=1)),
    (0x007B9C8C, dict(regs=("ecx",))),
    (0x007B9A88, dict(regs=("ecx",), args=2, pop=8)),
    (0x007BA834, dict(regs=("ecx",), args=1, pop=4)),
    (0x007B4F54, dict(regs=("ecx",))),
    (0x007B52C4, dict(regs=("ecx",), args=2, pop=8)),
    (0x007B51C4, dict()),
    (0x007B6894, dict(regs=("ecx",))),
    (0x007A61A4, dict()),
    (0x00807AC0, dict()),
    (0x0050B510, dict(args=2)),
    (0x006441F4, dict(regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)])),
    (0x00814298, dict(args=4)),
    (0x008144B0, dict(args=5)),
]

CELLS = {
    "linked": 0x00770738, "found": 0x007714CC, "record": 0x0068D5A8, "distance": 0x007A9180, "base": 0x00639E90,
    "check": 0x007BA468, "rate": 0x0063DA1C, "strike": 0x00639FCC, "flash": 0x0057725C, "paused": 0x004F7C84,
    "rands": 0x008587A5, "allocation": 0x005CABA4, "news": 0x008581C5, "models": 0x005B8610, "textures": 0x005B8624,
    "scene": 0x007A61A4, "area": 0x00807AC0, "entity": 0x0050B510,
}


def run(read, entry, size, obj=None, ecx=OBJ, stack=(), regions=(), **cells):
    """One vector: the base regions, the given regions on top and the named return value lists for the stubs."""
    table = dict(base_regions())
    for address, data in [obj or obj_image()] + list(regions):
        table[address] = data
    values = {}
    for name, ident in CELLS.items():
        if name in cells:
            raw = cells[name]
            values[ident] = [bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in raw]
    stubs = []
    for ident, spec in STUB_SPECS:
        stubs.append(Stub(ident, ret=values.get(ident, 0), **spec))
    extra = {name: [bits(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in raw] for name, raw in cells.items()}
    return scenario(read, entry, size, sorted(table.items()), stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


def step_vectors(read):
    """0x0063A270: the step that notifies the linked entity."""
    vectors = []
    for count in (0, 5, 0x7FFFFFFF):
        vectors.append(run(read, 0x0063A270, 133, obj=obj_image([(0x84, count)]), linked=[LINKED]))
    negative = obj_image([(0x84, 0xFFFFFFFF)])
    vectors.append(run(read, 0x0063A270, 133, obj=negative, linked=[0]))
    for identifier in (0x1000, 0x1001, 0xFFFF):
        vectors.append(run(read, 0x0063A270, 133, obj=negative, linked=[LINKED], regions=[linked_image([h(0x1C, identifier)]), record_image()], record=[RECORD]))
    for identifier, kind, flags in ((0x0FFF, 0, 1), (0, 2, 1), (5, 0xFFFF, 1), (0x0FFF, 1, 0), (7, 1, 0x100), (7, 1, 0xFFFFFFFE), (0, 1, 1), (0x0FFE, 1, 3),
                                    (9, 1, 0xFFFFFFFF)):
        vectors.append(run(read, 0x0063A270, 133, obj=negative, linked=[LINKED], regions=[linked_image([h(0x1C, identifier)]), record_image([h(0x32C, kind), (0x33C, flags)])],
                           record=[RECORD], base=[1.0]))
    return vectors


def range_vectors(read, entry, size, strike):
    """The strike (0x0063A2F8) and approach (0x0063A3D8) steps."""
    vectors = []
    for found in (0xFFFF, 0x1234FFFF, 0xFFFFFFFF):
        vectors.append(run(read, entry, size, found=[found]))
    for found in (0, 0x1234, 0xABCD0007, 0xFFFE):
        vectors.append(run(read, entry, size, found=[found], linked=[0], record=[RECORD]))
    for range_, distance in ((3.0, 4.0), (3.0, 8.0), (3.0, 9.0), (3.0, 9.000001), (3.0, 20.0), (0.0, 0.0), (0.0, -1.0), (-4.0, 15.0), (-4.0, 16.0),
                             (float("nan"), 1.0), (3.0, float("nan")), (float("inf"), 1e30), (1e20, 1e38)):
        fields = [f(0x33C, range_), f(0x340, range_)]
        vectors.append(run(read, entry, size, obj=obj_image(fields), found=[0x0042], linked=[LINKED], record=[RECORD], distance=[distance],
                           regions=[linked_image([h(0x32C, 1)])]))
    for kind in (0, 2, 0xFFFF, 0x10001):
        vectors.append(run(read, entry, size, found=[0x0042], linked=[LINKED], record=[RECORD], distance=[1.0], regions=[linked_image([h(0x32C, kind)])]))
    return vectors


def small_vectors(read):
    """The small functions: the reset, the deleting destructor, the global initializer, the event handler, the setter, the factory."""
    vectors = []
    vectors.append(run(read, 0x0063A3BC, 26, found=[0xFFFF]))
    vectors.append(run(read, 0x0063A3BC, 26, found=[0x42], linked=[LINKED], record=[RECORD], distance=[1.0], regions=[linked_image()]))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x0063A46C, 33, stack=[flags]))
    vectors.append(run(read, 0x0063A490, 31))
    for record_word, flag, state in ((4, 0, 0x1230), (4, 2, 0xFFFF), (3, 1, 0), (0xFFFC, 1, 1), (0x10004, 0, 0xFFFE), (5, 0, 0), (4, 0xFFFFFFFF, 0x8000)):
        vectors.append(run(read, 0x0063A4B0, 71, obj=obj_image([h(8, state)]), stack=[EVENT, flag], regions=[(EVENT, build(0x10, [h(0, record_word)], 0x2B))]))
    vectors.append(run(read, 0x0063A4B0, 71, obj=obj_image([h(8, 0x0100)]), stack=[EVENT, 1], regions=[(EVENT, build(0x10, [h(0, 4)], 0x2B)), (FOUND_ENTITY, build(0x60, [], 0x4D))],
                       scene=[0], area=[0x15], models=[0x40000001, 0x40000002, 0x40000003], textures=[0x40000011, 0x40000012, 0x40000013],
                       allocation=[EFFECT, 0], entity=[FOUND_ENTITY], base=[1.0]))
    vectors.append(run(read, 0x0063A4F8, 29, stack=[0x40800000, 0x40900000], base=[0.75]))
    vectors.append(run(read, 0x0063A4F8, 29, stack=[0, 0xFFFFFFFF], base=[-2.0]))
    for allocation in (OBJ, 0):
        vectors.append(run(read, 0x0063A518, 124, stack=[0x40800123], allocation=[allocation], scene=[0x0A], rate=[1.5],
                           regions=model_regions()))
    return vectors


def archive_vectors(read):
    """The archive release (0x0063A594) and loader (0x0063A5B4)."""
    vectors = []
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(run(read, 0x0063A594, 30, regions=[(ARCHIVE_GLOBAL, dword(archive))]))
    for news in (ARCH, 0):
        vectors.append(run(read, 0x0063A5B4, 183, regions=[(ARCHIVE_GLOBAL, dword(0x11112222))], news=[news], models=[0x40000021], textures=[0x40000022]))
    return vectors


def draw_vectors(read):
    """The draw, 0x0063A66C."""
    vectors = []
    for check in (0, 2, 0xFFFFFFFF):
        vectors.append(run(read, 0x0063A66C, 429, check=[check], flash=[1], regions=model_regions()))
    for first, second in ((1, 1), (1, 0), (1, 2), (0, 1), (0, 0), (2, 1), (0xFFFFFFFF, 1), (0, 0xFFFFFFFF)):
        vectors.append(run(read, 0x0063A66C, 429, check=[1], flash=[first, second], paused=[0], rands=[100, 20000], regions=model_regions()))
    for paused in (1, 0, 2, 0xFFFFFFFF):
        for height in (0.0, 2.5, -1.5, 1e-30, -0.0, float("nan"), float("inf")):
            vectors.append(run(read, 0x0063A66C, 429, obj=obj_image([f(0x6C, height)]), check=[1], flash=[0, 0], paused=[paused], rands=[12345, 0], regions=model_regions()))
    for rands in ([0, 32767], [32767, 0], [16384, 16383], [1, 2], [0x7FFFFFFF, 0x80000000], [0xFFFFFFFF, 0xFFFF8000]):
        vectors.append(run(read, 0x0063A66C, 429, obj=obj_image([f(0x6C, 0.0)]), check=[1], flash=[1, 1], paused=[0], rands=rands, regions=model_regions((7.0, 8.0, 9.0))))
    return vectors


def destroy_vectors(read):
    """The destructor, 0x0063A81C."""
    return [run(read, 0x0063A81C, 132, obj=obj_image(vtable=0xDEADBEEF), regions=[(VTABLE, image(VTABLE, 0x170))])]


def construct_vectors(read):
    """The constructor, 0x0063A8A0."""
    vectors = []

    def construct(fields=(), **cells):
        cells.setdefault("scene", [0])
        cells.setdefault("rate", [0.5])
        cells.setdefault("models", [0x40000001])
        cells.setdefault("textures", [0x40000002])
        vectors.append(run(read, 0x0063A8A0, 683, obj=obj_image(list(fields), vtable=0xDEADBEEF), stack=[0x40800000, 0x40900000], **cells))

    construct()
    for scene in (0x0A, 9, 0xB, 0xFFFFFFFF):
        construct(scene=[scene])
    for count in (0xFFFFFFFF, 0x80000000, 0, 1, 7, 0x7FFFFFFF, 0xFFFFFF00):
        construct([(0x84, count)], rate=[2.0, -1.0])
    for stage in (0xFFFFFFFF, 0x80000000, 0, 1, 4, 5, 6, 0x7FFFFFFF):
        construct([(0x88, stage)])
    for height in (-1.0, 0.0, -0.0, 1.0, 2.5, float("nan"), float("inf"), -float("inf"), 1e-40):
        construct([f(0x6C, height)])
    for radius in (-1.0, 0.0, 0.5, 1.0, 1.0000001, 4.0, 100.0, float("nan"), float("inf")):
        construct([f(0x70, radius), f(0x6C, 3.0)])
    for glow, reach in ((0, 0.0), (7, 6.0), (0xFFFFFFF0, -3.0), (1000, 10.0), (0x80000000, 100.0), (0xFFFFFF00, 1e30), (3, float("nan"))):
        for scene in (0, 0x0A):
            construct([(0x8C, glow), f(0x68, reach), f(0x358, 1.0)], scene=[scene])
    for slow in (3.0, 0.0, -1.0, 1e-30, float("nan"), -0.0):
        construct([(0x8C, 0), f(0x68, 0.0)], scene=[0x0A])
    construct([(0x8C, 0xFFFFFFE2), f(0x68, 0.0)], scene=[0x0A])
    construct([(0x8C, 0xFFFFFFE2), f(0x68, 0.0)], scene=[0])
    construct([(0x8C, 0xFFFFFFC4), f(0x68, 0.0)], scene=[0])
    construct([f(0x38, 1e30), f(0x3C, -0.0), f(0x40, float("nan"))])
    construct([f(0x38, 7.5), f(0x3C, -9.25), f(0x40, 0.125), f(0x44, 99.0), f(0x2A4, 5.0)])
    return vectors


def burst_vectors(read):
    """The burst, 0x0063AB4C."""
    vectors = []
    areas = [0, 1, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x1B, 0x1C, 0x1D, 0x1E, 0x21, 0x22, 0x23, 0x24, 0x7FFFFFFF, 0xFFFFFFFF, 0xFFFFFFED, 0x80000013]
    for area in areas:
        vectors.append(run(read, 0x0063AB4C, 1154, area=[area], models=[0x40000001, 0x40000002, 0x40000003], textures=[0x40000011, 0x40000012, 0x40000013],
                           allocation=[EFFECT, EFFECT + 0x1000, EFFECT + 0x2000], entity=[FOUND_ENTITY], regions=[(FOUND_ENTITY, build(0x60, [], 0x4D))]))
    for allocation in ([0, EFFECT, EFFECT], [EFFECT, 0, EFFECT], [EFFECT, EFFECT, 0], [0, 0, 0]):
        vectors.append(run(read, 0x0063AB4C, 1154, area=[0x22], models=[1, 2, 3], textures=[4, 5, 6], allocation=allocation, entity=[0]))
    vectors.append(run(read, 0x0063AB4C, 1154, obj=obj_image([f(0x38, -7.5), f(0x3C, 123.0), f(0x40, 0.125)]), area=[0x13], models=[0x7FFFFFFF, 0xFFFFFFFF, 0],
                       textures=[0, 0x80000000, 1], allocation=[EFFECT, EFFECT + 8, EFFECT + 16], entity=[FOUND_ENTITY],
                       regions=[(FOUND_ENTITY, build(0x60, [], 0x4D)), (ARCHIVE_GLOBAL, dword(0))]))
    return vectors


def entity_table(entries):
    """The entity table and the entities it points at: entries are (kind word, type, vtable)."""
    table = bytearray(0x40)
    block = bytearray(max(1, len(entries)) * 0x100)
    for index, (kind, type_, vtable) in enumerate(entries):
        struct.pack_into("<I", table, index * 4, ENTITIES + index * 0x100)
        struct.pack_into("<I", block, index * 0x100, vtable)
        struct.pack_into("<I", block, index * 0x100 + 4, type_)
        struct.pack_into("<H", block, index * 0x100 + 0x96, kind & 0xFFFF)
    return [(ENTITY_TABLE, bytes(table)), (ENTITIES, bytes(block))]


def countdown_vectors(read):
    """The countdown, 0x0063AFD0."""
    vectors = []
    good = (1, 0x00A942C8, VTABLE)
    for timer in (5.0, 2.0, 1.0, 1.0000001, 0.9999999, 0.5, 0.0, -3.0, float("nan"), float("inf"), -float("inf"), 1e-30, 1.0000000001):
        vectors.append(run(read, 0x0063AFD0, 285, obj=obj_image([f(0x35C, timer)]), linked=[LINKED], area=[8], regions=entity_table([good]), rate=[1.0], strike=[0.5]))
    fire = obj_image([f(0x35C, 0.0)])
    for entries in ([], [good], [good, good], [good] * 16, [good] * 15 + [(0, 0, 0)], [(2, 0x00A942C8, VTABLE)], [(0, 0x00A942C8, VTABLE)],
                    [(1, 0x00A942C9, VTABLE)], [good, (0xFFFF, 0x00A942C8, VTABLE), good], [good, (1, 0, VTABLE), good], [good, good, (0x10001, 0x00A942C8, VTABLE)]):
        vectors.append(run(read, 0x0063AFD0, 285, obj=fire, linked=[LINKED], area=[0x16], regions=entity_table(entries), strike=[0.5]))
    for stage in (0, 4, 5, 6, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(run(read, 0x0063AFD0, 285, obj=obj_image([f(0x35C, 0.0), (0x34C, stage), (0x350, 0x3F800000)]), linked=[0], area=[0], regions=entity_table([good, good])))
    for area in [0, 7, 8, 9, 10, 11, 0x14, 0x15, 0x16, 0x17, 0xFFFFFFFF]:
        vectors.append(run(read, 0x0063AFD0, 285, obj=obj_image([f(0x35C, 7.0)]), area=[area], regions=entity_table([good])))
        vectors.append(run(read, 0x0063AFD0, 285, obj=fire, linked=[LINKED], area=[area], regions=entity_table([good])))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("0063A270_ancient_trap_step.json", step_vectors(read) + range_vectors(read, 0x0063A3D8, 147, False))
    write("0063A2F8_ancient_trap_strike.json", range_vectors(read, 0x0063A2F8, 196, True) + destroy_vectors(read))
    write("0063A3BC_ancient_trap_small.json", small_vectors(read) + archive_vectors(read))
    write("0063A66C_ancient_trap_draw.json", draw_vectors(read))
    write("0063A8A0_ancient_trap_construct.json", construct_vectors(read))
    write("0063AB4C_ancient_trap_burst.json", burst_vectors(read))
    write("0063AFD0_ancient_trap_countdown.json", countdown_vectors(read))
