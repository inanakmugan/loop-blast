using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Queue slide rule (Module 22, R4 in Module 30), as pure functions so
    /// it can be tested: on QueueChanged every entry of the column at the
    /// event's FirstMovedRow or behind it moved up, and each one on screen
    /// slides from where it is drawn now to its new cell. Starting from the
    /// drawn place, not from the previous cell, keeps two changes of one column
    /// in one tick a single smooth slide.
    /// </summary>
    public static class QueueSlides
    {
        /// <summary>
        /// True when the entry now at <paramref name="row"/> slides: it is at or behind
        /// <paramref name="firstMovedRow"/>, it is on screen, and no Shuffle lerp is moving it.
        /// </summary>
        public static bool Moves(int row, int firstMovedRow, bool isShown, bool isLerping) =>
            row >= firstMovedRow && isShown && !isLerping;

        /// <summary>The slide's starting offset from <paramref name="newCell"/>: where the entry is drawn now, relative to its new cell.</summary>
        public static Vector2 Offset(Vector2 drawnAt, Vector2 newCell) => drawnAt - newCell;
    }
}
