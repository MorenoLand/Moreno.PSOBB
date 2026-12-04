"""Batch 257dy: 0x00696914, the player ground decal constructor (vtable 0xB39638)."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

DECAL = 0x40200000
PLAYER = 0x40300000
HITS = 0x40400000
HIT = 0x40410000
PARENT_GLOBAL = 0x00ACA344
TAG_GLOBAL = 0x009CB9C0
FPCW = {"fpcw": 0x027F}
QNAN = 0x7FC00000


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def word_of(value):
    """A float given as a float or as raw bits."""
    return value if isinstance(value, int) else bits(value)


def player_image(state=0, height=17.5, position=(10.25, -3.5, 42.0), angle=0x1234):
    """The player fields the constructor reads, as two regions (+0x1C state, +0x38 position, +0x60 angle, +0xE3C height)."""
    image = bytearray(fill(0x64, 0x6C))
    struct.pack_into("<H", image, 0x1C, state & 0xFFFF)
    for k, value in enumerate(position):
        struct.pack_into("<I", image, 0x38 + 4 * k, word_of(value))
    struct.pack_into("<I", image, 0x60, angle & 0xFFFFFFFF)
    return [(PLAYER, bytes(image)), (PLAYER + 0xE3C, dword(word_of(height)))]


def hit_image(position=(11.0, -4.75, 40.5), normal=(0.1, 0.95, -0.2)):
    """The ground hit record: the contact point, then the surface normal."""
    return b"".join(dword(word_of(v)) for v in tuple(position) + tuple(normal))


def decal(read, mode=0x1B, state=0, facing=0, cls=1, height=17.5, position=(10.25, -3.5, 42.0), angle=0x1234, hits=HITS,
          hit=(11.0, -4.75, 40.5), normal=(0.1, 0.95, -0.2), random=0x1234, cosine=0.75, sine=-0.5, angles=(0x1111, 0x4000),
          axes=(0.25, -0.5, 0.8125, 0.375, 0.9, -0.125), flags=0x00F0):
    """One constructor run."""
    obj = bytearray(fill(0xC4, 0xEE))
    struct.pack_into("<H", obj, 8, flags)
    transformed = b"".join(dword(word_of(v)) for v in axes)
    regions = [(DECAL, bytes(obj)), *player_image(state, height, position, angle),
               (HITS, dword(0x5A5A5A5A) + dword(HIT)), (HIT, hit_image(hit, normal)),
               (PARENT_GLOBAL, dword(0x40700000)), (TAG_GLOBAL, dword(0x13572468))]
    stubs = [Stub(0x008193CC, regs=("ecx",), args=1, pop=4), Stub(0x00807AC0, ret=mode),
             Stub(0x0068C454, regs=("ecx",), ret=cls), Stub(0x00780630, args=2, deref=[(0, 12)], ret=hits),
             Stub(0x008587A5, ret=random), Stub(0x0082DDD8, regs=("ecx",), st0=True, ret=word_of(cosine)),
             Stub(0x0082DCBC, regs=("ecx",), st0=True, ret=word_of(sine)),
             Stub(0x007A8E2C, args=3, deref=[(0, 12)], writes=[(1, angles[0]), (2, angles[1])]),
             Stub(0x0082D7B0), Stub(0x00830CD8, regs=("ecx",)), Stub(0x0082D8BC, regs=("ecx", "edx")),
             Stub(0x00830C04, regs=("ecx", "edx")),
             Stub(0x0083C128, regs=("ecx", "edx"), args=2, pop=8, deref=[("edx", 24)], fills=[(0, transformed)]),
             Stub(0x0082DA80)]
    extra = {"mode": mode & 0xFFFFFFFF, "cls": cls & 0xFFFFFFFF, "hits": hits, "random": random & 0xFFFFFFFF,
             "cosine": word_of(cosine), "sine": word_of(sine), "angles": [a & 0xFFFFFFFF for a in angles],
             "transformed": transformed.hex()}
    return scenario(read, 0x00696914, 1931, regions, stubs, ecx=DECAL, stack=[PLAYER, facing], registers=dict(FPCW), **extra)


def vectors(read):
    """Every branch of the constructor."""
    result = []

    def run(**kw):
        result.append(decal(read, **kw))

    # The player state guard (word, unsigned) across every tint.
    for mode, state in ((0x1B, 4), (0x1C, 5), (0x1D, 0xFFFF), (0x1A, 0x8000), (0x1E, 4), (0, 0x0104)):
        run(mode=mode, state=state, facing=0x12340001)
    # Every class entry, the default and the sign extension of the class byte.
    for cls in list(range(1, 12)) + [0, 12, 0xFF, 0x80, 0x7F, 0x12345603, 0xFFFFFF0B, 0x100]:
        run(cls=cls, height=16.0 + (cls & 7) * 0.625, mode=(0x1B, 0x1C, 0x1D, 0x20)[cls & 3])
    # Heights below, at and well above the class base, and quiet NaN / infinity.
    for cls, height in ((1, 12.0), (2, 19.75), (4, 30.5), (9, -2.0), (5, QNAN), (6, 0x7F800000), (3, 0.0)):
        run(cls=cls, height=height)
    # No ground under the player.
    for mode, facing in ((0x1B, 0), (0x1D, 1), (0, 2)):
        run(mode=mode, facing=facing, hits=0)
    # Facing: ahead, behind, others finish after the ground trace; only the low word is stored.
    for facing, angle in ((0, 0x1234), (1, 0x1234), (1, 0x7FFF), (1, 0xFFFF8000), (1, 0x00018000), (0, 0xABCD9000),
                          (2, 0x1234), (0xFFFF, 0x1234), (0x10000, 0x4321), (0x10001, 0xC000), (0x8000, 0)):
        run(facing=facing, angle=angle, cls=7)
    # The ground pitch window.
    for pitch in (0x1FFF, 0x2000, 0x2001, 0x4000, 0x5FFF, 0x6000, 0x6001, -5, -0x80000000, 0x7FFFFFFF, 0):
        run(angles=(0x2222, pitch), cls=2, facing=1)
    # The random jitter and the trigonometry results.
    for random, cosine, sine in ((0, 1.0, 0.0), (0x7FFF, -1.0, 1.0), (0x4000, 0.0, -1.0), (0x3A5C, 0.70710677, 0.70710677),
                                 (1, -0.25, QNAN)):
        run(random=random, cosine=cosine, sine=sine, cls=10)
    # Varied positions, ground hits and transformed axes for the quad.
    for k, (axes, hit) in enumerate((
            ((0.0, 0.0, 1.0, 0.0, 1.0, 0.0), (0.0, 0.0, 0.0)),
            ((0.1234, -0.9876, 0.33, -0.71, 0.0625, 0.7), (-1250.5, 300.125, 987.25)),
            ((-1.5, 2.25, -3.125, 4.5, -5.75, 6.0), (1e-3, -2e5, 3.3)),
            ((1e-20, -1e20, 0.5, 3.0e-5, 7.7, -0.001), (5.0, 5.0, 5.0)),
            ((QNAN, 0.5, -0.5, 0.25, QNAN, 1.0), (2.5, 3.5, 4.5)))):
        run(axes=axes, hit=hit, cls=1 + 4 * k % 11, position=(1.5 * k, -2.0 + k, 3.25 * k), mode=0x1C, height=18.0 - k)
    # The first axis product is stored as a float and reloaded for three corners; these axes round differently.
    run(axes=(0xBF76BFDA, 0.3, -0.7, 0x3F13526F, 0.6, 0.2), cls=1, height=17.5)
    return result


def generate(read):
    """Write the fixture."""
    write("00696914_player_ground_decal.json", vectors(read))
