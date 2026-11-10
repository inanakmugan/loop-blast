using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Loop Blast > UI > Update Credits Text (Module 32): writes
    /// Assets/Resources/Credits.txt, the plain text the map's Credits page shows,
    /// from CREDITS.md at the repository root, so the page never drifts from the
    /// credits file and no credit is hard-coded. Markdown markers (headings'
    /// '#', emphasis, code ticks, link brackets) are dropped and blank-line runs
    /// collapse; only printable ASCII is kept, as the menu font holds no more.
    /// Compares with the file on disk and writes nothing when it is the same.
    /// </summary>
    public static class CreditsText
    {
        /// <summary>The source, at the repository root.</summary>
        public const string SourcePath = "CREDITS.md";

        /// <summary>The generated file (Resources, loaded by AppRoot as "Credits").</summary>
        public const string TargetPath = "Assets/Resources/Credits.txt";

        private const string CommandName = "Update Credits Text";
        private const char FirstPrintable = ' ';
        private const char LastPrintable = '~';

        [MenuItem("Loop Blast/UI/Update Credits Text")]
        private static void Run()
        {
            if (!File.Exists(SourcePath))
            {
                var message = $"{SourcePath} not found at the project root. Nothing was written.";
                Debug.LogError($"{CommandName}: {message}");
                EditorUtility.DisplayDialog(CommandName, message, "OK");
                return;
            }

            var text = ToPlainText(File.ReadAllText(SourcePath));
            if (File.Exists(TargetPath) && File.ReadAllText(TargetPath) == text)
            {
                Debug.Log($"{CommandName}: {TargetPath} is already up to date.");
                return;
            }

            File.WriteAllText(TargetPath, text, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(TargetPath);
            Debug.Log($"{CommandName}: {TargetPath} written from {SourcePath}.");
        }

        /// <summary>The page text of <paramref name="markdown"/>: markers dropped, LF line ends, one blank line at most.</summary>
        public static string ToPlainText(string markdown)
        {
            var lines = new List<string>();
            var isBlank = true;
            foreach (var raw in (markdown ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                var line = raw.Trim();
                line = line.TrimStart('#').Trim();
                line = Strip(line);
                if (line.Length == 0)
                {
                    if (!isBlank)
                    {
                        lines.Add(string.Empty);
                    }

                    isBlank = true;
                    continue;
                }

                lines.Add(line);
                isBlank = false;
            }

            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return string.Join("\n", lines) + "\n";
        }

        // Emphasis, code ticks and link brackets go; anything outside printable ASCII too.
        private static string Strip(string line)
        {
            var builder = new StringBuilder(line.Length);
            foreach (var c in line)
            {
                if (c == '*' || c == '`' || c == '[' || c == ']' || c < FirstPrintable || c > LastPrintable)
                {
                    continue;
                }

                builder.Append(c);
            }

            return builder.ToString().Trim();
        }
    }
}
