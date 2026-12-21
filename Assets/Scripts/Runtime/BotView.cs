using System.Collections.Generic;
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
    /// Module 22 motion: an upright motion transform carries the body, screen
    /// and number (not the Tray) and applies the launch stretch, the landing
    /// squash, the vanish shrink and the shot recoil, defined in the Bot's own
    /// axes and turned by <see cref="BotSquash"/>; it never moves the root, so
    /// positions, linked spacing and connectors are untouched. Queue Bots never
    /// start a motion, so theirs stays identity.
    /// </summary>
    public sealed class BotView
    {
        /// <summary>Label of a hidden ("?") Bot.</summary>
        public const string HiddenLabel = "?";

        private readonly Transform root;
        private readonly Transform trayFacing;
        private readonly Transform motion;
        private readonly Transform facing;
        private readonly Transform antennaLeft;
        private readonly Transform antennaRight;
        private readonly Transform front;
        private readonly EffectsConfig config;
        private readonly SpriteLibrary sprites;
        private readonly ProgressTween motionTween;
        private readonly ProgressTween kickTween;
        private MotionKind motionKind;
        private float dropDistance;
        private float recoilDistance;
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

        // The launched Bot's SortingGroup (DrawAsOneUnit); null for Queue Bots. Its order rises while the Bot waits
        // in the temporary Slot row, which is drawn over the Conveyor (Module 33).
        private SortingGroup sortingGroup;

        // What the body shows; each look decides the sprite, the tint and whether screen and number show.
        private enum Look
        {
            None,
            Colored,
            Hidden,
            Locked,
            Super
        }

        // The Module 22 motion running on the motion transform.
        private enum MotionKind
        {
            None,
            Launch,
            Park,
            Vanish
        }

        /// <summary>
        /// Creates an inactive Bot under <paramref name="parent"/>, drawn from
        /// <paramref name="sprites"/>. Its motion tweens carry
        /// <paramref name="levelId"/>, so a restart or teardown kills them.
        /// </summary>
        public BotView(Transform parent, string name, EffectsConfig config, object levelId, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            motionTween = new ProgressTween(levelId, null, EndMotion);
            kickTween = new ProgressTween(levelId, null, null);
            var art = sprites.Art;
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            outline = sprites.MakeSprite(root, "Outline", art.BotSilhouette, Layout.HandOutlineColor, Layout.Sorting.BotOutline);
            outline.gameObject.SetActive(false);

            // The Tray turns with the Bot but never squashes or recoils, so it has its own facing.
            trayFacing = new GameObject("TrayFacing").transform;
            trayFacing.SetParent(root, false);
            tray = sprites.MakeTinted(trayFacing, "Tray", art.Tray, Layout.TrayTint, Layout.Sorting.BeltTray);
            var traySize = Layout.TrayOnBeltFraction * Layout.ConveyorWidth;
            tray.transform.localScale = SpriteLibrary.FitScale(tray.sprite, traySize, traySize);
            tray.gameObject.SetActive(false);

            motion = new GameObject("Motion").transform;
            motion.SetParent(root, false);
            facing = new GameObject("Facing").transform;
            facing.SetParent(motion, false);
            body = sprites.MakeTinted(facing, "Body", art.BotBody, Color.white, Layout.Sorting.Bots);
            shadow = sprites.MakeShadow(body, Layout.Sorting.BotShadow);
            antennaLeft = MakeAnchor("AntennaLeft");
            antennaRight = MakeAnchor("AntennaRight");
            front = MakeAnchor("Front");
            screen = sprites.MakeRounded(motion, "Screen", Layout.BotScreenColor, Layout.Sorting.BotScreen);
            label = sprites.MakeNumberText(motion, "Ammo", Layout.BotFontSizePerUnit, Layout.Sorting.BotText);
            root.gameObject.SetActive(false);
        }

        /// <summary>Current world position; where a vanish puff is shown.</summary>
        public Vector2 Position => root.localPosition;

        /// <summary>True while the Bot is drawn.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>The Bot's current size in world units (Conveyor, Slot or Queue).</summary>
        public float Size => shownSize;

        /// <summary>True while a spent Bot shrinks away (<see cref="BeginVanish"/>); GameView then leaves it where it is.</summary>
        public bool IsVanishing => motionKind == MotionKind.Vanish;

        /// <summary>World position of the left antenna ball, with the Bot's turn, squash and recoil.</summary>
        public Vector2 AntennaLeft => antennaLeft.position;

        /// <summary>World position of the right antenna ball.</summary>
        public Vector2 AntennaRight => antennaRight.position;

        /// <summary>World position of the Bot's front, where projectiles and the muzzle flash start.</summary>
        public Vector2 Front => front.position;

        /// <summary>Seconds since the Bot's last shot while its kick runs; -1 otherwise (no flash, no pulse).</summary>
        public float KickElapsed => kickTween.IsRunning ? kickTween.Elapsed : -1f;

        /// <summary>
        /// The Bot came onto the Conveyor (ShooterEntered), from the Queue, a
        /// Slot or a Hand pick: it stretches out, then squashes onto its Tray and settles.
        /// </summary>
        public void BeginLaunch() => BeginMotion(MotionKind.Launch, config.LaunchSeconds);

        /// <summary>The Bot parked (ShooterParked): it drops <paramref name="distance"/> world units into its Slot, squashes and settles.</summary>
        public void BeginPark(float distance)
        {
            dropDistance = distance;
            BeginMotion(MotionKind.Park, config.ParkSeconds);
        }

        /// <summary>
        /// The Bot's Shooter vanished at 0 Ammo (ShooterVanished): its Tray goes at
        /// once, as before, and the Bot shrinks to nothing where it is, then hides.
        /// False, and nothing happens, when the Bot is not on screen.
        /// </summary>
        public bool BeginVanish()
        {
            if (!IsShown)
            {
                return false;
            }

            tray.gameObject.SetActive(false);
            kickTween.Stop();
            BeginMotion(MotionKind.Vanish, config.VanishSeconds);
            return true;
        }

        /// <summary>The Bot fired a hit: its body kicks back <paramref name="distance"/> world units from the Board and returns.</summary>
        public void Kick(float distance)
        {
            recoilDistance = distance;
            kickTween.Start(config.ShotKickSeconds);
        }

        /// <summary>Stops every motion and puts the body back in shape (restart).</summary>
        public void ResetMotion()
        {
            motionTween.Stop();
            kickTween.Stop();
            motionKind = MotionKind.None;
            motion.localScale = Vector3.one;
            motion.localPosition = Vector3.zero;
            SpriteLibrary.SyncShadow(shadow, body);
        }

        /// <summary>
        /// Writes the current squash, stretch, drop, shrink and recoil onto the
        /// motion transform for the Bot's current turn. Apply calls it; GameView
        /// calls it for a vanishing Bot it no longer applies.
        /// </summary>
        public void RefreshMotion()
        {
            var scale = Vector2.one;
            var along = 0f;
            var elapsed = motionTween.Elapsed;
            switch (motionKind)
            {
                case MotionKind.Launch:
                    scale = EffectCurves.SquashScale(
                        elapsed, config.LaunchStretch, config.LaunchStretchSeconds, config.LandSquash, config.LandSquashSeconds, config.SettleSeconds);
                    break;
                case MotionKind.Park:
                    scale = EffectCurves.SquashScale(
                        elapsed, Vector2.one, config.SlotDropSeconds, config.LandSquash, config.LandSquashSeconds, config.SettleSeconds);
                    along = EffectCurves.DropOffset(elapsed, config.SlotDropSeconds, dropDistance);
                    break;
                case MotionKind.Vanish:
                    var shrink = EffectCurves.VanishScale(elapsed, config.VanishSeconds);
                    scale = new Vector2(shrink, shrink);
                    break;
            }

            if (kickTween.IsRunning)
            {
                along -= EffectCurves.Recoil(kickTween.Elapsed, config.BotRecoilSeconds, recoilDistance);
            }

            var angle = float.IsNaN(shownAngle) ? 0f : shownAngle;
            var worldScale = BotSquash.WorldAxisScale(angle, scale);
            var offset = BotSquash.WorldOffset(angle, new Vector2(0f, along));
            motion.localScale = new Vector3(worldScale.x, worldScale.y, 1f);
            motion.localPosition = new Vector3(offset.x, offset.y, 0f);
        }

        private void BeginMotion(MotionKind kind, float seconds)
        {
            motionKind = kind;
            motionTween.Start(seconds);
        }

        // The motion tween reached its end: a vanished Bot hides, any other is back in shape.
        private void EndMotion()
        {
            var wasVanishing = motionKind == MotionKind.Vanish;
            motionKind = MotionKind.None;
            motion.localScale = Vector3.one;
            motion.localPosition = Vector3.zero;

            // A turn during the squash synced the shadow under the squash; back in shape, it is synced again.
            SpriteLibrary.SyncShadow(shadow, body);
            if (wasVanishing)
            {
                Hide();
            }
        }

        private Transform MakeAnchor(string name)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(facing, false);
            return anchor;
        }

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
            if (sortingGroup == null)
            {
                sortingGroup = root.GetComponent<SortingGroup>();
                if (sortingGroup == null)
                {
                    sortingGroup = root.gameObject.AddComponent<SortingGroup>();
                }

                sortingGroup.sortingOrder = Layout.Sorting.Bots;
            }
        }

        /// <summary>
        /// Shows the Bot's silhouette, slightly larger, behind it at <paramref name="alpha"/>
        /// (the Hand-mode pulse); 0 or less hides it.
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

        /// <summary>
        /// Shows the gold Super bot on its flight (Module 49): at <paramref name="position"/>, leaning
        /// <paramref name="angle"/> degrees, at <paramref name="alpha"/>, squashed by <paramref name="squash"/> in its
        /// own axes (x across, y along the way it faces; one when at rest). It never runs a Module 22 motion.
        /// </summary>
        public void ShowSuper(Vector2 position, float size, float angle, float alpha, Vector2 squash)
        {
            Show(position, Look.Super, Color.white, 0, alpha, size, angle, false);
            var worldScale = BotSquash.WorldAxisScale(angle, squash);
            motion.localScale = new Vector3(worldScale.x, worldScale.y, 1f);
            motion.localPosition = Vector3.zero;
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
            ShooterInstance shooter, IReadOnlyList<Color> colors, ConveyorVisualPath visualPath, float arc, bool wrapLap, SlotsView slots, float size)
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
                case ShooterLocation.InTemporaryRow:
                    position = slots.TemporaryAnchor(shooter.TemporaryIndex);
                    size = slots.TemporaryBotSize;
                    break;
                default:
                    Hide();
                    return;
            }

            if (sortingGroup != null)
            {
                var order = shooter.Location == ShooterLocation.InTemporaryRow ? Layout.Sorting.TemporaryRowBots : Layout.Sorting.Bots;
                if (sortingGroup.sortingOrder != order)
                {
                    sortingGroup.sortingOrder = order;
                }
            }

            Show(position, Look.Colored, colors[shooter.Color.Value], shooter.Ammo, 1f, size, angle, isOnBelt);

            // Further along the path is closer to the camera, so a touching linked member ahead covers the one behind.
            var depth = isOnBelt ? -arc * Layout.BotDepthPerWorldUnit : 0f;
            root.localPosition = new Vector3(position.x, position.y, depth);
            RefreshMotion();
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
            var art = sprites.Art;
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

            // Only the Colour Bot is a tinted sprite; the hidden Bot, the Super bot and the Lock are fixed art.
            body.sharedMaterial = look == Look.Colored ? sprites.TintedMaterial : sprites.SpriteMaterial;
            SpriteLibrary.SyncShadow(shadow, body);
            PlaceAnchor(antennaLeft, Layout.BotAntennaLeft, canvas);
            PlaceAnchor(antennaRight, Layout.BotAntennaRight, canvas);
            PlaceAnchor(front, Layout.BotFront, canvas);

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
        // An anchor at a point of the canvas given in fractions from its top-left corner, in the body's turned frame.
        private static void PlaceAnchor(Transform anchor, Vector2 fraction, float canvas) =>
            anchor.localPosition = new Vector3((fraction.x - 0.5f) * canvas, (0.5f - fraction.y) * canvas, 0f);

        private void SetAngle(float angle)
        {
            shownAngle = angle;
            facing.localRotation = Quaternion.Euler(0f, 0f, angle);
            trayFacing.localRotation = facing.localRotation;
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
