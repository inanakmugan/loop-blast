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
    /// R1 (Module 30): an instance, not a static service. GameBootstrap creates
    /// one, passes it to every view that draws and disposes it; nothing else
    /// holds it, so no drawing resource outlives its owner. Only consts and pure
    /// helpers (<see cref="FitScale"/>, <see cref="FitInside"/>,
    /// <see cref="SetRoundedRect"/>, <see cref="SyncShadow"/>,
    /// <see cref="MakeMesh"/>) are static.
    /// </summary>
    public sealed class SpriteLibrary : IDisposable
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

        // The play triangle of the ad icon (Module 33): the texture's side in pixels; pointing right, its left edge and
        // tip in texture units. The other drawn marks became images (Modules 39 to 41).
        private const int IconTextureSize = 96;
        private const float PlayLeftX = 0.2f;
        private const float PlayTipX = 0.85f;
        private const float PlayHalfHeight = 0.36f;

        // The background gradient texture's height in pixels (one column).
        private const int GradientTextureHeight = 128;

        // The glow texture: side in pixels, the radius (fraction of the half side) inside which it is fully
        // opaque, and the power of its falloff from there to the edge (2 gives a soft, quickly thinning halo).
        private const int GlowTextureSize = 64;
        private const float GlowCoreFraction = 0.2f;
        private const float GlowFalloffPower = 2f;

        // The reward glow texture's side in pixels (Module 39 follow-up 2); its shape is RewardIconLayout's.
        private const int RewardGlowTextureSize = 128;

        // The fade ramp's width in pixels: opaque at its left end, clear at its right.
        private const int FadeTextureWidth = 32;

        private Texture2D texture;
        private Texture2D roundedTexture;
        private Texture2D circleTexture;
        private Texture2D chevronTexture;
        private Texture2D fadeTexture;
        private Texture2D gradientTexture;
        private Texture2D glowTexture;
        private Texture2D rewardGlowTexture;
        private Texture2D playTexture;
        private Material uiOutlineMaterial;
        private Material panelTextMaterial;
        private Sprite[] iceShards = new Sprite[0];
        private Sprite[] plankShards = new Sprite[0];
        private Material outlineMaterial;
        private Material numberOutlineMaterial;
        private Material countMaterial;
        private bool isDisposed;

        /// <summary>A 1 x 1 world-unit white square, pivot at its centre.</summary>
        public Sprite Square { get; private set; }

        /// <summary>A white rounded square for sliced SpriteRenderers; size it with <see cref="SetRoundedRect"/>.</summary>
        public Sprite RoundedSquare { get; private set; }

        /// <summary>A white disc 1 world unit across (booster buttons and badges).</summary>
        public Sprite Circle { get; private set; }

        /// <summary>A white chevron pointing right (+x), 1 world unit across (the track's arrows).</summary>
        public Sprite Chevron { get; private set; }

        /// <summary>A white play triangle pointing right, 1 world unit across (the ad icon of x2, Module 33).</summary>
        public Sprite PlayIcon { get; private set; }

        /// <summary>
        /// The nine UI icons (Module 39, D73): coin, heart, chest, Pixel Pass star, Win Streak flame, gift and the tab
        /// icons, full colour, 1 world unit across; drawn with a white tint. Assigned on construction; never loaded later.
        /// </summary>
        public UiIconSet Icons { get; private set; }

        /// <summary>The image UI kit (Module 40, D74), complete; null in a level. Assigned on construction; never loaded later.</summary>
        public UiKitSet Kit { get; private set; }

        /// <summary>The sprite material (Sprite-Unlit-Default) assigned on GameBootstrap.</summary>
        public Material SpriteMaterial { get; private set; }

        /// <summary>A copy of the sprite material showing the Snake body texture (Repeat), for the Snake strips.</summary>
        public Material SnakeMaterial { get; private set; }

        /// <summary>A plain sprite material showing the Snake body texture, for its dark offset shadow strip.</summary>
        public Material SnakeShadowMaterial { get; private set; }

        /// <summary>The tinted sprite material (packed shade map and gloss mask) every tinted sprite uses.</summary>
        public Material TintedMaterial => Art.TintedMaterial;

        /// <summary>A white ramp 1 world unit long, opaque at its left (-x) end and clear at its right: a Door bar's fade into its slot.</summary>
        public Sprite FadeRamp { get; private set; }

        /// <summary>
        /// The background: 1 x 1 world unit, scaled to <see cref="Layout.BackgroundGradientWidth"/> x
        /// <see cref="Layout.BackgroundGradientHeight"/> and centred on the camera. It runs from
        /// <see cref="Layout.BackgroundBottomColor"/> at the reference area's bottom edge to
        /// <see cref="Layout.BackgroundTopColor"/> at its top, and holds those colours beyond.
        /// </summary>
        public Sprite BackgroundGradient { get; private set; }

        /// <summary>
        /// A soft white disc 1 world unit across: opaque in its core, fading to clear at its edge. Every
        /// Module 22 glow (projectile, muzzle flash, antenna LED, vanish puff) is this sprite tinted toward
        /// white at partial alpha, the faked additive look of D52, drawn with the plain sprite material.
        /// </summary>
        public Sprite Glow { get; private set; }

        /// <summary>
        /// A softer white disc 1 world unit across for the win screen rewards (Module 39 follow-up 2): opaque only in a
        /// small core (hidden under the reward icon), then a broad bell (<see cref="RewardIconLayout.GlowFalloff"/>) to clear, so a
        /// warm tint reads as light around the icon rather than a disc.
        /// </summary>
        public Sprite RewardGlow { get; private set; }

        /// <summary>The Lock image above <see cref="Layout.LockShackleCut"/>: its shackle, pivot on its right leg's foot. Null when the Lock could not be cut.</summary>
        public Sprite LockShackle { get; private set; }

        /// <summary>The Lock image below the cut: its body, pivot on its top centre. Null when the Lock could not be cut.</summary>
        public Sprite LockBody { get; private set; }

        /// <summary>
        /// The Ice image cut into a grid, row by row from the top-left, for the
        /// shatter (Module 22); empty when it could not be cut. <see cref="IceShardColumns"/> pieces per row.
        /// </summary>
        public IReadOnlyList<Sprite> IceShards => iceShards;

        /// <summary>
        /// The Plank image cut into the Ice shard grid (Module 25), row by row from the top; empty before
        /// <see cref="CutEffectSprites"/> or when the Plank could not be cut.
        /// </summary>
        public IReadOnlyList<Sprite> PlankShards => plankShards;

        /// <summary>Columns of <see cref="IceShards"/>.</summary>
        public int IceShardColumns { get; private set; }

        /// <summary>The gameplay sprites assigned on GameBootstrap; complete once the constructor returned.</summary>
        public GameplaySprites Art { get; private set; }

        /// <summary>
        /// The shared look and size rule of every element count (Module 28),
        /// built from <paramref name="config"/> in the constructor.
        /// </summary>
        public CountStyle Counts { get; private set; }

        /// <summary>
        /// Creates the shared resources: the generated shapes, the materials, the
        /// Lock, Ice and Plank pieces cut into <paramref name="config"/>'s shard
        /// grid, and the count style. Throws when the sprite material, the
        /// gameplay sprites, the UI icons (Module 39) or the config are missing or
        /// incomplete, or TMP Essential Resources have not been imported, because
        /// the view cannot render correctly without them.
        /// </summary>
        /// <param name="spriteMaterial">Sprite-Unlit-Default.</param>
        /// <param name="art">The gameplay sprites.</param>
        /// <param name="icons">The UI icons.</param>
        /// <param name="config">The effects config.</param>
        /// <param name="kit">The UI kit (Modules 40 and 41), complete; null only where no dialog or menu is drawn (tests).</param>
        public SpriteLibrary(Material spriteMaterial, GameplaySprites art, UiIconSet icons, EffectsConfig config, UiKitSet kit = null)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (icons == null)
            {
                throw new InvalidOperationException(
                    "There is no UI icon set; run Loop Blast > Art > Import UI Icons, then Loop Blast > Setup Menu Scene and Setup Game Scene.");
            }

            var missingIcons = icons.MissingEntries();
            if (missingIcons.Count > 0)
            {
                throw new InvalidOperationException(
                    $"The UI icon set is missing {string.Join(", ", missingIcons)}; run Loop Blast > Art > Import UI Icons again.");
            }

            if (kit != null)
            {
                var missingKit = kit.MissingEntries();
                if (missingKit.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"The UI kit is missing {string.Join(", ", missingKit)}; run Loop Blast > Art > Import UI Kit and Build Display Font.");
                }
            }

            Icons = icons;
            Kit = kit;
            try
            {
                Initialize(spriteMaterial, art);
                CutEffectSprites(config.IceShardColumns, config.IceShardRows);
                SetUpCounts(config);
            }
            catch
            {
                // Whatever was created before the failure goes with it.
                Dispose();
                throw;
            }
        }

        private void Initialize(Material spriteMaterial, GameplaySprites art)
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

            playTexture = MakeShapeTexture("LoopBlastPlay", IconTextureSize, PlayDistance);
            PlayIcon = Sprite.Create(playTexture, new Rect(0f, 0f, IconTextureSize, IconTextureSize), new Vector2(0.5f, 0.5f), IconTextureSize);
            PlayIcon.name = "LoopBlastPlay";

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

            rewardGlowTexture = MakeRewardGlowTexture();
            RewardGlow = Sprite.Create(
                rewardGlowTexture, new Rect(0f, 0f, RewardGlowTextureSize, RewardGlowTextureSize), new Vector2(0.5f, 0.5f), RewardGlowTextureSize);
            RewardGlow.name = "LoopBlastRewardGlow";

            outlineMaterial = MakeOutlineMaterial(font, "LoopBlastTextOutline");
            numberOutlineMaterial = MakeOutlineMaterial(art.NumberFont, "LoopBlastNumberOutline");
            uiOutlineMaterial = MakeOutlineMaterial(art.UiFont, "LoopBlastUiOutline");
        }

        /// <summary>
        /// Destroys the generated textures, sprites and materials; the assets
        /// themselves stay. Safe to call more than once: later calls do nothing.
        /// </summary>
        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;
            DestroyIfAny(Square);
            DestroyIfAny(texture);
            DestroyIfAny(RoundedSquare);
            DestroyIfAny(roundedTexture);
            DestroyIfAny(Circle);
            DestroyIfAny(circleTexture);
            DestroyIfAny(Chevron);
            DestroyIfAny(chevronTexture);
            DestroyIfAny(PlayIcon);
            DestroyIfAny(playTexture);
            DestroyIfAny(uiOutlineMaterial);
            DestroyIfAny(panelTextMaterial);
            DestroyIfAny(FadeRamp);
            DestroyIfAny(fadeTexture);
            DestroyIfAny(BackgroundGradient);
            DestroyIfAny(gradientTexture);
            DestroyIfAny(Glow);
            DestroyIfAny(glowTexture);
            DestroyIfAny(RewardGlow);
            DestroyIfAny(rewardGlowTexture);
            ReleaseEffectSprites();
            DestroyIfAny(SnakeShadowMaterial);
            DestroyIfAny(outlineMaterial);
            DestroyIfAny(numberOutlineMaterial);
            DestroyIfAny(countMaterial);
            DestroyIfAny(SnakeMaterial);
            Square = null;
            texture = null;
            RoundedSquare = null;
            roundedTexture = null;
            Circle = null;
            circleTexture = null;
            Chevron = null;
            chevronTexture = null;
            Icons = null;
            Kit = null;
            uiOutlineMaterial = null;
            panelTextMaterial = null;
            FadeRamp = null;
            fadeTexture = null;
            BackgroundGradient = null;
            gradientTexture = null;
            Glow = null;
            glowTexture = null;
            RewardGlow = null;
            rewardGlowTexture = null;
            SnakeShadowMaterial = null;
            outlineMaterial = null;
            numberOutlineMaterial = null;
            countMaterial = null;
            Counts = null;
            SnakeMaterial = null;
            SpriteMaterial = null;
            Art = null;
        }

        /// <summary>
        /// Creates a square of <paramref name="size"/> world units under
        /// <paramref name="parent"/>. The size is the GameObject's scale, so give a
        /// square no children that should keep their own size.
        /// </summary>
        public SpriteRenderer MakeSquare(Transform parent, string name, Color color, Vector2 size, int sortingOrder)
        {
            var renderer = MakeSprite(parent, name, Square, color, sortingOrder);
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            return renderer;
        }

        /// <summary>Creates a simple SpriteRenderer showing <paramref name="sprite"/> under <paramref name="parent"/>, at scale 1.</summary>
        public SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Color color, int sortingOrder)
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
        public SpriteRenderer MakeTinted(Transform parent, string name, Sprite sprite, Color color, int sortingOrder)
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
        public SpriteRenderer MakeShadow(SpriteRenderer owner, int sortingOrder)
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
        public SpriteRenderer MakeSliced(Transform parent, string name, Sprite sprite, Color color, int sortingOrder)
        {
            var renderer = MakeSprite(parent, name, sprite, color, sortingOrder);
            renderer.drawMode = SpriteDrawMode.Sliced;
            return renderer;
        }

        /// <summary>Creates a sliced <see cref="RoundedSquare"/>; size it with <see cref="SetRoundedRect"/>.</summary>
        public SpriteRenderer MakeRounded(Transform parent, string name, Color color, int sortingOrder) =>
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

        /// <summary>Creates a sliced pill of the UI kit (Module 40) <paramref name="size"/> world units in its parent's space.</summary>
        public SpriteRenderer MakePill(Transform parent, string name, Vector2 size, int sortingOrder)
        {
            var renderer = MakeSliced(parent, name, Kit.Pill, Color.white, sortingOrder);
            SetSlice(renderer, KitSlice.ByHeight(renderer.sprite.bounds.size, size));
            return renderer;
        }

        /// <summary>Resizes a <see cref="MakePill"/> renderer.</summary>
        public static void SetPillSize(SpriteRenderer pill, Vector2 size) => SetSlice(pill, KitSlice.ByHeight(pill.sprite.bounds.size, size));

        /// <summary>
        /// Creates a toy part (Module 43) whose face is <paramref name="faceSize"/> world units around
        /// <paramref name="faceCenter"/> in its parent's space: sliced across when the part has a border (its height is
        /// the drawn one, only the width stretches), at one scale by the face's width otherwise. Module 45: a part whose
        /// border has a top or bottom (the dialog panels, the cream card) is sliced both ways at
        /// <paramref name="bothWaysScale"/> (<see cref="ToyFace.StretchBoth"/>).
        /// </summary>
        public SpriteRenderer MakeToy(Transform parent, string name, ToySprite part, Vector2 faceSize, Vector2 faceCenter, int sortingOrder,
            float bothWaysScale = 1f)
        {
            var renderer = part.Sprite.border == Vector4.zero
                ? MakeSprite(parent, name, part.Sprite, Color.white, sortingOrder)
                : MakeSliced(parent, name, part.Sprite, Color.white, sortingOrder);
            SetToyFace(renderer, part, faceSize, faceCenter, bothWaysScale);
            return renderer;
        }

        /// <summary>
        /// Moves and resizes a <see cref="MakeToy"/> renderer, or shows another part of the same kind in it. A part sliced
        /// both ways is drawn at <paramref name="bothWaysScale"/>; the other rules ignore it.
        /// </summary>
        public static void SetToyFace(SpriteRenderer renderer, ToySprite part, Vector2 faceSize, Vector2 faceCenter, float bothWaysScale = 1f)
        {
            if (renderer.sprite != part.Sprite)
            {
                renderer.sprite = part.Sprite;
            }

            var pixelsPerUnit = part.Sprite.pixelsPerUnit;
            ToyPlacement placement;
            if (renderer.drawMode == SpriteDrawMode.Sliced)
            {
                var border = part.Sprite.border;
                placement = ToyFace.IsSlicedBothWays(border)
                    ? part.Face.StretchBoth(faceSize, pixelsPerUnit, bothWaysScale, border)
                    : part.Face.Stretch(faceSize, pixelsPerUnit);
                renderer.size = placement.Size;
            }
            else
            {
                placement = part.Face.Fit(faceSize.x, pixelsPerUnit);
            }

            renderer.transform.localScale = new Vector3(placement.Scale, placement.Scale, 1f);
            renderer.transform.localPosition = faceCenter + placement.Offset;
        }

        /// <summary>
        /// The toy navy plate (Module 43) under side buttons and nodes, <paramref name="faceSize"/> around
        /// <paramref name="faceCenter"/>; give it a new width with <see cref="SetToyFace"/>.
        /// </summary>
        public SpriteRenderer MakePlate(Transform parent, string name, Vector2 faceSize, Vector2 faceCenter, int sortingOrder) =>
            MakeToy(parent, name, Kit.ToyPlate, faceSize, faceCenter, sortingOrder);

        /// <summary>
        /// Shows a loss's picture in <paramref name="renderer"/> (a simple renderer), in a square box of
        /// <paramref name="side"/> centred at <paramref name="center"/>: the Lock fitted inside the box for "Locked", or
        /// for "Out of space" the empty toy Slot well (Module 44 follow-up, the level's own Slot) placed by its face at
        /// the box's width, its aspect kept. Used by the continue offer and the loss overlay.
        /// </summary>
        public void ShowLossArt(SpriteRenderer renderer, bool isLocked, float side, Vector2 center)
        {
            if (isLocked)
            {
                renderer.sprite = Art.Lock;
                renderer.transform.localScale = FitInside(renderer.sprite, side);
                renderer.transform.localPosition = center;
                return;
            }

            SetToyFace(renderer, Kit.ToySlot, new Vector2(side, side), center);
        }

        /// <summary>Gives a <see cref="MakeSliced"/> renderer the scale and size of <paramref name="slice"/>.</summary>
        public static void SetSlice(SpriteRenderer renderer, in KitSlice slice)
        {
            renderer.transform.localScale = new Vector3(slice.Scale, slice.Scale, 1f);
            renderer.size = slice.Size;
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

        /// <summary>The local scale that fits <paramref name="sprite"/> inside a <paramref name="box"/>, keeping its aspect (Module 44).</summary>
        public static Vector3 FitInside(Sprite sprite, Vector2 box)
        {
            var scale = FitInsideScale(sprite.bounds.size, box);
            return new Vector3(scale, scale, 1f);
        }

        /// <summary>The uniform scale that fits a <paramref name="size"/> inside a <paramref name="box"/>: the tighter of its two sides.</summary>
        public static float FitInsideScale(Vector2 size, Vector2 box) =>
            Mathf.Min(box.x / Mathf.Max(size.x, 1e-6f), box.y / Mathf.Max(size.y, 1e-6f));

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

        // Builds Counts after Initialize: one outlined number material with config's count outline, shared by every
        // count, and the number font's metrics. Released by Dispose.
        private void SetUpCounts(EffectsConfig config)
        {
            DestroyIfAny(countMaterial);
            countMaterial = MakeOutlineMaterial(Art.NumberFont, "LoopBlastCountOutline", config.CountOutlineWidth, config.CountOutlineColor);
            Counts = new CountStyle(Art.NumberFont, countMaterial, config);
        }

        // Cuts the Lock into shackle and body, and the Ice and the Plank each into an iceColumns x iceRows grid of
        // shards (Module 22 pass 2, Module 25), as sprites sharing the gameplay atlas texture, so they batch with the
        // rest. A sprite whose atlas rect differs from its own size (trimmed) is not cut, and its effect falls back:
        // the Lock fades whole, the Ice or Plank slab just disappears.
        private void CutEffectSprites(int iceColumns, int iceRows)
        {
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

            if (iceColumns <= 0 || iceRows <= 0)
            {
                return;
            }

            IceShardColumns = iceColumns;
            iceShards = CutGrid(Art.Ice, iceColumns, iceRows, "LoopBlastIceShard");

            // The Plank breaks like Ice (Module 25), into the same grid of its own image.
            plankShards = CutGrid(Art.Plank, iceColumns, iceRows, "LoopBlastPlankShard");
        }

        // The sprite cut into a columns x rows grid, row by row from the top-left, sharing its (atlas) texture;
        // empty when it is trimmed in the atlas and cannot be cut.
        private static Sprite[] CutGrid(Sprite sprite, int columns, int rows, string namePrefix)
        {
            if (!TryGetFullRect(sprite, out var fullRect))
            {
                return new Sprite[0];
            }

            var pieces = new Sprite[columns * rows];
            var pieceWidth = fullRect.width / columns;
            var pieceHeight = fullRect.height / rows;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    // Row 0 is the top; texture rects grow upward.
                    var rect = new Rect(fullRect.x + column * pieceWidth, fullRect.yMax - (row + 1) * pieceHeight, pieceWidth, pieceHeight);
                    var piece = Sprite.Create(sprite.texture, rect, new Vector2(0.5f, 0.5f), sprite.pixelsPerUnit);
                    piece.name = namePrefix + (row * columns + column);
                    pieces[row * columns + column] = piece;
                }
            }

            return pieces;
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

        private void ReleaseEffectSprites()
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
        private static Texture2D MakeGlowTexture() =>
            MakeRadialTexture("LoopBlastGlow", GlowTextureSize, GlowCoreFraction, outer => Mathf.Pow(1f - outer, GlowFalloffPower));

        private static Texture2D MakeRewardGlowTexture() =>
            MakeRadialTexture("LoopBlastRewardGlow", RewardGlowTextureSize, RewardIconLayout.GlowCoreFraction, RewardIconLayout.GlowFalloff);

        // A white disc whose alpha is 1 inside coreFraction of the radius and falloff(t) beyond, t running 0..1 to the rim.
        private static Texture2D MakeRadialTexture(string name, int size, float coreFraction, Func<float, float> falloff)
        {
            var glow = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) / size - 0.5f;
                    var dy = (y + 0.5f) / size - 0.5f;
                    var radius = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    var outer = Mathf.Clamp01((radius - coreFraction) / (1f - coreFraction));
                    glow.SetPixel(x, y, new Color(1f, 1f, 1f, falloff(outer)));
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

        // A filled triangle pointing right: inside all three edges; the largest edge distance is a close enough signed
        // distance for the one-pixel soft edge.
        private static float PlayDistance(float u, float v, int size)
        {
            var point = new Vector2(u, v);
            var top = new Vector2(PlayLeftX, 0.5f + PlayHalfHeight);
            var bottom = new Vector2(PlayLeftX, 0.5f - PlayHalfHeight);
            var tip = new Vector2(PlayTipX, 0.5f);
            var left = PlayLeftX - u;
            var upper = EdgeDistance(point, top, tip);
            var lower = EdgeDistance(point, tip, bottom);
            return Mathf.Max(left, Mathf.Max(upper, lower)) * size;
        }

        // Signed distance from the line a->b, positive on its left: outside for the triangle top -> tip -> bottom,
        // which turns clockwise.
        private static float EdgeDistance(Vector2 point, Vector2 a, Vector2 b)
        {
            var edge = (b - a).normalized;
            var normal = new Vector2(-edge.y, edge.x);
            return Vector2.Dot(point - a, normal);
        }

        private static float SegmentDistance(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(point, a + ab * t);
        }

        // Destroy in play; outside play (an Edit Mode test or an editor tool owning an instance) Destroy is not
        // allowed, so DestroyImmediate. Only objects this library created are passed here.
        private static void DestroyIfAny(UnityEngine.Object value)
        {
            if (value == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(value);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(value);
            }
        }

        /// <summary>
        /// Creates a centred, non-wrapping world-space text with the shared outline
        /// material. Never change outline settings on the returned text; that would
        /// instantiate a material per label.
        /// </summary>
        public TextMeshPro MakeText(Transform parent, string name, float fontSize, int sortingOrder) =>
            MakeText(parent, name, fontSize, sortingOrder, TMP_Settings.defaultFontAsset, outlineMaterial);

        /// <summary>
        /// Creates a text like <see cref="MakeText(Transform, string, float, int)"/>
        /// in the number font (Fredoka) with its one shared outline material: Bot
        /// Ammo and "?", element numbers, the Tube count and booster counts.
        /// </summary>
        public TextMeshPro MakeNumberText(Transform parent, string name, float fontSize, int sortingOrder) =>
            MakeText(parent, name, fontSize, sortingOrder, Art.NumberFont, numberOutlineMaterial);

        /// <summary>
        /// Creates a text like <see cref="MakeText(Transform, string, float, int)"/> in the UI font (Fredoka, D51)
        /// with its one shared outline material: menu words, buttons, dialog titles and the level label (Module 31).
        /// </summary>
        public TextMeshPro MakeUiText(Transform parent, string name, float fontSize, int sortingOrder) =>
            MakeText(parent, name, fontSize, sortingOrder, Art.UiFont, uiOutlineMaterial);

        /// <summary>
        /// Creates a text like <see cref="MakeText(Transform, string, float, int)"/> in the UI kit's display font (Lilita
        /// One, Module 40) with its one shared, outlined material asset. Needs <see cref="Kit"/>.
        /// </summary>
        public TextMeshPro MakeDisplayText(Transform parent, string name, float fontSize, int sortingOrder) =>
            MakeText(parent, name, fontSize, sortingOrder, Kit.DisplayFont, Kit.DisplayMaterial);

        /// <summary>
        /// Creates a white text in the display font with the shared panel text style (Module 45 follow-up): a thicker navy
        /// outline and a hard navy drop under it, from <paramref name="config"/>, so headlines and lines read on the blue,
        /// red and magenta dialog panels. One material for every such text, made from the display material the first time
        /// a dialog is built (never during play) and released by <see cref="Dispose"/>. Needs <see cref="Kit"/>.
        /// </summary>
        public TextMeshPro MakePanelText(Transform parent, string name, float fontSize, int sortingOrder, UiConfig config)
        {
            if (panelTextMaterial == null)
            {
                panelTextMaterial = MakePanelTextMaterial(Kit.DisplayMaterial, config);
            }

            var text = MakeText(parent, name, fontSize, sortingOrder, Kit.DisplayFont, panelTextMaterial);
            text.color = config.ButtonTextColor;
            return text;
        }

        /// <summary>
        /// Creates a text in the cream card style (Module 45 second follow-up, D80 and ART-STYLE section 2): the body font
        /// (Fredoka Bold) with its own plain face material, no outline and no drop, in <paramref name="color"/> (navy
        /// UiConfig cardTextColor; the loss "-1" keeps its red). Every label, number, timer and amount on a cream card is
        /// drawn this way; Lilita One stays for white outlined text on colour. The material is the font asset's own, so
        /// nothing is created.
        /// </summary>
        public TextMeshPro MakeCardText(Transform parent, string name, float fontSize, int sortingOrder, Color color)
        {
            var text = MakeText(parent, name, fontSize, sortingOrder, Art.UiFont, CardTextMaterial);
            text.color = color;
            return text;
        }

        /// <summary>The cream card style's material: the body font asset's own plain material (no outline, no underlay).</summary>
        public Material CardTextMaterial => Art.UiFont.material;

        /// <summary>The cream card style's font: the body font (Fredoka Bold).</summary>
        public TMP_FontAsset CardTextFont => Art.UiFont;

        /// <summary>Test hook (Module 45 follow-up): the panel text style's material, or null before the first panel text.</summary>
        internal Material PanelTextMaterial => panelTextMaterial;

        // A copy of the display material with the panel text style's outline and drop (TMP outline and underlay).
        private static Material MakePanelTextMaterial(Material display, UiConfig config)
        {
            var material = new Material(display) { name = "LoopBlastPanelText" };
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, config.PanelTextOutlineWidth);
            material.SetColor(ShaderUtilities.ID_OutlineColor, config.PanelTextOutlineColor);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, config.PanelTextDropOffset.x);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, config.PanelTextDropOffset.y);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, config.PanelTextDropDilate);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, config.PanelTextDropSoftness);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, config.PanelTextDropColor);
            ShaderUtilities.UpdateShaderRatios(material);
            return material;
        }

        // One outline material per font, shared by every label in that font.
        private static Material MakeOutlineMaterial(TMP_FontAsset font, string name) =>
            MakeOutlineMaterial(font, name, Layout.TextOutlineWidth, Layout.TextOutlineColor);

        private static Material MakeOutlineMaterial(TMP_FontAsset font, string name, float outlineWidth, Color outlineColor)
        {
            var material = new Material(font.material) { name = name };
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            material.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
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
    }
}
