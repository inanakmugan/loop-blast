using LoopBlast.Core;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// World-space HUD text: "Level N" (the display font since Module 42) and the tray counter "free/total"
    /// under the gate. The Finale has no label; the faster track shows it, as
    /// in the reference.
    /// </summary>
    public sealed class HudView
    {
        private readonly TextMeshPro levelLabel;
        private readonly TextMeshPro trayCounter;
        private readonly EffectsConfig config;
        private readonly ProgressTween counterPunch;
        private int shownFreeTrays = -1;
        private int shownTrayCount = -1;

        /// <summary>
        /// Creates the HUD under <paramref name="parent"/>; the tray counter sits at
        /// <paramref name="trayCounterAnchor"/>, and its punch carries <paramref name="levelId"/>. Module 42 (D76): "Level N"
        /// in the kit's display font (outline and shadow) at <paramref name="titleFontSize"/>.
        /// </summary>
        public HudView(Transform parent, Vector2 trayCounterAnchor, EffectsConfig config, object levelId, SpriteLibrary sprites, float titleFontSize)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            counterPunch = new ProgressTween(levelId, ApplyPunch, ApplyPunch);
            var root = new GameObject("Hud").transform;
            root.SetParent(parent, false);

            levelLabel = sprites.MakeDisplayText(root, "LevelLabel", titleFontSize, Layout.Sorting.Hud);
            levelLabel.transform.localPosition = Layout.LevelLabelPosition;

            trayCounter = sprites.MakeNumberText(root, "TrayCounter", Layout.GateCounterFontSize, Layout.Sorting.Hud);
            trayCounter.fontStyle = FontStyles.Bold;
            trayCounter.transform.localPosition = trayCounterAnchor;
        }

        /// <summary>Colours "Level N" (Module 42: white, or the map's tier label colour on Hard and Very Hard levels).</summary>
        public void SetLabelColor(Color color) => levelLabel.color = color;

        /// <summary>Test hook (Module 42): the "Level N" text.</summary>
        internal TextMeshPro LevelLabelText => levelLabel;

        /// <summary>World centre of the free Tray counter (a tutorial step's TrayCounter target, Module 35).</summary>
        public Vector2 TrayCounterCenter => trayCounter.transform.position;

        /// <summary>Shows "Level N" for <paramref name="level"/>, N from the trailing digits of its Id, else its Name.</summary>
        public void SetLevel(LevelData level) => levelLabel.SetText(LevelLabel(level.Id, level.Name));

        /// <summary>
        /// Moves "Level N" with the title row of <paramref name="layout"/>, so it stays on the top safe edge
        /// (Module 27). The tray counter belongs to the Gate, in the board block, and stays.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            Vector3 position = Layout.LevelLabelPosition + layout.TitleRowOffset;
            if (levelLabel.transform.localPosition != position)
            {
                levelLabel.transform.localPosition = position;
            }
        }

        /// <summary>
        /// Updates the tray counter, holding back <paramref name="pendingAddedTrays"/>
        /// Trays whose Add Tray flight has not landed yet (Module 22, view only);
        /// rewrites the text only when a value changed.
        /// </summary>
        public void RefreshTrays(SimState state, int pendingAddedTrays)
        {
            var (free, total) = PendingTrays.Shown(state.FreeTrays, state.TrayCount, pendingAddedTrays);
            if (free == shownFreeTrays && total == shownTrayCount)
            {
                return;
            }

            shownFreeTrays = free;
            shownTrayCount = total;
            trayCounter.SetText("{0}/{1}", shownFreeTrays, shownTrayCount);
        }

        /// <summary>An Add Tray flight landed: the counter swells and settles.</summary>
        public void PunchTrays() => counterPunch.Start(config.TrayCounterPunchSeconds);

        /// <summary>Ends a running punch at once (restart).</summary>
        public void ResetEffects()
        {
            counterPunch.Stop();
            ApplyPunch();
        }

        private void ApplyPunch()
        {
            var scale = counterPunch.IsRunning ? EffectCurves.Punch(counterPunch.Elapsed, counterPunch.Seconds, config.TrayCounterPunch) : 1f;
            trayCounter.transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// "Level N" where N is the trailing digits of <paramref name="id"/> without
        /// leading zeros ("level_001" gives "Level 1"); <paramref name="name"/> when
        /// the id has no trailing digits, or the id itself when that name is empty.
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
                // Dev levels often have an empty name; the label must never be blank.
                return string.IsNullOrWhiteSpace(name) ? id ?? string.Empty : name;
            }

            var digits = id.Substring(start).TrimStart('0');
            return "Level " + (digits.Length == 0 ? "0" : digits);
        }
    }
}
