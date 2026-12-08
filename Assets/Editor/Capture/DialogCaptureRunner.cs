using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The Play Mode half of Loop Blast > Dev > Capture All Dialogs (Module 41 review tooling). Created by
    /// <see cref="CaptureAllDialogs"/> when Play Mode has started from the Menu scene on a cleared save; advances one
    /// step per <see cref="EditorApplication.update"/>. Each scenario starts a new player through the Dev tools (Clear
    /// Saved Data, Set Current Level), reaches its states through the game's own taps and test hooks, waits for the
    /// motion with UiConfig's durations, and saves the Game view. A state that does not appear within the config's
    /// timeout skips the rest of its scenario with the reason; the next scenario starts clean. At the end it writes
    /// latest/index.txt, leaves the summary for the Editor side and exits Play Mode. Nothing of this exists in a player
    /// build or during normal play: the object lives only from that update subscription.
    /// </summary>
    internal sealed class DialogCaptureRunner
    {
        private const string Startup = "startup";

        // The longest headless run the temporary row capture plays looking for "Out of space" (Module 44), as the
        // Module 33 Play Mode test does; a level that has not overflowed by then is skipped.
        private const int TemporaryRowRecordSeconds = 600;

        private readonly DialogCaptureConfig config;
        private readonly string latestFolder;
        private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private readonly List<CaptureShot> saved = new List<CaptureShot>();
        private readonly List<SkippedCapture> skipped = new List<SkippedCapture>();
        private readonly List<Scenario> scenarios = new List<Scenario>();
        private readonly List<string> notes = new List<string>();

        private AppRoot appRoot;
        private UiConfig ui;
        private DialogCaptureList list;
        private Wait wait;
        private Scenario current;
        private int nextScenario;
        private int width;
        private int height;
        private bool isDone;

        /// <summary>A runner writing into <paramref name="latestFolder"/>.</summary>
        public DialogCaptureRunner(DialogCaptureConfig config, string latestFolder)
        {
            this.config = config ? config : throw new ArgumentNullException(nameof(config));
            this.latestFolder = latestFolder ?? throw new ArgumentNullException(nameof(latestFolder));
        }

        /// <summary>Starts stepping on every editor update until the list is done or Play Mode ends.</summary>
        public void Begin()
        {
            current = new Scenario(Startup, Array.Empty<string>(), FindApp);
            stack.Push(current.Body());
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void End()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        // The owner pressed Stop (or something else ended Play Mode): what was saved is kept and listed.
        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode && !isDone)
            {
                Finish("The run was stopped before it finished.");
            }
        }

        private void Tick()
        {
            if (isDone)
            {
                End();
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                Finish("Play Mode ended before the run finished.");
                return;
            }

            if (EditorApplication.isPaused)
            {
                return;
            }

            try
            {
                while (true)
                {
                    if (wait != null)
                    {
                        if (!wait.IsDone())
                        {
                            if (wait.IsTimedOut())
                            {
                                FailScenario($"timed out after {config.TimeoutSeconds} s waiting for {wait.What}");
                            }

                            return;
                        }

                        wait = null;
                    }

                    if (stack.Count == 0)
                    {
                        if (!StartNextScenario())
                        {
                            Finish(null);
                            return;
                        }

                        continue;
                    }

                    var top = stack.Peek();
                    if (!top.MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }

                    switch (top.Current)
                    {
                        case Wait next:
                            wait = next;
                            break;
                        case IEnumerator routine:
                            stack.Push(routine);
                            break;
                    }
                }
            }
            catch (CaptureSkip skip)
            {
                FailScenario(skip.Message);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                FailScenario($"{exception.GetType().Name}: {exception.Message}");
            }
        }

        private bool StartNextScenario()
        {
            if (list == null || nextScenario >= scenarios.Count)
            {
                return false;
            }

            current = scenarios[nextScenario++];
            stack.Push(current.Body());
            return true;
        }

        // The rest of the scenario's images are skipped with the reason; the next scenario starts from a new player.
        private void FailScenario(string reason)
        {
            stack.Clear();
            wait = null;
            if (current == null)
            {
                return;
            }

            if (current.Name == Startup)
            {
                Finish("The game did not start: " + reason);
                return;
            }

            foreach (var name in current.Shots)
            {
                if (!IsAccounted(name))
                {
                    skipped.Add(new SkippedCapture(name, reason));
                }
            }

            Debug.LogWarning($"Capture All Dialogs: {current.Name}: {reason}.");
        }

        private bool IsAccounted(string name)
        {
            foreach (var shot in saved)
            {
                if (shot.Name == name)
                {
                    return true;
                }
            }

            foreach (var entry in skipped)
            {
                if (entry.Name == name)
                {
                    return true;
                }
            }

            return false;
        }

        // Writes index.txt, leaves the summary for the Editor side and leaves Play Mode. Runs once.
        private void Finish(string problem)
        {
            if (isDone)
            {
                return;
            }

            isDone = true;
            End();
            if (list != null)
            {
                foreach (var shot in list.Shots)
                {
                    if (!IsAccounted(shot.Name))
                    {
                        skipped.Add(new SkippedCapture(shot.Name, problem ?? "the run ended before this capture"));
                    }
                }
            }

            var summary = new StringBuilder();
            if (problem != null)
            {
                summary.Append(problem).Append("\n\n");
            }

            summary.Append($"Saved {saved.Count} images to {latestFolder}.");
            try
            {
                Directory.CreateDirectory(latestFolder);
                var lines = CaptureIndex.Lines(saved, skipped, width > 0 ? width : Screen.width, height > 0 ? height : Screen.height, DateTime.Now,
                    notes);
                File.WriteAllLines(Path.Combine(latestFolder, CaptureIndex.FileName), lines, new UTF8Encoding(false));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                summary.Append($"\n\n{CaptureIndex.FileName} could not be written: {exception.Message}");
            }

            summary.Append("\n\n");
            foreach (var line in CaptureIndex.SkippedLines(skipped))
            {
                summary.Append(line).Append('\n');
            }

            CaptureAllDialogs.LeaveSummary(summary.ToString().TrimEnd());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        // ---- startup -------------------------------------------------------------------------------------------

        private IEnumerator FindApp()
        {
            yield return Until("the Menu scene's AppRoot", () =>
            {
                appRoot = Object.FindAnyObjectByType<AppRoot>();
                return appRoot != null && appRoot.Session != null && appRoot.UiConfig != null && appRoot.TopScreen == ScreenId.Map;
            });

            ui = appRoot.UiConfig;

            // Module 42: no capture shows the fps readout; the option is checked once, turned off and noted if it was on.
            if (appRoot.IsDevFpsOn)
            {
                appRoot.DevSetFps(false);
                notes.Add(CaptureIndex.FpsTurnedOffNote);
            }

            var script = TutorialScriptLoader.Load(appRoot.Session.Schedule, ui);
            list = new DialogCaptureList(script, appRoot.Session.Schedule, appRoot.Session.Tiers);
            skipped.AddRange(list.Unreachable);
            BuildScenarios();
        }

        private void BuildScenarios()
        {
            Add("map screens", MapScreens, DialogCaptureList.Names.Map, DialogCaptureList.Names.Settings, DialogCaptureList.Names.Credits,
                DialogCaptureList.Names.Shop, DialogCaptureList.Names.Leaderboard, DialogCaptureList.Names.LeaderboardTop, DialogCaptureList.Names.Notice);
            Add("credits last page", CreditsLastPage, DialogCaptureList.Names.CreditsPage2);
            Add("profile", ProfileScreen, DialogCaptureList.Names.Profile, DialogCaptureList.Names.NameEdit);
            Add("daily calendar", DailyCalendar, DialogCaptureList.Names.DailyCalendar);
            foreach (var card in list.MapCards)
            {
                var shot = card;
                Add("map card " + card.Title, () => MapCard(shot), card.Shot.Name);
            }

            Add("win streak screen", WinStreakScreen, DialogCaptureList.Names.WinStreak);
            Add("pixel pass screen", PixelPassScreen, DialogCaptureList.Names.PixelPass, DialogCaptureList.Names.PixelPassUnlocked);
            Add("tutorial", TutorialLevel1, DialogCaptureList.Names.TutorialLevel1);
            Add("pause and hearts", PauseAndHearts, DialogCaptureList.Names.Level, DialogCaptureList.Names.Pause,
                DialogCaptureList.Names.PauseRestartWarning, DialogCaptureList.Names.PauseLeaveWarning, DialogCaptureList.Names.HeartRefill,
                DialogCaptureList.Names.HeartRefillCoinPack);
            Add("level tiers", LevelTiers, DialogCaptureList.Names.LevelHard, DialogCaptureList.Names.LevelVeryHard);
            Add("locked boosters", LockedBoosters, DialogCaptureList.Names.LevelBoostersLocked);
            Add("booster purchase", BoosterPurchase, DialogCaptureList.Names.LevelBoostersEmpty, DialogCaptureList.Names.BoosterPurchase,
                DialogCaptureList.Names.BoosterPurchaseCoinPack);
            Add("loss flow", LossFlow, DialogCaptureList.Names.ContinueOffer, DialogCaptureList.Names.GiveUpWarning, DialogCaptureList.Names.Defeated);
            Add("temporary row", TemporaryRow, DialogCaptureList.Names.LevelTemporaryRow);
            Add("locked offer", LockedOffer, DialogCaptureList.Names.ContinueOfferLocked);
            Add("paid continue", PaidContinue, DialogCaptureList.Names.ContinueOfferCoinPack);
            Add("loss overlay", LossOverlay, DialogCaptureList.Names.LoseOverlay);
            Add("plain win", () => Win(DialogCaptureList.Names.WinPlain, list.PlainWinLevel, EventSetup.None), DialogCaptureList.Names.WinPlain);
            Add("chest win", () => Win(DialogCaptureList.Names.WinChest, list.PlayLevel, EventSetup.Chest), DialogCaptureList.Names.WinChest);
            Add("tier win", () => Win(DialogCaptureList.Names.WinTier, list.PassLevel, EventSetup.Tier), DialogCaptureList.Names.WinTier);
            Add("multi tier win", () => Win(DialogCaptureList.Names.WinMultiTier, list.MultiTierLevel, EventSetup.TwoTiers),
                DialogCaptureList.Names.WinMultiTier);
            Add("hard win", () => Win(DialogCaptureList.Names.WinHard, list.HardLevel, EventSetup.None), DialogCaptureList.Names.WinHard);
            Add("very hard win", () => Win(DialogCaptureList.Names.WinVeryHard, list.VeryHardLevel, EventSetup.None),
                DialogCaptureList.Names.WinVeryHard);
            Add("free play", FreePlay, DialogCaptureList.Names.LevelSelect, DialogCaptureList.Names.LevelFreePlay, DialogCaptureList.Names.FreePlayWin,
                DialogCaptureList.Names.FreePlayLoss);
            foreach (var level in list.IntroLevels)
            {
                var names = new string[level.Cards.Count];
                for (var i = 0; i < names.Length; i++)
                {
                    names[i] = level.Cards[i].Shot.Name;
                }

                var intro = level;
                Add("intro cards of level " + level.Level, () => IntroCards(intro), names);
            }
        }

        private void Add(string name, Func<IEnumerator> body, params string[] shots) => scenarios.Add(new Scenario(name, shots, body));

        // ---- Menu scene ----------------------------------------------------------------------------------------

        private IEnumerator MapScreens()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return Capture(DialogCaptureList.Names.Map);

            appRoot.PressSettings();
            yield return MenuDialog(ScreenId.Settings);
            yield return Capture(DialogCaptureList.Names.Settings);

            appRoot.PressCredits();
            yield return MenuDialog(ScreenId.Credits);
            yield return Capture(DialogCaptureList.Names.Credits);
            yield return BackToMap();

            yield return Tab(MapTab.Shop, ScreenId.Shop);
            yield return Capture(DialogCaptureList.Names.Shop);
            yield return Tab(MapTab.Leaderboard, ScreenId.Leaderboard);
            yield return Capture(DialogCaptureList.Names.Leaderboard);
            appRoot.Leaderboard.ScrollToTop();
            yield return Frames(config.SettleFrames);
            yield return Capture(DialogCaptureList.Names.LeaderboardTop);
            yield return Tab(MapTab.Map, ScreenId.Map);

            appRoot.ShowLevelFailedNotice(list.PlayLevel);
            yield return MenuDialog(ScreenId.Notice);
            yield return Capture(DialogCaptureList.Names.Notice);
        }

        // Module 47: the Profile dialog through a tap on the top bar's avatar (the map capture shows the avatar button).
        private IEnumerator ProfileScreen()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            appRoot.PressTopBarAvatar();
            yield return MenuDialog(ScreenId.Profile);
            yield return Capture(DialogCaptureList.Names.Profile);

            // Module 47 third follow-up: Edit opens the name dialog over the profile.
            appRoot.TapProfileEdit();
            yield return MenuDialog(ScreenId.NameEdit);
            yield return Capture(DialogCaptureList.Names.NameEdit);
            yield return BackToMap();
        }

        // Credits opened as from Settings, then Next pressed up to the last page.
        private IEnumerator CreditsLastPage()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            appRoot.PressSettings();
            yield return MenuDialog(ScreenId.Settings);
            appRoot.PressCredits();
            yield return MenuDialog(ScreenId.Credits);
            var credits = appRoot.Credits;
            if (credits.PageCount < 2)
            {
                throw new CaptureSkip("the credits fit one page, so there is no second page");
            }

            while (credits.Page < credits.PageCount)
            {
                credits.PressNext();
                yield return Frames(1);
            }

            yield return Frames(config.SettleFrames);
            yield return Capture(DialogCaptureList.Names.CreditsPage2);
        }

        private IEnumerator DailyCalendar()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            appRoot.PressDaily();
            yield return MenuDialog(ScreenId.DailyRewards);
            yield return Capture(DialogCaptureList.Names.DailyCalendar);
        }

        // The card arrives by itself on the map, as it does for a player reaching that level.
        private IEnumerator MapCard(MapCardShot card)
        {
            // Earlier levels count as taught (Set Current Level), this level's card does not, as for a player arriving.
            yield return NewPlayer(card.Shot.Level, false, false);
            yield return Until("the \"" + card.Title + "\" map card", () => appRoot.ShownMapCard != null);
            if (appRoot.ShownMapCard.Title != card.Title)
            {
                throw new CaptureSkip($"the map opened the \"{appRoot.ShownMapCard.Title}\" card instead");
            }

            yield return Motion(ui.DialogInSeconds);
            yield return Capture(card.Shot.Name);
        }

        private IEnumerator WinStreakScreen()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            var def = ActiveEvent(EventKind.WinStreak);
            yield return SetPoints(def, FirstGoal(def) - 1);
            appRoot.PressWinStreakMedallion();
            yield return MenuDialog(ScreenId.WinStreak);
            yield return Capture(DialogCaptureList.Names.WinStreak);
        }

        private IEnumerator PixelPassScreen()
        {
            yield return NewPlayer(list.PassLevel, true, true);
            var def = ActiveEvent(EventKind.PixelPass);
            yield return SetPoints(def, FirstGoal(def));
            appRoot.PressPixelPassMedallion();
            yield return MenuDialog(ScreenId.PixelPass);
            yield return Capture(DialogCaptureList.Names.PixelPass);

            appRoot.PressPassUnlock();
            yield return MenuDialog(ScreenId.EventRewards);
            yield return Capture(DialogCaptureList.Names.PixelPassUnlocked);
        }

        // ---- Game scene ----------------------------------------------------------------------------------------

        private IEnumerator TutorialLevel1()
        {
            yield return NewPlayer(1, true, false);
            yield return StartLevel(1);
            yield return Until("the first tutorial step", () => Game().IsTutorialDimmed);
            yield return Motion(ui.DialogInSeconds);
            yield return Capture(DialogCaptureList.Names.TutorialLevel1);
        }

        private IEnumerator PauseAndHearts()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return SetPoints(ActiveEvent(EventKind.WinStreak), 1);
            yield return StartLevel(list.PlayLevel);
            yield return Capture(DialogCaptureList.Names.Level);

            Game().PressPause();
            yield return GameDialog(ScreenId.Pause);
            yield return Capture(DialogCaptureList.Names.Pause);

            Game().PressPauseRestart();
            yield return GameDialog(ScreenId.LossWarning);
            yield return Capture(DialogCaptureList.Names.PauseRestartWarning);

            // "Keep playing" in front of the pause panel closes both and the level plays on (Module 41 follow-up), so the
            // pause panel is opened again for its Return.
            Game().PressKeepPlaying();
            yield return Until("the level with no dialog", () => Game().TopDialog == ScreenId.Level);
            yield return Motion(ui.DialogOutSeconds);
            Game().PressPause();
            yield return GameDialog(ScreenId.Pause);
            Game().PressPauseReturn();
            yield return GameDialog(ScreenId.LossWarning);
            yield return Capture(DialogCaptureList.Names.PauseLeaveWarning);

            // Leaving costs the heart Heart refill then offers back.
            // Back on the map its arrivals run again: today's unclaimed calendar opens at once (dismissing it earlier did
            // not mark it shown), so it is dismissed before Heart refill opens.
            Game().ConfirmLossWarning();
            yield return Until("the Game scene to unload after leaving the level", () => !appRoot.IsInLevel);
            yield return Frames(config.SettleFrames);
            appRoot.DismissMapArrivals();
            yield return Until("the map after leaving the level", () => appRoot.TopScreen == ScreenId.Map);
            yield return Motion(ui.DialogOutSeconds);
            appRoot.PressAddHearts();
            yield return MenuDialog(ScreenId.HeartRefill);
            yield return Capture(DialogCaptureList.Names.HeartRefill);

            appRoot.PressRefill();
            yield return MenuDialog(ScreenId.CoinPackCard);
            yield return Capture(DialogCaptureList.Names.HeartRefillCoinPack);
        }

        // Module 42: the first Hard and Very Hard levels with no dialog: the title's tier colour and the bar's tint.
        private IEnumerator LevelTiers()
        {
            yield return LevelShot(list.HardLevel, DialogCaptureList.Names.LevelHard);
            yield return LevelShot(list.VeryHardLevel, DialogCaptureList.Names.LevelVeryHard);
        }

        // Module 42: an early level whose later boosters are still locked.
        private IEnumerator LockedBoosters()
        {
            yield return LevelShot(list.BoostersLockedLevel, DialogCaptureList.Names.LevelBoostersLocked);
        }

        private IEnumerator LevelShot(int level, string name)
        {
            yield return NewPlayer(level, true, true);
            yield return StartLevel(level);
            yield return Capture(name);
        }

        // Add Tray is used once, as a tap does; at 0 its "+" opens Booster purchase.
        private IEnumerator BoosterPurchase()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return StartLevel(list.PlayLevel);
            if (!Game().UseBooster(BoosterKind.AddTray))
            {
                throw new CaptureSkip("Add Tray could not be used at the level start");
            }

            yield return Until("Add Tray at 0", () => Game().CanOfferBoosterPurchase(BoosterKind.AddTray));

            // Module 42: the green "+" badge, once the Add Tray flight has landed.
            yield return Motion(appRoot.EffectsConfig.AddTrayFlySeconds + appRoot.EffectsConfig.AddTrayLandSeconds);
            yield return Capture(DialogCaptureList.Names.LevelBoostersEmpty);
            Game().OpenBoosterPurchase(BoosterKind.AddTray);
            yield return GameDialog(ScreenId.BoosterPurchase);
            yield return Capture(DialogCaptureList.Names.BoosterPurchase);

            Game().PressDialogBuy();
            yield return GameDialog(ScreenId.CoinPackCard);
            yield return Capture(DialogCaptureList.Names.BoosterPurchaseCoinPack);
        }

        // Module 50: Settings > Level Select, a level past the current one in free play, its win card, then Next level and
        // the next level's loss card; Level Select at the end leaves for the map with Level Select open.
        private IEnumerator FreePlay()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            appRoot.PressSettings();
            yield return MenuDialog(ScreenId.Settings);
            appRoot.PressLevelSelect();
            yield return MenuDialog(ScreenId.LevelSelect);
            yield return Capture(DialogCaptureList.Names.LevelSelect);

            var level = list.FreePlayLevel;
            appRoot.TapLevelSelectNode(level);
            yield return FreePlayLevel(level);
            yield return Capture(DialogCaptureList.Names.LevelFreePlay);

            if (!Game().ShowFreePlayResultForCapture(true))
            {
                throw new CaptureSkip("the free play level did not open its win card");
            }

            yield return GameDialog(ScreenId.FreePlayWin);
            yield return Capture(DialogCaptureList.Names.FreePlayWin);

            // Next level loads the next level in place (Module 50 follow-up); any intro card it opens is tapped closed as a
            // player would, so the loss card can open over the running level.
            Game().PressFreePlayMain();
            yield return FreePlayLevel(level + 1);
            yield return CloseIntroCards();
            if (!Game().ShowFreePlayResultForCapture(false))
            {
                throw new CaptureSkip("the next free play level did not open its loss card");
            }

            yield return GameDialog(ScreenId.FreePlayLoss);
            yield return Capture(DialogCaptureList.Names.FreePlayLoss);
            Game().PressFreePlayLevelSelect();
            yield return Until("the map with Level Select after free play", () => !appRoot.IsInLevel && appRoot.TopScreen == ScreenId.LevelSelect);
        }

        // Every New feature or New booster card open on the level, tapped closed one by one after it came in.
        private IEnumerator CloseIntroCards()
        {
            var presses = Enum.GetValues(typeof(ScreenId)).Length;
            while (presses-- > 0 && (Game().TopDialog == ScreenId.FeatureCard || Game().TopDialog == ScreenId.BoosterCard))
            {
                yield return Motion(ui.DialogInSeconds);
                Game().PressIntroCard();
                yield return Frames(1);
            }

            yield return Until("the level with no dialog", () => !Game().IsDialogOpen);
            yield return Motion(ui.DialogOutSeconds);
        }

        // A free play level of the app root's request has started (in place after Next level, Module 50 follow-up).
        private IEnumerator FreePlayLevel(int level)
        {
            yield return Until($"free play level {level} to start", () =>
            {
                var game = FindGame();
                return appRoot.Request.Mode == LevelMode.FreePlay && appRoot.Request.Level == level && game != null && game.Driver != null
                       && game.Level != null;
            });
            yield return Frames(config.SettleFrames);
        }

        private IEnumerator LossFlow()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return StartLevel(list.PlayLevel);
            Game().ShowContinueOfferForCapture(LossKind.OutOfSpace);
            yield return GameDialog(ScreenId.ContinueOffer);
            yield return Capture(DialogCaptureList.Names.ContinueOffer);

            Game().DeclineContinueOffer();
            yield return GameDialog(ScreenId.LossWarning);
            yield return Capture(DialogCaptureList.Names.GiveUpWarning);

            // The card shows the hearts before the loss, the heart leaves (UiConfig heartLeaveSeconds), then the count after.
            Game().ConfirmLossWarning();
            yield return GameDialog(ScreenId.Defeated);
            yield return Motion(ui.HeartLeaveSeconds);
            yield return Capture(DialogCaptureList.Names.Defeated);
        }

        // Module 44: the temporary Slot row on toy_slot. A headless run of the level launching from the Queue only finds the
        // "Out of space" tick; the level replays that script faster than real time, the free continue is accepted and the
        // row is captured while its Shooters wait in it (nothing relaunches them).
        private IEnumerator TemporaryRow()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return StartLevel(list.PlayLevel);
            var game = Game();
            var script = RecordOverflow(game.Level, game.Config, out var lossTick);
            game.Restart();
            game.Driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / game.Config.TicksPerSecond;
            try
            {
                // At worst the replay runs in real time: the loss's play time on top of the usual timeout.
                var deadline = Now + (double)lossTick / game.Config.TicksPerSecond + config.TimeoutSeconds;
                yield return new Wait("\"Out of space\" and the continue offer",
                    () => FindGame() != null && FindGame().TopDialog == ScreenId.ContinueOffer, deadline);
            }
            finally
            {
                Time.captureDeltaTime = 0f;
            }

            // Only a real "Out of space" opens the row: the continue_offer capture's offer leaves the simulation running,
            // and a continue sent to a level that is not lost is refused (NotLost), so that path cannot reach this state.
            var reason = Game().Driver.Sim.State.LossReason;
            if (reason != LossReason.SlotOverflow)
            {
                throw new CaptureSkip($"the replay ended in {reason}, not \"Out of space\"");
            }

            yield return Motion(ui.DialogInSeconds);
            if (!Game().PressContinueOffer())
            {
                throw new CaptureSkip("the continue offer did not accept a free continue");
            }

            // With no dialog open the level's dialog stack reports the level itself (ScreenId.Level), not None.
            yield return Until("the temporary row", () => Game().TemporaryCellsShown > 0 && Game().TopDialog == ScreenId.Level);
            yield return Motion(ui.DialogOutSeconds);
            if (Game().TopDialog != ScreenId.Level || Game().TemporaryCellsShown == 0)
            {
                throw new CaptureSkip($"the row did not stay open with nothing over it (top {Game().TopDialog})");
            }

            yield return Capture(DialogCaptureList.Names.LevelTemporaryRow);
        }

        // Every launch from the Queue a headless Sim of level accepts, never a relaunch, up to its "Out of space" loss.
        private static List<(int Tick, SimInput Input)> RecordOverflow(LoopBlast.Core.LevelData level, SimConfigData simConfig, out int lossTick)
        {
            var sim = new Sim(level, simConfig);
            var script = new List<(int Tick, SimInput Input)>();
            var inputs = new List<SimInput>();
            var maxTicks = simConfig.TicksPerSecond * TemporaryRowRecordSeconds;
            while (sim.State.Phase != SimPhase.Lost && sim.State.Phase != SimPhase.Won && sim.State.Tick < maxTicks)
            {
                inputs.Clear();
                var state = sim.State;
                for (var column = 0; state.FreeTrays > 0 && column < state.Queue.ColumnCount; column++)
                {
                    if (state.Queue.IsFrontGroupLaunchable(column) && state.Queue.FrontGroup(column).Count <= state.FreeTrays)
                    {
                        var input = SimInput.LaunchFromQueue(column);
                        script.Add((state.Tick, input));
                        inputs.Add(input);
                        break;
                    }
                }

                sim.Step(inputs);
            }

            if (sim.State.Phase != SimPhase.Lost || sim.State.LossReason != LossReason.SlotOverflow)
            {
                throw new CaptureSkip($"level {level.Id} does not run out of space when launched from the Queue only");
            }

            lossTick = sim.State.Tick;
            return script;
        }

        private IEnumerator LockedOffer()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return StartLevel(list.PlayLevel);
            Game().ShowContinueOfferForCapture(LossKind.Locked);
            yield return GameDialog(ScreenId.ContinueOffer);
            yield return Capture(DialogCaptureList.Names.ContinueOfferLocked);
        }

        // The game's one free continue is used first, so this offer costs more than the coins held.
        private IEnumerator PaidContinue()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return StartLevel(list.PlayLevel);
            var session = appRoot.Session;
            if (session.ContinuePrice == 0 && !session.TryBuyContinue())
            {
                throw new CaptureSkip("the free continue could not be used up");
            }

            if (session.State.Wallet.Coins >= session.ContinuePrice)
            {
                throw new CaptureSkip($"a new player's {session.State.Wallet.Coins} coins pay the {session.ContinuePrice} continue");
            }

            Game().ShowContinueOfferForCapture(LossKind.OutOfSpace);
            yield return GameDialog(ScreenId.ContinueOffer);
            Game().PressDialogBuy();
            yield return GameDialog(ScreenId.CoinPackCard);
            yield return Capture(DialogCaptureList.Names.ContinueOfferCoinPack);
        }

        private IEnumerator LossOverlay()
        {
            yield return NewPlayer(list.PlayLevel, true, true);
            yield return StartLevel(list.PlayLevel);
            if (!Game().ShowLossOverlayForCapture(LossReason.SlotOverflow))
            {
                throw new CaptureSkip("the result overlay could not be shown");
            }

            yield return Until("the result overlay", () => Game().IsOverlayVisible);
            yield return Motion(ui.DialogInSeconds);
            yield return Capture(DialogCaptureList.Names.LoseOverlay);
        }

        private IEnumerator Win(string name, int level, EventSetup setup)
        {
            if (level <= 0)
            {
                throw new CaptureSkip("no level in the tier table fits this win");
            }

            yield return NewPlayer(level, true, true);
            var tier = appRoot.Session.Tiers.TierOf(level);
            switch (setup)
            {
                case EventSetup.Chest:
                {
                    var def = ActiveEvent(EventKind.WinStreak);
                    yield return SetPoints(def, FirstGoal(def) - def.Rule.PointsFor(tier));
                    break;
                }
                case EventSetup.Tier:
                {
                    var def = ActiveEvent(EventKind.PixelPass);
                    yield return SetPoints(def, FirstGoal(def) - def.Rule.PointsFor(tier));
                    break;
                }
                case EventSetup.TwoTiers:
                {
                    var def = ActiveEvent(EventKind.PixelPass);
                    yield return SetPoints(def, TwoTierStart(def, def.Rule.PointsFor(tier)));
                    break;
                }
            }

            yield return StartLevel(level);
            if (!Game().ShowWinForCapture())
            {
                throw new CaptureSkip("the win screen could not be opened");
            }

            yield return GameDialog(ScreenId.WinResult);

            // The coin count-up, then each event card's fill, as the win screen times them from its opening.
            var opened = Now;
            var countUp = ui.WinCountUpSeconds;
            yield return Motion(Math.Max(ui.DialogInSeconds, countUp));
            var cards = Game().WinView.EventCardsShown;
            if (cards > 0)
            {
                var end = EventCardLayout.CardStart(cards - 1, countUp, ui.EventCardFillSeconds, ui.EventCardDelaySeconds) + ui.EventCardFillSeconds;
                yield return Seconds(opened + end - Now);
            }

            yield return Capture(name);
        }

        private IEnumerator IntroCards(IntroLevel level)
        {
            yield return NewPlayer(level.Level, true, false);
            yield return StartLevel(level.Level);
            foreach (var card in level.Cards)
            {
                var screen = card.IsBooster ? ScreenId.BoosterCard : ScreenId.FeatureCard;
                yield return GameDialog(screen);
                yield return Capture(card.Shot.Name);
                Game().PressIntroCard();
                yield return Frames(1);
            }
        }

        // ---- shared steps ----------------------------------------------------------------------------------------

        // Out of any level, every menu dialog closed, then a new player at level (tutorials of earlier levels seen).
        private IEnumerator NewPlayer(int level, bool isArrivalDismissed, bool isTutorialSeen)
        {
            if (level <= 0)
            {
                throw new CaptureSkip("no level in the schedule and tier table fits this state");
            }

            if (appRoot.IsInLevel)
            {
                yield return Until("the running level to finish loading", () => FindGame() != null || !appRoot.IsInLevel);
                if (appRoot.IsInLevel)
                {
                    appRoot.LeaveLevel();
                }

                yield return Until("the Game scene to unload", () => !appRoot.IsInLevel);
            }

            yield return BackToMap();
            appRoot.DevClearSavedData();
            if (level > 1)
            {
                appRoot.DevSetCurrentLevel(level);
            }

            if (isTutorialSeen)
            {
                appRoot.DevSetTutorialsSeen(true);
            }

            if (isArrivalDismissed)
            {
                appRoot.DismissMapArrivals();
            }

            yield return Motion(ui.DialogOutSeconds);
        }

        private IEnumerator BackToMap()
        {
            var presses = Enum.GetValues(typeof(ScreenId)).Length;
            while (appRoot.TopScreen != ScreenId.Map && presses-- > 0)
            {
                appRoot.PressBack();
                yield return Frames(1);
            }

            yield return Until("the map", () => appRoot.TopScreen == ScreenId.Map && !appRoot.IsTabSliding);
            yield return Motion(ui.DialogOutSeconds);
        }

        private IEnumerator Tab(MapTab tab, ScreenId screen)
        {
            appRoot.PressTab(tab);
            yield return Until(tab + " tab", () => appRoot.TopScreen == screen && !appRoot.IsTabSliding);
            yield return Frames(config.SettleFrames);
        }

        private IEnumerator MenuDialog(ScreenId screen)
        {
            yield return Until(screen.ToString(), () => appRoot.TopScreen == screen);
            yield return Motion(ui.DialogInSeconds);
        }

        private IEnumerator GameDialog(ScreenId screen)
        {
            yield return Until(screen.ToString(), () => FindGame() != null && FindGame().TopDialog == screen);
            yield return Motion(ui.DialogInSeconds);
        }

        private IEnumerator StartLevel(int level)
        {
            appRoot.PressNode(level);
            yield return Until($"level {level} to start", () =>
            {
                var game = FindGame();
                return game != null && game.Driver != null && game.Level != null;
            });
            yield return Frames(config.SettleFrames);
        }

        // Event points through the Dev tools, one win or star at a time, so the event's own rule applies.
        private IEnumerator SetPoints(EventDef def, int points)
        {
            var session = appRoot.Session;
            var target = Math.Max(0, points);
            var guard = target + 1;
            while (session.ProgressOf(def).Points < target && guard-- > 0)
            {
                if (def.Kind == EventKind.WinStreak)
                {
                    appRoot.DevAddStreakWin();
                }
                else
                {
                    appRoot.DevAddStar();
                }
            }

            if (session.ProgressOf(def).Points != target)
            {
                throw new CaptureSkip($"{def.Id} could not be set to {target} points");
            }

            yield return Frames(1);
        }

        private EventDef ActiveEvent(EventKind kind)
        {
            var def = appRoot.Session.ActiveEventOf(kind);
            if (def == null)
            {
                throw new CaptureSkip($"no {kind} event is running at this level and date");
            }

            return def;
        }

        // The first chest (Win Streak checkpoint) or the first tier (Pixel Pass).
        private static int FirstGoal(EventDef def)
        {
            if (def.Kind == EventKind.WinStreak && def.Rule.Checkpoints != null && def.Rule.Checkpoints.Count > 0)
            {
                return def.Rule.Checkpoints[0];
            }

            if (def.Tiers.Count > 0)
            {
                return def.Tiers[0].Threshold;
            }

            throw new CaptureSkip($"{def.Id} has no goal");
        }

        // The fewest starting points from which one win of added points crosses two tier thresholds.
        private static int TwoTierStart(EventDef def, int added)
        {
            var top = def.Tiers.Count > 0 ? def.Tiers[def.Tiers.Count - 1].Threshold : 0;
            for (var start = 0; start < top; start++)
            {
                var crossed = 0;
                foreach (var tier in def.Tiers)
                {
                    crossed += tier.Threshold > start && tier.Threshold <= start + added ? 1 : 0;
                }

                if (crossed >= 2)
                {
                    return start;
                }
            }

            throw new CaptureSkip($"one win of {added} stars never crosses two {def.Id} tiers");
        }

        private IEnumerator Capture(string name)
        {
            var shot = list.Get(name);
            yield return Frames(config.SettleFrames);
            var path = Path.Combine(latestFolder, shot.FileName);
            if (width == 0)
            {
                width = Screen.width;
                height = Screen.height;
            }

            ScreenCapture.CaptureScreenshot(path);
            yield return Until(shot.FileName + " to be written", () => File.Exists(path) && new FileInfo(path).Length > 0);
            yield return Frames(1);
            saved.Add(shot);
            CaptureAllDialogs.LeaveProgress(saved.Count);
        }

        private GameBootstrap FindGame() => Object.FindAnyObjectByType<GameBootstrap>();

        private GameBootstrap Game()
        {
            var game = FindGame();
            if (game == null)
            {
                throw new CaptureSkip("the Game scene is not loaded");
            }

            return game;
        }

        private static double Now => EditorApplication.timeSinceStartup;

        // A dialog's motion: its duration, then the settle frames.
        private IEnumerator Motion(float seconds)
        {
            yield return Seconds(seconds);
            yield return Frames(config.SettleFrames);
        }

        private Wait Until(string what, Func<bool> isDone) => new Wait(what, isDone, Now + config.TimeoutSeconds);

        private static Wait Seconds(double seconds)
        {
            var end = Now + Math.Max(0.0, seconds);
            return new Wait("time", () => Now >= end, double.MaxValue);
        }

        private static Wait Frames(int count)
        {
            var end = Time.frameCount + Math.Max(0, count);
            return new Wait("frames", () => Time.frameCount >= end, double.MaxValue);
        }

        private enum EventSetup
        {
            None,
            Chest,
            Tier,
            TwoTiers
        }

        private sealed class Scenario
        {
            private readonly Func<IEnumerator> body;

            public Scenario(string name, IReadOnlyList<string> shots, Func<IEnumerator> body)
            {
                Name = name;
                Shots = shots;
                this.body = body;
            }

            public string Name { get; }

            public IReadOnlyList<string> Shots { get; }

            public IEnumerator Body() => body();
        }

        private sealed class Wait
        {
            private readonly Func<bool> isDone;
            private readonly double deadline;

            public Wait(string what, Func<bool> isDone, double deadline)
            {
                What = what;
                this.isDone = isDone;
                this.deadline = deadline;
            }

            public string What { get; }

            public bool IsDone() => isDone();

            public bool IsTimedOut() => Now > deadline;
        }

        // A state that cannot be reached on this data; its scenario is skipped with the message.
        private sealed class CaptureSkip : Exception
        {
            public CaptureSkip(string message) : base(message)
            {
            }
        }
    }
}
