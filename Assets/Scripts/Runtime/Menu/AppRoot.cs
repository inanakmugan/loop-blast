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
    /// Module 36: the bottom tabs (Shop as a full-screen page, the map, the
    /// representative leaderboard) with a short slide between them, the coin
    /// "+" going to the Shop tab; the daily rewards calendar with its map button
    /// and claim burst; and the map arrivals: the map intro cards of the tutorial
    /// data, then the calendar on the first map open of a local day.
    /// Module 37: the event data file (Win Streak and the Pixel Pass seasons) loaded
    /// and checked at startup into MetaSession's catalog; the two map medallions; the
    /// Win Streak and Pixel Pass screens and the "Pass unlocked" dialog, pushed over the
    /// Map tab; and the Dev panel's event items, with a Dev clock offset for Next season
    /// that exists only in the Editor and development builds.
    /// Module 50: Settings > Level Select in every build, and free play: a level started from it runs with a
    /// <see cref="LevelMode.FreePlay"/> request; every meta write of the level path asks <see cref="LevelModeRules"/>, so
    /// free play never starts an attempt, records a result or touches the economy. Leaving it brings the map back with
    /// Settings and Level Select open, the map's scroll and marker exactly as they were.
    /// Module 53: the save and the settings are in <see cref="GameTextStorage"/>'s storage; a level that cannot start for any
    /// reason brings the map back with the notice.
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
        [SerializeField] private UiIconSet uiIcons;
        [SerializeField] private UiKitSet uiKit;
        [SerializeField] private Camera menuCamera;

        private readonly ScreenStack stack = new ScreenStack();
        private readonly MapTabsPresenter tabs = new MapTabsPresenter();
        private SystemClock systemClock;
        private IClock clock;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private DevClock devClock;
#endif
        private EventCatalog eventCatalog;
        private EventMedallionPresenter medallionPresenter;
        private WinStreakScreenPresenter streakPresenter;
        private PixelPassScreenPresenter passPresenter;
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
        private DailyRewardsPresenter dailyPresenter;
        private LeaderboardPresenter leaderboardPresenter;
        private ProfilePresenter profilePresenter;
        private NameEditPresenter namePresenter;
        private NameEditInput nameInput;
        private MapArrivalPresenter arrivals;
        private LevelSelectPresenter levelSelectPresenter;
        private TutorialScript tutorialScript;
        private LeaderboardRoster roster;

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
        private TabBarView tabBar;
        private LeaderboardPageView leaderboardView;
        private DailyRewardsDialogView dailyView;
        private IntroCardView mapCardView;
        private WinStreakPageView streakView;
        private PixelPassPageView passView;
        private EventRewardsDialogView eventRewardsView;
        private ProfileDialogView profileView;
        private NameEditDialogView nameView;
        private LevelSelectDialogView levelSelectView;

        // Module 50: after free play, the level Level Select reopens on (0: none), and the map's scroll kept from before
        // free play started.
        private int levelSelectReturnLevel;
        private bool isMapScrollKept;
        private float keptMapScroll;

        // The tab slide (Module 36): from one page to the next, with the sign of the tab order.
        private MapTab slideFrom;
        private MapTab slideTo;
        private int slideDirection;
        private float slideElapsed;
        private bool isSliding;
        private float pageWidth;

        private bool isLoading;
        private Scene gameScene;
        private AsyncOperation unloading;
        private LevelRequest request;
        private int previousCurrentLevel;
        private int lastPlayedLevel;
        private int pendingRefillLevel;
        private int pendingNoticeLevel;
        private bool isDevBoosters;

        // The Dev panel's fps option (Module 42): off at start, kept for the run only.
        private bool isFpsOn;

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

        /// <summary>Test hook (Module 39): the bottom tab bar.</summary>
        internal TabBarView TabBar => tabBar;

        /// <summary>Test hook (Module 39): the UI icon set the menus draw with.</summary>
        internal UiIconSet Icons => uiIcons;

        /// <summary>Test hook (Module 40): the UI kit the map draws with.</summary>
        internal UiKitSet Kit => uiKit;

        /// <summary>Test hook (Module 40): the screen background.</summary>
        internal SpriteRenderer Background => background;

        /// <summary>Test hook (Module 39): the menus' UiConfig.</summary>
        internal UiConfig UiConfig => uiConfig;

        /// <summary>Test hook (Module 42 capture): the effect timings the levels share.</summary>
        internal EffectsConfig EffectsConfig => effectsConfig;

        /// <summary>Test hook: true while a Game scene is loading, loaded or unloading.</summary>
        internal bool IsInLevel => isLoading || unloading != null || gameScene.IsValid();

        /// <summary>Test hook: the entry on top of the menu's screen stack.</summary>
        internal ScreenId TopScreen => stack.Top;

        /// <summary>Test hook (Module 40): a press and release on the current level's map node, through the map's own hit test.</summary>
        internal void TapCurrentNode()
        {
            var world = mapView.NodeWorldCenter(mapPresenter.CurrentLevel);
            HandleMap(mapView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleMap(mapView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>
        /// Test hook (Module 43 second follow-up): centres the map on <paramref name="centerLevel"/>, then a press and
        /// release on <paramref name="level"/>'s node through the map's own Poll, wherever that node now is.
        /// </summary>
        internal void TapNodeWhileCenteredOn(int level, int centerLevel)
        {
            mapView.CenterOn(centerLevel);
            var world = mapView.NodeWorldCenter(level);
            HandleMap(mapView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleMap(mapView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook (Module 43): a press and release on the map's Play button, through the map's own Poll.</summary>
        internal void PressPlayButton()
        {
            var world = mapView.PlayButtonWorldCenter;
            HandleMap(mapView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleMap(mapView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook: the bottom tab showing (Module 36).</summary>
        internal MapTab CurrentTab => tabs.Current;

        /// <summary>Test hook: whether a tab slide is running.</summary>
        internal bool IsTabSliding => isSliding;

        /// <summary>Test hook: a tap on the tab button of <paramref name="tab"/>.</summary>
        internal void PressTab(MapTab tab) => SelectTab(tab);

        /// <summary>Test hook: a tap on the coin "+" of the top bar.</summary>
        internal void PressCoinPlus() => HandleMap(MapAction.Shop);

        /// <summary>Test hook: the map card open now, or null.</summary>
        internal IntroCard ShownMapCard => stack.Top == ScreenId.MapCard ? arrivals.Current : null;

        /// <summary>Test hook: a tap that closes the open map card.</summary>
        internal void CloseMapCardTap()
        {
            if (stack.Top == ScreenId.MapCard)
            {
                CloseMapCard();
            }
        }

        /// <summary>Test hook: the calendar's Claim button.</summary>
        internal void PressDailyClaim() => HandleDaily(DailyAction.Claim);

        /// <summary>Test hook: the calendar's close button.</summary>
        internal void PressDailyClose() => HandleDaily(DailyAction.Close);

        /// <summary>Test hook: the leaderboard page.</summary>
        internal LeaderboardPageView Leaderboard => leaderboardView;

        /// <summary>Test hook (Module 46): the Daily calendar.</summary>
        internal DailyRewardsDialogView DailyView => dailyView;

        /// <summary>Test hook (Module 37): a tap on the map node of <paramref name="level"/> (a replay of a won level).</summary>
        internal void PressNode(int level)
        {
            if (mapPresenter.TryPick(level, out var picked))
            {
                StartCampaign(picked);
            }
        }

        /// <summary>Test hook (Module 37): a tap on the Win Streak medallion.</summary>
        internal void PressWinStreakMedallion() => HandleMap(MapAction.WinStreak);

        /// <summary>Test hook (Module 37): a tap on the Pixel Pass medallion.</summary>
        internal void PressPixelPassMedallion() => HandleMap(MapAction.PixelPass);

        /// <summary>Test hook (Module 37): the Pixel Pass screen's Unlock (Demo) button.</summary>
        internal void PressPassUnlock() => HandlePixelPass(PixelPassAction.Unlock);

        /// <summary>Test hook (Module 37): the Back action (Escape, Android back).</summary>
        internal void PressBack() => Back();

        /// <summary>Test hook (Module 37): the Win Streak screen.</summary>
        internal WinStreakPageView WinStreakView => streakView;

        /// <summary>Test hook (Module 37): the Pixel Pass screen.</summary>
        internal PixelPassPageView PixelPassView => passView;

        /// <summary>Test hook (Module 37): the "Pass unlocked" dialog.</summary>
        internal EventRewardsDialogView EventRewardsView => eventRewardsView;

        /// <summary>
        /// Test hook (Module 36): drops what the map would open by itself and closes an open map card or calendar
        /// without saving anything, so a test that jumps levels with the Dev tools plays on an uncovered map.
        /// </summary>
        internal void DismissMapArrivals()
        {
            arrivals.Clear();
            if (stack.Top == ScreenId.MapCard)
            {
                stack.Close(ScreenId.MapCard);
                mapCardView.Close();
            }

            if (stack.Top == ScreenId.DailyRewards)
            {
                CloseDaily();
            }
        }

        /// <summary>Test hook (Module 47): the Profile dialog.</summary>
        internal ProfileDialogView ProfileView => profileView;

        /// <summary>Test hook (Module 47): a press and release on the top bar's avatar, through the map's own Poll and hit test.</summary>
        internal void PressTopBarAvatar()
        {
            var world = (Vector2)mapView.TopBar.AvatarButton.Root.position;
            HandleMap(mapView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleMap(mapView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook (Module 47): a press and release on picker avatar <paramref name="index"/>, through the dialog's own Poll.</summary>
        internal void TapProfileAvatar(int index)
        {
            var world = profileView.PickerWorldCenter(index);
            HandleProfile(profileView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleProfile(profileView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook (Module 47): a press and release on the Profile dialog's Edit button.</summary>
        internal void TapProfileEdit()
        {
            var world = profileView.EditWorldCenter;
            HandleProfile(profileView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleProfile(profileView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook (Module 47): a press and release on the player's Leaderboard row; false when the row is not drawn.</summary>
        internal bool TapLeaderboardPlayerRow()
        {
            var center = leaderboardView.PlayerRowWorldCenter;
            if (!center.HasValue || stack.Top != ScreenId.Leaderboard)
            {
                return false;
            }

            var world = center.Value;
            if (leaderboardView.Poll(new UiPointer(true, world, true, true, false, 0f, false))
                || leaderboardView.Poll(new UiPointer(true, world, false, false, true, 0f, false)))
            {
                OpenProfile();
            }

            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Test hook (Module 47 third follow-up, Editor and development builds only): the name dialog.</summary>
        internal NameEditDialogView NameView => nameView;

        /// <summary>
        /// Test hook (Editor and development builds only): <paramref name="text"/> typed into the open name dialog one
        /// character at a time, as the keyboard's text event delivers it (control characters are keys, so they are skipped).
        /// </summary>
        internal void TypeName(string text)
        {
            if (stack.Top != ScreenId.NameEdit || text == null)
            {
                return;
            }

            foreach (var character in text)
            {
                if (!char.IsControl(character))
                {
                    namePresenter.Type(character);
                }
            }
        }

        /// <summary>Test hook (Editor and development builds only): Backspace on the open name dialog.</summary>
        internal void PressNameBackspace()
        {
            if (stack.Top == ScreenId.NameEdit)
            {
                HandleNameKey(NameEditKey.Backspace);
            }
        }

        /// <summary>Test hook (Editor and development builds only): a press and release on the name dialog's Save.</summary>
        internal void TapNameSave()
        {
            var world = nameView.SaveWorldCenter;
            HandleNameEdit(nameView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleNameEdit(nameView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook (Editor and development builds only): a press and release on the name dialog's Cancel.</summary>
        internal void TapNameCancel()
        {
            var world = nameView.CancelWorldCenter;
            HandleNameEdit(nameView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleNameEdit(nameView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }
#endif

        /// <summary>Test hook (Module 47): the player's avatar index now (choice, or the name's avatar).</summary>
        internal int PlayerAvatarIndex => profilePresenter.AvatarIndex;

        /// <summary>Test hook (Module 47): the Leaderboard's rows as its presenter gives them now.</summary>
        internal System.Collections.Generic.IReadOnlyList<LeaderboardRow> LeaderboardRows() => leaderboardPresenter.Rows();

        /// <summary>Test hook (Module 41 capture): the map's settings button, exactly as a tap on it.</summary>
        internal void PressSettings() => HandleMap(MapAction.Settings);

        /// <summary>Test hook (Module 41 capture): the settings panel's Credits button, exactly as a tap on it.</summary>
        internal void PressCredits()
        {
            if (stack.Top == ScreenId.Settings)
            {
                HandleSettings(SettingsAction.Credits);
            }
        }

        /// <summary>Test hook (Module 41 capture): the Credits page over Settings.</summary>
        internal CreditsDialogView Credits => creditsView;

        /// <summary>Test hook (Module 50): the settings panel.</summary>
        internal SettingsPanelView SettingsView => settingsView;

        /// <summary>Test hook (Module 53): the settings panel's volumes while it is open, or null.</summary>
        internal PausePresenter SettingsPanel => settingsPresenter;

        /// <summary>Test hook (Module 50): the Level Select dialog.</summary>
        internal LevelSelectDialogView LevelSelectView => levelSelectView;

        /// <summary>Test hook (Module 50): the settings panel's Level Select button, exactly as a tap on it.</summary>
        internal void PressLevelSelect()
        {
            if (stack.Top == ScreenId.Settings)
            {
                HandleSettings(SettingsAction.LevelSelect);
            }
        }

        /// <summary>Test hook (Module 50): a press and release on <paramref name="level"/>'s Level Select node, through the dialog's own Poll.</summary>
        internal void TapLevelSelectNode(int level)
        {
            if (stack.Top != ScreenId.LevelSelect)
            {
                return;
            }

            var world = levelSelectView.NodeWorldCenter(level);
            HandleLevelSelect(levelSelectView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleLevelSelect(levelSelectView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook (Module 50): the Level Select dialog's close, through the dialog's own Poll.</summary>
        internal void TapLevelSelectClose()
        {
            if (stack.Top != ScreenId.LevelSelect)
            {
                return;
            }

            var world = levelSelectView.CloseWorldCenter;
            HandleLevelSelect(levelSelectView.Poll(new UiPointer(true, world, true, true, false, 0f, false)));
            HandleLevelSelect(levelSelectView.Poll(new UiPointer(true, world, false, false, true, 0f, false)));
        }

        /// <summary>Test hook (Module 50): the request of the level running or last run.</summary>
        internal LevelRequest Request => request;

        /// <summary>Test hook (Module 41 capture): the map's daily rewards button, exactly as a tap on it.</summary>
        internal void PressDaily() => HandleMap(MapAction.Daily);

        /// <summary>Test hook (Module 41 capture): the hearts "+" in the map's top bar, exactly as a tap on it.</summary>
        internal void PressAddHearts() => HandleMap(MapAction.AddHearts);

        /// <summary>Test hook (Module 41 capture): Heart refill's Refill button, exactly as a tap on it.</summary>
        internal void PressRefill()
        {
            if (stack.Top == ScreenId.HeartRefill)
            {
                HandleRefill(HeartRefillAction.Refill);
            }
        }

        /// <summary>Test hook (Module 41 capture): the map's notice for a level that could not be loaded, as after a failed load.</summary>
        internal void ShowLevelFailedNotice(int level)
        {
            pendingNoticeLevel = level;
            ShowPendingNotice();
        }

        /// <summary>Test hook (Module 41 capture): the Dev panel's Clear Saved Data; a new player starts, settings kept.</summary>
        internal void DevClearSavedData() => ClearSavedData();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// Development only (Module 51 portfolio shots): the map as a player's build shows it and the same on every run: no
        /// Dev button, the current node's pulse held at its start, centred on <paramref name="scrollLevel"/>. Lasts for the run.
        /// </summary>
        internal void DevPrepareMapShot(int scrollLevel) => mapView.PrepareForShot(scrollLevel);
#endif

        /// <summary>The Dev panel's fps option (Module 42): whether levels started from now on show the fps readout.</summary>
        internal bool IsDevFpsOn => isFpsOn;

        /// <summary>Sets the Dev panel's fps option (the panel's toggle; the capture tool turns it off).</summary>
        internal void DevSetFps(bool isOn)
        {
            isFpsOn = isOn;
            devPanel?.SetFps(isFpsOn);
            Debug.Log($"Dev: fps readout {(isFpsOn ? "on" : "off")} for levels started from now on.");
        }

        private void Awake()
        {
            try
            {
                // Module 50 device fixes: the page's visibility listener (a hidden page is silent; a level pauses on it).
                WebPage.Watch();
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
                || uiIcons == null || uiKit == null || menuCamera == null)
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

            var calendarErrors = uiConfig.ValidateCalendar(MetaConfig.Default);
            if (calendarErrors.Count > 0)
            {
                throw new InvalidOperationException($"The daily calendar does not fit its view: {string.Join(" ", calendarErrors)}");
            }

            // Module 42: one demo price and one kit picture per coin pack, for the Shop and the coin-pack card.
            var packErrors = uiConfig.ValidateCoinPacks(MetaConfig.Default);
            if (packErrors.Count > 0)
            {
                throw new InvalidOperationException($"The coin packs do not fit the Shop: {string.Join(" ", packErrors)}");
            }

            // Module 36: the map's intro cards come from the tutorial data; the leaderboard from its own file.
            tutorialScript = TutorialScriptLoader.Load(UnlockSchedule.Default, uiConfig);
            roster = LoadRoster(LevelTierTable.Default.LevelCount);
            if (roster.Entries.Count + 1 > uiConfig.LeaderboardMaxRows)
            {
                throw new InvalidOperationException(
                    $"The leaderboard has {roster.Entries.Count + 1} rows; UiConfig leaderboardMaxRows is {uiConfig.LeaderboardMaxRows}.");
            }

            // Module 37: the event data, checked against itself and the event views' capacities, fails once here.
            eventCatalog = EventSettingsLoader.Load(uiConfig).BuildCatalog();

            systemClock = new SystemClock();
            clock = systemClock;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Development only (Module 37): Next season moves this clock forward; a release build has no such clock.
            devClock = new DevClock(systemClock);
            clock = devClock;
#endif
            var storage = GameTextStorage.Create();
            store = new TextSaveStore(storage, SaveKeys.MetaState, SaveKeys.MetaStateBackup, MetaConfig.Default, LevelTierTable.Default, clock,
                Debug.LogWarning);
            settingsStore = new SettingsStore(storage, SaveKeys.Settings, Debug.LogWarning);
            settings = settingsStore.Load();
            CreateSession();
            if (DevGate.IsStartupDiagnosticsLogged(Debug.isDebugBuild))
            {
                // Module 36: the time zone check. In a WebGL player .NET may say UTC while the browser knows better.
                var browser = systemClock.IsBrowserOffsetUsed ? systemClock.BrowserOffset.ToString() : "none (not a WebGL player)";
                Debug.Log($"Clock: .NET offset {systemClock.DotNetOffset}, browser offset {browser}, using {systemClock.Source} ({systemClock.LocalUtcOffset})");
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
            sprites = new SpriteLibrary(spriteMaterial, gameplaySprites, uiIcons, effectsConfig, uiKit);
            // Module 43 (D78): the toy gradient behind every menu tab.
            background = sprites.MakeSprite(menuRoot, "Background", uiKit.ToyBackground.Sprite, Color.white, UiLayout.Sorting.Background);
            mapView = new MapView(menuRoot, sprites, uiConfig, mapPresenter, DevGate.HasDevPanel(Debug.isDebugBuild));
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
            shopView = new ShopDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.Page, session.Config.CoinPacks.Count);
            cardView = new CoinPackCardView(menuRoot, sprites, uiConfig, UiLayout.Sorting.DialogOver);
            noticeView = new NoticeDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.Dialog);
            coinBurst = new CoinBurstView(menuRoot, sprites, uiConfig);
            tabBar = new TabBarView(menuRoot, sprites, uiConfig);
            tabBar.Show(tabs.Current);
            leaderboardView = new LeaderboardPageView(menuRoot, sprites, uiConfig, roster.Entries.Count + 1);
            dailyView = new DailyRewardsDialogView(menuRoot, sprites, uiConfig);
            mapCardView = new IntroCardView(menuRoot, sprites, uiConfig, effectsConfig, UiLayout.Sorting.Dialog);
            streakView = new WinStreakPageView(menuRoot, sprites, uiConfig, UiLayout.Sorting.Dialog);
            passView = new PixelPassPageView(menuRoot, sprites, uiConfig, UiLayout.Sorting.Dialog);
            eventRewardsView = new EventRewardsDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.DialogOver);
            profileView = new ProfileDialogView(menuRoot, sprites, uiConfig, UiKitSet.AvatarCount, UiLayout.Sorting.Dialog);

            // Module 47 third follow-up: the "Your name" dialog over the profile, with its typing rules and keyboard.
            namePresenter = new NameEditPresenter(MetaConfig.Default.PlayerNameMaxLength);
            nameInput = new NameEditInput(namePresenter);
            nameView = new NameEditDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.DialogOver);

            // Module 50: Level Select over Settings, every node built once here.
            levelSelectView = new LevelSelectDialogView(menuRoot, sprites, uiConfig, UiLayout.Sorting.DialogOver, levelSelectPresenter);
            if (DevGate.HasDevPanel(Debug.isDebugBuild))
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

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;

            // Module 47 third follow-up: the name dialog's text subscription never outlives the app root.
            nameInput?.Detach();
        }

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
            session = new MetaSession(clock, store, MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, eventCatalog);
            // Module 50: the loss is recorded either way; only development builds say so in the console.
            if (session.RecoveredLossLevel != MetaState.NoPendingAttempt && DevGate.IsStartupDiagnosticsLogged(Debug.isDebugBuild))
            {
                Debug.Log($"Level {session.RecoveredLossLevel} was left unfinished last time; it counted as a loss.");
            }

            mapPresenter = new MapPresenter(session);
            topBarPresenter = new TopBarPresenter(session, clock);
            loop = new LevelLoopPresenter(session);
            shopPresenter = new ShopPresenter(session);
            dailyPresenter = new DailyRewardsPresenter(session);
            leaderboardPresenter = new LeaderboardPresenter(roster, session, UiKitSet.AvatarCount);
            profilePresenter = new ProfilePresenter(session, UiKitSet.AvatarCount);
            profileView?.Invalidate();
            arrivals = new MapArrivalPresenter(tutorialScript, session);
            medallionPresenter = new EventMedallionPresenter(session);
            streakPresenter = new WinStreakScreenPresenter(session);
            passPresenter = new PixelPassScreenPresenter(session);
            levelSelectPresenter = new LevelSelectPresenter(session, uiConfig.LevelSelectColumns);
            mapView?.Medallions.Invalidate();
            previousCurrentLevel = session.CurrentLevel;
        }

        // The leaderboard data file (Module 36): missing, unreadable or invalid fails once at startup, naming the problem.
        private static LeaderboardRoster LoadRoster(int levelCount)
        {
            var asset = Resources.Load<TextAsset>(LeaderboardJson.ResourcePath);
            if (asset == null)
            {
                throw new InvalidOperationException($"Assets/Resources/{LeaderboardJson.ResourcePath}.json is missing.");
            }

            LeaderboardSettings settings;
            try
            {
                settings = LeaderboardJson.Read(asset.text);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException($"Assets/Resources/{LeaderboardJson.ResourcePath}.json cannot be read: {exception.Message}");
            }

            var errors = settings.Validate(levelCount);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException($"Assets/Resources/{LeaderboardJson.ResourcePath}.json is invalid: {string.Join(" ", errors)}");
            }

            return LeaderboardRoster.Generate(settings, levelCount);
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

            AdvanceSlide(deltaSeconds);
            RunArrivals();
            mapView.SetDaily(dailyPresenter.IsAvailable, session.CanClaimDaily);
            medallionPresenter.Refresh();
            mapView.Medallions.Refresh(medallionPresenter);
            if (passView.IsShown)
            {
                passView.RefreshTime(passPresenter);
            }
            mapView.TopBar.Refresh(topBarPresenter.Hearts(), Math.Max(0, topBarPresenter.Coins - heldBackCoins));

            // Module 47: the player's avatar, also while the Profile dialog is open over the map (a pick shows at once).
            mapView.TopBar.ShowAvatar(profilePresenter.AvatarIndex);
            mapView.Animate(deltaSeconds);
            tabBar.Animate(deltaSeconds);
            leaderboardView.Animate(deltaSeconds);
            refillView.Animate(deltaSeconds);
            settingsView.Animate(deltaSeconds);
            creditsView.Animate(deltaSeconds);
            shopView.Animate(deltaSeconds);
            cardView.Animate(deltaSeconds);
            noticeView.Animate(deltaSeconds);
            dailyView.Animate(deltaSeconds);
            mapCardView.Animate(deltaSeconds);
            streakView.Animate(deltaSeconds);
            passView.Animate(deltaSeconds);
            eventRewardsView.Animate(deltaSeconds);
            profileView.Animate(deltaSeconds);
            if (nameInput.PollScreenKeyboard() || nameView.IsShown)
            {
                nameView.Refresh(namePresenter);
            }

            // Module 50 device fixes: above the phone keyboard while it is open, centred otherwise (never open on desktop).
            nameView.SetKeyboardOpen(nameInput.IsScreenKeyboardOpen);

            nameView.Animate(deltaSeconds);
            levelSelectView.Animate(deltaSeconds);
            devPanel?.Animate(deltaSeconds);
            UpdateBackdrops();
        }

        // Module 36: what the map opens by itself, one at a time, once the Map tab is on top with nothing over it and
        // the marker's walk after a win is over.
        private void RunArrivals()
        {
            if (stack.Top != ScreenId.Map || isSliding || mapView.IsMarkerMoving || arrivals.Waiting == 0)
            {
                return;
            }

            switch (arrivals.TryNext())
            {
                case MapArrival.Card:
                    OpenMapCard(arrivals.Current);
                    break;
                case MapArrival.Calendar:
                    OpenDaily();
                    break;
            }
        }

        // A tap on a tab; the Shop and Leaderboard pages are filled as they come in.
        private void SelectTab(MapTab tab)
        {
            if (isSliding || IsInLevel || !tabs.Select(tab, out var direction))
            {
                return;
            }

            var from = tabBar.Shown;
            stack.ShowFull(MapTabsPresenter.ScreenOf(tab));
            tabBar.Show(tab);
            tabBar.Cancel();
            mapView.CancelPress();
            leaderboardView.CancelPress();
            SetPageShown(tab, true);
            if (uiConfig.TabSlideSeconds > 0f)
            {
                slideFrom = from;
                slideTo = tab;
                slideDirection = direction;
                slideElapsed = 0f;
                isSliding = true;
                SetPageOffset(slideTo, slideDirection * pageWidth);
                return;
            }

            SetPageShown(from, false);
            SetPageOffset(tab, 0f);
        }

        // The old page leaves on the side away from the new tab while the new one comes in from the other side.
        private void AdvanceSlide(float deltaSeconds)
        {
            if (!isSliding)
            {
                return;
            }

            slideElapsed += deltaSeconds;
            var t = UiMotion.InOut(slideElapsed / uiConfig.TabSlideSeconds);
            SetPageOffset(slideFrom, -slideDirection * pageWidth * t);
            SetPageOffset(slideTo, slideDirection * pageWidth * (1f - t));
            if (slideElapsed < uiConfig.TabSlideSeconds)
            {
                return;
            }

            isSliding = false;
            SetPageShown(slideFrom, false);
            SetPageOffset(slideFrom, 0f);
            SetPageOffset(slideTo, 0f);
        }

        // Back to the Map tab at once, without a slide (a map open after a level, a new session).
        private void ResetTabs()
        {
            var from = tabs.Current;
            if (isSliding)
            {
                isSliding = false;
                SetPageShown(slideFrom, false);
                SetPageOffset(slideFrom, 0f);
                SetPageOffset(slideTo, 0f);
            }

            if (tabs.Reset())
            {
                SetPageShown(from, false);
                stack.ShowFull(ScreenId.Map);
            }

            tabBar.Show(MapTab.Map);
            SetPageShown(MapTab.Map, true);
            SetPageOffset(MapTab.Map, 0f);
        }

        private void SetPageShown(MapTab tab, bool isShown)
        {
            switch (tab)
            {
                case MapTab.Shop:
                    if (isShown)
                    {
                        shopView.Refresh(shopPresenter);
                        shopView.ShowPage();
                    }
                    else
                    {
                        shopView.HidePage();
                    }

                    break;
                case MapTab.Leaderboard:
                    if (isShown)
                    {
                        leaderboardView.ShowPage();
                        leaderboardView.Refresh(leaderboardPresenter);
                    }
                    else
                    {
                        leaderboardView.HidePage();
                    }

                    break;
                default:
                    mapView.SetPageVisible(isShown);
                    break;
            }
        }

        private void SetPageOffset(MapTab tab, float offsetX)
        {
            switch (tab)
            {
                case MapTab.Shop:
                    shopView.SetPageOffset(offsetX);
                    break;
                case MapTab.Leaderboard:
                    leaderboardView.SetPageOffset(offsetX);
                    break;
                default:
                    mapView.SetPageOffset(offsetX);
                    break;
            }
        }

        // The top bar and the tab bar take input on every tab; the page under them takes the rest.
        private void PollTab(in UiPointer input)
        {
            if (isSliding)
            {
                return;
            }

            var tab = tabBar.Poll(input);
            if (tab.HasValue)
            {
                Tap();
                SelectTab(tab.Value);
                return;
            }

            switch (stack.Top)
            {
                case ScreenId.Map:
                    // Module 40: the viewport reaches the tab bar, so a press on the raised tab must not reach a node behind it.
                    if (!input.WasPressed || !tabBar.Contains(input.World))
                    {
                        HandleMap(mapView.Poll(input));
                    }

                    break;
                case ScreenId.Shop:
                    HandleMap(mapView.PollTopBar(input));
                    if (stack.Top == ScreenId.Shop)
                    {
                        HandleShop(shopView.Poll(input));
                    }

                    break;
                case ScreenId.Leaderboard:
                    HandleMap(mapView.PollTopBar(input));
                    if (stack.Top == ScreenId.Leaderboard && leaderboardView.Poll(input))
                    {
                        // Module 47: a tap on the player's own row opens the profile.
                        Tap();
                        OpenProfile();
                    }

                    break;
            }
        }

        private void OpenDaily()
        {
            if (!dailyPresenter.IsAvailable || !stack.Push(ScreenId.DailyRewards))
            {
                return;
            }

            // Opened by itself or from its button: either way it does not open by itself again today.
            session.MarkDailyShown();
            dailyView.Refresh(dailyPresenter);
            dailyView.Open();
        }

        private void CloseDaily()
        {
            stack.Close(ScreenId.DailyRewards);
            dailyView.Close();
        }

        private void HandleDaily(DailyAction action)
        {
            if (action == DailyAction.None || stack.Top != ScreenId.DailyRewards)
            {
                return;
            }

            Tap();
            if (action == DailyAction.Close)
            {
                CloseDaily();
                return;
            }

            var dayIndex = dailyPresenter.TodayIndex;
            var grants = dailyPresenter.Claim();
            if (grants.Count == 0)
            {
                return;
            }

            // Credited now (and saved); the counter catches up when the burst reaches it, as in the shop.
            var coins = DailyRewardsPresenter.CoinsOf(grants);
            if (coins > 0)
            {
                heldBackCoins += coins;
                var from = (Vector2)menuRoot.InverseTransformPoint(dailyView.BoxCenter(dayIndex));
                coinBurst.Play(from, mapView.TopBar.CoinIconPosition);
            }

            dailyView.Refresh(dailyPresenter);
        }

        private void OpenMapCard(IntroCard card)
        {
            if (card == null || !stack.Push(ScreenId.MapCard))
            {
                return;
            }

            mapCardView.Configure(card, null);
            mapCardView.Open();
        }

        private void CloseMapCard()
        {
            stack.Close(ScreenId.MapCard);
            arrivals.CloseCurrent();
            mapCardView.Close();
        }

        // Module 37: the event screens open over the Map tab only (the medallions show there) and read the session now.
        private void OpenWinStreak()
        {
            streakPresenter.Refresh();
            if (!streakPresenter.IsAvailable || !stack.Push(ScreenId.WinStreak))
            {
                return;
            }

            streakView.Refresh(streakPresenter);
            streakView.Open();
        }

        private void CloseWinStreak()
        {
            stack.Close(ScreenId.WinStreak);
            streakView.Close();
        }

        private void OpenPixelPass()
        {
            passPresenter.Refresh();
            if (!passPresenter.IsAvailable || !stack.Push(ScreenId.PixelPass))
            {
                return;
            }

            passView.Refresh(passPresenter);
            passView.Open();
        }

        private void ClosePixelPass()
        {
            stack.Close(ScreenId.PixelPass);
            passView.Close();
        }

        private void HandlePixelPass(PixelPassAction action)
        {
            if (action == PixelPassAction.None || stack.Top != ScreenId.PixelPass)
            {
                return;
            }

            Tap();
            if (action == PixelPassAction.Close)
            {
                ClosePixelPass();
                return;
            }

            UnlockPixelPass();
        }

        // The Demo unlock: the paid rewards already reached are paid (and saved) and shown in the "Pass unlocked" dialog.
        private void UnlockPixelPass()
        {
            var rewards = passPresenter.Unlock();
            if (rewards == null)
            {
                return;
            }

            passView.Refresh(passPresenter);
            if (rewards.Count > 0 && stack.Push(ScreenId.EventRewards))
            {
                // Module 41 follow-up: the screen under a dialog is hidden, and comes back when the dialog closes.
                passView.SetCovered(true);
                eventRewardsView.Configure(rewards);
                eventRewardsView.Open();
            }
        }

        private void CloseEventRewards()
        {
            stack.Close(ScreenId.EventRewards);
            eventRewardsView.Close();
            passView.SetCovered(false);
        }

        private void PollTop(in UiPointer input)
        {
            switch (stack.Top)
            {
                case ScreenId.Map:
                case ScreenId.Shop:
                case ScreenId.Leaderboard:
                    PollTab(input);
                    break;
                case ScreenId.DailyRewards:
                    HandleDaily(dailyView.Poll(input));
                    break;
                case ScreenId.MapCard:
                    if (mapCardView.Poll(input))
                    {
                        Tap();
                        CloseMapCard();
                    }

                    break;
                case ScreenId.WinStreak:
                    if (streakView.Poll(input))
                    {
                        Tap();
                        CloseWinStreak();
                    }

                    break;
                case ScreenId.PixelPass:
                    HandlePixelPass(passView.Poll(input));
                    break;
                case ScreenId.EventRewards:
                    if (eventRewardsView.Poll(input))
                    {
                        Tap();
                        CloseEventRewards();
                    }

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
                case ScreenId.LevelSelect:
                    HandleLevelSelect(levelSelectView.Poll(input));
                    break;
                case ScreenId.CoinPackCard:
                    HandleCard(cardView.Poll(input));
                    break;
                case ScreenId.Profile:
                    HandleProfile(profileView.Poll(input));
                    break;
                case ScreenId.NameEdit:
                    // Enter and Backspace count only while the name dialog is on top (typed text arrives through its events).
                    HandleNameKey(nameInput.PollKeys());
                    if (stack.Top == ScreenId.NameEdit)
                    {
                        HandleNameEdit(nameView.Poll(input));
                    }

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

            var layout = MenuLayout.From(screen, uiConfig.TabBarHeight, uiConfig.TabStripHeight, uiConfig.TabSelectedReach);
            var visible = layout.Visible;
            pageWidth = visible.width;

            // Module 40: the kit's background covers the screen at any aspect, cropped rather than stretched (Module 43: the toy one).
            var backgroundScale = KitSlice.CoverScale(background.sprite.bounds.size, visible.size);
            background.transform.localScale = new Vector3(backgroundScale, backgroundScale, 1f);
            background.transform.localPosition = visible.center;
            Cover(backdrop, visible);
            Cover(backdropOver, visible);
            mapView.ApplyLayout(layout);
            refillView.ApplyLayout(layout);
            settingsView.ApplyLayout(layout);
            creditsView.ApplyLayout(layout);
            shopView.ApplyPageLayout(layout);
            cardView.ApplyLayout(layout);
            noticeView.ApplyLayout(layout);
            tabBar.ApplyLayout(layout);
            leaderboardView.ApplyLayout(layout);
            dailyView.ApplyLayout(layout);
            mapCardView.ApplyLayout(layout);
            streakView.ApplyLayout(layout);
            passView.ApplyLayout(layout);
            eventRewardsView.ApplyLayout(layout);
            profileView.ApplyLayout(layout);
            nameView.ApplyLayout(layout);
            levelSelectView.ApplyLayout(layout);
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
            // The shop is a tab page since Module 36: it never dims the map.
            var alpha = Mathf.Max(Mathf.Max(refillView.Alpha, settingsView.Alpha), Mathf.Max(dailyView.Alpha, Mathf.Max(mapCardView.Alpha, noticeView.Alpha)));
            alpha = Mathf.Max(alpha, Mathf.Max(streakView.Alpha, Mathf.Max(passView.Alpha, profileView.Alpha)));
            if (devPanel != null)
            {
                alpha = Mathf.Max(alpha, devPanel.Alpha);
            }

            ShowBackdrop(backdrop, alpha);
            ShowBackdrop(backdropOver, Mathf.Max(Mathf.Max(Mathf.Max(cardView.Alpha, creditsView.Alpha), Mathf.Max(eventRewardsView.Alpha, nameView.Alpha)),
                levelSelectView.Alpha));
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
            // Module 36: a map open shows the Map tab and collects what opens by itself (cards, then the calendar).
            ResetTabs();
            if (stack.Top == ScreenId.MapCard)
            {
                stack.Close(ScreenId.MapCard);
                mapCardView.Close();
            }

            arrivals.Begin();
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
                case ScreenId.LevelSelect:
                    CloseLevelSelect();
                    break;
                case ScreenId.Shop:
                case ScreenId.Leaderboard:
                    // Module 36: Back on a tab page goes to the Map tab.
                    isClosed = !isSliding && tabs.Current != MapTab.Map;
                    SelectTab(MapTab.Map);
                    break;
                case ScreenId.DailyRewards:
                    CloseDaily();
                    break;
                case ScreenId.MapCard:
                    CloseMapCard();
                    break;
                case ScreenId.WinStreak:
                    CloseWinStreak();
                    break;
                case ScreenId.PixelPass:
                    ClosePixelPass();
                    break;
                case ScreenId.EventRewards:
                    CloseEventRewards();
                    break;
                case ScreenId.CoinPackCard:
                    CloseCard();
                    break;
                case ScreenId.Notice:
                    CloseNotice();
                    break;
                case ScreenId.Profile:
                    CloseProfile();
                    break;
                case ScreenId.NameEdit:
                    CloseNameEdit(false);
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
                    // D70: the coin "+" goes to the Shop tab; one shop.
                    SelectTab(MapTab.Shop);
                    break;
                case MapAction.Settings:
                    OpenSettings();
                    break;
                case MapAction.Daily:
                    OpenDaily();
                    break;
                case MapAction.WinStreak:
                    OpenWinStreak();
                    break;
                case MapAction.PixelPass:
                    OpenPixelPass();
                    break;
                case MapAction.Profile:
                    OpenProfile();
                    break;
                case MapAction.Dev:
                    if (devPanel != null && stack.Push(ScreenId.DevPanel))
                    {
                        devPanel.SetDevBoosters(isDevBoosters);
                        devPanel.SetFps(isFpsOn);
                        devLevel = session.CurrentLevel;
                        devPanel.SetPendingLevel(devLevel);
                        devPanel.Open();
                    }

                    break;
            }
        }

        // Module 47 (D82): the Profile dialog over the Map or the Leaderboard tab.
        private void OpenProfile()
        {
            if (!stack.Push(ScreenId.Profile))
            {
                return;
            }

            profileView.Refresh(profilePresenter);
            profileView.Open();
        }

        private void CloseProfile()
        {
            stack.Close(ScreenId.Profile);
            profileView.Close();
            if (tabs.Current == MapTab.Leaderboard)
            {
                // The player's row shows the new name and avatar at once.
                leaderboardView.Refresh(leaderboardPresenter);
            }
        }

        // Module 47 third follow-up: the "Your name" dialog over the profile, which is hidden under it (the Module 41 rule).
        private void OpenNameEdit()
        {
            if (!stack.Push(ScreenId.NameEdit))
            {
                return;
            }

            namePresenter.Begin(profilePresenter.Name);
            nameView.Invalidate();
            nameView.Refresh(namePresenter);
            profileView.SetCovered(true);
            nameView.Open();
            nameInput.Attach();
        }

        // Save renames through the profile (the rules, the save; an empty field keeps the name); Cancel, close and Back do not.
        private void CloseNameEdit(bool isSaving)
        {
            nameInput.Detach();
            if (isSaving && profilePresenter.Rename(namePresenter.Text))
            {
                profileView.Refresh(profilePresenter);
            }

            stack.Close(ScreenId.NameEdit);
            nameView.Close();
            profileView.SetCovered(false);
        }

        private void HandleNameEdit(NameEditAction action)
        {
            if (action == NameEditAction.None || stack.Top != ScreenId.NameEdit)
            {
                return;
            }

            Tap();
            switch (action)
            {
                case NameEditAction.Save:
                    CloseNameEdit(true);
                    break;
                case NameEditAction.Cancel:
                    CloseNameEdit(false);
                    break;
                case NameEditAction.Field:
                    // A touchscreen gets the device keyboard; a mouse click on the field changes nothing.
                    if (NameEditInput.IsTouchPointer)
                    {
                        nameInput.OpenScreenKeyboard(namePresenter.Text);
                    }

                    break;
            }
        }

        private void HandleNameKey(NameEditKey key)
        {
            switch (key)
            {
                case NameEditKey.Backspace:
                    namePresenter.Backspace();
                    break;
                case NameEditKey.Enter:
                    Tap();
                    CloseNameEdit(true);
                    break;
            }
        }

        private void HandleProfile(ProfileAction action)
        {
            if (action == ProfileAction.None || stack.Top != ScreenId.Profile)
            {
                return;
            }

            Tap();
            switch (action)
            {
                case ProfileAction.Edit:
                    OpenNameEdit();
                    break;
                case ProfileAction.Pick:
                    if (profilePresenter.Pick(profileView.PickedIndex))
                    {
                        profileView.Refresh(profilePresenter);
                        mapView.TopBar.ShowAvatar(profilePresenter.AvatarIndex);
                    }

                    break;
                case ProfileAction.Close:
                    CloseProfile();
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
                    LoadGame(LevelRequest.DevPicker(PerfTools.IsFpsShown(Debug.isDebugBuild, isFpsOn)));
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
                case DevPanelAction.Fps:
                    // Development only, kept for this run (Module 42): levels started from now on show the fps readout.
                    DevSetFps(!isFpsOn);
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
                case DevPanelAction.ResetDaily:
                    // Module 36: today's claim and the calendar's auto-open come back; the map opens again to show it.
                    session.DevResetDaily();
                    previousCurrentLevel = session.CurrentLevel;
                    lastPlayedLevel = 0;
                    OpenMap();
                    CloseDevPanel();
                    Debug.Log("Dev: daily rewards reset; today's reward can be claimed again.");
                    break;
                case DevPanelAction.AddStreakWin:
                    DevAddStreakWin();
                    break;
                case DevPanelAction.AddStar:
                    DevAddStar();
                    break;
                case DevPanelAction.NextSeason:
                    DevNextSeason();
                    break;
                case DevPanelAction.ResetEvents:
                    session.DevResetEvents();
                    Debug.Log("Dev: Win Streak and Pixel Pass progress reset.");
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
            // Module 37: this also moves the highest level reached, which event unlocks follow (D71); say so, since a
            // lower current level locks events again even for replays.
            Debug.Log($"Dev: current level set to {session.CurrentLevel}; levels before it count as won. Win Streak "
                      + (session.ActiveEventOf(EventKind.WinStreak) != null ? "counts" : "locked") + ", Pixel Pass "
                      + (session.ActiveEventOf(EventKind.PixelPass) != null ? "counts" : "locked") + ".");
        }

        /// <summary>
        /// Development only (Module 37): one Win Streak win through the event rule; chests are applied, logged and not
        /// queued. The panel stays open so it can be pressed again.
        /// </summary>
        internal void DevAddStreakWin()
        {
            if (!session.DevAddStreakWin(out var grants))
            {
                Debug.Log("Dev: the Win Streak does not count yet (unlocks at level " + session.Schedule.LevelOf(Feature.WinStreak) + ").");
                return;
            }

            var def = session.ActiveEventOf(EventKind.WinStreak);
            var progress = session.ProgressOf(def);
            Debug.Log($"Dev: streak {progress.Points}{GrantsText(grants)}.");
        }

        /// <summary>Development only (Module 37): one star in the current Pixel Pass season; tier rewards applied, logged, not queued.</summary>
        internal void DevAddStar()
        {
            if (!session.DevAddStar(out var grants))
            {
                Debug.Log("Dev: the Pixel Pass does not count yet (unlocks at level " + session.Schedule.LevelOf(Feature.PixelPass)
                          + ", and needs a running season).");
                return;
            }

            var def = session.ActiveEventOf(EventKind.PixelPass);
            Debug.Log($"Dev: {def.Id} stars {session.ProgressOf(def).Points}{GrantsText(grants)}.");
        }

        /// <summary>
        /// Development only (Module 37): the Dev clock jumps to the start of the next Pixel Pass season (the start date
        /// before season 1). Past seasons are dropped at the next event write; the medallion reads the new season at 0 at once.
        /// </summary>
        internal void DevNextSeason()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var next = session.NextSeasonStartUtc;
            if (next == null)
            {
                Debug.Log("Dev: there are no Pixel Pass seasons.");
                return;
            }

            devClock.JumpTo(next.Value);
            Debug.Log($"Dev: clock moved {devClock.Offset} ahead; now {clock.UtcNow:u}, season {eventCatalog.Seasons.SeasonAt(clock.UtcNow)}.");
#endif
        }

        private static string GrantsText(System.Collections.Generic.IReadOnlyList<RewardGrant> grants) =>
            grants.Count == 0 ? string.Empty : ", paid " + string.Join(", ", grants);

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
                        settingsView.SetCovered(true);
                        creditsView.OpenFirstPage();
                    }

                    break;
                case SettingsAction.LevelSelect:
                    Tap();
                    OpenLevelSelect(0);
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

        // Live while a slider is dragged; saved once when it is let go (Module 32) or the panel closes (Module 53).
        private void ApplyVolumes(bool isReleased)
        {
            settingsView.Refresh(settingsPresenter);
            sound.SetVolumes(settingsPresenter.MusicVolume, settingsPresenter.EffectsVolume);
            if (isReleased)
            {
                SaveMovedVolumes();
            }
        }

        private void SaveMovedVolumes()
        {
            var moved = SliderVolumes.Apply(settings, settingsPresenter);
            if (!moved.SameAs(settings))
            {
                SaveSettings(moved);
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
                SelectTab(MapTab.Map);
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
            if (settingsPresenter != null)
            {
                // Closed in the middle of a drag (Escape): the slider never reports its release (Module 53).
                SaveMovedVolumes();
            }

            stack.Close(ScreenId.Settings);
            settingsPresenter = null;
            settingsView.Close();
        }

        private void CloseCredits()
        {
            stack.Close(ScreenId.Credits);
            creditsView.Close();
            settingsView.SetCovered(false);
        }

        // Module 50: Level Select over Settings (Settings hidden under it, the Module 41 rule), scrolled to focusLevel's
        // row (the current level for 0).
        private void OpenLevelSelect(int focusLevel)
        {
            if (stack.Top != ScreenId.Settings || !stack.Push(ScreenId.LevelSelect))
            {
                return;
            }

            settingsView.SetCovered(true);
            levelSelectView.Refresh(levelSelectPresenter, focusLevel);
            levelSelectView.Open();
        }

        private void CloseLevelSelect()
        {
            stack.Close(ScreenId.LevelSelect);
            levelSelectView.Close();
            settingsView.SetCovered(false);
        }

        private void HandleLevelSelect(int picked)
        {
            if (picked == LevelSelectDialogView.NothingPicked || stack.Top != ScreenId.LevelSelect)
            {
                return;
            }

            Tap();
            if (picked == LevelSelectDialogView.ClosePicked)
            {
                CloseLevelSelect();
                return;
            }

            StartFreePlay(picked);
        }

        // Module 50: a level from Level Select in free play. No attempt starts (no heart check, no intro grants, no pending
        // attempt): the level loop is not asked. The map's scroll is kept so it comes back exactly as it was; the marker
        // fields stay, so the map neither walks nor re-centres. Level Select and Settings close now and reopen on return.
        private void StartFreePlay(int level)
        {
            if (IsInLevel || !levelSelectPresenter.TryPick(level, out var picked))
            {
                return;
            }

            keptMapScroll = mapView.ScrollPosition;
            isMapScrollKept = true;
            CloseLevelSelect();
            CloseSettings();
            LoadGame(LevelRequest.FreePlay(picked, session.Tiers.TierOf(picked), PerfTools.IsFpsShown(Debug.isDebugBuild, isFpsOn)));
        }

        private void OpenCard(CoinPackCardPresenter presenter)
        {
            if (!stack.Push(ScreenId.CoinPackCard))
            {
                return;
            }

            cardPresenter = presenter;
            refillView.SetCovered(true);
            cardView.Configure(presenter);
            cardView.Open();
        }

        private void CloseCard()
        {
            stack.Close(ScreenId.CoinPackCard);
            cardPresenter = null;
            cardView.Close();
            refillView.SetCovered(false);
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
                    LoadGame(LevelRequest.Campaign(level, session.Tiers.TierOf(level), DevGate.IsDevBoostersOn(Debug.isDebugBuild, isDevBoosters),
                        PerfTools.IsFpsShown(Debug.isDebugBuild, isFpsOn)));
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
                if (LevelModeRules.IsHostedResult(request.Mode))
                {
                    // The attempt never reached a level: cancelled without a loss, like a level file that failed to load
                    // (free play has no attempt to cancel, Module 50).
                    pendingNoticeLevel = request.Level;
                    isMapScrollKept = false;
                    if (LevelModeRules.RecordsResult(request.Mode))
                    {
                        loop.CancelAttempt();
                    }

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

            // Module 53: a GameBootstrap whose Awake failed has switched itself off, and its Start never runs; the map stays.
            if (bootstrap == null || !bootstrap.enabled)
            {
                Debug.LogError(bootstrap == null
                    ? $"The {GameSceneName} scene has no GameBootstrap; run Loop Blast > Setup Game Scene."
                    : $"The {GameSceneName} scene's GameBootstrap could not be set up (see the exception before this); level '{request.LevelName}' does not start.");
                if (LevelModeRules.IsHostedResult(request.Mode))
                {
                    LevelFailedToLoad();
                }
                else
                {
                    LeaveLevel();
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
            var isFromFreePlay = LevelModeRules.IsFreePlay(request.Mode);
            SetMenuShown(true);
            UpdateLayout(true);
            OpenMap();
            if (isFromFreePlay && isMapScrollKept)
            {
                // The map exactly as before free play: same scroll, no walk (the marker fields were never moved).
                mapView.RestoreScroll(keptMapScroll);
            }

            isMapScrollKept = false;
            if (levelSelectReturnLevel > 0)
            {
                // Module 50: back to Level Select over Settings, scrolled to the level just played.
                var level = levelSelectReturnLevel;
                levelSelectReturnLevel = 0;
                OpenSettings();
                OpenLevelSelect(level);
            }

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
            if (LevelModeRules.RecordsResult(request.Mode))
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
            if (!LevelModeRules.RecordsResult(request.Mode))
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
            if (LevelModeRules.RecordsResult(request.Mode))
            {
                loop.AcceptLoss();
            }
        }

        /// <inheritdoc />
        public void MapAfterLoss()
        {
            if (LevelModeRules.RecordsResult(request.Mode))
            {
                loop.ChooseAfterLoss(LossChoice.Map);
            }

            UnloadGame();
        }

        /// <inheritdoc />
        public bool RestartFromPause()
        {
            if (!LevelModeRules.RecordsResult(request.Mode))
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
            if (LevelModeRules.RecordsResult(request.Mode))
            {
                loop.LeaveToMap();
            }

            UnloadGame();
        }

        /// <inheritdoc />
        public void LevelFailedToLoad()
        {
            if (LevelModeRules.IsHostedResult(request.Mode))
            {
                pendingNoticeLevel = request.Level;
            }

            if (LevelModeRules.RecordsResult(request.Mode))
            {
                loop.CancelAttempt();
            }

            UnloadGame();
        }

        /// <inheritdoc />
        public void LeaveLevel()
        {
            if (LevelModeRules.RecordsResult(request.Mode))
            {
                loop.Abandon();
            }

            UnloadGame();
        }

        /// <inheritdoc />
        public void LeaveToLevelSelect(int level)
        {
            levelSelectReturnLevel = level;
            UnloadGame();
        }

        /// <inheritdoc />
        public bool TryNextFreeLevel(int level, out LevelRequest next)
        {
            if (LevelModeRules.IsFreePlay(request.Mode) && level >= 1 && level < session.Tiers.LevelCount)
            {
                // Module 50 follow-up: the Game scene stays loaded and loads the next level in place; only the request moves.
                var nextLevel = level + 1;
                request = LevelRequest.FreePlay(nextLevel, session.Tiers.TierOf(nextLevel), request.IsFpsShown);
                next = request;
                return true;
            }

            next = request;
            LeaveToLevelSelect(level);
            return false;
        }
    }
}
