"""Batch 224, tag bv: 0x00663E0C..0x00664E20, the area portal model (vtable 0xB34500), spawner (vtable 0xB344A0) and emitter (vtable 0xB34530) objects and their resources.

The model factory (0x00664328), the fog callback (0x006644C4) and the spawner factory (0x006644EC) are not in the function table. Every callee outside the range is a logging
stub; the callees inside it (the lookups, the kind loader, the effect updates, the sound handlers, the constructors) run for real. The effect handles are fake objects
whose vtable slots hold stub addresses, and the model and spawner vtables are the real image vtables.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
OWNER = 0x40210000
RECORD = 0x40220000
NEW = 0x40300000
PARENT = 0x40310000
SPAWN = 0x40320000
ARCHIVE = 0x40330000
MODEL = 0x40340000
MOTION = 0x40350000
TEXTURES = 0x40360000
HVT = 0x40800000
HANDLES = [0x40400000 + 0x1000 * k for k in range(5)]
PARTS = [0x40440000 + 0x100 * k for k in range(3)]
EMITTERS = [0x40500000 + 0x1000 * k for k in range(16)]
LIGHTS = [0x40600000 + 0x100 * k for k in range(3)]

G = 0xA8FAE0
G_SPAWNER_FIRST, G_SPAWNER_SECOND, G_SPAWNER_STAMP = 0xA8FAE0, 0xA8FAE4, 0xA8FAE8
G_MODEL_FIRST, G_MODEL_SECOND, G_MODEL_THIRD, G_MODEL_STAMP = 0xA8FAEC, 0xA8FAF0, 0xA8FAF4, 0xA8FAF8
G_LIGHT_FIRST, G_LIGHT_SECOND, G_LIGHT_THIRD = 0xA8FAFC, 0xA8FB00, 0xA8FB04
G_FOG_FIRST, G_FOG_SECOND, G_FOG_THIRD = 0xA8FB08, 0xA8FB0C, 0xA8FB10
G_SOUND = [0xA8FB14, 0xA8FB18, 0xA8FB1C, 0xA8FB20, 0xA8FB24]
G_TEXTURES, G_ARCHIVE = 0xA8FB28, 0xA8FB2C
G_FRAME, G_PARENT = 0xA9C4EC, 0xACA350
TABLES = 0x9C8A80
TABLES_SIZE = 0x550
CONSTANTS = 0x9390C8
MODEL_VT, SPAWNER_VT, EMITTER_VT = 0xB34500, 0xB344A0, 0xB34530

SLOT_BASE = 0x00700000
IMAGE = {}


def slot_target(offset):
    """The stub address the fake handle vtable holds for the slot at offset."""
    return SLOT_BASE + 0x10 * offset


def image(address, length, cells=None):
    """A region holding the image bytes at the real address, with dword overrides by address."""
    data = bytearray(IMAGE["read"](address, length))
    for target, value in (cells or {}).items():
        struct.pack_into("<I", data, target - address, value & 0xFFFFFFFF)
    return (address, bytes(data))


def fb(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with offset: value cells; floats become single-precision bits."""
    data = bytearray([seed]) * size
    for offset, value in (cells or {}).items():
        struct.pack_into("<I", data, offset, (fb(value) if isinstance(value, float) else value) & 0xFFFFFFFF)
    return bytes(data)


def globals_region(cells=None):
    """The portal globals 0x00A8FAE0..0x00A8FB2F (all zero) with dword overrides by address."""
    data = bytearray(0x50)
    for address, value in (cells or {}).items():
        struct.pack_into("<I", data, address - G, value & 0xFFFFFFFF)
    return (G, bytes(data))


def handle_vtable():
    """The fake vtable of the effect handles: every slot holds a stub address."""
    return (HVT, blob(0x20, {offset: slot_target(offset) for offset in range(0, 0x20, 4)}, 0))


def handle_objects(count=5):
    """Effect handle objects whose vtable is the fake one."""
    return [(HANDLES[k], blob(0x20, {0: HVT})) for k in range(count)]


def abs_bits(word):
    """The 0x0082E900 result for a dword turned into a float: the bits of |(float)(int)word|."""
    value = word - (1 << 32) if word & 0x80000000 else word
    return fb(abs(struct.unpack("<f", struct.pack("<f", float(value)))[0]))


def callees(rets):
    """Every callee outside the range with its calling convention (rets: ident -> successive return values)."""
    def r(ident):
        return rets.get(ident) or [0]

    return [
        Stub(0x644120, regs=("ecx",)),
        Stub(0x5C2F74, args=1),
        Stub(0x5CABA4, args=1, ret=r(0x5CABA4)),
        Stub(0x6441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]),
        Stub(0x6442C0, regs=("ecx",), args=2, pop=8, deref=[(1, 0x60)]),
        Stub(0x6445C4, args=3, pop=0xC, deref=[(0, 12)], ret=r(0x6445C4)),
        Stub(0x6443BC, regs=("ecx",), ret=r(0x6443BC)),
        Stub(0x82D7B0),
        Stub(0x82D838, regs=("ecx",), deref=[("ecx", 12)]),
        Stub(0x82D8BC, regs=("ecx", "edx")),
        Stub(0x82DA80),
        Stub(0x83A314, regs=("ecx", "edx"), args=2, pop=8),
        Stub(0x831758, regs=("ecx",)),
        Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4),
        Stub(0x805CC4, args=1),
        Stub(0x82DAB0),
        Stub(0x82DBAC),
        Stub(0x829CC8, regs=("ecx",)),
        Stub(0x829DE0, regs=("ecx",)),
        Stub(0x83A308, args=1),
        Stub(0x835F78),
        Stub(0x83603C),
        Stub(0x816EEC, args=1, ret=r(0x816EEC)),
        Stub(0x61347C, regs=("ecx",)),
        Stub(0x82E900, args=1, pop=4, st0=True, ret=r(0x82E900)),
        Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=r(0x5B8610)),
        Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=r(0x5B8638)),
        Stub(0x5B7A84, regs=("ecx",), args=5, pop=0x14),
        Stub(0x4066A8, regs=("ecx",), args=1, pop=4),
        Stub(0x8581C5, args=1, ret=r(0x8581C5)),
        Stub(0x82E960, args=1),
        Stub(0x807AC0, ret=r(0x807AC0)),
        Stub(0x8009DC, args=1, ret=r(0x8009DC)),
        Stub(0x6132E4, regs=("ecx",), args=1, pop=4),
        Stub(0x6347A4, regs=("ecx",)),
        Stub(0x7B9A88, regs=("ecx",), args=2, pop=8, deref=[(0, 44)]),
        Stub(0x7B4F54, regs=("ecx",)),
        Stub(0x509590, args=2, deref=[(0, 12)], ret=r(0x509590)),
        Stub(0x6333A4, regs=("ecx",)),
        Stub(0x78E9B0, args=2, ret=r(0x78E9B0)),
        Stub(0x66F3D4, args=3, ret=r(0x66F3D4)),
        Stub(0x7BA468, regs=("ecx",), args=2, pop=8, ret=r(0x7BA468)),
        Stub(0x7BA33C, regs=("ecx",), args=1, pop=4),
        Stub(slot_target(0x00), regs=("ecx",), args=1, pop=4),
        Stub(slot_target(0x08), regs=("ecx",), args=2, pop=8),
        Stub(slot_target(0x0C), regs=("ecx",), args=1, pop=4),
        Stub(slot_target(0x10), regs=("ecx",)),
    ]


def run(entry, size, regions, rets=None, stack=(), ecx=OBJ, extra=None, eax=None):
    """One vector: every callee stubbed, rets maps a callee to its successive return values (the test host replays them)."""
    rets = rets or {}
    notes = {"ret%08X" % ident: [v & 0xFFFFFFFF for v in values] for ident, values in rets.items()}
    notes.update(extra or {})
    registers = dict(FPU)
    if eax is not None:
        registers["eax"] = eax
    return scenario(IMAGE["read"], entry, size, regions, callees(rets), ecx=ecx, stack=list(stack), registers=registers, **notes)


def generate(read):
    """Write the fixtures."""
    IMAGE["read"] = read
    write("00663E0C_area_portal_emitter.json", emitter_vectors())
    write("00663E80_area_portal_resources.json", resource_vectors())
    write("00663F1C_area_portal_model_effects.json", model_effect_vectors())
    write("00664190_area_portal_model_kind.json", model_kind_vectors())
    write("006644EC_area_portal_spawner.json", spawner_vectors())
    write("006646A4_area_portal_spawner_sound.json", spawner_sound_vectors())


def tables(cells=None):
    """The portal tables, constants and type names the objects read (image bytes, with dword overrides by address)."""
    return [image(TABLES, TABLES_SIZE, cells), image(CONSTANTS, 0x40)]


def frame(value=7):
    """The frame counter global."""
    return (G_FRAME, dword(value))


def parent_region():
    """The parent global."""
    return (G_PARENT, dword(PARENT))


# ----------------------------------------------------------------------------------------------------------------------
# The emitter.

def emitter_object(cells=None, size=0x400):
    """An emitter: the part count, model, state and the three parts, with fixed owner-copied fields."""
    cell = {0x54: 3, 0x64: 0x4455, 0x234: 1.5, 0x238: 2.5, 0x23C: 3.5, 0x240: 0x1234, 0x244: 0, 0x248: 0x14}
    for part in range(8):
        base = 0x70 + 0x38 * part
        cell.update({base: 10.0 + part, base + 4: 20.0 + part, base + 8: 30.0 + part, base + 0x18: 0x100 + part, base + 0x1C: 0x200 + part, base + 0x20: 0x300 + part})
    cell.update(cells or {})
    return (OBJ, blob(size, cell))


def owner_object(cells=None):
    """The object an emitter follows: a position and an angle."""
    cell = {0x38: 4.25, 0x3C: -5.5, 0x40: 6.75, 0x60: 0xABCD}
    cell.update(cells or {})
    return (OWNER, blob(0x70, cell))


def emitter_vectors():
    """0x00663E0C, 0x00663E30, 0x006649BC, 0x00664A48, 0x00664A60 and 0x00664A68."""
    vectors = []
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x663E0C, 33, [emitter_object()], stack=[flags]))
    vectors.append(run(0x663E30, 77, [emitter_object()]))
    for owner, record_cell in ((OWNER, 0x11), (OWNER, 0xFFFFFFFF), (0, 0x22)):
        regions = [emitter_object(), owner_object(), (RECORD, blob(0x60, {0: record_cell, 0x4C: 5})), parent_region()] + tables()
        vectors.append(run(0x6649BC, 138, regions, stack=[owner, RECORD]))
    for owner_cells in ({0x38: 0.0, 0x3C: 0.0, 0x40: 0.0, 0x60: 0}, {0x38: 1e30, 0x3C: -1e30, 0x40: float("nan"), 0x60: 0xFFFFFFFF}):
        regions = [emitter_object({0x244: 0xFFFFFFFF}), owner_object(owner_cells), (RECORD, blob(0x60)), parent_region()] + tables()
        vectors.append(run(0x6649BC, 138, regions, stack=[OWNER, RECORD]))
    for result in (0, 1, 0x1234, 0xFFFFFFFF):
        vectors.append(run(0x664A48, 23, [emitter_object()], rets={0x6445C4: [result]}, stack=[0x11, 0x42C80000, 0x41200000]))
    vectors.append(run(0x664A48, 23, [emitter_object({0x234: 9.0, 0x238: -9.0, 0x23C: 0.5})], rets={0x6445C4: [1]}, stack=[0xAAAA, 0xC1200000, 0x3F800000]))
    for result in (0, 1, 7):
        vectors.append(run(0x664A60, 6, [emitter_object()], rets={0x6443BC: [result]}))
    for state in (1, 0, 2, 0xFFFFFFFF):
        for count in (0, 1, 3):
            vectors.append(run(0x664A68, 130, [emitter_object({0x244: state, 0x54: count})]))
    for count in (0xFFFFFFFF, 0x80000000, 8):
        vectors.append(run(0x664A68, 130, [emitter_object({0x54: count})]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The resources.

def resource_regions(cells=None, handles=5, extra=()):
    """The globals, the handle objects and their vtable."""
    return [globals_region(cells), handle_vtable()] + handle_objects(handles) + list(extra)


def resource_vectors():
    """0x00663E80, 0x006644C4, 0x00664AEC, 0x00664B64 and 0x00664BDC."""
    vectors = []
    handle_cells = {G_SPAWNER_SECOND: HANDLES[0], G_SPAWNER_FIRST: HANDLES[1], G_MODEL_THIRD: HANDLES[2], G_MODEL_SECOND: HANDLES[3], G_MODEL_FIRST: HANDLES[4]}
    full = dict(handle_cells)
    full.update({G_TEXTURES: TEXTURES, G_ARCHIVE: ARCHIVE})
    vectors.append(run(0x663E80, 153, resource_regions(full)))
    vectors.append(run(0x663E80, 153, resource_regions()))
    for address, handle in handle_cells.items():
        vectors.append(run(0x663E80, 153, resource_regions({address: handle})))
    vectors.append(run(0x663E80, 153, resource_regions({G_TEXTURES: TEXTURES})))
    vectors.append(run(0x663E80, 153, resource_regions({G_ARCHIVE: ARCHIVE})))
    vectors.append(run(0x663E80, 153, resource_regions({G_TEXTURES: TEXTURES, G_ARCHIVE: ARCHIVE, G_SPAWNER_FIRST: HANDLES[1], G_MODEL_SECOND: HANDLES[3]})))
    for entry in (0xA1, 0xB2, 0xC3, 0xD4, 0, 0xFFFFFFFF):
        vectors.append(run(0x6644C4, 40, resource_regions({G_FOG_FIRST: 0xA1, G_FOG_SECOND: 0xB2, G_FOG_THIRD: 0xC3}, 0), stack=[entry]))
    vectors.append(run(0x6644C4, 40, resource_regions({G_FOG_FIRST: 0, G_FOG_SECOND: 0xB2, G_FOG_THIRD: 0xC3}, 0), stack=[0]))
    sounds = {G_SOUND[0]: 0x31, G_SOUND[1]: 0x32, G_SOUND[2]: 0x33, G_SOUND[3]: 0x34, G_SOUND[4]: 0x35}
    for archive in (ARCHIVE, 0):
        cells = dict(sounds)
        cells[G_ARCHIVE] = archive
        vectors.append(run(0x664AEC, 119, resource_regions(cells, 0), rets={0x5B8610: [0xE1, 0xE2], 0x78E9B0: [0xF1, 0xF2], 0x66F3D4: [0x91, 0x92]}))
        vectors.append(run(0x664B64, 120, resource_regions({**cells, G_LIGHT_FIRST: 0x1111, G_LIGHT_THIRD: 0x3333}, 0),
                           rets={0x5B8610: [0xE1], 0x78E9B0: [0xF1], 0x66F3D4: [0x91, 0x92, 0x93]}))
    for area in (0x1D, 0x1C, 0, 0xFFFFFFFF):
        for alloc, textures in ((ARCHIVE, TEXTURES), (0, 0), (ARCHIVE, 0), (0, TEXTURES)):
            rets = {0x807AC0: [area], 0x8581C5: [alloc], 0x8009DC: [textures], 0x5B8610: [0xE1, 0xE2, 0xE3, 0xE4, 0xE5], 0x78E9B0: [0x71, 0x72, 0x73, LIGHTS[0], LIGHTS[1], LIGHTS[2], 0x74, 0x75, 0x76],
                    0x66F3D4: [0x91, 0x92, 0x93, 0x94, 0x95]}
            lights = [(LIGHTS[k], blob(0x10, {0: 0x100 * (k + 1)})) for k in range(3)]
            vectors.append(run(0x664BDC, 580, resource_regions({G_SOUND[0]: 0x99}, 0, lights), rets=rets))
    for entries, parts in (([0, 0, 0, 0, 0], [0x71, 0x72, 0x73]), ([0xE1, 0, 0, 0, 0], [0x71, 0x72, 0x73, 0x74, 0x75, 0x76]), ([0, 0xE2, 0, 0, 0], [LIGHTS[0], 0, LIGHTS[2], 0x74, 0x75, 0x76])):
        rets = {0x807AC0: [0x1D], 0x8581C5: [ARCHIVE], 0x8009DC: [TEXTURES], 0x5B8610: entries, 0x78E9B0: parts, 0x66F3D4: [0x91, 0x92, 0x93, 0x94]}
        lights = [(LIGHTS[k], blob(0x10, {0: 0x100 * (k + 1)})) for k in range(3)]
        vectors.append(run(0x664BDC, 580, resource_regions({}, 0, lights), rets=rets))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The model object.

def model_object(cells=None):
    """A model object: the real vtable, the kind, the model, the motion and the ranges."""
    cell = {0: MODEL_VT, 0x38: 1.0, 0x3C: 2.0, 0x40: 3.0, 0x60: 0x4321, 0x84: 1, 0x88: 0x00030005, 0xB0: 12.0, 0xB4: 24.0, 0xB8: 0.5, 0xBC: 0, 0xC0: 100.0, 0xC4: 200.0,
            0xC8: 0, 0xCC: 3, 0xD0: 0x10, 0xD4: MODEL, 0xD8: 0xEEEEEEEE}
    cell.update(cells or {})
    return (OBJ, blob(0xE0, cell))


def model_vtable():
    """The real model vtable (slots 5 and 9 are stubbed callees)."""
    return image(MODEL_VT, 0x30)


def model_common(cells=None, globals_cells=None, handles=5, extra=(), frame_value=7):
    """The model object, its vtable, the globals, the handles, the tables and the frame counter."""
    base = {G_TEXTURES: TEXTURES}
    base.update(globals_cells or {})
    return [model_object(cells), model_vtable(), globals_region(base), handle_vtable(), frame(frame_value), parent_region()] + handle_objects(handles) + list(extra)


def light_words(first=0x15, second=0x25, third=0x35):
    """The light part words the model object toggles bits in."""
    return [(LIGHTS[0], blob(0x10, {0: first})), (LIGHTS[1], blob(0x10, {0: second})), (LIGHTS[2], blob(0x10, {0: third}))]


HANDLE_GLOBALS = {G_MODEL_FIRST: HANDLES[0], G_MODEL_SECOND: HANDLES[1], G_MODEL_THIRD: HANDLES[2]}
LIGHT_GLOBALS = {G_LIGHT_FIRST: LIGHTS[0], G_LIGHT_SECOND: LIGHTS[1], G_LIGHT_THIRD: LIGHTS[2]}
SOUND_GLOBALS = {G_SOUND[0]: 0x61, G_SOUND[1]: 0x62, G_SOUND[2]: 0x63, G_SOUND[3]: 0x64, G_SOUND[4]: 0x65}


def effect_globals(stamp=7, handles=True, lights=True, extra=None):
    """The globals the effect updates read: the frame stamp, the handles, the light parts and the sound ids."""
    cells = dict(SOUND_GLOBALS)
    cells[G_MODEL_STAMP] = stamp
    if handles:
        cells.update(HANDLE_GLOBALS)
    if lights:
        cells.update(LIGHT_GLOBALS)
    cells.update(extra or {})
    return cells


def kind_load_vectors():
    """0x00664190 and the lookups."""
    vectors = []
    abs_for = lambda setting: {0x82E900: [abs_bits(setting)]}  # noqa: E731
    for setting in (0, 1, 2, 3, 4, 100, 0xFFFFFFFF, 0xFFFFFFFD, 0x80000000, 0x7FFFFFFF, 0x7FFFFFC0):
        rets = {0x5B8610: [0xA0001], 0x5B8638: [MOTION]}
        rets.update(abs_for(setting))
        regions = [model_object({0x84: setting, 0x88: 0x00200030}), globals_region({G_ARCHIVE: ARCHIVE}), (MOTION, blob(0x10, {4: 40})), frame()] + tables()
        vectors.append(run(0x664190, 359, regions, rets=rets))
    for archive in (0, ARCHIVE):
        for setting in (0, 1, 3):
            rets = {0x5B8610: [0xA0002], 0x5B8638: [MOTION]}
            rets.update(abs_for(setting))
            regions = [model_object({0x84: setting}), globals_region({G_ARCHIVE: archive}), (MOTION, blob(0x10, {4: 40})), frame()] + tables()
            vectors.append(run(0x664190, 359, regions, rets=rets))
    for count in (0, 1, 40, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFF0, 0x40000000):
        rets = {0x5B8610: [0xA0003], 0x5B8638: [MOTION]}
        rets.update(abs_for(2))
        regions = [model_object({0x84: 2}), globals_region({G_ARCHIVE: ARCHIVE}), (MOTION, blob(0x10, {4: count})), frame()] + tables()
        vectors.append(run(0x664190, 359, regions, rets=rets))
    # A kind row without a motion (key -1), and a row with a motion but a zero motion lookup.
    for motion_key, motion in ((0xFFFFFFFF, 0), (5, 0), (5, MOTION)):
        cells = {TABLES + 24 * 1 + 4: motion_key}
        rets = {0x5B8610: [0xA0004], 0x5B8638: [motion]}
        rets.update(abs_for(1))
        regions = [model_object({0x84: 1, 0xB4: 77.0, 0xB8: 66.0, 0xBC: 0x5555}), globals_region({G_ARCHIVE: ARCHIVE}), (MOTION, blob(0x10, {4: 6})), frame()] + tables(cells)
        vectors.append(run(0x664190, 359, regions, rets=rets))
    # Kind 3: the flag count and first flag from the word at +0x88.
    for word in (0, 0x00010000, 0x00030005, 0x00FF0000, 0x01000000, 0x00FE00FF, 0x00FF0100, 0x0000FFFF, 0xFFFFFFFF, 0x00800080, 0x00FF8000, 0x00FF00F0, 0x80000000, 0x0001FFFF):
        rets = {0x5B8610: [0xA0005], 0x5B8638: [MOTION]}
        rets.update(abs_for(3))
        regions = [model_object({0x84: 3, 0x88: word, 0xCC: 0x77, 0xD0: 0x88}), globals_region({G_ARCHIVE: ARCHIVE}), (MOTION, blob(0x10, {4: 9})), frame()] + tables()
        vectors.append(run(0x664190, 359, regions, rets=rets))
    for archive in (0, ARCHIVE):
        for key in (0, 0x21, 0xFFFFFFFF):
            extra = {"key": key}
            vectors.append(run(0x6642FC, 20, [globals_region({G_ARCHIVE: archive})], rets={0x5B8610: [0xB1, 0xB2]}, extra=extra, eax=key))
            vectors.append(run(0x664314, 20, [globals_region({G_ARCHIVE: archive})], rets={0x5B8638: [0xC1, 0xC2]}, extra=extra, eax=key))
    return vectors


def model_effect_vectors():
    """0x00663F1C, 0x00663FA4, 0x006640C4, 0x00664124, 0x00664144, 0x00664168 and 0x00664180."""
    vectors = []
    # The draw.
    for accepted in (0, 1, 0xFFFFFFFF):
        regions = model_common({0xC8: 0, 0xBC: MOTION}, effect_globals())
        vectors.append(run(0x663F1C, 135, regions, rets={0x7BA468: [accepted]}, ecx=OBJ))
    for kind in (0, 1, 2, 3, 4):
        for motion in (0, MOTION):
            regions = model_common({0xC8: kind, 0xBC: motion, 0xCC: 2, 0xD0: 5}, effect_globals(stamp=7), extra=light_words())
            vectors.append(run(0x663F1C, 135, regions, rets={0x7BA468: [1], 0x816EEC: [1, 1]}))
    regions = model_common({0xC8: 3, 0xBC: MOTION, 0xCC: 2, 0xD0: 5}, effect_globals(stamp=1), extra=light_words())
    vectors.append(run(0x663F1C, 135, regions, rets={0x7BA468: [1], 0x816EEC: [1, 0]}))
    # The effect update.
    for kind in (0, 1, 4, 0xFFFFFFFF):
        vectors.append(run(0x663FA4, 287, model_common({0xC8: kind}, effect_globals(), extra=light_words())))
    for stamp in (7, 8):
        for handles in (True, False):
            for lights in (True, False):
                regions = model_common({0xC8: 2}, effect_globals(stamp=stamp, handles=handles, lights=lights), extra=light_words())
                vectors.append(run(0x663FA4, 287, regions))
    for count, first, flags in ((0, 0, []), (1, 0x10, [1]), (3, 0x10, [1, 1, 1]), (3, 0x10, [1, 0, 1]), (3, 0xFFFE, [0x100, 1, 1]), (3, 0xFFFF, [1, 0x101, 0xFF]), (0xFFFFFFFF, 0x10, [0]), (2, 0x7FFFFFFF, [1, 0]),
                                  (5, 0x10000, [1, 1, 1, 1, 0])):
        for stamp in (7, 8):
            regions = model_common({0xC8: 3, 0xCC: count, 0xD0: first}, effect_globals(stamp=stamp), extra=light_words())
            vectors.append(run(0x663FA4, 287, regions, rets={0x816EEC: flags or [1]}))
    for handles, lights in ((False, False), (True, False), (False, True)):
        regions = model_common({0xC8: 3, 0xCC: 2, 0xD0: 3}, effect_globals(stamp=9, handles=handles, lights=lights), extra=light_words())
        vectors.append(run(0x663FA4, 287, regions, rets={0x816EEC: [1, 0]}))
    regions = model_common({0xC8: 3, 0xCC: 2, 0xD0: 3}, effect_globals(stamp=7, handles=True, lights=True, extra={G_MODEL_SECOND: 0}), extra=light_words())
    vectors.append(run(0x663FA4, 287, regions, rets={0x816EEC: [1, 1]}))
    regions = model_common({0xC8: 3, 0xCC: 2, 0xD0: 3}, effect_globals(stamp=7, handles=True, lights=True, extra={G_MODEL_THIRD: 0}), extra=light_words())
    vectors.append(run(0x663FA4, 287, regions, rets={0x816EEC: [1, 1]}))
    # The kind 2 update.
    for stamp in (7, 8):
        for handles in (True, False):
            regions = model_common({0xC8: 2}, effect_globals(stamp=stamp, handles=handles))
            vectors.append(run(0x6640C4, 96, regions))
    # The ends.
    for kind in (0, 1, 2, 3, 4):
        for handles in (True, False):
            vectors.append(run(0x664124, 32, model_common({0xC8: kind}, effect_globals(handles=handles))))
    for handles in (True, False):
        vectors.append(run(0x664144, 36, model_common({}, effect_globals(handles=handles))))
        vectors.append(run(0x664168, 21, model_common({}, effect_globals(handles=handles))))
    vectors.append(run(0x664144, 36, model_common({}, effect_globals(extra={G_MODEL_SECOND: 0}))))
    vectors.append(run(0x664144, 36, model_common({}, effect_globals(extra={G_MODEL_THIRD: 0}))))
    for motion in (0, MOTION, 0xFFFFFFFF):
        vectors.append(run(0x664180, 16, model_common({0xBC: motion}, effect_globals())))
    return vectors


def model_kind_vectors():
    """0x00664190, 0x006642FC, 0x00664314, 0x00664328 and 0x006643A4."""
    vectors = kind_load_vectors()
    # The factory.
    for alloc in (NEW, 0):
        regions = [(NEW, blob(0xE0)), parent_region(), model_vtable(), globals_region({G_ARCHIVE: ARCHIVE}), (MOTION, blob(0x10, {4: 9})), frame()] + tables()
        rets = {0x5CABA4: [alloc], 0x82E900: [abs_bits(1)], 0x5B8610: [0xA0006], 0x5B8638: [MOTION], 0x509590: [0x7777]}
        vectors.append(run(0x664328, 124, regions, rets=rets, stack=[SPAWN]))
    # The constructor: every kind, the clamp of an out of range kind, the effect id sign.
    for setting in (0, 1, 2, 3, 4, 0xFFFFFFFF, 0x80000000, 0xFFFFFFFC):
        for effect in (None, 0x20, 0xFFFFFFFF):
            cells = {} if effect is None else {TABLES + 12 + 24 * min(max(abs(setting - (1 << 32) if setting & 0x80000000 else setting), 0), 3): effect}
            regions = [(NEW, blob(0xE0, {0x84: setting, 0x88: 0x00030005})), parent_region(), model_vtable(), globals_region({G_ARCHIVE: ARCHIVE}), (MOTION, blob(0x10, {4: 9})), frame()] + tables(cells)
            rets = {0x5CABA4: [NEW], 0x82E900: [abs_bits(setting)], 0x5B8610: [0xA0007], 0x5B8638: [MOTION], 0x509590: [0x8888]}
            vectors.append(run(0x6643A4, 287, regions, rets=rets, ecx=NEW, stack=[PARENT, SPAWN]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The spawner.

def spawner_object(cells=None):
    """A spawner: the real vtable, the position, the settings and the kind."""
    cell = {0: SPAWNER_VT, 0x38: 1.5, 0x3C: -2.5, 0x40: 3.5, 0x60: 0x7654, 0x84: 5, 0x88: 1, 0xB0: 0.0, 0xB8: 0, 0xBC: 0}
    cell.update(cells or {})
    return (OBJ, blob(0xC8, cell))


def spawner_common(cells=None, globals_cells=None, handles=5, extra=(), frame_value=7, table_cells=None, with_tables=True):
    """The spawner object, its vtable, the globals, the handles, the tables and the frame counter."""
    base = {}
    base.update(globals_cells or {})
    return [spawner_object(cells), image(SPAWNER_VT, 0x40), globals_region(base), handle_vtable(), frame(frame_value), parent_region()] + handle_objects(handles) + (tables(table_cells) if with_tables else []) + list(extra)


def spawner_vectors():
    """0x006644EC, 0x00664564, 0x0066466C, 0x006646A4, 0x006646C0, 0x006648B4 and 0x00664978."""
    vectors = []
    for alloc in (NEW, 0):
        regions = [(NEW, blob(0xC8)), image(SPAWNER_VT, 0x40), globals_region({G_ARCHIVE: ARCHIVE}), frame(), parent_region()] + tables()
        rets = {0x5CABA4: [alloc], 0x82E900: [abs_bits(1)], 0x5B8610: [0xA0010]}
        vectors.append(run(0x6644EC, 120, regions, rets=rets, stack=[SPAWN]))
    for kind_word in (0, 1, 2, 3, 0xFFFFFFFF, 0x7FFFFFFF, 0x80000000):
        for sound in (5, 0, 0xFF, 0x100, 0xFFFFFFFF, 0x80000000):
            regions = [(NEW, blob(0xC8, {0x84: sound, 0x88: kind_word})), image(SPAWNER_VT, 0x40), globals_region({G_ARCHIVE: ARCHIVE}), frame(), parent_region()] + tables()
            rets = {0x82E900: [abs_bits(kind_word)], 0x5B8610: [0xA0011]}
            vectors.append(run(0x664564, 262, regions, rets=rets, ecx=NEW, stack=[SPAWN]))
    for archive in (0, ARCHIVE):
        for kind in (0, 1, 2):
            regions = [spawner_object({0xBC: kind}), globals_region({G_ARCHIVE: archive, G_TEXTURES: TEXTURES}), frame(), parent_region()] + tables()
            vectors.append(run(0x66466C, 53, regions, rets={0x5B8610: [0xA0012]}))
    # The emitter spawn.
    for kind in (0, 1, 2):
        for archive in (ARCHIVE, 0):
            emitters = [(EMITTERS[k], blob(0x250)) for k in range(16)]
            regions = spawner_common({0xBC: kind}, {G_ARCHIVE: archive, G_TEXTURES: TEXTURES}, 0, emitters, table_cells={0x9C8D70: 0xFFFFFFFF})
            rets = {0x5B8610: [0xB000 + k for k in range(16)], 0x5CABA4: EMITTERS[:15] + [0]}
            vectors.append(run(0x6646C0, 497, regions, rets=rets))
    regions = spawner_common({0xBC: 2, 0x38: 0.0, 0x3C: 0.0, 0x40: 0.0, 0x60: 0}, {G_ARCHIVE: ARCHIVE, G_TEXTURES: 0}, 0, [(EMITTERS[k], blob(0x250)) for k in range(16)])
    vectors.append(run(0x6646C0, 497, regions, rets={0x5B8610: [0xB100], 0x5CABA4: EMITTERS}))
    return vectors


def spawner_sound_vectors():
    """0x006646A4, 0x006648B4 and 0x00664978."""
    vectors = []
    # The draw calls the real sound handlers through the vtable.
    for kind in (0, 1, 2):
        for stamp in (7, 8):
            regions = spawner_common({0xBC: kind}, {G_SPAWNER_FIRST: HANDLES[0], G_SPAWNER_SECOND: HANDLES[1], G_SPAWNER_STAMP: stamp, G_SOUND[1]: 0x41, G_SOUND[2]: 0x42}, with_tables=False)
            vectors.append(run(0x6646A4, 26, regions))
    # The sound play and stop.
    for kind in (0, 1, 2, 3, 0xFFFFFFFF):
        for stamp in (7, 8):
            for handles in ((HANDLES[0], HANDLES[1]), (0, HANDLES[1]), (HANDLES[0], 0), (0, 0)):
                cells = {G_SPAWNER_FIRST: handles[0], G_SPAWNER_SECOND: handles[1], G_SPAWNER_STAMP: stamp, G_SOUND[1]: 0x41, G_SOUND[2]: 0x42}
                vectors.append(run(0x6648B4, 194, spawner_common({0xBC: kind}, cells, with_tables=False)))
                vectors.append(run(0x664978, 68, spawner_common({0xBC: kind}, cells, with_tables=False)))
    return vectors
