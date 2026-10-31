# Module 22 - Juice

Phase 7 of docs/ROADMAP.md. Adds the motion and effects that make a
shot, a hit and a launch feel good, on top of the Module 21 art (D51).
Rules, the simulation and its events do not change; every effect
follows events the view already receives (D52).

Read first: docs/DECISIONS.md D18, D28, D49, D51, D52; docs/LESSONS.md
(WebGL performance, Learned here); the Resolved sections of Modules 04,
09, 21; the current GameView, BotView, QueueView, SlotsView,
BoardRenderer, CubeView, ElementView, DoorView, PipeView, SnakeView,
KeyView, RefillFlights, SuperShooterSweep, ConveyorView,
ConveyorVisualPath, Layout, SpriteLibrary, GameplaySprites, SimEvent.

## Responsibility

- Shot, hit and pop effects for every hit, and Bot motion.
- Element animations and the Finale, Super Shooter and Slots-full
  presentation (pass 2).
- One EffectsConfig asset holding every duration, size and count.

## Out of scope

Sound and haptics (Modules 23, 24); the win or loss screen (Phase 8);
any rule, timing or event change; the Level Editor canvas.

## Ground rules (D52)

- DOTween (free, Assets/Plugins/Demigiant) drives tweens, from Runtime
  only. Every tween is killed when its object returns to a pool and
  when the level is torn down (restart, back to the level list); no
  tween outlives its target.
- No Particle System, no post-processing, no render textures. Glow is
  faked with a soft round sprite (generated in SpriteLibrary, additive
  look through a light colour at partial alpha) drawn behind or over
  the part.
- Effects use pooled sprites, one pool per kind, created at level build
  with a cap per kind; nothing is instantiated during play. When a pool
  is exhausted the effect is skipped, never grown.
- Effects use the existing atlas and materials where possible; report
  any new material and the batch cost.
- Animation never influences outcome. When an effect delays what the
  player sees (a Cube vanishing when its projectile lands), the delay is
  view-only and never longer than the projectile flight.
- Every duration, distance, scale, count and colour is a field of
  EffectsConfig (a ScriptableObject at Assets/Resources/EffectsConfig
  .asset, defaults from this spec), created and assigned by Setup Game
  Scene with the round 21 rule: load assets after opening the scene,
  check SaveScene and the file on disk.

## Pass 1 - feel of play

1. Shot. On every hit (CubeDestroyed and element hit events with a
   Shooter), a small glowing projectile in the Shooter's Colour flies
   from the Bot's front to the hit Cell centre in ProjectileSeconds
   (0.12, MECHANICS 11), with a short muzzle flash at the Bot
   (MuzzleFlashSeconds 0.08) and a small recoil of the Bot body away
   from the Board (BotRecoilDistance 0.08 of a Cell, back in 0.1 s).
2. Cube pop. The Cube stays drawn until its projectile lands, then
   scales up briefly (CubePopScale 1.15 over 0.05 s) and shrinks to 0
   (0.12 s) while 3 to 4 small debris squares in the Cube's Colour fly
   outward and fade (DebrisCount, DebrisDistance, DebrisSeconds). The
   current white removal flash goes. Refilled Cubes (Pipe) keep their
   flight from the Pipe and pop in at the end (scale 0 to 1, 0.1 s).
3. Element hits. A hit on a Hard Pixel, Door or Snake plays the same
   projectile and a short squash of the element (ElementHitPunch) plus
   2 debris squares; the number change keeps its current update.
4. Bot motion.
   - Launch: the Bot leaves the Queue with a stretch (scale 0.9 x 1.15)
     and settles on its Tray with a squash (1.1 x 0.9), each about 0.1 s.
   - Landing in a Slot: a short drop with a squash and settle.
   - Relaunch from a Slot: the same stretch.
   - Vanish at 0 Ammo: shrink to 0 with a small puff (soft round sprite
     expanding and fading, VanishPuffSeconds 0.2); the Tray stays as now.
5. Antenna LEDs. The two antenna balls of a Bot on the Conveyor glow in
   its Colour (soft round sprite, LedGlowAlpha) while it fires, pulsing
   briefly on each shot. Queue and Slot Bots show no glow.
6. Queue advance. When a column shifts up, the Bots slide to their new
   rows (QueueShiftSeconds 0.12) instead of jumping.

## Pass 2 - elements and moments

7. Ice break: shards of the Ice sprite (4 to 6 generated pieces) fly
   apart and fade (IceShatterSeconds), replacing the current flash.
8. Key: a soft trail behind the Key while it flies; the Lock pops (scale
   punch) and its shackle opens before it fades (LockOpenSeconds).
9. Surprise Pixel reveal: the "?" Cube flips (scale x to 0 and back)
   and shows its Colour (SurpriseFlipSeconds).
10. Pipe stage change: the Pipe flashes white briefly and punches when
    its Colour changes (replaces the current flash).
11. Door and Snake: the bar and the Snake head ease into their new
    length instead of moving linearly.
12. Finale: on FinaleEntered a light wave runs once around the track
    (chevrons brighten in sequence, FinaleWaveSeconds) and the chevron
    speed eases up as today.
13. Super Shooter: the gold Bot flies across the Board in an arc while
    the chosen Colour's Cubes pop in sequence under its path
    (SuperSweepCubeDelay), with the existing camera pull-back eased in
    and out.
14. Slots full: the red warning pulses (SlotWarnPulseSeconds) instead of
    a flat tint.
15. Tube: the next Shooter rises out of the pocket with a small
    overshoot.
16. Add Tray (owner addition): a Tray flies from the Add Tray button to
    the Gate stack, lands with a squash, and the counter updates and
    punches on landing (view only, capped).

## Performance

- Report Stats > Batches on dev_pipe_chain during heavy firing (all
  Trays used) before and after each pass.
- No per-frame allocations from effects (DOTween's own pooling counts
  as fine; check the Profiler's GC Alloc column in a busy level).
- Pool caps per kind reported with their worst case on dev_pipe_chain.

## Tests

- EffectsConfig: defaults present and valid (positive durations,
  counts within caps).
- Pure helpers (projectile path, debris directions, pool cap logic)
  tested in Edit Mode.
- Existing tests stay green; the simulation tests are untouched.

## Exit check (owner)

Per pass:
1. Zero compile errors and warnings; tests green, count reported.
2. Setup Game Scene assigns EffectsConfig; a second run changes nothing.
3. Play Level 1, dev_links, dev_hard, dev_snake (pass 1) and every dev
   level (pass 2): effects as described, nothing left on screen after a
   restart or going back to the level list.
4. Batches reported; WebGL build checked.

## Report format

Plain text: files created and modified, the EffectsConfig fields with
their defaults, pool kinds and caps, how tweens are killed on teardown,
batch counts, test count, owner steps in order, deviations with
reasons.

## Resolved during implementation

- Pass 1 plan answers: element flashes removed too; an element's last
  hit hides on landing; Super Shooter pops without projectiles in pass
  1; the Tray of a vanishing Bot leaves at once; antenna LEDs glow
  while on the Conveyor and pulse per shot; antenna and front points in
  Layout; glows outside the Bot groups (one draw event); one
  DebrisCount; DOTween use in Runtime by convention, not asmdef.
- Built on a ProgressTween per effect owner (cached delegates, one
  DOTween.To per event, recyclable, level id plus target), pure helpers
  (EffectCurves, ProjectilePath, DebrisPattern, BotSquash,
  PendingCubeHits, PendingRetracts, PendingTrays, ResultReveal,
  SuperFlyover, FinaleWave) and capped pools in ShotEffects. Restart
  and teardown call DOTween.Kill(level id) and reset every view.
- A Cube stays drawn while projectiles fly to it (count per Cell); the
  pop is a separate pooled sprite so the Cell is free for a refill.
  Door and Snake steps play on their projectile's landing, in order.
- Playtest tuning: projectile with a near-white core, saturated halo
  and a 3-copy trail, flight 0.15 s; owner-tuned in play to size 0.7
  Cell, core 0.55; antenna LEDs with a near-white core, owner-tuned to
  size 0.45 of a Bot, alpha 1, core 0.6; debris 0.35 Cell, 0.8 Cell
  out; low-saturation Colours keep their own halo colour.
- The Won and Lost overlays wait for shots in flight and pops (cap
  0.5 s), and for a Super Shooter flyover (its remaining time plus
  0.5 s). The Add Tray counter holds back the new Tray until its
  flight lands (cap 0.6 s).
- Pass 2: Ice shatters into a 3x2 grid of pieces cut from the Ice
  sprite; Lock body and shackle cut from the Lock sprite (no effect in
  Hand mode); Surprise Cubes flip; Pipe stage changes flash and punch;
  Door and Snake ease out; Finale wave around the track; Super Shooter
  flyover in an arc with column-by-column pops and an eased camera
  pull-back; Slots pulse red; Tube rise overshoots; every white flash
  removed.
- Loop Blast > Effects > Apply Effects Config Defaults writes the code
  defaults into the asset after listing the fields that differ.
- Frame Debugger: about 25 draw events without Bots, 42 during heavy
  firing (each Conveyor Bot draws as its own sorting group), 25 during
  a Super Shooter flyover. Stats "Batches" (about 330) counts SRP
  Batcher draws one by one and is not the measure.
- 1633 tests green; WebGL checked.
