using System;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Development booster counts (D34): what each level starts with until the
    /// meta phase brings a real inventory. Unlock levels are ignored. Lives on the
    /// runtime side of SimConfig; the simulation never sees counts.
    /// </summary>
    [Serializable]
    public sealed class DevBoosterCounts
    {
        /// <summary>Starting count of each booster by default (D34).</summary>
        public const int DefaultCount = 3;

        [SerializeField] private int addTray = DefaultCount;
        [SerializeField] private int hand = DefaultCount;
        [SerializeField] private int shuffle = DefaultCount;
        [SerializeField] private int superShooter = DefaultCount;

        /// <summary>Every booster at <see cref="DefaultCount"/>.</summary>
        public DevBoosterCounts()
        {
        }

        /// <summary>Explicit counts, for tests.</summary>
        public DevBoosterCounts(int addTray, int hand, int shuffle, int superShooter)
        {
            this.addTray = addTray;
            this.hand = hand;
            this.shuffle = shuffle;
            this.superShooter = superShooter;
        }

        /// <summary>The starting count of <paramref name="kind"/>; negative serialized values read as 0.</summary>
        public int Get(BoosterKind kind)
        {
            switch (kind)
            {
                case BoosterKind.AddTray:
                    return Math.Max(0, addTray);
                case BoosterKind.Hand:
                    return Math.Max(0, hand);
                case BoosterKind.Shuffle:
                    return Math.Max(0, shuffle);
                default:
                    return Math.Max(0, superShooter);
            }
        }
    }
}
