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

        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly TextMeshPro label;
        private int shownAmmo = int.MinValue;
        private float shownSize = -1f;

        /// <summary>Creates an inactive Bot under <paramref name="parent"/>.</summary>
        public BotView(Transform parent, string name)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            body = SpriteLibrary.MakeSquare(root, "Body", Color.white, Vector2.one, Layout.Sorting.Bots);
            label = SpriteLibrary.MakeText(root, "Ammo", Layout.BotFontSizePerUnit, Layout.Sorting.BotText);
            root.gameObject.SetActive(false);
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

        /// <summary>Hides the Bot; it stays in its pool.</summary>
        public void Hide()
        {
            if (root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(false);
            }
        }

        // ammo == int.MinValue shows the hidden label.
        private void Show(Vector2 position, Color color, int ammo, float alpha, float size)
        {
            root.localPosition = position;
            color.a = alpha;
            body.color = color;
            label.alpha = alpha;

            if (!Mathf.Approximately(size, shownSize))
            {
                shownSize = size;
                body.transform.localScale = new Vector3(size, size, 1f);
                label.fontSize = Layout.BotFontSizePerUnit * size;
            }

            if (ammo != shownAmmo)
            {
                shownAmmo = ammo;
                if (ammo == int.MinValue)
                {
                    label.SetText(HiddenLabel);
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
