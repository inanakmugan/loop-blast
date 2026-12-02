using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The settings of Loop Blast > Dev > Capture All Dialogs (Module 41 review tooling) as an Editor-only asset. Dialog
    /// motion, tab slides and the win screen's count-up are waited for with the game's own UiConfig durations; this
    /// asset holds only what the tool adds: how long a state may take to appear before the capture is skipped, and how
    /// many frames to let the screen settle before each image. The field initialisers are the defaults that Loop Blast >
    /// Config > Apply Dialog Capture Defaults restores.
    /// </summary>
    public sealed class DialogCaptureConfig : ScriptableObject
    {
        /// <summary>Where the asset lives.</summary>
        public const string AssetPath = "Assets/Editor/Capture/DialogCaptureConfig.asset";

        [SerializeField] private float timeoutSeconds = 20f;
        [SerializeField] private int settleFrames = 2;

        /// <summary>Seconds a state (a scene load, a dialog, an image file) may take before its captures are skipped.</summary>
        public float TimeoutSeconds => timeoutSeconds;

        /// <summary>Frames rendered after a state is reached and its motion has run, before the image is taken.</summary>
        public int SettleFrames => settleFrames;

        /// <summary>Every invalid value, as text; empty when valid.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (!(timeoutSeconds > 0f))
            {
                errors.Add($"timeoutSeconds must be above 0 (is {timeoutSeconds}).");
            }

            if (settleFrames < 0)
            {
                errors.Add($"settleFrames must be 0 or above (is {settleFrames}).");
            }

            return errors;
        }
    }
}
