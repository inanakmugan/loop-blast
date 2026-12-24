using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Which old kit images nothing needs any more (Module 46, D81), pure so it runs in tests without Unity. A candidate
    /// is a PNG directly in <see cref="KitFolder"/>, or <see cref="SlotImage"/>. It is kept when its name starts with a
    /// protected prefix (toy parts, coin packs, medals, avatars), when some asset other than a sprite atlas references
    /// it, or when the kit config lists it. Icons have no protected prefix (Module 53): one in use is listed and
    /// referenced, one that is neither is found. Anything else is returned, sorted, for Loop Blast > Art > Remove Unused
    /// Kit Images to list and, on the owner's yes, move to the trash.
    /// </summary>
    public static class UnusedKitImages
    {
        /// <summary>The kit's output folder; only PNGs directly in it are candidates.</summary>
        public const string KitFolder = "Assets/Art/UI/Kit";

        /// <summary>The one gameplay image that is a candidate: the old lit Slot pad (replaced by toy_slot, Module 44).</summary>
        public const string SlotImage = "Assets/Art/Sprites/slot.png";

        private const string PngExtension = ".png";

        /// <summary>Name prefixes never removed: the toy parts, the coin pack pictures, the medals and (Module 47) the avatars.</summary>
        public static IReadOnlyList<string> ProtectedPrefixes { get; } = new[] { UiKitRecipe.ToyPrefix, "coin_pack_", "medal_", "avatar_" };

        /// <summary>Whether <paramref name="path"/> is a candidate at all: a PNG directly in the kit folder, or the Slot image.</summary>
        public static bool IsCandidate(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            var normal = path.Replace('\\', '/');
            if (string.Equals(normal, SlotImage, StringComparison.Ordinal))
            {
                return true;
            }

            var slash = normal.LastIndexOf('/');
            return slash > 0 && string.Equals(normal.Substring(0, slash), KitFolder, StringComparison.Ordinal)
                   && normal.EndsWith(PngExtension, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Whether the file named <paramref name="fileName"/> is protected by its prefix.</summary>
        public static bool IsProtected(string fileName)
        {
            foreach (var prefix in ProtectedPrefixes)
            {
                if (fileName.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The images to remove among <paramref name="paths"/>: candidates that are not protected, not in
        /// <paramref name="referenced"/> (paths some non-atlas asset depends on) and not named in <paramref name="listed"/>
        /// (the kit config's file names). Sorted ordinally, no repeats.
        /// </summary>
        public static IReadOnlyList<string> Find(IEnumerable<string> paths, ICollection<string> referenced, ICollection<string> listed)
        {
            if (paths == null)
            {
                throw new ArgumentNullException(nameof(paths));
            }

            var found = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var path in paths)
            {
                if (!IsCandidate(path))
                {
                    continue;
                }

                var normal = path.Replace('\\', '/');
                var fileName = normal.Substring(normal.LastIndexOf('/') + 1);
                if (IsProtected(fileName) || (referenced != null && referenced.Contains(normal)) || (listed != null && listed.Contains(fileName)))
                {
                    continue;
                }

                found.Add(normal);
            }

            return new List<string>(found);
        }

        /// <summary>Whether an atlas holding <paramref name="packables"/> before is left empty once <paramref name="removed"/> are taken out of it.</summary>
        public static bool IsLeftEmpty(ICollection<string> packables, ICollection<string> removed)
        {
            if (packables == null || packables.Count == 0)
            {
                return false;
            }

            foreach (var packable in packables)
            {
                if (removed == null || !removed.Contains(packable))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
