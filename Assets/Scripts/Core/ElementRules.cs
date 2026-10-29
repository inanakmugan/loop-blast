using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// The rule table of the element layer (MECHANICS 3.1, D21): per
    /// <see cref="ElementType"/>, whether it blocks rays, which Color it accepts
    /// and its Hit Demand. Every consumer (Hit Demand, firing, exposure, solver
    /// metrics) asks here, so a new type is added by appending its cases and
    /// nothing else in the layer changes. Pure; unknown types throw.
    /// </summary>
    public static class ElementRules
    {
        /// <summary>Width and height of every Pipe (D38).</summary>
        public const int PipeSize = 3;

        /// <summary>True when a ray stops at a Cell of this type (MECHANICS 4).</summary>
        public static bool BlocksRay(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                case ElementType.Key:
                case ElementType.Door:
                case ElementType.Pipe:
                case ElementType.Wall:
                    return true;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown element type.");
            }
        }

        /// <summary>True when a Shooter of <paramref name="color"/> hits <paramref name="element"/> when its ray meets it.</summary>
        public static bool Accepts(BoardElement element, ColorId color)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            switch (element.Type)
            {
                case ElementType.HardPixel:
                case ElementType.Door:
                    return element.Color == color;
                case ElementType.Key:
                case ElementType.Pipe:
                case ElementType.Wall:
                    // A Pipe is never a hit target; its Color drains through refilled Cubes (D38).
                    // A Wall is never hit and never removed (D39).
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(element), element.Type, $"Element {element.Id} has an unknown type.");
            }
        }

        /// <summary>Hits of the element's Color it needs before it is gone (D21); added to that Color by <see cref="Core.HitDemand"/>.</summary>
        public static int HitDemand(BoardElement element)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            switch (element.Type)
            {
                case ElementType.HardPixel:
                case ElementType.Door:
                case ElementType.Pipe:
                    return element.HitCount;
                case ElementType.Key:
                case ElementType.Wall:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(element), element.Type, $"Element {element.Id} has an unknown type.");
            }
        }

        /// <summary>
        /// True when the type carries a Color and a hit count that the editor
        /// and the file format store (Hard Pixel, Door, Pipe with its capacity);
        /// false for a Key and a Wall.
        /// </summary>
        public static bool HasColorAndHitCount(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                case ElementType.Door:
                case ElementType.Pipe:
                    return true;
                case ElementType.Key:
                case ElementType.Wall:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown element type.");
            }
        }

        /// <summary>
        /// Visible length of a Door (D31, D37): ceiling(length x hitsLeft /
        /// hitCount) in integers, so at least 1 while any hit is left and 0 at
        /// the end. Throws for a length or hit count below 1.
        /// </summary>
        public static int DoorLength(int length, int hitsLeft, int hitCount)
        {
            if (length < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, "Door length must be at least 1.");
            }

            if (hitCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(hitCount), hitCount, "Door hit count must be at least 1.");
            }

            if (hitsLeft <= 0)
            {
                return 0;
            }

            return (int)(((long)length * hitsLeft + hitCount - 1) / hitCount);
        }

        /// <summary>
        /// The Cells a Door occupies at <paramref name="length"/>, as a range of
        /// <see cref="BoardElement.Cells"/> (which run from the left or top end):
        /// the <paramref name="length"/> Cells nearest the housing (D37). Throws
        /// for an element that is not a Door or a length outside 0..Cells.Count.
        /// </summary>
        public static (int Start, int Count) DoorCellRange(BoardElement door, int length)
        {
            if (door == null)
            {
                throw new ArgumentNullException(nameof(door));
            }

            if (door.Type != ElementType.Door)
            {
                throw new ArgumentException($"Element {door.Id} ({door.Type}) is not a Door.", nameof(door));
            }

            if (length < 0 || length > door.Cells.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, $"Door {door.Id} length must be 0..{door.Cells.Count}.");
            }

            return (door.HousingAtStart ? 0 : door.Cells.Count - length, length);
        }
    }
}
