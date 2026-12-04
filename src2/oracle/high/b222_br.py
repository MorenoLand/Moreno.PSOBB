"""Batch 222, tag br: 0x00660064..0x00660F68, the camera front effect, the alternating model, the distance culled effects and the paired buffer holder.

The camera front effect object (vtable 0x00B336E0: 0x00660064..0x00660210), the alternating model object (vtable 0x00B337B0, the factory in the gap at 0x006604BC,
the archive and texture globals 0x00660478 and 0x00660610 and the tuning globals 0x006605F0), the distance culled effect classes (vtables 0x00B33940, 0x00B33970 and
0x00B339A0, the leaf factory in the gap at 0x00660938) and the paired buffer holder (vtable 0x00B339D0). Callees outside the range are logging stubs; the callees inside
it (the constructors, the kind check, the culling distance setter, the flag tests) run for real.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NEG_INF = 0xFF800000

OBJ = 0x40200000
NEW_OBJ = 0x40600000
HANDLE = 0x40300000
CAMERA = 0x40400000
VTABLE = 0x40700000
PARENT = 0x40880000
SET_DATA = 0x40991111

SLOT_BASE = 0x00700000

G_CAMERA = 0xA48A54
G_PARENT = 0xACA350
G_TEXTURES = 0xA8FA38
G_ARCHIVE = 0xA8FA3C
G_TUNING = 0xA8FA28


def slot_target(offset):
    """The stub address a fake vtable holds for the slot at offset."""
    return SLOT_BASE + 0x10 * offset


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes (seed filled) with offset: value cells; ("h", v) is a word and ("f", v) a float."""
    data = bytearray([seed]) * size
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            if value[0] == "h":
                struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
            else:
                struct.pack_into("<I", data, offset, bits(value[1]))
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size, cells=None):
    """A region holding the image bytes at the real address, with dword overrides by address."""
    data = bytearray(read(address, size))
    for target, value in (cells or {}).items():
        struct.pack_into("<I", data, target - address, value & 0xFFFFFFFF)
    return (address, bytes(data))


def fake_vtable():
    """A vtable whose slots hold the stub addresses."""
    return (VTABLE, blob(0x60, {offset: slot_target(offset) for offset in range(0, 0x60, 4)}, 0))


def run(read, entry, size, regions, stubs, rets=None, stack=(), ecx=OBJ, extra=None):
    """One vector: every callee stubbed, rets maps a callee to its successive return values."""
    rets = rets or {}
    notes = {f"call_{ident:08X}": list(values) for ident, values in rets.items()}
    notes.update(extra or {})
    return scenario(read, entry, size, regions, stubs(rets), ecx=ecx, stack=list(stack), registers=dict(FPU), **notes)


def stub_ret(rets, ident):
    """The successive return values the vector gives a callee (zero when it gives none)."""
    return rets.get(ident) or [0]


# ----------------------------------------------------------------------------------------------------------------------
# The camera front effect object.

SET_DATA_THROUGH_SLOT = 0x7BA33C


def camera_front_stubs(transformed=(0, 0, 0)):
    """Every callee of the camera front effect object."""
    fill_bytes = b"".join(dword(v) for v in transformed)

    def stubs(rets):
        return [
            Stub(0x7BA1F0, regs=("ecx",)),
            Stub(0x5C2F74, args=1),
            Stub(0x5CABA4, args=1, ret=stub_ret(rets, 0x5CABA4)),
            Stub(0x7BA278, regs=("ecx",), args=1, pop=4),
            Stub(SET_DATA_THROUGH_SLOT, regs=("ecx",), args=1, pop=4),
            Stub(0x50981C, args=3, ret=stub_ret(rets, 0x50981C), deref=[(0, 12)]),
            Stub(0x82D990, regs=("ecx",)),
            Stub(0x82DF5C, regs=("ecx", "edx"), args=2, pop=8),
            Stub(0x82EAB8, regs=("ecx",), args=1, pop=4, deref=[("edx", 12)], fills=[(0, fill_bytes)]),
            Stub(0x82DA80),
            Stub(0x82DF08, regs=("ecx",), st0=True, ret=stub_ret(rets, 0x82DF08), deref=[("ecx", 12)]),
            Stub(0x82EBAC, regs=("ecx", "edx"), deref=[("ecx", 12), ("edx", 12)]),
            Stub(0x508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
        ]

    return stubs


def camera_regions(read, scale=60.0, angles=(1, 2, 3), position=(1.5, -2.5, 3.5), effect=HANDLE):
    """The object, the camera and the globals the move reads."""
    return [
        (OBJ, blob(0xA0, {0x90: effect, 0x38: ("f", 7.0), 0x3C: ("f", 8.0), 0x40: ("f", 9.0)})),
        (G_CAMERA, dword(CAMERA)),
        (CAMERA, blob(0x1A0, {0x178: ("f", position[0]), 0x17C: ("f", position[1]), 0x180: ("f", position[2]),
                              0x190: angles[0], 0x194: angles[1], 0x198: angles[2]})),
        image(read, 0x938E80, 0x10, {0x938E80: bits(scale) if not isinstance(scale, int) else scale}),
    ]


def camera_move_vectors(read):
    """0x00660208 and 0x00660210: the facing, its scale, the camera position and the held effect."""
    vectors = []
    cases = [
        ((0.0, 0.0, -1.0), 60.0), ((0.25, -0.5, 0.75), 60.0), ((1.0, 2.0, 3.0), 0.0), ((0.1, 0.2, 0.3), 3.0e38), ((1.5, -2.5, 3.5), -1.5),
        ((-0.0, 0.0, 1.0), 60.0), ((0.333333, 0.666667, 0.999999), 60.0), ((1.0e-40, 5.0e-45, 1.0), 16777217.0), ((0.5, 0.5, 0.5), 1.0e-20),
        ((float("inf"), 0.0, 1.0), 60.0), ((0.5, -float("inf"), 0.5), 60.0), ((float("nan"), 0.0, 1.0), 60.0), ((0.5, 0.5, 0.5), float("nan")),
        ((0.5, 0.5, 0.5), float("inf")), ((0.0, 0.0, 0.0), float("inf")),
    ]
    for entry, size in ((0x660210, 207), (0x660208, 6)):
        for k, (facing, scale) in enumerate(cases):
            transformed = [bits(v) if not isinstance(v, int) else v for v in facing]
            scale_value = bits(scale)
            effect = HANDLE if k % 4 != 3 else 0
            regions = camera_regions(read, scale=scale_value, angles=(k, 0xFFFF0000 + k, 0x7FFFFFFF if k % 5 == 0 else k * 977), effect=effect)
            vectors.append(run(read, entry, size, regions, camera_front_stubs(transformed), rets={0x82DF08: [bits(1.5)]},
                               extra={"transformed": b"".join(dword(v) for v in transformed).hex()}))
    return vectors


def camera_destroy_vectors(read):
    """0x00660064 (deleting destructor) and 0x00660088 (destructor) with and without a held effect."""
    vectors = []
    for flags in (0, 1, 2, 0xFFFFFFFE, 0xFFFFFFFF):
        regions = [(OBJ, blob(0xA0, {0x90: HANDLE})), (HANDLE, blob(0x20, {8: ("h", 0x1230)}))]
        vectors.append(run(read, 0x660064, 33, regions, camera_front_stubs(), stack=[flags]))
    for held in (HANDLE, 0):
        for word in (0, 0x8000, 0xFFFF, 0x1234):
            regions = [(OBJ, blob(0xA0, {0x90: held})), (HANDLE, blob(0x20, {8: ("h", word)}))]
            vectors.append(run(read, 0x660088, 113, regions, camera_front_stubs()))
    return vectors


def camera_construct_vectors(read):
    """0x00660174 (constructor) and 0x006600FC (factory)."""
    vectors = []
    tail = [(0x9C87E4, dword(0x0C1A5501)), image(read, 0xB336E0, 0x20)]
    for parent, set_data in ((PARENT, SET_DATA), (PARENT, 0), (0, 0xFFFFFFFF), (0xFFFFFFFF, 0x80000000)):
        for handle in (HANDLE, 0):
            regions = tail + [(OBJ, blob(0xA0, {0x90: 0x77777777}))]
            vectors.append(run(read, 0x660174, 148, regions, camera_front_stubs(), rets={0x50981C: [handle]}, stack=[parent, set_data]))
    for allocated in (NEW_OBJ, 0):
        regions = tail + [(NEW_OBJ, blob(0xA0, {0x90: 0x77777777}))]
        vectors.append(run(read, 0x6600FC, 120, regions, camera_front_stubs(), rets={0x5CABA4: [allocated], 0x50981C: [HANDLE]}, stack=[PARENT, SET_DATA]))
    vectors.append(run(read, 0x6600FC, 120, tail + [(NEW_OBJ, blob(0xA0))], camera_front_stubs(), rets={0x5CABA4: [NEW_OBJ], 0x50981C: [0]},
                       stack=[0, 0]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The alternating model object.

ENTRY_TABLE = 0x938E98


def alternating_stubs(rets):
    """Every callee of the alternating model object and of its archive and texture globals."""
    return [
        Stub(0x5C2F74, args=1),
        Stub(0x5CABA4, args=1, ret=stub_ret(rets, 0x5CABA4)),
        Stub(0x7B4E84, args=1),
        Stub(0x7B9C8C, regs=("ecx",)),
        Stub(0x65FDA0, regs=("ecx",)),
        Stub(0x65FE18, regs=("ecx",), args=2, pop=8),
        Stub(0x65FEEC, regs=("ecx",)),
        Stub(0x82E900, args=1, pop=4, st0=True, ret=stub_ret(rets, 0x82E900)),
        Stub(0x7B9A88, regs=("ecx",), args=2, pop=8),
        Stub(0x7B4F54, regs=("ecx",)),
        Stub(0x78EA50, args=2, st0=True, ret=stub_ret(rets, 0x78EA50), deref=[(0, 12), (1, 12)]),
        Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=stub_ret(rets, 0x7BA468)),
        Stub(0x829CC8, regs=("ecx",)),
        Stub(0x82D7B0),
        Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x83A314, regs=("ecx", "edx"), args=2, pop=8),
        Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=stub_ret(rets, 0x5B8610)),
        Stub(0x831758, regs=("ecx",)),
        Stub(0x82DA80),
        Stub(0x61CDB0, args=2),
        Stub(0x829DE0, regs=("ecx",)),
        Stub(0x82E960, args=1),
        Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x8581C5, args=1, ret=stub_ret(rets, 0x8581C5)),
        Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14),
        Stub(0x8009DC, args=1, ret=stub_ret(rets, 0x8009DC)),
        Stub(0x6086E8, args=5),
        Stub(slot_target(0x24), regs=("ecx",), args=2, pop=8, ret=stub_ret(rets, slot_target(0x24))),
    ]


def alternating_object(cells=None):
    """An alternating model object image."""
    values = {0: VTABLE, 0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x5C: 0x11111111, 0x60: 0x22222222, 0x64: 0x33333333,
              0x68: ("f", 2.0), 0xBC: 0x77777777, 0x30: 0x00000102}
    values.update(cells or {})
    return blob(0xC8, values)


def alternating_destroy_vectors(read):
    """0x006602E0 (deleting destructor) and 0x00660304 (destructor)."""
    vectors = []
    for flags in (0, 1, 2, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x6602E0, 33, [(OBJ, alternating_object())], alternating_stubs, stack=[flags]))
    vectors.append(run(read, 0x660304, 102, [(OBJ, alternating_object())], alternating_stubs))
    return vectors


def alternating_range_vectors(read):
    """0x0066036C: the squared radius against the planar squared distance (NaN included)."""
    vectors = []
    camera = [(G_CAMERA, dword(CAMERA)), (CAMERA, blob(0x190, {0x178: ("f", 4.0), 0x17C: ("f", 5.0), 0x180: ("f", 6.0)}))]
    for radius in (10.0, 0.0, -10.0, 1.0e19, 1.0e-30, float("nan"), float("inf"), 3.0):
        for distance in (0.0, 99.0, 100.0, 101.0, 9.0, float("nan"), float("inf"), 1.0e38):
            for probe in (0, 1, 0x77):
                if probe != 0 and not (radius == 10.0 and distance in (100.0, 101.0)):
                    continue
                vectors.append(run(read, 0x66036C, 78, [(OBJ, alternating_object())] + camera, alternating_stubs,
                                   rets={0x78EA50: [bits(distance)], 0x7BA468: [probe]}, stack=[0x12345678, bits(radius)]))
    return vectors


def alternating_draw_vectors(read):
    """0x006603BC: the range gate, the texture list and the archive entry."""
    vectors = []
    for gate in (0, 1, 0xFFFFFFFF):
        for textures in (0, 0x40A00000):
            for entry in (0, 1, 7):
                regions = [(OBJ, alternating_object({0xBC: entry})), fake_vtable(), (G_TEXTURES, dword(textures)), (G_ARCHIVE, dword(0x40B00000))]
                vectors.append(run(read, 0x6603BC, 99, regions, alternating_stubs, rets={slot_target(0x24): [gate], 0x5B8610: [0x40C00000]}))
    return vectors


def alternating_refresh_vectors(read):
    """0x00660420: the entry parity of the truncated absolute value."""
    vectors = []
    for magnitude in (0.0, 0.5, 1.0, 1.9, 2.0, 3.99, 4.0, 7.0, 1.0e10, 2147483647.0, 2147483648.0, float("inf"), float("nan"), 1.0e-30, 1.0e38):
        regions = [(OBJ, alternating_object({0x68: ("f", -magnitude if magnitude == magnitude else magnitude)})), image(read, ENTRY_TABLE, 0x10)]
        vectors.append(run(read, 0x660420, 88, regions, alternating_stubs, rets={0x82E900: [bits(magnitude)]}))
    regions = [(OBJ, alternating_object()), image(read, ENTRY_TABLE, 0x10, {ENTRY_TABLE: 0x11112222, ENTRY_TABLE + 4: 0x33334444})]
    for magnitude in (1.0, 2.0):
        vectors.append(run(read, 0x660420, 88, regions, alternating_stubs, rets={0x82E900: [bits(magnitude)]}))
    return vectors


def alternating_construct_vectors(read):
    """0x00660538 (constructor) and 0x006604BC (factory)."""
    vectors = []
    tail = [(0x9C8804, dword(0x0C1A5502)), image(read, ENTRY_TABLE, 0x10)]
    for parent, set_data in ((PARENT, SET_DATA), (0, 0xFFFFFFFF)):
        for magnitude in (0.0, 1.0, 2.5, 3.0, float("nan"), 1.0e10):
            regions = tail + [(OBJ, alternating_object({0x30: 0x00000102}))]
            vectors.append(run(read, 0x660538, 181, regions, alternating_stubs, rets={0x82E900: [bits(magnitude)]}, stack=[parent, set_data]))
    regions = tail + [(OBJ, alternating_object({0x30: 0xFFFFFFFF}))]
    vectors.append(run(read, 0x660538, 181, regions, alternating_stubs, rets={0x82E900: [bits(1.0)]}, stack=[PARENT, SET_DATA]))
    for allocated in (NEW_OBJ, 0):
        regions = tail + [(G_PARENT, dword(PARENT)), (NEW_OBJ, alternating_object())]
        vectors.append(run(read, 0x6604BC, 125, regions, alternating_stubs, rets={0x5CABA4: [allocated], 0x82E900: [bits(1.0)]}, stack=[SET_DATA]))
    return vectors


def alternating_global_vectors(read):
    """0x00660478 (release), 0x006605F0 (tuning globals) and 0x00660610 (load)."""
    vectors = []
    for textures in (0, 0x40A00000):
        for archive in (0, 0x40B00000):
            vectors.append(run(read, 0x660478, 67, [(G_TEXTURES, dword(textures)), (G_ARCHIVE, dword(archive))], alternating_stubs))
    vectors.append(run(read, 0x6605F0, 31, [(G_TUNING, blob(12, None, 0x66))], alternating_stubs))
    for allocated in (NEW_OBJ, 0):
        for textures in (0x40A00000, 0):
            regions = [(G_TEXTURES, dword(0x11111111)), (G_ARCHIVE, dword(0x22222222))]
            vectors.append(run(read, 0x660610, 232, regions, alternating_stubs,
                               rets={0x8581C5: [allocated], 0x8009DC: [textures], 0x5B8610: [0x40D00000, 0x40E00000]}))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The distance culled effect classes.

def culled_stubs(rets):
    """Every callee of the distance culled effect classes."""
    return [
        Stub(0x5C2F74, args=1),
        Stub(0x5CABA4, args=1, ret=stub_ret(rets, 0x5CABA4)),
        Stub(0x7BA1F0, regs=("ecx",)),
        Stub(0x7BA278, regs=("ecx",), args=1, pop=4),
        Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x78EA2C, args=2, st0=True, ret=stub_ret(rets, 0x78EA2C), deref=[(0, 12), (1, 12)]),
        Stub(0x508DB8, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
        Stub(0x508DD0, regs=("ecx",), args=1, pop=4, deref=[(0, 12)]),
        Stub(0x508DAC, regs=("ecx",), args=1, pop=4),
        Stub(0x508EE4, regs=("ecx",), args=1, pop=4),
        Stub(0x508F08, regs=("ecx",), args=1, pop=4),
        Stub(0x508F28, regs=("ecx",), args=1, pop=4),
        Stub(0x508F38, regs=("ecx",), args=1, pop=4),
        Stub(0x509DC4, args=4, ret=stub_ret(rets, 0x509DC4), deref=[(0, 12), (1, 12)]),
        Stub(0x509B24, args=3, ret=stub_ret(rets, 0x509B24), deref=[(0, 12), (1, 12)]),
        Stub(0x807AC0, ret=stub_ret(rets, 0x807AC0)),
        Stub(0x8173B4, regs=("ecx",), ret=stub_ret(rets, 0x8173B4)),
        Stub(0x61CDB0, args=4),
    ]


def culled_object(cells=None):
    """A distance culled effect object image."""
    values = {0: 0x11111111, 8: ("h", 0x1230), 0x38: ("f", 1.0), 0x3C: ("f", 2.0), 0x40: ("f", 3.0), 0x5C: 0x0A0B0C0D, 0x60: 0x0E0F1011, 0x64: 0x12131415,
              0x68: ("f", 5.0), 0x6C: ("f", 0.5), 0x70: ("f", 1.0), 0x84: 0, 0x88: 0, 0x8C: 0, 0x90: HANDLE, 0x94: ("f", 100.0), 0x98: 0x99999999,
              0x9C: 0x22222222}
    values.update(cells or {})
    return blob(0xA0, values)


def culled_handle(cells=None):
    """An effect handle image."""
    values = {0x2C: ("h", 0x1111), 0x2E: ("h", 0x2222), 0x44: 0x33333333, 0x48: 0x44444444, 0x64: 0x55555555, 0x68: 0x66666666}
    values.update(cells or {})
    return blob(0x80, values)


def culled_destroy_vectors(read):
    """The deleting destructors and destructors of the base, middle and leaf classes."""
    vectors = []
    pairs = ((0x6606F8, 33, 0x660790, 113), (0x66071C, 33, 0x660740, 77), (0x660804, 33, 0x660828, 77))
    for deleting, deleting_size, plain, plain_size in pairs:
        for flags in (0, 1, 2, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, deleting, deleting_size, [(OBJ, culled_object()), (HANDLE, culled_handle({8: ("h", 0x1230)}))], culled_stubs, stack=[flags]))
        for held in (HANDLE, 0):
            for word in (0, 0xFFFF):
                vectors.append(run(read, plain, plain_size, [(OBJ, culled_object({0x90: held})), (HANDLE, blob(0x20, {8: ("h", word)}))], culled_stubs))
    return vectors


def culled_step_vectors(read):
    """0x006608D4: the culling distance against the camera and the held effect."""
    vectors = []
    camera = [(G_CAMERA, dword(CAMERA)), (CAMERA, blob(0x190, {0x178: ("f", 4.0), 0x17C: ("f", 5.0), 0x180: ("f", 6.0)}))]
    cases = [(50.0, 100.0), (100.0, 100.0), (100.0000076, 100.0), (150.0, 100.0), (0.0, 0.0), (float("nan"), 100.0), (50.0, float("nan")), (float("inf"), 1.0e38),
             (1.0e38, float("inf")), (-1.0, 0.0), (3.0e9, 3.0e9)]
    for distance, limit in cases:
        for held in (HANDLE, 0):
            if held == 0 and distance not in (50.0, 150.0):
                continue
            regions = [(OBJ, culled_object({0x94: ("f", limit) if limit == limit else NAN, 0x90: held})), (HANDLE, culled_handle())] + camera
            vectors.append(run(read, 0x6608D4, 88, regions, culled_stubs, rets={0x78EA2C: [bits(distance)]}))
    return vectors


def culled_small_vectors(read):
    """0x0066092C (the task check), 0x00660CE4 (the kind check), 0x00660EC4 (the culling distance), 0x00660F20 and 0x00660F38."""
    vectors = []
    for result in (0, 1, 0x1234, 0xFFFFFFFF):
        vectors.append(run(read, 0x66092C, 10, [(OBJ, culled_object())], culled_stubs, rets={0x8173B4: [result]}))
    for kind in (0xFFFFFFFF, 0x80000000, 0, 1, 0x23F, 0x240, 0x241, 0x7FFFFFFF, 100):
        vectors.append(run(read, 0x660CE4, 28, [], culled_stubs, stack=[kind]))
    for kind in (0, 1, 2, 3, 4, 5, 0xFF, 0x100, 0xFFFFFFFF):
        vectors.append(run(read, 0x660EC4, 89, [(OBJ, culled_object())], culled_stubs, stack=[kind]))
    for flags in (0, 1, 0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFF, 0x40000000):
        vectors.append(run(read, 0x660F20, 22, [(OBJ, culled_object({0x9C: flags}))], culled_stubs))
    for word in (0, 0x12345678, 0xFFFFFFFF, 0x80008000, 0x0001FFFF):
        for flags in (0, 0x40000001):
            vectors.append(run(read, 0x660F38, 48, [(OBJ, culled_object({0x88: word, 0x9C: flags}))], culled_stubs))
    return vectors


def culled_construct_vectors(read):
    """0x00660A1C, 0x006609B4 and 0x00660938: the base and leaf constructors and the leaf factory."""
    vectors = []
    tail = [(0x9C8834, dword(0x0C1A5503)), (0x9C8838, dword(0x0C1A5504)), image(read, 0xB33940, 0x20),
            image(read, 0x938F28, 0x24)]
    for parent, set_data in ((PARENT, SET_DATA), (PARENT, 0), (0, 0xFFFFFFFF)):
        regions = tail + [(OBJ, culled_object())]
        vectors.append(run(read, 0x660A1C, 143, regions, culled_stubs, stack=[parent, set_data]))
    for parent, set_data in ((PARENT, SET_DATA), (0, 0xFFFFFFFF)):
        for mode in (0.5, -1.0):
            regions = tail + [(OBJ, culled_object({0x70: ("f", mode)}))]
            vectors.append(run(read, 0x6609B4, 101, regions, culled_stubs, rets={0x509DC4: [HANDLE], 0x807AC0: [3]}, stack=[parent, set_data]))
    for allocated in (NEW_OBJ, 0):
        regions = tail + [(G_PARENT, dword(PARENT)), (NEW_OBJ, culled_object({0x70: ("f", 2.5)}))]
        vectors.append(run(read, 0x660938, 126, regions, culled_stubs,
                           rets={0x5CABA4: [allocated], 0x509DC4: [HANDLE], 0x807AC0: [3]}, stack=[SET_DATA]))
    return vectors


def culled_create_vectors(read):
    """0x00660AAC: the kind check, the mode switch, the creation call and the culling distance."""
    vectors = []

    def create(cells, area, constants=None):
        regions = [(OBJ, culled_object(cells)), image(read, 0x938F28, 0x24, constants)]
        vectors.append(run(read, 0x660AAC, 568, regions, culled_stubs, rets={0x509DC4: [0x40990001], 0x509B24: [0x40990002], 0x807AC0: [area]}))

    modes = [("f", -1.0), ("f", -0.5), ("f", 0.0), ("f", 0.5), ("f", 1.0), ("f", 1.99), ("f", 2.0), ("f", 2.5), ("f", 3.0), ("f", 3.99), ("f", 4.0), ("f", 1.0e10),
             NAN, INF, NEG_INF]
    for mode in modes:
        for idword in (0, 1):
            for pair in (0, 1):
                create({0x70: mode, 0x84: idword, 0x88: pair}, 3)
    for area in (0xE, 3, 0):
        for idword in (0, 1, 5):
            for color in (0, 1, 5, 0xFFFFFFFF):
                create({0x84: idword, 0x8C: color, 0x70: ("f", 2.0)}, area)
    for kind in (-1.0, 0.0, 1.5, 575.9, 576.0, 100000.0, 1.0e10, -1.0e10):
        create({0x68: ("f", kind)}, 3)
    for kind in (NAN, INF, NEG_INF):
        create({0x68: kind}, 3)
    create({0x70: ("f", 0.25)}, 3, {0x938F44: bits(0.5)})
    create({0x70: ("f", 0.75)}, 3, {0x938F44: bits(0.5)})
    create({0x70: ("f", 3.0)}, 3, {0x938F44: NAN})
    return vectors


def culled_refresh_vectors(read):
    """0x00660D00: the ratios of the packed id, the flag tests, the culling distance and the color."""
    vectors = []

    def refresh(cells, handle_cells=None, constants=None):
        regions = [(OBJ, culled_object(cells)), (HANDLE, culled_handle(handle_cells)), image(read, 0x938F28, 0x24, constants)]
        vectors.append(run(read, 0x660D00, 451, regions, culled_stubs))

    def packed(first, second, kind):
        return ((second & 0xFFF) << 20) | ((first & 0xFFF) << 8) | (kind & 0xFF)

    for first in (0, 1, 255, 256, 0xFFF):
        for second in (0, 1, 15, 16, 17, 0xFFF):
            for flags in (0, 0x80000000):
                refresh({0x84: packed(first, second, 1 + (first + second) % 5), 0x9C: flags, 0x8C: 0xFFFFFFFF})
    for kind in (0, 1, 2, 3, 4, 9):
        for flags in (0, 1, 0x40000000, 0x40000001, 0x80000001):
            refresh({0x84: packed(2, 3, kind), 0x9C: flags, 0x8C: 0x01020304})
    for color in (0xFFFFFFFF, 0, 0x00FFFFFF, 0x01000000, 0x80000000, 0xFF123456, 0xFEFFFFFF):
        for flags in (0, 0x80000000):
            refresh({0x84: packed(0, 0, 1), 0x9C: flags, 0x8C: color})
            refresh({0x84: packed(7, 9, 1), 0x9C: flags, 0x8C: color})
    for word in (0x80000000, 0xFFFFFFFF, 0x12345678, 0xFFF00000, 0x000FFF00):
        refresh({0x84: word, 0x88: 0xAAAA5555, 0x9C: 0})
    refresh({0x84: packed(1, 1, 1), 0x6C: 0x7F800001, 0x70: NAN, 0x88: 0xFFFF0000})
    refresh({0x84: packed(1, 1, 1)}, {0x2E: ("h", 0xFFFF), 0x2C: ("h", 0xFFFF)})
    refresh({0x84: packed(0, 0, 1), 0x9C: 0x80000000}, {0x2E: ("h", 0xFFFF), 0x2C: ("h", 0xFFFF)})
    refresh({0x84: packed(1, 1, 1)}, None, {0x938F30: bits(128.0)})
    refresh({0x84: packed(5, 20, 1)}, None, {0x938F28: bits(0.5), 0x938F30: bits(64.0)})
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The paired buffer holder.

def paired_stubs(rets):
    """The one callee of the paired buffer holder."""
    return [Stub(0x857E98, args=1)]


def paired_vectors(read):
    """0x00660878 (deleting destructor) and 0x0066089C (destructor)."""
    vectors = []
    for flags in (0, 1, 2, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(read, 0x660878, 33, [(OBJ, blob(0x10, {4: 0x40A00000, 8: 0x40B00000}))], paired_stubs, stack=[flags]))
    for first in (0, 0x40A00000):
        for second in (0, 0x40B00000):
            vectors.append(run(read, 0x66089C, 53, [(OBJ, blob(0x10, {0: 0x11111111, 4: first, 8: second}))], paired_stubs))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------

def generate(read):
    """Write the fixtures."""
    write("00660064_camera_front_effect.json",
          camera_destroy_vectors(read) + camera_construct_vectors(read) + camera_move_vectors(read))
    write("006602E0_alternating_model.json",
          alternating_destroy_vectors(read) + alternating_range_vectors(read) + alternating_draw_vectors(read) + alternating_refresh_vectors(read)
          + alternating_construct_vectors(read) + alternating_global_vectors(read))
    write("006606F8_distance_culled_effect.json",
          culled_destroy_vectors(read) + culled_step_vectors(read) + culled_small_vectors(read) + culled_construct_vectors(read)
          + culled_create_vectors(read) + culled_refresh_vectors(read))
    write("00660878_paired_buffer_holder.json", paired_vectors(read))
