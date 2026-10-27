using System.Collections.Generic;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// Shooters that launch, park and vanish together (MECHANICS 5.2, D11). An
    /// unlinked Shooter is a group of one, so the lap-end rules have a single
    /// code path. Fixed at first launch; a relaunch from a Slot keeps it. Only
    /// Super Shooter changes it, by removing members of its Color (D16).
    /// </summary>
    public sealed class ShooterGroup
    {
        private readonly List<int> memberIds;

        /// <summary>Assigned at first launch, increasing from 0; also the index in <see cref="SimState.Groups"/>.</summary>
        public int GroupId { get; }

        /// <summary>Member Shooter ids in entry order (link members left to right by Queue column).</summary>
        public IReadOnlyList<int> MemberIds { get; }

        /// <summary>The Queue link this group came from, or null for a single Shooter (also once Super Shooter leaves one member).</summary>
        public int? LinkId { get; private set; }

        /// <summary>Number of members; also the Trays it needs to launch and the Slots it needs to park.</summary>
        public int MemberCount => memberIds.Count;

        internal ShooterGroup(int groupId, int[] memberIds, int? linkId)
        {
            GroupId = groupId;
            this.memberIds = new List<int>(memberIds);
            MemberIds = this.memberIds.AsReadOnly();
            LinkId = linkId;
        }

        // Drops a member removed by Super Shooter; a group of one is no longer linked.
        internal void RemoveMember(int shooterId)
        {
            memberIds.Remove(shooterId);
            if (memberIds.Count <= 1)
            {
                LinkId = null;
            }
        }
    }
}
