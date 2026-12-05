using LoopBlast.Meta;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>Which button of the result overlay a press hit.</summary>
    public enum OverlayButton
    {
        /// <summary>None.</summary>
        None,

        /// <summary>The main button: Play again or Continue after a win, Retry after a loss.</summary>
        Primary,

        /// <summary>The loss result's Map button (only when the Menu scene hosts the level).</summary>
        Secondary
    }

    /// <summary>
    /// The end-of-level result (Module 31 restyle of Module 12a's overlay): a
    /// full-screen dim and a kit dialog (Module 41) with the title and its buttons,
    /// shown on Won or Lost with the same timing and titles as before. Run on its
    /// own, the Game scene keeps one button that restarts the level; hosted by the
    /// Menu scene, a win shows Continue and a loss shows Retry and Map. On Hard and
    /// Very Hard levels the frame and the ribbon take the tier's images (D65, <see cref="DialogTint"/>).
    /// Module 45 (D80): the toy panel and title plate (tier coloured), the toy buttons, the loss line white.
    /// </summary>
    public sealed class OverlayView
    {
        /// <summary>Title after a win.</summary>
        public const string WonTitle = "Level complete";

        /// <summary>Button label after a win when the level runs on its own: restart it.</summary>
        public const string WonButton = "Play again";

        /// <summary>Button label after a win when the map hosts the level: back to the map.</summary>
        public const string ContinueButton = "Continue";

        /// <summary>Title after a Slot overflow loss (MECHANICS 7).</summary>
        public const string SlotOverflowTitle = "Out of space!";

        /// <summary>Title after a stall loss (D15), presented as Locked (D23).</summary>
        public const string StallTitle = "Locked!";

        /// <summary>Button label after a loss.</summary>
        public const string LostButton = "Retry";

        /// <summary>The loss result's second button when the map hosts the level.</summary>
        public const string MapButton = "Map";

        // Module 41 review fixes: the loss panel's parts, top to bottom: the art, the line, the buttons.
        private const int LossParts = 3;

        private readonly Transform root;
        private readonly SpriteRenderer dim;
        private readonly UiDialogFrame frame;
        private readonly UiButton primary;
        private readonly UiButton secondary;
        private readonly UiConfig config;
        private readonly SpriteLibrary sprites;
        private readonly SpriteRenderer lossIcon;
        private readonly TMPro.TextMeshPro lossLine;
        private readonly float lineWidth;
        private readonly float[] partHeights = new float[LossParts];
        private readonly float[] partCenters = new float[LossParts];
        private readonly float wonButtonY;

        /// <summary>True while the overlay is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Test hook: the main button's label.</summary>
        internal string PrimaryLabel { get; private set; }

        /// <summary>Creates the hidden overlay under <paramref name="parent"/>.</summary>
        public OverlayView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            if (config == null)
            {
                throw new System.ArgumentNullException(nameof(config));
            }

            root =new GameObject("Overlay").transform;
            root.SetParent(parent, false);

            dim = sprites.MakeSquare(root, "Dim", Layout.OverlayDimColor, Vector2.one, Layout.Sorting.Overlay);
            var size = UiLayout.ResultPanelSize;
            var panelRoot = new GameObject("Panel").transform;
            panelRoot.SetParent(root, false);
            panelRoot.localPosition = Layout.ResultPanelCenter;
            frame = new UiDialogFrame(panelRoot, sprites, config, size, Layout.Sorting.OverlayContent);

            var buttonY = -size.y / 2f + UiLayout.DialogButtonInset;
            primary = UiButton.MakeKit(panelRoot, "Primary", sprites, config, UiButtonKind.Main, config.DialogButtonSize, Layout.Sorting.OverlayContent);
            primary.SetLocalPosition(new Vector2(0f, buttonY));
            secondary = UiButton.MakeKit(panelRoot, "Secondary", sprites, config, UiButtonKind.Second, config.DialogButtonSize,
                Layout.Sorting.OverlayContent, sprites.Kit.IconHome);
            secondary.SetLabel(MapButton);
            secondary.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, buttonY));
            secondary.SetVisible(false);
            wonButtonY = buttonY;

            // Module 41 review fixes: a loss shows the continue offer's art and line (Slot or Lock), made here once.
            this.config = config;
            this.sprites = sprites;
            lossIcon = sprites.MakeSprite(panelRoot, "LossIcon", sprites.Kit.ToySlot.Sprite, Color.white, Layout.Sorting.OverlayContent + UiLayout.DialogLayer.Icon);
            lossIcon.gameObject.SetActive(false);
            // Module 45 (D80): a short line on the panel, white display font with its outline.
            // Module 45 follow-up: the panel line size in the shared panel text style; it wraps and the panel grows with it.
            lossLine = sprites.MakePanelText(panelRoot, "LossLine", config.PanelLineFontSize, Layout.Sorting.OverlayContent + UiLayout.DialogLayer.Text,
                config);
            lossLine.textWrappingMode = TMPro.TextWrappingModes.Normal;
            lineWidth = size.x - 2f * UiLayout.DialogButtonInset;
            lossLine.rectTransform.sizeDelta = new Vector2(lineWidth, Layout.TextBoxHeight);
            lossLine.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        /// <summary>Test hook (Module 41 review fixes): the loss line as drawn; empty on a win.</summary>
        internal string LossLineShown => lossLine.gameObject.activeSelf ? lossLine.text : string.Empty;

        /// <summary>Test hook: the loss art shown, or null on a win.</summary>
        internal Sprite LossIconShown => lossIcon.gameObject.activeSelf ? lossIcon.sprite : null;

        /// <summary>Test hook (Module 45): the panel's sprite.</summary>
        internal Sprite FrameSprite => frame.PanelSprite;

        /// <summary>Test hook (Module 45): the main button's face sprite.</summary>
        internal Sprite PrimarySprite => primary.FaceSprite;

        /// <summary>Test hook: the main button's centre.</summary>
        internal Vector2 PrimaryPosition => primary.Root.localPosition;

        /// <summary>Shows the win result covering <paramref name="camera"/>'s view; Continue when <paramref name="isHosted"/>, else Play again.</summary>
        public void ShowWon(Camera camera, bool isHosted)
        {
            lossIcon.gameObject.SetActive(false);
            lossLine.gameObject.SetActive(false);
            frame.SetSize(UiLayout.ResultPanelSize);
            PlaceButtons(wonButtonY);
            Show(camera, WonTitle, isHosted ? ContinueButton : WonButton, false);
        }

        /// <summary>
        /// Shows the loss result with the title for <paramref name="reason"/>; Retry, and Map when <paramref name="isHosted"/>.
        /// Module 41 review fixes: under the ribbon the continue offer's art (the Slot, since Module 44 the toy Slot well,
        /// or the Lock for Locked) and its
        /// line, the panel sized to them with one even gap (<see cref="DialogLayout.Stack"/>).
        /// </summary>
        public void ShowLost(Camera camera, LossReason reason, bool isHosted)
        {
            var kind = reason == LossReason.Stall ? LoopBlast.UI.LossKind.Locked : LoopBlast.UI.LossKind.OutOfSpace;
            lossLine.SetText(LoopBlast.UI.ContinueOfferPresenter.LineOf(kind));
            lossIcon.gameObject.SetActive(true);
            lossLine.gameObject.SetActive(true);

            partHeights[0] = UiLayout.ContinueIconSize;
            partHeights[1] = Mathf.Max(lossLine.GetPreferredValues(lossLine.text, lineWidth, float.PositiveInfinity).y,
                UiLayout.LineHeight(config.PanelLineFontSize));
            partHeights[2] = DialogLayout.ButtonPart(config.DialogButtonSize.y);
            var height = DialogLayout.Stack(partHeights, LossParts, config.DialogStackGap, config.DialogTitleStackDrop, config.DialogTitleFaceHeight,
                config.DialogPadding.y, partCenters);
            frame.SetSize(new Vector2(UiLayout.ResultPanelSize.x, height));
            sprites.ShowLossArt(lossIcon, kind == LoopBlast.UI.LossKind.Locked, UiLayout.ContinueIconSize, new Vector2(0f, partCenters[0]));
            lossLine.rectTransform.sizeDelta = new Vector2(lineWidth, partHeights[1]);
            lossLine.transform.localPosition = new Vector2(0f, partCenters[1]);
            PlaceButtons(DialogLayout.ButtonInStack(partCenters[2]));
            Show(camera, reason == LossReason.Stall ? StallTitle : SlotOverflowTitle, LostButton, isHosted);
        }

        private void PlaceButtons(float y)
        {
            primary.SetLocalPosition(new Vector2(primary.Root.localPosition.x, y));
            secondary.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, y));
        }

        /// <summary>Hides the overlay.</summary>
        public void Hide() => root.gameObject.SetActive(false);

        /// <summary>The level's tier: the frame and the ribbon take its images on Hard and Very Hard levels (D65, <see cref="DialogTint"/>).</summary>
        public void SetTier(DifficultyTier value) => frame.SetTier(value);

        /// <summary>Which button <paramref name="worldPoint"/> is on; None while hidden.</summary>
        public OverlayButton HitButton(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return OverlayButton.None;
            }

            if (primary.Contains(worldPoint))
            {
                return OverlayButton.Primary;
            }

            return secondary.Contains(worldPoint) ? OverlayButton.Secondary : OverlayButton.None;
        }

        /// <summary>After a screen change (Module 27): the dim of a showing overlay covers <paramref name="camera"/>'s new view.</summary>
        public void Refit(Camera camera)
        {
            if (IsVisible)
            {
                FitDim(camera);
            }
        }

        // The dim is sized to the camera so it covers any aspect.
        private void FitDim(Camera camera)
        {
            var height = camera.orthographicSize * 2f;
            dim.transform.localPosition = (Vector2)camera.transform.position;
            dim.transform.localScale = new Vector3(height * camera.aspect, height, 1f);
        }

        private void Show(Camera camera, string titleText, string buttonText, bool hasSecondary)
        {
            FitDim(camera);
            frame.SetTitle(titleText);
            PrimaryLabel = buttonText;
            primary.SetLabel(buttonText);
            secondary.SetVisible(hasSecondary);
            var y = primary.Root.localPosition.y;
            primary.SetLocalPosition(new Vector2(hasSecondary ? UiLayout.DialogButtonSpacing / 2f : 0f, y));
            root.gameObject.SetActive(true);
        }
    }
}
