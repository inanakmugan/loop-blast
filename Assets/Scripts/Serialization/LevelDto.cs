using System;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// JSON shape of one level file. Field order is the file's key order.
    /// No logic; LevelMapper converts to and from the Core model.
    /// </summary>
    [Serializable]
    public sealed class LevelDto
    {
        /// <summary>Must equal LevelJson.FormatVersion.</summary>
        public int formatVersion;

        /// <summary>Level id, a-z, 0-9 and '_' only (e.g. "level_001").</summary>
        public string id;

        /// <summary>Display name; may be empty.</summary>
        public string name;

        /// <summary>Palette entries in id order.</summary>
        public PaletteEntryDto[] palette;

        /// <summary>The board picture.</summary>
        public BoardDto board;

        /// <summary>The starting Queue.</summary>
        public QueueDto queue;

        /// <summary>Tray total at the Gate.</summary>
        public int trayCount;

        /// <summary>Number of Slots.</summary>
        public int slotCount;

        /// <summary>
        /// Board Elements in id order. Absent, null or empty means none, and a
        /// level without elements is written without this key (LevelJson.Write).
        /// </summary>
        public ElementDto[] elements;

        /// <summary>
        /// Cells whose Cube is a Surprise Pixel (D39), row by row from the top,
        /// left to right. Absent, null or empty means none, and a level without
        /// them is written without this key (LevelJson.Write).
        /// </summary>
        public SurpriseCellDto[] surprise;
    }

    /// <summary>JSON shape of one Surprise Cell.</summary>
    [Serializable]
    public sealed class SurpriseCellDto
    {
        /// <summary>Board column, 0 is leftmost; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int x = LevelMapper.MissingValue;

        /// <summary>Board row, 0 is the top row; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int y = LevelMapper.MissingValue;
    }

    /// <summary>
    /// JSON shape of one Board Element. Later element types reuse these fields
    /// or add optional ones, so older files keep loading.
    /// </summary>
    [Serializable]
    public sealed class ElementDto
    {
        /// <summary>Element type name, e.g. "hardPixel" (LevelMapper.HardPixelTypeName) or "key".</summary>
        public string type;

        /// <summary>
        /// Palette index of the element's Color; LevelMapper.NoColor (-1) for a
        /// Key, Wall or Ice, ignored on read. A missing key reads as NoColor,
        /// which LevelMapper rejects for a type that needs a Color.
        /// </summary>
        public int color = LevelMapper.NoColor;

        /// <summary>Left column of the rectangle; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int x = LevelMapper.MissingValue;

        /// <summary>Top row of the rectangle; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int y = LevelMapper.MissingValue;

        /// <summary>Columns covered.</summary>
        public int width;

        /// <summary>Rows covered.</summary>
        public int height;

        /// <summary>Hits needed before the element is gone; a Pipe's capacity; an Ice Block's count; 0 for a Key, ignored on read.</summary>
        public int hitCount;

        /// <summary>
        /// A Door's housing end: true for the left or top end (D37). Absent means
        /// false and it is read only for Doors. A level without Doors is written
        /// without this key on any element (LevelJson.Write); a level with a Door
        /// writes it on every element, false for the other types.
        /// </summary>
        public bool housingAtStart;

        /// <summary>
        /// A Snake's path from head to nest (D44); the source of truth for a
        /// Snake, whose x, y, width, height and hitCount are written from it and
        /// ignored on read. Read only for Snakes. A level without Snakes is
        /// written without this key on any element (LevelJson.Write); a level
        /// with a Snake writes it on every element, empty for the other types.
        /// </summary>
        public PathCellDto[] path;

        /// <summary>
        /// A Pipe's colour chain in order (D47); absent, null or empty for a
        /// one-stage Pipe, which keeps its Color in color and its capacity in
        /// hitCount. When present it is the source of truth: color and hitCount
        /// are written from its first stage and its total and ignored on read.
        /// Read only for Pipes. A level without a chain is written without this
        /// key on any element (LevelJson.Write); a level with one writes the full
        /// shape, this key on every element, empty for all but chains.
        /// </summary>
        public PipeStageDto[] stages;
    }

    /// <summary>JSON shape of one stage of a Pipe's colour chain.</summary>
    [Serializable]
    public sealed class PipeStageDto
    {
        /// <summary>Palette index of the stage's Color; LevelMapper.NoColor when the key is missing (rejected on read).</summary>
        public int color = LevelMapper.NoColor;

        /// <summary>Refills the stage gives.</summary>
        public int capacity;
    }

    /// <summary>JSON shape of one Cell of a Snake's path.</summary>
    [Serializable]
    public sealed class PathCellDto
    {
        /// <summary>Board column, 0 is leftmost; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int x = LevelMapper.MissingValue;

        /// <summary>Board row, 0 is the top row; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int y = LevelMapper.MissingValue;
    }

    /// <summary>JSON shape of one palette entry.</summary>
    [Serializable]
    public sealed class PaletteEntryDto
    {
        /// <summary>Palette index, 0..n-1 in order; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int id = LevelMapper.MissingValue;

        /// <summary>Designer-facing color name, unique in the palette.</summary>
        public string name;

        /// <summary>Exactly one character; JsonUtility has no reliable char support.</summary>
        public string symbol;

        /// <summary>Display color as "#RRGGBB".</summary>
        public string hex;
    }

    /// <summary>JSON shape of the board: rows top to bottom, one symbol per cell, '.' for empty.</summary>
    [Serializable]
    public sealed class BoardDto
    {
        /// <summary>Number of columns; must equal the length of every row.</summary>
        public int width;

        /// <summary>Number of rows; must equal rows.Length.</summary>
        public int height;

        /// <summary>Board text rows, top to bottom, characters left to right.</summary>
        public string[] rows;
    }

    /// <summary>JSON shape of the queue.</summary>
    [Serializable]
    public sealed class QueueDto
    {
        /// <summary>Number of Queue columns, 1..4.</summary>
        public int columnCount;

        /// <summary>Queue cells, sorted by column, then row.</summary>
        public QueueCellDto[] cells;
    }

    /// <summary>JSON shape of one queue cell.</summary>
    [Serializable]
    public sealed class QueueCellDto
    {
        /// <summary>Queue column, 0 is leftmost; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int column = LevelMapper.MissingValue;

        /// <summary>Row within the column, 0 is the front row; LevelMapper.MissingValue when the key is missing (rejected on read).</summary>
        public int row = LevelMapper.MissingValue;

        /// <summary>
        /// Palette index of the Shooter's Color; LevelMapper.NoColor for a Hammer
        /// cell. A missing key reads as NoColor, which LevelMapper rejects for a
        /// Shooter.
        /// </summary>
        public int color = LevelMapper.NoColor;

        /// <summary>Starting Ammo of the Shooter.</summary>
        public int ammo;

        /// <summary>True for a Surprise Shooter.</summary>
        public bool hidden;

        /// <summary>Link group id, or LevelMapper.NoLinkId (-1) when unlinked; a missing key means unlinked (H2).</summary>
        public int linkId = LevelMapper.NoLinkId;

        /// <summary>
        /// True when a Lock covers the Shooter (MECHANICS 5.3). Absent means
        /// false; a level without Locks is written without this key on any cell
        /// (LevelJson.Write), a level with Locks writes it on every cell.
        /// </summary>
        public bool locked;

        /// <summary>
        /// A Shooter Tube's Shooters in the order they come out, the shown one
        /// first (D41, D45); absent, null or empty for an ordinary cell. When
        /// present it is the source of truth: color and ammo above are written
        /// from its first member and ignored on read, and hidden and locked
        /// apply to that first member. A level without Tubes is written
        /// without this key on any cell (LevelJson.Write); a level with a Tube
        /// writes it on every cell, empty for ordinary ones.
        /// </summary>
        public TubeMemberDto[] tube;

        /// <summary>
        /// True when the cell holds a Hammer (D56) instead of a Shooter: color is
        /// written as LevelMapper.NoColor and ammo as 0, and both are ignored on
        /// read; hidden, locked, linkId and tube are read so the validator can
        /// report them (HammerFlagsInvalid). Absent means false; a level without
        /// Hammers or a Plank is written without this key on any cell, a level
        /// with either writes the full shape, this key on every cell.
        /// </summary>
        public bool hammer;
    }

    /// <summary>
    /// JSON shape of one Shooter inside a Tube. The flags matter only for
    /// members after the first (the first takes the cell's hidden and locked,
    /// and the cell's hammer); a valid level sets none of them, so they are
    /// written only by a level where some later member has one (LevelJson.Write,
    /// L4), for the validator to report.
    /// </summary>
    [Serializable]
    public sealed class TubeMemberDto
    {
        /// <summary>Palette index of the Shooter's Color; LevelMapper.NoColor for a Hammer member or when the key is missing (rejected for a Shooter).</summary>
        public int color = LevelMapper.NoColor;

        /// <summary>Starting Ammo of the Shooter.</summary>
        public int ammo;

        /// <summary>True for a hidden later member (TubeHidden).</summary>
        public bool hidden;

        /// <summary>True for a Locked later member (TubeLocked).</summary>
        public bool locked;

        /// <summary>True for a later member that is a Hammer (HammerFlagsInvalid).</summary>
        public bool hammer;
    }
}
