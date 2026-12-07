using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Every duration, distance, scale, count and colour of the Module 22
    /// effects (D52), so feel can be tuned in play without touching code. The
    /// defaults are the spec's (docs/Modules/22-juice.md, pass 1). Read only by
    /// the view; the simulation never sees it. Lives at
    /// Assets/Resources/EffectsConfig.asset, created and assigned by Loop Blast
    /// > Setup Game Scene. Sizes named "Cells" are fractions of a board Cell,
    /// "Bots" of the Bot size.
    /// </summary>
    [CreateAssetMenu(menuName = "Loop Blast/Effects Config", fileName = "EffectsConfig")]
    public sealed class EffectsConfig : ScriptableObject
    {
        // Validation bounds, not tunables: launch + sweep + exit may differ from the total by float rounding only,
        // and no pitch step may play a clip faster than three times its speed.
        private const float SuperBotTotalTolerance = 1e-4f;
        private const float SuperBotMaxPitch = 3f;

        [Header("Shot")]
        [SerializeField] private float projectileSeconds = 0.10f;
        [SerializeField] private float projectileSizeCells = 1.2f;
        [SerializeField] private float projectileMinWorldSize = 0.5f;
        [SerializeField] private float projectileAlpha = 0.95f;
        [SerializeField] private Color projectileCoreColor = new Color(1f, 1f, 0.94f, 1f);
        [SerializeField] private float projectileCoreFraction = 0.55f;
        [SerializeField] private float projectileTrailLength = 0.6f;
        [SerializeField] private int projectileTrailCount = 3;
        [SerializeField] private float projectileTrailEndScale = 0.5f;
        [SerializeField] private int maxProjectileTrail = 4;
        [SerializeField] private float haloMinSaturation = 0.15f;
        [SerializeField] private float muzzleFlashSeconds = 0.08f;
        [SerializeField] private float muzzleFlashSizeBots = 0.35f;
        [SerializeField] private float muzzleFlashAlpha = 0.9f;
        [SerializeField] private float botRecoilDistance = 0.08f;
        [SerializeField] private float botRecoilSeconds = 0.1f;
        [SerializeField] private float glowLighten = 0.45f;

        [Header("Cube pop")]
        [SerializeField] private float cubePopScale = 1.15f;
        [SerializeField] private float cubePopGrowSeconds = 0.05f;
        [SerializeField] private float cubePopShrinkSeconds = 0.12f;
        [SerializeField] private int debrisCount = 4;
        [SerializeField] private float debrisSizeCells = 0.35f;
        [SerializeField] private float debrisDistanceCells = 0.8f;
        [SerializeField] private float debrisSeconds = 0.25f;
        [SerializeField] private float refillPopInSeconds = 0.1f;

        [Header("Element hit")]
        [SerializeField] private float elementHitPunch = 0.12f;
        [SerializeField] private float elementHitPunchSeconds = 0.1f;
        [SerializeField] private int elementDebrisCount = 2;

        [Header("Bot motion")]
        [SerializeField] private Vector2 launchStretch = new Vector2(0.9f, 1.15f);
        [SerializeField] private float launchStretchSeconds = 0.1f;
        [SerializeField] private Vector2 landSquash = new Vector2(1.1f, 0.9f);
        [SerializeField] private float landSquashSeconds = 0.1f;
        [SerializeField] private float settleSeconds = 0.1f;
        [SerializeField] private float slotDropDistance = 0.3f;
        [SerializeField] private float slotDropSeconds = 0.1f;
        [SerializeField] private float vanishSeconds = 0.15f;
        [SerializeField] private float vanishPuffSeconds = 0.2f;
        [SerializeField] private float vanishPuffScale = 1.6f;
        [SerializeField] private float vanishPuffStartFraction = 0.5f;
        [SerializeField] private Color vanishPuffColor = new Color(1f, 1f, 1f, 0.6f);

        [Header("Antenna LEDs")]
        [SerializeField] private float ledGlowAlpha = 1f;
        [SerializeField] private float ledGlowSizeBots = 0.45f;
        [SerializeField] private Color ledCoreColor = new Color(1f, 1f, 0.94f, 1f);
        [SerializeField] private float ledCoreFraction = 0.6f;
        [SerializeField] private float ledPulseAlpha = 1f;
        [SerializeField] private float ledPulseScale = 1.8f;
        [SerializeField] private float ledPulseSeconds = 0.1f;

        [Header("Queue")]
        [SerializeField] private float queueShiftSeconds = 0.12f;

        [Header("Result")]
        [SerializeField] private float winRevealMaxDelaySeconds = 0.5f;

        [Header("Ice break")]
        [SerializeField] private float iceShatterSeconds = 0.35f;
        [SerializeField] private int iceShardColumns = 3;
        [SerializeField] private int iceShardRows = 2;
        [SerializeField] private float iceShardDistanceCells = 0.6f;
        [SerializeField] private float iceShardSpinDegrees = 90f;
        [SerializeField] private int maxIceShards = 6;
        [SerializeField] private int iceShatterPoolCap = 4;

        [Header("Plank and Hammer")]
        [SerializeField] private float plankShatterSeconds = 0.35f;
        [SerializeField] private float plankLandPunch = 0.15f;
        [SerializeField] private float plankLandPunchSeconds = 0.15f;
        [SerializeField] private float hammerFlightSpinDegrees = 360f;

        [Header("Key and Lock")]
        [SerializeField] private int keyTrailCount = 3;
        [SerializeField] private int maxKeyTrail = 4;
        [SerializeField] private float keyTrailSpacing = 0.06f;
        [SerializeField] private float keyTrailSizeFraction = 0.6f;
        [SerializeField] private Color keyTrailColor = new Color(1f, 0.92f, 0.55f, 0.55f);
        [SerializeField] private float lockOpenSeconds = 0.35f;
        [SerializeField] private float lockOpenPunch = 0.2f;
        [SerializeField] private float lockShackleLift = 0.18f;
        [SerializeField] private float lockShackleTurnDegrees = 25f;
        [SerializeField] private int lockOpenPoolCap = 4;

        [Header("Surprise, Pipe, Door, Snake")]
        [SerializeField] private float surpriseFlipSeconds = 0.2f;
        [SerializeField] private float pipeStageFlashSeconds = 0.2f;
        [SerializeField] private Color pipeStageFlashColor = Color.white;
        [SerializeField] private float pipeStagePunch = 0.15f;
        [SerializeField] private float doorRetractSeconds = 0.15f;
        [SerializeField] private float snakeRetractSeconds = 0.1f;

        [Header("Finale")]
        [SerializeField] private float finaleWaveSeconds = 0.8f;
        [SerializeField] private float finaleWaveWidth = 0.12f;
        [SerializeField] private Color finaleWaveColor = Color.white;

        [Header("Super Shooter")]
        [SerializeField] private float cameraPullSeconds = 0.3f;

        [Header("Super bot (Module 49)")]
        [SerializeField] private float superBotTotalSeconds = 2f;
        [SerializeField] private float superBotLaunchSeconds = 0.35f;
        [SerializeField] private float superBotSweepSeconds = 1.3f;
        [SerializeField] private float superBotExitSeconds = 0.35f;
        [SerializeField] private float superBotTurnSeconds = 0.08f;
        [SerializeField] private float superBotMaxTurnShare = 0.4f;
        [SerializeField] private int superBotMaxPasses = 5;
        [SerializeField] private float superBotShotSeconds = 0.12f;
        [SerializeField] private float superBotHeightCells = 0.6f;
        [SerializeField] private float superBotTurnBulgeCells = 0.8f;
        [SerializeField] private float superBotExitDriftCells = 2f;
        [SerializeField] private float superBotTiltDegrees = 10f;
        [SerializeField] private float superBotSizeScale = 1.2f;
        [SerializeField] private float superBotSquash = 0.15f;
        [SerializeField] private Vector2 superBotLauncherOffset = Vector2.zero;
        [SerializeField] private float superBotMaxFrameSeconds = 0.1f;
        [SerializeField] private float superBotShotSoundsPerSecond = 11f;
        [SerializeField] private float superBotPopSoundsPerSecond = 11f;
        [SerializeField] private float[] superBotPitchSteps = { 1f, 1.03f, 1.06f, 1.09f, 1.12f, 1.09f, 1.06f, 1.03f };
        [SerializeField] private int superShotPoolSize = 120;

        [Header("Slots and Tube")]
        [SerializeField] private float slotWarnPulseSeconds = 0.6f;
        [SerializeField] private Color slotWarnColor = new Color32(0xFF, 0x4D, 0x4D, 0xFF);
        [SerializeField] private float slotWarnMinMix = 0.35f;
        [SerializeField] private float tubeRiseSeconds = 0.2f;
        [SerializeField] private float tubeRiseOvershoot = 0.12f;

        [Header("Add Tray")]
        [SerializeField] private float addTrayFlySeconds = 0.45f;
        [SerializeField] private float addTrayArcHeight = 1.2f;
        [SerializeField] private float addTrayFlyPeakScale = 1.25f;
        [SerializeField] private Vector2 addTrayLandSquash = new Vector2(1.15f, 0.85f);
        [SerializeField] private float addTrayLandSeconds = 0.15f;
        [SerializeField] private float trayCounterPunch = 0.25f;
        [SerializeField] private float trayCounterPunchSeconds = 0.15f;
        [SerializeField] private float addTrayCounterMaxDelaySeconds = 0.6f;
        [SerializeField] private int trayFlightPoolCap = 2;

        [Header("Belt, refill, Queue and Key timing")]
        [SerializeField] private float beltSpeedTweenSeconds = 0.25f;
        [SerializeField] private float pipeRefillFlightSeconds = 0.2f;
        [SerializeField] private float shuffleLerpSeconds = 0.5f;
        [SerializeField] private float rejectShakeSeconds = 0.3f;
        [SerializeField] private float handPulsePeriodSeconds = 0.8f;
        [SerializeField] private float tubeFadeSeconds = 0.15f;
        [SerializeField] private float keyFadeSeconds = 0.4f;

        [Header("Development")]
        [SerializeField] private float autoRestartDelaySeconds = 1f;

        [Header("Readable elements (Module 28)")]
        [SerializeField] private float countBoxWidthFraction = 0.7f;
        [SerializeField] private float countBoxHeightFraction = 0.3f;
        [SerializeField] private float countMinWorldHeight = 0.3f;
        [SerializeField] private int countMaxElementCells = 4;
        [SerializeField] private float hardPixelCountWidthFraction = 0.6f;
        [SerializeField] private float hardPixelCountHeightFraction = 0.35f;
        [SerializeField] private float hardPixelCountWarnMinWorldHeight = 0.2f;
        [SerializeField] private float hardPixelEdgeWidthFraction = 0.1f;
        [SerializeField] private float hardPixelEdgeDarkness = 0.45f;
        [SerializeField] private float countOutlineWidth = 0.3f;
        [SerializeField] private Color countOutlineColor = new Color32(0x10, 0x10, 0x18, 0xFF);
        [SerializeField] private float keyCellScale = 1.5f;
        [SerializeField] private float keyMinWorldSize = 1f;
        [SerializeField] private float surpriseCellScale = 1f;
        [SerializeField] private float surpriseMinWorldSize = 0.6f;
        [SerializeField] private float snakeMarkMinWorldSize = 0.8f;
        [SerializeField] private float doorHousingBarScale = 1.6f;
        [SerializeField] private float doorBarCellFraction = 1.2f;
        [SerializeField] private float doorBarMinWorldThickness = 0.35f;
        [SerializeField] private float doorEdgeWidthFraction = 0.12f;
        [SerializeField] private float doorEdgeDarkness = 0.45f;
        [SerializeField] private float doorHousingCountFraction = 0.5f;

        [Header("Links (Module 30)")]
        [SerializeField] private float linkBoltReachFraction = 0.75f;

        [Header("Pools")]
        [SerializeField] private int projectilePoolCap = 32;
        [SerializeField] private int popPoolCap = 48;
        [SerializeField] private int puffPoolCap = 16;
        [SerializeField] private int maxDebrisPerPop = 6;
        [SerializeField] private int tweenCapacity = 256;

        /// <summary>Seconds a projectile flies from the Bot's front to the hit Cell (MECHANICS 11); the longest a Cube stays drawn after its hit.</summary>
        public float ProjectileSeconds => projectileSeconds;

        /// <summary>Projectile halo diameter, in Cells (the owner's tuned 1.2 since Module 30 is the default).</summary>
        public float ProjectileSizeCells => projectileSizeCells;

        /// <summary>
        /// Smallest projectile halo diameter, in world units (Module 30), so shots stay visible on 30x30 and
        /// 40x40 Boards; 0 turns the floor off. The core and trail scale from the floored halo.
        /// </summary>
        public float ProjectileMinWorldSize => projectileMinWorldSize;

        /// <summary>Opacity of the projectile's coloured halo (the head of its trail).</summary>
        public float ProjectileAlpha => projectileAlpha;

        /// <summary>Colour of the projectile's bright core, near white so it reads on every board and Colour.</summary>
        public Color ProjectileCoreColor => projectileCoreColor;

        /// <summary>Core diameter as a share of the halo's.</summary>
        public float ProjectileCoreFraction => projectileCoreFraction;

        /// <summary>How far the trail reaches behind the projectile, in Cells (never behind the Bot's front).</summary>
        public float ProjectileTrailLength => projectileTrailLength;

        /// <summary>Fading halo copies spread along the trail; 0 draws no trail.</summary>
        public int ProjectileTrailCount => projectileTrailCount;

        /// <summary>Size of the last trail copy as a share of the halo; the copies shrink toward it.</summary>
        public float ProjectileTrailEndScale => projectileTrailEndScale;

        /// <summary>Trail sprites built into each pooled projectile; ProjectileTrailCount may not exceed it.</summary>
        public int MaxProjectileTrail => maxProjectileTrail;

        /// <summary>
        /// A Shooter Colour at least this saturated is drawn at full saturation in the
        /// projectile and LED halos; a greyer one (white, grey, black) keeps its own, so it never gets a made-up hue.
        /// </summary>
        public float HaloMinSaturation => haloMinSaturation;

        /// <summary>Seconds the muzzle flash at the Bot's front lasts.</summary>
        public float MuzzleFlashSeconds => muzzleFlashSeconds;

        /// <summary>Muzzle flash diameter, in Bot sizes.</summary>
        public float MuzzleFlashSizeBots => muzzleFlashSizeBots;

        /// <summary>Opacity of the muzzle flash when it starts.</summary>
        public float MuzzleFlashAlpha => muzzleFlashAlpha;

        /// <summary>How far a shot kicks the Bot body back from the Board, in Cells.</summary>
        public float BotRecoilDistance => botRecoilDistance;

        /// <summary>Seconds the Bot body takes to return from the recoil.</summary>
        public float BotRecoilSeconds => botRecoilSeconds;

        /// <summary>How far every glow colour is mixed from the Shooter's Colour toward white (the additive look, D52).</summary>
        public float GlowLighten => glowLighten;

        /// <summary>Peak scale of a popping Cube.</summary>
        public float CubePopScale => cubePopScale;

        /// <summary>Seconds a popping Cube takes to grow to its peak.</summary>
        public float CubePopGrowSeconds => cubePopGrowSeconds;

        /// <summary>Seconds a popping Cube takes to shrink from its peak to nothing.</summary>
        public float CubePopShrinkSeconds => cubePopShrinkSeconds;

        /// <summary>Debris squares thrown by a Cube pop.</summary>
        public int DebrisCount => debrisCount;

        /// <summary>Debris square side, in Cells.</summary>
        public float DebrisSizeCells => debrisSizeCells;

        /// <summary>How far debris flies from the Cell centre, in Cells.</summary>
        public float DebrisDistanceCells => debrisDistanceCells;

        /// <summary>Seconds debris flies and fades.</summary>
        public float DebrisSeconds => debrisSeconds;

        /// <summary>Seconds a refilled Cube takes to scale from 0 to full when its flight from the Pipe lands.</summary>
        public float RefillPopInSeconds => refillPopInSeconds;

        /// <summary>Scale added at the peak of an element's hit squash (Hard Pixel, Door, Snake).</summary>
        public float ElementHitPunch => elementHitPunch;

        /// <summary>Seconds an element's hit squash lasts.</summary>
        public float ElementHitPunchSeconds => elementHitPunchSeconds;

        /// <summary>Debris squares thrown by an element hit.</summary>
        public int ElementDebrisCount => elementDebrisCount;

        /// <summary>The Bot's scale (across, toward the Board) at the peak of its launch stretch.</summary>
        public Vector2 LaunchStretch => launchStretch;

        /// <summary>Seconds of the launch stretch.</summary>
        public float LaunchStretchSeconds => launchStretchSeconds;

        /// <summary>The Bot's scale (across, toward the Board) at the bottom of its squash on landing on a Tray or in a Slot.</summary>
        public Vector2 LandSquash => landSquash;

        /// <summary>Seconds the Bot takes to squash.</summary>
        public float LandSquashSeconds => landSquashSeconds;

        /// <summary>Seconds the Bot takes to settle from the squash back to its shape.</summary>
        public float SettleSeconds => settleSeconds;

        /// <summary>Height a parking Bot drops from into its Slot, in Slot Bot sizes.</summary>
        public float SlotDropDistance => slotDropDistance;

        /// <summary>Seconds of the drop into the Slot.</summary>
        public float SlotDropSeconds => slotDropSeconds;

        /// <summary>Seconds a spent Bot takes to shrink to nothing.</summary>
        public float VanishSeconds => vanishSeconds;

        /// <summary>Seconds the vanish puff expands and fades.</summary>
        public float VanishPuffSeconds => vanishPuffSeconds;

        /// <summary>Final puff diameter, in Bot sizes.</summary>
        public float VanishPuffScale => vanishPuffScale;

        /// <summary>The vanish puff's starting diameter as a share of its final one; it eases out to all of it (R3, Module 30).</summary>
        public float VanishPuffStartFraction => vanishPuffStartFraction;

        /// <summary>Colour and starting opacity of the vanish puff.</summary>
        public Color VanishPuffColor => vanishPuffColor;

        /// <summary>Opacity of the antenna LED glow on a Conveyor Bot between shots.</summary>
        public float LedGlowAlpha => ledGlowAlpha;

        /// <summary>LED halo diameter, in Bot sizes.</summary>
        public float LedGlowSizeBots => ledGlowSizeBots;

        /// <summary>Colour of each LED's bright core, near white.</summary>
        public Color LedCoreColor => ledCoreColor;

        /// <summary>LED core diameter as a share of its halo's.</summary>
        public float LedCoreFraction => ledCoreFraction;

        /// <summary>Opacity of the LED glow at the start of a shot's pulse.</summary>
        public float LedPulseAlpha => ledPulseAlpha;

        /// <summary>LED glow size multiplier at the start of a shot's pulse.</summary>
        public float LedPulseScale => ledPulseScale;

        /// <summary>Seconds a shot's LED pulse takes to fade back.</summary>
        public float LedPulseSeconds => ledPulseSeconds;

        /// <summary>Seconds a Queue Bot takes to slide up to its new row when its column advances.</summary>
        public float QueueShiftSeconds => queueShiftSeconds;

        /// <summary>
        /// Longest the Won or Lost overlay waits for the last projectiles and pops
        /// to finish after the level ends (view only; the simulation's result is
        /// unchanged). 0 shows it at once.
        /// </summary>
        public float WinRevealMaxDelaySeconds => winRevealMaxDelaySeconds;

        /// <summary>Seconds a broken Ice Block's shards fly apart, spin and fade (IceBroken).</summary>
        public float IceShatterSeconds => iceShatterSeconds;

        /// <summary>Columns of the grid the Ice sprite is cut into for its shards.</summary>
        public int IceShardColumns => iceShardColumns;

        /// <summary>Rows of the grid the Ice sprite is cut into for its shards.</summary>
        public int IceShardRows => iceShardRows;

        /// <summary>How far each shard flies out from the block centre, in Cells.</summary>
        public float IceShardDistanceCells => iceShardDistanceCells;

        /// <summary>How far each shard turns over the shatter, in degrees (alternating direction).</summary>
        public float IceShardSpinDegrees => iceShardSpinDegrees;

        /// <summary>Shard sprites built into each pooled shatter; columns x rows may not exceed it.</summary>
        public int MaxIceShards => maxIceShards;

        /// <summary>Ice shatters playing at once; beyond it the slab just disappears. A Plank's break shares the pool.</summary>
        public int IceShatterPoolCap => iceShatterPoolCap;

        /// <summary>Seconds a broken Plank's pieces fly apart, spin and fade (PlankBroken, Module 25); the Ice shard grid and spread.</summary>
        public float PlankShatterSeconds => plankShatterSeconds;

        /// <summary>How much the Plank swells when a Hammer lands on it (PlankCountChanged), as a fraction of its size.</summary>
        public float PlankLandPunch => plankLandPunch;

        /// <summary>Seconds of the Plank's swell and return when a Hammer lands.</summary>
        public float PlankLandPunchSeconds => plankLandPunchSeconds;

        /// <summary>Degrees a Hammer turns over its whole flight to the Plank (HammerLaunched to landing).</summary>
        public float HammerFlightSpinDegrees => hammerFlightSpinDegrees;

        /// <summary>Glow copies trailing a flying Key; 0 draws no trail.</summary>
        public int KeyTrailCount => keyTrailCount;

        /// <summary>Trail sprites built into each Key; KeyTrailCount may not exceed it.</summary>
        public int MaxKeyTrail => maxKeyTrail;

        /// <summary>How far back along the flight each trail copy sits, as a share of the whole flight.</summary>
        public float KeyTrailSpacing => keyTrailSpacing;

        /// <summary>Trail copy size as a share of the Key's size at that point.</summary>
        public float KeyTrailSizeFraction => keyTrailSizeFraction;

        /// <summary>Colour and opacity of the first trail copy; later ones fade.</summary>
        public Color KeyTrailColor => keyTrailColor;

        /// <summary>Seconds the opened Lock punches, opens its shackle and fades (LockOpened).</summary>
        public float LockOpenSeconds => lockOpenSeconds;

        /// <summary>Scale added to the Lock at the peak of its punch.</summary>
        public float LockOpenPunch => lockOpenPunch;

        /// <summary>How far the shackle lifts as it opens, as a share of the Lock's size.</summary>
        public float LockShackleLift => lockShackleLift;

        /// <summary>How far the shackle turns as it opens, in degrees.</summary>
        public float LockShackleTurnDegrees => lockShackleTurnDegrees;

        /// <summary>Lock-open effects at once; beyond it a Lock just disappears.</summary>
        public int LockOpenPoolCap => lockOpenPoolCap;

        /// <summary>Seconds a Surprise Cube takes to flip and show its Colour (SurpriseRevealed).</summary>
        public float SurpriseFlipSeconds => surpriseFlipSeconds;

        /// <summary>Seconds a Pipe takes to fade from the flash colour to its new stage Colour (PipeStageChanged, D47).</summary>
        public float PipeStageFlashSeconds => pipeStageFlashSeconds;

        /// <summary>The colour a Pipe flashes to when its stage Colour changes.</summary>
        public Color PipeStageFlashColor => pipeStageFlashColor;

        /// <summary>Scale added to the Pipe at the peak of its stage-change punch.</summary>
        public float PipeStagePunch => pipeStagePunch;

        /// <summary>Seconds a Door bar takes to ease into its new length once its projectile lands.</summary>
        public float DoorRetractSeconds => doorRetractSeconds;

        /// <summary>Seconds a Snake head takes to ease to its new Cell once its projectile lands.</summary>
        public float SnakeRetractSeconds => snakeRetractSeconds;

        /// <summary>Seconds the Finale's light wave takes to run once around the track.</summary>
        public float FinaleWaveSeconds => finaleWaveSeconds;

        /// <summary>Half width of the light wave, as a share of the lap.</summary>
        public float FinaleWaveWidth => finaleWaveWidth;

        /// <summary>The colour chevrons brighten to as the wave passes.</summary>
        public Color FinaleWaveColor => finaleWaveColor;

        /// <summary>Seconds the camera takes to ease into or out of its Super Shooter pull-back.</summary>
        public float CameraPullSeconds => cameraPullSeconds;

        /// <summary>Seconds of the whole Super bot flight (D84); launch, sweep and exit must add up to it.</summary>
        public float SuperBotTotalSeconds => superBotTotalSeconds;

        /// <summary>Seconds the Super bot rises from the launcher to the start of its first pass.</summary>
        public float SuperBotLaunchSeconds => superBotLaunchSeconds;

        /// <summary>Seconds of every pass and turn together; fixed, so a large board does not lengthen the flight.</summary>
        public float SuperBotSweepSeconds => superBotSweepSeconds;

        /// <summary>Seconds the Super bot takes to leave through the top; the Color's Shooters change as it starts.</summary>
        public float SuperBotExitSeconds => superBotExitSeconds;

        /// <summary>Seconds of one turn between passes, before <see cref="SuperBotMaxTurnShare"/> caps it.</summary>
        public float SuperBotTurnSeconds => superBotTurnSeconds;

        /// <summary>The largest share of the sweep all turns together may take.</summary>
        public float SuperBotMaxTurnShare => superBotMaxTurnShare;

        /// <summary>The most passes of a sweep; more rows are grouped into this many bands of neighbouring rows.</summary>
        public int SuperBotMaxPasses => superBotMaxPasses;

        /// <summary>Seconds a Super bot shot flies to its Cube; at most the exit, so every pop ends inside the flight.</summary>
        public float SuperBotShotSeconds => superBotShotSeconds;

        /// <summary>How far above a pass row's centre the Super bot flies, in Cells.</summary>
        public float SuperBotHeightCells => superBotHeightCells;

        /// <summary>How far past the board edge a turn bulges, in Cells.</summary>
        public float SuperBotTurnBulgeCells => superBotTurnBulgeCells;

        /// <summary>How far the exit drifts in the last pass's direction, in Cells.</summary>
        public float SuperBotExitDriftCells => superBotExitDriftCells;

        /// <summary>How far the Super bot leans toward its motion, in degrees.</summary>
        public float SuperBotTiltDegrees => superBotTiltDegrees;

        /// <summary>The Super bot's size, in Queue Bot sizes.</summary>
        public float SuperBotSizeScale => superBotSizeScale;

        /// <summary>Peak stretch of the launch: the bot is (1 - this) wide and (1 + this) tall mid-rise.</summary>
        public float SuperBotSquash => superBotSquash;

        /// <summary>Added to the launcher, the bottom centre of the Conveyor, in world units.</summary>
        public Vector2 SuperBotLauncherOffset => superBotLauncherOffset;

        /// <summary>
        /// The most flight time one frame may advance: after a hidden tab or a lost focus the flight resumes where it
        /// was instead of jumping ahead.
        /// </summary>
        public float SuperBotMaxFrameSeconds => superBotMaxFrameSeconds;

        /// <summary>Most shot sounds per second of flight; shots beyond it fly silently.</summary>
        public float SuperBotShotSoundsPerSecond => superBotShotSoundsPerSecond;

        /// <summary>Most pop sounds per second of flight; pops beyond it are silent.</summary>
        public float SuperBotPopSoundsPerSecond => superBotPopSoundsPerSecond;

        /// <summary>The fixed pitch sequence of the shot and pop sounds, indexed by shot number (no random pitch).</summary>
        public IReadOnlyList<float> SuperBotPitchSteps => superBotPitchSteps;

        /// <summary>
        /// Super bot shots built when the Game scene starts; when more are in flight at once the oldest lands at once
        /// and is reused. The default covers the measured peak of every shipped level (114, dev_big40).
        /// </summary>
        public int SuperShotPoolSize => superShotPoolSize;

        /// <summary>The flight's numbers for the engine-free path and shot schedule (Module 49).</summary>
        public UI.SuperBotTiming SuperBotTiming => new UI.SuperBotTiming(
            superBotLaunchSeconds, superBotSweepSeconds, superBotExitSeconds, superBotTurnSeconds, superBotMaxTurnShare, superBotMaxPasses,
            superBotShotSeconds, superBotHeightCells, superBotTurnBulgeCells, superBotExitDriftCells, superBotTiltDegrees, superBotSquash);

        /// <summary>Seconds of one pulse of the Slots-full warning.</summary>
        public float SlotWarnPulseSeconds => slotWarnPulseSeconds;

        /// <summary>The red the Slot frames pulse to while the Slots are full.</summary>
        public Color SlotWarnColor => slotWarnColor;

        /// <summary>The weakest the red gets between pulses (0 white, 1 full red).</summary>
        public float SlotWarnMinMix => slotWarnMinMix;

        /// <summary>Seconds a Tube's next Shooter takes to rise out of the pocket.</summary>
        public float TubeRiseSeconds => tubeRiseSeconds;

        /// <summary>How far the rising Shooter overshoots its place before settling, in Bot sizes.</summary>
        public float TubeRiseOvershoot => tubeRiseOvershoot;

        /// <summary>Seconds the Add Tray flight takes from the booster button to the Gate stack.</summary>
        public float AddTrayFlySeconds => addTrayFlySeconds;

        /// <summary>Height of the Add Tray flight's arc above the straight line, in world units.</summary>
        public float AddTrayArcHeight => addTrayArcHeight;

        /// <summary>The flying Tray's scale at mid-flight.</summary>
        public float AddTrayFlyPeakScale => addTrayFlyPeakScale;

        /// <summary>The top gate Tray's scale (across, up) at the bottom of its landing squash.</summary>
        public Vector2 AddTrayLandSquash => addTrayLandSquash;

        /// <summary>Seconds the top gate Tray squashes and settles when the flight lands.</summary>
        public float AddTrayLandSeconds => addTrayLandSeconds;

        /// <summary>Scale added to the tray counter at the peak of its landing punch.</summary>
        public float TrayCounterPunch => trayCounterPunch;

        /// <summary>Seconds of the tray counter's punch.</summary>
        public float TrayCounterPunchSeconds => trayCounterPunchSeconds;

        /// <summary>Longest the counter keeps showing the old Tray count after Add Tray (view only).</summary>
        public float AddTrayCounterMaxDelaySeconds => addTrayCounterMaxDelaySeconds;

        /// <summary>Tray flights at once; beyond it the counter updates without one.</summary>
        public int TrayFlightPoolCap => trayFlightPoolCap;

        /// <summary>Projectiles in flight at once; beyond it a shot lands without one.</summary>
        public int ProjectilePoolCap => projectilePoolCap;

        /// <summary>Pops (Cube pop with debris, or element-hit debris) at once; beyond it the pop is skipped.</summary>
        public int PopPoolCap => popPoolCap;

        /// <summary>Vanish puffs at once; beyond it the puff is skipped.</summary>
        public int PuffPoolCap => puffPoolCap;

        /// <summary>Debris sprites built into each pooled pop; the debris counts may not exceed it.</summary>
        public int MaxDebrisPerPop => maxDebrisPerPop;

        /// <summary>Tweeners DOTween keeps room for, set at start so it never grows during play.</summary>
        public int TweenCapacity => tweenCapacity;

        /// <summary>Seconds one shot's kick on its Bot lasts: the longest of the recoil, muzzle flash and LED pulse.</summary>
        public float ShotKickSeconds => Mathf.Max(botRecoilSeconds, Mathf.Max(muzzleFlashSeconds, ledPulseSeconds));

        /// <summary>
        /// Seconds the view-side belt speed takes to reach a new simulation speed (Finale) or to stop (Won or
        /// Lost); MECHANICS 8 default. Bots always keep their simulation positions.
        /// </summary>
        public float BeltSpeedTweenSeconds => beltSpeedTweenSeconds;

        /// <summary>Seconds a refilled Cube takes to fly from its Pipe's hole to its Cell after CubeRefilled.</summary>
        public float PipeRefillFlightSeconds => pipeRefillFlightSeconds;

        /// <summary>Seconds a shuffled Queue Bot takes to move to its new cell.</summary>
        public float ShuffleLerpSeconds => shuffleLerpSeconds;

        /// <summary>Seconds of the shake on a refused Hand pick or colour pick.</summary>
        public float RejectShakeSeconds => rejectShakeSeconds;

        /// <summary>Period of the pickable-entry outline pulse in Hand mode.</summary>
        public float HandPulsePeriodSeconds => handPulsePeriodSeconds;

        /// <summary>Seconds a Shooter Tube's pocket and count take to fade out once the last Shooter is out.</summary>
        public float TubeFadeSeconds => tubeFadeSeconds;

        /// <summary>Seconds a discarded Key takes to fade out.</summary>
        public float KeyFadeSeconds => keyFadeSeconds;

        /// <summary>
        /// Seconds the win or loss overlay stays up before development autoplay restarts the level and keeps
        /// playing (Module 24 plan answer).
        /// </summary>
        public float AutoRestartDelaySeconds => autoRestartDelaySeconds;

        /// <summary>Seconds a pop lasts: the Cube's grow and shrink, or the debris flight if that is longer.</summary>
        public float PopSeconds => Mathf.Max(cubePopGrowSeconds + cubePopShrinkSeconds, debrisSeconds);

        /// <summary>Seconds of a launch: stretch, squash, settle.</summary>
        public float LaunchSeconds => launchStretchSeconds + landSquashSeconds + settleSeconds;

        /// <summary>Seconds of a landing in a Slot: drop, squash, settle.</summary>
        public float ParkSeconds => slotDropSeconds + landSquashSeconds + settleSeconds;

        /// <summary>
        /// Share of an Ice, Plank or Pipe's width a count may take (Module 28); a three-digit count is limited by it.
        /// Hard Pixels use <see cref="HardPixelCountWidthFraction"/>.
        /// </summary>
        public float CountBoxWidthFraction => countBoxWidthFraction;

        /// <summary>
        /// Share of an Ice, Plank or Pipe's height a count's digits may take (Module 28); a one-digit count is limited
        /// by it. Hard Pixels use <see cref="HardPixelCountHeightFraction"/>.
        /// </summary>
        public float CountBoxHeightFraction => countBoxHeightFraction;

        /// <summary>
        /// Share of a Hard Pixel's width its outlined count may take (Module 28 follow-ups). A Hard Pixel count has
        /// no floor: it scales with its element and never reaches past it.
        /// </summary>
        public float HardPixelCountWidthFraction => hardPixelCountWidthFraction;

        /// <summary>Share of a Hard Pixel's height its outlined count may take (Module 28 follow-ups).</summary>
        public float HardPixelCountHeightFraction => hardPixelCountHeightFraction;

        /// <summary>
        /// The Level Editor warns about a Hard Pixel whose count's digits would be shorter than this, in world units
        /// (Module 28 third follow-up); the game still draws the count at its proportional size.
        /// </summary>
        public float HardPixelCountWarnMinWorldHeight => hardPixelCountWarnMinWorldHeight;

        /// <summary>
        /// Width of a Hard Pixel's dark edge on each side, in Cells, inside its own Cells, so it reads against Cubes
        /// of its own Colour (Module 28 third follow-up).
        /// </summary>
        public float HardPixelEdgeWidthFraction => hardPixelEdgeWidthFraction;

        /// <summary>How much darker a Hard Pixel's edge is than its Colour: 0 is the Colour itself, 1 is black.</summary>
        public float HardPixelEdgeDarkness => hardPixelEdgeDarkness;

        /// <summary>
        /// Smallest digit height of an Ice, Plank or Pipe count, in world units (Module 28). At this floor the count
        /// may extend past its element (the Level Editor warns); a Door housing's count that would need less is
        /// hidden. Hard Pixel counts have no floor.
        /// </summary>
        public float CountMinWorldHeight => countMinWorldHeight;

        /// <summary>
        /// The count ceiling (Module 30): no Pipe, Hard Pixel, Ice, Plank or Door housing count is taller than the
        /// count of the same digits on an element of this many Cells square of the same Board. At least 1.
        /// </summary>
        public int CountMaxElementCells => countMaxElementCells;

        /// <summary>
        /// Where a link connector's bolt sits outside each Bot's body, in bolt sizes (R3, Module 30); the bolts show
        /// only while the gap between the Bots leaves room for both.
        /// </summary>
        public float LinkBoltReachFraction => linkBoltReachFraction;

        /// <summary>Outline width of the shared count material, in TMP shader units (0..1 of the SDF spread).</summary>
        public float CountOutlineWidth => countOutlineWidth;

        /// <summary>Outline colour of the shared count material.</summary>
        public Color CountOutlineColor => countOutlineColor;

        /// <summary>A Key's longest side on the Board and in flight, in Cells (Module 28).</summary>
        public float KeyCellScale => keyCellScale;

        /// <summary>Smallest longest side of a Key on the Board and in flight, in world units.</summary>
        public float KeyMinWorldSize => keyMinWorldSize;

        /// <summary>The "?" mark's size in Cells; 1 is the mark as drawn on its own Cell before Module 28.</summary>
        public float SurpriseCellScale => surpriseCellScale;

        /// <summary>The "?" mark is never drawn smaller than on a Cell of this many world units.</summary>
        public float SurpriseMinWorldSize => surpriseMinWorldSize;

        /// <summary>Smallest length of a Snake's head and longest side of its nest, in world units.</summary>
        public float SnakeMarkMinWorldSize => snakeMarkMinWorldSize;

        /// <summary>A Door housing's side as a multiple of its bar's thickness (Module 28 second follow-up).</summary>
        public float DoorHousingBarScale => doorHousingBarScale;

        /// <summary>
        /// Width of the dark edge around a Door's bar and housing on each side, as a fraction of the bar's
        /// thickness, so the bar reads against Cubes of its own Colour (Module 28 follow-up).
        /// </summary>
        public float DoorEdgeWidthFraction => doorEdgeWidthFraction;

        /// <summary>How much darker the Door's edge is than its Colour: 0 is the Colour itself, 1 is black.</summary>
        public float DoorEdgeDarkness => doorEdgeDarkness;

        /// <summary>
        /// Share of a Door housing's side its count may take in width and height: the housing's round face.
        /// A count that would be shorter than countMinWorldHeight there is hidden; the bar's length shows progress.
        /// </summary>
        public float DoorHousingCountFraction => doorHousingCountFraction;

        /// <summary>
        /// A Door bar's thickness across its length, in Cells; above 1 the bar, centred on its line, covers part of
        /// the neighbouring Cell rows (the Level Editor warns when they are not empty).
        /// </summary>
        public float DoorBarCellFraction => doorBarCellFraction;

        /// <summary>Smallest Door bar thickness, in world units.</summary>
        public float DoorBarMinWorldThickness => doorBarMinWorldThickness;

        /// <summary>
        /// Every value that would break an effect: durations and sizes that are
        /// not positive, opacities outside 0..1, counts outside 0..MaxDebrisPerPop,
        /// caps below 1. Empty when the asset is usable.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            Positive(errors, nameof(projectileSeconds), projectileSeconds);
            Positive(errors, nameof(projectileSizeCells), projectileSizeCells);
            NotNegative(errors, nameof(projectileMinWorldSize), projectileMinWorldSize);
            Unit(errors, nameof(projectileAlpha), projectileAlpha);
            Unit(errors, nameof(projectileCoreColor) + ".a", projectileCoreColor.a);
            Positive(errors, nameof(projectileCoreFraction), projectileCoreFraction);
            NotNegative(errors, nameof(projectileTrailLength), projectileTrailLength);
            CountWithin(errors, nameof(projectileTrailCount), projectileTrailCount, nameof(maxProjectileTrail), maxProjectileTrail);
            Positive(errors, nameof(projectileTrailEndScale), projectileTrailEndScale);
            NotNegative(errors, nameof(maxProjectileTrail), maxProjectileTrail);
            Unit(errors, nameof(haloMinSaturation), haloMinSaturation);
            Positive(errors, nameof(muzzleFlashSeconds), muzzleFlashSeconds);
            Positive(errors, nameof(muzzleFlashSizeBots), muzzleFlashSizeBots);
            Unit(errors, nameof(muzzleFlashAlpha), muzzleFlashAlpha);
            NotNegative(errors, nameof(botRecoilDistance), botRecoilDistance);
            Positive(errors, nameof(botRecoilSeconds), botRecoilSeconds);
            Unit(errors, nameof(glowLighten), glowLighten);
            Positive(errors, nameof(cubePopScale), cubePopScale);
            Positive(errors, nameof(cubePopGrowSeconds), cubePopGrowSeconds);
            Positive(errors, nameof(cubePopShrinkSeconds), cubePopShrinkSeconds);
            Count(errors, nameof(debrisCount), debrisCount, maxDebrisPerPop);
            Positive(errors, nameof(debrisSizeCells), debrisSizeCells);
            NotNegative(errors, nameof(debrisDistanceCells), debrisDistanceCells);
            Positive(errors, nameof(debrisSeconds), debrisSeconds);
            Positive(errors, nameof(refillPopInSeconds), refillPopInSeconds);
            NotNegative(errors, nameof(elementHitPunch), elementHitPunch);
            Positive(errors, nameof(elementHitPunchSeconds), elementHitPunchSeconds);
            Count(errors, nameof(elementDebrisCount), elementDebrisCount, maxDebrisPerPop);
            Positive(errors, nameof(launchStretch) + ".x", launchStretch.x);
            Positive(errors, nameof(launchStretch) + ".y", launchStretch.y);
            Positive(errors, nameof(launchStretchSeconds), launchStretchSeconds);
            Positive(errors, nameof(landSquash) + ".x", landSquash.x);
            Positive(errors, nameof(landSquash) + ".y", landSquash.y);
            Positive(errors, nameof(landSquashSeconds), landSquashSeconds);
            Positive(errors, nameof(settleSeconds), settleSeconds);
            NotNegative(errors, nameof(slotDropDistance), slotDropDistance);
            Positive(errors, nameof(slotDropSeconds), slotDropSeconds);
            Positive(errors, nameof(vanishSeconds), vanishSeconds);
            Positive(errors, nameof(vanishPuffSeconds), vanishPuffSeconds);
            Positive(errors, nameof(vanishPuffScale), vanishPuffScale);
            Unit(errors, nameof(vanishPuffStartFraction), vanishPuffStartFraction);
            Unit(errors, nameof(vanishPuffColor) + ".a", vanishPuffColor.a);
            Unit(errors, nameof(ledGlowAlpha), ledGlowAlpha);
            Positive(errors, nameof(ledGlowSizeBots), ledGlowSizeBots);
            Unit(errors, nameof(ledCoreColor) + ".a", ledCoreColor.a);
            Positive(errors, nameof(ledCoreFraction), ledCoreFraction);
            Unit(errors, nameof(ledPulseAlpha), ledPulseAlpha);
            Positive(errors, nameof(ledPulseScale), ledPulseScale);
            Positive(errors, nameof(ledPulseSeconds), ledPulseSeconds);
            Positive(errors, nameof(queueShiftSeconds), queueShiftSeconds);
            NotNegative(errors, nameof(winRevealMaxDelaySeconds), winRevealMaxDelaySeconds);
            Positive(errors, nameof(iceShatterSeconds), iceShatterSeconds);
            AtLeastOne(errors, nameof(iceShardColumns), iceShardColumns);
            AtLeastOne(errors, nameof(iceShardRows), iceShardRows);
            CountWithin(errors, "iceShardColumns x iceShardRows", iceShardColumns * iceShardRows, nameof(maxIceShards), maxIceShards);
            NotNegative(errors, nameof(iceShardDistanceCells), iceShardDistanceCells);
            AtLeastOne(errors, nameof(iceShatterPoolCap), iceShatterPoolCap);
            Positive(errors, nameof(plankShatterSeconds), plankShatterSeconds);
            NotNegative(errors, nameof(plankLandPunch), plankLandPunch);
            Positive(errors, nameof(plankLandPunchSeconds), plankLandPunchSeconds);
            CountWithin(errors, nameof(keyTrailCount), keyTrailCount, nameof(maxKeyTrail), maxKeyTrail);
            Positive(errors, nameof(keyTrailSpacing), keyTrailSpacing);
            Positive(errors, nameof(keyTrailSizeFraction), keyTrailSizeFraction);
            Unit(errors, nameof(keyTrailColor) + ".a", keyTrailColor.a);
            Positive(errors, nameof(lockOpenSeconds), lockOpenSeconds);
            NotNegative(errors, nameof(lockOpenPunch), lockOpenPunch);
            NotNegative(errors, nameof(lockShackleLift), lockShackleLift);
            AtLeastOne(errors, nameof(lockOpenPoolCap), lockOpenPoolCap);
            Positive(errors, nameof(surpriseFlipSeconds), surpriseFlipSeconds);
            Positive(errors, nameof(pipeStageFlashSeconds), pipeStageFlashSeconds);
            NotNegative(errors, nameof(pipeStagePunch), pipeStagePunch);
            Positive(errors, nameof(doorRetractSeconds), doorRetractSeconds);
            Positive(errors, nameof(snakeRetractSeconds), snakeRetractSeconds);
            Positive(errors, nameof(finaleWaveSeconds), finaleWaveSeconds);
            Positive(errors, nameof(finaleWaveWidth), finaleWaveWidth);
            Positive(errors, nameof(cameraPullSeconds), cameraPullSeconds);
            ValidateSuperBot(errors);
            Positive(errors, nameof(slotWarnPulseSeconds), slotWarnPulseSeconds);
            Unit(errors, nameof(slotWarnMinMix), slotWarnMinMix);
            Positive(errors, nameof(tubeRiseSeconds), tubeRiseSeconds);
            NotNegative(errors, nameof(tubeRiseOvershoot), tubeRiseOvershoot);
            Positive(errors, nameof(addTrayFlySeconds), addTrayFlySeconds);
            NotNegative(errors, nameof(addTrayArcHeight), addTrayArcHeight);
            Positive(errors, nameof(addTrayFlyPeakScale), addTrayFlyPeakScale);
            Positive(errors, nameof(addTrayLandSquash) + ".x", addTrayLandSquash.x);
            Positive(errors, nameof(addTrayLandSquash) + ".y", addTrayLandSquash.y);
            Positive(errors, nameof(addTrayLandSeconds), addTrayLandSeconds);
            NotNegative(errors, nameof(trayCounterPunch), trayCounterPunch);
            Positive(errors, nameof(trayCounterPunchSeconds), trayCounterPunchSeconds);
            NotNegative(errors, nameof(addTrayCounterMaxDelaySeconds), addTrayCounterMaxDelaySeconds);
            AtLeastOne(errors, nameof(trayFlightPoolCap), trayFlightPoolCap);
            Positive(errors, nameof(beltSpeedTweenSeconds), beltSpeedTweenSeconds);
            Positive(errors, nameof(pipeRefillFlightSeconds), pipeRefillFlightSeconds);
            Positive(errors, nameof(shuffleLerpSeconds), shuffleLerpSeconds);
            Positive(errors, nameof(rejectShakeSeconds), rejectShakeSeconds);
            Positive(errors, nameof(handPulsePeriodSeconds), handPulsePeriodSeconds);
            Positive(errors, nameof(tubeFadeSeconds), tubeFadeSeconds);
            Positive(errors, nameof(keyFadeSeconds), keyFadeSeconds);
            NotNegative(errors, nameof(autoRestartDelaySeconds), autoRestartDelaySeconds);
            Fraction(errors, nameof(countBoxWidthFraction), countBoxWidthFraction);
            Fraction(errors, nameof(countBoxHeightFraction), countBoxHeightFraction);
            Positive(errors, nameof(countMinWorldHeight), countMinWorldHeight);
            AtLeastOne(errors, nameof(countMaxElementCells), countMaxElementCells);
            Fraction(errors, nameof(hardPixelCountWidthFraction), hardPixelCountWidthFraction);
            Fraction(errors, nameof(hardPixelCountHeightFraction), hardPixelCountHeightFraction);
            Positive(errors, nameof(hardPixelCountWarnMinWorldHeight), hardPixelCountWarnMinWorldHeight);
            BelowHalf(errors, nameof(hardPixelEdgeWidthFraction), hardPixelEdgeWidthFraction);
            Unit(errors, nameof(hardPixelEdgeDarkness), hardPixelEdgeDarkness);
            Unit(errors, nameof(countOutlineWidth), countOutlineWidth);
            Unit(errors, nameof(countOutlineColor) + ".a", countOutlineColor.a);
            Positive(errors, nameof(keyCellScale), keyCellScale);
            Positive(errors, nameof(keyMinWorldSize), keyMinWorldSize);
            Positive(errors, nameof(surpriseCellScale), surpriseCellScale);
            Positive(errors, nameof(surpriseMinWorldSize), surpriseMinWorldSize);
            Positive(errors, nameof(snakeMarkMinWorldSize), snakeMarkMinWorldSize);
            Positive(errors, nameof(doorHousingBarScale), doorHousingBarScale);
            Positive(errors, nameof(doorBarCellFraction), doorBarCellFraction);
            Positive(errors, nameof(doorBarMinWorldThickness), doorBarMinWorldThickness);
            Unit(errors, nameof(doorEdgeWidthFraction), doorEdgeWidthFraction);
            Unit(errors, nameof(doorEdgeDarkness), doorEdgeDarkness);
            Fraction(errors, nameof(doorHousingCountFraction), doorHousingCountFraction);
            NotNegative(errors, nameof(linkBoltReachFraction), linkBoltReachFraction);
            AtLeastOne(errors, nameof(projectilePoolCap), projectilePoolCap);
            AtLeastOne(errors, nameof(popPoolCap), popPoolCap);
            AtLeastOne(errors, nameof(puffPoolCap), puffPoolCap);
            AtLeastOne(errors, nameof(maxDebrisPerPop), maxDebrisPerPop);
            AtLeastOne(errors, nameof(tweenCapacity), tweenCapacity);
            return errors;
        }

        // Module 49: every time positive, the parts adding up to the total, shots landing before the flight ends.
        private void ValidateSuperBot(List<string> errors)
        {
            Positive(errors, nameof(superBotTotalSeconds), superBotTotalSeconds);
            Positive(errors, nameof(superBotLaunchSeconds), superBotLaunchSeconds);
            Positive(errors, nameof(superBotSweepSeconds), superBotSweepSeconds);
            Positive(errors, nameof(superBotExitSeconds), superBotExitSeconds);
            Positive(errors, nameof(superBotTurnSeconds), superBotTurnSeconds);
            Positive(errors, nameof(superBotShotSeconds), superBotShotSeconds);
            Positive(errors, nameof(superBotMaxFrameSeconds), superBotMaxFrameSeconds);
            var parts = superBotLaunchSeconds + superBotSweepSeconds + superBotExitSeconds;
            if (!(Mathf.Abs(parts - superBotTotalSeconds) <= SuperBotTotalTolerance))
            {
                errors.Add(
                    $"superBotLaunchSeconds + superBotSweepSeconds + superBotExitSeconds must equal {nameof(superBotTotalSeconds)} " +
                    $"{superBotTotalSeconds} (is {parts}).");
            }

            if (!(superBotShotSeconds <= superBotExitSeconds))
            {
                errors.Add($"{nameof(superBotShotSeconds)} must not exceed {nameof(superBotExitSeconds)} {superBotExitSeconds} (is {superBotShotSeconds}).");
            }

            if (!(superBotMaxTurnShare > 0f && superBotMaxTurnShare < 1f))
            {
                errors.Add($"{nameof(superBotMaxTurnShare)} must be above 0 and below 1 (is {superBotMaxTurnShare}).");
            }

            AtLeastOne(errors, nameof(superBotMaxPasses), superBotMaxPasses);
            NotNegative(errors, nameof(superBotHeightCells), superBotHeightCells);
            NotNegative(errors, nameof(superBotTurnBulgeCells), superBotTurnBulgeCells);
            NotNegative(errors, nameof(superBotExitDriftCells), superBotExitDriftCells);
            NotNegative(errors, nameof(superBotTiltDegrees), superBotTiltDegrees);
            Positive(errors, nameof(superBotSizeScale), superBotSizeScale);
            if (!(superBotSquash >= 0f && superBotSquash < 1f))
            {
                errors.Add($"{nameof(superBotSquash)} must be at least 0 and below 1 (is {superBotSquash}).");
            }

            Positive(errors, nameof(superBotShotSoundsPerSecond), superBotShotSoundsPerSecond);
            Positive(errors, nameof(superBotPopSoundsPerSecond), superBotPopSoundsPerSecond);
            if (superBotPitchSteps == null || superBotPitchSteps.Length == 0)
            {
                errors.Add($"{nameof(superBotPitchSteps)} must hold at least one step.");
            }
            else
            {
                for (var i = 0; i < superBotPitchSteps.Length; i++)
                {
                    var step = superBotPitchSteps[i];
                    if (!(step > 0f && step <= SuperBotMaxPitch))
                    {
                        errors.Add($"{nameof(superBotPitchSteps)}[{i}] must be above 0 and at most {SuperBotMaxPitch} (is {step}).");
                    }
                }
            }

            AtLeastOne(errors, nameof(superShotPoolSize), superShotPoolSize);
        }

        private static void Positive(List<string> errors, string name, float value)
        {
            if (!(value > 0f))
            {
                errors.Add($"{name} must be above 0 (is {value}).");
            }
        }

        private static void NotNegative(List<string> errors, string name, float value)
        {
            if (!(value >= 0f))
            {
                errors.Add($"{name} must not be negative (is {value}).");
            }
        }

        private static void Unit(List<string> errors, string name, float value)
        {
            if (!(value >= 0f && value <= 1f))
            {
                errors.Add($"{name} must be between 0 and 1 (is {value}).");
            }
        }

        // An inset on each side of a Cell: two of them must leave something between.
        private static void BelowHalf(List<string> errors, string name, float value)
        {
            if (!(value >= 0f && value < 0.5f))
            {
                errors.Add($"{name} must be at least 0 and below 0.5 (is {value}).");
            }
        }

        private static void Fraction(List<string> errors, string name, float value)
        {
            if (!(value > 0f && value <= 1f))
            {
                errors.Add($"{name} must be above 0 and at most 1 (is {value}).");
            }
        }

        private static void Count(List<string> errors, string name, int value, int cap) =>
            CountWithin(errors, name, value, nameof(maxDebrisPerPop), cap);

        private static void CountWithin(List<string> errors, string name, int value, string capName, int cap)
        {
            if (value < 0 || value > cap)
            {
                errors.Add($"{name} must be between 0 and {capName} {cap} (is {value}).");
            }
        }

        private static void AtLeastOne(List<string> errors, string name, int value)
        {
            if (value < 1)
            {
                errors.Add($"{name} must be at least 1 (is {value}).");
            }
        }
    }
}
