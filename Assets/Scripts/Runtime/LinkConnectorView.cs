using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled connector between two linked Bots, so a linked group reads as
    /// one rigid toy: a thick bar with round ends (a darker rim around a light
    /// fill) and a bolt just outside each Bot, drawn under the Bots. Code-drawn
    /// from the generated rounded square and circle, so connectors batch.
    /// </summary>
    public sealed class LinkConnectorView
    {
        private readonly Transform bar;
        private readonly SpriteRenderer rim;
        private readonly SpriteRenderer fill;
        private readonly SpriteRenderer boltFrom;
        private readonly SpriteRenderer boltTo;
        private readonly float boltReachFraction;

        /// <summary>
        /// Creates a hidden connector under <paramref name="parent"/> from
        /// <paramref name="sprites"/>; its bolts sit
        /// <see cref="EffectsConfig.LinkBoltReachFraction"/> of a bolt outside each Bot.
        /// </summary>
        public LinkConnectorView(Transform parent, string name, SpriteLibrary sprites, EffectsConfig config)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            boltReachFraction = config != null ? config.LinkBoltReachFraction : throw new System.ArgumentNullException(nameof(config));
            bar = new GameObject(name).transform;
            bar.SetParent(parent, false);
            rim = sprites.MakeRounded(bar, "Rim", Layout.LinkConnectorRimColor, Layout.Sorting.LinkConnectorRim);
            fill = sprites.MakeRounded(bar, "Fill", Layout.LinkConnectorFillColor, Layout.Sorting.LinkConnectorFill);
            boltFrom = sprites.MakeSprite(parent, name + "BoltFrom", sprites.Circle, Layout.LinkConnectorBoltColor, Layout.Sorting.LinkConnectorBolt);
            boltTo = sprites.MakeSprite(parent, name + "BoltTo", sprites.Circle, Layout.LinkConnectorBoltColor, Layout.Sorting.LinkConnectorBolt);
            var bolt = new Vector3(Layout.LinkConnectorBoltSize, Layout.LinkConnectorBoltSize, 1f);
            boltFrom.transform.localScale = bolt;
            boltTo.transform.localScale = bolt;
            Hide();
        }

        /// <summary>
        /// How far a linked Bot's body reaches from its centre for a Bot drawn
        /// <paramref name="botSize"/> wide whose body is <paramref name="bodyWidthFraction"/>
        /// of its sprite: the one rule the Queue and the Conveyor connectors share.
        /// </summary>
        public static float BodyHalf(float botSize, float bodyWidthFraction) =>
            botSize * Layout.BotSpriteScale * bodyWidthFraction * 0.5f;

        /// <summary>
        /// Joins the Bots centred at <paramref name="from"/> and <paramref name="to"/>,
        /// whose bodies reach <paramref name="bodyHalf"/> from their centres; the
        /// bolts sit just outside them. <paramref name="darken"/> mixes it toward the
        /// background like a back Queue row. <paramref name="isHand"/> draws it above the
        /// Hand-mode panel.
        /// </summary>
        public void Show(Vector2 from, Vector2 to, float bodyHalf, float darken, bool isHand) =>
            Show(from, to, bodyHalf, darken,
                isHand ? Layout.Sorting.HandLinkConnectorRim : Layout.Sorting.LinkConnectorRim,
                isHand ? Layout.Sorting.HandLinkConnectorFill : Layout.Sorting.LinkConnectorFill,
                isHand ? Layout.Sorting.HandLinkConnectorBolt : Layout.Sorting.LinkConnectorBolt);

        /// <summary>
        /// The same connector at explicit sorting orders (Module 35: the Linked Shooters card draws the game's link
        /// inside a dialog, under its Bots); rim below fill below bolts, as in play.
        /// </summary>
        public void Show(Vector2 from, Vector2 to, float bodyHalf, float darken, int rimOrder, int fillOrder, int boltOrder)
        {
            var delta = to - from;
            var length = delta.magnitude;
            var thickness = Layout.LinkConnectorThickness;
            var direction = length > 0f ? delta / length : Vector2.right;

            bar.localPosition = (from + to) * 0.5f;
            bar.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            SpriteLibrary.SetRoundedRect(rim, new Vector2(length + thickness, thickness), thickness * 0.5f);
            var inner = thickness - 2f * Layout.LinkConnectorRimWidth;
            SpriteLibrary.SetRoundedRect(fill, new Vector2(length + inner, inner), inner * 0.5f);

            var boltReach = bodyHalf + Layout.LinkConnectorBoltSize * boltReachFraction;
            boltFrom.transform.localPosition = from + direction * boltReach;
            boltTo.transform.localPosition = to - direction * boltReach;

            // Bolts only where the gap between the Bots leaves room for them.
            var hasRoom = length > 2f * boltReach;
            Paint(rim, Layout.LinkConnectorRimColor, darken, rimOrder, true);
            Paint(fill, Layout.LinkConnectorFillColor, darken, fillOrder, true);
            Paint(boltFrom, Layout.LinkConnectorBoltColor, darken, boltOrder, hasRoom);
            Paint(boltTo, Layout.LinkConnectorBoltColor, darken, boltOrder, hasRoom);
            if (!bar.gameObject.activeSelf)
            {
                bar.gameObject.SetActive(true);
            }
        }

        /// <summary>Hides the connector; it stays in its pool.</summary>
        public void Hide()
        {
            SetActive(bar.gameObject, false);
            SetActive(boltFrom.gameObject, false);
            SetActive(boltTo.gameObject, false);
        }

        private static void Paint(SpriteRenderer renderer, Color color, float darken, int sortingOrder, bool isShown)
        {
            renderer.color = BotView.Darkened(color, darken, 1f);
            renderer.sortingOrder = sortingOrder;
            SetActive(renderer.gameObject, isShown);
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
