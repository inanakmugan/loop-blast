using System;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The map's soft edges (Module 40): behind the top bar and above the tab bar the path and nodes fade into the
    /// background's colour instead of being cut. Each edge is an opaque strip and the library's fade ramp turned
    /// upright. Built once with the map page; only a layout change moves it.
    /// </summary>
    public sealed class MapEdgeFades
    {
        // The ramp is opaque at its left end: turned clockwise that end points up, counter-clockwise down.
        private const float OpaqueTopDegrees = -90f;
        private const float OpaqueBottomDegrees = 90f;

        private readonly UiConfig config;
        private readonly SpriteRenderer topSolid;
        private readonly SpriteRenderer topRamp;
        private readonly SpriteRenderer bottomSolid;
        private readonly SpriteRenderer bottomRamp;

        /// <summary>Creates the fades under <paramref name="parent"/> (the map page, so they slide with it).</summary>
        public MapEdgeFades(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            if (sprites == null)
            {
                throw new ArgumentNullException(nameof(sprites));
            }

            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            topSolid = sprites.MakeSquare(parent, "TopFadeSolid", config.EdgeFadeTopColor, Vector2.one, UiLayout.Sorting.EdgeFade);
            topRamp = sprites.MakeSprite(parent, "TopFade", sprites.FadeRamp, config.EdgeFadeTopColor, UiLayout.Sorting.EdgeFade);
            topRamp.transform.localRotation = Quaternion.Euler(0f, 0f, OpaqueTopDegrees);
            bottomSolid = sprites.MakeSquare(parent, "BottomFadeSolid", config.EdgeFadeBottomColor, Vector2.one, UiLayout.Sorting.EdgeFade);
            bottomRamp = sprites.MakeSprite(parent, "BottomFade", sprites.FadeRamp, config.EdgeFadeBottomColor, UiLayout.Sorting.EdgeFade);
            bottomRamp.transform.localRotation = Quaternion.Euler(0f, 0f, OpaqueBottomDegrees);
        }

        /// <summary>Test hook: the ramp at the top edge.</summary>
        internal SpriteRenderer TopRamp => topRamp;

        /// <summary>Test hook: the ramp at the bottom edge.</summary>
        internal SpriteRenderer BottomRamp => bottomRamp;

        /// <summary>Places the fades for <paramref name="layout"/>.</summary>
        public void ApplyLayout(in MenuLayout layout)
        {
            PlaceSolid(topSolid, layout.TopFadeSolid);
            PlaceRamp(topRamp, layout.TopFade(config.EdgeFadeTopHeight));
            PlaceSolid(bottomSolid, layout.BottomFadeSolid);
            PlaceRamp(bottomRamp, layout.BottomFade(config.EdgeFadeBottomHeight));
        }

        private static void PlaceSolid(SpriteRenderer renderer, Rect rect)
        {
            renderer.transform.localPosition = rect.center;
            renderer.transform.localScale = new Vector3(rect.width, rect.height, 1f);
        }

        // Turned a quarter: the ramp's own length runs along the rectangle's height.
        private static void PlaceRamp(SpriteRenderer renderer, Rect rect)
        {
            renderer.transform.localPosition = rect.center;
            renderer.transform.localScale = SpriteLibrary.FitScale(renderer.sprite, rect.height, rect.width);
        }
    }
}
