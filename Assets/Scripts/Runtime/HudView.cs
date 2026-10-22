using LoopBlast.Core;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// World-space HUD text: "Level N", the tray counter "free/total" under the
    /// gate, and a "FINALE" label while the simulation is in Finale.
    /// </summary>
    public sealed class HudView
    {
        /// <summary>Text of the phase label in Finale.</summary>
        public const string FinaleLabel = "FINALE";

        private readonly TextMeshPro levelLabel;
        private readonly TextMeshPro trayCounter;
        private readonly TextMeshPro phaseLabel;
        private int shownFreeTrays = -1;
        private int shownTrayCount = -1;

        /// <summary>Creates the HUD under <paramref name="parent"/>; the tray counter sits at <paramref name="trayCounterAnchor"/>.</summary>
        public HudView(Transform parent, Vector2 trayCounterAnchor)
        {
            var root = new GameObject("Hud").transform;
            root.SetParent(parent, false);

            levelLabel = SpriteLibrary.MakeText(root, "LevelLabel", Layout.LevelLabelFontSize, Layout.Sorting.Hud);
            levelLabel.transform.localPosition = Layout.LevelLabelPosition;

            phaseLabel = SpriteLibrary.MakeText(root, "PhaseLabel", Layout.PhaseLabelFontSize, Layout.Sorting.Hud);
            phaseLabel.transform.localPosition = Layout.PhaseLabelPosition;
            phaseLabel.SetText(FinaleLabel);

            trayCounter = SpriteLibrary.MakeText(root, "TrayCounter", Layout.TrayCounterFontSize, Layout.Sorting.Hud);
            trayCounter.transform.localPosition = trayCounterAnchor;
        }

        /// <summary>Shows "Level N" for <paramref name="level"/>, N from the trailing digits of its Id, else its Name.</summary>
        public void SetLevel(LevelData level) => levelLabel.SetText(LevelLabel(level.Id, level.Name));

        /// <summary>Shows or hides the FINALE label.</summary>
        public void SetFinale(bool isFinale) => phaseLabel.gameObject.SetActive(isFinale);

        /// <summary>Updates the tray counter; rewrites the text only when a value changed.</summary>
        public void RefreshTrays(SimState state)
        {
            if (state.FreeTrays == shownFreeTrays && state.TrayCount == shownTrayCount)
            {
                return;
            }

            shownFreeTrays = state.FreeTrays;
            shownTrayCount = state.TrayCount;
            trayCounter.SetText("{0}/{1}", shownFreeTrays, shownTrayCount);
        }

        /// <summary>
        /// "Level N" where N is the trailing digits of <paramref name="id"/> without
        /// leading zeros ("level_001" gives "Level 1"); <paramref name="name"/> when
        /// the id has no trailing digits.
        /// </summary>
        public static string LevelLabel(string id, string name)
        {
            var start = id?.Length ?? 0;
            while (start > 0 && id[start - 1] >= '0' && id[start - 1] <= '9')
            {
                start--;
            }

            if (id == null || start == id.Length)
            {
                return name;
            }

            var digits = id.Substring(start).TrimStart('0');
            return "Level " + (digits.Length == 0 ? "0" : digits);
        }
    }
}
