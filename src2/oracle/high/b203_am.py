"""Batch 203, tag am: 0x006420A0..0x00642DB0, the wreck and hahen debris objects, their archive loads and the lobby music zones."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OBJ2 = 0x40210000
CONT = 0x40220000
CTRL = 0x40230000
ZONES = 0x40300000
VT = 0x40100000
CVT = 0x40110000
ARCH_A = 0x40400000
ARCH_B = 0x40410000

IMAGE = {}

# The three debris vtables and the type words they store.
DEBRIS_TYPES = (0x9C6F74, 0x9C6F78, 0x9C6F80, 0x9C6F84)
MUSIC_GLOBALS = {
    "container": 0xA8F320, "handled": 0xA8F324, "area": 0xA8F328, "track": 0xA8F32C, "disabled": 0xA94B60,
    "playing": 0xAC9D20, "current": 0xAAB210, "slot": 0xA9C4F4, "parent": 0xACA350,
}
FILL_RECORD = b"".join(struct.pack("<I", 0xA0000000 + k * 0x111) for k in range(15))


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, dword) pairs."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def img(address, length=0x40):
    """A region holding the image's bytes at address."""
    return address, bytes(IMAGE["read"](address, length))


def cells(**values):
    """The extra values the test hosts replay."""
    return {name: [v & 0xFFFFFFFF for v in items] for name, items in values.items()}


def run(read, entry, size, regions, stubs, ecx=0, stack=(), extra=None):
    """One vector with the x87 control word the original runs under."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **(extra or {}))


# ------------------------------------------------------------------------------------------------ the debris objects

def object_stubs(allocs, news=(0,), check=(0,), slot12=(0,), slot13=(0,)):
    """Every callee of the debris object functions."""
    return [
        Stub(0x00641C18, regs=("ecx",), args=1, pop=4), Stub(0x00641218, regs=("ecx",)), Stub(0x007BA1F0, regs=("ecx",)),
        Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B4F54, regs=("ecx",)), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x005C2F74, args=1), Stub(0x005CABA4, args=1, ret=list(allocs)), Stub(0x008581C5, args=1, ret=list(news)),
        Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=list(check)),
        Stub(0x00641474, regs=("ecx",), ret=list(slot12)), Stub(0x00641CC0, regs=("ecx",), ret=list(slot13)),
    ]


def object_run(read, entry, size, obj_fields=(), ecx=OBJ, stack=(), allocs=(OBJ,), news=(0,), check=(0,), slot12=(0,), slot13=(0,),
               archives=(0x11111111, 0x22222222), vtable_value=None):
    """One debris object vector."""
    fields = list(obj_fields)
    if vtable_value is not None:
        fields.append((0, vtable_value))
    regions = [(OBJ, build(0xC0, fields + [(4, 0x11223344)])), img(0xB2EEB8), img(0xB2EF60), img(0xB2F008),
               (VT, build(0x40, [(0x24, 0x7BA468), (0x30, 0x641474), (0x34, 0x641CC0)], 0x33))]
    regions += [img(a, 4) for a in DEBRIS_TYPES]
    regions += [(0xA8F2D8, dword(archives[0])), (0xA8F2D4, dword(archives[1]))]
    extra = cells(alloc=allocs, new=news, call_007BA468=check, call_00641474=slot12, call_00641CC0=slot13)
    return run(read, entry, size, regions, object_stubs(allocs, news, check, slot12, slot13), ecx=ecx, stack=stack, extra=extra)


def object_vectors(read):
    """Every function of the debris objects."""
    vectors = []
    for slot in (0, 1, 5, 0xFF, 0x100, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x1234):
        vectors.append(object_run(read, 0x006420A0, 205, [(0x84, slot), (0xB8, 0x77), (0xB4, 0x99)], stack=[0x40800000]))
    vectors.append(object_run(read, 0x006420A0, 205, [(0x84, 3)], stack=[0]))
    for entry, size in ((0x00642338, 131), (0x006424A8, 131)):
        for spawn in (0x40800000, 0, 0xFFFFFFFF):
            vectors.append(object_run(read, entry, size, stack=[spawn]))
    for entry, size in ((0x006422C0, 123), (0x00642430, 123)):
        for spawn in (0x40800000, 0xFFFFFFFF):
            vectors.append(object_run(read, entry, size, stack=[spawn], allocs=(OBJ,)))
        vectors.append(object_run(read, entry, size, stack=[0x40800000], allocs=(0,)))
    for entry, size in ((0x00642270, 77), (0x006423E0, 77), (0x00642D60, 77)):
        vectors.append(object_run(read, entry, size, vtable_value=0xDEADBEEF))
        vectors.append(object_run(read, entry, size, vtable_value=0))
    for entry in (0x0064224C, 0x006423BC, 0x00642D3C):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(object_run(read, entry, 33, stack=[flags], vtable_value=0xDEADBEEF))
    for result in (0, 1, 0x12345678, 0xFFFFFFFF):
        vectors.append(object_run(read, 0x0064252C, 6, vtable_value=VT, slot12=(result,)))
    for check in (0, 1, 0x80000000, 0xFFFFFFFF):
        for result in (0, 7):
            vectors.append(object_run(read, 0x00642534, 37, [(0xAC, 0x11112222), (0xB0, 0x33334444)], vtable_value=VT, check=(check,),
                                      slot13=(result,)))
    vectors.append(object_run(read, 0x00642534, 37, [(0xAC, 0), (0xB0, 0xFFFFFFFF)], vtable_value=VT, check=(1,), slot13=(0x55,)))
    for news in ((ARCH_A, ARCH_B), (0, ARCH_B), (ARCH_A, 0), (0, 0)):
        vectors.append(object_run(read, 0x00642170, 220, news=news))
    return vectors


# ------------------------------------------------------------------------------------------------ the music zones and controller

def music_stubs(within=(0,), build_mode=(0,), lobby=(0,), player=(0,), children=0, record=False, allocs=(OBJ,), area=(0,)):
    """Every callee of the music functions."""
    return [
        Stub(0x007BA278, regs=("ecx",), args=1, pop=4), Stub(0x007BA1F0, regs=("ecx",)), Stub(0x005C2F74, args=1),
        Stub(0x007BA33C, regs=("ecx",), args=1, pop=4, deref=[(0, 0x3C)] if record else []),
        Stub(0x00661E0C, regs=("ecx",), args=1, pop=4, ret=list(within)), Stub(0x006DC358, ret=list(build_mode)),
        Stub(0x0080A640, ret=list(lobby)), Stub(0x00814AFC, args=1), Stub(0x008193CC, regs=("ecx",), args=1, pop=4),
        Stub(0x008171E8, regs=("ecx",)), Stub(0x00641450, regs=("ecx",), args=1, pop=4), Stub(0x0068D5A8, args=1, ret=list(player)),
        Stub(0x00817574, regs=("ecx",), stores=[(0xA8F324, 1)] if children else []), Stub(0x005CABA4, args=1, ret=list(allocs)),
        Stub(0x00807AC0, ret=list(area)), Stub(0x0080CA60, args=1, fills=[(0, FILL_RECORD)]),
    ]


def music_regions(zone_fields=(), globals_=None, controller_fields=(), container=0, container_vtable=CVT):
    """The memory of the music functions."""
    values = {"container": container, "handled": 0, "area": 0, "track": 0xFF, "disabled": 0, "playing": 0, "current": 0, "slot": 3,
              "parent": 0x77665544}
    values.update(globals_ or {})
    regions = [(address, dword(values[name])) for name, address in MUSIC_GLOBALS.items()]
    regions += [(OBJ, build(0xA0, list(zone_fields) + [(4, 0x11223344)])), (CTRL, build(0x20, list(controller_fields) + [(4, 0x55667788)], 0x66)),
                (CONT, build(0x1C, [(0, container_vtable)], 0x44)), (CVT, build(0x40, [(0, 0x641450)], 0x45)),
                img(0xB2F100), img(0xB2F12C), img(0x9C6FB8, 4), img(0x9C6FBC, 4), img(0x9C6FC0, 0x20), img(0x934EFC, 0x40),
                (0xA8F314, build(12, [], 0x71))]
    return regions


def music_run(read, entry, size, ecx=OBJ, stack=(), zone_fields=(), globals_=None, controller_fields=(), container=0, within=(0,),
              build_mode=(0,), lobby=(0,), player=(0,), children=0, record=False, allocs=(OBJ,), area=(0,), regions=None):
    """One music vector."""
    regions = regions if regions is not None else music_regions(zone_fields, globals_, controller_fields, container)
    extra = cells(call_00661E0C=within, call_006DC358=build_mode, call_0080A640=lobby, call_0068D5A8=player, alloc=allocs, area=area,
                  children=[children])
    stubs = music_stubs(within, build_mode, lobby, player, children, record, allocs, area)
    return run(read, entry, size, regions, stubs, ecx=ecx, stack=stack, extra=extra)


def zone_vectors(read):
    """The zone object functions."""
    vectors = []
    for entry in (0x0064255C,):
        for flags in (0, 1, 2, 0xFFFFFFFF):
            vectors.append(music_run(read, entry, 33, stack=[flags], zone_fields=[(0, 0xDEADBEEF)]))
    vectors.append(music_run(read, 0x00642580, 77, zone_fields=[(0, 0xDEADBEEF)]))
    for value in (0, 5, 6, 7, 11, 12, 13, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFA, 0xFFFFFFF9, 17):
        vectors.append(music_run(read, 0x0064266C, 182, stack=[0x40800000, 0x40900000],
                                 zone_fields=[(0x68, 0x41200000), (0x84, value), (0x90, 0x77), (0x98, 0x88), (0x9C, 0x99)]))
    vectors.append(music_run(read, 0x0064266C, 182, stack=[0, 0xFFFFFFFF], zone_fields=[(0x68, 0), (0x84, 3)]))
    # The proximity test: the player in or out of range, against each stored state.
    for within in (0, 1, 0x1234):
        for state in (0, 1, 2, 0xFFFFFFFF):
            for range_bits in (bits(1.5), 0, bits(float("nan")), bits(3.0e20), 0x80000000, bits(-2.0)):
                if range_bits != bits(1.5) and (state, within) not in ((1, 0), (0, 1)):
                    continue
                vectors.append(music_run(read, 0x0064278C, 91, zone_fields=[(0x90, state), (0x98, range_bits)], within=(within,)))
    # The update: every classification, the playing track and the disabled flag.
    for disabled in (0, 1, 0xFFFFFFFF):
        for state, within in ((0, 0), (0, 1), (1, 0), (1, 1), (2, 1)):
            for track, current in ((0, 0), (0, 1), (2, 0xFF), (3, 3), (4, 0), (4, 4), (1, 4), (5, 0)):
                if disabled and (state, within) != (1, 1):
                    continue
                vectors.append(music_run(read, 0x00642724, 104, zone_fields=[(0x90, state), (0x98, bits(2.0)), (0x9C, track)],
                                         globals_={"disabled": disabled, "track": current, "handled": 0x55}, within=(within,)))
    for lobby, current in ((0, 7), (1, 7), (1, 0), (1, 15)):
        for mode in (0, 1):
            vectors.append(music_run(read, 0x00642724, 104, zone_fields=[(0x90, 1), (0x98, bits(2.0)), (0x9C, 4)],
                                     globals_={"track": 0xFF, "current": current}, within=(1,), lobby=(lobby,), build_mode=(mode,)))
    return vectors


def controller_vectors(read):
    """The controller, the selection and the constants."""
    vectors = []
    for parent in (0x40800000, 0, 0xFFFFFFFF):
        vectors.append(music_run(read, 0x00642BDC, 52, ecx=CTRL, stack=[parent], globals_={"area": 0x99}))
    for flags in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(music_run(read, 0x006425D0, 33, ecx=CTRL, stack=[flags], container=CONT, controller_fields=[(0, 0xDEADBEEF)]))
    for container in (0, CONT):
        vectors.append(music_run(read, 0x006425F4, 117, ecx=CTRL, container=container, controller_fields=[(0, 0xDEADBEEF)]))
    vectors.append(music_run(read, 0x00642C10, 31))
    # The area music: every area with and without the lobby and the debug build.
    for lobby in (0, 1):
        for area in list(range(0, 18)) + [0x2D, 0xFFFFFFFF, 0x80000000]:
            for mode in (0, 1) if area == 15 else (0,):
                vectors.append(music_run(read, 0x00642C30, 266, globals_={"current": area, "area": 0x31}, lobby=(lobby,), build_mode=(mode,)))
    # The switch: disabled, debug build, same track, new tracks and an index past the table.
    for disabled, mode, index, track in ((1, 0, 2, 0), (0, 1, 2, 0), (0, 0, 2, 2), (0, 0, 0, 0xFF), (0, 0, 1, 0), (0, 0, 4, 0), (0, 0, 5, 0),
                                         (0xFFFFFFFF, 0, 3, 0), (0, 0, 3, 0xFFFFFFFF)):
        vectors.append(music_run(read, 0x006427E8, 59, stack=[index], globals_={"disabled": disabled, "track": track}, build_mode=(mode,)))
    # The controller update.
    for timer in (5, 1, 0, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(music_run(read, 0x00642824, 151, ecx=CTRL, controller_fields=[(0x1C, timer)], lobby=(1,), container=CONT))
    update = dict(ecx=CTRL, controller_fields=[(0x1C, 0)])
    for lobby, player in ((0, 0), (0, 5), (1, 0)):
        vectors.append(music_run(read, 0x00642824, 151, lobby=(lobby, 1), player=(player,), container=CONT, **update))
    for disabled in (0, 1):
        for mode, playing in ((1, 0), (1, 1), (0, 0), (0, 1)):
            vectors.append(music_run(read, 0x00642824, 151, lobby=(1, 1), build_mode=(mode, 0), container=CONT, globals_={"disabled": disabled, "playing": playing},
                                     **update))
    for container, children, playing, lobby, current, area in (
        (0, 0, 1, (1, 0), 3, 3), (CONT, 1, 0, (1, 1), 3, 4), (CONT, 0, 0, (1, 1), 3, 3), (CONT, 0, 1, (1, 0), 3, 4),
        (CONT, 0, 1, (1, 1), 3, 3), (CONT, 0, 1, (1, 1), 3, 4), (0, 0, 0, (1, 1, 1), 0xFFFFFFFF, 0), (CONT, 1, 1, (1, 1), 3, 4),
    ):
        vectors.append(music_run(read, 0x00642824, 151, lobby=lobby, container=container, children=children,
                                 globals_={"playing": playing, "current": current, "area": area}, **update))
    return vectors


# ------------------------------------------------------------------------------------------------ the music setup

def setup_run(read, area, allocs, parent=0x77665544, zone_values=None):
    """One setup vector: the allocations come from allocs, the area from the host."""
    zones = []
    for index in range(12):
        word = (zone_values or {}).get(index, (0x41200000 + index, index * 5 - 3))
        zones.append((ZONES + 0x100 * index, build(0xA0, [(0x68, word[0]), (0x84, word[1]), (0x90, 0x77), (0x98, 0x88), (0x9C, 0x99), (4, 0x11)])))
    regions = [(MUSIC_GLOBALS[name], dword(value)) for name, value in (("container", 0x31313131), ("handled", 0x55), ("area", 0x66), ("track", 0x77),
                                                                       ("parent", parent))]
    regions += [(CONT, build(0x1C, [], 0x44)), (CTRL, build(0x20, [(4, 0x55667788)], 0x66)), img(0xB2F100), img(0x9C6FB8, 4), img(0x9C6FBC, 4),
                img(0x934F40, 240), img(0x935040, 240)] + zones
    extra = cells(alloc=allocs, area=[area])
    stubs = music_stubs(record=True, allocs=allocs, area=(area,))
    return run(read, 0x006428BC, 800, regions, stubs, extra=extra)


def setup_vectors(read):
    """Every branch of the music setup."""
    zones = [ZONES + 0x100 * i for i in range(12)]
    full = [CONT, CTRL] + zones
    vectors = []
    for area in (0, 0x2D, 0x12):
        vectors.append(setup_run(read, area, full))
    vectors.append(setup_run(read, 0x12, full, parent=0, zone_values={0: (0, 0), 3: (0x80000000, 0xFFFFFFFF), 7: (0xFFFFFFFF, 0x7FFFFFFF), 9: (0x3F800000, 6)}))
    for area in (1, 0x13, 0x2C, 0xFFFFFFFF, 0x11):
        vectors.append(setup_run(read, area, full))
    vectors.append(setup_run(read, 0, [0, CTRL] + zones))
    vectors.append(setup_run(read, 0x2D, [CONT, 0] + zones))
    vectors.append(setup_run(read, 0x12, [0, 0] + zones))
    vectors.append(setup_run(read, 0, [CONT, CTRL] + [0 if i in (0, 5, 11) else z for i, z in enumerate(zones)]))
    vectors.append(setup_run(read, 0x12, [CONT, CTRL] + [0] * 12))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("006420A0_wreck_hahen_objects.json", object_vectors(read))
    write("0064255C_wreck_hahen_music_zone.json", zone_vectors(read))
    write("006425D0_wreck_hahen_music_controller.json", controller_vectors(read))
    write("006428BC_wreck_hahen_music_setup.json", setup_vectors(read))
