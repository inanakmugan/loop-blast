using LoopBlast.Core;
using LoopBlast.Meta;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// World-space HUD: "Level N" on its title plate and the tray counter "free/total" under the gate. The Finale has
    /// no label; the faster track shows it, as in the reference. Module 44 (D79): "Level N" in the display font, white
    /// on every tier, on the toy title plate of the level's tier (purple, Hard red, Very Hard magenta), centred at the
    /// top and moved with the title row; the plate widens through its slice when the label is long. The label is
    /// measured only when the level changes, never per frame.
    /// Module 50: a free play level shows a small "Free play" tag, white on a navy plate, beside the title plate on its
    /// right (the 9:16 gap under the plate is the Conveyor's top band), built once and hidden otherwise.
    /// </summary>
    public sealed class HudView
    {
        /// <summary>The tag of a free play level (Module 50).</summary>
        public const string FreePlayText = "Free play";

        private readonly TextMeshPro levelLabel;
        private readonly TextMeshPro trayCounter;
        private readonly SpriteRenderer plate;
        private readonly Transform freePlayTag;
        private readonly SpriteRenderer freePlayPlate;
        private readonly float freePlayWidth;
        private readonly UiKitSet kit;
        private readonly EffectsConfig config;
        private readonly UiConfig uiConfig;
        private readonly ProgressTween counterPunch;
        private int shownFreeTrays = -1;
        private int shownTrayCount = -1;
        private DifficultyTier tier = DifficultyTier.Normal;
        private float plateWidth;

        /// <summary>
        /// Creates the HUD under <paramref name="parent"/>; the tray counter sits at
        /// <paramref name="trayCounterAnchor"/>, and its punch carries <paramref name="levelId"/>. "Level N" and its plate
        /// take their sizes and place from <paramref name="uiConfig"/>.
        /// </summary>
        public HudView(Transform parent, Vector2 trayCounterAnchor, EffectsConfig config, object levelId, SpriteLibrary sprites, UiConfig uiConfig)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.uiConfig = uiConfig != null ? uiConfig : throw new System.ArgumentNullException(nameof(uiConfig));
            kit = sprites.Kit;
            counterPunch = new ProgressTween(levelId, ApplyPunch, ApplyPunch);
            var root = new GameObject("Hud").transform;
            root.SetParent(parent, false);
            Root = new GameObject("Title").transform;
            Root.SetParent(root, false);

            plateWidth = uiConfig.TitlePlateMinWidth;
            plate = sprites.MakeToy(Root, "TitlePlate", kit.ToyTitlePlateOf(tier), PlateFaceSize, uiConfig.TitlePlateCenter, Layout.Sorting.TitlePlate);
            levelLabel = sprites.MakeDisplayText(Root, "LevelLabel", uiConfig.LevelTitleFontSize, Layout.Sorting.TitleText);
            levelLabel.color = Layout.TextColor;
            levelLabel.transform.localPosition = uiConfig.TitlePlateCenter + new Vector2(0f, uiConfig.TitleLabelLift);

            // Module 50: measured once here; placed beside the plate whenever the plate's width changes.
            freePlayTag = new GameObject("FreePlayTag").transform;
            freePlayTag.SetParent(Root, false);
            var tagLabel = sprites.MakeDisplayText(freePlayTag, "Label", uiConfig.FreePlayTagFontSize, Layout.Sorting.TitleText);
            tagLabel.color = Layout.TextColor;
            tagLabel.SetText(FreePlayText);
            var textWidth = tagLabel.GetPreferredValues(FreePlayText).x;
            var fontSize = KitSlice.FitFontSize(uiConfig.FreePlayTagFontSize, textWidth, uiConfig.PillTextPadding, uiConfig.FreePlayTagMaxWidth,
                UiConfig.MinTextFontSize);
            if (fontSize < uiConfig.FreePlayTagFontSize)
            {
                tagLabel.fontSize = fontSize;
                textWidth = tagLabel.GetPreferredValues(FreePlayText).x;
            }

            freePlayWidth = KitSlice.PillWidth(textWidth, uiConfig.PillTextPadding, uiConfig.FreePlayTagPillHeight, uiConfig.FreePlayTagMaxWidth);
            freePlayPlate = sprites.MakePlate(freePlayTag, "Face", new Vector2(freePlayWidth, uiConfig.FreePlayTagPillHeight), Vector2.zero,
                Layout.Sorting.TitlePlate);
            freePlayTag.gameObject.SetActive(false);
            PlaceFreePlayTag();

            trayCounter = sprites.MakeNumberText(root, "TrayCounter", Layout.GateCounterFontSize, Layout.Sorting.Hud);
            trayCounter.fontStyle = FontStyles.Bold;
            trayCounter.transform.localPosition = trayCounterAnchor;
        }

        /// <summary>Test hook (Module 42): the "Level N" text.</summary>
        internal TextMeshPro LevelLabelText => levelLabel;

        /// <summary>Test hook (Module 44): the title plate.</summary>
        internal SpriteRenderer Plate => plate;

        /// <summary>The title row's root; it moves with the title row.</summary>
        private Transform Root { get; }

        /// <summary>Whether the "Free play" tag shows (Module 50).</summary>
        public bool IsFreePlayShown => freePlayTag.gameObject.activeSelf;

        /// <summary>The "Free play" tag's plate rect in the title row (Module 50; the fit checks read it).</summary>
        public Rect FreePlayTagRect
        {
            get
            {
                var center = (Vector2)freePlayTag.localPosition;
                var size = new Vector2(freePlayWidth, uiConfig.FreePlayTagPillHeight);
                return new Rect(center - size / 2f, size);
            }
        }

        /// <summary>The title plate's face rect in the title row (Module 50; the fit checks read it).</summary>
        public Rect PlateRect => new Rect(uiConfig.TitlePlateCenter - PlateFaceSize / 2f, PlateFaceSize);

        /// <summary>The tag's plate (Module 50).</summary>
        public SpriteRenderer FreePlayPlate => freePlayPlate;

        /// <summary>Shows or hides the "Free play" tag (Module 50); a campaign or development run hides it.</summary>
        public void SetFreePlay(bool isFreePlay)
        {
            if (freePlayTag.gameObject.activeSelf != isFreePlay)
            {
                freePlayTag.gameObject.SetActive(isFreePlay);
            }
        }

        /// <summary>The title plate's face size now (Module 44): its drawn height, as wide as the label needs.</summary>
        public Vector2 PlateFaceSize => new Vector2(plateWidth, uiConfig.TitlePlateFaceHeight);

        /// <summary>World centre of the free Tray counter (a tutorial step's TrayCounter target, Module 35).</summary>
        public Vector2 TrayCounterCenter => trayCounter.transform.position;

        /// <summary>Shows the title plate of <paramref name="levelTier"/> (D79); the text stays white.</summary>
        public void SetTier(DifficultyTier levelTier)
        {
            tier = levelTier;
            PlacePlate();
        }

        /// <summary>
        /// Shows "Level N" for <paramref name="level"/>, N from the trailing digits of its Id, else its Name, and widens
        /// the plate when the label needs it.
        /// </summary>
        public void SetLevel(LevelData level)
        {
            var label = LevelLabel(level.Id, level.Name);
            levelLabel.SetText(label);
            plateWidth = LevelTopLayout.PlateFaceWidth(levelLabel.GetPreferredValues(label).x, uiConfig.TitlePlateMinWidth, uiConfig.TitlePlatePadding);
            PlacePlate();
        }

        /// <summary>
        /// Moves the title plate and "Level N" with the title row of <paramref name="layout"/>, so they stay on the top
        /// safe edge (Module 27). The tray counter belongs to the Gate, in the board block, and stays.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            Vector3 position = layout.TitleRowOffset;
            if (Root.localPosition != position)
            {
                Root.localPosition = position;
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

        private void PlacePlate()
        {
            SpriteLibrary.SetToyFace(plate, kit.ToyTitlePlateOf(tier), PlateFaceSize, uiConfig.TitlePlateCenter);
            PlaceFreePlayTag();
        }

        // Module 50: right of the plate by the gap, centred on the plate's row.
        private void PlaceFreePlayTag()
        {
            if (freePlayTag == null)
            {
                return;
            }

            var x = uiConfig.TitlePlateCenter.x + plateWidth / 2f + uiConfig.FreePlayTagGap + freePlayWidth / 2f;
            freePlayTag.localPosition = new Vector3(x, uiConfig.TitlePlateCenter.y, 0f);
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
