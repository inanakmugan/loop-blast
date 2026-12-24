namespace LoopBlast.Serialization
{
    /// <summary>
    /// The browser's own key-value storage as <see cref="LocalStorageTextStorage"/>
    /// needs it (Module 53, D88). Every call tells whether it worked, because a
    /// browser may have no storage, block it or be full. The caller also takes a
    /// call that throws as refused, so an implementation need not catch.
    /// </summary>
    public interface IBrowserStorage
    {
        /// <summary>The text under <paramref name="key"/>; false with null when there is none or it cannot be read.</summary>
        bool TryRead(string key, out string value);

        /// <summary>Stores <paramref name="value"/> under <paramref name="key"/>; false when the browser refuses.</summary>
        bool TryWrite(string key, string value);

        /// <summary>Removes <paramref name="key"/>; true when it is gone or was never there, false when the browser refuses.</summary>
        bool TryRemove(string key);
    }
}
