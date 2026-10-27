using System;
using LoopBlast.Core;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The only object in the Game scene. Loads the level and configuration,
    /// builds the whole view from code, and owns the simulation driver and the
    /// restart cycle. Per frame: end flashes, read the tap and turn it into a
    /// SimInput (boosters through GameView, which owns their counts), step the
    /// simulation, animate and refresh the continuous view.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private SimConfig simConfig;
        [SerializeField] private string levelName = "level_001";
        [SerializeField] private Material spriteMaterial;

        private SimConfigData config;
        private LevelData level;
        private Camera viewCamera;
        private GameView view;
        private SimDriver driver;
        private TapInput tapInput;

        private void Awake()
        {
            try
            {
                Initialize();
            }
            catch
            {
                // A broken setup must fail once, loudly, not every frame in Update.
                enabled = false;
                throw;
            }
        }

        private void Initialize()
        {
            if (simConfig == null)
            {
                throw new InvalidOperationException("GameBootstrap has no Sim Config; assign Assets/Resources/SimConfig.asset.");
            }

            config = simConfig.ToData();
            level = LevelLoader.Load(ResolveLevelName());

            viewCamera = Camera.main;
            if (viewCamera == null)
            {
                throw new InvalidOperationException("The Game scene has no camera tagged MainCamera.");
            }

            viewCamera.orthographic = true;
            viewCamera.clearFlags = CameraClearFlags.SolidColor;
            viewCamera.backgroundColor = Layout.BackgroundColor;
            var cameraTransform = viewCamera.transform;
            cameraTransform.position = new Vector3(0f, 0f, cameraTransform.position.z);
            viewCamera.orthographicSize = Layout.OrthographicSize(viewCamera.aspect);

            // Layout is in world units around the origin, and the view is built under this object.
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            SpriteLibrary.Initialize(spriteMaterial);

            view = new GameView(transform, viewCamera);
            view.Build(level, simConfig.BoosterCounts);
            driver = new SimDriver(view);
            tapInput = new TapInput(
                viewCamera, view.Overlay, view.Slots, view.Queue, view.BoosterBar, view.HandBanner, view.PickBanner, view.Board);
            Restart();
        }

        private string ResolveLevelName()
        {
#if UNITY_EDITOR
            // Set by Loop Blast > Dev > Play Level...; player builds compile without it.
            var overrideName = UnityEditor.SessionState.GetString(LevelSelection.EditorOverrideKey, string.Empty);
            var resolved = LevelSelection.Resolve(levelName, overrideName);
            if (!string.IsNullOrWhiteSpace(overrideName))
            {
                // Visible every time, so a forgotten override cannot pass for the scene value.
                Debug.Log($"Dev override: playing {resolved}");
            }

            return resolved;
#else
            return levelName;
#endif
        }

        private void Update()
        {
            // Keeps the reference area visible when the window or device rotates;
            // pulled back slightly during the Super Shooter colour pick.
            viewCamera.orthographicSize = Layout.OrthographicSize(viewCamera.aspect) * view.CameraZoom;

            view.BeginFrame();

            var tap = tapInput.Poll(view.Mode);
            view.Queue.Scroll(tapInput.ScrollDelta);
            SimInput input;
            switch (tap.Kind)
            {
                case TapKind.Restart:
                    Restart();
                    return;
                case TapKind.Slot:
                    driver.Enqueue(SimInput.LaunchFromSlot(tap.Index));
                    break;
                case TapKind.Column:
                    driver.Enqueue(SimInput.LaunchFromQueue(tap.Index));
                    break;
                case TapKind.Booster:
                    if (driver.IsRunning && view.TryPressBooster((BoosterKind)tap.Index, out input))
                    {
                        driver.Enqueue(input);
                    }

                    break;
                case TapKind.HandEntry:
                    if (driver.IsRunning && view.TryPickEntry(tap.Index, tap.Row, out input))
                    {
                        driver.Enqueue(input);
                    }

                    break;
                case TapKind.BoardCell:
                    if (driver.IsRunning && view.TryPickCell(tap.Index, tap.Row, out input))
                    {
                        driver.Enqueue(input);
                    }

                    break;
                case TapKind.CloseMode:
                    view.CloseMode();
                    break;
            }

            driver.Advance(Time.deltaTime);
            view.Animate(Time.deltaTime);
            view.RefreshContinuous(driver.Alpha);
        }

        private void OnDestroy() => SpriteLibrary.Release();

        /// <summary>
        /// Starts the level over: a fresh Sim from the same LevelData, every view
        /// reset from its state, its initial events applied, the driver resumed.
        /// Reuses all pooled view objects.
        /// </summary>
        public void Restart()
        {
            var sim = new Sim(level, config);
            driver.Reset(sim);
            view.Rebuild(sim.State);
            var initialEvents = sim.InitialEvents;
            for (var i = 0; i < initialEvents.Count; i++)
            {
                view.Handle(initialEvents[i]);
            }

            view.RefreshContinuous(0f);
        }
    }
}
