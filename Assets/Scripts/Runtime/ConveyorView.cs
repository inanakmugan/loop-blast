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
    /// <see cref="Layout.BeltSpeedTweenSeconds"/> (Finale, and a stop on Won or
    /// Lost). Bots are drawn by <see cref="BotView"/>.
    /// </summary>
    public sealed class ConveyorView
    {
        private readonly Transform root;
        private readonly List<SpriteRenderer> chevrons = new List<SpriteRenderer>();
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

        /// <summary>Creates the track under <paramref name="parent"/>; the chevrons come with <see cref="SetPath"/>.</summary>
        public ConveyorView(Transform parent)
        {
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
                var tray = SpriteLibrary.MakeTinted(root, "GateTray" + i, SpriteLibrary.Art.Tray, Layout.TrayTint, Layout.Sorting.GateTrays);
                tray.transform.localPosition = Layout.GatePosition + Layout.GateTrayStackStep * i;
                tray.transform.localScale = SpriteLibrary.FitScale(tray.sprite, traySize, traySize);
            }

            TrayCounterAnchor = Layout.GatePosition + Layout.TrayCounterOffset;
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
                var chevron = SpriteLibrary.MakeSprite(root, "Chevron" + chevrons.Count, SpriteLibrary.Chevron, Layout.ChevronColor, Layout.Sorting.Chevrons);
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
            tweenElapsed = Layout.BeltSpeedTweenSeconds;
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

            if (tweenElapsed < Layout.BeltSpeedTweenSeconds)
            {
                tweenElapsed += deltaSeconds;
                speed = Mathf.Lerp(fromSpeed, targetSpeed, Mathf.Clamp01(tweenElapsed / Layout.BeltSpeedTweenSeconds));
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
            var shadow = SpriteLibrary.MakeSprite(root, name, SpriteLibrary.FadeRamp, new Color(0f, 0f, 0f, Layout.BoardPanelShadowAlpha), Layout.Sorting.BoardPanelShadow);

            // The ramp is opaque at its -x end: turned so that end lies on the edge and the fade runs inward.
            shadow.transform.localPosition = Layout.ConveyorCenter + (isTop ? new Vector2(0f, inward) : new Vector2(-inward, 0f));
            shadow.transform.localRotation = Quaternion.Euler(0f, 0f, isTop ? -90f : 0f);
            shadow.transform.localScale = SpriteLibrary.FitScale(shadow.sprite, depth, length);
        }

        // One rounded layer of the track, inset from the Conveyor's outer edge; its corner shrinks with the inset.
        private void Layer(string name, Color color, int sortingOrder, float inset)
        {
            var side = Layout.ConveyorOuterSize - 2f * inset;
            var layer = SpriteLibrary.MakeRounded(root, name, color, sortingOrder);
            layer.transform.localPosition = Layout.ConveyorCenter;
            SpriteLibrary.SetRoundedRect(layer, new Vector2(side, side), Mathf.Max(0f, Layout.TrackCornerRadius - inset));
        }
    }
}
