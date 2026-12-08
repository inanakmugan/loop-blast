using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The sorting orders a node's parts are drawn at (the map's page, or a dialog's layers).</summary>
    public readonly struct MapNodeOrders
    {
        /// <summary>Creates the orders.</summary>
        public MapNodeOrders(int pad, int icon, int text)
        {
            Pad = pad;
            Icon = icon;
            Text = text;
        }

        /// <summary>The map's orders (Module 40).</summary>
        public static MapNodeOrders Map => new MapNodeOrders(UiLayout.Sorting.Node, UiLayout.Sorting.NodeIcon, UiLayout.Sorting.NodeText);

        /// <summary>The orders inside a dialog drawn from <paramref name="baseOrder"/> (Module 50: Level Select).</summary>
        public static MapNodeOrders InDialog(int baseOrder) =>
            new MapNodeOrders(baseOrder + UiLayout.DialogLayer.ButtonFace, baseOrder + UiLayout.DialogLayer.Icon, baseOrder + UiLayout.DialogLayer.Text);

        /// <summary>The node's toy image.</summary>
        public int Pad { get; }

        /// <summary>The check and the tier label's plate.</summary>
        public int Icon { get; }

        /// <summary>The number and the tier label's words.</summary>
        public int Text { get; }
    }

    /// <summary>
    /// One map node's renderers, built once (Module 40; shared since Module 50 by the map and Level Select): the toy node
    /// image of its state and tier, the level number, the check, and on Hard and Very Hard levels "Hard" or "Very Hard" on
    /// a navy toy plate over the node's lower edge. Its root is the face's centre. The map shows it by
    /// <see cref="Show(MapNodeState)"/>; Level Select chooses the image, the number and the check itself
    /// (<see cref="Show(MapNodeState, bool, bool)"/>) and moves the check to the node's corner (<see cref="PlaceCheck"/>).
    /// </summary>
    public sealed class MapNodeParts
    {
        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly Transform root;
        private readonly SpriteRenderer pad;
        private readonly SpriteRenderer check;
        private readonly TextMeshPro number;
        private readonly DifficultyTier tier;
        private bool isNumberShown = true;
        private bool isCheckShown = true;

        /// <summary>Creates the node of <paramref name="level"/> under <paramref name="parent"/> at <paramref name="center"/>.</summary>
        public MapNodeParts(Transform parent, SpriteLibrary sprites, UiConfig config, int level, Vector2 center, DifficultyTier tier, MapNodeOrders orders)
        {
            this.sprites = sprites;
            this.config = config;
            this.tier = tier;
            Level = level;
            root = new GameObject("Node" + level).transform;
            root.SetParent(parent, false);
            root.localPosition = center;

            pad = sprites.MakeToy(root, "Pad", sprites.Kit.ToyNodeOf(MapNodeState.Locked, tier), FaceBox, Vector2.zero, orders.Pad);
            var lift = new Vector2(0f, config.NodeNumberLift);
            check = sprites.MakeSprite(root, "Check", sprites.Kit.IconCheck, Color.white, orders.Icon);
            check.transform.localScale = SpriteLibrary.FitInside(check.sprite, config.NodeCheckSize);
            check.transform.localPosition = lift;
            number = sprites.MakeDisplayText(root, "Number", config.NodeNumberFontSize, orders.Text);
            number.color = config.ButtonTextColor;
            number.transform.localPosition = lift;
            number.SetText(level.ToString(CultureInfo.InvariantCulture));

            var text = MapPresenter.TierLabel(tier);
            if (text.Length > 0)
            {
                MakeTierLabel(text, MapNodeStyle.LabelColor(tier, config.HardLabelColor, config.VeryHardLabelColor), orders);
            }
        }

        /// <summary>The campaign level.</summary>
        public int Level { get; }

        /// <summary>The level's tier.</summary>
        public DifficultyTier Tier => tier;

        /// <summary>The node's root, the face's centre.</summary>
        public Transform Root => root;

        /// <summary>The state last shown (its image on a Normal level).</summary>
        public MapNodeState State { get; private set; } = (MapNodeState)(-1);

        /// <summary>The scale set last.</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>The node's face at scale 1, from its toy image's aspect.</summary>
        public Vector2 FaceSize { get; private set; }

        /// <summary>Test hook (Module 40): the pad's image now.</summary>
        public Sprite PadSprite => pad.sprite;

        /// <summary>Test hook (Module 40): whether the check shows.</summary>
        public bool IsCheckShown => check.gameObject.activeSelf;

        /// <summary>Test hook (Module 50): whether the number shows.</summary>
        public bool IsNumberShown => number.gameObject.activeSelf;

        /// <summary>Test hook (Module 50): the check's centre in the node.</summary>
        public Vector2 CheckPosition => check.transform.localPosition;

        // A toy node is placed by its face's width; its height follows the image.
        private Vector2 FaceBox => new Vector2(config.NodeSize, config.NodeSize);

        /// <summary>The map's look of <paramref name="state"/> (MapNodeStyle): the check replaces the number on a won node.</summary>
        public void Show(MapNodeState state) =>
            Show(state, MapNodeStyle.IsNumberShown(state), MapNodeStyle.HasCheck(state), MapNodeStyle.NumberAlpha(state, config.LockedNodeDim));

        /// <summary>
        /// The toy image of <paramref name="imageState"/> on this tier, with the number and the check shown as asked
        /// (Module 50: Level Select shows the number on every node and the check beside it on a won one).
        /// </summary>
        public void Show(MapNodeState imageState, bool isNumberOn, bool isCheckOn) => Show(imageState, isNumberOn, isCheckOn, 1f);

        /// <summary>Moves the check to <paramref name="position"/> in the node and fits it inside <paramref name="side"/>.</summary>
        public void PlaceCheck(Vector2 position, float side)
        {
            check.transform.localPosition = position;
            check.transform.localScale = SpriteLibrary.FitInside(check.sprite, side);
        }

        /// <summary>Scales the whole node around its face's centre.</summary>
        public void SetScale(float scale)
        {
            if (scale == Scale)
            {
                return;
            }

            Scale = scale;
            root.localScale = new Vector3(scale, scale, 1f);
        }

        private void Show(MapNodeState state, bool isNumberOn, bool isCheckOn, float numberAlpha)
        {
            if (state == State && isNumberOn == isNumberShown && isCheckOn == isCheckShown)
            {
                return;
            }

            State = state;
            isNumberShown = isNumberOn;
            isCheckShown = isCheckOn;
            var part = sprites.Kit.ToyNodeOf(state, tier);
            SpriteLibrary.SetToyFace(pad, part, FaceBox, Vector2.zero);
            var face = part.Face.Rect;
            FaceSize = new Vector2(config.NodeSize, config.NodeSize * face.height / face.width);
            SetActive(check.gameObject, isCheckOn);
            SetActive(number.gameObject, isNumberOn);
            number.alpha = numberAlpha;
        }

        // "Hard" or "Very Hard" on a navy toy plate over the node's lower edge, as wide as the words need. Module 48: never
        // wider than NodeLabelMaxWidth (a longer label shrinks), so the plate stays clear of the side buttons.
        private void MakeTierLabel(string text, Color color, MapNodeOrders orders)
        {
            var labelRoot = new GameObject("TierLabel").transform;
            labelRoot.SetParent(root, false);
            labelRoot.localPosition = new Vector3(0f, -config.NodeLabelDrop, 0f);
            var label = sprites.MakeDisplayText(labelRoot, "Label", config.NodeLabelFontSize, orders.Text);
            label.color = color;
            label.SetText(text);
            var textWidth = label.GetPreferredValues(text).x;
            var fontSize = KitSlice.FitFontSize(config.NodeLabelFontSize, textWidth, config.PillTextPadding, config.NodeLabelMaxWidth,
                UiConfig.MinTextFontSize);
            if (fontSize < config.NodeLabelFontSize)
            {
                label.fontSize = fontSize;
                textWidth = label.GetPreferredValues(text).x;
            }

            var width = KitSlice.PillWidth(textWidth, config.PillTextPadding, config.NodeLabelMinWidth, config.NodeLabelMaxWidth);
            sprites.MakePlate(labelRoot, "Face", new Vector2(width, config.NodeLabelPillHeight), Vector2.zero, orders.Icon);
        }

        private static void SetActive(GameObject go, bool isActive)
        {
            if (go.activeSelf != isActive)
            {
                go.SetActive(isActive);
            }
        }
    }
}
