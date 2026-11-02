using System;
using System.Collections.Generic;
using LoopBlast.Core;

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

            var surprise = new List<int>();
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    dto.cells[y * draft.Width + x] = draft[x, y];
                    if (draft.IsSurprise(x, y))
                    {
                        surprise.Add(y * draft.Width + x);
                    }
                }
            }

            dto.surprise = surprise.ToArray();

            for (var c = 0; c < draft.ColumnCount; c++)
            {
                var column = draft.Column(c);
                var shooters = new DraftShooterDto[column.Count];
                for (var r = 0; r < column.Count; r++)
                {
                    var shooter = column[r];
                    var tube = new DraftTubeMemberDto[shooter.TubeMembers.Count];
                    for (var k = 0; k < tube.Length; k++)
                    {
                        tube[k] = new DraftTubeMemberDto { color = shooter.TubeMembers[k].ColorIndex, ammo = shooter.TubeMembers[k].Ammo };
                    }

                    shooters[r] = new DraftShooterDto
                    {
                        color = shooter.ColorIndex,
                        ammo = shooter.Ammo,
                        hidden = shooter.Hidden,
                        hasLink = shooter.LinkId.HasValue,
                        link = shooter.LinkId ?? 0,
                        locked = shooter.IsLocked,
                        tube = tube,
                        hammer = shooter.IsHammer
                    };
                }

                dto.columns[c] = new DraftColumnDto { shooters = shooters };
            }

            dto.elements = new DraftElementDto[draft.Elements.Count];
            for (var i = 0; i < draft.Elements.Count; i++)
            {
                var element = draft.Elements[i];
                var path = new int[element.Path.Count * 2];
                for (var p = 0; p < element.Path.Count; p++)
                {
                    path[2 * p] = element.Path[p].X;
                    path[2 * p + 1] = element.Path[p].Y;
                }

                // Only a chain writes its stages; a one-stage Pipe is its color and hit count (D47).
                var stages = new int[element.IsPipe && element.Stages.Count > 1 ? element.Stages.Count * 2 : 0];
                for (var s = 0; s < stages.Length / 2; s++)
                {
                    stages[2 * s] = element.Stages[s].ColorIndex;
                    stages[2 * s + 1] = element.Stages[s].Capacity;
                }

                dto.elements[i] = new DraftElementDto
                {
                    type = (int)element.Type,
                    color = element.ColorIndex,
                    x = element.X,
                    y = element.Y,
                    width = element.Width,
                    height = element.Height,
                    hitCount = element.HitCount,
                    housingAtStart = element.HousingAtStart,
                    path = path,
                    stages = stages
                };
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

            var flags = new bool[dto.width, dto.height];
            foreach (var index in dto.surprise ?? Array.Empty<int>())
            {
                if (index < 0 || index >= dto.cells.Length)
                {
                    throw new FormatException($"Draft snapshot has Surprise cell index {index} outside the {dto.width}x{dto.height} board.");
                }

                flags[index % dto.width, index / dto.width] = true;
            }

            draft.ReplaceCells(grid, flags);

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

                    // Absent in snapshots written before Tubes existed.
                    var tube = new List<DraftTubeMember>();
                    foreach (var member in shooter.tube ?? Array.Empty<DraftTubeMemberDto>())
                    {
                        if (member == null)
                        {
                            throw new FormatException("Draft snapshot has an empty Tube member.");
                        }

                        tube.Add(new DraftTubeMember(member.color, member.ammo));
                    }

                    shooters.Add(new DraftShooter(
                        shooter.color, shooter.ammo, shooter.hidden, shooter.hasLink ? shooter.link : (int?)null, shooter.locked, tube, shooter.hammer));
                }

                draft.ColumnList.Add(shooters);
            }

            // Absent in snapshots written before elements existed.
            foreach (var element in dto.elements ?? Array.Empty<DraftElementDto>())
            {
                if (element == null)
                {
                    throw new FormatException("Draft snapshot has an empty element entry.");
                }

                if ((ElementType)element.type == ElementType.Snake)
                {
                    var flat = element.path ?? Array.Empty<int>();
                    if (flat.Length == 0 || flat.Length % 2 != 0)
                    {
                        throw new FormatException($"Draft snapshot has a Snake whose path holds {flat.Length} numbers; it needs x, y pairs.");
                    }

                    var path = new (int X, int Y)[flat.Length / 2];
                    for (var p = 0; p < path.Length; p++)
                    {
                        path[p] = (flat[2 * p], flat[2 * p + 1]);
                    }

                    draft.ElementList.Add(DraftElement.Snake(element.color, path));
                    continue;
                }

                if ((ElementType)element.type == ElementType.Pipe && element.stages != null && element.stages.Length > 0)
                {
                    if (element.stages.Length % 2 != 0)
                    {
                        throw new FormatException($"Draft snapshot has a Pipe whose stages hold {element.stages.Length} numbers; it needs color, capacity pairs.");
                    }

                    var stages = new DraftPipeStage[element.stages.Length / 2];
                    for (var s = 0; s < stages.Length; s++)
                    {
                        stages[s] = new DraftPipeStage(element.stages[2 * s], element.stages[2 * s + 1]);
                    }

                    draft.ElementList.Add(DraftElement.Pipe(element.x, element.y, element.width, element.height, stages));
                    continue;
                }

                draft.ElementList.Add(new DraftElement(
                    (ElementType)element.type, element.color, element.x, element.y, element.width, element.height, element.hitCount,
                    element.housingAtStart));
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

        /// <summary>Board Elements in id order.</summary>
        public DraftElementDto[] elements;

        /// <summary>Surprise Cells as indices y * width + x; absent (none) in snapshots written before Surprise Pixels existed.</summary>
        public int[] surprise;
    }

    /// <summary>One Board Element of a <see cref="DraftDto"/>.</summary>
    [Serializable]
    public sealed class DraftElementDto
    {
        /// <summary>ElementType as its integer value.</summary>
        public int type;

        /// <summary>Palette index; -1 for a Key or Wall.</summary>
        public int color;

        /// <summary>Left column.</summary>
        public int x;

        /// <summary>Top row.</summary>
        public int y;

        /// <summary>Columns covered.</summary>
        public int width;

        /// <summary>Rows covered.</summary>
        public int height;

        /// <summary>Hit count.</summary>
        public int hitCount;

        /// <summary>A Door's housing end; absent (false) in snapshots written before Doors existed.</summary>
        public bool housingAtStart;

        /// <summary>A Snake's path as x, y pairs, head first; empty for other types and absent in snapshots written before Snakes existed.</summary>
        public int[] path;

        /// <summary>A Pipe chain's stages as color, capacity pairs in order (D47); empty for other elements and one-stage Pipes, absent in snapshots written before chains existed.</summary>
        public int[] stages;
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

        /// <summary>Locked Shooter; absent (false) in snapshots written before Locks existed.</summary>
        public bool locked;

        /// <summary>A Tube's members, the shown one first; empty for an ordinary cell and absent in older snapshots.</summary>
        public DraftTubeMemberDto[] tube;

        /// <summary>A Hammer (D56); absent (false) in snapshots written before Hammers existed.</summary>
        public bool hammer;
    }

    /// <summary>One Shooter inside a Tube of a <see cref="DraftShooterDto"/>.</summary>
    [Serializable]
    public sealed class DraftTubeMemberDto
    {
        /// <summary>Palette index.</summary>
        public int color;

        /// <summary>Ammo.</summary>
        public int ammo;
    }
}
