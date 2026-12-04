using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Slots between the Conveyor and the Queue. Module 44 (D79): recessed dark wells (the toy kit's toy_slot, its
    /// face the Slot size), at the same size, pitch and row as before. While the Slots-full warning is on (Module 22) a
    /// red rounded rect the size of each well's face pulses over it (a tint would not read on the dark well), under the
    /// parked Bots. Parked Bots are drawn by BotView at <see cref="SlotAnchor"/>; this view only knows the frames.
    /// Module 33: the temporary Slot row a continue opens after "Out of space"
    /// (D25). Its cells are drawn over the lower part of the bottom track at
    /// UiConfig's scale and offset, toy_slot wells tinted apart from the normal Slots; Conveyor
    /// Bots pass under them while the row is open. Cells follow the simulation's
    /// events (opened, a Shooter moved in, one left, closed) by their simulation
    /// index, so a tap maps straight to LaunchFromTemporarySlot. An emptied cell
    /// stays a gap until the row closes, as in the simulation. Frames are pooled
    /// once per level (<see cref="EnsureTemporaryCells"/>): at most one per Shooter
    /// can be occupied at once.
    /// </summary>
    public sealed class SlotsView
    {
        private readonly Transform root;
        private readonly List<SpriteRenderer> frames = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> warnings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> temporaryFrames = new List<SpriteRenderer>();
        private readonly List<int> temporaryOccupants = new List<int>();
        private readonly EffectsConfig config;
        private readonly UiConfig uiConfig;
        private readonly SpriteLibrary sprites;
        private readonly ProgressTween pulse;
        private int slotCount;

        // Cells of the open temporary row, emptied ones included (the simulation's TemporaryRowLength); 0 while closed.
        private int temporaryLength;

        // Where the row is drawn on this screen (Module 27); 9:16 until the first ApplyLayout.
        private ScreenLayout screen = ScreenLayout.Reference;

        /// <summary>Creates an empty Slot row under <paramref name="parent"/>; its warning pulse carries <paramref name="levelId"/>.</summary>
        public SlotsView(Transform parent, EffectsConfig config, UiConfig uiConfig, object levelId, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.uiConfig = uiConfig != null ? uiConfig : throw new System.ArgumentNullException(nameof(uiConfig));
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            pulse = new ProgressTween(levelId, ApplyPulse, null);
            root = new GameObject("Slots").transform;
            root.SetParent(parent, false);
        }

        /// <summary>True while the Slots-full warning pulses.</summary>
        public bool IsWarning => pulse.IsRunning;

        /// <summary>Side length of a temporary row cell.</summary>
        public float TemporaryCellSize => Layout.SlotSize * uiConfig.TemporaryRowScale;

        /// <summary>Size of a Bot waiting in the temporary row.</summary>
        public float TemporaryBotSize => Layout.SlotBotSize * uiConfig.TemporaryRowScale;

        /// <summary>Test hook (Module 33 Play Mode test): temporary row cells drawn now.</summary>
        internal int TemporaryCellsShown
        {
            get
            {
                var count = 0;
                for (var i = 0; i < temporaryFrames.Count; i++)
                {
                    count += temporaryFrames[i].gameObject.activeSelf ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>Lays out <paramref name="count"/> frames, reusing existing ones, with the warning off and no temporary row.</summary>
        public void Build(int count)
        {
            slotCount = count;
            var size = new Vector2(Layout.SlotSize, Layout.SlotSize);
            while (frames.Count < count)
            {
                frames.Add(sprites.MakeToy(root, "Slot" + frames.Count, sprites.Kit.ToySlot, size, Vector2.zero, Layout.Sorting.Slots));
                var warning = sprites.MakeRounded(root, "SlotWarning" + warnings.Count, config.SlotWarnColor, Layout.Sorting.SlotWarning);
                SpriteLibrary.SetRoundedRect(warning, size, uiConfig.SlotWellCornerRadius);
                warning.gameObject.SetActive(false);
                warnings.Add(warning);
            }

            for (var i = 0; i < frames.Count; i++)
            {
                frames[i].gameObject.SetActive(i < count);
            }

            PlaceFrames();
            SetWarning(false);
            CloseTemporaryRow();
        }

        /// <summary>
        /// Pools <paramref name="capacity"/> temporary row frames (the level's Shooter count: no more can wait there at
        /// once). Called once per level from GameView.Build, never while the level plays.
        /// </summary>
        public void EnsureTemporaryCells(int capacity)
        {
            var size = TemporaryCellSize;
            while (temporaryFrames.Count < capacity)
            {
                var frame = sprites.MakeToy(root, "TemporarySlot" + temporaryFrames.Count, sprites.Kit.ToySlot, new Vector2(size, size), Vector2.zero,
                    Layout.Sorting.TemporaryRow);
                frame.color = uiConfig.TemporaryRowFrameColor;
                frame.gameObject.SetActive(false);
                temporaryFrames.Add(frame);
                temporaryOccupants.Add(-1);
            }
        }

        /// <summary>
        /// The screen changed (Module 27): the row moves to <paramref name="layout"/>'s Slot row. Parked Bots follow
        /// through <see cref="SlotAnchor"/>, taps through <see cref="HitTest"/>. Changes nothing but the drawing.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            screen = layout;
            PlaceFrames();
            PlaceTemporaryFrames();
        }

        /// <summary>Slots in the row (a tutorial SlotRow target spans them, Module 35).</summary>
        public int SlotCount => slotCount;

        /// <summary>World centre of Slot <paramref name="index"/>, where a parked Bot sits.</summary>
        public Vector2 SlotAnchor(int index) => screen.SlotCenter(index, slotCount);

        /// <summary>
        /// World centre of temporary row cell <paramref name="index"/>: cells sit at the Slot pitch times
        /// UiConfig's scale, centred, the pitch narrowing so a long row stays within the Slot row's width.
        /// </summary>
        public Vector2 TemporaryAnchor(int index)
        {
            var length = Mathf.Max(1, temporaryLength);
            var pitch = Layout.SlotPitch * uiConfig.TemporaryRowScale;
            var maxWidth = Layout.SlotPitch * Mathf.Max(1, slotCount);
            if (pitch * length > maxWidth)
            {
                pitch = maxWidth / length;
            }

            return new Vector2((index - (length - 1) / 2f) * pitch, screen.SlotRowY + uiConfig.TemporaryRowYOffset);
        }

        /// <summary>A continue moved Shooter <paramref name="shooterId"/> into temporary cell <paramref name="index"/> (ShooterMovedToTemporaryRow).</summary>
        public void MoveToTemporaryRow(int index, int shooterId)
        {
            if (index < 0)
            {
                return;
            }

            temporaryLength = Mathf.Max(temporaryLength, index + 1);
            if (index < temporaryFrames.Count)
            {
                temporaryOccupants[index] = shooterId;
                temporaryFrames[index].gameObject.SetActive(true);
            }

            PlaceTemporaryFrames();
        }

        /// <summary>The Shooter in temporary cell <paramref name="index"/> left (relaunched): the cell stays a gap.</summary>
        public void ClearTemporaryCell(int index)
        {
            if (index < 0 || index >= temporaryFrames.Count)
            {
                return;
            }

            temporaryOccupants[index] = -1;
            temporaryFrames[index].gameObject.SetActive(false);
        }

        /// <summary>Shooter <paramref name="shooterId"/> left the temporary row another way (removed or vanished by Super Shooter).</summary>
        public void ClearTemporaryShooter(int shooterId)
        {
            for (var i = 0; i < temporaryOccupants.Count; i++)
            {
                if (temporaryOccupants[i] == shooterId)
                {
                    ClearTemporaryCell(i);
                    return;
                }
            }
        }

        /// <summary>The row closed (TemporaryRowClosed, or a restart): every cell is gone.</summary>
        public void CloseTemporaryRow()
        {
            temporaryLength = 0;
            for (var i = 0; i < temporaryFrames.Count; i++)
            {
                temporaryOccupants[i] = -1;
                if (temporaryFrames[i].gameObject.activeSelf)
                {
                    temporaryFrames[i].gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Starts or stops the Slots-full pulse (MECHANICS section 7); stopped, no red shows over the wells.</summary>
        public void SetWarning(bool isActive)
        {
            if (isActive)
            {
                if (!pulse.IsRunning)
                {
                    pulse.StartLooping(config.SlotWarnPulseSeconds);
                    ApplyPulse();
                }

                return;
            }

            pulse.Stop();
            ShowWarning(0f);
        }

        /// <summary>The Slot whose frame contains <paramref name="worldPoint"/>, or null.</summary>
        public int? HitTest(Vector2 worldPoint)
        {
            var half = Layout.SlotSize / 2f;
            for (var i = 0; i < slotCount; i++)
            {
                var center = SlotAnchor(i);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return i;
                }
            }

            return null;
        }

        /// <summary>
        /// The temporary row cell whose area contains <paramref name="worldPoint"/>, or null. Emptied cells answer too:
        /// the simulation rejects a tap on them (TemporarySlotEmpty), and a cell past the frame pool still takes taps.
        /// </summary>
        public int? HitTestTemporary(Vector2 worldPoint)
        {
            var half = TemporaryCellSize / 2f;
            for (var i = 0; i < temporaryLength; i++)
            {
                var center = TemporaryAnchor(i);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return i;
                }
            }

            return null;
        }

        // Each well's face on its Slot, the warning over it (on a screen change and a Build, never per frame).
        private void PlaceFrames()
        {
            var size = new Vector2(Layout.SlotSize, Layout.SlotSize);
            for (var i = 0; i < slotCount && i < frames.Count; i++)
            {
                var anchor = SlotAnchor(i);
                SpriteLibrary.SetToyFace(frames[i], sprites.Kit.ToySlot, size, anchor);
                warnings[i].transform.localPosition = anchor;
            }
        }

        private void PlaceTemporaryFrames()
        {
            var size = new Vector2(TemporaryCellSize, TemporaryCellSize);
            for (var i = 0; i < temporaryLength && i < temporaryFrames.Count; i++)
            {
                SpriteLibrary.SetToyFace(temporaryFrames[i], sprites.Kit.ToySlot, size, TemporaryAnchor(i));
            }
        }

        // The warning's red over every shown well, its alpha following the pulse up to UiConfig's strongest alpha.
        private void ApplyPulse() =>
            ShowWarning(EffectCurves.PulseMix(pulse.Value, config.SlotWarnMinMix) * uiConfig.SlotWarnFillAlpha);

        // Alpha 0 hides the warnings.
        private void ShowWarning(float alpha)
        {
            var isShown = alpha > 0f;
            for (var i = 0; i < warnings.Count; i++)
            {
                var warning = warnings[i];
                var isActive = isShown && i < slotCount;
                if (warning.gameObject.activeSelf != isActive)
                {
                    warning.gameObject.SetActive(isActive);
                }

                if (isActive)
                {
                    var color = config.SlotWarnColor;
                    color.a = alpha;
                    warning.color = color;
                }
            }
        }

        /// <summary>Test hook (Module 44): the strongest alpha a Slot's warning shows now (0 while it is off).</summary>
        internal float WarningAlpha => warnings.Count > 0 && warnings[0].gameObject.activeSelf ? warnings[0].color.a : 0f;

        /// <summary>Test hook (Module 44): the well image of Slot <paramref name="index"/>.</summary>
        internal Sprite FrameSpriteOf(int index) => frames[index].sprite;
    }
}
