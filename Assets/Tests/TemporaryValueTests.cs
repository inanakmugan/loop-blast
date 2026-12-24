using System;
using LoopBlast.EditorTools.Capture;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54: a setting Measure Performance changes goes back. The first tests use a plain field; the last two hold
    /// the real settings, the SRP Batcher switch and Time.captureDeltaTime, the way the measurement does.
    /// </summary>
    public sealed class TemporaryValueTests
    {
        private bool isOn;

        [SetUp]
        public void SetUp() => isOn = true;

        private TemporaryValue<bool> TurnedOff() => new TemporaryValue<bool>(() => isOn, value => isOn = value, false);

        [Test]
        public void Constructor_NewValue_IsInForce()
        {
            using (var turned = TurnedOff())
            {
                Assert.IsFalse(isOn);
                Assert.IsTrue(turned.IsInForce);
            }
        }

        [Test]
        public void IsInForce_ChangedByOthers_IsFalse()
        {
            using (var turned = TurnedOff())
            {
                isOn = true;
                Assert.IsFalse(turned.IsInForce);
            }
        }

        [Test]
        public void Dispose_AfterChange_RestoresValue()
        {
            var turned = TurnedOff();
            turned.Dispose();
            Assert.IsTrue(isOn);
            Assert.IsFalse(turned.IsInForce);
        }

        [Test]
        public void Dispose_AfterException_RestoresValue()
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                using (TurnedOff())
                {
                    throw new InvalidOperationException();
                }
            });
            Assert.IsTrue(isOn);
        }

        [Test]
        public void Dispose_Twice_RestoresOnce()
        {
            var turned = TurnedOff();
            turned.Dispose();
            isOn = false;
            turned.Dispose();
            Assert.IsFalse(isOn);
        }

        [Test]
        public void Dispose_SrpBatcher_RestoresValue()
        {
            var before = GraphicsSettings.useScriptableRenderPipelineBatching;
            using (var turned = new TemporaryValue<bool>(() => GraphicsSettings.useScriptableRenderPipelineBatching,
                       value => GraphicsSettings.useScriptableRenderPipelineBatching = value, !before))
            {
                Assert.IsTrue(turned.IsInForce);
                Assert.AreEqual(!before, GraphicsSettings.useScriptableRenderPipelineBatching);
            }

            Assert.AreEqual(before, GraphicsSettings.useScriptableRenderPipelineBatching);
        }

        [Test]
        public void Dispose_CaptureDeltaTime_RestoresValue()
        {
            const float oneTick = 1f / 60f;
            var before = Time.captureDeltaTime;
            using (new TemporaryValue<float>(() => Time.captureDeltaTime, value => Time.captureDeltaTime = value, oneTick))
            {
                Assert.AreEqual(oneTick, Time.captureDeltaTime, 1e-6f);
            }

            Assert.AreEqual(before, Time.captureDeltaTime);
        }
    }
}
