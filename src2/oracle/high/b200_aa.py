"""Batch 200, tag aa: 0x00636344..0x006372D4, the sensor panels (bm_fs_obj_o_sensor01, bm_fs_obj_sensor) and the dokanban sign."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
A_VT, B_VT, C_VT = 0xB2C6E0, 0xB2C800, 0xB2C920
ARCH = 0x40500000
LIST_MODEL = 0x40510000
LIST_MOTION = 0x40520000
MOTION = 0x40530000
TABLE = 0x40540000
NODES = 0x40600000
GLOBALS = 0xA8F0C0
PARENT = 0xACA350
SWITCH_ID = 0xA9C4F4
SWITCH_AREA = 0xAAFCA0
IMAGE = {}
INF = float("inf")
NAN = float("nan")


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value): int (dword), ("h", int), ("b", int), ("f", float) or bytes."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            image[offset] = value[1] & 0xFF
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def f(offset, value):
    """A float field."""
    return offset, ("f", value)


def h(offset, value):
    """A word field."""
    return offset, ("h", value)


def image_bytes(address, length):
    """Bytes of the original image."""
    return bytes(IMAGE["read"](address, length))


def object_image(vtable_address, fields, size=0x100):
    """An object image with the common fields every sensor function reads."""
    base = [(0, vtable_address), (4, 0x11223344), h(8, 0x1230), h(0x1C, 0x4321), (0x24, 0x40A00000), (0x34, NODES), f(0x38, 1.5),
            f(0x3C, 3.5), f(0x40, -3.0), f(0x54, 20.0), (0x60, 0x2000), f(0x68, 30.0), (0x88, 7), (0x8C, 1), (0xC0, 0x43C80000), (0xC4, 0x77),
            h(0xC8, 0x9ABC), (0xD4, 0), (0xE8, 5), (0xEC, 1), (0xF0, 0x20), (0xF4, 0)]
    return OBJ, build(0x100, base + list(fields))


def a_object(*fields, vtable=A_VT):
    """A sensor01 object image (0xF8 bytes)."""
    return object_image(vtable, [f(0xF0, 2.0), (0xF4, 1)] + list(fields), 0xF8)


def b_object(*fields, vtable=B_VT):
    """A sensor object image (0xF4 bytes)."""
    return object_image(vtable, list(fields), 0xF4)


def nodes_region():
    """The model node tree: nine nodes, 0x100 bytes apart, chained as the draws walk them."""
    data = bytearray(0x900)
    for k in range(9):
        node = build(0x40, [(4, 0x40700000 + k), f(8, 1.0 + k), f(0xC, 0.5 + 2 * k), f(0x10, -1.25 - k)], 0x60)
        data[0x100 * k:0x100 * k + 0x40] = node
    links = {0: ("child", 1), 1: ("sibling", 2), 2: ("sibling", 3), 3: ("sibling", 4), 4: ("child", 5), 5: ("sibling", 6), 6: ("sibling", 7),
             7: ("sibling", 8)}
    for k, (kind, target) in links.items():
        struct.pack_into("<I", data, 0x100 * k + (0x2C if kind == "child" else 0x30), NODES + 0x100 * target)
    return NODES, bytes(data)


def globals_region(**cells):
    """The bss globals around 0x00A8F0C0; cells are named by their hex address."""
    image = bytearray(fill(0x80, 0x6B))
    for name, value in cells.items():
        struct.pack_into("<I", image, int(name[1:], 16) - GLOBALS, value & 0xFFFFFFFF)
    return GLOBALS, bytes(image)


def a_globals(step=0.2666667, table=TABLE, archive=ARCH, overlay=1, **more):
    """The sensor01 globals."""
    return globals_region(a0A8F0E4=bits(step), a0A8F0E8=table, a0A8F0EC=archive, a0A8F0F0=overlay, a0A8F0F4=0x111, a0A8F0F8=0x222,
                          a0A8F0FC=0x333, a0A8F0D4=0x44, a0A8F0D8=0x55, a0A8F0DC=0x66, **more)


def tables_region(words=None):
    """The texture table: sixteen words."""
    words = words or [0x40800000 + 0x10 * k for k in range(16)]
    return TABLE, b"".join(dword(w) for w in words)


def archive_regions(frames=31):
    """The model archive: model list at +0x42C, motion list at +0x430."""
    archive = build(0x440, [(0x42C, LIST_MODEL), (0x430, LIST_MOTION)], 0x3C)
    models = build(0x20, [(8, NODES), (0xC, 0x40810000)], 0x3D)
    motions = build(0x20, [(4, MOTION)], 0x3E)
    motion = build(0x20, [(4, frames)], 0x3F)
    return [(ARCH, archive), (LIST_MODEL, models), (LIST_MOTION, motions), (MOTION, motion)]


def switch_regions(identifier=0xA1B2C3D4, area=0xE5F60789):
    """The switch id and area globals the update's record reads."""
    return [(SWITCH_ID, dword(identifier)), (SWITCH_AREA, dword(area))]


def vtable_regions():
    """The three vtables, as the image holds them."""
    return [(A_VT, image_bytes(A_VT, 0x70)), (B_VT, image_bytes(B_VT, 0x70)), (C_VT, image_bytes(C_VT, 0x70))]


def type_regions():
    """The type name globals."""
    return [(a, image_bytes(a, 4)) for a in (0x9C64A8, 0x9C64C4, 0x9C64E0)]


def stub_list(returns):
    """Every callee outside the range; returns maps an address to its successive eax values."""
    def r(ident):
        return returns.get(ident, [0])
    return [
        Stub(0x00807AC0, ret=r(0x00807AC0)), Stub(0x008144B0, args=5), Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x00629784, regs=("ecx",)), Stub(0x00636218, regs=("ecx",), ret=r(0x00636218)), Stub(0x00629814, regs=("ecx",)),
        Stub(0x00629950, regs=("ecx",), args=2, pop=8, ret=r(0x00629950)), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
        Stub(0x006361C8, regs=("ecx",)), Stub(0x00636310, regs=("ecx",), args=1, pop=4), Stub(0x006131F4, regs=("ecx",)),
        Stub(0x006132E4, regs=("ecx",), args=1, pop=4), Stub(0x0062974C, regs=("ecx",)), Stub(0x005C2F74, args=1),
        Stub(0x005CABA4, args=1, ret=r(0x005CABA4)), Stub(0x0082D7B0), Stub(0x0082DA80),
        Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)),
        Stub(0x008321D8, args=1), Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x00830B74, regs=("ecx",), args=3, pop=12),
        Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1), Stub(0x004066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x008581C5, args=1, ret=r(0x008581C5)), Stub(0x005B7A84, regs=("ecx",), args=5, pop=0x14),
        Stub(0x008009DC, args=1, ret=r(0x008009DC)),
    ]


def run(entry, size, obj, ecx=OBJ, stack=(), globals_=None, extra_regions=(), mode=(0,), check=(1,), ready=(0,), allocation=(OBJ,),
        textures=(0x40900001,), with_nodes=False, with_tables=True, with_switch=True):
    """One vector: every region the ports can touch plus the replayed callee values."""
    regions = [obj, globals_ or a_globals()] + vtable_regions() + type_regions() + [(PARENT, dword(0x77665544))]
    if with_switch:
        regions += switch_regions()
    if with_tables:
        regions.append(tables_region())
    regions += list(extra_regions)
    if with_nodes:
        regions.append(nodes_region())
        regions.append((0x40700000, build(0x40, [(0x14, 0x4DA)], 0x66)))
    returns = {0x00807AC0: list(mode), 0x00629950: list(check), 0x00636218: list(ready), 0x005CABA4: list(allocation),
               0x008581C5: list(allocation), 0x008009DC: list(textures)}
    extra = {"mode": list(mode), "check": list(check), "ready": list(ready), "allocation": list(allocation), "textures": list(textures)}
    return scenario(read=IMAGE["read"], entry=entry, size=size, regions=regions, stubs=stub_list(returns), ecx=ecx, stack=stack,
                    registers=dict(FPU), **extra)


# ---------------------------------------------------------------------------------------------------------- shared update and sounds

MODES = list(range(0, 0x12)) + [0xFFFFFFFF, 0x80000000]


def common_vectors():
    """The update (both vtables), the two sound helpers."""
    vectors = []
    for mode in MODES:
        vectors.append(run(0x006363F8, 94, a_object(), mode=(mode,)))
        vectors.append(run(0x00636458, 94, a_object(), mode=(mode,)))
    for vt, make in ((A_VT, a_object), (B_VT, b_object)):
        for toggle in (0, 1, 2, 0xFFFFFFFF):
            for ready in (0, 1, 2):
                if toggle != 0 and ready:
                    continue
                for mode in (2, 3, 5, 6, 7, 8, 10, 11, 0x10) if vt == A_VT else (4, 9):
                    vectors.append(run(0x00636344, 178, make((0xD4, toggle), vtable=vt), mode=(mode,), ready=(ready,)))
    # The tail: one hundred plus the float at +0x54 against the float at +0x3C.
    for reach, limit in ((20.0, 120.0), (20.0, 120.5), (20.0, 119.5), (-100.0, 0.0), (-100.0, 0.5), (NAN, 1.0), (1.0, NAN), (INF, 1e30),
                         (-INF, -1e30), (0.0, 100.0), (1e30, 1e30)):
        for word in (0, 0xFFFE, 1, 0x8000):
            vectors.append(run(0x00636344, 178, a_object(f(0x54, reach), f(0x3C, limit), h(8, word)), mode=(4,), ready=(0,)))
    for ident, area in ((0, 0), (0xFFFF, 0xFF), (0x12345678, 0x80)):
        vectors.append(run(0x00636344, 178, a_object((0xD4, 0), h(0x1C, 0xFFFF), h(0xC8, 0x8000)), mode=(6,), ready=(1,), with_switch=False,
                           extra_regions=switch_regions(ident, area)))
    return vectors


# ---------------------------------------------------------------------------------------------------------- sensor01 (vtable 0xB2C6E0)

def a_helper_vectors():
    """The globals setups, destructors, ramp and steps, draw, release and loader of sensor01."""
    vectors = []
    vectors.append(run(0x006364B8, 31, a_object()))
    vectors.append(run(0x00636AD8, 11, a_object()))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x006364D8, 33, a_object(), stack=[flags]))
    vectors.append(run(0x006364FC, 77, a_object(vtable=0xDEADBEEF)))
    # The raising step: the integer at +0xEC, the delay at +0xE8, then the ramp.
    for counter in (0, 1, 0x7FFFFAE1, 0x7FFFFAE2, 0xFFFFFAE2, 0xFFFFF000, 0x80000000, 0xFFFFFFFF):
        for delay in (0, 1, 2, 0xFFFFFFFF, 0x78, 0x7FFFFFFF, 0x80000000):
            if delay not in (0, 1, 0xFFFFFFFF) and counter not in (0, 0x7FFFFAE2):
                continue
            vectors.append(run(0x0063654C, 105, a_object((0xEC, counter), (0xE8, delay), f(0x3C, 3.5), (0xF4, 1), f(0xF0, 3.9))))
    for flags in (0, 1):
        for value in (0.0, 3.9, 4.5):
            vectors.append(run(0x0063654C, 105, a_object((0xE8, 0), f(0x3C, -7.25), f(0xF0, value), (0xF4, flags))))
    vectors.append(run(0x0063654C, 105, a_object((0xE8, 0), f(0x3C, NAN))))
    vectors.append(run(0x0063654C, 105, a_object((0xE8, 0), f(0x3C, 16777216.0))))
    # The lowering step.
    for counter in (0, 1, 0xFFFFFD71, 0x7FFFFFFF, 0x7FFFFD71, 0x80000000, 0xFFFFFFFF):
        for flags in (0, 1):
            vectors.append(run(0x0063662C, 23, a_object((0xEC, counter), (0xF4, flags), f(0xF0, 1.0))))
    for value in (0.0, 0.1, 0.3):
        vectors.append(run(0x0063662C, 23, a_object(f(0xF0, value), (0xF4, 0))))
    return vectors


def a_ramp_vectors():
    """The fade ramp of sensor01, by flag, value and step."""
    vectors = []
    # The fade ramp, by flag, value and step.
    for flags in (0, 1, 2, 3, 0xFFFFFFFF):
        for value in (0.0, 0.1, 0.25, 3.9, 4.0, 4.5, -1.0, 100.0, NAN, INF, -INF):
            for step in (0.2666667, 0.0, 1.0, -1.0, 5.0):
                if step not in (0.2666667, 1.0) and value not in (0.0, 3.9, 4.5, NAN):
                    continue
                vectors.append(run(0x006365B8, 114, a_object(f(0xF0, value), (0xF4, flags)), globals_=a_globals(step=step)))
    return vectors


def a_draw_vectors():
    """The draw of sensor01."""
    vectors = []
    for check in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(run(0x00636644, 579, a_object(), check=(check,), with_nodes=True))
    for delay in (0, 29, 30, 31, 59, 60, 61, 89, 90, 91, 0x78, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        for overlay in (0, 1):
            if overlay and delay not in (0, 30, 60, 0xFFFFFFFF):
                continue
            vectors.append(run(0x00636644, 579, a_object((0xE8, delay), (0x8C, overlay)), globals_=a_globals(overlay=overlay),
                               with_nodes=True))
    for swing in (0.0, 2.0, -2.0, 0.1, 1e10, NAN, INF, -0.0):
        vectors.append(run(0x00636644, 579, a_object(f(0xF0, swing), (0xEC, 0x3456), (0x60, 0x7000)), with_nodes=True))
    for index in (0, 1, 2, 3):
        vectors.append(run(0x00636644, 579, a_object((0x8C, index)), globals_=a_globals(overlay=index & 3), with_nodes=True))
    return vectors


def a_load_vectors():
    """The release, factory, constructor and loader of sensor01."""
    vectors = []
    for table in (0, TABLE):
        for archive in (0, ARCH):
            vectors.append(run(0x00636888, 101, a_object(), globals_=a_globals(table=table, archive=archive)))
    # The loader.
    vectors.append(run(0x00636AE4, 259, a_object(), globals_=a_globals(table=0x11112222, archive=0x33334444, overlay=9),
                       extra_regions=archive_regions(), allocation=(ARCH, TABLE), textures=(0x40900001, 0x40900002, 0x40900003)))
    vectors.append(run(0x00636AE4, 259, a_object(), globals_=a_globals(table=0, archive=0), extra_regions=archive_regions(),
                       allocation=(ARCH, TABLE), textures=(0, 0xFFFFFFFF, 0x80000000)))
    # The constructor.
    for frames in (31, 1, 0, 0xFFFFFFFF, 0x80000000, 0x80000001, 0x7FFFFFFF, 60):
        vectors.append(run(0x0063696C, 361, a_object((0x88, 3), (0x8C, 1), vtable=0xDEADBEEF), stack=[0x40800001, 0x40900002],
                           extra_regions=archive_regions(frames), with_nodes=True))
    for ident, index, reach in ((0xFFFFFFFF, 0xFFFFFFFF, 30.0), (5, 0, -50.0), (0, 2, -60.0), (0x80000000, 7, -49.5), (3, 0x7FFFFFFF, NAN),
                                (-1 & 0xFFFFFFFF, 1, INF), (1, 0xFFFFFFFE, -INF), (2, 1, 0.0)):
        vectors.append(run(0x0063696C, 361, a_object((0x88, ident), (0x8C, index), f(0x68, reach)), stack=[0x40800001, 0x40900002],
                           extra_regions=archive_regions(), with_nodes=True))
    # The factory.
    for allocation in (OBJ, 0):
        vectors.append(run(0x006368F0, 127, a_object(), stack=[0x40900099], extra_regions=archive_regions(), allocation=(allocation,),
                           with_nodes=True))
    return vectors


# ---------------------------------------------------------------------------------------------------------- sensor (vtable 0xB2C800)

B_TABLE = 0x40560000
B_ARCHIVE_ARCH = ARCH


def b_globals(table=B_TABLE, archive=ARCH):
    """The sensor globals."""
    return globals_region(a0A8F104=table, a0A8F108=archive, a0A8F10C=0x11, a0A8F110=0x22)


def b_run(entry, size, obj, globals_=None, **kw):
    """A sensor vector with its own texture table."""
    extra = list(kw.pop("extra_regions", ())) + [(B_TABLE, b"".join(dword(w) for w in (0x40880000, 0x40880004, 0x40880008, 0x4088000C)))]
    return run(entry, size, obj, globals_=globals_ or b_globals(), extra_regions=extra, **kw)


def b_vectors():
    """The destructors, steps, draw, release, loader, constructor and factory of sensor."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(b_run(0x00636BE8, 33, b_object(), stack=[flags]))
    vectors.append(b_run(0x00636C0C, 77, b_object(vtable=0xDEADBEEF)))
    # The lowering step by timer.
    for timer in (0xFFFFFFFF, 0xFFFFFFFE, 0x80000000, 0, 1, 2, 29, 30, 31, 60, 61, 89, 90, 91, 0x7FFFFFFF, 0x5B, 0x1E, 0x3C, 0x5A):
        vectors.append(b_run(0x00636C5C, 156, b_object((0xF0, timer), f(0x3C, 3.5), (0x60, 0x2000), (0xE8, 0xFFFFFF00), (0xEC, 9))))
    for value in (0.0, -1.0, NAN, 16777216.0, INF):
        vectors.append(b_run(0x00636C5C, 156, b_object((0xF0, 0), f(0x3C, value), (0x60, 0xFFFFFFF0))))
    for angle, counter in ((0, 0), (0xFFFFFFFF, 0xFFFFFFFF), (0x7FFFFFFF, 0x80000000), (0x1234, 0x5678)):
        vectors.append(b_run(0x00636CF8, 30, b_object((0x60, angle), (0xE8, counter))))
    # The draw.
    for check in (0, 1, 2, 0xFFFFFFFF):
        vectors.append(b_run(0x00636D18, 353, b_object(), check=(check,), with_nodes=True))
    for stage in (0, 1, 2, 3, 4, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
        vectors.append(b_run(0x00636D18, 353, b_object((0xEC, stage), (0xE8, 0x1357), (0x60, 0x2468)), with_nodes=True))
    # The release.
    for table in (0, B_TABLE):
        for archive in (0, ARCH):
            vectors.append(b_run(0x00636E7C, 73, b_object(), globals_=b_globals(table=table, archive=archive)))
    # The constructor.
    for ident, reach in ((7, 30.0), (0xFFFFFFFF, -50.0), (0, -60.0), (0x80000000, -49.5), (1, NAN), (2, INF), (3, -INF), (4, 0.0)):
        vectors.append(b_run(0x00636F44, 273, b_object((0x88, ident), f(0x68, reach), vtable=0xDEADBEEF), stack=[0x40800001, 0x40900002],
                             extra_regions=archive_regions(), with_nodes=True))
    # The factory.
    for allocation in (OBJ, 0):
        vectors.append(b_run(0x00636EC8, 127, b_object(), stack=[0x40900099], extra_regions=archive_regions(), allocation=(allocation,), with_nodes=True))
    # The loader.
    vectors.append(b_run(0x00637058, 192, b_object(), globals_=b_globals(table=0x11112222, archive=0x33334444),
                         extra_regions=archive_regions(), allocation=(ARCH, TABLE), textures=(0x40900001,)))
    vectors.append(b_run(0x00637058, 192, b_object(), globals_=b_globals(table=0, archive=0),
                         extra_regions=archive_regions(), allocation=(ARCH, TABLE), textures=(0,)))
    return vectors


# ---------------------------------------------------------------------------------------------------------- dokanban (vtable 0xB2C920)

def c_globals(archive=ARCH):
    """The dokanban globals."""
    return globals_region(a0A8F114=archive, a0A8F10C=0x11, a0A8F110=0x22)


def c_object(*fields, vtable=C_VT):
    """A dokanban object image (0xC8 bytes)."""
    return object_image(vtable, list(fields), 0xC8)


def c_vectors():
    """The destructors, release, factory and constructor of the sign."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x00637118, 33, c_object(), stack=[flags], globals_=c_globals()))
    vectors.append(run(0x0063713C, 77, c_object(vtable=0xDEADBEEF), globals_=c_globals()))
    for archive in (0, ARCH, 0xFFFFFFFF):
        vectors.append(run(0x0063718C, 30, c_object(), globals_=c_globals(archive=archive)))
    for spawn in (0x40900002, 0, 0xFFFFFFFF):
        vectors.append(run(0x00637228, 169, c_object(vtable=0xDEADBEEF), stack=[0x40800001, spawn], globals_=c_globals(),
                           extra_regions=archive_regions(), with_nodes=True))
    for allocation in (OBJ, 0):
        vectors.append(run(0x006371AC, 126, c_object(), stack=[0x40900099], globals_=c_globals(), extra_regions=archive_regions(),
                           allocation=(allocation,)))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    IMAGE["read"] = read
    write("00636344_sensor_update.json", common_vectors())
    write("0063654C_sensor01_steps.json", a_helper_vectors())
    write("006365B8_sensor01_fade.json", a_ramp_vectors())
    write("00636644_sensor01_draw.json", a_draw_vectors())
    write("00636888_sensor01_load.json", a_load_vectors())
    write("00636BE8_sensor_r.json", b_vectors())
    write("00637118_dokanban.json", c_vectors())
