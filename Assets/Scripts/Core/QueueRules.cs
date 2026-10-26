using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// The one linked group launch rule (D20, MECHANICS 5.2). The simulation,
    /// the stall detector, the solver policies and later the level editor all
    /// ask this function, so the rule can never drift between them.
    /// </summary>
    public static class QueueRules
    {
        /// <summary>
        /// True when, for every column that holds members, those members occupy
        /// exactly the consecutive rows starting at that column's front row: each
        /// member is in the front row or directly behind another member of the
        /// group in its column. A single unlinked cell passes when it is at its
        /// column's front. Covers horizontal groups in the front row and vertical
        /// pairs; blocks diagonal and far links until the columns line up. False
        /// for an empty list. Throws for a member column outside
        /// <paramref name="frontRowByColumn"/>. Allocation-free.
        /// </summary>
        public static bool IsGroupLaunchable(IReadOnlyList<QueueCell> members, IReadOnlyList<int> frontRowByColumn)
        {
            if (members == null)
            {
                throw new ArgumentNullException(nameof(members));
            }

            if (frontRowByColumn == null)
            {
                throw new ArgumentNullException(nameof(frontRowByColumn));
            }

            if (members.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (member.Column >= frontRowByColumn.Count)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(members), member.Column,
                        $"Member (column {member.Column}, row {member.Row}) is outside the {frontRowByColumn.Count} queue columns.");
                }

                // Rows within a column are unique, so the members of a column fill
                // front..front+k-1 exactly when each member has as many same-column
                // members ahead of it as rows between it and the front.
                var offset = member.Row - frontRowByColumn[member.Column];
                if (offset < 0)
                {
                    return false;
                }

                var ahead = 0;
                for (var j = 0; j < members.Count; j++)
                {
                    if (members[j].Column == member.Column && members[j].Row < member.Row)
                    {
                        ahead++;
                    }
                }

                if (ahead != offset)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
