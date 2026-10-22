using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The root of the code-built view. Routes simulation events to the sub-view
    /// that owns them and refreshes the continuous parts (Bot positions, tray
    /// counter) from SimState once per frame. Holds no game rules.
    /// </summary>
    public sealed class GameView
    {
        private readonly Camera camera;
        private readonly Transform botRoot;
        private readonly List<BotView> bots = new List<BotView>();
        private Palette palette;
        private ConveyorPath path;
        private float botSize;
        private SimState state;

        /// <summary>The Board's cubes and flashes.</summary>
        public BoardRenderer Board { get; }

        /// <summary>The Conveyor band and gate.</summary>
        public ConveyorView Conveyor { get; }

        /// <summary>The Slot frames.</summary>
        public SlotsView Slots { get; }

        /// <summary>The Queue.</summary>
        public QueueView Queue { get; }

        /// <summary>Level label, tray counter and phase label.</summary>
        public HudView Hud { get; }

        /// <summary>The win and loss overlay.</summary>
        public OverlayView Overlay { get; }

        /// <summary>Creates every sub-view under <paramref name="parent"/>; nothing shows until <see cref="Build"/>.</summary>
        public GameView(Transform parent, Camera camera)
        {
            this.camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            Conveyor = new ConveyorView(parent);
            Board = new BoardRenderer(parent);
            Slots = new SlotsView(parent);
            Queue = new QueueView(parent);
            botRoot = new GameObject("Bots").transform;
            botRoot.SetParent(parent, false);
            Hud = new HudView(parent, Conveyor.TrayCounterAnchor);
            Overlay = new OverlayView(parent);
        }

        /// <summary>
        /// Sizes the pools for <paramref name="level"/>: one Cube per non-empty cell,
        /// one Queue Bot per Queue cell, and one launched Bot per Queue cell (the most
        /// Shooters a level can ever have). Call once per level, then
        /// <see cref="Rebuild"/>.
        /// </summary>
        public void Build(LevelData level)
        {
            palette = level.Palette;
            botSize = Layout.CellSize(level.Board.Width, level.Board.Height) * Layout.BotCells;
            Board.Build(level);
            Queue.Build(level);
            Hud.SetLevel(level);
            EnsureBots(level.Queue.Cells.Count);
        }

        /// <summary>
        /// Shows <paramref name="newState"/> from scratch: all Cubes it has, no
        /// launched Bots, its Queue, no warning, no Finale label, no overlay. Used at
        /// start and on restart; reuses every pooled object.
        /// </summary>
        public void Rebuild(SimState newState)
        {
            state = newState ?? throw new ArgumentNullException(nameof(newState));
            path = ConveyorPath.ForLevel(state.Lap);
            Board.ResetFrom(state.BoardView);
            for (var i = 0; i < bots.Count; i++)
            {
                bots[i].Hide();
            }

            Queue.Refresh(state.Queue);
            Slots.Build(state.SlotCount);
            Slots.SetWarning(state.SlotsFullWarningActive);
            Hud.SetFinale(state.Phase == SimPhase.Finale);
            Hud.RefreshTrays(state);
            Overlay.Hide();
        }

        /// <summary>Call first thing every frame: ends last frame's one-frame flashes.</summary>
        public void BeginFrame() => Board.ReleaseFlashes();

        /// <summary>Routes one event to the sub-view that shows it.</summary>
        public void Handle(SimEvent simEvent)
        {
            switch (simEvent)
            {
                case CubeDestroyed destroyed:
                    Board.DestroyCube(destroyed.Cell);
                    break;
                case ShooterLaunched _:
                case QueueAdvanced _:
                case ShooterRevealed _:
                    Queue.Refresh(state.Queue);
                    break;
                case SlotsFullWarning warning:
                    Slots.SetWarning(warning.Active);
                    break;
                case FinaleEntered _:
                    Hud.SetFinale(true);
                    break;
                case Won _:
                    Overlay.ShowWon(camera);
                    break;
                case Lost lost:
                    Overlay.ShowLost(camera, lost.Reason);
                    break;
            }
        }

        /// <summary>
        /// Places every launched Bot where the simulation has it, interpolated by
        /// <paramref name="alpha"/> of a tick, and updates the tray counter.
        /// </summary>
        public void RefreshContinuous(float alpha)
        {
            var shooters = state.Shooters;
            EnsureBots(shooters.Count);
            var lapOffset = alpha * state.Speed;
            var wrapLap = state.Phase == SimPhase.Finale;
            for (var i = 0; i < shooters.Count; i++)
            {
                bots[i].Apply(shooters[i], palette, path, Slots, lapOffset, wrapLap, botSize);
            }

            Hud.RefreshTrays(state);
        }

        private void EnsureBots(int count)
        {
            while (bots.Count < count)
            {
                bots.Add(new BotView(botRoot, "Bot" + bots.Count));
            }
        }
    }
}
