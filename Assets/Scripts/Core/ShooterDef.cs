using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// What a Shooter is before it is launched: its Color, starting Ammo,
    /// whether it is a Surprise Shooter (MECHANICS 5.1) and whether it starts
    /// under a Lock (MECHANICS 5.3). Where it sits and what it is linked to
    /// belong to <see cref="QueueCell"/>. A Queue cell can also hold a Hammer
    /// (D56), which is not a Shooter: it is made only by <see cref="Hammer"/>,
    /// and every consumer that counts Shooters, Colors or Ammo skips it.
    /// </summary>
    public readonly struct ShooterDef
    {
        /// <summary>The only Color this Shooter can hit. A placeholder (Color 0) on a Hammer: never read it there.</summary>
        public ColorId Color { get; }

        /// <summary>Starting Ammo; greater than 0 for a Shooter, 0 for a Hammer.</summary>
        public int Ammo { get; }

        /// <summary>True for a Surprise Shooter, shown as "?" until it reaches the front row.</summary>
        public bool Hidden { get; }

        /// <summary>
        /// True when a Lock covers the Shooter: it cannot be launched or picked
        /// and its Color and Ammo are hidden until a Key opens it. Valid levels
        /// never combine it with Hidden or a link (D35).
        /// </summary>
        public bool IsLocked { get; }

        /// <summary>
        /// True for a Hammer (D56): a Queue entry with no Color and no Ammo that
        /// leaves by itself when it reaches the front of its column and lowers
        /// the Plank's count when it lands. Valid levels never combine it with
        /// Hidden, Locked, a link or a Tube (HammerFlagsInvalid).
        /// </summary>
        public bool IsHammer { get; }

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
            IsHammer = false;
        }

        private ShooterDef(bool hidden, bool isLocked)
        {
            Color = new ColorId(0);
            Ammo = 0;
            Hidden = hidden;
            IsLocked = isLocked;
            IsHammer = true;
        }

        /// <summary>
        /// A Hammer (D56): Color 0 as a placeholder and Ammo 0. The flags exist
        /// only so a hand-edited file that sets them can be reported by the
        /// validator (HammerFlagsInvalid); a valid level leaves both false.
        /// </summary>
        public static ShooterDef Hammer(bool hidden = false, bool isLocked = false) => new ShooterDef(hidden, isLocked);

        /// <summary>A copy with another lock flag.</summary>
        public ShooterDef WithLocked(bool isLocked) => IsHammer ? Hammer(Hidden, isLocked) : new ShooterDef(Color, Ammo, Hidden, isLocked);
    }
}
