using LoopBlast.Meta;
using LoopBlast.UI;

namespace LoopBlast.Runtime
{
    /// <summary>What a tap does while a tutorial may show (D87).</summary>
    public enum TutorialTapRoute
    {
        /// <summary>The tap goes on as usual.</summary>
        Pass,

        /// <summary>The tap closes the shown step and does nothing else.</summary>
        Close,

        /// <summary>The tap does nothing: no new press, for example the release of one made before the step showed.</summary>
        Drop
    }

    /// <summary>
    /// The input gate of a tutorial step (Module 35, D87): maps a <see cref="Tap"/>
    /// onto a tutorial target and asks the <see cref="TutorialPresenter"/> whether
    /// it may reach the game; any other press closes the step. Only gameplay taps
    /// and presses on nothing are gated: the pause button stays usable during a step
    /// and does not close it, as do the development menu and the result overlay.
    /// Booster taps act on the game, so they close a step without using the booster.
    /// Pure; no state.
    /// </summary>
    public static class TutorialTapGate
    {
        /// <summary>Whether <paramref name="kind"/> is a gameplay tap (one that sends input to the simulation or opens a booster mode).</summary>
        public static bool IsGameplay(TapKind kind)
        {
            switch (kind)
            {
                case TapKind.Slot:
                case TapKind.TemporarySlot:
                case TapKind.Column:
                case TapKind.Booster:
                case TapKind.HandEntry:
                case TapKind.BoardCell:
                case TapKind.CloseMode:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The tutorial target <paramref name="tap"/> lands on; false for taps no step can name (temporary row, Hand, Board pick).</summary>
        public static bool TryTarget(in Tap tap, out StepTargetKind kind, out int index)
        {
            index = tap.Index;
            switch (tap.Kind)
            {
                case TapKind.Column:
                    kind = StepTargetKind.QueueFront;
                    return true;
                case TapKind.Slot:
                    kind = StepTargetKind.Slot;
                    return true;
                case TapKind.Booster:
                    kind = StepTargetKind.Booster;
                    index = (int)BoosterKinds.IdOf((BoosterKind)tap.Index);
                    return true;
                default:
                    kind = default;
                    return false;
            }
        }

        /// <summary>
        /// Where this frame's <paramref name="tap"/> goes while <paramref name="tutorial"/> runs. Every tap passes while
        /// no step shows; a non-gameplay button always passes; during a Tap step a tap on its target passes, unless
        /// <paramref name="isInputHeld"/> keeps it from the game (the Super bot flight). Any other new press
        /// (<paramref name="isNewPress"/>), also one on nothing tappable, closes the step.
        /// </summary>
        public static TutorialTapRoute Route(in Tap tap, bool isNewPress, bool isInputHeld, TutorialPresenter tutorial)
        {
            if (tutorial == null || !tutorial.IsGating)
            {
                return TutorialTapRoute.Pass;
            }

            if (tap.Kind != TapKind.None && !IsGameplay(tap.Kind))
            {
                return TutorialTapRoute.Pass;
            }

            if (!isInputHeld && TryTarget(tap, out var kind, out var index) && tutorial.Accepts(kind, index))
            {
                return TutorialTapRoute.Pass;
            }

            return isNewPress ? TutorialTapRoute.Close : TutorialTapRoute.Drop;
        }
    }
}
