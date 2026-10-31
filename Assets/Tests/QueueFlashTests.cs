using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Regression: an opened Lock tinted the Bot's body with a flash colour, which read as another Shooter's Colour
    /// before its own appeared. The flash is now only a silhouette's alpha behind the Bot.
    /// </summary>
    public sealed class QueueFlashTests
    {
        [TestCase(0.25f, 1f)]
        [TestCase(0.125f, 0.5f)]
        [TestCase(0f, 0f)]
        [TestCase(-0.1f, 0f)]
        public void OpenFlashAlpha_FadesFromFullToNothing(float secondsLeft, float expected)
        {
            Assert.AreEqual(expected, QueueFlash.OpenFlashAlpha(secondsLeft, 0.25f), 1e-5f);
        }
    }
}
