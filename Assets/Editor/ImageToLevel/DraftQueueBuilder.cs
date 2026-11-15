using System;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.ImageToLevel;
using GeneratorProfile = LoopBlast.EditorTools.LevelEditing.QueueProfile;
using LoopProfile = LoopBlast.ImageToLevel.QueueProfile;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>
    /// The image-to-level loop's queue builder on the level editor's own
    /// QueueGenerator (unchanged rules): the converted Board goes into a
    /// LevelDraft, the generator splits each colour's Hit Demand, and the draft
    /// is built into a level exactly as the editor would, with the request's
    /// hidden percentage and linked pair count.
    /// </summary>
    public sealed class DraftQueueBuilder : IQueueBuilder
    {
        /// <inheritdoc />
        public QueueBuildResult Build(CubeBoard board, QueueRequest request)
        {
            if (board == null || request == null)
            {
                throw new ArgumentNullException(board == null ? nameof(board) : nameof(request));
            }

            var draft = ToDraft(board, request);
            var generated = QueueGenerator.Generate(
                draft, request.ColumnCount, ToGenerator(request.Profile), request.Seed, request.HiddenPercent, request.LinkCount);
            if (!generated.Succeeded)
            {
                return QueueBuildResult.Failure(generated.Error);
            }

            QueueTools.SetColumns(draft, generated.Columns);
            var build = draft.TryBuild();
            return build.Succeeded
                ? QueueBuildResult.Success(build.Level)
                : QueueBuildResult.Failure(string.Join(" ", build.Problems));
        }

        /// <summary>A draft with the Board's palette and Cubes, the request's id, name, Trays and Slots, and an empty Queue.</summary>
        public static LevelDraft ToDraft(CubeBoard board, QueueRequest request)
        {
            if (board == null || request == null)
            {
                throw new ArgumentNullException(board == null ? nameof(board) : nameof(request));
            }

            var draft = LevelDraft.NewEmpty(request.Id, board.Width, board.Height);
            draft.Name = request.Name;
            draft.TrayCount = request.TrayCount;
            draft.SlotCount = request.SlotCount;

            // The starter colours go first so the converted palette's names and symbols never clash with them.
            while (draft.Palette.Count > 0)
            {
                PaletteTools.Remove(draft, 0);
            }

            foreach (var color in board.Palette)
            {
                PaletteTools.Add(draft, color.Name, color.Symbol, color.Hex);
            }

            BoardTools.SetCells(draft, board.ToGrid());
            return draft;
        }

        private static GeneratorProfile ToGenerator(LoopProfile profile)
        {
            switch (profile)
            {
                case LoopProfile.Mixed:
                    return GeneratorProfile.Mixed;
                case LoopProfile.ManySmall:
                    return GeneratorProfile.ManySmall;
                case LoopProfile.FewLarge:
                    return GeneratorProfile.FewLarge;
                default:
                    throw new ArgumentOutOfRangeException(nameof(profile), profile, "Unknown queue profile.");
            }
        }
    }
}
