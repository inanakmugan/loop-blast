using System;
using System.Collections.Generic;
using System.Text;
using LoopBlast.Meta;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>A New feature or New booster card a level opens at its start, in the order the level opens them.</summary>
    public sealed class IntroCardShot
    {
        /// <summary>A card shot.</summary>
        public IntroCardShot(CaptureShot shot, bool isBooster)
        {
            Shot = shot ?? throw new ArgumentNullException(nameof(shot));
            IsBooster = isBooster;
        }

        /// <summary>The image.</summary>
        public CaptureShot Shot { get; }

        /// <summary>Whether it is a New booster card (else a New feature card).</summary>
        public bool IsBooster { get; }
    }

    /// <summary>A level whose start opens intro cards, with the cards in order.</summary>
    public sealed class IntroLevel
    {
        /// <summary>A level and its cards.</summary>
        public IntroLevel(int level, IReadOnlyList<IntroCardShot> cards)
        {
            Level = level;
            Cards = cards ?? throw new ArgumentNullException(nameof(cards));
        }

        /// <summary>The campaign level.</summary>
        public int Level { get; }

        /// <summary>Its cards, features first then boosters, as LevelIntroPresenter opens them.</summary>
        public IReadOnlyList<IntroCardShot> Cards { get; }
    }

    /// <summary>A "Now unlocked" map card and the current level at which it arrives on the map.</summary>
    public sealed class MapCardShot
    {
        /// <summary>A map card shot.</summary>
        public MapCardShot(CaptureShot shot, string title)
        {
            Shot = shot ?? throw new ArgumentNullException(nameof(shot));
            Title = title;
        }

        /// <summary>The image; its level is the one the card arrives at.</summary>
        public CaptureShot Shot { get; }

        /// <summary>The card's title, to check the right card is open.</summary>
        public string Title { get; }
    }

    /// <summary>
    /// Every image of Loop Blast > Dev > Capture All Dialogs (Module 41 review tooling), with its level and state, in
    /// run order. The levels come from the unlock schedule and the tier table, and the intro and map card images from
    /// the tutorial data, so the same data gives the same list every run. Pure; the runner reaches each state.
    /// </summary>
    public sealed class DialogCaptureList
    {
        /// <summary>The fixed capture names.</summary>
        public static class Names
        {
            public const string Map = "map";
            public const string Settings = "settings";
            public const string Credits = "credits";
            public const string CreditsPage2 = "credits_page_2";
            public const string Shop = "shop";
            public const string ShopCoinPack = "shop_coin_pack";
            public const string Leaderboard = "leaderboard";
            public const string Notice = "notice";
            public const string DailyCalendar = "daily_calendar";
            public const string WinStreak = "win_streak";
            public const string PixelPass = "pixel_pass";
            public const string PixelPassUnlocked = "pixel_pass_unlocked";
            public const string HeartRefill = "heart_refill";
            public const string HeartRefillCoinPack = "heart_refill_coin_pack";
            public const string TutorialLevel1 = "tutorial_level_1";
            public const string Level = "level";
            public const string Pause = "pause";
            public const string PauseRestartWarning = "pause_restart_warning";
            public const string PauseLeaveWarning = "pause_leave_warning";
            public const string BoosterPurchase = "booster_purchase";
            public const string BoosterPurchaseCoinPack = "booster_purchase_coin_pack";
            public const string ContinueOffer = "continue_offer";
            public const string GiveUpWarning = "give_up_warning";
            public const string Defeated = "defeated";
            public const string ContinueOfferLocked = "continue_offer_locked";
            public const string ContinueOfferCoinPack = "continue_offer_coin_pack";
            public const string LoseOverlay = "lose_overlay";
            public const string WinPlain = "win_plain";
            public const string WinChest = "win_chest";
            public const string WinTier = "win_tier";
            public const string WinMultiTier = "win_multi_tier";
            public const string WinHard = "win_hard";
            public const string WinVeryHard = "win_very_hard";
            public const string LevelHard = "level_hard";
            public const string LevelVeryHard = "level_very_hard";
            public const string LevelBoostersLocked = "level_boosters_locked";
            public const string LevelBoostersEmpty = "level_boosters_empty";
            public const string LevelTemporaryRow = "level_temporary_row";
            public const string LeaderboardTop = "leaderboard_top";
            public const string Profile = "profile";
            public const string NameEdit = "name_edit";
            public const string LevelSelect = "level_select";
            public const string LevelFreePlay = "level_free_play";
            public const string FreePlayWin = "free_play_win";
            public const string FreePlayLoss = "free_play_loss";
        }

        /// <summary>Prefix of a New feature card image.</summary>
        public const string IntroFeaturePrefix = "intro_feature_";

        /// <summary>Prefix of a New booster card image.</summary>
        public const string IntroBoosterPrefix = "intro_booster_";

        /// <summary>Prefix of a "Now unlocked" map card image.</summary>
        public const string MapCardPrefix = "map_card_";

        /// <summary>Why shop_coin_pack is never captured.</summary>
        public const string ShopCoinPackReason =
            "the Shop tab buys coin packs directly and never opens a coin-pack card; the Shop page is captured as \"shop\"";

        private readonly List<CaptureShot> shots = new List<CaptureShot>();
        private readonly Dictionary<string, CaptureShot> byName = new Dictionary<string, CaptureShot>(StringComparer.Ordinal);
        private readonly List<IntroLevel> introLevels = new List<IntroLevel>();
        private readonly List<MapCardShot> mapCards = new List<MapCardShot>();

        /// <summary>The list for this data; throws when a name repeats.</summary>
        public DialogCaptureList(TutorialScript script, UnlockSchedule schedule, LevelTierTable tiers)
        {
            if (script == null)
            {
                throw new ArgumentNullException(nameof(script));
            }

            Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
            Tiers = tiers ?? throw new ArgumentNullException(nameof(tiers));

            var streakLevel = schedule.LevelOf(Feature.WinStreak);
            var passLevel = schedule.LevelOf(Feature.PixelPass);
            var boosterLevel = 0;
            var firstBoosterLevel = int.MaxValue;
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                var unlock = schedule.LevelOf(BoosterIds.FeatureOf((BoosterId)i));
                boosterLevel = Math.Max(boosterLevel, unlock);
                firstBoosterLevel = Math.Min(firstBoosterLevel, unlock);
            }

            // A Normal level with the Win Streak on and every booster unlocked, before the Pixel Pass when one fits.
            var low = Math.Max(Math.Max(streakLevel, boosterLevel), schedule.LevelOf(Feature.DailyRewards));
            PlayLevel = First(DifficultyTier.Normal, low, passLevel - 1);
            if (PlayLevel == 0)
            {
                PlayLevel = First(DifficultyTier.Normal, low, tiers.LevelCount);
            }

            PlainWinLevel = Last(DifficultyTier.Normal, 1, streakLevel - 1);
            PassLevel = First(DifficultyTier.Normal, passLevel, tiers.LevelCount);
            HardLevel = First(DifficultyTier.Hard, 1, tiers.LevelCount);
            VeryHardLevel = First(DifficultyTier.VeryHard, 1, tiers.LevelCount);
            MultiTierLevel = First(DifficultyTier.VeryHard, passLevel, tiers.LevelCount);
            if (MultiTierLevel == 0)
            {
                MultiTierLevel = First(DifficultyTier.Hard, passLevel, tiers.LevelCount);
            }

            if (MultiTierLevel == 0)
            {
                MultiTierLevel = PassLevel;
            }

            // Module 42: a Normal level with at least one booster unlocked and at least one still locked.
            BoostersLockedLevel = First(DifficultyTier.Normal, firstBoosterLevel, boosterLevel - 1);

            const CaptureScene menu = CaptureScene.Menu;
            const CaptureScene game = CaptureScene.Game;
            Add(Names.Map, menu, PlayLevel, "The map with nothing open");
            Add(Names.Settings, menu, PlayLevel, "Settings opened from the map");
            Add(Names.Credits, menu, PlayLevel, "Credits over Settings (Settings hidden), page 1");
            Add(Names.CreditsPage2, menu, PlayLevel, "Credits on its last page after Next: Back and the page label");
            Add(Names.Shop, menu, PlayLevel, "The Shop tab page");
            Add(Names.Leaderboard, menu, PlayLevel, "The Leaderboard tab page");
            Add(Names.LeaderboardTop, menu, PlayLevel, "The Leaderboard scrolled to the top: the gold, silver and bronze medals");
            Add(Names.Notice, menu, PlayLevel, "The notice for a level that could not be loaded, over the map");
            Add(Names.Profile, menu, PlayLevel, "The Profile dialog opened from the top bar's avatar (Module 47)");
            Add(Names.NameEdit, menu, PlayLevel, "The \"Your name\" dialog opened by Edit on the profile, the current name and its caret (Module 47)");
            Add(Names.DailyCalendar, menu, PlayLevel, "Daily rewards calendar with today's reward ready to claim");
            foreach (var card in script.MapCards)
            {
                var level = 0;
                foreach (var feature in card.Features)
                {
                    level = Math.Max(level, schedule.LevelOf(feature));
                }

                var shot = Add(MapCardPrefix + SnakeCase(card.Title), menu, level, $"\"Now unlocked\" map card: {card.Title}");
                mapCards.Add(new MapCardShot(shot, card.Title));
            }

            Add(Names.WinStreak, menu, PlayLevel, "Win Streak screen one win before the first chest");
            Add(Names.PixelPass, menu, PassLevel, "Pixel Pass screen with its first tier reached");
            Add(Names.PixelPassUnlocked, menu, PassLevel, "\"Pass unlocked\" rewards over the Pixel Pass");
            Add(Names.TutorialLevel1, game, 1, "The first forced tutorial step of level 1");
            Add(Names.Level, game, PlayLevel, "The level with no dialog open");
            Add(Names.Pause, game, PlayLevel, "Pause panel, Win Streak above 0");
            Add(Names.PauseRestartWarning, game, PlayLevel, "Loss warning of the pause panel's Restart (heart and streak rows)");
            Add(Names.PauseLeaveWarning, game, PlayLevel, "Loss warning of the pause panel's Return (heart and streak rows)");
            Add(Names.HeartRefill, menu, PlayLevel, "Heart refill with one heart missing, after leaving a level");
            Add(Names.HeartRefillCoinPack, menu, PlayLevel, "Coin-pack card over Heart refill (Refill with too few coins)");
            Add(Names.LevelHard, game, HardLevel, "The first Hard level with no dialog open (the red title plate)");
            Add(Names.LevelVeryHard, game, VeryHardLevel, "The first Very Hard level with no dialog open (the magenta title plate)");
            Add(Names.LevelBoostersLocked, game, BoostersLockedLevel, "An early level with locked boosters (greyed icons on their discs, a small Lock and \"Lv N\")");
            Add(Names.LevelBoostersEmpty, game, PlayLevel, "The level with Add Tray used up: the green \"+\" badge");
            Add(Names.BoosterPurchase, game, PlayLevel, "Booster purchase from the \"+\" of a used-up Add Tray");
            Add(Names.BoosterPurchaseCoinPack, game, PlayLevel, "Coin-pack card over Booster purchase (Buy with too few coins)");
            Add(Names.ContinueOffer, game, PlayLevel, "Continue offer after \"Out of space\", first continue free");
            Add(Names.GiveUpWarning, game, PlayLevel, "Give up warning after closing the continue offer");
            Add(Names.Defeated, game, PlayLevel, "Defeated card after giving up, once the lost heart has left");
            Add(Names.LevelTemporaryRow, game, PlayLevel, "The temporary Slot row open after a free continue of \"Out of space\" (Module 44)");
            Add(Names.ContinueOfferLocked, game, PlayLevel, "Continue offer after \"Locked\"");
            Add(Names.ContinueOfferCoinPack, game, PlayLevel, "Coin-pack card over a paid continue offer (too few coins)");
            Add(Names.LoseOverlay, game, PlayLevel,
                "The result overlay's loss panel; it only appears in level list and direct runs (campaign losses show the continue offer)");
            Add(Names.WinPlain, game, PlainWinLevel, "Win screen with no event running");
            Add(Names.WinChest, game, PlayLevel, "Win screen of a win that reaches a Win Streak chest");
            Add(Names.WinTier, game, PassLevel, "Win screen of a win that reaches a Pixel Pass tier");
            Add(Names.WinMultiTier, game, MultiTierLevel, "Win screen of one win that crosses two Pixel Pass tiers");
            Add(Names.WinHard, game, HardLevel, "Win screen of the first Hard level (tier tint)");
            Add(Names.WinVeryHard, game, VeryHardLevel, "Win screen of the first Very Hard level (tier tint)");

            // Module 50: Level Select over Settings, then a level past the current one in free play and its two cards.
            FreePlayLevel = First(DifficultyTier.Normal, PlayLevel + 1, tiers.LevelCount - 1);
            if (FreePlayLevel == 0)
            {
                FreePlayLevel = PlayLevel;
            }

            Add(Names.LevelSelect, menu, PlayLevel, "Level Select over Settings: the grid scrolled to the current level, marked yellow with the glow");
            Add(Names.LevelFreePlay, game, FreePlayLevel, "A level past the current one in free play: the \"Free play\" tag beside the title plate");
            Add(Names.FreePlayWin, game, FreePlayLevel, "The free play win card: Level complete, Next level and Level Select, no rewards");
            Add(Names.FreePlayLoss, game, FreePlayLevel + 1, "The free play loss card of the next level: Level failed, Try again and Level Select");

            for (var level = 1; level <= tiers.LevelCount; level++)
            {
                var cards = new List<IntroCardShot>();
                foreach (var card in script.FeatureCardsAt(schedule, level))
                {
                    cards.Add(new IntroCardShot(Add(IntroFeaturePrefix + SnakeCase(card.Title), game, level, $"New feature card: {card.Title}"), false));
                }

                for (var i = 0; i < BoosterIds.Count; i++)
                {
                    var id = (BoosterId)i;
                    var card = script.BoosterCardOf(id);
                    if (card != null && schedule.LevelOf(BoosterIds.FeatureOf(id)) == level)
                    {
                        cards.Add(new IntroCardShot(Add(IntroBoosterPrefix + SnakeCase(card.Title), game, level, $"New booster card: {card.Title}"), true));
                    }
                }

                if (cards.Count > 0)
                {
                    introLevels.Add(new IntroLevel(level, cards));
                }
            }

            Unreachable = new[] { new SkippedCapture(Names.ShopCoinPack, ShopCoinPackReason) };
        }

        /// <summary>The schedule the levels come from.</summary>
        public UnlockSchedule Schedule { get; }

        /// <summary>The tier table the levels come from.</summary>
        public LevelTierTable Tiers { get; }

        /// <summary>Every image, in run order.</summary>
        public IReadOnlyList<CaptureShot> Shots => shots;

        /// <summary>Captures on the owner's list that the game cannot show, with the reason.</summary>
        public IReadOnlyList<SkippedCapture> Unreachable { get; }

        /// <summary>The levels whose start opens intro cards, ascending.</summary>
        public IReadOnlyList<IntroLevel> IntroLevels => introLevels;

        /// <summary>The map cards, in data order.</summary>
        public IReadOnlyList<MapCardShot> MapCards => mapCards;

        /// <summary>The map and plain level captures: Normal, Win Streak on, every booster unlocked. 0 when none fits.</summary>
        public int PlayLevel { get; }

        /// <summary>The plain win: the last Normal level before the Win Streak. 0 when none.</summary>
        public int PlainWinLevel { get; }

        /// <summary>The Pixel Pass captures: the first Normal level with the pass on. 0 when none.</summary>
        public int PassLevel { get; }

        /// <summary>
        /// The free play captures (Module 50): the first Normal level past <see cref="PlayLevel"/> that has a level after it
        /// (its Next level plays that one), else <see cref="PlayLevel"/>.
        /// </summary>
        public int FreePlayLevel { get; }

        /// <summary>The first Hard level; 0 when none.</summary>
        public int HardLevel { get; }

        /// <summary>The first Very Hard level; 0 when none.</summary>
        public int VeryHardLevel { get; }

        /// <summary>The win that crosses two tiers: the most stars per win with the pass on.</summary>
        public int MultiTierLevel { get; }

        /// <summary>
        /// The locked boosters capture (Module 42): the first Normal level from the first booster unlock to before the
        /// last one, so some boosters are unlocked and some locked. 0 when none.
        /// </summary>
        public int BoostersLockedLevel { get; }

        /// <summary>The shot named <paramref name="name"/>; throws when there is none.</summary>
        public CaptureShot Get(string name) =>
            byName.TryGetValue(name, out var shot) ? shot : throw new KeyNotFoundException($"No capture named {name}.");

        /// <summary>"Plank and Hammer" -> "plank_and_hammer": lower case letters and digits, one "_" between words.</summary>
        public static string SnakeCase(string text)
        {
            var result = new StringBuilder();
            var isGap = false;
            foreach (var c in text ?? string.Empty)
            {
                var lower = char.ToLowerInvariant(c);
                if ((lower >= 'a' && lower <= 'z') || (lower >= '0' && lower <= '9'))
                {
                    if (isGap && result.Length > 0)
                    {
                        result.Append('_');
                    }

                    result.Append(lower);
                    isGap = false;
                }
                else
                {
                    isGap = true;
                }
            }

            return result.ToString();
        }

        /// <summary>Whether <paramref name="name"/> is lower_snake_case: a-z and 0-9 words joined by single "_".</summary>
        public static bool IsSnakeCase(string name) => !string.IsNullOrEmpty(name) && SnakeCase(name) == name;

        private CaptureShot Add(string name, CaptureScene scene, int level, string state)
        {
            var shot = new CaptureShot(name, scene, level, state);
            if (byName.ContainsKey(name))
            {
                throw new InvalidOperationException($"Capture name {name} is used twice.");
            }

            byName.Add(name, shot);
            shots.Add(shot);
            return shot;
        }

        private int First(DifficultyTier tier, int from, int to)
        {
            for (var level = Math.Max(1, from); level <= Math.Min(to, Tiers.LevelCount); level++)
            {
                if (Tiers.TierOf(level) == tier)
                {
                    return level;
                }
            }

            return 0;
        }

        private int Last(DifficultyTier tier, int from, int to)
        {
            for (var level = Math.Min(to, Tiers.LevelCount); level >= Math.Max(1, from); level--)
            {
                if (Tiers.TierOf(level) == tier)
                {
                    return level;
                }
            }

            return 0;
        }
    }
}
