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
    /// Development builds get a Dev button on the map with the level list,
    /// Clear Saved Data and the Dev boosters toggle; level list runs never touch
    /// MetaSession or the save.
    /// Module 32: it also owns the one SoundPlayer of the run (music starts on
    /// the map and plays on through every level), the map's settings panel and
    /// Credits page, the demo shop with its coin burst, the coin-pack card over
    /// Heart refill, and a notice for a level that could not be loaded.
    /// </summary>
    public sealed class AppRoot : MonoBehaviour, ILevelHost
    {
        /// <summary>The scene loaded additively for every level.</summary>
        public const string GameSceneName = "Game";

        /// <summary>The Resources path of the Credits text (Loop Blast > UI > Update Credits Text writes it).</summary>
        public const string CreditsResource = "Credits";

        private const string MenuRootName = "Menu";

        [SerializeField] private UiConfig uiConfig;
        [SerializeField] private EffectsConfig effectsConfig;
        [SerializeField] private SoundConfig soundConfig;
        [SerializeField] private Material spriteMaterial;
        [SerializeField] private GameplaySprites gameplaySprites;
        [SerializeField] private Camera menuCamera;

        private readonly ScreenStack stack = new ScreenStack();
        private IClock clock;
        private TextSaveStore store;
        private SettingsStore settingsStore;
        private GameSettings settings;
        private MetaSession session;
        private SoundPlayer sound;
        private MapPresenter mapPresenter;
        private TopBarPresenter topBarPresenter;
        private LevelLoopPresenter loop;
        private HeartRefillPresenter refillPresenter;
        private PausePresenter settingsPresenter;
        private ShopPresenter shopPresenter;
        private CoinPackCardPresenter cardPresenter;

        private SpriteLibrary sprites;
        private Transform menuRoot;
        private SpriteRenderer background;
        private SpriteRenderer backdrop;
        private SpriteRenderer backdropOver;
        private MapView mapView;
        private HeartRefillDialogView refillView;
        private DevPanelView devPanel;
        private SettingsPanelView settingsView;
        private CreditsDialogView creditsView;
        private ShopDialogView shopView;
        private CoinPackCardView cardView;
        private NoticeDialogView noticeView;
        private CoinBurstView coinBurst;

        private bool isLoading;
        private Scene gameScene;
        private AsyncOperation unloading;
        private LevelRequest request;
        private int previousCurrentLevel;
        private int lastPlayedLevel;
        private int pendingRefillLevel;
        private int pendingNoticeLevel;
        private bool isDevBoosters;

        // The Dev panel's "Set current level" choice (Module 33), starting at the current level each time it opens.
        private int devLevel = 1;

        // Coins already credited by the shop but not yet shown: the top bar counts them when the burst lands.
        private int heldBackCoins;

        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea;

        /// <inheritdoc />
        public GameSettings Settings => settings;

        /// <inheritdoc />
        public SoundPlayer Sound => sound;

        /// <inheritdoc />
        public MetaSession Session => session;

        /// <summary>Test hook: the map screen.</summary>
        internal MapView Map => mapView;

        /// <summary>Test hook: true while a Game scene is loading, loaded or unloading.</summary>
        internal bool IsInLevel => isLoading || unloading != null || gameScene.IsValid();

        /// <summary>Test hook: the entry on top of the menu's screen stack.</summary>
        internal ScreenId TopScreen => stack.Top;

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
            if (uiConfig == null || effectsConfig == null || soundConfig == null || gameplaySprites == null || spriteMaterial == null
                || menuCamera == null)
            {
                throw new InvalidOperationException("AppRoot is missing an asset or its camera; run Loop Blast > Setup Menu Scene.");
            }

            var uiErrors = uiConfig.Validate();
            if (uiErrors.Count > 0)
            {
                throw new InvalidOperationException($"UiConfig is invalid: {string.Join(" ", uiErrors)}");
            }

            var soundErrors = soundConfig.Validate();
            if (soundErrors.Count > 0)
            {
                throw new InvalidOperationException($"SoundConfig is invalid: {string.Join(" ", soundErrors)}");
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

            // The run's one SoundPlayer, under this object, so it outlives every level (Module 32). Browsers block
            // audio until the first user gesture, so on WebGL the music waits for the first press.
            sound = new SoundPlayer(transform, soundConfig, Application.platform == RuntimePlatform.WebGLPlayer);
            sound.SetMuted(settings.IsMuted);
            sound.SetVolumes(settings.MusicVolume, settings.EffectsVolume);

            menuRoot = new GameObject(MenuRootName).transform;
            menuRoot.SetParent(transform, false);
            sprites = new SpriteLibrary(spriteMaterial, gameplaySprites, effectsConfig);
            background = sprites.MakeSprite(menuRoot, "Background", sprites.BackgroundGradient, Color.white, UiLayout.Sorting.Background);
            mapView = new MapView(menuRoot, sprites, uiConfig, mapPresenter, Debug.isDebugBuild);
            backdrop = sprites.MakeSquare(menuRoot, "Backdrop", uiConfig.BackdropColor, Vector2.one, UiLayout.Sorting.Backdrop);
            backdrop.gameObject.SetActive(false);
            backdropOver = sprites.MakeSquare(menuRoot, "BackdropOver", uiConfig.BackdropColor, Vector2.one, UiLayout.Sorting.BackdropOver);
            backdropOver.gameObject.SetActive(false);
            refillView = new HeartRefillDialogView(menuRoot, sprites, uiConfig);
            settingsView = new SettingsPanelView(menuRoot, sprites, uiConfig, UiLayout.Sorting.Dialog);
            var credits = Resources.Load<TextAsset>(CreditsResource);
            if (credits == null)
            {
                Debug.LogWarning($"Resources/{CreditsResource}.txt is missing; run Loop Blast > UI > Update Credits Text.");
            }

            creditsView = new CreditsDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.DialogOver, credits != null ? credits.text : null);
            shopView = new ShopDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.Dialog, session.Config.CoinPacks.Count);
            cardView = new CoinPackCardView(menuRoot, sprites, uiConfig, UiLayout.Sorting.DialogOver);
            noticeView = new NoticeDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.Dialog);
            coinBurst = new CoinBurstView(menuRoot, sprites, uiConfig);
            if (Debug.isDebugBuild)
            {
                devPanel = new DevPanelView(menuRoot, sprites, uiConfig);
            }

            stack.ShowFull(ScreenId.Map);
            UpdateLayout(true);
            OpenMap();

            // From the first map the music loops for the whole run, through every level (D66; on WebGL from the first press).
            sound.StartMusic();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnApplicationPause(bool isPaused)
        {
            // Android: silence everything while the app is in the background (the Game scene does the same for its own sound).
            if (sound != null && Application.platform == RuntimePlatform.Android)
            {
                sound.SetPaused(isPaused);
            }
        }

        private void OnDestroy()
        {
            sound?.Dispose();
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
            shopPresenter = new ShopPresenter(session);
            previousCurrentLevel = session.CurrentLevel;
        }

        private void Update()
        {
            var deltaSeconds = Time.unscaledDeltaTime;

            // The run's sound, also while a level runs: the first press lets a browser play the waiting music.
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                sound.OnUserGesture();
            }

            sound.Update(deltaSeconds);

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

            UpdateLayout(false);
            var input = UiPointer.Read(menuCamera, false);
            if (input.IsBack)
            {
                Back();
            }
            else
            {
                PollTop(input);
            }

            if (refillPresenter != null)
            {
                HandleRefillOutcome(refillPresenter.Advance(deltaSeconds));
                if (refillPresenter != null)
                {
                    refillView.Refresh(refillPresenter.Model());
                }
            }

            if (coinBurst.Advance(deltaSeconds))
            {
                heldBackCoins = 0;
            }

            mapView.TopBar.Refresh(topBarPresenter.Hearts(), Math.Max(0, topBarPresenter.Coins - heldBackCoins));
            mapView.Animate(deltaSeconds);
            refillView.Animate(deltaSeconds);
            settingsView.Animate(deltaSeconds);
            creditsView.Animate(deltaSeconds);
            shopView.Animate(deltaSeconds);
            cardView.Animate(deltaSeconds);
            noticeView.Animate(deltaSeconds);
            devPanel?.Animate(deltaSeconds);
            UpdateBackdrops();
        }

        private void PollTop(in UiPointer input)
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
                case ScreenId.Settings:
                    HandleSettings(settingsView.Poll(input));
                    break;
                case ScreenId.Credits:
                    if (creditsView.Poll(input))
                    {
                        Tap();
                        CloseCredits();
                    }

                    break;
                case ScreenId.Shop:
                    HandleShop(shopView.Poll(input));
                    break;
                case ScreenId.CoinPackCard:
                    HandleCard(cardView.Poll(input));
                    break;
                case ScreenId.Notice:
                    if (noticeView.Poll(input))
                    {
                        Tap();
                        CloseNotice();
                    }

                    break;
            }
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
            Cover(backdrop, visible);
            Cover(backdropOver, visible);
            mapView.ApplyLayout(layout);
            refillView.ApplyLayout(layout);
            settingsView.ApplyLayout(layout);
            creditsView.ApplyLayout(layout);
            shopView.ApplyLayout(layout);
            cardView.ApplyLayout(layout);
            noticeView.ApplyLayout(layout);
            devPanel?.ApplyLayout(layout);
        }

        private static void Cover(SpriteRenderer dim, Rect visible)
        {
            dim.transform.localPosition = visible.center;
            dim.transform.localScale = new Vector3(visible.width, visible.height, 1f);
        }

        // One dim under the first dialog, a second under a dialog stacked on it (the card, Credits).
        private void UpdateBackdrops()
        {
            var alpha = Mathf.Max(Mathf.Max(refillView.Alpha, settingsView.Alpha), Mathf.Max(shopView.Alpha, noticeView.Alpha));
            if (devPanel != null)
            {
                alpha = Mathf.Max(alpha, devPanel.Alpha);
            }

            ShowBackdrop(backdrop, alpha);
            ShowBackdrop(backdropOver, Mathf.Max(cardView.Alpha, creditsView.Alpha));
        }

        private void ShowBackdrop(SpriteRenderer dim, float alpha)
        {
            var isShown = alpha > 0f;
            if (dim.gameObject.activeSelf != isShown)
            {
                dim.gameObject.SetActive(isShown);
            }

            if (isShown)
            {
                var color = uiConfig.BackdropColor;
                color.a *= alpha;
                dim.color = color;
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

            // Back from a win or loss jingle: the ducked music returns; it never restarts (Module 32).
            sound.RestoreMusic();
        }

        private void Tap() => sound.Play(SoundCue.UiTap);

        private void Back()
        {
            var isClosed = true;
            switch (stack.Top)
            {
                case ScreenId.HeartRefill:
                    CloseRefill();
                    break;
                case ScreenId.DevPanel:
                    CloseDevPanel();
                    break;
                case ScreenId.Settings:
                    CloseSettings();
                    break;
                case ScreenId.Credits:
                    CloseCredits();
                    break;
                case ScreenId.Shop:
                    CloseShop();
                    break;
                case ScreenId.CoinPackCard:
                    CloseCard();
                    break;
                case ScreenId.Notice:
                    CloseNotice();
                    break;
                default:
                    isClosed = false;
                    break;
            }

            if (isClosed)
            {
                Tap();
            }
        }

        private void HandleMap(MapAction action)
        {
            if (action != MapAction.None)
            {
                Tap();
            }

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
                case MapAction.Shop:
                    OpenShop();
                    break;
                case MapAction.Settings:
                    OpenSettings();
                    break;
                case MapAction.Dev:
                    if (devPanel != null && stack.Push(ScreenId.DevPanel))
                    {
                        devPanel.SetDevBoosters(isDevBoosters);
                        devLevel = session.CurrentLevel;
                        devPanel.SetPendingLevel(devLevel);
                        devPanel.Open();
                    }

                    break;
            }
        }

        private void HandleRefill(HeartRefillAction action)
        {
            if (action != HeartRefillAction.None)
            {
                Tap();
            }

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
            switch (outcome)
            {
                case RefillOutcome.NeedsCoins:
                    // D25: the coin-pack card over Heart refill; after buying the player taps Refill again.
                    OpenCard(refillPresenter.CoinPackCard());
                    break;
                case RefillOutcome.StartLevel:
                    var level = refillPresenter.PlayLevel;
                    CloseRefill();
                    StartCampaign(level);
                    break;
            }
        }

        private void HandleDev(DevPanelAction action)
        {
            if (action != DevPanelAction.None)
            {
                Tap();
            }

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
                case DevPanelAction.DevBoosters:
                    // Development only, kept for this run (Module 32): campaign levels then use the D34 counts.
                    isDevBoosters = !isDevBoosters;
                    devPanel.SetDevBoosters(isDevBoosters);
                    Debug.Log($"Dev: development booster counts {(isDevBoosters ? "on" : "off")} for campaign levels.");
                    break;
                case DevPanelAction.LevelMinusTen:
                case DevPanelAction.LevelMinus:
                case DevPanelAction.LevelPlus:
                case DevPanelAction.LevelPlusTen:
                    devLevel = Mathf.Clamp(devLevel + DevPanelView.StepOf(action), 1, session.Tiers.LevelCount);
                    devPanel.SetPendingLevel(devLevel);
                    break;
                case DevPanelAction.SetCurrentLevel:
                    DevSetCurrentLevel(devLevel);
                    CloseDevPanel();
                    break;
                case DevPanelAction.ResetTutorials:
                    DevSetTutorialsSeen(false);
                    CloseDevPanel();
                    break;
                case DevPanelAction.Close:
                    CloseDevPanel();
                    break;
            }
        }

        /// <summary>
        /// Development only (Module 33): <paramref name="level"/> becomes the current level, earlier levels won,
        /// no coins or rewards; saved, and the map is drawn again with no marker walk. Also the Play Mode tests' way
        /// to reach a level.
        /// </summary>
        internal void DevSetCurrentLevel(int level)
        {
            session.DevSetCurrentLevel(level);
            previousCurrentLevel = session.CurrentLevel;
            lastPlayedLevel = 0;
            mapView.SetPresenter(mapPresenter);
            mapView.TopBar.Invalidate();
            OpenMap();
            Debug.Log($"Dev: current level set to {session.CurrentLevel}.");
        }

        /// <summary>
        /// Development only (Module 35): with <paramref name="isSeen"/> false, "Reset tutorials" (every step and intro
        /// card shows again); with true every one counts as seen, which the Play Mode tests use to play recorded runs
        /// without the tutorial holding them. Saved.
        /// </summary>
        internal void DevSetTutorialsSeen(bool isSeen)
        {
            session.DevSetTutorialsSeen(isSeen);
            Debug.Log(isSeen ? "Dev: every tutorial step and intro card counts as seen." : "Dev: tutorials and intro cards reset; they show again.");
        }

        private void HandleSettings(SettingsAction action)
        {
            switch (action)
            {
                case SettingsAction.Resume:
                    Tap();
                    CloseSettings();
                    break;
                case SettingsAction.Credits:
                    Tap();
                    if (stack.Push(ScreenId.Credits))
                    {
                        creditsView.Open();
                    }

                    break;
                case SettingsAction.ToggleSound:
                    settingsPresenter.ToggleSound();
                    settingsView.Refresh(settingsPresenter);
                    sound.SetMuted(settingsPresenter.IsMuted);
                    SaveSettings(settings.WithMuted(settingsPresenter.IsMuted));
                    if (!settingsPresenter.IsMuted)
                    {
                        Tap();
                    }

                    break;
                case SettingsAction.MusicMoved:
                case SettingsAction.MusicReleased:
                    settingsPresenter.SetMusic(settingsView.Raw);
                    ApplyVolumes(action == SettingsAction.MusicReleased);
                    break;
                case SettingsAction.EffectsMoved:
                case SettingsAction.EffectsReleased:
                    settingsPresenter.SetEffects(settingsView.Raw);
                    ApplyVolumes(action == SettingsAction.EffectsReleased);
                    break;
            }
        }

        // Live while a slider is dragged; saved once when it is let go (Module 32).
        private void ApplyVolumes(bool isReleased)
        {
            settingsView.Refresh(settingsPresenter);
            sound.SetVolumes(settingsPresenter.MusicVolume, settingsPresenter.EffectsVolume);
            if (!isReleased)
            {
                return;
            }

            var changed = settings.WithMusicVolume(settingsPresenter.MusicVolume).WithEffectsVolume(settingsPresenter.EffectsVolume);
            if (!changed.SameAs(settings))
            {
                SaveSettings(changed);
            }
        }

        private void HandleShop(int picked)
        {
            if (picked == ShopDialogView.NothingPicked)
            {
                return;
            }

            Tap();
            if (picked == ShopDialogView.ClosePicked)
            {
                CloseShop();
                return;
            }

            var credited = shopPresenter.Buy(picked);
            if (credited <= 0)
            {
                return;
            }

            // Credited now (and saved); the counter catches up when the burst reaches it.
            heldBackCoins += credited;
            var from = (Vector2)menuRoot.InverseTransformPoint(shopView.PackCenter(picked));
            coinBurst.Play(from, mapView.TopBar.CoinIconPosition);
            shopView.Refresh(shopPresenter);
        }

        private void HandleCard(int picked)
        {
            if (picked == CoinPackCardView.NothingPicked)
            {
                return;
            }

            Tap();
            if (picked >= 0 && cardPresenter.Buy(picked) <= 0)
            {
                // A disabled pack (wallet cap): the card stays.
                return;
            }

            // Bought or closed: back to the dialog that opened the card (Heart refill), which shows the new balance.
            CloseCard();
            if (refillPresenter != null)
            {
                refillView.Refresh(refillPresenter.Model());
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

        private void OpenSettings()
        {
            if (!stack.Push(ScreenId.Settings))
            {
                return;
            }

            settingsPresenter = PausePresenter.ForMap(Application.version, uiConfig.SliderStep);
            settingsPresenter.Load(settings.IsMuted, settings.MusicVolume, settings.EffectsVolume);
            settingsView.Configure(settingsPresenter);
            settingsView.Open();
        }

        private void CloseSettings()
        {
            stack.Close(ScreenId.Settings);
            settingsPresenter = null;
            settingsView.Close();
        }

        private void CloseCredits()
        {
            stack.Close(ScreenId.Credits);
            creditsView.Close();
        }

        private void OpenShop()
        {
            if (!stack.Push(ScreenId.Shop))
            {
                return;
            }

            shopView.Refresh(shopPresenter);
            shopView.Open();
        }

        private void CloseShop()
        {
            stack.Close(ScreenId.Shop);
            shopView.Close();
        }

        private void OpenCard(CoinPackCardPresenter presenter)
        {
            if (!stack.Push(ScreenId.CoinPackCard))
            {
                return;
            }

            cardPresenter = presenter;
            cardView.Configure(presenter);
            cardView.Open();
        }

        private void CloseCard()
        {
            stack.Close(ScreenId.CoinPackCard);
            cardPresenter = null;
            cardView.Close();
        }

        private void OpenNotice(string text)
        {
            if (!stack.Push(ScreenId.Notice))
            {
                return;
            }

            noticeView.SetText(text);
            noticeView.Open();
        }

        private void CloseNotice()
        {
            stack.Close(ScreenId.Notice);
            noticeView.Close();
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
                    LoadGame(LevelRequest.Campaign(level, session.Tiers.TierOf(level), Debug.isDebugBuild && isDevBoosters));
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
            coinBurst.Stop();
            heldBackCoins = 0;
            if (SceneManager.LoadSceneAsync(GameSceneName, LoadSceneMode.Additive) == null)
            {
                isLoading = false;
                Debug.LogError($"The {GameSceneName} scene is not in the build scene list; run Loop Blast > Setup Menu Scene.");
                if (!request.IsDevPicker)
                {
                    // The attempt never reached a level: cancelled without a loss, like a level file that failed to load.
                    pendingNoticeLevel = loop.ActiveLevel;
                    loop.CancelAttempt();
                    ShowPendingNotice();
                }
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
                if (request.IsDevPicker)
                {
                    LeaveLevel();
                }
                else
                {
                    LevelFailedToLoad();
                }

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

            ShowPendingNotice();
        }

        private void ShowPendingNotice()
        {
            if (pendingNoticeLevel <= 0)
            {
                return;
            }

            var level = pendingNoticeLevel;
            pendingNoticeLevel = 0;
            OpenNotice(string.Format(System.Globalization.CultureInfo.InvariantCulture, NoticeDialogView.LevelFailedFormat, level));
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
        public void AcceptLoss()
        {
            if (!request.IsDevPicker)
            {
                loop.AcceptLoss();
            }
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
        public bool RestartFromPause()
        {
            if (request.IsDevPicker)
            {
                return true;
            }

            if (loop.Restart() == AfterLevel.RestartInPlace)
            {
                return true;
            }

            pendingRefillLevel = loop.ActiveLevel;
            UnloadGame();
            return false;
        }

        /// <inheritdoc />
        public void ReturnToMapFromPause()
        {
            if (!request.IsDevPicker)
            {
                loop.LeaveToMap();
            }

            UnloadGame();
        }

        /// <inheritdoc />
        public void LevelFailedToLoad()
        {
            if (!request.IsDevPicker)
            {
                pendingNoticeLevel = loop.ActiveLevel;
                loop.CancelAttempt();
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
