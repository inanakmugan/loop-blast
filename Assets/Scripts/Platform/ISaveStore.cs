namespace LoopBlast.Platform
{
    /// <summary>
    /// Persistence for the Meta snapshot (ARCHITECTURE 6). Implementations per
    /// target turn <see cref="MetaState"/> into storage (JSON in the
    /// browser's localStorage on WebGL, D88); Meta rules never touch storage themselves. Must not block or
    /// throw on a missing save.
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>Loads the last saved snapshot; false when nothing is saved.</summary>
        bool TryLoad(out MetaState state);

        /// <summary>Replaces the saved snapshot.</summary>
        void Save(MetaState state);

        /// <summary>Removes the saved snapshot (Loop Blast > Dev > Clear Saved Data).</summary>
        void Delete();
    }
}
