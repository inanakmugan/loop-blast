# Module 34 - Image to level

Phase 8 (docs/ROADMAP.md, D66, D68). A Level Editor tool that turns a
suitable image (an illustration, an icon, a logo) into a playable draft
level of Cubes, tuned by the solver into a chosen difficulty tier, and
refuses unsuitable images with a reason. A batch command produces a
showcase. No runtime or gameplay change.

Read first: docs/DECISIONS.md D5, D6, D21, D57, D58, D60, D66, D68;
docs/ARCHITECTURE.md sections 1 and 9; docs/CONVENTIONS.md;
docs/LESSONS.md; the Resolved sections of Modules 07, 08, 26 and 28;
the current PngReader, PixelImport, PixelImportResult, MasterImport,
MasterPalette (and MasterPalette.json), QueueGenerator,
QueueGeneratorResult, LevelDraft, LevelEditorWindow and its Import
part, DifficultyMeasure, DifficultySettings, LevelSolver, the policies,
LevelValidator and the CI project files.

## Responsibility

- Read a PNG or JPG from disk and produce a Cubes-only LevelDraft with a
  generated Queue whose difficulty sits in the chosen tier's band, or a
  refusal with a named reason.
- Show the source, the result and the measurements in the Level Editor
  so the owner can adjust settings and accept the draft.
- Turn a folder of images into levels and a showcase report.

## Out of scope

Board Elements (added by hand afterwards, D68); runtime image loading;
photo-realistic results; changes to the queue generator's rules or the
difficulty bands; menus.

## 1. Assembly and data flow

- New assembly LoopBlast.ImageToLevel under Assets/Editor or
  Assets/Scripts (the plan picks and explains), noEngineReferences,
  editor and test only like Solver (never reachable from a player
  build), referencing Core and Solver (and Serialization only if
  needed). It works on a plain RGBA pixel buffer type of its own.
- Image decoding (PNG and JPG) happens in the Editor through Unity's
  image loading, outside the pure assembly, into that buffer.
- Determinism: the same pixels and the same settings give the same
  draft, the same Queue and the same report, on every machine.

## 2. Pipeline steps

Each step is a pure function with its own tests, in this order:
1. Alpha: pixels below an alpha threshold are background.
2. Resample to the chosen Board size (width and height 10 to 40; the
   other side follows the image aspect unless the owner overrides it)
   by area averaging in linear light, keeping alpha coverage per cell.
3. Background removal (D68): transparent cells; otherwise a flood fill
   from the Board edges over cells close to the dominant edge colour.
   Can be turned off.
4. Palette: k-means in OKLab with a fixed seed and k-means++ start, for
   the chosen colour count (3 to 8), over foreground cells only.
5. Master palette mapping (on by default): each cluster maps to a
   distinct master palette entry, minimising total OKLab distance; if
   the master palette cannot give distinct entries, refuse with a
   reason.
6. Cleanup: islands of one colour smaller than a threshold join the
   neighbouring majority colour; isolated single cells too. Thresholds
   in configuration.
7. Suitability checks (refuse with a named reason, D68): too few
   foreground cells; two clusters closer than a minimum OKLab distance;
   noise ratio (cells changed by cleanup or tiny islands) above a limit;
   subject not separable from background. Every check reports its
   measured value next to its threshold.
8. Level: Cubes from the cells, the master palette colours, the Queue
   from the existing QueueGenerator for the chosen profile, Tray and
   Slot counts from the chosen tier defaults, then LevelValidator.

## 3. Playability loop

- Target tier: Normal, Hard or Very Hard with the D60 bands.
- The loop measures the draft with the Lookahead difficulty measure and
  varies, in a fixed order, the queue profile and seed, then the colour
  count within the owner's allowed range, until the measure falls in
  the band or the try limit (configuration) is reached. It keeps the
  closest result and reports every try.
- It runs in the Editor behind a cancelable progress bar; cancelling
  keeps the best result so far.
- The plan states the time per try on a 20x20 and a 40x40 Board and
  how the number of measure seeds is chosen.

## 4. Level Editor panel

- An "Image to Level" panel (a tab or section of the Level Editor
  window, matching its layout) with: Choose Image, Board size, colour
  count range, target tier, master palette on or off, background
  removal on or off, Convert, and Open as Draft.
- Shows the source thumbnail, the Board preview in game colours, each
  pipeline step's numbers, the suitability results, and the tries of
  the playability loop with their measures.
- Open as Draft loads the result into the Level Editor as an unsaved
  draft; the owner adds Elements by hand and saves with the existing
  commands.

## 5. Batch and showcase

- Loop Blast > Levels > Image Folder to Levels: choose a folder of PNG
  and JPG files; for each image run the pipeline with the panel's
  settings; write level JSON files and a report under
  Claude outputs/image-levels/ (never into Assets/Resources/Levels).
- The report: per image the source thumbnail, the result picture, Board
  size, colour count, the master colours used, the difficulty measure
  and tier, the tries, or the refusal reason with its numbers.
- Showcase images (D68) live in a folder outside Assets chosen by the
  owner; the report states which were used.

## Configuration

An ImageToLevelConfig asset (Editor) with every threshold and limit:
alpha threshold, edge colour tolerance, island size, noise limit,
minimum cluster distance, minimum foreground cells, try limit, measure
seeds, default Board size and colour range. Validated, with an Apply
Defaults command. No magic numbers in the pipeline.

## Tests

- Pure tests in CI on synthetic images built in code: resampling of
  known patterns, alpha and flood-fill background removal, k-means
  repeatability and cluster counts, master mapping without duplicates,
  island cleanup, each refusal reason, determinism of the whole
  pipeline, and a small end-to-end conversion that validates and is
  solvable by Lookahead.
- Editor: the panel and the batch command open, run on a test image and
  write nothing outside their targets; image decoding of a PNG and a
  JPG fixture.
- New engine-free test files join the CI list.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode tests green with the
   count; CI green on the PR.
2. Convert three different simple illustrations at two Board sizes
   each: recognisable pictures in game colours, a tier inside its band
   or the closest result with its tries.
3. Convert one complex image: refused with a clear reason and numbers.
4. Open a result as a draft, add a Door and a Hard Pixel by hand,
   regenerate the Queue, validate and run the Solver Report.
5. Run the batch command on the showcase folder: levels and a report in
   Claude outputs/image-levels/.

## Report format

Plain text: files created and modified, the assembly and why its
place, each pipeline step with its tests, the playability loop and its
timings, the panel, the batch command and the report layout, the
config fields with defaults, test counts, owner steps in order with
exact menu paths, deviations with reasons.

## Resolved during implementation

- Assembly LoopBlast.ImageToLevel in Assets/Scripts/ImageToLevel, engine
  free and Editor platform only, referencing Core, Simulation and
  Solver; decoding (ImageConversion.LoadImage) and the panel stay in the
  Editor. The real QueueGenerator lives in LoopBlast.Editor, so the
  pipeline takes an IQueueBuilder (DraftQueueBuilder in the Editor, a
  test builder in CI).
- Determinism: sRGB and OKLab use only basic operations and fixed
  Newton steps; colours become fixed-point OKLab once and everything
  after is integer arithmetic with fixed seeds, orders and tie rules.
- First pass worked per cell (average colour) and gave halos, blended
  stripes and wrong whites. Final pipeline works on pixels: background
  removal (alpha, crop to the opaque box, or a flood fill over the
  dominant edge colour), k-means on foreground pixels, merging of
  shades that share a master entry or map too far, then each cell takes
  the colour with the largest pixel area.
- Master palette: only entries closer than 0.12 OKLab to the Board panel
  colour are excluded (navy and black). Dark details take the nearest
  allowed dark entry, then brown, then the darkest allowed entry. Thin
  dark outlines are merged into the fill below a long side of 32 unless
  "Keep outlines" is on.
- Counts are rounded to multiples of 10 (I1a): colours under 10 cells
  join the nearest colour in OKLab, then cells are taken from tips,
  corners and spread edges.
- Refusals: TooFewForegroundCells, NotSeparable, ColorsTooClose,
  TooNoisy, MasterPaletteTooSmall. Warning SubjectEatenByBackground:
  flood-removed pixels that are not exactly background coloured, above
  5 percent of the foreground.
- Playability loop: colour count, profile, seed, then Slots from the
  tier count down to 3 and 1 or 2 linked pairs (hidden Shooters do not
  change the measure); a clean Lookahead win is required; in-band tries
  are confirmed with 50 seeds and the search continues when the
  confirmation falls out. Tray and Slot defaults per tier are the
  campaign medians: 5/5, 5/4, 5/4. Try limit 24.
- Showcase (15 generated images, outside the repo): simple pictures are
  recognisable and mostly inside the Normal and Hard bands at long side
  20 and 30; the photo and the watercolour are refused; images with
  white subject parts on white warn and lose those parts. Known gaps:
  at 20 the sailboat mast is red; a dark detail turns purple when brown
  is already used.
- Edit Mode 3304 tests green; CI green.
