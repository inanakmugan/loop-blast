using System;
using DG.Tweening;
using DG.Tweening.Core;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One clock for one effect owner (D52): DOTween moves <see cref="Value"/>
    /// from 0 to 1 over the given seconds; the owner turns it into motion with
    /// <see cref="EffectCurves"/>. The getter, setter and completion callback
    /// are created once with the owner, so starting an effect allocates no
    /// closure, and every tween is recyclable, so DOTween reuses its tween
    /// objects. Each tween has the owner's level id (killed on restart and
    /// teardown) and this object as its target (killed when the owner returns
    /// to its pool or starts again). No tween outlives its owner.
    /// </summary>
    public sealed class ProgressTween
    {
        private readonly object levelId;
        private readonly Action onUpdate;
        private readonly Action onComplete;
        private readonly DOGetter<float> getter;
        private readonly DOSetter<float> setter;
        private readonly TweenCallback complete;

        /// <summary>
        /// Creates an idle clock. <paramref name="levelId"/> is shared by every
        /// tween of one level; <paramref name="onUpdate"/> (may be null) runs after
        /// each step, <paramref name="onComplete"/> (may be null) once the clock
        /// reaches 1 by itself, never when it is stopped or killed.
        /// </summary>
        public ProgressTween(object levelId, Action onUpdate, Action onComplete)
        {
            this.levelId = levelId ?? throw new ArgumentNullException(nameof(levelId));
            this.onUpdate = onUpdate;
            this.onComplete = onComplete;
            getter = () => Value;
            setter = value =>
            {
                Value = value;
                this.onUpdate?.Invoke();
            };
            complete = () =>
            {
                IsRunning = false;
                this.onComplete?.Invoke();
            };
        }

        /// <summary>Progress, 0 at the start and 1 at the end.</summary>
        public float Value { get; private set; }

        /// <summary>Length of the current or last run, in seconds.</summary>
        public float Seconds { get; private set; }

        /// <summary>Seconds since the current or last run began.</summary>
        public float Elapsed => Value * Seconds;

        /// <summary>True from <see cref="Start"/> until the run completes or is stopped.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// Starts a run of <paramref name="seconds"/> from 0, killing any run in
        /// progress. A run of 0 seconds or less ends at once.
        /// </summary>
        public void Start(float seconds)
        {
            DOTween.Kill(this);
            Seconds = Math.Max(0f, seconds);
            Value = 0f;
            IsRunning = true;
            if (Seconds <= 0f)
            {
                setter(1f);
                complete();
                return;
            }

            DOTween.To(getter, setter, 1f, Seconds)
                .SetEase(Ease.Linear)
                .SetRecyclable(true)
                .SetId(levelId)
                .SetTarget(this)
                .OnComplete(complete);
        }

        /// <summary>
        /// Starts an endless run that goes from 0 to 1 every <paramref name="seconds"/>
        /// and starts over (the Slots-full pulse), killing any run in progress. It
        /// never completes; <see cref="Stop"/> or the level's kill ends it.
        /// </summary>
        public void StartLooping(float seconds)
        {
            DOTween.Kill(this);
            Seconds = Math.Max(0f, seconds);
            Value = 0f;
            IsRunning = true;
            if (Seconds <= 0f)
            {
                return;
            }

            DOTween.To(getter, setter, 1f, Seconds)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart)
                .SetRecyclable(true)
                .SetId(levelId)
                .SetTarget(this);
        }

        /// <summary>Kills the run, if any, without calling back; <see cref="Value"/> goes back to 0.</summary>
        public void Stop()
        {
            if (IsRunning)
            {
                DOTween.Kill(this);
            }

            IsRunning = false;
            Value = 0f;
        }
    }
}
