using System;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the face of a toy kit image is (Module 43, D78): the image minus its shadow room on every side and minus
    /// the lip under the face. Toy parts carry their soft shadow and lip inside the image, so layout places and
    /// hit-tests the face, never the whole image. Pure functions of value types, in source pixels (rows from the
    /// bottom, as Unity's sprite rect).
    /// </summary>
    public readonly struct ToyFace
    {
        /// <summary>Creates the face of a <paramref name="width"/> x <paramref name="height"/> image.</summary>
        public ToyFace(int width, int height, int room, int lip)
        {
            Width = width;
            Height = height;
            Room = room;
            Lip = lip;
        }

        /// <summary>The image's width in pixels.</summary>
        public int Width { get; }

        /// <summary>The image's height in pixels.</summary>
        public int Height { get; }

        /// <summary>Room for the shadow (and the outline) on every side, in pixels.</summary>
        public int Room { get; }

        /// <summary>Height of the lip under the face, in pixels.</summary>
        public int Lip { get; }

        /// <summary>The face in image pixels, from the bottom-left corner: inside the room, above the lip.</summary>
        public Rect Rect => new Rect(Room, Room + Lip, Width - 2 * Room, Height - 2 * Room - Lip);

        /// <summary>Whether the room and lip leave a face at all.</summary>
        public bool Fits => Room >= 0 && Lip >= 0 && Width - 2 * Room > 0 && Height - 2 * Room - Lip > 0;

        /// <summary>Why the room and lip do not fit the image, or null.</summary>
        public string Error => Fits ? null : $"room {Room} and lip {Lip} leave no face in {Width} x {Height} px.";

        /// <summary>The image's centre relative to the face's centre, in image pixels: half the lip down.</summary>
        public Vector2 ImageOffset => new Vector2(0f, -Lip / 2f);

        /// <summary>
        /// A part drawn at one scale (round and square buttons, badges, nodes): its face <paramref name="faceWidth"/>
        /// world units wide, the image's aspect kept, for a sprite of <paramref name="pixelsPerUnit"/>.
        /// </summary>
        public ToyPlacement Fit(float faceWidth, float pixelsPerUnit)
        {
            var scale = faceWidth * pixelsPerUnit / Rect.width;
            return new ToyPlacement(scale, new Vector2(Width, Height) / pixelsPerUnit, ImageOffset / pixelsPerUnit * scale);
        }

        /// <summary>
        /// A sliced part that stretches across only (pills, plates, the Play button, the selected tab): scaled so its
        /// face is <paramref name="faceSize"/>.y tall, so the height is always the drawn shape's, and only the plain
        /// middle widens to make the face <paramref name="faceSize"/>.x wide.
        /// </summary>
        public ToyPlacement Stretch(Vector2 faceSize, float pixelsPerUnit)
        {
            var scale = faceSize.y * pixelsPerUnit / Rect.height;
            var size = new Vector2(faceSize.x / scale + 2f * Room / pixelsPerUnit, Height / pixelsPerUnit);
            return new ToyPlacement(scale, size, ImageOffset / pixelsPerUnit * scale);
        }

        /// <summary>
        /// A part sliced both ways (Module 45: the dialog panels and the cream card): drawn at <paramref name="scale"/>
        /// (1 keeps its corners, outline, lip and lower tone band at their drawn pixels at the capture size) and stretched
        /// in its plain middle across and up and down, so its face is <paramref name="faceSize"/>. The renderer's size is
        /// the face over the scale plus the room on both sides across, and plus the room on both sides and the lip up and
        /// down. When the face is smaller than the fixed corners of <paramref name="border"/> (Unity order: left, bottom,
        /// right, top) allow, the scale drops just enough that the slices never overlap.
        /// </summary>
        public ToyPlacement StretchBoth(Vector2 faceSize, float pixelsPerUnit, float scale, Vector4 border)
        {
            var fixedWidth = border.x + border.z - 2f * Room;
            var fixedHeight = border.y + border.w - 2f * Room - Lip;
            if (fixedWidth > 0f)
            {
                scale = Mathf.Min(scale, faceSize.x * pixelsPerUnit / fixedWidth);
            }

            if (fixedHeight > 0f)
            {
                scale = Mathf.Min(scale, faceSize.y * pixelsPerUnit / fixedHeight);
            }

            scale = Mathf.Max(scale, 1e-4f);
            var size = new Vector2(faceSize.x / scale + 2f * Room / pixelsPerUnit, faceSize.y / scale + (2f * Room + Lip) / pixelsPerUnit);
            return new ToyPlacement(scale, size, ImageOffset / pixelsPerUnit * scale);
        }

        /// <summary>Whether a part with <paramref name="border"/> is sliced up and down as well as across (Module 45).</summary>
        public static bool IsSlicedBothWays(Vector4 border) => border.y > 0f || border.w > 0f;

        /// <summary>The face's size in world units when the image is drawn at <paramref name="scale"/>.</summary>
        public Vector2 WorldSize(float scale, float pixelsPerUnit) => Rect.size / pixelsPerUnit * scale;
    }

    /// <summary>How a toy image's renderer is drawn so its face lands where layout wants it (<see cref="ToyFace"/>).</summary>
    public readonly struct ToyPlacement
    {
        /// <summary>Creates a placement.</summary>
        public ToyPlacement(float scale, Vector2 size, Vector2 offset)
        {
            Scale = scale;
            Size = size;
            Offset = offset;
        }

        /// <summary>The renderer transform's uniform scale.</summary>
        public float Scale { get; }

        /// <summary>The renderer's size before <see cref="Scale"/> (SpriteRenderer.size of a sliced renderer).</summary>
        public Vector2 Size { get; }

        /// <summary>The renderer's position relative to the face's centre, in its parent's units.</summary>
        public Vector2 Offset { get; }
    }

    /// <summary>
    /// A toy kit sprite with the room and lip of its image (Module 43), written together by Loop Blast > Art >
    /// Import UI Kit from the kit import config, so the views find the face without measuring pixels.
    /// </summary>
    [Serializable]
    public struct ToySprite
    {
        [SerializeField] private Sprite sprite;
        [SerializeField] private int room;
        [SerializeField] private int lip;

        /// <summary>Creates the entry (tests; the import writes the serialized fields).</summary>
        public ToySprite(Sprite sprite, int room, int lip)
        {
            this.sprite = sprite;
            this.room = room;
            this.lip = lip;
        }

        /// <summary>The sprite.</summary>
        public Sprite Sprite => sprite;

        /// <summary>Shadow room on every side, in pixels.</summary>
        public int Room => room;

        /// <summary>The lip under the face, in pixels.</summary>
        public int Lip => lip;

        /// <summary>The face of the sprite's image.</summary>
        public ToyFace Face => new ToyFace(Mathf.RoundToInt(sprite.rect.width), Mathf.RoundToInt(sprite.rect.height), room, lip);
    }
}
