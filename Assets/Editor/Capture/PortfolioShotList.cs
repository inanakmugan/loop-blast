using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The images of Loop Blast > Capture > Portfolio Shots (Module 51), in order: their names, size and folder. The
    /// Level Editor's 07_level_editor.png is taken by hand and is not part of it.
    /// </summary>
    public sealed class PortfolioShotList
    {
        /// <summary>The home screen.</summary>
        public const string Map = "01_map";

        /// <summary>The level in the middle of play.</summary>
        public const string Level = "02_level";

        /// <summary>The level in the Finale.</summary>
        public const string Finale = "03_finale";

        /// <summary>The Super bot's sweep.</summary>
        public const string SuperBot = "04_super_bot";

        /// <summary>The profile dialog.</summary>
        public const string Profile = "05_profile";

        /// <summary>Level Select.</summary>
        public const string LevelSelect = "06_level_select";

        /// <summary>The output folder under the project root; outside Assets, so Unity does not import it.</summary>
        public const string Folder = "media/screens";

        /// <summary>Every image's width, the reference resolution's.</summary>
        public const int Width = 1080;

        /// <summary>Every image's height, the reference resolution's.</summary>
        public const int Height = 1920;

        private readonly CaptureShot[] shots;

        /// <summary>The list with <paramref name="level"/> as the showcase level.</summary>
        public PortfolioShotList(int level)
        {
            shots = new[]
            {
                new CaptureShot(Map, CaptureScene.Menu, level, "The home screen, the showcase level current"),
                new CaptureShot(Level, CaptureScene.Game, level, "The showcase level in the middle of play"),
                new CaptureShot(Finale, CaptureScene.Game, level, "The Finale, the picture breaking apart"),
                new CaptureShot(SuperBot, CaptureScene.Game, level, "The Super bot in the middle of its sweep"),
                new CaptureShot(Profile, CaptureScene.Menu, level, "The profile dialog with the avatar grid"),
                new CaptureShot(LevelSelect, CaptureScene.Menu, level, "Level Select with the tier colours")
            };
        }

        /// <summary>Every image, in order.</summary>
        public IReadOnlyList<CaptureShot> Shots => shots;

        /// <summary>The shot named <paramref name="name"/>; throws when there is none.</summary>
        public CaptureShot Get(string name) =>
            Array.Find(shots, shot => shot.Name == name) ?? throw new KeyNotFoundException($"No portfolio shot named {name}.");
    }
}
