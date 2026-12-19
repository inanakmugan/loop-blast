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
    /// Module 38 follow-up: the script's once-only Slots-full step shows the first
    /// time the Slots-full warning comes on in any campaign level, until it was
    /// seen (saved when it ends). It never interrupts a step of the level that
    /// shows: then it is skipped for the rest of that level attempt and stays
    /// unseen for the next one. While it shows, the level's own steps wait.
    /// D87: a tap anywhere but a Tap step's target closes the shown step
    /// (<see cref="Close"/>) and saves it as done. A closed Tap step skips the rest
    /// of its chain; a closed Ticks or Event step disappears at once, but the next
    /// step of its chain still waits for the closed step's own end.
    /// </summary>
    public sealed class TutorialPresenter
    {
        private readonly MetaSession session;
        private readonly LevelTutorial tutorial;
        private readonly TutorialStep slotsFullStep;
        private readonly int slotsFullLevel;
        private int index;
        private bool isShowing;

        // D87: the Ticks or Event step at index was closed by a tap; its own end is still awaited to begin the next step.
        private bool isAwaitingClosedEnd;
        private int stepStartTick;
        private bool isSlotsFullShowing;
        private bool isSlotsFullSkipped;

        private TutorialPresenter(MetaSession session, LevelTutorial tutorial, int level, TutorialStep slotsFullStep, int slotsFullLevel)
        {
            this.session = session;
            this.tutorial = tutorial;
            this.slotsFullStep = slotsFullStep;
            this.slotsFullLevel = slotsFullLevel;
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

            // The Slots-full lesson belongs to the Slots tutorial's level: a level jump past it counts it as taught.
            return new TutorialPresenter(session, script.TutorialAt(session.Schedule, level), level, script.SlotsFullStep,
                session.Schedule.LevelOf(Feature.TutorialSlotsFull));
        }

        /// <summary>A presenter that never shows anything (level list and direct runs, D69 campaign only).</summary>
        public static TutorialPresenter None() => new TutorialPresenter(null, null, 0, null, 0);

        /// <summary>The campaign level.</summary>
        public int Level { get; }

        /// <summary>Whether the level has a tutorial at all.</summary>
        public bool HasTutorial => tutorial != null;

        /// <summary>Whether every step is done (saved), or the level has no tutorial.</summary>
        public bool IsComplete =>
            tutorial == null || session.Tutorials.IsLevelCovered(Level) || session.Tutorials.StepsDone(Level) >= tutorial.Steps.Count;

        /// <summary>Whether a step shows now: one of the level's or the once-only Slots-full step.</summary>
        public bool IsShowing => isShowing || isSlotsFullShowing;

        /// <summary>Whether the once-only Slots-full step shows now.</summary>
        public bool IsSlotsFullStepShowing => isSlotsFullShowing;

        /// <summary>Whether the once-only Slots-full step can still show: the script has one and it was not seen.</summary>
        public bool IsSlotsFullStepPending =>
            slotsFullStep != null && session != null && !session.Tutorials.IsSlotsFullStepSeen(slotsFullLevel);

        /// <summary>The step showing now, or null.</summary>
        public TutorialStep Current => isSlotsFullShowing ? slotsFullStep : isShowing ? tutorial.Steps[index] : null;

        /// <summary>
        /// The index of the level's step showing, awaited (an OnEvent step not yet begun) or closed but not yet at its own
        /// end; the step count once finished. The once-only Slots-full step has no index here.
        /// </summary>
        public int StepIndex => index;

        /// <summary>Whether the simulation must wait: a Tap step shows.</summary>
        public bool IsHoldingSim => IsShowing && Current.End == StepEnd.Tap;

        /// <summary>Whether gameplay taps are filtered: any step shows.</summary>
        public bool IsGating => IsShowing;

        /// <summary>Counts every change of the shown step, so a view redraws only when it moved.</summary>
        public int Revision { get; private set; }

        /// <summary>
        /// The level (re)started at <paramref name="tick"/>: nothing shows until the first unfinished chain begins; a
        /// LevelStart chain begins now, an OnEvent chain waits for its event.
        /// </summary>
        public void Begin(int tick)
        {
            Hide();
            HideSlotsFull();
            isAwaitingClosedEnd = false;
            isSlotsFullSkipped = false;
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
            if (!IsShowing)
            {
                return true;
            }

            var step = Current;
            return step.End == StepEnd.Tap && step.Target.Kind == kind && step.Target.Index == targetIndex;
        }

        /// <summary>
        /// The accepted tap was sent to the game at <paramref name="tick"/>: a Tap step on that target ends (and is
        /// saved). True when it ended a step.
        /// </summary>
        public bool NotifyTapSent(StepTargetKind kind, int targetIndex, int tick)
        {
            if (!IsShowing || Current.End != StepEnd.Tap || !Accepts(kind, targetIndex))
            {
                return false;
            }

            if (isSlotsFullShowing)
            {
                FinishSlotsFull();
            }
            else
            {
                Finish(tick);
            }

            return true;
        }

        /// <summary>
        /// The player tapped the shown step away (D87); that tap must not reach the game. The step is saved as done. A Tap
        /// step ends the rest of its chain with it, since the later steps assume the action that was not taken. A Ticks or
        /// Event step hides at once, and the AfterPrevious step behind it begins only when the closed step's own end
        /// comes. True when a step was closed; false, changing nothing, when none shows.
        /// </summary>
        public bool Close()
        {
            if (isSlotsFullShowing)
            {
                FinishSlotsFull();
                return true;
            }

            if (!isShowing)
            {
                return false;
            }

            var isTapStep = tutorial.Steps[index].End == StepEnd.Tap;
            Hide();
            if (!isTapStep && IsFollowedInChain(index))
            {
                isAwaitingClosedEnd = true;
                session.MarkTutorialStepsDone(Level, index + 1);
                return true;
            }

            while (IsFollowedInChain(index))
            {
                index++;
            }

            index++;
            session.MarkTutorialStepsDone(Level, index);
            return true;
        }

        /// <summary>
        /// <paramref name="tutorialEvent"/> happened at <paramref name="tick"/>: it may end an Event step or begin an
        /// OnEvent one. While the once-only Slots-full step shows, the level's steps ignore events (an OnEvent step of
        /// the level begins on a later one). The Slots-full step begins on its event only while no step of the level
        /// shows or, closed, still waits for its own end; otherwise it is skipped for the rest of this attempt.
        /// </summary>
        public void NotifyEvent(TutorialEvent tutorialEvent, int tick)
        {
            if (isSlotsFullShowing)
            {
                if (slotsFullStep.End == StepEnd.Event && slotsFullStep.EndEvent == tutorialEvent)
                {
                    FinishSlotsFull();
                }

                return;
            }

            NotifyLevelEvent(tutorialEvent, tick);
            if (isSlotsFullSkipped || !IsSlotsFullStepPending || slotsFullStep.StartEvent != tutorialEvent)
            {
                return;
            }

            if (IsStepRunning)
            {
                isSlotsFullSkipped = true;
                return;
            }

            isSlotsFullShowing = true;
            stepStartTick = tick;
            Revision++;
        }

        /// <summary>The simulation is at <paramref name="tick"/>: a Ticks step (or an Event step's bound) may end, closed or not.</summary>
        public void NotifyTick(int tick)
        {
            if (isSlotsFullShowing)
            {
                if (slotsFullStep.End != StepEnd.Tap && tick - stepStartTick >= slotsFullStep.Ticks)
                {
                    FinishSlotsFull();
                }

                return;
            }

            if (!IsStepRunning)
            {
                return;
            }

            var step = tutorial.Steps[index];
            if (step.End != StepEnd.Tap && tick - stepStartTick >= step.Ticks)
            {
                Finish(tick);
            }
        }

        /// <summary>
        /// The level was won: every step of the level counts as done (D69, Module 35: a step whose event never came
        /// too). The once-only Slots-full step stays as it was: only its end or a closing tap marks it seen.
        /// </summary>
        public void NotifyWon()
        {
            HideSlotsFull();
            isAwaitingClosedEnd = false;
            if (tutorial == null)
            {
                return;
            }

            Hide();
            index = tutorial.Steps.Count;
            session.MarkTutorialStepsDone(Level, tutorial.Steps.Count);
        }

        // Whether a step of the level shows, or was closed and its own end has not come yet.
        private bool IsStepRunning => isShowing || isAwaitingClosedEnd;

        private bool IsFollowedInChain(int step) =>
            step + 1 < tutorial.Steps.Count && tutorial.Steps[step + 1].Start == StepStart.AfterPrevious;

        private void NotifyLevelEvent(TutorialEvent tutorialEvent, int tick)
        {
            if (tutorial == null || index >= tutorial.Steps.Count)
            {
                return;
            }

            var step = tutorial.Steps[index];
            if (IsStepRunning)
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

        private void FinishSlotsFull()
        {
            session.MarkSlotsFullStepSeen();
            HideSlotsFull();
        }

        private void HideSlotsFull()
        {
            if (!isSlotsFullShowing)
            {
                return;
            }

            isSlotsFullShowing = false;
            Revision++;
        }

        private void Finish(int tick)
        {
            session.MarkTutorialStepsDone(Level, index + 1);
            Hide();
            isAwaitingClosedEnd = false;
            var isFollowed = IsFollowedInChain(index);
            index++;
            if (isFollowed)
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
