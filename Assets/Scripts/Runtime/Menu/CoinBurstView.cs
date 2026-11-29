using LoopBlast.UI;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The short coin burst of the demo shop (Module 32): UiConfig.CoinBurstCount
    /// coins, pooled once with the map, leave a bought pack one after the other
    /// (CoinBurstStagger) and fly in an arc to the top bar's coin in
    /// CoinBurstSeconds each. The coins are already credited; the app root holds
    /// the top bar counter back until <see cref="Advance"/> reports the landing.
    /// Runs on frame time; creates nothing after construction.
    /// </summary>
    public sealed class CoinBurstView
    {
        // The arc's height as a fraction of the flight's length, so short and long flights look alike.
        private const float ArcFraction = 0.25f;

        // t (1 - t) peaks at 1/4 in the middle; times 4 the arc reaches its full height there.
        private const float ParabolaPeak = 4f;

        private readonly UiConfig config;
        private readonly SpriteRenderer[] coins;
        private Vector2 from;
        private Vector2 to;
        private float elapsed;
        private bool isRunning;

        /// <summary>Creates the hidden coin pool under <paramref name="parent"/>.</summary>
        public CoinBurstView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            this.config = config;
            var root = new GameObject("CoinBurst").transform;
            root.SetParent(parent, false);
            coins = new SpriteRenderer[config.CoinBurstCount];
            for (var i = 0; i < coins.Length; i++)
            {
                coins[i] = sprites.MakeSprite(root, "Coin" + i, sprites.Icons.Coin, Color.white, UiLayout.Sorting.CoinBurst);
                coins[i].transform.localScale = SpriteLibrary.FitInside(coins[i].sprite, UiLayout.BurstCoinSize);
                coins[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Whether coins are still flying.</summary>
        public bool IsRunning => isRunning;

        /// <summary>Starts a burst from <paramref name="start"/> to <paramref name="end"/> (local to the menu root); a running one starts over.</summary>
        public void Play(Vector2 start, Vector2 end)
        {
            from = start;
            to = end;
            elapsed = 0f;
            isRunning = true;
        }

        /// <summary>Advances the flight; true on the frame the last coin lands.</summary>
        public bool Advance(float deltaSeconds)
        {
            if (!isRunning)
            {
                return false;
            }

            elapsed += deltaSeconds;
            var arc = Vector2.Distance(from, to) * ArcFraction;
            var isAnyFlying = false;
            for (var i = 0; i < coins.Length; i++)
            {
                var t = (elapsed - i * config.CoinBurstStagger) / config.CoinBurstSeconds;
                var isFlying = t >= 0f && t < 1f;
                isAnyFlying |= t < 1f;
                var coin = coins[i];
                if (coin.gameObject.activeSelf != isFlying)
                {
                    coin.gameObject.SetActive(isFlying);
                }

                if (isFlying)
                {
                    var eased = UiMotion.InOut(t);
                    var position = Vector2.LerpUnclamped(from, to, eased) + Vector2.up * (arc * ParabolaPeak * eased * (1f - eased));
                    coin.transform.localPosition = position;
                }
            }

            if (isAnyFlying)
            {
                return false;
            }

            isRunning = false;
            return true;
        }

        /// <summary>Ends a burst at once (the map was left).</summary>
        public void Stop()
        {
            isRunning = false;
            for (var i = 0; i < coins.Length; i++)
            {
                coins[i].gameObject.SetActive(false);
            }
        }
    }
}
