using System;
using System.Globalization;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>
    /// The Defeated card (Module 33, D67): "Level N", "Defeated", the heart
    /// leaving the counter (the infinity sign while unlimited, nothing on the free
    /// levels 1 to MetaConfig.FreeRestartLevels), Retry and Map. Built just before
    /// the loss is accepted, so it knows the hearts before and after; the loss
    /// itself is recorded once by <see cref="LevelLoopPresenter.AcceptLoss"/>. Retry
    /// and Map are the level loop's (<see cref="LevelLoopPresenter.ChooseAfterLoss"/>):
    /// Retry goes through the heart check and opens Heart refill when no heart is left.
    /// </summary>
    public sealed class DefeatedCardPresenter
    {
        /// <summary>The title; {0} is the level.</summary>
        public const string TitleFormat = "Level {0}";

        /// <summary>Under the title.</summary>
        public const string SubtitleText = "Defeated";

        /// <summary>Retry.</summary>
        public const string RetryLabel = "Retry";

        /// <summary>Map.</summary>
        public const string MapLabel = "Map";

        /// <summary>Next to the heart when one is lost.</summary>
        public const string HeartLostText = "-1";

        /// <summary>Creates the card for a loss of <paramref name="level"/> about to be accepted.</summary>
        public DefeatedCardPresenter(MetaSession session, int level)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            Level = level;
            IsUnlimited = session.IsUnlimitedHearts;
            HeartsBefore = session.HeartCount;
            IsHeartLost = !IsUnlimited && !session.IsRestartFree(level) && HeartsBefore > 0;
            HeartsAfter = IsHeartLost ? HeartsBefore - 1 : HeartsBefore;
        }

        /// <summary>The level lost.</summary>
        public int Level { get; }

        /// <summary>"Level N".</summary>
        public string TitleText => string.Format(CultureInfo.InvariantCulture, TitleFormat, Level);

        /// <summary>Unlimited hearts run: the heart shows infinity and none leaves.</summary>
        public bool IsUnlimited { get; }

        /// <summary>Whether a heart leaves the counter (not while unlimited, not on the free levels).</summary>
        public bool IsHeartLost { get; }

        /// <summary>Hearts before the loss.</summary>
        public int HeartsBefore { get; }

        /// <summary>Hearts after the loss.</summary>
        public int HeartsAfter { get; }

        /// <summary>The number on the heart before the heart leaves.</summary>
        public string BeforeText => IsUnlimited ? TopBarPresenter.UnlimitedSign : HeartsBefore.ToString(CultureInfo.InvariantCulture);

        /// <summary>The number on the heart once it has left.</summary>
        public string AfterText => IsUnlimited ? TopBarPresenter.UnlimitedSign : HeartsAfter.ToString(CultureInfo.InvariantCulture);

        /// <summary>"-1" when a heart is lost, else empty.</summary>
        public string LostText => IsHeartLost ? HeartLostText : string.Empty;
    }
}
