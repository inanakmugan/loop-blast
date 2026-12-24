using System;
using System.Linq;
using LoopBlast.EditorTools;
using LoopBlast.EditorTools.Art;
using LoopBlast.EditorTools.Release;
using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54 (D93): Loop Blast > Config > Apply Lighter Build Settings on copies, and the project's own settings (the
    /// Project_ tests are red until the command has been run once).
    /// </summary>
    public sealed class LighterBuildSettingsTests
    {
        private ScriptableObject renderer;
        private TMP_Settings settings;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(renderer);
            Object.DestroyImmediate(settings);
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static Object Reference(Object asset, string property) => new SerializedObject(asset).FindProperty(property).objectReferenceValue;

        [Test]
        public void Apply_Twice_SecondChangesNothing()
        {
            renderer = Object.Instantiate(Load<ScriptableObject>(LighterBuildSettings.RendererPath));
            settings = ScriptableObject.CreateInstance<TMP_Settings>();
            var font = Load<TMP_FontAsset>(LighterBuildSettings.DefaultFontPath);

            LighterBuildSettings.RemovePostProcessData(renderer);
            Assert.AreEqual(1, LighterBuildSettings.SetDefaultFont(settings, font).Count);

            Assert.IsNull(Reference(renderer, LighterBuildSettings.PostProcessProperty));
            Assert.AreSame(font, Reference(settings, LighterBuildSettings.DefaultFontProperty));
            CollectionAssert.IsEmpty(LighterBuildSettings.RemovePostProcessData(renderer));
            CollectionAssert.IsEmpty(LighterBuildSettings.SetDefaultFont(settings, font));
        }

        [Test]
        public void Project_Renderer_HasNoPostProcessData()
        {
            Assert.IsNull(Reference(Load<ScriptableObject>(LighterBuildSettings.RendererPath), LighterBuildSettings.PostProcessProperty),
                "run " + LighterBuildSettings.MenuPath);
        }

        [Test]
        public void Project_DefaultFont_IsOneOfTheGames()
        {
            var font = Reference(Load<TMP_Settings>(TmpEmojiSettings.SettingsPath), LighterBuildSettings.DefaultFontProperty);

            CollectionAssert.Contains(new[] { BuildGameplaySprites.UiFontPath, BuildDisplayFont.FontPath }, AssetDatabase.GetAssetPath(font),
                "run " + LighterBuildSettings.MenuPath);
        }

        [Test]
        public void Project_WebStripping_IsMedium()
        {
            Assert.AreEqual(ManagedStrippingLevel.Medium, PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL),
                "run " + LighterBuildSettings.MenuPath);
        }

        [Test]
        public void Project_UnityLogo_IsOff()
        {
            Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo, "run " + LighterBuildSettings.MenuPath);
        }

        // The texts that name no font of their own: the mode banners, the Dev menu, the level list and the fps readout. All
        // of them write printable ASCII; the font is static, so a character it lacks would show as an empty box or a space.
        [Test]
        public void DefaultFont_HoldsPrintableAscii()
        {
            var font = Load<TMP_FontAsset>(LighterBuildSettings.DefaultFontPath);
            const char first = ' ';
            const char last = '~';
            var missing = Enumerable.Range(first, last - first + 1).Where(c => !font.HasCharacter((char)c, false, false)).Select(c => (char)c);

            CollectionAssert.IsEmpty(missing);
            foreach (var text in new[] { ModeBannerView.HandTitle, ModeBannerView.PickTitle, ModeBannerView.CloseLabel })
            {
                Assert.IsTrue(text.All(c => c >= first && c <= last), text);
            }
        }

        // The infinity sign once came from the default font; now it is the display font's 8, wider than tall when it lies.
        [Test]
        public void UnlimitedSign_DisplayFont_IsALyingEight()
        {
            var holder = new GameObject("UnlimitedSignTest");
            try
            {
                var text = holder.AddComponent<TextMeshPro>();
                text.font = Load<TMP_FontAsset>(BuildDisplayFont.FontPath);
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.SetText(TopBarPresenter.UnlimitedSign);
                text.ForceMeshUpdate();

                Assert.AreEqual(1, text.textInfo.characterCount, "the tag itself is not drawn");
                var sign = text.textInfo.characterInfo[0];
                Assert.AreEqual('8', sign.character);
                Assert.AreSame(text.font, sign.fontAsset);
                var size = sign.topRight - sign.bottomLeft;
                Assert.Greater(Mathf.Abs(size.x), Mathf.Abs(size.y));
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void SetDefaultFont_NoFont_Throws()
        {
            settings = ScriptableObject.CreateInstance<TMP_Settings>();

            Assert.Throws<ArgumentNullException>(() => LighterBuildSettings.SetDefaultFont(settings, null));
        }
    }
}
