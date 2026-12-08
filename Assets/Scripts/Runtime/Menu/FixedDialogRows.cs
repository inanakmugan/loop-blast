using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>One named part of a fixed-size dialog's column, from its top to its bottom in dialog units (Module 45 follow-up).</summary>
    public readonly struct DialogSpan
    {
        /// <summary>Creates a span <paramref name="height"/> tall around <paramref name="center"/>.</summary>
        public DialogSpan(string name, float center, float height)
        {
            Name = name;
            Top = center + height / 2f;
            Bottom = center - height / 2f;
        }

        /// <summary>The part's name, as Validate reports it.</summary>
        public string Name { get; }

        /// <summary>The part's top.</summary>
        public float Top { get; }

        /// <summary>The part's bottom.</summary>
        public float Bottom { get; }
    }

    /// <summary>
    /// The rows of the fixed-size dialogs (Modules 31 to 41, written here in Module 45 follow-up so the views and
    /// <see cref="UiConfig.Validate"/> read one set of numbers): each row's centre from the dialog's centre, and the
    /// columns they make with UiConfig's text sizes. A text's box is its line height (<see cref="UiLayout.LineHeight"/>);
    /// a button's is its face and the drop under it; a card's is its face and its lip. Validate names any text that
    /// overlaps its neighbour, leaves its card, reaches the title plate or the panel's padding at the defaults. Pure
    /// functions of value types and the config's numbers.
    /// </summary>
    public static class FixedDialogRows
    {
        /// <summary>Heart refill: the heart card, its timer label and value, the buttons, the coin note.</summary>
        public static class HeartRefill
        {
            /// <summary>The heart row's centre: the card, the heart and its count.</summary>
            public const float HeartRowY = 1.9f;

            /// <summary>The heart's centre left of the timer.</summary>
            public const float HeartIconX = -3.6f;

            /// <summary>The timer column's centre.</summary>
            public const float TimerX = 1.6f;

            /// <summary>The timer label above the heart row's centre.</summary>
            public const float TimerLabelOffsetY = 0.9f;

            /// <summary>The timer value below it.</summary>
            public const float TimerValueOffsetY = -0.5f;

            /// <summary>The "+1" and Refill row.</summary>
            public const float ButtonRowY = -2.4f;

            /// <summary>The coin note.</summary>
            public const float NoteY = -4.6f;

            /// <summary>The heart's side.</summary>
            public const float HeartIconSize = 3f;

            /// <summary>The heart card's height.</summary>
            public const float CardHeight = 4f;
        }

        /// <summary>Booster purchase: the card with the icon, name and line, "x3", the price, the coin note.</summary>
        public static class Purchase
        {
            /// <summary>The booster icon.</summary>
            public const float IconY = 3.6f;

            /// <summary>The booster's name on the card.</summary>
            public const float NameY = 0.9f;

            /// <summary>The booster's line on the card.</summary>
            public const float DescriptionY = -0.6f;

            /// <summary>"x3" on the panel.</summary>
            public const float PackY = -2.3f;

            /// <summary>The price button.</summary>
            public const float BuyY = -4.4f;

            /// <summary>The coin note.</summary>
            public const float CoinsY = -6.35f;

            /// <summary>The card's centre.</summary>
            public const float CardY = 2.15f;

            /// <summary>The card's height.</summary>
            public const float CardHeight = 6.8f;
        }

        /// <summary>The continue offer: the card with the picture and the reason, Continue, Show the game, the coin note.</summary>
        public static class Continue
        {
            /// <summary>The loss picture.</summary>
            public const float IconY = 3.8f;

            /// <summary>The reason's line on the card.</summary>
            public const float LineY = 0.9f;

            /// <summary>Continue.</summary>
            public const float ContinueY = -1.8f;

            /// <summary>Show the game.</summary>
            public const float ShowGameY = -4.6f;

            /// <summary>The coin note.</summary>
            public const float CoinsY = -6.9f;

            /// <summary>The card's centre.</summary>
            public const float CardY = 2.9f;

            /// <summary>The card's height.</summary>
            public const float CardHeight = 6f;
        }

        /// <summary>The Defeated card: "Defeated", the heart card, the buttons.</summary>
        public static class Defeated
        {
            /// <summary>"Defeated" (Module 45 follow-up: 0.3 higher, clear of the card at the 56 px headline).</summary>
            public const float SubtitleY = 4.5f;

            /// <summary>The heart.</summary>
            public const float HeartY = 0.9f;

            /// <summary>The "-1" right of the heart.</summary>
            public const float LostTextX = 2.6f;

            /// <summary>Retry and Map.</summary>
            public const float ButtonsY = -4.2f;

            /// <summary>The heart card's centre.</summary>
            public const float CardY = 0.9f;

            /// <summary>The heart card's height (room for the leaving heart's first part).</summary>
            public const float CardHeight = 5f;
        }

        /// <summary>The notice: its line and OK.</summary>
        public static class Notice
        {
            /// <summary>The line.</summary>
            public const float LineY = 0.4f;

            /// <summary>OK.</summary>
            public const float OkY = -2.2f;
        }

        /// <summary>The column of Heart refill from top to bottom, with the card's contents.</summary>
        public static void HeartRefillColumn(UiConfig config, List<DialogSpan> column, List<DialogSpan> card, out DialogSpan cardSpan)
        {
            cardSpan = Card("heart card", HeartRefill.HeartRowY, HeartRefill.CardHeight, config);
            column.Add(cardSpan);
            column.Add(Button("the +1 and Refill buttons", HeartRefill.ButtonRowY, config.DialogButtonSize.y));
            column.Add(Text("the coin note", HeartRefill.NoteY, config.DialogNoteFontSize));
            card.Add(Text("the timer label", HeartRefill.HeartRowY + HeartRefill.TimerLabelOffsetY, config.CardTextFontSize));
            card.Add(Text("the timer value", HeartRefill.HeartRowY + HeartRefill.TimerValueOffsetY, UiLayout.DialogTitleFontSize));
        }

        /// <summary>The column of Booster purchase, with the card's contents.</summary>
        public static void PurchaseColumn(UiConfig config, List<DialogSpan> column, List<DialogSpan> card, out DialogSpan cardSpan)
        {
            cardSpan = Card("booster card", Purchase.CardY, Purchase.CardHeight, config);
            column.Add(cardSpan);
            column.Add(Text("\"x3\"", Purchase.PackY, config.PanelHeadlineFontSize));
            column.Add(Button("the price button", Purchase.BuyY, config.DialogButtonSize.y));
            column.Add(Text("the coin note", Purchase.CoinsY, config.DialogNoteFontSize));
            card.Add(new DialogSpan("the booster icon", Purchase.IconY, UiLayout.PurchaseIconSize));
            card.Add(Text("the booster name", Purchase.NameY, config.CardTextFontSize));
            card.Add(Text("the booster line", Purchase.DescriptionY, config.CardTextFontSize));
        }

        /// <summary>The column of the continue offer, with the card's contents.</summary>
        public static void ContinueColumn(UiConfig config, List<DialogSpan> column, List<DialogSpan> card, out DialogSpan cardSpan)
        {
            cardSpan = Card("reason card", Continue.CardY, Continue.CardHeight, config);
            column.Add(cardSpan);
            column.Add(Button("Continue", Continue.ContinueY, config.WideButtonSize.y));
            column.Add(Button("Show the game", Continue.ShowGameY, config.WideButtonSize.y));
            column.Add(Text("the coin note", Continue.CoinsY, config.DialogNoteFontSize));
            card.Add(new DialogSpan("the loss picture", Continue.IconY, UiLayout.ContinueIconSize));
            card.Add(Text("the reason line", Continue.LineY, config.CardTextFontSize));
        }

        /// <summary>The column of the Defeated card, with the card's contents.</summary>
        public static void DefeatedColumn(UiConfig config, List<DialogSpan> column, List<DialogSpan> card, out DialogSpan cardSpan)
        {
            cardSpan = Card("heart card", Defeated.CardY, Defeated.CardHeight, config);
            column.Add(Text("\"Defeated\"", Defeated.SubtitleY, config.PanelHeadlineFontSize));
            column.Add(cardSpan);
            column.Add(Button("Retry and Map", Defeated.ButtonsY, config.DialogButtonSize.y));
            card.Add(new DialogSpan("the heart", Defeated.HeartY, UiLayout.DefeatedHeartSize));
        }

        /// <summary>The free play result card (Module 50), on the Defeated card's size: the subtitle, the note's card, the buttons.</summary>
        public static class FreePlayResult
        {
            /// <summary>"Level complete" or "Level failed", where the Defeated card has "Defeated".</summary>
            public const float SubtitleY = Defeated.SubtitleY;

            /// <summary>The card holding the note.</summary>
            public const float CardY = 1.2f;

            /// <summary>The note card's face height: one line of card text with room around it.</summary>
            public const float CardHeight = 2.6f;

            /// <summary>The note on the card.</summary>
            public const float NoteY = CardY;

            /// <summary>The two buttons (or Level Select alone).</summary>
            public const float ButtonsY = Defeated.ButtonsY;
        }

        /// <summary>The column of the free play result card (Module 50), with the card's contents.</summary>
        public static void FreePlayResultColumn(UiConfig config, List<DialogSpan> column, List<DialogSpan> card, out DialogSpan cardSpan)
        {
            cardSpan = Card("note card", FreePlayResult.CardY, FreePlayResult.CardHeight, config);
            column.Add(Text("the subtitle", FreePlayResult.SubtitleY, config.PanelHeadlineFontSize));
            column.Add(cardSpan);
            column.Add(Button("the two buttons", FreePlayResult.ButtonsY, config.DialogButtonSize.y));
            card.Add(Text("the note", FreePlayResult.NoteY, config.CardTextFontSize));
        }

        /// <summary>The column of the notice (no card).</summary>
        public static void NoticeColumn(UiConfig config, List<DialogSpan> column)
        {
            column.Add(Text("the notice line", Notice.LineY, config.PanelLineFontSize));
            column.Add(Button("OK", Notice.OkY, config.DialogButtonSize.y));
        }

        /// <summary>
        /// The first problem with a column of <paramref name="size"/>'s dialog, or null: a part above the title plate's
        /// drawn bottom, two parts overlapping, a part in the panel's bottom padding, or a part of
        /// <paramref name="cardContents"/> outside <paramref name="card"/>'s face.
        /// </summary>
        public static string Problem(string dialog, Vector2 size, UiConfig config, IReadOnlyList<DialogSpan> column, IReadOnlyList<DialogSpan> cardContents,
            DialogSpan card)
        {
            var plateBottom = size.y / 2f - config.DialogTitleStackDrop - config.DialogTitleFaceHeight / 2f;
            var faceBottom = -size.y / 2f + config.DialogPadding.y;
            for (var i = 0; i < column.Count; i++)
            {
                var span = column[i];
                if (i == 0 && span.Top > plateBottom)
                {
                    return $"{dialog}: {span.Name} reaches the title plate.";
                }

                if (i > 0 && span.Top > column[i - 1].Bottom)
                {
                    return $"{dialog}: {span.Name} overlaps {column[i - 1].Name}.";
                }

                if (i == column.Count - 1 && span.Bottom < faceBottom)
                {
                    return $"{dialog}: {span.Name} reaches the panel's bottom padding.";
                }
            }

            if (cardContents == null)
            {
                return null;
            }

            // The card's face is its span less the lip under it.
            var faceTop = card.Top;
            var faceBottomOfCard = card.Bottom + config.CardLip;
            for (var i = 0; i < cardContents.Count; i++)
            {
                var span = cardContents[i];
                if (span.Top > faceTop || span.Bottom < faceBottomOfCard)
                {
                    return $"{dialog}: {span.Name} leaves the {card.Name}.";
                }

                if (i > 0 && span.Top > cardContents[i - 1].Bottom)
                {
                    return $"{dialog}: {span.Name} overlaps {cardContents[i - 1].Name}.";
                }
            }

            return null;
        }

        private static DialogSpan Text(string name, float center, float fontSize) => new DialogSpan(name, center, UiLayout.LineHeight(fontSize));

        // A button's face and the drop under it.
        private static DialogSpan Button(string name, float center, float faceHeight) =>
            new DialogSpan(name, center - UiLayout.ButtonShadowDrop / 2f, faceHeight + UiLayout.ButtonShadowDrop);

        // A card's face and its lip under it.
        private static DialogSpan Card(string name, float center, float faceHeight, UiConfig config) =>
            new DialogSpan(name, center - config.CardLip / 2f, faceHeight + config.CardLip);
    }
}
