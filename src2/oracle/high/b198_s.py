"""Batch 198, tag s: 0x0062D4F8..0x0062DFCC.

The meka fish (vtables 0x00B2A220 and 0x00B2A254) and jungle biwamushi (vtable 0x00B2A288) creature objects (destructors, archive
release, constructors and archive loaders), the deleting destructors of the 0x00B2A440 and 0x00B2A740 classes, the switch state
step 0x0062DF24 and the indexed sound step 0x0062DFA8.
"""

import struct

from vectors import write
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario

FPU = {"fpcw": X87_DOUBLE}
NAN = 0x7FC00000
OBJ = 0x40200000
ARCH = 0x40400000
MODEL = 0x40440000
MODELP = 0x40450000
TEXTURES = 0x40460000
MOTION = 0x40430000
SOUND_TABLE = 0x932B00

# (name, vtable, archive global, owner global, descriptor, entries: deleting dtor, dtor, release, ctor, loader)
CLASSES = [
    ("fish0", 0xB2A220, 0xA8EEA0, 0x9C6018, 0x9C5FC8, (0x62D4F8, 0x62D51C, 0x62D654, 0x62D6EC, 0x62DE58)),
    ("fish1", 0xB2A254, 0xA8EE9C, 0x9C601C, 0x9C5FE8, (0x62D56C, 0x62D590, 0x62D8A8, 0x62D940, 0x62DDD4)),
    ("biwamushi", 0xB2A288, 0xA8EE98, 0x9C6020, 0x9C6008, (0x62D5E0, 0x62D604, 0x62DAFC, 0x62DB94, 0x62DD50)),
]


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: value) cells; floats become single-precision bits."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def generate(read):
    """Write the fixture."""
    write("0062D4F8_meka_creatures.json", creature_vectors(read) + shared_vectors(read))


def creature_vectors(read):
    """The three creature classes."""
    vectors = []
    free = Stub(0x5C2F74, args=1)
    base_dtor = Stub(0x622F58, regs=("ecx",))
    delete_archive = Stub(0x4066A8, args=1, regs=("ecx",), pop=4)
    for name, vtable, archive_global, owner_global, descriptor, entries in CLASSES:
        deleting, dtor, release, ctor, loader = entries
        world = lambda obj=None, archive=ARCH, extra=(): [(OBJ, obj if obj is not None else blob(0x110)),
                                                          (archive_global, dword(archive))] + list(extra)
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(scenario(read, deleting, 33, world(), [free, base_dtor], ecx=OBJ, stack=[flags], registers=dict(FPU)))
        vectors.append(scenario(read, dtor, 77, world(), [base_dtor], ecx=OBJ, registers=dict(FPU)))
        for archive in (0, ARCH):
            vectors.append(scenario(read, release, 30, world(archive=archive), [delete_archive], registers=dict(FPU)))

        # The loader: the allocation succeeds or fails.
        alloc = lambda value: Stub(0x8581C5, args=1, ret=[value])
        construct_archive = Stub(0x5B7A84, args=5, regs=("ecx",), pop=0x14)
        for allocation in (ARCH, 0, 0x40500000):
            vectors.append(scenario(read, loader, 131, world(archive=0x11112222), [alloc(allocation), construct_archive],
                                    registers=dict(FPU), allocations=[allocation]))

        # The constructor.
        def construct(count, size_a, size_b, spawn, roll, sine, draw_range=0x43AF0000):
            cells = {0x84: size_a, 0x88: size_b, 0x68: 2.0, 0x38: 4.0, 0x3C: 5.0, 0x40: 6.0}
            extra = [(owner_global, read(owner_global, 4)), (MOTION, blob(0x10, {4: count})), (MODEL, blob(0x10, {4: MODELP})),
                     (MODELP, blob(0x20, {0x14: draw_range}))]
            stubs = [Stub(0x623690, regs=("ecx",)), Stub(0x7BA33C, args=1, regs=("ecx",), pop=4),
                     Stub(0x5B8610, args=1, regs=("ecx",), pop=4, ret=[MODEL]),
                     Stub(0x5B8624, args=1, regs=("ecx",), pop=4, ret=[TEXTURES]),
                     Stub(0x5B8638, args=1, regs=("ecx",), pop=4, ret=[MOTION]),
                     Stub(0x8587A5, ret=[roll]), Stub(0x82DCBC, regs=("ecx",), st0=True, ret=[sine])]
            return scenario(read, ctor, 441, world(blob(0x110, cells), extra=extra), stubs, ecx=OBJ, stack=[spawn],
                            registers=dict(FPU), random=[roll], sine=[sine], models=[MODEL], textures=[TEXTURES], motions=[MOTION])

        for count, size_a, size_b, spawn, roll, sine, draw_range in (
                (31, 0, 0, 0x40800000, 0, fb(0.5), 0x43AF0000), (1, 5, 7, 1, 12345, fb(-0.25), 0),
                (0, 1, 1, 0xFFFFFFFF, 32767, fb(1.0), 0x7FFFFFFF), (2, 0xFFFFFFFF, 0xFFFFFFFF, 0, 0x7FFFFFFF, fb(0.0), 5),
                (0x7FFFFFFF, 0x7FFFFFFF, 0x80000000, 5, 0xFFFFFFFF, NAN, 6),
                (0x80000000, 0x80000000, 3, 6, 40000, fb(2.0), 7),
                (0xFFFFFFFF, 10, 0, 7, 1, fb(1.5), 8), (100, -5 & 0xFFFFFFFF, 9, 8, 300, fb(0.1), 9)):
            vectors.append(construct(count, size_a, size_b, spawn, roll, sine, draw_range))
    return vectors


def shared_vectors(read):
    """The deleting destructors of the 0x00B2A440 and 0x00B2A740 classes, the switch state step and the sound step."""
    vectors = []
    free = Stub(0x5C2F74, args=1)
    for entry, dtor in ((0x62DEDC, 0x62EE7C), (0x62DF00, 0x62EECC)):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(scenario(read, entry, 33, [(OBJ, blob(0x110))], [free, Stub(dtor, regs=("ecx",))], ecx=OBJ, stack=[flags],
                                    registers=dict(FPU)))

    # The switch state step: the sign of the truncated float at +0x70 and the scene mode.
    for value in (-3.0, -0.5, -0.0, 0.0, 0.5, 0.99, 1.0, 7.25, 1e10, -1e10, NAN, 0x7F800000, 0xFF800000, 2147483520.0):
        for scene in (0xA, 0, 0xB, 0xFFFFFFFF) if value == 0.0 else (0xA, 0):
            cells = {0x70: value, 0x8C: 0x55, 0x34C: 0x66, 0x350: 0x77}
            vectors.append(scenario(read, 0x62DF24, 132, [(OBJ, blob(0x400, cells))], [Stub(0x7A61A4, ret=[scene])], ecx=OBJ,
                                    registers=dict(FPU), scenes=[scene]))

    # The sound step: the table entry at the returned index.
    table = b"".join(dword(0x1000 + 7 * k) for k in range(16))
    for index in (0, 1, 5, 15):
        stubs = [Stub(0x807E78, ret=[index]), Stub(0x814298, args=4, deref=[(1, 12)])]
        vectors.append(scenario(read, 0x62DFA8, 33, [(OBJ, blob(0x110, {0x38: 1.0, 0x3C: 2.0, 0x40: 3.0})), (SOUND_TABLE, table)],
                                stubs, ecx=OBJ, registers=dict(FPU), indexes=[index]))
    return vectors
