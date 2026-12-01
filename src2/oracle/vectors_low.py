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


def main(read=None):
    """Write every low-range fixture."""
    read = read or image_reader()
    ad_screen_vectors(read)


if __name__ == "__main__":
    main()
