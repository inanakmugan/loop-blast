using LoopBlast.Meta;
using LoopBlast.Simulation;
using LoopBlast.UI;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The simulation's event sink while a campaign level runs (Module 35): every
    /// event goes to the view first, exactly as before, and the few a tutorial step
    /// can wait for are handed on to the <see cref="TutorialPresenter"/> as
    /// <see cref="TutorialEvent"/> values. Built once per level start; allocates
    /// nothing per event. The presenter only reads events, so the outcome is unchanged.
    /// </summary>
    public sealed class TutorialEventTee : ISimEventSink
    {
        private readonly ISimEventSink view;

        /// <summary>Forwards to <paramref name="view"/>; the tutorial is set per run with <see cref="Tutorial"/>.</summary>
        public TutorialEventTee(ISimEventSink view)
        {
            this.view = view ?? throw new System.ArgumentNullException(nameof(view));
        }

        /// <summary>The tutorial that hears the events, or null.</summary>
        public TutorialPresenter Tutorial { get; set; }

        /// <inheritdoc />
        public void Handle(SimEvent simEvent)
        {
            view.Handle(simEvent);
            if (Tutorial != null && TryMap(simEvent, out var tutorialEvent))
            {
                Tutorial.NotifyEvent(tutorialEvent, simEvent.Tick);
            }
        }

        /// <summary>The tutorial event of <paramref name="simEvent"/>; false for every event no step waits for.</summary>
        public static bool TryMap(SimEvent simEvent, out TutorialEvent tutorialEvent)
        {
            switch (simEvent)
            {
                case ShooterLaunched _:
                    tutorialEvent = TutorialEvent.ShooterLaunched;
                    return true;
                case ShooterParked _:
                    tutorialEvent = TutorialEvent.ShooterParked;
                    return true;
                case ShooterVanished _:
                    tutorialEvent = TutorialEvent.ShooterVanished;
                    return true;
                case SlotsFullWarning warning when warning.Active:
                    // Only the warning coming on; it is also emitted when it goes off.
                    tutorialEvent = TutorialEvent.SlotsFull;
                    return true;
                case FinaleEntered _:
                    tutorialEvent = TutorialEvent.FinaleEntered;
                    return true;
                default:
                    tutorialEvent = default;
                    return false;
            }
        }
    }
}
