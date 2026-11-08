using System;
using System.Collections.Generic;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// Shooters that launch, park and vanish together (MECHANICS 5.2, D11). An
    /// unlinked Shooter is a group of one, so the lap-end rules have a single
    /// code path. Fixed at first launch; a relaunch from a Slot keeps it. A
    /// member at 0 Ammo, also one Super Shooter left at 0 (D40), stays in it
    /// until the whole group is spent.
    /// </summary>
    public sealed class ShooterGroup
    {
        /// <summary>Assigned at first launch, increasing from 0; also the index in <see cref="SimState.Groups"/>.</summary>
        public int GroupId { get; }

        /// <summary>Member Shooter ids in entry order (link members left to right by Queue column).</summary>
        public IReadOnlyList<int> MemberIds { get; }

        /// <summary>The Queue link this group came from, or null for a single Shooter.</summary>
        public int? LinkId { get; }

        /// <summary>Number of members; also the Trays it needs to launch and the Slots it needs to park.</summary>
        public int MemberCount => MemberIds.Count;

        // Takes ownership of memberIds (R6): the caller allocates a new array for
        // this group and never writes or reuses it, so no two groups share one.
        internal ShooterGroup(int groupId, int[] memberIds, int? linkId)
        {
            GroupId = groupId;
            MemberIds = Array.AsReadOnly(memberIds ?? throw new ArgumentNullException(nameof(memberIds)));
            LinkId = linkId;
        }
    }
}
