using System;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One palette entry of a <see cref="LevelDraft"/>. Its index in the draft
    /// palette is its ColorId. Immutable, so a draft clone can share instances;
    /// the values are only checked when the draft is built or by
    /// <see cref="PaletteTools"/>.
    /// </summary>
    public sealed class DraftColor
    {
        /// <summary>Designer-facing name.</summary>
        public string Name { get; }

        /// <summary>Board-text symbol.</summary>
        public char Symbol { get; }

        /// <summary>Display color, "#RRGGBB".</summary>
        public string Hex { get; }

        /// <summary>Creates an entry; throws only for a null name or hex.</summary>
        public DraftColor(string name, char symbol, string hex)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Symbol = symbol;
            Hex = hex ?? throw new ArgumentNullException(nameof(hex));
        }

        /// <summary>A copy with another name.</summary>
        public DraftColor WithName(string name) => new DraftColor(name, Symbol, Hex);

        /// <summary>A copy with another symbol.</summary>
        public DraftColor WithSymbol(char symbol) => new DraftColor(Name, symbol, Hex);

        /// <summary>A copy with another hex.</summary>
        public DraftColor WithHex(string hex) => new DraftColor(Name, Symbol, hex);

        /// <summary>True when name, symbol and hex are equal (hex compared ordinally).</summary>
        public bool ContentEquals(DraftColor other) =>
            other != null && Name == other.Name && Symbol == other.Symbol && Hex == other.Hex;
    }
}
