namespace LoopBlast.Runtime
{
    /// <summary>
    /// The sound cues of Module 23 (D53), in the spec's order. Each value from
    /// <see cref="Shot"/> to <see cref="Loss"/> indexes the SoundConfig cue
    /// table and names one clip, Assets/Audio/Sfx/&lt;file name&gt;.wav
    /// (<see cref="SoundCues.FileName"/>). <see cref="None"/> means "no sound".
    /// </summary>
    public enum SoundCue
    {
        /// <summary>No sound.</summary>
        None = -1,

        /// <summary>A Bot fires, at the muzzle flash.</summary>
        Shot = 0,

        /// <summary>A Cube pops where its projectile or a Super bot shot lands; also a Hard Pixel's removal.</summary>
        CubePop,

        /// <summary>A projectile lands on a Hard Pixel, Door or Snake without removing a Hard Pixel.</summary>
        ElementHit,

        /// <summary>A Shooter launched from the Queue or a Slot.</summary>
        Launch,

        /// <summary>A Bot parked in a Slot.</summary>
        Park,

        /// <summary>A Bot vanished at 0 Ammo, or was removed by Super Shooter.</summary>
        Vanish,

        /// <summary>An Ice Block broke.</summary>
        IceBreak,

        /// <summary>A Key left the Board for its Lock.</summary>
        KeyFly,

        /// <summary>A Lock opened.</summary>
        Unlock,

        /// <summary>A Surprise Cube flipped to its Colour.</summary>
        SurpriseFlip,

        /// <summary>A refilled Cube popped in at the end of its flight from the Pipe.</summary>
        Refill,

        /// <summary>The next Shooter rose in a Tube.</summary>
        TubeAdvance,

        /// <summary>The Slots-full warning turned on.</summary>
        SlotsFull,

        /// <summary>
        /// The Super bot's jet (Module 50 device fixes; Module 49's sweep start sound before): a loop played through the
        /// whole flight on its own source (SoundPlayer.StartJet), with this cue's clip and volume.
        /// </summary>
        SuperShooter,

        /// <summary>The Add Tray flight landed.</summary>
        TrayAdded,

        /// <summary>Hand or Shuffle was applied.</summary>
        Booster,

        /// <summary>Any other button press.</summary>
        UiTap,

        /// <summary>The Won overlay appeared.</summary>
        Win,

        /// <summary>The Lost overlay appeared.</summary>
        Loss
    }
}
