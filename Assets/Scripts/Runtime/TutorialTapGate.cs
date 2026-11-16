using LoopBlast.Meta;
using LoopBlast.UI;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The input gate of a tutorial step (Module 35, D65): maps a <see cref="Tap"/>
    /// onto a tutorial target and asks the <see cref="TutorialPresenter"/> whether
    /// it may reach the game. Only gameplay taps are gated: the pause button stays
    /// usable during a step (the owner's choice in the plan review), as do the
    /// development menu and the result overlay. Pure; no state.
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
        /// Whether <paramref name="tap"/> may go on to the game while <paramref name="tutorial"/> runs: every
        /// non-gameplay tap, every tap while no step shows, and during a Tap step only a tap on its target.
        /// </summary>
        public static bool Passes(in Tap tap, TutorialPresenter tutorial)
        {
            if (tutorial == null || !tutorial.IsGating || !IsGameplay(tap.Kind))
            {
                return true;
            }

            return TryTarget(tap, out var kind, out var index) && tutorial.Accepts(kind, index);
        }
    }
}
