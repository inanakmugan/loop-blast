using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the parts of a side button sit (Module 40, D74), in the button's local units: the icon, raised
    /// over the disc's top edge, the number pill over the disc's lower edge, and a second one (the Pixel Pass
    /// time left) under it. Pure functions of UiConfig values.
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

        /// <summary>Centre of the number pill: <paramref name="drop"/> below the frame's bottom edge.</summary>
        public static Vector2 NumberPill(float frameSize, float drop) => new Vector2(0f, -frameSize / 2f - drop);

        /// <summary>Centre of the pill under the number pill, <paramref name="gap"/> clear of it.</summary>
        public static Vector2 TimePill(float frameSize, float drop, float pillHeight, float gap) =>
            NumberPill(frameSize, drop) - new Vector2(0f, pillHeight + gap);

        /// <summary>How far a button with <paramref name="pills"/> pills (1 or 2) reaches below its centre.</summary>
        public static float Reach(float frameSize, float drop, float pillHeight, float gap, int pills) =>
            frameSize / 2f + drop + pillHeight / 2f + (pills - 1) * (pillHeight + gap);
    }
}
