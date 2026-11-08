using System;
using System.Collections.Generic;
using LoopBlast.Core;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>Where a projectile landed: the Cell it was aimed at and, for an element hit, the element (else -1).</summary>
    public readonly struct ShotLanding
    {
        /// <summary>Creates a landing on <paramref name="cell"/>.</summary>
        public ShotLanding(Coord cell, int elementId)
        {
            Cell = cell;
            ElementId = elementId;
        }

        /// <summary>The hit Cell.</summary>
        public Coord Cell { get; }

        /// <summary>The element hit, or -1 for a Cube.</summary>
        public int ElementId { get; }
    }

    /// <summary>
    /// The pooled shot effects of one level (D52): projectiles, pops (a Cube
    /// popping with its debris, or the debris of an element hit) and vanish
    /// puffs. Every sprite is created here, when the level's view is built,
    /// up to the caps in <see cref="EffectsConfig"/>; an exhausted pool skips
    /// its effect and never grows. Each pooled effect has one
    /// <see cref="ProgressTween"/>; a finished effect returns itself to its
    /// pool, and <see cref="Clear"/> kills every tween of the level and returns
    /// everything (restart, teardown). Positions are in the parent's space.
    /// Never decides anything: a projectile only delays what the player sees.
    /// </summary>
    public sealed class ShotEffects
    {
        private readonly Transform root;
        private readonly Action<ShotLanding> landed;
        private readonly EffectPool projectilePool;
        private readonly Projectile[] projectiles;
        private readonly EffectPool popPool;
        private readonly PopEffect[] pops;
        private readonly EffectPool puffPool;
        private readonly PuffEffect[] puffs;
        private readonly Action<int> trayLanded;
        private readonly EffectPool shatterPool;
        private readonly IceShatterEffect[] shatters;
        private readonly EffectPool lockPool;
        private readonly LockOpenEffect[] locks;
        private readonly EffectPool trayPool;
        private readonly TrayFlightEffect[] trays;

        /// <summary>
        /// Creates every pooled effect under <paramref name="parent"/>, hidden.
        /// <paramref name="landed"/> is called once per projectile that lands by
        /// itself, <paramref name="trayLanded"/> once per Add Tray flight with its
        /// token (never for one killed by a restart).
        /// </summary>
        public ShotEffects(
            Transform parent, EffectsConfig config, object levelId, Action<ShotLanding> landed, Action<int> trayLanded, SpriteLibrary sprites)
        {
            Config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
            LevelId = levelId ?? throw new ArgumentNullException(nameof(levelId));
            this.landed = landed ?? throw new ArgumentNullException(nameof(landed));
            this.trayLanded = trayLanded ?? throw new ArgumentNullException(nameof(trayLanded));
            root = new GameObject("Effects").transform;
            root.SetParent(parent, false);

            shatterPool = new EffectPool(config.IceShatterPoolCap);
            shatters = new IceShatterEffect[config.IceShatterPoolCap];
            for (var i = 0; i < shatters.Length; i++)
            {
                shatters[i] = new IceShatterEffect(this, i);
            }

            lockPool = new EffectPool(config.LockOpenPoolCap);
            locks = new LockOpenEffect[config.LockOpenPoolCap];
            for (var i = 0; i < locks.Length; i++)
            {
                locks[i] = new LockOpenEffect(this, i);
            }

            trayPool = new EffectPool(config.TrayFlightPoolCap);
            trays = new TrayFlightEffect[config.TrayFlightPoolCap];
            for (var i = 0; i < trays.Length; i++)
            {
                trays[i] = new TrayFlightEffect(this, i);
            }

            projectilePool = new EffectPool(config.ProjectilePoolCap);
            projectiles = new Projectile[config.ProjectilePoolCap];
            for (var i = 0; i < projectiles.Length; i++)
            {
                projectiles[i] = new Projectile(this, i);
            }

            popPool = new EffectPool(config.PopPoolCap);
            pops = new PopEffect[config.PopPoolCap];
            for (var i = 0; i < pops.Length; i++)
            {
                pops[i] = new PopEffect(this, i);
            }

            puffPool = new EffectPool(config.PuffPoolCap);
            puffs = new PuffEffect[config.PuffPoolCap];
            for (var i = 0; i < puffs.Length; i++)
            {
                puffs[i] = new PuffEffect(this, i);
            }
        }

        /// <summary>The level's effect settings.</summary>
        public EffectsConfig Config { get; }

        /// <summary>The drawing resources every effect and the Board views are made from (R1).</summary>
        public SpriteLibrary Sprites { get; }

        /// <summary>
        /// A projectile's world size on Cells of <paramref name="cellSize"/>: <paramref name="sizeCells"/> of a
        /// Cell, never below <paramref name="minWorldSize"/>, so shots stay visible on big Boards (Module 30).
        /// </summary>
        public static float ProjectileWorldSize(float cellSize, float sizeCells, float minWorldSize) =>
            ElementMarks.IconSize(cellSize, sizeCells, minWorldSize);

        /// <summary>The id every tween of this level carries; DOTween.Kill(LevelId) kills them all.</summary>
        public object LevelId { get; }

        /// <summary>The transform the effects and the Bot glows live under.</summary>
        public Transform Root => root;

        /// <summary>Projectiles in flight (the pool's in-use count).</summary>
        public int ActiveProjectiles => projectilePool.ActiveCount;

        /// <summary>Pops playing.</summary>
        public int ActivePops => popPool.ActiveCount;

        /// <summary>The point <paramref name="world"/> in the effects' parent space.</summary>
        public Vector2 ToParentSpace(Vector2 world) => root.parent.InverseTransformPoint(world);

        /// <summary>
        /// Flies a projectile in <paramref name="color"/>'s glow from <paramref name="from"/>
        /// to <paramref name="to"/> over ProjectileSeconds and reports its landing on
        /// <paramref name="cell"/> (and <paramref name="elementId"/>). False when the pool is
        /// exhausted: nothing flies and the caller lands the shot at once.
        /// </summary>
        public bool Fire(Vector2 from, Vector2 to, Color color, float cellSize, Coord cell, int elementId)
        {
            if (!projectilePool.TryTake(out var index))
            {
                return false;
            }

            projectiles[index].Begin(from, to, color, cellSize, new ShotLanding(cell, elementId));
            return true;
        }

        /// <summary>
        /// Pops at <paramref name="center"/>: with <paramref name="withCube"/> a Cube of
        /// <paramref name="color"/> scales up and shrinks away, and <paramref name="debrisCount"/>
        /// (at most MaxDebrisPerPop) small Cubes fly out from <paramref name="cell"/>'s pattern and
        /// fade. Skipped when the pool is exhausted.
        /// </summary>
        public void Pop(Vector2 center, float cellSize, Color color, Coord cell, bool withCube, int debrisCount)
        {
            if (popPool.TryTake(out var index))
            {
                pops[index].Begin(center, cellSize, color, cell, withCube, Math.Min(debrisCount, Config.MaxDebrisPerPop));
            }
        }

        /// <summary>A vanish puff at <paramref name="center"/> for a Bot of <paramref name="botSize"/>; skipped when the pool is exhausted.</summary>
        public void Puff(Vector2 center, float botSize)
        {
            if (puffPool.TryTake(out var index))
            {
                puffs[index].Begin(center, botSize);
            }
        }

        /// <summary>
        /// A broken Ice Block centred at <paramref name="center"/>, <paramref name="widthCells"/> x
        /// <paramref name="heightCells"/> Cells: its shards fly apart, spin and fade. Skipped when
        /// the pool is exhausted or the Ice could not be cut (the slab just disappears).
        /// </summary>
        public void ShatterIce(Vector2 center, int widthCells, int heightCells, float cellSize)
        {
            if (Sprites.IceShards.Count > 0 && shatterPool.TryTake(out var index))
            {
                shatters[index].Begin(
                    center, widthCells * cellSize, heightCells * cellSize, cellSize, Sprites.IceShards, Config.IceShatterSeconds);
            }
        }

        /// <summary>
        /// The broken Plank (PlankBroken, Module 25), the Ice shatter with the Plank's pieces:
        /// they fly apart, spin and fade over PlankShatterSeconds. Shares the Ice pool; skipped
        /// when it is exhausted (the slab just disappears).
        /// </summary>
        public void ShatterPlank(Vector2 center, int widthCells, int heightCells, float cellSize)
        {
            if (Sprites.PlankShards.Count > 0 && shatterPool.TryTake(out var index))
            {
                shatters[index].Begin(
                    center, widthCells * cellSize, heightCells * cellSize, cellSize, Sprites.PlankShards, Config.PlankShatterSeconds);
            }
        }

        /// <summary>
        /// A Lock opens over the Queue Bot at <paramref name="center"/> drawn
        /// <paramref name="botSize"/> wide: it punches, its shackle lifts and turns, and it fades.
        /// Skipped when the pool is exhausted.
        /// </summary>
        public void OpenLock(Vector2 center, float botSize)
        {
            if (lockPool.TryTake(out var index))
            {
                locks[index].Begin(center, botSize);
            }
        }

        /// <summary>
        /// An Add Tray flight from <paramref name="from"/> to <paramref name="to"/>; its landing
        /// reports <paramref name="token"/>. False when the pool is exhausted: nothing flies.
        /// </summary>
        public bool FlyTray(Vector2 from, Vector2 to, int token)
        {
            if (!trayPool.TryTake(out var index))
            {
                return false;
            }

            trays[index].Begin(from, to, token);
            return true;
        }

        /// <summary>
        /// Kills every tween of the level (DOTween.Kill on <see cref="LevelId"/>:
        /// these effects, the Bots, Cubes, elements and Queue slides alike) and
        /// returns every effect to its pool, hidden. No landing is reported.
        /// </summary>
        public void Clear()
        {
            DG.Tweening.DOTween.Kill(LevelId);
            for (var i = 0; i < shatters.Length; i++)
            {
                shatters[i].End();
            }

            for (var i = 0; i < locks.Length; i++)
            {
                locks[i].End();
            }

            for (var i = 0; i < trays.Length; i++)
            {
                trays[i].End();
            }

            shatterPool.Clear();
            lockPool.Clear();
            trayPool.Clear();
            for (var i = 0; i < projectiles.Length; i++)
            {
                projectiles[i].End();
            }

            for (var i = 0; i < pops.Length; i++)
            {
                pops[i].End();
            }

            for (var i = 0; i < puffs.Length; i++)
            {
                puffs[i].End();
            }

            projectilePool.Clear();
            popPool.Clear();
            puffPool.Clear();
        }

        // One projectile flying straight from the Bot's front to the hit Cell: a halo in the Shooter's Colour at
        // full saturation, a near-white core over it, and a trail of fading, shrinking halo copies behind it.
        private sealed class Projectile
        {
            private readonly ShotEffects owner;
            private readonly int index;
            private readonly SpriteRenderer halo;
            private readonly SpriteRenderer core;
            private readonly SpriteRenderer[] trail;
            private readonly ProgressTween tween;
            private Vector2 from;
            private Vector2 to;
            private float trailStep;
            private int trailCount;
            private ShotLanding landing;

            public Projectile(ShotEffects owner, int index)
            {
                this.owner = owner;
                this.index = index;
                // Below the element counts and the Conveyor Bots (Module 28).
                halo = owner.Sprites.MakeSprite(owner.root, "Projectile" + index, owner.Sprites.Glow, Color.white, Layout.Sorting.ProjectileGlow);
                core = owner.Sprites.MakeSprite(owner.root, "ProjectileCore" + index, owner.Sprites.Glow, Color.white, Layout.Sorting.ProjectileGlowCore);
                trail = new SpriteRenderer[owner.Config.MaxProjectileTrail];
                for (var i = 0; i < trail.Length; i++)
                {
                    trail[i] = owner.Sprites.MakeSprite(owner.root, "ProjectileTrail" + index + "_" + i, owner.Sprites.Glow, Color.white, Layout.Sorting.ProjectileGlow);
                }

                Hide();
                tween = new ProgressTween(owner.LevelId, Move, Land);
            }

            public void Begin(Vector2 start, Vector2 end, Color color, float cellSize, ShotLanding target)
            {
                from = start;
                to = end;
                landing = target;
                var config = owner.Config;
                var size = ProjectileWorldSize(cellSize, config.ProjectileSizeCells, config.ProjectileMinWorldSize);
                var haloColor = EffectCurves.Halo(color, config.HaloMinSaturation, config.ProjectileAlpha);
                halo.transform.localScale = new Vector3(size, size, 1f);
                halo.color = haloColor;
                var coreSize = size * config.ProjectileCoreFraction;
                core.transform.localScale = new Vector3(coreSize, coreSize, 1f);
                core.color = config.ProjectileCoreColor;

                // Copy k sits k / count of the trail length behind the head, fading and shrinking toward its end.
                trailCount = Mathf.Min(config.ProjectileTrailCount, trail.Length);
                trailStep = trailCount > 0 ? config.ProjectileTrailLength * cellSize / trailCount : 0f;
                for (var i = 0; i < trail.Length; i++)
                {
                    var isUsed = i < trailCount;
                    if (isUsed)
                    {
                        var fade = EffectCurves.TrailFade(i + 1, trailCount);
                        var copySize = size * Mathf.Lerp(config.ProjectileTrailEndScale, 1f, fade);
                        trail[i].transform.localScale = new Vector3(copySize, copySize, 1f);
                        var copyColor = haloColor;
                        copyColor.a *= fade;
                        trail[i].color = copyColor;
                    }

                    trail[i].gameObject.SetActive(isUsed);
                }

                halo.gameObject.SetActive(true);
                core.gameObject.SetActive(true);
                tween.Start(config.ProjectileSeconds);
                Move();
            }

            public void End()
            {
                tween.Stop();
                Hide();
            }

            private void Move()
            {
                var progress = tween.Value;
                var head = ProjectilePath.Position(from, to, progress);
                halo.transform.localPosition = head;
                core.transform.localPosition = head;
                for (var i = 0; i < trailCount; i++)
                {
                    trail[i].transform.localPosition = ProjectilePath.TrailPoint(from, to, progress, trailStep * (i + 1));
                }
            }

            private void Hide()
            {
                halo.gameObject.SetActive(false);
                core.gameObject.SetActive(false);
                for (var i = 0; i < trail.Length; i++)
                {
                    trail[i].gameObject.SetActive(false);
                }
            }

            // Back to the pool first, so the landing can fire or pop again at once.
            private void Land()
            {
                Hide();
                owner.projectilePool.Return(index);
                owner.landed(landing);
            }
        }

        // One pop: the popping Cube, the only part with a drop shadow, drawn above up to MaxDebrisPerPop shadowless
        // debris Cubes, which start under it at the Cell centre and fly out.
        private sealed class PopEffect
        {
            private readonly ShotEffects owner;
            private readonly int index;
            private readonly SpriteRenderer cube;
            private readonly SpriteRenderer[] debris;
            private readonly Vector2[] directions;
            private readonly ProgressTween tween;
            private Vector3 cubeScale;
            private Vector3 debrisScale;
            private Vector2 center;
            private Color color;
            private float distance;
            private bool hasCube;
            private int count;

            public PopEffect(ShotEffects owner, int index)
            {
                this.owner = owner;
                this.index = index;
                var art = owner.Sprites.Art;
                cube = owner.Sprites.MakeTinted(owner.root, "PopCube" + index, art.Cube, Color.white, Layout.Sorting.PopCube);
                owner.Sprites.MakeShadow(cube, Layout.Sorting.BoardShadow);
                cube.gameObject.SetActive(false);
                var max = owner.Config.MaxDebrisPerPop;
                debris = new SpriteRenderer[max];
                directions = new Vector2[max];
                for (var i = 0; i < max; i++)
                {
                    debris[i] = owner.Sprites.MakeTinted(owner.root, "Debris" + index + "_" + i, art.Cube, Color.white, Layout.Sorting.RefillFlight);
                    debris[i].gameObject.SetActive(false);
                }

                tween = new ProgressTween(owner.LevelId, Animate, Finish);
            }

            public void Begin(Vector2 at, float cellSize, Color tint, Coord cell, bool withCube, int debrisCount)
            {
                var config = owner.Config;
                center = at;
                color = tint;
                hasCube = withCube;
                count = debrisCount;
                distance = config.DebrisDistanceCells * cellSize;
                var side = cellSize * Layout.CubeFillFraction;
                cubeScale = SpriteLibrary.FitScale(cube.sprite, side, side);
                var debrisSide = config.DebrisSizeCells * cellSize;
                debrisScale = SpriteLibrary.FitScale(cube.sprite, debrisSide, debrisSide);

                cube.transform.localPosition = center;
                cube.transform.localScale = cubeScale;
                cube.color = color;
                cube.gameObject.SetActive(hasCube);
                for (var i = 0; i < debris.Length; i++)
                {
                    var isUsed = i < count;
                    if (isUsed)
                    {
                        directions[i] = DebrisPattern.Direction(cell, i, count);
                        debris[i].transform.localPosition = center;
                        debris[i].transform.localScale = debrisScale;
                        debris[i].color = color;
                    }

                    debris[i].gameObject.SetActive(isUsed);
                }

                tween.Start(config.PopSeconds);
            }

            public void End()
            {
                tween.Stop();
                Hide();
            }

            private void Animate()
            {
                var config = owner.Config;
                var elapsed = tween.Elapsed;
                if (hasCube)
                {
                    var scale = EffectCurves.PopScale(elapsed, config.CubePopGrowSeconds, config.CubePopShrinkSeconds, config.CubePopScale);
                    cube.transform.localScale = cubeScale * scale;
                }

                var travel = EffectCurves.DebrisTravel(elapsed, config.DebrisSeconds) * distance;
                var faded = color;
                faded.a = color.a * EffectCurves.DebrisAlpha(elapsed, config.DebrisSeconds);
                for (var i = 0; i < count; i++)
                {
                    debris[i].transform.localPosition = center + directions[i] * travel;
                    debris[i].color = faded;
                }
            }

            private void Finish()
            {
                Hide();
                owner.popPool.Return(index);
            }

            private void Hide()
            {
                cube.gameObject.SetActive(false);
                for (var i = 0; i < debris.Length; i++)
                {
                    debris[i].gameObject.SetActive(false);
                }
            }
        }

        // One Ice shatter: the Ice image's grid pieces, each flying out from the block centre, spinning and fading.
        private sealed class IceShatterEffect
        {
            private readonly ShotEffects owner;
            private readonly int index;
            private readonly SpriteRenderer[] shards;
            private readonly Vector2[] homes;
            private readonly Vector2[] directions;
            private readonly ProgressTween tween;
            private Vector2 center;
            private float distance;
            private int count;

            public IceShatterEffect(ShotEffects owner, int index)
            {
                this.owner = owner;
                this.index = index;
                var max = owner.Config.MaxIceShards;
                shards = new SpriteRenderer[max];
                homes = new Vector2[max];
                directions = new Vector2[max];
                for (var i = 0; i < max; i++)
                {
                    shards[i] = owner.Sprites.MakeSprite(owner.root, "IceShard" + index + "_" + i, null, Color.white, Layout.Sorting.IceShards);
                    shards[i].gameObject.SetActive(false);
                }

                tween = new ProgressTween(owner.LevelId, Animate, Finish);
            }

            // pieces are the slab's grid, IceShardColumns wide, row by row from the top (Ice or Plank).
            public void Begin(Vector2 at, float width, float height, float cellSize, IReadOnlyList<Sprite> pieces, float seconds)
            {
                var columns = Mathf.Max(1, owner.Sprites.IceShardColumns);
                var rows = pieces.Count / columns;
                center = at;
                distance = owner.Config.IceShardDistanceCells * cellSize;
                count = Mathf.Min(pieces.Count, shards.Length);
                for (var i = 0; i < shards.Length; i++)
                {
                    var isUsed = i < count;
                    if (isUsed)
                    {
                        var column = i % columns;
                        var row = i / columns;
                        homes[i] = new Vector2(((column + 0.5f) / columns - 0.5f) * width, (0.5f - (row + 0.5f) / rows) * height);
                        directions[i] = homes[i].sqrMagnitude > 0f ? homes[i].normalized : Vector2.up;
                        var shard = shards[i];
                        shard.sprite = pieces[i];
                        shard.transform.localScale = SpriteLibrary.FitScale(shard.sprite, width / columns, height / rows);
                        shard.transform.localRotation = Quaternion.identity;
                        shard.transform.localPosition = center + homes[i];
                        shard.color = Color.white;
                    }

                    shards[i].gameObject.SetActive(isUsed);
                }

                tween.Start(seconds);
            }

            public void End()
            {
                tween.Stop();
                Hide();
            }

            private void Animate()
            {
                var config = owner.Config;
                var progress = tween.Value;
                var travel = EffectCurves.EaseOut(progress) * distance;
                var fade = new Color(1f, 1f, 1f, 1f - progress);
                for (var i = 0; i < count; i++)
                {
                    // Alternate the spin, so the pieces do not all turn the same way.
                    var spin = (i % 2 == 0 ? 1f : -1f) * config.IceShardSpinDegrees * progress;
                    shards[i].transform.localPosition = center + homes[i] + directions[i] * travel;
                    shards[i].transform.localRotation = Quaternion.Euler(0f, 0f, spin);
                    shards[i].color = fade;
                }
            }

            private void Finish()
            {
                Hide();
                owner.shatterPool.Return(index);
            }

            private void Hide()
            {
                for (var i = 0; i < shards.Length; i++)
                {
                    shards[i].gameObject.SetActive(false);
                }
            }
        }

        // One opening Lock over a Queue Bot: the body punches, the shackle lifts and turns about its right leg, both fade.
        private sealed class LockOpenEffect
        {
            private readonly ShotEffects owner;
            private readonly int index;
            private readonly SpriteRenderer body;
            private readonly SpriteRenderer shackle;
            private readonly ProgressTween tween;
            private Vector2 center;
            private Vector2 cutOffset;
            private Vector2 hingeOffset;
            private float liftUnits;
            private float scale;
            private bool isCut;

            public LockOpenEffect(ShotEffects owner, int index)
            {
                this.owner = owner;
                this.index = index;
                body = owner.Sprites.MakeSprite(owner.root, "LockOpenBody" + index, null, Color.white, Layout.Sorting.LockOpen);
                shackle = owner.Sprites.MakeSprite(owner.root, "LockOpenShackle" + index, null, Color.white, Layout.Sorting.LockOpen);
                body.gameObject.SetActive(false);
                shackle.gameObject.SetActive(false);
                tween = new ProgressTween(owner.LevelId, Animate, Finish);
            }

            public void Begin(Vector2 at, float botSize)
            {
                var whole = owner.Sprites.Art.Lock;
                var bounds = whole.bounds.size;
                center = at;

                // The same size BotView draws a Locked cell at.
                scale = botSize * Layout.LockSizeFraction / Mathf.Max(bounds.x, bounds.y);
                isCut = owner.Sprites.LockBody != null && owner.Sprites.LockShackle != null;
                body.sprite = isCut ? owner.Sprites.LockBody : whole;
                shackle.sprite = owner.Sprites.LockShackle;

                // In the whole image's units from its centre: the cut line, and the shackle's right foot on it.
                cutOffset = new Vector2(0f, bounds.y * (0.5f - Layout.LockShackleCut));
                hingeOffset = new Vector2(bounds.x * (Layout.LockShackleHingeX - 0.5f), cutOffset.y);
                liftUnits = bounds.y * owner.Config.LockShackleLift;
                body.gameObject.SetActive(true);
                shackle.gameObject.SetActive(isCut);
                tween.Start(owner.Config.LockOpenSeconds);
                Animate();
            }

            public void End()
            {
                tween.Stop();
                body.gameObject.SetActive(false);
                shackle.gameObject.SetActive(false);
            }

            private void Animate()
            {
                var config = owner.Config;
                var progress = tween.Value;
                var size = scale * EffectCurves.Punch(tween.Elapsed, config.LockOpenSeconds, config.LockOpenPunch);
                var color = new Color(1f, 1f, 1f, 1f - progress * progress);
                body.transform.localScale = new Vector3(size, size, 1f);
                body.color = color;
                if (!isCut)
                {
                    body.transform.localPosition = center;
                    return;
                }

                body.transform.localPosition = center + cutOffset * size;
                var open = EffectCurves.EaseOut(progress);
                shackle.transform.localScale = new Vector3(size, size, 1f);
                shackle.transform.localPosition = center + (hingeOffset + new Vector2(0f, liftUnits * open)) * size;
                shackle.transform.localRotation = Quaternion.Euler(0f, 0f, -config.LockShackleTurnDegrees * open);
                shackle.color = color;
            }

            private void Finish()
            {
                body.gameObject.SetActive(false);
                shackle.gameObject.SetActive(false);
                owner.lockPool.Return(index);
            }
        }

        // One Add Tray flight: the Tray sprite arcing from the booster button to the Gate stack, swelling mid-flight.
        private sealed class TrayFlightEffect
        {
            private readonly ShotEffects owner;
            private readonly int index;
            private readonly SpriteRenderer tray;
            private readonly ProgressTween tween;
            private Vector3 baseScale;
            private Vector2 from;
            private Vector2 to;
            private int token;

            public TrayFlightEffect(ShotEffects owner, int index)
            {
                this.owner = owner;
                this.index = index;
                tray = owner.Sprites.MakeTinted(owner.root, "TrayFlight" + index, owner.Sprites.Art.Tray, Layout.TrayTint, Layout.Sorting.TrayFlight);
                var traySize = Layout.TrayOnBeltFraction * Layout.ConveyorWidth;
                baseScale = SpriteLibrary.FitScale(tray.sprite, traySize, traySize);
                tray.gameObject.SetActive(false);
                tween = new ProgressTween(owner.LevelId, Animate, Land);
            }

            public void Begin(Vector2 start, Vector2 end, int landingToken)
            {
                from = start;
                to = end;
                token = landingToken;
                tween.Start(owner.Config.AddTrayFlySeconds);
                Animate();
                tray.gameObject.SetActive(true);
            }

            public void End()
            {
                tween.Stop();
                tray.gameObject.SetActive(false);
            }

            private void Animate()
            {
                var config = owner.Config;
                var progress = tween.Value;
                tray.transform.localPosition = EffectCurves.Arc(from, to, progress, config.AddTrayArcHeight);
                tray.transform.localScale = baseScale * EffectCurves.FlyScale(progress, config.AddTrayFlyPeakScale);
            }

            private void Land()
            {
                tray.gameObject.SetActive(false);
                owner.trayPool.Return(index);
                owner.trayLanded(token);
            }
        }

        // One vanish puff: a glow expanding and fading where a spent Bot shrinks away.
        private sealed class PuffEffect
        {
            private readonly ShotEffects owner;
            private readonly int index;
            private readonly SpriteRenderer glow;
            private readonly ProgressTween tween;
            private float size;

            public PuffEffect(ShotEffects owner, int index)
            {
                this.owner = owner;
                this.index = index;
                glow = owner.Sprites.MakeSprite(owner.root, "Puff" + index, owner.Sprites.Glow, Color.white, Layout.Sorting.EffectGlow);
                glow.gameObject.SetActive(false);
                tween = new ProgressTween(owner.LevelId, Animate, Finish);
            }

            public void Begin(Vector2 at, float botSize)
            {
                size = owner.Config.VanishPuffScale * botSize;
                glow.transform.localPosition = at;
                tween.Start(owner.Config.VanishPuffSeconds);
                Animate();
                glow.gameObject.SetActive(true);
            }

            public void End()
            {
                tween.Stop();
                glow.gameObject.SetActive(false);
            }

            private void Animate()
            {
                var config = owner.Config;
                var elapsed = tween.Elapsed;
                var side = size * EffectCurves.PuffSize(elapsed, config.VanishPuffSeconds, config.VanishPuffStartFraction);
                glow.transform.localScale = new Vector3(side, side, 1f);
                var color = config.VanishPuffColor;
                color.a *= EffectCurves.DebrisAlpha(elapsed, config.VanishPuffSeconds);
                glow.color = color;
            }

            private void Finish()
            {
                glow.gameObject.SetActive(false);
                owner.puffPool.Return(index);
            }
        }
    }
}
