using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.UI;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Super bot flight (Module 49, D84): one flight per Super Shooter use, built from the use's events only.
    /// GameView collects the Cubes the use removed (<see cref="BeginCollect"/>, <see cref="AddCell"/>) and starts the
    /// flight once the use tick's events are all routed (<see cref="Launch"/>). The gold bot then follows
    /// <see cref="SuperBotSweep"/>, fires each <see cref="SuperBotShot"/> at its fire time from where it is, and each
    /// Cube pops (Board.SweepCube) when its shot lands. Sounds: launch at the start; the super_shooter jet loop under the
    /// whole flight on its own source, faded by <see cref="SuperBotJet"/> (Module 50 device fixes: in over the launch, held
    /// through the sweep, out over the exit); shot and cube_pop through rate gates at the fixed pitch steps. Time is
    /// the flight's own clock, advanced by <see cref="Advance"/> and capped per frame, so a hidden tab or a lost focus
    /// resumes the flight where it was. View only: it never reads or changes the simulation. Every object is made
    /// when the Game scene starts; nothing is created during a flight.
    /// </summary>
    public sealed class SuperBotView
    {
        private readonly BotView bot;
        private readonly SuperShotPool shots;
        private readonly EffectsConfig config;
        private readonly BoardRenderer board;
        private readonly SoundPlayer sound;
        private readonly SuperBotSweep sweep = new SuperBotSweep();
        private readonly List<Coord> cells = new List<Coord>();
        private readonly List<SuperBotShot> schedule = new List<SuperBotShot>();
        private readonly SoundRateGate shotGate = new SoundRateGate();
        private readonly SoundRateGate popGate = new SoundRateGate();
        private Color shotColor;
        private SuperBotTiming flightTiming;
        private bool isCollecting;
        private bool isFlying;
        private bool isExitStarted;
        private float elapsed;
        private int nextFire;

        /// <summary>Creates the gold bot under <paramref name="botParent"/> and the shot pool under <paramref name="effectsParent"/>, hidden.</summary>
        public SuperBotView(
            Transform botParent, Transform effectsParent, EffectsConfig config, object levelId, SpriteLibrary sprites, BoardRenderer board,
            SoundPlayer sound)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.board = board ?? throw new System.ArgumentNullException(nameof(board));
            this.sound = sound ?? throw new System.ArgumentNullException(nameof(sound));
            bot = new BotView(botParent, "SuperShooterBot", config, levelId, sprites);
            shots = new SuperShotPool(effectsParent, config, sprites);
        }

        /// <summary>True from <see cref="BeginCollect"/> until the flight has ended: input is held and the simulation waits.</summary>
        public bool IsActive => isCollecting || isFlying;

        /// <summary>True while the Cubes of a use are being collected, before <see cref="Launch"/>.</summary>
        public bool IsCollecting => isCollecting;

        /// <summary>True once the exit has started (the Color's Shooters change then), until the flight ends.</summary>
        public bool IsExitStarted => isFlying && isExitStarted;

        /// <summary>Flight seconds still to play; the whole flight while collecting, 0 when idle.</summary>
        public float Remaining => isFlying ? Mathf.Max(0f, sweep.TotalSeconds - elapsed) : isCollecting ? config.SuperBotTotalSeconds : 0f;

        /// <summary>Seconds since the launch.</summary>
        public float Elapsed => elapsed;

        /// <summary>Shots in flight now.</summary>
        public int ActiveShots => shots.ActiveCount;

        /// <summary>The shot pool's size.</summary>
        public int ShotCapacity => shots.Capacity;

        /// <summary>Makes room for <paramref name="cubeCount"/> shots at level build, so a use allocates nothing.</summary>
        public void Reserve(int cubeCount)
        {
            if (cells.Capacity < cubeCount)
            {
                cells.Capacity = cubeCount;
            }

            if (schedule.Capacity < cubeCount)
            {
                schedule.Capacity = cubeCount;
            }
        }

        /// <summary>SuperShooterUsed: a flight in <paramref name="color"/> starts collecting its Cubes; any unfinished one is dropped.</summary>
        public void BeginCollect(Color color)
        {
            Clear();
            shotColor = color;
            isCollecting = true;
        }

        /// <summary>A Cube the use removed.</summary>
        public void AddCell(Coord cell)
        {
            if (isCollecting)
            {
                cells.Add(cell);
            }
        }

        /// <summary>
        /// Every event of the use tick has been routed: plans the path and shots over a board
        /// <paramref name="width"/> x <paramref name="height"/> Cells in <paramref name="frame"/>, shows the bot at
        /// the launcher and plays launch.
        /// </summary>
        public void Launch(int width, int height, in SuperBotFrame frame)
        {
            if (!isCollecting)
            {
                return;
            }

            isCollecting = false;
            flightTiming = config.SuperBotTiming;
            sweep.Plan(cells, width, height, frame, flightTiming);
            SuperBotShotSchedule.Build(sweep, cells, schedule);
            isFlying = true;
            elapsed = 0f;
            nextFire = 0;
            isExitStarted = false;
            shotGate.Reset();
            popGate.Reset();
            sound.Play(SoundCue.Launch);

            // Module 50 device fixes: the jet runs under the whole flight, from level 0 (SuperBotJet's envelope).
            sound.StartJet();
            sound.SetJetLevel(SuperBotJet.Level(flightTiming, elapsed));
            PlaceBot();
        }

        /// <summary>
        /// Advances the flight by <paramref name="deltaSeconds"/> (at most SuperBotMaxFrameSeconds): fires due shots,
        /// lands arrived ones, moves the bot and plays the sounds. <paramref name="hasExitStarted"/> is true on the frame
        /// the exit starts, <paramref name="hasEnded"/> on the frame the flight ends.
        /// </summary>
        public void Advance(float deltaSeconds, out bool hasExitStarted, out bool hasEnded)
        {
            hasExitStarted = false;
            hasEnded = false;
            if (!isFlying)
            {
                return;
            }

            elapsed += Mathf.Clamp(deltaSeconds, 0f, config.SuperBotMaxFrameSeconds);
            sound.SetJetLevel(SuperBotJet.Level(flightTiming, elapsed));
            FireDue();
            MoveShots();
            if (!isExitStarted && elapsed >= sweep.SweepEnd)
            {
                isExitStarted = true;
                hasExitStarted = true;
            }

            if (elapsed >= sweep.TotalSeconds)
            {
                // Every shot lands before the exit ends (ShotSeconds <= ExitSeconds); any still flying lands now.
                LandAll();
                bot.Hide();
                sound.StopJet();
                isFlying = false;
                hasEnded = true;
                if (!isExitStarted)
                {
                    isExitStarted = true;
                    hasExitStarted = true;
                }

                return;
            }

            PlaceBot();
        }

        /// <summary>Stops at once without landing anything (restart, leaving); the Board is rebuilt by its owner.</summary>
        public void Clear()
        {
            shots.Clear();
            cells.Clear();
            schedule.Clear();
            bot.ResetMotion();
            bot.Hide();
            if (isFlying)
            {
                // Only a flight's own jet: a SoundPlayer shared with the map is not touched otherwise.
                sound.StopJet();
            }

            isCollecting = false;
            isFlying = false;
            isExitStarted = false;
            elapsed = 0f;
            nextFire = 0;
        }

        // Each shot due by now starts from where the bot was at its fire time, in path order.
        private void FireDue()
        {
            while (nextFire < schedule.Count && schedule[nextFire].FireSeconds <= elapsed)
            {
                var shot = schedule[nextFire];
                var slot = shots.Free();
                if (slot < 0)
                {
                    // Every shot is in flight: the oldest lands now and flies again.
                    slot = shots.Oldest();
                    Land(slot);
                }

                var start = ToVector(sweep.Pose(shot.FireSeconds).Position);
                shots.Begin(slot, nextFire, start, board.CellToWorld(shot.Cell.X, shot.Cell.Y), shotColor, board.CellSize);
                if (shotGate.TryPass(elapsed, config.SuperBotShotSoundsPerSecond))
                {
                    sound.Play(SoundCue.Shot, SuperBotSweep.PitchAt(config.SuperBotPitchSteps, shot.Number));
                }

                nextFire++;
            }
        }

        private void MoveShots()
        {
            for (var slot = 0; slot < shots.Capacity; slot++)
            {
                if (!shots.IsActive(slot))
                {
                    continue;
                }

                var shot = schedule[shots.ShotIndexAt(slot)];
                if (elapsed >= shot.LandSeconds)
                {
                    Land(slot);
                }
                else
                {
                    shots.Place(slot, ProjectilePath.Progress(elapsed - shot.FireSeconds, config.SuperBotShotSeconds));
                }
            }
        }

        private void LandAll()
        {
            FireDue();
            for (var slot = 0; slot < shots.Capacity; slot++)
            {
                if (shots.IsActive(slot))
                {
                    Land(slot);
                }
            }
        }

        // The shot reached its Cube: the Cube pops with the existing pop effect and the shot goes back to the pool.
        private void Land(int slot)
        {
            var shot = schedule[shots.ShotIndexAt(slot)];
            shots.End(slot);
            board.SweepCube(shot.Cell);
            if (popGate.TryPass(elapsed, config.SuperBotPopSoundsPerSecond))
            {
                sound.Play(SoundCue.CubePop, SuperBotSweep.PitchAt(config.SuperBotPitchSteps, shot.Number));
            }
        }

        // The gold bot at its pose: it faces up, leans into its motion and stretches on the launch.
        private void PlaceBot()
        {
            var pose = sweep.Pose(elapsed);
            bot.ShowSuper(
                ToVector(pose.Position), Layout.QueueBotSize * config.SuperBotSizeScale, pose.TiltDegrees, 1f, new Vector2(pose.ScaleX, pose.ScaleY));
        }

        private static Vector2 ToVector(SuperBotPoint point) => new Vector2(point.X, point.Y);
    }
}
