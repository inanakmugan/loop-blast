using System.Collections.Generic;
using System.IO;
using LoopBlast.Ci.Tests;
using LoopBlast.Core;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// CI-only counterpart of Assets/Tests/SimTestHelpers.Levels.cs with the
    /// same members: reads the level files from Assets/Resources/Levels by path
    /// instead of through UnityEngine.Resources, then parses them with LevelJson
    /// (JsonUtility is the System.Text.Json stand-in) and LevelMapper.
    /// </summary>
    public static partial class SimTestHelpers
    {
        /// <summary>The Level 1 reference data from Resources/Levels/level_001.json.</summary>
        public static LevelData Level001() => LevelMapper.ToModel(LevelJson.Read(Level001Json()));

        /// <summary>The raw JSON text of Level 1, for serialization tests.</summary>
        public static string Level001Json() => LevelJsonText("level_001");

        /// <summary>The link test level from Resources/Levels/dev_links.json (vertical and diagonal pairs, D20).</summary>
        public static LevelData DevLinks() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_links")));

        /// <summary>The Module 10 Hard Pixel test level, Resources/Levels/dev_hard.json.</summary>
        public static LevelData DevHard() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_hard")));

        /// <summary>The Module 12 Key and Lock test level, Resources/Levels/dev_keys.json.</summary>
        public static LevelData DevKeys() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_keys")));

        /// <summary>The Module 13 Door test level, Resources/Levels/dev_doors.json.</summary>
        public static LevelData DevDoors() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_doors")));

        /// <summary>The Module 14 Pipe test level, Resources/Levels/dev_pipes.json.</summary>
        public static LevelData DevPipes() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_pipes")));

        /// <summary>The Module 15 Surprise Pixel test level, Resources/Levels/dev_surprise.json.</summary>
        public static LevelData DevSurprise() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_surprise")));

        /// <summary>The Module 15 Wall test level, Resources/Levels/dev_walls.json.</summary>
        public static LevelData DevWalls() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_walls")));

        /// <summary>The Module 17 Snake test level, Resources/Levels/dev_snake.json.</summary>
        public static LevelData DevSnake() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_snake")));

        /// <summary>The Module 18 Shooter Tube test level, Resources/Levels/dev_tube.json.</summary>
        public static LevelData DevTube() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_tube")));

        /// <summary>The Module 19 Ice Block test level, Resources/Levels/dev_ice.json.</summary>
        public static LevelData DevIce() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_ice")));

        /// <summary>The Module 20 Pipe colour chain test level, Resources/Levels/dev_pipe_chain.json.</summary>
        public static LevelData DevPipeChain() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_pipe_chain")));

        /// <summary>The Module 28 Pipe size test level, Resources/Levels/dev_pipe_sizes.json: Pipes of 8, 5 and 3 Cells.</summary>
        public static LevelData DevPipeSizes() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_pipe_sizes")));

        /// <summary>The Module 24 WebGL performance level, Resources/Levels/dev_perf.json.</summary>
        public static LevelData DevPerf() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_perf")));

        /// <summary>The Plank and Hammer test level from Resources/Levels/dev_planks.json (Module 25).</summary>
        public static LevelData DevPlanks() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_planks")));

        /// <summary>Any level in Resources/Levels by file name without extension, e.g. "level_040".</summary>
        public static LevelData ShippedLevel(string name) => LevelMapper.ToModel(LevelJson.Read(LevelJsonText(name)));

        /// <summary>Every file name (without extension) in Resources/Levels, sorted ordinally (Module 31 campaign size test).</summary>
        public static IReadOnlyList<string> ShippedLevelNames()
        {
            var names = new List<string>();
            foreach (var path in Directory.GetFiles(RepoRoot.LevelsFolder, "*.json"))
            {
                names.Add(Path.GetFileNameWithoutExtension(path));
            }

            names.Sort(System.StringComparer.Ordinal);
            return names;
        }

        /// <summary>The raw text of the shipped tutorial data file, Resources/Tutorial/tutorials.json (Module 35).</summary>
        public static string ShippedTutorialJson()
        {
            var path = Path.Combine(RepoRoot.Path, "Assets", "Resources", TutorialScriptJson.ResourcePath + ".json");
            Assert.IsTrue(File.Exists(path), $"Resources/{TutorialScriptJson.ResourcePath}.json not found.");
            return File.ReadAllText(path);
        }

        /// <summary>The raw text of the shipped leaderboard data file, Resources/Leaderboard/leaderboard.json (Module 36).</summary>
        public static string ShippedLeaderboardJson()
        {
            var path = Path.Combine(RepoRoot.Path, "Assets", "Resources", LeaderboardJson.ResourcePath + ".json");
            Assert.IsTrue(File.Exists(path), $"Resources/{LeaderboardJson.ResourcePath}.json not found.");
            return File.ReadAllText(path);
        }

        /// <summary>The raw text of the shipped event data file, Resources/Events/events.json (Module 37).</summary>
        public static string ShippedEventsJson()
        {
            var path = Path.Combine(RepoRoot.Path, "Assets", "Resources", EventsJson.ResourcePath + ".json");
            Assert.IsTrue(File.Exists(path), $"Resources/{EventsJson.ResourcePath}.json not found.");
            return File.ReadAllText(path);
        }

        private static string LevelJsonText(string name)
        {
            var path = Path.Combine(RepoRoot.LevelsFolder, name + ".json");
            Assert.IsTrue(File.Exists(path), $"Resources/Levels/{name}.json not found.");
            return File.ReadAllText(path);
        }
    }
}
