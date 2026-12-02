using System;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>The scene a capture is taken in (Module 41 review tooling).</summary>
    public enum CaptureScene
    {
        /// <summary>The Menu scene: the map, its tabs and its dialogs.</summary>
        Menu,

        /// <summary>The Game scene: a level and its dialogs.</summary>
        Game
    }

    /// <summary>
    /// One image of Loop Blast > Dev > Capture All Dialogs: its file name (lower_snake_case, without ".png"), the scene,
    /// the level it is taken on (0 when none) and the state it shows, as index.txt lists it.
    /// </summary>
    public sealed class CaptureShot
    {
        /// <summary>The file extension of every image.</summary>
        public const string ImageExtension = ".png";

        /// <summary>A shot; throws on an empty name or state, or a negative level.</summary>
        public CaptureShot(string name, CaptureScene scene, int level, string state)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A capture needs a name.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(state))
            {
                throw new ArgumentException($"Capture {name} needs a state.", nameof(state));
            }

            if (level < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Capture {name}: the level is 0 (none) or above.");
            }

            Name = name;
            Scene = scene;
            Level = level;
            State = state;
        }

        /// <summary>The name, lower_snake_case; the file is this plus <see cref="ImageExtension"/>.</summary>
        public string Name { get; }

        /// <summary>The scene the image shows.</summary>
        public CaptureScene Scene { get; }

        /// <summary>The level the image is taken on; 0 when none.</summary>
        public int Level { get; }

        /// <summary>What the image shows, one line for index.txt.</summary>
        public string State { get; }

        /// <summary>The image's file name.</summary>
        public string FileName => Name + ImageExtension;
    }

    /// <summary>A capture that was not saved, and why (index.txt and the summary dialog list them).</summary>
    public sealed class SkippedCapture
    {
        /// <summary>A skipped capture; throws on an empty name or reason.</summary>
        public SkippedCapture(string name, string reason)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A skipped capture needs a name.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException($"Skipped capture {name} needs a reason.", nameof(reason));
            }

            Name = name;
            Reason = reason;
        }

        /// <summary>The capture's name.</summary>
        public string Name { get; }

        /// <summary>Why it was not saved.</summary>
        public string Reason { get; }
    }
}
