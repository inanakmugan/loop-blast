using System;
using System.Collections.Generic;
using System.IO;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.ImageToLevel;
using UnityEngine;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>
    /// Image decoding and encoding for the image-to-level tools, the only
    /// place they touch Unity's image API. Decoding goes through the level
    /// editor's <see cref="PngReader"/>, whose ImageConversion.LoadImage reads
    /// PNG and JPG alike (verified in the 6000.3.25f1 ImageConversionModule
    /// docs); encoding uses Texture2D.SetPixels32 and ImageConversion.EncodeToPNG.
    /// Every texture is temporary and destroyed.
    /// </summary>
    public static class ImageFiles
    {
        /// <summary>File extensions the tools accept, without the dot, lower case.</summary>
        public static readonly IReadOnlyList<string> Extensions = Array.AsReadOnly(new[] { "png", "jpg", "jpeg" });

        /// <summary>True when <paramref name="path"/> has one of <see cref="Extensions"/> (any case).</summary>
        public static bool IsImage(string path)
        {
            var extension = Path.GetExtension(path ?? string.Empty).TrimStart('.').ToLowerInvariant();
            foreach (var accepted in Extensions)
            {
                if (extension == accepted)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Decodes a PNG or JPG; a missing or undecodable file gives an error, never an exception.</summary>
        public static RgbaImage Read(string path, out string error)
        {
            var decoded = PngReader.Read(path);
            if (!decoded.Succeeded)
            {
                error = File.Exists(path)
                    ? $"'{Path.GetFileName(path)}' could not be decoded as PNG or JPG."
                    : decoded.Error;
                return null;
            }

            error = null;
            return new RgbaImage(decoded.Width, decoded.Height, decoded.Rgba);
        }

        /// <summary>A readable, point-filtered texture of <paramref name="image"/> for previews; the caller destroys it.</summary>
        public static Texture2D ToTexture(RgbaImage image)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            var texture = new Texture2D(image.Width, image.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[image.Width * image.Height];
            for (var y = 0; y < image.Height; y++)
            {
                // Texture rows start at the bottom; image rows start at the top.
                var row = (image.Height - 1 - y) * image.Width;
                for (var x = 0; x < image.Width; x++)
                {
                    pixels[row + x] = new Color32(image.R(x, y), image.G(x, y), image.B(x, y), image.A(x, y));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        /// <summary>PNG bytes of <paramref name="image"/>.</summary>
        public static byte[] EncodePng(RgbaImage image)
        {
            var texture = ToTexture(image);
            try
            {
                return ImageConversion.EncodeToPNG(texture);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        /// <summary>Writes <paramref name="bytes"/> unless the file already holds exactly them; true when written.</summary>
        public static bool WriteIfChanged(string path, byte[] bytes)
        {
            if (File.Exists(path))
            {
                var existing = File.ReadAllBytes(path);
                if (existing.Length == bytes.Length && AreEqual(existing, bytes))
                {
                    return false;
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
            return true;
        }

        /// <summary>Writes UTF-8 text (no BOM) unless the file already holds exactly it; true when written.</summary>
        public static bool WriteIfChanged(string path, string text) => WriteIfChanged(path, new System.Text.UTF8Encoding(false).GetBytes(text));

        private static bool AreEqual(byte[] a, byte[] b)
        {
            for (var i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
