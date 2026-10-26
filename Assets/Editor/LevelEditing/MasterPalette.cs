using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// The project-wide list of colors levels pick from, kept as hand-editable
    /// data in <see cref="DefaultPath"/>. Entries follow the level palette rules
    /// (non-empty unique name, unique one-character symbol that is not '.' or
    /// whitespace, hex #RRGGBB) and, because a click selects by hex, unique
    /// hexes. Loading never throws: a missing or malformed file is an error
    /// message, so the window keeps working with an empty master palette.
    /// </summary>
    public static class MasterPalette
    {
        /// <summary>Project-relative path of the master palette file.</summary>
        public const string DefaultPath = "Assets/Editor/LevelEditing/MasterPalette.json";

        /// <summary>Name of the master color a new draft starts with first.</summary>
        public const string StarterName1 = "pink";

        /// <summary>Name of the master color a new draft starts with second.</summary>
        public const string StarterName2 = "cyan";

        private const char EmptySymbol = '.';

        /// <summary>Reads and parses the file at <paramref name="path"/>; a missing or unreadable file is an error.</summary>
        public static MasterPaletteResult Load(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return MasterPaletteResult.Failure($"Master palette '{path}' not found.");
                }

                var result = Parse(File.ReadAllText(path));
                return result.Succeeded ? result : MasterPaletteResult.Failure($"Master palette '{path}': {result.Error}");
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return MasterPaletteResult.Failure($"Could not read master palette '{path}': {exception.Message}");
            }
        }

        /// <summary>Parses master palette JSON text; malformed text or an entry breaking the rules is an error naming it.</summary>
        public static MasterPaletteResult Parse(string json)
        {
            MasterPaletteDto dto;
            try
            {
                dto = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<MasterPaletteDto>(json);
            }
            catch (ArgumentException exception)
            {
                return MasterPaletteResult.Failure($"not valid JSON ({exception.Message}).");
            }

            if (dto?.colors == null)
            {
                return MasterPaletteResult.Failure("expected an object with a \"colors\" array.");
            }

            var colors = new List<DraftColor>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            var symbols = new HashSet<char>();
            var hexes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < dto.colors.Length; i++)
            {
                var entry = dto.colors[i];
                if (entry == null || string.IsNullOrEmpty(entry.name))
                {
                    return MasterPaletteResult.Failure($"entry {i} has no name.");
                }

                if (entry.symbol == null || entry.symbol.Length != 1 || entry.symbol[0] == EmptySymbol || char.IsWhiteSpace(entry.symbol[0]))
                {
                    return MasterPaletteResult.Failure($"'{entry.name}' needs a one-character symbol other than '{EmptySymbol}', got '{entry.symbol}'.");
                }

                if (!PaletteTools.TryParseHex(entry.hex, out _, out _, out _))
                {
                    return MasterPaletteResult.Failure($"'{entry.name}' has hex '{entry.hex}', expected #RRGGBB.");
                }

                var symbol = entry.symbol[0];
                if (!names.Add(entry.name))
                {
                    return MasterPaletteResult.Failure($"name '{entry.name}' appears twice.");
                }

                if (!symbols.Add(symbol))
                {
                    return MasterPaletteResult.Failure($"symbol '{symbol}' of '{entry.name}' is already used.");
                }

                if (!hexes.Add(entry.hex))
                {
                    return MasterPaletteResult.Failure($"hex {entry.hex} of '{entry.name}' is already used.");
                }

                colors.Add(new DraftColor(entry.name, symbol, entry.hex));
            }

            return MasterPaletteResult.Success(colors);
        }

        /// <summary>
        /// The starter colors for a new draft (<see cref="StarterName1"/>, then
        /// <see cref="StarterName2"/>), or null when <paramref name="colors"/> lacks either.
        /// </summary>
        public static IReadOnlyList<DraftColor> Starter(IReadOnlyList<DraftColor> colors)
        {
            if (colors == null)
            {
                return null;
            }

            DraftColor first = null;
            DraftColor second = null;
            foreach (var color in colors)
            {
                if (color.Name == StarterName1)
                {
                    first = color;
                }
                else if (color.Name == StarterName2)
                {
                    second = color;
                }
            }

            return first != null && second != null ? new[] { first, second } : null;
        }

        // JsonUtility needs public fields; the names are the JSON keys. The explicit null initialisers state that a
        // key missing from the file stays null (reported as an error above) and keep CS0649 quiet, since only
        // JsonUtility assigns these fields.
        [Serializable]
        private sealed class MasterPaletteDto
        {
            public MasterColorDto[] colors = null;
        }

        [Serializable]
        private sealed class MasterColorDto
        {
            public string name = null;
            public string symbol = null;
            public string hex = null;
        }
    }

    /// <summary>Outcome of loading the master palette: the colors in file order, or why there are none.</summary>
    public sealed class MasterPaletteResult
    {
        /// <summary>The colors; empty on failure.</summary>
        public IReadOnlyList<DraftColor> Colors { get; }

        /// <summary>Why loading failed; null on success.</summary>
        public string Error { get; }

        /// <summary>True when <see cref="Colors"/> holds the file's entries.</summary>
        public bool Succeeded => Error == null;

        private MasterPaletteResult(IReadOnlyList<DraftColor> colors, string error)
        {
            Colors = colors;
            Error = error;
        }

        internal static MasterPaletteResult Success(List<DraftColor> colors) => new MasterPaletteResult(colors.AsReadOnly(), null);

        internal static MasterPaletteResult Failure(string error) => new MasterPaletteResult(Array.AsReadOnly(new DraftColor[0]), error);
    }
}
