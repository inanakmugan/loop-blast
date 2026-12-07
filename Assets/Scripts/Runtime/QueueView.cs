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
    /// Which entries moved comes from QueueChanged.FirstMovedRow (R4); a Tube
    /// whose shown Shooter vanished flashes it before the next rises. Every
    /// object it draws is built in <see cref="Build"/> (R8).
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
        private readonly SpriteLibrary sprites;

        // Pools filled at Build (R8), one per Tube cell (sleeve and vanish ghost) and per Hammer (icon); reused
        // across levels. Per entry id the index into them, or -1.
        private readonly List<SleeveView> sleeves = new List<SleeveView>();
        private readonly List<BotView> ghosts = new List<BotView>();
        private readonly List<SpriteRenderer> hammerIcons = new List<SpriteRenderer>();
        private int[] tubeIndex = new int[0];
        private int[] hammerIndex = new int[0];

        // The link bars of the level, between consecutive members of each group in (column, row) order, by entry id;
        // fixed for the level because linked members never change column or order (R6).
        private readonly List<(int From, int To)> bars = new List<(int, int)>();
        private IReadOnlyList<Color> colors = new Color[0];
        private int columnCount;
        private QueueState queue;
        private bool isHandMode;
        private float scrollOffset;
        private float pulseTime;
        private int shakeEntryId = -1;
        private float shakeElapsed;
        private bool isHeld;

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

        // Per entry id: seconds the next Tube Shooter waits, hidden, while the vanish flash of the one before plays.
        private float[] riseDelay = new float[0];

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
            sprites = effects.Sprites;
            config = effects.Config;
            levelId = effects.LevelId;
            root = new GameObject("Queue").transform;
            root.SetParent(parent, false);
        }

        /// <summary>
        /// Assigns a pooled Bot to every Queue entry of <paramref name="level"/>,
        /// tinted from <paramref name="paletteColors"/> (R7), and builds every
        /// object the level's Queue can show (R8): a link bar per pair of
        /// consecutive group members, a sleeve and a vanish ghost per Tube and an
        /// icon per Hammer, creating views only when a pool is too small.
        /// Nothing shows until <see cref="Reset"/>.
        /// </summary>
        public void Build(LevelData level, IReadOnlyList<Color> paletteColors)
        {
            colors = paletteColors ?? throw new System.ArgumentNullException(nameof(paletteColors));
            columnCount = level.Queue.ColumnCount;
            var cells = level.Queue.Cells;
            var count = cells.Count;

            while (botPool.Count < count)
            {
                botPool.Add(new BotView(root, "QueueBot" + botPool.Count, config, levelId, sprites));
            }

            // Entry ids are layout cell indices (QueueState numbers its entries in Cells order).
            tubeIndex = new int[count];
            hammerIndex = new int[count];
            var tubes = 0;
            var hammers = 0;
            for (var i = 0; i < count; i++)
            {
                tubeIndex[i] = cells[i].IsTube ? tubes++ : -1;
                hammerIndex[i] = cells[i].IsHammer ? hammers++ : -1;
            }

            while (sleeves.Count < tubes)
            {
                sleeves.Add(new SleeveView(root, sleeves.Count, sprites));
                ghosts.Add(new BotView(root, "TubeVanishBot" + ghosts.Count, config, levelId, sprites));
            }

            while (hammerIcons.Count < hammers)
            {
                var icon = sprites.MakeSprite(root, "QueueHammer" + hammerIcons.Count, sprites.Art.Hammer, Color.white, Layout.Sorting.QueueHammer);
                icon.gameObject.SetActive(false);
                hammerIcons.Add(icon);
            }

            BuildBars(level.Queue);
            while (barPool.Count < bars.Count)
            {
                barPool.Add(new LinkConnectorView(root, "LinkConnector" + barPool.Count, sprites, config));
            }

            for (var i = 0; i < barPool.Count; i++)
            {
                barPool[i].Hide();
            }

            for (var i = 0; i < ghosts.Count; i++)
            {
                ghosts[i].ResetMotion();
                ghosts[i].Hide();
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
            riseDelay = new float[count];
            for (var i = 0; i < sleeves.Count; i++)
            {
                sleeves[i].Hide();
            }

            for (var i = 0; i < hammerIcons.Count; i++)
            {
                SetActive(hammerIcons[i].gameObject, false);
            }
        }

        // The bars between consecutive members of each link group, sorted by (column, row) as QueueState sorts a
        // group; entry ids are layout cell indices.
        private void BuildBars(QueueLayout layout)
        {
            bars.Clear();
            var members = new List<int>();
            foreach (var link in layout.Links)
            {
                members.Clear();
                var cells = layout.Cells;
                for (var i = 0; i < cells.Count; i++)
                {
                    if (cells[i].LinkId == link.Key)
                    {
                        members.Add(i);
                    }
                }

                // Cells are sorted by column, then row, so members already are.
                for (var k = 0; k + 1 < members.Count; k++)
                {
                    bars.Add((members[k], members[k + 1]));
                }
            }
        }

        /// <summary>Shows <paramref name="state"/> from scratch: normal layout, no animation in progress.</summary>
        public void Reset(QueueState state)
        {
            isHeld = false;
            isHandMode = false;
            scrollOffset = 0f;
            shakeEntryId = -1;
            for (var i = 0; i < isLerping.Length; i++)
            {
                isLerping[i] = false;
                slideLeft[i] = 0f;
                fadeLeft[i] = 0f;
                riseDelay[i] = 0f;
            }

            // A removal vanish cut short by the restart leaves its Bot shrunk; put every Queue Bot back in shape.
            for (var i = 0; i < botPool.Count; i++)
            {
                botPool[i].ResetMotion();
            }

            for (var i = 0; i < ghosts.Count; i++)
            {
                ghosts[i].ResetMotion();
                ghosts[i].Hide();
            }

            StopShifts();
            for (var i = 0; i < lastColumn.Length; i++)
            {
                lastColumn[i] = -1;
                lastRow[i] = -1;
            }

            Refresh(state);
        }

        /// <summary>
        /// Re-reads <paramref name="state"/> after the Queue changed: entries and scroll range. It allocates
        /// nothing (R6); which entries slide comes from the event (<see cref="Shift"/>), never from comparing rows.
        /// </summary>
        public void Refresh(QueueState state)
        {
            queue = state;
            scrollOffset = QueueScroll.Clamp(scrollOffset, MaxScroll());
            LayOut();
        }

        /// <summary>
        /// QueueChanged (R4): every entry of <paramref name="column"/> now at <paramref name="firstMovedRow"/> or
        /// behind it moved up, so each one on screen slides from where it was drawn to its new row over
        /// QueueShiftSeconds; an entry in a Shuffle lerp keeps its lerp. Call with the event, before
        /// <see cref="Refresh"/> draws the new rows.
        /// </summary>
        public void Shift(QueueState state, int column, int firstMovedRow)
        {
            var entries = state.Column(column);
            for (var row = firstMovedRow; row < entries.Count; row++)
            {
                var id = entries[row].Id;
                if (QueueSlides.Moves(row, firstMovedRow, isShown[id], isLerping[id]))
                {
                    slideOffset[id] = QueueSlides.Offset(shownPosition[id], CellCenter(column, row));
                    slides[id].Start(config.QueueShiftSeconds);
                }
            }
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

        /// <summary>
        /// TubeAdvanced after the shown Shooter vanished at 0 Ammo (R4, Module 30): its Bot, in
        /// <paramref name="vanishedColor"/> with "0", shrinks away with a puff where the Tube was drawn, and only
        /// then does the next Shooter rise (<see cref="BeginTubeSlide"/>). Off screen it just rises.
        /// </summary>
        public void BeginTubeVanish(int entryId, ColorId vanishedColor, int remainingInside)
        {
            BeginTubeSlide(entryId, remainingInside);
            if (entryId < 0 || entryId >= isShown.Length || !isShown[entryId] || tubeIndex[entryId] < 0)
            {
                return;
            }

            var ghost = ghosts[tubeIndex[entryId]];
            ghost.SetHandLayer(isHandMode);
            ghost.ShowQueueCell(shownPosition[entryId], colors[vanishedColor.Value], 0, false, 1f, shownDarken[entryId], Layout.QueueBotSize);
            if (ghost.BeginVanish())
            {
                effects.Puff(shownPosition[entryId], Layout.QueueBotSize);
                riseDelay[entryId] = config.VanishSeconds;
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

                // The next Tube Shooter rises once the vanish flash of the one before has played; the emptied sleeve
                // fades only after the last Shooter has slid out of it.
                if (riseDelay[i] > 0f)
                {
                    riseDelay[i] -= deltaSeconds;
                }
                else if (slideLeft[i] > 0f)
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

        /// <summary>
        /// Module 49: while held, the Queue keeps drawing what it last drew (the Super bot flight shows the state
        /// before the use until its exit); releasing re-lays it out from the current state at once.
        /// </summary>
        public void SetHeld(bool isHeldNow)
        {
            if (isHeld == isHeldNow)
            {
                return;
            }

            isHeld = isHeldNow;
            if (!isHeld)
            {
                LayOut();
            }
        }

        private void LayOut()
        {
            if (queue == null || isHeld)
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

                // Where it was last laid out: a Hammer's flight starts there when it left off screen.
                lastColumn[id] = entry.Column;
                lastRow[id] = entry.Row;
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
                    position.x += EffectCurves.ShakeOffset(shakeElapsed, config.RejectShakeSeconds, Layout.RejectShakeCycles, Layout.RejectShakeAmplitude);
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
                    // While a vanish flash plays (riseDelay), the rise waits at its start, fully transparent.
                    var botPosition = position;
                    var botAlpha = alpha;
                    if (slideLeft[id] > 0f)
                    {
                        // Up from below its place, a little past it, and back (Module 22); fading in as it rises.
                        var progress = 1f - slideLeft[id] / config.TubeRiseSeconds;
                        botPosition.y += EffectCurves.RiseOffset(progress, size * Layout.TubeSlideStartFraction, size * config.TubeRiseOvershoot);
                        botAlpha *= EffectCurves.EaseOut(progress);
                    }

                    bot.ShowQueueCell(botPosition, colors[shooter.Color.Value], entry.Ammo, false, botAlpha, darken, size);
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
                            colors[shooter.Color.Value],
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

            // A Tube's vanish flash keeps shrinking where it started and hides itself at the end.
            for (var i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i].IsVanishing)
                {
                    ghosts[i].RefreshMotion();
                }
            }

            LayOutBars();
        }

        // A Tube's pocket behind its shown Bot (a dark rounded rectangle with a lighter rim, as in the reference)
        // and the "x{n}" count on a light pill over its lower edge, all mixed toward the background in a back row.
        // Built for each Tube cell at Build (R8). insideCount -1 keeps the last count (an emptied Tube fading out);
        // the text is rewritten only when it changes.
        private void ShowSleeve(int id, Vector2 position, float alpha, float darken, int insideCount)
        {
            if (tubeIndex[id] < 0)
            {
                return;
            }

            var view = sleeves[tubeIndex[id]];
            var rimOrder = isHandMode ? Layout.Sorting.HandTubePocketRim : Layout.Sorting.TubePocketRim;
            var pocketOrder = isHandMode ? Layout.Sorting.HandTubePocket : Layout.Sorting.TubePocket;
            var labelRimOrder = isHandMode ? Layout.Sorting.HandTubeLabelRim : Layout.Sorting.TubeLabelRim;
            var labelOrder = isHandMode ? Layout.Sorting.HandTubeLabel : Layout.Sorting.TubeLabel;
            var textOrder = isHandMode ? Layout.Sorting.HandTubeCount : Layout.Sorting.TubeCount;

            PlaceTubeSleeve(view.Rim, view.Pocket, view.LabelRim, view.Label, view.Count.transform, position);
            Paint(view.Rim, Layout.TubePocketRimColor, alpha, darken, rimOrder);
            Paint(view.Pocket, Layout.TubePocketColor, alpha, darken, pocketOrder);
            Paint(view.LabelRim, Layout.TubeLabelRimColor, alpha, darken, labelRimOrder);
            Paint(view.Label, Layout.TubeLabelColor, alpha, darken, labelOrder);

            if (insideCount >= 0 && view.ShownCount != insideCount)
            {
                view.ShownCount = insideCount;
                view.Count.SetText("x{0}", insideCount);
            }

            view.Count.color = BotView.Darkened(Layout.TubeLabelTextColor, darken, alpha);
            view.Count.sortingOrder = textOrder;
            if (!view.Count.gameObject.activeSelf)
            {
                view.Count.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Places and sizes a Shooter Tube's pocket (rim and dark inside) and its label pill (rim, fill and the count's
        /// transform) for a Queue Bot centred at <paramref name="position"/>, in Queue units: the one rule the Queue and
        /// the Shooter Tube card (Module 35) share. Colours and sorting stay the caller's.
        /// </summary>
        public static void PlaceTubeSleeve(SpriteRenderer rim, SpriteRenderer pocket, SpriteRenderer labelRim, SpriteRenderer label,
            Transform count, Vector2 position)
        {
            // The pocket: a little wider than the Bot, from just above its centre to below its cell, so its lower
            // lip shows under the Bot's treads and carries the count.
            var size = Layout.QueueBotSize;
            var width = size * Layout.TubePocketWidthFraction;
            var top = position.y + size * Layout.TubePocketTopFraction;
            var bottom = position.y - size * 0.5f - Layout.TubePocketDrop;
            var center = new Vector2(position.x, (top + bottom) * 0.5f);
            var inset = 2f * Layout.TubePocketRimWidth;
            rim.transform.localPosition = center;
            SpriteLibrary.SetRoundedRect(rim, new Vector2(width, top - bottom), Layout.TubePocketCornerRadius);
            pocket.transform.localPosition = center;
            SpriteLibrary.SetRoundedRect(
                pocket, new Vector2(width - inset, top - bottom - inset), Mathf.Max(0f, Layout.TubePocketCornerRadius - Layout.TubePocketRimWidth));

            // The count on a light pill over the pocket's lower edge, so it reads at a glance.
            var labelCenter = new Vector2(position.x, bottom + Layout.TubeLabelLift);
            var labelSize = new Vector2(Layout.TubeLabelWidth, Layout.TubeLabelHeight);
            var labelInset = 2f * Layout.TubeLabelRimWidth;
            labelRim.transform.localPosition = labelCenter;
            SpriteLibrary.SetRoundedRect(labelRim, labelSize, Layout.TubeLabelHeight * 0.5f);
            label.transform.localPosition = labelCenter;
            SpriteLibrary.SetRoundedRect(label, labelSize - new Vector2(labelInset, labelInset), (Layout.TubeLabelHeight - labelInset) * 0.5f);
            count.localPosition = labelCenter;
        }

        // A Hammer's icon (D56, hammer.png, drawn tilted) in its cell at HammerIconFraction of a Bot, mixed toward the background
        // in a back row; built for each Hammer at Build (R8).
        private void ShowHammerIcon(int id, Vector2 position, float darken, float scale)
        {
            if (hammerIndex[id] < 0)
            {
                return;
            }

            var view = hammerIcons[hammerIndex[id]];
            view.transform.localPosition = position;
            view.transform.localRotation = Quaternion.Euler(0f, 0f, Layout.HammerIconTiltDegrees);
            view.transform.localScale = SpriteLibrary.FitInside(view.sprite, Layout.QueueBotSize * Layout.HammerIconFraction * scale);
            Paint(view, Color.white, 1f, darken, isHandMode ? Layout.Sorting.HandQueueHammer : Layout.Sorting.QueueHammer);
        }

        private void HideHammerIcon(int id)
        {
            if (hammerIndex[id] >= 0)
            {
                SetActive(hammerIcons[hammerIndex[id]].gameObject, false);
            }
        }

        private static void SetActive(GameObject go, bool isActive)
        {
            if (go.activeSelf != isActive)
            {
                go.SetActive(isActive);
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
            if (tubeIndex[id] >= 0)
            {
                sleeves[tubeIndex[id]].Hide();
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

            public SleeveView(Transform parent, int index, SpriteLibrary sprites)
            {
                Rim = sprites.MakeRounded(parent, "TubePocketRim" + index, Layout.TubePocketRimColor, Layout.Sorting.TubePocketRim);
                Pocket = sprites.MakeRounded(parent, "TubePocket" + index, Layout.TubePocketColor, Layout.Sorting.TubePocket);
                LabelRim = sprites.MakeRounded(parent, "TubeLabelRim" + index, Layout.TubeLabelRimColor, Layout.Sorting.TubeLabelRim);
                Label = sprites.MakeRounded(parent, "TubeLabel" + index, Layout.TubeLabelColor, Layout.Sorting.TubeLabel);
                Count = sprites.MakeNumberText(parent, "TubeCount" + index, Layout.TubeLabelFontSize, Layout.Sorting.TubeCount);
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
            var bodyHalf = LinkConnectorView.BodyHalf(Layout.QueueBotSize, sprites.Art.BotBodyWidthFraction);
            for (var i = 0; i < barPool.Count; i++)
            {
                var bar = barPool[i];
                // Both members still in the Queue and on screen (isShown keeps its value for an entry that left).
                if (i >= bars.Count || !isPresent[bars[i].From] || !isPresent[bars[i].To] || !isShown[bars[i].From] || !isShown[bars[i].To])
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
