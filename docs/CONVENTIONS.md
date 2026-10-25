# Loop Blast - Conventions

Carried over from Gate Rush with the changes the simulation needs.

## Language and comments

- Everything is in English: code, comments, commits, docs.
- Public types and members carry XML doc comments that say why the member
  exists and what contract it keeps, not what the code obviously does.
- Commented-out code is deleted, not kept.

## Naming

- PascalCase: types, methods, properties, events, constants, enum members.
- camelCase: parameters, locals, private fields. No prefixes.
- Interfaces start with `I`.
- Booleans read as assertions: `isHidden`, `canLaunch`, `hasFreeTray`.
- Domain words are the ones in MECHANICS section 1: Shooter, Tray, Slot,
  Queue, Lap, Finale. Do not introduce synonyms (no "pig", "unit", "car").

## Unity

- Serialized fields are `[SerializeField] private`. DTOs are the exception
  because `JsonUtility` needs public fields.
- Expose read access through properties.
- Every subscription in `OnEnable` has a matching unsubscription in
  `OnDisable`.
- No `GameObject.Find`, no `SendMessage`, no singletons reachable from the
  engine-free assemblies. No mutable statics anywhere.
- Editor-side setup is a menu command under `Loop Blast > ...` that
  compares before saving and is safe to re-run; prefab and scene values
  live as named constants in that command, never as one-off scripts.
- Persistence goes through `ISaveStore`, never `PlayerPrefs` directly.
- Sprites default to `Sprite-Unlit-Default`. `Lit` only with a `Light 2D`.
  Prefer bloom for glow.

## Engine-free assemblies (Core, Simulation, Solver, Meta, Platform)

- `Coord` instead of `Vector2Int`; `System.Math` instead of `Mathf`;
  `System.Random` with an explicit seed instead of `UnityEngine.Random`.
- No logging. Report through return values and events.
- `[Serializable]` is allowed; `[SerializeField]` is not.

## Immutability and the simulation

- Core data (`LevelData`, `Board`, `ShooterDef`, `QueueLayout`, `Coord`) is
  immutable: `readonly struct` for small values, `sealed class` with
  readonly fields for larger ones.
- `SimState` is the one mutable object, and only `Sim.Step` mutates it.
  Everything else reads it through `IReadOnly*` views.
- Time inside the simulation is an integer tick count. Positions along the
  lap are integers in sub-cell units. No `float` crosses a tick boundary.
- Every state change that the view needs is emitted as an event; the view
  never diffs state.

## Collections

- Public APIs expose `IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>`.
- No LINQ in `Sim.Step` or solver hot paths. Editor and UI code may use it.

## Error handling

- Invalid level data throws with a message naming the offending element
  (color, cell, queue position).
- Invalid player input returns `false` or a failure reason; it never throws
  and never changes state.
- A simulation that cannot make progress (no shooters anywhere, cubes left)
  throws: it means an invariant was violated upstream.

## Configuration

- No magic numbers. Tunables live in a `SimConfig` asset or in level data.
- Default values in `SimConfig` come from MECHANICS section 11 and are
  labelled MEASURED there; tuning changes go to DECISIONS.

## Tests

- Edit Mode, NUnit. One test class per production class.
- Test names: `MethodName_Condition_ExpectedResult`.
- Arrange-Act-Assert; board and queue fixtures through a test builder, not
  hand-built arrays.
- Every MECHANICS rule marked VERIFIED has at least one test that names the
  rule in its name or comment.
- Every bug fix gets a regression test.
- Determinism test: replay a recorded input log twice, assert identical
  event lists.

## Module specs

- A spec is written when its phase is reached, not earlier.
- After implementation the spec is not rewritten; a section
  "Resolved during implementation" is appended listing the answers given
  during the plan review and the deviations accepted in the report.
- Settings that need no module yet are noted in the nearest module spec
  as "Later (...)".

## Decisions

- `## DNN: title`, then **Decision.** and **Rationale.**; add **Rejected.**
  when an alternative was seriously considered, so "why not X" never has
  to be asked again. Append-only; a change is a new entry.

## Git hygiene

- TMP font assets and `ProjectSettings/ProjectSettings.asset` change by
  themselves (font scale ratios; Input System preloaded assets after a
  build). Check what changed before each commit: discard, or commit
  separately as `chore(...)`; never fold into a feature commit.
- `docs/*.md` are CRLF on disk; git normalises. Keep line endings as found.
- Docs-only commits go to main; confirm the branch in `git status` before
  giving a docs commit.

## Commits

- `<type>(<scope>): <summary>`, optional `Design:` line in the body.
- Types: feat, fix, refactor, test, docs, chore.
- Scopes: core, sim, solver, meta, editor, runtime, ui, platform, levels.
- The owner commits manually via GitHub Desktop; no AI attribution lines.
