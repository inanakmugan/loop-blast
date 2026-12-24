# Lessons carried over from Gate Rush

Gate Rush (the owner's first portfolio project, Unity 6, URP 2D, WebGL)
closed on 2026-10-25 with 30 levels, 3,385 Edit Mode tests, 82 decisions
and 49 module specs. These are the lessons that apply here, condensed.
Rules that follow from them live in CLAUDE.md and CONVENTIONS.md; this
file keeps the reasons.

## Working loop

- One module per session: spec, plan, review, implement, report, test in
  the Editor, `git status`, commits. The owner decides when a session
  ends and gets a self-contained handoff prompt at that moment.
- Specs are written when their phase arrives. A spec written three
  phases early carries assumptions the intervening work invalidates.
- Order phases by risk and value. The first WebGL build must come early:
  a stripping or platform problem costs an afternoon when found early
  and a week when found late. (Loop Blast: done in Phase 4.)
- Every bug fix gets a regression test in the same session.

## Editor work

- No Inspector field hunting. Long manual Inspector sequences are
  error-prone and tiring; every Editor change becomes a menu command
  that compares before saving and can be re-run safely. Builders that
  rewrite unchanged assets make every rebuild noisy in review; compare
  first.
- Developer commands (load level by name, jump, clear save) pay for
  themselves immediately in testing and screenshots. Add them early and
  note the undo path.
- Fixed Game view resolution 1080x1920 for screenshots; Unity Recorder
  for video (Movie, MP4, constant 30 fps); GIFs from the video with
  ffmpeg (360x640, 12 fps, palettegen + paletteuse).

## Unity traps seen

- `overrideSorting` on a root canvas is not persisted when set from
  code; write it through the serialized field and test the serialized
  value.
- TMP font assets rewrite their own scale ratios and show as modified;
  `ProjectSettings.asset` changes after a build because the Input
  System adds `InputSystem_Actions` to preloaded assets. Neither is a
  real change: inspect, then discard or commit separately.

## WebGL performance

- Effects are a handful of pooled sprites moved by tweens: no particle
  systems, no post-processing, no render textures, no new materials.
- No GameObject creation or destruction during play; debris comes from
  one pool per view with per-event caps.
- Optional extras that double draw calls ship off by default.
- UI motion re-batches only its own canvas and only for its duration.
- A board-wide win celebration delayed the result panel and added
  nothing; win = panel in, coins flying to the counter.

## Audio on WebGL (Phase 7 here)

- Unity Web builds transcode clips to AAC regardless of the import
  setting. AAC needs at least 1024 samples and can mangle the first
  1024; 10 ms clicks never played, a 60 ms clip whose hit was in the
  first 23 ms played muffled.
- Prepare short clips as uncompressed WAV: 1024 samples of silence, the
  sound untouched, silence after, ~100 ms total; import as PCM. Padding
  an already-compressed file leaves crackle after Unity re-encodes.
- Normalize is not applied to PCM; re-balance by ear after switching.
- The Inspector preview is not a valid test; listen in Play mode and in
  the Web build. The `.data.br` of a build can be decompressed and its
  AAC clips extracted to compare levels with the source.
- Per-move sounds are judged over a whole level, not one move: felt,
  not heard.

## Process traps

- A docs commit once landed on an already-merged branch: confirm main
  in `git status` before any docs commit.
- The tool that writes files to the owner's computer sometimes wrote
  stale content. After every write, re-read and compare (size or
  `cmp`); if it differs, write again from a fresh output folder. For
  binaries compare decoded pixels or samples, not bytes, because the
  transfer may add a provenance block.
- Keep a copy of the original before overwriting a file in place.
- Measure, do not guess: change one variable at a time when hunting a
  cause.

## Visuals (Phase 7 here)

- Hand-placed highlight and shadow bands looked flat; a height field lit
  by one light (ambient, diffuse, specular, ambient occlusion, rounded
  edge profile) gave a soft plastic toy-brick look from a few physical
  values. Reference-render in Python first, then port to C# and compare
  pixel by pixel.
- Tint one grey sprite set per shape; bake fixed-color parts.
- UI art generated from a written style guide with AI help, then cut
  and cleaned by hand; declare Graphics (and Code) in the itch.io AI
  disclosure.

## itch.io (Phase 9 here)

- Upload the ZIP with `index.html`, `Build` and `TemplateData` at its
  root. Gzip, decompression fallback off, viewport equal to the
  build's default canvas, mobile friendly, portrait, fullscreen button
  on, autostart off, SharedArrayBuffer off.
- itch.io sends the data file of a Brotli build uncompressed and its
  code as gzip; a gzip build arrives compressed (D94). The size on disk
  is not the download: read the transferred sizes in the browser's
  Network tab on the live page.
- Every new upload is served from a new path, and PlayerPrefs is kept per
  path, so a save there resets with each update. Keep the save in
  localStorage under prefixed keys (D88).
- Page: cover 630x500, 3-5 portrait screenshots, how to play, controls,
  what is new, credits, privacy text identical to the in-game one,
  release status, pricing, AI disclosure, tags.

## Learned here (Loop Blast)

- Opening a scene in Single mode unloads assets nothing references. An
  editor command that loads an asset, opens the scene and then assigns
  it compares against a destroyed object (Unity's == says null) and
  saves nothing. Load after opening; check SaveScene's result and read
  the file on disk back.
- In Linear colour space Unity converts SpriteRenderer.color but not
  colours written into a Mesh; convert them (Color.linear) or a mesh
  reads lighter than the sprites beside it.
- Tinting a painted sprite after normalising its shade to the face
  median and clamping at 1 flattens it; most of the "flat" look came
  from that and from a scene with no shadows and a flat background.
- The lit height field suits plain shapes; on generated images that
  already carry painted light it washes the detail out. Decide per
  piece with side-by-side mocks.
- Mock visual options on a real screenshot of the game before writing a
  prompt; most choices this phase were made from such mocks.
- Shell edits by the coding agent (sed, heredoc splices) failed
  silently twice, once making a report count tests that never ran.
  File edits go through the edit tools (CLAUDE.md rule 8).
- TMP SetText with format arguments allocates nothing in a player; in
  the Editor it copies the text into a string for the Inspector, so an
  Editor profile shows allocations a build does not have. int.ToString
  passed to SetText allocates everywhere.
- The WebGL Profiler connection is unreliable and a background browser
  tab is throttled. Measure GC in the Editor with Deep Profile and speed
  in the browser with an on-screen readout.
- Phones taller than 9:16 (20:9) show the camera's reference area with
  empty bands; check the layout on a real phone, not only the 9:16 Game
  view.
- With the SRP Batcher off Unity joins neighbouring sprites, which took
  the busiest level from 1082 draw calls to 110. Two things break with
  it: a MeshRenderer whose shader reads unity_SpriteColor or
  unity_SpriteProps gets no sure value for them, and overlapping sprites
  with equal order and depth may change places. Compare captures before
  and after.
- A frame time from another run says little: the same project was 17
  percent slower half an hour later. Measure both ways in turn within
  one run.
- A WebGL Release build takes 45 minutes when little is cached. WebGL
  Test strips the same way in about six, so try changes there.
