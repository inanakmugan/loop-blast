using System;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The one place that says which cells a ray from an edge passes, and in
    /// which order (MECHANICS section 4): Bottom walks a column upwards, Right
    /// walks a row leftwards, Top walks a column downwards, Left walks a row
    /// rightwards. The simulation's firing and the solver's metrics both walk
    /// rays through here so they can never disagree.
    /// </summary>
    public static class RayGeometry
    {
        /// <summary>
        /// Number of rays from <paramref name="edge"/>: the board width for Bottom
        /// and Top, the height for Right and Left.
        /// </summary>
        public static int RayCount(Edge edge, int width, int height)
        {
            switch (edge)
            {
                case Edge.Bottom:
                case Edge.Top:
                    return width;
                case Edge.Right:
                case Edge.Left:
                    return height;
                default:
                    throw new ArgumentOutOfRangeException(nameof(edge), edge, "Unknown edge.");
            }
        }

        /// <summary>
        /// The cells of the ray from <paramref name="edge"/> along column or row
        /// <paramref name="index"/>, nearest the edge first. Allocation-free; throws
        /// when the index is outside the board.
        /// </summary>
        public static Ray Cells(Edge edge, int index, int width, int height)
        {
            var count = RayCount(edge, width, height);
            if (index < 0 || index >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"{edge} edge index must be 0..{count - 1}.");
            }

            switch (edge)
            {
                case Edge.Bottom:
                    return new Ray(index, height - 1, 0, -1, height);
                case Edge.Right:
                    return new Ray(width - 1, index, -1, 0, width);
                case Edge.Top:
                    return new Ray(index, 0, 0, 1, height);
                default:
                    return new Ray(0, index, 1, 0, width);
            }
        }

        /// <summary>The ordered cells of one ray; enumerate with foreach.</summary>
        public readonly struct Ray
        {
            private readonly int startX;
            private readonly int startY;
            private readonly int stepX;
            private readonly int stepY;

            /// <summary>Number of cells on the ray.</summary>
            public int Length { get; }

            internal Ray(int startX, int startY, int stepX, int stepY, int length)
            {
                this.startX = startX;
                this.startY = startY;
                this.stepX = stepX;
                this.stepY = stepY;
                Length = length;
            }

            /// <summary>The cell at <paramref name="distance"/> from the edge, 0 being the nearest.</summary>
            public Coord this[int distance]
            {
                get
                {
                    if (distance < 0 || distance >= Length)
                    {
                        throw new ArgumentOutOfRangeException(nameof(distance), distance, $"Ray cells are 0..{Length - 1}.");
                    }

                    return new Coord(startX + distance * stepX, startY + distance * stepY);
                }
            }

            /// <summary>Struct enumerator so foreach does not allocate.</summary>
            public Enumerator GetEnumerator() => new Enumerator(this);

            /// <summary>Walks a <see cref="Ray"/> from the edge inwards.</summary>
            public struct Enumerator
            {
                private readonly Ray ray;
                private int distance;

                internal Enumerator(Ray ray)
                {
                    this.ray = ray;
                    distance = -1;
                }

                /// <summary>The current cell.</summary>
                public Coord Current => new Coord(ray.startX + distance * ray.stepX, ray.startY + distance * ray.stepY);

                /// <summary>Advances to the next cell; false past the far side.</summary>
                public bool MoveNext() => ++distance < ray.Length;
            }
        }
    }
}
