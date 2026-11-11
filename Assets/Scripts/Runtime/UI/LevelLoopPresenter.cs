using System;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>What a Play request led to.</summary>
    public enum PlayOutcome
    {
        /// <summary>The attempt started (a heart is spent only on a loss): load the level.</summary>
        Started,

        /// <summary>No heart: open Heart refill from Play.</summary>
        NeedsHearts,

        /// <summary>The level is not reachable yet: nothing happens.</summary>
        Locked
    }

    /// <summary>The two buttons of the loss result.</summary>
    public enum LossChoice
    {
        /// <summary>Play the level again, through the heart check.</summary>
        Retry,

        /// <summary>Back to the map.</summary>
        Map
    }

    /// <summary>What the level view does after a loss choice or a restart.</summary>
    public enum AfterLevel
    {
        /// <summary>Restart the level in place (a new attempt has started, or the restart was free).</summary>
        RestartInPlace,

        /// <summary>Leave the level for the map.</summary>
        ShowMap,

        /// <summary>Leave the level for the map with Heart refill open from Play.</summary>
        ShowHeartRefill
    }

    /// <summary>
    /// The level loop (Module 31): Play with the heart check, the win and loss
    /// records, Retry and the restart rule. Each attempt records exactly one
    /// result: the win at the Won event (<see cref="RecordWin"/>), the loss at
    /// the result's button (<see cref="ChooseAfterLoss"/>), so Module 32 can put
    /// x2 and the continue offer before them. Development runs (the level picker,
    /// Auto) never come here.
    /// </summary>
    public sealed class LevelLoopPresenter
    {
        private readonly MetaSession session;
        private bool isResultRecorded;

        /// <summary>Creates the presenter over <paramref name="session"/>.</summary>
        public LevelLoopPresenter(MetaSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>The level of the running attempt, or 0 when none.</summary>
        public int ActiveLevel { get; private set; }

        /// <summary>Whether the running attempt's result has been recorded.</summary>
        public bool IsResultRecorded => isResultRecorded;

        /// <summary>
        /// Starts <paramref name="level"/> through MetaSession.TryStartLevel. Without a heart the
        /// level stays <see cref="ActiveLevel"/> for Heart refill, which starts it after a refill.
        /// </summary>
        public PlayOutcome Play(int level)
        {
            if (!session.State.Progression.CanPlay(level))
            {
                return PlayOutcome.Locked;
            }

            ActiveLevel = level;
            if (!session.TryStartLevel(level))
            {
                isResultRecorded = true;
                return PlayOutcome.NeedsHearts;
            }

            isResultRecorded = false;
            return PlayOutcome.Started;
        }

        /// <summary>
        /// The Won event of the running attempt: records the win once (no x2 yet). False, recording
        /// nothing, when no attempt runs or its result is already recorded.
        /// </summary>
        public bool RecordWin(int ticks)
        {
            if (ActiveLevel == 0 || isResultRecorded)
            {
                return false;
            }

            isResultRecorded = true;
            session.RecordWin(ActiveLevel, ticks, false);
            return true;
        }

        /// <summary>The win result's Continue: the attempt is over and the map shows.</summary>
        public AfterLevel ContinueAfterWin()
        {
            ActiveLevel = 0;
            return AfterLevel.ShowMap;
        }

        /// <summary>
        /// The loss is accepted (Module 33: Give up on the loss warning, or a declined continue whose warning was
        /// skipped): recorded once with its heart, except on levels 1 to MetaConfig.FreeRestartLevels, where the
        /// pending attempt is cancelled without a loss or a heart, like Return to map there. False, changing nothing,
        /// when no attempt runs or its result is already recorded.
        /// </summary>
        public bool AcceptLoss()
        {
            if (ActiveLevel == 0 || isResultRecorded)
            {
                return false;
            }

            isResultRecorded = true;
            if (session.IsRestartFree(ActiveLevel))
            {
                session.CancelPendingAttempt(ActiveLevel);
            }
            else
            {
                session.RecordLoss(ActiveLevel);
            }

            return true;
        }

        /// <summary>
        /// A button of the loss result: records the loss once (<see cref="AcceptLoss"/>), then goes to the map, or retries through
        /// <see cref="Play"/> (restart in place, or Heart refill when no heart is left).
        /// </summary>
        public AfterLevel ChooseAfterLoss(LossChoice choice)
        {
            if (ActiveLevel == 0)
            {
                return AfterLevel.ShowMap;
            }

            AcceptLoss();
            if (choice == LossChoice.Map)
            {
                ActiveLevel = 0;
                return AfterLevel.ShowMap;
            }

            return Retry();
        }

        /// <summary>
        /// The pause panel's Restart (Module 32): free on levels 1 to
        /// MetaConfig.FreeRestartLevels, a lost attempt elsewhere, after which the level starts again
        /// through the heart check.
        /// </summary>
        public AfterLevel Restart()
        {
            if (ActiveLevel == 0)
            {
                return AfterLevel.ShowMap;
            }

            var level = ActiveLevel;
            if (session.IsRestartFree(level))
            {
                session.RecordRestart(level);
                return AfterLevel.RestartInPlace;
            }

            if (!isResultRecorded)
            {
                isResultRecorded = true;
                session.RecordRestart(level);
            }

            return Retry();
        }

        /// <summary>
        /// The pause panel's Return to map (Module 32): free on levels 1 to MetaConfig.FreeRestartLevels, where the
        /// pending attempt is cleared without a heart; elsewhere the loss is recorded once. Then the map shows.
        /// </summary>
        public AfterLevel LeaveToMap()
        {
            if (ActiveLevel == 0)
            {
                return AfterLevel.ShowMap;
            }

            var level = ActiveLevel;
            if (!isResultRecorded)
            {
                isResultRecorded = true;
                if (session.IsRestartFree(level))
                {
                    session.CancelPendingAttempt(level);
                }
                else
                {
                    session.RecordLoss(level);
                }
            }

            ActiveLevel = 0;
            return AfterLevel.ShowMap;
        }

        /// <summary>
        /// The level's file could not be loaded (Module 32): the pending attempt is cancelled without a loss or a
        /// heart, and nothing more is recorded for it. False when no attempt runs.
        /// </summary>
        public bool CancelAttempt()
        {
            if (ActiveLevel == 0)
            {
                return false;
            }

            if (!isResultRecorded)
            {
                isResultRecorded = true;
                session.CancelPendingAttempt(ActiveLevel);
            }

            ActiveLevel = 0;
            return true;
        }

        /// <summary>Leaves the level without a result (development Map).</summary>
        public void Abandon() => ActiveLevel = 0;

        private AfterLevel Retry() => Play(ActiveLevel) == PlayOutcome.Started ? AfterLevel.RestartInPlace : AfterLevel.ShowHeartRefill;
    }
}
