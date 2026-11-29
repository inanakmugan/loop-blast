using LoopBlast.UI;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// How a map node looks in each state (Module 39, D73): a won node is green with a check, the current node keeps
    /// its tier tint and gets a yellow ring (it is also larger and pulses, <see cref="MapView"/>), a locked node is grey
    /// with its number dimmed. Won and locked colours apply whatever the tier; the Hard and Very Hard labels always keep
    /// the tier colour. Pure functions of the state and colour values, so they test without a scene.
    /// </summary>
    public static class MapNodeStyle
    {
        /// <summary>The pad's colour: <paramref name="wonColor"/>, <paramref name="tierTint"/> (current) or <paramref name="lockedColor"/>.</summary>
        public static Color PadColor(MapNodeState state, Color tierTint, Color wonColor, Color lockedColor)
        {
            switch (state)
            {
                case MapNodeState.Won:
                    return wonColor;
                case MapNodeState.Locked:
                    return lockedColor;
                default:
                    return tierTint;
            }
        }

        /// <summary>Whether the node shows the check (won only).</summary>
        public static bool HasCheck(MapNodeState state) => state == MapNodeState.Won;

        /// <summary>Whether the node shows the ring (current only).</summary>
        public static bool HasRing(MapNodeState state) => state == MapNodeState.Current;

        /// <summary>Whether the level number shows (every state but won, where the check takes its place).</summary>
        public static bool IsNumberShown(MapNodeState state) => state != MapNodeState.Won;

        /// <summary>The number's alpha: dimmed by <paramref name="lockedDim"/> on a locked node.</summary>
        public static float NumberAlpha(MapNodeState state, float lockedDim) => state == MapNodeState.Locked ? 1f - lockedDim : 1f;

        /// <summary>The tier label's colour: the tier colour in every state.</summary>
        public static Color LabelColor(Color tierTint) => tierTint;

        /// <summary>Side of the ring behind a pad of <paramref name="nodeSize"/>: <paramref name="ringWidth"/> past it on each side.</summary>
        public static float RingSide(float nodeSize, float ringWidth) => nodeSize + 2f * ringWidth;
    }
}
