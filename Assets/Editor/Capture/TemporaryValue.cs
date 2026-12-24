using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// A global setting changed for a while (Module 54): the constructor remembers the old value and sets the new one,
    /// <see cref="Dispose"/> puts the old one back. In a <c>using</c> inside a capture step this holds however the run
    /// ends, because the runner leaves every step through its finally blocks: at the end, after an error or a timeout,
    /// and on Stop. Measure Performance holds the running pipeline's SRP Batcher switch and Time.captureDeltaTime this way.
    /// </summary>
    public sealed class TemporaryValue<T> : IDisposable
    {
        private readonly Func<T> get;
        private readonly Action<T> set;
        private readonly T value;
        private readonly T previous;
        private bool isRestored;

        /// <summary>Remembers what <paramref name="get"/> returns and sets <paramref name="value"/>.</summary>
        public TemporaryValue(Func<T> get, Action<T> set, T value)
        {
            this.get = get ?? throw new ArgumentNullException(nameof(get));
            this.set = set ?? throw new ArgumentNullException(nameof(set));
            this.value = value;
            previous = get();
            set(value);
        }

        /// <summary>Whether the setting still has the temporary value; false when something else changed it, or after <see cref="Dispose"/>.</summary>
        public bool IsInForce => !isRestored && EqualityComparer<T>.Default.Equals(get(), value);

        /// <summary>Puts the old value back, once: a later change by someone else is not undone by a second call.</summary>
        public void Dispose()
        {
            if (isRestored)
            {
                return;
            }

            isRestored = true;
            set(previous);
        }
    }
}
