using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The timing of refilled Cubes flying from their Pipe to their Cell (D38).
    /// The simulation has already put each Cube back; a flight only delays its
    /// appearance on screen. At most one flight per Cell: a new one replaces the
    /// old, and a hit on the Cell cancels it, so the caller can land the Cube
    /// before showing the hit. Plain C# so its timing can be tested; the caller
    /// draws each flight at its <see cref="Progress"/> and shows each Cube it
    /// reports as landed.
    /// </summary>
    public sealed class RefillFlights
    {
        private readonly List<Coord> cells = new List<Coord>();
        private readonly List<float> elapsed = new List<float>();
        private readonly float duration;

        /// <summary>Creates an empty set of flights lasting <paramref name="flightSeconds"/> each.</summary>
        public RefillFlights(float flightSeconds)
        {
            duration = flightSeconds;
        }

        /// <summary>Flights in the air.</summary>
        public int Count => cells.Count;

        /// <summary>The Cell flight <paramref name="index"/> lands on.</summary>
        public Coord CellAt(int index) => cells[index];

        /// <summary>How far flight <paramref name="index"/> is, 0 at the Pipe and 1 on its Cell.</summary>
        public float Progress(int index) => duration <= 0f ? 1f : System.Math.Min(1f, elapsed[index] / duration);

        /// <summary>True when a flight to <paramref name="cell"/> is in the air.</summary>
        public bool IsFlying(Coord cell) => cells.IndexOf(cell) >= 0;

        /// <summary>Starts a flight to <paramref name="cell"/>; one already flying there starts again.</summary>
        public void Start(Coord cell)
        {
            var index = cells.IndexOf(cell);
            if (index >= 0)
            {
                elapsed[index] = 0f;
                return;
            }

            cells.Add(cell);
            elapsed.Add(0f);
        }

        /// <summary>Ends the flight to <paramref name="cell"/> at once; true when there was one.</summary>
        public bool Cancel(Coord cell)
        {
            var index = cells.IndexOf(cell);
            if (index < 0)
            {
                return false;
            }

            cells.RemoveAt(index);
            elapsed.RemoveAt(index);
            return true;
        }

        /// <summary>Advances every flight by <paramref name="deltaSeconds"/> and appends the Cells now landed to <paramref name="landed"/>.</summary>
        public void Advance(float deltaSeconds, List<Coord> landed)
        {
            for (var i = cells.Count - 1; i >= 0; i--)
            {
                elapsed[i] += deltaSeconds;
                if (elapsed[i] >= duration)
                {
                    landed.Add(cells[i]);
                    cells.RemoveAt(i);
                    elapsed.RemoveAt(i);
                }
            }
        }

        /// <summary>Drops every flight without reporting it (restart).</summary>
        public void Clear()
        {
            cells.Clear();
            elapsed.Clear();
        }
    }
}
