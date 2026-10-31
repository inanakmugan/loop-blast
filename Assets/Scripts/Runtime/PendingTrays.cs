using System.Collections.Generic;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Trays added by the Add Tray booster that the counter does not show yet
    /// (Module 22 pass 2, view only): the simulation counts a Tray when
    /// TraysAdded arrives, the counter only when its flight lands on the Gate
    /// stack, and never later than a cap. Each flight holds a token, so a
    /// landing after its cap already released it changes nothing. Plain C# so
    /// it can be tested.
    /// </summary>
    public sealed class PendingTrays
    {
        private readonly List<int> tokens = new List<int>();
        private readonly List<float> waited = new List<float>();
        private int nextToken;
        private float maxDelay;

        /// <summary>Trays added but not yet shown.</summary>
        public int Count => tokens.Count;

        /// <summary>
        /// A Tray was added; the counter holds it back for at most
        /// <paramref name="maxDelaySeconds"/>. Returns the token its flight lands with.
        /// </summary>
        public int Add(float maxDelaySeconds)
        {
            maxDelay = maxDelaySeconds;
            var token = nextToken++;
            tokens.Add(token);
            waited.Add(0f);
            return token;
        }

        /// <summary>The flight holding <paramref name="token"/> landed: the counter shows its Tray. False when the cap already released it.</summary>
        public bool Land(int token)
        {
            var index = tokens.IndexOf(token);
            if (index < 0)
            {
                return false;
            }

            tokens.RemoveAt(index);
            waited.RemoveAt(index);
            return true;
        }

        /// <summary>Advances every wait by <paramref name="deltaSeconds"/>; returns how many reached the cap and now show.</summary>
        public int Advance(float deltaSeconds)
        {
            var released = 0;
            for (var i = tokens.Count - 1; i >= 0; i--)
            {
                waited[i] += deltaSeconds;
                if (waited[i] >= maxDelay)
                {
                    tokens.RemoveAt(i);
                    waited.RemoveAt(i);
                    released++;
                }
            }

            return released;
        }

        /// <summary>
        /// The counter's numbers while <paramref name="pending"/> Trays are held back:
        /// free and total both less the pending ones, never below 0.
        /// </summary>
        public static (int Free, int Total) Shown(int freeTrays, int trayCount, int pending) =>
            (System.Math.Max(0, freeTrays - pending), System.Math.Max(0, trayCount - pending));

        /// <summary>Forgets every waiting Tray (restart).</summary>
        public void Clear()
        {
            tokens.Clear();
            waited.Clear();
        }
    }
}
