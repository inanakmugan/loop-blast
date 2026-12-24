using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The development level list: a title and one row per level, scrolled by a
    /// vertical drag or the mouse wheel. A press that did not drag picks its row
    /// on release, the same model as the Hand-mode Queue. A level that failed to
    /// start keeps its row and shows the error in red. Exists only while the
    /// picker is active (Development Build, or the Editor on request).
    /// </summary>
    public sealed class LevelPickerView
    {
        /// <summary>Title line above the rows.</summary>
        public const string Title = "Levels (development build)";

        private readonly Transform root;
        private readonly IReadOnlyList<string> levels;
        private readonly Transform[] rows;
        private readonly TextMeshPro[] labels;
        private float scroll;
        private bool isPress;
        private bool isDragging;
        private Vector2 pressWorld;
        private Vector2 lastWorld;

        /// <summary>The level names, one per row, in list order.</summary>
        public IReadOnlyList<string> Levels => levels;

        /// <summary>True while the list is showing.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the hidden list of <paramref name="levels"/> under <paramref name="parent"/>, drawn from <paramref name="sprites"/>.</summary>
        public LevelPickerView(Transform parent, IReadOnlyList<string> levels, SpriteLibrary sprites)
        {
            this.levels = levels ?? throw new ArgumentNullException(nameof(levels));
            if (sprites == null)
            {
                throw new ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("LevelPicker").transform;
            root.SetParent(parent, false);

            var title = sprites.MakeText(root, "Title", Layout.PickerTitleFontSize, Layout.Sorting.PickerText);
            title.transform.localPosition = Layout.PickerTitlePosition;
            title.SetText(Title);

            rows = new Transform[levels.Count];
            labels = new TextMeshPro[levels.Count];
            for (var i = 0; i < levels.Count; i++)
            {
                // Square and label share a parent, so a row moves and hides as one.
                rows[i] = new GameObject("Row" + i).transform;
                rows[i].SetParent(root, false);
                sprites.MakeSquare(
                    rows[i], "Back", Layout.PickerRowColor, new Vector2(Layout.PickerRowWidth, Layout.PickerRowHeight), Layout.Sorting.PickerRow);

                labels[i] = sprites.MakeText(rows[i], "Label", Layout.PickerRowFontSize, Layout.Sorting.PickerText);

                // Cut, not dotted: the game's font has no ellipsis character (Module 54).
                labels[i].overflowMode = TextOverflowModes.Truncate;
                labels[i].rectTransform.sizeDelta = new Vector2(Layout.PickerRowTextWidth, Layout.PickerRowHeight);
                labels[i].SetText(levels[i]);
            }

            ApplyScroll();
            root.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the list; a press in progress is dropped either way.</summary>
        public void Show(bool isVisible)
        {
            isPress = false;
            isDragging = false;
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>
        /// Marks row <paramref name="index"/> as failed: its text turns red and
        /// shows the level name and <paramref name="message"/> on one line.
        /// </summary>
        public void ShowError(int index, string message)
        {
            var oneLine = (message ?? string.Empty).Replace("\r", string.Empty).Replace("\n", "; ").Trim();
            labels[index].fontSize = Layout.PickerErrorFontSize;
            labels[index].color = Layout.PickerErrorColor;
            labels[index].SetText(levels[index] + ": " + oneLine);
        }

        /// <summary>
        /// Reads this frame's pointer and wheel through <paramref name="camera"/>:
        /// scrolls the list, and returns the row picked by a press released
        /// without dragging, or -1.
        /// </summary>
        public int Poll(Camera camera)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0f)
                {
                    // Wheel up shows the rows above: scroll content down.
                    ScrollBy(-Mathf.Sign(wheel) * Layout.PickerScrollPerWheelNotch);
                }
            }

            var pointer = Pointer.current;
            if (pointer == null)
            {
                return -1;
            }

            var screen = pointer.position.ReadValue();
            Vector2 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
            if (pointer.press.wasPressedThisFrame)
            {
                isPress = true;
                isDragging = false;
                pressWorld = world;
                lastWorld = world;
                return -1;
            }

            if (!isPress)
            {
                return -1;
            }

            if (pointer.press.isPressed)
            {
                if (!isDragging && Mathf.Abs(world.y - pressWorld.y) > Layout.PickerDragThreshold)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    ScrollBy(world.y - lastWorld.y);
                }

                lastWorld = world;
                return -1;
            }

            // Released this frame (or the press ended while not polled).
            isPress = false;
            return isDragging ? -1 : LevelListLayout.RowAt(pressWorld, scroll, levels.Count);
        }

        private void ScrollBy(float delta)
        {
            var clamped = LevelListLayout.ClampScroll(scroll + delta, levels.Count);
            if (clamped == scroll)
            {
                return;
            }

            scroll = clamped;
            ApplyScroll();
        }

        private void ApplyScroll()
        {
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i].localPosition = new Vector2(0f, LevelListLayout.RowCenterY(i, scroll));
                rows[i].gameObject.SetActive(LevelListLayout.IsRowVisible(i, scroll));
            }
        }
    }
}
