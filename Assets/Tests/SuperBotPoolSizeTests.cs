using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.EditorTools;
using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 49: the default Super bot shot pool covers the most shots in flight at once of every Color of every
    /// shipped level (every Cube of the Color counted, Cubes under Ice too, so it is an upper bound). Measured when
    /// the module landed: 114, dev_big40 Color B.
    /// </summary>
    public sealed class SuperBotPoolSizeTests
    {
        private EffectsConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<EffectsConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void SuperShotPoolSize_Default_CoversThePeakOfEveryShippedLevel()
        {
            var sweep = new SuperBotSweep();
            var shots = new List<SuperBotShot>();
            var frame = new SuperBotFrame(0f, 0f, 1f, new SuperBotPoint(0f, -1f), 1f);
            var peak = 0;
            var peakAt = string.Empty;
            foreach (var name in LevelCatalog.List(LevelCatalog.DefaultFolder))
            {
                var board = LevelLoader.Load(name).Board;
                foreach (var cells in CellsByColor(board).Values)
                {
                    sweep.Plan(cells, board.Width, board.Height, frame, config.SuperBotTiming);
                    SuperBotShotSchedule.Build(sweep, cells, shots);
                    var levelPeak = Peak(shots);
                    if (levelPeak > peak)
                    {
                        peak = levelPeak;
                        peakAt = name;
                    }
                }
            }

            Assert.Greater(peak, 0, "levels were found");
            Assert.GreaterOrEqual(config.SuperShotPoolSize, peak, $"the peak is {peak} shots in flight, on {peakAt}");
        }

        private static Dictionary<int, List<Coord>> CellsByColor(Board board)
        {
            var byColor = new Dictionary<int, List<Coord>>();
            for (var x = 0; x < board.Width; x++)
            {
                for (var y = 0; y < board.Height; y++)
                {
                    var color = board[x, y];
                    if (!color.HasValue)
                    {
                        continue;
                    }

                    if (!byColor.TryGetValue(color.Value.Value, out var cells))
                    {
                        cells = new List<Coord>();
                        byColor.Add(color.Value.Value, cells);
                    }

                    cells.Add(new Coord(x, y));
                }
            }

            return byColor;
        }

        // The most shots in flight at any fire time: fired at or before it and not yet landed.
        private static int Peak(List<SuperBotShot> shots)
        {
            var peak = 0;
            for (var i = 0; i < shots.Count; i++)
            {
                var now = shots[i].FireSeconds;
                var inFlight = 0;
                for (var j = 0; j <= i; j++)
                {
                    inFlight += shots[j].FireSeconds <= now && now < shots[j].LandSeconds ? 1 : 0;
                }

                peak = Mathf.Max(peak, inFlight);
            }

            return peak;
        }
    }
}
