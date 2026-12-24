using System;
using UnityEditor;
using UnityEditor.WebGL;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>
    /// The project values one WebGL build borrows: code optimization and compression. Creating it sets the build's values;
    /// disposing it puts the project's back and saves them. The save matters: the build itself writes the project settings
    /// to disk while the borrowed values are set, so a restore in memory alone leaves a borrowed compression in
    /// ProjectSettings.asset. Use it in a using block, so a build that succeeds, fails, is cancelled or throws restores alike.
    /// </summary>
    public sealed class BuildOnlySettings : IDisposable
    {
        private readonly WasmCodeOptimization previousOptimization;
        private readonly WebGLCompressionFormat previousCompression;
        private bool isRestored;

        /// <summary>Remembers the project's values, then sets <paramref name="codeOptimization"/> and <paramref name="compression"/>.</summary>
        public BuildOnlySettings(WasmCodeOptimization codeOptimization, WebGLCompressionFormat compression)
        {
            previousOptimization = UserBuildSettings.codeOptimization;
            previousCompression = PlayerSettings.WebGL.compressionFormat;
            try
            {
                UserBuildSettings.codeOptimization = codeOptimization;
                PlayerSettings.WebGL.compressionFormat = compression;
            }
            catch
            {
                // The caller's using block never gets an object to dispose.
                Dispose();
                throw;
            }
        }

        /// <summary>Puts both values back and saves the project; a second call does nothing.</summary>
        public void Dispose()
        {
            if (isRestored)
            {
                return;
            }

            isRestored = true;
            try
            {
                UserBuildSettings.codeOptimization = previousOptimization;
            }
            finally
            {
                try
                {
                    PlayerSettings.WebGL.compressionFormat = previousCompression;
                }
                finally
                {
                    AssetDatabase.SaveAssets();
                }
            }
        }
    }
}
