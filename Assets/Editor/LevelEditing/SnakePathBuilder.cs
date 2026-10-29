using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Builds a Snake's path while the Element tool drags on the canvas (Module
    /// 17), so the window can preview it and create it as one undo step on
    /// release. The press Cell is the nest; every Cell the cursor enters is
    /// reached in orthogonal steps from the last path Cell, a diagonal step
    /// inserting the horizontal step first, or the vertical one when that Cell is
    /// refused. Stepping onto the Cell before the last removes the last Cell
    /// (backtracking). A Cell off the board, already on the path or covered by an
    /// element is refused, and the walk stops there until the cursor moves on;
    /// Cubes are allowed, since creating the Snake clears them. Pure; it reads
    /// the draft and never changes it.
    /// </summary>
    public sealed class SnakePathBuilder
    {
        private readonly List<(int X, int Y)> path = new List<(int X, int Y)>();
        private LevelDraft draft;

        /// <summary>The path so far, from the nest (press Cell) to the current head; empty when the press was refused.</summary>
        public IReadOnlyList<(int X, int Y)> PathFromNest => path;

        /// <summary>
        /// Starts a path at <paramref name="nest"/> on <paramref name="target"/>.
        /// A refused press Cell leaves the path empty, and nothing is added later.
        /// </summary>
        public void Begin(LevelDraft target, (int X, int Y) nest)
        {
            draft = target ?? throw new ArgumentNullException(nameof(target));
            path.Clear();
            if (IsFree(nest))
            {
                path.Add(nest);
            }
        }

        /// <summary>The cursor entered <paramref name="cell"/>: walks the path toward it, one orthogonal step at a time.</summary>
        public void Add((int X, int Y) cell)
        {
            if (draft == null)
            {
                throw new InvalidOperationException("Add called without Begin.");
            }

            while (path.Count > 0 && path[path.Count - 1] != cell)
            {
                var last = path[path.Count - 1];
                var dx = Math.Sign(cell.X - last.X);
                var dy = Math.Sign(cell.Y - last.Y);
                var horizontal = (last.X + dx, last.Y);
                var vertical = (last.X, last.Y + dy);
                if (dx != 0 && TryStep(horizontal))
                {
                    continue;
                }

                if (dy != 0 && TryStep(vertical))
                {
                    continue;
                }

                // Both ways toward the cursor are refused: wait until it moves somewhere else.
                return;
            }
        }

        /// <summary>The path as a Snake stores it: head (release Cell) first, nest last.</summary>
        public IReadOnlyList<(int X, int Y)> PathHeadFirst()
        {
            var reversed = new List<(int X, int Y)>(path);
            reversed.Reverse();
            return reversed.AsReadOnly();
        }

        // Backtracks onto the Cell before the last, or appends a free Cell; false when the step is refused.
        private bool TryStep((int X, int Y) step)
        {
            if (path.Count >= 2 && path[path.Count - 2] == step)
            {
                path.RemoveAt(path.Count - 1);
                return true;
            }

            if (!IsFree(step) || path.Contains(step))
            {
                return false;
            }

            path.Add(step);
            return true;
        }

        private bool IsFree((int X, int Y) cell) => draft.IsInside(cell.X, cell.Y) && draft.ElementAt(cell.X, cell.Y) < 0;
    }
}
