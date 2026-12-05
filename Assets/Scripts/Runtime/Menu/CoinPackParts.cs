using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One demo coin pack on the kit (Module 42, D76), shared by the Shop page's cards and the coin-pack card's rows so
    /// the two always look alike: a cream card (Module 45), the pack's picture (coin_pack_N for the Nth pack by amount), the
    /// coin and the amount in the cream card style (Fredoka Bold, navy), the yellow price button with the pack's made-up store price, and the
    /// "Popular" or "Best" tag on the top edge (Module 46: the toy navy plate with white panel text). The whole card is one press target and squashes as one; a
    /// pack that would pass the wallet cap is disabled and its price button grey. Built once, then only re-shown.
    /// </summary>
    public sealed class CoinPackParts
    {
        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly PackParts parts;
        private readonly SpriteRenderer art;
        private readonly SpriteRenderer coin;
        private readonly TextMeshPro amount;
        private readonly UiButton price;
        private readonly SpriteRenderer tag;
        private readonly TextMeshPro tagText;
        private readonly float tagTextWidth;
        private readonly float amountFontSize;
        private int shownIndex = -1;
        private string shownAmount;

        /// <summary>
        /// Creates the pack under <paramref name="parent"/>, a card of <paramref name="size"/> with its parts at
        /// <paramref name="parts"/>, sorted from <paramref name="baseOrder"/>; with <paramref name="hasTag"/> it shows the
        /// pack's tag on its top edge. Module 45 follow-up: the amount starts at <paramref name="amountFontSize"/> (the
        /// coin-pack card's card text size), or at the Shop's own size when it is 0.
        /// </summary>
        public CoinPackParts(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, in PackParts parts, int baseOrder,
            bool hasTag, float amountFontSize = 0f)
        {
            this.sprites = sprites;
            this.config = config;
            this.parts = parts;
            this.amountFontSize = amountFontSize > 0f ? amountFontSize : config.ShopAmountFontSize;
            Button = UiButton.MakeImage(parent, name, sprites, config, null, size, 0f, baseOrder);
            var root = Button.Root;
            new UiCard(root, "Card", sprites, config, size, baseOrder + UiLayout.DialogLayer.Inner);
            art = sprites.MakeSprite(root, "Art", sprites.Kit.CoinPackArt(0), Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            art.transform.localPosition = parts.Art.center;
            coin = sprites.MakeSprite(root, "Coin", sprites.Icons.Coin, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            coin.transform.localScale = SpriteLibrary.FitInside(coin.sprite, config.ShopCoinIconSize);
            // Module 45 (D80): on the cream card, in the cream card style (second follow-up: Fredoka Bold in navy, no outline or drop).
            amount = sprites.MakeCardText(root, "Amount", this.amountFontSize, baseOrder + UiLayout.DialogLayer.Text, config.CardTextColor);
            price = UiButton.MakeKitSized(root, "Price", sprites, config, UiButtonKind.Special, parts.Price.size, config.ShopPriceFontSize, baseOrder);
            price.SetLocalPosition(parts.Price.center);
            if (!hasTag)
            {
                return;
            }

            var tagSize = config.ShopTagSize;
            var tagCenter = ShopLayout.TagCenter(size);
            // Module 46 (D81): the toy navy label plate with white panel text, so the tag reads and never looks like a button.
            tag = sprites.MakePlate(root, "Tag", tagSize, tagCenter, baseOrder + UiLayout.DialogTopOffset);
            tagText = sprites.MakePanelText(root, "TagText", config.ShopTagFontSize, baseOrder + UiLayout.DialogTopOffset + 1, config);
            tagText.transform.localPosition = tagCenter;

            // The tag's round ends keep no text: half its height on each side.
            tagTextWidth = DialogLayout.LabelWidth(tagSize.x, tagSize.y / 2f, 0f, 0f);
        }

        /// <summary>The whole card: the press target, placed and enabled through it.</summary>
        public UiButton Button { get; }

        /// <summary>Test hook (Module 42): the picture shown.</summary>
        internal Sprite ArtSprite => art.sprite;

        /// <summary>Test hook (Module 42): the price button.</summary>
        internal UiButton PriceButton => price;

        /// <summary>Test hook (Module 42): whether the tag shows.</summary>
        internal bool IsTagShown => tag != null && tag.gameObject.activeSelf;

        /// <summary>Test hook (Module 46): the tag's plate sprite, or null without a tag.</summary>
        internal Sprite TagSprite => tag != null ? tag.sprite : null;

        /// <summary>
        /// Shows <paramref name="offer"/>: its picture, amount, demo price (<see cref="UiConfig.CoinPackPriceOf"/>), tag and
        /// enabled state. Text is rewritten only when it changed.
        /// </summary>
        public void Show(in CoinOffer offer)
        {
            if (offer.Index != shownIndex)
            {
                shownIndex = offer.Index;
                var sprite = sprites.Kit.CoinPackArt(offer.Index);
                art.sprite = sprite;
                art.gameObject.SetActive(sprite != null);
                if (sprite != null)
                {
                    var scale = ShopLayout.ArtScale(sprite.bounds.size, parts.Art.size, config.ShopArtFill);
                    art.transform.localScale = new Vector3(scale, scale, 1f);
                }

                price.SetLabel(config.CoinPackPriceOf(offer.Index));
            }

            var text = offer.AmountText;
            if (text != shownAmount)
            {
                shownAmount = text;
                PlaceAmount(text);
            }

            Button.SetEnabled(offer.IsEnabled);
            price.SetEnabled(offer.IsEnabled);
            ShowTag(offer.Pack.Ribbon, offer.RibbonText);
        }

        /// <summary>Advances the press squash.</summary>
        public void Animate(float deltaSeconds) => Button.Animate(deltaSeconds);

        // The coin and the amount centred together, the amount shrunk to the room left beside the coin.
        private void PlaceAmount(string text)
        {
            amount.SetText(text);
            amount.fontSize = amountFontSize;
            var iconSize = config.ShopCoinIconSize;
            var gap = config.ShopCoinIconGap;
            var width = amount.GetPreferredValues(text).x;
            var available = DialogLayout.LabelWidth(parts.AmountWidth, 0f, iconSize, gap);
            amount.fontSize = DialogLayout.FittedFontSize(amountFontSize, width, available);
            var drawn = Mathf.Min(width, available);
            var center = parts.AmountCenter;
            coin.transform.localPosition = center + new Vector2(DialogLayout.PairIconX(drawn, iconSize, gap), 0f);
            amount.transform.localPosition = center + new Vector2(DialogLayout.PairLabelX(drawn, iconSize, gap), 0f);
        }

        private void ShowTag(CoinPackRibbon ribbon, string text)
        {
            if (tag == null)
            {
                return;
            }

            var isShown = ribbon != CoinPackRibbon.None;
            if (tag.gameObject.activeSelf != isShown)
            {
                tag.gameObject.SetActive(isShown);
                tagText.gameObject.SetActive(isShown);
            }

            if (isShown && tagText.text != text)
            {
                tagText.SetText(text);
                tagText.fontSize = config.ShopTagFontSize;
                tagText.fontSize = DialogLayout.FittedFontSize(config.ShopTagFontSize, tagText.GetPreferredValues(text).x, tagTextWidth);
            }
        }
    }
}
