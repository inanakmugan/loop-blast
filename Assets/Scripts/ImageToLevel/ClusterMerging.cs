using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.ImageToLevel
{
    /// <summary>Why a cluster was merged into another before mapping.</summary>
    public enum MergeReason
    {
        /// <summary>Both clusters are nearest the same allowed master entry: two shades of one game colour.</summary>
        SameEntry,

        /// <summary>The cluster's nearest allowed master entry is farther than the maximum mapping distance.</summary>
        TooFar
    }

    /// <summary>One merge decision. Immutable.</summary>
    public sealed class MergeDecision
    {
        /// <summary>Why.</summary>
        public MergeReason Reason { get; }

        /// <summary>Centre of the cluster that was merged away.</summary>
        public OkLabColor From { get; }

        /// <summary>Its sampled pixels.</summary>
        public int FromSize { get; }

        /// <summary>The allowed master entry nearest <see cref="From"/>.</summary>
        public string FromEntry { get; }

        /// <summary>OKLab distance from <see cref="From"/> to <see cref="FromEntry"/>.</summary>
        public double FromDistance { get; }

        /// <summary>The allowed master entry nearest the cluster it joined.</summary>
        public string IntoEntry { get; }

        internal MergeDecision(MergeReason reason, OkLabColor from, int fromSize, string fromEntry, double fromDistance, string intoEntry)
        {
            Reason = reason;
            From = from;
            FromSize = fromSize;
            FromEntry = fromEntry;
            FromDistance = fromDistance;
            IntoEntry = intoEntry;
        }

        /// <summary>"a second blue shade (0.160 from blue, 1200 px) joined blue" or "a colour 0.217 from its nearest entry brown (900 px) joined green".</summary>
        public string Line() => Reason == MergeReason.SameEntry
            ? string.Format(CultureInfo.InvariantCulture, "a second {0} shade ({1:0.000} from {0}, {2} px) joined {0}", FromEntry, FromDistance, FromSize)
            : string.Format(CultureInfo.InvariantCulture, "a colour {1:0.000} from its nearest entry {0} ({2} px) joined {3}", FromEntry, FromDistance, FromSize, IntoEntry);
    }

    /// <summary>Outcome of <see cref="ClusterMerging.Apply"/>. Immutable.</summary>
    public sealed class ClusterMergeResult
    {
        /// <summary>The clusters after merging.</summary>
        public ClusterResult Clusters { get; }

        /// <summary>Every merge, in the order made.</summary>
        public IReadOnlyList<MergeDecision> Decisions { get; }

        internal ClusterMergeResult(ClusterResult clusters, List<MergeDecision> decisions)
        {
            Clusters = clusters;
            Decisions = decisions.AsReadOnly();
        }
    }

    /// <summary>
    /// Step 3b, between clustering and the cell vote, with the master palette
    /// on. k-means often splits one colour of the picture into two shades; the
    /// distinct-entry mapping would then push one shade to a far-off entry (a
    /// blue hull turning purple). So, among the clusters that are not dark:
    /// clusters whose nearest allowed master entry is the same are merged into
    /// one colour; then a cluster whose nearest allowed entry is still farther
    /// than the maximum mapping distance is merged into its nearest cluster.
    /// Both repeat until nothing changes. After this every remaining cluster is
    /// nearest a different entry, so the least-total-distance mapping gives each
    /// its nearest entry. Dark clusters are left to the dark rules.
    /// Deterministic: clusters are visited in order, ties take the lower index.
    /// </summary>
    public static class ClusterMerging
    {
        /// <summary>Merges the clusters of <paramref name="clusters"/> against the allowed entries of <paramref name="master"/>.</summary>
        public static ClusterMergeResult Apply(ClusterResult clusters, IReadOnlyList<NamedColor> master, ImageToLevelSettings settings)
        {
            if (clusters == null || master == null || settings == null)
            {
                throw new ArgumentNullException(clusters == null ? nameof(clusters) : master == null ? nameof(master) : nameof(settings));
            }

            var excluded = MasterMapping.ExcludedNames(master, settings);
            var allowed = new List<NamedColor>();
            foreach (var color in master)
            {
                if (!excluded.Contains(color.Name))
                {
                    allowed.Add(color);
                }
            }

            var decisions = new List<MergeDecision>();
            if (allowed.Count == 0)
            {
                return new ClusterMergeResult(clusters, decisions);
            }

            var darkLimit = (int)DeterministicMath.RoundToLong(settings.DarkLightnessMax * OkLabColor.Scale);
            var tooFar = OkLabColor.ThresholdSquared(settings.MaxMappingDistance);
            var current = clusters;
            var changed = true;
            while (changed)
            {
                changed = false;
                var k = current.Count;
                var entry = new int[k];
                for (var c = 0; c < k; c++)
                {
                    entry[c] = current.Centroids[c].L < darkLimit ? -1 : NearestEntry(current.Centroids[c], allowed);
                }

                // Same nearest entry: every later cluster joins the first (largest) one with that entry.
                var group = new int[k];
                for (var c = 0; c < k; c++)
                {
                    group[c] = c;
                    for (var earlier = 0; earlier < c && entry[c] >= 0; earlier++)
                    {
                        if (entry[earlier] == entry[c])
                        {
                            group[c] = earlier;
                            decisions.Add(Decision(MergeReason.SameEntry, current, c, allowed[entry[c]], allowed[entry[c]].Name));
                            changed = true;
                            break;
                        }
                    }
                }

                if (changed)
                {
                    current = current.Merge(group);
                    continue;
                }

                // Too far from its entry: the first such cluster joins its nearest cluster that is not dark.
                for (var c = 0; c < k && !changed; c++)
                {
                    if (entry[c] < 0 || current.Centroids[c].DistanceSquared(allowed[entry[c]].Lab) <= tooFar)
                    {
                        continue;
                    }

                    var target = -1;
                    var targetDistance = long.MaxValue;
                    for (var other = 0; other < k; other++)
                    {
                        if (other == c || entry[other] < 0)
                        {
                            continue;
                        }

                        var d = current.Centroids[c].DistanceSquared(current.Centroids[other]);
                        if (d < targetDistance)
                        {
                            target = other;
                            targetDistance = d;
                        }
                    }

                    if (target < 0)
                    {
                        continue;
                    }

                    group[c] = target;
                    decisions.Add(Decision(MergeReason.TooFar, current, c, allowed[entry[c]], allowed[entry[target]].Name));
                    current = current.Merge(group);
                    changed = true;
                }
            }

            return new ClusterMergeResult(current, decisions);
        }

        /// <summary>Index in <paramref name="allowed"/> of the entry nearest <paramref name="color"/> (the lower index on a tie).</summary>
        public static int NearestEntry(OkLabColor color, IReadOnlyList<NamedColor> allowed)
        {
            var best = -1;
            var bestDistance = long.MaxValue;
            for (var e = 0; e < allowed.Count; e++)
            {
                var d = color.DistanceSquared(allowed[e].Lab);
                if (d < bestDistance)
                {
                    best = e;
                    bestDistance = d;
                }
            }

            return best;
        }

        private static MergeDecision Decision(MergeReason reason, ClusterResult clusters, int from, NamedColor fromEntry, string intoEntry) =>
            new MergeDecision(reason, clusters.Centroids[from], clusters.Sizes[from], fromEntry.Name, clusters.Centroids[from].Distance(fromEntry.Lab), intoEntry);
    }
}
