using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the parts of a side button sit (Module 40, D74), in the button's local units: the icon, raised
    /// over the disc's top edge, and the one label chip over the disc's lower edge (Module 48, D83: one label per
    /// button). Pure functions of UiConfig values.
    /// </summary>
    public static class SideButtonLayout
    {
        /// <summary>The icon's side: <paramref name="fraction"/> of the disc's diameter.</summary>
        public static float IconSide(float discSize, float fraction) => discSize * fraction;

        /// <summary>The icon's centre: raised by <paramref name="lift"/>, a fraction of the disc's diameter.</summary>
        public static Vector2 IconCenter(float discSize, float lift) => new Vector2(0f, discSize * lift);

        /// <summary>How far the icon reaches above the disc's top edge (negative when it stays inside).</summary>
        public static float IconOverflow(float discSize, float fraction, float lift) =>
            IconCenter(discSize, lift).y + IconSide(discSize, fraction) / 2f - discSize / 2f;

        /// <summary>Centre of the label chip: <paramref name="drop"/> below the frame's bottom edge.</summary>
        public static Vector2 NumberPill(float frameSize, float drop) => new Vector2(0f, -frameSize / 2f - drop);

        /// <summary>How far a button with its label chip <paramref name="pillHeight"/> tall reaches below its centre.</summary>
        public static float Reach(float frameSize, float drop, float pillHeight) => frameSize / 2f + drop + pillHeight / 2f;
    }
}
