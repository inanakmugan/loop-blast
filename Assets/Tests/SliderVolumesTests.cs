using LoopBlast.Runtime;
using LoopBlast.Serialization;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 53: which volumes a closing or released slider panel saves. Unity only; not in the CI list.</summary>
    public sealed class SliderVolumesTests
    {
        private const float Step = 0.1f;

        // Between two slider steps: the panel shows 0.4.
        private const float OffStep = 0.42f;

        private static PausePresenter PanelFor(GameSettings saved)
        {
            var panel = PausePresenter.ForMap("1.0", Step);
            panel.Load(saved.IsMuted, saved.MusicVolume, saved.EffectsVolume);
            return panel;
        }

        [Test]
        public void Apply_NothingMoved_ReturnsTheSavedSettings()
        {
            var saved = new GameSettings(false, OffStep, 1f);

            Assert.AreSame(saved, SliderVolumes.Apply(saved, PanelFor(saved)));
        }

        [Test]
        public void Apply_OneMoved_OnlyThatOneChanges()
        {
            var saved = new GameSettings(true, OffStep, 1f);
            var panel = PanelFor(saved);
            panel.SetEffects(0.5f);

            var result = SliderVolumes.Apply(saved, panel);

            Assert.IsTrue(result.IsMuted);
            Assert.AreEqual(OffStep, result.MusicVolume, "the untouched slider keeps its saved value");
            Assert.AreEqual(panel.EffectsVolume, result.EffectsVolume);
        }
    }
}
