using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Key: the key sprite (D49). It sits in its
    /// Cell until KeyReleased, bobs while the Key waits, flies along an arc to
    /// its Lock's Queue cell and fades when discarded. The flight is driven by
    /// the simulation tick (<see cref="RefreshFlight"/>), so it lands exactly on
    /// the arrival tick; only the bob and the fade use frame time. While it
    /// flies, soft glow copies trail it at earlier points of the same arc
    /// (Module 22), so the trail follows the tick-driven flight exactly.
    /// </summary>
    public sealed class KeyView
    {
        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly EffectsConfig config;
        private readonly SpriteRenderer[] trail;
        private Phase phase = Phase.Hidden;
        private Vector2 home;
        private Vector2 flightFrom;
        private float boardSize;
        private int flightStartTick;
        private int flightArrivalTick;
        private int targetColumn;
        private float bobTime;
        private float fadeLeft;

        private enum Phase
        {
            Hidden,
            OnBoard,
            Waiting,
            Flying,
            Fading
        }

        /// <summary>Creates an inactive Key view, with its hidden trail glows, under <paramref name="parent"/>.</summary>
        public KeyView(Transform parent, EffectsConfig config, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("Key").transform;
            root.SetParent(parent, false);
            body = sprites.MakeSprite(root, "Body", sprites.Art.Key, Color.white, Layout.Sorting.BoardKey);
            body.transform.localScale = SpriteLibrary.FitInside(body.sprite, 1f);
            root.gameObject.SetActive(false);

            // Beside the Key, not under its scaled root; drawn with every other glow (Module 22, shared order).
            trail = new SpriteRenderer[config.MaxKeyTrail];
            for (var i = 0; i < trail.Length; i++)
            {
                trail[i] = sprites.MakeSprite(parent, "KeyTrail" + i, sprites.Glow, Color.white, Layout.Sorting.EffectGlow);
                trail[i].gameObject.SetActive(false);
            }
        }

        /// <summary>The Queue column the Key flies to, or -1 unless it is flying.</summary>
        public int TargetColumn => phase == Phase.Flying ? targetColumn : -1;

        /// <summary>
        /// Shows the Key in its Cell at <paramref name="cellCenter"/>, its longest side
        /// <paramref name="size"/> world units (Module 28: it may overflow its Cell); it keeps
        /// that size while it waits and leaves the Board with it.
        /// </summary>
        public void ShowOnBoard(Vector2 cellCenter, float size)
        {
            home = cellCenter;
            boardSize = size;
            phase = Phase.OnBoard;
            SetSortingOrder(Layout.Sorting.BoardKey);
            SetPose(home, size, 1f);
            root.gameObject.SetActive(true);
        }

        /// <summary>KeyWaiting: the Key bobs where it is until it flies.</summary>
        public void BeginWaiting()
        {
            if (phase == Phase.Hidden)
            {
                return;
            }

            home = root.localPosition;
            bobTime = 0f;
            phase = Phase.Waiting;
            HideTrail();
        }

        /// <summary>
        /// KeyFlying: from where it is now to the front cell of
        /// <paramref name="column"/>, arriving at <paramref name="arrivalTick"/>.
        /// </summary>
        public void BeginFlight(int column, int startTick, int arrivalTick)
        {
            if (phase == Phase.Hidden)
            {
                return;
            }

            flightFrom = root.localPosition;
            flightStartTick = startTick;
            flightArrivalTick = arrivalTick;
            targetColumn = column;
            phase = Phase.Flying;

            // Off the Board it flies over the Bots to its Lock.
            SetSortingOrder(Layout.Sorting.Keys);
        }

        /// <summary>KeyDiscarded: the Key fades out where it is.</summary>
        public void BeginFade()
        {
            if (phase == Phase.Hidden)
            {
                return;
            }

            fadeLeft = config.KeyFadeSeconds;
            phase = Phase.Fading;
            HideTrail();
        }

        /// <summary>LockOpened or a restart: the Key and its trail are gone.</summary>
        public void Hide()
        {
            phase = Phase.Hidden;
            root.gameObject.SetActive(false);
            HideTrail();
        }

        /// <summary>Advances the bob and the fade by <paramref name="deltaSeconds"/>.</summary>
        public void Animate(float deltaSeconds)
        {
            switch (phase)
            {
                case Phase.Waiting:
                    bobTime += deltaSeconds;
                    var offset = Mathf.Sin(2f * Mathf.PI * bobTime / Layout.KeyBobPeriodSeconds) * Layout.KeyBobAmplitude;
                    SetPose(home + new Vector2(0f, offset), boardSize, 1f);
                    break;
                case Phase.Fading:
                    fadeLeft -= deltaSeconds;
                    if (fadeLeft <= 0f)
                    {
                        Hide();
                    }
                    else
                    {
                        SetPose(root.localPosition, boardSize, fadeLeft / config.KeyFadeSeconds);
                    }

                    break;
            }
        }

        /// <summary>
        /// Places a flying Key at simulation time <paramref name="now"/> (completed
        /// ticks plus the interpolation fraction) on the arc to
        /// <paramref name="target"/>; it reaches the target at the arrival tick.
        /// </summary>
        public void RefreshFlight(float now, Vector2 target)
        {
            if (phase != Phase.Flying)
            {
                return;
            }

            var span = Mathf.Max(1, flightArrivalTick - flightStartTick);
            var t = Mathf.Clamp01((now - flightStartTick) / span);
            SetPose(FlightPoint(t, target), FlightSize(t), 1f);

            // Trail copy k sits k spacings back along the same arc, fading and shrinking; none before the start.
            var count = Mathf.Min(config.KeyTrailCount, trail.Length);
            for (var i = 0; i < trail.Length; i++)
            {
                var back = t - (i + 1) * config.KeyTrailSpacing;
                var isShown = i < count && back > 0f;
                if (isShown)
                {
                    var fade = EffectCurves.TrailFade(i + 1, count);
                    var size = FlightSize(back) * config.KeyTrailSizeFraction * fade;
                    var color = config.KeyTrailColor;
                    color.a *= fade;
                    var glow = trail[i];
                    glow.transform.localPosition = FlightPoint(back, target);
                    glow.transform.localScale = new Vector3(size, size, 1f);
                    glow.color = color;
                }

                if (trail[i].gameObject.activeSelf != isShown)
                {
                    trail[i].gameObject.SetActive(isShown);
                }
            }
        }

        // The point and size t (0..1) of the way along the flight arc to target.
        private Vector2 FlightPoint(float t, Vector2 target) =>
            Vector2.Lerp(flightFrom, target, t) + new Vector2(0f, Mathf.Sin(Mathf.PI * t) * Layout.KeyArcHeight);

        // From its Board size to the Lock icon's size as it lands (Module 28).
        private float FlightSize(float t) => Mathf.Lerp(boardSize, Layout.QueueBotSize * Layout.LockSizeFraction, t);

        private void SetSortingOrder(int order)
        {
            if (body.sortingOrder != order)
            {
                body.sortingOrder = order;
            }
        }

        private void HideTrail()
        {
            for (var i = 0; i < trail.Length; i++)
            {
                if (trail[i].gameObject.activeSelf)
                {
                    trail[i].gameObject.SetActive(false);
                }
            }
        }

        private void SetPose(Vector2 position, float size, float alpha)
        {
            root.localPosition = position;
            root.localScale = new Vector3(size, size, 1f);
            body.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
