using System.Collections.Generic;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Builds level editor drafts from text. Boards are rows of palette symbols
    /// ('.' empty) against a palette of A, B and C (indices 0, 1, 2); queues are
    /// one string per column such as "A10 ?B20 !C10 H" ('?' marks hidden, '!' Locked, "H" a Hammer).
    /// </summary>
    public static class DraftFixtures
    {
        public const int A = 0;
        public const int B = 1;
        public const int C = 2;

        /// <summary>A queue token that is a Hammer (D56).</summary>
        public const string HammerToken = "H";

        /// <summary>A draft with the given board, palette A B C and an empty single-column queue.</summary>
        public static LevelDraft Draft(params string[] rows)
        {
            var draft = LevelDraft.NewEmpty("test", 1, 1);
            PaletteTools.Add(draft, "color3", 'C', "#40C060");
            var grid = TextGrid.Import(string.Join("\n", rows), draft.Palette);
            Assert.IsTrue(grid.Succeeded, grid.Error);
            Assert.AreEqual(0, grid.Unknown.Count, "Fixture rows use a symbol outside A, B, C.");
            BoardTools.SetCells(draft, grid.ToGrid());
            return draft;
        }

        /// <summary>Replaces the queue of <paramref name="draft"/> with the given columns.</summary>
        public static LevelDraft WithQueue(this LevelDraft draft, params string[] columns)
        {
            var parsed = new List<IReadOnlyList<DraftShooter>>();
            foreach (var column in columns)
            {
                var shooters = new List<DraftShooter>();
                foreach (var token in column.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    if (token == HammerToken)
                    {
                        // A Hammer (D56), "H".
                        shooters.Add(DraftShooter.Hammer());
                        continue;
                    }

                    var members = token.Split(SimTestHelpers.TubeSeparator);
                    if (members.Length > 1)
                    {
                        // A Tube, "A10+B20": its members in order, the first shown.
                        var tube = new List<DraftTubeMember>();
                        foreach (var member in members)
                        {
                            tube.Add(new DraftTubeMember(member[0] - 'A', int.Parse(member.Substring(1))));
                        }

                        shooters.Add(new DraftShooter(0, 0, tubeMembers: tube));
                        continue;
                    }

                    var hidden = token[0] == '?';
                    var isLocked = token[0] == '!';
                    var symbolIndex = hidden || isLocked ? 1 : 0;
                    shooters.Add(new DraftShooter(token[symbolIndex] - 'A', int.Parse(token.Substring(symbolIndex + 1)), hidden, null, isLocked));
                }

                parsed.Add(shooters);
            }

            QueueTools.SetColumns(draft, parsed);
            return draft;
        }

        /// <summary>The board as text rows, for assertions.</summary>
        public static string[] Rows(LevelDraft draft) => TextGrid.Export(draft).Split('\n');

        /// <summary>A queue column as "A10 ?B20" tokens, with "#n" appended for a link id; a Tube is "A10+B20".</summary>
        public static string ColumnText(LevelDraft draft, int column)
        {
            var tokens = new List<string>();
            foreach (var shooter in draft.Column(column))
            {
                var token = shooter.IsHammer
                    ? (shooter.Hidden ? "?" : string.Empty) + (shooter.IsLocked ? "!" : string.Empty) + HammerToken
                    : (shooter.Hidden ? "?" : string.Empty) + (shooter.IsLocked ? "!" : string.Empty) + (char)('A' + shooter.ColorIndex) + shooter.Ammo;
                if (shooter.IsTube)
                {
                    var members = new List<string>();
                    foreach (var member in shooter.TubeMembers)
                    {
                        members.Add((char)('A' + member.ColorIndex) + member.Ammo.ToString());
                    }

                    // A one-member Tube (right after Make Tube) still reads as a Tube: "A10+".
                    token = (shooter.Hidden ? "?" : string.Empty) + (shooter.IsLocked ? "!" : string.Empty) +
                            string.Join(SimTestHelpers.TubeSeparator.ToString(), members) + (members.Count == 1 ? SimTestHelpers.TubeSeparator.ToString() : string.Empty);
                }

                if (shooter.LinkId.HasValue)
                {
                    token += "#" + shooter.LinkId.Value;
                }

                tokens.Add(token);
            }

            return string.Join(" ", tokens);
        }
    }
}
