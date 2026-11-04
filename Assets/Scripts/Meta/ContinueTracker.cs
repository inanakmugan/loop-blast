using System;

namespace LoopBlast.Meta
{
    /// <summary>
    /// What the continue price depends on (D25): whether the one free continue of
    /// the game is spent, and how many paid continues this attempt has bought.
    /// Immutable; priced by <see cref="RewardRules"/>.
    /// </summary>
    public sealed class ContinueTracker
    {
        /// <summary>Creates a tracker; throws on a negative count.</summary>
        public ContinueTracker(bool isFreeContinueUsed, int paidThisAttempt)
        {
            if (paidThisAttempt < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(paidThisAttempt), paidThisAttempt, "Count cannot be negative.");
            }

            IsFreeContinueUsed = isFreeContinueUsed;
            PaidThisAttempt = paidThisAttempt;
        }

        /// <summary>A new player's tracker.</summary>
        public static ContinueTracker New() => new ContinueTracker(false, 0);

        /// <summary>Whether the game's one free continue is spent.</summary>
        public bool IsFreeContinueUsed { get; }

        /// <summary>Paid continues bought in the current attempt.</summary>
        public int PaidThisAttempt { get; }

        /// <summary>A new attempt of any level: prices start again at the first step.</summary>
        public ContinueTracker NewAttempt() => PaidThisAttempt == 0 ? this : new ContinueTracker(IsFreeContinueUsed, 0);

        internal ContinueTracker AfterFree() => new ContinueTracker(true, PaidThisAttempt);

        internal ContinueTracker AfterPaid() => new ContinueTracker(IsFreeContinueUsed, PaidThisAttempt + 1);
    }
}
