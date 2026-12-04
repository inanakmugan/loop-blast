using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// How a booster's disc and the parts on it are coloured in each state (Module 44, third follow-up), pure. The disc is
    /// never transparent, so the Queue never shows through it: off (locked or disabled) it is darkened by a multiply
    /// tint. A locked booster's icon is greyed by its tint and drawn pale at its own alpha; a disabled booster's icon,
    /// badge, plus and count are dimmed at the disabled alpha over the opaque disc. The Lock and "Lv N" always show fully.
    /// </summary>
    public static class BoosterDiscStyle
    {
        /// <summary>The disc's colour: white while usable, <paramref name="offTint"/> while locked or disabled; always opaque.</summary>
        public static Color DiscColor(bool isEnabled, bool isLocked, Color offTint)
        {
            var color = isEnabled && !isLocked ? Color.white : offTint;
            color.a = 1f;
            return color;
        }

        /// <summary>
        /// The icon's colour: <paramref name="lockedTint"/> at <paramref name="lockedAlpha"/> while locked, white at
        /// <paramref name="disabledAlpha"/> while disabled, white otherwise.
        /// </summary>
        public static Color IconColor(bool isEnabled, bool isLocked, Color lockedTint, float lockedAlpha, float disabledAlpha)
        {
            if (isLocked)
            {
                var locked = lockedTint;
                locked.a = lockedAlpha;
                return locked;
            }

            var color = Color.white;
            color.a = PartAlpha(isEnabled, disabledAlpha);
            return color;
        }

        /// <summary>The alpha of the badge, the "+" and the count: full while usable, <paramref name="disabledAlpha"/> otherwise.</summary>
        public static float PartAlpha(bool isEnabled, float disabledAlpha) => isEnabled ? 1f : disabledAlpha;
    }
}
