using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Slots between the Conveyor and the Queue: the lit pad, a pale floor in a
    /// lilac frame, its colours baked in. While the Slots-full warning is on the
    /// frames pulse between white and the warning red (Module 22). Parked Bots are drawn by BotView at
    /// <see cref="SlotAnchor"/>; this view only knows the frames.
    /// </summary>
    public sealed class SlotsView
    {
        private readonly Transform root;
        private readonly List<SpriteRenderer> frames = new List<SpriteRenderer>();
        private readonly EffectsConfig config;
        private readonly ProgressTween pulse;
        private int slotCount;

        /// <summary>Creates an empty Slot row under <paramref name="parent"/>; its warning pulse carries <paramref name="levelId"/>.</summary>
        public SlotsView(Transform parent, EffectsConfig config, object levelId)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            pulse = new ProgressTween(levelId, ApplyPulse, null);
            root = new GameObject("Slots").transform;
            root.SetParent(parent, false);
        }

        /// <summary>True while the Slots-full warning pulses.</summary>
        public bool IsWarning => pulse.IsRunning;

        /// <summary>Lays out <paramref name="count"/> frames, reusing existing ones, with the warning off.</summary>
        public void Build(int count)
        {
            slotCount = count;
            while (frames.Count < count)
            {
                var frame = SpriteLibrary.MakeSprite(root, "Slot" + frames.Count, SpriteLibrary.Art.Slot, Color.white, Layout.Sorting.Slots);
                frame.transform.localScale = SpriteLibrary.FitScale(frame.sprite, Layout.SlotSize, Layout.SlotSize);
                frames.Add(frame);
            }

            for (var i = 0; i < frames.Count; i++)
            {
                var isUsed = i < count;
                frames[i].gameObject.SetActive(isUsed);
                if (isUsed)
                {
                    frames[i].transform.localPosition = SlotAnchor(i);
                }
            }

            SetWarning(false);
        }

        /// <summary>World centre of Slot <paramref name="index"/>, where a parked Bot sits.</summary>
        public Vector2 SlotAnchor(int index) => Layout.SlotCenter(index, slotCount);

        /// <summary>Starts or stops the Slots-full pulse (MECHANICS section 7); stopped, the frames are white.</summary>
        public void SetWarning(bool isActive)
        {
            if (isActive)
            {
                if (!pulse.IsRunning)
                {
                    pulse.StartLooping(config.SlotWarnPulseSeconds);
                    ApplyPulse();
                }

                return;
            }

            pulse.Stop();
            Tint(Color.white);
        }

        /// <summary>The Slot whose frame contains <paramref name="worldPoint"/>, or null.</summary>
        public int? HitTest(Vector2 worldPoint)
        {
            var half = Layout.SlotSize / 2f;
            for (var i = 0; i < slotCount; i++)
            {
                var center = SlotAnchor(i);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return i;
                }
            }

            return null;
        }

        private void ApplyPulse() =>
            Tint(Color.Lerp(Color.white, config.SlotWarnColor, EffectCurves.PulseMix(pulse.Value, config.SlotWarnMinMix)));

        private void Tint(Color color)
        {
            for (var i = 0; i < slotCount; i++)
            {
                frames[i].color = color;
            }
        }
    }
}
