using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Geometry of the menus and the D51 widgets (Module 31), in world units of
    /// the 18 x 32 reference area: sizes, gaps, radii, font sizes and sorting
    /// orders. Shapes, not tuning: colours and motion are UiConfig's.
    /// </summary>
    public static class UiLayout
    {
        /// <summary>Height of the top bar, from the top safe edge down.</summary>
        public const float TopBarHeight = 2.8f;

        /// <summary>Height of the bottom band that holds Play, from the bottom safe edge up.</summary>
        public const float BottomBarHeight = 5.2f;

        /// <summary>Gap between a bar's safe edge and its content.</summary>
        public const float BarPadding = 0.5f;

        /// <summary>Side of the heart and coin icons in the top bar.</summary>
        public const float TopBarIconSize = 1.7f;

        /// <summary>Horizontal distance of the hearts and coins groups from the safe rect's sides.</summary>
        public const float TopBarSideInset = 1.3f;

        /// <summary>Gap between an icon and its text.</summary>
        public const float TopBarTextGap = 0.35f;

        /// <summary>Font size of the top bar's numbers and timer.</summary>
        public const float TopBarFontSize = 7f;

        /// <summary>Font size of the number on the heart icon.</summary>
        public const float HeartCountFontSize = 6f;

        /// <summary>Size of the top bar's round "+" button.</summary>
        public const float PlusButtonSize = 1.3f;

        /// <summary>Width of the hearts timer's text box (left aligned); the "+" follows the drawn text, not the box.</summary>
        public const float TimerTextWidth = 4f;

        /// <summary>Diameter of the round "+" badge of the heart group.</summary>
        public const float PlusBadgeSize = 1.1f;

        /// <summary>Gap between the end of the hearts text (count or countdown) and the "+" badge.</summary>
        public const float PlusBadgeGap = 0.25f;

        /// <summary>Font size of the "+" on its badge.</summary>
        public const float PlusBadgeFontSize = 6f;

        /// <summary>Size of the Play button.</summary>
        public static readonly Vector2 PlayButtonSize = new Vector2(9f, 2.8f);

        /// <summary>Font size of the Play button.</summary>
        public const float PlayFontSize = 10f;

        /// <summary>Size of the map's development button.</summary>
        public static readonly Vector2 DevButtonSize = new Vector2(2.6f, 1.3f);

        /// <summary>Gap between the top bar and the development button.</summary>
        public const float DevButtonGap = 0.4f;

        /// <summary>Corner radius of buttons.</summary>
        public const float ButtonCornerRadius = 0.55f;

        /// <summary>How far a button's shadow sits below its face.</summary>
        public const float ButtonShadowDrop = 0.22f;

        /// <summary>Font size of a dialog button.</summary>
        public const float ButtonFontSize = 7f;

        /// <summary>Corner radius of panels.</summary>
        public const float PanelCornerRadius = 0.9f;

        /// <summary>Inset of a panel's darker inner panel.</summary>
        public const float PanelInnerInset = 0.45f;

        /// <summary>Corner radius of a panel's inner panel.</summary>
        public const float PanelInnerCornerRadius = 0.6f;

        /// <summary>Size of the Heart refill dialog.</summary>
        public static readonly Vector2 HeartRefillSize = new Vector2(14f, 13f);

        /// <summary>Size of the in-level result dialog (D51 panel, Module 31).</summary>
        public static readonly Vector2 ResultPanelSize = new Vector2(14f, 9f);

        /// <summary>Size of a dialog's main buttons.</summary>
        public static readonly Vector2 DialogButtonSize = new Vector2(5.6f, 2.2f);

        /// <summary>Horizontal distance between the centres of two buttons side by side.</summary>
        public const float DialogButtonSpacing = 6.2f;

        /// <summary>Font size of a dialog title.</summary>
        public const float DialogTitleFontSize = 9f;

        /// <summary>Font size of a dialog's body lines.</summary>
        public const float DialogBodyFontSize = 6f;

        /// <summary>Font size of a dialog's note line.</summary>
        public const float DialogNoteFontSize = 5f;

        /// <summary>Title's distance below a dialog's top edge.</summary>
        public const float DialogTitleInset = 1.6f;

        /// <summary>Buttons' distance above a dialog's bottom edge.</summary>
        public const float DialogButtonInset = 2.2f;

        /// <summary>Side of a map node (the Slot pad sprite), before the current node's scale.</summary>
        public const float NodeSize = 2.4f;

        /// <summary>Side of the check mark on a won node.</summary>
        public const float NodeCheckSize = 1.4f;

        /// <summary>Font size of a node's number.</summary>
        public const float NodeFontSize = 7f;

        /// <summary>Font size of the tier label under a node.</summary>
        public const float NodeLabelFontSize = 4.2f;

        /// <summary>Distance from a node's centre to its tier label's centre.</summary>
        public const float NodeLabelDrop = 1.8f;

        /// <summary>How far nodes swing left and right of the path's centre line.</summary>
        public const float PathSwing = 2.6f;

        /// <summary>Nodes per full left-right swing of the path.</summary>
        public const int PathSwingPeriod = 4;

        /// <summary>Connector dots between two nodes, placed only in the gap between their pads (MapPath).</summary>
        public const int ConnectorDots = 3;

        /// <summary>Diameter of a connector dot.</summary>
        public const float ConnectorDotSize = 0.3f;

        /// <summary>Size of the pause panel and the map's settings panel (Module 32).</summary>
        public static readonly Vector2 PausePanelSize = new Vector2(15f, 21f);

        /// <summary>Size of the Credits page.</summary>
        public static readonly Vector2 CreditsSize = new Vector2(17f, 26f);

        /// <summary>Size of the Booster purchase dialog.</summary>
        public static readonly Vector2 PurchaseSize = new Vector2(14f, 15f);

        /// <summary>Size of the coin-pack card.</summary>
        public static readonly Vector2 CoinCardSize = new Vector2(14f, 14f);

        /// <summary>Size of the demo shop.</summary>
        public static readonly Vector2 ShopSize = new Vector2(16f, 24f);

        /// <summary>Size of a one-line notice.</summary>
        public static readonly Vector2 NoticeSize = new Vector2(15f, 8f);

        /// <summary>The win screen (Module 33).</summary>
        public static readonly Vector2 WinScreenSize = new Vector2(15f, 15f);

        /// <summary>The continue offer (Module 33).</summary>
        public static readonly Vector2 ContinueOfferSize = new Vector2(15f, 18f);

        /// <summary>The single loss warning (Module 33).</summary>
        public static readonly Vector2 LossWarningSize = new Vector2(15f, 13f);

        /// <summary>The Defeated card (Module 33).</summary>
        public static readonly Vector2 DefeatedSize = new Vector2(15f, 14f);

        /// <summary>One reward card of the win screen, at a row scale of 1.</summary>
        public static readonly Vector2 RewardCardSize = new Vector2(4.2f, 4.6f);

        /// <summary>Distance between reward card centres, at a row scale of 1.</summary>
        public const float RewardCardSpacing = 4.6f;

        /// <summary>Margin inside a reward card around its icon and amount.</summary>
        public const float RewardCardPadding = 0.4f;

        /// <summary>The icon (coin) on a reward card, at a row scale of 1.</summary>
        public const float RewardCardIconSize = 2.2f;

        /// <summary>Gap between a reward card's icon and its amount.</summary>
        public const float RewardCardTextGap = 0.25f;

        /// <summary>Height reserved for a reward card's amount line (DialogBodyFontSize text).</summary>
        public const float RewardCardTextHeight = 1f;

        /// <summary>
        /// The height a line of <paramref name="fontSize"/> text is given in a layout (Module 39): the reward card's
        /// reserved line, <see cref="RewardCardTextHeight"/> for <see cref="DialogBodyFontSize"/>, scaled by the font size.
        /// </summary>
        public static float LineHeight(float fontSize) => fontSize * RewardCardTextHeight / DialogBodyFontSize;

        /// <summary>Margin on each side between the win screen's edge and its row of reward cards.</summary>
        public const float RewardRowSideMargin = 1f;

        /// <summary>The "video" icon of an ad button (x2): its rounded rectangle.</summary>
        public static readonly Vector2 AdIconSize = new Vector2(1.15f, 0.8f);

        /// <summary>Corner radius of the ad icon's rectangle.</summary>
        public const float AdIconCornerRadius = 0.18f;

        /// <summary>The play triangle inside the ad icon.</summary>
        public const float AdIconTriangleSize = 0.5f;

        /// <summary>Horizontal offset of the ad icon from its button's centre, left of the label.</summary>
        public const float AdIconOffsetX = -1.55f;

        /// <summary>The heart of the Defeated card.</summary>
        public const float DefeatedHeartSize = 3.6f;

        /// <summary>The placeholder icon of the continue offer (D65: images come later).</summary>
        public const float ContinueIconSize = 3.4f;

        /// <summary>Lines the loss warning can list (the heart, and event lines from Module 36).</summary>
        public const int MaxLossLines = 4;

        /// <summary>Distance between two loss warning lines.</summary>
        public const float LossLineSpacing = 1.3f;

        /// <summary>Size of a wide button that spans a panel row (Resume, Restart, packs).</summary>
        public static readonly Vector2 WideButtonSize = new Vector2(10f, 2.1f);

        /// <summary>Vertical distance between two rows of a panel.</summary>
        public const float PanelRowSpacing = 2.7f;

        /// <summary>Width of a slider's track.</summary>
        public const float SliderWidth = 7f;

        /// <summary>Height of a slider's track.</summary>
        public const float SliderTrackHeight = 0.5f;

        /// <summary>Diameter of a slider's knob.</summary>
        public const float SliderKnobSize = 1.2f;

        /// <summary>Extra height above and below the track that still catches a press on the slider.</summary>
        public const float SliderHitPadding = 0.6f;

        /// <summary>Horizontal centre of a settings row's label, from the panel centre (sliders and toggles sit right of it).</summary>
        public const float RowLabelX = -4.4f;

        /// <summary>Horizontal centre of a settings row's control, from the panel centre.</summary>
        public const float RowControlX = 2.2f;

        /// <summary>Size of the Sound on/off toggle button.</summary>
        public static readonly Vector2 ToggleSize = new Vector2(4.4f, 1.8f);

        /// <summary>Side of the speaker icon on the Sound row.</summary>
        public const float SoundIconSize = 1.2f;

        /// <summary>Font size of the Credits text.</summary>
        public const float CreditsFontSize = 3.2f;

        /// <summary>Side of the booster icon in Booster purchase.</summary>
        public const float PurchaseIconSize = 3.6f;

        /// <summary>Size of a ribbon on a shop pack.</summary>
        public static readonly Vector2 RibbonSize = new Vector2(3.4f, 1f);

        /// <summary>Font size of a ribbon's label.</summary>
        public const float RibbonFontSize = 3.6f;

        /// <summary>Side of a burst coin.</summary>
        public const float BurstCoinSize = 0.9f;

        /// <summary>Teeth of the code-drawn settings gear.</summary>
        public const int GearTeeth = 8;

        /// <summary>The gear's body diameter as a fraction of its button.</summary>
        public const float GearBodyFraction = 0.55f;

        /// <summary>The gear's hole diameter as a fraction of its button.</summary>
        public const float GearHoleFraction = 0.22f;

        /// <summary>A gear tooth's size as fractions of the button (width, length).</summary>
        public static readonly Vector2 GearToothFraction = new Vector2(0.16f, 0.78f);

        /// <summary>Sorting orders of the Menu scene (its own camera, so independent of the game's).</summary>
        public static class Sorting
        {
            /// <summary>Background gradient.</summary>
            public const int Background = -10;

            /// <summary>Path connector dots.</summary>
            public const int Connector = 10;

            /// <summary>Node pads.</summary>
            public const int Node = 11;

            /// <summary>Node check marks.</summary>
            public const int NodeIcon = 12;

            /// <summary>Node numbers and labels.</summary>
            public const int NodeText = 13;

            /// <summary>A leaderboard row's background (Module 36): under the bands, so rows scroll beneath them.</summary>
            public const int LeaderboardRow = 14;

            /// <summary>A leaderboard row's text.</summary>
            public const int LeaderboardRowText = 15;

            /// <summary>Opaque top and bottom bands over the scrolling path.</summary>
            public const int Band = 20;

            /// <summary>Top bar icons and the Play button's shadow.</summary>
            public const int BarContent = 21;

            /// <summary>The Play button's face and the "+" disc.</summary>
            public const int BarButton = 22;

            /// <summary>Top bar and button text.</summary>
            public const int BarText = 23;

            /// <summary>
            /// A full-screen tab page drawn like a panel (the Shop tab, Module 36); its parts follow at +1 to +10, all
            /// under the backdrop so a dialog opened over the tab dims it.
            /// </summary>
            public const int Page = 30;

            /// <summary>The dim backdrop under the top dialog.</summary>
            public const int Backdrop = 50;

            /// <summary>A dialog's outer panel; the inner panel, buttons and text follow at +1 to +5.</summary>
            public const int Dialog = 51;

            /// <summary>Parts of a dialog drawn over its buttons (ribbons, the slider knob), up to +4 more.</summary>
            public const int DialogTop = 57;

            /// <summary>The backdrop under a dialog stacked on another (coin-pack card over Heart refill, Credits over Settings).</summary>
            public const int BackdropOver = 64;

            /// <summary>A dialog stacked on another; its parts follow at +1 to +10 like <see cref="Dialog"/>.</summary>
            public const int DialogOver = 65;

            /// <summary>The coin burst, over every dialog, flying to the top bar.</summary>
            public const int CoinBurst = 80;
        }

        /// <summary>The sorting offset of a dialog's top parts (ribbons, knob) above its base.</summary>
        public const int DialogTopOffset = Sorting.DialogTop - Sorting.Dialog;

        /// <summary>Sorting offsets of a dialog's parts above <see cref="Sorting.Dialog"/> (or the overlay's base).</summary>
        public static class DialogLayer
        {
            /// <summary>Outer panel.</summary>
            public const int Panel = 0;

            /// <summary>Inner panel.</summary>
            public const int Inner = 1;

            /// <summary>Button shadows.</summary>
            public const int ButtonShadow = 2;

            /// <summary>Button faces.</summary>
            public const int ButtonFace = 3;

            /// <summary>Icons on panels and buttons.</summary>
            public const int Icon = 4;

            /// <summary>Text.</summary>
            public const int Text = 5;
        }
    }
}
