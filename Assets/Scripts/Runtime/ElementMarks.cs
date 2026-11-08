using System;
using LoopBlast.Core;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The two sizing rules of Module 28, so element counts and marks read on
    /// every Board size (the D61 principle: what grows is a proportion, with a
    /// floor). Pure arithmetic in world units: the Board keeps its world size
    /// on every screen aspect, so the result never depends on the screen. The
    /// views convert the result into their Cell-scaled local units.
    /// </summary>
    public static class ElementMarks
    {
        /// <summary>
        /// Digit height, in world units, of a count of <paramref name="digits"/>
        /// digits on an element box of <paramref name="boxWidth"/> x
        /// <paramref name="boxHeight"/> world units: the tallest text that fits
        /// in <paramref name="widthFraction"/> of the width and
        /// <paramref name="heightFraction"/> of the height (one digit is limited
        /// by the height, three by the width), never below
        /// <paramref name="minHeight"/>; at that floor the text may extend past
        /// the element. <paramref name="digitAdvancePerHeight"/> is one digit's
        /// advance as a multiple of the digit height (the font's widest digit).
        /// </summary>
        public static float CountHeight(
            float boxWidth, float boxHeight, int digits, float digitAdvancePerHeight,
            float widthFraction, float heightFraction, float minHeight)
        {
            var byHeight = heightFraction * boxHeight;
            var textWidthPerHeight = Math.Max(1, digits) * digitAdvancePerHeight;
            var byWidth = textWidthPerHeight > 0f ? widthFraction * boxWidth / textWidthPerHeight : byHeight;
            return Math.Max(Math.Min(byHeight, byWidth), minHeight);
        }

        /// <summary>
        /// How far an SDF outline of <paramref name="outlineWidth"/> (TMP shader units) reaches past a glyph's edge,
        /// in font units at the atlas sampling size: TMP centres the outline on the edge, so half of
        /// width x _ScaleRatioA x <paramref name="gradientScale"/> lies outside, with _ScaleRatioA as
        /// ShaderUtilities.UpdateShaderRatios computes it from <paramref name="gradientScale"/> and the material's
        /// other dilation (<paramref name="otherDilation"/>: weight / 4 + face dilate + outline softness). The
        /// outline therefore scales with each label's font size; one shared material serves every count size.
        /// </summary>
        public static float OutlineReach(float outlineWidth, float gradientScale, float otherDilation)
        {
            if (gradientScale <= 1f || outlineWidth <= 0f)
            {
                return 0f;
            }

            var ratio = (gradientScale - 1f) / (gradientScale * Math.Max(1f, otherDilation + outlineWidth));
            return 0.5f * outlineWidth * ratio * gradientScale;
        }

        /// <summary>
        /// Size, in world units, of an icon drawn at <paramref name="cellScale"/>
        /// Cells of <paramref name="cellSize"/> world units, never below
        /// <paramref name="minWorldSize"/>.
        /// </summary>
        public static float IconSize(float cellSize, float cellScale, float minWorldSize) =>
            Math.Max(cellSize * cellScale, minWorldSize);

        /// <summary>Number of decimal digits <paramref name="value"/> is shown with (a minus sign counts as one).</summary>
        public static int DigitCount(int value)
        {
            var digits = value < 0 ? 2 : 1;
            var rest = Math.Abs((long)value);
            while (rest >= 10)
            {
                rest /= 10;
                digits++;
            }

            return digits;
        }
    }

    /// <summary>
    /// The count fit and the Door's sizes as data (Module 28 and its
    /// follow-ups): the per-type count box fractions, the floor, the Hard
    /// Pixel warning threshold, the number font's widest digit, tallest digit
    /// and outline, the Board's world size, the element inset and the Door bar
    /// and housing values. The game builds it from EffectsConfig and the font
    /// (<see cref="CountStyle"/>), the Level Editor from the same assets, so
    /// the editor's warnings and the drawn counts and Doors agree. Pure
    /// arithmetic in world units; Cell counts are whole Board Cells.
    /// </summary>
    public readonly struct CountFitRule
    {
        // Sizes are compared after a division; this keeps an exact fit from counting as a miss.
        private const float Tolerance = 1e-4f;

        /// <summary>
        /// Creates the rule. <paramref name="widthFraction"/> and <paramref name="heightFraction"/> are the
        /// Ice, Plank and Pipe count box, the Hard Pixel pair its own; <paramref name="minHeight"/> is the Ice,
        /// Plank, Pipe and Door count floor and <paramref name="hardPixelWarnMinHeight"/> the Hard Pixel warning
        /// threshold; <paramref name="digitInkHeightPerHeight"/> and <paramref name="outlinePerHeight"/> are the
        /// digits' drawn height and the outline's reach on each side, as multiples of the digit height;
        /// <paramref name="insetCells"/> is how much smaller than its Cells a Hard Pixel or Pipe is drawn;
        /// <paramref name="boardWorldSize"/> is the longer Board side in world units;
        /// <paramref name="maxElementCells"/> is the count ceiling's square element side in Cells (Module 30).
        /// </summary>
        public CountFitRule(
            float widthFraction, float heightFraction, float hardPixelWidthFraction, float hardPixelHeightFraction,
            float minHeight, float hardPixelWarnMinHeight, float digitAdvancePerHeight, float digitInkHeightPerHeight,
            float outlinePerHeight, float boardWorldSize, float insetCells,
            float doorBarCellFraction, float doorBarMinWorldThickness, float doorHousingBarScale, float doorHousingFaceFraction,
            int maxElementCells)
        {
            MaxElementCells = Math.Max(1, maxElementCells);
            WidthFraction = widthFraction;
            HeightFraction = heightFraction;
            HardPixelWidthFraction = hardPixelWidthFraction;
            HardPixelHeightFraction = hardPixelHeightFraction;
            MinHeight = minHeight;
            HardPixelWarnMinHeight = hardPixelWarnMinHeight;
            DigitAdvancePerHeight = digitAdvancePerHeight;
            DigitInkHeightPerHeight = digitInkHeightPerHeight;
            OutlinePerHeight = outlinePerHeight;
            BoardWorldSize = boardWorldSize;
            InsetCells = insetCells;
            DoorBarCellFraction = doorBarCellFraction;
            DoorBarMinWorldThickness = doorBarMinWorldThickness;
            DoorHousingBarScale = doorHousingBarScale;
            DoorHousingFaceFraction = doorHousingFaceFraction;
        }

        /// <summary>Share of an Ice, Plank or Pipe's width a count may take.</summary>
        public float WidthFraction { get; }

        /// <summary>Share of an Ice, Plank or Pipe's height a count may take.</summary>
        public float HeightFraction { get; }

        /// <summary>Share of a Hard Pixel's width its count may take.</summary>
        public float HardPixelWidthFraction { get; }

        /// <summary>Share of a Hard Pixel's height its count may take.</summary>
        public float HardPixelHeightFraction { get; }

        /// <summary>The smallest digit height of an Ice, Plank, Pipe or Door count, in world units.</summary>
        public float MinHeight { get; }

        /// <summary>The Level Editor warns about a Hard Pixel whose digits would be shorter than this, in world units.</summary>
        public float HardPixelWarnMinHeight { get; }

        /// <summary>The number font's widest digit advance as a multiple of the digit height.</summary>
        public float DigitAdvancePerHeight { get; }

        /// <summary>How tall the digits are drawn, overshoot included, as a multiple of the digit height.</summary>
        public float DigitInkHeightPerHeight { get; }

        /// <summary>How far the count outline reaches past the digits on each side, as a multiple of the digit height.</summary>
        public float OutlinePerHeight { get; }

        /// <summary>World size of the Board's longer side; every Board keeps it (D61).</summary>
        public float BoardWorldSize { get; }

        /// <summary>How much narrower and shorter than its Cells a Hard Pixel or Pipe is drawn, in Cells.</summary>
        public float InsetCells { get; }

        /// <summary>A Door bar's thickness in Cells, above its world floor.</summary>
        public float DoorBarCellFraction { get; }

        /// <summary>A Door bar's smallest thickness, in world units.</summary>
        public float DoorBarMinWorldThickness { get; }

        /// <summary>A Door housing's side as a multiple of the bar's thickness.</summary>
        public float DoorHousingBarScale { get; }

        /// <summary>Share of a Door housing's side its count may take both ways (its round face).</summary>
        public float DoorHousingFaceFraction { get; }

        /// <summary>
        /// The count ceiling (Module 30): a count is never taller than the same digits on an element of this many
        /// Cells square, of the same type, on the same Board. The Door uses the Ice, Plank and Pipe box.
        /// </summary>
        public int MaxElementCells { get; }

        /// <summary>World size of one Cell of a <paramref name="boardWidth"/> x <paramref name="boardHeight"/> Board.</summary>
        public float CellSize(int boardWidth, int boardHeight) =>
            BoardWorldSize / Math.Max(1, Math.Max(boardWidth, boardHeight));

        /// <summary>The count box's share of the element's width for <paramref name="type"/>.</summary>
        public float WidthFractionFor(ElementType type) => type == ElementType.HardPixel ? HardPixelWidthFraction : WidthFraction;

        /// <summary>The count box's share of the element's height for <paramref name="type"/>.</summary>
        public float HeightFractionFor(ElementType type) => type == ElementType.HardPixel ? HardPixelHeightFraction : HeightFraction;

        /// <summary>How much smaller than its Cells <paramref name="type"/> is drawn, so its count box is too.</summary>
        public float InsetFor(ElementType type) => type == ElementType.HardPixel || type == ElementType.Pipe ? InsetCells : 0f;

        /// <summary>
        /// The count's height, per unit of digit height, that must fit the box of <paramref name="type"/>: a Hard
        /// Pixel's count is fitted with its drawn digits and outline (it has no floor and stays inside its element),
        /// the others by the digit height alone (Module 28).
        /// </summary>
        public float TextHeightPerHeight(ElementType type) =>
            type == ElementType.HardPixel ? DigitInkHeightPerHeight + 2f * OutlinePerHeight : 1f;

        /// <summary>The count's width, per unit of digit height, for <paramref name="digits"/> digits on <paramref name="type"/>.</summary>
        public float TextWidthPerHeight(ElementType type, int digits)
        {
            var advance = Math.Max(1, digits) * DigitAdvancePerHeight;
            return type == ElementType.HardPixel ? advance + 2f * OutlinePerHeight : advance;
        }

        /// <summary>The smallest digit height the view draws for <paramref name="type"/>: none for a Hard Pixel.</summary>
        public float FloorFor(ElementType type) => type == ElementType.HardPixel ? 0f : MinHeight;

        /// <summary>Below this digit height the Level Editor warns about <paramref name="type"/>'s count.</summary>
        public float WarnMinFor(ElementType type) => type == ElementType.HardPixel ? HardPixelWarnMinHeight : MinHeight;

        /// <summary>
        /// Digit height the count of a <paramref name="type"/> of <paramref name="widthCells"/> x
        /// <paramref name="heightCells"/> Cells of <paramref name="cellSize"/> would get from its box alone,
        /// without the floor.
        /// </summary>
        public float FittedHeight(ElementType type, int widthCells, int heightCells, int digits, float cellSize)
        {
            var inset = InsetFor(type);
            var byHeight = HeightFractionFor(type) * (heightCells - inset) * cellSize / TextHeightPerHeight(type);
            var byWidth = WidthFractionFor(type) * (widthCells - inset) * cellSize / TextWidthPerHeight(type, digits);
            return Math.Max(0f, Math.Min(byHeight, byWidth));
        }

        /// <summary>
        /// The tallest a count of <paramref name="digits"/> digits on <paramref name="type"/> may be on Cells of
        /// <paramref name="cellSize"/>: its fit on a <see cref="MaxElementCells"/>-Cell square of that type.
        /// </summary>
        public float CeilingHeight(ElementType type, int digits, float cellSize) =>
            FittedHeight(type, MaxElementCells, MaxElementCells, digits, cellSize);

        /// <summary>The box fit capped by the ceiling, before the floor: the size the count's own box allows on this Board.</summary>
        public float ShownFit(ElementType type, int widthCells, int heightCells, int digits, float cellSize) =>
            Math.Min(FittedHeight(type, widthCells, heightCells, digits, cellSize), CeilingHeight(type, digits, cellSize));

        /// <summary>The digit height the view draws: the box fit, no taller than the ceiling, never below the type's floor.</summary>
        public float Height(ElementType type, int widthCells, int heightCells, int digits, float cellSize) =>
            Math.Max(ShownFit(type, widthCells, heightCells, digits, cellSize), FloorFor(type));

        /// <summary>
        /// True when the count is too small for the type's threshold, so the Level Editor warns: for Ice, Plank and
        /// Pipe the floor then sets the size and the count outgrows its box (Module 28 second follow-up); a Hard
        /// Pixel's count is drawn smaller than <see cref="HardPixelWarnMinHeight"/> (third follow-up).
        /// </summary>
        public bool FloorDecides(ElementType type, int widthCells, int heightCells, int digits, float cellSize) =>
            ShownFit(type, widthCells, heightCells, digits, cellSize) < WarnMinFor(type) * (1f - Tolerance);

        /// <summary>Fewest Cells across a <paramref name="type"/> needs so a count of <paramref name="digits"/> digits does not warn.</summary>
        public int MinCellsWide(ElementType type, float cellSize, int digits) =>
            CellsFor(WarnMinFor(type) * TextWidthPerHeight(type, digits) / WidthFractionFor(type), cellSize, InsetFor(type));

        /// <summary>Fewest Cells down a <paramref name="type"/> needs so its count does not warn.</summary>
        public int MinCellsTall(ElementType type, float cellSize) =>
            CellsFor(WarnMinFor(type) * TextHeightPerHeight(type) / HeightFractionFor(type), cellSize, InsetFor(type));

        /// <summary>A Door bar's thickness, in world units, on Cells of <paramref name="cellSize"/>.</summary>
        public float DoorBarThickness(float cellSize) => Math.Max(DoorBarCellFraction * cellSize, DoorBarMinWorldThickness);

        /// <summary>A Door housing's side, in world units, on Cells of <paramref name="cellSize"/>.</summary>
        public float DoorHousingSide(float cellSize) => DoorHousingBarScale * DoorBarThickness(cellSize);

        /// <summary>
        /// Digit height of a Door count of <paramref name="digits"/> digits on its housing's face, without the
        /// floor and no taller than the ceiling of the Ice, Plank and Pipe box; below <see cref="MinHeight"/> the
        /// count is hidden.
        /// </summary>
        public float DoorCountHeight(float cellSize, int digits)
        {
            var face = DoorHousingFaceFraction * DoorHousingSide(cellSize);
            var onFace = ElementMarks.CountHeight(face, face, digits, DigitAdvancePerHeight, 1f, 1f, 0f);
            return Math.Min(onFace, CeilingHeight(ElementType.Pipe, digits, cellSize));
        }

        /// <summary>True when a Door count of <paramref name="digits"/> digits is shown on Cells of <paramref name="cellSize"/>.</summary>
        public bool IsDoorCountShown(float cellSize, int digits) => DoorCountHeight(cellSize, digits) >= MinHeight * (1f - Tolerance);

        private static int CellsFor(float length, float cellSize, float inset) =>
            Math.Max(1, (int)Math.Ceiling(length / cellSize + inset - Tolerance));
    }
}
