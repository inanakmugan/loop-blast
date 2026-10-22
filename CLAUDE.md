# Loop Blast — Project Instructions

A Unity implementation of a conveyor-and-shooter pixel-clearing puzzle game,
built as a portfolio project. **Architecture decisions belong to the project
owner and are recorded in `docs/`. Your role is to implement against those
specs, not to redesign them.**

Unity 6000.3.25f1 (6.3 LTS) · Universal Render Pipeline, 2D Renderer · targets
WebGL and Android.

## Reference documents

@./docs/ARCHITECTURE.md
@./docs/MECHANICS.md
@./docs/CONVENTIONS.md

`docs/DECISIONS.md`, `docs/ROADMAP.md` and `docs/STRINGS.md` are not
auto-loaded. Read them on request or when a task touches a decision you want
to understand. Module specifications live in `docs/Modules/` once written.

## Working agreement

1. **One module per session.** Work from a single spec file in `docs/Modules/`.
   Do not start adjacent modules "while you're in there."
2. **Plan before writing.** Restate the module's responsibility and public
   surface in your own words, list the files you intend to create, and wait for
   approval before writing code. Plans and reports are plain copyable text:
   no tables, no diagrams.
3. **Specs are authoritative.** If a spec is ambiguous, incomplete, or looks
   wrong, stop and ask. Do not fill the gap with an assumption and continue.
   Items marked ASSUMED or OPEN in `docs/MECHANICS.md` are not settled; ask
   before relying on them.
4. **Tests ship with the module.** Every `Core`, `Simulation`, `Solver`,
   `Meta`, and `Serialization` module lands with Edit Mode tests in the same
   session.
5. **Never run git commands.** The owner commits manually through GitHub
   Desktop. Do not stage, commit, branch, or push. You may suggest a commit
   message; you may not execute one.
6. **Never edit files in `docs/`** unless explicitly asked. Those files are the
   owner's design record.
7. **Never launch Unity from the shell.** The editor is typically already open
   and a second instance will conflict on the project lock. Ask the owner to
   compile and run tests in the Unity Editor and report results back.

## Hard rules

- `LoopBlast.Core`, `LoopBlast.Simulation`, `LoopBlast.Solver`,
  `LoopBlast.Meta`, and `LoopBlast.Platform` must not reference `UnityEngine`
  in any form — including `Vector2Int`, `Mathf`, `Random`, `Debug`, and
  `[SerializeField]`. Their assembly definitions have `noEngineReferences`
  enabled, so violations are compile errors. Use the project's own `Coord`
  struct and `System.*` types.
- `LoopBlast.Solver` is **editor and test only**. It must never be reachable
  from a player build. Its assembly definition enforces this; do not weaken it.
- **The simulation is deterministic.** Same level + same timestamped inputs
  produce the same event list. No floating-point accumulation across ticks,
  no wall-clock reads, no `UnityEngine.Random`. Animation never influences
  outcome; the view follows simulation events.
- **Level invariants are enforced, not assumed.** Per color, shooter ammo
  equals cube count and cube count is a multiple of 10. The validator rejects
  anything else; the simulation may assert on it.
- **No magic numbers.** Every tunable value (lap duration, finale multiplier,
  park delay, prices, rewards, animation durations) is read from a
  configuration asset or level data, never hardcoded at a call site.
- **No undo system.** The in-level button is *restart*.
- **No procedural level generation at runtime.** Levels are authored in the
  Level Editor (painted or imported) and validated by the solver.
- WebGL is a shipping target: no threads, no file system writes, no blocking
  network calls in runtime code paths.
- Sprite materials default to `Sprite-Unlit-Default`. Under the 2D Renderer, lit
  sprites render black when no `Light 2D` is present.
- **Never write `.meta` files.** Unity generates them on import and assigns each
  a GUID; a hand-written GUID can be malformed or collide with another asset.
  Create the asset file and let the open Editor generate its `.meta`.
- **Never name the reference game** or its studio in code, comments, docs,
  assets or commit messages.

## Project layout

```
Assets/Scripts/
  Core/            pure C# — level data, board, queue, validator
  Simulation/      pure C# — deterministic game loop and events
  Solver/          pure C#, editor-only — policies and pressure metrics
  Meta/            pure C# — hearts, coins, boosters, progression
  Platform/        pure C# — platform service interfaces
  Serialization/   references UnityEngine (JsonUtility) — DTOs only
  Runtime/         MonoBehaviours, presentation, input
  Runtime/UI/      screens and navigation
Assets/Editor/     Level Editor window, editor tooling
Assets/Tests/      Edit Mode tests
Assets/Resources/Levels/   level JSON files
docs/              design record (do not edit)
```

## Commands

- Run tests: Unity → Window → General → Test Runner → Edit Mode → Run All
- The owner uses JetBrains Rider. Rider-generated `.sln`/`.csproj` files are
  disposable; never hand-edit them.
