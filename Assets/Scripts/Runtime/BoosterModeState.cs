using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>Which booster the player is in the middle of using.</summary>
    public enum BoosterMode
    {
        /// <summary>Normal play: taps go to the booster bar, Slots and Queue front row.</summary>
        None,

        /// <summary>Hand: the Queue is grown and any entry can be picked (D29).</summary>
        Hand,

        /// <summary>Super Shooter: the next tapped Cube picks the Color (MECHANICS 9).</summary>
        ColorPick
    }

    /// <summary>
    /// The Hand and colour-pick modes. Entering a mode spends nothing; a pick
    /// sends the input and the mode waits for its result. Acceptance leaves the
    /// mode, rejection stays in it, close leaves it while nothing is waiting.
    /// The simulation keeps running throughout.
    /// </summary>
    public sealed class BoosterModeState
    {
        /// <summary>The current mode.</summary>
        public BoosterMode Mode { get; private set; }

        /// <summary>True between sending a pick and its accept or reject event.</summary>
        public bool IsAwaitingResult { get; private set; }

        /// <summary>The booster a mode spends.</summary>
        public static BoosterKind KindOf(BoosterMode mode) => mode == BoosterMode.Hand ? BoosterKind.Hand : BoosterKind.SuperShooter;

        /// <summary>Enters <paramref name="mode"/> from None; false (and no change) otherwise.</summary>
        public bool TryEnter(BoosterMode mode)
        {
            if (Mode != BoosterMode.None || mode == BoosterMode.None)
            {
                return false;
            }

            Mode = mode;
            IsAwaitingResult = false;
            return true;
        }

        /// <summary>Marks a pick as sent; false when no mode is active or a pick is already waiting.</summary>
        public bool TryBeginPick()
        {
            if (Mode == BoosterMode.None || IsAwaitingResult)
            {
                return false;
            }

            IsAwaitingResult = true;
            return true;
        }

        /// <summary>The close button: leaves the mode and spends nothing. Ignored while a pick is waiting.</summary>
        public bool TryClose()
        {
            if (Mode == BoosterMode.None || IsAwaitingResult)
            {
                return false;
            }

            Mode = BoosterMode.None;
            return true;
        }

        /// <summary>Leaves any mode at once: restart, Won or Lost.</summary>
        public void Reset()
        {
            Mode = BoosterMode.None;
            IsAwaitingResult = false;
        }

        /// <summary>
        /// Follows the result of a waiting pick: its accepting event leaves the
        /// mode, its rejection keeps the mode so the player can pick again. True
        /// when <paramref name="simEvent"/> was that rejection.
        /// </summary>
        public bool Handle(SimEvent simEvent)
        {
            if (Mode == BoosterMode.None || !IsAwaitingResult)
            {
                return false;
            }

            var kind = KindOf(Mode);
            if (BoosterKinds.AcceptedBy(simEvent) == kind)
            {
                Mode = BoosterMode.None;
                IsAwaitingResult = false;
                return false;
            }

            if (BoosterKinds.RejectedBy(simEvent) == kind)
            {
                IsAwaitingResult = false;
                return true;
            }

            return false;
        }
    }
}
