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

        /// <summary>Creates a hidden connector under <paramref name="parent"/>.</summary>
        public LinkConnectorView(Transform parent, string name)
        {
            bar = new GameObject(name).transform;
            bar.SetParent(parent, false);
            rim = SpriteLibrary.MakeRounded(bar, "Rim", Layout.LinkConnectorRimColor, Layout.Sorting.LinkConnectorRim);
            fill = SpriteLibrary.MakeRounded(bar, "Fill", Layout.LinkConnectorFillColor, Layout.Sorting.LinkConnectorFill);
            boltFrom = SpriteLibrary.MakeSprite(parent, name + "BoltFrom", SpriteLibrary.Circle, Layout.LinkConnectorBoltColor, Layout.Sorting.LinkConnectorBolt);
            boltTo = SpriteLibrary.MakeSprite(parent, name + "BoltTo", SpriteLibrary.Circle, Layout.LinkConnectorBoltColor, Layout.Sorting.LinkConnectorBolt);
            var bolt = new Vector3(Layout.LinkConnectorBoltSize, Layout.LinkConnectorBoltSize, 1f);
            boltFrom.transform.localScale = bolt;
            boltTo.transform.localScale = bolt;
            Hide();
        }

        /// <summary>
        /// Joins the Bots centred at <paramref name="from"/> and <paramref name="to"/>,
        /// whose bodies reach <paramref name="bodyHalf"/> from their centres; the
        /// bolts sit just outside them. <paramref name="darken"/> mixes it toward the
        /// background like a back Queue row. <paramref name="isHand"/> draws it above the
        /// Hand-mode panel.
        /// </summary>
        public void Show(Vector2 from, Vector2 to, float bodyHalf, float darken, bool isHand)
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

            var boltReach = bodyHalf + Layout.LinkConnectorBoltSize * 0.75f;
            boltFrom.transform.localPosition = from + direction * boltReach;
            boltTo.transform.localPosition = to - direction * boltReach;

            // Bolts only where the gap between the Bots leaves room for them.
            var hasRoom = length > 2f * boltReach;
            Paint(rim, Layout.LinkConnectorRimColor, darken, isHand ? Layout.Sorting.HandLinkConnectorRim : Layout.Sorting.LinkConnectorRim, true);
            Paint(fill, Layout.LinkConnectorFillColor, darken, isHand ? Layout.Sorting.HandLinkConnectorFill : Layout.Sorting.LinkConnectorFill, true);
            var boltOrder = isHand ? Layout.Sorting.HandLinkConnectorBolt : Layout.Sorting.LinkConnectorBolt;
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
