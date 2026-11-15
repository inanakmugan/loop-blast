using System;
using System.Globalization;
using System.IO;
using LoopBlast.EditorTools.ImageToLevel;
using LoopBlast.ImageToLevel;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    // Image to Level foldout (Module 34, D68): choose a PNG or JPG, convert it into a Cubes-only level tuned toward a
    // tier's band behind a cancelable progress bar, read the numbers, and open the result as an unsaved draft. The
    // state and actions live in ImageToLevelPanelModel; this part only draws and dispatches.
    public sealed partial class LevelEditorWindow
    {
        private const string ImagePanelTitle = "Image to Level";
        private const float ImagePreviewSize = 160f;
        private const float MillisecondsPerSecond = 1000f;
        private static readonly string[] ImageFileFilters = { "Images", "png,jpg,jpeg" };

        [SerializeField] private bool isImageOpen;

        [NonSerialized] private ImageToLevelPanelModel imagePanel;
        [NonSerialized] private string imageInputsError;

        private void DrawImageToLevelPanel(float rowWidth)
        {
            var half = GUILayout.Width(ButtonWidth(rowWidth, 2, GUI.skin.button));
            isImageOpen = EditorGUILayout.BeginFoldoutHeaderGroup(isImageOpen, ImagePanelTitle);
            if (isImageOpen)
            {
                EnsureImagePanel();
                if (imagePanel == null)
                {
                    EditorGUILayout.LabelField(imageInputsError, WarningLabel);
                    if (GUILayout.Button("Reload settings", half))
                    {
                        imageInputsError = null;
                    }
                }
                else
                {
                    DrawImageControls(rowWidth);
                    DrawImageResult();
                }
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void EnsureImagePanel()
        {
            if (imagePanel != null || imageInputsError != null)
            {
                return;
            }

            var inputs = ImageToLevelInputs.Load(out imageInputsError);
            if (inputs != null)
            {
                imagePanel = new ImageToLevelPanelModel(inputs, ImageToLevelPrefs.Load(inputs.Settings));
            }
        }

        private void DrawImageControls(float rowWidth)
        {
            var settings = imagePanel.Inputs.Settings;
            var half = GUILayout.Width(ButtonWidth(rowWidth, 2, GUI.skin.button));
            if (imagePanel.Inputs.Note != null)
            {
                EditorGUILayout.LabelField(imagePanel.Inputs.Note, WarningLabel);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Choose Image", half))
                {
                    Queue(ChooseImageCommand);
                }

                var name = imagePanel.SourcePath == null
                    ? "No image chosen."
                    : string.Format(CultureInfo.InvariantCulture, "{0} ({1}x{2})", Path.GetFileName(imagePanel.SourcePath), imagePanel.Source.Width, imagePanel.Source.Height);
                EditorGUILayout.LabelField(name, EditorStyles.wordWrappedLabel);
            }

            var o = imagePanel.Options;
            var overrideSize = EditorGUILayout.Toggle("Override size", o.OverrideSize);
            var longSide = o.LongSide;
            var width = o.Width;
            var height = o.Height;
            if (overrideSize)
            {
                width = EditorGUILayout.IntSlider("Board width", width, settings.BoardMinSide, settings.BoardMaxSide);
                height = EditorGUILayout.IntSlider("Board height", height, settings.BoardMinSide, settings.BoardMaxSide);
            }
            else
            {
                longSide = EditorGUILayout.IntSlider("Board long side", longSide, settings.BoardMinSide, settings.BoardMaxSide);
            }

            var colorMin = EditorGUILayout.IntSlider("Colours min", o.ColorMin, settings.ColorCountMin, settings.ColorCountMax);
            var colorMax = Math.Max(colorMin, EditorGUILayout.IntSlider("Colours max", o.ColorMax, settings.ColorCountMin, settings.ColorCountMax));
            var tier = (TargetTier)EditorGUILayout.EnumPopup("Target tier", o.Tier);
            var master = EditorGUILayout.Toggle("Master palette", o.UseMasterPalette);
            var background = EditorGUILayout.Toggle("Remove background", o.RemoveBackground);
            var keepOutlines = EditorGUILayout.Toggle(
                new GUIContent("Keep outlines", $"Off: thin dark outlines join the fill beside them on Boards with a long side below {settings.OutlineMergeBelowSide}."),
                o.KeepOutlines);
            if (overrideSize != o.OverrideSize || longSide != o.LongSide || width != o.Width || height != o.Height || colorMin != o.ColorMin
                || colorMax != o.ColorMax || tier != o.Tier || master != o.UseMasterPalette || background != o.RemoveBackground || keepOutlines != o.KeepOutlines)
            {
                var changed = new ConversionOptions(longSide, colorMin, colorMax, tier, master, background, overrideSize, width, height, keepOutlines);
                imagePanel.SetOptions(changed);
                ImageToLevelPrefs.Save(changed);
            }

            EditorGUILayout.LabelField(
                string.Format(
                    CultureInfo.InvariantCulture, "{0}: Trays {1}, Slots {2} down to {3}, band {4}-{5}% mistake loss.",
                    ConversionOptions.TierName(tier), settings.TrayCount(tier), settings.SlotCount(tier),
                    Math.Min(settings.SlotCount(tier), settings.MinSlotCount), settings.BandMin(tier), settings.BandMax(tier)),
                EditorStyles.miniLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(imagePanel.Source == null))
                {
                    if (GUILayout.Button("Convert", half))
                    {
                        Queue(ConvertImageCommand);
                    }
                }

                using (new EditorGUI.DisabledScope(imagePanel.Result?.Level == null))
                {
                    if (GUILayout.Button("Open as Draft", half))
                    {
                        Queue(OpenImageDraftCommand);
                    }
                }
            }
        }

        private void DrawImageResult()
        {
            if (imagePanel.SourceTexture == null)
            {
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawImagePreview(imagePanel.SourceTexture);
                DrawImagePreview(imagePanel.BoardTexture);
                GUILayout.FlexibleSpace();
            }

            var result = imagePanel.Result;
            if (result == null)
            {
                return;
            }

            EditorGUILayout.LabelField(ShowcaseReport.VerdictLine(result), EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField(
                string.Format(CultureInfo.InvariantCulture, "Converted in {0:0.0} s.", imagePanel.ElapsedMilliseconds / MillisecondsPerSecond),
                EditorStyles.miniLabel);
            foreach (var line in ShowcaseReport.StepLines(result))
            {
                EditorGUILayout.LabelField(line, EditorStyles.wordWrappedLabel);
            }

            EditorGUILayout.LabelField("Suitability", EditorStyles.boldLabel);
            foreach (var check in result.Prepared.Checks)
            {
                EditorGUILayout.LabelField(check.Line(), check.Passed ? EditorStyles.wordWrappedLabel : WarningLabel);
            }

            foreach (var colors in result.ColorResults)
            {
                if (colors != result.BestColors && !colors.IsRefused)
                {
                    continue;
                }

                foreach (var check in colors.Checks)
                {
                    EditorGUILayout.LabelField(
                        colors.RequestedColors.ToString(CultureInfo.InvariantCulture) + " colours: " + check.Line(),
                        check.Passed ? EditorStyles.wordWrappedLabel : WarningLabel);
                }
            }

            if (result.Tries.Count > 0)
            {
                EditorGUILayout.LabelField("Tries", EditorStyles.boldLabel);
                foreach (var entry in result.Tries)
                {
                    EditorGUILayout.LabelField(entry.Line(), EditorStyles.wordWrappedLabel);
                }
            }
        }

        private static void DrawImagePreview(Texture2D texture)
        {
            var rect = GUILayoutUtility.GetRect(ImagePreviewSize, ImagePreviewSize, GUILayout.Width(ImagePreviewSize), GUILayout.Height(ImagePreviewSize));
            if (texture != null && Event.current.type == EventType.Repaint)
            {
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
            }
        }

        private void ChooseImageCommand()
        {
            var last = ImageToLevelPrefs.LastImagePath;
            var folder = string.IsNullOrEmpty(last) ? string.Empty : Path.GetDirectoryName(last);
            var path = EditorUtility.OpenFilePanelWithFilters("Choose Image", folder, ImageFileFilters);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (!imagePanel.LoadImage(path, out var error))
            {
                session.SetMessage(error, true);
                return;
            }

            ImageToLevelPrefs.LastImagePath = path;
        }

        private void ConvertImageCommand()
        {
            ConversionResult result;
            string error;
            try
            {
                result = imagePanel.Convert(ImageToLevelRunner.ProgressBar(ImagePanelTitle), out error);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (result == null)
            {
                session.SetMessage(error, true);
                return;
            }

            session.SetMessage(ImagePanelTitle + ": " + ShowcaseReport.VerdictLine(result), result.Level == null);
        }

        private void OpenImageDraftCommand()
        {
            var draft = imagePanel?.ResultDraft();
            if (draft == null || !ConfirmDiscard())
            {
                return;
            }

            session.OpenUnsaved(draft);
            ClearDraftUiState();
            session.SetMessage(
                $"Opened '{draft.Id}' from {Path.GetFileName(imagePanel.SourcePath)} as an unsaved draft; add Elements by hand, then Save.", false);
        }

        // Called from OnDisable: the preview textures are not assets and must not outlive the window.
        private void ReleaseImageTextures()
        {
            imagePanel?.Release();
            imagePanel = null;
        }
    }
}
