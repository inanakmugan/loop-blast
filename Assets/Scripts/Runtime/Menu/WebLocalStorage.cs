using LoopBlast.Serialization;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The browser's localStorage for a WebGL player (Module 53, D88, LoopBlastStorage.jslib). The plugin answers null for
    /// a key that is not there and for a read the browser blocks, so <see cref="TryRead"/> is false for both. Outside a
    /// WebGL player there is no browser and every call is refused. Stateless; <see cref="GameTextStorage"/> makes the only one.
    /// </summary>
    public sealed class WebLocalStorage : IBrowserStorage
    {
        /// <inheritdoc />
        public bool TryRead(string key, out string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            value = LoopBlast_StorageRead(key);
#else
            value = null;
#endif
            return value != null;
        }

        /// <inheritdoc />
        public bool TryWrite(string key, string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return LoopBlast_StorageWrite(key, value) != 0;
#else
            return false;
#endif
        }

        /// <inheritdoc />
        public bool TryRemove(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return LoopBlast_StorageRemove(key) != 0;
#else
            return false;
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern string LoopBlast_StorageRead(string key);

        [DllImport("__Internal")]
        private static extern int LoopBlast_StorageWrite(string key, string value);

        [DllImport("__Internal")]
        private static extern int LoopBlast_StorageRemove(string key);
#endif
    }
}
