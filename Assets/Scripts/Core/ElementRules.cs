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
        /// <summary>True when a ray stops at a Cell of this type (MECHANICS 4).</summary>
        public static bool BlocksRay(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                case ElementType.Key:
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
                    return element.Color == color;
                case ElementType.Key:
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
                    return element.HitCount;
                case ElementType.Key:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(element), element.Type, $"Element {element.Id} has an unknown type.");
            }
        }

        /// <summary>
        /// True when the type carries a Color and a hit count that the editor
        /// and the file format store (Hard Pixel); false for a Key.
        /// </summary>
        public static bool HasColorAndHitCount(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                    return true;
                case ElementType.Key:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown element type.");
            }
        }
    }
}
