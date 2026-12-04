"""Batch 193 (tag b): the model field object family at 0x00617C98..0x00618AE4.

Constructors and destructors on the vtables 0x00B26300, 0x00B26460, 0x00B265C0, 0x00B261A0, 0x00B25EE0 and
0x00B267C0, the model draw step, the break effect spawner, the effect archive loader and the hit forwarders.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, X87_DOUBLE, dword, fill, scenario  # noqa: E402

OBJECT = 0x40200000
OBJECT_SIZE = 0x400
TABLE = 0x40220000
MANAGER = 0x40230000
MODEL1, MODEL2, MODEL3 = 0x40240000, 0x40241000, 0x40242000
RECORD = 0x40250000
ENTITY = 0x40260000
INDEX_TABLE = 0x40270000
FPU = {"fpcw": X87_DOUBLE}

IDS = 0x009C4B3C
ID_REGION_SIZE = 0x28
PARENT = 0x00ACA350
GLOBAL_TABLE = 0x00A8EB3C
GLOBAL_MODEL = 0x00A8EB40
SLOT_TARGET = 0x0061788C
VTABLE = 0x00B26300
VTABLE_SLOT = VTABLE + 0x144


def bits(value):
    """The raw dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def image(size, seed=0xEE, **cells):
    """A recognizable region body with dword cells named xOFFSET (hex)."""
    data = bytearray(fill(size, seed))
    for name, value in cells.items():
        struct.pack_into("<I", data, int(name[1:], 16), value & 0xFFFFFFFF)
    return bytes(data)


def ids_region(**cells):
    """The id and height globals at 0x009C4B3C..0x009C4B63, cells named xADDRESS."""
    data = bytearray(fill(ID_REGION_SIZE, 0x5A))
    for name, value in cells.items():
        struct.pack_into("<I", data, int(name[1:], 16) - IDS, value & 0xFFFFFFFF)
    return IDS, bytes(data)


def dword_region(address, value):
    """One global dword."""
    return address, dword(value)


def manager_region(table=TABLE, manager=MANAGER):
    """The two globals at 0x00A8EB3C (resource table) and 0x00A8EB40 (model manager)."""
    return GLOBAL_TABLE, dword(table) + dword(manager)


def field_stubs(models=(0x40500000,), textures=(0x40600000,)):
    """The callees every constructor reaches."""
    return [Stub(0x0064DF84, args=2, regs=("ecx",), pop=8), Stub(0x007B9A88, args=2, regs=("ecx",), pop=8),
            Stub(0x007B4F54, regs=("ecx",)), Stub(0x005B8610, args=1, regs=("ecx",), pop=4, ret=list(models)),
            Stub(0x005B8624, args=1, regs=("ecx",), pop=4, ret=list(textures))]


def constructor_vectors(read):
    """The seven constructors, direct and through their callers."""
    vectors = []
    entries = [(0x00617C98, 35), (0x00617CBC, 231), (0x00617E1C, 35), (0x00618638, 45), (0x006183E4, 35),
               (0x00618408, 231), (0x00618560, 45)]
    cases = [
        # argument, position, height offset, parent, model, textures
        (0x40300000, (1.5, -2.25, 100.0), 4.5, 0x40310000, 0x40500000, 0x40600000),
        (0x00000000, (0.0, 0.0, 0.0), 0.0, 0x00000000, 0x00000000, 0x00000000),
        (0xFFFFFFFF, (-1e30, 3e38, -0.0), -8.0, 0x7FFFFFF0, 0x40500010, 0x40600020),
        (0x12345678, (123456.0, float("inf"), 1e-20), 1e10, 0x40310040, 0x40500020, 0x40600040),
        (0x00000001, (0.1, 0.2, 0.3), -0.1, 0x40310080, 0x80000000, 0xFFFFFFFF),
    ]
    for entry, size in entries:
        for k, (argument, (x, y, z), height, parent, model, textures) in enumerate(cases):
            body = bytearray(image(OBJECT_SIZE, 0xE0 + k))
            struct.pack_into("<3f", body, 0x38, x, y, z)
            struct.pack_into("<3I", body, 0x74, 0xA1A1A1A1, 0xB2B2B2B2, 0xC3C3C3C3)
            struct.pack_into("<I", body, 0x24, 0xD4D4D4D4)
            struct.pack_into("<I", body, 0x34, 0xE5E5E5E5)
            ids = ids_region(**{f"x{IDS + 4 * i:X}": 0x11110000 + 0x1111 * (i + k) for i in range(7)},
                             **{f"x{IDS + 0x20:X}": bits(height)})
            table = image(12, 0x77, x0=0x21212121, x4=0x32323232, x8=0x43434343)
            vectors.append(scenario(
                read, entry, size,
                [(OBJECT, bytes(body)), ids, dword_region(PARENT, parent), manager_region(), (TABLE, table)],
                field_stubs([model], [textures]), ecx=OBJECT, stack=[argument], registers=FPU, models=[model],
                textures=[textures]))
    return vectors


def draw_vectors(read):
    """0x00617E40: draws the model, its second and its third part."""
    vectors = []
    stubs = [Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
             Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1), Stub(0x0082DA80), Stub(0x0082DBAC),
             Stub(0x0082DAB0)]
    cases = [
        # manager, state word, angle
        (MANAGER, 0x0000, 0x4000),
        (MANAGER, 0x0001, 0x4000),
        (MANAGER, 0xFFFF, 0x1234),
        (MANAGER, 0x8000, 0),
        (MANAGER, 0x0100, 0xFFFFFFFF),
        (0, 0x0000, 0x4000),
        (0, 0x0001, 0x4000),
        (MANAGER, 0x0000, 0xC000),
    ]
    for manager, state, angle in cases:
        body = bytearray(image(OBJECT_SIZE, 0xE1))
        struct.pack_into("<3f", body, 0x38, 1.0, 2.0, 3.0)
        struct.pack_into("<I", body, 0x24, 0x40700000)
        struct.pack_into("<I", body, 0x34, MODEL1)
        struct.pack_into("<I", body, 0x60, angle)
        struct.pack_into("<H", body, 0x32E, state)
        model1 = bytearray(image(0x40, 0xA1, x4=0x40801000, x2c=MODEL2))
        struct.pack_into("<3f", model1, 8, -1.0, 0.5, 9.0)
        model2 = bytearray(image(0x40, 0xA2, x4=0x40802000, x30=MODEL3))
        struct.pack_into("<3f", model2, 8, 4.0, 5.0, 6.0)
        model3 = bytearray(image(0x40, 0xA3, x4=0x40803000))
        struct.pack_into("<3f", model3, 8, 7.0, 8.0, -9.5)
        regions = [(OBJECT, bytes(body)), (MODEL1, bytes(model1)), (MODEL2, bytes(model2)), (MODEL3, bytes(model3)),
                   dword_region(GLOBAL_MODEL, manager)]
        vectors.append(scenario(read, 0x00617E40, 169, regions, stubs, ecx=OBJECT))
    return vectors


def activation_vectors(read):
    """0x00617EEC: flags the entity's table slot and broadcasts subcommand 0x67."""
    vectors = []
    stubs = [Stub(0x007B5038, args=1, regs=("ecx",), pop=4, deref=[(0, 4)], relative=True),
             Stub(0x008003E0, regs=("ecx",), deref=[("ecx", 16)], relative=True)]
    constant = bits(0.75)
    cases = [
        # id, entity pointer, entity index word
        (0x1000, ENTITY, 0),
        (0x1001, ENTITY, 5),
        (0xFFFF, ENTITY, 0x0B9F),
        (0x2345, ENTITY, 0x0BA0),
        (0x2345, ENTITY, 0xFFFF),
        (0x2345, ENTITY, 0x8000),
        (0x2345, ENTITY, 0x7FFF),
        (0x0FFF, ENTITY, 5),
        (0x0000, ENTITY, 5),
        (0x1000, 0, 5),
        (0x0800, 0, 0),
        (0x4000, ENTITY, 0x0B9E),
    ]
    for identifier, entity, index in cases:
        body = bytearray(image(OBJECT_SIZE, 0xE2))
        struct.pack_into("<H", body, 0x1C, identifier)
        struct.pack_into("<I", body, 0x80, entity)
        struct.pack_into("<I", body, 0x84, 0x55667788)
        record = bytearray(image(0x40, 0xB1))
        struct.pack_into("<H", record, 4, index)
        table = bytearray(0xBA0 * 4)
        for slot in range(0xBA0):
            struct.pack_into("<HH", table, 4 * slot, 0xF000 ^ slot, 0x0A00 + slot)
        regions = [(OBJECT, bytes(body)), (ENTITY, bytes(record)), (INDEX_TABLE, bytes(table)),
                   dword_region(0x00AB02BC, INDEX_TABLE), dword_region(0x00AAFCA0, 0x01020304),
                   dword_region(0x00A9C4F4, 0xA0B0C0D0), dword_region(0x00930538, constant)]
        vectors.append(scenario(read, 0x00617EEC, 243, regions, stubs, ecx=OBJECT, stack=[0x1111, 0x2222],
                                registers=FPU, st0=constant))
    return vectors


def state_record_vectors(read, entry, size, with_event):
    """0x00617FE0 / 0x00618590: the record handlers that mark the object ready."""
    vectors = []
    stubs = [Stub(SLOT_TARGET, regs=("ecx",)), Stub(0x008113BC, args=1)]
    if with_event:
        stubs.append(Stub(0x005C9874, args=3))
    cases = [
        # record word, notify, object state, flags word
        (0x0001, 1, 0x0000, 0x0000),
        (0x0001, 0, 0x0000, 0x1234),
        (0x0001, 0x100, 0x0005, 0xFFFE),
        (0xFFFF, 1, 0x0000, 0x0000),
        (0x0000, 1, 0x0000, 0x0000),
        (0x0002, 0, 0x0000, 0x0000),
        (0x8001, 1, 0x0000, 0x0000),
        (0x0001, 0xFFFFFFFF, 0xFFFF, 0x8000),
        (0x0001, 0x80000000, 0x0000, 0x0001),
    ]
    for word, notify, state, flags in cases:
        body = bytearray(image(OBJECT_SIZE, 0xE3))
        struct.pack_into("<I", body, 0, VTABLE)
        struct.pack_into("<H", body, 0x32E, state)
        struct.pack_into("<H", body, 8, flags)
        record = image(0x10, 0xB2)
        record = struct.pack("<H", word) + record[2:]
        regions = [(OBJECT, bytes(body)), (RECORD, record), (VTABLE_SLOT, dword(SLOT_TARGET))]
        vectors.append(scenario(read, entry, size, regions, stubs, ecx=OBJECT, stack=[RECORD, notify]))
    return vectors


def spawn_vectors(read):
    """0x0061802C: spawns the two break effects and plays the sound."""
    vectors = []
    first_table = read(0x009304E0, 0x4C)
    second_table = read(0x00930480, 0x4C)
    custom_a = bytes((0x31 + 7 * k) & 0xFF for k in range(0x4C))
    custom_b = bytes((0xC8 - 5 * k) & 0xFF for k in range(0x4C))
    cases = [
        # state, class id, allocations, tables
        (0x0000, 0x1, [0x40310000, 0x40320000], (first_table, second_table)),
        (0x0001, 0x1, [0x40310000, 0x40320000], (first_table, second_table)),
        (0xFFFF, 0x2, [0x40310000, 0x40320000], (custom_a, custom_b)),
        (0x0002, 0x777, [0x40310000, 0x40320000], (custom_a, custom_b)),
        (0x0000, 0x777, [0, 0x40320000], (first_table, second_table)),
        (0x0000, 0x777, [0x40310000, 0], (custom_a, second_table)),
        (0x0000, 0x3, [0, 0], (first_table, custom_b)),
        (0x8000, 0x4, [0x40310000, 0x40320000], (first_table, second_table)),
    ]
    for state, class_id, allocations, (table_a, table_b) in cases:
        body = bytearray(image(OBJECT_SIZE, 0xE4))
        struct.pack_into("<I", body, 4, class_id)
        struct.pack_into("<3I", body, 0x38, 0x3F800000, 0xC0000000, 0x40490FDB)
        struct.pack_into("<H", body, 0x32E, state)
        resources = image(12, 0x66, x0=0x0A0A0A0A, x4=0x0B0B0B0B, x8=0x0C0C0C0C)
        stubs = [Stub(0x005B8610, args=1, regs=("ecx",), pop=4, ret=[0x50000001, 0x50000002]),
                 Stub(0x005B8624, args=1, regs=("ecx",), pop=4, ret=[0x60000001, 0x60000002]),
                 Stub(0x0050B510, args=2), Stub(0x005CABA4, args=1, ret=allocations),
                 Stub(0x006441F4, args=2, regs=("ecx",), pop=8, deref=[(1, 0x4C)]),
                 Stub(0x0064DE10, regs=("ecx",))]
        regions = [(OBJECT, bytes(body)), (0x009304E0, table_a), (0x00930480, table_b), dword_region(0x009C4B54, 0x777),
                   manager_region(), (TABLE, resources), dword_region(PARENT, 0x40330000)]
        vectors.append(scenario(read, 0x0061802C, 707, regions, stubs, ecx=OBJECT, registers=FPU,
                                allocated=allocations, models=[0x50000001, 0x50000002], textures=[0x60000001, 0x60000002]))
    return vectors


def destructor_vectors(read):
    """0x006184F0 and the destructors and deleting destructors at 0x00618510..0x00618940."""
    vectors = []
    free = Stub(0x005C2F74, args=1)
    vectors.append(scenario(read, 0x006184F0, 31, [(0x00A8EB30, fill(0x0C, 0x42))]))
    vectors.append(scenario(read, 0x006184F0, 31, [(0x00A8EB30, bytes(0x0C))]))

    for entry, size, parent in ((0x00618510, 77, 0x00617784), (0x006185E8, 77, 0x0061758C)):
        vectors.append(scenario(read, entry, size, [(OBJECT, image(OBJECT_SIZE, 0xE5))], [Stub(parent, regs=("ecx",))],
                                ecx=OBJECT))
    vectors.append(scenario(read, 0x00618940, 102, [(OBJECT, image(OBJECT_SIZE, 0xE6))],
                            [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)), Stub(0x0078638C, regs=("ecx",))],
                            ecx=OBJECT))
    for entry, size, parent in ((0x006188D4, 33, 0x00617784), (0x006188F8, 33, 0x0061758C)):
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(scenario(read, entry, size, [(OBJECT, image(OBJECT_SIZE, 0xE7))],
                                    [Stub(parent, regs=("ecx",)), free], ecx=OBJECT, stack=[flags]))
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x0061891C, 33, [(OBJECT, image(OBJECT_SIZE, 0xE8))],
                                [Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)),
                                 Stub(0x0078638C, regs=("ecx",)), free], ecx=OBJECT, stack=[flags]))
    return vectors


def archive_vectors(read):
    """0x00618668: loads the effect model archive and the three texture archives for the current area."""
    vectors = []
    cases = [
        # region, mode, allocations
        (0, 0x00, [0x40400000, 0x40220000]),
        (0, 0x10, [0x40400000, 0x40220000]),
        (2, 0x11, [0x40400000, 0x40220000]),
        (1, 0x00, [0x40400000, 0x40220000]),
        (1, 0x10, [0x40400000, 0x40220000]),
        (1, 0x15, [0x40400000, 0x40220000]),
        (1, 0x16, [0x40400000, 0x40220000]),
        (1, 0x21, [0x40400000, 0x40220000]),
        (1, 0x11, [0x40400000, 0x40220000]),
        (1, 0x13, [0x40400000, 0x40220000]),
        (1, 0x14, [0x40400000, 0x40220000]),
        (1, 0x20, [0x40400000, 0x40220000]),
        (1, 0x12, [0x40400000, 0x40220000]),
        (1, 0x22, [0x40400000, 0x40220000]),
        (1, 0xFFFFFFFF, [0x40400000, 0x40220000]),
        (1, 0x10, [0, 0x40220000]),
        (1, 0x11, [0, 0x40220000]),
        (1, 0x00, [0, 0x40220000]),
        (0, 0x00, [0, 0x40220000]),
        (0xFFFFFFFF, 0x10, [0x40400000, 0x40220000]),
    ]
    for region, mode, allocations in cases:
        stubs = [Stub(0x00807AC0, ret=mode), Stub(0x008581C5, args=1, ret=allocations),
                 Stub(0x005B7A84, args=5, regs=("ecx",), pop=0x14),
                 Stub(0x008009DC, args=1, ret=[0x70000001, 0x70000002, 0x70000003])]
        regions = [dword_region(0x009F9860, region), (GLOBAL_TABLE, dword(0x11111111) + dword(0x22222222)),
                   (TABLE, image(12, 0x44))]
        vectors.append(scenario(read, 0x00618668, 620, regions, stubs, mode=mode, allocated=allocations,
                                texts=[0x70000001, 0x70000002, 0x70000003]))
    return vectors


def forwarder_vectors(read):
    """The hit forwarders at 0x006189A8..0x00618A44."""
    vectors = []
    states = (0x0000, 0x0001, 0xFFFF, 0x8000, 0x0100)
    for state in states:
        body = bytearray(image(OBJECT_SIZE, 0xE9))
        struct.pack_into("<H", body, 0x32E, state)
        regions = [(OBJECT, bytes(body))]
        vectors.append(scenario(read, 0x006189A8, 32, regions, [Stub(0x00772E60, args=2, regs=("ecx",), pop=8, ret=0x55)],
                                ecx=OBJECT, stack=[0x40001000, 0xFFFFFFF0], returned=0x55))
        constant = bits(-3.5)
        technique = bits(12.25)
        regions = [(OBJECT, bytes(body)), dword_region(0x00930810, constant)]
        vectors.append(scenario(read, 0x006189C8, 51, regions,
                                [Stub(0x00773AFC, args=6, regs=("ecx",), pop=0x18, ret=technique, st0=True)],
                                ecx=OBJECT, stack=[0x40001000, 0x40002000, 3, bits(7.5), 0xAAAAAAAA, 0xBBBBBBBB],
                                registers=FPU, st0=constant if state == 0 else technique, technique=technique))
        vectors.append(scenario(read, 0x006189FC, 36, [(OBJECT, bytes(body))],
                                [Stub(0x0077758C, args=3, regs=("ecx",), pop=0xC, ret=0x66)],
                                ecx=OBJECT, stack=[0x40001000, 0x40002000, 4], returned=0x66))
        vectors.append(scenario(read, 0x00618A20, 36, [(OBJECT, bytes(body))],
                                [Stub(0x007775EC, args=3, regs=("ecx",), pop=0xC, ret=0x77)],
                                ecx=OBJECT, stack=[0x40001000, 0x40002000, 5], returned=0x77))
    vectors.append(scenario(read, 0x00618A44, 3, [(OBJECT, image(0x40, 0xEA))], ecx=OBJECT, stack=[1, 2]))
    return vectors


def generate(read):
    """Write every fixture of this batch."""
    write("00617C98_constructors.json", constructor_vectors(read))
    write("00617E40_draw_and_activation.json", draw_vectors(read) + activation_vectors(read)
          + state_record_vectors(read, 0x00617FE0, 74, False) + state_record_vectors(read, 0x00618590, 88, True))
    write("0061802C_break_effects.json", spawn_vectors(read))
    write("006184F0_destructors.json", destructor_vectors(read))
    write("00618668_effect_archives.json", archive_vectors(read))
    write("006189A8_forwarders.json", forwarder_vectors(read))
