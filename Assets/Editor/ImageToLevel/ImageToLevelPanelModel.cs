using System;
using System.IO;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.ImageToLevel;
using UnityEngine;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>
    /// The state and actions of the Level Editor's Image to Level panel,
    /// apart from the window so they can be tested without opening it: the
    /// chosen image and its thumbnail, the options, the last conversion and
    /// its Board picture, and the draft to open. Writes no file. Call
    /// <see cref="Release"/> when done; the preview textures are not assets.
    /// </summary>
    public sealed class ImageToLevelPanelModel
    {
        /// <summary>Settings, master palette and SimConfig.</summary>
        public ImageToLevelInputs Inputs { get; }

        /// <summary>The current options.</summary>
        public ConversionOptions Options { get; private set; }

        /// <summary>The chosen image; null before one is chosen.</summary>
        public RgbaImage Source { get; private set; }

        /// <summary>Its path; null before one is chosen.</summary>
        public string SourcePath { get; private set; }

        /// <summary>The last conversion of <see cref="Source"/>; null before Convert or after a new image.</summary>
        public ConversionResult Result { get; private set; }

        /// <summary>Wall time of the last conversion, in milliseconds (shown in the panel only).</summary>
        public long ElapsedMilliseconds { get; private set; }

        /// <summary>Thumbnail of the source; null before an image is chosen.</summary>
        public Texture2D SourceTexture { get; private set; }

        /// <summary>The converted Board in game colours; null when there is none.</summary>
        public Texture2D BoardTexture { get; private set; }

        /// <summary>Creates the model with <paramref name="options"/>.</summary>
        public ImageToLevelPanelModel(ImageToLevelInputs inputs, ConversionOptions options)
        {
            Inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
            Options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>Replaces the options (the last result stays until the next Convert).</summary>
        public void SetOptions(ConversionOptions options) => Options = options ?? throw new ArgumentNullException(nameof(options));

        /// <summary>Reads the image at <paramref name="path"/>; on failure keeps the previous image and says why.</summary>
        public bool LoadImage(string path, out string error)
        {
            var image = ImageFiles.Read(path, out error);
            if (image == null)
            {
                return false;
            }

            Source = image;
            SourcePath = path;
            Result = null;
            ReplaceBoardTexture(null);
            ReplaceSourceTexture(ImageFiles.ToTexture(Resampler.Thumbnail(image, Inputs.Settings.ThumbnailMaxPixels, Inputs.Settings.AlphaThreshold)));
            return true;
        }

        /// <summary>
        /// Converts <see cref="Source"/> with the current options; <paramref name="isCancelled"/>
        /// (null for none) is asked before every step. Returns null with an error
        /// when there is no image or the options are invalid.
        /// </summary>
        public ConversionResult Convert(Func<string, float, bool> isCancelled, out string error)
        {
            if (Source == null)
            {
                error = "Choose an image first.";
                return null;
            }

            var errors = Options.Validate(Inputs.Settings);
            if (errors.Count > 0)
            {
                error = string.Join(" ", errors);
                return null;
            }

            var loop = new PlayabilityLoop(
                Source, Path.GetFileName(SourcePath), Options, Inputs.Settings, Inputs.Master, new DraftQueueBuilder(), Inputs.Config);
            Result = ImageToLevelRunner.Run(loop, isCancelled, out var elapsed);
            ElapsedMilliseconds = elapsed;
            var board = Result.PreviewBoard;
            var settings = Inputs.Settings;
            ReplaceBoardTexture(board == null
                ? null
                : ImageFiles.ToTexture(BoardPicture.Render(board, settings.PreviewCellPixels, settings.PreviewGapPixels, settings.PreviewBackgroundHex)));
            error = null;
            return Result;
        }

        /// <summary>An editable draft of the converted level; null when there is none.</summary>
        public LevelDraft ResultDraft() => Result?.Level == null ? null : LevelDraft.FromLevel(Result.Level);

        /// <summary>Destroys the preview textures.</summary>
        public void Release()
        {
            ReplaceSourceTexture(null);
            ReplaceBoardTexture(null);
        }

        private void ReplaceSourceTexture(Texture2D texture)
        {
            if (SourceTexture != null)
            {
                UnityEngine.Object.DestroyImmediate(SourceTexture);
            }

            SourceTexture = texture;
        }

        private void ReplaceBoardTexture(Texture2D texture)
        {
            if (BoardTexture != null)
            {
                UnityEngine.Object.DestroyImmediate(BoardTexture);
            }

            BoardTexture = texture;
        }
    }
}
