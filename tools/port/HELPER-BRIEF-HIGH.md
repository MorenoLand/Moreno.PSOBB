# High-range porting helper brief (batch 193 on)

You port a range of PSOBB client functions (Phantasy Star Online Blue Burst, PsoBB.exe) to machine-exact C# with
Unicorn golden fixtures, in your own git worktree (your cwd). Do NOT commit, push, merge, rebase, or call any
`mcp__hearthbot__` tool. Do not install anything. Leave finished files in the worktree and report.

## Step 0: base your worktree
Run `git reset --hard feature/csharp` (the shared local branch; your tree is clean at start). Check that
`src2/oracle/vectors_high.py` exists afterwards. Nothing else with git.

## Environment
    export PATH=/root/.dotnet:$PATH DOTNET_ROOT=/root/.dotnet DOTNET_CLI_TELEMETRY_OPTOUT=1 UC_IGNORE_REG_BREAK=1
    PY=/home/user/moreno.psobb/build/venv313/bin/python
- Disassemble: `$PY /home/user/moreno.psobb/build/disasm.py 616a64 616f38 ...` (function sizes come from
  recomp/data/functions.tsv; `addr+0xN` dumps an arbitrary range, e.g. a jump table or data).
- Unported functions with sizes and callees (callee* = already ported somewhere):
  `$PY /home/user/moreno.psobb/build/missing.py 0xLO 0xHI`
- Image bytes in Python: `sys.path.insert(0,'src2/oracle'); from vectors import image_reader; r=image_reader(); r(addr, n)`.
- Who calls / where is something ported: `grep -rn "Original(0x00ADDR" src2/PsoBB` (no closing paren).
  `recomp/data/functions.tsv` columns: ea, name, size, category, ncallers, callees, apis.

## Read first (style to copy)
- The harness: src2/oracle/vectors_low.py, top ~190 lines (Stub, scenario, word, dword, fill) and two generators
  (`slot_list_vectors`, `screen_widget_vectors`).
- The C# side: src2/PsoBB.Tests/LowRangeMachine.cs (LowRangeVector, LowRangeCall, RecordingObjectHost),
  src2/PsoBB.Tests/LowRangeGoldenTests.SlotList.cs and .ScreenWidgets.cs (test host pattern),
  src2/PsoBB/Core/NativeObjects.cs, src2/PsoBB/Core/INativeMemory.cs (if present; grep `interface INativeMemory`).
- Nearby already-ported high-range classes of the same families (map objects, NPCs): grep the callees of your range
  in src2/PsoBB (e.g. `Original(0x006134C8`, `Original(0x00613244`, `Original(0x007B4E84`) to see how they were
  modelled and named, and reuse an existing class/host interface when your function plainly belongs to it (same
  vtable family). Keep existing ports unchanged.

## What you write (file names use your tag, given in your task)
1. Generator module `src2/oracle/high/b<BATCH>_<tag>.py` exporting `generate(read)`. Import the harness with
   `from vectors_low import Stub, scenario, dword, fill` and `from vectors import write`. One or more fixtures named
   `XXXXXXXX_<subject>.json` where XXXXXXXX is the lowest address the fixture covers (uppercase hex, 8 digits).
   Run only your module: `$PY -B src2/oracle/vectors_high.py b<BATCH>_<tag>` (writes into src2/PsoBB.Tests/Golden).
   Use test memory at 0x40000000-0x40FFFFFF for objects/scratch (the harness uses 0x41000000+ for its log/stubs and
   0x30000000 for the stack). Real globals live at their real addresses: give each one as a region.
2. Ports in src2/PsoBB/<Subsystem>/<Name>.cs (namespace matching the folder, e.g. `PsoBB.Game`). Each function gets
   `[Original(0x00XXXXXX)]` on exactly ONE C# member (the coverage gate fails on duplicates; grep first).
3. Tests in `src2/PsoBB.Tests/HighRangeGoldenTests.<Subject>.cs` as `public sealed partial class HighRangeGoldenTests`
   using `LowRangeVector.Replay("XXXXXXXX_subject.json", count, m => { switch (m.Entry) { ... } })`, with a test host
   deriving from RecordingObjectHost that logs each callee as `Machine.Call(0x...).Ecx(..).Arg(..).Data(..).Add()` in
   exactly the generator's line format. Don't edit LowRangeMachine.cs or vectors_low.py; if you truly need a harness
   feature, add it in your own module/test file.

## Porting rules (the project owner's)
- Decode exact behavior from the disassembly: argument sources (stack vs registers, thiscall/cdecl/stdcall, ret vs
  ret N), guards, global reads, callee addresses and ABIs, float semantics, the exact writeback set. Globals go
  through INativeMemory at their real addresses. No stubbing or shimming to make things appear to work, no invented
  logic, no placeholder code, no TODOs. Correctness per function is the top priority.
- Ports take `uint instance` (native pointer), `INativeMemory memory` for objects/globals, and a host interface for
  callees (one method per callee, docstring `0xADDR: what it does (calling convention)`). Derive the host from
  `INativeObjectHost` when base dtor/free/alloc/base ctor are used. Constants for vtables/globals as `public const uint`.
- Callees outside your range are host methods stubbed in the fixture (Stub logs them). Callees inside your range run
  for real in the fixture and the C# port calls the C# port, so the logged calls match.
- Log every stack argument a call site pushes (Stub args=n, pop=N for ret N callees) so the port's arguments are
  checked; deref pointer args (Stub deref) when the callee reads a record the function built.
- Float: fild/fstp = (float)int; truncating fistp (fnstcw/or 0xC00/fldcw) = (int)f; raw dwords via BitConverter.
  `fld a; fadd b; fstp` = `(float)((double)a + b)`. Never convert hex to float by eye; the fixture decides. For
  callees returning float in st0 use Stub(st0=True).
- Vectors exercise every branch (each guard both ways, edge values). Fixtures come only from the generator.
  Keep it lean: a handful of vectors per branch, not exhaustive sweeps; keep each fixture file under ~1 MB.
- Docstrings at most 2 sentences. Names describe observed behavior (no sub_XXXX names).
- Add no guard or exception the original lacks (no throwing range checks); where the original reads out of bounds,
  say so in one docstring sentence instead.
- Name clashes: parallel helpers pick the same model names. Make every new file, type, interface, test host class
  and test method name specific (model name plus a distinguishing word), and grep src2 first.
- A function > ~1500 bytes you can't finish correctly, or one that isn't a real function (a fragment, data): skip it
  and report why. A one-byte `ret` nullsub or a CRT/library function: skip and report.

## Done means
- `dotnet build src2/PsoBB.Tests/PsoBB.Tests.csproj -c Release 2>&1 | tail -3` shows 0 Warning(s) 0 Error(s)
  (warnings are errors here).
- `dotnet test src2/PsoBB.Tests/PsoBB.Tests.csproj -c Release --no-build --filter HighRangeGoldenTests` passes.
- `git status --short src2/PsoBB.Tests/Golden` shows only your new fixtures (no earlier fixture touched).
- `python3 src2/tools/coverage.py` prints no duplicate line.
Then report briefly: files created, address -> member list, vector count, skips with reasons, anything odd.
