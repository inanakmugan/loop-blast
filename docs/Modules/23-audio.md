# Module 23 - Audio

Phase 7 of docs/ROADMAP.md. Adds sound effects and one music loop to
gameplay. Rules, the simulation and its events do not change; every
sound follows an event or a view moment that already exists (D53).

Read first: docs/DECISIONS.md D52, D53; docs/LESSONS.md (Audio on
WebGL, Learned here, Process traps); the Resolved sections of Modules
21 and 22; the current GameView, ShotEffects, BotView, QueueView,
SlotsView, BoosterBarView, OverlayView, HudView, LevelsButtonView,
TapInput, GameBootstrap, EffectsConfig, SimEvent; CREDITS.md.

## Responsibility

- A SoundPlayer that plays short cues through a small pool of voices,
  with per-cue volume, pitch spread and rate limits.
- One looping music track.
- A mute button for the game.
- Import settings for every clip under Assets/Audio, applied
  automatically.

## Out of scope

Haptics (Module 24); separate music and sound sliders, and saving the
mute choice (Phase 8 settings and save system); menu and shop sounds
(Phase 8); any rule, timing or event change.

## Assets (already in the repo)

Assets/Audio/Sfx/<cue>.wav, 19 files, and
Assets/Audio/Music/music_once_upon_a_time.wav. The clips are prepared
for WebGL (LESSONS, Audio on WebGL): mono 44.1 kHz 16-bit (win and
loss stereo), 1024 samples of leading silence, at least 100 ms, levels
balanced by RMS. Do not re-encode, trim or normalise them. Sources and
licences are in CREDITS.md.

## Cues and when they play

The cue name is the file name. "Event" means the moment the view
receives the SimEvent; "landing" means the Module 22 view moment, so
sound and picture stay together.

1. shot: a Bot fires (CubeDestroyed or ElementHit with a Shooter), at
   the muzzle flash.
2. cube_pop: a Cube's projectile lands and the pop starts (also the pop
   in of a Super Shooter flyover, rate-limited like every pop).
3. element_hit: a projectile lands on a Hard Pixel, Door, Snake or
   Lock without removing it (removal of a Hard Pixel uses cube_pop).
4. launch: ShooterLaunched, from the Queue or from a Slot.
5. park: a Bot lands in a Slot (ShooterParked, at its drop).
6. vanish: ShooterVanished, at the puff.
7. ice_break: IceBroken, at the shatter.
8. key_fly: KeyFlying, when the Key leaves the Board.
9. unlock: LockOpened, when the Lock pops open.
10. surprise_flip: SurpriseRevealed, at the flip.
11. refill: a refilled Cube pops in at the end of its flight from the
    Pipe.
12. tube_advance: TubeAdvanced, as the next Shooter rises.
13. slots_full: SlotsFullWarning turning Active (not while it stays
    active).
14. super_shooter: SuperShooterUsed, once, as the flyover starts.
15. tray_added: the Add Tray flight lands (with the counter punch).
16. booster: Hand or Shuffle applied (HandUsed, Shuffled).
17. ui_tap: every other button press: a booster button that opens a
    mode, the mode banner's close button, the Levels button, the mute
    button, overlay taps.
18. win: the Won overlay appears (after the Module 22 reveal delay).
19. loss: the Lost overlay appears.

The Finale has no sound. InputRejected plays nothing.

## SoundPlayer

- Runtime class owning one GameObject with a fixed pool of AudioSources
  (VoiceCount, default 8) plus one AudioSource for music. Created at
  bootstrap, survives restarts and the level list; never instantiates
  during play.
- Play(cue): picks a free voice, else steals the oldest voice playing
  the lowest-priority cue; sets clip, volume and pitch, then Play.
  Not PlayOneShot, so voices can be stopped and counted.
- Per cue in SoundConfig: clip, volume (0..1), pitch spread (random
  within plus or minus this fraction), minimum interval between two
  starts of the cue, maximum voices for the cue at once, priority.
  A Play inside the minimum interval or over the voice cap is dropped,
  not queued.
- Defaults: shot volume 0.5, spread 0.06, interval 0.045 s, max 3;
  cube_pop 0.6, spread 0.08, 0.04 s, max 3; refill 0.5, 0.06, 0.05 s,
  max 2; element_hit 0.6, 0.06, 0.05 s, max 2; win and loss 0.9, no
  spread, max 1, top priority; every other cue 0.7, spread 0.04, 0.05 s,
  max 2. Final values by ear in play (owner).
- Random pitch from a SoundPlayer-owned System.Random, never the
  simulation's; audio never touches simulation state.
- Restart and back to the level list stop every SFX voice; music keeps
  playing.
- No allocations per Play (no LINQ, no closures, no string building).

## Music

- music_once_upon_a_time loops for the whole session from the first
  level start, continuous across restarts and the level list.
- MusicVolume default 0.35. When the win or loss jingle plays the music
  ducks to MusicDuckVolume (default 0.1) over 0.2 s and returns over
  0.5 s when the next level or restart starts.
- WebGL: browsers block audio until the first user gesture. Music
  starts (or resumes) on the first tap; nothing breaks if the first
  sounds are lost.
- Android: AudioListener.pause on application pause, resumed on focus.

## Mute button

- A round button at the top right of the HUD with a speaker icon and a
  muted variant, same style as the booster buttons (sprites from
  SpriteLibrary or the existing atlas; report any new sprite).
- One toggle for music and sounds together (AudioListener volume or a
  master flag in SoundPlayer). Plays ui_tap when turning sound on.
- Not saved; every launch starts with sound on (saving comes with the
  Phase 8 save system).
- The button must not overlap "Level N", the Levels button in
  development builds, or the safe area.

## SoundConfig asset

- ScriptableObject at Assets/Resources/SoundConfig.asset holding the
  per-cue table, VoiceCount, MusicClip, MusicVolume, MusicDuckVolume
  and the duck times. Defaults from this spec in code.
- Created and assigned by Setup Game Scene with the round 21 rule:
  load assets after opening the scene, check SaveScene and the file on
  disk; clips assigned by file name from Assets/Audio. A second run
  changes nothing.
- Loop Blast > Audio > Apply Sound Config Defaults writes the code
  defaults into the asset after listing the fields that differ (same
  pattern as the Effects command).

## Import settings

An AssetPostprocessor for Assets/Audio applies, on import:
- Sfx: Load Type Decompress On Load, Compression Format PCM, Preload
  Audio Data on, Force To Mono off, Load In Background off, the same
  for every platform override.
- Music: Load Type Compressed In Memory, Vorbis quality 0.6 as the
  default and on Android, Load In Background on. WebGL transcodes every
  clip to AAC whatever the setting (LESSONS), so it needs no override.
- A menu command Loop Blast > Audio > Reimport Audio forces the
  settings on existing clips. Report the settings Unity shows after it.

## Tests

- SoundConfig: every cue present with a clip after Setup Game Scene;
  volumes in 0..1; intervals and caps positive.
- Pure limiter (minimum interval, per-cue cap, voice stealing choice)
  tested in Edit Mode with an injected clock.
- The cue for each event-driven SimEvent (a pure table) tested.
- Existing tests stay green; simulation tests untouched.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Setup Game Scene assigns SoundConfig; a second run changes nothing.
3. Import settings visible on a few clips after Reimport Audio.
4. Play Level 1, dev_pipe_chain, dev_keys, dev_ice, dev_snake and a
   Super Shooter: every cue heard at its moment, heavy firing not
   harsh or clipping over a whole level, music loops without a click.
5. Mute silences everything at once and unmutes cleanly.
6. WebGL build: short cues not muffled, music starts on the first tap.

## Report format

Plain text: files created and modified, the SoundConfig fields with
their defaults, where each cue is triggered (class and method), voice
count and stealing rule, import settings applied, test count, owner
steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: Lock dropped from element_hit (Locks are never shot,
  unlock covers them); a Door or Snake last hit plays element_hit, only
  a Hard Pixel removal plays cube_pop; ShooterRemoved also plays
  vanish; park plays at the ShooterParked event; development level list
  picks play ui_tap.
- Priorities: shot 0; cube_pop, refill, element_hit 1; other cues 2;
  win and loss 3. A play never steals a higher-priority voice.
- Win and loss minimum interval 0.05 s (every interval must be
  positive).
- SoundConfig values are read on every play and every frame, so they
  tune live in Play mode; voiceCount only at bootstrap.
- refill and the flyover cube_pop play once per frame however many
  Cubes landed that frame.
- Sfx platform overrides are cleared so every platform uses the PCM
  defaults; music is Vorbis 0.6 with the same Android override.
  Preload is set through the sample settings (the importer property is
  deprecated in 6000.3). The normalize flag is left as imported.
- Mute button at (7.6, 14.9), size 1.6, with code-drawn Speaker and
  SpeakerMuted sprites; mute through AudioListener.volume.
- Music starts on the first level start; on WebGL it waits for the
  first press.
- 1690 tests green; WebGL checked.
- Later (Phase 8 or 9): a separate menu music track and possibly a
  few gameplay tracks in rotation; the music choice may change. The
  WebGL page shows the portrait game in the default landscape canvas;
  a custom template and the itch.io embed size come with the release
  (Phase 9).
