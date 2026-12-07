using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Super bot's shots (Module 49): <see cref="EffectsConfig.SuperShotPoolSize"/> pooled shots, each a halo,
    /// a core and MaxProjectileTrail trail copies drawn exactly like a Conveyor Bot's projectile (the same Shot
    /// values of EffectsConfig), all created once when the Game scene starts and hidden. A shot is placed every frame
    /// from the flight's clock (no tween), so it moves only while the flight advances and freezes with it. When every
    /// shot is in flight the caller lands the oldest one and reuses it (<see cref="Oldest"/>).
    /// </summary>
    public sealed class SuperShotPool
    {
        private readonly EffectsConfig config;
        private readonly SpriteRenderer[] halos;
        private readonly SpriteRenderer[] cores;
        private readonly SpriteRenderer[][] trails;
        private readonly bool[] isActive;
        private readonly int[] shotIndex;
        private readonly Vector2[] from;
        private readonly Vector2[] to;
        private readonly float[] trailStep;
        private readonly int[] trailCount;

        /// <summary>Creates every shot under <paramref name="parent"/>, hidden.</summary>
        public SuperShotPool(Transform parent, EffectsConfig config, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            var count = config.SuperShotPoolSize;
            halos = new SpriteRenderer[count];
            cores = new SpriteRenderer[count];
            trails = new SpriteRenderer[count][];
            isActive = new bool[count];
            shotIndex = new int[count];
            from = new Vector2[count];
            to = new Vector2[count];
            trailStep = new float[count];
            trailCount = new int[count];
            for (var i = 0; i < count; i++)
            {
                halos[i] = sprites.MakeSprite(parent, "SuperShot" + i, sprites.Glow, Color.white, Layout.Sorting.ProjectileGlow);
                cores[i] = sprites.MakeSprite(parent, "SuperShotCore" + i, sprites.Glow, Color.white, Layout.Sorting.ProjectileGlowCore);
                trails[i] = new SpriteRenderer[config.MaxProjectileTrail];
                for (var k = 0; k < trails[i].Length; k++)
                {
                    trails[i][k] = sprites.MakeSprite(
                        parent, "SuperShotTrail" + i + "_" + k, sprites.Glow, Color.white, Layout.Sorting.ProjectileGlow);
                }

                Hide(i);
            }
        }

        /// <summary>Number of shots in the pool.</summary>
        public int Capacity => halos.Length;

        /// <summary>Shots in flight now.</summary>
        public int ActiveCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < isActive.Length; i++)
                {
                    count += isActive[i] ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>True while pool shot <paramref name="slot"/> is in flight.</summary>
        public bool IsActive(int slot) => isActive[slot];

        /// <summary>The schedule index of the shot flying in <paramref name="slot"/>.</summary>
        public int ShotIndexAt(int slot) => shotIndex[slot];

        /// <summary>A free slot, or -1 when every shot is in flight.</summary>
        public int Free()
        {
            for (var i = 0; i < isActive.Length; i++)
            {
                if (!isActive[i])
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The slot of the shot in flight with the lowest schedule index (the oldest), or -1 when none flies.</summary>
        public int Oldest()
        {
            var oldest = -1;
            for (var i = 0; i < isActive.Length; i++)
            {
                if (isActive[i] && (oldest < 0 || shotIndex[i] < shotIndex[oldest]))
                {
                    oldest = i;
                }
            }

            return oldest;
        }

        /// <summary>
        /// Starts schedule shot <paramref name="index"/> in <paramref name="slot"/>, flying from
        /// <paramref name="start"/> to <paramref name="end"/> in <paramref name="color"/>'s glow, sized for Cells of
        /// <paramref name="cellSize"/>.
        /// </summary>
        public void Begin(int slot, int index, Vector2 start, Vector2 end, Color color, float cellSize)
        {
            isActive[slot] = true;
            shotIndex[slot] = index;
            from[slot] = start;
            to[slot] = end;
            var size = ShotEffects.ProjectileWorldSize(cellSize, config.ProjectileSizeCells, config.ProjectileMinWorldSize);
            var haloColor = EffectCurves.Halo(color, config.HaloMinSaturation, config.ProjectileAlpha);
            halos[slot].transform.localScale = new Vector3(size, size, 1f);
            halos[slot].color = haloColor;
            var coreSize = size * config.ProjectileCoreFraction;
            cores[slot].transform.localScale = new Vector3(coreSize, coreSize, 1f);
            cores[slot].color = config.ProjectileCoreColor;

            // As a projectile: copy k sits k / count of the trail length behind the head, fading and shrinking.
            var trail = trails[slot];
            trailCount[slot] = Mathf.Min(config.ProjectileTrailCount, trail.Length);
            trailStep[slot] = trailCount[slot] > 0 ? config.ProjectileTrailLength * cellSize / trailCount[slot] : 0f;
            for (var k = 0; k < trail.Length; k++)
            {
                var isUsed = k < trailCount[slot];
                if (isUsed)
                {
                    var fade = EffectCurves.TrailFade(k + 1, trailCount[slot]);
                    var copySize = size * Mathf.Lerp(config.ProjectileTrailEndScale, 1f, fade);
                    trail[k].transform.localScale = new Vector3(copySize, copySize, 1f);
                    var copyColor = haloColor;
                    copyColor.a *= fade;
                    trail[k].color = copyColor;
                }

                trail[k].gameObject.SetActive(isUsed);
            }

            halos[slot].gameObject.SetActive(true);
            cores[slot].gameObject.SetActive(true);
            Place(slot, 0f);
        }

        /// <summary>Puts the shot in <paramref name="slot"/> <paramref name="progress"/> (0..1) of the way to its Cube.</summary>
        public void Place(int slot, float progress)
        {
            var head = ProjectilePath.Position(from[slot], to[slot], progress);
            halos[slot].transform.localPosition = head;
            cores[slot].transform.localPosition = head;
            var trail = trails[slot];
            for (var k = 0; k < trailCount[slot]; k++)
            {
                trail[k].transform.localPosition = ProjectilePath.TrailPoint(from[slot], to[slot], progress, trailStep[slot] * (k + 1));
            }
        }

        /// <summary>Hides the shot in <paramref name="slot"/> and frees it.</summary>
        public void End(int slot)
        {
            isActive[slot] = false;
            Hide(slot);
        }

        /// <summary>Hides and frees every shot (restart).</summary>
        public void Clear()
        {
            for (var i = 0; i < isActive.Length; i++)
            {
                End(i);
            }
        }

        private void Hide(int slot)
        {
            halos[slot].gameObject.SetActive(false);
            cores[slot].gameObject.SetActive(false);
            var trail = trails[slot];
            for (var k = 0; k < trail.Length; k++)
            {
                trail[k].gameObject.SetActive(false);
            }
        }
    }
}
