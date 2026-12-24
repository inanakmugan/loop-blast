using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Every gameplay sprite and texture the views draw, plus the few values
    /// measured from the source images that placing them needs. Written only
    /// by Loop Blast > Art > Build Gameplay Sprites (D49); GameBootstrap hands
    /// it to <see cref="SpriteLibrary"/>, and the game refuses to start while
    /// any entry is missing.
    /// </summary>
    public sealed class GameplaySprites : ScriptableObject
    {
        [SerializeField] private Sprite botBody;
        [SerializeField] private Sprite botHidden;
        [SerializeField] private Sprite botSuper;
        [SerializeField] private Sprite botSilhouette;
        [SerializeField] private Sprite cube;
        [SerializeField] private Sprite hardPixel;
        [SerializeField] private Sprite wall;
        [SerializeField] private Sprite ice;
        [SerializeField] private Sprite pipe;
        [SerializeField] private Sprite doorBar;
        [SerializeField] private Sprite doorHousing;
        [SerializeField] private Sprite snakeHead;
        [SerializeField] private Sprite snakeNest;
        [SerializeField] private Sprite key;
        [SerializeField] private Sprite lockSprite;
        [SerializeField] private Sprite tray;
        [SerializeField] private Sprite boosterAddTray;
        [SerializeField] private Sprite boosterHand;
        [SerializeField] private Sprite boosterShuffle;
        [SerializeField] private Sprite boosterSuper;
        [SerializeField] private Texture2D snakeBody;
        [SerializeField] private float botBodyWidthFraction = 0.8f;
        [SerializeField] private Vector2 pipeHoleCenter = new Vector2(0.5f, 0.5f);
        [SerializeField] private TMP_FontAsset numberFont;
        [SerializeField] private Material tintedMaterial;
        [SerializeField] private Material tintedMeshMaterial;
        [SerializeField] private Vector2 snakeNestHoleCenter = new Vector2(0.5f, 0.5f);
        [SerializeField] private Vector2 doorHousingSlotCenter = new Vector2(1f, 0.5f);
        [SerializeField] private float snakeHeadBackFraction = 1f;
        [SerializeField] private Sprite plank;
        [SerializeField] private Sprite hammer;
        [SerializeField] private TMP_FontAsset uiFont;

        /// <summary>Tinted Bot, top-down, facing up, on the shared Bot canvas.</summary>
        public Sprite BotBody => botBody;

        /// <summary>The fixed grey hidden ("?") Bot, same canvas.</summary>
        public Sprite BotHidden => botHidden;

        /// <summary>The fixed gold Super Shooter Bot, same canvas.</summary>
        public Sprite BotSuper => botSuper;

        /// <summary>bot_body's shape in white: the Hand-mode outline.</summary>
        public Sprite BotSilhouette => botSilhouette;

        /// <summary>Tinted Cube.</summary>
        public Sprite Cube => cube;

        /// <summary>Tinted Hard Pixel, 9-slice.</summary>
        public Sprite HardPixel => hardPixel;

        /// <summary>Fixed Wall block, one per Cell.</summary>
        public Sprite Wall => wall;

        /// <summary>Fixed Ice slab, 9-slice.</summary>
        public Sprite Ice => ice;

        /// <summary>
        /// Fixed wooden Plank (D56), 9-slice: frame, screws and the boards' rounded corners in the border. Its
        /// natural size is two Cells, so a 2x2 Plank shows the image as drawn.
        /// </summary>
        public Sprite Plank => plank;

        /// <summary>Fixed Hammer (D56), drawn tilted with its head at the top right.</summary>
        public Sprite Hammer => hammer;

        /// <summary>Tinted Pipe with its hole, drawn at any side from 3 to 8 Cells by uniform scaling (D62).</summary>
        public Sprite Pipe => pipe;

        /// <summary>Tinted Door bar, 1 unit thick, sliced along its length.</summary>
        public Sprite DoorBar => doorBar;

        /// <summary>Tinted Door housing, slot on its right.</summary>
        public Sprite DoorHousing => doorHousing;

        /// <summary>Tinted Snake head facing right, cut where it widens out of its neck, its back edge faded for the blend.</summary>
        public Sprite SnakeHead => snakeHead;

        /// <summary>Tinted Snake nest, opening on its left.</summary>
        public Sprite SnakeNest => snakeNest;

        /// <summary>Fixed Key.</summary>
        public Sprite Key => key;

        /// <summary>Fixed Lock.</summary>
        public Sprite Lock => lockSprite;

        /// <summary>The Tray on the Conveyor and at the Gate.</summary>
        public Sprite Tray => tray;

        /// <summary>Add Tray booster icon.</summary>
        public Sprite BoosterAddTray => boosterAddTray;

        /// <summary>Hand booster icon.</summary>
        public Sprite BoosterHand => boosterHand;

        /// <summary>Shuffle booster icon.</summary>
        public Sprite BoosterShuffle => boosterShuffle;

        /// <summary>Super Shooter booster icon.</summary>
        public Sprite BoosterSuper => boosterSuper;

        /// <summary>Snake body, whole scale periods, Repeat wrap; its height is the body thickness.</summary>
        public Texture2D SnakeBody => snakeBody;

        /// <summary>Width of the Bot's body (treads included) as a fraction of its canvas, measured from bot_body.</summary>
        public float BotBodyWidthFraction => botBodyWidthFraction;

        /// <summary>Centre of the Pipe's hole as a fraction of the sprite, from its top-left corner.</summary>
        public Vector2 PipeHoleCenter => pipeHoleCenter;

        /// <summary>The static Fredoka font asset for every number on a Bot, element, Tube and booster.</summary>
        public TMP_FontAsset NumberFont => numberFont;

        /// <summary>
        /// The static Fredoka font asset for words (Module 31, D51): menus, buttons, dialog and level labels; the
        /// printable ASCII set and the letters of player names. It is also TMP's default font (Module 54), so a character
        /// it lacks has no other font to come from.
        /// </summary>
        public TMP_FontAsset UiFont => uiFont;

        /// <summary>
        /// The LoopBlast/Tinted Sprite material: every tinted sprite (packed shade map and gloss mask) draws with it;
        /// fixed-colour sprites keep the plain sprite material. Never for a MeshRenderer: see <see cref="TintedMeshMaterial"/>.
        /// </summary>
        public Material TintedMaterial => tintedMaterial;

        /// <summary>
        /// The LoopBlast/Tinted Mesh material (Module 54), which the Snake strips' materials are copied from: the same
        /// picture without the per-sprite tint and flip, which Unity fills for SpriteRenderers only.
        /// </summary>
        public Material TintedMeshMaterial => tintedMeshMaterial;

        /// <summary>Centre of the Snake nest's hole as a fraction of the sprite, from its top-left corner; the body ends there.</summary>
        public Vector2 SnakeNestHoleCenter => snakeNestHoleCenter;

        /// <summary>Centre of the Door housing's slot as a fraction of the sprite, from its top-left corner; the bar ends there.</summary>
        public Vector2 DoorHousingSlotCenter => doorHousingSlotCenter;

        /// <summary>The Snake head's thickness at its back edge as a fraction of the head sprite's height; the view makes that edge as thick as the body.</summary>
        public float SnakeHeadBackFraction => snakeHeadBackFraction;

        /// <summary>Names of the entries that are not assigned; empty when the asset is complete.</summary>
        public IReadOnlyList<string> MissingEntries()
        {
            var missing = new List<string>();
            Check(missing, botBody, nameof(botBody));
            Check(missing, botHidden, nameof(botHidden));
            Check(missing, botSuper, nameof(botSuper));
            Check(missing, botSilhouette, nameof(botSilhouette));
            Check(missing, cube, nameof(cube));
            Check(missing, hardPixel, nameof(hardPixel));
            Check(missing, wall, nameof(wall));
            Check(missing, ice, nameof(ice));
            Check(missing, plank, nameof(plank));
            Check(missing, hammer, nameof(hammer));
            Check(missing, pipe, nameof(pipe));
            Check(missing, doorBar, nameof(doorBar));
            Check(missing, doorHousing, nameof(doorHousing));
            Check(missing, snakeHead, nameof(snakeHead));
            Check(missing, snakeNest, nameof(snakeNest));
            Check(missing, key, nameof(key));
            Check(missing, lockSprite, nameof(lockSprite));
            Check(missing, tray, nameof(tray));
            Check(missing, numberFont, nameof(numberFont));
            Check(missing, uiFont, nameof(uiFont));
            Check(missing, tintedMaterial, nameof(tintedMaterial));
            Check(missing, tintedMeshMaterial, nameof(tintedMeshMaterial));
            Check(missing, boosterAddTray, nameof(boosterAddTray));
            Check(missing, boosterHand, nameof(boosterHand));
            Check(missing, boosterShuffle, nameof(boosterShuffle));
            Check(missing, boosterSuper, nameof(boosterSuper));
            Check(missing, snakeBody, nameof(snakeBody));
            return missing;
        }

        private static void Check(List<string> missing, Object value, string name)
        {
            if (value == null)
            {
                missing.Add(name);
            }
        }
    }
}
