"""Batch 193 tag a: 0x00616A64..0x00617C98.

The message board keyword match, the chat sensor defaults and keyword file load, the kenkyu computer capsule object
(vtable 0x00B258E8) with its resource load and release, the destructors of the 0x00B25C20 field object family, and the
container fragment helpers (state hit, break, fragment resource release).
"""

import struct

from vectors import write
from vectors_low import Stub, dword, fill, scenario

X87_DOUBLE = 0x027F


def img(size, cells=None, seed=0xEE):
    """A region body of size bytes (seed filled) with dword or float cells at the given offsets."""
    data = bytearray(fill(size, seed))
    for offset, value in (cells or {}).items():
        if isinstance(value, float):
            struct.pack_into("<f", data, offset, value)
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def fbits(value):
    """The bits of a single-precision float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


# 0x00616A64: the message board slot keyword match.

def keyword_match_vectors(read):
    """0x00616A64: copies the text, cuts it at the first newline or vertical tab and matches the slot's keyword."""
    vectors = []
    board, text = 0x40100000, 0x40200000
    keywords = [0x40300000 + 0x400 * k for k in range(4)]

    def board_image():
        return img(0x40, {0x2C + 4 * k: keywords[k] for k in range(4)})

    def text_image(chars):
        data = bytearray(fill(0x200, 0xEE))
        for k, c in enumerate(chars):
            struct.pack_into("<H", data, 2 * k, c)
        return bytes(data)

    letters = [0x41 + k % 26 for k in range(40)]
    texts = [
        [0x68, 0x65, 0x6C, 0x6C, 0x6F, 0],                       # hello
        [0x61, 0x62, 0x0A, 0x63, 0x64, 0],                       # newline at 2
        [0x61, 0x62, 0x0B, 0x63, 0x64, 0],                       # vertical tab at 2
        [0],                                                     # empty
        [0x0A, 0x61, 0],                                         # newline first
        [0x0B, 0x61, 0],                                         # vertical tab first
        letters,                                                 # 40 characters, no terminator
        letters[:31] + [0x0A] + letters[:5] + [0],               # newline at the last scanned index
        letters[:32] + [0x0A, 0],                                # newline beyond the copied window
        letters[:32] + [0],                                      # terminator beyond the copied window
        [0x61, 0x62, 0x63, 0, 0x0A, 0x64],                       # terminator before a newline
        [0x61, 0x0A, 0x62, 0x0B, 0],                             # newline before a vertical tab
        [0x010A, 0x020B, 0x61, 0],                               # near misses
    ]
    results = [-1, 0, 7]
    for k, chars in enumerate(texts):
        slot = k % 4
        result = results[k % 3]
        vectors.append(scenario(read, 0x00616A64, 1236,
                                [(0xA8EADC, dword(board)), (0xA9CD44, dword(0x1357 + k)), (board, board_image()), (text, text_image(chars))],
                                [Stub(0x00814028, args=3, ret=result, deref=[(1, 0x42)])], stack=[slot, text], matched=result & 0xFFFFFFFF))
    for slot in (4, 5, 0xFFFF, 0x10004):
        vectors.append(scenario(read, 0x00616A64, 1236,
                                [(0xA8EADC, dword(board)), (0xA9CD44, dword(0x99)), (board, board_image()), (text, text_image(texts[0]))],
                                [Stub(0x00814028, args=3, ret=5, deref=[(1, 0x42)])], stack=[slot, text], matched=5))
    for slot, high in ((2, 0x10000), (3, 0xABCD0000), (0, 0x80000000)):
        vectors.append(scenario(read, 0x00616A64, 1236,
                                [(0xA8EADC, dword(board)), (0xA9CD44, dword(0x99)), (board, board_image()), (text, text_image(texts[1]))],
                                [Stub(0x00814028, args=3, ret=0, deref=[(1, 0x42)])], stack=[slot | high, text], matched=0))
    vectors.append(scenario(read, 0x00616A64, 1236,
                            [(0xA8EADC, dword(0)), (0xA9CD44, dword(0x99)), (text, text_image(texts[0]))],
                            [Stub(0x00814028, args=3, ret=5, deref=[(1, 0x42)])], stack=[1, text], matched=5))
    write("00616A64_keyword_match.json", vectors)


# 0x00616F38 / 0x00616F58: chat sensor defaults and keyword file.

def chat_sensor_vectors(read):
    """0x00616F38 and 0x00616F58."""
    vectors = []
    vectors.append(scenario(read, 0x00616F38, 31, [(0xA8EAE0, fill(12, 0x5A))]))
    vectors.append(scenario(read, 0x00616F38, 31, [(0xA8EAE0, bytes(12))]))
    for loaded in (0x40600000, 0):
        vectors.append(scenario(read, 0x00616F58, 17, [(0xA8EAF0, dword(0x1234))], [Stub(0x005B9568, args=1, ret=loaded)], loaded=loaded))
    write("00616F38_chat_sensor.json", vectors)


# 0x00616F6C..0x0061735C: the kenkyu computer capsule object.

OBJ = 0x40200000
VT = 0x40210000
CAMERA = 0x40230000
TEXTURES = 0x40270000
SLOT = 0x40F00000
SLOT_MOTION2, SLOT_MOTION3, SLOT_VIEW, SLOT_SLOT23, SLOT_SLOT51 = (SLOT + 0x100, SLOT + 0x200, SLOT + 0x300, SLOT + 0x400, SLOT + 0x500)
ARCHIVE = 0x40240000
PARTS = 0x40250000
RECORDS = [0x40400000 + 0x100 * k for k in range(5)]
MODELS = [0x40500000 + 0x10 * k for k in range(5)]
MOTIONS = [0x40600000 + 0x100 * k for k in range(4)]
MOTION_VT = 0x40610000


def record_regions(first_link=0x2C):
    """The five model records of the kenkyu computer: record 0 links record 1 at +0x2C, the rest link at +0x30."""
    regions = []
    for k in range(5):
        cells = {4: MODELS[k]}
        if k == 0:
            cells[0x2C] = RECORDS[1]
        elif k < 4:
            cells[0x30] = RECORDS[k + 1]
        else:
            cells[0x30] = 0x40D00000
        regions.append((RECORDS[k], img(0x40, cells)))
    return regions


def kenkyu_vectors(read):
    """0x00616F6C, 0x00616F90, 0x00616FF8, 0x00617050, 0x0061727C, 0x0061735C and 0x006171A0."""
    vectors = []
    free = Stub(0x005C2F74, args=1)

    # 0x00616F90 / 0x00616F6C: destructor and deleting destructor.
    destroy_stubs = [Stub(0x007B9C8C, regs=("ecx",)), Stub(0x007B4E84, args=1), Stub(0x00628D94, regs=("ecx",))]
    vectors.append(scenario(read, 0x00616F90, 101, [(OBJ, fill(0x400))], destroy_stubs, ecx=OBJ))
    for flags in (0, 1, 2, 3, 0x80000001, 0xFFFFFFFE):
        vectors.append(scenario(read, 0x00616F6C, 33, [(OBJ, fill(0x400))], destroy_stubs + [free], ecx=OBJ, stack=[flags]))

    # 0x00616FF8: the in-view override (vtable slot 9).
    def view_case(first, radius, distance, result, position=(1.0, 2.0, 3.0), camera=(4.0, 5.0, 6.0)):
        cells = {0x38: position[0], 0x3C: position[1], 0x40: position[2]}
        camera_cells = {0x178: camera[0], 0x17C: camera[1], 0x180: camera[2]}
        stubs = [Stub(0x0078EA50, args=2, st0=True, ret=distance, deref=[(0, 12), (1, 12)]),
                 Stub(0x007BA468, regs=("ecx",), args=2, pop=8, ret=result)]
        vectors.append(scenario(read, 0x00616FF8, 85, [(OBJ, img(0x400, cells)), (CAMERA, img(0x200, camera_cells)), (0xA48A54, dword(CAMERA))],
                                stubs, ecx=OBJ, stack=[first, radius], registers={"fpcw": X87_DOUBLE}, distance=distance, result=result))

    view_case(0x43FA0000, fbits(5.0), fbits(24.0), 0x77)
    view_case(0x43FA0000, fbits(5.0), fbits(25.0), 0x78)
    view_case(0x43FA0000, fbits(5.0), fbits(26.0), 0)
    view_case(0x12345678, fbits(5.0), 0x7FC00000, 3)
    view_case(0x12345678, fbits(-5.0), fbits(24.0), 4)
    view_case(0x12345678, fbits(-5.0), fbits(25.0), 5)
    view_case(1, 0, 0, 6)
    view_case(1, 0, fbits(-1.0), 7)
    view_case(2, 0x7F800000, fbits(1e30), 8)
    view_case(2, fbits(1e20), fbits(3.4e38), 9)
    view_case(2, fbits(1e-20), fbits(1e-41), 10)
    view_case(3, 0x7FC00000, fbits(1.0), 11)
    view_case(3, fbits(1.5), fbits(2.25), 12)
    view_case(3, fbits(1.5), fbits(2.2499998), 13)

    # 0x00617050: the draw step.
    def draw_state(view, clock, last, present):
        cells = {0: VT, 0x24: TEXTURES, 0x34: RECORDS[0], 0x38: 11.5, 0x3C: -2.25, 0x40: 7.0, 0x60: 0x1234, 0xC0: fbits(500.0), 0xC4: fbits(50.0),
                 0xE0: 0x55}
        motions = [MOTIONS[k] if present & (1 << k) else 0 for k in range(4)]
        globals_image = img(0x28, {0x00: motions[0], 0x04: motions[1], 0x08: motions[2], 0x0C: motions[3], 0x20: last}, 0x5A)
        regions = [(OBJ, img(0x400, cells)), (VT, img(0x100, {0x24: SLOT_VIEW})), (0xA8EB00, globals_image), (0xA9C4EC, dword(clock)),
                   (MOTION_VT, img(0x20, {0x00: SLOT, 0x08: SLOT_MOTION2, 0x0C: SLOT_MOTION3}))]
        regions += [(MOTIONS[k], img(0x10, {0: MOTION_VT})) for k in range(4)] + record_regions()
        stubs = [Stub(SLOT_VIEW, regs=("ecx",), args=2, pop=8, ret=view),
                 Stub(SLOT_MOTION2, regs=("ecx",), args=2, pop=8), Stub(SLOT_MOTION3, regs=("ecx",), args=1, pop=4),
                 Stub(0x00835F78), Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]),
                 Stub(0x0082D8BC, regs=("ecx", "edx")), Stub(0x00829CC8, regs=("ecx",)), Stub(0x008321D8, args=1),
                 Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x0082DA80), Stub(0x0083603C)]
        return regions, stubs

    for present in range(16):
        regions, stubs = draw_state(1, 0x70 + present, 0x6F if present % 2 else 0x70 + present, present)
        vectors.append(scenario(read, 0x00617050, 336, regions, stubs, ecx=OBJ, view=1))
    for present in (0, 5, 15):
        regions, stubs = draw_state(1, 0x80, 0x80, present)
        vectors.append(scenario(read, 0x00617050, 336, regions, stubs, ecx=OBJ, view=1))
    for view in (0, 2, 0xFFFFFFFF, 0x100):
        regions, stubs = draw_state(view, 0x90, 0x91, 15)
        vectors.append(scenario(read, 0x00617050, 336, regions, stubs, ecx=OBJ, view=view))

    # 0x006171A0: the release of the motion players and the model archive.
    release_stubs = [Stub(SLOT, regs=("ecx",), args=1, pop=4), Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
    for present in range(16):
        archive = ARCHIVE if present % 3 else 0
        motions = [MOTIONS[k] if present & (1 << k) else 0 for k in range(4)]
        globals_image = img(0x28, {0x00: motions[0], 0x04: motions[1], 0x08: motions[2], 0x0C: motions[3], 0x24: archive}, 0x5A)
        regions = [(0xA8EB00, globals_image), (MOTION_VT, img(0x20, {0x00: SLOT, 0x08: SLOT_MOTION2, 0x0C: SLOT_MOTION3}))]
        regions += [(MOTIONS[k], img(0x10, {0: MOTION_VT})) for k in range(4)]
        vectors.append(scenario(read, 0x006171A0, 99, regions, release_stubs))

    # 0x0061727C: the constructor.
    parent, set_data = 0x40280000, 0x40290000
    for flags in (0, 0x12345678, 0x40000000, 0xFFFFFFFF):
        construct_stubs = [Stub(0x00628EF4, regs=("ecx",), args=1, pop=4), Stub(0x007BA33C, regs=("ecx",), args=1, pop=4),
                           Stub(0x007B9A88, regs=("ecx",), args=2, pop=8), Stub(0x007B999C, args=1),
                           Stub(0x007B4F54, regs=("ecx",)), Stub(0x00628DE4, regs=("ecx",))]
        regions = [(OBJ, img(0x400, {0x30: flags})), (0xACA350, dword(parent)), (0x9C4AAC, dword(0xA8EB28)), (0xA8EB24, dword(ARCHIVE)),
                   (ARCHIVE, img(0x440, {0x42C: PARTS})), (PARTS, img(0x20, {8: RECORDS[0], 0xC: TEXTURES}))]
        vectors.append(scenario(read, 0x0061727C, 222, regions, construct_stubs, ecx=OBJ, stack=[set_data]))

    # 0x0061735C: the loader.
    for k, motions in enumerate(([0x40600000, 0x40600100, 0x40600200, 0x40600300], [0, 1, 0xFFFFFFFF, 0x77])):
        load_stubs = [Stub(0x008581C5, args=1, ret=ARCHIVE), Stub(0x005B7A84, regs=("ecx",), args=5, pop=20),
                      Stub(0x0066F3D4, args=3, ret=motions)]
        records = []
        for j in range(5):
            cells = {4: 0x40500000 + 0x10 * (j + k)}
            if j == 0:
                cells[0x2C] = RECORDS[1]
            elif j < 4:
                cells[0x30] = RECORDS[j + 1]
            else:
                cells[0x30] = 0x40D00000
            records.append((RECORDS[j], img(0x40, cells)))
        regions = [(0xA8EB00, fill(0x28, 0x5A)), (ARCHIVE, img(0x440, {0x42C: PARTS})), (PARTS, img(0x20, {8: RECORDS[0], 0xC: TEXTURES}))] + records
        vectors.append(scenario(read, 0x0061735C, 282, regions, load_stubs, motions=motions, allocated=ARCHIVE))
    write("00616F6C_kenkyu_com.json", vectors)


# 0x00617478..0x00617784: the destructors of the 0x00B25C20 field object family.

def fade_field_vectors(read):
    """The deleting and plain destructors of the field objects that carry a fade member at +0x348."""
    vectors = []
    stubs = [Stub(0x006111BC, regs=("ecx",)), Stub(0x00770660, regs=("ecx",)), Stub(0x007B4E84, args=1), Stub(0x007B9C8C, regs=("ecx",)),
             Stub(0x006185E8, regs=("ecx",)), Stub(0x005C2F74, args=1)]
    deleting = [(0x00617478, 121), (0x006174F4, 33), (0x00617518, 33), (0x00617678, 33), (0x006176EC, 33), (0x00617710, 33)]
    plain = [(0x0061753C, 77), (0x0061758C, 135), (0x0061769C, 77), (0x00617734, 77), (0x00617784, 135)]
    for entry, size in deleting:
        for flags in (0, 1, 2, 3, 0x80000001):
            vectors.append(scenario(read, entry, size, [(OBJ, fill(0x400))], stubs, ecx=OBJ, stack=[flags]))
    for entry, size in plain:
        vectors.append(scenario(read, entry, size, [(OBJ, fill(0x400))], stubs, ecx=OBJ))
    write("00617478_fade_field_objects.json", vectors)


# 0x0061780C..0x00617B50: the container fragment helpers.

FRAGMENT_TEMPLATE_A = 0x00930420
FRAGMENT_TEMPLATE_B = 0x009303C0
RESULT = 0x40F10000


def fragment_vectors(read):
    """0x0061780C, 0x00617824, 0x0061788C and 0x00617B50."""
    vectors = []
    template_a = read(FRAGMENT_TEMPLATE_A, 0x4C)
    template_b = read(FRAGMENT_TEMPLATE_B, 0x4C)
    loader, textures, parts_vt = 0x40240000, 0x40A00000, 0x40210000

    # 0x0061780C: runs slot 23 with (0, 1.0) and returns the constant at 0x00930540.
    patch = [(0x00617820, b"\xd9\x1d" + dword(RESULT) + b"\xc2\x08\x00")]
    for constant in (0, fbits(2.5), fbits(-50.0), 0x7FC00000):
        regions = [(OBJ, img(0x400, {0: VT})), (VT, img(0x100, {0x5C: SLOT_SLOT23})), (0x930540, dword(constant)), (RESULT, bytes(4))]
        vectors.append(scenario(read, 0x0061780C, 23, regions, [Stub(SLOT_SLOT23, regs=("ecx",), args=2, pop=8, st0=True, ret=fbits(9.0))],
                                ecx=OBJ, stack=[0x1111, 0x2222], patches=patch))

    # 0x00617824: the fragment resource release.
    release_stubs = [Stub(0x00800B5C, args=1), Stub(0x00857E98, args=1), Stub(0x004066A8, regs=("ecx",), args=1, pop=4)]
    for block in (0, textures):
        for archive in (0, loader):
            regions = [(0xA8EB3C, img(8, {0: block, 4: archive}, 0x5A)), (textures, img(0x10, {0: 0x40B00000, 4: 0x40B00100, 8: 0x40B00200}))]
            vectors.append(scenario(read, 0x00617824, 103, regions, release_stubs))

    # 0x0061788C: the break into fragments.
    def break_state(state, kind, alloc, texture_global=True):
        cells = {0x04: kind, 0x38: 100.5, 0x3C: -20.25, 0x40: 33.0, 0x32E: state}
        regions = [(OBJ, img(0x400, cells)), (0xA8EB3C, dword(textures)), (0xA8EB40, dword(loader)), (textures, img(0x10, {4: 0x40C00000, 8: 0x40C00100})),
                   (0x9C4B44, dword(0xA8EB5C)), (0xACA350, dword(0x40280000)), (FRAGMENT_TEMPLATE_A, template_a), (FRAGMENT_TEMPLATE_B, template_b)]
        stubs = [Stub(0x005B8610, regs=("ecx",), args=1, pop=4, ret=[0x40E00001, 0x40E00002]),
                 Stub(0x005B8624, regs=("ecx",), args=1, pop=4, ret=[0x40E10001, 0x40E10002]),
                 Stub(0x005CABA4, args=1, ret=alloc),
                 Stub(0x006441F4, regs=("ecx",), args=2, pop=8, deref=[(1, 0x4C)]),
                 Stub(0x0050B510, args=2, deref=[(0, 12)]), Stub(0x0064DE10, regs=("ecx",))]
        return regions, stubs

    models, texture_lists = [0x40E00001, 0x40E00002], [0x40E10001, 0x40E10002]
    for state in (0, 1, 2, 0xFFFF, 0x10001, 0x8000, 0xEEEE0003):
        regions, stubs = break_state(state, 0xA8EB5C if state != 2 else 0x1234, [0x40F20000, 0x40F30000])
        vectors.append(scenario(read, 0x0061788C, 708, regions, stubs, ecx=OBJ, alloc=[0x40F20000, 0x40F30000], models=models, textures=texture_lists))
    for kind in (0xA8EB5C, 0xA8EB5D):
        for alloc in ([0x40F20000, 0], [0, 0x40F30000], [0, 0]):
            regions, stubs = break_state(0, kind, alloc)
            vectors.append(scenario(read, 0x0061788C, 708, regions, stubs, ecx=OBJ, alloc=alloc, models=models, textures=texture_lists))

    # 0x00617B50: the hit message handler (vtable slot 4).
    hit = 0x40260000
    for kind in (1, 0, 2, 0xFFFF, 0x10001, 0x8001):
        for flag in (0, 1, 0x100):
            if kind not in (1, 0xFFFF, 0x10001) and flag:
                continue
            word = 0x0100 + kind % 7
            regions = [(OBJ, img(0x400, {0: VT, 8: 0xEEEE0000 | word, 0x32E: 0xEE00, 0x80: 0x40270000})), (VT, img(0x200, {0x144: SLOT_SLOT51})),
                       (hit, img(0x10, {0: kind}))]
            stubs = [Stub(SLOT_SLOT51, regs=("ecx",)), Stub(0x0064EB14, regs=("ecx",), args=1, pop=4), Stub(0x008113BC, args=1)]
            vectors.append(scenario(read, 0x00617B50, 81, regions, stubs, ecx=OBJ, stack=[hit, flag]))
    write("0061780C_container_fragments.json", vectors)


def generate(read):
    """Write every fixture of this module."""
    keyword_match_vectors(read)
    chat_sensor_vectors(read)
    kenkyu_vectors(read)
    fade_field_vectors(read)
    fragment_vectors(read)
