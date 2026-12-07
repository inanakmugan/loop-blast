namespace LoopBlast.UI
{
    /// <summary>A point in world units, engine-free (the view turns it into a Vector2).</summary>
    public readonly struct SuperBotPoint
    {
        /// <summary>Creates a point.</summary>
        public SuperBotPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Horizontal position.</summary>
        public float X { get; }

        /// <summary>Vertical position (up is positive).</summary>
        public float Y { get; }

        /// <summary>The point <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static SuperBotPoint Lerp(SuperBotPoint a, SuperBotPoint b, float t) =>
            new SuperBotPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    }

    /// <summary>
    /// The Super bot at one moment of its flight: where it is, how far it leans (degrees, positive turns
    /// counter-clockwise, so a bot moving right leans with a negative tilt) and its squash in its own axes
    /// (ScaleX across, ScaleY along the way it faces, 1 when at rest).
    /// </summary>
    public readonly struct SuperBotPose
    {
        /// <summary>Creates a pose.</summary>
        public SuperBotPose(SuperBotPoint position, float tiltDegrees, float scaleX, float scaleY)
        {
            Position = position;
            TiltDegrees = tiltDegrees;
            ScaleX = scaleX;
            ScaleY = scaleY;
        }

        /// <summary>World position.</summary>
        public SuperBotPoint Position { get; }

        /// <summary>Lean toward the motion, in degrees.</summary>
        public float TiltDegrees { get; }

        /// <summary>Width factor.</summary>
        public float ScaleX { get; }

        /// <summary>Height factor.</summary>
        public float ScaleY { get; }
    }
}
