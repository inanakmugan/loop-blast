namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One Shooter inside a Tube of a <see cref="LevelDraft"/> (D41, D45).
    /// Immutable and unchecked like <see cref="DraftShooter"/>. Tube Shooters
    /// are never hidden, Locked or linked, so only Color and Ammo exist.
    /// </summary>
    public sealed class DraftTubeMember
    {
        /// <summary>Palette index of the Shooter's Color.</summary>
        public int ColorIndex { get; }

        /// <summary>Starting Ammo.</summary>
        public int Ammo { get; }

        /// <summary>Creates a member.</summary>
        public DraftTubeMember(int colorIndex, int ammo)
        {
            ColorIndex = colorIndex;
            Ammo = ammo;
        }

        /// <summary>A copy with another Color.</summary>
        public DraftTubeMember WithColor(int colorIndex) => new DraftTubeMember(colorIndex, Ammo);

        /// <summary>A copy with another Ammo.</summary>
        public DraftTubeMember WithAmmo(int ammo) => new DraftTubeMember(ColorIndex, ammo);

        /// <summary>True when every field is equal.</summary>
        public bool ContentEquals(DraftTubeMember other) => other != null && ColorIndex == other.ColorIndex && Ammo == other.Ammo;
    }
}
