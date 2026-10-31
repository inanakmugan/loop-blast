using System;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// A lit height-field part as the reference renders it: per pixel the shade
    /// (grey, tinted at runtime) and the specular (white, added untinted), both
    /// premultiplied by the anti-aliased coverage, and the coverage itself. Row
    /// 0 at the top. All linear.
    /// </summary>
    public sealed class LitPart
    {
        /// <summary>Pixels across.</summary>
        public int Width { get; }

        /// <summary>Pixels down.</summary>
        public int Height { get; }

        /// <summary>Shade x coverage, row-major.</summary>
        public double[] Shade { get; }

        /// <summary>Specular x coverage, row-major.</summary>
        public double[] Spec { get; }

        /// <summary>Coverage 0..1, row-major.</summary>
        public double[] Alpha { get; }

        /// <summary>Creates the part from its arrays (not copied).</summary>
        public LitPart(int width, int height, double[] shade, double[] spec, double[] alpha)
        {
            Width = width;
            Height = height;
            Shade = shade;
            Spec = spec;
            Alpha = alpha;
        }
    }

    /// <summary>
    /// The lit height-field model of the Module 21 reference (lit_reference.py;
    /// Gate Rush Module 46, D80) for the parts generated from code: Cube, Hard
    /// Pixel, Pipe and the Slot pad. A height field per part from signed
    /// distance fields, normals from it, one light from the top left, ambient +
    /// diffuse + Blinn-Phong specular and ambient occlusion, all linear. A
    /// direct port: at the reference size (<see cref="ReferenceCellPixels"/> per
    /// Cell) it reproduces the reference; at larger sizes the ambient occlusion's
    /// radius and strength and the Pipe's inset scale with the resolution so the
    /// look stays the same. Pure C#, so it runs in Edit Mode tests.
    /// </summary>
    public static class LitShapes
    {
        /// <summary>Cell size, in pixels, at which the reference's absolute pixel values (AO, Pipe inset) were tuned.</summary>
        public const double ReferenceCellPixels = 64;

        /// <summary>The light, from the top left and toward the viewer (x right, y down, z out), before normalising.</summary>
        public static readonly (double X, double Y, double Z) LightDirection = (-0.45, -0.55, 0.70);

        /// <summary>Ambient light.</summary>
        public const double Ambient = 0.60;

        /// <summary>Diffuse light strength.</summary>
        public const double Diffuse = 0.55;

        /// <summary>Blinn-Phong shininess.</summary>
        public const double Shininess = 30;

        /// <summary>Specular strength.</summary>
        public const double SpecularStrength = 0.30;

        /// <summary>Ambient occlusion blur radius (Gaussian sigma) in pixels at the reference size.</summary>
        public const double AoRadius = 4;

        /// <summary>Ambient occlusion strength per unit of height below the blurred height, at the reference size.</summary>
        public const double AoStrength = 0.08;

        /// <summary>Darkest ambient occlusion allowed.</summary>
        public const double AoFloor = 0.4;

        /// <summary>A scipy gaussian_filter kernel reaches this many sigmas (its default truncate).</summary>
        private const double GaussianTruncate = 4.0;

        /// <summary>Cube: inset of its rounded square from the Cell edge, as a share of the Cell.</summary>
        public const double CubeInset = 0.02;

        /// <summary>Cube: corner radius, as a share of the Cell.</summary>
        public const double CubeCornerRadius = 0.2;

        /// <summary>Cube: bevel width and height, as shares of the Cell.</summary>
        public const double CubeBevelWidth = 0.18, CubeBevelHeight = 0.13;

        /// <summary>Hard Pixel: inset and corner radius of the outer shape, as shares of the Cell.</summary>
        public const double HardPixelInset = 0.02, HardPixelCornerRadius = 0.2;

        /// <summary>Hard Pixel: width of the raised rim and corner radius of the recessed face inside it.</summary>
        public const double HardPixelRim = 0.2, HardPixelInnerCornerRadius = 0.12;

        /// <summary>Hard Pixel: outer bevel width and height.</summary>
        public const double HardPixelOuterBevelWidth = 0.16, HardPixelOuterBevelHeight = 0.16;

        /// <summary>Hard Pixel: inner (recess) bevel width and height.</summary>
        public const double HardPixelInnerBevelWidth = 0.06, HardPixelInnerBevelHeight = 0.06;

        /// <summary>Hard Pixel: rivet centre from each edge as a share of the rim, rivet radius and height.</summary>
        public const double HardPixelRivetPosition = 0.55, HardPixelRivetRadius = 0.06, HardPixelRivetHeight = 0.05;

        /// <summary>Pipe: inset of its rounded square in pixels at the reference size (3 Cells of 64 px).</summary>
        public const double PipeInsetPixels = 3;

        /// <summary>Pipe: corner radius, bevel width and bevel height, as shares of its 3-Cell side.</summary>
        public const double PipeCornerRadius = 0.16, PipeBevelWidth = 0.08, PipeBevelHeight = 0.06;

        /// <summary>Pipe: ring radius, half width and height, as shares of its side.</summary>
        public const double PipeRingRadius = 0.27, PipeRingHalfWidth = 0.07, PipeRingHeight = 0.05;

        /// <summary>Pipe: the hole's soft edge runs from this outer to this inner radius, as shares of its side.</summary>
        public const double PipeHoleOuter = 0.21, PipeHoleInner = 0.19;

        /// <summary>Pipe: hole depth as a share of its side, and how much the hole darkens the shade.</summary>
        public const double PipeHoleDepth = 0.08, PipeHoleDarken = 0.85;

        /// <summary>
        /// Slot pad: the side, in pixels, the reference (slot_clean.py) was rendered at. Its absolute pixel values
        /// (inset, ambient occlusion, floor-edge blend) scale from it.
        /// </summary>
        public const double SlotPadReferencePixels = 256;

        /// <summary>Slot pad: inset of the outer rounded square, in pixels at the reference size.</summary>
        public const double SlotPadInsetPixels = 1;

        /// <summary>Slot pad: corner radius of the outer rounded square, as a share of the side.</summary>
        public const double SlotPadCornerRadius = 0.2;

        /// <summary>Slot pad: width of the raised frame band, as a share of the side; the floor starts inside it.</summary>
        public const double SlotPadBand = 0.12;

        /// <summary>Slot pad: the frame's outer bevel width and height.</summary>
        public const double SlotPadOuterBevelWidth = 0.07, SlotPadOuterBevelHeight = 0.07;

        /// <summary>Slot pad: the floor's corner radius, and the bevel width and depth it sinks by.</summary>
        public const double SlotPadFloorCornerRadius = 0.1, SlotPadFloorBevelWidth = 0.07, SlotPadFloorDepth = 0.06;

        /// <summary>Slot pad: rivet centres in from each corner of the sprite along both axes (half the band), rivet radius and dome height.</summary>
        public const double SlotPadRivetInset = SlotPadBand / 2, SlotPadRivetRadius = 0.032, SlotPadRivetHeight = 0.02;

        /// <summary>Slot pad: specular strength and shininess, glossier than the Cube.</summary>
        public const double SlotPadSpecularStrength = 0.35, SlotPadShininess = 40;

        /// <summary>Slot pad: the lilac frame colour.</summary>
        public const string SlotPadFrameColor = "#8E94CF";

        /// <summary>Slot pad: the pale floor colour.</summary>
        public const string SlotPadFloorColor = "#C4C9DC";

        /// <summary>Slot pad: width, in pixels at the reference size, of the ramp that blends the frame over the floor at the floor's edge.</summary>
        public const double SlotPadBlendPixels = 3;

        /// <summary>The Pipe's hole centre as a fraction of its sprite: the shape is built around the centre.</summary>
        public static (double X, double Y) PipeHoleCenter => (0.5, 0.5);

        /// <summary>The shade of a flat face facing the viewer with no occlusion: ambient + diffuse x the light's z.</summary>
        public static double FlatFaceShade
        {
            get
            {
                var (_, _, lz) = Normalised(LightDirection);
                return Ambient + Diffuse * lz;
            }
        }

        /// <summary>A Cube one Cell of <paramref name="cellPixels"/> wide.</summary>
        public static LitPart Cube(int cellPixels)
        {
            double s = cellPixels;
            var height = new double[cellPixels * cellPixels];
            var alpha = new double[cellPixels * cellPixels];
            ForEach(cellPixels, cellPixels, (i, x, y) =>
            {
                var d = RoundedRectSdf(x, y, s / 2, s / 2, s / 2 - s * CubeInset, s / 2 - s * CubeInset, s * CubeCornerRadius);
                height[i] = Bevel(d, s * CubeBevelWidth, s * CubeBevelHeight);
                alpha[i] = Clamp01(0.5 - d);
            });
            return Light(cellPixels, cellPixels, height, alpha, SpecularStrength, cellPixels / ReferenceCellPixels);
        }

        /// <summary>A Hard Pixel <paramref name="width"/> x <paramref name="height"/> pixels for Cells of <paramref name="cellPixels"/>.</summary>
        public static LitPart HardPixel(int width, int height, int cellPixels)
        {
            double s = cellPixels;
            var rim = s * HardPixelRim;
            var heights = new double[width * height];
            var alpha = new double[width * height];
            ForEach(width, height, (i, x, y) =>
            {
                var d = RoundedRectSdf(x, y, width / 2.0, height / 2.0, width / 2.0 - s * HardPixelInset, height / 2.0 - s * HardPixelInset, s * HardPixelCornerRadius);
                var di = RoundedRectSdf(x, y, width / 2.0, height / 2.0, width / 2.0 - rim, height / 2.0 - rim, s * HardPixelInnerCornerRadius);

                // A raised rim around a recessed face, and a rivet in each corner.
                var h = Bevel(d, s * HardPixelOuterBevelWidth, s * HardPixelOuterBevelHeight) - Bevel(di, s * HardPixelInnerBevelWidth, s * HardPixelInnerBevelHeight);
                h += Rivets(x, y, width, height, rim * HardPixelRivetPosition, s * HardPixelRivetRadius, s * HardPixelRivetHeight);
                heights[i] = h;
                alpha[i] = Clamp01(0.5 - d);
            });
            return Light(width, height, heights, alpha, SpecularStrength, cellPixels / ReferenceCellPixels);
        }

        /// <summary>A Pipe <paramref name="sidePixels"/> wide (its 3 x 3 Cells), its hole at the centre.</summary>
        public static LitPart Pipe(int sidePixels)
        {
            double s3 = sidePixels;
            var scale = sidePixels / (3 * ReferenceCellPixels);
            var inset = PipeInsetPixels * scale;
            var height = new double[sidePixels * sidePixels];
            var alpha = new double[sidePixels * sidePixels];
            var hole = new double[sidePixels * sidePixels];
            ForEach(sidePixels, sidePixels, (i, x, y) =>
            {
                var d = RoundedRectSdf(x, y, s3 / 2, s3 / 2, s3 / 2 - inset, s3 / 2 - inset, s3 * PipeCornerRadius);
                var r = Hypot(x - s3 / 2, y - s3 / 2);
                var h = Bevel(d, s3 * PipeBevelWidth, s3 * PipeBevelHeight);
                var ringT = (r - s3 * PipeRingRadius) / (s3 * PipeRingHalfWidth);
                var ring = Math.Sqrt(Clamp01(1 - ringT * ringT)) * s3 * PipeRingHeight;
                hole[i] = SmoothStep(s3 * PipeHoleOuter, s3 * PipeHoleInner, r);
                height[i] = h + ring - hole[i] * s3 * PipeHoleDepth;
                alpha[i] = Clamp01(0.5 - d);
            });

            var part = Light(sidePixels, sidePixels, height, alpha, SpecularStrength, scale);
            for (var i = 0; i < hole.Length; i++)
            {
                // Dark inside the hole, and no highlight there.
                part.Shade[i] *= 1 - PipeHoleDarken * hole[i];
                part.Spec[i] *= 1 - hole[i];
            }

            return part;
        }

        /// <summary>
        /// The Slot pad's light, <paramref name="sidePixels"/> wide: a raised frame band with a rivet in each
        /// corner around a slightly sunken floor, lit like the Cube with the pad's own specular.
        /// </summary>
        public static LitPart SlotPadLight(int sidePixels)
        {
            double s = sidePixels;
            var scale = s / SlotPadReferencePixels;
            var inset = SlotPadInsetPixels * scale;
            var height = new double[sidePixels * sidePixels];
            var alpha = new double[sidePixels * sidePixels];
            ForEach(sidePixels, sidePixels, (i, x, y) =>
            {
                var d = RoundedRectSdf(x, y, s / 2, s / 2, s / 2 - inset, s / 2 - inset, s * SlotPadCornerRadius);
                var di = SlotPadFloorSdf(x, y, s);
                var h = Bevel(d, s * SlotPadOuterBevelWidth, s * SlotPadOuterBevelHeight) - Bevel(di, s * SlotPadFloorBevelWidth, s * SlotPadFloorDepth);
                if (di >= 0)
                {
                    h += Rivets(x, y, s, s, s * SlotPadRivetInset, s * SlotPadRivetRadius, s * SlotPadRivetHeight);
                }

                height[i] = h;
                alpha[i] = Clamp01(0.5 - d);
            });
            return Light(sidePixels, sidePixels, height, alpha, SlotPadSpecularStrength, SlotPadShininess, scale);
        }

        /// <summary>
        /// The Slot as a fixed-colour sprite (plain material): a pale floor in a lilac frame, lit by
        /// <see cref="SlotPadLight"/>, colour = albedo x shade + specular in linear space, written sRGB with the
        /// coverage as alpha. The Slots-full warning tints the whole sprite.
        /// </summary>
        public static RgbaImage SlotPad(int sidePixels)
        {
            double s = sidePixels;
            var part = SlotPadLight(sidePixels);
            var floor = LinearFromHex(SlotPadFloorColor);
            var frame = LinearFromHex(SlotPadFrameColor);
            var blend = SlotPadBlendPixels * s / SlotPadReferencePixels;
            var image = RgbaImage.Blank(sidePixels, sidePixels);
            ForEach(sidePixels, sidePixels, (i, x, y) =>
            {
                var a = part.Alpha[i];
                if (a <= 0)
                {
                    return;
                }

                // The frame blends over the floor across a short ramp centred on the floor's edge.
                var t = Clamp01((SlotPadFloorSdf(x, y, s) + blend / 2) / blend);
                var albedo = Mix(floor, frame, t);
                var shade = part.Shade[i] / a;
                var spec = part.Spec[i] / a;
                image.Set(
                    i % sidePixels, i / sidePixels,
                    ToByte(EncodeSrgb(albedo.R * shade + spec)),
                    ToByte(EncodeSrgb(albedo.G * shade + spec)),
                    ToByte(EncodeSrgb(albedo.B * shade + spec)),
                    ToByte(a));
            });
            return image;
        }

        // The Slot pad floor's signed distance: negative on the floor, positive on the frame band.
        private static double SlotPadFloorSdf(double x, double y, double s) =>
            RoundedRectSdf(x, y, s / 2, s / 2, s / 2 - s * SlotPadBand, s / 2 - s * SlotPadBand, s * SlotPadFloorCornerRadius);

        private static (double R, double G, double B) Mix((double R, double G, double B) a, (double R, double G, double B) b, double t) =>
            (a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);

        /// <summary>
        /// The packed form of a tinted lit part for the LoopBlast/Tinted Sprite
        /// shader: R and B the shade, divided by <see cref="FlatFaceShade"/> so a flat
        /// face is exactly 1 (the full Colour) and clamped to 1; G the specular plus
        /// whatever shade rose above 1 (the lighter top-left bevels), so the
        /// shader's mix toward white brings it back; A the coverage. R and G are
        /// sRGB-encoded, so the atlas's sRGB decode hands the shader linear values.
        /// </summary>
        public static RgbaImage PackTinted(LitPart part)
        {
            var image = RgbaImage.Blank(part.Width, part.Height);
            var face = FlatFaceShade;
            for (var i = 0; i < part.Alpha.Length; i++)
            {
                var a = part.Alpha[i];
                if (a <= 0)
                {
                    continue;
                }

                var shade = part.Shade[i] / a / face;
                var spec = part.Spec[i] / a;
                var r = ToByte(EncodeSrgb(Clamp01(shade)));
                var g = ToByte(EncodeSrgb(Clamp01(spec + Math.Max(0, shade - 1))));
                image.Set(i % part.Width, i / part.Width, r, g, r, ToByte(a));
            }

            return image;
        }

        /// <summary>A "#RRGGBB" colour in linear space.</summary>
        public static (double R, double G, double B) LinearFromHex(string hex)
        {
            var h = hex.TrimStart('#');
            double Channel(int at) => DecodeSrgb(Convert.ToInt32(h.Substring(at, 2), 16) / 255.0);
            return (Channel(0), Channel(2), Channel(4));
        }

        /// <summary>The sRGB transfer function (linear to stored).</summary>
        public static double EncodeSrgb(double linear)
        {
            var c = Clamp01(linear);
            return c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;
        }

        /// <summary>The sRGB decode (stored to linear).</summary>
        public static double DecodeSrgb(double stored) =>
            stored <= 0.04045 ? stored / 12.92 : Math.Pow((stored + 0.055) / 1.055, 2.4);

        // light() of the reference with the default shininess.
        private static LitPart Light(int width, int height, double[] heights, double[] alpha, double specularStrength, double scale) =>
            Light(width, height, heights, alpha, specularStrength, Shininess, scale);

        // light() of the reference: normals from the height's central differences, ambient + diffuse with occlusion,
        // Blinn-Phong specular; shade and spec premultiplied by the coverage. scale is the size over the reference size.
        private static LitPart Light(int width, int height, double[] heights, double[] alpha, double specularStrength, double shininess, double scale)
        {
            var (lx, ly, lz) = Normalised(LightDirection);
            var (hx, hy, hz) = Normalised((lx, ly, lz + 1));
            var blur = GaussianBlur(heights, width, height, AoRadius * scale, AoRadius * scale);
            var aoStrength = AoStrength / scale;
            var shade = new double[width * height];
            var spec = new double[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var i = y * width + x;
                    var gx = Gradient(heights, width, x, y, true, width);
                    var gy = Gradient(heights, width, x, y, false, height);
                    var (nx, ny, nz) = Normalised((-gx, -gy, 1));
                    var diffuse = Clamp01(nx * lx + ny * ly + nz * lz);
                    var specular = Math.Pow(Clamp01(nx * hx + ny * hy + nz * hz), shininess) * specularStrength;
                    var ao = Math.Max(AoFloor, Math.Min(1, 1 - (blur[i] - heights[i]) * aoStrength));
                    shade[i] = (Ambient + Diffuse * diffuse) * ao * alpha[i];
                    spec[i] = specular * alpha[i];
                }
            }

            return new LitPart(width, height, shade, spec, alpha);
        }

        // numpy.gradient with edge_order 1: central differences inside, one-sided at the ends.
        private static double Gradient(double[] values, int width, int x, int y, bool isAlongX, int length)
        {
            var at = isAlongX ? x : y;
            double Value(int k) => isAlongX ? values[y * width + k] : values[k * width + x];
            if (length < 2)
            {
                return 0;
            }

            if (at == 0)
            {
                return Value(1) - Value(0);
            }

            if (at == length - 1)
            {
                return Value(at) - Value(at - 1);
            }

            return (Value(at + 1) - Value(at - 1)) * 0.5;
        }

        // scipy.ndimage.gaussian_filter: separable (rows first, then columns), mode 'reflect' (d c b a | a b c d),
        // truncated at 4 sigma, with its own sigma per axis.
        private static double[] GaussianBlur(double[] values, int width, int height, double sigmaY, double sigmaX)
        {
            var kernelY = GaussianKernel(sigmaY);
            var kernelX = GaussianKernel(sigmaX);
            var radiusY = kernelY.Length / 2;
            var radiusX = kernelX.Length / 2;
            var rows = new double[values.Length];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var acc = 0.0;
                    for (var k = -radiusY; k <= radiusY; k++)
                    {
                        acc += kernelY[k + radiusY] * values[Reflect(y + k, height) * width + x];
                    }

                    rows[y * width + x] = acc;
                }
            }

            var result = new double[values.Length];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var acc = 0.0;
                    for (var k = -radiusX; k <= radiusX; k++)
                    {
                        acc += kernelX[k + radiusX] * rows[y * width + Reflect(x + k, width)];
                    }

                    result[y * width + x] = acc;
                }
            }

            return result;
        }

        private static double[] GaussianKernel(double sigma)
        {
            var radius = (int)(GaussianTruncate * sigma + 0.5);
            var kernel = new double[2 * radius + 1];
            var sum = 0.0;
            for (var k = -radius; k <= radius; k++)
            {
                kernel[k + radius] = Math.Exp(-0.5 * k * k / (sigma * sigma));
                sum += kernel[k + radius];
            }

            for (var k = 0; k < kernel.Length; k++)
            {
                kernel[k] /= sum;
            }

            return kernel;
        }

        // The index an out-of-range sample reads under scipy's 'reflect' mode.
        private static int Reflect(int index, int length)
        {
            if (length == 1)
            {
                return 0;
            }

            var period = 2 * length;
            var i = ((index % period) + period) % period;
            return i < length ? i : period - 1 - i;
        }

        // A dome of the given radius and height at each of the four corner points in from the edges.
        private static double Rivets(double x, double y, double width, double height, double fromEdge, double radius, double rivetHeight)
        {
            var h = 0.0;
            foreach (var cx in new[] { fromEdge, width - fromEdge })
            {
                foreach (var cy in new[] { fromEdge, height - fromEdge })
                {
                    var t = Hypot(x - cx, y - cy) / radius;
                    h += Math.Sqrt(Clamp01(1 - t * t)) * rivetHeight;
                }
            }

            return h;
        }

        private static void ForEach(int width, int height, Action<int, double, double> visit)
        {
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    visit(y * width + x, x + 0.5, y + 0.5);
                }
            }
        }

        private static double RoundedRectSdf(double x, double y, double cx, double cy, double hw, double hh, double r)
        {
            var qx = Math.Abs(x - cx) - (hw - r);
            var qy = Math.Abs(y - cy) - (hh - r);
            return Hypot(Math.Max(qx, 0), Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - r;
        }

        private static double Bevel(double d, double width, double height)
        {
            var t = Clamp01(-d / width);
            return Math.Sqrt(Clamp01(1 - (1 - t) * (1 - t))) * height;
        }

        private static double SmoothStep(double a, double b, double x)
        {
            var t = Clamp01((x - a) / (b - a));
            return t * t * (3 - 2 * t);
        }

        private static (double X, double Y, double Z) Normalised((double X, double Y, double Z) v)
        {
            var length = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
            return (v.X / length, v.Y / length, v.Z / length);
        }

        private static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

        private static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

        private static byte ToByte(double unit) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(unit * 255.0)));
    }
}
