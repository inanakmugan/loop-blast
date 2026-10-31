using System.Collections.Generic;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Door and Snake steps waiting for their projectiles (Module 22 pass 2):
    /// one entry per projectile flying to an element, in firing order. A hit
    /// that shortened the element carries its new length; one that did not
    /// carries none. Each landing takes the oldest entry, so every step starts
    /// when its own projectile lands, never later than the flight (D52).
    /// Plain C# so it can be tested.
    /// </summary>
    public sealed class PendingRetracts
    {
        /// <summary>The value of an entry whose hit did not change the length.</summary>
        public const int NoStep = -1;

        private Queue<int>[] queues = new Queue<int>[0];

        /// <summary>Sizes the queues for <paramref name="elementCount"/> elements, all empty.</summary>
        public void Resize(int elementCount)
        {
            queues = new Queue<int>[elementCount];
            for (var i = 0; i < elementCount; i++)
            {
                queues[i] = new Queue<int>();
            }
        }

        /// <summary>Entries waiting for element <paramref name="elementId"/>.</summary>
        public int Count(int elementId) => IsKnown(elementId) ? queues[elementId].Count : 0;

        /// <summary>A projectile left for element <paramref name="elementId"/> (ElementHit): an entry without a step.</summary>
        public void AddShot(int elementId)
        {
            if (IsKnown(elementId))
            {
                queues[elementId].Enqueue(NoStep);
            }
        }

        /// <summary>
        /// The element got shorter after its latest hit (DoorRetracted, SnakeRetracted,
        /// right after that ElementHit): its newest entry carries <paramref name="newLength"/>.
        /// False when no projectile is waiting, so the caller steps at once.
        /// </summary>
        public bool SetLatestLength(int elementId, int newLength)
        {
            if (!IsKnown(elementId) || queues[elementId].Count == 0)
            {
                return false;
            }

            // Queue<T> has no "replace last"; rotate the entries once so the newest is rewritten in place.
            var queue = queues[elementId];
            var count = queue.Count;
            for (var i = 0; i < count; i++)
            {
                var value = queue.Dequeue();
                queue.Enqueue(i == count - 1 ? newLength : value);
            }

            return true;
        }

        /// <summary>A projectile landed on element <paramref name="elementId"/>: its entry's length, or <see cref="NoStep"/>.</summary>
        public int Land(int elementId) =>
            IsKnown(elementId) && queues[elementId].Count > 0 ? queues[elementId].Dequeue() : NoStep;

        /// <summary>Forgets every waiting entry (restart).</summary>
        public void Clear()
        {
            for (var i = 0; i < queues.Length; i++)
            {
                queues[i].Clear();
            }
        }

        private bool IsKnown(int elementId) => elementId >= 0 && elementId < queues.Length;
    }
}
