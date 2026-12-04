"""Batch 231, tag ck: 0x0066F328..0x0066FB34, the player range effect constructor (vtable 0xB35A20), the third tuning global initializer, the UV scroll objects (base vtable 0xB35AD0, model scroll
0xB35AE4 and texture scroll 0xB35AF8, with their factory) and the hover drift lifecycle object (0xB35BB0).

The callees outside the range are logging stubs. The identity matrix loader at 0x00830CD8 copies the 64 bytes at 0x00A21740 into the matrix it is given (as the original does), and the stubs that take a
local matrix (0x00835CFC, 0x00835F88) log the 64 bytes edx points to. The in-range functions run for real in the fixture, including the vtable slot 1 call of 0x0066F804.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
NODES = 0x40300000
MODELS = 0x40400000
SETS = 0x40500000
MESHES = 0x40600000
SOURCES = 0x40700000
DESTS = 0x40800000
PAIRS = 0x40900000
IDENTITY = 0x00A21740

IMAGE = {}


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def words(address, *values):
    """A region of consecutive dwords."""
    return (address, b"".join(dword(fb(v)) for v in values))


def run(entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One scenario under the x87 control word the original runs with; every stub's return list is kept for the replay."""
    for stub in stubs:
        extra["ret%08X" % stub.ident] = (stub.ret + [stub.ret[-1]] * 16)[:16]
    return scenario(IMAGE["read"], entry, size, regions, list(stubs), ecx=ecx, stack=stack, registers=dict(FPU), **extra)


class IdentityMatrixStub(Stub):
    """0x00830CD8: copies the 16 dwords at 0x00A21740 to the matrix in ecx before it logs the call."""

    def code(self, page):
        base = super().code(page)
        body, tail = base[:0x380].rstrip(b"\xcc"), base[0x380:]
        prefix = b"\x51\x56\x57\x89\xcf\xbe" + struct.pack("<I", IDENTITY) + b"\xb9\x10\x00\x00\x00\xf3\xa5\x5f\x5e\x59"
        return (prefix + body).ljust(0x380, b"\xcc") + tail


def matrix_region():
    """The global matrix the identity loader copies."""
    return words(IDENTITY, *[1.0 + 0.5 * k for k in range(16)])


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0066F328_player_range_effect_construct.json", effect_construct_vectors())
    write("0066F3B4_overlay_tuning_initializer.json", tuning_vectors())
    write("0066F3D4_uv_scroll_construction.json", construction_vectors())
    write("0066F4A0_uv_scroll_destructors.json", destructor_vectors())
    write("0066F73C_model_uv_scroll.json", model_scroll_vectors())
    write("0066F9A8_texture_uv_scroll.json", texture_scroll_vectors())
    write("0066FAC0_hover_drift_lifecycle.json", hover_lifecycle_vectors())


FLAGS = (0, 1, 2, 3, 0xFFFFFFFE, 0x80000001)


def effect_construct_vectors():
    """0x0066F328."""
    vectors = []
    for parent, spawn, glob, seed in ((0x40400000, 0x40500000, 0xA8FD9C, 0xEE), (0, 0, 0, 0x00), (0xFFFFFFFF, 0x12345678, 0xFFFFFFFF, 0x55)):
        regions = [(OBJ, blob(0xA0, seed=seed)), words(0x9C9694, glob), words(0xB35A34, 0x7BA33C)]
        stubs = [Stub(0x7BA278, regs=("ecx",), args=1, pop=4), Stub(0x7BA33C, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(0x66F328, 139, regions, stubs, ecx=OBJ, stack=[parent, spawn]))
    return vectors


def tuning_vectors():
    """0x0066F3B4."""
    return [run(0x66F3B4, 31, [(0xA8FD90, bytes([seed]) * 0x10)]) for seed in (0xEE, 0x00)]


# ----------------------------------------------------------------------------------------------------------------------
# The UV scroll constructors and the factory.

def node(k):
    """The address of node k."""
    return NODES + 0x100 * k


def model(k):
    """The address of model k."""
    return MODELS + 0x100 * k


def tree(nodes):
    """Regions for a node tree: nodes maps k to (model k or None, child k or None, sibling k or None) and models maps nothing; use model_regions for the models."""
    regions = []
    for k, (mdl, child, sibling) in nodes.items():
        cells = {4: model(mdl) if mdl is not None else 0, 0x2C: node(child) if child is not None else 0, 0x30: node(sibling) if sibling is not None else 0}
        regions.append((node(k), blob(0x40, cells)))
    return regions


def model_regions(models):
    """Regions for models: k maps to (first set count, second set count)."""
    return [(model(k), blob(0x20, {0xC: SETS + 0x1000 * k, 0x10: n1, 0x14: SETS + 0x1000 * k + 0x800, 0x18: n2})) for k, (n1, n2) in models.items()]


FOREST = {0: (0, 1, 2), 1: (1, None, 3), 2: (None, None, None), 3: (None, 4, None), 4: (2, None, None)}
FOREST_MODELS = {0: (2, 1), 1: (0, 3), 2: (0, 0), 4: (1, 0)}


def construction_vectors():
    """0x0066F3D4, 0x0066F58C, 0x0066F6A8 and 0x0066F904."""
    vectors = []
    prepare = Stub(0x81A55C, args=1)
    # The model scroll constructor.
    for root, parameter, forest, models in ((0, 0x11, {}, {}), (node(0), 0x22, FOREST, FOREST_MODELS), (node(2), 0x33, FOREST, FOREST_MODELS),
                                            (node(3), 0xFFFFFFFF, FOREST, FOREST_MODELS), (node(4), 0, FOREST, FOREST_MODELS)):
        regions = [(OBJ, blob(0x40))] + tree(forest) + model_regions(models)
        vectors.append(run(0x66F58C, 283, regions, [prepare], ecx=OBJ, stack=[root, parameter]))
    # The chain walker on its own, down a chain of siblings with a deeper child.
    for first in (node(0), node(1), node(2), node(3), node(4)):
        regions = [(OBJ, blob(0x40))] + tree(FOREST) + model_regions(FOREST_MODELS)
        vectors.append(run(0x66F6A8, 148, regions, [prepare], ecx=OBJ, stack=[first]))
    wide = {0: (0, None, 1), 1: (1, 2, None), 2: (2, None, None)}
    vectors.append(run(0x66F6A8, 148, [(OBJ, blob(0x40))] + tree(wide) + model_regions({0: (5, 4), 1: (1, 7), 2: (0x20, 0)}), [prepare], ecx=OBJ, stack=[node(0)]))
    # The texture scroll constructor.
    single = {0: (0, None, None), 1: (None, None, None), 2: (3, None, None)}
    for root, slot, models in ((0, 0x44, {}), (node(1), 0x55, {}), (node(0), 0x66, {0: (0, 0)}), (node(0), 0x77, {0: (2, 0), 3: (0, 0)}), (node(0), 0x88, {0: (0, 2)}),
                               (node(0), 0x99, {0: (3, 2)}), (node(2), 0xFFFFFFFF, {3: (1, 1)})):
        regions = [(OBJ, blob(0x40))] + tree(single) + model_regions(models)
        vectors.append(run(0x66F904, 162, regions, [prepare], ecx=OBJ, stack=[root, slot]))
    # The factory.
    for kind, root, parameter, alloc, models in ((0, node(0), 0x1234, OBJ, FOREST_MODELS), (0, 0, 0x5678, OBJ, {}), (0, node(0), 1, 0, FOREST_MODELS),
                                                 (1, node(0), 0xAAAA, OBJ, {0: (2, 2)}), (1, 0, 0xBBBB, OBJ, {}), (1, node(1), 0xCCCC, 0, {}),
                                                 (2, node(0), 3, OBJ, FOREST_MODELS), (0xFFFFFFFF, 0, 0, OBJ, {}), (3, node(0), 4, 0, {})):
        regions = [(OBJ, blob(0x40))] + tree(FOREST if kind == 0 else single) + model_regions(models)
        stubs = [Stub(0x8581C5, args=1, ret=[alloc]), prepare]
        vectors.append(run(0x66F3D4, 203, regions, stubs, stack=[kind, root, parameter]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The destructors.

def destructor_vectors():
    """0x0066F4A0, 0x0066F4BC, 0x0066F4E0, 0x0066F560 and 0x0066F584."""
    vectors = []
    free = Stub(0x857E98, args=1)
    for flags in FLAGS:
        vectors.append(run(0x66F4A0, 28, [(OBJ, blob(0x40, {0: 0x11111111}))], [free], ecx=OBJ, stack=[flags]))
        vectors.append(run(0x66F560, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], [free], ecx=OBJ, stack=[flags]))
        for first, second in ((0, 0), (0x40500000, 0x40600000)):
            vectors.append(run(0x66F4BC, 33, [(OBJ, blob(0x40, {0: 0x11111111, 0xC: first, 0x10: second}))], [free], ecx=OBJ, stack=[flags]))
    for first, second in ((0, 0), (0x40500000, 0), (0, 0x40600000), (0x40500000, 0x40600000), (0xFFFFFFFF, 1)):
        vectors.append(run(0x66F4E0, 126, [(OBJ, blob(0x40, {0: 0x11111111, 0xC: first, 0x10: second}))], [free], ecx=OBJ))
    vectors.append(run(0x66F584, 7, [(OBJ, blob(0x40, {0: 0x11111111}))], [], ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The model scroll object.

def uv_regions(counts, offsets_u_v=None, seed=0xEE, count_cell=None):
    """The model scroll object and its mesh pairs: counts lists each mesh's vertex count; the source words are a running pattern."""
    cells = {8: len(counts) if count_cell is None else count_cell, 0xC: PAIRS}
    regions = [(OBJ, blob(0x40, cells)), (PAIRS, b"".join(dword(MESHES + 0x100 * k) + dword(SOURCES + 0x1000 * k) for k in range(len(counts))) or bytes(8))]
    for k, count in enumerate(counts):
        regions.append((MESHES + 0x100 * k, blob(0x20, {8: DESTS + 0x1000 * k, 0: ("h", 0), 2: ("h", count)})))
        source = b"".join(struct.pack("<HH", (0x1111 * (k + 1) + 0x0F7 * j) & 0xFFFF, (0xFF00 - 0x2B * j - k) & 0xFFFF) for j in range(max(count, 1)))
        regions.append((SOURCES + 0x1000 * k, source))
        regions.append((DESTS + 0x1000 * k, bytes([seed]) * (4 * max(count, 1) + 4)))
    return regions


WORD_VALUES = (0, 1, 0xFF, 0x100, 0x101, 0xFFFF, 0xFF01, 0xFF00, 0xFEFF, 0x7FFF, 0x8000, 0x8001, 0x1234)


def model_scroll_vectors():
    """0x0066F73C, 0x0066F804, 0x0066F880 and 0x0066F8E0."""
    vectors = []
    flush = Stub(0x61CDB0, args=2)
    for counts in ([], [3], [0], [2, 0, 4], [1, 1]):
        for u, v in ((0, 0), (1, 0x100), (0xFFFF, 0xFF01), (0x7FFF, 0x8000), (0x8001, 0x00FF), (0x1234, 0xABCD)):
            vectors.append(run(0x66F73C, 198, uv_regions(counts), [flush], ecx=OBJ, stack=[0xABCD0000 | u, 0x5A5A0000 | v]))
    vectors.append(run(0x66F73C, 198, uv_regions([3], count_cell=0xFFFFFFFF), [flush], ecx=OBJ, stack=[1, 2]))
    vectors.append(run(0x66F73C, 198, uv_regions([2], count_cell=0x80000000), [flush], ecx=OBJ, stack=[1, 2]))
    # The scroll adder: it calls slot 1 of the vtable (the function above, run for real).
    add_regions = lambda scroll_u, scroll_v, scale, counts: uv_regions(counts)[1:] + [(OBJ, blob(0x40, {0: 0xB35AE4, 8: len(counts), 0xC: PAIRS, 0x14: ("h", scroll_u), 0x16: ("h", scroll_v)})),
                                                                                  words(0x939FC0, scale), (0xB35AE4, image(0xB35AE4, 0x14))]
    for scroll_u, scroll_v, du, dv in ((0, 0, 1, 2), (0x7FFF, 0x8000, 1, 0xFFFF), (0xFF, 0x100, 0x100, 0x1), (0xFFFF, 1, 1, 0xFFFF), (0x1234, 0xEDCB, 0xABCD1111, 0x12342222), (0x8000, 0x7FFF, 0, 0)):
        vectors.append(run(0x66F804, 122, add_regions(scroll_u, scroll_v, 256.0, [2]), [flush], ecx=OBJ, stack=[du, dv]))
    vectors.append(run(0x66F804, 122, add_regions(3, 5, 3.0, [1, 2]), [flush], ecx=OBJ, stack=[7, 0xFFF9]))
    vectors.append(run(0x66F804, 122, add_regions(0x4000, 0xC000, 0.5, []), [flush], ecx=OBJ, stack=[0x4000, 0x4000]))
    # The texture transform calls.
    transform = Stub(0x835CFC, regs=("ecx",), deref=[("edx", 64)])
    clear = Stub(0x835DE8, regs=("ecx",))
    for flag in (0, 1, 0xFFFFFFFF, 0x10000):
        regions = [(OBJ, blob(0x40, {0x18: 0.75, 0x1C: -1.25, 0x24: flag})), matrix_region()]
        vectors.append(run(0x66F880, 94, regions, [IdentityMatrixStub(0x830CD8, regs=("ecx",)), transform], ecx=OBJ, stack=[0xDEAD]))
        vectors.append(run(0x66F8E0, 33, regions, [clear], ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The texture scroll object.

def texture_scroll_vectors():
    """0x0066F9A8, 0x0066FA04, 0x0066FA74 and 0x0066FAB8."""
    vectors = []
    for scale in (256.0, 3.0):
        for scroll_u, scroll_v in ((0, 0), (1, 0xFFFF), (0xFF, 0x100), (0x7FFF, 0x8000), (0x1234, 0x8001), (0xFF01, 0x0101)):
            regions = [(OBJ, blob(0x20, {0: 0xB35AF8})), words(0x939FB8, scale)]
            vectors.append(run(0x66F9A8, 91, regions, [], ecx=OBJ, stack=[0xABCD0000 | scroll_u, 0x5A5A0000 | scroll_v]))
        for start_u, start_v, du, dv in ((0, 0, 1, 2), (0x7FFF, 0xFFFF, 1, 1), (0xFF, 0x100, 0x100, 0xFF00), (0x8000, 0x7FFF, 0x8000, 0x8001), (0x1234, 0xEDCB, 0xABCD1111, 0x12342222)):
            regions = [(OBJ, blob(0x20, {0: 0xB35AF8, 4: ("h", start_u), 6: ("h", start_v)})), words(0x939FB4, scale)]
            vectors.append(run(0x66FA04, 109, regions, [], ecx=OBJ, stack=[du, dv]))
    motion = [IdentityMatrixStub(0x830CD8, regs=("ecx",)), Stub(0x835F78, regs=("ecx",)), Stub(0x835F88, regs=("ecx",), deref=[("edx", 64)])]
    for slot in (0, 1, 0x7F, 0x12345678):
        vectors.append(run(0x66FA74, 68, [(OBJ, blob(0x20, {8: -0.5, 0xC: 2.25, 0x10: 0x77})), matrix_region()], motion, ecx=OBJ, stack=[slot]))
    vectors.append(run(0x66FAB8, 6, [(OBJ, blob(0x20))], [Stub(0x83603C, regs=("ecx",))], ecx=OBJ))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The hover drift lifecycle object.

def hover_lifecycle_vectors():
    """0x0066FAC0 and 0x0066FAE4."""
    vectors = []
    destroy = [Stub(0x7BA1F0, regs=("ecx",)), Stub(0x5C2F74, args=1)]
    for flags in FLAGS:
        vectors.append(run(0x66FAC0, 33, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy, ecx=OBJ, stack=[flags]))
    vectors.append(run(0x66FAE4, 77, [(OBJ, blob(0x40, {0: 0x11111111}))], destroy, ecx=OBJ))
    return vectors
