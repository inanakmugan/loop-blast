using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>How a processed image is imported and drawn.</summary>
    public enum ProcessedKind
    {
        /// <summary>A Single sprite packed into the gameplay atlas.</summary>
        AtlasSprite,

        /// <summary>A plain texture with Repeat wrap, drawn on a mesh; kept out of the atlas.</summary>
        RepeatTexture
    }

    /// <summary>One output of the recipe: the file name, its pixels and its import settings.</summary>
    public sealed class ProcessedImage
    {
        /// <summary>File name without folder, e.g. "cube.png".</summary>
        public string FileName { get; }

        /// <summary>The processed pixels.</summary>
        public RgbaImage Image { get; }

        /// <summary>Atlas sprite or Repeat texture.</summary>
        public ProcessedKind Kind { get; }

        /// <summary>Pixels per world unit; the views size every sprite from it.</summary>
        public float PixelsPerUnit { get; }

        /// <summary>9-slice border in pixels: left, bottom, right, top (Unity's order); all 0 when not sliced.</summary>
        public (int Left, int Bottom, int Right, int Top) Border { get; }

        /// <summary>Importer max size: the smallest power of two at or above the longer side.</summary>
        public int MaxSize { get; }

        /// <summary>Creates the output.</summary>
        public ProcessedImage(string fileName, RgbaImage image, ProcessedKind kind, float pixelsPerUnit, (int, int, int, int) border)
        {
            FileName = fileName;
            Image = image;
            Kind = kind;
            PixelsPerUnit = pixelsPerUnit;
            Border = border;
            var longest = Math.Max(image.Width, image.Height);
            var size = 32;
            while (size < longest)
            {
                size *= 2;
            }

            MaxSize = size;
        }
    }

    /// <summary>
    /// Values measured from the source images that the views need, as
    /// fractions of the processed sprite (top-left origin).
    /// </summary>
    public sealed class RecipeMeasurements
    {
        /// <summary>Centre of the Pipe's hole: where its number sits and refill flights start.</summary>
        public (double X, double Y) PipeHoleCenter { get; set; }

        /// <summary>The Snake head's thickness at its back edge (where it widens out of its neck) as a fraction of the head sprite's height.</summary>
        public double SnakeHeadBackFraction { get; set; }

        /// <summary>Centre of the Snake nest's hole, where the body enters it.</summary>
        public (double X, double Y) SnakeNestHoleCenter { get; set; }

        /// <summary>Centre of the Door housing's slot, where the bar enters it.</summary>
        public (double X, double Y) DoorHousingSlotCenter { get; set; }

        /// <summary>Snake scale period in source pixels, for the report.</summary>
        public int SnakePeriodSource { get; set; }

        /// <summary>Whole snake periods kept.</summary>
        public int SnakePeriodCount { get; set; }

        /// <summary>Width of the Bot's body as a fraction of its canvas: how wide a Conveyor Bot must be to fill the lane.</summary>
        public double BotBodyWidthFraction { get; set; }
    }

    /// <summary>
    /// The whole gameplay sprite recipe: which source images become which
    /// sprites, through which steps, at which size. Pure: it reads sources
    /// through a delegate and returns images and settings; the menu command
    /// writes and imports them. Every measurement is taken from the images on
    /// every run, so a regenerated source needs no code change. Throws with
    /// the source's name when an image cannot be measured.
    /// </summary>
    public static class GameplaySpriteRecipe
    {
        /// <summary>Pixels with alpha below this become fully transparent (generator fringe).</summary>
        public const int AlphaFloor = 8;

        /// <summary>Islands smaller than this share of the largest island are removed (generator specks).</summary>
        public const double MinIslandFraction = 0.002;

        /// <summary>Alpha from which a pixel counts as part of a shape for trimming and run measurements.</summary>
        public const int ShapeAlpha = 128;

        /// <summary>Straight Snake body columns may be this share of the band thickness thinner than the middle.</summary>
        public const double BandTolerance = 0.02;

        /// <summary>Shortest period, in source pixels, the scale search considers.</summary>
        public const int MinPeriodPixels = 8;

        /// <summary>The shortest autocorrelation peak within this share of the best one is the period.</summary>
        public const double PeriodPeakFraction = 0.9;

        /// <summary>Where the Snake head's neck thickness is sampled, as a share of the trimmed head's width from the left.</summary>
        public const double NeckSampleFraction = 0.1;

        /// <summary>The head starts where it is thicker than its neck by this share.</summary>
        public const double HeadWidenFraction = 0.05;


        /// <summary>
        /// Generated Hard Pixel 9-slice border as a share of its side. Its bevel, recessed rim and rivets end
        /// within 0.26 of the side; the rest covers the ambient occlusion's reach, so the stretched middle is plain.
        /// </summary>
        public const double HardPixelLitBorderFraction = 0.4;

        /// <summary>Ice 9-slice border as a share of its shorter side (rounded rim).</summary>
        public const double IceBorderFraction = 0.15;

        /// <summary>
        /// Plank 9-slice border as a share of its shorter side. Measured on plank.png: the frame ends at 0.15 of
        /// the side, the screws at 0.18 and the boards' rounded inner corners at 0.27, so the whole corner curve
        /// stays out of the stretched strips.
        /// </summary>
        public const double PlankBorderFraction = 0.28;

        /// <summary>
        /// Cells the Plank sprite spans at its natural size: a 2x2 Plank shows plank.png as drawn, and on a larger
        /// one the frame and screws keep that size while the boards stretch.
        /// </summary>
        public const int PlankNaturalCells = 2;

        /// <summary>
        /// A Snake nest's hole is the region no lighter than this luminance around its darkest pixel; low enough
        /// that the grey channel leading into the hole is left out.
        /// </summary>
        public const int NestHoleLuminance = 60;

        /// <summary>A Door housing's slot is the region no lighter than this luminance around its darkest pixel.</summary>
        public const int HousingSlotLuminance = 90;

        /// <summary>The shade map's curve: luminance over the face median, at most 1, raised to this power (edges darker).</summary>
        public const double ShadeMapGamma = 1.6;

        /// <summary>The gloss mask reaches 1 at this brightest share of a sprite's luminance.</summary>
        public const double SpecularPercentile = 0.99;

        /// <summary>Gloss strength of a Door bar.</summary>
        public const double DoorBarGloss = 0.45;

        /// <summary>Gloss strength of a Door housing.</summary>
        public const double DoorHousingGloss = 0.4;

        /// <summary>Gloss strength of a Snake head.</summary>
        public const double SnakeHeadGloss = 0.4;

        /// <summary>Gloss strength of a Snake body.</summary>
        public const double SnakeBodyGloss = 0.4;

        /// <summary>Gloss strength of a Snake nest.</summary>
        public const double SnakeNestGloss = 0.35;

        /// <summary>Gloss strength of a Tray (Conveyor, gate and Slots).</summary>
        public const double TrayGloss = 0.3;

        /// <summary>Gloss strength of a Bot body; the weakest, a Bot at a Cube's strength looked pale.</summary>
        public const double BotBodyGloss = 0.25;

        /// <summary>Output side of the three Bot canvases and the silhouette.</summary>
        public const int BotSize = 256;

        /// <summary>Output longest side of small Board sprites (Cube, Wall, Key, Lock, nest, housing); the Cube and Wall Cell size.</summary>
        public const int SmallSize = 128;

        /// <summary>Output longest side of large sprites (Hard Pixel, Ice, Plank, Hammer, Pipe, Tray, boosters); the Hard Pixel's Cell and the Pipe's 3-Cell side.</summary>
        public const int LargeSize = 256;

        /// <summary>Output height of the Snake head.</summary>
        public const int SnakeHeadHeight = 128;

        /// <summary>Output thickness of the Snake body texture.</summary>
        public const int SnakeBodyThickness = 64;

        /// <summary>Output thickness of the Door bar.</summary>
        public const int DoorBarThickness = 64;

        /// <summary>Source file names, in Assets/Art/Source.</summary>
        internal static class Sources
        {
            public const string BotBody = "bot_body.png";
            public const string BotHidden = "bot_hidden.png";
            public const string BotSuper = "bot_super.png";
            public const string Wall = "wall.png";
            public const string Ice = "ice.png";
            public const string DoorBar = "door_bar.png";
            public const string DoorHousing = "door_housing.png";
            public const string SnakeBody = "snake_body.png";
            public const string SnakeHead = "snake_head.png";
            public const string SnakeNest = "snake_nest.png";
            public const string Key = "key.png";
            public const string Lock = "lock.png";
            public const string Tray = "tray.png";
            public const string BoosterAddTray = "booster_add_tray.png";
            public const string BoosterHand = "booster_hand.png";
            public const string BoosterShuffle = "booster_shuffle.png";
            public const string BoosterSuper = "booster_super.png";
            public const string Plank = "plank.png";
            public const string Hammer = "hammer.png";
        }

        /// <summary>
        /// Output names of the parts generated from code by <see cref="LitShapes"/> (round 6). Their old
        /// source PNGs of the same names stay in Assets/Art/Source but are no longer read.
        /// </summary>
        internal static class Generated
        {
            public const string Cube = "cube.png";
            public const string HardPixel = "hard_pixel.png";
            public const string Pipe = "pipe.png";
            public const string Slot = "slot.png";
        }

        /// <summary>The derived Hand-mode outline: bot_body's shape in white.</summary>
        public const string BotSilhouetteFile = "bot_silhouette.png";

        /// <summary>
        /// Runs the recipe. <paramref name="load"/> returns the source image for
        /// a file name; <paramref name="headBlendOverLength"/> is the Snake head
        /// blend length over the head's drawn length (both Layout values), so the
        /// baked fade matches what the view draws.
        /// </summary>
        public static IReadOnlyList<ProcessedImage> Run(Func<string, RgbaImage> load, double headBlendOverLength, RecipeMeasurements measurements)
        {
            if (load == null)
            {
                throw new ArgumentNullException(nameof(load));
            }

            if (measurements == null)
            {
                throw new ArgumentNullException(nameof(measurements));
            }

            var result = new List<ProcessedImage>();
            RgbaImage Clean(string name) => SpriteProcessing.Clean(load(name), AlphaFloor, MinIslandFraction);

            // Tinted sprites (and the Tray) are written packed for the tinted shader: shade map, gloss mask, alpha.
            // Each is normalised to its own face median, so the Snake head and body show the same Colour.
            ProcessedImage Packed(ProcessedImage image, double glossStrength) => new ProcessedImage(
                image.FileName, SpriteProcessing.PackTinted(image.Image, ShapeAlpha, ShadeMapGamma, SpecularPercentile, glossStrength),
                image.Kind, image.PixelsPerUnit, image.Border);

            // The Bots keep their shared canvas so the three variants line up.
            var botBody = SpriteProcessing.Resample(Clean(Sources.BotBody), BotSize, BotSize);
            result.Add(Packed(Sprite(Sources.BotBody, botBody), BotBodyGloss));
            result.Add(Sprite(Sources.BotHidden, SpriteProcessing.Resample(Clean(Sources.BotHidden), BotSize, BotSize)));
            result.Add(Sprite(Sources.BotSuper, SpriteProcessing.Resample(Clean(Sources.BotSuper), BotSize, BotSize)));
            result.Add(Sprite(BotSilhouetteFile, SpriteProcessing.Silhouette(botBody)));
            measurements.BotBodyWidthFraction = SpriteProcessing.OpaqueWidthFraction(botBody, ShapeAlpha);

            // The lit grid parts, generated from code and packed for the tinted shader.
            result.Add(Sprite(Generated.Cube, LitShapes.PackTinted(LitShapes.Cube(SmallSize))));
            var hardPixel = LitShapes.PackTinted(LitShapes.HardPixel(LargeSize, LargeSize, LargeSize));
            var hardPixelBorder = (int)Math.Round(LargeSize * HardPixelLitBorderFraction);
            result.Add(new ProcessedImage(
                Generated.HardPixel, hardPixel, ProcessedKind.AtlasSprite, LargeSize, (hardPixelBorder, hardPixelBorder, hardPixelBorder, hardPixelBorder)));
            result.Add(Sprite(Generated.Pipe, LitShapes.PackTinted(LitShapes.Pipe(LargeSize))));
            measurements.PipeHoleCenter = LitShapes.PipeHoleCenter;
            result.Add(Sprite(Generated.Slot, LitShapes.SlotPad(LargeSize)));

            result.Add(Trimmed(Sources.Wall, Clean(Sources.Wall), SmallSize));
            result.Add(Trimmed(Sources.Key, Clean(Sources.Key), SmallSize));
            result.Add(Trimmed(Sources.Lock, Clean(Sources.Lock), SmallSize));
            result.Add(Packed(Trimmed(Sources.Tray, Clean(Sources.Tray), LargeSize), TrayGloss));
            result.Add(Trimmed(Sources.BoosterAddTray, Clean(Sources.BoosterAddTray), LargeSize));
            result.Add(Trimmed(Sources.BoosterHand, Clean(Sources.BoosterHand), LargeSize));
            result.Add(Trimmed(Sources.BoosterShuffle, Clean(Sources.BoosterShuffle), LargeSize));
            result.Add(Trimmed(Sources.BoosterSuper, Clean(Sources.BoosterSuper), LargeSize));
            result.Add(SlicedSquare(Sources.Ice, Clean(Sources.Ice), IceBorderFraction));

            // The Plank (D56): fixed colours like Ice, drawn PlankNaturalCells across at its natural size.
            var plank = SlicedSquare(Sources.Plank, Clean(Sources.Plank), PlankBorderFraction);
            result.Add(new ProcessedImage(plank.FileName, plank.Image, plank.Kind, plank.PixelsPerUnit / PlankNaturalCells, plank.Border));

            // The Hammer (D56): fixed colours, already tilted in the image.
            result.Add(Trimmed(Sources.Hammer, Clean(Sources.Hammer), LargeSize));

            // Openings are measured on the drawn image, before packing: where a body or bar enters.
            var nest = Trimmed(Sources.SnakeNest, Clean(Sources.SnakeNest), SmallSize);
            measurements.SnakeNestHoleCenter = DarkCenter(nest.Image, NestHoleLuminance, Sources.SnakeNest);
            result.Add(Packed(nest, SnakeNestGloss));

            var housing = Trimmed(Sources.DoorHousing, Clean(Sources.DoorHousing), SmallSize);
            measurements.DoorHousingSlotCenter = DarkCenter(housing.Image, HousingSlotLuminance, Sources.DoorHousing);
            result.Add(Packed(housing, DoorHousingGloss));

            // The bar is 1 unit thick so the view sizes it by DoorBarThickness; its round ends are the border.
            var bar = SpriteProcessing.FitHeight(SpriteProcessing.Trim(Clean(Sources.DoorBar), ShapeAlpha), DoorBarThickness);
            var barEnd = bar.Height / 2;
            result.Add(Packed(new ProcessedImage(Sources.DoorBar, bar, ProcessedKind.AtlasSprite, bar.Height, (barEnd, 0, barEnd, 0)), DoorBarGloss));

            result.Add(Packed(SnakeHead(Clean(Sources.SnakeHead), headBlendOverLength, measurements), SnakeHeadGloss));

            var body = RepeatBand(Sources.SnakeBody, Clean(Sources.SnakeBody), SnakeBodyThickness, out var snakePeriod, out var snakeCount);
            measurements.SnakePeriodSource = snakePeriod;
            measurements.SnakePeriodCount = snakeCount;
            result.Add(Packed(body, SnakeBodyGloss));
            return result;
        }

        // The centre of the dark region around the darkest pixel, as fractions of the image from its top-left corner.
        private static (double X, double Y) DarkCenter(RgbaImage image, int maxLuminance, string name)
        {
            var region = SpriteProcessing.DarkComponentBounds(image, maxLuminance, ShapeAlpha);
            if (region.IsEmpty)
            {
                throw new InvalidOperationException($"{name}: no dark opening found.");
            }

            return ((region.X + region.Width / 2.0) / image.Width, (region.Y + region.Height / 2.0) / image.Height);
        }

        private static ProcessedImage Sprite(string name, RgbaImage image) =>
            new ProcessedImage(name, image, ProcessedKind.AtlasSprite, Math.Max(image.Width, image.Height), (0, 0, 0, 0));

        private static ProcessedImage Trimmed(string name, RgbaImage cleaned, int longest) =>
            Sprite(name, SpriteProcessing.FitLongest(SpriteProcessing.Trim(cleaned, ShapeAlpha), longest));

        private static ProcessedImage SlicedSquare(string name, RgbaImage cleaned, double borderFraction)
        {
            var image = SpriteProcessing.FitLongest(SpriteProcessing.Trim(cleaned, ShapeAlpha), LargeSize);
            var border = (int)Math.Round(Math.Min(image.Width, image.Height) * borderFraction);
            return new ProcessedImage(name, image, ProcessedKind.AtlasSprite, Math.Max(image.Width, image.Height), (border, border, border, border));
        }

        // The head only, from where it widens out of its neck; its first blend share of length fades in.
        private static ProcessedImage SnakeHead(RgbaImage cleaned, double blendOverLength, RecipeMeasurements measurements)
        {
            var trimmed = SpriteProcessing.Trim(cleaned, ShapeAlpha);
            var neck = SpriteProcessing.LongestRun(trimmed, (int)(trimmed.Width * NeckSampleFraction), true, ShapeAlpha, out _);
            if (neck == 0)
            {
                throw new InvalidOperationException($"{Sources.SnakeHead}: no neck found at its left side.");
            }

            var headStart = SpriteProcessing.FirstWiderColumn(trimmed, neck, HeadWidenFraction, ShapeAlpha);
            if (headStart >= trimmed.Width)
            {
                throw new InvalidOperationException($"{Sources.SnakeHead}: the head never widens out of its neck.");
            }

            var head = SpriteProcessing.Trim(
                SpriteProcessing.Crop(trimmed, new PixelRect(headStart, 0, trimmed.Width - headStart, trimmed.Height)), ShapeAlpha);
            var back = SpriteProcessing.LongestRun(head, 0, true, ShapeAlpha, out _);
            var scaled = SpriteProcessing.FitHeight(head, SnakeHeadHeight);
            SpriteProcessing.FadeLeftEdge(scaled, Math.Max(1, (int)Math.Round(scaled.Width * blendOverLength)));
            measurements.SnakeHeadBackFraction = (double)back / head.Height;
            return Sprite(Sources.SnakeHead, scaled);
        }

        private static ProcessedImage RepeatBand(string name, RgbaImage cleaned, int thickness, out int period, out int count)
        {
            var band = SpriteProcessing.MeasureBand(cleaned, ShapeAlpha, Math.Max(1, (int)Math.Round(cleaned.Height * BandTolerance)));
            band = SpriteProcessing.MeasureBand(cleaned, ShapeAlpha, Math.Max(1, (int)Math.Round(band.Thickness * BandTolerance)));
            period = SpriteProcessing.MeasurePeriod(
                cleaned, band.FirstFullColumn, band.LastFullColumn + 1, band.Top + band.Thickness / 4, band.Top + band.Thickness * 3 / 4,
                MinPeriodPixels, PeriodPeakFraction);
            if (period == 0)
            {
                throw new InvalidOperationException($"{name}: no repeating pattern found along its length.");
            }

            var rect = SpriteProcessing.WholePeriods(band.FirstFullColumn, band.LastFullColumn, band.Top, band.Thickness, period);
            count = rect.Width / period;
            var image = SpriteProcessing.FitHeight(SpriteProcessing.Crop(cleaned, rect), thickness);
            return new ProcessedImage(name, image, ProcessedKind.RepeatTexture, image.Height, (0, 0, 0, 0));
        }
    }
}
