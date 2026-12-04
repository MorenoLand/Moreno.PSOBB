"""Batch 247, tag dm: 0x0068A40C, the player palette input dispatch (the touch dispatch, palette slots 2 and 3 and the hotkey slot loop).

Every callee is a logging stub (the input bank tests, the palette slot readers and validators, the action starters and the hotkey state).
The queued-action check at 0x0068C10D takes its player id in eax, so it uses a stub that logs eax. The held-input strength (0x006A7C8C) returns
its listed value in st0. Every stub's return list is kept in the vector under "ret_XXXXXXXX". The x87 control word is the 53-bit one the original runs with.
"""

import struct

from vectors import write
from vectors_low import Stub, scenario

FPU = {"fpcw": 0x027F}
NAN = 0x7FC00000
INF = 0x7F800000
NEG_INF = 0xFF800000

PLAYER = 0x40200000
PLAYER_SIZE = 0x1000
TARGET = 0x40210000
TARGET_SIZE = 0x1200
BANK = PLAYER + 0x628
KEY_GLOBAL = 0xA0F674
THRESHOLD_GLOBAL = 0x93C754

IMAGE = {}


class EaxStub(Stub):
    """A logging stub for a callee whose argument arrives in eax; the log shows it as eax."""

    def code(self, page):
        """The plain stub body behind a two-byte mov ecx, eax."""
        raw = super().code(page)
        if raw[0x37E:0x380] != b"\xcc\xcc":
            raise ValueError("stub body too long")
        return b"\x89\xc1" + raw[:0x37E] + raw[0x380:]

    def line(self, entry, frame=None):
        """The logged line with ecx renamed to eax."""
        return super().line(entry, frame).replace(" ecx=", " eax=", 1)


def blob(size, cells=None, seed=0x5A):
    """A region body of size bytes with (offset: value) cells; ("h", v) is a word and ("b", v) a byte."""
    data = bytearray(bytes([seed]) * size)
    for offset, value in (cells or {}).items():
        if isinstance(value, tuple) and value[0] == "h":
            struct.pack_into("<H", data, offset, value[1] & 0xFFFF)
        elif isinstance(value, tuple) and value[0] == "b":
            data[offset] = value[1] & 0xFF
        else:
            struct.pack_into("<I", data, offset, value & 0xFFFFFFFF)
    return bytes(data)


def stubs(rets):
    """Every callee of the dispatch."""
    def ret(ident):
        return rets.get(ident, [0])

    return [Stub(0x006A7C24, regs=("ecx",), args=1, pop=4, ret=ret(0x006A7C24)),
            Stub(0x006A7CEC, regs=("ecx",), args=1, pop=4, ret=ret(0x006A7CEC)),
            Stub(0x006A7CC4, regs=("ecx",), args=1, pop=4, ret=ret(0x006A7CC4)),
            Stub(0x006A7C8C, regs=("ecx",), ret=ret(0x006A7C8C), st0=True),
            Stub(0x006A7CAC, regs=("ecx",), ret=ret(0x006A7CAC)),
            Stub(0x0068C160, regs=("ecx",), ret=ret(0x0068C160)),
            Stub(0x007B4D18, args=1, ret=ret(0x007B4D18)),
            Stub(0x0068C190, regs=("ecx",), args=2, pop=8, ret=ret(0x0068C190)),
            Stub(0x0071825C, args=2, ret=ret(0x0071825C)),
            Stub(0x006A9F60, args=1, ret=ret(0x006A9F60)),
            EaxStub(0x0068C10D, regs=("ecx",), ret=ret(0x0068C10D)),
            Stub(0x006AA040, args=1, ret=ret(0x006AA040)),
            Stub(0x0068AA04, regs=("ecx",), args=1, pop=4, ret=ret(0x0068AA04)),
            Stub(0x0068AA6C, regs=("ecx",), args=1, pop=4, ret=ret(0x0068AA6C)),
            Stub(0x0068AA8C, regs=("ecx",), ret=ret(0x0068AA8C)),
            Stub(0x0068AADC, regs=("ecx",), args=1, pop=4, ret=ret(0x0068AADC)),
            Stub(0x0069A8C0, regs=("ecx",), args=1, pop=4, ret=ret(0x0069A8C0)),
            Stub(0x0069A088, regs=("ecx",), args=1, pop=4, ret=ret(0x0069A088)),
            Stub(0x006994D4, regs=("ecx",), args=1, pop=4, ret=ret(0x006994D4)),
            Stub(0x00698A08, regs=("ecx",), args=2, pop=8, ret=ret(0x00698A08)),
            Stub(0x0068C038, regs=("ecx",), args=1, pop=4, ret=ret(0x0068C038)),
            Stub(0x007C00C4, ret=ret(0x007C00C4)),
            Stub(0x007C00D0, ret=ret(0x007C00D0)),
            Stub(0x007C00DC, ret=ret(0x007C00DC)),
            Stub(0x00791B48, ret=ret(0x00791B48)),
            Stub(0x0078FD68, regs=("ecx",), args=1, pop=4, ret=ret(0x0078FD68))]


def player_cells(cells=None):
    """The player's cells: the player id, the heading, the flags, the target pointer and the palette locks."""
    base = {0x1C: ("h", 0x0005), 0x60: 0x11223344, 0x350: 0, 0x45C: TARGET, 0x538: 0, 0x464: ("h", 0x7777), 0x4E6: ("h", 0x6666),
            0x8A4: ("h", 0x5555), 0x354: ("b", 0xA1), 0x355: ("b", 0xA2)}
    base.update(cells or {})
    return base


def run(rets, cells=None, key=0x1234, threshold=0x3F000000, target_word=0x0123):
    """One dispatch scenario."""
    full = blob(PLAYER_SIZE, player_cells(cells))
    # only the cells the function touches: the player id, heading, flags, selected slot bytes, target pointer, palette locks and mode words
    spans = [(0x1C, 4), (0x60, 4), (0x350, 8), (0x45C, 4), (0x464, 4), (0x4E6, 4), (0x538, 4), (0x8A4, 4)]
    regions = [(PLAYER + start, full[start:start + length]) for start, length in spans]
    regions += [(TARGET + 0x108C, blob(4, {0: ("h", target_word)}, seed=0x33)), (KEY_GLOBAL, struct.pack("<I", key)),
                (THRESHOLD_GLOBAL, struct.pack("<I", threshold))]
    extra = {"ret_%08X" % ident: values for ident, values in rets.items()}
    return scenario(IMAGE["read"], 0x0068A40C, 1528, regions, stubs(rets), ecx=PLAYER, registers=dict(FPU), **extra)


def slot_rets(category, value, extra=None, first=True):
    """The palette slot readers' returns for one slot, merged into the extra returns."""
    rets = dict(extra or {})
    rets.setdefault(0x0068AA04, []).append(category)
    rets.setdefault(0x0068AA6C, []).append(value)
    return rets


# every category with its callee results: (category word, sub-action word, the extra returns)
def category_cases():
    """The slot categories: skipped, attack, technique, hotbar, item, queued action and unknown, each with its callee outcomes."""
    cases = []
    for category in (0, 1, 7, 0x7FFF, 0xFFFF, 0x8000):
        cases.append((category, 0x0009, {}))
    for ok in (0, 1):
        for value in (0x0000, 0x0003, 0xFFFE, 0x7FFF, 0x10004):
            cases.append((2, value, {0x006994D4: [ok]}))
    for strength in (0.0, 0.25, 0.5, 0.5000001, 1.0, -1.0):
        bits = struct.unpack("<I", struct.pack("<f", strength))[0]
        cases.append((2, 0x0004, {0x006994D4: [1], 0x006A7C8C: [bits], 0x006A7CAC: [0x4000], 0x0068C038: [0xBEEF]}))
    for strength in (NAN, INF, NEG_INF, 0x80000000, 0x00000001):
        cases.append((2, 0xFFFF, {0x006994D4: [1], 0x006A7C8C: [strength], 0x006A7CAC: [0x0123], 0x0068C038: [0xFFFF0001]}))
    for ok in (0, 1):
        for value in (0x0001, 0xFFFD, 0x20008):
            cases.append((3, value, {0x0069A088: [ok]}))
    for lock, use in ((0, 0), (0, 1), (1, 0), (1, 1)):
        for value in (0x0002, 0xFFFF):
            cases.append((4, value, {0x0068AA8C: [lock], 0x0068AADC: [use]}))
    for ok in (0, 1):
        for value in (0x0004, 0x8000, 0xFFFC):
            cases.append((5, value, {0x0069A8C0: [ok]}))
    for ok in (0, 1):
        cases.append((6, 0x0006, {0x0068C10D: [ok]}))
    return cases


def generate(read):
    """Write the dispatch fixture."""
    IMAGE["read"] = read
    vectors = []
    TRUE = [1]

    # the touch dispatch branch
    for flags in (0, 2, 0xFFFFFFFD, 0x350, 1):
        for key in (0x1234, 0):
            vectors.append(run({0x006A7C24: TRUE}, {0x350: flags}, key=key))
    for record in (0, 1):
        for entity in (0, 0x40ABCDEF):
            for valid in (0, 1):
                for word in (0x0123, 0xFFFF):
                    rets = {0x006A7C24: TRUE, 0x0068C160: [record], 0x007B4D18: [entity], 0x0068C190: [valid]}
                    vectors.append(run(rets, key=0x55, target_word=word))

    # the first key branch: the flag gate and the queued action
    for flags in (4, 0xFFFFFFFB, 6, 0):
        vectors.append(run({0x006A7C24: [0, 1], 0x006A7CEC: [0x10]}, {0x350: flags}))
    for locked in (0, 1, 0x80000000):
        for active in (0, 1):
            for can in (0, 1):
                rets = {0x006A7C24: [0, 1], 0x006A7CEC: [0x40], 0x006A9F60: [active], 0x0068C10D: [can]}
                vectors.append(run(rets, {0x538: locked}))
    for category, value, extra in category_cases():
        rets = slot_rets(category, value, extra)
        rets[0x006A7C24] = [0, 1]
        rets[0x006A7CEC] = [0x77]
        vectors.append(run(rets, {0x538: 1}))

    # the second key branch
    for flags in (8, 0xFFFFFFF7, 0xC, 4, 0):
        vectors.append(run({0x006A7C24: [0, 0, 1], 0x006A7CEC: [1], 0x006A7CC4: [2]}, {0x350: flags}))
    for category, value, extra in category_cases():
        rets = slot_rets(category, value, extra)
        rets[0x006A7C24] = [0, 0, 1]
        rets[0x006A7CC4] = [0x99]
        vectors.append(run(rets, {0x350: 4}))

    # the blocking states and the hotkey loop
    for blocked in range(1, 8):
        rets = {0x007C00C4: [blocked & 1], 0x007C00D0: [(blocked >> 1) & 1], 0x007C00DC: [(blocked >> 2) & 1], 0x0078FD68: [1]}
        vectors.append(run(rets))
    vectors.append(run({0x0078FD68: [0]}))
    for down in range(10):
        for flags in (0, 1 << (4 + down), 0xFFFFFFFF ^ (1 << (4 + down))):
            rets = {0x0078FD68: [1 if k == down else 0 for k in range(10)], 0x00791B48: [0x40AA0000]}
            rets.update(slot_rets(2, 0x0001, {0x006994D4: [1], 0x006A7C8C: [0x3F800000], 0x006A7CAC: [0x2222], 0x0068C038: [0x3333]}))
            vectors.append(run(rets, {0x350: flags}))
    for category, value, extra in category_cases():
        rets = slot_rets(category, value, extra)
        rets[0x0078FD68] = [1]
        rets[0x00791B48] = [0x40AA0000]
        vectors.append(run(rets))
    # several hotkeys down: failures fall through to the next slot, the first success ends the loop
    for first_ok in (0, 1):
        rets = {0x0078FD68: [1, 1, 0, 1], 0x00791B48: [0x40AA0000]}
        rets[0x0068AA04] = [6, 5, 5]
        rets[0x0068AA6C] = [0, 0x0021, 0x0022]
        rets[0x0068C10D] = [first_ok]
        rets[0x0069A8C0] = [0, 1]
        vectors.append(run(rets, {0x350: 0x00000010}))
    rets = {0x0078FD68: [1] * 10}
    rets[0x0068AA04] = [0, 1, 7, 6, 4, 3, 2, 5, 5, 5]
    rets[0x0068AA6C] = list(range(10))
    rets[0x006994D4] = [0]
    rets[0x0069A088] = [0]
    rets[0x0068AA8C] = [1]
    rets[0x0068AADC] = [0]
    rets[0x0069A8C0] = [0, 0, 0]
    rets[0x0068C10D] = [0]
    vectors.append(run(rets))
    write("0068A40C_player_palette_input_dispatch.json", vectors)
