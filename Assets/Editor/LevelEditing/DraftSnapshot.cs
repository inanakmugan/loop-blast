using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// A LevelDraft as plain serializable data, for keeping the editor's draft
    /// across a domain reload. Unlike the level file format it copies the draft
    /// as it is, so a half-finished or invalid draft (no queue, an invalid id, a
    /// cell outside the palette, a lone link member) comes back unchanged.
    /// </summary>
    public static class DraftSnapshot
    {
        /// <summary>Copies <paramref name="draft"/> into a DTO.</summary>
        public static DraftDto ToDto(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var dto = new DraftDto
            {
                id = draft.Id,
                name = draft.Name,
                trayCount = draft.TrayCount,
                slotCount = draft.SlotCount,
                width = draft.Width,
                height = draft.Height,
                palette = new DraftColorDto[draft.Palette.Count],
                cells = new int[draft.Width * draft.Height],
                columns = new DraftColumnDto[draft.ColumnCount]
            };

            for (var i = 0; i < draft.Palette.Count; i++)
            {
                var color = draft.Palette[i];
                dto.palette[i] = new DraftColorDto { name = color.Name, symbol = color.Symbol.ToString(), hex = color.Hex };
            }

            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    dto.cells[y * draft.Width + x] = draft[x, y];
                }
            }

            for (var c = 0; c < draft.ColumnCount; c++)
            {
                var column = draft.Column(c);
                var shooters = new DraftShooterDto[column.Count];
                for (var r = 0; r < column.Count; r++)
                {
                    var shooter = column[r];
                    shooters[r] = new DraftShooterDto
                    {
                        color = shooter.ColorIndex,
                        ammo = shooter.Ammo,
                        hidden = shooter.Hidden,
                        hasLink = shooter.LinkId.HasValue,
                        link = shooter.LinkId ?? 0
                    };
                }

                dto.columns[c] = new DraftColumnDto { shooters = shooters };
            }

            return dto;
        }

        /// <summary>
        /// Rebuilds the draft. Throws FormatException when the DTO is not
        /// self-consistent (missing parts, a size below 1x1, a grid that does not
        /// match the size, a symbol that is not one character).
        /// </summary>
        public static LevelDraft FromDto(DraftDto dto)
        {
            if (dto == null || dto.palette == null || dto.cells == null || dto.columns == null)
            {
                throw new FormatException("Draft snapshot is incomplete.");
            }

            if (dto.width < 1 || dto.height < 1 || dto.cells.Length != dto.width * dto.height)
            {
                throw new FormatException($"Draft snapshot has a {dto.width}x{dto.height} board but {dto.cells.Length} cells.");
            }

            var draft = LevelDraft.NewEmpty(dto.id ?? string.Empty, dto.width, dto.height);
            draft.Name = dto.name ?? string.Empty;
            draft.TrayCount = dto.trayCount;
            draft.SlotCount = dto.slotCount;

            draft.PaletteList.Clear();
            foreach (var color in dto.palette)
            {
                if (color == null || color.symbol == null || color.symbol.Length != 1)
                {
                    throw new FormatException("Draft snapshot has a palette entry without a one-character symbol.");
                }

                draft.PaletteList.Add(new DraftColor(color.name ?? string.Empty, color.symbol[0], color.hex ?? string.Empty));
            }

            var grid = new int[dto.width, dto.height];
            for (var y = 0; y < dto.height; y++)
            {
                for (var x = 0; x < dto.width; x++)
                {
                    grid[x, y] = dto.cells[y * dto.width + x];
                }
            }

            draft.ReplaceCells(grid);

            draft.ColumnList.Clear();
            foreach (var column in dto.columns)
            {
                var shooters = new List<DraftShooter>();
                foreach (var shooter in column?.shooters ?? Array.Empty<DraftShooterDto>())
                {
                    if (shooter == null)
                    {
                        throw new FormatException("Draft snapshot has an empty queue entry.");
                    }

                    shooters.Add(new DraftShooter(shooter.color, shooter.ammo, shooter.hidden, shooter.hasLink ? shooter.link : (int?)null));
                }

                draft.ColumnList.Add(shooters);
            }

            return draft;
        }
    }

    // JsonUtility needs public fields; the names are the JSON keys.

    /// <summary>A LevelDraft as serializable data; see <see cref="DraftSnapshot"/>.</summary>
    [Serializable]
    public sealed class DraftDto
    {
        /// <summary>Level id, possibly not yet a valid file name.</summary>
        public string id;

        /// <summary>Display name.</summary>
        public string name;

        /// <summary>Tray total.</summary>
        public int trayCount;

        /// <summary>Number of Slots.</summary>
        public int slotCount;

        /// <summary>Board columns.</summary>
        public int width;

        /// <summary>Board rows.</summary>
        public int height;

        /// <summary>Palette in ColorId order.</summary>
        public DraftColorDto[] palette;

        /// <summary>Board values row by row from the top, index y * width + x; -1 is empty.</summary>
        public int[] cells;

        /// <summary>Queue columns, left to right.</summary>
        public DraftColumnDto[] columns;
    }

    /// <summary>One palette entry of a <see cref="DraftDto"/>.</summary>
    [Serializable]
    public sealed class DraftColorDto
    {
        /// <summary>Palette name.</summary>
        public string name;

        /// <summary>One-character board symbol.</summary>
        public string symbol;

        /// <summary>Color as #RRGGBB (or whatever was typed, for a half-finished entry).</summary>
        public string hex;
    }

    /// <summary>One queue column of a <see cref="DraftDto"/>.</summary>
    [Serializable]
    public sealed class DraftColumnDto
    {
        /// <summary>Shooters, front first.</summary>
        public DraftShooterDto[] shooters;
    }

    /// <summary>One Shooter of a <see cref="DraftDto"/>.</summary>
    [Serializable]
    public sealed class DraftShooterDto
    {
        /// <summary>Palette index.</summary>
        public int color;

        /// <summary>Ammo.</summary>
        public int ammo;

        /// <summary>Hidden ("?") Shooter.</summary>
        public bool hidden;

        /// <summary>True when the Shooter belongs to a link group; JsonUtility has no nullable ints.</summary>
        public bool hasLink;

        /// <summary>The link group, meaningful only when <see cref="hasLink"/> is true.</summary>
        public int link;
    }
}
