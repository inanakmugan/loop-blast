using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The level screen's top on the toy kit (Module 44, D79), pure: the pause button's face and the title plate's face,
    /// both 9:16 world positions moved up with the title row on tall screens (<see cref="ScreenLayout.TitleRowOffset"/>).
    /// The plate is never narrower than its drawn minimum and widens through its slice for a long label.
    /// </summary>
    public static class LevelTopLayout
    {
        /// <summary>A face of <paramref name="faceSize"/> centred at <paramref name="center"/> (9:16), moved by <paramref name="titleRowOffset"/>.</summary>
        public static Rect FaceRect(Vector2 center, Vector2 titleRowOffset, Vector2 faceSize) =>
            new Rect(center + titleRowOffset - faceSize / 2f, faceSize);

        /// <summary>
        /// The face of a toy part drawn <paramref name="faceWidth"/> wide at one scale, whose drawn face is
        /// <paramref name="drawnFace"/> (pixels): its height follows the drawing.
        /// </summary>
        public static Vector2 FaceAtWidth(float faceWidth, Vector2 drawnFace) =>
            new Vector2(faceWidth, drawnFace.x > 0f ? faceWidth * drawnFace.y / drawnFace.x : 0f);

        /// <summary>
        /// The title plate's face width for a label <paramref name="textWidth"/> wide: the text plus
        /// <paramref name="padding"/> on each side, never below <paramref name="minWidth"/>.
        /// </summary>
        public static float PlateFaceWidth(float textWidth, float minWidth, float padding) =>
            Mathf.Max(minWidth, Mathf.Max(0f, textWidth) + 2f * padding);
    }
}
