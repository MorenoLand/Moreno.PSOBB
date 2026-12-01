"""Unicorn golden vectors for the functions below 0x00600000 (batches L1 and up).

Every vector runs one original function with explicit memory regions and logging stubs patched over its callees.
A vector records the regions before and after, eax, and one line per stub call, so the C# tests can rebuild the
same memory, replay the port against a recording host and compare.
"""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from vectors import STACK, execute, image_reader, write  # noqa: E402
from unicorn.x86_const import UC_X86_REG_EAX  # noqa: E402

LOG = 0x41000000
LOG_COUNT = LOG
LOG_ENTRIES = LOG + 0x100
LOG_ENTRY = 0x100
LOG_SIZE = 0x100 + 0x40 * LOG_ENTRY
STUBS = 0x41100000
STUB_PAGE = 0x400
FS_BASE = 0x41300000
FS_SENTINEL = 0x12345678


class Stub:
    """A logging stub patched over one callee.

    ident: the number logged for each call (the callee address by convention).
    args: the stack arguments logged. regs: the registers logged ("ecx", "edx").
    ret: the eax value, or a list of values for successive calls. pop: bytes the stub pops (ret N).
    deref: (source, length) pairs copied into the log. A source is an argument index or "ecx"/"edx" (the bytes it points
    at), or (source, inner, skip): the pointer is the dword at source+inner (inner None: source itself), plus skip.
    stores: (address, value) dwords the stub writes before it returns.
    """

    def __init__(self, ident, args=0, regs=(), ret=0, pop=0, deref=(), stores=()):
        self.ident, self.args, self.regs, self.pop = ident, args, tuple(regs), pop
        self.ret = list(ret) if isinstance(ret, (list, tuple)) else [ret]
        self.deref, self.stores = list(deref), list(stores)

    def code(self, page):
        """Return the stub body placed at page (its return table at +0x380, call counter at +0x3C0)."""
        table, counter = page + 0x380, page + 0x3C0
        body = b"\x56\x57"
        body += b"\xa1" + struct.pack("<I", LOG_COUNT) + b"\xc1\xe0\x08\x05" + struct.pack("<I", LOG_ENTRIES)
        body += b"\xc7\x00" + struct.pack("<I", self.ident & 0xFFFFFFFF) + b"\x89\x48\x04\x89\x50\x08"
        for k in range(8):
            body += b"\x8b\x74\x24" + bytes([0x0C + 4 * k]) + b"\x89\x70" + bytes([0x0C + 4 * k])
        body += b"\xff\x05" + struct.pack("<I", LOG_COUNT)
        offset = 0x2C
        for source, length in self.deref:
            inner, skip = None, 0
            if isinstance(source, tuple):
                source, inner, skip = (source + (0,))[:3]
            if source == "ecx":
                body += b"\x8b\x70\x04"
            elif source == "edx":
                body += b"\x8b\x70\x08"
            else:
                body += b"\x8b\x70" + bytes([0x0C + 4 * source])
            if inner is not None:
                body += b"\x8b\xb6" + struct.pack("<I", inner)
            if skip:
                body += b"\x81\xc6" + struct.pack("<I", skip)
            body += b"\x8d\xb8" + struct.pack("<I", offset)
            body += b"\x85\xf6\x74\x09\x51\xb9" + struct.pack("<I", length) + b"\xf3\xa4\x59"
            offset += length
        if offset > LOG_ENTRY:
            raise ValueError("deref data does not fit a log entry")
        body += b"\x5f\x5e"
        for address, value in self.stores:
            body += b"\xc7\x05" + struct.pack("<II", address, value & 0xFFFFFFFF)
        body += b"\x8b\x15" + struct.pack("<I", counter) + b"\x8b\x04\x95" + struct.pack("<I", table)
        body += b"\xff\x05" + struct.pack("<I", counter)
        body += b"\xc2" + struct.pack("<H", self.pop) if self.pop else b"\xc3"
        if len(body) > 0x380:
            raise ValueError("stub body too long")
        values = (self.ret + [self.ret[-1]] * 16)[:16]
        return body.ljust(0x380, b"\xcc") + b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in values) + bytes(0x40)

    def line(self, entry):
        """Format one logged call the way the C# CallLog does."""
        ident, ecx, edx = struct.unpack_from("<3I", entry, 0)
        args = struct.unpack_from("<8I", entry, 0x0C)
        text = f"{ident:08x}"
        if "ecx" in self.regs:
            text += f" ecx={word(ecx)}"
        if "edx" in self.regs:
            text += f" edx={word(edx)}"
        text += "".join(f" {word(a)}" for a in args[: self.args])
        offset = 0x2C
        for source, length in self.deref:
            base = source[0] if isinstance(source, tuple) else source
            pointer = {"ecx": ecx, "edx": edx}[base] if isinstance(base, str) else args[base]
            text += " +" + (entry[offset: offset + length].hex() if pointer else "null")
            offset += length
        return text


def word(value):
    """Format a logged dword; addresses on the machine stack print as "stack", since the port's records live elsewhere."""
    return "stack" if STACK - 0x10000 <= value < STACK else f"{value:08x}"


def scenario(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), registers=None, count=1000000, **extra):
    """Run entry with the given regions and stubs and return one vector."""
    regions = [(address, bytes(data)) for address, data in regions]
    regions.append((FS_BASE, struct.pack("<I", FS_SENTINEL) + bytes(0x7C)))
    memory = list(regions) + [(LOG, bytes(LOG_SIZE))]
    by_ident = {}
    for index, stub in enumerate(stubs):
        page = STUBS + STUB_PAGE * index
        memory.append((page, stub.code(page)))
        target = stub.ident
        memory.append((target, b"\xe9" + struct.pack("<i", page - (target + 5))))
        by_ident[stub.ident & 0xFFFFFFFF] = stub
    values = dict(registers or {})
    values.setdefault("ecx", ecx)
    values.setdefault("edx", edx)
    machine, captured = execute(read, None, entry, size, stack, values, memory,
                                [(a, len(d)) for a, d in regions] + [(LOG, LOG_SIZE)], fs_base=FS_BASE, count=count)
    log = bytes(captured[LOG])
    calls = []
    for k in range(struct.unpack_from("<I", log, 0)[0]):
        raw = log[0x100 + LOG_ENTRY * k: 0x100 + LOG_ENTRY * (k + 1)]
        calls.append(by_ident[struct.unpack_from("<I", raw, 0)[0]].line(raw))
    vector = {"entry": entry, "ecx": values["ecx"], "edx": values["edx"], "stack": [v & 0xFFFFFFFF for v in stack]}
    vector.update(extra)
    vector["eax"] = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    vector["regions"] = [[a, d.hex()] for a, d in regions]
    vector["after"] = [[a, bytes(captured[a]).hex()] for a, _ in regions]
    vector["calls"] = calls
    return vector


def dword(value):
    """Pack one dword."""
    return struct.pack("<I", value & 0xFFFFFFFF)


def fill(size, seed=0xEE):
    """A recognizable region body."""
    return bytes([seed]) * size


OBJECT = 0x40200000
OBJECT2 = 0x40210000


# Batch L1: the f256_ad_pic_2 / f256_backtext screens at 0x00401000..0x004015CC.

def ad_screen_vectors(read):
    """Batch L1: 0x00401000..0x004015CC, the advertisement picture and back-text screens."""
    vectors = []
    globals_a3a6 = 0x00A3A6A0
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)

    def globals_image(**cells):
        image = bytearray(fill(0x50, 0x5A))
        for address, value in cells.items():
            struct.pack_into("<I", image, int(address, 16) - globals_a3a6, value)
        return bytes(image)

    # 0x00401000: three float defaults.
    vectors.append(scenario(read, 0x00401000, 31, [(globals_a3a6, globals_image())]))

    # 0x00401044 / 0x00401260: destructors (vtables 0xAF2028 / 0xAF2060); 0x00401020 / 0x0040123C deleting forms.
    for dtor, dtor_size, deleting in ((0x00401044, 77, 0x00401020), (0x00401260, 77, 0x0040123C)):
        vectors.append(scenario(read, dtor, dtor_size, [(OBJECT, fill(0x40))], [base_dtor], ecx=OBJECT))
        for flags in (0, 1, 2, 3):
            vectors.append(scenario(read, deleting, 33, [(OBJECT, fill(0x40))], [base_dtor, free], ecx=OBJECT, stack=[flags]))

    # 0x00401094 / 0x004012B0: release the texture list held in 0xA3A6C0 / 0xA3A6C8.
    release = Stub(0x00829DE0, regs=("ecx",))
    for entry, cell in ((0x00401094, "A3A6C0"), (0x004012B0, "A3A6C8")):
        for held in (0, 0x009A2D00):
            vectors.append(scenario(read, entry, 26, [(globals_a3a6, globals_image(**{cell: held}))], [release]))

    # 0x00401220 / 0x0040141C: register the texture lists by archive name.
    register = Stub(0x0081A934, args=2, deref=[(0, 16)])
    for entry in (0x00401220, 0x0040141C):
        regions = [(globals_a3a6, globals_image()), (0x008F8520, read(0x008F8520, 0x20)), (0x008F85A0, read(0x008F85A0, 0x20))]
        vectors.append(scenario(read, entry, 25, regions, [register]))

    # 0x0040115C: the full-screen black quad at depth [0x8F8490] + this+0x1C.
    quad = Stub(0x0082B5D8, args=4, deref=[((0, None, 8), 8), ((0, 0), 32), ((0, 4), 16)])
    for depth in (0.0, 0.5, -2.25, 1000.0):
        image = bytearray(fill(0x40))
        struct.pack_into("<f", image, 0x1C, depth)
        vector = scenario(read, 0x0040115C, 193, [(OBJECT, bytes(image)), (0x008F8490, read(0x008F8490, 4))],
                          [quad], ecx=OBJECT, depth=depth)
        vectors.append(vector)

    # 0x004010E4: the picture screen's draw step.
    state = Stub(0x0082ACFC, args=2)
    strips, restore, reset = Stub(0x00415BCC, args=4), Stub(0x007A9318), Stub(0x007A93D8)
    for loaded, deferred, mode in ((0, 0, 0), (0, 1, 0), (5, 0, 0), (5, 0, 1), (5, 0, 2)):
        image = bytearray(fill(0x40))
        struct.pack_into("<II", image, 0x1C, 0x3F000000, loaded)
        vectors.append(scenario(read, 0x004010E4, 119, [(OBJECT, bytes(image)), (0x00A16380, dword(mode))],
                                [Stub(0x008173D0, regs=("ecx",), ret=deferred), quad, state, strips, restore, reset], ecx=OBJECT,
                                deferred=deferred))

    # 0x0040131C: the back-text screen's draw step.
    draw_stubs = [Stub(0x0082BB30, regs=("ecx",)), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082BB60, regs=("ecx", "edx")),
                  Stub(0x0082B440, args=1, regs=("ecx",), pop=4, deref=[("ecx", 32)]), Stub(0x004AC444), state, restore, reset]
    for loaded, deferred, mode, frame in ((0, 0, 0, 9), (0, 1, 0, 9), (7, 0, 1, 9), (7, 0, 0, 0), (7, 0, 0, 10), (7, 0, 0, -10),
                                          (7, 0, 0, 0x7FFFFFFF), (7, 0, 0, -0x80000000)):
        image = bytearray(fill(0x40))
        struct.pack_into("<iII", image, 0x1C, frame, 0x1234, loaded)
        vectors.append(scenario(read, 0x0040131C, 255,
                                [(OBJECT, bytes(image)), (0x00A16380, dword(mode)), (globals_a3a6, globals_image(A3A6C8=0x009A2D5C))],
                                [Stub(0x008173D0, regs=("ecx",), ret=deferred)] + draw_stubs, ecx=OBJECT, deferred=deferred))

    # 0x00401438: the back-text controller's deleting destructor (vtable 0xAF20C0) and 0x00401504 its factory.
    for flags, children in ((0, (0, 0, 0)), (1, (OBJECT2, 0, OBJECT2 + 0x20)), (3, (OBJECT2, OBJECT2 + 0x10, OBJECT2 + 0x20)),
                            (2, (0, OBJECT2 + 0x10, 0))):
        image = bytearray(fill(0x40))
        struct.pack_into("<3I", image, 0x2C, *children)
        child = bytearray(fill(0x30, 0x11))
        struct.pack_into("<H", child, 0x18, 0x8000)
        vectors.append(scenario(read, 0x00401438, 201,
                                [(OBJECT, bytes(image)), (OBJECT2, bytes(child)), (globals_a3a6, globals_image(A3A6DC=OBJECT))],
                                [base_dtor, free], ecx=OBJECT, stack=[flags]))
    for existing, allocated in ((OBJECT, OBJECT2), (0, OBJECT2), (0, 0)):
        regions = [(OBJECT2, fill(0x38)), (globals_a3a6, globals_image(A3A6DC=existing)), (0x009A2D78, dword(0x00A3A6E0))]
        vectors.append(scenario(read, 0x00401504, 197, regions,
                                [Stub(0x005CABA4, args=1, ret=allocated), Stub(0x008193CC, args=1, regs=("ecx",), pop=4)],
                                stack=[0x40220000, 0x55AA], allocated=allocated))

    # 0x004015CC: the back-text controller's step through the handler table at 0x9A2D68.
    handlers = [0x004027A0, 0x004015F8, 0x00402710, 0x0061CDB0]
    for state_before, previous, held, next_state in ((0, 0, 4, 0), (1, 1, 4, 1), (2, 1, 9, 2), (1, 1, 9, 3), (3, 3, 0, 3)):
        image = bytearray(fill(0x40))
        struct.pack_into("<3I", image, 0x1C, state_before, previous, held)
        stubs = [Stub(h, regs=("ecx",), stores=[(OBJECT + 0x1C, next_state)] if h == handlers[state_before] else []) for h in handlers]
        vectors.append(scenario(read, 0x004015CC, 41, [(OBJECT, bytes(image)), (0x009A2D68, read(0x009A2D68, 16))], stubs,
                                ecx=OBJECT, nextState=next_state))
    write("00401000_family.json", vectors)


# Batch L2: the character figure (vtable 0xAF2308) and its neighbours at 0x00406714..0x0040743C.

FIGURE = 0x40200000
MODEL = 0x40210000
PLAYER = 0x40220000
ARCHIVE = 0x40230000
POSE = 0x40240000
BUFFER = 0x40250000


def character_figure_vectors(read):
    """Batch L2: 0x00406714..0x0040743C, the character figure, its motion archive and the online-scene globals."""
    vectors = []
    slots_base = 0x00A3ABC8
    stage_base = 0x00A3AF94
    rodata = [(0x008F89B4, read(0x008F89B4, 4)), (0x008F89CC, read(0x008F89CC, 0x28))]

    def slots(table=(0, 0, 0, 0), archive=ARCHIVE):
        image = bytearray(fill(0x24, 0x5A))
        struct.pack_into("<4II", image, 0x0C, *table, archive)
        return slots_base, bytes(image)

    def stage(held=0, current=0x77777777):
        return stage_base, struct.pack("<II", held, current)

    def figure(**fields):
        image = bytearray(fill(0x200))
        for offset, value in fields.items():
            struct.pack_into("<I", image, int(offset[1:], 16), value & 0xFFFFFFFF)
        return FIGURE, bytes(image)

    def archive_region():
        image = bytearray(fill(0x440, 0x33))
        struct.pack_into("<I", image, 0x430, 0x13572468)
        return ARCHIVE, bytes(image)

    def player_region():
        return PLAYER, bytes((k * 7 + 3) & 0xFF for k in range(0x400))

    def model_region(ready=0, **fields):
        image = bytearray(fill(0x4D0, 0x44))
        struct.pack_into("<I", image, 0x4C8, ready)
        for offset, value in fields.items():
            struct.pack_into("<I", image, int(offset[1:], 16), value & 0xFFFFFFFF)
        return MODEL, bytes(image)

    def looked(image, look):
        flags, kind = look
        struct.pack_into("<I", image, 0x154, flags)
        image[0x151] = kind
        return bytes(image)

    free, new = Stub(0x00857E98, args=1), Stub(0x008581C5, args=1, ret=BUFFER)
    delete_model, delete_archive = Stub(0x004066CC, args=1, regs=("ecx",), pop=4), Stub(0x004066A8, args=1, regs=("ecx",), pop=4)
    destroy_base = Stub(0x007A9F38, regs=("ecx",))
    stage_state = Stub(0x004104CC, args=1, regs=("ecx",), pop=4)
    create_stage = Stub(0x00410500, args=2)
    animate, preset = Stub(0x007AA094, regs=("ecx",)), Stub(0x007AA4C8, args=1, regs=("ecx",), pop=4)

    # 0x00406714: the figure's destructor.
    for slot, table, buffer, model, held in ((0, (FIGURE, 0, 0, 0), BUFFER, MODEL, 0x40260000), (2, (0, 0, 0, 0), 0, 0, 0),
                                              (3, (0, 0, 0, FIGURE), BUFFER, 0, 0x40260000), (1, (0, FIGURE, 0, 0), 0, MODEL, 0)):
        vectors.append(scenario(read, 0x00406714, 198, [figure(x10c=slot, xe0=buffer, x190=model), slots(table), stage(held)],
                                [free, delete_model, destroy_base], ecx=FIGURE))

    # 0x004067DC: store the low word of the argument at +0x94.
    for value in (0, 0x1234, 0xFFFF, 0xABCD8001):
        vectors.append(scenario(read, 0x004067DC, 15, [figure()], ecx=FIGURE, stack=[value]))

    # 0x004067EC: delete the motion archive held at 0xA3ABE4.
    for held in (0, ARCHIVE):
        vectors.append(scenario(read, 0x004067EC, 30, [slots(archive=held)], [delete_archive]))

    # 0x0040680C: place the figure for its mode (+0x104) and variant (+0x108).
    placements = [(0, 0), (-1, 0), (-0x80000000, 2), (1, 0), (2, 3), (6, 1), (0x7FFFFFFF, 0)]
    placements += [(3, n) for n in (0, 1, 2, 3, -1, 7, 1000, -0x80000000)]
    placements += [(4, n) for n in (0, 1, 2, 3, -5, 11, 123456, 0x7FFFFFFF)]
    placements += [(5, n) for n in (0, 1, 2, 3)]
    for mode, variant in placements:
        vectors.append(scenario(read, 0x0040680C, 585, [figure(x104=mode, x108=variant)] + rodata, ecx=FIGURE, stack=[0x5555]))

    tag = (0x009A2F50, read(0x009A2F50, 4))

    # 0x00406A58: initialize the figure (mode argument); 0x00406B50 construct it; 0x00406AB4 create it in its slot.
    for mode, buffer in ((0, BUFFER), (3, 0), (5, BUFFER)):
        vectors.append(scenario(read, 0x00406A58, 92, [figure(x108=2), tag] + rodata,
                                [Stub(0x008581C5, args=1, ret=buffer), create_stage], ecx=FIGURE, stack=[mode], buffer=buffer))
    construct_base = Stub(0x007A9E5C, args=1, regs=("ecx",), pop=4)
    for parent, mode, variant, slot in ((0x40270000, 4, 2, 1), (0, 0, 0, 0), (0x40270000, 5, 3, 3)):
        vectors.append(scenario(read, 0x00406B50, 133, [figure(), tag] + rodata, [construct_base, new, create_stage],
                                ecx=FIGURE, stack=[parent, mode, variant, slot], buffer=BUFFER))
    for slot, table, allocated in ((1, (0, 0, 0, 0), FIGURE), (2, (0, 0, MODEL, 0), FIGURE), (0, (0, 0, 0, 0), 0),
                                   (3, (MODEL, 0, 0, 0), FIGURE)):
        vectors.append(scenario(read, 0x00406AB4, 153, [figure(), slots(table), tag] + rodata,
                                [Stub(0x005CABA4, args=1, ret=allocated), construct_base, new, create_stage],
                                stack=[0x40270000, 4, 1, slot], allocated=allocated, buffer=BUFFER))

    # 0x00406FC8 / 0x00407008 / 0x00407048: pick the motion of a group by the record flags (+0x154 bit 1, +0x151 == 6).
    looks = ((0, 6), (2, 6), (2, 5), (0xFFFFFFFD, 6), (0xFFFFFFFF, 0x86), (2, 0x46))
    for entry in (0x00406FC8, 0x00407008, 0x00407048):
        for look in looks:
            vectors.append(scenario(read, entry, 61, [(FIGURE, looked(bytearray(figure()[1]), look))], ecx=FIGURE))

    # 0x0040733C: bind the motion archive and apply the idle preset.
    for look in looks[:3]:
        vectors.append(scenario(read, 0x0040733C, 106, [(FIGURE, looked(bytearray(figure()[1]), look)), slots(), archive_region()],
                                [preset], ecx=FIGURE))

    # 0x00406BD8: the figure's step.
    cases = [
        # state, pending, model, mode, spin, counter, ready, look, held, allocated
        (0, 0, 0, 0, 0, 0, 0, 0, 0, BUFFER), (0, 3, MODEL, 0, 0, 0, 0, 0, 0x40260000, BUFFER),
        (0, 0, MODEL, 0, 0, 0, 0, 0, 0x40260000, BUFFER), (0, 1, 0, 0, 0, 0, 0, 0, 0, BUFFER),
        (1, 2, MODEL, 0, 0, 0, 0, 0, 0x40260000, BUFFER), (1, 0, MODEL, 0, 0, 0, 0, 1, 0x40260000, MODEL),
        (1, 0, 0, 0, 0, 0, 0, 2, 0, MODEL), (1, 0, 0, 0, 0, 0, 0, 0, 0x40260000, 0),
        (1, 0, 0, 4, 0, 0, 0, 1, 0x40260000, MODEL), (1, 0, MODEL, -1, 0, 0, 0, 2, 0, MODEL),
        (2, 4, MODEL, 0, 0, 0, 0, 0, 0x40260000, BUFFER), (2, 1, 0, 0, 0, 0, 0, 0, 0, BUFFER),
        (2, 0, MODEL, 0, 0, 0, 0, 0, 0x40260000, BUFFER), (2, 0, MODEL, 0, 0, 0, 5, 0, 0x40260000, BUFFER),
        (2, 0, MODEL, 0, 0, 0, 0, 0, 0, BUFFER),
        (3, 2, MODEL, 0, 1, 7, 0, 0, 0x40260000, BUFFER), (3, -3, 0, 0, 1, 7, 0, 0, 0, BUFFER),
        (3, 0, MODEL, 0, 1, 7, 0, 0, 0x40260000, BUFFER), (3, 0, MODEL, 0, 0, 7, 0, 0, 0x40260000, BUFFER),
        (3, 0, MODEL, 0, 2, 899, 0, 1, 0x40260000, BUFFER), (3, 0, MODEL, 0, 1, 1349, 0, 2, 0x40260000, BUFFER),
        (3, 0, MODEL, 0, 1, 1799, 0, 0, 0, BUFFER), (3, 0, MODEL, 0, 1, 2249, 0, 1, 0x40260000, BUFFER),
        (3, 0, MODEL, 0, 0, 2249, 0, 2, 0x40260000, BUFFER), (3, 0, MODEL, 0, 1, -1, 0, 0, 0x40260000, BUFFER),
        (3, 0, MODEL, 0, 1, 0x7FFFFFFF, 0, 0, 0, BUFFER), (3, 0, MODEL, 0, 1, 2250, 0, 0, 0x40260000, BUFFER),
        (4, 0, MODEL, 0, 1, 0, 0, 0, 0x40260000, BUFFER), (-1, 5, MODEL, 0, 1, 0, 0, 0, 0, BUFFER),
    ]
    for state, pending, model, mode, spin, counter, ready, look, held, allocated in cases:
        image = bytearray(figure(xfc=state, x100=pending, x190=model, x104=mode, x11c=spin, x118=counter, x60=0x12345)[1])
        stubs = [delete_model, stage_state, preset, animate, Stub(0x006C1BCC, args=1, ret=PLAYER),
                 Stub(0x008581C5, args=1, ret=allocated), Stub(0x004EBA6C, args=3, regs=("ecx",), pop=12)]
        vectors.append(scenario(read, 0x00406BD8, 1008,
                                [(FIGURE, looked(image, looks[look])), model_region(ready), player_region(), slots(), stage(held),
                                 archive_region()],
                                stubs, ecx=FIGURE, allocated=allocated, player=PLAYER))

    # 0x00407084 / 0x00407098: draw the figure in state 3; 0x004071C4 / 0x004071E8 its pose and tint passes.
    draw_stubs = [Stub(0x0082D7B0), Stub(0x0082D838, regs=("ecx",), deref=[("ecx", 12)]), Stub(0x0082D8BC, regs=("ecx", "edx")),
                  Stub(0x00829CC8, regs=("ecx",)), Stub(0x007AA8C8, regs=("ecx",)), Stub(0x0082D990, regs=("ecx",)),
                  Stub(0x006926E8, args=1), Stub(0x0082DA80), Stub(0x004E71A8), Stub(0x004E71C8),
                  Stub(0x0082D710, args=1, deref=[(0, 16)])]
    render_flags = (0x00AF034C, struct.pack("<I", 0x00F0F0F2) + fill(0x10, 0x21) + struct.pack("<II", 0x11223344, 0x55667788))
    render_saved = (0x00AAB500, fill(0x1C, 0x99))
    scale = (0x008F89B4, read(0x008F89B4, 4))

    def draw_regions(tint, glow, colors=(0x40, 0x80, 0xFF), state=3):
        image = bytearray(figure(xfc=state, x190=MODEL, xe0=BUFFER, xf8=POSE, x38=0x3F800000, x3c=0xC1200000, x40=0xC2DC0000,
                                 x60=0xF3D5)[1])
        struct.pack_into("<3h", image, 0x162, *colors)
        model = model_region(0, x4b8=tint, x4bc=glow, x4c0=0x40280000, x4c4=0x2468ACE0)
        return [(FIGURE, bytes(image)), model, (POSE, fill(0x10, 0x7C)), render_flags, render_saved, scale]

    for state in (3, 2, 0, 4):
        vectors.append(scenario(read, 0x00407084, 18, draw_regions(0x40290000, 0x402A0000, state=state), draw_stubs, ecx=FIGURE))
    for tint, glow, colors in ((0, 0, (0, 0, 0)), (0, 0x402A0000, (1, 2, 3)), (0x40290000, 0, (255, 128, -1)),
                               (0x40290000, 0x402A0000, (-32768, 32767, 77))):
        vectors.append(scenario(read, 0x00407098, 300, draw_regions(tint, glow, colors), draw_stubs, ecx=FIGURE))
    for argument, word_before in ((0, 0x0000), (0x13579BDF, 0x1234), (0xFFFFFFFF, 0xFF7F)):
        pose = bytearray(fill(0x10, 0x7C))
        struct.pack_into("<H", pose, 0x0A, word_before)
        vectors.append(scenario(read, 0x004071C4, 35, [figure(xf8=POSE), (POSE, bytes(pose))], draw_stubs, ecx=FIGURE,
                                stack=[argument]))
    for colors in ((0, 0, 0), (255, 255, 255), (-1, 1000, -32768), (17, 34, 51)):
        record = bytearray(fill(0x70, 0x3C))
        struct.pack_into("<3h", record, 0x42, *colors)
        vectors.append(scenario(read, 0x004071E8, 174, [(PLAYER, bytes(record)), render_flags, render_saved, scale],
                                draw_stubs, ecx=FIGURE, stack=[0x40290000, PLAYER]))

    # 0x00407298: three float defaults.
    vectors.append(scenario(read, 0x00407298, 31, [slots()]))

    # 0x004072B8: create the motion archive "charamakingmot.bml" and hold it at 0xA3ABE4.
    for allocated in (ARCHIVE, 0):
        vectors.append(scenario(read, 0x004072B8, 131, [slots(archive=0x0BADF00D), (ARCHIVE, fill(0x440))],
                                [Stub(0x008581C5, args=1, ret=allocated), Stub(0x005B7A84, args=5, regs=("ecx",), pop=0x14)],
                                allocated=allocated))

    # 0x004073A8 / 0x004073E8 / 0x004073F4: the online-scene globals at 0xA3AC00..0xA3ACB0.
    online = (0x00A3AC00, fill(0xB4, 0x6B))
    table = (0x008F8C40, read(0x008F8C40, 0x78))
    vectors.append(scenario(read, 0x004073A8, 61, [online, table]))
    vectors.append(scenario(read, 0x004073E8, 11, [online]))
    vectors.append(scenario(read, 0x004073F4, 71, [online, table]))

    # 0x0040743C: release the progress texture list held at 0xA3ACE8.
    for held in (0, 0x009A2F70):
        vectors.append(scenario(read, 0x0040743C, 26, [(0x00A3ACE8, dword(held))], [Stub(0x00829DE0, regs=("ecx",))]))
    write("00406714_family.json", vectors)

def main(read=None):
    """Write every low-range fixture."""
    read = read or image_reader()
    ad_screen_vectors(read)
    character_figure_vectors(read)


if __name__ == "__main__":
    main()
