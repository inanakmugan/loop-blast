using LoopBlast.Serialization;
using LoopBlast.UI;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The one rule for saving the volume sliders (Module 53), for the pause panel and the map's settings: on a slider's
    /// release and as the panel closes, which may be in the middle of a drag. Pure.
    /// </summary>
    public static class SliderVolumes
    {
        /// <summary>
        /// <paramref name="saved"/> with the volumes the player moved in <paramref name="panel"/>, or <paramref name="saved"/>
        /// itself when none moved. Compared with the saved value as the panel shows it, so a saved value between two
        /// slider steps is not rewritten by opening and closing the panel.
        /// </summary>
        public static GameSettings Apply(GameSettings saved, PausePresenter panel)
        {
            var result = saved;
            if (panel.MusicVolume != panel.Snap(saved.MusicVolume))
            {
                result = result.WithMusicVolume(panel.MusicVolume);
            }

            if (panel.EffectsVolume != panel.Snap(saved.EffectsVolume))
            {
                result = result.WithEffectsVolume(panel.EffectsVolume);
            }

            return result;
        }
    }
}
