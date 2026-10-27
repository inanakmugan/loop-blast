using System;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// The queue's add/edit popup: the level palette as swatches, a Locked
    /// toggle when editing, and one button per ammo value. Clicking an ammo button with a color selected hands the
    /// pair to the owner and closes the popup; Escape or a click outside closes
    /// it without a change. All state is in <see cref="ShooterPopupModel"/>.
    /// </summary>
    public sealed class ShooterPopup : PopupWindowContent
    {
        private const float Padding = 6f;
        private const float SwatchSize = 20f;
        private const float SwatchGap = 3f;
        private const int SwatchesPerRow = 8;
        private const float AmmoButtonHeight = 22f;
        private const float RowGap = 6f;
        private const float OutlineWidth = 2f;
        private const float TitleHeight = 18f;
        private const float ToggleHeight = 18f;
        private const string LockedLabel = "Locked (clears Hidden and link)";

        private static readonly Color SelectedOutlineColor = new Color(1f, 0.85f, 0.2f);

        private readonly string title;
        private readonly Color[] colors;
        private readonly GUIContent[] swatchTooltips;
        private readonly ShooterPopupModel model;
        private readonly Action<int, int> onChoose;
        private GUIStyle preselectedStyle;

        /// <summary>
        /// A popup titled <paramref name="title"/> over a palette drawn in
        /// <paramref name="colors"/>, with tooltips from <paramref name="tooltips"/>;
        /// <paramref name="onChoose"/> receives (color index, ammo).
        /// </summary>
        public ShooterPopup(string title, Color[] colors, string[] tooltips, ShooterPopupModel model, Action<int, int> onChoose)
        {
            this.title = title ?? string.Empty;
            this.colors = colors ?? throw new ArgumentNullException(nameof(colors));
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.onChoose = onChoose ?? throw new ArgumentNullException(nameof(onChoose));
            swatchTooltips = new GUIContent[colors.Length];
            for (var i = 0; i < colors.Length; i++)
            {
                swatchTooltips[i] = new GUIContent(string.Empty, tooltips != null && i < tooltips.Length ? tooltips[i] : string.Empty);
            }
        }

        /// <inheritdoc />
        public override Vector2 GetWindowSize()
        {
            var width = 2f * Padding + SwatchesPerRow * SwatchSize + (SwatchesPerRow - 1) * SwatchGap;
            var height = 2f * Padding + TitleHeight + SwatchRows * (SwatchSize + SwatchGap) + RowGap + AmmoButtonHeight;
            if (model.HasLockToggle)
            {
                height += ToggleHeight + RowGap;
            }

            return new Vector2(width, height);
        }

        /// <inheritdoc />
        public override void OnGUI(Rect rect)
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                e.Use();
                editorWindow.Close();
                return;
            }

            var x = rect.x + Padding;
            var y = rect.y + Padding;
            GUI.Label(new Rect(x, y, rect.width - 2f * Padding, TitleHeight), title, EditorStyles.boldLabel);
            y += TitleHeight;

            if (colors.Length == 0)
            {
                GUI.Label(new Rect(x, y, rect.width - 2f * Padding, SwatchSize), "The palette is empty.", EditorStyles.miniLabel);
            }

            for (var i = 0; i < colors.Length; i++)
            {
                var swatch = new Rect(
                    x + i % SwatchesPerRow * (SwatchSize + SwatchGap),
                    y + i / SwatchesPerRow * (SwatchSize + SwatchGap),
                    SwatchSize,
                    SwatchSize);
                if (e.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(swatch, colors[i]);
                    if (i == model.Color)
                    {
                        DrawOutline(swatch);
                    }
                }

                if (GUI.Button(swatch, swatchTooltips[i], GUIStyle.none))
                {
                    model.SelectColor(i);
                }
            }

            y += SwatchRows * (SwatchSize + SwatchGap) + RowGap;
            if (model.HasLockToggle)
            {
                // Applied with the ammo click, like the color: Escape still changes nothing.
                var isLocked = EditorGUI.ToggleLeft(new Rect(x, y, rect.width - 2f * Padding, ToggleHeight), LockedLabel, model.IsLocked);
                model.SetLocked(isLocked);
                y += ToggleHeight + RowGap;
            }

            var choices = ShooterPopupModel.AmmoChoices;
            var buttonWidth = (rect.width - 2f * Padding - (choices.Count - 1) * SwatchGap) / choices.Count;
            using (new EditorGUI.DisabledScope(model.Color < 0))
            {
                for (var i = 0; i < choices.Count; i++)
                {
                    var button = new Rect(x + i * (buttonWidth + SwatchGap), y, buttonWidth, AmmoButtonHeight);
                    var style = choices[i] == model.Ammo ? PreselectedStyle : EditorStyles.miniButton;
                    if (GUI.Button(button, choices[i].ToString(), style) && model.TryChoose(choices[i], out var color, out var ammo))
                    {
                        onChoose(color, ammo);
                        editorWindow.Close();
                        GUIUtility.ExitGUI();
                    }
                }
            }
        }

        private int SwatchRows => Math.Max(1, (colors.Length + SwatchesPerRow - 1) / SwatchesPerRow);

        // The preselected ammo is drawn in the button's "on" look, so it reads as the default choice.
        private GUIStyle PreselectedStyle => preselectedStyle ?? (preselectedStyle = new GUIStyle(EditorStyles.miniButton)
        {
            normal = EditorStyles.miniButton.onNormal,
            hover = EditorStyles.miniButton.onHover,
            fontStyle = FontStyle.Bold
        });

        private static void DrawOutline(Rect rect)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, OutlineWidth), SelectedOutlineColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - OutlineWidth, rect.width, OutlineWidth), SelectedOutlineColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, OutlineWidth, rect.height), SelectedOutlineColor);
            EditorGUI.DrawRect(new Rect(rect.xMax - OutlineWidth, rect.y, OutlineWidth, rect.height), SelectedOutlineColor);
        }
    }
}
