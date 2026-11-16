using System;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>
    /// The forced tutorial steps of one campaign level (Module 35, D65, D69): which
    /// step shows, whether it holds the simulation, which tap it lets through, and
    /// when it ends. Steps come from the tutorial data, the level from the unlock
    /// schedule, progress from MetaSession (saved after each step).
    /// A Tap step holds the simulation and accepts only a tap on its target; a
    /// Ticks or Event step lets the simulation run and accepts no gameplay tap. A
    /// chain is a step that starts at level start or on an event plus the
    /// AfterPrevious steps behind it; <see cref="Begin"/> (level start, every
    /// restart and retry) resumes at the start of the chain holding the first
    /// unfinished step. A win marks every step done; a done tutorial never shows
    /// again. Engine-free: Runtime maps taps and simulation events onto
    /// <see cref="StepTargetKind"/> and <see cref="TutorialEvent"/>.
    /// </summary>
    public sealed class TutorialPresenter
    {
        private readonly MetaSession session;
        private readonly LevelTutorial tutorial;
        private int index;
        private bool isShowing;
        private int stepStartTick;

        private TutorialPresenter(MetaSession session, LevelTutorial tutorial, int level)
        {
            this.session = session;
            this.tutorial = tutorial;
            Level = level;
            index = tutorial == null ? 0 : tutorial.Steps.Count;
        }

        /// <summary>
        /// The tutorial of campaign level <paramref name="level"/> in <paramref name="script"/>, or one that shows
        /// nothing when the level has none. Call <see cref="Begin"/> once the level's tick 0 is built.
        /// </summary>
        public static TutorialPresenter ForLevel(TutorialScript script, MetaSession session, int level)
        {
            if (script == null)
            {
                throw new ArgumentNullException(nameof(script));
            }

            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            return new TutorialPresenter(session, script.TutorialAt(session.Schedule, level), level);
        }

        /// <summary>A presenter that never shows anything (level list and direct runs, D69 campaign only).</summary>
        public static TutorialPresenter None() => new TutorialPresenter(null, null, 0);

        /// <summary>The campaign level.</summary>
        public int Level { get; }

        /// <summary>Whether the level has a tutorial at all.</summary>
        public bool HasTutorial => tutorial != null;

        /// <summary>Whether every step is done (saved), or the level has no tutorial.</summary>
        public bool IsComplete =>
            tutorial == null || session.Tutorials.IsLevelCovered(Level) || session.Tutorials.StepsDone(Level) >= tutorial.Steps.Count;

        /// <summary>Whether a step shows now.</summary>
        public bool IsShowing => isShowing;

        /// <summary>The step showing now, or null.</summary>
        public TutorialStep Current => isShowing ? tutorial.Steps[index] : null;

        /// <summary>The index of the step showing or awaited (an OnEvent step not yet begun); the step count once finished.</summary>
        public int StepIndex => index;

        /// <summary>Whether the simulation must wait: a Tap step shows.</summary>
        public bool IsHoldingSim => isShowing && tutorial.Steps[index].End == StepEnd.Tap;

        /// <summary>Whether gameplay taps are filtered: any step shows.</summary>
        public bool IsGating => isShowing;

        /// <summary>Counts every change of the shown step, so a view redraws only when it moved.</summary>
        public int Revision { get; private set; }

        /// <summary>
        /// The level (re)started at <paramref name="tick"/>: nothing shows until the first unfinished chain begins; a
        /// LevelStart chain begins now, an OnEvent chain waits for its event.
        /// </summary>
        public void Begin(int tick)
        {
            Hide();
            if (IsComplete)
            {
                index = tutorial == null ? 0 : tutorial.Steps.Count;
                return;
            }

            index = tutorial.ChainStartOf(session.Tutorials.StepsDone(Level));
            if (tutorial.Steps[index].Start == StepStart.LevelStart)
            {
                Show(tick);
            }
        }

        /// <summary>
        /// Whether a gameplay tap on <paramref name="kind"/> <paramref name="targetIndex"/> may reach the game: always
        /// while no step shows; during a Tap step only on its target; never during a Ticks or Event step.
        /// </summary>
        public bool Accepts(StepTargetKind kind, int targetIndex)
        {
            if (!isShowing)
            {
                return true;
            }

            var step = tutorial.Steps[index];
            return step.End == StepEnd.Tap && step.Target.Kind == kind && step.Target.Index == targetIndex;
        }

        /// <summary>
        /// The accepted tap was sent to the game at <paramref name="tick"/>: a Tap step on that target ends (and is
        /// saved). True when it ended a step.
        /// </summary>
        public bool NotifyTapSent(StepTargetKind kind, int targetIndex, int tick)
        {
            if (!isShowing || tutorial.Steps[index].End != StepEnd.Tap || !Accepts(kind, targetIndex))
            {
                return false;
            }

            Finish(tick);
            return true;
        }

        /// <summary><paramref name="tutorialEvent"/> happened at <paramref name="tick"/>: it may end an Event step or begin an OnEvent one.</summary>
        public void NotifyEvent(TutorialEvent tutorialEvent, int tick)
        {
            if (tutorial == null || index >= tutorial.Steps.Count)
            {
                return;
            }

            var step = tutorial.Steps[index];
            if (isShowing)
            {
                if (step.End == StepEnd.Event && step.EndEvent == tutorialEvent)
                {
                    Finish(tick);
                }

                return;
            }

            if (step.Start == StepStart.OnEvent && step.StartEvent == tutorialEvent && !IsComplete)
            {
                Show(tick);
            }
        }

        /// <summary>The simulation is at <paramref name="tick"/>: a Ticks step (or an Event step's bound) may end.</summary>
        public void NotifyTick(int tick)
        {
            if (!isShowing)
            {
                return;
            }

            var step = tutorial.Steps[index];
            if (step.End != StepEnd.Tap && tick - stepStartTick >= step.Ticks)
            {
                Finish(tick);
            }
        }

        /// <summary>The level was won: every step counts as done (D69, Module 35: a step whose event never came too).</summary>
        public void NotifyWon()
        {
            if (tutorial == null)
            {
                return;
            }

            Hide();
            index = tutorial.Steps.Count;
            session.MarkTutorialStepsDone(Level, tutorial.Steps.Count);
        }

        private void Finish(int tick)
        {
            session.MarkTutorialStepsDone(Level, index + 1);
            Hide();
            index++;
            if (index < tutorial.Steps.Count && tutorial.Steps[index].Start == StepStart.AfterPrevious)
            {
                Show(tick);
            }
        }

        private void Show(int tick)
        {
            isShowing = true;
            stepStartTick = tick;
            Revision++;
        }

        private void Hide()
        {
            if (!isShowing)
            {
                return;
            }

            isShowing = false;
            Revision++;
        }
    }
}
