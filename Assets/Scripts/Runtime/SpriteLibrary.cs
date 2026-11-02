using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The shared drawing resources of the code-built view: the gameplay
    /// sprites (<see cref="Art"/>, D49), one 1x1 white <see cref="Square"/>, a
    /// sliced <see cref="RoundedSquare"/> for the code-drawn rounded rectangles
    /// (the track, the Board panel, Bot screens), a <see cref="Circle"/> and a
    /// <see cref="Chevron"/>, the one sprite material with a copy for the Snake
    /// body's Repeat texture, and one shared text outline material. Sprites
    /// differ only in SpriteRenderer.color, so each generated shape and
    /// everything in the atlas batches.
    /// </summary>
    public static class SpriteLibrary
    {
        // The rounded-rectangle texture: side in pixels and corner radius in pixels; the corners
        // are the 9-slice border, so they keep their size when the rectangle stretches. Large enough
        // that the track's 2.1-unit corners stay sharp.
        private const int RoundedTextureSize = 128;
        private const int RoundedCornerPixels = 48;

        // World radius of RoundedSquare's corners at scale 1 (border pixels over pixels per unit).
        private const float RoundedCornerUnits = (float)RoundedCornerPixels / RoundedTextureSize;

        // The circle texture's side in pixels.
        private const int CircleTextureSize = 128;

        // The chevron texture: side in pixels, and the stroke's half thickness, the arms' reach along the arrow
        // and their spread across it, as fractions of the side. A spread below the reach keeps the arms meeting at
        // about 70 degrees, so on a corner's 45-degree diagonal the arrow never reads as an upright "L".
        private const int ChevronTextureSize = 64;
        private const float ChevronHalfStroke = 0.11f;
        private const float ChevronReach = 0.3f;
        private const float ChevronSpread = 0.21f;

        // The speaker icons (mute button, Module 23): side in pixels; the box and cone corners, the sound arcs'
        // centre, radii and half stroke, and the muted cross's centre, half size and half stroke, as fractions of the side.
        private const int SpeakerTextureSize = 96;
        private const float SpeakerBoxLeft = 0.14f;
        private const float SpeakerBoxRight = 0.32f;
        private const float SpeakerBoxHalfHeight = 0.12f;
        private const float SpeakerConeRight = 0.52f;
        private const float SpeakerConeHalfHeight = 0.3f;
        private const float SpeakerArcCenterX = 0.5f;
        private const float SpeakerInnerArcRadius = 0.16f;
        private const float SpeakerOuterArcRadius = 0.3f;
        private const float SpeakerHalfStroke = 0.04f;
        private const float SpeakerCrossCenterX = 0.76f;
        private const float SpeakerCrossHalfSize = 0.11f;

        // The Plank (D56, placeholder art): side in pixels, the frame width, which is also the 9-slice border so
        // the frame keeps its width when the Plank stretches, and the seam thickness; the two seams split the
        // boards into three equal rows.
        private const int PlankTextureSize = 64;
        private const int PlankFramePixels = 6;
        private const int PlankSeamPixels = 3;

        // The hammer icon (D56, placeholder art): side in pixels; the head and handle rectangles as fractions of
        // the side (left, right, bottom, top), with one pixel of soft edge.
        private const int HammerTextureSize = 64;
        private const float HammerHeadLeft = 0.16f;
        private const float HammerHeadRight = 0.84f;
        private const float HammerHeadBottom = 0.62f;
        private const float HammerHeadTop = 0.88f;
        private const float HammerHandleLeft = 0.43f;
        private const float HammerHandleRight = 0.57f;
        private const float HammerHandleBottom = 0.08f;

        // The background gradient texture's height in pixels (one column).
        private const int GradientTextureHeight = 128;

        // The glow texture: side in pixels, the radius (fraction of the half side) inside which it is fully
        // opaque, and the power of its falloff from there to the edge (2 gives a soft, quickly thinning halo).
        private const int GlowTextureSize = 64;
        private const float GlowCoreFraction = 0.2f;
        private const float GlowFalloffPower = 2f;

        private static Texture2D texture;
        private static Texture2D roundedTexture;
        private static Texture2D circleTexture;
        private static Texture2D chevronTexture;
        private static Texture2D fadeTexture;
        private static Texture2D gradientTexture;
        private static Texture2D glowTexture;
        private static Texture2D speakerTexture;
        private static Texture2D speakerMutedTexture;
        private static Sprite[] iceShards = new Sprite[0];
        private static Texture2D plankTexture;
        private static Texture2D hammerTexture;
        private static Sprite[] plankShards = new Sprite[0];

        // The fade ramp's width in pixels: opaque at its left end, clear at its right.
        private const int FadeTextureWidth = 32;
        private static Material outlineMaterial;
        private static Material numberOutlineMaterial;

        /// <summary>A 1 x 1 world-unit white square, pivot at its centre.</summary>
        public static Sprite Square { get; private set; }

        /// <summary>A white rounded square for sliced SpriteRenderers; size it with <see cref="SetRoundedRect"/>.</summary>
        public static Sprite RoundedSquare { get; private set; }

        /// <summary>A white disc 1 world unit across (booster buttons and badges).</summary>
        public static Sprite Circle { get; private set; }

        /// <summary>A white chevron pointing right (+x), 1 world unit across (the track's arrows).</summary>
        public static Sprite Chevron { get; private set; }

        /// <summary>A white speaker with two sound arcs, 1 world unit across: the mute button with sound on.</summary>
        public static Sprite Speaker { get; private set; }

        /// <summary>The white speaker with a cross instead of the arcs: the mute button with sound off.</summary>
        public static Sprite SpeakerMuted { get; private set; }

        /// <summary>The sprite material (Sprite-Unlit-Default) assigned on GameBootstrap.</summary>
        public static Material SpriteMaterial { get; private set; }

        /// <summary>A copy of the sprite material showing the Snake body texture (Repeat), for the Snake strips.</summary>
        public static Material SnakeMaterial { get; private set; }

        /// <summary>A plain sprite material showing the Snake body texture, for its dark offset shadow strip.</summary>
        public static Material SnakeShadowMaterial { get; private set; }

        /// <summary>The tinted sprite material (packed shade map and gloss mask) every tinted sprite uses.</summary>
        public static Material TintedMaterial => Art.TintedMaterial;

        /// <summary>A white ramp 1 world unit long, opaque at its left (-x) end and clear at its right: a Door bar's fade into its slot.</summary>
        public static Sprite FadeRamp { get; private set; }

        /// <summary>
        /// The background: 1 x 1 world unit, scaled to <see cref="Layout.BackgroundGradientWidth"/> x
        /// <see cref="Layout.BackgroundGradientHeight"/> and centred on the camera. It runs from
        /// <see cref="Layout.BackgroundBottomColor"/> at the reference area's bottom edge to
        /// <see cref="Layout.BackgroundTopColor"/> at its top, and holds those colours beyond.
        /// </summary>
        public static Sprite BackgroundGradient { get; private set; }

        /// <summary>
        /// A soft white disc 1 world unit across: opaque in its core, fading to clear at its edge. Every
        /// Module 22 glow (projectile, muzzle flash, antenna LED, vanish puff) is this sprite tinted toward
        /// white at partial alpha, the faked additive look of D52, drawn with the plain sprite material.
        /// </summary>
        public static Sprite Glow { get; private set; }

        /// <summary>The Lock image above <see cref="Layout.LockShackleCut"/>: its shackle, pivot on its right leg's foot. Null when the Lock could not be cut.</summary>
        public static Sprite LockShackle { get; private set; }

        /// <summary>The Lock image below the cut: its body, pivot on its top centre. Null when the Lock could not be cut.</summary>
        public static Sprite LockBody { get; private set; }

        /// <summary>
        /// The Ice image cut into a grid, row by row from the top-left, for the
        /// shatter (Module 22); empty when it could not be cut. <see cref="IceShardColumns"/> pieces per row.
        /// </summary>
        public static IReadOnlyList<Sprite> IceShards => iceShards;

        /// <summary>
        /// The Plank (D56, code-drawn placeholder): wooden boards with two seams in a
        /// darker frame, 9-sliced so the frame keeps its width over any rectangle.
        /// Fixed colours: draw it with <see cref="SpriteMaterial"/>, untinted.
        /// </summary>
        public static Sprite Plank { get; private set; }

        /// <summary>The hammer icon (D56, code-drawn placeholder): a grey head on a brown handle. Fixed colours, untinted.</summary>
        public static Sprite Hammer { get; private set; }

        /// <summary>The Plank cut into the Ice shard grid (Module 25), row by row from the top; empty before <see cref="CutEffectSprites"/>.</summary>
        public static IReadOnlyList<Sprite> PlankShards => plankShards;

        /// <summary>Columns of <see cref="IceShards"/>.</summary>
        public static int IceShardColumns { get; private set; }

        /// <summary>The gameplay sprites assigned on GameBootstrap; complete once Initialize returned.</summary>
        public static GameplaySprites Art { get; private set; }

        /// <summary>
        /// Creates the shared resources. Throws when the sprite material or the
        /// gameplay sprites are missing or incomplete, or TMP Essential Resources
        /// have not been imported, because the view cannot render correctly without them.
        /// </summary>
        public static void Initialize(Material spriteMaterial, GameplaySprites art)
        {
            if (spriteMaterial == null)
            {
                throw new InvalidOperationException(
                    "GameBootstrap has no Sprite Material; assign Sprite-Unlit-Default from the URP package.");
            }

            if (art == null)
            {
                throw new InvalidOperationException(
                    "GameBootstrap has no Gameplay Sprites; run Loop Blast > Art > Build Gameplay Sprites, then Loop Blast > Setup Game Scene.");
            }

            var missing = art.MissingEntries();
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Gameplay Sprites is missing {string.Join(", ", missing)}; run Loop Blast > Art > Build Gameplay Sprites again.");
            }

            var font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                throw new InvalidOperationException(
                    "TextMeshPro has no default font; run Window > TextMeshPro > Import TMP Essential Resources.");
            }

            Release();
            SpriteMaterial = spriteMaterial;
            Art = art;
            SnakeMaterial = new Material(art.TintedMaterial) { name = "LoopBlastSnakeBody", mainTexture = art.SnakeBody };
            SnakeShadowMaterial = new Material(spriteMaterial) { name = "LoopBlastSnakeShadow", mainTexture = art.SnakeBody };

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

            roundedTexture = MakeRoundedTexture();
            var border = new Vector4(RoundedCornerPixels, RoundedCornerPixels, RoundedCornerPixels, RoundedCornerPixels);
            RoundedSquare = Sprite.Create(
                roundedTexture, new Rect(0f, 0f, RoundedTextureSize, RoundedTextureSize), new Vector2(0.5f, 0.5f), RoundedTextureSize,
                0, SpriteMeshType.FullRect, border);
            RoundedSquare.name = "LoopBlastRoundedSquare";

            circleTexture = MakeShapeTexture("LoopBlastCircle", CircleTextureSize, CircleDistance);
            Circle = Sprite.Create(
                circleTexture, new Rect(0f, 0f, CircleTextureSize, CircleTextureSize), new Vector2(0.5f, 0.5f), CircleTextureSize);
            Circle.name = "LoopBlastCircle";

            chevronTexture = MakeShapeTexture("LoopBlastChevron", ChevronTextureSize, ChevronDistance);
            Chevron = Sprite.Create(
                chevronTexture, new Rect(0f, 0f, ChevronTextureSize, ChevronTextureSize), new Vector2(0.5f, 0.5f), ChevronTextureSize);
            Chevron.name = "LoopBlastChevron";

            speakerTexture = MakeShapeTexture("LoopBlastSpeaker", SpeakerTextureSize, SpeakerDistance);
            Speaker = Sprite.Create(
                speakerTexture, new Rect(0f, 0f, SpeakerTextureSize, SpeakerTextureSize), new Vector2(0.5f, 0.5f), SpeakerTextureSize);
            Speaker.name = "LoopBlastSpeaker";

            speakerMutedTexture = MakeShapeTexture("LoopBlastSpeakerMuted", SpeakerTextureSize, SpeakerMutedDistance);
            SpeakerMuted = Sprite.Create(
                speakerMutedTexture, new Rect(0f, 0f, SpeakerTextureSize, SpeakerTextureSize), new Vector2(0.5f, 0.5f), SpeakerTextureSize);
            SpeakerMuted.name = "LoopBlastSpeakerMuted";

            fadeTexture = MakeFadeTexture();
            FadeRamp = Sprite.Create(fadeTexture, new Rect(0f, 0f, FadeTextureWidth, 1f), new Vector2(0.5f, 0.5f), FadeTextureWidth);
            FadeRamp.name = "LoopBlastFadeRamp";

            gradientTexture = MakeGradientTexture();
            BackgroundGradient = Sprite.Create(
                gradientTexture, new Rect(0f, 0f, 1f, GradientTextureHeight), new Vector2(0.5f, 0.5f), GradientTextureHeight);
            BackgroundGradient.name = "LoopBlastBackgroundGradient";

            glowTexture = MakeGlowTexture();
            Glow = Sprite.Create(glowTexture, new Rect(0f, 0f, GlowTextureSize, GlowTextureSize), new Vector2(0.5f, 0.5f), GlowTextureSize);
            Glow.name = "LoopBlastGlow";

            plankTexture = MakePlankTexture();
            var plankBorder = new Vector4(PlankFramePixels, PlankFramePixels, PlankFramePixels, PlankFramePixels);
            Plank = Sprite.Create(
                plankTexture, new Rect(0f, 0f, PlankTextureSize, PlankTextureSize), new Vector2(0.5f, 0.5f), PlankTextureSize,
                0, SpriteMeshType.FullRect, plankBorder);
            Plank.name = "LoopBlastPlank";

            hammerTexture = MakeHammerTexture();
            Hammer = Sprite.Create(hammerTexture, new Rect(0f, 0f, HammerTextureSize, HammerTextureSize), new Vector2(0.5f, 0.5f), HammerTextureSize);
            Hammer.name = "LoopBlastHammer";

            outlineMaterial = MakeOutlineMaterial(font, "LoopBlastTextOutline");
            numberOutlineMaterial = MakeOutlineMaterial(art.NumberFont, "LoopBlastNumberOutline");
        }

        /// <summary>Destroys the generated textures, sprites and materials; the assets themselves stay.</summary>
        public static void Release()
        {
            DestroyIfAny(Square);
            DestroyIfAny(texture);
            DestroyIfAny(RoundedSquare);
            DestroyIfAny(roundedTexture);
            DestroyIfAny(Circle);
            DestroyIfAny(circleTexture);
            DestroyIfAny(Chevron);
            DestroyIfAny(chevronTexture);
            DestroyIfAny(Speaker);
            DestroyIfAny(speakerTexture);
            DestroyIfAny(SpeakerMuted);
            DestroyIfAny(speakerMutedTexture);
            DestroyIfAny(FadeRamp);
            DestroyIfAny(fadeTexture);
            DestroyIfAny(BackgroundGradient);
            DestroyIfAny(gradientTexture);
            DestroyIfAny(Glow);
            DestroyIfAny(glowTexture);
            ReleaseEffectSprites();
            DestroyIfAny(Plank);
            DestroyIfAny(plankTexture);
            DestroyIfAny(Hammer);
            DestroyIfAny(hammerTexture);
            Plank = null;
            plankTexture = null;
            Hammer = null;
            hammerTexture = null;
            DestroyIfAny(SnakeShadowMaterial);
            DestroyIfAny(outlineMaterial);
            DestroyIfAny(numberOutlineMaterial);
            DestroyIfAny(SnakeMaterial);
            Square = null;
            texture = null;
            RoundedSquare = null;
            roundedTexture = null;
            Circle = null;
            circleTexture = null;
            Chevron = null;
            chevronTexture = null;
            Speaker = null;
            speakerTexture = null;
            SpeakerMuted = null;
            speakerMutedTexture = null;
            FadeRamp = null;
            fadeTexture = null;
            BackgroundGradient = null;
            gradientTexture = null;
            Glow = null;
            glowTexture = null;
            SnakeShadowMaterial = null;
            outlineMaterial = null;
            numberOutlineMaterial = null;
            SnakeMaterial = null;
            SpriteMaterial = null;
            Art = null;
        }

        /// <summary>
        /// Creates a square of <paramref name="size"/> world units under
        /// <paramref name="parent"/>. The size is the GameObject's scale, so give a
        /// square no children that should keep their own size.
        /// </summary>
        public static SpriteRenderer MakeSquare(Transform parent, string name, Color color, Vector2 size, int sortingOrder)
        {
            var renderer = MakeSprite(parent, name, Square, color, sortingOrder);
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            return renderer;
        }

        /// <summary>Creates a simple SpriteRenderer showing <paramref name="sprite"/> under <paramref name="parent"/>, at scale 1.</summary>
        public static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = SpriteMaterial;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>
        /// Creates a SpriteRenderer for a tinted sprite: the packed shade map and
        /// gloss mask drawn by the tinted material, tinted with <paramref name="color"/>.
        /// </summary>
        public static SpriteRenderer MakeTinted(Transform parent, string name, Sprite sprite, Color color, int sortingOrder)
        {
            var renderer = MakeSprite(parent, name, sprite, color, sortingOrder);
            renderer.sharedMaterial = TintedMaterial;
            return renderer;
        }

        /// <summary>
        /// Creates the drop shadow of <paramref name="owner"/> as its child: the same
        /// sprite in the plain material, black at <see cref="Layout.ShadowAlpha"/>. Call
        /// <see cref="SyncShadow"/> whenever the owner's sprite, size, flip, scale or
        /// rotation changes, so the shadow keeps its offset in world units.
        /// </summary>
        public static SpriteRenderer MakeShadow(SpriteRenderer owner, int sortingOrder)
        {
            var shadow = MakeSprite(owner.transform, owner.name + "Shadow", owner.sprite, new Color(0f, 0f, 0f, Layout.ShadowAlpha), sortingOrder);
            SyncShadow(shadow, owner);
            return shadow;
        }

        /// <summary>Matches <paramref name="shadow"/> to its owner's sprite, draw mode, size and flip, and offsets it by <see cref="Layout.ShadowOffset"/> in world units.</summary>
        public static void SyncShadow(SpriteRenderer shadow, SpriteRenderer owner)
        {
            if (shadow.sprite != owner.sprite)
            {
                shadow.sprite = owner.sprite;
            }

            shadow.drawMode = owner.drawMode;
            if (owner.drawMode != SpriteDrawMode.Simple)
            {
                shadow.size = owner.size;
            }

            shadow.flipX = owner.flipX;
            shadow.transform.localPosition = owner.transform.InverseTransformVector(Layout.ShadowOffset);
        }

        /// <summary>
        /// Creates a sliced SpriteRenderer showing <paramref name="sprite"/>: its
        /// border keeps its size in the renderer's local units while
        /// SpriteRenderer.size stretches the middle.
        /// </summary>
        public static SpriteRenderer MakeSliced(Transform parent, string name, Sprite sprite, Color color, int sortingOrder)
        {
            var renderer = MakeSprite(parent, name, sprite, color, sortingOrder);
            renderer.drawMode = SpriteDrawMode.Sliced;
            return renderer;
        }

        /// <summary>Creates a sliced <see cref="RoundedSquare"/>; size it with <see cref="SetRoundedRect"/>.</summary>
        public static SpriteRenderer MakeRounded(Transform parent, string name, Color color, int sortingOrder) =>
            MakeSliced(parent, name, RoundedSquare, color, sortingOrder);

        /// <summary>
        /// Makes a <see cref="MakeRounded"/> renderer <paramref name="size"/> world
        /// units (in its parent's space) with corners of <paramref name="radius"/>,
        /// through its scale and SpriteRenderer.size.
        /// </summary>
        public static void SetRoundedRect(SpriteRenderer renderer, Vector2 size, float radius)
        {
            var scale = Mathf.Max(1e-4f, radius / RoundedCornerUnits);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.size = size / scale;
        }

        /// <summary>
        /// The local scale that draws <paramref name="sprite"/> <paramref name="width"/>
        /// x <paramref name="height"/> world units in its parent's space,
        /// stretching it when its aspect differs.
        /// </summary>
        public static Vector3 FitScale(Sprite sprite, float width, float height)
        {
            var bounds = sprite.bounds.size;
            return new Vector3(width / bounds.x, height / bounds.y, 1f);
        }

        /// <summary>The local scale that fits <paramref name="sprite"/> inside a square of <paramref name="side"/>, keeping its aspect.</summary>
        public static Vector3 FitInside(Sprite sprite, float side)
        {
            var bounds = sprite.bounds.size;
            var scale = side / Mathf.Max(bounds.x, bounds.y);
            return new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// Creates a MeshRenderer with an empty dynamic Mesh under
        /// <paramref name="parent"/>, drawn with <paramref name="material"/>. The
        /// Mesh is destroyed with the GameObject.
        /// </summary>
        public static Mesh MakeMesh(Transform parent, string name, Material material, int sortingOrder, out MeshRenderer renderer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            go.AddComponent<OwnedMesh>().Mesh = mesh;
            return mesh;
        }

        // White inside a square with four rounded corners (row 0 is the bottom), transparent outside the arcs.
        private static Texture2D MakeRoundedTexture()
        {
            var rounded = new Texture2D(RoundedTextureSize, RoundedTextureSize, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastRoundedSquare",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var clear = new Color(1f, 1f, 1f, 0f);
            for (var y = 0; y < RoundedTextureSize; y++)
            {
                for (var x = 0; x < RoundedTextureSize; x++)
                {
                    // Distance from the pixel centre to the nearest corner circle centre, inside the corner squares only.
                    var dx = Mathf.Max(0f, Mathf.Max(RoundedCornerPixels - (x + 0.5f), x + 0.5f - (RoundedTextureSize - RoundedCornerPixels)));
                    var dy = Mathf.Max(0f, Mathf.Max(RoundedCornerPixels - (y + 0.5f), y + 0.5f - (RoundedTextureSize - RoundedCornerPixels)));
                    // One pixel of soft edge so the code-drawn corners do not look jagged next to the art.
                    var edge = Mathf.Clamp01(RoundedCornerPixels + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    rounded.SetPixel(x, y, edge > 0f ? new Color(1f, 1f, 1f, edge) : clear);
                }
            }

            rounded.Apply(false, true);
            return rounded;
        }

        // A white shape with one pixel of soft edge: distance(u, v) is the signed distance in pixels
        // from the shape's edge (negative inside) for a pixel centre at (u, v) in [0, 1] (row 0 at the bottom).
        private static Texture2D MakeShapeTexture(string name, int size, Func<float, float, int, float> distance)
        {
            var shape = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var alpha = Mathf.Clamp01(0.5f - distance((x + 0.5f) / size, (y + 0.5f) / size, size));
                    shape.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            shape.Apply(false, true);
            return shape;
        }

        // A one-row ramp: white, alpha 1 at the left end falling to 0 at the right.
        private static Texture2D MakeFadeTexture()
        {
            var fade = new Texture2D(FadeTextureWidth, 1, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastFadeRamp",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (var x = 0; x < FadeTextureWidth; x++)
            {
                fade.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - (x + 0.5f) / FadeTextureWidth));
            }

            fade.Apply(false, true);
            return fade;
        }

        // One column over the gradient sprite's height (row 0 at the bottom): the bottom colour up to the reference
        // area's bottom edge, a linear blend across the reference height, the top colour above it.
        private static Texture2D MakeGradientTexture()
        {
            var gradient = new Texture2D(1, GradientTextureHeight, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastBackgroundGradient",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (var y = 0; y < GradientTextureHeight; y++)
            {
                var worldY = ((y + 0.5f) / GradientTextureHeight - 0.5f) * Layout.BackgroundGradientHeight;
                var t = Mathf.InverseLerp(-Layout.ReferenceHalfHeight, Layout.ReferenceHalfHeight, worldY);
                gradient.SetPixel(0, y, Color.Lerp(Layout.BackgroundBottomColor, Layout.BackgroundTopColor, t));
            }

            gradient.Apply(false, true);
            return gradient;
        }

        /// <summary>
        /// Cuts the Lock into shackle and body and the Ice into a
        /// <paramref name="iceColumns"/> x <paramref name="iceRows"/> grid of shards
        /// (Module 22 pass 2), as sprites sharing the gameplay atlas texture, so
        /// they batch with the rest. Call after <see cref="Initialize"/>; a second
        /// call replaces the earlier pieces. A sprite whose atlas rect differs
        /// from its own size (trimmed) is not cut, and its effect falls back:
        /// the Lock fades whole, the Ice slab just disappears.
        /// </summary>
        public static void CutEffectSprites(int iceColumns, int iceRows)
        {
            ReleaseEffectSprites();
            var lockSprite = Art.Lock;
            if (TryGetFullRect(lockSprite, out var lockRect))
            {
                var shackleHeight = lockRect.height * Layout.LockShackleCut;
                LockShackle = Sprite.Create(
                    lockSprite.texture,
                    new Rect(lockRect.x, lockRect.yMax - shackleHeight, lockRect.width, shackleHeight),
                    new Vector2(Layout.LockShackleHingeX, 0f),
                    lockSprite.pixelsPerUnit);
                LockShackle.name = "LoopBlastLockShackle";
                LockBody = Sprite.Create(
                    lockSprite.texture,
                    new Rect(lockRect.x, lockRect.y, lockRect.width, lockRect.height - shackleHeight),
                    new Vector2(0.5f, 1f),
                    lockSprite.pixelsPerUnit);
                LockBody.name = "LoopBlastLockBody";
            }

            var ice = Art.Ice;
            if (iceColumns > 0 && iceRows > 0 && TryGetFullRect(ice, out var iceRect))
            {
                IceShardColumns = iceColumns;
                iceShards = new Sprite[iceColumns * iceRows];
                var pieceWidth = iceRect.width / iceColumns;
                var pieceHeight = iceRect.height / iceRows;
                for (var row = 0; row < iceRows; row++)
                {
                    for (var column = 0; column < iceColumns; column++)
                    {
                        // Row 0 is the top; texture rects grow upward.
                        var rect = new Rect(iceRect.x + column * pieceWidth, iceRect.yMax - (row + 1) * pieceHeight, pieceWidth, pieceHeight);
                        var shard = Sprite.Create(ice.texture, rect, new Vector2(0.5f, 0.5f), ice.pixelsPerUnit);
                        shard.name = "LoopBlastIceShard" + (row * iceColumns + column);
                        iceShards[row * iceColumns + column] = shard;
                    }
                }
            }

            // The Plank breaks like Ice (Module 25), into the same grid; its texture is ours, never trimmed.
            if (iceColumns > 0 && iceRows > 0 && plankTexture != null)
            {
                plankShards = new Sprite[iceColumns * iceRows];
                var pieceWidth = (float)PlankTextureSize / iceColumns;
                var pieceHeight = (float)PlankTextureSize / iceRows;
                for (var row = 0; row < iceRows; row++)
                {
                    for (var column = 0; column < iceColumns; column++)
                    {
                        var rect = new Rect(column * pieceWidth, PlankTextureSize - (row + 1) * pieceHeight, pieceWidth, pieceHeight);
                        var shard = Sprite.Create(plankTexture, rect, new Vector2(0.5f, 0.5f), PlankTextureSize);
                        shard.name = "LoopBlastPlankShard" + (row * iceColumns + column);
                        plankShards[row * iceColumns + column] = shard;
                    }
                }
            }
        }

        // Wooden boards (row 0 is the bottom): a frame of PlankFramePixels and two seams splitting the inside
        // into three rows, all opaque, in the Layout's Plank colours.
        private static Texture2D MakePlankTexture()
        {
            var plank = new Texture2D(PlankTextureSize, PlankTextureSize, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastPlank",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var inner = PlankTextureSize - 2 * PlankFramePixels;
            for (var y = 0; y < PlankTextureSize; y++)
            {
                for (var x = 0; x < PlankTextureSize; x++)
                {
                    var isFrame = x < PlankFramePixels || y < PlankFramePixels || x >= PlankTextureSize - PlankFramePixels ||
                                  y >= PlankTextureSize - PlankFramePixels;
                    var innerY = y - PlankFramePixels;
                    var isSeam = false;
                    for (var seam = 1; seam <= 2; seam++)
                    {
                        var seamY = inner * seam / 3;
                        isSeam |= innerY >= seamY - PlankSeamPixels / 2 && innerY < seamY - PlankSeamPixels / 2 + PlankSeamPixels;
                    }

                    plank.SetPixel(x, y, isFrame ? Layout.PlankFrameColor : isSeam ? Layout.PlankSeamColor : Layout.PlankColor);
                }
            }

            plank.Apply(false, true);
            return plank;
        }

        // A hammer (row 0 is the bottom): the head and the handle as rectangles in their colours, the head over
        // the handle, with one pixel of soft edge outside.
        private static Texture2D MakeHammerTexture()
        {
            var hammer = new Texture2D(HammerTextureSize, HammerTextureSize, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastHammer",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (var y = 0; y < HammerTextureSize; y++)
            {
                for (var x = 0; x < HammerTextureSize; x++)
                {
                    var u = (x + 0.5f) / HammerTextureSize;
                    var v = (y + 0.5f) / HammerTextureSize;
                    var head = RectDistance(u, v, HammerHeadLeft, HammerHeadRight, HammerHeadBottom, HammerHeadTop) * HammerTextureSize;
                    var handle = RectDistance(u, v, HammerHandleLeft, HammerHandleRight, HammerHandleBottom, HammerHeadBottom) * HammerTextureSize;
                    var color = head <= handle ? Layout.HammerHeadColor : Layout.HammerHandleColor;
                    color.a = Mathf.Clamp01(0.5f - Mathf.Min(head, handle));
                    hammer.SetPixel(x, y, color);
                }
            }

            hammer.Apply(false, true);
            return hammer;
        }

        // Signed distance from (u, v) to an axis-aligned rectangle, negative inside, in the same units.
        private static float RectDistance(float u, float v, float left, float right, float bottom, float top)
        {
            var dx = Mathf.Max(left - u, u - right);
            var dy = Mathf.Max(bottom - v, v - top);
            return dx > 0f || dy > 0f ? new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude : Mathf.Max(dx, dy);
        }

        // The sprite's rect in its texture (the atlas when packed), when it is the whole, untrimmed sprite.
        private static bool TryGetFullRect(Sprite sprite, out Rect rect)
        {
            rect = default;
            if (sprite == null || sprite.packed && sprite.packingMode != SpritePackingMode.Rectangle)
            {
                return false;
            }

            rect = sprite.textureRect;
            return Mathf.Approximately(rect.width, sprite.rect.width) && Mathf.Approximately(rect.height, sprite.rect.height);
        }

        private static void ReleaseEffectSprites()
        {
            DestroyIfAny(LockShackle);
            DestroyIfAny(LockBody);
            LockShackle = null;
            LockBody = null;
            for (var i = 0; i < iceShards.Length; i++)
            {
                DestroyIfAny(iceShards[i]);
            }

            iceShards = new Sprite[0];
            IceShardColumns = 0;
            for (var i = 0; i < plankShards.Length; i++)
            {
                DestroyIfAny(plankShards[i]);
            }

            plankShards = new Sprite[0];
        }

        // A white disc: opaque inside the core, then alpha falling to 0 at the texture's inscribed circle.
        private static Texture2D MakeGlowTexture()
        {
            var glow = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false)
            {
                name = "LoopBlastGlow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (var y = 0; y < GlowTextureSize; y++)
            {
                for (var x = 0; x < GlowTextureSize; x++)
                {
                    var dx = (x + 0.5f) / GlowTextureSize - 0.5f;
                    var dy = (y + 0.5f) / GlowTextureSize - 0.5f;
                    var radius = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    var outer = Mathf.Clamp01((radius - GlowCoreFraction) / (1f - GlowCoreFraction));
                    glow.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(1f - outer, GlowFalloffPower)));
                }
            }

            glow.Apply(false, true);
            return glow;
        }

        // A disc filling the texture, one pixel inside its edge.
        private static float CircleDistance(float u, float v, int size)
        {
            var dx = u - 0.5f;
            var dy = v - 0.5f;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 0.5f) * size + 1f;
        }

        // A ">" stroke: two arms from the upper and lower left meeting at the tip on the right.
        private static float ChevronDistance(float u, float v, int size)
        {
            var tip = new Vector2(0.5f + ChevronReach * 0.5f, 0.5f);
            var upper = new Vector2(tip.x - ChevronReach, 0.5f + ChevronSpread);
            var lower = new Vector2(tip.x - ChevronReach, 0.5f - ChevronSpread);
            var point = new Vector2(u, v);
            var nearest = Mathf.Min(SegmentDistance(point, upper, tip), SegmentDistance(point, lower, tip));
            return (nearest - ChevronHalfStroke) * size;
        }

        // A speaker facing right: the box and cone, and two sound arcs within 45 degrees of the horizontal.
        private static float SpeakerDistance(float u, float v, int size)
        {
            var point = new Vector2(u, v);
            var arcs = Mathf.Min(
                ArcDistance(point, SpeakerInnerArcRadius),
                ArcDistance(point, SpeakerOuterArcRadius));
            return Mathf.Min(SpeakerBodyDistance(point), arcs) * size;
        }

        // The speaker with a cross where the arcs were.
        private static float SpeakerMutedDistance(float u, float v, int size)
        {
            var point = new Vector2(u, v);
            var center = new Vector2(SpeakerCrossCenterX, 0.5f);
            var reach = new Vector2(SpeakerCrossHalfSize, SpeakerCrossHalfSize);
            var flipped = new Vector2(SpeakerCrossHalfSize, -SpeakerCrossHalfSize);
            var cross = Mathf.Min(
                SegmentDistance(point, center - reach, center + reach),
                SegmentDistance(point, center - flipped, center + flipped)) - SpeakerHalfStroke;
            return Mathf.Min(SpeakerBodyDistance(point), cross) * size;
        }

        // Signed distance (in side fractions) to the union of the box and the cone, each a convex polygon.
        private static float SpeakerBodyDistance(Vector2 point)
        {
            var box = Mathf.Max(
                Mathf.Max(SpeakerBoxLeft - point.x, point.x - SpeakerBoxRight),
                Mathf.Abs(point.y - 0.5f) - SpeakerBoxHalfHeight);

            // The cone widens from the box's half height at its right side to SpeakerConeHalfHeight at SpeakerConeRight.
            var slope = new Vector2(SpeakerConeHalfHeight - SpeakerBoxHalfHeight, -(SpeakerConeRight - SpeakerBoxRight)).normalized;
            var fromNarrowEnd = new Vector2(point.x - SpeakerBoxRight, Mathf.Abs(point.y - 0.5f) - SpeakerBoxHalfHeight);
            var cone = Mathf.Max(
                Mathf.Max(SpeakerBoxRight - point.x, point.x - SpeakerConeRight),
                -Vector2.Dot(fromNarrowEnd, slope));
            return Mathf.Min(box, cone);
        }

        // Signed distance to a sound arc of the given radius around the arc centre, cut to 45 degrees either side.
        private static float ArcDistance(Vector2 point, float radius)
        {
            var offset = point - new Vector2(SpeakerArcCenterX, 0.5f);
            var ring = Mathf.Abs(offset.magnitude - radius) - SpeakerHalfStroke;
            var wedge = (Mathf.Abs(offset.y) - offset.x) * 0.70710678f;
            return Mathf.Max(ring, wedge);
        }

        private static float SegmentDistance(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(point, a + ab * t);
        }

        private static void DestroyIfAny(UnityEngine.Object value)
        {
            if (value != null)
            {
                UnityEngine.Object.Destroy(value);
            }
        }

        /// <summary>
        /// Creates a centred, non-wrapping world-space text with the shared outline
        /// material. Never change outline settings on the returned text; that would
        /// instantiate a material per label.
        /// </summary>
        public static TextMeshPro MakeText(Transform parent, string name, float fontSize, int sortingOrder) =>
            MakeText(parent, name, fontSize, sortingOrder, TMP_Settings.defaultFontAsset, outlineMaterial);

        /// <summary>
        /// Creates a text like <see cref="MakeText(Transform, string, float, int)"/>
        /// in the number font (Fredoka) with its one shared outline material: Bot
        /// Ammo and "?", element numbers, the Tube count and booster counts.
        /// </summary>
        public static TextMeshPro MakeNumberText(Transform parent, string name, float fontSize, int sortingOrder) =>
            MakeText(parent, name, fontSize, sortingOrder, Art.NumberFont, numberOutlineMaterial);

        // One outline material per font, shared by every label in that font.
        private static Material MakeOutlineMaterial(TMP_FontAsset font, string name)
        {
            var material = new Material(font.material) { name = name };
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, Layout.TextOutlineWidth);
            material.SetColor(ShaderUtilities.ID_OutlineColor, Layout.TextOutlineColor);
            return material;
        }

        private static TextMeshPro MakeText(Transform parent, string name, float fontSize, int sortingOrder, TMP_FontAsset font, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.font = font;
            text.fontSharedMaterial = material;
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
