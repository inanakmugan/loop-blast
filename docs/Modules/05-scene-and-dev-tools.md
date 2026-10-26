# Module 05 - Scene and dev tools

Phase 5 of docs/ROADMAP.md, first module. Editor-side tooling only: one
command that builds or repairs the Game scene, and a small set of
developer commands for loading levels and checking them. No gameplay
change, no change to Core, Simulation or Solver.

Read first: CLAUDE.md working agreement rule 10; docs/CONVENTIONS.md
"Unity"; docs/Modules/04-runtime-mvp.md "Approach", "Files to create"
(GameBootstrap, LevelLoader) and "Owner steps in the Editor"; the public
surface of GameBootstrap, LevelLoader, SimConfig, LevelSolver and
PressureReport.

## Responsibility

- Replace the manual scene steps of Module 04 with one re-runnable menu
  command, so a fresh clone or a broken scene is fixed by one click.
- Let the owner play any level in Resources/Levels without editing the
  scene, and check every level's validity and solver report from a menu.

## Out of scope

Level Editor window (Module 07), rule and format changes (Module 06),
save data (nothing is saved yet; "clear saved data" comes with the save
system in Phase 8 and is noted there as Later), any runtime UI change.

## Files to create

Assets/Editor/
- SceneSetup.cs - menu item `Loop Blast > Setup Game Scene`.
- DevLevelWindow.cs - menu item `Loop Blast > Dev > Play Level...`, a
  small EditorWindow.
- DevCommands.cs - menu items `Loop Blast > Dev > Validate All Levels`
  and `Loop Blast > Dev > Solver Report All Levels`.
- LevelCatalog.cs - pure helper: lists level names found in
  Assets/Resources/Levels (file name without extension, `.json` only),
  sorted ordinally. Used by the window and the commands.

Assets/Scripts/Runtime/
- LevelSelection.cs - pure static function
  `string Resolve(string serializedName, string overrideName)`: returns
  the override when it is non-empty, otherwise the serialized name. The
  existence check stays in LevelLoader (its error already names the
  level).
- GameBootstrap.cs (modify): in the Editor only (`#if UNITY_EDITOR`),
  read the override from `UnityEditor.SessionState` under the key
  `LevelSelection.EditorOverrideKey` (a public const string in
  LevelSelection) and pass it through `LevelSelection.Resolve`. Player
  builds compile without it and always use the serialized name. Log one
  line when an override is in use ("Dev override: playing <name>") so a
  forgotten override is visible.

Assets/Tests/
- LevelCatalogTests.cs - lists level_001 and dev_lose; ignores .meta and
  non-.json files; ordering is ordinal. Use a temporary folder under the
  test's own temp path for the ignore cases, not Assets.
- LevelSelectionTests.cs - null / empty / whitespace override falls back
  to the serialized name; a non-empty override wins.
- LoopBlast.Tests.asmdef: add `LoopBlast.Editor` to references if the
  catalog tests need it (Tests is editor-only, so this is allowed).

## Setup Game Scene

Behaviour, in this order:
1. Refuse in Play mode (dialog: "Exit Play mode first.") and do nothing.
2. If any open scene has unsaved changes, ask the standard save prompt
   (`EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo`); on
   cancel, stop.
3. Open Assets/Scenes/Game.unity, or create it (empty scene) if missing.
4. Ensure exactly these, comparing each value before setting it:
   - A camera GameObject named `Main Camera`, tag `MainCamera`,
     orthographic, clear flags solid color, background
     Layout.BackgroundColor, position (0, 0, -10). Keep an existing
     camera if one is tagged MainCamera; create one only if none is.
     URP needs its camera data component; add it only if missing
     (verify the type name in the URP package before using it).
   - A GameObject named `GameBootstrap` at the root with one
     GameBootstrap component; its `simConfig` field points to
     Assets/Resources/SimConfig.asset; its `spriteMaterial` field points
     to the URP `Sprite-Unlit-Default` material (find the asset path in
     Library/PackageCache for the installed URP version and load it with
     AssetDatabase; do not use Shader.Find); `levelName` is set to
     `level_001` only when empty, never overwritten otherwise.
   - Serialized fields are set through SerializedObject /
     SerializedProperty by their field names, so private fields stay
     private.
5. Build Profiles scene list: Game.unity present and enabled at index 0.
   SampleScene, if listed, is disabled, not removed.
6. If anything changed: mark the scene dirty, save it, save the build
   scene list, and log one line per change. If nothing changed: log
   "Setup Game Scene: already up to date." and save nothing.
7. Never touch any other scene object; never delete objects the command
   did not create, except a second GameBootstrap component on the same
   object (log it).

Values the command writes are named constants at the top of SceneSetup
(scene path, object names, camera z), per CONVENTIONS "Unity".

## Play Level window

`Loop Blast > Dev > Play Level...` opens a small window:
- A list of level names from LevelCatalog, each with a "Play" button.
- A line showing the current override, or "No override (scene value)".
- "Clear override" button.
- "Refresh" button (re-reads the folder).
Play: set the SessionState override, open Game.unity if it is not the
active scene (with the same save prompt as above), enter Play mode.
SessionState is used, not EditorPrefs, so the override disappears when
Unity restarts and never leaks between sessions.

## Validate All Levels

For every level in the catalog: load it through LevelLoader's parsing
path without throwing on validation (parse with LevelJson + LevelMapper,
then LevelValidator.Validate). Log one line per level: "OK" or the error
codes and messages. Parse failures are reported as errors for that level
and the loop continues. End with a summary line "N levels, M invalid".
Log level: Debug.Log when all are valid, Debug.LogError for each invalid
level.

## Solver Report All Levels

For every valid level: `LevelSolver.Pressure` with the default policies
and the SimConfig asset's data, then log `PressureReport.ToText()`
prefixed with the level name. Invalid levels are skipped with a one-line
note. Runs synchronously; show an EditorUtility progress bar and clear
it in a finally block.

## Exit check (owner)

1. Zero compile errors and warnings.
2. Delete the GameBootstrap object from Game.unity (or rename it), run
   `Loop Blast > Setup Game Scene`: the object comes back with both
   fields assigned; the console lists the changes; Play works.
3. Run `Loop Blast > Setup Game Scene` again: "already up to date", and
   the scene file is not modified (no unsaved marker, no new git diff).
4. `Loop Blast > Dev > Play Level...` > dev_lose > Play: dev_lose loads,
   the console shows the override line. Stop, Clear override, press
   Play: level_001 loads.
5. `Loop Blast > Dev > Validate All Levels`: 2 levels, 0 invalid.
6. `Loop Blast > Dev > Solver Report All Levels`: a report for each
   level.
7. Edit Mode tests green; the new tests are listed.
8. A WebGL build still compiles (the Editor-only code is excluded).

## Report format

Plain text: files created and modified, the URP material path and camera
data type found in PackageCache with their versions, the exact menu
paths, owner steps in order, test count, deviations with reasons.

## Resolved during implementation

- LoopBlast.Editor references Unity.RenderPipelines.Universal.Runtime so
  SceneSetup can use UniversalAdditionalCameraData directly.
- The bootstrap object is found by component first, then by name, then
  created; a found object is renamed to GameBootstrap with a log line.
  GameBootstrap components on other objects get a warning and are left
  alone.
- A newly created camera also gets an AudioListener; an existing camera
  is never given one.
- The scene is saved before the build list is updated, so a new scene
  has a file to point to; a run that changes only the build list leaves
  the scene file untouched.
- A whitespace-only levelName counts as empty.
- The Validate summary uses LogError when any level is invalid. A solver
  exception on one level is logged and the loop continues.
- The Play button acts in the window's Update, not in OnGUI.
- LevelCatalog.List returns an empty list for a missing folder.
- Setup re-opens Game.unity from disk after the save prompt, so "Don't
  Save" discards unsaved scene edits before comparing.
- Validate and Solver Report read level text with File.ReadAllText from
  the catalog path; SimConfig is loaded with AssetDatabase.
- First run on the existing scene: object renamed from GameBootStrap,
  camera background alpha 0 -> 255. 263 Edit Mode tests green, WebGL
  build checked.
