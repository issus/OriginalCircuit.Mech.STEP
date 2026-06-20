# CLAUDE.md

Operational guide for working in the `OriginalCircuit.Mech.STEP` repository. Read this fully
before starting work, and re-read it after any context compaction.

`OriginalCircuit.Mech.STEP` is a pure-managed C# (.NET 10) library for reading, modifying,
creating, and rendering STEP (ISO 10303-21) models. MIT licensed. No native dependencies, no
P/Invoke. Must run on Windows, Linux, and macOS. The full design and milestone plan live in
`CLAUDE_CODE_BRIEF.md` (or the planning docs) — treat that as the source of truth for *what*
to build; this file governs *how* to work.

**glTF export is out of scope for this repository.** It is a separate library,
`OriginalCircuit.Mech.GLTF`. Do not build glTF export here. This library's tessellation output
(mesh + materials + node hierarchy) must be a clean public contract that the external glTF
library can consume — design it with that consumer in mind, but do not implement glTF.

---

## Non-Negotiable Project Invariants

These come from the project requirements and override convenience. If a change would
break one of these, stop and ask rather than working around it.

- **Pure managed, zero native dependencies.** No P/Invoke, no native binaries, nothing
  that breaks cross-platform builds. Before adding any NuGet dependency, verify it is
  pure-managed AND that its license is compatible with MIT redistribution. If unsure,
  do not add it — prefer a hand-rolled implementation and note the decision.
- **Near-exact round-trip fidelity is the defining test.** parse → write → (normalise
  line endings) → diff must be ≈ empty for every fixture file. Entity ID numbers and
  DATA-section ordering are preserved exactly. The ordered entity table is the source of
  truth for serialization; the typed object graph is a *view* over it and must never
  drive output ordering. Keep this test green at every step.
- **Unknown entities must survive losslessly** even when geometry code cannot interpret
  them. Tessellation may say "I can't mesh type X yet"; the parser must never drop X.
- **Clean-room rule.** You may read open-source kernels in other languages to learn
  algorithms. You may NOT copy their code. This must remain a clean, original pure-C#
  implementation with MIT-compatible provenance.
- **The schema is data.** AP214 first, but do not hardcode AP214 assumptions into the
  parser core. Entity classes are generated from the EXPRESS schema, not hand-written.
- **glTF stays out.** Do not add a glTF project, dependency, or export path to this solution.

---

## Git Commit Strategy

Commit after completing each logical unit of work, each bug fix, each feature
implementation, each test addition, and final documentation. Do NOT reference
AI/Claude/Anthropic in commit messages. Do not add Co-Authored-By lines. Use the default
system git user.

Obey the `.gitignore`, do not commit files from the docs directory. Do not commit markdown
files from reviews, planning, or working files. The only markdown files that should be
committed are documents that are clearly documentation of the end project itself, not files
you have generated as you've worked.

Additional commit conventions for this repo:

- Write concise, imperative commit subjects describing the change ("Add cylindrical surface
  evaluator", "Fix oriented-edge winding in face tessellation"). Body text only when the
  change needs explanation.
- Keep commits coherent: one logical change per commit. Do not bundle an unrelated
  refactor into a feature commit.
- Never commit with failing tests. The round-trip golden test and the build must be green
  before every commit. If a commit is necessarily WIP, say so explicitly in the subject,
  but prefer not to.
- Do not commit generated build output, `bin/`, `obj/`, generated schema `.cs` output that
  is produced at build time, test snapshot scratch, or large binary scratch files. Commit
  the EXPRESS schema source and the generator, not transient generated artifacts (unless a
  generated artifact is deliberately checked in per the build design — if so, document why).
- The three provided STEP sample files ARE committed test fixtures and should be in the
  repo. Additional fixtures supplied by the user are also committed.

---

## Context Window Management

Your context window will automatically compact as needed. Do not stop working because you
think context is getting full. Do not warn about token limits. Do not ask to "continue in a
new session." Do not say "I should stop here and continue later." Do not preemptively
summarize to save space. Do not say "context is getting large." Just keep working
continuously until the entire task is complete, even if that takes hours and many
compaction cycles. The compaction system will handle memory management transparently.

After a compaction, re-read the plan to determine where you left off, then continue from
there.

If you find yourself thinking "this is a lot of work" or "I should batch the rest" — that is
the signal to keep going step by step. The user expects this to take a very long time and is
prepared for that.

Do not return when you feel you have reached a milestone or checkpoint - keep working until
all milestones/checkpoints/todo items are fully finished.

To support continuity across compactions, maintain a working plan/progress file (in the docs
or planning area, which is gitignored — do NOT commit it). After each completed unit of work,
update it with what is done and what is next, so that re-reading it after a compaction
immediately re-establishes where to resume. Re-read both this file and that plan after every
compaction before continuing.

---

## Working Method

- **M0 gates everything.** Build the tokenizer, the lossless ordered model, the
  re-serializer, and the golden round-trip test FIRST. Do not start the typed schema layer
  until read→write→diff is ≈ empty on all three fixture files. Report the diff result for
  each fixture before moving on.
- Work milestone by milestone as laid out in the brief (M0 → M6). Within a milestone, work
  in small, test-backed units and commit each.
- Write the test alongside (or before) the code. Every evaluator, every traversal, every
  exporter gets unit tests with known-good expected values. Tessellation gets
  manifold/normal-correctness tests, not just "it ran".
- When you hit an ambiguity in the STEP spec or a fixture file, inspect the actual file
  bytes to decide — do not guess. Add the finding as a code comment so the reasoning is
  preserved.
- Prefer clarity over cleverness in the geometry math; comment the math with the underlying
  formula or spec reference (e.g. the NURBS basis recurrence) so it is maintainable by
  others.

## Build, Test, Run

- Target framework: .NET 10. Solution builds with `dotnet build`; tests run with
  `dotnet test`. Keep both green cross-platform.
- `nullable` enabled, analyzers on, `.editorconfig` enforced. Treat warnings seriously.
- CI runs build + full test suite (including the round-trip golden test and
  tessellation-quality tests) on Windows, Linux, and macOS.
- Reference resolution must build an ID→entity index once; no O(n²) lookups over the
  entity table.

## Repository Layout (target)

Multi-project solution, shipped as multiple NuGet packages so consumers can take only what
they need (e.g. lossless STEP editing with no geometry/renderer). All under the
`OriginalCircuit.Mech.STEP` root namespace:

```
OriginalCircuit.Mech.STEP.Core          Tokenizer + Part21 syntactic model (lossless,
                                        ordered, ID-keyed)
OriginalCircuit.Mech.STEP.Schema        EXPRESS-generated typed entities + typed graph
                                        (view over Core)
OriginalCircuit.Mech.STEP.Geometry      Surface/curve evaluators, placement→matrix, NURBS
OriginalCircuit.Mech.STEP.Topology      Shell/face/loop traversal, orientation resolution
OriginalCircuit.Mech.STEP.Tessellation  B-rep → triangle mesh + per-face colour; edge
                                        extraction. Public mesh contract for the external
                                        OriginalCircuit.Mech.GLTF library.
OriginalCircuit.Mech.STEP.Assembly      Product graph, placement resolution to world
                                        transforms
OriginalCircuit.Mech.STEP.Render        Software raster (PNG), SVG 2D top-down, wireframe
tests/                                  xUnit projects; STEP fixtures live here
tools/                                  EXPRESS→C# generator
```

Keep `Core` and `Schema` cleanly separable. The geometry/tessellation code is the only
genuinely hard hand-written part; the bulk of the schema is generated. Do NOT add a glTF
project here.

## Documentation

- Public API gets XML doc comments.
- Project documentation (README, CONTRIBUTING, real end-user docs) is committed. Planning
  notes, review write-ups, scratch analysis, and progress-tracking markdown are NOT
  committed (see Git Commit Strategy).
- `CONTRIBUTING.md` must explain the Core-vs-Schema split and the clean-room rule for
  contributors.
