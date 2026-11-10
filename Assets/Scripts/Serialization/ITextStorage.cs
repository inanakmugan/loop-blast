namespace LoopBlast.Serialization
{
    /// <summary>
    /// Key-value text storage under the save stores (Module 31). The game's
    /// implementation is PlayerPrefs (IndexedDB on WebGL, the registry in the
    /// Windows Editor); tests use a dictionary. No file writes in runtime code.
    /// </summary>
    public interface ITextStorage
    {
        /// <summary>Whether <paramref name="key"/> holds a value.</summary>
        bool HasKey(string key);

        /// <summary>The text under <paramref name="key"/>, or an empty string when none.</summary>
        string GetString(string key);

        /// <summary>Stores <paramref name="value"/> under <paramref name="key"/>; written out by <see cref="Flush"/>.</summary>
        void SetString(string key, string value);

        /// <summary>Removes <paramref name="key"/>; nothing when absent.</summary>
        void DeleteKey(string key);

        /// <summary>Writes every change to persistent storage now.</summary>
        void Flush();
    }
}
