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

        /// <summary>Creates a Shooter.</summary>
        public DraftShooter(int colorIndex, int ammo, bool hidden = false, int? linkId = null)
        {
            ColorIndex = colorIndex;
            Ammo = ammo;
            Hidden = hidden;
            LinkId = linkId;
        }

        /// <summary>A copy with another Color.</summary>
        public DraftShooter WithColor(int colorIndex) => new DraftShooter(colorIndex, Ammo, Hidden, LinkId);

        /// <summary>A copy with another Ammo.</summary>
        public DraftShooter WithAmmo(int ammo) => new DraftShooter(ColorIndex, ammo, Hidden, LinkId);

        /// <summary>A copy with another hidden flag.</summary>
        public DraftShooter WithHidden(bool hidden) => new DraftShooter(ColorIndex, Ammo, hidden, LinkId);

        /// <summary>A copy with another link id (null unlinks).</summary>
        public DraftShooter WithLinkId(int? linkId) => new DraftShooter(ColorIndex, Ammo, Hidden, linkId);

        /// <summary>True when every field is equal.</summary>
        public bool ContentEquals(DraftShooter other) =>
            other != null && ColorIndex == other.ColorIndex && Ammo == other.Ammo && Hidden == other.Hidden && LinkId == other.LinkId;
    }
}
