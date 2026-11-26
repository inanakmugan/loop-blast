using System;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>
    /// The two event medallions of the Map tab (Module 37, D71): from each event's unlock level, the Win Streak with
    /// the current streak, and the Pixel Pass (while a season runs) with its stars and the time left. <see cref="Refresh"/>
    /// runs every frame and rebuilds a text only when its number changed, so a frame without a change formats and
    /// allocates nothing; <see cref="Revision"/> tells the view when to redraw.
    /// </summary>
    public sealed class EventMedallionPresenter
    {
        private readonly MetaSession session;
        private int shownStreak = -1;
        private int shownStars = -1;
        private long shownMinutes = -1;

        /// <summary>Creates the medallions over <paramref name="session"/> and reads them once.</summary>
        public EventMedallionPresenter(MetaSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            Refresh();
        }

        /// <summary>Whether the Win Streak medallion shows (unlocked at the current level).</summary>
        public bool IsStreakShown { get; private set; }

        /// <summary>Whether the Pixel Pass medallion shows (unlocked, and a season runs).</summary>
        public bool IsPassShown { get; private set; }

        /// <summary>The current streak as the medallion writes it.</summary>
        public string StreakText { get; private set; } = string.Empty;

        /// <summary>The season's stars as the medallion writes it.</summary>
        public string StarsText { get; private set; } = string.Empty;

        /// <summary>The season's time left ("3d 4h", "5h 12m").</summary>
        public string TimeText { get; private set; } = string.Empty;

        /// <summary>Counts every visible change (no event to unsubscribe).</summary>
        public int Revision { get; private set; }

        /// <summary>Reads the session now; true when anything shown changed.</summary>
        public bool Refresh()
        {
            var before = Revision;
            var streak = session.ActiveEventOf(EventKind.WinStreak);
            if (IsStreakShown != (streak != null))
            {
                IsStreakShown = streak != null;
                Revision++;
            }

            if (streak != null)
            {
                var points = PointsOf(streak);
                if (points != shownStreak)
                {
                    shownStreak = points;
                    StreakText = points.ToString(CultureInfo.InvariantCulture);
                    Revision++;
                }
            }

            var pass = session.ActiveEventOf(EventKind.PixelPass);
            if (IsPassShown != (pass != null))
            {
                IsPassShown = pass != null;
                Revision++;
            }

            if (pass != null)
            {
                var stars = PointsOf(pass);
                if (stars != shownStars)
                {
                    shownStars = stars;
                    StarsText = stars.ToString(CultureInfo.InvariantCulture);
                    Revision++;
                }

                var minutes = EventTexts.WholeMinutes(session.RemainingOf(pass));
                if (minutes != shownMinutes)
                {
                    shownMinutes = minutes;
                    TimeText = EventTexts.TimeLeftText(minutes);
                    Revision++;
                }
            }

            return Revision != before;
        }

        // The saved points, without building fresh progress for an untouched event (no allocation per frame).
        private int PointsOf(EventDef def) => session.State.EventOf(def.Id)?.Points ?? 0;
    }
}
