using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>What occupies a Board Cell during play.</summary>
    public enum OccupantKind
    {
        /// <summary>Nothing; rays pass through.</summary>
        Empty,

        /// <summary>A Cube of <see cref="CellOccupant.Color"/>.</summary>
        Cube,

        /// <summary>A Board Element, <see cref="CellOccupant.ElementId"/>.</summary>
        Element
    }

    /// <summary>
    /// One Cell as <see cref="BoardView.Occupant"/> resolves it: empty, a Cube of
    /// a Color, or an element id. The one occupancy view rays and consumers read,
    /// so Cubes and elements are never looked up two different ways.
    /// </summary>
    public readonly struct CellOccupant
    {
        /// <summary>What is in the Cell.</summary>
        public OccupantKind Kind { get; }

        /// <summary>The Cube's Color; meaningful only for <see cref="OccupantKind.Cube"/>.</summary>
        public ColorId Color { get; }

        /// <summary>The element's id; -1 unless <see cref="OccupantKind.Element"/>.</summary>
        public int ElementId { get; }

        private CellOccupant(OccupantKind kind, ColorId color, int elementId)
        {
            Kind = kind;
            Color = color;
            ElementId = elementId;
        }

        /// <summary>An empty Cell.</summary>
        public static CellOccupant Empty => new CellOccupant(OccupantKind.Empty, default, -1);

        /// <summary>A Cube of <paramref name="color"/>.</summary>
        public static CellOccupant Cube(ColorId color) => new CellOccupant(OccupantKind.Cube, color, -1);

        /// <summary>Element <paramref name="elementId"/>.</summary>
        public static CellOccupant Element(int elementId) => new CellOccupant(OccupantKind.Element, default, elementId);
    }
}
