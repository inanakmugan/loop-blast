using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Palette operations for <see cref="DraftEditor.Apply"/>. Names and symbols
    /// stay unique, symbols are never the empty-cell symbol, hex is "#RRGGBB";
    /// a violation throws ArgumentException so the step rolls back. Removing or
    /// moving an entry renumbers every board cell and Shooter, so ColorIds stay
    /// palette indices.
    /// </summary>
    public static class PaletteTools
    {
        private const int HexLength = 7;

        /// <summary>Appends a Color.</summary>
        public static void Add(LevelDraft draft, string name, char symbol, string hex)
        {
            RequireDraft(draft);
            RequireName(draft, name, -1);
            RequireSymbol(draft, symbol, -1);
            RequireHex(hex);
            draft.PaletteList.Add(new DraftColor(name, symbol, hex));
        }

        /// <summary>Renames entry <paramref name="index"/>.</summary>
        public static void Rename(LevelDraft draft, int index, string name)
        {
            RequireIndex(draft, index);
            RequireName(draft, name, index);
            draft.PaletteList[index] = draft.PaletteList[index].WithName(name);
        }

        /// <summary>Changes the display color of entry <paramref name="index"/>.</summary>
        public static void SetHex(LevelDraft draft, int index, string hex)
        {
            RequireIndex(draft, index);
            RequireHex(hex);
            draft.PaletteList[index] = draft.PaletteList[index].WithHex(hex);
        }

        /// <summary>Changes the board-text symbol of entry <paramref name="index"/>.</summary>
        public static void SetSymbol(LevelDraft draft, int index, char symbol)
        {
            RequireIndex(draft, index);
            RequireSymbol(draft, symbol, index);
            draft.PaletteList[index] = draft.PaletteList[index].WithSymbol(symbol);
        }

        /// <summary>
        /// Removes entry <paramref name="index"/> and shifts every higher index down
        /// by one in board, elements and queue. Throws InvalidOperationException,
        /// with the counts, while any board cell, element or Shooter still uses it.
        /// </summary>
        public static void Remove(LevelDraft draft, int index)
        {
            RequireIndex(draft, index);
            var cellsUsing = 0;
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    if (draft[x, y] == index)
                    {
                        cellsUsing++;
                    }
                }
            }

            var shootersUsing = 0;
            foreach (var column in draft.ColumnList)
            {
                foreach (var shooter in column)
                {
                    if (shooter.ColorIndex == index)
                    {
                        shootersUsing++;
                    }

                    // Member 0 of a Tube is the cell's own Shooter, counted above.
                    for (var k = 1; k < shooter.TubeMembers.Count; k++)
                    {
                        if (shooter.TubeMembers[k].ColorIndex == index)
                        {
                            shootersUsing++;
                        }
                    }
                }
            }

            var elementsUsing = 0;
            foreach (var element in draft.Elements)
            {
                if (element.ColorIndex == index)
                {
                    elementsUsing++;
                }
            }

            if (cellsUsing > 0 || shootersUsing > 0 || elementsUsing > 0)
            {
                throw new InvalidOperationException(
                    $"Color '{draft.Palette[index].Name}' is used by {cellsUsing} board cells, {elementsUsing} elements and {shootersUsing} Shooters; clear them before removing it.");
            }

            draft.PaletteList.RemoveAt(index);
            var map = new int[draft.Palette.Count + 1];
            for (var i = 0; i < map.Length; i++)
            {
                map[i] = i < index ? i : i - 1;
            }

            Renumber(draft, map);
        }

        /// <summary>Moves entry <paramref name="index"/> to <paramref name="newIndex"/>, renumbering board, elements and queue.</summary>
        public static void Move(LevelDraft draft, int index, int newIndex)
        {
            RequireIndex(draft, index);
            RequireIndex(draft, newIndex);
            var order = new List<int>();
            for (var i = 0; i < draft.Palette.Count; i++)
            {
                order.Add(i);
            }

            order.RemoveAt(index);
            order.Insert(newIndex, index);
            var entry = draft.PaletteList[index];
            draft.PaletteList.RemoveAt(index);
            draft.PaletteList.Insert(newIndex, entry);

            var map = new int[order.Count];
            for (var position = 0; position < order.Count; position++)
            {
                map[order[position]] = position;
            }

            Renumber(draft, map);
        }

        /// <summary>Parses "#RRGGBB" (either case); false for anything else.</summary>
        public static bool TryParseHex(string hex, out byte r, out byte g, out byte b)
        {
            r = g = b = 0;
            if (hex == null || hex.Length != HexLength || hex[0] != '#')
            {
                return false;
            }

            if (!int.TryParse(hex.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
            {
                return false;
            }

            r = (byte)(value >> 16);
            g = (byte)(value >> 8);
            b = (byte)value;
            return true;
        }

        /// <summary>Formats a color as "#RRGGBB" in upper case.</summary>
        public static string FormatHex(byte r, byte g, byte b) =>
            string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", r, g, b);

        // map[old index] = new index, applied to every board cell, element and Shooter.
        private static void Renumber(LevelDraft draft, int[] map)
        {
            var elements = draft.ElementList;
            for (var i = 0; i < elements.Count; i++)
            {
                var color = elements[i].ColorIndex;
                if (color >= 0 && color < map.Length)
                {
                    elements[i] = elements[i].WithColor(map[color]);
                }
            }

            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    var value = draft[x, y];
                    if (value >= 0 && value < map.Length)
                    {
                        draft.SetCell(x, y, map[value]);
                    }
                }
            }

            foreach (var column in draft.ColumnList)
            {
                for (var r = 0; r < column.Count; r++)
                {
                    var shooter = column[r];
                    if (shooter.IsTube)
                    {
                        var members = new DraftTubeMember[shooter.TubeMembers.Count];
                        for (var k = 0; k < members.Length; k++)
                        {
                            var member = shooter.TubeMembers[k];
                            members[k] = member.ColorIndex >= 0 && member.ColorIndex < map.Length ? member.WithColor(map[member.ColorIndex]) : member;
                        }

                        column[r] = shooter.WithTube(members);
                        continue;
                    }

                    var color = shooter.ColorIndex;
                    if (color >= 0 && color < map.Length)
                    {
                        column[r] = shooter.WithColor(map[color]);
                    }
                }
            }
        }

        private static void RequireDraft(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }
        }

        private static void RequireIndex(LevelDraft draft, int index)
        {
            RequireDraft(draft);
            if (index < 0 || index >= draft.Palette.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Palette has entries 0..{draft.Palette.Count - 1}.");
            }
        }

        private static void RequireName(LevelDraft draft, string name, int ownIndex)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("Color name must not be empty.", nameof(name));
            }

            for (var i = 0; i < draft.Palette.Count; i++)
            {
                if (i != ownIndex && string.Equals(draft.Palette[i].Name, name, StringComparison.Ordinal))
                {
                    throw new ArgumentException($"Color name '{name}' is already used by entry {i}.", nameof(name));
                }
            }
        }

        private static void RequireSymbol(LevelDraft draft, char symbol, int ownIndex)
        {
            if (symbol == Board.EmptySymbol || char.IsWhiteSpace(symbol))
            {
                throw new ArgumentException($"Symbol '{symbol}' is reserved for empty cells or is whitespace.", nameof(symbol));
            }

            for (var i = 0; i < draft.Palette.Count; i++)
            {
                if (i != ownIndex && draft.Palette[i].Symbol == symbol)
                {
                    throw new ArgumentException($"Symbol '{symbol}' is already used by '{draft.Palette[i].Name}'.", nameof(symbol));
                }
            }
        }

        private static void RequireHex(string hex)
        {
            if (!TryParseHex(hex, out _, out _, out _))
            {
                throw new ArgumentException($"Hex '{hex}' is not of the form #RRGGBB.", nameof(hex));
            }
        }
    }
}
