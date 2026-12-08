using System;
using System.Globalization;

namespace LoopBlast.UI
{
    /// <summary>
    /// The free play result card (Module 50): what a free play level shows when it is won or lost instead of the win
    /// screen or the continue offer, the loss warning and the Defeated card. "Level N", "Level complete" or "Level
    /// failed", a note that nothing was paid or lost, and two buttons: Next level (not on the last campaign level) or
    /// Try again, and Level Select. It reads nothing from the session and writes nothing: free play never changes
    /// campaign or economy state (<see cref="LevelModeRules"/>).
    /// </summary>
    public sealed class FreePlayResultPresenter
    {
        /// <summary>The title; {0} is the level.</summary>
        public const string TitleFormat = "Level {0}";

        /// <summary>The win's subtitle.</summary>
        public const string CompleteText = "Level complete";

        /// <summary>The loss's subtitle.</summary>
        public const string FailedText = "Level failed";

        /// <summary>The win's note.</summary>
        public const string WinNoteText = "Free play: no rewards";

        /// <summary>The loss's note.</summary>
        public const string LossNoteText = "Free play: nothing was lost";

        /// <summary>The win's main button.</summary>
        public const string NextLabel = "Next level";

        /// <summary>The loss's main button.</summary>
        public const string RetryLabel = "Try again";

        /// <summary>The second button of both cards.</summary>
        public const string LevelSelectLabel = PausePresenter.LevelSelectLabel;

        private FreePlayResultPresenter(int level, bool isWon, bool hasNext)
        {
            Level = level;
            IsWon = isWon;
            HasMain = !isWon || hasNext;
        }

        /// <summary>
        /// The win card of campaign level <paramref name="level"/> of <paramref name="levelCount"/>: Next level shows below
        /// the last level only. Throws outside 1..levelCount.
        /// </summary>
        public static FreePlayResultPresenter Won(int level, int levelCount)
        {
            Require(level, levelCount);
            return new FreePlayResultPresenter(level, true, level < levelCount);
        }

        /// <summary>The loss card of campaign level <paramref name="level"/> of <paramref name="levelCount"/>; throws outside 1..levelCount.</summary>
        public static FreePlayResultPresenter Lost(int level, int levelCount)
        {
            Require(level, levelCount);
            return new FreePlayResultPresenter(level, false, false);
        }

        /// <summary>The level played.</summary>
        public int Level { get; }

        /// <summary>Won (else lost).</summary>
        public bool IsWon { get; }

        /// <summary>
        /// Whether the main button shows: Try again always, Next level below the last level. Without it Level Select
        /// stands alone, centred.
        /// </summary>
        public bool HasMain { get; }

        /// <summary>The level the main button of a win plays next (<see cref="Level"/> + 1).</summary>
        public int NextLevel => Level + 1;

        /// <summary>"Level N".</summary>
        public string TitleText => string.Format(CultureInfo.InvariantCulture, TitleFormat, Level);

        /// <summary>"Level complete" or "Level failed".</summary>
        public string SubtitleText => IsWon ? CompleteText : FailedText;

        /// <summary>The note under the subtitle.</summary>
        public string NoteText => IsWon ? WinNoteText : LossNoteText;

        /// <summary>"Next level" or "Try again".</summary>
        public string MainLabel => IsWon ? NextLabel : RetryLabel;

        private static void Require(int level, int levelCount)
        {
            if (levelCount < 1 || level < 1 || level > levelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"A campaign level is 1..{levelCount}.");
            }
        }
    }
}
