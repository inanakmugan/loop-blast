using System;
using System.Collections.Generic;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The cap logic of one effect pool (D52): a fixed number of slots, all
    /// created with the level, handed out by index. When every slot is in use
    /// <see cref="TryTake"/> fails and the caller skips its effect; the pool
    /// never grows. The caller owns the objects and keeps them in an array by
    /// the same index. Plain C# so it can be tested.
    /// </summary>
    public sealed class EffectPool
    {
        private readonly Stack<int> free;
        private readonly bool[] isActive;

        /// <summary>Creates a pool of <paramref name="capacity"/> slots, all free.</summary>
        public EffectPool(int capacity)
        {
            if (capacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "A pool cannot have a negative capacity.");
            }

            isActive = new bool[capacity];
            free = new Stack<int>(capacity);
            Clear();
        }

        /// <summary>Slots in the pool, free or not.</summary>
        public int Capacity => isActive.Length;

        /// <summary>Slots in use.</summary>
        public int ActiveCount => Capacity - free.Count;

        /// <summary>True while slot <paramref name="index"/> is in use.</summary>
        public bool IsActive(int index) => index >= 0 && index < isActive.Length && isActive[index];

        /// <summary>Takes a free slot; false (index -1) when every slot is in use.</summary>
        public bool TryTake(out int index)
        {
            if (free.Count == 0)
            {
                index = -1;
                return false;
            }

            index = free.Pop();
            isActive[index] = true;
            return true;
        }

        /// <summary>Frees slot <paramref name="index"/>; false when it is out of range or already free, so a slot is never handed out twice.</summary>
        public bool Return(int index)
        {
            if (!IsActive(index))
            {
                return false;
            }

            isActive[index] = false;
            free.Push(index);
            return true;
        }

        /// <summary>Frees every slot (restart, teardown). Slot 0 is handed out first afterwards.</summary>
        public void Clear()
        {
            free.Clear();
            for (var i = isActive.Length - 1; i >= 0; i--)
            {
                isActive[i] = false;
                free.Push(i);
            }
        }
    }
}
