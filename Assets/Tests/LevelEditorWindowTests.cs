using System.Reflection;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class LevelEditorWindowTests
    {
        [Test]
        public void Shortcuts_NoBindingUsesEscape_EscapeIsHandledInOnGUI()
        {
            // Regression: the ShortcutManager rejects Escape ("invalid key code Escape") and drops the shortcut,
            // so Clear Selection never ran. Escape is read in OnGUI instead; no Shortcut attribute may bind it.
            const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var shortcutCount = 0;
            foreach (var method in typeof(LevelEditorWindow).GetMethods(all))
            {
                foreach (var attribute in method.CustomAttributes)
                {
                    if (attribute.AttributeType != typeof(ShortcutAttribute))
                    {
                        continue;
                    }

                    shortcutCount++;
                    foreach (var argument in attribute.ConstructorArguments)
                    {
                        if (argument.ArgumentType == typeof(KeyCode))
                        {
                            Assert.AreNotEqual(KeyCode.Escape, (KeyCode)(int)argument.Value, method.Name + " binds Escape.");
                        }
                    }
                }
            }

            Assert.Greater(shortcutCount, 0, "No Shortcut attributes found; the check would pass vacuously.");
        }
    }
}
