namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One Queue Shooter of a <see cref="LevelDraft"/>. Immutable and unchecked:
    /// a draft may hold values the Core model rejects, which
    /// <see cref="LevelDraft.TryBuild"/> reports instead of throwing.
    /// </summary>
    public sealed class DraftShooter
    {
        /// <summary>Palette index of the Shooter's Color.</summary>
        public int ColorIndex { get; }

        /// <summary>Starting Ammo.</summary>
        public int Ammo { get; }

        /// <summary>True for a Surprise Shooter.</summary>
        public bool Hidden { get; }

        /// <summary>Link group id, or null when unlinked.</summary>
        public int? LinkId { get; }

        /// <summary>True when a Lock covers the Shooter (MECHANICS 5.3).</summary>
        public bool IsLocked { get; }

        /// <summary>Creates a Shooter.</summary>
        public DraftShooter(int colorIndex, int ammo, bool hidden = false, int? linkId = null, bool isLocked = false)
        {
            ColorIndex = colorIndex;
            Ammo = ammo;
            Hidden = hidden;
            LinkId = linkId;
            IsLocked = isLocked;
        }

        /// <summary>A copy with another Color.</summary>
        public DraftShooter WithColor(int colorIndex) => new DraftShooter(colorIndex, Ammo, Hidden, LinkId, IsLocked);

        /// <summary>A copy with another Ammo.</summary>
        public DraftShooter WithAmmo(int ammo) => new DraftShooter(ColorIndex, ammo, Hidden, LinkId, IsLocked);

        /// <summary>A copy with another hidden flag.</summary>
        public DraftShooter WithHidden(bool hidden) => new DraftShooter(ColorIndex, Ammo, hidden, LinkId, IsLocked);

        /// <summary>A copy with another link id (null unlinks).</summary>
        public DraftShooter WithLinkId(int? linkId) => new DraftShooter(ColorIndex, Ammo, Hidden, linkId, IsLocked);

        /// <summary>A copy with another lock flag.</summary>
        public DraftShooter WithLocked(bool isLocked) => new DraftShooter(ColorIndex, Ammo, Hidden, LinkId, isLocked);

        /// <summary>True when every field is equal.</summary>
        public bool ContentEquals(DraftShooter other) =>
            other != null && ColorIndex == other.ColorIndex && Ammo == other.Ammo && Hidden == other.Hidden && LinkId == other.LinkId &&
            IsLocked == other.IsLocked;
    }
}
