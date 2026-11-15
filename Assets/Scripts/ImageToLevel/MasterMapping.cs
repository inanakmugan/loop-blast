using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.ImageToLevel
{
    /// <summary>How a colour got its palette entry.</summary>
    public enum MappingRule
    {
        /// <summary>The master palette is off: the colour keeps its own sRGB.</summary>
        Own,

        /// <summary>Part of the least-total-distance assignment of the colours that are not dark.</summary>
        Nearest,

        /// <summary>A dark colour: the nearest allowed dark master entry.</summary>
        DarkEntry,

        /// <summary>A dark colour with no allowed dark entry: the first entry of the preferred dark list that is free and far enough from the colours already mapped.</summary>
        PreferredDark,

        /// <summary>A dark colour with no allowed dark entry and no preferred entry free: the darkest allowed entry far enough from the colours already mapped.</summary>
        DarkestAllowed
    }

    /// <summary>Outcome of step 5: one palette colour per Board colour, or why the master palette cannot give them. Immutable.</summary>
    public sealed class MappingResult
    {
        /// <summary>The palette colour of each Board colour; empty on failure.</summary>
        public IReadOnlyList<NamedColor> Colors { get; }

        /// <summary>OKLab distance from each colour's centre to its palette colour; 0 with the master palette off.</summary>
        public IReadOnlyList<double> Distances { get; }

        /// <summary>How each colour was mapped.</summary>
        public IReadOnlyList<MappingRule> Rules { get; }

        /// <summary>Sum of <see cref="Distances"/>.</summary>
        public double TotalDistance { get; }

        /// <summary>True when the colours were mapped to the master palette.</summary>
        public bool UsedMaster { get; }

        /// <summary>Master entries available after the exclusions.</summary>
        public int AvailableEntries { get; }

        /// <summary>Master entries left out for being too close to the board panel colour, in master order.</summary>
        public IReadOnlyList<string> Excluded { get; }

        /// <summary>Why mapping failed (too few distinct entries); null on success.</summary>
        public string Error { get; }

        /// <summary>True when every colour has a palette colour.</summary>
        public bool Succeeded => Error == null;

        internal MappingResult(List<NamedColor> colors, List<double> distances, List<MappingRule> rules, bool usedMaster, int available, List<string> excluded, string error)
        {
            Colors = colors.AsReadOnly();
            Distances = distances.AsReadOnly();
            Rules = rules.AsReadOnly();
            var total = 0.0;
            foreach (var d in distances)
            {
                total += d;
            }

            TotalDistance = total;
            UsedMaster = usedMaster;
            AvailableEntries = available;
            Excluded = excluded.AsReadOnly();
            Error = error;
        }
    }

    /// <summary>
    /// Step 5. A master entry closer to the board panel colour than the
    /// configured OKLab distance is excluded (it would not show on the Board);
    /// white and light entries are allowed. The colours that are not dark take
    /// distinct entries so that the total OKLab distance is the least possible
    /// (exact, by dynamic programming over the set of entries used; on equal
    /// totals the smallest entry indices in colour order win). Each dark colour
    /// then takes the nearest unused allowed entry that is itself dark; when no
    /// such entry is allowed, the first free entry of the configured preferred
    /// list (brown by default), then the darkest unused allowed entry; either
    /// must be at least the minimum colour distance from every colour mapped so
    /// far (which includes the fills around it). With the master palette off each colour
    /// keeps its own sRGB, named color1, color2... with symbols A, B...
    /// </summary>
    public static class MasterMapping
    {
        /// <summary>Most usable master entries the exact search accepts (a 31-bit set).</summary>
        public const int MaxMasterEntries = 31;

        /// <summary>Name prefix of colours when the master palette is off.</summary>
        public const string OwnColorPrefix = "color";

        /// <summary>Symbol of the first own colour; the rest follow alphabetically.</summary>
        public const char FirstOwnSymbol = 'A';

        /// <summary>The master entries excluded under <paramref name="settings"/>, in master order.</summary>
        public static List<string> ExcludedNames(IReadOnlyList<NamedColor> master, ImageToLevelSettings settings)
        {
            if (master == null || settings == null)
            {
                throw new ArgumentNullException(master == null ? nameof(master) : nameof(settings));
            }

            var panel = ColorSpace.ToOkLab(settings.PreviewBackgroundHex);
            var limit = OkLabColor.ThresholdSquared(settings.PanelExclusionDistance);
            var names = new List<string>();
            foreach (var color in master)
            {
                if (color.Lab.DistanceSquared(panel) < limit)
                {
                    names.Add(color.Name);
                }
            }

            return names;
        }

        /// <summary>Maps the colours of <paramref name="labels"/>.</summary>
        public static MappingResult Map(LabelResult labels, bool useMaster, IReadOnlyList<NamedColor> master, ImageToLevelSettings settings)
        {
            if (labels == null || settings == null)
            {
                throw new ArgumentNullException(labels == null ? nameof(labels) : nameof(settings));
            }

            var k = labels.Count;
            var colors = new NamedColor[k];
            var distances = new double[k];
            var rules = new MappingRule[k];
            if (!useMaster)
            {
                for (var c = 0; c < k; c++)
                {
                    colors[c] = new NamedColor(OwnColorPrefix + (c + 1).ToString(CultureInfo.InvariantCulture), (char)(FirstOwnSymbol + c), labels.OwnHex[c]);
                    rules[c] = MappingRule.Own;
                }

                return new MappingResult(new List<NamedColor>(colors), new List<double>(distances), new List<MappingRule>(rules), false, 0, new List<string>(), null);
            }

            if (master == null)
            {
                throw new ArgumentNullException(nameof(master));
            }

            var excluded = ExcludedNames(master, settings);
            var usable = new List<NamedColor>();
            foreach (var color in master)
            {
                if (!excluded.Contains(color.Name))
                {
                    usable.Add(color);
                }
            }

            if (usable.Count > MaxMasterEntries)
            {
                return Failure(usable.Count, excluded, string.Format(
                    CultureInfo.InvariantCulture, "The master palette has {0} usable entries; at most {1} are supported.", usable.Count, MaxMasterEntries));
            }

            if (k > usable.Count)
            {
                return Failure(usable.Count, excluded, string.Format(
                    CultureInfo.InvariantCulture, "{0} colours need {0} distinct master entries; only {1} are available ({2} excluded).", k, usable.Count, excluded.Count));
            }

            var light = new List<int>();
            var dark = new List<int>();
            for (var c = 0; c < k; c++)
            {
                (labels.IsDark[c] ? dark : light).Add(c);
            }

            // The colours that are not dark: exact least total distance with distinct entries.
            var cost = new double[light.Count, usable.Count];
            for (var i = 0; i < light.Count; i++)
            {
                for (var e = 0; e < usable.Count; e++)
                {
                    cost[i, e] = labels.Centroids[light[i]].Distance(usable[e].Lab);
                }
            }

            var memo = new Dictionary<long, double>();
            var choice = new Dictionary<long, int>();
            Best(0, 0);
            var used = 0;
            for (var i = 0; i < light.Count; i++)
            {
                var e = choice[Key(i, used)];
                colors[light[i]] = usable[e];
                distances[light[i]] = cost[i, e];
                rules[light[i]] = MappingRule.Nearest;
                used |= 1 << e;
            }

            // The dark colours, in colour order.
            var darkLimit = (int)DeterministicMath.RoundToLong(settings.DarkLightnessMax * OkLabColor.Scale);
            var minDistance = OkLabColor.ThresholdSquared(settings.MinClusterDistance);
            foreach (var c in dark)
            {
                var entry = -1;
                var entryDistance = long.MaxValue;
                for (var e = 0; e < usable.Count; e++)
                {
                    if ((used & (1 << e)) != 0 || usable[e].Lab.L >= darkLimit)
                    {
                        continue;
                    }

                    var d = labels.Centroids[c].DistanceSquared(usable[e].Lab);
                    if (d < entryDistance)
                    {
                        entry = e;
                        entryDistance = d;
                    }
                }

                var rule = MappingRule.DarkEntry;
                if (entry < 0)
                {
                    rule = MappingRule.PreferredDark;
                    entry = Preferred(usable, used, colors, minDistance, settings.PreferredDarkEntries);
                }

                if (entry < 0)
                {
                    rule = MappingRule.DarkestAllowed;
                    entry = Darkest(usable, used, colors, minDistance);
                }

                colors[c] = usable[entry];
                distances[c] = labels.Centroids[c].Distance(usable[entry].Lab);
                rules[c] = rule;
                used |= 1 << entry;
            }

            return new MappingResult(new List<NamedColor>(colors), new List<double>(distances), new List<MappingRule>(rules), true, usable.Count, excluded, null);

            double Best(int index, int taken)
            {
                if (index == light.Count)
                {
                    return 0;
                }

                var key = Key(index, taken);
                if (memo.TryGetValue(key, out var known))
                {
                    return known;
                }

                var best = double.PositiveInfinity;
                var bestEntry = -1;
                for (var e = 0; e < usable.Count; e++)
                {
                    if ((taken & (1 << e)) != 0)
                    {
                        continue;
                    }

                    var total = cost[index, e] + Best(index + 1, taken | (1 << e));
                    if (total < best)
                    {
                        best = total;
                        bestEntry = e;
                    }
                }

                memo[key] = best;
                choice[key] = bestEntry;
                return best;
            }
        }

        // The first name of the preferred list that is an unused allowed entry at least minDistance from every colour
        // mapped so far; -1 when there is none.
        private static int Preferred(List<NamedColor> usable, int used, NamedColor[] mapped, long minDistance, IReadOnlyList<string> preferred)
        {
            foreach (var name in preferred)
            {
                for (var e = 0; e < usable.Count; e++)
                {
                    if ((used & (1 << e)) != 0 || !string.Equals(usable[e].Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var far = true;
                    foreach (var other in mapped)
                    {
                        if (other != null && other.Lab.DistanceSquared(usable[e].Lab) < minDistance)
                        {
                            far = false;
                            break;
                        }
                    }

                    if (far)
                    {
                        return e;
                    }
                }
            }

            return -1;
        }

        // The darkest unused entry (the lower index on equal lightness) at least minDistance from every colour mapped so
        // far; when none is that far, the darkest unused entry.
        private static int Darkest(List<NamedColor> usable, int used, NamedColor[] mapped, long minDistance)
        {
            var best = -1;
            var fallback = -1;
            for (var e = 0; e < usable.Count; e++)
            {
                if ((used & (1 << e)) != 0)
                {
                    continue;
                }

                if (fallback < 0 || usable[e].Lab.L < usable[fallback].Lab.L)
                {
                    fallback = e;
                }

                var far = true;
                foreach (var other in mapped)
                {
                    if (other != null && other.Lab.DistanceSquared(usable[e].Lab) < minDistance)
                    {
                        far = false;
                        break;
                    }
                }

                if (far && (best < 0 || usable[e].Lab.L < usable[best].Lab.L))
                {
                    best = e;
                }
            }

            return best >= 0 ? best : fallback;
        }

        private static long Key(int index, int used) => ((long)index << 32) | (uint)used;

        private static MappingResult Failure(int available, List<string> excluded, string error) =>
            new MappingResult(new List<NamedColor>(), new List<double>(), new List<MappingRule>(), true, available, excluded, error);
    }
}
