using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Slots between the Conveyor and the Queue: the lit pad, a pale floor in a
    /// lilac frame, its colours baked in, tinted red while the Slots-full warning is on. Parked Bots are drawn by BotView at
    /// <see cref="SlotAnchor"/>; this view only knows the frames.
    /// </summary>
    public sealed class SlotsView
    {
        private readonly Transform root;
        private readonly List<SpriteRenderer> frames = new List<SpriteRenderer>();
        private int slotCount;

        /// <summary>Creates an empty Slot row under <paramref name="parent"/>.</summary>
        public SlotsView(Transform parent)
        {
            root = new GameObject("Slots").transform;
            root.SetParent(parent, false);
        }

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

        /// <summary>Shows or clears the Slots-full red tint (MECHANICS section 7).</summary>
        public void SetWarning(bool isActive)
        {
            var color = isActive ? Layout.SlotWarningColor : Color.white;
            for (var i = 0; i < slotCount; i++)
            {
                frames[i].color = color;
            }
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
    }
}
