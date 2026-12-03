"""Batch 209, tag au: 0x006493F0..0x0064A424, the variant archive slots, the vs2 variant object destructors and the bitmask choice window.

The six variant slots keep an archive at 0xA8F4B4+4k and its first model at 0xA8F49C+4k; 0x006494DC loads the selected slot plus the
shared archive/instance pair at 0xA8F484..0xA8F498 and 0x006493F0 releases them again. 0x00649CEC builds a choice window from the
bitmask at 0xA8F4FC.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

from vectors import write  # noqa: E402
from vectors_low import Stub, dword, fill, scenario  # noqa: E402

FPU = {"fpcw": 0x027F}
GLOBALS = 0xA8F480
GLOBALS_SIZE = 0x90
SLOT_MODELS = 0xA8F49C
SLOT_ARCHIVES = 0xA8F4B4
CURRENT = 0xA8F4CC
FLAGS = 0xA8F4D0
SCENE_VALUE = 0xAAB210
SCENE_TABLE = 0x935CA4
DESCRIPTORS = 0x9C72B8
OBJ = 0x40200000


def blob(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled); cells maps an offset to a dword, ("h", int) or ("b", int)."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def image(read, address, size):
    """A region holding the image bytes at the real address."""
    return (address, read(address, size))


def globals_region(cells=None, seed=0xEE):
    """The 0x90 byte block of globals at 0xA8F480; cells maps an address to a dword."""
    return (GLOBALS, blob(GLOBALS_SIZE, {a - GLOBALS: v for a, v in (cells or {}).items()}, seed))


def returns(extra, ident, values, **kwargs):
    """A stub whose successive results are values, recorded in the vector for the C# host."""
    extra.setdefault("rets", {})["%08X" % ident] = [v & 0xFFFFFFFF for v in values]
    return Stub(ident, ret=[v & 0xFFFFFFFF for v in values], **kwargs)


def run(read, entry, size, regions, stubs=(), ecx=0, stack=(), **extra):
    """One vector under the 53-bit x87 precision the client runs with."""
    return scenario(read, entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# 0x006493F0: the release.

def release_vectors(read):
    """Every slot, the shared archive, instance and model nonzero or zero."""
    delete_archive, delete_instance = Stub(0x004066A8, args=1, regs=("ecx",), pop=4), Stub(0x0044BBAC, args=1, regs=("ecx",), pop=4)
    stubs = (delete_archive, delete_instance)
    full = {0xA8F484: 0x40100000, 0xA8F488: 0x77, 0xA8F48C: 0x78, 0xA8F490: 0x79, 0xA8F494: 0x40100100, 0xA8F498: 0x40100200}
    for k in range(6):
        full[SLOT_ARCHIVES + 4 * k] = 0x40101000 + k
        full[SLOT_MODELS + 4 * k] = 0x40102000 + k
    zero = {address: 0 for address in full}
    vectors = [run(read, 0x006493F0, 154, [globals_region(full)], stubs), run(read, 0x006493F0, 154, [globals_region(zero)], stubs)]
    for address in (0xA8F484, 0xA8F494, 0xA8F498):
        cells = dict(zero)
        cells[address] = 0x40103000 + address % 0x100
        cells[0xA8F488] = cells[0xA8F48C] = cells[0xA8F490] = 0x55
        vectors.append(run(read, 0x006493F0, 154, [globals_region(cells)], stubs))
    for k in range(6):
        cells = dict(zero)
        cells[SLOT_ARCHIVES + 4 * k] = 0x40104000 + k
        cells[SLOT_MODELS + 4 * k] = 0x40105000 + k
        vectors.append(run(read, 0x006493F0, 154, [globals_region(cells)], stubs))
    cells = dict(zero)
    cells[SLOT_MODELS + 8] = 0x40106000
    vectors.append(run(read, 0x006493F0, 154, [globals_region(cells)], stubs))
    return vectors


# 0x0064948C..0x006494B8: the accessors and the flag clear.

def accessor_vectors(read):
    """The has-selection check, the two slot getters and the flag clear."""
    vectors = []
    for current in (0xFFFFFFFF, 0, 5, 0x80000000):
        vectors.append(run(read, 0x0064948C, 18, [globals_region({CURRENT: current})]))
    cells = {SLOT_ARCHIVES + 4 * k: 0x40100000 + k for k in range(7)}
    cells.update({SLOT_MODELS + 4 * k: 0x40200000 + k for k in range(6)})
    for index in range(7):
        vectors.append(run(read, 0x006494A0, 12, [globals_region(cells)], stack=[index]))
        vectors.append(run(read, 0x006494AC, 12, [globals_region(cells)], stack=[index]))
    vectors.append(run(read, 0x006494B8, 33, [globals_region({FLAGS + 4 * k: 0x10 + k for k in range(6)})]))
    vectors.append(run(read, 0x006494B8, 33, [globals_region({FLAGS + 4 * k: 0 for k in range(6)})]))
    return vectors


# 0x006494DC: the load.

ARCH = [0x40300000, 0x40310000]
CHAIN = [0x40320000, 0x40330000]
RECORDS = [0x40360000, 0x40370000]
INSTANCE = [0x40340000, 0x40350000]
SCANS = [(0, []), (3, [0, 0, 4]), (6, [0, 0, 0, 0, 0, 9]), (6, [0] * 6), (7, [0] * 6 + [3]), (12, [0] * 11 + [8]), (12, [1] + [0] * 11), (5, [0] * 5)]


def archive_regions(which, count, values, at_8, at_18):
    """The archive's table pointer and count words and its record table (words +8 and +0x18 of the table are given)."""
    table = RECORDS[which]
    body = bytearray(max(0x20, 16 * count))
    for index, value in enumerate(values):
        struct.pack_into("<I", body, 16 * index + 0xC, value)
    struct.pack_into("<I", body, 8, at_8)
    struct.pack_into("<I", body, 0x18, at_18)
    return [(ARCH[which] + 0x42C, dword(table) + bytes(4) + dword(count)), (table, bytes(body))]


def chain_regions(base, hops, start):
    """A pointer chain from start through hops words, ending in the 16-bit word 0xC bytes into the last node."""
    nodes = [start] + [base + 0x100 * k for k in range(1, hops + 1)]
    offsets = [0x2C, 4, 4][3 - hops:]
    regions = [(node + offset, dword(following)) for node, offset, following in zip(nodes, offsets, nodes[1:])]
    regions.append((nodes[-1] + 0xC, struct.pack("<H", 0xFFFF)))
    return regions


def load_vector(read, index, first, second, allocs, scene=0xB):
    """One load: the table slot the scene value matches (-1: none), the scans of the two archives and the allocation results."""
    extra = {}
    value = struct.unpack("<I", read(SCENE_TABLE + 4 * (index if index >= 0 else 2), 4))[0] + (0x99 if index < 0 else 0)
    regions = [globals_region({a: 0x11111111 + a for a in range(GLOBALS, GLOBALS + GLOBALS_SIZE, 4)}), (SCENE_VALUE, dword(value)),
               image(read, SCENE_TABLE, 24), image(read, DESCRIPTORS, 24)]
    regions += archive_regions(0, first[0], first[1], 0x40400000, CHAIN[0]) + chain_regions(CHAIN[0], 3, CHAIN[0])
    regions += archive_regions(1, second[0], second[1], CHAIN[1], 0x40400100) + chain_regions(CHAIN[1], 2, CHAIN[1])
    stubs = [returns(extra, 0x007A61A4, [scene]), returns(extra, 0x008581C5, allocs, args=1),
             Stub(0x005B7A84, args=5, regs=("ecx",), pop=0x14), Stub(0x0052D584, args=2, regs=("ecx",), pop=8)]
    return run(read, 0x006494DC, 1599, regions, stubs, **extra)


def allocations(index, instance=INSTANCE):
    """The allocation results of a load: the first archive and instance (slots 0 and 4 only), the second archive and instance."""
    if index < 0:
        return [ARCH[1], instance[1]]
    return [ARCH[0], instance[0], ARCH[1], instance[1]] if index in (0, 4) else [ARCH[0], ARCH[1], instance[1]]


def load_vectors(read):
    """Each slot and none selected with the scans of both archives, other scenes and failed instance allocations."""
    vectors = []
    for index in range(-1, 6):
        for variant in range(4):
            vectors.append(load_vector(read, index, SCANS[(index + 1 + variant * 3) % 8], SCANS[(index + 3 + variant * 5) % 8], allocations(index)))
    # A scene other than 0xB: the flags are cleared and no slot is selected, whatever the scene value is.
    for scene in (0xA, 0, 0xFFFFFFFF):
        vectors.append(load_vector(read, 2, SCANS[1], SCANS[2], allocations(-1), scene=scene))
    # Failed instance allocations (the archives themselves must allocate).
    for index in (0, 4):
        vectors.append(load_vector(read, index, SCANS[2], SCANS[5], [ARCH[0], 0, ARCH[1], INSTANCE[1]]))
        vectors.append(load_vector(read, index, SCANS[1], SCANS[0], [ARCH[0], 0, ARCH[1], 0]))
    for index in (1, 2, 3, 5):
        vectors.append(load_vector(read, index, SCANS[4], SCANS[6], [ARCH[0], ARCH[1], 0]))
    vectors.append(load_vector(read, -1, SCANS[1], SCANS[2], [ARCH[1], 0]))
    return vectors


# 0x00649B1C..0x00649C9C: the destructors of the vs2 variant objects.

def variant_destroy_vectors(read):
    """The four deleting destructors and their destructors."""
    free = Stub(0x005C2F74, args=1)
    bases = {0x00649B1C: 0x0066873C, 0x00649B90: 0x0066873C, 0x00649C04: 0x00668560, 0x00649C78: 0x00668560}
    vectors = []
    for deleting, base in bases.items():
        destroy = deleting + 0x24
        for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
            vectors.append(run(read, deleting, 33, [(OBJ, blob(0x20, {0: 0xDEADBEEF}))], [Stub(base, regs=("ecx",)), free], ecx=OBJ, stack=[flags]))
        vectors.append(run(read, destroy, 77, [(OBJ, blob(0x20, {0: 0xDEADBEEF}))], [Stub(base, regs=("ecx",)), free], ecx=OBJ))
    return vectors


# 0x00649CEC: the bitmask choice window.

MENU = 0x40500000
RECORD = 0x40510000
TEXT_RECORD = 0x40520000


class ThroughEax(Stub):
    """A stub for a callee that takes its argument in eax: the register is copied to edx first and logged as edx."""

    def __init__(self, ident):
        super().__init__(ident, regs=("edx",))

    def code(self, page):
        original = Stub.code(self, page)
        body = b"\x89\xc2" + original[:0x380].rstrip(b"\xcc")
        return body.ljust(0x380, b"\xcc") + original[0x380:]


def choice_vector(read, mode, mask, menu=MENU, kind=0, held=0, source=0, argument=0x1234ABCD, width=0x43000000, holder_mask=0):
    """One build: the mode, the mask words, the held menu, the session kind, the created menu (0: allocation failed) and its width word."""
    extra = {}
    regions = [(OBJ, blob(0x160, {0xB0: held, 0x154: 0x13579BDF})), (0xAAFDB8, dword(mode)), (0xA95624, dword(source)), (0xA8F4FC, dword(mask)),
               (0xA8F500, dword(holder_mask)), image(read, 0x936300, 0x160), image(read, 0x93642C, 4)]
    if menu:
        regions += [(menu + 0x3C, dword(width)), (menu + 0x84, struct.pack("<H", 0x0123))]
    stubs = [ThroughEax(0x0064A428), Stub(0x0073EC50, args=1, ret=RECORD), returns(extra, 0x007354FC, [menu], args=3),
             Stub(0x00735C90, regs=("ecx",), args=3, pop=0xC), returns(extra, 0x0078B1C4, [kind]), returns(extra, 0x00792FE8, [TEXT_RECORD], args=2),
             Stub(0x00736138, regs=("ecx",), args=1, pop=4), Stub(0x007361D0, regs=("ecx",), args=2, pop=8), Stub(0x00736458, regs=("ecx",)),
             Stub(0x00791748, args=1), Stub(0x00717D68)]
    return run(read, 0x00649CEC, 1848, regions, stubs, ecx=OBJ, stack=[argument], **extra)


def choice_vectors(read):
    """Held menus, both mask sources, the three modes, the session kinds, the allocation result and the size check."""
    vectors = []
    # A menu is already held.
    vectors.append(choice_vector(read, 0, 0x7, held=0x40600000))
    # The mask sources.
    vectors.append(choice_vector(read, 0, 0x1FFFE, source=0, kind=0))
    vectors.append(choice_vector(read, 0, 0x5, source=1, holder_mask=0x1FFFE))
    vectors.append(choice_vector(read, 1, 0x1FFFF, source=1, holder_mask=0xFFFE))
    vectors.append(choice_vector(read, 2, 0x3FF, source=1, holder_mask=0x3FF))
    # Each mode with sparse and full masks and both session kinds.
    # A stub answers 16 calls, so the layouts of 17 bits are tried with bit 0 clear (bit 0 is covered by its own masks).
    for mode, full in ((0, 0x1FFFE), (1, 0x1FFFE), (2, 0x3FF)):
        for mask in (0, 1, 0x2, 0x8001, full, full & 0xAAAAA, full & 0x15555, 0x10000, 0x200, 0xFFFFFFFE if mode < 2 else 0xFFFFFFFF):
            for kind in (0, 1):
                if kind == 1 and mask not in (0x8001, full, 0x200):
                    continue
                vectors.append(choice_vector(read, mode, mask, kind=kind))
    # A mode that is none of the three.
    for mode in (3, 0xFFFFFFFF):
        vectors.append(choice_vector(read, mode, 0x1FFFF))
    # A failed menu allocation.
    for mode, mask in ((0, 0x1FFFF), (1, 0x3), (2, 0x200)):
        vectors.append(choice_vector(read, mode, mask, menu=0))
    # The menu size check: below, equal, above and unordered.
    for width in (0x43000000, 0x43200000, 0x43200001, 0x44000000, 0xC3000000, 0x7FC00000, 0x7F800000, 0x80000000):
        vectors.append(choice_vector(read, 0, 0x9, width=width))
    # Other argument values.
    for argument in (0, 0xFFFF, 0x12340000, 0xFFFFFFFF):
        vectors.append(choice_vector(read, 1, 0x4, argument=argument))
    return vectors


def generate(read):
    """Write the fixtures."""
    write("006493F0_variant_slot_release.json", release_vectors(read))
    write("0064948C_variant_slot_access.json", accessor_vectors(read))
    write("006494DC_variant_slot_load.json", load_vectors(read))
    write("00649B1C_vs2_variant_destroy.json", variant_destroy_vectors(read))
    write("00649CEC_choice_window.json", choice_vectors(read))
