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
LOG_ENTRY = 0x400
LOG_SHIFT = 10
LOG_SIZE = 0x100 + 0x100 * LOG_ENTRY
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
    relative: stack addresses print as offsets from the first stack address any relative stub logged in the vector
    ("stack", "stack+1a"), so pointers into one local buffer can be told apart.
    writes: (argument index, value) dwords the stub writes through a pointer argument before it returns.
    fills: (argument index, bytes) copied to the address the argument holds before it returns (length a multiple of 4).
    table: 256 bytes; when given, eax is table[low byte of the first stack argument] instead of ret (kept at +0x280).
    st0: the returned dword is also pushed on the x87 stack as a float (for callees that return a float in st(0)).
    """

    def __init__(self, ident, args=0, regs=(), ret=0, pop=0, deref=(), stores=(), relative=False, writes=(), fills=(),
                 table=None, st0=False):
        self.ident, self.args, self.regs, self.pop, self.relative, self.st0 = ident, args, tuple(regs), pop, relative, st0
        self.ret = list(ret) if isinstance(ret, (list, tuple)) else [ret]
        self.deref, self.stores, self.writes, self.fills = list(deref), list(stores), list(writes), list(fills)
        self.table = None if table is None else bytes(table)
        if self.table is not None and len(self.table) != 0x100:
            raise ValueError("a lookup table holds 256 bytes")

    def code(self, page):
        """Return the stub body placed at page (its return table at +0x380, call counter at +0x3C0)."""
        table, counter = page + 0x380, page + 0x3C0
        body = b"\x56\x57"
        body += b"\xa1" + struct.pack("<I", LOG_COUNT) + b"\xc1\xe0" + bytes([LOG_SHIFT]) + b"\x05" + struct.pack("<I", LOG_ENTRIES)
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
                body += b"\x81\xc6" + struct.pack("<I", skip & 0xFFFFFFFF)
            body += b"\x8d\xb8" + struct.pack("<I", offset)
            body += b"\x85\xf6\x74\x09\x51\xb9" + struct.pack("<I", length) + b"\xf3\xa4\x59"
            offset += length
        if offset > LOG_ENTRY:
            raise ValueError("deref data does not fit a log entry")
        for index, data in self.fills:
            if len(data) % 4:
                raise ValueError("fill data must be whole dwords")
            body += b"\x8b\x7c\x24" + bytes([0x0C + 4 * index])
            for k in range(0, len(data), 4):
                body += b"\xc7\x87" + struct.pack("<I", k) + data[k: k + 4]
        body += b"\x5f\x5e"
        for address, value in self.stores:
            body += b"\xc7\x05" + struct.pack("<II", address, value & 0xFFFFFFFF)
        for index, value in self.writes:
            body += b"\x8b\x44\x24" + bytes([4 + 4 * index]) + b"\xc7\x00" + struct.pack("<I", value & 0xFFFFFFFF)
        if self.table is not None:
            body += b"\x8b\x44\x24\x04\x0f\xb6\xc0\x0f\xb6\x80" + struct.pack("<I", page + 0x280)
        else:
            body += b"\x8b\x15" + struct.pack("<I", counter) + b"\x8b\x04\x95" + struct.pack("<I", table)
            if self.st0:
                body += b"\xd9\x04\x95" + struct.pack("<I", table)
        body += b"\xff\x05" + struct.pack("<I", counter)
        body += b"\xc2" + struct.pack("<H", self.pop) if self.pop else b"\xc3"
        if len(body) > (0x280 if self.table is not None else 0x380):
            raise ValueError("stub body too long")
        if self.table is not None:
            body = body.ljust(0x280, b"\xcc") + self.table
        values = (self.ret + [self.ret[-1]] * 16)[:16]
        return body.ljust(0x380, b"\xcc") + b"".join(struct.pack("<I", v & 0xFFFFFFFF) for v in values) + bytes(0x40)

    def line(self, entry, frame=None):
        """Format one logged call the way the C# CallLog does (frame: the vector's shared relative-stack base)."""
        ident, ecx, edx = struct.unpack_from("<3I", entry, 0)
        args = struct.unpack_from("<8I", entry, 0x0C)
        show = (lambda value: relative_word(value, frame)) if self.relative and frame is not None else word
        text = f"{ident:08x}"
        if "ecx" in self.regs:
            text += f" ecx={show(ecx)}"
        if "edx" in self.regs:
            text += f" edx={show(edx)}"
        text += "".join(f" {show(a)}" for a in args[: self.args])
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


def relative_word(value, frame):
    """Format a logged dword; stack addresses print relative to the first one logged in the vector."""
    if not STACK - 0x10000 <= value < STACK:
        return f"{value:08x}"
    offset = value - frame.setdefault("base", value)
    return "stack" if offset == 0 else f"stack+{offset:x}" if offset > 0 else f"stack-{-offset:x}"


def scenario(read, entry, size, regions, stubs=(), ecx=0, edx=0, stack=(), registers=None, count=1000000, patches=(),
             **extra):
    """Run entry with the given regions and stubs and return one vector; patches are unrecorded code (address, bytes)."""
    regions = [(address, bytes(data)) for address, data in regions]
    regions.append((FS_BASE, struct.pack("<I", FS_SENTINEL) + bytes(0x7C)))
    memory = list(regions) + [(LOG, bytes(LOG_SIZE))] + [(address, bytes(code)) for address, code in patches]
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
    calls, frame = [], {}
    for k in range(struct.unpack_from("<I", log, 0)[0]):
        raw = log[0x100 + LOG_ENTRY * k: 0x100 + LOG_ENTRY * (k + 1)]
        calls.append(by_ident[struct.unpack_from("<I", raw, 0)[0]].line(raw, frame))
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
# Batch L3: captions, the parked task and the scene-2 start-game screen at 0x0040287C..0x00403194.

def start_game_screen_vectors(read):
    """Batch L3: 0x0040287C..0x00403194, the message captions, the parked task and the start-game screen."""
    vectors = []
    screen, child, record = OBJECT, OBJECT2, 0x40400000
    caption, widget, window = 0x40230000, 0x40700000, 0x40710000
    texts = [0x41500000 + 0x10 * k for k in range(8)]
    globals_a3a9 = 0x00A3A900

    def message():
        return Stub(0x00792FE8, args=2, ret=texts)

    def globals_image(**cells):
        image = bytearray(fill(0x50, 0x5A))
        for address, value in cells.items():
            struct.pack_into("<I", image, int(address, 16) - globals_a3a9, value & 0xFFFFFFFF)
        return bytes(image)

    def screen_image(**cells):
        image = bytearray(fill(0x1290, 0x33))
        for offset, value in cells.items():
            struct.pack_into("<I", image, int(offset[1:], 16), value & 0xFFFFFFFF)
        return bytes(image)

    def record_image(**cells):
        image = bytearray(fill(0x60, 0x44))
        image[0x14:0x24] = b"Server-Name\x00tail"
        for offset, value in cells.items():
            struct.pack_into("<I", image, int(offset[1:], 16) - 0x1A940, value & 0xFFFFFFFF)
        return (record + 0x1A940, bytes(image))

    # 0x0040287C / 0x004028BC / 0x00402918 / 0x00402954: captions of messages 0x3A:0..3 under the instance.
    rest = [Stub(0x0073CE70, args=3, regs=("ecx",), pop=12), Stub(0x0073D148, args=1, regs=("ecx",), pop=4),
            Stub(0x0073D230, regs=("ecx",)), message(), Stub(0x0086B688, args=3), Stub(0x00857E29, args=2),
            Stub(0x00814298, args=4)]
    for created, value, owner in ((caption, 0x1234, 0x40220000), (0, -1, 0)):
        for entry, size in ((0x0040287C, 64), (0x004028BC, 89), (0x00402918, 57), (0x00402954, 81)):
            vectors.append(scenario(read, entry, size, [(screen, fill(0x40))], [Stub(0x0073CD8C, args=2, ret=created)] + rest,
                                    ecx=screen, stack=[value, owner], created=created))

    # 0x004029A8: creates the parked task (vtable 0xAF2120) once into 0xA3A900; 0x00402A38 is its constructor.
    construct = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)
    for existing, allocated in ((child, child), (0, child), (0, 0)):
        regions = [(child, fill(0x28)), (globals_a3a9, globals_image(A3A900=existing)), (0x009A2D9C, read(0x009A2D9C, 4))]
        vectors.append(scenario(read, 0x004029A8, 144, regions, [Stub(0x005CABA4, args=1, ret=allocated), construct],
                                stack=[0x40220000], allocated=allocated))
    for parent in (0x40220000, 0):
        vectors.append(scenario(read, 0x00402A38, 50, [(child, fill(0x28)), (0x009A2D9C, read(0x009A2D9C, 4))], [construct],
                                ecx=child, stack=[parent]))

    # 0x00402A6C: the parked task's step through the handler table at 0x9A2D90.
    handlers = [0x00427BB4, 0x0061CDB0]
    for state_before, previous, held, next_state in ((0, 0, 4, 1), (1, 1, 4, 1), (2, 2, 9, 2), (2, 1, 9, 2), (1, 1, -1, 0)):
        image = bytearray(fill(0x28))
        struct.pack_into("<3i", image, 0x1C, state_before, previous, held)
        handler = struct.unpack("<I", read(0x009A2D90 + 4 * state_before, 4))[0]
        stubs = [Stub(h, regs=("ecx",), stores=[(child + 0x1C, next_state)] if h == handler else []) for h in handlers]
        vectors.append(scenario(read, 0x00402A6C, 41, [(child, bytes(image)), (0x009A2D90, read(0x009A2D90, 12))], stubs,
                                ecx=child, nextState=next_state))

    # 0x00402A98: the network object's deleting destructor.
    network_stubs = [Stub(0x0070C22C, regs=("ecx",)), Stub(0x00857E98, args=1)]
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x00402A98, 33, [(child, fill(0x40))], network_stubs, ecx=child, stack=[flags]))

    # 0x00402AE0: the start-game screen's destructor (vtable 0xAF2230); 0x00402ABC its deleting form.
    virtual, table = 0x40500000, 0x40510000
    teardown = network_stubs + [Stub(virtual, args=1, regs=("ecx",), pop=4), Stub(0x007127B0, regs=("ecx",)),
                                Stub(0x0070CC5C), Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)]
    holders = ((0, 0, 0, 0, 0), (0x40600000, child + 0x80, child, 0x40610000, child + 0x40),
               (0x40600000, 0, child + 0x40, 0, 0), (0, child + 0x80, 0, 0x40610000, child))
    children = bytearray(fill(0x100, 0x11))
    struct.pack_into("<H", children, 0x08, 0x8000)
    struct.pack_into("<H", children, 0x48, 0x0001)
    struct.pack_into("<I", children, 0x80, table)

    def screen_regions(holder):
        cells = dict(zip(("o1284", "o74", "o6C", "o70", "o78"), holder))
        return [(screen, screen_image(**cells)), (child, bytes(children)), (table, dword(virtual))]

    for holder in holders:
        vectors.append(scenario(read, 0x00402AE0, 221, screen_regions(holder), teardown, ecx=screen))
    for flags, holder in ((0, holders[1]), (1, holders[1]), (3, holders[0]), (2, holders[2])):
        vectors.append(scenario(read, 0x00402ABC, 33, screen_regions(holder), teardown, ecx=screen, stack=[flags]))

    # 0x00402BD4 / 0x00402C3C / 0x00402CDC / 0x00402D04: copy the network object's fields into the status widget.
    setters = [Stub(a, args=1, regs=("ecx",), pop=4) for a in
               (0x0070D248, 0x0070D258, 0x0070D268, 0x0070D278, 0x0070D288, 0x0070D298, 0x0070D2A8, 0x0070D2B8)]
    for port in (0x1234, 0xFFFFFFFF):
        regions = [(screen, screen_image(o1288=widget)), record_image(o1A994=port)]
        vectors.append(scenario(read, 0x00402BD4, 84, regions,
                                [Stub(0x00857F98, args=3, deref=[(1, 16)]), Stub(0x0070D230, args=1, regs=("ecx",), pop=4)] + setters,
                                ecx=screen, stack=[record]))
    for first, second in ((0, 0), (1, 7), (0x7FFFFFFF, 0x80000000), (0xFFFFFFFF, 0x89ABCDEF), (16777217, 0xFFFFFF7F),
                          (0x80000001, 123456789)):
        regions = [(screen, screen_image(o1288=widget)), (0x008F8780, read(0x008F8780, 8)),
                   record_image(o1A99C=first, o1A948=second, o1A998=0x11, o1A944=0x22, o1A950=0x33)]
        vectors.append(scenario(read, 0x00402C3C, 138, regions, setters, ecx=screen, stack=[record]))
    regions = [(screen, screen_image(o1288=widget)), (0x008F8818, read(0x008F8818, 4))]
    vectors.append(scenario(read, 0x00402CDC, 19, regions, [Stub(0x0070D230, args=1, regs=("ecx",), pop=4, deref=[(0, 4)])],
                            ecx=screen, stack=[record]))
    for value in (0, 5):
        regions = [(screen, screen_image(o1288=widget)), record_image(o1A94C=value, o1A940=0x77)]
        vectors.append(scenario(read, 0x00402D04, 47, regions, setters, ecx=screen, stack=[record]))

    # 0x00402D48: the result window: opens it once, picks the result texts and joins the five lines.
    for owned, created, result, choice, lengths in ((0, 0, 0, 0, [1]), (0, window, 0, 0, [3, 4, 4, 4, 4]),
                                                    (window, 0, 0, 1, [6, 9, 12, 15, 18]), (window, 0, 2, 0, [0, 0, 0, 0, 0]),
                                                    (window, 0, 1, 1, [-1, 2, 0x10, 0x200, 7])):
        regions = [(screen, screen_image(o74=owned, o128C=0)), (globals_a3a9, globals_image(A3A940=choice, A3A938=0)),
                   record_image(o1A94C=result), (0x008F87DC, read(0x008F87DC, 16))]
        stubs = [Stub(0x0073A888, args=2, ret=created, deref=[(0, 8), (1, 8)]), message(), Stub(0x00857FED, args=2),
                 Stub(0x00857E29, args=3, relative=True), Stub(0x00858009, args=1, ret=lengths, relative=True),
                 Stub(0x0073AE38, args=2, regs=("ecx",), pop=8, relative=True), Stub(0x0073B0F0, regs=("ecx",))]
        vectors.append(scenario(read, 0x00402D48, 377, regions, stubs, ecx=screen, stack=[record], created=created,
                                lengths=lengths))

    # 0x00402ED8: copies a text to +0x84, releases the window children and opens the message box on it.
    box = [Stub(0x00857FED, args=2), Stub(0x00404A34, regs=("ecx",)), Stub(0x00402F0C, args=4, regs=("ecx",), pop=16)]
    for text in (0x41600000, 0):
        vectors.append(scenario(read, 0x00402ED8, 49, [(screen, fill(0x100))], box, ecx=screen, stack=[text]))

    # 0x00403018: the start-game screen's constructor.
    for parent in (0x40220000, 0):
        vectors.append(scenario(read, 0x00403018, 106, [(screen, fill(0x40)), (0x009A2E88, read(0x009A2E88, 4))],
                                [construct, Stub(0x0070D510), Stub(0x004057F4, regs=("ecx",))], ecx=screen, stack=[parent]))

    # 0x004030F0: the start-game screen's draw; mode 0x18 shows message 0x0D:0x18.
    draw = [Stub(0x007A93D8), message(), Stub(0x007AB554, args=7), Stub(0x007A9318)]
    for mode in (0x18, 0x17, 0, 0x118):
        image = bytearray(fill(0x40))
        struct.pack_into("<I", image, 0x1C, mode)
        vectors.append(scenario(read, 0x004030F0, 59, [(screen, bytes(image))], draw, ecx=screen))

    # 0x0040312C / 0x00403178: the system save file checks.
    name = 0x009A3000
    for check, length, mismatch in ((0, 0, 0), (0, -5, 1), (0, 1, 0), (0, 0x7FFFFFFF, 1), (-251, 0, 0), (-251, 0, 7),
                                    (-255, 0, 0), (5, 0, 0)):
        stubs = [Stub(0x006C44BC, ret=name), Stub(0x0082C198, args=2, ret=check), Stub(0x0082C16C, args=2, ret=length),
                 Stub(0x006C3F0C, ret=mismatch)]
        vectors.append(scenario(read, 0x0040312C, 74, [], stubs, check=check, length=length, mismatch=mismatch))
    for check in (0, -251, 1):
        vectors.append(scenario(read, 0x00403178, 27, [], [Stub(0x006C44BC, ret=name), Stub(0x0082C198, args=2, ret=check)],
                                check=check))

    # 0x00403194: opens the message box with message 0x1D texts; the last non-negative option id wins.
    for ids in ((5, -1, -1, -1), (5, 0, 3, -1), (5, 1, -1, 4), (5, 0, 3, 4), (7, 2, 0, 0), (-3, 1, -0x80000000, 0x7FFFFFFF)):
        vectors.append(scenario(read, 0x00403194, 84, [(screen, fill(0x100))], [message(), box[2]], ecx=screen,
                                stack=list(ids)))
    write("0040287C_family.json", vectors)


# Batch L4: the start-game screen's mode entries and account save, and the character-select rows, at
# 0x004045DC..0x004066F0.

def start_game_vectors(read):
    """Batch L4: 0x004045DC..0x004066F0, the start-game mode entries, account save, character rows and deleters."""
    vectors = []
    modes = 0x009A2DA0
    mode_table = read(modes, 29 * 8)
    screen = OBJECT
    text = 0x40280000
    text_body = "Message text".encode("utf-16-le").ljust(0x20, b"\0")

    def table_without(mode):
        image = bytearray(mode_table)
        struct.pack_into("<I", image, 8 * mode, 0)
        return bytes(image)

    def screen_image(mode, child=0):
        image = bytearray(fill(0x1290))
        struct.pack_into("<I", image, 0x1C, mode)
        struct.pack_into("<I", image, 0x1288, child)
        return bytes(image)

    entry_stubs = [Stub(h, regs=("ecx",)) for h in (0x0061CDB0, 0x00404E28, 0x00404CD8, 0x00404DFC)]

    # 0x00405734: the mode-5 entry clears +0x58 and enters mode 6.
    for mode, table in ((5, mode_table), (6, mode_table), (5, table_without(6))):
        vectors.append(scenario(read, 0x00405734, 41, [(screen, screen_image(mode)), (modes, table)], entry_stubs, ecx=screen))

    # 0x00405760: the mode-3/23 entry releases the window children.
    vectors.append(scenario(read, 0x00405760, 6, [(screen, screen_image(3))], [Stub(0x00404A34, regs=("ecx",))], ecx=screen))

    # 0x004057F4: resets the screen and enters mode 28 (build mode 1) or 26.
    for build, table in ((0, mode_table), (1, mode_table), (2, mode_table), (0, table_without(26))):
        vectors.append(scenario(read, 0x004057F4, 168, [(screen, screen_image(7)), (modes, table), (0x00A3A938, fill(8, 0x33))],
                                entry_stubs + [Stub(0x006DC358, ret=build)], ecx=screen, build=build))

    # 0x0040589C / 0x0040590C: copy text 0x47/13 or 0x47/12 into the message buffer and enter mode 27.
    for entry in (0x0040589C, 0x0040590C):
        for mode, child, table in ((0, OBJECT2, mode_table), (27, 0, mode_table), (4, 0, table_without(27))):
            child_image = bytearray(fill(0x10, 0x11))
            struct.pack_into("<H", child_image, 8, 0x8000)
            regions = [(screen, screen_image(mode, child)), (modes, table), (OBJECT2, bytes(child_image)),
                       (0x00A3A920, fill(4, 0x44)), (text, text_body)]
            stubs = entry_stubs + [Stub(0x00792FE8, args=2, ret=text), Stub(0x00857FED, args=2, deref=[(1, 0x20)])]
            vectors.append(scenario(read, entry, 110, regions, stubs, ecx=screen, stack=[0x1234, 0x5678]))

    # 0x004045DC: saves the account and the encrypted password when ACCOUNT_CHECK is 1; clears it in build mode 1.
    account = bytearray(0x60)
    account[0:0x30] = "player01".encode("utf-16-le").ljust(0x30, b"\0")
    account[0x30:0x60] = bytes(range(0x30, 0x60))
    for check, build in ((1, 0), (0, 0), (2, 0), (1, 1), (0, 1)):
        stubs = [Stub(0x0082D3C0, args=2, writes=[(1, check)], deref=[(0, 16)]), Stub(0x006DC358, ret=build),
                 Stub(0x0082D564, args=2, deref=[(0, 16), (1, 0x30)]),
                 Stub(0x00763FD0, args=2, regs=("ecx",), pop=8, deref=[(0, 0x30)]),
                 Stub(0x00763D08, args=2, regs=("ecx",), pop=8, deref=[(0, 0x30)]),
                 Stub(0x0082D628, args=3, deref=[(0, 16), (1, 0x30)])]
        vectors.append(scenario(read, 0x004045DC, 247, [(0x008F87F0, read(0x008F87F0, 0x60)), (0x00A46B9C, bytes(account))],
                                stubs, check=check, build=build))

    # 0x00404AA8: five float defaults at 0xA3A924.
    vectors.append(scenario(read, 0x00404AA8, 51, [(0x00A3A920, fill(0x20))]))

    # 0x00406354: the scales 1, 8 and 1.5 at 0xA3AB94.
    vectors.append(scenario(read, 0x00406354, 31, [(0x00A3AB90, fill(0x10))]))

    highlights, status, label, slots = 0x40220000, 0x40230000, 0x40250000, 0x40260000
    menus = (0x40270000, 0x40270100, 0x40270200, 0x40270300)
    positions = (0x008F8900, read(0x008F8900, 0x90))

    def highlight_image(count):
        image = bytearray(fill(0x1E0, 0x66))
        struct.pack_into("<I", image, 0x20, count)
        return bytes(image)

    # 0x00406684: clears the highlight flags and the count.
    for count in (0, 1, 5, 12):
        vectors.append(scenario(read, 0x00406684, 36, [(highlights, highlight_image(count))], ecx=highlights))

    # 0x00406624: appends a highlight rectangle at a position, sized by 0x8F8984/0x8F8988.
    custom = struct.pack("<4f", -12.5, 1e30, 0.1, 3.3)
    for count, source in ((0, 0x008F8908), (5, 0x008F8940), (11, 0x40290000), (3, 0x40290008)):
        vectors.append(scenario(read, 0x00406624, 95, [(highlights, highlight_image(count)), positions, (0x40290000, custom)],
                                ecx=highlights, stack=[source]))

    def menu_image(kind, step=0, caption=0, handles=None, children=(0, 0)):
        image = bytearray(fill(0x80))
        struct.pack_into("<iI", image, 0x1C, step, kind & 0xFFFFFFFF)
        struct.pack_into("<6I", image, 0x2C, status, *menus, highlights)
        struct.pack_into("<2I", image, 0x48, *children)
        struct.pack_into("<I", image, 0x50, caption)
        for index, handle in enumerate(handles or [0] * 10):
            struct.pack_into("<I", image, 0x54 + 4 * index, handle)
        return bytes(image)

    # 0x004062F8: the list-ready check of menu +0x30 (kinds 0, 1) or +0x34 (kind 2).
    for kind, ready in ((-1, 1), (0, 1), (1, 0), (2, 1), (2, 0), (3, 1)):
        vectors.append(scenario(read, 0x004062F8, 49, [(screen, menu_image(kind))],
                                [Stub(0x0040FBFC, args=1, regs=("ecx",), pop=4, ret=ready)], ecx=screen,
                                stack=[kind & 0xFFFFFFFF], ready=ready))

    def label_image(flags):
        image = bytearray(fill(0x90, 0x77))
        struct.pack_into("<H", image, 0x84, flags)
        return bytes(image)

    caption_stubs = [Stub(0x00735708, args=2, ret=label, deref=[(0, 8)]), Stub(0x00792FE8, args=2, ret=text),
                     Stub(0x00735C90, args=3, regs=("ecx",), pop=12), Stub(0x00736390, args=1, regs=("ecx",), pop=4)]

    # 0x00406374: creates the caption label at the position for (argument, kind).
    for argument, kind, index, flags in ((0, 0, 0, 0x1234), (0, 1, 5, 0xFF3F), (0, 2, 0, 0), (2, 0, 7, 0x8000)):
        vectors.append(scenario(read, 0x00406374, 154, [(screen, menu_image(kind)), (label, label_image(flags))], caption_stubs,
                                ecx=screen, stack=[argument, index]))

    # 0x00405BD4: releases the handles, resets the lists of the kind and updates the caption.
    child_image = bytearray(fill(0x40, 0x11))
    struct.pack_into("<H", child_image, 8, 0x8000)
    struct.pack_into("<H", child_image, 0x28, 0x0002)
    release_stubs = [Stub(0x007127B0, regs=("ecx",)), Stub(0x0040F6E8, regs=("ecx",)), Stub(0x00414B68, regs=("ecx",))]
    every = [0x40300000 + 0x10 * k for k in range(10)]
    some = [0x40300000 if k in (0, 4, 9) else 0 for k in range(10)]
    for kind, waiting, step, caption, handles, children in (
            (0, 1, 0, 0x40310000, every, (0, 0)),
            (1, 1, 0, 0, some, (OBJECT2, OBJECT2 + 0x20)),
            (1, 0, 10, 0, None, (0, OBJECT2 + 0x20)),
            (1, 0, 10, 0, None, (OBJECT2, 0)),
            (2, -3, 11, 0x40310000, some, (OBJECT2, OBJECT2 + 0x20)),
            (2, 0, 11, 0, None, (0, 0)),
            (0, 0, 30, 0, every, (0, 0)),
            (3, -1, -5, 0, None, (0, 0))):
        status_image = bytearray(fill(0x20, 0x22))
        struct.pack_into("<i", status_image, 0x1C, waiting)
        regions = [(screen, menu_image(kind, step, caption, handles, children)), (status, bytes(status_image)),
                   (highlights, highlight_image(3)), (OBJECT2, bytes(child_image)), (label, label_image(0x0101))]
        vectors.append(scenario(read, 0x00405BD4, 417, regions, release_stubs + caption_stubs, ecx=screen))

    # 0x00405F64: fills the character rows of the kind from the slot infos; a region at 0 lets a null info be read.
    names = 0x402A0000
    name_body = b"".join(f"Name{k}".encode("utf-16-le").ljust(0x20, b"\0") for k in range(4))
    slot_body = b"".join(struct.pack("<4I", 0x402B0000 + k, 0x99, count, flag)
                         for k, (count, flag) in enumerate(((3, 1), (0, 0), (0x7FFFFFFF, 1), (9, 2))))
    s = [slots + 0x10 * k for k in range(4)]
    for kind, ready, infos in (
            (0, 1, [s[0], s[0], s[1], s[1], s[2], s[2], s[3], s[3]]),
            (0, 1, [0, 0, s[2], s[2], s[0], 0, s[3], s[2]]),
            (1, 1, [s[0], s[0], s[1], s[1], s[2], s[2], s[3], s[3], s[1], s[2], s[3]]),
            (1, 1, [s[2], 0, 0, s[0], s[0], s[0], s[1], s[1], 0, s[0], 0]),
            (2, 1, [s[0], s[1], s[2]]),
            (2, 1, [0, s[3], 0]),
            (0, 0, [s[0]]),
            (3, 1, [s[0]]),
            (-1, 1, [s[0]])):
        texts = [names + 0x20 * (k % 4) for k in range(len(infos))]
        stubs = [Stub(0x0040FBFC, args=1, regs=("ecx",), pop=4, ret=ready), Stub(0x006C44D0, args=1, ret=infos),
                 Stub(0x007087DC, args=1, ret=texts), Stub(0x00857FED, args=2, deref=[(1, 0x20)]),
                 Stub(0x00792FE8, args=2, ret=text), Stub(0x00414A24, args=1, regs=("ecx",), pop=4, deref=[(0, 0x14)])]
        regions = [(screen, menu_image(kind)), (highlights, highlight_image(1)), positions, (0x00A3AB60, fill(0x34, 0x55)),
                   (names, name_body), (slots, slot_body), (0, struct.pack("<4I", 0x402B00FF, 0, 0, 0))]
        vectors.append(scenario(read, 0x00405F64, 915, regions, stubs, ecx=screen, ready=ready, infos=infos, texts=texts))

    # 0x004066A8 / 0x004066CC / 0x004066F0: deleting destructors (0x5B8424 / 0x4EBBAC + 0x857E98, 0x406714 + 0x5C2F74).
    for entry, destroy, free in ((0x004066A8, 0x005B8424, 0x00857E98), (0x004066CC, 0x004EBBAC, 0x00857E98),
                                 (0x004066F0, 0x00406714, 0x005C2F74)):
        for flags in (0, 1, 2, 3):
            vectors.append(scenario(read, entry, 33, [(OBJECT, fill(0x40))], [Stub(destroy, regs=("ecx",)), Stub(free, args=1)],
                                    ecx=OBJECT, stack=[flags]))
    write("00404040_family.json", vectors)


# Batch L5: the back-text controller's steps and slot windows at 0x004015F8..0x00402824.

def slot_window_vectors(read):
    """Batch L5: 0x004015F8..0x00402824, the back-text controller's steps, the slot windows and two small tasks."""
    vectors = []
    windows, slot_base, panels, held_task = 0x00A3AE00, 0x00A3B040, 0x00A3B1A0, 0x00A3A900
    info, names, message, counter = 0x40230000, 0x40231000, 0x40232000, 0x40240000
    level_text = "Lv5".encode("utf-16-le") + bytes(2)
    memset_code = 0x41280000
    memset = [(memset_code, b"\x57\x8b\x7c\x24\x08\x8a\x44\x24\x0c\x8b\x4c\x24\x10\x89\xfa\xf3\xaa\x89\xd0\x5f\xc3"),
              (0x0086B688, b"\xe9" + struct.pack("<i", memset_code - (0x0086B688 + 5)))]
    rodata = [(0x008F85B8, read(0x008F85B8, 0x40)), (0x008F86B8, read(0x008F86B8, 0x58))]

    def window_globals(counter_pointer=counter):
        image = bytearray(fill(0x80, 0x33))
        struct.pack_into("<I", image, 0x0C, 0x40250000)
        struct.pack_into("<I", image, 0x24, 0x40250100)
        for k in range(6):
            struct.pack_into("<I", image, 0x40 + 4 * k, 0x40250200 + 0x10 * k)
        struct.pack_into("<I", image, 0x6C, counter_pointer)
        return bytes(image)

    def slot_base_object(index, value):
        image = bytearray(fill(0x100, 0x44))
        struct.pack_into("<I", image, 0xEC, index)
        struct.pack_into("<I", image, 0xAC + 0x10 * index, value)
        return bytes(image)

    def info_records():
        image = bytearray(fill(0x40, 0x55))
        struct.pack_into("<4I", image, 0x00, 0x40233000, names, 4, 0x77)
        struct.pack_into("<4I", image, 0x10, 0x40233100, names + 0x100, 98, 0)
        struct.pack_into("<4I", image, 0x20, 0x40233200, names + 0x200, 0xFFFFFFFF, 0x12345678)
        return bytes(image)

    def name_texts():
        image = bytearray(fill(0x300, 0x66))
        short = "Ash".encode("utf-16-le") + bytes(2)
        image[0:len(short)] = short
        long = "".join(chr(0x41 + k % 26) for k in range(70)).encode("utf-16-le")
        image[0x100:0x100 + len(long)] = long
        empty = bytes(2)
        image[0x200:0x202] = empty
        return bytes(image)

    message_text = ("No data".encode("utf-16-le") + bytes(2)).ljust(0x40, b"\x00")
    panels_image = struct.pack("<8I", 0x40260000, 1, 2, 0x40260100, 3, 0x40260200, 0x40260300, 4)

    def slot_regions(index=2, value=10):
        return [(windows, window_globals()), (slot_base, dword(0) * 4 + dword(OBJECT2) + dword(0) * 3),
                (OBJECT2, slot_base_object(index, value)), (info, info_records()), (names, name_texts()),
                (message, message_text)] + rodata

    def slot_stubs(found):
        return [Stub(0x006C44D0, args=1, ret=found), Stub(0x00792FE8, args=2, ret=message),
                Stub(0x00857E29, args=3, ret=3, fills=[(0, level_text)]),
                Stub(0x0040D3AC, args=1, regs=("ecx",), pop=4, deref=[(0, 0x2C)]),
                Stub(0x0040E3F8, args=1, regs=("ecx",), pop=4, deref=[(0, 0x224)]),
                Stub(0x0040E424, args=4, regs=("ecx",), pop=16, deref=[((0, None, -0x20), 0x224)]),
                Stub(0x0040E148, args=2, regs=("ecx",), pop=8, deref=[(1, 0x20)]),
                Stub(0x0040E19C, args=2, regs=("ecx",), pop=8)]

    patterns = ([info, 0, info + 0x10, info + 0x20, info, 0],
                [0, info + 0x10, info, info + 0x20, 0, info + 0x10],
                [info + 0x20, info, 0, info + 0x10, info, info],
                [info + 0x10, 0, 0, info, info + 0x20, 0])

    # 0x00401664: fills the slot windows of one kind (0..4) for a layout (0..3); other kinds do nothing.
    for kind in range(5):
        for layout in range(4):
            found = list(patterns[(kind + layout) % 4]) * 2
            vectors.append(scenario(read, 0x00401664, 3997, slot_regions(index=layout % 3, value=7 + layout),
                                    slot_stubs(found), ecx=OBJECT, stack=[kind, layout], patches=memset, message=message, found=found))
    for kind in (5, -1):
        vectors.append(scenario(read, 0x00401664, 3997, slot_regions(), slot_stubs([info]), ecx=OBJECT, stack=[kind, 1], found=[info], message=message,
                                patches=memset))
    for kind in (1, 2, 3, 4):
        vectors.append(scenario(read, 0x00401664, 3997, slot_regions(), slot_stubs([0]), ecx=OBJECT, stack=[kind, 2], found=[0], message=message,
                                patches=memset))

    # 0x00402604: formats a number through message (0x39, 1); the destination is a stack buffer.
    for value in (5, 100, -1):
        vectors.append(scenario(read, 0x00402604, 29, [(message, message_text)],
                                [Stub(0x00792FE8, args=2, ret=message), Stub(0x00857E29, args=3, ret=value & 0xFF, fills=[(0, level_text)])],
                                ecx=OBJECT, stack=[0x30000000 - 0x8000, value], message=message, formatted=value & 0xFF))

    # 0x00402624: creates the layout's child tasks at +0x2C/+0x30/+0x34.
    children = Stub(0x004088B8, args=3, ret=[0x40270000, 0x40270100, 0x40270200])
    for layout in (0, 1, 2, 3, 4, -1):
        vectors.append(scenario(read, 0x00402624, 138, [(OBJECT, fill(0x40))], [children], ecx=OBJECT, stack=[layout],
                                children=children.ret))

    # 0x004026B0 / 0x00402750: move the panels held at 0xA3B1A0.. to the layout's positions.
    move = Stub(0x00414C94, args=1, regs=("ecx",), pop=4, deref=[(0, 8)])
    for entry, size in ((0x004026B0, 96), (0x00402750, 80)):
        for layout in (0, 1, 2, 3, 4, -1):
            vectors.append(scenario(read, entry, size, [(panels, panels_image)] + rodata, [move], ecx=OBJECT, stack=[layout]))

    # 0x00402730: three float defaults.
    vectors.append(scenario(read, 0x00402730, 31, [(0x00A3A6C0, fill(0x20, 0x5A))]))

    # 0x00402710: step 2 refreshes the slot windows (kinds 2 and 4).
    for layout in range(4):
        image = bytearray(fill(0x40))
        struct.pack_into("<I", image, 0x28, layout)
        vectors.append(scenario(read, 0x00402710, 29, [(OBJECT, bytes(image))] + slot_regions(index=1, value=20 + layout),
                                slot_stubs(list(patterns[layout]) * 2), ecx=OBJECT, patches=memset, message=message,
                                found=list(patterns[layout]) * 2))

    # 0x004015F8: step 1 waits for the counter at [0xA3AE6C]+0x20 to reach 12, then builds the windows.
    build = [Stub(0x0040D520, args=1), Stub(0x0040E2F0, args=1), Stub(0x0040E004, args=2), children, move]
    for count, layout in ((11, 0), (-1, 1), (12, 0), (12, 1), (12, 2), (12, 3), (1000, 2)):
        image = bytearray(fill(0x40))
        struct.pack_into("<I", image, 0x28, layout)
        timer = bytearray(fill(0x40, 0x77))
        struct.pack_into("<i", timer, 0x20, count)
        vectors.append(scenario(read, 0x004015F8, 107,
                                [(OBJECT, bytes(image)), (counter, bytes(timer)), (panels, panels_image)] + slot_regions(),
                                slot_stubs(list(patterns[layout]) * 2) + build, ecx=OBJECT, patches=memset, message=message,
                                found=list(patterns[layout]) * 2, children=children.ret))

    # 0x004027A0: step 0 creates the panels and the counter, places the panels and moves to step 1.
    for layout in (0, 1, 2, 3, 4):
        image = bytearray(fill(0x40))
        struct.pack_into("<I", image, 0x28, layout)
        vectors.append(scenario(read, 0x004027A0, 40, [(OBJECT, bytes(image)), (panels, panels_image)] + rodata,
                                [Stub(0x00414D60, args=1), Stub(0x0040F008, args=2), move], ecx=OBJECT))

    # 0x004027C8 / 0x004027E8: the save probe steps.
    for result in (0, -251, 1):
        vectors.append(scenario(read, 0x004027C8, 32, [(OBJECT, fill(0x40))],
                                [Stub(0x006C44AC, ret=0x009CEAC8), Stub(0x0082C198, args=2, ret=result)], ecx=OBJECT, result=result,
                                name=0x009CEAC8))
    for result in (-251, 0, 1, -255):
        vectors.append(scenario(read, 0x004027E8, 24, [(OBJECT, fill(0x40))], [Stub(0x006C3158, ret=result)], ecx=OBJECT,
                                result=result))

    # 0x00402824 / 0x00402800: the idle task's destructor (vtable 0xAF2120, instance 0xA3A900) and deleting form.
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    vectors.append(scenario(read, 0x00402824, 87, [(OBJECT, fill(0x40)), (held_task, dword(OBJECT) + dword(0x99))], [base_dtor],
                            ecx=OBJECT))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x00402800, 33, [(OBJECT, fill(0x40)), (held_task, dword(OBJECT) + dword(0x99))],
                                [base_dtor, free], ecx=OBJECT, stack=[flags]))
    write("004015F8_family.json", vectors)


# Batch L6: the save-data check task (vtable 0xAF23B0) and the save-check prompt (vtable 0xAF2438) at
# 0x004074D4..0x00407F3C.

TASK = 0x40200000
PROMPT = 0x40210000
PARENT = 0x40270000


def save_check_vectors(read):
    """Batch L6: 0x004074D4..0x00407F3C, the save-data check task and the save-check prompt."""
    vectors = []
    table = (0x009A2FA0, read(0x009A2FA0, 0x68))
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    construct_base = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)

    def task(state=0, result=0x5A5A5A5A, kind=0, slot=2):
        image = bytearray(fill(0x40))
        struct.pack_into("<4I", image, 0x1C, state & 0xFFFFFFFF, result & 0xFFFFFFFF, kind & 0xFFFFFFFF, slot)
        return TASK, bytes(image)

    def task_globals(held=TASK, busy=1, pending=0):
        return [(0x00A3ACF0, dword(held)), (0x00AAB3AC, dword(busy)), (0x00A95DE0, dword(pending)), table]

    def task_stubs(mode=0, supported=1, ready=1, validate=0, exists=0, clear=0, status=0, guild=0, screen=0, start=7):
        return [Stub(0x0061CDB0), Stub(0x006DC358, args=1, ret=mode), Stub(0x0082C204, args=1, ret=supported),
                Stub(0x007083D4, ret=ready), Stub(0x0082C1E0, args=1, ret=validate),
                Stub(0x006C44AC, ret=0x009CEAC8), Stub(0x006C44B4, ret=0x009CEB64), Stub(0x00782DB4, ret=0x009F9838),
                Stub(0x0082C198, args=2, ret=exists), Stub(0x0082C21C, args=2, ret=clear), Stub(0x0082C3A8, args=1, ret=status),
                Stub(0x006C2914, args=1, ret=guild), Stub(0x00782F84, ret=screen), Stub(0x006C78A0),
                Stub(0x006C3E24, ret=start)]

    def run_task(entry, size, state=0, kind=0, held=TASK, pending=0, stack=(), **returns):
        regions = [task(state, kind=kind)] + task_globals(held=held, pending=pending)
        return scenario(read, entry, size, regions, task_stubs(**returns) + [base_dtor, free], ecx=TASK, stack=stack,
                        **{k: v for k, v in returns.items()})

    # 0x004074F8: the task's destructor; 0x004074D4 its deleting form.
    vectors.append(run_task(0x004074F8, 89, state=3))
    for flags in (0, 1, 2, 3):
        vectors.append(run_task(0x004074D4, 33, stack=[flags]))

    # 0x00407554: create the task (cdecl parent, kind, slot); 0x00407620 its constructor; 0x00407AC4 its restart.
    for held, parent, kind, slot, allocated in ((TASK, PARENT, 0, 0, TASK), (0, 0, 0, 0, TASK), (0, PARENT, -1, 0, TASK),
                                                (0, PARENT, 1, 0, TASK), (0, PARENT, 0, -1, TASK), (0, PARENT, 0, 4, TASK),
                                                (0, PARENT, 0, 0, TASK), (0, PARENT, 0, 3, TASK), (0, PARENT, 0, 1, 0),
                                                (0, PARENT, 0x7FFFFFFF, 2, TASK), (0, PARENT, 0, 0x80000000, TASK)):
        regions = [task(9, kind=0x77)] + task_globals(held=held, busy=0)
        vectors.append(scenario(read, 0x00407554, 203, regions,
                                [Stub(0x005CABA4, args=1, ret=allocated), construct_base, Stub(0x0061CDB0)],
                                stack=[parent, kind & 0xFFFFFFFF, slot & 0xFFFFFFFF], allocated=allocated))
    for parent, kind, slot in ((PARENT, 0, 2), (0, 5, -1)):
        regions = [task(9, kind=0x77)] + task_globals(held=0, busy=0)
        vectors.append(scenario(read, 0x00407620, 141, regions, [construct_base, Stub(0x0061CDB0)], ecx=TASK,
                                stack=[parent, kind & 0xFFFFFFFF, slot & 0xFFFFFFFF]))
    for state in (0, 6):
        vectors.append(run_task(0x00407AC4, 26, state=state))

    # 0x004076B0: the task's result (+0x20).
    for result in (0, 0xFFFFFFFF, 1):
        vectors.append(scenario(read, 0x004076B0, 4, [task(result=result)], ecx=TASK))

    # 0x004076B4: run the step handler of the current state (states 0..11 and the empty slot 12).
    for state in range(13):
        vectors.append(run_task(0x004076B4, 17, state=state))

    # 0x00407734: whether the build mode (0x6DC358) is zero.
    for mode in (0, 1, 3):
        vectors.append(scenario(read, 0x00407734, 19, [], [Stub(0x006DC358, args=1, ret=mode)], mode=mode))

    # 0x00407748: fail into state 11.
    for state in (11, 5, 0):
        vectors.append(run_task(0x00407748, 34, state=state))

    # 0x004076C8: state 0, check the save handle and go to state 1.
    for case in (dict(mode=1), dict(supported=0), dict(ready=0), dict(validate=0xFFFFFF01), dict(kind=3), dict(state=1),
                 dict(), dict(kind=-1)):
        state, kind = case.pop("state", 0), case.pop("kind", 0)
        vectors.append(run_task(0x004076C8, 105, state=state, kind=kind, **case))

    # 0x0040776C / 0x0040780C / 0x004078AC: check a save file (missing: odd state, else even state once cleared).
    for entry, missing_state, found_state in ((0x0040776C, 3, 2), (0x0040780C, 5, 4), (0x004078AC, 7, 6)):
        for state, exists, clear in ((1, 0xFFFFFF05, 0), (missing_state, 0xFFFFFF05, 0), (1, 0, 0), (found_state, 0, 0),
                                     (1, 0, 0xFFFFFF01), (1, 0xFFFFFF01, 0), (1, 0xFFFFFF06, 0)):
            vectors.append(run_task(entry, 115, state=state, exists=exists, clear=clear))

    # 0x004077E0 / 0x00407880 / 0x00407920: in the release build go to state 3 / 5 / 7.
    for entry, target in ((0x004077E0, 3), (0x00407880, 5), (0x00407920, 7)):
        for state, mode in ((2, 1), (2, 0), (target, 0)):
            vectors.append(run_task(entry, 44, state=state, mode=mode))

    # 0x0040794C / 0x004079D0: wait for the pending operation, read the status and go to state 8 / 10.
    for entry, target in ((0x0040794C, 8), (0x004079D0, 10)):
        for state, mode, pending, ready in ((7, 1, 0, 1), (7, 0, 0xC, 1), (7, 0, 0, 1), (7, 0, 0, 0), (target, 0, 0, 1),
                                            (7, 0, -1, 1)):
            vectors.append(run_task(entry, 72, state=state, mode=mode, pending=pending, ready=ready, status=0x1234))

    # 0x00407994: start the guild load and go to state 9 (no entry handler).
    for state, guild in ((8, 1), (8, 0), (9, 0), (8, -1)):
        vectors.append(run_task(0x00407994, 57, state=state, guild=guild))

    # 0x00407A18: apply the screen settings and finish with result 0.
    for state, screen in ((10, 0), (10, 1), (11, 1), (10, 0x100)):
        vectors.append(run_task(0x00407A18, 60, state=state, screen=screen))

    # 0x00407A54 / 0x00407A74 / 0x00407AA4: the entry handlers of states 10, 8 and 7.
    for ready in (1, 0):
        vectors.append(run_task(0x00407A54, 30, state=10, ready=ready))
        vectors.append(run_task(0x00407A74, 47, state=8, ready=ready))
    for start in (7, 0xFFFF0000, 6, 8):
        vectors.append(run_task(0x00407AA4, 31, state=7, start=start))

    # The prompt (vtable 0xAF2438, 0x34 bytes, single instance at 0xA3AD08).
    def prompt(state=0, kind=0, counter=0, pad=1, word8=0x8000):
        image = bytearray(fill(0x40))
        struct.pack_into("<H", image, 8, word8)
        struct.pack_into("<5I", image, 0x1C, state & 0xFFFFFFFF, 0x5A5A, kind & 0xFFFFFFFF, counter & 0xFFFFFFFF, 0x6B6B)
        struct.pack_into("<I", image, 0x30, pad & 0xFFFFFFFF)
        return PROMPT, bytes(image)

    masks = bytearray(fill(0x28, 0x3C))
    struct.pack_into("<2I", masks, 0, 0x00000100, 0x00000200)
    struct.pack_into("<I", masks, 0x24, 0x00004000)
    prompt_globals = [(0x00A3AD04, dword(0x99)), (0x00A3AD08, dword(PROMPT)), (0x009A3020, read(0x009A3020, 4)),
                      (0x00ACA338, dword(PARENT)), (0x00A0F674, bytes(masks))]

    def prompt_stubs(pressed=(0,), allocated=PROMPT, controller=1):
        return [Stub(0x007C1160, args=1, regs=("ecx",), pop=4, ret=list(pressed)), Stub(0x007A630C, args=4, regs=("ecx",), pop=0x10),
                Stub(0x0070873C), Stub(0x0061CDB0), Stub(0x00415700), Stub(0x00415138), Stub(0x00694C6C, ret=controller),
                Stub(0x005CABA4, args=1, ret=allocated), construct_base, base_dtor, free]

    # 0x00407B04: the prompt's destructor; 0x00407AE0 its deleting form; 0x00407B5C release its textures.
    vectors.append(scenario(read, 0x00407B04, 87, [prompt()] + prompt_globals, prompt_stubs(), ecx=PROMPT))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x00407AE0, 33, [prompt()] + prompt_globals, prompt_stubs(), ecx=PROMPT, stack=[flags]))
    vectors.append(scenario(read, 0x00407B5C, 21, prompt_globals, prompt_stubs()))

    # 0x00407B74: create the prompt under [0xACA338]; 0x00407BF0 its constructor.
    for held, allocated in ((PROMPT, PROMPT), (0, PROMPT), (0, 0)):
        regions = [prompt(state=7, kind=9, counter=0x33)] + [(a, dword(held) if a == 0x00A3AD08 else d) for a, d in prompt_globals]
        vectors.append(scenario(read, 0x00407B74, 121, regions, prompt_stubs(allocated=allocated, controller=3),
                                allocated=allocated, controller=3))
    for parent, controller in ((PARENT, 0), (0, 0xFFFFFFFF)):
        vectors.append(scenario(read, 0x00407BF0, 123, [prompt(state=7, kind=9, counter=0x33)] + prompt_globals,
                                prompt_stubs(controller=controller), ecx=PROMPT, stack=[parent], controller=controller))

    # 0x00407F08 / 0x00407F3C: whether the active pad pressed confirm (or dismiss) / cancel.
    for entry, size in ((0x00407F08, 49), (0x00407F3C, 45)):
        for pad, pressed in ((0, 0), (1, 1), (3, 0x80), (0xFFFFFFFF, 1), (0x10000000, 0)):
            vectors.append(scenario(read, entry, size, [prompt(pad=pad)] + prompt_globals, prompt_stubs(pressed=(pressed,)),
                                    ecx=PROMPT, pressed=[pressed]))

    # 0x00407C6C: the prompt's step.
    cases = [(0, 0, 7, ()), (1, 0, 7, ()), (2, 0, 150, ()), (2, 0, 151, ()), (2, 0, -5, ()), (2, 0, 0x7FFFFFFF, ()),
             (4, 0, 9, ()), (5, 0, 9, ()), (-1, 0, 9, ())]
    for kind in list(range(14)) + [-1, 0x100]:
        for pressed in ((1, 0), (0, 1), (0, 0), (0x40, 0)):
            if kind == 0 and pressed != (0, 0):
                continue
            cases.append((3, kind, 200, pressed))
    for state, kind, counter, pressed in cases:
        word8 = 0x8000 if state != 4 else 0xFFFE
        vectors.append(scenario(read, 0x00407C6C, 667, [prompt(state, kind, counter, word8=word8)] + prompt_globals,
                                prompt_stubs(pressed=pressed or (0,)), ecx=PROMPT, pressed=list(pressed)))
    write("004074D4_family.json", vectors)



# Batch L7: the ending credits (vtable 0xAF25E8) and the ending fade (vtable 0xAF2620) at 0x0040906C..0x00409E88.

CREDITS = 0x40200000
LINES = 0x40270000
TEXT = 0x40280000
FADE = 0x40290000
X87_DOUBLE = 0x027F


def ctype_table(test, value):
    """A 256-byte classification table: value where test holds for an ASCII byte, zero elsewhere (as the C locale)."""
    return bytes(value if c < 0x80 and test(chr(c)) else 0 for c in range(0x100))


def ending_credits_vectors(read):
    """Batch L7: 0x0040906C..0x00409E88, the ending credits scroll, its text drawing and the ending fade."""
    vectors = []
    globals_base = 0x00A3AD20
    tags = (0x009A3070, read(0x009A3070, 0x14))
    widths = (0x008F97C0, read(0x008F97C0, 108 * 4))
    constants = [(0x008F9970, read(0x008F9970, 0x88)), (0x008F9A68, read(0x008F9A68, 0x4C))]
    upper = ctype_table(lambda c: "A" <= c <= "Z", 1)
    lower = ctype_table(lambda c: "a" <= c <= "z", 2)
    digit = ctype_table(lambda c: "0" <= c <= "9", 4)
    alnum = bytes(a | b | c for a, b, c in zip(upper, lower, digit))
    ctype = [Stub(0x00858212, args=1, table=upper), Stub(0x0085824C, args=1, table=lower),
             Stub(0x00858286, args=1, table=digit), Stub(0x00858339, args=1, table=alnum)]
    sprite_stubs = [Stub(0x007A9044), Stub(0x0082BB30, regs=("ecx",)), Stub(0x0081A9B8, args=1),
                    Stub(0x0082BB60, regs=("ecx", "edx")), Stub(0x0082B440, args=1, regs=("ecx",), pop=4, deref=[("ecx", 32)]),
                    Stub(0x004AC444), Stub(0x00829CC8, regs=("ecx",))] + ctype
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    construct_base = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)

    def f32(value):
        return struct.unpack("<I", struct.pack("<f", value))[0]

    def globals_image(**cells):
        image = bytearray(fill(0x30, 0x5A))
        for address, value in cells.items():
            struct.pack_into("<I", image, int(address, 16) - globals_base, value & 0xFFFFFFFF)
        return globals_base, bytes(image)

    def lines_regions(lines):
        """The line pointer table and the text it points at."""
        table, text = bytearray(), bytearray()
        for line in lines:
            table += dword(TEXT + len(text))
            text += line + b"\0"
        return [(LINES, bytes(table) + bytes(8)), (TEXT, bytes(text) + bytes(0x20))]

    def credits(count, records=()):
        image = bytearray(fill(0x1980))
        struct.pack_into("<I", image, 0x1928, count)
        for index, (x, y) in enumerate(records):
            struct.pack_into("<ff", image, 0x28 + 8 * index, x, y)
        return CREDITS, bytes(image)

    # 0x0040906C: three float defaults.
    vectors.append(scenario(read, 0x0040906C, 31, [globals_image()]))

    # 0x004090B0 / 0x00409CD8: destructors (vtables 0xAF25E8 / 0xAF2620); 0x0040908C / 0x00409CB4 deleting forms.
    for dtor, deleting in ((0x004090B0, 0x0040908C), (0x00409CD8, 0x00409CB4)):
        vectors.append(scenario(read, dtor, 77, [(OBJECT, fill(0x40))], [base_dtor], ecx=OBJECT))
        for flags in (0, 1, 2, 3):
            vectors.append(scenario(read, deleting, 33, [(OBJECT, fill(0x40))], [base_dtor, free], ecx=OBJECT, stack=[flags]))

    # 0x00409100: construct the credits: count the lines up to '*', sum their heights, pick the speed by build mode.
    pages = [
        ([b"*"], 0, 0),
        ([b"#STAFF", b"", b"Director", b"!", b"@", b"x", b"*end"], 0, 1),
        ([b"!", b"#a", b"", b"\xe9t", b"@", b"*"], 3, 0),
        ([b"#One", b"Two", b"", b"Three", b"!", b"#", b"@", b"Four", b"Five", b"#Six", b"Seven", b"*"], -1, 0x12345678),
    ]
    for lines, build, wide in pages:
        vectors.append(scenario(read, 0x00409100, 407,
                                [credits(0x77), globals_image(A3AD40=LINES, A3AD44=7), (0x00A72CE4, dword(wide)), tags] + constants
                                + lines_regions(lines),
                                [construct_base, Stub(0x006DC358, ret=build)], registers={"ecx": CREDITS, "fpcw": X87_DOUBLE},
                                stack=[0x40260000], build=build & 0xFFFFFFFF))

    # 0x00409298: scroll the lines: base y from the scroll (+0x24), then each line below the previous one by its kind.
    scroll_lines = [b"#STAFF", b"Director", b"", b"!", b"Name", b"@", b"#x", b"Other", b"More", b"Last", b"Tail", b"*"]
    scrolls = [
        # count, scroll, total, wide, step, finished, stale end y
        (11, 0.0, 2000.0, 0, 2.0, 0, 300.0),
        (11, 5000.0, 2000.0, 1, 2.4, 0, 300.0),
        (11, 123.456, 9917.0, 0, 2.0, 0, 0.0),
        (11, 777.25, 3141.5, 1, 2.4, 1, 100.0),
        (11, 777.25, 3141.5, 1, 2.4, 1, 250.0),
        (10, 1.0e6, 12345.0, 0, 2.0, 0, 300.0),
        (0, 30.0, 0.0, 0, 2.0, 0, 249.0),
        (0, 30.0, 0.0, 0, 2.0, 0, 250.0),
        (9, 30.0, 0.0, 0, 2.0, 1, 250.0),
    ]
    for count, scroll, total, wide, step, finished, stale in scrolls:
        image = bytearray(credits(count)[1])
        struct.pack_into("<f", image, 0x24, scroll)
        struct.pack_into("<f", image, 0x1970, total)
        struct.pack_into("<I", image, 0x1974, wide)
        struct.pack_into("<f", image, 0x196C, step)
        struct.pack_into("<f", image, 0x2C + 8 * count, stale)
        vectors.append(scenario(read, 0x00409298, 362,
                                [(CREDITS, bytes(image)), globals_image(A3AD40=LINES, A3AD44=finished)] + constants
                                + lines_regions(scroll_lines),
                                registers={"ecx": CREDITS, "fpcw": X87_DOUBLE}))

    # 0x00409404: draw the lines: pictures always, text and glyph lines faded in and out by their y.
    draw_stubs = [Stub(0x0082DBAC), Stub(0x0082DAB0), Stub(0x007087DC, args=1, ret=0x00A97920, deref=[(0, 16)]),
                  Stub(0x00789248, args=5)] + sprite_stubs
    pictures = struct.pack("<8f", 45.0, 100.0, 301.0, 356.0, 0.0, 0.0, 1.0, 1.0)
    pictures += struct.pack("<8f", 45.0, 500.0, 301.0, 756.0, 0.0, 0.0, 1.0, 1.0)
    pages = [
        [(b"#STAFF", 10.0, 30.0), (b"Director", 50.0, 60.0), (b"!", 45.0, 100.0), (b"#Ab9 x-y.z", 12.5, 200.0),
         (b"@", 45.0, 500.0), (b"Producer", 50.0, 400.0), (b"Thanks", 50.0, 422.0), (b"#bye", 20.0, 390.0), (b"#", 1.0, 41.0)],
        [(b"#edge", 0.0, 40.0), (b"Edge", 0.0, 40.0), (b"#in", 3.0, 79.75), (b"Full", 3.0, 80.0), (b"#Full", 3.0, 382.0),
         (b"Out", 3.0, 382.5), (b"#out", 3.0, 421.99), (b"Gone", 3.0, 422.0), (b"#gone", 3.0, 1000.0), (b"Below", 3.0, -50.0),
         (b"Nan", 3.0, float("nan")), (b"#nan", 3.0, float("nan"))],
        [(b"#&'()*+,-./:;<=>?^_~", 2.0, 150.0), (b"#\xe9\x80 !\"", 2.0, 150.0), (b"#Zz09qQ##m", -1.5, 41.0)],
        [],
    ]
    for page in pages:
        lines = [line for line, _, _ in page] + [b"*"]
        records = [(x, y) for _, x, y in page]
        image = bytearray(credits(len(page), records)[1])
        image[0x192C:0x196C] = pictures
        vectors.append(scenario(read, 0x00409404, 1330,
                                [(CREDITS, bytes(image)), globals_image(A3AD40=LINES, A3AD48=0x009A3070), widths] + constants
                                + lines_regions(lines),
                                draw_stubs, registers={"ecx": CREDITS, "fpcw": X87_DOUBLE}, count=5000000))

    # 0x0040996C: draw a glyph string at x, y with a depth and a colour.
    texts = [(b"", 0.0, 0.0, 0x3F7FFF58, 0xFFFFFFFF), (b"#", 1.0, 2.0, 0x3F000000, 0x80FFFFFF),
             (b"Hello, World 2004!", 100.25, 240.5, 0x3F7FFF58, 0xFFFFFFFF),
             (b"abc~^<>&:()/.-", -7.0, 13.0, 0x00000000, 0x00FFFFFF), (b"#A#b#0#\xff#", 0.5, 0.5, 0xBF800000, 0x12345678),
             (b"PHANTASY STAR ONLINE", 33.0, 400.0, 0x3F7FFF58, 0x7FFFFFFF)]
    for text, x, y, depth, color in texts:
        vectors.append(scenario(read, 0x0040996C, 777,
                                [globals_image(A3AD48=0x009A3070), widths] + constants + lines_regions([text]),
                                sprite_stubs, registers={"fpcw": X87_DOUBLE}, stack=[f32(x), f32(y), depth, color, TEXT],
                                count=5000000))

    # 0x00409938: release the font list (0xA3AD48) and the line file (0xA3AD40).
    release = [Stub(0x00829DE0, regs=("ecx",)), Stub(0x005B9BAC, args=1)]
    for font, held in ((0, 0), (0x009A3070, 0), (0, LINES), (0x009A3070, LINES)):
        vectors.append(scenario(read, 0x00409938, 52, [globals_image(A3AD48=font, A3AD40=held)], release))

    # 0x00409C78: the finished flag.
    for finished in (0, 1, 0x80000000):
        vectors.append(scenario(read, 0x00409C78, 6, [globals_image(A3AD44=finished)]))

    # 0x00409C80: load the font list "ed128_font.gvm" and the line file "AdEnding.rel".
    names = (0x008F9A48, read(0x008F9A48, 0x20))
    for loaded in (LINES, 0):
        vectors.append(scenario(read, 0x00409C80, 50, [globals_image(A3AD44=1), names],
                                [Stub(0x0081A7D8, args=2, deref=[(0, 16)]), Stub(0x005B938C, args=1, ret=loaded, deref=[(0, 16)])],
                                loaded=loaded))

    # 0x00409D28: construct the fade for a mode.
    for mode in (0, 1, 2, 7):
        vectors.append(scenario(read, 0x00409D28, 63, [(FADE, fill(0x40)), tags],
                                [construct_base, Stub(0x0040A080, args=1, regs=("ecx",), pop=4)], ecx=FADE, stack=[0x40260000, mode]))

    def fade(mode, width=0.0, level=0.0, step=0.0, color=0x11223344, frame=5, word8=0x1234):
        image = bytearray(fill(0x40))
        struct.pack_into("<H", image, 8, word8)
        struct.pack_into("<IfIIfIf", image, 0x1C, frame, width, 0xAAAAAAAA, mode & 0xFFFFFFFF, level, color, step)
        return FADE, bytes(image)

    # 0x00409D68: the fade's step: widen the bars, or move the level up or down and clamp it, ending the task.
    steps = [(1, 0, {}), (0, 0, {"width": 0.0}), (0, 0, {"width": 579.5}), (0, 0, {"width": 580.0}), (0, 0, {"width": 600.0}),
             (0, 0, {"width": -1000.0}), (0, 0, {"width": float("nan")}),
             (1, 1, {"level": 0.0, "step": 0.025}), (1, 1, {"level": 0.975, "step": 0.025}), (1, 1, {"level": 0.99, "step": 0.025}),
             (1, 1, {"level": 0.5, "step": -0.75}), (1, 1, {"level": 0.3, "step": 0.1, "word8": 0xFFFE}),
             (1, 1, {"level": float("nan"), "step": 0.1}),
             (1, 2, {"level": 1.0, "step": -0.06666667}), (1, 2, {"level": 0.06666667, "step": -0.06666667}),
             (1, 2, {"level": 0.05, "step": -0.06666667}), (1, 2, {"level": 0.7, "step": 0.5}), (1, 2, {"level": float("nan")}),
             (1, 3, {}), (1, -1, {}), (0x10, 1, {"level": 0.2, "step": 0.2})]
    for unqueued, mode, fields in steps:
        vectors.append(scenario(read, 0x00409D68, 288, [fade(mode, **fields)] + constants,
                                [Stub(0x008173B4, regs=("ecx",), ret=unqueued)], registers={"ecx": FADE, "fpcw": X87_DOUBLE},
                                unqueued=unqueued))

    # 0x00409E88: the fade's draw: 160 bar pairs in mode 0, a full-screen quad of the colour in modes 1 and 2.
    draw = [Stub(0x0082ACFC, args=2), Stub(0x0082B558, args=4, deref=[((0, None, 8), 8), ((0, 0), 32), ((0, 4), 16)]),
            Stub(0x0082B5D8, args=4, deref=[((0, None, 8), 8), ((0, 0), 32), ((0, 4), 16)])]
    for unqueued, mode, width in ((0, 0, 0.0), (1, 0, 0.0), (1, 0, 123.5), (1, 1, 0.0), (1, 2, 0.0), (1, 3, 0.0), (1, -1, 0.0)):
        stubs = [Stub(0x008173B4, regs=("ecx",), ret=unqueued)] + draw
        vectors.append(scenario(read, 0x00409E88, 502, [fade(mode, width=width, color=0x80FFFFFF), tags] + constants, stubs,
                                registers={"ecx": FADE, "fpcw": X87_DOUBLE}, unqueued=unqueued))
    write("0040906C_family.json", vectors)


# Batch L8: the ending stage, its orbiting camera, effect ring and save prompt at 0x0040A080..0x0040AE0C.

def fbits(value):
    """The dword bits of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def ending_vectors(read):
    """0x0040A080..0x0040AE0C: the ending fade start, stage, camera, effect ring and save-prompt steps."""
    vectors = []
    camera, stage, ring = 0x40200000, 0x40210000, 0x40220000
    parent, children, menu, caption, label, task = 0x40260000, 0x40300000, 0x40500000, 0x40510000, 0x40520000, 0x40530000
    tags = (0x009A3084, read(0x009A3084, 12))
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    construct = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)

    def image(size, seed=0xEE, **cells):
        data = bytearray(fill(size, seed))
        for offset, value in cells.items():
            struct.pack_into("<I", data, int(offset[1:], 16), value & 0xFFFFFFFF)
        return bytes(data)

    # 0x0040A080: start the fade object's level and step for a mode (1 in, 2 out, others unchanged).
    for mode in (0, 1, 2, 3, -1):
        vectors.append(scenario(read, 0x0040A080, 66, [(camera, fill(0x40))], ecx=camera, stack=[mode]))

    # 0x0040A0E8 / 0x0040A0C4: the camera's destructor (vtable 0xAF2680, resets the up axis) and deleting form.
    reset_up = Stub(0x004D45C0)
    vectors.append(scenario(read, 0x0040A0E8, 92, [(camera, fill(0x4C))], [reset_up, base_dtor], ecx=camera))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040A0C4, 33, [(camera, fill(0x4C))], [reset_up, base_dtor, free], ecx=camera,
                                stack=[flags]))

    # 0x0040A144: the camera's constructor (owner, flag at +0x1C).
    camera_stubs = [construct, Stub(0x0081E1F4)]
    for owner, flag in ((parent, 1), (0, 0), (parent, -1)):
        vectors.append(scenario(read, 0x0040A144, 142, [(camera, fill(0x4C)), tags], camera_stubs, ecx=camera,
                                stack=[owner, flag]))

    # 0x0040A1D4: the camera step (turn by the analog input, orbit, ease toward the orbit point, place the camera).
    constants = (0x008F9AD0, read(0x008F9AD0, 0x28))
    cases = [
        # flag, counter, angle, lateral, turn, sines, cosines, squared length, position
        (0, 0, 0, 0, 0, (0.0, 0.0, 1.0), (1.0, 0.0), 1.0, (0.0, 0.0, 0.0)),
        (1, 7, 0x1234, 100, -200, (0.5, 0.25, -0.75), (0.866, -0.125), 2.5, (10.0, -20.0, 30.0)),
        (0, 0x7FFFFFFF, 0xFFFF, -32768, 32767, (-0.3, 0.9, 0.1), (-0.6, 0.7), 0.0, (1.5, 2.5, -3.5)),
        (3, -1, -5000, 32767, -32768, (0.7071, -0.7071, -0.0), (-0.0, 0.7071), float("nan"), (-100.0, 50.0, 0.25)),
        (0, 12, 0x30000, 45, 45, (-0.0, 0.0, 0.33), (0.0, -0.0), 1e-6, (99.0, 100.0, 101.0)),
        (-1, 99, 0xFE4C, -1, 1, (1.0, -1.0, 0.5), (0.5, 1.0), 12345.0, (0.0, 0.0, 0.0)),
        (0, 5, 0x10000 - 0x1B4, 1234, -9, (0.123, 0.456, 0.789), (-0.987, -0.654), -1.0, (7.0, 8.0, 9.0)),
        (2, 5, 0xFC00, -77, 10, (0.123, 0.456, 0.789), (-0.987, -0.654), 3.0, (-7.0, -8.0, -9.0)),
        (5, 0, 0x8000, 3, -7, (0.1, 0.3, -0.2), (0.7, -0.9), 0.5, (0.3, -0.7, 1.1)),
        (0, 0, 0x4000, -3, 7, (0.333, -0.777, 0.111), (0.999, 0.001), 0.25, (1e-3, 2e-3, -3e-3)),
    ]
    for flag, counter, angle, lateral, turn, sines, cosines, squared, position in cases:
        data = bytearray(image(0x4C, x1C=flag, x20=counter, x24=angle))
        struct.pack_into("<3f", data, 0x40, *position)
        analog = bytearray(fill(8, 0x5A))
        struct.pack_into("<h", analog, 0, lateral)
        struct.pack_into("<h", analog, 6, turn)
        stubs = [Stub(0x004D31F4, args=1), Stub(0x0082DCBC, regs=("ecx",), ret=[fbits(v) for v in sines], st0=True),
                 Stub(0x0082DDD8, regs=("ecx",), ret=[fbits(v) for v in cosines], st0=True),
                 Stub(0x0082DEF4, regs=("ecx",), ret=fbits(squared), st0=True),
                 Stub(0x0082DF08, regs=("ecx",), ret=fbits(4.0), deref=[("ecx", 12)], st0=True),
                 Stub(0x004D45A0, args=1), Stub(0x004D33C0, args=2)]
        vectors.append(scenario(read, 0x0040A1D4, 485, [(camera, bytes(data)), (0x00AAE8B0, bytes(analog)), constants], stubs,
                                registers={"ecx": camera, "fpcw": X87_DOUBLE}, sines=[fbits(v) for v in sines],
                                cosines=[fbits(v) for v in cosines], squared=fbits(squared)))

    # 0x0040A3E0 / 0x0040A3BC: the stage's destructor (vtable 0xAF26F0) and deleting form.
    vectors.append(scenario(read, 0x0040A3E0, 77, [(stage, fill(0x40))], [base_dtor], ecx=stage))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040A3BC, 33, [(stage, fill(0x40))], [base_dtor, free], ecx=stage, stack=[flags]))

    # 0x0040AA28: the effect ring's constructor (twelve effect rows from the rodata tables, then the centre effect).
    tables = [(0x008F9B00, read(0x008F9B00, 0x90)), (0x008F9BA0, read(0x008F9BA0, 0x90)), (0x008F9C30, read(0x008F9C30, 0x18))]
    records = [0x40400000 + 0x100 * k for k in range(13)]

    def ring_stubs(created):
        return [construct, Stub(0x0086B688, args=3),
                Stub(0x0050A664, args=5, ret=created, deref=[(0, 12), (1, 12)])]

    for owner, created in ((parent, records), (0, [0] * 12 + [0x40400D00])):
        vectors.append(scenario(read, 0x0040AA28, 305, [(ring, fill(0x3A0)), tags] + tables, ring_stubs(created), ecx=ring,
                                stack=[owner], records=created))

    # 0x0040A430: the stage's constructor (allocates the camera and the effect ring under itself).
    for owner, flag, allocated in ((parent, 1, (camera, ring)), (0, 0, (0, ring)), (parent, 5, (camera, 0)), (parent, 0, (0, 0))):
        regions = [(stage, fill(0x40)), (camera, fill(0x4C, 0x11)), (ring, fill(0x3A0, 0x22)), tags] + tables
        stubs = [Stub(0x005CABA4, args=1, ret=list(allocated)), Stub(0x0081E1F4)] + ring_stubs(records)
        vectors.append(scenario(read, 0x0040A430, 221, regions, stubs, ecx=stage, stack=[owner, flag],
                                allocated=list(allocated), records=records))

    # 0x0040A510: the effect ring's deleting destructor (releases the centre effect and the 32 row effects).
    for flags, pattern in ((1, "all"), (0, "all"), (3, "none"), (2, "odd"), (1, "third")):
        held = [0x39C] + [0x34 + 0x1C * k for k in range(32)]
        data = bytearray(fill(0x3A0))
        effects = bytearray(fill(0x20 * 33, 0x33))
        for index, offset in enumerate(held):
            used = pattern == "all" or (pattern == "odd" and index % 2) or (pattern == "third" and index % 3 == 0)
            struct.pack_into("<I", data, offset, children + 0x20 * index if used else 0)
            struct.pack_into("<H", effects, 0x20 * index + 8, (0x0000, 0x8000, 0xFFFE, 0x1234)[index % 4])
        vectors.append(scenario(read, 0x0040A510, 1301, [(ring, bytes(data)), (children, bytes(effects))], [base_dtor, free],
                                ecx=ring, stack=[flags]))

    # 0x0040AB5C: the save prompt's choice step (cancel, pick 0/1 to finish, pick 2 to ask for confirmation).
    text = 0x41500000
    for word, first, second, created in ((0x0004, 0, 0, caption), (0x0006, 0, 0, caption), (0x0000, 0, 0, caption),
                                         (0x0002, 5, -1, caption), (0x0002, 0, 0, caption), (0x0002, 1, 1, caption),
                                         (0xFFFB, 7, 2, caption), (0x0002, 2, 2, 0), (0x0002, 3, 3, caption)):
        menu_data = bytearray(fill(0x90, 0x44))
        struct.pack_into("<H", menu_data, 0x84, word)
        stubs = [Stub(0x007365F4, regs=("ecx",), ret=[first, second]), Stub(0x0073600C, regs=("ecx",)),
                 Stub(0x0073CD8C, args=2, ret=created), Stub(0x00792FE8, args=2, ret=text),
                 Stub(0x0073CE70, args=3, regs=("ecx",), pop=12), Stub(0x0073D148, args=1, regs=("ecx",), pop=4)]
        vectors.append(scenario(read, 0x0040AB5C, 149, [(stage, image(0x40, x34=menu)), (menu, bytes(menu_data))], stubs,
                                ecx=stage, selections=[first, second], created=created, text=text))

    # 0x0040ABF4: the save prompt's confirmation step.
    confirm_cases = [
        # cancelled, decided, selection, child, label, caption, build mode, created task, menu word
        (1, 0, 0, task, label, caption, 0, 0, 0xFFFF),
        (1, 1, 1, 0, 0, 0, 0, 0, 0x0002),
        (0, 0, 0, task, label, caption, 0, 0, 0x1234),
        (0, 1, 0, task, label, caption, 0, 0x40540000, 0x0007),
        (0, 1, 0, 0, label, 0, 3, 0x40540000, 0x0002),
        (0, 1, 0, task, label, caption, 0, 0, 0xFFFF),
        (0, 1, 0, 0, 0, 0, 2, 0, 0x0002),
        (0, 1, 1, task, label, caption, 0, 0, 0x00FD),
        (0, 1, 1, 0, 0, 0, 0, 0, 0x0002),
        (0, 1, 2, task, label, caption, 0, 0, 0x0002),
        (0, 1, -1, task, label, caption, 0, 0, 0x0002),
    ]
    for cancelled, decided, selection, child, held_label, held_caption, mode, created, word in confirm_cases:
        menu_data = bytearray(fill(0x90, 0x44))
        struct.pack_into("<I", menu_data, 0x60, held_label)
        struct.pack_into("<H", menu_data, 0x84, word)
        child_data = bytearray(fill(0x20, 0x55))
        struct.pack_into("<H", child_data, 8, 0x8000)
        regions = [(stage, image(0x40, x1C=child, x34=menu, x38=held_caption)), (menu, bytes(menu_data)), (task, bytes(child_data))]
        stubs = [Stub(0x0073D114, regs=("ecx",), ret=cancelled), Stub(0x0073CE50, regs=("ecx",), ret=decided),
                 Stub(0x0073D134, regs=("ecx",), ret=selection), Stub(0x0073605C, regs=("ecx",)),
                 Stub(0x00760ACC, args=1, regs=("ecx",), pop=4), Stub(0x0073D160, regs=("ecx",)),
                 Stub(0x006DC358, ret=mode), Stub(0x00407554, args=3, ret=created)]
        vectors.append(scenario(read, 0x0040ABF4, 343, regions, stubs, ecx=stage, cancelled=cancelled, decided=decided,
                                selection=selection, mode=mode, created=created))

    # 0x0040AD4C: wait for the save task to finish.
    for child, result, mode in ((0, 0, 0), (task, 1, 0), (task, 0, 0), (task, 0, 4), (task, 2, 0), (task, -1, 0)):
        child_data = bytearray(fill(0x40, 0x55))
        struct.pack_into("<H", child_data, 8, 0x4000)
        stubs = [Stub(0x004076B0, regs=("ecx",), ret=result), Stub(0x006DC358, ret=mode), Stub(0x0061CDB0, args=1)]
        vectors.append(scenario(read, 0x0040AD4C, 91, [(stage, image(0x40, x1C=child)), (task, bytes(child_data))], stubs,
                                ecx=stage, result=result, mode=mode))

    # 0x0040ADA8 / 0x0040ADCC: start the system load when nothing is pending, then wait for the pending word to clear.
    for pending in (0, 5):
        vectors.append(scenario(read, 0x0040ADA8, 36, [(stage, fill(0x40)), (0x00A95DE0, dword(pending))],
                                [Stub(0x006C2944)], ecx=stage))
    for pending in (0, 3, -1):
        vectors.append(scenario(read, 0x0040ADCC, 17, [(stage, fill(0x40)), (0x00A95DE0, dword(pending))], ecx=stage))

    # 0x0040ADE0: go to the last state.
    vectors.append(scenario(read, 0x0040ADE0, 8, [(stage, fill(0x40))], ecx=stage))

    # 0x0040ADE8: release the menu and mark the prompt finished.
    for held, flags in ((menu, 0x10), (0, 0xFFFFFFFE), (menu, 1)):
        vectors.append(scenario(read, 0x0040ADE8, 33, [(stage, image(0x40, x34=held, x2C=flags))],
                                [Stub(0x007127B0, regs=("ecx",))], ecx=stage))

    # 0x0040AE0C: whether saving is offered (build mode 0..4 and the probe answers nonzero).
    for mode, probe in ((0, 1), (0, 0), (4, 7), (5, 1), (-1, 1), (2, 0), (0x7FFFFFFF, 0)):
        vectors.append(scenario(read, 0x0040AE0C, 39, [(stage, fill(0x40))],
                                [Stub(0x006DC358, ret=mode), Stub(0x006C4480, args=1, ret=probe)], ecx=stage, mode=mode,
                                probe=probe))
    write("0040A080_family.json", vectors)


# Batch L9: the save-check prompt's messages, the AdDrawLine task (vtables 0xAF2540 / 0xAF2550) and the model
# preview task (vtable 0xAF25B0) at 0x004080AC..0x00408F21.

ADL_GROUP = 0x40200000
ADL_CHILD = 0x40210000
ADL_SEGMENTS = 0x40220000
ADL_LINES = 0x40230000
ADL_PREVIEW = 0x40240000
ADL_PREVIEW_MODEL = 0x40250000
ADL_FAKE_VTABLE = 0x40260000
ADL_FAKE_DELETE = 0x40270000
ADL_FAKE_DATA = 0x40270400
ADL_LINE_TABLE = 0x40280000
ADL_LINE_ENTRIES = 0x40290400


def line_record(ident, x0, y0, z0, color0, x1, y1, z1, color1, speed, width):
    """One 0x2C-byte line record: id, start (x, y, depth, colour), end (x, y, depth, colour), speed and width."""
    return struct.pack("<I3fI3fI2f", ident & 0xFFFFFFFF, x0, y0, z0, color0, x1, y1, z1, color1, speed, width)


def float_word(value):
    """The bits of a float."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def ad_draw_line_vectors(read):
    """0x004080AC..0x00408F21: the save-check prompt's messages, the AdDrawLine task and the model preview task."""
    vectors = []
    status = 0x00A3ACF0

    def status_block(**cells):
        image = bytearray(fill(0x50, 0x5A))
        for address, value in cells.items():
            struct.pack_into("<I", image, int(address, 16) - status, value & 0xFFFFFFFF)
        return status, bytes(image)

    rodata = [(0x009A3028, read(0x009A3028, 8)), (0x008F8F80, read(0x008F8F80, 0x34))]

    def allocate(*values):
        return Stub(0x005CABA4, args=1, ret=list(values) or [0])

    construct_base = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    virtual_delete = Stub(ADL_FAKE_DELETE, args=1, regs=("ecx",), pop=4)
    fake_vtable = (ADL_FAKE_VTABLE, struct.pack("<II", ADL_FAKE_DELETE, ADL_FAKE_DATA))

    # 0x004080AC: draw the save-check prompt message picked by its kind at +0x24.
    message, draw = Stub(0x00792FE8, args=2, ret=0x402A0000), Stub(0x007AB534, args=3)
    for code in list(range(14)) + [-1, 100, 0x7FFFFFFF]:
        image = bytearray(fill(0x40))
        struct.pack_into("<i", image, 0x24, code)
        vectors.append(scenario(read, 0x004080AC, 340, [(ADL_GROUP, bytes(image)), (0x008F8EC4, read(0x008F8EC4, 52))],
                                [message, draw], ecx=ADL_GROUP, text=0x402A0000))

    # 0x00408200: open the prompt held at 0xA3AD08 with a kind; 0x0040821C read its choice at 0xA3AD04; 0x00408224 the scales;
    # 0x00408244 clear the two cells; 0x0040835C advance and draw the spinner.
    for held, code in ((0, 5), (ADL_GROUP, 0), (ADL_GROUP, 7), (ADL_GROUP, -1)):
        vectors.append(scenario(read, 0x00408200, 25, [status_block(A3AD08=held), (ADL_GROUP, fill(0x40))], stack=[code]))
    for value in (0, 0x12345678):
        vectors.append(scenario(read, 0x0040821C, 6, [status_block(A3AD04=value)]))
    vectors.append(scenario(read, 0x00408224, 31, [status_block()]))
    vectors.append(scenario(read, 0x00408244, 23, [status_block()], [Stub(0x0041560C), Stub(0x00415A28)]))
    vectors.append(scenario(read, 0x0040835C, 11, [], [Stub(0x007BC4E8), Stub(0x007BC508)]))

    # 0x00408280 / 0x0040830C / 0x00408CD8: destructors (vtables 0xAF2540 / 0xAF2550 / 0xAF25B0) and their deleting forms.
    def group_image(child=0):
        image = bytearray(fill(0x40))
        struct.pack_into("<I", image, 0x20, child)
        return ADL_GROUP, bytes(image)

    child_image = (ADL_CHILD, struct.pack("<I", ADL_FAKE_VTABLE) + fill(0x3C, 0x11))
    for child in (0, ADL_CHILD):
        vectors.append(scenario(read, 0x00408280, 102, [group_image(child), child_image, fake_vtable],
                                [base_dtor, virtual_delete], ecx=ADL_GROUP))
    for flags, child in ((0, ADL_CHILD), (1, 0), (2, ADL_CHILD), (3, ADL_CHILD)):
        vectors.append(scenario(read, 0x0040825C, 33, [group_image(child), child_image, fake_vtable],
                                [base_dtor, virtual_delete, free], ecx=ADL_GROUP, stack=[flags]))
    for dtor, deleting in ((0x0040830C, 0x004082E8), (0x00408CD8, 0x00408CB4)):
        vectors.append(scenario(read, dtor, 77, [(ADL_GROUP, fill(0x40))], [base_dtor], ecx=ADL_GROUP))
        for flags in (0, 1, 2, 3):
            vectors.append(scenario(read, deleting, 33, [(ADL_GROUP, fill(0x40))], [base_dtor, free], ecx=ADL_GROUP, stack=[flags]))

    # 0x0040840C: the line segment constructor (parent, record, owner; ret 0xC).
    records = [
        line_record(1, 0.0, 0.0, 10.0, 0x10203040, 3.0, 4.0, 20.0, 0x50607080, 1.0, 2.0),
        line_record(2, 100.0, 50.0, 0.5, 0xFF0000FF, 40.0, -30.0, 2.0, 0x00FF00FF, 4.0, 3.0),
        line_record(3, -12.5, 7.25, 3.0, 0x80808080, 17.75, -41.0, 9.0, 0x7F7F7F7F, 2.5, 1.5),
        line_record(4, 1.0, 2.0, 0.0, 0x00000000, 1.0, 2.0, 0.0, 0xFFFFFFFF, 2.0, 4.0),
        line_record(5, 320.0, 240.0, 1.0, 0xFFFFFFFF, 0.0, 0.0, 1.0, 0x00000000, 0.0, 8.0),
        line_record(6, 0.1, 0.2, 0.3, 0x01020304, 1.7, -2.9, 0.7, 0xF0E0D0C0, 0.33, 0.6),
        line_record(-1, 5.0, 5.0, -4.0, 0x12345678, 5.0, 25.0, -8.0, 0x87654321, 5.0, -2.0),
    ]

    def build_segment(record, owner):
        regions = [(ADL_SEGMENTS, fill(0xB0)), (ADL_LINES, record)] + rodata
        return scenario(read, 0x0040840C, 672, regions, [construct_base], registers={"ecx": ADL_SEGMENTS, "fpcw": X87_DOUBLE},
                        stack=[0x40290000, ADL_LINES, owner])

    for record in records:
        vectors.append(build_segment(record, ADL_GROUP))

    # 0x00408368: create a segment unless the record is absent or its speed is zero (cdecl parent, record, owner).
    def speed_record(bits):
        image = bytearray(records[0])
        struct.pack_into("<I", image, 0x24, bits)
        return bytes(image)

    for record, allocated in ((records[0], ADL_SEGMENTS), (speed_record(0), ADL_SEGMENTS), (speed_record(0x80000000), ADL_SEGMENTS),
                              (speed_record(0x7FC00000), ADL_SEGMENTS), (records[1], 0), (None, ADL_SEGMENTS)):
        vectors.append(scenario(read, 0x00408368, 164, [(ADL_SEGMENTS, fill(0xB0)), (ADL_LINES, record or records[0])] + rodata,
                                [allocate(allocated), construct_base],
                                stack=[0x40290000, ADL_LINES if record else 0, ADL_GROUP], registers={"fpcw": X87_DOUBLE},
                                allocations=[allocated]))

    # The line table entry: count, (key, record index) pairs and the records.
    def line_table(pairs, table_records):
        image = bytearray(fill(0x400, 0x3C))
        struct.pack_into("<III", image, 0, len(pairs), ADL_LINE_TABLE + 0x10, ADL_LINE_TABLE + 0x100)
        for index, (key, which) in enumerate(pairs):
            struct.pack_into("<iI", image, 0x10 + 8 * index, key, which)
        for index, record in enumerate(table_records):
            image[0x100 + 0x2C * index: 0x100 + 0x2C * (index + 1)] = record
        return ADL_LINE_TABLE, bytes(image)

    seg = [ADL_SEGMENTS + 0xC0 * k for k in range(4)]

    def segment_region(chain=()):
        image = bytearray(fill(0xC0 * 4, 0x77))
        for index, address in enumerate(chain):
            struct.pack_into("<I", image, (address - ADL_SEGMENTS) + 0x10, chain[index + 1] if index + 1 < len(chain) else 0)
        return ADL_SEGMENTS, bytes(image)

    def child_task(first=0):
        image = bytearray(fill(0x40, 0x11))
        struct.pack_into("<I", image, 0x18, first)
        return ADL_CHILD, bytes(image)

    table_records = [records[0], records[1], speed_record(0), records[2]]

    # 0x004086AC: the line group constructor (parent, table entry, scale; ret 0xC).
    cases = [
        # scale, chain, pairs, allocations
        (2.0, (), (), [ADL_CHILD]),
        (4.0, (seg[2], seg[3]), ((-1, 0), (5, 1), (-1, 2), (-1, 3)), [ADL_CHILD, seg[0], seg[1]]),
        (0.0, (seg[2],), ((-1, 0), (-1, 1)), [ADL_CHILD, seg[0], seg[1]]),
        (-0.0, (seg[2],), ((-1, 0),), [ADL_CHILD, seg[0]]),
        (float("nan"), (seg[2],), ((-1, 0),), [ADL_CHILD, seg[0]]),
        (0.5, (), ((-1, 0), (-1, 1)), [ADL_CHILD, 0, seg[1]]),
        (3.0, (), ((-1, 3), (7, 0)), [0, seg[0]]),
    ]
    for scale, chain, pairs, allocations in cases:
        regions = [(ADL_GROUP, fill(0x40)), child_task(chain[0] if chain else 0), segment_region(chain),
                   line_table(pairs, table_records), (0x00000000, bytes(0x20))] + rodata
        vectors.append(scenario(read, 0x004086AC, 521, regions, [allocate(*allocations), construct_base],
                                registers={"ecx": ADL_GROUP, "fpcw": X87_DOUBLE}, stack=[0x40290000, ADL_LINE_TABLE, float_word(scale)],
                                allocations=allocations))

    # 0x004088B8: create the line group of a table entry (cdecl parent, index, scale).
    entries = bytearray(fill(0x30, 0x2E))
    struct.pack_into("<III", entries, 0x0C, 1, ADL_LINE_TABLE + 0x10, ADL_LINE_TABLE + 0x100)
    for table, allocations in ((0, [ADL_GROUP]), (ADL_LINE_ENTRIES, [0]), (ADL_LINE_ENTRIES, [ADL_GROUP, ADL_CHILD, seg[0]])):
        regions = [status_block(A3AD14=table), (ADL_LINE_ENTRIES, bytes(entries)), (ADL_GROUP, fill(0x40)), child_task(), segment_region(),
                   line_table(((-1, 0),), table_records)] + rodata
        vectors.append(scenario(read, 0x004088B8, 165, regions, [allocate(*allocations), construct_base],
                                stack=[0x40290000, 1, 0x40000000], registers={"fpcw": X87_DOUBLE}, allocations=allocations))

    # 0x00408960: delete the line archive held at 0xA3AD18.
    for held in (0, ADL_CHILD):
        vectors.append(scenario(read, 0x00408960, 31, [status_block(A3AD18=held, A3AD14=ADL_LINE_ENTRIES), child_image, fake_vtable],
                                [virtual_delete]))

    # 0x00408980: the line group's step.
    for child in (0, ADL_CHILD):
        vectors.append(scenario(read, 0x00408980, 29, [group_image(child)], [Stub(0x00817574, regs=("ecx",))], ecx=ADL_GROUP))

    # 0x004089A0: the line group's draw.
    for flag, deferred, scene, mode, child in ((0, 1, 0, 0, ADL_CHILD), (0, 0, 0, 0, ADL_CHILD), (0, 0, 2, 1, 0), (1, 0, 0, 0, ADL_CHILD),
                                               (1, 0, 2, 1, ADL_CHILD), (1, 0, 2, 0, ADL_CHILD), (1, 0, 2, 2, 0), (1, 0, 3, 1, 0)):
        image = bytearray(group_image(child)[1])
        struct.pack_into("<I", image, 0x28, flag)
        stubs = [Stub(0x008173D0, regs=("ecx",), ret=deferred), Stub(0x007A61A4, ret=scene), Stub(0x007A9044),
                 Stub(0x00818F50, regs=("ecx",)), Stub(0x007A9318), Stub(0x007A93D8)]
        vectors.append(scenario(read, 0x004089A0, 85, [(ADL_GROUP, bytes(image)), (0x00A16380, dword(mode))], stubs, ecx=ADL_GROUP,
                                deferred=deferred, scene=scene))

    # 0x004089F8: the segment's step: advance the head until the time reaches the length, then spawn the followers.
    def stepped(record, time, owner=0, word=0xFFFF):
        image = bytearray.fromhex(build_segment(record, owner)["after"][0][1])
        struct.pack_into("<f", image, 0x4C, time)
        struct.pack_into("<H", image, 8, word)
        return bytes(image)

    step_cases = [
        # record, time, owner, word, pairs, allocations, group scale
        (records[0], 0.0, 0, 0xFFFF, (), [], 1.0),
        (records[1], 3.0, 0, 0x0010, (), [], 1.0),
        (records[2], 1.0, 0, 0x1234, (), [], 1.0),
        (records[5], 0.0, 0, 0xFFEF, (), [], 1.0),
        (records[3], 0.0, 0, 0xFFFF, (), [], 1.0),
        (records[4], 0.0, 0, 0xFFFF, (), [], 1.0),
        (records[0], 4.0, 0, 0xFFFF, (), [], 1.0),
        (records[0], 4.0, ADL_GROUP, 0x0011, (), [], 1.0),
        (records[1], 30.0, ADL_GROUP, 0x0000, ((1, 0), (2, 1), (2, 2), (2, 3), (9, 0)), [seg[1], seg[2]], 2.0),
        (records[1], 100.0, ADL_GROUP, 0xFFFF, ((2, 0), (2, 3)), [0, seg[2]], 0.0),
        (records[1], 100.0, ADL_GROUP, 0xFFFF, ((2, 0),), [seg[1]], float("nan")),
    ]
    for record, time, owner, word, pairs, allocations, scale in step_cases:
        group = bytearray(group_image(ADL_CHILD)[1])
        struct.pack_into("<IIf", group, 0x1C, ADL_LINE_TABLE, ADL_CHILD, scale)
        regions = [(ADL_SEGMENTS, stepped(record, time, owner, word) + fill(0x10, 0x77)), (ADL_SEGMENTS + 0xC0, fill(0x240, 0x66)),
                   (ADL_GROUP, bytes(group)), line_table(pairs, table_records)] + rodata
        vectors.append(scenario(read, 0x004089F8, 521, regions, [allocate(*allocations), construct_base],
                                registers={"ecx": ADL_SEGMENTS, "fpcw": X87_DOUBLE}, allocations=allocations))

    # 0x00408C04: the segment's draw.
    vectors.append(scenario(read, 0x00408C04, 26, [(ADL_SEGMENTS, stepped(records[2], 1.0))],
                            [Stub(0x007A9044), Stub(0x0082B1A0, args=3, deref=[(0, 0x40)])], ecx=ADL_SEGMENTS))

    # 0x00408C20: load "AdDrawLineTask.prs", hold it at 0xA3AD18 and its table at 0xA3AD14.
    archive_image = (ADL_CHILD, struct.pack("<I", ADL_FAKE_VTABLE) + fill(0x10, 0x11))
    for allocated in (ADL_CHILD, 0):
        regions = [status_block(), archive_image, fake_vtable, (0x008F8F64, read(0x008F8F64, 0x14))]
        stubs = [Stub(0x008581C5, args=1, ret=allocated), Stub(0x005D7150, args=2, regs=("ecx",), pop=8, deref=[(0, 0x14)]),
                 Stub(ADL_FAKE_DATA, regs=("ecx",), ret=ADL_LINE_ENTRIES)]
        vectors.append(scenario(read, 0x00408C20, 148, regions, stubs, allocated=allocated, data=ADL_LINE_ENTRIES))

    # 0x00408D28: the model preview task's constructor (parent; ret 4).
    for parent in (0x40290000, 0):
        stubs = [construct_base, Stub(0x006C1BCC, args=1, ret=0x402A0000), Stub(0x006ABEFC, args=1, ret=ADL_PREVIEW_MODEL),
                 Stub(0x006AC1A4, args=1, regs=("ecx",), pop=4, deref=[(0, 12)]), Stub(0x005D6A3C, regs=("ecx",))]
        vectors.append(scenario(read, 0x00408D28, 156, [(ADL_PREVIEW, fill(0x40)), status_block()], stubs, ecx=ADL_PREVIEW,
                                stack=[parent], player=0x402A0000, model=ADL_PREVIEW_MODEL))

    # 0x00408DC4: the preview step: 0x00408DD8 the camera, 0x00408E28 the backdrop of the selection at 0xA3AD30.
    tables = [(0x008F93A0, read(0x008F93A0, 0x10C))]
    camera = [Stub(0x004D31F4, args=1), Stub(0x004D3374, args=1, deref=[((0, None, 0x14), 4), ((0, None, 0x1C), 0x18)])]
    backdrop = Stub(0x00794418, args=3, deref=[(1, 12), (2, 16)])

    def selection(index):
        image = bytearray(status_block()[1])
        image[0xA3AD30 - status] = index & 0xFF
        return status, bytes(image)

    for index in (0, 5, 12):
        vectors.append(scenario(read, 0x00408DC4, 19, [selection(index)] + tables, camera + [backdrop],
                                registers={"ecx": ADL_PREVIEW, "fpcw": X87_DOUBLE}))
    vectors.append(scenario(read, 0x00408DD8, 80, [], camera, ecx=ADL_PREVIEW))
    for index in range(13):
        vectors.append(scenario(read, 0x00408E28, 133, [selection(index)] + tables, [backdrop],
                                registers={"ecx": ADL_PREVIEW, "fpcw": X87_DOUBLE}))

    # 0x00408EF8: the model's variant from +0x964 (model in eax); 0x00408F21 place it (variant in eax, selection in dl).
    def model_region(flags):
        image = bytearray(fill(0x970, 0x55))
        struct.pack_into("<I", image, 0x964, flags)
        return ADL_PREVIEW_MODEL, bytes(image)

    for flags in (0, 0x40, 0x80, 0xC0, 0xFFFFFF3F, 0xFFFFFFFF):
        vectors.append(scenario(read, 0x00408EF8, 32, [model_region(flags)], registers={"eax": ADL_PREVIEW_MODEL}, model=ADL_PREVIEW_MODEL))
    placement = [Stub(0x006AC1A4, args=1, regs=("ecx",), pop=4, deref=[(0, 12)]), Stub(0x006AC1BC, args=1, regs=("ecx",), pop=4)]
    angles = [(0x008F8FE0, read(0x008F8FE0, 0x3C0)), (0x008F94A0, read(0x008F94A0, 0x0C))]
    for variant, selected in ((0, 0), (0, 0x12345607), (1, 0xFF03), (1, 11), (2, 2), (2, 12), (3, 4), (-1, 4)):
        regions = [status_block(A3AD34=ADL_PREVIEW_MODEL), (ADL_PREVIEW_MODEL, fill(0x970, 0x55))] + angles
        vectors.append(scenario(read, 0x00408F21, 330, regions, placement,
                                registers={"eax": variant & 0xFFFFFFFF, "edx": selected, "fpcw": X87_DOUBLE},
                                variant=variant & 0xFFFFFFFF))

    # 0x00408EB0: select an entry (cdecl char) and place the model, unless 0xA9CD68 is 3 or 0xA9C1F4 is set.
    for mode, busy, argument, flags in ((3, 0, 4, 0), (0, 1, 4, 0), (0, 0, 4, 0), (1, 0, 0x109, 0x40), (2, 0, 7, 0x80),
                                        (0, 0, 0xFFFFFF00, 0xC0)):
        regions = [status_block(A3AD34=ADL_PREVIEW_MODEL), model_region(flags), (0x00A9CD68, dword(mode)), (0x00A9C1F4, dword(busy))]
        vectors.append(scenario(read, 0x00408EB0, 66, regions + angles, placement, stack=[argument],
                                registers={"fpcw": X87_DOUBLE}))
    write("004080AC_family.json", vectors)


# Batch L10: the screen decorations at 0x0040C03C..0x0040CF30: the decoration set (vtable 0xAF2998), its overlay
# layers (0xAF2930), frame panels (0xAF29F8) and effect grids (0xAF2A80).

DECOR = 0x40200000
LAYER = 0x40300000
EFFECT_GRID = 0x40400000
DECOR_CHILD = 0x40500000
DECOR_PARENT = 0x40270000
EFFECTS = 0x40600000


def effect_table(results, base=EFFECT_GRID):
    """The 0x50A0EC stub's answers: results[i] for the i-th 12-byte record at base+0xA0 (keyed by its low byte)."""
    table = bytearray(0x100)
    for index, value in enumerate(results):
        table[(base + 0xA0 + 12 * index) & 0xFF] = value
    return bytes(table)


def screen_decoration_vectors(read):
    """Batch L10: 0x0040C03C..0x0040CF30, the decoration set, its overlay layers, frame panels and effect grids."""
    vectors = []
    slots_base = 0x00A3ADC0
    tags = (0x009A3140, read(0x009A3140, 0x10))
    secondary = (0x009A3104, read(0x009A3104, 0x3C))
    overlay_tables = (0x008F9EE0, read(0x008F9EE0, 0x6C))
    panel_groups = (0x008F9F80, read(0x008F9F80, 0x60))
    panel_rects = (0x008FA020, read(0x008FA020, 0x150))
    grid_constants = (0x008FA1AC, read(0x008FA1AC, 0x30))
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    construct_base = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)
    record = [((0, None, 8), 8), ((0, 0), 32), ((0, 4), 16)]
    polygon, lines = Stub(0x0082B5D8, args=4, deref=record), Stub(0x0082B558, args=4, deref=record)
    effects = effect_table([0 if index % 3 == 1 else 0x40 + index for index in range(32)])
    flag_stubs = [Stub(0x00508EFC, args=1, regs=("ecx",), pop=4), Stub(0x00508F48, regs=("ecx",))]

    def spawn(answers):
        return Stub(0x0050A0EC, args=3, deref=[(0, 12)], table=answers)

    def cell(address):
        return f"{address:08X}"[2:]

    def slots(**cells):
        image = bytearray(fill(0x60, 0x5A))
        for address, value in cells.items():
            struct.pack_into("<I", image, int(address, 16) - slots_base, value & 0xFFFFFFFF)
        return slots_base, bytes(image)

    def held(value):
        cells = ("A3ADDC", "A3ADE0", "A3ADE4", "A3ADF0", "A3ADF4", "A3ADFC", "A3AE00", "A3AE04")
        return {name: value(name) if callable(value) else value for name in cells}

    def layer(kind=0, frame=0):
        image = bytearray(fill(0x40))
        struct.pack_into("<II", image, 0x1C, kind & 0xFFFFFFFF, frame & 0xFFFFFFFF)
        return LAYER, bytes(image)

    def grid(kind=0, count=0, items=()):
        image = bytearray(fill(0x228))
        struct.pack_into("<I", image, 0x1C, count & 0xFFFFFFFF)
        for index, value in enumerate(items):
            struct.pack_into("<I", image, 0x20 + 4 * index, value)
        struct.pack_into("<I", image, 0x220, kind & 0xFFFFFFFF)
        return EFFECT_GRID, bytes(image)

    def patched(region, offset, fmt, *values):
        address, data = region
        image = bytearray(data)
        struct.pack_into(fmt, image, offset, *values)
        return address, bytes(image)

    # 0x0040C03C: give the five effect records at +0x20..+0x30 the vector at +0x34 and their 0x9A3104 vector.
    for pointers in ((EFFECTS, EFFECTS + 0x100, EFFECTS + 0x200, EFFECTS + 0x300, EFFECTS + 0x400), (0, EFFECTS, 0, 0x7FFFFFFF, 1)):
        image = bytearray(fill(0x40))
        struct.pack_into("<5I3f", image, 0x20, *pointers, 1.5, -2.25, 1000.0)
        vectors.append(scenario(read, 0x0040C03C, 60, [(DECOR, bytes(image)), secondary],
                                [Stub(0x00508DB8, args=1, regs=("ecx",), pop=4, deref=[(0, 12)]),
                                 Stub(0x00508DD0, args=1, regs=("ecx",), pop=4, deref=[(0, 12)])], ecx=DECOR))

    # Destructors 0x0040C09C / 0x0040C738 free the kind's slot; deleting forms 0x0040C078 / 0x0040C714.
    for dtor, deleting, first, kinds in ((0x0040C09C, 0x0040C078, 0x00A3ADDC, (0, 1, 2, 4)),
                                         (0x0040C738, 0x0040C714, 0x00A3ADF0, (0, 1, 3))):
        for kind in kinds:
            for filled in (0, LAYER):
                vectors.append(scenario(read, dtor, 102, [layer(kind), slots(**{cell(first + 4 * kind): filled})], [base_dtor],
                                        ecx=LAYER))
        for flags in (0, 1, 2, 3):
            vectors.append(scenario(read, deleting, 33, [layer(1), slots(**held(LAYER))], [base_dtor, free], ecx=LAYER,
                                    stack=[flags]))

    # Factories 0x0040C104 / 0x0040C7A0 (cdecl parent, kind) and constructors 0x0040C194 / 0x0040C830.
    for create, first, kinds in ((0x0040C104, 0x00A3ADDC, (0, 1, 2)), (0x0040C7A0, 0x00A3ADF0, (0, 1))):
        for kind in kinds:
            for existing, allocated in ((0x40610000, LAYER), (0, LAYER), (0, 0)):
                vectors.append(scenario(read, create, 144, [layer(0x77, 0x88), slots(**{cell(first + 4 * kind): existing}), tags],
                                        [Stub(0x005CABA4, args=1, ret=allocated), construct_base],
                                        stack=[DECOR_PARENT, kind], allocated=allocated))
    for construct in (0x0040C194, 0x0040C830):
        for parent, kind in ((DECOR_PARENT, 0), (0, 2), (DECOR, -1)):
            vectors.append(scenario(read, construct, 50, [layer(0x77, 0x88), tags], [construct_base], ecx=LAYER,
                                    stack=[parent, kind & 0xFFFFFFFF]))

    # Steps 0x0040C1C8 / 0x0040C864: count frames at +0x20 and draw from the second frame on, unless 0xA16380 is 1.
    for step in (0x0040C1C8, 0x0040C864):
        for mode, frame in ((1, 5), (0, -1), (0, 0), (0, 1), (0, 7), (2, 1), (0, 0x7FFFFFFF), (0, -5)):
            vectors.append(scenario(read, step, 31, [layer(1, frame), (0x00A16380, dword(mode)), overlay_tables, panel_rects],
                                    [polygon, lines], registers={"ecx": LAYER, "fpcw": X87_DOUBLE}))

    # 0x0040C1E8: the overlay draw: 120 scan lines (kind 0), two black boxes (1), two shaded boxes (2), nothing else.
    odd = patched(overlay_tables, 0x14, "<f", 1.0 / 3.0)
    odd = patched(odd, 0x1C, "<f", 0.1)
    odd = patched(odd, 0x28, "<8f", 1.0e8, 0.3, 7.7, 1.0e-3, 0.1, -3.3, 16777217.0, float("inf"))
    odd = patched(odd, 0x4C, "<8f", 3.3, 1.1, 0.7, -0.2, 1.0e-7, 2.5e7, float("nan"), 5.0)
    for kind, tables in ((0, overlay_tables), (1, overlay_tables), (2, overlay_tables), (3, overlay_tables),
                         (-1, overlay_tables), (0, odd), (1, odd), (2, odd)):
        vectors.append(scenario(read, 0x0040C1E8, 765, [layer(kind), tables], [polygon, lines],
                                registers={"ecx": LAYER, "fpcw": X87_DOUBLE}))

    # 0x0040C884: the frame panels' draw by kind; 0x0040C89C the grey frame quads; 0x0040CBA8 the six panel groups.
    for kind in (0, 1, 2, -1):
        vectors.append(scenario(read, 0x0040C884, 24, [layer(kind), panel_groups, panel_rects], [polygon],
                                registers={"ecx": LAYER, "fpcw": X87_DOUBLE}))
    odd_rects = patched(panel_rects, 0x0, "<4f", 0.3, 0.7, 1.0e-7, 3.3)
    odd_rects = patched(odd_rects, 0xE8, "<6f", 1.0e8, 0.3, 7.7, 1.0e-3, -1.5, 2.2)
    odd_rects = patched(odd_rects, 0x104, "<4f", 1.0e8, 0.3, 7.7, 1.0e-3)
    odd_rects = patched(odd_rects, 0x124, "<4f", 0.1, -3.3, 16777217.0, 1.0)
    odd_rects = patched(odd_rects, 0x134, "<4f", 1.1, float("nan"), -0.0, 2.5e7)
    for rects in (panel_rects, odd_rects):
        vectors.append(scenario(read, 0x0040C89C, 777, [rects], [polygon], registers={"ecx": LAYER, "fpcw": X87_DOUBLE}))
    for counts, rects in (((3, 3, 3, 3, 2, 2), panel_rects), ((0, 1, 3, 0, 2, 1), odd_rects), ((1, 0, 0, 0, 0, 3), odd_rects)):
        groups = bytearray(panel_groups[1])
        for index, count in enumerate(counts):
            struct.pack_into("<II", groups, 16 * index, count, 0xFF000000 | (0x112233 * (index + 1)) & 0xFFFFFF)
        vectors.append(scenario(read, 0x0040CBA8, 555, [(0x008F9F80, bytes(groups)), rects], [polygon],
                                registers={"ecx": LAYER, "fpcw": X87_DOUBLE}))

    # 0x0040C4E8: the decoration set's deleting destructor: release the child at +0x1C and mark every slot's task.
    for flags, child, cells in ((0, DECOR_CHILD, held(lambda name: DECOR_CHILD + 0x10 * (int(name, 16) - 0xA3ADDC))),
                                (1, 0, held(0)), (2, DECOR_CHILD, {**held(0), "A3ADE0": DECOR_CHILD + 0x100, "A3AE04": DECOR_CHILD + 0x200}),
                                (3, 0, {**held(0), "A3ADDC": DECOR_CHILD + 0x300, "A3ADF4": DECOR_CHILD + 0x340})):
        image = bytearray(fill(0x40))
        struct.pack_into("<I", image, 0x1C, child)
        vectors.append(scenario(read, 0x0040C4E8, 313, [(DECOR, bytes(image)), (DECOR_CHILD, fill(0x400, 0x11)), slots(**cells)],
                                [base_dtor, free], ecx=DECOR, stack=[flags]))

    # 0x0040C624: construct the decoration set: create every layer, panel and grid, then the 0x158-byte child.
    layers = [LAYER + 0x100 * index for index in range(5)]
    grids = [EFFECT_GRID + 0x1000 * index for index in range(3)]
    objects = [(address, fill(0x40)) for address in layers] + [(address, fill(0x228)) for address in grids]
    for cells, allocations in (
            (held(0x40610000), [DECOR_CHILD]),
            (held(0x40610000), [0]),
            (held(0), [layers[0], grids[0], layers[1], layers[2], layers[3], layers[4], grids[1], grids[2], DECOR_CHILD]),
            ({"A3ADDC": 0, "A3ADE0": 0x40610000, "A3ADE4": 0, "A3ADF0": 0, "A3ADF4": 0x40610000, "A3ADFC": 0x40610000,
              "A3AE00": 0, "A3AE04": 0x40610000}, [0, layers[2], layers[3], grids[1], 0])):
        vectors.append(scenario(read, 0x0040C624, 240,
                                [(DECOR, fill(0x40)), (DECOR_CHILD, fill(0x160)), slots(**cells), tags, grid_constants] + objects,
                                [Stub(0x005CABA4, args=1, ret=allocations), construct_base, Stub(0x0040B990, args=1, regs=("ecx",), pop=4),
                                 spawn(effects)] + flag_stubs,
                                registers={"ecx": DECOR, "fpcw": X87_DOUBLE}, stack=[DECOR_PARENT],
                                allocations=allocations, effects=effects.hex()))

    # 0x0040CDD4: the effect grid's deleting destructor: free the kind's slot, release the effects, destroy.
    for flags, kind, filled, count, items in (
            (0, 0, EFFECT_GRID, 0, ()), (1, 1, 0, 3, (EFFECTS, 0, EFFECTS + 0x100)), (2, 2, EFFECT_GRID, -1, (EFFECTS,)),
            (3, 2, 0, 5, (0, EFFECTS + 0x40, EFFECTS + 0x80, 0, EFFECTS + 0xC0)),
            (1, 0, EFFECT_GRID, 32, [EFFECTS + 0x10 * k for k in range(32)])):
        vectors.append(scenario(read, 0x0040CDD4, 200,
                                [grid(kind, count, items), (EFFECTS, fill(0x400, 0x22)), slots(**{cell(0x00A3ADFC + 4 * kind): filled})],
                                [base_dtor, free], ecx=EFFECT_GRID, stack=[flags]))

    # 0x0040CE9C: the effect grid factory (cdecl parent, kind); 0x0040CF30 its constructor (kinds 0, 1, 2 lay out effects).
    for kind, existing, allocated in ((0, 0x40610000, EFFECT_GRID), (0, 0, EFFECT_GRID), (1, 0, 0), (2, 0, EFFECT_GRID)):
        vectors.append(scenario(read, 0x0040CE9C, 147,
                                [grid(0x77, 0x88), slots(**{cell(0x00A3ADFC + 4 * kind): existing}), tags, grid_constants],
                                [Stub(0x005CABA4, args=1, ret=allocated), construct_base, spawn(effects)] + flag_stubs,
                                registers={"fpcw": X87_DOUBLE}, stack=[DECOR_PARENT, kind], allocated=allocated,
                                effects=effects.hex()))
    odd_grid = patched(grid_constants, 0, "<f", 0.3)
    odd_grid = patched(odd_grid, 0x14, "<5f", 1.0e8, 1.0 / 3.0, 0.7, 77.7, 0.1)
    odd_grid = patched(odd_grid, 0x28, "<f", 16777217.0)
    sparse = effect_table([0x40 + index if index % 5 == 0 else 0 for index in range(32)])
    for kind, constants, answers in ((0, grid_constants, effects), (1, grid_constants, effects), (2, grid_constants, effects),
                                     (3, grid_constants, effects), (-1, grid_constants, effects), (0, odd_grid, sparse),
                                     (1, odd_grid, sparse), (2, odd_grid, sparse), (2, grid_constants, bytes(0x100))):
        vectors.append(scenario(read, 0x0040CF30, 770, [grid(0x77, 0x88), tags, constants],
                                [construct_base, spawn(answers)] + flag_stubs,
                                registers={"ecx": EFFECT_GRID, "fpcw": X87_DOUBLE}, stack=[DECOR_PARENT, kind & 0xFFFFFFFF],
                                effects=answers.hex()))
    write("0040C03C_family.json", vectors)


# Batch L11: the ending save prompt's menu, the slot screen's build step and textures, and the screen widgets (vtables
# 0xAF27B0, 0xAF2810, 0xAF2870, 0xAF28D0) at 0x0040AE34..0x0040BF40.

MENU = 0x40200000
WIDGET = 0x40210000
DESCRIPTOR = 0x40220000


def screen_widget_vectors(read):
    """Batch L11: 0x0040AE34..0x0040BF40, the save prompt's menu, the slot screen's build step and the screen widgets."""
    vectors = []
    menu, widget, desc = MENU, WIDGET, DESCRIPTOR
    rodata = (0x008F9E40, read(0x008F9E40, 0xA0))
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    construct = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)
    x87 = {"fpcw": X87_DOUBLE}

    def floats(*values):
        return struct.pack(f"<{len(values)}f", *values)

    # 0x0040AE34: the menu's state-0 entry opens the choice list (three entries when a character is selected).
    choices, texts = 0x40230000, [0x41500000 + 0x10 * k for k in range(4)]
    for selected, created in ((1, choices), (0, choices), (2, choices), (1, 0)):
        stubs = [Stub(0x0040AE0C, regs=("ecx",), ret=selected), Stub(0x007354FC, args=3, ret=created),
                 Stub(0x00792FE8, args=2, ret=texts), Stub(0x00735C90, args=3, regs=("ecx",), pop=12),
                 Stub(0x00736138, args=1, regs=("ecx",), pop=4), Stub(0x00736458, regs=("ecx",))]
        vectors.append(scenario(read, 0x0040AE34, 201, [(menu, fill(0x40))], stubs, ecx=menu, selected=selected,
                                choices=created, texts=texts))

    # 0x0040AF00: the menu's state-0 step creates what is missing, fills the frame and summary windows, then state 1.
    windows, panels = 0x00A3AE00, 0x00A3B1A0
    slot_text, message, slots = 0x40240000, 0x40241000, 0x40250000
    memset_code = 0x41280000
    memset = [(memset_code, b"\x57\x8b\x7c\x24\x08\x8a\x44\x24\x0c\x8b\x4c\x24\x10\x89\xfa\xf3\xaa\x89\xd0\x5f\xc3"),
              (0x0086B688, b"\xe9" + struct.pack("<i", memset_code - (0x0086B688 + 5)))]
    name_short = "Ash".encode("utf-16-le") + bytes(2)
    name_long = "".join(chr(0x41 + k % 26) for k in range(70)).encode("utf-16-le")
    text_image = bytearray(fill(0x200, 0x66))
    text_image[0:len(name_short)] = name_short
    text_image[0x100:0x100 + len(name_long)] = name_long
    text_image[0x1F0:0x1F2] = bytes(2)
    no_data = ("No data".encode("utf-16-le") + bytes(2)).ljust(0x20, b"\x00")
    created_panel, created_summary, created_frame = 0x40260000, 0x40260100, 0x40260200
    children = [0x40270000, 0x40270100]

    def window_image(frame, summary):
        image = bytearray(fill(0x80, 0x33))
        struct.pack_into("<I", image, 0x0C, frame)
        struct.pack_into("<4I", image, 0x40, summary, 0x40250300, 0x40250310, 0x40250320)
        return bytes(image)

    def panel_image(panel):
        image = bytearray(fill(0x40, 0x44))
        struct.pack_into("<I", image, 0x04, panel)
        return bytes(image)

    found_cases = (
        [slots, slots + 0x10, 0, slots + 0x20, slots + 0x20, slots + 0x30, slots],
        [0, 0, 0, 0],
        [slots, slots, slots + 0x10, slots + 0x10, slots + 0x20, slots + 0x20, slots + 0x30, slots + 0x30],
        [0, slots + 0x10, slots + 0x30, 0, slots, slots],
    )
    for panel, summary, frame, found in ((0x40250400, 0x40250500, 0x40250600, found_cases[0]),
                                         (0, 0x40250500, 0x40250600, found_cases[1]),
                                         (0x40250400, 0, 0x40250600, found_cases[2]),
                                         (0x40250400, 0x40250500, 0, found_cases[3]),
                                         (0, 0, 0, found_cases[0])):
        widened = [slot_text, slot_text + 0x100, slot_text + 0x1F0]
        stubs = [Stub(0x00414D60, args=1, stores=[(panels + 4, created_panel)]),
                 Stub(0x0040E2F0, args=1, stores=[(windows + 0x40, created_summary)]),
                 Stub(0x0040D520, args=1, stores=[(windows + 0x0C, created_frame)]),
                 Stub(0x00414C94, args=1, regs=("ecx",), pop=4, deref=[(0, 8)]),
                 Stub(0x0040D3AC, args=1, regs=("ecx",), pop=4, deref=[(0, 0x2C)]),
                 Stub(0x006C4480, args=1, ret=found), Stub(0x007087DC, args=1, ret=widened),
                 Stub(0x00792FE8, args=2, ret=message), Stub(0x00857E29, args=2, fills=[(0, no_data)]),
                 Stub(0x0040E3F8, args=1, regs=("ecx",), pop=4, deref=[(0, 0x224)]),
                 Stub(0x004088B8, args=3, ret=children)]
        regions = [(menu, fill(0x40)), (windows, window_image(frame, summary)), (panels, panel_image(panel)),
                   (0x008F9C88, read(0x008F9C88, 0x28)), (slot_text, bytes(text_image)), (message, no_data),
                   (slots, fill(0x40, 0x77))]
        vectors.append(scenario(read, 0x0040AF00, 503, regions, stubs, ecx=menu, patches=memset, found=found,
                                widened=widened, message=message, children=children,
                                created=[created_panel, created_summary, created_frame]))

    # 0x0040B0F8 / 0x0040B114: release / register the "f512_multiplay" texture list held at 0xA3AD78.
    for held in (0, 0x009A30D4):
        vectors.append(scenario(read, 0x0040B0F8, 26, [(0x00A3AD78, dword(held))], [Stub(0x00829DE0, regs=("ecx",))]))
    vectors.append(scenario(read, 0x0040B114, 25, [(0x00A3AD78, dword(0x5A5A5A5A)), (0x008F9D00, read(0x008F9D00, 0x10))],
                            [Stub(0x0081A934, args=2, deref=[(0, 16)])]))

    # The icon panel (vtable 0xAF27B0, 0x1A8 bytes, single instance at 0xA3ADC4) and its cell table at 0xA3ADA0.
    cells = 0x00A3ADA0

    def cell_globals(held=0, textures=0x009A2D5C, caption=0x5A5A5A5A,
                     table=(122.0, 210.0, 162.0, 210.0, 202.0, 210.0, 190.0, 100.0)):
        return cells, floats(*table) + struct.pack("<4I", textures, held, 0x6B6B6B6B, caption)

    def descriptor(index=1, rect=(100.0, 200.0, 300.0, 260.0), alpha=0x10, step=0x20, frames=30, text=0x41700000):
        return desc, struct.pack("<I4fIIiI", index & 0xFFFFFFFF, *rect, alpha & 0xFFFFFFFF, step & 0xFFFFFFFF, frames, text)

    def panel(active=1, counter=-1, frames=30, revealed=0, step=0x20, alphas=(0,) * 8, rect=(100.0, 200.0, 300.0, 260.0),
              index=1):
        image = bytearray(fill(0x1C0))
        struct.pack_into("<8I", image, 0x11C, *[a & 0xFFFFFFFF for a in alphas])
        struct.pack_into("<iiI4f", image, 0x13C, counter, revealed, index & 0xFFFFFFFF, *rect)
        struct.pack_into("<IiII", image, 0x198, step & 0xFFFFFFFF, frames, 0x41700000, active)
        return widget, bytes(image)

    # 0x0040B65C: the cell table defaults; 0x0040B1B4: the descriptor defaults (returns it).
    vectors.append(scenario(read, 0x0040B65C, 81, [(cells, fill(0x30))]))
    vectors.append(scenario(read, 0x0040B1B4, 56, [(desc, fill(0x30))], ecx=desc))

    # 0x0040B154 / 0x0040B130: the destructor (clears 0xA3ADC4 when set) and its deleting form.
    for held in (widget, 0):
        vectors.append(scenario(read, 0x0040B154, 96, [panel(), cell_globals(held=held)], [base_dtor], ecx=widget))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040B130, 33, [panel(), cell_globals(held=widget)], [base_dtor, free], ecx=widget,
                                stack=[flags]))

    # 0x0040B378: the constructor; 0x0040B1EC creates the single instance from a descriptor.
    tag = (0x009A30F0, read(0x009A30F0, 4))
    for parent in (0x40270000, 0):
        vectors.append(scenario(read, 0x0040B378, 69, [panel(), cell_globals(), (0x00A3B1D4, dword(0x40280000)), tag],
                                [construct], ecx=widget, stack=[parent]))
    for held, allocated, entries in ((widget, widget, descriptor()), (0, widget, descriptor()), (0, 0, descriptor()),
                                     (0, widget, descriptor(index=3, rect=(-12.5, 0.25, 1e6, -3.0), alpha=0xFF, step=-1,
                                                            frames=-7)),
                                     (0, widget, descriptor(index=0, rect=(0.1, 0.2, 0.3, 0.7), alpha=0x1234, frames=0))):
        regions = [panel(), cell_globals(held=held), (0x00A3B1D4, dword(0x40280000)), tag, entries, rodata]
        vectors.append(scenario(read, 0x0040B1EC, 395, regions, [Stub(0x005CABA4, args=1, ret=allocated), construct],
                                stack=[0x40270000, desc], allocated=allocated, registers=x87))

    # 0x0040B3C0: reconfigure from a descriptor.
    for entries in (descriptor(), descriptor(index=2, rect=(5.5, -6.75, 640.0, 480.0), alpha=0xFFFFFFFF, step=3, frames=1),
                    descriptor(index=3), descriptor(index=4)):
        vectors.append(scenario(read, 0x0040B3C0, 219, [panel(counter=5, revealed=3), cell_globals(), entries, rodata],
                                ecx=widget, stack=[desc], registers=x87))

    # 0x0040B49C: the panel's step: fades the cells in and slides the boxes towards the rectangle.
    alphas_mix = (0, 0x10, 0xDF, 0xE0, 0xFE, 0xFF, 0x100, 0xFFFFFFFF)
    for active, counter, frames, revealed, step, alphas, rect in (
            (0, 3, 30, 0, 0x20, alphas_mix, (100.0, 200.0, 300.0, 260.0)),
            (1, -1, 30, 0, 0x20, alphas_mix, (100.0, 200.0, 300.0, 260.0)),
            (1, 2, 30, 0, 0x21, (0,) * 8, (100.0, 200.0, 300.0, 260.0)),
            (1, 5, 8, 2, 0xFFFFFFF0, alphas_mix, (-50.5, 12.25, 77.0, -3.5)),
            (1, 29, 30, 0, 1, alphas_mix, (100.0, 200.0, 300.0, 260.0)),
            (1, 29, 30, 7, 1, alphas_mix, (10.0, 20.0, 31.0, 47.0)),
            (1, 29, 30, 8, 1, alphas_mix, (10.0, 20.0, 31.0, 47.0)),
            (1, 30, 30, 3, 0x40, alphas_mix, (0.1, 0.2, 0.3, 0.4)),
            (1, 30, 30, 9, 0x40, alphas_mix, (640.0, 480.0, 0.0, 0.0)),
            (1, 30, 30, -2, 0x40, alphas_mix, (640.0, 480.0, 0.0, 0.0)),
            (1, 31, 30, 1, 0x40, alphas_mix, (1.0, 2.0, 3.0, 4.0)),
            (1, 3, 0, 0, 0x40, alphas_mix, (100.0, 200.0, 300.0, 260.0)),
            (7, 4, 12, 0, 5, alphas_mix, (123.456, 78.9, 456.123, 98.7))):
        vectors.append(scenario(read, 0x0040B49C, 321,
                                [panel(active, counter, frames, revealed, step, alphas, rect), rodata], ecx=widget,
                                registers=x87))

    # 0x0040B5E0: the panel's draw (the first cell sprite when the texture list is held, then the caption).
    sprite_stubs = [Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082BB30, regs=("ecx",)), Stub(0x0082BB60, regs=("ecx", "edx")),
                    Stub(0x0082B440, args=1, regs=("ecx",), pop=4, deref=[("ecx", 32)]), Stub(0x004AC444),
                    Stub(0x007AB534, args=3)]
    for mode, textures, origin in ((0, 0x009A2D5C, (1.0, 2.0)), (1, 0x009A2D5C, (100.5, 200.25)), (1, 0, (-32.0, 0.1)),
                                   (2, 0x009A2D5C, (1e7, -7.75))):
        image = bytearray(panel()[1])
        struct.pack_into("<8f", image, 0x1C, *origin, 3.0, 4.0, 0.5, 0.25, 0.75, 1.0)
        vectors.append(scenario(read, 0x0040B5E0, 122,
                                [(widget, bytes(image)), cell_globals(textures=textures), (0x00A16380, dword(mode)), rodata],
                                sprite_stubs, ecx=widget, registers=x87))

    # The caption pair (vtable 0xAF2810, 0x44 bytes, instance cleared at 0xA3ADCC).
    def caption(texts=(0x41700000, 0x41710000), last=(0x41700000, 0x41710000), alphas=(0, 0), points=(0.0, 0.0, 0.0, 0.0)):
        image = bytearray(fill(0x60))
        struct.pack_into("<2I2I4f2I", image, 0x1C, *texts, *last, *points, *[a & 0xFFFFFFFF for a in alphas])
        return widget, bytes(image)

    # 0x0040B6D4 / 0x0040B6B0: the destructor and its deleting form; 0x0040B72C the constructor.
    vectors.append(scenario(read, 0x0040B6D4, 87, [caption(), cell_globals(caption=widget)], [base_dtor], ecx=widget))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040B6B0, 33, [caption(), cell_globals(caption=widget)], [base_dtor, free], ecx=widget,
                                stack=[flags]))
    for parent in (0x40270000, 0):
        vectors.append(scenario(read, 0x0040B72C, 134, [caption(), (0x009A30F4, read(0x009A30F4, 4))],
                                [construct, Stub(0x004088B8, args=3, ret=0x40290000)], ecx=widget, stack=[parent]))

    # 0x0040B7B4: set the text of a line; a new text restarts its fade.
    for index, text in ((0, 0x41700000), (0, 0x41720000), (1, 0x41710000), (1, 0), (2, 0x41730000), (-1, 0x41740000)):
        vectors.append(scenario(read, 0x0040B7B4, 33, [caption(alphas=(0x80, 0x90))], ecx=widget,
                                stack=[index & 0xFFFFFFFF, text]))

    # 0x0040B7D8: the caption step (fade in by 25, centre by the text width); 0x0040B85C its draw.
    for alphas, widths in (((0, 0xE6), (0, 100)), ((0xE7, 0xFF), (640, 641)), ((0xFFFFFFF0, 0x100), (1000, 0x80000000)),
                           ((0x7F, 0xFFFFFFFF), (0xFFFFFFFF, 0x7FFFFFFF)), ((0xD9, 0xDA), (333, 1))):
        vectors.append(scenario(read, 0x0040B7D8, 132, [caption(alphas=alphas), rodata],
                                [Stub(0x007AC344, args=1, ret=list(widths))], ecx=widget, widths=list(widths),
                                registers=x87))
    for mode, alphas in ((0, (0x80, 0xFF)), (1, (0x80, 0xFF)), (1, (0, 0x1FF)), (3, (0xFFFFFFFF, 0x12345678))):
        vectors.append(scenario(read, 0x0040B85C, 84,
                                [caption(alphas=alphas, points=(1.5, 370.0, -2.25, 390.0)), (0x00A16380, dword(mode))],
                                [Stub(0x007AC12C, args=4)], ecx=widget))

    # The cursor effects (vtable 0xAF2870, four effect records at +0x1C..+0x28).
    camera = 0x00A48780
    effects = [0x40300000, 0x40300100, 0x40300200, 0x40300300]
    effect_region = (effects[0], fill(0x400, 0x21))

    def camera_region(values):
        return camera, floats(*values)

    def cursor(held=(0, 0, 0, 0), color=0, counter=0, frames=0, fields=None):
        image = bytearray(bytes((k * 5 + 1) & 0xFF for k in range(0x160)))
        struct.pack_into("<4I", image, 0x1C, *held)
        struct.pack_into("<3I", image, 0xBC, color & 0xFFFFFFFF, counter & 0xFFFFFFFF, frames & 0xFFFFFFFF)
        for offset, value in (fields or {}).items():
            struct.pack_into("<i", image, offset, value)
        return widget, bytes(image)

    # 0x0040B8B0: the deleting destructor (marks the held effects for release).
    for flags, held in ((0, effects), (1, (effects[0], 0, effects[2], 0)), (2, (0, 0, 0, 0)),
                        (3, (0, effects[1], 0, effects[3]))):
        vectors.append(scenario(read, 0x0040B8B0, 222, [cursor(held), effect_region], [base_dtor, free], ecx=widget,
                                stack=[flags]))

    # 0x0040B990: the constructor spawns the four effects around the camera.
    views = ((10.0, 20.0, 30.0, 0.5, -0.25, 1.0), (-123.5, 0.001, 4567.0, -0.7071, 0.7071, 0.0),
             (1e-3, -1e5, 2.5, 3.0, 0.125, -99.9))
    tag = (0x009A30FC, read(0x009A30FC, 4))
    for parent, values in zip((0x40270000, 0, 0x40270000), views):
        vectors.append(scenario(read, 0x0040B990, 480, [cursor(), camera_region(values), tag, rodata],
                                [construct, Stub(0x0050A664, args=5, ret=effects, deref=[(0, 12), (1, 12)])], ecx=widget,
                                stack=[parent], effects=effects, registers=x87))

    # 0x0040BB70: the step: the pad cycles the colour, the stick turns the effects, the counter runs to 12.
    sticks = 0x00AAE8B0
    masks = (0x00A0F674, read(0x00A0F674, 0x28))
    speed = (0x009A30F8, read(0x009A30F8, 4))
    fields = {0x5C: 1000, 0x64: -2000, 0x68: 3, 0x70: 77, 0x74: -5, 0x7C: 0x7FFFFFF0, 0x80: 9, 0x88: -9,
              0x8C: 11, 0x94: 12, 0x98: 13, 0xA0: 14, 0xA4: 15, 0xAC: 16, 0xB0: 0x40, 0xB8: -0x41}
    for pressed, color, counter, stick, held in (
            (0, 0, 0, (0, 0), effects), (1, 4, 3, (0, 0), effects), (1, 5, 11, (100, 0), effects),
            (2, 0xFFFFFFFF, 12, (0, -100), (effects[0], 0, 0, effects[3])), (0, 3, 13, (32767, -32768), effects),
            (0, 1, 0xFFFFFFFF, (-1, 1), (0, 0, 0, 0)), (0, 2, 5, (-50, 77), effects), (0, 5, 6, (-32768, 32767), effects),
            (0, 0, 7, (450, -900), effects), (0, 7, 8, (1234, 0), effects), (1, 6, 0, (0, 9), (0, effects[1], 0, 0)),
            (0, 0, 0, (25, 50), effects)):
        stubs = [Stub(0x0040E210, args=1, ret=pressed), Stub(0x00508DD0, args=1, regs=("ecx",), pop=4, deref=[(0, 12)]),
                 Stub(0x00508EE4, args=1, regs=("ecx",), pop=4)]
        vectors.append(scenario(read, 0x0040BB70, 758,
                                [cursor(held, color, counter, 0x55, fields), (sticks, struct.pack("<2h", *stick)), masks,
                                 speed, rodata, effect_region],
                                stubs, ecx=widget, pressed=pressed, registers=x87))

    # The burst effects (vtable 0xAF28D0, five effect records at +0x20..+0x30).
    def burst():
        image = bytearray(fill(0x60))
        struct.pack_into("<5I", image, 0x20, *effects, 0x40300380)
        return widget, bytes(image)

    # 0x0040BE68: the deleting destructor (marks all five effects for release).
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040BE68, 213, [burst(), effect_region], [base_dtor, free], ecx=widget,
                                stack=[flags]))

    # 0x0040BF40: the constructor spawns the five effects in front of the camera.
    vector = (0x40400000, floats(7.0, 8.0, 9.0))
    tables = [(0x009A3100, read(0x009A3100, 0x40))]
    for parent, values, spawned in ((0x40270000, views[0], effects + [0x40300380]),
                                    (0, views[1], [0, effects[1], 0, effects[3], 0]),
                                    (0x40270000, views[2], effects + [0x40300380])):
        vectors.append(scenario(read, 0x0040BF40, 249, [burst(), vector, camera_region(values)] + tables + [rodata],
                                [construct, Stub(0x0050A3A0, args=4, ret=spawned, deref=[(0, 12), (1, 12)])], ecx=widget,
                                stack=[parent, vector[0]], effects=spawned, registers=x87))
    write("0040AE34_family.json", vectors)


# Batch L12: the effect sweep, frame windows (vtable 0xAF2AE0), shared screen state 8 (vtable 0xAF2BA0) and the slot list
# (vtable 0xAF2C38) with its entries (vtable 0xAF2C48) at 0x0040D234..0x0040E004.

def slot_list_vectors(read):
    """Batch L12: 0x0040D234..0x0040E004, the effect sweep, frame windows, choice screen and slot list."""
    vectors = []
    obj, parent, record, menu, label = 0x40200000, 0x40260000, 0x40250000, 0x40270000, 0x40280000
    second = 0x40210000
    globals_base = 0x00A3AE0C
    base_dtor, free = Stub(0x008171E8, regs=("ecx",)), Stub(0x005C2F74, args=1)
    construct = Stub(0x008193CC, args=1, regs=("ecx",), pop=4)
    fpu = {"fpcw": X87_DOUBLE}

    def image(size, seed=0xEE, **cells):
        data = bytearray(fill(size, seed))
        for offset, value in cells.items():
            struct.pack_into("<I", data, int(offset[1:], 16), value & 0xFFFFFFFF)
        return bytes(data)

    def globals_image(**cells):
        data = bytearray(fill(0x24, 0x5A))
        for address, value in cells.items():
            struct.pack_into("<I", data, int(address[1:], 16) - globals_base, value & 0xFFFFFFFF)
        return globals_base, bytes(data)

    def floats(data, offset, *values):
        for k, value in enumerate(values):
            if isinstance(value, int):
                struct.pack_into("<I", data, offset + 4 * k, value)
            else:
                struct.pack_into("<f", data, offset + 4 * k, value)

    def picked(stores, ident):
        return [(address, value) for i, address, value in stores if i == ident]

    constants = [(0x008FA1A4, read(0x008FA1A4, 4)), (0x008FA1EC, read(0x008FA1EC, 0x10)),
                 (0x008FA244, read(0x008FA244, 0x24))]

    # 0x0040D234: the effect sweep step (kind +0x220, timer +0x224, effects +0x20, positions +0xA0).
    effects = [0x40400000 + 0x100 * k for k in range(32)]
    sweep_cases = [
        # kind, timer, count, null slots, stores
        (1, 5, 3, (), ()),
        (0, 240, 3, (), ()),
        (0, 239, 14, (3,), ()),
        (0, 0, 3, (), ()),
        (0, 19, 3, (), ()),
        (0, 20, 3, (1,), ()),
        (0, 59, 4, (), ()),
        (0, 79, 5, (2, 4), ()),
        (0, 100, 0, (), ()),
        (0, 100, -1, (), ()),
        (0, 0x7FFFFFFF, 2, (), ()),
        (0, -5, 2, (), ()),
        (0, 30, 3, (), [(0x00508DB8, obj + 0x1C, 1)]),
        (0, 30, 3, (), [(0x00509580, obj + 0x20, 0x40500000)]),
        (0, 0x7FFFFFFE, 32, (0, 31), ()),
    ]
    for kind, timer, count, nulls, stores in sweep_cases:
        data = bytearray(image(0x228, x220=kind, x224=timer, x1C=count))
        for k in range(32):
            struct.pack_into("<I", data, 0x20 + 4 * k, 0 if k in nulls else effects[k])
            floats(data, 0xA0 + 12 * k, k * 1.25 - 3.0, 0.5 * k, -7.0 + k)
        stubs = [Stub(0x00509580, regs=("ecx",), stores=picked(stores, 0x00509580)), Stub(0x00508F48, regs=("ecx",)),
                 Stub(0x00508DB8, args=1, regs=("ecx",), pop=4, deref=[(0, 12)], stores=picked(stores, 0x00508DB8))]
        vectors.append(scenario(read, 0x0040D234, 260, [(obj, bytes(data)), constants[0]], stubs, registers=dict(fpu, ecx=obj),
                                stores=[list(s) for s in stores]))

    # 0x0040D338: the frame windows' deleting destructor (clears both holding globals).
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040D338, 114, [(obj, fill(0x170)), globals_image(xA3AE0C=obj, xA3AE10=second)],
                                [base_dtor, free], ecx=obj, stack=[flags]))

    # 0x0040D3AC: add a frame record (thiscall, record pointer).
    for count, flags in ((0, 0), (3, 0xFFFFFFFC), (6, 2), (7, 0), (9, 1)):
        source = bytearray(bytes((k * 11 + 5) & 0xFF for k in range(0x2C)))
        struct.pack_into("<I", source, 0x28, flags)
        vectors.append(scenario(read, 0x0040D3AC, 370, [(obj, image(0x170, x150=count)), (record, bytes(source))], ecx=obj,
                                stack=[record]))

    # 0x0040D520: create the two frame windows under the parent.
    tag = (0x009A3150, read(0x009A3150, 4))
    for first, held_second, allocated in ((0, 0, (obj, second)), (0x40600000, 0, (obj, second)), (0, 0x40600000, (obj, second)),
                                          (0, 0, (0, second)), (0, 0, (0, 0)), (0, 0, (obj, 0))):
        regions = [(obj, fill(0x170)), (second, fill(0x170, 0x11)), globals_image(xA3AE0C=first, xA3AE10=held_second), tag]
        vectors.append(scenario(read, 0x0040D520, 316, regions, [Stub(0x005CABA4, args=1, ret=list(allocated)), construct],
                                stack=[parent], allocated=list(allocated)))

    # 0x0040D65C: the frame windows' step (fade in, slide, snap at step 14).
    def frame_record(data, slot, start, target, current, alpha, flags, age):
        base = 0x1C + 0x2C * slot
        floats(data, base, start[0], start[1], target[0], target[1], current[0], current[1], 180.0, 38.0)
        struct.pack_into("<I", data, base + 0x20, 0x0036BC88)
        floats(data, base + 0x24, alpha)
        struct.pack_into("<I", data, base + 0x28, flags)
        struct.pack_into("<I", data, 0x154 + 4 * slot, age & 0xFFFFFFFF)

    step_sets = [
        [((10.0, 20.0), (130.0, 181.0), (10.0, 20.0), 0.0, 3, 0), ((0.0, 0.0), (1.0, 1.0), (5.0, 5.0), 0.5, 0, 3),
         ((-30.0, 7.5), (210.0, -11.25), (40.0, 2.0), 0.97, 3, 13), ((1.0, 2.0), (3.0, 4.0), (9.0, 9.0), 0.2, 3, 14),
         ((100.0, 100.0), (25.0, 400.0), (50.0, 50.0), 0.95, 1, 5), ((7.0, 8.0), (9.0, 10.0), (11.0, 12.0), 1.0, 0xFFFFFFFF, 20),
         ((0.1, 0.2), (0.3, 0.4), (0.5, 0.6), 0x7FC00000, 3, -1)],
        [((33.0, 44.0), (55.0, 66.0), (77.0, 88.0), -0.5, 2, 0), ((1e6, -1e6), (-1e6, 1e6), (0.0, 0.0), 2.0, 0xFFFFFFFD, 1),
         ((3.0, 3.0), (3.0, 3.0), (3.0, 3.0), 0.05, 0x80000003, 0x7FFFFFFF), ((0.0, 0.0), (0.0, 0.0), (0.0, 0.0), 0.0, 0, 0),
         ((16.0, 32.0), (176.0, 272.0), (16.0, 32.0), 0.6, 3, 7), ((-1.0, -2.0), (-3.0, -4.0), (-5.0, -6.0), 0.9, 2, 14),
         ((12.5, 25.0), (37.5, 50.0), (62.5, 75.0), 0.999, 1, 13)],
    ]
    for records in step_sets:
        data = bytearray(image(0x170, x150=7))
        for slot, (start, target, current, alpha, flags, age) in enumerate(records):
            frame_record(data, slot, start, target, current, alpha, flags, age)
        vectors.append(scenario(read, 0x0040D65C, 156, [(obj, bytes(data))] + constants[1:2], registers=dict(fpu, ecx=obj)))

    # 0x0040D6F8: the frame windows' draw step.
    quad_deref = [((0, None, 8), 8), ((0, 0), 32), ((0, 4), 16)]
    draw_cases = [
        # scene mode, count, shown flags, alphas, stores
        (0, 3, (1, 1, 1), (0.5, 0.5, 0.5), ()),
        (1, 0, (1, 1, 1), (0.5, 0.5, 0.5), ()),
        (1, 3, (1, 0, 3), (0.0, 0.5, 1.0), ()),
        (1, 7, (1, 3, 1, 0xFFFFFFFF, 1, 1, 1), (2.0, 2.2, -0.5, 0.25, 0.999, 1e-3, 0x7FC00000), ()),
        (1, 5, (1, 1, 1, 1, 1), (0.1, 0.2, 0.3, 0.4, 0.5), [(0x0082B5D8, obj + 0x150, 2)]),
    ]
    for mode, count, shown, alphas, stores in draw_cases:
        data = bytearray(image(0x170, x150=count))
        for slot in range(7):
            base = 0x1C + 0x2C * slot
            floats(data, base, 1.0, 2.0, 3.0, 4.0, 20.0 * slot - 15.5, 33.25 + slot, 180.0 + slot, 38.0 - slot)
            struct.pack_into("<I", data, base + 0x20, (0x0036BC88, 0x12345678, 0xFF000000, 0)[slot % 4])
            floats(data, base + 0x24, alphas[slot] if slot < len(alphas) else 0.75)
            struct.pack_into("<I", data, base + 0x28, shown[slot] if slot < len(shown) else 1)
        stubs = [Stub(0x0082ACFC, args=2), Stub(0x0082B5D8, args=4, deref=quad_deref, stores=picked(stores, 0x0082B5D8))]
        vectors.append(scenario(read, 0x0040D6F8, 376, [(obj, bytes(data)), (0x00A16380, dword(mode))] + constants[1:2], stubs,
                                registers=dict(fpu, ecx=obj), stores=[list(s) for s in stores]))

    # 0x0040D894 / 0x0040D870: shared screen state 8's destructor (clears 0xA3AE18) and deleting form.
    vectors.append(scenario(read, 0x0040D894, 87, [(obj, fill(0x24)), globals_image(xA3AE18=obj)], [base_dtor], ecx=obj))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040D870, 33, [(obj, fill(0x24)), globals_image(xA3AE18=obj)], [base_dtor, free],
                                ecx=obj, stack=[flags]))

    # 0x0040D8EC: shared screen state 8's constructor (ten allocations, three menu items, the caption texts).
    children = [0x40300000 + 0x400 * k for k in range(10)]
    texts = [0x41500000, 0x41500100]
    for owner, allocated in ((parent, children), (0, [0] * 10), (parent, [c if k % 2 else 0 for k, c in enumerate(children)]),
                             (parent, [0 if k % 2 else c for k, c in enumerate(children)])):
        stubs = [construct, Stub(0x007A6198, args=1), Stub(0x005CABA4, args=1, ret=allocated),
                 Stub(0x004010B0, args=1, regs=("ecx",), pop=4), Stub(0x004012CC, args=1, regs=("ecx",), pop=4),
                 Stub(0x00410934, args=1, regs=("ecx",), pop=4), Stub(0x00415154, args=2, regs=("ecx",), pop=8),
                 Stub(0x0041571C, args=1, regs=("ecx",), pop=4), Stub(0x00412F2C, args=3, regs=("ecx",), pop=12),
                 Stub(0x00412354, args=4, regs=("ecx",), pop=16), Stub(0x00412094, args=1, regs=("ecx",), pop=4),
                 Stub(0x0040B72C, args=1, regs=("ecx",), pop=4), Stub(0x00792FE8, args=2, ret=texts),
                 Stub(0x0040B7B4, args=2, regs=("ecx",), pop=8), Stub(0x004088B8, args=3, ret=0x40700000)]
        regions = [(obj, fill(0x24)), globals_image(xA3AE1C=7), (0x009A3178, read(0x009A3178, 4))]
        vectors.append(scenario(read, 0x0040D8EC, 810, regions, stubs, ecx=obj, stack=[owner], allocated=allocated,
                                texts=texts))

    # 0x0040DC18: shared screen state 8's step (cancel, caption follows the selection, decided entries 0..2).
    step_cases = [
        # cancel pressed, selection, shown, decided, stores
        (1, 0, 0, 1, ()),
        (0, 0, 0, 0, ()),
        (0, 0, 0, 1, ()),
        (0, 1, 0, 1, ()),
        (0, 2, 2, 1, ()),
        (0, 3, 1, 1, ()),
        (0, 1, 1, 2, ()),
        (0, 1, 0, 1, [(0x0040B7B4, menu + 0x44, 2)]),
        (0, -1, 0, 1, ()),
        (0, 2, 0, 0, ()),
    ]
    for pressed, selection, shown, decided, stores in step_cases:
        regions = [(obj, image(0x24, x1C=menu, x20=label)), (menu, image(0x50, 0x44, x44=selection, x4C=decided)),
                   globals_image(xA3AE1C=shown), (0x00A0F678, dword(0x00000400))]
        stubs = [Stub(0x0081E1F4), Stub(0x0040E220, args=1, ret=pressed), Stub(0x00814298, args=4), Stub(0x007A60DC, args=1),
                 Stub(0x00792FE8, args=2, ret=0x41500200),
                 Stub(0x0040B7B4, args=2, regs=("ecx",), pop=8, stores=picked(stores, 0x0040B7B4)),
                 Stub(0x008215A0), Stub(0x0081E1D4), Stub(0x00821560)]
        vectors.append(scenario(read, 0x0040DC18, 151, regions, stubs, ecx=obj, pressed=pressed, text=0x41500200,
                                stores=[list(s) for s in stores]))

    # 0x0040DCD4 / 0x0040DCB0: the slot list entry's destructor and deleting form.
    vectors.append(scenario(read, 0x0040DCD4, 77, [(obj, fill(0x6C))], [base_dtor], ecx=obj))
    for flags in (0, 1, 2, 3):
        vectors.append(scenario(read, 0x0040DCB0, 33, [(obj, fill(0x6C))], [base_dtor, free], ecx=obj, stack=[flags]))

    # 0x0040DD24: the slot list's deleting destructor (releases the entries, clears the globals for the layout).
    entries = 0x40300000
    table = (0x008FA268, read(0x008FA268, 0x18))
    for layout, held, flags in ((0, (1, 1, 1, 1), 1), (1, (1, 0, 1, 0, 1, 1), 0), (4, (1,), 3), (5, (1, 1), 1), (2, (0, 0, 0), 2),
                                (3, (1, 1, 1), 0)):
        data = bytearray(image(0x38, x1C=layout))
        children_data = bytearray(fill(0x600, 0x33))
        for k in range(6):
            struct.pack_into("<I", data, 0x20 + 4 * k, entries + 0x100 * k if k < len(held) and held[k] else 0)
            struct.pack_into("<H", children_data, 0x100 * k + 8, (0x0000, 0x8000, 0xFFFE, 0x1234, 0x0001, 0x7FFF)[k])
        regions = [(obj, bytes(data)), (entries, bytes(children_data)),
                   globals_image(xA3AE24=obj, xA3AE28=obj, xA3AE2C=0x40800000), table]
        vectors.append(scenario(read, 0x0040DD24, 221, regions, [base_dtor, free], ecx=obj, stack=[flags]))

    # 0x0040DE04: the slot list entry's constructor.
    entry_tag = (0x009A3198, read(0x009A3198, 4))
    for owner in (parent, 0):
        vectors.append(scenario(read, 0x0040DE04, 108, [(obj, fill(0x6C)), entry_tag], [construct], ecx=obj, stack=[owner]))

    # 0x0040DE70: the slot list entry's step through the state table at 0x9A317C (states 1 and 3 run the ported handlers).
    steps_table = (0x009A317C, read(0x009A317C, 0x18))

    def entry_image(state, previous, age, current=(10.0, 20.0), start=(0.0, 0.0), target=(150.0, 300.0), alpha=0.25, shown=1):
        data = bytearray(image(0x6C, x1C=state, x20=previous, x24=age, x44=shown))
        floats(data, 0x28, current[0], current[1], start[0], start[1], target[0], target[1], alpha)
        floats(data, 0x48, 1.0, 2.0, 3.0, 4.0, 0.59375, 0.703125, 0.7421875, 0.25, 0.125)
        return bytes(data)

    for state, previous, age, stores in ((0, 5, 0, [(0x0040E1B0, obj + 0x1C, 1)]), (0, 0, 3, ()), (1, 1, 3, ()), (1, 1, 14, ()),
                                         (1, 2, 9, ()), (2, 2, 7, ()), (3, 3, 0, ()), (3, 1, 2, ()), (4, 4, 0x7FFFFFFF, ()),
                                         (5, 4, 1, ()), (2, 2, 0xFFFFFFFF, [(0x0061CDB0, obj + 0x1C, 3)])):
        alpha = 0.03 if state == 3 and previous == 3 else 0.6
        stubs = [Stub(0x0040E1B0, regs=("ecx",), stores=picked(stores, 0x0040E1B0)),
                 Stub(0x0061CDB0, regs=("ecx",), stores=picked(stores, 0x0061CDB0))]
        vectors.append(scenario(read, 0x0040DE70, 41, [(obj, entry_image(state, previous, age, alpha=alpha)), steps_table]
                                + constants[2:], stubs, registers=dict(fpu, ecx=obj), stores=[list(s) for s in stores]))

    # 0x0040DE9C: the slot list entry's draw step.
    draw_stubs = [Stub(0x0082BB30, regs=("ecx",)), Stub(0x00829CC8, regs=("ecx",)), Stub(0x0082BB60, regs=("ecx", "edx")),
                  Stub(0x0082B440, args=1, regs=("ecx",), pop=4, deref=[("ecx", 32)]), Stub(0x004AC444)]
    for shown, mode, alpha in ((0, 1, 0.5), (1, 0, 0.5), (1, 1, 0.0), (1, 1, 0.5), (1, 1, 1.0), (1, 1, 1.01), (1, 1, -0.25),
                               (0xFFFFFFFF, 7, 0.3333)):
        data = bytearray(entry_image(1, 1, 0, shown=shown))
        floats(data, 0x68, alpha)
        regions = [(obj, bytes(data)), (0x00A16380, dword(mode)), globals_image(xA3AE2C=0x40800000)] + constants[2:]
        vectors.append(scenario(read, 0x0040DE9C, 134, regions, draw_stubs, registers=dict(fpu, ecx=obj)))

    # 0x0040DF24: state 1, the slide and fade-in.
    slide_cases = [
        # age, current, start, target, alpha
        (0, (10.0, 20.0), (10.0, 20.0), (160.0, 320.0), 0.0),
        (13, (140.0, 300.0), (10.0, 20.0), (160.0, 320.0), 0.9),
        (14, (140.0, 300.0), (10.0, 20.0), (160.0, 320.0), 0.9),
        (100, (1.0, 1.0), (2.0, 2.0), (-77.75, 12.125), 0.1),
        (-1, (0.1, -0.2), (0.3, 0.7), (-1.9, 2.3), 0.95),
        (5, (1e5, -1e5), (3.0, 1.0), (7.0, 1e-3), 0.9333333),
        (7, (0.0, 0.0), (0.0, 0.0), (0.0, 0.0), 0x7FC00000),
        (2, (25.5, 26.5), (100.0, 200.0), (50.0, 75.0), 2.0),
    ]
    for age, current, start, target, alpha in slide_cases:
        vectors.append(scenario(read, 0x0040DF24, 168, [(obj, entry_image(1, 1, age, current, start, target, alpha))]
                                + constants[2:], registers=dict(fpu, ecx=obj)))

    # 0x0040DFCC: state 3, the fade-out.
    for alpha in (1.0, 0.5, 0.07, 0x3D888889, 0.05, 0.0, -1.0, 0x7FC00000):
        vectors.append(scenario(read, 0x0040DFCC, 56, [(obj, entry_image(3, 3, 4, alpha=alpha))] + constants[2:],
                                registers=dict(fpu, ecx=obj)))

    # 0x0040E004: create the slot list for a layout (one entry per row).
    list_cases = [
        # held list, layout, allocations, stores
        (0x40600000, 0, (obj,), ()),
        (0, 0, (0,), ()),
        (0, 0, [obj] + [entries + 0x100 * k for k in range(4)], [(0x0040E1F8, 0x00A3AE2C, 0x40800000)]),
        (0, 1, [obj] + [entries + 0x100 * k if k % 3 else 0 for k in range(6)], ()),
        (0, 4, [obj, entries], ()),
        (0, 5, [obj], ()),
        (0, 3, [obj, 0, 0, 0], ()),
    ]
    for held, layout, allocated, stores in list_cases:
        regions = [(obj, fill(0x38)), (entries, fill(0x600, 0x33)), globals_image(xA3AE24=held), entry_tag, table]
        stubs = [Stub(0x005CABA4, args=1, ret=list(allocated)), construct, Stub(0x0040E1F8, stores=picked(stores, 0x0040E1F8))]
        vectors.append(scenario(read, 0x0040E004, 321, regions, stubs, stack=[parent, layout], allocated=list(allocated),
                                stores=[list(s) for s in stores]))
    write("0040D234_family.json", vectors)


def main(read=None):
    """Write every low-range fixture."""
    read = read or image_reader()
    ad_screen_vectors(read)
    slot_window_vectors(read)
    start_game_screen_vectors(read)
    start_game_vectors(read)
    character_figure_vectors(read)
    save_check_vectors(read)
    ending_credits_vectors(read)
    ending_vectors(read)
    ad_draw_line_vectors(read)
    screen_decoration_vectors(read)
    screen_widget_vectors(read)
    slot_list_vectors(read)


if __name__ == "__main__":
    main()
