# Module 00 - Project Skeleton

Phase 0 of docs/ROADMAP.md. No gameplay code. The goal is a project where
the architectural rules in docs/ARCHITECTURE.md section 1 are enforced by
the compiler and the Test Runner is green.

## Responsibility

Create the folder layout, the assembly definitions with their
references and flags, the shared `Coord` struct, the `SimConfig` asset
with the measured defaults, and one smoke test per testable assembly.

## Out of scope

Anything from Phase 1 onward: no LevelData, no Board, no simulation
loop. If a type is not listed below, it does not belong in this module.

## Files to create

Assets/Scripts/Core/
- LoopBlast.Core.asmdef
- Coord.cs

Assets/Scripts/Simulation/
- LoopBlast.Simulation.asmdef
- FinaleTriggerRule.cs
- SimConfigData.cs

Assets/Scripts/Solver/
- LoopBlast.Solver.asmdef
- SolverAssemblyInfo.cs (temporary marker)

Assets/Scripts/Meta/
- LoopBlast.Meta.asmdef
- MetaAssemblyInfo.cs (temporary marker)

Assets/Scripts/Platform/
- LoopBlast.Platform.asmdef
- IClock.cs
- PlatformAssemblyInfo.cs (temporary marker)

Assets/Scripts/Serialization/
- LoopBlast.Serialization.asmdef

Assets/Scripts/Runtime/
- LoopBlast.Runtime.asmdef
- SimConfig.cs

Assets/Editor/
- LoopBlast.Editor.asmdef

Assets/Tests/
- LoopBlast.Tests.asmdef
- CoreSmokeTests.cs
- SimulationSmokeTests.cs
- SolverSmokeTests.cs
- MetaSmokeTests.cs
- PlatformSmokeTests.cs

Assets/Resources/Levels/
- .gitkeep

Do not create .meta files; the open Editor generates them.

## Assembly definitions

All names are exact. `rootNamespace` equals the assembly name, except
LoopBlast.Editor whose rootNamespace is `LoopBlast.EditorTools` so that
`Editor` never shadows `UnityEditor.Editor` in custom inspectors.
Serialization and Editor contain no scripts in this module; an empty
asmdef compiles without warnings.

LoopBlast.Core
- references: none
- noEngineReferences: true
- autoReferenced: false

LoopBlast.Simulation
- references: LoopBlast.Core
- noEngineReferences: true
- autoReferenced: false

LoopBlast.Solver
- references: LoopBlast.Core, LoopBlast.Simulation
- noEngineReferences: true
- autoReferenced: false
- includePlatforms: Editor only. This is what keeps it out of player
  builds. Tests reference it through the Tests asmdef, which is also
  Editor only.

LoopBlast.Meta
- references: LoopBlast.Core
- noEngineReferences: true
- autoReferenced: false

LoopBlast.Platform
- references: LoopBlast.Core, LoopBlast.Meta
- noEngineReferences: true
- autoReferenced: false
- Interfaces only. Implementations that need Unity live in Runtime.

LoopBlast.Serialization
- references: LoopBlast.Core
- noEngineReferences: false (JsonUtility)
- autoReferenced: false

LoopBlast.Runtime
- references: LoopBlast.Core, LoopBlast.Simulation, LoopBlast.Meta,
  LoopBlast.Platform, LoopBlast.Serialization, Unity.InputSystem
- noEngineReferences: false
- autoReferenced: true

LoopBlast.Editor
- references: every LoopBlast.* assembly (Core, Simulation, Solver,
  Meta, Platform, Serialization, Runtime); no Unity.InputSystem
- includePlatforms: Editor
- noEngineReferences: false
- autoReferenced: false

LoopBlast.Tests
- references: LoopBlast.Core, LoopBlast.Simulation, LoopBlast.Solver,
  LoopBlast.Meta, LoopBlast.Platform, LoopBlast.Serialization,
  UnityEngine.TestRunner, UnityEditor.TestRunner
- includePlatforms: Editor
- defineConstraints: UNITY_INCLUDE_TESTS
- precompiledReferences: nunit.framework.dll
- overrideReferences: true
- autoReferenced: false

Use `"references"` by name (not GUID) so the files are readable in
diffs. Unity resolves names.

## Types

### Coord (Core)

`public readonly struct Coord : IEquatable<Coord>` with get-only
properties `int X`, `int Y`, constructor, `Equals`, `GetHashCode`, `==`, `!=`, `ToString()` as
`(x, y)`, static `Zero`, and `Offset(int dx, int dy)`. No operators
beyond equality; no Unity types. XML docs on the type and public
members per docs/CONVENTIONS.md.

### SimConfigData (Simulation)

`public sealed class SimConfigData` - plain C# with public readonly
fields and a constructor taking all seven values as required parameters.
It validates: counts >= 1 (TicksPerSecond, DefaultTrayCount,
DefaultSlotCount), durations satisfy `value > 0` written so that NaN
fails, FinaleSpeedMultiplier >= 1, FinaleTrigger is a defined enum
value. Violations throw `ArgumentOutOfRangeException` with the
constructor parameter as paramName and the field name in the message.
Durations and multipliers are `double`. The default values are `public
const` members on SimConfigData (`DefaultTicksPerSecond` etc.) so they
exist in exactly one place; `Default` and the SimConfig asset both read
them. Fields and defaults (from docs/MECHANICS.md section 11):

- `TicksPerSecond` = 60
- `LapDurationSeconds` = 5.5
- `FinaleSpeedMultiplier` = 2.0
- `ParkDelaySeconds` = 1.2
- `DefaultTrayCount` = 5
- `DefaultSlotCount` = 5
- `FinaleTrigger` = `FinaleTriggerRule.RemainingAtMostTrays`
  (enum in its own file FinaleTriggerRule.cs: `RemainingAtMostTrays`,
  `QueueEmpty`)

A static `SimConfigData.Default` property returns an instance with
these values. Time stays in seconds here; conversion to ticks is the
simulation's job in Phase 2, not this module's.

### SimConfig (Runtime)

`[CreateAssetMenu(menuName = "Loop Blast/Sim Config")]` ScriptableObject
with `[SerializeField] private` fields mirroring SimConfigData (same
types: int, double, enum; Unity serializes double) and a `ToData()`
method that builds a `SimConfigData` (so validation runs when the asset
is used). Field initializers read the `SimConfigData.Default*` consts. Create one asset at
`Assets/Resources/SimConfig.asset` from the menu, in the Editor, not by
writing YAML.

### IClock (Platform)

`public interface IClock { DateTime UtcNow { get; } }`. Nothing else in
Platform yet.

## Smoke tests

One Edit Mode test class per engine-free assembly, NUnit, under
`LoopBlast.Tests` namespace, named `<Assembly>SmokeTests`:

- CoreSmokeTests: `Coord_Equality_ComparesByValue`,
  `Coord_Offset_AddsDeltas`, `Coord_ToString_FormatsAsTuple`.
- SimulationSmokeTests: `SimConfigData_Default_HasMeasuredValues`,
  `SimConfigData_Constructor_RejectsNonPositiveLap`.
- SolverSmokeTests: `SolverAssembly_IsReachableFromTests` (a trivial
  test that references a public static marker in Solver, e.g.
  `SolverAssemblyInfo.Name == "LoopBlast.Solver"`; the marker is its
  own file, listed above).
- MetaSmokeTests and PlatformSmokeTests: same marker pattern
  (`MetaAssemblyInfo`, `PlatformAssemblyInfo`).

The marker classes are temporary scaffolding and are deleted when each
assembly gets real types.

## Exit check (owner runs in the Editor)

1. No compile errors or warnings from Assets/Scripts.
2. Window > General > Test Runner > EditMode > Run All: 8 tests green.
3. File > Build Profiles: switching to WebGL and to Android shows no
   compile errors (no build needed).
4. Project window: `Assets/Resources/SimConfig.asset` exists and its
   Inspector shows the default values.
5. Deliberate violation test: temporarily add `using UnityEngine;` and a
   `Vector2Int` field to Coord.cs; it must fail to compile. Revert.

## Report format

Plain text, no tables: list of files created, the asmdef reference
graph as indented lines, and anything that deviated from this spec with
the reason.
