using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Lists the levels a player build can load, for the development level list.
    /// The Editor's LevelCatalog reads the file system, which a player does not
    /// have; this one asks Resources, so it sees exactly what LevelLoader can load.
    /// </summary>
    public static class RuntimeLevelCatalog
    {
        /// <summary>Prefix of the shipped levels, ordered by their number (the campaign's, Module 31).</summary>
        public const string LevelPrefix = UI.CampaignLevels.Prefix;

        /// <summary>Prefix of the development levels, listed after the shipped ones.</summary>
        public const string DevPrefix = "dev_";

        /// <summary>The names of every level TextAsset under Resources/Levels, in <see cref="Order"/>.</summary>
        public static IReadOnlyList<string> List()
        {
            var assets = Resources.LoadAll(LevelLoader.LevelsFolder.TrimEnd('/'), typeof(TextAsset));
            var names = new List<string>(assets.Length);
            for (var i = 0; i < assets.Length; i++)
            {
                names.Add(assets[i].name);
            }

            return Order(names);
        }

        /// <summary>
        /// Orders level names for the list: <see cref="LevelPrefix"/> names whose
        /// rest is all digits by that number (level_002 before level_010), then
        /// <see cref="DevPrefix"/> names ordinally, then every other name ordinally.
        /// Equal numbers (level_2 and level_002) fall back to ordinal order, so the
        /// result never depends on the input order.
        /// </summary>
        public static IReadOnlyList<string> Order(IEnumerable<string> names)
        {
            if (names == null)
            {
                throw new ArgumentNullException(nameof(names));
            }

            var ordered = new List<string>(names);
            ordered.Sort(Compare);
            return ordered.AsReadOnly();
        }

        private static int Compare(string a, string b)
        {
            var groupA = GroupOf(a);
            var groupB = GroupOf(b);
            if (groupA != groupB)
            {
                return groupA.CompareTo(groupB);
            }

            if (groupA == 0)
            {
                var byNumber = CompareDigits(Number(a), Number(b));
                if (byNumber != 0)
                {
                    return byNumber;
                }
            }

            return string.CompareOrdinal(a, b);
        }

        // 0: numbered level_, 1: dev_, 2: anything else.
        private static int GroupOf(string name)
        {
            if (name.StartsWith(LevelPrefix, StringComparison.Ordinal) && IsAllDigits(name, LevelPrefix.Length))
            {
                return 0;
            }

            return name.StartsWith(DevPrefix, StringComparison.Ordinal) ? 1 : 2;
        }

        private static bool IsAllDigits(string name, int start)
        {
            if (start >= name.Length)
            {
                return false;
            }

            for (var i = start; i < name.Length; i++)
            {
                if (name[i] < '0' || name[i] > '9')
                {
                    return false;
                }
            }

            return true;
        }

        // The digits without leading zeros; compared by length then ordinally, so no number can overflow.
        private static string Number(string name) => name.Substring(LevelPrefix.Length).TrimStart('0');

        private static int CompareDigits(string a, string b) =>
            a.Length != b.Length ? a.Length.CompareTo(b.Length) : string.CompareOrdinal(a, b);
    }
}
