using LoopBlast.Core;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Bot (D18, D49): the bot_body sprite tinted with the Shooter
    /// Colour, a dark screen drawn in code over the image's screen area and
    /// the Ammo number on it; the grey hidden Bot with "?" on its noise screen;
    /// the gold Super Shooter; or a Lock over a Locked Queue cell. On the
    /// Conveyor the body and the Tray under it turn so the Bot faces the Board,
    /// across the lane, while the screen and the number stay upright (the screen shrinks
    /// as needed to stay on the turned body). Launched Bots follow their
    /// ShooterInstance through <see cref="Apply"/>; Queue Bots are placed by
    /// QueueView. Text is only rewritten when the shown value changes, and the
    /// pose only when it changes.
    /// </summary>
    public sealed class BotView
    {
        /// <summary>Label of a hidden ("?") Bot.</summary>
        public const string HiddenLabel = "?";

        private readonly Transform root;
        private readonly Transform facing;
        private readonly SpriteRenderer tray;
        private readonly SpriteRenderer body;
        private readonly SpriteRenderer shadow;
        private readonly SpriteRenderer outline;
        private readonly SpriteRenderer screen;
        private readonly TextMeshPro label;
        private Look shownLook = Look.None;
        private int shownAmmo = int.MinValue;
        private float shownSize = -1f;
        private float shownAngle = float.NaN;
        private bool isHandLayer;

        // What the body shows; each look decides the sprite, the tint and whether screen and number show.
        private enum Look
        {
            None,
            Colored,
            Hidden,
            Locked,
            Super
        }

        /// <summary>Creates an inactive Bot under <paramref name="parent"/>.</summary>
        public BotView(Transform parent, string name)
        {
            var art = SpriteLibrary.Art;
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            outline = SpriteLibrary.MakeSprite(root, "Outline", art.BotSilhouette, Layout.HandOutlineColor, Layout.Sorting.BotOutline);
            outline.gameObject.SetActive(false);
            facing = new GameObject("Facing").transform;
            facing.SetParent(root, false);
            tray = SpriteLibrary.MakeTinted(facing, "Tray", art.Tray, Layout.TrayTint, Layout.Sorting.BeltTray);
            var traySize = Layout.TrayOnBeltFraction * Layout.ConveyorWidth;
            tray.transform.localScale = SpriteLibrary.FitScale(tray.sprite, traySize, traySize);
            tray.gameObject.SetActive(false);
            body = SpriteLibrary.MakeTinted(facing, "Body", art.BotBody, Color.white, Layout.Sorting.Bots);
            shadow = SpriteLibrary.MakeShadow(body, Layout.Sorting.BotShadow);
            screen = SpriteLibrary.MakeRounded(root, "Screen", Layout.BotScreenColor, Layout.Sorting.BotScreen);
            label = SpriteLibrary.MakeNumberText(root, "Ammo", Layout.BotFontSizePerUnit, Layout.Sorting.BotText);
            root.gameObject.SetActive(false);
        }

        /// <summary>Current world position; where a removal flash is shown.</summary>
        public Vector2 Position => root.localPosition;

        /// <summary>
        /// Draws the Bot above the Hand-mode panel (true) or at the normal Bot
        /// layer (false). Only Queue Bots switch.
        /// </summary>
        public void SetHandLayer(bool isHand)
        {
            if (isHand == isHandLayer)
            {
                return;
            }

            isHandLayer = isHand;
            body.sortingOrder = isHand ? Layout.Sorting.HandBots : Layout.Sorting.Bots;
            outline.sortingOrder = isHand ? Layout.Sorting.HandOutline : Layout.Sorting.BotOutline;
            screen.sortingOrder = isHand ? Layout.Sorting.HandBotScreen : Layout.Sorting.BotScreen;
            label.sortingOrder = isHand ? Layout.Sorting.HandBotText : Layout.Sorting.BotText;
        }

        /// <summary>
        /// Makes a launched Bot draw as one unit (body, Tray, screen and number
        /// together), so where two Bots overlap the one closer to the camera,
        /// further along the lap, covers the other whole. Queue Bots, which switch
        /// to the Hand-mode layers, never call this.
        /// </summary>
        public void DrawAsOneUnit()
        {
            if (root.GetComponent<SortingGroup>() == null)
            {
                root.gameObject.AddComponent<SortingGroup>().sortingOrder = Layout.Sorting.Bots;
            }
        }

        /// <summary>
        /// Shows the Bot's silhouette, slightly larger, behind it at <paramref name="alpha"/>
        /// (the Hand-mode pulse and the Lock-open flash); 0 or less hides it.
        /// </summary>
        public void SetOutline(float alpha)
        {
            var isShown = alpha > 0f;
            if (outline.gameObject.activeSelf != isShown)
            {
                outline.gameObject.SetActive(isShown);
            }

            if (!isShown)
            {
                return;
            }

            var color = Layout.HandOutlineColor;
            color.a = alpha;
            outline.color = color;
            var size = shownSize * Layout.BotSpriteScale * Layout.HandOutlineScale;
            outline.transform.localScale = SpriteLibrary.FitScale(outline.sprite, size, size);
        }

        /// <summary>Shows the Bot where it was last drawn, its body tinted <paramref name="color"/> (the removal flash).</summary>
        public void ShowFlash(Color color)
        {
            body.color = color;
            if (!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
            }
        }

        /// <summary>Shows the gold Super Shooter Bot at <paramref name="position"/>, facing up, without a number.</summary>
        public void ShowSuper(Vector2 position, float size)
        {
            Show(position, Look.Super, Color.white, 0, 1f, size, 0f, false);
        }

        /// <summary>
        /// Shows a launched Shooter: on the Conveyor at arc length <paramref name="arc"/>
        /// of the rounded <paramref name="visualPath"/> (GameView maps the lap
        /// position there, or places a linked follower rigidly), <paramref name="size"/>
        /// wide on its Tray and facing the Board; in its Slot at
        /// <see cref="Layout.SlotBotSize"/> facing up when Parked; hidden when Pending
        /// or Gone. When <paramref name="wrapLap"/> is false an arc past the lap end
        /// lies on the exit stub toward the Slot row, because a Normal-phase Bot
        /// leaves the Conveyor there while its group finishes.
        /// </summary>
        public void Apply(
            ShooterInstance shooter, Palette palette, ConveyorVisualPath visualPath, float arc, bool wrapLap, SlotsView slots, float size)
        {
            Vector2 position;
            var angle = 0f;
            var isOnBelt = false;
            switch (shooter.Location)
            {
                case ShooterLocation.OnConveyor:
                    position = visualPath.PointAt(arc, wrapLap, out var tangent);
                    angle = BotPose.FacingBoardAngle(tangent);
                    isOnBelt = true;
                    break;
                case ShooterLocation.Parked:
                    position = slots.SlotAnchor(shooter.SlotIndex);
                    size = Layout.SlotBotSize;
                    break;
                default:
                    Hide();
                    return;
            }

            Show(position, Look.Colored, SpriteLibrary.ParseHex(palette[shooter.Color].Hex), shooter.Ammo, 1f, size, angle, isOnBelt);

            // Further along the path is closer to the camera, so a touching linked member ahead covers the one behind.
            var depth = isOnBelt ? -arc * Layout.BotDepthPerWorldUnit : 0f;
            root.localPosition = new Vector3(position.x, position.y, depth);
        }

        /// <summary>
        /// Shows a Queue cell: revealed with its Color and Ammo, or the hidden Bot
        /// with "?". <paramref name="darken"/> mixes the whole Bot toward the
        /// background (a back row); <paramref name="alpha"/> is only for fades.
        /// </summary>
        public void ShowQueueCell(Vector2 position, Color color, int ammo, bool isHidden, float alpha, float darken, float size)
        {
            if (isHidden)
            {
                Show(position, Look.Hidden, Color.white, 0, alpha, size, 0f, false, darken);
            }
            else
            {
                Show(position, Look.Colored, color, ammo, alpha, size, 0f, false, darken);
            }
        }

        /// <summary>Shows a Locked Queue cell: the Lock, no Bot, no Color and no Ammo (MECHANICS 5.3), darkened like <see cref="ShowQueueCell"/>.</summary>
        public void ShowLockedCell(Vector2 position, float alpha, float darken, float size) =>
            Show(position, Look.Locked, Color.white, 0, alpha, size, 0f, false, darken);

        /// <summary>Hides the Bot; it stays in its pool.</summary>
        public void Hide()
        {
            if (root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(false);
            }
        }

        private void Show(Vector2 position, Look look, Color color, int ammo, float alpha, float size, float angle, bool isOnBelt, float darken = 0f)
        {
            root.localPosition = position;
            if (look != shownLook || !Mathf.Approximately(size, shownSize))
            {
                SetLook(look, size);
            }

            if (!Mathf.Approximately(angle, shownAngle))
            {
                SetAngle(angle);
            }

            if (tray.gameObject.activeSelf != isOnBelt)
            {
                tray.gameObject.SetActive(isOnBelt);
            }

            body.color = Darkened(color, darken, alpha);
            shadow.color = new Color(0f, 0f, 0f, Layout.ShadowAlpha * alpha);
            screen.color = Darkened(Layout.BotScreenColor, darken, alpha);
            label.color = Darkened(Layout.TextColor, darken, alpha);

            if (look == Look.Colored && ammo != shownAmmo)
            {
                shownAmmo = ammo;
                label.SetText("{0}", ammo);
            }

            if (!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// <paramref name="color"/> mixed toward the background by <paramref name="darken"/>,
        /// opaque except for <paramref name="alpha"/>: how a back Queue row is drawn,
        /// so its Colour reads dimmed rather than washed over the background.
        /// </summary>
        public static Color Darkened(Color color, float darken, float alpha)
        {
            var mixed = Color.Lerp(color, Layout.BackgroundColor, darken);
            mixed.a = alpha;
            return mixed;
        }

        private void SetLook(Look look, float size)
        {
            var art = SpriteLibrary.Art;
            shownLook = look;
            shownSize = size;
            shownAmmo = int.MinValue;
            shownAngle = float.NaN;
            var canvas = size * Layout.BotSpriteScale;
            switch (look)
            {
                case Look.Hidden:
                    body.sprite = art.BotHidden;
                    break;
                case Look.Locked:
                    body.sprite = art.Lock;
                    break;
                case Look.Super:
                    body.sprite = art.BotSuper;
                    break;
                default:
                    body.sprite = art.BotBody;
                    break;
            }

            body.transform.localScale = look == Look.Locked
                ? SpriteLibrary.FitInside(body.sprite, size * Layout.LockSizeFraction)
                : SpriteLibrary.FitScale(body.sprite, canvas, canvas);

            // Only the Colour Bot is a tinted sprite; the hidden and Super Bots and the Lock are fixed art.
            body.sharedMaterial = look == Look.Colored ? SpriteLibrary.TintedMaterial : SpriteLibrary.SpriteMaterial;
            SpriteLibrary.SyncShadow(shadow, body);

            var isScreenShown = look == Look.Colored;
            if (screen.gameObject.activeSelf != isScreenShown)
            {
                screen.gameObject.SetActive(isScreenShown);
            }

            var isLabelShown = look == Look.Colored || look == Look.Hidden;
            if (label.gameObject.activeSelf != isLabelShown)
            {
                label.gameObject.SetActive(isLabelShown);
            }

            label.fontSize = Layout.BotFontSizePerUnit * size;
            if (look == Look.Hidden)
            {
                label.SetText(HiddenLabel);
            }
        }

        // Turns the body and its Tray; the screen and number stay upright, ride along with the body's
        // screen area and shrink so the upright screen stays inside the turned one.
        private void SetAngle(float angle)
        {
            shownAngle = angle;
            facing.localRotation = Quaternion.Euler(0f, 0f, angle);
            SpriteLibrary.SyncShadow(shadow, body);
            var canvas = shownSize * Layout.BotSpriteScale;
            var rect = Layout.BotScreenRect;
            var offset = new Vector2((rect.center.x - 0.5f) * canvas, (0.5f - rect.center.y) * canvas);
            var center = (Vector2)(Quaternion.Euler(0f, 0f, angle) * offset);
            var fit = BotPose.ScreenFitScale(angle, rect.width * 0.5f, rect.height * 0.5f);
            screen.transform.localPosition = center;
            SpriteLibrary.SetRoundedRect(screen, new Vector2(rect.width * canvas, rect.height * canvas) * fit, Layout.BotScreenCornerRadius * canvas * fit);
            label.transform.localPosition = center;
        }
    }
}
