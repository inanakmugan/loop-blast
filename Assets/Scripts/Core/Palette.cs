using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// The ordered set of Colors a level uses. Entry ids are exactly 0..n-1 in
    /// order, so a <see cref="ColorId"/> doubles as a list index; names and
    /// symbols are unique so board text and editor labels are unambiguous.
    /// </summary>
    public sealed class Palette
    {
        private readonly Dictionary<char, PaletteEntry> bySymbol;

        /// <summary>Entries in id order.</summary>
        public IReadOnlyList<PaletteEntry> Entries { get; }

        /// <summary>Number of Colors.</summary>
        public int Count => Entries.Count;

        /// <summary>The entry for <paramref name="id"/>; throws if the id is not in this palette.</summary>
        public PaletteEntry this[ColorId id]
        {
            get
            {
                if (id.Value >= Entries.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(id), id, $"{id} is not in a palette of {Entries.Count} entries.");
                }

                return Entries[id.Value];
            }
        }

        /// <summary>
        /// Creates a palette from entries listed in id order. Throws
        /// ArgumentException on a null entry, a duplicate id, name or symbol, or
        /// ids that are not exactly 0..n-1 in order.
        /// </summary>
        public Palette(IReadOnlyList<PaletteEntry> entries)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            var copy = new PaletteEntry[entries.Count];
            var ids = new HashSet<ColorId>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            bySymbol = new Dictionary<char, PaletteEntry>();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null)
                {
                    throw new ArgumentException($"Palette entry at index {i} is null.", nameof(entries));
                }

                if (!ids.Add(entry.Id))
                {
                    throw new ArgumentException($"Duplicate palette id {entry.Id} ('{entry.Name}').", nameof(entries));
                }

                if (entry.Id.Value != i)
                {
                    throw new ArgumentException(
                        $"Palette entry '{entry.Name}' at index {i} has id {entry.Id}; ids must be 0..n-1 in order.",
                        nameof(entries));
                }

                if (!names.Add(entry.Name))
                {
                    throw new ArgumentException($"Duplicate palette name '{entry.Name}' at {entry.Id}.", nameof(entries));
                }

                if (bySymbol.ContainsKey(entry.Symbol))
                {
                    throw new ArgumentException(
                        $"Duplicate palette symbol '{entry.Symbol}' at {entry.Id} ('{entry.Name}').", nameof(entries));
                }

                bySymbol.Add(entry.Symbol, entry);
                copy[i] = entry;
            }

            Entries = Array.AsReadOnly(copy);
        }

        /// <summary>Looks up the entry that board text writes as <paramref name="symbol"/>.</summary>
        public bool TryGetBySymbol(char symbol, out PaletteEntry entry) => bySymbol.TryGetValue(symbol, out entry);
    }
}
