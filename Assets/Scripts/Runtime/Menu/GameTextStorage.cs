using LoopBlast.Serialization;
#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine;
#endif

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The one place that picks where the game's progress and settings are stored (Module 53, D88): the browser's
    /// localStorage with PlayerPrefs behind it in a WebGL player, PlayerPrefs everywhere else. The app root and a Game
    /// scene started on its own both ask here. Editor commands, the capture tools and the Play Mode tests use
    /// <see cref="PlayerPrefsTextStorage"/> directly, which is what the game uses in the Editor too.
    /// </summary>
    public static class GameTextStorage
    {
        /// <summary>A new storage for this platform.</summary>
        public static ITextStorage Create()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new LocalStorageTextStorage(new WebLocalStorage(), new PlayerPrefsTextStorage(), Debug.LogWarning);
#else
            return new PlayerPrefsTextStorage();
#endif
        }
    }
}
