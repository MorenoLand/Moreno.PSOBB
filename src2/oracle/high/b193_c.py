"""Batch 193c: 0x00618AE4..0x00619AEC, the hover trigger object (vtable 0xB267C0) and the periodic damage field (vtable 0xB269A0)."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from unicorn.x86_const import UC_X86_REG_EAX, UC_X86_REG_ST0  # noqa: E402
from vectors import execute, extension_read, read_extended, write  # noqa: E402
from vectors_low import (FS_BASE, FS_SENTINEL, LOG, LOG_ENTRIES, LOG_ENTRY, LOG_SIZE, STUB_PAGE, STUBS, Stub, dword,  # noqa: E402
                         fill, scenario)

OBJ = 0x40200000
VT = 0x40300000
RESTAB = 0x40400000
ENTRY = 0x40410000
TEXTURES = 0x40430000
NODES = [0x40420000 + 0x1000 * k for k in range(5)]
MODELS = [0x40450000 + 0x100 * k for k in range(5)]
RECORDS = 0x40500000
ENTITY_TABLE = 0x00AAD720
COUNTERS = 0x00AAE164
CLASS_GLOBAL = 0x009BDD3C
CLASS_ID = 0x40800000
OTHERS = [0x40600000 + 0x1000 * k for k in range(8)]
FPCW = {"fpcw": 0x027F}


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def build(size, fields=(), seed=0x5A):
    """An image of size bytes; fields are (offset, value) with value an int (dword), ("h", int), ("f", float) or bytes."""
    image = bytearray(fill(size, seed))
    for offset, value in fields:
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", image, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "f":
            struct.pack_into("<f", image, offset, value[1])
        elif isinstance(value, (bytes, bytearray)):
            image[offset:offset + len(value)] = value
        else:
            struct.pack_into("<I", image, offset, value & 0xFFFFFFFF)
    return bytes(image)


def scenario_st0(read, entry, size, regions, stubs=(), ecx=0, stack=(), registers=None, **extra):
    """Like scenario, but also records the float the function leaves in st(0) as its dword ("st0")."""
    regions = [(address, bytes(data)) for address, data in regions]
    regions.append((FS_BASE, struct.pack("<I", FS_SENTINEL) + bytes(0x7C)))
    memory = list(regions) + [(LOG, bytes(LOG_SIZE))]
    by_ident = {}
    for index, stub in enumerate(stubs):
        page = STUBS + STUB_PAGE * index
        memory.append((page, stub.code(page)))
        memory.append((stub.ident, b"\xe9" + struct.pack("<i", page - (stub.ident + 5))))
        by_ident[stub.ident & 0xFFFFFFFF] = stub
    values = dict(registers or {})
    values.setdefault("ecx", ecx)
    values.setdefault("edx", 0)
    machine, captured = execute(read, None, entry, size, stack, values, memory,
                                [(a, len(d)) for a, d in regions] + [(LOG, LOG_SIZE)], fs_base=FS_BASE, count=1000000)
    log = bytes(captured[LOG])
    calls, frame = [], {}
    for k in range(struct.unpack_from("<I", log, 0)[0]):
        raw = log[0x100 + LOG_ENTRY * k: 0x100 + LOG_ENTRY * (k + 1)]
        calls.append(by_ident[struct.unpack_from("<I", raw, 0)[0]].line(raw, frame))
    result = read_extended(extension_read(machine, UC_X86_REG_ST0))
    vector = {"entry": entry, "ecx": values["ecx"], "edx": 0, "stack": [v & 0xFFFFFFFF for v in stack]}
    vector.update(extra)
    vector["st0"] = bits(result)
    vector["eax"] = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    vector["regions"] = [[a, d.hex()] for a, d in regions]
    vector["after"] = [[a, bytes(captured[a]).hex()] for a, _ in regions]
    vector["calls"] = calls
    return vector


# ---------------------------------------------------------------- the hover trigger object

def hover_extra(pause=0, status=0, sine=(0.0,), visible=0, mode=0x10, angles=(0, 0), applied=bytes(12), hitbox=0,
                damage=0.0):
    """The values the test host replays for the callees' results."""
    return {"pause": pause, "status": status, "sine": [bits(v) for v in sine], "visible": visible, "mode": mode,
            "angles": [a & 0xFFFFFFFF for a in angles], "applied": applied.hex(), "hitbox": hitbox, "damage": bits(damage)}


def hover_stubs(pause=0, status=0, sine=(0.0,), visible=0, mode=0x10, angles=(0, 0), applied=bytes(12), hitbox=0,
                damage=0.0):
    """Every callee of the hover trigger object's functions."""
    return [
        Stub(0x007865E8, args=1, regs=("ecx",), pop=4), Stub(0x00786848, args=1, regs=("ecx",), pop=4),
        Stub(0x007B9A88, args=2, regs=("ecx",), pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
        Stub(0x007B52C4, args=2, regs=("ecx",), pop=8), Stub(0x007B52EC, args=2, regs=("ecx",), pop=8),
        Stub(0x007BA468, args=2, regs=("ecx",), pop=8, ret=visible), Stub(0x004F7C84, ret=pause),
        Stub(0x007780A8, regs=("ecx",), ret=status), Stub(0x006946A8, args=2),
        Stub(0x0082DCBC, regs=("ecx",), st0=True, ret=[bits(s) for s in sine]),
        Stub(0x00772B44, args=2, regs=("ecx",), pop=8), Stub(0x00555974, regs=("ecx",)),
        Stub(0x00787710, args=1, regs=("ecx",), pop=4, deref=[(0, 12)], fills=[(0, applied)]),
        Stub(0x007866B8, args=1, regs=("ecx",), pop=4, deref=[(0, 12)]),
        Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x00807AC0, ret=mode),
        Stub(0x00814298, args=4, deref=[(1, 12)]), Stub(0x008113BC, args=1),
        Stub(0x0082D7B0), Stub(0x0082DA80), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1),
        Stub(0x00830B74, args=3, regs=("ecx",), pop=12), Stub(0x00830C04, regs=("ecx", "edx")),
        Stub(0x0082E9E4, regs=("ecx", "edx")),
        Stub(0x007A8D98, args=3, deref=[(0, 12)], writes=[(1, angles[0]), (2, angles[1])]),
        Stub(0x00831290, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082FA0C, args=3, regs=("ecx",), pop=12),
        Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x0052D46C, args=1),
        Stub(0x00772E60, args=2, regs=("ecx",), pop=8, ret=hitbox),
        Stub(0x007732B8, args=2, regs=("ecx",), pop=8, st0=True, ret=bits(damage)),
        Stub(0x0078A468, args=4, deref=[(0, 12)]),
    ]


def hover(state=0, flags=0, group=5, record=7, position=(1.5, 2.5, 3.5), extra=()):
    """A hover trigger object image."""
    fields = [(0x00, VT), (0x04, CLASS_ID), (0x08, ("h", 0)), (0x24, TEXTURES), (0x28, ("h", group)), (0x2C, ("h", record)),
              (0x30, flags), (0x34, NODES[0]), (0x38, ("f", position[0])), (0x3C, ("f", position[1])),
              (0x40, ("f", position[2])), (0x50, ("f", 10.5)), (0x54, ("f", -4.25)), (0x58, ("f", 7.75)),
              (0x60, 0x2000), (0x250, ("f", 0.5)), (0x254, ("f", 0.25)), (0x258, ("f", -0.75)),
              (0x32E, ("h", state)), (0x37C, ("f", 400.0)), (0x380, 0x40440000), (0x384, ("f", 30.0)),
              (0x388, 0x1234), (0x38C, ("f", 0.4)), (0x390, ("f", 0.6)), (0x394, 0x4000), (0x398, ("f", 5.0)),
              (0x39C, ("f", 6.0)), (0x3A0, ("f", 7.0)), (0x3A4, 0x6B6B6B6B), (0x300, 0x11111111),
              (0x304, 0x22222222), (0x308, 0x33333333)]
    fields.extend(extra)
    return OBJ, build(0x3C0, fields)


def vtable():
    """The vtable the hover trigger object points at (the slots its functions call through)."""
    return VT, build(0x200, [(0x24, 0x007BA468), (0xA4, 0x007780A8), (0x144, 0x007866B8)], 0)


def nodes():
    """The model hierarchy the draw routine walks (five nodes chained through +0x2C / +0x30)."""
    links = {0: (NODES[1], 0), 1: (0, NODES[2]), 2: (0, NODES[3]), 3: (NODES[4], 0), 4: (0, 0)}
    regions = []
    for k, base in enumerate(NODES):
        a, b = links[k]
        regions.append((base, build(0x40, [(0x04, MODELS[k]), (0x08, ("f", 1.0 + k)), (0x0C, ("f", 10.0 * (k + 1))),
                                            (0x10, ("f", -2.0 * k)), (0x2C, a), (0x30, b)], 0x77)))
    return regions


def resources(model_value=0x40441234):
    """The resource table the constructor reads and the model it points at."""
    return [(0x00A8EB88, dword(RESTAB)), (RESTAB, build(0x440, [(0x42C, ENTRY)], 0x11)),
            (ENTRY, build(0x20, [(0x08, NODES[0]), (0x0C, TEXTURES)], 0x22)),
            (0x40440000, build(0x20, [(0x14, model_value)], 0x33)),
            (MODELS[0], build(0x20, [(0x14, model_value)], 0x33))]


def others(entities):
    """The entity table, its counters and the entities (each: dict of fields)."""
    table = [0] * 16
    regions = []
    count = 0
    for slot, kind in entities:
        if kind is None:
            table[slot] = 0
            continue
        if kind == "self":
            table[slot] = OBJ
            continue
        base = OTHERS[len(regions)]
        table[slot] = base
        regions.append((base, build(0x400, [(0x04, kind.get("cls", CLASS_ID)), (0x28, ("h", kind.get("group", 5))),
                                            (0x30, kind.get("flags", 0x800)), (0x370, kind.get("f370", 0)),
                                            (0x390, 0)], 0x44)))
        count += 1
    return table, regions


def entity_env(entities, start=0, count=None, cls=CLASS_ID):
    """The regions of an entity scene: table, counters, class global and the entities."""
    table, regions = others(entities)
    total = (max((slot for slot, _ in entities), default=-1) + 1) if count is None else count
    return [(ENTITY_TABLE, struct.pack("<16I", *table)), (COUNTERS, struct.pack("<2I", total, start)),
            (CLASS_GLOBAL, dword(cls))] + regions


def hover_vectors(read):
    """The hover trigger object (vtable 0xB267C0): 0x00618AE4..0x006193F8 and the constants initializer."""
    vectors = []

    def run(entry, size, state_obj, ecx=OBJ, stack=(), extra_regions=(), **kw):
        regions = [state_obj, vtable()] + nodes() + resources() + list(extra_regions)
        return scenario(read, entry, size, regions, hover_stubs(**kw), ecx=ecx, stack=stack, registers=FPCW,
                        **hover_extra(**kw))

    match = {"flags": 0x800, "f370": 0}

    # 0x00618AE4: the constructor.
    for argument, spawn, position in ((0x40A00000, 0x40A10000, (1.5, 2.5, 3.5)), (0x40A00010, 0x40A10020, (-8.0, 0.0, 100.25))):
        regions = [hover(position=position), (0x009C4B9C, dword(0xA8EB8C)), vtable()] + resources() + nodes()
        vectors.append(scenario(read, 0x00618AE4, 426, regions, hover_stubs(), ecx=OBJ, stack=[argument, spawn],
                                registers=FPCW, **hover_extra()))

    # 0x00618C90: the draw routine (visible only when the visibility probe returns exactly 1).
    for visible, angles, scale_in in ((1, (0x1000, 0x2000), 30.0), (0, (0, 0), 30.0), (2, (5, 6), 12.5), (1, (-0x4000, 0x7FFF), 25.0),
                                      (1, (0x123, -0x321), -3.0)):
        regions = [(0x00A8EB6C, struct.pack("<3f", 0.015, 0.1, 0.2))]
        obj = hover(extra=[(0x384, ("f", scale_in)), (0x38C, ("f", 0.25 * visible)), (0x390, ("f", 0.75)),
                           (0x394, 0x6000), (0x60, 0xFFFFE000 if angles[0] < 0 else 0x1800)])
        vectors.append(run(0x00618C90, 512, obj, extra_regions=regions, visible=visible, angles=angles))

    def step_vector(state=0, flags=0, pause=0, status=0, sine=0.0, mode=0x10, entities=(), start=0, count=None,
                    deltas=(0.05, 0.1, 0.1), applied=bytes(12), record=7, table_base=None, extra=(), group=5):
        env = entity_env(list(entities), start, count)
        regions = [(0x00A8EB6C, struct.pack("<3f", *deltas))] + env
        index_table = RECORDS - 12 * record if table_base is None else table_base
        regions.append((0x00AB02B8, dword(index_table)))
        regions.append((RECORDS, build(0x40, [(0x00, 0xAAAAAAAA), (0x04, 0xBBBBBBBB), (0x08, 0xCCCCCCCC)], 0x99)))
        obj = hover(state=state, flags=flags, record=record, group=group, extra=extra)
        return run(0x00618E90, 448, obj, extra_regions=regions, pause=pause, status=status, sine=(sine,), mode=mode,
                   applied=applied)

    # 0x00618E90: the step routine. The pause check and the status tick end it early.
    vectors.append(step_vector(state=0, pause=1))
    vectors.append(step_vector(state=0, status=1))
    vectors.append(step_vector(state=3, status=5))
    # state 0: the bobbing animation, then the scan for a matching flagged entity.
    peers = [(0, None), (1, "self"), (2, dict(match, flags=0)), (3, dict(match, cls=CLASS_ID + 4)), (4, dict(match, f370=9)),
             (5, dict(match, group=6)), (6, dict(match))]
    vectors.append(step_vector(state=0, sine=0.5, entities=peers))
    vectors.append(step_vector(state=0, sine=-0.25, entities=peers[:6]))
    vectors.append(step_vector(state=0, sine=1.0, entities=[(0, dict(match))], start=0, count=0))
    vectors.append(step_vector(state=0, sine=0.125, entities=[(0, dict(match)), (1, dict(match))], start=1, count=1,
                               extra=[(0x388, 0x7FFFFFFF)]))
    vectors.append(step_vector(state=0, sine=0.0, entities=[(0, dict(match))], start=0, count=1,
                               extra=[(0x388, 0xFFFF8000), (0x28, ("h", 0xFFFF))]))
    # the 0x800 flag forces state 6.
    vectors.append(step_vector(state=2, flags=0x800, mode=0x10))
    # states 1..5 and an unknown state.
    vectors.append(step_vector(state=1, deltas=(0.05, 0.1, 0.1), sine=0.25))
    vectors.append(step_vector(state=1, deltas=(0.0, 0.5, 0.1), sine=0.75, extra=[(0x38C, ("f", 0.5))]))
    vectors.append(step_vector(state=1, deltas=(0.0, 0.5, 0.1), sine=0.75, extra=[(0x38C, ("f", 0.75))]))
    vectors.append(step_vector(state=2, deltas=(0.0, 0.1, 0.1), sine=0.5))
    vectors.append(step_vector(state=2, deltas=(0.0, 0.1, 0.5), extra=[(0x390, ("f", 0.5))]))
    vectors.append(step_vector(state=2, deltas=(0.0, 0.1, 0.5), extra=[(0x390, ("f", 0.75))]))
    vectors.append(step_vector(state=3, sine=-1.0))
    vectors.append(step_vector(state=4, deltas=(0.0, 0.1, 0.25), extra=[(0x390, ("f", 0.75))]))
    vectors.append(step_vector(state=4, deltas=(0.0, 0.1, 0.25), extra=[(0x390, ("f", 0.25))]))
    vectors.append(step_vector(state=4, deltas=(0.0, 0.1, 0.25), extra=[(0x390, ("f", 0.0))]))
    vectors.append(step_vector(state=5, deltas=(0.0, 0.125, 0.0), extra=[(0x38C, ("f", 0.75))]))
    vectors.append(step_vector(state=5, deltas=(0.0, 0.125, 0.0), extra=[(0x38C, ("f", 0.125))]))
    vectors.append(step_vector(state=5, deltas=(0.0, 0.125, 0.0), extra=[(0x38C, ("f", 0.0625))]))
    vectors.append(step_vector(state=9))
    vectors.append(step_vector(state=-3))
    # state 6 (0x00619050): the record table, the effects, the sound by operation mode and the entity sweep.
    applied = struct.pack("<3I", 0x11112222, 0x33334444, 0x55556666)
    for mode in (0x10, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x30):
        vectors.append(step_vector(state=6, mode=mode, applied=applied, entities=peers if mode in (0x10, 0x16) else []))
    vectors.append(step_vector(state=6, record=0, applied=applied))
    vectors.append(step_vector(state=6, record=0xB4F, applied=applied, entities=[(0, dict(match, flags=0)), (1, dict(match))]))
    vectors.append(step_vector(state=6, record=0xB50, applied=applied))
    vectors.append(step_vector(state=6, record=-1, applied=applied))
    vectors.append(step_vector(state=6, record=0x7FFF, applied=applied))
    vectors.append(step_vector(state=6, record=0xFFFF8001, applied=applied))
    vectors.append(step_vector(state=6, applied=applied, entities=[(0, dict(match)), (1, dict(match)), (2, dict(match))],
                               count=2))
    vectors.append(step_vector(state=6, applied=applied, entities=[(0, dict(match))], start=0, count=3))

    # 0x00619198 / 0x006191D8 / 0x00619210 / 0x00619290 / 0x00619350 directly.
    def direct(entry, size, extra, deltas=(0.0, 0.1, 0.1), sine=0.0):
        regions = [(0x00A8EB6C, struct.pack("<3f", *deltas))]
        return run(entry, size, hover(extra=extra), extra_regions=regions, sine=(sine,))

    vectors.append(direct(0x00619198, 61, [(0x38C, ("f", 0.5))], deltas=(0.0, 0.25, 0.0)))
    vectors.append(direct(0x00619198, 61, [(0x38C, ("f", 0.25))], deltas=(0.0, 0.25, 0.0)))
    vectors.append(direct(0x00619198, 61, [(0x38C, ("f", 0.1))], deltas=(0.0, 0.25, 0.0)))
    vectors.append(direct(0x006191D8, 53, [(0x390, ("f", 0.5))], deltas=(0.0, 0.0, 0.25)))
    vectors.append(direct(0x006191D8, 53, [(0x390, ("f", 0.25))], deltas=(0.0, 0.0, 0.25)))
    vectors.append(direct(0x006191D8, 53, [(0x390, ("f", 0.2))], deltas=(0.0, 0.0, 0.25)))
    vectors.append(direct(0x00619210, 125, [(0x388, 0x1000), (0x394, 0xFFFFFFFF)], sine=0.875))
    vectors.append(direct(0x00619210, 125, [(0x388, 0xFFFFF000), (0x394, 0x7FFFFF00)], sine=-0.5))
    vectors.append(direct(0x00619290, 192, [(0x390, ("f", 0.5))], deltas=(0.0, 0.0, 0.25), sine=0.5))
    vectors.append(direct(0x00619290, 192, [(0x390, ("f", 0.75))], deltas=(0.0, 0.0, 0.25), sine=0.5))
    vectors.append(direct(0x00619290, 192, [(0x390, ("f", 0.75))], deltas=(0.0, 0.0, 0.25), sine=0.5))
    vectors.append(direct(0x00619350, 167, [(0x38C, ("f", 0.5))], deltas=(0.0, 0.25, 0.0), sine=0.5))
    vectors.append(direct(0x00619350, 167, [(0x38C, ("f", 0.75))], deltas=(0.0, 0.25, 0.0), sine=0.5))
    vectors.append(direct(0x00619350, 167, [(0x38C, ("f", 0.8))], deltas=(0.0, 0.25, 0.0), sine=-0.5))

    # 0x006193F8: the melee hit reaction (returns a float in st0).
    hit_regions = [(0x00A8EB6C, struct.pack("<3f", 0.015, 0.1, 0.2))]
    source = OTHERS[7]
    source_image = build(0x40, [(0x1C, ("f", 9.5)), (0x20, ("f", -1.5)), (0x24, ("f", 2.25))], 0x66)
    for state, hitbox, hit_source, damage in ((0, 0, source, 12.5), (1, 0, source, 12.5), (1, 0, 0, 12.5),
                                              (-2, 0, 0, 12.5), (3, 1, source, 12.5), (3, 7, 0, -4.75), (0x7FFF, 1, 0, 0.0)):
        obj = hover(state=state)
        regions = [obj, (source, source_image)] + hit_regions
        kw = dict(hitbox=hitbox, damage=damage)
        vectors.append(scenario_st0(read, 0x006193F8, 163, regions + [vtable()], hover_stubs(**kw), ecx=OBJ,
                                    stack=[0x40B00000, hit_source], registers=FPCW, **hover_extra(**kw)))

    # 0x0061949C: the timing constants initializer.
    vectors.append(scenario(read, 0x0061949C, 71, [(0x00A8EB6C, fill(0x1C, 0x5A))]))
    vectors.append(scenario(read, 0x0061949C, 71, [(0x00A8EB6C, bytes(0x1C))]))
    return vectors


# ---------------------------------------------------------------- the periodic damage field

BLOCK = 0x40700000
FIELD = 0x40210000
FIELD_VT = 0x40310000
BOX_CORNERS = bytes((k * 7 + 3) & 0xFF for k in range(96))
SPHERE_DATA = bytes((k * 11 + 5) & 0xFF for k in range(16))


def field_stubs(allocated=BLOCK, intersects=(0,), spheres=(0,), clamp=0, corners=BOX_CORNERS, sphere=SPHERE_DATA):
    """Every callee of the damage field's functions."""
    return [
        Stub(0x00770748, args=1, regs=("ecx",), pop=4), Stub(0x007BA33C, args=1, regs=("ecx",), pop=4),
        Stub(0x0077A1F4, regs=("ecx",)), Stub(0x008581C5, args=1, ret=allocated),
        Stub(0x007B9A88, args=2, regs=("ecx",), pop=8), Stub(0x007B999C, args=1), Stub(0x007B4F54, regs=("ecx",)),
        Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x00857E98, args=1),
        Stub(0x00770660, regs=("ecx",)), Stub(0x005C2F74, args=1),
        Stub(0x007B97D0, args=6, fills=[(5, corners)]), Stub(0x007B97A0, args=5, fills=[(4, sphere)]),
        Stub(0x0083D2FC, args=2, deref=[(0, 96), (1, 16)], ret=list(intersects)),
        Stub(0x0083DBD4, args=2, deref=[(0, 16), (1, 16)], ret=list(spheres)),
        Stub(0x00777414, args=1, regs=("ecx",), pop=4), Stub(0x00775270, regs=("ecx",), ret=clamp),
        Stub(0x00770B58, args=1, regs=("ecx",), pop=4),
    ]


def field(shape=0, counter=0, limit=3, extra=()):
    """A damage field image."""
    fields = [(0x00, FIELD_VT), (0x04, 0x6B6B6B6B), (0x38, ("f", 1.5)), (0x3C, ("f", 2.5)), (0x40, ("f", -3.5)),
              (0x5C, 0x7777), (0x60, 0x2400), (0x64, 0x8888), (0x68, ("f", 4.0)), (0x6C, ("f", 6.0)), (0x70, ("f", 8.0)),
              (0x88, limit), (0x8C, shape), (0x33C, BLOCK), (0x340, counter), (0x344, limit)]
    fields.extend(extra)
    return FIELD, build(0x400, fields)


def field_extra(allocated=BLOCK, intersects=(0,), spheres=(0,), clamp=0):
    """The values the test host replays for the callees' results."""
    return {"allocated": allocated, "intersects": list(intersects), "spheres": list(spheres), "clamp": clamp & 0xFFFFFFFF,
            "corners": BOX_CORNERS.hex(), "sphere": SPHERE_DATA.hex()}


def damage_vectors(read):
    """The damage field (vtable 0xB269A0): 0x00619568..0x00619AEA."""
    vectors = []
    block = (BLOCK, fill(0x2C, 0x4D))

    def frun(entry, size, regions, ecx=FIELD, stack=(), **kw):
        return scenario(read, entry, size, regions, field_stubs(**kw), ecx=ecx, stack=stack, registers=FPCW,
                        **field_extra(**kw))

    # 0x00619568 / 0x0061958C: the deleting destructor and the destructor.
    for flags in (0, 1, 2, 3):
        vectors.append(frun(0x00619568, 33, [field()], stack=[flags]))
    for held in (BLOCK, 0):
        vectors.append(frun(0x0061958C, 117, [field(extra=[(0x33C, held)])]))

    # 0x00619680: the constructor (box or round hit volume by +0x8C).
    for shape in (0, 1, 0x7F):
        regions = [field(shape=shape, extra=[(0x33C, 0x5A5A5A5A)]), (0x009C4BCC, dword(0xA8EBA0)), block]
        vectors.append(frun(0x00619680, 339, regions, stack=[0x40A00000 + shape, 0x40A10000 + shape]))

    # 0x00619A18 / 0x00619A84: fill the hit block (round / box).
    for entry, size in ((0x00619A18, 106), (0x00619A84, 103)):
        for limit in (3, 0x7FFFFFFF):
            vectors.append(frun(entry, size, [field(limit=limit), block]))

    # 0x00619948: one periodic hit on a target.
    target = OTHERS[2]

    def target_image(health, flags=0):
        return target, build(0x400, [(0x30, flags), (0x334, ("h", health))], 0x66)

    for counter, limit in ((0, 3), (2, 3), (3, 3), (4, 3), (0, 0), (-5, -9)):
        vectors.append(frun(0x00619948, 176, [field(counter=counter, limit=limit), target_image(300)], stack=[target]))
    for health, clamp, flags in ((300, 5, 0), (300, 0, 0), (300, 0, 0x800), (300, 0x10000, 0), (300, 0x8000, 0),
                                 (300, -1, 0x800), (0, 1, 0), (100, 7, 0), (150, 7, 0), (151, 0xFFFF0001, 0),
                                 (-1000, 0, 0), (0x7FFF, 3, 0), (0x8000 - 0x10000, 0, 0), (299, 0, 0), (600, 2, 0)):
        vectors.append(frun(0x00619948, 176, [field(counter=3, limit=3), target_image(health, flags)], stack=[target],
                            clamp=clamp))

    # 0x006197D4: the sweep over the entity table.
    def step_env(entities, start=0, count=None, tag=0xA0):
        table = [0] * 16
        regions = []
        for slot, kind in entities:
            if kind is None:
                continue
            if kind == "self":
                table[slot] = FIELD
                continue
            base = OTHERS[len(regions)]
            table[slot] = base
            regions.append((base, build(0x400, [(0x1C, ("h", kind.get("id", 0x20))), (0x30, kind.get("flags", 0)),
                                                (0x3F0, kind.get("tag", tag)), (0x334, ("h", 300)),
                                                (0x38, ("f", 0.5)), (0x3C, ("f", 0.25)), (0x40, ("f", 0.75))], 0x44)))
        total = (max((slot for slot, _ in entities), default=-1) + 1) if count is None else count
        return [(ENTITY_TABLE, struct.pack("<16I", *table)), (COUNTERS, struct.pack("<2I", total, start)),
                (0x00AAFCA0, dword(tag))] + regions

    plain = {}
    scene = [(0, None), (1, "self"), (2, dict(flags=0x800)), (3, dict(id=0xFFFF)), (4, dict(id=0x1000)), (5, dict(tag=0x55)),
             (6, dict(id=0xFFF)), (7, plain), (8, dict(id=0)), (9, dict(id=0x0FFF, flags=0x7FF))]
    for shape in (0, 1):
        for results in ((0,), (1,), (1, 0, 1), (0, 1)):
            vectors.append(frun(0x006197D4, 372, [field(shape=shape, counter=0, limit=2)] + step_env(scene),
                                intersects=results, spheres=results))
    vectors.append(frun(0x006197D4, 372, [field(shape=0, counter=0, limit=2)] + step_env([(0, plain)], count=0)))
    vectors.append(frun(0x006197D4, 372, [field(shape=1, counter=0, limit=2)] + step_env([(0, plain), (1, plain)], start=1, count=1),
                        spheres=(1,)))
    vectors.append(frun(0x006197D4, 372, [field(shape=0, counter=1, limit=1)] + step_env([(0, plain), (1, plain)], start=2),
                        intersects=(1,)))

    # 0x006199F8: the constants initializer.
    vectors.append(scenario(read, 0x006199F8, 31, [(0x00A8EB94, fill(0x0C, 0x5A))]))
    return vectors


def generate(read):
    """Write the batch's fixtures."""
    write("00618AE4_hover_trigger.json", hover_vectors(read))
    write("00619568_damage_field.json", damage_vectors(read))
