"""Batch 218, tag bj: 0x006572EC..0x006581D4, the field door family.

The fe_obj_door objects (vtable 0xB32168: factory 0x00657358, which the function table does not list, constructor, tuning initializer and the resource release and
loader), the switch driven beam doors (vtable 0xB32240: deleting destructor, destructor, update, draw, setup refresh, count clamp, resource release, factory 0x00657A04,
which the function table does not list, constructor, open flag refresh and resource loader) and the beam door panels (vtable 0xB32340: deleting destructor, destructor,
update, draw and event handler). The factories run the real constructors, 0x0065768C and 0x00657D50 the real destructors, 0x00657718 the real 0x00657B20 and
0x00657964, 0x00657A80 the real 0x006579A4. The callees outside the range are stubs (0x0061CDB0 is a nullsub).
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
OBJ = 0x40200000
CHILD = 0x40210000
NEW = 0x40300000
ARCH = 0x40310000
MODEL = 0x40320000
LEVELS = [0x40330000, 0x40340000, 0x40350000, 0x40360000]
MOTION = 0x40420000
RECORD = 0x40430000
PLAYER = 0x40400000
PLAYER_VTABLE = 0x40410000
VT_A, VT_B, VT_C = 0xB32168, 0xB32240, 0xB32340
IMAGE = {}


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def bits(values):
    """Float values as dwords (integers pass through)."""
    return [fb(v) if isinstance(v, float) else v & 0xFFFFFFFF for v in values]


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes with (offset: value) cells; floats become single-precision bits, ("h", v) a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def image(address, length):
    """Image bytes (the reader is set by generate)."""
    return bytes(IMAGE["read"](address, length))


def run(entry, size, regions, stubs, ecx=0, stack=(), floats=False, **extra):
    """One scenario; floats runs with the x87 control word the original code runs with."""
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU) if floats else None, **extra)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("006572EC_fe_obj_door.json", fe_vectors())
    write("0065768C_beam_door_switch.json", switch_vectors())
    write("00657D50_beam_door_panel.json", panel_vectors())


# ----------------------------------------------------------------------------------------------------------------------
# The stubs, one factory per callee (the C# test host logs the same lines).

def base_ctor(address):
    """A thiscall one-argument constructor (ret 4)."""
    return Stub(address, regs=("ecx",), args=1, pop=4)


def entity_stubs():
    """The entity table, collider and base callees."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x007B4F54, regs=("ecx",)),
            Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]), Stub(0x007B999C, args=1),
            Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8)]


def archive_stubs(models=(), textures=(), motions=(), new=ARCH, tex_archive=0, find=(), player=0):
    """The archive, texture and model callees of the loaders and the releases."""
    return [Stub(0x008581C5, args=1, ret=new), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14), Stub(0x005B90D0, regs=("ecx",)),
            Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models) or [0]), Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=list(textures) or [0]),
            Stub(0x005B8638, regs=("ecx",), args=1, pop=4, ret=list(motions) or [0]), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
            Stub(0x008009DC, args=1, ret=tex_archive), Stub(0x00800B5C, args=1), Stub(0x00834C58, regs=("ecx",)), Stub(0x00834F64, regs=("ecx",)),
            Stub(0x0081A630, args=2, ret=list(find) or [0]), Stub(0x0066F3D4, args=3, ret=player)]


def draw_stubs(models=(), checks=(1,), flags=(), check_address=0x007BA468, check_args=2):
    """The matrix, model and material callees of the draws (the virtual draw check returns checks)."""
    return [Stub(check_address, regs=("ecx",), args=check_args, pop=4 * check_args, ret=list(checks)), Stub(0x0081A588, args=2), Stub(0x00816EEC, args=1, ret=list(flags) or [0]),
            Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
            Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00835068), Stub(0x00835078), Stub(0x00835090, regs=("ecx",)), Stub(0x0082DBAC), Stub(0x0082DAB0),
            Stub(0x00835F78), Stub(0x0083603C), Stub(0x00835574, regs=("ecx", "edx"), args=1, pop=4),
            Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=list(models) or [0])]


def player_stubs():
    """The four virtual slots of the model player (slot 0 deleting destructor, 2, 3 and 4)."""
    return [Stub(0x00700100, regs=("ecx",), args=1, pop=4), Stub(0x00700110, regs=("ecx",), args=2, pop=8), Stub(0x00700120, regs=("ecx",), args=1, pop=4),
            Stub(0x00700130, regs=("ecx",))]


def player_regions(player=True):
    """The model player object and its vtable."""
    return [(PLAYER, blob(0x10, {0: PLAYER_VTABLE})), (PLAYER_VTABLE, blob(0x20, {0: 0x700100, 8: 0x700110, 0xC: 0x700120, 0x10: 0x700130}))]


# ----------------------------------------------------------------------------------------------------------------------
# The fe_obj_door objects.

def fe_globals(archive=ARCH, textures=0x40500000, tuning=(0, 0, 0)):
    """The globals 0x00A8F738..0x00A8F770 (tuning floats, archive, models, motions and the texture list)."""
    return 0xA8F738, blob(0x38, {0x00: tuning[0], 0x04: tuning[1], 0x08: tuning[2], 0x10: archive, 0x14: 0x1111, 0x18: 0x2222, 0x1C: 0x3333, 0x20: 0x4444,
                                 0x24: 0x5555, 0x28: 0x6666, 0x2C: 0x7777, 0x30: textures})


def fe_object(cells=None, base=OBJ):
    """An fe_obj_door object image (the +0x84 and +0x8C values stand for what the spawn virtual reads)."""
    values = {0x00: 0x11223344, 0x04: 0x55667788, 0x30: 0x00001000, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x84: 0x0000A105, 0x8C: 3}
    values.update(cells or {})
    return base, blob(0x100, values)


def fe_constructor_regions(base=OBJ, cells=None, parent=0x40370000):
    """The object, vtable, type name, collider table and parent global the constructor and the factory read."""
    return [fe_object(cells, base), (VT_A, image(VT_A, 0x20)), (0x9C7BD4, image(0x9C7BD4, 0x30)), (0xACA350, dword(parent))]


def fe_constructor_stubs():
    """The callees of the constructor (the spawn virtual is 0x007BA33C)."""
    return [base_ctor(0x007B4B48), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]),
            Stub(0x007B4F54, regs=("ecx",))]


def fe_vectors():
    """The release, the factory, the constructor, the tuning initializer and the loader."""
    vectors = []
    # 0x006572EC: the models 1..4 are released only with an archive; the texture list always.
    models = [0x40340001, 0x40340002, 0x40340003, 0x40340004]
    for archive, textures in ((0, 0), (0, 0x40510000), (ARCH, 0), (ARCH, 0x40510000), (0xFFFFFFFF, 0xFFFFFFFF), (1, 0x80000000)):
        stubs = [Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=models), Stub(0x00834F64, regs=("ecx",)), Stub(0x00800B5C, args=1),
                 Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
        vectors.append(run(0x006572EC, 106, [fe_globals(archive, textures)], stubs, models=models))
    # 0x00657358: the factory with the real constructor.
    for allocation in (NEW, 0):
        for spawn in (0x40380000, 0, 0xFFFFFFFF):
            stubs = [Stub(0x005CABA4, args=1, ret=allocation)] + fe_constructor_stubs()
            vectors.append(run(0x00657358, 123, fe_constructor_regions(NEW), stubs, stack=[spawn], allocation=[allocation]))
    # 0x006573D4: the lit byte, the switch id and the digit.
    settings = ((0x00000000, 0), (0x00000001, 1), (0x000000FF, 2), (0x00000100, 3), (0x00000905, 5), (0x00000A00, 7), (0x00006300, 0x7FFFFFFF), (0x0000FF00, 0x80000000),
                (0xFFFFFFFF, 0x80000001), (0x12345678, 0xFFFFFFFF), (0x80000000, 0xFFFFFFFE), (0x0000A105, 100), (0x00001F63, 101), (0x00002A2A, 0xFFFFFFFD),
                (0x00000B00, 4), (0x00000C00, 9))
    for setting, value in settings:
        vectors.append(run(0x006573D4, 327, fe_constructor_regions(OBJ, {0x84: setting, 0x8C: value}), fe_constructor_stubs(), ecx=OBJ, stack=[0x40370000, 0x40380000]))
    for flags in (0, 0x40000000, 0xFFFFFFFF):
        vectors.append(run(0x006573D4, 327, fe_constructor_regions(OBJ, {0x30: flags}), fe_constructor_stubs(), ecx=OBJ, stack=[0x1234, 0x5678]))
    # 0x0065751C.
    vectors.append(run(0x0065751C, 31, [fe_globals()], []))
    vectors.append(run(0x0065751C, 31, [fe_globals(tuning=(5.0, 6.0, 7.0))], []))
    # 0x0065753C: a failed allocation goes on with the null archive.
    for new in (ARCH, 0):
        for tex in (0x40520000, 0):
            models = [0x40340001, 0x40340002, 0x40340003, 0x40340004, 0x40340005, 0x40340006, 0x40340007, 0x40340008, 0x40340009]
            motions = [0x40350001, 0x40350002]
            stubs = archive_stubs(models=models, motions=motions, new=new, tex_archive=tex)
            vectors.append(run(0x0065753C, 335, [fe_globals(0x11111111, 0x22222222)], stubs, new=[new], models=models, motions=motions, tex_archive=[tex]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The switch driven beam doors.

def switch_vtable():
    """The beam door vtable (slots 5, 9, 12 and 17 are read)."""
    return VT_B, image(VT_B, 0x50)


def switch_object(cells=None, base=OBJ):
    """A beam door object image."""
    values = {0x00: VT_B, 0x30: 0x00001000, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234ABCD, 0x84: 3, 0x88: 2, 0xC8: 0x100, 0xD0: 0, 0xD4: 2}
    values.update(cells or {})
    return base, blob(0x100, values)


def switch_globals(cells=None):
    """The globals 0x00A8F770..0x00A8F7A4 (lamp material, panel materials, textures, archive, texture indices, last frame, model player)."""
    values = {0x00: 0x7001, 0x04: 0x7002, 0x08: 0x7003, 0x0C: 0x7004, 0x10: 0x7005, 0x14: 0x40500000, 0x18: ARCH, 0x1C: 5, 0x20: 6, 0x24: 7, 0x28: 8, 0x2C: 0,
              0x30: PLAYER}
    values.update(cells or {})
    return 0xA8F770, blob(0x34, values)


def switch_constructor_regions(base=OBJ, cells=None, parent=0x40370000):
    """The object, vtable, type name, collider table and parent global the constructor and the factory read."""
    return [switch_object(cells, base), switch_vtable(), (0x9C7C3C, image(0x9C7C3C, 0x30)), (0xACA350, dword(parent))]


def switch_constructor_stubs():
    """The callees of the constructor (the spawn virtual is 0x007BA33C, the setup virtual 0x0061C84C)."""
    return [base_ctor(0x00619DF0), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4), Stub(0x007B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]),
            Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)), Stub(0x0061C84C, regs=("ecx",))]


def destroy_stubs():
    """The callees of the destructors."""
    return [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00619B10, regs=("ecx",)), Stub(0x005C2F74, args=1)]


def draw_vector(check=1, flags=0, count=2, base=0x100, large_blue=5, large_red=6, small_blue=7, small_red=8, frame=0x1000, last=0x1000, player=True, switches=(1, 0, 1, 0),
                models=(0x40340001, 0x40340002), lamp=0x7001):
    """One run of the 0x00657788 draw."""
    cells = {0xC8: base, 0xD0: flags, 0xD4: count}
    globals_ = {0x00: lamp, 0x1C: large_blue, 0x20: large_red, 0x24: small_blue, 0x28: small_red, 0x2C: last, 0x30: PLAYER if player else 0}
    regions = [switch_object(cells), switch_vtable(), switch_globals(globals_), (0xA9C4EC, dword(frame))] + player_regions()
    stubs = draw_stubs(models, [check], switches) + player_stubs() + [Stub(0x0061CDB0)]
    return run(0x00657788, 474, regions, stubs, ecx=OBJ, check=[check], flags=list(switches), models=list(models))


def switch_vectors():
    """The destructors, the update, the draw, the setup helpers, the resource routines, the factory, the constructor, the open flag refresh and the loader."""
    vectors = []
    # 0x0065768C with the real 0x006576B0.
    for flags in (0, 1, 2, 3, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE):
        vectors.append(run(0x0065768C, 33, [switch_object({0x00: 0x12345678})], destroy_stubs(), ecx=OBJ, stack=[flags]))
    for first in (0x12345678, VT_B):
        vectors.append(run(0x006576B0, 102, [switch_object({0x00: first})], destroy_stubs(), ecx=OBJ))
    # 0x00657718: the override global and the real 0x00657B20.
    refresh = lambda: [Stub(0x00816EEC, args=1, ret=[1, 1, 1, 1]), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8),
                       Stub(0x008056B0, args=5, deref=[(0, 12)])]
    for override in (0, 1, 0x80000000, 0xFFFFFFFF):
        for flags, count in ((0, 2), (1, 2), (3, 0), (0xFFFFFFFF, 1), (0xFFFFFFFE, 4)):
            regions = [switch_object({0xD0: flags, 0xD4: count, 0x60: 0x4321BEEF}), switch_vtable(), (0xA8EBA4, dword(override))]
            vectors.append(run(0x00657718, 111, regions, refresh(), ecx=OBJ, flags=[1, 1, 1, 1]))
    # 0x00657788: the draw check, the lamp texture, the per switch textures, the frame refresh and the player.
    for check in (0, 1, 2, 0xFFFFFFFF, 0x100):
        vectors.append(draw_vector(check=check))
    for flags in (0, 1, 2, 3, 0xFFFFFFFF):
        for large_blue, large_red in ((5, 6), (0xFFFFFFFF, 6), (5, 0xFFFFFFFF), (0xFFFFFFFF, 0xFFFFFFFF), (0x12345, 0x7FFFF), (0x80000000, 0x7FFFFFFF), (0, 0)):
            vectors.append(draw_vector(flags=flags, large_blue=large_blue, large_red=large_red))
    for frame, last, player in ((0x1000, 0x1000, True), (0x1000, 0x1001, True), (0x1000, 0x1001, False), (0, 0xFFFFFFFF, True), (0xFFFFFFFF, 0, False), (0x80000000, 0x80000000, True)):
        vectors.append(draw_vector(frame=frame, last=last, player=player))
    for count in (0, 1, 2, 3, 4, 5, 6, 0xFFFFFFFF):
        for switches in ((1, 0, 1, 0, 1, 0), (0, 0, 0, 0, 0, 0), (1, 1, 1, 1, 1, 1), (0x101, 0x100, 2, 0xFFFFFF01, 1, 0)):
            if count == 0xFFFFFFFF and switches != (1, 0, 1, 0, 1, 0):
                continue
            vectors.append(draw_vector(count=count, switches=switches, flags=count & 1))
    for small_blue, small_red in ((0xFFFFFFFF, 8), (7, 0xFFFFFFFF), (0x12345, 0x6789A), (0x80000000, 0), (0xFFFF, 0xFFFF)):
        for count in (2, 3):
            vectors.append(draw_vector(small_blue=small_blue, small_red=small_red, count=count))
    for base in (0, 0xFFFF, 0x10000, 0xFFFFFFFF, 0x7FFF0003):
        vectors.append(draw_vector(base=base, count=3))
    # 0x00657964 with the real 0x006579A4, and 0x006579A4 itself.
    for raw in (0, 1, 2, 3, 4, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFC):
        for base in (0x100, 0xFFFFFFFF):
            regions = [switch_object({0x88: raw, 0xC8: base, 0xD4: 0x1234}), switch_vtable()]
            vectors.append(run(0x00657964, 64, regions, [Stub(0x0061C84C, regs=("ecx",)), Stub(0x0061CDB0, args=3)], ecx=OBJ))
        vectors.append(run(0x006579A4, 33, [switch_object({0x88: raw, 0xD4: 0x1234})], [], ecx=OBJ))
    # 0x006579C8.
    for player in (PLAYER, 0):
        for archive in (ARCH, 0):
            regions = [switch_globals({0x18: archive, 0x30: player})] + player_regions()
            vectors.append(run(0x006579C8, 58, regions, [Stub(0x004066A8, regs=("ecx",), args=1, pop=4)] + player_stubs()))
    # 0x00657A04 (the real constructor) and 0x00657A80.
    for allocation in (NEW, 0):
        for spawn in (0x40380000, 0, 0xFFFFFFFF):
            stubs = [Stub(0x005CABA4, args=1, ret=allocation)] + switch_constructor_stubs()
            vectors.append(run(0x00657A04, 123, switch_constructor_regions(NEW), stubs, stack=[spawn], allocation=[allocation]))
    for raw in (0, 1, 3, 4, 5, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF):
        vectors.append(run(0x00657A80, 157, switch_constructor_regions(OBJ, {0x88: raw, 0x00: 0x12345678}), switch_constructor_stubs(), ecx=OBJ, stack=[0x40370000, 0x40380000]))
    # 0x00657B20: the open flag from the watched switches.
    for count in (0, 1, 2, 3, 4, 5, 0xFFFFFFFF, 0x80000000):
        for results in ((1, 1, 1, 1, 1), (1, 1, 0, 1, 1), (0, 1, 1, 1, 1), (1, 1, 1, 1, 0), (0x101, 0x201, 1, 0xFFFFFF01, 1), (0x100, 1, 1, 1, 1), (2, 1, 1, 1, 1)):
            if count in (0xFFFFFFFF, 0x80000000) and results != (1, 1, 1, 1, 1):
                continue
            for flags in (0, 0xFFFFFFFF):
                stubs = [Stub(0x00816EEC, args=1, ret=list(results)), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8)]
                vectors.append(run(0x00657B20, 138, [switch_object({0xD4: count, 0xD0: flags})], stubs, ecx=OBJ, flags=list(results)))
    for base in (0, 0xFFFE, 0xFFFFFFFF):
        stubs = [Stub(0x00816EEC, args=1, ret=[1, 1, 1]), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8)]
        vectors.append(run(0x00657B20, 138, [switch_object({0xD4: 3, 0xC8: base})], stubs, ecx=OBJ, flags=[1]))
    # 0x00657BAC.
    vectors.extend(switch_loader_vectors())
    return vectors


def model_chain():
    """The model structure the loader walks (the second archive model, then four levels of child pointers and the lamp chain)."""
    first, second, third, fourth, lamp = 0x40440000, 0x40450000, 0x40460000, 0x40470000, 0x40480000
    return [(MODEL, blob(0x40, {0x2C: first})), (first, blob(0x40, {0x04: 0x8001, 0x2C: second, 0x30: lamp})), (second, blob(0x40, {0x04: 0x8002, 0x2C: third})),
            (third, blob(0x40, {0x04: 0x8003, 0x2C: fourth})), (fourth, blob(0x10, {0x04: 0x8004})), (lamp, blob(0x10, {0x04: 0x8005}))]


def switch_loader_vectors():
    """The beam door resource loader with every outcome of the allocation and of the third texture lookup."""
    vectors = []
    textures = [0x40490000]
    for new in (ARCH, 0):
        for find in ((1, 2, 3, 4), (0xFFFFFFFF, 0xFFFFFFFF, 0xFFFFFFFF, 0xFFFFFFFF), (0, 0, 0xFFFFFFFF, 7), (9, 8, 0, 0xFFFFFFFF), (0xFFFFFFFF, 0xFFFFFFFF, 5, 6)):
            stubs = archive_stubs(models=[MODEL], textures=textures, new=new, find=find, player=0x404A0000)
            regions = [switch_globals({0x2C: 0x1234, 0x30: 0x5678}), (0x937ADC, image(0x937ADC, 0x60))] + model_chain()
            vectors.append(run(0x00657BAC, 418, regions, stubs, new=[new], models=[MODEL], textures=textures, find=list(find), player=[0x404A0000]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The beam door panels.

def panel_vtable():
    """The panel vtable (slots 9 and 12 are read)."""
    return VT_C, image(VT_C, 0x40)


def panel_object(cells=None, base=OBJ):
    """A beam door panel image."""
    values = {0x00: VT_C, 0x30: 0x00001000, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.25, 0x60: 0x1234ABCD, 0xB4: 0.0, 0xB8: 1.0, 0xBC: MOTION, 0xC0: 100.0, 0xC4: 30.0, 0xD0: 1,
              0xD4: 2, 0xD8: 0, 0xDC: CHILD}
    values.update(cells or {})
    return base, blob(0x100, values)


def panel_regions(cells=None, count=100, child_word=0x1234, word_high=False):
    """The panel, its vtable, the motion record (the frame count at +4), the child and the float tables."""
    return [panel_object(cells), panel_vtable(), (MOTION, blob(0x20, {0x04: count})), (CHILD, blob(0x20, {0x08: ("h", child_word)})), (0x937B50, image(0x937B50, 0x50))]


def update_stubs():
    """The callees of the panel update (the refresh virtual is 0x00658410)."""
    return [Stub(0x00658410, regs=("ecx",)), Stub(0x007B52C4, regs=("ecx",), args=2, pop=8), Stub(0x007B52EC, regs=("ecx",), args=2, pop=8),
            Stub(0x008144B0, args=5, deref=[(2, 12)]), Stub(0x008056B0, args=5, deref=[(0, 12)]), Stub(0x00830CD8, regs=("ecx",)),
            Stub(0x008316B4, regs=("ecx", "edx"), deref=[("edx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
            Stub(0x00830AA0, regs=("ecx", "edx"), args=1, pop=4, deref=[("edx", 12)], fills=[(0, b"".join(dword(v) for v in bits((1.5, -2.25, 7.5))))]),
            Stub(0x0050B7A4, args=3, deref=[(0, 12)])]


def update_vector(frame, speed, count=100, flags=1, counter=0, child=CHILD):
    """One run of the 0x00657E00 update."""
    cells = {0xB4: frame, 0xB8: speed, 0xD0: flags, 0xD8: counter, 0xDC: child}
    return run(0x00657E00, 595, panel_regions(cells, count), update_stubs(), ecx=OBJ, floats=True, transformed=bits((1.5, -2.25, 7.5)) * 2)


def panel_vectors():
    """The destructors, the update, the draw and the event handler."""
    vectors = []
    # 0x00657D50 with the real 0x00657D74.
    for flags in (0, 1, 2, 3, 0x80000000, 0xFFFFFFFF):
        vectors.append(run(0x00657D50, 33, panel_regions({0x00: 0x12345678}), destroy_stubs(), ecx=OBJ, stack=[flags]))
    for child, word in ((CHILD, 0x1234), (CHILD, 0xFFFF), (CHILD, 0), (0, 0x1234)):
        vectors.append(run(0x00657D74, 138, panel_regions({0xDC: child, 0x00: 0x12345678}, child_word=word), destroy_stubs(), ecx=OBJ))
    # 0x00657E00: without the flag; early, closing and final frames of a 100 frame motion (the last frame is 99, the closing stretch starts at 29).
    for flags in (0, 2, 0xFFFFFFFE):
        vectors.append(update_vector(10.0, 1.0, flags=flags))
    for frame, speed in ((0.0, 1.0), (10.0, 1.0), (27.5, 1.0), (28.0, 1.0), (-5.0, 1.0), (0.0, 0.0), (-100.0, -1.0), (50.0, -40.0)):
        vectors.append(update_vector(frame, speed))
    for frame, speed in ((28.5, 1.0), (29.0, 1.0), (50.0, 0.5), (97.5, 1.0), (97.999, 1.0), (98.0, 0.5), (98.99999, 0.000005), (90.0, 0.0), (30.0, 1e-30)):
        vectors.append(update_vector(frame, speed))
        vectors.append(update_vector(frame, speed, child=0))
    for frame, speed in ((98.0, 1.0), (98.5, 1.0), (99.0, 0.5), (1e30, 1.0), (float("inf"), 1.0), (50.0, float("inf")), (99.0, 0.0), (99.0, 1e-30), (100.0, 0.0)):
        vectors.append(update_vector(frame, speed))
    for frame, speed in ((NAN, 1.0), (1.0, NAN), (float("inf"), float("-inf")), (float("-inf"), 1.0), (-1e30, -1e30), (3e38, 3e38)):
        vectors.append(update_vector(frame, speed))
        vectors.append(update_vector(frame, speed, child=0))
    # Other motion lengths: the unsigned conversion of the last frame (count - 1).
    for count, frame, speed in ((1, -50.0, 1.0), (1, -71.0, 0.5), (1, 0.0, 1.0), (1, -1.0, 1.0), (0, 1e9, 1.0), (0, 4294967225.0, 1.0), (0, 4294967296.0, 1.0),
                                (0, 4294967200.0, 100.0), (0x80000000, 1e9, 1.0), (0x80000000, 2147483647.0, 1.0), (0x80000001, 2147483000.0, 1.0),
                                (0x80000001, 2147483648.0, 0.0), (0xFFFFFFFF, 4294967000.0, 1.0), (2, -69.0, 1.0), (2, 0.5, 0.25), (71, 0.5, 0.25),
                                (71, 0.0, 1.0), (0x7FFFFFFF, 2147483000.0, 1.0)):
        vectors.append(update_vector(frame, speed, count=count))
    # The counter gate of the sparks (the early frame always passes the end tests).
    for counter in (29, 0, 28, 59, 0xFFFFFFFF, 0xFFFFFFE1, 0x7FFFFFFF, 0x80000000, 1, 58, 0xFFFFFFE2):
        vectors.append(update_vector(0.0, 1.0, counter=counter))
    for frame, counter in ((98.0, 29), (98.0, 0xFFFFFFFF), (float("-inf"), 29), (98.5, 29)):
        vectors.append(update_vector(frame, 1.0, counter=counter))
    # 0x00658054.
    for check in (1, 0, 2, 0xFFFFFFFF, 0x100):
        for flags in (0, 1):
            vectors.append(panel_draw_vector(check=check, flags=flags))
    for count in (0, 1, 2, 3, 4, 5, 6, 0xFFFFFFFF, 0x80000000):
        vectors.append(panel_draw_vector(count=count))
    for frame in (0.0, 12.5, NAN, 1e30):
        vectors.append(panel_draw_vector(flags=1, frame=frame))
    # 0x00658148.
    for word in (1, 0, 2, 0xFFFF, 0x10001, 0x8001, 0xFFFE):
        for skip in (0, 1, 0x80000000, 0xFFFFFFFF):
            vectors.append(event_vector(word, skip))
    vectors.append(event_vector(None, 0))
    vectors.append(event_vector(None, 1))
    for count in (1, 0, 0x80000000, 0x80000001, 0xFFFFFFFF, 100, 2, 0x7FFFFFFF):
        vectors.append(event_vector(1, 0, count=count))
        vectors.append(event_vector(1, 0, count=count, child=0))
    for flags in (0, 0x10, 0xFFFFFFFF):
        vectors.append(event_vector(1, 0, flags=flags))
    return vectors


def panel_draw_vector(check=1, flags=0, count=2, frame=12.5):
    """One run of the 0x00658054 draw (the draw check is the virtual 0x00658578)."""
    models = [0x40340001, 0x40340002, 0x40340003, 0x40340004, 0x40340005, 0x40340006]
    cells = {0xD0: flags, 0xD4: count, 0xB4: frame, 0xBC: MOTION, 0xC0: 100.0, 0xC4: 30.0}
    regions = [panel_object(cells), panel_vtable(), (0xA8F7B8, blob(8, {0: 0x40500000, 4: ARCH}))]
    return run(0x00658054, 244, regions, draw_stubs(models, [check], check_address=0x00658578), ecx=OBJ, check=[check], models=models)


def event_vector(word, skip, count=100, child=CHILD, flags=0):
    """One run of the 0x00658148 event handler (word None passes a null record)."""
    regions = [panel_object({0xD0: flags, 0xDC: child}), (MOTION, blob(0x20, {0x04: count})), (CHILD, blob(0x20, {0x08: ("h", 0x1234)})), (0x937B50, image(0x937B50, 0x50))]
    record = 0
    if word is not None:
        record = RECORD
        regions.append((RECORD, blob(8, {0: ("h", word)})))
    stubs = [Stub(0x007B52C4, regs=("ecx",), args=2, pop=8)]
    return run(0x00658148, 137, regions, stubs, ecx=OBJ, stack=[record, skip], floats=True)
