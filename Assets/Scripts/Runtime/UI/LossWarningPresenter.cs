using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>The action the single loss warning stands in front of.</summary>
    public enum LossAction
    {
        /// <summary>Declining the continue offer: the loss is accepted and the Defeated card follows.</summary>
        GiveUp,

        /// <summary>The pause panel's Restart.</summary>
        Restart,

        /// <summary>The pause panel's Return to map.</summary>
        Leave
    }

    /// <summary>
    /// One row of the loss warning: the heart, or (Module 36) an event's progress. Module 41 follow-up: drawn as the
    /// item's icon with the loss beside it in red ("-1") and a caption under them ("Hearts left: 4"), no arrow.
    /// </summary>
    public readonly struct LossLine
    {
        /// <summary>Creates a line.</summary>
        public LossLine(LossItem item, string amountText, string captionText)
        {
            Item = item;
            AmountText = amountText;
            CaptionText = captionText;
        }

        /// <summary>What would be lost.</summary>
        public LossItem Item { get; }

        /// <summary>The loss in the display font: "-1" for the heart, "-7" for a streak of 7.</summary>
        public string AmountText { get; }

        /// <summary>The line under it: "Hearts left: 4", "Win Streak goes back to 0".</summary>
        public string CaptionText { get; }
    }

    /// <summary>
    /// The single loss warning (Module 33, D24, D67): everything an action that
    /// costs a heart would lose, as a list (the heart now; event progress lines
    /// from Module 36), with the action's button and "Keep playing". Skipped, and
    /// the action runs at once, when the list is empty: unlimited hearts, or levels
    /// 1 to MetaConfig.FreeRestartLevels, where restart, leaving and a declined
    /// continue cost nothing (D65). An event row shows only while there is progress
    /// to lose (a streak of 0 has none). Module 41 follow-up: "Keep playing" in front of
    /// the pause panel closes the panel too and the level plays on; in front of the
    /// continue offer it goes back to the offer (<see cref="KeepPlayingClosesBelow"/>).
    /// </summary>
    public sealed class LossWarningPresenter
    {
        /// <summary>Title in front of Give up.</summary>
        public const string GiveUpTitle = "Give up?";

        /// <summary>Title in front of Restart.</summary>
        public const string RestartTitle = "Restart?";

        /// <summary>Title in front of Return to map.</summary>
        public const string LeaveTitle = "Leave the level?";

        /// <summary>The action button in front of Give up.</summary>
        public const string GiveUpLabel = "Give up";

        /// <summary>The action button in front of Restart.</summary>
        public const string RestartLabel = "Restart";

        /// <summary>The action button in front of Return to map.</summary>
        public const string LeaveLabel = "Leave";

        /// <summary>The button back to the game.</summary>
        public const string KeepPlayingLabel = "Keep playing";

        /// <summary>A row's loss; {0} is how much is lost.</summary>
        public const string LossAmountFormat = "-{0}";

        /// <summary>The heart row's caption; {0} hearts after the loss.</summary>
        public const string HeartsLeftFormat = "Hearts left: {0}";

        /// <summary>An event row's caption (D71: "Win Streak goes back to 0"); {0} the event's name, {1} its points after.</summary>
        public const string EventCaptionFormat = "{0} goes back to {1}";

        private readonly LossLine[] lines;

        /// <summary>Builds the warning for <paramref name="action"/> on <paramref name="level"/> from the session now.</summary>
        public LossWarningPresenter(MetaSession session, int level, LossAction action)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            Level = level;
            Action = action;
            var list = new List<LossLine>();
            if (!session.IsRestartFree(level))
            {
                foreach (var item in session.PendingLossWarning().Items)
                {
                    list.Add(LineOf(item));
                }
            }

            lines = list.ToArray();
        }

        /// <summary>The level the action leaves.</summary>
        public int Level { get; }

        /// <summary>The action behind the warning.</summary>
        public LossAction Action { get; }

        /// <summary>What would be lost, heart first.</summary>
        public IReadOnlyList<LossLine> Lines => lines;

        /// <summary>Nothing would be lost: the warning is not shown and the action runs at once.</summary>
        public bool IsSkipped => lines.Length == 0;

        /// <summary>Title.</summary>
        public string Title => Action == LossAction.GiveUp ? GiveUpTitle : Action == LossAction.Restart ? RestartTitle : LeaveTitle;

        /// <summary>The action button's label.</summary>
        public string ActionLabel => Action == LossAction.GiveUp ? GiveUpLabel : Action == LossAction.Restart ? RestartLabel : LeaveLabel;

        /// <summary>
        /// Whether "Keep playing" closes the dialog under the warning too (Module 41 follow-up): the pause panel, so the
        /// level plays on as the label says; never the continue offer, since a lost level cannot play on until it is taken.
        /// </summary>
        public static bool KeepPlayingClosesBelow(ScreenId below) => below == ScreenId.Pause;

        /// <summary>The row of <paramref name="item"/>.</summary>
        public static LossLine LineOf(LossItem item)
        {
            var amount = string.Format(CultureInfo.InvariantCulture, LossAmountFormat, item.Before - item.After);
            var caption = item.IsHeart
                ? string.Format(CultureInfo.InvariantCulture, HeartsLeftFormat, item.After)
                : string.Format(CultureInfo.InvariantCulture, EventCaptionFormat, EventTexts.NameOf(item.EventKind), item.After);
            return new LossLine(item, amount, caption);
        }
    }
}
