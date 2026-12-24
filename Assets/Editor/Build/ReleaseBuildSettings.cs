using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.WebGL;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>
    /// The player settings one WebGL build profile can hold, as values, so the release values can be compared with the
    /// project's without touching it (Module 50).
    /// </summary>
    public readonly struct ReleaseSettingsSnapshot
    {
        /// <summary>Creates a snapshot from explicit values.</summary>
        public ReleaseSettingsSnapshot(string companyName, string productName, WebGLCompressionFormat compression, bool isDecompressionFallback,
            WebGLExceptionSupport exceptionSupport, bool isDataCaching, bool isDiagnosticsShown, WebGLDebugSymbolMode debugSymbolMode,
            bool isThreadsSupport, bool isNameFilesAsHashes, bool isRunInBackground, ManagedStrippingLevel stripping)
        {
            Stripping = stripping;
            IsRunInBackground = isRunInBackground;
            CompanyName = companyName;
            ProductName = productName;
            Compression = compression;
            IsDecompressionFallback = isDecompressionFallback;
            ExceptionSupport = exceptionSupport;
            IsDataCaching = isDataCaching;
            IsDiagnosticsShown = isDiagnosticsShown;
            DebugSymbolMode = debugSymbolMode;
            IsThreadsSupport = isThreadsSupport;
            IsNameFilesAsHashes = isNameFilesAsHashes;
        }

        /// <summary>Player Settings > Company Name (the page loader's cache key, and the Editor's PlayerPrefs location).</summary>
        public string CompanyName { get; }

        /// <summary>Player Settings > Product Name (the browser tab title through the page template).</summary>
        public string ProductName { get; }

        /// <summary>Publishing Settings > Compression Format.</summary>
        public WebGLCompressionFormat Compression { get; }

        /// <summary>Publishing Settings > Decompression Fallback.</summary>
        public bool IsDecompressionFallback { get; }

        /// <summary>Publishing Settings > Enable Exceptions.</summary>
        public WebGLExceptionSupport ExceptionSupport { get; }

        /// <summary>Publishing Settings > Data Caching.</summary>
        public bool IsDataCaching { get; }

        /// <summary>Publishing Settings > Show Diagnostics Overlay.</summary>
        public bool IsDiagnosticsShown { get; }

        /// <summary>Publishing Settings > Debug Symbols.</summary>
        public WebGLDebugSymbolMode DebugSymbolMode { get; }

        /// <summary>Publishing Settings > Enable Native C/C++ Multithreading.</summary>
        public bool IsThreadsSupport { get; }

        /// <summary>Publishing Settings > Name Files As Hashes.</summary>
        public bool IsNameFilesAsHashes { get; }

        /// <summary>Player Settings > Resolution and Presentation > Run In Background.</summary>
        public bool IsRunInBackground { get; }

        /// <summary>Player Settings > Other Settings > Managed Stripping Level (Module 54).</summary>
        public ManagedStrippingLevel Stripping { get; }

        /// <summary>The project's values now.</summary>
        public static ReleaseSettingsSnapshot ReadProject() => new ReleaseSettingsSnapshot(PlayerSettings.companyName, PlayerSettings.productName,
            PlayerSettings.WebGL.compressionFormat, PlayerSettings.WebGL.decompressionFallback, PlayerSettings.WebGL.exceptionSupport,
            PlayerSettings.WebGL.dataCaching, PlayerSettings.WebGL.showDiagnostics, PlayerSettings.WebGL.debugSymbolMode,
            PlayerSettings.WebGL.threadsSupport, PlayerSettings.WebGL.nameFilesAsHashes, PlayerSettings.runInBackground,
            PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL));
    }

    /// <summary>
    /// The release WebGL build profile, defined in code (Module 50, D85): Unity 6000.3 has no public API to create or
    /// configure a Build Profile asset, so the values live here and Loop Blast > Build > WebGL Release applies them,
    /// comparing first, then builds with Development off. Development builds made from File > Build Profiles > Web
    /// share these project settings; only the Development flag and the code optimization differ.
    /// </summary>
    public static class ReleaseBuildSettings
    {
        /// <summary>Owner's choice (Module 50 answer 4).</summary>
        public const string CompanyName = "Inan Akmugan";

        /// <summary>Owner's choice (Module 50 answer 4); also the browser tab title.</summary>
        public const string ProductName = "Loop Blast";

        /// <summary>
        /// Gzip (D94): itch.io does not send Brotli files on as they are, the data file arrives uncompressed; the data file
        /// of a gzip build arrives compressed.
        /// </summary>
        public const WebGLCompressionFormat Compression = WebGLCompressionFormat.Gzip;

        /// <summary>Off (Module 50 answer 2, as Gate Rush shipped on itch.io): .gz files the browser decompresses on Content-Encoding: gzip.</summary>
        public const bool IsDecompressionFallback = false;

        /// <summary>Explicitly thrown only: the level-load failure path and the save store rely on catch blocks.</summary>
        public const WebGLExceptionSupport ExceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

        /// <summary>On: a repeat visit loads the build from the browser cache.</summary>
        public const bool IsDataCaching = true;

        /// <summary>Off: no diagnostics overlay in the public build.</summary>
        public const bool IsDiagnosticsShown = false;

        /// <summary>Off: no symbols file in the upload.</summary>
        public const WebGLDebugSymbolMode DebugSymbolMode = WebGLDebugSymbolMode.Off;

        /// <summary>Off: the WebGL rule (no threads).</summary>
        public const bool IsThreadsSupport = false;

        /// <summary>Off: plain file names (every itch.io upload is served from a new path anyway).</summary>
        public const bool IsNameFilesAsHashes = false;

        /// <summary>
        /// On (Module 50 device fixes): a blur no longer pauses the player, so the canvas is redrawn right after the itch.io
        /// fullscreen button resizes the page. A hidden page stays silent and pauses a level through LoopBlastPage.jslib.
        /// </summary>
        public const bool IsRunInBackground = true;

        /// <summary>
        /// Medium (Module 54, D93): leaves out engine, package and .NET code nothing reaches. What only works by name is kept
        /// by Assets/link.xml.
        /// </summary>
        public const ManagedStrippingLevel Stripping = ManagedStrippingLevel.Medium;

        /// <summary>Smallest wasm for the release build only; restored after the build so development builds stay fast to make.</summary>
        public const WasmCodeOptimization CodeOptimization = WasmCodeOptimization.DiskSizeLTO;

        /// <summary>
        /// Module 50 device fixes, Loop Blast > Build > WebGL Test: the shortest build time, no LTO. Set for the test build and
        /// restored after it.
        /// </summary>
        public const WasmCodeOptimization TestCodeOptimization = WasmCodeOptimization.BuildTimes;

        /// <summary>
        /// The test build's compression, set for the build and restored after it: a phone opens the test build by the
        /// computer's LAN address over plain http, not a secure context, where browsers do not accept Brotli; gzip works
        /// there. Its own constant, so the test build does not depend on the release choice.
        /// </summary>
        public const WebGLCompressionFormat TestCompression = WebGLCompressionFormat.Gzip;

        /// <summary>The test build folder, relative to the project root, beside the release one.</summary>
        public const string TestOutputFolder = "Builds/WebGL-Test";

        /// <summary>The test build report, beside its folder.</summary>
        public const string TestReportPath = "Builds/WebGL-Test-report.txt";

        /// <summary>Development off and no auto-run: the release build.</summary>
        public const BuildOptions Options = BuildOptions.None;

        /// <summary>The build folder, relative to the project root: outside Assets and ignored by git (/[Bb]uilds/).</summary>
        public const string OutputFolder = "Builds/WebGL-Release";

        /// <summary>The build report, beside the build folder so the folder can be zipped for itch.io as it is.</summary>
        public const string ReportPath = "Builds/WebGL-Release-report.txt";

        /// <summary>The scenes of the build, in order: the Menu (scene 0, hosts every level) and the Game scene.</summary>
        public static IReadOnlyList<string> Scenes() => new[] { "Assets/Scenes/Menu.unity", "Assets/Scenes/Game.unity" };

        /// <summary>The release values as a snapshot.</summary>
        public static ReleaseSettingsSnapshot Expected() => new ReleaseSettingsSnapshot(CompanyName, ProductName, Compression,
            IsDecompressionFallback, ExceptionSupport, IsDataCaching, IsDiagnosticsShown, DebugSymbolMode, IsThreadsSupport, IsNameFilesAsHashes,
            IsRunInBackground, Stripping);

        /// <summary>One line per setting where <paramref name="current"/> differs from the release value: "Name current -> release".</summary>
        public static IReadOnlyList<string> Differences(ReleaseSettingsSnapshot current)
        {
            var expected = Expected();
            var lines = new List<string>();
            Compare(lines, "Company Name", current.CompanyName, expected.CompanyName);
            Compare(lines, "Product Name", current.ProductName, expected.ProductName);
            Compare(lines, "Compression Format", current.Compression, expected.Compression);
            Compare(lines, "Decompression Fallback", current.IsDecompressionFallback, expected.IsDecompressionFallback);
            Compare(lines, "Enable Exceptions", current.ExceptionSupport, expected.ExceptionSupport);
            Compare(lines, "Data Caching", current.IsDataCaching, expected.IsDataCaching);
            Compare(lines, "Show Diagnostics Overlay", current.IsDiagnosticsShown, expected.IsDiagnosticsShown);
            Compare(lines, "Debug Symbols", current.DebugSymbolMode, expected.DebugSymbolMode);
            Compare(lines, "Multithreading", current.IsThreadsSupport, expected.IsThreadsSupport);
            Compare(lines, "Name Files As Hashes", current.IsNameFilesAsHashes, expected.IsNameFilesAsHashes);
            Compare(lines, "Run In Background", current.IsRunInBackground, expected.IsRunInBackground);
            Compare(lines, "Managed Stripping Level", current.Stripping, expected.Stripping);
            return lines;
        }

        /// <summary>
        /// Writes every release value the project does not hold yet and saves only when one changed; returns the
        /// <see cref="Differences"/> it applied (empty when the project already matched).
        /// </summary>
        public static IReadOnlyList<string> ApplyToProject()
        {
            var changes = Differences(ReleaseSettingsSnapshot.ReadProject());
            if (changes.Count == 0)
            {
                return changes;
            }

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.WebGL.compressionFormat = Compression;
            PlayerSettings.WebGL.decompressionFallback = IsDecompressionFallback;
            PlayerSettings.WebGL.exceptionSupport = ExceptionSupport;
            PlayerSettings.WebGL.dataCaching = IsDataCaching;
            PlayerSettings.WebGL.showDiagnostics = IsDiagnosticsShown;
            PlayerSettings.WebGL.debugSymbolMode = DebugSymbolMode;
            PlayerSettings.WebGL.threadsSupport = IsThreadsSupport;
            PlayerSettings.WebGL.nameFilesAsHashes = IsNameFilesAsHashes;
            PlayerSettings.runInBackground = IsRunInBackground;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, Stripping);
            AssetDatabase.SaveAssets();
            return changes;
        }

        /// <summary>The one-line settings summary the build report prints.</summary>
        public static string Summary(ReleaseSettingsSnapshot settings, WasmCodeOptimization codeOptimization, string template) =>
            $"Development off; {settings.Compression}, decompression fallback {OnOff(settings.IsDecompressionFallback)}; "
            + $"exceptions {settings.ExceptionSupport}; stripping {settings.Stripping}; code optimization {codeOptimization}; "
            + $"template {template}; data caching {OnOff(settings.IsDataCaching)}; run in background {OnOff(settings.IsRunInBackground)}; "
            + $"company \"{settings.CompanyName}\", product \"{settings.ProductName}\"";

        private static string OnOff(bool value) => value ? "on" : "off";

        private static void Compare<T>(List<string> lines, string name, T current, T expected)
        {
            if (!EqualityComparer<T>.Default.Equals(current, expected))
            {
                lines.Add($"{name} {current} -> {expected}");
            }
        }
    }
}
