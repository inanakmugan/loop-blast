using System.Collections.Generic;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The one order of Keys released on the same tick (D35): left to right by
    /// Board column, then top first, then by element id. The simulation's Key
    /// release and the stall check's Keys freed by a Plank break both sort with
    /// it, so the two can never disagree. Stateless.
    /// </summary>
    public sealed class KeyReleaseOrder : IComparer<KeyInstance>
    {
        /// <summary>The shared instance; the comparer has no state.</summary>
        public static KeyReleaseOrder Instance { get; } = new KeyReleaseOrder();

        private KeyReleaseOrder()
        {
        }

        /// <inheritdoc />
        public int Compare(KeyInstance a, KeyInstance b)
        {
            if (ReferenceEquals(a, b))
            {
                return 0;
            }

            if (a == null)
            {
                return -1;
            }

            if (b == null)
            {
                return 1;
            }

            if (a.Cell.X != b.Cell.X)
            {
                return a.Cell.X.CompareTo(b.Cell.X);
            }

            return a.Cell.Y != b.Cell.Y ? a.Cell.Y.CompareTo(b.Cell.Y) : a.ElementId.CompareTo(b.ElementId);
        }
    }
}
