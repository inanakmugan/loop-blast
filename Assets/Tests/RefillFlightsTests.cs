using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The refill flight timing of the Pipe view (Module 14, D38).</summary>
    public sealed class RefillFlightsTests
    {
        private const float FlightSeconds = 0.2f;

        private readonly List<Coord> landed = new List<Coord>();

        [SetUp]
        public void SetUp() => landed.Clear();

        // The Cube shows only when its flight lands, after the configured time.
        [Test]
        public void Advance_LandsAfterFlightTime()
        {
            var flights = new RefillFlights(FlightSeconds);
            flights.Start(new Coord(2, 3));

            flights.Advance(0.1f, landed);

            CollectionAssert.IsEmpty(landed);
            Assert.AreEqual(0.5f, flights.Progress(0), 1e-5f);
            Assert.IsTrue(flights.IsFlying(new Coord(2, 3)));

            flights.Advance(0.11f, landed);

            CollectionAssert.AreEqual(new[] { new Coord(2, 3) }, landed);
            Assert.AreEqual(0, flights.Count);
        }

        // A hit on a Cell whose flight has not landed cancels it, so the view can land the Cube before the hit.
        [Test]
        public void Cancel_FlyingCell_EndsWithoutLanding()
        {
            var flights = new RefillFlights(FlightSeconds);
            flights.Start(new Coord(0, 0));
            flights.Start(new Coord(1, 0));

            Assert.IsTrue(flights.Cancel(new Coord(0, 0)));
            Assert.IsFalse(flights.Cancel(new Coord(5, 5)));
            flights.Advance(FlightSeconds, landed);

            CollectionAssert.AreEqual(new[] { new Coord(1, 0) }, landed);
        }

        // At most one flight per Cell: a second start restarts it.
        [Test]
        public void Start_SameCellTwice_OneFlightRestarted()
        {
            var flights = new RefillFlights(FlightSeconds);
            flights.Start(new Coord(4, 4));
            flights.Advance(0.15f, landed);

            flights.Start(new Coord(4, 4));

            Assert.AreEqual(1, flights.Count);
            Assert.AreEqual(0f, flights.Progress(0));
            Assert.AreEqual(new Coord(4, 4), flights.CellAt(0));
        }

        // Restart drops every flight without reporting it.
        [Test]
        public void Clear_DropsFlightsWithoutLanding()
        {
            var flights = new RefillFlights(FlightSeconds);
            flights.Start(new Coord(1, 1));

            flights.Clear();
            flights.Advance(1f, landed);

            CollectionAssert.IsEmpty(landed);
            Assert.AreEqual(0, flights.Count);
        }
    }
}
