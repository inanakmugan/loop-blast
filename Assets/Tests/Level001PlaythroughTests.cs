using LoopBlast.Core;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using NUnit.Framework;
using UnityEngine;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Level 1 reference data played end to end by the GreedyFront policy.</summary>
    public sealed class Level001PlaythroughTests
    {
        private const int MaxTicks = 60 * 600;

        private static LevelData LoadLevel()
        {
            var asset = Resources.Load<TextAsset>("Levels/level_001");
            Assert.IsNotNull(asset, "Resources/Levels/level_001.json not found.");
            return LevelMapper.ToModel(LevelJson.Read(asset.text));
        }

        // I3: all Ammo spent, Board empty and level won are the same event.
        [Test]
        public void Run_GreedyFront_WinsWithFinaleBeforeWon()
        {
            var sim = new Sim(LoadLevel(), Config);

            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(0, sim.State.BoardView.TotalCubeCount);
            foreach (var shooter in sim.State.Shooters)
            {
                Assert.AreEqual(0, shooter.Ammo, $"shooter {shooter.Id}");
                Assert.AreNotEqual(ShooterLocation.Parked, shooter.Location, $"shooter {shooter.Id}");
            }

            Assert.AreEqual(6, sim.State.Shooters.Count, "every queued Shooter was launched");

            var finale = OfType<FinaleEntered>(result.Events);
            var won = OfType<Won>(result.Events);
            Assert.AreEqual(1, finale.Count);
            Assert.AreEqual(1, won.Count);
            Assert.Less(finale[0].Tick, won[0].Tick);

            foreach (var rejected in OfType<InputRejected>(result.Events))
            {
                Assert.IsTrue(
                    rejected.Reason == InputRejectReason.NotEnoughTrays || rejected.Reason == InputRejectReason.SlotNotReady,
                    $"unexpected rejection {rejected}");
            }

            TestContext.WriteLine(
                $"Level 1: Won at tick {won[0].Tick}, FinaleEntered at tick {finale[0].Tick}, parks {OfType<ShooterParked>(result.Events).Count}");
        }
    }
}
