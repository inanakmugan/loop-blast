using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Hammer in flight (D56, hammer.png): from its Queue cell to
    /// the Plank's centre along an arc, turning as it goes, shrinking from its
    /// Queue size to <see cref="Layout.HammerFlightEndFraction"/>. Like the Key
    /// flight (<see cref="KeyView"/>), it is driven by the simulation tick
    /// (<see cref="RefreshFlight"/>), so it reaches the Plank exactly on the
    /// arrival tick, when PlankCountChanged lands it (<see cref="Hide"/>).
    /// </summary>
    public sealed class HammerFlightView
    {
        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly EffectsConfig config;
        private Vector2 from;
        private Vector2 target;
        private float startSize;
        private int startTick;
        private int arrivalTick;

        /// <summary>Creates an inactive flight view under <paramref name="parent"/>.</summary>
        public HammerFlightView(Transform parent, EffectsConfig config, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("HammerFlight").transform;
            root.SetParent(parent, false);
            body = sprites.MakeSprite(root, "Body", sprites.Art.Hammer, Color.white, Layout.Sorting.HammerFlight);
            body.transform.localScale = SpriteLibrary.FitInside(body.sprite, 1f);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Hammer is in the air.</summary>
        public bool IsFlying => root.gameObject.activeSelf;

        /// <summary>The tick it lands on the Plank; meaningful only while <see cref="IsFlying"/>.</summary>
        public int ArrivalTick => arrivalTick;

        /// <summary>
        /// HammerLaunched: leaves <paramref name="start"/>, drawn <paramref name="size"/> wide, at
        /// <paramref name="departureTick"/> and lands on <paramref name="plankCenter"/> at <paramref name="landingTick"/>.
        /// </summary>
        public void Begin(Vector2 start, float size, Vector2 plankCenter, int departureTick, int landingTick)
        {
            from = start;
            target = plankCenter;
            startSize = size;
            startTick = departureTick;
            arrivalTick = landingTick;
            root.gameObject.SetActive(true);
            SetPose(0f);
        }

        /// <summary>Places the Hammer at simulation time <paramref name="now"/> (completed ticks plus the interpolation fraction).</summary>
        public void RefreshFlight(float now)
        {
            if (!IsFlying)
            {
                return;
            }

            var span = Mathf.Max(1, arrivalTick - startTick);
            SetPose(Mathf.Clamp01((now - startTick) / span));
        }

        /// <summary>The Hammer landed (PlankCountChanged), or a restart: it is gone.</summary>
        public void Hide() => root.gameObject.SetActive(false);

        private void SetPose(float t)
        {
            root.localPosition = Vector2.Lerp(from, target, t) + new Vector2(0f, Mathf.Sin(Mathf.PI * t) * Layout.HammerArcHeight);
            var size = Mathf.Lerp(startSize, Layout.QueueBotSize * Layout.HammerFlightEndFraction, t);
            root.localScale = new Vector3(size, size, 1f);
            root.localRotation = Quaternion.Euler(0f, 0f, Layout.HammerIconTiltDegrees - config.HammerFlightSpinDegrees * t);
        }
    }
}
