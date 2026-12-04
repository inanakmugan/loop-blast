using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The development FPS readout under the "Dev" button (Module 24, moved under Dev in Module 27): the
    /// average frame rate of the last 0.5 s block and the worst frame time of
    /// the last 2 s, from <see cref="FrameStats"/>. The text is rebuilt only
    /// when a block completes, through TMP SetText with format arguments, so it
    /// allocates no string. Created only in development builds and the Editor. Module 42 (D76): shown only while the
    /// map's Dev panel fps option is on (<see cref="PerfTools.IsFpsShown"/>), so it is hidden by default and in captures.
    /// </summary>
    public sealed class FpsReadoutView
    {
        /// <summary>The readout's text pattern: TMP formats the two numbers in place.</summary>
        public const string Format = "{0:0} fps  {1:0.0} ms";

        private readonly Transform root;
        private readonly TextMeshPro text;
        private readonly FrameStats stats = new FrameStats(Layout.PerfBlockSeconds, Layout.PerfWorstBlocks);

        /// <summary>True while the readout is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the hidden readout under <paramref name="parent"/>.</summary>
        public FpsReadoutView(Transform parent, SpriteLibrary sprites)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("FpsReadout").transform;
            root.SetParent(parent, false);

            text = sprites.MakeText(root, "Text", Layout.PerfReadoutFontSize, Layout.Sorting.PerfReadout);
            text.alignment = TextAlignmentOptions.Left;
            text.rectTransform.sizeDelta = Layout.PerfReadoutBoxSize;
            text.transform.localPosition = new Vector2(Layout.PerfReadoutLeftX + Layout.PerfReadoutBoxSize.x / 2f, Layout.PerfReadoutY);
            text.SetText(Format, 0f, 0f);

            root.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the readout; frames keep being counted either way.</summary>
        public void Show(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>Moves the readout with the title row of <paramref name="layout"/>, so it stays under the "Dev" button (Module 27).</summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            var offset = layout.TitleRowOffset;
            var position = new Vector3(offset.x, offset.y, 0f);
            if (root.localPosition != position)
            {
                root.localPosition = position;
            }
        }

        /// <summary>Counts one frame of <paramref name="deltaSeconds"/> (unscaled) and updates the text when a block completes.</summary>
        public void AddFrame(float deltaSeconds)
        {
            if (stats.Add(deltaSeconds) && IsVisible)
            {
                text.SetText(Format, stats.AverageFps, stats.WorstMs);
            }
        }
    }
}
