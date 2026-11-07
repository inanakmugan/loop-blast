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
        /// <summary>Smallest side of a Pipe, which is always a square (D62); a smaller one could not carry a readable count.</summary>
        public const int PipeMinSize = 3;

        /// <summary>Largest side of a Pipe (D62).</summary>
        public const int PipeMaxSize = 8;

        /// <summary>True when a Pipe of <paramref name="width"/> x <paramref name="height"/> Cells has a legal shape: a square of <see cref="PipeMinSize"/> to <see cref="PipeMaxSize"/> (D62).</summary>
        public static bool IsPipeShape(int width, int height) =>
            width == height && width >= PipeMinSize && width <= PipeMaxSize;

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
                case ElementType.Snake:
                case ElementType.Ice:
                case ElementType.Plank:
                    return true;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown element type.");
            }
        }

        /// <summary>
        /// True when the type lies over the Cube grid instead of taking its Cells
        /// (Ice, D42, D46; Plank, D56): the Cubes under it stay, keep their Hit
        /// Demand and cannot be hit while it is there. False for every other
        /// type, whose Cells hold no Cube.
        /// </summary>
        public static bool SharesCellsWithCubes(ElementType type)
        {
            switch (type)
            {
                case ElementType.Ice:
                case ElementType.Plank:
                    return true;
                case ElementType.HardPixel:
                case ElementType.Key:
                case ElementType.Door:
                case ElementType.Pipe:
                case ElementType.Wall:
                case ElementType.Snake:
                    return false;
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
                case ElementType.Snake:
                    return element.Color == color;
                case ElementType.Key:
                case ElementType.Pipe:
                case ElementType.Wall:
                case ElementType.Ice:
                case ElementType.Plank:
                    // A Pipe is never a hit target; its Color drains through refilled Cubes (D38).
                    // A Wall is never hit and never removed (D39).
                    // Ice breaks only through Cube destructions, never through hits (D42).
                    // A Plank breaks only through landing Hammers (D56).
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(element), element.Type, $"Element {element.Id} has an unknown type.");
            }
        }

        /// <summary>
        /// Hits the element needs before it is gone (D21); added to its Color by
        /// <see cref="Core.HitDemand"/>. For a Pipe, the total of its stages,
        /// which <see cref="Core.HitDemand"/> splits per stage Color (D47).
        /// </summary>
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
                case ElementType.Snake:
                    // D44: one hit per Cell, nest included.
                    return element.Cells.Count;
                case ElementType.Key:
                case ElementType.Wall:
                case ElementType.Ice:
                case ElementType.Plank:
                    // The Cubes under Ice or a Plank keep their own demand (D42, D56).
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(element), element.Type, $"Element {element.Id} has an unknown type.");
            }
        }

        /// <summary>
        /// True when the type carries a palette Color that the editor and the
        /// file format store (Hard Pixel, Door, Pipe, Snake); false for a Key, a
        /// Wall, Ice and a Plank.
        /// </summary>
        public static bool HasColor(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                case ElementType.Door:
                case ElementType.Pipe:
                case ElementType.Snake:
                    return true;
                case ElementType.Key:
                case ElementType.Wall:
                case ElementType.Ice:
                case ElementType.Plank:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown element type.");
            }
        }

        /// <summary>
        /// True when the type has a hit count that the editor and the file format
        /// store (Hard Pixel, Door, Pipe with its capacity, Ice and Plank with
        /// their count); false for a Key, a Wall and a Snake, whose hits are its
        /// path length (D44).
        /// </summary>
        public static bool HasStoredHitCount(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                case ElementType.Door:
                case ElementType.Pipe:
                case ElementType.Ice:
                case ElementType.Plank:
                    return true;
                case ElementType.Key:
                case ElementType.Wall:
                case ElementType.Snake:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown element type.");
            }
        }

        /// <summary>
        /// The index into a Snake's <see cref="BoardElement.Cells"/> of its
        /// current head when <paramref name="length"/> Cells are left (D44): the
        /// Snake retracts from the head end, so the Cells before this index are
        /// gone. Equals Cells.Count at length 0. Throws for an element that is not
        /// a Snake or a length outside 0..Cells.Count.
        /// </summary>
        public static int SnakeHeadIndex(BoardElement snake, int length)
        {
            if (snake == null)
            {
                throw new ArgumentNullException(nameof(snake));
            }

            if (snake.Type != ElementType.Snake)
            {
                throw new ArgumentException($"Element {snake.Id} ({snake.Type}) is not a Snake.", nameof(snake));
            }

            if (length < 0 || length > snake.Cells.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, $"Snake {snake.Id} length must be 0..{snake.Cells.Count}.");
            }

            return snake.Cells.Count - length;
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
