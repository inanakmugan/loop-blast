using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// What a Shooter is before it is launched: its Color, starting Ammo and
    /// whether it is a Surprise Shooter (MECHANICS 5.1). Where it sits and what
    /// it is linked to belong to <see cref="QueueCell"/>.
    /// </summary>
    public readonly struct ShooterDef
    {
        /// <summary>The only Color this Shooter can hit.</summary>
        public ColorId Color { get; }

        /// <summary>Starting Ammo; always greater than 0.</summary>
        public int Ammo { get; }

        /// <summary>True for a Surprise Shooter, shown as "?" until it reaches the front row.</summary>
        public bool Hidden { get; }

        /// <summary>Creates a Shooter definition; throws for Ammo of 0 or less.</summary>
        public ShooterDef(ColorId color, int ammo, bool hidden)
        {
            if (ammo <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ammo), ammo, $"Shooter of {color} must have Ammo greater than 0.");
            }

            Color = color;
            Ammo = ammo;
            Hidden = hidden;
        }
    }
}
