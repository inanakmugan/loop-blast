namespace LoopBlast.Platform
{
    /// <summary>
    /// Temporary marker that lets the smoke tests prove LoopBlast.Platform compiles
    /// and is reachable from LoopBlast.Tests. Delete once the assembly has real types.
    /// </summary>
    public static class PlatformAssemblyInfo
    {
        /// <summary>The assembly's name, compared against the loaded assembly in tests.</summary>
        public const string Name = "LoopBlast.Platform";
    }
}
