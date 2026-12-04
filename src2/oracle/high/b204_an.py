"""Batch 204, tag an: 0x00642DB0..0x00643720, the butterfly field object.

The update (vtable slot 1, 0x00642DB0), the draw (slot 2, 0x00643504) and its body (0x0064353C), the factory (0x00643598, a function the
function table does not list), the constructor (0x00643614), the archive release (0x0064367C) and the archive loader (0x0064369C).
"""

import random
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
ARCH = 0x40400000
SPAWN = 0x40410000
VTABLE = 0xB2F1B8
ARCHIVE_GLOBAL = 0xA8F338
OUT_VECTOR = (1.25, 0.5, -2.5)


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word, ("b", v) a byte."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def stubs_for(**returns):
    """The callees of the update; the keyword lists are the sine, rand and transformed-vector values."""
    sines = bits(returns.get("sines", [0.5]))
    rands = bits(returns.get("rands", [0]))
    transformed = struct.pack("<3I", *bits(returns.get("transformed", OUT_VECTOR)))
    return [
        Stub(0x0082DCBC, regs=("ecx",), st0=True, ret=sines), Stub(0x008587A5, ret=rands), Stub(0x0082D990, regs=("ecx",)),
        Stub(0x0082D8BC, regs=("ecx", "edx")),
        Stub(0x0082EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, transformed)]),
        Stub(0x0082EB80, regs=("ecx",)),
        Stub(0x0082EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
    ]


def generate(read):
    """Write the four fixtures."""
    write("00642DB0_butterfly_update.json", update_vectors(read))
    write("00643504_butterfly_draw.json", draw_vectors(read))
    write("00643598_butterfly_construct.json", construct_vectors(read))
    write("0064367C_butterfly_archive.json", archive_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------

def update_object(height, hover, b9, b8, ba, timer, phase, extra=None):
    """A butterfly object image."""
    cells = {0: VTABLE, 0x38: 1.5, 0x3C: height, 0x40: -3.0, 0x60: 0x1234, 0x94: hover, 0x9C: 0.25, 0xA0: -0.125, 0xA4: 0.5,
             0xA8: phase, 0xAC: 0.75, 0xB0: 0.2, 0xB4: ("h", timer), 0xB6: ("h", 0x4000), 0xB8: ("b", b8), 0xB9: ("b", b9),
             0xBA: ("b", ba)}
    cells.update(extra or {})
    return blob(0xBC, cells)


def update_vector(read, obj, **returns):
    """One update vector; the replayed values go into the vector so that the test host can return them."""
    extra = {"sines": bits(returns.get("sines", [0.5])), "rands": bits(returns.get("rands", [0])),
             "transformed": bits(returns.get("transformed", OUT_VECTOR))}
    return scenario(read, 0x642DB0, 1876, [(OBJ, obj)], stubs_for(**returns), ecx=OBJ, registers=dict(FPU), **extra)


RAND_SETS = [
    [0, 0, 0, 0, 0, 0],
    [0x7FFF] * 8,
    [0x4000] * 8,
    [0x3333, 0x1000, 0x6000, 0x3333, 0x7000, 0x0800, 0x7FFF, 0x2000],
    [0x3334, 0x7FFF, 0x0001, 0x4000, 0x3FFF, 0x5000, 0x0100, 0x7F00],
    [0x1234, 0x5678, 0x2345, 0x6789, 0x3456, 0x789A, 0x4567, 0x0ABC],
    [0x7FFF, 0, 0x7FFF, 0, 0x7FFF, 0, 0x7FFF, 0],
]


def update_vectors(read):
    """The update: both flap modes, every state, the timer, the height limits and the random branches."""
    vectors = []
    generator = random.Random(0x642DB0)
    # Heights relative to the target (hover 10 + sine 0.5 * 3.2 = 11.6): far below, just inside, inside, above the ceiling.
    heights = [-40.0, 0.0, 5.6, 11.6, 11.7, 20.0, 23.6, 23.7, 100.0]
    phases = [0.0, 4.5, 4.99, 5.0, 3.0]
    for b9 in (0, 1):
        for b8 in (0, 1, 2, 3):
            for ba in (0, 1):
                for timer in (0, 3, 0xFFFF):
                    for rands in RAND_SETS:
                        height = generator.choice(heights)
                        phase = generator.choice(phases)
                        sine = generator.choice([0.5, -1.0, 1.0, 0.0, -0.25])
                        vectors.append(update_vector(read, update_object(height, 10.0, b9, b8, ba, timer, phase),
                                                     rands=rands, sines=[sine]))
    for height in heights:
        for b9 in (0, 1):
            for phase in phases:
                vectors.append(update_vector(read, update_object(height, 10.0, b9, 1, 0, 5, phase), rands=RAND_SETS[5]))
    for rands in RAND_SETS[:3]:
        for b8 in (1, 2):
            for b9 in (0, 1):
                vectors.append(update_vector(read, update_object(11.0, 10.0, b9, b8, 1 - b9, 7, 1.0), rands=rands,
                                             transformed=[generator.uniform(-0.1, 0.1), 0.0, generator.uniform(-0.1, 0.1)]))
    for wide in (0x7FFF, 0, 0x4000):
        vectors.append(update_vector(read, update_object(11.0, 10.0, 0, 2, 0, 9, 1.0, {0x60: 0x7FFFFF00}), rands=[wide] * 8))
        vectors.append(update_vector(read, update_object(11.0, 10.0, 0, 2, 1, 9, 1.0, {0x60: 0x80000010}), rands=[wide] * 8))
    # A bob angle past 0x8000 (a negative word), NaN and infinite inputs.
    vectors.append(update_vector(read, update_object(11.0, 10.0, 0, 1, 0, 5, 1.0, {0xB6: ("h", 0xFF00)}), rands=[0x7FFF] * 4,
                                 sines=[-0.75]))
    vectors.append(update_vector(read, update_object(NAN, 10.0, 0, 1, 0, 5, 1.0), rands=RAND_SETS[5]))
    vectors.append(update_vector(read, update_object(NAN, 10.0, 1, 1, 0, 5, 1.0), rands=RAND_SETS[5]))
    vectors.append(update_vector(read, update_object(11.0, NAN, 0, 2, 0, 0, NAN), rands=RAND_SETS[5]))
    vectors.append(update_vector(read, update_object(11.0, 10.0, 1, 1, 0, 0, NAN), rands=RAND_SETS[5]))
    vectors.append(update_vector(read, update_object(11.0, 10.0, 0, 1, 0, 5, 1.0), rands=RAND_SETS[5], sines=[NAN]))
    vectors.append(update_vector(read, update_object(1e30, 10.0, 0, 0, 0, 0, 0.0), rands=RAND_SETS[5]))
    vectors.append(update_vector(read, update_object(-1e30, 1e30, 1, 1, 0, 0, 0.0), rands=[0x7FFF] * 8))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def draw_stubs(check, motion=0x40660000, model=0x40650000, textures=0x40670000):
    """The callees of the draw and its body."""
    return [
        Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=[check]), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=[textures]),
        Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x0082E9E4, regs=("ecx", "edx")),
        Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[model]), Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=[motion]),
        Stub(0x0083BD00, regs=("ecx", "edx"), args=1, pop=4),
    ]


def DRAW_VALUES(check):
    """The values the draw test host replays (the stubs return the same ones)."""
    return {"check": [check], "textures": [0x40670000], "models": [0x40650000], "motions": [0x40660000]}


def draw_vectors(read):
    """The draw (with and without the draw check) and the body draw."""
    vectors = []
    image = (VTABLE, bytes(read(VTABLE, 0x40)))
    for archive in (ARCH, 0):
        for check in (0, 1, 0x12345678):
            obj = blob(0xBC, {0: VTABLE, 0x38: 1.5, 0x3C: -2.0, 0x40: 3.25, 0x60: 0xCAFE, 0xA8: 2.5})
            vectors.append(scenario(read, 0x643504, 55, [(OBJ, obj), image, (ARCHIVE_GLOBAL, dword(archive))], draw_stubs(check),
                                    ecx=OBJ, **DRAW_VALUES(check)))
    for archive in (ARCH, 0x40400040):
        for yaw in (0, 0x1234, 0xFFFFFFFF):
            obj = blob(0xBC, {0x38: -1.0, 0x3C: 4.0, 0x40: 8.5, 0x60: yaw, 0xA8: 17.0})
            vectors.append(scenario(read, 0x64353C, 90, [(OBJ, obj), (ARCHIVE_GLOBAL, dword(archive))], draw_stubs(1), ecx=OBJ, **DRAW_VALUES(1)))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def construct_vectors(read):
    """The factory and the constructor."""
    vectors = []
    record = bytes(read(0x9C6FF8, 4))
    stubs = lambda allocation=0: [Stub(0x005CABA4, args=1, ret=[allocation]), Stub(0x007BA278, regs=("ecx",), args=1, pop=4),
                                  Stub(0x00643720, regs=("ecx",))]
    for parent, name in ((0x5A5A1234, 0x9C6FF8), (0, 0xFFFFFFFF)):
        words = [0x11111111 * (k + 1) for k in range(12)]
        words[3], words[4], words[5] = fb(1.5), fb(-2.5), fb(3.25)
        spawn = struct.pack("<12I", *[w & 0xFFFFFFFF for w in words])
        regions = [(OBJ, blob(0xBC)), (SPAWN, spawn), (0xACA350, dword(parent)), (0x9C6FF8, dword(name))]
        vectors.append(scenario(read, 0x643614, 101, regions, stubs()[1:], ecx=OBJ, stack=[parent, SPAWN]))
        for allocation in (OBJ, 0):
            vectors.append(scenario(read, 0x643598, 123, regions, stubs(allocation), stack=[SPAWN],
                                    registers={}, allocation=[allocation]))
    assert record
    return vectors


def archive_vectors(read):
    """The archive release and loader."""
    vectors = []
    for archive in (0, ARCH):
        vectors.append(scenario(read, 0x64367C, 30, [(ARCHIVE_GLOBAL, dword(archive))], [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]))
    for allocation in (ARCH, 0):
        vectors.append(scenario(read, 0x64369C, 131, [(ARCHIVE_GLOBAL, dword(0x77777777))],
                                [Stub(0x008581C5, args=1, ret=[allocation]), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14)],
                                allocation=[allocation]))
    return vectors
