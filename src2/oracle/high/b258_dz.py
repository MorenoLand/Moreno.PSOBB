"""Batch 258, tag dz: 0x006960E4..0x0069755C, the player entity block setup, the player ground decal (vtable 0x00B39638, textures player_footstamp.GVM) and the
small player-slot tasks (vtables 0x00B39878..0x00B398D8).

The ground decal constructor 0x00696914 is ported elsewhere and is a logging stub here, like every callee outside the range.
In-range callees run for real. Every stub's return list is kept in the vector under "rets" for the replay. The x87 control word is the
53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, dword, scenario

FPU = {"fpcw": 0x027F}
QNAN = 0x7FC00000
IMAGE = {}

# Shared test memory.
OBJ = 0x40200000
RECORD = 0x40220000
FIRST_RECORD = 0x40230000
SECOND_RECORD = 0x40231000
FRAME = 0x40240000
CAMERA = 0x40250000
CHILD = 0x40260000
ALLOC = 0x40270000
PARENT = 0x40280000

# Real globals.
SLOT_WORD_GLOBAL = 0x00A94244
RECORD_MODE_GLOBAL = 0x00A943CC
NETWORK_MODE_GLOBAL = 0x00A942C0
HALF_CONSTANT = 0x0093C680
TUNING_GLOBALS = 0x00A942E0
TEXTURES_GLOBAL = 0x00A942F8
CAMERA_GLOBAL = 0x00A48A54
RENDER_FLAGS = 0x00AF034C
SAVED_RENDER_FLAGS = 0x00AAB518
RANGE_CONSTANT = 0x0093C8E4
HANDLE_TAG = 0x009BA90C


def fb(value):
    """The bits of a single-precision float (integers pass through)."""
    if isinstance(value, float):
        return struct.unpack("<I", struct.pack("<f", value))[0]
    return value & 0xFFFFFFFF


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, fb(value))
    return bytes(data)


def image_region(address, size):
    """Real image bytes as a region."""
    return (address, IMAGE["read"](address, size))


def run(entry, size, regions, stubs, rets=None, ecx=OBJ, stack=(), **extra):
    """One scenario; every stub's return list is kept for the replay (and the stub stores under "stores", keyed by callee)."""
    rets = rets or {}
    extra["rets"] = {"%08X" % ident: (values + [values[-1]] * 16)[:16] for ident, values in rets.items()}
    return scenario(IMAGE["read"], entry, size, regions, stubs, ecx=ecx, stack=stack, registers=dict(FPU), **extra)


# 0x006960E4..0x0069666C and 0x00697428: the player entity block setup.

def entity_stubs(rets, stores=(), combat=()):
    """Every callee of the player entity block setup."""

    def ret(ident):
        return rets.get(ident, [0])

    def c(address, **kw):
        return Stub(address, regs=("ecx",), **kw)

    return [c(0x695058), c(0x695088), c(0x6951A0), Stub(0x6ACC5C, args=1, ret=ret(0x6ACC5C)), Stub(0x6ACC80, args=1, ret=ret(0x6ACC80)),
            Stub(0x6AC420, args=1, st0=True, ret=ret(0x6AC420)), Stub(0x6AC434, args=1, st0=True, ret=ret(0x6AC434)),
            c(0x770DA4, args=5, pop=0x14, stores=combat), c(0x6A7BE8, args=2, pop=8, ret=ret(0x6A7BE8)), Stub(0x4E660C, args=1), Stub(0x78C418, args=1),
            Stub(0x857FED, args=2, ret=ret(0x857FED)), Stub(0x5CABA4, args=1, ret=ret(0x5CABA4)), c(0x6A7730, ret=ret(0x6A7730)),
            c(0x6A726C, ret=ret(0x6A726C)), c(0x68839C, stores=stores), c(0x7087D0, ret=ret(0x7087D0))]


def entity_vectors():
    """The appearance block, the slot record step, the header block, the runtime reset and the flag classifier."""
    vectors = []
    words = lambda seed: {k: ("h", (seed * 0x1111 + k * 0x0203) & 0xFFFF) for k in range(0, 0x10, 2)}

    # 0x006960E4: the appearance block, the two record copies and the two float results. The final scale reads +0x10 of the record that
    # +0x2B4 points at after the combat call: the old +0xE3C, which the copy restores, or a record the call stored there.
    for index, (scale, first, second, frame_value, moved) in enumerate((
            (2.0, 1.5, -3.25, 0x11111111, False), (-0.0, 0.0, 1e30, 0, False), (3.4e38, QNAN, 7.0, 0xFFFFFFFF, True), (1e-45, -1e-38, QNAN, 0x3F800000, False),
            (QNAN, 123.456, -0.5, 0x40490FDB, False), (6.0e-39, float("inf"), float("-inf"), 0x12345678, True), (-5.0e-39, 0.25, 0.75, 7, False))):
        block_cells = dict(words(index + 1))
        block_cells.update({0x10: 0xA0000000 + index, 0x14: 0xA1000000 + index, 0x18: 0xA2000000 + index, 0x1C: 0xA3000000 + index,
                            0x20: 0xA4000000 + index})
        obj = {0xA4: FRAME, 0xE3C: 0xBEEF0000 + index if moved else scale}
        first_record = blob(0x30, {k: (0x01010101 * (k + 1)) ^ index for k in range(0, 0x30, 4)})
        second_record = blob(0x20, {k: (0x10203040 + k * 0x1111) ^ (index << 8) for k in range(0, 0x20, 4)})
        regions = [(OBJ, blob(0xEC0, obj)), (RECORD, blob(0x24, block_cells, 0x33)), (FIRST_RECORD, first_record), (SECOND_RECORD, second_record),
                   (FRAME, blob(0x20, {4: frame_value, 0x18: scale})), image_region(HALF_CONSTANT, 4)]
        rets = {0x6ACC5C: [FIRST_RECORD], 0x6ACC80: [SECOND_RECORD], 0x6AC420: [fb(first)], 0x6AC434: [fb(second)]}
        combat = [(OBJ + 0x2B4, FRAME + 8)] if moved else []
        vectors.append(run(0x6960E4, 590, regions, entity_stubs(rets, combat=combat), rets=rets, stack=[RECORD],
                           stores={"00770DA4": combat}))

    # 0x00696334: the slot record step for kind 1 and the clear for the other kinds; the argument is unused.
    for kind, slot_word, result, argument in ((1, 0x00000005, 0x13572468, 0x11111111), (1, 0xFFFF8001, 0, 0), (1, 0x7FFF, 0xFFFFFFFF, 0xFFFFFFFF),
                                              (0, 5, 0x1234, 0), (2, 5, 0x1234, 1), (0xFFFF, 5, 0, 2), (0x8001, 5, 0, 3), (0x0101, 5, 0, 4)):
        regions = [(OBJ, blob(0x700, {0x1C: ("h", 0x8000 | kind), 0x32C: ("h", kind), 0x3DC: 0xCCCCCCCC, 0x634: 0xDDDDDDDD})),
                   (SLOT_WORD_GLOBAL, dword(slot_word))]
        vectors.append(run(0x696334, 60, regions, entity_stubs({0x6A7BE8: [result]}), rets={0x6A7BE8: [result]}, stack=[argument]))

    # 0x00696370: the 0x70-byte header block, the two passes and the name copy.
    for index, result in enumerate((OBJ + 0x428, 0, 0xFFFFFFFF)):
        header = blob(0x70, {k: 0x0F0E0D0C + k * 0x01010101 + index for k in range(0, 0x70, 4)})
        regions = [(OBJ, blob(0xE00, {0xDF0: 0x12345678})), (RECORD, header)]
        vectors.append(run(0x696370, 227, regions, entity_stubs({0x857FED: [result]}), rets={0x857FED: [result]}, stack=[RECORD]))

    # 0x00696454: the runtime reset with each record mode, a failed allocation and both network modes.
    for mode, allocated, network, stored, cleared in ((0, ALLOC, 0, None, 0), (0, 0, 1, None, 0x12345678), (1, ALLOC, 1, 0x80000001, 0),
                                                      (1, 0, 0, 0x00400000, 0xFFFFFFFF), (2, ALLOC, 1, None, 0), (0xFFFFFFFF, ALLOC, 2, 0x7FFFFFFF, 7)):
        stores = [] if stored is None else [(OBJ + 0x33C, stored)]
        regions = [(OBJ, blob(0xEC0, {0x38C: 0xAAAAAAAA, 0x8FC: 0xBBBBBBBB})), (RECORD_MODE_GLOBAL, dword(mode)), (NETWORK_MODE_GLOBAL, dword(network))]
        rets = {0x5CABA4: [allocated], 0x6A7730: [0x77777777], 0x6A726C: [0x66666666], 0x7087D0: [cleared]}
        vectors.append(run(0x696454, 536, regions, entity_stubs(rets, stores), rets=rets, stores={"0068839C": stores}))

    # 0x00697428: the flag classifier on the record at +0x36C.
    for flags in (0, 1, 2, 3, 4, 6, 8, 0xC, 0x10, 0x18, 0x20, 0xFFFFFFE1, 0xFFFFFFFF, 0x80000000, 0x1E, 0x1C):
        vectors.append(run(0x697428, 97, [(OBJ + 0x36C, dword(flags))], [], ecx=OBJ + 0x36C))
    return vectors


# 0x0069666C..0x006970FC: the player ground decal.

def decal_stubs(rets, restored=None):
    """Every callee of the ground decal."""

    def ret(ident):
        return rets.get(ident, [0])

    stores = [] if restored is None else [(SAVED_RENDER_FLAGS, restored)]
    return [Stub(0x8171E8, regs=("ecx",)), Stub(0x5C2F74, args=1), Stub(0x5CABA4, args=1, ret=ret(0x5CABA4)),
            Stub(0x696914, regs=("ecx",), args=2, pop=8, ret=ret(0x696914)),
            Stub(0x7A9180, args=2, st0=True, deref=[(0, 12), (1, 12)], ret=ret(0x7A9180)), Stub(0x7A9044), Stub(0x829CC8, regs=("ecx",)),
            Stub(0x829D68, regs=("ecx",)), Stub(0x7A9380), Stub(0x82B2F0, args=3), Stub(0x7A9318, stores=stores),
            Stub(0x829DE0, regs=("ecx",), ret=ret(0x829DE0)), Stub(0x82E960, args=1, ret=ret(0x82E960)), Stub(0x8009DC, args=1, ret=ret(0x8009DC))]


def decal_object(cells=None):
    """The 0xC4-byte ground decal object."""
    return (OBJ, blob(0xC4, cells))


def decal_vectors():
    """The two tuning initializers, the destructors, the frame step, the draw, the factory and the texture loader and release."""
    vectors = []
    tuning = (TUNING_GLOBALS, blob(0x1C, seed=0x77))
    vectors.append(run(0x69666C, 31, [tuning], decal_stubs({})))
    vectors.append(run(0x6970C8, 31, [tuning], decal_stubs({})))

    # 0x0069668C / 0x006966B0: the deleting destructor and the destructor.
    for flags in (0, 1, 2, 3, 0xFFFFFFFE, 0xFFFFFFFF):
        vectors.append(run(0x69668C, 33, [decal_object()], decal_stubs({}), stack=[flags]))
    vectors.append(run(0x6966B0, 77, [decal_object({0: 0x12345678})], decal_stubs({})))

    # 0x00696700: the frame step over the countdown at +0xC0.
    floats = [1.5, -2.25, 1e-7, 3.0e38, -3.0e38, 16777217.0, 0.1, QNAN, float("inf"), -0.0, 1e-45, 123456.789, 0.3, -7.75, 2.0 ** -20, 8388607.5,
              1.0, 33554431.0, -1e-38, 5.5, 1e20, 0.2, 9.9, 1.0e-3, 4.25, -1234.5, 0.7, 2.5, 3.25, 1.0 / 3.0]
    for index, counter in enumerate((1, 0, 2, 0x41, 0x40, 0x3F, 0x96, 0x80000000, 0x80000001, 0xFFFFFFFF, 0x7FFFFFFF, 0x21)):
        cells = {0x08: ("h", 0x8000 + index * 2), 0xB8: 0xFF402A20 + index * 0x01010101, 0xC0: counter}
        for k, offset in enumerate(range(0x7C, 0xB8, 4)):
            cells[offset] = floats[(k + index * 7) % len(floats)]
        vectors.append(run(0x696700, 295, [decal_object(cells)], decal_stubs({})))

    # 0x00696828: the draw with the squared distance below, at and above the limit.
    camera = [(CAMERA_GLOBAL, dword(CAMERA)), (CAMERA + 0x178, blob(0xC, {0: 1.0, 4: 2.0, 8: 3.0}))]
    globals_ = [(RENDER_FLAGS, dword(0x00000123)), (SAVED_RENDER_FLAGS, dword(0x0BADF00D)), (TEXTURES_GLOBAL, dword(0x40290000)),
                image_region(RANGE_CONSTANT, 4)]
    for distance, texture, restored in ((100.0, 0x0005, None), (22499.998, 0x8001, 0x00000456), (22500.0, 0x0002, None), (22500.002, 3, None),
                                        (QNAN, 0xFFFF, 0x00ABCDEF), (float("-inf"), 0x7FFF, None), (float("inf"), 1, None), (-0.0, 0, None),
                                        (1e38, 4, None)):
        cells = {0x7C: 4.0, 0x80: 5.0, 0x84: 6.0, 0xBC: ("h", 0x1234), 0xBE: ("h", texture)}
        vectors.append(run(0x696828, 113, [decal_object(cells)] + camera + globals_, decal_stubs({0x7A9180: [fb(distance)]}, restored),
                           rets={0x7A9180: [fb(distance)]}, stores={"007A9318": [] if restored is None else [(SAVED_RENDER_FLAGS, restored)]}))

    # 0x0069689C: the factory with and without an allocation.
    for allocated, first, second in ((ALLOC, PARENT, 0), (ALLOC, 0x12345678, 1), (0, PARENT, 1), (ALLOC, 0, 0xFFFFFFFF)):
        rets = {0x5CABA4: [allocated], 0x696914: [0x99999999]}
        vectors.append(run(0x69689C, 120, [], decal_stubs(rets), rets=rets, stack=[first, second]))

    # 0x006970A0 / 0x006970E8: the texture release and load.
    for holder, result in ((0, 0x1111), (0x40290000, 0), (0x40290000, 0xFFFFFFFF), (0xFFFFFFFF, 5)):
        rets = {0x829DE0: [0x2222], 0x82E960: [result]}
        vectors.append(run(0x6970A0, 38, [(TEXTURES_GLOBAL, dword(holder))], decal_stubs(rets), rets=rets))
    for loaded in (0x40290000, 0, 0xFFFFFFFF):
        rets = {0x8009DC: [loaded]}
        vectors.append(run(0x6970E8, 17, [(TEXTURES_GLOBAL, dword(0x5A5A5A5A))], decal_stubs(rets), rets=rets))
    return vectors


# 0x006970FC..0x0069755C: the small player-slot tasks.

def task_stubs(rets):
    """Every callee of the player-slot tasks."""

    def ret(ident):
        return rets.get(ident, [0])

    return [Stub(0x8171E8, regs=("ecx",)), Stub(0x5C2F74, args=1), Stub(0x5CABA4, args=1, ret=ret(0x5CABA4)), Stub(0x68D5A8, args=1, ret=ret(0x68D5A8)),
            Stub(0x8193CC, regs=("ecx",), args=1, pop=4)]


def task_vectors():
    """The deleting destructors, the linked-effect destructors and lookup, the factory and the spin step."""
    vectors = []
    task = lambda child=0: (OBJ, blob(0x24, {0: 0x11111111, 0x1C: ("h", 0x0203), 0x1E: ("h", 0x0405), 0x20: child}))
    child = lambda tag, word: (CHILD, blob(0x10, {4: tag, 8: ("h", word)}))
    tag = (HANDLE_TAG, dword(0x00B3AAAA))
    deleting = ((0x6970FC, 100), (0x697160, 33), (0x697184, 33), (0x697288, 33), (0x6972FC, 100), (0x697360, 100), (0x6973C4, 98))
    for entry, size in deleting:
        for flags in (0, 1, 0xFFFFFFFE, 0xFFFFFFFF):
            regions = [task(CHILD), child(0x00B3AAAA, 0x1230 + flags % 7), tag]
            vectors.append(run(entry, size, regions, task_stubs({}), stack=[flags]))
    # The linked-effect destructors with no child, a live child and a stale child.
    for entry, size in ((0x6971F8, 110), (0x6971A8, 77), (0x697160, 33), (0x697184, 33)):
        for handle, child_tag in ((0, 0x00B3AAAA), (CHILD, 0x00B3AAAA), (CHILD, 0x00B3AAAB), (CHILD, 0)):
            regions = [task(handle), child(child_tag, 0x8000), tag]
            vectors.append(run(entry, size, regions, task_stubs({}), stack=[1]))
    vectors.append(run(0x6972AC, 77, [task(CHILD)], task_stubs({})))
    # 0x00697268: the handle lookup.
    for handle, child_tag, word in ((0, 0x00B3AAAA, 0), (CHILD, 0x00B3AAAA, 0xFFFE), (CHILD, 0x00B3AAAB, 0xFFFE), (CHILD, 0, 1), (CHILD, 0xFFFFFFFF, 1)):
        regions = [task(handle), child(child_tag, word), tag]
        vectors.append(run(0x697268, 30, regions, task_stubs({})))
    # 0x0069748C: the factory with no player, a failed allocation and a built task.
    for slot, kind, parent, allocated in ((0x0003, 0x01, PARENT, ALLOC), (0xFFFF0007, 0xFFFFFF80, PARENT, ALLOC), (0x0000FFFF, 0x12345678, PARENT, ALLOC),
                                          (5, 2, 0, ALLOC), (5, 2, PARENT, 0), (0x80000000, 0, 0xFFFFFFFF, ALLOC)):
        rets = {0x68D5A8: [parent], 0x5CABA4: [allocated]}
        vectors.append(run(0x69748C, 193, [(ALLOC, blob(0x24, seed=0xEE))], task_stubs(rets), rets=rets, stack=[slot, kind]))
    # 0x00697550: the spin step.
    for angle in (0, 0x7FF, 0xFFFFF800, 0xFFFFFFFF, 0x12345678, 0x7FFFF800):
        vectors.append(run(0x697550, 12, [(OBJ, blob(0x24, {0x20: angle}))], task_stubs({})))
    return vectors


def generate(read):
    """Write the batch 258 dz fixtures."""
    IMAGE["read"] = read
    write("006960E4_player_entity_block_application.json", entity_vectors())
    write("0069666C_player_ground_decal_lifecycle.json", decal_vectors())
    write("006970FC_player_attached_tasks.json", task_vectors())
