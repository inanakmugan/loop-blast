using System.Globalization;
using NUnit.Framework;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace LoopBlast.TestSupport
{
    /// <summary>
    /// Sprite checks by asset identity (Module 50 device fixes), shared by the Edit Mode and Play Mode tests. The project
    /// enters Play Mode without a domain reload and keeps sprites in Sprite Atlas V2 atlases, and a texture reimport
    /// rebuilds its sprites in place: a ScriptableObject that stays loaded (the UI kit, the icon set) can then hand out a
    /// managed wrapper of a sprite while a renderer hands out a newer wrapper of the same sprite, so a reference check
    /// fails on the right sprite. Two sprites are the same here when they are the same sub-asset: the GUID of the asset
    /// that holds them, its local file id, the sprite's name and its rect. A sprite made at run time (Sprite.Create) has no
    /// asset and is compared by Unity's object identity. Outside the Editor (a player test run) every sprite is compared
    /// that way too.
    /// </summary>
    public static class SpriteAssert
    {
        private const string NullText = "null";
        private const string RuntimeSpriteText = "no asset";

        /// <summary>Fails unless <paramref name="actual"/> is the same sprite asset as <paramref name="expected"/>.</summary>
        public static void SameAsset(Sprite expected, Sprite actual, string message = null)
        {
            if (!IsSameAsset(expected, actual))
            {
                Assert.Fail(Text(message) + "Expected sprite " + Describe(expected) + " but was " + Describe(actual) + ".");
            }
        }

        /// <summary>Fails when <paramref name="actual"/> is the same sprite asset as <paramref name="unexpected"/>.</summary>
        public static void NotSameAsset(Sprite unexpected, Sprite actual, string message = null)
        {
            if (IsSameAsset(unexpected, actual))
            {
                Assert.Fail(Text(message) + "Expected any sprite but " + Describe(unexpected) + ".");
            }
        }

        /// <summary>Whether the two are the same sprite asset (both null counts as the same).</summary>
        public static bool IsSameAsset(Sprite a, Sprite b)
        {
            // Unity's null check: a destroyed sprite counts as null.
            var isANull = a == null;
            var isBNull = b == null;
            if (isANull || isBNull)
            {
                return isANull && isBNull;
            }

#if UNITY_EDITOR
            var hasA = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out var guidA, out long fileA);
            var hasB = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(b, out var guidB, out long fileB);
            if (hasA && hasB)
            {
                return guidA == guidB && fileA == fileB && a.name == b.name && a.rect == b.rect;
            }

            if (hasA || hasB)
            {
                return false;
            }
#endif

            // Unity's object identity: the same native object, whichever managed wrapper holds it.
            return a == b;
        }

        /// <summary>The sprite as the messages name it: its name, asset path, GUID, local file id and rect.</summary>
        public static string Describe(Sprite sprite)
        {
            if (sprite == null)
            {
                return NullText;
            }

            var rect = sprite.rect;
            var rectText = string.Format(CultureInfo.InvariantCulture, "rect ({0}, {1}, {2}, {3})", rect.x, rect.y, rect.width, rect.height);
#if UNITY_EDITOR
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out var guid, out long fileId))
            {
                return $"<{sprite.name}> in {AssetDatabase.GetAssetPath(sprite)} (guid {guid}, file id {fileId}, {rectText})";
            }
#endif

            return $"<{sprite.name}> ({RuntimeSpriteText}, {rectText})";
        }

        private static string Text(string message) => string.IsNullOrEmpty(message) ? string.Empty : message + ": ";
    }
}
