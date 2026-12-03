"""Batch 210, tag av: 0x0064A424..0x0064B5E4, the rule-flag helpers and the four selector panel classes.

The rule flag words (0x0064A424, 0x0064A650, 0x0064A668 and the variant mask functions 0x0064AA88..0x0064AB74), the panel classes of
vtables 0xB301E0, 0xB30240, 0xB302A0 and 0xB30300 (factories no function table lists at 0x0064A8DC, 0x0064AD68, 0x0064B058 and
0x0064B3AC, constructors, steps, draws, text windows and debug texts) and the small window helpers between them.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

FPU = {"fpcw": 0x027F}
OBJ = 0x40200000
WIN = 0x40300000
WIN2 = 0x40310000
VTABLE = 0x40800000
ARCH = 0x40400000
MODELS = 0x40410000
MOTIONS = 0x40420000
MOTION_REC = 0x40430000
ARCH2_MOTION = 0x40440000
PLAYER = 0x40500000
RECORD = 0x40510000

GATE_TARGET = 0x7BA468
SLOT_TARGET = 0x7BA500

FLAGS = 0xA8F4FC
MASK = 0xA8F500
SESSION = 0xAAFDB8
UNLOCK = 0xA9CD68
TEXTURES = 0xA8F430
INTERFACE = 0xA8F434
ARCHIVE_GLOBAL = 0xA8F514
PARENT = 0xACA350
LOCAL = 0xA95624
PLAYER_WORD = 0xAAE6D4


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with (offset: dword) cells; a ("h", value) cell is a word."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple):
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def at(base, size, cells, seed=0xEE):
    """A global region at base whose cells are keyed by absolute address."""
    return (base, blob(size, {a - base: v for a, v in cells.items()}, seed))


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def bits(value):
    """The dword of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def generate(read):
    """Write the four fixtures."""
    write("0064A424_menu_rule_flags.json", flag_vectors(read))
    write("0064A6D0_menu_rule_panel_windows.json", window_vectors(read))
    write("0064A8DC_menu_rule_panel_builders.json", builder_vectors(read))
    write("0064AB90_menu_rule_panel_steps.json", step_vectors(read))
    write("0064ABE8_menu_rule_panel_draws.json", draw_vectors(read))


# ----------------------------------------------------------------------------------------------------------------------
# The rule flags.

def quest(*values):
    """The quest flag reader."""
    return Stub(0x6BB254, args=1, ret=list(values))


def flag_world(read, session, flags=0xEEEEEEEE, mask=0x5A5A5A5A, unlock=0, table=False):
    """The rule flag words, the session mode, the unlock-all global and optionally the variant table."""
    world = [at(0xA8F4F0, 0x20, {FLAGS: flags, MASK: mask}, 0x5A), at(0xAAFDB0, 0x10, {SESSION: session}, 0x5B),
             at(0xA9CD60, 0x10, {UNLOCK: unlock}, 0x5C)]
    if table:
        world.append(image(read, 0x936160, 0xBC))
    return world


def flag_vectors(read):
    """The rule flag functions."""
    vectors = []
    mode_eleven = Stub(0x694CC8, ret=[0])
    build = lambda value: Stub(0x6DC358, ret=[value])

    def pattern(count, bit):
        return [(bit >> k) & 1 for k in range(count)]

    # 0x0064A650: the unlock test.
    for unlock in (0, 1, 0x80000000):
        for rule in (0x21B, 0x1F9, 0):
            for answer in (0, 1, 7):
                if unlock and answer != 1:
                    continue
                vectors.append(scenario(read, 0x64A650, 24, flag_world(read, 0, unlock=unlock), [quest(answer)],
                                        registers={"eax": rule}, argument=rule, quest_flags=[answer]))

    # 0x0064A668: the online rule flags.
    for combo in range(8):
        for unlock in (0, 5):
            if unlock and combo not in (0, 5):
                continue
            answers = pattern(3, combo)
            vectors.append(scenario(read, 0x64A668, 104, flag_world(read, 1, flags=0x12345678, unlock=unlock),
                                    [quest(*answers), mode_eleven], quest_flags=answers))

    # 0x0064A424 and its alternate entry 0x0064A428: the rule flags by session mode and rule mode.
    def apply(entry, session, mode, answers, unlock=0, build_mode=0, flags=0xEEEEEEEE, mask=0x5A5A5A5A):
        extra = {"quest_flags": answers, "build_mode": [build_mode]}
        stubs = [quest(*answers), mode_eleven, build(build_mode)]
        if entry == 0x64A424:
            vectors.append(scenario(read, entry, 554, flag_world(read, session, flags, mask, unlock), stubs, stack=[mode], **extra))
        else:
            vectors.append(scenario(read, entry, 554, flag_world(read, session, flags, mask, unlock), stubs, registers={"eax": mode},
                                    argument=mode, **extra))

    for combo in range(8):
        apply(0x64A424, 0, 0, pattern(3, combo))
    apply(0x64A424, 0, 0, pattern(3, 5), unlock=1, flags=0, mask=0xFFFFFFFF)
    apply(0x64A424, 0, 2, pattern(3, 6), flags=0xFFFFFFFF, mask=0)
    for mode, count in ((0, 3), (1, 1), (2, 2)):
        for combo in range(1 << count):
            apply(0x64A424, 1, mode, pattern(count, combo))
            apply(0x64A428, 1, mode, pattern(count, combo), flags=0xFFFFFFFF, mask=0x0F0F0F0F)
    for mode in (3, 0xFFFFFFFF, 0x80000000):
        apply(0x64A424, 1, mode, [1, 1, 1])
    apply(0x64A424, 1, 0, [1, 1, 1], unlock=3, flags=0, mask=0)
    apply(0x64A424, 1, 2, [0, 0], unlock=3)
    for build_mode in (0, 1, 2):
        for combo in (0, 31, 21, 10, 1, 16, 4):
            apply(0x64A424, 2, 7, pattern(5, combo), build_mode=build_mode)
        apply(0x64A428, 2, 7, pattern(5, 19), build_mode=build_mode, flags=0xFFFFFFFF, mask=0xA5A5A5A5)
    for session in (3, 0xFFFFFFFF, 0x80000000):
        apply(0x64A424, session, 1, [1, 1, 1], flags=0x1111, mask=0xDEADBEEF)

    # 0x0064AAB0, 0x0064AA88, 0x0064AB74, 0x0064AB70 and 0x0064AB00: the variant mask.
    variant = lambda identifier, category: [Stub(0x80C2DC, args=1, ret=[identifier]), Stub(0x807DC8, args=1, ret=[category])]
    for index in (0, 1, 17, 18, 35, 36, 43, 44, 45, 46):
        for category in (0, 1, 0x80000000):
            if category and index not in (0, 17, 44):
                continue
            vectors.append(scenario(read, 0x64AAB0, 77, flag_world(read, 0, table=True), variant(index + 100, category),
                                    registers={"eax": index}, argument=index, variant_ids=[index + 100], variant_category=[category]))
    for entry, size, registers in ((0x64AA88, 33, False), (0x64AB74, 27, True), (0x64AB70, 4, False)):
        for index in (0, 1, 17, 18, 35, 36, 43, 44, 45, 46):
            for category in (0, 1):
                if category and index not in (0, 17, 44):
                    continue
                for mask in (0x5A5A5A5A, 0xFFFFFFFF, 0):
                    if mask != 0x5A5A5A5A and index not in (1, 17, 18):
                        continue
                    stubs = variant(index + 100, category)
                    extra = {"variant_ids": [index + 100], "variant_category": [category]}
                    if registers:
                        vectors.append(scenario(read, entry, size, flag_world(read, 0, mask=mask, table=True), stubs, registers={"eax": index},
                                                argument=index, **extra))
                    else:
                        vectors.append(scenario(read, entry, size, flag_world(read, 0, mask=mask, table=True), stubs, stack=[index], **extra))
    vectors.append(scenario(read, 0x64AB00, 11, flag_world(read, 0, mask=0xFFFFFFFF)))
    vectors.append(scenario(read, 0x64AB00, 11, flag_world(read, 0, mask=0)))

    # 0x0064AB0C: the mask bit by session mode.
    for session in (0, 1, 2, 3, 0xFFFFFFFF):
        for index in (0, 4, 5, 8, 9, 10, 11, 12, 15, 16, 3, 35):
            if session in (3, 0xFFFFFFFF) and index not in (0, 10):
                continue
            if session == 2 and index not in (0, 8, 10, 16):
                continue
            stubs = variant(index + 100, 0) + [Stub(0x6BB100, args=1)]
            vectors.append(scenario(read, 0x64AB0C, 97, flag_world(read, session, table=True), stubs, stack=[index],
                                    variant_ids=[index + 100], variant_category=[0]))
    vectors.append(scenario(read, 0x64AB0C, 97, flag_world(read, 0, table=True), variant(108, 1) + [Stub(0x6BB100, args=1)], stack=[8],
                            variant_ids=[108], variant_category=[1]))
    vectors.append(scenario(read, 0x64AB0C, 97, flag_world(read, 1, table=True), variant(110, 1) + [Stub(0x6BB100, args=1)], stack=[10],
                            variant_ids=[110], variant_category=[1]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The windows and the small helpers.

def vtable_region():
    """The vtable of the panels: slot 9 is the gate, slot 15 the call-through target."""
    return (VTABLE, blob(0x60, {0x24: GATE_TARGET, 0x3C: SLOT_TARGET}, 0x6A))


def window_vectors(read):
    """The cursor value, the window builders, the clamps, the small helpers and the debug texts."""
    vectors = []

    # 0x0064A6D0: release the held window.
    for held in (0, WIN, 0xFFFFFFFF):
        obj = blob(0x200, {0xB0: held}, 0x5A)
        vectors.append(scenario(read, 0x64A6D0, 21, [(OBJ, obj)], [Stub(0x668638, regs=("ecx",)), Stub(0x717D48)], ecx=OBJ))

    # 0x0064A6E8: the cursor value.
    tables = [image(read, 0x936260, 0x40), image(read, 0x9362A0, 0x40), image(read, 0x936404, 0x40)]
    slots = {k: (k * 3) & 15 for k in range(0xCC, 0x150, 4)}
    slots_b = {k: (k * 5 + 1) & 15 for k in range(0xCC, 0x150, 4)}
    for session in (0, 1, 2, 3, 0xFFFFFFFF):
        shapes = [
            ("flagged", WIN, 2, 1, 1, 1, [2, 3]),
            ("flagged again", WIN, 0xFFFF, 0, 0, 0, [0]),
            ("plain no active", WIN, 0, 0, 1, 1, [1]),
            ("kind one", WIN, 0, 5, 1, 1, [1]),
            ("kind one no check", WIN, 0, 5, 1, 0, [1]),
            ("kind other", WIN, 0, 5, 2, 1, [1]),
            ("no window", 0, 0, 5, 1, 1, [1]),
        ]
        for name, held, flag, active, kind, check, slot in shapes:
            if session in (3, 0xFFFFFFFF) and name not in ("flagged", "kind one"):
                continue
            obj = blob(0x200, {0xB0: held, 0xC0: 0x77, **{k: v for k, v in slots.items()}, **{k + 0x44: v for k, v in slots_b.items()}}, 0x5A)
            window = blob(0x100, {}, 0x6A)
            window = bytearray(window)
            struct.pack_into("<H", window, 0x84, flag)
            struct.pack_into("<H", window, 0x86, kind)
            world = [(OBJ, obj), (WIN, bytes(window)), at(0xAAFDB0, 0x10, {SESSION: session}, 0x5B)] + tables
            stubs = [Stub(0x7365F4, regs=("ecx",), ret=slot), Stub(0x791B48, ret=[active]),
                     Stub(0x78FD68, regs=("ecx",), args=1, pop=4, ret=[check])]
            vectors.append(scenario(read, 0x64A6E8, 453, world, stubs, ecx=OBJ, cursor_slot=slot, active_window=[active, active],
                                    window_category=[check]))
    for slot in (0, 5, 0xF, 0x1F):
        obj = blob(0x200, {0xB0: WIN, 0xC0: 0x77, **{k: v for k, v in slots.items()}, **{k + 0x44: v for k, v in slots_b.items()}}, 0x5A)
        window = bytearray(blob(0x100, {}, 0x6A))
        struct.pack_into("<H", window, 0x84, 2)
        world = [(OBJ, obj), (WIN, bytes(window)), at(0xAAFDB0, 0x10, {SESSION: 0}, 0x5B)] + tables
        vectors.append(scenario(read, 0x64A6E8, 453, world, [Stub(0x7365F4, regs=("ecx",), ret=[slot])], ecx=OBJ, cursor_slot=[slot]))

    # 0x0064A8B0: the slot call.
    for result in (0, 0x1234, 0xFFFFFFFF):
        world = [(OBJ, blob(0x100, {0: VTABLE}, 0x5A)), vtable_region()]
        vectors.append(scenario(read, 0x64A8B0, 8, world, [Stub(SLOT_TARGET, regs=("ecx",), ret=[result])], ecx=OBJ, stack=[0x99],
                                call_007BA500=[result]))

    # 0x0064A8B8: refresh unless local.
    for kind in (0, 1, 2, 0xFFFFFFFF):
        for local in (0, 1, 0x80000000):
            if kind != 1 and local:
                continue
            for refresh in (0, 1, 0x55):
                if kind != 1 and local == 0 and refresh == 0x55:
                    continue
                stubs = [Stub(0x78B1C4, ret=[kind]), Stub(0x669508, regs=("ecx",), ret=[refresh])]
                vectors.append(scenario(read, 0x64A8B8, 35, [(OBJ, blob(0x100, {}, 0x5A)), at(0xA95620, 0x10, {LOCAL: local}, 0x5C)], stubs,
                                        ecx=OBJ, session_kind=[kind], refresh=[refresh]))

    # 0x0064AF24: the cursor sound.
    def sound(player_value, record_value, field, access):
        player = blob(0x500, {0x45C: field}, 0x5A)
        record = blob(0x100, {0xA8: access}, 0x5B)
        world = [(PLAYER, player), (RECORD, record), at(0xAAE6D0, 0x10, {PLAYER_WORD: 0xFFFFFFFF}, 0x5C)]
        stubs = [Stub(0x68CD34, regs=("ecx",), ret=[record_value]), Stub(0x814298, args=4)]
        vectors.append(scenario(read, 0x64AF24, 87, world, stubs, stack=[player_value], player_record=[record_value]))

    sound(0, RECORD, 1, 0)
    for record_value in (0, RECORD):
        for field in (0, 0x1234):
            for access in (0, 1, 2, 3, 0xFFFFFFFD):
                if (record_value == 0 or field == 0) and access not in (0, 2):
                    continue
                sound(PLAYER, record_value, field, access)

    # The selector clamps.
    for entry in (0x64B038, 0x64B38C):
        for value in (0, 1, 2, 3, 4, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0x80000001):
            vectors.append(scenario(read, entry, 31, [(OBJ, blob(0x200, {0x8C: value}, 0x5A))], ecx=OBJ))

    # 0x0064B46C: release the archive.
    for held in (0, ARCH):
        vectors.append(scenario(read, 0x64B46C, 30, [at(0xA8F510, 0x10, {ARCHIVE_GLOBAL: held}, 0x5A)], [Stub(0x4066A8, regs=("ecx",), args=1, pop=4)]))

    # The text windows.
    def window_stubs(template=0x7000, made=WIN, text=0x7100):
        return [Stub(0x73EC50, args=1, ret=[template]), Stub(0x7354FC, args=3, ret=[made]), Stub(0x792FE8, args=2, ret=[text]),
                Stub(0x735DB8, regs=("ecx",), args=4, pop=0x10), Stub(0x73608C, regs=("ecx",)), Stub(0x736458, regs=("ecx",)),
                Stub(0x791748, args=1)]

    def window_extra(made=WIN, template=0x7000, text=0x7100):
        return {"window_template": [template], "created_window": [made], "unitxt": [text]}

    for held in (0, WIN2):
        for argument in (0, 0x12345678, 0xFFFF, 0xFFFFFFFF):
            if held and argument not in (0, 0x12345678):
                continue
            obj = blob(0x200, {0xB0: held, 0xB8: 0x7777}, 0x5A)
            window = blob(0x100, {0x84: ("h", 0x0123)}, 0x6A)
            vectors.append(scenario(read, 0x64ACC0, 168, [(OBJ, obj), (WIN, window), (WIN2, window)], window_stubs(), ecx=OBJ, stack=[argument],
                                    **window_extra()))
    window_values = {0xFFFF: 0xFFFF, 0: 0, 0x0123: 0x0123}
    for entry, size in ((0x64AF7C, 188), (0x64B2D0, 188)):
        for index in (0, 1, 3, 7):
            for selector in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000):
                if index not in (0, 3) and selector not in (1, 2):
                    continue
                obj = blob(0x200, {0x8C: selector}, 0x5A)
                window = blob(0x100, {0x84: ("h", 0x0004)}, 0x6A)
                world = [(OBJ, obj), (WIN, window), image(read, 0x9363D0, 12)]
                vectors.append(scenario(read, entry, size, world, window_stubs(), ecx=OBJ, stack=[index], **window_extra()))
        for index in (0, 5):
            obj = blob(0x200, {0x8C: 1, 0xF0 + 4 * index: WIN2}, 0x5A)
            window = blob(0x100, {}, 0x6A)
            vectors.append(scenario(read, entry, size, [(OBJ, obj), (WIN, window), (WIN2, window), image(read, 0x9363D0, 12)], window_stubs(),
                                    ecx=OBJ, stack=[index], **window_extra()))

    # The debug texts.
    for selector in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 5):
        obj = blob(0x200, {0x88: selector}, 0x5A)
        vectors.append(scenario(read, 0x64AC70, 80, [(OBJ, obj)], [Stub(0x61CDB0, args=3)], ecx=OBJ))
    pointers = [0x91111111, 0x92222222, 0x93333333]
    for selector in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 5):
        obj = blob(0x200, {0x8C: selector}, 0x5A)
        world = [(OBJ, obj), (0x9C72D0, b"".join(dword(p) for p in pointers))]
        clamped = 0 if selector >= 0x80000000 else 1 if selector >= 3 else selector
        vectors.append(scenario(read, 0x64B258, 118, world, [Stub(0x61CDB0, args=2)], ecx=OBJ, debug_pointer=[pointers[clamped]]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The factories and the constructors.

def builder_vectors(read):
    """The four factories and the three constructors."""
    vectors = []

    def alloc(*values):
        return Stub(0x5CABA4, args=1, ret=list(values))

    world_globals = lambda: [at(0xACA350, 0x10, {PARENT: 0x5A5A1234}, 0x5C), (0x9C7308, struct.pack("<8I", 0x10002, 0xA8F524, 0xA8F520, 0xA8F51C, 0xA8F518, 0xA8F558, 0x936620, 0x936634))]

    # 0x0064A8DC.
    for allocation in (0, OBJ):
        for selector in (0, 1, 2, 3, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF, 0x80000001):
            if not allocation and selector != 1:
                continue
            obj = blob(0x200, {0x88: selector}, 0x5A)
            stubs = [alloc(allocation), Stub(0x66982C, regs=("ecx",), args=2, pop=8)]
            vectors.append(scenario(read, 0x64A8DC, 428, [(OBJ, obj)] + world_globals(), stubs, stack=[0x6B6B6B6B], allocations=[allocation]))

    # The second, third and fourth class factories and constructors.
    classes = [(0x64AD68, 124, 0x64ADE4, 0x66982C), (0x64B058, 124, 0x64B0D4, 0x668AD8), (0x64B3AC, 124, 0x64B428, 0x668AD8)]
    for factory, size, constructor, base in classes:
        for allocation in (0, OBJ):
            obj = blob(0x200, {0x8C: 1, 0x88: 3}, 0x5A)
            vectors.append(scenario(read, factory, size, [(OBJ, obj)] + world_globals(),
                                    [alloc(allocation), Stub(base, regs=("ecx",), args=2, pop=8)], stack=[0x7C7C7C7C], allocations=[allocation]))
        for selector in (0, 1, 2, 3, 4, 0xFFFFFFFF, 0x80000000, 0x7FFFFFFF):
            if constructor == 0x64ADE4 and selector not in (0, 0xFFFFFFFF):
                continue
            obj = blob(0x200, {0x8C: selector, 0xAC: 0x1234, 0xC0: 0x77, 0xC8: 0x78, 0x100: 0x79}, 0x5B)
            vectors.append(scenario(read, constructor, 65 if constructor != 0x64ADE4 else 69, [(OBJ, obj)] + world_globals(),
                                    [Stub(base, regs=("ecx",), args=2, pop=8)], ecx=OBJ, stack=[0x5A5A1234, 0x7C7C7C7C]))
    return vectors


# ----------------------------------------------------------------------------------------------------------------------
# The steps and the draws.

SCROLLS = [0.0, 1.5, -1.0, 3.9, 4.5, 100.25, -100.25, 1e10, -1e10, 2147483648.0, 4294967296.0, 1e-30, -0.0, float("nan"), float("inf"), -float("inf")]
COUNTS = [0, 1, 2, 5, 0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFF, 0x12C]


def interface_world(read, count, extra=(), compact=False):
    """The UI archive with its model and motion tables and the scroll constants."""
    size = 0x40 if compact else 0x100
    models = blob(0x20 if compact else 0x100, {k: 0x70000000 + k for k in range(0, 0x20 if compact else 0x100, 4)}, 0x6A)
    motions = bytearray(blob(size, {k: 0x71000000 + k for k in range(0, size, 4)}, 0x6B))
    struct.pack_into("<I", motions, 0x3C, MOTION_REC)
    struct.pack_into("<I", motions, 0x34, 0x71000034)
    return [(ARCH, blob(0x434 if compact else 0x440, {0x42C: MODELS, 0x430: MOTIONS}, 0x6C)), (MODELS, models), (MOTIONS, bytes(motions)),
            (MOTION_REC, blob(0x10, {4: count}, 0x6D)), at(0xA8F430, 0x10, {TEXTURES: 0x40600000, INTERFACE: ARCH}, 0x5E),
            image(read, 0x9363F4, 4), image(read, 0x936388, 0x20)] + list(extra)


def step_vectors(read):
    """The four steps."""
    vectors = []
    base_stub = {0x64AB90: Stub(0x6698E0, regs=("ecx",)), 0x64AE2C: Stub(0x6698E0, regs=("ecx",)),
                 0x64B118: Stub(0x669048, regs=("ecx",)), 0x64B48C: Stub(0x669048, regs=("ecx",))}

    # 0x0064AB90, 0x0064AE2C, 0x0064B118, 0x0064B48C: the scroll wrap.
    for entry, size, offset in ((0x64AB90, 86, 0xC8), (0x64AE2C, 101, 0xC8), (0x64B118, 126, 0x100), (0x64B48C, 124, 0x100)):
        for count in COUNTS:
            if entry == 0x64AB90:
                wanted = SCROLLS if count == 5 else [0.0, 3.9, 1e10, float("nan"), -1.0, float("inf")] if count in (0, 1) else [0.0, 3.9, float("nan")]
            elif count in (0, 1, 5, 0x80000000, 0xFFFFFFFF):
                wanted = [0.0, 3.9, 1e10, float("nan")]
            else:
                continue
            for scroll in wanted:
                vectors.append(step(read, entry, size, offset, count, scroll, base_stub[entry]))
    for entry, size, offset in ((0x64B118, 126, 0x100), (0x64B48C, 124, 0x100)):
        for session in (0, 1, 2):
            for kinds in ([0], [1], [2], [3, 2], [3, 3], [3, 0xFFFFFFFF], [2, 1]):
                if session and kinds != [0]:
                    continue
                vectors.append(step(read, entry, size, offset, 5, 1.5, base_stub[entry], session=session, kinds=kinds))
    for answer in (0, 1, 0xFFFFFFFF):
        vectors.append(step(read, 0x64AE2C, 101, 0xC8, 5, 1.5, base_stub[0x64AE2C], eleven=answer))
    return vectors


def step(read, entry, size, offset, count, scroll, base, session=0, kinds=(0,), eleven=1):
    """One step vector."""
    obj = blob(0x200, {offset: bits(scroll)}, 0x5A)
    world = [(OBJ, obj)] + interface_world(read, count, [at(0xA8F510, 0x10, {ARCHIVE_GLOBAL: ARCH}, 0x5A),
                                                         (ARCH2_MOTION, blob(0x10, {4: count}, 0x6E)),
                                                         at(0xAAFDB0, 0x10, {SESSION: session}, 0x5B)], compact=True)
    stubs = [base, Stub(0x694CC8, ret=[eleven]), Stub(0x78B1C4, ret=list(kinds)), Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=[ARCH2_MOTION])]
    return scenario(read, entry, size, world, stubs, ecx=OBJ, registers=dict(FPU), mode_eleven=[eleven], session_kind=list(kinds),
                    archive_motion=[ARCH2_MOTION])


def draw_vectors(read):
    """The four draws."""
    vectors = []
    matrix = lambda: [Stub(0x829CC8, regs=("ecx",)), Stub(0x82D7B0), Stub(0x82D838, regs=("ecx",)), Stub(0x82D8BC, regs=("ecx", "edx")),
                      Stub(0x82DA80), Stub(0x82DBAC), Stub(0x82DAB0), Stub(0x831758, regs=("ecx",)),
                      Stub(0x83BD00, regs=("ecx", "edx"), args=1, pop=4)]
    archive = [Stub(0x5B8610, regs=("ecx",), args=1, pop=4, ret=[0x72000000, 0x72000001, 0x72000002, 0x72000003]),
               Stub(0x5B8624, regs=("ecx",), args=1, pop=4, ret=[0x73000000, 0x73000001]),
               Stub(0x5B8638, regs=("ecx",), args=1, pop=4, ret=[0x74000000, 0x74000001, 0x74000002, 0x74000003])]
    for entry, size, selector_offset in ((0x64ABE8, 133, None), (0x64AEAC, 112, None), (0x64AF1C, 6, None), (0x64AE94, 23, None),
                                         (0x64B198, 189, 0x88), (0x64B508, 218, 0x88)):
        for gate in (0, 1, 0x80000000, 0xFF):
            for selector in ((0,) if selector_offset is None else (0, 1, 0xFFFFFFFF)):
                if gate not in (0, 1) and selector != 0:
                    continue
                for eleven in ((1, 0, 0xFFFFFFFF) if entry == 0x64AE94 else (1,)):
                    if entry == 0x64AE94 and eleven != 1 and gate != 1:
                        continue
                    cells = {0: VTABLE, 0x38: 0x41200000, 0x3C: 0x41A00000, 0x40: 0xC1200000, 0x60: 0x1234, 0xC8: 0x40490FDB, 0x100: 0x40000000}
                    if selector_offset is not None:
                        cells[selector_offset] = selector
                    obj = blob(0x200, cells, 0x5A)
                    world = [(OBJ, obj), vtable_region(), at(0xA8F510, 0x10, {ARCHIVE_GLOBAL: ARCH}, 0x5A)] + interface_world(read, 3)
                    stubs = matrix() + archive + [Stub(GATE_TARGET, regs=("ecx",), args=2, pop=8, ret=[gate]), Stub(0x694CC8, ret=[eleven])]
                    vectors.append(scenario(read, entry, size, world, stubs, ecx=OBJ, call_007BA468=[gate], mode_eleven=[eleven],
                                            archive_model=[0x72000000, 0x72000001, 0x72000002, 0x72000003], archive_textures=[0x73000000, 0x73000001],
                                            archive_motion=[0x74000000, 0x74000001, 0x74000002, 0x74000003]))
    return vectors
