using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// One Queue cell of a <see cref="LevelDraft"/>: a Shooter, a Shooter
    /// Tube (D41, D45) whose members are in <see cref="TubeMembers"/>, or a
    /// Hammer (D56, <see cref="IsHammer"/>). Immutable
    /// and unchecked: a draft may hold values the Core model rejects, which
    /// <see cref="LevelDraft.TryBuild"/> reports instead of throwing.
    /// </summary>
    public sealed class DraftShooter
    {
        private static readonly IReadOnlyList<DraftTubeMember> NoTube = Array.AsReadOnly(new DraftTubeMember[0]);

        /// <summary>Palette index of the Shooter's Color; for a Tube, the shown (first) member's.</summary>
        public int ColorIndex { get; }

        /// <summary>Starting Ammo; for a Tube, the shown (first) member's.</summary>
        public int Ammo { get; }

        /// <summary>True for a Surprise Shooter.</summary>
        public bool Hidden { get; }

        /// <summary>Link group id, or null when unlinked.</summary>
        public int? LinkId { get; }

        /// <summary>True when a Lock covers the Shooter (MECHANICS 5.3).</summary>
        public bool IsLocked { get; }

        /// <summary>
        /// A Tube's Shooters in the order they come out, the shown one first;
        /// empty for an ordinary cell. The editor keeps at least 2 (one left
        /// turns the cell back), except right after Make Tube.
        /// </summary>
        public IReadOnlyList<DraftTubeMember> TubeMembers { get; }

        /// <summary>True when the cell is a Tube.</summary>
        public bool IsTube => TubeMembers.Count > 0;

        /// <summary>
        /// True when the cell holds a Hammer (D56) instead of a Shooter. A Hammer
        /// has no Color (<see cref="ColorIndex"/> is <see cref="HammerColorIndex"/>)
        /// and no Ammo; the editor never makes one Hidden, Locked, linked or a
        /// Tube, but a loaded file may, and the validator reports it.
        /// </summary>
        public bool IsHammer { get; }

        /// <summary>The <see cref="ColorIndex"/> of a Hammer: never a palette index.</summary>
        public const int HammerColorIndex = -1;

        /// <summary>A plain Hammer: no Color, no Ammo, no flags.</summary>
        public static DraftShooter Hammer() => new DraftShooter(HammerColorIndex, 0, isHammer: true);

        /// <summary>
        /// Creates a Shooter, or a Hammer when <paramref name="isHammer"/> (Color
        /// and Ammo are then ignored and stored as <see cref="HammerColorIndex"/>
        /// and 0, unless it is a Tube). With a non-empty <paramref name="tubeMembers"/>
        /// it is a Tube (the list is copied) and Color and Ammo come from its first member.
        /// </summary>
        public DraftShooter(
            int colorIndex,
            int ammo,
            bool hidden = false,
            int? linkId = null,
            bool isLocked = false,
            IReadOnlyList<DraftTubeMember> tubeMembers = null,
            bool isHammer = false)
        {
            IsHammer = isHammer;
            if (isHammer)
            {
                colorIndex = HammerColorIndex;
                ammo = 0;
            }

            if (tubeMembers != null && tubeMembers.Count > 0)
            {
                var copy = new DraftTubeMember[tubeMembers.Count];
                for (var i = 0; i < copy.Length; i++)
                {
                    copy[i] = tubeMembers[i] ?? throw new ArgumentException($"Tube member {i} is null.", nameof(tubeMembers));
                }

                TubeMembers = Array.AsReadOnly(copy);
                colorIndex = copy[0].ColorIndex;
                ammo = copy[0].Ammo;
            }
            else
            {
                TubeMembers = NoTube;
            }

            ColorIndex = colorIndex;
            Ammo = ammo;
            Hidden = hidden;
            LinkId = linkId;
            IsLocked = isLocked;
        }

        /// <summary>A copy with another Color; on a Tube, the shown member's.</summary>
        public DraftShooter WithColor(int colorIndex) => IsTube
            ? WithTube(Replace(0, TubeMembers[0].WithColor(colorIndex)))
            : new DraftShooter(colorIndex, Ammo, Hidden, LinkId, IsLocked, null, IsHammer);

        /// <summary>A copy with another Ammo; on a Tube, the shown member's.</summary>
        public DraftShooter WithAmmo(int ammo) => IsTube
            ? WithTube(Replace(0, TubeMembers[0].WithAmmo(ammo)))
            : new DraftShooter(ColorIndex, ammo, Hidden, LinkId, IsLocked, null, IsHammer);

        /// <summary>A copy with another hidden flag.</summary>
        public DraftShooter WithHidden(bool hidden) => new DraftShooter(ColorIndex, Ammo, hidden, LinkId, IsLocked, TubeMembers, IsHammer);

        /// <summary>A copy with another link id (null unlinks).</summary>
        public DraftShooter WithLinkId(int? linkId) => new DraftShooter(ColorIndex, Ammo, Hidden, linkId, IsLocked, TubeMembers, IsHammer);

        /// <summary>A copy with another lock flag.</summary>
        public DraftShooter WithLocked(bool isLocked) => new DraftShooter(ColorIndex, Ammo, Hidden, LinkId, isLocked, TubeMembers, IsHammer);

        /// <summary>
        /// A copy with other Tube members; an empty list makes an ordinary cell
        /// with the current Color and Ammo.
        /// </summary>
        public DraftShooter WithTube(IReadOnlyList<DraftTubeMember> tubeMembers) =>
            new DraftShooter(ColorIndex, Ammo, Hidden, LinkId, IsLocked, tubeMembers, IsHammer);

        /// <summary>True when every field is equal, Tube members included.</summary>
        public bool ContentEquals(DraftShooter other)
        {
            if (other == null || ColorIndex != other.ColorIndex || Ammo != other.Ammo || Hidden != other.Hidden || LinkId != other.LinkId ||
                IsLocked != other.IsLocked || IsHammer != other.IsHammer || TubeMembers.Count != other.TubeMembers.Count)
            {
                return false;
            }

            for (var i = 0; i < TubeMembers.Count; i++)
            {
                if (!TubeMembers[i].ContentEquals(other.TubeMembers[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private DraftTubeMember[] Replace(int index, DraftTubeMember member)
        {
            var members = new DraftTubeMember[TubeMembers.Count];
            for (var i = 0; i < members.Length; i++)
            {
                members[i] = i == index ? member : TubeMembers[i];
            }

            return members;
        }
    }
}
