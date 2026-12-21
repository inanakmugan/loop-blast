# Loop Blast — Project Instructions

A Unity implementation of a conveyor-and-shooter pixel-clearing puzzle game,
built as a portfolio project. **Architecture decisions belong to the project
owner and are recorded in `docs/`. Your role is to implement against those
specs, not to redesign them.**

Unity 6000.3.25f1 (6.3 LTS) · Universal Render Pipeline, 2D Renderer · targets
WebGL (Android deferred until a studio asks, D54).

## Reference documents

@./docs/ARCHITECTURE.md
@./docs/MECHANICS.md
@./docs/CONVENTIONS.md

`docs/DECISIONS.md`, `docs/ROADMAP.md` and
`docs/LESSONS.md` are not auto-loaded. Read them on request or when a task touches a decision you want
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
5. **Never run git commands, not even read-only ones** (`git status`,
   `git diff`, `git log`). The owner commits manually through GitHub
   Desktop. Do not stage, commit, branch, or push. You may suggest a commit
   message; you may not execute one.
   **Exception, cloud sessions only:** a session running in the cloud may
   commit to its own session branch (the `claude/...` branch the platform
   created for it) and push it. It never touches main or any other
   branch, never merges, rebases or force-pushes. On the owner's computer
   rule 5 applies unchanged.
6. **Never edit files in `docs/`** unless explicitly asked. Those files are the
   owner's design record.
7. **Never launch Unity from the shell.** The editor is typically already open
   and a second instance will conflict on the project lock. Ask the owner to
   compile and run tests in the Unity Editor and report results back.
8. **Edit files only with the file tools** (Read, Edit, Write). No shell or
   PowerShell string replacement, nothing that expands `$`. Verifying with a
   throwaway .NET project in your scratchpad, outside the repo, is allowed.
9. **Verify API signatures** against the installed package sources in
   Library/PackageCache before using them; do not rely on memory for Unity
   6000.3 or package APIs.
10. **No Inspector field hunting for the owner.** When an Editor-side change
    is needed (scene objects, prefab values, asset fields), write a menu
    command under `Loop Blast > ...` that compares before it saves and can
    be run safely any number of times, instead of listing manual Inspector
    steps. Manual steps are a last resort and must be exact menu paths.
11. **Reports** state the test count (labelled "estimated" if you could not
    run them), the owner's Unity steps in order, and every deviation from
    the spec with its reason. Plans and reports are plain text in the chat:
    no tables, diagrams, HTML or artifacts.
12. **Hand-off files.** `Claude outputs/` (git-ignored) is the hand-off
    folder between the owner's planning chat and this session. A task may
    arrive as `Claude outputs/prompt.md`; read it in full and treat it as
    the owner's message. Whenever you send a plan or a report, also write
    the same text to `Claude outputs/plan.md` or `Claude outputs/report.md`
    (overwrite the previous one) with the Write tool, and still show it in
    the chat. Never commit anything from that folder.

## Hard rules

- `LoopBlast.Core`, `LoopBlast.Simulation`, `LoopBlast.Solver`,
  `LoopBlast.ImageToLevel`, `LoopBlast.Meta`, `LoopBlast.Platform` and
  `LoopBlast.UI` must not
  reference `UnityEngine`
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
- **No mutable statics.** Static members are const, readonly immutable data,
  or pure functions. Every `+=` subscription has its `-=` in the matching
  place.
- **Level invariants are enforced, not assumed.** Per color, shooter ammo
  equals the color's total Hit Demand (D21), computed only by the shared
  Hit Demand function; queue ammo values are multiples of 10. The validator
  rejects anything else; the simulation may assert on it.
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

## Project layout

```
Assets/Scripts/
  Core/            pure C# — level data, board, queue, validator
  Simulation/      pure C# — deterministic game loop and events
  Solver/          pure C#, editor-only — policies and pressure metrics
  ImageToLevel/    pure C#, editor-only — image to level pipeline
  Meta/            pure C# — hearts, coins, boosters, progression
  Platform/        pure C# — platform service interfaces
  Serialization/   references UnityEngine (JsonUtility) — DTOs only
  Runtime/         MonoBehaviours, presentation, input
  Runtime/Menu/    menu views, app root, save store (part of Runtime)
  Runtime/UI/      pure C# (LoopBlast.UI) — screen stack and presenters
Assets/Editor/     Level Editor window, editor tooling
Assets/Editor/Testing/  Run Tests And Save Results (LoopBlast.Editor.Testing)
Assets/Tests/      Edit Mode tests
Assets/PlayModeTests/  Play Mode smoke tests (Unity only)
Assets/TestSupport/    helpers shared by both test assemblies
Assets/Resources/Levels/   level JSON files
Tools/             scripts outside Unity (toy kit, fonts, cover, WebGL server)
ci/                Unity-free .NET test project for GitHub Actions
media/             cover, GIF and screenshots for the README and itch.io
docs/              design record (do not edit)
```

## Commands

- Run tests: Unity → Window → General → Test Runner → Edit Mode → Run All
- The owner uses JetBrains Rider. Rider-generated `.sln`/`.csproj` files are
  disposable; never hand-edit them.
