using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Conveyor as a code-drawn rounded track and what lies under the
    /// Board: four layered rounded rectangles (outer rim, lane, inner rim, then
    /// the Board panel, whose edge is the track's inner edge), all from the one
    /// generated rounded sprite so they batch; chevrons on the lane pointing
    /// the way Bots travel; and the Tray stack at the gate. The chevrons are
    /// spread evenly by arc length along the rounded <see cref="ConveyorVisualPath"/>,
    /// the path the Bots ride, so they turn smoothly through the corners, and they
    /// move at the Bots' world speed from the view-side belt speed, which eases to each new simulation speed over
    /// <see cref="EffectsConfig.BeltSpeedTweenSeconds"/> (Finale, and a stop on Won or
    /// Lost). Bots are drawn by <see cref="BotView"/>. Module 22: when the Finale
    /// starts a light wave runs once around the track, and an Add Tray flight
    /// landing squashes the top gate Tray.
    /// </summary>
    public sealed class ConveyorView
    {
        private readonly SpriteLibrary sprites;
        private readonly Transform root;
        private readonly List<SpriteRenderer> chevrons = new List<SpriteRenderer>();
        private readonly SpriteRenderer[] gateTrays = new SpriteRenderer[Layout.GateTrayStackCount];
        private readonly EffectsConfig config;
        private readonly ProgressTween wave;
        private readonly ProgressTween traySquash;
        private Vector3 gateTrayScale;
        private ConveyorVisualPath path;
        private int chevronCount;
        private float chevronSpacing;
        private float speed;
        private float fromSpeed;
        private float targetSpeed;
        private float tweenElapsed;
        private float offset;

        /// <summary>Where the tray counter text sits: below the gate Tray stack.</summary>
        public Vector2 TrayCounterAnchor { get; }

        /// <summary>
        /// Creates the track under <paramref name="parent"/>; the chevrons come with
        /// <see cref="SetPath"/>. Its wave and squash tweens carry <paramref name="levelId"/>.
        /// </summary>
        public ConveyorView(Transform parent, EffectsConfig config, object levelId, SpriteLibrary sprites)
        {
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            wave = new ProgressTween(levelId, ColorChevrons, ColorChevrons);
            traySquash = new ProgressTween(levelId, ApplyTraySquash, ApplyTraySquash);
            root = new GameObject("Conveyor").transform;
            root.SetParent(parent, false);

            Layer("TrackRim", Layout.TrackColor, Layout.Sorting.TrackRim, 0f);
            Layer("TrackLane", Layout.TrackLaneColor, Layout.Sorting.TrackLane, Layout.TrackRimWidth);
            Layer("TrackInnerRim", Layout.TrackColor, Layout.Sorting.TrackInnerRim, Layout.ConveyorWidth - Layout.TrackRimWidth);
            Layer("BoardPanel", Layout.BoardPanelColor, Layout.Sorting.BoardPanel, Layout.ConveyorWidth);
            PanelShadow("PanelShadowTop", true);
            PanelShadow("PanelShadowLeft", false);

            var traySize = Layout.TrayOnBeltFraction * Layout.ConveyorWidth;
            for (var i = 0; i < Layout.GateTrayStackCount; i++)
            {
                var tray = sprites.MakeTinted(root, "GateTray" + i, sprites.Art.Tray, Layout.TrayTint, Layout.Sorting.GateTrays);
                var position = Layout.GatePosition + Layout.GateTrayStackStep * i;

                // One sorting order for the stack; each Tray is a step nearer the camera than the one under it.
                tray.transform.localPosition = new Vector3(position.x, position.y, -i * Layout.SharedOrderDepthStep);
                tray.transform.localScale = SpriteLibrary.FitScale(tray.sprite, traySize, traySize);
                gateTrays[i] = tray;
            }

            gateTrayScale = gateTrays.Length > 0 ? gateTrays[0].transform.localScale : Vector3.one;
            TrayCounterAnchor = Layout.GatePosition + Layout.TrayCounterOffset;
        }

        /// <summary>Where the top Tray of the Gate stack sits: an Add Tray flight lands there.</summary>
        public Vector2 TopGateTrayPosition => Layout.GatePosition + Layout.GateTrayStackStep * (Layout.GateTrayStackCount - 1);

        /// <summary>FinaleEntered: a light wave runs once around the track from the Gate (Module 22).</summary>
        public void BeginFinaleWave()
        {
            wave.Start(config.FinaleWaveSeconds);
            ColorChevrons();
        }

        /// <summary>An Add Tray flight landed: the top gate Tray squashes and settles.</summary>
        public void SquashTopTray() => traySquash.Start(config.AddTrayLandSeconds);

        /// <summary>Ends the wave and the squash at once, chevrons and Trays back as drawn (restart).</summary>
        public void ResetEffects()
        {
            wave.Stop();
            traySquash.Stop();
            ColorChevrons();
            ApplyTraySquash();
        }

        // Each chevron mixed toward the wave colour by its brightness under the wave's head; plain once it has passed.
        private void ColorChevrons()
        {
            var isRunning = wave.IsRunning && path != null && path.Length > 0f;
            for (var i = 0; i < chevronCount; i++)
            {
                var brightness = isRunning
                    ? FinaleWave.Brightness((i * chevronSpacing + offset) / path.Length, wave.Value, config.FinaleWaveWidth)
                    : 0f;
                chevrons[i].color = Color.Lerp(Layout.ChevronColor, config.FinaleWaveColor, brightness);
            }
        }

        private void ApplyTraySquash()
        {
            if (gateTrays.Length == 0)
            {
                return;
            }

            var top = gateTrays[gateTrays.Length - 1];
            var squash = traySquash.IsRunning ? EffectCurves.LandSquash(traySquash.Elapsed, traySquash.Seconds, config.AddTrayLandSquash) : Vector2.one;
            top.transform.localScale = new Vector3(gateTrayScale.x * squash.x, gateTrayScale.y * squash.y, 1f);
        }

        /// <summary>
        /// How many chevrons a lap of <paramref name="lapUnits"/> carries at about
        /// <paramref name="spacing"/> lap units apart: rounded so they divide the
        /// lap evenly, at least one.
        /// </summary>
        public static int ChevronCount(float lapLength, float spacing) =>
            spacing <= 0f ? 1 : Mathf.Max(1, Mathf.RoundToInt(lapLength / spacing));

        /// <summary>Lays the chevrons out evenly along the rounded <paramref name="visualPath"/> (each level start), reusing pooled ones.</summary>
        public void SetPath(ConveyorVisualPath visualPath)
        {
            path = visualPath;
            chevronCount = ChevronCount(path.Length, Layout.ChevronSpacingWorld);
            chevronSpacing = path.Length / chevronCount;
            while (chevrons.Count < chevronCount)
            {
                var chevron = sprites.MakeSprite(root, "Chevron" + chevrons.Count, sprites.Chevron, Layout.ChevronColor, Layout.Sorting.Chevrons);
                chevron.transform.localScale = new Vector3(Layout.ChevronSize, Layout.ChevronSize, 1f);
                chevrons.Add(chevron);
            }

            for (var i = 0; i < chevrons.Count; i++)
            {
                chevrons[i].gameObject.SetActive(i < chevronCount);
            }

            PlaceChevrons();
        }

        /// <summary>Sets the track to <paramref name="lapUnitsPerSecond"/> at once (start and restart).</summary>
        public void SnapSpeed(float lapUnitsPerSecond)
        {
            speed = lapUnitsPerSecond;
            fromSpeed = lapUnitsPerSecond;
            targetSpeed = lapUnitsPerSecond;
            tweenElapsed = config.BeltSpeedTweenSeconds;
        }

        /// <summary>
        /// Advances the chevrons by <paramref name="deltaSeconds"/> toward
        /// <paramref name="lapUnitsPerSecond"/>: a new target starts a linear ease
        /// from the current speed.
        /// </summary>
        public void Animate(float lapUnitsPerSecond, float deltaSeconds)
        {
            if (!Mathf.Approximately(lapUnitsPerSecond, targetSpeed))
            {
                fromSpeed = speed;
                targetSpeed = lapUnitsPerSecond;
                tweenElapsed = 0f;
            }

            if (tweenElapsed < config.BeltSpeedTweenSeconds)
            {
                tweenElapsed += deltaSeconds;
                speed = Mathf.Lerp(fromSpeed, targetSpeed, Mathf.Clamp01(tweenElapsed / config.BeltSpeedTweenSeconds));
            }

            if (speed == 0f || path == null)
            {
                return;
            }

            // At the Bots' world speed on the edges; kept within one spacing so the float never loses precision.
            offset = Mathf.Repeat(offset + speed * path.WorldPerUnitOnEdges * deltaSeconds, chevronSpacing);
            PlaceChevrons();
        }

        private void PlaceChevrons()
        {
            if (path == null)
            {
                return;
            }

            for (var i = 0; i < chevronCount; i++)
            {
                var point = path.PointAt(path.StartArc + i * chevronSpacing + offset, true, out var tangent);
                var chevron = chevrons[i].transform;
                chevron.localPosition = point;
                chevron.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
            }
        }

        // A soft inner shadow along the panel's top (or left) edge, dark at the edge and fading inward, so the Board
        // sits in a shallow recess; shortened by the panel's corner radius so it stays inside the rounded corners.
        private void PanelShadow(string name, bool isTop)
        {
            var side = Layout.ConveyorOuterSize - 2f * Layout.ConveyorWidth;
            var cornerRadius = Mathf.Max(0f, Layout.TrackCornerRadius - Layout.ConveyorWidth);
            var length = Mathf.Max(0f, side - 2f * cornerRadius);
            var depth = Layout.BoardPanelShadowWidth;
            var inward = side * 0.5f - depth * 0.5f;
            var shadow = sprites.MakeSprite(root, name, sprites.FadeRamp, new Color(0f, 0f, 0f, Layout.BoardPanelShadowAlpha), Layout.Sorting.BoardPanelShadow);

            // The ramp is opaque at its -x end: turned so that end lies on the edge and the fade runs inward.
            shadow.transform.localPosition = Layout.ConveyorCenter + (isTop ? new Vector2(0f, inward) : new Vector2(-inward, 0f));
            shadow.transform.localRotation = Quaternion.Euler(0f, 0f, isTop ? -90f : 0f);
            shadow.transform.localScale = SpriteLibrary.FitScale(shadow.sprite, depth, length);
        }

        // One rounded layer of the track, inset from the Conveyor's outer edge; its corner shrinks with the inset.
        private void Layer(string name, Color color, int sortingOrder, float inset)
        {
            var side = Layout.ConveyorOuterSize - 2f * inset;
            var layer = sprites.MakeRounded(root, name, color, sortingOrder);
            layer.transform.localPosition = Layout.ConveyorCenter;
            SpriteLibrary.SetRoundedRect(layer, new Vector2(side, side), Mathf.Max(0f, Layout.TrackCornerRadius - inset));
        }
    }
}
