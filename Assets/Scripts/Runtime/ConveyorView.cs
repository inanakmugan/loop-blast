using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The static Conveyor: four band squares around the Board and the gate
    /// marker at the bottom-left corner. Bots are drawn by <see cref="BotView"/>.
    /// </summary>
    public sealed class ConveyorView
    {
        /// <summary>Where the tray counter text sits: below the gate marker.</summary>
        public Vector2 TrayCounterAnchor { get; }

        /// <summary>Creates the Conveyor under <paramref name="parent"/>.</summary>
        public ConveyorView(Transform parent)
        {
            var root = new GameObject("Conveyor").transform;
            root.SetParent(parent, false);

            var center = Layout.ConveyorCenter;
            var outer = Layout.ConveyorOuterSize;
            var width = Layout.ConveyorWidth;
            var offset = (outer - width) / 2f;
            var horizontal = new Vector2(outer, width);
            var vertical = new Vector2(width, outer - 2f * width);

            Band(root, "Bottom", center + new Vector2(0f, -offset), horizontal);
            Band(root, "Top", center + new Vector2(0f, offset), horizontal);
            Band(root, "Left", center + new Vector2(-offset, 0f), vertical);
            Band(root, "Right", center + new Vector2(offset, 0f), vertical);

            var gate = SpriteLibrary.MakeSquare(
                root, "Gate", Layout.GateColor, Vector2.one * Layout.GateMarkerSize, Layout.Sorting.Gate);
            gate.transform.localPosition = Layout.GatePosition;

            TrayCounterAnchor = Layout.GatePosition + Layout.TrayCounterOffset;
        }

        private static void Band(Transform root, string name, Vector2 position, Vector2 size)
        {
            var band = SpriteLibrary.MakeSquare(root, name, Layout.ConveyorColor, size, Layout.Sorting.Conveyor);
            band.transform.localPosition = position;
        }
    }
}
