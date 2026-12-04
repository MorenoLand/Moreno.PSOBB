"""Batch 212, tag az: 0x0064D9AC..0x0064E97C, the three part model field objects (vtables 0xB30A60, 0xB30BC0 and a third on the same base).

Each object has a technique handler, an activation, a draw, a burst of two effects and a constructor with a factory; the draw core
(0x0064DAD0), the area sound (0x0064DE10) and the base constructor (0x0064DF84) are shared. 0x0064E080 is a debug trace of the nullsub 0x0061CDB0.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from b193_c import scenario_st0  # noqa: E402
from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OBJ_SIZE = 0x380
VT = 0x40300000
SLOT_5C = 0x40310000
HOOK = 0x40320000
ENTITY = 0x40400000
TABLE = 0x40410000
TEMPLATES = [0x40500000, 0x40510000]
BASE_VTABLE = 0x00B25C20
BASE_SLOT = 0x007BA33C


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword or ("h", int)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def vector(read, entry, size, regions, stubs=(), ecx=OBJ, stack=(), registers=None, st0=False, **extra):
    """One vector under the 53-bit x87 precision the client runs with; st0 also records the float the function leaves in st(0)."""
    values = dict(FPU, **(registers or {}))
    if st0:
        return scenario_st0(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=values, **extra)
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=values, **extra)


# 0x0064D9AC: the technique damage handler.

def technique_vectors(read):
    """Each kind that runs the slot (0 to 4, 0x13) and kinds around them."""
    vectors = []
    kinds = (0, 1, 2, 3, 4, 0x13, 5, 6, 0x12, 0x14, 0x100, 0x80000000, 0xFFFFFFFF, 0x10000013)
    for number, kind in enumerate(kinds):
        regions = [(OBJ, blob(0x20, {0: VT})), (VT, blob(0x80, {0x5C: SLOT_5C})), (0x00936804, dword(bits(1.5 + number)))]
        stubs = [Stub(SLOT_5C, regs=("ecx",), args=2, pop=8, st0=True, ret=bits(7.25))]
        vectors.append(vector(read, 0x0064D9AC, 56, regions, stubs, stack=[0x1111, kind, 0x3333, 0x4444, 0x5555, 0x6666], st0=True))
    return vectors


# 0x0064D9E4, 0x0064E0DC and 0x0064E5B4: the activations.

ACTIVATIONS = ((0x0064D9E4, 178, 0x00936800, False), (0x0064E0DC, 243, 0x009367E4, True), (0x0064E5B4, 178, 0x009367E0, False))
ACTIVATION_CASES = [
    # id, entity (0: none), table index
    (0x1000, ENTITY, 5), (0x1001, ENTITY, 0), (0xFFFF, ENTITY, 0x0B9F), (0x2345, ENTITY, 0x0BA0), (0x2345, ENTITY, 0xFFFF),
    (0x2345, ENTITY, 0x8000), (0x2345, ENTITY, 0x7FFF), (0x0FFF, ENTITY, 5), (0x0000, ENTITY, 5), (0x1000, 0, 5), (0x4000, ENTITY, 0x0B9E),
]


def activation_vectors(read):
    """The id, entity and table index guards of the three activations; the second also broadcasts."""
    vectors = []
    for number, (entry, size, result, dispatch) in enumerate(ACTIVATIONS):
        stubs = [Stub(0x007B5038, args=1, regs=("ecx",), pop=4, deref=[(0, 4)], relative=True)]
        if dispatch:
            stubs.append(Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 16)], relative=True))
        for case, (identifier, entity, index) in enumerate(ACTIVATION_CASES):
            body = blob(0x100, {0x1C: ("h", identifier), 0x80: entity, 0x84: 0x55667788 + case}, 0xE2)
            regions = [(OBJ, body), (ENTITY, blob(0x40, {4: ("h", index)}, 0xB1)), (0x00AB02BC, dword(TABLE)),
                       (0x00AAFCA0, dword(0x01020304)), (0x00A9C4F4, dword(0xA0B0C0D0)), (result, dword(bits(2.0 + number + case)))]
            if 0 <= (index if index < 0x8000 else index - 0x10000) <= 0xB9F:
                regions.append((TABLE + 4 * index, struct.pack("<HH", 0xF000 ^ index, 0x0A00 + case)))
            vectors.append(vector(read, entry, size, regions, stubs, stack=[0x1111, 0x2222], st0=True))
    return vectors


# 0x0064DAD0, 0x0064DA98 and 0x0064E0B0: the draw.

DRAW_GLOBALS = 0x00A8F5E8


def draw_regions(hook, state, cleared, plain, textures, archive, body=None):
    """The draw globals at 0xA8F5E8..0xA8F60F and the object."""
    cells = {0: hook, 4: state, 0x10: cleared, 0x14: plain, 0x18: textures, 0x1C: archive}
    return [(DRAW_GLOBALS, blob(0x28, cells, 0x77)), (OBJ, body if body is not None else blob(OBJ_SIZE, {}, 0xAB))]


def draw_stubs(exchanged=(0xCAFE0001, 0xCAFE0002)):
    """The matrix, texture, draw state and draw hook callees."""
    return [Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082E8E4, args=1, ret=list(exchanged)), Stub(0x0082E760, args=1),
            Stub(0x0082FA0C, regs=("ecx",), args=3, pop=12), Stub(0x00805CC4, args=1), Stub(0x0082DA80), Stub(HOOK, args=2)]


def draw_vectors(read):
    """The core under both paths with and without the hook, and the two wrappers with their archive and state guards."""
    vectors = []
    cases = [(HOOK, 0), (0, 0), (HOOK, 0x55), (0, 0xFFFFFFFF), (HOOK, 1), (0x40330000, 0x100)]
    for number, (hook, plain) in enumerate(cases):
        body = blob(OBJ_SIZE, {0x38: bits(1.5), 0x3C: bits(-2.5), 0x40: bits(8.0), 0x5C: 0x1234, 0x60: 0x8000 + number}, 0xAB)
        regions = draw_regions(hook, 0xAA00 + number, 0x99999999, plain, 0x40700000 + number, 0x40710000, body)
        stubs = draw_stubs()
        if hook not in (0, HOOK):
            stubs[-1] = Stub(hook, args=2)
        vectors.append(vector(read, 0x0064DAD0, 166, regions, stubs, ecx=OBJ + 0x5C, registers={"eax": 0x40720000 + number, "edx": OBJ + 0x38},
                              model=0x40720000 + number, exchanged=[0xCAFE0001, 0xCAFE0002]))
    for entry in (0x0064DA98, 0x0064E0B0):
        for archive in (0x40710000, 0):
            for plain in (0, 1):
                for state in (0, 1, 2, 0xFFFF, 0x8000, 0x7FFF):
                    if archive == 0 and (plain or state > 2):
                        continue
                    if plain and state > 2:
                        continue
                    body = blob(OBJ_SIZE, {0x34: 0x40730000 + state, 0x38: bits(3.0), 0x3C: bits(4.0), 0x40: bits(5.0), 0x5C: 0x77, 0x60: 0x4321,
                                           0x32E: ("h", state)}, 0xAB)
                    regions = draw_regions(HOOK, 0xBB01, 0x88888888, plain, 0x40740000, archive, body)
                    vectors.append(vector(read, entry, 44, regions, draw_stubs(), ecx=OBJ, exchanged=[0xCAFE0001, 0xCAFE0002]))
    return vectors


# 0x0064DE10 and 0x0064E080: the area sound and the debug trace.

def sound_vectors(read):
    """The area sound for areas with and without a sound, and the trace."""
    vectors = []
    for area in (0, 1, 5, 10, 11, 0x0F, 0x10, 0x1F):
        body = blob(OBJ_SIZE, {0x38: bits(1.0) + area, 0x3C: bits(2.0), 0x40: bits(3.0)}, 0xA5)
        regions = [(OBJ, body), (0x009366C0, read(0x009366C0, 0x80))]
        stubs = [Stub(0x00807E78, ret=[area]), Stub(0x00814298, args=4, deref=[(1, 12)])]
        vectors.append(vector(read, 0x0064DE10, 38, regions, stubs, areas=[area]))
    for link in (0, 0x12345678, 0xFFFFFFFF):
        body = blob(OBJ_SIZE, {0x38: bits(7.0), 0x84: link}, 0xA6)
        vectors.append(vector(read, 0x0064E080, 48, [(OBJ, body)], [Stub(0x0061CDB0, args=3)]))
    return vectors


# 0x0064DB78, 0x0064E1D0 and 0x0064E668: the bursts.

def effect_vectors(read):
    """Every state, allocation result and sound area of the three bursts."""
    vectors = []
    cases = [
        # state, allocations, area
        (0, [0x40600000, 0x40610000], 3), (0, [0, 0x40610000], 0), (0, [0x40600000, 0], 11), (0, [0, 0], 5), (1, [0x40600000, 0x40610000], 3),
        (2, [0x40600000, 0x40610000], 0x10), (0xFFFF, [0x40620000, 0x40630000], 1), (0x8000, [0x40620000, 0x40630000], 0x0F),
    ]
    for entry in (0x0064DB78, 0x0064E1D0, 0x0064E668):
        for state, allocations, area in cases:
            models = [0x40800000 + entry % 0x1000, 0x40810000 + area]
            body = blob(OBJ_SIZE, {0x38: bits(10.5), 0x3C: bits(-3.5), 0x40: bits(20.25), 0x32E: ("h", state)}, 0xA7)
            first = bytearray(blob(0x4C, {}, 0x31))
            second = bytearray(blob(0x4C, {}, 0x32))
            for word in range(19):
                struct.pack_into("<I", first, 4 * word, 0xA1000000 + word)
                struct.pack_into("<I", second, 4 * word, 0xB2000000 + word)
            regions = [(OBJ, body), (TEMPLATES[0], bytes(first)), (TEMPLATES[1], bytes(second)), (0x00A8F600, dword(0x40900000)),
                       (0x00A8F604, dword(0x40910000)), (0x00A8F608, dword(TEMPLATES[1])), (0x00A8F60C, dword(TEMPLATES[0])),
                       (0x00ACA350, dword(0x40920000)), (0x009366C0, read(0x009366C0, 0x80))]
            stubs = [Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x0050B7A4, args=3, deref=[(0, 12)]),
                     Stub(0x005CABA4, args=1, ret=allocations), Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]),
                     Stub(0x00807E78, ret=[area]), Stub(0x00814298, args=4, deref=[(1, 12)])]
            vectors.append(vector(read, entry, 662, regions, stubs, models=models, allocated=allocations, areas=[area]))
    return vectors


# 0x0064DF84, 0x0064DEB4 and 0x0064E4E4: the constructors.

def constructor_stubs(models=(0x40A00001, 0x40A00002)):
    """The callees of the base constructor and the two derived constructors."""
    return [Stub(0x00770748, regs=("ecx",), args=1, pop=4), Stub(0x0061120C, regs=("ecx",)), Stub(0x00611408, regs=("ecx",)),
            Stub(BASE_SLOT, regs=("ecx",), args=1, pop=4), Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models)),
            Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",))]


def constructor_regions(body, threshold=0, offset=bits(6.0), archive=0x40910000):
    """The object, the base vtable, the class ids and offset, the threshold and the archive."""
    return [(OBJ, body), (BASE_VTABLE, read_vtable()), (0x009C7790, blob(0x28, {4: 0x00A8F624, 8: 0x00A8F620, 12: 0x00A8F61C, 0x20: offset}, 0x44)),
            (0x009367F0, dword(threshold)), (0x00A8F604, dword(archive))]


VTABLE = []


def read_vtable():
    """The first 0x40 bytes of the base vtable (set by generate)."""
    return VTABLE[0]


def constructor_vectors(read):
    """The base constructor with each comparison of the word at +0x68 against the threshold and the two derived constructors."""
    VTABLE[:] = [read(BASE_VTABLE, 0x40)]
    vectors = []
    values = [(0, 0), (bits(1.0), 0), (bits(-1.0), 0), (bits(5.0), bits(5.0)), (bits(5.0), bits(4.99999)), (bits(5.0), bits(5.00001)),
              (0x7FC00000, bits(1.0)), (bits(1.0), 0x7FC00000), (0x7F800000, bits(1.0)), (0xFF800000, 0xFF800000), (0x80000000, 0), (1, 0),
              (bits(300.0), bits(100.0))]
    for number, (value, threshold) in enumerate(values):
        flags = (0, 1, 0xFFFFFFFF, 0x60000000, 0x12345678)[number % 5]
        body = blob(OBJ_SIZE, {0x30: flags, 0x68: value, 0x32E: ("h", 0x1234), 0x364: 0x11, 0x368: 0x22, 0x36C: 0x33}, 0xCC)
        vectors.append(vector(read, 0x0064DF84, 249, constructor_regions(body, threshold), constructor_stubs(), stack=[0x40B00000 + number, 0x40C00000 + number],
                              models=[0x40A00001, 0x40A00002]))
    heights = [(bits(1.5), bits(6.0)), (bits(0.1), bits(0.2)), (bits(16777216.0), bits(1.0)), (bits(1e30), bits(1e-30)), (0x7FC00000, bits(1.0)),
               (0x7F800000, 0xFF800000), (bits(-6.0), bits(6.0)), (0x80000000, 0x80000000), (1, bits(6.0)), (bits(3.4e38), bits(3.4e38))]
    for entry in (0x0064DEB4, 0x0064E4E4):
        for number, (height, offset) in enumerate(heights):
            body = blob(OBJ_SIZE, {0x30: 0, 0x38: bits(2.0) + number, 0x3C: height, 0x40: bits(9.0) - number, 0x68: bits(3.0), 0x74: 1, 0x300: 2}, 0xCD)
            vectors.append(vector(read, entry, 207, constructor_regions(body, 0, offset, 0x40910000 + number),
                                  constructor_stubs((0x40A00000 + number, 0x40A10000)), stack=[0x40B10000 + number, 0x40C10000 + number],
                                  models=[0x40A00000 + number, 0x40A10000]))
    return vectors


# 0x0064DE38, 0x0064E468 and 0x0064E900: the factories.

def factory_vectors(read):
    """Each factory with a successful and a failed allocation."""
    VTABLE[:] = [read(BASE_VTABLE, 0x40)]
    vectors = []
    for entry in (0x0064DE38, 0x0064E468, 0x0064E900):
        for number, allocation in enumerate((OBJ, 0, OBJ, OBJ)):
            body = blob(OBJ_SIZE, {0x30: number, 0x38: bits(4.0), 0x3C: bits(5.0), 0x40: bits(6.0), 0x68: bits(2.0)}, 0xCE)
            regions = constructor_regions(body, 0, bits(6.0)) + [(0x00ACA350, dword(0x40920000 + number))]
            stubs = constructor_stubs() + [Stub(0x005CABA4, args=1, ret=allocation), Stub(0x0064E97C, regs=("ecx",), args=2, pop=8)]
            vectors.append(vector(read, entry, 124, regions, stubs, stack=[0x40D00000 + number], allocated=[allocation],
                                  models=[0x40A00001, 0x40A00002]))
    return vectors


def generate(read):
    """Write the fixtures."""
    write("0064D9AC_part_model_technique.json", technique_vectors(read))
    write("0064D9E4_part_model_activation.json", activation_vectors(read))
    write("0064DA98_part_model_draw.json", draw_vectors(read))
    write("0064DB78_part_model_effects.json", effect_vectors(read))
    write("0064DE10_part_model_sounds.json", sound_vectors(read))
    write("0064DE38_part_model_factories.json", factory_vectors(read))
    write("0064DEB4_part_model_constructors.json", constructor_vectors(read))
