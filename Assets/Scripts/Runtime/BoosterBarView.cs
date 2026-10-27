using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The booster bar under the Queue: one placeholder button per booster (a
    /// letter in a square), its name and its count. Shows what it is told;
    /// whether a press does anything is decided by GameView and the simulation.
    /// </summary>
    public sealed class BoosterBarView
    {
        private static readonly string[] Letters = { "T", "H", "S", "SS" };
        private static readonly string[] Names = { "Add Tray", "Hand", "Shuffle", "Super Shooter" };

        private readonly Transform root;
        private readonly SpriteRenderer[] buttons = new SpriteRenderer[BoosterKinds.Count];
        private readonly TextMeshPro[] letters = new TextMeshPro[BoosterKinds.Count];
        private readonly TextMeshPro[] names = new TextMeshPro[BoosterKinds.Count];
        private readonly TextMeshPro[] countLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly int[] shownCounts = new int[BoosterKinds.Count];
        private readonly bool[] shownEnabled = new bool[BoosterKinds.Count];

        /// <summary>True while the bar is showing (it hides during the colour pick).</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the bar under <paramref name="parent"/>.</summary>
        public BoosterBarView(Transform parent)
        {
            root = new GameObject("BoosterBar").transform;
            root.SetParent(parent, false);
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = Layout.BoosterButtonCenter(i, BoosterKinds.Count);
                buttons[i] = SpriteLibrary.MakeSquare(
                    root, "Booster" + i, Layout.BoosterButtonColor, Vector2.one * Layout.BoosterButtonSize, Layout.Sorting.BoosterBar);
                buttons[i].transform.localPosition = center;

                letters[i] = SpriteLibrary.MakeText(root, "Letter" + i, Layout.BoosterLetterFontSize, Layout.Sorting.BoosterBarText);
                letters[i].transform.localPosition = center;
                letters[i].SetText(Letters[i]);

                names[i] = SpriteLibrary.MakeText(root, "Name" + i, Layout.BoosterNameFontSize, Layout.Sorting.BoosterBarText);
                names[i].transform.localPosition = center + Layout.BoosterNameOffset;
                names[i].SetText(Names[i]);

                countLabels[i] = SpriteLibrary.MakeText(root, "Count" + i, Layout.BoosterCountFontSize, Layout.Sorting.BoosterBarText);
                countLabels[i].transform.localPosition = center + Layout.BoosterCountOffset;
                shownCounts[i] = int.MinValue;
                shownEnabled[i] = true;
            }
        }

        /// <summary>Shows or hides the whole bar.</summary>
        public void SetVisible(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>Shows <paramref name="count"/> on the button of <paramref name="kind"/>, dimmed when not enabled; rewrites only on change.</summary>
        public void SetButton(BoosterKind kind, int count, bool isEnabled)
        {
            var i = (int)kind;
            if (count != shownCounts[i])
            {
                shownCounts[i] = count;
                countLabels[i].SetText("{0}", count);
            }

            if (isEnabled == shownEnabled[i])
            {
                return;
            }

            shownEnabled[i] = isEnabled;
            var alpha = isEnabled ? 1f : Layout.BoosterDisabledAlpha;
            var color = Layout.BoosterButtonColor;
            color.a = alpha;
            buttons[i].color = color;
            letters[i].alpha = alpha;
            names[i].alpha = alpha;
            countLabels[i].alpha = alpha;
        }

        /// <summary>The booster whose button contains <paramref name="worldPoint"/>, or null; also null while hidden.</summary>
        public BoosterKind? HitTest(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return null;
            }

            var half = Layout.BoosterButtonSize / 2f;
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = Layout.BoosterButtonCenter(i, BoosterKinds.Count);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return (BoosterKind)i;
                }
            }

            return null;
        }
    }
}
