using LoopBlast.Meta;
using LoopBlast.UI;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The five node images of the UI kit.</summary>
    public enum MapNodeImage
    {
        /// <summary>Yellow: the current Normal level.</summary>
        Current,

        /// <summary>Blue: a won Normal level.</summary>
        Won,

        /// <summary>Grey: a locked Normal level.</summary>
        Locked,

        /// <summary>Red: a Hard level in any state.</summary>
        Hard,

        /// <summary>Magenta: a Very Hard level in any state.</summary>
        VeryHard
    }

    /// <summary>
    /// What a map node shows in each state (Module 40, D74; the node images are <see cref="UiKitSet.NodeOf"/>): a won
    /// node a check, the others their number, dimmed on a locked node. A Hard or Very Hard level has its tier's image
    /// in every state (won too, with the check), and its label under the node. The current node carries the PLAY pill whatever its tier; its
    /// tier label moves below that pill. Pure functions, so they test without a scene.
    /// </summary>
    public static class MapNodeStyle
    {
        /// <summary>The image of a node in <paramref name="state"/> on a level of <paramref name="tier"/>.</summary>
        public static MapNodeImage ImageOf(MapNodeState state, DifficultyTier tier)
        {
            switch (tier)
            {
                case DifficultyTier.Hard:
                    return MapNodeImage.Hard;
                case DifficultyTier.VeryHard:
                    return MapNodeImage.VeryHard;
            }

            switch (state)
            {
                case MapNodeState.Won:
                    return MapNodeImage.Won;
                case MapNodeState.Locked:
                    return MapNodeImage.Locked;
                default:
                    return MapNodeImage.Current;
            }
        }

        /// <summary>Whether the node carries the PLAY pill (current only).</summary>
        public static bool HasPlayPill(MapNodeState state) => state == MapNodeState.Current;

        /// <summary>Whether the path that leads up to a node is walked (gold): up to the current node, not beyond it.</summary>
        public static bool IsPathWalked(MapNodeState upperNode) => upperNode != MapNodeState.Locked;

        /// <summary>How far below the node's centre its tier label sits: <paramref name="currentDrop"/> (under the PLAY pill) on the current node.</summary>
        public static float LabelDrop(MapNodeState state, float drop, float currentDrop) => HasPlayPill(state) ? currentDrop : drop;

        /// <summary>Whether the node shows the check (won only).</summary>
        public static bool HasCheck(MapNodeState state) => state == MapNodeState.Won;

        /// <summary>Whether the level number shows (every state but won, where the check takes its place).</summary>
        public static bool IsNumberShown(MapNodeState state) => state != MapNodeState.Won;

        /// <summary>The number's alpha: dimmed by <paramref name="lockedDim"/> on a locked node.</summary>
        public static float NumberAlpha(MapNodeState state, float lockedDim) => state == MapNodeState.Locked ? 1f - lockedDim : 1f;

        /// <summary>The tier label's colour on its navy pill; Normal nodes have no label.</summary>
        public static Color LabelColor(DifficultyTier tier, Color hardColor, Color veryHardColor) =>
            tier == DifficultyTier.VeryHard ? veryHardColor : hardColor;
    }
}
