"""Generate golden vectors by running the original machine code in Unicorn."""

import ctypes
import json
import math
import random
import struct
from pathlib import Path

from unicorn import UC_ARCH_X86, UC_MODE_32, Uc, UcError
from unicorn import UC_HOOK_MEM_FETCH_UNMAPPED, UC_HOOK_MEM_READ_UNMAPPED, UC_HOOK_MEM_WRITE_UNMAPPED, UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_EAX, UC_X86_REG_EBX, UC_X86_REG_ECX, UC_X86_REG_EDX
from unicorn.x86_const import UC_X86_REG_EBP, UC_X86_REG_EDI, UC_X86_REG_EIP, UC_X86_REG_ESI, UC_X86_REG_ESP
from unicorn.x86_const import UC_X86_REG_FPCW, UC_X86_REG_ST0, UC_X86_REG_XMM0, UC_X86_REG_FS_BASE
from unicorn.x86_const import UC_X86_REG_DS, UC_X86_REG_ES, UC_X86_REG_SS, UC_X86_REG_FS, UC_X86_REG_GDTR

ROOT = Path(__file__).resolve().parents[2]
IMAGE = ROOT / "src" / "image.bin"
FIXTURES = ROOT / "src2" / "PsoBB.Tests" / "Golden"
STACK = 0x30000000
PIECES = []


def image_reader():
    """Return a reader for virtual addresses backed by the generated data image."""
    global PIECES
    data = IMAGE.read_bytes()
    count = struct.unpack_from("<I", data)[0]
    pieces = [struct.unpack_from("<III", data, 4 + 12 * index) for index in range(count)]
    PIECES = pieces

    def read(address, size):
        for base, length, offset in pieces:
            if base <= address and address + size <= base + length:
                start = offset + address - base
                return data[start : start + size]
        raise ValueError(f"address {address:08x} is not in the data image")

    return read


def read_extended(raw):
    """Decode a ten-byte x87 extended value into a Python float."""
    bits = int.from_bytes(raw[:10], "little")
    sign = bits >> 79
    exponent = (bits >> 64) & 0x7FFF
    mantissa = bits & 0xFFFFFFFFFFFFFFFF
    if exponent == 0:
        if mantissa == 0:
            return -0.0 if sign else 0.0
        value = math.ldexp(mantissa, -16382 - 63)
    elif exponent == 0x7FFF:
        if mantissa & 0x7FFFFFFFFFFFFFFF:
            return math.nan
        return -math.inf if sign else math.inf
    else:
        value = math.ldexp(mantissa, exponent - 16383 - 63)
    return -value if sign else value


def extension_read(machine, register):
    """Read an x87 register as its ten-byte extended value."""
    buffer = ctypes.create_string_buffer(16)
    status = machine._do_reg_read(register, buffer)
    if status != 0:
        raise UcError(status, register)
    return buffer.raw[:10]


def extension_write(machine, register, raw):
    """Write a ten-byte x87 extended value into a register."""
    buffer = ctypes.create_string_buffer(raw + bytes(6))
    status = machine._do_reg_write(register, buffer)
    if status != 0:
        raise UcError(status, register)


def float32(value):
    """Round a value to single precision through its stored bytes."""
    return struct.unpack("<f", struct.pack("<f", value))[0]


def float_bits(value):
    """Return the 32-bit pattern of a single-precision value."""
    return struct.unpack("<I", struct.pack("<f", value))[0]


def double_hex(value):
    """Return the 64-bit pattern of a double as sixteen hexadecimal digits."""
    return struct.pack(">d", value).hex()


def extended_from_double(value):
    """Encode a Python float as a ten-byte x87 extended value."""
    bits = struct.unpack("<Q", struct.pack("<d", value))[0]
    sign = bits >> 63
    exponent = (bits >> 52) & 0x7FF
    fraction = bits & 0xFFFFFFFFFFFFF
    if exponent == 0:
        mantissa = fraction << 11
        encoded = 0
    elif exponent == 0x7FF:
        mantissa = (1 << 63) | (fraction << 11)
        encoded = 0x7FFF
    else:
        mantissa = (1 << 63) | (fraction << 11)
        encoded = exponent - 1023 + 16383
    return mantissa.to_bytes(8, "little") + ((sign << 15) | encoded).to_bytes(2, "little")


def execute(read, pieces, address, size, stack=(), registers=None, memory=(), capture=(), fs_base=None, code_hook=None):
    """Run one function with stack and memory inputs and return the machine."""
    machine = Uc(UC_ARCH_X86, UC_MODE_32)
    mapped = set()

    def map_page(target):
        base = target & ~0xFFF
        if base not in mapped:
            machine.mem_map(base, 0x1000)
            mapped.add(base)

    def map_range(start, length):
        first = start & ~0xFFF
        last = (start + length + 0xFFF) & ~0xFFF
        for target in range(first, last, 0x1000):
            if target in mapped:
                continue
            map_page(target)
            try:
                machine.mem_write(target, read(target, 0x1000))
            except ValueError:
                pass

    def map_fault(machine, access, target, size, value, context):
        page = target & ~0xFFF
        try:
            data = read(page, 0x1000)
        except ValueError:
            eip = machine.reg_read(UC_X86_REG_EIP)
            try:
                code = bytes(machine.mem_read(eip, 10)).hex()
            except UcError:
                code = "unreadable"
            print("FAULT-MISS", hex(target), "eip", hex(eip), "code", code, "ecx", hex(machine.reg_read(UC_X86_REG_ECX)))
            return False
        map_page(page)
        machine.mem_write(page, data)
        return True

    machine.hook_add(UC_HOOK_MEM_FETCH_UNMAPPED | UC_HOOK_MEM_READ_UNMAPPED | UC_HOOK_MEM_WRITE_UNMAPPED, map_fault)
    if code_hook is not None:
        machine.hook_add(UC_HOOK_CODE, code_hook)
    map_range(address, size)
    machine.mem_write(address, read(address, size))
    map_range(STACK - 0x10000, 0x10000)
    esp = STACK - 0x40
    machine.mem_write(esp, struct.pack("<I", 0xFFFFFFFF))
    for index, value in enumerate(stack):
        machine.mem_write(esp + 4 + 4 * index, struct.pack("<I", value & 0xFFFFFFFF))
    for target, data in memory:
        map_range(target, len(data))
        machine.mem_write(target, data)
    for target, length in capture:
        map_range(target, length)
    for name, register in (("eax", UC_X86_REG_EAX), ("ebx", UC_X86_REG_EBX), ("ecx", UC_X86_REG_ECX),
                           ("edx", UC_X86_REG_EDX), ("ebp", UC_X86_REG_EBP), ("esi", UC_X86_REG_ESI), ("edi", UC_X86_REG_EDI)):
        machine.reg_write(register, (registers or {}).get(name, 0))
    machine.reg_write(UC_X86_REG_ESP, esp)
    if fs_base is not None:
        flat = bytes([0xFF, 0xFF, 0, 0, 0, 0x93, 0xCF, 0])
        fs_descriptor = bytes([0xFF, 0x0F, fs_base & 0xFF, (fs_base >> 8) & 0xFF, (fs_base >> 16) & 0xFF, 0x93, 0x4F, (fs_base >> 24) & 0xFF])
        gdt_base = fs_base + 0x100
        for index, entry in ((2, flat), (3, flat), (4, flat), (10, fs_descriptor)):
            machine.mem_write(gdt_base + index * 8, entry)
        machine.reg_write(UC_X86_REG_GDTR, (0, gdt_base, 0x1FFF, 0))
        for segment, selector in ((UC_X86_REG_DS, 0x10), (UC_X86_REG_ES, 0x18), (UC_X86_REG_SS, 0x20), (UC_X86_REG_FS, 0x50)):
            machine.reg_write(segment, selector)
    extended = (registers or {}).get("st0")
    if extended is not None:
        extension_write(machine, UC_X86_REG_ST0, extended)
    fpcw = (registers or {}).get("fpcw")
    if fpcw is not None:
        machine.reg_write(UC_X86_REG_FPCW, fpcw)
    try:
        machine.emu_start(address, 0xFFFFFFFF, count=1000000)
    except UcError:
        if machine.reg_read(UC_X86_REG_EIP) != 0xFFFFFFFF:
            raise
    captured = {}
    for target, length in capture:
        captured[target] = machine.mem_read(target, length)
    return machine, captured


def run(read, address, size, stack=(), registers=None, memory=(), capture=(), fs_base=None, code_hook=None):
    """Run one function with stack and memory inputs and return eax, edx and captured memory."""
    machine, captured = execute(read, PIECES, address, size, stack, registers, memory, capture, fs_base, code_hook)
    eax = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    edx = machine.reg_read(UC_X86_REG_EDX) & 0xFFFFFFFF
    return eax, edx, captured


def run_extended(read, address, size, stack=(), registers=None, memory=(), capture=(), fs_base=None):
    """Run one function and return its x87 result, eax, edx and captured memory."""
    machine, captured = execute(read, PIECES, address, size, stack, registers, memory, capture, fs_base)
    eax = machine.reg_read(UC_X86_REG_EAX) & 0xFFFFFFFF
    edx = machine.reg_read(UC_X86_REG_EDX) & 0xFFFFFFFF
    value = read_extended(extension_read(machine, UC_X86_REG_ST0))
    return value, eax, edx, captured


def write(name, vectors):
    """Write one compressed-friendly JSON fixture."""
    FIXTURES.mkdir(parents=True, exist_ok=True)
    target = FIXTURES / name
    target.write_text(json.dumps(vectors, indent="\t") + "\n", encoding="utf-8")
    print(f"wrote {target} ({len(vectors)} vectors)")


def below_page_vectors(read):
    """0x0051F8D8: value < 0x1000."""
    values = [0x0000, 0x0001, 0x0002, 0x0FFE, 0x0FFF, 0x1000, 0x1001, 0x1FFF, 0x7FFF, 0x8000, 0xFFFE, 0xFFFF]
    generator = random.Random(0x51F8D8)
    values += [generator.randrange(0x10000) for _ in range(52)]
    vectors = []
    for value in values:
        eax, _, _ = run(read, 0x0051F8D8, 15, [value])
        vectors.append({"value": value, "result": eax})
    write("0051F8D8.json", vectors)


def multiply_add_vectors(read):
    """0x007A9608: addend + factor * signed16 multiplier."""
    generator = random.Random(0x7A9608)
    vectors = []
    cases = [(0, 0, 0), (1, 1, 1), (-1, 1, 1), (0, -1, 1), (7, 3, -2), (0x7FFFFFFF, 1, 1), (-0x80000000, 1, -1)]
    cases += [(generator.randrange(-0x80000000, 0x80000000), generator.randrange(-0x80000000, 0x80000000),
               generator.randrange(-0x8000, 0x8000)) for _ in range(40)]
    for addend, factor, multiplier in cases:
        eax, _, _ = run(read, 0x007A9608, 15, [addend, factor, multiplier])
        vectors.append({"addend": addend, "factor": factor, "multiplier": multiplier, "result": eax})
    write("007A9608.json", vectors)


def divide_vectors(read):
    """0x008A8CE1: (total + divisor - 1) / divisor with 32-bit wrap and truncation toward zero."""
    generator = random.Random(0x8A8CE1)
    pairs = [(1, 1), (2, 2), (3, 2), (4, 3), (-1, 2), (1, -2), (0x7FFFFFFF, 2), (-0x80000000, 3)]
    pairs += [(generator.randrange(-0x80000000, 0x80000000), generator.choice([-1, 1, 2, 3, 4, 8, 16, 0x1000]))
              for _ in range(48)]
    vectors = []
    for total, divisor in pairs:
        try:
            eax, edx, _ = run(read, 0x008A8CE1, 16, [total, divisor])
        except Exception:
            continue
        vectors.append({"total": total, "divisor": divisor, "quotient": eax, "remainder": edx})
    write("008A8CE1.json", vectors)


def clear_pair_vectors(read):
    """0x0082E930: writes zero through two 32-bit pointers."""
    target = 0x30001000
    vectors = []
    for first, second in ((0xDEADBEEF, 0x12345678), (0, 1), (0xFFFFFFFF, 0x80000000)):
        _, _, captured = run(
            read,
            0x0082E930,
            15,
            stack=[target, target + 4],
            memory=[(target, struct.pack("<II", first, second))],
            capture=[(target, 8)],
        )
        after = struct.unpack("<II", captured[target])
        vectors.append({"first": first, "second": second, "first_after": after[0], "second_after": after[1]})
    write("0082E930.json", vectors)


def set_low_bit_vectors(read):
    """0x005CEA60: sets the low bit of the word eight bytes into the pointed object."""
    target = 0x30002000
    vectors = []
    for initial in (0x0000, 0x0001, 0x0002, 0x8000, 0xFFFE, 0xFFFF):
        _, _, captured = run(
            read,
            0x005CEA60,
            18,
            stack=[target],
            memory=[(target, b"\0" * 8 + struct.pack("<H", initial))],
            capture=[(target + 8, 2)],
        )
        after = struct.unpack("<H", captured[target + 8])[0]
        vectors.append({"initial": initial, "result": after})
    write("005CEA60.json", vectors)


def validate_index_vectors(read):
    """0x0068C45C: returns the signed byte when it is 0..11, otherwise zero."""
    vectors = []
    for value in (-128, -1, 0, 1, 11, 12, 127):
        eax, _, _ = run(read, 0x0068C45C, 18, [value & 0xFFFFFFFF])
        vectors.append({"value": value, "result": eax})
    write("0068C45C.json", vectors)


def prs_vectors(read):
    """0x00788154: decompresses synthetic streams and records the complete output buffer."""
    source_address = 0x30010000
    destination_address = 0x30020000
    cases = [
        ("empty", bytes.fromhex("020000"), b""),
        ("literals", bytes.fromhex("5f") + b"Hello" + bytes.fromhex("0000"), b"Hello"),
        ("eight literals", bytes.fromhex("ff") + b"PsoBBPRS" + bytes.fromhex("020000"), b"PsoBBPRS"),
        ("long reference", bytes.fromhex("af") + b"ABCD" + bytes.fromhex("e2ff0000"), b"ABCDABCD"),
        ("compact run", bytes.fromhex("59") + b"A" + bytes.fromhex("ff0000"), b"AAAAAA"),
        ("extended length", bytes.fromhex("15") + b"Z" + bytes.fromhex("f8ff09") + bytes.fromhex("0000"), b"Z" * 11),
        ("long copy", bytes.fromhex("af") + b"ABCD" + bytes.fromhex("e0ff0b0000"), b"ABCD" * 4),
        ("wide copy", bytes.fromhex("ff") + b"ABCDEFGH" + bytes.fromhex("0a") + bytes.fromhex("c0ff0b0000"),
         b"ABCDEFGHABCDEFGHABCD"),
        (
            "compact distance 256",
            b"".join(bytes([0xFF]) + bytes(range(index, index + 8)) for index in range(0, 256, 8)) + bytes.fromhex("20000000"),
            bytes(range(256)) + b"\x00\x01",
        ),
    ]
    vectors = []
    for name, source, expected in cases:
        destination_size = max(len(expected) + 16, 32)
        written, _, captured = run(
            read,
            0x00788154,
            358,
            stack=[source_address, destination_address],
            memory=[(source_address, source), (destination_address, b"\xcc" * destination_size)],
            capture=[(destination_address, destination_size)],
        )
        destination = captured[destination_address]
        if written != len(expected):
            raise ValueError(f"{name}: original wrote {written} bytes, expected {len(expected)}")
        if destination[:written] != expected:
            raise ValueError(f"{name}: original produced {destination[:written].hex()}, expected {expected.hex()}")
        if destination[written:] != b"\xcc" * (destination_size - written):
            raise ValueError(f"{name}: original wrote past the reported output length")
        vectors.append(
            {
                "name": name,
                "source": source.hex(),
                "destination_size": destination_size,
                "written": written,
                "output": destination[:written].hex(),
            }
        )
    write("00788154.json", vectors)


def angle_vectors(read):
    """0x007A9018: absolute difference of two 16-bit turn values."""
    generator = random.Random(0x7A9018)
    pairs = [(0, 0), (1, 0), (0, 1), (0xFFFF, 0), (0, 0xFFFF), (0x8000, 0), (0x7FFF, 0x8000)]
    pairs += [(generator.randrange(0x10000), generator.randrange(0x10000)) for _ in range(24)]
    vectors = []
    for left, right in pairs:
        eax, _, _ = run(read, 0x007A9018, 20, [left, right])
        vectors.append({"left": left, "right": right, "result": eax})
    write("007A9018.json", vectors)


def clear_second_bit_vectors(read):
    """0x005DD34C: clears bit 1 of the 32-bit field at offset 0x64 of the pointed object."""
    target = 0x30004000
    vectors = []
    for initial in (0, 1, 2, 3, 0xFFFFFFFF):
        _, _, captured = run(
            read,
            0x005DD34C,
            18,
            stack=[target],
            memory=[(target, bytes(0x64) + struct.pack("<I", initial))],
            capture=[(target + 0x64, 4)],
        )
        after = struct.unpack("<I", captured[target + 0x64])[0]
        vectors.append({"initial": initial, "result": after})
    write("005DD34C.json", vectors)


def vector3_bits(raw):
    """Return three single-precision bit patterns from twelve bytes."""
    return list(struct.unpack("<3I", raw))


def matrix_bits(raw):
    """Return sixteen single-precision bit patterns from sixty-four bytes."""
    return list(struct.unpack("<16I", raw))


def matrix_cases(generator, count=12):
    """Return a list of finite 4x4 float matrices."""
    cases = [
        [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1],
        [0] * 16,
        [2, 0, 0, 0, 0, 3, 0, 0, 0, 0, 4, 0, 5, 6, 7, 1],
    ]
    cases += [[generator.uniform(-10, 10) for _ in range(16)] for _ in range(count)]
    return cases


def vector_cases(generator, count=16):
    """Return a list of interesting three-component float vectors."""
    cases = [
        (0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1), (3, 4, 12), (-0.0, -0.0, -0.0),
        (1e-30, 1e-30, 1e-30), (1e30, 1e30, 1e30), (float("inf"), 0, 0),
        (float("nan"), 1, 2), (1, -2, 3), (-4, 5, -6),
    ]
    cases += [(generator.uniform(-100, 100), generator.uniform(-100, 100), generator.uniform(-100, 100))
              for _ in range(count)]
    return cases


def vector_add_vectors(read):
    """0x007A8C04: adds the second vector into the first."""
    generator = random.Random(0x7A8C04)
    vectors = []
    for first, second in zip(vector_cases(generator), reversed(vector_cases(generator))):
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second))]
        _, _, captured = run(read, 0x007A8C04, 35, [0x50000000, 0x50001000], memory=memory, capture=[(0x50000000, 12)])
        vectors.append({"first": [float_bits(value) for value in first],
                        "second": [float_bits(value) for value in second],
                        "result": vector3_bits(captured[0x50000000])})
    write("007A8C04.json", vectors)


def vector_subtract_vectors(read):
    """0x007A8C4C: writes the difference of the first from the second."""
    generator = random.Random(0x7A8C4C)
    vectors = []
    for first, second in zip(vector_cases(generator), reversed(vector_cases(generator))):
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second))]
        _, _, captured = run(read, 0x007A8C4C, 37, [0x50000000, 0x50001000, 0x50002000],
                             memory=memory, capture=[(0x50002000, 12)])
        vectors.append({"first": [float_bits(value) for value in first],
                        "second": [float_bits(value) for value in second],
                        "result": vector3_bits(captured[0x50002000])})
    write("007A8C4C.json", vectors)


def vector_distance_squared_vectors(read):
    """0x007A8C28: squared distance between two vectors."""
    generator = random.Random(0x7A8C28)
    vectors = []
    for first, second in zip(vector_cases(generator), reversed(vector_cases(generator))):
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second))]
        value, _, _, _ = run_extended(read, 0x007A8C28, 35, [0x50000000, 0x50001000], memory=memory)
        vectors.append({"first": [float_bits(value) for value in first],
                        "second": [float_bits(value) for value in second],
                        "result": double_hex(value)})
    write("007A8C28.json", vectors)


def vector_planar_distance_squared_vectors(read):
    """0x007A9180: squared distance in the horizontal plane."""
    generator = random.Random(0x7A9180)
    vectors = []
    for first, second in zip(vector_cases(generator), reversed(vector_cases(generator))):
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second))]
        value, _, _, _ = run_extended(read, 0x007A9180, 25, [0x50000000, 0x50001000], memory=memory)
        vectors.append({"first": [float_bits(value) for value in first],
                        "second": [float_bits(value) for value in second],
                        "result": double_hex(value)})
    write("007A9180.json", vectors)


def vector_length_squared_vectors(read):
    """0x0082DEF4: squared vector length."""
    generator = random.Random(0x82DEF4)
    vectors = []
    for value in vector_cases(generator):
        memory = [(0x50000000, struct.pack("<3f", *value))]
        length, _, _, _ = run_extended(read, 0x0082DEF4, 20, [], registers={"ecx": 0x50000000}, memory=memory)
        vectors.append({"value": [float_bits(component) for component in value], "result": double_hex(length)})
    write("0082DEF4.json", vectors)


def vector_normalize_vectors(read):
    """0x0082DF08: normalizes a vector and returns its length."""
    generator = random.Random(0x82DF08)
    vectors = []
    for value in vector_cases(generator):
        memory = [(0x50000000, struct.pack("<3f", *value))]
        length, _, _, captured = run_extended(read, 0x0082DF08, 81, [], registers={"ecx": 0x50000000},
                                              memory=memory, capture=[(0x50000000, 12)])
        vectors.append({"value": [float_bits(component) for component in value],
                        "length": double_hex(length),
                        "result": vector3_bits(captured[0x50000000])})
    write("0082DF08.json", vectors)


def vector_try_normalize_vectors(read):
    """0x007A9158: normalizes only when the squared length is large enough."""
    generator = random.Random(0x7A9158)
    vectors = []
    for value in vector_cases(generator):
        memory = [(0x50000000, struct.pack("<3f", *value))]
        eax, _, captured = run(read, 0x007A9158, 40, [0x50000000], memory=memory, capture=[(0x50000000, 12)])
        vectors.append({"value": [float_bits(component) for component in value], "result": eax,
                        "vector": vector3_bits(captured[0x50000000])})
    write("007A9158.json", vectors)


def vector_non_finite_vectors(read):
    """0x007A8BA0: whether any component has an all-ones exponent."""
    generator = random.Random(0x7A8BA0)
    vectors = []
    for value in vector_cases(generator):
        memory = [(0x50000000, struct.pack("<3f", *value))]
        eax, _, _ = run(read, 0x007A8BA0, 99, [0x50000000], memory=memory)
        vectors.append({"value": [float_bits(component) for component in value], "result": eax})
    write("007A8BA0.json", vectors)


def vector_zero_tolerance_vectors(read):
    """0x007A96DC: whether a squared length is inside the zero tolerance."""
    values = [0.0, 1e-6, -1e-6, 1e-5, -1e-5, 1e-4, -1e-4, float("nan"), float("inf"), float("-inf"), -0.0]
    generator = random.Random(0x7A96DC)
    values += [generator.uniform(-1e-4, 1e-4) for _ in range(40)]
    vectors = []
    for value in values:
        eax, _, _ = run(read, 0x007A96DC, 35, [], registers={"st0": extended_from_double(value)})
        vectors.append({"value": double_hex(value), "result": eax})
    write("007A96DC.json", vectors)


def vector_triangle_normal_vectors(read):
    """0x007A9618: triangle normal from three points."""
    generator = random.Random(0x7A9618)
    cases = [
        ((0, 0, 0), (1, 0, 0), (0, 1, 0)),
        ((0, 0, 0), (0, 0, 0), (0, 0, 0)),
        ((0, 0, 0), (1, 0, 0), (2, 0, 0)),
        ((0, 0, 0), (float("nan"), 0, 0), (0, 1, 0)),
        ((1, 2, 3), (4, 6, 3), (2, 8, 5)),
        ((0, 0, 0), (1e-3, 0, 0), (0, 1e-3, 0)),
        ((0, 0, 0), (1e-2, 0, 0), (0, 1e-2, 0)),
    ]
    cases += [((generator.uniform(-10, 10), generator.uniform(-10, 10), generator.uniform(-10, 10)),
               (generator.uniform(-10, 10), generator.uniform(-10, 10), generator.uniform(-10, 10)),
               (generator.uniform(-10, 10), generator.uniform(-10, 10), generator.uniform(-10, 10)))
              for _ in range(16)]
    vectors = []
    for first, second, third in cases:
        points = struct.pack("<9f", *first, *second, *third)
        memory = [(0x50000000, points), (0x50002000, b"\xcc" * 12)]
        eax, _, captured = run(read, 0x007A9618, 191, [0x50000000, 0x50002000], memory=memory,
                               capture=[(0x50002000, 12)])
        vectors.append({"points": [float_bits(component) for component in (*first, *second, *third)],
                        "result": eax, "normal": vector3_bits(captured[0x50002000])})
    write("007A9618.json", vectors)


def vector_move_towards_vectors(read):
    """0x007A8F28: moves from an origin toward a target by at most a distance."""
    generator = random.Random(0x7A8F28)
    cases = [
        ((0, 0, 0), (10, 0, 0), 5.0), ((0, 0, 0), (10, 0, 0), 20.0),
        ((0, 0, 0), (0, 0, 0), 5.0), ((0, 0, 0), (3, 4, 0), 1.0),
        ((0, 0, 0), (3, 4, 0), 10.0), ((1, 2, 3), (1, 2, 3), 1.0),
    ]
    cases += [((generator.uniform(-20, 20), generator.uniform(-20, 20), generator.uniform(-20, 20)),
               (generator.uniform(-20, 20), generator.uniform(-20, 20), generator.uniform(-20, 20)),
               generator.uniform(0, 30)) for _ in range(16)]
    vectors = []
    for origin, target, distance in cases:
        memory = [(0x50000000, struct.pack("<3f", *origin)), (0x50001000, struct.pack("<3f", *target)),
                  (0x50002000, b"\xcc" * 12)]
        value, _, _, captured = run_extended(read, 0x007A8F28, 226,
                                             [0x50000000, 0x50001000, float_bits(distance), 0x50002000],
                                             memory=memory, capture=[(0x50002000, 12)])
        vectors.append({"origin": [float_bits(component) for component in origin],
                        "target": [float_bits(component) for component in target],
                        "distance": float_bits(distance), "result": double_hex(value),
                        "moved": vector3_bits(captured[0x50002000])})
    write("007A8F28.json", vectors)


def vector_dot_vectors(read):
    """0x0082F9E0: dot product."""
    generator = random.Random(0x82F9E0)
    vectors = []
    for first, second in zip(vector_cases(generator), reversed(vector_cases(generator))):
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second))]
        value, _, _, _ = run_extended(read, 0x0082F9E0, 21, [], registers={"ecx": 0x50000000, "edx": 0x50001000},
                                      memory=memory)
        vectors.append({"first": [float_bits(component) for component in first],
                        "second": [float_bits(component) for component in second], "result": double_hex(value)})
    write("0082F9E0.json", vectors)


def vector_cross_vectors(read):
    """0x0083A1F0: cross product and its length."""
    generator = random.Random(0x83A1F0)
    vectors = []
    for first, second in zip(vector_cases(generator), reversed(vector_cases(generator))):
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second)),
                  (0x50002000, b"\xcc" * 12)]
        value, _, _, captured = run_extended(read, 0x0083A1F0, 88, [0x50002000],
                                             registers={"ecx": 0x50000000, "edx": 0x50001000},
                                             memory=memory, capture=[(0x50002000, 12)])
        vectors.append({"first": [float_bits(component) for component in first],
                        "second": [float_bits(component) for component in second],
                        "result": double_hex(value), "cross": vector3_bits(captured[0x50002000])})
    write("0083A1F0.json", vectors)


def vector_distance_vectors(read):
    """0x00836208: distance between two vectors with the original minimum."""
    generator = random.Random(0x836208)
    vectors = []
    for first, second in zip(vector_cases(generator), reversed(vector_cases(generator))):
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second))]
        value, _, _, _ = run_extended(read, 0x00836208, 64, [0x50000000, 0x50001000], memory=memory)
        vectors.append({"first": [float_bits(component) for component in first],
                        "second": [float_bits(component) for component in second], "result": double_hex(value)})
    write("00836208.json", vectors)


def angle_step_vectors(read):
    """0x007A8C74: moves a turn value toward a target by a maximum step."""
    generator = random.Random(0x7A8C74)
    cases = [(0, 0, 0), (0, 100, 10), (0, 100, 200), (100, 0, 10), (0, 32768, 100),
             (32768, 0, 100), (65535, 0, 1), (0, 65535, 1), (0, 12288, 12288), (0, 12288, 12287)]
    cases += [(generator.randrange(0x10000), generator.randrange(0x10000), generator.randrange(0, 0x10000))
              for _ in range(40)]
    vectors = []
    for current, target, step in cases:
        eax, _, _ = run(read, 0x007A8C74, 65, [current, target, step])
        vectors.append({"current": current, "target": target, "step": step, "result": eax & 0xFFFF})
    write("007A8C74.json", vectors)


def angle_midpoint_vectors(read):
    """0x007A8CB8: midpoint of two turn values."""
    generator = random.Random(0x7A8CB8)
    cases = [(0, 0), (0, 100), (100, 0), (0xFFFF, 1), (1, 0xFFFF), (0x8000, 0), (0x4000, 0xC000)]
    cases += [(generator.randrange(0x10000), generator.randrange(0x10000)) for _ in range(32)]
    vectors = []
    for first, second in cases:
        eax, _, _ = run(read, 0x007A8CB8, 22, [first, second])
        vectors.append({"first": first, "second": second, "result": eax & 0xFFFF})
    write("007A8CB8.json", vectors)


def angle_smoothed_midpoint_vectors(read):
    """0x007A8CD0: smoothed midpoint of two turn values."""
    generator = random.Random(0x7A8CD0)
    cases = [(0, 0), (0, 100), (0, 10000), (0, 12287), (0, 12288), (0, 53248), (0, 53247), (0xFFFF, 0)]
    cases += [(generator.randrange(0x10000), generator.randrange(0x10000)) for _ in range(32)]
    vectors = []
    for first, second in cases:
        eax, _, _ = run(read, 0x007A8CD0, 51, [first, second])
        vectors.append({"first": first, "second": second, "result": eax & 0xFFFF})
    write("007A8CD0.json", vectors)


def angle_heading_vectors(read):
    """0x007A90A8: heading from one point toward another in turn units."""
    generator = random.Random(0x7A90A8)
    cases = [((0, 0, 0), (0, 0, 10)), ((0, 0, 0), (10, 0, 0)), ((0, 0, 0), (0, 0, -10)),
             ((0, 0, 0), (0, 0, 0)), ((1, 2, 3), (4, 6, 3)), ((float("nan"), 0, 0), (1, 1, 1))]
    cases += [((generator.uniform(-20, 20), generator.uniform(-20, 20), generator.uniform(-20, 20)),
               (generator.uniform(-20, 20), generator.uniform(-20, 20), generator.uniform(-20, 20)))
              for _ in range(32)]
    vectors = []
    for first, second in cases:
        memory = [(0x50000000, struct.pack("<3f", *first)), (0x50001000, struct.pack("<3f", *second))]
        eax, _, _ = run(read, 0x007A90A8, 70, [0x50000000, 0x50001000], memory=memory)
        vectors.append({"origin": [float_bits(component) for component in first],
                        "target": [float_bits(component) for component in second], "result": eax})
    write("007A90A8.json", vectors)


def trigonometry_sine_vectors(read):
    """0x0082DCBC: fixed-point sine."""
    generator = random.Random(0x82DCBC)
    angles = [0, 1, 2, 0xF, 0x10, 0x3FF, 0x400, 0x7FF, 0x800, 0xBFF, 0xC00, 0xFFF,
              0x1000, 0x1234, 0x4000, 0x7FFF, 0x8000, 0xC000, 0xFFFF, -1, -0x10, 0x10000, 0x12345678]
    angles += [generator.randrange(0x10000) for _ in range(48)]
    vectors = []
    for angle in angles:
        value, _, _, _ = run_extended(read, 0x0082DCBC, 282, [], registers={"ecx": angle})
        vectors.append({"angle": angle & 0xFFFFFFFF, "result": double_hex(value)})
    write("0082DCBC.json", vectors)


def trigonometry_cosine_vectors(read):
    """0x0082DDD8: fixed-point cosine."""
    generator = random.Random(0x82DDD8)
    angles = [0, 1, 2, 0xF, 0x10, 0x3FF, 0x400, 0x7FF, 0x800, 0xBFF, 0xC00, 0xFFF,
              0x1000, 0x1234, 0x4000, 0x7FFF, 0x8000, 0xC000, 0xFFFF, -1, -0x10, 0x10000, 0x12345678]
    angles += [generator.randrange(0x10000) for _ in range(48)]
    vectors = []
    for angle in angles:
        value, _, _, _ = run_extended(read, 0x0082DDD8, 282, [], registers={"ecx": angle})
        vectors.append({"angle": angle & 0xFFFFFFFF, "result": double_hex(value)})
    write("0082DDD8.json", vectors)


def trigonometry_offset_vectors(read):
    """0x007A90F0: offsets a point around the vertical axis."""
    generator = random.Random(0x7A90F0)
    cases = [(0, 5.0, (10, 20, 30)), (0x4000, 5.0, (10, 20, 30)), (0x8000, 5.0, (10, 20, 30)),
             (0xC000, 5.0, (10, 20, 30)), (0x1234, 2.5, (-1, 2, -3)), (0xFFFF, 0.0, (0, 0, 0))]
    cases += [(generator.randrange(0x10000), generator.uniform(-10, 10),
               (generator.uniform(-100, 100), generator.uniform(-100, 100), generator.uniform(-100, 100)))
              for _ in range(24)]
    vectors = []
    for angle, radius, center in cases:
        memory = [(0x50000000, struct.pack("<3f", *center)), (0x50002000, b"\xcc" * 12)]
        _, _, captured = run(read, 0x007A90F0, 56,
                             [angle, float_bits(radius), 0x50000000, 0x50002000],
                             memory=memory, capture=[(0x50002000, 12)])
        vectors.append({"angle": angle & 0xFFFFFFFF, "radius": float_bits(radius),
                        "center": [float_bits(component) for component in center],
                        "result": vector3_bits(captured[0x50002000])})
    write("007A90F0.json", vectors)


def trigonometry_circle_vectors(read):
    """0x007A9128: point on a circle in the horizontal plane."""
    generator = random.Random(0x7A9128)
    cases = [(0, 5.0), (0x4000, 5.0), (0x8000, 5.0), (0xC000, 5.0), (0x1234, 2.5), (0xFFFF, 0.0)]
    cases += [(generator.randrange(0x10000), generator.uniform(-10, 10)) for _ in range(24)]
    vectors = []
    for angle, radius in cases:
        memory = [(0x50002000, b"\xcc" * 12)]
        _, _, captured = run(read, 0x007A9128, 46, [angle, float_bits(radius), 0x50002000],
                             memory=memory, capture=[(0x50002000, 12)])
        vectors.append({"angle": angle & 0xFFFFFFFF, "radius": float_bits(radius),
                        "result": vector3_bits(captured[0x50002000])})
    write("007A9128.json", vectors)


def matrix_multiply_vectors(read):
    """0x00831308: multiplies two row-major matrices."""
    generator = random.Random(0x831308)
    vectors = []
    for left, right in zip(matrix_cases(generator), reversed(matrix_cases(generator))):
        memory = [(0x50001000, struct.pack("<16f", *left)), (0x50000000, struct.pack("<16f", *right))]
        _, _, captured = run(read, 0x00831308, 840, [], registers={"ecx": 0x50000000, "edx": 0x50001000},
                             memory=memory, capture=[(0x50000000, 64)])
        vectors.append({"left": [float_bits(value) for value in left],
                        "right": [float_bits(value) for value in right],
                        "result": matrix_bits(captured[0x50000000])})
    write("00831308.json", vectors)


def matrix_translate_vectors(read):
    """0x008316B4: adds a rotated translation to a matrix."""
    generator = random.Random(0x8316B4)
    vectors = []
    for matrix, translation in zip(matrix_cases(generator), vector_cases(generator)):
        memory = [(0x50000000, struct.pack("<16f", *matrix)), (0x50001000, struct.pack("<3f", *translation))]
        _, _, captured = run(read, 0x008316B4, 136, [], registers={"ecx": 0x50000000, "edx": 0x50001000},
                             memory=memory, capture=[(0x50000000, 64)])
        vectors.append({"matrix": [float_bits(value) for value in matrix],
                        "translation": [float_bits(value) for value in translation],
                        "result": matrix_bits(captured[0x50000000])})
    write("008316B4.json", vectors)


def matrix_transform_positions_vectors(read):
    """0x0082F940: transforms an array of positions."""
    generator = random.Random(0x82F940)
    vectors = []
    for matrix in matrix_cases(generator):
        points = vector_cases(generator)[:4]
        count = len(points)
        packed = struct.pack("<12f", *[component for point in points for component in point])
        memory = [(0x50000000, struct.pack("<16f", *matrix)), (0x50001000, packed),
                  (0x50002000, b"\xcc" * 48)]
        _, _, captured = run(read, 0x0082F940, 130, [0x50002000, count],
                             registers={"ecx": 0x50000000, "edx": 0x50001000},
                             memory=memory, capture=[(0x50002000, 12 * count)])
        vectors.append({"matrix": [float_bits(value) for value in matrix],
                        "points": [float_bits(component) for component in [c for p in points for c in p]],
                        "result": [vector3_bits(captured[0x50002000][12 * index : 12 * index + 12])
                                   for index in range(count)]})
    write("0082F940.json", vectors)


def matrix_scale_rows_vectors(read):
    """0x0082FA0C: scales the first three matrix rows."""
    generator = random.Random(0x82FA0C)
    vectors = []
    for matrix in matrix_cases(generator):
        factors = (generator.uniform(-5, 5), generator.uniform(-5, 5), generator.uniform(-5, 5))
        memory = [(0x50000000, struct.pack("<16f", *matrix))]
        _, _, captured = run(read, 0x0082FA0C, 141,
                             [float_bits(factors[0]), float_bits(factors[1]), float_bits(factors[2])],
                             registers={"ecx": 0x50000000}, memory=memory, capture=[(0x50000000, 64)])
        vectors.append({"matrix": [float_bits(value) for value in matrix],
                        "factors": [float_bits(value) for value in factors],
                        "result": matrix_bits(captured[0x50000000])})
    write("0082FA0C.json", vectors)


def ftol_vectors(read):
    """0x008CB1E8 (__ftol): truncates st(0) to a 64-bit integer returned in edx:eax."""
    values = [0.0, -0.0, 0.5, -0.5, 1.0, -1.0, 1.9, -1.9, 2.5, -2.5, 1234.75, -1234.75,
              2147483647.0, 2147483648.0, -2147483648.0, -2147483649.0, 4294967295.0, 4294967296.0,
              9223372036854775807.0, -9223372036854775808.0, 9223372036854775808.0, -9223372036854775809.0,
              1e30, -1e30, float("inf"), float("-inf"), float("nan")]
    vectors = []
    for value in values:
        eax, edx, _ = run(read, 0x008CB1E8, 39, registers={"st0": extended_from_double(value)})
        vectors.append({"value": double_hex(value), "result": f"{(edx << 32) | eax:016x}"})
    write("008CB1E8.json", vectors)


def allmul_vectors(read):
    """0x0085ADA0 (__allmul): returns the low 64 bits of two 64-bit operands, pushed as four words."""
    pairs = [(0, 0), (1, 1), (2, 3), (0xFFFFFFFF, 2), (0x100000000, 0x100000000), (0x7FFFFFFFFFFFFFFF, 2),
             (0xFFFFFFFFFFFFFFFF, 0xFFFFFFFFFFFFFFFF), (0x123456789ABCDEF0, 0x0FEDCBA987654321),
             (0x8000000000000000, 0xFFFFFFFFFFFFFFFF), (3, 0x8000000000000000), (0x00000001FFFFFFFF, 0x00000001FFFFFFFF)]
    vectors = []
    for left, right in pairs:
        stack = [left & 0xFFFFFFFF, left >> 32, right & 0xFFFFFFFF, right >> 32]
        eax, edx, _ = run(read, 0x0085ADA0, 52, stack=stack)
        vectors.append({"left": f"{left:016x}", "right": f"{right:016x}", "result": f"{(edx << 32) | eax:016x}"})
    write("0085ADA0.json", vectors)


def shift_right_vectors(read, address, size, name, values):
    """A 64-bit right shift by the count in cl: the count is read from cl and every count from zero to 255 is tried."""
    counts = [0, 1, 31, 32, 33, 63, 64, 65, 127, 255]
    vectors = []
    for value in values:
        for count in counts:
            eax, edx, _ = run(read, address, size, registers={"eax": value & 0xFFFFFFFF, "edx": value >> 32, "ecx": count})
            vectors.append({"value": f"{value:016x}", "count": count, "result": f"{(edx << 32) | eax:016x}"})
    write(name, vectors)


def allshr_vectors(read):
    """0x008CAC90 (__allshr): signed 64-bit shift right; counts of 64 or more fill with the sign bit."""
    values = [0, 1, 0x7FFFFFFFFFFFFFFF, 0x8000000000000000, 0xFFFFFFFFFFFFFFFF, 0x123456789ABCDEF0, 0x00000001FFFFFFFF]
    shift_right_vectors(read, 0x008CAC90, 33, "008CAC90.json", values)


def aullshr_vectors(read):
    """0x008CB210 (__aullshr): unsigned 64-bit shift right; counts of 64 or more give zero."""
    values = [0, 1, 0x7FFFFFFFFFFFFFFF, 0x8000000000000000, 0xFFFFFFFFFFFFFFFF, 0x123456789ABCDEF0, 0x00000001FFFFFFFF]
    shift_right_vectors(read, 0x008CB210, 31, "008CB210.json", values)


def aulldiv_vectors(read):
    """0x00863510 (__aulldiv): unsigned 64-bit quotient of two operands pushed as four words; divisors are nonzero."""
    pairs = [(0, 1), (1, 1), (0xFFFFFFFFFFFFFFFF, 1), (0xFFFFFFFFFFFFFFFF, 0xFFFFFFFFFFFFFFFF), (0x8000000000000000, 2),
             (0x123456789ABCDEF0, 0x10), (0x7FFFFFFF, 0x80000000), (0x100000000, 0x100000000),
             (0xFFFFFFFFFFFFFFFF, 0x100000000), (12345678901234567890, 987654321), (0x00000001FFFFFFFF, 3),
             (0xFFFFFFFF00000000, 0xFFFFFFFF), (1000000007, 0x7FFFFFFFFFFFFFFF)]
    vectors = []
    for dividend, divisor in pairs:
        stack = [dividend & 0xFFFFFFFF, dividend >> 32, divisor & 0xFFFFFFFF, divisor >> 32]
        eax, edx, _ = run(read, 0x00863510, 104, stack=stack)
        vectors.append({"dividend": f"{dividend:016x}", "divisor": f"{divisor:016x}", "result": f"{(edx << 32) | eax:016x}"})
    write("00863510.json", vectors)


def alldiv_vectors(read):
    """0x0085ADE0 (__alldiv): signed 64-bit quotient truncated toward zero; divisors are nonzero and MIN / -1 faults."""
    pairs = [(0, 1), (0xffffffffffffffff, 1), (0xFFFFFFFFFFFFFFF9, 2), (7, 0xFFFFFFFFFFFFFFFE), (0xFFFFFFFFFFFFFFF9, 0xFFFFFFFFFFFFFFFE),
             (0x8000000000000000, 1), (0x8000000000000000, 2), (0x8000000000000000, 0xFFFFFFFFFFFFFFFE), (0x7fffffffffffffff, 0xffffffffffffffff), (0x7fffffffffffffff, 0x7fffffffffffffff),
             (0xffffffffffffffff, 0x8000000000000000), (0x8000000000000000 + 1, 0xffffffffffffffff), (123456789012345678, 0xFFFFFFFFFFFFFC18),
             (0xF0F0F0F0F0F0F0F0, 0x10), (1000000007, 0xFFFFFFFFFFFFFFFD)]
    vectors = []
    for dividend, divisor in pairs:
        stack = [dividend & 0xFFFFFFFF, dividend >> 32, divisor & 0xFFFFFFFF, divisor >> 32]
        eax, edx, _ = run(read, 0x0085ADE0, 170, stack=stack)
        vectors.append({"dividend": f"{dividend:016x}", "divisor": f"{divisor:016x}", "result": f"{(edx << 32) | eax:016x}"})
    write("0085ADE0.json", vectors)


def shift_96_vectors(read, address, size, name):
    """Shifts a 96-bit value, three dwords least significant first, by one bit in place at the pointer on the stack."""
    base = 0x20000000
    values = [(0, 0, 0), (1, 0, 0), (0x80000000, 0, 0), (0xFFFFFFFF, 0xFFFFFFFF, 0xFFFFFFFF),
              (0x80000000, 0x80000000, 0x80000000), (0x12345678, 0x9ABCDEF0, 0x0FEDCBA9), (0, 0, 0x80000000),
              (0xDEADBEEF, 0, 1), (0x7FFFFFFF, 0x80000000, 0x00000001), (0x00000001, 0xFFFFFFFF, 0x80000000)]
    vectors = []
    for before in values:
        _, _, captured = run(read, address, size, stack=[base], memory=[(base, struct.pack("<III", *before))],
                             capture=[(base, 12)])
        after = struct.unpack("<III", captured[base])
        vectors.append({"before": list(before), "after": list(after)})
    write(name, vectors)


def shl12_vectors(read):
    """0x00869982 (__shl_12): a 96-bit shift left by one bit."""
    shift_96_vectors(read, 0x00869982, 64, "00869982.json")


def shr12_vectors(read):
    """0x008699B0 (__shr_12): a 96-bit shift right by one bit."""
    shift_96_vectors(read, 0x008699B0, 64, "008699B0.json")


def addl_vectors(read):
    """0x00869903 (___addl): adds two 32-bit values, stores the sum through the third argument, returns 1 on carry."""
    base = 0x20000000
    pairs = [(0, 0), (1, 1), (0xFFFFFFFF, 1), (0xFFFFFFFF, 0xFFFFFFFF), (0x80000000, 0x80000000), (0x7FFFFFFF, 1),
             (0x12345678, 0x9ABCDEF0), (0xFFFFFFFE, 1), (0, 0xFFFFFFFF), (0xDEADBEEF, 0x01234567)]
    vectors = []
    for left, right in pairs:
        eax, _, captured = run(read, 0x00869903, 40, stack=[left, right, base],
                               memory=[(base, b"\x00" * 4)], capture=[(base, 4)])
        vectors.append({"left": f"{left:08x}", "right": f"{right:08x}", "carry": eax & 0xFFFFFFFF,
                        "sum": f"{struct.unpack('<I', captured[base])[0]:08x}"})
    write("00869903.json", vectors)


def add12_vectors(read):
    """0x00869924 (___add_12): adds the second 96-bit value into the first, carrying across the three dwords."""
    base_a, base_b = 0x20000000, 0x20001000
    cases = [((0, 0, 0), (0, 0, 0)), ((1, 0, 0), (1, 0, 0)), ((0xFFFFFFFF, 0, 0), (1, 0, 0)),
             ((0xFFFFFFFF, 0xFFFFFFFF, 0), (1, 0, 0)), ((0xFFFFFFFF, 0xFFFFFFFF, 0xFFFFFFFF), (1, 0, 0)),
             ((0xFFFFFFFF, 0xFFFFFFFF, 0), (0xFFFFFFFF, 0xFFFFFFFF, 0)),
             ((0x80000000, 0x80000000, 0x80000000), (0x80000000, 0x80000000, 0x80000000)),
             ((0x12345678, 0x9ABCDEF0, 0x0FEDCBA9), (0xDEADBEEF, 0x01234567, 0xFFFFFFFF)),
             ((0xFFFFFFFF, 0, 0xFFFFFFFF), (0xFFFFFFFF, 0xFFFFFFFF, 1)), ((0xFFFFFFFE, 0xFFFFFFFF, 0x7FFFFFFF), (2, 1, 0x80000000))]
    vectors = []
    for left, right in cases:
        _, _, captured = run(read, 0x00869924, 40, stack=[base_a, base_b],
                             memory=[(base_a, struct.pack("<III", *left)), (base_b, struct.pack("<III", *right))],
                             capture=[(base_a, 12)])
        vectors.append({"left": list(left), "right": list(right), "result": list(struct.unpack("<III", captured[base_a]))})
    write("00869924.json", vectors)


def ip6_v4_vectors(read):
    """0x008A8C52 (_IP6_GET_V4_ADDR@4): returns the dword at offset 12 of the address structure pointed to by its argument."""
    base = 0x20000000
    values = [bytes(range(16)), bytes([0xFF] * 16), bytes([0x00] * 12) + bytes([0x7F, 0x00, 0x00, 0x01]),
              bytes([0x12, 0x34, 0x56, 0x78, 0x9A, 0xBC, 0xDE, 0xF0, 0x11, 0x22, 0x33, 0x44, 0xC0, 0xA8, 0x01, 0x64])]
    vectors = []
    for data in values:
        eax, _, _ = run(read, 0x008A8C52, 16, stack=[base], memory=[(base, data)])
        vectors.append({"address": data.hex(), "result": f"{eax:08x}"})
    write("008A8C52.json", vectors)


def ascii_strnicmp_vectors(read):
    """0x00863DE0 (___ascii_strnicmp): compares at most n bytes of two zero-terminated strings, folding only A to Z; returns -1, 0 or 1."""
    base_a, base_b = 0x20000000, 0x20001000
    nul = bytes([0])
    cases = [
        (b"abc" + nul, b"abc" + nul, 4), (b"ABC" + nul, b"abc" + nul, 4), (b"abc" + nul, b"abd" + nul, 4),
        (b"abd" + nul, b"abc" + nul, 4), (b"ab" + nul, b"abc" + nul, 4), (b"abc" + nul, b"ab" + nul, 4),
        (b"abc" + nul, b"abc" + nul, 0), (b"abcd" + nul, b"abce" + nul, 3), (b"@" + nul, b"`" + nul, 2),
        (b"[" + nul, b"{" + nul, 2), (b"Z" + nul, b"z" + nul, 2), (bytes([0xC1, 0]), bytes([0xE1, 0]), 2),
        (b"Hello World" + nul, b"hello world" + nul, 20), (nul, b"a" + nul, 2), (b"a" + nul, nul, 2),
        (bytes([0x80, 0x41, 0]), bytes([0x80, 0x61, 0]), 3),
    ]
    vectors = []
    for a, b, n in cases:
        eax, _, _ = run(read, 0x00863DE0, 80, stack=[base_a, base_b, n],
                        memory=[(base_a, a), (base_b, b)])
        signed = eax - (1 << 32) if eax >= 0x80000000 else eax
        vectors.append({"a": a.hex(), "b": b.hex(), "n": n, "result": signed})
    write("00863DE0.json", vectors)


def tolower_c_vectors(read):
    """0x008598F9 (___tolower_mt) on the C-locale path: a zero locale field at +0x14 selects the ASCII fold of A to Z."""
    base = 0x20000000
    vectors = []
    for c in list(range(-1, 256)):
        eax, _, _ = run(read, 0x008598F9, 200, stack=[base, c & 0xFFFFFFFF], memory=[(base, bytes(256))])
        signed = eax - (1 << 32) if eax >= 0x80000000 else eax
        vectors.append({"c": c, "result": signed})
    write("008598F9.json", vectors)


def toupper_c_vectors(read):
    """0x00858A24 (___toupper_mt) on the C-locale path: a zero locale field at +0x14 selects the ASCII fold of a to z."""
    base = 0x20000000
    vectors = []
    for c in list(range(-1, 256)):
        eax, _, _ = run(read, 0x00858A24, 200, stack=[base, c & 0xFFFFFFFF], memory=[(base, bytes(256))])
        signed = eax - (1 << 32) if eax >= 0x80000000 else eax
        vectors.append({"c": c, "result": signed})
    write("00858A24.json", vectors)


PTD = 0x20002000
STRING = 0x20003000
SEED_SLOT = PTD + 0x14


def patched_reader(read, call_at, replacement):
    """Return a reader whose bytes at call_at hold the replacement instead of the original call."""
    def reader(start, size):
        data = bytearray(read(start, size))
        for offset, value in enumerate(replacement):
            position = call_at + offset
            if start <= position < start + size:
                data[position - start] = value
        return bytes(data)
    return reader


def rand_vectors(read):
    """0x00858798 (_srand) and 0x008587A5 (_rand): the seed lives in the per-thread block; the __getptd call is replaced by the address of a test block."""
    seeds = [0, 1, 2, 42, 0x1234, 0x7FFF, 0x8000, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF]
    generator = random.Random(0x3A7C11)
    seeds += [generator.randrange(0x100000000) for _ in range(24)]
    replacement = bytes([0xB8]) + struct.pack("<I", PTD)
    rand_reader = patched_reader(read, 0x008587A5, replacement)
    seed_reader = patched_reader(read, 0x00858798, replacement)
    block = bytes(0x14) + bytes(4) + bytes(0x20)
    srand_vectors, rand_vectors_out = [], []
    for seed in seeds:
        state = bytearray(block)
        state[0x14:0x18] = struct.pack("<I", seed)
        _, _, captured = run(seed_reader, 0x00858798, 13, stack=[seed], memory=[(PTD, bytes(state))], capture=[(SEED_SLOT, 4)])
        srand_vectors.append({"seed": seed, "state": struct.unpack("<I", captured[SEED_SLOT])[0]})
        eax, _, captured = run(rand_reader, 0x008587A5, 34, memory=[(PTD, bytes(state))], capture=[(SEED_SLOT, 4)])
        rand_vectors_out.append({"seed": seed, "result": eax, "state": struct.unpack("<I", captured[SEED_SLOT])[0]})
    write("00858798.json", srand_vectors)
    write("008587A5.json", rand_vectors_out)


def default_locale_block(read):
    """A per-thread block whose locale pointer is the default C locale, so the original takes its table path."""
    block = bytearray(0x80)
    block[0x64:0x68] = read(0x00A23CEC, 4)
    return bytes(block)


def numeric_text_cases():
    generator = random.Random(0x5A7C3)
    cases = [b"123", b"  42", b"\t-7", b"+9", b"-", b"", b"2147483647", b"2147483648", b"-2147483648",
             b"99999999999", b"12abc", b"\n\r 5", b"   -0", b"+-5", b"0x1F", b"4294967296", b"-99999999999999",
             b"9223372036854775807", b"9223372036854775808", b"-9223372036854775808", b"18446744073709551617"]
    cases += [bytes([c]) + b"7" for c in range(256)]
    for _ in range(40):
        lead = bytes(generator.choice(b" \t\n\r\x0b\x0c+-") for _ in range(generator.randrange(3)))
        digits = bytes(generator.choice(b"0123456789") for _ in range(generator.randrange(1, 22)))
        cases.append(lead + digits + bytes([generator.choice(b"x.a \0")]))
    return [case.split(b"\0")[0] for case in cases]


def atol_vectors(read):
    """0x0085A072 (_atol): the leading-space skip reads the default C-locale table; the call to __getptd is replaced by a test block."""
    replacement = bytes([0xB8]) + struct.pack("<I", PTD)
    reader = patched_reader(read, 0x0085A074, replacement)
    block = default_locale_block(read)
    vectors = []
    for text in numeric_text_cases():
        eax, _, _ = run(reader, 0x0085A072, 136, stack=[STRING], memory=[(PTD, block), (STRING, text + bytes(1))])
        signed = eax - (1 << 32) if eax >= 0x80000000 else eax
        vectors.append({"text": text.hex(), "result": signed})
    write("0085A072.json", vectors)


def atoi64_vectors(read):
    """0x0085A0FF (__atoi64): the 64-bit accumulator of the same text walk; the call to __getptd is replaced by a test block."""
    replacement = bytes([0xB8]) + struct.pack("<I", PTD)
    reader = patched_reader(read, 0x0085A103, replacement)
    block = default_locale_block(read)
    vectors = []
    for text in numeric_text_cases():
        eax, edx, _ = run(reader, 0x0085A0FF, 167, stack=[STRING], memory=[(PTD, block), (STRING, text + bytes(1))])
        value = (edx << 32) | eax
        signed = value - (1 << 64) if value >= 1 << 63 else value
        vectors.append({"text": text.hex(), "result": signed})
    write("0085A0FF.json", vectors)


COMPARE = 0x20004000
SORT_ARRAY = 0x20005000


def int_compare_code():
    """A cdecl callback that returns the first dword of its first argument minus that of its second."""
    return bytes.fromhex("8b442404" "8b4c2408" "8b00" "8b09" "29c8" "c3")


def sort_cases():
    generator = random.Random(0x51A7E)
    cases = []
    for count in (1, 2, 3, 4, 5, 7, 8, 9, 10, 12, 16, 17, 31, 40, 64, 100):
        for width in (4, 8):
            values = [generator.randrange(-0x80000000, 0x80000000) for _ in range(count)]
            cases.append((width, values))
    for count in (9, 20, 50):
        values = [generator.randrange(-4, 4) for _ in range(count)]
        cases.append((4, values))
    cases.append((4, [5] * 12))
    cases.append((4, list(range(40, 0, -1))))
    cases.append((4, [0x7FFFFFFF, -0x80000000, 0, 1, -1, 0x40000000, -0x40000000, 2, 3, 0x7FFFFFFE, -0x7FFFFFFF]))
    return cases


def element_bytes(width, values):
    out = bytearray()
    for index, value in enumerate(values):
        out += struct.pack("<i", value) + bytes([index & 0xFF]) * (width - 4)
    return bytes(out)


def shortsort_vectors(read):
    """0x008CAD70 (_shortsort): the high bound comes in eax; the low bound, width and comparison come on the stack."""
    code = int_compare_code()
    reader = lambda start, size: read(start, size)
    vectors = []
    for width, values in sort_cases():
        if len(values) > 8:
            continue
        data = element_bytes(width, values)
        hi = (len(values) - 1) * width
        run_memory = [(COMPARE, code), (SORT_ARRAY, data)]
        _, _, captured = run(reader, 0x008CAD70, 109, stack=[SORT_ARRAY, width, COMPARE], registers={"eax": SORT_ARRAY + hi},
                             memory=run_memory, capture=[(SORT_ARRAY, len(data))])
        vectors.append({"width": width, "count": len(values), "input": data.hex(), "output": captured[SORT_ARRAY].hex()})
    write("008CAD70.json", vectors)


def qsort_vectors(read):
    """0x008CADE0 (_qsort): the comparison is a machine-code callback placed in the test image."""
    code = int_compare_code()
    vectors = []
    for width, values in sort_cases():
        data = element_bytes(width, values)
        run_memory = [(COMPARE, code), (SORT_ARRAY, data)]
        _, _, captured = run(read, 0x008CADE0, 643, stack=[SORT_ARRAY, len(values), width, COMPARE],
                             memory=run_memory, capture=[(SORT_ARRAY, len(data))])
        vectors.append({"width": width, "count": len(values), "input": data.hex(), "output": captured[SORT_ARRAY].hex()})
    write("008CADE0.json", vectors)


CAMERA = 0x20006000
CAMERA_SIZE = 0x1D4


def camera_blocks(count, seed):
    """Camera objects whose every dword is a random finite single-precision float."""
    generator = random.Random(seed)
    blocks = []
    for _ in range(count):
        values = [generator.uniform(-1000.0, 1000.0) for _ in range(CAMERA_SIZE // 4)]
        blocks.append(struct.pack("<%df" % len(values), *values))
    return blocks


def camera_offset_vectors(read):
    """0x004D3DF4: steps the vertical offset countdown and writes the sine-scaled Y offset."""
    countdowns = [0, 1, 2, 3, 4, 5, 10, 17, 20, 29, 30, 60, 100, 277, 483, 11796480, 2098545542, 0xFFFFFFFF]
    vectors = []
    for index, block in enumerate(camera_blocks(len(countdowns), 0x4D3DF4)):
        patched = bytearray(block)
        struct.pack_into("<I", patched, 0x1C0, countdowns[index])
        _, _, captured = run(
            read,
            0x004D3DF4,
            156,
            registers={"ecx": CAMERA, "fpcw": 0x027F},
            memory=[(CAMERA, bytes(patched))],
            capture=[(CAMERA, CAMERA_SIZE)],
        )
        vectors.append({"input": bytes(patched).hex(), "output": bytes(captured[CAMERA]).hex()})
    write("004D3DF4.json", vectors)


def trigonometry_sincos_vectors(read):
    """0x008451F8: single-precision sine and cosine pair."""
    generator = random.Random(0x8451F8)
    angles = [0, 1, 2, 0xF, 0x10, 0x3FF, 0x400, 0x7FF, 0x800, 0xBFF, 0xC00, 0xFFF,
              0x1000, 0x1234, 0x4000, 0x7FFF, 0x8000, 0xC000, 0xFFFF, -1, -0x10, 0x10000, 0x12345678]
    angles += [generator.randrange(0x10000) for _ in range(48)]
    vectors = []
    for angle in angles:
        memory = [(0x50000000, b"\xcc" * 4), (0x50000004, b"\xcc" * 4)]
        _, _, captured = run(
            read,
            0x008451F8,
            514,
            stack=[0x50000004],
            registers={"ecx": angle, "edx": 0x50000000},
            memory=memory,
            capture=[(0x50000000, 8)],
        )
        sin_bits, cos_bits = struct.unpack("<II", captured[0x50000000])
        vectors.append({"angle": angle & 0xFFFFFFFF, "sine": sin_bits, "cosine": cos_bits})
    write("008451F8.json", vectors)


def matrix_rotate_y_vectors(read):
    """0x0082D8BC: rotates a matrix around Y using single-precision sine and cosine."""
    generator = random.Random(0x82D8BC)
    angles = [0, 0x4000, 0x8000, 0xC000, 0x1234, -0x1234] + [generator.randrange(0x10000) for _ in range(10)]
    vectors = []
    for matrix, angle in zip(matrix_cases(generator), angles):
        memory = [(0x50000000, struct.pack("<16f", *matrix))]
        _, _, captured = run(
            read,
            0x0082D8BC,
            209,
            registers={"ecx": 0x50000000, "edx": angle & 0xFFFFFFFF},
            memory=memory,
            capture=[(0x50000000, 64)],
        )
        vectors.append({
            "matrix": [float_bits(value) for value in matrix],
            "angle": angle & 0xFFFFFFFF,
            "result": matrix_bits(captured[0x50000000]),
        })
    write("0082D8BC.json", vectors)


def matrix_rotate_x_vectors(read):
    """0x0082E9E4: rotates a matrix around X using single-precision sine and cosine."""
    generator = random.Random(0x82E9E4)
    angles = [0, 0x4000, 0x8000, 0xC000, 0x1234, -0x1234] + [generator.randrange(0x10000) for _ in range(10)]
    vectors = []
    for matrix, angle in zip(matrix_cases(generator), angles):
        memory = [(0x50000000, struct.pack("<16f", *matrix))]
        _, _, captured = run(
            read,
            0x0082E9E4,
            212,
            registers={"ecx": 0x50000000, "edx": angle & 0xFFFFFFFF},
            memory=memory,
            capture=[(0x50000000, 64)],
        )
        vectors.append({
            "matrix": [float_bits(value) for value in matrix],
            "angle": angle & 0xFFFFFFFF,
            "result": matrix_bits(captured[0x50000000]),
        })
    write("0082E9E4.json", vectors)


def matrix_transform_direction_vectors(read):
    """0x0083A610: transforms a 3D direction vector by the stack top's upper 3x3 basis."""
    generator = random.Random(0x83A610)
    vectors = []
    for matrix, direction in zip(matrix_cases(generator), vector_cases(generator)):
        memory = [
            (0x00AF0328, struct.pack("<I", 0x50000000)),
            (0x50000000, struct.pack("<16f", *matrix)),
            (0x50001000, struct.pack("<3f", *direction)),
            (0x50002000, b"\xcc" * 12),
        ]
        _, _, captured = run(
            read,
            0x0083A610,
            88,
            stack=[0x50001000, 0x50002000],
            memory=memory,
            capture=[(0x50002000, 12)],
        )
        vectors.append({
            "matrix": [float_bits(value) for value in matrix],
            "direction": [float_bits(c) for c in direction],
            "result": vector3_bits(captured[0x50002000]),
        })
    write("0083A610.json", vectors)


def camera_step_towards_vectors(read):
    """0x004D63B0: steps a vector toward a desired position using 0.16 * distance * speed clamped at 12 when >= 5."""
    generator = random.Random(0x4D63B0)
    cases = [
        ((0, 0, 0), (0, 0, 0), 1.0),
        ((0, 0, 0), (1, 0, 0), 1.0),
        ((0, 0, 0), (1, 0, 0), 10.0),
        ((0, 0, 0), (100, 0, 0), 0.5),
        ((0, 0, 0), (31.25, 0, 0), 1.0),
        ((10, -20, 30), (10, -20, 30), 2.0),
    ]
    cases += [
        (
            (generator.uniform(-200, 200), generator.uniform(-200, 200), generator.uniform(-200, 200)),
            (generator.uniform(-200, 200), generator.uniform(-200, 200), generator.uniform(-200, 200)),
            generator.uniform(0.0, 4.0),
        )
        for _ in range(18)
    ]
    vectors = []
    for current, desired, speed in cases:
        memory = [
            (0x50000000, struct.pack("<3f", *current)),
            (0x50001000, struct.pack("<3f", *desired)),
        ]
        eax, _, captured = run(
            read,
            0x004D63B0,
            149,
            stack=[0x50000000, 0x50001000, float_bits(speed)],
            registers={"fpcw": 0x027F},
            memory=memory,
            capture=[(0x50000000, 12), (0x50001000, 12)],
        )
        vectors.append({
            "current": [float_bits(c) for c in current],
            "desired": [float_bits(c) for c in desired],
            "speed": float_bits(speed),
            "reached": eax & 1,
            "resultCurrent": vector3_bits(captured[0x50000000]),
            "resultDesired": vector3_bits(captured[0x50001000]),
        })
    write("004D63B0.json", vectors)


def camera_smooth_follow_vectors(read):
    """0x004D3D14: snaps to desired when global flag bit 0 is set, or smooth-follows eye and target."""
    generator = random.Random(0x4D3D14)
    snap_cases = [0, 1, 2, 3] + [generator.choice([0, 0, 0, 1]) for _ in range(16)]
    vectors = []
    for snap, block in zip(snap_cases, camera_blocks(len(snap_cases), 0x4D3D14)):
        patched = bytearray(block)
        struct.pack_into("<ff", patched, 0x1B8, abs(generator.uniform(0.1, 3.0)), abs(generator.uniform(0.1, 3.0)))
        memory = [(0x00A48A44, struct.pack("<I", snap)), (CAMERA, bytes(patched))]
        _, _, captured = run(
            read,
            0x004D3D14,
            86,
            registers={"ecx": CAMERA, "fpcw": 0x027F},
            memory=memory,
            capture=[(0x00A48A44, 4), (CAMERA, CAMERA_SIZE)],
        )
        vectors.append({
            "snapBefore": snap,
            "snapAfter": struct.unpack("<I", captured[0x00A48A44])[0],
            "input": bytes(patched).hex(),
            "output": bytes(captured[CAMERA]).hex(),
        })
    write("004D3D14.json", vectors)


def camera_snap_eye_smooth_target_vectors(read):
    """0x004D3C98: snaps eye, optionally copies desired target Y when mode flag 0x10 is clear, and smooths target."""
    generator = random.Random(0x4D3C98)
    MODE_ADDR = 0x20007000
    cases = [
        (0, False, 0),
        (0, True, 0),
        (1, True, 0x10),
        (2, True, 0x1F),
    ] + [(generator.randrange(13), True, generator.choice([0, 0x10, 0x8, 0x18])) for _ in range(16)]
    vectors = []
    for (mode_index, has_mode, mode_flags), block in zip(cases, camera_blocks(len(cases), 0x4D3C98)):
        patched = bytearray(block)
        struct.pack_into("<f", patched, 0x1BC, abs(generator.uniform(0.1, 3.0)))
        table = bytearray(13 * 4)
        mode_bytes = bytearray(0x74)
        if has_mode:
            struct.pack_into("<I", table, mode_index * 4, MODE_ADDR)
            struct.pack_into("<I", mode_bytes, 0x38, mode_flags)
        memory = [
            (0x00A489F4, bytes([mode_index])),
            (0x00A48A00, bytes(table)),
            (MODE_ADDR, bytes(mode_bytes)),
            (CAMERA, bytes(patched)),
        ]
        _, _, captured = run(
            read,
            0x004D3C98,
            122,
            registers={"ecx": CAMERA, "fpcw": 0x027F},
            memory=memory,
            capture=[(CAMERA, CAMERA_SIZE)],
        )
        vectors.append({
            "modeIndex": mode_index,
            "hasMode": has_mode,
            "modeFlags": mode_flags,
            "input": bytes(patched).hex(),
            "output": bytes(captured[CAMERA]).hex(),
        })
    write("004D3C98.json", vectors)


def camera_advance_flags_vectors(read):
    """0x004D3EF4: transitions override flags and clears the override request when inactive."""
    flag_cases = [
        (0x000, True),
        (0x002, True),
        (0x100, True),
        (0x080, True),
        (0x040, True),
        (0x8A2, True),
        (0x942, True),
        (0x1C0, True),
        (0x8FF, True),
        (0x000, False),
        (0x002, False),
        (0xFFF, True),
    ]
    vectors = []
    for (flags, has_camera), block in zip(flag_cases, camera_blocks(len(flag_cases), 0x4D3EF4)):
        cam_ptr = CAMERA if has_camera else 0
        memory = [
            (0x00A489FC, struct.pack("<I", flags)),
            (0x00A48A54, struct.pack("<I", cam_ptr)),
            (CAMERA, block),
        ]
        _, _, captured = run(
            read,
            0x004D3EF4,
            187,
            memory=memory,
            capture=[(0x00A489FC, 4), (CAMERA, CAMERA_SIZE)],
        )
        vectors.append({
            "flagsBefore": flags,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
            "hasCamera": has_camera,
            "input": block.hex(),
            "output": bytes(captured[CAMERA]).hex(),
        })
    write("004D3EF4.json", vectors)


def camera_orientation_axes_vectors(read):
    """0x004D3FB0: computes horizontal right and vertical up basis vectors from yaw and pitch angles."""
    generator = random.Random(0x4D3FB0)
    STACK_BUF = 0x20008000
    angle_pairs = [
        (0, 0),
        (0x4000, 0),
        (0, 0x4000),
        (0x8000, 0xC000),
        (0x1234, 0x5678),
    ] + [(generator.randrange(-0x10000, 0x10000), generator.randrange(-0x10000, 0x10000)) for _ in range(15)]
    vectors = []
    for (yaw, pitch), block in zip(angle_pairs, camera_blocks(len(angle_pairs), 0x4D3FB0)):
        patched = bytearray(block)
        struct.pack_into("<ii", patched, 0x190, pitch, yaw)
        memory = [
            (0x00AF0328, struct.pack("<I", STACK_BUF)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (STACK_BUF, bytes(256)),
            (0x00A489DC, bytes(24)),
            (CAMERA, bytes(patched)),
        ]
        _, _, captured = run(
            read,
            0x004D3FB0,
            149,
            registers={"ecx": CAMERA},
            memory=memory,
            capture=[(0x00A489DC, 12), (0x00A489E8, 12)],
        )
        vectors.append({
            "yaw": yaw,
            "pitch": pitch,
            "right": vector3_bits(captured[0x00A489E8]),
            "up": vector3_bits(captured[0x00A489DC]),
        })
    write("004D3FB0.json", vectors)


def camera_snap_vectors(read):
    """0x004D3E90: the camera's current eye and target are set from the desired pair, and the eye is stored again."""
    vectors = []
    for block in camera_blocks(24, 0x4D3E90):
        _, _, captured = run(read, 0x004D3E90, 97, registers={"ecx": CAMERA}, memory=[(CAMERA, block)], capture=[(CAMERA, CAMERA_SIZE)])
        vectors.append({"input": block.hex(), "output": bytes(captured[CAMERA]).hex()})
    write("004D3E90.json", vectors)


def table_record_family_vectors(read):
    """Batch 92: table-record wrappers 0x006B3450/34BC/3528/3594."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_init = b"\xC3"
    stub_inner = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\x31\xC0\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    record_vectors = []
    for entry in (0x006B3450, 0x006B34BC, 0x006B3528, 0x006B3594):
        for index in (0, 3):
            _, _, cap = run(
                read, entry, 0, [index],
                registers={"fpcw": 0x027F},
                memory=[
                    (0x00A954B0, struct.pack("<I", table_addr)),
                    (0x00A954D0, struct.pack("<I", 0x1234)),
                    (table_addr, table_bytes),
                    (0x0080CA60, stub_init),
                    (0x00661FC8, stub_inner),
                    (0x006621B0, stub_inner),
                    (0x00662474, stub_inner),
                    (0x006625CC, stub_inner),
                    (mark_addr, bytes(20)),
                    (fs_base, bytes(8)),
                ],
                capture=[(stack_base - 0x100, 0x140), (mark_addr, 20)],
                fs_base=fs_base,
            )
            mark = cap[mark_addr]
            record_base = struct.unpack_from("<I", mark, 0)[0]
            window = cap[stack_base - 0x100]
            offset = record_base - (stack_base - 0x100)
            record = bytes(window[offset:offset + 0x38])
            record_vectors.append({
                "entry": entry,
                "index": index,
                "tailHex": record[0:12].hex(),
                "floatHex": record[0x0C:0x18].hex(),
                "float4Hex": record[0x24:0x28].hex(),
                "float5Hex": record[0x28:0x2C].hex(),
                "dwordHex": record[0x30:0x34].hex(),
                "innerArg1Hex": mark[0:4].hex(),
                "innerArg2Hex": mark[4:8].hex(),
                "innerDerefHex": mark[8:20].hex(),
            })
    write("006B3450_family.json", record_vectors)


def table_record_swap_vectors(read):
    """Batch 93: the 0x006B360C record wrapper (fifth float from index+5, dword from index+4, block from a second stack byte)."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_init = b"\xC3"
    stub_inner = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\x31\xC0\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    swap_vectors = []
    for index, block_index in ((0, 0), (0, 1), (3, 2), (3, 3)):
        _, _, cap = run(
            read, 0x006B360C, 0, [index, block_index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (0x00A954D0, struct.pack("<I", 0x1234)),
                (table_addr, table_bytes),
                (0x0080CA60, stub_init),
                (0x006622F4, stub_inner),
                (mark_addr, bytes(20)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x140), (mark_addr, 20)],
            fs_base=fs_base,
        )
        mark = cap[mark_addr]
        record_base = struct.unpack_from("<I", mark, 0)[0]
        window = cap[stack_base - 0x100]
        offset = record_base - (stack_base - 0x100)
        record = bytes(window[offset:offset + 0x38])
        swap_vectors.append({
            "entry": 0x006B360C,
            "index": index,
            "blockIndex": block_index,
            "tailHex": record[0:12].hex(),
            "floatHex": record[0x0C:0x18].hex(),
            "float4Hex": record[0x24:0x28].hex(),
            "float5Hex": record[0x28:0x2C].hex(),
            "dwordHex": record[0x30:0x34].hex(),
            "innerArg1Hex": mark[0:4].hex(),
            "innerArg2Hex": mark[4:8].hex(),
            "innerDerefHex": mark[8:20].hex(),
        })
    write("006B360C.json", swap_vectors)


def table_record_writeback_vectors(read):
    """Batch 93: the 0x006B368C record wrapper (inner-conditional float write-back at ret+0xC0..0xC8)."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    obj_addr = 0x40121000
    fs_base = 0x40106000
    stub_init = b"\xC3"
    captures = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 16)
    )
    stub_inner_obj = captures + b"\xB8" + struct.pack("<I", obj_addr) + b"\xC3"
    stub_inner_null = captures + b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    writeback_vectors = []
    for index, stub in ((0, stub_inner_obj), (3, stub_inner_obj), (0, stub_inner_null)):
        _, _, cap = run(
            read, 0x006B368C, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (0x00A954D0, struct.pack("<I", 0x1234)),
                (table_addr, table_bytes),
                (0x0080CA60, stub_init),
                (0x00662798, stub),
                (mark_addr, bytes(20)),
                (obj_addr, bytes(0xD0)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x140), (mark_addr, 20), (obj_addr + 0xC0, 12)],
            fs_base=fs_base,
        )
        mark = cap[mark_addr]
        record_base = struct.unpack_from("<I", mark, 0)[0]
        window = cap[stack_base - 0x100]
        offset = record_base - (stack_base - 0x100)
        record = bytes(window[offset:offset + 0x38])
        writeback_vectors.append({
            "entry": 0x006B368C,
            "index": index,
            "returnsNull": stub is stub_inner_null,
            "tailHex": record[0:12].hex(),
            "floatHex": record[0x0C:0x18].hex(),
            "float4Hex": record[0x24:0x28].hex(),
            "float5Hex": record[0x28:0x2C].hex(),
            "dwordHex": record[0x30:0x34].hex(),
            "innerArg1Hex": mark[0:4].hex(),
            "innerArg2Hex": mark[4:8].hex(),
            "innerDerefHex": mark[8:20].hex(),
            "objFloatsHex": bytes(cap[obj_addr + 0xC0]).hex(),
        })
    write("006B368C.json", writeback_vectors)


def table_record_fixed_vectors(read):
    """Batch 94: the 0x006B3954 record wrapper (four floats, 65536/360 fixed-point int, three raw dwords)."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_init = b"\xC3"
    stub_inner = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x31\xC0\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    fixed_vectors = []
    for index in (0, 3, 5):
        _, _, cap = run(
            read, 0x006B3954, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (0x00A954D0, struct.pack("<I", 0x1234)),
                (table_addr, table_bytes),
                (0x0080CA60, stub_init),
                (0x0065A3B4, stub_inner),
                (mark_addr, bytes(4)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 4)],
            fs_base=fs_base,
        )
        mark = cap[mark_addr]
        record_base = struct.unpack_from("<I", mark, 0)[0]
        window = cap[stack_base - 0x100]
        offset = record_base - (stack_base - 0x100)
        record = bytes(window[offset:offset + 0x48])
        fixed_vectors.append({
            "entry": 0x006B3954,
            "index": index,
            "tailHex": record[0:12].hex(),
            "floatHex": record[0x0C:0x18].hex(),
            "fixedHex": record[0x1C:0x20].hex(),
            "float4Hex": record[0x24:0x28].hex(),
            "dwordHex": record[0x30:0x3C].hex(),
            "innerArg1Hex": mark[0:4].hex(),
        })
    write("006B3954.json", fixed_vectors)


def table_view_floats_vectors(read):
    """Batch 94: the 0x006B3A60 view-offset builder (six floats through the absorbed 0x4D85BC)."""
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_apply = (
        b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 20)
        + b"\x8B\x50\x0C\x89\x15" + struct.pack("<I", mark_addr + 24)
        + b"\x8B\x50\x10\x89\x15" + struct.pack("<I", mark_addr + 28)
        + b"\x8B\x50\x14\x89\x15" + struct.pack("<I", mark_addr + 32)
        + b"\x31\xC0\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    view_vectors = []
    for index in (0, 3):
        _, _, cap = run(
            read, 0x006B3A60, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x004D85BC, stub_apply),
                (mark_addr, bytes(36)),
                (fs_base, bytes(8)),
            ],
            capture=[(mark_addr, 36)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        view_vectors.append({
            "entry": 0x006B3A60,
            "index": index,
            "innerArg1Hex": mark[8:12].hex(),
            "innerArg2Hex": mark[0:4].hex(),
            "innerArg3Hex": mark[4:8].hex(),
            "eyeTargetHex": mark[12:36].hex(),
        })
    write("006B3A60.json", view_vectors)


def table_selection_reset_vectors(read):
    """Batch 94: the 0x006B3AF4/0x006B3B00 selection-id resets."""
    fs_base = 0x40106000
    cell_a = 0xA95F68
    cell_b = 0xA95F6C
    reset_vectors = []
    for entry, cell in ((0x006B3AF4, cell_a), (0x006B3B00, cell_b)):
        _, _, cap = run(
            read, entry, 0, [],
            memory=[
                (cell, struct.pack("<I", 0x1234)),
                (fs_base, bytes(8)),
            ],
            capture=[(cell, 4)],
            fs_base=fs_base,
        )
        reset_vectors.append({
            "entry": entry,
            "cellHex": bytes(cap[cell]).hex(),
        })
    write("006B3AF4_family.json", reset_vectors)


def table_teardown_vectors(read):
    """Batch 95: the 0x006B3B0C/0x006B3B64 teardown submitters."""
    stack_base = STACK
    mark_addr = 0x40119000
    mark2_addr = 0x40123000
    slot_addr = 0x40124000
    fs_base = 0x40106000
    stub_lookup = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    )
    stub_lookup_none = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x31\xC0\xC3"
    )
    stub_submit = (
        b"\x89\x0D" + struct.pack("<I", mark2_addr) + b"\x31\xC0\xC3"
    )
    stub_release = (
        b"\x89\x0D" + struct.pack("<I", mark2_addr + 8)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark2_addr + 12)
        + b"\x31\xC0\xC2\x04\x00"
    )
    teardown_vectors = []
    for entry, id_value, target_value, lookup in (
        (0x006B3B0C, 0x1111, 0x1111, stub_lookup),
        (0x006B3B0C, 0x1111, 0x2222, stub_lookup),
        (0x006B3B0C, 0x1111, 0x2222, stub_lookup_none),
        (0x006B3B64, 0x3333, 0x4444, stub_lookup),
        (0x006B3B64, 0x3333, 0x4444, stub_lookup_none),
    ):
        _, _, cap = run(
            read, entry, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", id_value)),
                (0x00A954D0, struct.pack("<I", 0x5A5A5A5A)),
                (0x00A9C4F4, struct.pack("<I", target_value)),
                (0x0068D5A8, lookup),
                (0x00800518, stub_submit),
                (0x00770D30, stub_release),
                (mark_addr, bytes(4)),
                (mark2_addr, bytes(16)),
                (slot_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x140), (mark_addr, 4), (mark2_addr, 16)],
            fs_base=fs_base,
        )
        mark2 = bytes(cap[mark2_addr])
        record_base = struct.unpack_from("<I", mark2, 0)[0]
        window = cap[stack_base - 0x100]
        record_hex = ""
        if record_base:
            offset = record_base - (stack_base - 0x100)
            record_hex = bytes(window[offset:offset + 8]).hex()
        slot_ptr, release_arg = struct.unpack_from("<II", mark2, 8)
        teardown_vectors.append({
            "entry": entry,
            "idHex": struct.pack("<I", id_value).hex(),
            "targetHex": struct.pack("<I", target_value).hex(),
            "found": lookup is stub_lookup,
            "idSeenHex": bytes(cap[mark_addr]).hex(),
            "recordHex": record_hex,
            "slotHex": struct.pack("<I", slot_ptr).hex(),
            "releaseArgHex": struct.pack("<I", release_arg).hex(),
        })
    write("006B3B0C_family.json", teardown_vectors)


def table_selection_change_vectors(read):
    """Batch 96: the 0x006B3BB8/0x006B3CB4 selection-change submitters."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    fs_base = 0x40106000
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_frame = b"\xC3"
    stub_resolve = b"\xB8\x34\x12\x00\x00\xC3"
    stub_query = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\xC7\x40\x10\x78\x56\x34\x12"
        + b"\xB8\x03\x00\x00\x00"
        + b"\xC2\x04\x00"
    )
    stub_submit = b"\x89\x0D" + struct.pack("<I", mark_addr + 8) + b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    change_vectors = []
    for entry, src, dst, lookup in (
        (0x006B3BB8, 0, 4, stub_lookup),
        (0x006B3BB8, 3, 5, stub_lookup),
        (0x006B3BB8, 0, 4, stub_lookup_none),
        (0x006B3CB4, 0, 6, stub_lookup),
        (0x006B3CB4, 1, 7, stub_lookup),
    ):
        _, _, cap = run(
            read, entry, 0, [src, dst],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A9C4F4, struct.pack("<I", 0x2222)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0068D5A8, lookup),
                (0x005D6A3C, stub_frame),
                (0x005E3AAC, stub_resolve),
                (0x0068EC44, stub_query),
                (0x00800518, stub_submit),
                (mark_addr, bytes(16)),
                (slot_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 16), (table_addr, 56)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        frame_base = struct.unpack_from("<I", mark, 4)[0]
        record_base = struct.unpack_from("<I", mark, 8)[0]
        window = cap[stack_base - 0x100]
        record_hex = ""
        if record_base:
            offset = record_base - (stack_base - 0x100)
            record_hex = bytes(window[offset:offset + 0x18]).hex()
        slot_ptr = struct.unpack_from("<I", mark, 0)[0]
        final_table = bytes(cap[table_addr])
        change_vectors.append({
            "entry": entry,
            "srcIndex": src,
            "targetIndex": dst,
            "found": lookup is stub_lookup,
            "idHex": struct.pack("<I", 0x1234).hex(),
            "frameTenHex": "78563412",
            "recordHex": record_hex,
            "slotHex": struct.pack("<I", slot_ptr).hex(),
            "tableSlotHex": final_table[dst * 4 : dst * 4 + 4].hex(),
        })
    write("006B3BB8_family.json", change_vectors)


def table_query_bytes_vectors(read):
    """Batch 97: the 0x006B3E30 query chain (12-byte frame into the table, movsx at +7/+9/+11)."""
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    entry_addr = 0x40125000
    subject_addr = 0x40126000
    fs_base = 0x40106000
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_query = b"\xB8" + struct.pack("<I", entry_addr) + b"\xC2\x04\x00"
    stub_query_none = b"\x31\xC0\xC2\x04\x00"
    stub_resolve = b"\xB8" + struct.pack("<I", subject_addr) + b"\xC3"
    stub_resolve_none = b"\x31\xC0\xC3"
    stub_build = (
        b"\x8B\x44\x24\x04"
        + b"\xC7\x00\x7F\x80\x81\x82"
        + b"\xC7\x40\x04\x83\x84\x85\x86"
        + b"\xC7\x40\x08\x87\x88\x89\x8A"
        + b"\x31\xC0\xC2\x04\x00"
    )
    stub_notify = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x31\xC0\xC2\x08\x00"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    query_vectors = []
    for value, dst, lookup, query, resolve in (
        (0, 4, stub_lookup, stub_query, stub_resolve),
        (1, 0xF0, stub_lookup, stub_query_none, stub_resolve),
        (1, 0xF1, stub_lookup, stub_query, stub_resolve_none),
        (1, 0xF2, stub_lookup_none, stub_query, stub_resolve),
        (2, 0xFF, stub_lookup, stub_query, stub_resolve),
    ):
        _, _, cap = run(
            read, 0x006B3E30, 0, [value, dst],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A9C4F4, struct.pack("<I", 0x2222)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0068D5A8, lookup),
                (0x006A6A60, query),
                (0x006A60DC, resolve),
                (0x005C425C, stub_build),
                (0x0068EE54, stub_notify),
                (mark_addr, bytes(8)),
                (slot_addr, bytes(8)),
                (entry_addr, bytes(8)),
                (subject_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(mark_addr, 8), (table_addr, 0x400)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        table_after = bytes(cap[table_addr])
        spread = "" if dst == 0xFF else table_after[dst * 4 : dst * 4 + 48].hex()
        query_vectors.append({
            "entry": 0x006B3E30,
            "value": value,
            "targetIndex": dst,
            "mode": "full" if lookup is stub_lookup and query is stub_query and resolve is stub_resolve else ("slotNull" if lookup is stub_lookup_none else ("entryNull" if query is stub_query_none else "resolveNull")),
            "notifyHex": mark.hex(),
            "tableSlotHex": table_after[dst * 4 : dst * 4 + 4].hex(),
            "spreadHex": spread,
        })
    write("006B3E30.json", query_vectors)


def table_query_frame_vectors(read):
    """Batch 98: the 0x006B3F94 query chain (ctor'd frame with three table bytes through 0x6A4E50)."""
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    entry_addr = 0x40125000
    subject_addr = 0x40126000
    fs_base = 0x40106000
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_frame = b"\xC3"
    stub_query = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\xB8" + struct.pack("<I", entry_addr) + b"\xC2\x04\x00"
    )
    stub_query_none = b"\x31\xC0\xC2\x04\x00"
    stub_resolve = b"\xB8" + struct.pack("<I", subject_addr) + b"\xC3"
    stub_resolve_none = b"\x31\xC0\xC3"
    stub_build = (
        b"\x8B\x44\x24\x04"
        + b"\xC7\x00\x7F\x80\x81\x82"
        + b"\xC7\x40\x04\x83\x84\x85\x86"
        + b"\xC7\x40\x08\x87\x88\x89\x8A"
        + b"\x31\xC0\xC2\x04\x00"
    )
    stub_notify = (
        b"\x89\x0D" + struct.pack("<I", mark_addr + 20)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 24)
        + b"\x31\xC0\xC2\x08\x00"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    query_vectors = []
    for value, dst, lookup, query, resolve in (
        (0, 4, stub_lookup, stub_query, stub_resolve),
        (5, 0xF0, stub_lookup, stub_query, stub_resolve_none),
        (5, 0xF1, stub_lookup, stub_query, stub_resolve_none),
        (5, 0xF2, stub_lookup_none, stub_query, stub_resolve),
        (2, 0xFF, stub_lookup, stub_query, stub_resolve),
    ):
        _, _, cap = run(
            read, 0x006B3F94, 0, [value, dst],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A9C4F4, struct.pack("<I", 0x2222)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0068D5A8, lookup),
                (0x005D6A3C, stub_frame),
                (0x006A4E50, query),
                (0x006A60DC, resolve),
                (0x005C425C, stub_build),
                (0x0068EE54, stub_notify),
                (mark_addr, bytes(28)),
                (slot_addr, bytes(8)),
                (entry_addr, bytes(8)),
                (subject_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(mark_addr, 28), (table_addr, 0x400)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        table_after = bytes(cap[table_addr])
        spread = "" if dst == 0xFF else table_after[dst * 4 : dst * 4 + 48].hex()
        query_vectors.append({
            "entry": 0x006B3F94,
            "value": value,
            "targetIndex": dst,
            "mode": "full" if lookup is stub_lookup and query is stub_query and resolve is stub_resolve else ("slotNull" if lookup is stub_lookup_none else ("entryNull" if query is stub_query_none else "resolveNull")),
            "querySlotHex": mark[0:4].hex(),
            "queryFrameHex": mark[8:20].hex(),
            "notifyHex": mark[20:28].hex(),
            "tableSlotHex": table_after[dst * 4 : dst * 4 + 4].hex(),
            "spreadHex": spread,
        })
    write("006B3F94.json", query_vectors)


def table_resolve_entry_vectors(read):
    """Batch 99: the 0x006B4120/0x006B41EC resolve chains (id from resolved+0xD8)."""
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    entry_addr = 0x40125000
    subject_addr = 0x40126000
    fs_base = 0x40106000
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_frame = b"\xC3"
    stub_query = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x04"
        + b"\x8B\x00\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\xB8" + struct.pack("<I", entry_addr) + b"\xC2\x04\x00"
    )
    stub_query_none = b"\x31\xC0\xC2\x04\x00"
    stub_resolve = (
        b"\xB8" + struct.pack("<I", subject_addr)
        + b"\xC7\x80\xD8\x00\x00\x00\x34\x12\xCD\xAB"
        + b"\xC3"
    )
    stub_resolve_none = b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    resolve_vectors = []
    for entry, src, dst, lookup, query, resolve in (
        (0x006B4120, 4, 8, stub_lookup, stub_query, stub_resolve),
        (0x006B4120, 5, 9, stub_lookup, stub_query_none, stub_resolve),
        (0x006B4120, 6, 10, stub_lookup, stub_query, stub_resolve_none),
        (0x006B4120, 7, 11, stub_lookup_none, stub_query, stub_resolve),
        (0x006B41EC, 0, 8, stub_lookup, stub_query, stub_resolve),
        (0x006B41EC, 3, 9, stub_lookup, stub_query_none, stub_resolve),
        (0x006B41EC, 1, 10, stub_lookup, stub_query, stub_resolve_none),
        (0x006B41EC, 2, 11, stub_lookup_none, stub_query, stub_resolve),
    ):
        args = [src, dst]
        _, _, cap = run(
            read, entry, 0, args,
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A9C4F4, struct.pack("<I", 0x2222)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0068D5A8, lookup),
                (0x005D6A3C, stub_frame),
                (0x006A4E50, query),
                (0x006A60DC, resolve),
                (mark_addr, bytes(8)),
                (slot_addr, bytes(8)),
                (entry_addr, bytes(8)),
                (subject_addr, bytes(0xE0)),
                (fs_base, bytes(8)),
            ],
            capture=[(mark_addr, 8), (table_addr, 0x400)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        table_after = bytes(cap[table_addr])
        resolve_vectors.append({
            "entry": entry,
            "srcIndex": src,
            "targetIndex": dst,
            "mode": "full" if lookup is stub_lookup and query is stub_query and resolve is stub_resolve else ("slotNull" if lookup is stub_lookup_none else ("entryNull" if query is stub_query_none else "resolveNull")),
            "querySlotHex": mark[0:4].hex(),
            "queryFrameHex": mark[4:8].hex(),
            "tableSlotHex": table_after[dst * 4 : dst * 4 + 4].hex(),
        })
    write("006B4120_family.json", resolve_vectors)


def table_small_actions_vectors(read):
    """Batch 100: the small global/record/slot-action wrappers 0x006B42FC..0x006B44E0."""
    stack_base = STACK
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_submit = b"\x89\x0D" + struct.pack("<I", mark_addr) + b"\x31\xC0\xC3"
    stub_action_a = b"\x89\x0D" + struct.pack("<I", mark_addr + 4) + b"\xC3"
    stub_action_b = b"\x89\x0D" + struct.pack("<I", mark_addr + 8) + b"\xC3"
    stub_lookup = b"\xB8" + struct.pack("<I", 0x40124000) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    small_vectors = []
    for entry, found in (
        (0x006B42FC, False),
        (0x006B430C, False),
        (0x006B43E8, False),
        (0x006B44E0, False),
        (0x006B4468, True),
        (0x006B4468, False),
        (0x006B4490, True),
        (0x006B4490, False),
    ):
        lookup = stub_lookup if found else stub_lookup_none
        _, _, cap = run(
            read, entry, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", 0x3333)),
                (0x00A954D0, struct.pack("<I", 0x5A5A5A5A)),
                (0x00A9C4F4, struct.pack("<I", 0x2222)),
                (0x00AAFCA0, struct.pack("<I", 0x777)),
                (0x00A8EBA4, struct.pack("<I", 7)),
                (0x00A8F744, struct.pack("<I", 7)),
                (0x0068D5A8, lookup),
                (0x008003E0, stub_submit),
                (0x006904F4, stub_action_a),
                (0x00690514, stub_action_b),
                (0x00690520, stub_action_a),
                (0x00690504, stub_action_b),
                (mark_addr, bytes(12)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x140), (mark_addr, 12),
                     (0x00A8EBA4, 4), (0x00A8F744, 4)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        record_base = struct.unpack_from("<I", mark, 0)[0]
        window = cap[stack_base - 0x100]
        record_hex = ""
        if record_base:
            length = 16 if entry == 0x006B43E8 else 12
            offset = record_base - (stack_base - 0x100)
            record_hex = bytes(window[offset : offset + length]).hex()
        small_vectors.append({
            "entry": entry,
            "found": found,
            "cellAHex": bytes(cap[0x00A8EBA4]).hex(),
            "cellBHex": bytes(cap[0x00A8F744]).hex(),
            "recordHex": record_hex,
            "firstFired": struct.unpack_from("<I", mark, 4)[0] != 0,
            "secondFired": struct.unpack_from("<I", mark, 8)[0] != 0,
        })
    write("006B42FC_family.json", small_vectors)


def table_span_wrappers_vectors(read):
    """Batch 101: the wrappers 0x006B450C..0x006B48C0 (view floats, byte query flag, records, flags, position ints, span dispatch)."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    cell_a = 0x9C9558
    cell_b = 0xAAFBD0
    fs_base = 0x40106000
    stub_submit = b"\x89\x0D" + struct.pack("<I", mark_addr) + b"\x31\xC0\xC3"
    stub_frame = b"\xC3"
    stub_query_cap_true = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x40\x04\xA3" + struct.pack("<I", mark_addr + 12)
        + b"\xB8\x01\x00\x00\x00\xC3"
    )
    stub_query_cap_false = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x40\x04\xA3" + struct.pack("<I", mark_addr + 12)
        + b"\x31\xC0\xC3"
    )
    stub_view = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x8B\x54\x24\x08\x89\x15" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\x8B\x44\x24\x08\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 20)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 24)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 28)
        + b"\x31\xC0\xC3"
    )
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_dispatch = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x44\x24\x14\xA3" + struct.pack("<I", mark_addr + 16)
        + b"\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    slot_floats = struct.pack("<3f", 1.5, -2.25, 100.75)
    span_vectors = []
    cases = (
        (0x006B450C, (0, stub_view), (3, stub_view)),
        (0x006B45C8, (0, 8, stub_query_cap_true), (3, 9, stub_query_cap_false), (5, 10, stub_query_cap_true)),
        (0x006B4668, (0,)),
        (0x006B46A0, (0,)),
        (0x006B46AC, (0,)),
        (0x006B46E0, (0,), (5,)),
        (0x006B47E8, (4, 0, stub_lookup), (8, 1, stub_lookup_none)),
        (0x006B48A8, (0,)),
        (0x006B48B4, (0,)),
        (0x006B48C0, (0, stub_dispatch), (5, stub_dispatch)),
    )
    for entry, *variants in cases:
        for variant in variants:
            memory = [
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x00A954CC, struct.pack("<I", 0x3333)),
                (0x00A954D0, struct.pack("<I", 0x5A5A5A5A)),
                (0x00AAFC80, struct.pack("<I", 0x777)),
                (cell_a, struct.pack("<I", 7)),
                (cell_b, struct.pack("<I", 7)),
                (mark_addr, bytes(64)),
                (slot_addr, bytes(0x48)),
                (slot_addr + 0x38, slot_floats),
                (fs_base, bytes(8)),
                (0x008003E0, stub_submit),
                (0x005D6A3C, stub_frame),
                (0x006A4E50, stub_query_cap_true),
            ]
            args = []
            if entry == 0x006B450C:
                index, view_stub = variant
                memory.append((0x004D5D48, view_stub))
                args = [index]
            elif entry == 0x006B45C8:
                src, dst, query_stub = variant
                memory.append((0x006C9294, query_stub))
                args = [src, dst]
            elif entry == 0x006B46E0:
                args = [variant[0]]
            elif entry == 0x006B47E8:
                dst, id_index, lookup = variant
                memory.append((0x0068D5A8, lookup))
                args = [dst, id_index]
            elif entry == 0x006B48C0:
                index, dispatch_stub = variant
                memory.append((0x006BA474, dispatch_stub))
                args = [index]
            if entry == 0x006B5684 and evaluate is stub_query_obj_none:
                memory.append((0x004DAA98, stub_query_obj_none))
            _, _, cap = run(
                read, entry, 0, args,
                registers={"fpcw": 0x027F},
                memory=memory,
                capture=[(stack_base - 0x100, 0x180), (mark_addr, 64), (table_addr, 0x400), (cell_a, 4), (cell_b, 4)],
                fs_base=fs_base,
            )
            mark = bytes(cap[mark_addr])
            table_after = bytes(cap[table_addr])
            vector = {"entry": entry}
            if entry == 0x006B450C:
                floats = struct.unpack_from("<6f", mark, 8)
                vector.update({
                    "index": variant[0],
                    "eyeTargetHex": mark[8:32].hex(),
                    "eyeSeen": [round(floats[0], 2), round(floats[1], 2), round(floats[2], 2)],
                    "targetSeen": [round(floats[3], 2), round(floats[4], 2), round(floats[5], 2)],
                })
            elif entry == 0x006B45C8:
                src, dst = variant[0], variant[1]
                vector.update({
                    "srcIndex": src,
                    "targetIndex": dst,
                    "queryFrameHex": mark[8:16].hex(),
                    "tableSlotHex": table_after[dst * 4 : dst * 4 + 4].hex(),
                })
            elif entry == 0x006B4668:
                record_base = struct.unpack_from("<I", mark, 0)[0]
                vector["recordHex"] = bytes(window_slice(cap, stack_base, record_base, 16)).hex() if record_base else ""
            elif entry == 0x006B46E0:
                record_base = struct.unpack_from("<I", mark, 0)[0]
                vector["index"] = variant[0]
                vector["recordHex"] = bytes(window_slice(cap, stack_base, record_base, 12)).hex() if record_base else ""
            elif entry == 0x006B47E8:
                dst, id_index = variant[0], variant[1]
                ints = struct.unpack_from("<3i", table_after, dst * 4)
                vector.update({
                    "targetIndex": dst,
                    "idIndex": id_index,
                    "found": lookup is stub_lookup,
                    "intSpreadHex": table_after[dst * 4 : dst * 4 + 12].hex(),
                    "intsSeen": list(ints),
                })
            elif entry in (0x006B48A8, 0x006B48B4):
                vector["flagHex"] = bytes(cap[cell_b]).hex()
            elif entry in (0x006B46A0, 0x006B46AC):
                vector["flagHex"] = bytes(cap[cell_a]).hex()
            elif entry == 0x006B48C0:
                args_seen = struct.unpack_from("<5i", mark, 0)
                vector.update({
                    "index": variant[0],
                    "dispatchHex": mark[0:20].hex(),
                    "argsSeen": list(args_seen),
                })
            span_vectors.append(vector)
    write("006B450C_family.json", span_vectors)


def window_slice(cap, stack_base, address, length):
    window = cap[stack_base - 0x100]
    offset = address - (stack_base - 0x100)
    return window[offset : offset + length]


def table_palette_select_vectors(read):
    """Batch 102: the 0x006B4994 palette selector (18-dword palette, state block fill)."""
    palette_addr = 0x969740
    state_addr = 0xAC9D4C
    fs_base = 0x40106000
    palette_values = [(index + 1) * 0x11 for index in range(18)]
    palette_bytes = b"".join(struct.pack("<I", value) for value in palette_values)
    palette_vectors = []
    for selection in (0, 5, 17, 18, 0x22):
        _, _, cap = run(
            read, 0x006B4994, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", selection)),
                (palette_addr, palette_bytes),
                (state_addr, bytes([0xAA]) * 0x24),
                (fs_base, bytes(8)),
            ],
            capture=[(state_addr, 0x24)],
            fs_base=fs_base,
        )
        state = struct.unpack_from("<9i", bytes(cap[state_addr]), 0)
        palette_vectors.append({
            "selection": selection,
            "stateHex": bytes(cap[state_addr]).hex(),
            "stateSeen": list(state),
        })
    write("006B4994.json", palette_vectors)


def table_stream_span_vectors(read):
    """Batch 103: the 0x006B4908 stream span opcode over the 0x6BA474 set-slot-action primitive."""
    stack_base = STACK
    mark_addr = 0x40119000
    cursor_addr = 0xA954A4
    buffer_ptr_addr = 0xA954A8
    buffer_addr = 0x40127000
    kinds_addr = 0xA95628
    fs_base = 0x40106000
    buffer_hex = "000502112e991122"
    stub_submit = (
        b"\x89\x0D" + struct.pack("<I", mark_addr + 20)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 24)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 28)
        + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", mark_addr + 32)
        + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", mark_addr + 36)
        + b"\xB8\x34\x12\x00\x00\xC3"
    )
    stream_vectors = []
    for cursor, buffer_hex in ((0, "000502112e991122"), (1, "000502112e991122"), (0, "000500112e991111"), (0, "000501112e991111"), (0, "000503112e991111")):
        eax, _, cap = run(
            read, 0x006B4908, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (cursor_addr, struct.pack("<I", cursor)),
                (buffer_ptr_addr, struct.pack("<I", 0x40127000)),
                (0x40127000, bytes.fromhex(buffer_hex)),
                (kinds_addr, bytes([0x11]) * 36),
                (0x0080C248, stub_submit),
                (mark_addr, bytes(40)),
                (fs_base, bytes(8)),
            ],
            capture=[(mark_addr, 40), (cursor_addr, 4), (kinds_addr, 36)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        stream_vectors.append({
            "cursor": cursor,
            "bufferHex": buffer_hex,
            "cursorAfterHex": bytes(cap[cursor_addr]).hex(),
            "resultHex": struct.pack("<I", eax & 0xFFFFFFFF).hex(),
            "submitArgHex": mark[24:40].hex(),
            "submitted": mark[20:24] != b"\x00\x00\x00\x00",
            "flagsHex": bytes(cap[kinds_addr]).hex(),
        })
    write("006B4908.json", stream_vectors)


def table_bytes_for_id_vectors(read):
    """Batch 104: the 0x006B4BF4 query (6-byte frame from table[dst+3..dst+8], id returned)."""
    stack_base = STACK
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_frame = b"\xC3"
    stub_resolve_true = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\xB8\x34\x12\x00\x00\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\xC3"
    )
    stub_resolve_false = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x31\xC0\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    id_vectors = []
    for dst, resolve in ((0, stub_resolve_true), (5, stub_resolve_true), (0x30, stub_resolve_false), (0, stub_resolve_false)):
        _, _, cap = run(
            read, 0x006B4BF4, 0, [dst],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A9C4F4, struct.pack("<I", 0x2222)),
                (0x00A954B0, struct.pack("<I", 0x4011D000)),
                (0x4011D000, table_bytes),
                (0x005D6A3C, stub_frame),
                (0x005E3AAC, resolve),
                (mark_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        window = cap[stack_base - 0x100]
        frame = bytes(window[0xA4 : 0xAA])
        id_vectors.append({
            "entry": 0x006B4BF4,
            "targetIndex": dst,
            "frameHex": frame.hex(),
            "idHex": mark[4:8].hex(),
        })
    write("006B4BF4.json", id_vectors)


def table_state_span_vectors(read):
    """Batch 105: the kind 5/3 record pair 0x006B4DE4/0x006B4E30 and the float accumulators 0x006B4F34/0x006B4FA4."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    fs_base = 0x40106000
    stub_submit = b"\x89\x0D" + struct.pack("<I", mark_addr) + b"\x31\xC0\xC3"
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    span_vectors = []
    for entry, index, lookup in (
        (0x006B4DE4, 0, stub_lookup),
        (0x006B4E30, 0, stub_lookup),
        (0x006B4F34, 0, stub_lookup),
        (0x006B4F34, 3, stub_lookup_none),
        (0x006B4FA4, 0, stub_lookup),
        (0x006B4FA4, 3, stub_lookup_none),
    ):
        args = [] if entry in (0x006B4DE4, 0x006B4E30) else [index]
        memory = [
            (0x00A954CC, struct.pack("<I", 0x3333)),
            (0x00A954D0, struct.pack("<I", 0x5A5A5A5A)),
            (0x00A9C4F4, struct.pack("<I", 0x2222)),
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, table_bytes),
            (0x0068D5A8, lookup),
            (0x008003E0, stub_submit),
            (mark_addr, bytes(8)),
            (slot_addr, bytes(0x6BC)),
            (fs_base, bytes(8)),
        ]
        if entry == 0x006B4F34:
            memory.append((slot_addr + 0x6A0, struct.pack("<3f", 10.0, 20.0, 30.0)))
        if entry == 0x006B4FA4:
            memory.append((slot_addr + 0x6AC, struct.pack("<3f", 10.0, 20.0, 30.0)))
        capture_offset = 0x6A0 if entry == 0x006B4F34 else 0x6AC
        _, _, cap = run(
            read, entry, 0, args,
            registers={"fpcw": 0x027F},
            memory=memory,
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8), (slot_addr + capture_offset, 12)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        vector = {"entry": entry, "index": index}
        if entry in (0x006B4DE4, 0x006B4E30):
            record_base = struct.unpack_from("<I", mark, 0)[0]
            vector["recordHex"] = bytes(window_slice(cap, stack_base, record_base, 12)).hex() if record_base else ""
        else:
            floats = struct.unpack_from("<3f", bytes(cap[slot_addr + capture_offset]), 0)
            vector["slotFloatsHex"] = bytes(cap[slot_addr + capture_offset]).hex()
            vector["floatsSeen"] = [round(value, 2) for value in floats]
            vector["found"] = lookup is stub_lookup
        span_vectors.append(vector)
    write("006B4DE4_family.json", span_vectors)


def table_selection_copies_vectors(read):
    """Batch 106: the selection-copy/flag wrappers 0x006B52EC..0x006B5350 and the word-frame query 0x006B536C."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_frame = b"\xC3"
    stub_query = (
        b"\x8B\x54\x24\x08\x89\x15" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 8)
        + b"\x31\xC0\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    copy_vectors = []
    cases = (
        (0x006B52EC, (0,)),
        (0x006B5314, (0,)),
        (0x006B5320, (0,)),
        (0x006B532C, (0,), (1,)),
        (0x006B5338, (0,)),
        (0x006B5344, (0,), (1,)),
        (0x006B5350, (0,)),
        (0x006B536C, (0,), (3,)),
    )
    for entry, *variants in cases:
        for variant in variants:
            memory = [
                (0x00A954CC, struct.pack("<I", 0x3333)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x00A95520, bytes(4)),
                (0x00A114AC, bytes(4)),
                (0x00AAFC94, bytes(4)),
                (0x00A8FCB4, struct.pack("<I", 7)),
                (0x00AAFC90, struct.pack("<I", 7)),
                (0x005D6A3C, stub_frame),
                (0x005CA9C8, stub_query),
                (mark_addr, bytes(12)),
                (fs_base, bytes(8)),
            ]
            args = []
            if entry == 0x006B536C:
                args = [variant[0]]
            _, _, cap = run(
                read, entry, 0, args,
                registers={"fpcw": 0x027F},
                memory=memory,
                capture=[(stack_base - 0x100, 0x180), (mark_addr, 12),
                         (0x00A95520, 4), (0x00A114AC, 4), (0x00AAFC94, 4), (0x00A8FCB4, 4), (0x00AAFC90, 4)],
                fs_base=fs_base,
            )
            mark = bytes(cap[mark_addr])
            vector = {"entry": entry}
            if entry == 0x006B52EC:
                vector["valueHex"] = bytes(cap[0x00A95520][:1]).hex()
            elif entry == 0x006B5314:
                vector["valueHex"] = bytes(cap[0x00A114AC]).hex()
            elif entry == 0x006B5320:
                vector["valueHex"] = bytes(cap[0x00AAFC94]).hex()
            elif entry in (0x006B532C, 0x006B5338):
                vector["valueHex"] = bytes(cap[0x00A8FCB4]).hex()
            elif entry in (0x006B5344, 0x006B5350):
                vector["valueHex"] = bytes(cap[0x00AAFC90]).hex()
            else:
                word = struct.unpack_from("<I", mark, 0)[0]
                frame_base = struct.unpack_from("<I", mark, 4)[0]
                window = cap[stack_base - 0x100]
                offset = frame_base - (stack_base - 0x100)
                frame = bytes(window[offset : offset + 4])
                vector.update({
                    "index": variant[0],
                    "wordHex": struct.pack("<I", word & 0xFFFF).hex(),
                    "frameHex": frame.hex(),
                })
            copy_vectors.append(vector)
    write("006B52EC_family.json", copy_vectors)


def table_compound_query_vectors(read):
    """Batch 106b: the 0x006B5424/5430 wrappers and the compound query chains 0x006B54F4/0x006B5684."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    word_span_addr = 0xA94AD8
    byte_cell_addr = 0xA95526
    id_cell_addr = 0xA114AC
    alt_cell_addr = 0xAAFC94
    gate_cell_addr = 0xA8FCB4
    lock_cell_addr = 0xAAFC90
    fs_base = 0x40106000
    stub_frame = b"\xC3"
    stub_submit = b"\x89\x0D" + struct.pack("<I", mark_addr) + b"\x31\xC0\xC3"
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_ctor = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 8)
        + b"\x31\xC0\xC2\x08\x00"
    )
    stub_evaluate = b"\xB8\x01\x00\x00\x00\xC3"
    stub_evaluate_zero = b"\x31\xC0\xC3"
    stub_query_frame = (
        b"\x89\x0D" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x44\x24\x08\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\xB8\x03\x00\x00\x00\xC2\x04\x00"
    )
    stub_commit = (
        b"\x89\x0D" + struct.pack("<I", mark_addr + 20)
        + b"\x8B\x44\x24\x08\x89\x15" + struct.pack("<I", mark_addr + 24)
        + b"\x31\xC0\xC2\x04\x00"
    )
    stub_read_byte = b"\xB8\x5A\x00\x00\x00\xC3"
    stub_query_obj = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 28)
        + b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    )
    stub_query_obj_none = b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    compound_vectors = []
    for entry, dst, lookup, evaluate in (
        (0x006B5424, 0, stub_lookup, stub_evaluate),
        (0x006B5430, 0, stub_lookup, stub_evaluate),
        (0x006B54F4, 4, stub_lookup, stub_evaluate),
        (0x006B54F4, 9, stub_lookup, stub_evaluate_zero),
        (0x006B54F4, 10, stub_lookup_none, stub_evaluate),
        (0x006B5684, 4, stub_lookup, stub_evaluate),
        (0x006B5684, 9, stub_lookup, stub_evaluate),
        (0x006B5684, 10, stub_lookup, stub_query_obj_none),
    ):
        args = [] if entry in (0x006B5424, 0x006B5430) else [dst]
        memory = [
            (0x00A954CC, struct.pack("<I", 0x2222)),
            (0x00A954D0, struct.pack("<I", 1)),
            (0x00A954D4, struct.pack("<I", 0x7777)),
            (0x00A9C4F4, struct.pack("<I", 0x2222)),
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, table_bytes),
            (0x0068D5A8, lookup),
            (0x005D6A3C, stub_frame),
            (0x005D6464, stub_ctor),
            (0x005D66C0, evaluate),
            (0x0068EC44, stub_query_frame),
            (0x0068F3CC, stub_commit),
            (0x006BD288, stub_read_byte),
            (0x004DAA98, stub_query_obj_none if evaluate is stub_query_obj_none else stub_query_obj),
            (0x00A95A8C, struct.pack("<I", 0x40127000)),
            (0x40127000, bytes(8)),
            (word_span_addr, bytes([0x5A]) * 16),
            (byte_cell_addr, bytes(1)),
            (id_cell_addr, bytes(4)),
            (alt_cell_addr, bytes(4)),
            (gate_cell_addr, struct.pack("<I", 7)),
            (lock_cell_addr, struct.pack("<I", 7)),
            (mark_addr, bytes(40)),
            (slot_addr, bytes(8)),
            (fs_base, bytes(8)),
        ]
        capture = [(stack_base - 0x100, 0x180), (mark_addr, 40)]
        if entry == 0x006B5424:
            capture.append((byte_cell_addr, 1))
        if entry == 0x006B5430:
            capture.append((word_span_addr, 16))
        if entry == 0x006B5684:
            capture.append((table_addr + dst * 4, 4))
        _, _, cap = run(
            read, entry, 0, args,
            registers={"fpcw": 0x027F},
            memory=memory,
            capture=capture,
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        vector = {"entry": entry, "targetIndex": dst}
        if entry == 0x006B5424:
            vector["byteCellHex"] = bytes(cap[byte_cell_addr]).hex()
        elif entry == 0x006B5430:
            vector["wordSpanHex"] = bytes(cap[word_span_addr]).hex()
        elif entry == 0x006B54F4:
            frame_base = struct.unpack_from("<I", mark, 0)[0]
            window = cap[stack_base - 0x100]
            frame_offset = frame_base - (stack_base - 0x100)
            vector["frameHex"] = bytes(window[frame_offset : frame_offset + 8]).hex() if frame_base else ""
            vector["found"] = lookup is stub_lookup
            vector["ctorThisHex"] = mark[0:4].hex()
            vector["ctorArgEbpHex"] = mark[4:8].hex()
            vector["ctorArgEdiHex"] = mark[8:12].hex()
            vector["evaluateFrameHex"] = mark[12:16].hex()
            vector["querySlotHex"] = mark[16:20].hex()
            vector["queryFrameHex"] = mark[20:24].hex()
            vector["commitSlotHex"] = mark[24:28].hex()
            vector["commitFrameHex"] = mark[28:32].hex()
        else:
            query_frame = struct.unpack_from("<I", mark, 28)[0]
            window = cap[stack_base - 0x100]
            frame_offset = query_frame - (stack_base - 0x100)
            vector["queryFrameHex"] = bytes(window[frame_offset : frame_offset + 8]).hex() if query_frame else ""
            vector["queryFound"] = evaluate is not stub_query_obj_none
            vector["tableSlotHex"] = bytes(cap[table_addr + dst * 4]).hex()
        compound_vectors.append(vector)
    write("006B5424_family.json", compound_vectors)


def table_group_counter_vectors(read):
    """Batch 107: the group-slot counter 0x006B572C, byte-frame resolve 0x006B5894, and flag pair 0x006B5988/0x006B5994."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    flag_addr = 0xA8EF94
    fs_base = 0x40106000
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_frame = b"\xC3"
    stub_resolve = b"\xB8\x34\x12\x00\x00\xC3"
    stub_query_obj = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    )
    stub_query_obj_none = b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    group_vectors = []
    for entry, a, dst, lookup, query in (
        (0x006B572C, 0, 8, stub_lookup, None),
        (0x006B572C, 1, 9, stub_lookup, None),
        (0x006B572C, 0, 10, stub_lookup_none, None),
        (0x006B5894, 0, 8, stub_lookup, stub_query_obj),
        (0x006B5894, 3, 9, stub_lookup, stub_query_obj_none),
        (0x006B5988, 0, 0, stub_lookup, stub_query_obj),
        (0x006B5994, 0, 0, stub_lookup, stub_query_obj),
    ):
        args = []
        if entry == 0x006B572C:
            args = [a, dst]
        elif entry == 0x006B5894:
            args = [a, dst]
        memory = [
            (0x00A9C4F4, struct.pack("<I", 0x2222)),
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, table_bytes),
            (0x0068D5A8, lookup),
            (0x005D6A3C, stub_frame),
            (0x005E3AAC, stub_resolve),
            (0x004DAA98, query if query is not None else stub_query_obj),
            (flag_addr, struct.pack("<I", 7)),
            (mark_addr, bytes(8)),
            (slot_addr, bytes(0x420)),
            (fs_base, bytes(8)),
        ]
        if entry == 0x006B572C:
            memory.append((slot_addr + 0x3F0, struct.pack("<I", 0xABCD)))
        capture = [(stack_base - 0x100, 0x180), (mark_addr, 8), (table_addr, 0x400)]
        if entry == 0x006B572C:
            capture.append((slot_addr + 0x3F0, 4))
        if entry == 0x006B5894:
            capture.append((mark_addr, 8))
        if entry in (0x006B5988, 0x006B5994):
            capture.append((flag_addr, 4))
        _, _, cap = run(
            read, entry, 0, args,
            registers={"fpcw": 0x027F},
            memory=memory,
            capture=capture,
            fs_base=fs_base,
        )
        vector = {"entry": entry, "srcIndex": a, "targetIndex": dst, "found": lookup is stub_lookup}
        mark = bytes(cap[mark_addr])
        if entry == 0x006B572C:
            vector["countHex"] = bytes(cap[table_addr][dst * 4 : dst * 4 + 4]).hex()
        elif entry == 0x006B5894:
            frame_ptr = struct.unpack_from("<I", mark, 0)[0]
            window = cap[stack_base - 0x100]
            frame_offset = frame_ptr - (stack_base - 0x100)
            vector["queryFrameHex"] = bytes(window[frame_offset + 4 : frame_offset + 8]).hex()
            vector["tableSlotHex"] = bytes(cap[table_addr][dst * 4 : dst * 4 + 4]).hex()
        else:
            vector["flagHex"] = bytes(cap[flag_addr]).hex()
        group_vectors.append(vector)
    write("006B572C_family.json", group_vectors)


def table_negated_release_vectors(read):
    """Batch 108: the 0x006B5CB8 negated release (kind 0xC9/2 record with -table[a+1])."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    fs_base = 0x40106000
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_release_true = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\xB8\x01\x00\x00\x00\xC2\x04\x00"
    )
    stub_release_false = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x31\xC0\xC2\x04\x00"
    )
    stub_submit = b"\x89\x0D" + struct.pack("<I", mark_addr + 8) + b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    negated_vectors = []
    for index_a, index_b, lookup, release in (
        (0, 8, stub_lookup, stub_release_true),
        (0, 9, stub_lookup, stub_release_false),
        (1, 10, stub_lookup_none, stub_release_true),
    ):
        _, _, cap = run(
            read, 0x006B5CB8, 0, [index_a, index_b],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0068D5A8, lookup),
                (0x007772BC, release),
                (0x00800518, stub_submit),
                (mark_addr, bytes(12)),
                (slot_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 12), (table_addr, 0x400)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        record_base = struct.unpack_from("<I", mark, 8)[0]
        window = cap[stack_base - 0x100]
        record_hex = ""
        if record_base:
            offset = record_base - (stack_base - 0x100)
            record_hex = bytes(window[offset : offset + 8]).hex()
        release_slot = struct.unpack_from("<I", mark, 0)[0]
        release_arg = struct.unpack_from("<i", mark, 4)[0]
        negated_vectors.append({
            "entry": 0x006B5CB8,
            "indexA": index_a,
            "indexB": index_b,
            "found": lookup is stub_lookup,
            "releaseArgHex": struct.pack("<i", release_arg).hex(),
            "recordHex": record_hex,
            "tableSlotAHex": bytes(cap[table_addr][index_a * 4 : index_a * 4 + 4]).hex(),
            "tableSlotBHex": bytes(cap[table_addr][index_b * 4 : index_b * 4 + 4]).hex(),
            "tableSlotBPlusOneHex": bytes(cap[table_addr][((index_b + 1) & 0xFF) * 4 : ((index_b + 1) & 0xFF) * 4 + 4]).hex(),
        })
    write("006B5CB8.json", negated_vectors)


def table_word_list_flag_vectors(read):
    """Batch 109: the word-list flag pair 0x006B5FFC/0x006B6008."""
    flag_addr = 0xA94AD4
    fs_base = 0x40106000
    flag_vectors = []
    for entry in (0x006B5FFC, 0x006B6008):
        _, _, cap = run(
            read, entry, 0, [],
            memory=[
                (flag_addr, struct.pack("<I", 7)),
                (fs_base, bytes(8)),
            ],
            capture=[(flag_addr, 4)],
            fs_base=fs_base,
        )
        flag_vectors.append({
            "entry": entry,
            "flagHex": bytes(cap[flag_addr]).hex(),
        })
    write("006B5FFC.json", flag_vectors)


def table_ratio_block_vectors(read):
    """Batch 110: the 0x006B63A4 ratio block (ten float ratios through 0x4DEF94)."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_sink = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 4)
        + b"\x31\xC0\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    ratio_vectors = []
    for index in (0, 2):
        _, _, cap = run(
            read, 0x006B63A4, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x004DEF94, stub_sink),
                (mark_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        block_base = struct.unpack_from("<I", mark, 4)[0]
        window = cap[stack_base - 0x100]
        offset = block_base - (stack_base - 0x100)
        ratio_vectors.append({
            "entry": 0x006B63A4,
            "index": index,
            "blockHex": bytes(window[offset : offset + 40]).hex(),
        })
    write("006B63A4.json", ratio_vectors)


def table_selection_group_vectors(read):
    """Batch 111: the 0x006B6448 selection group and the 0x006B64D8 span record."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_frame = b"\xC3"
    stub_query_found = (
        b"\x89\x0D" + struct.pack("<I", mark_addr)
        + b"\xB8" + struct.pack("<I", 0x40124000) + b"\xC3"
    )
    stub_query_none = b"\x31\xC0\xC3"
    stub_apply = (
        b"\x89\x0D" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 8)
        + b"\x31\xC0\xC2\x04\x00"
    )
    stub_span_submit = b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr) + b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    group_vectors = []
    for entry, dst, found in (
        (0x006B6448, 4, True),
        (0x006B6448, 9, False),
    ):
        _, _, cap = run(
            read, entry, 0, [dst],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", 6)),
                (0x00A954D0, struct.pack("<I", 0x5A5A5A5A)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0080CA60, stub_frame),
                (0x00615E70, stub_query_found if found else stub_query_none),
                (0x00616650, stub_apply),
                (mark_addr, bytes(12)),
                (0x40124000, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 12)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        apply_result = struct.unpack_from("<I", mark, 4)[0]
        apply_value = struct.unpack_from("<i", mark, 8)[0]
        group_vectors.append({
            "entry": entry,
            "targetIndex": dst,
            "found": found,
            "applyResultHex": struct.pack("<I", apply_result).hex(),
            "applyValueHex": struct.pack("<i", apply_value).hex(),
        })
    pointer_table_addr = 0x40125000
    source_addr = 0x40126000
    source_bytes = bytes(range(0x40))
    for offset in (0x10, 0):
        _, _, cap = run(
            read, 0x006B64D8, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954AC, struct.pack("<I", pointer_table_addr)),
                (pointer_table_addr, struct.pack("<3I", source_addr + 0x10, 0x10, 0x20)),
                (0x00A954A8, struct.pack("<i", offset)),
                (source_addr, source_bytes),
                (0x0077A70C, stub_span_submit),
                (mark_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        record_base = struct.unpack_from("<I", mark, 0)[0]
        window = cap[stack_base - 0x100]
        record_hex = ""
        if record_base:
            offset_in_window = record_base - (stack_base - 0x100)
            record_hex = bytes(window[offset_in_window : offset_in_window + 0x24]).hex()
        group_vectors.append({
            "entry": 0x006B64D8,
            "index": 0,
            "offset": offset,
            "recordHex": record_hex,
        })
    write("006B6448_family.json", group_vectors)


def table_span_variants_vectors(read):
    """Batch 111b: the span-record variants 0x006B657C/6638/66C4 and the random clamp 0x006B6824."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    fs_base = 0x40106000
    stub_span_submit = b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr) + b"\x31\xC0\xC3"
    stub_read_random = b"\xB8\x30\x2A\x00\x00\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    span_vectors = []
    for entry, length in ((0x006B657C, 0x30), (0x006B6638, 0x20), (0x006B66C4, 0x30)):
        _, _, cap = run(
            read, entry, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954AC, struct.pack("<I", 0x40127000)),
                (0x00A954A8, struct.pack("<I", 0x10)),
                (0x40126000, bytes(range(0x40))),
                (0x40127000, struct.pack("<3I", 0x40126000, 0x40126010, 0x40126020)),
                (0x0077A9C4, stub_span_submit),
                (0x0077AD04, stub_span_submit),
                (0x0077AF50, stub_span_submit),
                (mark_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        record_base = struct.unpack_from("<I", mark, 0)[0]
        window = cap[stack_base - 0x100]
        offset = record_base - (stack_base - 0x100)
        span_vectors.append({
            "entry": entry,
            "recordHex": bytes(window[offset : offset + length]).hex(),
        })
    for index_a, target_index, random_value in ((0, 8, 0x2A30), (0, 9, 0xFFFF), (1, 10, 0)):
        _, _, cap = run(
            read, 0x006B6824, 0, [index_a, target_index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x008587A5, b"\xB8" + struct.pack("<I", random_value) + b"\xC3"),
                (fs_base, bytes(8)),
            ],
            capture=[(table_addr + target_index * 4, 4)],
            fs_base=fs_base,
        )
        span_vectors.append({
            "entry": 0x006B6824,
            "indexA": index_a,
            "targetIndex": target_index,
            "randomValue": random_value,
            "tableSlotHex": bytes(cap[table_addr + target_index * 4]).hex(),
        })
    write("006B657C_family.json", span_vectors)


def table_pointer_write_vectors(read):
    """Batch 113: the pointer-write wrappers 0x006B6DEC/DFC/E0C and the slot-state write 0x006B6F15."""
    dest_addr = 0x40127000
    fs_base = 0x40106000
    pointer_vectors = []
    for entry, seed in ((0x006B6DEC, 0x11223344), (0x006B6DFC, 0x11223344), (0x006B6E0C, 0x11223344)):
        _, _, cap = run(
            read, entry, 0, [],
            memory=[
                (0x00A954CC, struct.pack("<I", dest_addr + 0x20)),
                (0x00A954D0, struct.pack("<I", seed)),
                (dest_addr, bytes([0x99]) * 0x30),
                (fs_base, bytes(8)),
            ],
            capture=[(dest_addr, 0x30)],
            fs_base=fs_base,
        )
        pointer_vectors.append({
            "entry": entry,
            "destHex": bytes(cap[dest_addr]).hex(),
        })
    table_addr = 0x4011D000
    slot_state_vectors = []
    for index, base_pointer in ((2, 0x40), (2, 0), (4, 0x40), (2, 0x10)):
        _, _, cap = run(
            read, 0x006B6F15, 0, [],
            registers={"fpcw": 0x027F, "eax": index},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, struct.pack("<14i", 10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333)),
                (0x00A95DF0, struct.pack("<i", 0x40128000 + base_pointer)),
                (0x00A95580, struct.pack("<I", 0xABCD1234)),
                (0x40128000, bytes([0x77]) * 0x200),
                (fs_base, bytes(8)),
            ],
            capture=[(0x40128000, 0x200)],
            fs_base=fs_base,
        )
        dest = bytes(cap[0x40128000])
        slot = 30 if index == 2 else 10
        written = dest[base_pointer + slot + 0x10 : base_pointer + slot + 0x14].hex() if base_pointer != 0 and 0 <= slot < 0xFD else ""
        slot_state_vectors.append({
            "entry": 0x006B6F15,
            "index": index,
            "basePointer": base_pointer,
            "writtenHex": written,
        })
    write("006B6DEC_family.json", pointer_vectors + slot_state_vectors)


def table_batch114_vectors(read):
    """Batch 114: the 0x006B69D4 selection floats and the 0x006B6A48 span-globals submit."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    pointer_table_addr = 0x40127000
    cursor_a = 0xA8F178
    cursor_b = 0xA8F17C
    cursor_c = 0xA8F180
    fs_base = 0x40106000
    stub_frame = b"\xC3"
    stub_query = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x31\xC0\xC3"
    )
    stub_span_submit = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr)
        + b"\x31\xC0\xC3"
    )
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    batch_vectors = []
    for index in (0, 4):
        _, _, cap = run(
            read, 0x006B69D4, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", index)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0080CA60, stub_frame),
                (0x00615E70, stub_query),
                (mark_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        frame_base = struct.unpack_from("<I", mark, 0)[0] - 4
        window = cap[stack_base - 0x100]
        offset = frame_base - (stack_base - 0x100)
        frame = bytes(window[offset : offset + 0x38])
        batch_vectors.append({
            "entry": 0x006B69D4,
            "index": index,
            "frameHex": frame.hex(),
        })
    palette_values = [0x40126000 + i * 0x10 for i in range(0x3400)]
    pointer_table = b"".join(struct.pack("<I", value) for value in palette_values)
    for index in (0, 3):
        _, _, cap = run(
            read, 0x006B6A48, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x00A954AC, struct.pack("<I", pointer_table_addr)),
                (pointer_table_addr, pointer_table),
                (0x00A954A8, struct.pack("<I", 0x10)),
                (0x00A8F178, bytes(4)),
                (0x00A8F17C, bytes(4)),
                (0x00A8F180, bytes(4)),
                (0x0080CA60, stub_frame),
                (0x0063998C, stub_span_submit),
                (mark_addr, bytes(8)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8),
                     (cursor_a, 4), (cursor_b, 4), (cursor_c, 4),
                     (pointer_table_addr + 160, 4), (0x00A954AC, 4), (0x00A954A8, 4)],
            fs_base=fs_base,
        )
        cursors = (struct.unpack_from("<i", bytes(cap[cursor_a]))[0],
                   struct.unpack_from("<i", bytes(cap[cursor_b]))[0],
                   struct.unpack_from("<i", bytes(cap[cursor_c]))[0])
        batch_vectors.append({
            "entry": 0x006B6A48,
            "index": index,
            "cursorAHex": struct.pack("<i", cursors[0]).hex(),
            "cursorBHex": struct.pack("<i", cursors[1]).hex(),
            "cursorCHex": struct.pack("<i", cursors[2]).hex(),
            "palette40Hex": bytes(cap[pointer_table_addr + 160]).hex(),
            "selACHex": bytes(cap[0x00A954AC]).hex(),
            "offHex": bytes(cap[0x00A954A8]).hex(),
        })
    write("006B69D4_family.json", batch_vectors)


def table_group_average_vectors(read):
    """Batch 115: the group average 0x006B6B30 and the span word record 0x006B6FB8."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    fs_base = 0x40106000
    stub_submit = b"\x89\x0D" + struct.pack("<I", mark_addr) + b"\x31\xC0\xC3"
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    average_vectors = []
    for entry, index, lookup in (
        (0x006B6B30, 0, stub_lookup),
        (0x006B6B30, 2, stub_lookup_none),
        (0x006B6FB8, 0, stub_lookup),
        (0x006B6FB8, 2, stub_lookup_none),
    ):
        _, _, cap = run(
            read, entry, 0, [index, index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", 0x3333)),
                (0x00A954D0, struct.pack("<I", 0x5A5A5A5A)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x0068D5A8, lookup),
                (0x008003E0, stub_submit),
                (mark_addr, bytes(8)),
                (slot_addr, bytes(0x700)),
                (slot_addr + 0x690, struct.pack("<3f", 10.0, 20.0, 30.0)),
                (slot_addr + 0x6AC, struct.pack("<3f", 10.0, 20.0, 30.0)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 8),
                     (slot_addr, 0x30), (slot_addr + 0x690, 12)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        vector = {"entry": entry, "index": index, "found": lookup is stub_lookup}
        if entry == 0x006B6B30:
            floats = struct.unpack_from("<3f", bytes(cap[slot_addr + 0x690]), 0)
            vector["slotFloatsHex"] = bytes(cap[slot_addr + 0x690]).hex()
            vector["floatsSeen"] = [round(value, 4) for value in floats]
        else:
            record_base = struct.unpack_from("<I", mark, 0)[0]
            window = cap[stack_base - 0x100]
            offset = record_base - (stack_base - 0x100)
            vector["recordHex"] = bytes(window[offset : offset + 12]).hex() if record_base else ""
        average_vectors.append(vector)
    write("006B6B30_family.json", average_vectors)


def table_cutscene_bridge_vectors(read):
    """Batch 116: the cutscene bridge wrappers 0x006B71A8/7204/7254/7290."""
    stack_base = STACK
    table_addr = 0x4011D000
    mark_addr = 0x40119000
    slot_addr = 0x40124000
    flag_addr = 0x8F1788
    fs_base = 0x40106000
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    stub_lookup = b"\xB8" + struct.pack("<I", slot_addr) + b"\xC3"
    stub_lookup_none = b"\x31\xC0\xC3"
    stub_frame = b"\xC3"
    stub_clear = b"\x31\xC0\xC3"
    stub_fixed = (
        b"\x8B\x54\x24\x08\x89\x15" + struct.pack("<I", mark_addr + 4)
        + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", mark_addr + 8)
        + b"\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 20)
        + b"\x8B\x44\x24\x08\x8B\x10\x89\x15" + struct.pack("<I", mark_addr + 24)
        + b"\x8B\x50\x04\x89\x15" + struct.pack("<I", mark_addr + 28)
        + b"\x8B\x50\x08\x89\x15" + struct.pack("<I", mark_addr + 32)
        + b"\x31\xC0\xC3"
    )
    stub_player = (
        b"\x8B\x44\x24\x08\x66\x89\x15" + struct.pack("<I", mark_addr + 16)
        + b"\x8B\x54\x24\x04\x89\x15" + struct.pack("<I", mark_addr + 12)
        + b"\x8B\x02\xA3" + struct.pack("<I", mark_addr + 20)
        + b"\x8B\x42\x04\xA3" + struct.pack("<I", mark_addr + 24)
        + b"\x8B\x42\x08\xA3" + struct.pack("<I", mark_addr + 28)
        + b"\x31\xC0\xC3"
    )
    bridge_vectors = []
    for position_index, word_index, lookup in ((0, 4, stub_lookup), (2, 9, stub_lookup_none)):
        _, _, cap = run(
            read, 0x006B71A8, 0, [position_index, word_index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x00662A0C, lookup),
                (mark_addr, bytes(4)),
                (slot_addr, bytes(0x48)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 4), (slot_addr + 0x38, 12)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        word = struct.unpack_from("<H", mark, 0)[0]
        floats = struct.unpack_from("<3f", bytes(cap[slot_addr + 0x38]), 0)
        bridge_vectors.append({
            "entry": 0x006B71A8,
            "positionIndex": position_index,
            "wordIndex": word_index,
            "wordHex": struct.pack("<H", word).hex(),
            "slotFloatsHex": bytes(cap[slot_addr + 0x38]).hex(),
            "floatsSeen": [round(value, 2) for value in floats],
            "found": lookup is stub_lookup,
        })
    for index in (0, 2):
        _, _, cap = run(
            read, 0x006B7204, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", index)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x004D8610, stub_fixed),
                (mark_addr, bytes(40)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 40)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        eye_base = struct.unpack_from("<I", mark, 8)[0]
        target_base = struct.unpack_from("<I", mark, 4)[0]
        window = cap[stack_base - 0x100]
        eye_offset = eye_base - (stack_base - 0x100)
        target_offset = target_base - (stack_base - 0x100)
        eye = struct.unpack_from("<3f", window, eye_offset)
        target = struct.unpack_from("<3f", window, target_offset)
        bridge_vectors.append({
            "entry": 0x006B7204,
            "index": index,
            "eyeSeen": [round(value, 2) for value in eye],
            "targetSeen": [round(value, 2) for value in target],
        })
    for index in (0, 3):
        _, _, cap = run(
            read, 0x006B7254, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", index)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, table_bytes),
                (0x004D865C, stub_player),
                (mark_addr, bytes(40)),
                (fs_base, bytes(8)),
            ],
            capture=[(stack_base - 0x100, 0x180), (mark_addr, 32)],
            fs_base=fs_base,
        )
        mark = bytes(cap[mark_addr])
        eye_base = struct.unpack_from("<I", mark, 12)[0]
        window = cap[stack_base - 0x100]
        eye_offset = eye_base - (stack_base - 0x100)
        eye = struct.unpack_from("<3f", window, eye_offset)
        sel = struct.unpack_from("<H", mark, 16)[0]
        bridge_vectors.append({
            "entry": 0x006B7254,
            "index": index,
            "eyeSeen": [round(value, 2) for value in eye],
            "selHex": struct.pack("<H", sel).hex(),
        })
    _, _, cap = run(
        read, 0x006B7290, 0, [],
        memory=[
            (flag_addr, struct.pack("<I", 7)),
            (0x004D869C, stub_clear),
            (fs_base, bytes(8)),
        ],
        capture=[(flag_addr, 4)],
        fs_base=fs_base,
    )
    bridge_vectors.append({
        "entry": 0x006B7290,
        "flagHex": bytes(cap[flag_addr]).hex(),
    })
    write("006B71A8_family.json", bridge_vectors)

def table_span_config_vectors(read):
    """Batch 116: the span config pair 0x006B74C8/0x006B75A8."""
    stack_base = STACK
    ptr_table_addr = 0x40126000
    table_addr = 0x4011D000
    fs_base = 0x40106000
    stub_spec = {0x006B74C8: (0x18, (0x11111111, 0x22222222, 0x33333333), 0x1234), 0x006B75A8: (0x18, (0x44444444, 0x55555555, 0x66666666), 0x5678)}
    def make_stub(arg6_off, markers, retval):
        code = b"\x8b\x44\x24" + bytes([arg6_off])
        for i, value in enumerate(markers):
            code += b"\xc7" + (b"\x00" if i == 0 else b"\x40" + bytes([i * 4])) + struct.pack("<I", value)
        return code + b"\xb8" + struct.pack("<I", retval) + b"\xc3"
    stubs = {entry: make_stub(*spec) for entry, spec in stub_spec.items()}
    table_values = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
    table_bytes = b"".join(struct.pack("<i", value) for value in table_values)
    config_vectors = []
    for entry in (0x006B74C8, 0x006B75A8):
        markers = stub_spec[entry][1]
        for ptr_entry, path in ((0x40129000, "ok"), (0xFFFFFFF0, "zero")):
            _, _, cap = run(read, entry, 0, [], registers={"fpcw": 0x027F}, memory=[
                (0x00A954A8, struct.pack("<I", 0x10)),
                (0x00A954AC, struct.pack("<I", ptr_table_addr)),
                (0x00A954B0, struct.pack("<I", table_addr)),
                (0x00A954CC, struct.pack("<I", 20)),
                (0x00A954D0, struct.pack("<I", 30)),
                (0x00A954D4, struct.pack("<I", 0x461C4000)),
                (0x00A954D8, struct.pack("<I", 0x44)),
                (0x00A954DC, struct.pack("<I", 8)),
                (0x00A954E0, struct.pack("<H", 4)),
                (ptr_table_addr, struct.pack("<5I", 0, 0, 0, 0, ptr_entry)),
                (0x007BE414, stubs[0x006B74C8]),
                (0x007BE8EC, stubs[0x006B75A8]),
                (table_addr, table_bytes),
                (fs_base, bytes(8)),
            ], capture=[(stack_base - 0x100, 0x180), (table_addr, 0x400)], fs_base=fs_base)
            frame_hex = ""
            if path == "ok":
                window = bytes(cap[stack_base - 0x100])
                base = window.find(struct.pack("<I", markers[0]))
                assert base >= 0, f"{entry:#x} {path}: frame marker not found in stack window"
                frame_hex = window[base : base + 0x20].hex()
            slot = bytes(cap[table_addr])[8 * 4 : 8 * 4 + 16].hex()
            config_vectors.append({"entry": entry, "span": struct.unpack("<i", struct.pack("<I", ptr_entry))[0], "path": path, "frameHex": frame_hex, "tableSlotHex": slot})
    write("006B74C8_family.json", config_vectors)


def table_word_entry_vectors(read):
    """Batch 117: the 0x006B7688 table word submit."""
    table_addr = 0x4011D000
    ptr_table_addr = 0x40126000
    scratch = 0x4012A000
    stub = (b"\x8b\x44\x24\x04" + b"\xa3" + struct.pack("<I", scratch)
            + b"\x8b\x44\x24\x08" + b"\xa3" + struct.pack("<I", scratch + 4)
            + b"\x8b\x44\x24\x0c" + b"\xa3" + struct.pack("<I", scratch + 8)
            + b"\xb8\x34\x12\x00\x00" + b"\xc3")
    cases = [
        (3, 5, 4, 0x0000ABCD, -12345, 0x40129000, "ok"),
        (7, 2, 1, 0x00002468, 777, 0x40129000, "ok"),
        (3, 5, 4, 0x0000ABCD, -12345, 0xFFFFFFF0, "zero"),
    ]
    vectors = []
    for index_a, index_b, word_index, t_a, t_b, ptr_entry, path in cases:
        table = bytearray(0x400)
        struct.pack_into("<i", table, index_a * 4, t_a)
        struct.pack_into("<i", table, index_b * 4, t_b)
        seed = [0, 0, 0, 0, 0]
        seed[word_index] = ptr_entry
        eax, _, cap = run(read, 0x006B7688, 67, [index_a, index_b, word_index], memory=[
            (0x00A954A8, struct.pack("<I", 0x10)),
            (0x00A954AC, struct.pack("<I", ptr_table_addr)),
            (0x00A954B0, struct.pack("<I", table_addr)),
            (ptr_table_addr, struct.pack("<5I", *seed)),
            (0x007B44BC, stub),
            (table_addr, bytes(table)),
            (scratch, bytes(12)),
        ], capture=[(scratch, 12)])
        vectors.append({
            "indexA": index_a, "indexB": index_b, "wordIndex": word_index,
            "tA": t_a, "tB": t_b, "ptrEntry": struct.unpack("<i", struct.pack("<I", ptr_entry))[0],
            "sum": (0x10 + (ptr_entry & 0xFFFFFFFF)) & 0xFFFFFFFF,
            "path": path, "scratchHex": bytes(cap[scratch]).hex(), "eax": eax,
        })
    write("006B7688_family.json", vectors)


def span_record_vectors(read):
    """Batch 117: the 0x006B7714/0x006B7798 span record twins."""
    stack_base = STACK
    table_addr = 0x4011D000
    scratch = 0x4012A000
    result_page = 0x4012B000
    init_stub = (b"\x8b\x44\x24\x04"
                 + b"\xc7\x00" + struct.pack("<I", 0x11111111)
                 + b"\xc7\x40\x04" + struct.pack("<I", 0x22222222)
                 + b"\xc7\x40\x08" + struct.pack("<I", 0x33333333)
                 + b"\xc3")
    def submit_stub(ret_addr, ret_zero):
        code = (b"\x8b\x54\x24\x08" + b"\x89\x14\x25" + struct.pack("<I", scratch)
                + b"\x8b\x44\x24\x08" + b"\x8b\x10" + b"\x89\x14\x25" + struct.pack("<I", scratch + 4)
                + b"\x8b\x50\x04" + b"\x89\x14\x25" + struct.pack("<I", scratch + 8))
        return code + (b"\x31\xc0\xc3" if ret_zero else b"\xb8" + struct.pack("<I", ret_addr) + b"\xc3")
    vectors = []
    for entry, call_target, r_word in ((0x006B7714, 0x00661FC8, 0xBEEF), (0x006B7798, 0x006621B0, 0xDEAD)):
        cases = [
            (9, 6, [9, 10, 11, 12, 13], [0x1111, -5, 0x0AAA, 7, 0x3333], "ok"),
            (0xFE, 6, [0xFE, 0xFF, 0, 1, 2], [30000, -7, 11, 22, 33], "ok"),
            (9, 6, [9, 10, 11, 12, 13], [0x1111, -5, 0x0AAA, 7, 0x3333], "ret0"),
        ]
        for index_a, index_b, seed_idx, seed_val, path in cases:
            table = bytearray(0x400)
            for i, v in zip(seed_idx, seed_val):
                struct.pack_into("<i", table, i * 4, v)
            struct.pack_into("<i", table, index_b * 4, 0x07777777)
            result_data = bytes(0x20)[:0x1C] + struct.pack("<H", r_word) + bytes(0x20)[0x1E:]
            eax, _, cap = run(read, entry, 130, [index_a, index_b], memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, bytes(table)),
                (result_page, result_data),
                (scratch, bytes(12)),
                (0x0080CA60, init_stub),
                (call_target, submit_stub(result_page, path == "ret0")),
            ], capture=[(stack_base - 0x100, 0x180), (scratch, 12), (table_addr, 0x400)])
            window = bytes(cap[stack_base - 0x100])
            base = window.find(struct.pack("<I", 0x11111111))
            assert base >= 0, f"{entry:#x} {path}: record marker not found"
            record = window[base : base + 0x3C]
            table_after = bytes(cap[table_addr])
            vectors.append({
                "entry": entry, "indexA": index_a, "indexB": index_b, "path": path,
                "seedIndexes": seed_idx, "seedValues": seed_val, "preB": 0x07777777,
                "recordHex": record.hex(), "arg2Hex": bytes(cap[scratch]).hex(),
                "slotHex": table_after[index_b * 4 : index_b * 4 + 16].hex(),
                "resultHex": result_data.hex(), "eax": eax,
            })
    write("006B7714_family.json", vectors)


def span_record_extended_vectors(read):
    """Batch 118: the 0x006B781C twin and the 0x006B78A0/0x006B7930/0x006B79C4 extended span records."""
    stack_base = STACK
    table_addr = 0x4011D000
    scratch = 0x4012A000
    result_page = 0x4012B000
    init_stub = (b"\x8b\x44\x24\x04"
                 + b"\xc7\x00" + struct.pack("<I", 0x11111111)
                 + b"\xc7\x40\x04" + struct.pack("<I", 0x22222222)
                 + b"\xc7\x40\x08" + struct.pack("<I", 0x33333333)
                 + b"\xc3")

    def submit_stub(ret_zero):
        code = (b"\x8b\x54\x24\x08" + b"\x89\x15" + struct.pack("<I", scratch)
                + b"\x8b\x44\x24\x08" + b"\x8b\x10" + b"\x89\x15" + struct.pack("<I", scratch + 4)
                + b"\x8b\x50\x04" + b"\x89\x15" + struct.pack("<I", scratch + 8)
                + b"\x8b\x54\x24\x04" + b"\x89\x15" + struct.pack("<I", scratch + 12)
                + b"\x8b\x54\x24\x0c" + b"\x89\x15" + struct.pack("<I", scratch + 16))
        return code + (b"\x31\xc0\xc3" if ret_zero else b"\xb8" + struct.pack("<I", result_page) + b"\xc3")

    seeds = [0x1111, -5, 0x0AAA, 7, 0x3333, 16777217, -123456789, 0x7FFFFFFF, -1]
    vectors = []
    for entry, size, call_target, r_word in (
        (0x006B781C, 130, 0x00662474, 0xBEEF),
        (0x006B78A0, 143, 0x006625CC, 0xCAFE),
        (0x006B7930, 148, 0x006622F4, 0xF00D),
        (0x006B79C4, 195, 0x00662798, 0x8001),
    ):
        for index_a, index_b, path in ((9, 30, "ok"), (0xFC, 3, "ok"), (9, 30, "ret0")):
            seed_idx = [(index_a + k) & 0xFF for k in range(9)]
            table = bytearray(0x400)
            for i, value in zip(seed_idx, seeds):
                struct.pack_into("<i", table, i * 4, value)
            struct.pack_into("<i", table, index_b * 4, 0x07777777)
            struct.pack_into("<i", table, index_b * 4 + 4, 0x05555555)
            result_data = bytearray(b"\xA5" * 0xD0)
            struct.pack_into("<H", result_data, 0x1C, r_word)
            eax, _, cap = run(read, entry, size, [index_a, index_b], memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, bytes(table)),
                (result_page, bytes(result_data)),
                (scratch, bytes(20)),
                (0x0080CA60, init_stub),
                (call_target, submit_stub(path == "ret0")),
            ], capture=[(stack_base - 0x100, 0x180), (scratch, 20), (table_addr, 0x400), (result_page, 0xD0)])
            window = bytes(cap[stack_base - 0x100])
            base = window.find(struct.pack("<I", 0x11111111))
            assert base >= 0, f"{entry:#x} {path}: record marker not found"
            record = window[base : base + 0x3C]
            args = bytes(cap[scratch])
            record_addr = stack_base - 0x100 + base
            assert struct.unpack_from("<I", args, 12)[0] == record_addr, f"{entry:#x}: arg1 is not the record"
            assert struct.unpack_from("<I", args, 16)[0] == record_addr, f"{entry:#x}: arg3 is not the record"
            arg2_index = (struct.unpack_from("<I", args, 0)[0] - table_addr) // 4
            table_after = bytes(cap[table_addr])
            vectors.append({
                "entry": entry, "indexA": index_a, "indexB": index_b, "path": path,
                "seedIndexes": seed_idx, "seedValues": seeds, "preB": 0x07777777, "preB1": 0x05555555,
                "recordHex": record.hex(), "arg2Index": arg2_index, "arg2Hex": args[4:12].hex(),
                "slotHex": table_after[index_b * 4 : index_b * 4 + 8].hex(),
                "resultHex": bytes(result_data).hex(), "resultAfterHex": bytes(cap[result_page]).hex(),
                "eax": eax,
            })
    write("006B781C_family.json", vectors)


def table_cell_math_vectors(read):
    """Batch 119: 0x006B7AA8 float-word truncate, 0x006B7C5C tangent, 0x006B7C9C bearing, 0x006B7CEC slot query and 0x006B7D18 slot bytes."""
    table_addr = 0x4011D000
    scratch = 0x4012A000
    slot_page = 0x4012B000
    vectors = []

    for dst, src, bits in ((3, 7, 0x40490FDB), (3, 7, 0xC0490FDB), (0, 255, 0x4F000000), (5, 6, 0xCF000001),
                           (5, 6, 0x7FC00000), (9, 9, 0x3F7FFFFF), (1, 2, 0xC47A0000), (1, 2, 0x7F800000)):
        table = bytearray(0x400)
        struct.pack_into("<I", table, src * 4, bits)
        if dst != src:
            struct.pack_into("<i", table, dst * 4, 0x0BADF00D)
        _, _, cap = run(read, 0x006B7AA8, 52, [dst, src], registers={"fpcw": 0x027F}, memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(table)),
        ], capture=[(table_addr, 0x400)])
        vectors.append({"entry": 0x006B7AA8, "dst": dst, "src": src, "srcBits": bits,
                        "tableHex": bytes(cap[table_addr]).hex()})

    for index, angle in ((4, 0), (4, 0x1000), (4, 0x2000), (4, 0x2345), (200, 0x4000), (7, -0x1234), (7, 0x12345), (7, 0x7FFF), (7, 0xC000)):
        eax, _, cap = run(read, 0x006B7C5C, 63, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(0x400)),
            (0x00A954CC, struct.pack("<I", 0xABCD0000 | index)),
            (0x00A954D0, struct.pack("<i", angle)),
        ], capture=[(table_addr, 0x400)])
        vectors.append({"entry": 0x006B7C5C, "index": index, "angle": angle, "eax": eax,
                        "slotHex": bytes(cap[table_addr])[index * 4 : index * 4 + 4].hex()})

    for index, first, second in ((2, 1.0, 1.0), (2, -1.0, 1.0), (2, 0.0, -1.0), (2, -0.0, -1.0), (9, 3.5, -2.25),
                                 (9, 0.0, 0.0), (9, 1e-30, 1.0), (250, -7.0, -0.001), (5, 12345.678, 0.5)):
        eax, _, cap = run(read, 0x006B7C9C, 80, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(0x400)),
            (0x00A954CC, struct.pack("<I", 0x12340000 | index)),
            (0x00A954D0, struct.pack("<f", first)),
            (0x00A954D4, struct.pack("<f", second)),
        ], capture=[(table_addr, 0x400)])
        vectors.append({"entry": 0x006B7C9C, "index": index, "firstBits": struct.unpack("<I", struct.pack("<f", first))[0],
                        "secondBits": struct.unpack("<I", struct.pack("<f", second))[0], "eax": eax,
                        "slotHex": bytes(cap[table_addr])[index * 4 : index * 4 + 4].hex()})

    lookup_stub = (b"\x8b\x44\x24\x04" + b"\xa3" + struct.pack("<I", scratch)
                   + b"\x83\xf8\x02" + b"\x74\x06" + b"\xb8" + struct.pack("<I", slot_page) + b"\xc3"
                   + b"\x31\xc0\xc3")
    query_stub = b"\x89\x0d" + struct.pack("<I", scratch + 4) + b"\xb8\x21\x43\x65\x87\xc3"
    apply_stub = (b"\x89\x0d" + struct.pack("<I", scratch + 4)
                  + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 8)
                  + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 12)
                  + b"\x8b\x44\x24\x0c\xa3" + struct.pack("<I", scratch + 16)
                  + b"\x8b\x44\x24\x10\xa3" + struct.pack("<I", scratch + 20)
                  + b"\xb8\x78\x56\x34\x12\xc2\x10\x00")

    for id_value, index in ((0x00000001, 6), (0x00010001, 0xFE), (0x00000002, 6)):
        table = bytearray(0x400)
        struct.pack_into("<i", table, index * 4, 0x0BADF00D)
        eax, _, cap = run(read, 0x006B7CEC, 42, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(table)),
            (0x00A954CC, struct.pack("<I", id_value)),
            (0x00A954D0, struct.pack("<I", 0x55AA0000 | index)),
            (scratch, bytes(24)),
            (slot_page, bytes(0x10)),
            (0x0068D5A8, lookup_stub),
            (0x00691DFC, query_stub),
        ], capture=[(table_addr, 0x400), (scratch, 24)])
        args = bytes(cap[scratch])
        vectors.append({"entry": 0x006B7CEC, "id": id_value, "index": index, "eax": eax,
                        "lookupArg": struct.unpack_from("<I", args, 0)[0],
                        "thisIsSlot": struct.unpack_from("<I", args, 4)[0] == slot_page,
                        "slotHex": bytes(cap[table_addr])[index * 4 : index * 4 + 4].hex()})

    for index, target, seeds in ((10, 40, [0x00030001, 0x1FF, -2, 0x7F]), (0xFE, 40, [0x7FFF0001, 0x80, 0x81, 0x82]),
                                 (10, 40, [0x00010002, 1, 2, 3])):
        table = bytearray(0x400)
        for k, value in enumerate(seeds):
            struct.pack_into("<i", table, ((index + k) & 0xFF) * 4, value)
        struct.pack_into("<i", table, target * 4, 0x0BADF00D)
        eax, _, cap = run(read, 0x006B7D18, 88, [index, target], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(table)),
            (scratch, bytes(24)),
            (slot_page, bytes(0x10)),
            (0x0068D5A8, lookup_stub),
            (0x0068FB9C, apply_stub),
        ], capture=[(table_addr, 0x400), (scratch, 24)])
        args = bytes(cap[scratch])
        vectors.append({"entry": 0x006B7D18, "index": index, "target": target, "seeds": seeds, "eax": eax,
                        "lookupArg": struct.unpack_from("<I", args, 0)[0],
                        "thisIsSlot": struct.unpack_from("<I", args, 4)[0] == slot_page,
                        "applyArgs": list(struct.unpack_from("<4i", args, 8)),
                        "slotHex": bytes(cap[table_addr])[target * 4 : target * 4 + 4].hex()})
    write("006B7AA8_family.json", vectors)


def table_cell_lookup_vectors(read):
    """Batch 120: the 0x006B7DCC/0x006B7DF0 word-id stores and the 0x006B7F04 descriptor unpack."""
    table_addr = 0x4011D000
    scratch = 0x4012A000
    object_page = 0x4012B000
    vectors = []
    for entry, call_target, index_cell, result in ((0x006B7DCC, 0x006A9F60, 0x00A954D0, 0x13579BDF),
                                                    (0x006B7DF0, 0x006A9FE8, 0x00A954D4, -42)):
        for id_value, index in ((0xABCD1234, 7), (0x0000FFFF, 0xFF)):
            stub = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch)
                    + b"\xb8" + struct.pack("<i", result) + b"\xc3")
            eax, _, cap = run(read, entry, 33, [], memory=[
                (0x00A954B0, struct.pack("<I", table_addr)),
                (table_addr, bytes(0x400)),
                (0x00A954CC, struct.pack("<I", id_value)),
                (0x00A954D0, struct.pack("<I", 0x77770000 | index)),
                (0x00A954D4, struct.pack("<I", 0x66660000 | index)),
                (scratch, bytes(4)),
                (call_target, stub),
            ], capture=[(table_addr, 0x400), (scratch, 4)])
            vectors.append({"entry": entry, "id": id_value, "index": index, "result": result, "eax": eax,
                            "callArg": struct.unpack_from("<I", bytes(cap[scratch]), 0)[0],
                            "tableHex": bytes(cap[table_addr]).hex()})
    pattern = bytes([0x01, 0x7F, 0x80, 0x81, 0xFE, 0xFF, 0x42, 0x9C, 0x10, 0xF0, 0x05, 0x80, 0xEE, 0xDD, 0xCC, 0xBB, 0xAA, 0x99, 0x88, 0x77])
    describe = (b"\x89\x0d" + struct.pack("<I", scratch)
                + b"\x8b\x44\x24\x04"
                + b"".join(b"\xc7\x40" + bytes([k]) + pattern[k:k + 4] for k in range(0, 20, 4))
                + b"\xc2\x04\x00")
    for id_value, index, found in ((0x00010005, 20, True), (0x00000003, 0x1F0, True), (0x00000009, 20, False)):
        lookup = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 4)
                  + (b"\xb8" + struct.pack("<I", object_page) if found else b"\x31\xc0") + b"\xc3")
        table = bytearray(0x800)
        for k in range(13):
            struct.pack_into("<i", table, (index + k) * 4, 0x0BADF00D)
        _, _, cap = run(read, 0x006B7F04, 174, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(table)),
            (0x00A954CC, struct.pack("<I", id_value)),
            (0x00A954D0, struct.pack("<I", index)),
            (scratch, bytes(8)),
            (object_page, bytes(0x10)),
            (0x005C5528, lookup),
            (0x005C425C, describe),
        ], capture=[(table_addr, 0x800), (scratch, 8)])
        args = bytes(cap[scratch])
        vectors.append({"entry": 0x006B7F04, "id": id_value, "index": index, "found": found,
                        "patternHex": pattern.hex(), "lookupArg": struct.unpack_from("<I", args, 4)[0],
                        "thisIsObject": struct.unpack_from("<I", args, 0)[0] == object_page,
                        "slotsHex": bytes(cap[table_addr])[index * 4 : index * 4 + 52].hex()})
    write("006B7DCC_family.json", vectors)


def table_descriptor_record_vectors(read):
    """Batch 121: 0x006B801C descriptor record, 0x006B80AC cell store, 0x006B810C slot/system dword pair."""
    table_addr = 0x4011D000
    scratch = 0x4012A000
    object_page = 0x4012B000
    vectors = []

    pattern = bytes([0x03, 0x01, 0x02, 0x00, 0x80, 0xFF, 0x7F, 0x9C, 0x10, 0xF0, 0x05, 0x80, 0x44, 0x33, 0x22, 0x11, 0xAA, 0x99, 0x88, 0x77])
    describe = (b"\x8b\x44\x24\x04"
                + b"".join(b"\xc7\x40" + bytes([k]) + pattern[k:k + 4] for k in range(0, 20, 4))
                + b"\xc2\x04\x00")
    finalize = b"\x89\x0d" + struct.pack("<I", scratch + 0x40) + b"\x80\x31\x5a\xc3"
    submit = (b"\x89\x0d" + struct.pack("<I", scratch + 0x44)
              + b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch) + b"\xb9\x07\x00\x00\x00\xf3\xa5\x5f\x5e\xc3")
    for id_value, index_value, target_id, found in ((0x00020007, 0x112233C4, 0x00051234, True),
                                                     (0x00000001, 0x000000FF, 0xFFFF0001, True),
                                                     (0x00000009, 0x00000005, 0x00000002, False)):
        lookup = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x48)
                  + (b"\xb8" + struct.pack("<I", object_page) if found else b"\x31\xc0") + b"\xc3")
        _, _, cap = run(read, 0x006B801C, 142, [], memory=[
            (0x00A954CC, struct.pack("<I", id_value)),
            (0x00A954D0, struct.pack("<I", index_value)),
            (0x00A9C4F4, struct.pack("<I", target_id)),
            (scratch, bytes(0x50)),
            (object_page, bytes(0x10)),
            (0x005C5528, lookup),
            (0x005C425C, describe),
            (0x0061CDB0, finalize),
            (0x00800518, submit),
        ], capture=[(scratch, 0x50)])
        args = bytes(cap[scratch])
        record_addr = struct.unpack_from("<I", args, 0x44)[0]
        vectors.append({"entry": 0x006B801C, "id": id_value, "indexValue": index_value, "targetId": target_id, "found": found,
                        "patternHex": pattern.hex(), "lookupArg": struct.unpack_from("<I", args, 0x48)[0],
                        "submitted": record_addr != 0,
                        "finalizeAtItem": record_addr != 0 and struct.unpack_from("<I", args, 0x40)[0] == record_addr + 4,
                        "recordHex": args[0:0x1C].hex() if record_addr else ""})

    for index, value in ((3, 0x12345678), (0x120, -7)):
        _, _, cap = run(read, 0x006B80AC, 21, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(0x800)),
            (0x00A954CC, struct.pack("<I", index)),
            (0x00A9CD44, struct.pack("<i", value)),
        ], capture=[(table_addr, 0x800)])
        vectors.append({"entry": 0x006B80AC, "index": index, "value": value, "tableHex": bytes(cap[table_addr]).hex()})

    slot_addr = 0x4012C000
    sub_addr = 0x4012C800
    record_page = 0x4012D000
    for index, slot_found, record_kind in ((10, True, "page"), (0xFF, False, "page"), (20, True, "wrap")):
        record_ptr = record_page if record_kind == "page" else 0xFFFFFDE4
        lookup = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch)
                  + (b"\xb8" + struct.pack("<I", slot_addr) if slot_found else b"\x31\xc0") + b"\xc3")
        system = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 4)
                  + b"\xb8" + struct.pack("<I", record_ptr) + b"\xc3")
        slot = bytearray(0x300)
        struct.pack_into("<I", slot, 0x2B4, sub_addr)
        sub = bytearray(0x40)
        struct.pack_into("<i", sub, 0x20, 0x0A0B0C0D)
        record = bytearray(0x300)
        struct.pack_into("<i", record, 0x220, -123456)
        table = bytearray(0x800)
        struct.pack_into("<i", table, index * 4, 0x0BADF00D)
        struct.pack_into("<i", table, index * 4 + 4, 0x0BADF00D)
        _, _, cap = run(read, 0x006B810C, 116, [index], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(table)),
            (0x00A9C4F4, struct.pack("<I", 0x00030002)),
            (scratch, bytes(8)),
            (slot_addr, bytes(slot)),
            (sub_addr, bytes(sub)),
            (record_page, bytes(record)),
            (0x0068D5A8, lookup),
            (0x006C1BD4, system),
        ], capture=[(table_addr, 0x800), (scratch, 8)])
        args = bytes(cap[scratch])
        vectors.append({"entry": 0x006B810C, "index": index, "slotFound": slot_found, "recordKind": record_kind,
                        "lookupArg": struct.unpack_from("<I", args, 0)[0], "systemArg": struct.unpack_from("<I", args, 4)[0],
                        "pairHex": bytes(cap[table_addr])[index * 4 : index * 4 + 8].hex()})
    write("006B801C_family.json", vectors)


def slot_item_record_vectors(read):
    """Batch 122: 0x006B7FB4 descriptor to slot, 0x006B8280 slot word pair, 0x006B8328 pair record, 0x006B8360 system item match."""
    table_addr = 0x4011D000
    scratch = 0x4012A000
    object_page = 0x4012B000
    slot_addr = 0x4012C000
    vectors = []

    def copy20(dest):
        return b"\x56\x57\x8b\x74\x24\x0c\xbf" + struct.pack("<I", dest) + b"\xb9\x05\x00\x00\x00\xf3\xa5\x5f\x5e"

    pattern = bytes([0x03, 0x01, 0x02, 0x00, 0x80, 0xFF, 0x7F, 0x9C, 0x10, 0xF0, 0x05, 0x80, 0x44, 0x33, 0x22, 0x11, 0xAA, 0x99, 0x88, 0x77])
    describe = (b"\x8b\x44\x24\x04"
                + b"".join(b"\xc7\x40" + bytes([k]) + pattern[k:k + 4] for k in range(0, 20, 4))
                + b"\xc2\x04\x00")
    for found, slot_found, accept_value in ((True, True, 1), (True, True, 0), (True, True, -1), (True, False, 1), (False, True, 1)):
        lookup = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x08)
                  + (b"\xb8" + struct.pack("<I", object_page) if found else b"\x31\xc0") + b"\xc3")
        find_slot = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x0C)
                     + (b"\xb8" + struct.pack("<I", slot_addr) if slot_found else b"\x31\xc0") + b"\xc3")
        prepare = (b"\x89\x0d" + struct.pack("<I", scratch + 0x10) + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x14)
                   + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 0x18) + b"\xc2\x08\x00")
        normalize = b"\x80\x71\x01\x33\xc3"
        can_accept = (b"\x89\x0d" + struct.pack("<I", scratch + 0x1C) + copy20(scratch + 0x30)
                      + b"\xb8" + struct.pack("<i", accept_value) + b"\xc2\x04\x00")
        accept = b"\x89\x0d" + struct.pack("<I", scratch + 0x20) + copy20(scratch + 0x50) + b"\xc2\x04\x00"
        _, _, cap = run(read, 0x006B7FB4, 103, [], memory=[
            (0x00A954CC, struct.pack("<I", 0x00070011)),
            (0x00A9C4F4, struct.pack("<I", 0x00050003)),
            (scratch, bytes(0x80)),
            (object_page, bytes(0x10)),
            (slot_addr, bytes(0x10)),
            (0x005C5528, lookup),
            (0x005C425C, describe),
            (0x0068D5A8, find_slot),
            (0x0068EE54, prepare),
            (0x005D2A5C, normalize),
            (0x0068EC44, can_accept),
            (0x0068F3CC, accept),
        ], capture=[(scratch, 0x80)])
        s = bytes(cap[scratch])
        dword = lambda o: struct.unpack_from("<I", s, o)[0]
        vectors.append({"entry": 0x006B7FB4, "found": found, "slotFound": slot_found, "acceptValue": accept_value, "patternHex": pattern.hex(),
                        "lookupArg": dword(0x08), "slotArg": dword(0x0C),
                        "prepared": dword(0x10) == slot_addr, "prepareId": dword(0x14), "prepareFlag": dword(0x18),
                        "checked": dword(0x1C) == slot_addr, "checkedHex": s[0x30:0x44].hex(),
                        "accepted": dword(0x20) == slot_addr, "acceptedHex": s[0x50:0x64].hex()})

    for index, slot_found, word in ((10, True, 0xABCD8001), (0xFF, True, 0x00007FFF), (0x40, False, 0)):
        find_slot = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch)
                     + (b"\xb8" + struct.pack("<I", slot_addr) if slot_found else b"\x31\xc0") + b"\xc3")
        query = b"\x89\x0d" + struct.pack("<I", scratch + 4) + b"\xb8" + struct.pack("<I", word) + b"\xc3"
        slot = bytearray(0x400)
        struct.pack_into("<i", slot, 0x3F0, -98765)
        _, _, cap = run(read, 0x006B8280, 92, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(0x400)),
            (0x00A954CC, struct.pack("<I", 0x00090004)),
            (0x00A954D0, struct.pack("<I", 0x12345600 | index)),
            (scratch, bytes(8)),
            (slot_addr, bytes(slot)),
            (0x0068D5A8, find_slot),
            (0x007BA980, query),
        ], capture=[(table_addr, 0x400), (scratch, 8)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B8280, "index": index, "slotFound": slot_found, "word": word,
                        "slotArg": struct.unpack_from("<I", s, 0)[0], "queryOnSlot": struct.unpack_from("<I", s, 4)[0] == slot_addr,
                        "tableHex": bytes(cap[table_addr]).hex()})

    for id_value, index_value in ((0x00020007, 0x112233C4), (0xFFFFFFFF, 0x00000000)):
        submit = (b"\x89\x0d" + struct.pack("<I", scratch + 0x10)
                  + b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch) + b"\xb9\x03\x00\x00\x00\xf3\xa5\x5f\x5e\xc3")
        _, _, cap = run(read, 0x006B8328, 54, [], memory=[
            (0x00A954CC, struct.pack("<I", id_value)),
            (0x00A954D0, struct.pack("<I", index_value)),
            (scratch, bytes(0x14)),
            (0x008003E0, submit),
        ], capture=[(scratch, 0x14)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B8328, "id": id_value, "indexValue": index_value,
                        "submitted": struct.unpack_from("<I", s, 0x10)[0] != 0, "recordHex": s[0:12].hex()})

    record_page = 0x4012D000
    for source, target, record_kind, match in ((10, 20, "page", 0x55), (0xFE, 3, "page", 0), (5, 6, "wrap", 1)):
        record_ptr = record_page if record_kind == "page" else 0xFFFFFDE4
        system = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch)
                  + b"\xb8" + struct.pack("<I", record_ptr) + b"\xc3")
        find_item = (b"\x89\x0d" + struct.pack("<I", scratch + 4) + copy20(scratch + 0x10)
                     + b"\xb8" + struct.pack("<I", match) + b"\xc2\x04\x00")
        table = bytearray(0x400)
        for k in range(4):
            struct.pack_into("<i", table, ((source + k) & 0xFF) * 4, (0x11223300 | (0x40 + k * 0x31)) * (-1 if k == 2 else 1))
        struct.pack_into("<i", table, target * 4, 0x0BADF00D)
        _, _, cap = run(read, 0x006B8360, 166, [source, target], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(table)),
            (scratch, bytes(0x30)),
            (record_page, bytes(0x300)),
            (0x006C1BD4, system),
            (0x006C8970, find_item),
        ], capture=[(table_addr, 0x400), (scratch, 0x30)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B8360, "source": source, "target": target, "recordKind": record_kind, "match": match,
                        "tableInHex": bytes(table).hex(),
                        "systemArg": struct.unpack_from("<I", s, 0)[0], "findThis": struct.unpack_from("<I", s, 4)[0],
                        "itemHex": s[0x10:0x24].hex(), "tableHex": bytes(cap[table_addr]).hex()})
    write("006B7FB4_family.json", vectors)


def effect_and_handle_vectors(read):
    """Batch 123: 0x006B863C effect spawn from the table cells, 0x006B8740 handle resolve and select."""
    scratch = 0x4012A000
    effect_addr = 0x4012E000
    owner_addr = 0x4012F000
    vectors = []

    def counter(slot):
        return b"\xa1" + struct.pack("<I", scratch + 0x40) + b"\x40\xa3" + struct.pack("<I", scratch + 0x40) + b"\xa3" + struct.pack("<I", scratch + slot)

    release = b"\x89\x0d" + struct.pack("<I", scratch) + b"\xc3"
    create = (b"\x8b\x44\x24\x04\x8b\x08\x89\x0d" + struct.pack("<I", scratch + 0x10) + b"\x8b\x48\x04\x89\x0d" + struct.pack("<I", scratch + 0x14)
              + b"\x8b\x44\x24\x08\x8b\x08\x89\x0d" + struct.pack("<I", scratch + 0x18) + b"\x8b\x48\x04\x89\x0d" + struct.pack("<I", scratch + 0x1C)
              + b"\xb8" + struct.pack("<I", effect_addr) + b"\xc3")
    set_a = b"\x89\x0d" + struct.pack("<I", scratch + 0x20) + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x24) + b"\xc2\x04\x00"
    set_b = (b"\x89\x0d" + struct.pack("<I", scratch + 0x28) + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x2C)
             + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 0x30) + b"\xc2\x08\x00")
    step1 = counter(0x34) + b"\xc3"
    step2 = counter(0x38) + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x3C) + b"\xc3"
    step3 = counter(0x44) + b"\xc3"
    for cells, prior, owner_present in (((100, -50, 3, -2, 7, 0x12345), 0x40130000, True),
                                         ((0x7FFFFFFF, -0x7FFFFFFF, 0x20000000, 0x0CCCCCCD, -1, 0), 0, False),
                                         ((16777217, 0, -1, 1, 0, 9), 0, True)):
        owner = bytearray(0x20)
        struct.pack_into("<H", owner, 0x1C, 0x8001)
        _, _, cap = run(read, 0x006B863C, 257, [], memory=[
            (0x00A954CC, struct.pack("<6i", *cells)),
            (0x00A95480, struct.pack("<I", prior)),
            (0x00A954A0, struct.pack("<I", 0x77)),
            (0x00A9C4F4, struct.pack("<I", 0x00060005)),
            (0x00A98478, struct.pack("<I", owner_addr if owner_present else 0)),
            (owner_addr, bytes(owner)),
            (scratch, bytes(0x48)),
            (0x007127B0, release),
            (0x0073C9CC, create),
            (0x0073CB1C, set_a),
            (0x0073CADC, set_b),
            (0x0071802C, step1),
            (0x00718198, step2),
            (0x00717D68, step3),
        ], capture=[(scratch, 0x48), (0x00A95480, 4), (0x00A954A0, 4), (owner_addr, 0x20)])
        s = bytes(cap[scratch])
        d = lambda o: struct.unpack_from("<I", s, o)[0]
        vectors.append({"entry": 0x006B863C, "cells": list(cells), "prior": prior, "ownerPresent": owner_present,
                        "released": d(0) == prior and prior != 0, "createHex": s[0x10:0x20].hex(),
                        "setAThis": d(0x20) == effect_addr, "setAArg": struct.unpack_from("<i", s, 0x24)[0],
                        "setBThis": d(0x28) == effect_addr, "setBArg": struct.unpack_from("<i", s, 0x2C)[0], "setBFlag": d(0x30),
                        "stepOrder": [d(0x34), d(0x38), d(0x44)], "stepArg": d(0x3C),
                        "effect": struct.unpack("<I", bytes(cap[0x00A95480]))[0], "mode": struct.unpack("<I", bytes(cap[0x00A954A0]))[0],
                        "ownerFlags": struct.unpack_from("<H", bytes(cap[owner_addr]), 0x1C)[0]})

    entity_base = 0x40130000
    select = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch) + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 4)
              + b"\xff\x05" + struct.pack("<I", scratch + 0x10) + b"\xc3")
    notify = b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 8) + b"\xff\x05" + struct.pack("<I", scratch + 0x14) + b"\xc3"
    # entity spec: None or (word, d4, x398, x3b4)
    target = 0x1234
    layouts = {
        "mixed": [None, (0x10, 0, 0, 0x99), (0x20, 0, 0, target), (0x4001, target, 0, 0), (0x30, 0, 0, target)],
        "busy": [(0x21, 0, 0, 0x99), (0x22, 0, 5, target), (0x4002, target, 0, 0)],
        "big": [(0x4003, 0x98, 0, target), (0x4004, target, 0, 0)],
        "none": [(0x10, 0, 0, 0x99), None],
    }
    for a, b, layout, mode, start in ((5, 0x77, "none", 2, 0), (-1, 0x78, "none", 2, 0), (target, 0x79, "mixed", 2, 3), (target, 0x7A, "mixed", 1, 3),
                                      (target, 0x7B, "busy", 2, 0), (target, 0x7C, "big", 2, 7), (target, 0x7D, "none", 2, 1), (0x10064, 0x7E, "mixed", 2, 2)):
        specs = layouts[layout]
        pointers = bytearray(0x80)
        memory = [(0x00A954CC, struct.pack("<i", a)), (0x00A954D0, struct.pack("<i", b)),
                  (0x00AAE168, struct.pack("<i", start)), (0x00AAE16C, struct.pack("<i", len(specs))),
                  (0x00AAFDB8, struct.pack("<i", mode)), (scratch, bytes(0x20)),
                  (0x007184B4, select), (0x00718930, notify)]
        for k, spec in enumerate(specs):
            if spec is None:
                continue
            addr = entity_base + k * 0x1000
            struct.pack_into("<I", pointers, (start + k) * 4, addr)
            e = bytearray(0x400)
            struct.pack_into("<H", e, 0x1C, spec[0])
            struct.pack_into("<i", e, 0xD4, spec[1])
            struct.pack_into("<i", e, 0x398, spec[2])
            struct.pack_into("<i", e, 0x3B4, spec[3])
            memory.append((addr, bytes(e)))
        memory.append((0x00AAD720, bytes(pointers)))
        _, _, cap = run(read, 0x006B8740, 188, [], memory=memory, capture=[(scratch, 0x20)])
        s = bytes(cap[scratch])
        d = lambda o: struct.unpack_from("<I", s, o)[0]
        vectors.append({"entry": 0x006B8740, "id": a, "arg": b, "layout": layout, "mode": mode, "start": start,
                        "selectCount": d(0x10), "notifyCount": d(0x14), "selectHandle": d(0), "selectArg": d(4), "notifyHandle": d(8)})
    write("006B863C_family.json", vectors)


def effect_table_and_arg_push_vectors(read):
    """Batch 124: 0x006B8834 table-bound area effect, 0x006B8B48/0x006B8B70 argument pushes, 0x006B8BD4 check store."""
    table_addr = 0x4011D000
    scratch = 0x4012A000
    effect_addr = 0x4012E000
    vectors = []

    release = b"\x89\x0d" + struct.pack("<I", scratch) + b"\xc3"
    create = (b"\x8b\x44\x24\x04\x8b\x08\x89\x0d" + struct.pack("<I", scratch + 0x10) + b"\x8b\x48\x04\x89\x0d" + struct.pack("<I", scratch + 0x14)
              + b"\x8b\x44\x24\x08\x8b\x08\x89\x0d" + struct.pack("<I", scratch + 0x18) + b"\x8b\x48\x04\x89\x0d" + struct.pack("<I", scratch + 0x1C)
              + b"\x8b\x44\x24\x0c\xa3" + struct.pack("<I", scratch + 0x04)
              + b"\xa1" + struct.pack("<I", 0x00A95480) + b"\xa3" + struct.pack("<I", scratch + 0x08)
              + b"\xb8" + struct.pack("<I", effect_addr) + b"\xc3")
    set_a = b"\x89\x0d" + struct.pack("<I", scratch + 0x20) + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x24) + b"\xc2\x04\x00"
    set_b = (b"\x89\x0d" + struct.pack("<I", scratch + 0x28) + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x2C)
             + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 0x30) + b"\xc2\x08\x00")
    set_c = b"\x89\x0d" + struct.pack("<I", scratch + 0x34) + b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x38) + b"\xc2\x04\x00"
    for cells, prior in (((100, -50, 3, -2, 7, 0x12345, 9, -8), 0x40130000),
                         ((0x7FFFFFFF, -0x7FFFFFFF, 0x20000000, 0x0CCCCCCD, -1, 0, 0x150, 0x7FFFFFFF), 0),
                         ((16777217, 0, -1, 1, 0, 9, -3, 2), 0)):
        _, _, cap = run(read, 0x006B8834, 247, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (0x00A954CC, struct.pack("<8i", *cells)),
            (0x00A95480, struct.pack("<I", prior)),
            (scratch, bytes(0x40)),
            (0x007127B0, release),
            (0x0073CBA0, create),
            (0x0073CB1C, set_a),
            (0x0073CADC, set_b),
            (0x0073CCD4, set_c),
        ], capture=[(scratch, 0x40), (0x00A95480, 4)])
        s = bytes(cap[scratch])
        d = lambda o: struct.unpack_from("<I", s, o)[0]
        vectors.append({"entry": 0x006B8834, "cells": list(cells), "prior": prior,
                        "released": d(0) == prior and prior != 0, "createHex": s[0x10:0x20].hex(),
                        "createTableOffset": (d(0x04) - table_addr) & 0xFFFFFFFF, "effectDuringCreate": d(0x08),
                        "setAThis": d(0x20) == effect_addr, "setAArg": struct.unpack_from("<i", s, 0x24)[0],
                        "setBThis": d(0x28) == effect_addr, "setBArg": struct.unpack_from("<i", s, 0x2C)[0], "setBFlag": d(0x30),
                        "setCThis": d(0x34) == effect_addr, "setCArg": struct.unpack_from("<i", s, 0x38)[0],
                        "effect": struct.unpack("<I", bytes(cap[0x00A95480]))[0]})

    for entry, base_cell, base, arg, count in ((0x006B8B48, 0x00A954B0, table_addr, 0x1FF, 0), (0x006B8B48, 0x00A954B0, 0xFFFFFFF0, 0x7, 3),
                                               (0x006B8B70, 0x00A954AC, 0x40140000, 0x1FFFF, 1), (0x006B8B70, 0x00A954AC, 0xFFFFFF00, 0x0041, 5)):
        _, _, cap = run(read, entry, 38, [arg], memory=[
            (base_cell, struct.pack("<I", base)),
            (0x00A954C8, struct.pack("<i", count)),
            (0x00A954CC, bytes(0x20)),
        ], capture=[(0x00A954C8, 4), (0x00A954CC, 0x20)])
        vectors.append({"entry": entry, "base": base, "arg": arg, "count": count,
                        "countAfter": struct.unpack("<i", bytes(cap[0x00A954C8]))[0], "cellsHex": bytes(cap[0x00A954CC]).hex()})

    for index, word, extra, answer in ((0x2C4, 0x12345, 0x77, 5), (0xFF, 0xFFFF, -1, 0)):
        check = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch) + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 4)
                 + b"\xb8" + struct.pack("<i", answer) + b"\xc3")
        _, _, cap = run(read, 0x006B8BD4, 58, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(0x400)),
            (0x00A954CC, struct.pack("<iii", index, word, extra)),
            (scratch, bytes(8)),
            (0x00616A64, check),
        ], capture=[(table_addr, 0x400), (scratch, 8)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B8BD4, "index": index, "word": word, "extra": extra, "answer": answer,
                        "checkWord": struct.unpack_from("<i", s, 0)[0], "checkExtra": struct.unpack_from("<i", s, 4)[0],
                        "tableHex": bytes(cap[table_addr]).hex()})
    write("006B8834_family.json", vectors)


def record_copy_and_preset_vectors(read):
    """Batch 125: 0x006B8C44 record copy into the table, 0x006B8D48 descriptor state, 0x006B8D98 preset selector."""
    table_addr = 0x4011D000
    scratch = 0x4012A000
    object_page = 0x4012B000
    vectors = []

    fill = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch) + b"\x8b\x44\x24\x08\x8b\xc8"
            + b"".join(b"\xc7\x41" + bytes([k * 4]) + struct.pack("<i", (k * 0x01010101 + 0x10203) * (-1 if k % 3 == 0 else 1)) for k in range(15))
            + b"\xc3")
    for word, index in ((0x12345, 3), (0xFFFF, 0x1F1), (0x0007, 0xF5)):
        _, _, cap = run(read, 0x006B8C44, 150, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(0x500)),
            (0x00A954CC, struct.pack("<ii", word, index)),
            (scratch, bytes(4)),
            (0x0077E2E0, fill),
        ], capture=[(table_addr, 0x500), (scratch, 4)])
        vectors.append({"entry": 0x006B8C44, "word": word, "index": index,
                        "fillArg": struct.unpack("<i", bytes(cap[scratch]))[0], "tableHex": bytes(cap[table_addr]).hex()})

    pattern = bytes(range(0x30, 0x44))
    describe = (b"\x8b\x44\x24\x04"
                + b"".join(b"\xc7\x40" + bytes([k]) + pattern[k:k + 4] for k in range(0, 20, 4))
                + b"\xc2\x04\x00")
    for found, answer, index in ((True, 7, 5), (True, 0, 0x1FF), (False, 1, 9)):
        lookup = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch)
                  + (b"\xb8" + struct.pack("<I", object_page) if found else b"\x31\xc0") + b"\xc3")
        query = (b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch + 8) + b"\xb9\x05\x00\x00\x00\xf3\xa5\x5f\x5e"
                 + b"\xb8" + struct.pack("<i", answer) + b"\xc3")
        _, _, cap = run(read, 0x006B8D48, 80, [], memory=[
            (0x00A954B0, struct.pack("<I", table_addr)),
            (table_addr, bytes(0x400)),
            (0x00A954CC, struct.pack("<Ii", 0x00080004, index)),
            (scratch, bytes(0x20)),
            (object_page, bytes(0x10)),
            (0x005C5528, lookup),
            (0x005C425C, describe),
            (0x005D29E4, query),
        ], capture=[(table_addr, 0x400), (scratch, 0x20)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B8D48, "found": found, "answer": answer, "index": index, "patternHex": pattern.hex(),
                        "lookupArg": struct.unpack_from("<I", s, 0)[0], "queriedHex": s[8:0x1C].hex(),
                        "tableHex": bytes(cap[table_addr]).hex()})

    for selection in (0, 7, 0x11, 0x12, 0xFFFFFFFF):
        _, _, cap = run(read, 0x006B8D98, 217, [], memory=[
            (0x00A954CC, struct.pack("<I", selection)),
            (0x00AC9D4C, bytes([0xEE]) * 0x24),
        ], capture=[(0x00AC9D4C, 0x24)])
        vectors.append({"entry": 0x006B8D98, "selection": selection, "stateHex": bytes(cap[0x00AC9D4C]).hex()})
    write("006B8C44_family.json", vectors)


def cell_record_submit_vectors(read):
    """Batch 126: 0x006B8EEC / 0x006B8FA4 / 0x006B9018 cell records submitted through 0x8003E0."""
    scratch = 0x4012A000
    vectors = []

    def submit(size):
        return (b"\x89\x0d" + struct.pack("<I", scratch + 0x40)
                + b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch) + b"\xb9" + struct.pack("<I", size // 4) + b"\xf3\xa5\x5f\x5e\xc3")

    cell_sets = ((0x11223344, 0x55667788, 0x99AABBCC, 0xDDEEFF01, 0x12345678, 0x9ABCDEF0, 0x0F1E2D3C, 0x4B5A6978),
                 (0xFFFFFFFF, 0, 0x80, 0x7F, 0x100, 0xFFFF0001, 0x00018000, 0xFFFE7FFF))
    for entry, size, length in ((0x006B8EEC, 0x30, 181), (0x006B8FA4, 0x1C, 115), (0x006B9018, 0x38, 157)):
        for cells, target in zip(cell_sets, (0x00051234, 0xFFFF8001)):
            _, _, cap = run(read, entry, length, [], memory=[
                (0x00A954CC, struct.pack("<8I", *cells)),
                (0x00A9C4F4, struct.pack("<I", target)),
                (0x00A95504, bytes([0xEE]) * 8),
                (scratch, bytes(0x44)),
                (0x008003E0, submit(size)),
            ], capture=[(scratch, 0x44), (0x00A95504, 8)])
            s = bytes(cap[scratch])
            vectors.append({"entry": entry, "cells": list(cells), "target": target,
                            "submitted": struct.unpack_from("<I", s, 0x40)[0] != 0, "recordHex": s[0:size].hex(),
                            "savedHex": bytes(cap[0x00A95504]).hex()})
    write("006B8EEC_family.json", vectors)


def short_record_and_slot_status_vectors(read):
    """Batch 127: 0x006B90B8 / 0x006B9104 short records via 0x8003E0, 0x006B915C slot status record via 0x800518."""
    scratch = 0x4012A000
    slot_addr = 0x4012C000
    vectors = []

    def submit(target, size):
        return (b"\x89\x0d" + struct.pack("<I", scratch + 0x40)
                + b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch) + b"\xb9" + struct.pack("<I", size // 4) + b"\xf3\xa5\x5f\x5e\xc3")

    cell_sets = ((0x11223344, 0x55667788, 0x99AABBCC, 0xDDEEFF01, 0x12345678), (0xFFFFFFFF, 0, 0x80, 0x7F, 0xFFFF0001))
    for entry, length in ((0x006B90B8, 74), (0x006B9104, 88)):
        for cells, target in zip(cell_sets, (0x00051234, 0xFFFF8001)):
            _, _, cap = run(read, entry, length, [], memory=[
                (0x00A954CC, struct.pack("<5I", *cells)),
                (0x00A9C4F4, struct.pack("<I", target)),
                (scratch, bytes(0x44)),
                (0x008003E0, submit(target, 12)),
            ], capture=[(scratch, 0x44)])
            s = bytes(cap[scratch])
            vectors.append({"entry": entry, "cells": list(cells), "target": target,
                            "submitted": struct.unpack_from("<I", s, 0x40)[0] != 0, "recordHex": s[0:12].hex()})

    for slot_found, cell, mode, word, target in ((True, 0x11223344, 0x0000AB07, 0x12345681, 0x00051234), (True, -1, 0xFFFFFFFF, 0xFF, 0xFFFF8001),
                                                 (False, 5, 6, 7, 0x00000009)):
        find_slot = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x48)
                     + (b"\xb8" + struct.pack("<I", slot_addr) if slot_found else b"\x31\xc0") + b"\xc3")
        query = b"\x89\x0d" + struct.pack("<I", scratch + 0x4C) + b"\xb8" + struct.pack("<I", word) + b"\xc3"
        slot = bytearray(0x50)
        struct.pack_into("<i", slot, 0x38, -1234567)
        struct.pack_into("<I", slot, 0x40, 0xCAFEBABE)
        _, _, cap = run(read, 0x006B915C, 153, [], memory=[
            (0x00A954CC, struct.pack("<i", cell)),
            (0x00A9C4F4, struct.pack("<I", target)),
            (0x00AAFCA0, struct.pack("<I", mode)),
            (0x00A95598, bytes([0xEE]) * 0x18),
            (scratch, bytes(0x50)),
            (slot_addr, bytes(slot)),
            (0x0068D5A8, find_slot),
            (0x007BA980, query),
            (0x00800518, submit(target, 16)),
        ], capture=[(scratch, 0x50), (0x00A95598, 0x18)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B915C, "slotFound": slot_found, "cell": cell, "mode": mode, "word": word, "target": target,
                        "slotArg": struct.unpack_from("<I", s, 0x48)[0], "queryOnSlot": struct.unpack_from("<I", s, 0x4C)[0] == slot_addr,
                        "submitted": struct.unpack_from("<I", s, 0x40)[0] != 0, "recordHex": s[0:16].hex(),
                        "pendingHex": bytes(cap[0x00A95598]).hex()})
    write("006B90B8_family.json", vectors)


def flagged_record_vectors(read):
    """Batch 128: 0x006B920C / 0x006B9294 / 0x006B932C records via 0x8003E0, 0x006B93C4 global store."""
    scratch = 0x4012A000
    vectors = []

    def submit(size):
        return (b"\x89\x0d" + struct.pack("<I", scratch + 0x40)
                + b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch) + b"\xb9" + struct.pack("<I", size // 4) + b"\xf3\xa5\x5f\x5e\xc3")

    cell_sets = ((0x11223344, 0x55667788, 0x99AABBCC, 0xDDEEFF01, 0x12345678, 0x9ABCDEF0, 0x0F1E2D3C, 0x4B5A6978),
                 (0xFFFFFFFF, 0, 0x80, 0x7F, 0x100, 0xFFFF0001, 0x00018000, 0xFFFE7FFF))
    for entry, size, length in ((0x006B920C, 0x24, 133), (0x006B9294, 0x2C, 150), (0x006B932C, 0x2C, 150)):
        for cells, target in zip(cell_sets, (0x00051234, 0xFFFF8001)):
            _, _, cap = run(read, entry, length, [], memory=[
                (0x00A954CC, struct.pack("<8I", *cells)),
                (0x00A9C4F4, struct.pack("<I", target)),
                (scratch, bytes(0x44)),
                (0x008003E0, submit(size)),
            ], capture=[(scratch, 0x44)])
            s = bytes(cap[scratch])
            vectors.append({"entry": entry, "cells": list(cells), "target": target,
                            "submitted": struct.unpack_from("<I", s, 0x40)[0] != 0, "recordHex": s[0:size].hex()})

    for value in (0x12345678, -1):
        _, _, cap = run(read, 0x006B93C4, 11, [], memory=[
            (0x00A954CC, struct.pack("<i", value)),
            (0x009F766C, struct.pack("<I", 0xEEEEEEEE)),
        ], capture=[(0x009F766C, 4)])
        vectors.append({"entry": 0x006B93C4, "value": value, "stored": struct.unpack("<i", bytes(cap[0x009F766C]))[0]})
    write("006B920C_family.json", vectors)


def text_append_vectors(read):
    """Batch 129: 0x006B941C slot record, 0x006B94CC text append and its 0x6B94A0/94F4/9524/9550 callers."""
    scratch = 0x4012A000
    slot_addr = 0x4012C000
    text_buf = 0x40131000
    strings = 0x40132000
    vectors = []

    submit = (b"\x89\x0d" + struct.pack("<I", scratch + 0x40)
              + b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch) + b"\xb9\x04\x00\x00\x00\xf3\xa5\x5f\x5e\xc3")
    for slot_found, cells, mode, word, target in ((True, (0x11223344, -5, 0x7FFFFFFF), 0x0000AB07, 0x12345681, 0x00051234),
                                                  (False, (1, 2, 3), 6, 7, 0x00000009)):
        find_slot = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x48)
                     + (b"\xb8" + struct.pack("<I", slot_addr) if slot_found else b"\x31\xc0") + b"\xc3")
        query = b"\x89\x0d" + struct.pack("<I", scratch + 0x4C) + b"\xb8" + struct.pack("<I", word) + b"\xc3"
        _, _, cap = run(read, 0x006B941C, 131, [], memory=[
            (0x00A954CC, struct.pack("<3i", *cells)),
            (0x00A9C4F4, struct.pack("<I", target)),
            (0x00AAFCA0, struct.pack("<I", mode)),
            (scratch, bytes(0x50)),
            (slot_addr, bytes(0x10)),
            (0x0068D5A8, find_slot),
            (0x007BA980, query),
            (0x00800518, submit),
        ], capture=[(scratch, 0x50)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B941C, "slotFound": slot_found, "cells": list(cells), "mode": mode, "word": word, "target": target,
                        "slotArg": struct.unpack_from("<I", s, 0x48)[0], "queryOnSlot": struct.unpack_from("<I", s, 0x4C)[0] == slot_addr,
                        "submitted": struct.unpack_from("<I", s, 0x40)[0] != 0, "recordHex": s[0:16].hex()})

    def text_memory(extra):
        return [(text_buf, bytes([0xEE]) * 0x100), (0x00A95510, struct.pack("<I", text_buf + 6)), (strings, bytes(0x200))] + extra

    def text_result(cap):
        cursor = struct.unpack("<I", bytes(cap[0x00A95510]))[0]
        return {"cursorAdvance": cursor - (text_buf + 6), "bufferHex": bytes(cap[text_buf]).hex()}

    for text in ("Hello", "", "Ragolé テスト"):
        _, _, cap = run(read, 0x006B94CC, 38, [], registers={"eax": strings},
                        memory=text_memory([(strings, (text + "\0").encode("utf-16-le"))]),
                        capture=[(text_buf, 0x100), (0x00A95510, 4)])
        vectors.append({"entry": 0x006B94CC, "text": text, **text_result(cap)})

    name = "Sonic☆Team"
    for slot_found in (True, False):
        find_slot = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch)
                     + (b"\xb8" + struct.pack("<I", slot_addr) if slot_found else b"\x31\xc0") + b"\xc3")
        get_name = b"\x89\x0d" + struct.pack("<I", scratch + 4) + b"\xb8" + struct.pack("<I", strings) + b"\xc3"
        _, _, cap = run(read, 0x006B94A0, 43, [], memory=text_memory([
            (strings, (name + "\0").encode("utf-16-le")), (0x00A9C4F4, struct.pack("<I", 0x00020001)), (scratch, bytes(8)),
            (slot_addr, bytes(0x10)), (0x0068D5A8, find_slot), (0x006936B4, get_name)]),
            capture=[(text_buf, 0x100), (0x00A95510, 4), (scratch, 8)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B94A0, "slotFound": slot_found, "name": name,
                        "slotArg": struct.unpack_from("<I", s, 0)[0], "nameOnSlot": struct.unpack_from("<I", s, 4)[0] == slot_addr, **text_result(cap)})

    job = "HUmar"
    for slot_found in (True, False):
        find_slot = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch)
                     + (b"\xb8" + struct.pack("<I", slot_addr) if slot_found else b"\x31\xc0") + b"\xc3")
        get_job = b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 4) + b"\xb8" + struct.pack("<I", strings) + b"\xc3"
        slot = bytearray(0x980)
        struct.pack_into("<I", slot, 0x964, 0x000000A0)
        _, _, cap = run(read, 0x006B94F4, 48, [], memory=text_memory([
            (strings, (job + "\0").encode("utf-16-le")), (0x00A9C4F4, struct.pack("<I", 0x00020001)), (scratch, bytes(8)),
            (slot_addr, bytes(slot)), (0x0068D5A8, find_slot), (0x007930FC, get_job)]),
            capture=[(text_buf, 0x100), (0x00A95510, 4), (scratch, 8)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B94F4, "slotFound": slot_found, "job": job,
                        "slotArg": struct.unpack_from("<I", s, 0)[0], "jobArg": struct.unpack_from("<I", s, 4)[0], **text_result(cap)})

    def swprintf_stub(count, last):
        """Record the swprintf arguments and write count-1 'Z' plus last (0 terminates after them)."""
        record = b"".join(b"\x8b\x44\x24" + bytes([4 * k]) + b"\xa3" + struct.pack("<I", scratch + 0x1C + 4 * k) for k in range(1, 5))
        body = (b"\x57\x8b\x7c\x24\x08\xb9" + struct.pack("<I", count - 1) + b"\x66\xb8\x5a\x00\xf3\x66\xab"
                + b"\x66\xc7\x07" + struct.pack("<H", last) + b"\x5f\xc3")
        return record + body

    def format_result(cap):
        s = bytes(cap[scratch])
        fmt = struct.unpack_from("<I", s, 0x24)[0]
        return {"formatAddress": fmt, "formatText": bytes(read(fmt, 0x20)).decode("utf-16-le").split("\0")[0],
                "formatArgs": [struct.unpack_from("<I", s, 0x28)[0], struct.unpack_from("<I", s, 0x2C)[0]]}

    _, _, cap = run(read, 0x006B9524, 44, [], memory=text_memory([(scratch, bytes(0x40)), (0x00857E29, swprintf_stub(6, 0))]),
                    capture=[(text_buf, 0x100), (0x00A95510, 4), (scratch, 0x40)])
    vectors.append({"entry": 0x006B9524, **format_result(cap), **text_result(cap)})

    for prefix, suffix in (("Pioneer2", "Forest"), ("", "")):
        get_suffix = b"\xb8" + struct.pack("<I", strings + 0x100) + b"\xc3"
        _, _, cap = run(read, 0x006B9550, 61, [], memory=text_memory([
            (strings + 0x100, (suffix + "\0").encode("utf-16-le")), (0x00A95A8C, (prefix + "\0").encode("utf-16-le")), (0x006BD4D4, get_suffix),
            (scratch, bytes(0x40)), (0x00857E29, swprintf_stub(64, 0x59))]),
            capture=[(text_buf, 0x100), (0x00A95510, 4), (scratch, 0x40)])
        result = format_result(cap)
        result["formatArgs"][1] -= strings + 0x100
        vectors.append({"entry": 0x006B9550, "prefix": prefix, "suffix": suffix, **result, **text_result(cap)})
    write("006B941C_family.json", vectors)


def text_source_vectors(read):
    """Batch 130: 0x006B9590..0x006B9670 text commands appending titles, item names and global strings; 0x006B96A4."""
    scratch = 0x4012A000
    text_buf = 0x40131000
    strings = 0x40132000
    vectors = []

    def text_memory(extra):
        return [(text_buf, bytes([0xEE]) * 0x100), (0x00A95510, struct.pack("<I", text_buf + 6)), (strings, bytes(0x200)), (scratch, bytes(0x40))] + extra

    def text_result(cap):
        cursor = struct.unpack("<I", bytes(cap[0x00A95510]))[0]
        return {"cursorAdvance": cursor - (text_buf + 6), "bufferHex": bytes(cap[text_buf]).hex()}

    capture = [(text_buf, 0x100), (0x00A95510, 4), (scratch, 0x40)]
    wide = lambda text: (text + "\0").encode("utf-16-le")
    # swprintf("%s", s) stub: records buffer and format, then copies s like the real "%s" conversion.
    swprintf_s = (b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 0x20)
                  + b"\x56\x57\x8b\x7c\x24\x0c\x8b\x74\x24\x14"
                  + b"\x66\x8b\x06\x66\x89\x07\x83\xc6\x02\x83\xc7\x02\x66\x85\xc0\x75\xf0\x5f\x5e\xc3")
    for title in ("Hunter", "", "T" * 63):
        _, _, cap = run(read, 0x006B9590, 56, [], memory=text_memory([
            (strings, wide(title)), (0x004DA868, b"\xb8" + struct.pack("<I", strings) + b"\xc3"), (0x00857E29, swprintf_s)]), capture=capture)
        fmt = struct.unpack_from("<I", bytes(cap[scratch]), 0x20)[0]
        vectors.append({"entry": 0x006B9590, "title": title, "formatAddress": fmt,
                        "formatText": bytes(read(fmt, 8)).decode("utf-16-le").split("\0")[0], **text_result(cap)})

    for name, terminate in (("Saber", True), ("N" * 64, False)):
        encoded = name.encode("utf-16-le") + (b"\0\0" if terminate else b"")
        describe = (b"\x89\x0d" + struct.pack("<I", scratch + 0x24)
                    + b"\x56\x57\x8b\x7c\x24\x0c\xbe" + struct.pack("<I", strings) + b"\xb9" + struct.pack("<I", len(encoded))
                    + b"\xf3\xa4\x5f\x5e\xc2\x04\x00")
        _, _, cap = run(read, 0x006B95C8, 47, [], memory=text_memory([(strings, encoded), (0x005D2AAC, describe)]), capture=capture)
        vectors.append({"entry": 0x006B95C8, "name": name, "terminated": terminate,
                        "describeThis": struct.unpack_from("<I", bytes(cap[scratch]), 0x24)[0], **text_result(cap)})

    for entry, address in ((0x006B95F8, 0x00A95540), (0x006B9608, 0x00A95560)):
        _, _, cap = run(read, entry, 13, [], memory=text_memory([(address, wide("Global"))]), capture=capture)
        vectors.append({"entry": entry, "text": "Global", **text_result(cap)})

    record_page = 0x40140000
    for found in (True, False):
        system = b"\xb8" + struct.pack("<I", record_page if found else 0) + b"\xc3"
        record = bytearray(0x2900)
        record[0x2880:0x2880 + 14] = wide("Player")
        _, _, cap = run(read, 0x006B9618, 40, [], memory=text_memory([(record_page, bytes(record)), (0x006C1BD4, system)]), capture=capture)
        vectors.append({"entry": 0x006B9618, "found": found, "text": "Player", **text_result(cap)})

    for entry, length in ((0x006B9640, 47), (0x006B9670, 49)):
        for text in ("Ragol", ""):
            extra = [(0x00A49870, wide(text))] if entry == 0x006B9640 else [(strings + 0x100, wide(text)), (0x00A9A9A4, struct.pack("<I", strings + 0x100))]
            _, _, cap = run(read, entry, length, [], memory=text_memory(extra), capture=capture)
            vectors.append({"entry": entry, "text": text, **text_result(cap)})

    for arg, target in ((0x1234, 0x00051234), (-1, 0xFFFF8001)):
        first = b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch) + b"\xff\x05" + struct.pack("<I", scratch + 0x10) + b"\xc3"
        second = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 4) + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 8)
                  + b"\xa1" + struct.pack("<I", scratch + 0x10) + b"\xa3" + struct.pack("<I", scratch + 0x14) + b"\xc3")
        _, _, cap = run(read, 0x006B96A4, 30, [arg], memory=[
            (0x00A9C4F4, struct.pack("<I", target)), (scratch, bytes(0x20)), (0x006163A0, first), (0x00616A2C, second)],
            capture=[(scratch, 0x20)])
        s = bytes(cap[scratch])
        vectors.append({"entry": 0x006B96A4, "arg": arg, "target": target,
                        "firstArg": struct.unpack_from("<i", s, 0)[0], "secondTarget": struct.unpack_from("<i", s, 4)[0],
                        "secondArg": struct.unpack_from("<i", s, 8)[0], "firstBeforeSecond": struct.unpack_from("<I", s, 0x14)[0] == 1})
    write("006B9590_family.json", vectors)


def global_store_and_range_vectors(read):
    """Batch 131: 0x006B96C4..0x006B9BC0 global stores, the 0x006B9720 range flags, 0x006B993C, 0x006B9A54 file names, 0x006B9B44/9B84 records."""
    scratch = 0x4012A000
    table = 0x4011D000
    slot_addr = 0x4012C000
    strings = 0x40132000
    vectors = []
    fill = lambda n: bytes([0xEE]) * n

    def simple(entry, length, args, regions, extra=()):
        _, _, cap = run(read, entry, length, list(args), memory=[(a, fill(n)) for a, n in regions] + list(extra),
                        capture=list(regions))
        return {("region%X" % a): bytes(cap[a]).hex() for a, _ in regions}

    vectors.append({"entry": 0x006B96C4, **simple(0x006B96C4, 31, [], [(0x00A9558C, 12)])})
    for a, b in ((0x12345678, 0x40131006), (-1, 0)):
        vectors.append({"entry": 0x006B96E4, "first": a, "second": b, **simple(0x006B96E4, 20, [a, b], [(0x00A9550C, 8)])})
    for cells in ((0x11223344, 0x55667788, 0x99AABBCC), (0xFFFFFFFF, 0x00010000, 0x8001)):
        vectors.append({"entry": 0x006B96F8, "cells": list(cells),
                        **simple(0x006B96F8, 38, [], [(0x00A95588, 4), (0x00A954FC, 8)], [(0x00A954CC, struct.pack("<3I", *cells))])})
    for entry, length in ((0x006B9870, 11), (0x006B987C, 11)):
        vectors.append({"entry": entry, **simple(entry, length, [], [(0x009C6094, 4)])})
    vectors.append({"entry": 0x006B98E4, **simple(0x006B98E4, 40, [], [(0x00A95514, 0x30)])})
    for entry, address in ((0x006B990C, 0x00A95F70), (0x006B9924, 0x00A95F64)):
        vectors.append({"entry": entry, **simple(entry, 11, [], [(address, 4)])})
    vectors.append({"entry": 0x006B9BC0, **simple(0x006B9BC0, 73, [], [(0x00A955E0, 0x48)])})

    # 0x006B9720 range flags: four slots (0..3) at 0x100 strides, XZ position at +0x38/+0x40.
    find_slot = (b"\x8b\x44\x24\x04\x8b\x04\x85" + struct.pack("<I", scratch + 0x40) + b"\xc3")
    cases = (
        (4, 10, (0, 0, 5), ((3, 4), (3, 5), None, (-1, 1))),
        (0xFF, 0xFE, (2, -7, -3), ((2, -7), (5, -7), (2, -4), (4, -9))),
        (0x10, 0x20, (100, 50, 0), ((100, 50), None, None, None)),
        (0x30, 0x40, (-20, 8, 6), (None, None, None, None)),
    )
    for origin, first_flag, (x, z, radius), positions in cases:
        cells = bytearray(struct.pack("<256i", *[0x01010000 + i for i in range(256)]))
        for k, value in enumerate((x, z, radius)):
            struct.pack_into("<i", cells, ((origin + k) & 0xFF) * 4, value)
        slots = bytearray(0x400)
        pointers = []
        for i, pos in enumerate(positions):
            if pos is None:
                pointers.append(0)
                continue
            struct.pack_into("<f", slots, i * 0x100 + 0x38, float(pos[0]))
            struct.pack_into("<f", slots, i * 0x100 + 0x3C, 777.0)
            struct.pack_into("<f", slots, i * 0x100 + 0x40, float(pos[1]))
            pointers.append(slot_addr + i * 0x100)
        _, _, cap = run(read, 0x006B9720, 157, [origin, first_flag], memory=[
            (0x00A954B0, struct.pack("<I", table)), (table, bytes(cells)), (slot_addr, bytes(slots)),
            (scratch, bytes(0x40) + struct.pack("<4I", *pointers)), (0x0068D5A8, find_slot)], capture=[(table, 0x400)])
        vectors.append({"entry": 0x006B9720, "origin": origin, "firstFlag": first_flag,
                        "positions": [None if p is None else list(p) for p in positions],
                        "tableBeforeHex": bytes(cells).hex(), "tableHex": bytes(cap[table]).hex()})

    # 0x006B993C: target slot gets 0x693660 then 0x68CDA4 (thiscall).
    for found, target in ((True, 0x00051234), (False, 0xFFFF8001)):
        stub = lambda off: (b"\x89\x0d" + struct.pack("<I", scratch + off) + b"\xff\x05" + struct.pack("<I", scratch + 0x20)
                            + b"\xa1" + struct.pack("<I", scratch + 0x20) + b"\xa3" + struct.pack("<I", scratch + off + 4) + b"\xc3")
        find = b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x18) + b"\xb8" + struct.pack("<I", slot_addr if found else 0) + b"\xc3"
        _, _, cap = run(read, 0x006B993C, 37, [], memory=[
            (0x00A9C4F4, struct.pack("<I", target)), (scratch, bytes(0x40)),
            (0x0068D5A8, find), (0x00693660, stub(0)), (0x0068CDA4, stub(8))], capture=[(scratch, 0x40)])
        s = struct.unpack_from("<8I", bytes(cap[scratch]))
        vectors.append({"entry": 0x006B993C, "found": found, "target": target, "slotArg": s[6],
                        "firstThis": s[0] == slot_addr, "firstOrder": s[1], "secondThis": s[2] == slot_addr, "secondOrder": s[3]})

    # 0x006B9A54: 0x78E574(dst, name, suffix) builds the language .bin and the _j.dat names.
    build = (b"\x8b\x0d" + struct.pack("<I", scratch + 0x3C)
             + b"\x8b\x44\x24\x04\x89\x81" + struct.pack("<I", scratch)
             + b"\x8b\x44\x24\x08\x89\x81" + struct.pack("<I", scratch + 4)
             + b"\x8b\x44\x24\x0c\x89\x81" + struct.pack("<I", scratch + 8)
             + b"\x83\x05" + struct.pack("<I", scratch + 0x3C) + b"\x0c\xc3")
    for language in (0, 1, 2, 3, 4, 5, -1):
        _, _, cap = run(read, 0x006B9A54, 183, [strings], memory=[
            (0x00A9CD44, struct.pack("<i", language)), (strings, b"bm_ene\0"), (scratch, bytes(0x40)), (0x0078E574, build)],
            capture=[(scratch, 0x40)])
        s = bytes(cap[scratch])
        calls = []
        for i in range(struct.unpack_from("<I", s, 0x3C)[0] // 12):
            dst, src, suffix = struct.unpack_from("<3I", s, i * 12)
            calls.append({"destination": dst, "sourceIsName": src == strings, "suffix": bytes(read(suffix, 8)).split(b"\0")[0].decode()})
        vectors.append({"entry": 0x006B9A54, "language": language, "name": "bm_ene", "calls": calls})

    submit = (b"\x89\x0d" + struct.pack("<I", scratch + 0x40)
              + b"\x56\x57\x89\xce\xbf" + struct.pack("<I", scratch) + b"\xb9\x03\x00\x00\x00\xf3\xa5\x5f\x5e\xc3")
    for entry, length in ((0x006B9B44, 62), (0x006B9B84, 60)):
        for a, b, c in ((0x00051234, 0x0000ABCD, 0x00077777), (-1, 0x8001, -2)):
            args = [a, b] + ([c] if entry == 0x006B9B84 else [])
            _, _, cap = run(read, entry, length, args, memory=[
                (0x00A9CD68, struct.pack("<i", c)), (scratch, bytes(0x44)), (0x008003E0, submit)], capture=[(scratch, 0x44)])
            s = bytes(cap[scratch])
            vectors.append({"entry": entry, "first": a, "second": b, "third": c,
                            "submitted": struct.unpack_from("<I", s, 0x40)[0] != 0, "recordHex": s[0:12].hex()})
    write("006B96C4_family.json", vectors)


def quest_file_load_vectors(read):
    """Batch 132: 0x006B9C0C quest data dispatch, 0x006B9CC4 .dat file load, 0x006B9FC8 / 0x006BA2F8 .bin load and numbering, 0x006BA3E8."""
    import hashlib
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    strings = 0x40132000
    object_table = 0x40150000
    enemy_table = 0x40160000
    vectors = []

    def logger(ident, arg=None, extra=b""):
        """Append (ident, arg) to the call log; arg is 'eax', 'stack', or None (records the 0xA9564C dword)."""
        code = b"\x8b\x44\x24\x04" if arg == "stack" else (b"\xa1" + struct.pack("<I", 0x00A9564C) if arg is None else b"")
        code += (b"\x8b\x0d" + struct.pack("<I", count)
                 + b"\xc7\x04\xcd" + struct.pack("<II", log, ident)
                 + b"\x89\x04\xcd" + struct.pack("<I", log + 4)
                 + b"\xff\x05" + struct.pack("<I", count))
        return code + extra

    code_page = 0x40180000

    def place(memory):
        """Put stub bodies on a code page and jump to them (push/ret), since some stubbed callees sit 0x20 apart."""
        out = []
        for i, (address, data) in enumerate(memory):
            if address < 0x01000000 and data[-1:] == b"\xc3" and address not in (0x00A955E0, 0x00A96174):
                body_addr = code_page + i * 0x80
                out += [(body_addr, data), (address, b"\x68" + struct.pack("<I", body_addr) + b"\xc3")]
            else:
                out.append((address, data))
        return out

    def read_log(cap):
        s = bytes(cap[scratch])
        n = struct.unpack_from("<I", s, 0xF0)[0]
        return [list(struct.unpack_from("<II", s, 0x100 + i * 8)) for i in range(n)]

    def counters_for(ident):
        values = (0x00010000 + ident * 0x111, 0xFFFF8000 + ident, 0x100 * ident + 7, ident * 3 + 1)
        return b"".join(b"\xc7\x05" + struct.pack("<II", 0x00AAFEDC + 4 * k, v) for k, v in enumerate(values))

    # 0x006BA3E8: zeroes nine dwords at 0xA95628.
    _, _, cap = run(read, 0x006BA3E8, 34, [], memory=[(0x00A95628, bytes([0xEE]) * 0x28)], capture=[(0x00A95628, 0x28)])
    vectors.append({"entry": 0x006BA3E8, "regionA95628": bytes(cap[0x00A95628]).hex()})

    # 0x006B9C0C: dispatch on 0xA955E0, then 0x7BA3CC(word E0), 0x7BA3EC(word DC), copy E8/E4 to 0xAB02B4/B0, 0x810238, 0x8102A4.
    for mode in range(7):
        memory = [
            (0x00A955E0, struct.pack("<i", mode)), (0x00A96174, struct.pack("<I", 0x40171000)),
            (0x00AAFEDC, bytes([0xEE]) * 16), (0x00AB02B0, bytes([0xEE]) * 8), (scratch, bytes(0x300)),
            (0x006BA2F8, logger(1, "eax", counters_for(1) + b"\xc3")),
            (0x006B9FC8, logger(2, "eax", counters_for(2) + b"\xc3")),
            (0x006CF5C0, logger(3, "eax", b"\xb8" + struct.pack("<I", 0x40172000) + b"\xc3")),
            (0x006B9D04, logger(4, "eax", counters_for(4) + b"\xc3")),
            (0x006B9CC4, logger(5, "eax", counters_for(5) + b"\xc3")),
            (0x007BA3CC, logger(6, "stack", b"\xc3")), (0x007BA3EC, logger(7, "stack", b"\xc3")),
            (0x00810238, logger(8, "eax", b"\xc3")), (0x008102A4, logger(9, "eax", b"\xc3")),
        ]
        _, _, cap = run(read, 0x006B9C0C, 178, [], memory=place(memory), capture=[(scratch, 0x300), (0x00AAFEDC, 16), (0x00AB02B0, 8)])
        calls = read_log(cap)
        for call in calls:
            if call[0] in (8, 9):
                call[1] = 0
        vectors.append({"entry": 0x006B9C0C, "mode": mode, "storedBuffer": 0x40171000, "preparedBuffer": 0x40172000, "calls": calls,
                        "counters": list(struct.unpack("<4I", bytes(cap[0x00AAFEDC]))),
                        "stageCounts": list(struct.unpack("<2I", bytes(cap[0x00AB02B0])))})

    # 0x006B9CC4 (.dat) and 0x006BA2F8 (.bin): size 0x5B9328, allocate 0x82E940, read 0x5B9910, parse, free 0x82E960.
    for entry, length in ((0x006B9CC4, 59), (0x006BA2F8, 237)):
        for size, buffer in ((-1, 0x40173000), (0x200, 0), (0x200, 0x40173000)):
            memory = [
                (strings, b"quest01_j.dat\0"), (scratch, bytes(0x300)),
                (0x00A9564C, bytes([0xEE]) * 4), (0x00AB02C0, bytes([0xEE]) * 4),
                (0x00AB02BC, struct.pack("<I", object_table)), (0x00AB02B8, struct.pack("<I", enemy_table)),
                (object_table, bytes([0xEE]) * 0x2E90), (enemy_table, bytes([0xEE]) * 0x87E0),
                (0x005B9328, logger(1, "stack", b"\xb8" + struct.pack("<i", size) + b"\xc3")),
                (0x0082E940, logger(2, "stack", b"\xb8" + struct.pack("<I", buffer) + b"\xc3")),
                (0x005B9910, logger(3, "stack", b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 0xE0) + b"\xc3")),
                (0x006B9D04, logger(4, "eax", b"\xc3")),
                (0x006BA080, logger(5, None, b"\xc3")),
                (0x0082E960, logger(6, "stack", b"\xc3")),
            ]
            _, _, cap = run(read, entry, length, [], registers={"eax": strings}, memory=place(memory),
                            capture=[(scratch, 0x300), (0x00A9564C, 4), (0x00AB02C0, 4), (object_table, 0x2E90), (enemy_table, 0x87E0)])
            s = bytes(cap[scratch])
            calls = read_log(cap)
            vectors.append({"entry": entry, "name": "quest01_j.dat", "nameAddress": strings, "size": size, "buffer": buffer, "calls": calls, "readBuffer": struct.unpack_from("<I", s, 0xE0)[0],
                            "bufferCell": bytes(cap[0x00A9564C]).hex(), "readyCell": bytes(cap[0x00AB02C0]).hex(),
                            "objectTableSha256": hashlib.sha256(bytes(cap[object_table])).hexdigest(),
                            "enemyTableSha256": hashlib.sha256(bytes(cap[enemy_table])).hexdigest()})

    # 0x006B9FC8 (eax = buffer): numbering without a file.
    for buffer in (0x40171000, 0):
        memory = [
            (scratch, bytes(0x300)), (0x00A9564C, bytes([0xEE]) * 4), (0x00AB02C0, bytes([0xEE]) * 4),
            (0x00AB02BC, struct.pack("<I", object_table)), (0x00AB02B8, struct.pack("<I", enemy_table)),
            (object_table, bytes([0xEE]) * 0x2E90), (enemy_table, bytes([0xEE]) * 0x87E0),
            (0x006BA080, logger(5, None, b"\xc3")),
        ]
        _, _, cap = run(read, 0x006B9FC8, 184, [], registers={"eax": buffer}, memory=place(memory),
                        capture=[(scratch, 0x300), (0x00A9564C, 4), (0x00AB02C0, 4), (object_table, 0x2E90), (enemy_table, 0x87E0)])
        vectors.append({"entry": 0x006B9FC8, "buffer": buffer, "calls": read_log(cap),
                        "bufferCell": bytes(cap[0x00A9564C]).hex(), "readyCell": bytes(cap[0x00AB02C0]).hex(),
                        "objectTableSha256": hashlib.sha256(bytes(cap[object_table])).hexdigest(),
                        "enemyTableSha256": hashlib.sha256(bytes(cap[enemy_table])).hexdigest()})
    write("006B9C0C_family.json", vectors)


def quest_bin_parse_vectors(read):
    """Batch 133: 0x006BA080 .bin chunk parse over the 18 floor chunk flags at 0xA95628."""
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    code_page = 0x40180000
    buffer_addr = 0x40190000
    archive_info = scratch + 0x800
    archive_result = scratch + 0x900
    vectors = []
    callees = (  # (address, id, extra code after logging)
        (0x0080F780, 1, b"\xc3"),
        (0x0080BF28, 2, b"\x8b\x4c\x24\x04\xc1\xe1\x04\x8b\x44\x24\x08"
         + b"".join(b"\x8b\x91" + struct.pack("<I", archive_info + 4 * k) + bytes([0x89, 0x50, 4 * k]) for k in range(4))
         + b"\x8b\x4c\x24\x04\x8b\x04\x8d" + struct.pack("<I", archive_result) + b"\xc3"),
        (0x0080F304, 3, b"\xc3"), (0x0080F52C, 4, b"\xc3"), (0x0080CF78, 5, b"\xc3"),
        (0x0080C2DC, 6, b"\x8b\x44\x24\x04\x05\x00\x50\x00\x00\xc3"),
        (0x0080EDA0, 7, b"\xc3"), (0x0080FEF8, 8, b"\xc3"), (0x0080EE4C, 9, b"\xc3"), (0x00810030, 10, b"\xc3"),
        (0x0080D1E8, 11, b"\xc3"), (0x0080ED90, 12, b"\xc3"), (0x0080ED98, 13, b"\xc3"), (0x0080FA98, 14, b"\xc3"),
    )

    def stubs():
        out = []
        for i, (address, ident, extra) in enumerate(callees):
            body = (b"\x8b\x0d" + struct.pack("<I", count) + b"\x6b\xc9\x14"
                    + b"\xc7\x81" + struct.pack("<II", log, ident)
                    + b"".join(b"\x8b\x44\x24" + bytes([4 * (k + 1)]) + b"\x89\x81" + struct.pack("<I", log + 4 * (k + 1)) for k in range(4))
                    + b"\xff\x05" + struct.pack("<I", count) + extra)
            out += [(code_page + i * 0x100, body), (address, b"\x68" + struct.pack("<I", code_page + i * 0x100) + b"\xc3")]
        return out

    def chunk(kind, floor, data):
        return struct.pack("<4I", kind, 16 + len(data), floor, len(data)) + data

    records = lambda n, size: bytes([0xAB]) * (n * size)
    image = (chunk(7, 0, b"\x11" * 8)
             + chunk(1, 0, records(2, 0x44)) + chunk(2, 0, records(1, 0x48) + b"\xCD" * 4) + chunk(3, 0, b"\x33" * 20)
             + chunk(1, 1, b"") + chunk(2, 2, records(1, 0x48) + b"\xCD" * 28) + chunk(1, 0, records(1, 0x44))
             + chunk(3, 9, b"\x44" * 12) + chunk(1, 9, records(3, 0x44))
             + struct.pack("<4I", 0, 0, 0, 0))
    infos = {3: (1, (5, 6, 7, 8)), 4: (1, (-1, 9, 9, 9)), 5: (0, (1, 2, 3, 4)), 11: (1, (0, -2, 0x7FFFFFFF, 1))}
    flag_sets = ((0, 0, 0, 1, 2, 1, 3, -1, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0), (1, 0, 0, 1, 2, 1, 3, -1, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0))
    for has_buffer, flags in ((True, flag_sets[0]), (True, flag_sets[1]), (False, flag_sets[0])):
        info_table = bytearray(0x100)
        result_table = bytearray(0x48)
        for floor, (result, words) in infos.items():
            struct.pack_into("<i", result_table, floor * 4, result)
            struct.pack_into("<4i", info_table, floor * 16, *words)
        memory = [(scratch, bytes(0x700)), (archive_info, bytes(info_table)), (archive_result, bytes(result_table)),
                  (0x00A95628, struct.pack("<18h", *flags)), (0x00A9564C, struct.pack("<I", buffer_addr if has_buffer else 0)),
                  (buffer_addr, image)] + stubs()
        _, _, cap = run(read, 0x006BA080, 626, [], memory=memory, capture=[(scratch, 0x700), (buffer_addr, len(image))])
        s = bytes(cap[scratch])
        calls = [list(struct.unpack_from("<5i", s, 0x100 + i * 20)) for i in range(struct.unpack_from("<I", s, 0xF0)[0])]
        vectors.append({"entry": 0x006BA080, "hasBuffer": has_buffer, "bufferAddress": buffer_addr, "flags": list(flags),
                        "archive": {str(k): [r, list(w)] for k, (r, w) in infos.items()}, "contextBase": 0x5000,
                        "calls": calls, "imageHex": image.hex(), "bufferAfterHex": bytes(cap[buffer_addr]).hex()})
    write("006BA080_family.json", vectors)


def chunk_flag_and_destructor_vectors(read):
    """Batch 134: 0x006BA40C chunk flag set, 0x006BA514 / 0x006BA4F0 destructors, 0x006BA59C record flag."""
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    code_page = 0x40180000
    obj = 0x4012B000
    vectors = []

    def logger(ident, tail):
        return (b"\x8b\x15" + struct.pack("<I", count) + b"\x6b\xd2\x0c"
                + b"\xc7\x82" + struct.pack("<II", log, ident)
                + b"\x89\x8a" + struct.pack("<I", log + 4)
                + b"\x8b\x44\x24\x04\x89\x82" + struct.pack("<I", log + 8)
                + b"\xff\x05" + struct.pack("<I", count) + tail)

    def read_log(cap):
        s = bytes(cap[scratch])
        return [list(struct.unpack_from("<3I", s, 0x100 + 12 * i)) for i in range(struct.unpack_from("<I", s, 0xF0)[0])]

    # 0x006BA40C(kind, floor, arg): 0/2 call 0x80C248(floor, floor, arg, 0) then store; 1/3 store; floor > 17 or other kinds return.
    for kind, floor, arg in ((0, 3, 0x1234), (2, 17, -1), (1, 0, 5), (3, 9, 6), (4, 2, 7), (-1, 2, 8), (0, 18, 9), (0x10001, 5, 10)):
        stub = (b"\x8b\x15" + struct.pack("<I", count) + b"\xc1\xe2\x04"
                + b"".join(b"\x8b\x44\x24" + bytes([4 * (k + 1)]) + b"\x89\x82" + struct.pack("<I", log + 4 * k) for k in range(4))
                + b"\xff\x05" + struct.pack("<I", count) + b"\xc3")
        _, _, cap = run(read, 0x006BA40C, 102, [kind, floor, arg], memory=[
            (0x00A95628, bytes([0xEE]) * 0x28), (scratch, bytes(0x200)), (code_page, stub),
            (0x0080C248, b"\x68" + struct.pack("<I", code_page) + b"\xc3")], capture=[(0x00A95628, 0x28), (scratch, 0x200)])
        s = bytes(cap[scratch])
        calls = [list(struct.unpack_from("<4i", s, 0x100 + 16 * i)) for i in range(struct.unpack_from("<I", s, 0xF0)[0])]
        vectors.append({"entry": 0x006BA40C, "kind": kind, "floor": floor, "arg": arg, "calls": calls,
                        "flagsHex": bytes(cap[0x00A95628]).hex()})

    # 0x006BA514 (ecx = object): vtable 0xB3AB38, children at +0x48 then +0x44 get their virtual destructor(1), base 0x4F7078.
    child_a, child_b, vtable = obj + 0x100, obj + 0x200, obj + 0x300
    for entry, length, children, delete in ((0x006BA514, 136, (child_a, child_b), None), (0x006BA514, 136, (0, child_b), None),
                                            (0x006BA514, 136, (0, 0), None), (0x006BA4F0, 33, (child_a, child_b), 1),
                                            (0x006BA4F0, 33, (child_a, 0), 0), (0x006BA4F0, 33, (0, 0), 3)):
        image = bytearray([0xEE]) * 0x50
        struct.pack_into("<2I", image, 0x44, *children)
        memory = [(scratch, bytes(0x200)), (obj, bytes(image)),
                  (child_a, struct.pack("<I", vtable)), (child_b, struct.pack("<I", vtable)), (vtable, struct.pack("<I", code_page)),
                  (code_page, logger(1, b"\xc2\x04\x00")), (code_page + 0x100, logger(2, b"\xc3")), (code_page + 0x200, logger(3, b"\xc3")),
                  (0x004F7078, b"\x68" + struct.pack("<I", code_page + 0x100) + b"\xc3"),
                  (0x005C2F74, b"\x68" + struct.pack("<I", code_page + 0x200) + b"\xc3"),
                  (0x40135000, bytes(0x200))]
        stack = [] if delete is None else [delete]
        _, _, cap = run(read, entry, length, stack, registers={"ecx": obj}, memory=memory,
                        capture=[(scratch, 0x200), (obj, 0x50), (0x40135000, 4)], fs_base=0x40135000)
        calls = read_log(cap)
        for call in calls:
            if call[0] != 1:
                call[2] = 0 if call[0] == 2 else call[2]
        vectors.append({"entry": entry, "objectAddress": obj, "children": list(children), "delete": delete, "calls": calls,
                        "objectHex": bytes(cap[obj]).hex(), "exceptionListRestored": bytes(cap[0x40135000]) == bytes(4)})

    # 0x006BA59C: word +0x1C of the record at [0xA98478] |= 2.
    for present, word in ((True, 0x1234), (True, 0xFFFD), (False, 0)):
        record = bytearray([0xEE]) * 0x20
        struct.pack_into("<H", record, 0x1C, word)
        _, _, cap = run(read, 0x006BA59C, 24, [], memory=[
            (0x00A98478, struct.pack("<I", obj if present else 0)), (obj, bytes(record))], capture=[(obj, 0x20)])
        vectors.append({"entry": 0x006BA59C, "present": present, "word": word, "recordHex": bytes(record).hex(), "recordAfterHex": bytes(cap[obj]).hex()})
    write("006BA40C_family.json", vectors)


def dual_child_construct_vectors(read):
    """Batch 135: 0x006BA5B4 constructor of the 0xB3AB38 object (two 0x20-byte children at +0x44/+0x48)."""
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    allocs = scratch + 0xE0
    alloc_table = scratch + 0xD0
    code_page = 0x40180000
    obj = 0x4012B000
    vectors = []

    def logger(ident, tail):
        return (b"\x8b\x15" + struct.pack("<I", count) + b"\xc1\xe2\x04"
                + b"\xc7\x82" + struct.pack("<II", log, ident)
                + b"\x89\x8a" + struct.pack("<I", log + 4)
                + b"\x8b\x44\x24\x04\x89\x82" + struct.pack("<I", log + 8)
                + b"\x8b\x44\x24\x08\x89\x82" + struct.pack("<I", log + 12)
                + b"\xff\x05" + struct.pack("<I", count) + tail)

    alloc_tail = (b"\xa1" + struct.pack("<I", allocs) + b"\x8b\x04\x85" + struct.pack("<I", alloc_table)
                  + b"\xff\x05" + struct.pack("<I", allocs) + b"\xc3")
    callees = ((0x004F7330, logger(1, b"\xc2\x04\x00")), (0x008581C5, logger(2, alloc_tail)),
               (0x004FF798, logger(3, b"\xc3")), (0x004FF7BC, logger(4, b"\xc3")),
               (0x004FF8E8, logger(5, b"\xc3")), (0x004FF90C, logger(6, b"\xc3")))
    for first, second in ((0x40170000, 0x40170100), (0, 0x40170100), (0x40170000, 0), (0, 0)):
        memory = [(scratch, bytes(0x300)), (alloc_table, struct.pack("<2I", first, second)), (obj, bytes([0xEE]) * 0x98),
                  (0x00ACA37C, struct.pack("<I", 0x13572468)), (0x009CE4C0, struct.pack("<I", 0x24681357)),
                  (0x40135000, bytes(0x200))]
        for i, (address, body) in enumerate(callees):
            memory += [(code_page + i * 0x100, body), (address, b"\x68" + struct.pack("<I", code_page + i * 0x100) + b"\xc3")]
        _, _, cap = run(read, 0x006BA5B4, 375, [], registers={"ecx": obj}, memory=memory,
                        capture=[(scratch, 0x300), (obj, 0x98), (0x40135000, 4)], fs_base=0x40135000)
        s = bytes(cap[scratch])
        calls = [list(struct.unpack_from("<4I", s, 0x100 + 16 * i)) for i in range(struct.unpack_from("<I", s, 0xF0)[0])]
        arity = {1: (True, 1), 2: (False, 1), 3: (True, 0), 4: (False, 2), 5: (True, 0), 6: (False, 2)}
        for call in calls:
            uses_this, args = arity[call[0]]
            if not uses_this:
                call[1] = 0
            for k in range(args, 2):
                call[2 + k] = 0
        vectors.append({"entry": 0x006BA5B4, "objectAddress": obj, "baseArg": 0x13572468, "defaultWord": 0x24681357,
                        "firstChild": first, "secondChild": second, "calls": calls,
                        "objectHex": bytes(cap[obj]).hex(), "exceptionListRestored": bytes(cap[0x40135000]) == bytes(4)})
    write("006BA5B4_family.json", vectors)


def quest_flag_vectors(read):
    """Batch 135: 0x006BB0D8..0x006BB254 quest flag bitset (0xA95680, 0x80 bytes per player 0xA9CD68), 0x006BAD94, 0x006BB0AC, 0x006BB0C0."""
    scratch = 0x4012A000
    obj = 0x4012B000
    record_page = 0x40140000
    vectors = []
    pattern = bytes((i * 37 + 11) & 0xFF for i in range(0x200))

    _, _, cap = run(read, 0x006BAD94, 31, [], memory=[(0x00A95654, bytes([0xEE]) * 12)], capture=[(0x00A95654, 12)])
    vectors.append({"entry": 0x006BAD94, "regionA95654": bytes(cap[0x00A95654]).hex()})
    eax, _, cap = run(read, 0x006BB0AC, 19, [], registers={"eax": 0x1234}, memory=[(scratch, bytes([0xEE]) * 0x10)], capture=[(scratch, 0x10)])
    vectors.append({"entry": 0x006BB0AC, "scratchUnchanged": bytes(cap[scratch]) == bytes([0xEE]) * 0x10})
    for present, word in ((True, 0x1236), (True, 0x0002), (False, 0)):
        record = bytearray([0xEE]) * 0x20
        struct.pack_into("<H", record, 0x1C, word)
        _, _, cap = run(read, 0x006BB0C0, 24, [], memory=[
            (0x00A98478, struct.pack("<I", obj if present else 0)), (obj, bytes(record))], capture=[(obj, 0x20)])
        vectors.append({"entry": 0x006BB0C0, "present": present, "recordHex": bytes(record).hex(), "recordAfterHex": bytes(cap[obj]).hex()})

    for found, arg in ((True, 0x00051234), (False, 0xFFFF)):
        system = b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch) + b"\xb8" + struct.pack("<I", record_page if found else 0) + b"\xc3"
        _, _, cap = run(read, 0x006BB0D8, 39, [arg], memory=[
            (0x00A95680, pattern), (record_page, bytes([0xEE]) * 0x220), (scratch, bytes(0x10)), (0x006C1BD4, system),
            (0x00AE7F00, struct.pack("<I", 1))],
            capture=[(record_page, 0x220), (scratch, 4)])
        vectors.append({"entry": 0x006BB0D8, "found": found, "arg": arg, "systemArg": struct.unpack("<I", bytes(cap[scratch]))[0],
                        "recordAfterSha256": __import__("hashlib").sha256(bytes(cap[record_page])).hexdigest()})

    indexes = (0, 1, 7, 8, 9, 15, 100, 1022, 1023, 1024, -1, 0x7FFFFFFF)
    players = (0, 3, 4, -1)
    for player in players:
        for index in indexes:
            for entry, length in ((0x006BB130, 119), (0x006BB1D8, 121)):
                _, _, cap = run(read, entry, length, [], registers={"eax": index}, memory=[
                    (0x00A9CD68, struct.pack("<i", player)), (0x00A9567C, bytes([0xEE]) * 4 + pattern + bytes([0xEE]) * 4)],
                    capture=[(0x00A9567C, 0x208)])
                after = bytes(cap[0x00A9567C])
                changed = [[i - 4, after[i]] for i in range(0x208) if after[i] != (bytes([0xEE]) * 4 + pattern + bytes([0xEE]) * 4)[i]]
                vectors.append({"entry": entry, "player": player, "index": index, "changed": changed, "guardsIntact": after[:4] == bytes([0xEE]) * 4 and after[-4:] == bytes([0xEE]) * 4})
            eax, _, _ = run(read, 0x006BB254, 134, [index], memory=[(0x00A9CD68, struct.pack("<i", player)), (0x00A95680, pattern)])
            vectors.append({"entry": 0x006BB254, "player": player, "index": index, "result": struct.unpack("<i", struct.pack("<I", eax))[0]})

    for entry, length in ((0x006BB100, 42), (0x006BB1A8, 42)):
        for mode, index in ((11, 0x00012345), (3, 9), (11, -1)):
            scene = b"\xb8" + struct.pack("<I", mode) + b"\xc3"
            send = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch) + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 4)
                    + b"\xff\x05" + struct.pack("<I", scratch + 8) + b"\xc3")
            _, _, cap = run(read, entry, length, [index], memory=[
                (0x00A9CD68, struct.pack("<i", 1)), (0x00A95680, pattern), (scratch, bytes(0x10)),
                (0x007A61A4, scene), (0x006B9B44, send)], capture=[(scratch, 0x10), (0x00A95680, 0x200)])
            s = struct.unpack("<3I", bytes(cap[scratch])[:12])
            after = bytes(cap[0x00A95680])
            vectors.append({"entry": entry, "mode": mode, "index": index, "player": 1, "sent": s[2], "sentFirst": s[0], "sentSecond": s[1],
                            "changed": [[i, after[i]] for i in range(0x200) if after[i] != pattern[i]]})
    write("006BAD94_family.json", vectors)


def quest_flag_player_vectors(read):
    """Batch 136: 0x006BB2DC..0x006BB450 player-explicit quest flags, 0x006BB4D8 save, 0x006BB518 reset list, 0x006BB7E4 clear all."""
    scratch = 0x4012A000
    record_page = 0x40140000
    vectors = []
    pattern = bytes((i * 37 + 11) & 0xFF for i in range(0x200))
    guard = bytes([0xEE]) * 4

    def flag_run(entry, length, stack, registers, extra=()):
        eax, _, cap = run(read, entry, length, stack, registers=registers, memory=[
            (0x00A9567C, guard + pattern + guard), (scratch, bytes(0x40))] + list(extra), capture=[(0x00A9567C, 0x208), (scratch, 0x40)])
        after = bytes(cap[0x00A9567C])
        return eax, cap, {"changed": [[i - 4, after[i]] for i in range(4, 0x204) if after[i] != pattern[i - 4]],
                          "guardsIntact": after[:4] == guard and after[-4:] == guard}

    cases = [(p, i) for p in (0, 2, 3, 4, -1) for i in (0, 7, 8, 513, 1023, 1024, -5)]
    for player, index in cases:
        for entry, length, regs in ((0x006BB320, 115, True), (0x006BB318, 123, False), (0x006BB3D8, 117, True), (0x006BB3D0, 125, False)):
            _, _, result = flag_run(entry, length, [] if regs else [player, index], {"eax": player, "edx": index} if regs else None)
            vectors.append({"entry": entry, "player": player, "index": index, **result})
        eax, _, _ = flag_run(0x006BB450, 134, [player, index], None)
        vectors.append({"entry": 0x006BB450, "player": player, "index": index, "result": struct.unpack("<i", struct.pack("<I", eax))[0]})

    send = (b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch) + b"\x8b\x44\x24\x08\xa3" + struct.pack("<I", scratch + 4)
            + b"\x8b\x44\x24\x0c\xa3" + struct.pack("<I", scratch + 8) + b"\xff\x05" + struct.pack("<I", scratch + 12) + b"\xc3")
    for entry, length in ((0x006BB2DC, 57), (0x006BB394, 57)):
        for mode, player, index in ((11, 2, 0x00012345), (3, 2, 9), (3, 1, 1023), (11, -1, -1)):
            _, cap, result = flag_run(entry, length, [player, index], None,
                                      [(0x007A61A4, b"\xb8" + struct.pack("<I", mode) + b"\xc3"), (0x006B9B84, send)])
            s = struct.unpack("<4i", bytes(cap[scratch])[:16])
            vectors.append({"entry": entry, "mode": mode, "player": player, "index": index, "sent": s[3], "sentArgs": list(s[:3]), **result})

    # 0x006BB518: for each index of the -1 terminated list at 0x96A0CC, send (word, 1) in scene mode 11 or clear locally.
    send_log = (b"\x8b\x0d" + struct.pack("<I", scratch + 0x3C) + b"\x8b\x44\x24\x04\x89\x04\xcd" + struct.pack("<I", scratch + 0x40)
                + b"\x8b\x44\x24\x08\x89\x04\xcd" + struct.pack("<I", scratch + 0x44) + b"\xff\x05" + struct.pack("<I", scratch + 0x3C) + b"\xc3")
    for mode, player in ((3, 1), (11, 1), (3, 5)):
        eax, cap, result = 0, None, None
        _, _, cap = run(read, 0x006BB518, 66, [], memory=[
            (0x00A9567C, guard + pattern + guard), (scratch, bytes(0x100)), (0x00A9CD68, struct.pack("<i", player)),
            (0x007A61A4, b"\xb8" + struct.pack("<I", mode) + b"\xc3"), (0x006B9B44, send_log)],
            capture=[(0x00A9567C, 0x208), (scratch, 0x100)])
        after = bytes(cap[0x00A9567C])
        s = bytes(cap[scratch])
        sends = [list(struct.unpack_from("<2i", s, 0x40 + 8 * k)) for k in range(struct.unpack_from("<I", s, 0x3C)[0])]
        vectors.append({"entry": 0x006BB518, "mode": mode, "player": player, "sends": sends,
                        "changed": [[i - 4, after[i]] for i in range(4, 0x204) if after[i] != pattern[i - 4]]})

    # 0x006BB4D8: skipped when 0x6DC358() == 1; 0x6CC6CC when 0xA95624 is set; then copy into system record 0 at +0x18.
    for online, pending, found in ((1, 0, True), (0, 0, True), (0, 1, True), (0, 1, False), (2, 0, True)):
        log = lambda ident: b"\xc7\x05" + struct.pack("<II", scratch + 4 * ident, 1)
        system = b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 0x20) + log(3) + b"\xb8" + struct.pack("<I", record_page if found else 0) + b"\xc3"
        _, _, cap = run(read, 0x006BB4D8, 61, [], memory=[
            (0x00A95680, pattern), (record_page, bytes([0xEE]) * 0x220), (scratch, bytes(0x40)) , (0x00A95624, struct.pack("<I", pending)),
            (0x006DC358, log(1) + b"\xb8" + struct.pack("<I", online) + b"\xc3"), (0x006CC6CC, log(2) + b"\xc3"), (0x006C1BD4, system),
            (0x00AE7F00, struct.pack("<I", 1))], capture=[(record_page, 0x220), (scratch, 0x40)])
        s = struct.unpack("<9I", bytes(cap[scratch])[:36])
        vectors.append({"entry": 0x006BB4D8, "online": online, "pending": pending, "found": found,
                        "refreshed": s[2] == 1, "systemQueried": s[3] == 1, "systemArg": s[8],
                        "recordAfterSha256": __import__("hashlib").sha256(bytes(cap[record_page])).hexdigest()})

    _, _, cap = run(read, 0x006BB7E4, 21, [], memory=[(0x00A9567C, guard + pattern + guard), (0x00AE7F00, struct.pack("<I", 1))],
                    capture=[(0x00A9567C, 0x208)])
    vectors.append({"entry": 0x006BB7E4, "regionHex": bytes(cap[0x00A9567C]).hex()})
    write("006BB2DC_family.json", vectors)


def quest_flag_sync_vectors(read):
    """Batch 137: 0x006BB55C listed flag copy, 0x006BB780 load from the system record, 0x006BB79C reset and load."""
    scratch = 0x4012A000
    source_page = 0x40150000
    record_page = 0x40140000
    vectors = []
    pattern = bytes((i * 37 + 11) & 0xFF for i in range(0x200))
    other = bytes((i * 53 + 7) & 0xFF for i in range(0x200))
    table = list(struct.unpack("<283i", read(0x00969C60, 0x46C)))
    vectors.append({"entry": 0, "table": table[:table.index(0)]})

    def changed(after):
        return [[i, after[i]] for i in range(0x200) if after[i] != pattern[i]]

    for kind, source in (("other", other), ("ones", bytes([0xFF]) * 0x200), ("zeros", bytes(0x200))):
        _, _, cap = run(read, 0x006BB55C, 504, [source_page], memory=[(0x00A95680, pattern), (source_page, source)],
                        capture=[(0x00A95680, 0x200)])
        vectors.append({"entry": 0x006BB55C, "source": kind, "changed": changed(bytes(cap[0x00A95680]))})

    log = lambda slot, value: b"\xc7\x05" + struct.pack("<II", scratch + 4 * slot, value)
    arg = lambda slot: b"\x8b\x44\x24\x04\xa3" + struct.pack("<I", scratch + 4 * slot)
    send_log = (b"\x8b\x0d" + struct.pack("<I", scratch + 0x3C) + b"\x8b\x44\x24\x04\x89\x04\xcd" + struct.pack("<I", scratch + 0x40)
                + b"\x8b\x44\x24\x08\x89\x04\xcd" + struct.pack("<I", scratch + 0x44) + b"\xff\x05" + struct.pack("<I", scratch + 0x3C) + b"\xc3")

    def stubs(online, ident, found, mode):
        return [(0x006DC358, log(1, 1) + b"\xb8" + struct.pack("<I", online) + b"\xc3"),
                (0x004D30CC, log(2, 1) + arg(3) + b"\xb8" + struct.pack("<I", ident) + b"\xc3"),
                (0x006C1BD4, log(4, 1) + arg(5) + b"\xb8" + struct.pack("<I", record_page if found else 0) + b"\xc3"),
                (0x007A61A4, b"\xb8" + struct.pack("<I", mode) + b"\xc3"), (0x006B9B44, send_log),
                (record_page, bytes([0xEE]) * 0x18 + other + bytes([0xEE]) * 8), (0x00AE7F00, struct.pack("<I", 1)),
                (0x00A95680, pattern), (scratch, bytes(0x100))]

    def outcome(cap):
        s = bytes(cap[scratch])
        w = struct.unpack("<6i", s[:24])
        return {"idQueried": w[2] == 1, "idArg": w[3], "systemQueried": w[4] == 1, "systemArg": w[5],
                "sends": [list(struct.unpack_from("<2i", s, 0x40 + 8 * k)) for k in range(struct.unpack_from("<I", s, 0x3C)[0])],
                "changed": changed(bytes(cap[0x00A95680]))}

    for online, ident, found in ((1, 0x00010003, True), (1, 2, False), (0, 2, True), (2, 2, True)):
        _, _, cap = run(read, 0x006BB780, 28, [], memory=stubs(online, ident, found, 3) + [(0x00A9CD68, struct.pack("<i", 1))],
                        capture=[(0x00A95680, 0x200), (scratch, 0x100)])
        vectors.append({"entry": 0x006BB780, "online": online, "id": ident, "found": found, **outcome(cap)})

    for mode, player, online in ((3, 1, 0), (3, 2, 1), (11, 1, 1), (3, 7, 0)):
        _, _, cap = run(read, 0x006BB79C, 71, [], memory=stubs(online, 5, True, mode) + [(0x00A9CD68, struct.pack("<i", player))],
                        capture=[(0x00A95680, 0x200), (scratch, 0x100)])
        vectors.append({"entry": 0x006BB79C, "mode": mode, "player": player, "online": online, "id": 5, "found": True, **outcome(cap)})
    write("006BB55C_family.json", vectors)


def resource_holder_destructor_vectors(read):
    """Batch 138: destructors 0x006BB820/0x006BB8D0/0x006BB944/0x006BB9FC/0x006BBAB8/0x006BBB6C and their deleting forms."""
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    code_page = 0x40180000
    obj = 0x4012B000
    handle_record = obj + 0x300
    vectors = []

    def logger(ident, tail):
        return (b"\x8b\x15" + struct.pack("<I", count) + b"\x6b\xd2\x0c"
                + b"\xc7\x82" + struct.pack("<II", log, ident)
                + b"\x89\x8a" + struct.pack("<I", log + 4)
                + b"\x8b\x44\x24\x04\x89\x82" + struct.pack("<I", log + 8)
                + b"\xff\x05" + struct.pack("<I", count) + tail)

    # ident: 1 release handle 0x7127B0 (ecx), 2 base 0x8171E8 (ecx), 3 free 0x5C2F74 (arg), 4 0x791748 (arg),
    # 5 0x6B0BA4, 6 0x6BD7D8, 7 0x82E960 (arg).
    callees = ((0x007127B0, 1), (0x008171E8, 2), (0x005C2F74, 3), (0x00791748, 4), (0x006B0BA4, 5), (0x006BD7D8, 6), (0x0082E960, 7))
    keep_ecx, keep_arg = {1, 2}, {3, 4, 7}

    cases = [
        (0x006BB820, 139, None, {0x1A4: 5, 0x19C: 0x5000}), (0x006BB820, 139, None, {0x1A4: 0, 0x19C: 0x5004}),
        (0x006BB7FC, 33, 1, {0x1A4: 5, 0x19C: 0x5000}), (0x006BB7FC, 33, 0, {0x1A4: 0, 0x19C: 0}),
        (0x006BB8D0, 77, None, {}), (0x006BB8AC, 33, 1, {}), (0x006BB8AC, 33, 2, {}),
        (0x006BB944, 146, None, {0x28: 0x6100, 0x2C: 0x6200}), (0x006BB944, 146, None, {0x28: 0, 0x2C: 0}),
        (0x006BB920, 33, 1, {0x28: 0, 0x2C: 0x6200}),
        (0x006BB9FC, 149, None, {0x20: 0x6300, 0x1C: handle_record}), (0x006BB9FC, 149, None, {0x20: 0, 0x1C: 0}),
        (0x006BB9D8, 33, 3, {0x20: 0x6300, 0x1C: handle_record}),
        (0x006BBAB8, 141, None, {0x20: 0x6400, 0x1C: 0x6500}), (0x006BBAB8, 141, None, {0x20: 0, 0x1C: 0x6500}),
        (0x006BBAB8, 141, None, {0x20: 0, 0x1C: 0}), (0x006BBA94, 33, 1, {0x20: 0x6400, 0x1C: 0}),
        (0x006BBB6C, 181, None, {0xA4: 0x6600, 0x9C: 0x6700, 0xA0: 0x6800}), (0x006BBB6C, 181, None, {0xA4: 0, 0x9C: 0, 0xA0: 0x6800}),
        (0x006BBB6C, 181, None, {0xA4: 0, 0x9C: 0, 0xA0: 0}), (0x006BBB48, 33, 1, {0xA4: 0x6600, 0x9C: 0, 0xA0: 0}),
    ]
    for entry, length, delete, fields in cases:
        image = bytearray([0xEE]) * 0x1B0
        for offset, value in fields.items():
            struct.pack_into("<I", image, offset, value)
        memory = [(scratch, bytes(0x200)), (obj, bytes(image)), (handle_record, bytes([0xEE]) * 8 + struct.pack("<H", 0x1234) + bytes([0xEE]) * 6),
                  (0x00A95AA0, struct.pack("<3I", 0x11111111, 0x22222222, 0x33333333)), (0x40135000, bytes(0x200))]
        for index, (address, ident) in enumerate(callees):
            memory += [(code_page + 0x80 * index, logger(ident, b"\xc3")), (address, b"\x68" + struct.pack("<I", code_page + 0x80 * index) + b"\xc3")]
        stack = [] if delete is None else [delete]
        _, _, cap = run(read, entry, length, stack, registers={"ecx": obj}, memory=memory,
                        capture=[(scratch, 0x200), (obj, 0x1B0), (handle_record, 0x10), (0x00A95AA0, 12), (0x40135000, 4)], fs_base=0x40135000)
        s = bytes(cap[scratch])
        calls = []
        for i in range(struct.unpack_from("<I", s, 0xF0)[0]):
            ident, ecx, arg = struct.unpack_from("<3I", s, 0x100 + 12 * i)
            calls.append([ident, ecx if ident in keep_ecx else 0, arg if ident in keep_arg else 0])
        vectors.append({"entry": entry, "objectAddress": obj, "delete": delete, "fields": [[k, v] for k, v in fields.items()],
                        "calls": calls, "objectHex": bytes(cap[obj]).hex(), "handleRecordHex": bytes(cap[handle_record]).hex(),
                        "globals": list(struct.unpack("<3I", bytes(cap[0x00A95AA0]))),
                        "exceptionListRestored": bytes(cap[0x40135000]) == bytes(4)})
    write("006BB7FC_family.json", vectors)


def quest_script_holder_construct_vectors(read):
    """Batch 139: 0x006BBC24 constructor of the 0xB3AED8 quest script holder."""
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    code_page = 0x40180000
    obj = 0x4012B000
    vectors = []

    def logger(ident, tail):
        return (b"\x8b\x15" + struct.pack("<I", count) + b"\xc1\xe2\x04"
                + b"\xc7\x82" + struct.pack("<II", log, ident)
                + b"\x89\x8a" + struct.pack("<I", log + 4)
                + b"\x8b\x44\x24\x04\x89\x82" + struct.pack("<I", log + 8)
                + b"\x8b\x44\x24\x08\x89\x82" + struct.pack("<I", log + 12)
                + b"\xff\x05" + struct.pack("<I", count) + tail)

    ret_value = lambda value: b"\xb8" + struct.pack("<i", value) + b"\xc3"
    # ident: 1 base 0x8193CC (ecx, parent), 2 0x5BA214(text), 3 0x5B9328(name), 4 0x5B9910(name, buffer), 5 0x5B9FE4(name),
    # 6 0x5B9EC4(name, buffer), 7 0x82E940(size), 8 0x6B9980(buffer, target), 9 0x6BD7D8.
    one_arg, two_args = {2, 3, 5, 7}, {4, 6, 8}
    parent, name, buffer = 0x00ABC000, 0x00DEF000, 0x00770000
    cases = []
    for mode in (0, 1):
        for kind, size, result in ((0, 0x100, 0), (0, -1, 0), (0, 0x100, -2), (1, 0x80, 3), (1, -1, 0), (1, 0x80, -1)):
            cases.append((mode, kind, size, result, 0, 0))
        cases += [(mode, 2, 0, 0, 5, 5), (mode, 2, 0, 0, -3, -3)]
    cases += [(2, 0, 0x100, 0, 0, 0), (-1, 1, 0x100, 0, 0, 0)]
    for mode, kind, size, result, stale_ebx, stale_ecx in cases:
        stubs = ((0x008193CC, logger(1, b"\xb9" + struct.pack("<i", stale_ecx) + b"\xc2\x04\x00")),
                 (0x005BA214, logger(2, b"\xc3")), (0x005B9328, logger(3, ret_value(size))), (0x005B9910, logger(4, ret_value(result))),
                 (0x005B9FE4, logger(5, ret_value(size))), (0x005B9EC4, logger(6, ret_value(result))),
                 (0x0082E940, logger(7, ret_value(buffer))), (0x006B9980, logger(8, b"\xc3")), (0x006BD7D8, logger(9, b"\xc3")))
        memory = [(scratch, bytes(0x400)), (obj, bytes([0xEE]) * 0x1B0), (0x00A95AA0, struct.pack("<3I", 0x11111111, 0x22222222, 0x33333333)),
                  (0x40135000, bytes(0x200))]
        for index, (address, body) in enumerate(stubs):
            memory += [(code_page + 0x80 * index, body), (address, b"\x68" + struct.pack("<I", code_page + 0x80 * index) + b"\xc3")]
        _, _, cap = run(read, 0x006BBC24, 551, [parent, name, mode, kind], registers={"ecx": obj, "ebx": stale_ebx & 0xFFFFFFFF},
                        memory=memory, capture=[(scratch, 0x400), (obj, 0x1B0), (0x00A95AA0, 12), (0x40135000, 4)], fs_base=0x40135000)
        s = bytes(cap[scratch])
        calls = []
        for i in range(struct.unpack_from("<I", s, 0xF0)[0]):
            ident, ecx, a1, a2 = struct.unpack_from("<4I", s, 0x100 + 16 * i)
            calls.append([ident, ecx if ident == 1 else 0, a1 if ident in one_arg | two_args or ident == 1 else 0, a2 if ident in two_args else 0])
        vectors.append({"objectAddress": obj, "parent": parent, "name": name, "buffer": buffer, "mode": mode, "kind": kind,
                        "size": size, "result": result, "staleEbx": stale_ebx, "staleEcx": stale_ecx, "calls": calls,
                        "objectHex": bytes(cap[obj]).hex(), "globals": list(struct.unpack("<3I", bytes(cap[0x00A95AA0]))),
                        "exceptionListRestored": bytes(cap[0x40135000]) == bytes(4)})
    write("006BBC24_family.json", vectors)


def quest_script_holder_factory_vectors(read):
    """Batch 140: 0x006BBE4C holder factory, 0x006BC08C / 0x006BC160 constructors, 0x006BC23C active holder release."""
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    code_page = 0x40180000
    obj = 0x4012B000
    vectors = []

    def logger(ident, tail):
        return (b"\x8b\x15" + struct.pack("<I", count) + b"\x6b\xd2\x14"
                + b"\xc7\x82" + struct.pack("<II", log, ident)
                + b"\x89\x8a" + struct.pack("<I", log + 4)
                + b"".join(b"\x8b\x44\x24" + bytes([4 * k]) + b"\x89\x82" + struct.pack("<I", log + 4 + 4 * k) for k in (1, 2, 3))
                + b"\xff\x05" + struct.pack("<I", count) + tail)

    ret_value = lambda value: b"\xb8" + struct.pack("<i", value) + b"\xc3"
    # ident: 1 base 0x8193CC (ecx, parent), 2 0x5BA214(text), 3 0x5B9328(name), 4 0x5B9910(name, buffer), 7 0x82E940(size),
    # 8 0x6B9980(buffer, target), 9 0x6BD7D8, 10 memcpy 0x86B6B8(dest, src, count), 11 0x5CABA4(size), 12 0x6CF5B0, 13 0x6CF5B8.
    args_of = {1: 1, 2: 1, 3: 1, 4: 2, 7: 1, 8: 2, 9: 0, 10: 3, 11: 1, 12: 0, 13: 0}
    parent, name, buffer, source, received = 0x00ABC000, 0x00A95604, 0x00770000, 0x00880000, 0x00990000

    def call(entry, length, stack, registers, size, allocated=True, globals_=(0x11111111, 0x22222222, 0x33333333), extra=()):
        stubs = ((0x008193CC, logger(1, b"\xc2\x04\x00")), (0x005BA214, logger(2, b"\xc3")), (0x005B9328, logger(3, ret_value(size))),
                 (0x005B9910, logger(4, ret_value(0))), (0x0082E940, logger(7, ret_value(buffer))), (0x006B9980, logger(8, b"\xc3")),
                 (0x006BD7D8, logger(9, b"\xc3")), (0x0086B6B8, logger(10, b"\xc3")),
                 (0x005CABA4, logger(11, ret_value(obj if allocated else 0))), (0x006CF5B0, logger(12, ret_value(received))),
                 (0x006CF5B8, logger(13, ret_value(size))))
        memory = [(scratch, bytes(0x600)), (obj, bytes([0xEE]) * 0x1B0), (0x00A95AA0, struct.pack("<3I", *globals_)),
                  (0x40135000, bytes(0x200)), (0x00ACA388, struct.pack("<I", parent)),
                  (0x00A96178, struct.pack("<I", source)), (0x00A96170, struct.pack("<i", size))] + list(extra)
        for index, (address, body) in enumerate(stubs):
            memory += [(code_page + 0x80 * index, body), (address, b"\x68" + struct.pack("<I", code_page + 0x80 * index) + b"\xc3")]
        eax, _, cap = run(read, entry, length, stack, registers=registers, memory=memory,
                          capture=[(scratch, 0x600), (obj, 0x1B0), (0x00A95AA0, 12), (0x40135000, 4)], fs_base=0x40135000)
        s = bytes(cap[scratch])
        calls = []
        for i in range(struct.unpack_from("<I", s, 0xF0)[0]):
            ident, ecx, a1, a2, a3 = struct.unpack_from("<5I", s, 0x100 + 20 * i)
            n = args_of[ident]
            calls.append([ident, ecx if ident == 1 else 0, a1 if n > 0 else 0, a2 if n > 1 else 0, a3 if n > 2 else 0])
        return eax, {"calls": calls, "objectHex": bytes(cap[obj]).hex(), "globals": list(struct.unpack("<3I", bytes(cap[0x00A95AA0]))),
                     "exceptionListRestored": bytes(cap[0x40135000]) == bytes(4)}

    common = {"objectAddress": obj, "parent": parent, "name": name, "buffer": buffer, "source": source, "received": received}
    for size in (0x80, -1):
        _, result = call(0x006BC08C, 210, [parent, source, size], {"ecx": obj}, size)
        vectors.append({"entry": 0x006BC08C, **common, "size": size, **result})
        _, result = call(0x006BC160, 220, [parent, name], {"ecx": obj}, size)
        vectors.append({"entry": 0x006BC160, **common, "size": size, **result})
    for mode, allocated, size in ((0, True, 0x80), (1, True, 0x80), (1, False, 0x80), (2, True, 0x80), (2, False, 0x80), (3, True, 0x40),
                                  (3, False, 0x40), (4, True, -1), (4, False, 0x80), (5, True, -1), (5, False, 0x80), (6, True, 0x80), (-1, True, 0x80)):
        eax, result = call(0x006BBE4C, 575, [], None, size, allocated, extra=[(0x00A955E0, struct.pack("<i", mode))])
        vectors.append({"entry": 0x006BBE4C, **common, "mode": mode, "allocated": allocated, "size": size, "returned": eax, **result})
    for active in (True, False):
        image = bytearray([0xEE]) * 0x1B0
        _, result = call(0x006BC23C, 34, [], None, 0, globals_=(0x11111111, obj if active else 0, 0x33333333))
        vectors.append({"entry": 0x006BC23C, **common, "active": active, **result})
    write("006BBE4C_family.json", vectors)


def quest_script_helper_vectors(read):
    """Batch 141: 0x006BC260..0x006BCA2C holder registers, script data, floor slots, short name and child kill helpers."""
    scratch = 0x4012A000
    holder, array, data, child = 0x4012B000, 0x4012C000, 0x4012D000, 0x4012E000
    code_page = 0x40180000
    vectors = []
    array_bytes = b"".join(struct.pack("<I", 0x1000 + 7 * i) for i in range(0x100))

    def holder_image(**fields):
        image = bytearray([0xEE]) * 0x1B0
        for offset, value in fields.items():
            struct.pack_into("<I", image, int(offset[1:], 16), value)
        return bytes(image)

    common = {"holder": holder, "array": array, "data": data, "child": child}
    for present, index in ((False, 3), (True, 0), (True, 5), (True, 255)):
        eax, _, _ = run(read, 0x006BC260, 22, [holder if present else 0, index],
                        memory=[(holder, holder_image(o2C=array)), (array, array_bytes)])
        vectors.append({"entry": 0x006BC260, **common, "present": present, "index": index, "result": eax})
        _, _, cap = run(read, 0x006BC278, 23, [holder if present else 0, index, 0xABCD0000 + index],
                        memory=[(holder, holder_image(o2C=array)), (array, array_bytes)], capture=[(array, 0x400)])
        after = bytes(cap[array])
        vectors.append({"entry": 0x006BC278, **common, "present": present, "index": index, "value": 0xABCD0000 + index,
                        "changed": [[i, struct.unpack_from("<I", after, 4 * i)[0]] for i in range(0x100) if after[4 * i:4 * i + 4] != array_bytes[4 * i:4 * i + 4]]})
    for present in (False, True):
        eax, _, _ = run(read, 0x006BC290, 25, [], memory=[(0x00A95AA8, struct.pack("<I", holder if present else 0)), (holder, holder_image(o19C=data))])
        vectors.append({"entry": 0x006BC290, **common, "present": present, "result": eax})

    memset_log = b"".join(b"\x8b\x44\x24" + bytes([4 * (k + 1)]) + b"\xa3" + struct.pack("<I", scratch + 4 * k) for k in range(3)) + b"\xff\x05" + struct.pack("<I", scratch + 12) + b"\xc3"
    for present in (False, True):
        _, _, cap = run(read, 0x006BC2D4, 24, [], registers={"ecx": holder}, memory=[
            (holder, holder_image(o2C=array if present else 0)), (scratch, bytes(0x20)), (code_page, memset_log),
            (0x0086B688, b"\x68" + struct.pack("<I", code_page) + b"\xc3")], capture=[(scratch, 0x10)])
        s = struct.unpack("<4I", bytes(cap[scratch]))
        vectors.append({"entry": 0x006BC2D4, **common, "present": present, "cleared": s[3], "clearArgs": list(s[:3])})

    selected = b"\x89\x0d" + struct.pack("<I", scratch) + b"\xb8\x77\x00\x00\x00\xc3"
    for entry, length, offset in ((0x006BC630, 33, 0xA0), (0x006BC654, 22, 0xA0), (0x006BC66C, 30, 0x1C)):
        for present, word in ((False, 0), (True, 2), (True, 0xFFFD), (True, 3)):
            image = holder_image(**{f"o{offset:X}": child if present else 0})
            child_image = bytearray([0xEE]) * 0x90
            struct.pack_into("<H", child_image, 0x84, word)
            eax, _, cap = run(read, entry, length, [], registers={"ecx": holder}, memory=[
                (holder, image), (child, bytes(child_image)), (scratch, bytes(0x10)), (code_page, selected),
                (0x007365F4, b"\x68" + struct.pack("<I", code_page) + b"\xc3")], capture=[(scratch, 4)])
            vectors.append({"entry": entry, **common, "present": present, "word": word, "result": struct.unpack("<i", struct.pack("<I", eax))[0],
                            "selectedOn": struct.unpack("<I", bytes(cap[scratch]))[0]})

    source = 0x4012F000
    for text in ("ABC", "ABCDEFGH", "ABCDEFGHIJK", ""):
        _, _, cap = run(read, 0x006BC710, 25, [], registers={"eax": source}, memory=[
            (source, text.encode("utf-16-le") + b"\x00\x00"), (0x00A95A88, bytes([0xEE]) * 0x18)], capture=[(0x00A95A88, 0x18)])
        vectors.append({"entry": 0x006BC710, "text": text, "regionHex": bytes(cap[0x00A95A88]).hex()})

    slots = bytes([0xEE]) * 0x50
    for entry, length in ((0x006BD514, 96), (0x006BC72C, 6)):
        _, _, cap = run(read, entry, length, [], memory=[(0x00A9587C, slots)], capture=[(0x00A9587C, 0x50)])
        vectors.append({"entry": entry, "regionHex": bytes(cap[0x00A9587C]).hex()})
    for floor in (-1, 0, 7, 17, 18):
        _, _, cap = run(read, 0x006BC734, 26, [floor, 0x1234 + floor], memory=[(0x00A9587C, slots)], capture=[(0x00A9587C, 0x50)])
        vectors.append({"entry": 0x006BC734, "floor": floor, "value": 0x1234 + floor, "regionHex": bytes(cap[0x00A9587C]).hex()})
        _, _, cap = run(read, 0x006BC750, 26, [floor], memory=[(0x00A9587C, slots)], capture=[(0x00A9587C, 0x50)])
        vectors.append({"entry": 0x006BC750, "floor": floor, "regionHex": bytes(cap[0x00A9587C]).hex()})

    for kind, wanted in ((5, 5), (5, 6), (-1, -1)):
        eax, _, _ = run(read, 0x006BCA2C, 18, [wanted], registers={"ecx": holder}, memory=[(holder, struct.pack("<2i", 0, kind))])
        vectors.append({"entry": 0x006BCA2C, "kind": kind, "wanted": wanted, "result": eax})

    # 0x006BC9DC (eax = parent) / 0x006BC9D8 (parent on the stack): children at +0x18, siblings at +0x10, kind at +4;
    # a child whose kind matches [0x9CEA28] gets bit 0 of word +8, any other child is searched in turn.
    base = 0x40140000
    trees = {
        "mixed": {0: (0, 0, [1, 2, 5]), 1: (7, 0x10, []), 2: (3, 0x20, [3, 4]), 3: (7, 0x30, []), 4: (2, 0x40, [6]), 5: (7, 0x51, []), 6: (7, 0x60, [])},
        "empty": {0: (0, 0, [])},
        "nested": {0: (0, 0, [1]), 1: (1, 0x10, [2]), 2: (1, 0x20, [3]), 3: (7, 0x30, [4]), 4: (7, 0x40, [])},
    }
    for name, tree in trees.items():
        image = bytearray(0x20 * len(tree))
        for node, (kind, word, children) in tree.items():
            struct.pack_into("<iH", image, 0x20 * node + 4, kind, word)
            struct.pack_into("<I", image, 0x20 * node + 0x18, base + 0x20 * children[0] if children else 0)
            for left, right in zip(children, children[1:] + [None]):
                struct.pack_into("<I", image, 0x20 * left + 0x10, base + 0x20 * right if right is not None else 0)
        for entry, length, stack, registers in ((0x006BC9DC, 77, [], {"eax": base}), (0x006BC9D8, 81, [base], None)):
            _, _, cap = run(read, entry, length, stack, registers=registers, memory=[(base, bytes(image)), (0x009CEA28, struct.pack("<i", 7))],
                            capture=[(base, len(image))])
            vectors.append({"entry": entry, "tree": name, "base": base, "nodesHex": bytes(image).hex(), "nodesAfterHex": bytes(cap[base]).hex()})
    write("006BC260_family.json", vectors)


def quest_script_thread_vectors(read):
    """Batch 142: 0x006BC800 script thread constructor and its factories 0x006BC76C / 0x006BC86C / 0x006BC920."""
    scratch = 0x4012A000
    log = scratch + 0x100
    count = scratch + 0xF0
    code_page = 0x40180000
    obj, holder, labels = 0x4012B000, 0x4012C000, 0x4012D000
    attach_parent = 0x00ABC384
    vectors = []

    def logger(ident, tail):
        return (b"\x8b\x15" + struct.pack("<I", count) + b"\x6b\xd2\x14"
                + b"\xc7\x82" + struct.pack("<II", log, ident)
                + b"\x89\x8a" + struct.pack("<I", log + 4)
                + b"".join(b"\x8b\x44\x24" + bytes([4 * k]) + b"\x89\x82" + struct.pack("<I", log + 4 + 4 * k) for k in (1, 2, 3))
                + b"\xff\x05" + struct.pack("<I", count) + tail)

    # ident: 1 base 0x8193CC (ecx, parent), 2 0x5CABA4(size), 3 attach 0x8172D4 (ecx, parent).
    holder_image = bytearray((i * 29 + 3) & 0xFF for i in range(0x1A0))
    struct.pack_into("<I", holder_image, 0x28, labels)
    label_values = [5, -1, 0x30, 0x1234]
    slot_values = [2, -1, 0, 3] + [-1] * 14

    def call(entry, length, stack, registers, allocated, local, floor=0):
        stubs = ((0x008193CC, logger(1, b"\xc2\x04\x00")), (0x005CABA4, logger(2, b"\xb8" + struct.pack("<I", obj if allocated else 0) + b"\xc3")),
                 (0x008172D4, logger(3, b"\xc2\x04\x00")))
        memory = [(scratch, bytes(0x400)), (obj, bytes([0xEE]) * 0x198), (holder, bytes(holder_image)),
                  (labels, struct.pack("<4i", *label_values)), (0x00A95AA8, struct.pack("<I", holder if local else 0)),
                  (0x00ACA384, struct.pack("<I", attach_parent)), (0x009CEA28, struct.pack("<i", 7)),
                  (0x00AAFCA0, struct.pack("<i", floor)), (0x00A95880, struct.pack("<18i", *slot_values)), (0x40135000, bytes(0x200))]
        for index, (address, body) in enumerate(stubs):
            memory += [(code_page + 0x80 * index, body), (address, b"\x68" + struct.pack("<I", code_page + 0x80 * index) + b"\xc3")]
        eax, _, cap = run(read, entry, length, stack, registers=registers, memory=memory,
                          capture=[(scratch, 0x400), (obj, 0x198), (0x40135000, 4)], fs_base=0x40135000)
        s = bytes(cap[scratch])
        calls = []
        for i in range(struct.unpack_from("<I", s, 0xF0)[0]):
            ident, ecx, a1, a2, a3 = struct.unpack_from("<5I", s, 0x100 + 20 * i)
            calls.append([ident, ecx if ident in (1, 3) else 0, a1, 0, 0])
        return eax, {"calls": calls, "objectHex": bytes(cap[obj]).hex(), "exceptionListRestored": bytes(cap[0x40135000]) == bytes(4)}

    common = {"objectAddress": obj, "holder": holder, "labels": labels, "labelValues": label_values, "holderHex": bytes(holder_image).hex(),
              "kind": 7, "attachParent": attach_parent, "slots": slot_values}
    for label in range(4):
        eax, result = call(0x006BC800, 106, [holder, label], {"ecx": obj}, True, True)
        vectors.append({"entry": 0x006BC800, **common, "label": label, "returned": eax, **result})
    for entry, length in ((0x006BC76C, 148), (0x006BC86C, 180)):
        for label, allocated, local in ((0, True, True), (1, True, True), (0, False, True), (0, True, False)):
            eax, result = call(entry, length, [label], None, allocated, local)
            vectors.append({"entry": entry, **common, "label": label, "allocated": allocated, "local": local, "returned": eax, **result})
    for floor, allocated, local in ((0, True, True), (1, True, True), (3, True, True), (2, False, True), (0, True, False)):
        eax, result = call(0x006BC920, 183, [], None, allocated, local, floor)
        vectors.append({"entry": 0x006BC920, **common, "floor": floor, "allocated": allocated, "local": local, "returned": eax, **result})
    write("006BC76C_family.json", vectors)









def main():
    """Write every fixture used by the tests."""
    read = image_reader()
    below_page_vectors(read)
    multiply_add_vectors(read)
    divide_vectors(read)
    clear_pair_vectors(read)
    set_low_bit_vectors(read)
    validate_index_vectors(read)
    clear_second_bit_vectors(read)
    angle_vectors(read)
    prs_vectors(read)
    vector_add_vectors(read)
    vector_subtract_vectors(read)
    vector_distance_squared_vectors(read)
    vector_planar_distance_squared_vectors(read)
    vector_length_squared_vectors(read)
    vector_normalize_vectors(read)
    vector_try_normalize_vectors(read)
    vector_non_finite_vectors(read)
    vector_zero_tolerance_vectors(read)
    vector_triangle_normal_vectors(read)
    vector_move_towards_vectors(read)
    vector_dot_vectors(read)
    vector_cross_vectors(read)
    vector_distance_vectors(read)
    angle_step_vectors(read)
    angle_midpoint_vectors(read)
    angle_smoothed_midpoint_vectors(read)
    angle_heading_vectors(read)
    trigonometry_sine_vectors(read)
    trigonometry_cosine_vectors(read)
    trigonometry_sincos_vectors(read)
    trigonometry_offset_vectors(read)
    trigonometry_circle_vectors(read)
    matrix_multiply_vectors(read)
    matrix_translate_vectors(read)
    matrix_transform_positions_vectors(read)
    matrix_scale_rows_vectors(read)
    matrix_rotate_y_vectors(read)
    matrix_rotate_x_vectors(read)
    matrix_transform_direction_vectors(read)
    rand_vectors(read)
    atol_vectors(read)
    atoi64_vectors(read)
    shortsort_vectors(read)
    qsort_vectors(read)
    camera_step_towards_vectors(read)
    camera_smooth_follow_vectors(read)
    camera_snap_eye_smooth_target_vectors(read)
    camera_advance_flags_vectors(read)
    camera_orientation_axes_vectors(read)
    camera_offset_vectors(read)
    camera_snap_vectors(read)
    player_slot_vectors(read)
    display_id_vectors(read)
    camera_apply_mode_vectors(read)
    camera_select_mode_vectors(read)
    camera_resolve_snapped_collision_vectors(read)
    camera_resolve_target_collision_vectors(read)
    camera_update_mode_selection_vectors(read)
    matrix_determinant_vectors(read)
    matrix_invert_vectors(read)
    transform_copy_current_vectors(read)
    transform_replace_current_vectors(read)
    transform_capture_inverse_vectors(read)
    camera_viewport_projection_vectors(read)
    camera_compute_angles_vectors(read)
    camera_target_client_id_vectors(read)
    camera_request_temporary_mode_vectors(read)
    camera_release_temporary_mode_vectors(read)
    camera_restore_default_target_vectors(read)
    camera_copy_override_vectors(read)
    camera_bind_target_vectors(read)
    camera_lock_target_vectors(read)
    camera_shake_preset_vectors(read)
    camera_shake_custom_vectors(read)
    camera_override_mode_vectors(read)
    camera_target_override_mode_vectors(read)
    camera_orbit_mode_vectors(read)
    camera_focus_look_mode_vectors(read)
    camera_pad_center_vectors(read)
    camera_pad_orbit_vectors(read)
    camera_pad_snap_behind_vectors(read)
    matrix_rotate_z_vectors(read)
    camera_step_angle_vectors(read)
    camera_step_scalar_vectors(read)
    camera_smooth_scalar_vectors(read)
    camera_set_follow_preset_vectors(read)
    camera_follow_relative_offsets_vectors(read)
    camera_follow_attach_target_vectors(read)
    camera_follow_cutscene_view_vectors(read)
    camera_follow_eye_from_yaw_vectors(read)
    camera_follow_target_vertical_aim_vectors(read)
    camera_follow_look_ahead_vectors(read)
    camera_follow_lock_target_vectors(read)
    camera_close_follow_lock_target_vectors(read)
    camera_close_follow_focus_vectors(read)
    camera_cutscene_post_update_vectors(read)
    camera_preview_eye_spherical_vectors(read)
    camera_preview_intro_vectors(read)
    camera_preview_zoom_vectors(read)
    camera_preview_idle_orbit_vectors(read)
    camera_preview_menu_focus_vectors(read)
    polyline_sample_vectors(read)
    binomial_coefficient_vectors(read)
    bezier_evaluate_vectors(read)
    camera_cutscene_apply_anchor_vectors(read)
    camera_cutscene_sync_status_vectors(read)
    camera_set_orientation_axes_vectors(read)
    camera_set_global_up_axis_vectors(read)
    camera_linear_pan_init_vectors(read)
    camera_linear_pan_step_vectors(read)
    camera_path_task_init_vectors(read)
    camera_path_task_step_vectors(read)
    transform_position_vectors(read)
    transform_multiply_matrix_vectors(read)
    camera_apply_inverse_view_vectors(read)
    camera_inverse_view_transform_point_vectors(read)
    transform_matrix_point_vectors(read)
    camera_orbit_align_vectors(read)
    hexahedron_bounds_vectors(read)
    sphere_bounds_vectors(read)
    bounds_intersect_vectors(read)
    hexahedron_intersects_sphere_vectors(read)
    rotate_axis_vectors(read)
    transform_load_identity_vectors(read)
    transform_translate_xyz_vectors(read)
    camera_viewport_apply_scale_vectors(read)
    camera_viewport_apply_vectors(read)
    camera_viewport_reset_vectors(read)
    camera_point_view_margin_vectors(read)
    triangle_area_2d_vectors(read)
    quads_overlap_2d_vectors(read)
    quads_overlap_mask_3d_vectors(read)
    quads_intersect_3d_vectors(read)
    hexahedra_intersect_vectors(read)
    bezier_distance_sample_vectors(read)
    depth_clip_range_vectors(read)
    device_viewport_vectors(read)
    clip_window_vectors(read)
    viewport_save_restore_vectors(read)
    camera_keyframe_recorder_vectors(read)
    transform_rotate_euler_vectors(read)
    transform_pre_multiply_current_vectors(read)
    transform_mirror_plane_vectors(read)
    transform_reset_mirrored_basis_vectors(read)
    camera_view_default_vectors(read)
    camera_screen_viewport_init_vectors(read)
    locate_keyframes_16_vectors(read)
    ninja_color_apply_ambient_vectors(read)
    ninja_color_resolve_vectors(read)
    ninja_quaternion_euler_vectors(read)
    ninja_vertex_transform_vectors(read)
    ninja_strip_expander_vectors(read)
    float_truncate_towards_zero_vectors(read)
    ninja_translucent_alpha_scan_vectors(read)
    ninja_stream_reset_vectors(read)
    ninja_indexed_lit_strip_vectors(read)
    ninja_indexed_strip_builder_vectors(read)
    ninja_material_state_vectors(read)
    ninja_chunk_state_vectors(read)
    ninja_stream_bind_vectors(read)
    word_filter_vectors(read)
    game_packet_handler_vectors(read)
    game_packet_sender_vectors(read)
    player_subcommand_vectors(read)
    player_status_vectors(read)
    controller_button_vectors(read)
    challenge_mode_vectors(read)
    player_motion_and_color_vectors(read)
    chat_hud_vectors(read)
    gameplay_batch29_vectors(read)
    gameplay_batch30_vectors(read)
    gameplay_batch31_vectors(read)
    gameplay_batch32_vectors(read)
    gameplay_batch33_vectors(read)
    gameplay_batch34_vectors(read)
    gameplay_batch35_vectors(read)
    gameplay_batch36_vectors(read)
    gameplay_batch37_vectors(read)
    gameplay_batch38_vectors(read)
    gameplay_batch39_vectors(read)
    photon_blast_vectors(read)
    technique_vectors(read)
    lzss_compress_vectors(read)
    item_hotbar_vectors(read)
    magic_damage_vectors(read)
    physical_damage_vectors(read)
    physical_attack_and_status_vectors(read)
    combat_targeting_and_poison_vectors(read)
    locomotion_and_hud_queue_vectors(read)
    actor_navigation_vectors(read)
    entity_collider_sweep_vectors(read)
    wall_slide_vectors(read)
    target_lock_vectors(read)
    stage_visibility_vectors(read)
    target_lock_commit_vectors(read)
    keyboard_action_vectors(read)
    swatch_beat_and_sound_test_vectors(read)
    action_palette_target_lock_vectors(read)
    map_event_and_random_spawn_vectors(read)
    map_room_wave_generator_vectors(read)
    partner_follow_vectors(read)
    partner_combat_sensor_vectors(read)
    partner_behavior_vectors(read)
    ftol_vectors(read)
    allmul_vectors(read)
    allshr_vectors(read)
    aullshr_vectors(read)
    aulldiv_vectors(read)
    alldiv_vectors(read)
    shl12_vectors(read)
    shr12_vectors(read)
    addl_vectors(read)
    add12_vectors(read)
    ip6_v4_vectors(read)
    ascii_strnicmp_vectors(read)
    tolower_c_vectors(read)
    toupper_c_vectors(read)
    partner_technique_vectors(read)
    partner_ai_member_vectors(read)
    slot_request_vectors(read)
    table_record_family_vectors(read)
    table_record_swap_vectors(read)
    table_record_writeback_vectors(read)
    table_record_fixed_vectors(read)
    table_view_floats_vectors(read)
    table_selection_reset_vectors(read)
    table_teardown_vectors(read)
    table_selection_change_vectors(read)
    table_query_bytes_vectors(read)
    table_query_frame_vectors(read)
    table_resolve_entry_vectors(read)
    table_small_actions_vectors(read)
    table_span_wrappers_vectors(read)
    table_palette_select_vectors(read)
    table_stream_span_vectors(read)
    table_bytes_for_id_vectors(read)
    table_selection_copies_vectors(read)
    table_compound_query_vectors(read)
    table_negated_release_vectors(read)
    table_batch114_vectors(read)
    table_word_list_flag_vectors(read)
    table_span_config_vectors(read)
    table_word_entry_vectors(read)
    span_record_vectors(read)
    span_record_extended_vectors(read)
    table_cell_math_vectors(read)
    table_cell_lookup_vectors(read)
    table_descriptor_record_vectors(read)
    slot_item_record_vectors(read)
    effect_and_handle_vectors(read)
    effect_table_and_arg_push_vectors(read)
    record_copy_and_preset_vectors(read)
    cell_record_submit_vectors(read)
    short_record_and_slot_status_vectors(read)
    flagged_record_vectors(read)
    text_append_vectors(read)
    text_source_vectors(read)
    global_store_and_range_vectors(read)
    quest_file_load_vectors(read)
    quest_bin_parse_vectors(read)
    chunk_flag_and_destructor_vectors(read)
    dual_child_construct_vectors(read)
    quest_flag_vectors(read)
    quest_flag_player_vectors(read)
    quest_flag_sync_vectors(read)
    resource_holder_destructor_vectors(read)
    quest_script_holder_construct_vectors(read)
    quest_script_holder_factory_vectors(read)
    quest_script_helper_vectors(read)
    quest_script_thread_vectors(read)
    table_group_average_vectors(read)
    table_cutscene_bridge_vectors(read)
    table_pointer_write_vectors(read)
    table_ratio_block_vectors(read)
    table_span_variants_vectors(read)
    table_group_counter_vectors(read)
    table_selection_group_vectors(read)
    table_state_span_vectors(read)


def player_slot_vectors(read):
    """0x0068D5A8: looks up a player object from the twelve-entry active player table."""
    slots = [0x60001000 + i * 0x100 if i % 3 != 2 else 0 for i in range(12)]
    table = struct.pack("<12I", *slots)
    vectors = []
    for index in [0, 1, 2, 5, 11, 12, -1, 0xFFFF, 0x10000]:
        _, result, _, _ = run_extended(
            read,
            0x0068D5A8,
            31,
            [index & 0xFFFFFFFF],
            memory=[(0x00A94254, table)],
        )
        slot_index = -1
        for i, ptr in enumerate(slots):
            if ptr != 0 and ptr == result:
                slot_index = i
                break
        vectors.append({
            "index": index,
            "slots": [ptr != 0 for ptr in slots],
            "expectedSlotIndex": slot_index,
        })
    write("0068D5A8.json", vectors)


def display_id_vectors(read):
    """0x007BB6D0: reads the local display / player slot index global at 0x00A9C4F4."""
    vectors = []
    for value in [0, 1, 2, 3, 11, 0xFFFF, 0x12345678]:
        _, result, _, _ = run_extended(
            read,
            0x007BB6D0,
            6,
            [],
            memory=[(0x00A9C4F4, struct.pack("<I", value))],
        )
        vectors.append({"displayId": value, "result": result})
    write("007BB6D0.json", vectors)


def camera_apply_mode_vectors(read):
    """0x004D1FF4: applies a mode object's eye, target, smoothing, and FOV to the active controller."""
    MODE_ADDR = 0x50001000
    MODE_SIZE = 108
    vectors = []
    cases = [
        (0x00000000, 0, (1.0, 2.0, 3.0), (4.0, 5.0, 6.0), 0x36C1, 0.25, 0.5, 0x3555),
        (0x00000004, 1, (-12.5, 3.25, 48.75), (2.5, -1.5, 12.25), 0x3555, 0.125, 0.75, 0x3555),
        (0x00000008, 2, (100.25, 20.5, -30.75), (90.5, 15.25, -20.125), 0x4000, 0.4, 0.289, 0x36C1),
        (0x0000000C, 3, (0.5, 1.5, -2.5), (-0.5, 2.5, 3.5), 0x2AAA, 0.0, 1.0, 0x2AAA),
        (0x00000001, 0, (10.0, 20.0, 30.0), (11.0, 22.0, 33.0), 0x36C1, 0.33, 0.66, 0x36C1),
    ]
    for flags_before, display_id, eye, target, fov, eye_smooth, target_smooth, ctrl_fov in cases:
        cam = bytearray(CAMERA_SIZE)
        struct.pack_into("<3f", cam, 0x178, 9.0, 8.0, 7.0)
        struct.pack_into("<3f", cam, 0x184, 6.0, 5.0, 4.0)
        struct.pack_into("<i", cam, 0x19C, ctrl_fov)
        mode = bytearray(MODE_SIZE)
        struct.pack_into("<I", mode, 0x00, 0x00AFC4E8)
        struct.pack_into("<3f", mode, 0x3C, *eye)
        struct.pack_into("<3f", mode, 0x48, *target)
        struct.pack_into("<i", mode, 0x54, fov)
        struct.pack_into("<2f", mode, 0x58, eye_smooth, target_smooth)
        mem = [
            (CAMERA, bytes(cam)),
            (MODE_ADDR, bytes(mode)),
            (0x00A48A54, struct.pack("<I", CAMERA)),
            (0x00A489FC, struct.pack("<I", flags_before)),
            (0x00A9C4F4, struct.pack("<I", display_id)),
        ]
        _, _, captured = run(
            read,
            0x004D1FF4,
            353,
            [],
            registers={"ecx": MODE_ADDR},
            memory=mem,
            capture=[(CAMERA, CAMERA_SIZE), (0x00A489FC, 4)],
        )
        vectors.append({
            "flagsBefore": flags_before,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
            "displayId": display_id,
            "modeInput": bytes(mode).hex(),
            "cameraInput": bytes(cam).hex(),
            "cameraOutput": captured[CAMERA].hex(),
        })
    write("004D1FF4.json", vectors)


def camera_select_mode_vectors(read):
    """0x004D3AA0: updates the active camera mode index and invokes the mode activation slot."""
    MODE_BASE = 0x50001000
    vectors = []
    ptrs = [MODE_BASE + i * 128 if i != 7 else 0 for i in range(13)]
    table = struct.pack("<13I", *ptrs)
    base_mode = bytearray(108)
    struct.pack_into("<I", base_mode, 0x00, 0x00AFC4E8)
    for initial in [0, 3]:
        for target in [0, 1, 4, 7, 12]:
            mem = [
                (0x00A489F4, struct.pack("<B", initial)),
                (0x00A48A00, table),
            ]
            for ptr in ptrs:
                if ptr != 0:
                    mem.append((ptr, bytes(base_mode)))
            _, _, captured = run(
                read,
                0x004D3AA0,
                25,
                [],
                registers={"eax": target},
                memory=mem,
                capture=[(0x00A489F4, 1)],
            )
            vectors.append({
                "initialMode": initial,
                "targetMode": target,
                "hasMode": ptrs[target] != 0,
                "activeModeAfter": captured[0x00A489F4][0],
            })
    write("004D3AA0.json", vectors)


def _collision_memory(triangle_hit, tri_v0, tri_v1, tri_v2, normal):
    verts = struct.pack("<9f", *tri_v0, *tri_v1, *tri_v2)
    tri = struct.pack("<4H3f", 0, 1, 2, 0x901, *normal) + b"\x00" * 16
    hdr = struct.pack("<4I", 0, 0x50002300, 1, 0x50002400)
    node = struct.pack("<I4fI", 0x50002200, 0.0, 0.0, 0.0, 10000.0, 0x901)
    sec = b"\x00" * 28 + struct.pack("<2I", 0x50002100 if triangle_hit else 0, 0)
    return [
        (0x50002000, sec),
        (0x50002100, node),
        (0x50002200, hdr),
        (0x50002300, verts),
        (0x50002400, tri),
        (0x50003000, b"\x00" * 64),
        (0x00AAB3F0, struct.pack("<I", 0x50002000)),
        (0x00A9BC88, struct.pack("<I", 0x50003000)),
    ]


def camera_resolve_snapped_collision_vectors(read):
    """0x004D3BA8: sweeps from snapped eye to desired eye against collision geometry."""
    norm_diag = (0.0, 0.6, 0.8)
    planes = [
        ((-100.0, -100.0, 0.0), (100.0, -100.0, 0.0), (0.0, 100.0, 0.0), (0.0, 0.0, 1.0)),
        ((-200.0, -100.0, -200.0), (200.0, -100.0, 200.0), (-200.0, 200.0, 200.0), norm_diag),
    ]
    cases = [
        (False, 0, (1.5, 2.5, 3.5), (0.0, 0.0, 10.0), (0.0, 0.0, -10.0)),
        (True, 0, (1.5, 2.5, 3.5), (0.0, 0.0, 10.0), (0.0, 0.0, -10.0)),
        (True, 0, (5.0, 6.0, 7.0), (0.0, 0.0, 10.0), (0.0, 0.0, 20.0)),
        (True, 1, (2.0, 3.0, 4.0), (10.0, 25.0, 30.0), (-5.0, -10.0, -15.0)),
        (True, 0, (-1.0, -2.0, -3.0), (0.0, 0.0, 0.0), (0.0, 0.0, 0.0)),
    ]
    vectors = []
    for has_mesh, plane_idx, eye, snapped, desired in cases:
        cam = bytearray(CAMERA_SIZE)
        struct.pack_into("<3f", cam, 0x178, *eye)
        struct.pack_into("<3f", cam, 0x1C8, *snapped)
        struct.pack_into("<3f", cam, 0x1A0, *desired)
        mem = [(CAMERA, bytes(cam))] + _collision_memory(has_mesh, *planes[plane_idx])
        _, _, captured = run(
            read,
            0x004D3BA8,
            240,
            [0],
            registers={"ecx": CAMERA, "fpcw": 0x027F},
            memory=mem,
            capture=[(CAMERA, CAMERA_SIZE), (0x00A9BC84, 4), (0x50003000, 24)],
        )
        hit_flag = struct.unpack("<I", captured[0x00A9BC84])[0] != 0
        hit_vals = struct.unpack("<6f", captured[0x50003000])
        vectors.append({
            "hit": hit_flag,
            "hitPosition": [float_bits(c) for c in hit_vals[0:3]],
            "hitNormal": [float_bits(c) for c in hit_vals[3:6]],
            "input": bytes(cam).hex(),
            "output": captured[CAMERA].hex(),
        })
    write("004D3BA8.json", vectors)


def camera_resolve_target_collision_vectors(read):
    """0x004D3D6C: sweeps from target to eye when a primary collision hit occurred."""
    norm_diag = (0.0, 0.6, 0.8)
    planes = [
        ((-100.0, -100.0, 0.0), (100.0, -100.0, 0.0), (0.0, 100.0, 0.0), (0.0, 0.0, 1.0)),
        ((-200.0, -100.0, -200.0), (200.0, -100.0, 200.0), (-200.0, 200.0, 200.0), norm_diag),
    ]
    cases = [
        (0, False, 0, (1.0, 2.0, 3.0), (4.0, 5.0, 10.0), (0.0, 0.0, -10.0)),
        (1, False, 0, (1.0, 2.0, 3.0), (0.0, 0.0, 10.0), (0.0, 0.0, -10.0)),
        (1, True, 0, (1.0, 2.0, 3.0), (0.0, 0.0, 10.0), (0.0, 0.0, -10.0)),
        (1, True, 1, (7.0, 8.0, 9.0), (10.0, 25.0, 30.0), (-5.0, -10.0, -15.0)),
    ]
    vectors = []
    for has_hit, has_mesh, plane_idx, snapped, target, eye in cases:
        cam = bytearray(CAMERA_SIZE)
        struct.pack_into("<I", cam, 0x174, has_hit)
        struct.pack_into("<3f", cam, 0x178, *eye)
        struct.pack_into("<3f", cam, 0x184, *target)
        struct.pack_into("<3f", cam, 0x1C8, *snapped)
        mem = [
            (CAMERA, bytes(cam)),
            (0x00A9C4F4, struct.pack("<I", 0)),
        ] + _collision_memory(has_mesh, *planes[plane_idx])
        _, _, captured = run(
            read,
            0x004D3D6C,
            134,
            [0],
            registers={"ecx": CAMERA, "fpcw": 0x027F},
            memory=mem,
            capture=[(CAMERA, CAMERA_SIZE), (0x00A9BC84, 4), (0x50003000, 24)],
        )
        hit_flag = struct.unpack("<I", captured[0x00A9BC84])[0] != 0
        hit_vals = struct.unpack("<6f", captured[0x50003000])
        vectors.append({
            "hit": hit_flag,
            "hitPosition": [float_bits(c) for c in hit_vals[0:3]],
            "hitNormal": [float_bits(c) for c in hit_vals[3:6]],
            "input": bytes(cam).hex(),
            "output": captured[CAMERA].hex(),
        })
    write("004D3D6C.json", vectors)


def camera_update_mode_selection_vectors(read):
    """0x004D3974: evaluates mode transitions and rebinds the local player entity."""
    MODE0_ADDR = 0x50001000
    MODE3_ADDR = 0x50001100
    PLAYER_ADDR = 0x50004000
    MODE_SIZE = 108
    vectors = []

    def make_mode(eye, target):
        m = bytearray(MODE_SIZE)
        struct.pack_into("<I", m, 0x00, 0x00AFC4E8)
        struct.pack_into("<H", m, 0x20, 0xFFFF)
        struct.pack_into("<3f", m, 0x3C, *eye)
        struct.pack_into("<3f", m, 0x48, *target)
        return bytes(m)

    player_bytes = bytearray(32)
    struct.pack_into("<H", player_bytes, 0x1C, 7)

    mode0_bytes = make_mode((1.0, 2.0, 3.0), (4.0, 5.0, 6.0))
    mode3_bytes = make_mode((10.0, 20.0, 30.0), (40.0, 50.0, 60.0))

    cases = [
        (0x00000004, 1, 3, 2, 0, True),
        (0x00000002, 1, 3, 2, 0, True),
        (0x00000024, 1, 3, 0, 0, True),
        (0x00000084, 0, 3, 0, 5, False),
        (0x00000804, 0, 3, 0, 0, True),
    ]
    for flags_before, active_before, prev_before, mode_offset, display_id, has_player in cases:
        cam = bytearray(CAMERA_SIZE)
        struct.pack_into("<i", cam, 0x20, mode_offset)
        modes_table = [0] * 13
        modes_table[0] = MODE0_ADDR
        modes_table[3] = MODE3_ADDR
        slots = [0] * 12
        if has_player:
            slots[display_id] = PLAYER_ADDR
        mem = [
            (CAMERA, bytes(cam)),
            (MODE0_ADDR, mode0_bytes),
            (MODE3_ADDR, mode3_bytes),
            (PLAYER_ADDR, bytes(player_bytes)),
            (0x00A48A54, struct.pack("<I", CAMERA)),
            (0x00A489FC, struct.pack("<I", flags_before)),
            (0x00A489F4, struct.pack("<B", active_before)),
            (0x00A489F5, struct.pack("<B", prev_before)),
            (0x00A48A00, struct.pack("<13I", *modes_table)),
            (0x00A9C4F4, struct.pack("<I", display_id)),
            (0x00A94254, struct.pack("<12I", *slots)),
        ]
        _, _, captured = run(
            read,
            0x004D3974,
            295,
            [],
            registers={"ecx": CAMERA},
            memory=mem,
            capture=[
                (CAMERA, CAMERA_SIZE),
                (MODE0_ADDR, MODE_SIZE),
                (MODE3_ADDR, MODE_SIZE),
                (0x00A489FC, 4),
                (0x00A489F4, 1),
            ],
        )
        m0_out = captured[MODE0_ADDR]
        m3_out = captured[MODE3_ADDR]
        vectors.append({
            "flagsBefore": flags_before,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
            "activeBefore": active_before,
            "activeAfter": captured[0x00A489F4][0],
            "previousMode": prev_before,
            "modeOffset": mode_offset,
            "displayId": display_id,
            "hasPlayer": has_player,
            "playerIndex": 7,
            "mode0Eye": [float_bits(1.0), float_bits(2.0), float_bits(3.0)],
            "mode0Target": [float_bits(4.0), float_bits(5.0), float_bits(6.0)],
            "expectedMode0ClientId": struct.unpack_from("<H", m0_out, 0x20)[0],
            "expectedMode0Attached": struct.unpack_from("<I", m0_out, 0x1C)[0] == PLAYER_ADDR,
            "expectedMode3ClientId": struct.unpack_from("<H", m3_out, 0x20)[0],
            "expectedMode3Attached": struct.unpack_from("<I", m3_out, 0x1C)[0] == PLAYER_ADDR,
            "expectedControllerAttached": struct.unpack_from("<I", captured[CAMERA], 0x90)[0] == PLAYER_ADDR,
            "cameraOutput": captured[CAMERA].hex(),
        })
    write("004D3974.json", vectors)


def _sample_matrices():
    return [
        [1, 0, 0, 0,  0, 1, 0, 0,  0, 0, 1, 0,  0, 0, 0, 1],
        [2, 0, 0, 0,  0, 3, 0, 0,  0, 0, 4, 0,  10, -20, 30, 1],
        [0, 0, 1, 0,  0, 1, 0, 0,  -1, 0, 0, 0,  1.5, -2.25, 3.75, 1],
        [1.25, -0.5, 0.25, 0.0,  0.5, 1.5, -0.75, 0.0,  -0.25, 0.75, 2.0, 0.0,  4.0, -5.0, 6.0, 1.0],
        [1, 2, 3, 4,  2, 4, 6, 8,  1, 0, 1, 0,  0, 1, 0, 1],
        [0, 0, 0, 0,  0, 0, 0, 0,  0, 0, 0, 0,  0, 0, 0, 0],
        [0.5, 1.25, -0.75, 0.125,  -1.0, 2.5, 0.5, -0.25,  0.75, -0.5, 1.75, 0.5,  3.25, -1.5, 2.75, 1.25],
    ]


def matrix_determinant_vectors(read):
    """0x0084A778: 4x4 matrix determinant."""
    vectors = []
    for mat in _sample_matrices():
        raw = struct.pack("<16f", *mat)
        val, _, _, _ = run_extended(
            read,
            0x0084A778,
            403,
            [],
            registers={"ecx": 0x50000000, "fpcw": 0x027F},
            memory=[(0x50000000, raw)],
        )
        det32 = struct.unpack("<f", struct.pack("<f", val))[0]
        vectors.append({
            "matrix": [float_bits(v) for v in mat],
            "result": float_bits(det32),
        })
    write("0084A778.json", vectors)


def matrix_invert_vectors(read):
    """0x0083C670: in-place 4x4 matrix inverse with 3.4e38 singular fill."""
    vectors = []
    for mat in _sample_matrices():
        raw = struct.pack("<16f", *mat)
        _, eax, _, captured = run_extended(
            read,
            0x0083C670,
            1779,
            [],
            registers={"ecx": 0x50000000, "fpcw": 0x027F},
            memory=[(0x50000000, raw)],
            capture=[(0x50000000, 64)],
        )
        out = struct.unpack("<16f", captured[0x50000000])
        vectors.append({
            "input": [float_bits(v) for v in mat],
            "succeeded": eax != 0,
            "output": [float_bits(v) for v in out],
        })
    write("0083C670.json", vectors)


def transform_copy_current_vectors(read):
    """0x00831650: copies top matrix from stack pointer global 0x00AF0328."""
    vectors = []
    for mat in _sample_matrices()[:4]:
        raw = struct.pack("<16f", *mat)
        mem = [
            (0x00AF0328, struct.pack("<I", 0x50000000)),
            (0x50000000, raw),
            (0x50001000, b"\x00" * 64),
        ]
        _, _, captured = run(
            read,
            0x00831650,
            100,
            [],
            registers={"ecx": 0x50001000},
            memory=mem,
            capture=[(0x50001000, 64)],
        )
        out = struct.unpack("<16f", captured[0x50001000])
        vectors.append({"matrix": [float_bits(v) for v in mat], "result": [float_bits(v) for v in out]})
    write("00831650.json", vectors)


def transform_replace_current_vectors(read):
    """0x0083B410: replaces top matrix at 0x00AF0328."""
    vectors = []
    for mat in _sample_matrices()[:4]:
        raw = struct.pack("<16f", *mat)
        mem = [
            (0x00AF0328, struct.pack("<I", 0x50000000)),
            (0x50000000, b"\x00" * 64),
            (0x50001000, raw),
        ]
        _, _, captured = run(
            read,
            0x0083B410,
            107,
            [],
            registers={"ecx": 0, "edx": 0x50001000},
            memory=mem,
            capture=[(0x50000000, 64)],
        )
        out = struct.unpack("<16f", captured[0x50000000])
        vectors.append({"matrix": [float_bits(v) for v in mat], "result": [float_bits(v) for v in out]})
    write("0083B410.json", vectors)


def transform_capture_inverse_vectors(read):
    """0x00782984: push-copy, invert, copy out, pop on transformation stack."""
    vectors = []
    for mat in _sample_matrices():
        raw = struct.pack("<16f", *mat)
        mem = [
            (0x00AF0328, struct.pack("<I", 0x50000000)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
            (0x50000000, raw + b"\x00" * 64),
            (0x50001000, b"\x00" * 64),
        ]
        _, _, captured = run(
            read,
            0x00782984,
            27,
            [0, 0x50001000],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(0x50001000, 64), (0x50000000, 64), (0x00AF0384, 4)],
        )
        inv_out = struct.unpack("<16f", captured[0x50001000])
        top_out = struct.unpack("<16f", captured[0x50000000])
        vectors.append({
            "input": [float_bits(v) for v in mat],
            "inverse": [float_bits(v) for v in inv_out],
            "topAfter": [float_bits(v) for v in top_out],
            "depthAfter": struct.unpack("<I", captured[0x00AF0384])[0],
        })
    write("00782984.json", vectors)


def camera_viewport_projection_vectors(read):
    """0x00836100: multiplies fixed viewport scale/offset matrix with projection matrix at 0x00ACC040."""
    vectors = []
    for mat in _sample_matrices()[:4]:
        raw = struct.pack("<16f", *mat)
        mem = [
            (0x00ACC040, raw),
            (0x00ACCA40, b"\x00" * 128),
        ]
        _, _, captured = run(
            read,
            0x00836100,
            180,
            [],
            memory=mem,
            capture=[(0x00ACCA40, 64)],
        )
        out = struct.unpack("<16f", captured[0x00ACCA40])
        vectors.append({
            "projection": [float_bits(v) for v in mat],
            "result": [float_bits(v) for v in out],
        })
    write("00836100.json", vectors)


def camera_compute_angles_vectors(read):
    """0x004D6448: converts a forward vector to 16-bit fixed-point pitch and yaw angles."""
    vectors = []
    dirs = [
        (0.0, 0.0, -1.0),
        (0.0, 0.0, 1.0),
        (1.0, 0.0, 0.0),
        (-1.0, 0.0, 0.0),
        (0.0, 1.0, 0.0),
        (0.0, -1.0, 0.0),
        (1.0, 1.0, -1.0),
        (-2.5, 0.75, 4.25),
        (0.125, -3.5, -0.25),
    ]
    for d in dirs:
        _, _, captured = run(
            read,
            0x004D6448,
            143,
            [0x50000000, 0x50001000, 0x50001004],
            registers={"fpcw": 0x027F},
            memory=[(0x50000000, struct.pack("<3f", *d)), (0x50001000, b"\x00" * 8)],
            capture=[(0x50001000, 8)],
        )
        pitch, yaw = struct.unpack("<2i", captured[0x50001000])
        vectors.append({"direction": [float_bits(v) for v in d], "pitch": pitch, "yaw": yaw})
    write("004D6448.json", vectors)


def camera_target_client_id_vectors(read):
    """0x004D30D4: reads attached entity slot id or returns 0xFFFF."""
    vectors = []
    player = bytearray(32)
    struct.pack_into("<H", player, 0x1C, 9)
    for has_cam, has_target in [(False, False), (True, False), (True, True)]:
        cam = bytearray(CAMERA_SIZE)
        if has_target:
            struct.pack_into("<I", cam, 0x90, 0x50004000)
        mem = [
            (0x00A48A54, struct.pack("<I", CAMERA if has_cam else 0)),
            (CAMERA, bytes(cam)),
            (0x50004000, bytes(player)),
        ]
        _, eax, _, _ = run_extended(read, 0x004D30D4, 30, [], memory=mem)
        vectors.append({
            "hasCamera": has_cam,
            "hasTarget": has_target,
            "playerIndex": 9,
            "result": eax,
        })
    write("004D30D4.json", vectors)


def camera_request_temporary_mode_vectors(read):
    """0x004D3180: enters a temporary camera mode when bit 3 is clear."""
    MODE_BASE = 0x50001000
    vectors = []
    base_mode = bytearray(108)
    struct.pack_into("<I", base_mode, 0x00, 0x00AFC4E8)
    for flags_before, active_before, prev_before, requested in [
        (0x0, 0, 0, 4),
        (0x8, 2, 1, 4),
        (0x4, 5, 1, 6),
        (0x4, 9, 2, 3),
        (0x0, 4, 1, 4),
    ]:
        table = struct.pack("<13I", *([MODE_BASE + i * 128 for i in range(13)]))
        mem = [
            (0x00A489FC, struct.pack("<I", flags_before)),
            (0x00A489F4, struct.pack("<B", active_before)),
            (0x00A489F5, struct.pack("<B", prev_before)),
            (0x00A48A00, table),
        ]
        for i in range(13):
            mem.append((MODE_BASE + i * 128, bytes(base_mode)))
        _, eax, _, captured = run_extended(
            read,
            0x004D3180,
            92,
            [requested],
            memory=mem,
            capture=[(0x00A489FC, 4), (0x00A489F4, 1), (0x00A489F5, 1)],
        )
        vectors.append({
            "flagsBefore": flags_before,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
            "activeBefore": active_before,
            "activeAfter": captured[0x00A489F4][0],
            "prevBefore": prev_before,
            "prevAfter": captured[0x00A489F5][0],
            "requested": requested,
            "result": eax != 0,
        })
    write("004D3180.json", vectors)


def camera_release_temporary_mode_vectors(read):
    """0x004D31DC: clears temporary bit 0x08 and sets restore bit 0x20."""
    vectors = []
    for flags_before in [0x0, 0x8, 0x28, 0x808, 0x4]:
        _, _, captured = run(
            read,
            0x004D31DC,
            23,
            [],
            memory=[(0x00A489FC, struct.pack("<I", flags_before))],
            capture=[(0x00A489FC, 4)],
        )
        vectors.append({
            "flagsBefore": flags_before,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
        })
    write("004D31DC.json", vectors)


def camera_restore_default_target_vectors(read):
    """0x004D3250: clears lock flag bit 2, restores mode 5 FOV, and rebinds player."""
    MODE0 = 0x50001000
    MODE5 = 0x50001100
    PLAYER = 0x50004000
    vectors = []

    def mk_mode(eye, target, fov=0x36C1):
        m = bytearray(108)
        struct.pack_into("<I", m, 0x00, 0x00AFC4E8)
        struct.pack_into("<H", m, 0x20, 0xFFFF)
        struct.pack_into("<3f", m, 0x3C, *eye)
        struct.pack_into("<3f", m, 0x48, *target)
        struct.pack_into("<i", m, 0x54, fov)
        return bytes(m)

    player = bytearray(32)
    struct.pack_into("<H", player, 0x1C, 5)
    for flags_before, active, stored_fov, has_player in [
        (0x4, 5, 0x2800, True),
        (0x4, 0, 0x2800, True),
        (0x0, 5, 0x2800, False),
    ]:
        cam = bytearray(CAMERA_SIZE)
        table = [0] * 13
        table[0] = MODE0
        table[5] = MODE5
        slots = [0] * 12
        if has_player:
            slots[0] = PLAYER
        mem = [
            (CAMERA, bytes(cam)),
            (MODE0, mk_mode((1.0, 2.0, 3.0), (4.0, 5.0, 6.0))),
            (MODE5, mk_mode((7.0, 8.0, 9.0), (1.0, 1.0, 1.0), 0x36C1)),
            (PLAYER, bytes(player)),
            (0x00A48A54, struct.pack("<I", CAMERA)),
            (0x00A489FC, struct.pack("<I", flags_before)),
            (0x00A489F4, struct.pack("<B", active)),
            (0x00A48A00, struct.pack("<13I", *table)),
            (0x00A48B24, struct.pack("<i", stored_fov)),
            (0x00A9C4F4, struct.pack("<I", 0)),
            (0x00A94254, struct.pack("<12I", *slots)),
        ]
        _, _, captured = run(
            read,
            0x004D3250,
            292,
            [],
            memory=mem,
            capture=[(CAMERA, CAMERA_SIZE), (MODE0, 108), (MODE5, 108), (0x00A489FC, 4)],
        )
        m5_out = captured[MODE5]
        m0_out = captured[MODE0]
        vectors.append({
            "flagsBefore": flags_before,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
            "activeMode": active,
            "storedFov": stored_fov,
            "hasPlayer": has_player,
            "playerIndex": 5,
            "mode0Eye": [float_bits(1.0), float_bits(2.0), float_bits(3.0)],
            "mode0Target": [float_bits(4.0), float_bits(5.0), float_bits(6.0)],
            "mode5FovAfter": struct.unpack_from("<i", m5_out, 0x54)[0],
            "mode0ClientIdAfter": struct.unpack_from("<H", m0_out, 0x20)[0],
            "mode5ClientIdAfter": struct.unpack_from("<H", m5_out, 0x20)[0],
            "cameraOutput": captured[CAMERA].hex(),
        })
    write("004D3250.json", vectors)


def camera_copy_override_vectors(read):
    """0x004D3374: copies eye, target, and FOV from an override request into active mode."""
    MODE = 0x50001000
    REQ = 0x50002000
    vectors = []
    for flags in [0x0, 0x4, 0x8]:
        req = bytearray(68)
        struct.pack_into("<i", req, 0x14, 0x3000)
        struct.pack_into("<3f", req, 0x1C, 11.0, 22.0, 33.0)
        struct.pack_into("<3f", req, 0x28, 44.0, 55.0, 66.0)
        mode = bytearray(108)
        struct.pack_into("<I", mode, 0x00, 0x00AFC4E8)
        struct.pack_into("<3f", mode, 0x3C, 1.0, 2.0, 3.0)
        struct.pack_into("<3f", mode, 0x48, 4.0, 5.0, 6.0)
        struct.pack_into("<i", mode, 0x54, 0x36C1)
        table = struct.pack("<13I", MODE, *([0] * 12))
        _, _, captured = run(
            read,
            0x004D3374,
            74,
            [REQ],
            memory=[
                (MODE, bytes(mode)),
                (REQ, bytes(req)),
                (0x00A489FC, struct.pack("<I", flags)),
                (0x00A489F4, struct.pack("<B", 0)),
                (0x00A48A00, table),
            ],
            capture=[(MODE, 108)],
        )
        m_out = captured[MODE]
        vectors.append({
            "flags": flags,
            "modeEyeAfter": [float_bits(v) for v in struct.unpack_from("<3f", m_out, 0x3C)],
            "modeTargetAfter": [float_bits(v) for v in struct.unpack_from("<3f", m_out, 0x48)],
            "modeFovAfter": struct.unpack_from("<i", m_out, 0x54)[0],
        })
    write("004D3374.json", vectors)


def camera_bind_target_vectors(read):
    """0x004D2FB4: binds target entity to active mode and mode 0."""
    MODE0 = 0x50001000
    MODE2 = 0x50001100
    PLAYER = 0x50004000
    vectors = []
    player = bytearray(32)
    struct.pack_into("<H", player, 0x1C, 4)

    def mk_mode(eye, target):
        m = bytearray(108)
        struct.pack_into("<I", m, 0x00, 0x00AFC4E8)
        struct.pack_into("<H", m, 0x20, 0xFFFF)
        struct.pack_into("<3f", m, 0x3C, *eye)
        struct.pack_into("<3f", m, 0x48, *target)
        return bytes(m)

    for has_player in [False, True]:
        cam = bytearray(CAMERA_SIZE)
        table = [0] * 13
        table[0] = MODE0
        table[2] = MODE2
        mem = [
            (CAMERA, bytes(cam)),
            (MODE0, mk_mode((2.0, 4.0, 6.0), (8.0, 10.0, 12.0))),
            (MODE2, mk_mode((0.0, 0.0, 0.0), (0.0, 0.0, 1.0))),
            (PLAYER, bytes(player)),
            (0x00A48A54, struct.pack("<I", CAMERA)),
            (0x00A489FC, struct.pack("<I", 0x4)),
            (0x00A489F4, struct.pack("<B", 2)),
            (0x00A48A00, struct.pack("<13I", *table)),
        ]
        _, _, captured = run(
            read,
            0x004D2FB4,
            200,
            [PLAYER if has_player else 0],
            memory=mem,
            capture=[(CAMERA, CAMERA_SIZE), (MODE0, 108), (MODE2, 108), (0x00A489FC, 4)],
        )
        vectors.append({
            "hasPlayer": has_player,
            "playerIndex": 4,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
            "mode0ClientIdAfter": struct.unpack_from("<H", captured[MODE0], 0x20)[0],
            "mode2ClientIdAfter": struct.unpack_from("<H", captured[MODE2], 0x20)[0],
            "controllerAttached": struct.unpack_from("<I", captured[CAMERA], 0x90)[0] == PLAYER,
            "cameraOutput": captured[CAMERA].hex(),
        })
    write("004D2FB4.json", vectors)


def camera_lock_target_vectors(read):
    """0x004D307C: attaches target with extra parameter to active mode."""
    MODE2 = 0x50001100
    PLAYER = 0x50004000
    vectors = []
    player = bytearray(32)
    struct.pack_into("<H", player, 0x1C, 6)
    for has_player in [False, True]:
        mode = bytearray(108)
        struct.pack_into("<I", mode, 0x00, 0x00AFC4E8)
        struct.pack_into("<H", mode, 0x20, 0xFFFF)
        table = [0] * 13
        table[2] = MODE2
        _, _, captured = run(
            read,
            0x004D307C,
            78,
            [PLAYER if has_player else 0, 42],
            memory=[
                (CAMERA, bytes(CAMERA_SIZE)),
                (MODE2, bytes(mode)),
                (PLAYER, bytes(player)),
                (0x00A48A54, struct.pack("<I", CAMERA)),
                (0x00A489FC, struct.pack("<I", 0)),
                (0x00A489F4, struct.pack("<B", 2)),
                (0x00A48A00, struct.pack("<13I", *table)),
            ],
            capture=[(CAMERA, CAMERA_SIZE), (MODE2, 108), (0x00A489FC, 4)],
        )
        vectors.append({
            "hasPlayer": has_player,
            "playerIndex": 6,
            "flagsAfter": struct.unpack("<I", captured[0x00A489FC])[0],
            "modeClientIdAfter": struct.unpack_from("<H", captured[MODE2], 0x20)[0],
            "controllerAttached": struct.unpack_from("<I", captured[CAMERA], 0x90)[0] == PLAYER,
        })
    write("004D307C.json", vectors)


def camera_shake_preset_vectors(read):
    """0x004D4288: sets preset shake amplitude and countdown."""
    vectors = []
    for preset in [0, 1, 2, 9]:
        _, _, captured = run(
            read,
            0x004D4288,
            132,
            [preset],
            memory=[
                (CAMERA, bytes(CAMERA_SIZE)),
                (0x00A48A54, struct.pack("<I", CAMERA)),
                (0x00A96980, struct.pack("<B", 0) + b"\x00" * 511),
            ],
            capture=[(CAMERA, CAMERA_SIZE)],
        )
        out = captured[CAMERA]
        vectors.append({
            "preset": preset,
            "countdown": struct.unpack_from("<I", out, 0x1C0)[0],
            "amplitude": float_bits(struct.unpack_from("<f", out, 0x1C4)[0]),
        })
    write("004D4288.json", vectors)


def camera_shake_custom_vectors(read):
    """0x004D430C: sets custom shake amplitude and countdown."""
    vectors = []
    for amp, dur in [(0.125, 15), (0.5, 45), (0.0, 0)]:
        _, _, captured = run(
            read,
            0x004D430C,
            45,
            [float_bits(amp), dur],
            memory=[
                (CAMERA, bytes(CAMERA_SIZE)),
                (0x00A48A54, struct.pack("<I", CAMERA)),
                (0x00A96980, struct.pack("<B", 0) + b"\x00" * 511),
            ],
            capture=[(CAMERA, CAMERA_SIZE)],
        )
        out = captured[CAMERA]
        vectors.append({
            "amplitudeInput": float_bits(amp),
            "durationInput": dur,
            "countdown": struct.unpack_from("<I", out, 0x1C0)[0],
            "amplitudeOutput": float_bits(struct.unpack_from("<f", out, 0x1C4)[0]),
        })
    write("004D430C.json", vectors)


def camera_override_mode_vectors(read):
    """0x004D59A0: copies scripted override request parameters into mode 9."""
    MODE = 0x50001000
    vectors = []
    for fov_deg, smooth, eye, target in [
        (45, 0.25, (1.0, 2.0, 3.0), (4.0, 5.0, 6.0)),
        (60, 0.75, (-10.5, 20.25, 30.5), (0.5, 1.5, -2.5)),
        (90, 1.0, (100.0, 50.0, -25.0), (10.0, 2.0, 3.0)),
    ]:
        cam = bytearray(CAMERA_SIZE)
        struct.pack_into("<f", cam, 0x30, smooth)
        struct.pack_into("<i", cam, 0x34, fov_deg)
        struct.pack_into("<3f", cam, 0x3C, *eye)
        struct.pack_into("<3f", cam, 0x48, *target)
        mode = bytearray(108)
        struct.pack_into("<I", mode, 0x00, 0x00AFC7E8)
        _, _, captured = run(
            read,
            0x004D59A0,
            113,
            [0],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[(CAMERA, bytes(cam)), (MODE, bytes(mode)), (0x00A48A54, struct.pack("<I", CAMERA))],
            capture=[(MODE, 108)],
        )
        out = captured[MODE]
        vectors.append({
            "fovDegrees": fov_deg,
            "smoothing": float_bits(smooth),
            "eyeInput": [float_bits(v) for v in eye],
            "targetInput": [float_bits(v) for v in target],
            "eyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
            "targetOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
            "fovOutput": struct.unpack_from("<i", out, 0x54)[0],
            "eyeSmoothingOutput": float_bits(struct.unpack_from("<f", out, 0x58)[0]),
        })
    write("004D59A0.json", vectors)


def camera_target_override_mode_vectors(read):
    """0x004D6E30: aims mode 10 at local player 0 with height offset 19.8 while using override eye."""
    MODE = 0x50001000
    PLAYER = 0x50004000
    vectors = []
    for has_player, ppos, smooth, eye in [
        (True, (10.0, 5.0, 20.0), 0.4, (1.0, 2.0, 3.0)),
        (True, (-15.5, 0.25, 42.75), 0.125, (-5.0, 30.0, 10.0)),
        (False, (0.0, 0.0, 0.0), 0.5, (1.0, 2.0, 3.0)),
    ]:
        cam = bytearray(CAMERA_SIZE)
        struct.pack_into("<f", cam, 0x30, smooth)
        struct.pack_into("<3f", cam, 0x3C, *eye)
        mode = bytearray(108)
        struct.pack_into("<I", mode, 0x00, 0x00AFC970)
        struct.pack_into("<3f", mode, 0x48, 0.0, 0.0, 1.0)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        slots = [PLAYER if has_player else 0] + [0] * 11
        _, _, captured = run(
            read,
            0x004D6E30,
            86,
            [0],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (CAMERA, bytes(cam)),
                (MODE, bytes(mode)),
                (PLAYER, bytes(player)),
                (0x00A48A54, struct.pack("<I", CAMERA)),
                (0x00A94254, struct.pack("<12I", *slots)),
            ],
            capture=[(MODE, 108)],
        )
        out = captured[MODE]
        vectors.append({
            "hasPlayer": has_player,
            "playerPosition": [float_bits(v) for v in ppos],
            "smoothing": float_bits(smooth),
            "eyeInput": [float_bits(v) for v in eye],
            "eyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
            "targetOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
            "eyeSmoothingOutput": float_bits(struct.unpack_from("<f", out, 0x58)[0]),
        })
    write("004D6E30.json", vectors)


def camera_orbit_mode_vectors(read):
    """0x004D61F8: spherical orbit update for mode 4."""
    MODE = 0x50001000
    vectors = []
    for buttons, dyaw, dpitch, dist, yaw, pitch, target in [
        (0x00, 0, 0, 10.0, 0, 0, (0.0, 0.0, 0.0)),
        (0x20, 100, -50, 10.0, 0x2000, 0x1000, (5.0, 10.0, -3.0)),
        (0x80, -250, 120, 12.0, 0x4000, -0x800, (1.5, 2.5, 3.5)),
        (0x80, 0, 0, 10.5, 0, 0, (0.0, 0.0, 0.0)),
        (0x20, 0, 0, 299.0, 0x8000, 0x4000, (-2.0, 4.0, -6.0)),
    ]:
        mode = bytearray(112)
        struct.pack_into("<I", mode, 0x00, 0x00AFC880)
        struct.pack_into("<i", mode, 0x2C, pitch)
        struct.pack_into("<i", mode, 0x30, yaw)
        struct.pack_into("<3f", mode, 0x48, *target)
        struct.pack_into("<f", mode, 0x6C, dist)
        _, _, captured = run(
            read,
            0x004D61F8,
            193,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (0x00AAE7AC, struct.pack("<I", buttons)),
                (0x00AAE7C0, struct.pack("<2h", dyaw, dpitch)),
            ],
            capture=[(MODE, 112)],
        )
        out = captured[MODE]
        vectors.append({
            "zoomOut": (buttons & 0x20) != 0,
            "zoomIn": (buttons & 0x80) != 0,
            "deltaYaw": dyaw,
            "deltaPitch": dpitch,
            "distanceInput": float_bits(dist),
            "yawInput": yaw,
            "pitchInput": pitch,
            "target": [float_bits(v) for v in target],
            "distanceOutput": float_bits(struct.unpack_from("<f", out, 0x6C)[0]),
            "yawOutput": struct.unpack_from("<i", out, 0x30)[0],
            "pitchOutput": struct.unpack_from("<i", out, 0x2C)[0],
            "eyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
        })
    write("004D61F8.json", vectors)


def camera_focus_look_mode_vectors(read):
    """0x004D160C: updates mode 11 eye behind target player looking toward focus position."""
    MODE = 0x50001000
    PLAYER = 0x50004000
    FOCUS = 0x50004100
    vectors = []
    for has_player, has_focus, ppos, focus in [
        (True, True, (10.0, 2.0, 10.0), (10.0, 5.0, 40.0)),
        (True, True, (-5.0, 1.5, 25.0), (15.0, 8.0, 5.0)),
        (True, True, (3.0, 4.0, 5.0), (3.0, 10.0, 5.0)),
        (True, False, (3.0, 4.0, 5.0), (0.0, 0.0, 0.0)),
        (False, True, (0.0, 0.0, 0.0), (1.0, 2.0, 3.0)),
    ]:
        mode = bytearray(108)
        struct.pack_into("<I", mode, 0x00, 0x00AFC370)
        struct.pack_into("<3f", mode, 0x48, 0.0, 0.0, 1.0)
        if has_player:
            struct.pack_into("<I", mode, 0x1C, PLAYER)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        _, _, captured = run(
            read,
            0x004D160C,
            161,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (PLAYER, bytes(player)),
                (FOCUS, struct.pack("<3f", *focus)),
                (0x00A447C4, struct.pack("<I", FOCUS if has_focus else 0)),
            ],
            capture=[(MODE, 108)],
        )
        out = captured[MODE]
        vectors.append({
            "hasPlayer": has_player,
            "hasFocus": has_focus,
            "playerPosition": [float_bits(v) for v in ppos],
            "focusPosition": [float_bits(v) for v in focus],
            "eyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
            "targetOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
            "eyeSmoothingOutput": float_bits(struct.unpack_from("<f", out, 0x58)[0]),
        })
    write("004D160C.json", vectors)


def camera_pad_center_vectors(read):
    """0x004D1C50: centers mode 7 target above local player 0 by 10 units."""
    MODE = 0x50001000
    PLAYER = 0x50004000
    vectors = []
    for has_player, ppos in [
        (True, (12.5, -3.25, 48.0)),
        (False, (0.0, 0.0, 0.0)),
    ]:
        mode = bytearray(116)
        struct.pack_into("<I", mode, 0x00, 0x00AFC498)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        slots = [PLAYER if has_player else 0] + [0] * 11
        _, _, captured = run(
            read,
            0x004D1C50,
            43,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (PLAYER, bytes(player)),
                (0x00A94254, struct.pack("<12I", *slots)),
            ],
            capture=[(MODE, 116)],
        )
        out = captured[MODE]
        vectors.append({
            "hasPlayer": has_player,
            "playerPosition": [float_bits(v) for v in ppos],
            "targetOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
        })
    write("004D1C50.json", vectors)


def camera_pad_orbit_vectors(read):
    """0x004D1C7C: steps mode 7 spherical pad orbit around target."""
    MODE = 0x50001000
    PAD = 0x50004200
    vectors = []
    for buttons, dyaw, dpitch, dist, yaw, pitch, target in [
        (0x00, 100, -50, 25.0, 0x1000, 0x400, (1.0, 2.0, 3.0)),
        (0x02, 200, -80, 25.0, 0x1000, 0x400, (1.0, 2.0, 3.0)),
        (0x22, 0, 0, 999.0, 0x4000, -0x200, (0.0, 10.0, 0.0)),
        (0x82, 0, 0, 16.0, -0x2000, 0x600, (-5.0, 0.0, 5.0)),
    ]:
        mode = bytearray(116)
        struct.pack_into("<I", mode, 0x00, 0x00AFC498)
        struct.pack_into("<i", mode, 0x2C, pitch)
        struct.pack_into("<i", mode, 0x30, yaw)
        struct.pack_into("<3f", mode, 0x48, *target)
        struct.pack_into("<I", mode, 0x6C, PAD)
        struct.pack_into("<f", mode, 0x70, dist)
        pad = bytearray(80)
        struct.pack_into("<I", pad, 0x00, buttons)
        struct.pack_into("<2h", pad, 0x14, dyaw, dpitch)
        _, _, captured = run(
            read,
            0x004D1C7C,
            203,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[(MODE, bytes(mode)), (PAD, bytes(pad))],
            capture=[(MODE, 116)],
        )
        out = captured[MODE]
        vectors.append({
            "buttons": buttons,
            "deltaYaw": dyaw,
            "deltaPitch": dpitch,
            "distanceInput": float_bits(dist),
            "yawInput": yaw,
            "pitchInput": pitch,
            "target": [float_bits(v) for v in target],
            "distanceOutput": float_bits(struct.unpack_from("<f", out, 0x70)[0]),
            "yawOutput": struct.unpack_from("<i", out, 0x30)[0],
            "pitchOutput": struct.unpack_from("<i", out, 0x2C)[0],
            "eyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
        })
    write("004D1C7C.json", vectors)


def camera_pad_snap_behind_vectors(read):
    """0x004D1E50: aligns mode 7 eye behind local player 0 using transform stack rotation."""
    MODE = 0x50001000
    PLAYER = 0x50004000
    STACK = 0x50004400
    vectors = []
    for has_player, heading, dist, target in [
        (True, 0, 25.0, (1.0, 12.0, 3.0)),
        (True, 0x4000, 25.0, (10.0, 5.0, -8.0)),
        (True, 0xB300, 40.0, (-4.0, 0.0, 7.0)),
        (False, 0, 25.0, (1.0, 2.0, 3.0)),
    ]:
        mode = bytearray(116)
        struct.pack_into("<I", mode, 0x00, 0x00AFC498)
        struct.pack_into("<3f", mode, 0x48, *target)
        struct.pack_into("<f", mode, 0x70, dist)
        player = bytearray(128)
        struct.pack_into("<i", player, 0x60, heading)
        slots = [PLAYER if has_player else 0] + [0] * 11
        mem = [
            (MODE, bytes(mode)),
            (PLAYER, bytes(player)),
            (STACK, b"\x00" * 256),
            (0x00A94254, struct.pack("<12I", *slots)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
        ]
        _, _, captured = run(
            read,
            0x004D1E50,
            127,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=mem,
            capture=[(MODE, 116)],
        )
        out = captured[MODE]
        vectors.append({
            "hasPlayer": has_player,
            "heading": heading,
            "distance": float_bits(dist),
            "target": [float_bits(v) for v in target],
            "yawOutput": struct.unpack_from("<i", out, 0x30)[0],
            "eyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
        })
    write("004D1E50.json", vectors)


def matrix_rotate_z_vectors(read):
    """0x00830C04: applies a fixed-point Z rotation to a 4x4 matrix."""
    MATRIX = 0x50001000
    vectors = []
    rng = random.Random(0x830C04)
    base_matrices = [
        [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1],
        [float(i + 1) for i in range(16)],
    ]
    for _ in range(4):
        base_matrices.append([round(rng.uniform(-10.0, 10.0), 3) for _ in range(16)])
    angles = [0, 0x1000, 0x4000, 0x8000, 0xC000, -0x2345]
    for mat in base_matrices:
        for angle in angles:
            if len(vectors) >= 15:
                break
            raw = struct.pack("<16f", *mat)
            _, _, captured = run(
                read,
                0x00830C04,
                0,
                [],
                registers={"ecx": MATRIX, "edx": angle & 0xFFFFFFFF, "fpcw": 0x027F},
                memory=[(MATRIX, raw)],
                capture=[(MATRIX, 64)],
            )
            out = struct.unpack("<16f", captured[MATRIX])
            vectors.append({
                "matrix": [float_bits(v) for v in mat],
                "angle": angle & 0xFFFFFFFF,
                "result": [float_bits(v) for v in out],
            })
    write("00830C04.json", vectors)


def camera_step_angle_vectors(read):
    """0x004D6370: steps an integer yaw angle by 127 * speed unless inside threshold."""
    vectors = []
    for current, target, speed in [
        (0, 0x4000, 5),
        (0, 200, 2),
        (0x1000, 0x1080, 1),
        (0xFFFF, 0x0100, 1),
        (0x8000, 0x7E00, 2),
        (0x4000, 0x3FFF, 1),
        (-0x1000, 0x2000, 5),
        (0x1000, 0x1000 + 364 * 127, 364),
    ]:
        res, _, _ = run(read, 0x004D6370, 0, [current & 0xFFFFFFFF, target & 0xFFFFFFFF, speed])
        vectors.append({
            "current": current,
            "target": target,
            "speed": speed,
            "result": ctypes.c_int32(res).value,
        })
    write("004D6370.json", vectors)


def camera_step_scalar_vectors(read):
    """0x004D6540: moves current scalar toward target by at most max_delta."""
    vectors = []
    for current, target, max_delta in [
        (0.0, 10.0, 2.5),
        (10.0, 0.0, 2.5),
        (5.0, 5.0, 1.0),
        (5.0, 5.5, 1.0),
        (5.5, 5.0, 1.0),
        (-3.0, 0.0, 0.5),
        (0.0, -3.0, 0.672),
    ]:
        SRC = 0x50001000
        DST = 0x50001004
        OUT = 0x50001008
        m, e = math.frexp(max_delta)
        mant = round(m * (1 << 64))
        ext = mant.to_bytes(8, "little") + (16382 + e).to_bytes(2, "little")
        _, _, captured = run(
            read,
            0x004D6540,
            0,
            [],
            registers={"eax": SRC, "edx": DST, "ecx": OUT, "st0": ext, "fpcw": 0x027F},
            memory=[
                (SRC, struct.pack("<f", current)),
                (DST, struct.pack("<f", target)),
                (OUT, struct.pack("<f", 0.0)),
            ],
            capture=[(OUT, 4)],
        )
        out = struct.unpack("<f", captured[OUT])[0]
        vectors.append({
            "current": float_bits(current),
            "target": float_bits(target),
            "maxDelta": float_bits(max_delta),
            "result": float_bits(out),
        })
    write("004D6540.json", vectors)


def camera_smooth_scalar_vectors(read):
    """0x004D64D8: smoothly approaches target scalar and reports completion."""
    SRC = 0x50001000
    DST = 0x50001004
    vectors = []
    for current, target, rate in [
        (0.0, -3.0, 1.4),
        (-2.5, -3.0, 1.4),
        (-3.0, 0.0, 1.4),
        (10.0, 10.0, 1.4),
        (1.0, 2.0, 6.25),
        (-1.0, 1.0, 0.5),
    ]:
        res, _, captured = run(
            read,
            0x004D64D8,
            0,
            [SRC, DST, u32_from_float(rate)],
            registers={"fpcw": 0x027F},
            memory=[(SRC, struct.pack("<f", current)), (DST, struct.pack("<f", target))],
            capture=[(SRC, 4)],
        )
        out = struct.unpack("<f", captured[SRC])[0]
        vectors.append({
            "currentInput": float_bits(current),
            "target": float_bits(target),
            "rate": float_bits(rate),
            "reached": res != 0,
            "currentOutput": float_bits(out),
        })
    write("004D64D8.json", vectors)


def u32_from_float(value):
    return struct.unpack("<I", struct.pack("<f", value))[0]


def camera_set_follow_preset_vectors(read):
    """0x004D83CC: clamps follow preset index to 0..4 and stores it in 0x009ACEDC."""
    vectors = []
    for index in [-5, -1, 0, 1, 2, 4, 5, 99]:
        res, _, captured = run(
            read,
            0x004D83CC,
            0,
            [],
            registers={"eax": index & 0xFFFFFFFF},
            capture=[(0x009ACEDC, 4)],
        )
        vectors.append({
            "input": index,
            "result": ctypes.c_int32(res).value,
            "stored": struct.unpack("<i", captured[0x009ACEDC])[0],
        })
    write("004D83CC.json", vectors)


def camera_follow_relative_offsets_vectors(read):
    """0x004D7614: sets follow target/eye with relative offset and optional collision hit."""
    MODE = 0x50001000
    PLAYER = 0x50004000
    OFFSET = 0x50004400
    vectors = []
    for has_player, preset_idx, ppos, offset, with_hit in [
        (True, 0, (10.0, 2.0, -5.0), (0.0, 10.0, 20.0), False),
        (True, 1, (0.0, 0.0, 0.0), (5.0, 20.0, 40.0), False),
        (True, 2, (0.0, 0.0, 0.0), (0.0, 0.0, 40.0), True),
        (False, 1, (1.0, 2.0, 3.0), (0.0, 10.0, 20.0), False),
    ]:
        mode = bytearray(272)
        struct.pack_into("<I", mode, 0x00, 0x00AFCA90)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        mem = [
            (MODE, bytes(mode)),
            (PLAYER, bytes(player)),
            (OFFSET, struct.pack("<3f", *offset)),
            (0x009ACEDC, struct.pack("<i", preset_idx)),
        ] + _collision_memory(with_hit, (-100.0, -100.0, 15.0), (0.0, 100.0, 15.0), (100.0, -100.0, 15.0), (0.0, 0.0, -1.0))
        _, _, captured = run(
            read,
            0x004D7614,
            0,
            [PLAYER if has_player else 0, OFFSET],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=mem,
            capture=[(MODE, 272)],
        )
        out = captured[MODE]
        vectors.append({
            "hasPlayer": has_player,
            "presetIndex": preset_idx,
            "playerPosition": [float_bits(v) for v in ppos],
            "offset": [float_bits(v) for v in offset],
            "withHit": with_hit,
            "eye": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
            "target": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
        })
    write("004D7614.json", vectors)


def camera_follow_attach_target_vectors(read):
    """0x004D74D8: computes initial behind-target follow eye/target and steps away from wall hits."""
    MODE = 0x50001000
    PLAYER = 0x50004000
    STACK = 0x50004400
    vectors = []
    for has_player, preset_idx, ppos, heading, with_hit in [
        (True, 0, (10.0, 2.0, -5.0), 0, False),
        (True, 1, (-4.0, 5.0, 8.0), 0x4000, False),
        (True, 1, (0.0, 0.0, 0.0), 0, True),
        (False, 1, (0.0, 0.0, 0.0), 0, False),
    ]:
        mode = bytearray(272)
        struct.pack_into("<I", mode, 0x00, 0x00AFCA90)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        struct.pack_into("<i", player, 0x60, heading)
        mem = [
            (MODE, bytes(mode)),
            (PLAYER, bytes(player)),
            (STACK, b"\x00" * 256),
            (0x009ACEDC, struct.pack("<i", preset_idx)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
        ] + _collision_memory(with_hit, (-100.0, -100.0, -20.0), (100.0, -100.0, -20.0), (0.0, 100.0, -20.0), (0.0, 0.0, 1.0))
        _, _, captured = run(
            read,
            0x004D74D8,
            0,
            [PLAYER if has_player else 0],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=mem,
            capture=[(MODE, 272)],
        )
        out = captured[MODE]
        vectors.append({
            "hasPlayer": has_player,
            "presetIndex": preset_idx,
            "playerPosition": [float_bits(v) for v in ppos],
            "heading": heading,
            "withHit": with_hit,
            "yaw": struct.unpack_from("<i", out, 0x30)[0],
            "eye": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
            "target": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
        })
    write("004D74D8.json", vectors)


def camera_follow_cutscene_view_vectors(read):
    """0x004D7998: applies scripted cutscene fixed or player-tracking view."""
    MODE = 0x50001000
    PLAYER = 0x50002000
    vectors = []
    for flags, eye, target, cid, ppos in [
        (0, (1.0, 2.0, 3.0), (4.0, 5.0, 6.0), 0, (0.0, 0.0, 0.0)),
        (1, (10.0, 20.0, 30.0), (-5.0, 6.0, 7.0), 0, (0.0, 0.0, 0.0)),
        (2, (10.0, 20.0, 30.0), (-5.0, 6.0, 7.0), 1, (100.0, 5.0, -25.0)),
        (2, (10.0, 20.0, 30.0), (-5.0, 6.0, 7.0), 7, (0.0, 0.0, 0.0)),
    ]:
        mode = bytearray(272)
        struct.pack_into("<I", mode, 0x38, 5)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        slots = [0] * 12
        if cid < 4:
            slots[cid] = PLAYER
        mem = [
            (MODE, bytes(mode)),
            (PLAYER, bytes(player)),
            (0x00A94254, struct.pack("<12I", *slots)),
            (0x00A48B74, bytes([flags])),
            (0x00A48B68, struct.pack("<3f", *eye)),
            (0x00A48B5C, struct.pack("<3f", *target)),
            (0x009ACED8, struct.pack("<h", cid)),
        ]
        res, _, captured = run(read, 0x004D7998, 0, [], registers={"ecx": MODE, "fpcw": 0x027F}, memory=mem, capture=[(MODE, 272)])
        out = captured[MODE]
        vectors.append({
            "flags": flags,
            "cutsceneEye": [float_bits(v) for v in eye],
            "cutsceneTarget": [float_bits(v) for v in target],
            "clientId": cid,
            "playerPosition": [float_bits(v) for v in ppos],
            "applied": res != 0,
            "modeFlags": struct.unpack_from("<I", out, 0x38)[0],
            "eye": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
            "target": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
        })
    write("004D7998.json", vectors)


def camera_follow_eye_from_yaw_vectors(read):
    """0x004D7CE4: places mode eye by rotating PresetEyeOffset by YawAngle around entity."""
    MODE = 0x50001000
    PLAYER = 0x50002000
    STACK = 0x50003000
    vectors = []
    for yaw, offset, ppos in [
        (0, (0.0, 25.43, 45.42), (10.0, 2.0, -5.0)),
        (0x4000, (0.0, 18.0, 25.0), (0.0, 5.0, 10.0)),
        (0xA123, (-5.0, 26.9, 53.6), (-12.5, 3.5, 7.25)),
    ]:
        mode = bytearray(272)
        struct.pack_into("<I", mode, 0x1C, PLAYER)
        struct.pack_into("<i", mode, 0x30, yaw)
        struct.pack_into("<3f", mode, 0xDC, *offset)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        _, _, captured = run(
            read,
            0x004D7CE4,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (PLAYER, bytes(player)),
                (STACK, b"\x00" * 256),
                (0x00AF0328, struct.pack("<I", STACK)),
                (0x00AF0380, struct.pack("<I", 128)),
                (0x00AF0384, struct.pack("<I", 0)),
            ],
            capture=[(MODE, 272)],
        )
        out = captured[MODE]
        vectors.append({
            "yaw": yaw,
            "eyeOffset": [float_bits(v) for v in offset],
            "playerPosition": [float_bits(v) for v in ppos],
            "eye": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
        })
    write("004D7CE4.json", vectors)


def camera_follow_target_vertical_aim_vectors(read):
    """0x004D7D40: computes velocity-led look target with combat aim height smoothing."""
    MODE = 0x50001000
    PLAYER = 0x50002000
    STACK = 0x50003000
    vectors = []
    for ppos, prevpos, heading, offset, first_person, aim_height in [
        ((10.0, 2.0, -5.0), (10.0, 2.0, -5.0), 0, (0.0, 19.8, -5.0), 0, 0.0),
        ((10.5, 2.0, -4.0), (10.0, 2.0, -4.5), 0x4000, (0.0, 16.4, -5.0), 1, 0.0),
        ((-5.0, 1.0, 2.0), (-5.2, 1.0, 1.8), 0xB000, (0.0, 19.8, -5.0), 0, -2.5),
    ]:
        mode = bytearray(272)
        struct.pack_into("<I", mode, 0x1C, PLAYER)
        struct.pack_into("<3f", mode, 0xE8, *offset)
        struct.pack_into("<I", mode, 0x100, first_person)
        struct.pack_into("<f", mode, 0x108, aim_height)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        struct.pack_into("<3f", player, 0x44, *prevpos)
        struct.pack_into("<i", player, 0x60, heading)
        _, _, captured = run(
            read,
            0x004D7D40,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (PLAYER, bytes(player)),
                (STACK, b"\x00" * 256),
                (0x00AF0328, struct.pack("<I", STACK)),
                (0x00AF0380, struct.pack("<I", 128)),
                (0x00AF0384, struct.pack("<I", 0)),
                (0x00AAFC9C, struct.pack("<i", 0)),
            ],
            capture=[(MODE, 272)],
        )
        out = captured[MODE]
        vectors.append({
            "playerPosition": [float_bits(v) for v in ppos],
            "previousPosition": [float_bits(v) for v in prevpos],
            "heading": heading,
            "targetOffset": [float_bits(v) for v in offset],
            "firstPerson": first_person,
            "aimHeightInput": float_bits(aim_height),
            "target": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
            "aimHeightOutput": float_bits(struct.unpack_from("<f", out, 0x108)[0]),
        })
    write("004D7D40.json", vectors)


def camera_follow_look_ahead_vectors(read):
    """0x004D235C: sweeps look-ahead probe segment for obstructions between eye and target."""
    CTRL = 0x50000000
    MODE = 0x50001000
    PLAYER = 0x50004000
    STACK = 0x50004400
    vectors = []
    for ppos, prevpos, heading, ceye, ctgt, cyaw, with_hit in [
        ((0.0, 0.0, 0.0), (0.0, 0.0, 2.0), 0, (0.0, 25.0, 45.0), (0.0, 20.0, -5.0), 0, False),
        ((0.0, 0.0, 0.0), (0.0, 0.0, -2.0), 0, (0.0, 20.0, 45.0), (0.0, 20.0, -5.0), 0, True),
        ((0.0, 0.0, 0.0), (0.5, 0.0, 0.0), 0x4000, (0.0, 20.0, 45.0), (0.0, 20.0, -5.0), 0, True),
    ]:
        ctrl = bytearray(468)
        struct.pack_into("<3f", ctrl, 0x178, *ceye)
        struct.pack_into("<3f", ctrl, 0x184, *ctgt)
        struct.pack_into("<i", ctrl, 0x194, cyaw)
        mode = bytearray(272)
        struct.pack_into("<I", mode, 0x1C, PLAYER)
        struct.pack_into("<i", mode, 0x28, 10)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        struct.pack_into("<3f", player, 0x44, *prevpos)
        struct.pack_into("<i", player, 0x60, heading)
        mem = [
            (CTRL, bytes(ctrl)),
            (MODE, bytes(mode)),
            (PLAYER, bytes(player)),
            (STACK, b"\x00" * 256),
            (0x00A48A54, struct.pack("<I", CTRL)),
            (0x00A48A38, struct.pack("<h", 2)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
        ] + _collision_memory(with_hit, (-100.0, -100.0, 20.0), (100.0, -100.0, 20.0), (0.0, 100.0, 20.0), (0.0, 0.0, 1.0))
        res, _, captured = run(read, 0x004D235C, 0, [], registers={"ecx": MODE, "fpcw": 0x027F}, memory=mem, capture=[(MODE, 272)])
        out = captured[MODE]
        vectors.append({
            "playerPosition": [float_bits(v) for v in ppos],
            "previousPosition": [float_bits(v) for v in prevpos],
            "heading": heading,
            "controllerEye": [float_bits(v) for v in ceye],
            "controllerTarget": [float_bits(v) for v in ctgt],
            "controllerYaw": cyaw,
            "withHit": with_hit,
            "hit": res != 0,
            "stepState": struct.unpack_from("<i", out, 0x28)[0],
            "collisionPoint": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x60)],
        })
    write("004D235C.json", vectors)


def camera_follow_lock_target_vectors(read):
    """0x004D88E8: sets smoothing and collision/distance flags and resets follow presets."""
    CTRL = 0x50000000
    MODE = 0x50001000
    PLAYER = 0x50004000
    STACK = 0x50004400
    vectors = []
    for op_mode, preset_idx, ppos, prevpos, heading, ceye, ctgt in [
        (0, 1, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0), 0x1000, (0.0, 10.0, 10.0), (0.0, 10.0, 0.0)),
        (2, 3, (5.0, 1.0, -2.0), (5.0, 1.0, -2.0), 0x4000, (0.0, 30.0, 40.0), (0.0, 10.0, 0.0)),
    ]:
        ctrl = bytearray(468)
        struct.pack_into("<3f", ctrl, 0x178, *ceye)
        struct.pack_into("<3f", ctrl, 0x184, *ctgt)
        mode = bytearray(272)
        struct.pack_into("<I", mode, 0x00, 0x00AFCA90)
        struct.pack_into("<I", mode, 0x1C, PLAYER)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        struct.pack_into("<3f", player, 0x44, *prevpos)
        struct.pack_into("<i", player, 0x60, heading)
        mem = [
            (CTRL, bytes(ctrl)),
            (MODE, bytes(mode)),
            (PLAYER, bytes(player)),
            (STACK, b"\x00" * 256),
            (0x00A48A54, struct.pack("<I", CTRL)),
            (0x00A48A3C, struct.pack("<i", op_mode)),
            (0x009ACEDC, struct.pack("<i", preset_idx)),
            (0x00A48A38, struct.pack("<h", 2)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
            (0x00AAFC9C, struct.pack("<i", op_mode)),
            (0x009FF3D4, b"\x00"),
        ] + _collision_memory(False, (-100.0, -100.0, 0.0), (100.0, -100.0, 0.0), (0.0, 100.0, 0.0), (0.0, 0.0, 1.0))
        _, _, captured = run(read, 0x004D88E8, 0, [], registers={"ecx": MODE, "fpcw": 0x027F}, memory=mem, capture=[(MODE, 272)])
        out = captured[MODE]
        vectors.append({
            "operationMode": op_mode,
            "presetIndex": preset_idx,
            "playerPosition": [float_bits(v) for v in ppos],
            "heading": heading,
            "controllerEye": [float_bits(v) for v in ceye],
            "controllerTarget": [float_bits(v) for v in ctgt],
            "flags": struct.unpack_from("<I", out, 0x38)[0],
            "eyeSmoothing": float_bits(struct.unpack_from("<f", out, 0x58)[0]),
            "behaviorFlags": struct.unpack_from("<I", out, 0xFC)[0],
            "desiredYaw": struct.unpack_from("<i", out, 0x10C)[0],
            "presetEyeOffset": [float_bits(v) for v in struct.unpack_from("<3f", out, 0xDC)],
            "presetTargetOffset": [float_bits(v) for v in struct.unpack_from("<3f", out, 0xE8)],
        })
    write("004D88E8.json", vectors)


def camera_close_follow_lock_target_vectors(read):
    """0x004D1B00: initializes close-follow mode smoothing and fixed close offsets."""
    CTRL = 0x50000000
    MODE = 0x50001000
    PLAYER = 0x50004000
    STACK = 0x50004400
    vectors = []
    for ctgt, mtgt, ppos in [
        ((0.0, 20.0, 0.0), (0.0, 20.0, 0.0), (0.0, 0.0, 0.0)),
        ((30.0, 25.0, -40.0), (10.0, 5.0, 10.0), (1.0, 2.0, 3.0)),
    ]:
        ctrl = bytearray(468)
        struct.pack_into("<3f", ctrl, 0x184, *ctgt)
        mode = bytearray(304)
        struct.pack_into("<I", mode, 0x00, 0x00AFC3E8)
        struct.pack_into("<I", mode, 0x1C, PLAYER)
        struct.pack_into("<3f", mode, 0x48, *mtgt)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        struct.pack_into("<3f", player, 0x44, *ppos)
        mem = [
            (CTRL, bytes(ctrl)),
            (MODE, bytes(mode)),
            (PLAYER, bytes(player)),
            (STACK, b"\x00" * 256),
            (0x00A48A54, struct.pack("<I", CTRL)),
            (0x00A48A38, struct.pack("<h", 2)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
        ] + _collision_memory(False, (-100.0, -100.0, 0.0), (100.0, -100.0, 0.0), (0.0, 100.0, 0.0), (0.0, 0.0, 1.0))
        _, _, captured = run(read, 0x004D1B00, 0, [], registers={"ecx": MODE, "fpcw": 0x027F}, memory=mem, capture=[(MODE, 304)])
        out = captured[MODE]
        vectors.append({
            "controllerTarget": [float_bits(v) for v in ctgt],
            "modeTarget": [float_bits(v) for v in mtgt],
            "playerPosition": [float_bits(v) for v in ppos],
            "flags": struct.unpack_from("<I", out, 0x38)[0],
            "eyeSmoothing": float_bits(struct.unpack_from("<f", out, 0x58)[0]),
            "targetSmoothing": float_bits(struct.unpack_from("<f", out, 0x5C)[0]),
            "presetEyeOffset": [float_bits(v) for v in struct.unpack_from("<3f", out, 0xDC)],
            "presetTargetOffset": [float_bits(v) for v in struct.unpack_from("<3f", out, 0xE8)],
        })
    write("004D1B00.json", vectors)


def camera_close_follow_focus_vectors(read):
    """0x004D1870: positions close-follow camera to frame a world focus point."""
    MODE = 0x50001000
    PLAYER = 0x50002000
    FOCUS = 0x50002400
    vectors = []
    for focus_state, ppos, focus, locked_tgt, locked_eye in [
        (0, (0.0, 2.0, 0.0), (120.0, 10.0, 0.0), (0.0, 0.0, 0.0), (0.0, 0.0, 0.0)),
        (0, (0.0, 0.0, 0.0), (30.0, 75.0, 40.0), (0.0, 0.0, 0.0), (0.0, 0.0, 0.0)),
        (1, (10.0, 5.0, -5.0), (20.0, 10.0, 0.0), (5.0, 4.0, 3.0), (-15.0, 15.0, -10.0)),
        (1, (0.0, 0.0, 0.0), (200.0, 0.0, 0.0), (5.0, 4.0, 3.0), (-15.0, 15.0, -10.0)),
    ]:
        mode = bytearray(304)
        struct.pack_into("<I", mode, 0x00, 0x00AFC3E8)
        struct.pack_into("<I", mode, 0x1C, PLAYER)
        struct.pack_into("<i", mode, 0x114, focus_state)
        struct.pack_into("<3f", mode, 0x118, *locked_tgt)
        struct.pack_into("<3f", mode, 0x124, *locked_eye)
        player = bytearray(128)
        struct.pack_into("<3f", player, 0x38, *ppos)
        _, _, captured = run(
            read,
            0x004D1870,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (PLAYER, bytes(player)),
                (FOCUS, struct.pack("<3f", *focus)),
                (0x00A447C4, struct.pack("<I", FOCUS)),
            ],
            capture=[(MODE, 304)],
        )
        out = captured[MODE]
        vectors.append({
            "focusStateInput": focus_state,
            "playerPosition": [float_bits(v) for v in ppos],
            "focusPosition": [float_bits(v) for v in focus],
            "lockedTargetInput": [float_bits(v) for v in locked_tgt],
            "lockedEyeInput": [float_bits(v) for v in locked_eye],
            "focusStateOutput": struct.unpack_from("<i", out, 0x114)[0],
            "eyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
            "targetOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x48)],
            "lockedTargetOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x118)],
            "lockedEyeOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x124)],
        })
    write("004D1870.json", vectors)


def camera_cutscene_post_update_vectors(read):
    """0x004D6BC0: builds camera look-at transform with optional view roll."""
    CTRL = 0x50000000
    MODE = 0x50001000
    STACK = 0x50004400
    DEV = 0x50006100
    VTBL = 0x50006200
    STUB = 0x50006000
    d3dx_x87 = read(0x00A34070, 0x39 * 4)
    vtbl = bytearray(256)
    struct.pack_into("<I", vtbl, 148, STUB)
    vectors = []
    for meye, mtgt, roll, ceye, ctgt in [
        ((0.0, 20.0, 40.0), (0.0, 10.0, 0.0), 0, (0.0, 20.0, 40.0), (0.0, 10.0, 0.0)),
        ((10.0, 20.0, 30.0), (-5.0, 5.0, 0.0), 0x2000, (10.0, 20.0, 30.0), (-5.0, 5.0, 0.0)),
        ((-20.0, 5.0, -10.0), (15.0, 15.0, 25.0), -0x1800, (-20.0, 5.0, -10.0), (15.0, 15.0, 25.0)),
    ]:
        ctrl = bytearray(468)
        struct.pack_into("<3f", ctrl, 0x178, *ceye)
        struct.pack_into("<3f", ctrl, 0x184, *ctgt)
        mode = bytearray(168)
        struct.pack_into("<I", mode, 0x00, 0x00AFC8F8)
        struct.pack_into("<3f", mode, 0x3C, *meye)
        struct.pack_into("<3f", mode, 0x48, *mtgt)
        struct.pack_into("<i", mode, 0x90, roll)
        _, _, captured = run(
            read,
            0x004D6BC0,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (0x00000000, b"\x00" * 16),
                (CTRL, bytes(ctrl)),
                (MODE, bytes(mode)),
                (STACK, b"\x00" * 256),
                (DEV, struct.pack("<I", VTBL)),
                (VTBL, bytes(vtbl)),
                (STUB, b"\xC2\x0C\x00"),
                (0x00A33F88, d3dx_x87),
                (0x00A347CC, struct.pack("<I", 0xFFFF)),
                (0x008CB083, b"\xB8\x01\x00\x00\x00\xC3"),
                (0x00A48A54, struct.pack("<I", CTRL)),
                (0x00AF0328, struct.pack("<I", STACK)),
                (0x00AF0380, struct.pack("<I", 128)),
                (0x00AF0384, struct.pack("<I", 0)),
                (0x00AEB494, struct.pack("<I", 0)),
                (0x00ACD528, struct.pack("<I", DEV)),
                (0x00ACBF80, b"\x00" * 256),
                (0x00ACD3E0, b"\x00" * 256),
            ],
            capture=[(CTRL, 468), (STACK, 64), (0x00A48780, 12)],
        )
        out_ctrl = captured[CTRL]
        vectors.append({
            "modeEye": [float_bits(v) for v in meye],
            "modeTarget": [float_bits(v) for v in mtgt],
            "roll": roll,
            "controllerEye": [float_bits(v) for v in ceye],
            "controllerTarget": [float_bits(v) for v in ctgt],
            "pitchOutput": struct.unpack_from("<i", out_ctrl, 0x190)[0],
            "yawOutput": struct.unpack_from("<i", out_ctrl, 0x194)[0],
            "viewMatrix": [float_bits(v) for v in struct.unpack("<16f", captured[STACK])],
            "globalEye": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48780])],
        })
    write("004D6BC0.json", vectors)


def camera_preview_eye_spherical_vectors(read):
    """0x004EA5A8: computes preview eye position from spherical radius, pitch and yaw."""
    MODE = 0x50001000
    vectors = []
    for radius, pitch, yaw, target_y in [
        (30.0, 0, 0, 10.0),
        (25.0, 0x1000, 0x2000, 12.5),
        (45.0, -0x800, 0x6000, 15.0),
    ]:
        mode = bytearray(144)
        struct.pack_into("<f", mode, 0x4C, target_y)
        struct.pack_into("<f", mode, 0x6C, radius)
        struct.pack_into("<i", mode, 0x70, pitch)
        struct.pack_into("<i", mode, 0x74, yaw)
        _, _, captured = run(read, 0x004EA5A8, 0, [], registers={"ecx": MODE, "fpcw": 0x027F}, memory=[(MODE, bytes(mode))], capture=[(MODE, 144)])
        out = captured[MODE]
        vectors.append({
            "radius": float_bits(radius),
            "pitch": pitch,
            "yaw": yaw,
            "targetY": float_bits(target_y),
            "eye": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x3C)],
        })
    write("004EA5A8.json", vectors)


def camera_preview_intro_vectors(read):
    """0x004EB0E8: computes preview intro target height and starting radius from preview model."""
    MODE = 0x50001000
    CHAR = 0x50002000
    vectors = []
    for class_id, height_ratio in [
        (0, 0.5),
        (2, 1.0),
        (6, 0.25),
        (11, 0.0),
    ]:
        mode = bytearray(144)
        char = bytearray(128)
        char[49] = class_id
        struct.pack_into("<f", char, 76, height_ratio)
        _, _, captured = run(
            read,
            0x004EB0E8,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (CHAR, bytes(char)),
                (0x00A4D7F8, struct.pack("<I", CHAR)),
                (0x00A72238, struct.pack("<i", 1)),
            ],
            capture=[(MODE, 144), (0x00A72238, 4)],
        )
        out = captured[MODE]
        vectors.append({
            "classId": class_id,
            "heightRatio": float_bits(height_ratio),
            "targetY": float_bits(struct.unpack_from("<f", out, 0x4C)[0]),
            "radius": float_bits(struct.unpack_from("<f", out, 0x6C)[0]),
            "introStartRadius": float_bits(struct.unpack_from("<f", out, 0x80)[0]),
            "timer": struct.unpack_from("<i", out, 0x84)[0],
            "subState": struct.unpack("<i", captured[0x00A72238])[0],
        })
    write("004EB0E8.json", vectors)


def camera_preview_zoom_vectors(read):
    """0x004EB15C: advances 120-frame cosine intro radius curve."""
    MODE = 0x50001000
    vectors = []
    for timer_in, start_radius in [(120, 40.0), (60, 40.0), (1, 40.0), (0, 25.0)]:
        mode = bytearray(144)
        struct.pack_into("<f", mode, 0x80, start_radius)
        struct.pack_into("<i", mode, 0x84, timer_in)
        _, _, captured = run(
            read,
            0x004EB15C,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[(MODE, bytes(mode)), (0x00A72238, struct.pack("<i", 2))],
            capture=[(MODE, 144), (0x00A72238, 4)],
        )
        out = captured[MODE]
        vectors.append({
            "timerInput": timer_in,
            "startRadius": float_bits(start_radius),
            "timerOutput": struct.unpack_from("<i", out, 0x84)[0],
            "radiusOutput": float_bits(struct.unpack_from("<f", out, 0x6C)[0]),
            "subState": struct.unpack("<i", captured[0x00A72238])[0],
        })
    write("004EB15C.json", vectors)


def camera_preview_idle_orbit_vectors(read):
    """0x004EB1C8: updates idle auto-orbit pitch damping and oscillating yaw/radius steps."""
    MODE = 0x50001000
    vectors = []
    for has_input, timer_in, radius_in, pitch_in, yaw_in in [
        (True, 10, 25.0, 0, 0),
        (False, 0x0FF, 25.0, 500, 0),
        (False, 0x2FF, 25.0, -50, 0),
        (False, 0x4FF, 25.0, -500, 0x1000),
        (False, 0x6FF, 25.0, 50, 0),
    ]:
        mode = bytearray(144)
        struct.pack_into("<f", mode, 0x6C, radius_in)
        struct.pack_into("<i", mode, 0x70, pitch_in)
        struct.pack_into("<i", mode, 0x74, yaw_in)
        struct.pack_into("<i", mode, 0x84, timer_in)
        _, _, captured = run(
            read,
            0x004EB1C8,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=[
                (MODE, bytes(mode)),
                (0x00A72220, bytes([1])),
                (0x00A72224, struct.pack("<I", 1)),
                (0x00A72618, struct.pack("<I", 1 if has_input else 0)),
                (0x00A72238, struct.pack("<i", 3)),
            ],
            capture=[(MODE, 144), (0x00A72238, 4)],
        )
        out = captured[MODE]
        vectors.append({
            "hasInput": has_input,
            "timerInput": timer_in,
            "radiusInput": float_bits(radius_in),
            "pitchInput": pitch_in,
            "yawInput": yaw_in,
            "timerOutput": struct.unpack_from("<i", out, 0x84)[0],
            "radiusOutput": float_bits(struct.unpack_from("<f", out, 0x6C)[0]),
            "pitchOutput": struct.unpack_from("<i", out, 0x70)[0],
            "yawOutput": struct.unpack_from("<i", out, 0x74)[0],
            "subState": struct.unpack("<i", captured[0x00A72238])[0],
        })
    write("004EB1C8.json", vectors)


def camera_preview_menu_focus_vectors(read):
    """0x004EA854: smoothly transitions preview orbit radius and target height across character-making menus."""
    MODE = 0x50001000
    CHAR = 0x50002000
    vectors = []
    cases = [
        (0, True, 0, 0.5, 0, 0, 5.0, 5.0, 0.0, 0.0, 0, 0),
        (2, True, 2, 1.0, 0, 0, 10.7, 19.515, 0.05, 0.05, 300, -300),
        (4, True, 6, 0.25, 0, 0, 20.0, 20.0, 0.0, 0.0, 0, 0),
        (6, True, 0, 0.5, 1, 0, 25.0, 11.0, 0.05, -0.05, 400, -300),
        (8, True, 0, 0.5, 1, 0, 25.05, 11.05, -0.05, -0.05, -50, 50),
        (9, True, 11, 0.8, 2, 0, 10.0, 5.0, 0.0, 0.0, 100, -100),
        (1, True, 0, 0.5, 2, 10, 25.0, 10.0, 0.0, 0.0, 0, 0),
        (1, True, 0, 0.5, 2, 30, 25.0, 10.0, 0.0, 0.0, 0, 0),
        (-1, False, 0, 0.5, 0, 30, 30.0, 12.0, 0.0, 0.0, 0, 0),
    ]
    for menu_step, has_char, class_id, height_ratio, preset_in, timer_in, radius_in, target_y_in, r_vel_in, y_vel_in, pitch_in, yaw_in in cases:
        mode = bytearray(144)
        struct.pack_into("<f", mode, 0x4C, target_y_in)
        struct.pack_into("<f", mode, 0x6C, radius_in)
        struct.pack_into("<i", mode, 0x70, pitch_in)
        struct.pack_into("<i", mode, 0x74, yaw_in)
        struct.pack_into("<i", mode, 0x78, preset_in)
        struct.pack_into("<i", mode, 0x7C, timer_in)
        struct.pack_into("<f", mode, 0x88, r_vel_in)
        struct.pack_into("<f", mode, 0x8C, y_vel_in)
        char = bytearray(128)
        char[49] = class_id
        struct.pack_into("<f", char, 76, height_ratio)
        mem = [
            (MODE, bytes(mode)),
            (CHAR, bytes(char)),
            (0x00A7256C, struct.pack("<i", menu_step)),
            (0x00A4D7F8, struct.pack("<I", CHAR if has_char else 0)),
        ]
        _, _, captured = run(
            read,
            0x004EA854,
            0,
            [],
            registers={"ecx": MODE, "fpcw": 0x027F},
            memory=mem,
            capture=[(MODE, 144)],
        )
        out = captured[MODE]
        vectors.append({
            "menuStep": menu_step,
            "hasCharacter": has_char,
            "classId": class_id,
            "heightRatio": float_bits(height_ratio),
            "presetInput": preset_in,
            "presetTimerInput": timer_in,
            "radiusInput": float_bits(radius_in),
            "targetYInput": float_bits(target_y_in),
            "radiusVelocityInput": float_bits(r_vel_in),
            "targetYVelocityInput": float_bits(y_vel_in),
            "pitchInput": pitch_in,
            "yawInput": yaw_in,
            "presetOutput": struct.unpack_from("<i", out, 0x78)[0],
            "presetTimerOutput": struct.unpack_from("<i", out, 0x7C)[0],
            "radiusOutput": float_bits(struct.unpack_from("<f", out, 0x6C)[0]),
            "targetYOutput": float_bits(struct.unpack_from("<f", out, 0x4C)[0]),
            "radiusVelocityOutput": float_bits(struct.unpack_from("<f", out, 0x88)[0]),
            "targetYVelocityOutput": float_bits(struct.unpack_from("<f", out, 0x8C)[0]),
            "pitchOutput": struct.unpack_from("<i", out, 0x70)[0],
            "yawOutput": struct.unpack_from("<i", out, 0x74)[0],
        })
    write("004EA854.json", vectors)


def polyline_sample_vectors(read):
    """0x007BE414: samples a position along a polyline of 4-float nodes (x, y, z, segmentLength)."""
    NODES = 0x50001000
    OUT = 0x50002000
    tri_nodes = [
        (0.0, 0.0, 0.0, 10.0),
        (10.0, 0.0, 0.0, 20.0),
        (10.0, 20.0, 0.0, 20.0),
    ]
    zero_nodes = [
        (1.0, 2.0, 3.0, 0.0),
        (4.0, 5.0, 6.0, 0.0),
    ]
    single_node = [(1.0, 2.0, 3.0, 5.0)]
    long_nodes = [
        (0.0, 0.0, 0.0, 10.0),
        (10.0, 0.0, 0.0, 10.0),
        (10.0, 10.0, 0.0, 10.0),
        (0.0, 10.0, 0.0, 10.0),
        (0.0, 10.0, 10.0, 10.0),
        (0.0, 0.0, 10.0, 10.0),
    ]
    vectors = []
    for nodes, count, speed, frame, loop in [
        (single_node, 1, 1.0, 0, False),
        (zero_nodes, 2, 1.0, 5, False),
        (tri_nodes, 3, 2.5, 2, False),
        (tri_nodes, 3, 2.5, 6, False),
        (tri_nodes, 3, 2.5, 15, False),
        (tri_nodes, 3, 2.5, 16, True),
        (tri_nodes, 3, 2.5, 25, True),
        (long_nodes, 6, 3.5, 10, True),
    ]:
        buf = bytearray(len(nodes) * 16)
        for i, node in enumerate(nodes):
            struct.pack_into("<4f", buf, i * 16, *node)
        eax, _, captured = run(
            read,
            0x007BE414,
            0,
            [NODES, count, float_bits(speed), frame, 1 if loop else 0, OUT],
            registers={"fpcw": 0x027F},
            memory=[(NODES, bytes(buf)), (OUT, b"\x00" * 12)],
            capture=[(OUT, 12)],
        )
        out_vec = struct.unpack("<3f", captured[OUT])
        vectors.append({
            "nodes": [[float_bits(v) for v in n] for n in nodes],
            "count": count,
            "speed": float_bits(speed),
            "frame": frame,
            "loop": loop,
            "result": eax,
            "position": [float_bits(v) for v in out_vec],
        })
    write("007BE414.json", vectors)


def binomial_coefficient_vectors(read):
    """0x00844858: computes binomial coefficient C(n, k)."""
    vectors = []
    for n, k in [(0, 0), (1, 0), (1, 1), (4, 0), (4, 1), (4, 2), (4, 3), (4, 4), (7, 3), (10, 5), (12, 6)]:
        eax, _, _ = run(read, 0x00844858, 0, [], registers={"ecx": n, "edx": k})
        vectors.append({"n": n, "k": k, "result": eax})
    write("00844858.json", vectors)


def bezier_evaluate_vectors(read):
    """0x007BE6B8: evaluates open or closed Bezier curve at parameter t in [0, 1]."""
    PTS = 0x50001000
    OUT = 0x50002000
    pts4 = [
        (0.0, 0.0, 0.0, 0.0),
        (10.0, 20.0, 5.0, 0.0),
        (30.0, 15.0, -5.0, 0.0),
        (40.0, 0.0, 10.0, 0.0),
    ]
    pts2 = [
        (0.0, 0.0, 0.0, 0.0),
        (10.0, 0.0, 0.0, 0.0),
    ]
    vectors = []
    for pts, t, closed in [
        (pts2, 0.5, False),
        (pts4, 0.0, False),
        (pts4, 0.25, False),
        (pts4, 0.5, False),
        (pts4, 1.0, False),
        (pts4, 0.0, True),
        (pts4, 0.35, True),
        (pts4, 1.0, True),
    ]:
        buf = bytearray(len(pts) * 16)
        for i, pt in enumerate(pts):
            struct.pack_into("<4f", buf, i * 16, *pt)
        eax, _, captured = run(
            read,
            0x007BE6B8,
            0,
            [PTS, len(pts), float_bits(t), 1 if closed else 0, OUT],
            registers={"fpcw": 0x027F},
            memory=[(PTS, bytes(buf)), (OUT, b"\x00" * 12), (0x00AE7F00, struct.pack("<I", 0x200))],
            capture=[(OUT, 12)],
        )
        out_vec = struct.unpack("<3f", captured[OUT])
        vectors.append({
            "controlPoints": [[float_bits(v) for v in p] for p in pts],
            "t": float_bits(t),
            "closed": closed,
            "result": eax,
            "position": [float_bits(v) for v in out_vec],
        })
    write("007BE6B8.json", vectors)


def camera_cutscene_apply_anchor_vectors(read):
    """0x004D681C: copies cutscene origin, motion origin, and motion yaw angle onto mode five."""
    MODE = 0x50001000
    ORIGIN = 0x50002000
    MOTION = 0x50002020
    YAW = 0x50002040
    vectors = []
    for mode_present, origin, motion, yaw in [
        (False, (1.0, 2.0, 3.0), (4.0, 5.0, 6.0), 0x1000),
        (True, (10.5, -2.25, 30.0), (-5.0, 12.0, 8.5), -0x2000),
        (True, (0.0, 0.0, 0.0), (100.0, 50.0, -75.0), 0x4000),
    ]:
        mode = bytearray(168)
        yaw_buf = struct.pack("<ii", 0, yaw)
        mem = [
            (ORIGIN, struct.pack("<3f", *origin)),
            (MOTION, struct.pack("<3f", *motion)),
            (YAW, yaw_buf),
            (0x00A48A14, struct.pack("<I", MODE if mode_present else 0)),
        ]
        if mode_present:
            mem.append((MODE, bytes(mode)))
        _, _, captured = run(
            read,
            0x004D681C,
            0,
            [ORIGIN, MOTION, YAW],
            memory=mem,
            capture=[(MODE, 168)] if mode_present else [],
        )
        if mode_present:
            out = captured[MODE]
            out_origin = struct.unpack_from("<3f", out, 0x6C)
            out_motion = struct.unpack_from("<3f", out, 0x78)
            out_yaw = struct.unpack_from("<i", out, 0x88)[0]
        else:
            out_origin = (0.0, 0.0, 0.0)
            out_motion = (0.0, 0.0, 0.0)
            out_yaw = 0
        vectors.append({
            "modePresent": mode_present,
            "cameraOrigin": [float_bits(v) for v in origin],
            "motionOrigin": [float_bits(v) for v in motion],
            "motionYawAngle": yaw,
            "outputCameraOrigin": [float_bits(v) for v in out_origin],
            "outputMotionOrigin": [float_bits(v) for v in out_motion],
            "outputMotionYawAngle": out_yaw,
        })
    write("004D681C.json", vectors)


def camera_cutscene_sync_status_vectors(read):
    """0x004D6864: marks mode five cutscene ended when another camera mode is active."""
    MODE = 0x50001000
    vectors = []
    for mode_present, active_mode, initial_flags in [
        (False, 0, 0),
        (True, 5, 0),
        (True, 5, 2),
        (True, 0, 0),
        (True, 3, 4),
    ]:
        mode = bytearray(168)
        struct.pack_into("<H", mode, 0x9E, initial_flags)
        mem = [
            (0x00A48A14, struct.pack("<I", MODE if mode_present else 0)),
            (0x00A489F4, bytes([active_mode])),
        ]
        if mode_present:
            mem.append((MODE, bytes(mode)))
        eax, _, captured = run(
            read,
            0x004D6864,
            0,
            [],
            memory=mem,
            capture=[(MODE, 168)] if mode_present else [],
        )
        out_flags = struct.unpack_from("<H", captured[MODE], 0x9E)[0] if mode_present else 0
        vectors.append({
            "modePresent": mode_present,
            "activeMode": active_mode,
            "initialFlags": initial_flags,
            "returnedNull": eax == 0,
            "outputFlags": out_flags,
        })
    write("004D6864.json", vectors)


def camera_set_orientation_axes_vectors(read):
    """0x004D44CC: computes camera right and up basis vectors from explicit pitch and yaw angles."""
    STACK = 0x50004400
    vectors = []
    for pitch, yaw in [(0, 0), (0x1000, 0x2000), (-0x800, 0x4000), (0x2000, -0x3000)]:
        _, _, captured = run(
            read,
            0x004D44CC,
            0,
            [pitch, yaw],
            registers={"fpcw": 0x027F},
            memory=[
                (STACK, b"\x00" * 256),
                (0x00AF0328, struct.pack("<I", STACK)),
                (0x00AF0380, struct.pack("<I", 128)),
                (0x00AF0384, struct.pack("<I", 0)),
                (0x00A489E8, b"\x00" * 12),
                (0x00A489DC, b"\x00" * 12),
            ],
            capture=[(0x00A489E8, 12), (0x00A489DC, 12)],
        )
        vectors.append({
            "pitch": pitch,
            "yaw": yaw,
            "rightAxis": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A489E8])],
            "upAxis": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A489DC])],
        })
    write("004D44CC.json", vectors)


def camera_set_global_up_axis_vectors(read):
    """0x004D45A0: copies a three-float up-axis vector into the global camera up axis."""
    VEC = 0x50002000
    vectors = []
    for axis in [(0.0, 1.0, 0.0), (0.5, 0.70710677, -0.5), (-1.0, 0.0, 0.25)]:
        _, _, captured = run(
            read,
            0x004D45A0,
            0,
            [VEC],
            memory=[(VEC, struct.pack("<3f", *axis)), (0x00A489CC, b"\x00" * 12)],
            capture=[(0x00A489CC, 12)],
        )
        vectors.append({
            "axis": [float_bits(v) for v in axis],
            "outputAxis": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A489CC])],
        })
    write("004D45A0.json", vectors)


def camera_linear_pan_init_vectors(read):
    """0x004D5B98: constructs the linear cutscene camera pan task from controller eye/target and destination."""
    CTRL = 0x50000000
    TASK = 0x50001000
    DEST = 0x50002000
    vectors = []
    for ceye, ctgt, dest, move_frames, hold_frames in [
        ((0.0, 20.0, 40.0), (0.0, 10.0, 0.0), (30.0, 20.0, 10.0), 60, 30),
        ((10.0, 5.0, -20.0), (10.0, 5.0, -20.0), (10.0, 5.0, -20.0), 0, 15),
        ((-15.0, 12.0, 8.0), (5.0, 10.0, -4.0), (25.0, 30.0, 12.0), 120, 0),
    ]:
        ctrl = bytearray(468)
        struct.pack_into("<3f", ctrl, 0x178, *ceye)
        struct.pack_into("<3f", ctrl, 0x184, *ctgt)
        _, _, captured = run(
            read,
            0x004D5B98,
            0,
            [DEST, move_frames, hold_frames, 0],
            registers={"ecx": TASK, "fpcw": 0x027F},
            memory=[
                (0x00000000, b"\x00" * 16),
                (CTRL, bytes(ctrl)),
                (TASK, b"\x00" * 64),
                (DEST, struct.pack("<3f", *dest)),
                (0x00A48A54, struct.pack("<I", CTRL)),
                (0x00A48B74, bytes([0])),
                (0x00A48B68, b"\x00" * 12),
                (0x00A48B5C, b"\x00" * 12),
            ],
            capture=[(TASK, 64), (0x00A48B74, 1), (0x00A48B68, 12), (0x00A48B5C, 12)],
        )
        out = captured[TASK]
        vectors.append({
            "controllerEye": [float_bits(v) for v in ceye],
            "controllerTarget": [float_bits(v) for v in ctgt],
            "destination": [float_bits(v) for v in dest],
            "moveFrames": move_frames,
            "holdFrames": hold_frames,
            "stepSpeed": float_bits(struct.unpack_from("<f", out, 0x1C)[0]),
            "elapsedFrames": struct.unpack_from("<H", out, 0x20)[0],
            "moveFramesOutput": struct.unpack_from("<H", out, 0x22)[0],
            "holdFramesOutput": struct.unpack_from("<H", out, 0x24)[0],
            "startTarget": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x28)],
            "endTarget": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x34)],
            "cutsceneViewFlags": captured[0x00A48B74][0],
            "cutsceneEye": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B68])],
            "cutsceneTarget": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B5C])],
        })
    write("004D5B98.json", vectors)


def camera_linear_pan_step_vectors(read):
    """0x004D5AAC: advances the linear cutscene camera pan by one frame and retires when finished."""
    CTRL = 0x50000000
    TASK = 0x50001000
    vectors = []
    for ceye, start_tgt, end_tgt, step_speed, elapsed, move_frames, hold_frames, view_flags in [
        ((0.0, 20.0, 40.0), (10.0, 10.0, 0.0), (0.0, 10.0, 0.0), 1.5, 0, 10, 5, 1),
        ((0.0, 20.0, 40.0), (10.0, 10.0, 0.0), (9.5, 10.0, 0.0), 1.5, 14, 10, 5, 1),
        ((0.0, 20.0, 40.0), (10.0, 10.0, 0.0), (0.0, 10.0, 0.0), 1.5, 2, 10, 5, 0),
        ((0.0, 20.0, 40.0), (10.0, 10.0, 0.0), (0.0, 10.0, 0.0), 1.5, 2, 10, 5, 2),
    ]:
        ctrl = bytearray(468)
        struct.pack_into("<3f", ctrl, 0x178, *ceye)
        task = bytearray(64)
        struct.pack_into("<f", task, 0x1C, step_speed)
        struct.pack_into("<HHH", task, 0x20, elapsed, move_frames, hold_frames)
        struct.pack_into("<3f", task, 0x28, *start_tgt)
        struct.pack_into("<3f", task, 0x34, *end_tgt)
        _, _, captured = run(
            read,
            0x004D5AAC,
            0,
            [],
            registers={"ecx": TASK, "fpcw": 0x027F},
            memory=[
                (0x00000000, b"\x00" * 16),
                (CTRL, bytes(ctrl)),
                (TASK, bytes(task)),
                (0x00A48A54, struct.pack("<I", CTRL)),
                (0x00A48B74, bytes([view_flags])),
                (0x00A48B68, b"\x00" * 12),
                (0x00A48B5C, b"\x00" * 12),
            ],
            capture=[(TASK, 64), (0x00A48B74, 1), (0x00A48B68, 12), (0x00A48B5C, 12)],
        )
        out = captured[TASK]
        vectors.append({
            "controllerEye": [float_bits(v) for v in ceye],
            "startTarget": [float_bits(v) for v in start_tgt],
            "endTarget": [float_bits(v) for v in end_tgt],
            "stepSpeed": float_bits(step_speed),
            "elapsed": elapsed,
            "moveFrames": move_frames,
            "holdFrames": hold_frames,
            "viewFlags": view_flags,
            "taskFlagsOutput": struct.unpack_from("<H", out, 0x08)[0],
            "elapsedOutput": struct.unpack_from("<H", out, 0x20)[0],
            "endTargetOutput": [float_bits(v) for v in struct.unpack_from("<3f", out, 0x34)],
            "cutsceneViewFlagsOutput": captured[0x00A48B74][0],
            "cutsceneEyeOutput": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B68])],
            "cutsceneTargetOutput": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B5C])],
        })
    write("004D5AAC.json", vectors)


def camera_path_task_init_vectors(read):
    """0x004D5D5C: initializes scripted spline camera task for fixed-target or player-tracking view."""
    TASK = 0x50001000
    EYE_NODES = 0x50002000
    TGT_NODES = 0x50003000
    eye_sample = (1.0, 2.0, 3.0, 10.0)
    tgt_sample = (4.0, 5.0, 6.0, 10.0)
    vectors = []
    for has_eye, has_tgt, count, speed, target_id, loop in [
        (True, True, 3, 2.5, 0xFFFF, 1),
        (True, False, 3, 1.5, 2, 0),
        (True, True, 1, 1.0, 0xFFFF, 0),
        (False, True, 3, 1.0, 0xFFFF, 0),
    ]:
        eye_ptr = EYE_NODES if has_eye else 0
        tgt_ptr = TGT_NODES if has_tgt else 0
        _, _, captured = run(
            read,
            0x004D5D5C,
            0,
            [eye_ptr, tgt_ptr, count, float_bits(speed), target_id, loop, 0],
            registers={"ecx": TASK, "fpcw": 0x027F},
            memory=[
                (0x00000000, b"\x00" * 16),
                (TASK, b"\x00" * 64),
                (EYE_NODES, struct.pack("<4f", *eye_sample)),
                (TGT_NODES, struct.pack("<4f", *tgt_sample)),
                (0x00A48B74, bytes([0])),
                (0x00A48B68, b"\x00" * 12),
                (0x00A48B5C, b"\x00" * 12),
                (0x009ACED8, struct.pack("<h", -1)),
            ],
            capture=[(TASK, 64), (0x00A48B74, 1), (0x00A48B68, 12), (0x00A48B5C, 12), (0x009ACED8, 2)],
        )
        out = captured[TASK]
        vectors.append({
            "hasEye": has_eye,
            "hasTarget": has_tgt,
            "count": count,
            "speed": float_bits(speed),
            "targetClientId": target_id,
            "loop": loop,
            "taskFlags": struct.unpack_from("<H", out, 0x08)[0],
            "cutsceneViewFlags": captured[0x00A48B74][0],
            "cutsceneEye": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B68])],
            "cutsceneTarget": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B5C])],
            "cutsceneTargetClientId": struct.unpack("<h", captured[0x009ACED8])[0],
        })
    write("004D5D5C.json", vectors)


def camera_path_task_step_vectors(read):
    """0x004D5E88: advances scripted polyline camera task and updates cutscene view globals."""
    TASK = 0x50001000
    EYE_NODES = 0x50002000
    TGT_NODES = 0x50003000
    eye_nodes = [
        (0.0, 10.0, 0.0, 10.0),
        (10.0, 10.0, 0.0, 20.0),
        (10.0, 30.0, 0.0, 20.0),
    ]
    tgt_nodes = [
        (0.0, 0.0, 0.0, 10.0),
        (0.0, 10.0, 0.0, 20.0),
        (10.0, 10.0, 0.0, 20.0),
    ]
    eye_buf = bytearray(len(eye_nodes) * 16)
    tgt_buf = bytearray(len(tgt_nodes) * 16)
    for i, node in enumerate(eye_nodes):
        struct.pack_into("<4f", eye_buf, i * 16, *node)
    for i, node in enumerate(tgt_nodes):
        struct.pack_into("<4f", tgt_buf, i * 16, *node)
    vectors = []
    for has_eye, has_tgt, frame_in, speed, target_id, loop in [
        (False, False, 0, 2.5, 0xFFFF, 0),
        (True, True, 1, 2.5, 0xFFFF, 0),
        (True, True, 5, 2.5, 0xFFFF, 1),
        (True, False, 2, 2.5, 1, 0),
    ]:
        task = bytearray(64)
        struct.pack_into("<IIfhhhh", task, 0x1C, EYE_NODES if has_eye else 0, TGT_NODES if has_tgt else 0, speed, 3, target_id if target_id < 0x8000 else target_id - 0x10000, frame_in, loop)
        _, _, captured = run(
            read,
            0x004D5E88,
            0,
            [],
            registers={"ecx": TASK, "fpcw": 0x027F},
            memory=[
                (TASK, bytes(task)),
                (EYE_NODES, bytes(eye_buf)),
                (TGT_NODES, bytes(tgt_buf)),
                (0x00A48B74, bytes([0])),
                (0x00A48B68, b"\x00" * 12),
                (0x00A48B5C, b"\x00" * 12),
                (0x009ACED8, struct.pack("<h", -1)),
            ],
            capture=[(TASK, 64), (0x00A48B74, 1), (0x00A48B68, 12), (0x00A48B5C, 12), (0x009ACED8, 2)],
        )
        out = captured[TASK]
        vectors.append({
            "hasEye": has_eye,
            "hasTarget": has_tgt,
            "frameInput": frame_in,
            "speed": float_bits(speed),
            "targetClientId": target_id,
            "loop": loop,
            "taskFlags": struct.unpack_from("<H", out, 0x08)[0],
            "frameOutput": struct.unpack_from("<h", out, 0x2C)[0],
            "cutsceneViewFlags": captured[0x00A48B74][0],
            "cutsceneEye": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B68])],
            "cutsceneTarget": [float_bits(v) for v in struct.unpack("<3f", captured[0x00A48B5C])],
            "cutsceneTargetClientId": struct.unpack("<h", captured[0x009ACED8])[0],
        })
    write("004D5E88.json", vectors)


def transform_position_vectors(read):
    """0x00835C3C: transforms a 3D point by the matrix at the top of the transformation stack."""
    STACK = 0x50004400
    SRC = 0x50002000
    DST = 0x50002020
    matrices = [
        (1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 10.0, -5.0, 25.0, 1.0),
        (0.5, -0.25, 0.75, 0.0, 0.125, 1.5, -0.5, 0.0, -0.75, 0.25, 0.875, 0.0, -12.0, 8.5, 4.25, 1.0),
    ]
    points = [(0.0, 0.0, 0.0), (2.0, -4.0, 6.0), (-3.5, 7.25, 1.5)]
    vectors = []
    for mat in matrices:
        for pt in points:
            _, _, captured = run(
                read,
                0x00835C3C,
                0,
                [SRC, DST],
                registers={"fpcw": 0x027F},
                memory=[
                    (STACK, struct.pack("<16f", *mat)),
                    (0x00AF0328, struct.pack("<I", STACK)),
                    (SRC, struct.pack("<3f", *pt)),
                    (DST, b"\x00" * 12),
                ],
                capture=[(DST, 12)],
            )
            vectors.append({
                "matrix": [float_bits(v) for v in mat],
                "point": [float_bits(v) for v in pt],
                "result": [float_bits(v) for v in struct.unpack("<3f", captured[DST])],
            })
    write("00835C3C.json", vectors)


def transform_multiply_matrix_vectors(read):
    """0x0083A668: multiplies destination matrix (or current stack top) by transform matrix."""
    STACK = 0x50004400
    DST = 0x50002000
    SRC = 0x50002040
    left = (1.0, 0.2, -0.3, 0.0, -0.2, 0.9, 0.4, 0.0, 0.3, -0.4, 0.8, 0.0, 10.0, -5.0, 20.0, 1.0)
    right = (0.7, -0.5, 0.1, 0.0, 0.5, 0.8, -0.2, 0.0, -0.1, 0.2, 1.1, 0.0, -3.0, 7.0, 4.0, 1.0)
    ident = (1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0)
    vectors = []
    for use_stack, dst_mat, src_mat in [(True, left, right), (True, right, left), (False, left, ident), (False, left, right)]:
        mem = [
            (STACK, struct.pack("<16f", *dst_mat) + b"\x00" * 192),
            (DST, struct.pack("<16f", *dst_mat)),
            (SRC, struct.pack("<16f", *src_mat)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
        ]
        cap = [(STACK if use_stack else DST, 64)]
        _, _, captured = run(
            read,
            0x0083A668,
            0,
            [0 if use_stack else DST, SRC],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=cap,
        )
        out = struct.unpack("<16f", captured[STACK if use_stack else DST])
        vectors.append({
            "useStack": use_stack,
            "destination": [float_bits(v) for v in dst_mat],
            "transform": [float_bits(v) for v in src_mat],
            "result": [float_bits(v) for v in out],
        })
    write("0083A668.json", vectors)


def hexahedron_bounds_vectors(read):
    """0x0084A90C: computes minimum and maximum bounds across eight corner points."""
    CORNERS = 0x50002000
    MIN_OUT = 0x50002100
    MAX_OUT = 0x50002120
    cases = [
        [
            (0.0, 0.0, 0.0), (10.0, 0.0, 0.0), (10.0, 4.0, 0.0), (0.0, 4.0, 0.0),
            (0.0, 0.0, 15.0), (10.0, 0.0, 15.0), (10.0, 4.0, 15.0), (0.0, 4.0, 15.0),
        ],
        [
            (-5.5, 2.25, -8.0), (12.0, -3.5, 1.0), (7.25, 9.75, 4.5), (-11.5, 6.0, 3.25),
            (-2.0, -7.5, 14.0), (15.5, 0.5, 19.25), (3.75, 11.25, 22.0), (-9.0, 1.0, 16.5),
        ],
        [
            (-50.0, -20.0, -100.0), (-10.0, -20.0, -100.0), (-10.0, -5.0, -100.0), (-50.0, -5.0, -100.0),
            (-50.0, -20.0, -30.0), (-10.0, -20.0, -30.0), (-10.0, -5.0, -30.0), (-50.0, -5.0, -30.0),
        ],
        [
            (4.0, -2.0, 7.5), (4.0, -2.0, 7.5), (4.0, -2.0, 7.5), (4.0, -2.0, 7.5),
            (4.0, -2.0, 7.5), (4.0, -2.0, 7.5), (4.0, -2.0, 7.5), (4.0, -2.0, 7.5),
        ],
    ]
    vectors = []
    for corners in cases:
        flat = [c for pt in corners for c in pt]
        _, _, captured = run(
            read,
            0x0084A90C,
            0,
            [MAX_OUT],
            registers={"ecx": CORNERS, "edx": MIN_OUT, "fpcw": 0x027F},
            memory=[
                (CORNERS, struct.pack("<24f", *flat)),
                (MIN_OUT, b"\x00" * 12),
                (MAX_OUT, b"\x00" * 12),
            ],
            capture=[(MIN_OUT, 12), (MAX_OUT, 12)],
        )
        min_out = struct.unpack("<3f", captured[MIN_OUT])
        max_out = struct.unpack("<3f", captured[MAX_OUT])
        vectors.append({
            "corners": [[float_bits(c) for c in pt] for pt in corners],
            "min": [float_bits(v) for v in min_out],
            "max": [float_bits(v) for v in max_out],
        })
    write("0084A90C.json", vectors)


def sphere_bounds_vectors(read):
    """0x0084A9DC: computes axis-aligned minimum and maximum bounds for a bounding sphere."""
    SPHERE = 0x50002000
    MIN_OUT = 0x50002100
    MAX_OUT = 0x50002120
    cases = [
        (0.0, 0.0, 0.0, 5.5),
        (-12.25, 34.5, -7.75, 18.125),
        (3.0, -4.0, 5.0, 0.0),
        (1.0, 2.0, 3.0, -2.5),
    ]
    vectors = []
    for sphere in cases:
        _, _, captured = run(
            read,
            0x0084A9DC,
            0,
            [MAX_OUT],
            registers={"ecx": SPHERE, "edx": MIN_OUT, "fpcw": 0x027F},
            memory=[
                (SPHERE, struct.pack("<4f", *sphere)),
                (MIN_OUT, b"\x00" * 12),
                (MAX_OUT, b"\x00" * 12),
            ],
            capture=[(MIN_OUT, 12), (MAX_OUT, 12)],
        )
        min_out = struct.unpack("<3f", captured[MIN_OUT])
        max_out = struct.unpack("<3f", captured[MAX_OUT])
        vectors.append({
            "center": [float_bits(v) for v in sphere[:3]],
            "radius": float_bits(sphere[3]),
            "min": [float_bits(v) for v in min_out],
            "max": [float_bits(v) for v in max_out],
        })
    write("0084A9DC.json", vectors)


def bounds_intersect_vectors(read):
    """0x0084AA18: tests whether two axis-aligned bounding boxes overlap."""
    MIN_A = 0x50002000
    MIN_B = 0x50002020
    MAX_A = 0x50002040
    MAX_B = 0x50002060
    cases = [
        ((0.0, 0.0, 0.0), (10.0, 10.0, 10.0), (5.0, 5.0, 5.0), (15.0, 15.0, 15.0)),
        ((0.0, 0.0, 0.0), (10.0, 10.0, 10.0), (10.5, 2.0, 2.0), (20.0, 8.0, 8.0)),
        ((10.5, 2.0, 2.0), (20.0, 8.0, 8.0), (0.0, 0.0, 0.0), (10.0, 10.0, 10.0)),
        ((0.0, 0.0, 0.0), (10.0, 10.0, 10.0), (2.0, 11.0, 2.0), (8.0, 20.0, 8.0)),
        ((2.0, 11.0, 2.0), (8.0, 20.0, 8.0), (0.0, 0.0, 0.0), (10.0, 10.0, 10.0)),
        ((0.0, 0.0, 0.0), (10.0, 10.0, 10.0), (2.0, 2.0, 11.0), (8.0, 8.0, 20.0)),
        ((2.0, 2.0, 11.0), (8.0, 8.0, 20.0), (0.0, 0.0, 0.0), (10.0, 10.0, 10.0)),
        ((0.0, 0.0, 0.0), (10.0, 10.0, 10.0), (10.0, 0.0, 0.0), (20.0, 10.0, 10.0)),
        ((-5.0, -5.0, -5.0), (5.0, 5.0, 5.0), (-2.0, -2.0, -2.0), (2.0, 2.0, 2.0)),
    ]
    vectors = []
    for min_a, max_a, min_b, max_b in cases:
        result, _, _ = run(
            read,
            0x0084AA18,
            0,
            [MIN_B, MAX_B],
            registers={"ecx": MIN_A, "edx": MAX_A, "fpcw": 0x027F},
            memory=[
                (MIN_A, struct.pack("<3f", *min_a)),
                (MAX_A, struct.pack("<3f", *max_a)),
                (MIN_B, struct.pack("<3f", *min_b)),
                (MAX_B, struct.pack("<3f", *max_b)),
            ],
        )
        vectors.append({
            "minA": [float_bits(v) for v in min_a],
            "maxA": [float_bits(v) for v in max_a],
            "minB": [float_bits(v) for v in min_b],
            "maxB": [float_bits(v) for v in max_b],
            "intersects": result != 0,
        })
    write("0084AA18.json", vectors)


def hexahedron_intersects_sphere_vectors(read):
    """0x0083D2FC: tests whether an eight-corner hexahedron intersects a bounding sphere."""
    CORNERS = 0x50002000
    SPHERE = 0x50002100

    def make_box(x0, x1, y0, y1, z0, z1):
        return [
            (x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
            (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1),
        ]

    box = make_box(-10.0, 10.0, -5.0, 5.0, 0.0, 20.0)
    skewed = [
        (-8.0, -4.0, 0.0), (10.0, -2.0, 2.0), (12.0, 8.0, 3.0), (-6.0, 6.0, -1.0),
        (-6.0, -3.0, 18.0), (12.0, -1.0, 21.0), (14.0, 9.0, 22.0), (-4.0, 7.0, 17.0),
    ]
    cases = [
        (box, (50.0, 0.0, 10.0, 5.0)),
        (box, (0.0, 0.0, 10.0, 1.0)),
        (box, (12.0, 0.0, 10.0, 3.0)),
        (box, (15.0, 0.0, 10.0, 4.0)),
        (box, (11.5, 6.5, 10.0, 3.0)),
        (box, (12.5, 7.5, 10.0, 2.5)),
        (box, (10.0, 5.0, 20.0, 0.5)),
        (box, (12.0, 7.0, 22.0, 1.0)),
        (skewed, (2.0, 1.0, 10.0, 0.5)),
        (skewed, (13.0, 3.0, 11.0, 2.5)),
        (skewed, (16.0, 3.0, 11.0, 1.0)),
        (skewed, (12.5, 9.5, 12.0, 2.5)),
    ]
    vectors = []
    for corners, sphere in cases:
        flat = [c for pt in corners for c in pt]
        result, _, _ = run(
            read,
            0x0083D2FC,
            0,
            [CORNERS, SPHERE],
            registers={"fpcw": 0x027F},
            memory=[
                (CORNERS, struct.pack("<24f", *flat)),
                (SPHERE, struct.pack("<4f", *sphere)),
            ],
        )
        vectors.append({
            "corners": [[float_bits(c) for c in pt] for pt in corners],
            "center": [float_bits(v) for v in sphere[:3]],
            "radius": float_bits(sphere[3]),
            "intersects": result != 0,
        })
    write("0083D2FC.json", vectors)


def rotate_axis_vectors(read):
    """0x0083CDB0: rotates a target matrix or transformation stack top around an arbitrary axis."""
    STACK = 0x50004400
    DST = 0x50002000
    AXIS = 0x50002100
    ident = (1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0)
    base = (0.8, 0.2, -0.3, 0.0, -0.1, 1.1, 0.4, 0.0, 0.3, -0.4, 0.9, 0.0, 12.0, -5.0, 7.5, 1.0)
    cases = [
        (True, base, (1.0, 0.0, 0.0), 0x1234),
        (False, ident, (-1.0, 0.0, 0.0), 0x2000),
        (True, base, (0.0, 1.0, 0.0), -0x2345),
        (False, base, (0.0, -1.0, 0.0), 0x4000),
        (True, ident, (0.0, 0.0, 1.0), 0x1555),
        (False, base, (0.0, 0.0, -1.0), 0x2AAA),
        (False, base, (0.0, 3.0, 4.0), 0x1800),
        (True, base, (1.5, -2.25, 3.75), 0x3333),
        (False, ident, (0.26726124, 0.5345225, -0.8017837), -0x1C71),
        (True, base, (0.0, 0.0, 0.0), 0x1000),
        (False, base, (1.0, 2.0, 3.0), 0),
    ]
    vectors = []
    for use_stack, mat, axis, angle in cases:
        mem = [
            (STACK, struct.pack("<16f", *mat) + b"\x00" * 192),
            (DST, struct.pack("<16f", *mat)),
            (AXIS, struct.pack("<3f", *axis)),
            (0x00AF0328, struct.pack("<I", STACK)),
        ]
        target = STACK if use_stack else DST
        _, _, captured = run(
            read,
            0x0083CDB0,
            0,
            [angle & 0xFFFFFFFF],
            registers={"ecx": 0 if use_stack else DST, "edx": AXIS, "fpcw": 0x027F},
            memory=mem,
            capture=[(target, 64)],
        )
        out = struct.unpack("<16f", captured[target])
        vectors.append({
            "useStack": use_stack,
            "matrix": [float_bits(v) for v in mat],
            "axis": [float_bits(v) for v in axis],
            "angle": angle,
            "result": [float_bits(v) for v in out],
        })
    write("0083CDB0.json", vectors)


def transform_load_identity_vectors(read):
    """0x00830CD8: loads the identity matrix into an explicit matrix or the transformation stack top."""
    STACK = 0x50004400
    DST = 0x50002000
    IDENT = (1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0)
    non_ident = (2.0, 0.5, -1.0, 0.0, 0.25, 3.0, 0.75, 0.0, -0.5, 1.25, 0.5, 0.0, 10.0, -20.0, 30.0, 1.0)
    vectors = []
    for use_stack in [False, True]:
        target = STACK if use_stack else DST
        _, _, captured = run(
            read,
            0x00830CD8,
            0,
            [],
            registers={"ecx": 0 if use_stack else DST, "fpcw": 0x027F},
            memory=[
                (STACK, struct.pack("<16f", *non_ident)),
                (DST, struct.pack("<16f", *non_ident)),
                (0x00AF0328, struct.pack("<I", STACK)),
                (0x00A21740, struct.pack("<16f", *IDENT)),
            ],
            capture=[(target, 64)],
        )
        vectors.append({
            "useStack": use_stack,
            "initial": [float_bits(v) for v in non_ident],
            "result": [float_bits(v) for v in struct.unpack("<16f", captured[target])],
        })
    write("00830CD8.json", vectors)


def transform_translate_xyz_vectors(read):
    """0x00830B74: translates an explicit matrix or the transformation stack top by scalar (x, y, z)."""
    STACK = 0x50004400
    DST = 0x50002000
    base = (0.8, 0.2, -0.3, 0.0, -0.1, 1.1, 0.4, 0.0, 0.3, -0.4, 0.9, 0.0, 12.0, -5.0, 7.5, 1.0)
    ident = (1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0)
    vectors = []
    for use_stack, mat, delta in [
        (True, ident, (3.5, -2.25, 8.75)),
        (False, base, (0.0, 15.0, -4.5)),
        (True, base, (-10.5, 4.25, 6.125)),
    ]:
        target = STACK if use_stack else DST
        _, _, captured = run(
            read,
            0x00830B74,
            0,
            [float_bits(d) for d in delta],
            registers={"ecx": 0 if use_stack else DST, "fpcw": 0x027F},
            memory=[
                (STACK, struct.pack("<16f", *mat)),
                (DST, struct.pack("<16f", *mat)),
                (0x00AF0328, struct.pack("<I", STACK)),
            ],
            capture=[(target, 64)],
        )
        vectors.append({
            "useStack": use_stack,
            "matrix": [float_bits(v) for v in mat],
            "translation": [float_bits(v) for v in delta],
            "result": [float_bits(v) for v in struct.unpack("<16f", captured[target])],
        })
    write("00830B74.json", vectors)


def camera_viewport_apply_scale_vectors(read):
    """0x0083A5F0: copies viewport projection half-width, half-height, and aspect field to projection globals."""
    SETTINGS = 0x50002000
    vectors = []
    for half_w, half_h, near_plane in [(320.0, 240.0, 1.0), (512.0, 384.0, 2.5), (640.0, 360.0, 0.75)]:
        buf = bytearray(72)
        struct.pack_into("<f", buf, 0x08, half_w)
        struct.pack_into("<f", buf, 0x0C, half_h)
        struct.pack_into("<f", buf, 0x18, near_plane)
        _, _, captured = run(
            read,
            0x0083A5F0,
            0,
            [SETTINGS],
            registers={"fpcw": 0x027F},
            memory=[(SETTINGS, bytes(buf))],
            capture=[(0x00AF02C8, 4), (0x00AF02CC, 4), (0x00AF02D8, 4)],
        )
        vectors.append({
            "halfWidth": float_bits(half_w),
            "halfHeight": float_bits(half_h),
            "nearPlane": float_bits(near_plane),
            "globalHalfWidth": struct.unpack("<I", captured[0x00AF02C8])[0],
            "globalHalfHeight": struct.unpack("<I", captured[0x00AF02CC])[0],
            "globalNearPlane": struct.unpack("<I", captured[0x00AF02D8])[0],
        })
    write("0083A5F0.json", vectors)


def camera_viewport_apply_vectors(read):
    """0x004D4374, 0x004D434C, 0x004D4438, 0x004D46FC: updates active viewport geometry and flags."""
    SETTINGS = 0x50002000
    apply_vectors = []
    custom_vectors = []
    reset_vectors = []
    for flags_before, scale_x, scale_y, half_w, half_h, width, height, x, y, m_x, m_y, near_s, far_s in [
        (0x00000000, 1.0, 0.75, 320.0, 240.0, 640.0, 480.0, 0, 0, 0.0, 0.0, 1.0, 0.85),
        (0x00000005, 1.25, 1.5, 400.0, 300.0, 800.0, 600.0, 16, 24, 12.0, 8.0, 0.9, 0.75),
    ]:
        buf = bytearray(72)
        struct.pack_into("<f", buf, 0x08, half_w)
        struct.pack_into("<f", buf, 0x0C, half_h)
        struct.pack_into("<f", buf, 0x28, width)
        struct.pack_into("<f", buf, 0x2C, height)
        struct.pack_into("<i", buf, 0x30, x)
        struct.pack_into("<i", buf, 0x34, y)
        struct.pack_into("<f", buf, 0x38, m_x)
        struct.pack_into("<f", buf, 0x3C, m_y)
        struct.pack_into("<f", buf, 0x40, near_s)
        struct.pack_into("<f", buf, 0x44, far_s)
        mem = [
            (SETTINGS, bytes(buf)),
            (0x00A489FC, struct.pack("<I", flags_before)),
            (0x00ACC08C, struct.pack("<f", scale_x)),
            (0x00ACC090, struct.pack("<f", scale_y)),
        ]
        cap = [(0x00A48820, 72), (0x00A489FC, 4)]
        _, _, c1 = run(read, 0x004D4374, 0, [], registers={"eax": SETTINGS, "fpcw": 0x027F}, memory=mem, capture=cap)
        r2, _, c2 = run(read, 0x004D434C, 0, [SETTINGS], registers={"fpcw": 0x027F}, memory=mem, capture=cap)
        vals1 = struct.unpack("<18I", c1[0x00A48820])
        vals2 = struct.unpack("<18I", c2[0x00A48820])
        entry = {
            "flagsBefore": flags_before,
            "scaleX": float_bits(scale_x),
            "scaleY": float_bits(scale_y),
            "halfWidth": float_bits(half_w),
            "halfHeight": float_bits(half_h),
            "width": float_bits(width),
            "height": float_bits(height),
            "x": x,
            "y": y,
            "offsetX": float_bits(m_x),
            "offsetY": float_bits(m_y),
            "nearScale": float_bits(near_s),
            "farScale": float_bits(far_s),
            "flagsAfter": struct.unpack("<I", c1[0x00A489FC])[0],
            "viewport": list(vals1),
        }
        apply_vectors.append(entry)
        custom_vectors.append({
            **entry,
            "flagsAfter": struct.unpack("<I", c2[0x00A489FC])[0],
            "viewport": list(vals2),
            "result": r2,
        })

    for flags_before, dw, dh in [(0x00000405, 640, 480), (0x00000008, 1280, 720)]:
        mem = [
            (0x00A489FC, struct.pack("<I", flags_before)),
            (0x00AF0350, struct.pack("<i", dw)),
            (0x00AF0354, struct.pack("<i", dh)),
            (0x00ACC08C, struct.pack("<f", 1.0)),
            (0x00ACC090, struct.pack("<f", 1.0)),
        ]
        _, _, c3 = run(read, 0x004D4438, 0, [], registers={"fpcw": 0x027F}, memory=mem, capture=[(0x00A48820, 72), (0x00A489FC, 4)])
        reset_vectors.append({
            "flagsBefore": flags_before,
            "displayWidth": dw,
            "displayHeight": dh,
            "flagsAfter": struct.unpack("<I", c3[0x00A489FC])[0],
            "viewport": list(struct.unpack("<18I", c3[0x00A48820])),
        })

    _, _, c4 = run(read, 0x004D46FC, 0, [], registers={"fpcw": 0x027F}, memory=[], capture=[(0x00A489C0, 12)])
    aux = list(struct.unpack("<3I", c4[0x00A489C0]))

    write("004D4374.json", apply_vectors)
    write("004D434C.json", custom_vectors)
    write("004D4438.json", reset_vectors)
    write("004D46FC.json", [{"values": aux}])


def camera_viewport_reset_vectors(read):
    """0x004D471C and 0x004D4800: initializes default camera viewport, flags, and up axis."""
    vectors_471c = []
    vectors_4800 = []
    for dw, dh in [(640, 480), (1024, 768), (1280, 720)]:
        mem = [
            (0x00AF0350, struct.pack("<i", dw)),
            (0x00AF0354, struct.pack("<i", dh)),
            (0x00ACC08C, struct.pack("<f", 1.0)),
            (0x00ACC090, struct.pack("<f", 1.0)),
            (0x00A489FC, struct.pack("<I", 0xFFFFFFFF)),
            (0x00A489F4, struct.pack("<I", 0x12345678)),
            (0x00A489F8, struct.pack("<I", 99)),
            (0x00A48A44, struct.pack("<I", 7)),
            (0x00A48A34, struct.pack("<H", 1)),
            (0x00A48A40, struct.pack("<B", 0)),
        ]
        _, _, c1 = run(
            read,
            0x004D471C,
            0,
            [],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(0x00A48820, 72), (0x00A489CC, 16), (0x00A489F4, 12), (0x00A48A34, 24)],
        )
        vectors_471c.append({
            "displayWidth": dw,
            "displayHeight": dh,
            "viewport": list(struct.unpack("<18I", c1[0x00A48820])),
            "upAxis": list(struct.unpack("<3I", c1[0x00A489CC][:12])),
            "activeMode": c1[0x00A489F4][0],
            "flags": struct.unpack("<I", c1[0x00A489F4][8:12])[0],
            "snapRequested": struct.unpack("<I", c1[0x00A48A34][16:20])[0],
        })

        _, _, c2 = run(
            read,
            0x004D4800,
            0,
            [],
            registers={"fpcw": 0x027F},
            memory=mem + [(0x00A489FC, struct.pack("<I", 0))],
            capture=[
                (0x00A48820, 72),
                (0x009ACB68, 8),
                (0x00A489FC, 4),
                (0x00A48A58, 8),
                (0x00AF02C8, 20),
            ],
        )
        sw = struct.unpack("<h", c2[0x009ACB68][:2])[0]
        sh = struct.unpack("<h", c2[0x009ACB68][4:6])[0]
        db_min, db_max = struct.unpack("<2I", c2[0x00A48A58])
        hw = struct.unpack("<I", c2[0x00AF02C8][:4])[0]
        hh = struct.unpack("<I", c2[0x00AF02C8][4:8])[0]
        np_val = struct.unpack("<I", c2[0x00AF02C8][16:20])[0]
        vectors_4800.append({
            "displayWidth": dw,
            "displayHeight": dh,
            "screenWidth": sw,
            "screenHeight": sh,
            "flags": struct.unpack("<I", c2[0x00A489FC])[0],
            "viewport": list(struct.unpack("<18I", c2[0x00A48820])),
            "depthBiasMin": db_min,
            "depthBiasMax": db_max,
            "globalHalfWidth": hw,
            "globalHalfHeight": hh,
            "globalNearPlane": np_val,
        })
    write("004D471C.json", vectors_471c)
    write("004D4800.json", vectors_4800)


def camera_point_view_margin_vectors(read):
    """0x004D45E0: checks whether a world point lies inside the depth band and projected X margin."""
    STACK = 0x50004400
    PT = 0x50002000
    STUB = 0x50006000
    view_mat = (1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0)
    right_axis = (1.0, 0.0, 0.0)
    vectors = []
    # Cases: (point, minDepth, margin, projectedX, screenWidth)
    cases = [
        ((5.0, 0.0, 2.0), 100.0, 4.0, 100.0, 640),
        ((5.0, 0.0, 0.0), 100.0, 4.0, 100.0, 640),
        ((5.0, 0.0, -150.0), 100.0, 4.0, 100.0, 640),
        ((-5.0, 0.0, -50.0), 100.0, 4.0, -0.5, 640),
        ((-5.0, 0.0, -50.0), 100.0, 4.0, 0.0, 640),
        ((-5.0, 0.0, -50.0), 100.0, 4.0, 12.0, 640),
        ((5.0, 0.0, -50.0), 100.0, 4.0, 640.0, 640),
        ((5.0, 0.0, -50.0), 100.0, 4.0, 641.0, 640),
        ((0.0, 0.0, -50.0), 100.0, 4.0, 320.0, 640),
    ]
    for pt, min_depth, margin, proj_x, screen_w in cases:
        # mov eax, [esp+4]; mov dword ptr [eax], imm32; ret 0x18
        stub = b"\x8B\x44\x24\x04\xC7\x00" + struct.pack("<f", proj_x) + b"\xC2\x18\x00"
        result, _, _ = run(
            read,
            0x004D45E0,
            0,
            [PT, float_bits(min_depth), float_bits(margin)],
            registers={"fpcw": 0x027F},
            memory=[
                (STACK, struct.pack("<16f", *view_mat)),
                (0x00AF0328, struct.pack("<I", STACK)),
                (PT, struct.pack("<3f", *pt)),
                (0x00A489E8, struct.pack("<3f", *right_axis)),
                (0x009ACB68, struct.pack("<H", screen_w)),
                (0x00ACC0F0, struct.pack("<2f", 0.0, 0.0)),
                (0x00A33FC0, struct.pack("<I", STUB)),
                (STUB, stub),
            ],
        )
        vectors.append({
            "matrix": [float_bits(v) for v in view_mat],
            "rightAxis": [float_bits(v) for v in right_axis],
            "point": [float_bits(v) for v in pt],
            "minDepth": float_bits(min_depth),
            "horizontalMargin": float_bits(margin),
            "projectedX": float_bits(proj_x),
            "screenWidth": screen_w,
            "visible": result != 0,
        })
    write("004D45E0.json", vectors)


def triangle_area_2d_vectors(read):
    """0x0084C118: computes half base-times-height area of a 2D triangle defined by an edge and vertex."""
    P0 = 0x50002000
    P1 = 0x50002010
    P2 = 0x50002020
    cases = [
        ((0.0, 0.0), (10.0, 0.0), (5.0, 6.0)),
        ((0.0, 0.0), (0.0, 10.0), (4.0, 5.0)),
        ((1.0, 2.0), (1.02, -5.0), (7.5, 3.0)),
        ((-3.5, 4.25), (8.5, -1.75), (2.0, 9.0)),
        ((0.0, 0.0), (4.0, 4.0), (2.0, 2.0)),
    ]
    vectors = []
    for a, b, c in cases:
        value, _, _, _ = run_extended(
            read,
            0x0084C118,
            0,
            [P2],
            registers={"ecx": P0, "edx": P1, "fpcw": 0x027F},
            memory=[
                (P0, struct.pack("<2f", *a)),
                (P1, struct.pack("<2f", *b)),
                (P2, struct.pack("<2f", *c)),
            ],
        )
        vectors.append({
            "a": [float_bits(v) for v in a],
            "b": [float_bits(v) for v in b],
            "c": [float_bits(v) for v in c],
            "area": float_bits(value),
        })
    write("0084C118.json", vectors)


def quads_overlap_2d_vectors(read):
    """0x0084BCD0: tests 2D vertex-in-quad containment between two four-vertex quads."""
    QA = 0x50002000
    QB = 0x50002040
    big = [(0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0)]
    small_in = [(2.0, 2.0), (4.0, 2.0), (4.0, 4.0), (2.0, 4.0)]
    small_partial = [(8.0, 5.0), (14.0, 5.0), (14.0, 8.0), (8.0, 8.0)]
    small_out = [(12.0, 12.0), (15.0, 12.0), (15.0, 15.0), (12.0, 15.0)]
    rot = [(3.0, 1.0), (7.0, 4.0), (4.0, 8.0), (0.0, 5.0)]
    vectors = []
    for qa, qb in [(big, small_in), (small_in, big), (big, small_partial), (big, small_out), (big, rot), (rot, small_in)]:
        fa = [c for p in qa for c in p]
        fb = [c for p in qb for c in p]
        result, _, _ = run(
            read,
            0x0084BCD0,
            0,
            [],
            registers={"ecx": QA, "edx": QB, "fpcw": 0x027F},
            memory=[
                (QA, struct.pack("<8f", *fa)),
                (QB, struct.pack("<8f", *fb)),
            ],
        )
        vectors.append({
            "quadA": [[float_bits(c) for c in p] for p in qa],
            "quadB": [[float_bits(c) for c in p] for p in qb],
            "overlaps": result != 0,
        })
    write("0084BCD0.json", vectors)


def quads_overlap_mask_3d_vectors(read):
    """0x0084C1F4: computes the three-plane (XY, XZ, YZ) containment bitmask between two 3D quads."""
    QA = 0x50002000
    QB = 0x50002040
    q_base = [(0.0, 0.0, 0.0), (10.0, 0.0, 0.0), (10.0, 10.0, 0.0), (0.0, 10.0, 10.0)]
    q_all = [(2.0, 2.0, 2.0), (4.0, 2.0, 2.0), (4.0, 4.0, 4.0), (2.0, 4.0, 4.0)]
    q_xy_only = [(2.0, 2.0, 20.0), (4.0, 2.0, 20.0), (4.0, 4.0, 25.0), (2.0, 4.0, 25.0)]
    q_none = [(20.0, 20.0, 20.0), (22.0, 20.0, 20.0), (22.0, 22.0, 22.0), (20.0, 22.0, 22.0)]
    q_skew = [(-5.0, 1.0, 1.0), (5.0, 1.0, 3.0), (5.0, 8.0, 7.0), (-5.0, 8.0, 5.0)]
    vectors = []
    for qa, qb in [(q_base, q_all), (q_base, q_xy_only), (q_base, q_none), (q_skew, q_all)]:
        fa = [c for p in qa for c in p]
        fb = [c for p in qb for c in p]
        result, _, _ = run(
            read,
            0x0084C1F4,
            0,
            [],
            registers={"ecx": QA, "edx": QB, "fpcw": 0x027F},
            memory=[
                (QA, struct.pack("<12f", *fa)),
                (QB, struct.pack("<12f", *fb)),
            ],
        )
        vectors.append({
            "quadA": [[float_bits(c) for c in p] for p in qa],
            "quadB": [[float_bits(c) for c in p] for p in qb],
            "mask": result,
        })
    write("0084C1F4.json", vectors)


def quads_intersect_3d_vectors(read):
    """0x0084AFF4: tests whether two 3D quads overlap across edge-segment and containment checks."""
    QA = 0x50002000
    QB = 0x50002040
    q_xy = [(0.0, 0.0, 0.0), (10.0, 0.0, 0.0), (10.0, 10.0, 0.0), (0.0, 10.0, 0.0)]
    q_cross = [(2.0, 5.0, -5.0), (8.0, 5.0, -5.0), (8.0, 5.0, 5.0), (2.0, 5.0, 5.0)]
    q_skew_hit = [(-2.0, 3.0, -2.0), (12.0, 7.0, 2.0), (12.0, 9.0, 4.0), (-2.0, 5.0, 0.0)]
    q_parallel_miss = [(20.0, 0.0, 0.0), (30.0, 0.0, 0.0), (30.0, 10.0, 0.0), (20.0, 10.0, 0.0)]
    q_inside = [(2.0, 2.0, -1.0), (8.0, 2.0, 1.0), (8.0, 8.0, 1.0), (2.0, 8.0, -1.0)]
    q_z_miss = [(2.0, 2.0, 15.0), (8.0, 2.0, 15.0), (8.0, 8.0, 25.0), (2.0, 8.0, 25.0)]
    vectors = []
    for qa, qb in [(q_xy, q_cross), (q_xy, q_skew_hit), (q_xy, q_parallel_miss), (q_xy, q_inside), (q_xy, q_z_miss), (q_skew_hit, q_inside)]:
        fa = [c for p in qa for c in p]
        fb = [c for p in qb for c in p]
        result, _, _ = run(
            read,
            0x0084AFF4,
            0,
            [],
            registers={"ecx": QA, "edx": QB, "fpcw": 0x027F},
            memory=[
                (QA, struct.pack("<12f", *fa)),
                (QB, struct.pack("<12f", *fb)),
            ],
        )
        vectors.append({
            "quadA": [[float_bits(c) for c in p] for p in qa],
            "quadB": [[float_bits(c) for c in p] for p in qb],
            "intersects": result != 0,
        })
    write("0084AFF4.json", vectors)


def hexahedra_intersect_vectors(read):
    """0x00844540: tests whether two eight-corner hexahedra intersect or contain one another."""
    HA = 0x50002000
    HB = 0x50002100

    def make_box(x0, x1, y0, y1, z0, z1):
        return [
            (x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
            (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1),
        ]

    box_a = make_box(0.0, 10.0, 0.0, 10.0, 0.0, 10.0)
    box_far = make_box(20.0, 30.0, 0.0, 10.0, 0.0, 10.0)
    box_partial = make_box(5.0, 15.0, 5.0, 15.0, 5.0, 15.0)
    box_inside = make_box(2.0, 8.0, 2.0, 8.0, 2.0, 8.0)
    skew_sep = [
        (8.0, 8.0, 8.0), (14.0, 8.0, 8.0), (14.0, 14.0, 8.0), (8.0, 14.0, 8.0),
        (11.0, 11.0, 14.0), (17.0, 11.0, 14.0), (17.0, 17.0, 14.0), (11.0, 17.0, 14.0),
    ]
    skew_miss = [
        (12.0, -2.0, 0.0), (22.0, 8.0, 0.0), (20.0, 10.0, 0.0), (10.0, 0.0, 0.0),
        (12.0, -2.0, 10.0), (22.0, 8.0, 10.0), (20.0, 10.0, 10.0), (10.0, 0.0, 10.0),
    ]
    vectors = []
    for ha, hb in [(box_a, box_far), (box_a, box_partial), (box_a, box_inside), (box_inside, box_a), (box_a, skew_sep), (box_a, skew_miss), (box_a, box_a)]:
        fa = [c for p in ha for c in p]
        fb = [c for p in hb for c in p]
        result, _, _ = run(
            read,
            0x00844540,
            0,
            [HA, HB],
            registers={"fpcw": 0x027F},
            memory=[
                (HA, struct.pack("<24f", *fa)),
                (HB, struct.pack("<24f", *fb)),
            ],
        )
        vectors.append({
            "hexA": [[float_bits(c) for c in p] for p in ha],
            "hexB": [[float_bits(c) for c in p] for p in hb],
            "intersects": result != 0,
        })
    write("00844540.json", vectors)


def bezier_distance_sample_vectors(read):
    """0x007BE8EC: samples a Bezier curve using normalized parameter (frame * speed) / totalLength."""
    PTS = 0x50001000
    OUT = 0x50002000
    pts4 = [
        (0.0, 0.0, 0.0, 10.0),
        (10.0, 20.0, 5.0, 20.0),
        (30.0, 15.0, -5.0, 30.0),
        (40.0, 0.0, 10.0, 40.0),
    ]
    pts2 = [(0.0, 0.0, 0.0, 10.0), (10.0, 0.0, 0.0, 10.0)]
    pts0 = [(0.0, 0.0, 0.0, 0.0), (10.0, 0.0, 0.0, 0.0), (20.0, 0.0, 0.0, 0.0)]
    vectors = []
    cases = [
        (pts2, 1.0, 5, False),
        (pts2, 1.0, 10, False),
        (pts0, 1.0, 5, False),
        (pts4, 1.5, 0, False),
        (pts4, 1.5, 10, False),
        (pts4, 2.0, 20, False),
        (pts4, 2.0, 30, False),
        (pts4, 2.5, 10, True),
        (pts4, 2.5, 40, True),
    ]
    for pts, speed, frame, closed in cases:
        buf = bytearray(len(pts) * 16)
        for i, p in enumerate(pts):
            struct.pack_into("<4f", buf, i * 16, *p)
        eax, _, captured = run(
            read,
            0x007BE8EC,
            0,
            [PTS, len(pts), float_bits(speed), frame, 1 if closed else 0, OUT],
            registers={"fpcw": 0x027F},
            memory=[(PTS, bytes(buf)), (OUT, b"\x00" * 12), (0x00AE7F00, struct.pack("<I", 0x200))],
            capture=[(OUT, 12)],
        )
        out_vec = struct.unpack("<3f", captured[OUT])
        vectors.append({
            "controlPoints": [[float_bits(v) for v in p] for p in pts],
            "speed": float_bits(speed),
            "frame": frame,
            "closed": closed,
            "result": eax,
            "position": [float_bits(v) for v in out_vec],
        })
    write("007BE8EC.json", vectors)


def depth_clip_range_vectors(read):
    """0x0083AC80: clamps and negates near/far clip bounds into Ninja Z-clip globals."""
    vectors = []
    for near_clip, far_clip in [
        (-1.0, -65535.0),
        (0.5, -100000.0),
        (-70000.0, 5.0),
        (-12.5, -4000.25),
    ]:
        _, _, captured = run(
            read,
            0x0083AC80,
            0,
            [float_bits(near_clip), float_bits(far_clip)],
            registers={"fpcw": 0x027F},
            memory=[],
            capture=[(0x00AF0300, 8)],
        )
        far_out, near_out = struct.unpack("<2I", captured[0x00AF0300])
        vectors.append({
            "nearClip": float_bits(near_clip),
            "farClip": float_bits(far_clip),
            "expectedNear": near_out,
            "expectedFar": far_out,
        })
    write("0083AC80.json", vectors)


def _d3d_viewport_stub_memory():
    DEV = 0x50005000
    VT = 0x50005100
    STUB = 0x50006000
    vt_bytes = bytearray(0xA8)
    struct.pack_into("<I", vt_bytes, 0xA0, STUB)
    return [
        (0x00ACD528, struct.pack("<I", DEV)),
        (DEV, struct.pack("<I", VT)),
        (VT, bytes(vt_bytes)),
        (STUB, b"\x33\xC0\xC2\x08\x00"),
    ]


def device_viewport_vectors(read):
    """0x0082F2E4 and 0x0082F308: updates render rectangle and computes clamped D3D device viewport."""
    RECT_PTR = 0x50002000
    VP_ARGS = 0x50002100
    rect_vectors = []
    vp_vectors = []
    for x, y, w, h in [(0.0, 0.0, 640.0, 480.0), (16.5, 24.25, 800.0, 600.0)]:
        _, _, captured = run(
            read,
            0x0082F2E4,
            0,
            [],
            registers={"ecx": RECT_PTR, "fpcw": 0x027F},
            memory=[(RECT_PTR, struct.pack("<4f", x, y, w, h))],
            capture=[(0x00ACC0C0, 16)],
        )
        rect_vectors.append({
            "rect": [float_bits(v) for v in (x, y, w, h)],
            "result": list(struct.unpack("<4I", captured[0x00ACC0C0])),
        })
    write("0082F2E4.json", rect_vectors)

    for crop_x, crop_y, width, height, off_x, off_y, rx, ry, rw, rh in [
        (0, 0, 640, 480, 0, 0, 0.0, 0.0, 640.0, 480.0),
        (16, 20, 640, 480, 32, 40, 0.0, 0.0, 640.0, 480.0),
        (100, 80, 1280, 720, 20, 10, 50.0, 40.0, 1000.0, 600.0),
    ]:
        _, _, captured = run(
            read,
            0x0082F308,
            0,
            [],
            registers={"ecx": VP_ARGS, "fpcw": 0x027F},
            memory=_d3d_viewport_stub_memory() + [
                (VP_ARGS, struct.pack("<6i", crop_x, crop_y, width, height, off_x, off_y)),
                (0x00ACC0C0, struct.pack("<4f", rx, ry, rw, rh)),
            ],
            capture=[(0x00ACC0A0, 24), (0x00ACC0E8, 16)],
        )
        a0, a4, a8, ac, b0, b4 = struct.unpack("<6I", captured[0x00ACC0A0])
        e8, ec, f0, f4 = struct.unpack("<4I", captured[0x00ACC0E8])
        vp_vectors.append({
            "cropX": crop_x,
            "cropY": crop_y,
            "width": width,
            "height": height,
            "offsetX": off_x,
            "offsetY": off_y,
            "renderRect": [float_bits(v) for v in (rx, ry, rw, rh)],
            "deviceX": a8,
            "deviceY": ac,
            "deviceWidth": b0,
            "deviceHeight": b4,
            "scaleXBits": a0,
            "scaleYBits": a4,
            "aspectScaleXBits": e8,
            "aspectScaleYBits": ec,
            "renderOffsetXBits": f0,
            "renderOffsetYBits": f4,
        })
    write("0082F308.json", vp_vectors)


def clip_window_vectors(read):
    """0x0082AD14 and 0x004D285C: configures and resets the Ninja 2D clip window bounds."""
    RECT = 0x50002000
    vectors_ad14 = []
    for mode, sw, sh, rect in [
        (0, 640.0, 480.0, (0.0, 0.0, 20.0, 15.0)),
        (2, 640.0, 480.0, (1.0, 2.0, 10.0, 8.0)),
        (2, 640.0, 480.0, (-3.0, -2.0, 30.0, 25.0)),
    ]:
        _, _, captured = run(
            read,
            0x0082AD14,
            0,
            [mode, RECT],
            registers={"fpcw": 0x027F},
            memory=[
                (RECT, struct.pack("<4f", *rect)),
                (0x00AF02E8, struct.pack("<2f", sw, sh)),
            ],
            capture=[(0x00AF0330, 16)],
        )
        vectors_ad14.append({
            "mode": mode,
            "screenWidth": float_bits(sw),
            "screenHeight": float_bits(sh),
            "rect": [float_bits(v) for v in rect],
            "clip": list(struct.unpack("<4I", captured[0x00AF0330])),
        })
    write("0082AD14.json", vectors_ad14)

    _, _, c2 = run(
        read,
        0x004D285C,
        0,
        [],
        registers={"fpcw": 0x027F},
        memory=[
            (0x00A489FC, struct.pack("<I", 0x00000205)),
            (0x00AF02E8, struct.pack("<2f", 800.0, 600.0)),
        ],
        capture=[(0x00A489FC, 4), (0x00AF0330, 16)],
    )
    write("004D285C.json", [{
        "flagsBefore": 0x00000205,
        "screenWidth": float_bits(800.0),
        "screenHeight": float_bits(600.0),
        "flagsAfter": struct.unpack("<I", c2[0x00A489FC])[0],
        "clip": list(struct.unpack("<4I", c2[0x00AF0330])),
    }])


def viewport_save_restore_vectors(read):
    """0x004D26C4, 0x004D28A4, 0x004D2968, 0x004D2AF0: saves, resets, and restores camera viewport state."""
    base_mem = _d3d_viewport_stub_memory() + [
        (0x00AF0350, struct.pack("<2i", 800, 600)),
        (0x00A48A54, struct.pack("<I", 0)),
    ]
    _, _, c_rect = run(
        read,
        0x004D26C4,
        0,
        [],
        registers={"fpcw": 0x027F},
        memory=base_mem,
        capture=[(0x009ACB68, 8), (0x00ACC0A0, 24), (0x00ACC0C0, 16), (0x00ACC0E8, 16)],
    )
    sw = struct.unpack("<h", c_rect[0x009ACB68][:2])[0]
    sh = struct.unpack("<h", c_rect[0x009ACB68][4:6])[0]
    write("004D26C4.json", [{
        "displayWidth": 800,
        "displayHeight": 600,
        "screenWidth": sw,
        "screenHeight": sh,
        "renderRect": list(struct.unpack("<4I", c_rect[0x00ACC0C0])),
        "deviceViewport": list(struct.unpack("<6I", c_rect[0x00ACC0A0]))[2:],
        "scaleXBits": struct.unpack("<I", c_rect[0x00ACC0A0][:4])[0],
        "scaleYBits": struct.unpack("<I", c_rect[0x00ACC0A0][4:8])[0],
        "aspectScaleXBits": struct.unpack("<I", c_rect[0x00ACC0E8][:4])[0],
        "aspectScaleYBits": struct.unpack("<I", c_rect[0x00ACC0E8][4:8])[0],
    }])

    active_vp = [
        1.0, -1.0, 410.0, 300.0, 0.0, 0.0, 1.0, 1.0,
        1.0, 1.0, 800.0, 600.0, 0.0, 0.0, 20.0, 15.0, 1.0, 0.85,
    ]
    raw_vp = bytearray(72)
    struct.pack_into("<12f2i4f", raw_vp, 0,
        active_vp[0], active_vp[1], active_vp[2], active_vp[3], active_vp[4], active_vp[5],
        active_vp[6], active_vp[7], active_vp[8], active_vp[9], active_vp[10], active_vp[11],
        10, 12, active_vp[14], active_vp[15], active_vp[16], active_vp[17])
    _, _, c_save = run(
        read,
        0x004D28A4,
        0,
        [],
        registers={"fpcw": 0x027F},
        memory=base_mem + [
            (0x00A48820, bytes(raw_vp)),
            (0x00ACC0C0, struct.pack("<4f", 0.0, 0.0, 800.0, 600.0)),
            (0x00A48A34, struct.pack("<H", 1)),
        ],
        capture=[(0x00A487C0, 72), (0x00A48A34, 2), (0x00ACC0A8, 16)],
    )
    write("004D28A4.json", [{
        "displayWidth": 800,
        "displayHeight": 600,
        "activeViewport": list(struct.unpack("<18I", bytes(raw_vp))),
        "savedViewport": list(struct.unpack("<18I", c_save[0x00A487C0])),
        "viewportOffsetActive": struct.unpack("<H", c_save[0x00A48A34])[0],
        "deviceViewport": list(struct.unpack("<4I", c_save[0x00ACC0A8])),
    }])

    rest_vectors = []
    for half_w, half_h in [(400.0, 300.0), (415.0, 300.0)]:
        saved_vp = bytearray(72)
        struct.pack_into("<12f2i4f", saved_vp, 0,
            1.0, -1.0, half_w, half_h, 0.0, 0.0, 1.0, 1.0,
            1.0, 1.0, 800.0, 600.0, 0, 0, 20.0, 15.0, 1.0, 0.85)
        _, _, c_rest = run(
            read,
            0x004D2968,
            0,
            [],
            registers={"fpcw": 0x027F},
            memory=base_mem + [
                (0x00A487C0, bytes(saved_vp)),
                (0x009ACB68, struct.pack("<2I", 800, 600)),
                (0x00ACC0C0, struct.pack("<4f", 0.0, 0.0, 800.0, 600.0)),
            ],
            capture=[(0x00A48820, 72), (0x00A48A34, 2), (0x00ACC0A8, 16)],
        )
        rest_vectors.append({
            "displayWidth": 800,
            "displayHeight": 600,
            "savedHalfWidth": float_bits(half_w),
            "savedHalfHeight": float_bits(half_h),
            "savedViewport": list(struct.unpack("<18I", bytes(saved_vp))),
            "activeViewport": list(struct.unpack("<18I", c_rest[0x00A48820])),
            "viewportOffsetActive": struct.unpack("<H", c_rest[0x00A48A34])[0],
            "deviceViewport": list(struct.unpack("<4I", c_rest[0x00ACC0A8])),
        })
    write("004D2968.json", rest_vectors)

    _, _, c_rst = run(
        read,
        0x004D2AF0,
        0,
        [],
        registers={"fpcw": 0x027F},
        memory=[
            (0x00A48A34, struct.pack("<H", 1)),
            (0x00A489F4, struct.pack("<I", 0x12345678)),
            (0x00A489F8, struct.pack("<I", 99)),
            (0x00A489FC, struct.pack("<I", 0xFFFFFFFF)),
        ],
        capture=[(0x00A489F4, 12), (0x00A48A34, 2)],
    )
    write("004D2AF0.json", [{
        "viewportOffsetActive": struct.unpack("<H", c_rst[0x00A48A34])[0],
        "activeMode": c_rst[0x00A489F4][0],
        "previousMode": c_rst[0x00A489F4][1],
        "flags": struct.unpack("<I", c_rst[0x00A489F4][8:12])[0],
    }])


def camera_keyframe_recorder_vectors(read):
    """0x004D5248 and 0x004D5150: records current camera eye/target and aligns orbit mode to a recorded keyframe."""
    REC = 0x50001000
    BUF = 0x50002000
    CTRL = 0x50003000
    ORBIT = 0x50003400

    rec_vectors = []
    for cursor, eye, target in [
        (0, (10.0, 20.0, -30.0), (0.0, 5.0, 0.0)),
        (5, (-45.5, 12.25, 80.75), (-40.0, 10.0, 60.0)),
        (128, (1.0, 2.0, 3.0), (4.0, 5.0, 6.0)),
    ]:
        rec = bytearray(80)
        struct.pack_into("<i", rec, 0x44, cursor)
        ctrl = bytearray(CAMERA_SIZE)
        struct.pack_into("<3f", ctrl, 376, *eye)
        struct.pack_into("<3f", ctrl, 388, *target)
        buf = bytearray(128 * 28)
        _, _, cap = run(
            read,
            0x004D5248,
            0,
            [],
            registers={"ecx": REC, "fpcw": 0x027F},
            memory=[
                (REC, bytes(rec)),
                (CTRL, bytes(ctrl)),
                (BUF, bytes(buf)),
                (0x00A48A54, struct.pack("<I", CTRL)),
                (0x00A48A74, struct.pack("<I", BUF)),
            ],
            capture=[(BUF, 128 * 28)],
        )
        slot_off = min(cursor, 127) * 28
        occ, ex, ey, ez, tx, ty, tz = struct.unpack_from("<i6f", cap[BUF], slot_off)
        rec_vectors.append({
            "cursor": cursor,
            "eye": [float_bits(v) for v in eye],
            "target": [float_bits(v) for v in target],
            "occupied": occ != 0,
            "storedEye": [float_bits(ex), float_bits(ey), float_bits(ez)],
            "storedTarget": [float_bits(tx), float_bits(ty), float_bits(tz)],
        })
    write("004D5248.json", rec_vectors)

    preview_vectors = []
    for cursor, count, eye, target in [
        (0, 3, (0.0, 10.0, 40.0), (0.0, 0.0, 0.0)),
        (2, 5, (30.0, 20.0, -10.0), (-5.0, 2.0, 15.0)),
        (5, 3, (10.0, 10.0, 10.0), (0.0, 0.0, 0.0)),
        (-1, 3, (10.0, 10.0, 10.0), (0.0, 0.0, 0.0)),
    ]:
        rec = bytearray(80)
        struct.pack_into("<2i", rec, 0x44, cursor, count)
        buf = bytearray(128 * 28)
        if 0 <= cursor < 128:
            struct.pack_into("<i6f", buf, cursor * 28, 1, *eye, *target)
        orbit = bytearray(128)
        _, _, cap = run(
            read,
            0x004D5150,
            0,
            [],
            registers={"ecx": REC, "fpcw": 0x027F},
            memory=[
                (REC, bytes(rec)),
                (BUF, bytes(buf)),
                (ORBIT, bytes(orbit)),
                (0x00A48A74, struct.pack("<I", BUF)),
                (0x00A48A18, struct.pack("<I", ORBIT)),
                (0x00AE7F00, struct.pack("<I", 0x200)),
            ],
            capture=[(ORBIT, 128), (REC, 80)],
        )
        pitch = struct.unpack_from("<i", cap[ORBIT], 0x2C)[0]
        yaw = struct.unpack_from("<i", cap[ORBIT], 0x30)[0]
        dist = struct.unpack_from("<I", cap[ORBIT], 0x6C)[0]
        preview_vectors.append({
            "cursor": cursor,
            "count": count,
            "eye": [float_bits(v) for v in eye],
            "target": [float_bits(v) for v in target],
            "expectedApplied": 0 <= cursor < count,
            "pitchAngle": pitch,
            "yawAngle": yaw,
            "distance": dist,
        })
    write("004D5150.json", preview_vectors)


def camera_apply_inverse_view_vectors(read):
    """0x004D4564: multiplies the top of the transformation stack by the global inverse view matrix."""
    STACK = 0x50004400
    inv_view = (0.8, 0.0, -0.6, 0.0, 0.0, 1.0, 0.0, 0.0, 0.6, 0.0, 0.8, 0.0, 12.0, 4.0, -8.0, 1.0)
    top = (1.0, 0.5, 0.0, 0.0, -0.5, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 2.0, -3.0, 5.0, 1.0)
    _, _, captured = run(
        read,
        0x004D4564,
        0,
        [],
        registers={"fpcw": 0x027F},
        memory=[
            (STACK, struct.pack("<16f", *top) + b"\x00" * 192),
            (0x00A48980, struct.pack("<16f", *inv_view)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
        ],
        capture=[(STACK, 64)],
    )
    vectors = [{
        "stackTop": [float_bits(v) for v in top],
        "inverseView": [float_bits(v) for v in inv_view],
        "result": [float_bits(v) for v in struct.unpack("<16f", captured[STACK])],
    }]
    write("004D4564.json", vectors)


def camera_inverse_view_transform_point_vectors(read):
    """0x004D4574: pushes stack copy, applies global inverse view matrix, transforms a point, and pops."""
    STACK = 0x50004400
    SRC = 0x50002000
    DST = 0x50002020
    inv_view = (0.8, 0.0, -0.6, 0.0, 0.0, 1.0, 0.0, 0.0, 0.6, 0.0, 0.8, 0.0, 12.0, 4.0, -8.0, 1.0)
    top = (1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 2.0, -3.0, 5.0, 1.0)
    src = (3.0, -2.0, 7.0)
    _, _, captured = run(
        read,
        0x004D4574,
        0,
        [SRC, DST],
        registers={"fpcw": 0x027F},
        memory=[
            (STACK, struct.pack("<16f", *top) + b"\x00" * 256),
            (SRC, struct.pack("<3f", *src)),
            (DST, b"\x00" * 12),
            (0x00A48980, struct.pack("<16f", *inv_view)),
            (0x00AF0328, struct.pack("<I", STACK)),
            (0x00AF0380, struct.pack("<I", 128)),
            (0x00AF0384, struct.pack("<I", 0)),
        ],
        capture=[(DST, 12)],
    )
    vectors = [{
        "stackTop": [float_bits(v) for v in top],
        "inverseView": [float_bits(v) for v in inv_view],
        "point": [float_bits(v) for v in src],
        "result": [float_bits(v) for v in struct.unpack("<3f", captured[DST])],
    }]
    write("004D4574.json", vectors)


def transform_matrix_point_vectors(read):
    """0x00830AA0: transforms a 3D point by an explicit matrix or current transformation stack top."""
    STACK = 0x50004400
    MAT = 0x50001800
    SRC = 0x50002000
    DST = 0x50002020
    mat = (0.5, -0.25, 0.75, 0.0, 0.125, 1.5, -0.5, 0.0, -0.75, 0.25, 0.875, 0.0, -12.0, 8.5, 4.25, 1.0)
    pt = (2.0, -4.0, 6.0)
    vectors = []
    for use_stack in [False, True]:
        _, _, captured = run(
            read,
            0x00830AA0,
            0,
            [DST],
            registers={"ecx": 0 if use_stack else MAT, "edx": SRC, "fpcw": 0x027F},
            memory=[
                (STACK, struct.pack("<16f", *mat)),
                (MAT, struct.pack("<16f", *mat)),
                (SRC, struct.pack("<3f", *pt)),
                (DST, b"\x00" * 12),
                (0x00AF0328, struct.pack("<I", STACK)),
            ],
            capture=[(DST, 12)],
        )
        vectors.append({
            "useStack": use_stack,
            "matrix": [float_bits(v) for v in mat],
            "point": [float_bits(v) for v in pt],
            "result": [float_bits(v) for v in struct.unpack("<3f", captured[DST])],
        })
    write("00830AA0.json", vectors)


def camera_orbit_align_vectors(read):
    """0x004D5188: computes orbit distance, pitch, and yaw angles from an eye and target pair."""
    OBJ = 0x50001000
    ORBIT = 0x50001800
    EYE = 0x50002000
    TGT = 0x50002020
    vectors = []
    for eye, tgt in [
        ((0.0, 20.0, 40.0), (0.0, 10.0, 0.0)),
        ((15.0, 35.0, -25.0), (-5.0, 10.0, 5.0)),
        ((-30.0, 14.0, 12.0), (10.0, 12.0, -10.0)),
        ((-5.0, 8.0, 20.0), (5.0, 15.0, -20.0)),
    ]:
        orbit = bytearray(128)
        _, _, captured = run(
            read,
            0x004D5188,
            0,
            [EYE, TGT],
            registers={"ecx": OBJ, "fpcw": 0x027F},
            memory=[
                (OBJ, b"\x00" * 64),
                (ORBIT, bytes(orbit)),
                (EYE, struct.pack("<3f", *eye)),
                (TGT, struct.pack("<3f", *tgt)),
                (0x00A48A18, struct.pack("<I", ORBIT)),
                (0x00AE7F00, struct.pack("<I", 1)),
            ],
            capture=[(ORBIT, 128)],
        )
        out = captured[ORBIT]
        vectors.append({
            "eye": [float_bits(v) for v in eye],
            "target": [float_bits(v) for v in tgt],
            "distance": float_bits(struct.unpack_from("<f", out, 0x6C)[0]),
            "pitchAngle": struct.unpack_from("<i", out, 0x2C)[0],
            "yawAngle": struct.unpack_from("<i", out, 0x30)[0],
        })
    write("004D5188.json", vectors)


def transform_rotate_euler_vectors(read):
    """0x0082DF5C: rotates an explicit matrix or the stack top by Z, Y, then X 16-bit turn angles."""
    STACK = 0x50004800
    MAT = 0x50001800
    initial = (
        0.5, -0.25, 0.75, 0.0,
        0.125, 1.5, -0.5, 0.0,
        -0.75, 0.25, 0.875, 0.0,
        -12.0, 8.5, 4.25, 1.0,
    )
    vectors = []
    for use_stack, ax, ay, az in [
        (False, 0x1234, 0x2345, 0x3456),
        (True, -0x0815, 0x4000, -0x1999),
        (False, 0, 0x2000, 0),
        (True, 0x1000, 0, 0x2800),
    ]:
        target_addr = STACK if use_stack else MAT
        _, _, captured = run(
            read,
            0x0082DF5C,
            8,
            [ay & 0xFFFFFFFF, az & 0xFFFFFFFF],
            registers={
                "ecx": 0 if use_stack else MAT,
                "edx": ax & 0xFFFFFFFF,
                "fpcw": 0x027F,
            },
            memory=[
                (STACK, struct.pack("<16f", *initial)),
                (MAT, struct.pack("<16f", *initial)),
                (0x00AF0328, struct.pack("<I", STACK)),
            ],
            capture=[(target_addr, 64)],
        )
        vectors.append({
            "useStack": use_stack,
            "initial": [float_bits(v) for v in initial],
            "xAngle": ax,
            "yAngle": ay,
            "zAngle": az,
            "expected": [float_bits(v) for v in struct.unpack("<16f", captured[target_addr])],
        })
    write("0082DF5C.json", vectors)


def transform_pre_multiply_current_vectors(read):
    """0x0083BA24: pre-multiplies the active matrix stack top by a supplied matrix."""
    STACK = 0x50004800
    LEFT = 0x50001800
    current = (
        1.0, 0.25, -0.5, 0.0,
        -0.5, 1.25, 0.125, 0.0,
        0.75, -0.25, 0.875, 0.0,
        3.5, -7.25, 11.0, 1.0,
    )
    cases = [
        (
            0.5, -0.25, 0.75, 0.0,
            0.125, 1.5, -0.5, 0.0,
            -0.75, 0.25, 0.875, 0.0,
            -12.0, 8.5, 4.25, 1.0,
        ),
        (
            1.0, 0.0, 0.0, 0.0,
            0.0, 0.0, -1.0, 0.0,
            0.0, 1.0, 0.0, 0.0,
            0.0, 0.0, 0.0, 1.0,
        ),
    ]
    vectors = []
    for left in cases:
        _, _, captured = run(
            read,
            0x0083BA24,
            0,
            [LEFT],
            registers={"fpcw": 0x027F},
            memory=[
                (STACK, struct.pack("<16f", *current)),
                (LEFT, struct.pack("<16f", *left)),
                (0x00AF0328, struct.pack("<I", STACK)),
            ],
            capture=[(STACK, 64)],
        )
        vectors.append({
            "current": [float_bits(v) for v in current],
            "left": [float_bits(v) for v in left],
            "expected": [float_bits(v) for v in struct.unpack("<16f", captured[STACK])],
        })
    write("0083BA24.json", vectors)


def transform_mirror_plane_vectors(read):
    """0x0083B47C: reflects a matrix across an arbitrary point/normal plane."""
    STACK = 0x50004800
    MAT = 0x50001800
    PLANE = 0x50002000
    initial = (
        0.5, -0.25, 0.75, 0.0,
        0.125, 1.5, -0.5, 0.0,
        -0.75, 0.25, 0.875, 0.0,
        -12.0, 8.5, 4.25, 1.0,
    )
    vectors = []
    for use_stack, point, normal in [
        (False, (10.0, -5.0, 3.0), (0.6, 0.8, 0.0)),
        (True, (-4.0, 2.5, 8.0), (-0.5, 0.5, 0.70710677)),
        (False, (0.0, 12.0, -6.0), (0.0, -1.0, 0.1)),
        (True, (3.0, -1.0, 2.0), (0.0, 0.0, 1.0)),
    ]:
        target_addr = STACK if use_stack else MAT
        _, _, captured = run(
            read,
            0x0083B47C,
            0,
            [],
            registers={"ecx": 0 if use_stack else MAT, "edx": PLANE, "fpcw": 0x027F},
            memory=[
                (STACK, struct.pack("<16f", *initial)),
                (MAT, struct.pack("<16f", *initial)),
                (PLANE, struct.pack("<6f", *point, *normal)),
                (0x00AF0328, struct.pack("<I", STACK)),
                (0x00AE7F00, struct.pack("<I", 0x200)),
            ],
            capture=[(target_addr, 64)],
        )
        vectors.append({
            "useStack": use_stack,
            "initial": [float_bits(v) for v in initial],
            "point": [float_bits(v) for v in point],
            "normal": [float_bits(v) for v in normal],
            "expected": [float_bits(v) for v in struct.unpack("<16f", captured[target_addr])],
        })
    write("0083B47C.json", vectors)


def transform_reset_mirrored_basis_vectors(read):
    """0x0084AF0C: initializes the transformation stack base to the X/Y-negated identity matrix."""
    STACK = 0x50004800
    vectors = []
    for capacity in [16, 128]:
        _, _, captured = run(
            read,
            0x0084AF0C,
            0,
            [STACK, capacity],
            registers={"fpcw": 0x027F},
            memory=[
                (STACK, b"\x00" * 64),
                (0x00AEB494, struct.pack("<I", 9)),
                (0x00AF0384, struct.pack("<I", 0)),
            ],
            capture=[
                (STACK, 64),
                (0x00AEB494, 4),
                (0x00AF0328, 4),
                (0x00AF032C, 4),
                (0x00AF0380, 4),
                (0x00AF0384, 4),
            ],
        )
        vectors.append({
            "capacity": capacity,
            "matrix": [float_bits(v) for v in struct.unpack("<16f", captured[STACK])],
            "depth": struct.unpack("<i", captured[0x00AEB494])[0],
            "initialized": struct.unpack("<I", captured[0x00AF0384])[0],
            "capacityOut": struct.unpack("<i", captured[0x00AF0380])[0],
            "sameBaseAndCurrent": captured[0x00AF0328] == captured[0x00AF032C],
        })
    write("0084AF0C.json", vectors)


def camera_view_default_vectors(read):
    """0x0083A57C: initializes a 64-byte Ninja camera view block to shipped defaults."""
    VIEW = 0x50001800
    _, _, captured = run(
        read,
        0x0083A57C,
        0,
        [VIEW],
        registers={"fpcw": 0x027F},
        memory=[(VIEW, b"\xAA" * 64)],
        capture=[(VIEW, 64)],
    )
    write("0083A57C.json", [{
        "words": list(struct.unpack("<16I", captured[VIEW])),
    }])


def camera_screen_viewport_init_vectors(read):
    """0x004D2774: resets screen viewport dimensions, rects, clip bounds, camera view, and stack identity."""
    STACK = 0x50004800
    vectors = []
    for w, h in [(640, 480), (800, 600), (1280, 720)]:
        _, _, captured = run(
            read,
            0x004D2774,
            0,
            [],
            registers={"fpcw": 0x027F},
            memory=_d3d_viewport_stub_memory() + [
                (0x00AF0350, struct.pack("<2i", w, h)),
                (0x00A48A54, struct.pack("<I", 0)),
                (STACK, struct.pack("<16f", *[float(i + 2) for i in range(16)])),
                (0x00AF0328, struct.pack("<I", STACK)),
                (0x00A48A38, struct.pack("<H", 7)),
                (0x00A48A48, struct.pack("<H", 8)),
                (0x00A48A4C, struct.pack("<H", 9)),
            ],
            capture=[
                (0x009ACB68, 8),
                (0x00A48780, 64),
                (0x00ACC0C0, 16),
                (0x00AF0330, 16),
                (0x00AF02E8, 8),
                (0x00AF02C8, 8),
                (0x00AF02D8, 4),
                (0x00A48A58, 8),
                (0x00A48A38, 2),
                (0x00A48A48, 6),
                (STACK, 64),
            ],
        )
        sw = struct.unpack("<h", captured[0x009ACB68][:2])[0]
        sh = struct.unpack("<h", captured[0x009ACB68][4:6])[0]
        db_min, db_max = struct.unpack("<2I", captured[0x00A48A58])
        vectors.append({
            "displayWidth": w,
            "displayHeight": h,
            "screenWidth": sw,
            "screenHeight": sh,
            "cropState": struct.unpack("<H", captured[0x00A48A38])[0],
            "cropY": struct.unpack("<H", captured[0x00A48A48][:2])[0],
            "cropX": struct.unpack("<H", captured[0x00A48A48][4:6])[0],
            "globalEyeBits": list(struct.unpack("<3I", captured[0x00A48780][:12])),
            "globalForwardBits": list(struct.unpack("<3I", captured[0x00A48780][12:24])),
            "renderRect": list(struct.unpack("<4I", captured[0x00ACC0C0])),
            "clip": list(struct.unpack("<4I", captured[0x00AF0330])),
            "screenFloatBits": list(struct.unpack("<2I", captured[0x00AF02E8])),
            "projectionHalfBits": list(struct.unpack("<2I", captured[0x00AF02C8])),
            "projectionNearBits": struct.unpack("<I", captured[0x00AF02D8])[0],
            "depthBiasMinBits": db_min,
            "depthBiasMaxBits": db_max,
            "stackMatrix": list(struct.unpack("<16I", captured[STACK])),
        })
    write("004D2774.json", vectors)


def locate_keyframes_16_vectors(read):
    """0x0084AD80: binary searches an unsigned 16-bit frame keyframe table and returns blend fraction."""
    ENTRIES = 0x50001800
    OUT_LOWER = 0x50002000
    OUT_UPPER = 0x50002004
    OUT_FRAC = 0x50002008
    vectors = []
    for frames, query in [
        ([0, 10, 25, 60], 0.0),
        ([0, 10, 25, 60], 17.5),
        ([0, 10, 25, 60], 60.0),
        ([0, 10, 25, 60], 75.25),
        ([5], 9.5),
        ([0, 0, 10], 0.5),
    ]:
        buf = bytearray(len(frames) * 8)
        for idx, fr in enumerate(frames):
            struct.pack_into("<H", buf, idx * 8, fr)
        _, _, captured = run(
            read,
            0x0084AD80,
            16,
            [float_bits(query), OUT_LOWER, OUT_UPPER, OUT_FRAC],
            registers={"ecx": ENTRIES, "edx": len(frames), "fpcw": 0x027F},
            memory=[
                (ENTRIES, bytes(buf)),
                (OUT_LOWER, b"\x00" * 4),
                (OUT_UPPER, b"\x00" * 4),
                (OUT_FRAC, b"\x00" * 4),
            ],
            capture=[(OUT_LOWER, 4), (OUT_UPPER, 4), (OUT_FRAC, 4)],
        )
        lo_ptr = struct.unpack("<I", captured[OUT_LOWER])[0]
        hi_ptr = struct.unpack("<I", captured[OUT_UPPER])[0]
        vectors.append({
            "frames": frames,
            "query": float_bits(query),
            "lowerIndex": (lo_ptr - ENTRIES) // 8,
            "upperIndex": (hi_ptr - ENTRIES) // 8,
            "fractionBits": struct.unpack("<I", captured[OUT_FRAC])[0],
        })
    write("0084AD80.json", vectors)


def ninja_color_apply_ambient_vectors(read):
    """0x0084A544: enables ambient material override flag and packs ARGB ambient color."""
    vectors = []
    for flags_in, ambient in [
        (0, (1.0, 0.5, 0.25, 0.0)),
        (2, (0.75, 1.0, 0.0, 0.125)),
    ]:
        _, _, captured = run(
            read,
            0x0084A544,
            0,
            [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00AE7784, struct.pack("<I", flags_in)),
                (0x00AE7788, struct.pack("<I", 0)),
                (0x00AF0370, struct.pack("<4f", *ambient)),
            ],
            capture=[(0x00AE7784, 8)],
        )
        flags_out, packed_out = struct.unpack("<2I", captured[0x00AE7784])
        vectors.append({
            "flagsIn": flags_in,
            "ambient": [float_bits(v) for v in ambient],
            "flagsOut": flags_out,
            "packedColor": packed_out,
        })
    write("0084A544.json", vectors)


def ninja_color_resolve_vectors(read):
    """0x0084A338: applies ambient color modulation and updates render alpha flag."""
    vectors = []
    for color_flags, render_flags, ambient, color in [
        (0, 0x400, (0.0, 0.0, 0.0, 0.0), 0xFF804020),
        (0, 0, (0.0, 0.0, 0.0, 0.0), 0x80804020),
        (2, 0x400, (0.25, -0.5, 0.5, 1.0), 0x80C08040),
        (1, 0, (1.0, 1.0, 1.0, 1.0), 0xFF102030),
        (3, 0x400, (0.5, 0.5, 0.5, 0.5), 0x7F102030),
    ]:
        _, _, captured = run(
            read,
            0x0084A338,
            4,
            [0],
            registers={"edx": color, "fpcw": 0x027F},
            memory=[
                (0x00AE7784, struct.pack("<2I", color_flags, 0xCAFEBABE)),
                (0x00ACD538, struct.pack("<I", render_flags)),
                (0x00AF0370, struct.pack("<4f", *ambient)),
            ],
            capture=[(0x00AE7788, 4), (0x00ACD538, 4)],
        )
        vectors.append({
            "colorFlags": color_flags,
            "renderFlagsIn": render_flags,
            "ambient": [float_bits(v) for v in ambient],
            "color": color,
            "packedColorOut": struct.unpack("<I", captured[0x00AE7788])[0],
            "renderFlagsOut": struct.unpack("<I", captured[0x00ACD538])[0],
        })
    write("0084A338.json", vectors)


def ninja_quaternion_euler_vectors(read):
    """0x00846FAC and 0x00847074: converts 16-bit Euler angles into Ninja quaternions."""
    ANGLES = 0x50001800
    QUAT = 0x50002000
    angle_sets = [
        (0, 0, 0),
        (0x2000, -0x1500, 0x3800),
        (-0x4000, 0x1234, -0x0900),
        (0x7FFF, -0x3333, 0x4001),
    ]
    for ea, filename in [(0x00846FAC, "00846FAC.json"), (0x00847074, "00847074.json")]:
        vectors = []
        for ax, ay, az in angle_sets:
            _, _, captured = run(
                read,
                ea,
                0,
                [ANGLES, QUAT],
                registers={"fpcw": 0x027F},
                memory=[
                    (ANGLES, struct.pack("<3i", ax, ay, az)),
                    (QUAT, b"\x00" * 16),
                ],
                capture=[(QUAT, 16)],
            )
            w, x, y, z = struct.unpack("<4f", captured[QUAT])
            vectors.append({
                "xAngle": ax,
                "yAngle": ay,
                "zAngle": az,
                "w": float_bits(w),
                "x": float_bits(x),
                "y": float_bits(y),
                "z": float_bits(z),
            })
        write(filename, vectors)


def ninja_vertex_transform_vectors(read):
    """0x00845494..0x00846CCC: transforms Ninja chunk vertex lists into the 32-byte vertex scratch buffer."""
    CHUNK = 0x50001000
    VBUF = 0x50002000
    # 3x4 view-space transform stored in AE6EE0..AE6F1B (rows col0, col1, col2, col3 / translation at +0x30).
    # Note: AE6EE0..AE6EE8 = col0, AE6EF0..AE6EF8 = col1, AE6F00..AE6F08 = col2, AE6F10..AE6F18 = trans.
    mat16 = (
        0.5, -0.25, 0.75, 0.0,
        0.125, 1.25, -0.5, 0.0,
        -0.75, 0.5, 0.875, 0.0,
        -10.0, 4.5, 22.25, 1.0,
    )
    ambient = (0.25, -0.2, 0.35, 0.5)  # A, R, G, B at AF0370..AF037C

    def run_vlist(ea, header_flags, index_offset, count, payload, seed_verts=None, init_max=0, init_rflags=0x400):
        vbuf_init = bytearray(16 * 32)
        if seed_verts:
            for idx, vals in enumerate(seed_verts):
                struct.pack_into("<6f2I", vbuf_init, idx * 32, *vals)
        else:
            for idx in range(16):
                struct.pack_into("<6f2I", vbuf_init, idx * 32, 0.5, -1.0, 2.0, 0.1, 0.2, 0.3, 0x11223344, 0x55667788)

        chunk = struct.pack("<2I", header_flags, (count << 16) | index_offset) + payload
        _, _, captured = run(
            read,
            ea,
            0,
            [CHUNK],
            registers={"fpcw": 0x027F},
            memory=[
                (CHUNK, chunk),
                (VBUF, bytes(vbuf_init)),
                (0x00ACD534, struct.pack("<I", VBUF)),
                (0x00ACD530, struct.pack("<I", init_max)),
                (0x00ACD538, struct.pack("<I", init_rflags)),
                (0x00AE6EE0, struct.pack("<16f", *mat16)),
                (0x00AF0370, struct.pack("<4f", *ambient)),
            ],
            capture=[
                (VBUF, 8 * 32),
                (0x00ACD530, 4),
                (0x00ACD538, 4),
            ],
        )
        out_words = list(struct.unpack("<64I", captured[VBUF]))
        return {
            "headerFlags": header_flags,
            "indexOffset": index_offset,
            "count": count,
            "initMax": init_max,
            "initRenderFlags": init_rflags,
            "matrix": [float_bits(v) for v in mat16],
            "ambient": [float_bits(v) for v in ambient],
            "payloadWords": list(struct.unpack(f"<{len(payload) // 4}I", payload)),
            "initialVertexWords": list(struct.unpack("<64I", vbuf_init[: 8 * 32])),
            "expectedVertexWords": out_words,
            "expectedMaxCount": struct.unpack("<i", captured[0x00ACD530])[0],
            "expectedRenderFlags": struct.unpack("<I", captured[0x00ACD538])[0],
        }

    p_pos_16 = (
        struct.pack("<3fI", 1.5, -2.5, 4.0, 0x80204060)
        + struct.pack("<3fI", -3.0, 6.25, -1.5, 0xFFAABBCC)
    )
    p_pos_24 = (
        struct.pack("<3f3f", 1.5, -2.5, 4.0, 0.25, 0.5, -0.75)
        + struct.pack("<3f3f", -3.0, 6.25, -1.5, -0.5, 0.125, 0.875)
    )
    p_pos_28 = (
        struct.pack("<3f3fI", 1.5, -2.5, 4.0, 0.25, 0.5, -0.75, 0x80204060)
        + struct.pack("<3f3fI", -3.0, 6.25, -1.5, -0.5, 0.125, 0.875, 0xFF90A0B0)
    )
    p_nf_28 = (
        struct.pack("<3f3fI", 1.5, -2.5, 4.0, 0.25, 0.5, -0.75, (128 << 16) | 1)
        + struct.pack("<3f3fI", -3.0, 6.25, -1.5, -0.5, 0.125, 0.875, (255 << 16) | 3)
    )

    simple_specs = [
        (0x00846A24, "00846A24.json", p_pos_16),
        (0x00846B04, "00846B04.json", p_pos_24),
        (0x00846BE4, "00846BE4.json", p_pos_28),
        (0x00845494, "00845494.json", p_pos_16),
        (0x00845578, "00845578.json", p_pos_24),
        (0x008456CC, "008456CC.json", p_pos_28),
        (0x00845C84, "00845C84.json", p_pos_16),
        (0x00845ED4, "00845ED4.json", p_pos_24),
        (0x00846164, "00846164.json", p_pos_28),
    ]
    for ea, filename, payload in simple_specs:
        write(filename, [
            run_vlist(ea, 0, 1, 2, payload, init_max=0, init_rflags=0xF00),
            run_vlist(ea, 0, 2, 2, payload, init_max=6, init_rflags=0x100),
        ])

    for ea, filename in [
        (0x00846CCC, "00846CCC.json"),
        (0x00845820, "00845820.json"),
        (0x0084641C, "0084641C.json"),
    ]:
        write(filename, [
            run_vlist(ea, 0x000, 0, 2, p_nf_28, init_max=0, init_rflags=0x900),
            run_vlist(ea, 0x100, 1, 2, p_nf_28, init_max=5, init_rflags=0xF00),
            run_vlist(ea, 0x200, 1, 2, p_nf_28, init_max=2, init_rflags=0x900),
        ])


def ninja_strip_expander_vectors(read):
    """0x00847E00..0x0084A15C: expands Ninja strip chunks into 12..36-byte primitive buffers."""
    DEV = 0x50000100
    VTBL = 0x50000200
    STUB = 0x50000400
    CHUNK = 0x50001000
    VBUF = 0x50002000
    DRAWBUF = 0x50003000

    # IDirect3DDevice8::DrawPrimitiveUP at +0x120: ret 0x14 (5 args)
    vtbl_bytes = bytearray(0x130)
    struct.pack_into("<I", vtbl_bytes, 0x120, STUB)
    d3d_mem = [
        (DEV, struct.pack("<I", VTBL)),
        (VTBL, bytes(vtbl_bytes)),
        (STUB, b"\xC2\x14\x00"),
        (0x00ACD528, struct.pack("<I", DEV)),
        (0x00ACD52C, struct.pack("<I", DRAWBUF)),
        (0x00ACD534, struct.pack("<I", VBUF)),
    ]

    scratch_verts = [
        (1.0, 2.0, 3.0, 0.0, 1.0, 0.0, 0x11223344, 0),
        (-2.5, 4.0, -1.5, 0.5, 0.5, -0.70710677, 0x55667788, 0),
        (5.0, -3.25, 2.5, -0.5, 0.25, 0.8291562, 0x99AABBCC, 0),
        (0.25, 1.5, -6.0, 0.0, 0.0, 1.0, 0xDDEEFF00, 0),
    ]
    vbuf_bytes = b"".join(struct.pack("<6f2I", *v) for v in scratch_verts)
    scratch_words = list(struct.unpack(f"<{len(vbuf_bytes) // 4}I", vbuf_bytes))
    packed_color = 0x80ABCDEF
    diffuse_color = 0xFF123456

    # Strip data:
    # Case 1 (has_uv=True): userOffset=1 (header 0x4001 -> stripCount=1, userOffset=1 -> extra=4 bytes -> stride=8 bytes after vertex 1)
    #   strip[0] = -4 (4 verts, 2 tris)
    #   v0=(1, 128, -64), v1=(0, 255, 512), v2=(2, 64, 192, 0x7777), v3=(3, -128, 1024, 0x8888)
    chunk_uv = (
        struct.pack("<HHH", 0x0041, 0, 0x4001)
        + struct.pack("<h", -4)
        + struct.pack("<Hhh", 1, 128, -64)
        + struct.pack("<Hhh", 0, 255, 512)
        + struct.pack("<HhhH", 2, 64, 192, 0x7777)
        + struct.pack("<HhhH", 3, -128, 1024, 0x8888)
    )
    # Case 2 (has_uv=False): userOffset=1 (header 0x4001), 4 verts, v0=1, v1=0, v2=(2, 0x7777), v3=(3, 0x8888)
    chunk_nouv = (
        struct.pack("<HHH", 0x0040, 0, 0x4001)
        + struct.pack("<h", -4)
        + struct.pack("<HH", 1, 0)
        + struct.pack("<HH", 2, 0x7777)
        + struct.pack("<HH", 3, 0x8888)
    )
    # Case 3 (2 strips with userOffset=0 to confirm second strip draw output matches)
    chunk_uv_2strip = (
        struct.pack("<HHH", 0x0041, 0, 0x0002)
        + struct.pack("<hHhhHhhHhh", 3, 0, 10, 20, 1, 30, 40, 2, 50, 60)
        + struct.pack("<hHhhHhhHhh", -3, 3, -10, 255, 1, 0, 128, 0, 512, -256)
    )
    chunk_nouv_2strip = (
        struct.pack("<HHH", 0x0040, 0, 0x0002)
        + struct.pack("<hHHH", 3, 0, 1, 2)
        + struct.pack("<hHHH", -3, 3, 1, 0)
    )

    specs = [
        (0x00847E00, True, True, 36),
        (0x00847FB4, True, True, 36),
        (0x00848168, False, False, 16),
        (0x00848268, True, False, 24),
        (0x008483E0, True, False, 24),
        (0x00848558, False, True, 28),
        (0x00848698, True, True, 36),
        (0x0084884C, True, True, 36),
        (0x00848B00, True, False, 24),
        (0x00848C74, True, False, 24),
        (0x00848DE8, False, True, 28),
        (0x00848F24, True, True, 36),
        (0x008490D8, True, True, 36),
        (0x0084928C, False, False, 16),
        (0x0084938C, True, False, 24),
        (0x00849504, True, False, 24),
        (0x0084967C, False, True, 28),
        (0x008497B8, True, True, 36),
        (0x0084996C, True, True, 36),
        (0x00849B20, False, False, 16),
        (0x00849C20, True, False, 24),
        (0x00849D98, True, False, 24),
        (0x00849F10, False, False, 12),
        (0x00849FFC, True, False, 20),
        (0x0084A15C, True, False, 20),
    ]

    for ea, has_uv, _, stride in specs:
        vectors = []
        cases = [
            (4, chunk_uv if has_uv else chunk_nouv),
            (3, chunk_uv_2strip if has_uv else chunk_nouv_2strip),
        ]
        for expected_verts, chunk_bytes in cases:
            out_bytes = expected_verts * stride
            _, _, captured = run(
                read,
                ea,
                0,
                [CHUNK],
                registers={"fpcw": 0x027F},
                memory=d3d_mem + [
                    (CHUNK, chunk_bytes),
                    (VBUF, vbuf_bytes),
                    (DRAWBUF, b"\x00" * 256),
                    (0x00AE7788, struct.pack("<I", packed_color)),
                    (0x00AE7780, struct.pack("<I", diffuse_color)),
                ],
                capture=[(DRAWBUF, out_bytes)],
            )
            vectors.append({
                "stride": stride,
                "vertexCount": expected_verts,
                "packedColor": packed_color,
                "diffuseColor": diffuse_color,
                "scratchWords": scratch_words,
                "chunkShorts": list(struct.unpack(f"<{len(chunk_bytes) // 2}h", chunk_bytes)),
                "expectedWords": list(struct.unpack(f"<{out_bytes // 4}I", captured[DRAWBUF])),
            })
        write(f"{ea:08X}.json", vectors)


def float_truncate_towards_zero_vectors(read):
    """0x0083C230: truncates a single-precision value towards zero matching x87 round-down/sign handling."""
    vectors = []
    for val in [0.0, -0.0, 0.25, -0.25, 0.999, -0.999, 1.0, -1.0, 3.75, -3.75, 42.5, -123.875]:
        x87_val, _, _, _ = run_extended(
            read,
            0x0083C230,
            4,
            [float_bits(val)],
            registers={"fpcw": 0x027F},
            memory=[],
            capture=[],
        )
        vectors.append({
            "value": float_bits(val),
            "expectedDoubleBits": struct.unpack("<Q", struct.pack("<d", x87_val))[0],
        })
    write("0083C230.json", vectors)


def ninja_translucent_alpha_scan_vectors(read):
    """0x008359D8..0x00835BA0: scans Ninja vertex arrays (strides 16/24/28/36) for non-opaque alpha."""
    BUF = 0x50002000
    specs = [
        (0x008359D8, 4, 3),
        (0x00835A70, 6, 3),
        (0x00835B08, 7, 6),
        (0x00835BA0, 9, 6),
    ]
    for ea, stride_words, color_off in specs:
        vectors = []
        for count, non_opaque_idx in [
            (0, -1),
            (1, -1),
            (1, 0),
            (5, -1),
            (5, 4),
            (6, -1),
            (6, 5),
            (12, -1),
            (12, 11),
        ]:
            words = [0x3F800000] * max(1, count * stride_words)
            for idx in range(count):
                words[idx * stride_words + color_off] = 0x80ABCDEF if idx == non_opaque_idx else 0xFF112233
            raw = struct.pack(f"<{len(words)}I", *words)
            eax, _, _ = run(
                read,
                ea,
                0,
                [BUF, count],
                registers={"fpcw": 0x027F},
                memory=[(BUF, raw)],
                capture=[],
            )
            vectors.append({
                "count": count,
                "words": words if count > 0 else [],
                "expected": eax != 0,
            })
        write(f"{ea:08X}.json", vectors)


def ninja_stream_reset_vectors(read):
    """0x00839A28: clears cached Direct3D stream binding state when non-minus-one."""
    DEV = 0x50000100
    VTBL = 0x50000200
    STUB = 0x50000400
    vtbl_bytes = bytearray(0x130)
    struct.pack_into("<I", vtbl_bytes, 0xF4, STUB)
    vectors = []
    for slot, cached_id, cached_stride in [(0, 4, 24), (2, -1, 16), (1, 0, 32)]:
        _, _, captured = run(
            read,
            0x00839A28,
            0,
            [],
            registers={"ecx": slot, "fpcw": 0x027F},
            memory=[
                (DEV, struct.pack("<I", VTBL)),
                (VTBL, bytes(vtbl_bytes)),
                (STUB, b"\xC2\x0C\x00"),
                (0x00ACD528, struct.pack("<I", DEV)),
                (0x00ACD540 + slot * 4, struct.pack("<i", cached_id)),
                (0x00ACD550 + slot * 4, struct.pack("<i", cached_stride)),
            ],
            capture=[(0x00ACD540 + slot * 4, 4), (0x00ACD550 + slot * 4, 4)],
        )
        vectors.append({
            "slot": slot,
            "initialBinding": cached_id,
            "initialStride": cached_stride,
            "expectedBinding": struct.unpack("<i", captured[0x00ACD540 + slot * 4])[0],
            "expectedStride": struct.unpack("<i", captured[0x00ACD550 + slot * 4])[0],
        })
    write("00839A28.json", vectors)


def ninja_indexed_lit_strip_vectors(read):
    """0x008341A8, 0x0083441C, 0x0083469C, 0x0083493C: expands indexed Ninja vertices with ambient color modulation."""
    DEV = 0x50000100
    VTBL = 0x50000200
    STUB_STREAM = 0x50000400
    STUB_DRAW = 0x50000410
    IDXBUF = 0x50001000
    SRCBUF = 0x50002000
    DRAWBUF = 0x50003000

    vtbl_bytes = bytearray(0x130)
    struct.pack_into("<I", vtbl_bytes, 0xF4, STUB_STREAM)
    struct.pack_into("<I", vtbl_bytes, 0x120, STUB_DRAW)
    d3d_mem = [
        (DEV, struct.pack("<I", VTBL)),
        (VTBL, bytes(vtbl_bytes)),
        (STUB_STREAM, b"\xC2\x0C\x00"),
        (STUB_DRAW, b"\xC2\x14\x00"),
        (0x00ACD528, struct.pack("<I", DEV)),
        (0x00ACD52C, struct.pack("<I", DRAWBUF)),
    ]

    indices = [2, 0, 1, 3]
    idx_bytes = struct.pack("<4H", *indices)
    src_16 = (
        struct.pack("<3fI", 1.0, 2.0, 3.0, 0x80204060)
        + struct.pack("<3fI", -2.5, 4.0, -1.5, 0xFFA0B0C0)
        + struct.pack("<3fI", 5.0, -3.25, 2.5, 0x40E010FF)
        + struct.pack("<3fI", 0.25, 1.5, -6.0, 0x000080FF)
    )
    src_24 = (
        struct.pack("<3fI2f", 1.0, 2.0, 3.0, 0x80204060, 0.125, 0.875)
        + struct.pack("<3fI2f", -2.5, 4.0, -1.5, 0xFFA0B0C0, 0.5, 0.25)
        + struct.pack("<3fI2f", 5.0, -3.25, 2.5, 0x40E010FF, 1.0, 0.0)
        + struct.pack("<3fI2f", 0.25, 1.5, -6.0, 0x000080FF, 0.75, -0.5)
    )
    src_28 = (
        struct.pack("<6fI", 1.0, 2.0, 3.0, 0.0, 1.0, 0.0, 0x80204060)
        + struct.pack("<6fI", -2.5, 4.0, -1.5, 0.5, 0.5, -0.70710677, 0xFFA0B0C0)
        + struct.pack("<6fI", 5.0, -3.25, 2.5, -0.5, 0.25, 0.8291562, 0x40E010FF)
        + struct.pack("<6fI", 0.25, 1.5, -6.0, 0.0, 0.0, 1.0, 0x000080FF)
    )
    src_36 = (
        struct.pack("<6fI2f", 1.0, 2.0, 3.0, 0.0, 1.0, 0.0, 0x80204060, 0.125, 0.875)
        + struct.pack("<6fI2f", -2.5, 4.0, -1.5, 0.5, 0.5, -0.70710677, 0xFFA0B0C0, 0.5, 0.25)
        + struct.pack("<6fI2f", 5.0, -3.25, 2.5, -0.5, 0.25, 0.8291562, 0x40E010FF, 1.0, 0.0)
        + struct.pack("<6fI2f", 0.25, 1.5, -6.0, 0.0, 0.0, 1.0, 0x000080FF, 0.75, -0.5)
    )

    specs = [
        (0x008341A8, 16, src_16),
        (0x0083441C, 24, src_24),
        (0x0083469C, 28, src_28),
        (0x0083493C, 36, src_36),
    ]
    for ea, stride, src_bytes in specs:
        src_words = list(struct.unpack(f"<{len(src_bytes) // 4}I", src_bytes))
        vectors = []
        for ambient in [(0.25, -0.2, 0.35, 0.5), (-0.5, 0.5, -1.0, 1.0)]:
            out_bytes = len(indices) * stride
            _, _, captured = run(
                read,
                ea,
                0,
                [IDXBUF, len(indices), SRCBUF],
                registers={"fpcw": 0x027F},
                memory=d3d_mem + [
                    (IDXBUF, idx_bytes),
                    (SRCBUF, src_bytes),
                    (DRAWBUF, b"\x00" * 256),
                    (0x00AF0370, struct.pack("<4f", *ambient)),
                    (0x00ACC18C, struct.pack("<I", 2)),
                    (0x00ACD540, struct.pack("<I", 0xFFFFFFFF)),
                ],
                capture=[(DRAWBUF, out_bytes)],
            )
            vectors.append({
                "stride": stride,
                "indices": indices,
                "ambient": [float_bits(v) for v in ambient],
                "sourceWords": src_words,
                "expectedWords": list(struct.unpack(f"<{out_bytes // 4}I", captured[DRAWBUF])),
            })
        write(f"{ea:08X}.json", vectors)


def ninja_indexed_strip_builder_vectors(read):
    """0x00833018 and the indexed NJC strip builders 0x00833064..0x00833FA8."""
    DEV = 0x50000100
    VTBL = 0x50000200
    STUB_STREAM = 0x50000400
    STUB_DRAW = 0x50000410
    STUB_STATE = 0x50000440
    STUB_MATERIAL = 0x50000480
    IDXBUF = 0x50001000
    SRCBUF = 0x50002000
    DRAWBUF = 0x50003000
    MATBUF = 0x50005000
    CAP_COUNT = 0x50006000
    CAP_STRIDE = 0x50006004
    CAP_STATE = 0x50006008
    CAP_VALUE = 0x5000600C
    CAP_STATE_CALLS = 0x50006010
    CAP_MATERIAL_PTR = 0x50006014
    CAP_FIRST_STATE = 0x50006018
    CAP_FIRST_VALUE = 0x5000601C

    def mov_eax_esp_disp(disp):
        return bytes([0x8B, 0x44, 0x24, disp])

    def mov_addr(addr):
        return bytes([0xA3]) + struct.pack("<I", addr)

    stub_draw = (
        mov_eax_esp_disp(0xC) + mov_addr(CAP_COUNT)
        + mov_eax_esp_disp(0x14) + mov_addr(CAP_STRIDE)
        + b"\xC2\x14\x00"
    )
    stub_state = (
        mov_eax_esp_disp(8) + mov_addr(CAP_STATE)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_VALUE)
        + bytes([0x8B, 0x0D]) + struct.pack("<I", CAP_STATE_CALLS)
        + bytes([0x85, 0xC9])
        + bytes([0x75, 0x12])
        + mov_eax_esp_disp(8) + mov_addr(CAP_FIRST_STATE)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_FIRST_VALUE)
        + b"\xFF\x05" + struct.pack("<I", CAP_STATE_CALLS)
        + b"\xC2\x0C\x00"
    )
    stub_material = mov_eax_esp_disp(8) + mov_addr(CAP_MATERIAL_PTR) + b"\xC2\x08\x00"

    vtbl_bytes = bytearray(0x130)
    struct.pack_into("<I", vtbl_bytes, 0xA8, STUB_MATERIAL)
    struct.pack_into("<I", vtbl_bytes, 0xC8, STUB_STATE)
    struct.pack_into("<I", vtbl_bytes, 0xF4, STUB_STREAM)
    struct.pack_into("<I", vtbl_bytes, 0x120, STUB_DRAW)
    base_mem = [
        (DEV, struct.pack("<I", VTBL)),
        (VTBL, bytes(vtbl_bytes)),
        (STUB_STREAM, b"\xC2\x0C\x00"),
        (STUB_DRAW, stub_draw),
        (STUB_STATE, stub_state),
        (STUB_MATERIAL, stub_material),
        (0x00ACD528, struct.pack("<I", DEV)),
        (0x00ACD52C, struct.pack("<I", DRAWBUF)),
        (CAP_STATE_CALLS, struct.pack("<I", 0)),
    ]

    # Each builder: source stride in bytes, output dword map (-1 stamps the constant color),
    # stream-cache flag check, primitive count expression and the stride argument.
    specs = [
        (0x00833064, 12, [0, 1, 2, -1], True, "count - 2", 16),
        (0x00833168, 20, [0, 1, 2, -1, 4, 5], False, "4 * ((24 * count) >> 2) // 20 - 2", 20),
        (0x00833284, 24, [0, 1, 2, 3, 4, 5, -1], True, "count - 2", 28),
        (0x008333CC, 32, [0, 1, 2, 3, 4, 5, -1, 7, 8], False, "count - 2", 36),
        (0x00833528, 16, [0, 1, 2, 3], True, "count - 2", 16),
        (0x00833610, 24, [0, 1, 2, 3, 4, 5], False, "count - 2", 24),
        (0x0083372C, 28, [0, 1, 2, 3, 4, 5, 6], True, "count - 2", 28),
        (0x00833880, 36, [0, 1, 2, 3, 4, 5, 6, 7, 8], False, "count - 2", 36),
        (0x008339D8, 12, [0, 1, 2, -1], True, "count - 2", 16),
        (0x00833A70, 20, [0, 1, 2, -1, 4, 5], False, "count - 2", 24),
        (0x00833B0C, 24, [0, 1, 2, 3, 4, 5, -1], True, "count - 2", 28),
        (0x00833BC4, 32, [0, 1, 2, 3, 4, 5, -1, 7, 8], False, "count - 2", 36),
        (0x00833C70, 16, [0, 1, 2, -1], True, "count - 2", 16),
        (0x00833D00, 24, [0, 1, 2, -1, 4, 5], False, "count - 2", 24),
        (0x00833DA0, 28, [0, 1, 2, 3, 4, 5, -1], True, "count - 2", 28),
        (0x00833E60, 36, [0, 1, 2, 3, 4, 5, -1, 7, 8], False, "count - 2", 36),
        (0x00833F10, 12, [0, 1, 2, -1], True, "count - 2", 16),
        (0x00833FA8, 20, [0, 1, 2, -1, 4, 5], False, "count - 2", 24),
    ]

    index_sets = [
        [2, 0, 1, 3],
        [3, 1, 4, 1, 5],
    ]
    for ea, src_stride, out_map, check_stream, prim_expr, stride_arg in specs:
        out_stride = len(out_map) * 4
        vectors = []
        for indices in index_sets:
            for stream_flags in ([0, 2] if check_stream else [2]):
                count = len(indices)
                src_words = []
                for vertex in range(8):
                    base = []
                    for dword in range(src_stride // 4):
                        if dword < 3:
                            base.append(struct.unpack("<I", struct.pack("<f", vertex * 1.5 + dword * 0.25))[0])
                        elif dword == src_stride // 4 - 1:
                            base.append(0x80000000 | (vertex << 8) | (dword << 16) | 0x200000)
                        else:
                            base.append(0x40000000 | (vertex << 20) | dword)
                    src_words.extend(base)
                src_bytes = struct.pack(f"<{len(src_words)}I", *src_words)
                constant = 0x11AA33CC if ea not in (0x00833F10, 0x00833FA8) else 0x55667788
                mem = base_mem + [
                    (IDXBUF, struct.pack(f"<{count}H", *indices)),
                    (SRCBUF, src_bytes),
                    (DRAWBUF, b"\x77" * (count * out_stride)),
                    (0x00ACC16C, struct.pack("<I", 0x11AA33CC)),
                    (0x00ACC180, struct.pack("<I", 0x55667788)),
                    (0x00ACC18C, struct.pack("<I", stream_flags)),
                    (0x00ACD540, struct.pack("<I", 0xFFFFFFFF)),
                ]
                out_bytes = count * out_stride
                _, _, captured = run(
                    read,
                    ea,
                    0,
                    [IDXBUF, count, SRCBUF],
                    registers={"fpcw": 0x027F},
                    memory=mem,
                    capture=[(DRAWBUF, out_bytes), (CAP_COUNT, 4), (CAP_STRIDE, 4)],
                )
                vectors.append({
                    "indices": indices,
                    "sourceStride": src_stride,
                    "outMap": out_map,
                    "constantColor": constant,
                    "streamFlags": stream_flags,
                    "sourceWords": src_words,
                    "expectedWords": list(struct.unpack(f"<{out_bytes // 4}I", captured[DRAWBUF])),
                    "expectedTriangleCount": eval(prim_expr, {"count": count}),
                    "expectedStride": stride_arg,
                })
        write(f"{ea:08X}.json", vectors)

    # 0x00833018: binds the Ninja texture through two render-state calls.
    vectors = []
    for stream_flags in (0, 4):
        mem = base_mem + [
            (0x00A2193C, struct.pack("<16I", 0, 1, 3, 2, 1, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 0)),
            (0x00ACC18C, struct.pack("<I", stream_flags)),
            (MATBUF, struct.pack("<II", 0, 3)),
        ]
        _, _, captured = run(
            read,
            0x00833018,
            0,
            [MATBUF],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(CAP_STATE, 4), (CAP_VALUE, 4), (CAP_STATE_CALLS, 4), (CAP_FIRST_STATE, 4), (CAP_FIRST_VALUE, 4)],
        )
        vectors.append({
            "streamFlags": stream_flags,
            "textureSlot": 3,
            "expectedState": struct.unpack("<I", captured[CAP_STATE])[0],
            "expectedValue": struct.unpack("<I", captured[CAP_VALUE])[0],
            "expectedCalls": struct.unpack("<I", captured[CAP_STATE_CALLS])[0],
            "firstState": struct.unpack("<I", captured[CAP_FIRST_STATE])[0],
            "firstValue": struct.unpack("<I", captured[CAP_FIRST_VALUE])[0],
        })
    write("00833018.json", vectors)


def ninja_material_state_vectors(read):
    """0x00832C94, 0x00831E2C, 0x00831DF4: Ninja constant-color and material state."""
    DEV = 0x50000100
    VTBL = 0x50000200
    STUB_STATE = 0x50000440
    STUB_MATERIAL = 0x50000480
    MATBUF = 0x50005000
    CAP_STATE = 0x50006008
    CAP_VALUE = 0x5000600C
    CAP_STATE_CALLS = 0x50006010
    CAP_MATERIAL_PTR = 0x50006014
    CAP_FIRST_STATE = 0x50006018
    CAP_FIRST_VALUE = 0x5000601C

    def mov_eax_esp_disp(disp):
        return bytes([0x8B, 0x44, 0x24, disp])

    def mov_addr(addr):
        return bytes([0xA3]) + struct.pack("<I", addr)

    stub_state = (
        mov_eax_esp_disp(8) + mov_addr(CAP_STATE)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_VALUE)
        + bytes([0x8B, 0x0D]) + struct.pack("<I", CAP_STATE_CALLS)
        + bytes([0x85, 0xC9])
        + bytes([0x75, 0x12])
        + mov_eax_esp_disp(8) + mov_addr(CAP_FIRST_STATE)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_FIRST_VALUE)
        + b"\xFF\x05" + struct.pack("<I", CAP_STATE_CALLS)
        + b"\xC2\x0C\x00"
    )
    stub_material = mov_eax_esp_disp(8) + mov_addr(CAP_MATERIAL_PTR) + b"\xC2\x08\x00"

    vtbl_bytes = bytearray(0x130)
    struct.pack_into("<I", vtbl_bytes, 0xA8, STUB_MATERIAL)
    struct.pack_into("<I", vtbl_bytes, 0xC8, STUB_STATE)
    base_mem = [
        (DEV, struct.pack("<I", VTBL)),
        (VTBL, bytes(vtbl_bytes)),
        (STUB_STATE, stub_state),
        (STUB_MATERIAL, stub_material),
        (0x00ACD528, struct.pack("<I", DEV)),
        (CAP_STATE_CALLS, struct.pack("<I", 0)),
    ]

    # 0x00832C94: material float upload plus the constant color selection.
    vectors = []
    material_sets = [(0x40302010, 0x80706050), (0x10203040, 0x50607080)]
    for stream_flags in (0, 8):
        for lighting_flags in (0, 0x10, 0x20):
            for ambient_dword, diffuse_dword in material_sets:
                for ambient in [(0.25, -0.2, 0.35, 0.5), (-0.5, 0.5, -1.0, 1.0)]:
                    mem = base_mem + [
                        (MATBUF, struct.pack("<8I", 0, ambient_dword, diffuse_dword, 0, 0, 0, 0, 0)),
                        (0x00ACC18C, struct.pack("<I", stream_flags)),
                        (0x00AF034C, struct.pack("<I", lighting_flags)),
                        (0x00AF0370, struct.pack("<4f", *ambient)),
                    ]
                    _, _, captured = run(
                        read,
                        0x00832C94,
                        0,
                        [MATBUF],
                        registers={"fpcw": 0x027F},
                        memory=mem,
                        capture=[
                            (0x00ACC16C, 4), (0x00ACC180, 4), (0x00ACC120, 32),
                            (CAP_MATERIAL_PTR, 4), (CAP_STATE_CALLS, 4),
                        ],
                    )
                    vectors.append({
                        "streamFlags": stream_flags,
                        "lightingFlags": lighting_flags,
                        "ambientColor": ambient_dword,
                        "diffuseColor": diffuse_dword,
                        "ambient": [float_bits(v) for v in ambient],
                        "constantColorOut": struct.unpack("<I", captured[0x00ACC16C])[0],
                        "ambientColorOut": struct.unpack("<I", captured[0x00ACC180])[0],
                        "materialFloats": list(struct.unpack("<8f", captured[0x00ACC120])),
                        "materialPointer": struct.unpack("<I", captured[CAP_MATERIAL_PTR])[0],
                    })
    write("00832C94.json", vectors)

    # 0x00831E2C: begin constant-color strips.
    vectors = []
    for lighting_flags in (0, 0x10, 0x20):
        for ambient in [(0.25, -0.2, 0.35, 0.5), (-0.5, 0.5, -1.0, 1.0), (2.0, 0.5, 0.25, 1.0)]:
            mem = base_mem + [
                (0x00ACC16C, struct.pack("<I", 0xDEADBEEF)),
                (0x00ACC18C, struct.pack("<I", 0)),
                (0x00ACC168, struct.pack("<I", 0)),
                (0x00AF034C, struct.pack("<I", lighting_flags)),
                (0x00AF0370, struct.pack("<4f", *ambient)),
            ]
            _, _, captured = run(
                read,
                0x00831E2C,
                0,
                [],
                registers={"fpcw": 0x027F},
                memory=mem,
                capture=[(0x00ACC16C, 4), (0x00ACC18C, 4), (0x00ACC168, 4), (CAP_STATE, 4), (CAP_VALUE, 4), (CAP_FIRST_STATE, 4), (CAP_FIRST_VALUE, 4)],
            )
            vectors.append({
                "lightingFlags": lighting_flags,
                "ambient": [float_bits(v) for v in ambient],
                "constantColorOut": struct.unpack("<I", captured[0x00ACC16C])[0],
                "streamFlagsOut": struct.unpack("<I", captured[0x00ACC18C])[0],
                "vertexColorModeOut": struct.unpack("<I", captured[0x00ACC168])[0],
                "expectedState": struct.unpack("<I", captured[CAP_STATE])[0],
                "expectedValue": struct.unpack("<I", captured[CAP_VALUE])[0],
                "firstState": struct.unpack("<I", captured[CAP_FIRST_STATE])[0],
                "firstValue": struct.unpack("<I", captured[CAP_FIRST_VALUE])[0],
            })
    write("00831E2C.json", vectors)

    # 0x00831DF4: reset the constant-color pipeline state.
    vectors = []
    for lighting_flags in (0, 0x8000):
        mem = base_mem + [
            (0x00ACC16C, struct.pack("<I", 0x12345678)),
            (0x00ACC184, struct.pack("<i", 7)),
            (0x00ACC188, struct.pack("<I", 2)),
            (0x00ACC168, struct.pack("<I", 16)),
            (0x00ACC18C, struct.pack("<I", 0x40)),
            (0x00AF034C, struct.pack("<I", lighting_flags)),
        ]
        _, _, captured = run(
            read,
            0x00831DF4,
            0,
            [],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(0x00ACC184, 4), (0x00ACC188, 4), (0x00ACC168, 4), (0x00ACC18C, 4)],
        )
        vectors.append({
            "lightingFlags": lighting_flags,
            "shadeIndexOut": struct.unpack("<i", captured[0x00ACC184])[0],
            "drawPhaseOut": struct.unpack("<I", captured[0x00ACC188])[0],
            "vertexColorModeOut": struct.unpack("<I", captured[0x00ACC168])[0],
            "streamFlagsOut": struct.unpack("<I", captured[0x00ACC18C])[0],
        })
    write("00831DF4.json", vectors)


def ninja_chunk_state_vectors(read):
    """0x00834044, 0x008340FC and the Ninja chunk state helpers 0x0083205C..0x00832FB4."""
    DEV = 0x50000100
    VTBL = 0x50000200
    STUB_STREAM = 0x50000400
    STUB_DRAW = 0x50000410
    STUB_STATE = 0x50000440
    STUB_TEXSTAGE = 0x50000480
    STUB_TRANSFORM = 0x500004E0
    IDXBUF = 0x50001000
    SRCBUF = 0x50002000
    DRAWBUF = 0x50003000
    MATBUF = 0x50005000
    CAP_COUNT = 0x50006000
    CAP_STRIDE = 0x50006004
    CAP_STATE_BASE = 0x50006008
    CAP_STATE_CALLS = 0x50006048
    CAP_STAGE_FIRST = 0x50006100
    CAP_TYPE_FIRST = 0x50006104
    CAP_STAGE_VALUE_FIRST = 0x50006108
    CAP_STAGE_LAST = 0x5000610C
    CAP_TYPE_LAST = 0x50006110
    CAP_STAGE_VALUE_LAST = 0x50006114
    CAP_TEXSTAGE_CALLS = 0x50006118
    CAP_TRANSFORM_STATE = 0x50006200
    CAP_TRANSFORM_PTR = 0x50006204
    CAP_TRANSFORM_CALLS = 0x50006208

    def mov_eax_esp_disp(disp):
        return bytes([0x8B, 0x44, 0x24, disp])

    def mov_addr(addr):
        return bytes([0xA3]) + struct.pack("<I", addr)

    stub_state = (
        mov_eax_esp_disp(8)
        + bytes([0x8B, 0x0D]) + struct.pack("<I", CAP_STATE_CALLS)
        + bytes([0x6B, 0xC9, 0x08])
        + bytes([0x81, 0xC1]) + struct.pack("<I", CAP_STATE_BASE)
        + bytes([0x89, 0x01])
        + mov_eax_esp_disp(0xC)
        + bytes([0x89, 0x41, 0x04])
        + b"\xFF\x05" + struct.pack("<I", CAP_STATE_CALLS)
        + b"\xC2\x0C\x00"
    )
    stub_texstage = (
        mov_eax_esp_disp(8) + mov_addr(CAP_STAGE_LAST)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_TYPE_LAST)
        + mov_eax_esp_disp(0x10) + mov_addr(CAP_STAGE_VALUE_LAST)
        + bytes([0x8B, 0x0D]) + struct.pack("<I", CAP_TEXSTAGE_CALLS)
        + bytes([0x85, 0xC9])
        + bytes([0x75, 0x1B])
        + mov_eax_esp_disp(8) + mov_addr(CAP_STAGE_FIRST)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_TYPE_FIRST)
        + mov_eax_esp_disp(0x10) + mov_addr(CAP_STAGE_VALUE_FIRST)
        + b"\xFF\x05" + struct.pack("<I", CAP_TEXSTAGE_CALLS)
        + b"\xC2\x10\x00"
    )
    stub_transform = (
        mov_eax_esp_disp(8) + mov_addr(CAP_TRANSFORM_STATE)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_TRANSFORM_PTR)
        + b"\xFF\x05" + struct.pack("<I", CAP_TRANSFORM_CALLS)
        + b"\xC2\x0C\x00"
    )

    vtbl_bytes = bytearray(0x130)
    struct.pack_into("<I", vtbl_bytes, 0x94, STUB_TRANSFORM)
    struct.pack_into("<I", vtbl_bytes, 0xC8, STUB_STATE)
    struct.pack_into("<I", vtbl_bytes, 0xF4, STUB_STREAM)
    struct.pack_into("<I", vtbl_bytes, 0xFC, STUB_TEXSTAGE)
    struct.pack_into("<I", vtbl_bytes, 0x120, STUB_DRAW)
    base_mem = [
        (DEV, struct.pack("<I", VTBL)),
        (VTBL, bytes(vtbl_bytes)),
        (STUB_STREAM, b"\xC2\x0C\x00"),
        (STUB_DRAW, b"\xC2\x14\x00"),
        (STUB_STATE, stub_state),
        (STUB_TEXSTAGE, stub_texstage),
        (STUB_TRANSFORM, stub_transform),
        (0x00ACD528, struct.pack("<I", DEV)),
        (0x00ACD52C, struct.pack("<I", DRAWBUF)),
        (CAP_STATE_CALLS, struct.pack("<I", 0)),
        (CAP_TEXSTAGE_CALLS, struct.pack("<I", 0)),
        (CAP_TRANSFORM_CALLS, struct.pack("<I", 0)),
    ]
    stage_capture = [(CAP_STAGE_FIRST, 4), (CAP_TYPE_FIRST, 4), (CAP_STAGE_VALUE_FIRST, 4), (CAP_STAGE_LAST, 4), (CAP_TYPE_LAST, 4), (CAP_STAGE_VALUE_LAST, 4), (CAP_TEXSTAGE_CALLS, 4)]

    def stage_states(captured):
        calls = struct.unpack("<I", captured[CAP_TEXSTAGE_CALLS])[0]
        first = [struct.unpack("<i", captured[a])[0] for a in (CAP_STAGE_FIRST, CAP_TYPE_FIRST, CAP_STAGE_VALUE_FIRST)]
        last = [struct.unpack("<i", captured[a])[0] for a in (CAP_STAGE_LAST, CAP_TYPE_LAST, CAP_STAGE_VALUE_LAST)]
        return calls, first, last

    # 0x00834044 and 0x008340FC: the two ambient-lit builders.
    builder_specs = [
        (0x00834044, 6, [0, 1, 2, 3, 4, 5, -1], True, 28),
        (0x008340FC, 8, [0, 1, 2, 3, 4, 5, -1, 6, 7], False, 36),
    ]
    for ea, src_stride, out_map, check_stream, stride_arg in builder_specs:
        out_stride = len(out_map) * 4
        vectors = []
        for indices in ([2, 0, 1, 3], [3, 1, 4, 1, 5]):
            for stream_flags in ([0, 2] if check_stream else [2]):
                count = len(indices)
                src_words = []
                for vertex in range(8):
                    for dword in range(src_stride):
                        if dword < 3:
                            src_words.append(struct.unpack("<I", struct.pack("<f", vertex * 1.5 + dword * 0.25))[0])
                        else:
                            src_words.append(0x40000000 | (vertex << 20) | dword)
                src_bytes = struct.pack(f"<{len(src_words)}I", *src_words)
                mem = base_mem + [
                    (IDXBUF, struct.pack(f"<{count}H", *indices)),
                    (SRCBUF, src_bytes),
                    (DRAWBUF, b"\x77" * (count * out_stride)),
                    (0x00ACC180, struct.pack("<I", 0x55667788)),
                    (0x00ACC18C, struct.pack("<I", stream_flags)),
                    (0x00ACD540, struct.pack("<I", 0xFFFFFFFF)),
                ]
                out_bytes = count * out_stride
                _, _, captured = run(
                    read,
                    ea,
                    0,
                    [IDXBUF, count, SRCBUF],
                    registers={"fpcw": 0x027F},
                    memory=mem,
                    capture=[(DRAWBUF, out_bytes), (CAP_COUNT, 4), (CAP_STRIDE, 4)],
                )
                vectors.append({
                    "indices": indices,
                    "sourceStride": src_stride,
                    "outMap": out_map,
                    "constantColor": 0x55667788,
                    "streamFlags": stream_flags,
                    "sourceWords": src_words,
                    "expectedWords": list(struct.unpack(f"<{out_bytes // 4}I", captured[DRAWBUF])),
                    "expectedTriangleCount": count - 2,
                    "expectedStride": stride_arg,
                })
        write(f"{ea:08X}.json", vectors)

    # 0x00835DB4, 0x00835DE8, 0x00835E1C: per-stage stream binds.
    vectors = []
    for stage in (0, 1):
        _, _, captured = run(
            read,
            0x00835DB4,
            0,
            [],
            registers={"ecx": stage, "edx": 0x00A21800, "fpcw": 0x027F},
            memory=base_mem,
            capture=stage_capture + [(CAP_TRANSFORM_STATE, 4), (CAP_TRANSFORM_PTR, 4), (CAP_TRANSFORM_CALLS, 4)],
        )
        calls, first, last = stage_states(captured)
        vectors.append({
            "stage": stage,
            "stageStates": [first, last][:calls],
            "transformState": struct.unpack("<i", captured[CAP_TRANSFORM_STATE])[0],
            "matrixSource": "A21800",
        })
    write("00835DB4.json", vectors)
    vectors = []
    for stage in (0, 1):
        _, _, captured = run(
            read,
            0x00835DE8,
            0,
            [],
            registers={"ecx": stage, "fpcw": 0x027F},
            memory=base_mem,
            capture=stage_capture + [(CAP_TRANSFORM_STATE, 4), (CAP_TRANSFORM_PTR, 4), (CAP_TRANSFORM_CALLS, 4)],
        )
        calls, first, last = stage_states(captured)
        vectors.append({
            "stage": stage,
            "stageStates": [first, last][:calls],
            "transformState": struct.unpack("<i", captured[CAP_TRANSFORM_STATE])[0],
            "matrixSource": "ACC000",
        })
    write("00835DE8.json", vectors)
    vectors = []
    for index, value in ((0, 0), (2, 0), (5, 0x40)):
        _, _, captured = run(
            read,
            0x00835E1C,
            0,
            [value],
            registers={"ecx": 0, "edx": index, "fpcw": 0x027F},
            memory=base_mem,
            capture=stage_capture,
        )
        calls, first, last = stage_states(captured)
        vectors.append({
            "index": index,
            "value": value,
            "stageStates": [first, last][:calls],
        })
    write("00835E1C.json", vectors)

    # 0x0083205C: the opening chunk render states.
    vectors = []
    for colors in ([0.0, 0.0, 0.0, 0.0], [0.25, 0.5, 0.75, 1.0], [-0.2, 0.35, -1.0, 2.0]):
        mem = base_mem + [
            (0x00ACC170, struct.pack("<4f", *colors)),
            (0x00ACC100, struct.pack("<i", 7)),
        ]
        _, _, captured = run(
            read,
            0x0083205C,
            0,
            [],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(CAP_STATE_BASE, 48), (CAP_STATE_CALLS, 4)] + stage_capture + [(0x00ACC100, 4)],
        )
        states = list(struct.unpack("<12i", captured[CAP_STATE_BASE]))
        calls, first, last = stage_states(captured)
        vectors.append({
            "colors": [float_bits(v) for v in colors],
            "renderStates": [[states[i * 2], states[i * 2 + 1]] for i in range(struct.unpack("<I", captured[CAP_STATE_CALLS])[0])],
            "stageStates": [first, last][:calls],
            "stateValueOut": struct.unpack("<i", captured[0x00ACC100])[0],
        })
    write("0083205C.json", vectors)

    # 0x00830B08: saved render value.
    vectors = []
    for value in (0, 5):
        mem = base_mem + [(0x00ACC100, struct.pack("<i", 2))]
        _, _, captured = run(
            read,
            0x00830B08,
            0,
            [value],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(CAP_STATE_BASE, 8), (CAP_STATE_CALLS, 4), (0x00ACC100, 4)],
        )
        vectors.append({
            "value": value,
            "renderStates": [[struct.unpack("<i", captured[CAP_STATE_BASE][:4])[0], struct.unpack("<i", captured[CAP_STATE_BASE][4:8])[0]]],
            "stateValueOut": struct.unpack("<i", captured[0x00ACC100])[0],
        })
    write("00830B08.json", vectors)

    # 0x008362E4: render path mode.
    vectors = []
    mem = base_mem + [(0x00ACCAA0, struct.pack("<i", 0))]
    _, _, captured = run(read, 0x008362E4, 0, [], registers={"fpcw": 0x027F}, memory=mem, capture=[(0x00ACCAA0, 4)])
    vectors.append({"modeOut": struct.unpack("<i", captured[0x00ACCAA0])[0]})
    write("008362E4.json", vectors)

    # 0x00832B68: chunk texture binds and draw phase.
    vectors = []
    for record_words in ([0, 4, 1], [0, 1, 2], [0, 2, 2]):
        for stream_flags in (0, 0x20):
            mem = base_mem + [
                (MATBUF, struct.pack("<8I", *record_words, 0, 0, 0, 0, 0)),
                (0x00A21950, struct.pack("<8I", 1, 2, 3, 4, 5, 6, 7, 8)),
                (0x00ACC18C, struct.pack("<I", stream_flags)),
                (0x00ACC188, struct.pack("<I", 5)),
            ]
            _, _, captured = run(
                read,
                0x00832B68,
                0,
                [MATBUF],
                registers={"fpcw": 0x027F},
                memory=mem,
                capture=[(CAP_STATE_BASE, 16), (CAP_STATE_CALLS, 4), (0x00ACC188, 4)],
            )
            calls = struct.unpack("<I", captured[CAP_STATE_CALLS])[0]
            states = list(struct.unpack("<4i", captured[CAP_STATE_BASE]))
            vectors.append({
                "record": record_words,
                "streamFlags": stream_flags,
                "renderStates": [[states[i * 2], states[i * 2 + 1]] for i in range(calls)],
                "drawPhaseOut": struct.unpack("<I", captured[0x00ACC188])[0],
            })
    write("00832B68.json", vectors)

    # 0x00832BE8: draw phase only.
    vectors = []
    for record_words in ([0, 4, 1], [0, 1, 2], [0, 2, 2]):
        mem = base_mem + [
            (MATBUF, struct.pack("<8I", *record_words, 0, 0, 0, 0, 0)),
            (0x00ACC188, struct.pack("<I", 5)),
        ]
        _, _, captured = run(
            read,
            0x00832BE8,
            0,
            [MATBUF],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(0x00ACC188, 4)],
        )
        vectors.append({
            "record": record_words,
            "drawPhaseOut": struct.unpack("<I", captured[0x00ACC188])[0],
        })
    write("00832BE8.json", vectors)

    # 0x00832C4C: stage address modes.
    vectors = []
    for record_words in ([0, 1, 0], [0, 0, 1]):
        for stage_selector in (0, 1):
            mem = base_mem + [
                (MATBUF, struct.pack("<8I", *record_words, 0, 0, 0, 0, 0)),
                (0x00ACCA80, struct.pack("<i", stage_selector)),
                (0x00A21944, struct.pack("<2I", 3, 2)),
            ]
            _, _, captured = run(
                read,
                0x00832C4C,
                0,
                [MATBUF],
                registers={"fpcw": 0x027F},
                memory=mem,
                capture=stage_capture,
            )
            calls, first, last = stage_states(captured)
            vectors.append({
                "record": record_words,
                "stageSelector": stage_selector,
                "stageStates": [first, last][:calls],
            })
    write("00832C4C.json", vectors)

    # 0x00832F98: record render state.
    vectors = []
    for record_words in ([0, 0x1F4], [0, 0]):
        mem = base_mem + [(MATBUF, struct.pack("<8I", *record_words, 0, 0, 0, 0, 0, 0))]
        _, _, captured = run(
            read,
            0x00832F98,
            0,
            [MATBUF],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(CAP_STATE_BASE, 8), (CAP_STATE_CALLS, 4)],
        )
        vectors.append({
            "record": record_words,
            "renderStates": [[struct.unpack("<i", captured[CAP_STATE_BASE][:4])[0], struct.unpack("<i", captured[CAP_STATE_BASE][4:8])[0]]],
        })
    write("00832F98.json", vectors)

    # 0x00832FB4: chunk stream bind enable and disable.
    vectors = []
    for record_words in ([0, 1], [0, 0]):
        for initial_flags in (0, 2):
            mem = base_mem + [
                (MATBUF, struct.pack("<8I", *record_words, 0, 0, 0, 0, 0, 0)),
                (0x00ACC18C, struct.pack("<I", initial_flags)),
                (0x00ACC188, struct.pack("<I", 5)),
            ]
            _, _, captured = run(
                read,
                0x00832FB4,
                0,
                [MATBUF],
                registers={"fpcw": 0x027F},
                memory=mem,
                capture=stage_capture + [(CAP_TRANSFORM_STATE, 4), (CAP_TRANSFORM_PTR, 4), (CAP_TRANSFORM_CALLS, 4), (0x00ACC18C, 4), (0x00ACC188, 4)],
            )
            calls, first, last = stage_states(captured)
            transform_calls = struct.unpack("<I", captured[CAP_TRANSFORM_CALLS])[0]
            transform_state = struct.unpack("<i", captured[CAP_TRANSFORM_STATE])[0]
            transform_ptr = struct.unpack("<I", captured[CAP_TRANSFORM_PTR])[0]
            vectors.append({
                "record": record_words,
                "streamFlagsIn": initial_flags,
                "streamFlagsOut": struct.unpack("<I", captured[0x00ACC18C])[0],
                "drawPhaseOut": struct.unpack("<I", captured[0x00ACC188])[0],
                "stageStates": [first, last][:calls],
                "transformState": transform_state,
                "matrixSource": ("A21800" if transform_ptr == 0x00A21800 else "ACC000" if transform_ptr == 0x00ACC000 else "other") if transform_calls else "none",
            })
    write("00832FB4.json", vectors)


def ninja_stream_bind_vectors(read):
    """0x00835CFC, 0x00835D6C, 0x00839934, 0x0083997C, 0x00839838, 0x008363EC, 0x008362F0."""
    DEV = 0x50000100
    VTBL = 0x50000200
    STUB_STATE = 0x50000440
    STUB_TEXSTAGE = 0x50000480
    STUB_TRANSFORM = 0x500004E0
    STUB_GETTRANSFORM = 0x50000520
    STUB_STREAMSRC = 0x50000560
    STUB_INDICES = 0x500005A0
    MATBUF = 0x50005000
    RECBUF = 0x50007000
    SURFBUF = 0x50007040
    RECTABLE = 0x50007080
    STREAMSRC = 0x50007100
    TEXMATRIX = 0x50007200
    TEXFLAGS = 0x50007300
    CAP_STAGE_BASE = 0x50006100
    CAP_TEXSTAGE_CALLS = 0x50006180
    CAP_TRANSFORM_MATRIX = 0x50006340
    CAP_TRANSFORM_STATE = 0x50006380
    CAP_TRANSFORM_CALLS = 0x50006384
    CAP_STATE_BASE = 0x50006400
    CAP_STATE_CALLS = 0x50006480
    CAP_STREAM_A = 0x500063CC
    CAP_STREAM_B = 0x500063D0
    CAP_STREAM_C = 0x500063D4
    CAP_STREAM_CALLS = 0x500063D8
    CAP_INDEX_HANDLE = 0x500063DC
    CAP_INDEX_CALLS = 0x500063E0

    def mov_eax_esp_disp(disp):
        return bytes([0x8B, 0x44, 0x24, disp])

    def mov_addr(addr):
        return bytes([0xA3]) + struct.pack("<I", addr)

    # Rotating capture for SetRenderState(dev, state, value): [calls*8 + 0] = state, [+4] = value.
    stub_state = (
        bytes([0x8B, 0x0D]) + struct.pack("<I", CAP_STATE_CALLS)      # mov ecx, [CAP_STATE_CALLS]
        + bytes([0xC1, 0xE1, 0x03])                                   # shl ecx, 3
        + mov_eax_esp_disp(8)
        + bytes([0x89, 0x81]) + struct.pack("<I", CAP_STATE_BASE)     # mov [CAP_STATE_BASE + ecx], eax
        + mov_eax_esp_disp(0xC)
        + bytes([0x89, 0x81]) + struct.pack("<I", CAP_STATE_BASE + 4) # mov [CAP_STATE_BASE+4 + ecx], eax
        + b"\xFF\x05" + struct.pack("<I", CAP_STATE_CALLS)
        + b"\xC2\x0C\x00"
    )
    # Rotating capture for SetTextureStageState(dev, stage, type, value): calls*12 bytes at CAP_STAGE_BASE.
    stub_texstage = (
        bytes([0x8B, 0x0D]) + struct.pack("<I", CAP_TEXSTAGE_CALLS)   # mov ecx, [CAP_TEXSTAGE_CALLS]
        + bytes([0x6B, 0xC9, 0x0C])                                   # imul ecx, ecx, 12
        + mov_eax_esp_disp(8)
        + bytes([0x89, 0x81]) + struct.pack("<I", CAP_STAGE_BASE)
        + mov_eax_esp_disp(0xC)
        + bytes([0x89, 0x81]) + struct.pack("<I", CAP_STAGE_BASE + 4)
        + mov_eax_esp_disp(0x10)
        + bytes([0x89, 0x81]) + struct.pack("<I", CAP_STAGE_BASE + 8)
        + b"\xFF\x05" + struct.pack("<I", CAP_TEXSTAGE_CALLS)
        + b"\xC2\x10\x00"
    )
    stub_transform = (
        mov_eax_esp_disp(8) + mov_addr(CAP_TRANSFORM_STATE)
        + bytes([0x56, 0x57])
        + bytes([0x8B, 0x74, 0x24, 0x14])
        + bytes([0xBF]) + struct.pack("<I", CAP_TRANSFORM_MATRIX)
        + bytes([0xB9, 0x10, 0x00, 0x00, 0x00])
        + bytes([0xF3, 0xA5])
        + bytes([0x5F, 0x5E])
        + b"\xFF\x05" + struct.pack("<I", CAP_TRANSFORM_CALLS)
        + b"\xC2\x0C\x00"
    )
    stub_gettransform = (
        bytes([0x56, 0x57])
        + bytes([0x8B, 0x7C, 0x24, 0x14])
        + bytes([0xBE]) + struct.pack("<I", STREAMSRC)
        + bytes([0xB9, 0x10, 0x00, 0x00, 0x00])
        + bytes([0xF3, 0xA5])
        + bytes([0x5F, 0x5E])
        + b"\xC2\x0C\x00"
    )
    stub_streamsrc = (
        mov_eax_esp_disp(8) + mov_addr(CAP_STREAM_A)
        + mov_eax_esp_disp(0xC) + mov_addr(CAP_STREAM_B)
        + mov_eax_esp_disp(0x10) + mov_addr(CAP_STREAM_C)
        + b"\xFF\x05" + struct.pack("<I", CAP_STREAM_CALLS)
        + b"\xC2\x0C\x00"
    )
    stub_indices = (
        mov_eax_esp_disp(8) + mov_addr(CAP_INDEX_HANDLE)
        + b"\xFF\x05" + struct.pack("<I", CAP_INDEX_CALLS)
        + b"\xC2\x08\x00"
    )

    vtbl_bytes = bytearray(0x130)
    struct.pack_into("<I", vtbl_bytes, 0x94, STUB_TRANSFORM)
    struct.pack_into("<I", vtbl_bytes, 0x98, STUB_GETTRANSFORM)
    struct.pack_into("<I", vtbl_bytes, 0xC8, STUB_STATE)
    struct.pack_into("<I", vtbl_bytes, 0xF4, STUB_STREAMSRC)
    struct.pack_into("<I", vtbl_bytes, 0xFC, STUB_TEXSTAGE)
    struct.pack_into("<I", vtbl_bytes, 0x110, STUB_INDICES)
    base_mem = [
        (DEV, struct.pack("<I", VTBL)),
        (VTBL, bytes(vtbl_bytes)),
        (STUB_STATE, stub_state),
        (STUB_TEXSTAGE, stub_texstage),
        (STUB_TRANSFORM, stub_transform),
        (STUB_GETTRANSFORM, stub_gettransform),
        (STUB_STREAMSRC, stub_streamsrc),
        (STUB_INDICES, stub_indices),
        (0x00ACD528, struct.pack("<I", DEV)),
        (CAP_STATE_CALLS, struct.pack("<I", 0)),
        (CAP_TEXSTAGE_CALLS, struct.pack("<I", 0)),
        (CAP_TRANSFORM_CALLS, struct.pack("<I", 0)),
        (CAP_STREAM_CALLS, struct.pack("<I", 0)),
        (CAP_INDEX_CALLS, struct.pack("<I", 0)),
    ]
    stage_capture = [(CAP_STAGE_BASE, 96), (CAP_TEXSTAGE_CALLS, 4)]

    def stage_states(captured):
        calls = struct.unpack("<I", captured[CAP_TEXSTAGE_CALLS])[0]
        raw = struct.unpack("<24i", captured[CAP_STAGE_BASE])
        return [list(raw[i * 3:(i + 1) * 3]) for i in range(calls)]

    input_matrix = [0.5, -1.0, 0.0, 0.0, 2.0, 0.25, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 3.0, 4.0, 0.0, 1.0]
    input_bytes = struct.pack("<16f", *input_matrix)

    # 0x00835CFC: alternate stage stream matrix bind.
    vectors = []
    for stage in (0, 1):
        mem = base_mem + [(MATBUF, input_bytes)]
        _, _, captured = run(
            read,
            0x00835CFC,
            0,
            [],
            registers={"ecx": stage, "edx": MATBUF, "fpcw": 0x027F},
            memory=mem,
            capture=stage_capture + [(CAP_TRANSFORM_MATRIX, 64), (CAP_TRANSFORM_STATE, 4), (CAP_TRANSFORM_CALLS, 4)],
        )
        vectors.append({
            "stage": stage,
            "matrix": [struct.unpack("<f", input_bytes[i:i + 4])[0] for i in range(0, 64, 4)],
            "stageStates": stage_states(captured),
            "transformState": struct.unpack("<i", captured[CAP_TRANSFORM_STATE])[0],
            "transformMatrix": list(struct.unpack("<16f", captured[CAP_TRANSFORM_MATRIX])),
        })
    write("00835CFC.json", vectors)

    # 0x00835D6C: combine the stage transform with a matrix.
    vectors = []
    for stage in (0, 1):
        mem = base_mem + [
            (MATBUF, input_bytes + struct.pack("<16f", *([0.0] * 16))),
            (STREAMSRC, struct.pack("<16f", 1.0, 0, 0, 0, 0, 1.0, 0, 0, 0, 0, 1.0, 0, 0.5, 0.5, 0, 1.0)),
        ]
        _, _, captured = run(
            read,
            0x00835D6C,
            0,
            [],
            registers={"ecx": stage, "edx": MATBUF, "fpcw": 0x027F},
            memory=mem,
            capture=stage_capture + [(CAP_TRANSFORM_MATRIX, 64), (CAP_TRANSFORM_STATE, 4), (CAP_TRANSFORM_CALLS, 4)],
        )
        vectors.append({
            "stage": stage,
            "matrix": [struct.unpack("<f", input_bytes[i:i + 4])[0] for i in range(0, 64, 4)],
            "currentMatrix": [1.0, 0, 0, 0, 0, 1.0, 0, 0, 0, 0, 1.0, 0, 0.5, 0.5, 0, 1.0],
            "stageStates": stage_states(captured),
            "transformState": struct.unpack("<i", captured[CAP_TRANSFORM_STATE])[0],
            "transformMatrix": list(struct.unpack("<16f", captured[CAP_TRANSFORM_MATRIX])),
        })
    write("00835D6C.json", vectors)

    # 256-row (3 dwords per row) index buffer table for 0x00AD46C0.
    ib_table = [0x456, 0x789, 0] + [0] * (255 * 3)
    ib_table_bytes = struct.pack("<768I", *ib_table)

    # 0x00839934: vertex stream bind.
    vectors = []
    record = [0x123, 0x456, 32, 0, 0, 128, 64, 0]
    for stage in (0, 1):
        for cached in (0, 0x123):
            mem = base_mem + [
                (RECBUF, struct.pack("<8I", *record)),
                (0x00AD46C0, ib_table_bytes),
                (0x00ACD540, struct.pack("<4I", cached, cached, 0, 0)),
                (0x00ACD550, struct.pack("<4I", 0, 0, 0, 0)),
                (0x00ACD560, struct.pack("<i", 0)),
                (0x00ACD564, struct.pack("<I", 0)),
            ]
            _, _, captured = run(
                read,
                0x00839934,
                0,
                [],
                registers={"ecx": stage, "edx": RECBUF, "fpcw": 0x027F},
                memory=mem,
                capture=[(CAP_STREAM_A, 12), (CAP_STREAM_CALLS, 4), (CAP_INDEX_CALLS, 4), (CAP_INDEX_HANDLE, 4), (0x00ACD540, 16), (0x00ACD550, 16), (0x00ACD560, 4)],
            )
            stream_calls = struct.unpack("<I", captured[CAP_STREAM_CALLS])[0]
            index_calls = struct.unpack("<I", captured[CAP_INDEX_CALLS])[0]
            stream_args = struct.unpack("<3i", captured[CAP_STREAM_A])
            vectors.append({
                "stage": stage,
                "cached": cached,
                "streamCalls": stream_calls,
                "streamArgs": [stream_args[0], stream_args[1]] if stream_calls else [],
                "indexCalls": index_calls,
                "indexHandle": struct.unpack("<i", captured[CAP_INDEX_HANDLE])[0] if index_calls else 0,
                "bindingsOut": list(struct.unpack("<4I", captured[0x00ACD540])),
                "handleSet": [h != 0 for h in struct.unpack("<4I", captured[0x00ACD550])],
                "indexBufferIdOut": struct.unpack("<i", captured[0x00ACD560])[0],
            })
    write("00839934.json", vectors)

    # 0x0083997C: index buffer bind (__thiscall ecx = indexBufferId).
    vectors = []
    for index_buffer_id in (-1, 0x456, 0x999):
        mem = base_mem + [
            (0x00AD46C0, ib_table_bytes),
            (0x00ACD560, struct.pack("<i", 0)),
        ]
        _, _, captured = run(
            read,
            0x0083997C,
            0,
            [],
            registers={"ecx": index_buffer_id & 0xFFFFFFFF, "fpcw": 0x027F},
            memory=mem,
            capture=[(CAP_INDEX_HANDLE, 4), (CAP_INDEX_CALLS, 4), (0x00ACD560, 4)],
        )
        index_calls = struct.unpack("<I", captured[CAP_INDEX_CALLS])[0]
        vectors.append({
            "indexBufferId": index_buffer_id,
            "indexCalls": index_calls,
            "indexHandle": struct.unpack("<i", captured[CAP_INDEX_HANDLE])[0] if index_calls else 0,
            "indexBufferIdOut": struct.unpack("<i", captured[0x00ACD560])[0],
        })
    write("0083997C.json", vectors)

    # 0x00839838: chunk texture bind.
    vectors = []
    record_words = [0x123, 0x456, 32, 0, 0, 128, 64, 0]
    surface_words = [0x111, 0x222, 32, 0, 0x10000, 64, 32, 0]
    tex_matrix = [0.5, 0, 0, 0, 0, 0.5, 0, 0, 0, 0, 1.0, 0, 0.25, 0.25, 0, 1.0]
    for stage in (0, 1):
        for bind_flags in (0, 8, 0x10):
            for stream_flag in (0, 1):
                mem = base_mem + [
                    (RECTABLE, struct.pack("<2I", RECBUF, SURFBUF)),
                    (RECBUF, struct.pack("<8I", *record_words)),
                    (SURFBUF, struct.pack("<8I", *surface_words)),
                    (0x00AD46C0, ib_table_bytes),
                    (0x00ACD540, struct.pack("<4I", 0, 0, 0, 0)),
                    (0x00ACD550, struct.pack("<4I", RECBUF, 0, 0, 0)),
                    (0x00ACD560, struct.pack("<i", 0)),
                    (0x00ACD564, struct.pack("<I", bind_flags)),
                    (0x00ACD568, struct.pack("<I", RECTABLE)),
                    (0x00ACC000, bytes(64)),
                    (TEXMATRIX, struct.pack("<32f", *(tex_matrix + tex_matrix))),
                    (0x00ACD578, struct.pack("<I", TEXMATRIX)),
                    (TEXFLAGS, struct.pack("<4I", stream_flag, stream_flag, 0, 0)),
                    (0x00ACD57C, struct.pack("<I", TEXFLAGS)),
                    (STREAMSRC, struct.pack("<16f", 1.0, 0, 0, 0, 0, 1.0, 0, 0, 0, 0, 1.0, 0, 0.5, 0.5, 0, 1.0)),
                ]
                eax, _, captured = run(
                    read,
                    0x00839838,
                    0,
                    [],
                    registers={"ecx": stage, "edx": stage, "fpcw": 0x027F},
                    memory=mem,
                    capture=stage_capture + [
                        (CAP_TRANSFORM_MATRIX, 64), (CAP_TRANSFORM_STATE, 4), (CAP_TRANSFORM_CALLS, 4),
                        (CAP_STREAM_A, 12), (CAP_STREAM_CALLS, 4), (CAP_INDEX_CALLS, 4),
                        (0x00A21AA0, 64),
                    ],
                )
                stream_calls = struct.unpack("<I", captured[CAP_STREAM_CALLS])[0]
                transform_calls = struct.unpack("<I", captured[CAP_TRANSFORM_CALLS])[0]
                stream_args = struct.unpack("<3i", captured[CAP_STREAM_A])
                vectors.append({
                    "stage": stage,
                    "bindFlags": bind_flags,
                    "streamFlag": stream_flag,
                    "returnValue": eax != 0,
                    "stageStates": stage_states(captured),
                    "streamArgs": [stream_args[0], stream_args[1]] if stream_calls else [],
                    "indexCalls": struct.unpack("<I", captured[CAP_INDEX_CALLS])[0],
                    "transformState": struct.unpack("<i", captured[CAP_TRANSFORM_STATE])[0] if transform_calls else 0,
                    "transformMatrix": list(struct.unpack("<16f", captured[CAP_TRANSFORM_MATRIX])) if transform_calls else [],
                    "transformCalls": transform_calls,
                    "aspectMatrixOut": list(struct.unpack("<16f", captured[0x00A21AA0])),
                })
    write("00839838.json", vectors)

    # 0x008363EC: render path mode states (__thiscall ecx = mode).
    vectors = []
    for mode in (0, 1, 2):
        mem = base_mem + [
            (0x00ACCA80, struct.pack("<i", 1)),
            (0x00ACC100, struct.pack("<i", 9)),
        ]
        _, _, captured = run(
            read,
            0x008363EC,
            0,
            [],
            registers={"ecx": mode, "fpcw": 0x027F},
            memory=mem,
            capture=[(CAP_STATE_BASE, 64), (CAP_STATE_CALLS, 4)] + stage_capture,
        )
        state_calls = struct.unpack("<I", captured[CAP_STATE_CALLS])[0]
        states = list(struct.unpack("<16i", captured[CAP_STATE_BASE]))
        vectors.append({
            "mode": mode,
            "renderStates": [[states[i * 2], states[i * 2 + 1]] for i in range(state_calls)],
            "stageStates": stage_states(captured),
        })
    write("008363EC.json", vectors)

    # 0x008362F0: render path mode transition (__thiscall ecx = mode).
    vectors = []
    for initial in (0, 1, 2, 3):
        for mode in (0, 1, 2):
            mem = base_mem + [
                (0x00ACCA80, struct.pack("<i", 1)),
                (0x00ACC100, struct.pack("<i", 9)),
                (0x00ACCAA0, struct.pack("<i", initial)),
            ]
            _, _, captured = run(
                read,
                0x008362F0,
                0,
                [],
                registers={"ecx": mode, "fpcw": 0x027F},
                memory=mem,
                capture=[(CAP_STATE_BASE, 64), (CAP_STATE_CALLS, 4)] + stage_capture + [(0x00ACCAA0, 4)],
            )
            state_calls = struct.unpack("<I", captured[CAP_STATE_CALLS])[0]
            states = list(struct.unpack("<16i", captured[CAP_STATE_BASE]))
            vectors.append({
                "initial": initial,
                "mode": mode,
                "renderStates": [[states[i * 2], states[i * 2 + 1]] for i in range(state_calls)],
                "stageStates": stage_states(captured),
                "modeOut": struct.unpack("<i", captured[0x00ACCAA0])[0],
            })
    write("008362F0.json", vectors)


def _utf16z(text):
    return text.encode("utf-16-le") + b"\x00\x00"


def _read_utf16z(raw):
    chars = []
    for i in range(0, len(raw) - 1, 2):
        code = struct.unpack_from("<H", raw, i)[0]
        if code == 0:
            break
        chars.append(chr(code))
    return "".join(chars)


def word_filter_vectors(read):
    """0x00813B18, 0x00813A78, 0x00813E08."""
    HEAP_PTR = 0x50008000
    HEAP_BASE = 0x50010000
    SRC = 0x50009000
    DST = 0x50009400
    PAT0 = 0x50009800
    PAT1 = 0x50009840
    PATEND = 0x50009880
    PATARRAY = 0x50009900
    GRPTABLE = 0x50009A00

    # Bump allocator at 0x008581C5, no-op free at 0x00857FED, and CRT string helpers.
    stub_new = (
        b"\xA1" + struct.pack("<I", HEAP_PTR)
        + b"\x8B\x4C\x24\x04\x83\xC1\x0F\x83\xE1\xF0\x01\xC1"
        + b"\x89\x0D" + struct.pack("<I", HEAP_PTR)
        + b"\xC3"
    )
    stub_free = b"\xC3"
    stub_wcslen = b"\x8B\x4C\x24\x04\x31\xC0\x66\x83\x3C\x41\x00\x74\x03\x40\xEB\xF6\xC3"
    stub_wcscpy = b"\x56\x57\x8B\x7C\x24\x0C\x8B\x74\x24\x10\x89\xF8\x66\x8B\x16\x66\x89\x17\x83\xC6\x02\x83\xC7\x02\x66\x85\xD2\x75\xEF\x5F\x5E\xC3"
    stub_wcsncpy = (
        b"\x56\x57\x8B\x7C\x24\x0C\x8B\x74\x24\x10\x8B\x4C\x24\x14\x89\xF8"
        b"\x85\xC9\x74\x22"
        b"\x66\x8B\x16\x66\x89\x17\x83\xC7\x02\x49\x74\x16\x66\x85\xD2\x74\x05\x83\xC6\x02\xEB\xEA"
        b"\x66\x31\xD2\x66\x89\x17\x83\xC7\x02\x49\x75\xF7"
        b"\x5F\x5E\xC3"
    )
    stub_memset = b"\x57\x8B\x7C\x24\x08\x8A\x44\x24\x0C\x8B\x4C\x24\x10\x89\xFA\xF3\xAA\x89\xD0\x5F\xC3"

    def jmp_to(src_addr, dst_addr):
        return b"\xE9" + struct.pack("<i", dst_addr - (src_addr + 5))

    base_mem = [
        (0x50000700, stub_new),
        (0x50000740, stub_free),
        (0x50000780, stub_wcslen),
        (0x500007C0, stub_wcscpy),
        (0x50000800, stub_wcsncpy),
        (0x50000880, stub_memset),
        (0x008581C5, jmp_to(0x008581C5, 0x50000700)),
        (0x00857E98, jmp_to(0x00857E98, 0x50000740)),
        (0x00858009, jmp_to(0x00858009, 0x50000780)),
        (0x00857FED, jmp_to(0x00857FED, 0x500007C0)),
        (0x00857DEC, jmp_to(0x00857DEC, 0x50000800)),
        (0x0086B688, jmp_to(0x0086B688, 0x50000880)),
        (HEAP_PTR, struct.pack("<I", HEAP_BASE)),
        (HEAP_BASE, bytes(0x4000)),
    ]

    # 0x00813B18: single pattern group apply.
    patterns = [" bad ", "\u30AB\u30BF"]
    pat_mem = [
        (PAT0, _utf16z(patterns[0])),
        (PAT1, _utf16z(patterns[1])),
        (PATEND, b"\x00\x00"),
        (PATARRAY, struct.pack("<3I", PAT0, PAT1, PATEND)),
    ]
    cases = [
        "hello bad world",
        "BAD B!A@D",
        "no\tbad hit",
        "hi \uff76\uff80 there",
        "",
    ]
    vectors = []
    for text in cases:
        _, _, captured = run(
            read,
            0x00813B18,
            0,
            [],
            registers={"eax": SRC, "edx": DST, "ecx": PATARRAY},
            memory=base_mem + pat_mem + [(SRC, _utf16z(text)), (DST, bytes(520))],
            capture=[(DST, 520)],
        )
        vectors.append({
            "source": text,
            "patterns": patterns,
            "filtered": _read_utf16z(captured[DST]),
        })
    write("00813B18.json", vectors)

    # 0x00813A78 and 0x00813E08: multi-group full and bounded filtering.
    vectors_full = []
    vectors_bounded = []
    for enabled in (0, 1):
        grp_mem = pat_mem + [
            (GRPTABLE, struct.pack("<I", PATARRAY)),
            (0x00A97F60, struct.pack("<I", 1)),
            (0x00A97F64, struct.pack("<I", GRPTABLE)),
            (0x00A97F68, struct.pack("<I", enabled)),
        ]
        for text in ("say bad twice bad", "skip\tbad ok", "\uff22\uff21\uff24! word"):
            _, _, cap_full = run(
                read,
                0x00813A78,
                0,
                [SRC, DST],
                memory=base_mem + grp_mem + [(SRC, _utf16z(text)), (DST, bytes(520))],
                capture=[(DST, 520)],
            )
            vectors_full.append({
                "enabled": enabled != 0,
                "source": text,
                "patterns": patterns,
                "filtered": _read_utf16z(cap_full[DST]),
            })
            _, _, cap_bnd = run(
                read,
                0x00813E08,
                0,
                [SRC, DST, 10],
                memory=base_mem + grp_mem + [(SRC, _utf16z(text)), (DST, bytes(520))],
                capture=[(DST, 520)],
            )
            vectors_bounded.append({
                "enabled": enabled != 0,
                "source": text,
                "maxLength": 10,
                "patterns": patterns,
                "filtered": _read_utf16z(cap_bnd[DST]),
            })
    write("00813A78.json", vectors_full)
    write("00813E08.json", vectors_bounded)


def game_packet_handler_vectors(read):
    """0x0074EEF0, 0x007C8380, 0x007C848C, 0x007C85C8, 0x007C8700, 0x007C89EC, 0x007C8BFC, 0x007C8E94, 0x007C8F94, 0x007C93E4."""
    THIS = 0x51000000
    PKT = 0x51030000
    STUB_SEND = 0x50000600
    STUB_CB = 0x50000640
    CAP_SEND_LEN = 0x50006500
    CAP_SEND_CALLS = 0x50006504
    CAP_SEND_BUF = 0x50006510
    CAP_CB_CALLS = 0x50006550
    CAP_CB_ARG0 = 0x50006554
    CAP_CB_ARG1 = 0x50006558

    # __thiscall 0x0077FD10(buf, len) capture stub at 0x0077FD10.
    stub_send = (
        b"\x56\x57"
        + b"\x8B\x74\x24\x0C\x8B\x4C\x24\x10"
        + b"\x89\x0D" + struct.pack("<I", CAP_SEND_LEN)
        + b"\xBF" + struct.pack("<I", CAP_SEND_BUF)
        + b"\xF3\xA4\x5F\x5E"
        + b"\xFF\x05" + struct.pack("<I", CAP_SEND_CALLS)
        + b"\x31\xC0\xC2\x08\x00"
    )
    stub_cb = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", CAP_CB_ARG0)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", CAP_CB_ARG1)
        + b"\xFF\x05" + struct.pack("<I", CAP_CB_CALLS)
        + b"\x31\xC0\xC3"
    )
    this_buf = bytearray(0x1E200)
    for slot in (30753, 30754, 30758, 30759, 30760, 30776, 30782, 30783, 30784, 30789):
        struct.pack_into("<I", this_buf, slot * 4, STUB_CB)

    base_mem = [
        (0x0077FD10, stub_send),
        (STUB_SEND, stub_send),
        (STUB_CB, stub_cb),
        (THIS, bytes(this_buf)),
        (CAP_SEND_LEN, struct.pack("<I", 0)),
        (CAP_SEND_CALLS, struct.pack("<I", 0)),
        (CAP_SEND_BUF, bytes(64)),
        (CAP_CB_CALLS, struct.pack("<I", 0)),
        (CAP_CB_ARG0, struct.pack("<I", 0)),
        (CAP_CB_ARG1, struct.pack("<I", 0)),
    ]

    # 0x0074EEF0: stage guild card entry (jumps to __thiscall 0x0074EF0C using caller ecx).
    card = bytes((i * 7 + 3) & 0xFF for i in range(0x130))
    vectors = []
    for active in (0, 1):
        mem = base_mem + [
            (0x00A9ABC4, struct.pack("<I", THIS if active else 0)),
            (PKT, card),
        ]
        eax, _, captured = run(
            read,
            0x0074EEF0,
            0,
            [PKT],
            memory=mem,
            capture=[(THIS + 148, 4), (THIS + 156, 0x130)],
        )
        vectors.append({
            "active": active != 0,
            "result": eax != 0,
            "entryHex": card.hex(),
            "flagsOut": captured[THIS + 148][0],
            "stagedHex": captured[THIS + 156].hex(),
        })
    write("0074EEF0.json", vectors)

    # 0x007C8380 and 0x007C92E4: 11-dword menu entry list copies.
    menu_pkt = bytearray(0xB34)
    struct.pack_into("<I", menu_pkt, 4, 2)
    for w in range(11):
        struct.pack_into("<I", menu_pkt, 8 + w * 4, 0x1000 + w)
        struct.pack_into("<I", menu_pkt, 52 + w * 4, 0x2000 + w)
        struct.pack_into("<I", menu_pkt, 96 + w * 4, 0x3000 + w)
    for addr, fname in ((0x007C8380, "007C8380.json"), (0x007C92E4, "007C92E4.json")):
        _, _, captured = run(
            read,
            addr,
            0,
            [PKT],
            registers={"ecx": THIS},
            memory=base_mem + [(PKT, bytes(menu_pkt))],
            capture=[(THIS + 18508 * 4, 4), (THIS + 18512 * 4, 4), (THIS + 75448, 88), (CAP_CB_CALLS, 4)],
        )
        write(fname, [{
            "packetHex": bytes(menu_pkt).hex(),
            "hasShipList": struct.unpack("<i", captured[THIS + 18508 * 4])[0] != 0,
            "count": struct.unpack("<i", captured[THIS + 18512 * 4])[0],
            "entriesHex": captured[THIS + 75448].hex(),
            "callbackCalls": struct.unpack("<i", captured[CAP_CB_CALLS])[0],
        }])

    # 0x007C85C8: game-join sync copying 32 dwords to 0x00AAEBA0.
    sync_pkt = bytearray(0x1A8)
    for i in range(32):
        struct.pack_into("<I", sync_pkt, 8 + i * 4, 0x40000000 + i * 17)
    _, _, captured = run(
        read,
        0x007C85C8,
        0,
        [PKT],
        registers={"ecx": THIS},
        memory=base_mem + [(PKT, bytes(sync_pkt)), (0x00AAEBA0, bytes(128))],
        capture=[(THIS + 18509 * 4, 4), (0x00AAEBA0, 128), (CAP_CB_CALLS, 4)],
    )
    write("007C85C8.json", [{
        "packetHex": bytes(sync_pkt).hex(),
        "hasJoinSync": struct.unpack("<i", captured[THIS + 18509 * 4])[0] != 0,
        "joinSyncData": list(struct.unpack("<32I", captured[0x00AAEBA0])),
        "callbackCalls": struct.unpack("<i", captured[CAP_CB_CALLS])[0],
    }])

    # 0x007C8700 and 0x007C8E94: 24-byte ack sends.
    chat_pkt = bytearray(0x41C)
    struct.pack_into("<I", chat_pkt, 0, 0x00EE041C)
    struct.pack_into("<I", chat_pkt, 4, 0x12345678)
    chat_pkt[8:14] = b"Player"
    _, _, cap_chat = run(
        read,
        0x007C8700,
        0,
        [PKT],
        registers={"ecx": THIS},
        memory=base_mem + [(PKT, bytes(chat_pkt))],
        capture=[(CAP_SEND_CALLS, 4), (CAP_SEND_LEN, 4), (CAP_SEND_BUF, 24), (CAP_CB_CALLS, 4)],
    )
    write("007C8700.json", [{
        "packetHex": bytes(chat_pkt).hex(),
        "sendCalls": struct.unpack("<i", cap_chat[CAP_SEND_CALLS])[0],
        "sendHeaderAndTag": list(struct.unpack("<2I", cap_chat[CAP_SEND_BUF][:8])),
        "sendName": cap_chat[CAP_SEND_BUF][8:14].decode("ascii"),
        "callbackCalls": struct.unpack("<i", cap_chat[CAP_CB_CALLS])[0],
    }])

    team_pkt = bytearray(0x58)
    struct.pack_into("<I", team_pkt, 0, 0x00EA0058)
    struct.pack_into("<I", team_pkt, 4, 0xCAFEBABE)
    team_pkt[44:53] = b"TeamAlpha"
    _, _, cap_team = run(
        read,
        0x007C8E94,
        0,
        [PKT],
        registers={"ecx": THIS},
        memory=base_mem + [(PKT, bytes(team_pkt))],
        capture=[(CAP_SEND_CALLS, 4), (CAP_SEND_LEN, 4), (CAP_SEND_BUF, 24), (CAP_CB_CALLS, 4)],
    )
    write("007C8E94.json", [{
        "packetHex": bytes(team_pkt).hex(),
        "sendCalls": struct.unpack("<i", cap_team[CAP_SEND_CALLS])[0],
        "sendHeaderAndTag": list(struct.unpack("<2I", cap_team[CAP_SEND_BUF][:8])),
        "sendName": cap_team[CAP_SEND_BUF][8:17].decode("ascii"),
        "callbackCalls": struct.unpack("<i", cap_team[CAP_CB_CALLS])[0],
    }])

    # 0x007C89EC: lobby menu records.
    lobby_pkt = bytearray(0xC8)
    struct.pack_into("<I", lobby_pkt, 4, 3)
    for i in range(3):
        struct.pack_into("<3I", lobby_pkt, 8 + i * 12, 100 + i, 200 + i, 300 + i)
    _, _, cap_lob = run(
        read,
        0x007C89EC,
        0,
        [PKT],
        registers={"ecx": THIS},
        memory=base_mem + [(PKT, bytes(lobby_pkt))],
        capture=[(THIS + 18514 * 4, 4), (THIS + 81080, 36)],
    )
    write("007C89EC.json", [{
        "packetHex": bytes(lobby_pkt).hex(),
        "count": struct.unpack("<i", cap_lob[THIS + 18514 * 4])[0],
        "records": list(struct.unpack("<9I", cap_lob[THIS + 81080])),
    }])

    # 0x007C8BFC: fixed 8-byte 0x1D ack.
    _, _, cap_1d = run(
        read,
        0x007C8BFC,
        0,
        [0],
        registers={"ecx": THIS},
        memory=base_mem,
        capture=[(CAP_SEND_CALLS, 4), (CAP_SEND_LEN, 4), (CAP_SEND_BUF, 8)],
    )
    write("007C8BFC.json", [{
        "sendCalls": struct.unpack("<i", cap_1d[CAP_SEND_CALLS])[0],
        "sendLen": struct.unpack("<i", cap_1d[CAP_SEND_LEN])[0],
        "packetHex": cap_1d[CAP_SEND_BUF].hex(),
    }])

    # 0x007C8F94: 316-byte member records.
    mem_pkt = bytearray(0x2510)
    struct.pack_into("<I", mem_pkt, 4, 2)
    struct.pack_into("<I", mem_pkt, 8, 0xAAAA0001)
    struct.pack_into("<I", mem_pkt, 8 + 312, 0xBBBB0002)
    struct.pack_into("<I", mem_pkt, 8 + 316, 0xCCCC0003)
    _, _, cap_mem = run(
        read,
        0x007C8F94,
        0,
        [PKT],
        registers={"ecx": THIS},
        memory=base_mem + [(PKT, bytes(mem_pkt))],
        capture=[(THIS + 18512 * 4, 4), (THIS + 81272, 632), (CAP_CB_CALLS, 4)],
    )
    write("007C8F94.json", [{
        "packetHex": bytes(mem_pkt).hex(),
        "count": struct.unpack("<i", cap_mem[THIS + 18512 * 4])[0],
        "recordsHex": cap_mem[THIS + 81272].hex(),
        "callbackCalls": struct.unpack("<i", cap_mem[CAP_CB_CALLS])[0],
    }])

    # 0x007C93E4: 24-bit status timestamp value to 0x00AAECBC.
    ts_pkt = bytearray(36)
    struct.pack_into("<9I", ts_pkt, 0, 0x00010024, 2, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0xAB1234CD)
    _, _, cap_ts = run(
        read,
        0x007C93E4,
        0,
        [PKT],
        registers={"ecx": THIS},
        memory=base_mem + [(PKT, bytes(ts_pkt)), (0x00AAECBC, struct.pack("<I", 0))],
        capture=[(0x00AAECBC, 4), (CAP_CB_CALLS, 4)],
    )
    write("007C93E4.json", [{
        "packetHex": bytes(ts_pkt).hex(),
        "statusTimestampValue": struct.unpack("<I", cap_ts[0x00AAECBC])[0],
        "callbackCalls": struct.unpack("<i", cap_ts[CAP_CB_CALLS])[0],
    }])


def game_packet_sender_vectors(read):
    """0x007D35A4, 0x007D3950, 0x007D3B28, 0x007D4068, 0x007D40C4, 0x007D4128, 0x007D7800, 0x007D7940, 0x007D7AA4, 0x007D7B7C."""
    THIS = 0x51000000
    PKT = 0x51030000
    TXT1 = 0x51031000
    TXT2 = 0x51031200
    WORDS = 0x51031400
    STUB_CB = 0x50000640
    CAP_SEND_LEN = 0x50006500
    CAP_SEND_CALLS = 0x50006504
    CAP_SEND_BUF = 0x50006510
    CAP_CB_CALLS = 0x50006580

    stub_send = (
        b"\x56\x57"
        + b"\x8B\x74\x24\x0C\x8B\x4C\x24\x10"
        + b"\x89\x0D" + struct.pack("<I", CAP_SEND_LEN)
        + b"\xBF" + struct.pack("<I", CAP_SEND_BUF)
        + b"\xF3\xA4\x5F\x5E"
        + b"\xFF\x05" + struct.pack("<I", CAP_SEND_CALLS)
        + b"\x31\xC0\xC2\x08\x00"
    )
    stub_cb = b"\xFF\x05" + struct.pack("<I", CAP_CB_CALLS) + b"\x31\xC0\xC3"
    stub_wcslen = b"\x8B\x4C\x24\x04\x31\xC0\x66\x83\x3C\x41\x00\x74\x03\x40\xEB\xF6\xC3"
    stub_wcsncpy = (
        b"\x56\x57\x8B\x7C\x24\x0C\x8B\x74\x24\x10\x8B\x4C\x24\x14\x89\xF8"
        b"\x85\xC9\x74\x22"
        b"\x66\x8B\x16\x66\x89\x17\x83\xC7\x02\x49\x74\x16\x66\x85\xD2\x74\x05\x83\xC6\x02\xEB\xEA"
        b"\x66\x31\xD2\x66\x89\x17\x83\xC7\x02\x49\x75\xF7"
        b"\x5F\x5E\xC3"
    )
    stub_memset = b"\x57\x8B\x7C\x24\x08\x8A\x44\x24\x0C\x8B\x4C\x24\x10\x89\xFA\xF3\xAA\x89\xD0\x5F\xC3"

    def jmp_to(src_addr, dst_addr):
        return b"\xE9" + struct.pack("<i", dst_addr - (src_addr + 5))

    this_buf = bytearray(0x1E200)
    struct.pack_into("<I", this_buf, 18508 * 4, 1)
    struct.pack_into("<I", this_buf, 18504 * 4, 0x11223344)
    struct.pack_into("<I", this_buf, 18505 * 4, 0x55667788)
    struct.pack_into("<3I", this_buf, 20270 * 4, 12, 34, 56)
    struct.pack_into("<I", this_buf, 30793 * 4, STUB_CB)

    base_mem = [
        (0x0077FD10, stub_send),
        (0x50000780, stub_wcslen),
        (0x50000800, stub_wcsncpy),
        (0x50000880, stub_memset),
        (0x00858009, jmp_to(0x00858009, 0x50000780)),
        (0x00857DEC, jmp_to(0x00857DEC, 0x50000800)),
        (0x0086B688, jmp_to(0x0086B688, 0x50000880)),
        (STUB_CB, stub_cb),
        (THIS, bytes(this_buf)),
        (CAP_SEND_LEN, struct.pack("<I", 0)),
        (CAP_SEND_CALLS, struct.pack("<I", 0)),
        (CAP_SEND_BUF, bytes(128)),
        (CAP_CB_CALLS, struct.pack("<I", 0)),
    ]

    # 0x007D35A4: 32-byte A0 query.
    _, _, cap_a0 = run(read, 0x007D35A4, 0, [], registers={"ecx": THIS}, memory=base_mem, capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 32)])
    write("007D35A4.json", [{"packetHex": cap_a0[CAP_SEND_BUF][:struct.unpack("<I", cap_a0[CAP_SEND_LEN])[0]].hex()}])

    # 0x007D3950: aligned UTF-16 chat packet.
    chat_msg = "Hi PSO!"
    _, _, cap_chat = run(
        read, 0x007D3950, 0, [7, 0x22334455, TXT1],
        registers={"ecx": THIS},
        memory=base_mem + [(0x00AAECB4, struct.pack("<I", 0)), (TXT1, _utf16z(chat_msg))],
        capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 64)],
    )
    write("007D3950.json", [{"message": chat_msg, "packetHex": cap_chat[CAP_SEND_BUF][:struct.unpack("<I", cap_chat[CAP_SEND_LEN])[0]].hex()}])

    # 0x007D3B28: command 0x10 across mode 0..3.
    vectors_10 = []
    for mode in (0, 1, 2, 3):
        entry = bytearray(44)
        struct.pack_into("<2I", entry, 0, 0xAABBCCDD, 0x11223344)
        entry[43] = mode
        _, _, cap_10 = run(
            read, 0x007D3B28, 0, [PKT, TXT1, TXT2],
            registers={"ecx": THIS},
            memory=base_mem + [(PKT, bytes(entry)), (TXT1, _utf16z("RoomOne")), (TXT2, _utf16z("Pass"))],
            capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 80)],
        )
        vectors_10.append({"mode": mode, "entryHex": bytes(entry).hex(), "packetHex": cap_10[CAP_SEND_BUF][:struct.unpack("<I", cap_10[CAP_SEND_LEN])[0]].hex()})
    write("007D3B28.json", vectors_10)

    # 0x007D4068: 0x84 lobby menu selection.
    _, _, cap_84 = run(read, 0x007D4068, 0, [0], registers={"ecx": THIS}, memory=base_mem, capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 16)])
    write("007D4068.json", [{"packetHex": cap_84[CAP_SEND_BUF][:struct.unpack("<I", cap_84[CAP_SEND_LEN])[0]].hex()}])

    # 0x007D40C4: 0x40 selection.
    _, _, cap_40 = run(read, 0x007D40C4, 0, [11, 22, 33], registers={"ecx": THIS}, memory=base_mem, capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 20)])
    write("007D40C4.json", [{"packetHex": cap_40[CAP_SEND_BUF][:struct.unpack("<I", cap_40[CAP_SEND_LEN])[0]].hex()}])

    # 0x007D4128: 0xC1 packet.
    _, _, cap_c1 = run(
        read, 0x007D4128, 0, [TXT1, TXT2, 1, 2, 3, 4, 5],
        registers={"ecx": THIS},
        memory=base_mem + [(TXT1, _utf16z("Alpha")), (TXT2, _utf16z("Beta"))],
        capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 88)],
    )
    write("007D4128.json", [{"packetHex": cap_c1[CAP_SEND_BUF][:struct.unpack("<I", cap_c1[CAP_SEND_LEN])[0]].hex()}])

    # 0x007D7800: 0xC2 team request.
    _, _, cap_c2 = run(
        read, 0x007D7800, 0, [WORDS],
        registers={"ecx": THIS},
        memory=base_mem + [(WORDS, struct.pack("<6I", 0x99887766, 2, 3, 4, 5, 6))],
        capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 32), (THIS + 30748 * 4, 4)],
    )
    write("007D7800.json", [{"packetHex": cap_c2[CAP_SEND_BUF][:struct.unpack("<I", cap_c2[CAP_SEND_LEN])[0]].hex(), "lastTeamId": struct.unpack("<I", cap_c2[THIS + 30748 * 4])[0]}])

    # 0x007D7940 and 0x007D7AA4: aligned UTF-16 packets.
    for addr, fname in ((0x007D7940, "007D7940.json"), (0x007D7AA4, "007D7AA4.json")):
        _, _, cap_u = run(read, addr, 0, [TXT1], registers={"ecx": THIS}, memory=base_mem + [(TXT1, _utf16z("Hello!"))], capture=[(CAP_SEND_LEN, 4), (CAP_SEND_BUF, 32)])
        write(fname, [{"text": "Hello!", "packetHex": cap_u[CAP_SEND_BUF][:struct.unpack("<I", cap_u[CAP_SEND_LEN])[0]].hex()}])

    # 0x007D7B7C: 0x8A incoming body forward.
    pkt8a = struct.pack("<10I", 0x008A0028, 1, 10, 20, 30, 40, 50, 60, 70, 80)
    _, _, cap_8a = run(read, 0x007D7B7C, 0, [PKT], registers={"ecx": THIS}, memory=base_mem + [(PKT, pkt8a)], capture=[(CAP_CB_CALLS, 4)])
    write("007D7B7C.json", [{"packetHex": pkt8a.hex(), "callbackCalls": struct.unpack("<i", cap_8a[CAP_CB_CALLS])[0]}])


def player_subcommand_vectors(read):
    """Generate golden vectors for Batch 22 field entity lookup, subcommand validators, and action flag table."""
    SLOTS_BASE = 0x00A94254
    ENTITY_TABLE = 0x00AAD720
    ENTITY_COUNT = 0x00AAE16C
    ALLOW_LOCAL = 0x00AAECF0
    DISPLAY_ID = 0x00A9C4F4
    CHALLENGE_MODE = 0x00A943CC
    SCALAR_BASE = 0x00A947E8
    FLAG_TABLE = 0x00A94800

    PLAYER_OBJ = 0x40010000
    ENTITY_OBJ_A = 0x40020000
    ENTITY_OBJ_B = 0x40021000
    ENTITY_OBJ_C = 0x40022000
    PAYLOAD = 0x40030000

    # 1. 0x007B4D18: FindById (player slots + binary search over sorted entities + 0xFFFF + empty table).
    def make_entity_obj(eid):
        buf = bytearray(0x40)
        struct.pack_into("<H", buf, 0x1C, eid)
        return bytes(buf)

    slots = [0] * 12
    slots[2] = PLAYER_OBJ
    table_ptrs = [ENTITY_OBJ_A, ENTITY_OBJ_B, ENTITY_OBJ_C]
    base_lookup_mem = [
        (SLOTS_BASE, struct.pack("<12I", *slots)),
        (PLAYER_OBJ, bytes(0x340)),
        (ENTITY_OBJ_A, make_entity_obj(12)),
        (ENTITY_OBJ_B, make_entity_obj(0x1005)),
        (ENTITY_OBJ_C, make_entity_obj(0x5200)),
        (ENTITY_TABLE, struct.pack("<3I", *table_ptrs) + bytes(656 * 4)),
    ]
    lookup_vectors = []
    for count, eid in [(3, 0xFFFF), (3, 0), (3, 2), (3, 12), (3, 0x1005), (3, 0x5200), (3, 0x1006), (0, 0x1005), (0, 2)]:
        mem = base_lookup_mem + [(ENTITY_COUNT, struct.pack("<i", count))]
        eax, _, _ = run(read, 0x007B4D18, 0, [eid], memory=mem)
        lookup_vectors.append({"entityCount": count, "entityId": eid, "foundAddress": eax})
    write("007B4D18.json", lookup_vectors)

    # 2. 0x007BA9EC: ClassifyEntityKind.
    kind_vectors = []
    for eid in (0xFFFF, 0x0000, 0x0005, 0x1005, 0x4001, 0x5123, 0xAFFF):
        eax, _, _ = run(read, 0x007BA9EC, 0, [eid])
        kind_vectors.append({"entityId": eid, "kind": eax & 0xFFFF})
    write("007BA9EC.json", kind_vectors)

    # 3. 0x0078B26C: HasNonFiniteComponent (2D vector __thiscall ecx -> float[2]).
    vec2_vectors = []
    for x_bits, y_bits in [
        (0x3F800000, 0xC0200000),  # (1.0f, -2.5f)
        (0x80000000, 0x00000000),  # (-0.0f, +0.0f)
        (0x7F800000, 0x00000000),  # (+inf, 0)
        (0x00000000, 0xFF800000),  # (0, -inf)
        (0x7FC00001, 0x3F800000),  # (nan, 1.0f)
        (0x3F800000, 0xFFC00000),  # (1.0f, qnan)
    ]:
        mem = [(PAYLOAD, struct.pack("<II", x_bits, y_bits))]
        eax, _, _ = run(read, 0x0078B26C, 0, [], registers={"ecx": PAYLOAD}, memory=mem)
        vec2_vectors.append({"xBits": x_bits, "yBits": y_bits, "nonFinite": eax != 0})
    write("0078B26C.json", vec2_vectors)

    # 4. 0x006A70EC: GetTechniqueTableLimit.
    tech_vectors = []
    for mode in (-1, 0, 1, 2):
        eax, _, _ = run(read, 0x006A70EC, 0, [], memory=[(CHALLENGE_MODE, struct.pack("<i", mode))])
        tech_vectors.append({"mode": mode, "limit": eax})
    write("006A70EC.json", tech_vectors)

    # 5. 0x006ACF4D / 0x006ACF48: IsValidActionSlot.
    slot_vectors = []
    for val in (-32768, -1, 0, 18, 19, 32767):
        eax, _, _ = run(read, 0x006ACF4D, 0, [], registers={"eax": val & 0xFFFF})
        slot_vectors.append({"value": val, "valid": eax != 0})
    write("006ACF4D.json", slot_vectors)

    # 6. 0x006AD144: IsValidSubSlot.
    subslot_vectors = []
    for val in (0, 15, 16, 255):
        eax, _, _ = run(read, 0x006AD144, 0, [val])
        subslot_vectors.append({"value": val, "valid": eax != 0})
    write("006AD144.json", subslot_vectors)

    # 7. Subcommand validators 0x006A979C..0x006A9EA4 (excluding 0x006A98E8).
    # Keep player slot 2 (non-local when displayId=0) and player slot 0 (local when displayId=0),
    # plus entity 0x1005 (kind != 0) and 0x0200 (kind == 0) in ENTITY_TABLE.
    table2 = [make_entity_obj(0x0200), make_entity_obj(0x1005)]
    val_base_mem = [
        (SLOTS_BASE, struct.pack("<12I", PLAYER_OBJ, 0, PLAYER_OBJ, *([0] * 9))),
        (PLAYER_OBJ, bytes(0x340)),
        (ENTITY_OBJ_A, table2[0]),
        (ENTITY_OBJ_B, table2[1]),
        (ENTITY_TABLE, struct.pack("<2I", ENTITY_OBJ_A, ENTITY_OBJ_B) + bytes(657 * 4)),
        (ENTITY_COUNT, struct.pack("<i", 2)),
    ]

    def run_val(addr, payload_bytes, allow_local=0, display_id=0, challenge_mode=0):
        mem = val_base_mem + [
            (ALLOW_LOCAL, struct.pack("<i", allow_local)),
            (DISPLAY_ID, struct.pack("<I", display_id)),
            (CHALLENGE_MODE, struct.pack("<i", challenge_mode)),
            (PAYLOAD, payload_bytes.ljust(64, b"\x00")),
        ]
        eax, _, _ = run(read, addr, 0, [], registers={"ecx": PAYLOAD, "fpcw": 0x027F}, memory=mem)
        return eax != 0

    def pkt(u16_0=0, eid=2, rest=b""):
        return struct.pack("<HH", u16_0, eid) + rest

    validator_cases = []
    def add_case(addr, payload_bytes, allow_local=0, display_id=0, challenge_mode=0):
        expected = run_val(addr, payload_bytes, allow_local, display_id, challenge_mode)
        validator_cases.append({
            "address": f"0x{addr:08X}",
            "allowLocal": allow_local,
            "displayId": display_id,
            "challengeMode": challenge_mode,
            "payloadHex": payload_bytes.ljust(32, b"\x00").hex(),
            "expected": expected,
        })

    # 0x006A97C0 CanApplyToTarget + 0x006A9E70 ValidateTargetOnly
    for addr in (0x006A97C0, 0x006A9E70):
        add_case(addr, pkt(0, 2), allow_local=0, display_id=0)
        add_case(addr, pkt(0, 0), allow_local=0, display_id=0)  # blocked local
        add_case(addr, pkt(0, 0), allow_local=1, display_id=0)  # allowed local
        add_case(addr, pkt(0, 1), allow_local=1, display_id=0)  # missing slot
    # 0x006A979C ValidateByteRange29
    add_case(0x006A979C, pkt(0, 2, bytes([29])))
    add_case(0x006A979C, pkt(0, 2, bytes([30])))
    add_case(0x006A979C, pkt(0, 2, bytes([255])))
    # 0x006A9800 ValidateEntityAt4AndNonNegative6
    add_case(0x006A9800, struct.pack("<HHHh", 0, 0, 2, 0))
    add_case(0x006A9800, struct.pack("<HHHh", 0, 0, 2, -1))
    add_case(0x006A9800, struct.pack("<HHHh", 0, 0, 99, 5))
    # 0x006A9828 ValidateInt32Below13
    add_case(0x006A9828, pkt(0, 2, struct.pack("<i", 12)))
    add_case(0x006A9828, pkt(0, 2, struct.pack("<i", 13)))
    add_case(0x006A9828, pkt(0, 2, struct.pack("<i", -1)))
    # 0x006A9850 ValidateLocalGuardAndInt32UpTo18 (ignores entity table!)
    add_case(0x006A9850, pkt(0, 99, struct.pack("<i", 18)), allow_local=0, display_id=0)
    add_case(0x006A9850, pkt(0, 0, struct.pack("<i", 18)), allow_local=0, display_id=0)
    add_case(0x006A9850, pkt(0, 2, struct.pack("<i", 19)), allow_local=0, display_id=0)
    # 0x006A9888 ValidateInt32UpTo18AndVector3
    add_case(0x006A9888, pkt(0, 2, struct.pack("<ifff", 18, 1.0, 2.0, -3.0)))
    add_case(0x006A9888, pkt(0, 2, struct.pack("<iIII", 18, 0x3F800000, 0x7FC00000, 0)))
    add_case(0x006A9888, pkt(0, 2, struct.pack("<ifff", -1, 1.0, 2.0, 3.0)))
    # 0x006A98C0 ValidateInt32UpTo18
    add_case(0x006A98C0, pkt(0, 2, struct.pack("<i", 0)))
    add_case(0x006A98C0, pkt(0, 2, struct.pack("<i", 19)))
    # 0x006A996C ValidateInt32At8Below13
    add_case(0x006A996C, pkt(0, 2, struct.pack("<ii", -99, 12)))
    add_case(0x006A996C, pkt(0, 2, struct.pack("<ii", 0, 13)))
    # 0x006A9994 ValidateInt32UpTo30
    add_case(0x006A9994, pkt(0, 2, struct.pack("<i", 30)))
    add_case(0x006A9994, pkt(0, 2, struct.pack("<i", 31)))
    # 0x006A99BC ValidateActionVector3
    add_case(0x006A99BC, pkt(0, 2, struct.pack("<hhifff", 0, 18, 0, 1.0, 2.0, 3.0)))
    add_case(0x006A99BC, pkt(0, 2, struct.pack("<hhifff", -1, 18, 0, 1.0, 2.0, 3.0)))
    add_case(0x006A99BC, pkt(0, 2, struct.pack("<hhifff", 0, 19, 0, 1.0, 2.0, 3.0)))
    add_case(0x006A99BC, pkt(0, 2, struct.pack("<hhiIII", 0, 5, 0, 0, 0, 0x7F800000)))
    # 0x006A99FC ValidateVector2AndNonNegativeFloat
    add_case(0x006A99FC, pkt(0, 2, struct.pack("<ifff", 0, 1.0, -2.0, 0.0)))
    add_case(0x006A99FC, pkt(0, 2, struct.pack("<ifff", 0, 1.0, -2.0, -0.01)))
    add_case(0x006A99FC, pkt(0, 2, struct.pack("<iIIf", 0, 0x7FC00000, 0, 1.0)))
    add_case(0x006A99FC, pkt(0, 2, struct.pack("<iffI", 0, 1.0, 2.0, 0x7FC00000)))
    # 0x006A9A34 ValidateSubTargetAction
    add_case(0x006A9A34, struct.pack("<HHihH", 0, 0, 2, 0, 0x0200))
    add_case(0x006A9A34, struct.pack("<HHihH", 0, 0, 2, 0, 0x1005))  # kind != 0
    add_case(0x006A9A34, struct.pack("<HHihH", 0, 0, 3, 0, 0x0200))  # cat > 2
    add_case(0x006A9A34, struct.pack("<HHihH", 0, 0, 1, -1, 0x0200))
    # 0x006A9A78 ValidateTargetAndSlotArray
    add_case(0x006A9A78, pkt(0, 0, struct.pack("<8h", 0, 1, 2, 3, 4, 5, 6, 1)))
    add_case(0x006A9A78, pkt(0, 0, struct.pack("<8h", 0, 1, 2, -1, 4, 5, 6, 1)))
    add_case(0x006A9A78, pkt(0, 0, struct.pack("<8h", 0, 1, 2, 3, 4, 5, 6, 2)))
    # 0x006A9ADC ValidateZeroKindSecondaryEntity
    add_case(0x006A9ADC, pkt(0, 2, struct.pack("<H", 0x0200)))
    add_case(0x006A9ADC, pkt(0, 2, struct.pack("<H", 0x1005)))
    # 0x006A9B0C ValidateNonNegativeInt16
    add_case(0x006A9B0C, pkt(0, 2, struct.pack("<h", 0)))
    add_case(0x006A9B0C, pkt(0, 2, struct.pack("<h", -1)))
    # 0x006A9B30 ValidateScalar0To10
    add_case(0x006A9B30, pkt(0, 2, struct.pack("<f", 0.0)))
    add_case(0x006A9B30, pkt(0, 2, struct.pack("<f", 10.0)))
    add_case(0x006A9B30, pkt(0, 2, struct.pack("<f", 10.1)))
    add_case(0x006A9B30, pkt(0, 2, struct.pack("<f", -0.1)))
    add_case(0x006A9B30, pkt(0, 2, struct.pack("<I", 0x7FC00000)))
    # 0x006A9B68 ValidateModeAndVector3 (notice offset+8 allows negative!)
    add_case(0x006A9B68, pkt(0, 2, struct.pack("<hhifff", 1, 0, -5, 1.0, 2.0, 3.0)))
    add_case(0x006A9B68, pkt(0, 2, struct.pack("<hhifff", 1, 0, 19, 1.0, 2.0, 3.0)))
    add_case(0x006A9B68, pkt(0, 2, struct.pack("<hhifff", 2, 0, 5, 1.0, 2.0, 3.0)))
    add_case(0x006A9B68, pkt(0, 2, struct.pack("<hhiIII", 0, 0, 5, 0xFF800000, 0, 0)))
    # 0x006A9BAC ValidateVector2
    add_case(0x006A9BAC, pkt(0, 2, struct.pack("<ff", 1.0, 2.0)))
    add_case(0x006A9BAC, pkt(0, 2, struct.pack("<II", 0x3F800000, 0x7F800000)))
    # 0x006A9BD8 ValidateMode3At6
    add_case(0x006A9BD8, pkt(0, 2, struct.pack("<hh", -1, 2)))
    add_case(0x006A9BD8, pkt(0, 2, struct.pack("<hh", 0, 3)))
    add_case(0x006A9BD8, pkt(0, 2, struct.pack("<hh", 0, -1)))
    # 0x006A9C00 ValidateInt32ListHeader
    add_case(0x006A9C00, pkt(0, 2, struct.pack("<ihhh h", 2, 0, 1, 0, 2)))
    add_case(0x006A9C00, pkt(0, 2, struct.pack("<ihhh h", 2, 0, 1, 0, -1)))
    add_case(0x006A9C00, pkt(0, 2, struct.pack("<i", 11)))
    # 0x006A9C48 ValidateCompactList & 0x006A9C8C ValidateCompactHeader (placed at offset +4)
    add_case(0x006A9C48, pkt(0, 2, struct.pack("<bbbb Hhhh", 18, 0, 0, 2, 0, 5, 0, 9)))
    add_case(0x006A9C48, pkt(0, 2, struct.pack("<bbbb Hhhh", 18, 0, 0, 2, 0, 5, 0, -1)))
    add_case(0x006A9C48, pkt(0, 2, struct.pack("<bbbb H", -1, 0, 0, 0, 0)))
    add_case(0x006A9C48, pkt(0, 2, struct.pack("<bbbb H", 0, -1, 0, 0, 0)))
    add_case(0x006A9C48, pkt(0, 2, struct.pack("<bbbb H", 0, 0, 0, 11, 0)))
    add_case(0x006A9C8C, struct.pack("<bbbb", 0, 0, 0, 10))
    add_case(0x006A9C8C, struct.pack("<bbbb", -1, 0, 0, 0))
    # 0x006A9CC0 ValidateSubSlot
    add_case(0x006A9CC0, pkt(0, 2, bytes([15])))
    add_case(0x006A9CC0, pkt(0, 2, bytes([16])))
    # 0x006A9CEC ValidateActionSlot
    add_case(0x006A9CEC, pkt(0, 2, struct.pack("<h", 18)))
    add_case(0x006A9CEC, pkt(0, 2, struct.pack("<h", -1)))
    # 0x006A9D18 ValidateExtendedList & 0x006A9D5C ValidateExtendedHeader
    add_case(0x006A9D18, pkt(0, 2, struct.pack("<bbhhh hh h", -1, 0, 2, 0, 0, 0, 3, 4)))
    add_case(0x006A9D18, pkt(0, 2, struct.pack("<bbhhh hh h", 5, 0, 2, 0, 0, 0, 3, -1)))
    add_case(0x006A9D18, pkt(0, 2, struct.pack("<bbhhh", 6, 0, 0, 0, 0)))
    add_case(0x006A9D5C, struct.pack("<bbhhh", -2, 0, 0, 0, 0))
    add_case(0x006A9D5C, struct.pack("<bbhhh", 5, 0, 10, 0, 0))
    add_case(0x006A9D5C, struct.pack("<bbhhh", 0, 0, 11, 0, 0))
    # 0x006A9D9C ValidateNonNegative6AndVector2
    add_case(0x006A9D9C, pkt(0, 2, struct.pack("<hhff", -5, 0, 1.0, 2.0)))
    add_case(0x006A9D9C, pkt(0, 2, struct.pack("<hhff", 0, -1, 1.0, 2.0)))
    add_case(0x006A9D9C, pkt(0, 2, struct.pack("<hhIf", 0, 0, 0x7FC00000, 2.0)))
    # 0x006A9DCC ValidateTechniqueIndex
    add_case(0x006A9DCC, pkt(0, 2, struct.pack("<h", 55)), challenge_mode=0)
    add_case(0x006A9DCC, pkt(0, 2, struct.pack("<h", 56)), challenge_mode=0)
    add_case(0x006A9DCC, pkt(0, 2, struct.pack("<h", 71)), challenge_mode=1)
    add_case(0x006A9DCC, pkt(0, 2, struct.pack("<h", 72)), challenge_mode=1)
    add_case(0x006A9DCC, pkt(0, 2, struct.pack("<h", -1)), challenge_mode=2)
    add_case(0x006A9DCC, pkt(0, 2, struct.pack("<h", -2)), challenge_mode=0)
    # 0x006A9E04 ValidateTwoVector3s
    add_case(0x006A9E04, pkt(0, 2, struct.pack("<iffffff", 0, 1, 2, 3, 4, 5, 6)))
    add_case(0x006A9E04, pkt(0, 2, struct.pack("<ifffIf", 0, 1, 2, 3, 0x7F800000, 5)))
    # 0x006A9E44 ValidateVector3
    add_case(0x006A9E44, pkt(0, 2, struct.pack("<ifff", 0, 1, 2, 3)))
    add_case(0x006A9E44, pkt(0, 2, struct.pack("<iffI", 0, 1, 2, 0x7FC00000)))
    # 0x006A9EA4 ValidateMode4AndNonNegative6
    add_case(0x006A9EA4, pkt(0, 2, struct.pack("<hh", 3, 0)))
    add_case(0x006A9EA4, pkt(0, 2, struct.pack("<hh", 4, 0)))
    add_case(0x006A9EA4, pkt(0, 2, struct.pack("<hh", 0, -1)))
    write("006A979C.json", validator_cases)

    # 8. 0x006A9E84 ResetActionScalars & 0x006A9ED4 ClearCommandHeader.
    _, _, cap_scalars = run(
        read,
        0x006A9E84,
        0,
        [],
        memory=[(SCALAR_BASE, struct.pack("<3f", 9.0, 9.0, 9.0))],
        capture=[(SCALAR_BASE, 12)],
    )
    eax_clr, _, cap_clr = run(
        read,
        0x006A9ED4,
        0,
        [],
        registers={"ecx": PAYLOAD},
        memory=[(PAYLOAD, b"\x11\x22\x33\x44\x55\x66\x77\x88\x99\xAA\xBB\xCC")],
        capture=[(PAYLOAD, 12)],
    )
    write("006A9E84.json", [{
        "scalars": list(struct.unpack("<3f", cap_scalars[SCALAR_BASE])),
        "clearedHex": cap_clr[PAYLOAD].hex(),
        "returnedPointer": eax_clr == PAYLOAD,
    }])

    # 9. 0x006A9EE0..0x006AA01C PlayerActionStateTable operations.
    PLAYER_ACT1 = 0x40040000
    PLAYER_ACT2 = 0x40041000
    p1 = bytearray(0x340)
    struct.pack_into("<h", p1, 0x32C, 1)
    p2 = bytearray(0x340)
    struct.pack_into("<h", p2, 0x32C, 2)
    flag_base_mem = [
        (SLOTS_BASE, struct.pack("<12I", PLAYER_ACT1, PLAYER_ACT2, *([0] * 10))),
        (PLAYER_ACT1, bytes(p1)),
        (PLAYER_ACT2, bytes(p2)),
    ]

    def run_flag_op(addr, stack_args, initial_table):
        mem = flag_base_mem + [(FLAG_TABLE, bytes(initial_table))]
        eax, _, cap = run(read, addr, 0, stack_args, memory=mem, capture=[(FLAG_TABLE, 12 * 8)])
        return eax, cap[FLAG_TABLE]

    flag_cases = []
    # Ready vs not-ready vs empty slot checks across 0x006A9F0C, 0x006A9EE0, 0x006A9F90, 0x006A9F60, 0x006A9FE8, 0x006A9FBC, 0x006A9F34, 0x006AA01C
    table = bytes(12 * 8)
    for slot in (0, 1, 2):
        ready_eax, _ = run_flag_op(0x006A9F0C, [slot], table)
        eax_set, tbl_set = run_flag_op(0x006A9EE0, [slot], table)
        has0, _ = run_flag_op(0x006A9F60, [slot], tbl_set)
        hasboth0, _ = run_flag_op(0x006A9FE8, [slot], tbl_set)
        _, tbl_both = run_flag_op(0x006A9F90, [slot], tbl_set)
        hasboth1, _ = run_flag_op(0x006A9FE8, [slot], tbl_both)
        _, tbl_clr1 = run_flag_op(0x006A9FBC, [slot], tbl_both)
        hasboth2, _ = run_flag_op(0x006A9FE8, [slot], tbl_clr1)
        has0_after_clr1, _ = run_flag_op(0x006A9F60, [slot], tbl_clr1)
        _, tbl_clrall = run_flag_op(0x006A9F34, [slot], tbl_both)
        _, tbl_param = run_flag_op(0x006AA01C, [slot, 0x12345678], tbl_clrall)
        flags_after_set, param_after_param = struct.unpack_from("<Ii", tbl_set, slot * 8)[0], struct.unpack_from("<Ii", tbl_param, slot * 8)[1]
        flags_after_both = struct.unpack_from("<I", tbl_both, slot * 8)[0]
        flags_after_clr1 = struct.unpack_from("<I", tbl_clr1, slot * 8)[0]
        flags_after_clrall = struct.unpack_from("<I", tbl_clrall, slot * 8)[0]
        flag_cases.append({
            "slot": slot,
            "ready": ready_eax != 0,
            "flagsAfterSet": flags_after_set,
            "hasPendingAfterSet": has0 != 0,
            "hasBothAfterSet": hasboth0 != 0,
            "flagsAfterBoth": flags_after_both,
            "hasBothAfterBoth": hasboth1 != 0,
            "flagsAfterClear1": flags_after_clr1,
            "hasBothAfterClear1": hasboth2 != 0,
            "hasPendingAfterClear1": has0_after_clr1 != 0,
            "flagsAfterClearAll": flags_after_clrall,
            "parameterAfterSet": param_after_param,
        })
    write("006A9EE0.json", flag_cases)


def player_status_vectors(read):
    """Generate golden vectors for Batch 23 player stats, buffs, status flags, appearance, and position trail."""
    SLOTS_BASE = 0x00A94254
    ACTIVE_MAP = 0x00ACA374
    ALLOW_LOCAL = 0x00AAECF0
    DISPLAY_ID = 0x00A9C4F4
    PLAYER_OBJ = 0x40050000
    STATS_OBJ = 0x40052000
    DELTAS_OBJ = 0x40053000
    RECORD_OBJ = 0x40054000
    PAYLOAD = 0x40055000

    def slot_mem(player_bytes, allow_local=1, display_id=0, active_map=7):
        slots = [PLAYER_OBJ] + [0] * 11
        return [
            (SLOTS_BASE, struct.pack("<12I", *slots)),
            (PLAYER_OBJ, bytes(player_bytes)),
            (ALLOW_LOCAL, struct.pack("<i", allow_local)),
            (DISPLAY_ID, struct.pack("<I", display_id)),
            (ACTIVE_MAP, struct.pack("<i", active_map)),
        ]

    # 1. 0x0068C574: ApplyCappedStatDelta (__usercall eax=&current, edx=&delta, cx=maximum).
    capped_vectors = []
    for cur, delta, maximum in [(100, 50, 200), (180, 50, 200), (50, -30, 200), (20, -50, 200), (100, 0, 200)]:
        mem = [(STATS_OBJ, struct.pack("<h", cur)), (DELTAS_OBJ, struct.pack("<h", delta))]
        run(read, 0x0068C574, 0, [], registers={"eax": STATS_OBJ, "edx": DELTAS_OBJ, "ecx": maximum & 0xFFFF}, memory=mem,
            capture=[(STATS_OBJ, 2), (DELTAS_OBJ, 2)])
        _, _, cap = run(read, 0x0068C574, 0, [], registers={"eax": STATS_OBJ, "edx": DELTAS_OBJ, "ecx": maximum & 0xFFFF}, memory=mem,
                        capture=[(STATS_OBJ, 2), (DELTAS_OBJ, 2)])
        capped_vectors.append({
            "current": cur, "delta": delta, "maximum": maximum,
            "outCurrent": struct.unpack("<h", cap[STATS_OBJ])[0],
            "outDelta": struct.unpack("<h", cap[DELTAS_OBJ])[0],
        })
    write("0068C574.json", capped_vectors)

    # 2. 0x0068C5C0: ApplyStatDeltas (__thiscall ecx=player, [esp+4]=deltasPtr).
    stat_cases = []
    for cur_s, cur_exp, del_s, del_exp in [
        ([100, 200, 300, 50, 75, 10], 5000, [25, -50, -400, 100, -100, 32760], -6000),
        ([10, 0, 10, 0, 10, 0], 10, [-20, 15, -5, 5, 0, -1], 25),
    ]:
        pbuf = bytearray(0x980)
        struct.pack_into("<I", pbuf, 0x320, STATS_OBJ)
        sbuf = bytearray(0x40)
        for idx, val in enumerate(cur_s):
            struct.pack_into("<h", sbuf, idx * 2, val)
        struct.pack_into("<i", sbuf, 0x1C, cur_exp)
        dbuf = bytearray(0x40)
        for idx, val in enumerate(del_s):
            struct.pack_into("<h", dbuf, idx * 2, val)
        struct.pack_into("<i", dbuf, 0x1C, del_exp)
        mem = [(PLAYER_OBJ, bytes(pbuf)), (STATS_OBJ, bytes(sbuf)), (DELTAS_OBJ, bytes(dbuf))]
        _, _, cap = run(read, 0x0068C5C0, 0, [DELTAS_OBJ], registers={"ecx": PLAYER_OBJ}, memory=mem,
                        capture=[(STATS_OBJ, 0x20), (DELTAS_OBJ, 0x20)])
        stat_cases.append({
            "inShorts": cur_s, "inExp": cur_exp, "inDeltaShorts": del_s, "inDeltaExp": del_exp,
            "outShorts": [struct.unpack_from("<h", cap[STATS_OBJ], i * 2)[0] for i in range(6)],
            "outExp": struct.unpack_from("<i", cap[STATS_OBJ], 0x1C)[0],
            "outDeltaShorts": [struct.unpack_from("<h", cap[DELTAS_OBJ], i * 2)[0] for i in range(6)],
            "outDeltaExp": struct.unpack_from("<i", cap[DELTAS_OBJ], 0x1C)[0],
        })
    write("0068C5C0.json", stat_cases)

    # 3. 0x006900C0: ExpireBuffOrDebuff.
    buff_cases = []
    for cat in (0, 1, 2, 3, 9):
        pbuf = bytearray(0x980)
        struct.pack_into("<I", pbuf, 0x30, 0x7F)
        struct.pack_into("<hhhh", pbuf, 0x2C4, 150, 210, 300, 120)
        struct.pack_into("<hhhh", pbuf, 0x2CC, 500, 600, 700, 800)
        struct.pack_into("<IfI", pbuf, 0x25C, 1, 0.25, 100)
        struct.pack_into("<IfI", pbuf, 0x268, 2, 0.33, 200)
        struct.pack_into("<IfI", pbuf, 0x274, 11, -0.25, 300)
        struct.pack_into("<IfI", pbuf, 0x280, 12, 0.15, 400)
        eax, _, cap = run(read, 0x006900C0, 0, [cat, 0], registers={"ecx": PLAYER_OBJ, "fpcw": 0x027F},
                          memory=[(PLAYER_OBJ, bytes(pbuf))], capture=[(PLAYER_OBJ, 0x2E0)])
        out = cap[PLAYER_OBJ]
        buff_cases.append({
            "category": cat,
            "returnValue": eax,
            "effectFlags": struct.unpack_from("<I", out, 0x30)[0],
            "statsEffective": list(struct.unpack_from("<hhhh", out, 0x2CC)),
            "slots": [
                list(struct.unpack_from("<IfI", out, off)) for off in (0x25C, 0x268, 0x274, 0x280)
            ],
        })
    write("006900C0.json", buff_cases)

    # 4. 0x0068BFE0 (GetCureNeedMask) & 0x0068FB00 (CanReceiveSupportEffect) & 0x00693468 (IsActiveOnCurrentMap).
    query_cases = []
    for hp, max_hp, tp, max_tp, eff, s2, s3, st_flags, cbt_flags, map_id in [
        (100, 100, 50, 50, 0, 0, 0, 0, 2, 7),
        (99, 100, 50, 50, 0, 0, 0, 2, 2, 7),
        (100, 100, 49, 50, 1, 0, 0, 0, 0x400000, 8),
        (100, 100, 50, 50, 0, 11, 0, 4, 2, 7),
        (100, 100, 50, 50, 0x20, 0, 12, 1, 2, 7),
    ]:
        pbuf = bytearray(0x980)
        struct.pack_into("<hh", pbuf, 0x334, hp, tp)
        struct.pack_into("<hh", pbuf, 0x2BC, max_hp, max_tp)
        struct.pack_into("<I", pbuf, 0x30, eff)
        struct.pack_into("<i", pbuf, 0x274, s2)
        struct.pack_into("<i", pbuf, 0x280, s3)
        struct.pack_into("<I", pbuf, 0x328, cbt_flags)
        struct.pack_into("<I", pbuf, 0x33C, st_flags)
        struct.pack_into("<i", pbuf, 0x14, map_id)
        mem = slot_mem(pbuf)
        cure, _, _ = run(read, 0x0068BFE0, 0, [], registers={"ecx": PLAYER_OBJ}, memory=mem)
        supp, _, _ = run(read, 0x0068FB00, 0, [], registers={"ecx": PLAYER_OBJ}, memory=mem)
        active, _, _ = run(read, 0x00693468, 0, [PLAYER_OBJ], memory=mem)
        query_cases.append({
            "hp": hp, "maxHp": max_hp, "tp": tp, "maxTp": max_tp, "effectFlags": eff,
            "slot2Id": s2, "slot3Id": s3, "statusFlags": st_flags, "combatFlags": cbt_flags, "mapId": map_id,
            "cureMask": cure, "canSupport": supp != 0, "isActiveMap": active != 0,
        })
    write("0068BFE0.json", query_cases)

    # 5. 0x00689714 (RecordPositionHistory), 0x00687E80 (SetBodyColorChannels), 0x00687EB0 (PackAccessoryFlags), 0x0068C454/5C/70.
    pbuf = bytearray(0x980)
    struct.pack_into("<fff", pbuf, 0x38, 10.5, 2.0, -4.25)
    struct.pack_into("<fff", pbuf, 0x44, 0.0, 2.0, 0.0)
    struct.pack_into("<i", pbuf, 0x784, 15)  # wraps to 0
    struct.pack_into("<i", pbuf, 0x36C, 0x4321)
    struct.pack_into("<b", pbuf, 0x961, -3)
    struct.pack_into("<i", pbuf, 0x964, 9)
    rec = bytearray(0x320)
    rec[0x2CF], rec[0x2EB], rec[0x307] = 0xAA, 0xBB, 0xCC
    rec[0x1D3], rec[0x1EF], rec[0x20B], rec[0x227] = 0x11, 0x22, 0x33, 0x44
    mem = [(PLAYER_OBJ, bytes(pbuf)), (RECORD_OBJ, bytes(rec))]
    _, _, cap_trail = run(read, 0x00689714, 0, [], registers={"ecx": PLAYER_OBJ, "fpcw": 0x027F}, memory=mem, capture=[(PLAYER_OBJ, 0x980)])
    mem2 = [(PLAYER_OBJ, bytes(cap_trail[PLAYER_OBJ])), (RECORD_OBJ, bytes(rec))]
    run(read, 0x00687E80, 0, [RECORD_OBJ], registers={"ecx": PLAYER_OBJ}, memory=mem2)
    _, _, cap_col = run(read, 0x00687E80, 0, [RECORD_OBJ], registers={"ecx": PLAYER_OBJ}, memory=mem2, capture=[(PLAYER_OBJ, 0x980)])
    packed_eax, _, _ = run(read, 0x00687EB0, 0, [RECORD_OBJ], registers={"ecx": PLAYER_OBJ}, memory=mem2)
    cls_eax, _, _ = run(read, 0x0068C454, 0, [], registers={"ecx": PLAYER_OBJ}, memory=mem2)
    sec_eax, _, _ = run(read, 0x0068C470, 0, [], registers={"ecx": PLAYER_OBJ}, memory=mem2)
    clamp_results = [run(read, 0x0068C45C, 0, [v])[0] for v in (-1, 0, 11, 12)]
    write("00689714.json", [{
        "historyIndex": struct.unpack_from("<i", cap_col[PLAYER_OBJ], 0x784)[0],
        "slot0XZ": list(struct.unpack_from("<ff", cap_col[PLAYER_OBJ], 0x788)),
        "prevPos": list(struct.unpack_from("<fff", cap_col[PLAYER_OBJ], 0x44)),
        "prevHeading": struct.unpack_from("<i", cap_col[PLAYER_OBJ], 0x374)[0],
        "colors": list(cap_col[PLAYER_OBJ][0x344:0x347]),
        "packedFlags": packed_eax,
        "classId": struct.unpack("<i", struct.pack("<I", cls_eax))[0],
        "sectionId": sec_eax,
        "clampedSlots": clamp_results,
    }])

    # 6. Subcommands 0x0068D830, 0x0068FFBC, 0x0069B418, 0x0069B640.
    p0 = bytearray(0x980)
    struct.pack_into("<I", p0, 0x33C, 0x201)
    struct.pack_into("<I", p0, 0x30, 0xF0)
    struct.pack_into("<i", p0, 0x14, 7)
    base_sub_mem = slot_mem(p0, allow_local=1, display_id=0, active_map=7)
    _, _, c_d8 = run(read, 0x0068D830, 0, [PAYLOAD], memory=base_sub_mem + [(PAYLOAD, struct.pack("<HH", 0, 0))], capture=[(PLAYER_OBJ, 0x370)])
    _, _, c_ff = run(read, 0x0068FFBC, 0, [PAYLOAD], memory=base_sub_mem + [(PAYLOAD, struct.pack("<HHII", 0, 0, 0x0F, 0x0A))], capture=[(PLAYER_OBJ, 0x370)])
    _, _, c_b4 = run(read, 0x0069B418, 0, [PAYLOAD], memory=base_sub_mem + [(PAYLOAD, struct.pack("<HHi", 0, 0, 42))], capture=[(PLAYER_OBJ, 0x370)])
    _, _, c_b6 = run(read, 0x0069B640, 0, [PAYLOAD], memory=base_sub_mem + [(PAYLOAD, struct.pack("<HHH", 0, 5, 0xFFFF))], capture=[(PLAYER_OBJ, 0x370)])
    write("0068D830.json", [{
        "statusAfterClearBit0": struct.unpack_from("<I", c_d8[PLAYER_OBJ], 0x33C)[0],
        "effectAfterUpdate": struct.unpack_from("<I", c_ff[PLAYER_OBJ], 0x30)[0],
        "externalEffectAfterSet": struct.unpack_from("<i", c_b4[PLAYER_OBJ], 0x364)[0],
        "statusAfterClearLock": struct.unpack_from("<I", c_b6[PLAYER_OBJ], 0x33C)[0],
    }])


def controller_button_vectors(read):
    """Generate golden vectors for Batch 24 ControllerButtonState bitmask remapping and repeat scheduling."""
    BTN_OBJ = 0x40060000
    masks = struct.unpack("<12I", read(0x00A0F644, 48))
    aux_masks = struct.unpack("<2I", read(0x00A0F674, 8))
    repeat_masks = struct.unpack("<2I", read(0x00A0F684, 8))

    map_cases = []
    for raw_mask in (0, 0x00010000, 0x00020000, 0x00040000, 0x00080000, 0x00100000, 0x01000000, 0x0F0F0025):
        eax_clear, _, _ = run(read, 0x007C070C, 0, [raw_mask])
        eax_src, _, _ = run(read, 0x007C09A0, 0, [raw_mask])
        eax_exp, _, _ = run(read, 0x007C0E84, 0, [raw_mask])
        map_cases.append({
            "rawMask": raw_mask,
            "mapToClear": eax_clear,
            "remapSourceOnly": eax_src,
            "expandMapped": eax_exp,
        })
    write("007C070C.json", [{
        "masks": list(masks),
        "auxMasks": list(aux_masks),
        "repeatMasks": list(repeat_masks),
        "cases": map_cases,
    }])

    # 0x007C09FC (IsPressedOrRepeating), 0x007C0EF8 (IsRepeating), 0x007C1294 (CopyDefaultMappingMasks), 0x007C12F8 (ClearState).
    rep_cases = []
    obj = bytearray(0x60)
    struct.pack_into("<I", obj, 0x4C, 0x00000010)
    # Channel 0 (SourceBit0 -> 0x00010000): held = 13 -> elapsed = 13 - 10 - 1 = 2 (matches interval 2, fails interval 3)
    # Channel 12 (RepeatMask12 -> 0x00000020): held = 17 -> elapsed = 17 - 10 - 1 = 6
    struct.pack_into("<h", obj, 0x2C + 0 * 2, 13)
    struct.pack_into("<h", obj, 0x2C + 12 * 2, 17)
    mem_obj = [(BTN_OBJ, bytes(obj))]
    for mask, delay, interval in [
        (0, 10, 2),
        (0x00100000, 10, 2),       # cleared to 0 by Map
        (0x00000010, 10, 2),       # matches Buttons (0x10)
        (0x00010000, 10, 2),       # repeat matches channel 0
        (0x00010000, 10, 3),       # fails interval 3
        (0x00000020, 10, 3),       # repeat matches channel 12 (RepeatMask12)
        (0x00000020, 17, 2),       # initialDelay too high
    ]:
        e1, _, _ = run(read, 0x007C09FC, 0, [mask, delay, interval], registers={"ecx": BTN_OBJ}, memory=mem_obj)
        e2, _, _ = run(read, 0x007C0EF8, 0, [mask, delay, interval], registers={"ecx": BTN_OBJ}, memory=mem_obj)
        rep_cases.append({
            "mask": mask, "delay": delay, "interval": interval,
            "pressedOrRepeating": e1 != 0,
            "repeatingOnly": e2 != 0,
        })

    copy_eax, _, cap_copy = run(read, 0x007C1294, 0, [], capture=[(0x00AAE948, 24)])
    clr_eax, _, cap_clr = run(read, 0x007C12F8, 0, [], registers={"ecx": BTN_OBJ}, memory=mem_obj, capture=[(BTN_OBJ, 0x50)])
    clr_out = cap_clr[BTN_OBJ]
    write("007C09FC.json", [{
        "cases": rep_cases,
        "copiedMasks": list(struct.unpack("<6I", cap_copy[0x00AAE948])),
        "copyReturn": copy_eax,
        "clearReturn": clr_eax,
        "clearedDeviceIndex": struct.unpack_from("<i", clr_out, 4)[0],
        "clearedButtons": struct.unpack_from("<I", clr_out, 0x4C)[0],
        "clearedCounters": list(struct.unpack_from("<14h", clr_out, 0x2C)),
    }])


def challenge_mode_vectors(read):
    """Generate golden vectors for Batch 25 ChallengeModeManager."""
    SLOTS_BASE = 0x00A94254
    EP_FLAG = 0x00AAFDB8
    ENABLED = 0x00A49510
    STAGE_IDX = 0x00A48BE0
    HAS_COLOR = 0x00A48C00
    COLOR_VAL = 0x00A48C04
    TMR_START = 0x00A48C08
    TOTAL_ELAPSED = 0x00A48C14
    STAGE_ELAPSED = 0x00A48C18
    TM_COUNT = 0x00A48BFC
    TM_TABLE = 0x00A48C48
    BUF_IN = 0x40070000
    BUF_OUT = 0x40071000
    BUF_DEC = 0x40072000

    # 1. Time codec (004DA2E8, 004D953C, 004D9580 fallback + key path, 004D9554, 004D9634, 004D9664, 004D9604).
    pop_cases = [{"value": v, "bits": run(read, 0x004DA2E8, 0, [v])[0]} for v in (0, 1, 0x3938, 0xFFFF, 0x80000001)]
    bounds_cases = [{"seconds": s, "outOfBounds": run(read, 0x004D953C, 0, [], registers={"eax": s})[0] != 0} for s in (0, 59, 60, 1234, 35999, 36000)]

    # Test 0x004D9580 fallback when rand returns 0 repeatedly -> key = 0x3938.
    patch_rand_zero = [(0x008587A5, bytes.fromhex("31C0C3"))]  # xor eax, eax; ret
    encoded_fallback, _, _ = run(read, 0x004D957C, 0, [1845], memory=patch_rand_zero)
    encoded_zero_arg, _, _ = run(read, 0x004D9554, 0, [59], memory=patch_rand_zero)
    encoded_valid_arg, _, _ = run(read, 0x004D9554, 0, [3600], memory=patch_rand_zero)

    decode_cases = []
    for enc in (0, encoded_fallback, encoded_valid_arg, (0x0001 << 16) | 100, (0x3938 << 16) | (10 ^ 0x3938)):
        raw_dec, _, _ = run(read, 0x004D9634, 0, [], registers={"eax": enc})
        clamped_dec, _, _ = run(read, 0x004D9664, 0, [enc])
        valid_dec, _, _ = run(read, 0x004D9604, 0, [enc])
        decode_cases.append({
            "encoded": enc,
            "raw": struct.unpack("<i", struct.pack("<I", raw_dec))[0],
            "orZero": clamped_dec,
            "validated": valid_dec,
        })

    # 2. Obfuscated UTF-16 delta-XOR codec (004D9EEC, 004D9F78) & PlayTime split (004DA01C).
    text = "PSO_TEAM1"
    u16_in = [ord(c) for c in text] + [0]
    in_bytes = struct.pack(f"<{len(u16_in)}H", *u16_in)
    _, _, cap_enc = run(read, 0x004D9EEC, 0, [BUF_OUT, BUF_IN, 12], memory=[(BUF_IN, in_bytes), (BUF_OUT, bytes(32))], capture=[(BUF_OUT, 24)])
    _, _, cap_dec = run(read, 0x004D9F78, 0, [BUF_DEC, BUF_OUT, 12], memory=[(BUF_OUT, bytes(cap_enc[BUF_OUT])), (BUF_DEC, bytes(32))], capture=[(BUF_DEC, 24)])

    time_splits = []
    for total in (0, 59, 3661, 359999, 500000):
        _, _, cap_t = run(read, 0x004DA01C, 0, [total, BUF_OUT, BUF_OUT + 4, BUF_OUT + 8], memory=[(BUF_OUT, bytes(16))], capture=[(BUF_OUT, 12)])
        h, m, s = struct.unpack("<3i", cap_t[BUF_OUT])
        time_splits.append({"totalSeconds": total, "hours": h, "minutes": m, "seconds": s})

    # 3. Episode tables (004D91F8, 004DA114..004DA1AC) & Color pack/unpack (004DA664, 004DA6C8).
    ep_cases = []
    for ep_flag, ep_arg in ((0, -1), (1, -1), (0, 2)):
        mem = [(EP_FLAG, struct.pack("<i", ep_flag))]
        res_ep, _, _ = run(read, 0x004D91F4, 0, [ep_arg], memory=mem)
        flg_off, _, _ = run(read, 0x004DA114, 0, [1000, ep_arg], memory=mem)
        tms_off, _, _ = run(read, 0x004DA138, 0, [1000, ep_arg], memory=mem)
        stg_cnt, _, _ = run(read, 0x004DA158, 0, [ep_arg], memory=mem)
        min_sec, _, _ = run(read, 0x004DA16C, 0, [ep_arg], memory=mem)
        max_sec, _, _ = run(read, 0x004DA194, 0, [ep_arg], memory=mem)
        ep_cases.append({
            "epFlag": ep_flag, "epArg": ep_arg, "resolved": res_ep,
            "flagsOffset": flg_off, "timesOffset": tms_off,
            "stageCount": stg_cnt, "minSeconds": min_sec, "maxSeconds": max_sec,
        })

    col_cases = []
    for rgb555 in (0x0000, 0x7FFF, 0x4215, 0x7C1F):
        mem = [(BUF_IN, struct.pack("<H", rgb555))]
        argb, _, _ = run(read, 0x004DA664, 0, [BUF_IN], memory=mem)
        repacked, _, _ = run(read, 0x004DA6C8, 0, [argb])
        col_cases.append({"rgb555": rgb555, "argb": argb, "repacked": repacked})
    null_argb, _, _ = run(read, 0x004DA664, 0, [0])

    # 4. Teammate table append (004DA7F8), state helpers (004DA0A0, 004DA0C8/E8/FC/1AC/6F0).
    p_name = [ord(c) for c in "HUmar01"] + [0]
    p_bytes = struct.pack(f"<{len(p_name)}H", *p_name)
    mem_tm = [
        (ENABLED, struct.pack("<i", 1)),
        (TM_COUNT, struct.pack("<i", 2)),
        (TM_TABLE, bytes(52 * 16)),
        (BUF_IN, in_bytes),
        (BUF_OUT, p_bytes),
    ]
    tm_ok, _, cap_tm = run(read, 0x004DA7F8, 0, [BUF_IN, BUF_OUT, 12345], memory=mem_tm,
                           capture=[(TM_COUNT, 4), (TM_TABLE + 2 * 52, 52)])
    tm_row = cap_tm[TM_TABLE + 2 * 52]

    slots_mem = [(SLOTS_BASE, struct.pack("<12I", 0x40080000, 0, 0x40080000, 0x40080000, *([0] * 8)))]
    party_cnt, _, _ = run(read, 0x004DA0A0, 0, [], memory=slots_mem)

    state_mem = [
        (ENABLED, struct.pack("<i", 1)),
        (STAGE_IDX, struct.pack("<i", 4)),
        (TMR_START, struct.pack("<i", 0)),
        (TOTAL_ELAPSED, struct.pack("<i", 777)),
        (STAGE_ELAPSED, struct.pack("<4i", 10, 20, 30, 40)),
        (HAS_COLOR, struct.pack("<i", 1)),
        (COLOR_VAL, struct.pack("<i", 0x11223344)),
    ]
    _, _, cap_tmr = run(read, 0x004DA0C8, 0, [], memory=state_mem, capture=[(TMR_START, 4)])
    tot_eax, _, _ = run(read, 0x004DA0E8, 0, [], memory=state_mem)
    stg_eax, _, _ = run(read, 0x004DA0FC, 0, [2], memory=state_mem)
    act_eax, _, _ = run(read, 0x004DA1AC, 0, [], memory=state_mem)
    col_eax, _, _ = run(read, 0x004DA6F0, 0, [], memory=state_mem)

    write("004D9558.json", [{
        "popCases": pop_cases,
        "boundsCases": bounds_cases,
        "encodedFallback": encoded_fallback,
        "encodedZeroArg": encoded_zero_arg,
        "encodedValidArg": encoded_valid_arg,
        "decodeCases": decode_cases,
        "encodedName": list(struct.unpack("<12H", cap_enc[BUF_OUT])),
        "decodedName": list(struct.unpack("<12H", cap_dec[BUF_DEC])),
        "timeSplits": time_splits,
        "episodeCases": ep_cases,
        "colorCases": col_cases,
        "nullColor": null_argb,
        "teammateAdded": tm_ok != 0,
        "teammateNewCount": struct.unpack("<i", cap_tm[TM_COUNT])[0],
        "teammateEncodedTeam": list(struct.unpack_from("<12H", tm_row, 0)),
        "teammateEncodedPlayer": list(struct.unpack_from("<12H", tm_row, 24)),
        "teammateScore": struct.unpack_from("<i", tm_row, 48)[0],
        "partyCount": party_cnt,
        "timerStartedAfterBegin": struct.unpack("<i", cap_tmr[TMR_START])[0],
        "totalElapsed": tot_eax,
        "stage2Elapsed": stg_eax,
        "activeStage": act_eax,
        "rankColorFlag": col_eax,
    }])

    # 5. Batch 26 Challenge record queries & rank/title broadcasts (004DA42C..004DAA7C).
    SYS_REC = 0x40074000
    PLY_REC = 0x40077000
    sys_buf = bytearray(0x29C8)
    # Episode 0 has 9 stages -> times at 10204 + 4 + 4*i (offset 10208..10240).
    # Write 8 valid prior stage times (60..130s using key=0x3938) + 9th stage time (200s).
    def enc_time(sec):
        return (0x3938 << 16) | (sec ^ 0x3938)
    stage_secs = [100, 110, 120, 130, 140, 150, 160, 170, 200]
    for idx, sec in enumerate(stage_secs):
        struct.pack_into("<I", sys_buf, 10208 + 4 * idx, enc_time(sec))
    struct.pack_into("<I", sys_buf, 10452, enc_time(1280))  # best rank time ep 0
    struct.pack_into("<H", sys_buf, 0x27DC, 0x4215)          # challenge title rgb555
    struct.pack_into("<h", sys_buf, 0x2840, -15)             # rank points
    local_enc_title = [((ord(ch) ^ 0x7F) if idx == 0 else ((ord(ch) - ord("CHAL_RANK"[idx - 1])) ^ 0x7F)) & 0xFFFF for idx, ch in enumerate("CHAL_RANK")] + [0]
    struct.pack_into(f"<{len(local_enc_title)}H", sys_buf, 0x28E8, *local_enc_title)

    ply_buf = bytearray(0x4DC)
    ply_buf[0] = 23  # 23 used items -> 7 remaining

    rec_mem = [
        (0x00A95DF8, struct.pack("<I", SYS_REC)),
        (0x00A95DFC, struct.pack("<I", PLY_REC)),
        (SYS_REC, bytes(sys_buf)),
        (PLY_REC, bytes(ply_buf)),
        (EP_FLAG, struct.pack("<i", 0)),
        (ENABLED, struct.pack("<i", 1)),
        (0x00A48BEC, struct.pack("<i", 450)),
    ]
    st2_eax, _, _ = run(read, 0x004DA42C, 0, [2, 0xFFFF, -1], memory=rec_mem)
    tot_rec_eax, _, _ = run(read, 0x004DA47C, 0, [0xFFFF, -1], memory=rec_mem)
    est_eax, _, _ = run(read, 0x004DA4E8, 0, [], memory=rec_mem)
    best_eax, _, _ = run(read, 0x004DA5BC, 0, [0xFFFF], memory=rec_mem)
    pcol_eax, _, _ = run(read, 0x004DA640, 0, [0xFFFF], memory=rec_mem)
    pts_eax, _, _ = run(read, 0x004DA6A0, 0, [], memory=rec_mem)
    loc_title_ptr, _, _ = run(read, 0x004DA868, 0, [], memory=rec_mem)
    rem_eax, _, _ = run(read, 0x004DAA7C, 0, [], memory=rec_mem)

    # Test 0x004DA868 decoded bytes & 0x004DA768 encoded team title & 0x004DA890 rank registration.
    _, _, cap_lt = run(read, 0x004DA868, 0, [], memory=rec_mem, capture=[(0x00A49540, 24)])
    _, _, cap_tt = run(read, 0x004DA768, 0, [BUF_IN, 0x00123456], memory=[(BUF_IN, in_bytes), (0x00A9C4F4, struct.pack("<I", 0)), (0x00A9C4DC, struct.pack("<I", 1)), (0x00AAB284, struct.pack("<I", 0))], capture=[(0x00A48C30, 24), (0x00A48BF8, 4)])

    # Rank thresholds: rank 0 overridden to Ep0 max (9*35999=323991), rank 1 = 10000, rank 2 = 20000 (fails ordering > rank 1).
    base_rank_mem = [
        (EP_FLAG, struct.pack("<i", 0)),
        (0x00A9C4F4, struct.pack("<I", 0)),
        (0x00A9C4DC, struct.pack("<I", 1)),
        (0x00AAB284, struct.pack("<I", 0)),
    ]
    r0_ok, _, cap_r0 = run(read, 0x004DA890, 0, [0, 3000, 0x10], memory=base_rank_mem + [(0x00A48F88, bytes(84))], capture=[(0x00A48F88, 84)])
    r1_ok, _, cap_r1 = run(read, 0x004DA890, 0, [1, 10000, 0x20], memory=base_rank_mem + [(0x00A48F88, bytes(cap_r0[0x00A48F88]))], capture=[(0x00A48F88, 84)])
    r2_fail, _, _ = run(read, 0x004DA890, 0, [2, 20000, 0x40], memory=base_rank_mem + [(0x00A48F88, bytes(cap_r1[0x00A48F88]))])

    write("004DA42C.json", [{
        "stage2Seconds": st2_eax,
        "totalRecordedSeconds": tot_rec_eax,
        "estimatedSeconds": est_eax,
        "bestEpisodeRankTime": best_eax,
        "playerColorArgb": pcol_eax,
        "rankPoints": struct.unpack("<i", struct.pack("<I", pts_eax))[0],
        "remainingSlots": rem_eax,
        "decodedLocalTitle": list(struct.unpack("<12H", cap_lt[0x00A49540])),
        "encodedTeamTitle": list(struct.unpack("<12H", cap_tt[0x00A48C30])),
        "teamTitleColor": struct.unpack("<I", cap_tt[0x00A48BF8])[0],
        "rank0Accepted": r0_ok != 0,
        "rank1Accepted": r1_ok != 0,
        "rank2Rejected": r2_fail == 0,
        "rank0Time": struct.unpack_from("<i", cap_r1[0x00A48F88], 0)[0],
        "rank1Time": struct.unpack_from("<i", cap_r1[0x00A48F88], 28)[0],
        "rank1Mask": struct.unpack_from("<I", cap_r1[0x00A48F88], 32)[0],
    }])


def player_motion_and_color_vectors(read):
    """Generate golden vectors for Batch 27 ColorMath, PlayerMotionRig, ValidateAnimationSeek, and PlayerActionCommand."""
    # 1. 0x007A919C: ColorMath.PulseToWhite.
    color_cases = []
    for r, g, b, frame, period, start, peak, end in [
        (0, 88, 115, 100, 300, 150, 165, 180),
        (0, 88, 115, 157, 300, 150, 165, 180),
        (0, 88, 115, 165, 300, 150, 165, 180),
        (0, 88, 115, 173, 300, 150, 165, 180),
        (20, 40, 200, 25, 100, 10, 20, 40),
    ]:
        eax, _, _ = run(read, 0x007A919C, 0, [r, g, b, frame, period, start, peak, end], registers={"fpcw": 0x027F})
        color_cases.append({"r": r, "g": g, "b": b, "frame": frame, "period": period, "start": start, "peak": peak, "end": end, "argb": eax})
    write("007A919C.json", color_cases)

    # 2. PlayerMotionRig (007A9FC4, 007A9E24, 007A98FC, 007AAB94, 007AAC0C) & 006A98E8 (ValidateAnimationSeek).
    RIG_OBJ = 0x40080000
    MAP_TBL = 0x40081000
    BANK_TBL = 0x40082000
    MOT_A = 0x40083000
    MOT_B = 0x40083100
    CMD_BUF = 0x40084000

    mappings = bytearray(16 * 8)
    struct.pack_into("<I", mappings, 16 * 3 + 4, 1)  # entry 3 -> slot 1
    bank = bytearray(8 * 4)
    struct.pack_into("<I", bank, 8 * 1 + 4, MOT_B)   # slot 1 -> MOT_B
    mot_b = bytearray(0x20)
    struct.pack_into("<I", mot_b, 4, 120)            # FrameCount = 120
    struct.pack_into("<H", mot_b, 10, 0x0003)        # RuntimeFlags = 3

    rig = bytearray(0x120)
    struct.pack_into("<I", rig, 0xD8, MAP_TBL)
    struct.pack_into("<I", rig, 0xDC, BANK_TBL)
    struct.pack_into("<I", rig, 0xB0, 99)
    struct.pack_into("<I", rig, 0xC0, 0x3F800000)

    rig_mem = [
        (RIG_OBJ, bytes(rig)),
        (MAP_TBL, bytes(mappings)),
        (BANK_TBL, bytes(bank)),
        (MOT_B, bytes(mot_b)),
        (0x00A94254, struct.pack("<12I", 0, 0, RIG_OBJ, *([0] * 9))),
        (0x00AAECF0, struct.pack("<i", 0)),
        (0x00A9C4F4, struct.pack("<I", 0)),
        (0x00A943CC, struct.pack("<i", 0)),
    ]
    _, _, c_rst = run(read, 0x007A9FC4, 0, [], registers={"ecx": RIG_OBJ, "fpcw": 0x027F}, memory=rig_mem, capture=[(RIG_OBJ, 0xF8)])
    bound_eax, _, c_bind = run(read, 0x007A9E24, 0, [3], registers={"ecx": RIG_OBJ}, memory=rig_mem, capture=[(RIG_OBJ, 0x100)])
    rig_bound = bytearray(rig)
    struct.pack_into("<I", rig_bound, 0xF8, MOT_B)
    flag_eax, _, c_flg = run(read, 0x007A98FC, 0, [], registers={"ecx": RIG_OBJ}, memory=rig_mem + [(RIG_OBJ, bytes(rig_bound))], capture=[(MOT_B, 0x10)])
    slot_pos, _, _ = run(read, 0x007AAB94, 0, [3], registers={"ecx": RIG_OBJ}, memory=rig_mem)
    slot_neg, _, _ = run(read, 0x007AAB94, 0, [-1], registers={"ecx": RIG_OBJ}, memory=rig_mem)
    m = execute(read, PIECES, 0x007AAC0C, 0, [3], registers={"ecx": RIG_OBJ, "fpcw": 0x027F}, memory=rig_mem)[0]
    dur_val = read_extended(extension_read(m, UC_X86_REG_ST0))

    seek_cases = []
    for eid, entry, time_val in [(2, 3, 50.0), (2, 3, 120.0), (2, 3, -0.5), (0, 3, 10.0), (2, 56, 10.0)]:
        pkt = struct.pack("<HhHIf", 0, eid, entry, 0, time_val)  # Wait: +2 eid(H), +4 entry(h), +6 pad(H), +8 pad(I), +12 time(f)
        # Re-pack explicit offsets: +0 u16, +2 u16 eid, +4 s16 entry, +6..11 zero, +12 f32 time
        pkt_buf = bytearray(20)
        struct.pack_into("<Hh", pkt_buf, 2, eid, entry)
        struct.pack_into("<f", pkt_buf, 12, time_val)
        ok_eax, _, _ = run(read, 0x006A98E8, 0, [], registers={"ecx": CMD_BUF, "fpcw": 0x027F}, memory=rig_mem + [(CMD_BUF, bytes(pkt_buf))])
        seek_cases.append({"entityId": eid, "entryIndex": entry, "time": time_val, "valid": ok_eax != 0})

    # 3. PlayerActionCommand (006A2E30, 006A2EBC, 006A2F54, 006A29B0, 006A2A90, 006A3754).
    BONUS_OBJ = 0x40085000
    SRC_OBJ = 0x40086000
    b_buf = bytearray(0x20)
    struct.pack_into("<f", b_buf, 12, 0.75)
    s_buf = bytearray(0x460)
    struct.pack_into("<I", s_buf, 0x30, 0x200 | 0x400000 | 1)
    struct.pack_into("<I", s_buf, 0xB0, 0x40 | 0x1)
    struct.pack_into("<I", s_buf, 0x324, BONUS_OBJ)
    struct.pack_into("<I", s_buf, 0x33C, 0x80 | 0x2)
    struct.pack_into("<I", s_buf, 0x45C, 0x40087000)

    e30_ret, _, c_e30 = run(read, 0x006A2E30, 0, [], registers={"ecx": CMD_BUF}, memory=[(CMD_BUF, b"\xAA" * 64)], capture=[(CMD_BUF, 44)])
    ebc_ret, _, c_ebc = run(read, 0x006A2EBC, 0, [], registers={"ecx": CMD_BUF}, memory=[(CMD_BUF, b"\xAA" * 96)], capture=[(CMD_BUF, 88)])

    cmd_in = bytearray(64)
    struct.pack_into("<h", cmd_in, 0, 1)  # PrimaryAction != 0 triggers *1.25
    struct.pack_into("<I", cmd_in, 8, 0xFF)
    f54_ret, _, c_f54 = run(read, 0x006A2F54, 0, [SRC_OBJ, 17, 0x1234], registers={"ecx": CMD_BUF, "fpcw": 0x027F},
                            memory=[(CMD_BUF, bytes(cmd_in)), (SRC_OBJ, bytes(s_buf)), (BONUS_OBJ, bytes(b_buf))], capture=[(CMD_BUF, 32)])

    a90_ret, _, c_a90 = run(read, 0x006A2A90, 0, [], registers={"ecx": SRC_OBJ},
                            memory=[(SRC_OBJ, bytes(s_buf)), (0x40087000, bytes(0x1100))], capture=[(SRC_OBJ, 0x340), (0x40087000, 0x10A0)])
    # Also run 006A29B0 separately on fresh s_buf
    b9b_ret, _, c_b9b = run(read, 0x006A29B0, 0, [], registers={"ecx": SRC_OBJ},
                            memory=[(SRC_OBJ, bytes(s_buf))], capture=[(SRC_OBJ, 0x700)])
    h54_ret, _, c_h54 = run(read, 0x006A3754, 0, [], registers={"ecx": CMD_BUF},
                            memory=[(CMD_BUF, b"\x55" * 64)], capture=[(CMD_BUF, 48)])

    write("007A9FC4.json", [{
        "resetPoseStep": struct.unpack_from("<f", c_rst[RIG_OBJ], 0xCC)[0],
        "resetPoseTimerA": struct.unpack_from("<I", c_rst[RIG_OBJ], 0xB0)[0],
        "boundMatchedPtr": bound_eax == MOT_B,
        "enabledFlags": struct.unpack_from("<H", c_flg[MOT_B], 10)[0],
        "slotPosFound": slot_pos == MOT_B,
        "slotNegNull": slot_neg == 0,
        "motionDuration": float(dur_val),
        "seekCases": seek_cases,
        "comboResetReturn": e30_ret,
        "comboSlot9Id": struct.unpack_from("<h", c_e30[CMD_BUF], 4 + 9 * 4)[0],
        "fullResetTimerLimit": struct.unpack_from("<f", c_ebc[CMD_BUF], 0x1C)[0],
        "fullResetWeightA": struct.unpack_from("<f", c_ebc[CMD_BUF], 0x20)[0],
        "configuredScalar": struct.unpack_from("<f", c_f54[CMD_BUF], 4)[0],
        "configuredFlags": struct.unpack_from("<I", c_f54[CMD_BUF], 8)[0],
        "configuredType": struct.unpack_from("<i", c_f54[CMD_BUF], 24)[0],
        "clearCombatReturn": a90_ret,
        "clearCombatStatus": struct.unpack_from("<I", c_a90[SRC_OBJ], 0x33C)[0],
        "clearCombatEffect": struct.unpack_from("<I", c_a90[SRC_OBJ], 0x30)[0],
        "clearInteractionEffect": struct.unpack_from("<I", c_b9b[SRC_OBJ], 0x30)[0],
        "clearInteractionPoseB0": struct.unpack_from("<I", c_b9b[SRC_OBJ], 0xB0)[0],
        "resetHeaderedPrimary": struct.unpack_from("<h", c_h54[CMD_BUF], 0)[0],
        "resetHeaderedSecondary": struct.unpack_from("<h", c_h54[CMD_BUF], 2)[0],
    }])


def chat_hud_vectors(read):
    """Generate golden vectors for Batch 28 ChatHudState (00720C00..007292D0)."""
    HUD = 0x40090000
    PTR_TBL = 0x40091000
    W0, W1, W2, W3, W4 = 0x40092000, 0x40092100, 0x40092200, 0x40092300, 0x40092400
    PLY1 = 0x40093000
    PLY3 = 0x40093200
    RECT = 0x40094000
    OPS = 0x40094100
    CB_STUB = 0x50000900
    CB_LOG = 0x50000980

    # 1. Nameplate colors (00720D94) across occupied alive, dead ActionId=3, empty, and >= 12.
    p1 = bytearray(0x340)
    struct.pack_into("<h", p1, 0x32C, 1)
    p3 = bytearray(0x340)
    struct.pack_into("<h", p3, 0x32C, 3)
    slots_mem = [
        (0x00A94254, struct.pack("<12I", 0, PLY1, 0, PLY3, *([0] * 8))),
        (PLY1, bytes(p1)),
        (PLY3, bytes(p3)),
        (HUD, bytes(0x200)),
    ]
    nameplate_cases = []
    for slot in (0, 1, 3, 12):
        _, _, cap_np = run(read, 0x00720D94, 0, [slot], registers={"ecx": HUD}, memory=slots_mem, capture=[(HUD + 0x98, 4)])
        nameplate_cases.append({"slot": slot, "color": struct.unpack("<I", cap_np[HUD + 0x98])[0]})

    # 2. Chat log circular advance (0072193C), dialog transitions (00723E8C), visibility (007264C4), row height (007277C8).
    _, _, c_adv29 = run(read, 0x0072193C, 0, [], registers={"ecx": HUD},
                        memory=[(HUD, b"\x00" * 0xB0 + struct.pack("<i", 29) + b"\x00" * 0x40), (0x00A9A7CC, b"\xFF")],
                        capture=[(HUD + 0xB0, 4), (0x00A9A7CC, 1)])
    _, _, c_d1 = run(read, 0x00723E8C, 0, [1], registers={"ecx": HUD}, memory=[(HUD, bytes(0x40))], capture=[(HUD + 0x1C, 2)])
    _, _, c_d2 = run(read, 0x00723E8C, 0, [2], registers={"ecx": HUD}, memory=[(HUD, bytes(0x40))], capture=[(HUD + 0x1C, 2)])

    vis_tbl = bytearray(0x40)
    struct.pack_into("<I", vis_tbl, 0x14, W0)
    struct.pack_into("<I", vis_tbl, 0x20, W1)
    struct.pack_into("<I", vis_tbl, 0x2C, W2)
    struct.pack_into("<I", vis_tbl, 0x38, W3)
    hud_vis = bytearray(0x40)
    struct.pack_into("<I", hud_vis, 0x28, PTR_TBL)
    w_vis = struct.pack("<II", 0, 4)
    w_hid = struct.pack("<II", 0, 0)
    vis_all_ok, _, _ = run(read, 0x007264C4, 0, [], registers={"ecx": HUD},
                           memory=[(HUD, bytes(hud_vis)), (PTR_TBL, bytes(vis_tbl)), (W0, w_vis), (W1, w_vis), (W2, w_vis), (W3, w_vis)])
    vis_one_off, _, _ = run(read, 0x007264C4, 0, [], registers={"ecx": HUD},
                            memory=[(HUD, bytes(hud_vis)), (PTR_TBL, bytes(vis_tbl)), (W0, w_vis), (W1, w_vis), (W2, w_hid), (W3, w_vis)])

    # 3. 0x00726CF0: DispatchChildWidgetActions with tiny stdcall(1 stack arg) callback recording (ecx, arg) to CB_LOG.
    # Callback at CB_STUB: mov eax, [CB_LOG]; imul edx, eax, 8; add edx, CB_LOG+4; mov [edx], ecx; mov ecx, [esp+4]; mov [edx+4], ecx; inc eax; mov [CB_LOG], eax; ret 4
    cb_code = bytes.fromhex(
        "A180090050"              # mov eax, [0x50000980]
        "6BD008"                  # imul edx, eax, 8
        "81C284090050"            # add edx, 0x50000984
        "890A"                    # mov [edx], ecx
        "8B4C2404"                # mov ecx, [esp+4]
        "894A04"                  # mov [edx+4], ecx
        "40"                      # inc eax
        "A380090050"              # mov [0x50000980], eax
        "C20400"                  # ret 4
    )
    act_tbl = struct.pack("<5I", W0, W1, W2, W3, W4)
    ops = bytes([1, 5, 5, 0xFE, 3, 7])
    _, _, cap_disp = run(read, 0x00726CF0, 0, [OPS, CB_STUB], registers={"ecx": HUD},
                         memory=[(HUD, bytes(hud_vis)), (PTR_TBL, act_tbl), (OPS, ops), (CB_STUB, cb_code), (CB_LOG, bytes(128))],
                         capture=[(CB_LOG, 64)])
    disp_count = struct.unpack_from("<I", cap_disp[CB_LOG], 0)[0]
    ptr_to_id = {W0: 0, W1: 1, W2: 2, W3: 3, W4: 4}
    disp_calls = [[ptr_to_id[p], a] for p, a in (struct.unpack_from("<Ii", cap_disp[CB_LOG], 4 + i * 8) for i in range(disp_count))]

    # 4. 0x007275C0 banner + 0x00728938/64/7C badge + 0x00729288/D0 step (patch 0x00814298 -> xor eax, eax; ret 16).
    ban_mem = bytearray(0xB0)
    ban_mem[0x60] = 0x10
    struct.pack_into("<III", ban_mem, 0x68, 0, 222, 111)
    struct.pack_into("<iii", ban_mem, 0x9C, -1, 2, -1)
    _, _, cap_b = run(read, 0x007275C0, 0, [], registers={"ecx": HUD}, memory=[(HUD, bytes(ban_mem))], capture=[(HUD, 0xB0)])

    badge_tbl = struct.pack("<2I", W0, W1)
    h_badge = bytearray(0x160)
    struct.pack_into("<ff", h_badge, 64, 100.0, 50.0)
    struct.pack_into("<I", h_badge, 100, PTR_TBL)
    struct.pack_into("<bbb", h_badge, 104, 1, -1, 0)
    _, _, cap_al = run(read, 0x0072897C, 0, [], registers={"ecx": HUD, "fpcw": 0x027F},
                       memory=[(HUD, bytes(h_badge)), (PTR_TBL, badge_tbl), (W0, bytes(0x160)), (W1, bytes(0x160))],
                       capture=[(W0 + 328, 8), (W1 + 328, 8)])

    patch_snd = [(0x00814298, bytes.fromhex("31C0C3"))]  # xor eax,eax; ret (__cdecl)
    step_buf = bytearray(0x80)
    struct.pack_into("<HbbB", step_buf, 96, 0, 5, 1, 4)  # flags=0 (wrap), upper=5, lower=1, cur=4 -> next wraps to 1
    _, _, c_sn = run(read, 0x00729288, 0, [], registers={"ecx": HUD}, memory=patch_snd + [(HUD, bytes(step_buf))], capture=[(HUD + 100, 1)])
    struct.pack_into("<HbbB", step_buf, 96, 1, 5, 1, 1)  # flags=1 (clamp), cur=1 -> prev stays 1
    _, _, c_sp = run(read, 0x007292D0, 0, [], registers={"ecx": HUD}, memory=patch_snd + [(HUD, bytes(step_buf))], capture=[(HUD + 100, 1)])

    write("00720D94.json", [{
        "nameplateCases": nameplate_cases,
        "cursorAfterWrap": struct.unpack("<i", c_adv29[HUD + 0xB0])[0],
        "headByteAfterWrap": c_adv29[0x00A9A7CC][0],
        "dialogAfterMode1": list(c_d1[HUD + 0x1C]),
        "dialogAfterMode2": list(c_d2[HUD + 0x1C]),
        "visAllOk": vis_all_ok != 0,
        "visOneOff": vis_one_off != 0,
        "dispatchCalls": disp_calls,
        "rowHeight21": run(read, 0x007277C8, 0, [21])[0],
        "rowHeight10": run(read, 0x007277C8, 0, [10])[0],
        "bannerValue": struct.unpack_from("<i", cap_b[HUD], 0x68)[0],
        "bannerActiveId": struct.unpack_from("<i", cap_b[HUD], 0x9C)[0],
        "bannerFlags": cap_b[HUD][0x60],
        "alignedW0": list(struct.unpack("<2f", cap_al[W0 + 328])),
        "alignedW1": list(struct.unpack("<2f", cap_al[W1 + 328])),
        "stepNextWrapped": c_sn[HUD + 100][0],
        "stepPrevClamped": c_sp[HUD + 100][0],
    }])


def gameplay_batch29_vectors(read):
    """Generate golden vectors for Batch 29 (007C04F4, 007C0C6C, 007AAC60, 006948DC)."""
    # 1. 0x007C04F4 and 0x007C0C6C button repeat variants.
    BTN_OBJ = 0x400A0000
    b_obj = bytearray(0x60)
    struct.pack_into("<I", b_obj, 0x4C, 0x00000000)
    struct.pack_into("<h", b_obj, 0x2C + 4 * 2, 13)  # channel 4 (ClearMask0 = 0x00100000) held=13
    struct.pack_into("<h", b_obj, 0x2C + 8 * 2, 17)  # channel 8 (MapBit0 = 0x01000000) held=17
    btn_mem = [(BTN_OBJ, bytes(b_obj))]
    btn_cases = []
    for mask, delay, interval in [
        (0x00010000, 10, 2),  # MapToClear sets ClearMask0 (ch 4), Expand sets both ClearMask0 & MapBit0
        (0x00010000, 10, 3),  # Clear fails int=3 (ch4=2%3!=0), Expand passes ch8 (17-10-1=6%3==0)
        (0x00000020, 10, 2),
    ]:
        ec, _, _ = run(read, 0x007C04F4, 0, [mask, delay, interval], registers={"ecx": BTN_OBJ}, memory=btn_mem)
        ee, _, _ = run(read, 0x007C0C6C, 0, [mask, delay, interval], registers={"ecx": BTN_OBJ}, memory=btn_mem)
        btn_cases.append({"mask": mask, "delay": delay, "interval": interval, "clearMatched": ec != 0, "expandedMatched": ee != 0})

    # 2. 0x007AAC60: ExtractRootMotionDelta.
    RIG = 0x400A1000
    SLOT = 0x400A1200
    TRACK_HDR = 0x400A1300
    KEYS = 0x400A1400
    OUT_DX = 0x400A1500
    OUT_DZ = 0x400A1504
    keys = struct.pack("<Ifff Ifff Ifff", 0, 0.0, 0.0, 0.0, 10, 0.0, 0.0, 10.0, 20, 0.0, 0.0, 30.0)
    hdr = struct.pack("<III", KEYS, 0, 3)  # ptr, pad, count=3
    slot_mem = struct.pack("<I", TRACK_HDR)
    rig_buf = bytearray(0x100)
    struct.pack_into("<I", rig_buf, 0x60, 0x2000)      # headingAngle = 0x2000 (45 deg)
    struct.pack_into("<f", rig_buf, 0xC0, 5.0)         # BlendScalar0 = 5.0f
    struct.pack_into("<f", rig_buf, 0xC8, 10.0)        # BlendScalar2 = 10.0f -> end = 15.0f
    struct.pack_into("<I", rig_buf, 0xF8, SLOT)
    rm_mem = [(RIG, bytes(rig_buf)), (SLOT, slot_mem), (TRACK_HDR, hdr), (KEYS, keys), (OUT_DX, bytes(4)), (OUT_DZ, bytes(4))]
    m_rm, cap_rm = execute(read, PIECES, 0x007AAC60, 0, [OUT_DX, OUT_DZ], registers={"ecx": RIG, "fpcw": 0x027F}, memory=rm_mem, capture=[(OUT_DX, 4), (OUT_DZ, 4)])
    rm_ret = float(read_extended(extension_read(m_rm, UC_X86_REG_ST0)))
    rm_dx = struct.unpack("<f", cap_rm[OUT_DX])[0]
    rm_dz = struct.unpack("<f", cap_rm[OUT_DZ])[0]

    # 3. 0x006948DC: ClampAndValidateSaveStats.
    PLY = 0x400A2000
    SRC = 0x400A3000
    DST = 0x400A3100
    src_stats = bytearray(36)
    struct.pack_into("<8h", src_stats, 0, -5, 5000, 100, 100, 100, 100, 100, -1)
    struct.pack_into("<5i", src_stats, 16, 11, 22, 250, 99999999, 2000000)
    ply_buf = bytearray(0x980)
    ply_buf[0x961] = 0  # HUmar
    struct.pack_into("<I", ply_buf, 692, SRC)
    clamp_mem = [(0x00A94878, struct.pack("<I", 0)), (PLY, bytes(ply_buf)), (SRC, bytes(src_stats)), (DST, bytes(36))]
    _, _, cap_cl = run(read, 0x006948DC, 0, [DST, 0], registers={"ecx": PLY}, memory=clamp_mem, capture=[(PLY + 1108, 4), (DST, 36)])

    write("007AAC60.json", [{
        "buttonCases": btn_cases,
        "rootMotionRet": rm_ret,
        "rootMotionDx": rm_dx,
        "rootMotionDz": rm_dz,
        "clampedFlags": struct.unpack("<I", cap_cl[PLY + 1108])[0],
        "clampedOutHex": cap_cl[DST].hex(),
    }])


def gameplay_batch30_vectors(read):
    """Generate golden vectors for Batch 30 (007868F8, 00786C54, 00786F64, 007B4D98, 007B4E84, 007BA13C)."""
    # 1. 0x007868F8: EnemyUnit.InitializeStats
    ENEMY = 0x400A4000
    TPL = 0x400A4800
    AREA = 0x400A4900
    ELEM = 0x400A4A00

    enemy_buf = bytearray(0x400)
    struct.pack_into("<f", enemy_buf, 0x278, 0.25)   # PrimaryStatScale
    struct.pack_into("<f", enemy_buf, 0x284, 0.5)    # SecondaryStatScale
    struct.pack_into("<I", enemy_buf, 0x2E8, 0)      # InitFlags = 0

    tpl = bytearray(32)
    struct.pack_into("<7H", tpl, 0, 120, 45, 30, 200, 18, 22, 9)
    struct.pack_into("<i", tpl, 24, 50)  # hpBonus = 50 -> hp=250, tp=95

    area = struct.pack("<3H", 15, 75, 11)  # Dfp = 75 - 15 = 60; Ata = 11 + 22 = 33
    elem = bytearray(32)
    struct.pack_into("<6H", elem, 0, 12, 10, 20, 30, 40, 50)  # baseMst=42, R=[10,30,20,50,40]
    struct.pack_into("<i", elem, 28, -5)  # baseEvp = 18 - 5 = 13 -> effEvp = 13 + trunc(6.5) = 19

    m_s1, _, cap_s1 = run(
        read, 0x007868F8, 0, [TPL, AREA, ELEM],
        registers={"ecx": ENEMY, "fpcw": 0x027F},
        memory=[(ENEMY, bytes(enemy_buf)), (TPL, bytes(tpl)), (AREA, area), (ELEM, bytes(elem))],
        capture=[(ENEMY + 0x2BC, 0x30), (ENEMY + 0x2F6, 10), (ENEMY + 0x334, 4), (ENEMY + 0x346, 2)],
    )
    b1 = cap_s1[ENEMY + 0x2BC]
    r1 = cap_s1[ENEMY + 0x2F6]
    m_hp1, m_tp1 = struct.unpack("<2h", cap_s1[ENEMY + 0x334])
    orig_hp1 = struct.unpack("<h", cap_s1[ENEMY + 0x346])[0]

    # Reuse Area/Elem with InitFlags=4 (suppresses TP) and negative/wrap stats.
    enemy_buf2 = bytearray(0x400)
    struct.pack_into("<f", enemy_buf2, 0x278, 0.25)
    struct.pack_into("<f", enemy_buf2, 0x284, 0.5)
    struct.pack_into("<I", enemy_buf2, 0x2E8, 4)
    struct.pack_into("<I", enemy_buf2, 0x31C, AREA)
    struct.pack_into("<I", enemy_buf2, 0x320, ELEM)
    tpl2 = bytearray(32)
    struct.pack_into("<h6H", tpl2, 0, -41, 45, 30, 100, 18, 22, 9)  # trunc(-41*0.25)=-10 -> effAtp=-51
    struct.pack_into("<i", tpl2, 24, 10)
    m_s2, _, cap_s2 = run(
        read, 0x007868F8, 0, [TPL, 0, 0],
        registers={"ecx": ENEMY, "fpcw": 0x027F},
        memory=[(ENEMY, bytes(enemy_buf2)), (TPL, bytes(tpl2)), (AREA, area), (ELEM, bytes(elem))],
        capture=[(ENEMY + 0x2BC, 0x20), (ENEMY + 0x334, 4)],
    )
    b2 = cap_s2[ENEMY + 0x2BC]
    m_hp2, m_tp2 = struct.unpack("<2h", cap_s2[ENEMY + 0x334])

    # 2. 0x007BA13C + 0x007B4D98 + 0x007B4E84: FieldEntityRegistry
    # 4 entity records + 1 missing record
    E_NPC = 0x400A5000
    E_M1 = 0x400A5400
    E_M2 = 0x400A5800
    E_OBJ = 0x400A5C00
    E_DUP = 0x400A6000
    def mk_ent(eid):
        buf = bytearray(0x380)
        struct.pack_into("<H", buf, 28, eid)
        return bytes(buf)

    bss_zero = (0x00AAD6E0, bytes(0xB00))
    reg_mem = [
        bss_zero,
        (E_NPC, mk_ent(0x0005)),
        (E_M1, mk_ent(0x1010)),
        (E_M2, mk_ent(0x1005)),
        (E_OBJ, mk_ent(0x5001)),
        (E_DUP, mk_ent(0x1005)),
    ]
    def run_seq(steps, memory):
        addr0, s0, r0 = steps[0]
        m, _ = execute(read, PIECES, addr0, 0, s0, registers=r0, memory=memory)
        esp = STACK - 0x40
        for addr, stack, regs in steps[1:]:
            m.mem_write(esp, struct.pack("<I", 0xFFFFFFFF))
            for i, val in enumerate(stack):
                m.mem_write(esp + 4 + 4 * i, struct.pack("<I", val & 0xFFFFFFFF))
            for name, reg in (("eax", UC_X86_REG_EAX), ("ebx", UC_X86_REG_EBX), ("ecx", UC_X86_REG_ECX), ("edx", UC_X86_REG_EDX)):
                m.reg_write(reg, (regs or {}).get(name, 0))
            m.reg_write(UC_X86_REG_ESP, esp)
            try:
                m.emu_start(addr, 0xFFFFFFFF, count=1000000)
            except UcError:
                if m.reg_read(UC_X86_REG_EIP) != 0xFFFFFFFF:
                    raise
        return m

    reg_m = run_seq([
        (0x007BA13C, [], {}),
        (0x007B4D98, [E_M1], {}),
        (0x007B4D98, [E_NPC], {}),
        (0x007B4D98, [E_OBJ], {}),
        (0x007B4D98, [E_M2], {}),
        (0x007B4D98, [E_DUP], {}),  # duplicate ID ignored
        (0x007B4E84, [E_DUP], {}),  # ref mismatch -> 0xFFFF
        (0x007B4E84, [E_M2], {}),   # removes E_M2
    ], reg_mem)
    reg_counts = struct.unpack("<4i", bytes(reg_m.mem_read(0x00AAE160, 16)))  # obj, enemy, npc, total
    reg_ptrs = list(struct.unpack("<3I", bytes(reg_m.mem_read(0x00AAD720, 12))))
    ptr_to_name = {E_NPC: "npc", E_M1: "m1", E_M2: "m2", E_OBJ: "obj", 0: "null"}

    # 3. 0x00786C54 + 0x00786F64: EnemyUnit chain linking & unlinking
    CE0 = 0x400A6400  # role 2 root
    CE1 = 0x400A6800  # role 1 (becomes parent=CE0, next=CE2 after linking CE2, child=CE3)
    CE2 = 0x400A6C00  # role 1 (becomes prev=CE1)
    CE3 = 0x400A7000  # role 0 (becomes parent=CE1)
    def mk_chain_unit(eid, role):
        buf = bytearray(0x380)
        struct.pack_into("<H", buf, 28, eid)
        struct.pack_into("<H", buf, 40, 7)      # SubtypeId = 7
        struct.pack_into("<I", buf, 48, 0)      # StateFlags = 0
        struct.pack_into("<i", buf, 828, role)  # ChainRole
        struct.pack_into("<i", buf, 884, 3)     # ChainGroupId = 3
        return bytes(buf)

    chain_mem = [
        bss_zero,
        (CE0, mk_chain_unit(0x1001, 2)),
        (CE1, mk_chain_unit(0x1002, 1)),
        (CE2, mk_chain_unit(0x1003, 1)),
        (CE3, mk_chain_unit(0x1004, 0)),
    ]
    ch_m = run_seq([
        (0x007BA13C, [], {}),
        (0x007B4D98, [CE0], {}),
        (0x007B4D98, [CE1], {}),
        (0x007B4D98, [CE2], {}),
        (0x007B4D98, [CE3], {}),
        (0x00786C54, [], {"ecx": CE1}),
        (0x00786C54, [], {"ecx": CE2}),
        (0x00786C54, [], {"ecx": CE3}),
    ], chain_mem)
    c_names = {0: None, CE0: "e0", CE1: "e1", CE2: "e2", CE3: "e3"}
    def read_links(m, addr):
        return [c_names[p] for p in struct.unpack("<4I", bytes(m.mem_read(addr + 840, 16)))]

    linked_state = {name: read_links(ch_m, ptr) for ptr, name in [(CE0, "e0"), (CE1, "e1"), (CE2, "e2"), (CE3, "e3")]}

    # Now run unlink on CE1 cleanly (CE1 had parent=CE0, prev=null, next=CE2, child=CE3).
    un_m = run_seq([
        (0x007BA13C, [], {}),
        (0x007B4D98, [CE0], {}),
        (0x007B4D98, [CE1], {}),
        (0x007B4D98, [CE2], {}),
        (0x007B4D98, [CE3], {}),
        (0x00786C54, [], {"ecx": CE1}),
        (0x00786C54, [], {"ecx": CE2}),
        (0x00786C54, [], {"ecx": CE3}),
        (0x00786F64, [], {"ecx": CE1}),
    ], chain_mem)
    unlinked_state = {name: read_links(un_m, ptr) for ptr, name in [(CE0, "e0"), (CE1, "e1"), (CE2, "e2"), (CE3, "e3")]}

    write("007868F8.json", [{
        "stats1Ret": m_s1,
        "stats1": {
            "curHp": struct.unpack_from("<h", b1, 0)[0],
            "curTp": struct.unpack_from("<h", b1, 2)[0],
            "base": list(struct.unpack_from("<4h", b1, 8)),
            "eff": list(struct.unpack_from("<4h", b1, 16)),
            "ata": struct.unpack_from("<H", b1, 24)[0],
            "lck": struct.unpack_from("<H", b1, 26)[0],
            "resists": list(struct.unpack("<5H", r1)),
            "maxHp": m_hp1,
            "maxTp": m_tp1,
            "origMaxHp": orig_hp1,
        },
        "stats2Ret": m_s2,
        "stats2": {
            "curHp": struct.unpack_from("<h", b2, 0)[0],
            "curTp": struct.unpack_from("<h", b2, 2)[0],
            "effAtp": struct.unpack_from("<h", b2, 16)[0],
            "maxHp": m_hp2,
            "maxTp": m_tp2,
        },
        "registryCountsAfter": list(reg_counts),
        "registryOrderAfter": [ptr_to_name[p] for p in reg_ptrs],
        "linkedState": linked_state,
        "unlinkedState": unlinked_state,
    }])


def gameplay_batch31_vectors(read):
    """Generate golden vectors for Batch 31 (004D9218, 0077CBC0, 0077CDEC, 0077CE20, 0074946C)."""
    # 1. 0x004D9218: ChallengeModeManager.TryRecordStageClearTime (register eax = clearSeconds)
    SYS_REC = 0x400A8000
    ENC_TMP = 0x400AB000
    patch_rand = [(0x008587A5, bytes.fromhex("31C0C3"))]

    def encode_u16(s):
        b = struct.pack(f"<{len(s)+1}H", *[ord(c) for c in s], 0)
        _, _, cap = run(read, 0x004D9EEC, 0, [ENC_TMP + 0x40, ENC_TMP, 12], memory=[(ENC_TMP, b), (ENC_TMP + 0x40, bytes(32))], capture=[(ENC_TMP + 0x40, 24)])
        return cap[ENC_TMP + 0x40]

    enc_team = encode_u16("TEAM_X")
    enc_player = encode_u16("ACE_P1")
    sys_buf = bytearray(0x29C8)
    sys_buf[0x28E8:0x28E8 + 24] = enc_team
    tm_entry = bytearray(52)
    tm_entry[0:24] = enc_team
    tm_entry[24:48] = enc_player
    struct.pack_into("<I", tm_entry, 48, 0xFFF88040)

    c_mem = patch_rand + [
        (0x00A95DF8, struct.pack("<I", SYS_REC)),
        (SYS_REC, bytes(sys_buf)),
        (0x00AAFDB8, struct.pack("<i", 0)),
        (0x00A48BE0, struct.pack("<i", 2)),
        (0x00A48BFC, struct.pack("<i", 1)),
        (0x00A48C30, bytes(enc_team)),
        (0x00A48BF8, struct.pack("<I", 0xFF102030)),
        (0x00A48C48, bytes(tm_entry) + bytes(52 * 15)),
    ]
    _, _, cap_c = run(read, 0x004D9218, 0, [], registers={"eax": 500}, memory=c_mem, capture=[(SYS_REC + 0x27DC, 2), (SYS_REC + 0x28E8, 24)])
    rec1_color555 = struct.unpack("<H", cap_c[SYS_REC + 0x27DC])[0]
    rec1_saved_title = list(struct.unpack("<12H", cap_c[SYS_REC + 0x28E8]))

    # 2. 0x0077CDEC, 0x0077CBC0, 0x0077CE20: ChatShortcutTokenQueue
    STR_ADDR = 0x400AB400
    towlower_stub = bytes.fromhex("0FB7442404663D41007208663D5A0077020420C3")
    chat_patch = [(0x0085A514, towlower_stub)]

    def u16_z(s):
        return struct.pack(f"<{len(s)+1}H", *[ord(c) for c in s], 0)

    known_cases = []
    for tok in ("f1", "f12", "a", "0", "i", "bad"):
        e, _, _ = run(read, 0x0077CDEC, 0, [STR_ADDR], memory=[(STR_ADDR, u16_z(tok))])
        known_cases.append({"token": tok, "expected": e != 0})

    def read_queue(cap):
        q_raw = cap[0x00A9B220]
        cnt = struct.unpack("<H", cap[0x00A9B360])[0]
        cd = struct.unpack("<i", cap[0x00A9B364])[0]
        tokens = []
        for idx in range(cnt):
            slot = bytes(q_raw[idx * 32 : idx * 32 + 32])
            tokens.append(slot.decode("utf-16-le").split("\x00")[0])
        return cnt, cd, tokens

    parse_cases = []
    for txt in ("", "{f1}hello{A}", "{unknown}text", "{f1", "{x{b}y}"):
        ret_eax, _, cap_p = run(
            read, 0x0077CBC0, 0, [STR_ADDR],
            memory=chat_patch + [(STR_ADDR, u16_z(txt)), (0x00A9B220, bytes(320)), (0x00A9B360, bytes(2)), (0x00A9B364, bytes(4))],
            capture=[(0x00A9B220, 320), (0x00A9B360, 2), (0x00A9B364, 4)],
        )
        cnt, cd, toks = read_queue(cap_p)
        parse_cases.append({
            "text": txt,
            "ret": struct.unpack("<i", struct.pack("<I", ret_eax))[0],
            "queuedCount": cnt,
            "cooldown": cd,
            "queued": toks,
        })

    # Populate 3 tokens then pop 1 cleanly via execute sequence.
    m_p, _ = execute(read, PIECES, 0x0077CBC0, 0, [STR_ADDR], memory=chat_patch + [(STR_ADDR, u16_z("{f1} {A} {0}")), (0x00A9B220, bytes(320)), (0x00A9B360, bytes(2)), (0x00A9B364, bytes(4))])
    m_p.reg_write(UC_X86_REG_ESP, STACK - 0x40)
    m_p.mem_write(STACK - 0x40, struct.pack("<I", 0xFFFFFFFF))
    try:
        m_p.emu_start(0x0077CE20, 0xFFFFFFFF, count=100000)
    except UcError:
        if m_p.reg_read(UC_X86_REG_EIP) != 0xFFFFFFFF:
            raise
    pop_ret = m_p.reg_read(UC_X86_REG_EAX)
    pop_cnt = struct.unpack("<H", m_p.mem_read(0x00A9B360, 2))[0]
    pop_cd = struct.unpack("<i", m_p.mem_read(0x00A9B364, 4))[0]
    pop_raw = bytes(m_p.mem_read(0x00A9B220, 320))
    pop_remaining = [pop_raw[i * 32 : i * 32 + 32].decode("utf-16-le").split("\x00")[0] for i in range(pop_cnt)]

    # 3. 0x0074946C: DualPanelFlipWidget
    FLIP = 0x400AC000
    PTRS = 0x400AC200
    PAN0 = 0x400AC300
    PAN8 = 0x400AC400
    flip_cases = []
    for side, angle in [(1, 0xB300), (1, 0xF800), (0, 0x13300), (-1, 0x16800)]:
        flip_buf = bytearray(0x80)
        struct.pack_into("<I", flip_buf, 0x28, PTRS)
        struct.pack_into("<b", flip_buf, 0x62, side)
        struct.pack_into("<i", flip_buf, 0x68, angle)
        ptrs_buf = bytearray(0x40)
        struct.pack_into("<I", ptrs_buf, 0x00, PAN0)
        struct.pack_into("<I", ptrs_buf, 0x20, PAN8)
        f_mem = [(FLIP, bytes(flip_buf)), (PTRS, bytes(ptrs_buf)), (PAN0, bytes(0x40)), (PAN8, bytes(0x40))]
        _, _, cap_f = run(
            read, 0x0074946C, 0, [], registers={"ecx": FLIP, "fpcw": 0x027F},
            memory=f_mem, capture=[(FLIP + 0x64, 8), (PAN0, 0x30), (PAN8, 0x30)],
        )
        fg = cap_f[FLIP + 0x64]
        p0 = cap_f[PAN0]
        p8 = cap_f[PAN8]
        flip_cases.append({
            "targetSide": side,
            "startAngle": angle,
            "endAngle": struct.unpack_from("<i", fg, 4)[0],
            "flagA": fg[0],
            "flagB": fg[1],
            "pX": struct.unpack_from("<f", p0, 8)[0],
            "pY": struct.unpack_from("<f", p0, 12)[0],
            "pZ": struct.unpack_from("<f", p0, 24)[0],
            "pColor": struct.unpack_from("<I", p0, 44)[0],
            "sX": struct.unpack_from("<f", p8, 8)[0],
            "sY": struct.unpack_from("<f", p8, 12)[0],
            "sZ": struct.unpack_from("<f", p8, 24)[0],
            "sColor": struct.unpack_from("<I", p8, 44)[0],
        })

    write("0077CBC0.json", [{
        "rec1Color555": rec1_color555,
        "rec1SavedTitle": rec1_saved_title,
        "knownCases": known_cases,
        "parseCases": parse_cases,
        "popRet": pop_ret,
        "popCount": pop_cnt,
        "popCooldown": pop_cd,
        "popRemaining": pop_remaining,
        "flipCases": flip_cases,
    }])


def gameplay_batch32_vectors(read):
    """Generate golden vectors for Batch 32 (00780630, 007806DC, 00780874, 00786B3C, 00786BF0, 00786C24)."""
    # 1. Ground collision tracer (0x00780630, 0x007806DC, 0x00780874)
    STAGE_GRID = 0x400AE000
    SECTOR0 = 0x400AE100
    MESH0 = 0x400AE180
    VERTS = 0x400AE200
    TRIS = 0x400AE300
    CACHE = 0x400AE400
    POS = 0x400AE500
    HIT_RES = 0x400AE600

    verts_bytes = struct.pack(
        "<18f",
        0.0, 5.0, 10.0, 10.0, 5.0, -10.0, -10.0, 5.0, -10.0,
        0.0, 12.0, 10.0, 10.0, 12.0, -10.0, -10.0, 12.0, -10.0,
    )
    tris_bytes = (
        struct.pack("<4H7f", 0, 1, 2, 0x20 | 0x04, 0.0, 1.0, 0.0, 0.0, 5.0, 0.0, 20.0)
        + struct.pack("<4H7f", 3, 4, 5, 0x02, 0.0, 1.0, 0.0, 0.0, 12.0, 0.0, 20.0)
    )
    mesh_bytes = struct.pack("<IIII", 0, VERTS, 2, TRIS)
    sector_bytes = struct.pack("<Ifff fI", MESH0, 0.0, 5.0, 0.0, 25.0, 0x20 | 0x04)
    grid_buf = bytearray(0x40)
    struct.pack_into("<II", grid_buf, 0x1C, SECTOR0, 0)

    col_base_mem = [
        (0x00A9B500, bytes(0x780)),  # ScratchSectors + HitMask (0xA9BC84) + HitResults pointer (0xA9BC88)
        (0x00AAB3F0, struct.pack("<I", STAGE_GRID)),
        (0x00AAB4C0, bytes(16)),
        (0x00A9BC88, struct.pack("<I", HIT_RES)),
        (STAGE_GRID, bytes(grid_buf)),
        (SECTOR0, sector_bytes),
        (MESH0, mesh_bytes),
        (VERTS, verts_bytes),
        (TRIS, tris_bytes),
        (HIT_RES, bytes(160)),
    ]

    pos_hit = struct.pack("<3f", 1.0, 20.0, 1.0)
    ret_hit, _, cap_hit = run(
        read, 0x007806DC, 0, [POS, CACHE, 0x20 | 0x04 | 0x02],
        registers={"fpcw": 0x027F},
        memory=col_base_mem + [(POS, pos_hit), (CACHE, bytes(0x40))],
        capture=[(0x00A9BC84, 4), (0x00AAB4C0, 12), (HIT_RES, 140), (CACHE, 8)],
    )
    pos_miss = struct.pack("<3f", 500.0, 20.0, 500.0)
    ret_miss, _, cap_miss = run(
        read, 0x00780630, 0, [POS, 0x20],
        registers={"fpcw": 0x027F},
        memory=col_base_mem + [(POS, pos_miss)],
        capture=[(0x00A9BC84, 4)],
    )

    hm = struct.unpack("<I", cap_hit[0x00A9BC84])[0]
    sweep_end = struct.unpack("<3f", cap_hit[0x00AAB4C0])
    slots_raw = cap_hit[HIT_RES]

    # 2. 0x00786B3C (FindEnemyById), 0x00786BF0 (HasChainRootParent), 0x00786C24 (CountChainChildren)
    CE0 = 0x400A6400
    CE1 = 0x400A6800
    CE2 = 0x400A6C00
    CE3 = 0x400A7000
    def mk_chain_unit(eid, role):
        buf = bytearray(0x380)
        struct.pack_into("<H", buf, 28, eid)
        struct.pack_into("<H", buf, 40, 7)
        struct.pack_into("<i", buf, 828, role)
        struct.pack_into("<i", buf, 884, 3)
        return bytes(buf)

    chain_mem = [
        (0x00AAD6E0, bytes(0xB00)),
        (CE0, mk_chain_unit(0x1001, 2)),
        (CE1, mk_chain_unit(0x1002, 1)),
        (CE2, mk_chain_unit(0x1003, 1)),
        (CE3, mk_chain_unit(0x1004, 0)),
    ]
    def run_seq(steps, memory):
        addr0, s0, r0 = steps[0]
        m, _ = execute(read, PIECES, addr0, 0, s0, registers=r0, memory=memory)
        esp = STACK - 0x40
        for addr, stack, regs in steps[1:]:
            m.mem_write(esp, struct.pack("<I", 0xFFFFFFFF))
            for i, val in enumerate(stack):
                m.mem_write(esp + 4 + 4 * i, struct.pack("<I", val & 0xFFFFFFFF))
            for name, reg in (("eax", UC_X86_REG_EAX), ("ecx", UC_X86_REG_ECX), ("edx", UC_X86_REG_EDX)):
                m.reg_write(reg, (regs or {}).get(name, 0))
            m.reg_write(UC_X86_REG_ESP, esp)
            try:
                m.emu_start(addr, 0xFFFFFFFF, count=100000)
            except UcError:
                if m.reg_read(UC_X86_REG_EIP) != 0xFFFFFFFF:
                    raise
        return m

    m_f = run_seq([
        (0x007BA13C, [], {}),
        (0x007B4D98, [CE0], {}),
        (0x007B4D98, [CE1], {}),
        (0x007B4D98, [CE2], {}),
        (0x007B4D98, [CE3], {}),
        (0x00786C54, [], {"ecx": CE1}),
        (0x00786C54, [], {"ecx": CE2}),
        (0x00786C54, [], {"ecx": CE3}),
        (0x00786BF0, [], {"ecx": CE2}),
    ], chain_mem)
    e2_has_root = m_f.reg_read(UC_X86_REG_EAX) != 0

    m_c = run_seq([
        (0x007BA13C, [], {}),
        (0x007B4D98, [CE0], {}),
        (0x007B4D98, [CE1], {}),
        (0x007B4D98, [CE2], {}),
        (0x007B4D98, [CE3], {}),
        (0x00786C54, [], {"ecx": CE1}),
        (0x00786C54, [], {"ecx": CE2}),
        (0x00786C54, [], {"ecx": CE3}),
        (0x00786C24, [], {"ecx": CE0}),
    ], chain_mem)
    e0_children = m_c.reg_read(UC_X86_REG_EAX)

    m_find = run_seq([
        (0x007BA13C, [], {}),
        (0x007B4D98, [CE0], {}),
        (0x007B4D98, [CE1], {}),
        (0x007B4D98, [CE2], {}),
        (0x007B4D98, [CE3], {}),
        (0x00786B3C, [0x1003], {}),
    ], chain_mem)
    found_ptr = m_find.reg_read(UC_X86_REG_EAX)
    found_id = struct.unpack("<H", m_find.mem_read(found_ptr + 28, 2))[0]

    write("00780874.json", [{
        "hitRetNonZero": ret_hit != 0,
        "hitMask": hm,
        "sweepEndY": sweep_end[1],
        "slot0Y": struct.unpack_from("<f", slots_raw, 4)[0],
        "slot0Flags": struct.unpack_from("<I", slots_raw, 24)[0],
        "slot2Y": struct.unpack_from("<f", slots_raw, 56 + 4)[0],
        "slot3Y": struct.unpack_from("<f", slots_raw, 84 + 4)[0],
        "missRetZero": ret_miss == 0,
        "missMask": struct.unpack("<I", cap_miss[0x00A9BC84])[0],
        "e2HasRoot": e2_has_root,
        "e0ChildCount": e0_children,
        "foundE2Id": found_id,
    }])


def gameplay_batch33_vectors(read):
    """Generate golden vectors for Batch 33 (00780284, 0077CEC0, 0069807C, 006AC458, 007A8F0C)."""
    # 1. 0x00780284: RayTestTriangle
    VERTS = 0x400AE200
    TRI = 0x400AE300
    ORIG = 0x400AE800
    DELTA = 0x400AE810
    HIT_BUF = 0x400AE900

    verts = struct.pack("<9f", 0.0, 5.0, 10.0, 10.0, 5.0, -10.0, -10.0, 5.0, -10.0)
    tri = struct.pack("<4H7f", 0, 1, 2, 0x20, 0.0, 1.0, 0.0, 0.0, 5.0, 0.0, 20.0)
    orig = struct.pack("<3f", 1.0, 20.0, 1.0)
    delta = struct.pack("<3f", 0.0, -50.0, 0.0)

    def run_ray(orig_b, mode, best_t=0.5, cnt=0, flag=0):
        mem = [
            (0x00A9BC8C, struct.pack("<I", 0x400AE880)),
            (0x400AE880, struct.pack("<i", flag)),
            (0x00A9BC90, struct.pack("<I", HIT_BUF)),
            (0x00A9BC94, struct.pack("<f", best_t)),
            (0x00A9BC98, struct.pack("<i", cnt)),
            (0x00AAB4C0, bytes(16)),
            (VERTS, verts), (TRI, tri), (ORIG, orig_b), (DELTA, delta), (HIT_BUF, bytes(32 * 28)),
        ]
        e, _, cap = run(
            read, 0x00780284, 0, [0, 0, 0, TRI, VERTS, mode],
            registers={"eax": ORIG, "edx": DELTA, "ecx": 0x20, "fpcw": 0x027F},
            memory=mem,
            capture=[(0x400AE880, 4), (0x00A9BC90, 12), (HIT_BUF, 84)],
        )
        return e, struct.unpack("<i", cap[0x400AE880])[0], cap[0x00A9BC90], cap[HIT_BUF]

    _, f0, g0, h0 = run_ray(orig, 0, best_t=0.5, cnt=0, flag=0)
    _, _, _, _ = run_ray(orig, 2, best_t=1.0, cnt=0, flag=0)
    # Two sequential mode-2 calls
    mem_m2 = [
        (0x00A9BC8C, struct.pack("<I", 0x400AE880)), (0x400AE880, bytes(4)),
        (0x00A9BC90, struct.pack("<I", HIT_BUF)), (0x00A9BC94, struct.pack("<f", 1.0)),
        (0x00A9BC98, bytes(4)), (0x00AAB4C0, bytes(16)),
        (VERTS, verts), (TRI, tri), (ORIG, orig), (DELTA, delta), (HIT_BUF, bytes(32 * 28)),
    ]
    m2, _ = execute(read, PIECES, 0x00780284, 0, [0, 0, 0, TRI, VERTS, 2], registers={"eax": ORIG, "edx": DELTA, "ecx": 0x20, "fpcw": 0x027F}, memory=mem_m2)
    m2.reg_write(UC_X86_REG_EAX, ORIG)
    m2.reg_write(UC_X86_REG_EDX, DELTA)
    m2.reg_write(UC_X86_REG_ECX, 0x20)
    m2.reg_write(UC_X86_REG_ESP, STACK - 0x40)
    m2.mem_write(STACK - 0x40, struct.pack("<7I", 0xFFFFFFFF, 0, 0, 0, TRI, VERTS, 2))
    try:
        m2.emu_start(0x00780284, 0xFFFFFFFF, count=100000)
    except UcError:
        if m2.reg_read(UC_X86_REG_EIP) != 0xFFFFFFFF:
            raise
    m2_cnt = struct.unpack("<i", m2.mem_read(0x00A9BC98, 4))[0]
    m2_cur = (struct.unpack("<I", m2.mem_read(0x00A9BC90, 4))[0] - HIT_BUF) // 28

    _, f3, g3, _ = run_ray(orig, 3, best_t=0.5, cnt=0, flag=0)

    # 2. 0x0077CEC0: ChatShortcutTokenQueue.DispatchFrontToken across all 46 shipped tokens
    PLY0 = 0x400AF000
    DISP = 0x400AF200
    VTBL = 0x400AF400
    STUBS = 0x400AF800
    vtbl_bytes = bytearray(320)
    stub_bytes = bytearray()
    for off in range(0, 300, 4):
        stub_addr = STUBS + len(stub_bytes)
        struct.pack_into("<I", vtbl_bytes, off, stub_addr)
        # mov eax, off; ret (exact 16-bit/32-bit value)
        stub_bytes += struct.pack("<BIB", 0xB8, off, 0xC3)

    ply_b = bytearray(0x400)
    struct.pack_into("<I", ply_b, 908, DISP)
    ptrs_46 = struct.unpack("<46I", read(0x009F8000, 46 * 4))
    disp_cases = []
    for p in ptrs_46:
        tok_s = bytes(read(p, 16)).decode("utf-16-le").split("\x00")[0]
        tok_buf = tok_s.encode("utf-16-le").ljust(320, b"\x00")
        d_mem = [
            (0x00A9C4F4, bytes(4)),
            (0x00A94254, struct.pack("<I", PLY0)),
            (PLY0, bytes(ply_b)),
            (DISP, struct.pack("<I", VTBL)),
            (VTBL, bytes(vtbl_bytes)),
            (STUBS, bytes(stub_bytes)),
            (0x00A9B220, tok_buf),
        ]
        e, _, _ = run(read, 0x0077CEC0, 0, [], memory=d_mem)
        disp_cases.append({"token": tok_s, "expected": struct.unpack("<h", struct.pack("<H", e & 0xFFFF))[0]})

    # 3. 0x007A8F0C (Clamp), 0x006AC458 (PlayerGrowthRecord), 0x0069807C (CombineCombatStats)
    clamp_cases = []
    for v, mn, mx in [(-5, 0, 10), (5, 0, 10), (20, 0, 10), (5, 10, 0)]:
        e, _, _ = run(read, 0x007A8F0C, 0, [v, mn, mx])
        clamp_cases.append({"v": v, "min": mn, "max": mx, "expected": struct.unpack("<i", struct.pack("<I", e))[0]})

    ply_c = bytearray(0x980)
    ply_c[0x961] = 2
    g_ptr, _, _ = run(read, 0x006AC458, 0, [PLY0], memory=[(PLY0, bytes(ply_c))])
    growth2_hex = bytes(read(g_ptr, 36)).hex()

    OUT_C = 0x400AFC00
    ITEM_C = 0x400AFC40
    WEP_C = 0x400AFC80
    UNIT_C = 0x400AFCC0
    ci = struct.pack("<8h", 200, 150, 80, 100, 40, 120, 15, 0)
    cw = struct.pack("<3h", 0, 95, 37)
    cu = bytearray(32)
    struct.pack_into("<6h", cu, 0, -100, 12, 22, 33, 44, 55)
    struct.pack_into("<h", cu, 28, 25)
    _, _, cap_comb = run(
        read, 0x0069807C, 0, [OUT_C, PLY0, ITEM_C, WEP_C, UNIT_C],
        registers={"fpcw": 0x027F},
        memory=[(OUT_C, bytes(24)), (PLY0, bytes(ply_c)), (ITEM_C, ci), (WEP_C, cw), (UNIT_C, bytes(cu))],
        capture=[(OUT_C, 22)],
    )

    write("00780284.json", [{
        "mode0Flag": f0 != 0,
        "mode0T": struct.unpack_from("<f", g0, 4)[0],
        "mode0HitY": struct.unpack_from("<f", h0, 4)[0],
        "mode2Count": m2_cnt,
        "mode2Cursor": m2_cur,
        "mode3Flag": f3 != 0,
        "mode3T": struct.unpack_from("<f", g3, 4)[0],
        "dispatchCases": disp_cases,
        "clampCases": clamp_cases,
        "growth2Hex": growth2_hex,
        "combinedStatsHex": cap_comb[OUT_C].hex(),
    }])


def gameplay_batch34_vectors(read):
    # 1. 0x00780FC0: GroundCollisionTracer.TraceSphereSweep
    STAGE = 0x400B0000
    SEC0 = 0x400B0200
    SEC1 = 0x400B0240
    MESH0 = 0x400B0300
    MESH1 = 0x400B0340
    VERTS0 = 0x400B0400
    TRIS0 = 0x400B0600
    QUERY = 0x400B0800
    OFFSETS = 0x400B0840
    TRI_SCRATCH = 0x400B1000
    HIT_BUF = 0x400B8000

    # Vertical slanted wall at x=3, facing -X (normal = (-0.8, 0, -0.6)) and gentler wall at z=6 (normal=(0, 0, -1))
    verts0 = struct.pack(
        "<18f",
        3.0, -5.0, -5.0,
        3.0, 5.0, 5.0,
        3.0, -5.0, 5.0,
        -5.0, -5.0, 6.0,
        5.0, 5.0, 6.0,
        5.0, -5.0, 6.0,
    )
    # Tri0: normal (-1,0,0), center (3,0,0), rad=10; Tri1: normal (0,0,-1), center (0,0,6), rad=10
    tris0 = (
        struct.pack("<4H7f", 0, 1, 2, 0x01, -1.0, 0.0, 0.0, 3.0, 0.0, 0.0, 10.0) +
        struct.pack("<4H7f", 3, 4, 5, 0x01, 0.0, 0.0, -1.0, 0.0, 0.0, 6.0, 10.0)
    )
    mesh0 = struct.pack("<4I", 0, VERTS0, 2, TRIS0)
    sec0 = struct.pack("<I4fI", MESH0, 0.0, 0.0, 0.0, 20.0, 0x01)
    sec1 = struct.pack("<I4fI", MESH1, 500.0, 0.0, 0.0, 5.0, 0x01)
    stage_tbl = bytearray(256)
    struct.pack_into("<2I", stage_tbl, 0x1C, SEC0, 0)
    offsets = struct.pack("<6f", 0.0, 0.0, 8.0, 5.0, 0.0, 0.0)
    query = struct.pack("<IfI3fI", 2, 2.0, 0x01, 0.0, 0.0, 0.0, OFFSETS)

    sweep_mem = [
        (0x00AAB3F0, struct.pack("<I", STAGE)),
        (STAGE, bytes(stage_tbl)),
        (SEC0, sec0), (SEC1, sec1),
        (MESH0, mesh0), (VERTS0, verts0), (TRIS0, tris0),
        (QUERY, query), (OFFSETS, offsets),
        (0x00A9B500, bytes(1024)),
        (0x00A9BC80, struct.pack("<I", TRI_SCRATCH)), (TRI_SCRATCH, bytes(0x6000)),
        (0x00A9BC9C, struct.pack("<2Ii f", 0, HIT_BUF, -1, -1.0)), (HIT_BUF, bytes(64 * 4)),
        (0x00A9BC90, bytes(4)), (0x00A9BC94, struct.pack("<f", 1.0)),
        (0x00AAB4C0, bytes(16)),
    ]
    res_ptr, _, cap_sw = run(
        read, 0x00780FC0, 0, [QUERY],
        registers={"fpcw": 0x027F},
        memory=sweep_mem,
        capture=[(0x00A9BC9C, 16), (HIT_BUF, 2 * 28)],
    )
    hit_flag, _, best_idx, best_proj = struct.unpack("<iIif", cap_sw[0x00A9BC9C])

    # Miss case (layer mask mismatch)
    query_miss = struct.pack("<IfI3fI", 2, 2.0, 0x80, 0.0, 0.0, 0.0, OFFSETS)
    miss_ptr, _, _ = run(
        read, 0x00780FC0, 0, [QUERY],
        registers={"fpcw": 0x027F},
        memory=[(k, query_miss) if k == QUERY else (k, v) for k, v in sweep_mem],
    )

    # 2. 0x005C7598: FieldItemPool.Reset
    POOL = 0x400C0000
    SLICES = 0x400DF000
    CURSORS = 0x400DF080
    COUNTS = 0x400DF100
    pool_mem = [
        (0x00A8D8A4, struct.pack("<I", POOL)), (POOL, b"\xAA" * 124416),
        (0x00A8D8A0, struct.pack("<I", SLICES)), (SLICES, bytes(18 * 4)),
        (0x00A8D89C, struct.pack("<I", CURSORS)), (CURSORS, b"\x11" * (18 * 4)),
        (0x00A8D890, struct.pack("<I", COUNTS)), (COUNTS, b"\x22" * (18 * 2)),
        (0x00A8D894, struct.pack("<I", 99)),
    ]
    m_pool, _ = execute(
        read, PIECES, 0x005C7598, 0, [], memory=pool_mem
    )
    m_pool.reg_write(UC_X86_REG_ESP, STACK - 0x20)
    m_pool.mem_write(STACK - 0x20, struct.pack("<I", 0xFFFFFFFF))
    try:
        m_pool.emu_start(0x005C7598, 0xFFFFFFFF, count=5000000)
    except UcError:
        if m_pool.reg_read(UC_X86_REG_EIP) != 0xFFFFFFFF:
            raise
    slot0_hex = bytes(m_pool.mem_read(POOL, 36)).hex()
    slot_last_hex = bytes(m_pool.mem_read(POOL + 3455 * 36, 36)).hex()
    room_offsets = [p - POOL for p in struct.unpack("<18I", m_pool.mem_read(SLICES, 18 * 4))]
    pool_cursors = list(struct.unpack("<18i", m_pool.mem_read(CURSORS, 18 * 4)))
    pool_counts = list(struct.unpack("<18h", m_pool.mem_read(COUNTS, 18 * 2)))
    active_after = struct.unpack("<i", m_pool.mem_read(0x00A8D894, 4))[0]

    # 3. 0x00770DA4: CombatActionState.ConfigureWindow
    ACT = 0x400B9000
    TMPL = 0x400B9400
    SRC = 0x400B9440
    TGT = 0x400B9480
    act_buf = bytearray(900)
    struct.pack_into("<ff", act_buf, 632, 0.5, 0.25)
    struct.pack_into("<f", act_buf, 644, 0.25)
    struct.pack_into("<2h", act_buf, 704, 12, -8)
    tmpl_bytes = bytearray(28)
    struct.pack_into("<7h", tmpl_bytes, 0, 100, 20, -15, 35, 10, 45, 7)
    struct.pack_into("<i", tmpl_bytes, 24, 200)
    src_bytes = struct.pack("<3h", 30, 85, 15)
    tgt_bytes = struct.pack("<15h", 50, 11, 12, 13, 14, 15, 0, 0, 0, 0, 0, 0, 0, 0, -5)
    ok1, _, cap_a1 = run(
        read, 0x00770DA4, 0, [TMPL, SRC, TGT, struct.unpack("<I", struct.pack("<f", 0.5))[0], struct.unpack("<I", struct.pack("<f", 1.5))[0]],
        registers={"ecx": ACT, "fpcw": 0x027F},
        memory=[(ACT, bytes(act_buf)), (TMPL, bytes(tmpl_bytes)), (SRC, src_bytes), (TGT, tgt_bytes)],
        capture=[(ACT, 840)],
    )
    a1_slice1 = cap_a1[ACT][700:728].hex()
    a1_slice2 = cap_a1[ACT][758:768].hex() + cap_a1[ACT][820:824].hex()

    # Reuse template with Flags |= 4
    act_buf2 = bytearray(cap_a1[ACT])
    struct.pack_into("<I", act_buf2, 744, 4)
    ok2, _, cap_a2 = run(
        read, 0x00770DA4, 0, [0, 0, 0, struct.unpack("<I", struct.pack("<f", 0.75))[0], struct.unpack("<I", struct.pack("<f", 2.0))[0]],
        registers={"ecx": ACT, "fpcw": 0x027F},
        memory=[(ACT, bytes(act_buf2)), (TMPL, bytes(tmpl_bytes)), (SRC, src_bytes), (TGT, tgt_bytes)],
        capture=[(ACT, 840)],
    )
    a2_slice1 = cap_a2[ACT][700:728].hex() + cap_a2[ACT][820:824].hex()

    # 4. 0x0067B9EC: HexOverlayWalker.Step (patched rand() -> 0)
    WALK = 0x400B9800
    rand_patch = (0x008587A5, bytes.fromhex("31C0C3"))
    # Case A: sub-interval accumulation
    wk_a = bytearray(164)
    struct.pack_into("<4h", wk_a, 28, 3, 2, 2, 2)
    struct.pack_into("<f", wk_a, 156, 0.25)
    _, _, cap_wa = run(
        read, 0x0067B9EC, 0, [],
        registers={"ecx": WALK, "fpcw": 0x027F},
        memory=[rand_patch, (0x00A90050, struct.pack("<f", 0.5)), (WALK, bytes(wk_a))],
        capture=[(WALK, 160)],
    )
    # Case B: step from (3, 2) prev=(2, 2) -> group 0 backtrack=(-1, 0), rand()=0 tries 0->1 -> (3, 1)
    _, _, cap_wb = run(
        read, 0x0067B9EC, 0, [],
        registers={"ecx": WALK, "fpcw": 0x027F},
        memory=[rand_patch, (0x00A90050, struct.pack("<f", 0.9)), (WALK, bytes(cap_wa[WALK]))],
        capture=[(WALK, 160)],
    )
    # Case C: corner (0, 0) prev=(0, 1) -> blockedCount=2 -> only neighbor is (0, 1) (backtrack allowed under blockedCount==2)
    wk_c = bytearray(164)
    struct.pack_into("<4h", wk_c, 28, 0, 0, 1, 0)
    struct.pack_into("<f", wk_c, 156, 1.0)
    _, _, cap_wc = run(
        read, 0x0067B9EC, 0, [],
        registers={"ecx": WALK, "fpcw": 0x027F},
        memory=[rand_patch, (0x00A90050, struct.pack("<f", 0.2)), (WALK, bytes(wk_c))],
        capture=[(WALK, 160)],
    )

    write("00780FC0.json", [{
        "sweepNonNull": res_ptr != 0,
        "sweepMissNull": miss_ptr == 0,
        "hitFlag": hit_flag != 0,
        "bestIndex": best_idx,
        "bestNormalProjection": best_proj,
        "hitsHex": cap_sw[HIT_BUF].hex(),
        "poolSlot0Hex": slot0_hex,
        "poolSlotLastHex": slot_last_hex,
        "poolRoomOffsets": room_offsets,
        "poolCursors": pool_cursors,
        "poolCounts": pool_counts,
        "poolActiveAfter": active_after,
        "actionOk1": ok1 != 0,
        "action1Slice1Hex": a1_slice1,
        "action1Slice2Hex": a1_slice2,
        "actionOk2": ok2 != 0,
        "action2SliceHex": a2_slice1,
        "walkAAccum": struct.unpack_from("<f", cap_wa[WALK], 156)[0],
        "walkBTrailHeadHex": cap_wb[WALK][28:44].hex(),
        "walkBAccum": struct.unpack_from("<f", cap_wb[WALK], 156)[0],
        "walkCTrailHeadHex": cap_wc[WALK][28:40].hex(),
    }])


def gameplay_batch35_vectors(read):
    # 1. 0x00779868: CombatActionState.ClearEffectsByStage
    ACT = 0x400C0000
    act1 = bytearray(900)
    struct.pack_into("<i", act1, 48, 0x403F)
    struct.pack_into("<ifi", act1, 604, 15, 1.5, 9)
    struct.pack_into("<ifi", act1, 616, 3, 0.25, 8)
    struct.pack_into("<ifi", act1, 628, 11, 0.5, 7)
    struct.pack_into("<ifi", act1, 640, 12, 0.2, 6)
    struct.pack_into("<ifi", act1, 652, 5, 3.0, 4)
    struct.pack_into("<8h", act1, 708, 100, 40, 80, 50, 150, 60, 100, 60)
    r1, _, cap_a1 = run(
        read, 0x00779868, 0, [6],
        registers={"ecx": ACT, "fpcw": 0x027F},
        memory=[(ACT, bytes(act1))],
        capture=[(ACT, 840)],
    )
    a1 = cap_a1[ACT]

    act2 = bytearray(900)
    struct.pack_into("<i", act2, 48, 0x403F)
    struct.pack_into("<ifi", act2, 604, 16, 0.25, 5)
    struct.pack_into("<ifi", act2, 616, 18, 1.0, 4)
    struct.pack_into("<8h", act2, 708, 10, 20, 80, 30, 10, 20, 100, 30)
    r2, _, cap_a2 = run(
        read, 0x00779868, 0, [2],
        registers={"ecx": ACT, "fpcw": 0x027F},
        memory=[(ACT, bytes(act2))],
        capture=[(ACT, 840)],
    )
    a2 = cap_a2[ACT]

    # 2. 0x004F3B9C: MenuNavigationInput.Poll across held frames 0..8
    pad_bytes = bytearray(80)
    struct.pack_into("<2h", pad_bytes, 20, -200, 0)  # AnalogX = -200 (< -115 -> LeftMask = 0x40000)
    nav_mem = [
        (0x00AAE75C, bytes(pad_bytes)),
        (0x00A725D8, bytes(0x50)),
    ]
    nav_frames = []
    cur_nav = {addr: data for addr, data in nav_mem}
    for step in range(9):
        if step == 8:
            # Release stick, verify repeat resets
            pb = bytearray(pad_bytes)
            struct.pack_into("<2h", pb, 20, 0, 0)
            cur_nav[0x00AAE75C] = bytes(pb)
        ret, _, cap_nav = run(
            read, 0x004F3B9C, 0, [],
            memory=list(cur_nav.items()),
            capture=[(0x00A725D8, 0x50)],
        )
        cur_nav[0x00A725D8] = bytes(cap_nav[0x00A725D8])
        rep_dir, rep_tmr, held, pressed, rep_btn = struct.unpack_from("<IiIII", cur_nav[0x00A725D8], 0x34)
        nav_frames.append({
            "ret": struct.unpack("<i", struct.pack("<I", ret))[0],
            "repeatDir": rep_dir,
            "repeatTimer": rep_tmr,
            "held": held,
            "pressed": pressed,
            "repeatButtons": rep_btn,
        })

    # 3. 0x0040F3AC: PaletteSlotAnimator.Update
    OWN = 0x400C2000
    own_b = bytearray(256)
    struct.pack_into("<i", own_b, 236, 1)    # CurrentPage = 1
    struct.pack_into("<I", own_b, 188, 10)   # 172 + 16*1 = 188 -> BasePages[2] = 10
    slots_in = bytearray(4 * 44)
    for idx, (tpage, alpha, fl) in enumerate([(10, 0.5, 1), (11, 0.98, 1), (12, 0.25, 0), (13, 0.4, 1)]):
        off = idx * 44
        struct.pack_into("<fII", slots_in, off + 0x20, alpha, tpage, fl)
    _, _, cap_pal = run(
        read, 0x0040F3AC, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(0x00A3B050, struct.pack("<I", OWN)), (OWN, bytes(own_b)), (0x00A3AE80, bytes(slots_in))],
        capture=[(0x00A3AE80, 176)],
    )

    # 4. 0x0065A5F0: AmbientFlockController.Step
    FLOCK = 0x400C3000
    BOIDS = 0x400C3400
    PLY = 0x400C3800
    ply_b = bytearray(128)
    struct.pack_into("<3f", ply_b, 56, 5.0, 0.0, 5.0)
    boid0 = bytearray(68)
    struct.pack_into("<3f", boid0, 0, 0.0, 0.0, 0.0)
    struct.pack_into("<3f", boid0, 12, 0.0, 0.0, 0.0)
    struct.pack_into("<3f", boid0, 24, 0.1, 0.0, 0.2)
    struct.pack_into("<if2h", boid0, 36, 100, 19.8, 256, 512)
    struct.pack_into("<2hi", boid0, 48, 1, 0, 77)
    flock_b = bytearray(172)
    struct.pack_into("<3f", flock_b, 56, 0.0, 0.0, 0.0)
    struct.pack_into("<h", flock_b, 96, 128)
    struct.pack_into("<3f", flock_b, 104, 20.0, 20.0, 20.0)
    struct.pack_into("<4I", flock_b, 148, 1, 0, 0, BOIDS)
    # Also test rand() returning 0x4000 via mov eax, 0x4000; ret
    rand_4000 = bytes.fromhex("B800400000C3")
    _, _, cap_fl = run(
        read, 0x0065A5F0, 0, [],
        registers={"ecx": FLOCK, "fpcw": 0x027F},
        memory=[
            (0x008587A5, rand_4000),
            (0x00A8F87C, struct.pack("<i", 1)),
            (0x00A9C4F4, struct.pack("<I", 0)),
            (0x00A94254, struct.pack("<I", PLY)),
            (PLY, bytes(ply_b)),
            (FLOCK, bytes(flock_b)),
            (BOIDS, bytes(boid0)),
        ],
        capture=[(FLOCK, 168), (BOIDS, 68)],
    )

    write("0065A5F0.json", [{
        "clearRet1": r1,
        "clear1Flags48": struct.unpack_from("<i", a1, 48)[0],
        "clear1Mask824": struct.unpack_from("<i", a1, 824)[0],
        "clear1ShortsHex": a1[708:724].hex(),
        "clearRet2": r2,
        "clear2Flags48": struct.unpack_from("<i", a2, 48)[0],
        "clear2KindB": struct.unpack_from("<i", a2, 616)[0],
        "clear2ShortsHex": a2[708:724].hex(),
        "navFrames": nav_frames,
        "paletteSlotsHex": cap_pal[0x00A3AE80].hex(),
        "flockFrameAfter": struct.unpack_from("<i", cap_fl[FLOCK], 152)[0],
        "flockBoid0Hex": cap_fl[BOIDS].hex(),
    }])


def gameplay_batch36_vectors(read):
    # 1. CausticWaterGrid: 0x00504CF8, 0x005041F0, 0x0050431A, 0x00504776
    SIN_LUT = 0x400C4000
    IDX_LUT = 0x400C5000
    GRID = 0x400C8000

    # Patch sub_82E940 to return SIN_LUT so 0x00504CF8 populates 360 floats directly.
    patch_alloc = bytes.fromhex("B8") + struct.pack("<I", SIN_LUT) + bytes.fromhex("C3")
    _, _, cap_lut = run(
        read, 0x00504CF8, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(0x0082E940, patch_alloc), (SIN_LUT, bytes(360 * 4)), (0x00A72B28, bytes(4))],
        capture=[(SIN_LUT, 360 * 4)],
    )
    sin_bytes = bytes(cap_lut[SIN_LUT])

    # Build a bijective 64x64 permutation index LUT (fits inside 4096-entry ushort grid).
    idx_lut = bytearray(64 * 64 * 2)
    for row in range(64):
        for col in range(64):
            struct.pack_into("<H", idx_lut, (row * 64 + col) * 2, row * 64 + col)

    grid_init = bytearray(4096 * 2)
    for i in range(4096):
        struct.pack_into("<H", grid_init, i * 2, ((i * 3) & 0xFF) | (((i * 5) & 0xFF) << 8))

    # 0x0050431A (eax=GRID, dl=80, cl=40, stack=[0, 0, 0, phaseU=15, phaseV=42, step=3])
    m_off, _ = execute(
        read, PIECES, 0x0050431A, 0, [0, 0, 0, 15, 42, 3],
        registers={"eax": GRID, "edx": 80, "ecx": 40, "fpcw": 0x027F},
        memory=[
            (0x00A72B28, struct.pack("<I", SIN_LUT)), (SIN_LUT, sin_bytes),
            (0x00A72B2C, struct.pack("<I", IDX_LUT)), (IDX_LUT, bytes(idx_lut)),
            (GRID, bytes(grid_init)),
        ],
    )
    ret_off = m_off.reg_read(UC_X86_REG_EAX) & 0xFFFF
    cap_off_grid = bytes(m_off.mem_read(GRID, 4096 * 2))

    # 0x00504776 (eax=GRID, dl=60, cl=30, stack=[0, 0, 0, phaseU=10, phaseV=25, step=5])
    m_lin, _ = execute(
        read, PIECES, 0x00504776, 0, [0, 0, 0, 10, 25, 5],
        registers={"eax": GRID, "edx": 60, "ecx": 30, "fpcw": 0x027F},
        memory=[
            (0x00A72B28, struct.pack("<I", SIN_LUT)), (SIN_LUT, sin_bytes),
            (0x00A72B2C, struct.pack("<I", IDX_LUT)), (IDX_LUT, bytes(idx_lut)),
            (GRID, bytes(grid_init)),
        ],
    )
    ret_lin = m_lin.reg_read(UC_X86_REG_EAX) & 0xFFFF
    cap_lin_grid = bytes(m_lin.mem_read(GRID, 4096 * 2))

    # 2. RadialShockwaveEffect: 0x0053DF30 and 0x0053D704
    _, _, cap_tbl = run(
        read, 0x0053DF30, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(0x008587A5, bytes.fromhex("B800400000C3")), (0x00A73660, bytes(72)), (0x00A736A8, bytes(48))],
        capture=[(0x00A73660, 72), (0x00A736A8, 48)],
    )
    dirs_b = bytes(cap_tbl[0x00A73660])
    pal_b = bytes(cap_tbl[0x00A736A8])

    RING = 0x400CA000
    ring_in = bytearray(260)
    struct.pack_into("<H", ring_in, 8, 0)          # Flags = 0
    struct.pack_into("<I", ring_in, 28, 0)         # Stage = 0
    struct.pack_into("<f", ring_in, 44, 0.8)       # Alpha = 0.8
    struct.pack_into("<i", ring_in, 48, 2)         # ColorPhase = 2
    struct.pack_into("<i", ring_in, 52, 1024)      # SpinAngle = 1024
    struct.pack_into("<ff", ring_in, 56, 5.0, 10.0) # Radius=5, MaxRadius=10 (triggers Stage->1 on next step)
    r_step1, _, cap_r1 = run(
        read, 0x0053D704, 0, [],
        registers={"ecx": RING, "fpcw": 0x027F},
        memory=[(0x00A73660, dirs_b), (0x00A736A8, pal_b), (RING, bytes(ring_in))],
        capture=[(RING, 256)],
    )
    r_step2, _, cap_r2 = run(
        read, 0x0053D704, 0, [],
        registers={"ecx": RING, "fpcw": 0x027F},
        memory=[(0x00A73660, dirs_b), (0x00A736A8, pal_b), (RING, bytes(cap_r1[RING]))],
        capture=[(RING, 256)],
    )

    # 3. ChatBannerText: 0x00616650
    BAN = 0x400CB000
    SRC_W = 0x400CB200
    wtext = "Hello PSO\nWorld_12345678901234567890!".encode("utf-16-le") + b"\x00\x00"
    ban_in = b"\xEE" * 240
    _, _, cap_ban = run(
        read, 0x00616650, 0, [SRC_W],
        registers={"ecx": BAN},
        memory=[(BAN, ban_in), (SRC_W, wtext)],
        capture=[(BAN, 232)],
    )

    write("0050431A.json", [{
        "sinLutHex": sin_bytes[:64].hex(),
        "retOff": ret_off,
        "offGridSliceHex": cap_off_grid[:256].hex(),
        "offGridCornerHex": cap_off_grid[4096 * 2 - 16:].hex(),
        "retLin": ret_lin,
        "linGridSliceHex": cap_lin_grid[:256].hex(),
        "linGridCornerHex": cap_lin_grid[4096 * 2 - 16:].hex(),
        "dirsHex": dirs_b.hex(),
        "paletteHex": pal_b.hex(),
        "ringRet1": r_step1,
        "ringState1Hex": cap_r1[RING].hex(),
        "ringRet2": r_step2,
        "ringState2Hex": cap_r2[RING].hex(),
        "bannerSliceHex": cap_ban[BAN][164:230].hex(),
    }])


def gameplay_batch37_vectors(read):
    # 1. StageLightTable: 0x007959C8, 0x00794AC8, 0x007947DC
    # Note PrimaryLights (0x00A9CEE0, 32*44 = 1408B), SecondaryLights (0x00A9CD80, 8*44 = 352B)
    dirt_sec = b"\x55" * (8 * 44)
    dirt_pri = b"\x77" * (32 * 44)
    init_mem = [
        (0x00A9CD80, dirt_sec),
        (0x00A9CEE0, dirt_pri),
        (0x00A9D4DC, struct.pack("<i", 5)),
        (0x00A9D4E0, struct.pack("<i", 9)),
    ]
    _, _, cap_r1 = run(
        read, 0x007959C8, 0, [],
        memory=init_mem,
        capture=[(0x00A9CD80, 8 * 44), (0x00A9CEE0, 32 * 44), (0x00A9D4DC, 8)],
    )
    sec_cnt_after_59C8, pri_cnt_after_59C8 = struct.unpack("<2i", cap_r1[0x00A9D4DC])

    _, _, cap_r2 = run(
        read, 0x00794AC8, 0, [],
        memory=init_mem,
        capture=[(0x00A9CD80, 8 * 44), (0x00A9CEE0, 32 * 44), (0x00A9D4DC, 8)],
    )
    sec_cnt_after_4AC8, pri_cnt_after_4AC8 = struct.unpack("<2i", cap_r2[0x00A9D4DC])

    # ResolveLight (0x007947DC): populate 7 primary lights (tests unrolled 5-step loop + tail)
    OUT_DIR = 0x400CC000
    OUT_COL = 0x400CC020
    pri_tbl = bytearray(bytes(cap_r2[0x00A9CEE0]))
    struct.pack_into("<3f8I", pri_tbl, 6 * 44, 0.25, -0.5, 0.75, 0x11223344, 0x22334455, 0x33445566, 0x44556677, 0, 0, 0, 4242)
    fb_mem = [
        (0x00A9CEE0, bytes(pri_tbl)),
        (0x00A9D4E0, struct.pack("<i", 7)),
        (0x00A9D46C, struct.pack("<3f", -1.0, 2.0, -3.0)),
        (0x00A9D484, struct.pack("<4I", 0xAABBCCDD, 0x01020304, 0x05060708, 0x090A0B0C)),
        (OUT_DIR, bytes(12)),
        (OUT_COL, bytes(16)),
    ]
    res_hit, _, cap_hit = run(read, 0x007947DC, 0, [OUT_DIR, OUT_COL, 4242], memory=fb_mem, capture=[(OUT_DIR, 12), (OUT_COL, 16)])
    res_miss, _, cap_miss = run(read, 0x007947DC, 0, [OUT_DIR, OUT_COL, 9999], memory=fb_mem, capture=[(OUT_DIR, 12), (OUT_COL, 16)])

    # 2. RadialShockwaveEffect.Create (0x0053D420)
    _, _, cap_tbl = run(
        read, 0x0053DF30, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(0x008587A5, bytes.fromhex("B800400000C3")), (0x00A73660, bytes(72)), (0x00A736A8, bytes(48))],
        capture=[(0x00A73660, 72), (0x00A736A8, 48)],
    )
    POS_IN = 0x400CC100
    RING_C = 0x400CC200
    _, _, cap_ringc = run(
        read, 0x0053D420, 0, [0, POS_IN, struct.unpack("<I", struct.pack("<f", 45.0))[0]],
        registers={"ecx": RING_C, "fpcw": 0x027F},
        memory=[
            (0x008193CC, bytes.fromhex("C20400")),  # ret 4 base ctor stub
            (0x00A73660, bytes(cap_tbl[0x00A73660])),
            (0x00A736A8, bytes(cap_tbl[0x00A736A8])),
            (POS_IN, struct.pack("<3f", 12.5, 3.0, -7.25)),
            (RING_C, bytes(260)),
        ],
        capture=[(RING_C, 256)],
    )

    # 3. ChallengeModeManager.FormatStageSummary (0x004DD29C)
    SUM = 0x400CD000
    UTX = 0x400CE000
    UTX_LIST = 0x400CE100
    STR_BASE = 0x400CE400
    labels = {
        83: "STAGE ",
        84: "TIME",
        85: "BEST",
        86: "NEW RECORD!",
        87: "TITLE",
        88: "RANK",
    }
    utx_hdr = bytearray(64)
    struct.pack_into("<I", utx_hdr, 48, UTX_LIST)
    utx_ptrs = bytearray(400)
    str_blob = bytearray()
    for idx, text in labels.items():
        addr = STR_BASE + len(str_blob)
        struct.pack_into("<I", utx_ptrs, idx * 4, addr)
        str_blob += text.encode("utf-16-le") + b"\x00\x00"

    PTD = 0x400CF000
    ptd_stub = bytes.fromhex("B8") + struct.pack("<I", PTD) + b"\xC3"

    def run_summary(stage, best, prev_t, prev_title, prev_rank, cur_t, cur_title, cur_rank, ep_flag=0):
        buf = bytearray(0x280)
        struct.pack_into("<i", buf, 0x22C, stage)
        struct.pack_into("<i", buf, 0x234, best)
        struct.pack_into("<i", buf, 0x238, prev_t)
        pt = prev_title.encode("utf-16-le") + b"\x00\x00"
        buf[0x23C:0x23C + len(pt)] = pt
        struct.pack_into("<i", buf, 0x254, prev_rank)
        struct.pack_into("<i", buf, 0x258, cur_t)
        ct = cur_title.encode("utf-16-le") + b"\x00\x00"
        buf[0x25C:0x25C + len(ct)] = ct
        struct.pack_into("<i", buf, 0x274, cur_rank)
        _, _, cap = run(
            read, 0x004DD29C, 0, [],
            registers={"ecx": SUM},
            memory=[
                (0x0, bytes(0x1000)),
                (0x0085C583, ptd_stub),
                (PTD, bytes(512)),
                (0x0085E57A, b"\xC3"),
                (0x0085E4C5, b"\xC3"),
                (0x00A9CD50, struct.pack("<I", UTX)),
                (UTX, bytes(utx_hdr)),
                (UTX_LIST, bytes(utx_ptrs)),
                (STR_BASE, bytes(str_blob)),
                (0x00AAFDB8, struct.pack("<I", ep_flag)),  # EpisodeModeFlag (sub_4D91F8)
                (0x00A48C30, bytes(4)),
                (SUM, bytes(buf)),
            ],
            capture=[(SUM, 0x22C)],
        )
        raw = bytes(cap[SUM][0x2C:0x22C])
        return raw.decode("utf-16-le").split("\x00")[0]

    sum1 = run_summary(2, 1250, 1500, "Rookie", 1, 1325, "Veteran", 3, ep_flag=0)
    sum2 = run_summary(0, 0, 0, "SameTitle", 2, 1200, "SameTitle", 2, ep_flag=0)

    write("00794AC8.json", [{
        "secCount59C8": sec_cnt_after_59C8,
        "priCount59C8": pri_cnt_after_59C8,
        "secCount4AC8": sec_cnt_after_4AC8,
        "priCount4AC8": pri_cnt_after_4AC8,
        "priTailHex59C8": cap_r1[0x00A9CEE0][31 * 44:].hex(),
        "secTailHex4AC8": cap_r2[0x00A9CD80][7 * 44:].hex(),
        "resolveHitRet": res_hit,
        "resolveHitDirHex": cap_hit[OUT_DIR].hex(),
        "resolveHitColHex": cap_hit[OUT_COL].hex(),
        "resolveMissRet": res_miss,
        "resolveMissDirHex": cap_miss[OUT_DIR].hex(),
        "resolveMissColHex": cap_miss[OUT_COL].hex(),
        "ringCreateHex": cap_ringc[RING_C].hex(),
        "summary1": sum1,
        "summary2": sum2,
    }])


def gameplay_batch38_vectors(read):
    """Generate golden vectors for Batch 38 (0077FFFC, 00780D3C, 00503B98, 00763958, 00763400, 007637F0, 007638A4)."""
    # 1. GroundCollisionTracer: 0x0077FFFC (TraceSegment) and 0x00780D3C (TraceWallSegment)
    STAGE = 0x400D0000
    SEC0 = 0x400D0200
    MESH0 = 0x400D0280
    VERTS = 0x400D0300
    TRIS = 0x400D0400
    START = 0x400D0500
    END = 0x400D0520
    HIT_RES = 0x400D0600

    # 9 vertices:
    # Tri 0: floor at Y=5 (0,1,2) flags=0x0024
    # Tri 1: upper floor at Y=12 (3,4,5) flags=0x0002
    # Tri 2: vertical wall at Z=0 facing -Z (6,7,8), normal=(0,0,-1), flags=0x8000
    verts_b = struct.pack(
        "<27f",
        0.0, 5.0, 10.0, 10.0, 5.0, -10.0, -10.0, 5.0, -10.0,
        0.0, 12.0, 10.0, 10.0, 12.0, -10.0, -10.0, 12.0, -10.0,
        0.0, 10.0, 0.0, 10.0, 0.0, 0.0, -10.0, 0.0, 0.0,
    )
    tris_b = (
        struct.pack("<4H7f", 0, 1, 2, 0x0024, 0.0, 1.0, 0.0, 0.0, 5.0, 0.0, 20.0)
        + struct.pack("<4H7f", 3, 4, 5, 0x0002, 0.0, 1.0, 0.0, 0.0, 12.0, 0.0, 20.0)
        + struct.pack("<4H7f", 6, 7, 8, 0x8000, 0.0, 0.0, -1.0, 0.0, 5.0, 0.0, 20.0)
    )
    mesh_b = struct.pack("<IIII", 0, VERTS, 3, TRIS)
    sec0_b = struct.pack("<I4fI", MESH0, 0.0, 5.0, 0.0, 25.0, 0x8026)
    stage_b = bytearray(0x40)
    struct.pack_into("<II", stage_b, 0x1C, SEC0, 0)

    col_mem = [
        (0x00A9B500, bytes(0x780)),
        (0x00AAB3F0, struct.pack("<I", STAGE)),
        (0x00AAB4C0, bytes(16)),
        (0x00AAB4F0, bytes(16)),
        (0x00A9BC88, struct.pack("<I", HIT_RES)),
        (STAGE, bytes(stage_b)),
        (SEC0, sec0_b),
        (MESH0, mesh_b),
        (VERTS, verts_b),
        (TRIS, tris_b),
        (HIT_RES, bytes(160)),
    ]

    seg_hit, _, cap_seg_hit = run(
        read, 0x0077FFFC, 0, [START, END, 0x0026],
        registers={"fpcw": 0x027F},
        memory=col_mem + [(START, struct.pack("<3f", 1.0, 20.0, 1.0)), (END, struct.pack("<3f", 1.0, 0.0, 1.0))],
        capture=[(0x00A9BC84, 4), (HIT_RES, 28)],
    )
    seg_miss, _, _ = run(
        read, 0x0077FFFC, 0, [START, END, 0x0026],
        registers={"fpcw": 0x027F},
        memory=col_mem + [(START, struct.pack("<3f", 500.0, 20.0, 500.0)), (END, struct.pack("<3f", 500.0, 0.0, 500.0))],
    )
    wall_hit, _, cap_wall_hit = run(
        read, 0x00780D3C, 0, [START, END],
        registers={"fpcw": 0x027F},
        memory=col_mem + [(START, struct.pack("<3f", 1.0, 5.0, -5.0)), (END, struct.pack("<3f", 1.0, 5.0, 5.0))],
        capture=[(0x00A9BC84, 4), (HIT_RES, 28)],
    )
    wall_miss, _, _ = run(
        read, 0x00780D3C, 0, [START, END],
        registers={"fpcw": 0x027F},
        memory=col_mem + [(START, struct.pack("<3f", 1.0, 5.0, -5.0)), (END, struct.pack("<3f", 1.0, 5.0, -1.0))],
    )

    # 2. CausticWaterGrid.ScrollAndStepUv (0x00503B98)
    SIN_LUT = 0x400D2000
    IDX_LUT = 0x400D3000
    GRID = 0x400D6000
    patch_alloc = bytes.fromhex("B8") + struct.pack("<I", SIN_LUT) + bytes.fromhex("C3")
    _, _, cap_lut = run(
        read, 0x00504CF8, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(0x0082E940, patch_alloc), (SIN_LUT, bytes(360 * 4)), (0x00A72B28, bytes(4))],
        capture=[(SIN_LUT, 360 * 4)],
    )
    sin_bytes = bytes(cap_lut[SIN_LUT])
    idx_lut = bytearray(64 * 64 * 2)
    for r in range(64):
        for c in range(64):
            struct.pack_into("<H", idx_lut, (r * 64 + c) * 2, r * 64 + c)
    grid_init = bytearray(4096 * 2)
    for i in range(4096):
        struct.pack_into("<H", grid_init, i * 2, ((i * 7 + 11) & 0xFF) | (((i * 13 + 3) & 0xFF) << 8))

    m_sc1, _ = execute(
        read, PIECES, 0x00503B98, 0, [0, 0, 0, 90, 75],
        registers={"eax": GRID, "edx": 5, "ecx": 3, "fpcw": 0x027F},
        memory=[
            (0x00A72B28, struct.pack("<I", SIN_LUT)), (SIN_LUT, sin_bytes),
            (0x00A72B2C, struct.pack("<I", IDX_LUT)), (IDX_LUT, bytes(idx_lut)),
            (GRID, bytes(grid_init)),
        ],
    )
    scroll_ret1 = m_sc1.reg_read(UC_X86_REG_EAX)
    scroll_grid1 = bytes(m_sc1.mem_read(GRID, 4096 * 2))

    m_sc2, _ = execute(
        read, PIECES, 0x00503B98, 0, [0, 0, 0, 120, 45],
        registers={"eax": GRID, "edx": 0, "ecx": 0, "fpcw": 0x027F},
        memory=[
            (0x00A72B28, struct.pack("<I", SIN_LUT)), (SIN_LUT, sin_bytes),
            (0x00A72B2C, struct.pack("<I", IDX_LUT)), (IDX_LUT, bytes(idx_lut)),
            (GRID, bytes(grid_init)),
        ],
    )
    scroll_ret2 = m_sc2.reg_read(UC_X86_REG_EAX)
    scroll_grid2 = bytes(m_sc2.mem_read(GRID, 4096 * 2))

    # 3. PrcCipher.TransformSubtractive (0x00763958) + SavePermutationCipher (0x00763400, 0x007637F0, 0x007638A4)
    CIPHER = 0x400DA000
    DATA = 0x400DA200
    ENC = 0x400DA600
    DEC = 0x400DAA00

    plain = bytes((i * 37 + 19) & 0xFF for i in range(520))
    m_ciph, _ = execute(
        read, PIECES, 0x0084C390, 0, [0x13572468],
        registers={"ecx": CIPHER},
        memory=[(CIPHER, bytes(57 * 4))],
    )
    m_ciph.mem_write(DATA, plain[:64])
    m_ciph.mem_write(STACK - 0x40, struct.pack("<III", 0xFFFFFFFF, DATA, 64))
    m_ciph.reg_write(UC_X86_REG_ECX, CIPHER)
    m_ciph.reg_write(UC_X86_REG_ESP, STACK - 0x40)
    m_ciph.emu_start(0x00763958, 0xFFFFFFFF)
    sub_cipher_out = bytes(m_ciph.mem_read(DATA, 64))

    m_sbox, _ = execute(
        read, PIECES, 0x0084C390, 0, [0x9ABCDEF0],
        registers={"ecx": CIPHER},
        memory=[(CIPHER, bytes(57 * 4)), (0x00A9ADC0, bytes(256)), (0x00A9AEC0, bytes(256))],
    )
    m_sbox.mem_write(STACK - 0x40, struct.pack("<I", 0xFFFFFFFF))
    m_sbox.reg_write(UC_X86_REG_ECX, CIPHER)
    m_sbox.reg_write(UC_X86_REG_ESP, STACK - 0x40)
    m_sbox.emu_start(0x00763400, 0xFFFFFFFF)
    fwd_box = bytes(m_sbox.mem_read(0x00A9ADC0, 256))
    inv_box = bytes(m_sbox.mem_read(0x00A9AEC0, 256))

    _, _, cap_enc = run(
        read, 0x007637F0, 0, [DATA, ENC, 520],
        memory=[(0x00AE7F00, struct.pack("<I", 1)), (0x00A9ADC0, fwd_box), (DATA, plain), (ENC, bytes(520))],
        capture=[(ENC, 520)],
    )
    enc_bytes = bytes(cap_enc[ENC])
    _, _, cap_dec = run(
        read, 0x007638A4, 0, [ENC, DEC, 520],
        memory=[(0x00AE7F00, struct.pack("<I", 1)), (0x00A9AEC0, inv_box), (ENC, enc_bytes), (DEC, bytes(520))],
        capture=[(DEC, 520)],
    )

    write("0077FFFC.json", [{
        "segHitFound": seg_hit != 0,
        "segHitMask": struct.unpack("<I", cap_seg_hit[0x00A9BC84])[0],
        "segHitSlotHex": cap_seg_hit[HIT_RES].hex(),
        "segMissFound": seg_miss != 0,
        "wallHitFound": wall_hit != 0,
        "wallHitMask": struct.unpack("<I", cap_wall_hit[0x00A9BC84])[0],
        "wallHitSlotHex": cap_wall_hit[HIT_RES].hex(),
        "wallMissFound": wall_miss != 0,
        "scrollRet1": scroll_ret1,
        "scrollGrid1Hex": scroll_grid1.hex(),
        "scrollRet2": scroll_ret2,
        "scrollGrid2Hex": scroll_grid2.hex(),
        "subCipherHex": sub_cipher_out.hex(),
        "fwdBoxHex": fwd_box.hex(),
        "invBoxHex": inv_box.hex(),
        "permPlainHex": plain.hex(),
        "permEncHex": enc_bytes.hex(),
        "permDecHex": cap_dec[DEC].hex(),
    }])


def gameplay_batch39_vectors(read):
    """Generate golden vectors for Batch 39 (00794388, 0067CE7C..0067E000, 007A59D4, 006239EC)."""
    # 1. StageLightTable.RegisterPrimaryLight (0x00794388)
    SRC_LIGHT = 0x400E0000
    src_l = bytearray(260)
    struct.pack_into("<3f4I", src_l, 228, -0.5, 0.75, 0.25, 0x11223344, 0x22334455, 0x33445566, 0x44556677)
    _, _, cap_l1 = run(
        read, 0x00794388, 0, [0x1234, SRC_LIGHT],
        registers={"fpcw": 0x027F},
        memory=[(SRC_LIGHT, bytes(src_l)), (0x00A9CEE0, bytes(32 * 44)), (0x00A9D4E0, struct.pack("<i", 3))],
        capture=[(0x00A9CEE0 + 3 * 44, 44), (0x00A9D4E0, 4)],
    )
    _, _, cap_l2 = run(
        read, 0x00794388, 0, [0x9999, SRC_LIGHT],
        registers={"fpcw": 0x027F},
        memory=[(SRC_LIGHT, bytes(src_l)), (0x00A9CEE0, bytes(32 * 44)), (0x00A9D4E0, struct.pack("<i", 32))],
        capture=[(0x00A9D4E0, 4)],
    )

    # 2. TargetMarkerRegistry (0x0067CE7C, 0x0067D134, 0x0067D3EC, 0x0067D488, 0x0067D524, 0x0067E000)
    rules_hex = [read(0x009CB4E0 + i * 44, 44).hex() for i in range(6)]
    tm_mem = [
        (0x00A900A0, b"\xAA" * (32 * 12)),
        (0x00A90220, b"\xBB" * (32 * 12)),
        (0x00A903AC, bytes(16)),
    ]
    m_tm, _ = execute(read, PIECES, 0x0067D134, 0, [], memory=tm_mem)
    esp = STACK - 0x40
    for fn, args in [
        (0x0067CE7C, []),
        (0x0067D524, [101, 2, 0]),
        (0x0067D524, [101, 1, 0]),
        (0x0067D524, [101, 1, 1]),
        (0x0067D3EC, [202, 4, 0]),
        (0x0067D488, [202, 0, 999, 0]),
        (0x0067D488, [203, 0, 999, 0]),
    ]:
        m_tm.mem_write(esp, struct.pack("<I", 0xFFFFFFFF))
        for idx, val in enumerate(args):
            m_tm.mem_write(esp + 4 + 4 * idx, struct.pack("<I", val & 0xFFFFFFFF))
        m_tm.reg_write(UC_X86_REG_ESP, esp)
        m_tm.emu_start(fn, 0xFFFFFFFF)

    pri_count = struct.unpack("<i", m_tm.mem_read(0x00A903B0, 4))[0]
    pri_last = struct.unpack("<I", m_tm.mem_read(0x00A903AC, 4))[0]
    pri_slots_hex = bytes(m_tm.mem_read(0x00A900A0, 32 * 12)).hex()
    sec_count = struct.unpack("<i", m_tm.mem_read(0x00A903B8, 4))[0]
    sec_last = struct.unpack("<I", m_tm.mem_read(0x00A903B4, 4))[0]
    sec_slots_hex = bytes(m_tm.mem_read(0x00A90220, 32 * 12)).hex()

    # 3. LzssCodec (0x007A59D4)
    # Encoded items:
    # - 4 literals: 'A','B','C','D' (flags bits 0..3 = 1) -> ring[4078..4081]
    # - 1 match at ring 4078 (0xFEE: b0=0xEE, b1=0xF7 -> offset=0xFEE, len=(7+3)=10; self-overlapping RLE!) (bit 4 = 0)
    # - 2 literals: 'X','Y' (bits 5..6 = 1)
    # - 1 match at ring 4078 len 5 (b0=0xEE, b1=0xF2 -> offset=0xFEE, len=5) (bit 7 = 0)
    # flags = 0b01101111 = 0x6F, total uncompressed = 4 + 10 + 2 + 5 = 21 bytes, payload = 1 + 4 + 2 + 2 + 2 = 11 bytes.
    payload = bytes([0x6F, ord("A"), ord("B"), ord("C"), ord("D"), 0xEE, 0xF7, ord("X"), ord("Y"), 0xEE, 0xF2])
    pkt = struct.pack("<II", 21, len(payload)) + payload
    LZ_STATE = 0x400E2000
    LZ_PKT = 0x400EA000
    LZ_OUT = 0x400EB000
    ret_lz, _, cap_lz = run(
        read, 0x007A59D4, 0, [LZ_PKT, len(pkt), LZ_OUT],
        registers={"ecx": LZ_STATE},
        memory=[(LZ_STATE, bytes(0x7230)), (LZ_PKT, pkt), (LZ_OUT, bytes(64))],
        capture=[(LZ_OUT, 21)],
    )

    # 4. AmbientTurnController (0x006239EC)
    OBJ = 0x400EC000
    def run_turn(state, cycles, accum, step_delta, rand_val):
        buf = bytearray(0x110)
        struct.pack_into("<hhi", buf, 256, state, cycles, accum)
        rand_patch = bytes.fromhex("B8") + struct.pack("<I", rand_val) + bytes.fromhex("C3")
        r, _, c = run(
            read, 0x006239EC, 0, [],
            registers={"ecx": OBJ, "fpcw": 0x027F},
            memory=[(0x008587A5, rand_patch), (0x00A8ECD4, struct.pack("<i", step_delta)), (OBJ, bytes(buf))],
            capture=[(OBJ, 264)],
        )
        ns, nc, na = struct.unpack_from("<hhi", c[OBJ], 256)
        return {"ret": r, "state": ns, "cycles": nc, "accum": na}

    turn_cases = [
        run_turn(0, 0, 0, 5000, 0x0800),
        run_turn(0, 0, 0, 5000, 0x1800),
        run_turn(0, 0, 0, 5000, 0x2800),
        run_turn(0, 0, 0, 5000, 0x3800),
        run_turn(0, 0, 0, 5000, 0x5000),
        run_turn(1, 0, 2000, 5000, 0),
        run_turn(1, 2, 6000, 5000, 0),
        run_turn(1, 3, 6000, 5000, 0),
        run_turn(2, 1, -6000, 5000, 0),
        run_turn(2, 3, -6000, 5000, 0),
        run_turn(3, 0, 62000, 5000, 0),
        run_turn(4, 0, -62000, 5000, 0),
        run_turn(5, 4, 9102, 5000, 0),
    ]

    write("00794388.json", [{
        "lightPriCount1": struct.unpack("<i", cap_l1[0x00A9D4E0])[0],
        "lightEntryHex1": cap_l1[0x00A9CEE0 + 3 * 44].hex(),
        "lightPriCount2": struct.unpack("<i", cap_l2[0x00A9D4E0])[0],
        "rulesHex": rules_hex,
        "priCount": pri_count,
        "priLast": pri_last,
        "priSlotsHex": pri_slots_hex,
        "secCount": sec_count,
        "secLast": sec_last,
        "secSlotsHex": sec_slots_hex,
        "lzssPacketHex": pkt.hex(),
        "lzssRet": ret_lz,
        "lzssOutHex": cap_lz[LZ_OUT].hex(),
        "turnCases": turn_cases,
    }])


def photon_blast_vectors(read):
    """Generate golden vectors for Batch 40 (0050B7A4, 0050AC1C, 00508F14, 0067EF10, 0067FA2C, 0067EE70)."""
    HEAP = 0x40100000
    SENTINEL = 0x40100040
    BLOCK0 = 0x40110000
    OWNER_DEF = 0x40101000
    OWNER_ALT = 0x40101100
    TBL_STD = 0x40101200
    TBL_EXT = 0x40101400
    ENT0 = 0x40102000
    ENT1 = 0x40103000
    EVTBL = 0x40104000
    STUB_TRIGGER = 0x40104100
    TRIG_LOG = 0x40104200
    TRIG_CTR = 0x40104380
    SND_LOG = 0x40104400
    SND_CTR = 0x401044C0
    CTRL = 0x40104500
    ARMOR = 0x40105000
    PTR796 = 0x40105500
    VEC56 = 0x40105520
    FS_BASE = 0x40106000
    FAKE_BASE = 0x40112000
    RECORD_STEP = 216
    RECORD_SIZE = 208
    MAX_RECORDS = 40

    def mov_eax_addr(addr):
        return b"\xA1" + struct.pack("<I", addr)

    def inc_addr(addr):
        return b"\xFF\x05" + struct.pack("<I", addr)

    stub_trigger = (
        b"\x51"
        + mov_eax_addr(TRIG_CTR)
        + b"\x6B\xC0\x0C"
        + b"\x05" + struct.pack("<I", TRIG_LOG)
        + b"\x59"
        + b"\x89\x08"
        + b"\x8B\x4C\x24\x08"
        + b"\x89\x48\x04"
        + b"\x8B\x4C\x24\x0C"
        + b"\x89\x48\x08"
        + inc_addr(TRIG_CTR)
        + b"\xC2\x18\x00"
    )
    stub_sound = (
        mov_eax_addr(SND_CTR)
        + b"\x8B\x54\x24\x04"
        + b"\xC1\xE0\x03"
        + b"\x05" + struct.pack("<I", SND_LOG)
        + b"\x89\x10"
        + b"\x8B\x54\x24\x08"
        + b"\x89\x50\x04"
        + inc_addr(SND_CTR)
        + b"\xC3"
    )
    patch_alt = b"\xB8\x2A\x00\x00\x00\xC3"

    vtbl = bytearray(0x70)
    struct.pack_into("<I", vtbl, 0x60, STUB_TRIGGER)

    def entity_blob(base, entity_id, flags, stats):
        buf = bytearray(0xE00 if stats else 0x310)
        struct.pack_into("<I", buf, 0x00, EVTBL)
        struct.pack_into("<H", buf, 0x1C, entity_id)
        struct.pack_into("<I", buf, 0x30, flags)
        struct.pack_into("<3I", buf, 0x38, 0x11111111, 0x22222222, 0x33333333)
        struct.pack_into("<3I", buf, 0xC0, 0x44444444, 0x55555555, 0x66666666)
        struct.pack_into("<3I", buf, 0x300, 0x77777777, 0x88888888, 0x99999999)
        if stats:
            struct.pack_into("<h", buf, 0x2CC, 100)
            struct.pack_into("<h", buf, 0x2D0, 200)
            struct.pack_into("<h", buf, 0x2D4, 300)
            struct.pack_into("<I", buf, 0x31C, PTR796)
            struct.pack_into("<I", buf, 0xDF8, 0)
            struct.pack_into("<I", buf, 0xDFC, ARMOR)
        return (base, bytes(buf))

    def heap_state():
        return [
            (HEAP, struct.pack("<III", SENTINEL, 0, 8)),
            (SENTINEL, struct.pack("<II", BLOCK0, 0)),
            (BLOCK0, struct.pack("<II", 0, 0x8000)),
        ]

    def base_mem(target_type, entity_id=0x1010, ent0_flags=0, ent0_stats=True, armor444=40,
                 display_id=0x1010, primary_count=1, secondary_count=0, sprite_count=600):
        ent0 = entity_blob(ENT0, 0x1010, ent0_flags, ent0_stats)
        armor = bytearray(0x460)
        struct.pack_into("<hh", armor, 0x1BC, armor444, 8)
        cleared = bytearray(32 * 12)
        for slot_index in range(32):
            struct.pack_into("<Ifi", cleared, slot_index * 12, 0xFFFF, 0.0, -1)
        primary = bytearray(cleared)
        if primary_count:
            struct.pack_into("<Ifi", primary, 0, entity_id, 1.5, target_type or 0)
        secondary = bytearray(cleared)
        if secondary_count:
            struct.pack_into("<Ifi", secondary, 0, entity_id, 1.5, target_type or 0)
        return [
            (EVTBL, bytes(vtbl)),
            (STUB_TRIGGER, stub_trigger),
            (0x00814298, stub_sound),
            ent0,
            entity_blob(ENT1, 0x1011, 0, False),
            (ARMOR, bytes(armor)),
            (PTR796, struct.pack("<h", 50)),
            (VEC56, struct.pack("<3I", 0xAAAA0001, 0xAAAA0002, 0xAAAA0003)),
            (0x00A94254, struct.pack("<12I", ENT0, ENT1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)),
            (0x00A900A0, bytes(primary)),
            (0x00A90220, bytes(secondary)),
            (0x00A903B0, struct.pack("<i", primary_count)),
            (0x00A903B8, struct.pack("<i", secondary_count)),
            (0x00A904A0, struct.pack("<4i", 0x7B7B7B7B, 0x7B7B7B7B, 0x7B7B7B7B, 0x7B7B7B7B)),
            (0x00A9C4F4, struct.pack("<I", display_id)),
            (0x00AAD720, struct.pack("<8I", ENT0, ENT1, 0, 0, 0, 0, 0, 0)),
            (0x00AAE16C, struct.pack("<i", 2)),
            (0x00A72CD0, struct.pack("<I", TBL_STD)),
            (0x00A72CCC, struct.pack("<I", TBL_EXT)),
            (0x00ACA344, struct.pack("<I", OWNER_DEF)),
            (0x00ACA328, struct.pack("<I", OWNER_ALT)),
            (0x00AAB404, struct.pack("<I", HEAP)),
            (0x009BB1C8, struct.pack("<i", sprite_count)),
            (TRIG_CTR, struct.pack("<I", 0)),
            (SND_CTR, struct.pack("<I", 0)),
            (FS_BASE, struct.pack("<II", 0, 0)),
        ] + heap_state() + [
            (OWNER_DEF, bytes(64)),
            (OWNER_ALT, bytes(64)),
            (TBL_STD, bytes(32)),
            (TBL_EXT, bytes(32)),
            (CTRL, bytes(0x200)),
        ]

    walker_capture = [
        (TRIG_LOG, 32 * 12),
        (TRIG_CTR, 4),
        (SND_LOG, 16 * 8),
        (SND_CTR, 4),
        (BLOCK0 + 8, MAX_RECORDS * RECORD_STEP),
        (SENTINEL, 4),
        (OWNER_DEF + 24, 4),
        (0x00A904A0, 16),
    ]

    def emit_records(captured):
        allocated = (struct.unpack("<I", captured[SENTINEL])[0] - BLOCK0) // RECORD_STEP
        records = []
        raw = captured[BLOCK0 + 8]
        for k in range(allocated):
            base = k * RECORD_STEP
            rec = bytearray(raw[base:base + RECORD_SIZE])
            struct.pack_into("<II", rec, 0x0C, 0, 0)
            records.append(bytes(rec).hex())
        return records

    def emit_triggers(captured):
        calls = struct.unpack("<I", captured[TRIG_CTR])[0]
        raw = captured[TRIG_LOG]
        return [
            {"entityPtr": entity, "kind": kind, "scaledBits": bits}
            for entity, kind, bits in (struct.unpack_from("<IIf", raw, k * 12) for k in range(calls))
        ]

    def emit_sounds(captured):
        calls = struct.unpack("<I", captured[SND_CTR])[0]
        raw = captured[SND_LOG]
        return [struct.unpack_from("<i", raw, k * 8)[0] for k in range(calls)]

    def emit_sound_pointers(captured):
        calls = struct.unpack("<I", captured[SND_CTR])[0]
        raw = captured[SND_LOG]
        return [struct.unpack_from("<i", raw, k * 8 + 4)[0] for k in range(calls)]

    def run_walker(entry, controller_fields, extra, target_type, entity_id=0x1010):
        mem = base_mem(target_type, entity_id=entity_id, **extra)
        buf = bytearray(0x200)
        for offset, fmt, *value in controller_fields:
            struct.pack_into(fmt, buf, offset, *value)
        mem.append((CTRL, bytes(buf)))
        _, _, captured = run(
            read, entry, 0, [],
            registers={"ecx": CTRL, "fpcw": 0x027F},
            memory=mem,
            capture=walker_capture,
            fs_base=FS_BASE,
        )
        return {
            "triggers": emit_triggers(captured),
            "sounds": emit_sounds(captured),
            "soundPointers": emit_sound_pointers(captured),
            "recordHexes": emit_records(captured),
            "scratch": list(struct.unpack("<4i", captured[0x00A904A0])),
            "ownerHead": struct.unpack("<I", captured[OWNER_DEF + 24])[0],
        }

    def walker_vector(name, target_type, entity_id=0x1010, controller_overrides=(), **extra):
        fields = [(0x28, "<i", 3), (0x40, "<i", 5), (0x38, "<I", ENT0), (0x80, "<4i", 0, 1, 2, 3)]
        fields.extend(controller_overrides)
        payload = run_walker(0x0067EF10, fields, extra, target_type, entity_id)
        payload.update({"name": name, "targetType": target_type, "entityId": entity_id})
        return payload

    write("0067EF10.json", [
        walker_vector("count0", 0, primary_count=0),
        walker_vector("type0", 0),
        walker_vector("type1", 1),
        walker_vector("type2", 2),
        walker_vector("type3", 3),
        walker_vector("type4Match", 4),
        walker_vector("type4Miss", 4, display_id=0x2A2A),
        walker_vector("type5Flagged", 5, ent0_flags=0x800),
        walker_vector("type5Unflagged", 5),
        walker_vector("type5Cap", 5, armor444=400),
        walker_vector("noStats", 0, controller_overrides=[(0x38, "<I", 0)]),
        walker_vector("armorNull", 0, ent0_stats=False),
        walker_vector("typeDefault", 6),
        walker_vector("entityMiss", 0, entity_id=0x1030),
    ])

    secondary_vectors = []
    for name, target_type, extra in [
        ("count0", 0, {"secondary_count": 0, "primary_count": 0}),
        ("type0", 0, {"secondary_count": 1, "primary_count": 0}),
        ("type4Match", 4, {"secondary_count": 1, "primary_count": 0}),
        ("type5Flagged", 5, {"secondary_count": 1, "primary_count": 0, "ent0_flags": 0x800}),
    ]:
        fields = [(0x28, "<i", 3), (0x40, "<i", 5), (0x38, "<I", ENT0), (0x80, "<4i", 0, 1, 2, 3)]
        payload = run_walker(0x0067FA2C, fields, extra, target_type)
        payload.update({"name": name, "targetType": target_type})
        secondary_vectors.append(payload)
    write("0067FA2C.json", secondary_vectors)

    # 0x0067EE70: trigger update.
    update_capture = [
        (CTRL + 0x08, 2),
        (CTRL + 0x1C, 4),
        (CTRL + 0x20, 4),
        (CTRL + 0x24, 4),
        (CTRL + 0x38, 4),
        (CTRL + 0x44, 8),
        (0x00A903AC, 4),
        (0x00A903B0, 4),
        (0x00A900A0, 32 * 12),
    ] + walker_capture
    update_vectors = []
    for name, fields in [
        ("early", [(0x3C, "<H", 0), (0x44, "<i", 2), (0x48, "<i", 5), (0x38, "<I", ENT0)]),
        ("full", [(0x3C, "<H", 0), (0x44, "<i", 5), (0x48, "<i", 5), (0x08, "<H", 0x8000), (0x38, "<I", ENT0),
                  (0x50, "<3i", 4, 5, 0), (0x60, "<4i", 0, 1, 3, 7), (0x28, "<i", 3), (0x40, "<i", 5),
                  (0x80, "<4i", 0, 1, 2, 3)]),
        ("gate", [(0x3C, "<H", 0), (0x44, "<i", 2), (0x48, "<i", 5), (0x4C, "<i", 1), (0x38, "<I", ENT0),
                  (0x28, "<i", 0), (0x20, "<i", 0), (0x24, "<i", 0)]),
    ]:
        mem = base_mem(0)
        buf = bytearray(0x200)
        for offset, fmt, *value in fields:
            struct.pack_into(fmt, buf, offset, *value)
        mem.append((CTRL, bytes(buf)))
        ret, _, captured = run(
            read, 0x0067EE70, 0, [],
            registers={"ecx": CTRL, "fpcw": 0x027F},
            memory=mem,
            capture=update_capture,
            fs_base=FS_BASE,
        )
        update_vectors.append({
            "name": name,
            "ret": None if name == "gate" else ret,
            "flagsWord": struct.unpack("<H", captured[CTRL + 0x08])[0],
            "playerEntityPtr": struct.unpack("<I", captured[CTRL + 0x38])[0],
            "counter": struct.unpack("<i", captured[CTRL + 0x44][:4])[0],
            "stepCounter": struct.unpack("<i", captured[CTRL + 0x20])[0],
            "blastState": struct.unpack("<i", captured[CTRL + 0x24])[0],
            "stepLimit": struct.unpack("<i", buf[0x28:0x2C])[0],
            "primaryCount": struct.unpack("<i", captured[0x00A903B0])[0],
            "lastPrimary": struct.unpack("<I", captured[0x00A903AC])[0],
            "primarySlotsHex": bytes(captured[0x00A900A0]).hex(),
            "triggers": emit_triggers(captured),
            "sounds": emit_sounds(captured),
            "recordHexes": emit_records(captured),
            "scratch": list(struct.unpack("<4i", captured[0x00A904A0])),
        })
    write("0067EE70.json", update_vectors)

    # 0x0050B7A4 / 0x0050AC1C / 0x00508F14.
    spawn_capture = [(BLOCK0 + 8, 2 * RECORD_STEP), (SENTINEL, 4), (OWNER_DEF + 24, 4), (OWNER_ALT + 24, 4)]

    def emit_spawn(captured):
        allocated = (struct.unpack("<I", captured[SENTINEL])[0] - BLOCK0) // RECORD_STEP
        record_hex = None
        if allocated > 0:
            rec = bytearray(captured[BLOCK0 + 8][:RECORD_SIZE])
            struct.pack_into("<II", rec, 0x0C, 0, 0)
            record_hex = bytes(rec).hex()
        return {
            "record": record_hex,
            "ownerHead": struct.unpack("<I", captured[OWNER_DEF + 24])[0],
            "altOwnerHead": struct.unpack("<I", captured[OWNER_ALT + 24])[0],
            "heapHead": struct.unpack("<I", captured[SENTINEL])[0],
        }

    spawn_vectors = []
    for name, sprite_id, flags, empty_heap in [
        ("standard", 0, 0x0000, False),
        ("standardAlt", 0, 0x8000, False),
        ("ownerAlt", 0, 0x8400, False),
        ("extended", 1, 0x0000, False),
        ("overflow", 65, 0x0000, False),
        ("emptyHeap", 0, 0x0000, True),
    ]:
        sprite_count = 600
        if name in ("extended", "overflow", "emptyHeap"):
            sprite_count = 1
        mem = base_mem(0, primary_count=0, sprite_count=sprite_count)
        if empty_heap:
            mem = [m for m in mem if m[0] != SENTINEL]
            mem.append((SENTINEL, struct.pack("<II", 0, 0)))
        _, _, captured = run(
            read, 0x0050B7A4, 0,
            [VEC56, sprite_id, flags],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=spawn_capture,
            fs_base=FS_BASE,
        )
        spawn_vectors.append({"name": name, "spriteId": sprite_id, "flags": flags, **emit_spawn(captured)})
    write("0050B7A4.json", spawn_vectors)

    viewport_vectors = []
    for name, sprite_id, flags in [("standard", 0, 0x8000), ("extended", 1, 0x0000)]:
        _, _, captured = run(
            read, 0x0050AC1C, 0,
            [VEC56, sprite_id, 7, 15, flags],
            registers={"fpcw": 0x027F},
            memory=base_mem(0, primary_count=0, sprite_count=1),
            capture=spawn_capture,
            fs_base=FS_BASE,
        )
        viewport_vectors.append({"name": name, "spriteId": sprite_id, "flags": flags, **emit_spawn(captured)})
    write("0050AC1C.json", viewport_vectors)

    tag_vectors = []
    TAGBUF = 0x40105800
    for name, tag in [("set", 0x123), ("empty", 0xFFFF)]:
        _, _, captured = run(
            read, 0x00508F14, 0,
            [tag],
            registers={"ecx": TAGBUF, "fpcw": 0x027F},
            memory=[(TAGBUF, bytes(48) + struct.pack("<H", 0xABCD) + bytes(2))],
            capture=[(TAGBUF, 52)],
        )
        tag_vectors.append({"name": name, "tag": tag, "buffer": captured[TAGBUF].hex()})
    write("00508F14.json", tag_vectors)

    # 0x0067F5B4: auto blast state machine. Initializer entries are patched with
    # mov eax,<fake>; ret 4 stubs so the sequencer logic runs for real while the
    # per-type initializers stay out of scope.
    TASK0 = 0x40113000
    INIT_ENTRY = {0: 0x00680BA0, 1: 0x006802C0, 2: 0x006814DC, 3: 0x0068416C, 4: 0x00682594, 5: 0x00683858}
    auto_capture = [
        (CTRL + 0x08, 2),
        (CTRL + 0x1C, 4),
        (CTRL + 0x20, 4),
        (CTRL + 0x24, 4),
        (CTRL + 0x2C, 16),
        (TASK0 + 8, 2),
        (0x00A90220, 32 * 12),
        (0x00A903B4, 8),
    ] + [(FAKE_BASE + t * 0x100 + 8, 2) for t in INIT_ENTRY] + walker_capture

    def run_auto(name, fields, patches=(), extra_mem=()):
        mem = base_mem(0)
        buf = bytearray(0x200)
        for offset, fmt, *value in fields:
            struct.pack_into(fmt, buf, offset, *value)
        mem.append((CTRL, bytes(buf)))
        mem.append((TASK0, bytes(0x20)))
        for entry, fake in patches:
            mem.append((entry, b"\xB8" + struct.pack("<I", fake) + b"\xC2\x04\x00"))
        for target, data in extra_mem:
            mem.append((target, data))
        _, _, captured = run(
            read, 0x0067F5B4, 0, [],
            registers={"ecx": CTRL, "fpcw": 0x027F},
            memory=mem,
            capture=auto_capture,
            fs_base=FS_BASE,
        )
        spawn_type = -1
        for offset, fmt, *value in fields:
            if offset == 0x50:
                spawn_type = value[struct.unpack("<i", buf[0x20:0x24])[0]]
        step = struct.unpack("<i", buf[0x20:0x24])[0]
        limit = struct.unpack("<i", buf[0x28:0x2C])[0]
        scale = struct.unpack("<i", buf[0x70 + 4 * step:0x74 + 4 * step])[0] if 0 <= step < 4 else 0
        last_secondary_seed = next((struct.unpack("<I", data)[0] for target, data in extra_mem if target == 0x00A903B4), 0)
        expects_spawn = name not in ("state1", "state2", "stepLimit", "gateBlock", "unknownType")
        return {
            "expectsSpawn": expects_spawn,
            "stateSeed": struct.unpack("<i", buf[0x24:0x28])[0],
            "stepSeed": step,
            "stepLimit": limit,
            "blastType": spawn_type,
            "lastSecondarySeed": last_secondary_seed,
            "requestIsFirst": step == 0,
            "requestHasMore": step != limit - 1,
            "requestScale": scale,
            "spawnedFlags": 0x14,
            "flagsSeed": struct.unpack("<H", buf[0x08:0x0A])[0],
            "positionSeedHex": bytes(buf[0x2C:0x3C]).hex(),
            "name": name,
            "blastObjectPtr": struct.unpack("<I", captured[CTRL + 0x1C])[0],
            "stepCounter": struct.unpack("<i", captured[CTRL + 0x20])[0],
            "blastState": struct.unpack("<i", captured[CTRL + 0x24])[0],
            "flagsWord": struct.unpack("<H", captured[CTRL + 0x08])[0],
            "positionHex": bytes(captured[CTRL + 0x2C]).hex(),
            "taskFlags": struct.unpack("<H", captured[TASK0 + 8])[0],
            "fakeFlags": [struct.unpack("<H", captured[FAKE_BASE + t * 0x100 + 8])[0] for t in INIT_ENTRY],
            "lastSecondary": struct.unpack("<I", captured[0x00A903B4][:4])[0],
            "secondaryCount": struct.unpack("<i", captured[0x00A903B4][4:])[0],
            "secondarySlotsHex": bytes(captured[0x00A90220]).hex(),
            "triggers": emit_triggers(captured),
            "sounds": emit_sounds(captured),
            "soundPointers": emit_sound_pointers(captured),
            "recordHexes": emit_records(captured),
            "scratch": list(struct.unpack("<4i", captured[0x00A904A0])),
        }

    auto_vectors = []
    auto_vectors.append(run_auto("state1", [(0x24, "<i", 1), (0x1C, "<I", TASK0)], extra_mem=[(TASK0 + 8, struct.pack("<H", 0x15))]))
    auto_vectors.append(run_auto(
        "state2",
        [(0x24, "<i", 2), (0x2C, "<3f", 1.5, 2.5, 3.5), (0x08, "<H", 0x8000)],
        extra_mem=[(0x00A903B8, struct.pack("<i", 1)), (0x00A90220, struct.pack("<Ifi", 0x1010, 1.5, 0))]))
    auto_vectors.append(run_auto("stepLimit", [(0x20, "<i", 3), (0x28, "<i", 3)]))
    for blast_type in range(6):
        auto_vectors.append(run_auto(
            f"type{blast_type}",
            [(0x20, "<i", 0), (0x28, "<i", 5), (0x50, "<3i", blast_type, 0, 0), (0x60, "<4i", 0, 1, 3, 7)],
            patches=[(INIT_ENTRY[blast_type], FAKE_BASE + blast_type * 0x100)]))
    auto_vectors.append(run_auto(
        "posCopy",
        [(0x20, "<i", 2), (0x28, "<i", 5), (0x50, "<3i", 0, 0, 2), (0x1C, "<I", TASK0)],
        patches=[(0x006814DC, FAKE_BASE + 2 * 0x100)],
        extra_mem=[(0x00A903B4, struct.pack("<I", 0x1010)), (ENT0 + 0x38, struct.pack("<3f", 1.5, 2.5, 3.5)), (TASK0 + 8, struct.pack("<H", 1))]))
    auto_vectors.append(run_auto(
        "gatePass",
        [(0x20, "<i", 2), (0x28, "<i", 5), (0x50, "<3i", 0, 0, 0), (0x1C, "<I", TASK0)],
        patches=[(0x00680BA0, FAKE_BASE)],
        extra_mem=[(TASK0 + 8, struct.pack("<H", 1))]))
    auto_vectors.append(run_auto(
        "gateBlock",
        [(0x20, "<i", 2), (0x28, "<i", 5), (0x50, "<3i", 0, 0, 0), (0x1C, "<I", TASK0)]))
    auto_vectors.append(run_auto(
        "unknownType",
        [(0x20, "<i", 0), (0x28, "<i", 5), (0x50, "<3i", 7, 0, 0), (0x1C, "<I", TASK0)]))
    write("0067F5B4.json", auto_vectors)

    # Batch 42: shared blast-initializer state helpers. The global-list constructor
    # 0x007A9E5C is patched with a bare ret (its side effects are unobservable here).
    SUB = 0x40114000
    GLOBALS = 0x00A90520
    init_mem = [
        (0x00ACA348, struct.pack("<I", 0)),
        (0x007A9E5C, b"\xC2\x04\x00"),
        (SUB, b"\xCD" * 0x1A0),
        (GLOBALS, bytes(0x40)),
    ]
    _, _, captured = run(
        read, 0x006805C0, 0, [0],
        registers={"ecx": SUB, "fpcw": 0x027F},
        memory=init_mem,
        capture=[(SUB + 0x180, 16)],
    )
    clear_viewport = captured[SUB + 0x180].hex()
    _, _, captured2 = run(
        read, 0x00680ED0, 0, [0],
        registers={"ecx": SUB, "fpcw": 0x027F},
        memory=init_mem,
        capture=[(SUB + 0x184, 16)],
    )
    clear_secondary_viewport = captured2[SUB + 0x184].hex()
    _, _, captured = run(
        read, 0x0067C674, 0, [],
        registers={"ecx": SUB, "fpcw": 0x027F},
        memory=init_mem,
        capture=[(SUB, 0x180)],
    )
    init_state = captured[SUB].hex()
    scale_runs = []
    for entry, base in ((0x0068304C, 0x00A90520), (0x00683780, 0x00A90530), (0x006837A0, 0x00A90540)):
        _, _, cap_scale = run(
            read, entry, 0, [],
            registers={"fpcw": 0x027F},
            memory=[(GLOBALS, bytes(0x40))],
            capture=[(base, 12)],
        )
        scale_runs.append(list(struct.unpack("<3f", cap_scale[base])))
    _, _, cap_84c = run(
        read, 0x0068384C, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(GLOBALS, struct.pack("<I", 0x7A))],
        capture=[(0x00A90558, 4)],
    )
    write("0068304C.json", [{
        "scales": scale_runs,
        "viewportScale": struct.unpack("<i", cap_84c[0x00A90558])[0],
        "clearViewportHex": clear_viewport,
        "clearSecondaryViewportHex": clear_secondary_viewport,
        "initStateHex": init_state,
    }])

    # Batch 43: 0x0050A984 (CreateDefault), 0x0067CD64 (BlastBurstSpawner),
    # 0x007BA278, 0x0068327C, 0x00683398, 0x00684AB0 (BlastRenderTasks).
    default_vectors = []
    for name, sprite_id in [("standard", 0), ("extended", 1), ("overflow", 65)]:
        sc = 1 if name in ("extended", "overflow") else 600
        _, _, captured = run(
            read, 0x0050A984, 0,
            [VEC56, sprite_id, 13, 29],
            registers={"fpcw": 0x027F},
            memory=base_mem(0, primary_count=0, sprite_count=sc),
            capture=spawn_capture,
            fs_base=FS_BASE,
        )
        default_vectors.append({"name": name, "spriteId": sprite_id, **emit_spawn(captured)})

    burst_results = []
    MAT_STACK = 0x40115400
    for btype in (0, 2, 5):
        mem = base_mem(0, primary_count=0, sprite_count=600)
        # Seed entity 0x0101 in field entity slot 0 (0x00AAD720) + Count=1 (0x00AAE16C).
        ent = bytearray(0x100)
        struct.pack_into("<H", ent, 28, 0x0101)
        struct.pack_into("<3f", ent, 0x38, 12.5, -4.0, 25.25)
        struct.pack_into("<i", ent, 0x60, 16384)  # 90 deg yaw
        E_PTR = 0x40115000
        mem = [m for m in mem if m[0] not in (0x00AAD720, 0x00AAE16C)]
        mem += [
            (E_PTR, bytes(ent)),
            (0x00AAD720, struct.pack("<I", E_PTR)),
            (0x00AAE16C, struct.pack("<i", 1)),
            (0x00AF0328, struct.pack("<I", MAT_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (MAT_STACK, bytes(256)),
        ]
        _, _, cap_b = run(
            read, 0x0067CD64, 0, [btype, 0x0101],
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=[(BLOCK0 + 8, 4 * RECORD_STEP), (SENTINEL, 4)],
            fs_base=FS_BASE,
        )
        cnt = (struct.unpack("<I", cap_b[SENTINEL])[0] - BLOCK0) // RECORD_STEP
        recs = []
        for idx in range(cnt):
            rec = bytearray(cap_b[BLOCK0 + 8][idx * RECORD_STEP : idx * RECORD_STEP + RECORD_SIZE])
            struct.pack_into("<II", rec, 0x0C, 0, 0)
            recs.append(bytes(rec).hex())
        burst_results.append({"blastType": btype, "records": recs})

    TASK_BUF = 0x40116000
    ASSETS = 0x40117000
    ASSET_A = 0x40117800
    ASSET_B = 0x40117C00
    CNT_OBJ = 0x40117F00
    POS_VEC = 0x40118000

    a_blk = bytearray(0x100)
    struct.pack_into("<II", a_blk, 0x28, 0x55110028, 0x5511002C)
    struct.pack_into("<II", a_blk, 0x58, 0x66000058, 0x6600005C)
    struct.pack_into("<II", a_blk, 0x68, 0x77000068, 0x7700006C)
    struct.pack_into("<II", a_blk, 0x78, 0x66000078, 0x6600007C)
    struct.pack_into("<II", a_blk, 0x88, 0x77000088, 0x7700008C)
    b_blk = bytearray(0x40)
    struct.pack_into("<I", b_blk, 0x14, CNT_OBJ)
    assets_blk = bytearray(0x500)
    struct.pack_into("<II", assets_blk, 0x42C, ASSET_A, ASSET_B)

    task_mem = [
        (0x00A9049C, struct.pack("<I", ASSETS)),
        (ASSETS, bytes(assets_blk)),
        (ASSET_A, bytes(a_blk)),
        (ASSET_B, bytes(b_blk)),
        (CNT_OBJ, struct.pack("<Ii", 0, 9)),
        (POS_VEC, struct.pack("<3f", 3.5, -7.25, 19.0)),
        (0x008193CC, b"\xC2\x04\x00"),
    ]
    _, _, cap_tbase = run(
        read, 0x007BA278, 0, [0],
        registers={"ecx": TASK_BUF, "fpcw": 0x027F},
        memory=task_mem + [(TASK_BUF, b"\xCD" * 208)],
        capture=[(TASK_BUF, 132)],
    )
    _, _, cap_aura1 = run(
        read, 0x0068327C, 0, [0, 2, POS_VEC, 120],
        registers={"ecx": TASK_BUF, "fpcw": 0x027F},
        memory=task_mem + [(TASK_BUF, b"\xCD" * 208)],
        capture=[(TASK_BUF, 208)],
    )
    _, _, cap_aura2 = run(
        read, 0x00683398, 0, [0, 4, POS_VEC, 90, struct.unpack("<I", struct.pack("<f", 0.25))[0]],
        registers={"ecx": TASK_BUF, "fpcw": 0x027F},
        memory=task_mem + [(TASK_BUF, b"\xCD" * 208)],
        capture=[(TASK_BUF, 208)],
    )
    _, _, cap_ring1 = run(
        read, 0x00684AB0, 0, [0, POS_VEC],
        registers={"ecx": TASK_BUF, "fpcw": 0x027F},
        memory=task_mem + [(TASK_BUF, b"\xCD" * 0xA8 + struct.pack("<I", 1) + b"\xCD" * (208 - 0xAC))],
        capture=[(TASK_BUF, 208)],
    )
    _, _, cap_ring0 = run(
        read, 0x00684AB0, 0, [0, POS_VEC],
        registers={"ecx": TASK_BUF, "fpcw": 0x027F},
        memory=task_mem + [(TASK_BUF, b"\xCD" * 0xA8 + struct.pack("<I", 0) + b"\xCD" * (208 - 0xAC))],
        capture=[(TASK_BUF, 208)],
    )
    write("0068327C.json", [{
        "defaultSpawns": default_vectors,
        "bursts": burst_results,
        "taskBaseHex": cap_tbase[TASK_BUF].hex(),
        "auraDefaultHex": cap_aura1[TASK_BUF].hex(),
        "auraCustomHex": cap_aura2[TASK_BUF].hex(),
        "ringMode1Hex": cap_ring1[TASK_BUF].hex(),
        "ringMode0Hex": cap_ring0[TASK_BUF].hex(),
    }])

    # Batch 44: Remaining 8 EffectSpawn spawner variants (0x0050A0EC..0x0050BD5C).
    VEC78 = 0x40105540
    sec_vec = struct.pack("<3I", 0xBBBB0001, 0xBBBB0002, 0xBBBB0003)

    def emit_spawn_full(captured):
        allocated = (struct.unpack("<I", captured[SENTINEL])[0] - BLOCK0) // RECORD_STEP
        if allocated <= 0:
            return {"record": None, "selfOwned5C": False}
        rec = bytearray(captured[BLOCK0 + 8][:RECORD_SIZE])
        struct.pack_into("<II", rec, 0x0C, 0, 0)
        owner5c = struct.unpack_from("<I", rec, 0x5C)[0]
        is_self = owner5c == (BLOCK0 + 8)
        if is_self:
            struct.pack_into("<I", rec, 0x5C, OWNER_DEF)
        return {"record": bytes(rec).hex(), "selfOwned5C": is_self}

    batch44_cases = []
    variant_specs = [
        ("50A0EC_std_self", 0x0050A0EC, [VEC56, 0, 1], 600),
        ("50A0EC_ext_list", 0x0050A0EC, [VEC56, 1, 0], 1),
        ("50A3A0_std_self", 0x0050A3A0, [VEC56, VEC78, 0, 1], 600),
        ("50A3A0_ext_list", 0x0050A3A0, [VEC56, VEC78, 1, 0], 1),
        ("50A664_self", 0x0050A664, [VEC56, VEC78, 0, 1, 0x8400], 600),
        ("50A664_alt", 0x0050A664, [VEC56, VEC78, 1, 0, 0x8400], 1),
        ("50AF30_std", 0x0050AF30, [VEC56, VEC78, 0, 7, 19], 600),
        ("50AF30_ext", 0x0050AF30, [VEC56, VEC78, 1, 7, 19], 1),
        ("50B1DC_alt", 0x0050B1DC, [VEC56, VEC78, 0, 9, 21, 0x8400], 600),
        ("50B1DC_ext", 0x0050B1DC, [VEC56, VEC78, 1, 9, 21, 0x8000], 1),
        ("50B510_std", 0x0050B510, [VEC56, 0], 600),
        ("50B510_ext", 0x0050B510, [VEC56, 1], 1),
        ("50BAB4_std", 0x0050BAB4, [VEC56, VEC78, 0], 600),
        ("50BAB4_ext", 0x0050BAB4, [VEC56, VEC78, 1], 1),
        ("50BD5C_alt", 0x0050BD5C, [VEC56, VEC78, 0, 0x8400], 600),
        ("50BD5C_ext", 0x0050BD5C, [VEC56, VEC78, 1, 0x8000], 1),
    ]
    for name, fn, args, sc in variant_specs:
        mem = base_mem(0, primary_count=0, sprite_count=sc) + [(VEC78, sec_vec)]
        _, _, cap_v = run(
            read, fn, 0, args,
            registers={"fpcw": 0x027F},
            memory=mem,
            capture=spawn_capture,
            fs_base=FS_BASE,
        )
        batch44_cases.append({"name": name, **emit_spawn_full(cap_v)})
    write("0050A0EC.json", batch44_cases)

    # Batch 45: Angle.DirectionToAngles (0x007A8D98), EntityColliderSet (0x007B999C / 0x007B9A88),
    # and PhotonBlastEmitterSpawner (0x0067D660).
    DIR_VEC = 0x40118200
    OUT_AX = 0x40118220
    OUT_AZ = 0x40118224
    dir_cases = []
    for name, dx, dy, dz in [
        ("up", 0.0, 1.0, 0.0),
        ("forward", 0.0, 0.0, 1.0),
        ("diagonal", 0.75, -0.5, 0.25),
        ("neg_xy", -1.25, -2.5, 0.875),
        ("neg_z", 3.0, 4.0, -5.0),
        ("zero", 0.0, 0.0, 0.0),
    ]:
        _, _, cap_dir = run(
            read, 0x007A8D98, 0, [DIR_VEC, OUT_AX, OUT_AZ],
            registers={"fpcw": 0x027F},
            memory=[
                (DIR_VEC, struct.pack("<3f", dx, dy, dz)),
                (OUT_AX, bytes(4)),
                (OUT_AZ, bytes(4)),
            ],
            capture=[(OUT_AX, 4), (OUT_AZ, 4)],
        )
        dir_cases.append({
            "name": name,
            "x": dx,
            "y": dy,
            "z": dz,
            "angleX": struct.unpack("<i", cap_dir[OUT_AX])[0],
            "angleZ": struct.unpack("<i", cap_dir[OUT_AZ])[0],
        })

    BUMP_PTR = 0x40119000
    STUB_NEW = 0x40119010
    BUMP_BASE = 0x40119040
    stub_new_45 = (
        b"\xA1" + struct.pack("<I", BUMP_PTR)
        + b"\x8B\x4C\x24\x04\x83\xC1\x0F\x83\xE1\xF0\x01\xC1"
        + b"\x89\x0D" + struct.pack("<I", BUMP_PTR)
        + b"\xC3"
    )
    new_patch_mem = [
        (BUMP_PTR, struct.pack("<I", BUMP_BASE)),
        (STUB_NEW, stub_new_45),
        (BUMP_BASE, bytes(0x2000)),
        (0x008581C5, b"\xE9" + struct.pack("<i", STUB_NEW - (0x008581C5 + 5))),
        (0x00AF0328, struct.pack("<I", MAT_STACK)),
        (0x00AF0380, struct.pack("<II", 128, 0)),
        (MAT_STACK, bytes(256)),
    ]

    COLL_ENT = 0x4011B000
    COLL_TPL = 0x4011B200
    tpl_entries = [
        (1.0, 2.0, 3.0, 11, 22, 33, 44, -1.0, -2.0, -3.0, 55),
        (-2.5, 0.75, 4.25, 101, 102, 103, 104, 0.0, 0.0, 0.0, 105),
        (0.0, -6.0, 1.5, 201, 202, 203, 204, 9.0, 8.0, 7.0, 205),
    ]
    tpl_blob = bytearray(len(tpl_entries) * 44)
    for idx, row in enumerate(tpl_entries):
        struct.pack_into("<3f4I3fI", tpl_blob, idx * 44, *row)

    def make_coll_ent(pos, rot_y, handles_ptr=0, entries_ptr=0, count=0, flags=0):
        buf = bytearray(0xB0)
        struct.pack_into("<H", buf, 0x08, flags)
        struct.pack_into("<3f", buf, 0x38, *pos)
        struct.pack_into("<i", buf, 0x60, rot_y)
        struct.pack_into("<I", buf, 0x9C, handles_ptr)
        struct.pack_into("<I", buf, 0xA4, entries_ptr)
        struct.pack_into("<i", buf, 0xA8, count)
        return bytes(buf)

    # Case 1: InitializeAndUpdate (0x007B9A88)
    _, _, cap_c1 = run(
        read, 0x007B9A88, 0, [COLL_TPL, len(tpl_entries)],
        registers={"ecx": COLL_ENT, "fpcw": 0x027F},
        memory=new_patch_mem + [
            (COLL_ENT, make_coll_ent((12.5, -4.0, 25.25), 16384)),
            (COLL_TPL, bytes(tpl_blob)),
        ],
        capture=[(COLL_ENT, 0xB0), (BUMP_BASE, 0x100)],
    )
    c1_ent = cap_c1[COLL_ENT]
    c1_handles_ptr = struct.unpack_from("<I", c1_ent, 0x9C)[0]
    c1_entries_ptr = struct.unpack_from("<I", c1_ent, 0xA4)[0]
    c1_count = struct.unpack_from("<i", c1_ent, 0xA8)[0]
    c1_entries_off = c1_entries_ptr - BUMP_BASE
    c1_handles_off = c1_handles_ptr - BUMP_BASE
    c1_worlds = [
        list(struct.unpack_from("<3f", cap_c1[BUMP_BASE], c1_entries_off + idx * 44 + 0x1C))
        for idx in range(c1_count)
    ]
    c1_handles = list(struct.unpack_from(f"<{c1_count}I", cap_c1[BUMP_BASE], c1_handles_off))

    # Case 2: UpdateWorldCenters (0x007B999C) active + skipped when queued for destruction
    pre_entries_addr = 0x4011B400
    _, _, cap_c2 = run(
        read, 0x007B999C, 0, [COLL_ENT],
        registers={"fpcw": 0x027F},
        memory=new_patch_mem + [
            (COLL_ENT, make_coll_ent((-3.5, 9.25, 14.75), -12345, handles_ptr=0x4011B600, entries_ptr=pre_entries_addr, count=len(tpl_entries), flags=0)),
            (pre_entries_addr, bytes(tpl_blob)),
        ],
        capture=[(pre_entries_addr, len(tpl_blob))],
    )
    c2_worlds = [
        list(struct.unpack_from("<3f", cap_c2[pre_entries_addr], idx * 44 + 0x1C))
        for idx in range(len(tpl_entries))
    ]
    _, _, cap_c3 = run(
        read, 0x007B999C, 0, [COLL_ENT],
        registers={"fpcw": 0x027F},
        memory=new_patch_mem + [
            (COLL_ENT, make_coll_ent((-3.5, 9.25, 14.75), -12345, handles_ptr=0x4011B600, entries_ptr=pre_entries_addr, count=len(tpl_entries), flags=1)),
            (pre_entries_addr, bytes(tpl_blob)),
        ],
        capture=[(pre_entries_addr, len(tpl_blob))],
    )
    c3_worlds = [
        list(struct.unpack_from("<3f", cap_c3[pre_entries_addr], idx * 44 + 0x1C))
        for idx in range(len(tpl_entries))
    ]

    # Case 4: PhotonBlastEmitterSpawner (0x0067D660) for all blast types 0..6
    EMIT_ENT = 0x4011C000
    emitter_cases = []
    for btype in range(7):
        mem = base_mem(0, primary_count=0, sprite_count=600) + new_patch_mem
        ent_buf = bytearray(0x160)
        struct.pack_into("<3f", ent_buf, 0x38, 12.5, -4.0, 25.25)
        struct.pack_into("<i", ent_buf, 0x60, 12345)
        mem.append((EMIT_ENT, bytes(ent_buf)))
        _, _, cap_em = run(
            read, 0x0067D660, 0, [btype],
            registers={"ecx": EMIT_ENT, "fpcw": 0x027F},
            memory=mem,
            capture=[(EMIT_ENT, 0x160), (BUMP_BASE, 0x600), (BLOCK0 + 8, MAX_RECORDS * RECORD_STEP), (SENTINEL, 4)],
            fs_base=FS_BASE,
        )
        em_count = struct.unpack_from("<i", cap_em[EMIT_ENT], 0x100)[0]
        slots_ptr = struct.unpack_from("<I", cap_em[EMIT_ENT], 0x148)[0]
        slots_off = slots_ptr - BUMP_BASE
        slots = []
        raw_recs = cap_em[BLOCK0 + 8]
        for idx in range(em_count):
            rec_ptr, _, _, _, delay, ax, ay, az = struct.unpack_from("<IIIIiiii", cap_em[BUMP_BASE], slots_off + idx * 32)
            rec = bytearray(raw_recs[idx * RECORD_STEP : idx * RECORD_STEP + RECORD_SIZE])
            struct.pack_into("<II", rec, 0x0C, 0, 0)
            slots.append({
                "delayFrames": delay,
                "angleX": ax,
                "angleY": ay,
                "angleZ": az,
                "recordHex": bytes(rec).hex(),
            })
        emitter_cases.append({"blastType": btype, "count": em_count, "slots": slots})

    write("0067D660.json", [{
        "directions": dir_cases,
        "colliderInitCount": c1_count,
        "colliderInitHandles": c1_handles,
        "colliderInitWorlds": c1_worlds,
        "colliderUpdateWorlds": c2_worlds,
        "colliderSkippedWorlds": c3_worlds,
        "emitters": emitter_cases,
    }])

    # Batch 46: FieldEntityRegistry (0x007B51C4, 0x007BA834, 0x007B4F54),
    # PlayerMotionRig (0x007A99B4, 0x007AA4C8), FieldCameraCutsceneMode (0x004D6770, 0x004D67A0),
    # and PhotonBlastCutsceneTrigger (0x0067C75C).
    _, _, cap_hits = run(
        read, 0x007B51C4, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(0x00AAD6E0, struct.pack("<16I", *range(1, 17)))],
        capture=[(0x00AAD6E0, 64)],
    )
    cleared_hits = list(struct.unpack("<16I", cap_hits[0x00AAD6E0]))

    ID_ENT = 0x4011C200
    assign_cases = []
    for cname, init_id, flags, res_cnt, next_npc, next_enm, next_obj in [
        ("npc_auto", 0xFFFF, 0x10000000, 2, 42, 0x1000, 0x4000),
        ("enemy_normal", 0xFFFF, 0x20000000, 3, 0, 0x1050, 0x4000),
        ("enemy_wrap", 0xFFFF, 0x20000000, 2, 0, 0x3FFD, 0x4000),
        ("obj_wrap", 0xFFFF, 0x00000000, 0, 0, 0x1000, 0xFFFE),
        ("already_set", 0x2345, 0x10000000, 2, 10, 0x1000, 0x4000),
    ]:
        ebuf = bytearray(0x40)
        struct.pack_into("<H", ebuf, 0x1C, init_id)
        struct.pack_into("<I", ebuf, 0x30, flags)
        regs_id, _, cap_id = run(
            read, 0x007BA834, 0, [res_cnt],
            registers={"ecx": ID_ENT, "fpcw": 0x027F},
            memory=[
                (ID_ENT, bytes(ebuf)),
                (0x00AAE18C, struct.pack("<H", 0x1000)),
                (0x00AAE190, struct.pack("<H", 0x4000)),
                (0x00AAE194, struct.pack("<H", next_obj)),
                (0x00AAE198, struct.pack("<H", next_enm)),
                (0x00AAE19C, struct.pack("<H", next_npc)),
            ],
            capture=[
                (ID_ENT + 0x1C, 2),
                (0x00AAE194, 2),
                (0x00AAE198, 2),
                (0x00AAE19C, 2),
            ],
        )
        assign_cases.append({
            "name": cname,
            "returnId": regs_id & 0xFFFF,
            "entryId": struct.unpack("<H", cap_id[ID_ENT + 0x1C])[0],
            "nextObjectId": struct.unpack("<H", cap_id[0x00AAE194])[0],
            "nextEnemyId": struct.unpack("<H", cap_id[0x00AAE198])[0],
            "nextNpcId": struct.unpack("<H", cap_id[0x00AAE19C])[0],
        })

    reg_ebuf = bytearray(0x40)
    struct.pack_into("<H", reg_ebuf, 0x1C, 0xFFFF)
    struct.pack_into("<I", reg_ebuf, 0x30, 0)
    regs_reg, _, cap_reg = run(
        read, 0x007B4F54, 0, [],
        registers={"ecx": ID_ENT, "fpcw": 0x027F},
        memory=[
            (ID_ENT, bytes(reg_ebuf)),
            (0x00AAE160, struct.pack("<i", 0)),
            (0x00AAE164, struct.pack("<i", 0)),
            (0x00AAE168, struct.pack("<i", 0)),
            (0x00AAE16C, struct.pack("<i", 0)),
            (0x00AAD720, bytes(32)),
            (0x00AAE190, struct.pack("<H", 0x4000)),
            (0x00AAE194, struct.pack("<H", 0x4200)),
        ],
        capture=[
            (ID_ENT + 0x1C, 2),
            (0x00AAE16C, 4),
            (0x00AAE160, 4),
            (0x00AAD720, 4),
        ],
    )
    reg_auto_result = {
        "returnId": regs_reg & 0xFFFF,
        "entryId": struct.unpack("<H", cap_reg[ID_ENT + 0x1C])[0],
        "entityCount": struct.unpack("<i", cap_reg[0x00AAE16C])[0],
        "objectCount": struct.unpack("<i", cap_reg[0x00AAE160])[0],
        "slot0Matched": struct.unpack("<I", cap_reg[0x00AAD720])[0] == ID_ENT,
    }

    RIG = 0x4011C400
    MAPS = 0x4011C600
    BANK = 0x4011C700
    SLOT0 = 0x4011C800
    SLOT1 = 0x4011C840
    rig_maps = bytearray(4 * 16)
    struct.pack_into("<HxxifI", rig_maps, 2 * 16, 0x0321, 1, 2.75, 0x20000040)
    struct.pack_into("<HxxifI", rig_maps, 3 * 16, 0x0456, 0, -1.5, 0x00000010)
    rig_cases = []
    for entry_idx in (2, 3):
        s0 = bytearray(16)
        struct.pack_into("<IIhH", s0, 0, 0, 45, 0, 0x0002)
        s1 = bytearray(16)
        struct.pack_into("<IIhH", s1, 0, 0, 0x80000005, 0, 0x0005)
        rig_buf = bytearray(0x100)
        struct.pack_into("<I", rig_buf, 0xB0, 0x15)
        struct.pack_into("<I", rig_buf, 0xD8, MAPS)
        struct.pack_into("<I", rig_buf, 0xDC, BANK)
        regs_m, _, cap_m = run(
            read, 0x007AA4C8, 0, [entry_idx],
            registers={"ecx": RIG, "fpcw": 0x027F},
            memory=[
                (RIG, bytes(rig_buf)),
                (MAPS, bytes(rig_maps)),
                (BANK, struct.pack("<IIII", 0, SLOT0, 0, SLOT1)),
                (SLOT0, bytes(s0)),
                (SLOT1, bytes(s1)),
            ],
            capture=[(RIG, 0x100), (SLOT0, 16), (SLOT1, 16)],
        )
        mb = cap_m[RIG]
        rig_cases.append({
            "entryIndex": entry_idx,
            "returnFlags": regs_m,
            "poseWordB8": struct.unpack_from("<H", mb, 0xB8)[0],
            "poseWordBA": struct.unpack_from("<H", mb, 0xBA)[0],
            "poseWordBC": struct.unpack_from("<H", mb, 0xBC)[0],
            "poseTimerA": struct.unpack_from("<I", mb, 0xB0)[0],
            "poseTimerB": struct.unpack_from("<I", mb, 0xB4)[0],
            "blendScalar0": struct.unpack_from("<f", mb, 0xC0)[0],
            "blendScalar1": struct.unpack_from("<f", mb, 0xC4)[0],
            "blendScalar2": struct.unpack_from("<f", mb, 0xC8)[0],
            "blendAlpha": struct.unpack_from("<f", mb, 0xEC)[0],
            "blendSpeed": struct.unpack_from("<f", mb, 0xF0)[0],
            "activeHandleF4": struct.unpack_from("<H", mb, 0xF4)[0],
            "boundIsSlot1": struct.unpack_from("<I", mb, 0xF8)[0] == SLOT1,
            "e4MatchesBound": struct.unpack_from("<I", mb, 0xE4)[0] == struct.unpack_from("<I", mb, 0xF8)[0],
            "e8MatchesBound": struct.unpack_from("<I", mb, 0xE8)[0] == struct.unpack_from("<I", mb, 0xF8)[0],
            "slot0Flags": struct.unpack_from("<H", cap_m[SLOT0], 0x0A)[0],
            "slot1Flags": struct.unpack_from("<H", cap_m[SLOT1], 0x0A)[0],
        })

    CTRL_CAM = 0x4011CA00
    MODE5 = 0x4011CC00
    V5 = 0x4011CD80
    STUB_RET = 0x4011CDF0
    META0 = 0x4011CE00
    META14 = 0x4011CE40
    BANK0_HDR = 0x4011CF00
    BANK0_ARR = 0x4011CF40
    BANK1_HDR = 0x4011D000
    BANK1_ARR = 0x4011D040
    BLAST_ENT = 0x4011D100
    cam_trigger_cases = []
    for op_mode, cam_flags, clip_idx in [(0, 0x4, 7), (14, 0x0, 9)]:
        cam_obj = bytearray(0x200)
        struct.pack_into("<I", cam_obj, 0x19C, 0x3555)
        v5_buf = bytearray(0x40)
        struct.pack_into("<I", v5_buf, 0x14, STUB_RET)
        m5_buf = bytearray(0xC0)
        struct.pack_into("<I", m5_buf, 0, V5)
        modes_tbl = bytearray(13 * 4)
        struct.pack_into("<I", modes_tbl, 5 * 4, MODE5)
        meta_tbl = bytearray(16 * 8)
        struct.pack_into("<I", meta_tbl, 0, META0)
        struct.pack_into("<I", meta_tbl, 14 * 8, META14)
        b_ent = bytearray(0x110)
        struct.pack_into("<3f", b_ent, 0x38, 12.5, -4.0, 25.25)
        struct.pack_into("<i", b_ent, 0x60, 12345)
        _, _, cap_cam = run(
            read, 0x0067C75C, 0, [clip_idx],
            registers={"ecx": BLAST_ENT, "fpcw": 0x027F},
            memory=[
                (0x00AAFC9C, struct.pack("<i", op_mode)),
                (0x00A489FC, struct.pack("<I", cam_flags)),
                (0x00A489F4, struct.pack("<B", 2)),
                (0x00A48A54, struct.pack("<I", CTRL_CAM)),
                (CTRL_CAM, bytes(cam_obj)),
                (0x00A48A00, bytes(modes_tbl)),
                (MODE5, bytes(m5_buf)),
                (V5, bytes(v5_buf)),
                (STUB_RET, b"\xC3"),
                (0x009ACC20, bytes(meta_tbl)),
                (META0, bytes(32)),
                (META14, bytes(32)),
                (0x00A48AE0, struct.pack("<IIII", BANK0_HDR, 0, BANK1_HDR, 0)),
                (BANK0_HDR, struct.pack("<I", BANK0_ARR)),
                (BANK0_ARR, struct.pack("<16I", *[0x55000000 + k for k in range(16)])),
                (BANK1_HDR, struct.pack("<I", BANK1_ARR)),
                (BANK1_ARR, struct.pack("<16I", *[0x66000000 + k for k in range(16)])),
                (BLAST_ENT, bytes(b_ent)),
            ],
            capture=[
                (0x00A489F4, 1),
                (0x00A48B20, 4),
                (0x00A48B24, 4),
                (MODE5, 0xB0),
                (BLAST_ENT + 0xFC, 4),
            ],
        )
        m5_out = cap_cam[MODE5]
        cam_trigger_cases.append({
            "opMode": op_mode,
            "camFlags": cam_flags,
            "clipIndex": clip_idx,
            "activeModeIndex": cap_cam[0x00A489F4][0],
            "overrideFov": struct.unpack("<i", cap_cam[0x00A48B20])[0],
            "storedFov": struct.unpack("<i", cap_cam[0x00A48B24])[0],
            "clipBankIndex": m5_out[0x9C],
            "modeClipIndex": m5_out[0x9D],
            "cutsceneFlags": struct.unpack_from("<H", m5_out, 0x9E)[0],
            "currentFrame": struct.unpack_from("<f", m5_out, 0xA0)[0],
            "frameStep": struct.unpack_from("<f", m5_out, 0xA4)[0],
            "cameraOrigin": list(struct.unpack_from("<3f", m5_out, 108)),
            "motionOrigin": list(struct.unpack_from("<3f", m5_out, 120)),
            "motionYawAngle": struct.unpack_from("<i", m5_out, 136)[0],
            "motionTag": struct.unpack_from("<I", m5_out, 0x94)[0],
            "triggered": struct.unpack("<i", cap_cam[BLAST_ENT + 0xFC])[0],
        })

    write("0067C75C.json", [{
        "clearedHits": cleared_hits,
        "assignIdCases": assign_cases,
        "registerWithAutoId": reg_auto_result,
        "motionPresetCases": rig_cases,
        "cutsceneTriggerCases": cam_trigger_cases,
    }])

    # Batch 47: MusicLibrary.PlayTrack (0x00814F0C / 0x00483748) and
    # Photon Blast initializers 0x00680BA0, 0x006802C0, 0x0068416C, 0x00682594, 0x00683858, 0x00684D10, 0x00681A9C.
    STUB_PLAY = 0x4011D800
    PLAY_PATH_BUF = 0x4011D900
    PLAY_LEN = 0x4011D8F0
    PLAY_INST = 0x4011D8E0
    # stub_play: capture __thiscall Play(ecx, char* path): copies string at [esp+4] into PLAY_PATH_BUF, stores 1 in PLAY_LEN
    stub_play = (
        b"\x56\x57"
        + b"\x8B\x74\x24\x10"
        + b"\xBF" + struct.pack("<I", PLAY_PATH_BUF)
        + b"\x8A\x06\x88\x07\x46\x47\x84\xC0\x75\xF6"
        + b"\xC7\x05" + struct.pack("<II", PLAY_LEN, 1)
        + b"\x31\xC0\x5F\x5E\xC2\x08\x00"
    )
    BGM_NAME = 0x4011DA00
    bgm_cases = []
    for ready, name in [(0, "farla.adx"), (1, "farla.adx"), (1, "maila2.adx")]:
        _, _, cap_bgm = run(
            read, 0x00814F0C, 0, [BGM_NAME],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A46C90, struct.pack("<I", ready)),
                (0x00AC9CA8, struct.pack("<I", PLAY_INST)),
                (0x00AF0700, bytes(0x200)),
                (0x00AB5A60, bytes(0x200)),
                (BGM_NAME, name.encode("ascii") + b"\0"),
                (STUB_PLAY, stub_play),
                (PLAY_LEN, struct.pack("<I", 0)),
                (PLAY_PATH_BUF, bytes(64)),
                (0x0086DF38, b"\xE9" + struct.pack("<i", STUB_PLAY - (0x0086DF38 + 5))),
            ],
            capture=[(PLAY_LEN, 4), (PLAY_PATH_BUF, 32)],
        )
        played = struct.unpack("<I", cap_bgm[PLAY_LEN])[0] != 0
        opened = cap_bgm[PLAY_PATH_BUF].split(b"\0", 1)[0].decode("ascii") if played else None
        bgm_cases.append({"ready": ready != 0, "name": name, "played": played, "openedPath": opened})

    SUB47 = 0x4011E000
    ARGS47 = 0x4011E400
    ASSETS47 = 0x4011E500
    ASSETA47 = 0x4011EA00
    MBANK47 = 0x4011EC00
    SLOTS47 = 0x4011ED00
    OWNER47 = 0x4011EE00
    LOG47 = 0x4011EF00

    # Patch both operator new wrappers to bump allocator + hook Play/Ret stubs
    bump_mem47 = [
        (BUMP_PTR, struct.pack("<I", BUMP_BASE)),
        (STUB_NEW, stub_new_45),
        (BUMP_BASE, bytes(0x6000)),
        (0x008581C5, b"\xE9" + struct.pack("<i", STUB_NEW - (0x008581C5 + 5))),
        (0x005CABA4, b"\xE9" + struct.pack("<i", STUB_NEW - (0x005CABA4 + 5))),
        (0x00AF0328, struct.pack("<I", MAT_STACK)),
        (0x00AF0380, struct.pack("<II", 128, 0)),
        (MAT_STACK, bytes(256)),
        (0x007A9E5C, b"\xC2\x04\x00"),
        (0x0067C8AC, b"\xC3"),
        (0x00ACA348, struct.pack("<I", 0)),
    ]

    a47 = bytearray(0x100)
    for off in (0x08, 0x18, 0x28, 0x38, 0x48, 0x98, 0xA8, 0xB8):
        struct.pack_into("<II", a47, off, 0x55000000 + off, 0x66000000 + off)
    struct.pack_into("<II", a47, 0x58, 0x66000058, 0x6600005C)
    struct.pack_into("<II", a47, 0x68, 0x77000068, 0x7700006C)
    struct.pack_into("<II", a47, 0x78, 0x66000078, 0x6600007C)
    struct.pack_into("<II", a47, 0x88, 0x77000088, 0x7700008C)

    mb47 = bytearray(16 * 8)
    sl47 = bytearray(16 * 16)
    for k in range(16):
        s_addr = SLOTS47 + k * 16
        struct.pack_into("<II", mb47, k * 8, 0, s_addr)
        struct.pack_into("<IIhH", sl47, k * 16, 0, 50 + k, 0, 1)

    assets47_buf = bytearray(0x500)
    struct.pack_into("<II", assets47_buf, 0x42C, ASSETA47, MBANK47)

    owner47_buf = bytearray(0x100)
    struct.pack_into("<H", owner47_buf, 0x1C, 0x0101)
    struct.pack_into("<3f", owner47_buf, 0x38, 12.5, -4.0, 25.25)
    struct.pack_into("<i", owner47_buf, 0x60, 12345)

    # Also Golla reset (0x00681A9C) check
    orbit_buf = bytearray(0x180)
    struct.pack_into("<4i", orbit_buf, 87 * 4, 11, 22, 33, 44)
    _, _, cap_orb = run(
        read, 0x00681A9C, 0, [7],
        registers={"ecx": SUB47, "fpcw": 0x027F},
        memory=[(SUB47, bytes(orbit_buf))],
        capture=[(SUB47 + 87 * 4, 16)],
    )
    orbit_cleared = list(struct.unpack("<4i", cap_orb[SUB47 + 87 * 4]))

    blast_specs = [
        ("farlla", 0x00680BA0, True, 0, True, 0, False),
        ("estlla", 0x006802C0, False, 1, False, 0, False),
        ("pilla", 0x0068416C, True, 3, False, 1, False),
        ("twins", 0x00682594, False, 4, False, 1, False),
        ("mylla", 0x00683858, False, 5, True, 0, True),
        ("companion", 0x00684D10, False, 5, True, 0, False),
    ]
    init_cases = []
    for name, fn, has_coll, blast_type, sec_vp, alt_mode_sched, has_comp in blast_specs:
        for is_burst, op_mode in [(1, 0), (0, 12 if alt_mode_sched else 2)]:
            mem = base_mem(0, primary_count=0, sprite_count=600) + bump_mem47
            mem = [m for m in mem if m[0] not in (0x00AAD720, 0x00AAE16C, 0x00AAFC9C, 0x00A9049C)]
            meta_tbl = bytearray(16 * 8)
            struct.pack_into("<I", meta_tbl, op_mode * 8, META0)
            v5_buf = bytearray(0x40)
            struct.pack_into("<I", v5_buf, 0x14, STUB_RET)
            m5_buf = bytearray(0xC0)
            struct.pack_into("<I", m5_buf, 0, V5)
            modes_tbl = bytearray(13 * 4)
            struct.pack_into("<I", modes_tbl, 5 * 4, MODE5)
            sub47_init = bytearray(0x200)
            struct.pack_into("<H", sub47_init, 0x1C, 0xFFFF)
            launch = struct.pack("<3fHxxiIIBxxxi", 2.5, -1.0, 9.75, 0x0101, is_burst, 1, 0, 2, 777)
            mem += [
                (SUB47, bytes(sub47_init)),
                (ARGS47, launch),
                (0x00A9049C, struct.pack("<I", ASSETS47)),
                (ASSETS47, bytes(assets47_buf)),
                (ASSETA47, bytes(a47)),
                (MBANK47, bytes(mb47)),
                (SLOTS47, bytes(sl47)),
                (OWNER47, bytes(owner47_buf)),
                (0x00AAD720, struct.pack("<I", OWNER47) + bytes(60)),
                (0x00AAE16C, struct.pack("<i", 1)),
                (0x00AAE160, struct.pack("<i", 0)),
                (0x00AAE164, struct.pack("<i", 0)),
                (0x00AAE168, struct.pack("<i", 1)),
                (0x00AAE190, struct.pack("<H", 0x4000)),
                (0x00AAE194, struct.pack("<H", 0x4500)),
                (0x00AAFC9C, struct.pack("<i", op_mode)),
                (0x00A489FC, struct.pack("<I", 0x4)),
                (0x00A489F4, struct.pack("<B", 0)),
                (0x00A48A54, struct.pack("<I", 0)),
                (0x00A48A00, bytes(modes_tbl)),
                (MODE5, bytes(m5_buf)),
                (V5, bytes(v5_buf)),
                (STUB_RET, b"\xC3"),
                (0x009ACC20, bytes(meta_tbl)),
                (META0, bytes(32)),
                (0x00A48AE0, struct.pack("<IIII", BANK0_HDR, 0, BANK1_HDR, 0)),
                (BANK0_HDR, struct.pack("<I", BANK0_ARR)),
                (BANK0_ARR, struct.pack("<16I", *[0x55000000 + k for k in range(16)])),
                (BANK1_HDR, struct.pack("<I", BANK1_ARR)),
                (BANK1_ARR, struct.pack("<16I", *[0x66000000 + k for k in range(16)])),
                (0x00A46C90, struct.pack("<I", 1)),
                (0x00AC9CA8, struct.pack("<I", PLAY_INST)),
                (0x00AF0700, bytes(0x200)),
                (0x00AB5A60, bytes(0x200)),
                (STUB_PLAY, stub_play),
                (PLAY_LEN, struct.pack("<I", 0)),
                (PLAY_PATH_BUF, bytes(64)),
                (0x0086DF38, b"\xE9" + struct.pack("<i", STUB_PLAY - (0x0086DF38 + 5))),
            ]
            _, _, cap_in = run(
                read, fn, 0, [ARGS47],
                registers={"ecx": SUB47, "fpcw": 0x027F},
                memory=mem,
                capture=[
                    (SUB47, 0x1C0),
                    (0x00AAE16C, 4),
                    (0x00AAE160, 4),
                    (PLAY_LEN, 4),
                    (PLAY_PATH_BUF, 32),
                    (OWNER_DEF + 24, 4),
                    (BUMP_BASE, 0x6000),
                    (MODE5, 0xB0),
                ],
                fs_base=FS_BASE,
            )
            sb = cap_in[SUB47]
            played = struct.unpack("<I", cap_in[PLAY_LEN])[0] != 0
            bgm_path = cap_in[PLAY_PATH_BUF].split(b"\0", 1)[0].decode("ascii") if played else None
            head = struct.unpack("<I", cap_in[OWNER_DEF + 24])[0]
            em_cnt = 0
            bump_mem = cap_in[BUMP_BASE]
            while head >= BUMP_BASE and head < BUMP_BASE + 0x6000:
                vt = struct.unpack_from("<I", bump_mem, head - BUMP_BASE)[0]
                if vt not in (0x00B38D50, 0x00B38B10):
                    em_cnt += 1
                head = struct.unpack_from("<I", bump_mem, head - BUMP_BASE + 0x10)[0]
            init_cases.append({
                "name": name,
                "isBurst": is_burst,
                "opMode": op_mode,
                "primaryVtable": struct.unpack_from("<I", sb, 0x00)[0],
                "secondaryVtable": struct.unpack_from("<I", sb, 0x04)[0],
                "textureHandle": struct.unpack_from("<I", sb, 0x24)[0],
                "meshHandle": struct.unpack_from("<I", sb, 0x34)[0],
                "position": list(struct.unpack_from("<3f", sb, 0x38)),
                "rotationY": struct.unpack_from("<i", sb, 0x60)[0],
                "subState77": struct.unpack_from("<i", sb, 0x134)[0],
                "blastType": struct.unpack_from("<i", sb, 0x138)[0],
                "powerLevel": struct.unpack_from("<i", sb, 0x150)[0],
                "actionFlags": struct.unpack_from("<I", sb, 0x154)[0],
                "ownerEntityId": struct.unpack_from("<H", sb, 0x17C)[0],
                "cutsceneTriggered": struct.unpack_from("<i", sb, 0xFC)[0],
                "emitterRecords": em_cnt,
                "playedBgm": bgm_path,
                "entityCount": struct.unpack("<i", cap_in[0x00AAE16C])[0],
                "objectCount": struct.unpack("<i", cap_in[0x00AAE160])[0],
                "mode5Clip": cap_in[MODE5][0x9D],
            })

    write("00680BA0.json", [{
        "bgmCases": bgm_cases,
        "orbitCleared": orbit_cleared,
        "initCases": init_cases,
    }])

    # Batch 48: SpheresIntersect (0x0083DBD4), TransformDirectionScaled (0x0082EAB8),
    # FindIntersectingEntry (0x007B5318), ScanEnemyCollisions (0x007B8980), InitializeGolla (0x006814DC).
    SPHA = 0x4011F000
    SPHB = 0x4011F020
    sphere_cases = []
    for name, sa, sb in [
        ("overlap", (1.0, 2.0, 3.0, 2.5), (2.5, 2.0, 3.0, 1.5)),
        ("tangent", (0.0, 0.0, 0.0, 2.0), (5.0, 0.0, 0.0, 3.0)),
        ("disjoint", (0.0, 0.0, 0.0, 1.0), (4.0, 1.0, 2.0, 1.5)),
    ]:
        rax, _, _ = run(
            read, 0x0083DBD4, 0, [SPHA, SPHB],
            registers={"fpcw": 0x027F},
            memory=[(SPHA, struct.pack("<4f", *sa)), (SPHB, struct.pack("<4f", *sb))],
        )
        sphere_cases.append({"name": name, "a": list(sa), "b": list(sb), "hit": rax != 0})

    MAT_T = 0x4011F100
    VEC_I = 0x4011F150
    VEC_O = 0x4011F170
    mat_vals = (
        0.5, 1.25, -0.75, 0.0,
        -2.0, 0.25, 1.5, 0.0,
        0.75, -1.0, 2.25, 0.0,
        10.0, 20.0, 30.0, 1.0,
    )
    dir_in = (1.5, -2.5, 3.25)
    td_cases = []
    for norm in (0, 1):
        _, _, cap_td = run(
            read, 0x0082EAB8, 0, [VEC_O],
            registers={"ecx": MAT_T, "edx": VEC_I, "fpcw": 0x027F},
            memory=[
                (MAT_T, struct.pack("<16f", *mat_vals)),
                (VEC_I, struct.pack("<3f", *dir_in)),
                (VEC_O, bytes(16)),
                (0x00AEB494, struct.pack("<i", norm)),
            ],
            capture=[(VEC_O, 12)],
        )
        td_cases.append({
            "normalize": norm != 0,
            "outVec": list(struct.unpack("<3f", cap_td[VEC_O])),
        })

    def make_col_entry(cx, cy, cz, f0c_f, f10_f, f14_u, f18_u):
        return struct.pack(
            "<3fII II 3f I",
            cx, cy, cz,
            struct.unpack("<I", struct.pack("<f", f0c_f))[0],
            struct.unpack("<I", struct.pack("<f", f10_f))[0],
            f14_u, f18_u,
            0.0, 0.0, 0.0, 0,
        )

    COL_A = 0x4011F200
    COL_B = 0x4011F280
    sweep_cases = []
    for cname, e_a, rot_a, pos_a, e_b, rot_b, pos_b in [
        ("sph_sph_hit", (0.0, 0.0, 0.0, 2.0, 0.0, 0, 3), 0, (1.0, 0.0, 1.0), (0.0, 0.0, 0.0, 2.0, 0.0, 0, 3), 0, (4.0, 0.0, 1.0)),
        ("sph_sph_miss", (0.0, 0.0, 0.0, 1.0, 0.0, 0, 3), 0, (1.0, 0.0, 1.0), (0.0, 0.0, 0.0, 1.0, 0.0, 0, 3), 0, (4.0, 0.0, 1.0)),
        ("box_sph_hit", (0.0, 0.0, 0.0, 3.0, 4.0, 1, 3), 4096, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0, 1.5, 0.0, 0, 3), 0, (3.0, 0.0, 2.0)),
        ("sph_box_hit", (0.0, 0.0, 0.0, 1.5, 0.0, 0, 3), 0, (3.0, 0.0, 2.0), (0.0, 0.0, 0.0, 3.0, 4.0, 1, 3), 4096, (0.0, 0.0, 0.0)),
        ("box_box_hit", (0.0, 0.0, 0.0, 3.0, 3.0, 1, 3), 0, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0, 2.0, 2.0, 1, 3), 8192, (4.0, 0.0, 0.0)),
        ("mask_blocked", (0.0, 0.0, 0.0, 5.0, 0.0, 0, 3 | 0x08), 0, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0, 5.0, 0.0, 0, 3 | 0x2000), 0, (1.0, 0.0, 0.0)),
    ]:
        eax_s, _, _ = run(
            read, 0x007B5318, 0,
            [
                COL_A, 1,
                struct.unpack("<I", struct.pack("<f", pos_a[0]))[0],
                struct.unpack("<I", struct.pack("<f", pos_a[1]))[0],
                struct.unpack("<I", struct.pack("<f", pos_a[2]))[0],
                rot_a,
                COL_B, 1,
                struct.unpack("<I", struct.pack("<f", pos_b[0]))[0],
                struct.unpack("<I", struct.pack("<f", pos_b[1]))[0],
                struct.unpack("<I", struct.pack("<f", pos_b[2]))[0],
                rot_b,
            ],
            registers={"fpcw": 0x027F},
            memory=[
                (COL_A, make_col_entry(*e_a)),
                (COL_B, make_col_entry(*e_b)),
                (0x00AF0328, struct.pack("<I", MAT_STACK)),
                (0x00AF0380, struct.pack("<II", 128, 0)),
                (MAT_STACK, bytes(256)),
            ],
        )
        sweep_cases.append({
            "name": cname,
            "hit": eax_s == COL_B,
        })

    # ScanEnemyCollisions (0x007B8980)
    SCAN_SRC = 0x4011F300
    SCAN_ENM1 = 0x4011F500
    SCAN_ENM2 = 0x4011F700
    SCAN_OBJ = 0x4011F900
    SC_SRC_C = 0x4011FA00
    SC_E1_C = 0x4011FA40
    SC_E2_C = 0x4011FA80

    def make_scan_ent(eid, pos, rot_y, col_ptr, col_cnt, flags=0, aim=None):
        buf = bytearray(0x320)
        struct.pack_into("<H", buf, 0x1C, eid)
        struct.pack_into("<I", buf, 0x30, flags)
        struct.pack_into("<3f", buf, 0x38, *pos)
        struct.pack_into("<i", buf, 0x60, rot_y)
        struct.pack_into("<I", buf, 0xA4, col_ptr)
        struct.pack_into("<i", buf, 0xA8, col_cnt)
        struct.pack_into("<3f", buf, 0x300, *(aim if aim else pos))
        return bytes(buf)

    _, _, cap_scan = run(
        read, 0x007B8980, 0, [],
        registers={"ecx": SCAN_SRC, "fpcw": 0x027F},
        memory=[
            (SCAN_SRC, make_scan_ent(0x4100, (10.0, 0.0, 10.0), 0, SC_SRC_C, 1)),
            (SCAN_ENM1, make_scan_ent(0x1010, (12.0, 0.0, 10.0), 0, SC_E1_C, 1)),
            (SCAN_ENM2, make_scan_ent(0x1011, (200.0, 0.0, 10.0), 0, SC_E2_C, 1)),
            (SCAN_OBJ, make_scan_ent(0x4200, (10.5, 0.0, 10.0), 0, SC_E2_C, 1)),
            (SC_SRC_C, make_col_entry(0.0, 0.0, 0.0, 5.0, 0.0, 0, 3)),
            (SC_E1_C, make_col_entry(0.0, 0.0, 0.0, 2.0, 0.0, 0, 3)),
            (SC_E2_C, make_col_entry(0.0, 0.0, 0.0, 2.0, 0.0, 0, 3)),
            (0x00AAD6E0, bytes(64)),
            (0x00AAD720, struct.pack("<III", SCAN_ENM1, SCAN_ENM2, SCAN_OBJ) + bytes(52)),
            (0x00AAE16C, struct.pack("<i", 3)),
            (0x00AF0328, struct.pack("<I", MAT_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (MAT_STACK, bytes(256)),
        ],
        capture=[(0x00AAD6E0, 16), (SC_SRC_C + 0x18, 4), (SC_E1_C + 0x18, 4)],
    )
    scan_res = {
        "hit0IsEnm1": struct.unpack("<I", cap_scan[0x00AAD6E0][:4])[0] == SCAN_ENM1,
        "hit1IsZero": struct.unpack("<I", cap_scan[0x00AAD6E0][4:8])[0] == 0,
        "srcColFlags": struct.unpack("<I", cap_scan[SC_SRC_C + 0x18])[0],
        "enm1ColFlags": struct.unpack("<I", cap_scan[SC_E1_C + 0x18])[0],
    }

    # InitializeGolla (0x006814DC): burst (two targets inside +Z cone) & solo (two targets outside cone)
    golla_cases = []
    ENM_G1 = 0x4011FB00
    ENM_G2 = 0x4011FF00
    ENM_G1_C = 0x4011F400
    ENM_G2_C = 0x4011F480
    for is_burst, enm1_aim, enm2_aim in [
        (1, (2.5, 0.0, 29.75), (2.5, 0.0, 39.75)),
        (0, (2.5, 0.0, -20.0), (2.5, 0.0, -30.0)),
    ]:
        mem = base_mem(0, primary_count=0, sprite_count=600) + bump_mem47
        mem = [m for m in mem if m[0] not in (0x00AAD720, 0x00AAE16C, 0x00AAFC9C, 0x00A9049C)]
        meta_tbl = bytearray(16 * 8)
        struct.pack_into("<I", meta_tbl, 0, META0)
        struct.pack_into("<I", meta_tbl, 2 * 8, META0)
        v5_buf = bytearray(0x40)
        struct.pack_into("<I", v5_buf, 0x14, STUB_RET)
        m5_buf = bytearray(0xC0)
        struct.pack_into("<I", m5_buf, 0, V5)
        modes_tbl = bytearray(13 * 4)
        struct.pack_into("<I", modes_tbl, 5 * 4, MODE5)
        own_g = make_scan_ent(0x0101, (2.5, -1.0, 9.75), 0, 0, 0)
        enm_g1 = make_scan_ent(0x1010, enm1_aim, 0, ENM_G1_C, 1, aim=enm1_aim)
        enm_g2 = make_scan_ent(0x1011, enm2_aim, 0, ENM_G2_C, 1, aim=enm2_aim)
        sub_g_init = bytearray(0x200)
        struct.pack_into("<H", sub_g_init, 0x1C, 0xFFFF)
        launch = struct.pack("<3fHxxiIIBxxxi", 2.5, -1.0, 9.75, 0x0101, is_burst, 1, 0, 2, 777)
        mem += [
            (SUB47, bytes(sub_g_init)),
            (ARGS47, launch),
            (0x00A9049C, struct.pack("<I", ASSETS47)),
            (ASSETS47, bytes(assets47_buf)),
            (ASSETA47, bytes(a47)),
            (MBANK47, bytes(mb47)),
            (SLOTS47, bytes(sl47)),
            (OWNER47, own_g),
            (ENM_G1, enm_g1),
            (ENM_G2, enm_g2),
            (ENM_G1_C, make_col_entry(0.0, 0.0, 0.0, 5.0, 0.0, 0, 3)),
            (ENM_G2_C, make_col_entry(0.0, 0.0, 0.0, 5.0, 0.0, 0, 3)),
            (0x00AAD6E0, bytes(64)),
            (0x00AAD720, struct.pack("<III", OWNER47, ENM_G1, ENM_G2) + bytes(52)),
            (0x00AAE16C, struct.pack("<i", 3)),
            (0x00AAE160, struct.pack("<i", 0)),
            (0x00AAE164, struct.pack("<i", 2)),
            (0x00AAE168, struct.pack("<i", 1)),
            (0x00AAE190, struct.pack("<H", 0x4000)),
            (0x00AAE194, struct.pack("<H", 0x4500)),
            (0x00AAFC9C, struct.pack("<i", 2)),
            (0x00A489FC, struct.pack("<I", 0x4)),
            (0x00A489F4, struct.pack("<B", 0)),
            (0x00A48A54, struct.pack("<I", 0)),
            (0x00A48A00, bytes(modes_tbl)),
            (MODE5, bytes(m5_buf)),
            (V5, bytes(v5_buf)),
            (STUB_RET, b"\xC3"),
            (0x009ACC20, bytes(meta_tbl)),
            (META0, bytes(32)),
            (0x00A48AE0, struct.pack("<IIII", BANK0_HDR, 0, BANK1_HDR, 0)),
            (BANK0_HDR, struct.pack("<I", BANK0_ARR)),
            (BANK0_ARR, struct.pack("<16I", *[0x55000000 + k for k in range(16)])),
            (BANK1_HDR, struct.pack("<I", BANK1_ARR)),
            (BANK1_ARR, struct.pack("<16I", *[0x66000000 + k for k in range(16)])),
            (0x00A46C90, struct.pack("<I", 1)),
            (0x00AC9CA8, struct.pack("<I", PLAY_INST)),
            (0x00AF0700, bytes(0x200)),
            (0x00AB5A60, bytes(0x200)),
            (0x00AEB494, struct.pack("<i", 0)),
            (0x00AF0328, struct.pack("<I", MAT_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (MAT_STACK, bytes(256)),
            (STUB_PLAY, stub_play),
            (PLAY_LEN, struct.pack("<I", 0)),
            (PLAY_PATH_BUF, bytes(64)),
            (0x0086DF38, b"\xE9" + struct.pack("<i", STUB_PLAY - (0x0086DF38 + 5))),
        ]
        _, _, cap_g = run(
            read, 0x006814DC, 0, [ARGS47],
            registers={"ecx": SUB47, "fpcw": 0x027F},
            memory=mem,
            capture=[
                (SUB47, 0x1D0),
                (0x00A903B4, 8),
                (0x00AAE16C, 4),
                (0x00AAE160, 4),
                (PLAY_LEN, 4),
                (PLAY_PATH_BUF, 32),
                (OWNER_DEF + 24, 4),
                (BUMP_BASE, 0x6000),
            ],
            fs_base=FS_BASE,
        )
        sb = cap_g[SUB47]
        head = struct.unpack("<I", cap_g[OWNER_DEF + 24])[0]
        em_cnt = 0
        bump_mem = cap_g[BUMP_BASE]
        while head >= BUMP_BASE and head < BUMP_BASE + 0x6000:
            vt = struct.unpack_from("<I", bump_mem, head - BUMP_BASE)[0]
            if vt not in (0x00B38D50, 0x00B38B10):
                em_cnt += 1
            head = struct.unpack_from("<I", bump_mem, head - BUMP_BASE + 0x10)[0]
        played = struct.unpack("<I", cap_g[PLAY_LEN])[0] != 0
        bgm_path = cap_g[PLAY_PATH_BUF].split(b"\0", 1)[0].decode("ascii") if played else None
        locked_ptr = struct.unpack_from("<I", sb, 0x1A8)[0]
        golla_cases.append({
            "isBurst": is_burst,
            "primaryVtable": struct.unpack_from("<I", sb, 0x00)[0],
            "secondaryVtable": struct.unpack_from("<I", sb, 0x04)[0],
            "blastType": struct.unpack_from("<i", sb, 0x138)[0],
            "powerLevel": struct.unpack_from("<i", sb, 0x150)[0],
            "lockedEnmId": 0x1010 if locked_ptr == ENM_G1 else (0x1011 if locked_ptr == ENM_G2 else 0),
            "secondaryMarkerCount": struct.unpack_from("<i", cap_g[0x00A903B4], 4)[0],
            "secondaryMarkerLastId": struct.unpack_from("<I", cap_g[0x00A903B4], 0)[0],
            "emitterRecords": em_cnt,
            "playedBgm": bgm_path,
            "entityCount": struct.unpack("<i", cap_g[0x00AAE16C])[0],
            "objectCount": struct.unpack("<i", cap_g[0x00AAE160])[0],
        })

    write("007B5318.json", [{
        "spheres": sphere_cases,
        "transformDirScaled": td_cases,
        "sweeps": sweep_cases,
        "scan": scan_res,
        "gollaCases": golla_cases,
    }])


def technique_vectors(read):
    # Batch 49: TechniqueStatCalculator (0x006DED21, 0x006DEC5C, 0x006E1D40,
    # 0x006E1D98, 0x006E1ED0, 0x006E1FC8, 0x006E2174, 0x00687C48, 0x0068C3DC,
    # 0x006E06D0, 0x006A8EB0, 0x006AD29C).
    PLAYER0 = 0x40120000
    BOOST_ENTRY = 0x40121000
    NULLSUB2 = 0x0061CDB0

    def make_player_cls(cls_byte):
        buf = bytearray(0xA00)
        struct.pack_into("<b", buf, 0x961, cls_byte)
        return bytes(buf)

    def make_boost_tbl(slot_data):
        # 4 * 9 * 8 bytes initialized to empty (-1, 0, 0.0f)
        buf = bytearray(4 * 9 * 8)
        for p in range(4):
            for s in range(9):
                struct.pack_into("<hHf", buf, (p * 9 + s) * 8, -1, 0, 0.0)
        for p, s, tid, mask, boost in slot_data:
            struct.pack_into("<hHf", buf, (p * 9 + s) * 8, tid, mask, boost)
        return bytes(buf)

    # 1) ValidateBinaryFlag (0x006A8EB0), ClampNonNegative (0x006E06D0), GetClassBaseTechniqueBoost (0x006AD29C)
    flag_cases = []
    for val in (0, 1, 2, 255):
        eax, _, _ = run(read, 0x006A8EB0, 0, [], registers={"ecx": BOOST_ENTRY, "fpcw": 0x027F}, memory=[(BOOST_ENTRY, struct.pack("<Bxxx", val))])
        flag_cases.append({"val": val, "res": eax})

    clamp_cases = []
    for val in (-100, -1, 0, 1, 25):
        eax, _, _ = run(read, 0x006E06D0, 0, [], registers={"eax": val & 0xFFFFFFFF, "fpcw": 0x027F})
        clamp_cases.append({"val": val, "res": struct.unpack("<i", struct.pack("<I", eax))[0]})

    cls_boost_cases = []
    for cls_id, tid in [(-1, 0), (6, 9), (6, 10), (7, 1), (8, 18), (10, 13), (12, 9)]:
        st0_cb, _, _, _ = run_extended(read, 0x006AD29C, 0, [cls_id & 0xFF, tid], registers={"fpcw": 0x027F})
        cls_boost_cases.append({"clsId": cls_id, "techId": tid, "boost": float(st0_cb)})

    # 2) CalculateStats (0x006DED21) across all 19 techniques, multiple levels, battle mode & boosts
    def unpack_stats(raw):
        f0, f1, f2, f3 = struct.unpack_from("<4f", raw, 0)
        tp, cast_f, sec_v, elem = struct.unpack_from("<4h", raw, 16)
        ang, spr = struct.unpack_from("<2i", raw, 24)
        rec, mt, tpg, sp, spt, ssec, sang = struct.unpack_from("<hBB4h", raw, 32)
        return {
            "range": f0, "radius": f1, "power": f2, "aux": f3,
            "tpCost": tp, "castFrames": cast_f, "secondary": sec_v, "element": elem,
            "angle": ang, "spreadAngle": spr, "recovery": rec,
            "multiTarget": mt, "tpGrowth": tpg,
        }

    calc_cases = []
    combos = (
        [(t, lvl, 0xFFFF, 0, 0, 6, []) for t in range(19) for lvl in (0, 1, 14, 29)]
        + [
            (9, 20, 0, 0, 0, 6, [(0, 2, 9, 0x04, 0.4)]),
            (10, 1, 0, 0, 0, 6, [(0, 0, 10, 0x02, 0.25)]),
            (11, 29, 0, 1, 1, 8, [(0, 1, 11, 0x01, 0.35)]),
            (12, 10, 0, 0, 0, 10, [(0, 3, 12, 0x08, 0.5)]),
            (15, 29, 0, 1, 1, 6, [(0, 0, 15, 0x10, 0.3)]),
            (16, 0, 0, 0, 0, 6, [(0, 0, 16, 0x20, 0.5)]),
            (0, -3, 0xFFFF, 0, 0, 0, []),
        ]
    )
    for tid, lvl, pslot, bm, crs, cls_id, boosts in combos:
        slots_arr = struct.pack("<12I", PLAYER0, *([0] * 11))
        _, _, cap = run(
            read, 0x006DED21, 0, [],
            registers={"eax": tid, "edx": lvl & 0xFFFFFFFF, "ecx": pslot, "fpcw": 0x027F},
            memory=[
                (0x00A94254, slots_arr),
                (PLAYER0, make_player_cls(cls_id)),
                (0x00A942C0, struct.pack("<i", bm)),
                (0x00A94290, struct.pack("<Bxxx", crs)),
                (0x00A96520, make_boost_tbl(boosts)),
                (0x00A96650, bytes(44)),
            ],
            capture=[(0x00A96650, 44)],
        )
        res = unpack_stats(cap[0x00A96650])
        res.update({"techId": tid, "level": lvl, "slot": pslot, "battleMode": bm, "ruleByte": crs, "clsId": cls_id, "boosts": boosts})
        calc_cases.append(res)

    # 3) GetEffectivePower (0x006DEC5C)
    eff_cases = []
    for tid, lvl, bm, crs in [(0, 5, 0, 0), (0, 20, 0, 0), (0, 20, 1, 1), (9, 29, 0, 0), (9, 29, 1, 1), (18, 15, 0, 0), (19, 0, 0, 0), (0, 30, 0, 0)]:
        st0_ef, _, _, _ = run_extended(
            read, 0x006DEC5C, 0, [tid, lvl],
            registers={"fpcw": 0x027F},
            memory=[
                (NULLSUB2, b"\xC3"),
                (0x00A942C0, struct.pack("<i", bm)),
                (0x00A94290, struct.pack("<Bxxx", crs)),
                (0x00A96650, bytes(44)),
            ],
        )
        eff_cases.append({"techId": tid, "level": lvl, "battleMode": bm, "ruleByte": crs, "power": float(st0_ef)})

    # 4) ResetBoostTables (0x006E2174), SetEquipmentBoost (0x006E1D40), GetTotalPowerBoost (0x006E1D98),
    # GetTechniqueFlagMask (0x006E1ED0), GetBoostTier (0x006E1FC8)
    _, _, cap_rst = run(
        read, 0x006E2174, 0, [],
        registers={"fpcw": 0x027F},
        memory=[(0x00A96400, b"\x11" * 288), (0x00A96520, b"\x22" * 288), (0x00A96640, bytes(16))],
        capture=[(0x00A96640, 16), (0x00A96520, 16), (0x00A96400, 16)],
    )
    reset_scalars = list(struct.unpack("<4f", cap_rst[0x00A96640]))

    helper_cases = []
    for cls_id, tid, lvl, pslot, bm_boosts in [
        (8, 18, 5, 0, [(0, 0, 18, 0x04, 0.2), (0, 4, 18, 0x10, 0.9)]),
        (6, 10, 1, 0, [(0, 1, 10, 0x03, 0.5)]),
        (6, 10, 10, 0, [(0, 1, 10, 0x03, 0.5), (0, 2, 10, 0x0C, 0.6)]),
        (7, 1, 20, 5, [(0, 0, 1, 0xFF, 0.5)]),
    ]:
        slots_arr = struct.pack("<12I", PLAYER0, *([0] * 11))
        base_mem_t = [
            (0x00A94254, slots_arr),
            (PLAYER0, make_player_cls(cls_id)),
            (0x00A942C0, struct.pack("<i", 0)),
            (0x00A94290, struct.pack("<Bxxx", 0)),
            (0x00A96520, make_boost_tbl(bm_boosts)),
            (0x00A96650, bytes(44)),
        ]
        st0_tot, _, _, _ = run_extended(read, 0x006E1D98, 0, [tid, pslot], registers={"fpcw": 0x027F}, memory=base_mem_t)
        eax_mask, _, _ = run(read, 0x006E1ED0, 0, [tid, pslot], registers={"fpcw": 0x027F}, memory=base_mem_t)
        eax_tier, _, _ = run(read, 0x006E1FC8, 0, [tid, lvl, pslot], registers={"fpcw": 0x027F}, memory=base_mem_t)
        helper_cases.append({
            "clsId": cls_id, "techId": tid, "level": lvl, "slot": pslot, "boosts": bm_boosts,
            "totalBoost": float(st0_tot),
            "flagMask": struct.unpack("<i", struct.pack("<I", eax_mask))[0],
            "tier": eax_tier,
        })

    # Verify SetEquipmentBoost (0x006E1D40) writes slot properly
    _, _, cap_set = run(
        read, 0x006E1D40, 0, [BOOST_ENTRY, 2, 5],
        registers={"fpcw": 0x027F},
        memory=[(BOOST_ENTRY, struct.pack("<hHf", 9, 0x1234, 0.75)), (0x00A96520, make_boost_tbl([]))],
        capture=[(0x00A96520 + (2 * 9 + 5) * 8, 8)],
    )
    set_slot_unpack = struct.unpack("<hHf", cap_set[0x00A96520 + (2 * 9 + 5) * 8])

    write("006DED21.json", [{
        "flagCases": flag_cases,
        "clampCases": clamp_cases,
        "classBoostCases": cls_boost_cases,
        "calcCases": calc_cases,
        "effPowerCases": eff_cases,
        "resetScalars": reset_scalars,
        "helperCases": helper_cases,
        "setSlotCheck": {"techId": set_slot_unpack[0], "mask": set_slot_unpack[1], "boost": set_slot_unpack[2]},
    }])


def lzss_compress_vectors(read):
    # Batch 50: LzssCodec.Compress (0x007A47DC) + InitTree (0x007A5E30)
    CODEC = 0x40122000
    SRC = 0x4012A000
    DST = 0x4012C000
    cases = []
    inputs = [
        ("empty", b""),
        ("short_lit", b"ABCD"),
        ("repeated", b"ABRACADABRA" * 6),
        ("zeros_run", b"\x00" * 64 + b"\xFF" * 32 + b"PSOBB-PACKET" * 8),
        ("mixed_binary", bytes((i * 37 + (i // 5)) & 0xFF for i in range(250))),
    ]
    for name, raw in inputs:
        total_out, _, cap = run(
            read, 0x007A47DC, 0,
            [SRC, len(raw), DST],
            registers={"ecx": CODEC, "fpcw": 0x027F},
            memory=[
                (CODEC, bytes(29248)),
                (SRC, raw + bytes(32)),
                (DST, bytes(1024)),
            ],
            capture=[(DST, 512)],
        )
        out_bytes = bytes(cap[DST][:total_out])
        cases.append({
            "name": name,
            "inputHex": raw.hex(),
            "outputLen": total_out,
            "outputHex": out_bytes.hex(),
        })
    write("007A47DC.json", cases)


def item_hotbar_vectors(read):
    # Batch 51: InventoryLookup + PlayerItemHotbar (0x0068AADC family)
    PLAYER = 0x40123000
    INV_CTRL = 0x40124000
    INV_ROOT = 0x40124400
    NODE0 = 0x40124500
    NODE1 = 0x40124580
    ITEM0 = 0x40124800
    ITEM1 = 0x40124980
    EQ_TBL = 0x40126000
    VT_TBL = 0x40125800
    TRAP_MGR = 0x40124F00
    TRAP_SLOT0 = 0x40125000
    DESC_A = 0x40125200
    DESC_B = 0x40125240
    LOG_PKT = 0x40125300
    LOG_CNT = 0x40125340
    STUB_SEND = 0x40125400
    STUB_EXT = 0x40125440
    SFX_STUB = 0x40125480
    SFX_LAST = 0x401254C0
    SND_ARR = 0x40125500
    COL_ENT = 0x40125600
    NULLSUB2 = 0x0061CDB0

    # Minimal broadcast stub (cdecl/thiscall void SendBroadcast(buf, len) at 0x007D3F38 -> ret 8):
    # copies packet[0..len) into LOG_PKT and increments LOG_CNT
    stub_send = bytes([
        0x8B, 0x44, 0x24, 0x04,       # mov eax, [esp+4] (buf)
        0x8B, 0x54, 0x24, 0x08,       # mov edx, [esp+8] (len)
        0x8B, 0x08,                   # mov ecx, [eax]
        0x89, 0x0D]) + struct.pack("<I", LOG_PKT) + bytes([
        0x8B, 0x48, 0x04,             # mov ecx, [eax+4]
        0x89, 0x0D]) + struct.pack("<I", LOG_PKT + 4) + bytes([
        0x89, 0x15]) + struct.pack("<I", LOG_PKT + 8) + bytes([
        0xFF, 0x05]) + struct.pack("<I", LOG_CNT) + bytes([
        0xC2, 0x08, 0x00              # ret 8
    ])
    stub_ext = b"\xC2\x04\x00"  # ret 4
    sfx_stub = bytes([
        0x8B, 0x44, 0x24, 0x04,
        0xA3]) + struct.pack("<I", SFX_LAST) + bytes([
        0x33, 0xC0, 0xC3
    ])

    def make_item(item_id, flags, word_e8, bonus_b, cat, sub_t, sub_arg):
        vt = bytes(0x60)
        b = bytearray(0x100)
        struct.pack_into("<I", b, 0x00, VT_TBL)  # vtable ptr
        struct.pack_into("<I", b, 0xD8, item_id)
        struct.pack_into("<I", b, 0xDC, flags)
        struct.pack_into("<H", b, 0xE8, word_e8)
        struct.pack_into("<b", b, 0xF0, bonus_b)
        struct.pack_into("<BBB", b, 0xF2, cat, sub_t, sub_arg)
        return bytes(b)

    def make_node(type_tag, child_ptr, next_ptr, item_ptr):
        b = bytearray(0x40)
        struct.pack_into("<I", b, 0x04, type_tag)
        struct.pack_into("<I", b, 0x10, next_ptr)
        struct.pack_into("<I", b, 0x18, child_ptr)
        struct.pack_into("<I", b, 0x1C, item_ptr)
        return bytes(b)

    vt_tbl = bytearray(0x80)
    struct.pack_into("<I", vt_tbl, 0x40, STUB_EXT)

    # 1) BuildItemDescriptor (0x005C425C) & MatchItemDescriptor (0x005CA70C)
    eax_bd, _, cap_bd = run(
        read, 0x005C425C, 0, [DESC_A],
        registers={"ecx": ITEM0, "fpcw": 0x027F},
        memory=[
            (ITEM0, make_item(0x12345678, 0x500, 0x2345, 7, 3, 0, 1)),
            (VT_TBL, bytes(vt_tbl)),
            (STUB_EXT, stub_ext),
            (DESC_A, b"\xFF" * 20),
        ],
        capture=[(DESC_A, 20)],
    )
    desc_b_match = bytearray(20)
    desc_b_match[0], desc_b_match[1], desc_b_match[2] = 3, 0, 1
    desc_b_miss = bytearray(desc_b_match)
    desc_b_miss[2] = 2
    eq_ok, _, _ = run(read, 0x005CA70C, 0, [DESC_A, DESC_B], memory=[(DESC_A, bytes(cap_bd[DESC_A])), (DESC_B, bytes(desc_b_match))])
    eq_no, _, _ = run(read, 0x005CA70C, 0, [DESC_A, DESC_B], memory=[(DESC_A, bytes(cap_bd[DESC_A])), (DESC_B, bytes(desc_b_miss))])

    # 2) UseHotbarItem (0x0068AADC) across consumable hit, HP-full sfx miss, Telepipe shortcut clear, and trap dispatch
    hotbar_cases = []
    for label, action, hp, max_hp, op_mode, trap_cnt, trap_slot_val in [
        ("monomate_ok", 0, 50, 100, 2, 0, 0),
        ("monomate_full_sfx23", 0, 100, 100, 2, 0, 0),
        ("dimate_ok", 1, 50, 100, 2, 0, 0),
        ("telepipe_clears_bar", 10, 100, 100, 2, 0, 0),
        ("trap_ok", 14, 100, 100, 2, 3, 0),
        ("trap_blocked_mode", 14, 100, 100, 0, 3, 0),
        ("action_oob", 17, 100, 100, 2, 0, 0),
    ]:
        pbuf = bytearray(0xE00)
        struct.pack_into("<H", pbuf, 0x1C, 0x0001)
        struct.pack_into("<h", pbuf, 0x32C, 0)
        struct.pack_into("<h", pbuf, 0x334, hp)
        struct.pack_into("<h", pbuf, 0x2BC, max_hp)
        struct.pack_into("<I", pbuf, 0x45C, EQ_TBL)
        struct.pack_into("<h", pbuf, 0x460 + 6, 99)
        struct.pack_into("<h", pbuf, 0x460 + 32, 77)
        struct.pack_into("<BBBB", pbuf, 0x89C, trap_cnt, trap_cnt, trap_cnt, trap_cnt)
        struct.pack_into("<i", pbuf, 0x964, 0x10)
        struct.pack_into("<I", pbuf, 0xDF4, INV_CTRL)

        inv_ctrl = bytearray(0x200)
        struct.pack_into("<I", inv_ctrl, 0x1C4, INV_ROOT)
        inv_root = make_node(0, NODE0, 0, 0)
        # chain 3 nodes: Monomate (3,0,0) -> Dimate (3,0,1) -> Telepipe (3,5,0)
        NODE2 = 0x40124600
        ITEM2 = 0x40124B00
        node0 = make_node(0x00A943BC, 0, NODE1, ITEM0)
        node1 = make_node(0x00A943BC, 0, NODE2, ITEM1)
        node2 = make_node(0x00A943BC, 0, 0, ITEM2)
        item0 = make_item(0x11001100, 0, 0, 0, 3, 0, 0)
        item1 = make_item(0x22002200, 0, 0, 0, 3, 0, 1)
        item2 = make_item(0x33003300, 0, 0, 0, 3, 5, 0)

        trap_mgr = bytearray(0x100)
        struct.pack_into("<I", trap_mgr, 84 + 4 * 1, TRAP_SLOT0)
        trap_slot = bytearray(0x40)
        struct.pack_into("<h", trap_slot, 32, trap_slot_val)

        mem = [
            (PLAYER, bytes(pbuf)),
            (INV_CTRL, bytes(inv_ctrl)),
            (INV_ROOT, inv_root),
            (NODE0, node0), (NODE1, node1), (NODE2, node2),
            (ITEM0, item0), (ITEM1, item1), (ITEM2, item2),
            (VT_TBL, bytes(vt_tbl)),
            (EQ_TBL, bytes(14 * 292)),
            (TRAP_MGR, bytes(trap_mgr)),
            (TRAP_SLOT0, bytes(trap_slot)),
            (0x00A98478, struct.pack("<I", TRAP_MGR)),
            (0x00AAFC9C, struct.pack("<i", op_mode)),
            (0x00A942C0, struct.pack("<i", 0)),
            (0x00A94290, bytes(8)),
            (0x00A49510, struct.pack("<i", 0)),
            (0x00A95624, struct.pack("<i", 0)),
            (0x00AAECF0, struct.pack("<i", 0)),
            (0x00A94370, bytes(16)),
            (0x00A9CBA0, bytes(16)),
            (0x009CBA2C, struct.pack("<I", 0x00A943BC)),
            (0x00AAB284, struct.pack("<I", 0x40125900)),
            (0x40125900, bytes(16)),
            (0x007D3F38, b"\xE9" + struct.pack("<i", STUB_SEND - (0x007D3F38 + 5))),
            (0x00814298, b"\xE9" + struct.pack("<i", SFX_STUB - (0x00814298 + 5))),
            (STUB_SEND, stub_send),
            (STUB_EXT, stub_ext),
            (SFX_STUB, sfx_stub),
            (SFX_LAST, struct.pack("<i", -1)),
            (LOG_PKT, bytes(16)),
            (LOG_CNT, struct.pack("<i", 0)),
            (SND_ARR, bytes(64)),
            (COL_ENT, bytes(64)),
        ]
        eax_h, _, cap_h = run(
            read, 0x0068AADC, 0, [action],
            registers={"ecx": PLAYER, "fpcw": 0x027F},
            memory=mem,
            capture=[(LOG_CNT, 4), (LOG_PKT, 12), (SFX_LAST, 4), (PLAYER + 0x460 + 32, 2)],
        )
        cnt = struct.unpack("<i", cap_h[LOG_CNT])[0]
        pkt_hdr = list(cap_h[LOG_PKT][:8]) if cnt > 0 else None
        hotbar_cases.append({
            "label": label, "action": action, "hp": hp, "maxHp": max_hp, "opMode": op_mode,
            "trapCnt": trap_cnt, "trapSlotVal": trap_slot_val,
            "ok": eax_h != 0,
            "sentCount": cnt,
            "sentPktHex": cap_h[LOG_PKT][:8].hex() if cnt > 0 else None,
            "lastSfx": struct.unpack("<i", cap_h[SFX_LAST])[0],
            "clearedPair0": struct.unpack("<h", cap_h[PLAYER + 0x460 + 32])[0],
        })

    write("0068AADC.json", [{
        "builtDescHex": bytes(cap_bd[DESC_A]).hex(),
        "descMatchOk": eq_ok != 0,
        "descMatchMiss": eq_no != 0,
        "hotbarCases": hotbar_cases,
    }])


def magic_damage_vectors(read):
    # Batch 52: MagicDamageCalculator (0x00773AFC) & helpers
    TARGET = 0x40128000
    ATTACKER = 0x40129000
    TGT_VT = 0x40129400
    SHIELD_B = 0x40129500
    ATK_TBL = 0x40129540
    TGT_TBL = 0x40129580
    HIT_SRC = 0x40129600
    POPUP_STUB = 0x40129700
    NUM_STUB = 0x40129740
    VT_STUB = 0x40129780
    VT_STUB_4 = 0x40129790
    POPUP_CNT = 0x401297C0
    POPUP_VAL = 0x401297C4
    HOOK_FLAGS = 0x401297D0
    STD_TBL_B52 = 0x40130000
    FS_BASE_52 = 0x4012F000

    # Simple stubs for UI popups (0x0078A5E8, 0x0078A944), EffectSpawn heap (0x005CABA4), list ctor (0x008193CC)
    # and vtable slots: ret / ret 4
    popup_stub = bytes([
        0xFF, 0x05]) + struct.pack("<I", POPUP_CNT) + bytes([
        0x33, 0xC0, 0xC3
    ])
    num_stub = bytes([
        0x8B, 0x44, 0x24, 0x18,  # mov eax, [esp+0x18] (arg6 = number)
        0xA3]) + struct.pack("<I", POPUP_VAL) + bytes([
        0xFF, 0x05]) + struct.pack("<I", POPUP_CNT) + bytes([
        0x33, 0xC0, 0xC3
    ])
    vt_tbl = bytearray(0x160)
    for off in range(0, 0x160, 4):
        if off in (200, 212, 216, 232, 236, 304, 308):
            struct.pack_into("<I", vt_tbl, off, VT_STUB_4)
        else:
            struct.pack_into("<I", vt_tbl, off, VT_STUB)
    # Tag freeze(+200), shock(+204), cure(+208,+236), recoil(+308) with bit writes into HOOK_FLAGS so we verify!
    STUB_FREEZE = 0x40129800
    STUB_SHOCK = 0x40129820
    STUB_RECOIL = 0x40129840
    struct.pack_into("<I", vt_tbl, 200, STUB_FREEZE)
    struct.pack_into("<I", vt_tbl, 204, STUB_SHOCK)
    struct.pack_into("<I", vt_tbl, 308, STUB_RECOIL)
    stub_freeze = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x01\xC2\x04\x00"  # or [HOOK_FLAGS],1; ret 4
    stub_shock = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x02\xC3"            # or [HOOK_FLAGS],2; ret
    stub_recoil = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x04\xC2\x04\x00" # or [HOOK_FLAGS],4; ret 4

    def make_actor(eid, hp, max_hp, efr, eth, eic, edk, elt, action_state=0, flags=0, mst=0, shield=0, grp=0, level=10):
        buf = bytearray(0x940)
        struct.pack_into("<I", buf, 0x00, TGT_VT)
        struct.pack_into("<H", buf, 0x1C, eid)
        struct.pack_into("<H", buf, 0x28, grp)
        struct.pack_into("<I", buf, 0x30, flags)
        # PrcCipher-like PRNG state at +90 dwords (+0x168): counter=1, state[2]=0x80000000 -> 0.5 or deterministic
        struct.pack_into("<i", buf, 0x168, 1)
        struct.pack_into("<I", buf, 0x168 + 8, 0x40000000)  # (0x40000000>>16)/65536 = 0.25
        struct.pack_into("<I", buf, 0x168 + 12, 0x10000000) # second roll = 0.0625
        struct.pack_into("<H", buf, 0x2D8, 0xFFFF)
        struct.pack_into("<H", buf, 0x2DC, 0xFFFF)
        struct.pack_into("<hhhhh", buf, 0x2F6, efr, eth, eic, edk, elt)
        struct.pack_into("<3f", buf, 0x300, 1.0, 2.0, 3.0)
        struct.pack_into("<h", buf, 0x32C, action_state)
        struct.pack_into("<h", buf, 0x2BC, max_hp)
        struct.pack_into("<h", buf, 0x334, hp)
        return bytes(buf)

    dmg_cases = []
    for label, kind, base_pwr, tid, t_hp, efr, eth, eic, edk, elt, atk_eid, atk_mst, shield, t_action, scene in [
        ("foie_player_vs_enemy", 1, 200.0, 0, 500, 20, 0, 0, 0, 0, 0, 150, 0, 0, 0),
        ("barta_freeze_hit", 2, 180.0, 3, 500, 0, 0, 10, 0, 0, 0, 100, 0, 1, 0),
        ("zonde_shock_hit", 3, 180.0, 6, 500, 0, 10, 0, 0, 0, 0, 100, 0, 1, 0),
        ("grants_light_hit", 4, 250.0, 9, 500, 0, 0, 0, 0, 25, 0, 100, 0, 0, 0),
        ("megid_kill_hit", 5, 60.0, 18, 500, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0),
        ("resta_heal", 6, 120.0, 11, 150, 0, 0, 0, 0, 0, 0, 80, 0, 0, 0),
        ("shield_block_resist", 1, 200.0, 0, 500, 0, 0, 0, 0, 0, 0, 100, 80, 0, 0),
        ("fixed_21_enemy_vs_player", 21, 95.0, -1, 300, 0, 0, 0, 0, 0, 0x1010, 0, 0, 1, 0),
    ]:
        tbuf = bytearray(make_actor(0 if t_action == 1 or shield > 0 else 0x1010, t_hp, 500, efr, eth, eic, edk, elt, action_state=t_action))
        struct.pack_into("<I", tbuf, 0x2B4, TGT_TBL)
        struct.pack_into("<I", tbuf, 0x324, SHIELD_B)
        abuf = bytearray(make_actor(atk_eid, 500, 500, 0, 0, 0, 0, 0))
        struct.pack_into("<I", abuf, 0x2B4, ATK_TBL)

        tgt_tbl = bytearray(0x40)
        struct.pack_into("<i", tgt_tbl, 24, 10)
        atk_tbl = bytearray(0x20)
        struct.pack_into("<h", atk_tbl, 2, atk_mst)
        shield_b = bytearray(0x20)
        struct.pack_into("<h", shield_b, 8, shield)
        hit_s = bytearray(0x30)
        struct.pack_into("<3f", hit_s, 0x1C, 5.0, 6.0, 7.0)

        slots_b52 = bytearray(12 * 4)
        struct.pack_into("<I", slots_b52, 0, TARGET)
        # BUMP_BASE heap at 0x4012B000
        BUMP52 = 0x40140000
        HEAP52 = 0x4012A000
        mem = [
            (TARGET, bytes(tbuf)),
            (ATTACKER, bytes(abuf)),
            (TGT_VT, bytes(vt_tbl)),
            (TGT_TBL, bytes(tgt_tbl)),
            (ATK_TBL, bytes(atk_tbl)),
            (SHIELD_B, bytes(shield_b)),
            (HIT_SRC, bytes(hit_s)),
            (STD_TBL_B52, bytes(152 * 300)),
            (VT_STUB, b"\xC3"),
            (VT_STUB_4, b"\xC2\x04\x00"),
            (STUB_FREEZE, stub_freeze),
            (STUB_SHOCK, stub_shock),
            (STUB_RECOIL, stub_recoil),
            (POPUP_STUB, popup_stub),
            (NUM_STUB, num_stub),
            (POPUP_CNT, struct.pack("<i", 0)),
            (POPUP_VAL, struct.pack("<i", -1)),
            (HOOK_FLAGS, struct.pack("<I", 0)),
            (0x00A94254, bytes(slots_b52)),
            (0x00AAE16C, struct.pack("<i", 0)),
            (0x00AAFDB8, struct.pack("<i", 0)),
            (0x00A9CD68, struct.pack("<i", 0)),
            (0x00A942C0, struct.pack("<i", 0)),
            (0x00A94290, bytes(8)),
            (0x00AAFC9C, struct.pack("<i", 2)),
            (0x00A49510, struct.pack("<i", 0)),
            (0x00A95624, struct.pack("<i", 0)),
            (0x00AAEAAC, struct.pack("<I", scene)),
            (0x00A96520, bytes(4 * 9 * 8)),
            (0x009BB1C8, struct.pack("<i", 300)),
            (0x00A72CD0, struct.pack("<I", STD_TBL_B52)),
            (0x00A72CCC, struct.pack("<I", STD_TBL_B52)),
            (0x00ACA344, struct.pack("<I", 0x40129F00)),
            (0x00ACA334, struct.pack("<I", 0x40129F40)),
            (0x00ACA328, struct.pack("<I", 0x40129F80)),
            (0x40129F00, bytes(64)), (0x40129F40, bytes(64)), (0x40129F80, bytes(64)),
            (0x009BA90C, struct.pack("<I", 0x00A72C18)),
            (0x00AAB404, struct.pack("<I", HEAP52)),
            (HEAP52, struct.pack("<III", 0x40129FE0, 0, 8)),
            (0x40129FE0, struct.pack("<II", BUMP52, 0)),
            (BUMP52, struct.pack("<II", 0, 0x8000) + bytes(0x8000)),
            (FS_BASE_52, bytes(0x20)),
            (0x0078A468, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A468 + 5))),
            (0x0078A5E8, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A5E8 + 5))),
            (0x0078A944, b"\xE9" + struct.pack("<i", NUM_STUB - (0x0078A944 + 5))),
            (0x00AC9D00, bytes(0x400)),
        ]
        dmg, _, _, cap_d = run_extended(
            read, 0x00773AFC, 0,
            [ATTACKER, kind, struct.unpack("<I", struct.pack("<f", base_pwr))[0], HIT_SRC, tid, 0],
            registers={"ecx": TARGET, "fpcw": 0x027F},
            memory=mem,
            capture=[(TARGET + 0x334, 2), (TARGET + 0x30, 4), (HOOK_FLAGS, 4), (POPUP_CNT, 4), (POPUP_VAL, 4)],
            fs_base=FS_BASE_52,
        )
        dmg_cases.append({
            "label": label, "kind": kind, "basePower": base_pwr, "techId": tid,
            "startHp": t_hp, "efr": efr, "eth": eth, "eic": eic, "edk": edk, "elt": elt,
            "atkEid": atk_eid, "atkMst": atk_mst, "shield": shield, "tAction": t_action, "scene": scene,
            "resultDmg": float(dmg),
            "endHp": struct.unpack("<h", cap_d[TARGET + 0x334])[0],
            "stateFlags": struct.unpack("<I", cap_d[TARGET + 0x30])[0],
            "hookFlags": struct.unpack("<I", cap_d[HOOK_FLAGS])[0],
            "popupCount": struct.unpack("<i", cap_d[POPUP_CNT])[0],
            "popupVal": struct.unpack("<i", cap_d[POPUP_VAL])[0],
        })

    write("00773AFC.json", dmg_cases)


def physical_damage_vectors(read):
    # Batch 53: PhysicalDamageCalculator (0x007753B4) & helpers
    TARGET = 0x40120000
    ATTACKER = 0x40122000
    TGT_VT = 0x40124000
    ATK_VT = 0x40125000
    SHIELD_B = 0x40126000
    SHIELD_A = 0x40126200
    ATK_TBL = 0x40126400
    TGT_TBL = 0x40126600
    HIT_SRC = 0x40126800
    WEAPON_OBJ = 0x40126A00
    POPUP_STUB = 0x40127000
    VT_STUB = 0x40127100
    VT_STUB_4 = 0x40127120
    VT_FLASH_1 = 0x40127140
    VT_FLASH_0 = 0x40127160
    VT_LVL_40 = 0x40127180
    POPUP_CNT = 0x40127200
    PKT_CNT = 0x40127204
    HOOK_FLAGS = 0x40127210
    STD_TBL_B53 = 0x40130000
    FS_BASE_53 = 0x4012F000
    HEAP53 = 0x4012A000
    BUMP53 = 0x40140000
    SUBCMD_STUB = 0x40127300
    RAW_STUB = 0x40127340
    LOOKUP_STUB = 0x40127380
    SFX_STUB = 0x401273C0

    popup_stub = b"\xFF\x05" + struct.pack("<I", POPUP_CNT) + b"\x33\xC0\xC3"
    subcmd_stub = b"\xFF\x05" + struct.pack("<I", PKT_CNT) + b"\x33\xC0\xC3"
    raw_stub = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x20\x33\xC0\xC3"
    lookup_stub = b"\x33\xC0\xC3"
    sfx_stub = b"\xC3"

    STUB_FREEZE = 0x40127400
    STUB_SHOCK = 0x40127440
    STUB_RECOIL = 0x40127480
    STUB_CONFUSE = 0x401274C0
    STUB_EXP = 0x40127500
    stub_freeze = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x01\xC2\x04\x00"
    stub_shock = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x02\xC3"
    stub_recoil = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x04\xC2\x04\x00"
    stub_confuse = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x08\xC3"
    stub_exp = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x10\xC2\x04\x00"

    def make_vtable(flash_stub):
        vt = bytearray(0x160)
        for off in range(0, 0x160, 4):
            if off in (52, 200, 212, 216, 232, 236, 304, 308):
                struct.pack_into("<I", vt, off, VT_STUB_4)
            else:
                struct.pack_into("<I", vt, off, VT_STUB)
        struct.pack_into("<I", vt, 52, STUB_EXP)
        struct.pack_into("<I", vt, 56, VT_LVL_40)
        struct.pack_into("<I", vt, 92, flash_stub)
        struct.pack_into("<I", vt, 96, 0x00773AFC)
        struct.pack_into("<I", vt, 188, STUB_CONFUSE)
        struct.pack_into("<I", vt, 200, STUB_FREEZE)
        struct.pack_into("<I", vt, 204, STUB_SHOCK)
        struct.pack_into("<I", vt, 308, STUB_RECOIL)
        return bytes(vt)

    def make_actor(vt_addr, eid, hp, max_hp, tp, max_tp, efr, eth, eic, edk, elt, action_state=0, flags=0, hit_kind=0, rand_word=0x10000000):
        buf = bytearray(0xE40)
        struct.pack_into("<I", buf, 0x00, vt_addr)
        struct.pack_into("<H", buf, 0x1C, eid)
        struct.pack_into("<H", buf, 0x28, 1)
        struct.pack_into("<H", buf, 0x2C, 2)
        struct.pack_into("<I", buf, 0x30, flags)
        struct.pack_into("<i", buf, 0x168, 1)
        struct.pack_into("<I", buf, 0x168 + 8, rand_word)
        struct.pack_into("<I", buf, 0x168 + 12, rand_word)
        struct.pack_into("<H", buf, 0x2D8, 0xFFFF)
        struct.pack_into("<H", buf, 0x2DC, 0xFFFF)
        struct.pack_into("<I", buf, 0x2E8, hit_kind)
        struct.pack_into("<hhhhh", buf, 0x2F6, efr, eth, eic, edk, elt)
        struct.pack_into("<3f", buf, 0x300, 1.0, 2.0, 3.0)
        struct.pack_into("<h", buf, 0x32C, action_state)
        struct.pack_into("<h", buf, 0x2BC, max_hp)
        struct.pack_into("<h", buf, 0x2BE, max_tp)
        struct.pack_into("<h", buf, 0x334, hp)
        struct.pack_into("<h", buf, 0x336, tp)
        return buf

    cases = []
    # (label, spKind, spPwr, tEid, tHp, tAction, aEid, aHp, aTp, aMeseta, aHitKind, wpnSub, efr, eth, edk, tblDark, randWord, diff, battle, opMode, flashZero, missSrc)
    specs = [
        ("draw_gush_enemy", 1, 17, 0x1010, 400, 0, 0, 500, 200, 1000, 0, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("draw_reduced_sword", 1, 25, 0x1010, 500, 0, 0, 500, 200, 1000, 0, 2, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("heart_geist_enemy", 2, 20, 0x1010, 400, 0, 0, 500, 200, 1000, 0, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("heart_android_immune", 2, 20, 0x1010, 400, 0, 0, 500, 200, 1000, 4, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("kings_exp_steal", 3, 25, 0x1010, 400, 0, 0, 500, 200, 1000, 0, 1, 0, 0, 0, 5, 0x10000000, 1, 0, 2, False, False),
        ("kings_boss_immune", 3, 25, 0x1010, 400, 0, 0, 500, 200, 1000, 0, 1, 0, 0, 0, 5, 0x10000000, 1, 0, 2, True, False),
        ("charge_spend_meseta", 4, 0, 0x1010, 400, 0, 0, 500, 200, 500, 0, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("charge_broke_miss", 4, 0, 0x1010, 400, 0, 0, 500, 200, 150, 0, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("spirit_spend_tp", 5, 0, 0x1010, 400, 0, 0, 500, 150, 500, 0, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("berserk_spend_hp", 6, 0, 0x1010, 400, 0, 0, 400, 200, 500, 0, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("blizzard_freeze_proc", 7, 45, 0x1010, 400, 0, 0, 500, 200, 500, 0, 1, 0, 0, 0, 10, 0x05000000, 0, 0, 2, False, False),
        ("arrest_bind_proc", 8, 50, 0x1010, 400, 0, 0, 500, 200, 500, 0, 1, 0, 0, 0, 10, 0x05000000, 0, 0, 2, False, False),
        ("burning_flame_dmg", 9, 4, 0x1010, 500, 0, 0, 500, 200, 500, 0, 1, 20, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("tempest_shock_dmg", 10, 4, 0x1010, 500, 1, 0, 500, 200, 500, 0, 1, 0, 15, 0, 5, 0x05000000, 0, 0, 2, False, False),
        ("hell_dark_kill", 11, 80, 0x1010, 400, 0, 0, 500, 200, 500, 0, 1, 0, 0, 10, 5, 0x10000000, 0, 0, 2, False, False),
        ("chaos_confuse_proc", 12, 60, 0x1010, 400, 0, 0, 500, 200, 500, 0, 1, 0, 0, 0, 10, 0x05000000, 0, 0, 2, False, False),
        ("demons_halve_hp", 13, 75, 0x1010, 400, 0, 0, 500, 200, 500, 0, 5, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, False),
        ("ult_android_gush_boost", 1, 17, 0x1010, 500, 0, 0, 500, 200, 500, 4, 1, 0, 0, 0, 5, 0x10000000, 3, 0, 2, False, False),
        ("miss_hit_flag", 3, 25, 0x1010, 400, 0, 0, 500, 200, 500, 0, 1, 0, 0, 0, 5, 0x10000000, 0, 0, 2, False, True),
    ]

    for (label, sp_kind, sp_pwr, t_eid, t_hp, t_act, a_eid, a_hp, a_tp, a_mes, a_hit_k, wpn_sub, efr, eth, edk, tbl_dark, rand_w, diff, battle, op_mode, flash_zero, miss_src) in specs:
        tbuf = make_actor(TGT_VT, t_eid, t_hp, 500, 300, 300, efr, eth, 10, edk, 10, action_state=t_act, rand_word=rand_w)
        struct.pack_into("<I", tbuf, 0x2B4, TGT_TBL)
        struct.pack_into("<I", tbuf, 0x324, SHIELD_B)

        abuf = make_actor(ATK_VT, a_eid, a_hp, 500, a_tp, 300, 0, 0, 0, 0, 0, action_state=1, hit_kind=a_hit_k, rand_word=rand_w)
        struct.pack_into("<h", abuf, 0x116, sp_kind)
        struct.pack_into("<h", abuf, 0x118, sp_pwr)
        struct.pack_into("<I", abuf, 0x2B4, ATK_TBL)
        struct.pack_into("<I", abuf, 0x324, SHIELD_A)
        struct.pack_into("<I", abuf, 0xDF8 + 6 * 4, WEAPON_OBJ)

        tgt_tbl = bytearray(0x40)
        struct.pack_into("<h", tgt_tbl, 14, tbl_dark)
        struct.pack_into("<i", tgt_tbl, 24, 25)
        struct.pack_into("<i", tgt_tbl, 28, 320)

        atk_tbl = bytearray(0x40)
        struct.pack_into("<i", atk_tbl, 24, 40)
        struct.pack_into("<i", atk_tbl, 32, a_mes)

        shield_b = bytearray(0x20)
        shield_a = bytearray(0x20)
        struct.pack_into("<hh", shield_a, 0, 120, 15)

        weapon_buf = bytearray(0x220)
        weapon_buf[0xF3] = wpn_sub

        hit_s = bytearray(0x30)
        if miss_src:
            struct.pack_into("<I", hit_s, 0x18, 0x06000000)
        struct.pack_into("<3f", hit_s, 0x1C, 5.0, 6.0, 7.0)

        slots_b53 = bytearray(12 * 4)
        struct.pack_into("<I", slots_b53, 0, ATTACKER)

        mem = [
            (TARGET, bytes(tbuf)),
            (ATTACKER, bytes(abuf)),
            (TGT_VT, make_vtable(VT_FLASH_0 if flash_zero else VT_FLASH_1)),
            (ATK_VT, make_vtable(VT_FLASH_1)),
            (TGT_TBL, bytes(tgt_tbl)),
            (ATK_TBL, bytes(atk_tbl)),
            (SHIELD_B, bytes(shield_b)),
            (SHIELD_A, bytes(shield_a)),
            (WEAPON_OBJ, bytes(weapon_buf)),
            (HIT_SRC, bytes(hit_s)),
            (STD_TBL_B53, bytes(152 * 300)),
            (VT_STUB, b"\xC3"),
            (VT_STUB_4, b"\xC2\x04\x00"),
            (VT_FLASH_1, b"\xD9\xE8\xC2\x08\x00"),
            (VT_FLASH_0, b"\xD9\xEE\xC2\x08\x00"),
            (VT_LVL_40, b"\xB8\x28\x00\x00\x00\xC3"),
            (STUB_FREEZE, stub_freeze),
            (STUB_SHOCK, stub_shock),
            (STUB_RECOIL, stub_recoil),
            (STUB_CONFUSE, stub_confuse),
            (STUB_EXP, stub_exp),
            (POPUP_STUB, popup_stub),
            (SUBCMD_STUB, subcmd_stub),
            (RAW_STUB, raw_stub),
            (LOOKUP_STUB, lookup_stub),
            (SFX_STUB, sfx_stub),
            (POPUP_CNT, struct.pack("<i", 0)),
            (PKT_CNT, struct.pack("<i", 0)),
            (HOOK_FLAGS, struct.pack("<I", 0)),
            (0x00A94254, bytes(slots_b53)),
            (0x00AAE16C, struct.pack("<i", 0)),
            (0x00AAFDB8, struct.pack("<i", 0)),
            (0x00A9CD68, struct.pack("<i", diff)),
            (0x00A942C0, struct.pack("<i", battle)),
            (0x00A94290, bytes(8)),
            (0x00AAFC9C, struct.pack("<i", op_mode)),
            (0x00A49510, struct.pack("<i", 0)),
            (0x00A95624, struct.pack("<i", 0)),
            (0x00AAEAAC, struct.pack("<I", 0)),
            (0x00A96520, bytes(4 * 9 * 8)),
            (0x009BB1C8, struct.pack("<i", 300)),
            (0x00A72CD0, struct.pack("<I", STD_TBL_B53)),
            (0x00A72CCC, struct.pack("<I", STD_TBL_B53)),
            (0x00ACA344, struct.pack("<I", 0x4012A400)),
            (0x00ACA334, struct.pack("<I", 0x4012A440)),
            (0x00ACA328, struct.pack("<I", 0x4012A480)),
            (0x4012A400, bytes(64)), (0x4012A440, bytes(64)), (0x4012A480, bytes(64)),
            (0x009BA90C, struct.pack("<I", 0x00A72C18)),
            (0x00AAB404, struct.pack("<I", HEAP53)),
            (HEAP53, struct.pack("<III", 0x4012A500, 0, 8)),
            (0x4012A500, struct.pack("<II", BUMP53, 0)),
            (BUMP53, struct.pack("<II", 0, 0x8000) + bytes(0x8000)),
            (FS_BASE_53, bytes(0x20)),
            (0x0078A468, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A468 + 5))),
            (0x0078A5E8, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A5E8 + 5))),
            (0x0078A944, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A944 + 5))),
            (0x0078AABC, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078AABC + 5))),
            (0x008003E0, b"\xE9" + struct.pack("<i", SUBCMD_STUB - (0x008003E0 + 5))),
            (0x008004FC, b"\xE9" + struct.pack("<i", RAW_STUB - (0x008004FC + 5))),
            (0x0068D5AC, b"\xE9" + struct.pack("<i", LOOKUP_STUB - (0x0068D5AC + 5))),
            (0x0068CB90, b"\xE9" + struct.pack("<i", SFX_STUB - (0x0068CB90 + 5))),
            (0x00AC9D00, bytes(0x400)),
        ]
        dmg, _, _, cap = run_extended(
            read, 0x007753B4, 0,
            [ATTACKER, HIT_SRC],
            registers={"ecx": TARGET, "fpcw": 0x027F},
            memory=mem,
            capture=[
                (TARGET + 0x334, 2), (TARGET + 0x336, 2), (TARGET + 0x30, 4),
                (ATTACKER + 0x334, 2), (ATTACKER + 0x336, 2), (ATK_TBL + 32, 4),
                (HIT_SRC + 0x18, 4), (HOOK_FLAGS, 4), (POPUP_CNT, 4), (PKT_CNT, 4),
            ],
            fs_base=FS_BASE_53,
        )
        cases.append({
            "label": label, "specialKind": sp_kind, "specialPower": sp_pwr,
            "targetEid": t_eid, "targetHpStart": t_hp, "targetAction": t_act,
            "attackerEid": a_eid, "attackerHpStart": a_hp, "attackerTpStart": a_tp,
            "attackerMesetaStart": a_mes, "attackerHitKind": a_hit_k,
            "weaponSubType": wpn_sub, "efr": efr, "eth": eth, "edk": edk,
            "tblDark": tbl_dark, "randWord": rand_w, "diff": diff,
            "battle": battle, "opMode": op_mode, "flashZero": flash_zero, "missSrc": miss_src,
            "resultDmg": float(dmg),
            "targetEndHp": struct.unpack("<h", cap[TARGET + 0x334])[0],
            "targetEndTp": struct.unpack("<h", cap[TARGET + 0x336])[0],
            "targetStateFlags": struct.unpack("<I", cap[TARGET + 0x30])[0],
            "attackerEndHp": struct.unpack("<h", cap[ATTACKER + 0x334])[0],
            "attackerEndTp": struct.unpack("<h", cap[ATTACKER + 0x336])[0],
            "attackerEndMeseta": struct.unpack("<i", cap[ATK_TBL + 32])[0],
            "hitSrcFlags": struct.unpack("<I", cap[HIT_SRC + 0x18])[0],
            "hookFlags": struct.unpack("<I", cap[HOOK_FLAGS])[0],
            "popupCount": struct.unpack("<i", cap[POPUP_CNT])[0],
            "pktCount": struct.unpack("<i", cap[PKT_CNT])[0],
        })

    write("007753B4.json", cases)


def physical_attack_and_status_vectors(read):
    # Batch 54: PhysicalDamageCalculator.ApplyPhysicalAttackDamage (0x007732B8) + CombatStatusTicker (0x00777D10..0x007787DC)
    TARGET = 0x40120000
    ATTACKER = 0x40122000
    TGT_VT = 0x40124000
    SHIELD_B = 0x40126000
    SHIELD_A = 0x40126200
    WPN_ATP = 0x40126400
    HITBOXES = 0x40126800
    POPUP_STUB = 0x40127000
    VT_STUB = 0x40127100
    VT_STUB_4 = 0x40127120
    SFX_STUB = 0x40127200
    POPUP_CNT = 0x40127300
    POPUP_VAL = 0x40127304
    SFX_CNT = 0x40127308
    SFX_LAST = 0x4012730C
    HOOK_FLAGS = 0x40127310
    STD_TBL = 0x40130000
    HEAP54 = 0x4012A000
    BUMP54 = 0x40140000
    FS_BASE_54 = 0x4012F000

    popup_stub = (
        b"\x0F\xBF\x44\x24\x10" +                          # movsx eax, word [esp+0x10] (value)
        b"\xA3" + struct.pack("<I", POPUP_VAL) +
        b"\xFF\x05" + struct.pack("<I", POPUP_CNT) +
        b"\x33\xC0\xC3"
    )
    sfx_stub = (
        b"\x8B\x44\x24\x04" +                              # mov eax, [esp+4] (soundId)
        b"\xA3" + struct.pack("<I", SFX_LAST) +
        b"\xFF\x05" + struct.pack("<I", SFX_CNT) +
        b"\x33\xC0\xC3"
    )
    STUB_RECOIL = 0x40127400
    STUB_POSTHIT = 0x40127420
    STUB_CURE = 0x40127440
    STUB_BUFF = 0x40127460
    stub_recoil = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x04\xC2\x04\x00"
    stub_posthit = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x01\xC2\x04\x00"
    stub_cure = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x08\xC3"
    stub_buff = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x10\xC3"

    vt = bytearray(0x160)
    for off in range(0, 0x160, 4):
        struct.pack_into("<I", vt, off, VT_STUB_4 if off in (212, 216, 232, 236, 304, 308) else VT_STUB)
    struct.pack_into("<I", vt, 208, STUB_CURE)
    for off in (284, 288, 292, 296):
        struct.pack_into("<I", vt, off, STUB_BUFF)
    struct.pack_into("<I", vt, 304, STUB_POSTHIT)
    struct.pack_into("<I", vt, 308, STUB_RECOIL)

    atk_cases = []
    # (label, tEid, tHp, tDfp, tAct, tFlags, tHitKind, shDodge, comboMul, aEid, atpMin, atpRng, wpnAtp, luck, attrK, attrPct, elemF, rFire, hbs, rand1, rand2, battle)
    atk_specs = [
        ("normal_hit_native_bonus", 0x1010, 500, 100, 0, 0, 1, 0, 1.0, 0, 400, 50, 200, 10, 1, 45, 50, 20, [(0x04000000, 1.0, 2.0, 3.0, 0.0)], 0x80000000, 0x80000000, 0),
        ("heavy_crit_multi_hitbox", 0x1010, 600, 80, 0, 0, 4, 0, 1.89, 0, 500, 40, 300, 80, 3, 50, 0, 0, [(0x04000000, 1.0, 0.0, 0.0, 0.0), (0x04000000, 2.0, 0.0, 0.0, 15.0)], 0x20000000, 0x10000000, 0),
        ("shield_physical_dodge", 0, 400, 120, 1, 0, 0, 80, 1.0, 0x1010, 300, 20, 100, 10, 0, 0, 0, 0, [(0x04000000, 1.0, 2.0, 3.0, 0.0)], 0x10000000, 0x10000000, 0),
        ("enemy_vs_player_recoil", 0, 400, 100, 1, 0, 0, 0, 1.0, 0x1010, 350, 50, 150, 25, 0, 0, 0, 0, [(0x04000000, 4.0, 5.0, 6.0, 0.0)], 0x40000000, 0x80000000, 0),
        ("zero_dmg_guarded_miss", 0x1010, 400, 900, 0, 0, 2, 0, 1.0, 0, 100, 10, 50, 10, 0, 0, 0, 0, [(0x04000000, 1.0, 2.0, 3.0, 0.0)], 0x10000000, 0x10000000, 0),
        ("state_miss_early_exit", 0x1010, 400, 50, 0, 0x04000000, 1, 0, 1.0, 0, 400, 20, 100, 10, 0, 0, 0, 0, [(0x04000000, 1.0, 2.0, 3.0, 0.0)], 0x10000000, 0x10000000, 0),
    ]

    for (label, t_eid, t_hp, t_dfp, t_act, t_flags, t_hit_k, sh_dodge, combo_mul, a_eid, atp_min, atp_rng, wpn_atp, luck, attr_k, attr_pct, elem_f, r_fire, hbs, rand1, rand2, battle) in atk_specs:
        tbuf = bytearray(0x940)
        struct.pack_into("<I", tbuf, 0x00, TGT_VT)
        struct.pack_into("<H", tbuf, 0x1C, t_eid)
        struct.pack_into("<I", tbuf, 0x30, t_flags)
        struct.pack_into("<i", tbuf, 0x168, 1)
        struct.pack_into("<I", tbuf, 0x168 + 12, rand1)
        struct.pack_into("<I", tbuf, 0x168 + 16, rand2)
        struct.pack_into("<I", tbuf, 0x168 + 20, rand2)
        struct.pack_into("<h", tbuf, 0x2D2, t_dfp)
        struct.pack_into("<H", tbuf, 0x2D8, 0xFFFF)
        struct.pack_into("<H", tbuf, 0x2DC, 0xFFFF)
        struct.pack_into("<I", tbuf, 0x2E8, t_hit_k)
        struct.pack_into("<hhhhh", tbuf, 0x2F6, r_fire, 0, 0, 0, 0)
        struct.pack_into("<3f", tbuf, 0x300, 1.0, 2.0, 3.0)
        struct.pack_into("<I", tbuf, 0x324, SHIELD_B)
        struct.pack_into("<h", tbuf, 0x32C, t_act)
        struct.pack_into("<h", tbuf, 0x2BC, 600)
        struct.pack_into("<h", tbuf, 0x334, t_hp)
        struct.pack_into("<I", tbuf, 0xA4, HITBOXES)
        struct.pack_into("<i", tbuf, 0xA8, len(hbs))

        hb_buf = bytearray(max(1, len(hbs)) * 44)
        for idx, (hf, hx, hy, hz, hdef) in enumerate(hbs):
            off = idx * 44
            struct.pack_into("<I3ff", hb_buf, off + 24, hf, hx, hy, hz, hdef)

        abuf = bytearray(0x940)
        struct.pack_into("<I", abuf, 0x00, TGT_VT)
        struct.pack_into("<H", abuf, 0x1C, a_eid)
        struct.pack_into("<Bb", abuf, 272, attr_k, attr_pct)
        struct.pack_into("<h", abuf, 716, atp_min)
        struct.pack_into("<h", abuf, 718, atp_rng)
        struct.pack_into("<h", abuf, 726, luck)
        struct.pack_into("<h", abuf, 748, elem_f)
        struct.pack_into("<I", abuf, 796, WPN_ATP)
        struct.pack_into("<I", abuf, 0x324, SHIELD_A)
        struct.pack_into("<h", abuf, 0x32C, 1 if a_eid < 0x1000 else 0)

        shield_b = bytearray(0x20)
        struct.pack_into("<h", shield_b, 10, sh_dodge)
        tgt_tbl = bytearray(0x40)
        struct.pack_into("<i", tgt_tbl, 24, 15)
        struct.pack_into("<I", tbuf, 0x2B4, 0x40126600)

        mem = [
            (TARGET, bytes(tbuf)),
            (ATTACKER, bytes(abuf)),
            (TGT_VT, bytes(vt)),
            (SHIELD_B, bytes(shield_b)),
            (SHIELD_A, bytes(0x20)),
            (0x40126600, bytes(tgt_tbl)),
            (WPN_ATP, struct.pack("<h", wpn_atp)),
            (HITBOXES, bytes(hb_buf)),
            (STD_TBL, bytes(152 * 300)),
            (VT_STUB, b"\xC3"),
            (VT_STUB_4, b"\xC2\x04\x00"),
            (STUB_RECOIL, stub_recoil),
            (STUB_POSTHIT, stub_posthit),
            (STUB_CURE, stub_cure),
            (STUB_BUFF, stub_buff),
            (POPUP_STUB, popup_stub),
            (SFX_STUB, sfx_stub),
            (POPUP_CNT, struct.pack("<i", 0)),
            (POPUP_VAL, struct.pack("<i", -1)),
            (SFX_CNT, struct.pack("<i", 0)),
            (SFX_LAST, struct.pack("<i", -1)),
            (HOOK_FLAGS, struct.pack("<I", 0)),
            (0x00A94254, bytes(12 * 4)),
            (0x00AAE16C, struct.pack("<i", 0)),
            (0x00AAFDB8, struct.pack("<i", 0)),
            (0x00A9CD68, struct.pack("<i", 0)),
            (0x00A942C0, struct.pack("<i", battle)),
            (0x00A94290, bytes(8)),
            (0x00AAFC9C, struct.pack("<i", 2)),
            (0x00A49510, struct.pack("<i", 0)),
            (0x00A95624, struct.pack("<i", 0)),
            (0x00AAEAAC, struct.pack("<I", 0)),
            (0x00A96520, bytes(4 * 9 * 8)),
            (0x009BB1C8, struct.pack("<i", 300)),
            (0x00A72CD0, struct.pack("<I", STD_TBL)),
            (0x00A72CCC, struct.pack("<I", STD_TBL)),
            (0x00ACA344, struct.pack("<I", 0x4012A400)),
            (0x00ACA334, struct.pack("<I", 0x4012A440)),
            (0x00ACA328, struct.pack("<I", 0x4012A480)),
            (0x4012A400, bytes(64)), (0x4012A440, bytes(64)), (0x4012A480, bytes(64)),
            (0x009BA90C, struct.pack("<I", 0x00A72C18)),
            (0x00AAB404, struct.pack("<I", HEAP54)),
            (HEAP54, struct.pack("<III", 0x4012A500, 0, 8)),
            (0x4012A500, struct.pack("<II", BUMP54, 0)),
            (BUMP54, struct.pack("<II", 0, 0x8000) + bytes(0x8000)),
            (FS_BASE_54, bytes(0x20)),
            (0x0078A5E8, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A5E8 + 5))),
            (0x0078A468, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A468 + 5))),
            (0x0078A944, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A944 + 5))),
            (0x00814298, b"\xE9" + struct.pack("<i", SFX_STUB - (0x00814298 + 5))),
            (0x00AC9D00, bytes(0x400)),
        ]
        dmg, _, _, cap = run_extended(
            read, 0x007732B8, 0,
            [ATTACKER, struct.unpack("<I", struct.pack("<f", combo_mul))[0]],
            registers={"ecx": TARGET, "fpcw": 0x027F},
            memory=mem,
            capture=[(TARGET + 0x334, 2), (TARGET + 0x30, 4), (HITBOXES + 24, 4), (HOOK_FLAGS, 4), (POPUP_CNT, 4), (SFX_CNT, 4), (SFX_LAST, 4)],
            fs_base=FS_BASE_54,
        )
        atk_cases.append({
            "label": label, "targetEid": t_eid, "targetHpStart": t_hp, "targetDfp": t_dfp,
            "targetAction": t_act, "targetFlagsStart": t_flags, "targetHitKind": t_hit_k,
            "shieldDodge": sh_dodge, "comboMul": combo_mul,
            "attackerEid": a_eid, "atpMin": atp_min, "atpRange": atp_rng, "wpnAtp": wpn_atp,
            "luck": luck, "attrKind": attr_k, "attrPct": attr_pct, "elemFire": elem_f, "resistFire": r_fire,
            "hitboxes": [[hf, hx, hy, hz, hdef] for (hf, hx, hy, hz, hdef) in hbs],
            "rand1": rand1, "rand2": rand2, "battle": battle,
            "resultDmg": float(dmg),
            "targetEndHp": struct.unpack("<h", cap[TARGET + 0x334])[0],
            "targetStateFlags": struct.unpack("<I", cap[TARGET + 0x30])[0],
            "hb0Flags": struct.unpack("<I", cap[HITBOXES + 24])[0],
            "hookFlags": struct.unpack("<I", cap[HOOK_FLAGS])[0],
            "popupCount": struct.unpack("<i", cap[POPUP_CNT])[0],
            "sfxCount": struct.unpack("<i", cap[SFX_CNT])[0],
            "sfxLast": struct.unpack("<i", cap[SFX_LAST])[0],
        })

    write("007732B8.json", atk_cases)

    # Status Ticker cases (0x00777D10..0x007787DC)
    status_cases = []
    status_specs = [
        ("sec_paralyze_tick45", 0x00777D10, 0x1010, 0x02, 0, 46, 0.25, 0, 0.0, 0, 0.0, 0, 0.0, 0, 0, 100, 10, 200, 100),
        ("sec_paralyze_expire", 0x00777D10, 0x1010, 0x02, 0, 1, 0.25, 0, 0.0, 0, 0.0, 0, 0.0, 0, 0, 100, 10, 200, 100),
        ("freeze_player_tick", 0x00777F00, 0x0001, 0x08, 0, 0, 0.0, 46, 0.0, 0, 0.0, 0, 0.0, 0, 0, 100, 10, 200, 100),
        ("confuse_tick45", 0x00777FD4, 0x1010, 0x10, 0, 0, 0.0, 46, 0.0, 0, 0.0, 0, 0.0, 0, 0, 100, 10, 200, 100),
        ("slow_expire_evp_restore", 0x007780A8, 0x1010, 0x20, 0, 0, 0.0, 1, 0.5, 0, 0.0, 0, 0.0, 0, 0, 200, 10, 150, 100),
        ("bind_shock_tick45", 0x0077818C, 0x1010, 0x04, 0, 0, 0.0, 46, 0.25, 0, 0.0, 0, 0.0, 0, 0, 100, 10, 200, 100),
        ("shifta_tick45", 0x007782B4, 0x0001, 0x00, 1, 0, 0.0, 0, 0.0, 9, 0.2, 46, 0.0, 0, 0, 100, 10, 200, 100),
        ("shifta_expire_restore", 0x007782B4, 0x1010, 0x00, 0, 0, 0.0, 0, 0.0, 9, 0.2, 1, 0.0, 0, 0, 100, 10, 200, 100),
        ("zalure_expire_restore", 0x00778580, 0x1010, 0x00, 0, 0, 0.0, 0, 0.0, 0, 0.0, 0, -0.3, 12, 1, 100, 10, 200, 150),
        ("cleanup_anti_cure", 0x007787DC, 0x0001, 0x40, 1, 0, 0.0, 0, 0.0, 0, 0.0, 0, 0.0, 0, 0, 100, 10, 200, 100),
        ("cleanup_downed_evp", 0x007787DC, 0x1010, 0x00, 2, 10, 0.5, 5, 0.2, 0, 0.0, 0, 0.0, 0, 0, 200, 10, 180, 100),
    ]
    for (label, fn_addr, eid, flags, act, st2, sc2, st1, sc1, atp_k, atp_sc, atp_t, dfp_sc, dfp_k, dfp_t, b_evp, b_atp_rng, evp0, dfp0) in status_specs:
        tbuf = bytearray(0x940)
        struct.pack_into("<I", tbuf, 0x00, TGT_VT)
        struct.pack_into("<H", tbuf, 0x1C, eid)
        struct.pack_into("<I", tbuf, 0x30, flags)
        struct.pack_into("<3f", tbuf, 0x38, 1.0, 2.0, 3.0)
        struct.pack_into("<3f", tbuf, 0x300, 4.0, 5.0, 6.0)
        struct.pack_into("<Ifi", tbuf, 604, 16, sc2, st2)
        struct.pack_into("<Ifi", tbuf, 616, 2, sc1, st1)
        struct.pack_into("<ifi", tbuf, 628, atp_k, atp_sc, atp_t)
        struct.pack_into("<ifi", tbuf, 640, dfp_k, dfp_sc, dfp_t)
        struct.pack_into("<hhhh", tbuf, 708, 100, b_atp_rng, b_evp, 100)
        struct.pack_into("<hhh", tbuf, 716, 200, 120, evp0)
        struct.pack_into("<h", tbuf, 722, dfp0)
        struct.pack_into("<h", tbuf, 0x32C, act)
        PART_STUB = 0x40127480
        part_stub = b"\xC2\x1C\x00" # sub_6EB52C cleans 0x1C (7 args)
        mem = [
            (TARGET, bytes(tbuf)),
            (TGT_VT, bytes(vt)),
            (STD_TBL, bytes(152 * 300)),
            (VT_STUB, b"\xC3"),
            (VT_STUB_4, b"\xC2\x04\x00"),
            (STUB_CURE, stub_cure),
            (STUB_BUFF, stub_buff),
            (SFX_STUB, sfx_stub),
            (PART_STUB, part_stub),
            (SFX_CNT, struct.pack("<i", 0)),
            (SFX_LAST, struct.pack("<i", -1)),
            (HOOK_FLAGS, struct.pack("<I", 0)),
            (0x009BB1C8, struct.pack("<i", 300)),
            (0x00A72CD0, struct.pack("<I", STD_TBL)),
            (0x00A72CCC, struct.pack("<I", STD_TBL)),
            (0x00ACA344, struct.pack("<I", 0x4012A400)),
            (0x00ACA334, struct.pack("<I", 0x4012A440)),
            (0x00ACA328, struct.pack("<I", 0x4012A480)),
            (0x4012A400, bytes(64)), (0x4012A440, bytes(64)), (0x4012A480, bytes(64)),
            (0x009BA90C, struct.pack("<I", 0x00A72C18)),
            (0x00AAB404, struct.pack("<I", HEAP54)),
            (HEAP54, struct.pack("<III", 0x4012A500, 0, 8)),
            (0x4012A500, struct.pack("<II", BUMP54, 0)),
            (BUMP54, struct.pack("<II", 0, 0x8000) + bytes(0x8000)),
            (FS_BASE_54, bytes(0x20)),
            (0x00814298, b"\xE9" + struct.pack("<i", SFX_STUB - (0x00814298 + 5))),
            (0x006EB52C, b"\xE9" + struct.pack("<i", PART_STUB - (0x006EB52C + 5))),
            (0x00AC9D00, bytes(0x400)),
        ]
        res, _, cap = run(
            read, fn_addr, 0,
            [],
            registers={"ecx": TARGET, "fpcw": 0x027F},
            memory=mem,
            capture=[(TARGET + 0x30, 4), (TARGET + 716, 8), (TARGET + 824, 4), (SFX_CNT, 4), (SFX_LAST, 4), (HOOK_FLAGS, 4)],
            fs_base=FS_BASE_54,
        )
        atp_m_end, atp_r_end, evp_end, dfp_end = struct.unpack("<hhhh", cap[TARGET + 716])
        status_cases.append({
            "label": label, "fn": fn_addr, "eid": eid, "flagsStart": flags, "act": act,
            "st2": st2, "sc2": sc2, "st1": st1, "sc1": sc1,
            "atpKind": atp_k, "atpSc": atp_sc, "atpTimer": atp_t,
            "dfpKind": dfp_k, "dfpSc": dfp_sc, "dfpTimer": dfp_t,
            "baseEvp": b_evp, "baseAtpRange": b_atp_rng, "evpStart": evp0, "dfpStart": dfp0,
            "result": res,
            "flagsEnd": struct.unpack("<I", cap[TARGET + 0x30])[0],
            "atpMinEnd": atp_m_end, "atpRangeEnd": atp_r_end, "evpEnd": evp_end, "dfpEnd": dfp_end,
            "sfxCount": struct.unpack("<i", cap[SFX_CNT])[0],
            "sfxLast": struct.unpack("<i", cap[SFX_LAST])[0],
            "hookFlags": struct.unpack("<I", cap[HOOK_FLAGS])[0],
        })

    write("00777D10.json", status_cases)


def combat_targeting_and_poison_vectors(read):
    # Batch 55: Accuracy checks (0x007730EC, 0x00777664), Hitbox targeting (0x00772C08, 0x00772E60, 0x0077758C, 0x007775EC), Poison tick (0x00777BC8)
    TARGET = 0x40120000
    ATTACKER = 0x40122000
    TGT_VT = 0x40124000
    SHIELD_A = 0x40126200
    WPN_BLK = 0x40126400
    HITBOXES = 0x40126800
    POPUP_STUB = 0x40127000
    VT_STUB = 0x40127100
    VT_STUB_12 = 0x40127110
    VT_STUB_8 = 0x40127120
    SFX_STUB = 0x40127200
    POPUP_CNT = 0x40127300
    SFX_CNT = 0x40127304
    SFX_LAST = 0x40127308
    HOOK_FLAGS = 0x40127310
    STD_TBL = 0x40130000
    HEAP55 = 0x4012A000
    BUMP55 = 0x40140000
    FS_BASE_55 = 0x4012F000
    MTX_STACK = 0x40150000

    popup_stub = b"\xFF\x05" + struct.pack("<I", POPUP_CNT) + b"\x33\xC0\xC3"
    sfx_stub = b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", SFX_LAST) + b"\xFF\x05" + struct.pack("<I", SFX_CNT) + b"\x33\xC0\xC3"
    STUB_108 = 0x40127400
    STUB_112 = 0x40127420
    STUB_116 = 0x40127440
    stub_108 = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x01\xB8\x01\x00\x00\x00\xC2\x0C\x00"
    stub_112 = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x02\xB8\x01\x00\x00\x00\xC2\x0C\x00"
    stub_116 = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x04\xB8\x01\x00\x00\x00\xC2\x08\x00"

    vt = bytearray(0x160)
    for off in range(0, 0x160, 4):
        struct.pack_into("<I", vt, off, VT_STUB)
    struct.pack_into("<I", vt, 108, STUB_108)
    struct.pack_into("<I", vt, 112, STUB_112)
    struct.pack_into("<I", vt, 116, STUB_116)

    cases = []
    # Accuracy cases (0x007730EC & 0x00777664)
    for label, fn_addr, ata, ata_scale, evp, dist_x, sh_pen, rand_w in [
        ("acc_hit_close", 0x007730EC, 200, 1.3, 150, 5.0, 0, 0x40000000),
        ("acc_miss_far_evp", 0x007730EC, 100, 1.0, 450, 120.0, 0, 0x80000000),
        ("acc_ignore_range_pen", 0x007730EC, 150, 1.0, 200, 250.0, 1, 0x40000000),
        ("simple_acc_hit", 0x00777664, 220, 1.0, 150, 0.0, 0, 0x40000000),
        ("simple_acc_miss", 0x00777664, 120, 1.0, 650, 0.0, 0, 0x40000000),
    ]:
        tbuf = bytearray(0x940)
        struct.pack_into("<I", tbuf, 0x00, TGT_VT)
        struct.pack_into("<H", tbuf, 0x1C, 0x1010)
        struct.pack_into("<i", tbuf, 0x168, 1)
        struct.pack_into("<I", tbuf, 0x168 + 12, rand_w)
        struct.pack_into("<h", tbuf, 720, evp)
        struct.pack_into("<H", tbuf, 0x2D8, 0xFFFF)

        abuf = bytearray(0x940)
        struct.pack_into("<H", abuf, 0x1C, 0)
        struct.pack_into("<3f", abuf, 56, 0.0, 0.0, 0.0)
        struct.pack_into("<h", abuf, 724, ata)
        struct.pack_into("<I", abuf, 804, SHIELD_A)
        sh_a = bytearray(0x20)
        struct.pack_into("<h", sh_a, 6, sh_pen)
        hb_buf = bytearray(44)
        struct.pack_into("<3f", hb_buf, 28, dist_x, 0.0, 0.0)

        mem = [
            (TARGET, bytes(tbuf)), (ATTACKER, bytes(abuf)), (TGT_VT, bytes(vt)),
            (SHIELD_A, bytes(sh_a)), (HITBOXES, bytes(hb_buf)),
            (POPUP_STUB, popup_stub), (POPUP_CNT, struct.pack("<i", 0)), (HOOK_FLAGS, struct.pack("<I", 0)),
            (VT_STUB, b"\xC3"), (STUB_108, stub_108), (STUB_112, stub_112), (STUB_116, stub_116),
            (0x00AAEAAC, struct.pack("<I", 0)), (0x00AAB384, struct.pack("<i", 0)), (0x00A942C0, struct.pack("<i", 0)), (0x00A94254, bytes(48)),
            (0x0078A468, b"\xE9" + struct.pack("<i", POPUP_STUB - (0x0078A468 + 5))),
            (FS_BASE_55, bytes(0x20)),
        ]
        args = [ATTACKER, HITBOXES, 0, struct.unpack("<I", struct.pack("<f", ata_scale))[0]] if fn_addr == 0x007730EC else [ATTACKER, struct.unpack("<I", struct.pack("<f", ata_scale))[0]]
        res, _, cap = run(read, fn_addr, 0, args, registers={"ecx": TARGET, "fpcw": 0x027F}, memory=mem,
                          capture=[(TARGET + 0x30, 4), (TARGET + 736, 4), (HITBOXES + 24, 4), (POPUP_CNT, 4)], fs_base=FS_BASE_55)
        cases.append({
            "kind": "acc", "label": label, "fn": fn_addr, "ata": ata, "ataScale": ata_scale,
            "evp": evp, "distX": dist_x, "shPen": sh_pen, "randW": rand_w,
            "result": res, "flagsEnd": struct.unpack("<I", cap[TARGET + 0x30])[0],
            "hitReactEnd": struct.unpack("<I", cap[TARGET + 736])[0],
            "hb0Flags": struct.unpack("<I", cap[HITBOXES + 24])[0],
            "popupCount": struct.unpack("<i", cap[POPUP_CNT])[0],
        })

    # Cone targeting cases (0x00772C08, 0x00772E60) & hitbox wrappers (0x0077758C, 0x007775EC)
    for label, fn_addr, t_yaw, a_yaw, tgt_pos, local_pos, hb_rad, wpn_range, wpn_cone in [
        ("cone_find_in_front", 0x00772C08, 0, 0, (0.0, 0.0, 10.0), (0.0, 0.0, 0.0), 5.0, 15.0, 8192),
        ("cone_find_behind_miss", 0x00772C08, 0, 0, (0.0, 0.0, -20.0), (0.0, 0.0, 0.0), 5.0, 15.0, 4096),
        ("cone_trigger_confirm", 0x00772E60, 0x4000, 0x4000, (12.0, 0.0, 0.0), (0.0, 0.0, 2.0), 5.0, 16.0, 8192),
        ("wrap_eval_hitbox", 0x0077758C, 0, 0, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0), 5.0, 10.0, 4096),
        ("wrap_mark_struck", 0x007775EC, 0, 0, (0.0, 0.0, 0.0), (0.0, 0.0, 0.0), 5.0, 10.0, 4096),
    ]:
        tbuf = bytearray(0x940)
        struct.pack_into("<I", tbuf, 0x00, TGT_VT)
        struct.pack_into("<H", tbuf, 0x1C, 0x1010)
        struct.pack_into("<3f", tbuf, 56, *tgt_pos)
        struct.pack_into("<i", tbuf, 96, t_yaw)
        struct.pack_into("<I", tbuf, 164, HITBOXES)
        struct.pack_into("<i", tbuf, 168, 1)
        hb_buf = bytearray(44)
        struct.pack_into("<3ff", hb_buf, 0, *local_pos, hb_rad)
        abuf = bytearray(0x940)
        struct.pack_into("<3f", abuf, 56, 0.0, 0.0, 0.0)
        struct.pack_into("<i", abuf, 96, a_yaw)
        struct.pack_into("<I", abuf, 796, WPN_BLK)
        wpn_blk = bytearray(16)
        struct.pack_into("<fi", wpn_blk, 8, wpn_range, wpn_cone)
        mem = [
            (TARGET, bytes(tbuf)), (ATTACKER, bytes(abuf)), (TGT_VT, bytes(vt)),
            (WPN_BLK, bytes(wpn_blk)), (HITBOXES, bytes(hb_buf)),
            (VT_STUB, b"\xC3"), (STUB_108, stub_108), (STUB_112, stub_112), (STUB_116, stub_116),
            (HOOK_FLAGS, struct.pack("<I", 0)),
            (0x00A9A000, struct.pack("<I", 0)),
            (0x00AC9D00, bytes(0x400)),
            (MTX_STACK, bytes(512)),
            (0x00AF0328, struct.pack("<I", MTX_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (0x00AEB400, bytes(0x200)),
            (FS_BASE_55, bytes(0x20)),
        ]
        # Build stack per calling convention (__fastcall vs __thiscall)
        if fn_addr == 0x00772C08:
            res, _, cap = run(read, fn_addr, 0, [ATTACKER], registers={"ecx": TARGET, "edx": 0, "fpcw": 0x027F}, memory=mem,
                              capture=[(HOOK_FLAGS, 4), (HITBOXES + 24, 4), (TARGET + 736, 4)], fs_base=FS_BASE_55)
        elif fn_addr == 0x00772E60:
            res, _, cap = run(read, fn_addr, 0, [ATTACKER, 0], registers={"ecx": TARGET, "edx": 0, "fpcw": 0x027F}, memory=mem,
                              capture=[(HOOK_FLAGS, 4), (HITBOXES + 24, 4), (TARGET + 736, 4)], fs_base=FS_BASE_55)
        else:
            res, _, cap = run(read, fn_addr, 0, [ATTACKER, 0, 0], registers={"ecx": TARGET, "fpcw": 0x027F}, memory=mem,
                              capture=[(HOOK_FLAGS, 4), (HITBOXES + 24, 4), (TARGET + 736, 4)], fs_base=FS_BASE_55)
        cases.append({
            "kind": "cone", "label": label, "fn": fn_addr,
            "tYaw": t_yaw, "aYaw": a_yaw, "tgtPos": list(tgt_pos), "localPos": list(local_pos),
            "hbRad": hb_rad, "wpnRange": wpn_range, "wpnCone": wpn_cone,
            "result": struct.unpack("<i", struct.pack("<I", res))[0],
            "hookFlags": struct.unpack("<I", cap[HOOK_FLAGS])[0],
            "hb0Flags": struct.unpack("<I", cap[HITBOXES + 24])[0],
            "hitReactEnd": struct.unpack("<I", cap[TARGET + 736])[0],
        })

    # Poison cases (0x00777BC8)
    for label, hp, timer, diff in [
        ("poison_wait_tick", 500, 10, 0),
        ("poison_tick_45_dmg", 500, 44, 3),
        ("poison_floor_1hp", 3, 44, 3),
    ]:
        tbuf = bytearray(0x940)
        struct.pack_into("<I", tbuf, 0x00, TGT_VT)
        struct.pack_into("<H", tbuf, 0x1C, 0x0001)
        struct.pack_into("<I", tbuf, 0x30, 1)
        struct.pack_into("<3f", tbuf, 56, 1.0, 2.0, 3.0)
        struct.pack_into("<i", tbuf, 612, timer)
        struct.pack_into("<h", tbuf, 0x2BC, 500)
        struct.pack_into("<3f", tbuf, 0x300, 4.0, 5.0, 6.0)
        struct.pack_into("<h", tbuf, 0x334, hp)
        mem = [
            (TARGET, bytes(tbuf)), (TGT_VT, bytes(vt)), (STD_TBL, bytes(152 * 300)), (VT_STUB, b"\xC3"),
            (SFX_STUB, sfx_stub), (SFX_CNT, struct.pack("<i", 0)), (SFX_LAST, struct.pack("<i", -1)),
            (0x00A9CD68, struct.pack("<i", diff)), (0x009BB1C8, struct.pack("<i", 300)),
            (0x00A72CD0, struct.pack("<I", STD_TBL)), (0x00A72CCC, struct.pack("<I", STD_TBL)),
            (0x00ACA344, struct.pack("<I", 0x4012A400)), (0x4012A400, bytes(64)),
            (0x009BA90C, struct.pack("<I", 0x00A72C18)),
            (0x00AAB404, struct.pack("<I", HEAP55)),
            (HEAP55, struct.pack("<III", 0x4012A500, 0, 8)),
            (0x4012A500, struct.pack("<II", BUMP55, 0)),
            (BUMP55, struct.pack("<II", 0, 0x8000) + bytes(0x8000)),
            (FS_BASE_55, bytes(0x20)),
            (0x00814298, b"\xE9" + struct.pack("<i", SFX_STUB - (0x00814298 + 5))),
            (0x00AC9D00, bytes(0x400)),
        ]
        res, _, cap = run(read, 0x00777BC8, 0, [], registers={"ecx": TARGET, "fpcw": 0x027F}, memory=mem,
                          capture=[(TARGET + 0x334, 2), (TARGET + 612, 4), (SFX_CNT, 4), (SFX_LAST, 4)], fs_base=FS_BASE_55)
        cases.append({
            "kind": "poison", "label": label, "hpStart": hp, "timerStart": timer, "diff": diff,
            "result": res, "hpEnd": struct.unpack("<h", cap[TARGET + 0x334])[0],
            "timerEnd": struct.unpack("<i", cap[TARGET + 612])[0],
            "sfxCount": struct.unpack("<i", cap[SFX_CNT])[0],
            "sfxLast": struct.unpack("<i", cap[SFX_LAST])[0],
        })

    write("007730EC.json", cases)


def locomotion_and_hud_queue_vectors(read):
    # Batch 56: CombatHudQueue (0x0077A6EC, 0x0077A70C, 0x0077A9C4) + CombatActorLocomotion (0x00772358, 0x00772B44, 0x007774A0, 0x007776D0..0x0077776C, 0x00782868)
    TARGET = 0x40120000
    ATTACKER = 0x40122000
    TGT_TBL = 0x40126600
    FLOOR_STUB = 0x40127000
    FLOOR_OUT = 0x40127100
    WEIGHTS = 0x40127200
    HUD_BUF = 0x40127400
    HUD_EXT = 0x40128000
    HUD_CMP = 0x4012A000
    HEAP56 = 0x4012B000
    BUMP56 = 0x40140000
    FS_BASE_56 = 0x4012F000

    # Floor probe stub (sub_7B4C58 __thiscall (outPos, mask)): writes Y = 2.0f into [arg1+4] if [FLOOR_OUT] == 1, ret 8
    floor_stub = (
        b"\x8B\x4C\x24\x04" +
        b"\xA1" + struct.pack("<I", FLOOR_OUT) +
        b"\x85\xC0\x74\x07" +
        b"\xC7\x41\x04" + struct.pack("<f", 2.0) +
        b"\xC2\x08\x00"
    )

    cases = []

    # 1) TurnTowardDestination (0x00772358)
    for label, yaw0, pos, dst, step in [
        ("turn_left_limited", 0, (0.0, 0.0, 0.0), (10.0, 0.0, 10.0), 2048),
        ("turn_snap_exact", 0x2000, (0.0, 0.0, 0.0), (0.0, 0.0, 10.0), 0x4000),
    ]:
        tbuf = bytearray(0x940)
        struct.pack_into("<3f", tbuf, 56, *pos)
        struct.pack_into("<i", tbuf, 96, yaw0)
        struct.pack_into("<3f", tbuf, 676, *dst)
        res, _, cap = run(read, 0x00772358, 0, [step], registers={"ecx": TARGET, "fpcw": 0x027F},
                          memory=[(TARGET, bytes(tbuf)), (FS_BASE_56, bytes(0x20))],
                          capture=[(TARGET + 96, 4)], fs_base=FS_BASE_56)
        cases.append({
            "kind": "turn", "label": label, "yawStart": yaw0, "pos": list(pos), "dst": list(dst), "step": step,
            "result": res, "yawEnd": struct.unpack("<i", cap[TARGET + 96])[0],
        })

    # 2) UpdateGravityAndGroundClamp (0x00772B44)
    for label, pos, vy, hover, has_floor in [
        ("gravity_falling_air", (1.0, 10.0, 3.0), -0.5, 0.5, 1),
        ("gravity_land_clamp", (1.0, 2.3, 3.0), -0.5, 0.5, 1),
        ("gravity_no_floor", (1.0, 5.0, 3.0), -0.5, 0.5, 0),
    ]:
        tbuf = bytearray(0x940)
        struct.pack_into("<I", tbuf, 0x30, 0x800000 if has_floor == 0 else 0)
        struct.pack_into("<3f", tbuf, 56, *pos)
        struct.pack_into("<f", tbuf, 784, vy)
        mem = [
            (TARGET, bytes(tbuf)), (FLOOR_STUB, floor_stub), (FLOOR_OUT, struct.pack("<i", has_floor)),
            (0x007B4C58, b"\xE9" + struct.pack("<i", FLOOR_STUB - (0x007B4C58 + 5))),
            (FS_BASE_56, bytes(0x20)),
        ]
        res, _, cap = run(read, 0x00772B44, 0, [struct.unpack("<I", struct.pack("<f", hover))[0], 0],
                          registers={"ecx": TARGET, "fpcw": 0x027F}, memory=mem,
                          capture=[(TARGET + 0x30, 4), (TARGET + 60, 4), (TARGET + 784, 4)], fs_base=FS_BASE_56)
        cases.append({
            "kind": "gravity", "label": label, "pos": list(pos), "vyStart": vy, "hover": hover, "hasFloor": has_floor,
            "result": res, "flagsEnd": struct.unpack("<I", cap[TARGET + 0x30])[0],
            "yEnd": struct.unpack("<f", cap[TARGET + 60])[0],
            "vyEnd": struct.unpack("<f", cap[TARGET + 784])[0],
        })

    # 3) ApplyKnockbackImpulse (0x007774A0) & NormalizeSafe (0x00782868)
    for label, tpos, apos, kres in [
        ("knockback_standard", (0.0, 0.0, 0.0), (3.0, 0.0, 4.0), 5.0),
        ("knockback_high_resist", (0.0, 0.0, 0.0), (0.0, 0.0, 10.0), 25.0),
    ]:
        tbuf = bytearray(0x940)
        struct.pack_into("<3f", tbuf, 56, *tpos)
        struct.pack_into("<I", tbuf, 692, TGT_TBL)
        abuf = bytearray(0x940)
        struct.pack_into("<3f", abuf, 56, *apos)
        tgt_tbl = bytearray(0x40)
        struct.pack_into("<f", tgt_tbl, 20, kres)
        _, _, cap = run(read, 0x007774A0, 0, [ATTACKER, 0], registers={"ecx": TARGET, "fpcw": 0x027F},
                        memory=[(TARGET, bytes(tbuf)), (ATTACKER, bytes(abuf)), (TGT_TBL, bytes(tgt_tbl)), (FS_BASE_56, bytes(0x20))],
                        capture=[(TARGET + 780, 12)], fs_base=FS_BASE_56)
        vx, vy, vz = struct.unpack("<3f", cap[TARGET + 780])
        cases.append({
            "kind": "knockback", "label": label, "tPos": list(tpos), "aPos": list(apos), "kRes": kres,
            "vx": vx, "vz": vz,
        })

    # 4) SelectWeightedRandomIndex (0x0077776C)
    for label, weights, rand_w in [
        ("weighted_pick_mid", [10, 30, 60, -1], 0x40000000),
        ("weighted_pick_last", [10, 30, 60, -1], 0xE0000000),
    ]:
        tbuf = bytearray(0x940)
        struct.pack_into("<i", tbuf, 0x168, 1)
        struct.pack_into("<I", tbuf, 0x168 + 12, rand_w)
        NEW_STUB = 0x40127300
        FREE_STUB = 0x40127320
        mem = [
            (TARGET, bytes(tbuf)),
            (WEIGHTS, struct.pack(f"<{len(weights)}i", *weights)),
            (0x4012B200, bytes(0x200)),
            (NEW_STUB, b"\xB8" + struct.pack("<I", 0x4012B200) + b"\xC3"),
            (FREE_STUB, b"\xC3"),
            (0x008581C5, b"\xE9" + struct.pack("<i", NEW_STUB - (0x008581C5 + 5))),
            (0x00857E98, b"\xE9" + struct.pack("<i", FREE_STUB - (0x00857E98 + 5))),
            (FS_BASE_56, bytes(0x20)),
        ]
        res, _, _ = run(read, 0x0077776C, 0, [WEIGHTS], registers={"ecx": TARGET, "fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_56)
        cases.append({"kind": "weighted", "label": label, "weights": weights, "randW": rand_w, "result": res})

    # 5) CombatHudQueue (0x0077A70C & 0x0077A9C4)
    for label, fn_addr, slot in [
        ("hud_compact_ok", 0x0077A70C, 3),
        ("hud_extended_ok", 0x0077A9C4, 5),
        ("hud_full_reject", 0x0077A70C, 96),
    ]:
        payload = bytearray(48)
        struct.pack_into("<HHHHHHHHIIII", payload, 0, 10, 20, 30, 40, 50, 60, 70, 80, 0x11223344, 0x55667788, 0x99AABBCC, 0xDDEEFF00)
        mem = [
            (HUD_BUF, bytes(payload)), (HUD_EXT, bytes(96 * 48)), (HUD_CMP, bytes(96 * 36)),
            (0x00A9B1BC, struct.pack("<i", slot)),
            (0x00A9B1C0, struct.pack("<i", 0)),
            (0x00A9B1D8, struct.pack("<I", HUD_EXT)),
            (0x00A9B1DC, struct.pack("<I", HUD_CMP)),
            (FS_BASE_56, bytes(0x20)),
        ]
        res, _, cap = run(read, fn_addr, 0, [HUD_BUF], registers={"fpcw": 0x027F}, memory=mem,
                          capture=[(0x00A9B1C0, 4), (HUD_CMP + 36 * min(slot, 95), 36), (HUD_EXT + 48 * min(slot, 95), 48)],
                          fs_base=FS_BASE_56)
        cases.append({
            "kind": "hud", "label": label, "fn": fn_addr, "slot": slot,
            "result": 1 if res != 0 else 0,
            "pendingFlag": struct.unpack("<i", cap[0x00A9B1C0])[0],
        })

    write("0077776C.json", cases)


def actor_navigation_vectors(read):
    # Batch 57: Actor Navigation AI (0x00771C8C..0x00772AA0)
    ACTOR = 0x40120000
    TGT_VT = 0x40124000
    COL_OBJ = 0x40126400
    FLOOR_STUB = 0x40127000
    WALL_STUB = 0x40127100
    SEG_STUB = 0x40127200
    VT_STUB = 0x40127300
    VT_STUB_8 = 0x40127320
    STUB_68 = 0x40127400
    STUB_72 = 0x40127420
    STUB_76 = 0x40127440
    HOOK_FLAGS = 0x40127500
    FLOOR_RET = 0x40127510
    WALL_RET = 0x40127514
    SEG_RET = 0x40127518
    MTX_STACK = 0x40150000
    FS_BASE_57 = 0x4012F000

    # sub_7B4C58 __thiscall (outVec3, mask) -> sets Y = 2.0f if FLOOR_RET != 0, ret 8
    floor_stub = (
        b"\x8B\x4C\x24\x04" +
        b"\xA1" + struct.pack("<I", FLOOR_RET) +
        b"\x85\xC0\x74\x07" +
        b"\xC7\x41\x04" + struct.pack("<f", 2.0) +
        b"\xC2\x08\x00"
    )
    # sub_780D3C __cdecl (start, end) -> returns [WALL_RET]
    wall_stub = b"\xA1" + struct.pack("<I", WALL_RET) + b"\xC3"
    # sub_77FFFC __cdecl (start, end, mask) -> returns [SEG_RET]
    seg_stub = b"\xA1" + struct.pack("<I", SEG_RET) + b"\xC3"

    stub_68 = b"\x33\xC0\xC2\x04\x00"                                               # returns false (0)
    stub_72 = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x02\xC2\x08\x00"     # sets bit 2, ret 8
    stub_76 = b"\x83\x0D" + struct.pack("<I", HOOK_FLAGS) + b"\x04\xC3"             # sets bit 4, ret

    vt = bytearray(0x120)
    for off in range(0, 0x120, 4):
        struct.pack_into("<I", vt, off, VT_STUB)
    struct.pack_into("<I", vt, 68, STUB_68)
    struct.pack_into("<I", vt, 72, STUB_72)
    struct.pack_into("<I", vt, 76, STUB_76)

    cases = []
    # (label, fn_addr, args_mode, pos, hitOrigin, startPos, targetPos, homePos, speed, radOrX, randZ, turnStep, wallBlk, segBlk, colRad)
    specs = [
        ("validate_nav_ok", 0x00771C8C, "validate", (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 0, 0), 0.0, 0.0, 0.0, 0, 0, 0, 2.0),
        ("validate_nav_wall_blocked", 0x00771C8C, "validate", (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 0, 0), 0.0, 0.0, 0.0, 0, 1, 0, 2.0),
        ("blocked_segment_far_clamp", 0x00771E14, "wallchk", (0, 0, 0), (10, 0, 10), (0, 0, 0), (0, 0, 0), (0, 0, 0), 0.0, 0.0, 0.0, 0, 1, 0, 0.0),
        ("steer_velocity_diag", 0x00771F5C, "steer", (0, 0, 0), (0, 0, 0), (0, 0, 0), (10, 0, 10), (0, 0, 0), 4.0, 0.0, 0.0, 0, 0, 0, 0.0),
        ("wander_pick_new", 0x00772054, "wander", (0, 2, 0), (0, 2, 0), (0, 2, 1), (0, 2, 1), (5, 2, 5), 0.0, 5.0, 12.0, 2048, 0, 0, 0.0),
        ("wander_step_existing", 0x00772054, "wander", (0, 2, 0), (0, 2, 0), (0, 2, 20), (0, 2, 20), (5, 2, 5), 0.0, 5.0, 12.0, 2048, 0, 0, 0.0),
        ("retreat_sidestep_ok", 0x0077246C, "retreat", (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 0, 0), 0.0, 0.0, 0.0, 0, 0, 0, 0.0),
        ("dash_toward_target_ok", 0x007723E0, "dash", (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 0, 0), 3.5, 0.0, 0.0, 0, 0, 0, 0.0),
        ("pursue_target_step", 0x007726D0, "pursue", (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 0, 0), 2.5, 6.0, 0.0, 4096, 0, 0, 0.0),
        ("advance_along_step", 0x00772A14, "advance", (1, 2, 1), (1, 2, 1), (1, 2, 1), (11, 2, 1), (0, 0, 0), 2.0, 0.0, 0.0, 0, 0, 0, 0.0),
        ("step_floor_snap", 0x00772AA0, "snap", (0, 2, 0), (0, 2, 0), (0, 2, 0), (0, 2, 15), (0, 0, 0), 3.0, 0.0, 0.0, 4096, 0, 0, 0.0),
    ]

    for (label, fn_addr, mode, pos, h_orig, s_pos, t_pos, home, spd, r_x, r_z, t_step, w_blk, s_blk, col_r) in specs:
        tbuf = bytearray(0x940)
        struct.pack_into("<I", tbuf, 0x00, TGT_VT)
        struct.pack_into("<3f", tbuf, 56, *pos)
        struct.pack_into("<3f", tbuf, 80, *home)
        struct.pack_into("<i", tbuf, 96, 0)
        if col_r != 0.0:
            struct.pack_into("<I", tbuf, 164, COL_OBJ)
        struct.pack_into("<i", tbuf, 0x168, 1)
        struct.pack_into("<I", tbuf, 0x168 + 12, 0x40000000)
        struct.pack_into("<3f", tbuf, 664, *s_pos)
        struct.pack_into("<3f", tbuf, 676, *t_pos)
        struct.pack_into("<i", tbuf, 688, 7)
        struct.pack_into("<3f", tbuf, 768, *h_orig)
        col_buf = bytearray(32)
        struct.pack_into("<f", col_buf, 12, col_r)

        mem = [
            (ACTOR, bytes(tbuf)), (TGT_VT, bytes(vt)), (COL_OBJ, bytes(col_buf)),
            (FLOOR_STUB, floor_stub), (WALL_STUB, wall_stub), (SEG_STUB, seg_stub),
            (VT_STUB, b"\xC3"), (STUB_68, stub_68), (STUB_72, stub_72), (STUB_76, stub_76),
            (HOOK_FLAGS, struct.pack("<I", 0)), (FLOOR_RET, struct.pack("<i", 1)),
            (WALL_RET, struct.pack("<i", w_blk)), (SEG_RET, struct.pack("<i", s_blk)),
            (MTX_STACK, bytes(512)),
            (0x00AF0328, struct.pack("<I", MTX_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (0x00AEB400, bytes(0x200)), (0x00AC9D00, bytes(0x400)),
            (0x00AAB384, struct.pack("<i", 0)),
            (0x00A9B1A0, struct.pack("<f", 90000.0)),
            (0x00AAB4F0, bytes(16)),
            (0x007B4C58, b"\xE9" + struct.pack("<i", FLOOR_STUB - (0x007B4C58 + 5))),
            (0x00780D3C, b"\xE9" + struct.pack("<i", WALL_STUB - (0x00780D3C + 5))),
            (0x0077FFFC, b"\xE9" + struct.pack("<i", SEG_STUB - (0x0077FFFC + 5))),
            (FS_BASE_57, bytes(0x20)),
        ]
        f32 = lambda v: struct.unpack("<I", struct.pack("<f", v))[0]
        if mode == "validate":
            res, _, cap = run(read, fn_addr, 0, [f32(10.0), f32(2.0), f32(10.0), 1], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
            val_num = float(res)
        elif mode == "wallchk":
            mem.append((0x40127600, struct.pack("<3f", 400.0, 0.0, 400.0)))
            res, _, cap = run(read, fn_addr, 0, [0x40127600], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
            val_num = float(res)
        elif mode == "steer":
            res, _, cap = run(read, fn_addr, 0, [f32(spd), 0, 0, 0, f32(10.0), f32(0.0), f32(10.0)], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
            val_num = float(res)
        elif mode == "wander":
            val_num, _, _, cap = run_extended(read, fn_addr, 0, [f32(r_x), f32(r_x), f32(r_z), t_step], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
        elif mode == "retreat":
            res, _, cap = run(read, fn_addr, 0, [f32(0.0), f32(2.0), f32(10.0)], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
            val_num = float(res)
        elif mode == "dash":
            val_num, _, _, cap = run_extended(read, fn_addr, 0, [f32(spd), f32(0.0), f32(2.0), f32(10.0)], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
        elif mode == "pursue":
            val_num, _, _, cap = run_extended(read, fn_addr, 0, [f32(spd), f32(r_x), t_step, f32(20.0), f32(2.0), f32(20.0)], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
        elif mode == "advance":
            val_num, _, _, cap = run_extended(read, fn_addr, 0, [f32(spd), f32(11.0), f32(2.0), f32(1.0)], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)
        elif mode == "snap":
            val_num, _, _, cap = run_extended(read, fn_addr, 0, [f32(spd), t_step, f32(10.0), f32(2.0), f32(10.0), 1], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem,
                                              capture=[(ACTOR + 56, 12), (ACTOR + 664, 24), (ACTOR + 780, 12), (ACTOR + 96, 4), (HOOK_FLAGS, 4)], fs_base=FS_BASE_57)

        cases.append({
            "label": label, "mode": mode, "pos": list(pos), "hOrig": list(h_orig), "sPos": list(s_pos),
            "tPos": list(t_pos), "home": list(home), "spd": spd, "rX": r_x, "rZ": r_z, "tStep": t_step,
            "wBlk": w_blk, "sBlk": s_blk, "colRad": col_r,
            "result": val_num,
            "endPos": list(struct.unpack("<3f", cap[ACTOR + 56])),
            "endStartPos": list(struct.unpack("<3f", cap[ACTOR + 664][:12])),
            "endTargetPos": list(struct.unpack("<3f", cap[ACTOR + 664][12:24])),
            "endVel": list(struct.unpack("<3f", cap[ACTOR + 780])),
            "endYaw": struct.unpack("<i", cap[ACTOR + 96])[0],
            "hookFlags": struct.unpack("<I", cap[HOOK_FLAGS])[0],
        })

    write("007726D0.json", cases)


def entity_collider_sweep_vectors(read):
    # Batch 58: EntityColliderSet spatial sweeps & push-outs (0x007B65B4..0x007B9788) + Angle.SignedDifference (0x007A900C)
    ACTOR_A = 0x40130000
    ACTOR_B = 0x40131000
    ACTOR_C = 0x40132000
    COL_A = 0x40134000
    COL_B = 0x40134400
    COL_C = 0x40134800
    QUERY = 0x40135000
    Q_COLS = 0x40135400
    PROBE_STUB = 0x40136000
    PROBE_HIT_ADDR = 0x40136100
    PROBE_FLAG = 0x40136120
    MTX_STACK = 0x40137000
    FS_BASE_58 = 0x40138000

    # cdecl QueryAllSectors (0x00780630) stub: returns flat floor contact (probe.X, PROBE_HIT_ADDR.Y, probe.Z) when [PROBE_FLAG] != 0
    probe_stub = (
        b"\xA1" + struct.pack("<I", PROBE_FLAG) +
        b"\x85\xC0" +
        b"\x74\x19" +
        b"\x8B\x54\x24\x04" +
        b"\x8B\x02" +
        b"\xA3" + struct.pack("<I", PROBE_HIT_ADDR) +
        b"\x8B\x42\x08" +
        b"\xA3" + struct.pack("<I", PROBE_HIT_ADDR + 8) +
        b"\xB8" + struct.pack("<I", 0x00A9BC84) +
        b"\xC3" +
        b"\x33\xC0" +
        b"\xC3"
    )

    f32 = lambda v: struct.unpack("<I", struct.pack("<f", v))[0]

    def pack_collider(local_pos, field0c_f, field10_f, field14_u, field18_u):
        buf = bytearray(44)
        struct.pack_into("<3f", buf, 0, *local_pos)
        struct.pack_into("<ffII", buf, 12, field0c_f, field10_f, field14_u, field18_u)
        return bytes(buf)

    def pack_actor(entity_id, group_id, flags, pos, prev_pos, rot_y, col_ptr, col_count):
        buf = bytearray(176)
        struct.pack_into("<H", buf, 28, entity_id)
        struct.pack_into("<H", buf, 40, group_id)
        struct.pack_into("<I", buf, 48, flags)
        struct.pack_into("<3f", buf, 56, *pos)
        struct.pack_into("<3f", buf, 68, *prev_pos)
        struct.pack_into("<i", buf, 96, rot_y)
        struct.pack_into("<II", buf, 164, col_ptr, col_count)
        return bytes(buf)

    def base_mem(probe_hit_pos, probe_enabled):
        return [
            (PROBE_STUB, probe_stub),
            (PROBE_HIT_ADDR, struct.pack("<3f3fI", *probe_hit_pos, 0.0, 1.0, 0.0, 1)),
            (PROBE_FLAG, struct.pack("<I", probe_enabled)),
            (0x00A9BC84, struct.pack("<II", 1, PROBE_HIT_ADDR)),
            (0x00780630, b"\xE9" + struct.pack("<i", PROBE_STUB - (0x00780630 + 5))),
            (0x009F9860, struct.pack("<I", 1)),
            (MTX_STACK, bytes(512)),
            (0x00AF0328, struct.pack("<I", MTX_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (0x00AEB400, bytes(0x200)),
            (0x00AC9D00, bytes(0x400)),
            (0x00AAB4F0, bytes(16)),
            (0x00AAD6E0, bytes(64)),
            (0x00AAD660, bytes(128)),
            (0x00AAE15C, struct.pack("<I", 0)),
            (0x00AAD720, bytes(659 * 4)),
            (FS_BASE_58, bytes(0x20)),
        ]

    # 1. Angle.SignedDifference (0x007A900C)
    cases = []
    for t, c in [(1000, 3000), (-1000, 30000), (30000, -30000), (0, -32768)]:
        res, _, _ = run(read, 0x007A900C, 0, [t & 0xFFFF, c & 0xFFFF], registers={"fpcw": 0x027F},
                        memory=[(FS_BASE_58, bytes(0x20))], fs_base=FS_BASE_58)
        sres = res - 0x100000000 if (res & 0x80000000) else res
        cases.append({"label": f"signed_delta_{t}_{c}", "mode": "signed_delta", "target": t, "current": c, "expected": sres})

    # 2. CheckDistanceSq (0x007B65B4) & CheckRadius (0x007B8338)
    for label, fn_addr, limit_val, hit_expected in [
        ("check_dist_sq_hit", 0x007B65B4, 100.0, 1),
        ("check_dist_sq_miss", 0x007B65B4, 5.0, 0),
        ("check_radius_hit", 0x007B8338, 10.0, 1),
        ("check_radius_miss", 0x007B8338, 2.0, 0),
    ]:
        mem = base_mem((0.0, 0.0, 0.0), 0)
        mem.append((ACTOR_A, pack_actor(0x0001, 1, 0, (0, 0, 0), (0, 0, 0), 0, COL_A, 1)))
        mem.append((ACTOR_B, pack_actor(0x1001, 1, 0, (4, 0, 0), (4, 0, 0), 0, COL_B, 1)))
        mem.append((COL_A, pack_collider((0, 0, 0), 3.0, 0.0, 0, 0x0007)))
        mem.append((COL_B, pack_collider((0, 0, 0), 3.0, 0.0, 0, 0x0007)))
        res, _, cap = run(read, fn_addr, 0, [ACTOR_B, f32(limit_val)], registers={"ecx": ACTOR_A, "fpcw": 0x027F},
                          memory=mem, capture=[(COL_B, 44), (0x00AAD6E0, 16)], fs_base=FS_BASE_58)
        cases.append({
            "label": label, "mode": "pair_check", "hit": 1 if res != 0 else 0,
            "bField18": struct.unpack_from("<I", cap[COL_B], 24)[0],
            "hitEntity0": struct.unpack_from("<I", cap[0x00AAD6E0], 0)[0] == ACTOR_B,
            "limit": limit_val, "fn": f"0x{fn_addr:08X}",
        })

    # 3. ScanNpcCollisionsWithinRadius (0x007B8618)
    mem = base_mem((0.0, 0.0, 0.0), 0)
    mem.append((ACTOR_A, pack_actor(0x1001, 1, 0, (0, 0, 0), (0, 0, 0), 0, COL_A, 1)))
    mem.append((ACTOR_B, pack_actor(0x0001, 1, 0, (4, 0, 0), (4, 0, 0), 0, COL_B, 1)))
    mem.append((COL_A, pack_collider((0, 0, 0), 3.0, 0.0, 0, 0x0007)))
    mem.append((COL_B, pack_collider((0, 0, 0), 3.0, 0.0, 0, 0x0007)))
    mem.append((0x00AAD720, struct.pack("<I", ACTOR_B)))
    mem.append((0x00AAE168, struct.pack("<I", 1)))
    _, _, cap = run(read, 0x007B8618, 0, [f32(10.0)], registers={"ecx": ACTOR_A, "fpcw": 0x027F},
                    memory=mem, capture=[(COL_A, 44), (COL_B, 44), (0x00AAD6E0, 16)], fs_base=FS_BASE_58)
    cases.append({
        "label": "scan_npcs_radius", "mode": "scan_radius",
        "aField18": struct.unpack_from("<I", cap[COL_A], 24)[0],
        "bField18": struct.unpack_from("<I", cap[COL_B], 24)[0],
        "hitEntity0": struct.unpack_from("<I", cap[0x00AAD6E0], 0)[0] == ACTOR_B,
    })

    # 4. Direct ResolveBoxPushOut (0x007B6E14) & ResolveSpherePushOut (0x007B7704)
    push_specs = [
        ("box_push_slide_x", 0x007B6E14, 0x0001, (2.0, 0.0, 2.0), (1.0, 0.0, 0.5), 0, 0x0001, (0.0, 0.0, 0.0), 0, (4.0, 5.0, 1, 0x20000007), (7.5, 0.0, 9.5), 1),
        ("box_push_dual_axis", 0x007B6E14, 0x0001, (2.0, 0.0, 2.0), (0.5, 0.0, 3.0), 0, 0x0001, (0.0, 0.0, 0.0), 0, (4.0, 4.0, 1, 0x00000007), (8.25, 1.0, 4.5), 1),
        ("box_push_fallback_snap", 0x007B6E14, 0x1001, (2.0, 0.0, 2.0), (0.0, 0.0, -5.0), 0, 0x4000, (0.0, 0.0, 0.0), 0, (4.0, 4.0, 1, 0x00000007), (1.25, 0.0, -3.5), 1),
        ("box_push_angle_skip", 0x007B6E14, 0x1001, (2.0, 0.0, 2.0), (0.0, 0.0, -5.0), 0, 0x4000, (0.0, 0.0, 0.0), 0x8000, (4.0, 4.0, 1, 0x00000007), (1.25, 0.0, -3.5), 1),
        ("sphere_push_tangent_enemy", 0x007B7704, 0x1001, (0.0, 0.0, 1.0), (0.0, 0.0, 0.0), 2000, 0x1002, (0.0, 0.0, 5.0), 0, (3.0, 0.0, 0, 0x0007), (6.0, 0.0, 2.0), 1),
        ("sphere_push_deadband_skip", 0x007B7704, 0x1001, (0.0, 0.0, 1.0), (0.0, 0.0, 0.0), 0x8000, 0x1002, (0.0, 0.0, 5.0), 0, (3.0, 0.0, 0, 0x0007), (6.0, 0.0, 2.0), 1),
        ("sphere_push_npc_fallback", 0x007B7704, 0x0001, (0.0, 0.0, 1.0), (0.0, 0.0, 0.0), 1000, 0x1002, (0.0, 0.0, 5.0), 0, (3.0, 0.0, 0, 0x0007), (3.5, 0.25, 4.5), 1),
    ]
    for (label, fn_addr, eid_a, pos_a, prev_a, rot_a, eid_b, pos_b, rot_b, col_b_spec, probe_pos, probe_on) in push_specs:
        mem = base_mem(probe_pos, probe_on)
        mem.append((ACTOR_A, pack_actor(eid_a, 1, 0, pos_a, prev_a, rot_a, COL_A, 1)))
        mem.append((ACTOR_B, pack_actor(eid_b, 1, 0, pos_b, pos_b, rot_b, COL_B, 1)))
        mem.append((COL_A, pack_collider((0, 0, 0), 2.0, 0.0, 0, 0x0007)))
        col_b_bytes = bytearray(pack_collider((0, 0, 0), col_b_spec[0], col_b_spec[1], col_b_spec[2], col_b_spec[3]))
        struct.pack_into("<3f", col_b_bytes, 28, *pos_b)
        mem.append((COL_B, bytes(col_b_bytes)))
        args = [ACTOR_B, COL_B]
        res, _, cap = run(read, fn_addr, 0, args, registers={"ecx": ACTOR_A, "fpcw": 0x027F},
                          memory=mem, capture=[(ACTOR_A, 100)], fs_base=FS_BASE_58)
        cases.append({
            "label": label, "mode": "push_out", "fn": f"0x{fn_addr:08X}",
            "eidA": eid_a, "posA": list(pos_a), "prevA": list(prev_a), "rotA": rot_a,
            "eidB": eid_b, "posB": list(pos_b), "rotB": rot_b,
            "colB": [col_b_spec[0], col_b_spec[1], col_b_spec[2], col_b_spec[3]],
            "probePos": list(probe_pos),
            "result": res & 0xFFFFFFFF,
            "endPos": list(struct.unpack_from("<3f", cap[ACTOR_A], 56)),
            "endPrevPos": list(struct.unpack_from("<3f", cap[ACTOR_A], 68)),
        })

    # 5. Category push scans: ScanNpcCollisionsAndPushOut (0x007B6894), ScanEnemy (0x007B798C), ScanObject (0x007B7E9C)
    # 5a: ScanNpcCollisionsAndPushOut with excluded pair -> transforms own entries
    mem = base_mem((7.5, 0.0, 9.5), 1)
    mem.append((ACTOR_A, pack_actor(0x0001, 1, 0, (10, 0, 5), (10, 0, 5), 0x4000, COL_A, 1)))
    mem.append((ACTOR_B, pack_actor(0x0002, 1, 0, (12, 0, 5), (12, 0, 5), 0, COL_B, 1)))
    mem.append((COL_A, pack_collider((1, 0, 0), 3.0, 0.0, 0, 0x2007)))
    mem.append((COL_B, pack_collider((0, 0, 0), 3.0, 0.0, 0, 0x0107)))
    mem.append((0x00AAD720, struct.pack("<I", ACTOR_B)))
    mem.append((0x00AAE168, struct.pack("<I", 1)))
    _, _, cap = run(read, 0x007B6894, 0, [], registers={"ecx": ACTOR_A, "fpcw": 0x027F},
                    memory=mem, capture=[(COL_A, 44), (ACTOR_A, 100)], fs_base=FS_BASE_58)
    cases.append({
        "label": "scan_npcs_push_excluded", "mode": "category_push",
        "aField18": struct.unpack_from("<I", cap[COL_A], 24)[0],
        "aWorldCenter": list(struct.unpack_from("<3f", cap[COL_A], 28)),
        "endPos": list(struct.unpack_from("<3f", cap[ACTOR_A], 56)),
    })

    # 5b: ScanNpcCollisionsAndPushOut with NO hit -> trailing transform runs
    mem = base_mem((0.0, 0.0, 0.0), 0)
    mem.append((ACTOR_A, pack_actor(0x0001, 1, 0, (10, 0, 5), (10, 0, 5), 0x4000, COL_A, 1)))
    mem.append((COL_A, pack_collider((0, 0, 2), 3.0, 0.0, 0, 0x0007)))
    _, _, cap = run(read, 0x007B6894, 0, [], registers={"ecx": ACTOR_A, "fpcw": 0x027F},
                    memory=mem, capture=[(COL_A, 44)], fs_base=FS_BASE_58)
    cases.append({
        "label": "scan_npcs_no_hit_transforms", "mode": "category_push",
        "aField18": struct.unpack_from("<I", cap[COL_A], 24)[0],
        "aWorldCenter": list(struct.unpack_from("<3f", cap[COL_A], 28)),
        "endPos": [10.0, 0.0, 5.0],
    })

    # 5c: ScanEnemyCollisionsAndPushOut (0x007B798C) & ScanObjectCollisionsAndPushOut (0x007B7E9C)
    mem = base_mem((6.0, 0.0, 2.0), 1)
    mem.append((ACTOR_A, pack_actor(0x1001, 5, 0, (0, 0, 1), (0, 0, 0), 2000, COL_A, 1)))
    mem.append((ACTOR_B, pack_actor(0x1002, 5, 0, (0, 0, 2), (0, 0, 2), 0, COL_B, 1)))
    mem.append((ACTOR_C, pack_actor(0x4001, 9, 0, (0, 0, 3), (0, 0, 3), 0, COL_C, 1)))
    mem.append((COL_A, pack_collider((0, 0, 0), 4.0, 0.0, 0, 0x0007)))
    mem.append((COL_B, pack_collider((0, 0, 0), 4.0, 0.0, 0, 0x0007)))
    mem.append((COL_C, pack_collider((0, 0, 0), 4.0, 2.0, 1, 0x0007)))
    mem.append((0x00AAD720, struct.pack("<II", ACTOR_B, ACTOR_C)))
    mem.append((0x00AAE160, struct.pack("<I", 1)))
    mem.append((0x00AAE164, struct.pack("<I", 1)))
    mem.append((0x00AAE168, struct.pack("<I", 0)))
    mem.append((0x00AAE16C, struct.pack("<I", 2)))
    _, _, cap_e = run(read, 0x007B798C, 0, [], registers={"ecx": ACTOR_A, "fpcw": 0x027F},
                      memory=mem, capture=[(COL_A, 44), (ACTOR_A, 100)], fs_base=FS_BASE_58)
    _, _, cap_o = run(read, 0x007B7E9C, 0, [], registers={"ecx": ACTOR_A, "fpcw": 0x027F},
                      memory=mem, capture=[(COL_A, 44), (ACTOR_A, 100)], fs_base=FS_BASE_58)
    cases.append({
        "label": "scan_enemies_push", "mode": "category_push",
        "aField18": struct.unpack_from("<I", cap_e[COL_A], 24)[0],
        "aWorldCenter": [0.0, 0.0, 0.0],
        "endPos": list(struct.unpack_from("<3f", cap_e[ACTOR_A], 56)),
    })
    cases.append({
        "label": "scan_objects_push", "mode": "category_push",
        "aField18": struct.unpack_from("<I", cap_o[COL_A], 24)[0],
        "aWorldCenter": [0.0, 0.0, 0.0],
        "endPos": list(struct.unpack_from("<3f", cap_o[ACTOR_A], 56)),
    })

    # 6. SweepQueryColliders (0x007B8D90) + wrappers (0x007B8D60, 0x007B976C, 0x007B9788)
    qbuf = bytearray(24)
    struct.pack_into("<II3fi", qbuf, 0, Q_COLS, 2, 10.0, 1.0, 20.0, 0x2000)
    qcols = (
        pack_collider((2.0, 0.5, 4.0), 5.0, 5.0, 1, 0x0007) +
        pack_collider((1.0, -1.0, 3.0), 6.0, 0.0, 0, 0x0007)
    )
    mem = base_mem((0.0, 0.0, 0.0), 0)
    mem.append((QUERY, bytes(qbuf)))
    mem.append((Q_COLS, qcols))
    mem.append((ACTOR_A, pack_actor(0x0001, 1, 0, (12, 1, 22), (12, 1, 22), 0, COL_A, 1)))
    mem.append((ACTOR_B, pack_actor(0x1001, 1, 0, (13, 1, 23), (13, 1, 23), 0, COL_B, 1)))
    mem.append((ACTOR_C, pack_actor(0x4001, 1, 0, (11, 1, 21), (11, 1, 21), 0x1000, COL_C, 1)))
    mem.append((COL_A, pack_collider((0, 0, 0), 3.0, 0.0, 0, 0x0007)))
    mem.append((COL_B, pack_collider((0, 0, 0), 3.0, 3.0, 1, 0x0007)))
    mem.append((COL_C, pack_collider((0, 0, 0), 4.0, 0.0, 0, 0x0007)))
    mem.append((0x00AAD720, struct.pack("<III", ACTOR_A, ACTOR_B, ACTOR_C)))
    mem.append((0x00AAE168, struct.pack("<I", 1)))
    mem.append((0x00AAE164, struct.pack("<I", 1)))
    mem.append((0x00AAE160, struct.pack("<I", 1)))
    mem.append((0x00AAE16C, struct.pack("<I", 3)))

    for label, fn_addr in [("sweep_npcs", 0x007B9788), ("sweep_enemies", 0x007B976C), ("sweep_objects", 0x007B8D60)]:
        _, _, cap = run(read, fn_addr, 0, [QUERY], registers={"fpcw": 0x027F},
                        memory=mem, capture=[(Q_COLS, 88), (0x00AAE15C, 4), (0x00AAD660, 24)], fs_base=FS_BASE_58)
        pair_count = struct.unpack_from("<I", cap[0x00AAE15C], 0)[0]
        pairs = []
        for idx in range(pair_count):
            ptr, cidx = struct.unpack_from("<Ii", cap[0x00AAD660], idx * 8)
            tag = 0 if ptr == ACTOR_A else (1 if ptr == ACTOR_B else (2 if ptr == ACTOR_C else -1))
            pairs.append([tag, cidx])
        cases.append({
            "label": label, "mode": "query_sweep",
            "q0World": list(struct.unpack_from("<3f", cap[Q_COLS], 28)),
            "q1World": list(struct.unpack_from("<3f", cap[Q_COLS], 44 + 28)),
            "pairCount": pair_count,
            "pairs": pairs,
        })

    write("007B8D90.json", cases)


def wall_slide_vectors(read):
    # Batch 59: Actor Wall-Slide Collision Avoidance (0x00693844..0x00694148, 0x007812C8)
    ACTOR = 0x40140000
    TGT_VT = 0x40141000
    COL_A = 0x40142000
    VAL_STUB = 0x40143000
    IDLE_STUB = 0x40143040
    VAL_RET = 0x40143100
    VEC_A = 0x40144000
    VEC_B = 0x40144020
    VEC_OUT = 0x40144040
    STAGE = 0x40145000
    SEC0 = 0x40145200
    MESH0 = 0x40145300
    VERTS0 = 0x40145400
    TRIS0 = 0x40145600
    QUERY = 0x40145800
    OFFSETS = 0x40145840
    TRI_SCRATCH = 0x40146000
    HIT_BUF = 0x40148000
    FS_BASE_59 = 0x40149000

    # __thiscall bool ValidateMovePosition(Vector3* pos): mov eax, [VAL_RET]; ret 4
    val_stub = b"\xA1" + struct.pack("<I", VAL_RET) + b"\xC2\x04\x00"
    idle_stub = b"\x33\xC0\xC3"
    vt = bytes(400)
    vt_arr = bytearray(vt)
    struct.pack_into("<I", vt_arr, 60, VAL_STUB)

    # Diagonal wall in XZ plane: (0, -5, 10) -> (10, -5, 0) -> (0, 15, 10), normal = (-sqrt(0.5), 0, -sqrt(0.5))
    # Plus straight head-on wall at z = 25, normal = (0, 0, -1)
    s2 = 0.7071067690849304
    verts0 = struct.pack(
        "<18f",
        0.0, -5.0, 10.0,
        0.0, 15.0, 10.0,
        10.0, -5.0, 0.0,
        -20.0, -5.0, 25.0,
        20.0, 15.0, 25.0,
        20.0, -5.0, 25.0,
    )
    tris0 = (
        struct.pack("<4H7f", 0, 1, 2, 10400, -s2, 0.0, -s2, 5.0, 5.0, 5.0, 20.0) +
        struct.pack("<4H7f", 3, 4, 5, 10400, 0.0, 0.0, -1.0, 0.0, 5.0, 25.0, 30.0)
    )
    mesh0 = struct.pack("<4I", 0, VERTS0, 2, TRIS0)
    sec0 = struct.pack("<I4fI", MESH0, 0.0, 0.0, 0.0, 80.0, 10400)
    stage_tbl = bytearray(256)
    struct.pack_into("<I", stage_tbl, 0x1C, SEC0)

    def wall_mem(val_ok=1):
        return [
            (0x00AAB3F0, struct.pack("<I", STAGE)),
            (STAGE, bytes(stage_tbl)),
            (SEC0, sec0),
            (MESH0, mesh0),
            (VERTS0, verts0),
            (TRIS0, tris0),
            (0x00A9B500, bytes(1024)),
            (0x00A9BC80, struct.pack("<I", TRI_SCRATCH)),
            (TRI_SCRATCH, bytes(0x6000)),
            (0x00A9BC9C, struct.pack("<2Iif", 0, HIT_BUF, -1, -1.0)),
            (HIT_BUF, bytes(64 * 4)),
            (0x00A9BC90, bytes(4)),
            (0x00A9BC94, struct.pack("<f", 1.0)),
            (VAL_STUB, val_stub),
            (VAL_RET, struct.pack("<I", val_ok)),
            (TGT_VT, bytes(vt_arr)),
            (FS_BASE_59, bytes(0x20)),
        ]

    cases = []

    # 1. ProjectPlanarDirection (0x00694064 -> 0x00694090) & ProjectSlideAlongNormal (0x0069410C)
    vec_specs = [
        ("scale_planar", 0x00694064, (7.5, 0.0, 0.0), (3.0, 0.0, 4.0), 7.5),
        ("project_planar", 0x00694064, (3.0, 4.0, 0.0), (1.0, 0.0, 2.0), 0.0),
        ("slide_along_normal", 0x0069410C, (4.0, 1.0, 6.0), (-s2, 0.0, -s2), 0.0),
    ]
    for label, fn_addr, va, vb, scalar in vec_specs:
        mem = [(VEC_A, struct.pack("<3f", *va)), (VEC_B, struct.pack("<3f", *vb)), (VEC_OUT, bytes(12)), (FS_BASE_59, bytes(0x20))]
        _, _, cap = run(read, fn_addr, 0, [], registers={"eax": VEC_A, "edx": VEC_B, "ecx": VEC_OUT, "fpcw": 0x027F},
                        memory=mem, capture=[(VEC_OUT, 12)], fs_base=FS_BASE_59)
        cases.append({
            "label": label, "mode": "vec_helper", "va": list(va), "vb": list(vb), "scalar": scalar,
            "out": list(struct.unpack("<3f", cap[VEC_OUT])),
        })

    # 2. HasExceededBoundaryDistance (0x00694148)
    for label, nav_flags, min_sq, anchor_xz, cand in [
        ("boundary_disabled", 0, 25.0, (0.0, 0.0), (100.0, 0.0, 0.0)),
        ("boundary_inside", 1, 100.0, (10.0, 20.0), (13.0, 0.0, 24.0)),
        ("boundary_exceeded", 1, 25.0, (10.0, 20.0), (13.0, 0.0, 24.0)),
    ]:
        abuf = bytearray(0x850)
        struct.pack_into("<I", abuf, 828, nav_flags)
        struct.pack_into("<3f", abuf, 2064, min_sq, anchor_xz[0], anchor_xz[1])
        mem = [(ACTOR, bytes(abuf)), (VEC_A, struct.pack("<3f", *cand)), (FS_BASE_59, bytes(0x20))]
        res, _, _ = run(read, 0x00694148, 0, [VEC_A], registers={"ecx": ACTOR, "fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_59)
        cases.append({
            "label": label, "mode": "boundary", "navFlags": nav_flags, "minSq": min_sq,
            "anchorXZ": list(anchor_xz), "cand": list(cand), "result": res != 0,
        })

    # 3. ResolveWallSlideAvoidance (0x00693900) & EvaluateMovementStepStatus (0x00693844)
    move_specs = [
        ("slide_diagonal_wall", (4.0, 0.0, 4.0), (0.5, 0.0, 4.0), (10.0, 0.0, 12.0), 0, 2.0, 1.5, 0, 0, 100.0, 1),
        ("ring_grazing_wall", (0.0, 0.0, 23.5), (1.0, 0.0, 0.2), (10.0, 0.0, 24.0), 0, 2.5, 1.0, 0, 0x3000, 100.0, 1),
        ("blocked_headon_wall", (0.0, 0.0, 22.0), (0.0, 0.0, 4.0), (0.0, 0.0, 30.0), 0, 2.0, 1.0, 0, 0, 100.0, 1),
        ("clear_open_space", (-15.0, 0.0, -15.0), (1.0, 0.0, 1.0), (-5.0, 0.0, -5.0), 0, 1.5, 1.0, 0, 0, 100.0, 1),
        ("eval_invalid_move", (-15.0, 0.0, -15.0), (1.0, 0.0, 1.0), (-5.0, 0.0, -5.0), 0, 1.5, 1.0, 0, 0, 100.0, 0),
        ("eval_collider_locked", (-15.0, 0.0, -15.0), (1.0, 0.0, 1.0), (-5.0, 0.0, -5.0), 0x80000 | 0x400000, 1.5, 1.0, 0, 0, 100.0, 1),
        ("eval_boundary_hit", (-15.0, 0.0, -15.0), (1.0, 0.0, 1.0), (-5.0, 0.0, -5.0), 0, 1.5, 1.0, 1, 0, 1.0, 1),
    ]
    for label, pos, vel, look, col_flags, rad, step_spd, nav_flags, yaw, bnd_sq, val_ok in move_specs:
        abuf = bytearray(0x850)
        struct.pack_into("<I", abuf, 0, TGT_VT)
        struct.pack_into("<3f", abuf, 56, *pos)
        struct.pack_into("<i", abuf, 96, yaw)
        struct.pack_into("<I", abuf, 164, COL_A)
        struct.pack_into("<3f", abuf, 780, *vel)
        struct.pack_into("<I", abuf, 828, nav_flags)
        struct.pack_into("<3f", abuf, 1028, *look)
        struct.pack_into("<f", abuf, 1720, step_spd)
        struct.pack_into("<3f", abuf, 2064, bnd_sq, pos[0], pos[2])
        cbuf = bytearray(32)
        struct.pack_into("<f", cbuf, 12, rad)
        struct.pack_into("<I", cbuf, 24, col_flags)

        mem = wall_mem(val_ok) + [(ACTOR, bytes(abuf)), (COL_A, bytes(cbuf))]
        fn_addr = 0x00693844 if label.startswith("eval_") else 0x00693900
        res, _, cap = run(read, fn_addr, 0, [], registers={"ecx": ACTOR, "fpcw": 0x027F},
                          memory=mem, capture=[(ACTOR, 1050)], fs_base=FS_BASE_59)
        cases.append({
            "label": label, "mode": "eval" if label.startswith("eval_") else "wall_slide",
            "pos": list(pos), "vel": list(vel), "look": list(look), "colFlags": col_flags,
            "rad": rad, "stepSpd": step_spd, "navFlags": nav_flags, "yaw": yaw, "bndSq": bnd_sq, "valOk": val_ok,
            "result": res,
            "endPos": list(struct.unpack_from("<3f", cap[ACTOR], 56)),
            "endVel": list(struct.unpack_from("<3f", cap[ACTOR], 780)),
            "endLook": list(struct.unpack_from("<3f", cap[ACTOR], 1028)),
        })

    # 4. Direct TraceSphereSweepCached (0x007812C8) against already-populated ScratchTriangles
    offsets = struct.pack("<6f", 0.0, 0.0, 8.0, 5.0, 0.0, 0.0)
    query = struct.pack("<IfI3fI", 2, 2.0, 10400, -1.0, 5.0, -1.0, OFFSETS)
    tri_blob = (
        struct.pack("<9f4H7fI", 0, -5, 10, 10, -5, 0, 0, 15, 10, 0, 1, 2, 10400, -s2, 0.0, -s2, 5.0, 5.0, 5.0, 20.0, 0)
    )
    # Wait: collect layout in 0x00780FC0 uses struct { tri(36), verts ptr(4) } -> let's use 0x00780FC0 once, OR test 0x007812C8 directly with ScratchTriangles layout!
    # Look at vectors.py 0x00780FC0: ScratchTriangles node = 40 bytes (tri:36 + verts_ptr:4)! Wait line 79 of 007812C8 checks *(v9+76) != 0 as next? Wait look at 007812C8 lines 79-80: v10 = *(v9+19*4) = *(v9+76), v9 += 10 (40 bytes)! Let's check exact layout by running 0x00780FC0 then 0x007812C8!
    write("00693900.json", cases)


def target_lock_vectors(read):
    # Batch 60: TargetLockCone, TechniqueLevel, WeaponTargetingRule, OpModeCat6/13, TeamAffiliation (0x007A19C0, 0x007A2B5C, 0x005E4BA8, 0x006AD17C, ...)
    OBJ_MAIN = 0x40150000
    SLOTS_PTR = 0x40150400
    ACTOR_A = 0x40152000
    CAND_E = 0x40154000
    ATT_E = 0x40155000
    COL_C = 0x40156000
    COL_A = 0x40156400
    RHAND = 0x40156800
    NEAREST = 0x40157000
    TECH_TBL = 0x40158000
    PMT_BASE = 0x40159000
    PMT_RULES = 0x4015A000
    PMT_OV_HDR = 0x4015E000
    PMT_OVS = 0x4015E100
    WEAPON = 0x4015F000
    WEP_VT = 0x4015F400
    WEP_SPEC_STUB = 0x4015F600
    WEP_PAT_STUB = 0x4015F640
    LOS_STUB = 0x4015F700
    LOS_RET = 0x4015F740
    FS_BASE_60 = 0x4015F800

    empty_boosts = b"".join(struct.pack("<hHf", -1, 0, 0.0) for _ in range(12 * 9))

    def pack_item_node(item_ptr):
        node = bytearray(32)
        struct.pack_into("<II", node, 4, 0x00A943BC, item_ptr)
        return bytes(node)

    def make_cone_mem(battle_flag=0, los_hit=0):
        los_stub = b"\xA1" + struct.pack("<I", LOS_RET) + b"\xC3"
        return [
            (0x00A942C0, struct.pack("<I", battle_flag)),
            (0x00A94290, struct.pack("<I", battle_flag)),
            (0x00A94254, bytes(12 * 4)),
            (0x00A96520, empty_boosts),
            (0x00A96400, empty_boosts),
            (0x00A96650, bytes(44)),
            (0x00AAB4C0, bytes(16)),
            (0x00AAB4F0, bytes(16)),
            (0x00AAFC9C, struct.pack("<I", 3)),
            (0x0077FFFC, b"\xE9" + struct.pack("<i", LOS_STUB - (0x0077FFFC + 5))),
            (LOS_STUB, los_stub),
            (LOS_RET, struct.pack("<I", los_hit)),
            (FS_BASE_60, bytes(0x20)),
        ]

    cases = []

    # 1. OperationMode Category 6 & 13 (0x00807DF8, 0x00807DE4, 0x00807E24, 0x00807E10)
    for fn_addr, eax_mode, g_mode in [
        (0x00807DF8, 25, 0), (0x00807DF8, 3, 0), (0x00807DE4, 0, 34),
        (0x00807E24, 0, 0), (0x00807E24, 45, 0), (0x00807E10, 0, 18), (0x00807E10, 0, 5),
    ]:
        mem = [(0x00AAFC9C, struct.pack("<I", g_mode)), (FS_BASE_60, bytes(0x20))]
        res, _, _ = run(read, fn_addr, 0, [], registers={"eax": eax_mode, "fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_60)
        cases.append({
            "label": f"opmode_0x{fn_addr:08X}_{eax_mode}_{g_mode}", "mode": "opmode",
            "fn": f"0x{fn_addr:08X}", "arg": eax_mode, "globalMode": g_mode, "expected": res != 0,
        })

    # 2. Technique levels (0x006ACF4D, 0x006AD060, 0x006ACF08, 0x006ACEC8, 0x006AD17C)
    for label, tech_id, learned, class_max, boosted in [
        ("tech_valid_within_cap", 3, 14, 19, 19),
        ("tech_capped_by_boost", 3, 25, 29, 14),
        ("tech_over_class_max", 3, 25, 19, 29),
        ("tech_unlearned_fallback", 3, 255, 19, 14),
        ("tech_invalid_neg", -1, 10, 19, 19),
    ]:
        tbuf = bytearray(140)
        if 0 <= tech_id <= 18:
            tbuf[72 + tech_id] = learned
            tbuf[92 + tech_id] = class_max
            tbuf[112 + tech_id] = boosted
        mem = [(TECH_TBL, bytes(tbuf)), (FS_BASE_60, bytes(0x20))]
        eff, _, _ = run(read, 0x006AD17C, 0, [tech_id & 0xFFFF], registers={"ecx": TECH_TBL, "fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_60)
        cases.append({
            "label": label, "mode": "tech_level", "techId": tech_id,
            "learned": learned, "classMax": class_max, "boosted": boosted, "expected": eff,
        })

    # 3. WeaponTargetingTable.LookupRule (0x005E4BA8)
    rules_buf = bytearray(250 * 20)
    struct.pack_into("<5f", rules_buf, 0, 15.0, 0.0, 0, 0, 0)
    struct.pack_into("<2f3i", rules_buf, 0, 15.0, 0.0, 0x2000, 0x2000, 1)
    struct.pack_into("<2f3i", rules_buf, 5 * 20, 45.0, 5.0, 0x1000, 0x2000, 3)
    struct.pack_into("<2f3i", rules_buf, 20 * 20, 90.0, 0.0, 0x800, 0x1000, 1)
    struct.pack_into("<2f3i", rules_buf, 237 * 20 + 2 * 20, 120.0, 10.0, 0x1800, 0x1800, 4)
    struct.pack_into("<2f3i", rules_buf, 237 * 20 + 3 * 20, 140.0, 12.0, 0x4000, 0x2000, 5)
    ovs_buf = struct.pack("<4B4B", 5, 255, 2, 0, 5, 9, 3, 1)
    pmt_hdr = bytearray(128)
    struct.pack_into("<I", pmt_hdr, 28, PMT_RULES)
    struct.pack_into("<I", pmt_hdr, 88, PMT_OV_HDR)
    ov_hdr = struct.pack("<II", 2, PMT_OVS)
    # wvt +132 -> return [LOS_RET], wvt +164 -> return 20
    wep_spec_stub = b"\xA1" + struct.pack("<I", LOS_RET) + b"\xC3"
    wep_pat_stub = b"\xB8\x14\x00\x00\x00\xC3"
    wvt = bytearray(200)
    struct.pack_into("<I", wvt, 132, WEP_SPEC_STUB)
    struct.pack_into("<I", wvt, 164, WEP_PAT_STUB)

    for label, sub_type, sub_arg, combo_act, spec_flag, use_null in [
        ("pmt_null", 0, 0, 2, 0, True),
        ("pmt_base", 5, 1, 1, 0, False),
        ("pmt_override_special", 5, 1, 2, 1, False),
        ("pmt_override_subarg", 5, 9, 1, 0, False),
        ("pmt_fallback_240", 240, 0, 2, 0, False),
    ]:
        wbuf = bytearray(0x200)
        struct.pack_into("<I", wbuf, 0, WEP_VT)
        wbuf[243] = sub_type
        wbuf[244] = sub_arg
        mem = [
            (0x00A8DC94, struct.pack("<I", PMT_BASE)),
            (PMT_BASE, bytes(pmt_hdr)), (PMT_RULES, bytes(rules_buf)),
            (PMT_OV_HDR, ov_hdr), (PMT_OVS, ovs_buf),
            (WEAPON, bytes(wbuf)), (WEP_VT, bytes(wvt)),
            (WEP_SPEC_STUB, wep_spec_stub), (WEP_PAT_STUB, wep_pat_stub),
            (LOS_RET, struct.pack("<I", spec_flag)),
            (FS_BASE_60, bytes(0x20)),
        ]
        ptr = 0 if use_null else WEAPON
        # 0x005E4BA8 __usercall (eax=rule*, esi=actionCat, stack: weapon*, short comboAct)
        res, _, cap = run(read, 0x005E4BA8, 0, [ptr, combo_act & 0xFFFF], registers={"esi": 2, "fpcw": 0x027F},
                          memory=mem, capture=[(PMT_RULES, 248 * 20)], fs_base=FS_BASE_60)
        off = res - PMT_RULES
        rng, ofst, ha, va, mt = struct.unpack_from("<2f3i", cap[PMT_RULES], off)
        cases.append({
            "label": label, "mode": "pmt", "subType": sub_type, "subArg": sub_arg,
            "combo": combo_act, "spec": spec_flag, "isNull": use_null,
            "rule": [rng, ofst, ha, va, mt],
        })

    # 4. RuntimeHandle clear (0x007B9F34) & TeamAffiliation (0x007BA980)
    mem = [
        (CAND_E, struct.pack("<200x")),
        (RHAND, struct.pack("<2I", 0xFFFFFFFF, 0xFFFFFFFF)),
        (FS_BASE_60, bytes(0x20)),
    ]
    eb = bytearray(200)
    struct.pack_into("<II", eb, 39 * 4, RHAND, 0)
    struct.pack_into("<I", eb, 42 * 4, 2)
    mem[0] = (CAND_E, bytes(eb))
    run(read, 0x007B9F34, 0, [1, 5], registers={"ecx": CAND_E, "fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_60)
    _, _, cap_rh = run(read, 0x007B9F34, 0, [1, 5], registers={"ecx": CAND_E, "fpcw": 0x027F},
                       memory=mem, capture=[(RHAND, 8)], fs_base=FS_BASE_60)
    cases.append({
        "label": "clear_runtime_handle_bit", "mode": "rhand",
        "endMask": struct.unpack_from("<2I", cap_rh[RHAND], 0)[1],
    })

    for label, eid, gid, tid, opmode in [
        ("team_cat13", 0x0001, 4, 7, 18),
        ("team_enemy", 0x1005, 4, 7, 3),
        ("team_player_op2", 0x0002, 4, 7, 2),
        ("team_player_op3", 0x0002, 4, 7, 3),
    ]:
        eb = bytearray(64)
        struct.pack_into("<H", eb, 28, eid)
        struct.pack_into("<H", eb, 40, gid)
        struct.pack_into("<H", eb, 46, tid)
        mem = [(CAND_E, bytes(eb)), (0x00AAFC9C, struct.pack("<I", opmode)), (FS_BASE_60, bytes(0x20))]
        res, _, _ = run(read, 0x007BA980, 0, [], registers={"ecx": CAND_E, "fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_60)
        sres = res - 0x100000000 if (res & 0x80000000) else res
        cases.append({"label": label, "mode": "team", "eid": eid, "gid": gid, "tid": tid, "opmode": opmode, "expected": sres})

    # 5. ConfigureTargetCone (0x007A19C0) across categories 1..5
    NODE6 = 0x4015F880
    for label, cat, sub_act, pvp_ovr, act_state, yaw in [
        ("cone_cat1_unarmed", 1, 0, 0, 1, 0),
        ("cone_cat2_weapon", 2, 1, 0, 1, 0),
        ("cone_cat3_tech0_foie", 3, 0, 0, 1, 0),
        ("cone_cat3_tech10_resta", 3, 10, 0, 1, 0),
        ("cone_cat3_tech11_shifta_pvp", 3, 11, 1, 1, 0),
        ("cone_cat3_tech14_megid", 3, 14, 0, 1, 0x2000),
        ("cone_cat3_tech17_reverser", 3, 17, 0, 1, 0),
        ("cone_cat4_trap10", 4, 10, 0, 1, 0),
        ("cone_cat5_marker2", 5, 2, 1, 1, 0),
    ]:
        abuf = bytearray(0xE40)
        struct.pack_into("<H", abuf, 28, 0x0001)
        struct.pack_into("<i", abuf, 96, yaw)
        struct.pack_into("<3f", abuf, 768, 10.0, 2.0, 20.0)
        struct.pack_into("<h", abuf, 812, act_state)
        struct.pack_into("<I", abuf, 2300, pvp_ovr)
        for t_idx in range(19):
            abuf[1120 + 92 + t_idx] = 29
            abuf[1120 + 112 + t_idx] = 29
        abuf[1120 + 72 + 0] = 9
        abuf[1120 + 72 + 10] = 14
        abuf[1120 + 72 + 11] = 12
        abuf[1120 + 72 + 14] = 8
        abuf[1120 + 72 + 17] = 4
        # equip node 6 -> WEAPON(subtype=5, subarg=1)
        wbuf = bytearray(0x200)
        struct.pack_into("<I", wbuf, 0, WEP_VT)
        wbuf[243] = 5
        wbuf[244] = 1
        # eq[6] at abuf + 3576: PlayerStatusController.GetEquipmentSlot scans item nodes at 3576 + 16? No, 3576 is array of node pointers? Let's verify in asm or PlayerStatusControllerTests! Wait check sub_69792C: slot table of ItemNode*!
        # Put one node pointing to WEAPON in slot 0? Let's check exact layout of 0x0069792C!
        obj_buf = bytearray(292 + 160)
        struct.pack_into("<B", obj_buf, 132, 99)
        node_buf = bytearray(32)
        struct.pack_into("<I4xII", node_buf, 4, 0x00A943BC, 0, 0)
        # Wait: in PlayerCharacter/InventoryItemData, let's check GetEquipmentSlot at 0x0069792C!
        struct.pack_into("<I", abuf, 3576 + 6 * 4, WEAPON)
        mem = make_cone_mem(0, 0) + [
            (OBJ_MAIN, bytes(obj_buf)),
            (ACTOR_A, bytes(abuf)),
            (NODE6, pack_item_node(WEAPON)),
            (WEAPON, bytes(wbuf)), (WEP_VT, bytes(wvt)),
            (0x00A8DC94, struct.pack("<I", PMT_BASE)),
            (PMT_BASE, bytes(pmt_hdr)), (PMT_RULES, bytes(rules_buf)),
            (PMT_OV_HDR, ov_hdr), (PMT_OVS, ovs_buf),
            (WEP_SPEC_STUB, wep_spec_stub), (WEP_PAT_STUB, wep_pat_stub),
            (LOS_RET, struct.pack("<I", 0)),
        ]
        _, _, cap = run(read, 0x007A19C0, 0, [ACTOR_A, 0, cat & 0xFFFF, sub_act & 0xFFFF],
                        registers={"ecx": OBJ_MAIN, "fpcw": 0x027F},
                        memory=mem, capture=[(OBJ_MAIN + 132, 72)], fs_base=FS_BASE_60)
        raw = cap[OBJ_MAIN + 132]
        ac, sa, sf = struct.unpack_from("<BBH", raw, 0)
        mt, cr, ce, er, ee = struct.unpack_from("<i4I", raw, 4)
        ox, oy, oz, outer_r, cos_h, cos_v, ha, va, inner_r = struct.unpack_from("<6f2if", raw, 28)
        cases.append({
            "label": label, "mode": "configure", "cat": cat, "sub": sub_act, "pvp": pvp_ovr,
            "actState": act_state, "yaw": yaw,
            "out": {
                "cat": ac, "sub": sa, "flags": sf, "maxTargets": mt,
                "colReq": cr, "colEx": ce, "entReq": er, "entEx": ee,
                "origin": [ox, oy, oz], "outerR": outer_r, "innerR": inner_r,
                "cosH": cos_h, "cosV": cos_v, "hAng": ha, "vAng": va,
            },
        })

    # 6. EvaluateEntityForTargetCone (0x007A2B5C)
    eval_specs = [
        ("eval_cone_match_center", (0, 2, 15), 2.0, 0x8001, 0x60000000, 0, 0, 0, 0, 0),
        ("eval_cone_miss_angle", (15, 2, 2), 2.0, 0x8001, 0x60000000, 0, 0, 0, 0, 0),
        ("eval_cone_inner_radius_ok", (0, 2, 10), 2.0, 0x8001, 0x60000000, 5.0, 0, 0, 0, 0),
        ("eval_cone_vertical_reject", (0, 12, 5), 1.0, 0x8001, 0x60000000, 0, 0, 0, 0, 0),
        ("eval_cone_battle_los_block", (0, 2, 10), 2.0, 0x8001, 0x60000000, 0, 1, 1, 0, 0),
        ("eval_cone_pve_friend_guard", (0, 2, 10), 2.0, 0x8001, 0x20000000, 0, 0, 0, 1, 2),
    ]
    for label, cand_pos, cand_rad, cflags, eflags, inner_r, battle, los_hit, g_c, g_a in eval_specs:
        sbuf = bytearray(292)
        struct.pack_into("<BBHi4If3f3f2if", sbuf, 0, 3, 0, 0, 4, 0x8000, 0, 0x60000000, 264192, 0.0,
                         0.0, 2.0, 0.0, 20.0, math.cos(math.pi / 4), math.cos(math.pi / 4), 0x2000, 0x2000, inner_r)
        cbuf = bytearray(176)
        struct.pack_into("<H", cbuf, 28, 0x1002)
        struct.pack_into("<H", cbuf, 40, g_c)
        struct.pack_into("<I", cbuf, 48, eflags)
        struct.pack_into("<3f", cbuf, 56, *cand_pos)
        struct.pack_into("<II", cbuf, 164, COL_C, 1)
        abuf = bytearray(176)
        struct.pack_into("<H", abuf, 28, 0x0001)
        struct.pack_into("<H", abuf, 40, g_a)
        struct.pack_into("<3f", abuf, 56, 0.0, 2.0, 0.0)
        struct.pack_into("<i", abuf, 96, 0)
        struct.pack_into("<II", abuf, 164, COL_A, 1)
        cc_buf = bytearray(44)
        struct.pack_into("<f8xI3f", cc_buf, 12, cand_rad, cflags, *cand_pos)
        ca_buf = bytearray(44)
        struct.pack_into("<f8xI3f", ca_buf, 12, 1.0, 0x2001, 0.0, 2.0, 0.0)
        nbuf = bytearray(16)
        struct.pack_into("<I2xH4xf", nbuf, 0, 0, 0xFFFF, 100000.0)

        mem = make_cone_mem(battle, los_hit) + [
            (SLOTS_PTR, bytes(sbuf)), (CAND_E, bytes(cbuf)), (ACTOR_A, bytes(abuf)),
            (COL_C, bytes(cc_buf)), (COL_A, bytes(ca_buf)), (NEAREST, bytes(nbuf)),
        ]
        res, _, cap = run(read, 0x007A2B5C, 0, [CAND_E, ACTOR_A, NEAREST],
                          registers={"ecx": SLOTS_PTR, "fpcw": 0x027F},
                          memory=mem, capture=[(SLOTS_PTR, 100), (NEAREST, 16)], fs_base=FS_BASE_60)
        cand_cnt = struct.unpack_from("<i", cap[SLOTS_PTR], 64)[0]
        c_eid, c_idx, c_dsq = struct.unpack_from("<HHf", cap[SLOTS_PTR], 68)
        n_idx = struct.unpack_from("<i", cap[NEAREST], 0)[0]
        n_eid = struct.unpack_from("<H", cap[NEAREST], 6)[0]
        n_dsq = struct.unpack_from("<f", cap[NEAREST], 12)[0]
        cases.append({
            "label": label, "mode": "eval_cone",
            "candPos": list(cand_pos), "candRad": cand_rad, "cFlags": cflags, "eFlags": eflags,
            "innerR": inner_r, "battle": battle, "losHit": los_hit, "gC": g_c, "gA": g_a,
            "matched": res != 0, "candCount": cand_cnt,
            "firstCand": [c_eid, c_idx, c_dsq],
            "nearest": [n_idx, n_eid, n_dsq],
        })

    write("007A19C0.json", cases)


def stage_visibility_vectors(read):
    # Batch 61: StageCellVisibility PVS, portal & frustum culling (0x0078EA2C, 0x0078EA50, 0x0083A0DC, 0x00807F04, 0x00808660, 0x00807F8C, 0x008086A8, 0x00809098)
    CAM_ADDR = 0x40160000
    PVS_HDR = 0x40161000
    CELLS_BASE = 0x40161100
    PORTAL_HDR = 0x40162000
    STATIC_ARR = 0x40163000
    ANIM_ARR = 0x40163200
    NODE0 = 0x40163400
    NODE1 = 0x40163500
    BNDS0 = 0x40163600
    BNDS1 = 0x40163700
    STATE_OBJ = 0x40164000
    MTX_STACK = 0x40165000
    PT_A = 0x40166000
    PT_B = 0x40166020
    PT_C = 0x40166040
    PT_OUT = 0x40166080
    FS_BASE_61 = 0x40167000

    cases = []
    f32 = lambda v: struct.unpack("<I", struct.pack("<f", v))[0]

    # 1. Distance helpers (0x0078EA2C, 0x0078EA50, 0x0083A0DC)
    p1 = (1.5, 2.0, -3.5)
    p2 = (-2.5, 6.0, 4.5)
    mem_d = [(PT_A, struct.pack("<3f", *p1)), (PT_B, struct.pack("<3f", *p2)),
             (PT_C, struct.pack("<3f3f", 0.0, 0.0, 0.0, 0.0, 0.0, 1.0)), (PT_OUT, bytes(16)), (FS_BASE_61, bytes(0x20))]
    d3, _, _, _ = run_extended(read, 0x0078EA2C, 0, [PT_A, PT_B], registers={"fpcw": 0x027F}, memory=mem_d, fs_base=FS_BASE_61)
    dxz, _, _, _ = run_extended(read, 0x0078EA50, 0, [PT_A, PT_B], registers={"fpcw": 0x027F}, memory=mem_d, fs_base=FS_BASE_61)
    dline, _, _, cap_l = run_extended(read, 0x0083A0DC, 0, [PT_A, PT_C, PT_OUT], registers={"fpcw": 0x027F},
                                      memory=mem_d, capture=[(PT_OUT, 12)], fs_base=FS_BASE_61)
    cases.append({
        "label": "dist_helpers", "mode": "dist",
        "p1": list(p1), "p2": list(p2),
        "dist3d": d3, "distXz": dxz, "distLine": dline,
        "closest": list(struct.unpack("<3f", cap_l[PT_OUT])),
    })

    # Helper to build a test stage scene (3 cells: cell 0 portal parent at cam, cell 1 leaf in front, cell 2 leaf behind)
    def build_vis_mem(cam_eye, cam_yaw, cam_fov, max_dist, ep2_mode, view_z_offset, subcull_flag):
        cam = bytearray(512)
        struct.pack_into("<3f", cam, 376, *cam_eye)
        struct.pack_into("<i", cam, 404, cam_yaw)
        struct.pack_into("<i", cam, 412, cam_fov)

        b0 = bytearray(48)
        struct.pack_into("<3ff", b0, 28, 0.0, 0.0, 0.0, 5.0)
        b1 = bytearray(48)
        struct.pack_into("<3ff", b1, 28, 0.0, 0.0, 0.0, 3.0)
        n0 = struct.pack("<2I3f", 0, BNDS0, 0.0, 0.0, -50.0)
        n1 = struct.pack("<2I3f", 0, BNDS1, 0.0, 0.0, -800.0)

        sarr = struct.pack("<4I", NODE0, 0, 0, 0) + struct.pack("<4I", NODE1, 0, 0, 0)
        aarr = struct.pack("<8I", NODE1, 0, 0, 0, 0, 0, 0, 0)

        # Cell 0: cellId=10 (portal parent 0x80000), center (0,0,0), r=30, static=2, anim=1, flags=0x80000 | subcull_flag
        # Cell 1: cellId=-1, center (0, 0, -80), r=10
        # Cell 2: cellId=-2, center (0, 0, 120), r=10
        # Cell 3: cellId=20 (neighbor portal), center (0, 0, -150), r=15
        c0 = bytearray(52)
        struct.pack_into("<i3f", c0, 0, 10, 0.0, 0.0, 0.0)
        struct.pack_into("<f", c0, 28, 30.0)
        struct.pack_into("<IIIII", c0, 32, STATIC_ARR, ANIM_ARR, 2, 1, 0x80000 | subcull_flag)
        c1 = bytearray(52)
        struct.pack_into("<i3f", c1, 0, -1, 0.0, 0.0, -80.0)
        struct.pack_into("<f", c1, 28, 10.0)
        c2 = bytearray(52)
        struct.pack_into("<i3f", c2, 0, -2, 0.0, 0.0, 120.0)
        struct.pack_into("<f", c2, 28, 10.0)
        c3 = bytearray(52)
        struct.pack_into("<i3f", c3, 0, 20, 0.0, 0.0, -150.0)
        struct.pack_into("<f", c3, 28, 15.0)
        cells_blob = bytes(c0) + bytes(c1) + bytes(c2) + bytes(c3)

        pvs_hdr = bytearray(24)
        struct.pack_into("<h", pvs_hdr, 8, 4)
        struct.pack_into("<fI", pvs_hdr, 12, max_dist, CELLS_BASE)

        # Portal table: 1 entry (cellId=10, count=1, idx=0) followed by short[1] = [20]
        portal_blob = struct.pack("<II3ih", 0, 1, 10, 1, 0, 20)

        # Top matrix on MTX_STACK = translation(0, 0, view_z_offset)
        view_mtx = (
            1.0, 0.0, 0.0, 0.0,
            0.0, 1.0, 0.0, 0.0,
            0.0, 0.0, 1.0, 0.0,
            0.0, 0.0, view_z_offset, 1.0,
        )
        mtx_buf = bytearray(512)
        struct.pack_into("<16f", mtx_buf, 0, *view_mtx)

        return [
            (CAM_ADDR, bytes(cam)), (0x00A48A54, struct.pack("<I", CAM_ADDR)),
            (PVS_HDR, bytes(pvs_hdr)), (0x00AAFCA4, struct.pack("<I", PVS_HDR)),
            (CELLS_BASE, cells_blob),
            (PORTAL_HDR, portal_blob), (0x00AAFC4C, struct.pack("<I", PORTAL_HDR)),
            (STATIC_ARR, sarr), (ANIM_ARR, aarr),
            (NODE0, n0), (NODE1, n1), (BNDS0, bytes(b0)), (BNDS1, bytes(b1)),
            (STATE_OBJ, bytes(64)),
            (MTX_STACK, bytes(mtx_buf)),
            (0x00AF0328, struct.pack("<I", MTX_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 1)),
            (0x00AEB400, bytes(0x200)), (0x00AC9D00, bytes(0x400)),
            (0x00AAFDB8, struct.pack("<I", ep2_mode)),
            (0x00A11490, struct.pack("<f", 0.0)),
            (0x00A11494, struct.pack("<f", 0.0)),
            (0x00A1148C, struct.pack("<f", 50.0)),
            (FS_BASE_61, bytes(0x20)),
        ]

    # 2. IsPointWithinDepthClip (0x00808660) & IsSphereNearFrustumEdge (0x00807F04)
    for label, pt, vz, expected in [
        ("depth_clip_in", (0.0, 0.0, -50.0), 0.0, True),
        ("depth_clip_behind", (0.0, 0.0, 10.0), 0.0, False),
        ("depth_clip_too_far", (0.0, 0.0, -12000.0), 0.0, False),
    ]:
        mem = build_vis_mem((0, 0, 0), 0, 0x2000, 500.0, 0, vz, 0)
        mem.append((PT_A, struct.pack("<3f", *pt)))
        res, _, _ = run(read, 0x00808660, 0, [PT_A, f32(10000.0), f32(100.0)],
                        registers={"fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_61)
        cases.append({"label": label, "mode": "depth_clip", "pt": list(pt), "expected": res != 0})

    for label, sph, to_s, edge_d, rad in [
        ("frustum_edge_hit", (4.0, 0.0, -10.0), (0.2, 0.0, -0.98), (0.3, 0.0, -0.95), 5.0),
        ("frustum_edge_miss", (20.0, 0.0, -10.0), (0.8, 0.0, -0.6), (0.0, 0.0, -1.0), 5.0),
        ("frustum_edge_back", (0.0, 0.0, 10.0), (0.0, 0.0, 1.0), (0.0, 0.0, -1.0), 5.0),
    ]:
        mem = build_vis_mem((0, 0, 0), 0, 0x2000, 500.0, 0, 0.0, 0)
        mem += [(PT_A, struct.pack("<3f", *sph)), (PT_B, struct.pack("<3f", *to_s)), (PT_C, struct.pack("<3f", *edge_d))]
        res, _, _ = run(read, 0x00807F04, 0, [PT_A, PT_B, PT_C, f32(rad)],
                        registers={"fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_61)
        cases.append({"label": label, "mode": "frustum_edge", "sph": list(sph), "toS": list(to_s), "edgeD": list(edge_d), "rad": rad, "expected": res != 0})

    # 3. EvaluatePortalVisibility (0x008086A8), EvaluateFrustumAndDepthCells (0x00807F8C), EvaluateAllCellsFallback (0x00809098)
    for label, fn_addr, cam_eye, ep2_mode, subcull in [
        ("portal_visible", 0x008086A8, (0.0, 0.0, 0.0), 0, 0),
        ("portal_fallback_far", 0x008086A8, (0.0, 0.0, -50.0), 0, 0),
        ("frustum_depth_subcull", 0x00807F8C, (0.0, 0.0, 0.0), 0, 0x100000),
        ("all_cells_ep2_bias", 0x00809098, (0.0, 0.0, -50.0), 2, 0),
    ]:
        mem = build_vis_mem(cam_eye, 0, 0x2000, 500.0, ep2_mode, 0.0, subcull)
        _, _, cap = run(read, fn_addr, 0, [], registers={"ecx": STATE_OBJ, "fpcw": 0x027F},
                        memory=mem, capture=[(STATE_OBJ, 32), (CELLS_BASE, 52 * 4), (STATIC_ARR, 32), (ANIM_ARR, 32)],
                        fs_base=FS_BASE_61)
        vis_cnt = struct.unpack_from("<i", cap[STATE_OBJ], 28)[0]
        cflags = [struct.unpack_from("<I", cap[CELLS_BASE], idx * 52 + 48)[0] for idx in range(4)]
        s0_f = struct.unpack_from("<I", cap[STATIC_ARR], 12)[0]
        s1_f = struct.unpack_from("<I", cap[STATIC_ARR], 28)[0]
        a0_f = struct.unpack_from("<I", cap[ANIM_ARR], 28)[0]
        cases.append({
            "label": label, "mode": "cull_pass", "fn": f"0x{fn_addr:08X}",
            "camEye": list(cam_eye), "ep2": ep2_mode, "subcull": subcull,
            "visCount": vis_cnt, "cellFlags": cflags, "statFlags": [s0_f, s1_f], "animFlags": a0_f,
        })

    write("008086A8.json", cases)


def target_lock_commit_vectors(read):
    """Batch 62: 0x007B9EC8, 0x007B9F70, 0x0069862C, 0x007A2A1C, 0x007A2548, 0x007A2290."""
    cases = []
    f32 = u32_from_float
    FS_BASE_62 = 0x5000E000

    # 1. Runtime handle bitmask helpers: 0x007B9EC8 (Set) and 0x007B9F70 (Has)
    CSTATE = 0x50001000
    HANDLES = 0x50001200
    for label, entry_cnt, part_idx, slot, init_mask in [
        ("bit_set_valid", 3, 1, 5, 0x00000001),
        ("bit_already_set", 3, 1, 5, 0x00000021),
        ("bit_slot_oob", 3, 1, 12, 0x00000000),
        ("bit_part_oob", 3, 3, 2, 0x00000000),
    ]:
        cs = bytearray(0xB0)
        struct.pack_into("<I", cs, 0x9C, HANDLES)
        struct.pack_into("<i", cs, 0xA8, entry_cnt)
        hbuf = struct.pack("<3I", init_mask, init_mask, init_mask)
        mem = [(CSTATE, bytes(cs)), (HANDLES, hbuf)]
        has_before, _, _ = run(read, 0x007B9F70, 0, [part_idx, slot], registers={"ecx": CSTATE}, memory=mem)
        _, _, cap = run(read, 0x007B9EC8, 0, [part_idx, slot], registers={"ecx": CSTATE}, memory=mem, capture=[(HANDLES, 12)])
        mem_after = [(CSTATE, bytes(cs)), (HANDLES, bytes(cap[HANDLES]))]
        has_after, _, _ = run(read, 0x007B9F70, 0, [part_idx, slot], registers={"ecx": CSTATE}, memory=mem_after)
        cases.append({
            "mode": "runtime_bit",
            "label": label,
            "entryCount": entry_cnt,
            "partIndex": part_idx,
            "playerSlot": slot,
            "initMask": init_mask,
            "hasBefore": has_before != 0,
            "hasAfter": has_after != 0,
            "maskWord": struct.unpack_from("<I", cap[HANDLES], min(max(part_idx, 0), 2) * 4)[0],
        })

    # 2. PlayerSlotBinding.TryResolve (0x0069862C)
    BINDING = 0x50001400
    PLAYER_A = 0x50002000
    for label, slot, present in [
        ("resolve_hit", 2, True),
        ("resolve_empty", 3, False),
        ("resolve_oob", 12, False),
    ]:
        ptrs = bytearray(48)
        if present and slot < 12:
            struct.pack_into("<I", ptrs, slot * 4, PLAYER_A)
        bind = struct.pack("<HI", slot, 0x12345678)
        res, _, cap = run(
            read, 0x0069862C, 0, [],
            registers={"ecx": BINDING},
            memory=[(0x00A94254, bytes(ptrs)), (BINDING, bind), (PLAYER_A, bytes(0x500))],
            capture=[(BINDING, 8)],
        )
        cases.append({
            "mode": "resolve_slot",
            "label": label,
            "slot": slot,
            "present": present,
            "returned": res != 0,
            "resolvedNonZero": struct.unpack_from("<I", cap[BINDING], 4)[0] != 0,
        })

    # 3. SortCandidatesRange (0x007A2A1C)
    ARR = 0x50001800
    raw_cands = [
        (0x1005, 0, 90.0),
        (0x1001, 2, 10.0),
        (0x1003, 1, 50.0),
        (0x1002, 0, 10.0),
        (0x1004, 1, 30.0),
        (0x1000, 0, 2.5),
    ]
    arr_bytes = b"".join(struct.pack("<HHf", eid, col, d) for eid, col, d in raw_cands)
    _, _, cap = run(
        read, 0x007A2A1C, 0, [ARR, 0, len(raw_cands) - 1],
        registers={"ecx": 0x50001900, "fpcw": 0x027F},
        memory=[(ARR, arr_bytes), (0x50001900, bytes(16))],
        capture=[(ARR, len(arr_bytes))],
    )
    sorted_out = [
        {"entityId": eid, "collider": col, "distSq": float_bits(d)}
        for eid, col, d in (struct.unpack_from("<HHf", cap[ARR], i * 8) for i in range(len(raw_cands)))
    ]
    cases.append({
        "mode": "sort_range",
        "label": "quicksort_6",
        "input": [{"entityId": e, "collider": c, "distSq": float_bits(d)} for e, c, d in raw_cands],
        "expected": sorted_out,
    })

    # Helper to construct PlayerTargetLockBank + entities for 0x007A2548 & 0x007A2290
    CTRL = 0x50003000
    BANK = 0x50004000
    ENT_A = 0x50006000
    ENT_B = 0x50006400
    CSTATE_A = 0x50007000
    CSTATE_B = 0x50007200
    ENTRIES_A = 0x50007400
    ENTRIES_B = 0x50007600
    HANDLES_A = 0x50007800
    HANDLES_B = 0x50007A00

    def build_commit_env(bank_flags, slot0_cat, slot0_flags, slot0_max, slot0_cands, auto_id=0xFFFF, auto_col=0,
                         prim_id=0xFFFF, prev_id=0xFFFF, prev_cat=0, prev_sub=0, ent_a_flags0=0x08000000,
                         ent_a_flags1=0x0, handles_a=(0, 0), slot1_cands=None):
        player = bytearray(0x500)
        struct.pack_into("<I", player, 0x45C, BANK)

        ctrl = bytearray(0x40)
        struct.pack_into("<HI", ctrl, 0x1C, 0, PLAYER_A)

        ptrs = bytearray(48)
        struct.pack_into("<I", ptrs, 0, PLAYER_A)

        ea = bytearray(0x200)
        struct.pack_into("<H", ea, 0x1C, 0x1001)
        struct.pack_into("<I", ea, 0x98, 7)
        struct.pack_into("<III", ea, 0x9C, HANDLES_A, 0, ENTRIES_A)
        struct.pack_into("<i", ea, 0xA8, 2)

        eb = bytearray(0x200)
        struct.pack_into("<H", eb, 0x1C, 0x1002)
        struct.pack_into("<I", eb, 0x98, 3)
        struct.pack_into("<III", eb, 0x9C, HANDLES_B, 0, ENTRIES_B)
        struct.pack_into("<i", eb, 0xA8, 1)

        csa = bytearray(0xB0)
        struct.pack_into("<I", csa, 0x9C, HANDLES_A)
        struct.pack_into("<II", csa, 0xA4, ENTRIES_A, 2)

        csb = bytearray(0xB0)
        struct.pack_into("<I", csb, 0x9C, HANDLES_B)
        struct.pack_into("<II", csb, 0xA4, ENTRIES_B, 1)

        ents_a = bytearray(44 * 2)
        struct.pack_into("<I", ents_a, 0x18, ent_a_flags0)
        struct.pack_into("<I", ents_a, 44 + 0x18, ent_a_flags1)

        ents_b = bytearray(44)
        struct.pack_into("<I", ents_b, 0x18, 0x08000000)

        tbl = bytearray(4 * 16)
        struct.pack_into("<II", tbl, 0, ENT_A, ENT_B)

        bank = bytearray(0x10C0)
        struct.pack_into("<IH", bank, 0x1C, bank_flags, 0)
        # Slot 0 (+0x84)
        s0 = 0x84
        struct.pack_into("<BBHi", bank, s0, slot0_cat, 2, slot0_flags, slot0_max)
        struct.pack_into("<i", bank, s0 + 0x40, len(slot0_cands))
        for idx, (eid, col, d) in enumerate(slot0_cands):
            struct.pack_into("<HHf", bank, s0 + 0x44 + idx * 8, eid, col, d)
        # Slot 1 (+0x84 + 0x124)
        s1 = 0x84 + 0x124
        if slot1_cands:
            struct.pack_into("<BBHi", bank, s1, 0, 1, 1, 2)
            struct.pack_into("<i", bank, s1 + 0x40, len(slot1_cands))
            for idx, (eid, col, d) in enumerate(slot1_cands):
                struct.pack_into("<HHf", bank, s1 + 0x44 + idx * 8, eid, col, d)

        struct.pack_into("<BB2xHHBB2xH", bank, 0x1088, 0, 0, prim_id, 0, prev_cat, prev_sub, prev_id)
        struct.pack_into("<HH", bank, 0x1098, auto_id, auto_col)
        struct.pack_into("<HHff", bank, 0x10A4, 0xFFFF, 0x1001, 0.0, 42.5)

        return [
            (CTRL, bytes(ctrl)),
            (PLAYER_A, bytes(player)),
            (BANK, bytes(bank)),
            (0x00A94254, bytes(ptrs)),
            (ENT_A, bytes(ea)),
            (ENT_B, bytes(eb)),
            (CSTATE_A, bytes(csa)),
            (CSTATE_B, bytes(csb)),
            (ENTRIES_A, bytes(ents_a)),
            (ENTRIES_B, bytes(ents_b)),
            (HANDLES_A, struct.pack("<2I", *handles_a)),
            (HANDLES_B, struct.pack("<I", 0)),
            (0x00AAD720, bytes(tbl)),
            (0x00AAE160, struct.pack("<4i", 0, 2, 0, 2)),
            (FS_BASE_62, bytes(0x20)),
        ]

    # 4. CommitSlotLocks (0x007A2548) standalone
    # Case A: ActionCategory=1 copies TargetSubType=7, primary unchanged (same as prev -> no marker spawn!), part0 flags&2=0, part1 flags&2=1
    mem_c1 = build_commit_env(
        bank_flags=0, slot0_cat=1, slot0_flags=0, slot0_max=3,
        slot0_cands=[(0x1001, 0, 12.0), (0x1001, 1, 30.0), (0x1002, 0, 45.0)],
        prev_id=0x1001, prev_cat=1, prev_sub=7, ent_a_flags0=0x08000000, ent_a_flags1=0,
    )
    _, _, cap1 = run(
        read, 0x007A2548, 0, [0], registers={"ecx": BANK, "fpcw": 0x027F},
        memory=mem_c1, capture=[(BANK, 0x10B0), (ENTRIES_A, 88), (HANDLES_A, 8)], fs_base=FS_BASE_62,
    )
    b1 = cap1[BANK]
    s0_cnt = struct.unpack_from("<i", b1, 0x84 + 0x9C)[0]
    cases.append({
        "mode": "commit_slot",
        "label": "commit_action1_and_flag_bits",
        "bankFlags": 0, "slotCat": 1, "slotMax": 3,
        "cands": [(0x1001, 0, 12.0), (0x1001, 1, 30.0), (0x1002, 0, 45.0)],
        "prevId": 0x1001, "prevCat": 1, "prevSub": 7,
        "subActionOut": b1[0x85],
        "committedCount": s0_cnt,
        "committed": [
            {"entityId": e, "collider": c, "distSq": float_bits(d), "flags": fl}
            for e, c, d, fl in (struct.unpack_from("<HHfI", b1, 0x84 + 0xA0 + i * 12) for i in range(s0_cnt))
        ],
        "sentinelEntity": struct.unpack_from("<H", b1, 0x84 + 0xA0 + s0_cnt * 12)[0],
        "primaryId": struct.unpack_from("<H", b1, 0x108C)[0],
        "primarySub": b1[0x1089],
        "entAEntry0Flags": struct.unpack_from("<I", cap1[ENTRIES_A], 0x18)[0],
        "entAMask0": struct.unpack_from("<I", cap1[HANDLES_A], 0)[0],
    })

    # Case B: AutoLockEntityId restricts MaxTargets=1 cleanly & mode=1 clears bit0
    mem_c2 = build_commit_env(
        bank_flags=2, slot0_cat=0, slot0_flags=0, slot0_max=1,
        slot0_cands=[(0x1002, 0, 5.0), (0x1001, 0, 20.0)],
        auto_id=0x1001, auto_col=0, prim_id=0x1001,
    )
    _, _, cap2 = run(
        read, 0x007A2548, 0, [0], registers={"ecx": BANK, "fpcw": 0x027F},
        memory=mem_c2, capture=[(BANK, 0x10B0)], fs_base=FS_BASE_62,
    )
    b2 = cap2[BANK]
    s0_cnt2 = struct.unpack_from("<i", b2, 0x84 + 0x9C)[0]
    cases.append({
        "mode": "commit_slot",
        "label": "commit_autolock_filter",
        "bankFlags": 2, "slotCat": 0, "slotMax": 1,
        "cands": [(0x1002, 0, 5.0), (0x1001, 0, 20.0)],
        "autoId": 0x1001, "primIdIn": 0x1001,
        "committedCount": s0_cnt2,
        "committed": [
            {"entityId": e, "collider": c, "distSq": float_bits(d), "flags": fl}
            for e, c, d, fl in (struct.unpack_from("<HHfI", b2, 0x84 + 0xA0 + i * 12) for i in range(s0_cnt2))
        ],
    })

    # 5. SortAndCommitAllSlots (0x007A2290) full sweep
    mem_full = build_commit_env(
        bank_flags=2, slot0_cat=0, slot0_flags=0, slot0_max=2,
        slot0_cands=[(0x1002, 0, 80.0), (0x1001, 0, 15.0)],
        slot1_cands=[(0x1002, 0, 99.0), (0x1001, 1, 20.0)],  # SlotFlags=1 skips sort!
    )
    _, _, cap_full = run(
        read, 0x007A2290, 0, [], registers={"ecx": CTRL, "fpcw": 0x027F},
        memory=mem_full, capture=[(BANK, 0x10B0)], fs_base=FS_BASE_62,
    )
    bf = cap_full[BANK]
    cases.append({
        "mode": "full_sweep",
        "label": "sort_and_commit_rollout",
        "slot0FirstCommitted": list(struct.unpack_from("<HH", bf, 0x84 + 0xA0)),
        "slot0SecondCommitted": list(struct.unpack_from("<HH", bf, 0x84 + 0xA0 + 12)),
        "slot1FirstCommittedUnsorted": list(struct.unpack_from("<HH", bf, 0x84 + 0x124 + 0xA0)),
        "prevLockWord": struct.unpack_from("<H", bf, 0x10A4)[0],
        "prevLockDistSq": float_bits(struct.unpack_from("<f", bf, 0x10A8)[0]),
        "slot0CandCountAfter": struct.unpack_from("<i", bf, 0x84 + 0x40)[0],
        "slot0CommitCountAfter": struct.unpack_from("<i", bf, 0x84 + 0x9C)[0],
        "slot0ResetEntity0": struct.unpack_from("<H", bf, 0x84 + 0x44)[0],
    })

    write("007A2290.json", cases)


def keyboard_action_vectors(read):
    """Batch 63: 0x00708BD4 (+ 0x0078F380, 0x007917B8, 0x00791B34, 0x00791B48, 0x007BFCE4, 0x007BFFF8, 0x007C00C4..DC)."""
    cases = []

    def patch_thunk_6c1bd4(flags_word):
        # 0x006C1BD4 returns 0x50002000 pointing to client save struct where +0x10 holds flags_word.
        # Patch client slot table 0x00A95DF8 = 0x50002000 and read 0x006C1BD4: let's provide SysRecord!
        return [
            (0x00A95DF8, struct.pack("<I", 0x50002000)),
            (0x50002000, struct.pack("<IIIIII", 0, 0, 0, 0, flags_word, 0)),
        ]

    KBD_ADDR = 0x00A9CAA0
    PROF_PTR = 0x00A9CCCC
    PROF_OBJ = 0x50003000
    BIND_ARR = 0x50003400
    OUT_BIT = 0x50004000
    OUT_LST = 0x50004004

    def build_kbd_mem(locale, opt_flags, kbd_flags, ime_flag, global_scan_flag, bit_keys, list_keys,
                      custom_bindings, has_profile=True, has_custom_arr=True, cache_flags=0):
        kbd = bytearray(0x100)
        kbd[2] = len(list_keys)
        for i, k in enumerate(list_keys):
            kbd[133 + i] = k
        for k in bit_keys:
            word = k >> 5
            bit = k & 31
            cur = struct.unpack_from("<I", kbd, 0x90 + word * 4)[0]
            struct.pack_into("<I", kbd, 0x90 + word * 4, cur | (1 << bit))
        cur_152 = struct.unpack_from("<I", kbd, 152)[0]
        struct.pack_into("<I", kbd, 152, cur_152 | kbd_flags)

        barr = bytearray(40 * 8)
        for idx, mod, scan in custom_bindings:
            struct.pack_into("<II", barr, idx * 8, mod, scan)

        mem = patch_thunk_6c1bd4(opt_flags) + [
            (KBD_ADDR, bytes(kbd)),
            (0x00A9CAA1, struct.pack("<B", ime_flag)),
            (0x009FF3D4, struct.pack("<B", locale)),
            (0x00A97F20, struct.pack("<B", cache_flags)),
            (PROF_PTR, struct.pack("<I", PROF_OBJ if has_profile else 0)),
            (PROF_OBJ, struct.pack("<I", BIND_ARR if has_custom_arr else 0)),
            (BIND_ARR, bytes(barr)),
            (0x00A9C4F4, struct.pack("<I", 0)),
            (OUT_BIT, struct.pack("<I", 0)),
            (OUT_LST, struct.pack("<I", 0)),
        ]
        return mem

    custom_sample = [
        (6, 0, 0x1E), (7, 0, 0x1F), (8, 0, 0x20),
        (10, 0, 0x21), (11, 0, 0x22), (12, 0, 0x23), (13, 0, 0x24),
        (15, 0, 0x25), (16, 0, 0x26), (17, 0, 0x27), (19, 0, 0x28),
        (31, 0, 0x29),
    ]

    scenarios = [
        ("null_profile", 0, 0, 0, 0, 0, [0x1E, 0x51], [0x1F], custom_sample, False, True),
        ("locale0_custom", 0, 0, 0, 0, 0, [0x1E, 0x21, 0x24, 0x51, 0x29], [0x1F, 0x20, 0x22, 0x23, 0x51], custom_sample, True, True),
        ("locale0_defaults_guard_blocked", 0, 0x01000000 | 0x02000000, 0x100000, 0, 0, [0x61, 0x50, 0x4B, 0x5E, 0x51], [0x06, 0x5D, 0x5F, 0x4B], [(6, 1, 0x1E)], True, True),
        ("locale0_ime_global_blocks_7_31", 0, 0, 0x08000000 | 0x00800000, 1, 0x00800000, [0x1E, 0x1F, 0x20, 0x29], [0x1F, 0x29], custom_sample, True, True),
        ("locale1_swap_16_17", 1, 0x00800000, 0, 0, 0, [0x25, 0x26, 0x28], [0x27, 0x20], custom_sample, True, True),
        ("locale1_no_swap", 1, 0, 0, 0, 0, [0x25, 0x26, 0x27, 0x28], [0x26], custom_sample, True, True),
        ("locale2_custom_table", 2, 0, 0, 0, 0, [0x21, 0x24, 0x1F], [0x22, 0x23, 0x1E], custom_sample, True, True),
        ("locale3_table", 3, 0, 0, 0, 0, [0x21, 0x1F, 0x12, 0x51], [0x56, 0x22], custom_sample, True, True),
        ("locale4_table", 4, 0, 0, 0, 0, [0x55, 0x24, 0x1E], [0x54, 0x56, 0x23], custom_sample, True, True),
        ("locale5_table", 5, 0, 0, 0, 0, [0x21, 0x22, 0x1E], [0x24, 0x1F], custom_sample, True, True),
        ("locale6_table", 6, 0, 0, 0, 0, [0x23, 0x1F], [0x21, 0x24], custom_sample, True, True),
        ("locale7_table", 7, 0, 0, 0, 0, [0x08, 0x09, 0x51, 0x1E], [0x08, 0x22, 0x21], custom_sample, True, True),
    ]

    for (label, loc, opt, kflags, ime, gscan, bits, lst, cands, has_prof, has_arr) in scenarios:
        mem = build_kbd_mem(loc, opt, kflags, ime, gscan, bits, lst, cands, has_prof, has_arr, cache_flags=0)
        _, _, cap = run(
            read, 0x00708BD4, 0, [],
            registers={"eax": OUT_BIT, "edx": OUT_LST},
            memory=mem,
            capture=[(OUT_BIT, 4), (OUT_LST, 4), (0x00A97F20, 1)],
        )
        cases.append({
            "label": label,
            "locale": loc,
            "optionFlags": opt,
            "keyboardFlags": kflags,
            "imeFlag": ime,
            "globalScanFlag": gscan,
            "bitKeys": bits,
            "listKeys": lst,
            "customBindings": [[i, m, s] for i, m, s in cands],
            "hasProfile": has_prof,
            "hasCustomArray": has_arr,
            "outBitmask": struct.unpack("<I", cap[OUT_BIT])[0],
            "outList": struct.unpack("<I", cap[OUT_LST])[0],
            "cacheFlags": cap[0x00A97F20][0],
        })

    write("00708BD4.json", cases)


def swatch_beat_and_sound_test_vectors(read):
    """Batch 64: 0x0077B950..0x0077BC80 (SwatchBeatClock) & 0x0077BC98..0x0077BF30 (SoundTestRegistry)."""
    cases = []
    f32 = u32_from_float

    def make_localtime_hook(year, month, day, hour, minute, second, dow=6):
        def hook(uc, address, size, user_data):
            if address == 0x0083ACE8:
                esp = uc.reg_read(UC_X86_REG_ESP)
                ret_addr, out_ptr = struct.unpack("<II", uc.mem_read(esp, 8))
                rec = struct.pack("<HBBBBBH", year, month, day, hour, minute, second, dow)
                uc.mem_write(out_ptr, rec + b"\x00" * (12 - len(rec)))
                uc.reg_write(UC_X86_REG_ESP, esp + 4)
                uc.reg_write(UC_X86_REG_EIP, ret_addr)
        return hook

    # 1. ResetBeatClock (0x0077BC80)
    _, _, cap_rst = run(
        read, 0x0077BC80, 0, [],
        memory=[(0x00A9B1E8, struct.pack("<i", 12345)), (0x00A9B1EC, struct.pack("<I", f32(3.5)))],
        capture=[(0x00A9B1E8, 4), (0x00A9B1EC, 4)],
    )
    cases.append({
        "mode": "beat_reset",
        "label": "reset_defaults",
        "offsetTicks": struct.unpack("<i", cap_rst[0x00A9B1E8])[0],
        "timerBits": struct.unpack("<I", cap_rst[0x00A9B1EC])[0],
    })

    # 2. ParseTwoDigitAscii (0x0077BC60) via register eax (wrapper 0x0077BC5C via stack)
    DIG_PTR = 0x50001000
    for label, pair_bytes in [
        ("digits_00", b"00"),
        ("digits_09", b"09"),
        ("digits_23", b"23"),
        ("digits_59", b"59"),
        ("digits_signed_high", b"\xFF\x80"),
    ]:
        eax, _, _ = run(read, 0x0077BC60, 0, [], registers={"eax": DIG_PTR}, memory=[(DIG_PTR, pair_bytes + b"\x00\x00")])
        cases.append({
            "mode": "parse_digits",
            "label": label,
            "bytes": list(pair_bytes),
            "result": ctypes.c_int32(eax).value,
        })

    # 3. ParseServerTimestampTicks (0x0077BBFC)
    STR_PTR = 0x50001100
    for label, text in [
        ("ts_midnight", b"2026:11:28: 00:00:00\x00"),
        ("ts_midday", b"2026:11:28: 12:34:56\x00"),
        ("ts_endday", b"2026:11:28: 23:59:59\x00"),
    ]:
        eax, _, _ = run(read, 0x0077BBFC, 0, [], registers={"eax": STR_PTR}, memory=[(STR_PTR, text)])
        cases.append({
            "mode": "parse_timestamp",
            "label": label,
            "recordHex": text[:20].hex(),
            "ticks": ctypes.c_int32(eax).value,
        })

    # 4. SyncFromServerTimestamp (0x0077BB68) -> BeatTicks (0x0077B950) & GetSwatchBeat (0x0077BAB4)
    for label, loc_hms, srv_text, q_hms in [
        ("sync_utc_to_bmt", (0, 0, 0), b"2026:11:28: 00:00:00\x00", (0, 0, 0)),
        ("sync_wrap_midnight", (23, 50, 0), b"2026:11:28: 00:05:00\x00", (23, 59, 59)),
        ("sync_midday_diff", (18, 15, 30), b"2026:11:28: 06:15:30\x00", (18, 15, 30)),
        ("sync_sub_negative_step", (23, 0, 0), b"2026:11:28: 00:00:00\x00", (5, 30, 0)),
    ]:
        sync_hook = make_localtime_hook(2026, 11, 28, *loc_hms)
        _, _, cap_sync = run(
            read, 0x0077BB68, 0, [STR_PTR],
            memory=[(STR_PTR, srv_text), (0x00A9B1E8, struct.pack("<i", 0))],
            capture=[(0x00A9B1E8, 4)],
            code_hook=sync_hook,
        )
        synced_offset = struct.unpack("<i", cap_sync[0x00A9B1E8])[0]
        q_hook = make_localtime_hook(2026, 11, 28, *q_hms)
        ticks_eax, _, _ = run(read, 0x0077B950, 0, [], memory=[(0x00A9B1E8, struct.pack("<i", synced_offset))], code_hook=q_hook)
        beat_eax, _, _ = run(read, 0x0077BAB4, 0, [], memory=[(0x00A9B1E8, struct.pack("<i", synced_offset))], code_hook=q_hook)
        cases.append({
            "mode": "sync_and_beat",
            "label": label,
            "localTime": list(loc_hms),
            "recordHex": srv_text[:20].hex(),
            "queryTime": list(q_hms),
            "offsetTicks": synced_offset,
            "beatTicks": ctypes.c_int32(ticks_eax).value,
            "swatchBeat": ctypes.c_int32(beat_eax).value,
        })

    # 5. Direct BeatTicks/SwatchBeat on seeded offsets (including negative ticks)
    for label, offset_val, q_hms in [
        ("beat_neg_small", -5184, (0, 0, 0)),
        ("beat_neg_large", -3000000, (0, 0, 0)),
        ("beat_max_day", 0, (23, 59, 59)),
    ]:
        q_hook = make_localtime_hook(2026, 11, 28, *q_hms)
        ticks_eax, _, _ = run(read, 0x0077B950, 0, [], memory=[(0x00A9B1E8, struct.pack("<i", offset_val))], code_hook=q_hook)
        beat_eax, _, _ = run(read, 0x0077BAB4, 0, [], memory=[(0x00A9B1E8, struct.pack("<i", offset_val))], code_hook=q_hook)
        cases.append({
            "mode": "seeded_beat",
            "label": label,
            "offsetTicks": offset_val,
            "queryTime": list(q_hms),
            "beatTicks": ctypes.c_int32(ticks_eax).value,
            "swatchBeat": ctypes.c_int32(beat_eax).value,
        })

    # 6. PackAlphaColorBits (0x0077B9A8 stack entry -> 0x0077B9AC)
    for label, alpha in [
        ("alpha_zero", 0.0),
        ("alpha_quarter", 0.25),
        ("alpha_half", 0.5),
        ("alpha_one", 1.0),
        ("alpha_neg", -0.5),
    ]:
        eax, _, _ = run(read, 0x0077B9A8, 0, [f32(alpha)], registers={"fpcw": 0x027F})
        cases.append({"mode": "pack_alpha", "label": label, "alpha": alpha, "result": eax})

    # 7. GetBeatHudOffsetY (0x0077BAF8)
    for label, scene_id in [("hud_scene_lobby", 0x0B), ("hud_scene_city", 0x03), ("hud_scene_zero", 0x00)]:
        val, _, _, _ = run_extended(read, 0x0077BAF8, 0, [], registers={"fpcw": 0x027F}, memory=[(0x00AAB384, struct.pack("<I", scene_id))])
        cases.append({"mode": "hud_y", "label": label, "scene": scene_id, "result": val})

    # 8. SoundTestRegistry (0x0077BC98..0x0077BF30)
    CHAR_BUF = 0x50020000
    OUT_MASK = 0x50001200

    def run_sound_op(kind, arg_val, init_flags_qword, char_attached=True):
        buf = bytearray(0xBAA4)
        struct.pack_into("<Q", buf, 0xBA94, init_flags_qword)
        mem = [(0x00A95E44, struct.pack("<I", CHAR_BUF if char_attached else 0)), (OUT_MASK, struct.pack("<I", 0))]
        if char_attached:
            mem.append((CHAR_BUF, bytes(buf)))
        cap_targets = [(CHAR_BUF + 0xBA94, 8)] if char_attached else []
        if kind == "location":
            eax, _, cap = run(read, 0x0077BE50, 0, [arg_val, OUT_MASK], memory=mem, capture=cap_targets + [(OUT_MASK, 4)])
            return eax, struct.unpack("<I", cap[OUT_MASK])[0], init_flags_qword
        if kind == "is_unlocked":
            eax, _, _ = run(read, 0x0077BF30, 0, [arg_val], memory=mem)
            return eax, 0, init_flags_qword
        if kind == "query_playable":
            eax, _, _ = run(read, 0x0077BCC8, 0, [arg_val], memory=mem)
            return eax, 0, init_flags_qword
        if kind == "unlock_track":
            _, _, cap = run(read, 0x0077BDD8, 0, [arg_val], memory=mem, capture=cap_targets)
            return 0, 0, struct.unpack("<Q", cap[CHAR_BUF + 0xBA94])[0]
        if kind == "unlock_area":
            _, _, cap = run(read, 0x0077BE98, 0, [arg_val], memory=mem, capture=cap_targets)
            return 0, 0, struct.unpack("<Q", cap[CHAR_BUF + 0xBA94])[0]
        if kind == "unlock_filename":
            fname_bytes = arg_val.encode("ascii") + b"\x00"
            mem.append((STR_PTR, fname_bytes))
            _, _, cap = run(read, 0x0077BCDC, 0, [STR_PTR], memory=mem, capture=cap_targets)
            return 0, 0, struct.unpack("<Q", cap[CHAR_BUF + 0xBA94])[0]
        raise ValueError(kind)

    for label, tid in [("loc_neg1", -1), ("loc_0", 0), ("loc_31", 31), ("loc_32", 32), ("loc_48", 48), ("loc_49", 49)]:
        ptr_val, mask_val, _ = run_sound_op("location", tid, 0)
        expected_off = (ptr_val - CHAR_BUF) if ptr_val != 0 else 0
        cases.append({"mode": "sound_loc", "label": label, "trackId": tid, "valid": ptr_val != 0, "offset": expected_off, "mask": mask_val})

    for label, tid in [("name_neg1", -1), ("name_0", 0), ("name_10", 10), ("name_48", 48), ("name_49", 49)]:
        t_ptr, _, _ = run(read, 0x0077BC98, 0, [tid])
        f_ptr, _, _ = run(read, 0x0077BCB0, 0, [tid])
        title = None
        if t_ptr != 0:
            raw = bytearray()
            for i in range(128):
                ch = read(t_ptr + i * 2, 2)
                if ch == b"\x00\x00":
                    break
                raw.extend(ch)
            title = raw.decode("utf-16-le")
        fname = None
        if f_ptr != 0:
            raw = bytearray()
            for i in range(64):
                c = read(f_ptr + i, 1)[0]
                if c == 0:
                    break
                raw.append(c)
            fname = raw.decode("ascii")
        cases.append({"mode": "sound_names", "label": label, "trackId": tid, "title": title, "filename": fname})

    for label, op, arg, init_q in [
        ("unlock_track_11_chain", "unlock_track", 11, 0),
        ("unlock_track_2_multi", "unlock_track", 2, 0),
        ("unlock_track_36_highword", "unlock_track", 36, 0),
        ("unlock_track_48_crossword", "unlock_track", 48, 0),
        ("unlock_track_already_set", "unlock_track", 11, 1 << 11),
        ("unlock_track_oob_neg", "unlock_track", -1, 0),
        ("unlock_track_oob_49", "unlock_track", 49, 0),
        ("unlock_area_0", "unlock_area", 0, 0),
        ("unlock_area_4", "unlock_area", 4, 0),
        ("unlock_area_7_high", "unlock_area", 7, 0),
        ("unlock_area_11_zero", "unlock_area", 11, 0),
        ("unlock_area_oob_12", "unlock_area", 12, 0),
        ("unlock_file_forest_b", "unlock_filename", "forest_b.adx", 0),
        ("unlock_file_ending", "unlock_filename", "ending.adx", 0),
        ("unlock_file_advr", "unlock_filename", "advr.adx", 0),
        ("unlock_file_missing", "unlock_filename", "missing.adx", 0),
        ("is_unlocked_hit_48", "is_unlocked", 48, 1 << 48),
        ("is_unlocked_miss_48", "is_unlocked", 48, 1 << 47),
        ("is_unlocked_oob", "is_unlocked", 49, (1 << 49) - 1),
        ("query_playable_locked", "query_playable", 5, 0),
        ("query_playable_oob", "query_playable", 99, 0),
    ]:
        eax, _, out_q = run_sound_op(op, arg, init_q)
        cases.append({
            "mode": "sound_op",
            "label": label,
            "op": op,
            "argInt": arg if isinstance(arg, int) else 0,
            "argStr": arg if isinstance(arg, str) else "",
            "initFlags": init_q,
            "returnVal": eax,
            "outFlags": out_q,
        })

    write("0077BB68.json", cases)


def action_palette_target_lock_vectors(read):
    """Batch 65: 0x007A1548, 0x007A1728, 0x006946A8, and action palette/predicate suite."""
    cases = []
    f32 = u32_from_float
    FS_BASE_65 = 0x5000E400
    CTRL = 0x50030000
    PLAYER0 = 0x50031000
    PLAYER1 = 0x50033000
    BANK0 = 0x50035000
    BANK1 = 0x50037000
    PAIRS = 0x50039000
    ITEM6 = 0x5003A000
    NODE6 = 0x5003A400
    WVT = 0x5003A800
    WEP_ZERO = 0x5003AA00
    COL0 = 0x5003B000
    COL1 = 0x5003B800
    ENTS0 = 0x5003C000
    ENTS1 = 0x5003C800
    PMT_BASE = 0x5003D000
    PMT_RULES = 0x5003D200
    PMT_OV_HDR = 0x5003F000
    PMT_OVS = 0x5003F100

    empty_boosts = b"".join(struct.pack("<hHf", -1, 0, 0.0) for _ in range(12 * 9))
    rules_buf = bytearray(250 * 20)
    struct.pack_into("<2f3i", rules_buf, 0, 15.0, 0.0, 0x2000, 0x2000, 1)
    struct.pack_into("<2f3i", rules_buf, 5 * 20, 45.0, 5.0, 0x1000, 0x2000, 3)
    pmt_hdr = bytearray(128)
    struct.pack_into("<I", pmt_hdr, 28, PMT_RULES)
    struct.pack_into("<I", pmt_hdr, 88, PMT_OV_HDR)
    ov_hdr = struct.pack("<II", 1, PMT_OVS)
    ovs_buf = struct.pack("<4B", 5, 255, 2, 0)
    zero_stub = b"\x31\xC0\xC3"

    def make_player_bytes(
        entity_id=0,
        pos=(0.0, 0.0, 0.0),
        yaw=0,
        ent_flags=0x20000001,
        eff_flags=0,
        combat_flags=0x1E,
        action_id=0,
        tp=100,
        status_flags=0,
        action_mode=3,
        bank_ptr=0,
        tech_flags=0,
        learned_techs=None,
        pal_ctrl=0,
        pri_sel=0,
        pri_front=None,
        pri_back=None,
        alt_sel=0,
        alt_front=None,
        alt_back=None,
        trap_state=2,
        collider_ptr=0,
        weapon_node_ptr=0,
    ):
        p = bytearray(0x1000)
        struct.pack_into("<H", p, 0x1C, entity_id)
        struct.pack_into("<I", p, 0x30, eff_flags)
        struct.pack_into("<3f", p, 0x38, *pos)
        struct.pack_into("<i", p, 0x4C, yaw)
        struct.pack_into("<I", p, 0xA4, collider_ptr)
        struct.pack_into("<I", p, 0x328, combat_flags)
        struct.pack_into("<h", p, 0x32C, action_id)
        struct.pack_into("<h", p, 0x336, tp)
        struct.pack_into("<I", p, 0x33C, status_flags)
        struct.pack_into("<I", p, 0x3EC, action_mode)
        struct.pack_into("<I", p, 0x45C, bank_ptr)
        struct.pack_into("<I", p, 0x470, tech_flags)
        for tid in range(19):
            lv = 0xFF if learned_techs is None else learned_techs.get(tid, 0xFF)
            p[0x460 + 72 + tid] = lv
            p[0x460 + 92 + tid] = 29
            p[0x460 + 112 + tid] = 29
        struct.pack_into("<I", p, 0x524, pal_ctrl)
        struct.pack_into("<i", p, 0x538, pri_sel)
        if pri_front:
            for idx, (c, s, f) in enumerate(pri_front):
                struct.pack_into("<BBH", p, 0x538 + 4 + idx * 4, c, s, f)
        if pri_back:
            for idx, (c, s, f) in enumerate(pri_back):
                struct.pack_into("<BBH", p, 0x538 + 0x3C + idx * 4, c, s, f)
        struct.pack_into("<i", p, 0x5AC, alt_sel)
        if alt_front:
            for idx, (c, s, f) in enumerate(alt_front):
                struct.pack_into("<BBH", p, 0x5AC + 4 + idx * 4, c, s, f)
        if alt_back:
            for idx, (c, s, f) in enumerate(alt_back):
                struct.pack_into("<BBH", p, 0x5AC + 0x3C + idx * 4, c, s, f)
        struct.pack_into("<i", p, 0x710, trap_state)
        struct.pack_into("<I", p, 0xDF8 + 6 * 4, weapon_node_ptr)
        struct.pack_into("<I", p, 0x1000 - 4, 0)
        return bytes(p)

    def make_shared_mem(
        op_mode=3,
        battle_flag=0,
        lobby_flag=0,
        local_multi=0,
        scene=3,
        cutscene=0,
        slots=None,
        weapon_flags=0x400000,
        weapon_snd=0,
        weapon_sub=5,
        col0_mask=0,
    ):
        slot_ptrs = bytearray(12 * 4)
        if slots:
            for i, ptr in slots.items():
                struct.pack_into("<I", slot_ptrs, i * 4, ptr)
        wep = bytearray(0x220)
        struct.pack_into("<I", wep, 0, WVT)
        wep[0xF3] = weapon_sub
        struct.pack_into("<I", wep, 0x1DC, weapon_flags)
        wep[0x1F6] = weapon_snd
        wvt = bytearray(200)
        struct.pack_into("<I", wvt, 132, WEP_ZERO)
        struct.pack_into("<I", wvt, 164, WEP_ZERO)
        node = bytearray(32)
        struct.pack_into("<II", node, 4, 0x00A943BC, ITEM6)
        col = bytearray(0x40)
        struct.pack_into("<I", col, 0x18, col0_mask)
        return [
            (0x00AAFC9C, struct.pack("<I", op_mode)),
            (0x00A942C0, struct.pack("<I", battle_flag)),
            (0x00A94290, struct.pack("<I", battle_flag)),
            (0x00A942A0, struct.pack("<i", battle_flag)),
            (0x00A95624, struct.pack("<i", lobby_flag)),
            (0x00A49510, struct.pack("<i", local_multi)),
            (0x00AAB384, struct.pack("<I", scene)),
            (0x00A48A9C, struct.pack("<i", cutscene)),
            (0x00A94254, bytes(slot_ptrs)),
            (0x00A96520, empty_boosts),
            (0x00A96400, empty_boosts),
            (0x00A96650, bytes(44)),
            (0x00AAB4C0, bytes(16)),
            (0x00AAB4F0, bytes(16)),
            (0x00A8DC94, struct.pack("<I", PMT_BASE)),
            (PMT_BASE, bytes(pmt_hdr)),
            (PMT_RULES, bytes(rules_buf)),
            (PMT_OV_HDR, ov_hdr),
            (PMT_OVS, ovs_buf),
            (ITEM6, bytes(wep)),
            (NODE6, bytes(node)),
            (WVT, bytes(wvt)),
            (WEP_ZERO, zero_stub),
            (COL0, bytes(col)),
            (FS_BASE_65, bytes(0x20)),
        ]

    # 1. EvaluateLockBanState (0x00688B44)
    for label, op_m, b_flg, l_flg, loc_m, init_st in [
        ("ban_allowed", 3, 0, 0, 0, 0x1000),
        ("ban_battle", 3, 1, 0, 0, 0),
        ("ban_lobby_coop", 3, 0, 1, 1, 0),
        ("ban_nongameplay", 0, 0, 0, 0, 0),
    ]:
        pbytes = make_player_bytes(status_flags=init_st)
        mem = make_shared_mem(op_mode=op_m, battle_flag=b_flg, lobby_flag=l_flg, local_multi=loc_m) + [(PLAYER0, pbytes)]
        ret, _, cap = run(read, 0x00688B44, 0, [], registers={"ecx": PLAYER0}, memory=mem, capture=[(PLAYER0, 0x344)], fs_base=FS_BASE_65)
        cases.append({
            "mode": "eval_ban",
            "label": label,
            "opMode": op_m,
            "battle": b_flg,
            "lobby": l_flg,
            "localMulti": loc_m,
            "initStatus": init_st,
            "allowed": ret != 0,
            "outStatus": struct.unpack_from("<I", cap[PLAYER0], 0x33C)[0],
        })

    # 2. CanExecutePaletteAction (0x006994D4) & CanUsePaletteTechnique (0x0069A088)
    for label, kind, arg, act_id, st_fl, eff_fl, comb_fl, tp, tech_lv, wep_fl, wep_snd, has_wep, bank_fl, trap_st, lobby_f, loc_m, col_m in [
        ("act_cat1_ok", "action", 1, 0, 0, 0, 0, 100, 0, 0, 0, False, 0, 2, 0, 0, 0),
        ("act_cat2_with_wep_flag", "action", 2, 0, 0, 0, 0, 100, 0, 0x400000, 0, True, 0, 2, 0, 0, 0),
        ("act_cat2_no_wep", "action", 2, 0, 0, 0, 0, 100, 0, 0, 0, False, 0, 2, 0, 0, 0),
        ("act_cat2_unsuppressed_wep", "action", 2, 0, 0, 0, 0, 100, 0, 0, 0, True, 0, 2, 0, 0, 0),
        ("act_action1_locked_ban", "action", 1, 1, 0x100, 0, 0, 100, 0, 0, 0, False, 0, 2, 0, 0, 0),
        ("tech_foie_ok", "tech", 0, 0, 0, 0, 0x1E, 100, 5, 0, 0, False, 0, 2, 0, 0, 0),
        ("tech_foie_unlearned", "tech", 0, 0, 0, 0, 0x1E, 100, 0xFF, 0, 0, False, 0, 2, 0, 0, 0),
        ("tech_foie_no_tp", "tech", 0, 0, 0, 0, 0x1E, 0, 5, 0, 0, False, 0, 2, 0, 0, 0),
        ("tech_ryuker_trap_ok", "tech", 0x0E, 0, 0, 0, 0x1E, 200, 0, 0, 0, False, 0, 2, 0, 0, 0),
        ("tech_ryuker_blocked", "tech", 0x0E, 0, 0x1000, 0, 0x1E, 200, 0, 0, 0, False, 0, 2, 0, 0, 0),
        ("tech_anti_lobby_blocked", "tech", 0x11, 0, 0, 0, 0x1E, 200, 3, 0, 0, False, 0, 2, 1, 1, 0),
        ("tech_action1_suppressed", "tech", 0, 1, 0x100, 0, 0x1E, 100, 5, 0, 0, False, 0, 2, 0, 0, 0),
    ]:
        lmap = {arg: tech_lv} if kind == "tech" else {}
        bank_b = bytearray(0x10C0)
        struct.pack_into("<I", bank_b, 0x1C, bank_fl)
        pbytes = make_player_bytes(
            eff_flags=eff_fl, combat_flags=comb_fl, action_id=act_id, tp=tp, status_flags=st_fl,
            action_mode=3, bank_ptr=BANK0, learned_techs=lmap, trap_state=trap_st,
            collider_ptr=COL0, weapon_node_ptr=(ITEM6 if has_wep else 0),
        )
        mem = make_shared_mem(
            lobby_flag=lobby_f, local_multi=loc_m, weapon_flags=wep_fl, weapon_snd=wep_snd, col0_mask=col_m
        ) + [(PLAYER0, pbytes), (BANK0, bytes(bank_b))]
        fn_addr = 0x006994D4 if kind == "action" else 0x0069A088
        ret, _, _ = run(read, fn_addr, 0, [arg], registers={"ecx": PLAYER0}, memory=mem, fs_base=FS_BASE_65)
        cases.append({
            "mode": "predicate",
            "label": label,
            "kind": kind,
            "arg": arg,
            "actionId": act_id,
            "statusFlags": st_fl,
            "effectFlags": eff_fl,
            "combatFlags": comb_fl,
            "tp": tp,
            "techLevel": tech_lv,
            "weaponFlags": wep_fl,
            "weaponSound": wep_snd,
            "hasWeapon": has_wep,
            "bankFlags": bank_fl,
            "trapState": trap_st,
            "lobby": lobby_f,
            "localMulti": loc_m,
            "colMask": col_m,
            "expected": ret != 0,
        })

    # 3. RebuildActionPaletteCones (0x007A1728) & UpdatePlayerTargetLockCones (0x007A1548)
    for label, use_update, op_m, cutscene, bank_fl, st_fl, def_flags, def_cat, def_sub, pal_ctrl, alt_sel, scene in [
        ("rebuild_bank_disabled", False, 3, 0, 1, 0, 1, 0, 0, 0, 0, 3),
        ("rebuild_cutscene", False, 3, 1, 0, 0, 1, 0, 0, 0, 0, 3),
        ("rebuild_default_cone_gameplay", False, 3, 0, 0, 0x100, 0, 1, 0, 0, 0, 3),
        ("rebuild_default_cat13_trap10", False, 35, 0, 0, 0x100, 0, 4, 10, 0, 0, 3),
        ("rebuild_sorted_alternate_palette", False, 3, 0, 0, 0, 1, 0, 0, 2, 1, 3),
        ("update_full_rollover", True, 3, 0, 0, 0, 1, 0, 0, 2, 1, 3),
    ]:
        # Palette slots: [0]=cat3 sub10(Shifta pri 21), [1]=cat2 sub0(Attack pri 2), [2]=cat5 sub4(item pri 7),
        # [3]=cat4 sub9(trap pri 15), [4]=cat1 sub0(interact pri 1), [5]=cat3 sub0(unlearned Foie pri 0)
        alt_back = [(3, 10, 0), (2, 0, 0), (5, 4, 0), (4, 9, 0), (1, 0, 0), (3, 0, 0)]
        bank_b = bytearray(0x10C0)
        struct.pack_into("<I", bank_b, 0x1C, bank_fl)
        struct.pack_into("<H", bank_b, 0x20, 0)
        struct.pack_into("<i", bank_b, 0x24, 6)
        struct.pack_into("<I", bank_b, 0x28, PAIRS)
        for s_i in range(14):
            struct.pack_into("<BBH", bank_b, 0x84 + s_i * 292, 0, 0, 1)
        struct.pack_into("<BBHHH", bank_b, 0x1088, 2, 5, 0, 0x1234, 3)
        struct.pack_into("<HHff", bank_b, 0x10A4, 0x2222, 0x3333, 0.0, 55.0)
        struct.pack_into("<BBH", bank_b, 0x10B4, def_cat, def_sub, def_flags)

        pbytes = make_player_bytes(
            entity_id=0, status_flags=st_fl, combat_flags=0x43001E, action_mode=3, bank_ptr=BANK0,
            learned_techs={10: 5}, pal_ctrl=pal_ctrl, alt_sel=alt_sel, alt_back=alt_back,
            collider_ptr=COL0, weapon_node_ptr=ITEM6,
        )
        ctrl_b = bytearray(0x20)
        struct.pack_into("<H", ctrl_b, 0x1C, 0)
        mem = make_shared_mem(op_mode=op_m, cutscene=cutscene, scene=scene, slots={0: PLAYER0}) + [
            (PLAYER0, pbytes), (BANK0, bytes(bank_b)), (PAIRS, bytes(24)), (CTRL, bytes(ctrl_b)),
        ]
        if use_update:
            _, _, cap = run(
                read, 0x007A1548, 0, [], registers={"ecx": CTRL, "fpcw": 0x027F},
                memory=mem, capture=[(BANK0, 0x10C0), (PAIRS, 24)], fs_base=FS_BASE_65,
            )
        else:
            _, _, cap = run(
                read, 0x007A1728, 0, [], registers={"ecx": BANK0, "fpcw": 0x027F},
                memory=mem, capture=[(BANK0, 0x10C0), (PAIRS, 24)], fs_base=FS_BASE_65,
            )
        bout = cap[BANK0]
        slot_summaries = []
        for s_i in range(6):
            base = 0x84 + s_i * 292
            cat_b, sub_b, fl_w, max_t = struct.unpack_from("<BBHi", bout, base)
            outer_r = struct.unpack_from("<f", bout, base + 0x28)[0]
            slot_summaries.append({"cat": cat_b, "sub": sub_b, "flags": fl_w, "maxTargets": max_t, "outerRadius": outer_r})
        pairs_out = [list(struct.unpack_from("<hh", cap[PAIRS], i * 4)) for i in range(6)]
        cases.append({
            "mode": "cone_orchestrator",
            "label": label,
            "useUpdate": use_update,
            "opMode": op_m,
            "cutscene": cutscene,
            "bankFlags": bank_fl,
            "statusFlags": st_fl,
            "defaultFlags": def_flags,
            "defaultCategory": def_cat,
            "defaultSub": def_sub,
            "paletteCtrl": pal_ctrl,
            "altSelector": alt_sel,
            "scene": scene,
            "slots": slot_summaries,
            "pairs": pairs_out,
            "prevEntity": struct.unpack_from("<H", bout, 0x1094)[0],
            "prevCol": struct.unpack_from("<H", bout, 0x1096)[0],
            "primEntity": struct.unpack_from("<H", bout, 0x108C)[0],
            "currLockDist": struct.unpack_from("<f", bout, 0x10AC)[0],
        })

    write("007A1548.json", cases)


def map_event_and_random_spawn_vectors(read):
    """Batch 66: MapEventStateRegistry (0x0080C304..0x0080D558) & MapRandomSpawnSelector (0x0080E744..0x0080E930)."""
    cases = []
    FS_BASE_66 = 0x5000E800

    # 1. TrySelectSubEventId (0x0080C304), Save/RestoreEpisodeMode (0x0080C3C4/0x0080C3D0), GetAreaMapVariantIndex (0x0080C340)
    for label, init_sel, arg_id in [("claim_unset", -1, 42), ("claim_already_set", 99, 42)]:
        res, _, cap = run(
            read, 0x0080C304, 0, [arg_id],
            memory=[(0x00A11858, struct.pack("<i", init_sel))],
            capture=[(0x00A11858, 4)],
        )
        cases.append({
            "mode": "sub_event_select",
            "label": label,
            "initSelected": init_sel,
            "argId": arg_id,
            "claimed": res != 0,
            "outSelected": struct.unpack("<i", cap[0x00A11858])[0],
        })

    for label, ep, area, op_m, loc_m, battle_f in [
        ("variant_ep1_area3", 0, 3, 0, 0, 0),
        ("variant_ep2_area3", 1, 3, 0, 0, 0),
        ("variant_ep4_area1", 2, 1, 0, 0, 0),
        ("variant_battle_mode21", 0, 0, 21, 1, 0),
    ]:
        mem = [
            (0x00AAFDB8, struct.pack("<i", ep)),
            (0x00AAFCA0, struct.pack("<i", area)),
            (0x00AAFC9C, struct.pack("<i", op_m)),
            (0x00A49510, struct.pack("<i", loc_m)),
            (0x00A942C0, struct.pack("<i", battle_f)),
            (0x00A942A0, struct.pack("<i", battle_f)),
        ]
        res, _, _ = run(read, 0x0080C340, 0, [], memory=mem)
        cases.append({
            "mode": "area_variant",
            "label": label,
            "ep": ep,
            "area": area,
            "opMode": op_m,
            "localMulti": loc_m,
            "battle": battle_f,
            "variant": res,
        })

    _, _, cap_save = run(
        read, 0x0080C3C4, 0, [],
        memory=[(0x00AAFDB8, struct.pack("<i", 2)), (0x00A1185C, struct.pack("<i", 0))],
        capture=[(0x00A1185C, 4)],
    )
    _, _, cap_rest = run(
        read, 0x0080C3D0, 0, [],
        memory=[(0x00AAFDB8, struct.pack("<i", 0)), (0x00A1185C, bytes(cap_save[0x00A1185C]))],
        capture=[(0x00AAFDB8, 4)],
    )
    cases.append({
        "mode": "ep_save_restore",
        "label": "save_and_restore_ep2",
        "savedEp": struct.unpack("<i", cap_save[0x00A1185C])[0],
        "restoredEp": struct.unpack("<i", cap_rest[0x00AAFDB8])[0],
    })

    # 2. Room Event Tables (0x0080D23C, 0x0080D274, 0x0080D2CC, 0x0080D32C, 0x0080D4D8, 0x0080D558)
    HEAP_OBJ = 0x50040000
    HEAP_SENT = 0x50040100
    HEAP_POOL = 0x50040200
    ROOM_TBL0 = 0x50041000
    ROOM_TBL5 = 0x50041200
    SER_BUF = 0x50042000

    # Allocate test with 0x0080D23C
    heap_node = struct.pack("<II", 0, 0x400)
    heap_sent = struct.pack("<II", HEAP_POOL, 0)
    heap_obj = struct.pack("<III", HEAP_SENT, 0, 8)
    alloc_mem = [
        (0x00AAFE58, struct.pack("<I", HEAP_OBJ)),
        (HEAP_OBJ, heap_obj),
        (HEAP_SENT, heap_sent),
        (HEAP_POOL, heap_node),
        (0x00AAFE00, bytes(18 * 4)),
    ]
    a_ok, _, _ = run(read, 0x0080D23C, 0, [3, 0x80], memory=alloc_mem)
    alloc_mem_dup = alloc_mem[:-1] + [(0x00AAFE00, struct.pack("<I", ROOM_TBL0) + bytes(17 * 4))]
    a_dup, _, _ = run(read, 0x0080D23C, 0, [0, 0x80], memory=alloc_mem_dup)
    a_oob, _, _ = run(read, 0x0080D23C, 0, [18, 0x80], memory=alloc_mem)

    # Prebuild Room 0 (7 entries -> triggers unroll5 + remainder) and Room 5 (2 entries)
    def build_room_tbl(entries):
        b = bytearray(16 + len(entries) * 20)
        struct.pack_into("<II", b, 8, len(entries), 0)
        for idx, (eid, flg) in enumerate(entries):
            struct.pack_into("<IH", b, 16 + idx * 20, eid, flg)
        return bytes(b)

    r0_init = build_room_tbl([(10, 0x0003), (20, 0x0002), (10, 0x0004), (30, 0x0000), (40, 0x0001), (50, 0x0007), (10, 0x0000)])
    r5_init = build_room_tbl([(100, 0x0002), (200, 0x0009)])
    rtbl_ptrs = bytearray(18 * 4)
    struct.pack_into("<I", rtbl_ptrs, 0, ROOM_TBL0)
    struct.pack_into("<I", rtbl_ptrs, 5 * 4, ROOM_TBL5)
    ev_mem = [
        (0x00AAFE00, bytes(rtbl_ptrs)),
        (ROOM_TBL0, r0_init),
        (ROOM_TBL5, r5_init),
        (SER_BUF, bytes(64)),
    ]
    set_ok, _, cap_set = run(read, 0x0080D274, 0, [0, 10, 0x0008], memory=ev_mem, capture=[(ROOM_TBL0, len(r0_init))])
    set_miss, _, _ = run(read, 0x0080D274, 0, [1, 10, 0x0008], memory=ev_mem)
    ev_after_set = [
        (0x00AAFE00, bytes(rtbl_ptrs)),
        (ROOM_TBL0, bytes(cap_set[ROOM_TBL0])),
        (ROOM_TBL5, r5_init),
        (SER_BUF, bytes(64)),
    ]
    ser_len, _, cap_ser = run(read, 0x0080D32C, 0, [SER_BUF], memory=ev_after_set, capture=[(SER_BUF, 18)])
    _, _, cap_clr = run(read, 0x0080D2CC, 0, [], memory=ev_after_set, capture=[(ROOM_TBL0, len(r0_init)), (ROOM_TBL5, len(r5_init))])
    ev_cleared = [
        (0x00AAFE00, bytes(rtbl_ptrs)),
        (ROOM_TBL0, bytes(cap_clr[ROOM_TBL0])),
        (ROOM_TBL5, bytes(cap_clr[ROOM_TBL5])),
        (SER_BUF, bytes(cap_ser[SER_BUF])),
    ]
    _, _, cap_deser = run(read, 0x0080D4D8, 0, [SER_BUF], memory=ev_cleared, capture=[(ROOM_TBL0, len(r0_init)), (ROOM_TBL5, len(r5_init))])
    _, _, cap_scl = run(
        read, 0x0080D558, 0, [],
        memory=[(0x00AAFE48, bytes(12))],
        capture=[(0x00AAFE48, 12)],
    )
    cases.append({
        "mode": "room_events",
        "label": "room_events_roundtrip",
        "allocOk": a_ok != 0,
        "allocDup": a_dup != 0,
        "allocOob": a_oob != 0,
        "setOk": set_ok != 0,
        "setMissingRoom": set_miss != 0,
        "serializedLen": ser_len,
        "serializedFlags": list(struct.unpack("<9H", cap_ser[SER_BUF])),
        "clearedFlagsR0": [struct.unpack_from("<H", cap_clr[ROOM_TBL0], 16 + i * 20 + 4)[0] for i in range(7)],
        "clearedFlagsR5": [struct.unpack_from("<H", cap_clr[ROOM_TBL5], 16 + i * 20 + 4)[0] for i in range(2)],
        "restoredFlagsR0": [struct.unpack_from("<H", cap_deser[ROOM_TBL0], 16 + i * 20 + 4)[0] for i in range(7)],
        "restoredFlagsR5": [struct.unpack_from("<H", cap_deser[ROOM_TBL5], 16 + i * 20 + 4)[0] for i in range(2)],
        "scalars": list(struct.unpack("<3f", cap_scl[0x00AAFE48])),
    })

    # 3. MapRandomSpawnSelector (0x0080E744, 0x0080E80C, 0x0080E930, 0x0080E918, 0x0080E884)
    PRNG_A = 0x50043000
    WAVE_HDR = 0x50044000
    WAVE_ARR = 0x50044100
    WAVE_DST = 0x50044400
    GRP_HDR = 0x50045000
    GRP_IDX = 0x50045100
    GRP_TMPL = 0x50045400
    PERM_OBJ = 0x50046000
    PERM_ARR = 0x50046100
    SPN_DST = 0x50046400

    m_prng, _ = execute(read, PIECES, 0x0084C390, 0, [0x12345678], registers={"ecx": PRNG_A}, memory=[(PRNG_A, bytes(57 * 4))])
    init_prng = bytes(m_prng.mem_read(PRNG_A, 57 * 4))

    # Build sorted WavePreset entries (stride 32B): keys 5, 10, 20
    presets_b = bytearray(3 * 32)
    for idx, (k, mn, mx, w0) in enumerate([(5, 1, 3, 0x11110005), (10, 4, 8, 0x2222000A), (20, 12, 12, 0x33330014)]):
        base = idx * 32
        struct.pack_into("<5I2H4h", presets_b, base, w0, w0 + 1, w0 + 2, w0 + 3, w0 + 4, 0xAA00 + k, 0xBB00 + k, k, 0, mn, mx)
    wave_hdr_b = struct.pack("<III", WAVE_ARR - WAVE_HDR, 0, 3)

    for label, key in [("wave_key10", 10), ("wave_key5", 5), ("wave_key20_eq", 20), ("wave_missing", 99)]:
        mem_w = [
            (0x00AAFEB0, struct.pack("<I", WAVE_HDR)),
            (0x00AAFEC4, struct.pack("<I", PRNG_A)),
            (PRNG_A, init_prng),
            (WAVE_HDR, wave_hdr_b),
            (WAVE_ARR, bytes(presets_b)),
            (WAVE_DST, bytes(0x48)),
        ]
        _, _, cap_w = run(
            read, 0x0080E744, 0, [],
            registers={"eax": WAVE_DST, "edx": key, "fpcw": 0x027F},
            memory=mem_w,
            capture=[(WAVE_DST, 0x48), (PRNG_A, 57 * 4)],
        )
        wd = cap_w[WAVE_DST]
        cases.append({
            "mode": "wave_preset",
            "label": label,
            "seed": 0x12345678,
            "key": key,
            "rolledCount": struct.unpack_from("<h", wd, 6)[0],
            "words2C": list(struct.unpack_from("<5I", wd, 0x2C)),
            "word40": struct.unpack_from("<H", wd, 0x40)[0],
            "word42": struct.unpack_from("<H", wd, 0x42)[0],
        })

    # 4. PrepareShuffledRoomSpawns (0x0080E930) + Consume (0x0080E918) + ApplyNext (0x0080E880)
    # Two room groups sorted by RoomKey: key 3 (6 templates) and key 8 (4 templates)
    tmpl_b = bytearray((6 + 4) * 28)
    for t_i in range(10):
        base = t_i * 28
        struct.pack_into("<6I2H", tmpl_b, base, 0x100 + t_i, 0x200 + t_i, 0x300 + t_i, 0x400 + t_i, 0x500 + t_i, 0x600 + t_i, 0xA0 + t_i, 0xB0 + t_i)
    grp_idx_b = struct.pack("<hhIhhI", 3, 6, 0, 8, 4, 6 * 28)
    grp_hdr_b = struct.pack("<III", GRP_IDX - GRP_HDR, GRP_TMPL - GRP_HDR, 2)
    perm_b = struct.pack("<IIii", PRNG_A, PERM_ARR, 99, 0)

    mem_s = [
        (0x00AAFEB4, struct.pack("<I", GRP_HDR)),
        (0x00AAFEBC, struct.pack("<I", PERM_OBJ)),
        (0x00AAFEA8, struct.pack("<I", 0)),
        (GRP_HDR, grp_hdr_b),
        (GRP_IDX, grp_idx_b),
        (GRP_TMPL, bytes(tmpl_b)),
        (PRNG_A, init_prng),
        (PERM_OBJ, perm_b),
        (PERM_ARR, bytes(64)),
        (SPN_DST, bytes(0x30)),
    ]
    _, _, cap_prep = run(
        read, 0x0080E930, 0, [3],
        registers={"fpcw": 0x027F},
        memory=mem_s,
        capture=[(PERM_OBJ, 16), (PERM_ARR, 24), (0x00AAFEA8, 4), (PRNG_A, 57 * 4)],
    )
    shuffled = list(struct.unpack("<6i", cap_prep[PERM_ARR]))
    # Apply 7 steps via 0x0080E880 (6 valid + 1 exhausted wrap to 0)
    cur_perm = bytearray(cap_prep[PERM_OBJ])
    applied_transforms = []
    mem_step_base = [
        (0x00AAFEBC, struct.pack("<I", PERM_OBJ)),
        (0x00AAFEA8, bytes(cap_prep[0x00AAFEA8])),
        (GRP_TMPL, bytes(tmpl_b)),
        (PERM_ARR, bytes(cap_prep[PERM_ARR])),
        (PRNG_A, bytes(cap_prep[PRNG_A])),
    ]
    for _ in range(7):
        _, _, cap_st = run(
            read, 0x0080E880, 0, [SPN_DST],
            memory=mem_step_base + [(PERM_OBJ, bytes(cur_perm)), (SPN_DST, bytes(0x30))],
            capture=[(PERM_OBJ, 16), (SPN_DST, 0x30)],
        )
        cur_perm = bytearray(cap_st[PERM_OBJ])
        applied_transforms.append(list(struct.unpack_from("<6I", cap_st[SPN_DST], 0x14)))

    cases.append({
        "mode": "room_shuffle",
        "label": "shuffle_room3_and_apply7",
        "seed": 0x12345678,
        "roomKey": 3,
        "templateCount": struct.unpack_from("<i", cap_prep[PERM_OBJ], 12)[0],
        "shuffledIndices": shuffled,
        "appliedTransforms": applied_transforms,
    })

    write("0080E744.json", cases)


def map_room_wave_generator_vectors(read):
    """Batch 67: 0x0080BF30..0x0080C2DC, 0x0080E008, 0x0080EE4C, 0x00810030..0x008123E4."""
    cases = []

    # 1. RoomVariants & Counts (0x0080BF30, 0x0080C2A4, 0x0080C2C0, 0x0080C2DC, 0x00812370, 0x008123A4, 0x008123D8, 0x008123E4)
    vbuf = bytearray(18 * 12)
    struct.pack_into("<3i", vbuf, 2 * 12, 5, 11, 22)
    obj_cnt = struct.pack("<18i", *[100 + i for i in range(18)])
    enm_cnt = struct.pack("<18i", *[200 + i for i in range(18)])
    mem_vc = [
        (0x00AAFCE0, bytes(vbuf)),
        (0x00AAFF00, obj_cnt),
        (0x00AAFF60, enm_cnt),
    ]
    p2, _, _ = run(read, 0x0080C2DC, 0, [2], memory=mem_vc)
    p18, _, _ = run(read, 0x0080C2DC, 0, [18], memory=mem_vc)
    s2, _, _ = run(read, 0x0080C2A4, 0, [2], memory=mem_vc)
    _, _, cap_set2 = run(read, 0x0080C2C0, 0, [2, 777], memory=mem_vc, capture=[(0x00AAFCE0, len(vbuf))])
    ro4, _, _ = run(read, 0x008123D8, 0, [4], memory=mem_vc)
    re4, _, _ = run(read, 0x008123E4, 0, [4], memory=mem_vc)
    K66, K132, K65, K1 = 0x5004F000, 0x5004F010, 0x5004F020, 0x5004F030
    kmem = [
        (K66, struct.pack("<H", 66)),
        (K132, struct.pack("<H", 132)),
        (K65, struct.pack("<H", 65)),
        (K1, struct.pack("<H", 1)),
    ]
    sub1_66, _, _ = run(read, 0x008123A4, 0, [1, K66], memory=kmem)
    sub6_132, _, _ = run(read, 0x008123A4, 0, [6, K132], memory=kmem)
    sub1_miss, _, _ = run(read, 0x008123A4, 0, [1, K65], memory=kmem)
    objw0, _, _ = run(read, 0x00812370, 0, [1, K1], memory=kmem)

    cases.append({
        "mode": "variants_and_lookups",
        "label": "lookups_ok",
        "primary2": ctypes.c_int32(p2).value,
        "primaryOob": ctypes.c_int32(p18).value,
        "secondary2": s2,
        "updatedSecondary2": struct.unpack_from("<i", cap_set2[0x00AAFCE0], 2 * 12 + 4)[0],
        "roomObj4": ro4,
        "roomEnm4": re4,
        "subCount_1_66": sub1_66,
        "subCount_6_132": sub6_132,
        "subCount_1_65": sub1_miss,
        "objWeight_1_1": objw0,
    })

    # 2. AssignEnemySpawnIdsAndSubCounts (0x0080EE4C) & CommitRoomEnemySpawns (0x00810030)
    STG_ENM = 0x50050000
    CMT_BUF = 0x5005A000
    assign_b = bytearray(3 * 72)
    struct.pack_into("<H4xh", assign_b, 0 * 72, 66, 0)   # variant 1 -> lookup adds 30
    struct.pack_into("<H4xh", assign_b, 1 * 72, 65, 3)   # explicit subCount = 3
    struct.pack_into("<H4xh", assign_b, 2 * 72, 64, 0)   # lookup = 0
    cmt_cnts = bytearray(18 * 4)
    struct.pack_into("<i", cmt_cnts, 0, 10)
    mem_asg = [
        (0x00AE7F00, struct.pack("<I", 1)),
        (0x00AAFEDC, struct.pack("<i", 5)),
        (0x00AAFEE4, struct.pack("<i", 20)),
        (0x00AAFF60, bytes(cmt_cnts)),
        (0x00AB0214, struct.pack("<I", CMT_BUF)),
        (STG_ENM, bytes(assign_b)),
        (CMT_BUF, bytes(20 * 72)),
    ]
    _, _, cap_asg = run(
        read, 0x0080EE4C, 0, [STG_ENM, 3, 1],
        memory=mem_asg,
        capture=[(STG_ENM, 3 * 72), (0x00AAFEDC, 4), (0x00AAFEE4, 4)],
    )
    mem_cmt = mem_asg + [(STG_ENM, bytes(cap_asg[STG_ENM]))]
    cmt_ok, _, cap_cmt = run(
        read, 0x00810030, 0, [2, STG_ENM, 3 * 72],
        memory=mem_cmt,
        capture=[(0x00AAFF60, 18 * 4), (CMT_BUF + 10 * 72, 3 * 72)],
    )
    tot_ptr, _, _ = run(read, 0x008100E4, 0, [], memory=[(0x00AAFF60, bytes(cap_cmt[0x00AAFF60])), (0x00AB0214, bytes(4))])
    tot_enm = tot_ptr // 72
    # Overflow check: total 13 + 1440 = 1453 > 0x5A8 (1448)
    cmt_fail, _, _ = run(read, 0x00810030, 0, [3, STG_ENM, 1440 * 72], memory=[(0x00AAFF60, bytes(cap_cmt[0x00AAFF60])), (0x00AB0214, struct.pack("<I", CMT_BUF)), (STG_ENM, bytes(assign_b))])

    cases.append({
        "mode": "assign_and_commit",
        "label": "assign3_variant1_commit_room2",
        "nextHandle": struct.unpack("<i", cap_asg[0x00AAFEDC])[0],
        "nextInst": struct.unpack("<i", cap_asg[0x00AAFEE4])[0],
        "records": [list(struct.unpack_from("<HhHhH", cap_asg[STG_ENM], i * 72 + 0)) + [struct.unpack_from("<H", cap_asg[STG_ENM], i * 72 + 10)[0]] for i in range(3)],
        "commitOk": cmt_ok != 0,
        "commitOverflowOk": cmt_fail != 0,
        "totalCommitted": tot_enm,
        "room2Count": struct.unpack_from("<i", cap_cmt[0x00AAFF60], 2 * 4)[0],
    })

    # 3. Full GenerateRoomWavesAndSpawns (0x0080E008)
    PRNG_B = 0x50060000
    SCRIPT_B = 0x50061000
    WAVE_BLK = 0x50062000
    GRP_BLK = 0x50063000
    PERM_B = 0x50064000
    PERM_IDX = 0x50064100
    STG_EVT = 0x50065000
    STG_BC = 0x50067000
    HEAP_OBJ = 0x50068000
    HEAP_SENT = 0x50068100
    HEAP_POOL = 0x50068200

    m_p, _ = execute(read, PIECES, 0x0084C390, 0, [0xABCDEF01], registers={"ecx": PRNG_B}, memory=[(PRNG_B, bytes(57 * 4))])
    init_p = bytes(m_p.mem_read(PRNG_B, 57 * 4))

    # Build 2 wave group defs at SCRIPT_B + 16 (24B each), followed by 4B clear tail
    tail_bytes = b"\xDE\xAD\xBE\xEF"
    grp_defs = bytearray(2 * 24)
    # group 0: base=100, secL=1, secH=2, roomKey=3, initSub=1, delayMin=5, delayMax=15, minEnm=2, maxEnm=4, maxWaves=7, parentOff=0x10
    struct.pack_into("<IHHHHhhBBhI", grp_defs, 0, 100, 1, 2, 3, 1, 5, 15, 2, 4, 7, 0x10)
    # group 1: base=200, secL=4, secH=5, roomKey=8, initSub=0, delayMin=10, delayMax=10, minEnm=1, maxEnm=1, maxWaves=1, parentOff=0x20
    struct.pack_into("<IHHHHhhBBhI", grp_defs, 24, 200, 4, 5, 8, 0, 10, 10, 1, 1, 1, 0x20)
    script_bytes = struct.pack("<IIII", 16 + 48, 16, 2, 0) + bytes(grp_defs) + tail_bytes

    # WavePresets + WeightedSpawnPool inside WAVE_BLK:
    # 2 presets (key=5, key=10), 3 weighted entries: (poolIdx=0, presetKey=5, w=3), (poolIdx=2, presetKey=10, w=7), (poolIdx=3, presetKey=5, w=0)
    presets_67 = bytearray(2 * 32)
    struct.pack_into("<5I2H4h", presets_67, 0, 0x1111, 0x1112, 0x1113, 0x1114, 0x1115, 0xA05, 0xB05, 5, 0, 2, 4)
    struct.pack_into("<5I2H4h", presets_67, 32, 0x2221, 0x2222, 0x2223, 0x2224, 0x2225, 0xA0A, 0xB0A, 10, 0, 1, 3)
    weighted_67 = struct.pack("<BBBBBBBBBBBB", 0, 5, 3, 0, 2, 10, 7, 0, 3, 5, 0, 0)
    wave_blk_bytes = struct.pack("<IIII", 16, 16 + 64, 2, 3) + bytes(presets_67) + weighted_67

    # RoomSpawnGroups: key=3 (5 templates), key=8 (3 templates)
    tmpl_67 = bytearray(8 * 28)
    for ti in range(8):
        struct.pack_into("<6I2H", tmpl_67, ti * 28, 0x1000 + ti, 0x2000 + ti, 0x3000 + ti, 0x4000 + ti, 0x5000 + ti, 0x6000 + ti, 1, 2)
    gidx_67 = struct.pack("<hhIhhI", 3, 5, 0, 8, 3, 5 * 28)
    grp_blk_bytes = struct.pack("<IIII", 16, 16 + 16, 2, 0) + gidx_67 + bytes(tmpl_67)

    heap_sent67 = struct.pack("<II", HEAP_POOL, 0)
    heap_obj67 = struct.pack("<III", HEAP_SENT, 0, 8)
    heap_pool67 = struct.pack("<II", 0, 0x8000)

    mem_gen = [
        (0x00AE7F00, struct.pack("<I", 1)),
        (0x00AAFCE0, bytes(vbuf)),
        (0x00AAFE00, bytes(18 * 4)),
        (0x00AAFE58, struct.pack("<I", HEAP_OBJ)),
        (0x00AAFE94, struct.pack("<I", len(script_bytes))),
        (0x00AAFE98, struct.pack("<i", 0)),
        (0x00AAFE9C, struct.pack("<I", STG_BC)),
        (0x00AAFEA0, struct.pack("<i", 0)),
        (0x00AAFEA4, struct.pack("<I", STG_EVT)),
        (0x00AAFEA8, struct.pack("<I", 0)),
        (0x00AAFEAC, struct.pack("<I", STG_ENM)),
        (0x00AAFEB0, struct.pack("<I", WAVE_BLK)),
        (0x00AAFEB4, struct.pack("<I", GRP_BLK)),
        (0x00AAFEB8, struct.pack("<I", SCRIPT_B)),
        (0x00AAFEBC, struct.pack("<I", PERM_B)),
        (0x00AAFEC4, struct.pack("<I", PRNG_B)),
        (0x00AAFEDC, struct.pack("<i", 0)),
        (0x00AAFEE4, struct.pack("<i", 0)),
        (0x00AAFF60, bytes(18 * 4)),
        (0x00AB0214, struct.pack("<I", CMT_BUF)),
        (PRNG_B, init_p),
        (SCRIPT_B, script_bytes),
        (WAVE_BLK, wave_blk_bytes),
        (GRP_BLK, grp_blk_bytes),
        (PERM_B, struct.pack("<IIii", PRNG_B, PERM_IDX, 0, 0)),
        (PERM_IDX, bytes(64)),
        (STG_ENM, bytes(0x9000)),
        (STG_EVT, bytes(0x1400)),
        (STG_BC, bytes(0x1000)),
        (CMT_BUF, bytes(0x2000)),
        (HEAP_OBJ, heap_obj67),
        (HEAP_SENT, heap_sent67),
        (HEAP_POOL, heap_pool67),
    ]
    _, _, cap_gen = run(
        read, 0x0080E008, 0, [],
        registers={"eax": 2, "fpcw": 0x027F},
        memory=mem_gen,
        capture=[
            (0x00AAFEA0, 4), (0x00AAFE98, 4), (0x00AAFF60, 18 * 4),
            (0x00AAFEDC, 4), (0x00AAFEE4, 4), (0x00AAFE00, 18 * 4),
            (STG_EVT, 0x400), (STG_ENM, 0x1000), (STG_BC, 0x100),
        ],
    )
    ev_cnt = struct.unpack("<i", cap_gen[0x00AAFEA0])[0]
    bc_cnt = struct.unpack("<i", cap_gen[0x00AAFE98])[0]
    r2_enm = struct.unpack_from("<i", cap_gen[0x00AAFF60], 2 * 4)[0]
    r2_tbl_ptr = struct.unpack_from("<I", cap_gen[0x00AAFE00], 2 * 4)[0]

    gen_events = [list(struct.unpack_from("<IHHHHII", cap_gen[STG_EVT], i * 20)) for i in range(ev_cnt)]
    gen_enemies = []
    for i in range(r2_enm):
        eb = cap_gen[STG_ENM][i * 72 : (i + 1) * 72]
        eid = struct.unpack_from("<H", eb, 0)[0]
        inst, subc = struct.unpack_from("<Hh", eb, 4)
        hdl, rkey, sw = struct.unpack_from("<HHH", eb, 10)
        w14 = struct.unpack_from("<I", eb, 0x14)[0]
        gen_enemies.append([eid, inst, subc, hdl, rkey, sw, w14])

    cases.append({
        "mode": "generate_room",
        "label": "gen_room2_variant5",
        "seed": 0xABCDEF01,
        "roomIndex": 2,
        "eventCount": ev_cnt,
        "bytecodeLen": bc_cnt,
        "enemyCount": r2_enm,
        "roomTableAllocated": r2_tbl_ptr != 0,
        "nextHandle": struct.unpack("<i", cap_gen[0x00AAFEDC])[0],
        "nextInst": struct.unpack("<i", cap_gen[0x00AAFEE4])[0],
        "events": gen_events,
        "enemies": gen_enemies,
        "bytecodeHex": bytes(cap_gen[STG_BC][:bc_cnt]).hex(),
    })

    write("0080E008.json", cases)


def partner_follow_vectors(read):
    """Batch 68: PartnerFollowNavigator (0x007B1134..0x007B267C)."""
    cases = []

    STATE = 0x50080000
    OWNER = 0x50081000
    OWNER_ENT = 0x50082000
    TARGET = 0x50083000
    TARGET_ENT = 0x50084000
    VEC_A = 0x50085000
    VEC_B = 0x50085020
    VEC_C = 0x50085040
    VEC_D = 0x50085060
    VEC_E = 0x50085080
    VEC_OUT1 = 0x50085100
    VEC_OUT2 = 0x50085120
    FLT_OUT = 0x50085140

    MTX_STACK = 0x50086000
    STAGE = 0x50087000
    SEC0 = 0x50087200
    MESH0 = 0x50087280
    VERTS = 0x50087300
    TRIS = 0x50087400
    HIT_RES = 0x50087600

    # Wall spanning X=[-50, 50], Y=[-10, 30], at Z=0, facing -Z (0, 0, -1), Flags=0x0100 inside sector 0x2100.
    wall_verts = struct.pack(
        "<18f",
        -50.0, -10.0, 0.0, 50.0, -10.0, 0.0, 50.0, 30.0, 0.0,
        -50.0, -10.0, 0.0, 50.0, 30.0, 0.0, -50.0, 30.0, 0.0,
    )
    wall_tris = (
        struct.pack("<4H7f", 0, 1, 2, 0x0100, 0.0, 0.0, -1.0, 0.0, 10.0, 0.0, 70.0)
        + struct.pack("<4H7f", 3, 4, 5, 0x0100, 0.0, 0.0, -1.0, 0.0, 10.0, 0.0, 70.0)
    )
    wall_mesh = struct.pack("<IIII", 0, VERTS, 2, TRIS)
    wall_sec0 = struct.pack("<I4fI", MESH0, 0.0, 10.0, 0.0, 80.0, 0x2100)
    stage_empty = bytearray(0x40)
    stage_wall = bytearray(0x40)
    struct.pack_into("<II", stage_wall, 0x1C, SEC0, 0)

    def make_env(has_wall=False, owner=None, target=None, state=None):
        st = bytearray(0xE8)
        ow = bytearray(0x120)
        ow_e = bytearray(0x340)
        tg = bytearray(0x120)
        tg_e = bytearray(0x340)

        struct.pack_into("<II", st, 0x74, TARGET, OWNER)
        struct.pack_into("<I", ow, 0x94, OWNER_ENT)
        struct.pack_into("<I", tg, 0x94, TARGET_ENT)

        if state:
            if "actionId" in state: struct.pack_into("<i", st, 0x24, state["actionId"])
            if "actRadOff" in state: struct.pack_into("<f", st, 0x40, state["actRadOff"])
            if "actTimer" in state: struct.pack_into("<h", st, 0x5C, state["actTimer"])
            if "moveTimer" in state: struct.pack_into("<h", st, 0x6A, state["moveTimer"])
            if "navMode" in state: struct.pack_into("<i", st, 0x7C, state["navMode"])
            if "navFlags" in state: struct.pack_into("<I", st, 0x80, state["navFlags"])
            if "streak" in state: struct.pack_into("<bb", st, 0x8C, state["streak"], state.get("prevStreak", 0))
            if "bypassTicks" in state: struct.pack_into("<h", st, 0x90, state["bypassTicks"])
            if "tangent" in state: struct.pack_into("<3f", st, 0x94, *state["tangent"])
            if "waypoint" in state: struct.pack_into("<3f", st, 0xA0, *state["waypoint"])
            if "dest" in state: struct.pack_into("<3f", st, 0xAC, *state["dest"])
            if "chase" in state: struct.pack_into("<3f", st, 0xD0, *state["chase"])
            if "anchor" in state: struct.pack_into("<3f", st, 0xDC, *state["anchor"])

        if owner:
            if "flags" in owner: struct.pack_into("<I", ow, 0x8C, owner["flags"])
            if "auxFlags" in owner: struct.pack_into("<I", ow, 0x90, owner["auxFlags"])
            if "flankRef" in owner: struct.pack_into("<3f", ow, 0x9C, *owner["flankRef"])
            if "halfDepth" in owner: struct.pack_into("<f", ow, 0xE4, owner["halfDepth"])
            if "hw" in owner: struct.pack_into("<f", ow, 0xE8, owner["hw"])
            if "mode" in owner: struct.pack_into("<i", ow, 0xEC, owner["mode"])
            if "cx" in owner: struct.pack_into("<f", ow, 0xF4, owner["cx"])
            if "cy" in owner: struct.pack_into("<f", ow, 0xF8, owner["cy"])
            if "cz" in owner: struct.pack_into("<f", ow, 0xFC, owner["cz"])
            if "rotY" in owner: struct.pack_into("<i", ow, 0x104, owner["rotY"])
            if "pos" in owner: struct.pack_into("<3f", ow_e, 0x38, *owner["pos"])
            if "aim" in owner: struct.pack_into("<3f", ow_e, 0x300, *owner["aim"])
            if "st328" in owner: struct.pack_into("<I", ow_e, 0x328, owner["st328"])

        if target:
            if "pos" in target: struct.pack_into("<3f", tg_e, 0x38, *target["pos"])
            if "aim" in target: struct.pack_into("<3f", tg_e, 0x300, *target["aim"])

        mem = [
            (0x00A9B500, bytes(0x780)),
            (0x00AAB3F0, struct.pack("<I", STAGE)),
            (0x00AAB4C0, bytes(16)),
            (0x00AAB4F0, bytes(16)),
            (0x00A9BC88, struct.pack("<I", HIT_RES)),
            (0x00AF0328, struct.pack("<I", MTX_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (MTX_STACK, bytes(512)),
            (STAGE, bytes(stage_wall if has_wall else stage_empty)),
            (SEC0, wall_sec0),
            (MESH0, wall_mesh),
            (VERTS, wall_verts),
            (TRIS, wall_tris),
            (HIT_RES, bytes(160)),
            (STATE, bytes(st)),
            (OWNER, bytes(ow)),
            (OWNER_ENT, bytes(ow_e)),
            (TARGET, bytes(tg)),
            (TARGET_ENT, bytes(tg_e)),
        ]
        return mem

    # 1. IsWithinActivationRange (0x007B1220)
    for label, nav_fl, rad_off, anchor, owner_pos in [
        ("range_preserve", 0x10, 0.0, (100.0, 0.0, 0.0), (0.0, 0.0, 0.0)),
        ("range_inside_base", 0x100, 0.0, (5.0, 0.0, 5.0), (0.0, 0.0, 0.0)),
        ("range_clamp40_out", 0x100, 50.0, (41.0, 0.0, 0.0), (0.0, 0.0, 0.0)),
        ("range_ext_in", 0x100, 10.0, (15.0, 0.0, 15.0), (0.0, 0.0, 0.0)),
    ]:
        mem = make_env(False, owner={"pos": owner_pos}, state={"navFlags": nav_fl, "actRadOff": rad_off, "anchor": anchor})
        res, _, cap = run(read, 0x007B1220, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(STATE + 0x80, 4), (STATE + 0x88, 4)])
        cases.append({
            "mode": "activation_range",
            "label": label,
            "navFlags": nav_fl,
            "radOff": rad_off,
            "anchor": list(anchor),
            "ownerPos": list(owner_pos),
            "result": res != 0,
            "outFlags": struct.unpack("<I", cap[STATE + 0x80])[0],
            "outDistSq": struct.unpack("<f", cap[STATE + 0x88])[0],
        })

    # 2. TryTraceSightRay (0x007B18E0) & TryStepBackFromObstacle (0x007B25C0)
    for label, has_wall, start, end in [
        ("los_hit_wall", True, (2.0, 4.0, -8.0), (4.0, 4.0, 8.0)),
        ("los_clear", False, (2.0, 4.0, -8.0), (4.0, 4.0, 8.0)),
    ]:
        mem = make_env(has_wall) + [(VEC_A, struct.pack("<3f", *start)), (VEC_B, struct.pack("<3f", *end)), (VEC_OUT1, bytes(12)), (VEC_OUT2, bytes(12))]
        res_ray, _, cap_ray = run(read, 0x007B18E0, 0, [VEC_A, VEC_B, VEC_OUT1, VEC_OUT2], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(VEC_OUT1, 12), (VEC_OUT2, 12)])
        mem2 = make_env(has_wall) + [(VEC_A, struct.pack("<3f", *start)), (VEC_B, struct.pack("<3f", *end)), (VEC_OUT1, bytes(12))]
        res_sb, _, cap_sb = run(read, 0x007B25C0, 0, [VEC_A, VEC_B, VEC_OUT1], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem2, capture=[(VEC_OUT1, 12)])
        cases.append({
            "mode": "ray_and_stepback",
            "label": label,
            "hasWall": has_wall,
            "start": list(start),
            "end": list(end),
            "rayHit": res_ray != 0,
            "hitPoint": list(struct.unpack("<3f", cap_ray[VEC_OUT1])),
            "hitNormal": list(struct.unpack("<3f", cap_ray[VEC_OUT2])),
            "stepBackHit": res_sb != 0,
            "safePoint": list(struct.unpack("<3f", cap_sb[VEC_OUT1])),
        })

    # 3. TryFindClearFlankPoint (0x007B23A4)
    for label, has_wall, start, end, normal, anchor, owner_aim, target_aim in [
        ("flank_clear", False, (1.0, 2.0, -6.0), (1.0, 2.0, 0.0), (0.0, 0.0, -1.0), (20.0, 2.0, 10.0), (0.0, 2.0, -8.0), (25.0, 2.0, 12.0)),
        ("flank_blocked", True, (0.0, 2.0, -6.0), (0.0, 2.0, 0.0), (0.0, 0.0, -1.0), (5.0, 2.0, -8.0), (0.0, 2.0, -10.0), (5.0, 2.0, 12.0)),
    ]:
        mem = make_env(has_wall, owner={"aim": owner_aim}, target={"aim": target_aim}, state={"anchor": anchor}) + [
            (VEC_A, struct.pack("<3f", *start)), (VEC_B, struct.pack("<3f", *end)),
            (VEC_C, struct.pack("<3f", *normal)), (VEC_OUT1, bytes(12)), (VEC_OUT2, bytes(12)),
        ]
        res, _, cap = run(read, 0x007B23A4, 0, [VEC_A, VEC_B, VEC_C, VEC_OUT1, VEC_OUT2], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(VEC_OUT1, 12), (VEC_OUT2, 12)])
        cases.append({
            "mode": "flank_point",
            "label": label,
            "hasWall": has_wall,
            "start": list(start),
            "end": list(end),
            "normal": list(normal),
            "anchor": list(anchor),
            "ownerAim": list(owner_aim),
            "targetAim": list(target_aim),
            "clear": res != 0,
            "waypoint": list(struct.unpack("<3f", cap[VEC_OUT1])),
            "clearPoint": list(struct.unpack("<3f", cap[VEC_OUT2])),
        })

    # 4. ComputePerpendicularOffset (0x007B193C)
    for label, streak, origin, target_pt, norm in [
        ("perp_streak5", 5, (1.0, 2.0, 3.0), (8.0, 2.0, 9.0), (0.0, 0.0, -1.0)),
        ("perp_streak20", 20, (1.0, 2.0, 3.0), (-8.0, 2.0, 9.0), (1.0, 0.0, 0.0)),
    ]:
        mem = make_env(False, state={"streak": streak}) + [
            (VEC_A, struct.pack("<3f", *origin)), (VEC_B, struct.pack("<3f", *target_pt)),
            (VEC_C, struct.pack("<3f", *norm)), (VEC_OUT1, bytes(12)),
        ]
        _, _, cap = run(read, 0x007B193C, 0, [VEC_A, VEC_B, VEC_C, VEC_OUT1], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(VEC_OUT1, 12)])
        cases.append({
            "mode": "perpendicular",
            "label": label,
            "streak": streak,
            "origin": list(origin),
            "target": list(target_pt),
            "normal": list(norm),
            "result": list(struct.unpack("<3f", cap[VEC_OUT1])),
        })

    # 5. SelectBestAvoidanceRay (0x007B20AC)
    for label, a1, a2, b1, b2, probe in [
        ("ray_pick_b", (10.0, 0.0, 0.0), (-10.0, 0.0, 0.0), (0.0, 0.0, 15.0), (0.0, 0.0, -15.0), (6.0, 0.0, 1.0)),
        ("ray_pick_a", (0.0, 0.0, 20.0), (0.0, 0.0, -20.0), (8.0, 0.0, 0.0), (-8.0, 0.0, 0.0), (1.0, 0.0, 9.0)),
        ("ray_tie", (5.0, 0.0, 0.0), (-5.0, 0.0, 0.0), (0.0, 0.0, 5.0), (0.0, 0.0, -5.0), (2.0, 0.0, 2.0)),
    ]:
        mem = make_env(False) + [
            (VEC_A, struct.pack("<3f", *a1)), (VEC_B, struct.pack("<3f", *a2)),
            (VEC_C, struct.pack("<3f", *b1)), (VEC_D, struct.pack("<3f", *b2)),
            (VEC_E, struct.pack("<3f", *probe)), (VEC_OUT1, bytes(12)), (FLT_OUT, bytes(4)),
        ]
        run(read, 0x007B20AC, 0, [VEC_A, VEC_B, VEC_C, VEC_D, VEC_E, VEC_OUT1, FLT_OUT], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem)
        _, _, cap = run(read, 0x007B20AC, 0, [VEC_A, VEC_B, VEC_C, VEC_D, VEC_E, VEC_OUT1, FLT_OUT], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(VEC_OUT1, 12), (FLT_OUT, 4)])
        cases.append({
            "mode": "select_ray",
            "label": label,
            "a1": list(a1), "a2": list(a2), "b1": list(b1), "b2": list(b2), "probe": list(probe),
            "dir": list(struct.unpack("<3f", cap[VEC_OUT1])),
            "clearance": struct.unpack("<f", cap[FLT_OUT])[0],
        })

    # 6. ComputeUnstickWaypoint (0x007B1AD0)
    for label, has_wall, probe_mode, streak, rot_y, hw, hd, center, o_pos, o_aim, t_pos, anchor in [
        ("unstick_ring_s5", False, 0, 5, 0, 10.0, 10.0, (0.0, 0.0, 0.0), (1.0, 2.0, -5.0), (1.0, 2.0, -5.0), (4.0, 0.0, 6.0), (2.0, 0.0, 10.0)),
        ("unstick_ring_s12", False, 1, 12, 0, 8.0, 8.0, (0.0, 0.0, 0.0), (1.0, 2.0, -5.0), (1.0, 2.0, -5.0), (4.0, 0.0, 6.0), (2.0, 0.0, 10.0)),
        ("unstick_box_hit_s20", True, 2, 20, 0x1000, 16.0, 8.0, (0.0, 0.0, 0.0), (1.0, 4.0, -8.0), (1.0, 4.0, -8.0), (3.0, 4.0, 10.0), (3.0, 4.0, 10.0)),
    ]:
        mem = make_env(
            has_wall,
            owner={"mode": probe_mode, "rotY": rot_y, "hw": hw, "halfDepth": hd, "cx": center[0], "cy": center[1], "cz": center[2], "pos": o_pos, "aim": o_aim},
            target={"pos": t_pos},
            state={"streak": streak, "anchor": anchor},
        ) + [(VEC_OUT1, bytes(12))]
        _, _, cap = run(read, 0x007B1AD0, 0, [VEC_OUT1], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(VEC_OUT1, 12)])
        cases.append({
            "mode": "unstick",
            "label": label,
            "hasWall": has_wall,
            "probeMode": probe_mode, "streak": streak, "rotY": rot_y, "hw": hw, "hd": hd,
            "center": list(center), "ownerPos": list(o_pos), "ownerAim": list(o_aim),
            "targetPos": list(t_pos), "anchor": list(anchor),
            "result": list(struct.unpack("<3f", cap[VEC_OUT1])),
        })

    # 7. UpdateStuckActionState (0x007B267C)
    for label, dest, chase, streak, act_id, mv_t, act_t, nav_fl in [
        ("stuck_near_reset", (0.0, 0.0, 0.0), (3.0, 0.0, 4.0), 0, 5, 10, 4, 0x4000),
        ("stuck_far_inc", (0.0, 0.0, 0.0), (20.0, 0.0, 0.0), 0, 5, 0, 4, 0),
        ("stuck_far_wrap300", (0.0, 0.0, 0.0), (20.0, 0.0, 0.0), 5, 7, 299, 4, 0x4000),
    ]:
        mem = make_env(False, state={"dest": dest, "chase": chase, "streak": streak, "actionId": act_id, "moveTimer": mv_t, "actTimer": act_t, "navFlags": nav_fl})
        res, _, cap = run(read, 0x007B267C, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(STATE, 0xE8)])
        st = cap[STATE]
        cases.append({
            "mode": "stuck_state",
            "label": label,
            "dest": list(dest), "chase": list(chase),
            "inStreak": streak, "inActionId": act_id, "inMoveTimer": mv_t, "inActTimer": act_t, "inFlags": nav_fl,
            "result": res != 0,
            "outActionId": struct.unpack_from("<i", st, 0x24)[0],
            "outActTimer": struct.unpack_from("<h", st, 0x5C)[0],
            "outMoveTimer": struct.unpack_from("<h", st, 0x6A)[0],
            "outFlags": struct.unpack_from("<I", st, 0x80)[0],
            "outStreak": struct.unpack_from("<b", st, 0x8C)[0],
        })

    # 8. Full UpdateNavigation (0x007B1134)
    for label, has_wall, owner_fl, nav_fl, nav_m, rad_off, streak, prev_streak, o_pos, o_aim, t_pos, t_aim, anchor, flank_ref in [
        ("nav_clear_unstick_box", False, 0x20, 0x100, 0, 5.0, 5, 0, (1.0, 2.0, -5.0), (1.0, 2.0, -5.0), (4.0, 2.0, 6.0), (4.0, 2.0, 6.0), (2.0, 2.0, 10.0), (0.0, 0.0, 0.0)),
        ("nav_wall_detour", True, 0, 0x100, 0, 15.0, 0, 0, (0.0, 2.0, -8.0), (0.0, 2.0, -8.0), (2.0, 2.0, 6.0), (2.0, 2.0, 6.0), (0.0, 2.0, 8.0), (0.0, 0.0, 0.0)),
        ("nav_out_of_range_reset", False, 0, 0x20, 1, 0.0, 0, 0, (0.0, 0.0, 0.0), (1.0, 2.0, 3.0), (0.0, 0.0, 0.0), (0.0, 0.0, 0.0), (50.0, 0.0, 0.0), (0.0, 0.0, 0.0)),
    ]:
        mem = make_env(
            has_wall,
            owner={"flags": owner_fl, "mode": 0, "hw": 10.0, "halfDepth": 10.0, "pos": o_pos, "aim": o_aim, "flankRef": flank_ref},
            target={"pos": t_pos, "aim": t_aim},
            state={"navFlags": nav_fl, "navMode": nav_m, "actRadOff": rad_off, "streak": streak, "prevStreak": prev_streak, "anchor": anchor},
        )
        res, _, cap = run(read, 0x007B1134, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem, capture=[(STATE, 0xE8)])
        st = cap[STATE]
        cases.append({
            "mode": "full_update",
            "label": label,
            "hasWall": has_wall,
            "ownerFlags": owner_fl, "inNavFlags": nav_fl, "inNavMode": nav_m,
            "radOff": rad_off, "inStreak": streak, "inPrevStreak": prev_streak,
            "ownerPos": list(o_pos), "ownerAim": list(o_aim),
            "targetPos": list(t_pos), "targetAim": list(t_aim),
            "inAnchor": list(anchor), "flankRef": list(flank_ref),
            "result": res != 0,
            "outNavMode": struct.unpack_from("<i", st, 0x7C)[0],
            "outNavFlags": struct.unpack_from("<I", st, 0x80)[0],
            "outBypassTicks": struct.unpack_from("<h", st, 0x90)[0],
            "outTangent": list(struct.unpack_from("<3f", st, 0x94)),
            "outWaypoint": list(struct.unpack_from("<3f", st, 0xA0)),
            "outDest": list(struct.unpack_from("<3f", st, 0xAC)),
            "outChase": list(struct.unpack_from("<3f", st, 0xD0)),
            "outAnchor": list(struct.unpack_from("<3f", st, 0xDC)),
        })

    write("007B1134.json", cases)


def partner_combat_sensor_vectors(read):
    """Batch 69: PartnerCombatSensor (0x007AF1A8..0x007AFCA8, 0x007ADA38, 0x007B4420, 0x007B298C..0x007B2BC0)."""
    cases = []

    STATE = 0x50090000
    OWNER = 0x50091000
    OWNER_ENT = 0x50092000
    TARGET = 0x50093000
    TARGET_ENT = 0x50094000
    PROBE_ENT = 0x50095000
    ENM0 = 0x50096000
    ENM1 = 0x50097000
    OBJ0 = 0x50098000
    ENM0_COL = 0x50099000
    ENM1_COL = 0x50099400
    OBJ0_COL = 0x50099800
    PROBE_COL = 0x50099C00
    SUBCMD_STUB = 0x5009A000
    SUBCMD_BUF = 0x5009A100
    SUBCMD_CNT = 0x5009A200
    ARR_SORT = 0x5009A400
    VEC_ORIGIN = 0x5009A500
    TECH_RULES = 0x5009B000
    MTX_STACK = 0x5009B800
    FS_BASE_69 = 0x5000EA00

    # Capture 16 bytes from ecx + increment SUBCMD_CNT
    subcmd_stub = (
        b"\xFF\x05" + struct.pack("<I", SUBCMD_CNT)
        + b"\x8B\x01\xA3" + struct.pack("<I", SUBCMD_BUF)
        + b"\x8B\x41\x04\xA3" + struct.pack("<I", SUBCMD_BUF + 4)
        + b"\x8B\x41\x08\xA3" + struct.pack("<I", SUBCMD_BUF + 8)
        + b"\x8B\x41\x0C\xA3" + struct.pack("<I", SUBCMD_BUF + 12)
        + b"\xC3"
    )

    def make_collider_entry(local_center, f18, world_center, f28=0):
        buf = bytearray(0x2C)
        struct.pack_into("<3f", buf, 0x00, *local_center)
        struct.pack_into("<I", buf, 0x18, f18)
        struct.pack_into("<3f", buf, 0x1C, *world_center)
        struct.pack_into("<I", buf, 0x28, f28)
        return bytes(buf)

    def make_entity(eid, pos, prev_pos=None, flags=0, task_flags=0, rot_y=0, col_ptr=0, col_cnt=0, hp=100, max_hp=100, tp=50, max_tp=100, opmode=3):
        ent = bytearray(0x980)
        struct.pack_into("<H", ent, 0x08, task_flags)
        struct.pack_into("<H", ent, 0x1C, eid)
        struct.pack_into("<I", ent, 0x30, flags)
        struct.pack_into("<3f", ent, 0x38, *pos)
        struct.pack_into("<3f", ent, 0x44, *(prev_pos if prev_pos else pos))
        struct.pack_into("<i", ent, 0x60, rot_y)
        struct.pack_into("<II", ent, 0xA4, col_ptr, col_cnt)
        struct.pack_into("<hh", ent, 0x2BC, max_hp, max_tp)
        struct.pack_into("<hh", ent, 0x334, hp, tp)
        return bytes(ent)

    def make_pmt_rules():
        rules = bytearray(20 * 12)
        for tid in range(20):
            # Byte +0: TP cost = 10, +1: class byte bits = 0xff, +2..3: required etc
            struct.pack_into("<BB", rules, tid * 12, 10, 0xFF)
        return bytes(rules)

    # 1. IsTargetableEnemyCollider (0x007B4420)
    for label, ptr_null, task_fl, ent_fl in [
        ("targetable_ok", False, 0, 0x20000000),
        ("targetable_null", True, 0, 0),
        ("targetable_queued", False, 1, 0),
        ("targetable_forbidden_2000000", False, 0, 0x02000000),
        ("targetable_forbidden_40000", False, 0, 0x00040000),
        ("targetable_forbidden_800", False, 0, 0x00000800),
    ]:
        mem = [(ENM0, make_entity(0x1001, (0, 0, 0), flags=ent_fl, task_flags=task_fl)), (FS_BASE_69, bytes(0x20))]
        res, _, _ = run(read, 0x007B4420, 0, [0 if ptr_null else ENM0], registers={"fpcw": 0x027F}, memory=mem, fs_base=FS_BASE_69)
        cases.append({
            "mode": "targetable",
            "label": label,
            "isNull": ptr_null,
            "taskFlags": task_fl,
            "entityFlags": ent_fl,
            "expected": res != 0,
        })

    # 2. UpdateActorMovementFlag (0x007AF628)
    for label, pos, prev_pos in [
        ("move_still", (5.0, 0.0, 5.0), (5.2, 0.0, 5.1)),
        ("move_exceeded", (5.0, 0.0, 5.0), (4.0, 0.0, 5.0)),
    ]:
        ow = bytearray(0x120)
        struct.pack_into("<I", ow, 0x94, OWNER_ENT)
        mem = [(OWNER, bytes(ow)), (OWNER_ENT, make_entity(1, pos, prev_pos)), (FS_BASE_69, bytes(0x20))]
        res, _, cap = run(read, 0x007AF628, 0, [], registers={"ecx": OWNER, "fpcw": 0x027F}, memory=mem, capture=[(OWNER + 0x8C, 4)], fs_base=FS_BASE_69)
        cases.append({
            "mode": "movement_flag",
            "label": label,
            "pos": list(pos), "prevPos": list(prev_pos),
            "moved": res != 0,
            "outStateFlags": struct.unpack("<I", cap[OWNER + 0x8C])[0],
        })

    # 3. MonitorActorHealthAndStatus (0x007AF694)
    for label, st_fl, aux_fl, eff_fl, hp, max_hp, tp, max_tp in [
        ("hp_healthy", 0, 0, 0, 90, 100, 80, 100),
        ("hp_low75_clean", 0, 0, 0x02, 70, 100, 15, 100),
        ("hp_mid_combat_flag2", 2, 0, 0, 50, 100, 80, 100),
        ("hp_emergency_10", 2, 0, 0, 10, 100, 0, 100),
    ]:
        ow = bytearray(0x120)
        struct.pack_into("<III", ow, 0x8C, st_fl, aux_fl, OWNER_ENT)
        mem = [(OWNER, bytes(ow)), (OWNER_ENT, make_entity(1, (0, 0, 0), flags=eff_fl, hp=hp, max_hp=max_hp, tp=tp, max_tp=max_tp)), (FS_BASE_69, bytes(0x20))]
        res, _, cap = run(read, 0x007AF694, 0, [], registers={"ecx": OWNER, "fpcw": 0x027F}, memory=mem, capture=[(OWNER + 0x8C, 8)], fs_base=FS_BASE_69)
        cases.append({
            "mode": "health_status",
            "label": label,
            "inStateFlags": st_fl, "inAuxFlags": aux_fl, "effectFlags": eff_fl,
            "hp": hp, "maxHp": max_hp, "tp": tp, "maxTp": max_tp,
            "alerted": res != 0,
            "outStateFlags": struct.unpack_from("<I", cap[OWNER + 0x8C], 0)[0],
            "outAuxFlags": struct.unpack_from("<I", cap[OWNER + 0x8C], 4)[0],
        })

    # 4. MonitorHpDamageDrop (0x007AFFC4)
    for label, prev_hp, cur_hp, max_hp in [
        ("drop_init", 0, 120, 200),
        ("drop_healed", 100, 150, 200),
        ("drop_35pct", 170, 100, 200),
        ("drop_25pct", 150, 100, 200),
        ("drop_5pct", 110, 100, 200),
        ("drop_unchanged", 100, 100, 200),
    ]:
        ow = bytearray(0x120)
        struct.pack_into("<h", ow, 0x88, prev_hp)
        struct.pack_into("<I", ow, 0x94, OWNER_ENT)
        mem = [(OWNER, bytes(ow)), (OWNER_ENT, make_entity(1, (0, 0, 0), hp=cur_hp, max_hp=max_hp)), (FS_BASE_69, bytes(0x20))]
        res, _, cap = run(read, 0x007AFFC4, 0, [], registers={"ecx": OWNER, "fpcw": 0x027F}, memory=mem, capture=[(OWNER + 0x88, 12)], fs_base=FS_BASE_69)
        cases.append({
            "mode": "hp_drop",
            "label": label,
            "prevHp": prev_hp, "curHp": cur_hp, "maxHp": max_hp,
            "changed": res != 0,
            "outPrevHp": struct.unpack_from("<h", cap[OWNER + 0x88], 0)[0],
            "outAuxFlags": struct.unpack_from("<I", cap[OWNER + 0x88], 8)[0],
        })

    # 5. SortEnemyThreatEntries (0x007ADA38)
    raw_unsorted = [(0x1002, 1, 45.0), (0x1001, 0, 10.0), (0x1003, 2, 25.0), (0x1004, 0, 10.0), (0x1005, 1, 5.0)]
    buf_sort = b"".join(struct.pack("<Iif", eid, ci, dsq) for eid, ci, dsq in raw_unsorted)
    mem_sort = [(OWNER, bytes(0x80)), (ARR_SORT, buf_sort), (FS_BASE_69, bytes(0x20))]
    _, _, cap_sort = run(read, 0x007ADA38, 0, [ARR_SORT, 0, len(raw_unsorted) - 1], registers={"ecx": OWNER, "fpcw": 0x027F}, memory=mem_sort, capture=[(ARR_SORT, len(raw_unsorted) * 12)], fs_base=FS_BASE_69)
    sorted_out = [list(struct.unpack_from("<Iif", cap_sort[ARR_SORT], i * 12)) for i in range(len(raw_unsorted))]
    cases.append({
        "mode": "sort_threats",
        "label": "quicksort_5",
        "input": [list(x) for x in raw_unsorted],
        "expected": sorted_out,
    })

    # 6. ScanHostileColliders (0x007AF2A0) & ScanHostileCollidersForTarget (0x007AFCA8)
    ow = bytearray(0x120)
    struct.pack_into("<I", ow, 0x94, OWNER_ENT)
    enm0_cols = make_collider_entry((0, 0, 0), 0x8000, (10.0, 0.0, 0.0)) + make_collider_entry((0, 0, 0), 0x0001, (2.0, 0.0, 0.0))
    enm1_cols = make_collider_entry((0, 0, 0), 0x8000, (4.0, 0.0, 0.0))
    obj0_cols = make_collider_entry((0, 0, 0), 0x8000, (1.0, 0.0, 0.0))
    mem_scan = [
        (OWNER, bytes(ow)),
        (OWNER_ENT, make_entity(0x0001, (0.0, 0.0, 0.0))),
        (ENM0, make_entity(0x1002, (10.0, 0.0, 0.0), flags=0x20000000, col_ptr=ENM0_COL, col_cnt=2)),
        (ENM1, make_entity(0x1001, (4.0, 0.0, 0.0), flags=0x20000000, col_ptr=ENM1_COL, col_cnt=1)),
        (OBJ0, make_entity(0x4001, (1.0, 0.0, 0.0), flags=0x40000000, col_ptr=OBJ0_COL, col_cnt=1)),
        (ENM0_COL, enm0_cols), (ENM1_COL, enm1_cols), (OBJ0_COL, obj0_cols),
        (0x00AAD720, struct.pack("<IIII", OWNER_ENT, ENM0, ENM1, OBJ0) + bytes(655 * 4)),
        (0x00AAE168, struct.pack("<i", 1)),
        (0x00AAE164, struct.pack("<i", 2)),
        (0x00AAE160, struct.pack("<i", 1)),
        (0x00AAE16C, struct.pack("<i", 4)),
        (0x00AAFC9C, struct.pack("<I", 3)),
        (VEC_ORIGIN, struct.pack("<3f", 0.0, 0.0, 0.0)),
        (FS_BASE_69, bytes(0x20)),
    ]
    res_all, _, cap_all = run(read, 0x007AFC2C, 0, [u32_from_float(20.0)], registers={"ecx": OWNER, "fpcw": 0x027F}, memory=mem_scan, capture=[(OWNER, 0x90)], fs_base=FS_BASE_69)
    hits_all = [list(struct.unpack_from("<Iif", cap_all[OWNER], 4 + i * 12)) for i in range(struct.unpack_from("<i", cap_all[OWNER], 0)[0])]
    res_one, _, cap_one = run(read, 0x007AFC68, 0, [u32_from_float(20.0), 0x1002], registers={"ecx": OWNER, "fpcw": 0x027F}, memory=mem_scan, capture=[(OWNER, 0x90)], fs_base=FS_BASE_69)
    hits_one = [list(struct.unpack_from("<Iif", cap_one[OWNER], 4 + i * 12)) for i in range(struct.unpack_from("<i", cap_one[OWNER], 0)[0])]
    cases.append({
        "mode": "scan_threats",
        "label": "scan_all_and_target",
        "allFound": res_all != 0,
        "allHits": hits_all,
        "allStateFlags": struct.unpack_from("<I", cap_all[OWNER], 0x8C)[0],
        "oneFound": res_one != 0,
        "oneHits": hits_one,
        "oneStateFlags": struct.unpack_from("<I", cap_one[OWNER], 0x8C)[0],
    })

    # 7. UpdateOwnerProtectionAndCombat (0x007AF1A8)
    st7 = bytearray(0xE8)
    struct.pack_into("<ii", st7, 0x24, 5, 0)
    struct.pack_into("<II", st7, 0x74, TARGET, OWNER)
    tg7 = bytearray(0x120)
    struct.pack_into("<I", tg7, 0x94, TARGET_ENT)
    mem_prot = list(mem_scan) + [
        (STATE, bytes(st7)),
        (TARGET, bytes(tg7)),
        (TARGET_ENT, make_entity(0x0002, (2.0, 0.0, 0.0), prev_pos=(0.0, 0.0, 0.0), flags=0x01, hp=20, max_hp=100, tp=10, max_tp=100)),
    ]
    _, _, cap_prot = run(read, 0x007AF1A8, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem_prot, capture=[(STATE, 0xE8), (TARGET + 0x8C, 8)], fs_base=FS_BASE_69)
    cases.append({
        "mode": "owner_protection",
        "label": "status_and_low_hp_enemy_near",
        "outActionId": struct.unpack_from("<i", cap_prot[STATE], 0x24)[0],
        "outFlags": struct.unpack_from("<I", cap_prot[STATE], 0x80)[0],
        "outRecoveryTick": struct.unpack_from("<h", cap_prot[STATE], 0x70)[0],
        "outPriorityTick": struct.unpack_from("<h", cap_prot[STATE], 0x6C)[0],
        "outTargetStateFlags": struct.unpack_from("<I", cap_prot[TARGET + 0x8C], 0)[0],
        "outTargetAuxFlags": struct.unpack_from("<I", cap_prot[TARGET + 0x8C], 4)[0],
    })

    # 8. UpdateTargetTrackingAndLock (0x007AF7EC)
    st8 = bytearray(0xE8)
    struct.pack_into("<f", st8, 0x38, 25.0)
    struct.pack_into("<II", st8, 0x74, TARGET, OWNER)
    struct.pack_into("<iII", st8, 0x7C, 1, 0, 0)
    struct.pack_into("<3f", st8, 0xDC, 0.0, 0.0, 10.0)
    ow8 = bytearray(0x120)
    struct.pack_into("<hH", ow8, 0x88, 100, 1)
    struct.pack_into("<III", ow8, 0x8C, 0, 0, OWNER_ENT)
    struct.pack_into("<I", ow8, 0xA8, PROBE_ENT)
    tg8 = bytearray(0x120)
    struct.pack_into("<H", tg8, 0x8A, 0x1002)
    struct.pack_into("<I", tg8, 0x94, TARGET_ENT)
    probe_col = bytearray(0x2C)
    struct.pack_into("<I3f", probe_col, 0x18, 0x0007, 0.0, 0.0, 0.0)
    obj_col8 = make_collider_entry((0, 0, 0), 0x8007, (1.0, 0.0, 0.0), f28=0x3F800000)
    mem_trk = [
        (STATE, bytes(st8)),
        (OWNER, bytes(ow8)),
        (OWNER_ENT, make_entity(0x0001, (0.0, 0.0, 0.0), prev_pos=(0.0, 0.0, 0.0), hp=60, max_hp=100, tp=80, max_tp=100)),
        (TARGET, bytes(tg8)),
        (TARGET_ENT, make_entity(0x0002, (3.0, 0.0, 4.0))),
        (PROBE_ENT, make_entity(0x0003, (0.0, 0.0, 0.0), col_ptr=PROBE_COL, col_cnt=1)),
        (PROBE_COL, bytes(probe_col)),
        (ENM0, make_entity(0x1002, (5.0, 0.0, 0.0), flags=0x20000000, col_ptr=ENM0_COL, col_cnt=1)),
        (ENM0_COL, make_collider_entry((0, 0, 0), 0x8007, (5.0, 0.0, 0.0))),
        (OBJ0, make_entity(0x4001, (1.0, 0.0, 0.0), flags=0x40000000, rot_y=0x2000, col_ptr=OBJ0_COL, col_cnt=1)),
        (OBJ0_COL, obj_col8),
        (0x00AAD720, struct.pack("<IIII", OWNER_ENT, ENM0, OBJ0, 0) + bytes(655 * 4)),
        (0x00AAE168, struct.pack("<i", 1)),
        (0x00AAE164, struct.pack("<i", 1)),
        (0x00AAE160, struct.pack("<i", 1)),
        (0x00AAE16C, struct.pack("<i", 3)),
        (0x00AAFC9C, struct.pack("<I", 3)),
        (0x00AF0328, struct.pack("<I", MTX_STACK)),
        (0x00AF0380, struct.pack("<II", 128, 0)),
        (MTX_STACK, bytes(512)),
        (FS_BASE_69, bytes(0x20)),
    ]
    _, _, cap_trk = run(read, 0x007AF7EC, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem_trk, capture=[(STATE, 0xE8), (OWNER, 0x120)], fs_base=FS_BASE_69)
    cases.append({
        "mode": "target_tracking",
        "label": "obstacle_drop35_idle",
        "outActionId": struct.unpack_from("<i", cap_trk[STATE], 0x24)[0],
        "outDistToTarget": struct.unpack_from("<f", cap_trk[STATE], 0x58)[0],
        "outNavFlags": struct.unpack_from("<I", cap_trk[STATE], 0x80)[0],
        "outStreak": struct.unpack_from("<b", cap_trk[STATE], 0x8C)[0],
        "outOwnerFlags": struct.unpack_from("<I", cap_trk[OWNER], 0x8C)[0],
        "outOwnerAuxFlags": struct.unpack_from("<I", cap_trk[OWNER], 0x90)[0],
        "outHeadingY": struct.unpack_from("<i", cap_trk[OWNER], 0x98)[0],
        "outObstacleRotY": struct.unpack_from("<i", cap_trk[OWNER], 0x104)[0],
    })

    # 9. DispatchFollowSubcommand (0x007B298C), DispatchArriveSubcommand (0x007B29F0), CastPartnerTechnique (0x007B2BC0)
    for label, call_kind, tech_id, eff_fl, comb_fl in [
        ("subcmd_follow_40", "follow", 0, 0x100000, 0x1E),
        ("subcmd_arrive_42", "arrive", 0, 0, 0x1E),
        ("cast_resta_15", "cast", 15, 0, 0x1E),
        ("cast_foie_0", "cast", 0, 0, 0x1E),
        ("cast_foie_blocked", "cast", 0, 0, 0x0),
    ]:
        st9 = bytearray(0xE8)
        struct.pack_into("<II", st9, 0x74, TARGET, OWNER)
        struct.pack_into("<3f", st9, 0xAC, 12.5, 1.0, -7.25)
        ow9 = bytearray(0x120)
        struct.pack_into("<III", ow9, 0x7C, 0x1005, 0, 2)
        struct.pack_into("<H", ow9, 0x8A, 3)
        struct.pack_into("<I", ow9, 0x94, OWNER_ENT)
        tg9 = bytearray(0x120)
        struct.pack_into("<H", tg9, 0x8A, 1)
        ow_e9 = bytearray(make_entity(1, (0, 0, 0), flags=eff_fl, hp=100, max_hp=100, tp=80, max_tp=100))
        struct.pack_into("<I", ow_e9, 0x20, 0)      # StatusFlags clear
        struct.pack_into("<I", ow_e9, 0x324, 0)     # CombatAction lock clear
        struct.pack_into("<I", ow_e9, 0x328, comb_fl)
        struct.pack_into("<I", ow_e9, 0x33C, 0)
        struct.pack_into("<I", ow_e9, 0x3EC, 3)     # ActionModeId = 3
        struct.pack_into("<b", ow_e9, 0x961, 0)
        for tid in range(19):
            ow_e9[0x460 + 72 + tid] = 4 if tid == tech_id else 0xFF
            ow_e9[0x460 + 92 + tid] = 29
            ow_e9[0x460 + 112 + tid] = 29
        mem9 = [
            (STATE, bytes(st9)), (OWNER, bytes(ow9)), (OWNER_ENT, bytes(ow_e9)), (TARGET, bytes(tg9)),
            (SUBCMD_STUB, subcmd_stub), (SUBCMD_BUF, bytes(32)), (SUBCMD_CNT, struct.pack("<I", 0)),
            (0x008003E0, b"\xE9" + struct.pack("<i", SUBCMD_STUB - (0x008003E0 + 5))),
            (0x00A954B8, struct.pack("<I", TECH_RULES)),
            (TECH_RULES, make_pmt_rules()),
            (0x00A942C0, struct.pack("<I", 0)),
            (0x00A94290, struct.pack("<I", 0)),
            (0x00A96520, bytes(0x60)),
            (0x00A96400, bytes(0x60)),
            (0x00AAFC9C, struct.pack("<I", 3)),
            (FS_BASE_69, bytes(0x20)),
        ]
        if call_kind == "follow":
            fn, args = 0x007B298C, []
        elif call_kind == "arrive":
            fn, args = 0x007B29F0, []
        else:
            fn, args = 0x007B2BC0, [tech_id]
        _, _, cap9 = run(read, fn, 0, args, registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem9, capture=[(STATE, 0xE8), (SUBCMD_BUF, 16), (SUBCMD_CNT, 4)], fs_base=FS_BASE_69)
        cases.append({
            "mode": "subcommand",
            "label": label,
            "kind": call_kind,
            "techId": tech_id,
            "effFlags": eff_fl,
            "combatFlags": comb_fl,
            "dispatchedCount": struct.unpack("<I", cap9[SUBCMD_CNT])[0],
            "packetHex": cap9[SUBCMD_BUF][: (16 if call_kind == "follow" else 12)].hex(),
            "outActionId": struct.unpack_from("<i", cap9[STATE], 0x24)[0],
            "outNavFlags": struct.unpack_from("<I", cap9[STATE], 0x80)[0],
        })

    write("007AF1A8.json", cases)


def partner_behavior_vectors(read):
    """Batch 70: PartnerBehaviorController & item/entity helpers (0x007AEFD4, 0x007B00BC..0x007B0FDC, 0x007B2764..0x007B34E8, 0x00578C74, 0x006EA71C, 0x0067E408, 0x0068FAA8, 0x0068DBBC, 0x007B4570)."""
    cases = []

    STATE = 0x500B0000
    OWNER = 0x500B1000
    OWNER_ENT = 0x500B2000
    TARGET = 0x500B3000
    TARGET_ENT = 0x500B4000
    ENM0 = 0x500B5000
    ENM1 = 0x500B6000
    PROBE_ENT = 0x500B7000
    ENM0_COL = 0x500B8000
    ENM1_COL = 0x500B8400
    PROBE_COL = 0x500B8800
    INV_CTRL = 0x500B9000
    INV_ROOT = 0x500B9400
    NODE0 = 0x500B9500
    NODE1 = 0x500B9580
    ITEM0 = 0x500B9800
    ITEM1 = 0x500B9980
    VT_TBL = 0x500BA000
    EQ_TBL = 0x500BB000
    MTX_STACK = 0x500BC000
    SUBCMD_STUB = 0x500BD000
    SUBCMD_BUF = 0x500BD100
    SUBCMD_CNT = 0x500BD200
    RAND_SEED = 0x500BD300
    BUBBLE_STUB = 0x500BD400
    BUBBLE_LOG = 0x500BD500
    BUBBLE_CNT = 0x500BD600
    TECH_RULES = 0x500BD800
    FS_BASE_70 = 0x5000EB00

    # CRT _rand LCG at 0x008587A5 backed by RAND_SEED
    rand_lcg_stub = (
        b"\xA1" + struct.pack("<I", RAND_SEED)
        + b"\x69\xC0" + struct.pack("<I", 0x343FD)
        + b"\x05" + struct.pack("<I", 0x269EC3)
        + b"\xA3" + struct.pack("<I", RAND_SEED)
        + b"\xC1\xE8\x10"
        + b"\x25\xFF\x7F\x00\x00"
        + b"\xC3"
    )
    stub_ext = b"\xC2\x04\x00"
    vt_tbl = bytearray(0x80)
    struct.pack_into("<I", vt_tbl, 0x40, SUBCMD_STUB + 0x80)

    subcmd_stub = (
        b"\xFF\x05" + struct.pack("<I", SUBCMD_CNT)
        + b"\x8B\x01\xA3" + struct.pack("<I", SUBCMD_BUF)
        + b"\x8B\x41\x04\xA3" + struct.pack("<I", SUBCMD_BUF + 4)
        + b"\x8B\x41\x08\xA3" + struct.pack("<I", SUBCMD_BUF + 8)
        + b"\x8B\x41\x0C\xA3" + struct.pack("<I", SUBCMD_BUF + 12)
        + b"\xC3"
    )
    # Minimal stub for 0x007184F8 (entityId, msgPtr, arg) -> logs entityId and msgPtr
    bubble_stub = (
        b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", BUBBLE_LOG)
        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", BUBBLE_LOG + 4)
        + b"\xFF\x05" + struct.pack("<I", BUBBLE_CNT)
        + b"\x33\xC0\xC3"
    )

    def make_col(f18, world_pos):
        b = bytearray(0x2C)
        struct.pack_into("<I3f", b, 0x18, f18, *world_pos)
        return bytes(b)

    def make_player_ent(
        eid, pos, prev_pos=None, aim=None, flags=0, task_flags=0, task_parent=0, rot_y=0,
        live96=1, col_ptr=0, col_cnt=0, hp=100, max_hp=100, tp=80, max_tp=100,
        combat_flags=0x1E, act_id=0, action_mode=3, map_id=0, inv_ctrl_ptr=INV_CTRL,
        weapon_slot=0, disabled=0, learned_techs=None,
    ):
        e = bytearray(0xE00)
        struct.pack_into("<H", e, 0x08, task_flags)
        struct.pack_into("<I", e, 0x10, task_parent)
        struct.pack_into("<H", e, 0x1C, eid)
        struct.pack_into("<I", e, 0x30, flags)
        struct.pack_into("<3f", e, 0x38, *pos)
        struct.pack_into("<3f", e, 0x44, *(prev_pos if prev_pos else pos))
        struct.pack_into("<i", e, 0x60, rot_y)
        struct.pack_into("<H", e, 0x96, live96)
        struct.pack_into("<II", e, 0xA4, col_ptr, col_cnt)
        struct.pack_into("<hh", e, 0x2BC, max_hp, max_tp)
        struct.pack_into("<3f", e, 0x300, *(aim if aim else pos))
        struct.pack_into("<I", e, 0x328, combat_flags)
        struct.pack_into("<h", e, 0x32C, act_id)
        struct.pack_into("<hh", e, 0x334, hp, tp)
        struct.pack_into("<I", e, 0x3EC, action_mode)
        struct.pack_into("<i", e, 0x3F0, map_id)
        for tid in range(19):
            lv = 0xFF if learned_techs is None else learned_techs.get(tid, 0xFF)
            e[0x460 + 72 + tid] = lv
            e[0x460 + 92 + tid] = 29
            e[0x460 + 112 + tid] = 29
        struct.pack_into("<H", e, 0x750, weapon_slot)
        struct.pack_into("<I", e, 0xDF0, disabled)
        struct.pack_into("<I", e, 0xDF4, inv_ctrl_ptr)
        return bytes(e)

    def make_node(type_tag, child_ptr, next_ptr, item_ptr):
        b = bytearray(0x40)
        struct.pack_into("<I", b, 0x04, type_tag)
        struct.pack_into("<I", b, 0x10, next_ptr)
        struct.pack_into("<I", b, 0x18, child_ptr)
        struct.pack_into("<I", b, 0x1C, item_ptr)
        return bytes(b)

    def make_item(item_id, cat, sub_t, sub_arg):
        b = bytearray(0x100)
        struct.pack_into("<I", b, 0x00, VT_TBL)
        struct.pack_into("<I", b, 0xD8, item_id)
        struct.pack_into("<BBB", b, 0xF2, cat, sub_t, sub_arg)
        return bytes(b)

    def make_state(
        combat_eng=0, act_id=0, init_flag=1, beh_mask=0, scan_r=25.0, act_off=5.0,
        tether_r=15.0, max_chase=20.0, leash_pad=0.0, off_tier=0, cnt_pct=50, tech_pct=50,
        dist_target=0.0, act_t=0, combo=0, death_t=0, idle_sp_t=0, thr_t=0, stall_t=0,
        mv_t=0, pri_t=0, idle_t=0, rec_t=0, target_ptr=TARGET, owner_ptr=OWNER,
        nav_mode=0, nav_fl=0, has_pri=0, dist_own=0.0, streak=0, pstreak=0,
        cooldown=0, bypass=0, supp=0,
        dest=(0.0, 0.0, 0.0), chase=(0.0, 0.0, 0.0), anchor=(0.0, 0.0, 0.0),
    ):
        st = bytearray(0xE8)
        struct.pack_into("<i", st, 0x1C, combat_eng)
        struct.pack_into("<ii", st, 0x24, act_id, init_flag)
        struct.pack_into("<If", st, 0x34, beh_mask, scan_r)
        struct.pack_into("<ffff", st, 0x40, act_off, tether_r, max_chase, leash_pad)
        struct.pack_into("<bxBB", st, 0x50, off_tier, cnt_pct, tech_pct)
        struct.pack_into("<f", st, 0x58, dist_target)
        struct.pack_into("<hh", st, 0x5C, act_t, combo)
        struct.pack_into("<hhhhhhhh", st, 0x62, death_t, idle_sp_t, thr_t, stall_t, mv_t, pri_t, idle_t, rec_t)
        struct.pack_into("<II", st, 0x74, target_ptr, owner_ptr)
        struct.pack_into("<iIif", st, 0x7C, nav_mode, nav_fl, has_pri, dist_own)
        struct.pack_into("<bbhh", st, 0x8C, streak, pstreak, cooldown, bypass)
        struct.pack_into("<h", st, 0x92, supp)
        struct.pack_into("<3f", st, 0xAC, *dest)
        struct.pack_into("<3f", st, 0xD0, *chase)
        struct.pack_into("<3f", st, 0xDC, *anchor)
        return bytearray(st)

    def make_actor(ent_ptr=0, client_idx=1, st_fl=0, aux_fl=0, targ_eid=0, slot_fl=0, col_idx=0, prev_hp=100, threats=None, probe_ptr=0):
        ow = bytearray(0x120)
        if threats:
            struct.pack_into("<i", ow, 0x00, len(threats))
            for i, (eid, ci, d2) in enumerate(threats[:10]):
                struct.pack_into("<Iif", ow, 4 + i * 12, eid, ci, d2)
        struct.pack_into("<III", ow, 0x7C, targ_eid, slot_fl, col_idx)
        struct.pack_into("<hH", ow, 0x88, prev_hp, client_idx)
        struct.pack_into("<III", ow, 0x8C, st_fl, aux_fl, ent_ptr)
        struct.pack_into("<I", ow, 0xA8, probe_ptr)
        return bytearray(ow)

    def make_pmt_rules():
        rules = bytearray(20 * 12)
        for tid in range(20):
            struct.pack_into("<BB", rules, tid * 12, 10, 0xFF)
        return bytes(rules)

    def base_shared_mem(slots=None, op_mode=3, battle=0, seed=1, inv_items=None):
        slot_ptrs = bytearray(12 * 4)
        if slots:
            for idx, ptr in slots.items():
                struct.pack_into("<I", slot_ptrs, idx * 4, ptr)
        inv_ctrl = bytearray(0x200)
        struct.pack_into("<I", inv_ctrl, 0x1C4, INV_ROOT)
        m = [
            (0x00A94254, bytes(slot_ptrs)),
            (0x00AAFC9C, struct.pack("<I", op_mode)),
            (0x00A942C0, struct.pack("<i", battle)),
            (0x00A94290, bytes(8)),
            (0x00A942A0, struct.pack("<i", 0)),
            (0x00A49510, struct.pack("<i", 0)),
            (0x00A95624, struct.pack("<i", 0)),
            (0x00A954B8, struct.pack("<I", TECH_RULES)),
            (TECH_RULES, make_pmt_rules()),
            (0x00A96520, bytes(0x60)),
            (0x00A96400, bytes(0x60)),
            (0x00A94370, bytes(16)),
            (0x00A9CBA0, bytes(16)),
            (0x009CBA2C, struct.pack("<I", 0x00A943BC)),
            (0x00AAB284, struct.pack("<I", 0x500BE000)),
            (0x500BE000, bytes(16)),
            (0x008003E0, b"\xE9" + struct.pack("<i", SUBCMD_STUB - (0x008003E0 + 5))),
            (SUBCMD_STUB, subcmd_stub),
            (SUBCMD_STUB + 0x80, stub_ext),
            (VT_TBL, bytes(vt_tbl)),
            (EQ_TBL, bytes(14 * 292)),
            (SUBCMD_BUF, bytes(16)),
            (SUBCMD_CNT, struct.pack("<I", 0)),
            (0x008587A5, b"\xE9" + struct.pack("<i", (SUBCMD_STUB + 0x40) - (0x008587A5 + 5))),
            (SUBCMD_STUB + 0x40, rand_lcg_stub),
            (RAND_SEED, struct.pack("<I", seed)),
            (0x007184F8, b"\xE9" + struct.pack("<i", BUBBLE_STUB - (0x007184F8 + 5))),
            (BUBBLE_STUB, bubble_stub),
            (BUBBLE_LOG, bytes(16)),
            (BUBBLE_CNT, struct.pack("<I", 0)),
            (0x00814298, b"\x33\xC0\xC3"),
            (0x00AAD64C, struct.pack("<i", 0)),
            (0x00AAFCA0, struct.pack("<i", 0)),
            (0x00A90420, struct.pack("<i", 0)),
            (0x00AAD580, bytes(0x60)),
            (0x00AACAE0, bytes(32 * 0x6C)),
            (0x00AF0328, struct.pack("<I", MTX_STACK)),
            (0x00AF0380, struct.pack("<II", 128, 0)),
            (MTX_STACK, bytes(512)),
            (0x00A9B500, bytes(0x780)),
            (0x00AAB3F0, struct.pack("<I", 0x500BF400)),
            (0x00AAB4C0, bytes(16)),
            (0x00AAB4F0, bytes(16)),
            (0x00A9BC88, struct.pack("<I", 0x500BF800)),
            (0x500BF400, bytes(0x40)),
            (0x500BF800, bytes(160)),
            (FS_BASE_70, bytes(0x20)),
        ]
        m.append((INV_CTRL, bytes(inv_ctrl)))
        if inv_items:
            m.append((INV_ROOT, make_node(0, NODE0, 0, 0)))
            m.append((NODE0, make_node(0x00A943BC, 0, NODE1 if len(inv_items) > 1 else 0, ITEM0)))
            m.append((ITEM0, make_item(*inv_items[0])))
            if len(inv_items) > 1:
                m.append((NODE1, make_node(0x00A943BC, 0, 0, ITEM1)))
                m.append((ITEM1, make_item(*inv_items[1])))
        else:
            m.append((INV_ROOT, make_node(0, 0, 0, 0)))
        return m

    # 1. IsEntityLive (0x006EA71C) & FindLiveById (0x00578C74)
    for label, eid, live96 in [
        ("live_enemy", 0x1002, 1),
        ("dead_enemy", 0x1002, 0),
        ("live_player", 0x0001, 1),
        ("missing_id", 0x1099, 1),
    ]:
        mem1 = base_shared_mem(slots={1: OWNER_ENT}) + [
            (OWNER_ENT, make_player_ent(1, (1, 0, 2), live96=live96)),
            (ENM0, make_player_ent(0x1002, (5, 0, 6), live96=live96)),
            (0x00AAD720, struct.pack("<II", OWNER_ENT, ENM0) + bytes(657 * 4)),
            (0x00AAE168, struct.pack("<i", 1)),
            (0x00AAE164, struct.pack("<i", 1)),
            (0x00AAE160, struct.pack("<i", 0)),
            (0x00AAE16C, struct.pack("<i", 2)),
        ]
        res_live, _, _ = run(read, 0x006EA71C, 0, [ENM0], registers={"fpcw": 0x027F}, memory=mem1, fs_base=FS_BASE_70)
        res_find, _, _ = run(read, 0x00578C74, 0, [eid], registers={"fpcw": 0x027F}, memory=mem1, fs_base=FS_BASE_70)
        cases.append({
            "mode": "live_lookup",
            "label": label,
            "entityId": eid,
            "live96": live96,
            "isLiveObj": res_live != 0,
            "foundNonNull": res_find != 0,
        })

    # 2. FindItemIdByType (0x0068FAA8) & TryUseInventoryItemById (0x0068DBBC)
    for label, sub_t, sub_arg, hp, tp, op_mode in [
        ("mate_ok", 0, 0, 50, 80, 3),
        ("mate_hp_full_blocked", 0, 0, 100, 80, 3),
        ("fluid_ok", 1, 0, 100, 40, 3),
        ("missing_item", 6, 0, 50, 80, 3),
    ]:
        pbuf2 = make_player_ent(1, (0, 0, 0), hp=hp, max_hp=100, tp=tp, max_tp=100)
        mem2 = base_shared_mem(op_mode=op_mode, inv_items=[(0x11112222, 3, 0, 0), (0x33334444, 3, 1, 0)]) + [(OWNER_ENT, pbuf2)]
        found_id, _, _ = run(read, 0x0068FAA8, 0, [3, sub_t], registers={"ecx": OWNER_ENT, "fpcw": 0x027F}, memory=mem2, fs_base=FS_BASE_70)
        found_signed = struct.unpack("<i", struct.pack("<I", found_id))[0]
        use_ok, _, cap2 = run(read, 0x0068DBBC, 0, [found_id if found_signed != -1 else 0x11112222], registers={"ecx": OWNER_ENT, "fpcw": 0x027F}, memory=mem2, capture=[(SUBCMD_BUF, 8), (SUBCMD_CNT, 4)], fs_base=FS_BASE_70)
        cases.append({
            "mode": "item_use",
            "label": label,
            "subType": sub_t, "subArg": sub_arg, "hp": hp, "tp": tp, "opMode": op_mode,
            "foundItemId": found_signed,
            "usedOk": use_ok != 0,
            "sentCnt": struct.unpack("<I", cap2[SUBCMD_CNT])[0],
            "pktHex": cap2[SUBCMD_BUF][:8].hex(),
        })

    # 3. BeginFrameTick (0x007B34E8) & IsActorMissingOrDestroyed (0x007AF174)
    for label, init_fl, slot_present, task_fl in [
        ("init_first_frame", 0, True, 0),
        ("subsequent_frame", 1, True, 0),
        ("missing_slot_or_dead", 1, False, 0),
        ("queued_for_destroy", 1, True, 1),
    ]:
        st3 = make_state(init_flag=init_fl)
        ow3 = make_actor(ent_ptr=OWNER_ENT, client_idx=0, st_fl=0xFF, aux_fl=0xFF)
        tg3 = make_actor(ent_ptr=TARGET_ENT, client_idx=1, st_fl=0xAA, aux_fl=0xBB)
        slots3 = {0: OWNER_ENT, 1: TARGET_ENT} if slot_present else {1: TARGET_ENT}
        mem3 = base_shared_mem(slots=slots3) + [
            (STATE, bytes(st3)), (OWNER, bytes(ow3)), (TARGET, bytes(tg3)),
            (OWNER_ENT, make_player_ent(0, (1, 0, 2), task_flags=task_fl)),
            (TARGET_ENT, make_player_ent(1, (10, 2, -5))),
        ]
        _, _, cap3 = run(read, 0x007B34E8, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem3, capture=[(STATE, 0xE8), (OWNER + 0x8C, 8), (TARGET + 0x8C, 8)], fs_base=FS_BASE_70)
        miss_res, _, _ = run(read, 0x007AF174, 0, [], registers={"ecx": OWNER, "fpcw": 0x027F}, memory=mem3, fs_base=FS_BASE_70)
        cases.append({
            "mode": "begin_frame",
            "label": label,
            "inInit": init_fl, "slotPresent": slot_present, "taskFlags": task_fl,
            "outInit": struct.unpack_from("<i", cap3[STATE], 0x28)[0],
            "outChase": list(struct.unpack_from("<3f", cap3[STATE], 0xD0)),
            "outDest": list(struct.unpack_from("<3f", cap3[STATE], 0xAC)),
            "outOwnerFlags": struct.unpack_from("<II", cap3[OWNER + 0x8C], 0),
            "outTargetFlags": struct.unpack_from("<II", cap3[TARGET + 0x8C], 0),
            "actorMissing": miss_res != 0,
        })

    # 4. EvaluateEngagementRange (0x007B0754), SelectPriorityThreatTarget (0x007B086C), StepTetherAnchor (0x007B0FDC)
    for label, beh_m, has_pri, tether_r, max_ch, dist_tg, dist_ow, thr_t, stall_t, enemy_pos in [
        ("engage_within_tether_refresh", 0x80, 1, 15.0, 5.0, 100.0, 400.0, 2, 99, (12.0, 0.0, 0.0)),
        ("outside_tether_disengage", 0x00, 0, 5.0, 20.0, 100.0, 10.0, 0, 0, (4.0, 0.0, 0.0)),
    ]:
        st4 = make_state(beh_mask=beh_m, has_pri=has_pri, tether_r=tether_r, max_chase=max_ch, dist_target=dist_tg, dist_own=dist_ow, thr_t=thr_t, stall_t=stall_t, anchor=(10.0, 0.0, 0.0))
        ow4 = make_actor(ent_ptr=OWNER_ENT, client_idx=0, st_fl=2, threats=[(0x1002, 1, 144.0), (0x1003, 0, 200.0), (0x1004, 0, 300.0)])
        tg4 = make_actor(ent_ptr=TARGET_ENT, client_idx=1)
        mem4 = base_shared_mem() + [
            (STATE, bytes(st4)), (OWNER, bytes(ow4)), (TARGET, bytes(tg4)),
            (OWNER_ENT, make_player_ent(0, (0.0, 0.0, 0.0), aim=(0.0, 1.0, 0.0))),
            (TARGET_ENT, make_player_ent(1, (3.0, 0.0, 0.0), aim=(3.0, 2.0, 4.0))),
            (ENM0, make_player_ent(0x1002, enemy_pos, aim=enemy_pos, live96=1)),
            (0x00AAD720, struct.pack("<II", OWNER_ENT, ENM0) + bytes(657 * 4)),
            (0x00AAE168, struct.pack("<i", 1)),
            (0x00AAE164, struct.pack("<i", 1)),
            (0x00AAE160, struct.pack("<i", 0)),
            (0x00AAE16C, struct.pack("<i", 2)),
        ]
        eng_res, _, cap4a = run(read, 0x007B0754, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem4, capture=[(STATE, 0xE8)], fs_base=FS_BASE_70)
        sel_res, _, cap4b = run(read, 0x007B086C, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem4, capture=[(STATE, 0xE8), (OWNER, 0xA0)], fs_base=FS_BASE_70)
        _, _, cap4c = run(read, 0x007B0FDC, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem4, capture=[(STATE, 0xE8)], fs_base=FS_BASE_70)
        cases.append({
            "mode": "tether_and_select",
            "label": label,
            "behMask": beh_m, "hasPri": has_pri, "tether": tether_r, "maxChase": max_ch,
            "distTarget": dist_tg, "distOwner": dist_ow, "thrTick": thr_t, "stallTick": stall_t,
            "enemyPos": list(enemy_pos),
            "engResult": eng_res != 0,
            "engNavFlags": struct.unpack_from("<I", cap4a[STATE], 0x80)[0],
            "engThrTick": struct.unpack_from("<h", cap4a[STATE], 0x66)[0],
            "selResult": sel_res != 0,
            "selNavFlags": struct.unpack_from("<I", cap4b[STATE], 0x80)[0],
            "selActionId": struct.unpack_from("<i", cap4b[STATE], 0x24)[0],
            "selStallTick": struct.unpack_from("<h", cap4b[STATE], 0x68)[0],
            "selTargetEid": struct.unpack_from("<I", cap4b[OWNER], 0x7C)[0],
            "selAnchor": list(struct.unpack_from("<3f", cap4b[STATE], 0xDC)),
            "steppedAnchor": list(struct.unpack_from("<3f", cap4c[STATE], 0xDC)),
        })

    # 5. EvaluateSupportNeed (0x007B0A7C)
    for label, inc_tg, ow_st, ow_aux, tg_st, tg_aux, beh_m, has_mate, learned_15_16 in [
        ("owner_anti_tech", 1, 4, 2, 0, 0, 0, False, {16: 4}),
        ("owner_mate_item_override", 1, 4, 8, 0, 0, 0, True, {15: 4}),
        ("owner_resta_tech", 1, 4, 8, 0, 0, 0, False, {15: 4}),
        ("target_resta_tech", 1, 0, 0, 4, 0x800, 0, False, {15: 4}),
        ("both_danger_anti", 1, 4, 2, 4, 0x800, 0, False, {15: 4, 16: 4}),
    ]:
        st5 = make_state(beh_mask=beh_m)
        ow5 = make_actor(ent_ptr=OWNER_ENT, client_idx=0, st_fl=ow_st, aux_fl=ow_aux)
        tg5 = make_actor(ent_ptr=TARGET_ENT, client_idx=1, st_fl=tg_st, aux_fl=tg_aux)
        inv = [(0x11112222, 3, 0, 0)] if has_mate else None
        mem5 = base_shared_mem(inv_items=inv) + [
            (STATE, bytes(st5)), (OWNER, bytes(ow5)), (TARGET, bytes(tg5)),
            (OWNER_ENT, make_player_ent(0, (0, 0, 0), tp=80, max_tp=100, combat_flags=0x1E, learned_techs=learned_15_16)),
            (TARGET_ENT, make_player_ent(1, (2, 0, 3), aim=(2, 1, 3))),
        ]
        sup_res, _, cap5 = run(read, 0x007B0A7C, 0, [inc_tg], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem5, capture=[(STATE, 0xE8), (OWNER + 0x90, 4)], fs_base=FS_BASE_70)
        cases.append({
            "mode": "support_need",
            "label": label,
            "incTarget": inc_tg, "owState": ow_st, "owAux": ow_aux, "tgState": tg_st, "tgAux": tg_aux,
            "behMask": beh_m, "hasMate": has_mate,
            "result": sup_res != 0,
            "outPendingSupport": struct.unpack_from("<h", cap5[STATE], 0x92)[0],
            "outNavFlags": struct.unpack_from("<I", cap5[STATE], 0x80)[0],
            "outActionId": struct.unpack_from("<i", cap5[STATE], 0x24)[0],
            "outOwnerAux": struct.unpack_from("<I", cap5[OWNER + 0x90], 0)[0],
        })

    # 6. UpdateBehaviorStateMachine (0x007B00BC)
    for label, op_mode, combat_eng, ow_st, ow_aux, cnt_pct, nav_fl, seed_val in [
        ("mode13_forces_follow", 1, 1, 2, 0, 50, 0, 1),
        ("idle_detects_enemy_enters_combat", 3, 0, 2, 0, 50, 0, 1),
        ("combat_engaged_rolls_cooldown", 3, 1, 2, 0, 20, 0, 1),
        ("combat_engaged_nonzero_cooldown", 3, 1, 2, 0, 0, 0, 0x12345678),
    ]:
        st6 = make_state(combat_eng=combat_eng, cnt_pct=cnt_pct, nav_fl=nav_fl, tether_r=15.0, dist_target=200.0)
        ow6 = make_actor(ent_ptr=OWNER_ENT, client_idx=0, st_fl=ow_st, aux_fl=ow_aux)
        tg6 = make_actor(ent_ptr=TARGET_ENT, client_idx=1)
        mem6 = base_shared_mem(op_mode=op_mode, seed=seed_val) + [
            (STATE, bytes(st6)), (OWNER, bytes(ow6)), (TARGET, bytes(tg6)),
            (OWNER_ENT, make_player_ent(0, (0, 0, 0), aim=(1, 2, 3), combat_flags=0x1E)),
            (TARGET_ENT, make_player_ent(1, (5, 0, 5), aim=(5, 0, 5))),
        ]
        _, _, cap6 = run(read, 0x007B00BC, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem6, capture=[(STATE, 0xE8), (RAND_SEED, 4)], fs_base=FS_BASE_70)
        cases.append({
            "mode": "state_machine",
            "label": label,
            "opMode": op_mode, "inCombatEng": combat_eng, "owState": ow_st, "owAux": ow_aux, "cntPct": cnt_pct, "inNavFlags": nav_fl, "inSeed": seed_val,
            "outCombatEng": struct.unpack_from("<i", cap6[STATE], 0x1C)[0],
            "outNavMode": struct.unpack_from("<i", cap6[STATE], 0x7C)[0],
            "outNavFlags": struct.unpack_from("<I", cap6[STATE], 0x80)[0],
            "outCooldown": struct.unpack_from("<h", cap6[STATE], 0x8E)[0],
            "outAnchor": list(struct.unpack_from("<3f", cap6[STATE], 0xDC)),
            "outSeed": struct.unpack("<I", cap6[RAND_SEED])[0],
        })

    # 7. Combat execution: ExecuteSupportAction (0x007B2AE8), AdvanceComboAttack (0x007B2FD8),
    #    ExecuteCombatAttackOrTech (0x007B2E20), DispatchCurrentBehavior (0x007B2764), Tick (0x007AEFD4)
    for label, kind, arg, nav_mode, supp_k, ow_aux, combo, beh_m, tech_pct in [
        ("support_resta_spell", "support", 0, 8, 0, 0, 0, 0, 100),
        ("support_mate_item", "support", 0, 8, 0, 0x20, 0, 0, 0),
        ("combo_step0_43", "combo", 0, 2, 0, 0x10, 0, 0, 0),
        ("combo_step2_45_recovery", "combo", 0, 2, 0, 0x10, 2, 0, 0),
        ("combat_tech_foie_0", "combat", 0, 2, 0, 0, 0, 0x04, 100),
        ("dispatch_mode1_arrive", "dispatch", 0, 1, 0, 0, 0, 0, 0),
    ]:
        st7 = make_state(nav_mode=nav_mode, supp=supp_k, combo=combo, beh_mask=beh_m, tech_pct=tech_pct, nav_fl=0x200 if kind == "support" else 0, act_off=5.0, dest=(10.0, 0.0, 0.0))
        ow7 = make_actor(ent_ptr=OWNER_ENT, client_idx=0, aux_fl=ow_aux, targ_eid=0x1002, slot_fl=0x1002, col_idx=1)
        tg7 = make_actor(ent_ptr=TARGET_ENT, client_idx=1)
        has_inv = ow_aux == 0x20
        mem7 = base_shared_mem(seed=1, slots={0: OWNER_ENT, 1: TARGET_ENT}, inv_items=[(0x55556666, 3, 0, 0)] if has_inv else None) + [
            (STATE, bytes(st7)), (OWNER, bytes(ow7)), (TARGET, bytes(tg7)),
            (OWNER_ENT, make_player_ent(0, (0.0, 0.0, 0.0), hp=40, max_hp=100, tp=80, max_tp=100, combat_flags=0x1E, learned_techs={0: 4, 15: 4})),
            (TARGET_ENT, make_player_ent(1, (2.0, 0.0, 0.0))),
            (ENM0, make_player_ent(0x1002, (5.0, 0.0, 5.0), live96=1)),
            (0x00AAD720, struct.pack("<II", OWNER_ENT, ENM0) + bytes(657 * 4)),
            (0x00AAE168, struct.pack("<i", 1)),
            (0x00AAE164, struct.pack("<i", 1)),
            (0x00AAE160, struct.pack("<i", 0)),
            (0x00AAE16C, struct.pack("<i", 2)),
        ]
        if kind == "support":
            fn7, args7 = 0x007B2AE8, [supp_k]
        elif kind == "combo":
            fn7, args7 = 0x007B2FD8, []
        elif kind == "combat":
            fn7, args7 = 0x007B2E20, []
        else:
            fn7, args7 = 0x007B2764, []
        _, _, cap7 = run(read, fn7, 0, args7, registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem7, capture=[(STATE, 0xE8), (OWNER_ENT + 0x8D0, 8), (SUBCMD_BUF, 16), (SUBCMD_CNT, 4)], fs_base=FS_BASE_70)
        cnt7 = struct.unpack("<I", cap7[SUBCMD_CNT])[0]
        pkt_len = 8 if (kind == "combo" or (kind == "support" and ow_aux == 0x20)) else 12
        cases.append({
            "mode": "behavior_exec",
            "label": label,
            "kind": kind, "navMode": nav_mode, "suppKind": supp_k, "owAux": ow_aux, "inCombo": combo, "behMask": beh_m, "techPct": tech_pct,
            "sentCount": cnt7,
            "pktHex": cap7[SUBCMD_BUF][:pkt_len].hex() if cnt7 > 0 else "",
            "outActionId": struct.unpack_from("<i", cap7[STATE], 0x24)[0],
            "outCombo": struct.unpack_from("<h", cap7[STATE], 0x5E)[0],
            "outNavFlags": struct.unpack_from("<I", cap7[STATE], 0x80)[0],
            "outLockFlag": struct.unpack_from("<i", cap7[OWNER_ENT + 0x8D0], 0)[0],
            "outLockEid": struct.unpack_from("<H", cap7[OWNER_ENT + 0x8D0], 4)[0],
            "outLockCol": struct.unpack_from("<H", cap7[OWNER_ENT + 0x8D0], 6)[0],
        })

    # 8. Speech + Warp (0x0067E408, 0x007B4570, 0x007B2A30) + Full Tick (0x007AEFD4)
    st8 = make_state(act_id=1, act_t=400, nav_fl=4)
    ow8 = make_actor(ent_ptr=OWNER_ENT, client_idx=0)
    tg8 = make_actor(ent_ptr=TARGET_ENT, client_idx=1)
    MSG_ADDR = 0x500BF000
    msg_utf16 = "Hi\x00".encode("utf-16-le")
    mem8_speech = base_shared_mem(slots={0: OWNER_ENT, 1: TARGET_ENT}) + [
        (STATE, bytes(st8)), (OWNER, bytes(ow8)), (TARGET, bytes(tg8)),
        (OWNER_ENT, make_player_ent(0x0001, (0, 0, 0), map_id=0)),
        (TARGET_ENT, make_player_ent(0x0002, (5, 0, 0), map_id=0)),
        (MSG_ADDR, msg_utf16),
        (0x00AAD580 + 48 + 4, struct.pack("<I", MSG_ADDR)),
        (0x00AAD598 + 48 + 4, struct.pack("<I", 0x0001)),
    ]
    _, _, cap8s = run(read, 0x007B2A30, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem8_speech, capture=[(STATE, 0xE8), (BUBBLE_CNT, 4), (BUBBLE_LOG, 8)], fs_base=FS_BASE_70)

    # Tick (0x007AEFD4) end-to-end healthy follow frame
    st9 = make_state(act_id=0, init_flag=0, act_off=5.0, nav_fl=0, tether_r=15.0)
    ow9 = make_actor(ent_ptr=OWNER_ENT, client_idx=0)
    tg9 = make_actor(ent_ptr=TARGET_ENT, client_idx=1)
    probe9 = make_player_ent(0x0003, (0, 0, 0), col_ptr=PROBE_COL, col_cnt=1)
    struct.pack_into("<I", ow9, 0xA8, PROBE_ENT)
    mem9_tick = base_shared_mem(slots={0: OWNER_ENT, 1: TARGET_ENT}) + [
        (STATE, bytes(st9)), (OWNER, bytes(ow9)), (TARGET, bytes(tg9)),
        (PROBE_ENT, probe9), (PROBE_COL, make_col(0x0007, (0, 0, 0))),
        (OWNER_ENT, make_player_ent(0x0000, (0, 0, 0), aim=(0, 0, 0), hp=100, max_hp=100, tp=80, max_tp=100, combat_flags=0x1E, map_id=0)),
        (TARGET_ENT, make_player_ent(0x0001, (25.0, 0.0, 0.0), aim=(25.0, 0.0, 0.0), hp=100, max_hp=100, tp=80, max_tp=100, combat_flags=0x1E, map_id=0)),
        (0x00AAD720, struct.pack("<II", OWNER_ENT, TARGET_ENT) + bytes(657 * 4)),
        (0x00AAE168, struct.pack("<i", 2)), (0x00AAE164, struct.pack("<i", 0)),
        (0x00AAE160, struct.pack("<i", 0)), (0x00AAE16C, struct.pack("<i", 2)),
    ]
    _, _, cap9t = run(read, 0x007AEFD4, 0, [], registers={"ecx": STATE, "fpcw": 0x027F}, memory=mem9_tick, capture=[(STATE, 0xE8), (SUBCMD_CNT, 4), (SUBCMD_BUF, 16)], fs_base=FS_BASE_70)
    cases.append({
        "mode": "speech_and_tick",
        "label": "speech_and_full_tick",
        "speechBubbleCnt": struct.unpack("<I", cap8s[BUBBLE_CNT])[0],
        "speechOutActionId": struct.unpack_from("<i", cap8s[STATE], 0x24)[0],
        "speechOutNavFlags": struct.unpack_from("<I", cap8s[STATE], 0x80)[0],
        "tickOutInit": struct.unpack_from("<i", cap9t[STATE], 0x28)[0],
        "tickOutNavMode": struct.unpack_from("<i", cap9t[STATE], 0x7C)[0],
        "tickOutDest": list(struct.unpack_from("<3f", cap9t[STATE], 0xAC)),
        "tickSubcmdCnt": struct.unpack("<I", cap9t[SUBCMD_CNT])[0],
        "tickSubcmdHex": cap9t[SUBCMD_BUF][: min(16, cap9t[SUBCMD_BUF][1] * 4)].hex() if struct.unpack("<I", cap9t[SUBCMD_CNT])[0] > 0 else "",
    })

    write("007AEFD4.json", cases)


def partner_technique_vectors(read):
    """Batch 71: partner technique-level helpers (0x00699FD8, 0x006ACF64, 0x006AD1CC)."""
    FS_BASE = 0x40106000
    PCTX = 0x40115000
    PCTX_SIZE = 0x600

    def partner_state(mode, thresholds):
        buf = bytearray(PCTX_SIZE)
        struct.pack_into("<h", buf, 0x32C, mode)
        for index in range(20):
            buf[0x4A8 + index] = 0x77
        for index, threshold in enumerate(thresholds):
            buf[0x4BC + index] = threshold
        return buf

    technique_vectors = []
    cases = [
        (0x00699FD8, 3, 5, 0),
        (0x00699FD8, 3, 255, 1),
        (0x00699FD8, 3, 2, 1),
        (0x00699FD8, 7, 5, 1),
        (0x006ACF64, 0, 9, 2),
        (0x006AD1CC, 0, 255, 0),
        (0x006AD1CC, 0, 42, 0),
    ]
    for entry, mode, level, index in cases:
        ctx = partner_state(mode, [4, 9, 0])
        args = [index, level] if entry == 0x006ACF64 else ([level, index] if entry != 0x006AD1CC else [level])
        entry_size = {0x00699FD8: 86, 0x006ACF64: 17, 0x006AD1CC: 20}[entry]
        _, eax, captured = run(
            read, entry, entry_size, args,
            registers={"ecx": PCTX, "fpcw": 0x027F},
            memory=[(PCTX, bytes(ctx)), (0x40106000, bytes(8))],
            capture=[(PCTX, PCTX_SIZE)],
            fs_base=FS_BASE,
        )
        out = bytes(captured[PCTX])
        store_hex = out[0x4A8:0x4B0].hex() if entry == 0x00699FD8 else out[0x48:0x80].hex()
        technique_vectors.append({
            "entry": entry,
            "mode": mode,
            "level": level,
            "index": index,
            "storeHex": store_hex,
            "thresholdHex": out[0x4BC:0x4BC + 3].hex(),
            "modeHex": out[0x32C:0x32E].hex(),
        })
    write("00699FD8.json", technique_vectors)

    # Batch 73: partner-AI initializer 0x007AEA10. operator new and the game allocator
    # bump-allocate deterministically; 0x007B4B48 and 0x007B9A88 are patched (their side
    # effects are outside this fixture); the 0x007AE924 applier runs REAL.
    CTRL = 0x40118000
    CHILD_BASE = 0x40119040
    HEAP_BASE = 0x4011A000
    ENTITY_A = 0x4011B000
    ENTITY_B = 0x4011C000
    bump73 = (b"\xA1" + struct.pack("<I", 0x40119000)
              + b"\x8B\x4C\x24\x04\x83\xC1\x0F\x83\xE1\xF0\x01\xC1"
              + b"\x89\x0D" + struct.pack("<I", 0x40119000) + b"\xC3")

    def ai_entity(base, entity_id):
        buf = bytearray(0x600)
        struct.pack_into("<H", buf, 0x1C, entity_id)
        struct.pack_into("<h", buf, 0x32C, 3)
        for i in range(20):
            buf[0x4A8 + i] = 0x77
        for i, threshold in enumerate((4, 9, 0)):
            buf[0x4BC + i] = threshold
        return (base, bytes(buf))

    mem73 = [
        (0x40119000, struct.pack("<I", HEAP_BASE)),
        (0x40119010, bump73),
        (HEAP_BASE, bytes(0x800)),
        (0x008581C5, b"\xE9" + struct.pack("<i", 0x40119010 - (0x008581C5 + 5))),
        (0x005CABA4, b"\xE9" + struct.pack("<i", 0x40119010 - (0x005CABA4 + 5))),
        (0x007B4B48, b"\xC2\x04\x00"),
        (0x007B9A88, b"\xC2\x08\x00"),
        (0x00ACA350, struct.pack("<I", 0)),
        (0x00AAD720, struct.pack("<8I", ENTITY_A, ENTITY_B, 0, 0, 0, 0, 0, 0)),
        (0x00AAE16C, struct.pack("<i", 2)),
        (0x00A02EA0, read(0x00A02EA0, 40)),
        ai_entity(ENTITY_A, 0x1010),
        ai_entity(ENTITY_B, 0x1011),
        (CTRL, bytes(0x140)),
        (0x40106000, bytes(8)),
    ]
    capture73 = [(CTRL, 0x140), (HEAP_BASE, 0x800), (ENTITY_A + 0x4A8, 8), (ENTITY_B + 0x4A8, 8)]

    ai_vectors = []
    for ids in ((0x1010, 0x1011), (0x2005, 0x2006)):
        _, _, cap73 = run(
            read, 0x007AEA10, 0, [ids[0], ids[1], 0, 0],
            registers={"ecx": CTRL, "fpcw": 0x027F},
            memory=mem73,
            capture=capture73,
            fs_base=FS_BASE,
        )
        ai_vectors.append({
            "idA": ids[0],
            "idB": ids[1],
            "ctrlHex": bytes(cap73[CTRL]).hex(),
            "childHex": [bytes(cap73[HEAP_BASE])[0:0x108].hex(), bytes(cap73[HEAP_BASE])[0x1C0:0x1C0 + 0x108].hex()],
            "entityAStore": bytes(cap73[ENTITY_A + 0x4A8]).hex(),
            "entityBStore": bytes(cap73[ENTITY_B + 0x4A8]).hex(),
        })
    write("007AEA10.json", ai_vectors)

    # Batch 72: the technique-kind applier 0x007AE924.
    APPLIER = 0x40116000
    PARTNER = 0x40117000
    applier_capture = [(PCTX, 0x600), (APPLIER, 0x80)]

    def applier_state(flags, level_a, level_b):
        buf = bytearray(0x80)
        struct.pack_into("<I", buf, 0x78, PARTNER)
        struct.pack_into("<i", buf, 0x34, flags)
        buf[0x50] = level_a
        buf[0x51] = level_b
        return buf

    applier_vectors = []
    applier_cases = [
        (4, 5, 2),
        (8, 5, 2),
        (0x10, 5, 2),
        (0, 3, 7),
        (0x1C, 1, 1),
    ]
    for flags, level_a, level_b in applier_cases:
        ctx = partner_state(3, [4, 9, 0])
        applier = applier_state(flags, level_a, level_b)
        links = [(APPLIER, bytes(applier)), (PARTNER, struct.pack("<I", PCTX)), (PARTNER + 0x94, struct.pack("<I", PCTX)), (PCTX + 0x4BC, bytes([4, 9, 0]))]
        _, ret, captured = run(
            read, 0x007AE924, 0, [],
            registers={"ecx": APPLIER, "fpcw": 0x027F},
            memory=[(PCTX, bytes(ctx)), (0x40106000, bytes(8))] + links,
            capture=applier_capture,
            fs_base=FS_BASE,
        )
        out = bytes(captured[PCTX])
        applier_vectors.append({
            "flags": flags,
            "levelA": level_a,
            "levelB": level_b,
            "ret": ret,
            "storeHex": out[0x4A8:0x4B0].hex(),
            "pairHex": out[1212:1221].hex(),
            "tailHex": out[1227:1229].hex(),
        })
    write("007AE924.json", applier_vectors)




def partner_ai_member_vectors(read):
    """Batch 74: parameterized partner-AI controller 0x007AE360."""
    FS_BASE = 0x40106000
    CTRL = 0x40118000
    HEAP_BASE = 0x4011A000
    ENTITY_A = 0x4011B000
    ENTITY_B = 0x4011C000
    bump74 = (b"\xA1" + struct.pack("<I", 0x40119000)
              + b"\x8B\x4C\x24\x04\x83\xC1\x0F\x83\xE1\xF0\x01\xC1"
              + b"\x89\x0D" + struct.pack("<I", 0x40119000) + b"\xC3")

    def ai_entity(base, entity_id):
        buf = bytearray(0x600)
        struct.pack_into("<H", buf, 0x1C, entity_id)
        struct.pack_into("<h", buf, 0x32C, 3)
        for i in range(20):
            buf[0x4A8 + i] = 0x77
        for i, threshold in enumerate((4, 9, 0)):
            buf[0x4BC + i] = threshold
        return (base, bytes(buf))

    mem74 = [
        (0x40119000, struct.pack("<I", HEAP_BASE)),
        (0x40119010, bump74),
        (HEAP_BASE, bytes(0x800)),
        (0x008581C5, b"\xE9" + struct.pack("<i", 0x40119010 - (0x008581C5 + 5))),
        (0x005CABA4, b"\xE9" + struct.pack("<i", 0x40119010 - (0x005CABA4 + 5))),
        (0x007B4B48, b"\xC2\x04\x00"),
        (0x007B9A88, b"\xC2\x08\x00"),
        (0x00ACA350, struct.pack("<I", 0)),
        (0x00AAD720, struct.pack("<8I", ENTITY_A, ENTITY_B, 0, 0, 0, 0, 0, 0)),
        (0x00AAE16C, struct.pack("<i", 2)),
        (0x00A02EA0, read(0x00A02EA0, 200)),
        ai_entity(ENTITY_A, 0x1010),
        ai_entity(ENTITY_B, 0x1011),
        (CTRL, bytes(0x140)),
        (0x40106000, bytes(8)),
    ]
    capture74 = [(CTRL, 0x140), (HEAP_BASE, 0x800), (ENTITY_A + 0x4A8, 8), (ENTITY_B + 0x4A8, 8)]

    vectors = []
    for ids, selector, post in (((0x1010, 0x1011), 0, 0x1234), ((0x2005, 0x2006), 2, 0)):
        _, _, cap = run(
            read, 0x007AE360, 0, [ids[0], ids[1], selector, post, 0],
            registers={"ecx": CTRL, "fpcw": 0x027F},
            memory=mem74,
            capture=capture74,
            fs_base=FS_BASE,
        )
        vectors.append({
            "idA": ids[0],
            "idB": ids[1],
            "selector": selector,
            "post": post,
            "ctrlHex": bytes(cap[CTRL]).hex(),
            "childHex": [bytes(cap[HEAP_BASE])[0:0x108].hex(), bytes(cap[HEAP_BASE])[0x1C0:0x1C0 + 0x108].hex()],
            "entityAStore": bytes(cap[ENTITY_A + 0x4A8]).hex(),
            "entityBStore": bytes(cap[ENTITY_B + 0x4A8]).hex(),
        })
    write("007AE360.json", vectors)




def slot_request_vectors(read):
    """Batch 75: slot-request builders 0x007B3714 and 0x007B3D2C."""
    FS_BASE = 0x40106000
    def entity_page():
        buf = bytearray(0x800)
        struct.pack_into("<i", buf, 0x38, 1000)
        struct.pack_into("<i", buf, 0x3C, 2000)
        struct.pack_into("<i", buf, 0x40, 3000)
        return bytes(buf)

    def entity_page_patched():
        buf = bytearray(entity_page())
        struct.pack_into("<I", buf, 0, VTBL)
        struct.pack_into("<h", buf, 0x32C, 3)
        return bytes(buf)
    ESP = STACK - 0x40
    SLOT_A = 0x4010E000
    CAPT = 0x40110000
    POS = 0x40111000

    stub_all_free = b"\x31\xC0\xC3"
    stub_all_busy = b"\xB8\x01\x00\x00\x00\xC3"
    stub_slot1_free = (b"\x31\xC0\x83\x7C\x24\x04\x01\x74\x05\xB8\x01\x00\x00\x00\xC3")
    RET_CELL = 0x40112000
    stub_submit = (b"\xB8\x5A\x00\x00\x00\xA3" + struct.pack("<I", RET_CELL) + b"\xC3")
    stub_getslot = (b"\x81\x7C\x24\x04\xEF\xBE\x00\x00\x75\x03\x31\xC0\xC3\xB8"
                    + struct.pack("<I", SLOT_A) + b"\xC3")
    stub_facing = (b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", CAPT)
                   + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", CAPT + 4)
                   + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", CAPT + 8)
                   + b"\x31\xC0\xC3")

    def slot_page(base, word750, f38, f40):
        buf = bytearray(0x800)
        struct.pack_into("<H", buf, 0x750, word750)
        struct.pack_into("<f", buf, 0x38, f38)
        struct.pack_into("<f", buf, 0x40, f40)
        return (base, bytes(buf))

    pos = bytearray(16)
    struct.pack_into("<f", pos, 0, 112.0)
    struct.pack_into("<f", pos, 8, 188.0)

    vectors = []
    for busy, ident, param, stub, free_mask in (
        (0x5A5A5A5A, 0x1111, 0x2222, stub_all_busy, 0),
        (0, 0x3333, 0x4444, stub_all_free, 0xF),
        (0, 0x5555, 0x6666, stub_slot1_free, 0x2),
        (0, 0x7777, 0x8888, stub_all_busy, 0),
    ):
        _, eax, cap = run(
            read, 0x007B3714, 0, [ident, param],
            # free_mask bit i set = the machine stub reports slot i as free (0x68D5A8 returns 0)
            registers={"fpcw": 0x027F},
            memory=[
                (0x00AAB1CC, struct.pack("<I", busy)),
                (0x0068D5A8, stub),
                (0x008003E0, stub_submit),
                (RET_CELL, bytes(4)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(ESP - 0xC, 12), (RET_CELL, 4)],
            fs_base=FS_BASE,
        )
        vectors.append({
            "busy": busy,
            "id": ident,
            "param": param,
            "freeMask": free_mask,
            "eax": struct.unpack("<I", cap[RET_CELL])[0],
            "recordHex": bytes(cap[ESP - 0xC]).hex(),
        })
    write("007B3714.json", vectors)

    facing_vectors = []
    for ident, target_id, slot_page_tuple in (
        (5, 7, slot_page(SLOT_A, 0x1234, 100.0, 200.0)),
        (5, 7, slot_page(SLOT_A, 0xFFFF, 100.0, 200.0)),
        (5, 0xBEEF, slot_page(SLOT_A, 0x1234, 100.0, 200.0)),
        (0, 7, slot_page(SLOT_A, 0x1234, 100.0, 200.0)),
    ):
        _, _, cap = run(
            read, 0x007B3D2C, 0, [ident, POS, 0x5151],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A9C4F4, struct.pack("<I", target_id)),
                (0x0068D5A8, stub_getslot),
                (0x0069B184, stub_facing),
                (FS_BASE, bytes(8)),
                slot_page_tuple,
                (POS, bytes(pos)),
                (CAPT, bytes(12)),
            ],
            capture=[(CAPT, 12)],
            fs_base=FS_BASE,
        )
        facing_vectors.append({
            "id": ident,
            "targetId": target_id,
            "sentinel": slot_page_tuple[1][0x750:0x752] == b"\xff\xff",
            "angleHex": bytes(cap[CAPT]).hex(),
        })
    write("007B3D2C.json", facing_vectors)

    MARK = 0x40113000
    stub_release = b"\x89\x0D" + struct.pack("<I", MARK) + b"\x31\xC0\xC3"
    stub_busy1 = (b"\x31\xC0\x83\x7C\x24\x04\x01\x74\x05\xB8" + struct.pack("<I", SLOT_A) + b"\xC3")

    CAPT2 = 0x40114000
    CAPT3 = 0x40115000
    EAX_CELL = 0x40116000
    BLOCK = 0x40117000

    stub_6986ac = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", CAPT2)
                   + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", CAPT2 + 4)
                   + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", CAPT2 + 8)
                   + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", CAPT2 + 12)
                   + b"\x8B\x44\x24\x14\xA3" + struct.pack("<I", CAPT2 + 16)
                   + b"\x31\xC0\xC3")
    stub_688ee4 = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", CAPT3)
                   + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", CAPT3 + 4)
                   + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", CAPT3 + 8)
                   + b"\xB8\x77\x00\x00\x00\xA3" + struct.pack("<I", EAX_CELL)
                   + b"\xC3")
    block = bytearray(12)
    struct.pack_into("<3i", block, 0, 0x111, 0x222, 0x333)

    use_vectors = []
    for ident, param, arg, busy, stub, free_mask in (
        (0x0AAA, 0x0BBB, 0x444, 0x5C5C5C5C, stub_all_busy, 0),
        (0x0CCC, 0x0DDD, 0x444, 0, stub_all_free, 0xF),
        (0x0EEE, 0x0FFF, 0x444, 0, stub_slot1_free, 0x2),
        (0x1234, 0x5678, 0x444, 0, stub_all_busy, 0),
    ):
        _, _, cap = run(
            read, 0x007B37F0, 0, [ident, param, BLOCK, arg],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00AAB1CC, struct.pack("<I", busy)),
                (0x0068D5A8, stub),
                (0x006986AC, stub_6986ac),
                (0x00688EE4, stub_688ee4),
                (0x008003E0, stub_submit),
                (RET_CELL, bytes(4)),
                (CAPT2, bytes(20)),
                (CAPT3, bytes(12)),
                (EAX_CELL, bytes(4)),
                (BLOCK, bytes(block)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(ESP - 0x14, 12), (CAPT2, 20), (CAPT3, 12), (EAX_CELL, 4)],
            fs_base=FS_BASE,
        )
        use_vectors.append({
            "id": ident,
            "param": param,
            "arg": arg,
            "busy": busy,
            "freeMask": free_mask,
            "eax": struct.unpack("<I", cap[EAX_CELL])[0],
            "recordHex": bytes(cap[ESP - 0x14]).hex(),
            "prepHex": bytes(cap[CAPT2]).hex(),
            "notifyHex": bytes(cap[CAPT3]).hex(),
        })
    write("007B37F0.json", use_vectors)

    stub_busy1_obj = (b"\x31\xC0\x83\x7C\x24\x04\x01\x74\x05\xB8" + struct.pack("<I", SLOT_A) + b"\xC3")

    prepared_vectors = []
    for ident, param, arg, stub, busy_mask in (
        (0x0F00, 0x0F11, 0x0F22, stub_all_free, 0),
        (0x0F33, 0x0F44, 0x0F55, stub_busy1_obj, 0x2),
        (0x0F66, 0x0F77, 0x0F88, stub_all_busy, 0xF),
    ):
        _, _, cap = run(
            read, 0x007B38FC, 0, [ident, param, arg, BLOCK, 0x0F99],
            registers={"fpcw": 0x027F},
            memory=[
                (0x0068D5A8, stub),
                (0x00690534, stub_release),
                (0x006986AC, stub_6986ac),
                (0x008003E0, stub_submit),
                (RET_CELL, bytes(4)),
                (MARK, bytes(4)),
                (CAPT2, bytes(20)),
                (BLOCK, bytes(block)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(ESP - 0x18, 12), (MARK, 4), (RET_CELL, 4), (CAPT2, 20)],
            fs_base=FS_BASE,
        )
        prepared_vectors.append({
            "id": ident,
            "param": param,
            "arg": arg,
            "busyMask": busy_mask,
            "eax": struct.unpack("<I", cap[RET_CELL])[0],
            "recordHex": bytes(cap[ESP - 0x18]).hex(),
            "releaseHex": bytes(cap[MARK]).hex(),
            "prepHex": bytes(cap[CAPT2]).hex(),
        })
    write("007B38FC.json", prepared_vectors)

    MARK1 = 0x40118000
    MARK2 = 0x40118100
    MARK3 = 0x40118200
    VTBL = 0x40118300
    SLOT_B = 0x40119000
    WINDOW = 0x00AAD650
    FLAG = 0x00A03CC0

    stub_6905d4 = b"\x89\x0D" + struct.pack("<I", MARK1) + b"\xC3"
    stub_slot5_obj = (b"\x31\xC0\x81\x7C\x24\x04\x05\x00\x00\x00\x75\x05\xB8" + struct.pack("<I", SLOT_A) + b"\xC3")
    STUB_PAGE = 0x4011A000
    stub_vtbl0 = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK3)
                  + b"\x89\x0D" + struct.pack("<I", MARK2) + b"\x31\xC0\xC2\x04\x00")
    vtable_ptr = struct.pack("<I", STUB_PAGE)
    stub_scan_ab = (b"\x31\xC0\x83\x7C\x24\x04\x01\x74\x0D\x83\x7C\x24\x04\x00\x75\x05"
                    b"\xB8" + struct.pack("<I", SLOT_A) + b"\xC3"
                    b"\xB8" + struct.pack("<I", SLOT_B) + b"\xC3")

    def slot_page_ex(base, mode, vtable):
        buf = bytearray(0x800)
        struct.pack_into("<I", buf, 0, vtable)
        struct.pack_into("<h", buf, 0x32C, mode)
        return (base, bytes(buf))

    close_vectors = []
    for ident, stub, find_free in (
        (5, stub_slot5_obj, False),
        (5, stub_all_free, True),
    ):
        _, _, cap = run(
            read, 0x007B3984, 0, [ident],
            registers={"fpcw": 0x027F},
            memory=[
                (0x0068D5A8, stub),
                (0x006905D4, stub_6905d4),
                (0x008003E0, stub_submit),
                (VTBL, vtable_ptr),
                (STUB_PAGE, stub_vtbl0),
                slot_page_ex(SLOT_A, 3, VTBL),
                (RET_CELL, bytes(4)),
                (WINDOW, bytes(8)),
                (FLAG, bytes(2)),
                (MARK1, bytes(4)),
                (MARK2, bytes(4)),
                (MARK3, bytes(4)),
                (0x00AAD000, bytes(0x100)),
                (0x00A03C00, bytes(0x100)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(WINDOW, 8), (FLAG, 2), (MARK1, 4), (MARK2, 4), (MARK3, 4)],
            fs_base=FS_BASE,
        )
        close_vectors.append({
            "id": ident,
            "slotAbsent": find_free,
            "windowHex": bytes(cap[WINDOW]).hex(),
            "flagHex": bytes(cap[FLAG]).hex(),
            "resetHex": bytes(cap[MARK1]).hex(),
            "closeSlotHex": bytes(cap[MARK2]).hex(),
            "closeArgHex": bytes(cap[MARK3]).hex(),
        })
    write("007B3984.json", close_vectors)

    close_all_vectors = []
    for stub, free_mask in ((stub_scan_ab, 0xC), (stub_all_free, 0xF)):
        _, _, cap = run(
            read, 0x007B39C8, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x0068D5A8, stub),
                (VTBL, vtable_ptr),
                (STUB_PAGE, stub_vtbl0),
                slot_page_ex(SLOT_A, 3, VTBL),
                slot_page_ex(SLOT_B, 0, VTBL),
                (WINDOW, bytes(8)),
                (FLAG, bytes(2)),
                (MARK2, bytes(4)),
                (MARK3, bytes(4)),
                (0x00AAD000, bytes(0x100)),
                (0x00A03C00, bytes(0x100)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(WINDOW, 8), (FLAG, 2), (MARK2, 4), (MARK3, 4)],
            fs_base=FS_BASE,
        )
        close_all_vectors.append({
            "freeMask": free_mask,
            "windowHex": bytes(cap[WINDOW]).hex(),
            "flagHex": bytes(cap[FLAG]).hex(),
            "closeSlotHex": bytes(cap[MARK2]).hex(),
            "closeArgHex": bytes(cap[MARK3]).hex(),
        })
    write("007B39C8.json", close_all_vectors)

    CTX = 0x4011C000

    wrapper_vectors = []
    for ident, arg, init_word, ctx_present in (
        (0x2222, 0x3333, 0x0000, True),
        (0x4444, 0x5555, 0x0004, True),
        (0x6666, 0x7777, 0xFFFB, True),
        (0x8888, 0x9999, 0x0000, False),
    ):
        ctx = bytearray(0x100)
        struct.pack_into("<H", ctx, 8, init_word)
        mem_list = [
            (0x00A954CC, struct.pack("<I", ident)),
            (0x00A954D0, struct.pack("<I", arg)),
            (0x00A95AA8, struct.pack("<I", CTX if ctx_present else 0)),
            (0x0068D5A8, stub_all_free),
            (0x00690534, stub_release),
            (0x008003E0, stub_submit),
            (RET_CELL, bytes(4)),
            (MARK, bytes(4)),
            (CTX, bytes(ctx)),
            (FS_BASE, bytes(8)),
        ]
        captures = [(RET_CELL, 4), (MARK, 4), (CTX + 8, 2), (ESP - 0x24, 12)]
        _, _, cap = run(
            read, 0x006B2768, 0, [],
            registers={"fpcw": 0x027F},
            memory=mem_list,
            capture=captures,
            fs_base=FS_BASE,
        )
        wrapper_vectors.append({
            "id": ident,
            "arg": arg,
            "ctxPresent": ctx_present,
            "initWord": init_word,
            "eax": struct.unpack("<I", cap[RET_CELL])[0],
            "recordHex": bytes(cap[ESP - 0x24]).hex(),
            "releaseHex": bytes(cap[MARK]).hex(),
            "finalWordHex": bytes(cap[CTX + 8]).hex(),
        })
    write("006B2768.json", wrapper_vectors)

    stub_6986ac_use = stub_6986ac

    table_vectors = []
    TABLE = 0x4011D000
    table_data = bytearray(40)
    struct.pack_into("<6i", table_data, 0, 10, 20, 30, 90, 0x0AAA, 0x0BBB)
    struct.pack_into("<4i", table_data, 24, 40, 50, 60, 45)
    for index, busy, init_word, ctx_present in (
        (0, 0x5A5A5A5A, 0, True),
        (4, 0, 0xFFFB, True),
        (2, 0, 0, False),
    ):
        ctx = bytearray(0x100)
        struct.pack_into("<H", ctx, 8, init_word)
        _, _, cap = run(
            read, 0x006B2B90, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, bytes(table_data)),
                (0x00A95AA8, struct.pack("<I", CTX if ctx_present else 0)),
                (0x00AAB1CC, struct.pack("<I", busy)),
                (0x0068D5A8, stub_all_free),
                (0x006986AC, stub_6986ac_use),
                (0x00688EE4, stub_688ee4),
                (0x008003E0, stub_submit),
                (RET_CELL, bytes(4)),
                (CAPT2, bytes(20)),
                (CAPT3, bytes(12)),
                (CTX, bytes(ctx)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(ESP - 0x54, 12), (CAPT2, 20), (CAPT3, 12), (EAX_CELL, 4), (CTX + 8, 2)],
            fs_base=FS_BASE,
        )
        table_vectors.append({
            "index": index,
            "busy": busy,
            "ctxPresent": ctx_present,
            "initWord": init_word,
            "eax": struct.unpack("<I", cap[EAX_CELL])[0],
            "recordHex": bytes(cap[ESP - 0x54]).hex(),
            "prepHex": bytes(cap[CAPT2]).hex(),
            "notifyHex": bytes(cap[CAPT3]).hex(),
            "finalWordHex": bytes(cap[CTX + 8]).hex(),
        })
    write("006B2B90.json", table_vectors)

    stub_release = b"\x89\x0D" + struct.pack("<I", MARK) + b"\xC3"

    def wrapper_table():
        t = bytearray(56)
        vals = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
        for i, val in enumerate(vals):
            struct.pack_into("<i", t, i * 4, val)
        return bytes(t)

    table_bytes = wrapper_table()

    table_wrapper_vectors = []
    for entry, index, init_word, ctx_present in (
        (0x006B27B4, 0, 0, True),
        (0x006B27B4, 7, 0xFFFB, True),
        (0x006B27B4, 0, 0, False),
        (0x006B2C38, 0, 0, True),
        (0x006B2C38, 7, 0xFFFB, True),
        (0x006B2C38, 0, 0, False),
    ):
        ctx = bytearray(0x100)
        struct.pack_into("<H", ctx, 8, init_word)
        _, _, cap = run(
            read, entry, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, table_bytes),
                (0x00A95AA8, struct.pack("<I", CTX if ctx_present else 0)),
                (0x0068D5A8, stub_all_free),
                (0x00690534, stub_release),
                (0x006905D4, stub_6905d4),
                (VTBL, vtable_ptr),
                (STUB_PAGE, stub_vtbl0),
                slot_page_ex(SLOT_A, 3, VTBL),
                (0x006986AC, stub_6986ac),
                (0x00688EE4, stub_688ee4),
                (0x008003E0, stub_submit),
                (RET_CELL, bytes(4)),
                (MARK, bytes(4)),
                (MARK1, bytes(4)),
                (MARK2, bytes(4)),
                (MARK3, bytes(4)),
                (CAPT2, bytes(20)),
                (CAPT3, bytes(12)),
                (EAX_CELL, bytes(4)),
                (CTX, bytes(ctx)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(RET_CELL, 4), (MARK, 4), (MARK1, 4), (MARK2, 4), (MARK3, 4), (CAPT2, 20), (CAPT3, 12), (EAX_CELL, 4), (CTX + 8, 2), (ESP - 0x60, 12), (ESP - 0x5C, 12)],
            fs_base=FS_BASE,
        )
        record_hex = bytes(cap[ESP - 0x60 if entry == 0x006B27B4 else ESP - 0x5C]).hex()
        table_wrapper_vectors.append({
            "entry": entry,
            "index": index,
            "recordHex": record_hex,
            "ctxPresent": ctx_present,
            "initWord": init_word,
            "eaxCell": struct.unpack("<I", cap[EAX_CELL])[0],
            "retCellHex": bytes(cap[RET_CELL]).hex(),
            "releaseHex": bytes(cap[MARK]).hex(),
            "resetHex": bytes(cap[MARK1]).hex(),
            "closeSlotHex": bytes(cap[MARK2]).hex(),
            "closeArgHex": bytes(cap[MARK3]).hex(),
            "prepHex": bytes(cap[CAPT2]).hex(),
            "notifyHex": bytes(cap[CAPT3]).hex(),
            "finalWordHex": bytes(cap[CTX + 8]).hex(),
        })
    write("006B27B4_006B2C38.json", table_wrapper_vectors)

    SLOT_PAGE = SLOT_A

    def state_table():
        t = bytearray(16)
        struct.pack_into("<4i", t, 0, 10, -1, 20, 0x0005)
        return bytes(t)

    state_vectors = []
    table_bytes = state_table()
    for stub, slot_flags, submit_expected in (
        (stub_slot5_obj, 0x00100000, 90),
        (stub_slot5_obj, 0, 90),
        (stub_all_free, 0, 0),
    ):
        page = bytearray(0x800)
        struct.pack_into("<I", page, 0x30, slot_flags)
        _, _, cap = run(
            read, 0x006B2DB8, 0, [0],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, table_bytes),
                (0x0068D5A8, stub),
                (0x008003E0, stub_submit),
                (SLOT_PAGE, bytes(page)),
                (RET_CELL, bytes(4)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(ESP - 0x1C, 16), (RET_CELL, 4)],
            fs_base=FS_BASE,
        )
        state_vectors.append({
            "slotFound": stub is not stub_all_free,
            "slotFlags": slot_flags,
            "eax": struct.unpack("<I", cap[RET_CELL])[0],
            "recordHex": bytes(cap[ESP - 0x1C]).hex(),
        })
    write("006B2DB8.json", state_vectors)

    OBJ = 0x4011E000
    MARK4 = 0x40119000
    MARK5 = 0x40119600
    stub_50a984 = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                   + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                   + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 8)
                   + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", MARK4 + 12)
                   + b"\xB8" + struct.pack("<I", OBJ) + b"\xC3")
    stub_50a984_null = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                        + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                        + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 8)
                        + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", MARK4 + 12)
                        + b"\x31\xC0\xC3")
    stub_508efc = (b"\xA3" + struct.pack("<I", MARK5)
                   + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK5 + 4)
                   + b"\x31\xC0\xC2\x04\x00")

    destroy_vectors = []
    table_bytes = bytearray(16)
    struct.pack_into("<4i", table_bytes, 0, 7, 8, 9, 0)
    for angle, arg, create_stub in (
        (16384.5, 0x0BBB, stub_50a984),
        (1281.0, 0x0BBB, stub_50a984_null),
        (32768.25, 0x1234, stub_50a984),
    ):
        _, _, cap = run(
            read, 0x006B2E34, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", 1)),
                (0x00A954B0, struct.pack("<I", TABLE)),
                (0x00A954D4, struct.pack("<f", angle)),
                (0x00A954D0, struct.pack("<I", arg)),
                (0x0050A984, create_stub),
                (0x00508EFC, stub_508efc),
                (TABLE, bytes(table_bytes)),
                (OBJ, bytes(4)),
                (MARK4, bytes(16)),
                (MARK5, bytes(8)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(ESP - 0x24, 12), (ESP - 8, 4), (MARK4, 16), (MARK5, 8)],
            fs_base=FS_BASE,
        )
        destroy_vectors.append({
            "angle": angle,
            "arg": arg,
            "created": create_stub is stub_50a984,
            "blockHex": bytes(cap[ESP - 0x24]).hex(),
            "truncated": struct.unpack("<i", cap[ESP - 8])[0],
            "createHex": bytes(cap[MARK4]).hex(),
            "destroyHex": bytes(cap[MARK5]).hex(),
        })
    write("006B2E34.json", destroy_vectors)

    stub_50a984_m = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                     + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                     + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 8)
                     + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", MARK4 + 12)
                     + b"\xB8" + struct.pack("<I", OBJ) + b"\xC3")
    stub_50a984_m_null = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                          + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                          + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 8)
                          + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", MARK4 + 12)
                          + b"\x31\xC0\xC3")
    TABLE2 = 0x4011E000
    table2 = bytearray(32)
    struct.pack_into("<8i", table2, 0, 7, 8, 9, 0x8000, 0x1234, 5, 0x8001, 0x4321)

    create_vectors = []
    for entry, create_stub, call_destroy in (
        (0x006B2EA8, stub_50a984_m, False),
        (0x006B2EA8, stub_50a984_m_null, False),
        (0x006B2EE8, stub_50a984_m, True),
        (0x006B2EE8, stub_50a984_m_null, True),
    ):
        _, _, cap = run(
            read, entry, 0, [3],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE2)),
                (TABLE2, bytes(table2)),
                (0x0050A984, create_stub),
                (0x00508EFC, stub_508efc),
                (SLOT_A, entity_page_patched()),
                (OBJ, bytes(4)),
                (MARK4, bytes(16)),
                (MARK5, bytes(8)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(CAPT2, 20), (CAPT3, 12), (EAX_CELL, 4), (MARK4, 16), (MARK5, 8)],
            fs_base=FS_BASE,
        )
        create_vectors.append({
            "entry": entry,
            "created": create_stub is stub_50a984_m,
            "eaxCell": struct.unpack("<I", cap[EAX_CELL])[0],
            "createHex": bytes(cap[MARK4]).hex(),
            "destroyHex": bytes(cap[MARK5]).hex(),
        })
    write("006B2EA8_006B2EE8.json", create_vectors)

    stub_7b4d18 = (b"\x31\xC0\x81\x7C\x24\x04\x07\x00\x00\x00\x75\x05\xB8" + struct.pack("<I", SLOT_A) + b"\xC3")

    entity_table = bytearray(16)
    struct.pack_into("<4i", entity_table, 0, 0x0005, 0x1234, 0x0007, 100)

    stub_50a984_block = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                         + b"\x8B\x08\x89\x0D" + struct.pack("<I", MARK4 + 16)
                         + b"\x8B\x48\x04\x89\x0D" + struct.pack("<I", MARK4 + 20)
                         + b"\x8B\x48\x08\x89\x0D" + struct.pack("<I", MARK4 + 24)
                         + b"\xB8" + struct.pack("<I", OBJ) + b"\xC3")

    entity_vectors = []
    for find_ok in (True, False):
        _, _, cap = run(
            read, 0x006B2F38, 0, [0],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, bytes(entity_table)),
                (0x007B4D18, stub_7b4d18 if find_ok else stub_all_free),
                (0x0050A984, stub_50a984_block),
                (SLOT_A, entity_page_patched()),
                (MARK4, bytes(28)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(MARK4, 28)],
            fs_base=FS_BASE,
        )
        entity_vectors.append({
            "entityFound": find_ok,
            "createHex": bytes(cap[MARK4]).hex(),
        })
    write("006B2F38.json", entity_vectors)

    stub_50a984_d = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                     + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                     + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 8)
                     + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", MARK4 + 12)
                     + b"\xB8" + struct.pack("<I", OBJ) + b"\xC3")
    stub_50a984_d_null = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                          + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                          + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 8)
                          + b"\x8B\x44\x24\x10\xA3" + struct.pack("<I", MARK4 + 12)
                          + b"\x31\xC0\xC3")

    entity_table_d = bytearray(16)
    struct.pack_into("<4i", entity_table_d, 0, 0x0005, 0x1234, 0x0007, 100)

    destroy_entity_vectors = []
    for find_ok, create_stub, create_called in (
        (True, stub_50a984_d, True),
        (True, stub_50a984_d_null, False),
        (False, stub_50a984_d, False),
    ):
        _, _, cap = run(
            read, 0x006B2FA0, 0, [0],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, bytes(entity_table_d)),
                (0x007B4D18, stub_7b4d18 if find_ok else stub_all_free),
                (0x0050A984, create_stub),
                (0x00508EFC, stub_508efc),
                (SLOT_A, entity_page_patched()),
                (OBJ, bytes(4)),
                (MARK4, bytes(16)),
                (MARK5, bytes(8)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(MARK4, 16), (MARK5, 8)],
            fs_base=FS_BASE,
        )
        destroy_entity_vectors.append({
            "entityFound": find_ok,
            "created": create_called,
            "createHex": bytes(cap[MARK4]).hex(),
            "destroyHex": bytes(cap[MARK5]).hex(),
        })
    write("006B2FA0.json", destroy_entity_vectors)

    stub_scan_free_arg7 = (b"\x31\xC0\x81\x7C\x24\x04\x07\x00\x00\x00\x75\x05\xB8" + struct.pack("<I", SLOT_A) + b"\xC3")

    def ratio_page(n334, n2bc):
        buf = bytearray(0x800)
        struct.pack_into("<h", buf, 0x334, n334)
        struct.pack_into("<h", buf, 0x2BC, n2bc)
        return bytes(buf)

    ratio_vectors = []
    for init_value, arg, stub, page_vals in (
        (0, 7, stub_scan_free_arg7, (5, 2)),
        (4, 7, stub_scan_free_arg7, (5, 2)),
        (2, 7, stub_scan_free_arg7, (5, 2)),
        (2, 7, stub_scan_free_arg7, (1, 2)),
        (4, 7, stub_scan_free_arg7, (1, 16)),
        (4, 7, stub_all_free, (5, 2)),
    ):
        page = bytearray(0x800)
        struct.pack_into("<h", page, 0x334, page_vals[0])
        struct.pack_into("<h", page, 0x2BC, page_vals[1])
        table_buf = bytearray(16)
        struct.pack_into("<i", table_buf, 0, init_value)
        _, _, cap = run(
            read, 0x006B309C, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", 0)),
                (0x00A954D0, struct.pack("<I", arg)),
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, bytes(table_buf)),
                (0x0068D5A8, stub),
                (SLOT_A, bytes(page)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(TABLE, 4)],
            fs_base=FS_BASE,
        )
        ratio_vectors.append({
            "initValue": init_value,
            "arg": arg,
            "slotFound": stub is not stub_all_free,
            "word334": page_vals[0],
            "word2bc": page_vals[1],
            "result": struct.unpack("<i", cap[TABLE])[0],
        })
    write("006B309C.json", ratio_vectors)

    stub_4d2fb4 = (b"\xA3" + struct.pack("<I", MARK4)
                   + b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4 + 4)
                   + b"\x31\xC0\xC3")
    stub_688ee4_r = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4 + 16)
                     + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 20)
                     + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 24)
                     + b"\x31\xC0\xC3")

    notify_close_vectors = []
    for ident, global_id, index, find_ok in (
        (0x0005, 0x0005, 0, True),
        (0x0005, 0x0007, 0, True),
        (0x0005, 0x0005, 0, False),
    ):
        _, _, cap = run(
            read, 0x006B31BC, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954CC, struct.pack("<I", ident)),
                (0x00A954D0, struct.pack("<I", index)),
                (0x00A9C4F4, struct.pack("<I", global_id)),
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, bytes(table_data)),
                (0x0068D5A8, stub_slot5_obj if find_ok else stub_all_free),
                (0x00688EE4, stub_688ee4_r),
                (0x004D2FB4, stub_4d2fb4),
                (SLOT_A, entity_page_patched()),
                (MARK4, bytes(28)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(MARK4, 28)],
            fs_base=FS_BASE,
        )
        notify_close_vectors.append({
            "id": ident,
            "globalId": global_id,
            "index": index,
            "slotFound": find_ok,
            "createHex": bytes(cap[MARK4]).hex(),
        })
    write("006B31BC.json", notify_close_vectors)

    LINKED = 0x4011F000
    stub_688d3c = (b"\xA3" + struct.pack("<I", MARK4)
                   + b"\x31\xC0\xC3")
    stub_68cd90 = (b"\xA3" + struct.pack("<I", MARK4 + 4)
                   + b"\x31\xC0\xC3")

    LINKED = 0x4011F000
    stub_global_hit = (b"\xB8" + struct.pack("<I", SLOT_A) + b"\x81\x7C\x24\x04\x00\x1E\x11\x40\x74\x05\x31\xC0\xC3")

    reset_vectors = []
    for global_present, linked_ptr, find_stub in (
        (True, 0x4011E000, stub_global_hit),
        (True, 0, stub_global_hit),
        (False, 0x4011E000, stub_all_free),
    ):
        slot_page = bytearray(0x800)
        struct.pack_into("<i", slot_page, 0x33C, 0x00000400)
        struct.pack_into("<i", slot_page, 0x350, 0x1234)
        struct.pack_into("<i", slot_page, 0x45C, linked_ptr if global_present else 0)
        linked_page = bytearray(0x800)
        struct.pack_into("<i", linked_page, 0x1C, 0x1235)
        _, _, cap = run(
            read, 0x006B32A4, 0, [],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A9C4F4, struct.pack("<I", 0x4011E000 if global_present else 0)),
                (0x0068D5A8, find_stub),
                (0x00688D3C, stub_688d3c),
                (0x0068CD90, stub_68cd90),
                (SLOT_A, bytes(slot_page)),
                (MARK4, bytes(8)),
                (LINKED, bytes(linked_page)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(SLOT_A + 0x33C, 4), (SLOT_A + 0x350, 4), (SLOT_A + 0x45C, 4), (LINKED + 0x1C, 4)],
            fs_base=FS_BASE,
        )
        reset_vectors.append({
            "globalPresent": global_present,
            "linkedPtr": linked_ptr,
            "flags334Hex": bytes(cap[SLOT_A + 0x33C]).hex(),
            "d350Hex": bytes(cap[SLOT_A + 0x350]).hex(),
            "linkedFlagHex": bytes(cap[LINKED + 0x1C]).hex(),
        })
    write("006B32A4.json", reset_vectors)

    stub_6e87f0 = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                   + b"\x8B\x4C\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                   + b"\x8B\x11\xA3" + struct.pack("<I", MARK4 + 8)
                   + b"\x8B\x51\x04\xA3" + struct.pack("<I", MARK4 + 12)
                   + b"\x8B\x51\x08\xA3" + struct.pack("<I", MARK4 + 16)
                   + b"\x31\xC0\xC3")

    dispatch_vectors = []
    for index in (0, 7):
        table_buf = bytearray(56)
        vals = [10, 20, 30, 90, 0x0AAA, 0x0BBB, 0x0CCC, 40, 50, 60, 45, 0x1111, 0x2222, 0x3333]
        for i, val in enumerate(vals):
            struct.pack_into("<i", table_buf, i * 4, val)
        _, _, cap = run(
            read, 0x006B326C, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, bytes(table_buf)),
                (0x006E87F0, stub_6e87f0),
                (MARK4, bytes(20)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(MARK4, 20)],
            fs_base=FS_BASE,
        )
        mark = bytes(cap[MARK4])
        dispatch_vectors.append({
            "index": index,
            "wordHex": mark[0:4].hex(),
            "blockPtrHex": mark[4:8].hex(),
            "blockHex": mark[8:20].hex(),
        })
    write("006B326C.json", dispatch_vectors)

    stub_4d5b20 = (b"\x8B\x44\x24\x04\xA3" + struct.pack("<I", MARK4)
                   + b"\x8B\x44\x24\x08\xA3" + struct.pack("<I", MARK4 + 4)
                   + b"\x8B\x44\x24\x0C\xA3" + struct.pack("<I", MARK4 + 8)
                   + b"\x31\xC0\xC3")

    triple_vectors = []
    triple_table = bytearray(40)
    tvals = [100, 200, 300, 5, 0x1234]
    for i, val in enumerate(tvals):
        struct.pack_into("<i", triple_table, i * 4, val)
    for index in (0, 1):
        _, _, cap = run(
            read, 0x006B2D18, 0, [index],
            registers={"fpcw": 0x027F},
            memory=[
                (0x00A954B0, struct.pack("<I", TABLE)),
                (TABLE, bytes(triple_table)),
                (0x004D5B20, stub_4d5b20),
                (MARK4, bytes(12)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(MARK4, 12)],
            fs_base=FS_BASE,
        )
        mark = bytes(cap[MARK4])
        triple_vectors.append({
            "index": index,
            "ptrHex": mark[0:4].hex(),
            "argHex": mark[4:8].hex() + mark[8:12].hex(),
            "floatsHex": mark.hex(),
        })
    write("006B2D18.json", triple_vectors)

    release_vectors = []
    for ident, param, arg, stub, busy_mask in (
        (0x9999, 0xAAAA, 0xBBBB, stub_all_free, 0),
        (0xCCCC, 0xDDDD, 0xEEEE, stub_busy1, 0x2),
        (0x1234, 0x5678, 0x9ABC, stub_all_busy, 0xF),
    ):
        _, _, cap = run(
            read, 0x007B3790, 0, [ident, param, arg],
            registers={"fpcw": 0x027F},
            memory=[
                (0x0068D5A8, stub),
                (0x00690534, stub_release),
                (0x008003E0, stub_submit),
                (RET_CELL, bytes(4)),
                (MARK, bytes(4)),
                (FS_BASE, bytes(8)),
            ],
            capture=[(ESP - 0x10, 12), (MARK, 4), (RET_CELL, 4)],
            fs_base=FS_BASE,
        )
        release_vectors.append({
            "id": ident,
            "param": param,
            "arg": arg,
            "busyMask": busy_mask,
            "eax": struct.unpack("<I", cap[RET_CELL])[0],
            "recordHex": bytes(cap[ESP - 0x10]).hex(),
            "releaseHex": bytes(cap[MARK]).hex(),
        })
    write("007B3790.json", release_vectors)


if __name__ == "__main__":
    main()
