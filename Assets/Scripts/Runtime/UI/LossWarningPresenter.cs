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

    /// <summary>One line of the loss warning: the heart, or (Module 36) an event's progress.</summary>
    public readonly struct LossLine
    {
        /// <summary>Creates a line.</summary>
        public LossLine(LossItem item, string text)
        {
            Item = item;
            Text = text;
        }

        /// <summary>What would be lost.</summary>
        public LossItem Item { get; }

        /// <summary>The line as shown.</summary>
        public string Text { get; }
    }

    /// <summary>
    /// The single loss warning (Module 33, D24, D67): everything an action that
    /// costs a heart would lose, as a list (the heart now; event progress lines
    /// from Module 36), with the action's button and "Keep playing", which goes back
    /// to the dialog the warning came from. Skipped, and the action runs at once,
    /// when the list is empty: unlimited hearts, or levels 1 to
    /// MetaConfig.FreeRestartLevels, where restart, leaving and a declined continue
    /// cost nothing (D65).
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

        /// <summary>The button back to where the warning came from.</summary>
        public const string KeepPlayingLabel = "Keep playing";

        /// <summary>The heart line; {0} hearts now, {1} after.</summary>
        public const string HeartLineFormat = "You lose 1 heart: {0} -> {1}";

        /// <summary>An event line (Module 37, D71: "Win Streak 7 -> 0"); {0} the event's name, {1} now, {2} after.</summary>
        public const string EventLineFormat = "{0} {1} -> {2}";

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
                    list.Add(new LossLine(item, TextOf(item)));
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

        private static string TextOf(LossItem item) =>
            item.IsHeart
                ? string.Format(CultureInfo.InvariantCulture, HeartLineFormat, item.Before, item.After)
                : string.Format(CultureInfo.InvariantCulture, EventLineFormat, EventTexts.NameOf(item.EventKind), item.Before, item.After);
    }
}
