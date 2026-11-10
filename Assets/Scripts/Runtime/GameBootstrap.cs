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

        // A campaign level hosted by the map: its result goes to the host.
        private bool IsCampaign => host != null && !request.IsDevPicker;

        private void Awake()
        {
            try
            {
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
            catch
            {
                enabled = false;
                throw;
            }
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
            sprites = new SpriteLibrary(spriteMaterial, gameplaySprites, effectsConfig);

            // Under this object, not under a level's "Game" object, so voices and music outlive restarts and the level
            // list. Browsers block audio until the first user gesture, so on WebGL the music waits for the first tap.
            sound = new SoundPlayer(transform, soundConfig, Application.platform == RuntimePlatform.WebGLPlayer);
        }

        // Start: the host (if any) has attached by now. Applies the saved mute, builds the development tools, then
        // starts the requested level, the scene's level, or the level list.
        private void StartRun()
        {
            settings = host != null ? host.Settings : LoadLocalSettings();
            sound.SetMuted(settings.IsMuted);

            var isPickerActive = host != null ? request.IsDevPicker : IsPickerActive();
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

            // A malformed or invalid level file (Loop Blast > Dev > Play Level..., Module 29) is reported as a
            // failed level with its message; Update does nothing without a view. Hosted, the map takes over again.
            var levelToStart = host != null ? request.LevelName : ResolveLevelName();
            try
            {
                StartLevel(levelToStart);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is FormatException
                || exception is InvalidOperationException || exception is System.IO.FileNotFoundException)
            {
                Debug.LogError($"Level '{levelToStart}' could not be started: {exception.Message}");
                host?.LeaveLevel();
            }
        }

        // Without the Menu scene: the settings record from the same storage, so mute is kept between levels too.
        private GameSettings LoadLocalSettings()
        {
            localSettings = new SettingsStore(new PlayerPrefsTextStorage(), SaveKeys.Settings, Debug.LogWarning);
            return localSettings.Load();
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

        // The readout and the Dev menu's offers: Levels while a level runs from the list, Auto with the perf tools
        // (never on a campaign level, whose result the map records), Map while the map hosts the level list.
        private void ShowDevTools(bool arePerfToolsShown, bool isInLevel)
        {
            fpsReadout?.Show(arePerfToolsShown);
            devMenu?.SetItems(picker != null && isInLevel, arePerfToolsShown && autoplay != null && !IsCampaign,
                host != null && request.IsDevPicker);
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
                if (view.Mode == BoosterMode.None && !view.Overlay.IsVisible && autoplay.TryChoose(driver.Sim.State, out var autoInput))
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
                view.Build(level, simConfig.BoosterCounts);
                view.SetLevelContext(TierOf(levelToLoad), IsCampaign);
                view.MuteButton.SetMuted(sound.IsMuted);
                driver = new SimDriver(view, simConfig.MaxStepsPerFrame);
                tapInput = new TapInput(
                    viewCamera, view.Overlay, view.Slots, view.Queue, view.BoosterBar, view.HandBanner, view.PickBanner, view.Board,
                    view.MuteButton, devMenu);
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

        // The tier that tints the level UI: the request's on a campaign level; otherwise the campaign table's for a
        // level_NNN file (the in-memory session of a scene run on its own), Normal for every other level.
        private DifficultyTier TierOf(string levelToLoad)
        {
            if (IsCampaign)
            {
                return request.Tier;
            }

            if (localSession == null)
            {
                localSession = new MetaSession(new SystemClock(), new VolatileSaveStore(), MetaConfig.Default, UnlockSchedule.Default,
                    LevelTierTable.Default, null);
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
        /// </summary>
        private void DestroyGame()
        {
            view?.Dispose();
            if (gameRoot != null)
            {
                // Destroy runs at the end of the frame; inactive now, so nothing renders or is hit-tested meanwhile.
                gameRoot.gameObject.SetActive(false);
                Destroy(gameRoot.gameObject);
            }

            gameRoot = null;
            view = null;
            driver = null;
            tapInput = null;
            level = null;
        }

        private void ReturnToList()
        {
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
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                // The first gesture lets a browser play audio: music waiting for it starts now (WebGL).
                sound.OnUserGesture();
            }

            sound.Update(Time.unscaledDeltaTime);
            fpsReadout?.AddFrame(Time.unscaledDeltaTime);

            if (view == null)
            {
                if (picker == null)
                {
                    // A hosted level that failed to start: the map takes over.
                    return;
                }

                // Only the level list is up; without a picker there is never a frame with no level.
                FrameForLevelList();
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

            var tap = tapInput.Poll(view.Mode);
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
                    if (IsCampaign)
                    {
                        host.MapAfterLoss();
                    }

                    return;
                case TapKind.Mute:
                    var isMuted = sound.ToggleMute();
                    view.MuteButton.SetMuted(isMuted);
                    SaveSettings(settings.WithMuted(isMuted));
                    if (!isMuted)
                    {
                        sound.Play(SoundCue.UiTap);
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
                case TapKind.Column:
                    driver.Enqueue(SimInput.LaunchFromQueue(tap.Index));
                    break;
                case TapKind.Booster:
                    var modeBefore = view.Mode;
                    if (driver.IsRunning && view.TryPressBooster((BoosterKind)tap.Index, out input))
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

            if (UpdateAutoplay())
            {
                return;
            }

            driver.Advance(Time.deltaTime);
            ReportWin();
            view.Animate(Time.deltaTime);
            view.RefreshContinuous(driver.Alpha);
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
            if (isWinReported || !IsCampaign || driver.IsRunning || driver.Sim.State.Phase != SimPhase.Won)
            {
                return;
            }

            isWinReported = true;
            host.LevelWon(driver.Sim.State.Tick);
        }

        // The result's main button: Continue to the map or Retry through the heart check when hosted, else restart.
        private void PressResultPrimary()
        {
            if (!IsCampaign)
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
            sound?.Dispose();
            sprites?.Dispose();
            sprites = null;
        }

        /// <summary>Test hook (Module 30 Play Mode smoke test): the driver of the running level, or null.</summary>
        internal SimDriver Driver => driver;

        /// <summary>Test hook: the running level's data, or null.</summary>
        internal LevelData Level => level;

        /// <summary>Test hook: the simulation configuration the levels run with.</summary>
        internal SimConfigData Config => config;

        /// <summary>Test hook: true while the Won or Lost overlay shows.</summary>
        internal bool IsOverlayVisible => view != null && view.Overlay.IsVisible;

        /// <summary>Test hook (Module 31): the result's main button, exactly as a tap on it.</summary>
        internal void PressResultButton() => PressResultPrimary();

        /// <summary>
        /// Starts the level over: a fresh Sim from the same LevelData, every view
        /// reset from its state, its initial events applied, the driver resumed.
        /// Reuses all pooled view objects. This is the player's restart, so it
        /// also turns development autoplay off (Module 24).
        /// </summary>
        public void Restart()
        {
            SetAuto(false);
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
        }
    }
}
