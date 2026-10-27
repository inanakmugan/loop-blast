using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// What a Shooter is before it is launched: its Color, starting Ammo,
    /// whether it is a Surprise Shooter (MECHANICS 5.1) and whether it starts
    /// under a Lock (MECHANICS 5.3). Where it sits and what it is linked to
    /// belong to <see cref="QueueCell"/>.
    /// </summary>
    public readonly struct ShooterDef
    {
        /// <summary>The only Color this Shooter can hit.</summary>
        public ColorId Color { get; }

        /// <summary>Starting Ammo; always greater than 0.</summary>
        public int Ammo { get; }

        /// <summary>True for a Surprise Shooter, shown as "?" until it reaches the front row.</summary>
        public bool Hidden { get; }

        /// <summary>
        /// True when a Lock covers the Shooter: it cannot be launched or picked
        /// and its Color and Ammo are hidden until a Key opens it. Valid levels
        /// never combine it with Hidden or a link (D35).
        /// </summary>
        public bool IsLocked { get; }

        /// <summary>Creates an unlocked Shooter definition; throws for Ammo of 0 or less.</summary>
        public ShooterDef(ColorId color, int ammo, bool hidden)
            : this(color, ammo, hidden, false)
        {
        }

        /// <summary>Creates a Shooter definition; throws for Ammo of 0 or less.</summary>
        public ShooterDef(ColorId color, int ammo, bool hidden, bool isLocked)
        {
            if (ammo <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ammo), ammo, $"Shooter of {color} must have Ammo greater than 0.");
            }

            Color = color;
            Ammo = ammo;
            Hidden = hidden;
            IsLocked = isLocked;
        }

        /// <summary>A copy with another lock flag.</summary>
        public ShooterDef WithLocked(bool isLocked) => new ShooterDef(Color, Ammo, Hidden, isLocked);
    }
}
