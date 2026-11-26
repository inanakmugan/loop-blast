namespace LoopBlast.Meta
{
    /// <summary>
    /// What one recorded win did to one event (Module 37): points before and after and the points added. The win
    /// screen's event cards read it. When the win paid the Win Streak's top checkpoint, <see cref="PointsAfter"/> is
    /// the points the win reached (the top checkpoint) while the saved streak has already started again at 0 (D71).
    /// </summary>
    public readonly struct EventWinResult
    {
        /// <summary>Creates a result.</summary>
        public EventWinResult(EventDef def, int pointsBefore, int pointsAfter, int pointsAdded)
        {
            Def = def;
            PointsBefore = pointsBefore;
            PointsAfter = pointsAfter;
            PointsAdded = pointsAdded;
        }

        /// <summary>The event.</summary>
        public EventDef Def { get; }

        /// <summary>The event's kind.</summary>
        public EventKind Kind => Def.Kind;

        /// <summary>Points before the win.</summary>
        public int PointsBefore { get; }

        /// <summary>Points the win reached.</summary>
        public int PointsAfter { get; }

        /// <summary>Points the win added (stars by tier, 1 for the streak).</summary>
        public int PointsAdded { get; }
    }
}
