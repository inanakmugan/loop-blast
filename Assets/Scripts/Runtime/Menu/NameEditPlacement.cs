using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the "Your name" dialog sits (Module 50 device fixes): centred on the safe rect as every dialog, or, while the
    /// phone keyboard is open, with its panel's top <see cref="UiConfig.NameKeyboardTopGap"/> below the safe top, so the
    /// typed name, Save and Cancel stay in the part of the screen the keyboard leaves free. Pure.
    /// </summary>
    public static class NameEditPlacement
    {
        /// <summary>The dialog's centre in <paramref name="safe"/> for a dialog <paramref name="dialogHeight"/> high.</summary>
        public static Vector2 Center(Rect safe, float dialogHeight, float topGap, bool isKeyboardOpen) =>
            isKeyboardOpen ? new Vector2(safe.center.x, safe.yMax - topGap - dialogHeight / 2f) : safe.center;

        /// <summary>
        /// Whether the gap and a dialog <paramref name="dialogHeight"/> high fit in the top <paramref name="freeShare"/>
        /// of a screen <paramref name="screenHeight"/> high.
        /// </summary>
        public static bool FitsAboveKeyboard(float dialogHeight, float topGap, float screenHeight, float freeShare) =>
            topGap + dialogHeight <= screenHeight * freeShare;
    }
}
