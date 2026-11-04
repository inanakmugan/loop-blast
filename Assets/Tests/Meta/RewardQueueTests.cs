using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class RewardQueueTests
    {
        private static RewardGrant Coins(int amount) => new RewardGrant(RewardSource.LevelWin, Reward.CoinReward(amount));

        [Test]
        public void Enqueue_TwoBatches_KeepsEarnOrder()
        {
            var queue = RewardQueue.Empty.Enqueue(new[] { Coins(1), Coins(2) }).Enqueue(new[] { Coins(3) });

            CollectionAssert.AreEqual(new[] { Coins(1), Coins(2), Coins(3) }, queue.Items);
        }

        [Test]
        public void TryDequeue_NonEmpty_ReturnsOldestFirst()
        {
            var queue = RewardQueue.Empty.Enqueue(new[] { Coins(1), Coins(2) });

            Assert.IsTrue(queue.TryDequeue(out var first, out var rest));
            Assert.AreEqual(Coins(1), first);
            Assert.AreEqual(1, rest.Count);
            Assert.AreEqual(2, queue.Count, "the original queue is unchanged");
        }

        [Test]
        public void TryDequeue_Empty_ReturnsFalse()
        {
            Assert.IsFalse(RewardQueue.Empty.TryDequeue(out _, out var rest));
            Assert.IsTrue(rest.IsEmpty);
        }

        [Test]
        public void Enqueue_NullOrEmpty_ReturnsSameQueue()
        {
            Assert.AreSame(RewardQueue.Empty, RewardQueue.Empty.Enqueue(null));
            Assert.AreSame(RewardQueue.Empty, RewardQueue.Empty.Enqueue(new RewardGrant[0]));
        }
    }
}
