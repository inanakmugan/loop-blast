namespace LoopBlast.Platform
{
    /// <summary>
    /// A save store that keeps the snapshot in memory only and forgets it with
    /// the object. The Game scene uses it when it is started directly in the
    /// Editor (Play Level..., the Play Mode smoke test) without the Menu scene's
    /// app root (Module 31), so such a run never reads or writes the player's
    /// saved progress.
    /// </summary>
    public sealed class VolatileSaveStore : ISaveStore
    {
        private MetaState saved;

        /// <inheritdoc />
        public bool TryLoad(out MetaState state)
        {
            state = saved;
            return saved != null;
        }

        /// <inheritdoc />
        public void Save(MetaState state) => saved = state;

        /// <inheritdoc />
        public void Delete() => saved = null;
    }
}
