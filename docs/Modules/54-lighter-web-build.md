# Module 54 - A lighter web build

Phase 10 (docs/ROADMAP.md, D93). The same game with less to download,
and numbers that show what it costs to draw. Nothing the player sees,
hears or does changes. The module ends with the release of Modules 53
and 54 on itch.io.

Read first: docs/DECISIONS.md D55, D66, D88, D91 and D93;
docs/Modules/24-webgl-performance.md; docs/LESSONS.md (WebGL
performance); Packages/manifest.json; the build commands in
Assets/Editor/Build; the capture run in Assets/Editor/Capture;
TintedSprite.shader; Assets/Settings.

Measured before the start (release build of 21 December): 16.1 MB to
download, of which the code is 8.1 MB and the data 7.9 MB.

## Decisions taken with the owner

- D93: a change stays only when it costs neither speed nor looks. A
  change that measures worse on the frame time, the level start or the
  picture is taken back, however much it saves.
- The owner approved the package, engine module and stripping changes
  of this module.
- Recorder stays (it makes the GIF), and with it Timeline. The Rider
  package stays.
- Desktop and phone browsers count the same.

## 1. Measure Performance

- Loop Blast > Dev > Measure Performance plays the real game in the
  Editor through the shared capture run and writes a dated text file and
  a latest one to Claude outputs/performance, with the change against
  the file before.
- Situations: the map standing still; the busiest level standing still
  and with the development autoplay keeping the Trays busy; the frames
  in which a level is built.
- For each: median and worst frame time without the wait for vSync,
  garbage per frame, draw calls and SetPass calls, over several runs. The
  first run is not counted.
- The two level situations that draw the board are measured with the SRP
  Batcher on and off. Only the running pipeline's switch is turned, and
  it is put back however the run ends.
- A run in which the Game view loses focus is repeated. The player's
  save is protected as in the capture commands.
- The file says that Editor numbers compare before with after on one
  computer and do not tell how fast the web build is.
- The first file is made before anything else in this module changes.

## 2. The SRP Batcher

- Off, chosen by the owner from the first file of section 1: 112 instead
  of 1082 draw calls on level 50 standing still, 129 instead of 990 with
  the Trays busy, and no worse frame time.
- TintedSprite.shader must draw the same picture both ways, flips and
  tints included.

## 3. Download size

- Post-processing: the 2D renderer no longer refers to the
  post-processing data, so its film grain and other textures do not ship.
- Packages that nothing refers to leave the manifest: 2d.animation,
  2d.aseprite, 2d.psdimporter, 2d.spriteshape, 2d.tilemap,
  2d.tilemap.extras, 2d.tooling, visualscripting, multiplayer.center,
  collab-proxy, ide.visualstudio.
- Engine modules that nothing refers to leave the manifest. The plan
  proves for each one that no code, scene, asset or kept package needs
  it, and that no kept module depends on it. Tilemap stays: the render
  pipeline needs SpriteMask, which depends on it. Physics and Physics 2D
  stay: DOTween's module files use them.
- Managed code stripping goes from Minimal to Medium for the web build.
  A link.xml keeps what is reached only by name: the types JsonUtility
  fills and the DOTween modules. Every entry has its reason in the file.
- Liberation Sans no longer ships: Fredoka becomes TextMesh Pro's default.
  The Hand and "Pick a color" banners and the development tools are drawn
  in it from then on. CREDITS.md and the in-game credits follow.
- The four atlases stay as they are. The web build already compresses
  them (DXT5, 9 MB together before the download's own compression).
- Unity's logo no longer ships: the splash screen is off, but its image
  is still in the build.
- The build report also lists the 30 largest assets and names an engine
  class the code uses that is missing from the build.
- Settings that live in assets or project settings are set by a menu
  command that compares before it saves.

## Addition: gzip for the release build (D94)

- The release build is compressed with gzip, like the test build. The
  decompression fallback stays off and the code optimization stays Disk
  Size with LTO.
- Tools/Serve serves the release build to a phone on the local network
  too: browsers accept gzip over plain http.
- The downloaded size is read on the live page after the upload, not
  only in the build report.

## What must not change

- Every capture looks as before. The text of the two booster banners is
  the only thing that may look different.
- Rules, timing, sounds, levels, saves and the page.

## Not in scope

Splitting large classes, removing the development levels from the build,
texture formats per device, the heap size, and High stripping: it saves
little more and its faults show only in the web build.

## Tests

- The report's numbers: medians, worst frames, the change against an
  earlier file, a missing or unreadable earlier file.
- The batcher switch is put back after a normal and an aborted run.
- link.xml: every assembly and type in it exists, and every type
  JsonUtility reads or writes lies in what it keeps.
- The renderer has no post-processing data, the default font is one of
  the game's, and the stripping level is Medium.
- Every engine class the runtime code makes has its module in the
  manifest.

## Done when

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Measure Performance shows no situation slower than in the first file,
   and the build report shows the smaller download.
3. The captures match those made before.
4. A release build is played through on a desktop and a phone: levels
   with every board element, all four boosters, the Shop, the Leaderboard,
   the events, a name change and an avatar change, sound, and a reload
   that keeps the progress.
5. The gzip release build is on itch.io, its files arrive compressed, and a second upload keeps the progress
   made in the first (D88). Only then does the page say so.
6. The Level Editor shot of Module 53 is retaken.

## Report format

Plain text, also written to Claude outputs/report.md: files changed,
test counts, the owner's Unity steps in order with exact menu paths,
deviations with reasons.

## Resolved during implementation

- The four atlases were already compressed in the web build, so nothing
  about them changed.
- Liberation Sans also drew the infinity sign of unlimited hearts. The
  owner chose the display font's 8 lying on its side.
- The first captures with the SRP Batcher off showed the Snake without
  its body and the Door's bar under its housing on their feature cards.
  The body is a mesh and its shader read values Unity sets for sprites
  only; TintedMesh.shader does without them. The housing now has a lower
  order. The Tray stack at the Gate, flying Cubes against the "?" of a
  Surprise Pixel and the two hearts of the Defeated card also no longer
  depend on a tie.
- Drawing level 50 with the batcher on and off, in turn within one run:
  1082 and 110 draw calls standing still, 990 and 128 with the Trays
  busy, and no worse frame time. Building it took 142 and 146 ms; the
  ranges of the runs overlap (136 to 151 and 141 to 149).
- WebGL Test build, before and after: 21.24 MB and 16.24 MB (code 12.30
  and 10.23, data 8.73 and 5.80). It was played on a desktop and a
  phone.
- Edit Mode 4897 and Play Mode 32 tests green.
- Release build with Brotli: 12.22 MB on disk (code 6.82, data 5.20),
  16.16 MB before the module. On itch.io it arrived as about 22 MB,
  because the data file was sent uncompressed. This led to D94.
- Release build with gzip: 15.29 MB on disk. Measured on the live page,
  15.3 MB arrive (code 9.37, data 5.80), each file compressed.
- The gzip build was the second upload with the save in localStorage:
  coins and progress were kept (D88), so the page says so.
- The Level Editor shot stays as it is: it shows the live panel marking a
  level in red that no solver policy wins.
