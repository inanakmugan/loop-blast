using LoopBlast.Meta;
using LoopBlast.Simulation;
using TMPro;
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
    /// full-screen dim and a D51 panel with the title and its buttons, shown on
    /// Won or Lost with the same timing and titles as before. Run on its own,
    /// the Game scene keeps one button that restarts the level; hosted by the
    /// Menu scene, a win shows Continue and a loss shows Retry and Map. On Hard
    /// and Very Hard levels the panel and buttons take the tier colour (D65).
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

        private readonly UiConfig config;
        private readonly Transform root;
        private readonly SpriteRenderer dim;
        private readonly UiPanel panel;
        private readonly TextMeshPro title;
        private readonly UiButton primary;
        private readonly UiButton secondary;
        private DifficultyTier tier;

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

            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            root = new GameObject("Overlay").transform;
            root.SetParent(parent, false);

            dim = sprites.MakeSquare(root, "Dim", Layout.OverlayDimColor, Vector2.one, Layout.Sorting.Overlay);
            var size = UiLayout.ResultPanelSize;
            var panelRoot = new GameObject("Panel").transform;
            panelRoot.SetParent(root, false);
            panelRoot.localPosition = Layout.ResultPanelCenter;
            panel = new UiPanel(panelRoot, sprites, config, size, Layout.Sorting.OverlayContent);

            title = sprites.MakeUiText(panelRoot, "Title", UiLayout.DialogTitleFontSize, Layout.Sorting.OverlayContent + UiLayout.DialogLayer.Text);
            title.color = config.TextColor;
            title.transform.localPosition = new Vector2(0f, size.y / 2f - UiLayout.DialogTitleInset);

            var buttonY = -size.y / 2f + UiLayout.DialogButtonInset;
            primary = new UiButton(panelRoot, "Primary", sprites, config, UiLayout.DialogButtonSize, UiLayout.ButtonFontSize,
                Layout.Sorting.OverlayContent, false);
            primary.SetLocalPosition(new Vector2(0f, buttonY));
            secondary = new UiButton(panelRoot, "Secondary", sprites, config, UiLayout.DialogButtonSize, UiLayout.ButtonFontSize,
                Layout.Sorting.OverlayContent, true);
            secondary.SetLabel(MapButton);
            secondary.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, buttonY));
            secondary.SetVisible(false);
            ApplyTier();
            root.gameObject.SetActive(false);
        }

        /// <summary>Shows the win result covering <paramref name="camera"/>'s view; Continue when <paramref name="isHosted"/>, else Play again.</summary>
        public void ShowWon(Camera camera, bool isHosted) => Show(camera, WonTitle, isHosted ? ContinueButton : WonButton, false);

        /// <summary>Shows the loss result with the line for <paramref name="reason"/>; Retry, and Map when <paramref name="isHosted"/>.</summary>
        public void ShowLost(Camera camera, LossReason reason, bool isHosted) =>
            Show(camera, reason == LossReason.Stall ? StallTitle : SlotOverflowTitle, LostButton, isHosted);

        /// <summary>Hides the overlay.</summary>
        public void Hide() => root.gameObject.SetActive(false);

        /// <summary>The level's tier: the panel and buttons take its colour on Hard and Very Hard levels (D65).</summary>
        public void SetTier(DifficultyTier value)
        {
            tier = value;
            ApplyTier();
        }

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
            title.SetText(titleText);
            PrimaryLabel = buttonText;
            primary.SetLabel(buttonText);
            secondary.SetVisible(hasSecondary);
            var y = primary.Root.localPosition.y;
            primary.SetLocalPosition(new Vector2(hasSecondary ? UiLayout.DialogButtonSpacing / 2f : 0f, y));
            root.gameObject.SetActive(true);
        }

        private void ApplyTier()
        {
            panel.SetColors(config.Tinted(config.PanelColor, tier), config.Tinted(config.PanelInnerColor, tier));
            primary.SetColors(config.Tinted(config.ButtonColor, tier), config.Tinted(config.ButtonShadowColor, tier));
            secondary.SetColors(config.Tinted(config.SecondaryButtonColor, tier), config.Tinted(config.SecondaryButtonShadowColor, tier));
            title.color = config.Tinted(config.TextColor, tier);
        }
    }
}
