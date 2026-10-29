using LoopBlast.Core;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Bot (D18 placeholder): a colored square with its Ammo number.
    /// Launched Bots follow their ShooterInstance through <see cref="Apply"/>;
    /// Queue Bots are placed by QueueView through <see cref="ShowQueueCell"/>.
    /// Text is only rewritten when the shown value changes.
    /// </summary>
    public sealed class BotView
    {
        /// <summary>Label of a hidden ("?") Bot.</summary>
        public const string HiddenLabel = "?";

        // Shown-ammo sentinel for the Locked label; int.MinValue is the hidden label.
        private const int LockedAmmo = int.MinValue + 1;

        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly SpriteRenderer outline;
        private readonly TextMeshPro label;
        private int shownAmmo = int.MinValue;
        private float shownSize = -1f;
        private bool isHandLayer;

        // Set by ShowTubeCell: the body is cut to a strip and the label may be moved or hidden.
        // Show puts body and label back before any other kind of drawing.
        private bool isTubeShape;
        private float bodyHeight;
        private float bodyOffsetY;

        /// <summary>Creates an inactive Bot under <paramref name="parent"/>.</summary>
        public BotView(Transform parent, string name)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            outline = SpriteLibrary.MakeSquare(root, "Outline", Layout.HandOutlineColor, Vector2.one, Layout.Sorting.HandOutline);
            outline.gameObject.SetActive(false);
            body = SpriteLibrary.MakeSquare(root, "Body", Color.white, Vector2.one, Layout.Sorting.Bots);
            label = SpriteLibrary.MakeText(root, "Ammo", Layout.BotFontSizePerUnit, Layout.Sorting.BotText);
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
            label.sortingOrder = isHand ? Layout.Sorting.HandBotText : Layout.Sorting.BotText;
        }

        /// <summary>Shows the pulsing Hand-mode outline at <paramref name="alpha"/>; 0 or less hides it.</summary>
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
            var size = shownSize * Layout.HandOutlineScale;
            if (isTubeShape)
            {
                // Follow the cut body: the same margin around it, nothing below the sleeve.
                var margin = size - shownSize;
                outline.transform.localScale = new Vector3(size, bodyHeight + margin, 1f);
                outline.transform.localPosition = new Vector3(0f, bodyOffsetY, 0f);
                return;
            }

            outline.transform.localScale = new Vector3(size, size, 1f);
            outline.transform.localPosition = Vector3.zero;
        }

        /// <summary>Shows the Bot where it was last drawn, filled with <paramref name="color"/> (removal flash).</summary>
        public void ShowFlash(Color color)
        {
            body.color = color;
            if (!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
            }
        }

        /// <summary>Shows the Bot at <paramref name="position"/> as a plain colored square with <paramref name="text"/> (the Super Shooter placeholder).</summary>
        public void ShowMarker(Vector2 position, Color color, string text, float size)
        {
            Show(position, color, int.MinValue, 1f, size);
            shownAmmo = int.MaxValue;
            label.SetText(text);
        }

        /// <summary>
        /// Shows a launched Shooter where the simulation has it: on the Conveyor at
        /// its lap position plus <paramref name="lapOffset"/> (interpolation since the
        /// last tick), in its Slot when Parked, hidden when Pending or Gone. When
        /// <paramref name="wrapLap"/> is false a position past the lap end follows
        /// the exit stub toward the Slot row instead of wrapping, because a
        /// Normal-phase Bot leaves the Conveyor there while its group finishes.
        /// </summary>
        public void Apply(
            ShooterInstance shooter, Palette palette, ConveyorPath path, SlotsView slots, float lapOffset, bool wrapLap, float size)
        {
            Vector2 position;
            switch (shooter.Location)
            {
                case ShooterLocation.OnConveyor:
                    var lapUnits = path.LapUnits;
                    var lapPosition = shooter.Position + lapOffset;
                    if (lapPosition < lapUnits)
                    {
                        position = path.Evaluate(lapPosition);
                    }
                    else if (wrapLap)
                    {
                        position = path.Evaluate(lapPosition % lapUnits);
                    }
                    else
                    {
                        position = path.EvaluateExit(lapPosition - lapUnits, Layout.ExitStubLength);
                    }

                    break;
                case ShooterLocation.Parked:
                    position = slots.SlotAnchor(shooter.SlotIndex);
                    break;
                default:
                    Hide();
                    return;
            }

            Show(position, SpriteLibrary.ParseHex(palette[shooter.Color].Hex), shooter.Ammo, 1f, size);
        }

        /// <summary>Shows a Queue cell: revealed with its Color and Ammo, or hidden as a grey "?".</summary>
        public void ShowQueueCell(Vector2 position, Color color, int ammo, bool isHidden, float alpha, float size)
        {
            if (isHidden)
            {
                Show(position, Layout.HiddenBotColor, int.MinValue, alpha, size);
            }
            else
            {
                Show(position, color, ammo, alpha, size);
            }
        }

        /// <summary>
        /// Shows the shown Shooter of a Shooter Tube (Module 18), which sits in a
        /// sleeve drawn in front of it. Same size as an ordinary Queue Bot; the
        /// Ammo label is raised by <paramref name="labelOffset"/> into the part above
        /// the sleeve. While it slides up out of the sleeve, the body is cut off
        /// below <paramref name="clipBelowY"/> (the sleeve's bottom edge) and the
        /// label is hidden while its centre is below <paramref name="hideLabelBelowY"/>
        /// (the sleeve's top edge), so nothing shows below the sleeve and no digits
        /// show through it; both are in the parent's space. A Tube is never hidden or Locked.
        /// </summary>
        public void ShowTubeCell(
            Vector2 position, Color color, int ammo, float alpha, float size, float labelOffset, float clipBelowY, float hideLabelBelowY)
        {
            Show(position, color, ammo, alpha, size);
            var top = position.y + size / 2f;
            var visibleBottom = Mathf.Max(position.y - size / 2f, clipBelowY);
            bodyHeight = Mathf.Max(0f, top - visibleBottom);
            bodyOffsetY = (top + visibleBottom) / 2f - position.y;
            body.transform.localScale = new Vector3(size, bodyHeight, 1f);
            body.transform.localPosition = new Vector3(0f, bodyOffsetY, 0f);
            label.transform.localPosition = new Vector3(0f, labelOffset, 0f);
            var isLabelShown = position.y + labelOffset >= hideLabelBelowY;
            if (label.gameObject.activeSelf != isLabelShown)
            {
                label.gameObject.SetActive(isLabelShown);
            }

            isTubeShape = true;
        }

        /// <summary>Shows a Locked Queue cell: the padlock placeholder, no Color and no Ammo (MECHANICS 5.3).</summary>
        public void ShowLockedCell(Vector2 position, float alpha, float size) =>
            Show(position, Layout.LockedBotColor, LockedAmmo, alpha, size);

        /// <summary>Hides the Bot; it stays in its pool.</summary>
        public void Hide()
        {
            if (root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(false);
            }
        }

        // ammo == int.MinValue shows the hidden label, LockedAmmo the Locked label.
        private void Show(Vector2 position, Color color, int ammo, float alpha, float size)
        {
            root.localPosition = position;
            color.a = alpha;
            body.color = color;
            label.alpha = alpha;

            if (!Mathf.Approximately(size, shownSize) || isTubeShape)
            {
                shownSize = size;
                body.transform.localScale = new Vector3(size, size, 1f);
                label.fontSize = Layout.BotFontSizePerUnit * size;
            }

            if (isTubeShape)
            {
                isTubeShape = false;
                body.transform.localPosition = Vector3.zero;
                label.transform.localPosition = Vector3.zero;
                if (!label.gameObject.activeSelf)
                {
                    label.gameObject.SetActive(true);
                }
            }

            if (ammo != shownAmmo)
            {
                shownAmmo = ammo;
                if (ammo == int.MinValue)
                {
                    label.SetText(HiddenLabel);
                }
                else if (ammo == LockedAmmo)
                {
                    label.SetText(Layout.LockedLabel);
                }
                else
                {
                    label.SetText("{0}", ammo);
                }
            }

            if (!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
            }
        }
    }
}
