# Low-range porting helper brief

You port a range of PSOBB client functions to machine-exact C# with Unicorn golden fixtures, in your own git worktree
(your cwd). Do NOT commit, push, merge, rebase or touch any `mcp__hearthbot__` tools; leave finished files in the
worktree. Do not install anything.

## Step 0: base your worktree
Your worktree may start on `main`, which has no src2. If `src2/oracle/vectors_low.py` is missing, run
`git reset --hard feature/csharp` (the shared local branch; tree is clean at start). Nothing else with git.

## Read first
/mnt/project-files/psobb/HANDOFF-LOW.md (harness, conventions, layout). Then study the shipped batches in your worktree:
src2/oracle/vectors_low.py (all generator functions), src2/PsoBB/Scenes/AdvertisementScreens.cs,
src2/PsoBB/Scenes/CharacterFigure.cs, src2/PsoBB/Core/NativeObjects.cs, src2/PsoBB.Tests/LowRangeMachine.cs,
src2/PsoBB.Tests/LowRangeGoldenTests*.cs. Copy that style.

Each function in your range gets `[Original(0x00XXXXXX)]` on exactly one C# member and its own vectors. Before porting,
grep whether a callee or the function itself is already ported: `grep -rn "Original(0x00ADDR" src2/PsoBB` (if the
function itself is already ported, skip it and say so). Keep existing ports unchanged. Put ports in files by subsystem.
Callees outside your range are host-interface methods stubbed in the fixture; callees inside your range run for real
in the fixture and the C# port calls the C# port.

## Tools (from the worktree root)
- Disassemble: `/home/user/moreno.psobb/build/venv313/bin/python /home/user/moreno.psobb/build/disasm.py 4074d4 4074f8 ...`
- Missing list with sizes/callees: `/home/user/moreno.psobb/build/venv313/bin/python /home/user/moreno.psobb/build/missing.py 0xLO 0xHI`
- Image bytes: python `sys.path.insert(0,'src2/oracle'); from vectors import image_reader; r=image_reader(); r(addr, n)`.
- Fixtures: add a generator function to vectors_low.py, call it from its main(), run
  `UC_IGNORE_REG_BREAK=1 /home/user/moreno.psobb/build/venv313/bin/python -B src2/oracle/vectors_low.py`.
  Name the fixture after your range's lowest address: `XXXXXXXX_family.json`. Earlier fixtures must regenerate
  byte-identical (check `git status` shows no change to them).
- Build/test: `export PATH=/root/.dotnet:$PATH DOTNET_ROOT=/root/.dotnet DOTNET_CLI_TELEMETRY_OPTOUT=1;
  dotnet build src2/PsoBB.slnx -c Release` must show 0 Warning(s) 0 Error(s);
  `dotnet test src2/PsoBB.Tests/PsoBB.Tests.csproj -c Release --no-build --filter LowRange` must pass.
- Facts go in a NEW file src2/PsoBB.Tests/LowRangeGoldenTests.<Subject>.cs as `public sealed partial class
  LowRangeGoldenTests`. Harness additions (vectors_low.py harness, LowRangeMachine.cs) only if needed, backward
  compatible, and reported exactly.

## Rules (the project owner's guide)
- Decode exact behavior from the disassembly: argument sources (stack vs registers, thiscall/cdecl, ret vs ret N),
  guards, global reads, callee addresses and ABIs, float semantics, the exact writeback set. Globals go through
  INativeMemory at their real addresses. No stubbing/shimming to make things appear to work, no invented logic, no
  placeholder code. Correctness per function is the top priority.
- Float: fild/fstp = (float)int; truncating fistp (fnstcw/or 0xC00/fldcw) = (int)f; raw dwords via BitConverter.
  Never convert hex to float by eye; the fixture decides.
- Log every stack argument a call site pushes (Stub args=n), so the port's arguments are checked. Log fewer only
  when the value is truly unpredictable (e.g. a table-dispatched call with nothing pushed); say so in the report.
- Vectors exercise every branch (each guard both ways, edge values). Fixtures come only from the generator.
- Docstrings at most 2 sentences. Names describe observed behavior.
- A huge function (> ~1500 bytes) you can't finish correctly: port the rest and report it as skipped with the reason.

## Deliverable
When build is 0/0 and LowRange passes, report briefly: worktree path, files created/changed, address -> member list,
vector count, harness changes, skips with reasons, anything odd that matches the code.
