namespace LoopBlast.Serialization
{
    /// <summary>
    /// CI-only stand-in for Assets/Scripts/Serialization/LevelJson.cs, which
    /// uses JsonUtility and cannot build without Unity. LevelMapper needs only
    /// the format version from it. FormatVersionShimTests fails if this value
    /// drifts from the real one.
    /// </summary>
    public static class LevelJson
    {
        /// <summary>Must equal the constant of the same name in the real LevelJson.</summary>
        public const int FormatVersion = 1;
    }
}
