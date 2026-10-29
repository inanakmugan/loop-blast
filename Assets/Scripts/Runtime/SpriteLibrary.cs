using System;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The shared drawing resources of the code-built view: one 1x1 white
    /// <see cref="Square"/> sprite, a sliced <see cref="SleeveSquare"/> for
    /// Shooter Tube sleeves, the one sprite material, and one shared text
    /// outline material. Every square in the game uses the same sprite and
    /// material and differs only in SpriteRenderer.color, so the board batches.
    /// </summary>
    public static class SpriteLibrary
    {
        // The sleeve texture: side in pixels and bottom corner radius in pixels;
        // the corners are the 9-slice border, so they keep their size when the sleeve stretches.
        private const int SleeveTextureSize = 16;
        private const int SleeveCornerPixels = 5;

        private static Texture2D texture;
        private static Texture2D sleeveTexture;
        private static Material outlineMaterial;

        /// <summary>A 1 x 1 world-unit white square, pivot at its centre.</summary>
        public static Sprite Square { get; private set; }

        /// <summary>
        /// A white square with rounded bottom corners and a straight top edge (a
        /// Shooter Tube's sleeve, its top the pocket mouth), for sliced
        /// SpriteRenderers; 1 world unit at scale 1, pivot at its centre.
        /// </summary>
        public static Sprite SleeveSquare { get; private set; }

        /// <summary>The sprite material (Sprite-Unlit-Default) assigned on GameBootstrap.</summary>
        public static Material SpriteMaterial { get; private set; }

        /// <summary>
        /// Creates the shared resources. Throws when the sprite material is missing
        /// or TMP Essential Resources have not been imported, because the view
        /// cannot render correctly without either.
        /// </summary>
        public static void Initialize(Material spriteMaterial)
        {
            if (spriteMaterial == null)
            {
                throw new InvalidOperationException(
                    "GameBootstrap has no Sprite Material; assign Sprite-Unlit-Default from the URP package.");
            }

            var font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                throw new InvalidOperationException(
                    "TextMeshPro has no default font; run Window > TextMeshPro > Import TMP Essential Resources.");
            }

            Release();
            SpriteMaterial = spriteMaterial;

            texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastSquare",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply(false, true);
            Square = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            Square.name = "LoopBlastSquare";

            sleeveTexture = MakeSleeveTexture();
            // Border order is left, bottom, right, top; the straight top needs no border.
            var border = new Vector4(SleeveCornerPixels, SleeveCornerPixels, SleeveCornerPixels, 0f);
            SleeveSquare = Sprite.Create(
                sleeveTexture, new Rect(0f, 0f, SleeveTextureSize, SleeveTextureSize), new Vector2(0.5f, 0.5f), SleeveTextureSize,
                0, SpriteMeshType.FullRect, border);
            SleeveSquare.name = "LoopBlastSleeveSquare";

            outlineMaterial = new Material(font.material) { name = "LoopBlastTextOutline" };
            outlineMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            outlineMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, Layout.TextOutlineWidth);
            outlineMaterial.SetColor(ShaderUtilities.ID_OutlineColor, Layout.TextOutlineColor);
        }

        /// <summary>Destroys the generated texture, sprite and outline material.</summary>
        public static void Release()
        {
            if (Square != null)
            {
                UnityEngine.Object.Destroy(Square);
            }

            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
            }

            if (SleeveSquare != null)
            {
                UnityEngine.Object.Destroy(SleeveSquare);
            }

            if (sleeveTexture != null)
            {
                UnityEngine.Object.Destroy(sleeveTexture);
            }

            if (outlineMaterial != null)
            {
                UnityEngine.Object.Destroy(outlineMaterial);
            }

            Square = null;
            texture = null;
            SleeveSquare = null;
            sleeveTexture = null;
            outlineMaterial = null;
            SpriteMaterial = null;
        }

        /// <summary>
        /// Creates a square of <paramref name="size"/> world units under
        /// <paramref name="parent"/>. The size is the GameObject's scale, so give a
        /// square no children that should keep their own size.
        /// </summary>
        public static SpriteRenderer MakeSquare(Transform parent, string name, Color color, Vector2 size, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Square;
            renderer.sharedMaterial = SpriteMaterial;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>
        /// Creates a Tube sleeve of <paramref name="size"/> world units under
        /// <paramref name="parent"/>: a sliced <see cref="SleeveSquare"/>, so the
        /// bottom corners keep their radius at any size. Change the size through
        /// SpriteRenderer.size, not the scale.
        /// </summary>
        public static SpriteRenderer MakeSleeve(Transform parent, string name, Color color, Vector2 size, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SleeveSquare;
            renderer.sharedMaterial = SpriteMaterial;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        // White inside a square whose two bottom corners are rounded (texture row 0
        // is the bottom), transparent outside the corner arcs; the top edge is straight.
        private static Texture2D MakeSleeveTexture()
        {
            var sleeve = new Texture2D(SleeveTextureSize, SleeveTextureSize, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastSleeveSquare",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var clear = new Color(1f, 1f, 1f, 0f);
            for (var y = 0; y < SleeveTextureSize; y++)
            {
                for (var x = 0; x < SleeveTextureSize; x++)
                {
                    // Distance from the pixel centre to the nearest bottom corner circle centre, inside the corner squares only.
                    var dx = Mathf.Max(0f, Mathf.Max(SleeveCornerPixels - (x + 0.5f), x + 0.5f - (SleeveTextureSize - SleeveCornerPixels)));
                    var dy = Mathf.Max(0f, SleeveCornerPixels - (y + 0.5f));
                    var isInside = dx * dx + dy * dy <= SleeveCornerPixels * SleeveCornerPixels;
                    sleeve.SetPixel(x, y, isInside ? Color.white : clear);
                }
            }

            sleeve.Apply(false, true);
            return sleeve;
        }

        /// <summary>
        /// Creates a centred, non-wrapping world-space text with the shared outline
        /// material. Never change outline settings on the returned text; that would
        /// instantiate a material per label.
        /// </summary>
        public static TextMeshPro MakeText(Transform parent, string name, float fontSize, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSharedMaterial = outlineMaterial;
            text.fontSize = fontSize;
            text.color = Layout.TextColor;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.rectTransform.sizeDelta = new Vector2(Layout.TextBoxWidth, Layout.TextBoxHeight);
            text.sortingOrder = sortingOrder;
            return text;
        }

        /// <summary>Parses a palette hex such as "#F063B0"; a bad value shows as <see cref="Layout.InvalidPaletteColor"/>.</summary>
        public static Color ParseHex(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out var color) ? color : Layout.InvalidPaletteColor;
    }
}
