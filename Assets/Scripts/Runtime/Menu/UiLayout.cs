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

            /// <summary>Opaque top and bottom bands over the scrolling path.</summary>
            public const int Band = 20;

            /// <summary>Top bar icons and the Play button's shadow.</summary>
            public const int BarContent = 21;

            /// <summary>The Play button's face and the "+" disc.</summary>
            public const int BarButton = 22;

            /// <summary>Top bar and button text.</summary>
            public const int BarText = 23;

            /// <summary>The dim backdrop under the top dialog.</summary>
            public const int Backdrop = 50;

            /// <summary>A dialog's outer panel; the inner panel, buttons and text follow at +1 to +5.</summary>
            public const int Dialog = 51;
        }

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
