using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Key (placeholder: a gold square marked "K"). It sits in its
    /// Cell until KeyReleased, bobs while the Key waits, flies along an arc to
    /// its Lock's Queue cell and fades when discarded. The flight is driven by
    /// the simulation tick (<see cref="RefreshFlight"/>), so it lands exactly on
    /// the arrival tick; only the bob and the fade use frame time.
    /// </summary>
    public sealed class KeyView
    {
        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly TextMeshPro label;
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

        /// <summary>Creates an inactive Key view under <paramref name="parent"/>.</summary>
        public KeyView(Transform parent)
        {
            root = new GameObject("Key").transform;
            root.SetParent(parent, false);
            body = SpriteLibrary.MakeSquare(root, "Body", Layout.KeyColor, Vector2.one, Layout.Sorting.Keys);
            label = SpriteLibrary.MakeText(root, "Label", Layout.ElementFontSizePerUnit, Layout.Sorting.KeyText);
            label.SetText(Layout.KeyLabel);
            root.gameObject.SetActive(false);
        }

        /// <summary>The Queue column the Key flies to, or -1 unless it is flying.</summary>
        public int TargetColumn => phase == Phase.Flying ? targetColumn : -1;

        /// <summary>Shows the Key in its Cell at <paramref name="cellCenter"/>, <paramref name="size"/> world units wide.</summary>
        public void ShowOnBoard(Vector2 cellCenter, float size)
        {
            home = cellCenter;
            boardSize = size;
            phase = Phase.OnBoard;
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
        }

        /// <summary>KeyDiscarded: the Key fades out where it is.</summary>
        public void BeginFade()
        {
            if (phase == Phase.Hidden)
            {
                return;
            }

            fadeLeft = Layout.KeyFadeSeconds;
            phase = Phase.Fading;
        }

        /// <summary>LockOpened or a restart: the Key is gone.</summary>
        public void Hide()
        {
            phase = Phase.Hidden;
            root.gameObject.SetActive(false);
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
                        SetPose(root.localPosition, boardSize, fadeLeft / Layout.KeyFadeSeconds);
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
            var position = Vector2.Lerp(flightFrom, target, t) + new Vector2(0f, Mathf.Sin(Mathf.PI * t) * Layout.KeyArcHeight);
            var size = Mathf.Lerp(boardSize, Layout.QueueBotSize * Layout.KeyFlightSizeFraction, t);
            SetPose(position, size, 1f);
        }

        private void SetPose(Vector2 position, float size, float alpha)
        {
            root.localPosition = position;
            root.localScale = new Vector3(size, size, 1f);
            var color = Layout.KeyColor;
            color.a = alpha;
            body.color = color;
            label.alpha = alpha;
        }
    }
}
