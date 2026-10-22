namespace LoopBlast.Meta
{
    /// <summary>
    /// Temporary marker that lets the smoke tests prove LoopBlast.Meta compiles
    /// and is reachable from LoopBlast.Tests. Delete once the assembly has real types.
    /// </summary>
    public static class MetaAssemblyInfo
    {
        /// <summary>The assembly's name, compared against the loaded assembly in tests.</summary>
        public const string Name = "LoopBlast.Meta";
    }
}
