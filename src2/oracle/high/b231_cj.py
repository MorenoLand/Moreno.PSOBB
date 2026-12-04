"""Batch 231, tag cj: 0x0066FB34..0x006703C3, the update of the hover drift object (vtable 0xB35BB0).

The shared step 0x006703C4, the sine, rand, the matrix calls, the vector transform and the segment trace are stubbed.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = float("inf")
OBJ = 0x40200000
CONSTANTS = 0x00939FF0
HIT = 0x40500000
IMAGE = {}


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, int):
        return value & 0xFFFFFFFF
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells, seed=0x5A):
    """An object body of size bytes; cells map an offset to a float, an int dword, ("h", word) or ("b", byte)."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in cells.items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


DEFAULTS = {0x38: 1.5, 0x3C: 2.5, 0x40: -3.25, 0x60: 0x1234, 0x9C: 0.25, 0xA4: 0.5, 0xA8: 1.0, 0xAC: -0.75, 0xB0: 1.0, 0xB4: 0.0, 0xB8: 0.0,
            0xBC: ("h", 0), 0xBE: ("h", 0x0100), 0xC0: ("b", 0), 0xC1: ("b", 0), 0xC2: ("b", 0)}


def run(sine=0.5, rands=(0,), traces=(0, 0, 0), transformed=(0.4, 0.9, -0.3), **cells):
    """One update. Keyword names are hex field offsets prefixed with o (o3C=...); the callees replay sine, rands, traces and transformed."""
    fields = dict(DEFAULTS)
    for name, value in cells.items():
        fields[int(name[1:], 16)] = value
    sine_bits = fb(sine)
    stubs = [
        Stub(0x006703C4, regs=("ecx",)),
        Stub(0x0082DCBC, regs=("ecx",), st0=True, ret=[sine_bits]),
        Stub(0x008587A5, ret=[v & 0xFFFFFFFF for v in rands]),
        Stub(0x0082D990, regs=("ecx",)),
        Stub(0x0082D8BC, regs=("ecx", "edx")),
        Stub(0x0082EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, b"".join(dword(fb(v)) for v in transformed))]),
        Stub(0x0082EB80, regs=("ecx",)),
        Stub(0x0077FFFC, args=3, deref=[(0, 12), (1, 12)], ret=[v & 0xFFFFFFFF for v in traces]),
    ]
    regions = [(OBJ, blob(0x100, fields)), (CONSTANTS, bytes(IMAGE["read"](CONSTANTS, 0x90)))]
    return scenario(IMAGE["read"], 0x0066FB34, 2190, regions, stubs, ecx=OBJ, registers=dict(FPU),
                    sines=[sine_bits], rands=[v & 0xFFFFFFFF for v in rands], traces=[v & 0xFFFFFFFF for v in traces],
                    transformed=[fb(v) for v in transformed])


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("0066FB34_hover_drift_update.json", flap_vectors() + mode_vectors() + move_vectors())


def flap_vectors():
    """The two flap variants: the lift clamps, the rate limit, NaN inputs and the flag clear."""
    vectors = []
    for sine in (0.5, -1.0, 1.0, 0.0, NAN):
        for height in (2.5, -3.0, 10.0, 1.86, -0.5):
            vectors.append(run(sine=sine, o3C=height))
    for rate in (1.0, 4.5, 4.999, 5.0, 20.0, -7.0, NAN):
        vectors.append(run(oB0=rate))
        vectors.append(run(oB0=rate, oC1=("b", 1)))
        vectors.append(run(oB0=rate, oC1=("b", 1), o3C=-4.0))
    for sine in (0.5, -1.0, 1.0, 0.0, NAN):
        for height in (2.5, 1.9, 1.86, 1.0, -3.0, 10.0):
            vectors.append(run(sine=sine, o3C=height, oC1=("b", 1), oB0=0.1))
    for phase in (1.0, -3.0, 0.0, -0.0, NAN, 1e30, INF):
        vectors.append(run(oA8=phase))
        vectors.append(run(oA8=phase, oC1=("b", 3)))
    return vectors


def mode_vectors():
    """The three modes with both flags, the yaw turn directions and its rounding, then the other mode values."""
    vectors = []
    for mode in (3, 0xFF):
        vectors.append(run(oC0=("b", mode)))
    for flag in (0, 1):
        vectors.append(run(oC0=("b", 0), oC1=("b", flag)))
        for roll in (0, 5000, 32767):
            vectors.append(run(oC0=("b", 1), oC1=("b", flag), rands=[roll, 12000]))
    vectors.append(run(oC0=("b", 1), oA4=NAN, oAC=-INF))
    for turn in (0, 1):
        for flag in (0, 1):
            for roll in (0, 16384, 32767, 0x7FFFFFFF, -32768, 100):
                vectors.append(run(oC0=("b", 2), oC1=("b", flag), oC2=("b", turn), rands=[roll, 9000, 22000]))
    for yaw in (0, 0x7FFFFF00, 0x80000000, 0xFFFFFF00, 0x7FFFFFFF):
        vectors.append(run(oC0=("b", 2), o60=yaw, rands=[32767]))
        vectors.append(run(oC0=("b", 2), oC2=("b", 1), o60=yaw, rands=[32767], oC1=("b", 1)))
    vectors.append(run(oC0=("b", 2), transformed=(NAN, 1.0, 2.0)))
    vectors.append(run(oC0=("b", 1), transformed=(-1.5, 7.0, 0.25), oA4=-0.5, oAC=3.0))
    return vectors


def move_vectors():
    """The three traces in every outcome, the height offset, the height band, the countdown and the bob angle."""
    vectors = []
    for first in (0, HIT):
        for second in (0, HIT):
            for third in (0, HIT):
                vectors.append(run(traces=(first, second, third)))
                vectors.append(run(traces=(first, second, third), oA8=-1.0, o3C=-8.0))
    for phase in (1.0, -1.0, 0.0, -0.0, NAN):
        vectors.append(run(traces=(HIT, 0, 0), oA8=phase))
    for height in (-30.0, -5.0, 0.0, 1.0, 1.9, 14.0, 40.0, NAN):
        vectors.append(run(o3C=height))
        vectors.append(run(o3C=height, oC1=("b", 1)))
    vectors.append(run(oA4=INF, oAC=NAN))
    vectors.append(run(oA4=3.0e38, oAC=-3.0e38, o38=3.0e38, o40=-3.0e38))
    # The countdown and the bob angle.
    for count in (1, -1, 0x7FFF, 0x8000):
        vectors.append(run(oBC=("h", count)))
    for angle in (0, 0x7FFF, 0x8000, 0xFFFF, 0x4000):
        for roll in (0, 32767, -32768, 0x7FFFFFFF):
            vectors.append(run(oBE=("h", angle), rands=[roll], sine=0.25))
    # The mode selection when the countdown is zero.
    for mode in (0, 1, 2, 3):
        for rolls in ((0,), (32767,), (16383, 100, 30000), (16384, 100, 30000), (13106, 5, 20000), (13107, 5, 20000), (30000, 20000, 5), (1, 2, 3, 4, 5)):
            vectors.append(run(oC0=("b", mode), oBC=("h", 0), rands=list(rolls) * 3))
            vectors.append(run(oC0=("b", mode), oBC=("h", 0), oC1=("b", 1), rands=list(rolls) * 3))
    vectors.append(run(oC0=("b", 2), oBC=("h", 0), rands=[13106, 5, 20000, 7, 7, 7, 7, 7]))
    vectors.append(run(oC0=("b", 2), oBC=("h", 0), rands=[13107, 5, 20000, 7, 7, 7, 7, 7]))
    vectors.append(run(oC0=("b", 1), oBC=("h", 0), rands=[1, 2, 3, 4, 5, 16383, 16384, 7]))
    return vectors
