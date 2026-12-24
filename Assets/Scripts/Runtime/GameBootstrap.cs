using System;
using LoopBlast.Core;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The only object in the Game scene. Loads the level and configuration,
    /// builds the whole view from code, and owns the simulation driver and the
    /// restart cycle. Per frame: read the tap and turn it into a
    /// SimInput (boosters through GameView, which owns their counts), step the
    /// simulation, animate and refresh the continuous view.
    /// In a Development Build (or the Editor on request) it starts on the level
    /// list instead; each level is built under its own "Game" object and torn
    /// down by destroying it when the player returns to the list.
    /// Module 23: it owns the SoundPlayer, which outlives every level, plays
    /// the button cues, stops the effects on restart and on the way back to
    /// the list, starts the music (on WebGL at the first tap) and pauses audio
    /// with the application on Android.
    /// Module 24: in development builds and the Editor it also owns the FPS
    /// readout and Auto (shown per <see cref="PerfTools"/>). While
    /// Auto is on, <see cref="AutoplayRule"/> picks an ordinary SimInput each
    /// tick and it goes through the same driver call as a tap; a Won or Lost
    /// level restarts after its overlay has shown for
    /// <see cref="EffectsConfig.AutoRestartDelaySeconds"/> and Auto stays on. A tap on
    /// Auto, the player's restart and the way back to the list turn it off.
    /// Module 27: Levels and Auto live in one <see cref="DevMenuView"/>. The
    /// screen layout (<see cref="ScreenLayout"/>) is computed at level start and
    /// again whenever the screen size or safe area changes, found by comparing
    /// cached values each frame; a relayout moves views only and never touches
    /// the simulation. Development builds log the screen size and safe area each
    /// time, for reading in a phone browser's console.
    /// Module 31: Awake sets up the assets and Start starts the run, so the Menu
    /// scene's app root can <see cref="Attach"/> in between (it is told of the
    /// loaded scene after Awake and before Start). Attached, a campaign level
    /// reports its result to the <see cref="ILevelHost"/> (the win at the Won
    /// event, the loss at the result's Retry or Map) and Auto is not offered;
    /// the level list runs offer Map to return. Not attached (Play Level..., the
    /// smoke test, Play in Game.unity), it runs as before with an in-memory
    /// MetaSession that only gives the tier. The tier tints the level UI; the
    /// saved mute setting is applied at start and saved on every toggle.
    /// Module 32: hosted, it uses the app root's SoundPlayer (music runs on
    /// across the scene change) and only builds its own when it runs alone. The
    /// HUD's pause button and Escape open the pause panel; any open dialog of
    /// <see cref="LevelDialogs"/> pauses the level: no tick runs, the frame clock
    /// banks nothing, GameView's own animations are not advanced and its tweens
    /// are paused; the screen layout and real-time timers keep going. Campaign
    /// levels take their boosters from the inventory (the green "+" at 0 opens
    /// Booster purchase); level list runs, direct starts and the Dev boosters
    /// toggle use the D34 development counts. A level that fails to load is
    /// handed to the host, which cancels the attempt without a loss.
    /// Module 33: on a campaign level the result opens the result flow in
    /// <see cref="LevelDialogs"/>: the win screen (x2 from the WinAdDouble level), or
    /// the continue offer ("Out of space" always, "Locked" only while a front-row
    /// Lock can open, SimState.CanContinueStall), whose Continue resumes the
    /// simulation through <see cref="SimDriver.Continue"/>; declining goes through
    /// the single loss warning (skipped when nothing would be lost) to the Defeated
    /// card. The pause panel's Restart and Return go through the same warning. A
    /// level list run without Auto gets a free continue offer and otherwise the old
    /// overlay; a direct run and Auto keep the overlay.
    /// Module 35: on a campaign level each start and restart opens the level's
    /// unseen New Feature and booster intro cards (dialogs, so they hold the
    /// level), then its forced tutorial steps. Gameplay taps pass
    /// <see cref="TutorialTapGate"/> (the pause button stays usable; any press but
    /// the one on a Tap step's target closes the step, D87); a Tap step
    /// holds the simulation through SimDriver.SetPaused while the view keeps
    /// animating; simulation events reach the steps through
    /// <see cref="TutorialEventTee"/>. After a booster card the hand rests on its
    /// button. Level list and direct runs teach nothing.
    /// Module 53: whatever goes wrong while a hosted level starts, the half-built level is torn down and the host told, so
    /// the player is back on the map; an open dialog forgets a held Hand-mode press; the volumes are saved whichever way
    /// the pause panel closes.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string GameRootName = "Game";

        [SerializeField] private SimConfig simConfig;
        [SerializeField] private string levelName = "level_001";
        [SerializeField] private Material spriteMaterial;
        [SerializeField] private GameplaySprites gameplaySprites;
        [SerializeField] private EffectsConfig effectsConfig;
        [SerializeField] private SoundConfig soundConfig;
        [SerializeField] private UiConfig uiConfig;
        [SerializeField] private UiIconSet uiIcons;
        [SerializeField] private UiKitSet uiKit;

        private SimConfigData config;
        private SpriteLibrary sprites;
        private SoundPlayer sound;
        private LevelData level;
        private Camera viewCamera;
        private Transform gameRoot;
        private GameView view;
        private SimDriver driver;
        private TapInput tapInput;

        // Module 31: set by the Menu scene's app root before Start; null when the scene runs on its own.
        private ILevelHost host;
        private LevelRequest request;
        private MetaSession localSession;
        private SettingsStore localSettings;
        private GameSettings settings;
        private bool isWinReported;

        // Module 32: whether this scene made the SoundPlayer (no host) and so updates and disposes it.
        private bool isSoundOwned;

        // Set when the pause panel left a campaign level: the host is unloading the scene, the level stays held.
        private bool isLeaving;

        // Module 50 device fixes: the page's hide count seen last (WebPage); a change opens the pause panel.
        private int seenPageHides;
        private LevelDialogs dialogs;
        private BoosterStripPresenter strip;

        // Module 35: the tutorial data (campaign runs only), the overlay built once per scene, and per level the event
        // tee, the forced steps, the intro cards and the booster hint.
        private TutorialScript tutorialScript;
        private TutorialOverlayView tutorialOverlay;
        private TutorialEventTee eventTee;
        private TutorialPresenter tutorial;
        private LevelIntroPresenter intro;
        private BoosterHintPresenter boosterHint;
        private int shownTutorialRevision = -1;
        private bool isHintShown;

        // Whether the view's tweens are held: by a dialog only, never by a tutorial hold (Module 35).
        private bool isEffectsPaused;

        // Null unless the level list is active; never created in a release build.
        private LevelPickerView picker;

        // All null in a release build: the development tools exist only when Debug.isDebugBuild.
        private DevMenuView devMenu;
        private FpsReadoutView fpsReadout;
        private AutoplayRule autoplay;
        private bool isAutoOn;
        private float autoRestartSeconds;

        // The screen the current layout was computed for (Module 27); compared each frame, no allocation.
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea;
        private ScreenLayout screenLayout = ScreenLayout.Reference;

        // Module 50: the run's mode, from the host's request; a Game scene started on its own runs as Development. Every
        // meta write below asks LevelModeRules about this mode, never the mode itself.
        private LevelMode Mode => host != null ? request.Mode : LevelMode.Development;

        // A level hosted by the map (campaign or free play): its result goes to the host as dialogs.
        private bool IsHosted => LevelModeRules.IsHostedResult(Mode);

        // The host is a MonoBehaviour (AppRoot); Unity's null check says whether it was destroyed already.
        private bool IsHostAlive => host is UnityEngine.Object hostObject ? hostObject != null : host != null;

        private void Awake()
        {
            try
            {
                // Module 50 device fixes: a Game scene started on its own watches the page too (the call is once per page).
                WebPage.Watch();
                seenPageHides = WebPage.HideCount;
                Initialize();
            }
            catch
            {
                // A broken setup must fail once, loudly, not every frame in Update.
                enabled = false;
                throw;
            }
        }

        private void Start()
        {
            if (!enabled)
            {
                return;
            }

            try
            {
                StartRun();
            }
            catch (Exception exception)
            {
                // Something before the level itself broke (sound, dialogs, tutorial data): no Update may run without them.
                enabled = false;
                if (host == null)
                {
                    throw;
                }

                FailLevelStart(request.LevelName, exception);
            }
        }

        // A level that could not be started (Module 53): one log line with the whole exception, then the half-built level is
        // torn down before the host hears of it; the host cancels the attempt without a loss and brings the map back with a
        // notice. A teardown that throws is logged too and never keeps the host from being told. Without a host the scene
        // stays empty: Update does nothing without a view.
        private void FailLevelStart(string failedLevel, Exception exception)
        {
            Debug.LogError($"Level '{failedLevel}' could not be started: {exception}");
            try
            {
                DestroyGame();
            }
            catch (Exception teardownException)
            {
                Debug.LogError($"Level '{failedLevel}' could not be torn down cleanly: {teardownException}");
            }

            host?.LevelFailedToLoad();
        }

        /// <summary>
        /// Called by the Menu scene's app root between this scene's Awake and Start (Module 31): the run starts on
        /// <paramref name="levelRequest"/> and reports to <paramref name="levelHost"/>. Ignored after the run started.
        /// </summary>
        public void Attach(ILevelHost levelHost, LevelRequest levelRequest)
        {
            if (view != null || picker != null)
            {
                Debug.LogWarning("GameBootstrap.Attach came after the run started; ignored.");
                return;
            }

            host = levelHost ?? throw new ArgumentNullException(nameof(levelHost));
            request = levelRequest;
        }

        private void Initialize()
        {
            if (simConfig == null)
            {
                throw new InvalidOperationException("GameBootstrap has no Sim Config; assign Assets/Resources/SimConfig.asset.");
            }

            config = simConfig.ToData();
            var simConfigErrors = simConfig.Validate();
            if (simConfigErrors.Count > 0)
            {
                throw new InvalidOperationException($"SimConfig is invalid: {string.Join(" ", simConfigErrors)}");
            }

            if (effectsConfig == null)
            {
                throw new InvalidOperationException(
                    "GameBootstrap has no Effects Config; run Loop Blast > Setup Game Scene to create and assign Assets/Resources/EffectsConfig.asset.");
            }

            var effectsErrors = effectsConfig.Validate();
            if (effectsErrors.Count > 0)
            {
                throw new InvalidOperationException($"EffectsConfig is invalid: {string.Join(" ", effectsErrors)}");
            }

            if (soundConfig == null)
            {
                throw new InvalidOperationException(
                    "GameBootstrap has no Sound Config; run Loop Blast > Setup Game Scene to create and assign Assets/Resources/SoundConfig.asset.");
            }

            var soundErrors = soundConfig.Validate();
            if (soundErrors.Count > 0)
            {
                throw new InvalidOperationException($"SoundConfig is invalid: {string.Join(" ", soundErrors)}");
            }

            if (uiConfig == null)
            {
                throw new InvalidOperationException(
                    "GameBootstrap has no UI Config; run Loop Blast > Setup Game Scene to create and assign Assets/Resources/UiConfig.asset.");
            }

            var uiErrors = uiConfig.Validate();
            if (uiErrors.Count > 0)
            {
                throw new InvalidOperationException($"UiConfig is invalid: {string.Join(" ", uiErrors)}");
            }

            // Module 41: the level's dialogs are drawn with the kit (SpriteLibrary checks that it is complete).
            if (uiKit == null)
            {
                throw new InvalidOperationException(
                    "GameBootstrap has no UI kit; run Loop Blast > Art > Import UI Kit and Build Display Font, then Loop Blast > Setup Game Scene.");
            }

            // DOTween starts from Resources/DOTweenSettings first (a second Init does nothing), then gets room for
            // every effect tween up front, while none runs, so it never grows its lists during play.
            DG.Tweening.DOTween.Init();
            DG.Tweening.DOTween.SetTweensCapacity(
                effectsConfig.TweenCapacity, Math.Min(DG.Tweening.DOTween.sequencesCapacity, effectsConfig.TweenCapacity));

            viewCamera = Camera.main;
            if (viewCamera == null)
            {
                throw new InvalidOperationException("The Game scene has no camera tagged MainCamera.");
            }

            viewCamera.orthographic = true;
            viewCamera.clearFlags = CameraClearFlags.SolidColor;
            viewCamera.backgroundColor = Layout.BackgroundColor;
            FrameForLevelList();

            // Layout is in world units around the origin, and the view is built under this object.
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            // R1: the one drawing-resource owner of the session; every view gets it, OnDestroy disposes it.
            sprites = new SpriteLibrary(spriteMaterial, gameplaySprites, uiIcons, effectsConfig, uiKit);
        }

        // Start: the host (if any) has attached by now. Takes the host's sound or makes one, applies the saved sound
        // settings, builds the level dialogs and the development tools, then starts the requested level, the scene's
        // level, or the level list.
        private void StartRun()
        {
            if (host != null && host.Sound != null)
            {
                sound = host.Sound;
            }
            else
            {
                // Under this object, not under a level's "Game" object, so voices and music outlive restarts and the
                // level list. Browsers block audio until the first user gesture, so on WebGL the music waits for it.
                sound = new SoundPlayer(transform, soundConfig, Application.platform == RuntimePlatform.WebGLPlayer);
                isSoundOwned = true;
            }

            settings = host != null ? host.Settings : LoadLocalSettings();
            ApplySoundSettings(settings);
            dialogs = new LevelDialogs(transform, sprites, uiConfig, effectsConfig, sound, SaveMovedVolumes);

            // Module 35: built once, hidden; only campaign levels (hosted, not the level list) teach (D69).
            tutorialOverlay = new TutorialOverlayView(transform, sprites, uiConfig);
            if (host != null && LevelModeRules.SavesTutorialFlags(Mode) && host.Session != null)
            {
                tutorialScript = TutorialScriptLoader.Load(host.Session.Schedule, uiConfig);
            }

            var isPickerActive = host != null ? LevelModeRules.ShowsLevelList(Mode) : IsPickerActive();
            if (PerfTools.IsCreated(Debug.isDebugBuild))
            {
                // Under this object, so they outlive restarts; hidden until a level starts.
                fpsReadout = new FpsReadoutView(transform, sprites);
                autoplay = new AutoplayRule();
            }

            if (PerfTools.IsCreated(Debug.isDebugBuild) || isPickerActive)
            {
                devMenu = new DevMenuView(transform, sprites);
            }

            if (isPickerActive)
            {
                picker = new LevelPickerView(transform, RuntimeLevelCatalog.List(), sprites);
                picker.Show(true);
                ShowDevTools(false, false);
                Debug.Log("Dev: starting with level list");
                return;
            }

            // A malformed or invalid level file (Loop Blast > Dev > Play Level..., Module 29) or any other failure while the
            // level is built (Module 53) is reported as a failed level. Hosted, the map takes over again.
            var levelToStart = host != null ? request.LevelName : ResolveLevelName();
            try
            {
                StartLevel(levelToStart);
            }
            catch (Exception exception)
            {
                FailLevelStart(levelToStart, exception);
            }
        }

        private void ApplySoundSettings(GameSettings value)
        {
            sound.SetMuted(value.IsMuted);
            sound.SetVolumes(value.MusicVolume, value.EffectsVolume);
        }

        // Without the Menu scene: the settings record from the same storage, so mute is kept between levels too.
        private GameSettings LoadLocalSettings()
        {
            localSettings = new SettingsStore(GameTextStorage.Create(), SaveKeys.Settings, Debug.LogWarning);
            return localSettings.Load();
        }

        // Saves the pause panel's volumes when the player moved one: on a slider's release, and as the panel closes, which
        // may be in the middle of a drag (Module 53). Nothing when the host is already gone (leaving Play mode destroys
        // the scenes in no fixed order).
        private void SaveMovedVolumes(PausePresenter pause)
        {
            if (pause == null || (host != null && !IsHostAlive))
            {
                return;
            }

            var moved = SliderVolumes.Apply(settings, pause);
            if (!moved.SameAs(settings))
            {
                SaveSettings(moved);
            }
        }

        private void SaveSettings(GameSettings value)
        {
            settings = value;
            if (host != null)
            {
                host.SaveSettings(value);
            }
            else
            {
                localSettings?.Save(value);
            }
        }

        private static bool IsPickerActive()
        {
#if UNITY_EDITOR
            // One-shot, set by Loop Blast > Dev > Play Level... > Start with level list: erased on read, so the
            // next Play starts the scene's level again.
            var editorFlag = UnityEditor.SessionState.GetBool(LevelSelection.EditorPickerKey, false);
            UnityEditor.SessionState.EraseBool(LevelSelection.EditorPickerKey);
            return LevelSelection.IsPickerActive(Application.isEditor, Debug.isDebugBuild, editorFlag);
#else
            return LevelSelection.IsPickerActive(Application.isEditor, Debug.isDebugBuild, false);
#endif
        }

        private string ResolveLevelName()
        {
#if UNITY_EDITOR
            // Set by Loop Blast > Dev > Play Level...; player builds compile without it.
            var overrideName = UnityEditor.SessionState.GetString(LevelSelection.EditorOverrideKey, string.Empty);
            var resolved = LevelSelection.Resolve(levelName, overrideName);
            if (!string.IsNullOrWhiteSpace(overrideName))
            {
                // Visible every time, so a forgotten override cannot pass for the scene value.
                Debug.Log($"Dev override: playing {resolved}");
            }

            return resolved;
#else
            return levelName;
#endif
        }

        // Read at every level start, so toggling Loop Blast > Dev > Show Perf Tools applies from the next level.
        private static bool ArePerfToolsShown()
        {
#if UNITY_EDITOR
            var editorShow = UnityEditor.EditorPrefs.GetBool(PerfTools.EditorShowKey, false);
            return PerfTools.IsShown(Application.isEditor, Debug.isDebugBuild, editorShow);
#else
            return PerfTools.IsShown(Application.isEditor, Debug.isDebugBuild, false);
#endif
        }

        // Module 42 (D76): the fps readout follows the map's Dev panel option when the map started the level, else the
        // Editor's Show Perf Tools (Editor only); off by default either way.
        private bool IsFpsShown()
        {
            if (host != null)
            {
                return request.IsFpsShown;
            }

#if UNITY_EDITOR
            var editorShow = UnityEditor.EditorPrefs.GetBool(PerfTools.EditorShowKey, false);
            return PerfTools.IsFpsShownDirect(Application.isEditor, Debug.isDebugBuild, editorShow);
#else
            return PerfTools.IsFpsShownDirect(Application.isEditor, Debug.isDebugBuild, false);
#endif
        }

        /// <summary>Test hook (Module 42): whether the fps readout shows.</summary>
        internal bool IsFpsReadoutShown => fpsReadout != null && fpsReadout.IsVisible;

        // The readout and the Dev menu's offers: Levels while a level runs from the list, Auto with the perf tools
        // (never on a campaign level, whose result the map records), Map while the map hosts the level list.
        private void ShowDevTools(bool arePerfToolsShown, bool isInLevel)
        {
            fpsReadout?.Show(isInLevel && IsFpsShown());
            devMenu?.SetItems(picker != null && isInLevel, arePerfToolsShown && autoplay != null && !IsHosted,
                host != null && LevelModeRules.ShowsLevelList(Mode));
        }

        // Every way autoplay is switched; the rule forgets its round-robin position each time.
        private void SetAuto(bool isOn)
        {
            isAutoOn = isOn && devMenu != null && devMenu.HasAuto;
            devMenu?.SetAutoOn(isAutoOn);
            autoplay?.Reset();
            autoRestartSeconds = 0f;
        }

        /// <summary>
        /// One frame of autoplay, before the driver advances. Returns true when it
        /// restarted the level, which ends the frame like a restart tap.
        /// </summary>
        private bool UpdateAutoplay()
        {
            if (!isAutoOn)
            {
                return false;
            }

            if (driver.IsRunning)
            {
                autoRestartSeconds = 0f;
                // No input while a booster mode is open: taps on the Queue and Slots do not reach the game then either.
                if (view.Mode == BoosterMode.None && !view.Overlay.IsVisible && !view.IsInputHeld &&
                    autoplay.TryChoose(driver.Sim.State, out var autoInput))
                {
                    driver.Enqueue(autoInput);
                }

                return false;
            }

            if (!view.Overlay.IsVisible)
            {
                // Won or Lost, but the overlay still waits for shots in flight.
                return false;
            }

            autoRestartSeconds += Time.unscaledDeltaTime;
            if (autoRestartSeconds < effectsConfig.AutoRestartDelaySeconds)
            {
                return false;
            }

            RestartRun();
            return true;
        }

        // A campaign level uses the saved inventory unless the map's Dev boosters toggle was on; a free play level the fixed
        // free set of MetaConfig at its own unlocks (Module 50, nothing spent or saved); every other run (level list,
        // direct start) keeps the D34 development counts and ignores unlocks.
        private BoosterStripPresenter MakeBoosterStrip()
        {
            if (host != null && host.Session != null)
            {
                if (LevelModeRules.SpendsBoosters(Mode) && !request.IsDevBoosters)
                {
                    return BoosterStripPresenter.Inventory(host.Session);
                }

                if (LevelModeRules.IsFreePlay(Mode))
                {
                    return BoosterStripPresenter.FreePlay(host.Session.Schedule, request.Level, host.Session.Config.FreePlayBoosterCount);
                }
            }

            var counts = simConfig.BoosterCounts;
            var devCounts = new int[BoosterKinds.Count];
            for (var i = 0; i < devCounts.Length; i++)
            {
                devCounts[i] = counts.Get((BoosterKind)i);
            }

            return BoosterStripPresenter.Dev(devCounts);
        }

        /// <summary>
        /// Loads level <paramref name="levelToLoad"/> and builds its view, driver
        /// and input under a fresh "Game" object, then starts it. Throws like
        /// LevelLoader.Load; whatever was half built is destroyed first.
        /// </summary>
        private void StartLevel(string levelToLoad)
        {
            level = LevelLoader.Load(levelToLoad);
            gameRoot = new GameObject(GameRootName).transform;
            gameRoot.SetParent(transform, false);
            try
            {
                view = new GameView(gameRoot, viewCamera, effectsConfig, uiConfig, sound, sprites);
                strip = MakeBoosterStrip();
                view.Build(level, strip);
                var tier = TierOf(levelToLoad);
                view.SetLevelContext(tier, IsHosted);
                view.Hud.SetFreePlay(LevelModeRules.IsFreePlay(Mode));
                dialogs.SetTier(tier);
                eventTee = new TutorialEventTee(view);
                driver = new SimDriver(eventTee, simConfig.MaxStepsPerFrame);

                // Module 49: the Super bot flight holds the ticks like a pause.
                driver.SetHold(view);
                tapInput = new TapInput(
                    viewCamera, view.Overlay, view.Slots, view.Queue, view.BoosterBar, view.HandBanner, view.PickBanner, view.Board,
                    view.PauseButton, devMenu);
                ShowDevTools(ArePerfToolsShown(), true);
                UpdateScreenLayout(true);
                Restart();
            }
            catch
            {
                DestroyGame();
                throw;
            }

            // From the first level start the music loops for the whole session (on WebGL from the first tap).
            sound.StartMusic();
        }

        // Module 50 follow-up: the free play win card's Next level. The host moves its request to the next level, and the
        // level loads here in place, the way the level list switches levels: the same Game scene, camera, view, pools,
        // driver and input; the view is built again for the new level (pools only grow when it needs more), then the level
        // context (title, tier, Free play tag, the free booster set at the new level's unlocks) and a restart, which brings
        // that level's intro cards and steps. No frame renders without a camera. After the last level the host leaves for
        // Level Select instead. A level that fails to load or build is torn down and goes to the host as a failed load, as at
        // the scene start (Module 53).
        private void PlayNextFreeLevel()
        {
            if (!host.TryNextFreeLevel(request.Level, out var next))
            {
                isLeaving = true;
                return;
            }

            request = next;
            try
            {
                level = LevelLoader.Load(request.LevelName);
                strip = MakeBoosterStrip();
                view.Build(level, strip);
                var tier = TierOf(request.LevelName);
                view.SetLevelContext(tier, IsHosted);
                view.Hud.SetFreePlay(LevelModeRules.IsFreePlay(Mode));
                dialogs.SetTier(tier);
                UpdateScreenLayout(true);
                Restart();
            }
            catch (Exception exception)
            {
                isLeaving = true;
                FailLevelStart(request.LevelName, exception);
            }
        }

        // The tier that tints the level UI: the request's on a campaign level; otherwise the campaign table's for a
        // level_NNN file (the in-memory session of a scene run on its own), Normal for every other level.
        private DifficultyTier TierOf(string levelToLoad)
        {
            if (IsHosted)
            {
                return request.Tier;
            }

            if (localSession == null)
            {
                localSession = new MetaSession(new SystemClock(), new VolatileSaveStore(), MetaConfig.Default, UnlockSchedule.Default,
                    LevelTierTable.Default, EventCatalog.None);
            }

            return CampaignLevels.TryParse(levelToLoad, out var number) && number <= localSession.Tiers.LevelCount
                ? localSession.Tiers.TierOf(number)
                : DifficultyTier.Normal;
        }

        /// <summary>
        /// Tears the level down: every pooled view object lives under the "Game"
        /// object, and the view, driver and input hold no subscriptions, so
        /// destroying it and dropping the references releases everything. The
        /// view's effect tweens are killed first, so none outlives its target.
        /// The fields are cleared before that, so nothing uses a half-built
        /// level again even if its disposal throws (Module 53). Does nothing
        /// when no level is up.
        /// </summary>
        private void DestroyGame()
        {
            var oldView = view;
            var oldRoot = gameRoot;
            EndIntro();
            gameRoot = null;
            view = null;
            driver = null;
            eventTee = null;
            tapInput = null;
            level = null;
            isEffectsPaused = false;
            try
            {
                oldView?.Dispose();
            }
            finally
            {
                if (oldRoot != null)
                {
                    // Destroy runs at the end of the frame; inactive now, so nothing renders or is hit-tested meanwhile.
                    oldRoot.gameObject.SetActive(false);
                    Destroy(oldRoot.gameObject);
                }
            }
        }

        private void ReturnToList()
        {
            dialogs.CloseAll();
            DestroyGame();
            sound.StopEffects();
            SetAuto(false);
            ShowDevTools(false, false);
            picker.Show(true);
        }

        private void StartFromList(int index)
        {
            try
            {
                StartLevel(picker.Levels[index]);
            }
            catch (Exception exception)
            {
                // The row shows one line; the console keeps every validator line.
                Debug.LogException(exception);
                ShowDevTools(false, false);
                picker.ShowError(index, exception.Message);
                return;
            }

            picker.Show(false);
        }

        // The level list keeps the plain contain framing around the origin.
        private void FrameForLevelList()
        {
            viewCamera.orthographicSize = Layout.OrthographicSize(viewCamera.aspect);
            SetCameraPosition(Vector2.zero);
        }

        /// <summary>
        /// Recomputes the screen layout when the screen size or safe area differs from the cached one (browser
        /// resize, rotation, a mobile browser bar), or always with <paramref name="force"/> (level start): frames
        /// the camera and moves the views that follow the screen edges. Comparing ints and a Rect allocates
        /// nothing; the log line of a development build is written only on a change.
        /// </summary>
        private void UpdateScreenLayout(bool force)
        {
            var width = Screen.width;
            var height = Screen.height;
            var safeArea = Screen.safeArea;
            if (!force && width == lastScreenWidth && height == lastScreenHeight && safeArea == lastSafeArea)
            {
                return;
            }

            lastScreenWidth = width;
            lastScreenHeight = height;
            lastSafeArea = safeArea;
            screenLayout = ScreenLayout.Compute(new Vector2(width, height), safeArea);
            viewCamera.orthographicSize = screenLayout.OrthographicSize * view.CameraZoom;
            SetCameraPosition(screenLayout.CameraPosition);
            view.ApplyLayout(screenLayout);

            // Under this object, not the level's, so the level view cannot place them.
            dialogs.ApplyLayout(screenLayout);
            tutorialOverlay?.ApplyLayout(screenLayout);
            devMenu?.ApplyLayout(screenLayout);
            fpsReadout?.ApplyLayout(screenLayout);

            if (Debug.isDebugBuild)
            {
                Debug.Log($"Screen {width}x{height}, safe area {safeArea}");
            }
        }

        private void SetCameraPosition(Vector2 position)
        {
            var cameraTransform = viewCamera.transform;
            var current = cameraTransform.position;
            if (current.x != position.x || current.y != position.y)
            {
                cameraTransform.position = new Vector3(position.x, position.y, current.z);
            }
        }

        private void Update()
        {
            var pointer = Pointer.current;
            if (isSoundOwned)
            {
                // Hosted, the app root does both every frame for its own SoundPlayer.
                if (pointer != null && pointer.press.wasPressedThisFrame)
                {
                    // The first gesture lets a browser play audio: music waiting for it starts now (WebGL).
                    sound.OnUserGesture();
                }

                sound.Update(Time.unscaledDeltaTime);
            }

            fpsReadout?.AddFrame(Time.unscaledDeltaTime);

            // Module 50 device fixes: read every frame, so a hide while no level runs (the level list) is not kept for later.
            var wasPageHidden = TakePageHide();
            if (view == null)
            {
                if (picker == null)
                {
                    // A hosted level that failed to start: the map takes over.
                    return;
                }

                // Only the level list is up; without a picker there is never a frame with no level.
                FrameForLevelList();

                // Module 47 third follow-up: a dialog closed as the level ended (Pause > Levels) finishes its out motion and
                // its backdrop fades over the list; without this the panel stayed frozen on screen. The stack is already
                // empty, so no dialog takes input, and a backdrop is only a picture: the list's taps are never blocked.
                dialogs.Animate(Time.unscaledDeltaTime);
                if (PollListDevMenu(pointer))
                {
                    return;
                }

                var picked = picker.Poll(viewCamera);
                if (picked >= 0)
                {
                    StartFromList(picked);
                    sound.Play(SoundCue.UiTap);
                }

                return;
            }

            // Follows the window, a rotation or a browser bar (Module 27); pulled back slightly during the Super
            // Shooter colour pick.
            UpdateScreenLayout(false);
            viewCamera.orthographicSize = screenLayout.OrthographicSize * view.CameraZoom;
            SetCameraPosition(screenLayout.CameraPosition);

            if (isLeaving)
            {
                // Left from the pause panel: held until the host has unloaded the scene.
                SyncPause();
                view.RefreshContinuous(driver.Alpha);
                return;
            }

            if (wasPageHidden && OpenPause())
            {
                // Module 50 device fixes: the page was hidden since the last frame. A running level shows the pause panel
                // before any tick runs; the player resumes with Continue. Nothing else this frame.
                SyncPause();
                view.RefreshContinuous(driver.Alpha);
                return;
            }

            if (dialogs.IsOpen)
            {
                // Paused (D66): only the top dialog takes input; no tick, no view animation, tweens held. Bots keep
                // the pose of the last frame (the clock's alpha does not move). Nothing here allocates.
                // A Hand-mode press held as the dialog opened is forgotten: its release must pick nothing (Module 53).
                tapInput.CancelPress();
                UpdateDialogs();
                if (view == null)
                {
                    return;
                }

                SyncPause();
                dialogs.Animate(Time.unscaledDeltaTime);
                UpdateTutorialOverlay(Time.unscaledDeltaTime);
                view.RefreshContinuous(driver.Alpha);
                return;
            }

            // The last dialog closed (Resume, Escape, a restart): the level runs on from the tick it was held at.
            SyncPause();
            dialogs.Animate(Time.unscaledDeltaTime);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !view.IsInputHeld && OpenPause())
            {
                // Back with no dialog open opens the pause panel (Module 32); nothing else this frame.
                SyncPause();
                view.RefreshContinuous(driver.Alpha);
                return;
            }

            var tap = tapInput.Poll(view.Mode);
            tap = RouteTutorialTap(tap, tapInput.IsNewPress);

            if (view.IsInputHeld && IsLevelTap(tap.Kind))
            {
                // Module 49: from the colour pick until the Super bot flight ends, level taps (pause too) do nothing.
                tap = Tap.None;
            }

            view.Queue.Scroll(tapInput.ScrollDelta);
            SimInput input;
            switch (tap.Kind)
            {
                case TapKind.Levels:
                    // After the voices stopped, so the tap itself is heard.
                    ReturnToList();
                    sound.Play(SoundCue.UiTap);
                    return;
                case TapKind.Map:
                    sound.Play(SoundCue.UiTap);
                    host?.LeaveLevel();
                    return;
                case TapKind.Restart:
                    sound.Play(SoundCue.UiTap);
                    PressResultPrimary();
                    return;
                case TapKind.ResultSecondary:
                    sound.Play(SoundCue.UiTap);
                    if (LevelModeRules.RecordsResult(Mode))
                    {
                        host.MapAfterLoss();
                    }

                    return;
                case TapKind.Pause:
                    if (OpenPause())
                    {
                        sound.Play(SoundCue.UiTap);
                        SyncPause();
                        view.RefreshContinuous(driver.Alpha);
                        return;
                    }

                    break;
                case TapKind.Auto:
                    // Development only, and silent: Module 24 changes no audio. The panel stays open to show the state.
                    SetAuto(!isAutoOn);
                    break;
                case TapKind.DevMenu:
                    // The Dev button, or a press outside the open panel, which only closes it.
                    devMenu.SetOpen(!devMenu.IsOpen);
                    break;
                case TapKind.Slot:
                    driver.Enqueue(SimInput.LaunchFromSlot(tap.Index));
                    break;
                case TapKind.TemporarySlot:
                    driver.Enqueue(SimInput.LaunchFromTemporarySlot(tap.Index));
                    break;
                case TapKind.Column:
                    driver.Enqueue(SimInput.LaunchFromQueue(tap.Index));
                    break;
                case TapKind.Booster:
                    var kind = (BoosterKind)tap.Index;
                    if (driver.IsRunning && view.CanOfferPurchase(kind) && strip.CanOfferPurchase)
                    {
                        // The green "+" of a booster at 0 (D65): Booster purchase, which pauses the level.
                        sound.Play(SoundCue.UiTap);
                        dialogs.OpenPurchase(new BoosterPurchasePresenter(host.Session, BoosterKinds.IdOf(kind)), view.BoosterBar.IconOf(kind));
                        SyncPause();
                        view.RefreshContinuous(driver.Alpha);
                        return;
                    }

                    var modeBefore = view.Mode;
                    if (driver.IsRunning && view.TryPressBooster(kind, out input))
                    {
                        driver.Enqueue(input);
                    }

                    // Hand and Super Shooter open a mode; Add Tray and Shuffle sound when their use lands.
                    if (view.Mode != modeBefore)
                    {
                        sound.Play(SoundCue.UiTap);
                    }

                    break;
                case TapKind.HandEntry:
                    if (driver.IsRunning && view.TryPickEntry(tap.Index, tap.Row, out input))
                    {
                        driver.Enqueue(input);
                    }

                    break;
                case TapKind.BoardCell:
                    if (driver.IsRunning && view.TryPickCell(tap.Index, tap.Row, out input))
                    {
                        driver.Enqueue(input);
                    }

                    break;
                case TapKind.CloseMode:
                    view.CloseMode();
                    sound.Play(SoundCue.UiTap);
                    break;
            }

            NotifyTutorialTap(tap);
            if (UpdateAutoplay())
            {
                return;
            }

            // A tap that ended a forced step lifts the hold this frame, so the tap lands on the next tick.
            SyncPause();
            driver.Advance(Time.deltaTime);
            ReportWin();
            AdvanceTutorial(Time.deltaTime);

            // Module 33: a campaign level, and a level list run without Auto, open the result flow's dialogs instead of
            // the overlay; Auto and a direct run keep the overlay (Auto restarts from it).
            view.DefersResult = IsHosted || (picker != null && !isAutoOn);
            view.Animate(Time.deltaTime);
            if (view.TakeResultDue())
            {
                OpenResult();
                SyncPause();
            }

            UpdateTutorialOverlay(Time.unscaledDeltaTime);
            view.RefreshContinuous(driver.Alpha);
        }

        // Module 49: the taps a Super bot flight blocks; the development buttons (Levels, Auto, Dev) and the result
        // buttons (not shown during a flight) are not among them.
        private static bool IsLevelTap(TapKind kind)
        {
            switch (kind)
            {
                case TapKind.Slot:
                case TapKind.TemporarySlot:
                case TapKind.Column:
                case TapKind.Booster:
                case TapKind.HandEntry:
                case TapKind.BoardCell:
                case TapKind.CloseMode:
                case TapKind.Pause:
                    return true;
                default:
                    return false;
            }
        }

        // The level's result is revealed (Module 33): the win screen, or the continue offer for a loss that can be
        // continued (Out of space always; Locked only when a front-row Lock can open), else straight to the decline.
        private void OpenResult()
        {
            var state = driver.Sim.State;
            if (state.Phase == SimPhase.Won)
            {
                if (LevelModeRules.PaysRewards(Mode))
                {
                    dialogs.OpenWin(new WinScreenPresenter(host.Session, request.Level, uiConfig.AdWaitSeconds));
                }
                else if (IsHosted)
                {
                    // Module 50: free play pays nothing; the free play win card.
                    dialogs.OpenFreePlayResult(FreePlayResultPresenter.Won(request.Level, host.Session.Tiers.LevelCount));
                }
                else
                {
                    view.ShowResultOverlay();
                }

                return;
            }

            if (IsHosted && !LevelModeRules.OffersContinue(Mode))
            {
                // Module 50: free play has no continue, no warning and no heart: the free play loss card at once.
                dialogs.OpenFreePlayResult(FreePlayResultPresenter.Lost(request.Level, host.Session.Tiers.LevelCount));
                return;
            }

            var reason = state.LossReason ?? LossReason.SlotOverflow;
            var canContinue = reason == LossReason.SlotOverflow || state.CanContinueStall;
            if (!canContinue)
            {
                Decline();
                return;
            }

            var kind = reason == LossReason.Stall ? LossKind.Locked : LossKind.OutOfSpace;
            dialogs.OpenContinue(LevelModeRules.OffersContinue(Mode)
                ? ContinueOfferPresenter.ForCampaign(host.Session, kind)
                : ContinueOfferPresenter.ForDevelopment(kind));
        }

        // The continue is declined (or cannot be offered): on a campaign level the loss warning, skipped when nothing
        // would be lost; a level list run shows the loss overlay as before (no warning, no Defeated card).
        private void Decline()
        {
            if (!LevelModeRules.WarnsBeforeLoss(Mode))
            {
                dialogs.CloseAll();
                view.ShowResultOverlay();
                return;
            }

            var warning = new LossWarningPresenter(host.Session, request.Level, LossAction.GiveUp);
            if (warning.IsSkipped)
            {
                GiveUp();
                return;
            }

            dialogs.OpenWarning(warning);
        }

        // The loss is accepted: recorded once by the host (free on levels 1 to 3), then the Defeated card.
        private void GiveUp()
        {
            var card = new DefeatedCardPresenter(host.Session, request.Level);
            host.AcceptLoss();
            dialogs.CloseAll();
            dialogs.OpenDefeated(card);
        }

        // The pause panel's Restart or Return on a campaign level goes through the loss warning first (Module 33).
        private void WarnThen(LossAction action)
        {
            var warning = new LossWarningPresenter(host.Session, request.Level, action);
            if (!warning.IsSkipped)
            {
                dialogs.OpenWarning(warning);
                return;
            }

            if (action == LossAction.Restart)
            {
                PauseRestart();
            }
            else
            {
                PauseReturn();
            }
        }

        // Module 50 device fixes: true once per change of the page's hide count (WebPage, polled each frame, no allocation).
        private bool TakePageHide()
        {
            var hides = WebPage.HideCount;
            if (hides == seenPageHides)
            {
                return false;
            }

            seenPageHides = hides;
            return true;
        }

        // Opens the pause panel while the level runs; false once it is won or lost (the result overlay rules then).
        private bool OpenPause()
        {
            // Module 49: not from the colour pick until the Super bot flight has ended.
            if (view == null || driver == null || !driver.IsRunning || dialogs.IsOpen || view.IsInputHeld)
            {
                return false;
            }

            var run = LevelModeRules.PauseRun(Mode, picker != null);
            var presenter = PausePresenter.ForLevel(run, Application.version, uiConfig.SliderStep);
            presenter.Load(settings.IsMuted, settings.MusicVolume, settings.EffectsVolume);
            dialogs.OpenPause(presenter);
            return true;
        }

        // The simulation and the level's tweens are held exactly while a dialog is open. Module 35: a forced tutorial step
        // also holds the simulation (the same pause), but the view keeps animating so a landing Bot or a shot finishes.
        private void SyncPause()
        {
            if (driver == null || view == null)
            {
                return;
            }

            var isDialogPaused = dialogs.IsOpen || isLeaving;
            var isPaused = isDialogPaused || (tutorial != null && tutorial.IsHoldingSim);
            if (driver.IsPaused != isPaused)
            {
                driver.SetPaused(isPaused);
            }

            if (isEffectsPaused != isDialogPaused)
            {
                isEffectsPaused = isDialogPaused;
                view.SetEffectsPaused(isDialogPaused);
            }
        }

        // Module 35: a level (re)start on a campaign run builds the level's intro cards and forced steps from the saved
        // flags; the cards open first (each holds the level as a dialog), then the steps begin. Other runs teach nothing.
        private void BeginIntro()
        {
            EndIntro();
            if (!LevelModeRules.SavesTutorialFlags(Mode) || tutorialScript == null || host.Session == null)
            {
                return;
            }

            tutorial = TutorialPresenter.ForLevel(tutorialScript, host.Session, request.Level);
            eventTee.Tutorial = tutorial;
            intro = LevelIntroPresenter.ForLevel(tutorialScript, host.Session, request.Level, Mode);
            if (!OpenNextIntroCard())
            {
                tutorial.Begin(driver.Sim.State.Tick);
            }
        }

        // Drops the level's tutorial state and hides the overlay (a restart rebuilds it).
        private void EndIntro()
        {
            if (eventTee != null)
            {
                eventTee.Tutorial = null;
            }

            tutorial = null;
            intro = null;
            boosterHint = null;
            shownTutorialRevision = -1;
            isHintShown = false;
            tutorialOverlay?.Hide();
        }

        // The next intro card, if any: true when one opened.
        private bool OpenNextIntroCard()
        {
            if (intro == null || !intro.TryOpenNext())
            {
                return false;
            }

            var card = intro.Current;
            var icon = card.IsBooster ? view.BoosterBar.IconOf(BoosterKinds.KindOf(card.Booster.Booster)) : null;
            dialogs.OpenIntroCard(card, icon);
            return true;
        }

        // An intro card was tapped closed: saved as seen; a booster card leaves the hand on its button; then the next
        // card, or the forced steps once the last one closed.
        private void CloseIntroCard()
        {
            if (intro == null)
            {
                return;
            }

            var card = intro.Current;
            intro.CloseCurrent();
            if (card != null && card.IsBooster)
            {
                boosterHint = new BoosterHintPresenter(card.Booster.Booster, uiConfig.BoosterHintSeconds);
            }

            if (!OpenNextIntroCard())
            {
                tutorial?.Begin(driver.Sim.State.Tick);
            }
        }

        // D87: the tap the game may act on this frame. During a step a press anywhere but a Tap step's target closes the
        // step and is swallowed, also its later release in Hand mode. Only while the level runs: a lost level shows no step.
        private Tap RouteTutorialTap(in Tap tap, bool isNewPress)
        {
            if (!driver.IsRunning)
            {
                return tap;
            }

            switch (TutorialTapGate.Route(tap, isNewPress, view.IsInputHeld, tutorial))
            {
                case TutorialTapRoute.Pass:
                    return tap;
                case TutorialTapRoute.Close:
                    tutorial.Close();
                    tapInput.CancelPress();
                    return Tap.None;
                default:
                    return Tap.None;
            }
        }

        // A gameplay tap that passed the gate ends a Tap step on that target; a booster tap ends the booster hint on it.
        private void NotifyTutorialTap(in Tap tap)
        {
            if (tap.Kind == TapKind.Booster)
            {
                boosterHint?.NotifyBoosterTap(BoosterKinds.IdOf((BoosterKind)tap.Index));
            }

            if (tutorial != null && TutorialTapGate.TryTarget(tap, out var kind, out var index))
            {
                tutorial.NotifyTapSent(kind, index, driver.Sim.State.Tick);
            }
        }

        // After the frame's ticks: Ticks and Event bounds end on the new tick; a win marks the level's steps done; the
        // booster hint counts unpaused play time.
        private void AdvanceTutorial(float deltaSeconds)
        {
            if (tutorial != null)
            {
                if (driver.Sim.State.Phase == SimPhase.Won)
                {
                    tutorial.NotifyWon();
                }
                else
                {
                    tutorial.NotifyTick(driver.Sim.State.Tick);
                }
            }

            if (boosterHint != null && driver.IsRunning && !driver.IsPaused)
            {
                boosterHint.Advance(deltaSeconds);
            }
        }

        // Shows the step (dim, hole, panel, hand) or the booster hint (hand only) over its target, only while the level
        // runs; redraws the text only when the step changed.
        private void UpdateTutorialOverlay(float deltaSeconds)
        {
            if (tutorialOverlay == null)
            {
                return;
            }

            var isStep = tutorial != null && tutorial.IsShowing && driver.IsRunning;
            var isHint = !isStep && boosterHint != null && boosterHint.IsShowing && driver.IsRunning;
            if (isStep)
            {
                if (shownTutorialRevision != tutorial.Revision || isHintShown || !tutorialOverlay.IsShown)
                {
                    shownTutorialRevision = tutorial.Revision;
                    isHintShown = false;
                    tutorialOverlay.ShowStep(tutorial.Current.Text);
                }

                tutorialOverlay.Place(TargetRect(tutorial.Current.Target), deltaSeconds);
                return;
            }

            shownTutorialRevision = -1;
            if (isHint)
            {
                if (!isHintShown || !tutorialOverlay.IsShown)
                {
                    isHintShown = true;
                    tutorialOverlay.ShowHand();
                }

                tutorialOverlay.Place(TargetRect(new StepTarget(StepTargetKind.Booster, (int)boosterHint.Booster)), deltaSeconds);
                return;
            }

            isHintShown = false;
            tutorialOverlay.Hide();
        }

        // The world rect a step target covers on this screen, before the hole margin.
        private Rect TargetRect(StepTarget target)
        {
            switch (target.Kind)
            {
                case StepTargetKind.QueueFront:
                    return Square(view.Queue.FrontCellCenter(target.Index), Layout.QueueBotSize);
                case StepTargetKind.Slot:
                    return Square(view.Slots.SlotAnchor(target.Index), Layout.SlotSize);
                case StepTargetKind.Booster:
                    return view.BoosterBar.DiscFaceRect(BoosterKinds.KindOf((BoosterId)target.Index));
                case StepTargetKind.SlotRow:
                    var first = Square(view.Slots.SlotAnchor(0), Layout.SlotSize);
                    var last = Square(view.Slots.SlotAnchor(Mathf.Max(0, view.Slots.SlotCount - 1)), Layout.SlotSize);
                    return Rect.MinMaxRect(first.xMin, Mathf.Min(first.yMin, last.yMin), last.xMax, Mathf.Max(first.yMax, last.yMax));
                case StepTargetKind.TrayCounter:
                    var center = view.Hud.TrayCounterCenter;
                    var size = Layout.TrayCounterHoleSize;
                    return new Rect(center - size / 2f, size);
                default:
                    if (target.IsWholeBoard)
                    {
                        return view.Board.Extent;
                    }

                    var half = view.Board.CellSize / 2f;
                    var topLeft = view.Board.CellToWorld(target.RectX, target.RectY);
                    var bottomRight = view.Board.CellToWorld(target.RectX + target.RectWidth - 1, target.RectY + target.RectHeight - 1);
                    return Rect.MinMaxRect(topLeft.x - half, bottomRight.y - half, bottomRight.x + half, topLeft.y + half);
            }
        }

        private static Rect Square(Vector2 center, float side) => new Rect(center.x - side / 2f, center.y - side / 2f, side, side);

        // One frame of the open dialogs: Escape closes the top one; the pause panel's buttons act here.
        private void UpdateDialogs()
        {
            var input = UiPointer.Read(viewCamera, false);
            if (input.IsBack)
            {
                sound.Play(SoundCue.UiTap);
                dialogs.Back();
                return;
            }

            HandleDialogEvent(dialogs.Poll(input));
        }

        // What a dialog asked for: the pause panel's buttons and sound rows, a bought booster, and the result flow.
        private void HandleDialogEvent(LevelDialogEvent dialogEvent)
        {
            switch (dialogEvent)
            {
                case LevelDialogEvent.Restart:
                    if (LevelModeRules.WarnsBeforeLoss(Mode))
                    {
                        WarnThen(LossAction.Restart);
                    }
                    else
                    {
                        PauseRestart();
                    }

                    break;
                case LevelDialogEvent.Return:
                    if (LevelModeRules.WarnsBeforeLoss(Mode))
                    {
                        WarnThen(LossAction.Leave);
                    }
                    else
                    {
                        PauseReturn();
                    }

                    break;
                case LevelDialogEvent.WinContinue:
                    dialogs.CloseAll();

                    // The host unloads the scene for the map; the level stays held until then.
                    isLeaving = LevelModeRules.RecordsResult(Mode);
                    PressResultPrimary();
                    break;
                case LevelDialogEvent.FreePlayMain:
                    // Module 50: the card decides (the capture tool opens a win card on a level that is not won): Next level
                    // loads the next free play level in place, Try again restarts in place.
                    var shown = dialogs.FreePlayView.Shown;
                    var isNext = shown != null && shown.IsWon;
                    dialogs.CloseAll();
                    if (isNext)
                    {
                        PlayNextFreeLevel();
                    }
                    else
                    {
                        Restart();
                    }

                    break;
                case LevelDialogEvent.FreePlayLevelSelect:
                    dialogs.CloseAll();
                    isLeaving = true;
                    host.LeaveToLevelSelect(request.Level);
                    break;
                case LevelDialogEvent.ContinueAccepted:
                    // The level runs on from the tick after its loss; the next frame (no dialog left) steps it.
                    dialogs.CloseAll();
                    driver.Continue();
                    break;
                case LevelDialogEvent.ContinueDeclined:
                    Decline();
                    break;
                case LevelDialogEvent.WarningConfirmed:
                    switch (dialogs.ConfirmedAction)
                    {
                        case LossAction.GiveUp:
                            GiveUp();
                            break;
                        case LossAction.Restart:
                            PauseRestart();
                            break;
                        default:
                            PauseReturn();
                            break;
                    }

                    break;
                case LevelDialogEvent.DefeatedRetry:
                    dialogs.CloseAll();
                    if (host.RetryAfterLoss())
                    {
                        Restart();
                    }
                    else
                    {
                        // No heart left: the host unloads the scene for Heart refill; the level stays held until then.
                        isLeaving = true;
                    }

                    break;
                case LevelDialogEvent.DefeatedMap:
                    dialogs.CloseAll();
                    isLeaving = true;
                    host.MapAfterLoss();
                    break;
                case LevelDialogEvent.SoundChanged:
                    var isMuted = dialogs.Pause.IsMuted;
                    sound.SetMuted(isMuted);
                    SaveSettings(settings.WithMuted(isMuted));
                    if (!isMuted)
                    {
                        sound.Play(SoundCue.UiTap);
                    }

                    break;
                case LevelDialogEvent.VolumeChanged:
                    sound.SetVolumes(dialogs.Pause.MusicVolume, dialogs.Pause.EffectsVolume);
                    break;
                case LevelDialogEvent.VolumeReleased:
                    sound.SetVolumes(dialogs.Pause.MusicVolume, dialogs.Pause.EffectsVolume);
                    SaveMovedVolumes(dialogs.Pause);
                    break;
                case LevelDialogEvent.BoosterBought:
                    var id = dialogs.BoughtBooster;
                    view.SetBoosterCount(BoosterKinds.KindOf(id), strip.StartCount(id));
                    break;
                case LevelDialogEvent.IntroCardClosed:
                    CloseIntroCard();
                    break;
            }
        }

        // The pause panel's Restart: through the host's level loop on a campaign level (free on 1 to 3), else at once
        // (free play too, Module 50: nothing is recorded).
        private void PauseRestart()
        {
            dialogs.CloseAll();
            if (!LevelModeRules.RecordsResult(Mode))
            {
                Restart();
                return;
            }

            if (host.RestartFromPause())
            {
                Restart();
                return;
            }

            // No heart left: the host unloads the scene for Heart refill; the level stays held until then.
            isLeaving = true;
        }

        // The pause panel's Return: the map on a campaign level (free on 1 to 3), Level Select in free play (Module 50),
        // the list in a level list run.
        private void PauseReturn()
        {
            dialogs.CloseAll();
            if (LevelModeRules.RecordsResult(Mode))
            {
                // The host unloads the scene; the level stays held until then, so nothing more happens in it.
                isLeaving = true;
                host.ReturnToMapFromPause();
                return;
            }

            if (IsHosted)
            {
                isLeaving = true;
                host.LeaveToLevelSelect(request.Level);
                return;
            }

            if (picker != null)
            {
                ReturnToList();
            }
        }

        // The level list's Dev menu (Map, while the map hosts the list): its presses never reach the list.
        private bool PollListDevMenu(Pointer pointer)
        {
            if (devMenu == null || !devMenu.IsVisible || pointer == null || !pointer.press.wasPressedThisFrame)
            {
                return false;
            }

            var screen = pointer.position.ReadValue();
            Vector2 world = viewCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -viewCamera.transform.position.z));
            switch (devMenu.HitTest(world))
            {
                case DevMenuHit.Map:
                    sound.Play(SoundCue.UiTap);
                    host?.LeaveLevel();
                    return true;
                case DevMenuHit.None:
                    return false;
                default:
                    devMenu.SetOpen(!devMenu.IsOpen);
                    return true;
            }
        }

        // The Won event of a campaign level: the host records the win once, as the result presentation starts.
        private void ReportWin()
        {
            if (isWinReported || !LevelModeRules.RecordsResult(Mode) || driver.IsRunning || driver.Sim.State.Phase != SimPhase.Won)
            {
                return;
            }

            isWinReported = true;
            host.LevelWon(driver.Sim.State.Tick);
        }

        // The result's main button: Continue to the map or Retry through the heart check when hosted, else restart.
        private void PressResultPrimary()
        {
            if (!LevelModeRules.RecordsResult(Mode))
            {
                Restart();
                return;
            }

            if (driver.Sim.State.Phase == SimPhase.Won)
            {
                host.ContinueAfterWin();
                return;
            }

            if (host.RetryAfterLoss())
            {
                Restart();
            }
        }

        private void OnApplicationPause(bool isPaused)
        {
            // Android: silence everything while the app is in the background.
            if (sound != null && Application.platform == RuntimePlatform.Android)
            {
                sound.SetPaused(isPaused);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (sound != null && hasFocus && Application.platform == RuntimePlatform.Android)
            {
                sound.SetPaused(false);
            }
        }

        private void OnDestroy()
        {
            view?.Dispose();
            if (isSoundOwned)
            {
                sound?.Dispose();
            }
            else if (IsHostAlive && sound != null && sound.IsAlive)
            {
                // The app root's sound plays on (music across the scene change); only this level's cues stop. When the
                // host is already gone (leaving Play mode or quitting destroys every scene in no fixed order), its sound
                // is not this scene's to touch.
                sound.StopEffects();
            }

            sprites?.Dispose();
            sprites = null;
        }

        /// <summary>Test hook (Module 32 Play Mode smoke test): the pause button, exactly as a tap on it; false when it does nothing.</summary>
        internal bool PressPause() => OpenPause();

        /// <summary>Test hook: the pause panel's back action (Resume).</summary>
        internal void PressResume() => dialogs.Back();

        /// <summary>Test hook (Module 53): the pause panel's volumes while it is open, or null.</summary>
        internal PausePresenter PausePanel => dialogs.Pause;

        /// <summary>
        /// Test hook (Module 53): one frame of a Hand-mode press at <paramref name="world"/>, as the pointer would give it;
        /// returns the tap it made, which is not acted on. None without a running level.
        /// </summary>
        internal Tap FeedHandPress(Vector2 world, bool wasPressed, bool isPressed) =>
            tapInput != null ? tapInput.PollHand(world, wasPressed, isPressed) : Tap.None;

        /// <summary>Test hook: whether the level is held by an open dialog.</summary>
        internal bool IsPaused => driver != null && driver.IsPaused;

        /// <summary>Test hook: the dialog on top of the level, or <see cref="ScreenId.Level"/>.</summary>
        internal ScreenId TopDialog => dialogs.Top;

        /// <summary>Test hook (Module 37): the win screen view.</summary>
        internal WinScreenView WinView => dialogs.WinView;

        /// <summary>Test hook (Module 41): the pause panel view.</summary>
        internal SettingsPanelView PauseView => dialogs.PauseView;

        /// <summary>Test hook (Module 47 third follow-up): whether any dialog is open on the level's stack.</summary>
        internal bool IsDialogOpen => dialogs.IsOpen;

        /// <summary>Test hook (Module 50): the free play result card.</summary>
        internal FreePlayResultView FreePlayView => dialogs.FreePlayView;

        /// <summary>Test hook (Module 50): whether the level screen shows the "Free play" tag.</summary>
        internal bool IsFreePlayTagShown => view != null && view.Hud.IsFreePlayShown;

        /// <summary>Test hook (Module 50): the level's HUD (the title plate and the "Free play" tag).</summary>
        internal HudView Hud => view?.Hud;

        /// <summary>Test hook (Module 50): the level's booster strip.</summary>
        internal BoosterStripPresenter BoosterStrip => strip;

        /// <summary>Test hook (Module 50): the free play result card's Next level or Try again, exactly as a tap on it.</summary>
        internal void PressFreePlayMain() => HandleDialogEvent(dialogs.PressFreePlayMain());

        /// <summary>Test hook (Module 50): the free play result card's Level Select, exactly as a tap on it.</summary>
        internal void PressFreePlayLevelSelect() => HandleDialogEvent(dialogs.PressFreePlayLevelSelect());

        /// <summary>
        /// Test hook (Module 50 capture): the free play result card as the result opens it, won or lost, without playing the
        /// level out. False off a free play level or while a dialog is open.
        /// </summary>
        internal bool ShowFreePlayResultForCapture(bool isWon)
        {
            if (!IsHosted || LevelModeRules.PaysRewards(Mode) || driver == null || dialogs.IsOpen)
            {
                return false;
            }

            var count = host.Session.Tiers.LevelCount;
            dialogs.OpenFreePlayResult(isWon ? FreePlayResultPresenter.Won(request.Level, count) : FreePlayResultPresenter.Lost(request.Level, count));
            SyncPause();
            return true;
        }

        /// <summary>Test hook (Module 47 third follow-up): whether the Dev level list is showing (false without one).</summary>
        internal bool IsLevelListShown => picker != null && picker.IsVisible;

        /// <summary>Test hook (Module 47 third follow-up): a tap on row <paramref name="index"/> of the Dev level list; false without one.</summary>
        internal bool StartFromLevelList(int index)
        {
            if (picker == null || view != null || index < 0 || index >= picker.Levels.Count)
            {
                return false;
            }

            StartFromList(index);
            return view != null;
        }

        /// <summary>Test hook (Module 42): the level's view (pause button, title, booster bar).</summary>
        internal GameView View => view;

        /// <summary>Test hook (Module 41): the continue offer view.</summary>
        internal ContinueOfferView ContinueView => dialogs.ContinueView;

        /// <summary>Test hook (Module 30 Play Mode smoke test): the driver of the running level, or null.</summary>
        internal SimDriver Driver => driver;

        /// <summary>Test hook: the running level's data, or null.</summary>
        internal LevelData Level => level;

        /// <summary>Test hook (Module 50 device fixes): the sound player the level plays through (the jet).</summary>
        internal SoundPlayer Sound => sound;

        /// <summary>Test hook: the simulation configuration the levels run with.</summary>
        internal SimConfigData Config => config;

        /// <summary>Test hook: true while the Won or Lost overlay shows.</summary>
        internal bool IsOverlayVisible => view != null && view.Overlay.IsVisible;

        /// <summary>Test hook (Module 31): the result's main button, exactly as a tap on it (the win screen's Continue since Module 33).</summary>
        internal void PressResultButton()
        {
            if (dialogs.Top == ScreenId.WinResult)
            {
                HandleDialogEvent(dialogs.Win.TapContinue() ? LevelDialogEvent.WinContinue : LevelDialogEvent.None);
                return;
            }

            PressResultPrimary();
        }

        /// <summary>Test hook (Module 33): true while a result shows, as the overlay or as a result flow dialog.</summary>
        internal bool IsResultShown =>
            IsOverlayVisible || dialogs.Top == ScreenId.WinResult || dialogs.Top == ScreenId.ContinueOffer || dialogs.Top == ScreenId.Defeated;

        /// <summary>Test hook (Module 33): the continue offer's Continue, exactly as a tap on it; false unless it was accepted.</summary>
        internal bool PressContinueOffer()
        {
            if (dialogs.Top != ScreenId.ContinueOffer || dialogs.Offer.TapContinue() != ContinueOutcome.Accepted)
            {
                return false;
            }

            HandleDialogEvent(LevelDialogEvent.ContinueAccepted);
            return true;
        }

        /// <summary>Test hook (Module 33): the continue offer's close button (decline).</summary>
        internal void DeclineContinueOffer()
        {
            if (dialogs.Top == ScreenId.ContinueOffer)
            {
                HandleDialogEvent(LevelDialogEvent.ContinueDeclined);
            }
        }

        /// <summary>Test hook (Module 33): the loss warning's action button.</summary>
        internal void ConfirmLossWarning()
        {
            if (dialogs.Top == ScreenId.LossWarning)
            {
                HandleDialogEvent(dialogs.ConfirmWarning());
            }
        }

        /// <summary>Test hook (Module 33): the Defeated card's Map button.</summary>
        internal void PressDefeatedMap()
        {
            if (dialogs.Top == ScreenId.Defeated)
            {
                HandleDialogEvent(LevelDialogEvent.DefeatedMap);
            }
        }

        /// <summary>Test hook (Module 35): the running level's forced steps, or null on a run that teaches nothing.</summary>
        internal TutorialPresenter Tutorial => tutorial;

        /// <summary>Test hook (Module 35): whether a step's dim shows now.</summary>
        internal bool IsTutorialDimmed => tutorialOverlay != null && tutorialOverlay.IsDimmed;

        /// <summary>Test hook (Module 35): whether the hand rests on a new booster's button.</summary>
        internal bool IsBoosterHintShown => boosterHint != null && boosterHint.IsShowing;

        /// <summary>Test hook (Module 35): picture parts the open intro card draws.</summary>
        internal int IntroPartsShown => dialogs.IntroPartsShown;

        /// <summary>Test hook (Module 35): the pause panel's Restart, exactly as a tap on it; false when the panel is not on top.</summary>
        internal bool PressPauseRestart()
        {
            if (dialogs.Top != ScreenId.Pause)
            {
                return false;
            }

            HandleDialogEvent(LevelDialogEvent.Restart);
            return true;
        }

        /// <summary>Test hook (Module 41 follow-up): the loss warning's "Keep playing", exactly as a tap on it.</summary>
        internal void PressKeepPlaying() => dialogs.KeepPlaying();

        /// <summary>Test hook (Module 41 capture): the pause panel's Return, exactly as a tap on it (the loss warning first on a campaign level).</summary>
        internal void PressPauseReturn()
        {
            if (dialogs.Top == ScreenId.Pause)
            {
                HandleDialogEvent(LevelDialogEvent.Return);
            }
        }

        /// <summary>Test hook (Module 41 capture): Buy on Booster purchase or Continue on the continue offer, exactly as a tap on it.</summary>
        internal void PressDialogBuy()
        {
            HandleDialogEvent(dialogs.PressBuy());
            SyncPause();
        }

        /// <summary>Test hook (Module 41 capture): whether the booster button of <paramref name="kind"/> opens Booster purchase now (its "+" at 0).</summary>
        internal bool CanOfferBoosterPurchase(BoosterKind kind) =>
            driver != null && driver.IsRunning && view.CanOfferPurchase(kind) && strip.CanOfferPurchase;

        /// <summary>Test hook (Module 41 capture): a tap on the booster button of <paramref name="kind"/> that uses it, as the tap does; false when it cannot be used now.</summary>
        internal bool UseBooster(BoosterKind kind)
        {
            if (driver == null || !driver.IsRunning || dialogs.IsOpen || !view.TryPressBooster(kind, out var input))
            {
                return false;
            }

            driver.Enqueue(input);
            return true;
        }

        /// <summary>Test hook (Module 41 capture): the booster's green "+" at 0, as the tap does: Booster purchase opens and holds the level.</summary>
        internal bool OpenBoosterPurchase(BoosterKind kind)
        {
            if (!CanOfferBoosterPurchase(kind) || dialogs.IsOpen)
            {
                return false;
            }

            dialogs.OpenPurchase(new BoosterPurchasePresenter(host.Session, BoosterKinds.IdOf(kind)), view.BoosterBar.IconOf(kind));
            SyncPause();
            view.RefreshContinuous(driver.Alpha);
            return true;
        }

        /// <summary>
        /// Test hook (Module 41 capture): the level counts as won now: the win is recorded through the host as the Won
        /// event records it, and the win screen opens as the result does. The board is not cleared; only the dialog is
        /// looked at. False off a campaign level, once reported, or while a dialog is open.
        /// </summary>
        internal bool ShowWinForCapture()
        {
            if (!LevelModeRules.PaysRewards(Mode) || isWinReported || driver == null || dialogs.IsOpen)
            {
                return false;
            }

            isWinReported = true;
            host.LevelWon(driver.Sim.State.Tick);
            dialogs.OpenWin(new WinScreenPresenter(host.Session, request.Level, uiConfig.AdWaitSeconds));
            SyncPause();
            return true;
        }

        /// <summary>
        /// Test hook (Module 41 capture): the continue offer for a loss of <paramref name="kind"/>, as the result opens it on
        /// a campaign level. The simulation is not lost; only the dialogs are looked at. False off a campaign level or
        /// while a dialog is open.
        /// </summary>
        internal bool ShowContinueOfferForCapture(LossKind kind)
        {
            if (!LevelModeRules.OffersContinue(Mode) || driver == null || dialogs.IsOpen)
            {
                return false;
            }

            dialogs.OpenContinue(ContinueOfferPresenter.ForCampaign(host.Session, kind));
            SyncPause();
            return true;
        }

        /// <summary>
        /// Test hook (Module 41 capture): the result overlay's loss panel for <paramref name="reason"/> as a level list run
        /// shows it (Retry only). False before the level is built.
        /// </summary>
        internal bool ShowLossOverlayForCapture(LossReason reason)
        {
            if (view == null || viewCamera == null)
            {
                return false;
            }

            view.Overlay.ShowLost(viewCamera, reason, false);
            return true;
        }

        /// <summary>Test hook (Module 35): the open intro card's tap, exactly as a press on it; false when none is open.</summary>
        internal bool PressIntroCard()
        {
            var dialogEvent = dialogs.CloseIntroCard();
            if (dialogEvent == LevelDialogEvent.None)
            {
                return false;
            }

            HandleDialogEvent(dialogEvent);
            return true;
        }

        /// <summary>
        /// Test hook (Module 35): a tap on Queue column or Slot <paramref name="index"/> through the same tutorial gate
        /// as a real tap, and the Super bot flight's input hold (Module 49). False, sending nothing, when the tap closed
        /// a tutorial step (D87), the flight holds input or the level is not running.
        /// </summary>
        internal bool PressGameplayTap(TapKind kind, int index)
        {
            if (driver == null || !driver.IsRunning || dialogs.IsOpen)
            {
                return false;
            }

            var tap = RouteTutorialTap(new Tap(kind, index), true);
            if (tap.Kind == TapKind.None || (view.IsInputHeld && IsLevelTap(kind)))
            {
                return false;
            }

            switch (kind)
            {
                case TapKind.Column:
                    driver.Enqueue(SimInput.LaunchFromQueue(index));
                    break;
                case TapKind.Slot:
                    driver.Enqueue(SimInput.LaunchFromSlot(index));
                    break;
                default:
                    return false;
            }

            NotifyTutorialTap(tap);
            SyncPause();
            return true;
        }

        /// <summary>Test hook (Module 33): temporary Slot row cells drawn now.</summary>
        internal int TemporaryCellsShown => view != null ? view.Slots.TemporaryCellsShown : 0;

        /// <summary>
        /// Starts the level over: a fresh Sim from the same LevelData, every view
        /// reset from its state, its initial events applied, the driver resumed.
        /// Reuses all pooled view objects. This is the player's restart, so it
        /// also turns development autoplay off (Module 24).
        /// </summary>
        public void Restart()
        {
            SetAuto(false);
            dialogs?.CloseAll();
            RestartRun();
        }

        // The restart itself; autoplay's own restart after a Won or Lost overlay calls it directly and stays on.
        private void RestartRun()
        {
            autoplay?.Reset();
            autoRestartSeconds = 0f;
            isWinReported = false;
            // Every sound of the old run stops; the music keeps playing and comes back from a win or loss duck.
            sound.StopEffects();
            sound.RestoreMusic();
            var sim = new Sim(level, config);
            driver.Reset(sim);
            view.Rebuild(sim.State);
            var initialEvents = sim.InitialEvents;
            for (var i = 0; i < initialEvents.Count; i++)
            {
                view.Handle(initialEvents[i]);
            }

            view.RefreshContinuous(0f);

            // Module 35: the intro cards and forced steps of a campaign level, again after every restart and retry.
            BeginIntro();
        }
    }
}
