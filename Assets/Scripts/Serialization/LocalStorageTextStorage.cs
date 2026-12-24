using System;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// The web build's <see cref="ITextStorage"/> (Module 53, D88): the browser's
    /// localStorage, which a new upload of the game still finds, with another
    /// storage behind it for a browser that has none, blocks it or is full.
    /// </summary>
    /// <remarks>
    /// <para><b>Reading.</b> The browser first, then the fallback. A marked key is
    /// the exception: the fallback alone answers for it, and no value there means
    /// the key is absent.</para>
    /// <para><b>A refused write</b> goes to the fallback, and then the browser's
    /// older copy is removed, so it is not read back in the newer one's place. When
    /// it cannot be removed, a marker for that key in the fallback says that the
    /// fallback is the newer one. The next write the browser accepts clears the
    /// marker and the fallback's copy.</para>
    /// <para><b>A delete</b> clears both places; a refused removal marks the key, so
    /// it still reads as absent.</para>
    /// <para><b>Failures.</b> The browser never throws into the game: a call that
    /// throws counts as refused. The first refusal of a session is reported once.
    /// The fallback's own exceptions pass through.</para>
    /// </remarks>
    public sealed class LocalStorageTextStorage : ITextStorage
    {
        /// <summary>Put before a key for its marker in the fallback; keeps the game's prefix, because pages of one host share the storage.</summary>
        public const string MarkerPrefix = "LoopBlast.NewerInFallback.";

        private const string MarkerText = "1";

        private readonly IBrowserStorage browser;
        private readonly ITextStorage fallback;
        private readonly Action<string> warn;
        private bool hasWarned;
        private bool isFallbackChanged;

        /// <summary>
        /// A storage over <paramref name="browser"/> with <paramref name="fallback"/> behind it;
        /// <paramref name="warn"/> is told of the first call the browser refuses.
        /// </summary>
        public LocalStorageTextStorage(IBrowserStorage browser, ITextStorage fallback, Action<string> warn)
        {
            this.browser = browser ?? throw new ArgumentNullException(nameof(browser));
            this.fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
            this.warn = warn ?? throw new ArgumentNullException(nameof(warn));
        }

        /// <inheritdoc />
        public bool HasKey(string key) => (!IsMarked(key) && TryRead(key, out _)) || fallback.HasKey(key);

        /// <inheritdoc />
        public string GetString(string key) => !IsMarked(key) && TryRead(key, out var value) ? value : fallback.GetString(key);

        /// <inheritdoc />
        public void SetString(string key, string value)
        {
            var text = value ?? string.Empty;
            if (TryWrite(key, text))
            {
                DeleteFromFallback(key);
                DeleteFromFallback(MarkerPrefix + key);
                return;
            }

            // The fallback first: if it throws, the older copy in the browser is still there.
            SetInFallback(key, text);
            if (!TryRemove(key))
            {
                Mark(key);
            }
        }

        /// <inheritdoc />
        public void DeleteKey(string key)
        {
            DeleteFromFallback(key);
            if (TryRemove(key))
            {
                DeleteFromFallback(MarkerPrefix + key);
            }
            else
            {
                Mark(key);
            }
        }

        /// <summary>Flushes the fallback, only when something changed there; the browser stores each write at once.</summary>
        public void Flush()
        {
            if (!isFallbackChanged)
            {
                return;
            }

            fallback.Flush();
            isFallbackChanged = false;
        }

        private bool IsMarked(string key) => fallback.HasKey(MarkerPrefix + key);

        private void Mark(string key)
        {
            if (!IsMarked(key))
            {
                SetInFallback(MarkerPrefix + key, MarkerText);
            }
        }

        private void SetInFallback(string key, string value)
        {
            fallback.SetString(key, value);
            isFallbackChanged = true;
        }

        private void DeleteFromFallback(string key)
        {
            if (fallback.HasKey(key))
            {
                fallback.DeleteKey(key);
                isFallbackChanged = true;
            }
        }

        // False is not a refusal here: it is also the answer for a key the browser does not hold.
        private bool TryRead(string key, out string value)
        {
            try
            {
                return browser.TryRead(key, out value) && value != null;
            }
            catch (Exception exception)
            {
                value = null;
                WarnOnce(exception.Message);
                return false;
            }
        }

        private bool TryWrite(string key, string value)
        {
            try
            {
                if (browser.TryWrite(key, value))
                {
                    return true;
                }

                WarnOnce("a write was refused");
            }
            catch (Exception exception)
            {
                WarnOnce(exception.Message);
            }

            return false;
        }

        private bool TryRemove(string key)
        {
            try
            {
                if (browser.TryRemove(key))
                {
                    return true;
                }

                WarnOnce("a removal was refused");
            }
            catch (Exception exception)
            {
                WarnOnce(exception.Message);
            }

            return false;
        }

        private void WarnOnce(string reason)
        {
            if (hasWarned)
            {
                return;
            }

            hasWarned = true;
            warn($"The browser's storage does not work ({reason}); saves go to the fallback storage, which a new upload of the game may not find.");
        }
    }
}
