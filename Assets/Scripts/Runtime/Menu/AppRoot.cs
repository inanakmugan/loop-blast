using System;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;
using LoopBlast.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The app root (Module 31), the one object of the Menu scene, which is the
    /// first scene of a build and is never unloaded: the Game scene loads
    /// additively over it and unloads on return, so the app root lives for the
    /// whole run without DontDestroyOnLoad. It owns the clock, the save store,
    /// the settings record and MetaSession, builds the map and its dialogs from
    /// code, and hosts every campaign level (<see cref="ILevelHost"/>).
    /// Handshake without statics or Find: Unity raises sceneLoaded after the new
    /// scene's Awake and OnEnable and before its Start, so the app root hands
    /// GameBootstrap its <see cref="LevelRequest"/> before the level starts.
    /// While a level runs, the menu's camera and views are switched off.
    /// Development builds get a Dev button on the map with the level list and
    /// Clear Saved Data; level list runs never touch MetaSession or the save.
    /// </summary>
    public sealed class AppRoot : MonoBehaviour, ILevelHost
    {
        /// <summary>The scene loaded additively for every level.</summary>
        public const string GameSceneName = "Game";

        private const string MenuRootName = "Menu";

        [SerializeField] private UiConfig uiConfig;
        [SerializeField] private EffectsConfig effectsConfig;
        [SerializeField] private Material spriteMaterial;
        [SerializeField] private GameplaySprites gameplaySprites;
        [SerializeField] private Camera menuCamera;

        private readonly ScreenStack stack = new ScreenStack();
        private IClock clock;
        private TextSaveStore store;
        private SettingsStore settingsStore;
        private GameSettings settings;
        private MetaSession session;
        private MapPresenter mapPresenter;
        private TopBarPresenter topBarPresenter;
        private LevelLoopPresenter loop;
        private HeartRefillPresenter refillPresenter;

        private SpriteLibrary sprites;
        private Transform menuRoot;
        private SpriteRenderer background;
        private SpriteRenderer backdrop;
        private MapView mapView;
        private HeartRefillDialogView refillView;
        private DevPanelView devPanel;

        private bool isLoading;
        private Scene gameScene;
        private AsyncOperation unloading;
        private LevelRequest request;
        private int previousCurrentLevel;
        private int lastPlayedLevel;
        private int pendingRefillLevel;

        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea;

        /// <inheritdoc />
        public GameSettings Settings => settings;

        /// <summary>Test hook: the session of this run.</summary>
        internal MetaSession Session => session;

        /// <summary>Test hook: the map screen.</summary>
        internal MapView Map => mapView;

        /// <summary>Test hook: true while a Game scene is loading, loaded or unloading.</summary>
        internal bool IsInLevel => isLoading || unloading != null || gameScene.IsValid();

        /// <summary>Test hook: what the Play button does.</summary>
        internal void PressPlay() => StartCampaign(mapPresenter.CurrentLevel);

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

        private void Initialize()
        {
            if (uiConfig == null || effectsConfig == null || gameplaySprites == null || spriteMaterial == null || menuCamera == null)
            {
                throw new InvalidOperationException("AppRoot is missing an asset or its camera; run Loop Blast > Setup Menu Scene.");
            }

            var uiErrors = uiConfig.Validate();
            if (uiErrors.Count > 0)
            {
                throw new InvalidOperationException($"UiConfig is invalid: {string.Join(" ", uiErrors)}");
            }

            clock = new SystemClock();
            var storage = new PlayerPrefsTextStorage();
            store = new TextSaveStore(storage, SaveKeys.MetaState, SaveKeys.MetaStateBackup, MetaConfig.Default, LevelTierTable.Default, clock,
                Debug.LogWarning);
            settingsStore = new SettingsStore(storage, SaveKeys.Settings, Debug.LogWarning);
            settings = settingsStore.Load();
            CreateSession();
            if (Debug.isDebugBuild)
            {
                // WebGL may report UTC here; read in a phone browser's console (a .jslib may follow in Module 34).
                Debug.Log($"Clock: local UTC offset {clock.LocalUtcOffset}");
            }

            menuCamera.orthographic = true;
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = Layout.BackgroundColor;

            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            menuRoot = new GameObject(MenuRootName).transform;
            menuRoot.SetParent(transform, false);
            sprites = new SpriteLibrary(spriteMaterial, gameplaySprites, effectsConfig);
            background = sprites.MakeSprite(menuRoot, "Background", sprites.BackgroundGradient, Color.white, UiLayout.Sorting.Background);
            mapView = new MapView(menuRoot, sprites, uiConfig, mapPresenter, Debug.isDebugBuild);
            backdrop = sprites.MakeSquare(menuRoot, "Backdrop", uiConfig.BackdropColor, Vector2.one, UiLayout.Sorting.Backdrop);
            backdrop.gameObject.SetActive(false);
            refillView = new HeartRefillDialogView(menuRoot, sprites, uiConfig);
            if (Debug.isDebugBuild)
            {
                devPanel = new DevPanelView(menuRoot, sprites, uiConfig);
            }

            stack.ShowFull(ScreenId.Map);
            UpdateLayout(true);
            OpenMap();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnDestroy()
        {
            sprites?.Dispose();
            sprites = null;
        }

        private void CreateSession()
        {
            session = new MetaSession(clock, store, MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, null);
            if (session.RecoveredLossLevel != MetaState.NoPendingAttempt)
            {
                Debug.Log($"Level {session.RecoveredLossLevel} was left unfinished last time; it counted as a loss.");
            }

            mapPresenter = new MapPresenter(session);
            topBarPresenter = new TopBarPresenter(session, clock);
            loop = new LevelLoopPresenter(session);
            previousCurrentLevel = session.CurrentLevel;
        }

        private void Update()
        {
            if (unloading != null)
            {
                if (!unloading.isDone)
                {
                    return;
                }

                FinishUnload();
            }

            if (isLoading || gameScene.IsValid())
            {
                return;
            }

            var deltaSeconds = Time.unscaledDeltaTime;
            UpdateLayout(false);
            var input = UiPointer.Read(menuCamera, false);
            if (input.IsBack)
            {
                Back();
            }
            else
            {
                switch (stack.Top)
                {
                    case ScreenId.Map:
                        HandleMap(mapView.Poll(input));
                        break;
                    case ScreenId.HeartRefill:
                        HandleRefill(refillView.Poll(input));
                        break;
                    case ScreenId.DevPanel:
                        HandleDev(devPanel.Poll(input));
                        break;
                }
            }

            if (refillPresenter != null)
            {
                HandleRefillOutcome(refillPresenter.Advance(deltaSeconds));
                if (refillPresenter != null)
                {
                    refillView.Refresh(refillPresenter.Model());
                }
            }

            mapView.TopBar.Refresh(topBarPresenter.Hearts(), topBarPresenter.Coins);
            mapView.Animate(deltaSeconds);
            refillView.Animate(deltaSeconds);
            devPanel?.Animate(deltaSeconds);
            UpdateBackdrop();
        }

        // The screen changed (or the menu came back): frame the camera like a level and place every view.
        private void UpdateLayout(bool force)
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
            var screen = ScreenLayout.Compute(new Vector2(width, height), safeArea);
            menuCamera.orthographicSize = screen.OrthographicSize;
            var cameraTransform = menuCamera.transform;
            cameraTransform.position = new Vector3(screen.CameraPosition.x, screen.CameraPosition.y, cameraTransform.position.z);

            var layout = MenuLayout.From(screen);
            var visible = layout.Visible;
            var gradientHeight = Layout.BackgroundGradientHeight * visible.height / (2f * Layout.ReferenceHalfHeight);
            background.transform.localScale = SpriteLibrary.FitScale(background.sprite, Mathf.Max(Layout.BackgroundGradientWidth, visible.width), gradientHeight);
            background.transform.localPosition = visible.center;
            backdrop.transform.localPosition = visible.center;
            backdrop.transform.localScale = new Vector3(visible.width, visible.height, 1f);
            mapView.ApplyLayout(layout);
            refillView.ApplyLayout(layout);
            devPanel?.ApplyLayout(layout);
        }

        private void UpdateBackdrop()
        {
            var alpha = Mathf.Max(refillView.Alpha, devPanel != null ? devPanel.Alpha : 0f);
            var isShown = alpha > 0f;
            if (backdrop.gameObject.activeSelf != isShown)
            {
                backdrop.gameObject.SetActive(isShown);
            }

            if (isShown)
            {
                var color = uiConfig.BackdropColor;
                color.a *= alpha;
                backdrop.color = color;
            }
        }

        private void OpenMap()
        {
            var opening = mapPresenter.Opening(previousCurrentLevel);
            mapView.Open(opening);
            if (!opening.IsMarkerMoving && lastPlayedLevel > 0)
            {
                // A replayed won level: the map stays on it.
                mapView.CenterOn(lastPlayedLevel);
            }

            previousCurrentLevel = session.CurrentLevel;
            lastPlayedLevel = 0;
        }

        private void Back()
        {
            switch (stack.Top)
            {
                case ScreenId.HeartRefill:
                    CloseRefill();
                    break;
                case ScreenId.DevPanel:
                    CloseDevPanel();
                    break;
            }
        }

        private void HandleMap(MapAction action)
        {
            switch (action)
            {
                case MapAction.Play:
                    StartCampaign(mapPresenter.CurrentLevel);
                    break;
                case MapAction.Node:
                    if (mapPresenter.TryPick(mapView.TappedLevel, out var level))
                    {
                        StartCampaign(level);
                    }

                    break;
                case MapAction.AddHearts:
                    OpenRefill(0);
                    break;
                case MapAction.Dev:
                    if (devPanel != null && stack.Push(ScreenId.DevPanel))
                    {
                        devPanel.Open();
                    }

                    break;
            }
        }

        private void HandleRefill(HeartRefillAction action)
        {
            switch (action)
            {
                case HeartRefillAction.Ad:
                    refillPresenter?.TapAd();
                    break;
                case HeartRefillAction.Refill:
                    if (refillPresenter != null)
                    {
                        HandleRefillOutcome(refillPresenter.TapRefill());
                    }

                    break;
                case HeartRefillAction.Close:
                    CloseRefill();
                    break;
            }
        }

        private void HandleRefillOutcome(RefillOutcome outcome)
        {
            if (outcome != RefillOutcome.StartLevel)
            {
                return;
            }

            var level = refillPresenter.PlayLevel;
            CloseRefill();
            StartCampaign(level);
        }

        private void HandleDev(DevPanelAction action)
        {
            switch (action)
            {
                case DevPanelAction.Levels:
                    CloseDevPanel();
                    previousCurrentLevel = session.CurrentLevel;
                    LoadGame(LevelRequest.DevPicker());
                    break;
                case DevPanelAction.ClearSavedData:
                    ClearSavedData();
                    CloseDevPanel();
                    break;
                case DevPanelAction.Close:
                    CloseDevPanel();
                    break;
            }
        }

        private void OpenRefill(int playLevel)
        {
            if (!stack.Push(ScreenId.HeartRefill))
            {
                return;
            }

            refillPresenter = new HeartRefillPresenter(session, clock, uiConfig.AdWaitSeconds, playLevel);
            refillView.Refresh(refillPresenter.Model());
            refillView.Open();
        }

        private void CloseRefill()
        {
            stack.Close(ScreenId.HeartRefill);
            refillPresenter = null;
            refillView.Close();
        }

        private void CloseDevPanel()
        {
            stack.Close(ScreenId.DevPanel);
            devPanel?.Close();
        }

        // Development only: the saved progress (not the settings record) is deleted and a new player starts.
        private void ClearSavedData()
        {
            store.Delete();
            CreateSession();
            mapView.SetPresenter(mapPresenter);
            mapView.TopBar.Invalidate();
            OpenMap();
            Debug.Log("Dev: saved progress cleared; a new player starts (settings kept).");
        }

        // Play, a node, or Heart refill after a refill from Play: the heart check, then the level or Heart refill.
        private void StartCampaign(int level)
        {
            if (IsInLevel)
            {
                return;
            }

            var currentBefore = session.CurrentLevel;
            switch (loop.Play(level))
            {
                case PlayOutcome.Started:
                    previousCurrentLevel = currentBefore;
                    lastPlayedLevel = level;
                    LoadGame(LevelRequest.Campaign(level, session.Tiers.TierOf(level)));
                    break;
                case PlayOutcome.NeedsHearts:
                    OpenRefill(level);
                    break;
            }
        }

        private void LoadGame(LevelRequest levelRequest)
        {
            if (IsInLevel)
            {
                return;
            }

            request = levelRequest;
            isLoading = true;
            if (SceneManager.LoadSceneAsync(GameSceneName, LoadSceneMode.Additive) == null)
            {
                isLoading = false;
                Debug.LogError($"The {GameSceneName} scene is not in the build scene list; run Loop Blast > Setup Menu Scene.");
            }
        }

        // After the Game scene's Awake and OnEnable, before its Start: the level request goes in now.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!isLoading || scene.name != GameSceneName)
            {
                return;
            }

            isLoading = false;
            gameScene = scene;
            GameBootstrap bootstrap = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out bootstrap))
                {
                    break;
                }
            }

            if (bootstrap == null)
            {
                Debug.LogError($"The {GameSceneName} scene has no GameBootstrap; run Loop Blast > Setup Game Scene.");
                LeaveLevel();
                return;
            }

            bootstrap.Attach(this, request);
            SceneManager.SetActiveScene(scene);
            SetMenuShown(false);
        }

        private void UnloadGame()
        {
            if (!gameScene.IsValid() || unloading != null)
            {
                return;
            }

            unloading = SceneManager.UnloadSceneAsync(gameScene);
            if (unloading == null)
            {
                Debug.LogError($"The {GameSceneName} scene could not be unloaded.");
                FinishUnload();
            }
        }

        private void FinishUnload()
        {
            unloading = null;
            gameScene = default;
            SceneManager.SetActiveScene(gameObject.scene);
            SetMenuShown(true);
            UpdateLayout(true);
            OpenMap();
            if (pendingRefillLevel > 0)
            {
                var level = pendingRefillLevel;
                pendingRefillLevel = 0;
                OpenRefill(level);
            }
        }

        private void SetMenuShown(bool isShown)
        {
            menuRoot.gameObject.SetActive(isShown);
            menuCamera.gameObject.SetActive(isShown);
        }

        /// <inheritdoc />
        public void SaveSettings(GameSettings value)
        {
            settings = value ?? throw new ArgumentNullException(nameof(value));
            settingsStore.Save(settings);
        }

        /// <inheritdoc />
        public void LevelWon(int ticks)
        {
            if (!request.IsDevPicker)
            {
                loop.RecordWin(ticks);
            }
        }

        /// <inheritdoc />
        public void ContinueAfterWin()
        {
            loop.ContinueAfterWin();
            UnloadGame();
        }

        /// <inheritdoc />
        public bool RetryAfterLoss()
        {
            if (request.IsDevPicker)
            {
                return true;
            }

            if (loop.ChooseAfterLoss(LossChoice.Retry) == AfterLevel.RestartInPlace)
            {
                return true;
            }

            pendingRefillLevel = loop.ActiveLevel;
            UnloadGame();
            return false;
        }

        /// <inheritdoc />
        public void MapAfterLoss()
        {
            if (!request.IsDevPicker)
            {
                loop.ChooseAfterLoss(LossChoice.Map);
            }

            UnloadGame();
        }

        /// <inheritdoc />
        public void LeaveLevel()
        {
            if (!request.IsDevPicker)
            {
                loop.Abandon();
            }

            UnloadGame();
        }
    }
}
