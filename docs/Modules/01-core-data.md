# Module 01 - Core Data

Phase 1 of docs/ROADMAP.md. The immutable level model, its validator,
the JSON file format, and the Level 1 reference data. No simulation.

## Responsibility

Define what a level is, in pure C#, so that Phase 2 can simulate it and
Phase 5 can edit it. Guarantee the invariants of docs/MECHANICS.md
section 2 at load time, never at play time.

## Out of scope

No movement, firing, trays, slots or phases (Phase 2). No policies
(Phase 3). No MonoBehaviours, no Editor windows (Phases 4-5). No level
other than Level 1.

## Files to create

Assets/Scripts/Core/
- ColorId.cs
- PaletteEntry.cs
- Palette.cs
- Board.cs
- ShooterDef.cs
- QueueCell.cs
- QueueLayout.cs
- LevelData.cs
- LevelValidator.cs
- ValidationError.cs

Assets/Scripts/Serialization/
- LevelDto.cs (all DTO classes in one file: LevelDto, PaletteEntryDto,
  BoardDto, QueueDto, QueueCellDto)
- LevelJson.cs
- LevelMapper.cs

Assets/Resources/Levels/
- level_001.json

Assets/Tests/
- ColorIdTests.cs
- PaletteTests.cs
- BoardTests.cs
- QueueLayoutTests.cs
- LevelValidatorTests.cs
- LevelJsonTests.cs
- LevelMapperTests.cs
- ReferenceLevelTests.cs
- LevelBuilder.cs (test helper, not a test class)

Delete nothing from Module 00 except: none. Markers stay until their
assemblies get real types (Solver, Meta, Platform are untouched here).

## Core types

All types are in namespace LoopBlast.Core, immutable, engine-free, with
XML docs per docs/CONVENTIONS.md. Public collections are IReadOnlyList
or IReadOnlyDictionary. Constructors validate structure (null, ranges,
duplicates) and throw ArgumentException naming the offending element;
they do not enforce the gameplay invariants, LevelValidator does.

### ColorId

`public readonly struct ColorId : IEquatable<ColorId>` wrapping `int
Value` (0-based index into the Palette). Equality, hash, ==, !=,
ToString as `Color{Value}`. Negative values throw.

### PaletteEntry

`public sealed class PaletteEntry`: `ColorId Id`, `string Name`
(non-empty), `char Symbol` (the one-character code used in board text,
not '.' and not whitespace), `string Hex` (`#RRGGBB`, validated by
format only).

### Palette

`public sealed class Palette`: ordered `IReadOnlyList<PaletteEntry>
Entries`; constructor rejects duplicate Ids, Names or Symbols and
requires Ids to be exactly 0..n-1 in order. `PaletteEntry this[ColorId]`,
`bool TryGetBySymbol(char, out PaletteEntry)`, `int Count`.

### Board

`public sealed class Board`: `int Width`, `int Height`, `ColorId?
this[Coord]` and `ColorId? this[int x, int y]` (null = empty cell), `int
TotalCubeCount`, `int CubeCount(ColorId)`, `IEnumerable<Coord> Cells` (all
coords), `bool IsInside(Coord)`. Coordinates: x is the column from the
left, y is the row from the top; (0,0) is the top-left cell. Width and
Height are >= 1. Construct from `ColorId?[,]` indexed `[x, y]` (copied,
never shared) or from text rows plus a
Palette via the static factory `Board.FromRows(IReadOnlyList<string>
rows, Palette palette)`; rows must all have the same length, symbols
must exist in the palette, '.' is empty. Out-of-range indexer access
throws.

### ShooterDef

`public readonly struct ShooterDef`: `ColorId Color`, `int Ammo` (> 0),
`bool Hidden`. `int? LinkId` is NOT here; links are a property of queue
cells, see QueueCell.

### QueueCell

`public readonly struct QueueCell`: `int Column`, `int Row` (0 = front),
`ShooterDef Shooter`, `int? LinkId`. Negative Column/Row throw.

### QueueLayout

`public sealed class QueueLayout`: `int ColumnCount` (1..4),
`IReadOnlyList<QueueCell> Cells`, `int RowCount(int column)`, `QueueCell?
Get(int column, int row)`, `IReadOnlyList<QueueCell> FrontRow`,
`IReadOnlyDictionary<int, IReadOnlyList<QueueCell>> Links` (LinkId ->
member cells). Constructor rejects: duplicate (column,row), column >=
ColumnCount, a column whose rows are not contiguous from 0, a LinkId with
fewer than 2 members. Link geometry (horizontal / vertical / diagonal)
is a validator concern, not a constructor concern.

### LevelData

`public sealed class LevelData`: `string Id` (non-empty, `[a-z0-9_]+`),
`string Name` (non-null, may be empty), `Palette Palette`, `Board Board`,
`QueueLayout Queue`, `int TrayCount` (>= 1), `int SlotCount` (>= 1). The
constructor also throws ArgumentException, naming the cell or queue
position, if any board cube or shooter uses a ColorId outside the
Palette (structural, so not a validator code).

### ValidationError

`public sealed class ValidationError`: `string Code` (stable, e.g.
`AmmoMismatch`), `string Message` (human readable, names the element),
`ColorId? Color`, `Coord? Cell`, `int? Column`, `int? Row`, `int? LinkId`
(whichever apply). Error codes are `public const string` members of
LevelValidator; structural bounds (AmmoUnit = 10, tray and slot bounds
1..10, queue columns 1..4) are public consts on the owning type. They
are format limits, not tunables, so the no-magic-numbers rule is
satisfied by naming them once. ToString returns `Code: Message`.

### LevelValidator

`public static class LevelValidator` with `IReadOnlyList<ValidationError>
Validate(LevelData level)`. Returns an empty list for a valid level,
never throws for a well-formed LevelData. Rules and their codes:

- `AmmoMismatch`: per color, total queue ammo != cube count (I1). One
  error per offending color, message states both numbers.
- `CubeCountNotMultipleOf10`: per color, cube count % 10 != 0 (I1a).
- `AmmoNotMultipleOf10`: any shooter whose ammo % 10 != 0.
- `UnusedColor`: a palette color with zero cubes and zero shooters
  (warning-level but still an error here; the editor decides later).
- `EmptyBoard`: no cubes at all.
- `LinkNotChain`: a link whose members are not a single chain of cells
  where each consecutive pair is adjacent (horizontal, vertical or
  diagonal neighbours), i.e. the members cannot be ordered so that each
  touches the next.
- `LinkCrossesColumns`: unreachable after the QueueLayout constructor;
  the constant exists, no check is implemented.
- `TrayCountOutOfRange`: TrayCount < 1 or > 10. `SlotCountOutOfRange`:
  same bounds.

## Serialization (LoopBlast.Serialization)

JsonUtility is the serializer (no third-party packages). DTOs are plain
classes with public fields, `[Serializable]`, no logic, no nullable
fields (JsonUtility cannot represent null for value types; use sentinel
values documented below).

### File format

One file per level, `Assets/Resources/Levels/level_NNN.json`, written
in JsonUtility's own pretty-print layout (4-space indent, one field per
line) so that the round-trip test can compare text. The shape, shown
compactly here:

```
{
  "formatVersion": 1,
  "id": "level_001",
  "name": "First Picture",
  "palette": [
    { "id": 0, "name": "pink", "symbol": "P", "hex": "#F063B0" },
    { "id": 1, "name": "cyan", "symbol": "C", "hex": "#4FD8F0" }
  ],
  "board": {
    "width": 16,
    "height": 15,
    "rows": [ "PPPPPPPPCCCCCCCC", "..." ]
  },
  "queue": {
    "columnCount": 2,
    "cells": [
      { "column": 0, "row": 0, "color": 0, "ammo": 40, "hidden": false, "linkId": -1 }
    ]
  },
  "trayCount": 5,
  "slotCount": 5
}
```

- `symbol` is a one-character string in JSON (JsonUtility has no char
  support worth relying on; the DTO field is `string symbol`).
- `linkId` is -1 for "no link".
- `rows` are top to bottom; characters left to right; '.' is empty.
- `formatVersion` is checked on read; anything but 1 is an error.

### LevelJson

`public static class LevelJson`: `string Write(LevelDto dto)` (pretty
printed via JsonUtility.ToJson(dto, true)) and `LevelDto Read(string
json)`; Read throws `FormatException` on a missing or wrong
formatVersion or on JsonUtility failure.

### LevelMapper

`public static class LevelMapper`: `LevelData ToModel(LevelDto dto)` and
`LevelDto ToDto(LevelData level)`. ToModel converts sentinels to
nullables, builds Palette, Board (via Board.FromRows), QueueLayout and
LevelData; constructor exceptions propagate as-is (they already name the
element). ToDto is the exact inverse. ToModel does NOT run
LevelValidator; callers decide (Phase 2 runtime loader will).

## Level 1 reference data

`Assets/Resources/Levels/level_001.json`, from docs/MECHANICS.md section
11, id `level_001`, name `First Picture`. Palette: pink (P, #F063B0),
cyan (C, #4FD8F0); hex values are placeholders for the Runtime phase.

Board 16x15, rows top to bottom:

```
PPPPPPPPCCCCCCCC
PPPPPPPPCCCCCCCC
PPPPPPPPCCCCCCCC
PPPPPPP..CCCCCCC
PPPP........CCCC
PPPP........CCCC
PPPP........CCCC
PPPP........CCCC
PPPP........CCCC
PPPP........CCCC
PPPP........CCCC
PPPPPPP..CCCCCCC
PPPPPPPPCCCCCCCC
PPPPPPPPCCCCCCCC
PPPPPPPPCCCCCCCC
```

Pink 90 cubes, cyan 90 cubes. Queue, 2 columns, front row first:

- column 0: P40, C40, P10
- column 1: C40, P40, C10

No hidden shooters, no links. trayCount 5, slotCount 5. Cells are
listed column 0 rows 0..2 then column 1 rows 0..2. Write the JSON in
JsonUtility's layout; the round-trip test guards it.

## Tests

Edit Mode, NUnit, one class per production type, names
`Method_Condition_Expected`, Arrange-Act-Assert. `LevelBuilder` is a
fluent test helper that builds a valid small level (default: 6x10
board, color A in the left three columns and B in the right three, 30
cubes each; queue 3 columns x 2 rows of ammo-10 shooters, A B A over
B A B; 5 trays, 5 slots) and lets a test break one thing
(`.WithAmmo(column,row,ammo)`, `.WithCell(x,y,color)`, `.WithLink(...)`,
`.WithTrayCount(n)`) so validator tests read as one line of setup.

Required coverage:

- ColorId: equality, negative throws, ToString.
- Palette: duplicates (id, name, symbol) throw; ids must be 0..n-1;
  TryGetBySymbol.
- Board: FromRows with ragged rows throws; unknown symbol throws
  naming the symbol and position; CubeCount per color; empty cells;
  indexer out of range throws; the constructor copies its input array.
- QueueLayout: duplicate cell throws; non-contiguous rows throw; link
  with one member throws; FrontRow returns one cell per non-empty
  column in column order; Links groups members.
- LevelValidator: one test per error code, each proving the code is
  reported with the right element, plus `Validate_ValidLevel_NoErrors`.
  LinkNotChain, cells as (column,row): horizontal pair (0,0)-(1,0)
  passes; diagonal pair (0,0)-(1,1) passes; gap pair (0,0)-(2,0) fails;
  L-shaped triple (0,0),(1,0),(1,1) passes; triple (0,0),(2,0),(2,1)
  fails.
- LevelJson: Read of wrong formatVersion throws FormatException; Write
  then Read yields an equal DTO (field-by-field).
- LevelMapper: ToDto(ToModel(dto)) equals dto; sentinel -1 maps to null
  LinkId and back; a DTO with a bad symbol fails with the Board message.
- ReferenceLevelTests: load `level_001.json` from Resources (use
  `Resources.Load<TextAsset>("Levels/level_001")` - this test class may
  reference UnityEngine since Tests is not engine-free), map it,
  validate it: zero errors; assert 16x15, pink 90, cyan 90, queue totals
  90/90, 2 columns, front row P40 and C40; and assert that
  `LevelJson.Write(LevelMapper.ToDto(model))` equals the file text
  after normalising CRLF to LF and trimming trailing whitespace on both
  sides.

## Exit check (owner runs in the Editor)

1. Zero errors and warnings from Assets/Scripts and Assets/Tests.
2. Test Runner, Edit Mode, Run All: all green; expect roughly 45-60
   tests including the 8 from Module 00.
3. Open `Assets/Resources/Levels/level_001.json` in Rider: 15 rows, each
   16 characters, matches the spec.
4. Deliberate failure: edit one 'P' in level_001.json to '.', run
   ReferenceLevelTests, expect AmmoMismatch and
   CubeCountNotMultipleOf10 for pink; revert.

## Report format

Plain text, no tables: files created, public surface as C# signatures,
test count per class, deviations from this spec with reasons, and the
answer to the LinkCrossesColumns reachability question.
