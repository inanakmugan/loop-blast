using LoopBlast.Core;
using LoopBlast.Serialization;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Level 1 reference data from MECHANICS section 11.</summary>
    public sealed class ReferenceLevelTests
    {
        private static readonly ColorId Pink = new ColorId(0);
        private static readonly ColorId Cyan = new ColorId(1);

        private static string LoadText()
        {
            var asset = Resources.Load<TextAsset>("Levels/level_001");
            Assert.IsNotNull(asset, "Resources/Levels/level_001.json not found.");
            return asset.text;
        }

        private static LevelData LoadModel() => LevelMapper.ToModel(LevelJson.Read(LoadText()));

        private static string Normalise(string text) => text.Replace("\r\n", "\n").TrimEnd();

        // I1, verified on Level 1: pink 90/90, cyan 90/90.
        [Test]
        public void Level001_Validate_NoErrors()
        {
            var level = LoadModel();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        [Test]
        public void Level001_Contents_MatchMeasuredReference()
        {
            var level = LoadModel();

            Assert.AreEqual(16, level.Board.Width);
            Assert.AreEqual(15, level.Board.Height);
            Assert.AreEqual(90, level.Board.CubeCount(Pink));
            Assert.AreEqual(90, level.Board.CubeCount(Cyan));

            var pinkAmmo = 0;
            var cyanAmmo = 0;
            foreach (var cell in level.Queue.Cells)
            {
                if (cell.Shooter.Color == Pink)
                {
                    pinkAmmo += cell.Shooter.Ammo;
                }
                else if (cell.Shooter.Color == Cyan)
                {
                    cyanAmmo += cell.Shooter.Ammo;
                }
            }

            Assert.AreEqual(90, pinkAmmo);
            Assert.AreEqual(90, cyanAmmo);
            Assert.AreEqual(2, level.Queue.ColumnCount);

            var front = level.Queue.FrontRow;
            Assert.AreEqual(2, front.Count);
            Assert.AreEqual(Pink, front[0].Shooter.Color);
            Assert.AreEqual(40, front[0].Shooter.Ammo);
            Assert.AreEqual(Cyan, front[1].Shooter.Color);
            Assert.AreEqual(40, front[1].Shooter.Ammo);
        }

        [Test]
        public void Level001_WriteOfLoadedModel_MatchesFileText()
        {
            var fileText = LoadText();

            var written = LevelJson.Write(LevelMapper.ToDto(LevelMapper.ToModel(LevelJson.Read(fileText))));

            Assert.AreEqual(Normalise(fileText), Normalise(written));
        }
    }
}
