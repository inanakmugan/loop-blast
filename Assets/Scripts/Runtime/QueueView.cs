using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Draws the Queue from QueueState, one pooled Bot per entry (keyed by
    /// <see cref="QueueEntry.Id"/>). Normally the front row is bright, the row
    /// behind it dimmed and deeper rows hidden behind the booster bar; in Hand
    /// mode the area grows, every row is bright, entries pulse and the Queue
    /// scrolls. Hidden entries are the grey "?" Bot until revealed, connector
    /// bars join linked members, Shuffle moves lerp, a refused Hand pick shakes
    /// and an entry at 0 Ammo shrinks away with a puff when it vanishes (D40; it
    /// shows "0", or "?" while hidden, until then). Locked entries show the Lock
    /// sprite without Color or Ammo, never pulse, and when their Lock opens show
    /// their own Colour at once under the opening Lock effect. A Shooter Tube is its shown
    /// Bot, full size, in a dark pocket whose lower lip carries "x{n}" for the
    /// Shooters still inside; on TubeAdvanced the next Shooter rises and fades
    /// in, and once the last is out the pocket fades
    /// (D41, D49). Only the shown Bot of a Tube pulses in
    /// Hand mode. A Hammer (D56) is a hammer icon instead of a Bot, dimmed like
    /// one, swelling with the Hand-mode pulse, never tappable outside Hand mode.
    /// Launchability is the simulation's call.
    /// When a column advances, the entries that moved up slide from where they
    /// were drawn to their new row over QueueShiftSeconds (Module 22): an offset
    /// that eases to nothing, so scroll, shake and the Hand layout still apply.
    /// </summary>
    public sealed class QueueView
    {
        private readonly Transform root;
        private readonly ShotEffects effects;
        private readonly EffectsConfig config;
        private readonly object levelId;

        // Per entry id: the cell it was last laid out in (-1 before the first), its slide offset and the slide's clock.
        private int[] lastColumn = new int[0];
        private int[] lastRow = new int[0];
        private Vector2[] slideOffset = new Vector2[0];
        private ProgressTween[] slides = new ProgressTween[0];
        private readonly List<BotView> botPool = new List<BotView>();
        private readonly List<LinkConnectorView> barPool = new List<LinkConnectorView>();

        // Per entry id, created the first time that entry is drawn as a Tube.
        private readonly List<SleeveView> sleeves = new List<SleeveView>();

        // Per entry id, created the first time that entry is drawn as a Hammer (D56).
        private readonly List<SpriteRenderer> hammerIcons = new List<SpriteRenderer>();
        private readonly List<(int From, int To)> bars = new List<(int, int)>();
        private Palette palette;
        private int columnCount;
        private QueueState queue;
        private bool isHandMode;
        private float scrollOffset;
        private float pulseTime;
        private int shakeEntryId = -1;
        private float shakeElapsed;

        // Where the rows are drawn and cut off on this screen (Module 27); 9:16 until the first ApplyLayout.
        private ScreenLayout screen = ScreenLayout.Reference;

        // Per entry id.
        private Vector2[] shownPosition = new Vector2[0];
        private float[] shownDarken = new float[0];
        private bool[] isPresent = new bool[0];
        private bool[] isShown = new bool[0];
        private bool[] isLerping = new bool[0];
        private Vector2[] lerpFrom = new Vector2[0];
        private float[] lerpElapsed = new float[0];
        private float[] slideLeft = new float[0];
        private float[] fadeLeft = new float[0];

        /// <summary>True while the grown Hand-mode layout is showing.</summary>
        public bool IsHandMode => isHandMode;

        /// <summary>
        /// Creates an empty Queue view under <paramref name="parent"/>; its slides and
        /// Bot motions carry the level id of <paramref name="effects"/>, which also
        /// plays its Lock openings and removal puffs.
        /// </summary>
        public QueueView(Transform parent, ShotEffects effects)
        {
            this.effects = effects ?? throw new System.ArgumentNullException(nameof(effects));
            config = effects.Config;
            levelId = effects.LevelId;
            root = new GameObject("Queue").transform;
            root.SetParent(parent, false);
        }

        /// <summary>
        /// Assigns a pooled Bot to every Queue entry of <paramref name="level"/>,
        /// creating views only when the pool is too small. Nothing shows until
        /// <see cref="Reset"/>.
        /// </summary>
        public void Build(LevelData level)
        {
            palette = level.Palette;
            columnCount = level.Queue.ColumnCount;
            var count = level.Queue.Cells.Count;

            while (botPool.Count < count)
            {
                botPool.Add(new BotView(root, "QueueBot" + botPool.Count, config, levelId));
            }

            for (var i = 0; i < slides.Length; i++)
            {
                slides[i].Stop();
            }

            lastColumn = new int[count];
            lastRow = new int[count];
            slideOffset = new Vector2[count];
            slides = new ProgressTween[count];
            for (var i = 0; i < count; i++)
            {
                slides[i] = new ProgressTween(levelId, null, null);
            }

            for (var i = 0; i < botPool.Count; i++)
            {
                botPool[i].Hide();
            }

            shownPosition = new Vector2[count];
            shownDarken = new float[count];
            isPresent = new bool[count];
            isShown = new bool[count];
            isLerping = new bool[count];
            lerpFrom = new Vector2[count];
            lerpElapsed = new float[count];
            slideLeft = new float[count];
            fadeLeft = new float[count];
            for (var i = 0; i < sleeves.Count; i++)
            {
                HideSleeve(i);
            }

            for (var i = 0; i < hammerIcons.Count; i++)
            {
                HideHammerIcon(i);
            }
        }

        /// <summary>Shows <paramref name="state"/> from scratch: normal layout, no animation in progress.</summary>
        public void Reset(QueueState state)
        {
            isHandMode = false;
            scrollOffset = 0f;
            shakeEntryId = -1;
            for (var i = 0; i < isLerping.Length; i++)
            {
                isLerping[i] = false;
                slideLeft[i] = 0f;
                fadeLeft[i] = 0f;
            }

            // A removal vanish cut short by the restart leaves its Bot shrunk; put every Queue Bot back in shape.
            for (var i = 0; i < botPool.Count; i++)
            {
                botPool[i].ResetMotion();
            }

            StopShifts();
            for (var i = 0; i < lastColumn.Length; i++)
            {
                lastColumn[i] = -1;
                lastRow[i] = -1;
            }

            Refresh(state);
        }

        /// <summary>Re-reads <paramref name="state"/> after the Queue changed: entries, link bars and scroll range.</summary>
        public void Refresh(QueueState state)
        {
            queue = state;
            bars.Clear();
            var entries = state.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (!entry.LinkId.HasValue)
                {
                    continue;
                }

                var group = state.GroupOf(entry);
                if (group[0] != entry)
                {
                    continue;
                }

                for (var k = 0; k + 1 < group.Count; k++)
                {
                    bars.Add((group[k].Id, group[k + 1].Id));
                }
            }

            while (barPool.Count < bars.Count)
            {
                barPool.Add(new LinkConnectorView(root, "LinkConnector" + barPool.Count));
            }

            scrollOffset = QueueScroll.Clamp(scrollOffset, MaxScroll());
            StartShifts(entries);
            LayOut();
        }

        /// <summary>
        /// The screen changed (Module 27): rows are cut off and the Hand-mode area placed per
        /// <paramref name="layout"/>. A running slide would start from the old place, so it stops; the scroll is
        /// clamped to the new range. Changes nothing but the drawing.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            screen = layout;
            StopShifts();
            scrollOffset = QueueScroll.Clamp(scrollOffset, MaxScroll());
            LayOut();
        }

        /// <summary>Switches between the normal and the grown Hand-mode layout; the scroll starts at the front.</summary>
        public void SetHandMode(bool isHand)
        {
            isHandMode = isHand;
            scrollOffset = 0f;

            // The whole layout jumps to the other arrangement, so a slide in progress would start from the wrong place.
            StopShifts();
            LayOut();
        }

        // Every entry drawn last time that is now in an earlier row of the same column (its column advanced)
        // slides up from where it was drawn; a Shuffle lerp, which BeginShuffle started just before, moves it instead.
        private void StartShifts(IReadOnlyList<QueueEntry> entries)
        {
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var id = entry.Id;
                var hasMovedUp = lastColumn[id] == entry.Column && lastRow[id] >= 0 && entry.Row < lastRow[id];
                if (hasMovedUp && isShown[id] && !isLerping[id])
                {
                    slideOffset[id] = shownPosition[id] - CellCenter(entry.Column, entry.Row);
                    slides[id].Start(config.QueueShiftSeconds);
                }

                lastColumn[id] = entry.Column;
                lastRow[id] = entry.Row;
            }
        }

        private void StopShifts()
        {
            for (var i = 0; i < slides.Length; i++)
            {
                slides[i].Stop();
            }
        }

        /// <summary>Scrolls the Hand-mode Queue by <paramref name="delta"/> world units (positive moves rows up).</summary>
        public void Scroll(float delta)
        {
            if (!isHandMode || delta == 0f)
            {
                return;
            }

            scrollOffset = QueueScroll.Clamp(scrollOffset + delta, MaxScroll());
        }

        /// <summary>Starts the refusal shake of the entry at (column, row), if there is one.</summary>
        public void Shake(int column, int row)
        {
            var entry = queue?.EntryAt(column, row);
            if (entry != null)
            {
                shakeEntryId = entry.Id;
                shakeElapsed = 0f;
            }
        }

        /// <summary>Starts the lerp of every entry Shuffle moved, from its old cell to its new one.</summary>
        public void BeginShuffle(IReadOnlyList<ShuffleMove> moves)
        {
            for (var i = 0; i < moves.Count; i++)
            {
                var move = moves[i];
                if (move.FromColumn == move.ToColumn && move.FromRow == move.ToRow)
                {
                    continue;
                }

                isLerping[move.EntryId] = true;
                lerpElapsed[move.EntryId] = 0f;
                lerpFrom[move.EntryId] = CellCenter(move.FromColumn, move.FromRow);
            }
        }

        /// <summary>
        /// A Queue entry vanished at 0 Ammo (ShooterRemoved, Super Shooter): its Bot
        /// shrinks away where it was last drawn, with a puff (Module 22); nothing
        /// for an entry that was off screen.
        /// </summary>
        public void VanishRemoved(int entryId)
        {
            if (entryId < 0 || entryId >= isShown.Length || !isShown[entryId])
            {
                return;
            }

            var bot = botPool[entryId];
            if (bot.BeginVanish())
            {
                bot.SetOutline(0f);
                effects.Puff(shownPosition[entryId], Layout.QueueBotSize);
            }
        }

        /// <summary>
        /// LockOpened: the Lock over the entry punches, opens its shackle and fades
        /// (Module 22) while the Bot under it already shows its Color and Ammo. Not
        /// in Hand mode, whose layers leave no room above the Bots; there the Lock just goes.
        /// </summary>
        public void OpenLock(int entryId)
        {
            if (!isHandMode && entryId >= 0 && entryId < isShown.Length && isShown[entryId])
            {
                effects.OpenLock(shownPosition[entryId], Layout.QueueBotSize);
            }
        }

        /// <summary>
        /// TubeAdvanced: the Tube's newly shown Shooter rises out of its pocket with a small
        /// overshoot and fades in over TubeRiseSeconds. When <paramref name="remainingInside"/>
        /// is 0 the sleeve, count and strip then fade out over <see cref="EffectsConfig.TubeFadeSeconds"/>.
        /// </summary>
        public void BeginTubeSlide(int entryId, int remainingInside)
        {
            if (entryId >= 0 && entryId < slideLeft.Length)
            {
                slideLeft[entryId] = config.TubeRiseSeconds;
                fadeLeft[entryId] = remainingInside == 0 ? config.TubeFadeSeconds : 0f;
            }
        }

        /// <summary>Where the front cell of <paramref name="column"/> is drawn now (a Key's landing point).</summary>
        public Vector2 FrontCellCenter(int column) => CellCenter(column, 0);

        /// <summary>Advances the lerps, shake, flashes and pulse by <paramref name="deltaSeconds"/> and re-lays the Queue out.</summary>
        public void Animate(float deltaSeconds)
        {
            if (queue == null)
            {
                return;
            }

            pulseTime += deltaSeconds;
            for (var i = 0; i < isLerping.Length; i++)
            {
                if (isLerping[i])
                {
                    lerpElapsed[i] += deltaSeconds;
                    isLerping[i] = lerpElapsed[i] < config.ShuffleLerpSeconds;
                }

                // The emptied sleeve fades only after the last Shooter has slid out of it.
                if (slideLeft[i] > 0f)
                {
                    slideLeft[i] -= deltaSeconds;
                }
                else if (fadeLeft[i] > 0f)
                {
                    fadeLeft[i] -= deltaSeconds;
                }
            }

            if (shakeEntryId >= 0)
            {
                shakeElapsed += deltaSeconds;
                if (shakeElapsed >= config.RejectShakeSeconds)
                {
                    shakeEntryId = -1;
                }
            }

            LayOut();
        }

        /// <summary>
        /// The column whose front cell contains <paramref name="worldPoint"/>, or
        /// null. Only the front row is tappable outside Hand mode (MECHANICS 5).
        /// </summary>
        public int? HitTest(Vector2 worldPoint)
        {
            if (queue == null || isHandMode)
            {
                return null;
            }

            var half = Layout.QueueBotSize / 2f;
            for (var column = 0; column < columnCount; column++)
            {
                // A Hammer front leaves by itself (D56); a tap on it does nothing.
                if (queue.Front(column) == null || queue.Front(column).IsHammer)
                {
                    continue;
                }

                var center = screen.QueueCellCenter(column, 0, columnCount);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return column;
                }
            }

            return null;
        }

        /// <summary>
        /// In Hand mode, the visible entry under <paramref name="worldPoint"/>, or null (D29: any depth, and the
        /// peek row too); a point on the booster strip, which covers the peek row's lower part, picks nothing.
        /// </summary>
        public QueueEntry HitTestEntry(Vector2 worldPoint)
        {
            if (queue == null || !isHandMode || worldPoint.y < screen.HandVisibleBottomY)
            {
                return null;
            }

            var half = Layout.QueueBotSize / 2f;
            var entries = queue.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (!isShown[entry.Id])
                {
                    continue;
                }

                var center = screen.HandCellCenter(entry.Column, entry.Row, columnCount, scrollOffset);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return entry;
                }
            }

            return null;
        }

        private float MaxScroll()
        {
            if (queue == null)
            {
                return 0f;
            }

            var deepest = 0;
            for (var column = 0; column < queue.ColumnCount; column++)
            {
                deepest = Mathf.Max(deepest, queue.RowCount(column));
            }

            // The deepest row scrolls up to the last full row's place, above the peek row.
            return QueueScroll.MaxOffset(deepest, Layout.QueueRowPitch, screen.HandFrontRowY - screen.HandBottomRowY);
        }

        private Vector2 CellCenter(int column, int row) => isHandMode
            ? screen.HandCellCenter(column, row, columnCount, scrollOffset)
            : screen.QueueCellCenter(column, row, columnCount);

        private void LayOut()
        {
            if (queue == null)
            {
                return;
            }

            for (var i = 0; i < isPresent.Length; i++)
            {
                isPresent[i] = false;
            }

            var pulse = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * pulseTime / config.HandPulsePeriodSeconds);
            var outlineAlpha = Mathf.Lerp(Layout.HandOutlineMinAlpha, 1f, pulse);
            var entries = queue.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var id = entry.Id;
                isPresent[id] = true;
                var position = CellCenter(entry.Column, entry.Row);
                // The peek row is drawn in both modes; the booster strip, drawn above every Queue layer, covers its lower part.
                var isVisible = isHandMode
                    ? QueueScroll.IsVisible(position.y, screen.HandFrontRowY, screen.HandPeekRowY)
                    : position.y >= screen.NormalQueueBottomY;

                if (isLerping[id])
                {
                    var t = Mathf.SmoothStep(0f, 1f, lerpElapsed[id] / config.ShuffleLerpSeconds);
                    position = Vector2.Lerp(lerpFrom[id], position, t);
                }
                else if (slides[id].IsRunning)
                {
                    position += slideOffset[id] * EffectCurves.SlideRemaining(slides[id].Value);
                }

                if (id == shakeEntryId)
                {
                    var t = shakeElapsed / config.RejectShakeSeconds;
                    position.x += Mathf.Sin(t * Layout.RejectShakeCycles * 2f * Mathf.PI) * Layout.RejectShakeAmplitude * (1f - t);
                }

                var bot = botPool[id];
                isShown[id] = isVisible;
                if (!isVisible)
                {
                    bot.Hide();
                    HideSleeve(id);
                    HideHammerIcon(id);
                    continue;
                }

                // Back rows are drawn opaque and mixed toward the background; alpha is only for the Tube fades.
                const float alpha = 1f;
                var darken = isHandMode || entry.Row == 0 ? 0f : Layout.QueueBackRowDarken;
                shownPosition[id] = position;
                shownDarken[id] = darken;

                // D56: a Hammer is its icon, dimmed behind the front row like a Bot; in Hand mode it can be picked
                // anywhere, so it pulses by swelling (it has no silhouette outline).
                if (entry.IsHammer)
                {
                    bot.Hide();
                    HideSleeve(id);
                    ShowHammerIcon(id, position, darken, isHandMode ? 1f + Layout.HammerHandPulseScale * pulse : 1f);
                    continue;
                }

                HideHammerIcon(id);
                var shooter = entry.Shooter;
                var size = Layout.QueueBotSize;
                bot.SetHandLayer(isHandMode);

                // A Tube, or a Tube whose last Shooter is still sliding out or whose sleeve is fading (Module 18).
                if (entry.IsTube || slideLeft[id] > 0f || fadeLeft[id] > 0f)
                {
                    // 1 while the Tube still holds Shooters or the last one slides out, then down to 0 over the fade.
                    var sleeveLevel = entry.IsTube || slideLeft[id] > 0f ? 1f : Mathf.Clamp01(fadeLeft[id] / config.TubeFadeSeconds);
                    ShowSleeve(id, position, alpha * sleeveLevel, darken, entry.IsTube ? entry.InsideCount : -1);

                    // The next Shooter rises out of the pocket and fades in; the sleeve is behind it, so nothing clips it.
                    var botPosition = position;
                    var botAlpha = alpha;
                    if (slideLeft[id] > 0f)
                    {
                        // Up from below its place, a little past it, and back (Module 22); fading in as it rises.
                        var progress = 1f - slideLeft[id] / config.TubeRiseSeconds;
                        botPosition.y += EffectCurves.RiseOffset(progress, size * Layout.TubeSlideStartFraction, size * config.TubeRiseOvershoot);
                        botAlpha *= EffectCurves.EaseOut(progress);
                    }

                    bot.ShowQueueCell(botPosition, SpriteLibrary.ParseHex(palette[shooter.Color].Hex), entry.Ammo, false, botAlpha, darken, size);
                }
                else
                {
                    HideSleeve(id);
                    if (entry.IsLocked)
                    {
                        bot.ShowLockedCell(position, alpha, darken, size);
                    }
                    else
                    {
                        bot.ShowQueueCell(
                            position,
                            SpriteLibrary.ParseHex(palette[shooter.Color].Hex),
                            entry.Ammo,
                            !entry.IsRevealed,
                            alpha,
                            darken,
                            size);
                    }
                }

                // Locked entries cannot be picked (D29), so they do not pulse.
                bot.SetOutline(isHandMode && !entry.IsLocked ? outlineAlpha : 0f);

                // A removal vanish of an entry still listed this frame keeps shrinking.
                if (bot.IsVanishing)
                {
                    bot.RefreshMotion();
                }
            }

            for (var id = 0; id < isPresent.Length; id++)
            {
                if (isPresent[id])
                {
                    continue;
                }

                HideSleeve(id);
                HideHammerIcon(id);

                // isShown keeps its last value for an entry that left: the
                // simulation reports a vanish (ShooterRemoved) after the launch or
                // Shuffle event that already re-laid the Queue out without it, and
                // VanishRemoved needs to know it was on screen. A vanishing Bot
                // shrinks where it was and hides itself at the end.
                if (botPool[id].IsVanishing)
                {
                    botPool[id].RefreshMotion();
                }
                else
                {
                    botPool[id].Hide();
                }
            }

            LayOutBars();
        }

        // A Tube's pocket behind its shown Bot (a dark rounded rectangle with a lighter rim, as in the reference)
        // and the "x{n}" count on a light pill over its lower edge, all mixed toward the background in a back row.
        // Created for this entry on first use. insideCount -1 keeps the last count (an emptied Tube fading out);
        // the text is rewritten only when it changes.
        private void ShowSleeve(int id, Vector2 position, float alpha, float darken, int insideCount)
        {
            while (sleeves.Count <= id)
            {
                sleeves.Add(new SleeveView(root, sleeves.Count));
            }

            var view = sleeves[id];
            var rimOrder = isHandMode ? Layout.Sorting.HandTubePocketRim : Layout.Sorting.TubePocketRim;
            var pocketOrder = isHandMode ? Layout.Sorting.HandTubePocket : Layout.Sorting.TubePocket;
            var labelRimOrder = isHandMode ? Layout.Sorting.HandTubeLabelRim : Layout.Sorting.TubeLabelRim;
            var labelOrder = isHandMode ? Layout.Sorting.HandTubeLabel : Layout.Sorting.TubeLabel;
            var textOrder = isHandMode ? Layout.Sorting.HandTubeCount : Layout.Sorting.TubeCount;

            // The pocket: a little wider than the Bot, from just above its centre to below its cell, so its lower
            // lip shows under the Bot's treads and carries the count.
            var size = Layout.QueueBotSize;
            var width = size * Layout.TubePocketWidthFraction;
            var top = position.y + size * Layout.TubePocketTopFraction;
            var bottom = position.y - size * 0.5f - Layout.TubePocketDrop;
            var center = new Vector2(position.x, (top + bottom) * 0.5f);
            var inset = 2f * Layout.TubePocketRimWidth;
            view.Rim.transform.localPosition = center;
            SpriteLibrary.SetRoundedRect(view.Rim, new Vector2(width, top - bottom), Layout.TubePocketCornerRadius);
            Paint(view.Rim, Layout.TubePocketRimColor, alpha, darken, rimOrder);
            view.Pocket.transform.localPosition = center;
            SpriteLibrary.SetRoundedRect(
                view.Pocket, new Vector2(width - inset, top - bottom - inset), Mathf.Max(0f, Layout.TubePocketCornerRadius - Layout.TubePocketRimWidth));
            Paint(view.Pocket, Layout.TubePocketColor, alpha, darken, pocketOrder);

            // The count on a light pill over the pocket's lower edge, so it reads at a glance.
            var labelCenter = new Vector2(position.x, bottom + Layout.TubeLabelLift);
            var labelSize = new Vector2(Layout.TubeLabelWidth, Layout.TubeLabelHeight);
            var labelInset = 2f * Layout.TubeLabelRimWidth;
            view.LabelRim.transform.localPosition = labelCenter;
            SpriteLibrary.SetRoundedRect(view.LabelRim, labelSize, Layout.TubeLabelHeight * 0.5f);
            Paint(view.LabelRim, Layout.TubeLabelRimColor, alpha, darken, labelRimOrder);
            view.Label.transform.localPosition = labelCenter;
            SpriteLibrary.SetRoundedRect(view.Label, labelSize - new Vector2(labelInset, labelInset), (Layout.TubeLabelHeight - labelInset) * 0.5f);
            Paint(view.Label, Layout.TubeLabelColor, alpha, darken, labelOrder);

            if (insideCount >= 0 && view.ShownCount != insideCount)
            {
                view.ShownCount = insideCount;
                view.Count.SetText("x{0}", insideCount);
            }

            view.Count.color = BotView.Darkened(Layout.TubeLabelTextColor, darken, alpha);
            view.Count.sortingOrder = textOrder;
            view.Count.transform.localPosition = labelCenter;
            if (!view.Count.gameObject.activeSelf)
            {
                view.Count.gameObject.SetActive(true);
            }
        }

        // A Hammer's icon (D56, hammer.png, drawn tilted) in its cell at HammerIconFraction of a Bot, mixed toward the background
        // in a back row; created for this entry on first use.
        private void ShowHammerIcon(int id, Vector2 position, float darken, float scale)
        {
            while (hammerIcons.Count <= id)
            {
                var icon = SpriteLibrary.MakeSprite(root, "QueueHammer" + hammerIcons.Count, SpriteLibrary.Art.Hammer,Color.white, Layout.Sorting.QueueHammer);
                icon.gameObject.SetActive(false);
                hammerIcons.Add(icon);
            }

            var view = hammerIcons[id];
            view.transform.localPosition = position;
            view.transform.localRotation = Quaternion.Euler(0f, 0f, Layout.HammerIconTiltDegrees);
            view.transform.localScale = SpriteLibrary.FitInside(view.sprite, Layout.QueueBotSize * Layout.HammerIconFraction * scale);
            Paint(view, Color.white, 1f, darken, isHandMode ? Layout.Sorting.HandQueueHammer : Layout.Sorting.QueueHammer);
        }

        private void HideHammerIcon(int id)
        {
            if (id < hammerIcons.Count && hammerIcons[id].gameObject.activeSelf)
            {
                hammerIcons[id].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Where the Hammer of entry <paramref name="entryId"/> was last drawn and how
        /// big, for its flight (HammerLaunched comes before the Queue re-lays out);
        /// its last cell when it was off screen.
        /// </summary>
        public Vector2 HammerStart(int entryId, out float size)
        {
            size = Layout.QueueBotSize * Layout.HammerIconFraction;
            if (entryId >= 0 && entryId < isShown.Length && isShown[entryId])
            {
                return shownPosition[entryId];
            }

            return entryId >= 0 && entryId < lastColumn.Length && lastColumn[entryId] >= 0
                ? CellCenter(lastColumn[entryId], Mathf.Max(0, lastRow[entryId]))
                : CellCenter(0, 0);
        }

        private static void Paint(SpriteRenderer renderer, Color color, float alpha, float darken, int sortingOrder)
        {
            renderer.color = BotView.Darkened(color, darken, alpha);
            renderer.sortingOrder = sortingOrder;
            if (!renderer.gameObject.activeSelf)
            {
                renderer.gameObject.SetActive(true);
            }
        }

        private void HideSleeve(int id)
        {
            if (id < sleeves.Count)
            {
                sleeves[id].Hide();
            }
        }

        // One Tube's pocket: its rim, its dark inside, the label pill and its count.
        private sealed class SleeveView
        {
            public readonly SpriteRenderer Rim;
            public readonly SpriteRenderer Pocket;
            public readonly SpriteRenderer LabelRim;
            public readonly SpriteRenderer Label;
            public readonly TextMeshPro Count;
            public int ShownCount = -1;

            public SleeveView(Transform parent, int index)
            {
                Rim = SpriteLibrary.MakeRounded(parent, "TubePocketRim" + index, Layout.TubePocketRimColor, Layout.Sorting.TubePocketRim);
                Pocket = SpriteLibrary.MakeRounded(parent, "TubePocket" + index, Layout.TubePocketColor, Layout.Sorting.TubePocket);
                LabelRim = SpriteLibrary.MakeRounded(parent, "TubeLabelRim" + index, Layout.TubeLabelRimColor, Layout.Sorting.TubeLabelRim);
                Label = SpriteLibrary.MakeRounded(parent, "TubeLabel" + index, Layout.TubeLabelColor, Layout.Sorting.TubeLabel);
                Count = SpriteLibrary.MakeNumberText(parent, "TubeCount" + index, Layout.TubeLabelFontSize, Layout.Sorting.TubeCount);
                Hide();
            }

            public void Hide()
            {
                SetActive(Rim.gameObject, false);
                SetActive(Pocket.gameObject, false);
                SetActive(LabelRim.gameObject, false);
                SetActive(Label.gameObject, false);
                SetActive(Count.gameObject, false);
            }

            private static void SetActive(GameObject go, bool isActive)
            {
                if (go.activeSelf != isActive)
                {
                    go.SetActive(isActive);
                }
            }
        }

        private void LayOutBars()
        {
            var bodyHalf = Layout.QueueBotSize * Layout.BotSpriteScale * SpriteLibrary.Art.BotBodyWidthFraction * 0.5f;
            for (var i = 0; i < barPool.Count; i++)
            {
                var bar = barPool[i];
                if (i >= bars.Count || !isShown[bars[i].From] || !isShown[bars[i].To])
                {
                    bar.Hide();
                    continue;
                }

                var darken = Mathf.Max(shownDarken[bars[i].From], shownDarken[bars[i].To]);
                bar.Show(shownPosition[bars[i].From], shownPosition[bars[i].To], bodyHalf, darken, isHandMode);
            }
        }
    }
}
