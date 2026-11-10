using LoopBlast.Serialization;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// <see cref="ITextStorage"/> on PlayerPrefs (Module 31): IndexedDB in a
    /// WebGL build, the registry in the Windows Editor. The one place the game
    /// touches PlayerPrefs (CONVENTIONS: persistence goes through the save
    /// stores). Flush is PlayerPrefs.Save, which WebGL needs for the data to
    /// reach IndexedDB.
    /// </summary>
    public sealed class PlayerPrefsTextStorage : ITextStorage
    {
        /// <inheritdoc />
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);

        /// <inheritdoc />
        public string GetString(string key) => PlayerPrefs.GetString(key, string.Empty);

        /// <inheritdoc />
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value ?? string.Empty);

        /// <inheritdoc />
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);

        /// <inheritdoc />
        public void Flush() => PlayerPrefs.Save();
    }
}
