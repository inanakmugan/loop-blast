using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>The four boosters, in booster-bar order (MECHANICS 9).</summary>
    public enum BoosterKind
    {
        /// <summary>Tray total +1 for this level.</summary>
        AddTray,

        /// <summary>Pick any Queue entry (D29).</summary>
        Hand,

        /// <summary>Permute the unlinked Queue entries (D17).</summary>
        Shuffle,

        /// <summary>Clear one Color everywhere (D16).</summary>
        SuperShooter
    }

    /// <summary>Maps simulation inputs and events to the booster they belong to.</summary>
    public static class BoosterKinds
    {
        /// <summary>Number of boosters.</summary>
        public const int Count = 4;

        /// <summary>Meta's id of <paramref name="kind"/>: the two enums match one to one (BoosterId's contract).</summary>
        public static LoopBlast.Meta.BoosterId IdOf(BoosterKind kind) => (LoopBlast.Meta.BoosterId)(int)kind;

        /// <summary>The Runtime kind of Meta's <paramref name="id"/>.</summary>
        public static BoosterKind KindOf(LoopBlast.Meta.BoosterId id) => (BoosterKind)(int)id;

        /// <summary>The booster a SimInput kind uses, or null for a plain launch.</summary>
        public static BoosterKind? Of(InputKind kind)
        {
            switch (kind)
            {
                case InputKind.UseAddTray:
                    return BoosterKind.AddTray;
                case InputKind.UseHand:
                    return BoosterKind.Hand;
                case InputKind.UseShuffle:
                    return BoosterKind.Shuffle;
                case InputKind.UseSuperShooter:
                    return BoosterKind.SuperShooter;
                default:
                    return null;
            }
        }

        /// <summary>
        /// The booster whose use <paramref name="simEvent"/> confirms: each accepted
        /// use emits exactly one of TraysAdded, HandUsed, Shuffled or
        /// SuperShooterUsed. Null for every other event.
        /// </summary>
        public static BoosterKind? AcceptedBy(SimEvent simEvent)
        {
            switch (simEvent)
            {
                case TraysAdded _:
                    return BoosterKind.AddTray;
                case HandUsed _:
                    return BoosterKind.Hand;
                case Shuffled _:
                    return BoosterKind.Shuffle;
                case SuperShooterUsed _:
                    return BoosterKind.SuperShooter;
                default:
                    return null;
            }
        }

        /// <summary>The booster whose use <paramref name="simEvent"/> refuses, or null.</summary>
        public static BoosterKind? RejectedBy(SimEvent simEvent) =>
            simEvent is InputRejected rejected ? Of(rejected.Input.Kind) : null;
    }
}
