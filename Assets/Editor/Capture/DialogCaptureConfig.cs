using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The settings of Loop Blast > Dev > Capture All Dialogs (Module 41 review tooling) and Loop Blast > Capture >
    /// Portfolio Shots (Module 51) as an Editor-only asset. Dialog motion, tab slides and the win screen's count-up are
    /// waited for with the game's own UiConfig durations; this asset holds only what the tool adds: how long a state may
    /// take to appear before the capture is skipped, how many frames to let the screen settle before each image, and the
    /// moments of the portfolio's play shots. The field initialisers are the defaults that Loop Blast >
    /// Config > Apply Dialog Capture Defaults restores.
    /// </summary>
    public sealed class DialogCaptureConfig : ScriptableObject
    {
        /// <summary>Where the asset lives.</summary>
        public const string AssetPath = "Assets/Editor/Capture/DialogCaptureConfig.asset";

        [SerializeField] private float timeoutSeconds = 20f;
        [SerializeField] private int settleFrames = 2;

        [Header("Portfolio Shots (Module 51)")]
        [SerializeField] private int portfolioLevel = 39;
        [SerializeField] private int portfolioPolicySeed = 97472;
        [SerializeField] private int portfolioPolicyPercent = 3;
        [SerializeField] private int levelShotTick = 705;
        [SerializeField] private int finaleShotTicks = 50;
        [SerializeField] private int superBotUseTick = 480;
        [SerializeField] private int superBotColor = 1;
        [SerializeField] private float superBotShotSeconds = 1f;
        [SerializeField] private int mapScrollLevel = 39;

        private const int MaxPercent = 100;

        /// <summary>Seconds a state (a scene load, a dialog, an image file) may take before its captures are skipped.</summary>
        public float TimeoutSeconds => timeoutSeconds;

        /// <summary>Frames rendered after a state is reached and its motion has run, before the image is taken.</summary>
        public int SettleFrames => settleFrames;

        /// <summary>Portfolio Shots: the showcase level, also the map's current level.</summary>
        public int PortfolioLevel => portfolioLevel;

        /// <summary>The seed of the random policy whose recorded run the play shots replay.</summary>
        public int PortfolioPolicySeed => portfolioPolicySeed;

        /// <summary>How often that policy taps when it can, in percent per tick.</summary>
        public int PortfolioPolicyPercent => portfolioPolicyPercent;

        /// <summary>The simulation tick 02_level shows.</summary>
        public int LevelShotTick => levelShotTick;

        /// <summary>How many ticks after the Finale starts 03_finale shows.</summary>
        public int FinaleShotTicks => finaleShotTicks;

        /// <summary>The tick 04_super_bot uses the Super Shooter at.</summary>
        public int SuperBotUseTick => superBotUseTick;

        /// <summary>The level palette's Color the Super Shooter removes.</summary>
        public int SuperBotColor => superBotColor;

        /// <summary>Seconds into the Super bot flight 04_super_bot shows.</summary>
        public float SuperBotShotSeconds => superBotShotSeconds;

        /// <summary>The level the map is centred on; the current level shows the map as a player sees it on opening.</summary>
        public int MapScrollLevel => mapScrollLevel;

        /// <summary>Every invalid value, as text; empty when valid.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            RequireAtLeast(errors, nameof(portfolioLevel), portfolioLevel, 1);
            RequireAtLeast(errors, nameof(portfolioPolicyPercent), portfolioPolicyPercent, 1);
            if (portfolioPolicyPercent > MaxPercent)
            {
                errors.Add($"{nameof(portfolioPolicyPercent)} must be at most {MaxPercent} (is {portfolioPolicyPercent}).");
            }

            RequireAtLeast(errors, nameof(levelShotTick), levelShotTick, 1);
            RequireAtLeast(errors, nameof(finaleShotTicks), finaleShotTicks, 1);
            RequireAtLeast(errors, nameof(superBotUseTick), superBotUseTick, 1);
            RequireAtLeast(errors, nameof(superBotColor), superBotColor, 0);
            RequireAtLeast(errors, nameof(mapScrollLevel), mapScrollLevel, 1);
            if (!(superBotShotSeconds > 0f))
            {
                errors.Add($"{nameof(superBotShotSeconds)} must be above 0 (is {superBotShotSeconds}).");
            }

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

        private static void RequireAtLeast(List<string> errors, string field, int value, int least)
        {
            if (value < least)
            {
                errors.Add($"{field} must be {least} or above (is {value}).");
            }
        }
    }
}
