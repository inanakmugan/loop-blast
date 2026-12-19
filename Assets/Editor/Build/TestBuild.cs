using UnityEditor;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>
    /// Loop Blast > Build > WebGL Test (Module 50 device fixes): the release build without LTO (the shortest build time
    /// code optimization) and with gzip, into Builds/WebGL-Test with Builds/WebGL-Test-report.txt, whose first line says
    /// it is for device testing only. Both values are set for the build and restored after, so the project keeps the
    /// release ones. Serve it on the local network with Tools/Serve/serve-webgl.ts --test --lan. Never uploaded.
    /// </summary>
    public static class TestBuild
    {
        /// <summary>The menu path.</summary>
        public const string MenuPath = "Loop Blast/Build/WebGL Test";

        [MenuItem(MenuPath)]
        private static void Run() => ReleaseBuild.Build(WebGLBuildKind.Test);
    }
}
