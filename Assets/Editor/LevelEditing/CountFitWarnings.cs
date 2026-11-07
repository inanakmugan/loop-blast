using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// The Level Editor's readability warnings (Module 28 follow-ups), on the
    /// Cell size the game draws and with the same <see cref="CountFitRule"/>:
    /// a Pipe, Ice or Plank whose count the floor sizes (it then outgrows its
    /// element), or a Hard Pixel whose proportional count is shorter than the
    /// Hard Pixel warning threshold, with the smallest size that does not warn;
    /// a Door whose thick bar or housing covers a Cell that is not
    /// empty; a Door whose count is hidden at this Board size. Warnings only:
    /// the level still saves and plays.
    /// </summary>
    public static class CountFitWarnings
    {
        private const string DoesNotFit = "count does not fit at this board size; ";
        private const string NoSize = "no size fits on this board";

        /// <summary>The warning lines for <paramref name="draft"/>, in element order; empty when nothing needs a change.</summary>
        public static IReadOnlyList<string> For(LevelDraft draft, CountFitRule rule)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var lines = new List<string>();
            var cell = rule.CellSize(draft.Width, draft.Height);
            for (var i = 0; i < draft.Elements.Count; i++)
            {
                var element = draft.Elements[i];

                // A count's size is fixed by the digits it starts with (Module 28); a Pipe shows its total.
                var digits = ElementMarks.DigitCount(element.HitCount);
                if (element.Type == ElementType.Door)
                {
                    AddDoorLines(lines, draft, i, rule, cell, digits);
                    continue;
                }

                if (!HasCount(element.Type) || !rule.FloorDecides(element.Type, element.Width, element.Height, digits, cell))
                {
                    continue;
                }

                var advice = Advice(
                    element, rule.MinCellsWide(element.Type, cell, digits), rule.MinCellsTall(element.Type, cell),
                    draft.Width, draft.Height);
                lines.Add($"{Name(element.Type)} at ({element.X}, {element.Y}): {DoesNotFit}{advice}");
            }

            return lines;
        }

        /// <summary>True for the element types whose count is sized by their own Cells, which the designer chooses.</summary>
        public static bool HasCount(ElementType type) =>
            type == ElementType.HardPixel || type == ElementType.Pipe || type == ElementType.Ice || type == ElementType.Plank;

        // A Door's bar is thicker than its line and its housing about two Cells wide, both centred on the line: they
        // cover part of the Cells beside it and the Cell past the housing end. Parallel Doors are exempt (stacks are
        // intended, Level 82).
        private static void AddDoorLines(List<string> lines, LevelDraft draft, int index, CountFitRule rule, float cell, int digits)
        {
            var door = draft.Elements[index];
            var isHorizontal = IsHorizontal(door);
            var length = isHorizontal ? door.Width : door.Height;
            var isBusy = false;

            // Along the Door, on both sides; then the Cell past the housing end and the two beside it.
            for (var along = 0; along < length && !isBusy; along++)
            {
                isBusy = IsBusy(draft, index, door, isHorizontal, along, -1) || IsBusy(draft, index, door, isHorizontal, along, 1);
            }

            var pastHousing = door.HousingAtStart ? -1 : length;
            for (var across = -1; across <= 1 && !isBusy; across++)
            {
                isBusy = IsBusy(draft, index, door, isHorizontal, pastHousing, across);
            }

            var at = $"Door at ({door.X}, {door.Y}): ";
            if (isBusy)
            {
                lines.Add($"{at}keep the {(isHorizontal ? "row" : "column")} beside it empty; the bar covers part of it");
            }

            if (!rule.IsDoorCountShown(cell, digits))
            {
                lines.Add($"{at}count is hidden at this board size; the bar length shows progress");
            }
        }

        // The renderer's test: a Door wider than one Cell runs along a row.
        private static bool IsHorizontal(DraftElement door) => door.Width > 1;

        // The Cell `along` Cells down the Door's line and `across` Cells beside it holds a Cube or an element other
        // than this Door and Doors parallel to it.
        private static bool IsBusy(LevelDraft draft, int index, DraftElement door, bool isHorizontal, int along, int across)
        {
            var x = isHorizontal ? door.X + along : door.X + across;
            var y = isHorizontal ? door.Y + across : door.Y + along;
            if (!draft.IsInside(x, y))
            {
                return false;
            }

            var other = draft.ElementAt(x, y);
            if (other >= 0)
            {
                var element = draft.Elements[other];
                return other != index && !(element.Type == ElementType.Door && IsHorizontal(element) == isHorizontal);
            }

            return draft[x, y] != LevelDraft.EmptyCell;
        }

        private static string Advice(DraftElement element, int minWide, int minTall, int boardWidth, int boardHeight)
        {
            switch (element.Type)
            {
                case ElementType.Pipe:
                    var side = Math.Max(ElementRules.PipeMinSize, Math.Max(minWide, minTall));
                    if (side > ElementRules.PipeMaxSize)
                    {
                        return $"even {ElementRules.PipeMaxSize}x{ElementRules.PipeMaxSize} does not fit";
                    }

                    return Fits(side, side, boardWidth, boardHeight) ? $"use {side}x{side} or larger" : NoSize;

                case ElementType.HardPixel:
                    return HardPixelAdvice(element.Width, element.Height, minWide, minTall, boardWidth, boardHeight);

                default:
                    // Ice and Plank: grow only the sides that are too short.
                    var width = Math.Max(element.Width, minWide);
                    var height = Math.Max(element.Height, minTall);
                    return Fits(width, height, boardWidth, boardHeight) ? $"use {width}x{height} or larger" : NoSize;
            }
        }

        // The smallest square and, for a non-square Hard Pixel, its shape scaled up by a whole factor.
        private static string HardPixelAdvice(int width, int height, int minWide, int minTall, int boardWidth, int boardHeight)
        {
            var square = Math.Max(minWide, minTall);
            var squareText = Fits(square, square, boardWidth, boardHeight) ? $"use {square}x{square} or larger" : null;
            if (width == height)
            {
                return squareText ?? NoSize;
            }

            var factor = Math.Max(Math.Max(CeilingDivide(minWide, width), CeilingDivide(minTall, height)), 2);
            var aspectText = Fits(width * factor, height * factor, boardWidth, boardHeight)
                ? $"{width * factor}x{height * factor} at the same aspect"
                : null;
            if (squareText != null && aspectText != null)
            {
                return $"{squareText}, or {aspectText}";
            }

            return squareText ?? (aspectText != null ? "use " + aspectText : NoSize);
        }

        private static bool Fits(int width, int height, int boardWidth, int boardHeight) =>
            width <= boardWidth && height <= boardHeight;

        private static int CeilingDivide(int value, int divisor) => (value + divisor - 1) / divisor;

        private static string Name(ElementType type)
        {
            switch (type)
            {
                case ElementType.HardPixel:
                    return "Hard Pixel";
                case ElementType.Pipe:
                    return "Pipe";
                case ElementType.Ice:
                    return "Ice";
                default:
                    return "Plank";
            }
        }
    }
}
