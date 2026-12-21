using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The pure tables of Module 23: the clip file name of each cue, and the
    /// cue that plays the moment the view receives a simulation event. Cues
    /// tied to a view moment instead of an event (shot, pops, element hits,
    /// refill landings, the Add Tray landing, win and loss after the reveal)
    /// are not in the event table; GameView plays them where the moment happens.
    /// </summary>
    public static class SoundCues
    {
        /// <summary>Number of real cues (every <see cref="SoundCue"/> but None).</summary>
        public const int Count = (int)SoundCue.Loss + 1;

        /// <summary>The clip file name of <paramref name="cue"/> without extension (Assets/Audio/Sfx/&lt;name&gt;.wav); empty for None.</summary>
        public static string FileName(SoundCue cue)
        {
            switch (cue)
            {
                case SoundCue.Shot: return "shot";
                case SoundCue.CubePop: return "cube_pop";
                case SoundCue.ElementHit: return "element_hit";
                case SoundCue.Launch: return "launch";
                case SoundCue.Park: return "park";
                case SoundCue.Vanish: return "vanish";
                case SoundCue.IceBreak: return "ice_break";
                case SoundCue.KeyFly: return "key_fly";
                case SoundCue.Unlock: return "unlock";
                case SoundCue.SurpriseFlip: return "surprise_flip";
                case SoundCue.Refill: return "refill";
                case SoundCue.TubeAdvance: return "tube_advance";
                case SoundCue.SlotsFull: return "slots_full";
                case SoundCue.SuperShooter: return "super_shooter";
                case SoundCue.TrayAdded: return "tray_added";
                case SoundCue.Booster: return "booster";
                case SoundCue.UiTap: return "ui_tap";
                case SoundCue.Win: return "win";
                case SoundCue.Loss: return "loss";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// The cue played when <paramref name="simEvent"/> reaches the view, or
        /// <see cref="SoundCue.None"/>. The Finale has no sound and a rejected
        /// input plays nothing (D53); the Slots-full warning sounds only when it turns on. Super Shooter's use plays
        /// nothing here: the Super bot flight plays launch and the super_shooter jet itself (Module 49, Module 50 device fixes).
        /// </summary>
        public static SoundCue ForEvent(SimEvent simEvent)
        {
            switch (simEvent)
            {
                case ShooterLaunched _:
                    return SoundCue.Launch;
                case ShooterParked _:
                    return SoundCue.Park;
                case ShooterVanished _:
                case ShooterRemoved _:
                    return SoundCue.Vanish;
                case IceBroken _:
                case PlankBroken _:
                    // Module 25: a Plank breaks with the Ice sound; it has no clip of its own, and that is final.
                    return SoundCue.IceBreak;
                case HammerLaunched _:
                    // A Hammer flies with the Key sound (final).
                    return SoundCue.KeyFly;
                case PlankCountChanged _:
                    // The Hammer lands on the Plank with the hit sound (final); the event comes on the landing tick.
                    return SoundCue.ElementHit;
                case KeyFlying _:
                    return SoundCue.KeyFly;
                case LockOpened _:
                    return SoundCue.Unlock;
                case SurpriseRevealed _:
                    return SoundCue.SurpriseFlip;
                case TubeAdvanced _:
                    return SoundCue.TubeAdvance;
                case SlotsFullWarning warning:
                    return warning.Active ? SoundCue.SlotsFull : SoundCue.None;
                case HandUsed _:
                case Shuffled _:
                    return SoundCue.Booster;
                default:
                    return SoundCue.None;
            }
        }
    }
}
